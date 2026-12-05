using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// How long a shift may be and whether shifts follow one another, as a plan asks for it: the shortest and the longest shift, and "no gaps", where each
    /// shift starts as the one before it ends, from the first open hour of the day. The default (none of the three) is the planner's own way.
    /// </summary>
    public struct RotaShiftRule
    {
        public int Least;       // the fewest hours in a shift; 0: no least
        public int Most;        // the most hours in a shift; 0: the game's cap
        public bool NoGaps;     // the open hours of a day are laid out in back to back shifts from the first one

        /// <summary>Whether the planner works by this rule at all; with none of the three it works as it always has.</summary>
        public bool Active => Least > 0 || Most > 0 || NoGaps;

        /// <summary>The most hours in a shift under this rule: never past the game's cap.</summary>
        public int Longest => Most > 0 ? Math.Min(Most, RotaCatalogue.ShiftCap) : RotaCatalogue.ShiftCap;

        /// <summary>Whether every shift has one exact length (the shortest and the longest are the same).</summary>
        public bool Exact => Least > 0 && Least == Most;
    }

    /// <summary>Shift lengths of a plan, game-free (EconomyCheck compiles them): a rule put right, a run of open hours cut into shifts, and what the cut leaves short.</summary>
    public static class RotaShiftRules
    {
        public const int Top = RotaCatalogue.ShiftCap;   // the most either figure may be set to
        public const int PiecesMost = RotaCatalogue.Hours;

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
        /// A run of open hours cut into shifts, written into <paramref name="into"/> (at least <see cref="PiecesMost"/> long) in the order of the day; returns how many.
        /// An exact length gives that length as often as it fits, with what is left as a last, shorter shift. Otherwise the run is cut into as few shifts as the
        /// longest allows, as equal as the hours go, so that no odd hour is left at the end.
        /// </summary>
        public static int Split(int run, RotaShiftRule rule, int[] into)
        {
            if (run <= 0)
            {
                return 0;
            }
            int most = rule.Longest, n = 0;
            if (rule.Exact)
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
            if (rule.Exact)
            {
                return Math.Min(run, rule.Longest);
            }
            int most = rule.Longest, count = (run + most - 1) / most;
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

        /// <summary>The hours of a week that a plan's rule leaves short of the staff: wanted hours less covered hours, never below nothing.</summary>
        public static int Uncovered(int wanted, int covered)
        {
            return Math.Max(0, wanted - covered);
        }
    }
}
