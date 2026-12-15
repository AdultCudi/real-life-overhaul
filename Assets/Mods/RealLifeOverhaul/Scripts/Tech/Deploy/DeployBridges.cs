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

        public static void Reset()
        {
            Sessions = null;
        }
    }
}
