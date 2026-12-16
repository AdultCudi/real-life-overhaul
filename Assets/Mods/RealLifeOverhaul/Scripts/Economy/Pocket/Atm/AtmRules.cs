using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Every figure of the cash machines at the banks' doors, with its unit and its reason. Game-free; checked offline (EconomyCheck --pocket). COST: constants.
    /// </summary>
    public static class AtmCatalogue
    {
        public const string PropId = "atm";
        public const float Reach = 1.5f;           // metres from a machine's front within which the panel offers it (as a help-wanted board: the door beside it keeps its own key)
        public const float PanelUp = 1.9f;         // metres over the machine's foot the panel stands
        public const float Aside = 3.0f;           // metres along the wall from the bank's door: further than a help-wanted board, so the two do not meet
        public static readonly float[] Along = { Aside, -Aside, 4.6f, -4.6f, 6.2f, -6.2f, 8f, -8f };   // the places tried, in turn: where people stand outside a shop all day, or a car is
                                                                                                        // left, the machine goes a little further along the same wall
        public const float FromWall = 0.30f;       // metres from the wall to the machine's middle: its back stands 0.1 m off
        public const float HalfWidth = 0.45f;      // metres along the wall
        public const float HalfDepth = 0.20f;      // metres
        public const float CullRadius = 1.5f;      // metres round a machine's foot: all of it (Performance/ModCulling)
        public const int PerTick = 150;            // buildings looked at a second while the list is read (a null check for most)
        public const float RetryEvery = 10f;       // real seconds between two asks for a machine whose frontage was blocked
        public const float RetrySlow = 60f;        // real seconds between asks once it has been blocked RetryFast times
        public const int RetryFast = 6;            // blocked asks at RetryEvery before RetrySlow
        public const float RetryReach = 120f;      // metres from the player a bank is asked for its machine: its street is in play, its parked cars and people real
        public const float WalkerWithin = 40f;     // metres from a city-life site within which a machine is looked for
        public const float WalkerMin = 8f;         // seconds a passer-by stands at a machine
        public const float WalkerMax = 14f;        // seconds
    }

    /// <summary>
    /// The pure side of the cash machines: which of a list of places is the nearest, whether the player stands at one, whether a bank charges for its machine and
    /// how long a passer-by stands at one. Game-free. COST: arithmetic over a dozen places.
    /// </summary>
    public static class AtmRules
    {
        /// <summary>
        /// The nearest of <paramref name="count"/> places to a point (flat distance), or -1. <paramref name="usable"/> (may be null: all) leaves places out; <paramref name="max"/>
        /// over zero is the furthest that counts.
        /// </summary>
        public static int Nearest(float[] xs, float[] zs, bool[] usable, int count, float x, float z, float max)
        {
            int best = -1;
            float bestSqr = max > 0f ? max * max : float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (usable != null && !usable[i])
                {
                    continue;
                }
                float dx = xs[i] - x, dz = zs[i] - z;
                float sqr = dx * dx + dz * dz;
                if (sqr < bestSqr || (best < 0 && sqr <= bestSqr))
                {
                    bestSqr = sqr;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>True when the player stands at a machine's front: within <paramref name="reach"/> on the ground and within two metres up or down.</summary>
        public static bool InReach(float dx, float dy, float dz, float reach)
        {
            return dy > -2f && dy < 2f && dx * dx + dz * dz < reach * reach;
        }

        /// <summary>
        /// True when the bank's machine charges the player a fee: the player has a house bank and this bank is another's. With no house bank (a city with none known yet)
        /// nobody is charged. <paramref name="sameBank"/> says the machine's bank is the house bank's own (a branch shares its head office's settings).
        /// </summary>
        public static bool Foreign(bool houseKnown, bool sameBank)
        {
            return houseKnown && !sameBank;
        }

        /// <summary>The fee at a machine, whole money: the figure for a bank that is not the player's own, else nothing.</summary>
        public static long Fee(bool foreign, long figure)
        {
            return foreign && figure > 0L ? figure : 0L;
        }

        /// <summary>A number between 0 and 1 from two whole numbers, the same on every machine and every run: what a passer-by's pause at a machine is cut from.</summary>
        public static float Roll(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA6Bu;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        /// <summary>Seconds a passer-by stands at a machine, between the least and the most, from a roll of 0 to 1.</summary>
        public static float Wait(float roll)
        {
            float r = Math.Max(0f, Math.Min(1f, roll));
            return AtmCatalogue.WalkerMin + r * (AtmCatalogue.WalkerMax - AtmCatalogue.WalkerMin);
        }

        /// <summary>Seconds before a machine whose frontage was blocked is asked for again: quick at first, slow after <see cref="AtmCatalogue.RetryFast"/> failures.</summary>
        public static float RetryAfter(int failures)
        {
            return failures < AtmCatalogue.RetryFast ? AtmCatalogue.RetryEvery : AtmCatalogue.RetrySlow;
        }

        /// <summary>
        /// Whether the layer can run at all: a city's list that was read to its end and held no bank, a fault of the machines, or banks that all had their frontage asked
        /// <see cref="AtmCatalogue.RetryFast"/> times and never took a machine (<paramref name="givenUp"/> of <paramref name="banks"/>, none standing) leave the player no way to take
        /// cash out, so the layer stays off until a machine stands. While the list is still being read, or while a machine stands or a bank has not yet been given up on, it is usable.
        /// </summary>
        public static bool Usable(bool searched, int banks, bool failed, int standing, int givenUp)
        {
            return !failed && (!searched || (banks > 0 && (standing > 0 || givenUp < banks)));
        }

        /// <summary>
        /// The turn in degrees about the up axis from +Z to the wall at a bank's door, for the first ray of the search for a place beside it. The pavement runs along
        /// (<paramref name="alongX"/>, <paramref name="alongZ"/>), so the wall lies at right angles to it, to one side or the other: a ray was cast each way, the distance
        /// to what it hit or a negative number for nothing (<paramref name="hitOne"/> the way (alongZ, -alongX), <paramref name="hitOther"/> the opposite), and the nearer wall wins.
        /// NaN for no wall or no direction: the search then starts at random.
        /// </summary>
        public static float WallBearing(float alongX, float alongZ, float hitOne, float hitOther)
        {
            if (alongX * alongX + alongZ * alongZ < 0.0001f || (hitOne < 0f && hitOther < 0f))
            {
                return float.NaN;
            }
            bool one = hitOne >= 0f && (hitOther < 0f || hitOne <= hitOther);
            float x = one ? alongZ : -alongZ, z = one ? -alongX : alongX;
            return (float)(Math.Atan2(x, z) * 180.0 / Math.PI);
        }

        /// <summary>Whether a bank whose frontage was blocked <paramref name="failures"/> times in a row, and never took a machine, is given up on for the layer's gate.</summary>
        public static bool GivenUp(int failures)
        {
            return failures >= AtmCatalogue.RetryFast;
        }
    }
}
