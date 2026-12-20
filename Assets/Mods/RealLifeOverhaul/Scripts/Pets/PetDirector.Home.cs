using System;
using System.Collections.Generic;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.Floors;
using RealLifeOverhaul.GameUi;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// The pets at home, while the player is in the home with them: each animal's body at its own place (a bed, a cage, a perch), their things about the flat (the bowls, the
    /// food bag, the litter tray, the scratching post, the toys), a mind a second for each that sends it to rest, to its bowl, about the flat or to the player by its needs and
    /// its traits, and the game's own panel at the nearest one with what the player can do for it by hand. Everything is made when the player comes in and taken away when they
    /// leave; nothing of it exists while they are elsewhere.
    /// </summary>
    public sealed partial class PetDirector
    {
        private const int MaxSpots = 12;
        private const int HomeTries = 6;           // seconds a home is looked at for clear floor before it is given up for this visit
        private const float SpotRoom = 0.45f;      // metres of clear floor round a place
        private const float SpotApart = 1.1f;
        private const float PanelReach = 2.4f;     // metres from an animal at which its panel comes up
        private const float StandHeight = 0.55f;   // the low table a small cage stands on
        private const float BirdStand = 0.75f;
        private const float ParrotPerch = 1.067f;  // where a parrot's feet are on its perch (PropAssets/README.md)
        private const float BudgiePerch = 0.272f;  // ...and a budgie's in its cage
        private const float CageFloor = 0.095f;    // ...and a hamster's
        private const float BedReach = 0.31f;      // the cushion pet_bed: how far out it reaches, how high its top is
        private const float BedTop = 0.046f;
        private const float BowlSide = 0.11f;      // the food's bowl is this far to one side of pet_bowls' middle, the water's to the other
        private const float TendSeconds = 2.6f;    // the player is down beside the animal this long for one thing done

        private const int PanelNone = 0, PanelPet = 1, PanelDesk = 2, PanelWalk = 3, PanelGroom = 4;

        // What an animal does where it is sent.
        [Flags]
        private enum There : byte
        {
            Nothing = 0,
            Sniff = 1,       // at the floor
            Eat = 2,         // from its bowl
            Look = 4,        // at the player, turned to them
            Run = 8          // in its wheel
        }

        private sealed class HomeBody
        {
            public PetRecord Pet;
            public PetBody Body;
            public readonly List<Transform> Things = new List<Transform>(6);   // what is its alone: its bed or cage, its toys
            public Vector3 Own;          // its own place: its bed, its cage, its perch
            public float OwnYaw;
            public bool Going;           // on its way somewhere: what follows is done when it is there
            public PetPose Then;
            public float ThenFor, ThenYaw;   // how long, and the way it turns there (not a number: as it came)
            public There ThenDo;
        }

        // Where a hamster sits in its cage and where its wheel is, in the cage's own frame (PropAssets/scripts/make_pets.py, cage).
        private static readonly Vector3[] CageSpots = { new Vector3(-0.12f, 0f, 0.075f), new Vector3(0f, 0f, 0.08f), new Vector3(0.11f, 0f, 0.075f), new Vector3(-0.02f, 0f, 0f) };
        private static readonly Vector3 Wheel = new Vector3(0.142f, 0.009f, -0.065f);

        private readonly List<HomeBody> _homeBodies = new List<HomeBody>(PetCatalogue.MostPets);
        private readonly List<Transform> _homeThings = new List<Transform>(16);
        private readonly Vector3[] _spots = new Vector3[MaxSpots];
        private readonly System.Random _draw = new System.Random();
        private Transform _world;        // everything the pets put in the world hangs here, at the world's own origin
        private int _spotCount, _spotNext, _homeAgent, _homeFails;
        private Vector3 _entry, _bowl;   // where the player came in, for the whole of a visit, so that things set up again are where they were; the bowls
        private Transform _bag;          // the food bag beside the bowls
        private bool _homeUp, _homeDirty, _hasBowl, _bagOut, _hasEntry, _homeToldFail;
        private float _tendUntil, _bowlYaw;
        private int _tendPet;

        // The one panel of the pets (the game's own box): at an animal at home, at a place's desk, with the dog on a walk, at a customer's dog in the shop.
        private DoorPanel _panel;
        private readonly Action[] _press = new Action[WorldPanel.Slots];
        private Func<string> _panelWhat;
        private string _panelWords = string.Empty;
        private int _panelOwner, _panelState = int.MinValue, _panelPet, _panelPage;

        /// <summary>True while a panel of the pets' is up, and in the frame its button ran (World/NearbyInteraction leaves the key alone).</summary>
        public static bool TakesInteractKey => Instance != null && Instance._panel != null && Instance._panel.TakesKey;

        private void InitHome()
        {
            _world = new GameObject("RealLifeOverhaul Pets").transform;
            _world.SetParent(transform, false);
            _world.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _panel = new DoorPanel(Logger, "Pets check (panel)");
            for (int i = 0; i < WorldPanel.Slots; i++)
            {
                int slot = i;
                _press[i] = _panel.Press(() => Pressed(slot));
            }
            _panelWhat = () => _panelWords;
        }

        // Nothing else has the player's attention or their key: no menu, no conversation, no panel of the home's other people.
        private static bool CanAct()
        {
            return !ThirdPersonCamera.IsUiOpen() && DialogController.current == null && !JobDirector.TakesInteractKey && !FamilyDirector.TakesInteractKey
                   && !HomeDirector.TakesInteractKey && !Roommates.RoommateDirector.TakesInteractKey && !GameMembers.PlayerDead;
        }

        private void Pressed(int slot)
        {
            switch (_panelOwner)
            {
                case PanelPet:
                    PetPressed(slot);
                    break;
                case PanelDesk:
                    DeskPressed(slot);
                    break;
                case PanelWalk:
                    WalkPressed(slot);
                    break;
                case PanelGroom:
                    GroomPressed(slot);
                    break;
            }
            _panelState = int.MinValue;   // what was pressed may have changed what the panel says
        }

        // The panel is one owner's at a time: taking it for another clears what the last one wrote.
        private WorldPanel TakePanel(int owner)
        {
            if (_panelOwner != owner)
            {
                HidePanel("another thing is nearer");
                _panelOwner = owner;
                _panelState = int.MinValue;
                _panel.Panel.Follow = null;
            }
            return _panel.Panel;
        }

        private void HidePanel(string why)
        {
            if (_panelOwner != PanelNone)
            {
                _panel.Panel.Follow = null;
                _panel.Hide(why);
                _panelOwner = PanelNone;
                _panelState = int.MinValue;
            }
        }

        private void DropPanel(int owner, string why)
        {
            if (_panelOwner == owner)
            {
                HidePanel(why);
            }
        }

        // ---- the home, once a second

        private void HomeLook()
        {
            Transform player = PetGame.PlayerBody;
            bool wanted = Mine && _s.Pets.Count > 0 && player != null && PetGame.InHome(_home) && !FloorsDirector.GoingIn;
            if (!wanted)
            {
                if (_homeUp)
                {
                    HomeDown("the player is not at home");
                }
                _homeFails = 0;
                _homeToldFail = false;
                _hasEntry = false;
                DropPanel(PanelPet, "the player is not at home");
                return;
            }
            if (_homeUp && _homeDirty)
            {
                HomeDown("the home's animals changed");
            }
            if (!_homeUp)
            {
                if (!PropLibrary.Ready || _homeFails >= HomeTries)
                {
                    return;
                }
                if (!HomeUp(player))
                {
                    _hasEntry = false;   // the next try is from where the player stands then
                    _homeFails++;
                    if (_homeFails >= HomeTries && !_homeToldFail)
                    {
                        _homeToldFail = true;
                        Logger?.Info("Pets check (home): no clear floor on a navigation mesh was found in this home, so the animals are not shown here (they still live here): FAIL.");
                    }
                    return;
                }
            }
            Bag();
            Minds(player);
            PetPanel(player);
        }

        // The bag stands beside the bowls while there is a meal in the cupboard. It alone comes and goes with it, whoever took the last one or brought more: nothing else is moved.
        private void Bag()
        {
            bool wanted = _hasBowl && _s.Meals > 0;
            if (wanted == _bagOut)
            {
                return;
            }
            _bagOut = wanted;
            if (wanted)
            {
                _bag = Thing(_homeThings, "pet_food_bag", _bowl + Quaternion.Euler(0f, _bowlYaw, 0f) * new Vector3(0.5f, 0f, -0.05f), _bowlYaw + 20f);
            }
            else if (_bag != null)
            {
                _homeThings.Remove(_bag);
                Destroy(_bag.gameObject);
                _bag = null;
            }
        }

        private void HomeChanged()
        {
            _homeDirty = true;
        }

        // The home is set up from where the player stood as they came in: places on clear floor in rings round them, then each animal's things on them.
        private bool HomeUp(Transform player)
        {
            if (!_hasEntry)
            {
                _entry = player.position;
                _hasEntry = true;
            }
            _spotCount = _spotNext = 0;
            _homeAgent = -1;
            for (int ring = 0; ring < 4 && _spotCount < MaxSpots; ring++)
            {
                float radius = 2.1f + ring * 1.25f;
                for (int i = 0; i < 10 && _spotCount < MaxSpots; i++)
                {
                    float angle = (i + ring * 0.37f) * Mathf.PI / 5f;
                    Vector3 near = _entry + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    if (!FamilyPlaces.Floor(near, _entry, SpotRoom, 0.5f, out Vector3 spot, out int type) || (_homeAgent >= 0 && type != _homeAgent)
                        || CitySpots.Flat(spot - _entry) < 1.3f * 1.3f || Taken(spot))
                    {
                        continue;
                    }
                    _homeAgent = type;
                    _spots[_spotCount++] = PetBody.FloorAt(spot);
                }
            }
            if (_spotCount == 0)
            {
                return false;
            }
            _homeUp = true;
            _homeDirty = false;
            bool fed = false, litter = false;
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetSpecies species = _s.Pets[i].Species;
                fed |= species == PetSpecies.Dog || species == PetSpecies.Cat;
            }
            _hasBowl = fed;
            if (fed)
            {
                _bowl = NextSpot();
                _bowlYaw = YawTo(_bowl, _entry);
                Thing(_homeThings, "pet_bowls", _bowl, _bowlYaw);
            }
            Bag();
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                PetRecord p = _s.Pets[i];
                if (p.Id == _walkPet)
                {
                    continue;   // on the lead: it has its body already
                }
                Settle(p, ref litter);
            }
            if (Verbose)
            {
                int built = 0;
                for (int i = 0; i < _homeBodies.Count; i++)
                {
                    built += _homeBodies[i].Body != null && _homeBodies[i].Body.Built ? 1 : 0;
                }
                Logger?.Info("Pets check (home): " + built + " of " + _homeBodies.Count + " animals stand in the home with " + _homeThings.Count + " of their things on "
                             + _spotCount + " places of clear floor: " + (built == _homeBodies.Count && _homeBodies.Count > 0 ? "PASS" : "FAIL") + ".");
            }
            return true;
        }

        private bool Taken(Vector3 spot)
        {
            for (int i = 0; i < _spotCount; i++)
            {
                if (CitySpots.Flat(_spots[i] - spot) < SpotApart * SpotApart)
                {
                    return true;
                }
            }
            return false;
        }

        // The places are handed out in turn; a home with few has its things share them, a step apart.
        private Vector3 NextSpot()
        {
            Vector3 spot = _spots[_spotNext % _spotCount];
            int lap = _spotNext / _spotCount;
            _spotNext++;
            return lap == 0 ? spot : spot + new Vector3(0.45f * lap, 0f, -0.35f * lap);
        }

        private static float YawTo(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        // One animal's own things and its body at them.
        private void Settle(PetRecord p, ref bool litter)
        {
            PetKindDef d = p.Def;
            int before = _homeThings.Count;
            Vector3 own = NextSpot();
            float yaw = YawTo(own, _entry);
            Vector3 at = own;
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            bool bed = d.Species == PetSpecies.Dog || d.Species == PetSpecies.Cat;
            float bedSize = bed ? Mathf.Clamp(PetRig.Of(d.Rig).Length / 0.42f, 0.9f, 1.55f) : 0f;   // a cushion as big as the animal
            if (bed)
            {
                Thing(_homeThings, "pet_bed", own, yaw, bedSize);
                at.y += BedTop * bedSize;
            }
            switch (d.Species)
            {
                case PetSpecies.Dog:
                    if (p.Toys > 0)
                    {
                        Thing(_homeThings, "pet_ball", own + turn * new Vector3(0.55f, 0f, 0.2f), yaw);
                    }
                    if (p.Toys > 1)
                    {
                        Thing(_homeThings, "pet_bone", own + turn * new Vector3(-0.5f, 0f, 0.3f), yaw + 40f);
                    }
                    break;
                case PetSpecies.Cat:
                    if (p.Toys > 0)
                    {
                        Thing(_homeThings, "pet_scratch_post", own + turn * new Vector3(0.6f, 0f, 0f), yaw);
                    }
                    if (p.Toys > 1)
                    {
                        Thing(_homeThings, "pet_ball", own + turn * new Vector3(-0.45f, 0f, 0.25f), yaw);
                    }
                    break;
                default:
                    at = Housing(_homeThings, d, own, yaw);
                    break;
            }
            PetBody body = MakeBody(d, p, at, yaw, _homeAgent);
            body.Cushion(own, BedReach * bedSize, BedTop * bedSize);
            var settled = new HomeBody { Pet = p, Body = body, Own = bed ? own : at, OwnYaw = yaw };
            for (int i = before; i < _homeThings.Count; i++)
            {
                settled.Things.Add(_homeThings[i]);
            }
            _homeBodies.Add(settled);
            if (d.Species == PetSpecies.Cat && !litter)
            {
                litter = true;   // one tray for all the cats
                Vector3 tray = NextSpot();
                Thing(_homeThings, "pet_litter", tray, YawTo(tray, _entry));
            }
            bool greets = bed && PetRules.BondLevel(p.Bond) >= 2 && p.Ill != (int)PetIllness.Serious;
            body.Halt(greets ? 0.5f : 4f + (float)_draw.NextDouble() * 6f, greets ? PetPose.Stand : PetPose.Lie);
        }

        // Where a small animal lives, at a place on the floor: the hamster's cage on a low table, the budgie's cage on a taller one, the parrot's perch. The answer is
        // where the animal itself is: in the cage, on the perch. A dog or a cat has no such thing and is on the floor.
        private Vector3 Housing(List<Transform> into, PetKindDef d, Vector3 own, float yaw)
        {
            if (d.Species == PetSpecies.Hamster)
            {
                Stand(into, own, yaw, StandHeight, 0.6f, 0.42f);
                Thing(into, "pet_cage", own + Vector3.up * StandHeight, yaw);
                return own + Vector3.up * (StandHeight + CageFloor);
            }
            if (d.Species != PetSpecies.Bird)
            {
                return own;
            }
            if (d.Id == "parrot")
            {
                Thing(into, "pet_perch", own, yaw);
                return own + Vector3.up * ParrotPerch;
            }
            Stand(into, own, yaw, BirdStand, 0.5f, 0.42f);
            Thing(into, "pet_birdcage", own + Vector3.up * BirdStand, yaw);
            return own + Vector3.up * (BirdStand + BudgiePerch);
        }

        // A plain low table for a small cage: three pieces of wood.
        private void Stand(List<Transform> into, Vector3 at, float yaw, float height, float width, float depth)
        {
            Material wood = Shapes.Paint(new Color(0.42f, 0.30f, 0.20f));
            if (wood == null)
            {
                return;
            }
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Transform top = Shapes.Piece("pet stand", _world, Shapes.Cube, wood, at + Vector3.up * (height - 0.02f), new Vector3(width, 0.04f, depth));
            top.rotation = turn;
            into.Add(top);
            for (int i = 0; i < 2; i++)
            {
                float x = (i == 0 ? -1f : 1f) * (width * 0.5f - 0.03f);
                Transform side = Shapes.Piece("pet stand", _world, Shapes.Cube, wood, at + turn * new Vector3(x, (height - 0.04f) * 0.5f, 0f), new Vector3(0.04f, height - 0.04f, depth * 0.9f));
                side.rotation = turn;
                into.Add(side);
            }
        }

        private Transform Thing(List<Transform> into, string id, Vector3 at, float yaw, float scale = 1f)
        {
            if (!PropLibrary.TryGet(id, out Mesh mesh, out Material material) || mesh == null)
            {
                return null;
            }
            Transform thing = Shapes.Piece(id, _world, mesh, material, at, Vector3.one * scale);
            thing.rotation = Quaternion.Euler(0f, yaw, 0f);
            into.Add(thing);
            return thing;
        }

        /// <summary>A body for an animal of a kind, at a place; its model is asked of the prop library now and again a second later while the library is still reading.</summary>
        internal PetBody MakeBody(PetKindDef def, PetRecord pet, Vector3 at, float yaw, int agentType)
        {
            var made = new GameObject("RealLifeOverhaul Pet");
            made.transform.SetParent(_world, false);
            PetBody body = made.AddComponent<PetBody>();
            body.Pet = pet;
            body.Def = def;
            body.AgentType = agentType;
            body.MoodTier = pet != null ? PetRules.MoodTier(PetRules.Mood(pet)) : 2;
            body.Place(at, yaw);
            body.Build(def);
            return body;
        }

        private static void Unmake(PetBody body)
        {
            if (body != null)
            {
                body.Gone = true;
                Destroy(body.gameObject);
            }
        }

        private void HomeDown(string why)
        {
            DropPanel(PanelPet, why);
            if (!_homeUp && _homeBodies.Count == 0 && _homeThings.Count == 0)
            {
                return;
            }
            for (int i = 0; i < _homeBodies.Count; i++)
            {
                Unmake(_homeBodies[i].Body);
            }
            _homeBodies.Clear();
            for (int i = 0; i < _homeThings.Count; i++)
            {
                if (_homeThings[i] != null)
                {
                    Destroy(_homeThings[i].gameObject);
                }
            }
            _homeThings.Clear();
            _bag = null;
            _bagOut = false;
            _hasBowl = false;
            _homeUp = false;
            _homeDirty = false;
            _spotCount = 0;
            if (_tendPet != 0)
            {
                _tendPet = 0;
                _hands?.Release();
            }
            if (Verbose)
            {
                Logger?.Info("Pets: the home's animals and their things are put away (" + why + ").");
            }
        }

        private HomeBody BodyOf(int petId)
        {
            for (int i = 0; i < _homeBodies.Count; i++)
            {
                if (_homeBodies[i].Pet.Id == petId)
                {
                    return _homeBodies[i];
                }
            }
            return null;
        }

        // An animal that is gone for good: its body and what was its alone; the others and their things stay as they are.
        private void RemoveBody(int petId)
        {
            HomeBody body = BodyOf(petId);
            if (body != null)
            {
                Unmake(body.Body);
                _homeBodies.Remove(body);
                for (int i = 0; i < body.Things.Count; i++)
                {
                    _homeThings.Remove(body.Things[i]);
                }
                Clear(body.Things);
            }
        }

        // ---- what each animal does, left to itself: one decision when it has nothing to do

        private void Minds(Transform player)
        {
            int hour = PetGame.Hour;
            float now = Time.time;
            for (int i = 0; i < _homeBodies.Count; i++)
            {
                HomeBody h = _homeBodies[i];
                PetBody b = h.Body;
                if (b == null)
                {
                    continue;
                }
                if (!b.Built)
                {
                    b.Build(h.Pet.Def);
                    continue;
                }
                PetRecord p = h.Pet;
                b.MoodTier = PetRules.MoodTier(PetRules.Mood(p));
                if (h.Going)
                {
                    if (b.Arrived)
                    {
                        Arrived(h, player);
                    }
                    continue;
                }
                if (b.Rest > 0f || (_tendPet == p.Id && now < _tendUntil))
                {
                    continue;
                }
                b.Sniffing = b.AtBowl = false;
                b.Lively = false;
                b.Look = null;
                bool near = CitySpots.Flat(player.position - b.transform.position) < 6f * 6f;
                PetWish wish = PetRules.Wish(p, hour, near, _draw.Next(1000));
                float speed = p.Def.Speed;
                switch (wish)
                {
                    case PetWish.Stay:
                        if (p.Species == PetSpecies.Hamster)
                        {
                            // About its cage, and into its wheel: most of all at night.
                            bool run = !b.Running && _draw.Next(100) < (hour >= 21 || hour < 7 ? 60 : 25);
                            Vector3 spot = run ? Wheel : CageSpots[_draw.Next(CageSpots.Length)];
                            h.Going = true;
                            h.Then = PetPose.Stand;
                            h.ThenFor = run ? 5f + (float)_draw.NextDouble() * 8f : 2f + (float)_draw.NextDouble() * 6f;
                            h.ThenDo = run ? There.Run : There.Nothing;
                            h.ThenYaw = run ? h.OwnYaw - 90f : float.NaN;
                            b.Nudge(h.Own + Quaternion.Euler(0f, h.OwnYaw, 0f) * spot, 0.25f);
                        }
                        else
                        {
                            b.Lively = _draw.Next(100) < 18 + b.MoodTier * 6;   // a flutter now and then, more when it is happy
                            b.Rest = b.Lively ? 1.5f : 3f + (float)_draw.NextDouble() * 5f;
                        }
                        break;
                    case PetWish.Eat:
                        Send(h, _hasBowl ? _bowl + (h.Own - _bowl).normalized * (0.3f + PetRig.Of(p.Def.Rig).Length * 0.4f) : h.Own, speed, PetPose.Sit, 10f, There.Look);
                        break;
                    case PetWish.Come:
                        Vector3 beside = player.position + (b.transform.position - player.position).normalized * 0.95f;
                        Send(h, beside, speed * 1.7f, PetPose.Sit, 7f, There.Look);
                        break;
                    case PetWish.Wander:
                        Send(h, _spots[_draw.Next(_spotCount)], speed, _draw.Next(2) == 0 ? PetPose.Sit : PetPose.Stand, 4f + (float)_draw.NextDouble() * 8f,
                            _draw.Next(3) == 0 ? There.Sniff : There.Nothing);
                        break;
                    case PetWish.Play:
                        b.Lively = true;
                        b.Halt(4f, PetPose.Stand);
                        break;
                    case PetWish.Hide:
                        Send(h, Farthest(player.position), speed, PetPose.Lie, 18f, There.Nothing);
                        break;
                    default:
                        Send(h, h.Own, speed, PetPose.Lie, 20f + (float)_draw.NextDouble() * 30f, There.Nothing, h.OwnYaw);
                        break;
                }
            }
        }

        private Vector3 Farthest(Vector3 from)
        {
            Vector3 best = _spots[0];
            float most = -1f;
            for (int i = 0; i < _spotCount; i++)
            {
                float d = CitySpots.Flat(_spots[i] - from);
                if (d > most)
                {
                    most = d;
                    best = _spots[i];
                }
            }
            return best;
        }

        // Sets an animal off for a place; what it does there waits until it is there. With no way there it sits a while where it is.
        private void Send(HomeBody h, Vector3 goal, float speed, PetPose then, float seconds, There what, float yaw = float.NaN)
        {
            PetBody b = h.Body;
            h.Then = then;
            h.ThenFor = seconds;
            h.ThenDo = what;
            h.ThenYaw = yaw;
            if (CitySpots.Flat(goal - b.transform.position) < 0.15f * 0.15f)
            {
                Arrived(h, PetGame.PlayerBody);
                return;
            }
            if (!b.GoTo(goal, speed))
            {
                b.Halt(4f, PetPose.Sit);
                return;
            }
            h.Going = true;
        }

        private static void Arrived(HomeBody h, Transform player)
        {
            PetBody b = h.Body;
            h.Going = false;
            b.Halt(h.ThenFor, h.Then);
            b.AtBowl = (h.ThenDo & There.Eat) != 0;
            b.Sniffing = (h.ThenDo & (There.Eat | There.Sniff)) != 0;
            b.Running = (h.ThenDo & There.Run) != 0;
            bool look = (h.ThenDo & There.Look) != 0 && player != null;
            b.Look = look ? player : null;
            float yaw = look ? YawTo(b.transform.position, player.position) : h.ThenYaw;
            if (!float.IsNaN(yaw))
            {
                b.Face(yaw);
            }
        }

        // ---- the panel at the nearest animal: what the player does for it by hand

        private void PetPanel(Transform player)
        {
            HomeBody nearest = null;
            float best = PanelReach * PanelReach;
            for (int i = 0; i < _homeBodies.Count; i++)
            {
                HomeBody h = _homeBodies[i];
                if (h.Body == null || !h.Body.Built)
                {
                    continue;
                }
                float d = CitySpots.Flat(h.Body.transform.position - player.position);
                if (d < best)
                {
                    best = d;
                    nearest = h;
                }
            }
            if (nearest == null || _walkPet != 0 || !CanAct())
            {
                DropPanel(PanelPet, nearest == null ? "no animal is near" : "something else has the player's attention");
                return;
            }
            PetRecord p = nearest.Pet;
            WorldPanel panel = TakePanel(PanelPet);
            if (_panelPet != p.Id)
            {
                _panelPet = p.Id;
                _panelPage = 0;
                _panelState = int.MinValue;
            }
            int mood = PetRules.MoodTier(PetRules.Mood(p));
            bool dirty = p.Mess >= PetCatalogue.CleanBelow;
            int state = p.Id * 4096 + _panelPage * 2048 + mood * 256 + (dirty ? 128 : 0) + (p.Food < PetCatalogue.HungryBelow ? 64 : 0) + (p.Ill & 3) * 16 + Math.Min(15, _s.Meals);
            if (state != _panelState)
            {
                _panelState = state;
                string needs = p.Ill != 0 ? PetText.IllName(p.Ill) : p.Food < 35 ? PetText.T("reallife_pet_panel_hungry") : dirty ? PetText.T("reallife_pet_panel_mess")
                    : p.Fun < 35 ? PetText.T("reallife_pet_panel_bored") : PetText.T("reallife_pet_panel_content");
                panel.Lines(PetText.Fill("reallife_pet_panel_title", "name", p.Name, "kind", PetText.KindName(p.Kind)), PetText.MoodName(mood), needs,
                    p.Ill != 0 || p.Food < 35 ? WorldPanel.Yellow() : WorldPanel.White());
                for (int slot = 0; slot < 3; slot++)
                {
                    PetAct act = PetRules.Action(p.Def, p.Mess, _panelPage, slot);
                    panel.Button(slot, act != PetAct.None ? ActKeys[(int)act] : null, _press[slot], true, slot == 0);
                }
                panel.Button(3, _panelPage == 0 ? "reallife_pet_button_more" : "reallife_pet_button_back", _press[3], true, false);
                _panelWords = "the panel at " + p.Name + ", page " + (_panelPage + 1);
            }
            panel.Follow = nearest.Body.transform;
            panel.FollowLift = Mathf.Max(0.5f, p.Def.Size + 0.45f);
            _panel.Show(nearest.Body.transform.position, player.position, p.Def.Size + 0.45f, _panelWhat);
        }

        // The buttons' keys, by the act's number.
        private static readonly string[] ActKeys =
        {
            null, "reallife_pet_button_feed", "reallife_pet_button_play", "reallife_pet_button_groom", "reallife_pet_button_clean", "reallife_pet_button_train",
            "reallife_pet_button_stroke", "reallife_pet_button_walk"
        };

        private static readonly string[] DoneKeys =
        {
            null, "reallife_pet_done_feed", "reallife_pet_done_play", "reallife_pet_done_groom", "reallife_pet_done_clean", "reallife_pet_done_train",
            "reallife_pet_done_stroke", null
        };

        private void PetPressed(int slot)
        {
            PetRecord p = Mine ? _s.Find(_panelPet) : null;
            if (p == null)
            {
                return;
            }
            if (slot == 3)
            {
                _panelPage ^= 1;
                return;
            }
            PetAct act = PetRules.Action(p.Def, p.Mess, _panelPage, slot);
            if (act != PetAct.None)
            {
                Tend(p, act);
            }
        }

        /// <summary>The player does one thing for a pet by hand: the rule says what came of it, the notice says so, and the animal and the player are seen doing it.</summary>
        internal PetResult Tend(PetRecord p, PetAct act)
        {
            if (act == PetAct.Walk)
            {
                return StartWalk(p);
            }
            int day = PetGame.Day;
            bool meal = act == PetAct.Feed && p.Food < PetCatalogue.HungryBelow && TakeMeal();
            int bondBefore = PetRules.BondLevel(p.Bond);
            PetResult result = PetRules.Do(p, act, day, PetGame.Stamp, meal);
            if (result != PetResult.Done)
            {
                PetText.Say(NotificationType.Info, PetText.ResultKey(result), "name", p.Name);
                return result;
            }
            PetText.Say(NotificationType.Info, DoneKeys[(int)act], "name", p.Name);
            if (PetRules.BondLevel(p.Bond) > bondBefore)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_bond", "name", p.Name, "bond", PetText.BondName(PetRules.BondLevel(p.Bond)));
            }
            Shown(p, act);
            if (Verbose)
            {
                Logger?.Info("Pets check (care): " + act + " for " + p.Name + ": food " + p.Food + ", fun " + p.Fun + ", coat " + p.Coat + ", mess " + p.Mess + ", bond " + p.Bond
                             + ", training " + p.Training + ", " + _s.Meals + " meals left: PASS.");
            }
            Touch();
            return result;
        }

        // What is seen of it: the player down on a knee beside the animal, the animal at its bowl, at play, or sitting still for the brush.
        private void Shown(PetRecord p, PetAct act)
        {
            HomeBody h = BodyOf(p.Id);
            Transform player = PetGame.PlayerBody;
            if (h == null || h.Body == null || !h.Body.Built || player == null)
            {
                return;
            }
            PetBody b = h.Body;
            bool walks = p.Species == PetSpecies.Dog || p.Species == PetSpecies.Cat;
            h.Going = false;
            _tendPet = p.Id;
            _tendUntil = Time.time + TendSeconds + 4f;
            switch (act)
            {
                case PetAct.Feed:
                    if (walks && _hasBowl)
                    {
                        // At the front of the bowls with its nose over one of them: two that are fed one after the other have a bowl each.
                        float side = (_homeBodies.IndexOf(h) & 1) == 0 ? BowlSide : -BowlSide;
                        Vector3 front = _bowl + Quaternion.Euler(0f, _bowlYaw, 0f) * new Vector3(side, 0f, PetRig.Of(p.Def.Rig).Eat[1]);
                        Send(h, front, p.Def.Speed * 1.8f, PetPose.Stand, 8f, There.Eat, _bowlYaw + 180f);
                    }
                    else
                    {
                        b.Lively = true;
                        b.Rest = 3f;
                    }
                    break;
                case PetAct.Play:
                    Attend(b, player, 5f, PetPose.Stand, walks);
                    b.Lively = true;
                    break;
                case PetAct.Train:
                    Attend(b, player, 6f, p.Training % 12 < 6 ? PetPose.Sit : PetPose.Lie, walks);
                    break;
                case PetAct.Groom:
                case PetAct.Stroke:
                    Attend(b, player, 6f, PetPose.Sit, walks);
                    break;
            }
            if (act != PetAct.Clean && ClipLibrary.Has(SceneClips.Kneel) && CitySpots.Flat(player.position - b.transform.position) < 1.6f * 1.6f)
            {
                _hands.Hold(TendSeconds);
                _hands.Clip(SceneClips.Kneel);
            }
        }

        // It stops what it was at, turned to the player and looking up at them (a bird on its perch and a hamster only look).
        private static void Attend(PetBody b, Transform player, float seconds, PetPose pose, bool turns)
        {
            b.Halt(seconds, pose);
            b.Sniffing = b.AtBowl = b.Lively = false;
            b.Look = player;
            if (turns)
            {
                b.Face(YawTo(b.transform.position, player.position));
            }
        }
    }
}
