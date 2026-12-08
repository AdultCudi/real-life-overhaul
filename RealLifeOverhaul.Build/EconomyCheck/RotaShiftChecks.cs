using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// Shift lengths of a rota plan (Scripts/Economy/Company/RotaShiftRules.cs, RotaSolver.Table.cs): the shortest and the longest shift and "no gaps". A business of five
// stations of one kind open all week (840 hours) with 21 people at 40 hours is covered with no gap and no odd shift by eight hour shifts; twelve hour shifts cover what the
// hours allow and the rest is said; where the staff are short whole shifts are left out and never cut short; a plan with none of them set plans as it did; the save line
// is one an older version of the mod reads as it did.
internal static partial class Program
{
    private static void RotaShiftChecks()
    {
        int before = _run, failedBefore = _failed;
        ShiftSplit();
        ShiftTable();
        ShiftLimits();
        ShiftSaves();
        ShiftWiring();
        RotaShiftGameChecks();
        RotaPickChecks();
        Console.WriteLine("  rota shift lengths: the cut, the table, the limits, the save, the wiring and the game's own shapes: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    // The shifts of a rota as runs of one person at one station in a day: day, station, the hour it starts, its length, the person.
    private static List<int[]> ShiftRuns(RotaPlan plan)
    {
        var runs = new List<int[]>();
        for (int d = 0; d < 7; d++)
        {
            for (int s = 0; s < plan.Stations; s++)
            {
                int start = 0;
                for (int h = 1; h <= 24; h++)
                {
                    int now = h < 24 ? plan.At[(d * 24 + h) * plan.Stations + s] : -2, was = plan.At[(d * 24 + h - 1) * plan.Stations + s];
                    if (now != was)
                    {
                        if (was >= 0)
                        {
                            runs.Add(new[] { d, s, start, h - start, was });
                        }
                        start = h;
                    }
                }
            }
        }
        return runs;
    }

    // Five stations of one kind wanted all week, and a number of people who can each stand at any of them and are asked for at most so many hours a week.
    private static RotaProblem ShiftBusiness(int workers, int hoursMost, RotaShiftRule rule)
    {
        RotaProblem p = RotaMake(5, workers);
        for (int s = 0; s < 5; s++)
        {
            RotaWant(p, s, 0x7F, 0, 24);
        }
        for (int w = 0; w < workers; w++)
        {
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, hoursMost) };
        }
        p.Shift = rule;
        return p;
    }

    private static void ShiftSplit()
    {
        var into = new int[RotaShiftRules.PiecesMost];
        var eight = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true };
        int n = RotaShiftRules.Split(24, eight, into);
        Check(n == 3 && into[0] == 8 && into[1] == 8 && into[2] == 8, "shift cut: a day of 24 hours at exactly 8 is three shifts of 8");
        n = RotaShiftRules.Split(24, new RotaShiftRule { Least = 12, Most = 12 }, into);
        Check(n == 2 && into[0] == 12 && into[1] == 12, "shift cut: a day of 24 hours at exactly 12 is two shifts of 12");
        n = RotaShiftRules.Split(20, eight, into);
        Check(n == 3 && into[0] == 8 && into[1] == 8 && into[2] == 4, "shift cut: an exact length that does not fit leaves a shorter shift last (20 hours: 8, 8, 4)");
        n = RotaShiftRules.Split(24, new RotaShiftRule { NoGaps = true }, into);
        Check(n == 2 && into[0] == 12 && into[1] == 12, "shift cut: no gaps alone cuts into the fewest shifts the game's cap allows");
        n = RotaShiftRules.Split(14, new RotaShiftRule { Least = 4, Most = 6 }, into);
        Check(n == 3 && into[0] == 5 && into[1] == 5 && into[2] == 4, "shift cut: a range cuts into equal shifts, no odd hour at the end (14 hours at most 6: 5, 5, 4)");
        n = RotaShiftRules.Split(0, eight, into);
        Check(n == 0 && RotaShiftRules.First(0, eight) == 0, "shift cut: no hours, no shift");
        Check(RotaShiftRules.First(24, eight) == 8 && RotaShiftRules.First(14, new RotaShiftRule { Most = 6 }) == 5, "shift cut: the first shift of a run is the first of the cut");
        Check(RotaShiftRules.Fits(24, eight) && !RotaShiftRules.Fits(20, eight) && !RotaShiftRules.Fits(5, eight) && RotaShiftRules.Fits(5, new RotaShiftRule { Most = 6 })
              && !RotaShiftRules.Fits(13, new RotaShiftRule { Least = 8, Most = 12 }) && RotaShiftRules.Fits(24, new RotaShiftRule { Least = 8, Most = 12 }),
            "shift cut: whether a run can be cut into shifts as long as the least asked for");
        RotaShiftRule tidy = RotaShiftRules.Tidy(new RotaShiftRule { Least = 30, Most = 5 });
        Check(tidy.Most == 5 && tidy.Least == 5, "shift rule: the shortest never goes above the longest, and neither above the game's cap (" + tidy.Least + ", " + tidy.Most + ")");
        tidy = RotaShiftRules.Tidy(new RotaShiftRule { Least = -3, Most = 99 });
        Check(tidy.Least == 0 && tidy.Most == RotaCatalogue.ShiftCap, "shift rule: figures put inside none to the game's cap");
        Check(!new RotaShiftRule().Active && new RotaShiftRule { NoGaps = true }.Active && new RotaShiftRule { Most = 6 }.Active && new RotaShiftRule { Least = 3 }.Active
              && new RotaShiftRule().Longest == RotaCatalogue.ShiftCap && RotaShiftRules.Uncovered(840, 756) == 84 && RotaShiftRules.Uncovered(10, 12) == 0,
            "shift rule: a plan that sets none of the three is not active and keeps the game's cap");
    }

    private static void ShiftTable()
    {
        // 840 hours a week at 40 hours is 21 people: eight hour shifts, three a day at each station, no gap and nobody over their hours.
        RotaProblem p = ShiftBusiness(21, 40, new RotaShiftRule { Least = 8, Most = 8, NoGaps = true });
        RotaPlan plan = RotaSolve(p, "five stations all week, 21 people, 8 hour shifts, no gaps");
        Check(plan.WantedHours == 840 && plan.CoveredHours == 840 && plan.Gaps.Count == 0 && RotaShiftRules.Uncovered(plan.WantedHours, plan.CoveredHours) == 0,
            "shift table: 840 hours with 21 people at 40 are all covered, no gap (" + plan.CoveredHours + " of " + plan.WantedHours + ")");
        List<int[]> runs = ShiftRuns(plan);
        bool eights = runs.Count == 105, starts = true;
        foreach (int[] r in runs)
        {
            eights &= r[3] == 8;
            starts &= r[2] == 0 || r[2] == 8 || r[2] == 16;
        }
        Check(eights && starts, "shift table: 105 shifts, every one 8 hours, each starting at midnight, eight or sixteen (" + runs.Count + " shifts)");
        bool forty = true, oneADay = true;
        for (int w = 0; w < 21; w++)
        {
            forty &= RotaHoursOf(plan, w) == 40;
            for (int d = 0; d < 7; d++)
            {
                oneADay &= RotaHoursOf(plan, w, d) <= 8;
            }
        }
        Check(forty && oneADay, "shift table: every person works exactly 40 hours, never two shifts in a day");
        RotaPlan again = RotaSolverUnderTest.Solve(ShiftBusiness(21, 40, new RotaShiftRule { Least = 8, Most = 8, NoGaps = true }), new RotaPlan());
        bool same = true;
        for (int i = 0; i < RotaCells * 5; i++)
        {
            same &= again.At[i] == plan.At[i];
        }
        Check(same, "shift table: the same business always gets the same table");

        // Twelve hour shifts: two a day at each station is 70 shifts, but 40 hours holds three of them; 63 are covered and the 84 hours left are told.
        p = ShiftBusiness(21, 40, new RotaShiftRule { Least = 12, Most = 12, NoGaps = true });
        plan = RotaSolve(p, "five stations all week, 21 people, 12 hour shifts, no gaps");
        runs = ShiftRuns(plan);
        bool twelves = true;
        foreach (int[] r in runs)
        {
            twelves &= r[3] == 12 && (r[2] == 0 || r[2] == 12);
        }
        int most = 0;
        for (int w = 0; w < 21; w++)
        {
            most = Math.Max(most, RotaHoursOf(plan, w));
        }
        Check(runs.Count == 63 && twelves && plan.CoveredHours == 756 && RotaShiftRules.Uncovered(plan.WantedHours, plan.CoveredHours) == 84 && most == 36,
            "shift table: 12 hour shifts cover 63 of the 70 and every one is whole, 84 hours are told as uncovered (" + runs.Count + " shifts, " + plan.CoveredHours + " covered, most " + most + ")");
        Check(plan.Gaps.Count > 0, "shift table: the hours left are named as gaps");

        // With 50 hours allowed the same 12 hour shifts are four a person: 84 people-shifts of 70 wanted are covered in full.
        p = ShiftBusiness(21, 50, new RotaShiftRule { Least = 12, Most = 12, NoGaps = true });
        plan = RotaSolve(p, "five stations all week, 21 people at 50 hours, 12 hour shifts, no gaps");
        Check(plan.CoveredHours == 840 && plan.Gaps.Count == 0, "shift table: with 50 hours each, 12 hour shifts cover the whole week (" + plan.CoveredHours + ")");

        // Short staff: ten people at 40 hours hold 50 eight hour shifts of the 105; whole shifts only, none cut to fit.
        p = ShiftBusiness(10, 40, new RotaShiftRule { Least = 8, Most = 8, NoGaps = true });
        plan = RotaSolve(p, "five stations all week, ten people, 8 hour shifts, no gaps");
        runs = ShiftRuns(plan);
        bool whole = true;
        foreach (int[] r in runs)
        {
            whole &= r[3] == 8;
        }
        Check(whole && plan.CoveredHours == 400 && RotaShiftRules.Uncovered(plan.WantedHours, plan.CoveredHours) == 440,
            "shift table: where staff are short only whole shifts are placed and 440 hours are told as uncovered (" + plan.CoveredHours + " covered)");

        // A person's wishes are kept as far as the limits go: no Sunday for the first, and the rest still carry the week.
        p = ShiftBusiness(21, 40, new RotaShiftRule { Least = 8, Most = 8, NoGaps = true });
        p.Worker[0].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, 40), RotaAsk(RotaDemandKind.FreeDays, RotaCatalogue.PriorityHigh, 0, 0, 1UL << 6) };
        plan = RotaSolve(p, "the same, with a free Sunday for one person");
        Check(RotaHoursOf(plan, 0, 6) == 0 && plan.CoveredHours >= 800, "shift table: a free day asked for is kept and the week is still nearly all covered (" + plan.CoveredHours + ")");

        // No gaps with nothing else set: shifts of the game's cap, back to back from the first open hour.
        p = ShiftBusiness(21, 40, new RotaShiftRule { NoGaps = true });
        plan = RotaSolve(p, "five stations all week, 21 people, no gaps alone");
        runs = ShiftRuns(plan);
        bool twelveBlocks = runs.Count > 0;
        foreach (int[] r in runs)
        {
            twelveBlocks &= r[3] == 12 && (r[2] == 0 || r[2] == 12);
        }
        Check(twelveBlocks && plan.CoveredHours == 756, "shift table: no gaps alone gives whole shifts of the game's cap from midnight (" + plan.CoveredHours + " covered)");

        // A business that opens at 09:00 and shuts at 21:00: the first shift starts at nine, the next where it ends.
        p = RotaMake(1, 4);
        RotaWant(p, 0, 0x7F, 9, 21);
        p.Shift = new RotaShiftRule { Least = 6, Most = 6, NoGaps = true };
        plan = RotaSolve(p, "one station, 09:00 to 21:00, 6 hour shifts, no gaps");
        runs = ShiftRuns(plan);
        bool nine = runs.Count == 14;
        foreach (int[] r in runs)
        {
            nine &= r[3] == 6 && (r[2] == 9 || r[2] == 15);
        }
        Check(nine && plan.Full, "shift table: shifts start at the earliest open hour and follow each other (09 to 15, 15 to 21)");
    }

    private static void ShiftLimits()
    {
        // Without no gaps the shortest and the longest are limits of the usual placing.
        RotaProblem p = RotaMake(1, 6);
        RotaWant(p, 0, 0x7F, 8, 22);
        for (int w = 0; w < 6; w++)
        {
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, 40) };
        }
        p.Shift = new RotaShiftRule { Least = 4, Most = 6 };
        RotaPlan plan = RotaSolve(p, "one station, 08:00 to 22:00, shifts of 4 to 6 hours");
        Check(plan.Full && RotaLongestShift(plan) <= 6 && RotaShortestShift(plan) >= 4,
            "shift limits: shifts of 4 to 6 hours cover the day in full (longest " + RotaLongestShift(plan) + ", shortest " + RotaShortestShift(plan) + ")");
        p.Shift = new RotaShiftRule { Most = 3 };
        plan = RotaSolve(p, "one station, 08:00 to 22:00, shifts of 3 hours at most");
        Check(RotaLongestShift(plan) <= 3 && plan.Full, "shift limits: a longest shift of 3 hours is kept (" + RotaLongestShift(plan) + ")");

        // A person with 5 hours left of their week is not given a shift shorter than the least.
        p = RotaMake(1, 2);
        RotaWant(p, 0, 0x7F, 0, 8);
        p.Worker[0].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, 53) };
        p.Worker[1].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, 8) };
        p.Shift = new RotaShiftRule { Least = 8, Most = 8 };
        plan = RotaSolve(p, "two people, eight hour days, exactly 8 hours");
        Check(RotaShortestShift(plan) >= 8 && RotaHoursOf(plan, 0) == 48 && RotaHoursOf(plan, 1) == 8,
            "shift limits: nobody is given a shift shorter than the least where they could take only part (" + RotaShortestShift(plan) + ")");

        // A day open for only 5 hours cannot be cut into 8 hour shifts: it is covered whole rather than left.
        p = RotaMake(1, 3);
        RotaWant(p, 0, 0x01, 10, 15);
        p.Shift = new RotaShiftRule { Least = 8, Most = 12 };
        plan = RotaSolve(p, "one station open for five hours, 8 to 12 hour shifts");
        Check(plan.Full, "shift limits: hours too few for the least asked for are covered as they are");

        // None set: the planner's own rota, as ever (the same as a problem made without the rule).
        p = ShiftBusiness(12, 40, default(RotaShiftRule));
        RotaPlan plain = RotaSolverUnderTest.Solve(p, new RotaPlan());
        Check(!p.Shift.Active && RotaWrong(p, plain) == null, "shift limits: with none set the planner works as before");
    }

    private static void ShiftSaves()
    {
        var sets = new Dictionary<string, RotaPlanSet>();
        RotaPlanSet a = PlanSet(new RotaPlanFile { Id = 1, Name = "Standard week", Hours = 40 },
            new RotaPlanFile { Id = 2, Name = "Table week", Hours = 40, Shift = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true } });
        a.Plans[0].Blocks.Add(new RotaBlock { From = 7, To = 10, Crew = 2 });
        sets["Main Street~12"] = a;
        string line = RotaPlanStore.Write(sets);
        var back = new Dictionary<string, RotaPlanSet>();
        bool ok = RotaPlanStore.Read(line, back);
        RotaPlanSet r = ok && back.ContainsKey("Main Street~12") ? back["Main Street~12"] : null;
        Check(r != null && r.Plans[1].Shift.Least == 8 && r.Plans[1].Shift.Most == 8 && r.Plans[1].Shift.NoGaps && !r.Plans[0].Shift.Active && r.Plans[1].Name == "Table week",
            "shift save: a plan's shift lengths and no gaps round trip, and a plan without any stays without");
        Check(RotaPlanStore.Write(back) == line, "shift save: writing what was read gives the same line");
        // An older version reads only the plans' parts and skips the one it does not know: the plans read the same.
        string older = line.Substring(0, line.IndexOf("^s:", StringComparison.Ordinal));
        var olderRead = new Dictionary<string, RotaPlanSet>();
        Check(line.Contains("^s:") && RotaPlanStore.Read(older, olderRead) && olderRead["Main Street~12"].Plans.Count == 2 && !olderRead["Main Street~12"].Plans[1].Shift.Active
              && older.StartsWith("v=1^p:Main Street~12|", StringComparison.Ordinal) && line.StartsWith(older, StringComparison.Ordinal),
            "shift save: the plans' own part is as it was, and the shift rules follow in a part of their own that an older version skips");
        sets["Main Street~12"].Plans[1].Shift = default(RotaShiftRule);
        Check(!RotaPlanStore.Write(sets).Contains("^s:"), "shift save: with no plan having a rule the line is exactly as an older version wrote it");
        var wild = new Dictionary<string, RotaPlanSet>();
        RotaPlanStore.Read(older + "^s:Main Street~12|2,99,3,1^s:Nowhere~1|1,4,5,1^s:Main Street~12|9,4,5,1^s:Main Street~12|x,y", wild);
        Check(wild["Main Street~12"].Plans[1].Shift.Most == 3 && wild["Main Street~12"].Plans[1].Shift.Least == 3 && wild["Main Street~12"].Plans[1].Shift.NoGaps && wild.Count == 1,
            "shift save: a rule put right on reading, one for a plan or a business that is not there skipped");
        RotaPlanSet copySet = PlanSet(new RotaPlanFile { Id = 1, Name = "Table", Shift = new RotaShiftRule { Least = 6, Most = 8, NoGaps = true } });
        RotaPlanFile copy = RotaPlanRules.Copy(copySet, 1, "Copy");
        Check(copy != null && copy.Shift.Least == 6 && copy.Shift.Most == 8 && copy.Shift.NoGaps, "shift plans: a copy of a plan keeps its shift lengths");
        RotaPlanFile tidyPlan = new RotaPlanFile { Id = 1, Name = "T", Shift = new RotaShiftRule { Least = 11, Most = 4 } };
        RotaPlanRules.Tidy(tidyPlan);
        Check(tidyPlan.Shift.Least == 4 && tidyPlan.Shift.Most == 4, "shift plans: a plan put right brings the shortest down to the longest");
    }

    private static void ShiftWiring()
    {
        string read = CompanySource("RotaGame.Read.cs"), steps = CompanySource("RotaLadder.Steps.cs"), model = CompanySource("RotaModel.cs"), fill = CompanySource("CompanyDirector.RotaFill.cs");
        string plans = CompanySource("CompanyDirector.RotaPlans.cs"), solver = CompanySource("RotaSolver.cs"), app = CompanySource("CompanyApp.RotaPlans.cs");
        Check(read.Contains("problem.Shift = plan.Shift;") && steps.Contains("to.Shift = from.Shift;") && model.Contains("Shift = default(RotaShiftRule);"),
            "shift wiring: the plan in use's shift rule reaches the problem, the ladder's copy of it, and is cleared with it");
        Check(steps.Contains("_work.Shift.Active") && steps.IndexOf("_work.Shift.Active", StringComparison.Ordinal) < steps.IndexOf("_fit.Begin(", StringComparison.Ordinal),
            "shift wiring: a week laid out by shift lengths is not cut and slid by the fit afterwards");
        Check(plans.Contains("case PlanShiftLeast:") && plans.Contains("case PlanShiftMost:") && plans.Contains("case PlanNoGaps:"), "shift wiring: the director changes the three figures of a plan");
        Check(solver.Contains("PhaseTable") && solver.Contains("_ruled = _p.Shift.Active;") && solver.Contains("_shiftMost = _p.Shift.Longest;"),
            "shift wiring: the solver reads the rule when it begins");
        Check(fill.Contains("reallife_rota_note_partly_rule") && app.Contains("RotaShiftLine(box, sheet);") && app.Contains("reallife_rota_shift_short"),
            "shift wiring: the fill notice and the old interface's page say how many hours stay uncovered");
        string live = ModSource(@"Ui\Company\CompanyLive.Rota.cs");
        Check(live.Contains("RotaPlanFieldNoGaps") && live.Contains("reallife_rota_shift_least") && live.Contains("reallife_rota_shift_most") && live.Contains("reallife_rota_no_gaps")
              && live.Contains("ShiftNote(plan, d.RotaPlanFor(place, day), sheet)"), "shift wiring: the kit's plan page has the two steppers, the switch and the note");
        string[] keys =
        {
            "reallife_rota_shift_least", "reallife_rota_shift_most", "reallife_rota_shift_any", "reallife_rota_no_gaps", "reallife_rota_shift_hint", "reallife_rota_no_gaps_hint",
            "reallife_rota_shift_short", "reallife_rota_shift_covered", "reallife_rota_shift_rule_line", "reallife_rota_shift_least_n", "reallife_rota_shift_most_n",
            "reallife_rota_shift_no_gaps_n", "reallife_rota_note_partly_rule"
        };
        string en = ModSource(@"..\Locales\en.json");
        bool all = true;
        foreach (string key in keys)
        {
            all &= en.Contains("\"" + key + "\":");
        }
        Check(all, "shift wiring: every new text is in en.json");
    }
}
