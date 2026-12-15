using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>Whose character somebody the player knows is drawn with: the family's two, the social life's, the roommate's.</summary>
    public enum KnownCast { Partner, Mother, Social, Roommate }

    /// <summary>Somebody the player knows and the light body they are drawn with. The entries belong to the links and are used again at the next ask: copy what is kept.</summary>
    internal sealed class KnownPerson
    {
        public KnownCast Cast;
        public int Index = -1;   // in the social life's cast, else -1
        public int Seed;         // what their face is rolled from, as on their contact picture
        public bool Female;
        public int Age;          // years, as their look has it; 0: their feature's own record says, when they are dressed
        public CityPerson Body;  // out already; else null until Ready
    }

    /// <summary>
    /// The doors to the features whose people are drawn in detail (PersonDoubles), filled by Wiring/Wiring.KnownPeopleLinks: family
    /// life, the social life and the roommate. Asked behind a black or loading screen only. With a door left null nobody is.
    /// </summary>
    internal static class CharacterBridges
    {
        /// <summary>Adds the people likeliest to be seen next to the list, likeliest first: who is out, then who is waiting. Null: nobody.</summary>
        internal static Action<List<KnownPerson>> Known;

        /// <summary>
        /// Makes and dresses their light body on its shelf if it is not so already, and sets <see cref="KnownPerson.Body"/> (left null
        /// if it cannot be had now). True if it built anything, so that the frame has had its work.
        /// </summary>
        internal static Func<KnownPerson, bool> Ready;

        /// <summary>The last <see cref="Ready"/> met a fault, which is in the log; whoever reads it clears it.</summary>
        internal static bool ReadyFailed;

        internal static void Reset()
        {
            Known = null;
            Ready = null;
            ReadyFailed = false;
        }
    }
}
