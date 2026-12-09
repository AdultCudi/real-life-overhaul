using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul
{
    /// <summary>An issue that is open: which, where, how far along, and when its deadline is.</summary>
    public sealed class BusinessIssue
    {
        public string Kind;
        public string Place;      // the business: BusinessState.PlaceKey of its address
        public int Stage;
        public int StartDay;
        public int DueDay;
        public int DueHour;
        public int A;             // what the kind needs to remember: an amount, a percent...
        public int B;
        public int C;
        public string Ref;        // ...or somebody's id

        public IssueDef Def => BusinessCatalogue.Find(Kind);
    }

    /// <summary>A change to a business's footfall that is running: percent of customers, until a day.</summary>
    public struct FootfallEffect
    {
        public string Place;
        public int Percent;
        public int UntilDay;      // the first day without it
    }

    /// <summary>A business the mod closed and will reopen: until when, and for whom.</summary>
    public struct Closure
    {
        public string Place;
        public int Day;
        public int Hour;
        public ClosureSource Source;
    }

    /// <summary>Who keeps a business closed. Each maker's closure ends by its own off switch; the business opens once none is left.</summary>
    public enum ClosureSource
    {
        Issue = 0,        // business pressure (and the company through it); also every closure saved before the field
        Utilities = 1,    // kept closed while it lacks power, water or a connection
        Refit = 2,        // closed for a refit of its interior (the construction game), held a few hours at a time while the works go on
        StaffEvent = 3    // closed for the opening hours a company event takes (Parties); it opens again by its hour
    }

    /// <summary>Where the protection racket stands.</summary>
    public enum RacketStage
    {
        None = 0,
        Demand = 1,        // the collector has asked: an open issue
        Paying = 2,        // paid by the week
        Refused = 3,       // refused: what they do about it comes on RacketDay
        Reported = 4,      // the police are looking into it until RacketDay
        Sting = 5,         // the police will be waiting on RacketDay at RacketHour
        Ended = 6,         // arrested: over for good
        Securing = 7       // the player said they would see to security: looked at on RacketDay
    }

    /// <summary>
    /// What a save remembers of business pressure, as one line in modData: the open issues, the running footfall changes
    /// and closures (the utilities' too, each with its maker), the racket, and when each kind and business last had
    /// something. What it touches in the game is the game's own fields, so a save plays without the mod. Game-free.
    /// </summary>
    public static class BusinessState
    {
        private const string Key = "reallife:business";
        private const string Version = "1";

        public static bool Loaded { get; private set; }
        public static int FirstDay { get; private set; }       // the day the mod first saw this save
        public static int LastRollDay { get; set; }

        public static RacketStage Racket { get; set; }
        public static string RacketPlace { get; set; }
        public static int RacketWeekly { get; set; }           // what is paid a week now
        public static int RacketFirst { get; set; }            // what was first asked: the creep is measured against it
        public static int RacketDay { get; set; }              // the day of whatever comes next
        public static int RacketHour { get; set; }
        public static int RacketRestUntil { get; set; }        // no new demand before this day

        public static readonly List<BusinessIssue> Issues = new List<BusinessIssue>(BusinessCatalogue.MostOpen + 1);
        public static readonly List<FootfallEffect> Effects = new List<FootfallEffect>(4);
        public static readonly List<Closure> Closures = new List<Closure>(2);
        private static readonly int[] LastOfKind = new int[BusinessCatalogue.All.Length];
        private static readonly Dictionary<string, int> Seen = new Dictionary<string, int>();        // place -> the day first seen
        private static readonly Dictionary<string, int> Rested = new Dictionary<string, int>();      // place -> the day its last issue ended

        /// <summary>A business by its address, as one string that survives the save.</summary>
        public static string PlaceKey(string street, int number)
        {
            return Uri.EscapeDataString(street ?? string.Empty) + "~" + number.ToString(CultureInfo.InvariantCulture);
        }

        public static bool SplitPlace(string place, out string street, out int number)
        {
            street = null;
            number = 0;
            int at = place != null ? place.LastIndexOf('~') : -1;
            if (at <= 0 || !int.TryParse(place.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            {
                return false;
            }
            street = Uri.UnescapeDataString(place.Substring(0, at));
            return true;
        }

        /// <summary>A business moved to another building (BusinessMoves): the pressure on it, its footfall changes, its closures and the racket's
        /// place follow it. Returns the records changed.</summary>
        public static int Moved(string from, string to, bool replaced)
        {
            // An issue already open of the same kind at the new place is the replaced business's and stays; the footfall changes and closures are the business's history and follow it.
            int n = MoveRecords.Own(Issues, i => i.Place, (i, p) => { i.Place = p; return i; }, from, to, i => i.Kind)
                    + MoveRecords.History(Effects, e => e.Place, (e, p) => { e.Place = p; return e; }, from, to)
                    + MoveRecords.History(Closures, c => c.Place, (c, p) => { c.Place = p; return c; }, from, to);
            if (RacketPlace == from && !string.IsNullOrEmpty(to))
            {
                RacketPlace = to;
                n++;
            }
            return n;
        }

        public static void Reset()
        {
            Loaded = false;
            Clear();
        }

        private static void Clear()
        {
            FirstDay = LastRollDay = 0;
            Racket = RacketStage.None;
            RacketPlace = null;
            RacketWeekly = RacketFirst = RacketDay = RacketHour = RacketRestUntil = 0;
            Issues.Clear();
            Effects.Clear();
            Closures.Clear();
            Seen.Clear();
            Rested.Clear();
            Array.Clear(LastOfKind, 0, LastOfKind.Length);
        }

        public static BusinessIssue IssueAt(string place)
        {
            for (int i = 0; i < Issues.Count; i++)
            {
                if (Issues[i].Place == place)
                {
                    return Issues[i];
                }
            }
            return null;
        }

        public static BusinessIssue IssueOf(string kind)
        {
            for (int i = 0; i < Issues.Count; i++)
            {
                if (Issues[i].Kind == kind)
                {
                    return Issues[i];
                }
            }
            return null;
        }

        /// <summary>Notes a business the first time it is seen. Returns the day it was first seen.</summary>
        public static int See(string place, int day)
        {
            if (!Seen.TryGetValue(place, out int first))
            {
                first = day;
                Seen[place] = day;
            }
            return first;
        }

        /// <summary>True if a business is old enough, has nothing open and has been left alone long enough.</summary>
        public static bool Eligible(string place, int day)
        {
            if (IssueAt(place) != null || !Seen.TryGetValue(place, out int first) || day - first < BusinessCatalogue.NewBusinessDays)
            {
                return false;
            }
            return !Rested.TryGetValue(place, out int ended) || day - ended >= BusinessCatalogue.BusinessRestDays;
        }

        /// <summary>True if a kind has not come up for its rest days (and is not already open).</summary>
        public static bool KindRested(IssueDef def, int day)
        {
            int index = BusinessCatalogue.IndexOf(def.Id);
            return index >= 0 && IssueOf(def.Id) == null && (LastOfKind[index] <= 0 || day - LastOfKind[index] >= def.RestDays);
        }

        public static bool PastGrace(int day)
        {
            return FirstDay > 0 && day - FirstDay >= BusinessCatalogue.NewSaveDays;
        }

        public static int EffectAt(string place)
        {
            for (int i = 0; i < Effects.Count; i++)
            {
                if (Effects[i].Place == place)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>A closure of the mod's on a business, whoever made it; -1 if there is none.</summary>
        public static int ClosureAt(string place)
        {
            for (int i = 0; i < Closures.Count; i++)
            {
                if (Closures[i].Place == place)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The closure one maker has on a business; -1 if it has none.</summary>
        public static int ClosureAt(string place, ClosureSource source)
        {
            for (int i = 0; i < Closures.Count; i++)
            {
                if (Closures[i].Place == place && Closures[i].Source == source)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>True if one maker keeps any business closed.</summary>
        public static bool Holds(ClosureSource source)
        {
            for (int i = 0; i < Closures.Count; i++)
            {
                if (Closures[i].Source == source)
                {
                    return true;
                }
            }
            return false;
        }

        public static BusinessIssue Open(string kind, string place, int day, int dueDay, int dueHour)
        {
            var issue = new BusinessIssue { Kind = kind, Place = place, StartDay = day, DueDay = dueDay, DueHour = dueHour };
            Issues.Add(issue);
            int index = BusinessCatalogue.IndexOf(kind);
            if (index >= 0)
            {
                LastOfKind[index] = day;
            }
            return issue;
        }

        public static void Close(BusinessIssue issue, int day)
        {
            if (Issues.Remove(issue) && issue.Place != null)
            {
                Rested[issue.Place] = day;
            }
        }

        /// <summary>Sets the one footfall change a business has (replacing any other). Zero percent removes it.</summary>
        public static void SetEffect(string place, int percent, int untilDay)
        {
            int at = EffectAt(place);
            if (at >= 0)
            {
                Effects.RemoveAt(at);
            }
            percent = BusinessCatalogue.ClampFootfall(percent);
            if (percent != 0)
            {
                Effects.Add(new FootfallEffect { Place = place, Percent = percent, UntilDay = untilDay });
            }
        }

        /// <summary>A business just closed by one maker until an hour. Any closure still listed is dropped: it was open, so those were over.</summary>
        public static void SetClosure(string place, ClosureSource source, int day, int hour)
        {
            for (int i = Closures.Count - 1; i >= 0; i--)
            {
                if (Closures[i].Place == place)
                {
                    Closures.RemoveAt(i);
                }
            }
            Closures.Add(new Closure { Place = place, Day = day, Hour = hour, Source = source });
        }

        /// <summary>One maker's closure on a business made to last at least until an hour (never shorter), added if it had none.</summary>
        public static void Hold(string place, ClosureSource source, int day, int hour)
        {
            int at = ClosureAt(place, source);
            if (at < 0)
            {
                Closures.Add(new Closure { Place = place, Day = day, Hour = hour, Source = source });
                return;
            }
            Closure closure = Closures[at];
            if ((long)day * 24 + hour > (long)closure.Day * 24 + closure.Hour)
            {
                closure.Day = day;
                closure.Hour = hour;
                Closures[at] = closure;
            }
        }

        /// <summary>Ends the closures whose hour has come; each place left with none goes into <paramref name="open"/>.</summary>
        public static void EndDue(int day, int hour, List<string> open)
        {
            for (int i = Closures.Count - 1; i >= 0; i--)
            {
                if (day > Closures[i].Day || (day == Closures[i].Day && hour >= Closures[i].Hour))
                {
                    End(i, open);
                }
            }
        }

        /// <summary>Ends one maker's closures now, or every one with <paramref name="all"/>; places left with none go into <paramref name="open"/>.</summary>
        public static void EndOf(ClosureSource source, bool all, List<string> open)
        {
            for (int i = Closures.Count - 1; i >= 0; i--)
            {
                if (all || Closures[i].Source == source)
                {
                    End(i, open);
                }
            }
        }

        /// <summary>Ends one maker's closure on a business now; its place goes into <paramref name="open"/> if none is left.</summary>
        public static void EndAt(string place, ClosureSource source, List<string> open)
        {
            int at = ClosureAt(place, source);
            if (at >= 0)
            {
                End(at, open);
            }
        }

        /// <summary>Drops every closure, whoever made it, on a place <paramref name="held"/> says the player no longer holds; each place once into <paramref name="dropped"/>.</summary>
        public static void DropWhere(Predicate<string> held, List<string> dropped)
        {
            for (int i = Closures.Count - 1; i >= 0; i--)
            {
                string place = Closures[i].Place;
                if (held(place))
                {
                    continue;
                }
                Closures.RemoveAt(i);
                if (!dropped.Contains(place))
                {
                    dropped.Add(place);
                }
            }
        }

        private static void End(int at, List<string> open)
        {
            string place = Closures[at].Place;
            Closures.RemoveAt(at);
            if (ClosureAt(place) < 0)
            {
                open.Add(place);
            }
        }

        /// <summary>Forgets businesses that are no longer the player's. <paramref name="owned"/> says which still are.</summary>
        public static void Prune(Predicate<string> owned)
        {
            var gone = new List<string>();
            foreach (string place in Seen.Keys)
            {
                if (!owned(place))
                {
                    gone.Add(place);
                }
            }
            for (int i = 0; i < gone.Count; i++)
            {
                Seen.Remove(gone[i]);
                Rested.Remove(gone[i]);
            }
        }

        public static void Load(Dictionary<string, string> data, int day)
        {
            Clear();
            Loaded = true;
            if (data != null && data.TryGetValue(Key, out string text) && !string.IsNullOrEmpty(text))
            {
                try
                {
                    if (!Parse(text))
                    {
                        Clear();   // a line of another version, or a cut one, costs the open issues here, never the line itself
                        SaveLines.Unreadable(data, Key, "it is of another version or cut short");
                    }
                }
                catch (Exception)
                {
                    Clear();   // a damaged line costs the open issues, never the load
                    SaveLines.Unreadable(data, Key, "it could not be read");
                }
            }
            if (Racket == RacketStage.Demand && IssueOf(BusinessCatalogue.Racket) == null)
            {
                Racket = RacketStage.None;   // a demand with no issue behind it could never be answered
            }
            if (FirstDay <= 0)
            {
                FirstDay = day > 0 ? day : 1;   // a save from before business pressure: the grace period starts now
            }
        }

        public static void Save(Dictionary<string, string> data)
        {
            if (!Loaded || data == null)
            {
                return;
            }
            var text = new StringBuilder(256);
            text.Append(Version).Append('|');
            Join(text, FirstDay, LastRollDay, (int)Racket, RacketWeekly, RacketFirst, RacketDay, RacketHour, RacketRestUntil);
            text.Append('|').Append(RacketPlace ?? string.Empty).Append('|');
            for (int i = 0; i < Issues.Count; i++)
            {
                BusinessIssue issue = Issues[i];
                text.Append(issue.Kind).Append(',').Append(issue.Place).Append(',');
                Join(text, issue.Stage, issue.StartDay, issue.DueDay, issue.DueHour, issue.A, issue.B, issue.C);
                text.Append(',').Append(Uri.EscapeDataString(issue.Ref ?? string.Empty)).Append(';');
            }
            text.Append('|');
            for (int i = 0; i < Effects.Count; i++)
            {
                text.Append(Effects[i].Place).Append(',').Append(Effects[i].Percent.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(Effects[i].UntilDay.ToString(CultureInfo.InvariantCulture)).Append(';');
            }
            text.Append('|');
            for (int i = 0; i < Closures.Count; i++)
            {
                text.Append(Closures[i].Place).Append(',');
                Join(text, Closures[i].Day, Closures[i].Hour, (int)Closures[i].Source);   // the maker last: an older version reads the first three
                text.Append(';');
            }
            text.Append('|');
            for (int i = 0; i < LastOfKind.Length; i++)
            {
                if (LastOfKind[i] > 0)
                {
                    text.Append(BusinessCatalogue.All[i].Id).Append('=').Append(LastOfKind[i].ToString(CultureInfo.InvariantCulture)).Append(';');
                }
            }
            text.Append('|');
            foreach (KeyValuePair<string, int> seen in Seen)
            {
                Rested.TryGetValue(seen.Key, out int rested);
                text.Append(seen.Key).Append(',');
                Join(text, seen.Value, rested);
                text.Append(';');
            }
            data[Key] = text.ToString();
        }

        private static void Join(StringBuilder text, params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    text.Append(',');
                }
                text.Append(values[i].ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>Reads the line; false when it is of another version or cut short, so that it is kept as it was read.</summary>
        private static bool Parse(string text)
        {
            string[] parts = text.Split('|');
            if (parts.Length < 8 || parts[0] != Version)
            {
                return false;
            }
            string[] head = parts[1].Split(',');
            if (head.Length < 8)
            {
                return false;
            }
            FirstDay = Int(head[0]);
            LastRollDay = Int(head[1]);
            int stage = Int(head[2]);
            Racket = stage >= 0 && stage <= (int)RacketStage.Securing ? (RacketStage)stage : RacketStage.None;
            RacketWeekly = Math.Max(0, Int(head[3]));
            RacketFirst = Math.Max(0, Int(head[4]));
            RacketDay = Int(head[5]);
            RacketHour = Int(head[6]);
            RacketRestUntil = Int(head[7]);
            RacketPlace = parts[2].Length > 0 ? parts[2] : null;

            foreach (string entry in parts[3].Split(';'))
            {
                string[] f = entry.Split(',');
                if (f.Length < 10 || BusinessCatalogue.Find(f[0]) == null || Issues.Count >= BusinessCatalogue.MostOpen + 1)
                {
                    continue;   // a kind this build does not have is dropped
                }
                Issues.Add(new BusinessIssue
                {
                    Kind = f[0], Place = f[1], Stage = Int(f[2]), StartDay = Int(f[3]), DueDay = Int(f[4]), DueHour = Int(f[5]),
                    A = Int(f[6]), B = Int(f[7]), C = Int(f[8]), Ref = f[9].Length > 0 ? Uri.UnescapeDataString(f[9]) : null
                });
            }
            foreach (string entry in parts[4].Split(';'))
            {
                string[] f = entry.Split(',');
                if (f.Length >= 3 && Effects.Count < 8)
                {
                    Effects.Add(new FootfallEffect { Place = f[0], Percent = BusinessCatalogue.ClampFootfall(Int(f[1])), UntilDay = Int(f[2]) });
                }
            }
            foreach (string entry in parts[5].Split(';'))
            {
                string[] f = entry.Split(',');
                if (f.Length >= 3 && Closures.Count < BusinessCatalogue.MostClosures)
                {
                    // One saved without its maker counts as business pressure's; the utilities and a refit ask again within the hour.
                    int maker = f.Length >= 4 ? Int(f[3]) : 0;
                    var source = maker == (int)ClosureSource.Utilities || maker == (int)ClosureSource.Refit || maker == (int)ClosureSource.StaffEvent
                        ? (ClosureSource)maker : ClosureSource.Issue;
                    Closures.Add(new Closure { Place = f[0], Day = Int(f[1]), Hour = Int(f[2]), Source = source });
                }
            }
            foreach (string entry in parts[6].Split(';'))
            {
                int equals = entry.IndexOf('=');
                int index = equals > 0 ? BusinessCatalogue.IndexOf(entry.Substring(0, equals)) : -1;
                if (index >= 0)
                {
                    LastOfKind[index] = Int(entry.Substring(equals + 1));
                }
            }
            foreach (string entry in parts[7].Split(';'))
            {
                string[] f = entry.Split(',');
                if (f.Length >= 3 && f[0].Length > 0)
                {
                    Seen[f[0]] = Int(f[1]);
                    int rested = Int(f[2]);
                    if (rested > 0)
                    {
                        Rested[f[0]] = rested;
                    }
                }
            }
            return true;
        }

        private static int Int(string text)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
        }
    }
}
