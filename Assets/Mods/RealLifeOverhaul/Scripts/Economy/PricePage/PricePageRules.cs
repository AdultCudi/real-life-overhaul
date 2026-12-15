using System;

namespace RealLifeOverhaul.Economy.PricePage
{
    /// <summary>
    /// The rules of the lowest market price kept current on the game's own pricing page: when a shown figure is out of date, how often
    /// the page is looked at, how many figures one look may count again, and the price the test tries. Game-free: checked in EconomyCheck (--price-page).
    /// COST: nothing per frame; a comparison of two numbers a row.
    /// </summary>
    public static class PricePageRules
    {
        public const float Every = 0.5f;       // real seconds between two looks at the page while it is open
        public const int MaxPerLook = 3;       // figures the game has dropped from its cache that one look counts again
        public const float Epsilon = 0.005f;   // prices have two decimals (the game rounds to 0.01): a smaller difference is no change

        /// <summary>
        /// True when the figure on the row is not the figure the game holds now. A figure of nothing (below zero, or not a number) is never
        /// put on a row: there is nothing to show.
        /// </summary>
        public static bool Differs(float shown, float now)
        {
            if (float.IsNaN(now) || float.IsInfinity(now) || now < 0f)
            {
                return false;
            }
            if (float.IsNaN(shown) || float.IsInfinity(shown))
            {
                return true;
            }
            return Math.Abs(shown - now) >= Epsilon;
        }

        /// <summary>The looks in one real second.</summary>
        public static float LooksPerSecond => 1f / Every;

        public const float TrialStep = 0.01f;     // how far under the lowest the test puts a price: one step, as the plus and minus buttons' smallest
        public const float TrialFloor = 0.02f;    // a lowest under this leaves no price under it that is above nothing: the good is not tried

        /// <summary>The price the test puts on a good: one step under its lowest, or -1 when the lowest is nothing a price can go under.</summary>
        public static float TrialPrice(float lowest)
        {
            if (float.IsNaN(lowest) || float.IsInfinity(lowest) || lowest < TrialFloor)
            {
                return -1f;
            }
            return (float)Math.Round(lowest - TrialStep, 2);
        }

        /// <summary>
        /// True when the yellow and red marks of a row priced at <paramref name="price"/> can be judged by the test: the price is under the
        /// lowest it has made itself, so the game's yellow price is the good's usual price or the price itself, and the price must not be
        /// above the usual one (then it is yellow whatever the lowest) nor, being a price, near double it (red).
        /// </summary>
        public static bool MarkCanBeJudged(float price, float usualPrice) => price > 0f && usualPrice > 0f && price <= usualPrice;
    }
}
