using System;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The way past the hospital's waiting room, for a fee: what Wealth puts to the player at the doctor's desk before the wait begins. Home owns the two doors and reads them on a press at the
    /// desk, never per frame; Wealth (through Wiring/Wiring.WealthLinks) fills them. With them empty, or the answer 0, the waiting room opens as it always did. It is a file of its own and
    /// not a member of <see cref="DoctorVisit"/>, which the consultation's own code keeps to itself.
    /// </summary>
    public static class DoctorFast
    {
        /// <summary>The price of the fast lane for a wait of so many minutes and a visit that costs the given fee, today's whole money; 0 when it is not put to the player. Null: never.</summary>
        public static Func<int, int, int> Offer;

        /// <summary>
        /// The player has said yes at that price, for a visit that costs the given fee: the money is taken, and whether it was. False, nothing taken, when it could not be (the wallet is asked
        /// again for the price and the fee both, as the question box leaves the clock running). Null: never.
        /// </summary>
        public static Func<int, int, bool> Pay;
    }
}
