using System;

namespace RealLifeOverhaul.Economy.PricePage
{
    /// <summary>
    /// The rules of the lowest market price kept current on the game's own pricing page: when a shown figure is out of date, how often
    /// the page is looked at, and how many figures one look may count again. Game-free: checked in EconomyCheck (--price-page).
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
    }
}
