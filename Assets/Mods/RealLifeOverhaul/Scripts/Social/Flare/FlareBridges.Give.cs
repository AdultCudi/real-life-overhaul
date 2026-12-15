using System;

namespace RealLifeOverhaul.Flare
{
    /// <summary>What a giveaway on Flare asks of the rest of the mod (Wiring/Wiring.WealthFlareLinks); without one it never runs: no prize can be paid.</summary>
    public static partial class FlareBridges
    {
        /// <summary>Whole money the wallet must keep for the investors of the player's firms: only the cash over it can be given away. Default: none kept.</summary>
        public static Func<long> Reserved;

        /// <summary>
        /// A rival tycoon gives a pool away: their index in the rivals' catalogue and the pool; what really left their worth (less than asked, or nothing, if they cannot spare it).
        /// Default: nothing.
        /// </summary>
        public static Func<int, long, long> TycoonPay;

        /// <summary>A giveaway so big it is talked about as showing off: the press it gets, in tenths of a point. Default: nothing.</summary>
        public static Action<int> Press;

        /// <summary>A friend of the player's (their number in the social life) won a prize: their number, the prize and a variant of their text; true if the text went. Default: nothing.</summary>
        public static Func<int, long, int, bool> FriendWon;

        private static void ResetGive()
        {
            Reserved = null;
            TycoonPay = null;
            Press = null;
            FriendWon = null;
        }
    }
}
