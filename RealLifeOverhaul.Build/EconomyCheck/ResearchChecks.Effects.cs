using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// What a lab has learned does to the rules that work a product's figures, one channel at a time (the design's 4.12 checks 4 and 5): each moves its figure by exactly the stated amount in
// the stated direction, and with nothing learned, or the option off, every figure is the one it was. The old formulas the neutral checks hold the rules to are written out here from
// the rules as they stood before research, so a hook that moved a figure with nothing learned would be found against them.
internal static partial class Program
{
    // A product of the player's sold for one day by the sector's rule, from the same state each time: only its edge differs between two calls.
    private static ProductDay ResearchSale(ProductKind kind, Segment segment, ResearchEffect edge, out Product p, long users = 50000, long free = 0, int features = 12, int day = 40, int seed = 3)
    {
        var ff = new FirmsFile { Seed = seed };
        SectorFile f = SectorFresh(seed);
        var firm = new Firm { Place = "p", Reputation = 700 };
        ff.Firms.Add(firm);
        p = FirmsRules.NewProduct(ff, "p", kind, segment, 0, "Test");
        p.Features = features;
        p.Users = users;
        p.Free = free;
        p.Marketing = 3;
        ff.Products.Add(p);
        FirmsRules.Launch(p, 1);
        p.Edge = edge;
        Crew c = Team(32);
        c.Selling = 16;
        c.Reliability = 500;
        c.Security = 500;
        SectorRules.BeginDay(f, day, 1);
        SectorRules.Count(f, p);
        SectorRules.Attract(f);
        SectorMarketDay md = f.Markets[SectorRules.MarketOf(p)];
        int appeal = SectorRules.Appeal(p, firm, c, md), aware = SectorRules.Awareness(FirmsCatalogue.MarketingDay[p.Marketing], md.Buyers, SectorRules.Have(p), md.Who, p.Edge.Reach);
        SectorRules.Join(md, SectorRules.Attraction(appeal, aware));
        return SectorRules.SellDay(ff, firm, p, c, 50000, day, md, appeal, aware, 1000);
    }

    // How many days in so many a product has an outage (or a breach), with no one keeping it up and no security, at an edge: the same seeded rolls, a different chance.
    private static int ResearchRisks(ResearchEffect edge, bool breach, int days)
    {
        var ff = new FirmsFile { Seed = 7 };
        SectorFile f = SectorFresh(7);
        var firm = new Firm { Place = "p", Reputation = 700 };
        ff.Firms.Add(firm);
        Product p = FirmsRules.NewProduct(ff, "p", ProductKind.Saas, Segment.Business, 0, "Test");
        p.Features = 12;
        p.Marketing = 3;
        ff.Products.Add(p);
        FirmsRules.Launch(p, 1);
        p.Edge = edge;
        Crew c = Team(32);
        c.Reliability = 0;
        c.Security = 0;
        SectorRules.BeginDay(f, 2, 1);
        SectorRules.Count(f, p);
        SectorRules.Attract(f);
        SectorMarketDay md = f.Markets[SectorRules.MarketOf(p)];
        int appeal = SectorRules.Appeal(p, firm, c, md), aware = SectorRules.Awareness(FirmsCatalogue.MarketingDay[3], md.Buyers, 50000, md.Who, 0), count = 0;
        for (int day = 1; day <= days; day++)
        {
            p.Users = 50000;
            p.Free = 0;
            p.Carry = 0;
            firm.Reputation = 700;
            ProductDay r = SectorRules.SellDay(ff, firm, p, c, 50000, day, md, appeal, aware, 1000);
            count += (breach ? r.Breach : r.Outage) ? 1 : 0;
        }
        return count;
    }

    private static ResearchEffect Edge(ResearchChannel channel, int mille)
    {
        var e = new ResearchEffect();
        e.Add(channel, mille);
        return e;
    }

    // The figure moved by the amount stated: after is before scaled by (1000 + mille) / 1000, within a rounding; the negative control is the wrong direction, which it must refuse.
    private static bool ResearchMoved(long before, long after, int mille, long within = 0) => Math.Abs(after - before * (1000 + mille) / 1000) <= within;

    // ---------------------------------------------------------------- 4. each channel moves its figure

    private static void ResearchEffectChecks()
    {
        var seen = new HashSet<ResearchChannel>();
        // Appeal: the product's appeal against its rivals, by the sector's rule, after the curve
        var ffa = new FirmsFile { Seed = 3 };
        SectorFile fa = SectorFresh(3);
        var firma = new Firm { Place = "p", Reputation = 700 };
        Product pa = FirmsRules.NewProduct(ffa, "p", ProductKind.Saas, Segment.Business, 0, "Test");
        pa.Features = 12;
        Crew ca = Team(32);
        SectorRules.BeginDay(fa, 5, 1);
        SectorMarketDay mda = fa.Markets[(int)SectorMarket.BusinessSoftware];
        int a0 = SectorRules.Appeal(pa, firma, ca, mda);
        pa.Edge = Edge(ResearchChannel.Appeal, 30);
        int a1 = SectorRules.Appeal(pa, firma, ca, mda);
        pa.Edge = Edge(ResearchChannel.Appeal, -40);
        int a2 = SectorRules.Appeal(pa, firma, ca, mda);
        Check(a0 > 0 && a1 == (int)((long)a0 * 1030 / 1000) && a2 == (int)((long)a0 * 960 / 1000) && !ResearchMoved(a0, a1, -30) && seen.Add(ResearchChannel.Appeal),
            "research effects: appeal is the sector's rule's figure times its change, exactly (" + a0 + ", then " + a1 + " at +3.0 per cent and " + a2 + " at -4.0)");
        // Hosting, Churn and CustPace through a day's sale
        ProductDay h0 = ResearchSale(ProductKind.Saas, Segment.Business, default(ResearchEffect), out Product ph0), h1 = ResearchSale(ProductKind.Saas, Segment.Business, Edge(ResearchChannel.Hosting, -400), out Product ph1);
        Check(h0.Hosting > 0 && h1.Hosting == h0.Hosting * 600 / 1000 && ph0.Users == ph1.Users && !ResearchMoved(h0.Hosting, h1.Hosting, 400) && seen.Add(ResearchChannel.Hosting),
            "research effects: what a day's hosting costs is the sector's figure less its change (" + h0.Hosting + " cents, then " + h1.Hosting + " at -40 per cent) and nothing else of the day moves");
        ProductDay c0 = ResearchSale(ProductKind.Saas, Segment.Business, default(ResearchEffect), out _, 1000000), c1 = ResearchSale(ProductKind.Saas, Segment.Business, Edge(ResearchChannel.Churn, -500), out _, 1000000),
            c2 = ResearchSale(ProductKind.Saas, Segment.Business, Edge(ResearchChannel.Churn, 500), out _, 1000000);
        Check(c0.LostChurn > 500 && Math.Abs(2 * c1.LostChurn - c0.LostChurn) <= 3 && c1.LostChurn < c0.LostChurn && Math.Abs(2 * c2.LostChurn - 3 * c0.LostChurn) <= 4 && c2.LostChurn > c0.LostChurn && seen.Add(ResearchChannel.Churn),
            "research effects: the customers lost to churn a day are the sector's figure times its change, fewer for a minus, more for a plus (" + c1.LostChurn + ", " + c0.LostChurn + " and " + c2.LostChurn + " of a million customers)");
        ProductDay w0 = ResearchSale(ProductKind.Saas, Segment.Business, default(ResearchEffect), out _, 0), w1 = ResearchSale(ProductKind.Saas, Segment.Business, Edge(ResearchChannel.CustPace, 1000), out _, 0);
        Check(w0.Won >= 3 && Math.Abs(w1.Won - 2 * w0.Won) <= 1 && w1.Won > w0.Won && seen.Add(ResearchChannel.CustPace),
            "research effects: how many customers come in a day is the sector's pace times its change (" + w0.Won + ", then " + w1.Won + " at double)");
        // the licence's deals: the rate a day closes at is carried until a whole one closes
        ResearchSale(ProductKind.Licence, Segment.Enterprise, default(ResearchEffect), out Product l0, 0, 0, 12, 40);
        ResearchSale(ProductKind.Licence, Segment.Enterprise, Edge(ResearchChannel.Deals, 300), out Product l1, 0, 0, 12, 40);
        Check(l0.Carry > 0 && l0.Carry < 700000 && l1.Carry == l0.Carry * 1300 / 1000 && seen.Add(ResearchChannel.Deals),
            "research effects: a licence's deals a day are the sector's rate times its change (" + l0.Carry + " millionths of a deal, then " + l1.Carry + " at +30 per cent)");
        // the outage and the breach, over many seeded days: the same rolls against a different chance
        int o0 = ResearchRisks(default(ResearchEffect), false, 60000), o1 = ResearchRisks(Edge(ResearchChannel.Outage, -500), false, 60000), o2 = ResearchRisks(Edge(ResearchChannel.Outage, 500), false, 60000);
        Check(o0 > 300 && o1 < o0 && o2 > o0 && o1 * 100 >= o0 * 35 && o1 * 100 <= o0 * 65 && o2 * 100 >= o0 * 130 && o2 * 100 <= o0 * 170 && seen.Add(ResearchChannel.Outage),
            "research effects: the chance of an outage is the sector's chance times its change, half at -50 per cent and half as much again at +50 (" + o1 + ", " + o0 + " and " + o2 + " days of 60,000)");
        int b0 = ResearchRisks(default(ResearchEffect), true, 60000), b1 = ResearchRisks(Edge(ResearchChannel.Breach, -500), true, 60000), b2 = ResearchRisks(Edge(ResearchChannel.Breach, 500), true, 60000);
        Check(b0 > 100 && b1 < b0 && b2 > b0 && b1 * 100 >= b0 * 35 && b1 * 100 <= b0 * 65 && b2 * 100 >= b0 * 130 && b2 * 100 <= b0 * 170 && seen.Add(ResearchChannel.Breach),
            "research effects: the chance of a breach is the sector's chance times its change (" + b1 + ", " + b0 + " and " + b2 + " days of 60,000)");
        // Tickets, Revenue and Ads through the firms' own figures
        var ff = new FirmsFile { Seed = 3 };
        Product t = Saas(ff, Segment.Business, 10, 20000);
        t.Free = 4000;
        int need0 = FirmsRules.SupportNeeded(t);
        t.Edge = Edge(ResearchChannel.Tickets, 500);
        int need1 = FirmsRules.SupportNeeded(t);
        t.Edge = Edge(ResearchChannel.Tickets, -500);
        int need2 = FirmsRules.SupportNeeded(t);
        long tickets = (20000 + 4000 / 20) * FirmsCatalogue.Tickets[1] / 1000;
        Check(need0 == (int)((tickets + 29) / 30) && need1 == (int)((tickets * 1500 / 1000 + 29) / 30) && need2 == (int)((tickets * 500 / 1000 + 29) / 30) && need2 < need0 && need0 < need1 && seen.Add(ResearchChannel.Tickets),
            "research effects: the support a product needs is its tickets times the change over what one person answers, rounded up (" + need2 + ", " + need0 + " and " + need1 + " people)");
        Product rev = Saas(ff, Segment.Business, 10, 20000), lic = FirmsRules.NewProduct(ff, "p", ProductKind.Licence, Segment.Enterprise, 0, "L"), app = FirmsRules.NewProduct(ff, "p", ProductKind.App, Segment.Consumer, 0, "A");
        lic.Users = 50;
        app.Users = 9000;
        app.Free = 120000;
        long r0 = FirmsRules.MonthlyRevenue(rev), lr0 = FirmsRules.MonthlyRevenue(lic), ar0 = FirmsRules.MonthlyRevenue(app);
        rev.Edge = lic.Edge = app.Edge = Edge(ResearchChannel.Revenue, 100);
        long subs = app.Users * FirmsRules.MonthPrice(app) * (1000 - FirmsCatalogue.AppStoreCut) / 1000, ads = (app.Users + app.Free) * FirmsCatalogue.Price[0] * FirmsCatalogue.AppAds / 1000 / 20;
        Check(r0 > 0 && FirmsRules.MonthlyRevenue(rev) == r0 * 1100 / 1000 && FirmsRules.MonthlyRevenue(lic) == lr0 * 1100 / 1000 && FirmsRules.MonthlyRevenue(app) == ar0 * 1100 / 1000 && ar0 == subs + ads && seen.Add(ResearchChannel.Revenue),
            "research effects: a product's recurring revenue is its figure times the change, for a subscription, an app's and a licence's upkeep (" + r0 + " to " + FirmsRules.MonthlyRevenue(rev) + " cents a month)");
        rev.Edge = lic.Edge = default(ResearchEffect);
        app.Edge = Edge(ResearchChannel.Ads, 500);
        Check(FirmsRules.MonthlyRevenue(app) == subs + ads * 1500 / 1000 && ads > 0 && FirmsRules.MonthlyRevenue(rev) == r0 && seen.Add(ResearchChannel.Ads),
            "research effects: an app's advertising revenue is its figure times the change and no other product's moves (" + (subs + ads) + " to " + FirmsRules.MonthlyRevenue(app) + " cents a month)");
        // Reach: awareness is added to as a launch's lift is
        long marketing = FirmsCatalogue.MarketingDay[3], buyers = 80000, customers = 900;
        int k0 = SectorRules.Awareness(marketing, buyers, customers, 1, 20), k1 = SectorRules.Awareness(marketing, buyers, customers, 1, 20 + 35), k2 = SectorRules.Awareness(marketing, buyers, customers, 1, -15);
        Check(k0 > 20 && k1 == k0 + 35 && k2 == SectorRules.Awareness(marketing, buyers, customers, 1, 0) && k1 < ScaleCatalogue.ReachMost && seen.Add(ResearchChannel.Reach),
            "research effects: awareness is a market's own and what the lab has learned of reach added (" + k0 + ", then " + k1 + " with 35 thousandths more)");
        // Compute and Inference: the training a day credits, a training run's, and what a model's customers use
        var model = FirmsRules.NewProduct(ff, "p", ProductKind.Model, Segment.Enterprise, 0, "M");
        model.Users = 400000;
        model.Free = 200000;
        int use0 = InfraRules.Inference(model);
        model.Edge = Edge(ResearchChannel.Inference, 250);
        int use1 = InfraRules.Inference(model);
        model.Edge = Edge(ResearchChannel.Inference, -250);
        int use2 = InfraRules.Inference(model);
        Check(use0 > 100 && use0 == (int)((400000 + 200000 / 20) * InfraCatalogue.InferencePerCustomer / 1000) && use1 == use0 * 1250 / 1000 && use2 == use0 * 750 / 1000 && seen.Add(ResearchChannel.Inference),
            "research effects: the compute a model's customers use is the figure times the change (" + use2 + ", " + use0 + " and " + use1 + " units a day)");
        var day = new List<ModelCompute> { new ModelCompute { Own = 70, Rented = 30 } };
        var train = new List<Product> { model };
        model.Compute = 0;
        model.Edge = default(ResearchEffect);
        InfraRules.Train(train, day);
        long t0 = model.Compute;
        model.Compute = 0;
        model.Edge = Edge(ResearchChannel.Compute, 250);
        InfraRules.Train(train, day);
        long t1 = model.Compute;
        long run0 = TrainingRun(default(ResearchEffect)), run1 = TrainingRun(Edge(ResearchChannel.Compute, 250));
        Check(t0 == 100 && t1 == 125 && run0 > 0 && run1 == run0 * 1250 / 1000 && seen.Add(ResearchChannel.Compute),
            "research effects: the training a day and a training run at the desk credit the units times the change (" + t0 + " and " + t1 + " a day, " + run0 + " and " + run1 + " by a run)");
        // Pace and Faults: a day of building, and a boost below nothing (a technology that slows a product a little)
        long grown(int boost, int faults) => ResearchBuild(boost, faults, out _);
        long plain = grown(0, 150), quick = grown(100, 150), slow = grown(-20, 150), usual = ResearchBuild(FirmsRules.NoBoost, 150, out _);
        ResearchBuild(0, 150, out int bugs0);
        ResearchBuild(0, 120, out int bugs1);
        Check(plain == 600 && quick == 660 && slow == 588 && usual == 600 && bugs0 == 500 + 90 - 125 && bugs1 == 500 + 72 - 125 && seen.Add(ResearchChannel.Pace) && seen.Add(ResearchChannel.Faults),
            "research effects: the feature points a day are the boost's, a boost may be below nothing, and the bugs they leave are the crew's faults times the change (" + plain + ", " + quick + " and " + slow
            + " points; " + bugs0 + " then " + bugs1 + " bugs)");
        Check(seen.Count == ResearchCatalogue.ProductChannels, "research effects: every one of the fifteen channels of the products has a check that moves its own figure (" + seen.Count + ")");
        // the rivals have a figure for eight of them; their effects move the rival's own
        ResearchRivalEffects();
    }

    // The units a training run at the desk credits a model at an edge, from the same state.
    private static long TrainingRun(ResearchEffect edge)
    {
        var ff = new FirmsFile { Seed = 3 };
        SectorFile f = SectorFresh(3);
        var firm = new Firm { Place = "p", Reputation = 600 };
        Product p = FirmsRules.NewProduct(ff, "p", ProductKind.Model, Segment.Enterprise, 0, "M");
        p.Features = 4;
        p.Edge = edge;
        SectorProduct sp = f.ProductFor(p.Id);
        SectorRules.Training(f, p, sp, firm, SectorRules.ComputeRented, SectorRules.DataSynthetic, SectorRules.SafetyStandard, 0, 3, 10);
        return p.Compute;
    }

    // One day of building a product with 1,000 points at a boost and a crew's faults: the progress it makes, and the bugs it leaves.
    private static long ResearchBuild(int boost, int faults, out int bugs)
    {
        var firm = new Firm { Place = "p" };
        var ff = new FirmsFile { Seed = 3 };
        Product p = FirmsRules.NewProduct(ff, "p", ProductKind.Saas, Segment.Business, 0, "B");
        p.Features = 60;
        p.Bugs = 500;
        Crew c = Team(32, 500, faults);
        FirmsRules.Build(firm, p, c, 1000, 0, SectorCatalogue.FeaturesMost, boost);
        bugs = p.Bugs;
        return p.Progress;
    }

    // The same for a rival: the figures it has, at an edge set after its pull is worked out, from the same state.
    private static void ResearchRivalEffects()
    {
        // appeal: through the pull, from the lab number
        SectorFile f = SectorFresh(21);
        RivalProduct r = f.RivalOf(0, (int)SectorMarket.EnterpriseSoftware);
        SectorMarketDay md = f.Markets[(int)SectorMarket.EnterpriseSoftware];
        r.Edge = default(ResearchEffect);
        int none = SectorRules.RivalAppeal(f, r, md);
        r.Edge = Edge(ResearchChannel.Appeal, 50);
        Check(none > 0 && SectorRules.RivalAppeal(f, r, md) == (int)((long)none * 1050 / 1000),
            "research rivals: a rival's appeal is the player's rule's figure times its change, exactly (" + none + ")");
        // a day of building and of customers for a rival at an edge set after the morning's pull
        long Day(Action<RivalProduct> set, out RivalProduct made, int marketIndex = (int)SectorMarket.EnterpriseSoftware, int company = 0)
        {
            SectorFile g = SectorFresh(21);
            made = g.RivalOf(company, marketIndex);
            made.PushPoints = 400;
            made.Bugs = 1000;
            SectorRules.BeginDay(g, 3, 1);
            SectorRules.Attract(g);
            g.Markets[made.Market].Buyers = 100000000L;   // buyers enough for the customers a day brings to be a number worth comparing
            set(made);
            SectorRules.RivalDay(g, 3, null);
            return made.Progress;
        }
        long p0 = Day(x => { }, out RivalProduct a), p1 = Day(x => x.Edge = Edge(ResearchChannel.Pace, 500), out RivalProduct b);
        Check(a.Features == b.Features && p0 > 0 && p1 == p0 * 1500 / 1000,
            "research rivals: a rival's feature points a day are the rule's times its change (" + p0 + ", then " + p1 + " at +50 per cent)");
        Day(x => x.Edge = Edge(ResearchChannel.Faults, -500), out RivalProduct bf);
        Check(a.Bugs - bf.Bugs == 7 && bf.Bugs < a.Bugs, "research rivals: the bugs a rival's work leaves are the rule's times its change (" + a.Bugs + ", then " + bf.Bugs + " at -50 per cent)");
        Day(x => { x.Customers = 0; x.Carry = 0; x.PushPoints = 0; x.Bugs = 0; }, out RivalProduct s0, (int)SectorMarket.BusinessSoftware, 2);
        Day(x => { x.Customers = 0; x.Carry = 0; x.PushPoints = 0; x.Bugs = 0; x.Edge = Edge(ResearchChannel.CustPace, 1000); }, out RivalProduct s1, (int)SectorMarket.BusinessSoftware, 2);
        Check(s0.Customers > 5 && Math.Abs(s1.Customers - 2 * s0.Customers) <= 1, "research rivals: how fast customers come to a rival is the market's pace times its change (" + s0.Customers + ", then " + s1.Customers + " at double)");
        // churn: a rival whose customers are just its share, so only those who leave are moved, and none of them on a day its service goes down
        int quiet = 3;
        while (TechRandom.Hash(21, f.RivalOf(0, (int)SectorMarket.EnterpriseSoftware).Id, quiet, 11) % 1000000u < 3000)
        {
            quiet++;
        }
        long Lost(int churn)
        {
            SectorFile g = SectorFresh(21);
            RivalProduct x = g.RivalOf(0, (int)SectorMarket.EnterpriseSoftware);
            SectorRules.BeginDay(g, quiet, 1);
            SectorRules.Attract(g);
            SectorMarketDay market = g.Markets[(int)SectorMarket.EnterpriseSoftware];
            market.Buyers = 100000000000L;
            long start = SectorRules.Target(market, x.Attraction);
            x.Customers = start;
            x.Carry = 0;
            x.Bugs = 0;
            x.Edge = Edge(ResearchChannel.Churn, churn);
            SectorRules.RivalDay(g, quiet, null);
            return start - x.Customers;
        }
        long left0 = Lost(0), left1 = Lost(-500);
        Check(left0 > 100 && Math.Abs(2 * left1 - left0) <= 6 && left1 < left0, "research rivals: the customers a rival loses are the rule's times its change (" + left0 + ", then " + left1 + " at -50 per cent)");
        // the training a model rival's lab credits, and the pull's awareness with the reach added
        Day(x => { x.Compute = 0; }, out RivalProduct t0, (int)SectorMarket.BusinessAi, 5);
        Day(x => { x.Compute = 0; x.Edge = Edge(ResearchChannel.Compute, 1000); }, out RivalProduct t1, (int)SectorMarket.BusinessAi, 5);
        Check(t0.Compute > 0 && t1.Compute == 2 * t0.Compute, "research rivals: the training a model rival's lab credits is the rule's times its change (" + t0.Compute + ", then " + t1.Compute + " at double)");
        // the outage, over many seeded days
        int Outages(int mille)
        {
            SectorFile g = SectorFresh(21);
            var notes = new List<RivalNote>();
            int n = 0;
            for (int day = 3; day < 30000; day++)
            {
                SectorRules.BeginDay(g, day, 1);
                SectorRules.Attract(g);
                for (int i = 0; i < g.Rivals.Count; i++)
                {
                    g.Rivals[i].Edge = Edge(ResearchChannel.Outage, mille);
                }
                SectorRules.RivalDay(g, day, notes);
                for (int i = 0; i < notes.Count; i++)
                {
                    n += notes[i].Kind == SectorRules.NoteOutage ? 1 : 0;
                }
            }
            return n;
        }
        int ro0 = Outages(0), ro1 = Outages(-500);
        Check(ro0 > 40 && ro1 < ro0 && ro1 * 100 >= ro0 * 25 && ro1 * 100 <= ro0 * 75, "research rivals: the chance a rival's service goes down is the rule's times its change (" + ro1 + " against " + ro0 + " in 30,000 days)");
    }

    // ---------------------------------------------------------------- 5. neutral means identical

    private static void ResearchNeutralChecks()
    {
        // the scale itself: no change is the figure, whatever it is
        bool scale = true;
        foreach (long v in new[] { 0L, 1L, -1L, 7L, 1000L, 123456789012L, long.MaxValue, long.MinValue + 1, int.MaxValue })
        {
            scale &= ResearchEffect.Scale(v, 0) == v;
        }
        foreach (int v in new[] { 0, 1, -1, 7, 1000, int.MaxValue, int.MinValue + 1 })
        {
            scale &= ResearchEffect.Scale(v, 0) == v;
        }
        Check(scale && ResearchEffect.Scale(100L, -1000) == 0 && ResearchEffect.Scale(100L, -5000) == 0 && ResearchEffect.Scale(100, 250) == 125 && new ResearchEffect().Any == false && Edge(ResearchChannel.Reach, 1).Any,
            "research neutral: a change of nothing is the figure to the digit, whatever the figure, and a change past the whole of it leaves nothing, never less");
        // the rules a product's figures come from, held to the formulas they had before research, over a spread of products
        bool revenue = true, tickets = true, use = true, appeals = true, build = true;
        int n = 0;
        var ff = new FirmsFile { Seed = 3 };
        SectorFile f = SectorFresh(3);
        var firm = new Firm { Place = "p", Reputation = 640 };
        Crew c = Team(48);
        SectorRules.BeginDay(f, 6, 1);
        foreach (ProductKind kind in new[] { ProductKind.Saas, ProductKind.App, ProductKind.Licence, ProductKind.Model })
        {
            foreach (long users in new long[] { 0, 1, 77, 5000, 91234567 })
            {
                foreach (Segment seg in new[] { Segment.Consumer, Segment.Business, Segment.Enterprise })
                {
                    Product p = FirmsRules.NewProduct(ff, "p", kind, seg, 0, "N" + n);
                    p.Users = users;
                    p.Free = users * 3;
                    p.Features = 3 + n % 40;
                    p.Bugs = n % 90;
                    p.Tier = n % 3;
                    long old = kind == ProductKind.Licence ? p.Users * FirmsCatalogue.LicenceDeal * FirmsCatalogue.LicenceMaintenance / 1000 / 12
                        : kind == ProductKind.App ? p.Users * FirmsRules.MonthPrice(p) * (1000 - FirmsCatalogue.AppStoreCut) / 1000 + (p.Users + p.Free) * FirmsCatalogue.Price[0] * FirmsCatalogue.AppAds / 1000 / 20
                        : p.Users * FirmsRules.MonthPrice(p);
                    revenue &= FirmsRules.MonthlyRevenue(p) == old;
                    long want = (p.Users + p.Free / 20) * FirmsCatalogue.Tickets[p.Segment] / 1000;
                    tickets &= FirmsRules.SupportNeeded(p) == (int)Math.Min(1000, (want + FirmsCatalogue.TicketsPerPerson - 1) / FirmsCatalogue.TicketsPerPerson);
                    use &= InfraRules.Inference(p) == (int)Math.Min(int.MaxValue, (p.Users + p.Free / 20) * InfraCatalogue.InferencePerCustomer / 1000);
                    SectorMarketDay md = f.Markets[Math.Max(0, SectorRules.MarketOf(p))];
                    long a = SectorRules.FeatureAppeal(p.Features, md.Average);
                    a = a * SectorRules.Soundness(p.Bugs, FirmsRules.Allowance(p)) / 1000;
                    a = a * SectorRules.PriceAppeal(p.Tier, md.Going) / 1000;
                    a = a * (500 + SectorRules.Clamp(firm.Reputation, 0, 1000)) / 1000;
                    a = a * (1000 + SectorRules.DesignLift(c)) / 1000;
                    appeals &= SectorRules.Appeal(p, firm, c, md) == (int)Math.Min(int.MaxValue / 4, a);
                    n++;
                }
            }
        }
        // a day of building with no boost named is the product people's boost
        foreach (int points in new[] { 0, 1, 40, 1000, 25000 })
        {
            Product x = FirmsRules.NewProduct(ff, "p", ProductKind.Saas, Segment.Business, 0, "X"), y = FirmsRules.NewProduct(ff, "p", ProductKind.Saas, Segment.Business, 0, "Y");
            Crew boosted = Team(40);
            boosted.Product = 12;
            var fx = new Firm { Place = "x", Debt = 100 };
            var fy = new Firm { Place = "y", Debt = 100 };
            int doneX = FirmsRules.Build(fx, x, boosted, points, 3), doneY = FirmsRules.Build(fy, y, boosted, points, 3, FirmsCatalogue.FeaturesMost, FirmsRules.ProductBoost(boosted));
            build &= doneX == doneY && x.Progress == y.Progress && x.Bugs == y.Bugs && x.Features == y.Features && fx.Debt == fy.Debt;
        }
        Check(revenue && tickets && use && appeals && build && n >= 60,
            "research neutral: a product's revenue, support, compute use and appeal and a day of its building are what they were before research, over " + n + " products and five days' points (revenue " + revenue
            + ", support " + tickets + ", compute " + use + ", appeal " + appeals + ", building " + build + ")");
        // whole runs: the path of every kind over 800 days is the same with the part on and nothing owned, with the rivals' labs held behind, and with the option off and every technology owned
        bool same = true, held = true, off = true, differs = true;
        foreach (int year in new[] { SectorYear, CalendarRules.YearDefault })
        {
            foreach (ResearchCase k in ResearchCases(false))
            {
                int tree = ResearchCatalogue.TreeOf(k.Kind);
                SectorRun plain = ResearchRunOf(k, year, null, 800);
                SectorRun on = ResearchRunOf(k, year, new ResearchSim(tree) { Buys = false, Share = 0, Reviews = false }, 800);
                SectorRun behind = ResearchRunOf(k, year, new ResearchSim(tree) { Buys = false, Share = 0, Reviews = false, RivalsOn = true, Behind = true }, 800);
                var gone = new ResearchSim(tree) { Off = true };
                for (int i = ResearchCatalogue.TreeFirst[tree - 1]; i < ResearchCatalogue.TreeFirst[tree - 1] + 12; i++)
                {
                    gone.Lab.SetLevel(ResearchCatalogue.Nodes[i].Id, ResearchCatalogue.Nodes[i].Levels);
                }
                SectorRun nothing = ResearchRunOf(k, year, gone, 800);
                SectorRun whole = ResearchRunOf(k, year, new ResearchSim(tree) { WholeTree = true }, 800);
                same &= plain.Hash == on.Hash && plain.Cash == on.Cash && plain.Customers == on.Customers && plain.Features == on.Features && plain.Takings == on.Takings;
                held &= plain.Hash == behind.Hash && plain.Cash == behind.Cash;
                off &= plain.Hash == nothing.Hash && plain.Cash == nothing.Cash && plain.Customers == nothing.Customers;
                differs &= plain.Hash != whole.Hash;
            }
        }
        Check(same, "research neutral: with the part on and nothing owned, every kind of firm is run to the digit as it was, day by day, in both calendars");
        Check(held, "research neutral: with the rivals' labs running and held behind, so none has taken a step, every kind of firm is run as it was");
        Check(off, "research neutral: with the option off and every technology of the tree owned, every kind of firm is run as it was");
        Check(differs, "research neutral: the same runs with a whole tree owned and applied are not the same path (the proof can fail)");
        // the rivals on their own, 800 days: with the lab part off, and with it on while every lab is behind
        bool rivals = true;
        foreach (int seed in new[] { 5, 21 })
        {
            ulong plainHash = RivalPath(seed, false, false), onHash = RivalPath(seed, true, true), aheadHash = RivalPath(seed, true, false);
            rivals &= plainHash == onHash && plainHash != aheadHash;
        }
        Check(rivals, "research neutral: the rival companies' whole path over 800 days is the same with the labs running behind as with none, and not the same once their steps are done");
    }

    // Every rival's customers, features and bugs folded into one number over 800 days, with the rivals' labs off, on and held behind, or on and let run.
    private static ulong RivalPath(int seed, bool labs, bool behind)
    {
        SectorFile f = SectorFresh(seed);
        f.Research = labs;
        ulong hash = 14695981039346656037UL;
        var notes = new List<RivalNote>();
        for (int day = 2; day <= 802; day++)
        {
            if (behind)
            {
                for (int i = 0; i < f.Rivals.Count; i++)
                {
                    f.Rivals[i].Lab = Math.Min(f.Rivals[i].Lab, -1000000000L);
                }
            }
            else if (labs && day == 2)
            {
                for (int i = 0; i < f.Rivals.Count; i++)
                {
                    f.Rivals[i].Lab = 4000000L;   // four thousand points in: its first steps are done at once
                }
            }
            SectorRules.BeginDay(f, day, 1);
            SectorRules.Attract(f);
            SectorRules.RivalDay(f, day, notes);
            for (int i = 0; i < f.Rivals.Count; i++)
            {
                hash = Fold(Fold(Fold(hash, f.Rivals[i].Customers), f.Rivals[i].Features), f.Rivals[i].Bugs);
            }
        }
        return hash;
    }
}
