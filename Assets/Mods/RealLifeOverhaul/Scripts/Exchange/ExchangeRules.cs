using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>Why the desk is, or is not, what the apps' buttons send the player to.</summary>
    public enum ExchangeWay
    {
        Desk = 0,        // papers are signed at the Exchange House
        Off = 1,         // the option is off
        NoBuilding = 2,  // no building could hold the house
        NoPavement = 3,  // the building has no pavement at its door (or no door)
        Held = 4,        // a test holds the house away
        Failed = 5       // the director or the house failed and stood down
    }

    /// <summary>
    /// The Exchange House's rules, game-free so they are checked offline: which building holds it (the same on every machine), the
    /// one decision whether papers are signed at the desk or in the apps, and the number each desk entry carries.
    /// </summary>
    public static class ExchangeRules
    {
        /// <summary>
        /// The one decision: the desk when the option is on, the house is found with a door front, nothing holds it away and nothing failed;
        /// else the reason, in the order a player would meet it. Apps keep their buttons for every answer but <see cref="ExchangeWay.Desk"/>.
        /// </summary>
        public static ExchangeWay Way(bool optionOn, bool failed, bool found, bool usable, bool held)
        {
            if (!optionOn)
            {
                return ExchangeWay.Off;
            }
            if (failed)
            {
                return ExchangeWay.Failed;
            }
            if (held)
            {
                return ExchangeWay.Held;
            }
            if (!found)
            {
                return ExchangeWay.NoBuilding;
            }
            return usable ? ExchangeWay.Desk : ExchangeWay.NoPavement;
        }

        /// <summary>The log's words for a way other than the desk: why papers are signed in the apps.</summary>
        public static string WayWords(ExchangeWay way)
        {
            switch (way)
            {
                case ExchangeWay.Desk: return "the desk is open";
                case ExchangeWay.Off: return "the option is off";
                case ExchangeWay.Failed: return "the Exchange House failed and stood down";
                case ExchangeWay.Held: return "a test holds the house away";
                case ExchangeWay.NoBuilding: return "no building could hold it";
                default: return "no pavement at its door";
            }
        }

        /// <summary>True for the building at 13 10th Street.</summary>
        public static bool IsHome(string street, int number) => number == ExchangeCatalogue.HomeNumber && string.Equals(street, ExchangeCatalogue.HomeStreet, StringComparison.Ordinal);

        /// <summary>The house's permanent address as the game writes one ("13 10th Street"), from the street's name.</summary>
        public static string HomeAddress(string streetName)
        {
            return ExchangeCatalogue.HomeNumber.ToString(System.Globalization.CultureInfo.InvariantCulture) + " "
                   + (string.IsNullOrEmpty(streetName) ? ExchangeCatalogue.HomeStreetName : streetName);
        }

        /// <summary>True for a registration that holds no business and is nobody's: the house may stand in its building.</summary>
        public static bool NoBusinessIn(string businessType, bool rentedByPlayer, bool ownedByPlayer, string businessOwner)
        {
            return (string.IsNullOrEmpty(businessType) || businessType == ExchangeCatalogue.NoBusiness) && !rentedByPlayer && !ownedByPlayer && string.IsNullOrEmpty(businessOwner);
        }

        /// <summary>
        /// True if a building may hold the house: an office building of the city's own with a door the player can walk to, no fence and no
        /// special service, nobody's (the player's, or in a Going Public session another player's), no business in it and no layout left inside,
        /// and no other feature's claim on it.
        /// </summary>
        public static bool Serves(string buildingType, bool hasDoor, bool fenced, bool specialService, bool converted, bool players, bool noBusiness, bool layoutLeft, bool heldByOther)
        {
            return buildingType == ExchangeCatalogue.Office && hasDoor && !fenced && !specialService && !converted && !players && noBusiness && !layoutLeft && !heldByOther;
        }

        /// <summary>
        /// Which of the city's buildings holds the house: the permanent one when it serves (<paramref name="home"/> its index, -1 if the city has
        /// none), else the largest that serves in Lower Manhattan, else the largest in any district; ties by the address in ordinal order
        /// (<see cref="SpecialNameBook.PickLargest"/>), the same on every machine. -1 for none. <paramref name="taken"/> is another feature's
        /// building (a claim, a reservation); the house's own reservation is no claim.
        /// </summary>
        public static int Pick(int count, int home, Func<int, bool> serves, Func<int, bool> preferred, Func<int, int> sqm, Func<int, string> street, Func<int, int> number,
            Func<string, int, bool> taken, out bool permanent)
        {
            permanent = false;
            if (home >= 0 && home < count && serves != null && serves(home))
            {
                permanent = true;
                return home;
            }
            Func<int, bool> fitsNear = i => serves(i) && preferred(i);
            int near = SpecialNameBook.PickLargest(count, fitsNear, sqm, street, number, taken);
            return near >= 0 ? near : SpecialNameBook.PickLargest(count, serves, sqm, street, number, taken);
        }

        /// <summary>
        /// Whether the building the house stands in is whole on every list the game and the mod keep: filed in the book, its name and its kind
        /// on the game's card, off the market (BizMan's page names its owner, never "Undefined"), and its occupants found in the map's search.
        /// The first thing missing, in words for the log; null when all is there.
        /// </summary>
        public static string Registered(bool filed, string name, string typeKey, bool offMarket, string owner, int occupantsFound, int occupantsWanted)
        {
            if (!filed)
            {
                return "the special buildings' book refused it";
            }
            if (string.IsNullOrEmpty(name))
            {
                return "the game's card still has the building's own name";
            }
            if (string.IsNullOrEmpty(typeKey))
            {
                return "the card's line for what it is is missing";
            }
            if (!offMarket)
            {
                return "the building is still on the game's letting";
            }
            if (string.IsNullOrEmpty(owner))
            {
                return "BizMan's page has no owner for it";
            }
            return occupantsFound < occupantsWanted ? "its occupants are not in the map's search" : null;
        }

        // ---- listing day: the crowd at the door

        /// <summary>
        /// The key of the crowd the door should hold: 0 outside the market's hours or with no listing today, else the day times eight plus the
        /// listings of the day (at most 3, which the squares read). A new key means the squares are made again; the same key leaves them be.
        /// </summary>
        public static long CrowdKey(int day, int hour, int listingsToday)
        {
            if (listingsToday <= 0 || day < 0 || hour < ExchangeCatalogue.CrowdFrom || hour >= ExchangeCatalogue.CrowdTo)
            {
                return 0;
            }
            return (long)day * 8 + Math.Min(listingsToday, 3);
        }

        /// <summary>How many squares a key stands: two for the first listing, one more for each further, at most four; 0 for no key.</summary>
        public static int CrowdSquareCount(long key)
        {
            if (key <= 0)
            {
                return 0;
            }
            int listings = (int)(key & 7);
            return Math.Min(ExchangeCatalogue.CrowdSquaresMost, ExchangeCatalogue.CrowdSquaresBase + Math.Max(0, listings - 1));
        }

        /// <summary>The day a key is for; -1 for none.</summary>
        public static int CrowdDay(long key) => key <= 0 ? -1 : (int)(key >> 3);

        /// <summary>
        /// The middles of the squares beside the door's front, alternately either side along the wall (the first pair four metres off, the next pair a square and a half further),
        /// as points on the ground; <paramref name="alongX"/> and <paramref name="alongZ"/> are the pavement's direction (any length; a zero one gives none).
        /// Into the caller's list (cleared); nothing allocated.
        /// </summary>
        public static void CrowdSpots(float frontX, float frontZ, float alongX, float alongZ, int count, List<float> into)
        {
            into.Clear();
            float length = (float)Math.Sqrt(alongX * alongX + alongZ * alongZ);
            if (length < 0.0001f || count <= 0)
            {
                return;
            }
            alongX /= length;
            alongZ /= length;
            for (int i = 0; i < count && i < ExchangeCatalogue.CrowdSquaresMost; i++)
            {
                float step = (ExchangeCatalogue.CrowdAside + (i / 2) * (ExchangeCatalogue.CrowdWidth + 0.5f)) * (i % 2 == 0 ? 1f : -1f);
                into.Add(frontX + alongX * step);
                into.Add(frontZ + alongZ * step);
            }
        }

        /// <summary>
        /// The step that takes a square's middle off the wall: <paramref name="metres"/> at right angles to the pavement's direction (<paramref name="alongX"/>, <paramref name="alongZ"/>,
        /// any length), to the side of (-alongZ, alongX) when positive (the way the game's edge normal points: into the walking ground, away from the wall),
        /// the other when negative. Nothing for no direction.
        /// </summary>
        public static void CrowdOut(float alongX, float alongZ, float metres, out float outX, out float outZ)
        {
            float length = (float)Math.Sqrt(alongX * alongX + alongZ * alongZ);
            if (length < 0.0001f)
            {
                outX = 0f;
                outZ = 0f;
                return;
            }
            outX = -alongZ / length * metres;
            outZ = alongX / length * metres;
        }

        /// <summary>The turn, in degrees about the up axis, that lays a square's width along the pavement's direction (as Quaternion.Euler(0, yaw, 0) turns +X).</summary>
        public static float CrowdYaw(float alongX, float alongZ)
        {
            return (float)(Math.Atan2(-alongZ, alongX) * 180.0 / Math.PI);
        }

        /// <summary>Which of <paramref name="count"/> variants of a line a day and an hour choose: the same all that hour, another the next day.</summary>
        public static int Variant(int count, int day, int hour)
        {
            if (count <= 1)
            {
                return 0;
            }
            long mix = (long)day * 31 + hour * 7 + 3;
            return (int)(((mix % count) + count) % count);
        }

        // ---- the register on the desk

        /// <summary>
        /// Which of the market's news make the register: the lines the caller says are a company's coming to the market, newest first (the news is oldest
        /// first), at most <paramref name="most"/>. Into the caller's list of indices (cleared).
        /// </summary>
        public static void Register(int count, Func<int, bool> isListing, int most, List<int> into)
        {
            into.Clear();
            for (int i = count - 1; i >= 0 && into.Count < most; i--)
            {
                if (isListing(i))
                {
                    into.Add(i);
                }
            }
        }

        // ---- the number an entry of the desk carries: provider (6 bits), page (8 bits), the feature's own number (12 bits)

        public static int Id(int provider, int page, int offer)
        {
            if (provider < 0 || provider >= ExchangeCatalogue.ProvidersMost || page < 0 || page > ExchangeCatalogue.PagesMost || offer < 0 || offer > ExchangeCatalogue.OffersMost)
            {
                return -1;
            }
            return (provider << 20) | (page << 12) | offer;
        }

        public static int ProviderOf(int id) => id < 0 ? -1 : (id >> 20) & 0x3F;

        public static int PageOf(int id) => id < 0 ? -1 : (id >> 12) & 0xFF;

        public static int OfferOf(int id) => id < 0 ? -1 : id & 0xFFF;
    }
}
