namespace RealLifeOverhaul
{
    /// <summary>
    /// When a driving school that got no board at the city's first look is asked again, as a rule EconomyCheck runs. A school's place is
    /// refused for reasons that last (a car parked at the door, the pavement full of people, the street not streamed in while the player is
    /// elsewhere), so the asks are made only while the player is near the school, and never given up: a few quick ones, then one every
    /// <see cref="RetryEvery"/> seconds. The ask is one placement a second at most, so it costs nothing a frame.
    /// </summary>
    public static class SchoolRetryRules
    {
        public const float RetryEvery = 10f;    // seconds between two asks once the quick ones are used
        public const float RetryReach = 120f;   // metres from the player a school is asked: its street is in play, its cars and people real
        public const int QuickLooks = 5;        // asks made at the one-second tick, each with the player near, before the slow ones

        /// <summary>
        /// Whether the schools without a board are asked now. Never while every school has one (or the desks are full), and never while the
        /// player is far from all of them; near, the first <see cref="QuickLooks"/> asks come at every tick and the rest once <paramref name="retryAt"/> is past.
        /// </summary>
        public static bool Due(int missed, int placed, int most, bool near, int quickLooks, float now, float retryAt)
        {
            if (missed <= 0 || placed >= most || !near)
            {
                return false;
            }
            return quickLooks < QuickLooks || now >= retryAt;
        }

        /// <summary>The quick asks used after one more ask: counted only while the player is near, so a look from afar uses none up.</summary>
        public static int Counted(int quickLooks, bool near)
        {
            return near && quickLooks < QuickLooks ? quickLooks + 1 : quickLooks;
        }

        /// <summary>True when a school's door is within reach of the player (metres along the ground).</summary>
        public static bool Near(float flatMetres)
        {
            return flatMetres <= RetryReach;
        }
    }
}
