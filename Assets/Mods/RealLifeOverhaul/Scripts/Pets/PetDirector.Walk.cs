using System;
using Helpers;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.GameUi;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// A walk with a dog: started by hand at the dog at home, the dog on a lead beside the player from then on. Out in the street the metres count, the dog stops to sniff
    /// now and then (waiting for it does it good), the walk's sights are told, and another owner out with a dog (one of the city's, CityLife's DogWalkActivity) is met when
    /// the two come near. It ends on coming home, or by hand anywhere: the dog then trots off home. The city's own dog walkers take their dogs from the small pool kept here.
    /// All of it runs from the director's second; the bodies move themselves.
    /// </summary>
    public sealed partial class PetDirector
    {
        private const float StepMost = 5f;        // metres in a second: more is a jump of the game's, not a walk
        private const float MeetReach = 5.5f;     // metres between the player and another owner's dog that is a meeting
        private const float MeetSeconds = 7f;
        private const float MeetAgain = 90f;      // seconds before the same owner is met again
        private const float PartSeconds = 25f;    // a dog sent home is gone from the street by then
        private static readonly Vector3 HeelSide = new Vector3(0.75f, 0f, 0.35f);

        private int _walkPet;                     // the dog out with the player, 0 for none
        private PetBody _walkBody;
        private Transform _grip;                  // the lead's handle in the player's hand
        private Vector3 _walkLast;
        private float _walkMetres, _walkNextStop, _walkNextMeet, _sniffUntil, _walkStill, _nextSight, _meetUntil;
        private int _walkStops, _walkMeets, _walkSights, _walkShownTens = -1, _walkCounted;
        private bool _walkOut, _walkHidden, _walkWaited, _cardTried;
        private ShiftCard _walkCard;
        private string _walkTitle, _walkLine;
        private PetBody _parting;                 // a dog trotting off home after a walk ended in the street
        private float _partingUntil;

        // The city's dogs: a body a walker, made at first need and kept hidden between walks.
        private readonly PetBody[] _cityDogs = new PetBody[PetCatalogue.WalkCityMost];
        private readonly bool[] _cityOut = new bool[PetCatalogue.WalkCityMost];
        private readonly float[] _cityMet = new float[PetCatalogue.WalkCityMost];

        private void InitWalk()
        {
            for (int i = 0; i < _cityMet.Length; i++)
            {
                _cityMet[i] = -MeetAgain;
            }
        }

        /// <summary>True while a dog is out on its lead with the player.</summary>
        public bool Walking => _walkPet != 0;

        // ---- the start, by hand at the dog

        private PetResult StartWalk(PetRecord p)
        {
            HomeBody h = BodyOf(p.Id);
            Transform player = PetGame.PlayerBody;
            if (!PetRules.Walkable(p.Def) || _walkPet != 0 || h == null || h.Body == null || !h.Body.Built || player == null)
            {
                return PetResult.NoWalk;
            }
            if (p.Ill == (int)PetIllness.Serious || p.Food < 10)
            {
                PetResult no = p.Ill == (int)PetIllness.Serious ? PetResult.Ill : PetResult.Tired;
                PetText.Say(NotificationType.Info, PetText.ResultKey(no), "name", p.Name);
                return no;
            }
            _homeBodies.Remove(h);
            _walkBody = h.Body;
            _walkPet = p.Id;
            _walkBody.Sniffing = false;
            _walkBody.Lively = true;
            _walkBody.Look = null;
            _walkBody.AgentType = NavMeshHelperIds.Npc;
            _walkBody.Heel(player, HeelSide, PetGame.PlayerHand());
            Grip();
            _walkLast = player.position;
            _walkMetres = 0f;
            _walkNextStop = PetCatalogue.StopEvery;
            _walkNextMeet = PetCatalogue.MeetEvery * 0.5f;
            _walkStops = _walkMeets = _walkSights = _walkCounted = 0;
            _walkShownTens = -1;
            _walkOut = _walkHidden = _walkWaited = false;
            _walkStill = 0f;
            _nextSight = Time.time + 30f;
            _tendPet = 0;
            _hands.Release();
            DropPanel(PanelPet, "the walk begins");
            PetText.Say(NotificationType.Info, (_s.Told & PetRules.ToldWalk) == 0 ? "reallife_pet_walk_first" : "reallife_pet_walk_begun", "name", p.Name,
                "n", PetText.Whole(PetCatalogue.WalkMetres));
            _s.Told |= PetRules.ToldWalk;
            if (Verbose)
            {
                Logger?.Info("Pets check (walk): " + p.Name + " is on the lead beside the player, the lead " + (_grip != null ? "with its handle in their hand" : "from their hand")
                             + ": PASS.");
            }
            Touch();
            return PetResult.Done;
        }

        // The lead's handle in the hand that holds it, made again when the game has rebuilt the player's body.
        private void Grip()
        {
            Transform hand = PetGame.PlayerHand();
            if (_grip != null || hand == null || !PropLibrary.TryGet("pet_lead_grip", out Mesh mesh, out Material material) || mesh == null)
            {
                return;
            }
            _grip = Shapes.Piece("pet_lead_grip", hand, mesh, material, Vector3.zero, Vector3.one);
            Vector3 scale = hand.lossyScale;
            _grip.localScale = new Vector3(1f / Mathf.Max(0.01f, scale.x), 1f / Mathf.Max(0.01f, scale.y), 1f / Mathf.Max(0.01f, scale.z));
        }

        // ---- the walk, once a second

        private void WalkLook()
        {
            float now = Time.time;
            if (_parting != null && (now >= _partingUntil || (_parting.Arrived && !CitySpots.InView(_parting.transform.position))))
            {
                Unmake(_parting);
                _parting = null;
            }
            if (_walkPet == 0)
            {
                return;
            }
            PetRecord p = Mine ? _s.Find(_walkPet) : null;
            if (p == null || _walkBody == null)
            {
                EndWalk(false, "the dog is no longer here");
                return;
            }
            Transform player = PetGame.PlayerBody;
            if (player == null)
            {
                return;
            }
            bool inside = BuildingManager.IsInsideBuilding;
            bool home = inside && PetGame.AtHome();
            if (_walkOut && home)
            {
                EndWalk(true, "home again");
                return;
            }
            // In somebody else's building or in a car the dog is not seen: it waits at the door, or rides along. At the shelter, the pet shop and the vet's it comes in.
            bool hidden = (inside && !home && !PetPlace.Here) || PlayerHelper.IsUsingVehicle;
            if (hidden != _walkHidden)
            {
                _walkHidden = hidden;
                _walkBody.gameObject.SetActive(!hidden);
                if (_grip != null)
                {
                    _grip.gameObject.SetActive(!hidden);
                }
                if (!hidden)
                {
                    _walkBody.Place(player.TransformPoint(HeelSide), player.eulerAngles.y);
                    _walkLast = player.position;
                }
            }
            if (hidden)
            {
                DropPanel(PanelWalk, "the dog waits");
                _walkCard?.Show(false);
                return;
            }
            if (_walkBody.Target == null || _walkBody.LeadFrom == null)
            {
                _grip = null;   // the game made the player's body anew: the lead is taken up again
                _walkBody.Heel(player, HeelSide, PetGame.PlayerHand());
                Grip();
            }
            Vector3 at = player.position;
            float step = Mathf.Sqrt(CitySpots.Flat(at - _walkLast));
            _walkLast = at;
            _walkStill = step < 0.15f ? _walkStill + 1f : 0f;
            _walkBody.MoodTier = PetRules.MoodTier(PetRules.Mood(p));
            if (!inside)
            {
                if (!_walkOut)
                {
                    _walkOut = true;
                    _walkBody.Cushion(Vector3.zero, 0f, 0f);   // its bed is behind it
                }
                if (step < StepMost)
                {
                    _walkMetres += step;
                }
                Street(p, player, now, step);
            }
            Card(p);
            WalkPanel(p, player);
        }

        // What the street does on a walk: the dog's stops, the sights, another owner.
        private void Street(PetRecord p, Transform player, float now, float step)
        {
            int day = PetGame.Day;
            if (_walkBody.Sniffing && now >= _sniffUntil)
            {
                _walkBody.Sniffing = false;
                _walkWaited = true;
                p.Fun = Math.Min(PetCatalogue.NeedMax, p.Fun + 2);   // it was given its time
            }
            if (_walkMetres >= _walkNextStop)
            {
                _walkNextStop += PetCatalogue.StopEvery;
                if (PetRules.Stop(_s.Seed, p.Id, _walkStops++) && now >= _meetUntil)
                {
                    _walkBody.Sniffing = true;
                    _sniffUntil = now + PetCatalogue.StopFor;
                }
            }
            if (now >= _nextSight && step > 0.3f && !_walkBody.Sniffing)
            {
                _nextSight = now + 34f + _draw.Next(22);
                int line = PetRules.Sight(_s.Seed, p.Id, day, _walkSights++, PetCatalogue.WalkSights);
                PetText.Say(NotificationType.Info, SightKeys[line % SightKeys.Length], "name", p.Name);
            }
            if (_walkMetres >= _walkNextMeet)
            {
                _walkNextMeet += PetCatalogue.MeetEvery;
                if (Settings.PetsCity && PetRules.Meet(_s.Seed, p.Id, day, _walkMeets))
                {
                    CityLifeDirector.Instance?.Want((_walkMeets & 1) == 0 ? DogWalkActivity.First : DogWalkActivity.Second);   // another owner is out near here before long
                }
            }
            if (now < _meetUntil)
            {
                return;
            }
            if (_walkBody.Lively && _walkStill < 1f && step > 0.3f)
            {
                _walkBody.Lively = PetRules.MoodTier(PetRules.Mood(p)) >= 3;   // the skip in its step lasts while it is happy
            }
            for (int i = 0; i < _cityDogs.Length; i++)
            {
                PetBody other = _cityDogs[i];
                if (!_cityOut[i] || other == null || now - _cityMet[i] < MeetAgain || CitySpots.Flat(other.transform.position - player.position) > MeetReach * MeetReach)
                {
                    continue;
                }
                _cityMet[i] = now;
                _meetUntil = now + MeetSeconds;
                _walkBody.Sniffing = false;
                _walkBody.Lively = other.Lively = true;
                _walkBody.Look = other.transform;
                other.Look = _walkBody.transform;
                DogWalkActivity.Greet(i, player.position, MeetSeconds);
                p.Fun = Math.Min(PetCatalogue.NeedMax, p.Fun + PetCatalogue.MeetFun);
                int line = PetRules.MeetLine(_s.Seed, p.Id, day, _walkMeets, PetCatalogue.MeetLines);
                _walkMeets++;
                PetText.Say(NotificationType.Info, MeetKeys[line % MeetKeys.Length], "name", p.Name, "kind", PetText.KindName(other.Def != null ? KindOf(other.Def) : p.Kind));
                if (Verbose)
                {
                    float apart = Mathf.Sqrt(CitySpots.Flat(other.transform.position - player.position));
                    Logger?.Info("Pets check (meeting): " + p.Name + " met another owner's dog " + apart.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                                 + " m away, " + PetCatalogue.MeetFun + " points of fun: PASS.");
                }
                break;
            }
        }

        private static readonly string[] SightKeys =
        {
            "reallife_pet_walk_sight_0", "reallife_pet_walk_sight_1", "reallife_pet_walk_sight_2", "reallife_pet_walk_sight_3"
        };

        private static readonly string[] MeetKeys = { "reallife_pet_walk_meet_0", "reallife_pet_walk_meet_1", "reallife_pet_walk_meet_2" };

        private static int KindOf(PetKindDef def)
        {
            for (int i = 0; i < PetCatalogue.KindCount; i++)
            {
                if (ReferenceEquals(PetCatalogue.Kinds[i], def))
                {
                    return i;
                }
            }
            return 0;
        }

        // The walk's line on the copy of the game's job panel: how far it has gone, rebuilt each ten metres.
        private void Card(PetRecord p)
        {
            int tens = _ring == 1 ? -10 - (int)_ringMetres / 5 : _ring == 2 ? -2 : Mathf.Min(PetCatalogue.WalkMetres, (int)_walkMetres) / 10;
            if (tens != _walkShownTens)
            {
                _walkShownTens = tens;
                _walkTitle = PetText.Fill(_ring != 0 ? "reallife_pet_show_card_title" : "reallife_pet_walk_card_title", "name", p.Name);
                _walkLine = _ring == 1 ? PetText.Fill("reallife_pet_show_card_walk", "n", PetText.Whole((int)_ringMetres / 5 * 5), "of", PetText.Whole((int)RingMetres))
                    : _ring == 2 ? PetText.T("reallife_pet_show_card_stand")
                    : tens * 10 >= PetCatalogue.WalkMetres ? PetText.Fill("reallife_pet_walk_card_done", "name", p.Name)
                    : PetText.Fill("reallife_pet_walk_card_line", "n", PetText.Whole(tens * 10), "of", PetText.Whole(PetCatalogue.WalkMetres));
            }
            if (!_cardTried || (_walkCard != null && !_walkCard.Alive))
            {
                _cardTried = true;
                _walkCard = ShiftCard.Make(Logger);
                if (Verbose)
                {
                    Logger?.Info("Pets check (walk card): " + (_walkCard != null ? "a copy of the game's job panel is ready: PASS"
                        : "the game's job panel could not be copied; the walk goes on without its line: FAIL") + ".");
                }
            }
            if (_walkCard == null)
            {
                return;
            }
            if (ThirdPersonCamera.IsUiOpen())
            {
                _walkCard.Show(false);
                return;
            }
            _walkCard.Title(_walkTitle);
            _walkCard.Line(0, _walkLine, WorldPanel.White());
            for (int i = 1; i < ShiftCard.Lines; i++)
            {
                _walkCard.Line(i, null, WorldPanel.White());
            }
            _walkCard.Show(true);
        }

        // Standing still beside the dog brings its panel up: a stroke, and the walk's end.
        private void WalkPanel(PetRecord p, Transform player)
        {
            if (_walkStill < 2f || PetPlace.Here || !CanAct() || CitySpots.Flat(_walkBody.transform.position - player.position) > PanelReach * PanelReach)
            {
                DropPanel(PanelWalk, "the walk goes on");
                return;
            }
            WorldPanel panel = TakePanel(PanelWalk);
            int tens = (int)_walkMetres / 10;
            int state = p.Id * 1024 + Math.Min(1023, tens);
            if (state != _panelState)
            {
                _panelState = state;
                panel.Lines(PetText.Fill("reallife_pet_panel_title", "name", p.Name, "kind", PetText.KindName(p.Kind)),
                    PetText.Fill("reallife_pet_walk_panel_line", "n", PetText.Whole(tens * 10)), null, WorldPanel.White());
                panel.Button(0, "reallife_pet_button_stroke", _press[0], true, true);
                panel.Button(1, "reallife_pet_button_walk_end", _press[1], true, false);
                panel.Button(2, null, null, false, false);
                panel.Button(3, null, null, false, false);
                _panelWords = "the panel at " + p.Name + " on a walk";
            }
            panel.Follow = _walkBody.transform;
            panel.FollowLift = Mathf.Max(0.5f, p.Def.Size + 0.45f);
            _panel.Show(_walkBody.transform.position, player.position, p.Def.Size + 0.45f, _panelWhat);
        }

        private void WalkPressed(int slot)
        {
            PetRecord p = Mine ? _s.Find(_walkPet) : null;
            if (p == null)
            {
                return;
            }
            if (slot == 0)
            {
                PetRules.Do(p, PetAct.Stroke, PetGame.Day, PetGame.Stamp, false);
                PetText.Say(NotificationType.Info, "reallife_pet_done_stroke", "name", p.Name);
                _walkBody.Lively = true;
                _walkBody.Look = PetGame.PlayerBody;
                if (ClipLibrary.Has(SceneClips.Kneel))
                {
                    _hands.Hold(TendSeconds);
                    _hands.Clip(SceneClips.Kneel);
                }
                Touch();
            }
            else if (slot == 1)
            {
                EndWalk(true, "ended by hand");
            }
        }

        // ---- the end

        // The walk is over. With count the dog has what the walk gave it and the player is told; without (another save, a reset, the dog gone) it only ends.
        private void EndWalk(bool count, string why)
        {
            if (_walkPet == 0 && _walkBody == null)
            {
                return;
            }
            PetRecord p = count && Mine ? _s.Find(_walkPet) : null;
            int metres = Mathf.RoundToInt(_walkMetres);
            bool street = _walkBody != null && !_walkHidden && !BuildingManager.IsInsideBuilding && p != null;
            DropPanel(PanelWalk, why);
            if (_walkCard != null)
            {
                _walkCard.Show(false);
            }
            if (_grip != null)
            {
                Destroy(_grip.gameObject);
                _grip = null;
            }
            if (_walkBody != null)
            {
                _walkBody.LeadFrom = null;
                // Ended in the street: the dog trots off home, out of sight, and is at home when the player is.
                if (street && _parting == null && CitySpots.PavementRing(_walkBody.transform.position, 24f, 44f, false, out Vector3 away) && SendOff(_walkBody, away))
                {
                    _parting = _walkBody;
                    _partingUntil = Time.time + PartSeconds;
                }
                else
                {
                    Unmake(_walkBody);
                }
                _walkBody = null;
            }
            _walkPet = 0;
            _walkHidden = false;
            _hands?.Release();
            if (p != null)
            {
                Counted(p, metres);
                if (metres >= PetCatalogue.WalkPart)
                {
                    ModState.AddModifier(PetModifiers.Walk, PetModifiers.WalkHours);
                    PetText.Say(NotificationType.Success, _walkWaited ? "reallife_pet_walk_done_waited" : "reallife_pet_walk_done", "name", p.Name, "n", PetText.Whole(metres));
                }
                else if (!_walkOut)
                {
                    PetText.Say(NotificationType.Info, "reallife_pet_walk_off", "name", p.Name);
                }
                else
                {
                    PetText.Say(NotificationType.Info, "reallife_pet_walk_short", "name", p.Name, "n", PetText.Whole(PetCatalogue.WalkPart));
                }
                if (Verbose)
                {
                    Logger?.Info("Pets check (walk): " + p.Name + " walked " + metres + " m with " + _walkStops + " stops and " + _walkMeets + " meetings (" + why + "): fun "
                                 + p.Fun + ", mess " + p.Mess + ", bond " + p.Bond + ", " + p.Walks + " walks in all: PASS.");
                }
            }
            _walkMetres = 0f;
            _walkCounted = 0;
            HomeChanged();   // its place at home is made again
            Touch();
        }

        // The metres walked so far go on the dog's record: at the walk's end, and when the game is saved in the middle of one (what was counted then is not counted again).
        private void Counted(PetRecord p, int metres)
        {
            if (metres < PetCatalogue.WalkPart || metres <= _walkCounted)
            {
                return;
            }
            PetRules.Walked(p, metres, PetGame.Day, _walkCounted);
            _s.Metres = (int)Math.Min(int.MaxValue / 2, (long)_s.Metres + metres - _walkCounted);
            _walkCounted = metres;
        }

        // A save in the middle of a walk keeps what it has given so far (the walk itself is not saved: after a load the dog is at home).
        private void WalkSaved()
        {
            PetRecord p = _walkPet != 0 && Mine ? _s.Find(_walkPet) : null;
            if (p != null)
            {
                Counted(p, Mathf.RoundToInt(_walkMetres));
            }
        }

        private static bool SendOff(PetBody body, Vector3 away)
        {
            body.Heel(null, HeelSide, null);
            body.Lively = false;
            body.Sniffing = false;
            body.Look = null;
            return body.GoTo(away, body.Def.Speed * 2f);
        }

        // ---- the city's dogs (CityLife/Activities/DogWalkActivity through Wiring/PetLinks)

        /// <summary>Whether the city's dog walkers are out at all: pets on, their walkers' option on, and the models there (no plain shapes on a stranger's lead).</summary>
        public bool CityDogs => !_broken && Settings.Pets && Settings.PetsCity && PropLibrary.Has(PetCatalogue.Kind(0).Model);

        /// <summary>A dog on a lead beside one of the city's walkers, from the pool; -1 when every dog is out or none can be made.</summary>
        public int CityDogOut(Transform walker, Transform hand)
        {
            if (!CityDogs || walker == null)
            {
                return -1;
            }
            for (int i = 0; i < _cityDogs.Length; i++)
            {
                if (_cityOut[i])
                {
                    continue;
                }
                PetBody body = _cityDogs[i];
                if (body == null)
                {
                    int kind = PetRules.CityKind(_s != null ? _s.Seed : 0, i);
                    body = MakeBody(PetCatalogue.Kind(kind), null, walker.position, walker.eulerAngles.y, NavMeshHelperIds.Npc);
                    if (!body.Built)
                    {
                        Unmake(body);
                        return -1;
                    }
                    _cityDogs[i] = body;
                    if (Verbose)
                    {
                        Logger?.Info("Pets check (city dog): a " + PetCatalogue.Kind(kind).Id + " is made for the city's walkers (dog " + (i + 1) + " of " + _cityDogs.Length + "): PASS.");
                    }
                }
                body.gameObject.SetActive(true);
                body.Place(walker.TransformPoint(HeelSide), walker.eulerAngles.y);
                body.Sniffing = body.Lively = false;
                body.Look = null;
                body.Heel(walker, HeelSide, hand != null ? hand : walker);
                _cityOut[i] = true;
                return i;
            }
            return -1;
        }

        /// <summary>The walker is done: their dog goes back into the pool, hidden.</summary>
        public void CityDogBack(int dog)
        {
            if (dog < 0 || dog >= _cityDogs.Length)
            {
                return;
            }
            _cityOut[dog] = false;
            PetBody body = _cityDogs[dog];
            if (body != null)
            {
                body.Heel(null, HeelSide, null);
                body.gameObject.SetActive(false);
            }
        }

        /// <summary>A city dog's nose is down while its walker stands, or up again.</summary>
        public void CityDogSniffs(int dog, bool on)
        {
            if (dog >= 0 && dog < _cityDogs.Length && _cityDogs[dog] != null && _cityOut[dog])
            {
                _cityDogs[dog].Sniffing = on;
                if (!on)
                {
                    _cityDogs[dog].Lively = false;
                    _cityDogs[dog].Look = null;
                }
            }
        }

        private void CityDogsDown()
        {
            for (int i = 0; i < _cityDogs.Length; i++)
            {
                Unmake(_cityDogs[i]);
                _cityDogs[i] = null;
                _cityOut[i] = false;
            }
            if (_parting != null)
            {
                Unmake(_parting);
                _parting = null;
            }
        }
    }
}
