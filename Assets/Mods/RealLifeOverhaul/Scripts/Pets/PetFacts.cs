using System.Collections.Generic;

namespace RealLifeOverhaul.Pets
{
    /// <summary>One pet as a page shows it. Sums are today's whole money.</summary>
    public sealed class PetFact
    {
        public int Id, Kind;
        public PetSpecies Species;
        public string Name = string.Empty;
        public int AgeDays;
        public bool Male, Ageless, OnWalk, Walkable, Trainable, JabsDue, Entered;
        public int Stage;           // 0 young, 1 grown, 2 old
        public int Food, Fun, Coat, Mess, Health, Mood, MoodTier, Bond, BondLevel, Training, TraitA, TraitB, Ill, Toys;
        public int CheckIn;         // days to the yearly check; 0 or less: it is due
        public int Bill, Pays;      // a visit to the vet today, and what the policy would pay back of it
        public int Walks, Metres, Shows, Wins;
        public int Carer;           // who fed it last: 0 the player, 1 the partner, 2 the staff, 3 a roommate, 4 a child
        public PetRefusalShow ShowWhy;   // why it cannot be entered in the show, None for a dog that can
    }

    /// <summary>A pet remembered.</summary>
    public sealed class PetMemoryFact
    {
        public string Name = string.Empty;
        public int Kind, AgeDays, BondLevel, Wins;
        public int Cause;           // 0 old age, 1 an illness, 2 it went to a new home
    }

    /// <summary>A vet's bill the policy answered.</summary>
    public sealed class PetClaimFact
    {
        public string Name = string.Empty;
        public int Day, Bill, Paid;
    }

    /// <summary>One of the player's shops that can hold the pet counter.</summary>
    public sealed class PetShopFact
    {
        public string Place = string.Empty, Name = string.Empty;
    }

    /// <summary>
    /// Everything the Pets pages read, in plain data: the director fills it from the save and the game, and the samples and the checks fill it by hand. Sums are today's whole
    /// money unless a name says otherwise.
    /// </summary>
    public sealed class PetFacts
    {
        public const int ShelterPlace = 0, ShopPlace = 1, VetPlace = 2, PlaceCount = 3;   // the three places, as PetPlace numbers them

        public bool Ready = true;            // pets run for this save
        public bool AllAgeless;              // the option that no animal grows old or dies is on: it goes before each one's own switch
        public bool Guest;                   // a guest in a Going Public session keeps no pets
        public int Day, DaysPerYear = 28;
        public long Cash;
        public readonly List<PetFact> Pets = new List<PetFact>(PetCatalogue.MostPets);
        public readonly List<PetMemoryFact> Memories = new List<PetMemoryFact>(PetRules.MemoriesKept);

        // Care: the cupboard, the helpers, the home, the places.
        public int Meals, Due, BagPrice, MealsPerBag = PetCatalogue.MealsPerBag;
        public bool CanOrder;
        public int Helpers = PetRules.HelpAll;   // who may feed and walk the pets, the player's choice (bits)
        public int AtHome;                        // who of them lives at the home now (bits)
        public bool HasHome, Owned;
        public bool Boarded;                 // there are pets and no home for them: they are looked after elsewhere and want for nothing
        public string Home = string.Empty;   // the home they live in, its address in words
        public int Landlord;                 // 0 allows pets, 1 no dogs, 2 none
        public int Capacity, Used, Deposit;
        public readonly string[] Places = new string[PlaceCount];   // where each place stands, in words; null while it has no floor

        // The vet and the cover.
        public int Plan, PlanDueIn, PlanMissed, PlanPaid, PlanWaitLeft;
        public readonly int[] Premium = new int[3];   // a month for the pets of now, by plan
        public readonly int[] Excess = new int[3], Cap = new int[3], Share = new int[3];
        public readonly List<PetClaimFact> Claims = new List<PetClaimFact>(PetCatalogue.ClaimsKept);

        // The show.
        public int ShowIn;                   // days to the next show that can be entered
        public int ShowFee, ShowEntered;     // the fee; the pet entered (its id), 0 for none
        public int ShowEnteredIn;            // days to the show it is entered for
        public string ShowOpens, ShowShuts;  // the ring's hours on the player's clock (PetText.Hour); the page falls back to the 24 hour one
        public int Trophies, ShowLastPlace;  // the last ring's placing, 0 for none yet
        public int Rivals;                   // rival tycoons in business: each has a dog in the ring

        // The counter.
        public readonly List<PetShopFact> Shops = new List<PetShopFact>(8);
        public int CounterLevel;
        public string CounterPlace = string.Empty, CounterShop = string.Empty;
        public long CounterTotal;
        public int Goods, Animals, Grooming, Stock;   // a day at the counter by the rule, with the shop's trade of now
        public int Love;                     // the district's love of pets, per cent
        public int RivalSellers;             // rival tycoons in business who sell pet goods
        public int GroomsLeft, GroomFee;
        public readonly int[] LevelCost = new int[PetCatalogue.CounterLevels + 1];

        public PetFact Find(int id)
        {
            for (int i = 0; i < Pets.Count; i++)
            {
                if (Pets[i].Id == id)
                {
                    return Pets[i];
                }
            }
            return null;
        }
    }
}
