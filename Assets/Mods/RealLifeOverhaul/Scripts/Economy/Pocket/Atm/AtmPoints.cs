using System;
using System.Collections.Generic;
using BAModAPI;
using Buildings;
using Helpers;
using Localizor;
using SpecialServices.Bank;
using Streets;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cash machines at the banks' doors: one beside the door of every bank building of the city, against the wall on the pavement, the same places in every
    /// game (the city's list order) and in every Going Public session (the first search ray is square to the wall:
    /// CitySpots.WallBearing). The list is read once a city load, a hundred and fifty buildings a second, whatever the
    /// player is doing (<see cref="Survey"/>), so the layer knows whether the city has a bank at all before the first walk outside. A machine is put up when the
    /// player is within <see cref="AtmCatalogue.RetryReach"/> of its bank, where its street is in play; a bank whose frontage is blocked (a car at the door, the pavement
    /// full of people) is asked again every <see cref="AtmCatalogue.RetryEvery"/> seconds, then every <see cref="AtmCatalogue.RetrySlow"/>. A machine is solid to everyone
    /// on foot while the player is near it on foot. With the bundle lacking the prop a plain stand-in shape stands (JobProps).
    /// COST: reading the list is a hundred and fifty null checks a second until it is done, then nothing; once a second a distance to each bank and at most one ask; nothing per frame.
    /// </summary>
    public sealed class AtmPoints
    {
        private readonly JobProps _props;
        private readonly IModLogger _logger;
        private readonly List<CityBuildingController> _banks = new List<CityBuildingController>(16);
        private readonly List<BankSettings> _settings = new List<BankSettings>(16);
        private readonly List<string> _addresses = new List<string>(16);
        private readonly List<string> _places = new List<string>(16);        // the bank's own name, as the player reads it over the door
        private readonly List<Vector3> _doors = new List<Vector3>(16);       // the bank's door: where a machine is looked for, and where the mark goes while none stands
        private readonly List<Transform> _made = new List<Transform>(16);    // the machine, null until put up
        private readonly List<CullEntry> _culls = new List<CullEntry>(16);
        private readonly List<SolidFootprint> _solid = new List<SolidFootprint>(16);
        private readonly List<Vector3> _fronts = new List<Vector3>(16);      // where the user stands
        private readonly List<Vector3> _outward = new List<Vector3>(16);     // the way each machine faces: away from its wall
        private readonly List<int> _fails = new List<int>(16);
        private readonly List<float> _nextTry = new List<float>(16);
        private float[] _x = Array.Empty<float>(), _z = Array.Empty<float>();                // the places the mark and the nearest look read: the machine where one stands, else the door
        private float[] _frontX = Array.Empty<float>(), _frontZ = Array.Empty<float>();
        private bool[] _standing = Array.Empty<bool>();
        private CityManager _city;
        private int _next;                   // the next building of the city's list to read
        private int _cursor;                 // the bank asked next, so the first one near is not asked every time
        private int _placed;
        private bool _searched;
        private bool _failed;
        private bool _toldFault;

        public AtmPoints(JobProps props, IModLogger logger)
        {
            _props = props;
            _logger = logger;
        }

        /// <summary>The player stands at a machine's front.</summary>
        public bool InReach { get; private set; }

        /// <summary>The bank whose machine the player stands at, or -1.</summary>
        public int Near { get; private set; } = -1;

        /// <summary>Banks found in the city's list (the places machines belong at).</summary>
        public int Banks => _banks.Count;

        /// <summary>Machines standing now.</summary>
        public int Count => _placed;

        /// <summary>True once the whole list has been read.</summary>
        public bool Searched => _searched;

        public bool Failed => _failed;

        /// <summary>Banks whose frontage was asked for a machine <see cref="AtmCatalogue.RetryFast"/> times in a row without one standing (see <see cref="AtmRules.GivenUp"/>).</summary>
        public int GivenUp
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _fails.Count; i++)
                {
                    if (_made[i] == null && AtmRules.GivenUp(_fails[i]))
                    {
                        n++;
                    }
                }
                return n;
            }
        }

        /// <summary>
        /// The layer can run: the list is still being read, or it held a bank that has a machine standing or has not been given up on, and nothing failed
        /// (<see cref="AtmRules.Usable"/>). Read once a second: a walk over the banks, no allocation.
        /// </summary>
        public bool Usable => AtmRules.Usable(_searched, _banks.Count, _failed, _placed, GivenUp);

        public bool Placed(int bank) => bank >= 0 && bank < _made.Count && _made[bank] != null;

        public Vector3 Front(int bank) => _fronts[bank];

        public Vector3 Outward(int bank) => _outward[bank];

        /// <summary>The machine on the ground; the bank's door while none stands.</summary>
        public Vector3 At(int bank) => _made[bank] != null ? _made[bank].position : _doors[bank];

        /// <summary>The bank's own name over its door (never empty).</summary>
        public string Place(int bank) => _places[bank];

        public string Address(int bank) => _addresses[bank];

        public CityBuildingController Building(int bank) => _banks[bank];

        /// <summary>True when the bank's machine charges the player: another bank's (<see cref="AtmRules.Foreign"/>).</summary>
        public bool Foreign(int bank)
        {
            Lender house = BankTerms.House;
            return AtmRules.Foreign(house != null, house != null && ReferenceEquals(house.Settings, _settings[bank]));
        }

        /// <summary>The player is not on foot in the street: no machine is in reach.</summary>
        public void Away()
        {
            InReach = false;
            Near = -1;
            for (int i = 0; i < _solid.Count; i++)
            {
                _solid[i].Solid(false, Time.time);
            }
        }

        /// <summary>Once a second whatever the player is doing: only the reading of the city's list (a hundred and fifty buildings a second until it is done).</summary>
        public void Survey()
        {
            if (_failed || _searched)
            {
                return;
            }
            try
            {
                Search();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>
        /// At a press that asks where a bank is (the nearest machine, a stall's refusal): the rest of the list read at once, so it never answers "none" because the quiet reading
        /// has not got there yet. About fourteen hundred buildings, once, on a press: a null check each.
        /// </summary>
        public void Complete()
        {
            if (_failed || _searched)
            {
                return;
            }
            try
            {
                Search(int.MaxValue);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        /// <summary>Once a second while the player is on foot out of doors: the machines near put up, made solid, and which one the player stands at.</summary>
        public void Tick(Vector3 player)
        {
            if (_failed)
            {
                InReach = false;
                Near = -1;
                return;
            }
            try
            {
                if (!_searched)
                {
                    Search();
                    return;
                }
                float now = Time.unscaledTime;
                Ask(player, now);
                bool near = false;
                Near = -1;
                for (int i = 0; i < _made.Count; i++)
                {
                    if (_made[i] == null)
                    {
                        continue;
                    }
                    Vector3 offset = _fronts[i] - player;
                    float sqr = offset.x * offset.x + offset.z * offset.z;
                    if (!near && AtmRules.InReach(offset.x, offset.y, offset.z, AtmCatalogue.Reach))
                    {
                        near = true;
                        Near = i;
                    }
                    SolidFootprint solid = _solid[i];
                    bool want = solid.IsSolid ? sqr < SolidFootprint.Keep * SolidFootprint.Keep : sqr < SolidFootprint.Within * SolidFootprint.Within;
                    solid.Solid(want, Time.time);
                    Vector3 beside = _made[i].position + Vector3.Cross(Vector3.up, _outward[i]) * (AtmCatalogue.HalfWidth + 0.8f) + _outward[i] * 0.4f;
                    if (solid.Verify(Time.time, beside, _fronts[i], out bool cut, out bool kept, out bool wayRound) && Meta.Dev.Verbose)
                    {
                        _logger?.Info("Pocket check (machine solid): the pavement is " + (cut ? "cut round the machine at " : "NOT cut round the machine at ") + _addresses[i]
                                      + ", its front and the way past "
                                      + (kept && wayRound ? "can be reached: PASS" : "were lost, so the cut is taken back: FAIL") + ".");
                    }
                }
                InReach = near;
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Fail(Exception e)
        {
            _failed = true;
            InReach = false;
            Near = -1;
            _logger?.Error(e);
            if (!_toldFault)
            {
                _toldFault = true;
                _logger?.Warn("Cash on you: the cash machines are off for this session after the error above, and so is the layer: the wallet is as it was.");
            }
        }

        /// <summary>
        /// The bank nearest a point, a machine's front where one stands and the bank's door where none does: for the notice that names where to go, and the mark. -1 with no bank.
        /// </summary>
        public int NearestBank(Vector3 from)
        {
            return _banks.Count == 0 ? -1 : AtmRules.Nearest(_x, _z, null, _banks.Count, from.x, from.z, 0f);
        }

        /// <summary>The machine nearest a point within <paramref name="max"/> metres that stands now, with where its user stands and the way it faces. False if none.</summary>
        public bool NearestFront(Vector3 from, float max, out Vector3 front, out Vector3 outward)
        {
            front = default;
            outward = default;
            int i = _banks.Count == 0 ? -1 : AtmRules.Nearest(_frontX, _frontZ, _standing, _banks.Count, from.x, from.z, max);
            if (i < 0)
            {
                return false;
            }
            front = _fronts[i];
            outward = _outward[i];
            return true;
        }

        /// <summary>Everything given back: machines taken down and on the shelf, the list forgotten, so the next city reads its own.</summary>
        public void Dispose()
        {
            for (int i = 0; i < _made.Count; i++)
            {
                Take(i);
            }
            _banks.Clear();
            _settings.Clear();
            _addresses.Clear();
            _places.Clear();
            _doors.Clear();
            _made.Clear();
            _culls.Clear();
            _solid.Clear();
            _fronts.Clear();
            _outward.Clear();
            _fails.Clear();
            _nextTry.Clear();
            _x = _z = _frontX = _frontZ = Array.Empty<float>();
            _standing = Array.Empty<bool>();
            _city = null;
            _next = 0;
            _cursor = 0;
            _placed = 0;
            _searched = false;
            _failed = false;
            InReach = false;
            Near = -1;
        }

        // The machine of a bank taken down and its footprint, its cull entry and its prop given back.
        private void Take(int i)
        {
            if (i >= _made.Count || _made[i] == null)
            {
                return;
            }
            if (_culls[i] != null)
            {
                ModCulling.Remove(_culls[i]);
                _culls[i] = null;
            }
            _solid[i].Clear();
            _props.Return(_made[i]);
            _made[i] = null;
            if (i < _standing.Length)
            {
                _standing[i] = false;
            }
            _placed--;
        }

        private void Search(int most = AtmCatalogue.PerTick)
        {
            if (!PropLibrary.Settled)
            {
                return;   // the bundle is still being read: a machine put up now would be the stand-in
            }
            CityManager city = InstanceBehavior<CityManager>.Instance;
            if (city == null)
            {
                return;
            }
            if (_city != null && !ReferenceEquals(_city, city))
            {
                Dispose();   // another city: its own banks
            }
            CityBuildingController[] buildings = GameDlc.Open(city);
            if (buildings == null)
            {
                return;
            }
            _city = city;
            for (int looked = 0; looked < most && _next < buildings.Length; looked++, _next++)
            {
                CityBuildingController building = buildings[_next];
                if (building == null || building.building == null || building.building.SpecialService == null || GameMembers.Fenced(building.building)
                    || !(building.building.SpecialService.settings is BankSettings settings) || !JobSpots.DoorOf(building, out Vector3 door))
                {
                    continue;
                }
                _banks.Add(building);
                _settings.Add(Listed(building.building) ?? settings);
                _addresses.Add(building.building.Address.ToFormattedString());
                _places.Add(PlaceName(building.building.SpecialService, building.building.Address.ToFormattedString()));
                _doors.Add(door);
                _made.Add(null);
                _culls.Add(null);
                _solid.Add(new SolidFootprint());
                _fronts.Add(door);
                _outward.Add(Vector3.forward);
                _fails.Add(0);
                _nextTry.Add(0f);
            }
            if (_next < buildings.Length)
            {
                return;
            }
            _searched = true;
            int n = _banks.Count;
            _x = new float[n];
            _z = new float[n];
            _frontX = new float[n];
            _frontZ = new float[n];
            _standing = new bool[n];
            for (int i = 0; i < n; i++)
            {
                _x[i] = _doors[i].x;
                _z[i] = _doors[i].z;
            }
            _logger?.Info("Cash on you: " + n + " bank(s) in the city's list"
                          + (n == 0 ? "; no cash machine can stand, so the layer stays off." : "; a cash machine is put up beside each as the player comes near."));
        }

        // The bank's terms as the game's own list of special buildings holds them, the list the house bank is found in (BankTerms.Find). The city's scene carries copies of those records, so
        // the settings read off a building of the scene are never the same object: every machine took the fee of another bank's, the player's own bank's too.
        private static BankSettings Listed(Building own) =>
            BuildingHelper.SpecialServiceBuildings.TryGetValue(own.Address, out Building listed) && listed != null && listed.SpecialService != null
                ? listed.SpecialService.settings as BankSettings : null;

        // What is over the door: the bank's own name, else its address.
        private static string PlaceName(SpecialService service, string address)
        {
            string name = service != null ? service.businessName : null;
            if (string.IsNullOrWhiteSpace(name))
            {
                return address;
            }
            return LocalizorManager.IsLocalizedKey(name) ? name.GetLocalization() : name;
        }

        // Once a second: the machine of one bank within reach whose turn it is, a bank at a time.
        private void Ask(Vector3 player, float now)
        {
            int n = _banks.Count;
            for (int step = 0; step < n; step++)
            {
                int i = (_cursor + step) % n;
                if (_made[i] != null || now < _nextTry[i] || JobSpots.Flat(_doors[i], player) > AtmCatalogue.RetryReach)
                {
                    continue;
                }
                _cursor = (i + 1) % n;
                if (PutUp(i))
                {
                    _fails[i] = 0;
                }
                else
                {
                    _fails[i]++;
                    _nextTry[i] = now + AtmRules.RetryAfter(_fails[i]);
                }
                return;
            }
        }

        // Against the wall a step to one side of the door, facing the pavement, where nothing else stands: the first of AtmCatalogue.Along that will do. The side the help-wanted board does
        // not take first is tried first. With the two nearest alone a machine never came after a load beside a bank whose people stood there until they went home.
        private bool Find(CityBuildingController building, out Vector3 at, out Vector3 stand, out Vector3 outward)
        {
            at = default;
            stand = default;
            outward = default;
            if (!JobSpots.Front(building, out Vector3 front) || !CitySpots.Along(front, out Vector3 along))
            {
                return false;
            }
            for (int i = 0; i < AtmCatalogue.Along.Length; i++)
            {
                // Measured 0.75 m out from the wall with 0.6 m of room, so the machine's strip is inside what was found clear. The first search ray is square to the
                // wall (the rays otherwise start at a random turn, which put a machine anywhere along the wall, now and then by the bank's own door).
                Vector3 beside = front + along * AtmCatalogue.Along[i];
                if (!CitySpots.Shopfront(beside, AtmCatalogue.FromWall + 0.45f, 0.6f, out stand, out outward, CitySpots.WallBearing(beside, along)))
                {
                    continue;
                }
                at = stand - outward * 0.45f;
                if (!CitySpots.Ground(at, out float ground) || Mathf.Abs(ground - stand.y) > 0.25f || JobSpots.Flat(at, front) < 1.2f)
                {
                    continue;
                }
                at.y = ground;
                return true;
            }
            return false;
        }

        private bool PutUp(int i)
        {
            if (!Find(_banks[i], out Vector3 at, out Vector3 stand, out Vector3 outward))
            {
                return false;
            }
            Transform made = _props.Stand(AtmCatalogue.PropId, at, outward);
            if (made == null)
            {
                return false;
            }
            _made[i] = made;
            _culls[i] = ModCulling.Add(CullRules.Kind.Atm, made, at, AtmCatalogue.CullRadius);
            _fronts[i] = stand + outward * 0.5f;
            _outward[i] = outward;
            _solid[i].Fit(made, AtmCatalogue.HalfWidth, AtmCatalogue.HalfDepth, 0.95f);
            _x[i] = at.x;
            _z[i] = at.z;
            _frontX[i] = _fronts[i].x;
            _frontZ[i] = _fronts[i].z;
            _standing[i] = true;
            _placed++;
            _logger?.Info("Cash on you: a cash machine stands outside " + _places[i] + " (" + _addresses[i] + ").");
            return true;
        }
    }
}
