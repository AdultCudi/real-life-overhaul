namespace RealLifeOverhaul
{
    /// <summary>
    /// The bookkeeping that keeps a bike from being pushed out of something hard, in plain values so that NavCheck runs the
    /// logic <see cref="BikeMount"/> runs: the game's push-out speed kept and given back exactly once, and the bars box's
    /// wait for a clear place. A few comparisons, on an event (getting on, getting off, a bike dressed or put back) and, while a
    /// bars box waits, once for each of its four-times-a-second box queries; nothing allocated and no physics query here.
    /// </summary>
    public static class BikeLaunchRules
    {
        /// <summary>
        /// The game's own push-out speed (Rigidbody.maxDepenetrationVelocity) of one bike's body, kept while the mod holds it
        /// lower (<see cref="BikeRules.Depenetration"/>) and given back once.
        /// </summary>
        public struct PushOut
        {
            private bool _kept;
            private float _was;

            /// <summary>Whether the game's value is held now.</summary>
            public bool Kept => _kept;

            /// <summary>
            /// Keeps the game's value on the first call and says what to set (true); a second call changes nothing (false), so
            /// the value kept is always the game's, never the lowered one.
            /// </summary>
            public bool Take(float game, out float set)
            {
                set = game;
                if (_kept)
                {
                    return false;
                }
                _was = game;
                _kept = true;
                set = BikeRules.Depenetration(game);
                return true;
            }

            /// <summary>
            /// Lets go of the kept value and says whether to write it back (true): only if it is held and the body is still
            /// there. Held no longer after the call, so a second call, or one for a destroyed body, writes nothing.
            /// </summary>
            public bool Give(bool bodyThere, out float back)
            {
                back = _was;
                bool write = _kept && bodyThere;
                _kept = false;
                return write;
            }
        }

        /// <summary>What a bars box's turn on came to.</summary>
        public enum BarsMove
        {
            Began,   // something solid is in the place: the box stays off, and it is tried again from now on
            Wait,    // still something solid in it: nothing logged
            Go,      // clear: switch the box on (it was waited for, or not)
        }

        /// <summary>
        /// Whether a bike's bars box is waiting for a clear place. The box is asked about only while it is off, and tried again
        /// only while it waits and the bike is ridden; every way off, and a fault, clears the wait.
        /// </summary>
        public struct BarsGate
        {
            private bool _waiting;
            private float _since;

            public bool Waiting => _waiting;

            /// <summary>Whether the place need be asked about: only while the box is not on.</summary>
            public static bool Asks(bool on)
            {
                return !on;
            }

            /// <summary>Whether the four-times-a-second retry has anything to do: a box waits and the bike is ridden.</summary>
            public bool Retries(bool ridden)
            {
                return _waiting && ridden;
            }

            /// <summary>
            /// The answer of the place query (<paramref name="solid"/>: something solid is in the box) at <paramref name="now"/>
            /// seconds. On <see cref="BarsMove.Go"/>, <paramref name="waited"/> is the seconds the box waited (0 if it did not).
            /// </summary>
            public BarsMove Judge(bool solid, float now, out float waited)
            {
                waited = 0f;
                if (solid)
                {
                    if (_waiting)
                    {
                        return BarsMove.Wait;
                    }
                    _waiting = true;
                    _since = now;
                    return BarsMove.Began;
                }
                if (_waiting)
                {
                    waited = now > _since ? now - _since : 0f;
                    _waiting = false;
                }
                return BarsMove.Go;
            }

            /// <summary>The wait is over without the box going on: the bike is off, or the query failed and the box stays off for the ride.</summary>
            public void Clear()
            {
                _waiting = false;
            }
        }
    }
}
