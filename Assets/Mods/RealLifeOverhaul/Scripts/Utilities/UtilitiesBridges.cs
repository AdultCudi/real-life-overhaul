using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>What the utilities read from the rest of the mod (Wiring/UtilityLinks); each left null acts as that feature off.</summary>
    public static class UtilitiesBridges
    {
        /// <summary>The player's credit grade, very poor 0 to excellent 5.</summary>
        public static Func<int> Grade;

        /// <summary>The people living at a home of the player's besides the player.</summary>
        public static Func<BuildingRegistration, int> Household;

        /// <summary>Keeps a business closed some hours as the utilities' closure; false if someone else closed it or it cannot be kept.</summary>
        public static Func<BuildingRegistration, int, bool> CloseFor;

        /// <summary>A business has what it lacked again: the utilities' closure on it ends (another may still hold it).</summary>
        public static Action<BuildingRegistration> Release;

        /// <summary>A line in the Business desk's messages saying why a business is closed: its key and names.</summary>
        public static Action<string, Dictionary<string, string>> Record;

        /// <summary>Thousandths of a day's work the tech firm at a place would get at a speed (Mbps); -1 for a place with no tech firm.</summary>
        public static Func<BuildingRegistration, int, int> FirmWork;

        /// <summary>The orders a day the online shop at a place could take at a speed (Mbps); -1 for a place with no online shop.</summary>
        public static Func<BuildingRegistration, int, int> ShopMost;

        /// <summary>Fills in the buildings of the player's online shops; false while the online shops are not running.</summary>
        public static Func<List<BuildingRegistration>, bool> Shops;

        /// <summary>True for a building that is a warehouse of the player's fitted out as a data centre: the only place a leased line is sold. Default: none, so none is sold.</summary>
        public static Func<BuildingRegistration, bool> LineSite;

        /// <summary>Sets the game's destination at a street and a number and closes the phone (the Tech app's own Go to the desk); false if it cannot be. Default: none, so the Lines tab only
        /// says where to go.</summary>
        public static Func<string, int, bool> Destination;

        /// <summary>The names of the city's rival tech firms, the buyers of the line tenders, in the cast's order (Tech/Hiring/HiringCatalogue.RivalFirms). Default: none, so a buyer is "A
        /// cloud firm".</summary>
        public static Func<string[]> RivalNames;

        /// <summary>Puts the headquarters' line tender session into the desk sessions' registry (true) or takes it out (false). Default: none, so no session is held.</summary>
        public static Action<bool> LineSessions;

        /// <summary>The credit grade, fair (2) while nothing says otherwise.</summary>
        public static int GradeNow
        {
            get
            {
                Func<int> grade = Grade;
                return grade != null ? grade() : 2;
            }
        }

        /// <summary>The homes and businesses the population counts in a district (by the game's id), for the size of a district the network had no place for;
        /// -1 for none counted. Default: none.</summary>
        public static Func<string, int> Homes;

        /// <summary>A district's middle on the city's map, metres (x, then z), for its distance from the districts the catalogue lists; null for none known. Default: none.</summary>
        public static Func<string, float[]> Middle;

        /// <summary>A district's homes and businesses against the anchor day's, thousandths, by the game's id (the living population); 0 for none, as before. Default: none.</summary>
        public static Func<string, int> Connections;

        /// <summary>Thousandths of a kWh a place uses on a day beyond its floor's own: the cold room at a warehouse or a factory (Economy/Logistics). Default: none.</summary>
        public static Func<BuildingRegistration, int, long> ExtraPower;

        public static void Reset()
        {
            ExtraPower = null;
            Connections = null;
            Homes = null;
            Middle = null;
            Grade = null;
            Household = null;
            CloseFor = null;
            Release = null;
            Record = null;
            FirmWork = null;
            ShopMost = null;
            Shops = null;
            LineSite = null;
            Destination = null;
            RivalNames = null;
            LineSessions = null;
        }
    }
}
