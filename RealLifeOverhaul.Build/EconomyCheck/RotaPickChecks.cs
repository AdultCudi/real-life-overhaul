using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// Main skill and the kinds of station a rota plan fills (Scripts/Economy/Company/RotaPickRules.cs, the solver's side stage, RotaLedger.Lay and Write with the
// kinds kept), on the game's own data: a till takes customer service, a cleaning station cleaning only, and a shop assistant is hired with cleaning as a second
// skill of 5 to 20 (the items and skills bundles of build 3682; RecruitmentHelper.GenerateCandidate). The week is made as the director makes it, through the
// advice and the ladder. Up to 1.0.42 the read gave any skill a station takes the same right to it, so a no gaps table put shop assistants on cleaning while
// cleaners had hours to spare; each check below also runs the 1.0.42 reading (no second skill marked) to show what it gave.
internal static partial class Program
{
    private const string PickService = "ba:skill_customerservice", PickCleaning = "ba:skill_cleaning";
    private static readonly string[] PickTill = { PickService }, PickMop = { PickCleaning };
    private static readonly List<string> PickKinds = new List<string> { "ba:itemname_cashregister", PickCleaning };   // the groups' keys, tills then cleaning

    private static void RotaPickChecks()
    {
        PickSecondSkill();
        PickFewCleaners();
        PickKindsTable();
        PickKindsPlain();
        PickRules();
        PickStore();
        PickWiring();
    }

    // A shop of tills and cleaning stations open all week, shop assistants (customer service, cleaning second) and cleaners (cleaning only), each at most so
    // many hours a week, the assistants at least so many (the game's hours demand, of high priority); Can and Side as RotaGame.Read sets them from the skills.
    // With old, the 1.0.42 reading: no second skill marked.
    private static RotaCase PickShop(int tills, int cleaning, int assistants, int cleaners, int hoursMost, bool old = false, int assistantLeast = 0)
    {
        RotaCase c = ShiftShop(tills, 0, cleaning, new[] { assistants, 0, cleaners }, hoursMost);
        RotaOpenHours(c, 0x7F, 0, 24);
        RotaProblem p = c.Problem;
        for (int w = 0; w < assistants + cleaners; w++)
        {
            bool assistant = w < assistants;
            if (assistant && assistantLeast > 0)
            {
                p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, assistantLeast, hoursMost) };
            }
            string[] skills = assistant ? new[] { PickService, PickCleaning } : new[] { PickCleaning };
            int[] values = assistant ? new[] { 60, 12 } : new[] { 55 };
            for (int s = 0; s < tills + cleaning; s++)
            {
                string[] suitable = s < tills ? PickTill : PickMop;
                int can = 0;
                for (int k = 0; k < skills.Length && can == 0; k++)
                {
                    can = Array.IndexOf(suitable, skills[k]) >= 0 ? values[k] : 0;   // their first skill the station takes (RotaGame.HowWell)
                }
                p.Can[w * p.Stations + s] = (byte)can;
                p.Side[w * p.Stations + s] = (byte)(!old && can != 0 && RotaPickRules.Side(skills[0], suitable) ? 1 : 0);
            }
        }
        return c;
    }

    // Hours shop assistants stand at cleaning stations in a rota.
    private static int PickAssistantsCleaning(RotaPlan plan, int tills, int cleaning, int assistants)
    {
        int n = 0, stations = tills + cleaning;
        for (int cell = 0; cell < RotaCells; cell++)
        {
            for (int s = tills; s < stations; s++)
            {
                int w = plan.At[cell * stations + s];
                n += w >= 0 && w < assistants ? 1 : 0;
            }
        }
        return n;
    }

    // Each person's hours in a rota.
    private static int[] PickHours(RotaPlan plan, int stations, int workers)
    {
        var hours = new int[workers];
        for (int i = 0; i < RotaCells * stations; i++)
        {
            if (plan.At[i] >= 0)
            {
                hours[plan.At[i]]++;
            }
        }
        return hours;
    }

    private static void PickSecondSkill()
    {
        // The player's case: three tills and two cleaning stations open all week, eight hour shifts, no gaps; 20 shop assistants asking for 24 to 40 hours
        // and 9 cleaners at up to 40, enough cleaners for every cleaning shift (42 of 45). The tills hold 63 shifts, so the assistants have room to spare.
        // Nobody from the tills should clean.
        var rule = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true };
        RotaCase old = PickShop(3, 2, 20, 9, 40, true, 24);
        int oldCleaning = PickAssistantsCleaning(ShiftFill(old, rule), 3, 2, 20);
        RotaCase c = PickShop(3, 2, 20, 9, 40, false, 24);
        RotaPlan fill = ShiftFill(c, rule);
        int cleaning = PickAssistantsCleaning(fill, 3, 2, 20);
        Check(oldCleaning > 0, "rota pick: the 1.0.42 reading puts shop assistants on cleaning shifts while cleaners are free (" + oldCleaning + " hours)");
        Check(cleaning == 0 && fill.CoveredHours == 5 * 168 && fill.WantedHours == 5 * 168,
            "rota pick: with second skills marked, cleaners take every cleaning shift and the tills keep their assistants, every hour covered (" + cleaning
            + " hours of assistants cleaning, " + fill.CoveredHours + " of " + fill.WantedHours + ")");
        Check(TableFault(c, fill, 8, 40) == null, "rota pick: the table stays whole shifts from midnight (" + TableFault(c, fill, 8, 40) + ")");

        // No gaps with no lengths set: shifts of the game's 12 hours, of which 40 hours hold three. Nine cleaners hold 27 of the 28 cleaning shifts, and a
        // second skill covers the one left, and only that.
        RotaCase plainOld = PickShop(3, 2, 20, 9, 40, true, 24);
        plainOld.Problem.Shift = new RotaShiftRule { NoGaps = true };
        RotaCase plain = PickShop(3, 2, 20, 9, 40, false, 24);
        plain.Problem.Shift = new RotaShiftRule { NoGaps = true };
        RotaPlan plainFill = RotaClimb(plain).Fill;
        int plainCleaning = PickAssistantsCleaning(plainFill, 3, 2, 20), plainOldCleaning = PickAssistantsCleaning(RotaClimb(plainOld).Fill, 3, 2, 20);
        int[] plainHours = PickHours(plainFill, 5, 29);
        bool cleanersHeld = true;
        for (int w = 20; w < 29; w++)
        {
            cleanersHeld &= plainHours[w] == 36;
        }
        Check(plainCleaning == 12 && cleanersHeld, "rota pick: 12 hour shifts: every cleaner holds three and an assistant only the one shift they cannot ("
            + plainCleaning + " hours; 1.0.42: " + plainOldCleaning + ")");

        // The planner's own way, no rule, cleaning wanted by the dirt: shifts by value, the fit after; the same.
        RotaCase ownOld = PickShop(3, 2, 20, 9, 40, true, 24), own = PickShop(3, 2, 20, 9, 40, false, 24);
        PickDirt(ownOld, true);
        PickDirt(own, true);
        int ownCleaning = PickAssistantsCleaning(RotaClimb(own).Fill, 3, 2, 20), ownOldCleaning = PickAssistantsCleaning(RotaClimb(ownOld).Fill, 3, 2, 20);
        Check(ownCleaning == 0 && ownOldCleaning > 0, "rota pick: the planner's own way: cleaners clean and assistants do not (" + ownCleaning + " hours; 1.0.42: " + ownOldCleaning + ")");
    }

    private static void PickFewCleaners()
    {
        // Three cleaners for 336 cleaning hours: a second skill covers what they cannot, and only that; with "Main skill only" nobody from the tills cleans and
        // the hours left are said.
        var rule = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true };
        RotaCase c = PickShop(3, 2, 20, 3, 40);
        RotaPlan fill = ShiftFill(c, rule);
        int[] hours = PickHours(fill, 5, 23);
        bool cleanersFull = hours[20] == 40 && hours[21] == 40 && hours[22] == 40;
        int cleaning = PickAssistantsCleaning(fill, 3, 2, 20);
        Check(cleanersFull && cleaning > 0, "rota pick: too few cleaners: every cleaner works their 40 hours and assistants cover cleaning beyond that ("
            + hours[20] + ", " + hours[21] + ", " + hours[22] + " hours; " + cleaning + " assistant hours)");
        int tillsCovered = 0;
        for (int cell = 0; cell < RotaCells; cell++)
        {
            for (int s = 0; s < 3; s++)
            {
                tillsCovered += fill.At[cell * 5 + s] >= 0 ? 1 : 0;
            }
        }
        Check(tillsCovered == 3 * 168, "rota pick: the tills are covered before any assistant cleans (" + tillsCovered + " of " + 3 * 168 + ")");

        RotaCase main = PickShop(3, 2, 20, 3, 40);
        var plan = new RotaPlanFile { MainSkill = true };
        RotaPickRules.Put(main.Problem, plan);   // as RotaGame.PutPlan does
        RotaPlan mainFill = ShiftFill(main, rule);
        int mainCleaning = PickAssistantsCleaning(mainFill, 3, 2, 20);
        Check(mainCleaning == 0 && mainFill.CoveredHours == 3 * 168 + 15 * 8 && mainFill.Gaps.Count > 0,
            "rota pick: main skill only: no assistant cleans, the cleaners' 15 shifts and every till hour are covered and the rest named ("
            + mainCleaning + " hours, " + mainFill.CoveredHours + " covered)");
    }

    // A week as 1.0.42 filled it (assistants on cleaning), then a plan that fills cleaning only and keeps everyone to their main skill, read as RotaGame.Read
    // reads it: the shifts at the tills stay, are busy for whoever holds them, and only cleaning is planned again. Null when all is well.
    private static string PickKindsFault(RotaShiftRule rule, bool dirt)
    {
        const int tills = 3, cleaning = 2, assistants = 20, cleaners = 9, stations = tills + cleaning, workers = assistants + cleaners;
        RotaCase before = PickShop(tills, cleaning, assistants, cleaners, 40, true, 24);
        PickDirt(before, dirt);
        before.Problem.Shift = rule;
        RotaPlan week = RotaClimb(before).Fill;
        var dayOpen = new[] { true, true, true, true, true, true, true };
        var there = new bool[Math.Max(stations, workers)];
        for (int i = 0; i < there.Length; i++)
        {
            there[i] = true;
        }
        var none = new bool[workers];
        var present = new List<RotaShift>();
        RotaLedger.Shifts(week, dayOpen, there, there, none, present);
        int presentCleaning = PickAssistantsCleaning(week, tills, cleaning, assistants);
        if (presentCleaning == 0)
        {
            return "the 1.0.42 week to start from has no assistant cleaning";
        }

        var plan = new RotaPlanFile { MainSkill = true };
        plan.Fills.Add(PickCleaning);
        RotaCase c = PickShop(tills, cleaning, assistants, cleaners, 40, false, 24);
        PickDirt(c, dirt);
        c.Problem.Shift = rule;
        var groupOf = new List<int>();
        for (int s = 0; s < stations; s++)
        {
            groupOf.Add(s < tills ? 0 : 1);
        }
        RotaPickRules.Keep(plan, PickKinds, groupOf, stations, c.Problem.Keep);
        RotaLedger.Lay(present, none, stations, c.Now.At, c.Shop.Taken, c.Problem.Keep, c.Problem.Held);
        RotaPickRules.Put(c.Problem, plan);
        RotaPlan fill = RotaClimb(c).Fill;

        int[] hours = new int[workers];
        for (int w = 0; w < workers; w++)
        {
            for (int d = 0; d < 7; d++)
            {
                uint held = c.Problem.Held[w * 7 + d];
                int day = 0;
                for (int h = 0; h < 24; h++)
                {
                    bool keeps = ((held >> h) & 1u) != 0;
                    int at = 0;
                    for (int s = 0; s < stations; s++)
                    {
                        at += fill.At[(d * 24 + h) * stations + s] == w ? 1 : 0;
                    }
                    if (at > 1 || (at > 0 && keeps))
                    {
                        return "worker " + w + " is in two places at " + h + ":00 on day " + d + (keeps ? ", one of them a shift kept at a till" : string.Empty);
                    }
                    day += at + (keeps ? 1 : 0);
                }
                hours[w] += day;
                if (day > RotaCatalogue.DayCap)
                {
                    return "worker " + w + " works " + day + " hours on day " + d;
                }
            }
            if (hours[w] > 40)
            {
                return "worker " + w + " works " + hours[w] + " hours with the shifts kept, over their 40";
            }
        }
        for (int i = 0; i < RotaCells * stations; i++)
        {
            if (i % stations < tills && fill.At[i] >= 0)
            {
                return "the fill places somebody at a till, a kind the plan does not fill";
            }
        }
        if (PickAssistantsCleaning(fill, tills, cleaning, assistants) != 0)
        {
            return "an assistant still cleans under main skill only";
        }
        // The manager's Sunday look: the people who keep only their till shifts are not taken off the rota by it.
        ManagerRules.Rota(c.Now, fill, c.Problem, none, new int[workers], new int[workers], out int dropped);
        if (dropped != 0)
        {
            return "the manager's look counts " + dropped + " people taken off the rota who keep their till shifts";
        }
        // Written as the game's lists are: the tills' shifts as they were, the cleaning as planned.
        var written = new List<RotaShift>(present);
        RotaLedger.Write(written, fill, dayOpen, there, there, none, c.Problem.Keep, new List<RotaShift>());
        int tillsBefore = 0, tillsAfter = 0;
        foreach (RotaShift s in present)
        {
            tillsBefore += s.Station < tills ? 1 : 0;
        }
        foreach (RotaShift s in written)
        {
            tillsAfter += s.Station < tills ? 1 : 0;
            if (s.Station < tills && present.IndexOf(s) < 0)
            {
                return "a till's shift changed in the write";
            }
            if (s.Station >= tills && s.Worker < assistants)
            {
                return "an assistant's cleaning shift is left in the written week";
            }
        }
        if (tillsBefore != tillsAfter)
        {
            return "the write kept " + tillsAfter + " of " + tillsBefore + " till shifts";
        }
        int cleaningWanted = 0, cleaningCovered = 0;
        for (int i = 0; i < RotaCells * stations; i++)
        {
            if (i % stations >= tills && c.Problem.Value[i] > 0)
            {
                cleaningWanted++;
                cleaningCovered += fill.At[i] >= 0 ? 1 : 0;
            }
        }
        return cleaningWanted > 0 && cleaningCovered == cleaningWanted && fill.WantedHours == cleaningWanted
            ? null
            : "cleaning covered " + cleaningCovered + " of " + cleaningWanted + " (the fill wants " + fill.WantedHours + ")";
    }

    // The game's dirt makes cleaning wanted where the plan sets no rule: every open hour of the day at the end when its dirt is there (RotaAdvisor.Grid).
    private static void PickDirt(RotaCase c, bool dirt)
    {
        if (dirt)
        {
            c.Shop.DirtEvents = 200;
            c.Shop.CleanHours = 400;
        }
    }

    private static void PickKindsTable()
    {
        string fault = PickKindsFault(new RotaShiftRule { Least = 8, Most = 8, NoGaps = true }, false);
        Check(fault == null, "rota pick: a plan filling cleaning only, main skill only, on an 8 hour no gaps week: the tills' shifts stay and are busy, cleaning goes to cleaners ("
            + fault + ")");
    }

    private static void PickKindsPlain()
    {
        string fault = PickKindsFault(default(RotaShiftRule), true);
        Check(fault == null, "rota pick: the same in the planner's own way, cleaning wanted by the dirt (" + fault + ")");
    }

    private static void PickRules()
    {
        var plan = new RotaPlanFile();
        var kinds = new List<string> { "ba:itemname_cashregister", "ba:itemname_fitnessplanningboard", PickCleaning };
        Check(RotaPickRules.Fills(plan, PickCleaning, kinds) && !RotaPickRules.Picks(plan, kinds), "rota pick: a plan naming no kind fills every kind");
        Check(RotaPickRules.Switch(plan, kinds, kinds[0], false) && plan.Fills.Count == 2 && !RotaPickRules.Fills(plan, kinds[0], kinds)
              && RotaPickRules.Fills(plan, kinds[1], kinds), "rota pick: one kind switched off leaves the others filled");
        Check(RotaPickRules.Switch(plan, kinds, kinds[1], false) && !RotaPickRules.Switch(plan, kinds, PickCleaning, false) && plan.Fills.Count == 1
              && plan.Fills[0] == PickCleaning, "rota pick: the last kind filled cannot be switched off");
        Check(RotaPickRules.Switch(plan, kinds, kinds[0], true) && RotaPickRules.Switch(plan, kinds, kinds[1], true) && plan.Fills.Count == 0,
            "rota pick: every kind on again names none, so a kind added later is filled");
        plan.Fills.Add("ba:itemname_gone");
        Check(RotaPickRules.Fills(plan, PickCleaning, kinds) && !RotaPickRules.Picks(plan, kinds), "rota pick: a plan naming only a kind no longer there fills every kind");
        var keep = new bool[3];
        plan.Fills.Clear();
        plan.Fills.Add(PickCleaning);
        RotaPickRules.Keep(plan, kinds, new List<int> { 0, 2, 1 }, 3, keep);
        Check(keep[0] && !keep[1] && keep[2], "rota pick: the stations kept are those of the kinds not filled");
        RotaPickRules.Keep(null, kinds, new List<int> { 0, 2, 1 }, 3, keep);
        Check(!keep[0] && !keep[1] && !keep[2], "rota pick: with no plan nothing is kept");
        var messy = new List<string> { "b", "a", "b", "", "x|y", "c;d", "e,f", "g/h", "i^j", new string('k', RotaPickRules.KeyMost + 1) };
        RotaPickRules.Tidy(messy);
        Check(messy.Count == 2 && messy[0] == "a" && messy[1] == "b", "rota pick: kinds tidied: no empty, long or separating key, none twice, in order (" + string.Join(" ", messy) + ")");
        Check(RotaPickRules.Side(PickService, PickMop) && !RotaPickRules.Side(PickCleaning, PickMop) && !RotaPickRules.Side(PickService, PickTill),
            "rota pick: a cleaning station is a shop assistant's by a second skill, a cleaner's and a till by the main one");
    }

    private static void PickStore()
    {
        var sets = new Dictionary<string, RotaPlanSet>();
        var set = new RotaPlanSet { Place = "Main St 5", Active = 1, NextId = 3 };
        RotaPlanFile a = RotaPlanRules.Starting(1, "Standard"), b = RotaPlanRules.Starting(2, "Cleaning");
        b.MainSkill = true;
        b.Fills.Add(PickCleaning);
        b.Fills.Add("ba:itemname_cashregister");
        RotaPlanRules.Tidy(b);
        set.Plans.Add(a);
        set.Plans.Add(b);
        sets[set.Place] = set;
        string line = RotaPlanStore.Write(sets);
        var back = new Dictionary<string, RotaPlanSet>();
        bool read = RotaPlanStore.Read(line, back);
        RotaPlanFile b2 = read && back.ContainsKey(set.Place) ? back[set.Place].Find(2) : null, a2 = read && back.ContainsKey(set.Place) ? back[set.Place].Find(1) : null;
        Check(b2 != null && a2 != null && b2.MainSkill && b2.Fills.Count == 2 && b2.Fills.Contains(PickCleaning) && !a2.MainSkill && a2.Fills.Count == 0
              && RotaPlanStore.Write(back) == line, "rota pick: main skill and the kinds filled are kept in the save and read back the same (" + line + ")");
        Check(line.Contains("^k:Main St 5|2,1,") && !line.Contains("^k:Main St 5|1,"), "rota pick: only a plan that sets either is written, in its own part");
        // A line from before: the plans read as they were, nothing kept to main skill, every kind filled. An older version skips the part as it skips any it
        // does not know (it reads only "p:" parts), so the plans read the same there.
        string older = line.Substring(0, line.IndexOf("^k:", StringComparison.Ordinal));
        var was = new Dictionary<string, RotaPlanSet>();
        Check(RotaPlanStore.Read(older, was) && was[set.Place].Find(2) != null && !was[set.Place].Find(2).MainSkill && was[set.Place].Find(2).Fills.Count == 0,
            "rota pick: a save from before reads every plan with no kinds named and second skills allowed");
        RotaPlanFile copy = RotaPlanRules.Copy(set, 2, "Copy");
        Check(copy != null && copy.MainSkill && copy.Fills.Count == 2, "rota pick: a copied plan keeps both");
    }

    private static void PickWiring()
    {
        string read = CompanySource("RotaGame.Read.cs"), write = CompanySource("RotaGame.Write.cs");
        string top = MemberText(read, "public static void Read("), week = MemberText(read, "private static void ReadWeek("), put = MemberText(read, "private static void PutPlan(");
        int keep = top.IndexOf("RotaPickRules.Keep(Plan, sheet.GroupKeys, GroupOf, stations, problem.Keep);", StringComparison.Ordinal);
        Check(keep >= 0 && keep < top.IndexOf("ReadWeek(sheet, reg);", StringComparison.Ordinal),
            "rota pick wiring: the kinds kept are known before the week is read");
        Check(week.Contains("RotaLedger.Lay(Counted, sheet.Fixed, stations, sheet.Now.At, shop.Taken, sheet.Problem.Keep, sheet.Problem.Held);"),
            "rota pick wiring: the week is laid with the kinds kept, their hours held");
        Check(put.Contains("RotaPickRules.Put(problem, plan);") && MemberText(read, "private static void ReadSkillsAndDemands(").Contains("RotaPickRules.Side(main, item.suitableSkills)"),
            "rota pick wiring: the read marks second skills by the main skill and puts the plan on the problem");
        Check(MemberText(write, "public static int Write(").Contains("RotaLedger.Removes(Coded(shift, reg, d), sheet.Fixed, sheet.Problem.Keep)")
              && MemberText(write, "public static bool HasRota(").Contains("sheet.Fixed, sheet.Problem.Keep)"),
            "rota pick wiring: the write and its question leave a kept kind's shifts");
        string grid = MemberText(CompanySource("RotaAdvisor.cs"), "public void Grid(");
        Check(grid.LastIndexOf("RotaShiftRules.Lanes(", StringComparison.Ordinal) > grid.LastIndexOf("into.Value[", StringComparison.Ordinal),
            "rota pick wiring: the grid's last word on the worth is the lanes, which want no hour at a kept station");
        string jobs = CompanySource("CompanyDirector.RotaJobs.cs"), live = ModSource(@"Ui\Company\CompanyLive.Rota.cs"), app = CompanySource("CompanyApp.RotaPlans.cs");
        Check(jobs.Contains("RotaKindsSeen(place.Place, sheet);") && live.Contains("KindBlocks(d.RotaKindsOf(place), plan, place, id, blocks, w);")
              && live.Contains("RotaPlanFieldMainSkill") && app.Contains("RotaPickLine(box, sheet);"),
            "rota pick wiring: the kit's plan page switches both, the old rota box says both, for every read");
        Dictionary<string, string> en = LocaleFile("en");
        Check(en.ContainsKey("reallife_rota_main_skill") && en.ContainsKey("reallife_rota_kinds") && en.ContainsKey("reallife_rota_kinds_line")
              && WhatsNewHas(en, "keep everyone to their main skill") && WhatsNewHas(en, "shop assistants on cleaning stations by their second skill"),
            "rota pick wiring: the texts are in en.json and the change and the fix are in What's new");
    }
}
