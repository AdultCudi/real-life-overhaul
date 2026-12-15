using System;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Where the cleaner's dirt may lie and when the floor counts as clean, with no game types: <see cref="JobDirt"/> lays the dirt and
    /// <see cref="CleanerJob"/> reads the floor, both by these rules, which the offline checks run. The cells are asked about one at a time
    /// (<c>workable</c>), so a floor whose reach is costly to test is only tested where the choice looks.
    /// </summary>
    public static class DirtRules
    {
        public const int FewestCells = 8;          // cells: a floor with fewer that can be mopped is not a floor to clean
        public const int MostTests = 150;          // reach tests one laying may make: each is a path query, a few tenths of a millisecond; cells past it count as out of reach
        public const int CentreRedraws = 4;        // times a patch's centre is drawn again when it falls on a cell nobody can mop
        public const float Spotless = 100f;        // the game's cleanliness at which a floor shows no dirt
        public const float NearlyClean = 97f;      // the game's reading from which a floor with a patch or two left still counts as done
        public const int LeftoverMost = 2;         // dirty cells that may be left at that reading: the mop's click cannot always reach the last of a patch

        /// <summary>
        /// Whether the floor is done: spotless as the game reads it, or nearly so with nothing but a patch or two left and no mopping going
        /// on, so a cell the game's own mop will not clean cannot hold a paid job to its timer and the whole-work mark away.
        /// </summary>
        public static bool Finished(float reading, int dirtyLeft, bool mopping)
        {
            if (reading >= Spotless - 0.001f)
            {
                return true;
            }
            return !mopping && reading >= NearlyClean && dirtyLeft <= LeftoverMost;
        }

        /// <summary>
        /// Chooses the cells to dirty: patches round some centres, the cells nearest a centre first, only cells <paramref name="workable"/> says
        /// the player's click can act on (null: all). Fills <paramref name="into"/> with up to <paramref name="want"/> cells, middle of a patch first,
        /// and returns how many. For the same cells, dice and answers the choice is the same; cells are asked in the order the choice meets them,
        /// at most <see cref="MostTests"/> times in all.
        /// </summary>
        public static int Pick(int[] x, int[] z, int want, int centres, Random dice, Func<int, bool> workable, int[] into, out int asked, out int refused)
        {
            int count = x.Length;
            var known = new sbyte[count];   // 0 not asked, 1 workable, -1 not
            int tests = 0;
            int no = 0;
            bool Can(int cell)
            {
                if (workable == null)
                {
                    return true;
                }
                if (known[cell] != 0)
                {
                    return known[cell] > 0;
                }
                if (tests >= MostTests)
                {
                    return false;
                }
                tests++;
                bool yes = workable(cell);
                known[cell] = (sbyte)(yes ? 1 : -1);
                if (!yes)
                {
                    no++;
                }
                return yes;
            }
            var at = new int[Math.Max(1, centres)];
            int found = 0;
            for (int c = 0; c < centres; c++)
            {
                for (int tries = 0; tries <= CentreRedraws; tries++)
                {
                    int cell = dice.Next(count);
                    if (Can(cell))
                    {
                        at[found++] = cell;
                        break;
                    }
                }
            }
            for (int i = 0; i < count && found == 0; i++)
            {
                if (Can(i))
                {
                    at[found++] = i;   // every draw fell on a cell out of reach: the first that is not
                }
            }
            int picked = 0;
            if (found > 0)
            {
                var distance = new float[count];
                var index = new int[count];
                for (int i = 0; i < count; i++)
                {
                    float nearest = float.MaxValue;
                    for (int c = 0; c < found; c++)
                    {
                        float dx = x[i] - x[at[c]];
                        float dz = z[i] - z[at[c]];
                        nearest = Math.Min(nearest, dx * dx + dz * dz);
                    }
                    distance[i] = nearest + (float)dice.NextDouble() * 0.5f;   // a little give, so the edge of a patch is not a ruler
                    index[i] = i;
                }
                Array.Sort(distance, index);
                for (int k = 0; k < count && picked < want && picked < into.Length; k++)
                {
                    if (Can(index[k]))
                    {
                        into[picked++] = index[k];
                    }
                }
            }
            asked = tests;
            refused = no;
            return picked;
        }
    }
}
