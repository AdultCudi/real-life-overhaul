using System;

namespace RealLifeOverhaul
{
    /// <summary>What a look for the shelf to stock found wanting, counted by the test each shelf failed, for the one log line a failed look writes.</summary>
    public struct ShelfTally
    {
        public int Listed;        // shelves the shop lists
        public int NoMesh;        // ...with no walking-mesh point near them
        public int OtherStorey;   // ...whose standing point is on another storey
        public int Crowded;       // ...too near a shelf already stocked
        public int NoPath;        // ...that the player has no whole route to

        public string Describe()
        {
            return Listed + " shelves listed, " + NoMesh + " with no walking-mesh point near, " + OtherStorey + " on another storey, " + Crowded
                   + " too near a stocked shelf, " + NoPath + " with no route";
        }
    }

    /// <summary>
    /// When the stocker looks for its shelf and when it gives up, and in what order the shelves are tried, with no game types: the pace follows the
    /// seconds since the player came in, never a count of looks, so a shop whose walking mesh is a moment late does not cost a paid job. The order is
    /// the offer's, so the same offer tries the shelves in the same order. Run by the offline checks.
    /// </summary>
    public static class ShelfLookRules
    {
        public const float FastFor = 2f;         // seconds after coming in in which a look is made on every job tick (0.2 s), to meet a shop that is a moment late
        public const float SlowGap = 1f;         // seconds between looks after that: a look is up to a path query a shelf
        public const float ApartFor = 2f;        // seconds a shelf must keep clear of one already stocked; after that any shelf will do
        public const float GiveUpAfter = 12f;    // seconds of failed looks after which the round is called off and paid for what was done

        /// <summary>Seconds to wait before the next look, <paramref name="since"/> seconds after coming in: none in the first moments, the job's tick sets the pace.</summary>
        public static float Gap(float since) => since < FastFor ? 0f : SlowGap;

        /// <summary>The distance two stocked shelves must keep: <paramref name="apart"/> at first, none once the shop has been looked at a while.</summary>
        public static float Apart(float since, float apart) => since < ApartFor ? apart : 0f;

        /// <summary>Whether the failed looks have gone on long enough to call the round off.</summary>
        public static bool GiveUp(float since) => since >= GiveUpAfter;

        /// <summary>The seed of the shelf order for the offer's <paramref name="box"/>th box: the offer's own, so the same offer tries the same shelves first.</summary>
        public static int Seed(int offer, int box) => unchecked((offer ^ 0x5bd1e995) * 31 + box * 7919);

        /// <summary>
        /// Puts the first <paramref name="first"/> places of <paramref name="order"/> in a random order of the numbers below
        /// <paramref name="count"/> (a partial shuffle: each shelf once at most); returns how many places that is.
        /// </summary>
        public static int Order(int[] order, int count, int first, Random dice)
        {
            first = Math.Min(Math.Min(first, count), order.Length);
            for (int i = 0; i < count && i < order.Length; i++)
            {
                order[i] = i;
            }
            for (int i = 0; i < first; i++)
            {
                int j = i + dice.Next(count - i);
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }
            return first;
        }
    }
}
