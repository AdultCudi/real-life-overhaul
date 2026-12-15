using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What products at work for clients ask of the rest of the mod, filled in by Wiring/DeployLinks. Each is optional: without it the part that
    /// needs it does nothing and the rest works.
    /// </summary>
    public static class DeployBridges
    {
        /// <summary>The client meeting put in (true) or taken out of the desk sessions' registry as the deployments start and stop. Default: nothing.</summary>
        public static Action<bool> Sessions;

        /// <summary>
        /// An own client's promotion figure written again now by business pressure (the place), so the customers the product brings show at once. False when it cannot be written. Default: nothing is
        /// written and the figure follows on business pressure's own day.
        /// </summary>
        public static Func<string, bool> Footfall;

        /// <summary>
        /// True while business pressure runs, so the customers a product brings an own business are really written. Default: false, and no business of the
        /// player's is offered a deal.
        /// </summary>
        public static Func<bool> FootfallOn;

        public static bool FootfallNow()
        {
            try
            {
                return FootfallOn != null && FootfallOn();
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static void Reset()
        {
            Sessions = null;
            Footfall = null;
            FootfallOn = null;
        }
    }
}
