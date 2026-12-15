using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// Partnerships between a tech firm's product and a listed company or a startup (Scripts/Tech/Partners): the share of the takings by the work each side puts in, who carries the costs, the
// advance earned back from the share, the points a partner puts on a product and where they stop, the partner's yes, who can be asked and how busy they are, how a deal ends, the save's
// line and an old save, the exploits tried, and the director's wiring read as text. Game-free; the director's side is read for what only the game can do. --partners runs these alone.
internal static partial class Program
{
    private static void PartnerChecks()
    {
        Small50Partners();
        PartnerShareChecks();
        PartnerWorkedChecks();
        PartnerPointsChecks();
        PartnerConservationChecks();
        PartnerAcceptChecks();
        PartnerPickChecks();
        PartnerEndChecks();
        PartnerStoreChecks();
        PartnerExploitChecks();
        PartnerSourceChecks();
        PartnerTextChecks();
        PartnerScreenChecks();
        PartnerGameChecks();
    }

    private static readonly int Signpost = Array.IndexOf(HiringCatalogue.RivalFirms, "Signpost Search");
    private static readonly int Abacus = Array.IndexOf(HiringCatalogue.RivalFirms, "Abacus Lane Software");
    private static readonly int Shopfront = Array.IndexOf(HiringCatalogue.RivalFirms, "Shopfront Online");

    private static Partnership PartnerDeal(int help = PartnerCatalogue.HelpFull, int brings = PartnerCatalogue.BringsPeople, int costs = PartnerCatalogue.CostsEffort, int term = PartnerCatalogue.TermYear,
        int who = -1, int kind = PartnerKind.Company, int productId = 1, int day = 100, long advance = 0)
    {
        var d = new Partnership
        {
            Id = 1, Place = "Firm~1", ProductId = productId, Kind = kind, Who = who >= 0 ? who : Abacus, Called = "Partner", Start = day, End = day + PartnerRules.TermDays(term), Help = help, Brings = brings,
            Costs = costs, Term = term, Advance = advance, LastDay = day, Named = "Brightsheet"
        };
        return d;
    }

    // ---------------------------------------------------------------- the share

    private static void PartnerShareChecks()
    {
        // the player's own example: 200 work points against 100
        Check(PartnerRules.Effort(200000, 100000) == 333, "partners: 200 points against 100 is a third of the effort for the partner");
        int people = PartnerCatalogue.BringsPeople, reach = PartnerCatalogue.BringsReach;
        Check(PartnerRules.Share(200000, 100000, people, PartnerCatalogue.CostsEffort) == 333, "partners: costs as the work is give the partner 333 of the takings, as the player's example");
        Check(PartnerRules.Share(200000, 100000, people, PartnerCatalogue.CostsThey) == 483, "partners: the partner carrying all the costs has 483 of the takings");
        Check(PartnerRules.Share(200000, 100000, people, PartnerCatalogue.CostsYou) == 233, "partners: the firm carrying all the costs leaves the partner 233 of the takings");
        Check(PartnerRules.Share(200000, 100000, reach, PartnerCatalogue.CostsEffort) - PartnerRules.Share(200000, 100000, people, PartnerCatalogue.CostsEffort) == PartnerCatalogue.SalesPremium
              && PartnerCatalogue.SalesPremium == 80, "partners: selling the product too adds exactly 80 to the share");
        Check(PartnerRules.Carry(PartnerCatalogue.CostsEffort, 333) == 333 && PartnerRules.Carry(PartnerCatalogue.CostsThey, 333) == 1000 && PartnerRules.Carry(PartnerCatalogue.CostsYou, 333) == 0,
            "partners: the partner carries the costs in its share, all of them, or none");
        bool nothing = true;
        for (int b = 0; b < PartnerCatalogue.Terms; b++)
        {
            for (int c = 0; c < PartnerCatalogue.Terms; c++)
            {
                nothing &= PartnerRules.Share(1000, 0, b, c) == 0 && PartnerRules.Share(0, 0, b, c) == 0 && PartnerRules.Share(long.MaxValue / 4, 0, b, c) == 0;
            }
        }
        Check(nothing, "partners: a partner that has put nothing in has no share, however the deal is made");
        bool mono = true, bounded = true;
        int last = -1;
        for (int b = 0; b < PartnerCatalogue.Terms; b++)
        {
            for (int c = 0; c < PartnerCatalogue.Terms; c++)
            {
                last = -1;
                for (long theirs = 1; theirs <= 1000000000000000L; theirs = theirs * 3 / 2 + 1)
                {
                    int s = PartnerRules.Share(200000, theirs, b, c);
                    mono &= s >= last;
                    bounded &= s >= PartnerCatalogue.ShareLeast && s <= PartnerCatalogue.ShareMost;
                    last = s;
                }
                for (long mine = 0; mine <= 1000000000000000L; mine = mine * 3 / 2 + 1)
                {
                    int s = PartnerRules.Share(mine, 100000, b, c);
                    bounded &= s >= PartnerCatalogue.ShareLeast && s <= PartnerCatalogue.ShareMost;
                }
            }
        }
        Check(mono, "partners: the share only rises as the partner puts in more");
        Check(bounded, "partners: whatever either side puts in, from nothing to 10^15, the share stays between 100 and 600 thousandths");
        Check(PartnerRules.Share(0, 1, people, PartnerCatalogue.CostsEffort) == PartnerCatalogue.ShareMost, "partners: the firm always keeps two fifths, a partner doing all the work has 600");
        Check(PartnerRules.Share(long.MaxValue / 4, 1, people, PartnerCatalogue.CostsYou) == PartnerCatalogue.ShareLeast, "partners: a partner that does next to nothing still has its 100");
        Check(PartnerRules.Share((Partnership)null) == 0 && PartnerRules.Effort(-5, 10) == 1000 && PartnerRules.Effort(10, -5) == 0, "partners: no deal, a negative ledger: no share and no fault");
    }

    // The worked economics of the plan: a firm of five engineers (40 points) and a full partner of Abacus Lane's size on a product with three features.
    private static void PartnerWorkedChecks()
    {
        Check(PartnerRules.HeadOf(3, 0) == 156000 && PartnerRules.HeadOf(0, 0) == 0 && PartnerRules.HeadOf(3, 20) == 176000 && PartnerRules.HeadOf(-1, -5) == 0,
            "partners: the head start is the work built in: three features are 156 points, and a new product has none");
        Partnership d = PartnerDeal();
        d.Head = PartnerRules.HeadOf(3, 0);
        d.Mine = d.Head;
        int cap = PartnerRules.Cap(PartnerKind.Company, Abacus, 0);
        PartnerRules.Accrue(d, 101, 40, PartnerRules.Points(cap, 40, d.Help));
        int first = PartnerRules.Share(d);
        for (int day = 102; day <= 160; day++)
        {
            PartnerRules.Accrue(d, day, 40, PartnerRules.Points(cap, 40, d.Help));
        }
        int after = PartnerRules.Share(d);
        Check(first >= 165 && first <= 175, "partners: a partner joining a product with three features starts with about 17 per cent (" + first + ")");
        Check(after >= 480 && after <= 490, "partners: after two months the same partner has about 48 per cent (" + after + ")");
        Check(PartnerRules.Accrue(d, 160, 40, 40) == false && d.Mine == d.Head + 40000L * 60, "partners: a day goes into the ledger once");
        // the money and the sales count as work on the partner's side, by the plan's own figures
        long advance = PartnerRules.AdvanceOf(40, PartnerCatalogue.BringsMoney, PartnerKind.Company);
        Check(advance == 11250000L, "partners: three months of 40 points a day at 3,125 cents is an advance of 11,250,000 cents (" + advance + ")");
        Check(PartnerRules.MoneyMilli(advance, PartnerCatalogue.TermYear) == 10000, "partners: that advance is worth 10 points a day over a year");
        Check(PartnerRules.SalesMilli(PartnerKind.Company, Signpost, PartnerCatalogue.BringsReach) == 12000 && PartnerRules.SalesMilli(PartnerKind.Company, Signpost, PartnerCatalogue.BringsMoney) == 0
              && PartnerRules.SalesMilli(PartnerKind.Startup, 5, PartnerCatalogue.BringsReach) < 1000 && PartnerRules.SalesMilli(PartnerKind.Company, -1, PartnerCatalogue.BringsReach) == 0,
            "partners: Signpost's sales are worth 12 points a day, none unless asked, a startup's under one");
        Check(PartnerRules.AdvanceOf(40, PartnerCatalogue.BringsPeople, PartnerKind.Company) == 0 && PartnerRules.AdvanceOf(40, PartnerCatalogue.BringsReach, PartnerKind.Startup) == 0
              && PartnerRules.AdvanceOf(40, PartnerCatalogue.BringsMoney, PartnerKind.Startup) == 0, "partners: people alone bring no advance, and a startup has none to give");
        Check(PartnerRules.AdvanceOf(0, PartnerCatalogue.BringsMoney, PartnerKind.Company) == 4500000L && PartnerRules.AdvanceOf(-9, PartnerCatalogue.BringsMoney, PartnerKind.Company) == 4500000L,
            "partners: a firm with nobody building is advanced on the floor of 16 points");
        // an advance is paid against what a product takes, never from nothing
        Check(PartnerRules.AdvanceBacked(0) == 0 && PartnerRules.AdvanceBacked(-7) == 0 && PartnerRules.AdvanceBacked(10000000L) == 9000000L, "partners: an advance is backed by three months of three tenths of a month's takings, and nothing is backed by none");
        Check(PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 0, 0) == 0 && PartnerRules.AdvanceNow(400, PartnerCatalogue.BringsReach, PartnerKind.Company, 0, 0) == 0
              && PartnerRules.AdvanceNow(0, PartnerCatalogue.BringsMoney, PartnerKind.Company, 0, 0) == 0, "partners: a product that takes nothing is advanced nothing, whatever its firm puts on it");
        Check(PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 10000000L, 0) == 9000000L && PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 20000000L, 0) == advance
              && PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsPeople, PartnerKind.Company, 20000000L, 0) == 0 && PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Startup, 20000000L, 0) == 0,
            "partners: the advance is the work figure or what the takings back, whichever is less, and none for people alone or a startup");
        Check(PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 10000000L, 4000000L) == 5000000L && PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 10000000L, 9000000L) == 0
              && PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 10000000L, 99000000L) == 0 && PartnerRules.AdvanceNow(40, PartnerCatalogue.BringsMoney, PartnerKind.Company, 10000000L, -5L) == 9000000L,
            "partners: a renewal adds only what the takings back beyond what is still owed");
        bool bounded = true;
        for (int own = 0; own <= 500; own += 7)
        {
            for (long month = -1; month <= 400000000L; month = month < 1 ? month + 1 : month * 3)
            {
                long now = PartnerRules.AdvanceNow(own, PartnerCatalogue.BringsMoney, PartnerKind.Company, month, 0);
                bounded &= now >= 0 && now <= PartnerRules.AdvanceBacked(month) && now <= PartnerRules.AdvanceOf(own, PartnerCatalogue.BringsMoney, PartnerKind.Company) && (month > 0 || now == 0);
            }
        }
        Check(bounded && PartnerRules.AdvanceBacked(long.MaxValue) > 0 && PartnerRules.AdvanceNow(1000000, PartnerCatalogue.BringsMoney, PartnerKind.Company, long.MaxValue, 0) > 0,
            "partners: whatever the firm puts on a product, the advance is never more than three tenths of three months of what it takes, and a huge month does not overflow");
        // the partner's share, at the figure the advance is sized by, earns it back in the three months the takings hold
        long backed = PartnerRules.AdvanceNow(1000, PartnerCatalogue.BringsMoney, PartnerKind.Company, 30000000L, 0), owedNow = backed, repaidNow = 0;
        for (int day = 0; day < 90; day++)
        {
            PartnerDay dayOf = PartnerRules.Settle(PartnerCatalogue.AdvanceShare, 0, 1000000L, 0, 0, owedNow);
            repaidNow += dayOf.Repaid;
            owedNow -= dayOf.Repaid;
        }
        Check(backed == 27000000L && repaidNow == backed && owedNow == 0, "partners: at three tenths of takings that hold, the share earns the advance back in three months (" + repaidNow + " of " + backed + ")");
        Check(PartnerRules.Boost(PartnerCatalogue.BringsPeople, true) == 0 && PartnerRules.Boost(PartnerCatalogue.BringsMoney, true) == 0 && PartnerRules.Boost(PartnerCatalogue.BringsReach, false) == 400
              && PartnerRules.Boost(PartnerCatalogue.BringsReach, true) == 550, "partners: a partner's sales add 400 awareness, 550 where it sells, and nothing unless asked");
        Check(PartnerRules.Fee(0) == 250000L && PartnerRules.Fee(100) == 125000L && PartnerRules.Fee(50) == 187500L && PartnerRules.Fee(900) == 125000L && PartnerRules.Fee(-5) == 250000L,
            "partners: the fee is 2,500 dollars at the start's prices and half of it with Law at 100");
        Check(PartnerRules.TermDays(PartnerCatalogue.TermHalf) == 180 && PartnerRules.TermDays(PartnerCatalogue.TermYear) == 360 && PartnerRules.TermDays(PartnerCatalogue.TermTwo) == 720
              && PartnerRules.TermDays(-3) == 180 && PartnerRules.TermDays(99) == 720, "partners: a term is its billing months, the one clock");
    }

    // ---------------------------------------------------------------- the points

    private static void PartnerPointsChecks()
    {
        int light = PartnerCatalogue.HelpLight, full = PartnerCatalogue.HelpFull, lead = PartnerCatalogue.HelpLead;
        int cap = PartnerRules.Cap(PartnerKind.Company, Abacus, 0);
        Check(cap == 384, "partners: Abacus Lane's project team is 384 points a day (" + cap + ")");
        Check(PartnerRules.Points(cap, 40, light) == 20 && PartnerRules.Points(cap, 40, full) == 40 && PartnerRules.Points(cap, 40, lead) == 80,
            "partners: a firm of five engineers (40 points) gets 20, 40 and 80 a day from a partner");
        int big = PartnerRules.Cap(PartnerKind.Company, Signpost, 0);
        Check(big == 800 && PartnerRules.Points(big, 1923, full) == 800 && PartnerRules.Points(big, 1923, light) == 800 && PartnerRules.Points(big, 1923, lead) == 800,
            "partners: a firm of 121 engineers (1,923 points) with Signpost is capped at 800");
        Check(PartnerRules.Points(cap, 0, light) == 8 && PartnerRules.Points(cap, 0, full) == 16 && PartnerRules.Points(cap, 0, lead) == 32 && PartnerRules.Points(cap, -50, full) == 16,
            "partners: a firm with nobody building still counts for 16 points, 8, 16 and 32 a day");
        Check(PartnerRules.Points(0, 100, lead) == 0 && PartnerRules.Points(-5, 100, lead) == 0, "partners: a partner with no team puts nothing on a product");
        Check(PartnerRules.Points(cap, 40, -1) == 20 && PartnerRules.Points(cap, 40, 99) == 80, "partners: a help out of range is the nearest one");
        Check(PartnerRules.Points(int.MaxValue, int.MaxValue, lead) == int.MaxValue && PartnerRules.Points(10, int.MaxValue, lead) == 10, "partners: the points cannot overflow");
        var named = new Dictionary<string, int>();
        for (int c = 0; c < HiringCatalogue.RivalFirms.Length; c++)
        {
            named[HiringCatalogue.RivalFirms[c]] = PartnerRules.Cap(PartnerKind.Company, c, 0);
        }
        Check(named["Codeharbour Software"] == 640 && named["Abacus Lane Software"] == 384 && named["Shopfront Online"] == 480 && named["Tallyrow Analytics"] == 560 && named["Signpost Search"] == 800
              && named["Ledgerline Payments"] == 440, "partners: the six software companies' caps are four times their teams");
        Check(named.Count(x => x.Value > 0 && PartnerRules.Partners(Array.IndexOf(HiringCatalogue.RivalFirms, x.Key))) == 6 && named["Pixel Harbour Games"] == 640 && !PartnerRules.Partners(PartnerCatalogue.StudioCompany)
              && named["Skyvault Systems"] == 0 && PartnerRules.Cap(PartnerKind.Company, 99, 0) == 0 && PartnerRules.Cap(PartnerKind.Company, -1, 0) == 0,
            "partners: only the six companies that put a team on software can partner a product, and the game studio alone a game");
        Check(PartnerRules.Cap(PartnerKind.Startup, 7, 0) == 24 && PartnerRules.Cap(PartnerKind.Startup, 7, 1) == 48 && PartnerRules.Cap(PartnerKind.Startup, 7, 3) == 96 && PartnerRules.Cap(PartnerKind.Startup, 7, 9) == 96
              && PartnerRules.Cap(PartnerKind.Startup, 7, -2) == 24, "partners: a startup's team is 24 to 96 points a day by its rounds");
        Check(PartnerRules.SellsIn(PartnerKind.Company, Signpost, (int)SectorMarket.Apps, -1) && !PartnerRules.SellsIn(PartnerKind.Company, Signpost, (int)SectorMarket.BusinessSoftware, -1)
              && PartnerRules.SellsIn(PartnerKind.Company, Abacus, (int)SectorMarket.BusinessSoftware, -1) && !PartnerRules.SellsIn(PartnerKind.Company, Abacus, -1, -1)
              && PartnerRules.SellsIn(PartnerKind.Startup, 4, (int)SectorMarket.Apps, (int)SectorMarket.Apps) && !PartnerRules.SellsIn(PartnerKind.Startup, 4, (int)SectorMarket.Apps, (int)SectorMarket.Licences),
            "partners: a partner sells in the markets the sector gives it, a startup in its own");
        // a feature is built in the days the points say: a product with a partner builds faster than one without, by the points added
        int built = 0, builtAlone = 0;
        for (int with = 0; with < 2; with++)
        {
            var file = new FirmsFile { Seed = 3 };
            var firm = new Firm { Place = "Firm~1" };
            Product p = FirmsRules.NewProduct(file, "Firm~1", ProductKind.Saas, Segment.Business, 0, "Test");
            Crew crew = Team(5);
            for (int day = 0; day < 120; day++)
            {
                int give = 40 + (with == 1 ? PartnerRules.Points(cap, 40, full) : 0);
                FirmsRules.Build(firm, p, crew, give, 0, SectorCatalogue.FeaturesMost, SectorRules.ProductBoost(crew), 0);
            }
            if (with == 1)
            {
                built = p.Features;
            }
            else
            {
                builtAlone = p.Features;
            }
        }
        Check(builtAlone > 0 && built > builtAlone && built <= builtAlone * 3, "partners: a full partner makes the same firm build more features in the same days (" + builtAlone + " alone, " + built + " with)");
    }

    // ---------------------------------------------------------------- the day's money

    private static void PartnerConservationChecks()
    {
        foreach (int level in new[] { 1000, 2500 })
        {
            foreach (int costs in new[] { PartnerCatalogue.CostsEffort, PartnerCatalogue.CostsThey, PartnerCatalogue.CostsYou })
            {
                var rnd = new Random(77 + costs);
                long advance = PartnerRules.AdvanceOf(40, PartnerCatalogue.BringsReach, PartnerKind.Company);
                Partnership d = PartnerDeal(brings: PartnerCatalogue.BringsReach, costs: costs, who: Signpost, advance: advance);
                d.Head = PartnerRules.HeadOf(3, 0);
                d.Mine = d.Head;
                int cap = PartnerRules.Cap(PartnerKind.Company, Signpost, 0);
                long shareSum = 0, paidSum = 0, repaidSum = 0, carriedSum = 0, costSum = 0, bookedPaid = 0, bookedCarried = 0, takingsSum = 0;
                bool split = true, carriedOk = true, recoupOk = true, nonNegative = true;
                for (int day = 101; day <= 500; day++)
                {
                    int own = 30 + rnd.Next(20);
                    PartnerRules.Accrue(d, day, own, PartnerRules.Points(cap, own, d.Help));
                    long takings = day % 7 == 0 ? 0 : rnd.Next(0, 5000000), hosting = rnd.Next(0, 800000), marketing = rnd.Next(0, 800000);
                    int share = PartnerRules.Share(d);
                    PartnerDay x = PartnerRules.Settle(share, PartnerRules.Carry(d.Costs, share), takings, hosting, marketing, d.Owed);
                    split &= x.Share == x.Repaid + x.Paid && x.Share == takings * share / 1000;
                    carriedOk &= x.Carried <= hosting + marketing;
                    nonNegative &= x.Share >= 0 && x.Repaid >= 0 && x.Paid >= 0 && x.Carried >= 0;
                    d.Recouped += x.Repaid;
                    recoupOk &= d.Recouped <= d.Advance && d.Owed >= 0;
                    d.Paid += x.Paid;
                    d.Carried += x.Carried;
                    shareSum += x.Share;
                    paidSum += x.Paid;
                    repaidSum += x.Repaid;
                    carriedSum += x.Carried;
                    costSum += hosting + marketing;
                    takingsSum += takings;
                    bookedPaid += x.Paid * level / 1000;
                    bookedCarried += x.Carried * level / 1000;
                }
                string tag = " (costs " + costs + ", level " + level + ")";
                Check(split && nonNegative, "partners: every day the share is what was repaid plus what was paid, to the cent, and nothing is below zero" + tag);
                Check(carriedOk && carriedSum <= costSum, "partners: the costs a partner carries never pass the day's costs" + tag);
                Check(recoupOk && repaidSum == d.Recouped && repaidSum <= advance, "partners: the advance earned back never passes the advance" + tag);
                Check(shareSum == paidSum + repaidSum, "partners: over the deal what was paid plus what earned the advance back is the whole share" + tag);
                Check(repaidSum == Math.Min(advance, shareSum) || d.Recouped == advance, "partners: the share goes to the advance first, then to the partner" + tag);
                Check(bookedPaid <= paidSum * level / 1000 && paidSum * level / 1000 - bookedPaid < 400 && bookedCarried <= carriedSum * level / 1000 && carriedSum * level / 1000 - bookedCarried < 400,
                    "partners: booked at today's prices every cent is accounted for but the daily rounding" + tag);
                Check(shareSum * 1000 <= takingsSum * PartnerCatalogue.ShareMost, "partners: the partner never takes more than six tenths of the takings" + tag);
            }
        }
        PartnerDay none = PartnerRules.Settle(500, 500, 0, 0, 0, 1000);
        PartnerDay huge = PartnerRules.Settle(600, 1000, 1000000000000L, 1000000000000L, 1000000000000L, 0);
        PartnerDay bad = PartnerRules.Settle(5000, -5, -100, -100, -100, -100);
        Check(none.Share == 0 && none.Paid == 0 && none.Carried == 0 && huge.Paid == 600000000000L && huge.Carried == 2000000000000L && bad.Share == 0 && bad.Carried == 0,
            "partners: no takings, huge takings and nonsense settle without a fault");
        PartnerDay owed = PartnerRules.Settle(500, 0, 1000, 0, 0, 200);
        PartnerDay cleared = PartnerRules.Settle(500, 0, 1000, 0, 0, 900);
        Check(owed.Repaid == 200 && owed.Paid == 300 && cleared.Repaid == 500 && cleared.Paid == 0, "partners: a share first covers what the advance has left to earn back");
    }

    // ---------------------------------------------------------------- the partner's yes

    private static void PartnerAcceptChecks()
    {
        var usual = new PartnerTerms { Help = PartnerCatalogue.HelpFull, Brings = PartnerCatalogue.BringsPeople, Costs = PartnerCatalogue.CostsEffort, Term = PartnerCatalogue.TermYear };
        Check(PartnerRules.Accept(usual, 40, 40, 20, 700, false, false, false, false) == 680, "partners: a typical player asking a full partner for a year has 68 per cent (the table's figures: 690 less 40 for a full partner, plus 30 for a year)");
        var hard = new PartnerTerms { Help = PartnerCatalogue.HelpLead, Brings = PartnerCatalogue.BringsReach, Costs = PartnerCatalogue.CostsThey, Term = PartnerCatalogue.TermHalf };
        Check(PartnerRules.Accept(hard, 40, 40, 20, 700, false, false, false, false) == 280, "partners: a lead partner with money and sales, carrying all the costs, for six months, has 28 per cent");
        Check(PartnerRules.Accept(usual, 40, 40, 20, 700, false, false, false, false) == PartnerRules.Accept(usual, 40, 40, 20, 700, false, false, false, false), "partners: the same terms give the same odds");
        var worst = new PartnerTerms { Help = PartnerCatalogue.HelpLead, Brings = PartnerCatalogue.BringsReach, Costs = PartnerCatalogue.CostsThey, Term = PartnerCatalogue.TermHalf };
        var best = new PartnerTerms { Help = PartnerCatalogue.HelpLight, Brings = PartnerCatalogue.BringsPeople, Costs = PartnerCatalogue.CostsYou, Term = PartnerCatalogue.TermTwo };
        Check(PartnerRules.Accept(worst, 0, 0, 0, 0, false, true, true, false) == PartnerCatalogue.AcceptLeast, "partners: the least a partner says yes is 50 in a thousand");
        Check(PartnerRules.Accept(best, 100, 100, 100, 1000, true, false, false, true) == PartnerCatalogue.AcceptMost, "partners: the most a partner says yes is 950 in a thousand");
        Check(PartnerRules.Accept(usual, -50, 900, 400, -300, false, false, false, false) >= PartnerCatalogue.AcceptLeast && PartnerRules.Accept(usual, 1000, 1000, 1000, 5000, true, true, false, true) <= PartnerCatalogue.AcceptMost,
            "partners: skills and names out of range stay within the bounds");
        bool monotone = true;
        for (int rel = 0; rel <= 100; rel += 20)
        {
            for (int rep = 0; rep <= 1000; rep += 250)
            {
                for (int help = 0; help < 3; help++)
                {
                    for (int brings = 0; brings < 3; brings++)
                    {
                        for (int costs = 0; costs < 3; costs++)
                        {
                            for (int term = 0; term < 3; term++)
                            {
                                var t = new PartnerTerms { Help = help, Brings = brings, Costs = costs, Term = term };
                                int o = PartnerRules.Accept(t, rel, 30, 30, rep, false, false, false, false);
                                monotone &= help == 0 || o <= PartnerRules.Accept(new PartnerTerms { Help = help - 1, Brings = brings, Costs = costs, Term = term }, rel, 30, 30, rep, false, false, false, false);
                                monotone &= brings == 0 || o <= PartnerRules.Accept(new PartnerTerms { Help = help, Brings = brings - 1, Costs = costs, Term = term }, rel, 30, 30, rep, false, false, false, false);
                                int they = PartnerRules.Accept(new PartnerTerms { Help = help, Brings = brings, Costs = PartnerCatalogue.CostsThey, Term = term }, rel, 30, 30, rep, false, false, false, false);
                                int effort = PartnerRules.Accept(new PartnerTerms { Help = help, Brings = brings, Costs = PartnerCatalogue.CostsEffort, Term = term }, rel, 30, 30, rep, false, false, false, false);
                                int you = PartnerRules.Accept(new PartnerTerms { Help = help, Brings = brings, Costs = PartnerCatalogue.CostsYou, Term = term }, rel, 30, 30, rep, false, false, false, false);
                                monotone &= they <= effort && effort <= you;
                                monotone &= term == 0 || o >= PartnerRules.Accept(new PartnerTerms { Help = help, Brings = brings, Costs = costs, Term = term - 1 }, rel, 30, 30, rep, false, false, false, false);
                            }
                        }
                    }
                }
            }
        }
        Check(monotone, "partners: asking for more never raises the odds, carrying more or offering a longer term never lowers them");
        Check(PartnerRules.Accept(usual, 40, 40, 20, 700, false, true, true, false) == 620 && PartnerRules.Accept(usual, 40, 40, 20, 700, false, true, false, false) == 680
              && PartnerRules.Accept(usual, 40, 40, 20, 700, true, false, false, false) == 780 && PartnerRules.Accept(usual, 40, 40, 20, 700, false, false, false, true) == 720,
            "partners: a rival in the market of a product that is behind it takes 60, a startup adds 100, a product with customers adds 40");
        Check(PartnerRules.Mood(1000) == 2 && PartnerRules.Mood(700) == 2 && PartnerRules.Mood(699) == 1 && PartnerRules.Mood(450) == 1 && PartnerRules.Mood(449) == 0 && PartnerRules.Mood(0) == 0,
            "partners: keen from 700, open from 450, hard under");
        // the roll: the same for the same save, product, partner and day; the share of yeses follows the odds
        int yes = 0;
        for (int day = 0; day < 20000; day++)
        {
            yes += PartnerRules.Yes(55, 3, PartnerCatalogue.KeyOf(PartnerKind.Company, Signpost), day, 690) ? 1 : 0;
        }
        Check(yes > 13400 && yes < 14200, "partners: over 20,000 days a partner with 69 per cent says yes about that often (" + yes + ")");
        bool same = true, never = true, always = true;
        for (int day = 0; day < 500; day++)
        {
            same &= PartnerRules.Yes(55, 3, 6, day, 500) == PartnerRules.Yes(55, 3, 6, day, 500);
            never &= !PartnerRules.Yes(55, 3, 6, day, 0);
            always &= PartnerRules.Yes(55, 3, 6, day, 1000);
        }
        Check(same && never && always, "partners: the roll is the same every time and moves with the odds from none to all");
        bool moves = false;
        for (int day = 0; day < 500 && !moves; day++)
        {
            moves = PartnerRules.Yes(55, 3, 6, day, 500) != PartnerRules.Yes(56, 3, 6, day, 500) || PartnerRules.Yes(55, 3, 6, day, 500) != PartnerRules.Yes(55, 3, 7, day, 500);
        }
        Check(moves, "partners: another save or another partner rolls its own dice");
        var rude = new PartnerTerms { Help = PartnerCatalogue.HelpLead, Brings = PartnerCatalogue.BringsReach, Costs = PartnerCatalogue.CostsThey, Term = PartnerCatalogue.TermHalf };
        Check(PartnerRules.RefusedBy(usual, 300) == 1 && PartnerRules.RefusedBy(rude, 700) == 2 && PartnerRules.RefusedBy(usual, 0) == 1 && PartnerRules.RefusedBy(rude, 0) == 2 && PartnerRules.RefusedBy(usual, 900) == 2,
            "partners: a refusal says the name when the name took off more, and the ask otherwise");
        var lightest = new PartnerTerms { Help = PartnerCatalogue.HelpLight, Brings = PartnerCatalogue.BringsPeople, Costs = PartnerCatalogue.CostsEffort, Term = PartnerCatalogue.TermHalf };
        Check(PartnerRules.RefusedBy(lightest, 900) == PartnerNoBy.Luck && PartnerRules.RefusedBy(lightest, 500) == PartnerNoBy.Luck && PartnerRules.RefusedBy(lightest, 300) == PartnerNoBy.Name
              && PartnerRules.RefusedBy(usual, 900, 950) == PartnerNoBy.Luck && PartnerRules.RefusedBy(usual, 900, 700) == PartnerNoBy.Luck && PartnerRules.RefusedBy(usual, 900, 400) == PartnerNoBy.Ask
              && PartnerRules.RefusedBy(rude, 700, 100) == PartnerNoBy.Ask && PartnerRules.RefusedBy(usual, 300, 100) == PartnerNoBy.Name,
            "partners: a refusal blames luck when neither the name nor the ask took anything off the odds, or the partner was keen, and says nothing false then");
        Check(PartnerText.RefusedKeys(PartnerNoBy.Name) == PartnerText.RefusedNameKeys && PartnerText.RefusedKeys(PartnerNoBy.Ask) == PartnerText.RefusedAskKeys
              && PartnerText.RefusedKeys(PartnerNoBy.Luck) == PartnerText.RefusedLuckKeys && PartnerText.RefusedKeys(0) == PartnerText.RefusedLuckKeys, "partners: each reason for a refusal has its own lines");
    }

    // ---------------------------------------------------------------- who can be asked

    private static PartnerSight PartnerSightFor(int market, int reputation, bool partnerable = true, int day = 200)
    {
        return new PartnerSight { Place = "Firm~1", ProductId = 1, Market = market, Day = day, Reputation = reputation, Features = 5, MarketAverage = 4, Live = false, Partnerable = partnerable, Relationships = 40, Selling = 40, Law = 20 };
    }

    private static string[] PartnerNames(List<PartnerChoice> list) => list.Select(c => c.Name).ToArray();

    private static void PartnerPickChecks()
    {
        var file = new PartnerFile { Seed = 5 };
        var into = new List<PartnerChoice>();
        PartnerSight s = PartnerSightFor((int)SectorMarket.Apps, 500);
        PartnerRules.Candidates(file, s, into);
        string[] expected = { "Signpost Search", "Ledgerline Payments", "Shopfront Online", "Codeharbour Software", "Tallyrow Analytics", "Abacus Lane Software" };
        Check(PartnerNames(into).SequenceEqual(expected), "partners: a firm of a plain name in apps is offered the three companies that sell apps first, by their names, then the rest (" + string.Join(", ", PartnerNames(into)) + ")");
        Check(into.All(c => c.Open && c.Cap > 0 && c.Odds >= PartnerCatalogue.AcceptLeast) && into[0].Sells && !into[3].Sells && into[0].Reach == 550 && into[3].Reach == 400,
            "partners: each candidate is open, with its cap, its odds and the reach it would bring");
        PartnerRules.Candidates(file, PartnerSightFor((int)SectorMarket.Apps, 750), into);
        Check(PartnerNames(into).SequenceEqual(new[] { "Signpost Search", "Codeharbour Software", "Ledgerline Payments", "Shopfront Online", "Tallyrow Analytics", "Abacus Lane Software" }),
            "partners: a partner that sells in the market comes first only when its name is better than the firm's (" + string.Join(", ", PartnerNames(into)) + ")");
        Check(!PartnerNames(into).Contains("Pixel Harbour Games") && !PartnerNames(into).Contains("Skyvault Systems") && !PartnerNames(into).Contains("Circuitry Works"), "partners: a studio of games and the firms that make no software are never offered");
        // startups: at most eight in all, after the companies, by their id whatever order they come in
        var startups = new List<PartnerStartup>();
        for (int i = 0; i < 10; i++)
        {
            startups.Add(new PartnerStartup { Id = 40 - i, Stage = i % 4, Market = (int)SectorMarket.Apps, Name = "Startup " + (40 - i) });
        }
        PartnerSight withStartups = PartnerSightFor((int)SectorMarket.Apps, 500);
        withStartups.Startups = startups;
        PartnerRules.Candidates(file, withStartups, into);
        string[] first = PartnerNames(into);
        startups.Reverse();
        PartnerRules.Candidates(file, withStartups, into);
        Check(into.Count == PartnerCatalogue.CandidatesMost && first.SequenceEqual(PartnerNames(into)) && first[6] == "Startup 31" && first[7] == "Startup 32",
            "partners: eight partners at most, companies first, startups by their id, the same whatever order they are read in");
        Check(into.Where(c => c.Kind == PartnerKind.Startup).All(c => c.Odds == PartnerRules.Accept(PartnerTerms.Default, 40, 40, 20, 500, true, true, false, false)),
            "partners: a startup's odds carry its extra hundred");
        // slots
        var busy = new PartnerFile { Seed = 5 };
        busy.Deals.Add(PartnerDeal(who: Signpost, productId: 8, day: 150));
        PartnerRules.Candidates(busy, s, into);
        Check(into.First(c => c.Who == Signpost).Open, "partners: a company with one deal has room for another");
        Partnership second = PartnerDeal(who: Signpost, productId: 9, day: 100);
        second.Id = 2;
        busy.Deals.Add(second);
        PartnerRules.Candidates(busy, s, into);
        PartnerChoice full = into.First(c => c.Who == Signpost);
        Check(full.Why == PartnerWhy.Busy && full.Until == Math.Min(PartnerRules.LastDay(busy.Deals[0]), PartnerRules.LastDay(second)) && full.Until == second.End,
            "partners: a company in two deals is busy until the first of them ends (" + full.Why + ", " + full.Until + ")");
        Check(PartnerRules.Busy(busy, PartnerKind.Company, Signpost, null, null, out int until) && until == second.End && !PartnerRules.Busy(busy, PartnerKind.Company, Abacus, null, null, out int none) && none == 0,
            "partners: busy says when, and not busy says nothing");
        var city = new int[HiringCatalogue.RivalFirms.Length];
        city[Abacus] = 2;
        PartnerSight cityBusy = s;
        cityBusy.CityBusy = city;
        PartnerRules.Candidates(new PartnerFile(), cityBusy, into);
        Check(into.First(c => c.Who == Abacus).Why == PartnerWhy.Busy && into.First(c => c.Who == Abacus).Until == 0, "partners: the city's deals fill a company's slots with the player's");
        city[Abacus] = 1;
        busy.Deals.Clear();
        busy.Deals.Add(PartnerDeal(who: Abacus, productId: 8, day: 100));
        PartnerRules.Candidates(busy, cityBusy, into);
        Check(into.First(c => c.Who == Abacus).Why == PartnerWhy.Busy, "partners: one deal of the player's and one of the city's make two");
        var oneStartup = new PartnerFile();
        oneStartup.Deals.Add(PartnerDeal(who: 40, kind: PartnerKind.Startup, productId: 8, day: 100));
        PartnerSight st = PartnerSightFor((int)SectorMarket.Apps, 500);
        st.Startups = new List<PartnerStartup> { new PartnerStartup { Id = 40, Market = (int)SectorMarket.Apps, Name = "Taken" }, new PartnerStartup { Id = 41, Market = (int)SectorMarket.Apps, Name = "Free" } };
        PartnerRules.Candidates(oneStartup, st, into);
        Check(into.First(c => c.Name == "Taken").Why == PartnerWhy.Busy && into.First(c => c.Name == "Free").Open, "partners: a startup takes one deal");
        st.CityStartups = new List<int> { 41 };
        PartnerRules.Candidates(oneStartup, st, into);
        Check(into.First(c => c.Name == "Free").Why == PartnerWhy.Busy, "partners: a startup the city backs has no room");
        // a refusal closes the product to that partner for thirty days, and only that partner
        var refused = new PartnerFile();
        refused.Refusals.Add(new PartnerRefusal { Place = "Firm~1", ProductId = 1, Kind = PartnerKind.Company, Who = Signpost, Until = 230 });
        PartnerRules.Candidates(refused, PartnerSightFor((int)SectorMarket.Apps, 500, day: 200), into);
        PartnerChoice no = into.First(c => c.Who == Signpost);
        Check(no.Why == PartnerWhy.Refused && no.Until == 230 && into.Count(c => c.Open) == 5, "partners: a partner that said no is closed until its day and the others are not");
        PartnerRules.Candidates(refused, PartnerSightFor((int)SectorMarket.Apps, 500, day: 230), into);
        Check(into.All(c => c.Open), "partners: on the day it is over the partner can be asked again");
        // a product that cannot take a partner, and one that has one
        var taken = new PartnerFile();
        taken.Deals.Add(PartnerDeal(productId: 1));
        Check(PartnerRules.Candidates(taken, s, into) == 0 && PartnerRules.ProductWhy(taken, s) == PartnerWhy.Taken, "partners: a product with a partner is offered no second one");
        Check(PartnerRules.Candidates(file, PartnerSightFor(-1, 500, partnerable: false), into) == 0 && PartnerRules.ProductWhy(file, PartnerSightFor(-1, 500, partnerable: false)) == PartnerWhy.Product
              && PartnerRules.ProductWhy(file, s) == PartnerWhy.None && PartnerRules.ProductWhy(null, s) == PartnerWhy.None, "partners: a game or a withdrawn product takes no partner");
        Check(PartnerWhy.Keys.Length == 8 && PartnerWhy.Waiting == 6 && PartnerWhy.Desks == 7 && PartnerWhy.Key(-4) == PartnerWhy.Keys[0] && PartnerWhy.Key(99) == PartnerWhy.Keys[0], "partners: every reason has its line");
    }
}
