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

        /// <summary>
        /// The pieces that spoil before they are used when the place uses <paramref name="useMilli"/> of a piece a day: the batches taken oldest
        /// first, the newest <paramref name="chilled"/> pieces keeping <paramref name="coldLife"/> days and the rest <paramref name="life"/> (0 for never). A piece
        /// is used in time if the pieces before it are used up by the day it expires. <paramref name="first"/> is the fewest turns to one that is not.
        /// </summary>
        public static int Doomed(List<Cohort> batches, int life, int coldLife, int chilled, int today, long useMilli, out int first)
        {
            first = -1;
            if (batches == null || batches.Count == 0 || useMilli < 0)
            {
                return 0;
            }
            int total = SpoilRules.Total(batches), warm = Math.Max(0, total - Math.Max(0, chilled)), seen = 0, doomed = 0;
            for (int i = 0; i < batches.Count; i++)
            {
                Cohort c = batches[i];
                int inWarm = Math.Max(0, Math.Min(c.Count, warm - seen));
                doomed += Part(c.Day, life, seen, seen + inWarm, today, useMilli, ref first);
                doomed += Part(c.Day, coldLife, seen + inWarm, seen + c.Count, today, useMilli, ref first);
                seen += c.Count;
            }
            return doomed;
        }

        // The pieces numbered from..to-1 (counted from the oldest held) of a batch with this life: those past what is used by the day they expire.
        private static int Part(int day, int life, int from, int to, int today, long useMilli, ref int first)
        {
            if (life <= 0 || to <= from)
            {
                return 0;
            }
            int turns = Math.Max(0, day + life - today);
            long used = useMilli * turns / 1000;
            long start = Math.Max(from, Math.Min(to, used));
            int n = (int)Math.Max(0L, to - start);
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
