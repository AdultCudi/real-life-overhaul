using System;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>What the Exchange House reads from the rest of the mod (Wiring/Wiring.ExchangeLinks); each left null acts as that feature off.</summary>
    public static class ExchangeBridges
    {
        /// <summary>
        /// True once the utilities office, the courthouse and the police stations have chosen their buildings (or are off): the house waits for
        /// them only when its permanent building cannot serve and it must choose another, so the choice is the same on every machine.
        /// </summary>
        public static Func<bool> OthersPicked;

        /// <summary>True for a building (street, number) that is a rival's head office (RivalsSeen): the house is never filed in one.</summary>
        public static Func<string, int, bool> HeadOffice;

        public static void Reset()
        {
            OthersPicked = null;
            HeadOffice = null;
        }
    }
}
