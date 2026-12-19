using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cold rooms and the delivery days in a save: each room by its place's key, each place's choice of delivery days (the days chosen, the days in
    /// force before them and the Monday the chosen ones count from), and the deliveries put off that still wait for their late day. Game-free; written by
    /// <see cref="ColdStore"/>.
    /// </summary>
    public sealed class ColdState
    {
        public readonly Dictionary<string, ColdRoom> Rooms = new Dictionary<string, ColdRoom>(StringComparer.Ordinal);
        public readonly Dictionary<string, DayPlan> Days = new Dictionary<string, DayPlan>(StringComparer.Ordinal);   // the days orders are delivered to a place, once the player chose
        public readonly List<LateOrder> Late = new List<LateOrder>(2);   // wholesalers' deliveries to such places put off by a day: one or two at a time

        public ColdRoom Room(string key) => Rooms.TryGetValue(key, out ColdRoom r) && r.Size > 0 ? r : null;

        /// <summary>A place's choice of days; null where none was made (the game's own Monday).</summary>
        public DayPlan Plan(string key) => key != null && Days.TryGetValue(key, out DayPlan plan) ? plan : null;

        /// <summary>The days in force at a place on a day, a mask; 0 where no choice was made, so the game's own Monday is left to the game.</summary>
        public int MaskAt(string key, int day) => key != null && Days.TryGetValue(key, out DayPlan plan) ? DeliveryDayRules.InForce(plan, day) : 0;
    }

    /// <summary>
    /// The cold store's line in the save: "v=1", then '^' and one record each, its fields split by '|': C a room (its place's key, size, 1 when frozen, the day
    /// built, the day last serviced, the day it works again, the last day told, the last day its day was looked at, the day it last failed), D a place's delivery days (its key, the
    /// mask chosen, the mask in force before it and the Monday the chosen one counts from, 0 when nothing waits), L a delivery put off (its place's key, its
    /// wholesaler's, the first day it was due and the day it comes now). Records sorted by key, so a state always writes the same line. A save from before has
    /// no line: no rooms, and the game's own Monday. Game-free.
    /// </summary>
    public static class ColdStore
    {
        public const string Key = "reallife:coldstore";
        public const int Version = 1;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Write(ColdState s)
        {
            var t = new StringBuilder(128);
            t.Append("v=").Append(Version);
            var keys = new List<string>(s.Rooms.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                ColdRoom r = s.Rooms[keys[i]];
                if (r.Size <= 0)
                {
                    continue;
                }
                t.Append("^C|").Append(TripStore.Escape(keys[i])).Append('|').Append(N(r.Size)).Append('|').Append(r.Frozen ? '1' : '0').Append('|').Append(N(r.Built))
                    .Append('|').Append(N(r.Serviced)).Append('|').Append(N(r.BrokenUntil)).Append('|').Append(N(r.Told)).Append('|').Append(N(r.Paid))
                    .Append('|').Append(N(r.Failed));
            }
            keys = new List<string>(s.Days.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                DayPlan plan = s.Days[keys[i]];
                t.Append("^D|").Append(TripStore.Escape(keys[i])).Append('|').Append(N(DeliveryDayRules.MaskFor(plan.Mask))).Append('|').Append(N(DeliveryDayRules.MaskFor(plan.Old)))
                    .Append('|').Append(N(Math.Max(0, plan.From)));
            }
            var late = new List<LateOrder>(s.Late);
            late.Sort(ByOrder);
            for (int i = 0; i < late.Count; i++)
            {
                if (late[i].Day > late[i].Due && late[i].Due >= 1)   // a note of no delivery any more is not written
                {
                    t.Append("^L|").Append(TripStore.Escape(late[i].Place)).Append('|').Append(TripStore.Escape(late[i].Seller)).Append('|').Append(N(late[i].Due))
                        .Append('|').Append(N(late[i].Day));
                }
            }
            return t.ToString();
        }

        /// <summary>The state in a line; an empty one for no line (a save from before); null for another version or a broken line.</summary>
        public static ColdState Read(string text)
        {
            var s = new ColdState();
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
                bool ok = c[0] == "C" ? RoomOf(c, s) : c[0] == "D" ? DaysOf(c, s) : c[0] == "L" && LateOf(c, s);
                if (!ok)
                {
                    return null;
                }
            }
            return s;
        }

        private static bool RoomOf(string[] c, ColdState s)
        {
            var r = new ColdRoom();
            if (c.Length != 10 || !I(c[2], out r.Size) || r.Size < 1 || r.Size >= ColdRoomRules.Sizes || (c[3] != "0" && c[3] != "1") || !I(c[4], out r.Built)
                || !I(c[5], out r.Serviced) || !I(c[6], out r.BrokenUntil) || !I(c[7], out r.Told) || !I(c[8], out r.Paid) || !I(c[9], out r.Failed))
            {
                return false;
            }
            r.Frozen = c[3] == "1";
            s.Rooms[TripStore.Unescape(c[1])] = r;
            return true;
        }

        private static bool DaysOf(string[] c, ColdState s)
        {
            if (c.Length != 5 || !I(c[2], out int mask) || mask < 1 || mask > DeliveryDayRules.Every || !I(c[3], out int old) || old < 1 || old > DeliveryDayRules.Every
                || !I(c[4], out int from) || from < 0)
            {
                return false;
            }
            s.Days[TripStore.Unescape(c[1])] = new DayPlan { Mask = mask, Old = old, From = from };
            return true;
        }

        private static bool LateOf(string[] c, ColdState s)
        {
            if (c.Length != 5 || c[1].Length == 0 || c[2].Length == 0 || !I(c[3], out int due) || due < 1 || !I(c[4], out int day) || day <= due)
            {
                return false;
            }
            s.Late.Add(new LateOrder { Place = TripStore.Unescape(c[1]), Seller = TripStore.Unescape(c[2]), Due = due, Day = day });
            return true;
        }

        private static readonly Comparison<LateOrder> ByOrder = (a, b) =>
        {
            int by = string.CompareOrdinal(a.Place, b.Place);
            return by != 0 ? by : string.CompareOrdinal(a.Seller, b.Seller);
        };

        private static string N(int v) => v.ToString(Inv);

        private static bool I(string s, out int v) => int.TryParse(s, NumberStyles.Integer, Inv, out v);
    }
}
