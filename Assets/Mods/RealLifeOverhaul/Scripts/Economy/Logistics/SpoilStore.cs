using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Food spoilage's line in the save: "v=1", then '^' and one record each, its fields split by '|': P a place (its key, the last
    /// day turned, the seven days' stamps, pieces spoiled, pieces come in and the spoiled cost, each seven split by ',', then
    /// its products split by ';', each a name, '=' and its batches day:count split by ',', then, only when it is not the usual one, the pace its
    /// batches' days were last read at), N the last day a notice was given, U a product's seven days of use (the planner's rate; a line from before has none).
    /// Places and products sorted by name, so a state always writes the same line. A save from before has no line: everything
    /// held then is taken as stocked on the day it loads. Game-free.
    /// </summary>
    public static class SpoilStore
    {
        public const string Key = "reallife:spoilage";
        public const int Version = 1;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Write(SpoilState s)
        {
            var t = new StringBuilder(256);
            t.Append("v=").Append(Version);
            var keys = new List<string>(s.Places.Keys);
            keys.Sort(StringComparer.Ordinal);
            var items = new List<string>(8);
            for (int i = 0; i < keys.Count; i++)
            {
                SpoilPlace p = s.Places[keys[i]];
                t.Append("^P|").Append(TripStore.Escape(keys[i])).Append('|').Append(N(p.Turned));
                Ring(t, p.Stamp);
                Ring(t, p.Spoiled);
                Ring(t, p.Came);
                Ring(t, p.Cents);
                t.Append('|');
                items.Clear();
                foreach (KeyValuePair<string, List<Cohort>> kv in p.Batches)
                {
                    if (kv.Value.Count > 0)
                    {
                        items.Add(kv.Key);
                    }
                }
                items.Sort(StringComparer.Ordinal);
                for (int k = 0; k < items.Count; k++)
                {
                    List<Cohort> b = p.Batches[items[k]];
                    t.Append(k > 0 ? ";" : string.Empty).Append(TripStore.Escape(items[k])).Append('=');
                    for (int c = 0; c < b.Count; c++)
                    {
                        t.Append(c > 0 ? "," : string.Empty).Append(N(b[c].Day)).Append(':').Append(N(b[c].Count));
                    }
                }
                if (p.Pace != SpoilRules.PaceUsual)
                {
                    t.Append('|').Append(N(p.Pace));
                }
            }
            for (int i = 0; i < keys.Count; i++)
            {
                SpoilPlace p = s.Places[keys[i]];
                var sold = new List<string>(p.Sold.Keys);
                sold.Sort(StringComparer.Ordinal);
                for (int k = 0; k < sold.Count; k++)
                {
                    if (!p.Sold[sold[k]].Empty)
                    {
                        t.Append("^S|").Append(TripStore.Escape(keys[i])).Append('|').Append(TripStore.Escape(sold[k]));
                        Week(t, p.Sold[sold[k]]);
                    }
                }
                var used = new List<string>(p.Used.Keys);
                used.Sort(StringComparer.Ordinal);
                for (int k = 0; k < used.Count; k++)
                {
                    if (Stamped(p.Used[used[k]]))   // a day of no use is knowledge too: the planner's rate of goods that do not move
                    {
                        t.Append("^U|").Append(TripStore.Escape(keys[i])).Append('|').Append(TripStore.Escape(used[k]));
                        Week(t, p.Used[used[k]]);
                    }
                }
                if (!p.GaveStanding.Empty || !p.GaveStaff.Empty)
                {
                    t.Append("^G|").Append(TripStore.Escape(keys[i]));
                    Week(t, p.GaveStanding);
                    Week(t, p.GaveStaff);
                }
            }
            if (!s.GaveStanding.Empty || !s.GaveMood.Empty)
            {
                t.Append("^M");
                Week(t, s.GaveStanding);
                Week(t, s.GaveMood);
            }
            if (s.Mended)
            {
                t.Append("^R|1");
            }
            t.Append("^N|").Append(N(s.Told));
            return t.ToString();
        }

        /// <summary>The state in a line; an empty one for no line (a save from before); null for another version or a broken line.</summary>
        public static SpoilState Read(string text)
        {
            var s = new SpoilState();
            if (string.IsNullOrEmpty(text))
            {
                return s;
            }
            string[] records = text.Split('^');
            if (records[0] != "v=" + Version)
            {
                return null;
            }
            for (int i = 1; i < records.Length; i++)
            {
                string[] c = records[i].Split('|');
                bool ok = c[0] == "P" ? PlaceOf(c, s) : c[0] == "S" ? SoldOf(c, s) : c[0] == "G" ? GaveOf(c, s) : c[0] == "U" ? UsedOf(c, s) : c[0] == "M" ? MoodOf(c, s)
                    : c[0] == "R" && c.Length == 2 && MendedOf(c, s) ? true
                    : c[0] == "N" && c.Length == 2 && I(c[1], out s.Told);
                if (!ok)
                {
                    return null;
                }
            }
            return s;
        }

        private static bool MendedOf(string[] c, SpoilState s)
        {
            s.Mended = c[1] == "1";
            return c[1] == "1";
        }

        private static bool PlaceOf(string[] c, SpoilState s)
        {
            var p = new SpoilPlace();
            if (c.Length != 8 && c.Length != 9)
            {
                return false;
            }
            if (c.Length == 9 && (!I(c[8], out p.Pace) || p.Pace < SpoilRules.PaceLeast || p.Pace > SpoilRules.PaceMost))
            {
                return false;
            }
            if (!I(c[2], out p.Turned) || !Ring(c[3], p.Stamp) || !Ring(c[4], p.Spoiled) || !Ring(c[5], p.Came) || !Ring(c[6], p.Cents))
            {
                return false;
            }
            if (c[7].Length > 0)
            {
                string[] goods = c[7].Split(';');
                for (int g = 0; g < goods.Length; g++)
                {
                    int at = goods[g].IndexOf('=');
                    if (at <= 0)
                    {
                        return false;
                    }
                    List<Cohort> b = p.Of(TripStore.Unescape(goods[g].Substring(0, at)));
                    string[] batches = goods[g].Substring(at + 1).Split(',');
                    for (int k = 0; k < batches.Length; k++)
                    {
                        string[] dc = batches[k].Split(':');
                        if (dc.Length != 2 || !I(dc[0], out int day) || !I(dc[1], out int count) || count <= 0 || (b.Count > 0 && b[b.Count - 1].Day >= day)
                            || b.Count >= SpoilRules.CohortsMost)
                        {
                            return false;
                        }
                        b.Add(new Cohort(day, count));
                    }
                }
            }
            s.Places[TripStore.Unescape(c[1])] = p;
            return true;
        }

        // Giving food away: a product's sales, a place's standing and lift, the player's week. Each week is two rings, the days and the counts.
        private static bool SoldOf(string[] c, SpoilState s) =>
            c.Length == 5 && Week(c, 3, s.Place(TripStore.Unescape(c[1])).SoldRing(TripStore.Unescape(c[2])));

        // Whether any day of a week was looked at.
        private static bool Stamped(WeekRing w)
        {
            for (int i = 0; i < w.Stamp.Length; i++)
            {
                if (w.Stamp[i] >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool UsedOf(string[] c, SpoilState s) =>
            c.Length == 5 && Week(c, 3, s.Place(TripStore.Unescape(c[1])).UsedRing(TripStore.Unescape(c[2])));

        private static bool GaveOf(string[] c, SpoilState s)
        {
            SpoilPlace p = c.Length == 6 ? s.Place(TripStore.Unescape(c[1])) : null;
            return p != null && Week(c, 2, p.GaveStanding) && Week(c, 4, p.GaveStaff);
        }

        private static bool MoodOf(string[] c, SpoilState s) => c.Length == 5 && Week(c, 1, s.GaveStanding) && Week(c, 3, s.GaveMood);

        private static void Week(StringBuilder t, WeekRing w)
        {
            Ring(t, w.Stamp);
            Ring(t, w.Count);
        }

        private static bool Week(string[] c, int at, WeekRing w) => Ring(c[at], w.Stamp) && Ring(c[at + 1], w.Count);

        private static void Ring(StringBuilder t, int[] ring)
        {
            t.Append('|');
            for (int i = 0; i < ring.Length; i++)
            {
                t.Append(i > 0 ? "," : string.Empty).Append(N(ring[i]));
            }
        }

        private static bool Ring(string text, int[] into)
        {
            string[] f = text.Split(',');
            if (f.Length != into.Length)
            {
                return false;
            }
            for (int i = 0; i < f.Length; i++)
            {
                if (!I(f[i], out into[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static string N(int v) => v.ToString(Inv);

        private static bool I(string s, out int v) => int.TryParse(s, NumberStyles.Integer, Inv, out v);
    }
}
