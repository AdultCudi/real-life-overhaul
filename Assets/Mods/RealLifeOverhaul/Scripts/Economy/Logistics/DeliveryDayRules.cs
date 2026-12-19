using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The days of the week a delivery comes, as a mask of seven bits (Monday the lowest). The game delivers the importers' and the wholesalers'
    /// orders on a Monday at 08:00 and gives the next delivery day as the next Monday after each; a mask other than Monday alone moves that day to the
    /// next chosen one. The amount set on an order stays the week's: it comes in equal parts on the chosen days (<see cref="Part"/>), so more days bring
    /// fresher goods and not more of them, and the game's weekly buying limits hold as before. A route's departures use the same masks. Game-free;
    /// checked offline (EconomyCheck, LogisticsChecks.Cold.cs).
    /// </summary>
    public static class DeliveryDayRules
    {
        public const int Every = 127;       // every day of the week
        public const int Weekly = 1;        // Monday alone: the game's own weekly delivery
        public const int DeliveryHour = 8;  // the game delivers at 08:00 (DeliveryHelper.IsRegularDeliveryHour)

        /// <summary>The choices offered: Monday alone (the game's own), Monday and Thursday, Monday, Wednesday and Friday, Monday to Friday, every day.</summary>
        public static readonly int[] Presets = { 1, 9, 21, 31, 127 };

        /// <summary>The day of the week, 0 for Monday to 6 for Sunday, as the game's TimeHelper.GetDayOfWeek (day 1 is a Monday).</summary>
        public static int Weekday(int day)
        {
            int i = (day - 1) % 7;
            return i < 0 ? i + 7 : i;
        }

        public static int Clean(int mask) => mask & Every;

        public static bool On(int mask, int day) => (Clean(mask) & (1 << Weekday(day))) != 0;

        /// <summary>Days of the week set.</summary>
        public static int Count(int mask)
        {
            int n = 0;
            for (int m = Clean(mask); m != 0; m &= m - 1)
            {
                n++;
            }
            return n;
        }

        /// <summary>
        /// The first delivery day from a time on: today while it is before the delivery hour and today is chosen, else the next chosen day. -1 for a mask with
        /// no day. At most a week on.
        /// </summary>
        public static int Next(int mask, int day, int hour)
        {
            if (Clean(mask) == 0)
            {
                return -1;
            }
            for (int d = hour < DeliveryHour ? day : day + 1; d <= day + 8; d++)
            {
                if (On(mask, d))
                {
                    return d;
                }
            }
            return -1;
        }

        /// <summary>Days between the delivery on a day and the next after it, 7 for a single day a week; the most a delivery's goods must last.</summary>
        public static int Gap(int mask, int day)
        {
            int next = Next(mask, day, DeliveryHour);
            return next < 0 ? 7 : next - day;
        }

        /// <summary>The longest run of days between two deliveries over the week.</summary>
        public static int Longest(int mask)
        {
            if (Clean(mask) == 0)
            {
                return 7;
            }
            int most = 1;
            for (int d = 1; d <= 7; d++)
            {
                if (On(mask, d))
                {
                    most = Math.Max(most, Gap(mask, d));
                }
            }
            return most;
        }

        /// <summary>The place of a mask among the presets; -1 for one that is not.</summary>
        public static int PresetOf(int mask) => Array.IndexOf(Presets, Clean(mask));

        /// <summary>The next preset after a mask's (the first one after one that is not a preset), going round.</summary>
        public static int NextPreset(int mask)
        {
            int at = PresetOf(mask);
            return Presets[(at + 1 + Presets.Length) % Presets.Length];
        }

        /// <summary>The preset with one more delivery a week than the mask's, or the mask itself at every day.</summary>
        public static int MorePreset(int mask)
        {
            for (int i = 0; i < Presets.Length; i++)
            {
                if (Count(Presets[i]) > Count(mask))
                {
                    return Presets[i];
                }
            }
            return Clean(mask);
        }

        /// <summary>
        /// The delivery day to write on an order the game has just delivered or that waits: the next chosen day from this time on, the game's own next Monday
        /// kept for Monday alone. <paramref name="current"/> is the day the game has written.
        /// </summary>
        public static int Written(int mask, int current, int day, int hour)
        {
            if (Clean(mask) == Weekly)
            {
                return current;
            }
            int next = Next(mask, day, hour);
            return next < 0 ? current : next;
        }

        /// <summary>The days a place's orders come on: the player's choice, Monday alone where none was made (0).</summary>
        public static int MaskFor(int chosen) => Clean(chosen) == 0 ? Weekly : Clean(chosen);

        /// <summary>
        /// The part of a week's amount that comes on a day: the amount in equal parts over the chosen days of a week, Monday first, the odd pieces spread
        /// so that a week's parts add up to the amount exactly. Nothing on a day that is not chosen, and the whole amount for a single day a week.
        /// </summary>
        public static int Part(int amount, int mask, int day)
        {
            mask = Clean(mask);
            if (amount <= 0 || !On(mask, day))
            {
                return 0;
            }
            int n = Count(mask), before = Count(mask & ((1 << Weekday(day)) - 1));   // the chosen days of the week before this one
            return (int)((long)amount * (before + 1) / n - (long)amount * before / n);
        }
    }
}
