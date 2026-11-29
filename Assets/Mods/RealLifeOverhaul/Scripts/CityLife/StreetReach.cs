using GleyTrafficSystem;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The one test every spot picked for an incident, an event or an errand passes: the place is on the pedestrians' walking mesh and a whole route runs to it from where
    /// the pick was made, not much longer than the straight line (<see cref="StreetReachRules"/>). The rings of pavement round a centre (<see cref="StreetSpots.PavementAround"/>,
    /// <see cref="CitySpots.PavementRing"/>) and the choices of a traffic car apply it to each candidate.
    /// The mesh is the pedestrians' (the game's people are not stopped by an invisible wall), so for a place the PLAYER must reach the strict form (<see cref="ForPlayer"/>)
    /// also casts along the route against what stops the player: the game's invisible walls across the old street ends and the city's edge ("City Bounds Colliders", boxes on the
    /// StreetProps layer, 3 m or more high), which the mesh runs through. Ambient people are tested by the plain form only. Deterministic: the same mesh, colliders and places
    /// give the same answer on every machine. Cost: two samples and one path query, plus for the strict form at most about a hundred short casts, when a place is picked, never per frame.
    /// </summary>
    public static class StreetReach
    {
        private const int MostSegments = 24;     // route segments cast along: the first corners of the walk
        private const int Hits = 8;
        private static readonly Vector3[] Corners = new Vector3[MostSegments + 2];
        private static readonly RaycastHit[] Cast = new RaycastHit[Hits];
        private static int _strict;              // scopes open: the pick in hand is for the player
        private static int _mask;                // the layers the player collides with, without the ground, the roads and the vehicles
        private static int _pick;                // numbers each pick, so a refusal is told once for it
        private static int _toldPick = -1;

        /// <summary>The number of places refused because a barrier lies across the route, for the self-test line.</summary>
        public static int Barriers { get; private set; }

        /// <summary>
        /// Begins a pick for a place the player must reach (a crime, an accident, a fire or street event, a job, a service): the strict test applies until the scope is closed.
        /// A struct, so nothing is allocated; used with <c>using</c>.
        /// </summary>
        public static StrictScope ForPlayer()
        {
            _strict++;
            Begin();
            return default(StrictScope);
        }

        /// <summary>The scope <see cref="ForPlayer"/> opens.</summary>
        public readonly struct StrictScope : System.IDisposable
        {
            public void Dispose()
            {
                _strict = _strict > 0 ? _strict - 1 : 0;
            }
        }

        /// <summary>Starts a pick: a refusal for a barrier is written to the log once for it, and the layers the player collides with are read again.</summary>
        public static void Begin()
        {
            _pick++;
            _mask = 0;
        }

        /// <summary>
        /// True if a place can be walked to from another. A start that is not on the mesh at all (the player is indoors, or in a car on a road the mesh does not cover) cannot
        /// be judged and passes; a place that is not on it, or has no whole route from the start, does not. In the strict form a barrier across the route refuses it too.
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
            bool whole = CitySpots.Route(start, end, Corners, out int count, out float walk);
            Vector3 offset = end - start;
            offset.y = 0f;
            float straight = offset.magnitude;
            if (!StreetReachRules.Reaches(whole, straight, walk))
            {
                return false;
            }
            return _strict == 0 || !Blocked(start, end, count, straight);
        }

        // True if something that stops the player lies across the walk, broad enough that nobody walks round it.
        private static bool Blocked(Vector3 start, Vector3 end, int count, float straight)
        {
            if (_mask == 0)
            {
                _mask = PlayerMask();
            }
            if (_mask == 0)
            {
                return false;   // nothing known of what stops the player: no judgement
            }
            Vector3 last = start;
            int segments = 0;
            for (int i = 0; i <= count && segments < MostSegments; i++)
            {
                Vector3 next = i < count ? Corners[i] : end;
                Vector3 run = next - last;
                run.y = 0f;
                float length = run.magnitude;
                if (length >= StreetReachRules.SegmentLeast)
                {
                    segments++;
                    if (SegmentBarrier(last, next, run / length, out string what))
                    {
                        Barriers++;
                        if (_toldPick != _pick)
                        {
                            _toldPick = _pick;
                            CityLifeDirector.Logger?.Info("Street reach: a place " + Mathf.RoundToInt(straight) + " m away was refused for the player: " + what + " lies across the walk "
                                                          + Mathf.RoundToInt(Vector3.Distance(start, last)) + " m along it, at " + Mathf.RoundToInt(last.x) + ", " + Mathf.RoundToInt(last.z) + ".");
                        }
                        return true;
                    }
                }
                last = next;
            }
            return false;
        }

        // A segment is a barrier if it is stopped at both heights and again on every line beside it, 2 and 4 m to each side: a bench, a tree, a bin or a hydrant is walked round.
        private static bool SegmentBarrier(Vector3 a, Vector3 b, Vector3 along, out string what)
        {
            what = null;
            if (!Stopped(a, b, Vector3.zero, StreetReachRules.LowHeight, out _) || !Stopped(a, b, Vector3.zero, StreetReachRules.HighHeight, out what))
            {
                return false;
            }
            Vector3 side = Vector3.Cross(Vector3.up, along);
            float[] offsets = StreetReachRules.SideOffsets;
            for (int i = 0; i < offsets.Length; i++)
            {
                if (!Stopped(a, b, side * offsets[i], StreetReachRules.HighHeight, out _))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool Stopped(Vector3 a, Vector3 b, Vector3 shift, float height, out string what)
        {
            what = null;
            Vector3 from = a + shift + Vector3.up * height;
            Vector3 way = b + shift + Vector3.up * height - from;
            float reach = way.magnitude;
            if (reach < 0.01f)
            {
                return false;
            }
            int n = Physics.RaycastNonAlloc(from, way / reach, Cast, reach, _mask, QueryTriggerInteraction.Ignore);
            bool stopped = false;
            for (int i = 0; i < n; i++)
            {
                Collider hit = Cast[i].collider;
                Cast[i] = default;
                if (!stopped && hit != null && !Moves(hit))
                {
                    stopped = true;
                    what = "'" + hit.name + "' (layer " + LayerMask.LayerToName(hit.gameObject.layer) + ")";
                }
            }
            return stopped;
        }

        // People, vehicles and anything else that moves is no barrier: a body with a rigidbody that is not kinematic, a walker or a rider.
        private static bool Moves(Collider hit)
        {
            Rigidbody body = hit.attachedRigidbody;
            if (body != null && !body.isKinematic)
            {
                return true;
            }
            return hit.GetComponentInParent<ThirdPersonCharacter>() != null || hit.GetComponentInParent<VehicleComponent>() != null;
        }

        // The layers the player's own body collides with (the game's physics matrix), less the ground and the roads a ray along the street grazes and the vehicles' layers.
        private static int PlayerMask()
        {
            PlayerController player = PlayerHelper.PlayerController;
            if (player == null)
            {
                return 0;
            }
            int own = player.gameObject.layer;
            int mask = 0;
            for (int layer = 0; layer < 32; layer++)
            {
                if (!Physics.GetIgnoreLayerCollision(own, layer))
                {
                    mask |= 1 << layer;
                }
            }
            mask &= ~LayerMask.GetMask("Ground", "GroundUnplacable", "Roads", "Crosswalk", "Water", "Ignore Raycast", "UI", "TransparentFX");
            return mask & ~TrafficTools.VehicleMask;
        }
    }
}
