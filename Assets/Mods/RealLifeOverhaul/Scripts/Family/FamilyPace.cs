using System;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// The days and figures of the family's own steps (moving in, the ring, proposing again, the wedding's date) at the pace the player's option
    /// "Days a stage of a relationship takes, at most" gives them (<see cref="SocialRules.StagePace"/>). At 21 days they are what they always were: 7 days to move
    /// in at affection 60, 14 to the ring at 75, 7 before proposing again, a wedding 7, 14 or 21 days ahead. Shorter, each wait is the option or its usual length
    /// whichever is less, and the figure a step asks is no more than the step before plus what its days can earn (<see cref="SocialRules.Earnable"/>), so a short
    /// pace is never a step that cannot be taken. Game-free. COST: a few comparisons on a press or when a page is drawn.
    /// </summary>
    public static class FamilyPace
    {
        public const float AffectionStart = 35f;           // the default bridge's first affection (FamilyBalance.AffectionStart)
        public const float MoveInAffectionFull = 60f;
        public const float ProposeAffectionFull = 75f;

        private static readonly int[] WeddingDaysAhead = { 7, 14, 21 };

        public static int MoveInDays => SocialRules.Paced(7);
        public static int ProposeDays => SocialRules.Paced(14);
        public static int ProposeAgainDays => SocialRules.Paced(7);
        public static float MoveInAffection => SocialRules.Earnable(AffectionStart, MoveInAffectionFull, MoveInDays, SocialRules.DayAffection);
        public static float ProposeAffection => SocialRules.Earnable(MoveInAffectionFull, ProposeAffectionFull, ProposeDays, SocialRules.DayAffection);

        /// <summary>
        /// Days ahead of the first, second and third date offered for a wedding: 7, 14 and 21 at the full pace, each kept to the option times its place, so a short
        /// pace offers one day, two days and three days and never two the same. A place outside the three is kept to them.
        /// </summary>
        public static int WeddingLead(int pick)
        {
            int at = pick < 0 ? 0 : pick > 2 ? 2 : pick;
            return Math.Min(WeddingDaysAhead[at], Math.Max(1, SocialRules.StageDays) * (at + 1));
        }
    }
}
