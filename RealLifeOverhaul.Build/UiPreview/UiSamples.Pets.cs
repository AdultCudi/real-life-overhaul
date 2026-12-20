using System;
using RealLifeOverhaul.Pets;
using RealLifeOverhaul.Ui;

// The Pets app's samples: a home with a dog, an old cat and a budgie, an illness, the option that nothing grows old, a home with no animal, a guest, a rented home that allows no
// dogs, animals whose owner has no home left, the cover in its first days,
// a show with a dog entered, and the counter at each of its levels. Every sum is worked out by the feature's own rules. Names here are placeholders and never ship.
internal static partial class UiSamples
{
    public static readonly string[] PetsStates =
    {
        "pets", "pets_old", "pets_ill", "pets_ageless", "pets_none", "pets_guest", "care", "care_rented", "care_none", "care_boarded", "vet", "vet_cover", "vet_none", "shows",
        "shows_none", "counter", "counter_pick", "counter_one", "counter_three", "off"
    };

    public const string PetsShop = "Main%20Street~4", PetsShopTwo = "Elm%20Street~31";

    /// <summary>A recording stand-in for the director: each press says which action it was.</summary>
    public sealed class PetStub : IPetActions
    {
        public string Last, Place;
        public int Count, A;
        public bool On;

        private void Did(string what, int a = 0, bool on = false, string place = null)
        {
            Last = what;
            Count++;
            A = a;
            On = on;
            Place = place;
        }

        public void Ageless(int pet, bool on) => Did("ageless", pet, on);
        public void Rename(int pet) => Did("rename", pet);
        public void Rehome(int pet) => Did("rehome", pet);
        public void OrderBag() => Did("bag");
        public void Helper(int bit, bool on) => Did("helper", bit, on);
        public void Guide(int place) => Did("guide", place);
        public void TakePlan(int plan) => Did("plan", plan);
        public void CounterSetUp(string place) => Did("counter", 0, false, place);
        public void CounterClose() => Did("close");
    }

    // A pet's page filled by the rules from a record, as the director fills it.
    private static PetFact PetOf(PetRecord p, int day, int year, int plan, int paid, int since)
    {
        PetRules.Bill(p, day, out int check, out int jab, out int cure);
        PetRules.CanEnter(p, day, year, out PetRefusalShow why);
        int mood = PetRules.Mood(p);
        return new PetFact
        {
            Id = p.Id, Kind = p.Kind, Species = p.Species, Name = p.Name, AgeDays = PetRules.AgeDays(p, day), Male = p.Male, Ageless = p.Ageless, Walkable = PetRules.Walkable(p.Def),
            Trainable = PetRules.Trainable(p.Def), JabsDue = PetRules.JabsDue(p, day), Stage = PetRules.Stage(p, day, year), Food = p.Food, Fun = p.Fun, Coat = p.Coat, Mess = p.Mess,
            Health = p.Health, Mood = mood, MoodTier = PetRules.MoodTier(mood), Bond = p.Bond, BondLevel = PetRules.BondLevel(p.Bond), Training = p.Training, TraitA = p.TraitA,
            TraitB = p.TraitB, Ill = p.Ill, Toys = p.Toys, CheckIn = PetRules.CheckIn(p, day, year), Bill = check + jab + cure,
            Pays = PetRules.VetClaim(plan, check, jab, cure, paid, since, p.IllSince, day), Walks = p.Walks, Metres = p.Metres, Shows = p.Shows, Wins = p.Wins, Carer = p.Carer, ShowWhy = why
        };
    }

    public static PetFacts PetFactsOf(string state)
    {
        const int day = 412, year = 60;
        var f = new PetFacts { Ready = state != "off", Day = day, DaysPerYear = year, Cash = 42000 };
        if (!f.Ready)
        {
            return f;
        }
        f.Guest = state == "pets_guest";
        f.AllAgeless = state == "pets_ageless";
        bool none = state == "pets_none" || state == "pets_guest" || state == "care_none" || state == "vet_none" || state == "shows_none";
        f.Plan = state == "vet_cover" ? PetCatalogue.PlanFull : state == "pets_ill" ? PetCatalogue.PlanBasic : PetCatalogue.PlanNone;
        int since = state == "vet_cover" ? day - 1 : day - 40;
        if (!none)
        {
            var dog = new PetRecord { Id = 3, Kind = PetCatalogue.Retriever, Name = "Biscuit", Male = true, Born = day - 190, LifeDays = 750, TraitA = 0, TraitB = 4, Food = 72, Fun = 88,
                Coat = 95,
                Mess = 12, Health = 100, Bond = 720, Training = 64, LastCheck = day - 22, JabsUntil = day + 38, LastGroom = day, Walks = 31, Metres = 9120, Toys = 2, Shows = 2, Wins = 1 };
            var cat = new PetRecord { Id = 5, Kind = PetCatalogue.Tabby, Name = "Mochi", Born = day - 700, LifeDays = 890, TraitA = 3, TraitB = 6, Food = 41, Fun = 52, Coat = 60, Mess = 38,
                Health = 71, Bond = 410, LastCheck = day - 64, JabsUntil = day - 4, Carer = 1 };
            var bird = new PetRecord { Id = 8, Kind = PetCatalogue.Budgie, Name = "Pip", Born = day - 80, LifeDays = 440, TraitA = 7, TraitB = 5, Food = 90, Fun = 66, Coat = 92, Mess = 20,
                Health = 96, Bond = 130, LastCheck = day - 30, Carer = 4 };
            if (state == "pets_ill")
            {
                dog.Ill = (int)PetIllness.Serious;
                dog.IllSince = day - 5;
                dog.Health = 38;
            }
            f.Pets.Add(PetOf(dog, day, year, f.Plan, 0, since));
            f.Pets.Add(PetOf(cat, day, year, f.Plan, 0, since));
            f.Pets.Add(PetOf(bird, day, year, f.Plan, 0, since));
        }
        if (state == "pets_old" || state == "pets")
        {
            f.Memories.Add(new PetMemoryFact { Name = "Otto", Kind = PetCatalogue.Shepherd, AgeDays = 702, BondLevel = 4, Wins = 2 });
            f.Memories.Add(new PetMemoryFact { Name = "Fudge", Kind = PetCatalogue.Hamster, AgeDays = 160, BondLevel = 2 });
        }
        f.Meals = none ? 0 : state == "care_rented" ? 2 : 14;
        f.Due = state == "care_rented" ? PetCatalogue.MealsPerBag : 0;
        f.BagPrice = PetCatalogue.BagPrice + PetCatalogue.BagDeliveryFee;
        f.CanOrder = !f.Guest && f.Due == 0;
        f.Boarded = state == "care_boarded";
        f.AtHome = f.Boarded ? 0 : state == "care_rented" ? PetRules.HelpPartner | PetRules.YoungChild : PetRules.HelpPartner | PetRules.HelpChild;
        f.Helpers = PetRules.HelpAll & ~PetRules.HelpChild;
        f.HasHome = state != "care_none" && !f.Boarded;
        f.Home = f.HasHome ? "214 5th Avenue, Garment District" : string.Empty;
        f.Owned = state != "care_rented";
        f.Landlord = state == "care_rented" ? 1 : 0;
        f.Deposit = state == "care_rented" ? 540 : 0;
        f.Capacity = PetRules.Capacity(120);
        f.Used = none ? 0 : 4;
        f.Places[PetFacts.ShelterPlace] = "88 Harbor Road, floor 1";
        f.Places[PetFacts.ShopPlace] = "12 Elm Street, floor 1";
        f.Places[PetFacts.VetPlace] = state == "care_none" ? null : "140 Birch Avenue, floor 2";
        for (int plan = 1; plan <= PetCatalogue.PlanFull; plan++)
        {
            f.Premium[plan] = PetRules.Premium(plan, f.Pets.Count, none ? 0 : 1);
            f.Excess[plan] = PetCatalogue.PlanExcess[plan];
            f.Cap[plan] = PetCatalogue.PlanCap[plan];
            f.Share[plan] = PetCatalogue.PlanShare[plan];
        }
        f.PlanDueIn = f.Plan != 0 ? 6 : 0;
        f.PlanWaitLeft = state == "vet_cover" ? 2 : 0;
        f.PlanPaid = state == "vet_cover" ? 0 : f.Plan != 0 ? 310 : 0;
        if (f.Plan != 0)
        {
            f.Claims.Add(new PetClaimFact { Name = "Otto", Day = 377, Bill = 300, Paid = 156 });
            f.Claims.Add(new PetClaimFact { Name = "Mochi", Day = 341, Bill = 100, Paid = 68 });
        }
        f.ShowIn = PetRules.NextShow(day) - day;
        f.ShowFee = PetCatalogue.ShowFee;
        f.Rivals = 3;
        f.RivalSellers = 2;
        if (state == "shows")
        {
            f.ShowEntered = 3;
            f.ShowEnteredIn = f.ShowIn;
            f.ShowOpens = UiClockRules.Format(PetCatalogue.ShowFrom, 0, true);   // the 12 hour clock, the longer of the two; the other samples fall back to the 24 hour one
            f.ShowShuts = UiClockRules.Format(PetCatalogue.ShowHour, 0, true);
            f.Pets[0].Entered = true;
            f.Trophies = 1;
            f.ShowLastPlace = 2;
        }
        for (int i = 0; i < f.LevelCost.Length; i++)
        {
            f.LevelCost[i] = PetCatalogue.CounterCost[i];
        }
        if (state == "counter_pick")
        {
            f.Shops.Add(new PetShopFact { Place = PetsShop, Name = "Corner Gifts" });
            f.Shops.Add(new PetShopFact { Place = PetsShopTwo, Name = "Greens on Elm" });
        }
        f.CounterLevel = state == "counter_one" ? 1 : state == "counter_three" ? 3 : 0;
        if (f.CounterLevel > 0)
        {
            f.CounterPlace = PetsShop;
            f.CounterShop = "Corner Gifts";
            f.CounterTotal = f.CounterLevel == 1 ? 1260 : 48210;
            f.Love = 118;
            PetRules.Counter(f.CounterLevel, 2400, f.Love, f.RivalSellers, 7, day, out f.Goods, out f.Stock, out f.Grooming, out f.Animals);
            f.GroomsLeft = 2;
            f.GroomFee = PetCatalogue.CounterGroomFee;
        }
        return f;
    }

    public static VentModel Pets(UiWords t, string state, VentView view = null, IPetActions act = null)
    {
        VentWords w = VentWordsOf(t);
        PetFacts f = PetFactsOf(state);
        view = view ?? new VentView();
        if (state == "pets_old")
        {
            view.Pick = PetPages.PetKey + 5;
        }
        else if (state == "counter_pick")
        {
            view.Pick = PetPages.ShopKey + PetsShopTwo;
        }
        view.Tab = state.StartsWith("care", StringComparison.Ordinal) ? PetPages.TabCare : state.StartsWith("vet", StringComparison.Ordinal) ? PetPages.TabVet
            : state.StartsWith("shows", StringComparison.Ordinal) ? PetPages.TabShows : state.StartsWith("counter", StringComparison.Ordinal) ? PetPages.TabBusiness : PetPages.TabPets;
        var m = new VentModel();
        PetPages.Fill(m, view, f, act ?? new PetStub(), w);
        return m;
    }
}
