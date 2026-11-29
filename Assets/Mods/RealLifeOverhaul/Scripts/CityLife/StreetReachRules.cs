using System;

namespace RealLifeOverhaul
{
    /// <summary>
    /// When a place on the street counts as one the player can walk to: a whole route over the pedestrians' walking mesh, no longer than <see cref="MostWalk"/>. A place across a
    /// closed road, a fence, a river or the edge of the city has no route, or one that runs a long way round, and a scene put there cannot be reached or even seen to.
    /// Game-free: checked offline (EconomyCheck, PoliceCallChecks), asked by <see cref="StreetReach"/> with what the mesh says.
    /// </summary>
    public static class StreetReachRules
    {
        public const float MostDetour = 3f;     // times the straight line a walk may be before the place counts as beyond a barrier: the way round a closed road
        public const float MostExtra = 80f;     // metres more than the straight line that a short hop may be whatever the factor: a block's walk round a crossing
        public const float FromRadius = 8f;     // metres the start (the player, perhaps in a car on the road) may be moved to meet the walking mesh
        public const float ToRadius = 6f;       // metres the place may be moved to meet it

        /// <summary>The longest walk accepted between two places this many straight metres apart.</summary>
        public static float MostWalk(float straight) => Math.Max(straight * MostDetour, straight + MostExtra);

        /// <summary>True for a place with a whole route to it no longer than <see cref="MostWalk"/>; <paramref name="walk"/> is the route's length, negative for none.</summary>
        public static bool Reaches(bool wholeRoute, float straight, float walk) => wholeRoute && walk >= 0f && walk <= MostWalk(Math.Max(0f, straight));
    }
}
