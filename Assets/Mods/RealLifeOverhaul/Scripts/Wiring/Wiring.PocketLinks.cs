using System;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Giving;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// Cash on you (Economy/Pocket) with the rest of the mod:
        ///
        ///   Pocket.Floor   the investors' floor of the player's firms (Tech's firm account): the part of the wallet that is not the player's to carry
        ///                  or to take out of the account, in whole money as Giving counts it
        ///
        /// Asked when a booking is made, a page is drawn or a request is judged, never per frame; a fault is said once (<see cref="Fault"/>) and nothing held back answered.
        /// </summary>
        public static class PocketLinks
        {
            internal static void Connect()
            {
                Pocket.Floor = Held;
            }

            internal static void Disconnect()
            {
                Pocket.Floor = null;
            }

            private static long Held()
            {
                try
                {
                    TechDirector tech = TechDirector.Instance;
                    return tech != null ? GivingRules.Reserve(tech.FloorNow) : 0L;   // cents to whole money, rounded up: the wallet never ends a cent under the floor
                }
                catch (Exception e)
                {
                    Fault("PocketLinks.Held", e);
                    return 0L;
                }
            }
        }
    }
}
