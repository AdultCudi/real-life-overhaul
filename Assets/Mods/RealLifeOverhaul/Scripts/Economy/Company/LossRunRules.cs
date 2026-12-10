namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A business's run of days at a loss, game-free (EconomyCheck compiles it): how a day's statement moves the run, when the Planner may
    /// say the business is losing money, and how a stored run is put right against the statements. A run counted wrongly in an older
    /// version (a day's takings missing when it was read) must never print a profit as a loss.
    /// </summary>
    public static class LossRunRules
    {
        /// <summary>The run after a day: one more for a statement that shows a loss, none for a profit or a day without a statement.</summary>
        public static int Next(int run, bool hasBooks, int profit)
        {
            return hasBooks && profit < 0 ? run + 1 : 0;
        }

        /// <summary>
        /// Whether the Planner says the business is losing money: the run is long enough and yesterday's statement really shows a loss.
        /// The stored run alone is not trusted, so a profit is never printed as "Yesterday's loss".
        /// </summary>
        public static bool Shows(int run, bool hasBooks, int profit)
        {
            return run >= CompanyCatalogue.LossRunDays && hasBooks && profit < 0;
        }

        /// <summary>
        /// The run to keep after the statements were walked back from yesterday: where a day with a profit ended the walk the run is what
        /// the statements show if that is shorter; where the statements ran out first the stored run is left as it was.
        /// </summary>
        public static int Mended(int stored, int back, bool ended)
        {
            return ended && back < stored ? back : stored;
        }
    }
}
