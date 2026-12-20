using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Suppliers;
using RealLifeOverhaul.Tech;

// Checks for the holding company's mergers, demergers and synergies (stage C, run with --holding): the fee and the integration to the unit, the size and the rests, the culture matrix
// and the clash's schedule with its town hall and note, the demerger and its quarter's rest, what a merger does to the head office, the four synergies with their bounds and their
// hooks, the pooled purchasing in the supplier engine, the cap that makes the group no money printer over eighty seeded groups, the save of a merged group and the sources.
internal static partial class Program
{
    private static void HoldingMergeAll()
    {
        HoldingMergePriceChecks();
        HoldingMergeRuleChecks();
        HoldingClashChecks();
        HoldingDemergeChecks();
        HoldingSynergyChecks();
        HoldingHaloChecks();
        HoldingSupplyChecks();
        HoldingPrinterChecks();
        HoldingMergeSaveChecks();
        HoldingMergeSourceChecks();
        HoldingMergeTextChecks();
    }

    /// <summary>A seated group whose businesses have been in the pool a long time: one per culture given, each its own company.</summary>
    private static HoldingFile HoldingMerged(params int[] cultures)
    {
        var f = new HoldingFile { Seed = 11 };
        for (int i = 0; i < cultures.Length; i++)
        {
            HoldingRules.Register(f, "Shop~" + (i + 1), "Shop " + (i + 1), cultures[i], 10, 60000, HowCame.Own, true);
        }
        HoldingRules.Seat(f, "Main~1", 100);
        f.LastDay = 100;
        return f;
    }

    private static void HoldingMergePriceChecks()
    {
        long[][] cases = { new long[] { 20000, 20000 }, new long[] { 100000, 100000 }, new long[] { 300000, 300000 }, new long[] { 1000000, 250000 }, new long[] { 0, 0 }, new long[] { 5000000, 5000000 } };
        long[] fees = { 15000, 15000, 18000, 37500, 15000, 300000 };
        long[] totals = { 800, 4000, 12000, 25000, 0, 200000 };
        bool exact = true;
        for (int i = 0; i < cases.Length; i++)
        {
            exact &= HoldingRules.MergeFee(cases[i][0], cases[i][1], PriceRules.Start) == fees[i] && HoldingRules.IntegrationTotal(cases[i][0], cases[i][1]) == totals[i];
        }
        Check(exact, "holding merger: the fee is 3% of the two companies' value and never under 15,000, the integration 2% of it, at six values");
        Check(HoldingRules.MergeFee(20000, 20000, 2000) == 30000 && HoldingRules.DemergeFee(0, 2000) == 50000, "holding merger: the least fees follow the city's prices");
        bool daily = true;
        for (long total = 0; total < 3000; total += 7)
        {
            long each = HoldingRules.IntegrationDaily(total);
            daily &= each * HoldingCatalogue.IntegrationDays >= total && (total == 0 ? each == 0 : (each - 1) * HoldingCatalogue.IntegrationDays < total);
        }
        Check(daily, "holding merger: the integration a day times its sixty days is the total, rounded up and never more than a day over");
        Check(HoldingRules.DemergeFee(1000000, PriceRules.Start) > HoldingRules.MergeFee(500000, 500000, PriceRules.Start) && HoldingRules.DemergeFee(1000000, PriceRules.Start) == 50000
              && HoldingRules.DemergeFee(1000, PriceRules.Start) == HoldingCatalogue.DemergeFeeLeast, "holding merger: the demerger costs more than the merger at the same value, 5% against 3%, with its own least");
        Check(HoldingRules.DemergeFee(1000000, PriceRules.Start) == HoldingRules.MergeFee(500000, 500000, PriceRules.Start) + HoldingRules.IntegrationTotal(500000, 500000),
            "holding merger: the demerger's 5% is the merger's 3% and the integration's 2% put together, but all at once and never refunded");
        Check(HoldingRules.MergeSaving(PriceRules.Start) == 24 && HoldingRules.MergeSaving(2000) == 48, "holding merger: one head office saves a company's cost less a further member's share every day");
        Check(HoldingCatalogue.MergeFeeBp == 300 && HoldingCatalogue.IntegrationBp == 200 && HoldingCatalogue.IntegrationDays == 60 && HoldingCatalogue.DemergeFeeBp == 500 && HoldingCatalogue.DemergeRestDays == 90
              && HoldingCatalogue.EntityMost == 4 && HoldingCatalogue.MergeRestDays == 30, "holding merger: the numbers are the design's");
    }

    private static void HoldingMergeRuleChecks()
    {
        HoldingFile f = HoldingMerged(0, 1, 2, 3, 4, 0);
        int a = f.Subs[0].Entity, b = f.Subs[1].Entity;
        Check(HoldingRules.MergeCheck(f, a, b, 100, false, false) == MergeWhy.Ok, "holding merger: two pooled companies of a month's standing may merge");
        Check(HoldingRules.MergeCheck(f, a, a, 100, false, false) == MergeWhy.Same && HoldingRules.MergeCheck(f, a, 999, 100, false, false) == MergeWhy.NoSuch && HoldingRules.MergeCheck(null, a, b, 100, false, false) == MergeWhy.NoSuch,
            "holding merger: a company is not merged with itself, a company that is not there is not merged, and no group merges nothing");
        Check(HoldingRules.MergeCheck(f, a, b, 100, true, false) == MergeWhy.Investors, "holding merger: a tech firm with outside investors is never merged");
        Check(HoldingRules.MergeCheck(f, a, b, 100, false, true) == MergeWhy.InSession, "holding merger: in a shared game the group merges nothing");
        f.Subs[1].InPool = false;
        Check(HoldingRules.MergeCheck(f, a, b, 100, false, false) == MergeWhy.NotPooled, "holding merger: a company out of the pool is not merged");
        f.Subs[1].InPool = true;
        f.Subs[1].PoolSince = 100 - HoldingCatalogue.MergePooledDays + 1;
        Check(HoldingRules.MergeCheck(f, a, b, 100, false, false) == MergeWhy.NotPooled && HoldingRules.MergeCheck(f, a, b, 101, false, false) == MergeWhy.Ok, "holding merger: thirty days in the pool is the least, to the day");
        f.Subs[1].PoolSince = 10;
        f.Subs[1].Pending = 0;
        Check(HoldingRules.MergeCheck(f, a, b, 100, false, false) == MergeWhy.NotPooled, "holding merger: a business about to leave the pool is not merged");
        f.Subs[1].Pending = -1;
        f.Strained = true;
        Check(HoldingRules.MergeCheck(f, a, b, 100, false, false) == MergeWhy.Strained, "holding merger: a strained group merges nothing");
        f.Strained = false;
        // The size: two and two make four, three and two make five.
        HoldingFile big = HoldingMerged(0, 0, 0, 0, 0, 0);
        int c0 = big.Subs[0].Entity;
        HoldingRules.Merge(big, c0, big.Subs[1].Entity, 100, false, 10);
        int c2 = big.Subs[2].Entity;
        HoldingRules.Merge(big, c2, big.Subs[3].Entity, 100, false, 10);
        int c4 = big.Subs[4].Entity;
        Check(HoldingRules.MergeCheck(big, c0, c2, 200, false, false) == MergeWhy.Ok && big.MembersOf(c0) == 2 && big.MembersOf(c2) == 2, "holding merger: two companies of two businesses may merge into one of four");
        HoldingRules.Merge(big, c0, c4, 200, false, 10);
        Check(big.MembersOf(c0) == 3 && HoldingRules.MergeCheck(big, c0, c2, 240, false, false) == MergeWhy.TooBig, "holding merger: a company of three and one of two would make five, which is a chain");
        Check(HoldingRules.MergeCheck(big, c0, big.Subs[5].Entity, 240, false, false) == MergeWhy.Ok, "holding merger: a company of three and one of one make four");
        // A business bought merged straight in (stage B): room for one more, no rest, a seated group that is not strained; no month in the pool is asked.
        HoldingFile into = HoldingMerged(0, 0, 0, 0);
        int i0 = into.Subs[0].Entity;
        Check(HoldingRules.MergeInCheck(into, i0, 100, false) == MergeWhy.Ok && HoldingRules.MergeInCheck(into, 999, 100, false) == MergeWhy.NoSuch && HoldingRules.MergeInCheck(null, i0, 100, false) == MergeWhy.NoSuch
              && HoldingRules.MergeInCheck(into, i0, 100, true) == MergeWhy.InSession, "holding merger: a business bought may be merged straight into a company that is there, outside a shared game");
        MergeDone straight = HoldingRules.MergeIn(into, i0, "Bought~1", "Bought 1", 2, 100, 40000, false, 55);
        Check(straight.Members == 2 && into.Sub("Bought~1").Entity == i0 && into.Sub("Bought~1").Came == HowCame.BoughtMerged && into.Sub("Bought~1").InPool && into.Entity(i0).Members.Count == 2 && into.Companies() == 4
              && straight.Distance == 2 && straight.Points == 6 && into.Entity(i0).IntegrationDay == 55, "holding merger: a business bought and merged straight in joins the company with the clash and the integration of a merger");
        Check(HoldingRules.MergeIn(into, i0, "Bought~1", "again", 2, 100, 1, false, 5).Members == 0 && into.Subs.Count == 5, "holding merger: the same business is not merged in twice");
        HoldingRules.MergeIn(into, i0, "Bought~2", "Bought 2", 2, 101, 40000, false, 55);
        HoldingRules.MergeIn(into, i0, "Bought~3", "Bought 3", 2, 101, 40000, false, 55);
        Check(into.MembersOf(i0) == 4 && HoldingRules.MergeInCheck(into, i0, 101, false) == MergeWhy.TooBig, "holding merger: a company of four has no room for a business bought");
        into.Strained = true;
        Check(HoldingRules.MergeInCheck(into, into.Subs[1].Entity, 101, false) == MergeWhy.Strained, "holding merger: a strained group merges nothing in");
        HoldingFile restful = HoldingMerged(0, 0);
        restful.Entity(restful.Subs[0].Entity).DemergeRest = 150;
        Check(HoldingRules.MergeInCheck(restful, restful.Subs[0].Entity, 120, false) == MergeWhy.Rest && HoldingRules.MergeInCheck(restful, restful.Subs[0].Entity, 150, false) == MergeWhy.Ok,
            "holding merger: a company resting from a demerger takes no business in until its quarter is over");
        // The rest after a merger: thirty days.
        HoldingFile r = HoldingMerged(0, 1, 2);
        int ra = r.Subs[0].Entity, rb = r.Subs[1].Entity, rc = r.Subs[2].Entity;
        HoldingMergeRaise(r);
        HoldingRules.Merge(r, ra, rb, 120, false, 10);
        Check(r.Companies() == 2 && r.Sub("Shop~2").Entity == ra && r.Entity(rb) == null && r.Entity(ra).Members.Count == 2 && r.Entity(ra).Members[0] == "Shop~1" && r.Entity(ra).LastMerge == 120,
            "holding merger: the second company's businesses join the first, which keeps its name and its first business");
        Check(HoldingRules.MergeCheck(r, ra, rc, 149, false, false) == MergeWhy.Rest && HoldingRules.RestLeft(r, ra, 149) == 1 && HoldingRules.MergeCheck(r, ra, rc, 150, false, false) == MergeWhy.Ok,
            "holding merger: a company that has merged waits thirty days to the day before it merges again");
        Check(HoldingRules.RestLeft(r, rc, 120) == 0 && HoldingRules.RestLeft(null, 1, 1) == 0 && HoldingRules.RestLeft(r, 999, 1) == 0, "holding merger: a company that never merged rests nothing");
        // What a merger does to the head office.
        long before = HoldingRules.HeadCost(HoldingMerged(0, 1, 2), 130, PriceRules.Start), after = HoldingRules.HeadCost(r, 130, PriceRules.Start);
        Check(before == 3L * HoldingCatalogue.HeadDay && after == HoldingCatalogue.HeadDay * 24 / 10 && before - after == HoldingRules.MergeSaving(PriceRules.Start),
            "holding merger: a merger saves exactly what the design says on the head office, a company's cost less a further member's 40% (" + before + " to " + after + ")");
        Check(HoldingRules.Companies(r) == 2 && HoldingRules.SpanBp(7) > HoldingRules.SpanBp(HoldingRules.Companies(HoldingMerged(0, 0, 0, 0, 0, 0, 0)) - 1), "holding merger: a merger lowers the number of companies the span counts");
        // Eligibility is deterministic: the same moves make the same group.
        HoldingFile x = HoldingMerged(0, 1, 2), y = HoldingMerged(0, 1, 2);
        HoldingMergeRaise(x);
        HoldingMergeRaise(y);
        HoldingRules.Merge(x, x.Subs[0].Entity, x.Subs[1].Entity, 120, true, 50);
        HoldingRules.Merge(y, y.Subs[0].Entity, y.Subs[1].Entity, 120, true, 50);
        Check(HoldingStore.Write(x) == HoldingStore.Write(y), "holding merger: the same merger on the same group gives the same group, every time");
    }

    // The pooled days the merger rules ask of a business: put them back far enough.
    private static void HoldingMergeRaise(HoldingFile f)
    {
        for (int i = 0; i < f.Subs.Count; i++)
        {
            f.Subs[i].PoolSince = 10;
            f.Subs[i].InPool = true;
        }
    }

    private static void HoldingClashChecks()
    {
        bool symmetric = true, zero = true, range = true;
        for (int i = 0; i < 5; i++)
        {
            zero &= HoldingRules.CultureDistance(i, i) == 0;
            for (int j = 0; j < 5; j++)
            {
                symmetric &= HoldingRules.CultureDistance(i, j) == HoldingRules.CultureDistance(j, i);
                range &= HoldingRules.CultureDistance(i, j) >= 0 && HoldingRules.CultureDistance(i, j) <= 2;
            }
        }
        Check(symmetric && zero && range, "holding clash: the culture matrix is symmetric, has a zero diagonal and stays within two steps");
        Check(HoldingRules.CultureDistance(0, 1) == 1 && HoldingRules.CultureDistance(0, 3) == 1 && HoldingRules.CultureDistance(1, 3) == 1 && HoldingRules.CultureDistance(0, 2) == 2 && HoldingRules.CultureDistance(0, 4) == 2
              && HoldingRules.CultureDistance(2, 4) == 2 && HoldingRules.CultureDistance(3, 2) == 2 && HoldingRules.CultureDistance(1, 4) == 2 && HoldingRules.CultureDistance(-3, 99) == HoldingRules.CultureDistance(0, 4),
            "holding clash: retail, food and leisure are a step from each other and every other pair is two, with a stranger put inside the matrix");
        // A merger of two apart cultures signed on a Tuesday (day 100): three points a step at once, then two on each of the next four Mondays (106, 113, 120, 127), none after.
        HoldingFile f = HoldingMerged(0, 2);
        HoldingMergeRaise(f);
        int a = f.Subs[0].Entity, b = f.Subs[1].Entity;
        MergeDone done = HoldingRules.Merge(f, a, b, 100, false, 100);
        Check(done.Distance == 2 && done.Points == 6 && done.Members == 2 && f.Entity(a).ClashUntil == 100 + HoldingCatalogue.ClashDays, "holding clash: the signing costs three points a step, six for two steps, and starts the clash");
        Check(!HoldingRules.IsMonday(100) && HoldingRules.IsMonday(106) && HoldingRules.IsMonday(1) && !HoldingRules.IsMonday(0) && !HoldingRules.IsMonday(-6), "holding clash: day one is a Monday, as the game counts");
        var steps = new List<int>();
        int total = 0;
        for (int d = 100; d < 200; d++)
        {
            int pts = HoldingRules.ClashStep(f, f.Entity(a), d);
            if (pts > 0)
            {
                steps.Add(d);
                total += pts;
            }
        }
        Check(steps.Count == 4 && steps[0] == 106 && steps[3] == 127 && total == 16 && f.Entity(a).ClashSteps == 4, "holding clash: four Mondays after the signing take four points each at two steps (" + string.Join(",", steps) + ")");
        // A merger signed on a Monday: the next four, not the day itself.
        HoldingFile m = HoldingMerged(0, 2);
        HoldingMergeRaise(m);
        HoldingRules.Merge(m, m.Subs[0].Entity, m.Subs[1].Entity, 106, false, 100);
        int first = 0;
        for (int d = 106; d < 140 && first == 0; d++)
        {
            first = HoldingRules.ClashStep(m, m.Entity(m.Subs[0].Entity), d) > 0 ? d : 0;
        }
        Check(first == 113, "holding clash: a merger signed on a Monday starts its Mondays a week later");
        // The town hall at the signing halves it, a board's town hall halves a Monday, a note takes a quarter.
        HoldingFile h = HoldingMerged(0, 2);
        HoldingMergeRaise(h);
        MergeDone hall = HoldingRules.Merge(h, h.Subs[0].Entity, h.Subs[1].Entity, 100, true, 100);
        Check(hall.Points == 3 && HoldingRules.ClashStep(h, h.Entity(h.Subs[0].Entity), 106) == 2, "holding clash: a town hall at the signing halves the signing's loss and each Monday's");
        h.Care = Care.TownHall;
        h.CareUntil = 500;
        Check(HoldingRules.ClashStep(h, h.Entity(h.Subs[0].Entity), 113) == 1, "holding clash: and a board's town hall in force halves a Monday again");
        h.Care = Care.Note;
        Check(HoldingRules.ClashStep(h, h.Entity(h.Subs[0].Entity), 120) == 2, "holding clash: a written note takes a quarter off a half");
        HoldingFile n = HoldingMerged(0, 2);
        HoldingMergeRaise(n);
        HoldingRules.Merge(n, n.Subs[0].Entity, n.Subs[1].Entity, 100, false, 100);
        n.Care = Care.Note;
        n.CareUntil = 500;
        Check(HoldingRules.ClashStep(n, n.Entity(n.Subs[0].Entity), 106) == 3, "holding clash: a note alone takes a quarter off four, which is three");
        n.CareUntil = 100;
        Check(HoldingRules.ClashStep(n, n.Entity(n.Subs[0].Entity), 113) == 4, "holding clash: a note's month over, a Monday is whole again");
        // Alike cultures: no clash at all.
        HoldingFile alike = HoldingMerged(1, 1);
        HoldingMergeRaise(alike);
        MergeDone none = HoldingRules.Merge(alike, alike.Subs[0].Entity, alike.Subs[1].Entity, 100, false, 100);
        Check(none.Distance == 0 && none.Points == 0 && alike.Entity(alike.Subs[0].Entity).ClashUntil == 0 && HoldingRules.ClashStep(alike, alike.Entity(alike.Subs[0].Entity), 106) == 0 && HoldingRules.ClashLoss(alike, 101) == 0,
            "holding clash: two businesses of one culture lose no mood and take nothing off the capture");
        // The capture while it runs.
        Check(HoldingRules.ClashLoss(f, 101) == 200 && HoldingRules.Capture(f, 101) == 800 && HoldingRules.ClashLoss(f, 100 + HoldingCatalogue.ClashDays) == 0 && HoldingRules.Capture(f, 100 + HoldingCatalogue.ClashDays) == 1000,
            "holding clash: while it runs the capture falls a tenth for each step and comes back when it is over");
        Check(HoldingRules.ClashStep(null, null, 106) == 0 && HoldingRules.ClashStep(f, null, 106) == 0, "holding clash: nothing without a company");
        // The integration over its sixty days is paid once, however the days are stepped.
        HoldingFile g = HoldingMerged(0, 2);
        HoldingMergeRaise(g);
        HoldingRules.Merge(g, g.Subs[0].Entity, g.Subs[1].Entity, 100, false, 7);
        long daily = 0, gap = 0;
        for (int d = 101; d <= 170; d++)
        {
            daily += HoldingRules.IntegrationOwed(g, d - 1, d);
        }
        gap += HoldingRules.IntegrationOwed(g, 100, 130) + HoldingRules.IntegrationOwed(g, 130, 150) + HoldingRules.IntegrationOwed(g, 150, 200);
        Check(daily == 7 * 60 && gap == 7 * 60 && HoldingRules.IntegrationOwed(g, 100, 100) == 0 && HoldingRules.IntegrationOwed(g, 160, 170) == 0 && HoldingRules.IntegrationLeft(g, g.Subs[0].Entity, 130) == 30,
            "holding clash: the integration is paid for sixty days and no more, whether the days come one at a time or in gaps");
        HoldingRules.IntegrationDelay(g, 100, 110);
        Check(g.Entity(g.Subs[0].Entity).IntegrationEnd == 170 && HoldingRules.IntegrationOwed(g, 100, 300) == 7 * 70, "holding clash: days that could not be paid are put on the end of the integration, and nothing is forgiven");
    }

    private static void HoldingDemergeChecks()
    {
        HoldingFile f = HoldingMerged(0, 2, 4);
        HoldingMergeRaise(f);
        int a = f.Subs[0].Entity;
        Check(HoldingRules.DemergeCheck(f, a, 130, false) == DemergeWhy.NotMerged && HoldingRules.DemergeCheck(f, 999, 130, false) == DemergeWhy.NoSuch && HoldingRules.DemergeCheck(null, 1, 1, false) == DemergeWhy.NoSuch,
            "holding demerger: a company of one business has nothing to split");
        HoldingRules.Merge(f, a, f.Subs[1].Entity, 120, false, 10);
        Check(HoldingRules.DemergeCheck(f, a, 149, false) == DemergeWhy.TooSoon && HoldingRules.DemergeWait(f, a, 149) == 1 && HoldingRules.DemergeCheck(f, a, 150, false) == DemergeWhy.Ok,
            "holding demerger: a merged company is split thirty days after its merger, to the day");
        Check(HoldingRules.DemergeCheck(f, a, 150, true) == DemergeWhy.InSession, "holding demerger: in a shared game the group splits nothing");
        f.Strained = true;
        Check(HoldingRules.DemergeCheck(f, a, 150, false) == DemergeWhy.Strained, "holding demerger: a strained group splits nothing");
        f.Strained = false;
        f.State = GroupState.Unseated;
        Check(HoldingRules.DemergeCheck(f, a, 150, false) == DemergeWhy.NotSeated, "holding demerger: a group without a seat splits nothing");
        f.State = GroupState.Seated;
        int points = HoldingRules.Demerge(f, a, 150);
        Check(points == 3 && HoldingRules.Companies(f) == 3 && f.MembersOf(a) == 1 && f.Sub("Shop~1").Entity == a && f.Sub("Shop~2").Entity != a && f.Sub("Shop~2").Entity != f.Sub("Shop~3").Entity,
            "holding demerger: every business comes back as a company of its own, the first keeping the company, and the staff lose half a merger's first blow (" + points + ")");
        Check(!f.Sub("Shop~1").InPool && !f.Sub("Shop~2").InPool && f.Sub("Shop~3").InPool && f.Sub("Shop~2").RestUntil == 150 + HoldingCatalogue.PoolRestDays, "holding demerger: its businesses leave the pool with the usual rest and the others are as they were");
        Check(f.Entity(a).Members.Count == 1 && f.Entity(f.Sub("Shop~2").Entity).Members.Count == 1 && f.Entity(f.Sub("Shop~2").Entity).Members[0] == "Shop~2" && f.Entity(a).LastMerge == 0 && f.Entity(a).ClashUntil == 0 && f.Entity(a).IntegrationEnd == 0,
            "holding demerger: the companies' member lists are right and the merger's clash and integration are over");
        // The quarter's rest: neither company may be merged or bought in.
        HoldingMergeRaise(f);
        f.Sub("Shop~1").InPool = f.Sub("Shop~2").InPool = true;
        int b = f.Sub("Shop~2").Entity;
        Check(HoldingRules.MergeCheck(f, a, b, 150 + HoldingCatalogue.DemergeRestDays - 1, false, false) == MergeWhy.Rest && HoldingRules.RestLeft(f, a, 150) == HoldingCatalogue.DemergeRestDays
              && HoldingRules.RestLeft(f, b, 150 + HoldingCatalogue.DemergeRestDays) == 0 && HoldingRules.MergeCheck(f, a, b, 150 + HoldingCatalogue.DemergeRestDays, false, false) == MergeWhy.Ok,
            "holding demerger: for ninety days neither company can be merged, and the rest is the number stage B asks of a purchase");
        Check(HoldingRules.RestLeft(f, f.Sub("Shop~3").Entity, 151) == 0, "holding demerger: a company that was not split rests nothing");
        // Fees, in the order the design says.
        Check(HoldingRules.DemergeFee(60000, PriceRules.Start) == 25000 && HoldingRules.DemergeFee(2000000, PriceRules.Start) == 100000, "holding demerger: 5% of the value, never under 25,000");
        // A three-member company splits into three; the leaving of a business takes it out of a merged company.
        HoldingFile t = HoldingMerged(0, 0, 0);
        HoldingMergeRaise(t);
        int ta = t.Subs[0].Entity;
        HoldingRules.Merge(t, ta, t.Subs[1].Entity, 100, false, 5);
        HoldingMergeRaise(t);
        HoldingRules.Merge(t, ta, t.Subs[2].Entity, 140, false, 5);
        Check(t.MembersOf(ta) == 3 && t.Companies() == 1, "holding demerger: three businesses merge into one company one after the other");
        HoldingRules.Leave(t, "Shop~2");
        Check(t.MembersOf(ta) == 2 && !t.Entity(ta).Members.Contains("Shop~2"), "holding demerger: a business that is no longer the player's leaves its merged company");
        Check(HoldingRules.Demerge(t, ta, 200) == 0 && t.Companies() == 2, "holding demerger: businesses of one culture lose no mood in a split");
    }

    private static void HoldingSynergyChecks()
    {
        // Capture bounds.
        bool bounds = true;
        for (int companies = 1; companies <= 24; companies++)
        {
            HoldingFile f = HoldingGroup(companies);
            foreach (bool strained in new[] { false, true })
            {
                f.Strained = strained;
                int cap = HoldingRules.Capture(f, 100);
                bounds &= cap >= HoldingCatalogue.CaptureLeast && cap <= HoldingCatalogue.CaptureMost;
            }
        }
        Check(bounds, "holding synergy: the capture stays between 400 and 1100 for every group from one company to twenty-four, strained or not");
        // Hosting: the rate a linked firm pays stays between 450 and 650 for every capture.
        bool hosting = true, never = true;
        for (int companies = 1; companies <= 24; companies++)
        {
            HoldingFile f = HoldingGroup(Math.Max(2, companies));
            for (int course = 0; course < 3; course++)
            {
                f.Course = (Course)course;
                f.CourseUntil = 1000;
                int off = HoldingRules.HostingOffAt(f, "Shop~1", 100);
                int rate = Math.Max(HoldingCatalogue.HostingLeast, HoldingCatalogue.HostingOwn - off);
                hosting &= rate >= 450 && rate <= 650 && off > 0;
            }
        }
        HoldingFile lone = HoldingGroup(1);
        never &= HoldingRules.HostingOffAt(lone, "Shop~1", 100) == 0 && HoldingRules.HostingOffAt(HoldingGroup(3, false), "Shop~1", 100) == 0 && HoldingRules.HostingOffAt(null, "Shop~1", 100) == 0
                 && HoldingRules.HostingOffAt(HoldingGroup(3), "Nowhere~1", 100) == 0;
        HoldingFile away = HoldingGroup(3);
        away.State = GroupState.Unseated;
        never &= HoldingRules.HostingOffAt(away, "Shop~1", 100) == 0;
        Check(hosting && never, "holding synergy: a linked firm's hosting is between 45% and 65% of the list price, and a firm with no link, a lone business, a group without a seat or none pays the plain rate");
        HoldingFile full = HoldingGroup(3);
        Check(HoldingRules.HostingOffAt(full, "Shop~1", 100) == 100 && HoldingCatalogue.HostingOwn - HoldingRules.HostingOffAt(full, "Shop~1", 100) == 550, "holding synergy: at full capture a linked firm pays 55% instead of 65%");
        Check(HoldingCatalogue.HostingOwn == InfraCatalogue.OwnHostingShare && HoldingCatalogue.HostingLeast == InfraCatalogue.GroupHostingLeast && HoldingCatalogue.SupplyOff == SupplierCatalogue.VolumeOff2,
            "holding synergy: the numbers the group keeps of the cloud and the suppliers are theirs");
        // Linked: both pooled, or one company; an out of the pool business is linked to nobody.
        HoldingFile p = HoldingGroup(3);
        p.Subs[2].InPool = false;
        Check(HoldingRules.Linked(p, "Shop~1", "Shop~2") && !HoldingRules.Linked(p, "Shop~1", "Shop~3") && !HoldingRules.Linked(p, "Shop~1", "Shop~1") && !HoldingRules.Linked(p, "Shop~1", "Nowhere~1")
              && !HoldingRules.HasLink(p, "Shop~3") && HoldingRules.HasLink(p, "Shop~1") && HoldingRules.Linked(p, "Shop~2", "Shop~1"), "holding synergy: two pooled businesses are linked, a business outside the pool is linked to nobody, and the link is the same both ways");
        p.Subs[2].Entity = p.Subs[0].Entity;
        Check(HoldingRules.Linked(p, "Shop~1", "Shop~3") && HoldingRules.HasLink(p, "Shop~3"), "holding synergy: members of one company are linked whatever the pool says");
        Check(HoldingRules.LinkShare(p, "Shop~1", "Shop~2", 100) == 1000 && HoldingRules.LinkShare(p, "Shop~1", "Nowhere~1", 100) == 0 && HoldingRules.LinkShare(null, "a", "b", 1) == 0,
            "holding synergy: the share that passes between linked businesses is the capture, and none passes between others");
        // Cover: at most a quarter off, only in a merged company.
        bool cover = true;
        for (int members = 1; members <= HoldingCatalogue.EntityMost; members++)
        {
            HoldingFile c = HoldingMerged(0, 0, 0, 0);
            HoldingMergeRaise(c);
            for (int i = 1; i < members; i++)
            {
                c.Subs[i].Entity = c.Subs[0].Entity;
            }
            foreach (int course in new[] { 0, 1, 2 })
            {
                c.Course = (Course)course;
                c.CourseUntil = 1000;
                int cut = HoldingRules.CoverCutAt(c, "Shop~1", 100);
                cover &= cut >= 0 && cut <= HoldingCatalogue.CoverGroupMost && (members == 1 ? cut == 0 : cut > 0);
            }
        }
        HoldingFile three = HoldingMerged(0, 0, 0);
        HoldingMergeRaise(three);
        three.Subs[1].Entity = three.Subs[2].Entity = three.Subs[0].Entity;
        Check(cover && HoldingRules.CoverCutAt(three, "Shop~2", 100) == 160 && HoldingRules.CoverCutAt(three, "Nowhere~1", 100) == 0 && HoldingRules.CoverCutAt(null, "Shop~1", 100) == 0,
            "holding synergy: a merged company's premiums fall 8% for each further business, at most a quarter, and those of a business in no merged company not at all");
        HoldingFile four = HoldingMerged(0, 0, 0, 0);
        HoldingMergeRaise(four);
        for (int i = 1; i < 4; i++)
        {
            four.Subs[i].Entity = four.Subs[0].Entity;
        }
        four.Course = Course.Integrate;
        four.CourseUntil = 1000;
        Check(HoldingRules.CoverCutAt(four, "Shop~1", 100) == HoldingCatalogue.CoverGroupMost, "holding synergy: even at the most capture four businesses take a quarter off and no more");
        // The licence: the first business stands for the others.
        HoldingFile lic = HoldingMerged(0, 0, 0);
        HoldingMergeRaise(lic);
        int la = lic.Subs[0].Entity;
        HoldingRules.Merge(lic, la, lic.Subs[1].Entity, 100, false, 1);
        Check(HoldingRules.LicenceLeadOf(lic, "Shop~2") == "Shop~1" && HoldingRules.LicenceLeadOf(lic, "Shop~1") == null && HoldingRules.LicenceLeadOf(lic, "Shop~3") == null
              && HoldingRules.LicenceLeadOf(lic, "Nowhere~1") == null && HoldingRules.LicenceLeadOf(null, "Shop~2") == null,
            "holding synergy: in a merged company the first business's licence stands for the others', and for no business outside it");
        // Cross-promotion: at most 5.5% of a campaign's own lift, whole per cent never more than the campaign.
        bool halo = true;
        for (int percent = 0; percent <= 60; percent++)
        {
            for (int share = 0; share <= 1100; share += 100)
            {
                long mille = HoldingRules.HaloMille(percent, share);
                halo &= mille >= 0 && mille <= percent * 55L && (mille + 500) / 1000 <= percent;
            }
        }
        Check(halo && HoldingRules.HaloMille(20, 1000) == 1000 && HoldingRules.HaloMille(0, 1000) == 0 && HoldingRules.HaloMille(20, 0) == 0 && HoldingRules.HaloMille(-5, 1000) == 0,
            "holding synergy: a linked campaign lifts its neighbours by 5% of its own percent at most 5.5%, none when it runs nowhere");
        Check(HoldingCatalogue.HaloBp == 500 && Regex.IsMatch(ModSource(@"Economy\Company\CompanyDirector.Effects.cs"), @"HaloBp\s*=\s*500;"), "holding synergy: the company's own halo number is the group's");
    }

    private static void HoldingSupplyChecks()
    {
        // Pooled purchasing in the supplier engine: only the same supplier's running contracts, only at linked businesses, counted by the share given.
        string other = "Other%20Street~3", third = "Third%20Street~9";
        var w = new SupplyWorld();
        SupplierState s = CalmState();
        RealLifeOverhaul.Suppliers.Contract mine = SupplierEngine.Sign(s, w, 1, SupplyShop, "Shop", 4, 2, out Refusal why);
        Check(mine != null && why == Refusal.None, "holding purchasing: a contract at one business is signed");
        long own = SupplierEngine.MarketValue(mine, w);
        Check(SupplierEngine.GroupValue(s, w, 1, other) == 0, "holding purchasing: with no link the supplier's contracts at other businesses count for nothing");
        w.GroupShares = new Dictionary<string, int> { { other + ">" + SupplyShop, 1000 } };
        Check(SupplierEngine.GroupValue(s, w, 1, other) == own, "holding purchasing: a linked business's contract with the same supplier counts whole at full capture (" + own + ")");
        w.GroupShares[other + ">" + SupplyShop] = 800;
        Check(SupplierEngine.GroupValue(s, w, 1, other) == own * 800 / 1000, "holding purchasing: and by the capture when it is less");
        Check(SupplierEngine.GroupValue(s, w, 2, other) == 0 && SupplierEngine.GroupValue(s, w, 1, SupplyShop) == 0, "holding purchasing: another supplier's contracts count for nothing, and a business's own are not counted twice");
        Check(SupplierEngine.GroupValue(s, w, 1, third) == 0, "holding purchasing: a business not linked to it counts nothing");
        // An offer at the second business: the tiers take the pooled value; the discount never falls, and the signing counts what the link took off.
        var q = new Quote();
        w.GroupShares = null;
        SupplierEngine.Offer(s, w, 1, other, 4, 2, q);
        int plain = q.Discount;
        Check(q.GroupOff == 0, "holding purchasing: an offer with no link takes nothing off for it");
        w.GroupShares = new Dictionary<string, int> { { other + ">" + SupplyShop, 1000 } };
        SupplierEngine.Offer(s, w, 1, other, 4, 2, q);
        Check(q.Discount >= plain && q.Discount - plain == q.GroupOff && q.GroupOff >= 0, "holding purchasing: the pooled value only ever adds to the discount (" + plain + " to " + q.Discount + ")");
        // A big linked neighbour: twenty contracts of the same supplier at other places, all linked, lift the tier of a business whose own order is under the top one.
        SupplierState crowd = CalmState();
        var links = new Dictionary<string, int>();
        for (int i = 0; i < 20; i++)
        {
            var c = new RealLifeOverhaul.Suppliers.Contract { Id = 500 + i, Supplier = 1, Place = "Crowd~" + i, Weeks = 4 };
            foreach (ContractLine line in mine.Lines)
            {
                c.Lines.Add(new ContractLine { Item = line.Item, Kind = line.Kind, Units = line.Units, Mills = line.Mills });
            }
            crowd.Contracts.Add(c);
            links[other + ">" + c.Place] = 1000;
        }
        var linked = new SupplyWorld { GroupShares = links };
        var alone = new SupplyWorld();
        var qa = new Quote();
        var qb = new Quote();
        SupplierEngine.Offer(crowd, alone, 1, other, 4, 2, qa);
        SupplierEngine.Offer(crowd, linked, 1, other, 4, 2, qb);
        long pooledValue = SupplierEngine.GroupValue(crowd, linked, 1, other);
        int expected = SupplierRules.Discount(qb.Weeks, qb.MarketValue + pooledValue, qb.Min, linked.Credit, 0);
        bool topAlready = qa.MarketValue >= qa.Min * SupplierCatalogue.VolumeFrom2;
        Check(qa.Why == Refusal.None && qb.Why == Refusal.None && qa.GroupOff == 0 && qb.Discount == Math.Max(qa.Discount, expected) && qb.GroupOff == qb.Discount - qa.Discount && (topAlready || qb.GroupOff > 0),
            "holding purchasing: twenty linked contracts lift a business to the top volume step, the discount is the supplier's own rule on the pooled value (" + qa.Discount + " to " + qb.Discount + ")");
        Check(qb.Discount - qa.Discount <= SupplierCatalogue.VolumeOff2 && qb.Value <= qa.Value, "holding purchasing: the link adds at most the larger volume step, and the offer costs no more for it");
        long saved = 0;
        var signer = new SupplyWorld { GroupShares = new Dictionary<string, int> { { other + ">" + SupplyShop, 1000 } } };
        SupplierState sg = CalmState();
        RealLifeOverhaul.Suppliers.Contract first = SupplierEngine.Sign(sg, signer, 1, SupplyShop, "Shop", 4, 2, out Refusal firstWhy);
        RealLifeOverhaul.Suppliers.Contract second = SupplierEngine.Sign(sg, signer, 1, other, "Other", 4, 2, out Refusal secondWhy);
        saved = signer.GroupSavedCents;
        Check(first != null && firstWhy == Refusal.None && (second == null ? secondWhy != Refusal.None && saved == 0 : saved >= 0), "holding purchasing: signing counts what the link took off, and nothing is counted for a refusal (" + saved + ")");
        Check(q.GroupOff >= 0 && q.GroupOff <= SupplierCatalogue.VolumeOff2, "holding purchasing: the link adds at most the larger volume step");
        var copy = new Quote();
        SupplierEngine.Offer(crowd, linked, 1, other, 4, 2, copy);
        Check(copy.Discount == qb.Discount && copy.GroupOff == qb.GroupOff, "holding purchasing: the same offer asked twice is the same");
    }

    private static void HoldingPrinterChecks()
    {
        // 80 seeded groups of two to twelve companies, with random pairings and results: the benefit of a day never goes above its cap, and a group of unrelated companies loses to its head office.
        bool capped = true, unlinkedZero = true, monotone = true;
        long worstShare = 0;
        for (int seed = 1; seed <= 80; seed++)
        {
            var rnd = new Random(seed * 7919);
            int n = 2 + rnd.Next(11);
            var f = new HoldingFile { Seed = seed };
            var profiles = new SynergyProfile[n];
            for (int i = 0; i < n; i++)
            {
                string place = "Co~" + (i + 1);
                HoldingRules.Register(f, place, "Co " + (i + 1), rnd.Next(5), 10, 50000, HowCame.Own, rnd.Next(3) > 0);
                profiles[i] = new SynergyProfile
                {
                    Place = place, Takings = 500 + rnd.Next(20000), Hosting = rnd.Next(4000), Supply = rnd.Next(8000), Premiums = rnd.Next(500), CampaignPercent = rnd.Next(4) == 0 ? 5 + rnd.Next(30) : 0
                };
            }
            HoldingRules.Seat(f, "Main~1", 100);
            for (int i = 0; i < 3; i++)
            {
                if (f.Concerns.Count >= 2)
                {
                    int a = f.Concerns[rnd.Next(f.Concerns.Count)].Id, b = f.Concerns[rnd.Next(f.Concerns.Count)].Id;
                    if (a != b && f.MembersOf(a) + f.MembersOf(b) <= HoldingCatalogue.EntityMost)
                    {
                        HoldingRules.Merge(f, a, b, 100 + i, rnd.Next(2) == 0, 10);
                    }
                }
            }
            for (int c = 0; c < 3; c++)
            {
                f.Course = (Course)c;
                f.CourseUntil = 1000;
                long linkedTakings = 0;
                for (int i = 0; i < n; i++)
                {
                    linkedTakings += HoldingRules.HasLink(f, profiles[i].Place) ? profiles[i].Takings : 0;
                }
                long benefit = HoldingRules.Benefit(f, profiles, n, 120);
                capped &= benefit >= 0 && benefit <= linkedTakings * HoldingCatalogue.SynergyCapBp / 10000;
                worstShare = Math.Max(worstShare, linkedTakings > 0 ? benefit * 10000 / linkedTakings : 0);
                unlinkedZero &= linkedTakings > 0 || benefit == 0;
            }
            // More capture never lowers a day's benefit.
            f.Course = Course.Trim;
            f.CourseUntil = 1000;
            long trim = HoldingRules.Benefit(f, profiles, n, 120);
            f.Course = Course.Integrate;
            long push = HoldingRules.Benefit(f, profiles, n, 120);
            monotone &= push >= trim;
        }
        Check(capped && worstShare <= HoldingCatalogue.SynergyCapBp, "holding printer: over 80 seeded groups of two to twelve companies a day's synergies never pass 6% of the linked businesses' takings (worst " + worstShare / 100.0 + "%)");
        Check(unlinkedZero && monotone, "holding printer: businesses with no link save nothing, and pushing the group never lowers what it saves");
        // Twelve companies that are out of the pool and not merged: nothing is saved and the head office is all cost.
        var loose = new HoldingFile { Seed = 3 };
        var rows = new SynergyProfile[12];
        for (int i = 0; i < 12; i++)
        {
            HoldingRules.Register(loose, "Loose~" + (i + 1), "Loose " + (i + 1), i % 5, 10, 50000, HowCame.Own, false);
            rows[i] = new SynergyProfile { Place = "Loose~" + (i + 1), Takings = 3000, Hosting = 400, Supply = 900, Premiums = 80, CampaignPercent = 10 };
        }
        HoldingRules.Seat(loose, "Main~1", 100);
        long head = HoldingRules.HeadCost(loose, 120, PriceRules.Start);
        Check(HoldingRules.Benefit(loose, rows, 12, 120) == 0 && HoldingRules.Benefit(loose, rows, 12, 120) - head < 0 && head == 12L * HoldingCatalogue.HeadDay * 16 / 10,
            "holding printer: twelve unrelated companies save nothing against a head office of " + head + " a day, so they lose money");
        // Twelve companies in the pool lose to it too when their lines are thin: the span's cost is real.
        var pooled = new HoldingFile { Seed = 4 };
        var thin = new SynergyProfile[12];
        for (int i = 0; i < 12; i++)
        {
            HoldingRules.Register(pooled, "Pool~" + (i + 1), "Pool " + (i + 1), i % 5, 10, 50000, HowCame.Own, true);
            thin[i] = new SynergyProfile { Place = "Pool~" + (i + 1), Takings = 600, Hosting = 0, Supply = 60, Premiums = 10, CampaignPercent = 0 };
        }
        HoldingRules.Seat(pooled, "Main~1", 100);
        long thinBenefit = HoldingRules.Benefit(pooled, thin, 12, 120), thinHead = HoldingRules.HeadCost(pooled, 120, PriceRules.Start);
        Check(thinBenefit < thinHead, "holding printer: twelve thin companies in the pool still lose to a head office that has grown with their number (" + thinBenefit + " against " + thinHead + ")");
        // Three well matched companies gain: a merged pair with a tech firm of heavy hosting, and a third in the pool.
        var good = new HoldingFile { Seed = 5 };
        var plan = new SynergyProfile[3];
        for (int i = 0; i < 3; i++)
        {
            HoldingRules.Register(good, "Good~" + (i + 1), "Good " + (i + 1), 2, 10, 80000, HowCame.Own, true);
            plan[i] = new SynergyProfile { Place = "Good~" + (i + 1), Takings = 6000, Hosting = 900, Supply = 1500, Premiums = 120, CampaignPercent = i == 0 ? 20 : 0 };
        }
        HoldingRules.Seat(good, "Main~1", 100);
        HoldingRules.Merge(good, good.Subs[0].Entity, good.Subs[1].Entity, 100, false, 10);
        long gain = HoldingRules.Benefit(good, plan, 3, 140), cost = HoldingRules.HeadCost(good, 140, PriceRules.Start);
        Check(gain > cost && gain <= 18000L * HoldingCatalogue.SynergyCapBp / 10000, "holding printer: three well matched companies gain " + gain + " a day against a head office of " + cost);
        Check(HoldingRules.Benefit(null, plan, 3, 1) == 0 && HoldingRules.Benefit(good, plan, 0, 140) == 0, "holding printer: no group and no businesses save nothing");
    }

    private static void HoldingMergeSaveChecks()
    {
        HoldingFile f = HoldingMerged(0, 2, 4);
        HoldingMergeRaise(f);
        HoldingRules.Merge(f, f.Subs[0].Entity, f.Subs[1].Entity, 120, true, 9876);
        HoldingRules.PutDraft(f, (int)DraftKind.Merge, "Shop~1", "A and B", 17000, 120, f.Subs[0].Entity, f.Subs[2].Entity);
        f.Add(LogKind.Merged, 120, "Shop 1 + Shop 2", 17000, 2);
        f.Add(LogKind.Clash, 126, "Shop 1", 4, 1);
        string line = HoldingStore.Write(f);
        HoldingFile back = HoldingStore.Read(line, out _);
        HoldingEntity e = back != null ? back.Entity(f.Subs[0].Entity) : null;
        Check(back != null && HoldingStore.Write(back) == line && e != null && e.IntegrationDay == 9876 && e.IntegrationEnd == 120 + 60 && e.ClashDistance == 2 && e.TownHall && e.LastMerge == 120 && e.Members.Count == 2,
            "holding merger save: a merged company, its integration, its clash and its paper come back as they went in, written twice the same");
        Check(back.Draft.Kind == DraftKind.Merge && back.Draft.A == f.Subs[0].Entity && back.Draft.B == f.Subs[2].Entity && back.Log[back.Log.Count - 1].Kind == LogKind.Clash, "holding merger save: the merger paper and the new kinds of the log read back");
        // An old line: an entity with ten fields, and no integration a day (nor the day its boards' talks rest to, which came after it).
        string old = Regex.Replace(line, @"\|9876\|0(?=[;\^])", string.Empty);
        HoldingFile older = HoldingStore.Read(old, out _);
        Check(old != line && older != null && older.Entity(f.Subs[0].Entity).IntegrationDay == 0 && older.Entity(f.Subs[0].Entity).ClashDistance == 2 && older.Subs.Count == 3,
            "holding merger save: a line from before the integration's daily cost loads, with nothing owed");
        // A line from before the boards' talks: the integration a day is there, the talks' rest is not.
        string before = Regex.Replace(line, @"(\|9876)\|0(?=[;\^])", "$1");
        HoldingFile earlier = HoldingStore.Read(before, out _);
        Check(before != line && earlier != null && earlier.Entity(f.Subs[0].Entity).IntegrationDay == 9876 && earlier.Entity(f.Subs[0].Entity).TalksRest == 0 && earlier.Talks == null
              && earlier.Subs.Count == 3, "holding merger save: a line from before the boards' talks loads, with the integration owed, no rest and no talks");
        // Damaged numbers and a company that disagrees with its businesses.
        string torn = line.Replace("|9876", "|-5");
        HoldingFile clamped = HoldingStore.Read(torn, out _);
        Check(clamped != null && clamped.Entity(f.Subs[0].Entity).IntegrationDay == 0, "holding merger save: a negative integration is nothing");
        HoldingFile disagree = HoldingStore.Read(line.Replace("Shop~1,Shop~2", "Shop~1,Shop~3,Shop~9"), out _);
        HoldingEntity de = disagree != null ? disagree.Entity(f.Subs[0].Entity) : null;
        Check(de != null && de.Members.Contains("Shop~1") && de.Members.Contains("Shop~2") && !de.Members.Contains("Shop~3") && !de.Members.Contains("Shop~9"),
            "holding merger save: a company's member list is put right by its businesses, which are the truth");
        // Moved: the merged company follows a business that moves.
        Check(f.Moved("Shop~2", "New~2", false) >= 2 && f.Entity(f.Subs[0].Entity).Members.Contains("New~2") && f.Sub("New~2") != null, "holding merger save: a business of a merged company that moves is followed in its company");
        // A newer line with another field on a company is still read.
        HoldingFile newer = HoldingStore.Read(line.Replace("|9876", "|9876|77|x"), out _);
        Check(newer != null && newer.Entity(f.Subs[0].Entity).IntegrationDay == 9876, "holding merger save: fields a later version adds to a company are skipped");
    }

    private static void HoldingMergeSourceChecks()
    {
        string firms = ModSource(@"Tech\TechDirector.Firms.cs");
        Check(firms.Contains("private int HostingRate(string place)") && firms.Contains("TechBridges.GroupHostingAt(place)") && !Regex.IsMatch(firms, @"HostingRate\(\)")
              && Regex.Matches(firms, @"HostingRate\(file\.Place\)").Count >= 3, "holding source: the hosting rate is asked by place at every site and takes the group's link off");
        string engine = ModSource(@"Suppliers\SupplierEngine.cs");
        Check(engine.Contains("GroupValue(s, w, q.Supplier, place)") && engine.Contains("q.MarketValue + group") && engine.Contains("int GroupShare(string place, string other)"), "holding source: the supplier's volume tiers count the linked businesses' orders");
        string company = ModSource(@"Economy\Company\CompanyDirector.Effects.cs") + ModSource(@"Economy\Company\CompanyDirector.Cover.cs") + ModSource(@"Economy\Company\CompanyDirector.Licences.cs");
        Check(company.Contains("CompanyBridges.LinkedPlacesAt") && company.Contains("CompanyBridges.CoverCutAt(shop.File.Place)") && company.Contains("CompanyBridges.LicenceLeadAt(place)") && company.Contains("LicenceFeeFor("),
            "holding source: the company's footfall, premiums and licence fees ask the group");
        string licences = ModSource(@"Economy\Company\CompanyApp.Licences.cs");
        Check(licences.Contains("_director.LicenceFeeFor(") && !licences.Contains("LicenceRules.Fee(kind, _director.Index)"), "holding source: the licence's page shows the fee that will be charged");
        string links = ModSource(@"Wiring\Wiring.HoldingLinks.cs");
        foreach (string bridge in new[] { "CompanyBridges.LinkedPlaces", "CompanyBridges.CoverCut", "CompanyBridges.LicenceLead", "TechBridges.GroupHosting", "SupplierBridges.GroupShare", "HoldingBridges.Investors", "HoldingBridges.IsTech",
                                          "HoldingBridges.CloudUp" })
        {
            Check(links.Contains(bridge + " ="), "holding source: " + bridge + " is connected in the wiring");
        }
        foreach (string bridge in new[] { "CompanyBridges.LinkedPlaces = null", "CompanyBridges.CoverCut = null", "CompanyBridges.LicenceLead = null", "TechBridges.GroupHosting = null", "SupplierBridges.GroupShare = null" })
        {
            Check(links.Contains(bridge), "holding source: " + bridge.Replace(" = null", string.Empty) + " is let go in the wiring");
        }
        string merge = ModSource(@"Economy\Holding\HoldingDirector.Merge.cs");
        string actsFor = MemberText(merge, "private static bool ActsFor");
        Check(actsFor.Contains("Settings.EconomyHolding") && actsFor.Contains("GoingPublic.InSession") && actsFor.Contains("_running") && actsFor.Contains("_broken"),
            "holding source: every synergy a feature asks is neutral with the option off, in a shared game, after a fault and while the group is not running");
        Check(Regex.IsMatch(merge, @"public static int HostingOff\(string place\)[^}]*ActsFor") && Regex.IsMatch(merge, @"public static int CoverCut\(string place\)[^}]*ActsFor") && Regex.IsMatch(merge, @"public static int LinkShare\([^}]*ActsFor")
              && Regex.IsMatch(merge, @"public static string LicenceLead\(string place\)[^}]*ActsFor"), "holding source: the four synergy hooks each check that the group acts");
        string day = ModSource(@"Economy\Holding\HoldingDirector.Day.cs");
        Check(day.Contains("ClashDays(prev, day)") && day.Contains("IntegrationDay(prev, day)") && day.Contains("RollSaved()"), "holding source: the day runs the clash's Mondays and the integration's cost");
        string deals = ModSource(@"Economy\Holding\HoldingDirector.Deals.cs");
        Check(deals.Contains("SignMerge(d, now, hallFee, hall, day, out pairs)") && deals.Contains("SignDemerge(d, now, hallFee, hall, day, out pairs)") && deals.Contains("Refuse.Ineligible"),
            "holding source: a merger and a demerger are signed at the desk by the same session as every paper, and checked again there");
        string game = ModSource(@"Economy\Holding\HoldingGame.cs");
        Check(game.Contains("MergeKey") && game.Contains("IntegrationKey") && game.Contains("DemergeKey"), "holding source: the merger, its integration and the demerger are lines of their own");
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(mod.Contains("reallife_hold_test_merge") && mod.Contains("reallife_hold_test_demerge"), "holding source: the two test tools are in Options, Tests");
        string tech = ModSource(@"Tech\TechDirector.Firms.cs");
        Check(tech.Contains("HasInvestors(string place)") && tech.Contains("StartupMoney.IsInvestor"), "holding source: a firm with investors says so to the group");
        // The facts the pages show are filled for the Synergies tab and the merger lists, and the tab is on both interfaces.
        string pages = ModSource(@"Ui\Ventures\HoldingPages.cs"), app = ModSource(@"Economy\Holding\HoldingApp.Pages.cs"), appMain = ModSource(@"Economy\Holding\HoldingApp.cs");
        Check(pages.Contains("TabSynergies") && pages.Contains("Synergies(m, f, w, hw)") && app.Contains("Synergies(InfoBox box)") && appMain.Contains("reallife_hold_tab_synergies") && pages.Contains("DraftMerge(a, b)")
              && app.Contains("HoldingActions.DraftMerge"), "holding source: the Synergies tab and the merger lists are on both interfaces and press the same calls");
    }

    private static void HoldingMergeTextChecks()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        Check(en != null, "holding merger texts: en.json is read");
        if (en == null)
        {
            return;
        }
        HoldingWords words = (key, pairs) =>
        {
            string said = en.TryGetValue(key, out string v) ? v : "?" + key;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                said = said.Replace("{" + pairs[i] + "}", pairs[i + 1]);
            }
            return said;
        };
        Func<long, string> money = n => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        bool clean = true;
        foreach (MergeWhy why in Enum.GetValues(typeof(MergeWhy)))
        {
            string said = HoldingView.MergeWhyWord(new HoldingPartner { Why = why, Rest = 12 }, words);
            clean &= why == MergeWhy.Ok ? said == null : !string.IsNullOrEmpty(said) && !said.Contains("{") && !said.StartsWith("?");
        }
        foreach (DemergeWhy why in Enum.GetValues(typeof(DemergeWhy)))
        {
            string said = HoldingView.DemergeWhyWord(new HoldingSubFacts { DemergeWhy = why, DemergeWait = 4 }, words);
            clean &= why == DemergeWhy.Ok ? said == null : !string.IsNullOrEmpty(said) && !said.Contains("{") && !said.StartsWith("?");
        }
        Check(clean, "holding merger texts: every reason two companies cannot merge, and a company cannot be split, is said and nothing is said when they can");
        string line = HoldingView.PartnerLine(new HoldingPartner { Culture = "Retail", Members = 2, Distance = 1, Fee = 18000, Daily = 200, Saved = 24 }, words, money);
        Check(line == "Retail, 2 businesses. Culture distance 1. The merger costs 18,000, then 200 a day for 60 days. One head office saves 24 a day.", "holding merger texts: a partner's line gives the kind, the distance, the fee, the integration and the saving (" + line + ")");
        bool synergies = true;
        for (int kind = 0; kind < 4; kind++)
        {
            foreach (bool on in new[] { false, true })
            {
                var s = new HoldingSynergyFacts { Kind = kind, Active = on, Count = 3, Param = kind == 0 ? 550 : 50, Last = 40, Total = 900 };
                string now = HoldingView.SynergyNow(s, words), saved = HoldingView.SynergySaved(s, words, money);
                synergies &= now.Length > 0 && !now.Contains("{") && !now.StartsWith("?") && saved.Length > 0 && !saved.Contains("{") && !saved.StartsWith("?");
            }
        }
        Check(synergies, "holding merger texts: each of the four synergies says what it does, active or not, and what it saved");
        Check(HoldingView.SynergyNow(new HoldingSynergyFacts { Kind = 0, Active = true, Count = 2, Param = 550 }, words).StartsWith("Your cloud sells 2 linked tech firms hosting at 55% of the list price instead of 65%."),
            "holding merger texts: the hosting line says 55% instead of 65% at full capture");
        Check(HoldingView.DraftWhat(new HoldingFacts { DraftKind = DraftKind.Merge, DraftLabel = "A and B" }, words) == "Merge A and B" && HoldingView.DraftWhat(new HoldingFacts { DraftKind = DraftKind.Demerge, DraftLabel = "A" }, words).Contains("A"),
            "holding merger texts: the paper in the tray says which companies it merges or splits");
        Check(HoldingView.WhyWord(new HoldingFacts { DraftWhy = Refuse.Ineligible }, words) != null && HoldingView.ClashWord(new HoldingSubFacts { ClashLeft = 12 }, words).Contains("12") && HoldingView.ClashWord(new HoldingSubFacts(), words) == null,
            "holding merger texts: a paper the rules no longer allow, and a clash that is running, are said");
        var facts = new HoldingFacts { Capture = 800, ClashLoss = 200, SpanLoss = 30, Strained = true };
        Check(HoldingView.CaptureLowered(facts, words).Contains("culture clash") || HoldingView.CaptureLowered(facts, words).Contains("clash"), "holding merger texts: what lowers the capture is named, the clash and the strain among it");
        bool lengths = true, notices = true;
        foreach (KeyValuePair<string, string> kv in en)
        {
            if (kv.Key.StartsWith("reallife_hold_sign_merge") || kv.Key.StartsWith("reallife_hold_sign_demerge") || kv.Key == "reallife_hold_note_clash" || kv.Key == "reallife_hold_note_integration_unpaid"
                || kv.Key.StartsWith("reallife_hold_merge_why_") || kv.Key.StartsWith("reallife_hold_demerge_why_") || kv.Key.StartsWith("reallife_hold_test_"))
            {
                lengths &= kv.Value.Length <= 240;
                notices &= !kv.Value.Contains("{{");
            }
        }
        Check(lengths && notices, "holding merger texts: every notice of a merger and a demerger is at most 240 characters");
        foreach (string key in new[] { "reallife_transaction_holding_merge", "reallife_transaction_holding_integration", "reallife_transaction_holding_demerge" })
        {
            Check(en.ContainsKey(key) && en.ContainsKey(key + "_label") && en[key].Contains("{name}"), "holding merger texts: " + key + " has its label and names the business");
        }
        string guide = en["reallife_guide_economy_holding"];
        string facts2 = System.IO.File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(HoldingSources()[0]), "HoldingGuide.cs"));
        var unfilled = new List<string>();
        foreach (Match m in Regex.Matches(guide, @"\{(hold_[a-z_]+)\}"))
        {
            if (!facts2.Contains("\"" + m.Groups[1].Value + "\""))
            {
                unfilled.Add(m.Groups[1].Value);
            }
        }
        Check(unfilled.Count == 0 && guide.Contains("# Mergers") && guide.Contains("# The clash") && guide.Contains("# Demergers") && guide.Contains("# Synergies") && guide.Contains("<b>Synergies</b>"),
            "holding merger texts: the Guide page explains the merger, the clash, the demerger and the four synergies with every figure filled (" + (unfilled.Count > 0 ? unfilled[0] : "all") + ")");
    }
}
