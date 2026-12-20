using System;
using Helpers;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A rival shop's day in the city's books: the last entry of BuildingRegistration.dailyIncomes, which its rival's income, what
    /// the shop is worth and when it closes are read from. It is made in parts after midnight. The game values the rivals' shops,
    /// ten a frame; the goods add what the shops that offer them earned with them (Scripts/Goods); then the suppliers and the
    /// deliveries take the day's costs off it. Whoever takes or adds last asks here first, so that the day it reads is whole.
    /// COST: two counts read and one question, asked once a second while a pass waits.
    /// </summary>
    public static class RivalBooks
    {
        /// <summary>True while something of the mod's still has a part to add to the day. Filled in by Wiring/Wiring.GoodsLinks.cs; by default nothing has.</summary>
        public static Func<bool> Owed;

        /// <summary>The game is still valuing the city's shops for the day.</summary>
        public static bool Valuing => CompetitionHelper.AreRecalculationsPending();

        /// <summary>The day is still being written: it is not to be read, nor costs taken off it, yet.</summary>
        public static bool Open => Valuing || (Owed != null && Owed());
    }
}
