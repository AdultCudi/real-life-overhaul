using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// How long a shift may be and whether shifts follow one another, as a plan asks for it: the shortest and the longest shift, and "no gaps", where every
    /// station is staffed through the open hours of the day in shifts that start as the one before ends, from the first open hour. The default (none of the
    /// three) is the planner's own way.
    /// </summary>
    public struct RotaShiftRule
    {
        public int Least;       // the fewest hours in a shift; 0: no least
        public int Most;        // the most hours in a shift; 0: the game's cap
        public bool NoGaps;     // every station's open hours of a day are laid out in back to back shifts from the first one

        /// <summary>Whether the planner works by this rule at all; with none of the three it works as it always has.</summary>
        public bool Active => Least > 0 || Most > 0 || NoGaps;

        /// <summary>The most hours in a shift under this rule: never past the game's cap.</summary>
        public int Longest => Most > 0 ? Math.Min(Most, RotaCatalogue.ShiftCap) : RotaCatalogue.ShiftCap;

        /// <summary>Whether every shift has one exact length (the shortest and the longest are the same).</summary>
        public bool Exact => Least > 0 && Least == Most;
    }

    /// <summary>
    /// Shift lengths of a plan, game-free (EconomyCheck compiles them): a rule put right, the hours each station may be worked, a run of hours widened to
    /// what the rule can cut and cut into shifts, and what the cut leaves short. Cost: a few passes over 24 bits a station and day, only while a rota is made.
    /// </summary>
    public static class RotaShiftRules
    {
        public const int Top = RotaCatalogue.ShiftCap;   // the most either figure may be set to
        public const int PiecesMost = RotaCatalogue.Hours;
        private const int Hours = RotaCatalogue.Hours, Days = RotaCatalogue.Days;

        /// <summary>A rule put right: both figures inside 0 to the game's cap, and the shortest never above the longest.</summary>
        public static RotaShiftRule Tidy(RotaShiftRule r)
        {
            r.Least = CompanyCatalogue.Clamp(r.Least, 0, Top);
            r.Most = CompanyCatalogue.Clamp(r.Most, 0, Top);
            if (r.Most > 0 && r.Least > r.Most)
            {
                r.Least = r.Most;
            }
            return r;
        }

        /// <summary>
        /// A run of hours cut into shifts, written into <paramref name="into"/> (at least <see cref="PiecesMost"/> long) in the order of the day; returns how many.
        /// A run the rule can cut (<see cref="Fits"/>) is cut into as few shifts as the longest allows, as equal as the hours go (an exact length: that length each
        /// time). A run it cannot is cut into shifts of the longest with what is left as the last, shorter one: the one shift of the day that may be shorter than
        /// the shortest asked for, as the open hours leave no other way to staff them all.
        /// </summary>
        public static int Split(int run, RotaShiftRule rule, int[] into)
        {
            if (run <= 0)
            {
                return 0;
            }
            int most = rule.Longest, n = 0;
            if (rule.Exact || !Fits(run, rule))
            {
                for (int left = run; left > 0 && n < into.Length; left -= into[n++])
                {
                    into[n] = Math.Min(left, most);
                }
                return n;
            }
            int count = (run + most - 1) / most, each = run / count, extra = run % count;
            for (int i = 0; i < count && i < into.Length; i++)
            {
                into[n++] = each + (i < extra ? 1 : 0);
            }
            return n;
        }

        /// <summary>The first shift of a run cut by <see cref="Split"/>.</summary>
        public static int First(int run, RotaShiftRule rule)
        {
            if (run <= 0)
            {
                return 0;
            }
            int most = rule.Longest;
            if (rule.Exact || !Fits(run, rule))
            {
                return Math.Min(run, most);
            }
            int count = (run + most - 1) / most;
            return run / count + (run % count > 0 ? 1 : 0);
        }

        /// <summary>Whether a run can be cut so that every shift is as long as the shortest asked for (a run shorter than that cannot, nor can some in between).</summary>
        public static bool Fits(int run, RotaShiftRule rule)
        {
            if (rule.Least <= 0 || run <= 0)
            {
                return true;
            }
            int most = rule.Longest;
            if (rule.Exact)
            {
                return run % most == 0;
            }
            int count = (run + most - 1) / most;
            return run / count >= rule.Least;
        }

        /// <summary>
        /// The hours of a station's day to cut into shifts (bit 0 midnight to one): with no gaps, every hour it may be worked (<paramref name="room"/>); otherwise
        /// the hours wanted, each run widened into the hours it may be worked, the later side first, until the rule can cut it (<see cref="Fits"/>) or there is no
        /// room left, so that a wanted hour is never a shift shorter than the shortest asked for where the open hours allow a longer one.
        /// </summary>
        public static uint Cover(uint wanted, uint room, RotaShiftRule rule)
        {
            room |= wanted;
            if (rule.NoGaps)
            {
                return room;
            }
            uint mask = wanted;
            for (bool grew = rule.Least > 0; grew;)
            {
                grew = false;
                for (int h = 0; h < Hours && !grew;)
                {
                    if (((mask >> h) & 1u) == 0)
                    {
                        h++;
                        continue;
                    }
                    int a = h;
                    while (h < Hours && ((mask >> h) & 1u) != 0)
                    {
                        h++;
                    }
                    if (Fits(h - a, rule))
                    {
                        continue;
                    }
                    if (h < Hours && ((room >> h) & 1u) != 0)
                    {
                        mask |= 1u << h;
                        grew = true;
                    }
                    else if (a > 0 && ((room >> (a - 1)) & 1u) != 0)
                    {
                        mask |= 1u << (a - 1);
                        grew = true;
                    }
                }
            }
            return mask;
        }

        /// <summary>
        /// Writes into a problem the hours each station may be worked on each day (<see cref="RotaProblem.Open"/>): the hours open, less those somebody the planner
        /// leaves alone stands at it; none for a whole-week desk, nor for cleaning where a cleaning service cleans. With no gaps every one of those hours is wanted,
        /// at the least worth of a station that serves nobody itself, so that the week is rated against all of them and the hours nobody covers are named. A
        /// station of a kind the plan does not fill (<see cref="RotaProblem.Keep"/>) is wanted at no hour and may be worked at none: its shifts stay as they are.
        /// Called last wherever the worth of the hours is made (RotaAdvisor.Grid, RotaLadder.Lay), so nothing raises a kept station's worth after it.
        /// </summary>
        public static void Lanes(RotaProblem into, bool[] open, bool[] taken, bool cleaned)
        {
            int stations = into.Stations;
            bool lift = into.Shift.NoGaps;
            for (int s = 0; s < stations; s++)
            {
                for (int cell = 0; into.Keep[s] && cell < RotaCatalogue.Cells; cell++)
                {
                    into.Value[cell * stations + s] = 0;
                }
            }
            for (int d = 0; d < Days; d++)
            {
                for (int s = 0; s < stations; s++)
                {
                    uint mask = 0;
                    bool off = into.Whole[s] || into.Keep[s] || (cleaned && into.Kind[s] == RotaKind.Cleaning);
                    for (int h = 0; h < Hours && !off; h++)
                    {
                        int cell = d * Hours + h, i = cell * stations + s;
                        if (!open[cell] || taken[i])
                        {
                            continue;
                        }
                        mask |= 1u << h;
                        if (lift && into.Value[i] <= 0)
                        {
                            into.Value[i] = RotaCatalogue.ValueSupport;
                        }
                    }
                    into.Open[d * stations + s] = mask;
                }
            }
        }

        /// <summary>The hours of a week that a plan's rule leaves short of the staff: wanted hours less covered hours, never below nothing.</summary>
        public static int Uncovered(int wanted, int covered)
        {
            return Math.Max(0, wanted - covered);
        }
    }
}
