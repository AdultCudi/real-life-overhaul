using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The one test every spot picked for an incident, an event or a person's errand passes: the place is on the pedestrians' walking mesh and a whole route runs to it from where
    /// the pick was made, not much longer than the straight line (<see cref="StreetReachRules"/>). The rings of pavement round a centre (<see cref="StreetSpots.PavementAround"/>,
    /// <see cref="CitySpots.PavementRing"/>) and the accidents' choice of a car apply it to each candidate, so no crime, accident, fire, street event or errand is put on ground
    /// beyond a closed road. Deterministic: the same mesh and the same two places give the same answer on every machine. Cost: two samples and one path query, when a place is
    /// picked, never per frame; nothing allocates after the first.
    /// </summary>
    public static class StreetReach
    {
        /// <summary>
        /// True if a place can be walked to from another. A start that is not on the mesh at all (the player is indoors, or in a car on a road the mesh does not cover) cannot
        /// be judged and passes; a place that is not on it, or has no whole route from the start, does not.
        /// </summary>
        public static bool Walkable(Vector3 from, Vector3 to)
        {
            if (!StreetSpots.OnPavement(from, StreetReachRules.FromRadius, out Vector3 start))
            {
                return true;
            }
            if (!StreetSpots.OnPavement(to, StreetReachRules.ToRadius, out Vector3 end))
            {
                return false;
            }
            bool whole = CitySpots.Reachable(start, end, out float walk);
            Vector3 offset = end - start;
            offset.y = 0f;
            return StreetReachRules.Reaches(whole, offset.magnitude, walk);
        }
    }
}
