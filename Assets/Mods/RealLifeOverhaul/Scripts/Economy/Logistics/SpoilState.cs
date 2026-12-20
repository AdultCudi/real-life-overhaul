using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One place's spoilage: the batches of each product that spoils, and the last seven days' pieces in and spoiled.</summary>
    public sealed class SpoilPlace
    {
        public const int Days = 7;

        public readonly Dictionary<string, List<Cohort>> Batches = new Dictionary<string, List<Cohort>>(StringComparer.Ordinal);
        public readonly int[] Stamp = new int[Days];      // the day each slot of the two rings below holds
        public readonly int[] Spoiled = new int[Days];    // pieces spoiled that day
        public readonly int[] Came = new int[Days];       // pieces come in that day
        public readonly int[] Cents = new int[Days];      // what the spoiled pieces had cost
        public int Pace = SpoilRules.PaceUsual;           // the pace the batches' days were last read at (a change of the option makes the place's batches read again)
        public int Turned = -1;                           // the last day whose turn was looked at (its goods past their life taken out)
        public readonly Dictionary<string, int> Lives = new Dictionary<string, int>(StringComparer.Ordinal);   // days each product keeps here, as last looked at (not saved)
        public readonly Dictionary<string, int> Chilled = new Dictionary<string, int>(StringComparer.Ordinal);   // pieces of each product the place's fridges keep cold, as last looked at (not saved)
        public readonly Dictionary<string, int> ColdLives = new Dictionary<string, int>(StringComparer.Ordinal);   // days those pieces keep, as last looked at (not saved)

        // Giving food away (FoodGiftRules): what the place sold of each product (pieces that left it and were not thrown out, given or carried off by a trip), and the
        // days its standing and its staff's lift were earned in. Kept only while the option is on, so a place that never gave writes nothing.
        public readonly Dictionary<string, WeekRing> Sold = new Dictionary<string, WeekRing>(StringComparer.Ordinal);
        public readonly WeekRing GaveStanding = new WeekRing();
        public readonly WeekRing GaveStaff = new WeekRing();

        // The planner's use rate: what left the place of each product that spoils in the last seven days, sold, used or sent on, never thrown out (stamped each day it was
        // looked at, so a day of no use counts).
        public readonly Dictionary<string, WeekRing> Used = new Dictionary<string, WeekRing>(StringComparer.Ordinal);
        public int GaveDay = -1;   // the day the place last looked at what the evening would give (not saved: what was given is already gone from the stock)

        public SpoilPlace()
        {
            for (int i = 0; i < Days; i++)
            {
                Stamp[i] = -1;
            }
        }

        /// <summary>A product's week of sales, made when asked to.</summary>
        public WeekRing SoldRing(string item)
        {
            if (!Sold.TryGetValue(item, out WeekRing r))
            {
                r = new WeekRing();
                Sold[item] = r;
            }
            return r;
        }

        /// <summary>A product's week of use, made when asked to.</summary>
        public WeekRing UsedRing(string item)
        {
            if (!Used.TryGetValue(item, out WeekRing r))
            {
                r = new WeekRing();
                Used[item] = r;
            }
            return r;
        }

        public List<Cohort> Of(string item)
        {
            if (!Batches.TryGetValue(item, out List<Cohort> b))
            {
                b = new List<Cohort>(SpoilRules.CohortsMost + 1);
                Batches[item] = b;
            }
            return b;
        }

        /// <summary>Counts pieces into a day of the rings, the slot cleared first when it held an older day.</summary>
        public void Note(int day, int spoiled, int came, int cents)
        {
            int i = ((day % Days) + Days) % Days;
            if (Stamp[i] != day)
            {
                Stamp[i] = day;
                Spoiled[i] = Came[i] = Cents[i] = 0;
            }
            Spoiled[i] += Math.Max(0, spoiled);
            Came[i] += Math.Max(0, came);
            Cents[i] += Math.Max(0, cents);
        }

        /// <summary>Pieces spoiled, come in and the spoiled cost over the seven days to <paramref name="today"/>, or on that day alone.</summary>
        public void Sum(int today, bool dayOnly, out int spoiled, out int came, out int cents)
        {
            spoiled = came = cents = 0;
            for (int i = 0; i < Days; i++)
            {
                if (Stamp[i] >= 0 && Stamp[i] <= today && (dayOnly ? Stamp[i] == today : Stamp[i] > today - Days))
                {
                    spoiled += Spoiled[i];
                    came += Came[i];
                    cents += Cents[i];
                }
            }
        }
    }

    /// <summary>
    /// Food spoilage's state in a save: each of the player's places that holds goods that spoil, by its address key, and the
    /// last day a notice was given. Game-free; written by <see cref="SpoilStore"/>.
    /// </summary>
    public sealed class SpoilState
    {
        public readonly WeekRing GaveStanding = new WeekRing();   // the player's own week of neighbourhood standing from giving, over all places
        public readonly WeekRing GaveMood = new WeekRing();       // and of the days the good mood came
        public readonly Dictionary<string, SpoilPlace> Places = new Dictionary<string, SpoilPlace>(StringComparer.Ordinal);
        public int Told = -1;
        public bool Mended;   // the batches' ages were read afresh once (a save from before the stock's ages were kept at every arrival): saved, so it is done once

        public SpoilPlace Place(string key)
        {
            if (!Places.TryGetValue(key, out SpoilPlace p))
            {
                p = new SpoilPlace();
                Places[key] = p;
            }
            return p;
        }
    }
}
