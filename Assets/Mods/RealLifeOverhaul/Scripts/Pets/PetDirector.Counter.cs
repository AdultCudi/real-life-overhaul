using System;
using System.Collections.Generic;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.GameUi;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// The business side: a pet counter in one of the player's own shops, set up and built on in the app (pet goods, then a grooming table, then animals: a pet shop). Each
    /// day the shop trades it sells by the rule (the shop's usual day, the district's love of pets, the rival tycoons who sell pet goods too), booked in the shop's own books. While the
    /// player is in the shop the counter is there to see, and from the grooming table on a customer's dog waits to be groomed by the player's own hand, a few a day, each
    /// paid for at the till. Run from the director's second and from the day's round.
    /// </summary>
    public sealed partial class PetDirector
    {
        private const float CustomerGap = 25f;     // seconds between one customer's dog and the next, at the least
        private const float GroomReach = 3.2f;     // metres from the table past which a groom begun is left

        private readonly List<Transform> _counterThings = new List<Transform>(12);
        private readonly List<PetBody> _counterBodies = new List<PetBody>(2);   // the animals for sale, from the third level
        private readonly Vector3[] _counterSpots = new Vector3[3];
        private BuildingRegistration _counterShop;   // the shop, looked up when the player comes in
        private PetBody _customer;                 // a customer's dog at the grooming table
        private bool _wasInside, _inShop, _counterUp, _grooming, _customerLeaving;
        private int _counterLevelUp, _counterSpotCount, _counterAgent, _counterFails, _customers;
        private float _customerAt, _groomUntil, _customerGone;

        // ---- the app's buttons

        /// <summary>
        /// Sets up the pet counter in a shop of the player's (its place as PetGame.ShopPlace gives it), or builds the one there on by a level: the fit-out is paid from the
        /// shop's books. False for a shop that will not take one, a second counter, the last level or no money.
        /// </summary>
        public bool CounterSetUp(string place)
        {
            if (!Running || PetGame.Guest || string.IsNullOrEmpty(place))
            {
                return false;
            }
            BuildingRegistration reg = PetGame.Shop(place);
            bool same = _s.CounterLevel > 0 && _s.CounterPlace == place;
            int level = same ? _s.CounterLevel + 1 : 1;
            if (reg == null || (_s.CounterLevel > 0 && !same) || level > PetCatalogue.CounterLevels)
            {
                return false;
            }
            if (!PetGame.Book(reg, -PetCatalogue.CounterCost[level], PetGame.CounterFitKey))
            {
                PetText.Say(NotificationType.Warning, "reallife_pet_note_no_money", "amount", PetText.Money(PetCatalogue.CounterCost[level]));
                return false;
            }
            _s.CounterPlace = place.Length > PetStore.PlaceMost ? place.Substring(0, PetStore.PlaceMost) : place;
            _s.CounterLevel = level;
            _s.CounterDay = PetGame.Day;   // it trades from tomorrow
            PetText.Say(NotificationType.Success, CounterLevelKeys[level], "shop", PetGame.ShopName(reg));
            Logger?.Info("Pets: the pet counter at " + PetGame.ShopName(reg) + " is at level " + level + " of " + PetCatalogue.CounterLevels + ".");
            CounterDown("the counter was built on");
            Touch();
            return true;
        }

        private static readonly string[] CounterLevelKeys = { null, "reallife_pet_counter_set_1", "reallife_pet_counter_set_2", "reallife_pet_counter_set_3" };

        /// <summary>Closes the pet counter for good, after the game's own question: nothing of its fit-out comes back. False with no counter to close.</summary>
        public bool CounterClose()
        {
            if (!Running || _s.CounterLevel <= 0)
            {
                return false;
            }
            GameConfirm.Show("reallife_pet_counter_close_title", "reallife_pet_counter_close_body", () => UiClone.Safe(CounterClosed), null,
                "reallife_pet_counter_close_yes", "reallife_pet_counter_close_no", false, true);
            return true;
        }

        private void CounterClosed()
        {
            if (!Running || _s.CounterLevel <= 0)
            {
                return;
            }
            _s.CounterLevel = 0;
            _s.CounterPlace = string.Empty;
            PetText.Say(NotificationType.Info, "reallife_pet_counter_closed");
            CounterDown("the counter was closed");
            Touch();
        }

        /// <summary>The rival tycoons in business who sell pet goods in their shops now: each takes a share of the pet counter's trade.</summary>
        internal int RivalSellers()
        {
            int n = 0;
            for (int i = 0; _s != null && i < 3; i++)
            {
                n += PetBridges.RivalIn != null && PetBridges.RivalIn(i) && PetRules.RivalSells(_s.Seed, i) ? 1 : 0;
            }
            return n;
        }

        /// <summary>A tycoon's line on the Rivals page: the pet goods in their shops and their dog in the show's ring. Empty while pets are off or they are out of business.</summary>
        public string RivalLine(int tycoon)
        {
            if (!Running || PetBridges.RivalIn == null || !PetBridges.RivalIn(tycoon) || tycoon < 0 || tycoon >= PetCatalogue.RivalRingDogs)
            {
                return string.Empty;
            }
            return PetRules.RivalSells(_s.Seed, tycoon)
                ? PetText.Fill("reallife_pet_rival_sells", "n", PetText.Whole(PetCatalogue.CounterRivalCut))
                : PetText.T("reallife_pet_rival_dog");
        }

        // ---- the day's trade (the last piece of the day's round)

        private void CounterDay(int day)
        {
            if (_s.CounterLevel <= 0 || _s.CounterDay >= day)
            {
                return;
            }
            _s.CounterDay = day;
            BuildingRegistration reg = PetGame.Shop(_s.CounterPlace);
            if (reg == null)
            {
                _s.CounterLevel = 0;   // the shop is no longer the player's, or no longer a shop of a kind that holds one: the counter went with it
                _s.CounterPlace = string.Empty;
                PetText.Say(NotificationType.Info, "reallife_pet_counter_gone");
                CounterDown("the shop is gone");
                return;
            }
            int shopDay = PetRules.TradeDay(PetGame.ShopDay(reg), PetGame.Traded(reg, day - 1));   // the day that is over: a shop that was shut on it sold none
            int love = PetRules.DistrictLove(_s.Seed, PetGame.District(reg));
            PetRules.Counter(_s.CounterLevel, shopDay, love, RivalSellers(), _s.Seed, day, out int goods, out int stock, out int groom, out int animals);
            if (goods + animals > 0)
            {
                PetGame.Book(reg, goods + animals, PetGame.CounterTakingsKey);
            }
            if (groom > 0)
            {
                PetGame.Book(reg, groom, PetGame.CounterGroomKey);
            }
            if (stock > 0)
            {
                PetGame.Book(reg, -stock, PetGame.CounterStockKey);
            }
            _s.CounterTotal += Prices.At(goods + animals + groom) - Prices.At(stock);
            if (Verbose)
            {
                Logger?.Info("Pets check (counter day " + day + "): level " + _s.CounterLevel + " in a shop taking " + shopDay + " a day at the start's prices, the district's love "
                             + love + " per cent, " + RivalSellers() + " rivals selling: goods " + goods + ", animals " + animals + ", grooming " + groom + ", stock " + stock
                             + ": " + (stock <= goods && goods >= 0 && groom >= 0 && animals >= 0 ? "PASS" : "FAIL") + ".");
            }
        }

        // ---- the counter in the shop, while the player is in it

        private void CounterLook()
        {
            bool inside = BuildingManager.IsInsideBuilding;
            if (inside != _wasInside)
            {
                _wasInside = inside;
                _counterFails = 0;
                _counterShop = inside && Mine && _s.CounterLevel > 0 ? PetGame.Shop(_s.CounterPlace) : null;
                _inShop = _counterShop != null && PetGame.InsideShop(_counterShop);
            }
            if (!_inShop || !Mine || _s.CounterLevel <= 0)
            {
                if (_counterUp || _customer != null)
                {
                    CounterDown("the player is not in the shop");
                }
                return;
            }
            Transform player = PetGame.PlayerBody;
            if (player == null || !PropLibrary.Ready)
            {
                return;
            }
            if (_counterUp && _counterLevelUp != _s.CounterLevel)
            {
                CounterDown("the counter's level changed");
            }
            if (!_counterUp)
            {
                if (_counterFails >= HomeTries)
                {
                    return;
                }
                if (!CounterUp(player))
                {
                    if (++_counterFails == HomeTries)
                    {
                        Logger?.Info("Pets check (counter): no clear floor on a navigation mesh was found in this shop, so the pet counter is not shown on this visit (it still trades): FAIL.");
                    }
                    return;
                }
            }
            for (int i = 0; i < _counterBodies.Count; i++)
            {
                if (!_counterBodies[i].Built)
                {
                    _counterBodies[i].Build(_counterBodies[i].Def);
                }
            }
            if (_s.CounterLevel >= PetCatalogue.CounterGroomLevel && _counterSpotCount > 1)
            {
                Customers(player, Time.time);
            }
        }

        // The counter is put out from where the player stands as they come in: the goods at the first clear place, the grooming table at the second, the animals at the third.
        private bool CounterUp(Transform player)
        {
            Vector3 entry = player.position;
            _counterSpotCount = 0;
            _counterAgent = -1;
            for (int ring = 0; ring < 3 && _counterSpotCount < _counterSpots.Length; ring++)
            {
                float radius = 2.4f + ring * 1.3f;
                for (int i = 0; i < 8 && _counterSpotCount < _counterSpots.Length; i++)
                {
                    float angle = (i + ring * 0.5f) * Mathf.PI / 4f;
                    Vector3 near = entry + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    if (!FamilyPlaces.Floor(near, entry, 0.5f, 0.5f, out Vector3 spot, out int type) || (_counterAgent >= 0 && type != _counterAgent))
                    {
                        continue;
                    }
                    bool apart = true;
                    for (int k = 0; k < _counterSpotCount; k++)
                    {
                        apart &= CitySpots.Flat(_counterSpots[k] - spot) > 1.6f * 1.6f;
                    }
                    if (apart)
                    {
                        _counterAgent = type;
                        _counterSpots[_counterSpotCount++] = PetBody.FloorAt(spot);
                    }
                }
            }
            if (_counterSpotCount == 0)
            {
                return false;
            }
            _counterUp = true;
            _counterLevelUp = _s.CounterLevel;
            Vector3 goods = _counterSpots[0];
            float yaw = YawTo(goods, entry);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Stand(_counterThings, goods, yaw, 0.45f, 1.1f, 0.5f);
            Thing(_counterThings, "pet_food_bag", goods + turn * new Vector3(-0.3f, 0.45f, 0f), yaw);
            Thing(_counterThings, "pet_food_bag", goods + turn * new Vector3(0.12f, 0.45f, 0f), yaw + 12f);
            Thing(_counterThings, "pet_ball", goods + turn * new Vector3(0.42f, 0.45f, 0.1f), yaw);
            Thing(_counterThings, "pet_bed", goods + turn * new Vector3(0f, 0f, 0.65f), yaw);
            Thing(_counterThings, "pet_scratch_post", goods + turn * new Vector3(0.8f, 0f, 0.1f), yaw);
            if (_s.CounterLevel >= PetCatalogue.CounterGroomLevel && _counterSpotCount > 1)
            {
                Vector3 table = _counterSpots[1];
                Stand(_counterThings, table + Quaternion.Euler(0f, YawTo(table, entry), 0f) * new Vector3(0.75f, 0f, 0f), YawTo(table, entry), 0.7f, 0.9f, 0.55f);
            }
            if (_s.CounterLevel >= PetCatalogue.CounterAnimalLevel && _counterSpotCount > 2)
            {
                Vector3 pen = _counterSpots[2];
                float penYaw = YawTo(pen, entry);
                Quaternion penTurn = Quaternion.Euler(0f, penYaw, 0f);
                PetKindDef hamster = PetCatalogue.Kind(PetCatalogue.Hamster), budgie = PetCatalogue.Kind(PetCatalogue.Budgie);
                _counterBodies.Add(MakeBody(hamster, null, Housing(_counterThings, hamster, pen + penTurn * new Vector3(-0.45f, 0f, 0f), penYaw), penYaw, _counterAgent));
                _counterBodies.Add(MakeBody(budgie, null, Housing(_counterThings, budgie, pen + penTurn * new Vector3(0.45f, 0f, 0f), penYaw), penYaw, _counterAgent));
            }
            if (Verbose)
            {
                Logger?.Info("Pets check (counter): the pet counter of level " + _s.CounterLevel + " stands in the shop with " + _counterThings.Count + " things and "
                             + _counterBodies.Count + " animals on " + _counterSpotCount + " places of clear floor: PASS.");
            }
            return true;
        }

        private void CounterDown(string why)
        {
            DropPanel(PanelGroom, why);
            _wasInside = false;   // looked at again: the shop may be another now
            _inShop = false;
            if (_grooming)
            {
                _grooming = false;
                _hands?.Release();
            }
            Unmake(_customer);
            _customer = null;
            _customerLeaving = false;
            for (int i = 0; i < _counterBodies.Count; i++)
            {
                Unmake(_counterBodies[i]);
            }
            _counterBodies.Clear();
            Clear(_counterThings);
            _counterUp = false;
        }

        // A customer's dog at the grooming table: it waits, the player grooms it by hand, the fee goes through the shop's till, it leaves; then the next, a few a day.
        private void Customers(Transform player, float now)
        {
            int day = PetGame.Day;
            if (_s.CounterGroomDay != day)
            {
                _s.CounterGroomDay = day;
                _s.CounterGrooms = 0;
            }
            Vector3 table = _counterSpots[1];
            if (_customer != null && _customerLeaving)
            {
                if (now >= _customerGone)
                {
                    Unmake(_customer);
                    _customer = null;
                    _customerLeaving = false;
                    _customerAt = now + CustomerGap + _draw.Next(20);
                }
                return;
            }
            if (_customer == null)
            {
                DropPanel(PanelGroom, "no customer waits");
                if (_s.CounterGrooms >= PetCatalogue.CounterGroomsADay || now < _customerAt || !BusinessGame.IsOpenNow(_counterShop))
                {
                    return;
                }
                PetKindDef kind = PetCatalogue.Kind(PetRules.CityKind(_s.Seed, day * 7 + _customers++));
                _customer = MakeBody(kind, null, table, YawTo(table, player.position), _counterAgent);
                if (!_customer.Built)
                {
                    Unmake(_customer);
                    _customer = null;
                    return;
                }
                _customer.Halt(float.MaxValue, PetPose.Sit);
                _customer.Look = player;
                return;
            }
            if (_grooming)
            {
                DropPanel(PanelGroom, "the groom is under way");
                if (CitySpots.Flat(player.position - table) > GroomReach * GroomReach)
                {
                    _grooming = false;
                    _hands.Release();
                    PetText.Say(NotificationType.Info, "reallife_pet_counter_groom_left");
                }
                else if (now >= _groomUntil)
                {
                    Groomed(day, now);
                }
                return;
            }
            if (CitySpots.Flat(player.position - table) > PanelReach * PanelReach || !CanAct())
            {
                DropPanel(PanelGroom, "the player is not at the table");
                return;
            }
            WorldPanel panel = TakePanel(PanelGroom);
            int state = _s.CounterGrooms + 16 * KindOf(_customer.Def);
            if (state != _panelState)
            {
                _panelState = state;
                panel.Lines(PetText.T("reallife_pet_counter_table"), PetText.Fill("reallife_pet_counter_waits", "kind", PetText.KindName(KindOf(_customer.Def))),
                    PetText.Fill("reallife_pet_counter_fee", "amount", PetText.Money(PetCatalogue.CounterGroomFee),
                        "n", PetText.Whole(PetCatalogue.CounterGroomsADay - _s.CounterGrooms)), WorldPanel.White());
                panel.Button(0, "reallife_pet_button_groom", _press[0], true, true);
                panel.Button(1, null, null, false, false);
                panel.Button(2, null, null, false, false);
                panel.Button(3, null, null, false, false);
                _panelWords = "the panel at a customer's dog";
            }
            panel.Follow = _customer.transform;
            panel.FollowLift = Mathf.Max(0.5f, _customer.Def.Size + 0.45f);
            _panel.Show(_customer.transform.position, player.position, _customer.Def.Size + 0.45f, _panelWhat);
        }

        private void GroomPressed(int slot)
        {
            if (slot != 0 || _customer == null || _grooming || _customerLeaving)
            {
                return;
            }
            _grooming = true;
            _groomUntil = Time.time + PetCatalogue.CounterGroomSeconds;
            _customer.Pose = PetPose.Stand;
            if (ClipLibrary.Has(SceneClips.Kneel))
            {
                _hands.Hold(PetCatalogue.CounterGroomSeconds);
                _hands.Clip(SceneClips.Kneel);
            }
        }

        private void Groomed(int day, float now)
        {
            _grooming = false;
            _hands.Release();
            _s.CounterGrooms++;
            PetGame.Book(_counterShop, PetCatalogue.CounterGroomFee, PetGame.CounterGroomKey);
            _s.CounterTotal += Prices.At(PetCatalogue.CounterGroomFee);
            _customer.Lively = true;
            _customer.Pose = PetPose.Stand;
            _customerLeaving = true;
            _customerGone = now + 4f;
            PetText.Say(NotificationType.Success, "reallife_pet_counter_groomed", "amount", PetText.Money(PetCatalogue.CounterGroomFee),
                "n", PetText.Whole(Math.Max(0, PetCatalogue.CounterGroomsADay - _s.CounterGrooms)));
            if (Verbose)
            {
                Logger?.Info("Pets check (grooming table): a customer's dog groomed by hand, " + Prices.At(PetCatalogue.CounterGroomFee) + " booked at the shop, "
                             + _s.CounterGrooms + " of " + PetCatalogue.CounterGroomsADay + " today (day " + day + "): PASS.");
            }
            Touch();
        }
    }
}
