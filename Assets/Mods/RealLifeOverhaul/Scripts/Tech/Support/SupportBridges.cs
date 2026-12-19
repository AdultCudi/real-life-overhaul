using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What the support companies ask of the rest of the mod, filled in by Wiring/SupportLinks. Each is optional: without it the part that needs it does nothing and the rest works.</summary>
    public static class SupportBridges
    {
        /// <summary>The queue review and the contract talks put in (true) or taken out of the desk sessions' registry as the support part starts and stops. Default: nothing.</summary>
        public static Action<bool> Sessions;

        public static void Reset()
        {
            Sessions = null;
        }
    }
}
