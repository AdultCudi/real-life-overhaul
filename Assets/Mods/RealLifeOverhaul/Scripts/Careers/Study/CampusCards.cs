namespace RealLifeOverhaul.Careers
{
    /// <summary>Where a course stands for the player, as its card says it: nothing yet, under way, or passed.</summary>
    public enum CourseState : byte
    {
        None = 0,
        Studying = 1,
        Completed = 2
    }

    /// <summary>
    /// What the Campus cards and rows say of a course the player has taken, and the switch that hides the passed ones. Game-free, so the offline checks run it; both interfaces
    /// (the classic pages and the kit's) read the one rule, so a course is never Completed on one and open on the other. Cost: a walk over the player's few results.
    /// </summary>
    public static class CampusCards
    {
        /// <summary>
        /// Under way (enrolled, in its classes, its exam or a retake) or passed (kept as a qualification). The driving refresher can be taken again and again, so a pass of it
        /// is never "Completed": its card stays open, as the enrol rule has it.
        /// </summary>
        public static CourseState StateOf(StudyFile f, CourseDef c)
        {
            if (f == null || c == null)
            {
                return CourseState.None;
            }
            if (f.Live(c.Id) != null)
            {
                return CourseState.Studying;
            }
            return f.Holds(c.Id) && c.Id != StudyCatalogue.DrivingRefresher ? CourseState.Completed : CourseState.None;
        }

        /// <summary>Whether a course's card or row is listed: the switch hides the Completed ones and no others.</summary>
        public static bool Listed(bool hideCompleted, CourseState state) => !(hideCompleted && state == CourseState.Completed);

        /// <summary>The key of the words a state carries on the card; null for none.</summary>
        public static string Key(CourseState state)
        {
            switch (state)
            {
                case CourseState.Studying: return "reallife_campus_card_studying";
                case CourseState.Completed: return "reallife_campus_card_completed";
                default: return null;
            }
        }
    }
}
