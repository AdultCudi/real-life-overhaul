using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One product's plan at one place: what it holds, what is used a day, what will spoil before it is used at the present rate, and what would use it up in time.</summary>
    public sealed class PlanLine
    {
        public string Item;
        public int Held;        // pieces held
        public int UseMilli;    // thousandths of a piece used a day, over the days looked at; -1 when too few days are known
        public int Doomed;      // pieces that will spoil before they are used at that rate
        public int FirstDays;   // turns of the day until the first of them spoils; -1 when none will
        public int Safe;        // the most worth holding: what is used in the days the goods keep
        public int Life;        // days the goods keep here (the cold life for what is kept cold)
    }

    /// <summary>
    /// The stock page's planner: for each product of a place that spoils, walking its batches oldest first against the rate it is used at, how many
    /// pieces would outlive their life. Game-free; checked offline (EconomyCheck, LogisticsChecks.Cold.cs).
    /// </summary>
    public static class SpoilPlanRules
    {
        public const int RateDaysLeast = 2;   // days of use a rate is worked out from, at the least

        /// <summary>The pieces used a day in thousandths, over the completed days of the week to <paramref name="today"/>; -1 when fewer than <see cref="RateDaysLeast"/> days are known.</summary>
        public static int RateMilli(WeekRing ring, int today, out int days)
        {
            days = 0;
            long sum = 0;
            for (int i = 0; ring != null && i < WeekRing.Days; i++)
            {
                if (ring.Stamp[i] >= 0 && ring.Stamp[i] < today && ring.Stamp[i] >= today - WeekRing.Days)
                {
                    sum += Math.Max(0, ring.Count[i]);
                    days++;
                }
            }
            return days >= RateDaysLeast ? (int)Math.Min(int.MaxValue / 2, sum * 1000 / days) : -1;
        }

        /// <summary>Whether a week of use holds a day of the last seven, today included: a product not looked at for a week has no rate left.</summary>
        public static bool Known(WeekRing ring, int today)
        {
            for (int i = 0; ring != null && i < WeekRing.Days; i++)
            {
                if (ring.Stamp[i] >= 0 && ring.Stamp[i] <= today && ring.Stamp[i] > today - WeekRing.Days)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Drops a place's weeks of use that hold no day of the last seven, so a product long gone from a place leaves nothing in memory or in the save.
        /// <paramref name="scratch"/> is the caller's list, cleared here. Returns the weeks dropped. Once a day for a place.
        /// </summary>
        public static int Forget(Dictionary<string, WeekRing> used, int today, List<string> scratch)
        {
            scratch.Clear();
            foreach (KeyValuePair<string, WeekRing> kv in used)
            {
                if (!Known(kv.Value, today))
                {
                    scratch.Add(kv.Key);
                }
            }
            for (int i = 0; i < scratch.Count; i++)
            {
                used.Remove(scratch[i]);
            }
            int n = scratch.Count;
            scratch.Clear();
            return n;
        }

        /// <summary>
        /// The pieces that spoil before they are used when the place uses <paramref name="useMilli"/> of a piece a day: the batches taken oldest
        /// first, the newest <paramref name="chilled"/> pieces keeping <paramref name="coldLife"/> days and the rest <paramref name="life"/> (0 for never). A piece
        /// is used in time if the place comes to it by the day it expires: it uses the pieces before it first, and those thrown out before are not in its way.
        /// <paramref name="first"/> is the fewest turns to one that is not.
        /// </summary>
        public static int Doomed(List<Cohort> batches, int life, int coldLife, int chilled, int today, long useMilli, out int first)
        {
            first = -1;
            if (batches == null || batches.Count == 0 || useMilli < 0)
            {
                return 0;
            }
            int total = SpoilRules.Total(batches), warm = Math.Max(0, total - Math.Max(0, chilled)), seen = 0, doomed = 0;
            long spent = 0;   // the pieces before the part in hand that the place uses (those thrown out are not counted)
            for (int i = 0; i < batches.Count; i++)
            {
                Cohort c = batches[i];
                int inWarm = Math.Max(0, Math.Min(c.Count, warm - seen));
                doomed += Part(c.Day, life, inWarm, today, useMilli, ref spent, ref first);
                doomed += Part(c.Day, coldLife, c.Count - inWarm, today, useMilli, ref spent, ref first);
                seen += c.Count;
            }
            return doomed;
        }

        // So many pieces of a batch with one life, next in the place's order of use: those it has not come to by the day they expire.
        private static int Part(int day, int life, int count, int today, long useMilli, ref long spent, ref int first)
        {
            if (count <= 0)
            {
                return 0;
            }
            if (life <= 0)
            {
                spent += count;   // they never spoil, and are used before anything newer
                return 0;
            }
            int turns = Math.Max(0, day + life - today);
            long used = Math.Min(count, Math.Max(0L, useMilli * turns / 1000 - spent));
            spent += used;
            int n = (int)(count - used);
            if (n > 0 && (first < 0 || turns < first))
            {
                first = turns;
            }
            return n;
        }

        /// <summary>The most worth holding of a product: what the place uses in the days it keeps, at least one piece while any is used.</summary>
        public static int Safe(long useMilli, int life)
        {
            if (useMilli <= 0 || life <= 0)
            {
                return 0;
            }
            return (int)Math.Min(int.MaxValue / 2, Math.Max(1L, (useMilli * life + 999) / 1000));
        }

        /// <summary>
        /// The pieces of a product a delivery may bring so that the place uses them before they expire, given the days till the next delivery and the days the goods keep:
        /// what is used in the shorter of the two, never under one while any is used.
        /// </summary>
        public static int PerDelivery(long useMilli, int life, int gapDays)
        {
            int days = life > 0 ? Math.Min(life, Math.Max(1, gapDays)) : Math.Max(1, gapDays);
            return useMilli <= 0 ? 0 : (int)Math.Min(int.MaxValue / 2, Math.Max(1L, (useMilli * days + 999) / 1000));
        }

        /// <summary>
        /// The most worth ordering of a product a week when its deliveries come on the days of a mask (an order's amount is the week's, in equal parts on those days):
        /// what the place uses in a week, and never more a delivery than it uses before the goods expire or the next delivery comes.
        /// </summary>
        public static int PerWeek(long useMilli, int life, int mask)
        {
            if (useMilli <= 0)
            {
                return 0;
            }
            int deliveries = Math.Max(1, DeliveryDayRules.Count(DeliveryDayRules.MaskFor(mask)));
            long week = (useMilli * 7 + 999) / 1000, byLife = (long)PerDelivery(useMilli, life, DeliveryDayRules.Longest(DeliveryDayRules.MaskFor(mask))) * deliveries;
            return (int)Math.Min(int.MaxValue / 2, Math.Max(1L, Math.Min(week, byLife)));
        }
    }
}
