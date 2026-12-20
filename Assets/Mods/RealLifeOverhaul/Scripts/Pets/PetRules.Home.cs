using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The rules of the pets' home: which of the player's homes it is, what becomes of them with none, its room, its landlord, and whether one more animal may come to it.</summary>
    public static partial class PetRules
    {
        /// <summary>
        /// Which of the player's homes the pets live in (their places, as the save lists them): the one the family has made its home, else the one kept as the pets' own, else the
        /// first; -1 with no home at all.
        /// </summary>
        public static int HomeOf(List<string> homes, string family, string own)
        {
            int at = homes.IndexOf(family);
            at = at >= 0 ? at : homes.IndexOf(own);
            return at >= 0 ? at : homes.Count > 0 ? 0 : -1;
        }

        /// <summary>
        /// The home to keep as the pets' own, with the player in <paramref name="here"/> (one of their homes; empty anywhere else). It is set where an animal comes home: with no
        /// animal yet that is the home the player came into last, and a dog brought into another home of theirs on its lead has come home there. It stays until it is no longer
        /// the player's; then, and for animals that never had one of their own, it is the next the player comes into. The family's home goes before all of it.
        /// </summary>
        public static string HomeKept(List<string> homes, string family, string own, string here, bool animals, bool dog)
        {
            if (homes.Contains(family))
            {
                return family;
            }
            if (homes.Count == 1)
            {
                return homes[0];
            }
            return homes.Contains(here) && (dog || !animals || !homes.Contains(own)) ? here : own;
        }

        public static int Units(PetSpecies species) => species == PetSpecies.Dog ? 2 : 1;

        /// <summary>The room a home has for animals, in units: two for the first, and one more for each so many square metres.</summary>
        public static int Capacity(int sqm)
        {
            int s = sqm > 0 ? sqm : PetCatalogue.SqmUnknown;
            return Math.Min(PetCatalogue.UnitsMost, 2 + Math.Max(0, (s - PetCatalogue.SqmFirst) / PetCatalogue.SqmEach));
        }

        public static int Used(PetSave s)
        {
            int units = 0;
            for (int i = 0; i < s.Pets.Count; i++)
            {
                units += Units(s.Pets[i].Species);
            }
            return units;
        }

        /// <summary>0 the landlord allows animals, 1 no dogs, 2 none: a rented home's, drawn from the save and the address; an owned one has no landlord.</summary>
        public static int Landlord(int seed, string street, int number, bool owned)
        {
            if (owned)
            {
                return 0;
            }
            int r = Roll(seed, Text(street), number, 81, 100);
            return r < PetCatalogue.HomeNoneChance ? 2 : r < PetCatalogue.HomeNoneChance + PetCatalogue.HomeNoDogsChance ? 1 : 0;
        }

        public static bool Allowed(int landlord, PetSpecies species) => landlord == 0 || (landlord == 1 && species != PetSpecies.Dog);

        /// <summary>The deposit of a rented home that allows pets, whole money at the start's prices, from its day's rent; none for an owned home or for a pet already in it.</summary>
        public static int Deposit(float rentPerDay) => rentPerDay <= 0f ? 0 : (int)Math.Min(100000f, rentPerDay * PetCatalogue.DepositDays);

        /// <summary>
        /// What a landlord charges a month for an animal the home does not allow (the player moved in with it): so many days of the rent, whole money at the start's prices;
        /// nothing for an animal that is allowed or a home with no rent.
        /// </summary>
        public static int LandlordFee(int landlord, PetSpecies species, float rentPerDay) =>
            Allowed(landlord, species) || rentPerDay <= 0f ? 0 : (int)Math.Min(100000f, rentPerDay * PetCatalogue.LandlordFeeDays);

        /// <summary>Whether the player may take a pet of a kind home now.</summary>
        public static PetRefusal CanTake(PetSave s, int kind, int landlord, int sqm, bool off, bool guest)
        {
            if (off)
            {
                return PetRefusal.Off;
            }
            if (guest)
            {
                return PetRefusal.Guest;
            }
            PetKindDef d = PetCatalogue.Kind(kind);
            if (s.Pets.Count >= PetCatalogue.MostPets)
            {
                return PetRefusal.Full;
            }
            if (Used(s) + Units(d.Species) > Capacity(sqm))
            {
                return PetRefusal.NoRoom;
            }
            if (!Allowed(landlord, d.Species))
            {
                return PetRefusal.Landlord;
            }
            return PetRefusal.None;
        }

        /// <summary>Whether the pets are boarded, with no home of the player's to live in: time goes by without them (<see cref="Wait"/>). A guest's are not asked about.</summary>
        public static bool Boarded(int pets, bool home, bool guest) => pets > 0 && !home && !guest;
    }
}
