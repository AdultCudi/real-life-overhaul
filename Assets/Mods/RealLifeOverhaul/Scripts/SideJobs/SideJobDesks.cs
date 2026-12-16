using System;
using System.Globalization;
using BAModAPI;
using UnityEngine;

namespace RealLifeOverhaul.SideJobs
{
    /// <summary>
    /// The two sign-on desks: one against the wall of the building each firm's help-wanted board stands at (the cab office's and
    /// the parcel depot's, as the employers' ladder placed them), the other side of the door from the board, clear of the board,
    /// its boss and the door. Stood when the boards are up, and it follows its firm's office from then on: a firm's board may come
    /// later than the rest, or go to a better building. Made of plain shapes, drawn no further than the game's far band
    /// (Performance/ModCulling). Each second on foot it says whether the player stands at one. Costs nothing a frame.
    /// </summary>
    internal sealed class SideJobDesks
    {
        public const float Reach = 1.2f;             // metres from a desk's front that count as at it (the board's own reach ends short of it)
        private const float FromWall = 0.35f;        // metres from the wall the desk's middle stands
        private const float DoorClear = 2f;          // metres the desk keeps from the door's front
        private const float BoardClear = 2.6f;       // ...and from the board, so that its reader and its boss are out of the desk's reach
        private const float CullRadius = 1.6f;       // metres round a desk's foot: all of it
        private static readonly float[] Along = { -3f, -5.8f, 5.8f, 7f, -8.5f, 9f, -11f, 11.5f };   // metres along the wall from the door, the board's side positive
        private const int Tries = 6;                 // looks at an office's wall from wherever the player is: a car or a crowd may stand at it at the first
        private const float TryEvery = 20f;          // seconds between two looks
        private const float TryReach = 120f;         // metres from the player the door is looked at again after those: its street is in play

        private static readonly Color Wood = new Color(0.34f, 0.24f, 0.16f);
        private static readonly Color Top = new Color(0.12f, 0.12f, 0.13f);
        private static readonly Color CabSign = new Color(0.96f, 0.78f, 0.10f);
        private static readonly Color ParcelSign = new Color(0.20f, 0.46f, 0.74f);

        private readonly Transform _parent;
        private readonly IModLogger _logger;
        private readonly Transform[] _desk = new Transform[2];
        private readonly CullEntry[] _cull = new CullEntry[2];
        private readonly Vector3[] _front = new Vector3[2];
        private readonly Vector3[] _top = new Vector3[2];
        private readonly string[] _address = new string[2];
        private readonly string[] _shop = new string[2];
        private readonly CityBuildingController[] _home = new CityBuildingController[2];    // the building each desk stands at
        private readonly CityBuildingController[] _asked = new CityBuildingController[2];   // the office whose wall was looked at last
        private readonly int[] _tries = new int[2];         // looks at it so far
        private readonly float[] _again = new float[2];     // when the next may be (unscaled seconds)
        private readonly bool[] _none = new bool[2];        // the log has been told that the firm has no office yet

        public SideJobDesks(Transform parent, IModLogger logger)
        {
            _parent = parent;
            _logger = logger;
        }

        /// <summary>The desk the player stands at, as a <see cref="SideKind"/>, or -1.</summary>
        public int At { get; private set; } = -1;

        public bool Stands(SideKind kind) => _desk[(int)kind] != null;

        /// <summary>Where the game's panel hangs: over the desk.</summary>
        public Vector3 Over(SideKind kind) => _top[(int)kind];

        public Vector3 Front(SideKind kind) => _front[(int)kind];

        public string Address(SideKind kind) => _address[(int)kind];

        public string Shop(SideKind kind) => _shop[(int)kind];

        /// <summary>Once a second: the desks stand where the firms' offices are, once those are known, and the one the player is at is noted.</summary>
        public void Tick(Vector3 player, bool onFoot)
        {
            if (SideJobBridges.PlacesReady() && Shapes.Available)
            {
                Follow(SideKind.Cab, player);
                Follow(SideKind.Parcels, player);
            }
            At = -1;
            if (!onFoot)
            {
                return;
            }
            for (int k = 0; k < _desk.Length; k++)
            {
                if (_desk[k] == null)
                {
                    continue;
                }
                Vector3 offset = _front[k] - player;
                if (offset.y > -2f && offset.y < 2f && offset.x * offset.x + offset.z * offset.z < Reach * Reach)
                {
                    At = k;
                    return;
                }
            }
        }

        public void Dispose()
        {
            for (int k = 0; k < _desk.Length; k++)
            {
                Remove(k);
                _asked[k] = null;
                _none[k] = false;
            }
            At = -1;
        }

        private void Remove(int k)
        {
            if (_cull[k] != null)
            {
                ModCulling.Remove(_cull[k]);
                _cull[k] = null;
            }
            if (_desk[k] != null)
            {
                UnityEngine.Object.Destroy(_desk[k].gameObject);
                _desk[k] = null;
            }
            _home[k] = null;
        }

        // A firm's desk is at the firm's office and stays with it. The office may come late, where every building of its kind failed the board at the first asks (JobBoards.Retry
        // puts it up with the player near), and it may change: a board goes back to its kind's first building (JobBoards.Mend), a firm left over at another kind's board goes to
        // its own (CareerOfficeRules.Extend). A desk that stands moves as a board does, out of the player's sight, and never while a shift is on.
        private void Follow(SideKind kind, Vector3 player)
        {
            int k = (int)kind;
            SidePlace place = SideJobBridges.Place(kind);
            if (!place.Known || place.Building == null)
            {
                if (_desk[k] == null && !_none[k])
                {
                    _none[k] = true;
                    _logger?.Info("Side jobs check (desk, " + kind + "): the firm has no office yet (no help-wanted board is its own); its desk is stood as soon as one is.");
                }
                return;
            }
            bool stands = _desk[k] != null;
            if (stands && place.Building == _home[k])
            {
                return;
            }
            if (place.Building != _asked[k])
            {
                _asked[k] = place.Building;
                _tries[k] = 0;
                _again[k] = 0f;
            }
            if (Time.unscaledTime < _again[k] || !JobSpots.DoorOf(place.Building, out Vector3 door))
            {
                return;
            }
            float away = JobSpots.Flat(door, player);
            if (stands ? SideJobBridges.OnDeskShift() || !BoardHomeRules.MayMove(JobSpots.Flat(_front[k], player), away) : _tries[k] >= Tries && away > TryReach)
            {
                return;
            }
            _again[k] = Time.unscaledTime + TryEvery;
            _tries[k]++;
            if (!Place(kind, in place) && _tries[k] == Tries && !stands)
            {
                _logger?.Info("Side jobs check (desk, " + kind + "): no clear wall beside the door of " + place.Address + " in " + Along.Length + " places looked at " + Tries
                              + " times; looked at again while the player is near: FAIL");
            }
        }

        // Against the wall beside the firm's door, where pavement is clear in front of it: the first of the places that will do. False when there is none; a desk that stood
        // elsewhere is then left where it is.
        private bool Place(SideKind kind, in SidePlace place)
        {
            int k = (int)kind;
            if (!JobSpots.Front(place.Building, out Vector3 door))
            {
                return false;
            }
            Vector3 along = Vector3.Cross(Vector3.up, place.Outward).normalized;
            float side = Vector3.Dot(place.BoardFront - door, along) >= 0f ? 1f : -1f;
            for (int c = 0; c < Along.Length; c++)
            {
                if (!CitySpots.Shopfront(door + along * (side * Along[c]), FromWall + 0.45f, 0.7f, out Vector3 stand, out Vector3 outward))
                {
                    continue;
                }
                Vector3 at = stand - outward * 0.45f;
                if (!CitySpots.Ground(at, out float ground) || Mathf.Abs(ground - stand.y) > 0.25f || JobSpots.Flat(at, door) < DoorClear || JobSpots.Flat(at, place.BoardAt) < BoardClear)
                {
                    continue;
                }
                at.y = ground;
                Remove(k);
                Transform desk = Make(kind);
                desk.SetPositionAndRotation(at, Quaternion.LookRotation(outward, Vector3.up));
                _desk[k] = desk;
                _home[k] = place.Building;
                _cull[k] = ModCulling.Add(CullRules.Kind.JobBoard, desk, at, CullRadius);
                _front[k] = stand + outward * 0.6f;
                _top[k] = at + Vector3.up * 1.9f;
                _address[k] = place.Address;
                _shop[k] = place.Shop;
                CultureInfo inv = CultureInfo.InvariantCulture;
                _logger?.Info("Side jobs check (desk, " + kind + "): stands outside '" + place.Shop + "', " + place.Address + ", " + JobSpots.Flat(at, door).ToString("F1", inv)
                              + " m from the door and " + JobSpots.Flat(at, place.BoardAt).ToString("F1", inv) + " m from the firm's board (wanted: at least "
                              + DoorClear.ToString("F1", inv) + " and " + BoardClear.ToString("F1", inv) + "): PASS");
                return true;
            }
            return false;
        }

        // A lectern-height desk with a sign in the firm's colour, of plain shapes: origin on the ground at its middle, read from +Z.
        private Transform Make(SideKind kind)
        {
            Transform root = new GameObject("RealLifeOverhaul Sign-on Desk").transform;
            root.SetParent(_parent, false);
            Mesh cube = Shapes.Cube;
            Material wood = Shapes.Paint(Wood);
            Shapes.Piece("Front", root, cube, wood, new Vector3(0f, 0.52f, 0.22f), new Vector3(1.2f, 1.04f, 0.04f));
            Shapes.Piece("Left", root, cube, wood, new Vector3(-0.58f, 0.52f, 0f), new Vector3(0.04f, 1.04f, 0.48f));
            Shapes.Piece("Right", root, cube, wood, new Vector3(0.58f, 0.52f, 0f), new Vector3(0.04f, 1.04f, 0.48f));
            Shapes.Piece("Top", root, cube, Shapes.Paint(Top), new Vector3(0f, 1.06f, 0f), new Vector3(1.26f, 0.05f, 0.56f));
            Shapes.Piece("Post", root, cube, Shapes.Paint(Top), new Vector3(0f, 1.3f, -0.22f), new Vector3(0.05f, 0.46f, 0.05f));
            Shapes.Piece("Sign", root, cube, Shapes.Paint(kind == SideKind.Cab ? CabSign : ParcelSign, 0.5f), new Vector3(0f, 1.62f, -0.22f), new Vector3(0.9f, 0.3f, 0.04f));
            return root;
        }
    }
}
