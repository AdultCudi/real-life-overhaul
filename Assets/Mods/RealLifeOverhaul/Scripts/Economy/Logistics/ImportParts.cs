using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What an importer's other orders (a target, a one-off or an urgent order, a place on Mondays alone) have taken of a product's weekly limit in the week that began on
    /// a Monday: the game clears its own count at the end of that Monday's deliveries, and the parts of Tuesday to Sunday are still to come out of the same week's limit.
    /// </summary>
    public sealed class ImportTaken
    {
        public string Importer, Item;
        public int Monday, Pieces;
    }

    /// <summary>A product's line of an importer's order as the hold of a delivery hour reads it, and what it is held to. Game-free.</summary>
    public sealed class ImportLine
    {
        public string Importer, Item;
        public int Amount;     // the amount set on it
        public int Day;        // the day it is read on: today, or the day an order brought late was due
        public int Mask;       // the days in force at its place on that day, Monday alone where none is chosen
        public bool Regular;   // of a repeating order set as an amount: that amount is the week's
        public bool Due;       // its order comes now
        public bool Urgent;    // ...as an urgent one
        public bool Come;      // the week's parts have come already, with an urgent order
        public int Owed;       // the parts of days before that are still to come, with an urgent order that passed them over
        public int Arrived;    // pieces the week's parts have brought so far
        public bool Chosen;    // its order goes to a place with chosen days too, so it also comes on days that are not this place's
        public bool Target;    // of an order set to a target, which tops its place up to the amount
        public int Lacks;      // ...by so many pieces now (read only where its product has a share)

        /// <summary>Whether its amount comes in parts on the day.</summary>
        public bool InParts => Regular && (DeliveryDayRules.InParts(Mask) || Owed > 0);

        public int Brings;     // worked out: the pieces it is held to, -1 for what the game makes of it
        public bool Parts;     // worked out: they are of the week's own amount, which comes in parts
    }

    /// <summary>One product of one importer that comes in parts to a place of the player's: its weekly limit, and who has what of it.</summary>
    public sealed class ImportShare
    {
        public string Importer, Item;
        public int Most;       // the importer's limit of the week for the product, the lower one in a shortage; int.MaxValue for none
        public int Count;      // what its other orders brought since the Monday before, in the game's own count
        public int Taken;      // what of this week's limit is gone to other orders: on the Monday itself the count, after it what was noted then (ImportTaken)
        public int Others;     // worked out on a Monday: what the orders that do not come in parts take of the limit that day
        public long Wants;     // worked out on a Monday: the pieces asked of the week's limit in all
        public bool Short;     // worked out: the limit cut an order that does not come in parts
        public int Off;        // the day's parts, taken off the count for the delivery
        public bool Reached;   // its orders were delivered, or would have been
        public int Came;       // what their parts brought
        internal int Left, Room;
    }

    /// <summary>
    /// How an importer's weekly limit is shared while some of its orders come in parts. The game holds an importer's deliveries of a product to the limit less its own count
    /// of them (ImportPartnership.DoDeliveries), clears the count after the Monday's, and lets nobody type an amount above what the count leaves. Parts left in that
    /// count would cut the next Monday's whole order and the amount a player types in the middle of a week, and parts simply left out of it would come on top of the limit. So a
    /// week's order in parts is what the Monday's whole delivery would have been: on the Monday each order takes its share in the list's own order, the parts are
    /// split from that share, and what the others took is noted until the Sunday. Any other order of the days after goes by the game's count, which the parts are not
    /// in, as after a whole order's Monday. Game-free; checked offline against the game's own deliveries (EconomyCheck, LogisticsChecks.Parts.cs).
    /// </summary>
    public static class ImportParts
    {
        /// <summary>The share of a product of an importer; null where it comes in parts nowhere, and its orders are the game's own.</summary>
        public static ImportShare Of(List<ImportShare> shares, string importer, string item)
        {
            for (int i = 0; i < shares.Count; i++)
            {
                if (shares[i].Item == item && shares[i].Importer == importer)
                {
                    return shares[i];
                }
            }
            return null;
        }

        /// <summary>The products that come in parts, one share each, from the first <paramref name="count"/> lines.</summary>
        public static void Find(List<ImportLine> lines, int count, List<ImportShare> shares)
        {
            shares.Clear();
            for (int i = 0; i < count; i++)
            {
                ImportLine l = lines[i];
                if (l.InParts && Of(shares, l.Importer, l.Item) == null)
                {
                    shares.Add(new ImportShare { Importer = l.Importer, Item = l.Item, Most = int.MaxValue });
                }
            }
        }

        /// <summary>
        /// What each line brings, in the list's order. A week's amount in parts takes its share of the limit whether its order comes now or not, and brings the day's
        /// part of it, or with an urgent order all that the week still has to come; where the share is less than the amount, no more than it still has. Every other order of
        /// such a product takes its whole amount out of what is left: in the Monday's own pass (<paramref name="monday"/>) of the week's limit, on another day of what the
        /// game's count leaves. A line whose order comes now for another place's day brings nothing.
        /// </summary>
        public static void Hold(List<ImportLine> lines, int count, List<ImportShare> shares, bool monday)
        {
            for (int i = 0; i < shares.Count; i++)
            {
                ImportShare s = shares[i];
                s.Left = Math.Max(0, s.Most - s.Taken);
                s.Room = Math.Max(0, s.Most - s.Count);
                s.Others = 0;
                s.Wants = 0;
                s.Short = false;
            }
            for (int i = 0; i < count; i++)
            {
                ImportLine l = lines[i];
                ImportShare s = Of(shares, l.Importer, l.Item);
                l.Brings = -1;
                l.Parts = false;
                if (s != null && l.InParts)
                {
                    int week = Take(ref s.Left, l.Amount);
                    s.Wants += l.Amount;
                    if (l.Due && DeliveryDayRules.KindOf(true, l.Urgent, l.Come, l.Owed > 0, l.Mask, l.Day) != OrderKind.Whole)
                    {
                        int brings = l.Owed + (l.Urgent ? DeliveryDayRules.Rest(week, l.Mask, l.Day) : DeliveryDayRules.Part(week, l.Mask, l.Day));
                        l.Parts = true;
                        l.Brings = week < l.Amount ? Math.Min(brings, Math.Max(0, week - l.Arrived)) : brings;
                        continue;
                    }
                }
                if (!l.Due)
                {
                    continue;
                }
                if (l.Chosen && !DeliveryDayRules.On(l.Mask, l.Day))
                {
                    l.Brings = 0;
                    continue;
                }
                if (s == null)
                {
                    continue;
                }
                int want = l.Target ? Math.Max(0, l.Lacks) : l.Amount, gets = monday ? Take(ref s.Left, want) : Take(ref s.Room, want);
                if (monday)
                {
                    s.Others += gets;
                    s.Wants += want;
                }
                if (gets < want)
                {
                    l.Brings = gets;
                    s.Short = true;
                }
            }
        }

        private static int Take(ref int left, int want)
        {
            int gets = Math.Max(0, Math.Min(want, left));
            left -= gets;
            return gets;
        }

        /// <summary>
        /// The amount to write on a line for the delivery, so that the game brings what it is held to: the pieces themselves, or for a target that the limit holds
        /// short of its amount the amount less the pieces it goes without.
        /// </summary>
        public static int Written(ImportLine l) => l.Target && l.Brings > 0 ? Math.Max(0, l.Amount - l.Lacks + l.Brings) : l.Brings;

        /// <summary>
        /// Pieces a line's delivery brought, from its count of the week before it and its two counts after. <paramref name="turns"/>: the Monday's turn came with the
        /// delivery, which counts them to the week before.
        /// </summary>
        public static int Came(int weekThen, int week, int last, bool turns) => week > weekThen ? week - weekThen : turns ? Math.Max(0, last - weekThen) : 0;

        /// <summary>Pieces the orders of a Monday bring of a product in the week, with the limit as it is once that Monday's shortages are known.</summary>
        public static int Week(ImportShare s, int most) => (int)Math.Min(Math.Min(s.Wants, int.MaxValue), Math.Max(0, most - s.Count));

        /// <summary>
        /// Whether the importer tells the player that its weekly limit was reached, as it does when it cuts a delivery itself: on a Monday for the orders of the whole week, with the limit
        /// as it is once that Monday's shortages are known, on another day for an order held to what the limit had left.
        /// </summary>
        public static bool Tells(ImportShare s, int most, bool monday) => s.Reached && (monday ? s.Wants > Week(s, most) : s.Short);

        /// <summary>The game's own measure of a large purchase, which may bring a shortage the week after (ImportPartnership.IsLargePurchase).</summary>
        public static bool Large(int pieces, int most, int percent) => most > 0 && (float)pieces / most >= percent / 100f;

        /// <summary>
        /// The importer's count after a delivery: the parts of the day were taken off it before (<paramref name="off"/>), so none of them was cut by it, and now what
        /// they brought comes off as well: it is the other orders' again.
        /// </summary>
        public static int CountAfter(int count, int off, int came) => count + off - Math.Max(0, came);
    }
}
