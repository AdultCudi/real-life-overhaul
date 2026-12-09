using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Whether a patrol car still has the car it is after in sight, and for how long it has not; shared by both pursuits of the
    /// player, so the same driving loses both (buildings in between, or far behind). A line test at most ten times a second of
    /// the caller's clock, however often it asks (one pursuit asks every frame), and none when close or far.
    /// </summary>
    internal struct PursuitSight
    {
        public const float OutOfSight = 10f;   // seconds without line of sight to lose them
        public const float FarAway = 150f;     // metres behind that count as out of sight
        private const float Near = 30f;        // metres: closer than this nothing is asked, they are in sight
        private const float LookEvery = 0.1f;  // seconds between two line tests: up to 1.0.44 the hit-and-run pursuit made one a frame

        private static int _buildings;
        private static bool _maskRead;

        private float _unseenSince;
        private float _nextLook;   // no line test before this; until then the last one's answer stands
        private bool _blocked;     // that answer

        /// <summary>Starts counting afresh: for the start of a pursuit.</summary>
        public void Reset()
        {
            _unseenSince = 0f;
            _nextLook = 0f;
            _blocked = false;
        }

        /// <summary>True if a building stands between two points a little above the road. False if the game's layers cannot be told.</summary>
        public static bool Blocked(Vector3 from, Vector3 to)
        {
            if (!_maskRead)
            {
                _maskRead = true;   // asked once, whether or not the layers exist
                _buildings = LayerMask.GetMask("Buildings", "BuildingsOutlined");
            }
            return _buildings != 0 && Physics.Linecast(from + Vector3.up * 1.5f, to + Vector3.up * 1.5f, _buildings, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// True once the pursuer has been without sight of its quarry for <see cref="OutOfSight"/> seconds. May be asked every
        /// frame: between the gaps that need no test it makes one every <see cref="LookEvery"/> seconds of <paramref name="now"/>
        /// at most, and the last answer stands meanwhile (a tenth of a second against ten).
        /// </summary>
        public bool Lost(Vector3 pursuer, Vector3 quarry, float now)
        {
            float gapSqr = (pursuer - quarry).sqrMagnitude;
            float far = FarAway * Events.Weather.SightFactor;   // rain, mist and the dark shorten it (1 in fair weather)
            if (gapSqr > Near * Near && gapSqr <= far * far && now >= _nextLook)
            {
                _nextLook = now + LookEvery;
                _blocked = Blocked(pursuer, quarry);
            }
            bool hidden = gapSqr > far * far || (gapSqr > Near * Near && _blocked);
            if (!hidden)
            {
                _unseenSince = 0f;
                return false;
            }
            if (_unseenSince <= 0f)
            {
                _unseenSince = now;
                return false;
            }
            return now - _unseenSince >= OutOfSight;
        }
    }
}
