using System;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A private sale of a firm in the Services app (Economy/Services/SaleRules), shared with the other holders of its cap table by the exits' own sums
    /// (<see cref="ExitRules.Settle"/>, <see cref="ExitGains.ForSale"/>): an exit counts in cents at the start's prices, that app in whole dollars of today, and this is the step between
    /// them. A firm nobody but the player has shares in is not shared, and its sale is that app's alone; but a joint firm is always settled here, since the cap table that holds its firms together
    /// ends with the sale. Game-free.
    /// </summary>
    public static class PrivateSaleRules
    {
        private const long Enough = long.MaxValue / 4;   // the wallet the parts are worked out with: whether the player can pay them is the Services app's to say

        /// <summary>Whether a private sale of a firm is settled over its cap table: somebody else has a part of it, or the table holds other firms with it. A business that is no tech firm has no
        /// cap table.</summary>
        public static bool Settled(Cap c) => ExitRules.Shared(c) || (c != null && c.Sites.Count > 0);

        /// <summary>What an exit at that price comes to, with everybody paid whole. <paramref name="price"/> in today's dollars, <paramref name="level"/> the prices' level,
        /// <paramref name="held"/> the staff options somebody holds.</summary>
        public static SaleResult Result(Cap c, int price, int day, int level, long held)
        {
            return ExitRules.Settle(c, ExitGains.Unlevel(Math.Max(0, price) * 100L, level), Enough, day, held);
        }

        /// <summary>
        /// What a sale at a price pays the other holders, in today's whole dollars, and the player's own gain for the return; nothing for a firm alone that is the player's whole.
        /// <paramref name="fixtures"/> is the business's stock and furniture at the game's resale price. Nothing is changed.
        /// </summary>
        public static SaleShares Of(GainFile gains, Cap c, string place, int price, int fixtures, int day, int level, long held, bool listed)
        {
            if (!Settled(c))
            {
                return default(SaleShares);
            }
            SaleResult r = Result(c, price, day, level, held);
            return new SaleShares
            {
                Shared = true, Listed = listed, Held = held, Investors = Dollars(ExitGains.Level(r.Paid, level)), Partners = Dollars(ExitGains.Level(r.OthersPaid, level)),
                Gain = (int)Math.Min(int.MaxValue / 8, ExitGains.SaleGain(gains, c, place, r.Player, Math.Max(0, fixtures) * 100L, level) / 100)
            };
        }

        private static int Dollars(long cents) => (int)Math.Min(int.MaxValue / 8, (Math.Max(0L, cents) + 50) / 100);
    }
}
