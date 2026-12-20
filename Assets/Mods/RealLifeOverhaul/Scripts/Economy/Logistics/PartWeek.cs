using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What the parts of one order brought in a week, Monday to Sunday, by product. The game's own count of a wholesale order's week
    /// (DeliveryContractItem.amountOrderedThisWeek) is what its weekly limit goes by, and a whole order's delivery is never left in it: the Monday's pass counts
    /// it to the week before at once. So the parts are taken out of that count after each delivery and kept here (<see cref="Settle"/>). The limit then has the
    /// room a whole order leaves it, "ordered last week" is the whole of last week, the mod's managers know what came, and a shortage that begins in the middle of a week
    /// holds that week to its lower amount. An importer's are kept for the last of these alone (<see cref="ImportParts"/>). Saved by <see cref="ColdStore"/>. Game-free.
    /// </summary>
    public sealed class PartWeek
    {
        public string Place, Seller;   // the order as LateOrder names it: its place's key (an importer's: the order's own id) and its seller's
        public int Monday;             // the first day of the week counted

        private Dictionary<string, int> _came = new Dictionary<string, int>(StringComparer.Ordinal);     // pieces by product
        private Dictionary<string, int> _before = new Dictionary<string, int>(StringComparer.Ordinal);   // ...of the week before, read only as a week begins (not saved)
        private bool _known;                                                                             // the week before was counted here too

        public Dictionary<string, int>.KeyCollection Items => _came.Keys;

        /// <summary>Pieces of a product the week's parts have brought so far.</summary>
        public int Came(string item) => item != null && _came.TryGetValue(item, out int n) ? n : 0;

        public void Add(string item, int pieces)
        {
            if (!string.IsNullOrEmpty(item) && pieces > 0)
            {
                _came[item] = Came(item) + pieces;
            }
        }

        /// <summary>Another week begins: what came until now is the week before's, where that is the week just past.</summary>
        public void Turn(int monday)
        {
            _known = Monday == monday - 7;
            Dictionary<string, int> old = _before;
            _before = _came;
            _came = old;
            _came.Clear();
            Monday = monday;
        }

        /// <summary>
        /// A line's two counts put right after one of its parts. For the delivery "last week" stood at nothing, so the two counts now hold the week's count from
        /// before it and what came, whichever of the game's own turn of the week (a Monday's) and the hour watch moved it from one to the other. What came goes on
        /// this record, and this week's count is again what other orders brought, nothing once the Monday's turn has come over it. Last week's is the figure it was,
        /// or with the first part of a week (<paramref name="first"/>) the whole of the week before: its parts, and what other orders brought in it, which is the
        /// week's count where the turn comes with this delivery (<paramref name="turns"/>) and last week's where it came before. Returns the pieces that came.
        /// </summary>
        public int Settle(string item, bool first, bool turns, int weekThen, int lastThen, ref int week, ref int last)
        {
            int came = Math.Max(0, week + last - weekThen), before = _known && item != null && _before.TryGetValue(item, out int n) ? n : 0;
            last = !first ? lastThen : turns ? (_known ? before : lastThen) + weekThen : before + lastThen;
            week = Math.Min(week, weekThen);
            Add(item, came);
            return came;
        }
    }
}
