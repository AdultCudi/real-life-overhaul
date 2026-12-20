using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using RealLifeOverhaul;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Staffing;
using RealLifeOverhaul.Tech;
using ProductKind = RealLifeOverhaul.Tech.ProductKind;

// The support companies (Tech/Support): a kind of tech firm that answers customers for the player's other firms and for outside clients. A player asked for a company the products'
// support can be handed to, with service levels, a pool of tickets by customer type, contracts for outside clients and products left on support only. Checked here: the team's day, the
// sharing out, satisfaction and churn, the money between the player's own firms (a cost and a credit, never sales), the contracts and the offers, the city's own providers and what
// bought support does to a rival's product, the records' mending and moving, the save, the roles and the desk, the income options and the team plan (SupportChecks.Plan), the day's cost,
// the texts and the sources.
internal static partial class Program
{
    private static void Support()
    {
        int before = _run, failedBefore = _failed;
        var watch = Stopwatch.StartNew();
        SupCatalogue();
        SupTeam();
        SupShare();
        SupPleased();
        SupSale();
        SupMoney();
        SupProfit();
        SupPool();
        SupContract();
        SupOffers();
        SupWorld();
        SupMend();
        SupMove();
        SupSave();
        SupBooks();
        SupRoles();
        SupHours();
        SupPlan();
        SupWeek();
        SupFeelings();
        SupCost();
        SupSectorPage();
        SupTexts();
        SupSources();
        Console.WriteLine("  Support companies: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    private const int SupMonth = FirmsCatalogue.MonthDays;

    private static Crew SupCrew(int agents, int leads = 0, int fixers = 0, int managers = 0) =>
        new Crew { AgentDays = agents * 1000, LeadDays = leads * 1000, FixerDays = fixers * 1000, ManagerDays = managers * 1000, SupportDays = (agents + leads + fixers) * 1000 };

    private static SupportProvider SupCompany(string place, Crew crew, int name = 500) => new SupportProvider { Place = place, Support = true, Crew = crew, Name = name };

    private static SupportProvider SupMaker(string place, Crew crew) => new SupportProvider { Place = place, Support = false, Crew = crew, Name = 500 };

    // A firms' file with a maker ("m", a software studio) and a support company ("s"), and one product of each segment on sale at the maker.
    private static FirmsFile SupFirms(out Product people, out Product business, out Product enterprise)
    {
        var ff = new FirmsFile { Seed = 11 };
        ff.Firms.Add(new Firm { Place = "m", Kind = (int)FirmKind.Software, Name = "Maker", Seen = true });
        ff.Firms.Add(new Firm { Place = "s", Kind = (int)FirmKind.Support, Name = "Answers", Seen = true });
        people = SupProduct(ff, "m", Segment.Consumer, 60000);
        business = SupProduct(ff, "m", Segment.Business, 5000);
        enterprise = SupProduct(ff, "m", Segment.Enterprise, 400);
        return ff;
    }

    private static Product SupProduct(FirmsFile ff, string place, Segment segment, long users)
    {
        Product p = FirmsRules.NewProduct(ff, place, ProductKind.Saas, segment, 0, "Product " + (ff.Products.Count + 1));
        p.Features = 8;
        p.Users = users;
        p.Stage = 1;
        ff.Products.Add(p);
        return p;
    }

    private static SupportContract SupRunning(SupportFile f, string place, int segment, int volume, int level, int day, int months = 12)
    {
        var c = new SupportContract { Id = f.Next(), Place = place, Kind = 0, Client = 9000 + f.Contracts.Count, Name = "Client " + f.Contracts.Count, Segment = segment, Size = 1, Volume = volume };
        c.Stage = (int)SupportStage.Offered;
        c.Offered = day;
        c.OfferEnd = day + SupportCatalogue.OfferDays;
        SupportRules.Sign(c, Array.IndexOf(SupportCatalogue.TermMonths, months), level, day);
        f.Contracts.Add(c);
        return c;
    }

    // ---------------------------------------------------------------- the catalogue

    private static void SupCatalogue()
    {
        int levels = SupportCatalogue.Levels;
        bool tables = SupportCatalogue.EffortMille.Length == levels && SupportCatalogue.SatisfactionAim.Length == levels && SupportCatalogue.ChargeMille.Length == levels
                      && SupportCatalogue.TicketFee.Length == levels && SupportCatalogue.AccountFee.Length == levels && SupportCatalogue.ServiceFloor.Length == levels
                      && SupportCatalogue.LevelRetainer.Length == levels && SupportCatalogue.AccountsPerManager.Length == 3 && SupportCatalogue.SizeTickets.Length == 3
                      && SupportCatalogue.SizeRetainer.Length == 3 && SupportCatalogue.TermMonths.Length == SupportCatalogue.TermsKinds
                      && SupportCatalogue.TermFee.Length == SupportCatalogue.TermsKinds;
        bool rising = true;
        for (int l = 0; l < levels; l++)
        {
            tables &= SupportCatalogue.AccountFee[l].Length == 3;
            if (l == 0)
            {
                continue;
            }
            rising &= SupportCatalogue.EffortMille[l] > SupportCatalogue.EffortMille[l - 1] && SupportCatalogue.SatisfactionAim[l] > SupportCatalogue.SatisfactionAim[l - 1]
                      && SupportCatalogue.ChargeMille[l] > SupportCatalogue.ChargeMille[l - 1] && SupportCatalogue.TicketFee[l] > SupportCatalogue.TicketFee[l - 1]
                      && SupportCatalogue.ServiceFloor[l] > SupportCatalogue.ServiceFloor[l - 1] && SupportCatalogue.LevelRetainer[l] > SupportCatalogue.LevelRetainer[l - 1];
            for (int s = 1; s < 3; s++)
            {
                rising &= SupportCatalogue.AccountFee[l][s] > SupportCatalogue.AccountFee[l - 1][s] && SupportCatalogue.AccountFee[l][s] > SupportCatalogue.AccountFee[l][s - 1];
            }
        }
        Check(tables, "support catalogue: every table by service level has three entries, and those by segment, size and term theirs");
        Check(rising, "support catalogue: a better service level takes longer a ticket, pleases more, charges more, bills more and promises more");
        Check(SupportCatalogue.EffortMille[0] == 1000 && SupportCatalogue.ChargeMille[0] == 0 && SupportCatalogue.AccountFee[0][1] == 0 && SupportCatalogue.AccountFee[0][2] == 0
              && SupportCatalogue.AccountsPerManager[0] == 0, "support catalogue: basic service is a plain answer with no charge and no account work, and people need no account manager");
        Check(SupportCatalogue.ChurnNeutral - SupportCatalogue.SatisfactionAim[0] / 2 == 1000 && SupportCatalogue.SatStart == SupportCatalogue.SatisfactionAim[0],
            "support catalogue: basic service at its aim leaves churn as it was, and a product's satisfaction begins there");
        Check(SupportCatalogue.TermFee[0] > SupportCatalogue.TermFee[1] && SupportCatalogue.TermFee[1] > SupportCatalogue.TermFee[2] && SupportCatalogue.TermFee[1] == 1000
              && SupportCatalogue.TermMonths[0] < SupportCatalogue.TermMonths[1] && SupportCatalogue.TermMonths[1] < SupportCatalogue.TermMonths[2],
            "support catalogue: a longer term is cheaper a month, and a year is the fee as it was offered");
        Check(SupportCatalogue.OutsidePremium > 1000 && SupportCatalogue.RivalChurnLeast < 1000 && SupportCatalogue.RivalChurnMost > 1000 && SupportCatalogue.OnlyChurn > 1000
              && SupportCatalogue.ProductShort < SupportCatalogue.ProductFine && SupportCatalogue.RivalWindow < SupportCatalogue.WindowCycle
              && SupportCatalogue.OwnRepeat < SupportCatalogue.WindowCycle && SupportCatalogue.MissEase > 0 && SupportCatalogue.MissLimit > 2,
            "support catalogue: an outside client pays more than a firm of the player's, and the bounds of the rivals' side, the telling and the shopping are in order");
        Check(FirmKind.Support == (FirmKind)7 && FirmKind.Count == (FirmKind)8 && FirmsCatalogue.MakesProducts.Length == 8 && FirmsCatalogue.TakesWork.Length == 8
              && FirmsCatalogue.MakesProducts[(int)FirmKind.Support] == 0 && FirmsCatalogue.TakesWork[(int)FirmKind.Support] == 0,
            "support catalogue: the support company is the eighth kind of firm, saved as 7, and it makes no product and takes none of the sector's contracts");
        Check(SupportCatalogue.QueueSession == "tech_support_queue" && SupportCatalogue.TalksSession == "tech_support_talks" && SupportStore.Key == "reallife:tech_support"
              && SupportStore.Version == 1, "support catalogue: the saved names are the two sessions' ids and the line's key, at version 1");
        // the city's own providers: the companies that run managed work and make no product, the same in both tables
        bool same = SupportCatalogue.RivalProviders.Length == SupportCatalogue.RivalCover.Length && CompetitorRules.CompanySupports.Length == HiringCatalogue.RivalFirms.Length;
        int managed = 1 << (int)WorkKind.Managed, listed = 0;
        for (int c = 0; same && c < CompetitorRules.CompanySupports.Length; c++)
        {
            bool provider = Array.IndexOf(SupportCatalogue.RivalProviders, c) >= 0;
            same &= CompetitorRules.CompanySupports[c] == provider && provider == ((CompetitorRules.CompanyTakes[c] & managed) != 0 && CompetitorRules.CompanyMakes[c] == 0)
                    && SupportRules.ProviderOfCompany(c) == Array.IndexOf(SupportCatalogue.RivalProviders, c);
            listed += provider ? 1 : 0;
        }
        for (int i = 0; same && i < SupportCatalogue.RivalCover.Length; i++)
        {
            same &= SupportCatalogue.RivalCover[i] >= SupportCatalogue.ServiceFloor[SupportCatalogue.Premium] && SupportCatalogue.RivalCover[i] <= 1000
                    && SupportRules.ProviderName(i) == HiringCatalogue.RivalFirms[SupportCatalogue.RivalProviders[i]];
        }
        Check(same && listed == SupportCatalogue.RivalProviders.Length && listed == 4 && SupportRules.Providers == 4 && SupportRules.ProviderName(-1).Length == 0
              && SupportRules.ProviderName(4).Length == 0,
            "support catalogue: the city's four providers are its companies that run managed work and make no product, the same in the competitors' table, each with a cover no worse than premium asks");
    }

    // ---------------------------------------------------------------- the team

    private static void SupTeam()
    {
        long one = FirmsCatalogue.TicketsPerPerson * 1000L;
        Check(FirmsCatalogue.TicketsPerPerson == 30 && SupportRules.Capacity(SupCrew(0), 0) == 0 && SupportRules.Capacity(SupCrew(1), 0) == one
              && SupportRules.Capacity(SupCrew(8), 0) == 8 * one, "support team: an agent answers thirty tickets a day, and a team without agents none");
        long coached = SupportRules.Capacity(SupCrew(8, 1), 0);
        Check(coached == 8 * one * (1000 + SupportCatalogue.LeadLift) / 1000 && SupportRules.Capacity(SupCrew(8, 3), 0) == coached
              && SupportRules.Capacity(SupCrew(10, 1), 0) == coached + 2 * one && SupportRules.Capacity(SupCrew(0, 2), 0) == 0,
            "support team: a team lead makes eight agents answer more, a lead with nobody to coach adds nothing, and the agents past eight answer as they did");
        long steady = SupportRules.Capacity(SupCrew(10, 1), SupportCatalogue.ModeSteady), queue = SupportRules.Capacity(SupCrew(10, 1), SupportCatalogue.ModeQueue),
            roots = SupportRules.Capacity(SupCrew(10, 1), SupportCatalogue.ModeRoots);
        Check(queue == steady * (1000 + SupportCatalogue.QueueBoost) / 1000 && roots == steady * (1000 - SupportCatalogue.RootsCost) / 1000 && queue > steady && roots < steady
              && SupportRules.Capacity(SupCrew(10, 1), 99) == steady,
            "support team: a week on the queue answers more, a week on root causes takes part of the agents' day, and any other week is steady");
        Check(SupportRules.Cut(SupCrew(5), false) == 0 && SupportRules.Cut(SupCrew(5, 0, 4), false) == 4 * SupportCatalogue.FixerCutEach
              && SupportRules.Cut(SupCrew(5, 0, 40), false) == SupportCatalogue.FixerCutMost && SupportRules.Cut(SupCrew(5, 0, 4), true) == 4 * SupportCatalogue.FixerCutEach * 3 / 2
              && SupportRules.Cut(SupCrew(5, 0, 40), true) == SupportCatalogue.FixerCutMost,
            "support team: each support engineer takes a share of the tickets out for good, half as much again in a week on root causes, and never more than the most");
        // a week on root causes is worth it just when it answers a larger share of the tickets: the rule against the sum itself, for every number of engineers
        bool agrees = true;
        int helped = 0;
        for (int fixers = 0; fixers <= 16; fixers++)
        {
            Crew c = SupCrew(12, 1, fixers);
            long asked = 5000000;
            long steadyCover = SupportRules.Capacity(c, SupportCatalogue.ModeSteady) * 1000000 / SupportRules.Demand(asked, SupportCatalogue.Basic, SupportRules.Cut(c, false));
            long rootsCover = SupportRules.Capacity(c, SupportCatalogue.ModeRoots) * 1000000 / SupportRules.Demand(asked, SupportCatalogue.Basic, SupportRules.Cut(c, true));
            agrees &= SupportRules.RootsHelp(c) == rootsCover > steadyCover;
            helped += SupportRules.RootsHelp(c) ? 1 : 0;
        }
        Check(agrees && helped > 0 && !SupportRules.RootsHelp(SupCrew(12, 1, 0)) && !SupportRules.RootsHelp(SupCrew(12, 1, 1)) && SupportRules.RootsHelp(SupCrew(12, 1, 6))
              && !SupportRules.RootsHelp(SupCrew(12, 1, 16)),
            "support team: root causes help just when they answer a larger share than a steady week does: not with one engineer, not with so many that their cut is at its most (" + helped
            + " of 17 teams)");
        var desk = new SupportDesk { Place = "s", Mode = SupportCatalogue.ModeQueue, ModeUntil = 20 };
        var onRoots = new SupportDesk { Place = "s", Mode = SupportCatalogue.ModeRoots, ModeUntil = 20 };
        Check(SupportRules.QueueBurnout(desk, 14) == SupportCatalogue.QueueBurnout && SupportRules.QueueBurnout(desk, 20) == SupportCatalogue.QueueBurnout
              && SupportRules.QueueBurnout(desk, 21) == 0 && SupportRules.QueueBurnout(onRoots, 14) == 0 && SupportRules.QueueBurnout(null, 14) == 0
              && SupportRules.QueueBurnout(new SupportDesk(), 0) == 0 && SupportCatalogue.QueueBurnout == MeetingRules.PushBurnout,
            "support team: each day of a week on the queue costs the people the burnout of a pushed week, and no other week costs any");
        var pool = new SupportPool { Demand = 1000, Given = 800 };
        var keeping = new SupportPool { Demand = 1000, Given = 950 };
        Check(SupportRules.ModeFor(null, SupCrew(8, 1, 6)) == SupportCatalogue.ModeSteady && SupportRules.ModeFor(new SupportPool(), SupCrew(8, 1, 6)) == SupportCatalogue.ModeSteady
              && SupportRules.ModeFor(pool, SupCrew(8, 1, 6)) == SupportCatalogue.ModeQueue && SupportRules.ModeFor(keeping, SupCrew(8, 1, 6)) == SupportCatalogue.ModeRoots
              && SupportRules.ModeFor(keeping, SupCrew(8, 1, 0)) == SupportCatalogue.ModeSteady && SupportRules.ModeFor(keeping, SupCrew(8, 1, 1)) == SupportCatalogue.ModeSteady,
            "support team: a manager who holds the review puts the team on the queue while tickets go unanswered, on root causes while it keeps up and they help, and leaves it steady otherwise");
        Check(SupportRules.Demand(60000, SupportCatalogue.Basic, 0) == 60000 && SupportRules.Demand(60000, SupportCatalogue.Standard, 0) == 90000
              && SupportRules.Demand(60000, SupportCatalogue.Premium, 0) == 150000 && SupportRules.Demand(60000, SupportCatalogue.Premium, 200) == 120000
              && SupportRules.Demand(60000, 9, 0) == 150000 && SupportRules.Demand(60000, -3, 0) == 60000,
            "support team: a standard answer takes half as long again as a basic one and a premium one two and a half times, after the engineers' cut");
        int businesses = SupportCatalogue.AccountsPerManager[1], companies = SupportCatalogue.AccountsPerManager[2];
        Check(SupportRules.ManagersAsked(businesses, 1, SupportCatalogue.Standard) == 1000 && SupportRules.ManagersAsked(businesses, 1, SupportCatalogue.Premium) == 2000
              && SupportRules.ManagersAsked(companies, 2, SupportCatalogue.Standard) == 1000 && SupportRules.ManagersAsked(100000, 0, SupportCatalogue.Premium) == 0
              && SupportRules.ManagersAsked(5000, 2, SupportCatalogue.Basic) == 0 && businesses == 1000 && companies == 25,
            "support team: a standard level asks one account manager for a thousand businesses or twenty-five companies, a premium level twice that, and people and a basic level none");
        Check(SupportRules.AgentTenths(0) == 0 && SupportRules.AgentTenths(1) == 1 && SupportRules.AgentTenths(one) == 10 && SupportRules.AgentTenths(one + 1) == 11
              && SupportRules.ManagerTenths(businesses, 1, SupportCatalogue.Standard) == 10 && SupportRules.ManagerTenths(businesses + 100, 1, SupportCatalogue.Standard) == 11
              && SupportRules.ManagerTenths(businesses + 101, 1, SupportCatalogue.Standard) == 12 && SupportRules.ManagerTenths(10, 0, SupportCatalogue.Premium) == 0,
            "support team: a page's people needed are tenths of a person, rounded up");
    }

    // ---------------------------------------------------------------- sharing the answers out

    private static List<SupportItem> SupItems(params long[] demandBySegment)
    {
        var items = new List<SupportItem>();
        for (int i = 0; i < demandBySegment.Length; i++)
        {
            items.Add(new SupportItem { Id = i + 1, Segment = i % 3, Demand = demandBySegment[i] });
        }
        return items;
    }

    private static void SupShare()
    {
        List<SupportItem> items = SupItems(100000, 100000, 100000);   // people, businesses, companies
        SupportRules.Allocate(items, 150000, SupportCatalogue.PolicyType);
        Check(items[2].Cover == 1000 && items[1].Cover == 500 && items[0].Cover == 0 && items[2].Given == 100000 && items[1].Given == 50000 && items[0].Given == 0,
            "support pool: by customer type the companies are answered first, then the businesses, and people with what is left");
        SupportRules.Allocate(items, 150000, SupportCatalogue.PolicyPeople);
        Check(items[0].Cover == 1000 && items[1].Cover == 500 && items[2].Cover == 0, "support pool: with people first the order is the other way round");
        SupportRules.Allocate(items, 150000, SupportCatalogue.PolicyEven);
        Check(items[0].Cover == 500 && items[1].Cover == 500 && items[2].Cover == 500, "support pool: all alike gives every customer type the same share of its tickets");
        bool whole = true, bounded = true;
        for (int policy = 0; policy < SupportCatalogue.Policies; policy++)
        {
            SupportRules.Allocate(items, 900000, policy);
            whole &= items[0].Cover == 1000 && items[1].Cover == 1000 && items[2].Cover == 1000;
            foreach (long capacity in new long[] { 0, 1, 99999, 100000, 250001, 299999 })
            {
                List<SupportItem> mixed = SupItems(70000, 30000, 90000, 10000, 50000, 50000);
                SupportRules.Allocate(mixed, capacity, policy);
                long given = 0;
                for (int i = 0; i < mixed.Count; i++)
                {
                    given += mixed[i].Given;
                    bounded &= mixed[i].Given >= 0 && mixed[i].Given <= mixed[i].Demand && mixed[i].Cover >= 0 && mixed[i].Cover <= 1000;
                }
                bounded &= given <= capacity && given >= Math.Min(capacity, 300000) - mixed.Count;
            }
        }
        Check(whole && bounded, "support pool: a team with the time answers everything, and whatever the order no more is answered than the team's day and nothing of it is left idle");
        List<SupportItem> two = SupItems(0, 100000, 0, 0, 300000);   // two businesses' products asking a class of 400 between them
        SupportRules.Allocate(two, 200000, SupportCatalogue.PolicyType);
        Check(two[1].Given == 50000 && two[4].Given == 150000 && two[1].Cover == 500 && two[4].Cover == 500 && two[0].Cover == 1000 && two[2].Cover == 1000,
            "support pool: within a customer type every product gets the same share of what it asked, and one that asks nothing is answered in full");
        SupportRules.Allocate(two, -5, SupportCatalogue.PolicyType);
        Check(two[1].Given == 0 && two[4].Given == 0 && two[1].Cover == 0, "support pool: a team with no time answers nothing");
    }

    // ---------------------------------------------------------------- how pleased the customers are

    private static void SupPleased()
    {
        int[] aim = SupportCatalogue.SatisfactionAim;
        Check(SupportRules.Aim(SupportCatalogue.Basic, 1000, 1000, 0) == aim[0] && SupportRules.Aim(SupportCatalogue.Standard, 1000, 1000, 1) == aim[1]
              && SupportRules.Aim(SupportCatalogue.Premium, 1000, 1000, 2) == aim[2] && SupportRules.Aim(7, 1000, 1000, 2) == aim[2],
            "support satisfaction: with every ticket answered and the accounts looked after, customers are as pleased as the level aims");
        Check(SupportRules.Aim(SupportCatalogue.Basic, 0, 1000, 0) == aim[0] * SupportCatalogue.SatCoverFloor / 1000
              && SupportRules.Aim(SupportCatalogue.Basic, 500, 1000, 0) == aim[0] * (SupportCatalogue.SatCoverFloor + (1000 - SupportCatalogue.SatCoverFloor) / 2) / 1000
              && SupportRules.Aim(SupportCatalogue.Premium, 0, 1000, 0) < SupportRules.Aim(SupportCatalogue.Basic, 1000, 1000, 0),
            "support satisfaction: tickets left unanswered hold it down, to three tenths of the aim with nobody answering, and a premium level nobody answers pleases less than basic service");
        Check(SupportRules.Aim(SupportCatalogue.Standard, 1000, 0, 1) == aim[1] * SupportCatalogue.AccountFloor / 1000 && SupportRules.Aim(SupportCatalogue.Standard, 1000, 0, 0) == aim[1]
              && SupportRules.Aim(SupportCatalogue.Basic, 1000, 0, 2) == aim[0] && SupportRules.Aim(SupportCatalogue.Premium, 1000, 500, 2) < aim[2]
              && SupportRules.Aim(SupportCatalogue.Premium, 1000, 500, 2) > SupportRules.Aim(SupportCatalogue.Premium, 1000, 0, 2),
            "support satisfaction: too few account managers hold a business or enterprise product down at a level that has them, and never people's or a basic level's");
        Check(SupportRules.Step(550, 850) == 550 + SupportCatalogue.SatStep && SupportRules.Step(550, 100) == 550 - SupportCatalogue.SatStep && SupportRules.Step(690, 700) == 700
              && SupportRules.Step(700, 700) == 700 && SupportRules.Step(990, 5000) == 1000 && SupportRules.Step(10, -5000) == 0,
            "support satisfaction: it moves towards where the service puts it a few hundredths a day, and stays between nothing and all");
        Check(SupportRules.ChurnMille(SupportCatalogue.Basic, aim[0]) == 1000 && SupportRules.ChurnMille(SupportCatalogue.Standard, aim[1]) < 1000
              && SupportRules.ChurnMille(SupportCatalogue.Premium, aim[2]) < SupportRules.ChurnMille(SupportCatalogue.Standard, aim[1])
              && SupportRules.ChurnMille(SupportCatalogue.Premium, aim[0]) > 1000 && SupportRules.ChurnMille(SupportCatalogue.Basic, 0) == SupportCatalogue.ChurnNeutral,
            "support satisfaction: basic service at its aim is churn as it was, a better level at its aim keeps more customers though they pay for it (standard "
            + SupportRules.ChurnMille(SupportCatalogue.Standard, aim[1]) + ", premium " + SupportRules.ChurnMille(SupportCatalogue.Premium, aim[2])
            + " thousandths), and a charge without the service drives them away");
        var none = default(Handled);
        var basic = new Handled { Active = true, Level = SupportCatalogue.Basic, Cover = 1000, Sat = aim[0] };
        var unanswered = new Handled { Active = true, Level = SupportCatalogue.Basic, Cover = 0, Sat = aim[0] };
        var half = new Handled { Active = true, Level = SupportCatalogue.Basic, Cover = 500, Sat = aim[0] };
        var only = new Handled { Active = true, Level = SupportCatalogue.Basic, Cover = 1000, Sat = aim[0], Only = true };
        Check(SupportRules.Churn(30000, none) == 30000 && SupportRules.Churn(30000, basic) == 30000 && SupportRules.Churn(30000, unanswered) == 30000 * (1000L + FirmsCatalogue.SupportChurnMost) / 1000
              && SupportRules.Churn(30000, half) == 30000 * 1500L / 1000 && SupportRules.Churn(30000, only) == 30000L * SupportCatalogue.OnlyChurn / 1000,
            "support satisfaction: a product with no say in its support churns as it did, one at basic service fully answered too, unanswered tickets raise churn as no support did, "
            + "and a product on support only ages");
    }

    // The sale itself: a product whose support has a say loses customers by the support's rule, and one at basic service fully answered exactly as a product with enough support people did.
    private static void SupSale()
    {
        long plain = SupLost(default(Handled), 100), basic = SupLost(new Handled { Active = true, Cover = 1000, Sat = SupportCatalogue.SatisfactionAim[0] }, 0);
        long premium = SupLost(new Handled { Active = true, Level = SupportCatalogue.Premium, Cover = 1000, Sat = SupportCatalogue.SatisfactionAim[2] }, 0);
        long unanswered = SupLost(new Handled { Active = true, Cover = 0, Sat = SupportCatalogue.SatisfactionAim[0] * SupportCatalogue.SatCoverFloor / 1000 }, 100);
        long none = SupLost(default(Handled), 0);
        long only = SupLost(new Handled { Active = true, Cover = 1000, Sat = SupportCatalogue.SatisfactionAim[0], Only = true }, 100);
        Check(plain > 100 && basic == plain, "support sale: a product at basic service with every ticket answered loses customers exactly as one with enough support people did (" + plain
                                            + " of 50,000 in a quarter)");
        Check(premium < plain && only > plain && unanswered > none && none > plain,
            "support sale: premium service at its aim loses fewer customers, a product on support only more, and one nobody answers more than a firm without support people did (" + premium
            + ", " + only + ", " + unanswered + " against " + none + ")");
        long sector = SupLostSector(default(Handled), 100, out int whyPlain), sectorBasic = SupLostSector(new Handled { Active = true, Cover = 1000, Sat = SupportCatalogue.SatisfactionAim[0] }, 0, out _);
        long sectorShort = SupLostSector(new Handled { Active = true, Cover = 400, Sat = 300 }, 100, out int whyShort);
        Check(sector > 100 && sectorBasic == sector && sectorShort > sector && (whyPlain & SectorRules.WhySupport) == 0 && (whyShort & SectorRules.WhySupport) != 0,
            "support sale: under the sector's markets the same holds, and a product whose tickets go unanswered says so among its churn's causes");
    }

    private static long SupLost(Handled handled, int support)
    {
        var f = new FirmsFile { Seed = 5 };
        var firm = new Firm { Place = "p", Reputation = 500 };
        Product p = Saas(f, Segment.Business, 10, 50000);
        long lost = 0;
        for (int d = 1; d <= 90; d++)
        {
            lost += FirmsRules.Sell(f, firm, p, Team(16), support * 1000, 100 + d, 1, 1000, handled).Lost;
        }
        return lost;
    }

    private static long SupLostSector(Handled handled, int support, out int why)
    {
        SectorFile s = SectorFresh(41);
        var f = new FirmsFile { Seed = 5 };
        var firm = new Firm { Place = "p", Reputation = 500 };
        Product p = Saas(f, Segment.Business, 10, 50000);
        SectorMarketDay m = s.Markets[(int)SectorMarket.BusinessSoftware];
        long lost = 0;
        why = 0;
        for (int d = 1; d <= 90; d++)
        {
            ProductDay r = SectorRules.SellDay(f, firm, p, Team(16), support * 1000, 100 + d, m, 600, 600, 1000, 0, handled);
            lost += r.LostChurn;
            why |= r.ChurnWhy;
        }
        return lost;
    }

    // ---------------------------------------------------------------- money

    private static void SupMoney()
    {
        int[] fee = SupportCatalogue.TicketFee;
        Check(SupportRules.BillDay(60000, 0, 1000, SupportCatalogue.Basic, 0, 30000) == 60L * fee[0] && SupportRules.BillDay(60000, 0, 500, SupportCatalogue.Basic, 0, 30000) == 30L * fee[0]
              && SupportRules.BillDay(60000, 100, 1000, SupportCatalogue.Basic, 0, 30000) == 54L * fee[0] && SupportRules.BillDay(60000, 0, 0, SupportCatalogue.Premium, 2, 400) == 0,
            "support money: a support company bills the maker for each ticket it answered: none for one it left, none for one the engineers took out");
        long accounts = 120L * SupportCatalogue.AccountFee[1][1] / SupMonth;
        Check(accounts > 0 && SupportRules.BillDay(60000, 0, 1000, SupportCatalogue.Standard, 1, 120) == 60L * fee[1] + accounts
              && SupportRules.BillDay(60000, 0, 1000, SupportCatalogue.Premium, 2, 25) == 60L * fee[2] + 25L * SupportCatalogue.AccountFee[2][2] / SupMonth
              && SupportRules.BillDay(60000, 0, 1000, SupportCatalogue.Basic, 2, 25) == 60L * fee[0],
            "support money: at a standard or premium level the account work is billed for each customer too, by the month");
        var f = new FirmsFile { Seed = 3 };
        Product p = Saas(f, Segment.Business, 10, 2000);
        long month = FirmsRules.MonthlyRevenue(p);
        Check(month > 0 && SupportRules.ChargeDay(p, SupportCatalogue.Basic) == 0 && SupportRules.ChargeDay(p, SupportCatalogue.Standard) == month * SupportCatalogue.ChargeMille[1] / 1000 / SupMonth
              && SupportRules.ChargeDay(p, SupportCatalogue.Premium) == month * SupportCatalogue.ChargeMille[2] / 1000 / SupMonth
              && SupportRules.ChargeMonth(p, SupportCatalogue.Premium) == SupportRules.ChargeDay(p, SupportCatalogue.Premium) * SupMonth,
            "support money: the support charge is a share of what the product's customers pay a month, none at basic service");
        Check(SupportRules.BillMonth(p, SupportCatalogue.Standard, 0) == SupportRules.BillDay(FirmsRules.TicketsMilli(p), 0, 1000, SupportCatalogue.Standard, p.Segment, p.Users) * SupMonth
              && SupportRules.BillMonth(p, SupportCatalogue.Standard, 200) < SupportRules.BillMonth(p, SupportCatalogue.Standard, 0),
            "support money: a page's month of fees is thirty days of the product's tickets as they stand, less with support engineers");
        // a level pays its way on both sides. For one customer's month the maker is billed less for a level (its dearer tickets and the account work) than the customer is charged for
        // it, so the maker keeps a margin; and the accounts one manager looks after are billed the same sum whether they are businesses or companies, about a manager's month.
        bool margin = true, managed = true;
        for (int s = 0; s < 3; s++)
        {
            for (int l = 1; l < SupportCatalogue.Levels; l++)
            {
                long charged = (long)FirmsCatalogue.Price[s] * SupportCatalogue.ChargeMille[l] / 1000;
                long ticketsMilli = (long)FirmsCatalogue.Tickets[s] * SupMonth;   // a customer's tickets a month, thousandths
                long billedMore = ticketsMilli * (fee[l] - fee[0]) / 1000 + SupportCatalogue.AccountFee[l][s];
                margin &= billedMore > 0 && billedMore < charged;
                managed &= s == 0 || (long)SupportCatalogue.AccountFee[l][s] * SupportCatalogue.AccountsPerManager[s] / l == (long)SupportCatalogue.AccountFee[1][1] * SupportCatalogue.AccountsPerManager[1];
            }
        }
        long managerMonth = (long)SupportCatalogue.AccountFee[1][1] * SupportCatalogue.AccountsPerManager[1];
        Check(margin, "support money: for every customer type and level the maker is billed less for the level than its customers are charged for it");
        Check(managed && managerMonth >= 250000 && managerMonth <= 500000,
            "support money: the accounts one manager looks after are billed the same at every level and for businesses and companies alike, about a manager's month (" + managerMonth / 100 + ")");
        int small = SupportCatalogue.SizeTickets[0];
        long tickets = (long)small * SupMonth * fee[0] * SupportCatalogue.OutsidePremium / 1000, retainer = (long)SupportCatalogue.SizeRetainer[0] * SupportCatalogue.LevelRetainer[0] / 1000;
        Check(SupportRules.FeeOf(small, 0, SupportCatalogue.Basic, 1) == tickets + retainer
              && SupportRules.FeeOf(small, 0, SupportCatalogue.Basic, 0) == (tickets + retainer) * SupportCatalogue.TermFee[0] / 1000
              && SupportRules.FeeOf(small, 0, SupportCatalogue.Basic, 2) == (tickets + retainer) * SupportCatalogue.TermFee[2] / 1000
              && SupportRules.FeeOf(small, 0, SupportCatalogue.Basic, 9) == SupportRules.FeeOf(small, 0, SupportCatalogue.Basic, 2),
            "support money: an outside client's monthly fee is its tickets at the outside rate and a retainer for the account, cheaper a month on a longer term");
        bool more = true;
        for (int size = 0; size < 3; size++)
        {
            for (int level = 0; level < SupportCatalogue.Levels; level++)
            {
                long outside = SupportRules.FeeOf(SupportCatalogue.SizeTickets[size], size, level, 1);
                long inside = SupportRules.BillDay(SupportCatalogue.SizeTickets[size] * 1000L, 0, 1000, level, 0, 0) * SupMonth;
                more &= outside > inside && (level == 0 || outside > SupportRules.FeeOf(SupportCatalogue.SizeTickets[size], size, level - 1, 1))
                        && (size == 0 || outside > SupportRules.FeeOf(SupportCatalogue.SizeTickets[size - 1], size - 1, level, 1));
            }
        }
        Check(more, "support money: for the same tickets an outside client pays more than a firm of the player's is billed, and a larger account or a better level pays more");
        // an agent's day of outside tickets earns more than a day of wages could cost: the smallest account at basic service
        long perAgentDay = SupportRules.FeeOf(small, 0, SupportCatalogue.Basic, 1) / SupMonth * FirmsCatalogue.TicketsPerPerson / small;
        Check(perAgentDay > 15000 && perAgentDay < 60000, "support money: an agent's day on a small outside account earns between 150 and 600 at the start's prices (" + perAgentDay / 100 + ")");
    }
}
