using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One building the game lets for rent, as the Property app's to let table shows it. Plain data: the game is read once, by EstateGame.ToLet.</summary>
    public sealed class ToLetListing
    {
        public string Place;       // the estate's address key (EstateGame.Place), what the map and the game's own building panel are reached by
        public string District;    // the game's neighbourhood id
        public int Use;            // an EstateUse: homes, shops, offices or storage
        public int Sqm;            // m2 the game lets (BuildingSizeData.squareMeters): what its rent is for
        public int RentDay;        // what the game asks a day (Building.GetBuildingDailyMarketRent)
        public int Traffic;        // the game's traffic index, 0 to 100
    }

    /// <summary>
    /// The rules of the to let table, free of the game so the checks can run them: the size bands, the rent a square metre and the one fixed order the list is written in,
    /// so the same city gives the same rows on every machine. The table's own sort and filters (TableRules) run over what these write.
    /// COST: arithmetic on a number or two a row, once when the list is built.
    /// </summary>
    public static class ToLetRules
    {
        public const int Small = 0, Medium = 1, Large = 2, Bands = 3;
        public const int SmallBelow = 100;     // m2: under it a unit is small (a studio, a kiosk, a small office)
        public const int LargeFrom = 400;      // m2: from it a unit is large (a tower floor, a hall, a warehouse); between the two it is medium

        /// <summary>The band of a floor area: small, medium or large.</summary>
        public static int Band(int sqm) => sqm < SmallBelow ? Small : sqm < LargeFrom ? Medium : Large;

        /// <summary>The rent for a square metre a day, in thousandths of a currency unit; 0 for an area of nothing.</summary>
        public static int PerSqmMilli(int rentDay, int sqm)
        {
            return sqm <= 0 || rentDay <= 0 ? 0 : (int)Math.Min(int.MaxValue, (long)rentDay * 1000 / sqm);
        }

        /// <summary>
        /// The listing's own order, when no column is chosen: the dearest rent a square metre last, so the cheapest ground comes first, then by address.
        /// Total and stable, so two machines never disagree.
        /// </summary>
        public static int Order(ToLetListing a, ToLetListing b)
        {
            int c = PerSqmMilli(a.RentDay, a.Sqm).CompareTo(PerSqmMilli(b.RentDay, b.Sqm));
            return c != 0 ? c : string.CompareOrdinal(a.Place, b.Place);
        }
    }
}
