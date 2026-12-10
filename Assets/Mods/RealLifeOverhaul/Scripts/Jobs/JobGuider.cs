using Helpers;
using UI.Guiders;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The game's one job destination guider (arrow, pin, city map) as the jobs and the careers share it: a street job's marker and a booked
    /// set's venue both use it. The game keeps a single dummy target for it, so whose pin it shows is told by where it points. Each puts its own
    /// pin up and takes down only its own, so one's end does not wipe the other's. COST: two field reads and a distance, asked once a second at most.
    /// </summary>
    internal static class JobGuider
    {
        private const float SameSqr = 0.01f;   // square metres: a pin put at a place reads back as that place to the centimetre

        /// <summary>True while the guider points nowhere: nothing of the mod's or the game's is on it.</summary>
        public static bool Empty()
        {
            DirectionGuider guider = Guider();
            return guider != null && guider.target == null;
        }

        /// <summary>True while the guider still points at <paramref name="at"/>, the place a pin of the mod's was put at.</summary>
        public static bool Shows(Vector3 at)
        {
            DirectionGuider guider = Guider();
            Transform target = guider != null ? guider.target : null;
            return target != null && (target.position - at).sqrMagnitude < SameSqr;
        }

        private static DirectionGuider Guider()
        {
            GuidersManager manager = InstanceBehavior<GuidersManager>.Instance;
            return manager != null ? manager.jobDestinationGuider : null;
        }
    }
}
