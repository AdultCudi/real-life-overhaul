using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Goods
{
    // Game-free: EconomyCheck compiles this file as it is.

    /// <summary>
    /// What a save's step did to the game's lists, in order, so that it is undone exactly once the file is written: an entry taken
    /// out of a list goes back where it was, a name changed is the name it was, a name taken out of a set is in it again. The
    /// steps are undone last first, so each place is the place it was taken from. The same objects go back, not copies: whatever
    /// holds one of them holds it still.
    /// </summary>
    public sealed class GoodsJournal
    {
        private struct Step
        {
            public IList List;
            public int Index;
            public object Item;
            public Action<object, string> Set;
            public ICollection<string> Bag;
            public string Was;
        }

        private readonly List<Step> _steps = new List<Step>(256);

        /// <summary>Steps waiting to be undone.</summary>
        public int Count => _steps.Count;

        /// <summary>Takes the entry at <paramref name="index"/> out of the list, remembered. Returns it.</summary>
        public object Take(IList list, int index)
        {
            object item = list[index];
            list.RemoveAt(index);
            _steps.Add(new Step { List = list, Index = index, Item = item });
            return item;
        }

        /// <summary>Gives <paramref name="target"/> the name <paramref name="now"/> through <paramref name="set"/>, the name it had remembered.</summary>
        public void Rename(object target, Action<object, string> set, string was, string now)
        {
            set(target, now);
            _steps.Add(new Step { Item = target, Set = set, Was = was });
        }

        /// <summary>Takes a name out of a set of names, remembered. False (and nothing remembered) when it was not in it.</summary>
        public bool Drop(ICollection<string> bag, string name)
        {
            if (bag == null || !bag.Remove(name))
            {
                return false;
            }
            _steps.Add(new Step { Bag = bag, Was = name });
            return true;
        }

        /// <summary>Everything undone, last first. A step that cannot be undone is passed over and counted. Returns how many could not.</summary>
        public int PutBack()
        {
            int failed = 0;
            for (int i = _steps.Count - 1; i >= 0; i--)
            {
                Step s = _steps[i];
                try
                {
                    if (s.List != null)
                    {
                        s.List.Insert(Math.Min(s.Index, s.List.Count), s.Item);
                    }
                    else if (s.Bag != null)
                    {
                        s.Bag.Add(s.Was);
                    }
                    else
                    {
                        s.Set(s.Item, s.Was);
                    }
                }
                catch (Exception)
                {
                    failed++;
                }
            }
            _steps.Clear();
            return failed;
        }
    }

    /// <summary>What a row of the goods' save line is about. The order is the order of the line's letters and never changes.</summary>
    public enum GoodsRowKind
    {
        Offered = 0,      // A  a place's list of what it offers: the goods taken out of it
        Prices = 1,       // P  a place's prices: the goods' taken out
        Kept = 2,         // K  a place's kept prices (the ones a pricing manager's plan put aside): the goods' taken out
        History = 3,      // S  a day of a place's sales: the goods' lines taken out, and kept whole beside the market's entries
        Orders = 4,       // U  a place's orders of the day, not yet booked: the goods' entries written under the game's goods' names
        Hands = 5,        // H  what the player carries, written under a game's good's name
        Exports = 6,      // X  a place's exports of the day, not yet booked: the goods' written under the game's goods' names
        Sales = 7,        // F  a day's income statement of a place: the goods' sales lines taken out, kept whole
        Costs = 8,        // R  the same statement's lines of what the goods cost, taken out, kept whole
        Targets = 9,      // L  a logistics plan's destination: its stock targets of goods taken out
        Manual = 10,      // M  a pricing plan's goods priced by hand: taken out of its set
        Originals = 11,   // O  a pricing plan's prices from before it, of goods: taken out, kept whole
        Bags = 12         // B  what a shopping bag holds that lies on a shelf, in a vehicle or in what the player carries, written under the game's goods' names
    }

    /// <summary>One good in a row: where it was in its list, and what else its kind of row keeps of it.</summary>
    public struct GoodsCell
    {
        public int Index;     // its place in the list as the list was before the save's step (an order's place, for an order's entry; a bag's, for what it holds)
        public int Entry;     // an order's entry within its order; a thing's place in its bag; a kept object's place among the objects kept whole; a stock target's amount; 0 elsewhere
        public string Id;     // the good's id ("rosered")
        public float Price;   // a price row's price; 0 elsewhere
    }

    /// <summary>A row of the goods' save line: whose list it is (a place by street and number, or a plan by its id), which list, and the goods in it.</summary>
    public sealed class GoodsRow
    {
        public GoodsRowKind Kind;
        public string Street = string.Empty;   // a place's street; a plan's id; empty for bags that lie in no place
        public int Number;                     // a place's number; a logistics destination's number; for bags in no place, what they lie in (GoodsLine.InVehicle and on)
        public int Day;                        // the day of a history or statement row; 0 elsewhere
        public string Extra = string.Empty;    // a logistics destination's street; the id of the shelf or vehicle a bag lies in; empty elsewhere
        public readonly List<GoodsCell> Cells = new List<GoodsCell>(4);
    }

    /// <summary>
    /// The goods' save line (reallife:goods) to text and back. The file a save writes names none of the goods where the game
    /// without the mod would trip over an unknown name; this line holds what was taken out or renamed, by owner, list and index,
    /// so that the next load with the mod puts it back. Version 1, a row a line:
    ///
    ///     1|day                                         the save's day
    ///     A|street|number|index:id,...                  goods taken out of a place's offered list
    ///     P|street|number|index:id:price,...            goods' prices taken out of a place's prices; K the same for its kept prices
    ///     S|street|number|day|index:slot:id,...         a day's sales lines of goods taken out; slot is the line's place among the kept objects
    ///     U|street|number|order:entry:id,...            the day's order entries of goods, written under the game's goods' names
    ///     X|street|number|index:id,...                  the day's exports of goods, written under the game's goods' names
    ///     F|street|number|day|index:slot:id,...         a day's statement: the goods' sales lines taken out; R the same for its costs
    ///     L|plan|number|street|index:amount:id,...      a logistics plan's destination (its number and street): stock targets of goods
    ///     M|plan|0|0:id,...                             a pricing plan: goods priced by hand
    ///     O|plan|0|index:slot:id,...                    a pricing plan: goods' prices from before it, kept whole
    ///     H|id                                          the good the player carries, written under a game's good's name
    ///     B|street|number|holder|bag:thing:id,...       the goods in the bags that lie on a piece of a place (its id), written under the game's goods' names;
    ///                                                   with no street in a vehicle (1), in a private driver's (2) or in what the player carries (3)
    ///
    /// A row or a cell a reader does not know is passed over; a later version may add rows and nothing here changes meaning.
    /// </summary>
    public static class GoodsLine
    {
        public const int Version = 1;
        public const string Key = "reallife:goods";              // the rows above
        public const string MarketKey = "reallife:goods_market"; // the objects kept whole (market entries and events, sales lines, prices), in the game's own serializer
        private const string Letters = "APKSUHXFRLMOB";

        public const int InVehicle = 1, InDriversVehicle = 2, InHands = 3;   // what a row of bags without a street lies in: its number in the file, never changed

        /// <summary>True for a row that carries a day after its place.</summary>
        public static bool Dated(GoodsRowKind kind)
        {
            return kind == GoodsRowKind.History || kind == GoodsRowKind.Sales || kind == GoodsRowKind.Costs;
        }

        /// <summary>True for a row whose cells have a number between the index and the id: an order's entry, a place in a bag, a kept object's place, an amount.</summary>
        public static bool Paired(GoodsRowKind kind)
        {
            return Dated(kind) || kind == GoodsRowKind.Orders || kind == GoodsRowKind.Targets || kind == GoodsRowKind.Originals || kind == GoodsRowKind.Bags;
        }

        /// <summary>True for a row that names something more after its number: a logistics destination's street, what a bag lies in.</summary>
        public static bool Named(GoodsRowKind kind)
        {
            return kind == GoodsRowKind.Targets || kind == GoodsRowKind.Bags;
        }

        /// <summary>True for a row whose cells end in a price.</summary>
        public static bool Priced(GoodsRowKind kind)
        {
            return kind == GoodsRowKind.Prices || kind == GoodsRowKind.Kept;
        }

        public static string Write(int day, IReadOnlyList<GoodsRow> rows)
        {
            var text = new StringBuilder(64 + rows.Count * 48);
            text.Append(Version.ToString(CultureInfo.InvariantCulture)).Append('|').Append(day.ToString(CultureInfo.InvariantCulture));
            for (int r = 0; r < rows.Count; r++)
            {
                GoodsRow row = rows[r];
                if (row == null || (int)row.Kind < 0 || (int)row.Kind >= Letters.Length || (row.Cells.Count == 0 && row.Kind != GoodsRowKind.Hands))
                {
                    continue;
                }
                text.Append('\n').Append(Letters[(int)row.Kind]);
                if (row.Kind == GoodsRowKind.Hands)
                {
                    text.Append('|').Append(row.Cells.Count > 0 ? row.Cells[0].Id : string.Empty);
                    continue;
                }
                text.Append('|').Append(Escape(row.Street)).Append('|').Append(row.Number.ToString(CultureInfo.InvariantCulture)).Append('|');
                if (Dated(row.Kind))
                {
                    text.Append(row.Day.ToString(CultureInfo.InvariantCulture)).Append('|');
                }
                else if (Named(row.Kind))
                {
                    text.Append(Escape(row.Extra)).Append('|');
                }
                bool paired = Paired(row.Kind), priced = Priced(row.Kind);
                for (int c = 0; c < row.Cells.Count; c++)
                {
                    GoodsCell cell = row.Cells[c];
                    if (c > 0)
                    {
                        text.Append(',');
                    }
                    text.Append(cell.Index.ToString(CultureInfo.InvariantCulture)).Append(':');
                    if (paired)
                    {
                        text.Append(cell.Entry.ToString(CultureInfo.InvariantCulture)).Append(':');
                    }
                    text.Append(cell.Id);
                    if (priced)
                    {
                        text.Append(':').Append(cell.Price.ToString("R", CultureInfo.InvariantCulture));
                    }
                }
            }
            return text.ToString();
        }

        /// <summary>The rows of a line and the day it was written on; false (and nothing) for no line or one that is not a line of these.</summary>
        public static bool Read(string text, out int day, List<GoodsRow> rows)
        {
            day = 0;
            rows.Clear();
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            string[] lines = text.Split('\n');
            string[] head = lines[0].Split('|');
            if (head.Length < 2 || !int.TryParse(head[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int version) || version < 1
                || !int.TryParse(head[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out day))
            {
                day = 0;
                return false;
            }
            for (int l = 1; l < lines.Length; l++)
            {
                GoodsRow row = Row(lines[l]);
                if (row != null)
                {
                    rows.Add(row);
                }
            }
            return true;
        }

        private static GoodsRow Row(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return null;
            }
            int kind = Letters.IndexOf(line[0]);
            string[] parts = line.Split('|');
            if (kind < 0 || parts.Length < 2 || parts[0].Length != 1)
            {
                return null;
            }
            var row = new GoodsRow { Kind = (GoodsRowKind)kind };
            if (row.Kind == GoodsRowKind.Hands)
            {
                if (parts[1].Length == 0)
                {
                    return null;
                }
                row.Cells.Add(new GoodsCell { Id = parts[1] });
                return row;
            }
            bool dated = Dated(row.Kind), extra = Named(row.Kind);
            int cellsAt = dated || extra ? 4 : 3;
            if (parts.Length <= cellsAt || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out row.Number))
            {
                return null;
            }
            row.Street = Unescape(parts[1]);
            if (dated && !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out row.Day))
            {
                return null;
            }
            if (extra)
            {
                row.Extra = Unescape(parts[3]);
            }
            string[] cells = parts[cellsAt].Split(',');
            bool priced = Priced(row.Kind), paired = Paired(row.Kind);
            int needs = priced || paired ? 3 : 2;
            for (int c = 0; c < cells.Length; c++)
            {
                string[] f = cells[c].Split(':');
                var cell = new GoodsCell();
                if (f.Length < needs || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out cell.Index) || cell.Index < 0)
                {
                    continue;
                }
                if (paired && (!int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out cell.Entry) || cell.Entry < 0))
                {
                    continue;
                }
                cell.Id = f[paired ? 2 : 1];
                if (priced && (!float.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out cell.Price) || float.IsNaN(cell.Price) || float.IsInfinity(cell.Price)))
                {
                    continue;
                }
                if (cell.Id.Length > 0)
                {
                    row.Cells.Add(cell);
                }
            }
            return row.Cells.Count > 0 ? row : null;
        }

        // A street's name or a plan's id with the line's own marks written out, so no name can break a row.
        private static string Escape(string street)
        {
            if (string.IsNullOrEmpty(street))
            {
                return string.Empty;
            }
            if (street.IndexOf('%') < 0 && street.IndexOf('|') < 0 && street.IndexOf('\n') < 0 && street.IndexOf('\r') < 0)
            {
                return street;
            }
            return street.Replace("%", "%25").Replace("|", "%7C").Replace("\n", "%0A").Replace("\r", "%0D");
        }

        private static string Unescape(string text)
        {
            return text.IndexOf('%') < 0 ? text : text.Replace("%0D", "\r").Replace("%0A", "\n").Replace("%7C", "|").Replace("%25", "%");
        }

        /// <summary>Where an entry taken from <paramref name="index"/> goes back in a list of <paramref name="count"/> now: its own place, or the end of a shorter list.</summary>
        public static int Place(int index, int count)
        {
            return index < 0 ? count : Math.Min(index, count);
        }
    }
}
