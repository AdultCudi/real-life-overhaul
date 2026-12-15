using System;

namespace RealLifeOverhaul.Economy.Dealership
{
    /// <summary>
    /// The custom shop's work on a car a showroom buys new (docs/features/garage.md, "Work ordered with a car"): what the showroom pays for it, what the market values it at, how a buyer
    /// compares such a car with plain ones, and how the build travels in a delivery's line of the save. Game-free; the shop's own prices come in as the list price of the work, and nothing
    /// here prices a part. COST: nothing per frame; a few sums when a car is bought, worked, asked for or looked at.
    /// </summary>
    public static partial class DealerRules
    {
        /// <summary>What a showroom pays for work on a new car: the shop's list price, less the perk a respected showroom has on a new car (the wholesaler's). Never above the list price.</summary>
        public static int WorkCost(int workList, int rep)
        {
            return workList <= 0 ? 0 : Math.Min(workList, WholesalePrice(workList, rep));
        }

        /// <summary>
        /// What the market makes of the work on a car: what the shop was paid for it, as the car's own list price is, aged by the kilometres and condition the car has. So work is
        /// worth most on a new car and fades as the car is used, and never pays more than it cost.
        /// </summary>
        public static int WorkWorth(int spent, int km, int condition)
        {
            return spent <= 0 ? 0 : (int)Math.Round(spent * (double)WorthShare(km, condition) / 1000.0, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// The asking price of a car with its work taken out, in proportion: what a buyer sets beside the other dealers' plain cars. Equal to the asking price with no work, and never above it.
        /// </summary>
        public static int PlainAsking(int asking, int plainWorth, int workWorth)
        {
            if (asking <= 0 || workWorth <= 0)
            {
                return asking;
            }
            long plain = Math.Max(0, plainWorth), total = plain + workWorth;
            return total <= 0 ? asking : (int)Math.Min(asking, (long)asking * plain / total);
        }

        /// <summary>A build's line (<c>GarageBuild.Write</c>) as the dealership's line of the save keeps it: its own separator is a semicolon, which is this line's record mark.</summary>
        public static string PackBuild(string line)
        {
            return string.IsNullOrEmpty(line) ? string.Empty : line.Replace(';', ',');
        }

        /// <summary>The build's line as <see cref="PackBuild"/> kept it.</summary>
        public static string UnpackBuild(string packed)
        {
            return string.IsNullOrEmpty(packed) ? string.Empty : packed.Replace(',', ';');
        }
    }
}
