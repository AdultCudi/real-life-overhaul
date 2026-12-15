using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul
{
    /// <summary>The player's jobs as a save remembers them (experience, strikes, today's and the week's pay), one line in modData. Game-free.</summary>
    public static class JobState
    {
        private const string Key = "reallife:jobs";
        private const string Version = "1";

        public sealed class Record
        {
            public int Units;           // units of work ever done: the experience
            public int Shifts;          // shifts finished
            public int Strikes;         // failed shifts since the last good one
            public int SackedUntil;     // the day it takes the player back; 0 when not sacked
            public int Today;           // units done today
        }

        private static readonly Record[] Records = NewRecords();

        public static bool Loaded { get; private set; }
        public static int Day { get; private set; }
        public static int EarnedToday { get; private set; }
        public static int Week { get; private set; }
        public static int EarnedThisWeek { get; private set; }
        public static int ShiftsThisWeek { get; private set; }
        /// <summary>The last day the police pulled the player over while on a job; 0 if never.</summary>
        public static int LastPoliceStopDay { get; private set; }
        /// <summary>The last day a shift was worked, paid or ended; 0 if never, or in a save from before this was kept: the grind counts from the next shift.</summary>
        public static int LastShiftDay { get; private set; }

        private static Record[] NewRecords()
        {
            var records = new Record[JobCatalogue.Recorded.Length];   // the Gig Line's gigs, then the building trades
            for (int i = 0; i < records.Length; i++)
            {
                records[i] = new Record();
            }
            return records;
        }

        public static Record Of(JobDef def)
        {
            int index = JobCatalogue.RecordOf(def.Id);
            return index >= 0 ? Records[index] : new Record();
        }

        public static int Level(JobDef def)
        {
            return JobCatalogue.LevelFor(def, Of(def).Units);
        }

        /// <summary>A reference letter: level two in any job.</summary>
        public static bool HasReference
        {
            get
            {
                for (int i = 0; i < Records.Length; i++)
                {
                    if (JobCatalogue.LevelFor(JobCatalogue.Recorded[i], Records[i].Units) >= JobCatalogue.ReferenceLevel)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public static bool CleanRecord(int day)
        {
            return LastPoliceStopDay <= 0 || day - LastPoliceStopDay >= JobCatalogue.CleanDays;
        }

        public static bool Sacked(JobDef def, int day)
        {
            return Of(def).SackedUntil > day;
        }

        public static int LeftToday(JobDef def)
        {
            int left = def.DailyUnits - Of(def).Today;
            return left > 0 ? left : 0;
        }

        /// <summary>
        /// The Gig Line's shifts worked today, all kinds together and a part shift as its part: what tires the player (<see cref="GigPayRules.Wear"/>).
        /// Read from each gig's units today, which the save already keeps, so no new field is saved.
        /// </summary>
        public static float ShiftsToday()
        {
            float shifts = 0f;
            for (int i = 0; i < JobCatalogue.All.Length; i++)
            {
                shifts += GigPayRules.ShiftsOf(JobCatalogue.All[i], Records[i].Today);
            }
            return shifts;
        }

        /// <summary>The Gig Line's shifts worked in all, from each gig's own count: how new the player is to gigs (<see cref="GigPayRules.NewHandFactor"/>).</summary>
        public static int ShiftsWorked()
        {
            int shifts = 0;
            for (int i = 0; i < JobCatalogue.All.Length; i++)
            {
                shifts += Records[i].Shifts;
            }
            return shifts;
        }

        /// <summary>Whether a shift was worked within the days up to and including this one: a recent day of work, which <see cref="ShiftsWorked"/>, a lifetime count, is not.</summary>
        public static bool WorkedWithin(int day, int days) => LastShiftDay > 0 && day - LastShiftDay <= days;

        private static void Mark(int day)
        {
            if (day > LastShiftDay)
            {
                LastShiftDay = day;
            }
        }

        /// <summary>What a freelance gig's pay is multiplied by now for today's tiredness and for being new to gigs; 1 for a rested hand of a week's standing.</summary>
        public static float Strain() => GigPayRules.Strain(ShiftsToday(), ShiftsWorked());

        public static void Reset()
        {
            Loaded = false;
            Clear();
        }

        private static void Clear()
        {
            for (int i = 0; i < Records.Length; i++)
            {
                Record record = Records[i];
                record.Units = record.Shifts = record.Strikes = record.SackedUntil = record.Today = 0;
            }
            Day = EarnedToday = Week = EarnedThisWeek = ShiftsThisWeek = LastPoliceStopDay = LastShiftDay = 0;
        }

        /// <summary>Moves on to a new day. True when a week in which something was earned has ended: its totals are in the out values, and reset.</summary>
        public static bool NewDay(int day, out int weekEarned, out int weekShifts)
        {
            weekEarned = 0;
            weekShifts = 0;
            if (day == Day)
            {
                return false;
            }
            Day = day;
            EarnedToday = 0;
            for (int i = 0; i < Records.Length; i++)
            {
                Records[i].Today = 0;
            }
            int week = (day - 1) / 7;
            if (week == Week)
            {
                return false;
            }
            Week = week;
            weekEarned = EarnedThisWeek;
            weekShifts = ShiftsThisWeek;
            EarnedThisWeek = 0;
            ShiftsThisWeek = 0;
            return weekEarned > 0;
        }

        /// <summary>Units of work done and paid. Returns true if that reached a new level.</summary>
        public static bool Worked(JobDef def, int units, int paid)
        {
            Record record = Of(def);
            int before = JobCatalogue.LevelFor(def, record.Units);
            record.Units += units;
            record.Today += units;
            Mark(Day);
            EarnedToday += paid;
            EarnedThisWeek += paid;
            return JobCatalogue.LevelFor(def, record.Units) > before;
        }

        /// <summary>A shift cut short by a save and a load (<see cref="JobSave"/>) with work done: a shift worked, neither failed nor good, the strikes as they were.</summary>
        public static void ShiftCut(JobDef def)
        {
            Of(def).Shifts++;
            ShiftsThisWeek++;
            Mark(Day);
        }

        /// <summary>A shift came to its end. A good one takes a strike off; a failed one adds one. Returns true if that got the player sacked.</summary>
        public static bool ShiftEnded(JobDef def, bool failed, int day)
        {
            Record record = Of(def);
            Mark(day);
            if (!failed)
            {
                record.Shifts++;
                ShiftsThisWeek++;
                if (record.Strikes > 0)
                {
                    record.Strikes--;
                }
                return false;
            }
            record.Strikes++;
            if (record.Strikes < JobCatalogue.StrikesToSack)
            {
                return false;
            }
            record.Strikes = 0;
            record.SackedUntil = day + JobCatalogue.SackedDays;
            return true;
        }

        public static void PoliceStop(int day)
        {
            LastPoliceStopDay = day;
        }

        public static void Load(Dictionary<string, string> data, int day)
        {
            Clear();
            Loaded = true;
            if (data != null && data.TryGetValue(Key, out string text) && !string.IsNullOrEmpty(text))
            {
                bool read;
                try
                {
                    read = Parse(text);
                }
                catch (System.Exception)
                {
                    read = false;
                }
                if (!read)
                {
                    Clear();   // a damaged line, or one of another version, costs this save's jobs, never the load
                    SaveLines.Unreadable(data, Key, "it could not be read");   // the line is kept as it is (Core/SaveLines)
                }
            }
            if (Day == 0)
            {
                // A save from before jobs: the week starts counting from now.
                Day = day;
                Week = (day - 1) / 7;
            }
        }

        public static void Save(Dictionary<string, string> data)
        {
            if (!Loaded || data == null)
            {
                return;
            }
            var text = new StringBuilder(96);
            text.Append(Version).Append('|');
            Join(text, Day, EarnedToday, Week, EarnedThisWeek, ShiftsThisWeek, LastPoliceStopDay);
            text.Append(',').Append(LastShiftDay.ToString(CultureInfo.InvariantCulture));   // appended to the head: a build before it reads the first six and ignores it
            for (int i = 0; i < Records.Length; i++)
            {
                Record record = Records[i];
                text.Append('|').Append(JobCatalogue.Recorded[i].Id).Append(':');
                Join(text, record.Units, record.Shifts, record.Strikes, record.SackedUntil, record.Today, 0);
            }
            data[Key] = text.ToString();
        }

        private static void Join(StringBuilder text, int a, int b, int c, int d, int e, int f)
        {
            text.Append(a.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(b.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(c.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(d.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(e.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(f.ToString(CultureInfo.InvariantCulture));
        }

        // Anything that does not read as expected is left at nothing: a damaged line costs the history, never the load. False for a line
        // this build cannot read (another version, a bad head, or a job it has with numbers it cannot read): the caller keeps it as it was.
        private static bool Parse(string text)
        {
            string[] parts = text.Split('|');
            if (parts.Length < 2 || parts[0] != Version)
            {
                return false;
            }
            int[] head = Numbers(parts[1]);
            if (head == null)
            {
                return false;
            }
            Day = head[0];
            EarnedToday = head[1];
            Week = head[2];
            EarnedThisWeek = head[3];
            ShiftsThisWeek = head[4];
            LastPoliceStopDay = head[5];
            LastShiftDay = Optional(parts[1], 6);
            bool whole = true;
            for (int i = 2; i < parts.Length; i++)
            {
                int colon = parts[i].IndexOf(':');
                if (colon <= 0)
                {
                    continue;
                }
                int index = JobCatalogue.RecordOf(parts[i].Substring(0, colon));   // a job this build does not have is dropped
                int[] values = Numbers(parts[i].Substring(colon + 1));
                if (index >= 0 && values == null)
                {
                    whole = false;
                }
                if (index < 0 || values == null)
                {
                    continue;
                }
                Record record = Records[index];
                record.Units = values[0];
                record.Shifts = values[1];
                record.Strikes = values[2];
                record.SackedUntil = values[3];
                record.Today = values[4];
            }
            return whole;
        }

        // A number a head may carry past its six, 0 when it is not there (a save from before it) or not a number.
        private static int Optional(string text, int index)
        {
            string[] fields = text.Split(',');
            return index < fields.Length && int.TryParse(fields[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value > 0 ? value : 0;
        }

        private static int[] Numbers(string text)
        {
            string[] fields = text.Split(',');
            if (fields.Length < 6)
            {
                return null;
            }
            var values = new int[6];
            for (int i = 0; i < 6; i++)
            {
                if (!int.TryParse(fields[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out values[i]) || values[i] < 0)
                {
                    return null;
                }
            }
            return values;
        }
    }
}
