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

        public static void Reset()
        {
            Reserved = null;
        }
    }
}
