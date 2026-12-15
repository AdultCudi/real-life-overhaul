using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// What wealth asks of the other features, filled in by Wiring/Wiring.WealthLinks and left empty (the default answer) while a feature is off. Every answer is read on a press or an
    /// hour's look, never per frame.
    /// </summary>
    public static class WealthBridges
    {
        /// <summary>Whole money the wallet must keep for the investors of the player's firms (Tech's firm account): only the cash over it can be spent here. Null: none.</summary>
        public static Func<long> Reserved;

        /// <summary>Whether a night the player had while taken can have somebody who knows of it (Love's option for nights, and not a Going Public session). Null: no.</summary>
        public static Func<bool> NightsOn;

        /// <summary>How well the city knows the player, 0 to 100 (Standing's recognition); -1 or null while it is off.</summary>
        public static Func<int> Recognition;

        /// <summary>A person's talk: points of business standing lost (Standing's private scandal), and per mille of Flare's followers lost and gained.</summary>
        public static Action<int> Dent;
        public static Action<int, int> Gossip;

        /// <summary>The person who knows of the night of that day tells it (Love): its chance of the partner hearing, the friend's text and a scandal.</summary>
        public static Action<int, int> Gossiped;

        /// <summary>A rival tycoon's worth, or -1 while they are not forward; what they pay for a secret (what really left them); their name. Null: nothing.</summary>
        public static Func<int, long> RivalWorth;
        public static Func<int, long, long> RivalPay;
        public static Func<int, string> RivalName;

        public static void Reset()
        {
            Reserved = null;
            NightsOn = null;
            Recognition = null;
            Dent = null;
            Gossip = null;
            Gossiped = null;
            RivalWorth = null;
            RivalPay = null;
            RivalName = null;
        }
    }
}
