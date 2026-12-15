using Helpers;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// Days out with a child, the child's own ask: once a week at most, a child who is not close to the player and has had no day out for a good while says in the Family
    /// thread that they have been asking when the player is free. COST: once a game day, a pass over the (three at most) children.
    /// </summary>
    internal static partial class Outings
    {
        // Five lines for the ask, so it is not the same one each week; by the day and the child, so a reload and every machine read the same.
        private static readonly string[] Asks =
        {
            "reallife_family_outing_nudge_1", "reallife_family_outing_nudge_2", "reallife_family_outing_nudge_3", "reallife_family_outing_nudge_4", "reallife_family_outing_nudge_5"
        };

        /// <summary>Each game day: one child may ask for a day out (OutingRules.Nudge), at most one a week, never for one that is armed already or on a weekend with the other parent.</summary>
        public static void Daily(int day)
        {
            if (!Settings.FamilyOutings || !Settings.FamilyChildren)
            {
                return;
            }
            FamilySave s = FamilyState.S;
            int sinceNudge = OutingRules.Since(s.OutingNudgeDay, day);
            if ((sinceNudge >= 0 && sinceNudge < OutingRules.NudgeEvery) || Children.AwayThisWeekend(day))
            {
                return;
            }
            Errand armed = Armed();
            for (int i = 0; i < s.Children.Count; i++)
            {
                ChildRecord c = s.Children[i];
                if (c.Grown || c.Away || (armed != null && armed.Child == i))
                {
                    continue;
                }
                if (!OutingRules.Nudge(c.Closeness, OutingRules.Since(c.LastOuting, day), sinceNudge, c.Age))
                {
                    continue;
                }
                s.OutingNudgeDay = day;
                FamilyText.Message(FamilyPhone.FamilyContact, Asks[(day + i) % Asks.Length], Args.Us.Kid(c.Name));
                if (Meta.Dev.Verbose)
                {
                    FamilyDirector.Logger?.Info("Family check (outing): " + c.Name + " asked for a day out, closeness " + c.Closeness.ToString("0", System.Globalization.CultureInfo.InvariantCulture)
                        + ", last day out " + (c.LastOuting <= 0 ? "never" : OutingRules.Since(c.LastOuting, day) + " days ago") + ": PASS.");
                }
                return;
            }
        }
    }
}
