using System;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The product a founded firm going to market is judged by (FoundRules.BestLive, Judged, Weigh): one pick for the customers that are noted and the fit that is weighed, its lost customers
// counted and its own market's buyers asked wherever it is sold, in the firm's niche or to a whole market. Run by --startup-founding.
internal static partial class Program
{
    private static void FoundJudged()
    {
        FoundJudgedPick();
        FoundJudgedFit();
        FoundJudgedPeople();
        FoundJudgedChange();
        FoundJudgedSale();
        FoundJudgedSources();
    }

    private static FoundedFirm JudgedFirm(int niche = NicheCatalogue.Restaurants, int learned = 0)
    {
        FoundedFirm f = FoundRules.Found("A~1", 10, (int)Venture.Software, niche, 0, 0, 0, 0);
        f.Stage = FoundCatalogue.StageUsers;
        f.Learned = learned;
        return f;
    }

    private static Product JudgedProduct(FirmsFile ff, ProductKind kind, Segment segment, long users, bool wide = false, long free = 0)
    {
        Product p = FirmsRules.NewProduct(ff, "A~1", kind, segment, 0, "Product " + (ff.Products.Count + 1));
        p.Stage = 1;
        p.Features = 8;
        p.Users = users;
        p.Free = free;
        p.Wide = wide;
        ff.Products.Add(p);
        return p;
    }

    private static void FoundJudgedPick()
    {
        var ff = new FirmsFile { Seed = 4 };
        Product game = JudgedProduct(ff, ProductKind.Game, Segment.Consumer, 90000), app = JudgedProduct(ff, ProductKind.App, Segment.Consumer, 40, false, 3000);
        Product wide = JudgedProduct(ff, ProductKind.Saas, Segment.Business, 900, true), niche = JudgedProduct(ff, ProductKind.Saas, Segment.Business, 6);
        Product other = JudgedProduct(ff, ProductKind.Saas, Segment.Business, 5000);
        other.Place = "B~1";
        FoundedFirm f = JudgedFirm(), plain = JudgedFirm(-1);
        bool own = FoundRules.Judged(ff, f) == niche, most = FoundRules.Judged(ff, plain) == app;
        niche.Stage = 0;
        bool outside = FoundRules.Judged(ff, f) == app && FoundRules.BestLive(ff, "A~1", f.Niche, out bool building) == null && building;
        app.Stage = 2;
        bool whole = FoundRules.Judged(ff, f) == wide;
        wide.Stage = 2;
        Check(own && most && outside && whole && FoundRules.Judged(ff, f) == null && game.Live,
            "founding judged: a firm is judged by its best product in its niche however small, by its best in any market where it sells none there, never by a game or another firm's, and by none "
            + "with none on sale");
    }

    // A founded firm's product through so many days: its customers steady, so many thousandths of them lost and won back a month, weighed as its sale weighed it.
    private static bool JudgedDays(FoundedFirm f, Product p, int lostMille, long buyers, int days, int from = 100)
    {
        bool found = false;
        long carry = 0;
        for (int d = from; d < from + days; d++)
        {
            carry += p.Users * lostMille;
            long lost = carry / 30000;
            carry %= 30000;
            p.Last = new ProductDay { Won = lost, Lost = lost, LostChurn = lost };
            p.LastDay = d;
            p.LastAppeal = 1200;
            p.LastBuyers = buyers;
            found |= FoundRules.Day(f, true, FoundRules.Weigh(f, p, 500, 1, d), d);
        }
        return found;
    }

    private static void FoundJudgedFit()
    {
        var ff = new FirmsFile { Seed = 4 };
        FoundedFirm leaving = JudgedFirm(), staying = JudgedFirm(NicheCatalogue.Restaurants, 1000), small = JudgedFirm(NicheCatalogue.Restaurants, 1000);
        bool lost = JudgedDays(leaving, JudgedProduct(ff, ProductKind.Saas, Segment.Business, 2000, true), 500, 60000, 400);
        bool kept = JudgedDays(staying, JudgedProduct(ff, ProductKind.Saas, Segment.Business, 2000, true), 10, 60000, 400);
        JudgedDays(small, JudgedProduct(ff, ProductKind.Saas, Segment.Business, 60, true), 10, 60000, 400);
        Check(!lost && leaving.Fit < FoundCatalogue.PmfBar && FoundRules.Retention(leaving, FirmsCatalogue.Churn[1]) == 0 && leaving.PmfDay == 0,
            "founding judged: a product made for the whole market that loses half its customers a month never finds its market (fit " + leaving.Fit + ")");
        Check(kept && staying.Fit >= FoundCatalogue.PmfBar && FoundRules.Retention(staying, FirmsCatalogue.Churn[1]) > 850,
            "founding judged: one whose customers stay does, after the interviews (fit " + staying.Fit + ")");
        Check(small.Fit + 100 < staying.Fit, "founding judged: it is weighed by the buyers of the whole market it sells to: sixty customers of sixty thousand spread no word (fit " + small.Fit + " against "
                                             + staying.Fit + ")");
        bool alike = true;
        foreach (int rate in new[] { 0, 30, 120, 500 })
        {
            FoundedFirm a = JudgedFirm(), b = JudgedFirm(), c = JudgedFirm(-1);
            JudgedDays(a, JudgedProduct(ff, ProductKind.Saas, Segment.Business, 700), rate, 20000, 90);
            JudgedDays(b, JudgedProduct(ff, ProductKind.Saas, Segment.Business, 700, true), rate, 20000, 90);
            JudgedDays(c, JudgedProduct(ff, ProductKind.Saas, Segment.Business, 700), rate, 20000, 90);
            alike &= a.Fit == b.Fit && a.LostMonth == b.LostMonth && a.Users == b.Users && a.Fit == c.Fit && a.LostMonth == c.LostMonth;
        }
        Check(alike, "founding judged: the same sales among as many buyers give the same fit in a niche, to a whole market and for a firm without a niche");
        // no sale today: nothing is noted, and the buyers given stand in until a sale has weighed it
        FoundedFirm idle = JudgedFirm();
        Product off = JudgedProduct(ff, ProductKind.Model, Segment.Business, 400);
        JudgedDays(idle, off, 60, 9000, 60);
        int was = idle.LostMonth;
        FitInputs after = FoundRules.Weigh(idle, off, 500, 777, 200);
        off.LastBuyers = off.LastAppeal = 0;
        FitInputs loaded = FoundRules.Weigh(idle, off, 500, 777, 201), nothing = FoundRules.Weigh(idle, null, 500, 777, 202);
        Check(was > 0 && idle.LostMonth == was && after.Buyers == 9000 && after.Appeal == 1200 && loaded.Buyers == 777 && loaded.Appeal == 1000 && loaded.Users == 400
              && nothing.Users == 0 && nothing.Buyers == 777 && idle.LostMonth == was,
            "founding judged: a day without a sale notes nothing, the last sale's market still weighs it, and after a load the buyers given stand in");
    }

    private static void FoundJudgedPeople()
    {
        var ff = new FirmsFile { Seed = 4 };
        FoundedFirm f = JudgedFirm(), few = JudgedFirm(NicheCatalogue.Restaurants, 1000), five = JudgedFirm(NicheCatalogue.Restaurants, 1000);
        Product app = JudgedProduct(ff, ProductKind.App, Segment.Consumer, 300, false, 6000);
        JudgedDays(f, app, 300, 400000, 200);
        Check(f.Users == 300 && FoundRules.Retention(f, FirmsCatalogue.Churn[0]) == 0 && f.PmfDay == 0,
            "founding judged: an app that loses a third of its paying customers a month keeps none of its retention, whatever its free users (fit " + f.Fit + ")");
        Product free = JudgedProduct(ff, ProductKind.Saas, Segment.Consumer, FoundCatalogue.PmfUsers - 1, true, 9000), paid = JudgedProduct(ff, ProductKind.Saas, Segment.Consumer, FoundCatalogue.PmfUsers, true, 9000);
        bool none = JudgedDays(few, free, 0, 400000, 300), found = JudgedDays(five, paid, 0, 400000, 300);
        Check(!none && found && few.Fit == five.Fit && five.Fit >= FoundCatalogue.PmfBar,
            "founding judged: free users tell others of it (fit " + few.Fit + ") and are not the paying customers finding a market takes");
    }

    // The month's losses are of the customers there were: a firm judged by another product from today carries their rate over, never their number.
    private static void FoundJudgedChange()
    {
        var ff = new FirmsFile { Seed = 4 };
        FoundedFirm f = JudgedFirm();
        Product wide = JudgedProduct(ff, ProductKind.Saas, Segment.Business, 3000, true);
        JudgedDays(f, wide, 30, 60000, 120);
        int before = FoundRules.Retention(f, FirmsCatalogue.Churn[1]);
        long lostBefore = f.LostMonth;
        Product niche = JudgedProduct(ff, ProductKind.Saas, Segment.Business, 200);
        bool turned = FoundRules.Judged(ff, f) == niche;
        JudgedDays(f, niche, 30, 1000, 1, 220);
        int next = FoundRules.Retention(f, FirmsCatalogue.Churn[1]);
        Check(turned && lostBefore > 2000 && f.LostMonth < 400 && before > 700 && before < 800 && next > 700,
            "founding judged: a firm's first product in its niche is not charged with the customers its bigger one lost (retention " + before + ", then " + next + ")");
        FoundedFirm g = JudgedFirm();
        JudgedDays(g, wide, 30, 60000, 120);
        Product fresh = JudgedProduct(ff, ProductKind.Saas, Segment.Business, 0);
        JudgedDays(g, fresh, 0, 1000, 1, 220);
        Check(g.LostMonth == 0 && FoundRules.Retention(g, FirmsCatalogue.Churn[1]) == 1000, "founding judged: a product nobody has bought yet has lost nobody");
        // the other way round: a bigger product takes over, and its losses are noted from its own days
        int small = f.LostMonth;
        niche.Stage = 2;
        JudgedDays(f, wide, 300, 60000, 90, 221);
        Check(f.LostMonth > small + 10000 && FoundRules.Retention(f, FirmsCatalogue.Churn[1]) == 0, "founding judged: a bigger product that takes over is judged by what it loses itself");
    }

    // What the weighing reads of a sale: the customers before it are those after it, less the won and with the lost again, by both days' rules, and the losses are named by cause in both.
    private static void FoundJudgedSale()
    {
        var ff = new FirmsFile { Seed = 11 };
        var firm = new Firm { Place = "A~1", Reputation = 500, Debt = 4000 };
        var weak = new Crew { Security = 0, Reliability = 0 };
        bool sums = true, causes = true;
        long incidents = 0;
        foreach (ProductKind kind in new[] { ProductKind.Saas, ProductKind.App, ProductKind.Licence })
        {
            for (int rule = 0; rule < 2; rule++)
            {
                Product p = JudgedProduct(ff, kind, kind == ProductKind.App ? Segment.Consumer : kind == ProductKind.Licence ? Segment.Enterprise : Segment.Business, 900, false, kind == ProductKind.App ? 9000 : 0);
                var m = new SectorMarketDay { Buyers = 30000, All = 4000, Features = 60, Count = 6, Who = SectorRules.BuyersOf(SectorRules.MarketOf(p)) };
                for (int d = 1; d < 900; d++)
                {
                    long had = p.Users;
                    ProductDay r = rule == 0 ? FirmsRules.Sell(ff, firm, p, weak, 0, d, 1, 1000) : SectorRules.SellDay(ff, firm, p, weak, 0, d, m, 900, 500, 1000);
                    sums &= p.Users - r.Won + r.Lost == had;
                    causes &= r.LostChurn + r.LostDrift + r.LostIncident == r.Lost && r.LostChurn >= 0 && r.LostIncident >= 0;
                    incidents += rule == 0 ? r.LostIncident : 0;
                    p.Users = Math.Max(p.Users, 300);
                }
            }
        }
        Check(sums && causes && incidents > 0, "founding judged: a day's customers add up in both days' rules, with the tech markets on and off, and what was lost is named by its cause (" + incidents
                                               + " to outages and breaches with the markets off)");
    }

    private static void FoundJudgedSources()
    {
        string founding = ModSource(@"Tech\TechDirector.Founding.cs"), sector = ModSource(@"Tech\TechDirector.Sector.cs"), firms = ModSource(@"Tech\TechDirector.Firms.cs");
        string desk = ModSource(@"Tech\TechDirector.FoundDesk.cs"), rivalry = ModSource(@"Tech\TechDirector.Rivalry.cs");
        string day = MethodText(founding, "private void GoToMarketDay("), sold = MethodText(founding, "private void NicheSold("), sale = MethodText(sector, "private ProductDay SectorProductDay(");
        Check(day.Contains("Product p = FoundRules.Judged(_firmsFile, f);") && day.Contains("FoundRules.Weigh(f, p, firm.File.Reputation, p != null ? BuyersOf(f, p) : 1, day)") && sold.Length > 0
              && !sold.Contains("Note(") && !(founding + desk + sector + firms).Contains("FoundRules.Note("),
            "founding judged sources: the director picks the product once a day and leaves the noting and the weighing to the rules");
        int view = sale.IndexOf("market = NicheView(", StringComparison.Ordinal);
        Check(view > 0 && sale.IndexOf("p.LastAppeal = appeal;", StringComparison.Ordinal) > view && sale.IndexOf("p.LastBuyers = market.Buyers;", StringComparison.Ordinal) > view
              && Occurs(firms, "p.LastDay = day;") == 1 && firms.IndexOf("p.Last = r;", StringComparison.Ordinal) > firms.IndexOf(": FirmsRules.Sell(_firmsFile", StringComparison.Ordinal),
            "founding judged sources: every product keeps its day's sale and the market that weighed it, the niche's or the whole one's, and its day with the tech markets off");
        Check(desk.Contains("Product live = FoundRules.Judged(_firmsFile, f);") && desk.Contains("bool whole = live != null && !NicheServes(f, live);") && desk.Contains("&& (whole || NicheServes(f, p)))")
              && rivalry.Contains("Appeal = p.LastAppeal,"),
            "founding judged sources: the desk's sessions work on the same product, the price session sets the price of a firm that sells nothing in its niche, and the rivals weigh the product they name");
        string buyers = MethodText(founding, "private long BuyersOf(");
        Check(buyers.Contains("if (NicheServes(f, p))") && buyers.Contains("return _nicheSoft[f.Niche];") && buyers.Contains("_sector.Markets[SectorRules.MarketOf(p)].Buyers : FirmsCatalogue.Market["),
            "founding judged sources: where no sale has weighed it yet, a product outside the niche is weighed by its own market's buyers");
    }
}
