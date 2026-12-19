using System;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// What the pets ask of the rest of the mod, set by Wiring/PetLinks while pets run and null before and after (each caller falls back to "nobody", "nothing"): who in the home can feed and
    /// walk a pet, the partner's, the flatmate's and the children's part, a post on Flare, and the rivals' pet counters.
    /// </summary>
    public static class PetBridges
    {
        public const int CarerPartner = 1, CarerStaff = 2, CarerMate = 4, CarerChild = 8;

        /// <summary>Who at the home (its street and number) can see to a pet today: the bits above.</summary>
        public static Func<string, int, int> Carers;

        /// <summary>The partner's first name, the flatmate's, and the smallest child's (for the lines about them); empty for none.</summary>
        public static Func<string> PartnerName, MateName, KidName;

        /// <summary>Children living at home (under the age of ten they are glad of an animal and are not left with it).</summary>
        public static Func<int> Kids;

        /// <summary>A moment for the player's Flare account: 0 a pet came home (name), 1 a dog won a show, 2 a pet's goodbye.</summary>
        public static Action<int, string> Moment;

        /// <summary>The happiness modifier the mod's family life keeps (<see cref="PetModifiers"/>): the type and the hours; a null does nothing.</summary>
        public static Action<string, int> Mood;

        /// <summary>Whether a rival tycoon (0 to 5) is in business at all and the name of one; for the pet counters' competition.</summary>
        public static Func<int, bool> RivalIn;
        public static Func<int, string> RivalName;

        /// <summary>The premium of the pet policy as the Insurance app lists it; set by Insurance's link: name, monthly money at the start's prices.</summary>
        public static Action<int, int> PolicyLine;

        public static void Reset()
        {
            Carers = null;
            PartnerName = MateName = KidName = null;
            Kids = null;
            Moment = null;
            Mood = null;
            RivalIn = null;
            RivalName = null;
            PolicyLine = null;
        }
    }
}
