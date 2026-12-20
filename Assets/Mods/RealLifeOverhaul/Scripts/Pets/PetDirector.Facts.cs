using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Pets
{
    /// <summary>What the pages read: the save and the game's figures gathered into <see cref="PetFacts"/> when a page is written (a press or a changed revision), never per frame.</summary>
    public sealed partial class PetDirector
    {
        private readonly List<BuildingRegistration> _factShops = new List<BuildingRegistration>(8);

        /// <summary>Fills the facts for a page; false, with Ready false, while pets do not run.</summary>
        public bool Facts(PetFacts f)
        {
            f.Pets.Clear();
            f.Memories.Clear();
            f.Claims.Clear();
            f.Shops.Clear();
            if (!Running)
            {
                f.Ready = false;
                return false;
            }
            int day = PetGame.Day, hour = PetGame.Hour, dpy = PetGame.DaysPerYear;
            f.Ready = true;
            f.Guest = PetGame.Guest;
            f.AllAgeless = Ageless;
            f.Day = day;
            f.DaysPerYear = dpy;
            f.Cash = PetGame.Cash;
            for (int i = 0; i < _s.Pets.Count; i++)
            {
                f.Pets.Add(FactOf(_s.Pets[i], day, dpy));
            }
            for (int i = _s.Memories.Count - 1; i >= 0; i--)
            {
                PetMemory m = _s.Memories[i];
                f.Memories.Add(new PetMemoryFact
                {
                    Name = m.Name, Kind = m.Kind, AgeDays = Math.Max(0, m.Died - m.Born), BondLevel = PetRules.BondLevel(m.Bond), Wins = m.Wins, Cause = m.Cause
                });
            }
            Care(f);
            Cover(f, day);
            f.ShowIn = ShowDay(day, hour) - day;
            f.ShowFee = Prices.At(PetCatalogue.ShowFee);
            f.ShowEntered = _s.ShowDay >= day && _s.Find(_s.ShowPet) != null ? _s.ShowPet : 0;
            f.ShowEnteredIn = f.ShowEntered != 0 ? _s.ShowDay - day : 0;
            f.ShowOpens = PetText.Hour(PetCatalogue.ShowFrom);
            f.ShowShuts = PetText.Hour(PetCatalogue.ShowHour);
            f.Trophies = _s.Trophies;
            f.ShowLastPlace = _s.ShowLast > 0 ? _s.ShowPlace : 0;
            f.Rivals = 0;
            for (int i = 0; i < PetCatalogue.RivalRingDogs; i++)
            {
                f.Rivals += PetBridges.RivalIn != null && PetBridges.RivalIn(i) ? 1 : 0;
            }
            Counter(f, day);
            return true;
        }

        private PetFact FactOf(PetRecord p, int day, int dpy)
        {
            PetKindDef d = p.Def;
            PetRules.Bill(p, day, out int check, out int jab, out int cure);
            PetRules.CanEnter(p, day, dpy, out PetRefusalShow why);
            int mood = PetRules.Mood(p);
            return new PetFact
            {
                Id = p.Id, Kind = p.Kind, Species = p.Species, Name = p.Name, AgeDays = PetRules.AgeDays(p, day), Male = p.Male, Ageless = p.Ageless,
                OnWalk = _walkPet == p.Id, Walkable = PetRules.Walkable(d), Trainable = PetRules.Trainable(d), JabsDue = PetRules.JabsDue(p, day),
                Entered = _s.ShowPet == p.Id && _s.ShowDay >= day, Stage = PetRules.Stage(p, day, dpy), Food = p.Food, Fun = p.Fun, Coat = p.Coat, Mess = p.Mess,
                Health = p.Health, Mood = mood, MoodTier = PetRules.MoodTier(mood), Bond = p.Bond, BondLevel = PetRules.BondLevel(p.Bond), Training = p.Training,
                TraitA = p.TraitA, TraitB = p.TraitB, Ill = p.Ill, Toys = p.Toys, CheckIn = PetRules.CheckIn(p, day, dpy), Bill = Prices.At(check + jab + cure),
                Pays = Prices.At(PetRules.VetClaim(_s.Plan, check, jab, cure, PetRules.PaidInYear(_s, day, dpy), _s.PlanSince, p.IllSince, day)), Walks = p.Walks,
                Metres = p.Metres, Shows = p.Shows, Wins = p.Wins, Carer = p.Carer, ShowWhy = why
            };
        }

        // The cupboard, the helpers, the home and the three places.
        private void Care(PetFacts f)
        {
            f.Meals = _s.Meals;
            f.Due = _s.Due;
            f.BagPrice = Prices.At(PetCatalogue.BagPrice + PetCatalogue.BagDeliveryFee);
            f.MealsPerBag = PetCatalogue.MealsPerBag;
            f.CanOrder = _s.Due == 0 && _s.Meals + PetCatalogue.MealsPerBag <= PetCatalogue.MealsMost;
            f.Helpers = _s.Helpers;
            PetHome home = LookHome();
            f.HasHome = home.Valid;
            f.Boarded = Boarded;
            f.Home = home.Valid ? CivicCity.AddressText(home.Street, home.Number) : string.Empty;
            f.Owned = home.Valid && home.Owned;
            f.AtHome = AtHome(home);
            f.Landlord = home.Valid ? PetRules.Landlord(_s.Seed, home.Street, home.Number, home.Owned) : 0;
            f.Capacity = home.Valid ? PetRules.Capacity(home.Sqm) : 0;
            f.Used = PetRules.Used(_s);
            f.Deposit = Prices.At(_s.Deposit);
            for (int i = 0; i < f.Places.Length; i++)
            {
                f.Places[i] = PlaceWords(i);
            }
        }

        // The policy: the plan, what each would cost a month for the pets of now, its terms and the bills it answered.
        private void Cover(PetFacts f, int day)
        {
            f.Plan = _s.Plan;
            f.PlanDueIn = _s.Plan != 0 ? Math.Max(0, _s.PlanDue - day) : 0;
            f.PlanMissed = _s.PlanMissed;
            f.PlanPaid = Prices.At(PetRules.PaidInYear(_s, day, f.DaysPerYear));
            f.PlanWaitLeft = _s.Plan != 0 ? Math.Max(0, _s.PlanSince + PetCatalogue.PlanWait - day) : 0;
            for (int plan = 0; plan < f.Premium.Length; plan++)
            {
                f.Premium[plan] = plan == 0 ? 0 : Prices.At(PremiumOf(plan));
                f.Excess[plan] = plan == 0 ? 0 : Prices.At(PetCatalogue.PlanExcess[plan]);
                f.Cap[plan] = plan == 0 ? 0 : Prices.At(PetCatalogue.PlanCap[plan]);
                f.Share[plan] = plan == 0 ? 0 : PetCatalogue.PlanShare[plan];
            }
            for (int i = _s.Claims.Count - 1; i >= 0; i--)
            {
                PetClaim c = _s.Claims[i];
                f.Claims.Add(new PetClaimFact { Name = c.Name, Day = c.Day, Bill = c.Bill, Paid = c.Paid });
            }
        }

        // The counter: the shops that can hold one, and a day at the one that stands by the rule, with the shop's trade of now.
        private void Counter(PetFacts f, int day)
        {
            f.CounterLevel = _s.CounterLevel;
            f.CounterPlace = _s.CounterPlace ?? string.Empty;
            f.CounterShop = string.Empty;
            f.CounterTotal = _s.CounterTotal;
            f.Goods = f.Animals = f.Grooming = f.Stock = 0;
            f.Love = 0;
            f.RivalSellers = RivalSellers();
            f.GroomFee = Prices.At(PetCatalogue.CounterGroomFee);
            f.GroomsLeft = _s.CounterLevel >= PetCatalogue.CounterGroomLevel
                ? Math.Max(0, PetCatalogue.CounterGroomsADay - (_s.CounterGroomDay == day ? _s.CounterGrooms : 0)) : 0;
            for (int i = 0; i < f.LevelCost.Length; i++)
            {
                f.LevelCost[i] = Prices.At(PetCatalogue.CounterCost[i]);
            }
            PetGame.Shops(_factShops);
            for (int i = 0; i < _factShops.Count; i++)
            {
                BuildingRegistration reg = _factShops[i];
                string place = PetGame.ShopPlace(reg);
                f.Shops.Add(new PetShopFact { Place = place, Name = PetGame.ShopName(reg) });
                if (_s.CounterLevel > 0 && place == _s.CounterPlace)
                {
                    f.CounterShop = PetGame.ShopName(reg);
                    f.Love = PetRules.DistrictLove(_s.Seed, PetGame.District(reg));
                    PetRules.Counter(_s.CounterLevel, PetGame.ShopDay(reg), f.Love, f.RivalSellers, _s.Seed, day, out int goods, out int stock, out int groom, out int animals);
                    f.Goods = Prices.At(goods);
                    f.Animals = Prices.At(animals);
                    f.Grooming = Prices.At(groom);
                    f.Stock = Prices.At(stock);
                }
            }
            _factShops.Clear();
        }
    }
}
