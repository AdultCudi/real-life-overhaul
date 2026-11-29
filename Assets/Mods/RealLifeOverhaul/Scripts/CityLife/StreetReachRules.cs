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

        // The strict form (a place the player must reach): what stops the player is cast for along the route.
        public const float LowHeight = 0.6f;    // m above the route: a cast here and one at HighHeight must both be stopped (a kerb or a step stops neither, a hose or a chain only one)
        public const float HighHeight = 1.7f;   // m: above a bench, a bin, a hydrant and a car's bonnet, at the height of a wall, a fence or a trunk
        public const float SegmentLeast = 0.5f; // m: a shorter piece of the route is a corner's turn and is not cast along
        public static readonly float[] SideOffsets = { -4f, -2f, 2f, 4f };   // m to each side: the lines beside the route that must be stopped too, or the obstacle is walked round

        /// <summary>
        /// True if an obstacle across a route that spans this much of the width of it (its middle <paramref name="centre"/> and half its width, metres from the route's line) is a barrier:
        /// it stops the route itself and every line beside it, so nobody can walk round it within a few metres. A bench, a tree, a bin or a lamp never is; a wall across a street is.
        /// </summary>
        public static bool IsBarrier(float centre, float halfWidth)
        {
            if (Math.Abs(centre) > halfWidth)
            {
                return false;   // the route's own line is clear
            }
            for (int i = 0; i < SideOffsets.Length; i++)
            {
                if (Math.Abs(SideOffsets[i] - centre) > halfWidth)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>The longest walk accepted between two places this many straight metres apart.</summary>
        public static float MostWalk(float straight) => Math.Max(straight * MostDetour, straight + MostExtra);

        /// <summary>True for a place with a whole route to it no longer than <see cref="MostWalk"/>; <paramref name="walk"/> is the route's length, negative for none.</summary>
        public static bool Reaches(bool wholeRoute, float straight, float walk) => wholeRoute && walk >= 0f && walk <= MostWalk(Math.Max(0f, straight));
    }
}
