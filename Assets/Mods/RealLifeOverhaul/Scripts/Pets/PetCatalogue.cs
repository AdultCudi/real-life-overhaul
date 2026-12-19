using System;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The animals a home can keep. A pet's kind is one of <see cref="PetCatalogue.Kinds"/>, saved as its number.</summary>
    public enum PetSpecies : byte
    {
        Dog = 0,
        Cat = 1,
        Hamster = 2,
        Bird = 3
    }

    /// <summary>What a press at a pet does. The panel at a pet offers three to a page, by <see cref="PetRules.Action"/>.</summary>
    public enum PetAct : byte
    {
        None = 0,
        Feed = 1,
        Play = 2,
        Groom = 3,
        Clean = 4,
        Train = 5,
        Stroke = 6,
        Walk = 7
    }

    /// <summary>What an action did or why it did nothing, for the notice and the self-check.</summary>
    public enum PetResult : byte
    {
        Done = 0,
        NotHungry = 1,
        NoFood = 2,
        NotBored = 3,
        CoatFine = 4,
        NothingToClean = 5,
        Tired = 6,
        CannotTrain = 7,
        Ill = 8,
        Gone = 9,
        Resting = 10,
        NoWalk = 11
    }

    /// <summary>The ways the vet's table can go: a clear check, a jab, a cure.</summary>
    public enum PetIllness : byte
    {
        None = 0,
        Mild = 1,
        Serious = 2
    }

    /// <summary>One kind of animal: its look, its price, its length of life and how fast it needs things. Money is the start's prices; rates are tenths of a point an hour.</summary>
    public sealed class PetKindDef
    {
        public string Id;            // "retriever": the key suffix of its name and its picture
        public PetSpecies Species;
        public string Rig;           // the bones it is moved by (PetRig)
        public string Model;         // its skin in the props bundle of the pets
        public int Shelter;          // the shelter's adoption fee; 0: the shelter does not have this kind
        public int Shop;             // the pet shop's price
        public int LifeMin, LifeMax; // years the kind lives, the game's years
        public int Food, Fun, Coat, Mess;   // tenths of a point an hour: food and play and the coat run down, the mess grows
        public int VetFee, JabFee;   // the check and the year's jabs at the vet
        public int Plain;            // 0xRRGGBB: the colour of the plain shape it has in an installation without the models
        public int Food10;           // the cost of a meal in tenths of the start's money
        public float Speed;          // metres a second at a walk; a run is twice that
        public float Size;           // the shoulder's height in metres, for the panel's reach and the leash
    }

    /// <summary>One trait: per mille factors on how a pet runs down and grows close, and what it does when it is left to itself.</summary>
    public sealed class PetTraitDef
    {
        public string Id;
        public int FoodPm, FunPm, CoatPm, BondPm, DropPm, WanderPm, ComePm, NoisePm;
    }

    /// <summary>
    /// Every figure of the pets (docs/features/pets.md): the kinds, the traits, the needs, the vet, the insurance, the walks, the shows and the pet counter, each with its unit and why
    /// it is what it is. Game-free: EconomyCheck's PetChecks reads every one.
    /// </summary>
    public static class PetCatalogue
    {
        // ---- the kinds

        public const int Retriever = 0, Terrier = 1, Shepherd = 2, Ginger = 3, Tabby = 4, Black = 5, Hamster = 6, Budgie = 7, Parrot = 8;
        public const int KindCount = 9;

        public static readonly PetKindDef[] Kinds =
        {
            new PetKindDef { Id = "retriever", Species = PetSpecies.Dog, Rig = "dog_retriever", Model = "pet_dog_retriever", Shelter = 140, Shop = 850, LifeMin = 11, LifeMax = 14, Food = 30, Fun = 26, Coat = 5, Mess = 14,
                VetFee = 70, JabFee = 45, Plain = 0xEDBC66, Food10 = 70, Speed = 1.6f, Size = 0.55f },
            new PetKindDef { Id = "terrier", Species = PetSpecies.Dog, Rig = "dog_terrier", Model = "pet_dog_terrier", Shelter = 110, Shop = 700, LifeMin = 13, LifeMax = 16, Food = 24, Fun = 30, Coat = 4, Mess = 11,
                VetFee = 60, JabFee = 40, Plain = 0xF7F2E6, Food10 = 45, Speed = 1.5f, Size = 0.32f },
            new PetKindDef { Id = "shepherd", Species = PetSpecies.Dog, Rig = "dog_shepherd", Model = "pet_dog_shepherd", Shelter = 150, Shop = 900, LifeMin = 10, LifeMax = 13, Food = 32, Fun = 26, Coat = 6, Mess = 15,
                VetFee = 75, JabFee = 45, Plain = 0xCC9457, Food10 = 80, Speed = 1.7f, Size = 0.58f },
            new PetKindDef { Id = "ginger", Species = PetSpecies.Cat, Rig = "cat", Model = "pet_cat_ginger", Shelter = 90, Shop = 450, LifeMin = 13, LifeMax = 17, Food = 22, Fun = 16, Coat = 4, Mess = 9,
                VetFee = 55, JabFee = 40, Plain = 0xE68C40, Food10 = 35, Speed = 1.3f, Size = 0.28f },
            new PetKindDef { Id = "tabby", Species = PetSpecies.Cat, Rig = "cat", Model = "pet_cat_tabby", Shelter = 80, Shop = 520, LifeMin = 13, LifeMax = 17, Food = 22, Fun = 16, Coat = 4, Mess = 9,
                VetFee = 55, JabFee = 40, Plain = 0x99999E, Food10 = 35, Speed = 1.3f, Size = 0.28f },
            new PetKindDef { Id = "black", Species = PetSpecies.Cat, Rig = "cat", Model = "pet_cat_black", Shelter = 70, Shop = 400, LifeMin = 13, LifeMax = 17, Food = 22, Fun = 16, Coat = 4, Mess = 9,
                VetFee = 55, JabFee = 40, Plain = 0x212124, Food10 = 35, Speed = 1.3f, Size = 0.28f },
            new PetKindDef { Id = "hamster", Species = PetSpecies.Hamster, Rig = "hamster", Model = "pet_hamster", Shelter = 15, Shop = 30, LifeMin = 2, LifeMax = 3, Food = 16, Fun = 14, Coat = 1, Mess = 8,
                VetFee = 25, JabFee = 0, Plain = 0xDB9E4D, Food10 = 8, Speed = 0.3f, Size = 0.10f },
            new PetKindDef { Id = "budgie", Species = PetSpecies.Bird, Rig = "budgie", Model = "pet_budgie", Shelter = 20, Shop = 45, LifeMin = 6, LifeMax = 9, Food = 20, Fun = 16, Coat = 1, Mess = 9,
                VetFee = 35, JabFee = 0, Plain = 0x5CBF33, Food10 = 10, Speed = 0.3f, Size = 0.18f },
            new PetKindDef { Id = "parrot", Species = PetSpecies.Bird, Rig = "parrot", Model = "pet_parrot", Shelter = 0, Shop = 650, LifeMin = 25, LifeMax = 35, Food = 22, Fun = 20, Coat = 1, Mess = 11,
                VetFee = 50, JabFee = 0, Plain = 0xC92424, Food10 = 25, Speed = 0.3f, Size = 0.34f }
        };

        // ---- the traits (per mille: 1000 is as an ordinary pet)

        public static readonly PetTraitDef[] Traits =
        {
            new PetTraitDef { Id = "playful", FoodPm = 1000, FunPm = 1350, CoatPm = 1100, BondPm = 1100, DropPm = 1000, WanderPm = 1400, ComePm = 1100, NoisePm = 1100 },
            new PetTraitDef { Id = "calm", FoodPm = 950, FunPm = 700, CoatPm = 900, BondPm = 1000, DropPm = 900, WanderPm = 600, ComePm = 900, NoisePm = 500 },
            new PetTraitDef { Id = "greedy", FoodPm = 1300, FunPm = 1000, CoatPm = 1000, BondPm = 1000, DropPm = 1000, WanderPm = 900, ComePm = 1300, NoisePm = 900 },
            new PetTraitDef { Id = "shy", FoodPm = 1000, FunPm = 900, CoatPm = 1000, BondPm = 800, DropPm = 1200, WanderPm = 700, ComePm = 400, NoisePm = 400 },
            new PetTraitDef { Id = "loyal", FoodPm = 1000, FunPm = 1000, CoatPm = 1000, BondPm = 1300, DropPm = 500, WanderPm = 800, ComePm = 1500, NoisePm = 800 },
            new PetTraitDef { Id = "curious", FoodPm = 1000, FunPm = 1150, CoatPm = 1050, BondPm = 1000, DropPm = 1000, WanderPm = 1600, ComePm = 900, NoisePm = 1000 },
            new PetTraitDef { Id = "lazy", FoodPm = 900, FunPm = 800, CoatPm = 700, BondPm = 1000, DropPm = 1000, WanderPm = 500, ComePm = 700, NoisePm = 600 },
            new PetTraitDef { Id = "noisy", FoodPm = 1000, FunPm = 1100, CoatPm = 1000, BondPm = 1000, DropPm = 1000, WanderPm = 1100, ComePm = 1000, NoisePm = 1900 }
        };

        public static readonly string[] Names =
        {
            "Biscuit", "Pepper", "Mochi", "Juno", "Ziggy", "Poppy", "Waffles", "Olive", "Bruno", "Mabel", "Pickle", "Willow", "Rusty", "Nala", "Teddy", "Maple",
            "Clover", "Basil", "Sunny", "Pip", "Hazel", "Otto", "Luna", "Fudge", "Daisy", "Biggles", "Misty", "Cosmo", "Ruby", "Tilly"
        };

        // ---- the home

        public const int MostPets = 4;                 // living in one home at the most: a bowl and a place each
        public const int SqmFirst = 30;                // square metres that hold a dog or two small animals; room for one more small animal with each so many beyond
        public const int SqmEach = 40;
        public const int UnitsMost = 8;                // the room of the largest home, in units (a dog takes two, another animal one)
        public const int SqmUnknown = 90;              // a home whose size the game does not say
        public const int HomeNoneChance = 18;          // per cent of rented homes whose landlord allows no pet at all
        public const int HomeNoDogsChance = 14;        // ...and, of the rest, whose landlord allows no dog
        public const int DepositDays = 3;              // days of the rent kept as a pet deposit at the first pet in a rented home, given back with the last pet's going
        public const int LandlordFeeDays = 2;          // days of the rent a landlord charges each month for an animal the home does not allow (the player moved in with it)

        // ---- needs (points 0 to 100; 100 is as well as can be)

        public const int NeedMax = 100;
        public const int FeedFills = 100;              // a meal fills the food to the top
        public const int HungryBelow = 85;             // a meal is refused above this: not hungry
        public const int PlayGives = 35;               // a game of play gives this much fun
        public const int PlayBelow = 92;
        public const int GroomGives = 70;
        public const int GroomBelow = 90;
        public const int CleanBelow = 20;              // a clean-up is wanted from this mess up
        public const int WalkFun = 60;                 // a walk of a full distance gives this much fun
        public const int StrokeBond = 2;
        public const int MoodHappy = 70, MoodFine = 45, MoodSad = 25;
        public const int MessSick = 85;                // a mess this deep makes a pet ill
        public const int FoodStarving = 12;

        // ---- bond (0 to 1000)

        public const int BondMax = 1000;
        public static readonly int[] BondFeed = { 2, 3 };      // per act; the second is for a hungry pet
        public const int BondPlay = 5;
        public const int BondGroom = 3;
        public const int BondTrain = 4;
        public const int BondWalk = 9;
        public const int BondDropDays = 3;             // days of being left alone before the bond starts to fall
        public const int BondDrop = 2;                 // a day, per mille factor of the trait applied
        public static readonly int[] BondSteps = { 150, 350, 650, 900 };   // under the first a pet is a stranger, then familiar, a friend, close, and devoted from the last

        // ---- age and health

        public const int YoungYears = 1;               // a pet is young under this many of the game's years
        public const int SeniorPercent = 72;           // per cent of its life from which a pet is old
        public const int WarnPercent = 92;             // per cent of its life from which it is told that it is slowing
        public const int HealthMax = 100;
        public const int HealthMend = 3;               // a day of good care
        public const int HealthNeglect = 6;            // a day of hunger or filth
        public const int IllChanceBase = 7;            // per thousand a day, of an ordinary adult
        public const int IllSenior = 3;                // times as likely for an old pet
        public const int IllNeglect = 3;               // times as likely when it is neglected, and again when it is overdue for its jabs
        public const int IllSeriousDays = 4;           // days ill before a mild illness turns serious
        public const int IllGraveDays = 9;             // days ill in all before a serious illness may end its life, unless it never dies of illness
        public const int IllHealth = 5;                // a day ill, health falls so much more
        public const int CheckDays = 1;                // years between the vet's checks (the year of the game)
        public const int CheckDueDays = 7;             // days before the check is due that the app says so
        public const int GraceDays = 14;               // days past a check's year before it counts as overdue for the illness chance

        // ---- the vet (the start's prices; the fee of each kind is in its row)

        public const int CureMild = 45, CureSerious = 160;
        public const int SeriousMore = 2;              // times the fee for a serious illness's visit

        // ---- insurance (a month's premium, the cap a year, the part the policy pays over the excess)

        public const int PlanNone = 0, PlanBasic = 1, PlanFull = 2;
        public static readonly int[] PlanPremium = { 0, 12, 24 };      // per pet a month, at the start's prices
        public static readonly int[] PlanShare = { 0, 60, 85 };        // per cent of a bill over the excess
        public static readonly int[] PlanExcess = { 0, 40, 20 };
        public static readonly int[] PlanCap = { 0, 2500, 9000 };      // paid in a year at the most
        public const int PlanWait = 3;                                 // days before a policy pays at all
        public const int PlanOldPercent = 150;                         // per cent of the premium for an old pet
        public const int PlanLapseMisses = 2;                          // premiums missed running that end a policy

        // ---- walks

        public const int WalkMetres = 250;             // a full walk, as the pushchair walk is
        public const int WalkLeast = 60;               // metres before the walk may be ended by the key
        public const int WalkPart = 100;               // metres from which a short walk is still a walk
        public const int StopEvery = 34;               // seconds of walking between the dog's stops, about
        public const int StopFor = 5;                  // seconds it stands sniffing
        public const int MeetEvery = 120;              // seconds of walking between the chances of meeting another owner
        public const int MeetChance = 55;              // per cent that a chance is a meeting
        public const int WalkMessCuts = 100;           // per cent of a dog's mess a full walk takes away
        public const int WalkCityMost = 2;             // dogs walked by the city's people at once, near the player: a pool
        public const int WalkSights = 4;               // the lines a walk's sights are drawn from
        public const int MeetLines = 3;                // the lines another owner says
        public const int MeetFun = 6;                  // points of fun a meeting with another dog gives

        // ---- shows

        public const int ShowEvery = 20;               // the city's dog show falls on every day that is this many days apart
        public const int ShowDayOfCycle = 12;
        public const int ShowEnterAhead = 5;           // days before it that a dog may be entered
        public const int ShowFee = 60;                 // the entry, at the start's prices
        public const int ShowGroomWithin = 1;          // days since the last grooming at the most for a show coat
        public const int ShowTrainLeast = 20;          // training points a dog needs to be entered
        public const int ShowField = 9;                // dogs in the ring besides the player's
        public static readonly int[] ShowPrize = { 0, 600, 250, 120 };
        public const int ShowHour = 17;                // the hour the ring closes: a dog entered and not shown by then has missed it
        public const int ShowFrom = 9;                 // the hour the ring opens on the day

        // ---- training (a dog and a parrot learn tricks)

        public const int TrainGives = 6;
        public const int TrainMax = 100;
        public const int TrainBelowMood = 25;          // a pet in a poor mood learns nothing

        // ---- the pet counter in the player's own shop

        public const int CounterLevels = 3;
        public static readonly int[] CounterCost = { 0, 1800, 3200, 5500 };    // the fit-out to each level, at the start's prices (the one it goes to)
        public static readonly int[] CounterShare = { 0, 6, 10, 15 };          // per cent of a shop's day the counter's goods bring, at an average district
        public static readonly int[] CounterFloor = { 0, 35, 70, 120 };        // a day's least, at the start's prices, whatever the shop's day was
        public const int CounterStockPercent = 55;                             // per cent of the goods' sales that the stock cost
        public const int CounterGroomLevel = 2;                                // from this level there is a grooming table
        public const int CounterGroomShare = 40;                               // per cent of the goods' sales again, for the grooming
        public const int CounterAnimalLevel = 3;                               // from this level the shop sells animals
        public const int CounterAnimalMargin = 220;                            // a day's sale of animals, at the start's prices
        public const int CounterRivalCut = 9;                                  // per cent less a day for each rival tycoon in business who sells pet goods
        public const int CounterGroomFee = 35;                                 // a customer's dog groomed by the player's own hand, at the start's prices
        public const int CounterGroomsADay = 3;                                // customers' dogs the player may groom by hand in a day
        public const int CounterGroomSeconds = 6;                              // seconds the player is at the table for one
        public const int CounterLoveFrom = 70, CounterLoveTo = 140;            // a district's love of pets, per cent
        public static readonly string[] CounterKinds = { "giftshop", "supermarket", "fruitandvegetablestore", "florist", "hairdresser" };

        // ---- the rivals

        public const int RivalsWithShops = 2;          // of the three tycoons, so many sell pet goods, the one who does not drawn from the save's seed
        public const int RivalRingDogs = 3;            // the first dogs of a show's ring are the tycoons' own, one each while they are in business

        // ---- the city's people and the family

        public const int HomeReactionDays = 30;        // days between a home's remarks about the mess or the noise
        public const int NoiseChance = 6;              // per cent a day that a noisy pet is complained of
        public const int CarerFeedHour = 8;            // the hour a carer feeds a pet that is hungry
        public const int CarerWalkHour = 18;           // the hour a carer walks a dog
        public const int CarerWalkFunBelow = 55;
        public const int CarerFoodCost = 6;            // a carer buys a meal when the cupboard is empty, at the start's prices, from the player's money
        public const int ChildBond = 1;                // points of bond a day a child at home adds to a pet they play with
        public const int ClaimsKept = 8;               // the vet's bills an insurer answered, kept for the Insurance app's claims

        // ---- food and the pet shop's goods

        public const int MealsPerBag = 14;
        public const int BagPrice = 22;                // at the start's prices
        public const int BagDeliveryFee = 4;           // the bag delivered tomorrow
        public const int MealsMost = 90;               // meals in the cupboard at the most
        public static readonly int[] KitPrice = { 60, 40, 45, 65 };    // the kit of a dog, a cat, a hamster, a bird (bed or cage, bowls, litter): what the shop adds to a pet's price
        public const int ToyPrice = 12;
        public const int ToyFun = 4;                   // per cent fewer points of fun lost an hour for a pet with a toy, each of up to three

        public static PetKindDef Kind(int kind) => Kinds[Math.Max(0, Math.Min(KindCount - 1, kind))];

        public static PetSpecies SpeciesOf(int kind) => Kind(kind).Species;

        /// <summary>The kinds the shelter has and the shop sells, of a species (or all species with -1), in the table's order.</summary>
        public static int Count(PetSpecies species) => species == PetSpecies.Dog ? 3 : species == PetSpecies.Cat ? 3 : 1 + (species == PetSpecies.Bird ? 1 : 0);
    }
}
