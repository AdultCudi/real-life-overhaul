using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// Partnerships, the last part (Scripts/Tech/Partners, the plan's section 4.9 and the pricing): a game's partner (the one game studio, its people alone, joined to the studio's crew, never the studio's
// research and development), the crew's points built in whole, the partner's share of what a game keeps, a founded firm's launch channel beside a partner's sales (counted together up to a most),
// the recurring revenue a buyer, a listing or a round is priced on less the partner's share, the four tests of Options, and the director's wiring read as text. Game-free; --partners runs these.
internal static partial class Program
{
    private static void PartnerGameChecks()
    {
        PartnerGameRuleChecks();
        PartnerCrewChecks();
        PartnerPricingChecks();
        PartnerGameSourceChecks();
        PartnerGameTextChecks();
    }

    // ---------------------------------------------------------------- a game's partner

    private static PartnerSight GameSight(bool published = false, int reputation = 500)
    {
        PartnerSight s = PartnerSightFor(-1, reputation);
        s.Game = true;
        s.Published = published;
        return s;
    }

    private static void PartnerGameRuleChecks()
    {
        int studio = PartnerCatalogue.StudioCompany;
        Check(HiringCatalogue.RivalFirms[studio] == "Pixel Harbour Games" && !PartnerRules.Partners(studio) && PartnerRules.Cap(PartnerKind.Company, studio, 0) == 640
              && PartnerRules.GamePartner(PartnerKind.Company, studio) && !PartnerRules.GamePartner(PartnerKind.Company, Signpost) && !PartnerRules.GamePartner(PartnerKind.Startup, studio),
            "partner games: the game studio is the one partner a game can have, with a cap of 640 points a day, and no product of a market can ask it");
        var file = new PartnerFile { Seed = 5 };
        var into = new List<PartnerChoice>();
        Check(PartnerRules.Candidates(file, GameSight(), into) == 1 && into[0].Name == "Pixel Harbour Games" && into[0].Kind == PartnerKind.Company && into[0].Who == studio && into[0].Cap == 640
              && into[0].Reach == 0 && !into[0].Sells && into[0].Open && into[0].Odds >= PartnerCatalogue.AcceptLeast, "partner games: a game is offered the game studio alone, with no reach to bring");
        PartnerSight withStartups = GameSight();
        withStartups.Startups = new List<PartnerStartup> { new PartnerStartup { Id = 40, Stage = 1, Market = (int)SectorMarket.Apps, Name = "Startup 40" } };
        Check(PartnerRules.Candidates(file, withStartups, into) == 1 && into[0].Who == studio, "partner games: a startup is never offered to a game");
        Check(PartnerRules.Candidates(file, GameSight(published: true), into) == 0 && PartnerRules.ProductWhy(file, GameSight(published: true)) == PartnerWhy.Published
              && PartnerRules.ProductWhy(file, GameSight()) == PartnerWhy.None, "partner games: a game that took a publisher's advance at its pitch takes no partner");
        PartnerSight notGame = PartnerSightFor((int)SectorMarket.Apps, 500);
        notGame.Published = true;
        Check(PartnerRules.ProductWhy(file, notGame) == PartnerWhy.None, "partner games: a product that is not a game never has the publisher's reason");
        Check(PartnerRules.ProductWhy(file, PartnerSightFor(-1, 500, partnerable: false)) == PartnerWhy.Product, "partner games: a game the studio is not running takes no partner");
        var taken = new PartnerFile();
        taken.Deals.Add(PartnerDeal(who: studio, productId: 1));
        Check(PartnerRules.Candidates(taken, GameSight(), into) == 0 && PartnerRules.ProductWhy(taken, GameSight()) == PartnerWhy.Taken, "partner games: a game with a partner is offered no second one");
        var full = new PartnerFile();
        full.Deals.Add(PartnerDeal(who: studio, productId: 8, day: 100));
        full.Deals.Add(PartnerDeal(who: studio, productId: 9, day: 100));
        full.Deals[1].Id = 2;
        PartnerRules.Candidates(full, GameSight(), into);
        Check(into.Count == 1 && into[0].Why == PartnerWhy.Busy, "partner games: the game studio takes part in two deals at once as every company does");
        var no = new PartnerFile();
        no.Refusals.Add(new PartnerRefusal { Place = "Firm~1", ProductId = 1, Kind = PartnerKind.Company, Who = studio, Until = 260 });
        PartnerRules.Candidates(no, GameSight(), into);
        Check(into.Count == 1 && into[0].Why == PartnerWhy.Refused && into[0].Until == 260, "partner games: a game studio that said no is closed to the game for its days");
        int odds = PartnerRules.Accept(PartnerTerms.Default, 40, 40, 20, 500, false, false, false, false);
        Check(PartnerRules.Candidates(file, GameSight(), into) == 1 && into[0].Odds == odds, "partner games: its odds are the usual terms' with nothing for a market");
        // a game's effort, share and money: no advance, no sales, the studio's points on one side, the partner's on the other
        Partnership d = PartnerDeal(who: studio, productId: 5, day: 100);
        d.Head = PartnerRules.HeadOf(0, 300);
        d.Mine = d.Head;
        Check(d.Head == 300000 && PartnerRules.AdvanceOf(100, PartnerCatalogue.BringsPeople, PartnerKind.Company) == 0 && PartnerRules.SalesMilli(PartnerKind.Company, studio, PartnerCatalogue.BringsPeople) == 0,
            "partner games: a game that is a third built starts the studio with that work, and its partner has no advance and no sales");
        int own = PartnerRules.GameOwn(400, 250), points = PartnerRules.Points(PartnerRules.Cap(PartnerKind.Company, studio, 0), own, PartnerCatalogue.HelpFull);
        Check(own == 100 && points == 100 && PartnerRules.Points(640, 100, PartnerCatalogue.HelpLead) == 200 && PartnerRules.Points(640, 1000, PartnerCatalogue.HelpLead) == 640,
            "partner games: the studio's own points on a game are its points at the game's share, and the partner's follow them up to 640");
        Check(PartnerRules.GameOwn(0, 500) == 0 && PartnerRules.GameOwn(400, 0) == 0 && PartnerRules.GameOwn(400, 5000) == 400 && PartnerRules.GameOwn(-5, 500) == 0 && PartnerRules.GameOwn(400, -5) == 0,
            "partner games: no points, no share, a share past the whole or below none give nothing odd");
        // sixty days of building at the full help, then a year on sale: the ledger, the share and the money
        long kept = 0, paid = 0, repaid = 0, carried = 0, costs = 0;
        for (int day = 101; day <= 160; day++)
        {
            PartnerRules.Accrue(d, day, own, PartnerRules.Points(640, own, d.Help));
        }
        int share = PartnerRules.Share(d);
        Check(d.Mine == 300000 + 60 * 100 * 1000L && d.Theirs == 60 * 100 * 1000L && share == PartnerRules.Effort(d.Mine, d.Theirs) && share == 487,
            "partner games: sixty days of the same points each side leave the partner just under half the effort, the game's head start being the studio's (" + share + ")");
        for (int day = 161; day <= 525; day++)
        {
            long takings = 90000 + day * 3, servers = 4000, campaign = day < 200 ? 20000 : 0;
            PartnerDay x = PartnerRules.Settle(PartnerRules.Share(d), PartnerRules.Carry(d.Costs, PartnerRules.Share(d)), takings, servers + campaign, 0, d.Owed);
            kept += takings;
            paid += x.Paid;
            repaid += x.Repaid;
            carried += x.Carried;
            costs += servers + campaign;
        }
        Check(repaid == 0 && paid <= kept * share / 1000 && paid >= kept * share / 1000 - 365, "partner games: with no advance every cent of the share is paid out, to the cent a day");
        Check(carried <= costs * share / 1000 && carried >= costs * share / 1000 - 365, "partner games: the partner carries its part of the servers and the campaign, never more than they cost");
        // a day is taken into the ledger once
        long mine = d.Mine, theirs = d.Theirs;
        Check(!PartnerRules.Accrue(d, 160, own, 100) && d.Mine == mine && d.Theirs == theirs, "partner games: a day is taken into the ledger once");
    }

    // ---------------------------------------------------------------- the crew

    private static void PartnerCrewChecks()
    {
        StudioCrew team = Crew(3, 2, 1, 1, 60);
        StudioCrew with = PartnerRules.Crew(team, 100, 500);
        Check(with.Engineering - team.Engineering == 120 && with.Design - team.Design == 50 && with.Testing - team.Testing == 30 && with.Product == team.Product
              && with.CraftEngineering == team.CraftEngineering && with.CraftDesign == team.CraftDesign && with.CraftProduct == team.CraftProduct && with.CraftTesting == team.CraftTesting
              && with.Faults == team.Faults && with.SupportDays == team.SupportDays,
            "partner crew: the points join the engineers, designers and testers 60, 25 and 15 per cent, divided by the game's share, and the crafts and the faults stay the studio's");
        StudioCrew again = Crew(3, 2, 1, 1, 60);
        Check(team.Engineering == again.Engineering && team.Design == again.Design && team.Testing == again.Testing, "partner crew: the studio's own crew is a copy that is never written");
        bool same = true, whole = true;
        foreach (int pts in new[] { 0, -5 })
        {
            StudioCrew c = PartnerRules.Crew(team, pts, 500);
            same &= c.Engineering == team.Engineering && c.Design == team.Design && c.Testing == team.Testing;
        }
        foreach (int share in new[] { 0, -1 })
        {
            StudioCrew c = PartnerRules.Crew(team, 100, share);
            same &= c.Engineering == team.Engineering && c.Design == team.Design && c.Testing == team.Testing;
        }
        for (int pts = 1; pts <= 640; pts += 13)
        {
            for (int share = 1; share <= 1000; share += 37)
            {
                StudioCrew c = PartnerRules.Crew(team, pts, share);
                long added = (long)c.Engineering - team.Engineering + (c.Design - team.Design) + (c.Testing - team.Testing);
                whole &= added == (long)pts * 1000 / share;
            }
        }
        Check(same, "partner crew: no points, a negative number of them, or no share for the game add nothing");
        Check(whole, "partner crew: what is added is exactly the points over the game's share, to the point, at every share");
        // built in whole: a day of the build with the partner's points beside the studio's, at a game's share of the studio
        foreach (int share in new[] { 1000, 500, 250 })
        {
            GameDev alone = PartnerGameBuilding(), helped = PartnerGameBuilding();
            long a = StudioRules.Build(alone, team, share, 5);
            long b = StudioRules.Build(helped, PartnerRules.Crew(team, 60, share), share, 5);
            Check(b > a && b - a <= 60 && b - a >= 60 * 8 / 10, "partner crew: a game at " + share + " of the studio builds " + (b - a) + " more points a day with 60 of the partner's (" + a + ", " + b + ")");
        }
        // the studio's research and development is its own points only
        Check(PartnerRules.OwnPart(1000, 100, 0) == 1000 && PartnerRules.OwnPart(1000, 100, 100) == 500 && PartnerRules.OwnPart(1000, 0, 100) == 0 && PartnerRules.OwnPart(1000, 300, 100) == 750
              && PartnerRules.OwnPart(0, 100, 100) == 0 && PartnerRules.OwnPart(1000, 0, 0) == 1000 && PartnerRules.OwnPart(1000, -5, 100) == 0,
            "partner crew: the points a partner built are not the studio's research and development");
        bool bounded = true;
        for (int own = 0; own <= 400; own += 20)
        {
            for (int pts = 0; pts <= 640; pts += 40)
            {
                long mine = PartnerRules.OwnPart(12345, own, pts);
                bounded &= mine >= 0 && mine <= 12345 && (pts == 0 || own == 0 || mine < 12345);
            }
        }
        Check(bounded, "partner crew: the studio's own part is never below nothing or above the whole built, and less than it once a partner has built any");
        // a game finished sooner with a partner: the same studio, its days to the end
        GameDev slow = PartnerGameBuilding(), fast = PartnerGameBuilding();
        int slowDays = 0, fastDays = 0;
        StudioCrew helpedCrew = PartnerRules.Crew(team, 200, 1000);
        for (int day = 1; day < 4000 && slow.Phase <= (int)GamePhase.Polish; day++)
        {
            StudioRules.Build(slow, team, 1000, day);
            if (StudioRules.Advance(slow, day) == 1)
            {
                StudioRules.ApplyMilestone(slow, StudioRules.Hold, StudioRules.Normal, day);
            }
            slowDays = day;
        }
        for (int day = 1; day < 4000 && fast.Phase <= (int)GamePhase.Polish; day++)
        {
            StudioRules.Build(fast, helpedCrew, 1000, day);
            if (StudioRules.Advance(fast, day) == 1)
            {
                StudioRules.ApplyMilestone(fast, StudioRules.Hold, StudioRules.Normal, day);
            }
            fastDays = day;
        }
        Check(fastDays > 0 && fastDays < slowDays && slow.Phase > (int)GamePhase.Polish && fast.Phase > (int)GamePhase.Polish,
            "partner crew: a game with a partner's points is finished sooner (" + fastDays + " days against " + slowDays + ")");
    }

    private static GameDev PartnerGameBuilding()
    {
        var d = new GameDraft { Place = StudioPlace, Genre = (int)Genre.Rpg, Budget = BudgetStep(StudioCatalogue.Budgets[2]), Price = 2 };
        return StudioRules.Greenlight(d, 1, new[] { StudioRules.AsPlanned, StudioRules.SelfPublish, StudioRules.NoDrm }, false, 0);
    }

    // ---------------------------------------------------------------- pricing

    private static void PartnerPricingChecks()
    {
        Check(PartnerRules.ArrNet(1200000, 0) == 1200000 && PartnerRules.ArrNet(1200000, 333) == 800400 && PartnerRules.ArrNet(1200000, 1000) == 0 && PartnerRules.ArrNet(1200000, 5000) == 0
              && PartnerRules.ArrNet(1200000, -5) == 1200000 && PartnerRules.ArrNet(0, 400) == 0 && PartnerRules.ArrNet(-100, 400) == 0,
            "partner pricing: a recurring revenue is sold less the partner's share, whole with none, nothing with all, never below nothing");
        bool conserved = true, monotone = true;
        for (long arr = 0; arr <= 5000000000L; arr = arr * 3 + 7)
        {
            long last = long.MaxValue;
            for (int share = 0; share <= 1000; share += 7)
            {
                long net = PartnerRules.ArrNet(arr, share);
                conserved &= net >= 0 && net <= arr && arr - net == arr * share / 1000;
                monotone &= net <= last;
                last = net;
            }
        }
        Check(conserved && monotone, "partner pricing: the net and the partner's part add up to the whole to the cent, and a bigger share never leaves more");
        Partnership d = PartnerDeal(productId: 1, day: 100);
        d.Mine = 200000;
        d.Theirs = 100000;
        long gross = 3000000;
        Check(PartnerRules.ArrNet(gross, PartnerRules.Share(d)) == gross - gross * PartnerRules.Share(d) / 1000 && PartnerRules.Share(d) == 333,
            "partner pricing: the player's own example, 200 against 100, sells two thirds of the revenue");
        // the launch channel and a partner's sales
        int channel = FoundCatalogue.PartnerBoost, product = FoundCatalogue.ProductBoost;
        Check(PartnerRules.BoostWith(channel, 0) == channel && PartnerRules.BoostWith(0, 550) == 550 && PartnerRules.BoostWith(0, 0) == 0
              && PartnerRules.BoostWith(product, 400) == Math.Max(product, Math.Min(product + 400, PartnerCatalogue.BoostMost))
              && PartnerRules.BoostWith(channel, 550) == PartnerCatalogue.BoostMost && PartnerRules.BoostWith(channel, 400) == PartnerCatalogue.BoostMost,
            "partner pricing: a channel's reach and a partner's count together up to " + PartnerCatalogue.BoostMost + " and never below the channel's alone");
        bool boost = true;
        for (int c = 0; c <= 800; c += 50)
        {
            int last = -1;
            for (int p = 0; p <= 1000; p += 25)
            {
                int v = PartnerRules.BoostWith(c, p);
                boost &= v >= c && v >= last && (v <= PartnerCatalogue.BoostMost || v == c) && v >= Math.Min(c + p, PartnerCatalogue.BoostMost);
                last = v;
            }
        }
        Check(boost && PartnerRules.BoostWith(-5, -5) == 0, "partner pricing: more of a partner's sales never lowers the reach, and a negative figure counts as none");
        // a partner that already resells the product through the launch channel is told, the others are not
        var file = new PartnerFile();
        var into = new List<PartnerChoice>();
        PartnerSight s = PartnerSightFor((int)SectorMarket.Apps, 500);
        s.Reseller = Signpost + 1;
        PartnerRules.Candidates(file, s, into);
        Check(into.Count(c => c.Resells) == 1 && into.First(c => c.Who == Signpost).Resells && into.All(c => c.Open),
            "partner pricing: only the company that resells the product is told it already sells it, and it can still be asked");
        s.Reseller = 0;
        PartnerRules.Candidates(file, s, into);
        Check(!into.Any(c => c.Resells), "partner pricing: with no reseller nobody is told so");
    }

    // ---------------------------------------------------------------- what the director does, read as text

    private static void PartnerGameSourceChecks()
    {
        string studio = PartnerSource(@"Tech\TechDirector.Studio.cs");
        int day = studio.IndexOf("private void StudioFirm(", StringComparison.Ordinal);
        int crew = studio.IndexOf("StudioCrew crew = CrewFor(hands, g.Genre, firm.Crew, engineCut, g.Edge);", day, StringComparison.Ordinal);
        int own = studio.IndexOf("StudioCrew studioCrew = crew;", crew, StringComparison.Ordinal);
        int join = studio.IndexOf("crew = PartnerCrew(p, g, crew, points, share, day, out partnerPoints);", own, StringComparison.Ordinal);
        int build = studio.IndexOf("built = StudioRules.Build(g, crew, share, day, pace);", join, StringComparison.Ordinal);
        int after = studio.IndexOf("StudioRules.AfterLaunch(g, crew, share, day);", build, StringComparison.Ordinal);
        Check(crew > day && own > crew && join > own && build > join && after > build, "partner game wiring: the partner's points join a copy of the crew after it is read and before the game is built and looked after");
        int patches = studio.IndexOf("long patches = g.Building ? 0 : (long)studioCrew.Engineering * share / 1000;", after, StringComparison.Ordinal);
        int rnd = studio.IndexOf("rndPoints += ownBuilt;", patches, StringComparison.Ordinal);
        Check(patches > after && rnd > patches && !studio.Contains("rndPoints += built;") && studio.Contains("ownBuilt = PartnerRules.OwnPart(built, PartnerRules.GameOwn(points, share), partnerPoints);"),
            "partner game wiring: a partner's points are never the studio's research and development, patches included");
        int campaign = studio.IndexOf("marketing += campaign;", rnd, StringComparison.Ordinal);
        int books = studio.IndexOf("PartnerBooksGame(firm, p, sold, servers + campaign, level, dated);", campaign, StringComparison.Ordinal);
        Check(campaign > rnd && books > campaign && studio.Contains("sold = r.Payout;") && studio.Contains("servers = r.Servers;"),
            "partner game wiring: the partner's share of what the game kept and its part of the servers and the campaign are booked after the day's sale");
        string director = PartnerSource(@"Tech\TechDirector.Partners.cs");
        Check(director.Contains("private StudioCrew PartnerCrew(Product p, GameDev g, StudioCrew crew, long studioPoints, int share, int day, out int partnerPoints)")
              && director.Contains("bool worked = share > 0 && (g.Building || g.Project != StudioRules.ProjectNone);") && director.Contains("PartnerRules.Accrue(d, day, own, points)")
              && director.Contains("return PartnerRules.Crew(crew, points, share);"), "partner game wiring: the ledger takes a game's day only while it is built or a project is worked on, once");
        Check(director.Contains("return p.K == ProductKind.Game ? PartnerGameOf(p) != null : SectorRules.MarketOf(p) >= 0;") && director.Contains("g.Phase != (int)GamePhase.Ended")
              && director.Contains("|| PartnerGameOver(p);") && director.Contains("private bool PartnerGameOver(Product p)"),
            "partner game wiring: a game takes a partner while the studio runs it, and its deal ends with the game");
        Check(director.Contains("Game = game != null, Published = game != null && game.Published") && director.Contains("founded.Channel == FoundCatalogue.ChannelPartner && founded.Partner >= 0 ? founded.Partner + 1 : 0"),
            "partner game wiring: the sight tells the rules a game, its publisher and a launch channel's reseller");
        string desk = PartnerSource(@"Tech\TechDirector.PartnerDesk.cs");
        Check(desk.Contains("game != null && !PartnerRules.GamePartner(a.Kind, a.Who)") && desk.Contains("game.Published") && desk.Contains("Pd + \"why_published\"") && desk.Contains("Pd + \"why_game_brings\"")
              && desk.Contains("terms.Brings != PartnerCatalogue.BringsPeople") && desk.Contains("Pd + \"why_resells\"") && desk.Contains("founded.Partner == a.Who"),
            "partner game wiring: at the desk a game takes the game studio's people alone and no partner with a publisher, and a company that resells the product is not asked to sell it too");
        Check(desk.Contains("market >= 0 && _sector != null && p.Features < _sector.Markets[market].Average") && !desk.Contains("_sector.Markets[market].Average, p.Live"),
            "partner game wiring: a game, which sells in no market, is never looked up in one");
        Check(desk.Contains("Head = game != null ? PartnerRules.HeadOf(0, (int)Math.Min(int.MaxValue, game.Done)) : PartnerRules.HeadOf(p.Features, p.Progress)"),
            "partner game wiring: a game's head start is the work built into it");
        Check(Regex.Matches(desk, Regex.Escape("PartnerSign(")).Count == 2, "partner game wiring: the desk signs through one method, the one the test uses too");
        // the niche, the pricing sites and the pages
        string niche = PartnerSource(@"Tech\Founding\NicheRules.cs"), founding = PartnerSource(@"Tech\TechDirector.Founding.cs");
        Check(niche.Contains("PartnerRules.BoostWith(FoundRules.Boost(f.Channel), partner) + f.Wom") && niche.Contains("out int served, int partner = 0)") && founding.Contains("PartnerBoost(p));"),
            "partner pricing wiring: a founded firm's niche counts a partner's sales beside its launch channel's");
        string[] sites = { @"Tech\TechDirector.Exits.cs", @"Tech\TechDirector.JointSale.cs", @"Tech\TechDirector.Deals.cs", @"Tech\TechDirector.Founding.cs", @"Tech\TechDirector.Terms.cs", @"Tech\TechDirector.SaleTerms.cs" };
        bool priced = true;
        foreach (string site in sites)
        {
            string text = PartnerSource(site);
            priced &= text.Contains("ArrNet(") && !text.Contains("FirmsRules.Arr(_firmsFile");
        }
        string exits = PartnerSource(@"Tech\TechDirector.Exits.cs"), joint = PartnerSource(@"Tech\TechDirector.JointSale.cs");
        Check(priced && Regex.Matches(exits, Regex.Escape("ArrNet(")).Count == 3 && Regex.Matches(exits, Regex.Escape("long mrr = JointMonth(place);")).Count == 2
              && Regex.Matches(joint, Regex.Escape("ArrNet(")).Count == 2 && InOrder(joint, "private long JointMonth(string place)", "long month = ArrNet(place) / 12;", "month += ArrNet(c.Sites[i]) / 12;", "return month;"),
            "partner pricing wiring: every sale, listing, round, offer and market worth is priced on the revenue less the partner's share");
        string pages = PartnerSource(@"Tech\Firms\TechApp.Pages.cs") + PartnerSource(@"Ui\Tech\TechLive.FirmPage.cs");
        Check(pages.Contains("FirmsRules.Arr(") && !pages.Contains("ArrNet("), "partner pricing wiring: the pages still show the whole revenue");
        Check(director.Contains("internal long ArrNet(string place)") && director.Contains("PartnerRules.ArrNet(gross, PartnerRules.Share(d))") && director.Contains("FirmsRules.MonthlyRevenue(p) * 12"),
            "partner pricing wiring: a firm's net revenue is each live product's, less its deal's share");
        string kitGame = PartnerSource(@"Ui\Tech\TechLive.Game.cs"), oldGame = PartnerSource(@"Tech\Studio\TechApp.Studio.cs"), kitFound = PartnerSource(@"Ui\Tech\TechLive.Found.cs");
        string page = PartnerSource(@"Tech\TechDirector.PartnerPage.cs");
        Check(kitGame.Contains("PartnerCard(p);") && kitGame.Contains("right.Add(partner)") && oldGame.Contains("WritePartnerCard(box, p);") && kitFound.Contains("_d.PartnerPageProduct(place)")
              && kitFound.Contains("PartnerCard(dealt)") && page.Contains("(p.K != ProductKind.Game || PartnerGameOf(p) != null)") && page.Contains("s.Game = p.K == ProductKind.Game;"),
            "partner game wiring: a game's page and a founded firm's go to market page carry the card on both interfaces");
        // the tests
        string mod = PartnerSource(@"Core\RealLifeOverhaulMod.cs"), guide = PartnerSource(@"Tech\Partners\PartnerGuide.cs"), tests = PartnerSource(@"Tech\TechDirector.PartnerTests.cs");
        foreach (string t in new[] { "sign", "month", "end", "ally" })
        {
            string method = "TestPartner" + char.ToUpperInvariant(t[0]) + t.Substring(1);
            Check(mod.Contains("AddButton(\"reallife_tech_partner_test_" + t + "\", () => Tech.TechDirector.Instance?." + method + "())")
                  && guide.Contains("\"reallife_tech_partner_test_" + t + "\"") && tests.Contains("public void " + method + "()"),
                "partner tests: the " + t + " test is a button, in the Guide and a method");
        }
        Check(Regex.Matches(tests, @"catch \(Exception e\)").Count == 4 && tests.Contains("PartnerSign(at, p, firm, PartnerGameOf(p), x.Name, terms, x.Odds") && tests.Contains("RivalryRules.AllyNow(_world, day)")
              && tests.Contains("PartnerEnds(d, PartnerEnd.Called, Save.Day);") && tests.Contains("PartnerSettle(firm, d, takings * 30, hosting * 30, marketing * 30"),
            "partner tests: each test is guarded and runs the real signing, settling, ending and starting");
        string allies = PartnerSource(@"Tech\Rivals\RivalryRules.Allies.cs");
        Check(allies.Contains("public static bool AllyNow(RivalryWorld w, int day)") && allies.Contains("BackingStarts(w, day, true) || AllianceStarts(w, day, true)") && allies.Contains("(!force && TechRandom.Mille("),
            "partner tests: a city alliance is started by the same rules with the roll skipped");
    }

    // ---------------------------------------------------------------- the words

    private static void PartnerGameTextChecks()
    {
        string en = System.IO.File.ReadAllText(SourcePath(@"..\Locales\en.json"));
        string[] keys =
        {
            "reallife_tech_partner_why_published", "reallife_tech_partner_why_resells", "reallife_tech_partner_fig_game", "reallife_tech_partner_about_game", "reallife_tech_desk_partner_why_published",
            "reallife_tech_desk_partner_why_game_brings", "reallife_tech_desk_partner_why_resells", "reallife_tech_partner_test_sign", "reallife_tech_partner_test_month",
            "reallife_tech_partner_test_end", "reallife_tech_partner_test_ally", "reallife_tech_partner_test_off", "reallife_tech_partner_test_not_ready", "reallife_tech_partner_test_no_product",
            "reallife_tech_partner_test_no_deal", "reallife_tech_partner_test_no_takings", "reallife_tech_partner_test_month_done", "reallife_tech_partner_test_no_city",
            "reallife_tech_partner_test_ally_none", "reallife_tech_partner_test_ally_done"
        };
        var words = new Dictionary<string, string>();
        foreach (string key in keys)
        {
            Match m = Regex.Match(en, "\"" + Regex.Escape(key) + "\": (\"(?:[^\"\\\\]|\\\\.)*\")");
            if (m.Success)
            {
                words[key] = System.Text.Json.JsonSerializer.Deserialize<string>(m.Groups[1].Value);
            }
        }
        Check(words.Count == keys.Length, "partner game texts: every new key is in en.json (" + words.Count + " of " + keys.Length + ")");
        var bad = words.Where(w => w.Value.Contains(" - ") || w.Value.Contains('–') || w.Value.Contains('—') || w.Value.Contains('!') || w.Value.Contains(';') || w.Value.Contains("  ") || w.Value.Length > 240)
            .Select(w => w.Key).ToList();
        Check(bad.Count == 0, "partner game texts: no dash, exclamation mark, semicolon or double space, and no notice over 240 characters (" + string.Join(", ", bad.Take(3)) + ")");
        string text = string.Join("\n", PartnerSource(@"Tech\Partners\PartnerViews.cs"), PartnerSource(@"Tech\TechDirector.PartnerDesk.cs"), PartnerSource(@"Tech\TechDirector.PartnerTests.cs"),
            PartnerSource(@"Tech\Partners\PartnerCatalogue.cs"), PartnerSource(@"Core\RealLifeOverhaulMod.cs"));
        var unused = keys.Where(k => !text.Contains("\"" + k + "\"") && !(k.Contains("_desk_partner_why_") && text.Contains("Pd + \"" + k.Substring("reallife_tech_desk_partner_".Length) + "\""))).ToList();
        Check(unused.Count == 0, "partner game texts: every new key is used by the code (" + string.Join(", ", unused.Take(3)) + ")");
        var allowed = new Dictionary<string, string[]>
        {
            { "reallife_tech_partner_why_", new[] { "partner", "product", "day" } }, { "reallife_tech_partner_fig_game", new[] { "partner" } }, { "reallife_tech_partner_about_game", new[] { "product" } },
            { "reallife_tech_desk_partner_why_", new[] { "partner", "amount", "firm", "product" } }, { "reallife_tech_partner_test_no_takings", new[] { "product" } },
            { "reallife_tech_partner_test_month_done", new[] { "partner", "product", "paid", "back", "carried" } }, { "reallife_tech_partner_test_ally_done", new[] { "company" } }
        };
        var strays = new List<string>();
        foreach (KeyValuePair<string, string> w in words)
        {
            KeyValuePair<string, string[]> rule = allowed.FirstOrDefault(a => w.Key.StartsWith(a.Key, StringComparison.Ordinal));
            foreach (Match m in Regex.Matches(w.Value, @"\{([a-z]+)\}"))
            {
                if (rule.Key == null || !rule.Value.Contains(m.Groups[1].Value))
                {
                    strays.Add(w.Key + " {" + m.Groups[1].Value + "}");
                }
            }
        }
        Check(strays.Count == 0, "partner game texts: every placeholder is one its code fills (" + string.Join(", ", strays.Take(3)) + ")");
        string page = System.Text.Json.JsonSerializer.Deserialize<string>(Regex.Match(en, "\"reallife_guide_tech_partners\": (\"(?:[^\"\\\\]|\\\\.)*\")").Groups[1].Value);
        string guide = PartnerSource(@"Tech\Partners\PartnerGuide.cs");
        Check(page.Contains("# Games") && page.Contains("# Startups you founded") && page.Contains("# When a firm is sold or priced") && page.Contains("{partners_game_cap}") && page.Contains("{partners_reach_most}")
              && guide.Contains("\"partners_game_cap\"") && guide.Contains("\"partners_reach_most\""), "partner game texts: the Guide page tells games, founded startups and what a sale is priced on");
    }
}
