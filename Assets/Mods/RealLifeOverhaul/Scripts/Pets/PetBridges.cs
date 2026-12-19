using System;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// What the pets ask of the rest of the mod, set by Wiring/PetLinks while the mod runs and null before and after (each caller falls back to "nobody", "nothing"): who in the
    /// home can feed and walk a pet, how the people of the home take an animal, a moment for Flare, and the rival tycoons' part.
    /// </summary>
    public static class PetBridges
    {
        /// <summary>Who lives at the home (its street and number) and can see to a pet: the bits of PetRules.HelpPartner and the others.</summary>
        public static Func<string, int, int> AtHome;

        /// <summary>The partner's first name and the roommate's (for the lines about them); empty for none.</summary>
        public static Func<string> PartnerName, MateName;

        /// <summary>The partner was let down a little (they mind the animal): the family's own call.</summary>
        public static Action PartnerMinds;

        /// <summary>A moment for the player's Flare account: 1 a pet came home, 2 a dog won a show, 3 a pet's goodbye; with the pet's name.</summary>
        public static Action<int, string> Moment;

        /// <summary>Whether a rival tycoon (0 to 2) is in business, and their name; for the pet goods they sell and their dog in the show's ring.</summary>
        public static Func<int, bool> RivalIn;
        public static Func<int, string> RivalName;

        /// <summary>Opens the Insurance app on its page of the pets' cover. False if it could not.</summary>
        public static Func<bool> OpenCover;

        public static void Reset()
        {
            AtHome = null;
            PartnerName = MateName = null;
            PartnerMinds = null;
            Moment = null;
            RivalIn = null;
            RivalName = null;
            OpenCover = null;
        }
    }
}
