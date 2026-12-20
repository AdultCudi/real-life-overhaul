using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The sale of a joint firm. A firm whose cap table holds the firms a merger of boards folded into it (<see cref="CapMerge"/>) is sold with all of them, for one price, by every way a firm
    /// alone is sold. Every firm is asked before anything moves, and the first that cannot go stops the sale with nothing changed. The firm itself is handed over first; another one the game would not
    /// take after that is kept for its buyer (<see cref="SaleTermRules.Left"/>) and never given back to the player, who has had the price of it. Game-free. Asked when a sale is made and on the
    /// day a contract's firms pass, never per frame.
    /// </summary>
    public static class JointSaleRules
    {
        /// <summary>The first of a sale's firms that cannot go now: why, and at which place; null when all of them can.</summary>
        public static string Blocked(IReadOnlyList<string> places, Func<string, string> why, out string at)
        {
            for (int i = 0; i < places.Count; i++)
            {
                string no = why(places[i]);
                if (no != null)
                {
                    at = places[i];
                    return no;
                }
            }
            at = null;
            return null;
        }

        /// <summary>
        /// Hands every firm of a sale over, the first of the places first. False when that one could not go: nothing has moved and nothing is sold. Each of the others is handed over by itself, so one
        /// that fails leaves the rest alone; those are put in <paramref name="left"/>. <paramref name="give"/> says true once a place is no longer the player's and must not throw.
        /// </summary>
        public static bool HandOver(IReadOnlyList<string> places, Func<string, bool> give, List<string> left)
        {
            left.Clear();
            for (int i = 0; i < places.Count; i++)
            {
                if (give(places[i]))
                {
                    continue;
                }
                if (i == 0)
                {
                    return false;
                }
                left.Add(places[i]);
            }
            return places.Count > 0;
        }
    }
}
