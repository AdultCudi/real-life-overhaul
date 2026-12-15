using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Tech;

// Checks for the holding company's group and pool (run with --holding): the requirements at each boundary, the pool's ledger over ninety days, the cover and the strain, what the
// cover changes in the company layer and the tech firms' acqui-hire test, the head office's cost by companies, the span, the capture, the board, the seat, the paper in the tray and
// its quote, the save's line (a round trip, an old line, a newer one, damaged numbers, a business that moves), the sources (no Update, every key there, the rules of the texts)
// and the time a day of the biggest group takes.
internal static partial class Program
{
    private static void HoldingAll()
    {
        Small50Holding();
        HoldingUnlockChecks();
        HoldingPoolChecks();
        HoldingStrainChecks();
        HoldingCoverChecks();
        HoldingHeadChecks();
        HoldingCaptureChecks();
        HoldingBoardChecks();
        HoldingSeatChecks();
        HoldingDraftChecks();
        HoldingSaveChecks();
        HoldingMergeAll();
        HoldingDealAll();
        HoldingSourceChecks();
        HoldingTextChecks();
        HoldingTimingChecks();
    }

    /// <summary>A seated group of so many businesses, each its own company, in the pool or out of it, signed on a day.</summary>
    private static HoldingFile HoldingGroup(int subs, bool pooled = true, int day = 100)
    {
        var f = new HoldingFile { Seed = 7 };
        HoldingRules.Seat(f, "Main~1", day);
        for (int i = 0; i < subs; i++)
        {
            HoldingRules.Register(f, "Shop~" + (i + 1), "Shop " + (i + 1), i % 5, day, 60000, HowCame.Own, pooled);
        }
        return f;
    }

    /// <summary>One morning: every subsidiary has a result, and the group's day runs.</summary>
    private static GroupDay HoldingMorning(HoldingFile f, int day, long result)
    {
        for (int i = 0; i < f.Subs.Count; i++)
        {
            f.Subs[i].Seen = true;
            f.Subs[i].Result = result;
        }
        return HoldingRules.StepDay(f, day);
    }

    private static void HoldingUnlockChecks()
    {
        var met = new UnlockInputs { Shops = 4, Takings = 120000, HasHq = true, Workstations = 2, Diploma = true, Question = false, TaxLate = false, InSession = false };
        Check(HoldingRules.Unlock(met, PriceRules.Start).All, "holding: four businesses with 120,000 of takings, an HQ with two workstations and its diploma meet every requirement");
        UnlockInputs three = met;
        three.Shops = 3;
        Check(!HoldingRules.Unlock(three, PriceRules.Start).All && !HoldingRules.Unlock(three, PriceRules.Start).Shops && HoldingRules.Unlock(three, PriceRules.Start).Takings, "holding: three businesses are one short, and say so alone");
        UnlockInputs poor = met;
        poor.Takings = 119999;
        Check(!HoldingRules.Unlock(poor, PriceRules.Start).Takings && HoldingRules.Unlock(met, PriceRules.Start).Takings, "holding: 119,999 of takings is short and 120,000 is enough");
        Check(HoldingRules.NeedTakings(PriceRules.Start) == HoldingCatalogue.UnlockTakings && HoldingRules.NeedTakings(2000) == HoldingCatalogue.UnlockTakings * 2L
              && HoldingRules.IncorporateFee(PriceRules.Start) == HoldingCatalogue.IncorporateFee, "holding: the takings and the fee are written at the start's prices and follow the city's prices");
        UnlockInputs dear = met;
        dear.Takings = 200000;
        Check(!HoldingRules.Unlock(dear, 2000).Takings && HoldingRules.Unlock(dear, 1500).Takings, "holding: with prices up by half 200,000 is enough, with prices doubled it is not");
        UnlockInputs noHq = met;
        noHq.HasHq = false;
        UnlockInputs oneDesk = met;
        oneDesk.Workstations = 1;
        UnlockInputs noDiploma = met;
        noDiploma.Diploma = false;
        UnlockInputs question = met;
        question.Question = true;
        UnlockInputs late = met;
        late.TaxLate = true;
        UnlockInputs shared = met;
        shared.InSession = true;
        UnlockResult n = HoldingRules.Unlock(noHq, PriceRules.Start);
        Check(!n.All && !n.Hq && !n.Desks, "holding: with no HQ nothing is signed, and its workstations count for nothing");
        Check(!HoldingRules.Unlock(oneDesk, PriceRules.Start).All && !HoldingRules.Unlock(oneDesk, PriceRules.Start).Desks, "holding: one workstation is one short");
        Check(!HoldingRules.Unlock(noDiploma, PriceRules.Start).All && !HoldingRules.Unlock(noDiploma, PriceRules.Start).Diploma, "holding: without the HQ diploma the group is not signed");
        Check(!HoldingRules.Unlock(question, PriceRules.Start).All && !HoldingRules.Unlock(question, PriceRules.Start).Clear, "holding: a question of the investors' board open stops it");
        Check(!HoldingRules.Unlock(late, PriceRules.Start).All && !HoldingRules.Unlock(late, PriceRules.Start).Clear, "holding: a tax return waiting late stops it");
        Check(!HoldingRules.Unlock(shared, PriceRules.Start).All && !HoldingRules.Unlock(shared, PriceRules.Start).Session, "holding: in a Going Public session the group is not signed");
        Check(HoldingCatalogue.UnlockDays == 30 && HoldingCatalogue.UnlockShops == 4 && HoldingCatalogue.UnlockWorkstations == 2, "holding: the requirements are four businesses with thirty days of books and two workstations");

        // Joining: once, as a company of its own, up to the most.
        var f = new HoldingFile();
        HoldingSub s = HoldingRules.Register(f, "A~1", "A", 2, 10, 5000, HowCame.Own, true);
        Check(s != null && f.Subs.Count == 1 && f.Concerns.Count == 1 && s.Entity == f.Concerns[0].Id && f.Companies() == 1, "holding: a business joins as a company of its own");
        Check(HoldingRules.Register(f, "A~1", "A", 2, 10, 5000, HowCame.Own, true) == null && HoldingRules.Register(f, "", "x", 0, 1, 0, HowCame.Own, true) == null && f.Subs.Count == 1,
            "holding: a business joins once, and a place that is not there is not a business");
        var big = new HoldingFile();
        for (int i = 0; i < HoldingCatalogue.SubsMost + 5; i++)
        {
            HoldingRules.Register(big, "B~" + i, "B", 0, 1, 1, HowCame.Own, true);
        }
        Check(big.Subs.Count == HoldingCatalogue.SubsMost && big.Concerns.Count == HoldingCatalogue.SubsMost, "holding: a group keeps at most " + HoldingCatalogue.SubsMost + " businesses");
        Check(HoldingRules.Leave(f, "A~1") && f.Subs.Count == 0 && f.Concerns.Count == 0 && !HoldingRules.Leave(f, "A~1") && !HoldingRules.Leave(null, "x"), "holding: a business that leaves takes its company with it, once");
        HoldingSub clipped = HoldingRules.Register(new HoldingFile(), "C~1", "C", 99, 5, -50, HowCame.Own, false);
        Check(clipped.Culture == 4 && clipped.Value == 0, "holding: a culture out of range is the last and a value under zero is nothing");
    }

    private static void HoldingPoolChecks()
    {
        // Ninety days of seeded results: the pool is the sum of the last thirty days and never anything else.
        var rnd = new Random(5);
        HoldingFile f = HoldingGroup(4);
        var totals = new List<long>();
        bool ledger = true;
        for (int day = 101; day <= 190; day++)
        {
            long each = rnd.Next(-3000, 4000);
            HoldingMorning(f, day, each);
            totals.Add(each * 4);
            long sum = 0;
            for (int i = Math.Max(0, totals.Count - HoldingCatalogue.PoolWindow); i < totals.Count; i++)
            {
                sum += totals[i];
            }
            ledger &= f.Pool30() == sum;
        }
        Check(ledger, "holding: the pool is always the sum of the last thirty days of the pooled businesses' results over ninety seeded days");

        // A business out of the pool, or not read this morning, adds nothing.
        HoldingFile g = HoldingGroup(3);
        g.Subs[0].InPool = false;
        g.Subs[1].Seen = false;
        g.Subs[1].Result = 999;
        g.Subs[0].Seen = true;
        g.Subs[0].Result = 777;
        g.Subs[2].Seen = true;
        g.Subs[2].Result = 50;
        GroupDay o = HoldingRules.StepDay(g, 101);
        Check(o.Result == 50 && g.Pool30() == 50 && o.Pooled == 1, "holding: a business out of the pool, and one not read this morning, add nothing to the ledger");

        // Cover: on over zero, off at zero and under, off while strained.
        HoldingFile c = HoldingGroup(2);
        Check(!HoldingRules.CoverOn(c) && !HoldingRules.Covered(c, "Shop~1"), "holding: an empty ledger covers nothing (it stands at zero)");
        HoldingMorning(c, 101, 1);
        Check(HoldingRules.CoverOn(c) && HoldingRules.Covered(c, "Shop~1") && HoldingRules.Covered(c, "Shop~2") && !HoldingRules.Covered(c, "Nowhere~9"), "holding: a ledger over zero covers the pooled businesses and no others");
        c.Subs[1].InPool = false;
        Check(HoldingRules.Covered(c, "Shop~1") && !HoldingRules.Covered(c, "Shop~2"), "holding: a business out of the pool is not covered");
        c.Strained = true;
        Check(!HoldingRules.CoverOn(c) && !HoldingRules.Covered(c, "Shop~1"), "holding: a strained group covers nobody");
        c.Strained = false;
        HoldingMorning(c, 102, -2);
        Check(c.Pool30() == 0 && !HoldingRules.CoverOn(c), "holding: the cover goes when the ledger falls to zero or under (" + c.Pool30() + ")");
        c.State = GroupState.Unseated;
        Check(!HoldingRules.Covered(c, "Shop~1"), "holding: a group with no seat covers nobody");
        Check(HoldingRules.CoverAmount(HoldingGroup(2), "Shop~1") == 0, "holding: a business with nothing in the ledger leans on nothing");
        HoldingFile rich = HoldingGroup(2);
        HoldingMorning(rich, 101, 5000);
        Check(HoldingRules.CoverAmount(rich, "Shop~1") == rich.Pool30() * HoldingCatalogue.CoverShareBp / 10000 && HoldingRules.CoverAmount(rich, "Shop~1") == 5000 && HoldingRules.CoverAmount(rich, "Nowhere~1") == 0,
            "holding: a covered firm may lean on half the ledger and a stranger on nothing");

        // The switch: asked for, made at the morning, a rest of thirty days, taken back for nothing.
        HoldingFile p = HoldingGroup(2);
        Check(HoldingRules.RequestPool(p, "Shop~1", false, 110) == PoolAnswer.Ok && p.Subs[0].InPool && p.Subs[0].Pending == 0, "holding: a switch out is asked for and waits for the morning");
        Check(HoldingRules.RequestPool(p, "Shop~1", false, 110) == PoolAnswer.Same, "holding: the same switch asked twice is the same");
        Check(HoldingRules.RequestPool(p, "Shop~1", true, 110) == PoolAnswer.Ok && p.Subs[0].Pending == -1 && p.Subs[0].InPool, "holding: taking back a switch not yet made is free");
        Check(HoldingRules.RequestPool(p, "Shop~1", true, 110) == PoolAnswer.Same && HoldingRules.RequestPool(p, "Nowhere~1", true, 110) == PoolAnswer.NoSuch, "holding: a business already in is the same, and a stranger is no such business");
        HoldingRules.RequestPool(p, "Shop~1", false, 110);
        HoldingMorning(p, 111, 10);
        Check(!p.Subs[0].InPool && p.Subs[0].Pending == -1 && p.Subs[0].RestUntil == 111 + HoldingCatalogue.PoolRestDays && p.Subs[0].PoolSince == 111, "holding: the switch is made at the morning and starts a rest of thirty days");
        Check(HoldingRules.RequestPool(p, "Shop~1", true, 140) == PoolAnswer.Rest && HoldingRules.RestLeft(p.Subs[0], 140) == 1 && HoldingRules.RequestPool(p, "Shop~1", true, 141) == PoolAnswer.Ok,
            "holding: a business that switched waits thirty days: refused on day 29 of its rest, allowed on day 30");
        HoldingFile q = HoldingGroup(1);
        q.State = GroupState.Unseated;
        Check(HoldingRules.RequestPool(q, "Shop~1", false, 120) == PoolAnswer.NotSeated, "holding: nothing is switched while the group has no seat");
        HoldingFile r = HoldingGroup(2);
        HoldingMorning(r, 101, 100);
        long before = r.Pool30();
        r.Subs[0].Pending = 0;
        HoldingMorning(r, 102, 100);
        Check(r.Pool30() == before + 200 && !r.Subs[0].InPool, "holding: the morning that switches a business out still counts its result of the day before");
    }

    private static void HoldingStrainChecks()
    {
        // Fourteen days under zero strain the group on the fourteenth, not the thirteenth.
        HoldingFile f = HoldingGroup(3);
        int began = -1;
        for (int day = 101; day <= 120; day++)
        {
            if (HoldingMorning(f, day, -100).StrainBegan)
            {
                began = day;
                break;
            }
        }
        Check(began == 100 + HoldingCatalogue.StrainDays && f.Strained && f.NegDays == HoldingCatalogue.StrainDays, "holding: the pool under zero strains the group on the fourteenth day, not before (day " + began + ")");
        HoldingFile g = HoldingGroup(3);
        for (int day = 101; day < 101 + HoldingCatalogue.StrainDays - 1; day++)
        {
            HoldingMorning(g, day, -100);
        }
        HoldingMorning(g, 120, 5000);
        Check(!g.Strained && g.NegDays == 0, "holding: thirteen days under zero and a good day are no strain");

        // It ends after seven days at zero or over, counted from the first of them.
        int firstCalm = -1, ended = -1;
        for (int day = began + 1; day < began + 200 && ended < 0; day++)
        {
            GroupDay o = HoldingMorning(f, day, 100);
            if (firstCalm < 0 && o.Pool >= 0)
            {
                firstCalm = day;
            }
            if (o.StrainEnded)
            {
                ended = day;
            }
        }
        Check(firstCalm > 0 && ended == firstCalm + HoldingCatalogue.StrainOutDays - 1 && !f.Strained, "holding: strain ends on the seventh day the pool stands at zero or more (" + firstCalm + " to " + ended + ")");
        HoldingFile h = HoldingGroup(2);
        h.Strained = true;
        h.HeadUnpaid = 3;
        for (int day = 101; day <= 140; day++)
        {
            HoldingMorning(h, day, 100);
        }
        Check(h.Strained, "holding: a head office still unpaid keeps the group strained");
        h.HeadUnpaid = 0;
        HoldingMorning(h, 141, 100);
        Check(!h.Strained, "holding: and the day it is paid the group is free of it");
        HoldingFile u = HoldingGroup(2);
        u.HeadUnpaid = HoldingCatalogue.HeadUnpaidDays;
        GroupDay strain = HoldingMorning(u, 101, 100);
        Check(strain.StrainBegan && u.Strained, "holding: a head office unpaid for seven days in a row strains the group whatever the pool says");
    }

    private static void HoldingCoverChecks()
    {
        // The manager's budget is topped up a step higher while covered, never past the last step, never changed when not covered.
        PolicyField field = PolicyField.FinanceMost;
        int last = 5;
        bool steps = true;
        for (int s = 0; s <= last; s++)
        {
            steps &= PolicyCatalogue.CoveredStep(field, s, false) == s && PolicyCatalogue.CoveredStep(field, s, true) == Math.Min(last, s + 1);
        }
        Check(steps, "holding: a covered business's finance top-up reads one step higher, the last step stays, and one not covered is read as its own");
        Check(PolicyCatalogue.Value(field, PolicyCatalogue.CoveredStep(field, 3, true)) > PolicyCatalogue.Value(field, PolicyCatalogue.CoveredStep(field, 3, false)), "holding: a covered business is topped up by more");
        Check(PolicyCatalogue.CoveredStep(field, -4, false) == 0 && PolicyCatalogue.CoveredStep(field, 99, false) == last, "holding: a step that is out of range is put inside the steps");

        // The acqui-hire test: a firm that would be failing on its own is not while the pool stands behind it.
        Cap c = FundedCap();
        long burn = Raise / 10 / 20;
        StartupMoney.Profit(c, -Raise * 9 / 10, 40);
        Check(ExitRules.Failing(c, burn), "holding: the firm is failing on its own account (20 days left)");
        Check(!ExitRules.Failing(c, burn, burn * 25), "holding: with 25 days of burn behind it, 45 days in all, it is not failing");
        Check(ExitRules.Failing(c, burn, burn * 24) && ExitRules.Failing(c, burn, 0) && ExitRules.Failing(c, burn, -burn * 50), "holding: 44 days is still failing, and a cover that is nothing or under changes nothing");
        var f = new ExitFile { Seed = 31 };
        var e = new FirmExit { Place = "Main~1" };
        ExitOffer none = ExitRules.Hire(f, e, c, burn, 50, ExitBuyers(), burn * 25);
        Check(none == null, "holding: a firm the pool covers is not offered the soft landing of a team sale");
        ExitOffer offer = null;
        bool coveredNever = true;
        var plain = new ExitFile { Seed = 31 };
        var covered = new ExitFile { Seed = 31 };
        for (int day = 50; day < 400 && offer == null; day++)
        {
            offer = ExitRules.Hire(plain, new FirmExit { Place = "Main~1" }, c, burn, day, ExitBuyers());
            coveredNever &= ExitRules.Hire(covered, new FirmExit { Place = "Main~1" }, c, burn, day, ExitBuyers(), burn * 25) == null;
        }
        Check(offer != null && offer.Hire && coveredNever, "holding: and the same firm without the pool is offered it on some day, as before, while the covered one never is");
        Check(!ExitRules.Failing(null, burn, burn * 50) && !ExitRules.Failing(FundedCap(), burn, burn * 50), "holding: a firm that is not failing is not failing with cover either");
    }

    private static void HoldingHeadChecks()
    {
        int level = PriceRules.Start;
        long one = HoldingRules.HeadCost(HoldingGroup(1), 100, level);
        Check(one == HoldingCatalogue.HeadDay, "holding: one company costs the head office's day (" + one + ")");
        Check(HoldingRules.HeadCost(HoldingGroup(6), 100, level) == 6L * HoldingCatalogue.HeadDay, "holding: six companies cost six days, the span free");
        long seven = HoldingRules.HeadCost(HoldingGroup(7), 100, level);
        Check(seven == 7L * HoldingCatalogue.HeadDay * 11 / 10, "holding: the seventh adds a tenth to every company's cost (" + seven + ")");
        long twelve = HoldingRules.HeadCost(HoldingGroup(12), 100, level);
        Check(twelve == 12L * HoldingCatalogue.HeadDay * 16 / 10, "holding: twelve companies cost sixty per cent more each (" + twelve + ")");
        long most = HoldingRules.HeadCost(HoldingGroup(24), 100, level);
        Check(most == 24L * HoldingCatalogue.HeadDay * 2, "holding: the span's addition stops at doubling (" + most + ")");
        bool monotone = true;
        long previous = 0;
        for (int n = 1; n <= HoldingCatalogue.SubsMost; n++)
        {
            long cost = HoldingRules.HeadCost(HoldingGroup(n), 100, level);
            monotone &= cost > previous;
            previous = cost;
        }
        Check(monotone, "holding: the head office costs more with each company, from one to twenty-four");
        Check(HoldingRules.SpanBp(6) == 0 && HoldingRules.SpanBp(7) == 1000 && HoldingRules.SpanBp(16) == 10000 && HoldingRules.SpanBp(40) == 10000 && HoldingRules.SpanBp(0) == 0 && HoldingRules.SpanBp(-3) == 0,
            "holding: the span's cost is nothing to six, a tenth for each beyond and at most double");
        Check(HoldingRules.SpanLoss(6) == 0 && HoldingRules.SpanLoss(7) == HoldingCatalogue.SpanCapture && HoldingRules.SpanLoss(99) == HoldingCatalogue.SpanCaptureMost, "holding: the span takes thirty in a thousand for each company beyond six, at most three hundred");

        // A merged company's further member is a shared head office: forty per cent of a company's cost.
        HoldingFile merged = HoldingGroup(2);
        merged.Subs[1].Entity = merged.Subs[0].Entity;
        merged.Concerns.RemoveAt(1);
        Check(merged.Companies() == 1 && merged.MembersOf(merged.Subs[0].Entity) == 2 && HoldingRules.HeadCost(merged, 100, level) == HoldingCatalogue.HeadDay * 14 / 10,
            "holding: a further member of a merged company costs forty per cent of a company (" + HoldingRules.HeadCost(merged, 100, level) + ")");

        // Strain and the trim course.
        HoldingFile strained = HoldingGroup(6);
        strained.Strained = true;
        Check(HoldingRules.HeadCost(strained, 100, level) == 6L * HoldingCatalogue.HeadDay * 15 / 10, "holding: a strained group's head office costs half as much again");
        HoldingFile trim = HoldingGroup(6);
        trim.Course = Course.Trim;
        trim.CourseUntil = 130;
        Check(HoldingRules.HeadCost(trim, 129, level) == 6L * HoldingCatalogue.HeadDay * 8 / 10 && HoldingRules.HeadCost(trim, 130, level) == 6L * HoldingCatalogue.HeadDay, "holding: the trim course takes a fifth off until its month is over");
        trim.Strained = true;
        Check(HoldingRules.HeadCost(trim, 129, level) == 6L * HoldingCatalogue.HeadDay * 13 / 10, "holding: strain and trim together are thirteen tenths");
        Check(HoldingRules.HeadCost(new HoldingFile(), 100, level) == 0 && HoldingRules.HeadCost(null, 100, level) == 0 && HoldingRules.HeadCost(HoldingGroup(0), 100, level) == 0,
            "holding: no group, or one with no business, costs nothing");
        Check(HoldingRules.HeadCost(HoldingGroup(3), 100, 2000) == 2 * HoldingRules.HeadCost(HoldingGroup(3), 100, PriceRules.Start), "holding: the cost follows the city's prices");
        bool never = true;
        foreach (bool st in new[] { false, true })
        {
            foreach (Course course in new[] { Course.Steady, Course.Integrate, Course.Trim })
            {
                for (int n = 0; n <= 24; n += 3)
                {
                    HoldingFile x = HoldingGroup(n);
                    x.Strained = st;
                    x.Course = course;
                    x.CourseUntil = 999;
                    never &= HoldingRules.HeadCost(x, 100, level) >= 0;
                }
            }
        }
        Check(never, "holding: the head office never costs less than nothing, whatever the course and the strain");
    }

    private static void HoldingCaptureChecks()
    {
        HoldingFile f = HoldingGroup(3);
        Check(HoldingRules.Capture(f, 100) == 1000, "holding: a small group captures all of its synergies");
        Check(HoldingRules.Capture(HoldingGroup(8), 100) == 1000 - 2 * HoldingCatalogue.SpanCapture, "holding: two companies beyond six take sixty in a thousand off");
        f.Strained = true;
        Check(HoldingRules.Capture(f, 100) == 1000 - HoldingCatalogue.StrainCapture, "holding: strain takes a tenth off");
        f.Strained = false;
        f.Course = Course.Integrate;
        f.CourseUntil = 130;
        Check(HoldingRules.Capture(f, 129) == 1100 && HoldingRules.Capture(f, 130) == 1000, "holding: the integrate course adds a tenth for its month, up to the most");
        f.Course = Course.Trim;
        Check(HoldingRules.Capture(f, 129) == 900, "holding: the trim course takes a tenth for its month");
        f.Course = Course.Steady;
        f.Concerns[0].ClashUntil = 120;
        f.Concerns[0].ClashDistance = 2;
        Check(HoldingRules.ClashLoss(f, 119) == 200 && HoldingRules.Capture(f, 119) == 800 && HoldingRules.Capture(f, 120) == 1000, "holding: a clash of distance two takes two hundred in a thousand while it runs");
        f.Concerns[0].ClashDistance = 9;
        Check(HoldingRules.ClashLoss(f, 100) == HoldingCatalogue.ClashCaptureMost, "holding: a clash takes at most two hundred");
        HoldingFile worst = HoldingGroup(24);
        worst.Strained = true;
        worst.Course = Course.Trim;
        worst.CourseUntil = 200;
        worst.Concerns[0].ClashUntil = 200;
        worst.Concerns[0].ClashDistance = 2;
        Check(HoldingRules.Capture(worst, 100) == HoldingCatalogue.CaptureLeast, "holding: everything against it still leaves four hundred in a thousand");
        HoldingFile best = HoldingGroup(2);
        best.Course = Course.Integrate;
        best.CourseUntil = 200;
        Check(HoldingRules.Capture(best, 100) <= HoldingCatalogue.CaptureMost && HoldingRules.Capture(best, 100) == 1100, "holding: and the most it ever captures is eleven hundred");
        HoldingFile away = HoldingGroup(2);
        away.State = GroupState.Unseated;
        Check(HoldingRules.Capture(away, 100) == 0 && HoldingRules.Capture(null, 100) == 0 && HoldingRules.Capture(new HoldingFile(), 100) == 0, "holding: a group with no seat, or none, captures nothing");
    }

    private static void HoldingBoardChecks()
    {
        HoldingFile one = HoldingGroup(1);
        Check(!HoldingRules.HasBoard(one) && !HoldingRules.BoardDue(one, 999), "holding: a group of one company has no board");
        HoldingFile f = HoldingGroup(3);
        f.NextBoard = 130;
        Check(HoldingRules.HasBoard(f) && !HoldingRules.BoardDue(f, 129) && HoldingRules.BoardDue(f, 130) && HoldingRules.BoardDue(f, 150), "holding: the board is due on its day and stays due");
        Check(HoldingRules.IntegrateCost(120000) == 240 && HoldingRules.IntegrateCost(0) == 0 && HoldingRules.IntegrateCost(-5) == 0, "holding: the integrate course costs two in a thousand of what the pool took (120,000 costs 240)");
        int mood = HoldingRules.HoldBoard(f, Course.Integrate, Care.TownHall, 131);
        Check(mood == HoldingCatalogue.MoodTownHall && f.Course == Course.Integrate && f.CourseUntil == 161 && f.NextBoard == 161 && f.LastBoard == 131 && f.Care == Care.TownHall && !HoldingRules.BoardDue(f, 160),
            "holding: a board held sets the month's course and the next meeting in thirty days");
        Check(HoldingRules.HoldBoard(f, Course.Steady, Care.Note, 161) == HoldingCatalogue.MoodNote && HoldingRules.HoldBoard(f, Course.Steady, Care.Nothing, 191) == 0, "holding: a note lifts mood by one and saying nothing lifts none");
        Check(HoldingRules.CourseNow(f, 220) == Course.Steady, "holding: a course that has run out is steady");

        // A board not held in forty-five days counts as steady with nothing said.
        HoldingFile g = HoldingGroup(3);
        g.NextBoard = 100;
        g.Course = Course.Integrate;
        g.CourseUntil = 400;
        g.Care = Care.TownHall;
        Check(!HoldingRules.BoardLapse(g, 100 + HoldingCatalogue.BoardLapseDays - HoldingCatalogue.BoardEveryDays - 1), "holding: the board is not lapsed before its forty-fifth day");
        Check(HoldingRules.BoardLapse(g, 100 + HoldingCatalogue.BoardLapseDays - HoldingCatalogue.BoardEveryDays) && g.Course == Course.Steady && g.Care == Care.Nothing && g.NextBoard > 115,
            "holding: on the forty-fifth day it lapses, the course and the care are gone and the next meeting is set");
        Check(!HoldingRules.BoardLapse(HoldingGroup(1), 9999), "holding: a group with one company has no board to lapse");
    }

    private static void HoldingSeatChecks()
    {
        HoldingFile f = HoldingGroup(3);
        f.Draft.Kind = DraftKind.BuyBusiness;
        Check(HoldingRules.Unseat(f, 200) && f.State == GroupState.Unseated && f.Draft.Kind == DraftKind.None && HoldingRules.UnseatLeft(f, 200) == HoldingCatalogue.UnseatDays, "holding: a group whose HQ is gone is unseated with thirty days, and a deal in the tray is dropped");
        Check(!HoldingRules.Unseat(f, 201) && !HoldingRules.Unseat(null, 1) && !HoldingRules.Unseat(new HoldingFile(), 1), "holding: it is unseated once, and a group not signed has no seat to lose");
        Check(HoldingRules.UnseatLeft(f, 229) == 1 && !HoldingRules.UnseatOut(f, 229) && HoldingRules.UnseatOut(f, 230) && HoldingRules.UnseatLeft(f, 999) == 0, "holding: the time is out on the thirtieth day");
        HoldingRules.Seat(f, "Other~7", 215);
        Check(f.State == GroupState.Seated && f.HqPlace == "Other~7" && f.Incorporated == 100 && f.Subs.Count == 3 && f.Seated, "holding: a new seat keeps the group, its businesses and the day it was signed");
        HoldingFile d = HoldingGroup(2);
        HoldingRules.Unseat(d, 300);
        HoldingRules.Dissolve(d);
        Check(d.State == GroupState.Dissolved && !d.Seated && d.Subs.Count == 2 && !d.Strained && HoldingRules.Capture(d, 301) == 0 && !HoldingRules.CoverOn(d), "holding: a dissolved group keeps its businesses as they were and covers nobody");
        HoldingFile fresh = new HoldingFile();
        HoldingRules.Seat(fresh, "Main~1", 50);
        Check(fresh.Incorporated == 50 && fresh.NextBoard == 50 + HoldingCatalogue.BoardEveryDays && fresh.Signed, "holding: signing a group sets its day and its first board");
    }

    private static void HoldingDraftChecks()
    {
        var f = new HoldingFile();
        HoldingRules.DraftIncorporate(f, "Main~1", "Head Office", 100, PriceRules.Start);
        HoldingDraft d = f.Draft;
        Check(d.Kind == DraftKind.Incorporate && d.Price == HoldingCatalogue.IncorporateFee && d.QuoteDay == 100 && d.Expires == 100 + HoldingCatalogue.QuoteDays && d.Target == "Main~1" && d.Label == "Head Office",
            "holding: the incorporation's paper names its HQ, its fee and a quote of fourteen days");
        Check(HoldingRules.QuoteLeft(d, 100) == 14 && HoldingRules.QuoteLeft(d, 114) == 0 && HoldingRules.QuoteLeft(d, 115) == -1, "holding: the quote stands to its fourteenth day");
        long fee = HoldingCatalogue.IncorporateFee;
        Check(HoldingRules.CanSign(f, fee, fee, true, true, 110, false) == Refuse.None, "holding: a paper with its price, its cash and its requirements can be signed");
        Check(HoldingRules.CanSign(f, fee, fee, true, true, 114, false) == Refuse.None && HoldingRules.CanSign(f, fee, fee, true, true, 115, false) == Refuse.Lapsed, "holding: a quote of fourteen days is good on the fourteenth and lapsed on the fifteenth");
        Check(HoldingRules.CanSign(f, fee, fee - 1, true, true, 110, false) == Refuse.NoCash && HoldingRules.CanSign(f, fee, fee, true, true, 110, true) == Refuse.InSession
              && HoldingRules.CanSign(f, fee, fee, false, true, 110, false) == Refuse.NotMet && HoldingRules.CanSign(f, fee, fee, true, false, 110, false) == Refuse.Gone,
            "holding: one coin short, a shared game, requirements no longer met and an HQ that is gone each refuse it");
        Check(!HoldingRules.Drifted(20000, 22000) && HoldingRules.Drifted(20000, 22001) && !HoldingRules.Drifted(20000, 18000) && HoldingRules.Drifted(20000, 17999) && !HoldingRules.Drifted(0, 0) && HoldingRules.Drifted(0, 5),
            "holding: a price that has moved by exactly a tenth stands, and one cent more needs a new quote, either way");
        Check(HoldingRules.CanSign(f, fee * 12 / 10, fee * 2, true, true, 110, false) == Refuse.PriceMoved && HoldingRules.CanSign(f, fee * 105 / 100, fee * 2, true, true, 110, false) == Refuse.None, "holding: a moved price is refused and a small move is not");
        Check(HoldingRules.CanSign(new HoldingFile(), 1, 1, true, true, 1, false) == Refuse.NoDraft && HoldingRules.CanSign(null, 1, 1, true, true, 1, false) == Refuse.NoDraft, "holding: no paper, nothing to sign");

        // A group that is signed cannot be signed again, and another kind needs a seat and no strain.
        HoldingFile signed = HoldingGroup(3);
        HoldingRules.DraftIncorporate(signed, "Main~1", "H", 100, PriceRules.Start);
        Check(HoldingRules.CanSign(signed, fee, fee, true, true, 101, false) == Refuse.NoDraft, "holding: a signed group's incorporation cannot be signed twice");
        HoldingRules.PutDraft(signed, HoldingCatalogue.ExtraKind + 3, "Target~1", "A deal", 5000, 100, 4, 5);
        Check(signed.Draft.Kind == (DraftKind)(HoldingCatalogue.ExtraKind + 3) && signed.Draft.A == 4 && signed.Draft.B == 5 && signed.Draft.Price == 5000 && signed.Draft.Label == "A deal",
            "holding: one slot holds a paper of any kind another feature adds, and replaces the one before");
        Check(HoldingRules.CanSign(signed, 5000, 5000, true, true, 101, false) == Refuse.None, "holding: such a paper is signed by a seated group");
        signed.Strained = true;
        Check(HoldingRules.CanSign(signed, 5000, 5000, true, true, 101, false) == Refuse.Strained, "holding: a strained group signs no new deal");
        signed.Strained = false;
        signed.State = GroupState.Unseated;
        Check(HoldingRules.CanSign(signed, 5000, 5000, true, true, 101, false) == Refuse.NotSeated, "holding: a group with no seat signs no deal");
        HoldingFile reseat = HoldingGroup(2);
        HoldingRules.Unseat(reseat, 300);
        HoldingRules.DraftReseat(reseat, "New~2", "Second Office", 301);
        Check(reseat.Draft.Kind == DraftKind.Reseat && reseat.Draft.Price == 0 && HoldingRules.CanSign(reseat, 0, 0, false, true, 302, false) == Refuse.None, "holding: a new seat is free and needs none of the requirements");
        HoldingRules.Discard(reseat.Draft);
        Check(!reseat.Draft.Any && reseat.Draft.Target.Length == 0 && reseat.Draft.Price == 0, "holding: the paper taken out of the tray leaves nothing in it");
        Check(HoldingRules.TownHallFee(20000) == 600 && HoldingRules.TownHallFee(0) == 0 && HoldingRules.TownHallFee(-5) == 0, "holding: a town hall costs three per cent of the fee more");
    }

    private static HoldingFile HoldingBigFile()
    {
        HoldingFile f = HoldingGroup(5, true, 120);
        f.Subs[1].InPool = false;
        f.Subs[1].RestUntil = 150;
        f.Subs[2].Pending = 1;
        f.Subs[3].Came = HowCame.Bought;
        f.Subs[3].Value = 123456789012L;
        f.Concerns[0].Name = "Brew; Bar | Co";
        f.Concerns[1].ClashUntil = 140;
        f.Concerns[1].ClashDistance = 2;
        f.Concerns[1].ClashSteps = 1;
        f.Concerns[1].TownHall = true;
        f.Concerns[2].IntegrationEnd = 180;
        f.Concerns[2].DemergeRest = 220;
        f.Concerns[2].LastMerge = 119;
        f.Strained = true;
        f.NegDays = 3;
        f.CalmDays = 0;
        f.HeadUnpaid = 2;
        f.Course = Course.Trim;
        f.CourseUntil = 150;
        f.NextBoard = 149;
        f.LastBoard = 119;
        f.Care = Care.Note;
        f.CareUntil = 150;
        f.LastDay = 130;
        f.HeadPaidDay = 129;
        f.UnseatedFrom = 0;
        HoldingRules.PutDraft(f, HoldingCatalogue.ExtraKind + 1, "Deal~1", "A deal; of | sorts", 7777, 125, 3, 4);
        f.Draft.Straight = true;
        f.Draft.TechPlace = "Tech~9";
        f.Draft.StartupId = 17;
        f.Draft.RivalId = 3;
        f.Draft.Extra = 8;
        for (int i = 0; i < f.Ring.Length; i++)
        {
            f.Ring[i] = i * 111 - 900;
        }
        f.RingAt = 17;
        f.Held.Add(new HeldStartup { Id = 4, Paid = 5000000000L, Day = 100, LastDividend = 120, Name = "Seed Co" });
        for (int i = 0; i < 35; i++)
        {
            f.Add((LogKind)(i % (int)LogKind.Count), 100 + i, "Entry " + i, i, -i);
        }
        return f;
    }

    private static void HoldingSaveChecks()
    {
        HoldingFile f = HoldingBigFile();
        string line = HoldingStore.Write(f);
        HoldingFile back = HoldingStore.Read(line, out int version);
        Check(back != null && version == HoldingCatalogue.Version && HoldingStore.Write(back) == line, "holding save: every part of a big group comes back as it went in, written twice the same");
        Check(back.Subs.Count == 5 && back.Companies() == 5 && back.Pool30() == f.Pool30() && back.RingAt == 17 && back.Incorporated == 120 && back.Strained && back.Course == Course.Trim && back.Care == Care.Note
              && back.Subs[1].RestUntil == 150 && !back.Subs[1].InPool && back.Subs[2].Pending == 1 && back.Subs[3].Value == 123456789012L && back.Subs[3].Came == HowCame.Bought, "holding save: the subsidiaries, the pool and the board read back");
        Check(back.Concerns[1].ClashDistance == 2 && back.Concerns[1].TownHall && back.Concerns[2].DemergeRest == 220 && back.Draft.Kind == (DraftKind)(HoldingCatalogue.ExtraKind + 1) && back.Draft.Price == 7777 && back.Draft.Straight
              && back.Draft.StartupId == 17 && back.Draft.TechPlace == "Tech~9" && back.Draft.Extra == 8 && back.Held.Count == 1 && back.Held[0].Paid == 5000000000L, "holding save: the companies, the paper and the held startups read back");
        Check(back.Log.Count == HoldingCatalogue.LogMost && back.Log[back.Log.Count - 1].Name == "Entry 34", "holding save: the log keeps its newest thirty");
        Check(!back.Concerns[0].Name.Contains(";") && !back.Concerns[0].Name.Contains("|") && back.Draft.Label.IndexOf(';') < 0 && back.Draft.Label.IndexOf('|') < 0, "holding save: a name's dividers are taken out, so no line is split in the wrong place");

        // A newer line: parts it does not know are skipped, and fields past the end of a record too.
        string newer = line.Replace("v=1^", "v=2^") + "^z:something|from|later^q:";
        HoldingFile read2 = HoldingStore.Read(newer, out int v2);
        Check(read2 != null && v2 == 2 && read2.Subs.Count == 5 && read2.Pool30() == f.Pool30(), "holding save: a newer version's line is read as far as it can be and its unknown parts skipped");
        string longer = line.Replace("^l:", "^k2:ignored^l:");
        Check(HoldingStore.Read(longer, out _) != null, "holding save: a part with a letter this reader does not know is skipped");
        string extra = line.Replace("^e:", "|99|extra^e:");
        Check(HoldingStore.Read(extra, out _) != null && HoldingStore.Read(extra, out _).Subs.Count == 5, "holding save: fields a later version adds at the end of a record are skipped");

        // An old line: the header and the businesses only, no companies, no paper, no ring, no log.
        string old = "v=1^h:7|Main~1|100|0|0|0|0|130|-1|0|5|0|0|3^s:Shop~1|1|1|100|0|2|100;Shop~2|2|0|100|0|1";
        HoldingFile olded = HoldingStore.Read(old, out int vo);
        Check(olded != null && vo == 1 && olded.Subs.Count == 2 && olded.Concerns.Count == 2 && olded.Companies() == 2 && olded.Pool30() == 0 && !olded.Draft.Any && olded.Log.Count == 0 && olded.Seated && !olded.Strained
              && olded.Subs[0].Pending == -1 && olded.NextId >= 3, "holding save: an old line with fewer parts and fewer fields loads, every company made good");
        string noEntities = "v=1^h:7|Main~1|100|0|0|0|0|130|-1|0|5|0|0|3^s:Shop~9|0|1|100|0|2|100";
        HoldingFile made = HoldingStore.Read(noEntities, out _);
        Check(made != null && made.Concerns.Count == 1 && made.Subs[0].Entity == made.Concerns[0].Id && made.Concerns[0].Members.Count == 1, "holding save: a business with no company is made one");

        // Damaged numbers are put inside their bounds.
        string wild = "v=1^h:7|Main~1|100|99|-4|9|-1|-3|-99|-1|-1|-1|0|0|1|9|-5|-1|-9^s:Shop~1|1|1|-5|-5|99|-5|-9|99|9^p:99|9999999999999999,-9999999999999999,5";
        HoldingFile w = HoldingStore.Read(wild, out _);
        Check(w != null && w.State == GroupState.Dissolved && w.Course == Course.Trim && w.NextBoard == 0 && w.LastBoard == -1 && w.NegDays == 0 && w.HeadUnpaid == 0 && w.Care == Care.TownHall && w.LastDay == 0
              && w.Subs[0].Culture == 4 && w.Subs[0].Pending == 1 && w.Subs[0].Came == HowCame.BoughtMerged && w.Subs[0].Value == 0 && w.RingAt == w.Ring.Length - 1 && w.Pool30() == 5,
            "holding save: numbers out of range are put inside their bounds");
        Check(HoldingStore.Read("", out _) == null && HoldingStore.Read("garbage", out _) == null && HoldingStore.Read("v=0^h:1", out _) == null && HoldingStore.Read("v=1^s:A~1|1|1|1|1|1", out _) == null
              && HoldingStore.Read("v=1^h:1|2", out _) == null && HoldingStore.Read(null, out _) == null, "holding save: a line that is not this feature's, or has no header, is no group");

        // No line, no group; a line is kept when it cannot be read; the group before the tests is the same line.
        Check(HoldingStore.Load(null, HoldingCatalogue.Key, out _) == null && HoldingStore.Load(new Dictionary<string, string>(), HoldingCatalogue.Key, out _) == null, "holding save: a save with no line has no group");
        var data = new Dictionary<string, string> { { HoldingCatalogue.Key, line } };
        HoldingFile loaded = HoldingStore.Load(data, HoldingCatalogue.Key, out int lv);
        Check(loaded != null && lv == 1 && HoldingStore.Write(loaded) == line, "holding save: a save's line loads through the store");
        Check(HoldingCatalogue.Key == "reallife:economy_holding" && HoldingCatalogue.TestKey == "reallife:economy_holding_before_tests", "holding save: the keys are the design's");

        // A business that moves: its place follows everywhere it is named.
        HoldingFile m = HoldingBigFile();
        m.Draft.Target = "Shop~2";
        m.HqPlace = "Shop~1";
        int moved = m.Moved("Shop~1", "New~42", false);
        Check(moved >= 3 && m.Sub("New~42") != null && m.Sub("Shop~1") == null && m.HqPlace == "New~42" && m.Concerns[0].Members.Contains("New~42") && !m.Concerns[0].Members.Contains("Shop~1"),
            "holding save: a business that moves is followed by its record, the seat and its company");
        Check(m.Moved("Shop~2", "New~43", false) >= 1 && m.Draft.Target == "New~43", "holding save: the paper that names a business follows it");
        m.Draft.TechPlace = "Lab~7";
        Check(m.Moved("Lab~7", "Lab~8", false) == 1 && m.Draft.TechPlace == "Lab~8", "holding save: the paper that folds a startup into a tech firm follows the firm when it moves");
        Check(m.Moved("Nowhere~1", "Elsewhere~1", false) == 0 && m.Moved("", "x", false) == 0 && m.Moved("Shop~3", "Shop~3", false) == 0, "holding save: a place that is not named, or does not change, moves nothing");
    }

    private static string[] HoldingSources()
    {
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Economy\Holding"));
        return Directory.Exists(folder) ? Directory.GetFiles(folder, "*.cs") : new string[0];
    }

    private static List<string> HoldingEveryFile()
    {
        var all = new List<string>(HoldingSources());
        foreach (string relative in new[] { @"Wiring\Wiring.HoldingLinks.cs", @"Wiring\Wiring.HoldingDeals.cs", @"Ui\Ventures\HoldingLive.cs", @"Ui\Ventures\HoldingPages.cs" })
        {
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts", relative));
            if (File.Exists(path))
            {
                all.Add(path);
            }
        }
        return all;
    }

    private static void HoldingSourceChecks()
    {
        string[] sources = HoldingSources();
        Check(sources.Length >= 20, "holding source: the feature's files are found (" + sources.Length + ")");
        bool noUpdate = true, hotSpots = true, costLine = true;
        string noCost = string.Empty;
        var stated = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (string path in HoldingEveryFile())
        {
            string text = File.ReadAllText(path);
            noUpdate &= !Regex.IsMatch(text, @"\b(void|IEnumerator)\s+(Update|LateUpdate|FixedUpdate|OnGUI)\s*\(");
            foreach (Match cls in Regex.Matches(text, @"((?:\s*///[^\n]*\n)+)\s*(?:public|internal)\s+(?:static\s+|sealed\s+|abstract\s+)*(?:partial\s+)?class\s+(\w+)"))
            {
                string name = cls.Groups[2].Value, summary = cls.Groups[1].Value;
                if (name == "HoldingDirector" || name == "HoldingGame" || name == "HoldingRules" || name == "HoldingApp" || name == "HoldingLinks" || name == "HoldingLive" || name == "HoldingPages")
                {
                    bool says = Regex.IsMatch(summary, "(?i)per frame|per-frame|cost|nothing per frame|nothing a frame|no update");
                    stated[name] = (stated.TryGetValue(name, out bool was) && was) || says;
                }
            }
        }
        foreach (KeyValuePair<string, bool> kv in stated)
        {
            costLine &= kv.Value;
            noCost = kv.Value ? noCost : kv.Key;
        }
        Check(noUpdate, "holding source: no class of the feature has an Update, a LateUpdate, a FixedUpdate or an OnGUI");
        Check(costLine, "holding source: the classes that run or touch the game state their cost in their summary (" + noCost + ")");
        string director = File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(sources.Length > 0 ? sources[0] : "."), "HoldingDirector.Day.cs"));
        hotSpots = director.Contains("HotSpots.Time(HotDay)") && File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(sources[0]), "HoldingDirector.cs")).Contains("HotSpots.Time(HotSecond)");
        Check(hotSpots, "holding source: the second and the day each open a hot spot");
        string facts = File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(sources[0]), "HoldingDirector.Facts.cs"));
        string coveredAt = MemberText(facts, "public static bool CoveredAt");
        string coverCents = MemberText(facts, "public static long CoverCents");
        Check(coveredAt.Contains("Settings.EconomyHolding") && coveredAt.Contains("GoingPublic.InSession") && coverCents.Contains("Settings.EconomyHolding") && coverCents.Contains("GoingPublic.InSession"),
            "holding source: what the company and the tech firms ask is neutral with the option off and in a shared game");
        string day = File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(sources[0]), "HoldingDirector.Day.cs"));
        Check(day.Contains("HoldingGame.InSession") && day.IndexOf("HoldingGame.InSession", StringComparison.Ordinal) < day.IndexOf("DayGroup(day);", StringComparison.Ordinal), "holding source: in a shared game the day charges nothing and moves nothing");
        Check(Regex.IsMatch(File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(sources[0]), "HoldingGame.cs")), @"BizBooks\.Book\("), "holding source: the head office's money goes through the mod's one booking call");
        string game = File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(sources[0]), "HoldingGame.cs"));
        Check(!game.Contains("GameManager.ChangeMoneySafe") && game.Contains("SetTaxDeductibleName"), "holding source: every cost is a deductible line and none bypasses the booking call");
        foreach (string path in sources)
        {
            string name = System.IO.Path.GetFileName(path);
            if (name != "HoldingGame.cs" && name != "HoldingDirector.App.cs" && name != "HoldingApp.cs" && name != "HoldingApp.Pages.cs")
            {
                string text = File.ReadAllText(path);
                Check(!Regex.IsMatch(text, @"\b(GameInstance|BuildingRegistration|SaveGameManager)\b") || name.StartsWith("HoldingDirector"), "holding source: " + name + " is game-free or a director");
            }
        }
        string settings = ModSource(@"Core\Settings.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), owners = ModSource(@"Core\FeatureOwners.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(Regex.IsMatch(settings, @"EconomyHolding\s*=\s*true") && settings.Contains("EconomyHoldingId = \"economy_holding\"") && settings.Contains("EconomyHolding = Bool(modId, EconomyHoldingId, EconomyHolding)"),
            "holding source: the option is on by default and is read from the options");
        Check(tree.Contains("S(\"holding\").For(\"economy_holding\").Need(\"economy\").Opt(\"economy_holding\", \"living_population\", \"living_desks\")") && owners.Contains("HoldingDirector") && mod.Contains("HoldingDirector.Attach"), "holding source: the option has its row, its owner and its director in the mod");
        string wiring = ModSource(@"Wiring\Wiring.cs");
        Check(wiring.Contains("HoldingLinks.Connect") && wiring.Contains("HoldingLinks.Disconnect"), "holding source: the bridges are connected and let go in the wiring");
        string moves = ModSource(@"Core\BusinessMoves.cs");
        Check(moves.Contains("HoldingDirector.Instance?.BusinessMoved"), "holding source: a business the moving company moves is followed by the group");
        string company = ModSource(@"Economy\Company\CompanyDirector.cs") + ModSource(@"Economy\Company\CompanyDirector.Escalations.cs");
        Check(company.Contains("CompanyBridges.CoveredAt") && company.Contains("PolicyCatalogue.CoveredStep"), "holding source: the company's loss row and its manager's top-up ask the pool");
        string exits = ModSource(@"Tech\TechDirector.Exits.cs");
        Check(exits.Contains("TechBridges.GroupCoverAt(place)"), "holding source: the tech firms' acqui-hire test asks the pool");
        string books = ModSource(@"Wiring\Wiring.PlanningCompanionLinks.cs");
        Check(books.Contains("HoldingGame.CompanionUnclassifiedTaxLabels"), "holding source: the group's deductible costs are named for the companion");
    }

    private static void HoldingTextChecks()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        Check(en != null, "holding texts: en.json is read");
        if (en == null)
        {
            return;
        }
        var used = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string path in HoldingEveryFile())
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(path), "\"(reallife_(?:hold|transaction_holding|ui_test_holding|meta_title_economy_holding|guide_economy_holding|opt_tip_economy_holding)[a-z0-9_]*)\""))
            {
                used.Add(m.Groups[1].Value);
            }
        }
        foreach (Match m in Regex.Matches(ModSource(@"Core\RealLifeOverhaulMod.cs"), "\"(reallife_(?:hold|ui_test_holding)[a-z0-9_]*)\""))
        {
            used.Add(m.Groups[1].Value);
        }
        foreach (string key in new[] { "reallife_opt_tip_economy_holding", "reallife_guide_economy_holding", "reallife_guide_economy_holding_about", "reallife_meta_title_economy_holding" })
        {
            used.Add(key);
        }
        var missing = new List<string>();
        foreach (string key in used)
        {
            if (!en.ContainsKey(key))
            {
                missing.Add(key);
            }
        }
        Check(used.Count > 250 && missing.Count == 0, "holding texts: every key the feature's code names is in en.json (" + used.Count + " keys, missing " + (missing.Count > 0 ? missing[0] : "none") + ")");

        bool length = true, dashes = true, bang = true, braces = true, semis = true;
        string worst = string.Empty;
        foreach (KeyValuePair<string, string> kv in en)
        {
            if (!kv.Key.StartsWith("reallife_hold_", StringComparison.Ordinal) && !kv.Key.StartsWith("reallife_transaction_holding_", StringComparison.Ordinal))
            {
                continue;
            }
            string t = kv.Value;
            bool notice = kv.Key.StartsWith("reallife_hold_note_", StringComparison.Ordinal) || kv.Key.StartsWith("reallife_hold_sign_", StringComparison.Ordinal) || kv.Key.StartsWith("reallife_hold_board_", StringComparison.Ordinal)
                          || kv.Key.StartsWith("reallife_hold_why_", StringComparison.Ordinal) || kv.Key.StartsWith("reallife_hold_test_", StringComparison.Ordinal) || kv.Key.StartsWith("reallife_hold_care_done", StringComparison.Ordinal)
                          || kv.Key.StartsWith("reallife_hold_desk_", StringComparison.Ordinal);
            if (notice && t.Length > 240)
            {
                length = false;
                worst = kv.Key;
            }
            dashes &= t.IndexOf('—') < 0 && t.IndexOf('–') < 0 && !t.Contains(" - ");
            bang &= t.IndexOf('!') < 0;
            semis &= t.IndexOf(';') < 0 || kv.Key.StartsWith("reallife_guide", StringComparison.Ordinal);
            braces &= Regex.Matches(t, @"\{").Count == Regex.Matches(t, @"\}").Count && !Regex.IsMatch(t, @"\{[^a-z_0-9}]|\{\}");
        }
        Check(length, "holding texts: a notice, a refusal and a desk line are at most 240 characters (" + worst + ")");
        Check(dashes && bang && semis, "holding texts: no dash, no exclamation mark and no semicolon in the group's texts");
        Check(braces, "holding texts: every placeholder is a closed name");
        string tip = en["reallife_opt_tip_economy_holding"];
        Check(tip.Length <= 190 && tip.Split(' ').Length <= 32, "holding texts: the option's tip is at most 32 words and 190 characters (" + tip.Split(' ').Length + " words, " + tip.Length + " characters)");
        Check(en["reallife_hold_enabled"].Split(' ').Length <= 9 && en["reallife_hold_enabled"].Length <= 60, "holding texts: the option's label is at most nine words");

        // The Guide: every fact its page names is filled by the group's guide facts, and the page says what it should.
        string guide = en["reallife_guide_economy_holding"];
        string facts = File.ReadAllText(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(HoldingSources()[0]), "HoldingGuide.cs"));
        var unfilled = new List<string>();
        foreach (Match m in Regex.Matches(guide, @"\{(hold_[a-z_]+)\}"))
        {
            if (!facts.Contains("\"" + m.Groups[1].Value + "\""))
            {
                unfilled.Add(m.Groups[1].Value);
            }
        }
        Check(unfilled.Count == 0 && guide.Contains("{hold_unlock_shops}") && guide.Contains("{hold_fee}"), "holding texts: every fact the Guide page names is filled by the group's guide facts (" + (unfilled.Count > 0 ? unfilled[0] : "all") + ")");
        Check(guide.Contains("# What it is") && guide.Contains("# The pool") && guide.Contains("# The board") && guide.Contains("# In a shared game") && guide.Contains("not cash"), "holding texts: the Guide page explains the pool as a ledger and no cash, and the shared game");

        // The texts that draw on the catalogue are the catalogue's: the integrate cost and the span.
        Check(HoldingCatalogue.IntegrateCostMille == 2 && HoldingCatalogue.HeadDay == 40 && HoldingCatalogue.IncorporateFee == 20000 && HoldingCatalogue.PoolRestDays == 30 && HoldingCatalogue.BoardEveryDays == 30,
            "holding texts: the numbers the Guide fills in are the design's");

        // The pages: every line of every state is a text of en.json with its names filled.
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
        var facts1 = new HoldingFacts { Ready = true, ShopsNow = 3, TakingsNow = 90000, HasHq = true, BestHq = "Main Street 1", Workstations = 1, Diploma = false, Fee = 20000, Question = true };
        facts1.Unlock = HoldingRules.Unlock(new UnlockInputs { Shops = 3, Takings = 90000, HasHq = true, Workstations = 1, Diploma = false, Question = true }, PriceRules.Start);
        var lines = new List<HoldingLine>();
        HoldingView.Requirements(facts1, words, money, lines);
        bool filled = lines.Count == 7;
        foreach (HoldingLine l in lines)
        {
            filled &= l.Label.Length > 0 && l.Value.Length > 0 && !l.Label.Contains("{") && !l.Value.Contains("{") && !l.Label.StartsWith("?") && !l.Value.StartsWith("?");
        }
        Check(filled && lines[0].Value == "3 of 4" && lines[1].Value == "90,000 of 120,000" && !lines[0].Met && lines[2].Met && !lines[3].Met && lines[5].Value == "A board question is open",
            "holding texts: the requirements page names each requirement with the player's own figure beside what is needed");
        var group = new HoldingFacts { Ready = true, Signed = true, HqName = "Main Street 1", Companies = 8, Pool30 = 12000, Covered = true, HeadDay = 330, Capture = 940, HasBoard = true, BoardDue = true, Takings30 = 90000, Profit30 = -500 };
        lines.Clear();
        HoldingView.Group(group, words, money, lines);
        filled = lines.Count >= 11;
        foreach (HoldingLine l in lines)
        {
            filled &= l.Label.Length > 0 && l.Value.Length > 0 && !l.Label.Contains("{") && !l.Value.Contains("{") && !l.Label.StartsWith("?") && !l.Value.StartsWith("?");
        }
        Check(filled && HoldingView.CaptureNote(group, words).StartsWith("The group captures 94% of every synergy.") && HoldingView.CaptureNote(new HoldingFacts { Capture = 1000 }, words) == "The group captures 100% of every synergy.",
            "holding texts: the group's page and the capture line say what is captured, and name span and clash only when they take something");
        bool allLog = true;
        for (int k = 0; k < (int)LogKind.Count; k++)
        {
            string said = HoldingView.LogText(new HoldingLogFacts { Day = 5, Kind = (LogKind)k, Name = "Shop 1", A = 1200, B = 300 }, words, money);
            allLog &= said.Length > 0 && !said.Contains("{") && !said.StartsWith("?");
        }
        Check(allLog && HoldingView.LogKeys.Length == (int)LogKind.Count, "holding texts: every kind of event in the log has its own line");
        bool whys = true;
        foreach (Refuse r in new[] { Refuse.Lapsed, Refuse.PriceMoved, Refuse.NoCash, Refuse.Strained, Refuse.NotMet, Refuse.Gone, Refuse.NotSeated, Refuse.InSession, Refuse.NoDraft })
        {
            string why = HoldingView.WhyWord(new HoldingFacts { DraftWhy = r }, words);
            whys &= !string.IsNullOrEmpty(why) && !why.Contains("{") && !why.StartsWith("?");
        }
        Check(whys && HoldingView.WhyWord(new HoldingFacts { DraftWhy = Refuse.None }, words) == null, "holding texts: every reason a paper cannot be signed is said, and nothing is said when it can");
        Check(HoldingView.Percent(1000) == "100" && HoldingView.Percent(925) == "92.5" && HoldingView.Percent(400) == "40", "holding texts: a capture of a thousand is a hundred per cent");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static long HoldingDays(HoldingFile f, int days)
    {
        long sum = 0;
        for (int d = 0; d < days; d++)
        {
            for (int i = 0; i < f.Subs.Count; i++)
            {
                f.Subs[i].Seen = true;
                f.Subs[i].Result = (d * 7 + i) % 900 - 300;
            }
            sum += HoldingRules.StepDay(f, 200 + d).Pooled;
            sum += HoldingRules.HeadCost(f, 200 + d, PriceRules.Start);
            sum += HoldingRules.Capture(f, 200 + d);
            sum += HoldingRules.Covered(f, "Shop~7") ? 1 : 0;
        }
        return sum;
    }

    private static void HoldingTimingChecks()
    {
        HoldingFile f = HoldingGroup(HoldingCatalogue.SubsMost);
        HoldingDays(f, 50);
        var watch = Stopwatch.StartNew();
        long sum = HoldingDays(f, 20000);
        watch.Stop();
        double each = watch.Elapsed.TotalMilliseconds / 20000.0;
        Check(sum != 0 && each < 0.1, "holding: a day of the biggest group, twenty-four businesses, takes " + each.ToString("0.0000") + " ms (under 0.1)");
        long before = GC.GetAllocatedBytesForCurrentThread();
        HoldingDays(f, 2000);
        long grown = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(grown < 2000L * 48, "holding: a day's rules allocate next to nothing (" + grown / 2000 + " bytes a day)");
        var watchStore = Stopwatch.StartNew();
        string line = string.Empty;
        for (int i = 0; i < 200; i++)
        {
            line = HoldingStore.Write(f);
            HoldingStore.Read(line, out _);
        }
        watchStore.Stop();
        Check(watchStore.Elapsed.TotalMilliseconds / 200.0 < 2.0 && line.Length < 20000, "holding: the biggest group's line is written and read in under 2 ms and stays small (" + line.Length + " characters)");
    }
}
