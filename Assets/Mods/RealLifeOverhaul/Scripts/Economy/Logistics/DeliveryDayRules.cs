using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A place's choice of delivery days: the days chosen, the days in force before them, and the Monday the chosen ones count from. The days in force before
    /// those are kept as well: a delivery put off across a Monday is owed the parts of both sides of it, though other days be chosen before it has come.
    /// </summary>
    public sealed class DayPlan
    {
        public int Mask = DeliveryDayRules.Weekly;   // the days chosen
        public int Old = DeliveryDayRules.Weekly;    // the days in force until From
        public int From;                             // the first day the chosen days are in force, a Monday; 0 when nothing waits
        public int Past = DeliveryDayRules.Weekly;   // the days in force before Since
        public int Since;                            // the Monday the days before the last choice counted from; 0 when none is kept
        public int Came;                             // the day it came to its place with a business that moved there; 0 for none (not saved)
    }

    /// <summary>
    /// A wholesaler's delivery to a place put off (the Business feature's late supplier): the first day it was due and the day it comes now. The game has one
    /// contract between a wholesaler and a place, so the two keys name the order.
    /// </summary>
    public sealed class LateOrder
    {
        public string Place, Seller;
        public int Due;   // the first day whose delivery was put off
        public int Day;   // the day the order comes now; 0 once the note is of no delivery
    }

    /// <summary>
    /// The days of the week a delivery comes, as a mask of seven bits (Monday the lowest). The game delivers the importers' and the wholesalers'
    /// orders on a Monday at 08:00 and gives the next delivery day as the next Monday after each; a mask other than Monday alone moves that day to the
    /// next chosen one. The amount set on an order stays the week's: it comes in equal parts on the chosen days (<see cref="Part"/>), so more days bring
    /// fresher goods and not more of them. A new choice of days counts from the next Monday (<see cref="Choose"/>), so no week's amount comes twice or is
    /// cut short, and a day is never written sooner than tomorrow (<see cref="Written"/>), as the game's own urgent order comes. A delivery another feature
    /// puts off by a day is noted and left on its late day, and brings then every part it was due (<see cref="PutOff"/>, <see cref="Stands"/>,
    /// <see cref="Parts"/>). While the days stand off the orders (the option off) the game's Monday brings a week whole, and the days count again from the Monday
    /// after it (<see cref="Resume"/>). A route's departures use the same masks. Game-free; checked offline (EconomyCheck, LogisticsChecks.Cold.cs).
    /// </summary>
    public static class DeliveryDayRules
    {
        public const int Every = 127;       // every day of the week
        public const int Weekly = 1;        // Monday alone: the game's own weekly delivery
        public const int DeliveryHour = 8;  // the game delivers at 08:00 (BusinessHelper.HandleWholesaleDeliveries, ImportPartnership.DoAllDeliveries)
        public const int LockHour = 20;     // on a Sunday from 20:00 the game takes nothing more for the Monday (DeliveryHelper.IsLockPeriod)
        public const int Ahead = 9;         // days a next delivery is looked for: today and eight on, so a week on is always inside
        public const int LateMost = 7;      // days of parts a late order brings at the most: put off for longer, it brings its last week's

        /// <summary>
        /// The choices offered: Monday alone (the game's own), Monday and Thursday, Monday, Wednesday and Friday, Monday to Friday, every day. Each has the
        /// Monday, so the first delivery of a week is the same day in all of them.
        /// </summary>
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

        /// <summary>The days a place's orders come on: the player's choice, Monday alone where none was made (0).</summary>
        public static int MaskFor(int chosen) => Clean(chosen) == 0 ? Weekly : Clean(chosen);

        /// <summary>The first Monday after a day.</summary>
        public static int NextMonday(int day) => day + 7 - Weekday(day);

        /// <summary>
        /// The days in force at a place on a day: the chosen ones from their Monday on, the ones before until then, and the ones before those on the days before
        /// the Monday they ended on; Monday alone where no choice was made.
        /// </summary>
        public static int InForce(DayPlan plan, int day) => plan == null ? Weekly : MaskFor(day < plan.Since ? plan.Past : day >= plan.From ? plan.Mask : plan.Old);

        /// <summary>Whether a choice still waits for its Monday.</summary>
        public static bool Waits(DayPlan plan, int day) => plan != null && day < plan.From;

        /// <summary>Whether a place's choice is no more than the game's own again: Monday alone in force and nothing waiting, so its record can go.</summary>
        public static bool Settled(DayPlan plan, int day) => plan == null || (day >= plan.From && MaskFor(plan.Mask) == Weekly);

        /// <summary>
        /// A choice of days made at a place on a day. It counts from the next Monday: the week it is made in ends on the days it began with, so the week's
        /// amount never comes twice (a week's whole delivery of a Monday, then parts as well) and is never cut short. A choice made again before its Monday
        /// replaces the one waiting, and the days in force chosen again leave nothing waiting. The days that ended on the last Monday a choice counted from stay
        /// known (<see cref="DayPlan.Past"/>): a week of days back holds one Monday, so no more are ever asked for. False when it is the choice already made.
        /// </summary>
        public static bool Choose(DayPlan plan, int mask, int day)
        {
            mask = MaskFor(mask);
            if (mask == MaskFor(plan.Mask))
            {
                return false;
            }
            if (day >= plan.From)   // nothing waits: the days chosen before are the ones in force
            {
                if (plan.From > 0)
                {
                    plan.Past = MaskFor(plan.Old);
                    plan.Since = plan.From;
                }
                plan.Old = MaskFor(plan.Mask);
                plan.From = NextMonday(day);
            }
            plan.Mask = mask;
            if (plan.Mask == MaskFor(plan.Old))
            {
                plan.From = 0;
            }
            return true;
        }

        /// <summary>
        /// A choice of days taken up again after the days stood off the orders, with the game's own Monday deliveries whole again from the Monday
        /// <paramref name="rests"/> on (<see cref="ColdState.Rest"/>). Before that Monday's delivery the game has brought nothing of its own, and the choice goes on
        /// as it stood. After it the week's whole amount has come, so the choice counts from the next Monday, as a new one does. True when it was begun anew so.
        /// </summary>
        public static bool Resume(DayPlan plan, int rests, int day, int hour)
        {
            if (rests <= 0 || day < rests || (day == rests && hour < DeliveryHour))
            {
                return false;
            }
            plan.Old = plan.Past = Weekly;
            plan.Since = 0;
            plan.From = MaskFor(plan.Mask) == Weekly ? 0 : NextMonday(day);
            return true;
        }

        /// <summary>
        /// The delivery day to write on a repeating order. <paramref name="masks"/> holds the days in force on each of the <see cref="Ahead"/> days from
        /// today (its first is today's), <paramref name="current"/> the day the order has. An order due today on a chosen day, before the delivery hour, is
        /// left: it is about to come. Any other is given the next chosen day after today, never today itself (the game's urgent order comes no sooner than
        /// tomorrow, and so does anything written here), and on a Sunday evening not the Monday either unless the order was due then already (the game takes
        /// nothing more for it). No chosen day in sight leaves the order as it is.
        /// </summary>
        public static int Written(int[] masks, int current, int day, int hour)
        {
            if (current == day && hour < DeliveryHour && On(masks[0], day))
            {
                return current;
            }
            bool locked = Weekday(day) == 6 && hour >= LockHour;
            for (int i = 1; i < Ahead && i < masks.Length; i++)
            {
                int d = day + i;
                if (On(masks[i], d) && !(i == 1 && locked && current != d))
                {
                    return d;
                }
            }
            return current;
        }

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

        /// <summary>
        /// What an order brings that comes on <paramref name="day"/> for every day since <paramref name="due"/>: the part of each of those days, by the days in
        /// force at its place on it (<paramref name="maskAt"/>: the days in force at a place on a day, 0 for a place with none chosen, which is Monday alone). For an
        /// order on its own day (due the day it comes) it is that day's <see cref="Part"/>. A week of days at the most (<see cref="LateMost"/>): with the
        /// same days in force all through, never more than the week's amount.
        /// </summary>
        public static int Parts(int amount, Func<string, int, int> maskAt, string place, int due, int day)
        {
            long sum = 0;
            for (int d = Math.Max(due, day - LateMost + 1); d <= day; d++)
            {
                sum += Part(amount, MaskFor(maskAt(place, d)), d);
            }
            return (int)Math.Min(int.MaxValue, sum);
        }

        /// <summary>The note of a late order from a wholesaler to a place; null when there is none.</summary>
        public static LateOrder LateOf(List<LateOrder> late, string place, string seller)
        {
            for (int i = 0; late != null && i < late.Count; i++)
            {
                if (late[i].Place == place && late[i].Seller == seller)
                {
                    return late[i];
                }
            }
            return null;
        }

        /// <summary>
        /// An order put off from the day it had (<paramref name="was"/>) to a later one (<paramref name="now"/>), noted. One put off again before it came keeps
        /// the first day it was due, so every part it missed still comes; a note of another delivery of the same order (its day is not the one this was due)
        /// starts anew. Null, and nothing noted, when the day did not move on.
        /// </summary>
        public static LateOrder PutOff(List<LateOrder> late, string place, string seller, int was, int now)
        {
            if (late == null || place == null || seller == null || was < 1 || now <= was)
            {
                return null;
            }
            LateOrder note = LateOf(late, place, seller);
            if (note == null)
            {
                note = new LateOrder { Place = place, Seller = seller, Due = was };
                late.Add(note);
            }
            else if (note.Day != was)
            {
                note.Due = was;
            }
            note.Day = now;
            return note;
        }

        /// <summary>
        /// Whether a late order still waits for its day: the order has the day noted, and that day's delivery hour is not behind. The hourly writing of the
        /// chosen days leaves such an order where it is.
        /// </summary>
        public static bool Stands(LateOrder note, int current, int day, int hour) =>
            note != null && note.Day >= 1 && note.Day == current && (current > day || (current == day && hour < DeliveryHour));

        /// <summary>Whether a note is done with: it is of no delivery any more, or its day's delivery hour is behind.</summary>
        public static bool Over(LateOrder note, int day, int hour) => note == null || note.Day < day || (note.Day == day && hour >= DeliveryHour);

        /// <summary>
        /// Whether a delivery put off to a place is still to come. Its place's choice of days is kept until then, though the place be back on the game's own
        /// Monday: the parts it was due are worked out from the days that were in force on each of them.
        /// </summary>
        public static bool Awaited(List<LateOrder> late, string place)
        {
            for (int i = 0; late != null && i < late.Count; i++)
            {
                if (late[i].Place == place && late[i].Day >= 1)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The first day a late order's parts are owed from when it comes on a day: the day noted, where the note is of this delivery; else the day itself.</summary>
        public static int OwedFrom(LateOrder note, int current, int day) => note != null && note.Day >= 1 && note.Day == current ? Math.Min(note.Due, day) : day;

        /// <summary>
        /// Whether a held order's amount is put back to its standing one after the delivery: it still has the part written for the day, or less where the game
        /// cuts what it has delivered (<paramref name="cut"/>: a wholesaler's), or has been put back already (the hour watch holds the same lines around a delivery
        /// on another day than a Monday). Any other amount was set by the player meanwhile and is left.
        /// </summary>
        public static bool PutsBack(int now, int part, int standing, bool cut) => now == standing || now == part || (cut && now < part);

        /// <summary>
        /// A wholesaler's delivery kept within the game's weekly limit of a product. The game counts what each delivery after the Monday's brought and cuts
        /// the order to the limit less that count (BusinessHelper.DeliverWholesaleContract); an order that comes in parts keeps its amount, so each part on
        /// any day but a Monday is held to what the limit still has. A Monday's is not counted, as in the game, and a limit of 0 is none.
        /// </summary>
        public static int Within(int want, int weekMost, int orderedThisWeek, bool monday)
        {
            want = Math.Max(0, want);
            return monday || weekMost <= 0 ? want : Math.Max(0, Math.Min(want, weekMost - Math.Max(0, orderedThisWeek)));
        }
    }
}
