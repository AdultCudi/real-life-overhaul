using System.Collections.Generic;

namespace RealLifeOverhaul.Pets
{
    /// <summary>One living pet of the player's. Needs and bond are points; days are the game's day numbers; a day of 0 or less is "never".</summary>
    public sealed class PetRecord
    {
        public int Id;               // 1 up, never reused in a save
        public int Kind;             // <see cref="PetCatalogue.Kinds"/>
        public string Name = string.Empty;
        public bool Male;
        public int Born;            // the day it was born: a pet may come at any age, so it is often before the day of the start
        public int Adopted;         // the day it came home
        public int LifeDays;        // its whole life, drawn at its coming (<see cref="PetRules.LifeDays"/>)
        public int TraitA, TraitB;
        public int Food = 100, Fun = 80, Coat = 90, Mess, Health = 100, Bond, Training;
        public int Ill;             // <see cref="PetIllness"/>
        public int IllSince;
        public int LastCheck;       // the day of its last check at the vet
        public int JabsUntil;       // the last day its jabs hold
        public int LastFed, LastPlay, LastGroom, LastWalk, LastTouch;   // the days of each, whoever of the home did it
        public int Walks, Metres;   // all its walks with the player (one with somebody else of the home is not among them)
        public int Toys;            // 0 to 3
        public bool Ageless;        // this pet never grows old (set on its page)
        public int Shows, Wins;     // dog shows entered and won
        public int Carer;           // who fed it last: 0 the player, 1 the partner, 2 the household's staff, 3 a roommate, 4 a child
        public int WarnedOld;       // 1 once it was told that this pet is old, 2 once that it is slowing
        public int Ate;             // the hour stamp of its last meal
        public int Stroked;         // the hour stamp of the last stroke that did it good

        public PetKindDef Def => PetCatalogue.Kind(Kind);
        public PetSpecies Species => PetCatalogue.SpeciesOf(Kind);
    }

    /// <summary>A pet that has died: kept for the page "In memory".</summary>
    public sealed class PetMemory
    {
        public string Name = string.Empty;
        public int Kind, Born, Died, Bond, Wins;
        public int Cause;           // 0 old age, 1 an illness, 2 it went to a new home through the shelter
    }

    /// <summary>A vet's bill the pets' insurer answered: kept for the Insurance app's claims.</summary>
    public sealed class PetClaim
    {
        public string Name = string.Empty;
        public int Day, Bill, Paid;   // the bill and what the insurer paid of it, whole money as it was paid
    }

    /// <summary>The player's pets in the save, with what goes with them: the cupboard, the insurance, the show and the counter at their shop.</summary>
    public sealed class PetSave
    {
        public int Seed;            // the save's own, for every draw
        public int LastDay;         // the last day lived
        public int LastStamp;       // day * 24 + hour of the last hour gone through
        public int NextId = 1;
        public readonly List<PetRecord> Pets = new List<PetRecord>(PetCatalogue.MostPets);
        public readonly List<PetMemory> Memories = new List<PetMemory>(8);
        public readonly List<PetClaim> Claims = new List<PetClaim>(PetCatalogue.ClaimsKept);
        public int Meals;           // meals in the cupboard
        public int Due, DueDay;     // meals on their way and the day they come
        public int Plan;            // <see cref="PetCatalogue.PlanBasic"/> or full; 0 none
        public int PlanSince, PlanDue, PlanMissed, PlanYear, PlanPaid;
        public int ShowDay;         // the day of the show the player entered, 0 for none
        public int ShowPet;         // the pet's id
        public int ShowLast;        // the last show's day the player's dog was in the ring
        public int ShowPlace;       // ...and the place it took there
        public int Trophies;
        public string CounterPlace = string.Empty;   // the shop with the pet counter ("street~number"), empty for none
        public int CounterLevel;
        public int CounterDay;      // the last day the counter was reckoned
        public long CounterTotal;   // what it has taken, net of its stock
        public int CounterGroomDay; // the last day the player groomed a customer's dog at the counter by hand
        public int CounterGrooms;   // ...and how many that day
        public int Helpers = PetRules.HelpAll;   // who may feed and walk the pets: bits (PetRules.HelpPartner and the others), the player's own choice
        public int Deposit;         // the rent kept for a pet in a rented home, the start's money, given back when the last pet goes
        public int Told;            // bits of the remarks made once (<see cref="PetRules.Told"/>)
        public int RemarkDay;       // the last day the home remarked on the mess or the noise
        public int Metres;          // all the walks, the player's
        public int Lost;            // pets that died, counted
        public int OfferWeek;       // the week the bits below are of
        public int OfferTaken;      // the animals on offer that week the player took home: a bit a slot, the shelter's from bit 0 and the pet shop's from bit 8
        public int LandlordDay;     // the last day a landlord charged for an animal the home does not allow
        public string HomePlace = string.Empty;   // the home the animals live in ("street~number"), empty for none yet (PetRules.HomeKept)

        public bool Any => Pets.Count > 0;

        public PetRecord Find(int id)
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

        public int Dogs()
        {
            int n = 0;
            for (int i = 0; i < Pets.Count; i++)
            {
                n += Pets[i].Species == PetSpecies.Dog ? 1 : 0;
            }
            return n;
        }
    }
}
