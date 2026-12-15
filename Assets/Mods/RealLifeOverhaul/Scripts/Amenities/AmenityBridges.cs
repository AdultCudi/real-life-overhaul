using System;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// What the amenities on empty land ask of the rest of the mod, each with a default so they work alone; Wiring/Wiring.AmenityLinks fills them in:
    /// whether a lot of the district is somebody's now (the construction game's land, projects and developments, a building of the district on it or
    /// finished there, a landmark's works begun on it), and whether those answers can be read yet. Each is asked once a second while pieces stand,
    /// never per frame.
    /// </summary>
    public static class AmenityBridges
    {
        /// <summary>True for a lot somebody has: the player's land, a project, a development, a building of the district, a landmark's works. Default: nobody's.</summary>
        public static Func<string, bool> Claimed;

        /// <summary>True while the answers of <see cref="Claimed"/> can be read: the district stands and the construction game's records are read. Default: yes.</summary>
        public static Func<bool> Ready;

        public static void Reset()
        {
            Claimed = null;
            Ready = null;
        }
    }
}
