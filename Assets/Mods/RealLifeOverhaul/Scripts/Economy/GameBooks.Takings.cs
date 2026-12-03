using System.Collections.Generic;
using Entities;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// What a business took on a day through the mod's own lines (its offices' contracts and products, a bank's income, a dealership's cars, the city's takings), by kind.
    /// The game's statement holds these in its total sales but lists no goods for them, so a page that shows where the money came from has to ask for them here. The walk
    /// is the one <see cref="Refresh"/> counts the takings by, over the day's transactions the game keeps once a day (<see cref="Day"/>). Read when a page is made, never per frame.
    /// </summary>
    public static partial class GameBooks
    {
        private static readonly Dictionary<string, float> TakingsByKind = new Dictionary<string, float>(8, System.StringComparer.Ordinal);

        /// <summary>
        /// The takings of the business at <paramref name="at"/> on <paramref name="day"/>, by the transaction's key, into the two lists (cleared first): the keys and the net sums,
        /// the largest first. Only kinds that netted some money in are listed, and the game's own till (its sales of goods) is not, the statement lists those itself.
        /// </summary>
        public static void OwnTakings(int day, Address at, List<string> keys, List<float> amounts)
        {
            keys.Clear();
            amounts.Clear();
            if (ReferenceEquals(at, null) || SaveGameManager.Current == null)
            {
                return;
            }
            TakingsByKind.Clear();
            ReadDealers();
            List<Transaction> ofDay = Day(day);
            for (int n = 0; n < ofDay.Count; n++)
            {
                Transaction t = ofDay[n];
                if (t == null || ReferenceEquals(t.address, null) || t.address != at || t.transactionType == null || !IsOwnTakings(t))
                {
                    continue;
                }
                TakingsByKind.TryGetValue(t.transactionType, out float sum);
                TakingsByKind[t.transactionType] = sum + t.amount;
            }
            foreach (KeyValuePair<string, float> kind in TakingsByKind)
            {
                if (kind.Value <= 0.5f)
                {
                    continue;
                }
                int place = keys.Count;
                while (place > 0 && amounts[place - 1] < kind.Value)
                {
                    place--;
                }
                keys.Insert(place, kind.Key);
                amounts.Insert(place, kind.Value);
            }
        }

        // True for a transaction at a business that Refresh counts among its takings beyond the game's own till: the mod's takings lines, the city's, an online shop's and its refunds,
        // an agency's commission, and a dealership's cars sold.
        private static bool IsOwnTakings(Transaction t)
        {
            string type = t.transactionType;
            if (Dealers.Count > 0 && EmpireMotors.LineOf(t, Dealers.Count) != DealerLine.None)
            {
                return EmpireMotors.LineOf(t, Dealers.Count) == DealerLine.Takings;
            }
            if (OwnDealers.Count > 0 && OwnDealers.Contains(t.address) && Dealership.DealerLines.Of(type) != DealerLine.None)
            {
                return Dealership.DealerLines.Of(type) == DealerLine.Takings;
            }
            if (type == CityGame.TakingsKey || type == OnlineGame.TakingsKey || type == OnlineGame.RefundsKey || type == EstateGame.CommissionKey)
            {
                return true;
            }
            if (!Ours(t))
            {
                return false;
            }
            System.Func<string, bool> takings = EconomyBridges.Takings;
            return BizLines.Of(type) == BizLine.Takings || (takings != null && takings(type));
        }
    }
}
