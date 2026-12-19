using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A startup bought out whole by the player (the holding company's acquisitions): what a buyer pays, the growth the price is read from, the cap table that is left, and a day of a startup
    /// the player holds. Game-free. COST: loops over a cap table of a few lines, once on a purchase or a day.
    /// </summary>
    public static partial class VentureRules
    {
        /// <summary>
        /// What a buyer pays for a startup before its cash: a multiple of a year's recurring revenue, never under half its last valuation. The city's listed companies pay it at a multiple
        /// they roll; the player pays it at <see cref="HeldMultiple"/>. One function for both, so the price is the same rule on both sides.
        /// </summary>
        public static long AcquirePrice(long mrr, long post, int multiple) => Math.Max(Math.Max(0, mrr) * 12 * multiple, Math.Max(0, post) / 2);

        /// <summary>What the player pays to buy a startup out: <see cref="AcquirePrice"/> and the cash it holds (its assets), cents.</summary>
        public static long BuyPrice(Startup s, int multiple) => AcquirePrice(s.Mrr, s.Post, multiple) + Math.Max(0, s.Cash);

        /// <summary>
        /// The multiple of a year's recurring revenue the player pays, read from how fast the startup is growing, which the startups keep no history of: the stage stands for it (an early
        /// one is growing fastest), a raise under way adds one, a failed raise takes two off. Always within what the city's own buyers roll, 3 to 9.
        /// </summary>
        public static int HeldMultiple(int stage, bool raising, int failedRaises)
        {
            int m = stage <= (int)RoundStage.Seed ? 9 : stage == (int)RoundStage.SeriesA ? 8 : stage == (int)RoundStage.SeriesB ? 6 : 4;
            m += raising ? 1 : 0;
            m -= failedRaises > 0 ? 2 : 0;
            return Math.Max(VentureCatalogue.AcquireMultipleLeast, Math.Min(VentureCatalogue.AcquireMultipleMost, m));
        }

        /// <summary>
        /// The player buys a startup out whole at a price: the waterfall pays every line, the player's own lines (as an angel or from the fund) are paid back, and what is left is one line of the
        /// player's holding every share, put in for the price less what their own lines got back. The startup runs on as it was. The lines that were bought are returned with what each was paid
        /// (<see cref="Holder.Paid"/>), for the caller to pay the player's own back. Returns false and changes nothing for a startup that is not alive or a price under 1.
        /// </summary>
        public static bool TakeOver(Startup s, long price, List<Holder> bought, out long ownBack)
        {
            ownBack = 0;
            if (s == null || !s.Alive || price < 1 || s.Holders.Count == 0)
            {
                return false;
            }
            long[] pay = Waterfall(s.Holders, price);
            long shares = 0;
            for (int i = 0; i < s.Holders.Count; i++)
            {
                Holder h = s.Holders[i];
                h.Paid = pay[i];
                shares += h.Shares;
                ownBack += h.Players ? pay[i] : 0;
                bought?.Add(h);
            }
            s.Holders.Clear();
            s.Holders.Add(new Holder { Kind = (int)HolderKind.Player, Shares = Math.Max(1, shares), Invested = Math.Max(0, price - ownBack), Round = s.Stage });
            s.State = (int)StartupState.Running;
            s.Ask = null;
            return true;
        }

        /// <summary>
        /// The player buys a startup out and folds it into one of their firms: it closes as acquired, every line is paid by the waterfall (the player's own lines come back to them), and the
        /// customers of its product that come over are returned: <see cref="VentureCatalogue.BoughtKeep"/> per mille of them. Nothing is told as a city sale.
        /// </summary>
        public static long[] MergeIn(VentureFile f, Startup s, long price, long customers, out long moved)
        {
            moved = KeepCustomers(customers);
            return s != null && s.Alive ? Sell(f, s, Math.Max(1, price), NoteAcquired, null) : new long[0];
        }

        /// <summary>How many of a bought product's customers come over; the rest leave in the migration.</summary>
        public static long KeepCustomers(long customers) => Math.Max(0, customers) * VentureCatalogue.BoughtKeep / 1000;

        /// <summary>
        /// The monthly revenue a startup held outright grows to and no further, cents: the bar of the round its stage would raise next (<see cref="VentureCatalogue.RoundBar"/>, the last
        /// stage's own bar for the last). A startup in the city that reaches it raises that round and is bought or listed or fails; one held outright does none of those, so without a
        /// ceiling its revenue, and the dividend on it, would compound for ever on the price paid at the start.
        /// </summary>
        public static long HeldCeiling(int stage) => VentureCatalogue.RoundBar[Math.Max(0, Math.Min(VentureCatalogue.RoundBar.Length - 1, stage + 1))];

        /// <summary>
        /// A day of a startup the player holds outright: its revenue grows as any startup's up to <see cref="HeldCeiling"/> (one already over it stays where it is), its cash follows its
        /// revenue and burn and never falls under nothing (the founders go without pay), and it raises no round, is sold or listed by nobody and fails no more. Its state is running and no
        /// ask stands.
        /// </summary>
        public static void HeldDay(Startup s, int cycle, int hype)
        {
            if (s == null || !s.Alive)
            {
                return;
            }
            long ceiling = HeldCeiling(s.Stage);
            if (s.Mrr < ceiling)
            {
                Grow(s, Growth(s, Mood(cycle), hype));
                s.Mrr = Math.Min(s.Mrr, ceiling);
            }
            s.Cash = Math.Max(0, s.Cash + Takes(s) / 30 - s.Burn);
            s.State = (int)StartupState.Running;
            s.Ask = null;
        }

        /// <summary>True if the player holds every share of a startup in one line of their own.</summary>
        public static bool HeldWhole(Startup s) => s != null && s.Holders.Count == 1 && s.Holders[0].Kind == (int)HolderKind.Player;
    }
}
