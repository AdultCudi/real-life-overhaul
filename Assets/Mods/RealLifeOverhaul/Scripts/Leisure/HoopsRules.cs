using System;

namespace RealLifeOverhaul.Leisure
{
    /// <summary>Where the player stands to a hoop: the one answer <see cref="HoopsRules.Stand"/> gives for the offer and for the start.</summary>
    public enum HoopStand
    {
        Ok,
        TooClose,    // under the board
        TooFar,      // beyond the shooting range
        Behind       // on the wrong side: behind the backboard or at the side of the court
    }

    /// <summary>
    /// Shoot hoops (docs/features/leisure.md), game-free: ten throws at a hoop from where the player stands, each a press on the meter, judged
    /// in the sweet zone (2), the zone (1) or outside it (0). The farther the player stands the harder the shot and the more it is worth, so the
    /// player chooses their own risk: a point from under 4 m, two from under 6 m and three from beyond. A made throw needs a roll under
    /// <see cref="MakeChance"/>, which the activity draws and the rules judge, so a check can name every case. Checked offline by EconomyCheck's
    /// HoopsChecks.cs. COST: arithmetic, called a few times a throw, never per frame.
    /// </summary>
    public static class HoopsRules
    {
        public const int Throws = 10;                 // throws in a game
        public const float OfferedWithin = 7.5f;      // m on the flat from the rim: a game is offered (and may start)
        public const float NearestStand = 2.0f;       // m: nearer than this is under the board
        public const float FarthestStand = 7.5f;      // m: farther than this is out of the shooting range
        public const float FrontCos = 0.35f;          // the cosine of the widest angle to the way the hoop faces that still counts as in front of it
        public const float TestStand = 4.6f;          // m in front of the hoop: where the test button puts the player (the free-throw line's distance)
        public const float CloseTo = 4.0f;            // m: under this a made throw scores one point
        public const float MidTo = 6.0f;              // m: under this, two; from here, three
        public const int MostPoints = Throws * 3;     // the best a game can score
        public const int StreakBonusAt = 3;           // made throws in a row after which the zone widens
        public const float EnergyPerThrow = 0.4f;     // the game's energy a throw costs (an energy bar of 100)
        public const float FlightMin = 0.75f;         // s the ball is in the air from the release: the nearest throw
        public const float FlightPerMetre = 0.05f;    // s more for every metre of range
        public const float ArchBase = 1.0f;           // m the ball rises above the straight line to the rim: the nearest throw
        public const float ArchPerMetre = 0.12f;      // m more for every metre of range
        public const int ResultBands = 5;             // the result card's bands: none, a few, fair, good, great
        public const int ResultVariants = 2;          // lines a band has
        public const int ThrowVariants = 4;           // lines a throw's outcome has

        /// <summary>The metres on the flat between two points whose offsets are given.</summary>
        public static float Flat(float dx, float dz) => (float)Math.Sqrt(dx * dx + dz * dz);

        /// <summary>
        /// Where a player stands to a hoop, from the player's offset from the rim on the flat and the unit way the hoop faces on the flat: in front of
        /// it within the shooting range, or not and why.
        /// </summary>
        public static HoopStand Stand(float dx, float dz, float facingX, float facingZ)
        {
            float d = Flat(dx, dz);
            if (d < NearestStand)
            {
                return HoopStand.TooClose;
            }
            if (d > FarthestStand)
            {
                return HoopStand.TooFar;
            }
            float facing = Flat(facingX, facingZ);
            if (facing < 0.0001f)
            {
                return HoopStand.Behind;   // a hoop with no front is not one to shoot at
            }
            float cos = (dx * facingX + dz * facingZ) / (d * facing);
            return cos >= FrontCos ? HoopStand.Ok : HoopStand.Behind;
        }

        /// <summary>The points a made throw from this range scores: 1, 2 or 3.</summary>
        public static int Points(float metres) => metres < CloseTo ? 1 : metres < MidTo ? 2 : 3;

        /// <summary>The meter's zone width (0..1 of the bar) from this range; three made in a row widen it a little.</summary>
        public static float ZoneWidth(float metres, int streak)
        {
            float width = 0.34f - 0.03f * (Math.Max(metres, NearestStand) - NearestStand);
            if (streak >= StreakBonusAt)
            {
                width += 0.04f;
            }
            return Math.Max(0.16f, Math.Min(0.40f, width));
        }

        /// <summary>The better zone inside the zone: a third of it.</summary>
        public static float SweetWidth(float zone) => zone * 0.3f;

        /// <summary>The chance a throw goes in: the press's quality (2, 1 or 0) at this range, 0..1.</summary>
        public static float MakeChance(int quality, float metres)
        {
            float far = Math.Max(0f, metres - 4f);
            float chance;
            switch (quality)
            {
                case 2: chance = 0.92f - 0.07f * far; break;
                case 1: chance = 0.60f - 0.09f * far; break;
                default: chance = 0.12f - 0.015f * far; break;
            }
            return Math.Max(0.03f, Math.Min(0.95f, chance));
        }

        /// <summary>Whether a throw goes in: the roll (0..1, drawn by the activity) is under the chance.</summary>
        public static bool Makes(int quality, float metres, float roll) => roll < MakeChance(quality, metres);

        /// <summary>Seconds the ball is in the air from the release to the rim.</summary>
        public static float Flight(float metres) => FlightMin + FlightPerMetre * metres;

        /// <summary>Metres the ball rises above the straight line from the hand to the rim.</summary>
        public static float Arch(float metres) => ArchBase + ArchPerMetre * metres;

        /// <summary>The mood a game gives: 0 none, 1 up (three made or more), 2 up big (seven made or more).</summary>
        public static int Mood(int made) => made >= 7 ? 2 : made >= 3 ? 1 : 0;

        /// <summary>The result card's band: 0 none, 1 a few (1 to 2), 2 fair (3 to 5), 3 good (6 to 8), 4 great (9 or 10).</summary>
        public static int Band(int made) => made <= 0 ? 0 : made <= 2 ? 1 : made <= 5 ? 2 : made <= 8 ? 3 : 4;

        /// <summary>The energy a whole game costs the player.</summary>
        public static float EnergyForGame() => EnergyPerThrow * Throws;

        /// <summary>
        /// A line chosen from a few by a number mixed from the throw and the game's own count, the same for the same throw (a seeded roll that moves
        /// nobody else's): 0 up to <paramref name="count"/> - 1.
        /// </summary>
        public static int Pick(int count, int throwIndex, int game, int salt)
        {
            if (count <= 1)
            {
                return 0;
            }
            unchecked
            {
                uint h = (uint)(throwIndex * 73856093) ^ (uint)(game * 19349663) ^ (uint)(salt * 83492791);
                h ^= h >> 13;
                h *= 1274126177u;
                h ^= h >> 16;
                return (int)(h % (uint)count);
            }
        }
    }
}
