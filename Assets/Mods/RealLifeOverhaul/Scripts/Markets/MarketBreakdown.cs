using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Markets
{
    /// <summary>The kinds of cost the game's own statements keep apart. Not saved; the order is the page's.</summary>
    public enum BookKind
    {
        Stock = 0,       // the goods and ingredients bought (TotalResources)
        Wages = 1,       // SalaryExpenses
        Rent = 2,        // RentExpenses
        Marketing = 3,   // MarketingExpenses
        Licences = 4,    // LicensingFees
        Losses = 5,      // Theft
        Works = 6,       // what a construction company spent on its building works
        Other = 7,       // what the statement's total holds beyond those: the rest, never read from the game
        Count
    }

    /// <summary>
    /// The player's own businesses' statements over a stretch of days, in whole money: what each business took, what the building works took, what each kind of cost came to,
    /// and the takings and costs as a whole. <see cref="Known"/> is false where nothing was read (no bridge, no business, a fault, a company the books are not the player's).
    /// </summary>
    public struct OwnMix
    {
        public bool Known;
        public string[] Keys;     // the businesses, as the statements know them, in the order the player's businesses are listed in
        public string[] Names;    // what the player calls them, the same order
        public long[] Takings;    // each business's takings, the same order
        public long[] Kinds;      // by BookKind; Other is left at nothing (the rules fill it)
        public long Works;        // what the building works took in
        public long Sales;        // all the takings: the businesses' and the works'
        public long Costs;        // takings less profit: what the kinds and the rest of the statement come to
    }

    /// <summary>One row of "Takings by source": a business by name, the businesses that did not make the shortlist together, or the building works. Money.</summary>
    public struct SourceRow
    {
        public string Name;
        public bool IsOther, IsWorks;
        public long Now, Next;
    }

    /// <summary>One row of "Costs by kind". Money.</summary>
    public struct CostRow
    {
        public BookKind Kind;
        public long Now, Next;
    }

    /// <summary>
    /// The player's company's takings by source and its costs by kind, for the quarter so far and the next quarter projected, from the game's real statements. The statement lines
    /// the page already shows (<see cref="MarketStatement"/>) are the totals; the statements decide only how each total is shared out, by the shares of the quarter so far and, for
    /// the next quarter, of the last quarter's worth of days. Every list of rows adds up to its total to the unit (largest remainder). Game-free: nothing here is drawn, saved or
    /// sent. Cost: a page build, a few dozen sums, nothing per frame.
    /// </summary>
    public static class MarketBreakdown
    {
        public const int BusinessesShown = 4;   // the businesses named; the rest are one row

        /// <summary>
        /// <paramref name="total"/> shared out by <paramref name="parts"/> (negative parts count as nothing) so that the shares add up to the total exactly: each its floor, the rest to
        /// the largest remainders, the earlier part first on a tie. A total of nothing or under, or no part above nothing, gives nothing in every share.
        /// </summary>
        public static long[] Apportion(long total, long[] parts)
        {
            int n = parts == null ? 0 : parts.Length;
            var share = new long[n];
            decimal sum = 0m;
            for (int i = 0; i < n; i++)
            {
                sum += Math.Max(0L, parts[i]);
            }
            if (total <= 0L || sum <= 0m)
            {
                return share;
            }
            var rest = new decimal[n];
            long given = 0L;
            for (int i = 0; i < n; i++)
            {
                decimal exact = (decimal)total * (Math.Max(0L, parts[i]) / sum);   // the ratio first: a product of two huge longs would overflow
                share[i] = (long)decimal.Floor(exact);
                rest[i] = exact - share[i];
                given += share[i];
            }
            for (; given > total; given--)   // the ratio is exact to 28 digits: only an enormous total can round a share up past its floor
            {
                int most = 0;
                for (int i = 1; i < n; i++)
                {
                    if (share[i] > share[most])
                    {
                        most = i;
                    }
                }
                share[most]--;
            }
            for (long left = total - given; left > 0L; left--)
            {
                int best = -1;
                for (int i = 0; i < n; i++)
                {
                    if (parts[i] > 0L && (best < 0 || rest[i] > rest[best]))
                    {
                        best = i;
                    }
                }
                share[best]++;
                rest[best] = -1m;   // a part is given one more only once a round
            }
            return share;
        }

        /// <summary>The takings by source: each business of either window, the most first, the ones past <paramref name="most"/> together, the building works apart.</summary>
        public static void Sources(in OwnMix trailing, in OwnMix now, long revenueNow, long revenueNext, int most, List<SourceRow> into)
        {
            var keys = new List<string>(12);
            var names = new List<string>(12);
            Add(now, keys, names);
            Add(trailing, keys, names);
            int n = keys.Count;
            var inNow = new long[n + 1];
            var inLast = new long[n + 1];
            for (int i = 0; i < n; i++)
            {
                inNow[i] = TakingOf(now, keys[i]);
                inLast[i] = TakingOf(trailing, keys[i]);
            }
            inNow[n] = now.Known ? Math.Max(0L, now.Works) : 0L;
            inLast[n] = trailing.Known ? Math.Max(0L, trailing.Works) : 0L;
            long[] sharesNow = Sum(inNow) > 0L ? inNow : inLast;     // a quarter's first day has nothing yet: the last quarter's shares stand in
            long[] sharesNext = Sum(inLast) > 0L ? inLast : inNow;
            long[] soFar = Apportion(Math.Max(0L, revenueNow), sharesNow);
            long[] next = Apportion(Math.Max(0L, revenueNext), sharesNext);
            var order = new int[n];
            for (int i = 0; i < n; i++)
            {
                order[i] = i;
            }
            // the most first by what they took over the two windows; the earlier on a tie, so the order is the same every time
            for (int i = 1; i < n; i++)
            {
                int at = order[i];
                long weight = inNow[at] + inLast[at];
                int k = i - 1;
                while (k >= 0 && inNow[order[k]] + inLast[order[k]] < weight)
                {
                    order[k + 1] = order[k];
                    k--;
                }
                order[k + 1] = at;
            }
            long otherNow = 0L, otherNext = 0L;
            bool others = false;
            int shown = 0;
            for (int r = 0; r < n; r++)
            {
                int i = order[r];
                if (soFar[i] == 0L && next[i] == 0L)
                {
                    continue;
                }
                if (shown < Math.Max(1, most))
                {
                    into.Add(new SourceRow { Name = names[i], Now = soFar[i], Next = next[i] });
                    shown++;
                }
                else
                {
                    otherNow += soFar[i];
                    otherNext += next[i];
                    others = true;
                }
            }
            if (others)
            {
                into.Add(new SourceRow { IsOther = true, Now = otherNow, Next = otherNext });
            }
            if (soFar[n] != 0L || next[n] != 0L)
            {
                into.Add(new SourceRow { IsWorks = true, Now = soFar[n], Next = next[n] });
            }
        }

        /// <summary>
        /// The costs by kind. The kinds of a window are what the statements show; what the window's costs come to beyond them is "other". The costs so far are shared by the quarter so
        /// far, the next quarter's by the last quarter's worth of days; a kind that comes to nothing in both has no row.
        /// </summary>
        public static void Costs(in OwnMix trailing, in OwnMix now, long costsNow, long costsNext, List<CostRow> into)
        {
            long[] sharesNow = Kinds(now, costsNow);
            long[] sharesLast = Kinds(trailing, trailing.Costs);
            if (Sum(sharesNow) <= 0L)
            {
                sharesNow = sharesLast;
            }
            if (Sum(sharesLast) <= 0L)
            {
                sharesLast = sharesNow;
            }
            long[] soFar = Apportion(Math.Max(0L, costsNow), sharesNow);
            long[] next = Apportion(Math.Max(0L, costsNext), sharesLast);
            for (int i = 0; i < (int)BookKind.Count; i++)
            {
                if (soFar[i] != 0L || next[i] != 0L)
                {
                    into.Add(new CostRow { Kind = (BookKind)i, Now = soFar[i], Next = next[i] });
                }
            }
        }

        // A window's kinds with "other": what its costs come to beyond the kinds, never under nothing.
        private static long[] Kinds(in OwnMix mix, long costs)
        {
            var kinds = new long[(int)BookKind.Count];
            if (!mix.Known || mix.Kinds == null)
            {
                return kinds;
            }
            long read = 0L;
            for (int i = 0; i < (int)BookKind.Count - 1 && i < mix.Kinds.Length; i++)
            {
                kinds[i] = Math.Max(0L, mix.Kinds[i]);
                read += kinds[i];
            }
            kinds[(int)BookKind.Other] = Math.Max(0L, costs - read);
            return kinds;
        }

        private static long Sum(long[] values)
        {
            long sum = 0L;
            for (int i = 0; i < values.Length; i++)
            {
                sum += Math.Max(0L, values[i]);
            }
            return sum;
        }

        private static void Add(in OwnMix mix, List<string> keys, List<string> names)
        {
            for (int i = 0; mix.Known && mix.Keys != null && i < mix.Keys.Length; i++)
            {
                if (!keys.Contains(mix.Keys[i]))
                {
                    keys.Add(mix.Keys[i]);
                    names.Add(mix.Names != null && i < mix.Names.Length && !string.IsNullOrEmpty(mix.Names[i]) ? mix.Names[i] : "?");
                }
            }
        }

        private static long TakingOf(in OwnMix mix, string key)
        {
            for (int i = 0; mix.Known && mix.Keys != null && mix.Takings != null && i < mix.Keys.Length && i < mix.Takings.Length; i++)
            {
                if (string.Equals(mix.Keys[i], key, StringComparison.Ordinal))
                {
                    return Math.Max(0L, mix.Takings[i]);
                }
            }
            return 0L;
        }
    }
}
