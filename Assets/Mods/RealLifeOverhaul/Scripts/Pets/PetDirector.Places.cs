using System;
using System.Collections.Generic;
using Localizor;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.Floors;
using RealLifeOverhaul.GameUi;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// The pets' three places, while the player is on one of their floors: the animal shelter (the week's animals to adopt, and the city's dog show: entering a dog and
    /// walking it round the ring by hand), the pet shop (the week's animals to buy, food and toys) and the vet's practice (the yearly check, the jabs, a cure). The animals on
    /// offer stand beside the desk in sight; the game's own panel over the desk does the rest, a page at a time. Run from the director's second.
    /// </summary>
    public sealed partial class PetDirector
    {
        private const float DeskReach = 3f;        // metres from a desk at which its panel comes up
        private const float DeskUp = 1.5f;         // metres over the desk the panel stands
        private const float RingMetres = 30f;      // the lap of the ring, in metres
        private const float RingStand = 3f;        // seconds the dog stands for the judge

        private const int DoNothing = 0, DoTake = 1, DoNextAnimal = 2, DoSecond = 3, DoBack = 4, DoEnter = 5, DoRing = 6, DoNextPet = 7, DoBag = 8, DoToy = 9, DoTreat = 10,
            DoCover = 11;

        private PetPlace _place;                   // the place the player is on, or null
        private int _deskSlot;                     // the animal on offer the desk is showing (the shelter, the shop)
        private int _deskPet;                      // which of the player's pets the desk is about (the vet, the show, a toy)
        private int _deskPage;                     // 0 the animals or the pets, 1 the shelter's show or the shop's supplies
        private readonly int[] _deskDo = new int[WorldPanel.Slots];
        private readonly List<PetBody> _offerBodies = new List<PetBody>(PetRules.OffersShop);
        private readonly List<int> _offerSlots = new List<int>(PetRules.OffersShop);
        private readonly List<Transform> _placeThings = new List<Transform>(12);
        private int _offersFor = -1;               // the week and the animals taken that the bodies beside the desk were made for
        private int _ring;                         // 0 not in the ring, 1 walking it, 2 standing for the judge
        private float _ringMetres, _ringStill;
        private Vector3 _ringLast;
        private GuideMark _mark;                   // the way to one of the places, asked for in the app
        private int _markKind = -1;

        private void InitPlaces()
        {
            _mark = new GuideMark("a place of the pets'").Keep(this).While(() => _markKind >= 0 && Running && (_place == null || _place.Kind != _markKind));
        }

        internal void PlaceArrived(PetPlace place)
        {
            _place = place;
            _deskSlot = _deskPet = _deskPage = 0;
            _offersFor = -1;
            _ring = 0;
            if (_markKind == place.Kind)
            {
                _markKind = -1;
                _mark.Hide();
            }
        }

        internal void PlaceLeft(PetPlace place)
        {
            if (ReferenceEquals(_place, place))
            {
                _place = null;
                PlacesDown("the player left the place");
            }
        }

        private void PlacesDown(string why)
        {
            DropPanel(PanelDesk, why);
            for (int i = 0; i < _offerBodies.Count; i++)
            {
                Unmake(_offerBodies[i]);
            }
            _offerBodies.Clear();
            _offerSlots.Clear();
            Clear(_placeThings);
            _offersFor = -1;
            _ring = 0;
        }

        private static void Clear(List<Transform> things)
        {
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] != null)
                {
                    Destroy(things[i].gameObject);
                }
            }
            things.Clear();
        }

        /// <summary>The way to a place (PetPlace's kinds) on the game's destination guider. False, with a notice, while the place has no floor.</summary>
        public bool Guide(int kind)
        {
            if (!Running || !PetPlace.Where(kind, out FloorWhere at))
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_no_place", "place", PetText.T(PetPlace.KeyOf(kind)));
                return false;
            }
            string name = PetText.Fill("reallife_pet_place_mark", "place", PetText.T(PetPlace.KeyOf(kind)), "floor", PetText.Whole(at.Floor),
                "address", CivicCity.AddressText(at.Street, at.Number));
            _markKind = kind;
            bool shown = _mark.Show(at.Door, name);
            PetText.Say(NotificationType.Info, shown ? "reallife_pet_note_place_marked" : "reallife_pet_note_place_busy", "place", name);
            return shown;
        }

        /// <summary>Where a place stands, in words for a page ("3rd floor, 12 Example Street"), or null while it has no floor.</summary>
        public static string PlaceWords(int kind)
        {
            return PetPlace.Where(kind, out FloorWhere at)
                ? PetText.Fill("reallife_pet_place_where", "floor", PetText.Whole(at.Floor), "address", CivicCity.AddressText(at.Street, at.Number))
                : null;
        }

        // ---- the place, once a second

        private void PlaceLook()
        {
            if (_place == null)
            {
                return;
            }
            if (!Mine || !PetPlace.Desk(out PetPlace place, out Vector3 desk, out Vector3 face) || !ReferenceEquals(place, _place))
            {
                DropPanel(PanelDesk, "the place is not shown yet");
                return;
            }
            Transform player = PetGame.PlayerBody;
            if (player == null)
            {
                return;
            }
            if (place.Kind != PetPlace.VetKind)
            {
                Offers(place.Kind == PetPlace.ShopKind, desk, face, player);
            }
            if (_ring != 0)
            {
                Ring(player);
                return;
            }
            if (CitySpots.Flat(player.position - desk) > DeskReach * DeskReach || !CanAct() || TextBox.Kept)
            {
                DropPanel(PanelDesk, "the player is not at the desk");
                return;
            }
            WorldPanel panel = TakePanel(PanelDesk);
            int state = place.Kind * 4 + _deskPage + (_deskSlot + 1) * 16 + (_deskPet & 15) * 256 + _s.Pets.Count * 4096 + (_s.OfferTaken & 0xFFFF) * 65536 + (_walkPet != 0 ? 8 : 0);
            int hour = PetGame.Hour;
            state ^= (PetGame.Day * 31 + (hour >= PetCatalogue.ShowFrom ? 1 : 0) + (hour >= PetCatalogue.ShowHour ? 2 : 0)) << 8;
            state ^= _revision * 7919;   // anything of the pets that changed
            if (state != _panelState)
            {
                _panelState = state;
                for (int i = 0; i < _deskDo.Length; i++)
                {
                    _deskDo[i] = DoNothing;
                }
                int at = 0;
                if (place.Kind == PetPlace.VetKind)
                {
                    VetDesk(panel, ref at);
                }
                else if (_deskPage == 0)
                {
                    AnimalsDesk(panel, place.Kind == PetPlace.ShopKind, ref at);
                }
                else if (place.Kind == PetPlace.ShopKind)
                {
                    SuppliesDesk(panel, ref at);
                }
                else
                {
                    ShowDesk(panel, ref at);
                }
                for (int i = at; i < WorldPanel.Slots; i++)
                {
                    panel.Button(i, null, null, false, false);
                }
                _panelWords = "the desk of " + place.LogName + ", page " + (_deskPage + 1);
            }
            _panel.Show(desk, player.position, DeskUp, _panelWhat);
        }

        private void Offer(WorldPanel panel, ref int at, int what, string key)
        {
            if (at < WorldPanel.Slots)
            {
                panel.Button(at, key, _press[at], true, at == 0);
                _deskDo[at] = what;
                at++;
            }
        }

        private static string DeskTitle(int kind, string what) =>
            PetText.Fill("reallife_pet_desk_title", "place", PetText.T(PetPlace.KeyOf(kind)), "what", what);

        private void DeskPressed(int slot)
        {
            if (!Mine || _place == null || slot < 0 || slot >= _deskDo.Length)
            {
                return;
            }
            bool shop = _place.Kind == PetPlace.ShopKind;
            switch (_deskDo[slot])
            {
                case DoTake:
                    TakeAsk(shop);
                    break;
                case DoNextAnimal:
                    _deskSlot = NextSlot(shop, _deskSlot + 1);
                    break;
                case DoSecond:
                    _deskPage = 1;
                    _deskPet = 0;
                    break;
                case DoBack:
                    _deskPage = 0;
                    break;
                case DoEnter:
                    Enter();
                    break;
                case DoRing:
                    RingStart();
                    break;
                case DoNextPet:
                    _deskPet++;
                    break;
                case DoBag:
                    BuyBag();
                    break;
                case DoToy:
                    BuyToy();
                    break;
                case DoTreat:
                    Treat();
                    break;
                case DoCover:
                    if (PetBridges.OpenCover == null || !PetBridges.OpenCover())
                    {
                        OpenApp(RealLifeOverhaul.Ui.PetPages.TabVet);   // (insurance is off: the policy is on the pets' own page)
                    }
                    break;
            }
        }

        // ---- the animals on offer, in sight beside the desk

        private static int OfferCount(bool shop) => shop ? PetRules.OffersShop : PetRules.OffersShelter;

        // The first animal still there from a slot on, round the week's offers; -1 when every one has gone home.
        private int NextSlot(bool shop, int from)
        {
            int n = OfferCount(shop);
            int week = PetRules.Week(PetGame.Day);
            for (int i = 0; i < n; i++)
            {
                int slot = ((from % n) + n + i) % n;
                if (!PetRules.OfferGone(_s, shop, week, slot))
                {
                    return slot;
                }
            }
            return -1;
        }

        private void Offers(bool shop, Vector3 desk, Vector3 face, Transform player)
        {
            int week = PetRules.Week(PetGame.Day);
            int key = week * 65536 + (_s.OfferWeek == week ? _s.OfferTaken : 0);
            if (key != _offersFor && PropLibrary.Ready)
            {
                _offersFor = key;
                for (int i = 0; i < _offerBodies.Count; i++)
                {
                    Unmake(_offerBodies[i]);
                }
                _offerBodies.Clear();
                _offerSlots.Clear();
                Clear(_placeThings);
                int n = OfferCount(shop);
                Vector3 right = Vector3.Cross(Vector3.up, face);
                float yaw = YawTo(desk, desk - face);
                int dpy = PetGame.DaysPerYear;
                for (int slot = 0; slot < n; slot++)
                {
                    if (PetRules.OfferGone(_s, shop, week, slot))
                    {
                        continue;
                    }
                    PetOffer o = PetRules.Offer(_s.Seed, shop, week, slot, dpy);
                    PetKindDef d = PetCatalogue.Kind(o.Kind);
                    Vector3 wanted = desk + face * 1.7f + right * ((slot - (n - 1) * 0.5f) * 1.05f);
                    int type = NavMeshHelperIds.Npc;
                    Vector3 own = PetBody.FloorAt(FamilyPlaces.Floor(wanted, player.position, 0.3f, 1.2f, out Vector3 spot, out type) ? spot : new Vector3(wanted.x, desk.y, wanted.z));
                    PetBody body = MakeBody(d, null, Housing(_placeThings, d, own, yaw), yaw, type);
                    body.Halt(float.MaxValue, PetPose.Sit);
                    _offerBodies.Add(body);
                    _offerSlots.Add(slot);
                }
                _deskSlot = NextSlot(shop, Math.Max(0, _deskSlot));
                if (Verbose)
                {
                    Logger?.Info("Pets check (offers): " + _offerBodies.Count + " of the week's " + n + " animals stand beside the desk of " + _place.LogName + ": "
                                 + (_offerBodies.Count == n - Bits(_s.OfferWeek == week ? (_s.OfferTaken >> (shop ? 8 : 0)) & 255 : 0) ? "PASS" : "FAIL") + ".");
                }
            }
            for (int i = 0; i < _offerBodies.Count; i++)
            {
                PetBody body = _offerBodies[i];
                if (!body.Built)
                {
                    body.Build(body.Def);
                    continue;
                }
                bool shown = _offerSlots[i] == _deskSlot && _deskPage == 0;
                body.Lively = shown;
                body.Look = shown ? player : null;
                body.Pose = shown ? PetPose.Stand : PetPose.Sit;
            }
        }

        private static int Bits(int value)
        {
            int n = 0;
            for (int v = value; v != 0; v &= v - 1)
            {
                n++;
            }
            return n;
        }

        // The shelter's and the shop's first page: one animal of the week at a time.
        private void AnimalsDesk(WorldPanel panel, bool shop, ref int at)
        {
            int kind = shop ? PetPlace.ShopKind : PetPlace.ShelterKind;
            int slot = NextSlot(shop, Math.Max(0, _deskSlot));
            _deskSlot = slot;
            int day = PetGame.Day;
            if (slot < 0)
            {
                panel.Lines(DeskTitle(kind, PetText.T("reallife_pet_desk_animals")),
                    PetText.Fill("reallife_pet_desk_none", "when", PetText.When(7 - day % 7)), null, WorldPanel.White());
            }
            else
            {
                PetOffer o = PetRules.Offer(_s.Seed, shop, PetRules.Week(day), slot, PetGame.DaysPerYear);
                PetRefusal no = Refusal(o.Kind, out PetHome home);
                PetRules.Extras(_s, o.Kind, home.Owned, PetGame.AtStart(home.RentPerDay), out int kit, out int deposit);
                panel.Lines(DeskTitle(kind, PetText.KindName(o.Kind)),
                    PetText.Fill("reallife_pet_desk_animal", "sex", PetText.T(o.Male ? "reallife_pet_sex_male" : "reallife_pet_sex_female"),
                        "age", PetText.Age(o.AgeDays, PetGame.DaysPerYear)),
                    no != PetRefusal.None ? PetText.T(PetText.RefusalKey(no)) : PetText.Fill("reallife_pet_desk_cost", "amount", PetText.Money(o.Price + kit + deposit)),
                    no != PetRefusal.None ? WorldPanel.Yellow() : WorldPanel.White());
                Offer(panel, ref at, DoTake, shop ? "reallife_pet_button_buy" : "reallife_pet_button_adopt");
                if (NextSlot(shop, slot + 1) != slot)
                {
                    Offer(panel, ref at, DoNextAnimal, "reallife_pet_button_next_animal");
                }
            }
            Offer(panel, ref at, DoSecond, shop ? "reallife_pet_button_supplies" : "reallife_pet_button_show");
        }

        // Why an animal of a kind cannot come home now, with the home it would come to.
        private PetRefusal Refusal(int kind, out PetHome home)
        {
            home = LookHome();
            if (!home.Valid)
            {
                return PetGame.Guest ? PetRefusal.Guest : PetRefusal.NoHome;
            }
            int landlord = PetRules.Landlord(_s.Seed, home.Street, home.Number, home.Owned);
            return PetRules.CanTake(_s, kind, landlord, home.Sqm, !Settings.Pets, PetGame.Guest);
        }

        // Whether an animal asked about is still there to be taken: the week may turn while the question or the name box is open. The player is told when it is not.
        private bool StillOffered(bool shop, int week, int slot)
        {
            if (slot >= 0 && week == PetRules.Week(PetGame.Day) && !PetRules.OfferGone(_s, shop, week, slot))
            {
                return true;
            }
            PetText.Say(NotificationType.Info, PetText.RefusalKey(PetRefusal.NoKind));
            return false;
        }

        // The press on Adopt or Buy: the game's own question with what it costs in all, then the name, then the animal is theirs.
        private void TakeAsk(bool shop)
        {
            int slot = _deskSlot;
            int week = PetRules.Week(PetGame.Day);
            if (!StillOffered(shop, week, slot))
            {
                return;
            }
            PetOffer o = PetRules.Offer(_s.Seed, shop, week, slot, PetGame.DaysPerYear);
            PetRefusal no = Refusal(o.Kind, out PetHome home);
            if (no != PetRefusal.None)
            {
                PetText.Say(NotificationType.Warning, PetText.RefusalKey(no));
                return;
            }
            PetRules.Extras(_s, o.Kind, home.Owned, PetGame.AtStart(home.RentPerDay), out int kit, out int deposit);
            string kindName = PetText.KindName(o.Kind);
            GameConfirm.Show((shop ? "reallife_pet_take_title_shop" : "reallife_pet_take_title_shelter").Localize(new { kind = kindName }),
                "reallife_pet_take_body".Localize(new
                {
                    price = PetText.Money(o.Price), kit = PetText.Money(kit), deposit = PetText.Money(deposit), amount = PetText.Money(o.Price + kit + deposit)
                }),
                () => UiClone.Safe(() => NameAsk(shop, week, slot)), null, "reallife_pet_take_yes", "reallife_pet_take_no", false);
        }

        private void NameAsk(bool shop, int week, int slot)
        {
            if (!Running || !StillOffered(shop, week, slot))
            {
                return;
            }
            PetOffer o = PetRules.Offer(_s.Seed, shop, week, slot, PetGame.DaysPerYear);
            string suggested = PetRules.SuggestName(_s.Seed, o.Seed);
            if (!TextBox.Ask("reallife_pet_name_placeholder", "common_confirm", text => UiClone.Safe(() => Take(shop, week, slot, text)), null, suggested, false,
                    PetRules.NameMost))
            {
                Take(shop, week, slot, suggested);   // the game has no text box now: the name the place suggests, to be changed in the app
            }
        }

        // The animal comes home: asked again whether it may, paid for, and from now on one of the pets.
        private void Take(bool shop, int week, int slot, string name)
        {
            int day = PetGame.Day;
            if (!Running || !StillOffered(shop, week, slot))
            {
                return;
            }
            PetOffer o = PetRules.Offer(_s.Seed, shop, week, slot, PetGame.DaysPerYear);
            PetRefusal no = Refusal(o.Kind, out PetHome home);
            if (no != PetRefusal.None)
            {
                PetText.Say(NotificationType.Warning, PetText.RefusalKey(no));
                return;
            }
            PetRules.Extras(_s, o.Kind, home.Owned, PetGame.AtStart(home.RentPerDay), out int kit, out int deposit);
            int total = o.Price + kit + deposit;
            if (PetGame.Cash < Prices.At(total) || !PetGame.Pay(o.Price, shop ? PetGame.BuyKey : PetGame.AdoptKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(total));
                return;
            }
            PetGame.Pay(kit, PetGame.KitKey);
            if (deposit > 0 && PetGame.Pay(deposit, PetGame.DepositKey))
            {
                _s.Deposit = deposit;
            }
            bool first = _s.Pets.Count == 0 && _s.Lost == 0 && _s.Memories.Count == 0;
            PetRecord p = PetRules.Arrive(_s, o, name, day, PetGame.DaysPerYear);
            _s.HomePlace = home.Place;   // the home the desk asked its landlord, its room and the deposit for
            PetRules.OfferTake(_s, shop, week, slot);
            if (_s.Meals == 0 && first)
            {
                _s.Meals = 4;   // the place sends the first days' food along
            }
            PetText.Say(NotificationType.Success, shop ? "reallife_pet_note_bought" : "reallife_pet_note_adopted", "name", p.Name, "kind", PetText.KindName(p.Kind),
                "traits", PetText.TraitName(p.TraitA) + ", " + PetText.TraitName(p.TraitB));
            if (deposit > 0)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_deposit", "amount", PetText.Money(deposit));
            }
            Reactions(p, home);
            PetBridges.Moment?.Invoke(1, p.Name);
            HomeChanged();
            _panelState = int.MinValue;
            Logger?.Info("Pets: " + p.Name + ", a " + p.Def.Id + " (" + PetCatalogue.Traits[p.TraitA].Id + ", " + PetCatalogue.Traits[p.TraitB].Id + "), came home from "
                         + (shop ? "the pet shop" : "the shelter") + " on day " + day + " at " + PetRules.AgeDays(p, day) + " days old, with " + p.LifeDays + " days of life.");
            if (Verbose)
            {
                Logger?.Info("Pets check (came home): " + _s.Pets.Count + " pets take " + PetRules.Used(_s) + " of the home's " + PetRules.Capacity(home.Sqm)
                             + " units, paid " + Prices.At(total) + " in all: " + (_s.Find(p.Id) == p && PetRules.Used(_s) <= PetRules.Capacity(home.Sqm) ? "PASS" : "FAIL") + ".");
            }
            Touch();
        }

        // How the people of the home take the new animal: the partner by their own mind, the children gladly, a roommate by theirs. One notice.
        private void Reactions(PetRecord p, PetHome home)
        {
            int atHome = home.Valid && PetBridges.AtHome != null ? PetBridges.AtHome(home.Street, home.Number) : 0;
            int who = PetRules.Welcome(atHome, _s.Told);
            if (who == 1)
            {
                int takes = PetRules.Attitude(_s.Seed, 1, p.Species);
                string partner = PetBridges.PartnerName?.Invoke() ?? string.Empty;
                PetText.Say(NotificationType.Info, takes < 0 ? "reallife_pet_react_partner_minds" : takes > 0 ? "reallife_pet_react_partner_glad" : "reallife_pet_react_partner_fine",
                    "name", partner, "pet", p.Name);
                if (takes < 0)
                {
                    PetBridges.PartnerMinds?.Invoke();
                }
                _s.Told |= PetRules.ToldPartner;
            }
            else if (who == 2)
            {
                _s.Told |= PetRules.ToldKids;
                PetText.Say(NotificationType.Info, "reallife_pet_react_kids", "pet", p.Name);
            }
            else if (who == 3)
            {
                _s.Told |= PetRules.ToldRoommates;
                string mate = PetBridges.MateName?.Invoke() ?? string.Empty;
                PetText.Say(NotificationType.Info, PetRules.Attitude(_s.Seed, 3, p.Species) < 0 ? "reallife_pet_react_mate_minds" : "reallife_pet_react_mate_fine",
                    "name", mate, "pet", p.Name);
            }
        }

        // ---- the pet shop's second page: food and toys

        private PetRecord DeskPet()
        {
            return _s.Pets.Count > 0 ? _s.Pets[((_deskPet % _s.Pets.Count) + _s.Pets.Count) % _s.Pets.Count] : null;
        }

        private void SuppliesDesk(WorldPanel panel, ref int at)
        {
            PetRecord p = DeskPet();
            panel.Lines(DeskTitle(PetPlace.ShopKind, PetText.T("reallife_pet_desk_supplies")),
                PetText.Fill("reallife_pet_supplies_cupboard", "n", PetText.Whole(_s.Meals), "meals", PetText.Whole(PetCatalogue.MealsPerBag),
                    "amount", PetText.Money(PetCatalogue.BagPrice)),
                p != null ? PetText.Fill("reallife_pet_supplies_toy", "name", p.Name, "n", PetText.Whole(p.Toys), "amount", PetText.Money(PetCatalogue.ToyPrice)) : null,
                WorldPanel.White());
            Offer(panel, ref at, DoBag, "reallife_pet_button_bag");
            if (p != null && p.Toys < 3)
            {
                Offer(panel, ref at, DoToy, "reallife_pet_button_toy");
            }
            if (_s.Pets.Count > 1)
            {
                Offer(panel, ref at, DoNextPet, "reallife_pet_button_next_pet");
            }
            Offer(panel, ref at, DoBack, "reallife_pet_button_back");
        }

        private void BuyBag()
        {
            if (_s.Meals + PetCatalogue.MealsPerBag > PetCatalogue.MealsMost)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_note_cupboard_full");
                return;
            }
            if (!PetGame.Pay(PetCatalogue.BagPrice, PetGame.FoodKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(PetCatalogue.BagPrice));
                return;
            }
            _s.Meals += PetCatalogue.MealsPerBag;
            PetText.Say(NotificationType.Info, "reallife_pet_note_bag_bought", "n", PetText.Whole(_s.Meals));
            Touch();
        }

        private void BuyToy()
        {
            PetRecord p = DeskPet();
            if (p == null || p.Toys >= 3)
            {
                return;
            }
            if (!PetGame.Pay(PetCatalogue.ToyPrice, PetGame.ToyKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(PetCatalogue.ToyPrice));
                return;
            }
            p.Toys++;
            PetText.Say(NotificationType.Info, "reallife_pet_note_toy", "name", p.Name);
            HomeChanged();
            Touch();
        }

        // ---- the vet's desk

        private void VetDesk(WorldPanel panel, ref int at)
        {
            PetRecord p = DeskPet();
            if (p == null)
            {
                panel.Lines(PetText.T(PetPlace.KeyOf(PetPlace.VetKind)), PetText.T("reallife_pet_vet_none"), null, WorldPanel.White());
                return;
            }
            int day = PetGame.Day, dpy = PetGame.DaysPerYear;
            PetRules.Bill(p, day, out int check, out int jab, out int cure);
            int pays = PetRules.VetClaim(_s.Plan, check, jab, cure, PetRules.PaidInYear(_s, day, dpy), _s.PlanSince, p.IllSince, day);
            string state = p.Ill != (int)PetIllness.None ? PetText.Fill("reallife_pet_vet_ill", "ill", PetText.IllName(p.Ill))
                : PetRules.CheckDue(p, day, dpy) ? PetText.T("reallife_pet_vet_due")
                : PetText.Fill("reallife_pet_vet_due_in", "when", PetText.When(PetRules.CheckIn(p, day, dpy)));
            panel.Lines(DeskTitle(PetPlace.VetKind, p.Name), state,
                pays > 0 ? PetText.Fill("reallife_pet_vet_bill_cover", "amount", PetText.Money(check + jab + cure), "pays", PetText.Money(pays))
                    : PetText.Fill(jab > 0 ? "reallife_pet_vet_bill_jabs" : "reallife_pet_vet_bill", "amount", PetText.Money(check + jab + cure)),
                p.Ill != (int)PetIllness.None ? WorldPanel.Yellow() : WorldPanel.White());
            Offer(panel, ref at, DoTreat, p.Ill != (int)PetIllness.None ? "reallife_pet_button_treat" : "reallife_pet_button_check");
            if (_s.Pets.Count > 1)
            {
                Offer(panel, ref at, DoNextPet, "reallife_pet_button_next_pet");
            }
            Offer(panel, ref at, DoCover, "reallife_pet_button_cover");
        }

        // The visit: the bill paid in full, the animal seen to, and what the policy covers paid back and kept for the Insurance app's claims.
        private void Treat()
        {
            PetRecord p = DeskPet();
            if (p == null)
            {
                return;
            }
            int day = PetGame.Day, dpy = PetGame.DaysPerYear;
            PetRules.Bill(p, day, out int check, out int jab, out int cure);
            int bill = check + jab + cure;
            if (!PetGame.Pay(bill, PetGame.VetKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(bill));
                return;
            }
            int pays = PetRules.VetClaim(_s.Plan, check, jab, cure, PetRules.PaidInYear(_s, day, dpy), _s.PlanSince, p.IllSince, day);
            bool wasIll = p.Ill != (int)PetIllness.None;
            PetRules.Treat(p, day, dpy);
            PetText.Say(NotificationType.Success, wasIll ? "reallife_pet_vet_cured" : "reallife_pet_vet_checked", "name", p.Name, "amount", PetText.Money(bill));
            if (pays > 0)
            {
                PetRules.PaidOut(_s, day, dpy, pays);
                PetGame.Receive(pays, PetGame.ClaimKey);
                _s.Claims.Add(new PetClaim { Name = p.Name, Day = day, Bill = Prices.At(bill), Paid = Prices.At(pays) });
                while (_s.Claims.Count > PetCatalogue.ClaimsKept)
                {
                    _s.Claims.RemoveAt(0);
                }
                PetText.Say(NotificationType.Info, "reallife_pet_vet_claim", "amount", PetText.Money(pays));
            }
            else if (_s.Plan == 0 && (_s.Told & PetRules.ToldVet) == 0)
            {
                _s.Told |= PetRules.ToldVet;
                PetText.Say(NotificationType.Info, "reallife_pet_vet_hint_cover");
            }
            if (Verbose)
            {
                Logger?.Info("Pets check (vet): " + p.Name + " seen for " + Prices.At(bill) + " (check " + check + ", jabs " + jab + ", cure " + cure + " at the start's prices), the "
                             + "policy paid " + Prices.At(pays) + "; next check in " + PetRules.CheckIn(p, day, dpy) + " days, well again: "
                             + (p.Ill == 0 && p.LastCheck == day ? "PASS" : "FAIL") + ".");
            }
            Touch();
        }

        // ---- the shelter's second page: the city's dog show

        private PetRecord DeskDog()
        {
            int dogs = _s.Dogs();
            if (dogs == 0)
            {
                return null;
            }
            int want = ((_deskPet % dogs) + dogs) % dogs;
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                if (_s.Pets[i].Species == PetSpecies.Dog && want-- == 0)
                {
                    return _s.Pets[i];
                }
            }
            return null;
        }

        // The day of the show that can still be entered or walked: today's until its ring closes or a dog of the player's was judged in it, then the next.
        private int ShowDay(int day, int hour) => PetRules.ShowDay(day, hour, _s.ShowLast);

        private void ShowDesk(WorldPanel panel, ref int at)
        {
            int day = PetGame.Day, hour = PetGame.Hour, dpy = PetGame.DaysPerYear;
            string title = DeskTitle(PetPlace.ShelterKind, PetText.T("reallife_pet_show_name"));
            PetRecord entered = _s.ShowDay >= day ? _s.Find(_s.ShowPet) : null;
            if (entered != null)
            {
                if (_s.ShowDay == day)
                {
                    bool open = hour >= PetCatalogue.ShowFrom && hour < PetCatalogue.ShowHour;
                    bool here = _walkPet == entered.Id;
                    panel.Lines(title, PetText.Fill("reallife_pet_show_today", "name", entered.Name, "from", PetText.Hour(PetCatalogue.ShowFrom),
                            "until", PetText.Hour(PetCatalogue.ShowHour)),
                        here ? (open ? PetText.T("reallife_pet_show_ready") : PetText.T("reallife_pet_show_closed")) : PetText.Fill("reallife_pet_show_bring", "name", entered.Name),
                        here && open ? WorldPanel.Green() : WorldPanel.Yellow());
                    if (here && open)
                    {
                        Offer(panel, ref at, DoRing, "reallife_pet_button_ring");
                    }
                }
                else
                {
                    panel.Lines(title, PetText.Fill("reallife_pet_show_entered", "name", entered.Name, "when", PetText.When(_s.ShowDay - day)),
                        PetText.Fill("reallife_pet_show_bring", "name", entered.Name), WorldPanel.White());
                }
                Offer(panel, ref at, DoBack, "reallife_pet_button_back");
                return;
            }
            int next = ShowDay(day, hour);
            PetRecord dog = DeskDog();
            string when = PetText.Fill("reallife_pet_show_next", "when", PetText.When(next - day));
            if (dog == null)
            {
                panel.Lines(title, when, PetText.T("reallife_pet_show_no_dog"), WorldPanel.White());
            }
            else
            {
                bool open = next - day <= PetCatalogue.ShowEnterAhead;
                bool may = PetRules.CanEnter(dog, day, dpy, out PetRefusalShow why);
                panel.Lines(title, when,
                    !open ? PetText.Fill("reallife_pet_show_opens", "when", PetText.When(next - day - PetCatalogue.ShowEnterAhead))
                    : !may ? PetText.Fill(PetText.ShowRefusalKey(why), "name", dog.Name)
                    : PetText.Fill("reallife_pet_show_fee", "name", dog.Name, "amount", PetText.Money(PetCatalogue.ShowFee)),
                    open && !may ? WorldPanel.Yellow() : WorldPanel.White());
                if (open && may)
                {
                    Offer(panel, ref at, DoEnter, "reallife_pet_button_enter");
                }
                if (_s.Dogs() > 1)
                {
                    Offer(panel, ref at, DoNextPet, "reallife_pet_button_next_pet");
                }
            }
            Offer(panel, ref at, DoBack, "reallife_pet_button_back");
        }

        private void Enter()
        {
            int day = PetGame.Day;
            PetRecord dog = DeskDog();
            int next = ShowDay(day, PetGame.Hour);
            if (dog == null || _s.ShowDay >= day || next - day > PetCatalogue.ShowEnterAhead || !PetRules.CanEnter(dog, day, PetGame.DaysPerYear, out _))
            {
                return;
            }
            if (!PetGame.Pay(PetCatalogue.ShowFee, PetGame.ShowFeeKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(PetCatalogue.ShowFee));
                return;
            }
            _s.ShowDay = next;
            _s.ShowPet = dog.Id;
            PetText.Say(NotificationType.Success, "reallife_pet_show_entered_note", "name", dog.Name, "when", PetText.When(next - day),
                "from", PetText.Hour(PetCatalogue.ShowFrom), "until", PetText.Hour(PetCatalogue.ShowHour));
            Touch();
        }

        // Into the ring, by hand: a lap with the dog on its lead, then standing still for the judge.
        private void RingStart()
        {
            PetRecord p = _s.Find(_s.ShowPet);
            Transform player = PetGame.PlayerBody;
            if (p == null || _s.ShowDay != PetGame.Day || _walkPet != p.Id || player == null)
            {
                return;
            }
            _ring = 1;
            _ringMetres = _ringStill = 0f;
            _ringLast = player.position;
            _walkShownTens = -1;
            PetText.Say(NotificationType.Info, "reallife_pet_show_ring_start", "name", p.Name, "n", PetText.Whole((int)RingMetres));
        }

        private void Ring(Transform player)
        {
            DropPanel(PanelDesk, "in the ring");
            PetRecord p = _s.Find(_s.ShowPet);
            if (p == null || _walkPet != p.Id || _walkBody == null || _s.ShowDay != PetGame.Day)
            {
                _ring = 0;
                _walkShownTens = -1;
                return;
            }
            float step = Mathf.Sqrt(CitySpots.Flat(player.position - _ringLast));
            _ringLast = player.position;
            if (_ring == 1)
            {
                _ringMetres += step < StepMost ? step : 0f;
                if (_ringMetres >= RingMetres)
                {
                    _ring = 2;
                    _ringStill = 0f;
                    PetText.Say(NotificationType.Info, "reallife_pet_show_ring_stand", "name", p.Name);
                }
                return;
            }
            _ringStill = step < 0.15f ? _ringStill + 1f : 0f;
            if (_ringStill >= RingStand)
            {
                Judge(p);
            }
        }

        // The judge's word: the placing by the rule (the dog's training, bond, coat and health against the ring's, the rival tycoons' dogs among them), and the prize.
        private void Judge(PetRecord p)
        {
            int day = PetGame.Day;
            int rivals = 0;
            for (int i = 0; i < PetCatalogue.RivalRingDogs; i++)
            {
                rivals |= PetBridges.RivalIn != null && PetBridges.RivalIn(i) ? 1 << i : 0;
            }
            ShowResult r = PetRules.Show(p, day, _s.Seed, rivals);
            _ring = 0;
            _walkShownTens = -1;
            p.Shows++;
            _s.ShowLast = day;
            _s.ShowPlace = r.Place;
            _s.ShowDay = _s.ShowPet = 0;
            if (r.Prize > 0)
            {
                PetGame.Receive(r.Prize, PetGame.ShowPrizeKey);
            }
            if (r.Trophy)
            {
                p.Wins++;
                _s.Trophies++;
                PetText.Say(NotificationType.Success, "reallife_pet_show_won", "name", p.Name, "amount", PetText.Money(r.Prize));
                PetBridges.Moment?.Invoke(2, p.Name);
            }
            else
            {
                string rival = r.Winner >= 0 ? PetBridges.RivalName?.Invoke(r.Winner) : null;
                string key = !string.IsNullOrEmpty(rival) ? (r.Prize > 0 ? "reallife_pet_show_placed_rival" : "reallife_pet_show_unplaced_rival")
                    : r.Prize > 0 ? "reallife_pet_show_placed" : "reallife_pet_show_unplaced";
                PetText.Say(NotificationType.Info, key, "name", p.Name, "place", PetText.Whole(r.Place), "amount", PetText.Money(r.Prize), "rival", rival ?? string.Empty);
            }
            if (_walkBody != null)
            {
                _walkBody.Lively = r.Place <= 3;
            }
            Logger?.Info("Pets: " + p.Name + " took place " + r.Place + " of " + (PetCatalogue.ShowField + 1) + " at the dog show of day " + day + " with a score of " + r.Score
                         + (r.Winner >= 0 ? "; the ring went to a tycoon's dog" : string.Empty) + ".");
            if (Verbose)
            {
                Logger?.Info("Pets check (show): place " + r.Place + ", prize " + r.Prize + " at the start's prices, " + _s.Trophies + " trophies in all, the entry cleared: "
                             + (_s.ShowDay == 0 && r.Place >= 1 && r.Place <= PetCatalogue.ShowField + 1 ? "PASS" : "FAIL") + ".");
            }
            Touch();
        }

        // The ring closed, or the day went by, with the dog entered and not shown: the entry is over and the player is told, however it came about (the hour struck, the ring was
        // left after it, the clock jumped past it). A lap begun in time may be walked to its end. Once a second, a comparison while no dog is entered.
        private void ShowLook()
        {
            if (_ring != 0 || !PetRules.ShowOver(_s.ShowDay, PetGame.Day, PetGame.Hour))
            {
                return;
            }
            PetRecord p = _s.Find(_s.ShowPet);
            _s.ShowDay = _s.ShowPet = 0;
            if (p != null)
            {
                PetText.Say(NotificationType.Info, "reallife_pet_show_missed", "name", p.Name);
            }
            Touch();
        }
    }
}
