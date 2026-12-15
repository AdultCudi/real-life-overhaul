using Entities;
using RealLifeOverhaul.Economy;
using UI.Smartphone.Apps.BizMan.Schedule;
using UI.Smartphone.Apps.MyEmployees;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A part-timer's set hours (Economy/Company/AvailabilityRules) on two of the game's own tables, written by <see cref="WageTable{TCell, TModel}"/> as the scroller asks for
    /// a row: a candidate's Schedule cell says them after the game's words about the week, and a row of the schedule's picker for an hour outside them is given the game's own
    /// warning for a demand not met, "Outside their set hours". Only the screen's own copy of the row is written, never the person, their asks or their wage. A warning only,
    /// as the game's own warnings of this kind are: the row can still be chosen, and the day's judging costs mood as it always did. The game's hover card of an employee is not
    /// written (the game raises no event for it, and no patch is used). Nothing is written with the option off or on the RLO interface.
    /// COST: no Update. A row costs what AvailabilityGame.Of costs (a few reads of the person's asks and a hash of their id) and, in the picker, one field read.
    /// </summary>
    internal static class HoursShown
    {
        /// <summary>A candidate's row: the game's schedule words and their hours. What was written, or null when the row is as it was.</summary>
        internal static string Candidate(CandidateModel row, EmployeeInstance e)
        {
            string before = row.schedule, after = AvailabilityGame.ScheduleLine(before, e);
            if (string.Equals(before, after))
            {
                return null;
            }
            row.schedule = after;
            return after;
        }

        /// <summary>A row of the schedule's picker: the warning for an hour outside their hours, taken off again when the row is for an hour inside. What was written, or null.</summary>
        internal static string Picker(ScheduleEmployeeModel row, EmployeeInstance e)
        {
            string before = row.violatedDemandName, after = AvailabilityGame.PickerDemand(before, e, row.isEmployeeList, row.isAvailable);
            if (string.Equals(before, after))
            {
                return null;
            }
            row.violatedDemandName = after;
            return string.IsNullOrEmpty(after) ? null : after;
        }

        /// <summary>One log line the first time a table is written, with Developer diagnostics on.</summary>
        internal static void Told(string table, string person, string wrote)
        {
            if (Meta.Dev.Verbose)
            {
                WageShown.Logger?.Info("Hours shown check (" + table + ", " + person + "): wrote \"" + wrote + "\": PASS");
            }
        }
    }
}
