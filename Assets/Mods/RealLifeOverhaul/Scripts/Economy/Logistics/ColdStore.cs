using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cold rooms and the delivery days in a save: each room by its place's key, each place's choice of delivery days (<see cref="DayPlan"/>), the deliveries
    /// that stand on a day of their own, what the parts of each order brought in its week, what of an importer's weekly limit is gone to its other orders, and
    /// whether the days stand off the orders. What the player chooses, what is done with and what a pause of the feature does to the choices is decided here, so the
    /// offline checks run the same code as the game. Game-free; written by <see cref="ColdStore"/>.
    /// </summary>
    public sealed class ColdState
    {
        public readonly Dictionary<string, ColdRoom> Rooms = new Dictionary<string, ColdRoom>(StringComparer.Ordinal);
        public readonly Dictionary<string, DayPlan> Days = new Dictionary<string, DayPlan>(StringComparer.Ordinal);   // the days orders are delivered to a place, once the player chose
        public readonly List<LateOrder> Late = new List<LateOrder>(2);   // the orders put off by a day, or brought whole by an urgent order: one or two at a time
        public readonly List<PartWeek> Weeks = new List<PartWeek>(8);    // the wholesalers' orders that come in parts: what each brought in its week
        public readonly List<ImportTaken> Taken = new List<ImportTaken>(2);   // what an importer's other orders took of a product's limit on this week's Monday
        public bool Apart;  // the parts are counted apart from the game's own counts of a week; false in a save made before version 1.0.54, whose counts still have them
        public int Rests;   // while the days stand off the orders (the option off, the feature stopped): the Monday the game's own whole deliveries come from; else 0

        public ColdRoom Room(string key) => Rooms.TryGetValue(key, out ColdRoom r) && r.Size > 0 ? r : null;

        /// <summary>A place's choice of days; null where none was made (the game's own Monday).</summary>
        public DayPlan Plan(string key) => key != null && Days.TryGetValue(key, out DayPlan plan) ? plan : null;

        /// <summary>The days in force at a place on a day, a mask; 0 where no choice was made, so the game's own Monday is left to the game.</summary>
        public int MaskAt(string key, int day) => key != null && Days.TryGetValue(key, out DayPlan plan) ? DeliveryDayRules.InForce(plan, day) : 0;

        /// <summary>The player's choice of days at a place (<see cref="DeliveryDayRules.Choose"/>); its record goes when it is done with. False when it is the choice already made.</summary>
        public bool Choose(string key, int mask, int day)
        {
            DayPlan plan = Plan(key) ?? new DayPlan();
            if (!DeliveryDayRules.Choose(plan, mask, day))
            {
                return false;
            }
            if (Done(key, plan, day))
            {
                Days.Remove(key);
            }
            else
            {
                Apart |= Days.Count == 0;   // the first choice of days: no order has come in parts yet
                Days[key] = plan;
            }
            return true;
        }

        // ---- what came in parts

        /// <summary>
        /// Whether the game's own counts still have this week's parts in them: a save made before version 1.0.54 with days chosen. Not where the days stood off the orders over a
        /// Monday, whose deliveries cleared the counts and came whole.
        /// </summary>
        public bool Mixed(int day, int hour) => !Apart && Days.Count > 0 && (Rests <= 0 || day < Rests || (day == Rests && hour < DeliveryDayRules.DeliveryHour));

        /// <summary>The week of an order that comes in parts; null where none is counted.</summary>
        public PartWeek Week(string place, string seller)
        {
            for (int i = 0; i < Weeks.Count; i++)
            {
                if (Weeks[i].Place == place && Weeks[i].Seller == seller)
                {
                    return Weeks[i];
                }
            }
            return null;
        }

        /// <summary>The week of an order for a part of the week that began on a Monday. <paramref name="turned"/>: that part is the week's first, so the one before is over.</summary>
        public PartWeek WeekFrom(string place, string seller, int monday, out bool turned)
        {
            PartWeek w = Week(place, seller);
            if (w == null)
            {
                w = new PartWeek { Place = place, Seller = seller };
                Weeks.Add(w);
            }
            turned = w.Monday < monday;
            if (turned)
            {
                w.Turn(monday);
            }
            return w;
        }

        /// <summary>Pieces the parts of an order have brought of a product in the week that began on a Monday; 0 where nothing is counted for that week.</summary>
        public int CameIn(string place, string seller, string item, int monday)
        {
            PartWeek w = Week(place, seller);
            return w != null && w.Monday == monday ? w.Came(item) : 0;
        }

        /// <summary>What an importer's other orders took of a product's limit in the week that began on a Monday.</summary>
        public int TakenOf(string importer, string item, int monday)
        {
            for (int i = 0; i < Taken.Count; i++)
            {
                if (Taken[i].Monday == monday && Taken[i].Item == item && Taken[i].Importer == importer)
                {
                    return Taken[i].Pieces;
                }
            }
            return 0;
        }

        /// <summary>Notes it, on that Monday, over the note of any week before.</summary>
        public void Take(string importer, string item, int monday, int pieces)
        {
            for (int i = Taken.Count - 1; i >= 0; i--)
            {
                if (Taken[i].Item == item && Taken[i].Importer == importer)
                {
                    Taken.RemoveAt(i);
                }
            }
            if (pieces > 0 && !string.IsNullOrEmpty(importer) && !string.IsNullOrEmpty(item))
            {
                Taken.Add(new ImportTaken { Importer = importer, Item = item, Monday = monday, Pieces = pieces });
            }
        }

        /// <summary>
        /// Whether a place's record of days is done with: the game's own Monday alone is in force again with nothing waiting, and no delivery put off there is still to
        /// come (the parts it was due are worked out from the days that were in force on each of them).
        /// </summary>
        public bool Done(string key, DayPlan plan, int day) => DeliveryDayRules.Settled(plan, day) && !DeliveryDayRules.Awaited(Late, key);

        /// <summary>
        /// The notes of orders on a day of their own that are done with go: delivered, their hour behind, or of no delivery any more. So does the week of an order
        /// that has brought no part in all the week since, and what was taken of an importer's limit in a week that is over.
        /// </summary>
        public void TidyLate(int day, int hour)
        {
            for (int i = Late.Count - 1; i >= 0; i--)
            {
                if (DeliveryDayRules.Over(Late[i], day, hour))
                {
                    Late.RemoveAt(i);
                }
            }
            for (int i = Weeks.Count - 1; i >= 0; i--)
            {
                if (Weeks[i].Monday + 14 <= day)
                {
                    Weeks.RemoveAt(i);
                }
            }
            for (int i = Taken.Count - 1; i >= 0; i--)
            {
                if (Taken[i].Monday + 7 < day)   // (a Sunday's part a stopped hour missed is still brought on the Monday)
                {
                    Taken.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// The days stand off the orders from now on: the game's own Monday brings each week whole again, from the first one whose delivery is still to come. The choices
        /// stay for when the days are taken up again. False when there is no choice of days, or they stand off already.
        /// </summary>
        public bool Rest(int day, int hour)
        {
            if (Rests > 0 || Days.Count == 0)
            {
                return false;
            }
            Late.RemoveAll(PutOff);   // a delivery put off until now is the game's own again; an order whose week has come stays noted, should the days be taken up again in it
            Rests = DeliveryDayRules.Next(DeliveryDayRules.Weekly, day, hour);
            return true;
        }

        private static readonly Predicate<LateOrder> PutOff = note => note.Day > note.Due;

        /// <summary>The days go on the orders again (<see cref="DeliveryDayRules.Resume"/>). Returns the choices that begin anew from the next Monday; -1 when the days did not stand off.</summary>
        public int Resume(int day, int hour)
        {
            if (Rests <= 0)
            {
                return -1;
            }
            int anew = 0;
            foreach (DayPlan plan in Days.Values)
            {
                anew += DeliveryDayRules.Resume(plan, Rests, day, hour) ? 1 : 0;
            }
            Rests = 0;
            return anew;
        }

        /// <summary>
        /// The game's moving company moved a business to another building (BusinessMoves), and its orders with it (BizManTransfer). Its delivery days go with them, the
        /// game's own Monday where it chose none, over any choice at the new place, as the game puts its other settings over those of a business it replaces: left
        /// behind, an order on a chosen day would bring its whole week there. The notes of its orders and the weeks their parts brought go too, over those of the
        /// business it replaced. A cold room is its building's and stays.
        /// The same move told again on its day changes nothing, and BusinessMoves tells each move once. Returns the records moved.
        /// </summary>
        public int Moved(string from, string to, int day)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return 0;
            }
            int n = 0;
            DayPlan own = Plan(from), there = Plan(to);
            if (own != null || (there != null && there.Came != day))
            {
                own = own ?? new DayPlan();   // Monday alone, kept till the orders at the new place are back on it (Done lets it go)
                own.Came = day;
                Days.Remove(from);
                Days[to] = own;
                n++;
            }
            for (int i = 0; i < Late.Count; i++)
            {
                if (Late[i].Place == from)
                {
                    Late[i].Place = to;
                    n++;
                }
            }
            for (int i = Weeks.Count - 1; i >= 0; i--)
            {
                if (Weeks[i].Place == to && Week(from, Weeks[i].Seller) != null)
                {
                    Weeks.RemoveAt(i);   // the same wholesaler's order of the business that was there
                }
            }
            for (int i = 0; i < Weeks.Count; i++)
            {
                if (Weeks[i].Place == from)
                {
                    Weeks[i].Place = to;
                    n++;
                }
            }
            return n;
        }
    }

    /// <summary>
    /// The cold store's line in the save: "v=1", then '^' and one record each, its fields split by '|': C a room (its place's key, size, 1 when frozen, the day
    /// built, the day last serviced, the day it works again, the last day told, the last day its day was looked at, the day it last failed), D a place's delivery days (its key, the
    /// mask chosen, the mask in force before it and the Monday the chosen one counts from, 0 when nothing waits; then, only where they are kept, the mask in force
    /// before that and the Monday it ended on), N the mark that the parts are counted apart from the game's counts (written with a choice of days; without it the save was
    /// made before version 1.0.54), L an order on a day of its own (its place's key, its wholesaler's, the first day a part is owed from and the day it comes now), W the
    /// week of an order that comes in parts (its place's key, its wholesaler's, the week's Monday, then each product that came and its pieces), T what an importer's other
    /// orders took of a product's limit (the importer's key, the product, the week's Monday, the pieces), O the Monday the game's own whole deliveries come from while
    /// the days stand off the orders. Records sorted by key, so a state always writes the same line. A save from before has no line: no rooms, and the game's own
    /// Monday. Game-free.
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
                if (plan.Since > 0)
                {
                    t.Append('|').Append(N(DeliveryDayRules.MaskFor(plan.Past))).Append('|').Append(N(plan.Since));
                }
            }
            if (s.Apart && s.Days.Count > 0)
            {
                t.Append("^N|1");
            }
            var late = new List<LateOrder>(s.Late);
            late.Sort(ByOrder);
            for (int i = 0; i < late.Count; i++)
            {
                if (late[i].Day >= late[i].Due && late[i].Due >= 1)   // a note of no delivery any more is not written
                {
                    t.Append("^L|").Append(TripStore.Escape(late[i].Place)).Append('|').Append(TripStore.Escape(late[i].Seller)).Append('|').Append(N(late[i].Due))
                        .Append('|').Append(N(late[i].Day));
                }
            }
            Parts(s, t);
            if (s.Rests > 0)
            {
                t.Append("^O|").Append(N(s.Rests));
            }
            return t.ToString();
        }

        // What came in parts and what was taken of the importers' limits.
        private static void Parts(ColdState s, StringBuilder t)
        {
            var weeks = new List<PartWeek>(s.Weeks);
            weeks.Sort(ByWeek);
            var items = new List<string>();
            for (int i = 0; i < weeks.Count; i++)
            {
                PartWeek w = weeks[i];
                t.Append("^W|").Append(TripStore.Escape(w.Place)).Append('|').Append(TripStore.Escape(w.Seller)).Append('|').Append(N(w.Monday));
                items.Clear();
                items.AddRange(w.Items);
                items.Sort(StringComparer.Ordinal);
                for (int k = 0; k < items.Count; k++)
                {
                    t.Append('|').Append(TripStore.Escape(items[k])).Append('|').Append(N(w.Came(items[k])));
                }
            }
            var taken = new List<ImportTaken>(s.Taken);
            taken.Sort(ByShare);
            for (int i = 0; i < taken.Count; i++)
            {
                t.Append("^T|").Append(TripStore.Escape(taken[i].Importer)).Append('|').Append(TripStore.Escape(taken[i].Item)).Append('|').Append(N(taken[i].Monday))
                    .Append('|').Append(N(taken[i].Pieces));
            }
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
                bool ok = c[0] == "C" ? RoomOf(c, s) : c[0] == "D" ? DaysOf(c, s) : c[0] == "L" ? LateOf(c, s) : c[0] == "W" ? WeekOf(c, s)
                    : c[0] == "T" ? TakenOf(c, s) : c[0] == "N" ? ApartOf(c, s) : c[0] == "O" && RestsOf(c, s);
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
            if ((c.Length != 5 && c.Length != 7) || !I(c[2], out int mask) || mask < 1 || mask > DeliveryDayRules.Every || !I(c[3], out int old) || old < 1 || old > DeliveryDayRules.Every
                || !I(c[4], out int from) || from < 0)
            {
                return false;
            }
            var plan = new DayPlan { Mask = mask, Old = old, From = from };
            if (c.Length == 7 && (!I(c[5], out plan.Past) || plan.Past < 1 || plan.Past > DeliveryDayRules.Every || !I(c[6], out plan.Since) || plan.Since < 1))
            {
                return false;
            }
            s.Days[TripStore.Unescape(c[1])] = plan;
            return true;
        }

        private static bool RestsOf(string[] c, ColdState s) => c.Length == 2 && I(c[1], out s.Rests) && s.Rests >= 1;

        private static bool LateOf(string[] c, ColdState s)
        {
            if (c.Length != 5 || c[1].Length == 0 || c[2].Length == 0 || !I(c[3], out int due) || due < 1 || !I(c[4], out int day) || day < due)
            {
                return false;
            }
            s.Late.Add(new LateOrder { Place = TripStore.Unescape(c[1]), Seller = TripStore.Unescape(c[2]), Due = due, Day = day });
            return true;
        }

        private static bool ApartOf(string[] c, ColdState s)
        {
            s.Apart = c.Length == 2 && c[1] == "1";
            return s.Apart;
        }

        private static bool WeekOf(string[] c, ColdState s)
        {
            if (c.Length < 4 || c.Length % 2 != 0 || c[1].Length == 0 || c[2].Length == 0 || !I(c[3], out int monday) || monday < 1)
            {
                return false;
            }
            var w = new PartWeek { Place = TripStore.Unescape(c[1]), Seller = TripStore.Unescape(c[2]), Monday = monday };
            for (int i = 4; i < c.Length; i += 2)
            {
                if (c[i].Length == 0 || !I(c[i + 1], out int n) || n < 1)
                {
                    return false;
                }
                w.Add(TripStore.Unescape(c[i]), n);
            }
            s.Weeks.Add(w);
            return true;
        }

        private static bool TakenOf(string[] c, ColdState s)
        {
            if (c.Length != 5 || c[1].Length == 0 || c[2].Length == 0 || !I(c[3], out int monday) || monday < 1 || !I(c[4], out int n) || n < 1)
            {
                return false;
            }
            s.Taken.Add(new ImportTaken { Importer = TripStore.Unescape(c[1]), Item = TripStore.Unescape(c[2]), Monday = monday, Pieces = n });
            return true;
        }

        private static readonly Comparison<PartWeek> ByWeek = (a, b) =>
        {
            int by = string.CompareOrdinal(a.Place, b.Place);
            return by != 0 ? by : string.CompareOrdinal(a.Seller, b.Seller);
        };

        private static readonly Comparison<ImportTaken> ByShare = (a, b) =>
        {
            int by = string.CompareOrdinal(a.Importer, b.Importer);
            return by != 0 ? by : string.CompareOrdinal(a.Item, b.Item);
        };

        private static readonly Comparison<LateOrder> ByOrder = (a, b) =>
        {
            int by = string.CompareOrdinal(a.Place, b.Place);
            return by != 0 ? by : string.CompareOrdinal(a.Seller, b.Seller);
        };

        private static string N(int v) => v.ToString(Inv);

        private static bool I(string s, out int v) => int.TryParse(s, NumberStyles.Integer, Inv, out v);
    }
}
