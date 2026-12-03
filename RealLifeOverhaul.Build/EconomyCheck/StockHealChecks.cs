using System;
using System.Collections.Generic;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Construction;

// A listed tech firm's stock follows its real earnings (Scripts/Markets/Listing/ListingFirm.cs, MarketEngine.Firms.cs MendFirm, Wiring/Wiring.ExitStockLinks.cs): a firm's statements are read at
// every building its business stood in, a firm whose business is not found has no days counted (never days of nothing), a stock whose books went unread is given the statements' books at its
// price and climbs back to its worth at a pace the market's own moves allow, a founder buys none of a stock that stands far under its worth, and days no one counted after a move are put into
// the quarter they belong to. The report's own figures (a software studio making about 250,000 a day, its stock at 19 cents with a worth of millions) run through the engine.
// RLO_STOCK_REPORT=1 prints the figures.
internal static partial class Program
{
    private static readonly bool ShReport = Environment.GetEnvironmentVariable("RLO_STOCK_REPORT") == "1";

    private static void StockHealChecks()
    {
        StockHealReport();
        StockHealPull();
        StockHealSpans();
        StockHealCollapse();
        StockHealGap();
        StockHealSources();
        StockHealConstruction();
    }

    // The construction company's books beside its office's statement: what the statement holds is not counted again.
    private static void StockHealConstruction()
    {
        var s = new BuildState();
        s.TakeIn(1000, 50);                 // a client's payment: booked at the office as takings (the statement has it)
        s.OnSheet(50, 1000, 0);
        s.TakeIn(4000, 50);                 // a flat sold: a sale of an asset, in no statement
        s.PayOut(300, 50);                  // a crew's day: a running cost at the office
        s.OnSheet(50, 0, 300);
        s.PayOut(700, 50);                  // materials: capital, in no statement
        s.TakeIn(500, 51);                  // a day before the books were told which part the statement has (an older save)
        s.BooksOver(50, 52, out long earned, out long spent);
        Check(earned == 4500 && spent == 700, "stock heal construction: the company's books add only what the office's statement has not (" + earned + " earned, " + spent + " spent)");
        Check(s.Firm.Earned == 5500 && s.Firm.Spent == 1000, "stock heal construction: the company's own totals still hold everything");
        BuildState back = BuildStore.Read(BuildStore.Write(s), out _);
        back.BooksOver(50, 52, out long e2, out long s2);
        Check(back != null && e2 == earned && s2 == spent && back.Books.Count == s.Books.Count && back.Books[0].SheetIn == 1000 && back.Books[0].SheetOut == 300, "stock heal construction: the split survives the save");
        BuildState older = BuildStore.Read(BuildStore.Write(s).Replace("|1000|300", string.Empty), out _);
        Check(older != null && older.Books.Count == s.Books.Count, "stock heal construction: a save from before the split loads, its days as they were");
        string game = ModSource(@"Construction\ConstructionGame.cs");
        Check(game.Contains("OnSheet(key, amount, false);") && game.Contains("OnSheet(key, amount, true);") && game.Contains("BizLines.Of(key)") && game.Contains("At(key) != null"),
            "stock heal construction: every payment of the company is noted as the statement's when it is booked at the office under a takings or cost key");
        Check(ModSource(@"Construction\BuildState.cs").Contains("b.In - b.SheetIn") && ModSource(@"Wiring\Wiring.MarketsBuildLinks.cs").Contains("state.BooksOver(from, to, out long earned, out long spent);"),
            "stock heal construction: the listed company's books take the works' books without what the statement holds");
    }

    private static string ShPrice(Stock s)
    {
        return s.Last + "c, worth " + Math.Exp(s.LogFair).ToString("F2") + ", mis " + s.Mis.ToString("F3") + ", revQ " + s.Own.RevQ.ToString("F0") + ", niQ " + s.Own.NiQ.ToString("F0");
    }

    // The report: a software studio taking 353,566 and making 249,459 a day, its stock at 19 cents.
    private static void StockHealReport()
    {
        SxFirm f = SxMake(9001, 353566, 249459, 230000000L);
        Stock s = f.Stock;
        double worth = Math.Exp(s.LogFair);
        Check(s.Last < 25 && worth > 50 * (s.Last / 100.0), "stock heal report: a stock listed at " + s.Last + " cents against a worth of " + worth.ToString("F2") + " a share is the report's (" + ShPrice(s) + ")");
        Check(ListingFirm.Healing(s) && ListingRules.DealBlocked(s, f.Day, SxYear, 1000) == OwnWhy.Healing, "stock heal report: its founder buys none of it while it stands that far under its worth");
        int start = s.Last, maxDay = 0, before = s.Last, days = 0;
        long lastDay = 0;
        while (days < 400 && s.Mis < -0.15)
        {
            SxRun(f, 1);
            days++;
            lastDay = f.Engine.State.Day;
            int rise = (int)Math.Round((s.Last - before) * 100.0 / Math.Max(1, before));
            maxDay = Math.Max(maxDay, rise);
            before = s.Last;
        }
        if (ShReport)
        {
            Console.WriteLine("report: from " + start + " cents to " + s.Last + " in " + days + " game days (" + ShPrice(s) + "), the biggest day +" + maxDay + "%");
        }
        Check(s.Last > start * 20 && days < 400, "stock heal report: it climbs from " + start + " to " + s.Last + " cents within " + days + " game days, a worth by its books, not left at 19 cents for years");
        Check(maxDay <= 30, "stock heal report: no day of the climb is a jump (the biggest was +" + maxDay + "% in a day)");
        Check(ListingRules.DealBlocked(s, f.Engine.State.Day, SxYear, 1000) != OwnWhy.Healing, "stock heal report: and its founder may buy again once it has caught up");
    }

    // The pull: nothing for a stock near its worth, never more than the most in a day, and a gap is closed in order.
    private static void StockHealPull()
    {
        Check(ListingFirm.Pull(0.0) == 0.0 && ListingFirm.Pull(-0.2) == 0.0 && ListingFirm.Pull(-ListingFirm.HealFrom) == 0.0 && ListingFirm.Pull(0.4) == 0.0,
            "stock heal pull: a firm near its worth, or above it, is not pulled at all");
        Check(ListingFirm.Pull(-4.1) == ListingFirm.HealMost && ListingFirm.Pull(-0.7) < ListingFirm.HealMost && ListingFirm.Pull(-0.6) > 0.0 && ListingFirm.Pull(-0.6) < ListingFirm.Pull(-0.9),
            "stock heal pull: the pull grows with the gap and is never more than " + ListingFirm.HealMost + " (about " + Math.Round((Math.Exp(ListingFirm.HealMost) - 1.0) * 100.0) + "%) in a market day");
        double mis = -4.0;
        int steps = 0;
        double top = 0.0;
        while (mis < -0.6 && steps < 1000)
        {
            double pull = ListingFirm.Pull(mis);
            top = Math.Max(top, pull);
            mis += pull;
            steps++;
        }
        if (ShReport)
        {
            Console.WriteLine("pull alone: a gap of " + Math.Round((1.0 - Math.Exp(-4.0)) * 100.0) + "% under the worth is back to 45% under it in " + steps + " market days");
        }
        Check(steps > 10 && steps < 150 && top <= ListingFirm.HealMost, "stock heal pull: a gap of four logs is taken back over weeks of market days (" + steps + "), not in one");
        // starved books
        var healthy = new OwnListing { RevQ = 300000 };
        var starved = new OwnListing { RevQ = 20000 };
        Check(!ListingFirm.Starved(healthy, 353566) && ListingFirm.Starved(starved, 353566) && !ListingFirm.Starved(starved, 0.0) && !ListingFirm.Starved(null, 5.0),
            "stock heal pull: books are starved when the quarter's takings are followed far under the last month's, never for a firm with no takings now");
    }

    // The buildings a firm stood in.
    private static void StockHealSpans()
    {
        const string a = "Harbour%20Road~12", b = "Lantern%20Street~40", c = "Mill%20Lane~7";
        var talent = new TalentFile { Seed = 1 };
        var scratch = new MoveRecord[MoveRules.HopsMost + 1];
        var spans = new List<StockBridges.PlaceSpan>();
        MoveRules.Spans(talent, a, scratch, spans);
        Check(spans.Count == 1 && spans[0].Place == a && spans[0].From == int.MinValue && spans[0].Until == int.MaxValue, "stock heal spans: a firm that never moved stood in one building for all its days");
        MoveRules.Record(talent, a, b, 120, 10, MoveRules.PartsAll, false, false);
        MoveRules.Record(talent, b, c, 180, 9, MoveRules.PartsAll, false, false);
        MoveRules.Spans(talent, c, scratch, spans);
        Check(spans.Count == 3 && spans[0].Place == c && spans[0].From == 180 && spans[0].Until == int.MaxValue
              && spans[1].Place == b && spans[1].From == 120 && spans[1].Until == 180 && spans[2].Place == a && spans[2].From == int.MinValue && spans[2].Until == 120,
            "stock heal spans: moved twice, each building's days are its own: " + spans.Count + " spans (" + (spans.Count > 1 ? spans[1].From + " to " + spans[1].Until : "") + ")");
        MoveRules.Spans(talent, b, scratch, spans);
        Check(spans.Count == 2 && spans[0].Place == b && spans[0].From == 120 && spans[0].Until == int.MaxValue && spans[1].Place == a && spans[1].Until == 120,
            "stock heal spans: asked for the middle building, it stood there from its first move");
        // moved back
        var back = new TalentFile { Seed = 1 };
        MoveRules.Record(back, a, b, 100, 10, MoveRules.PartsAll, false, false);
        MoveRules.Record(back, b, a, 150, 10, MoveRules.PartsAll, false, false);
        MoveRules.Spans(back, a, scratch, spans);
        Check(spans.Count == 3 && spans[0].Place == a && spans[0].From == 150 && spans[1].Place == b && spans[1].From == 100 && spans[1].Until == 150 && spans[2].Place == a && spans[2].From == int.MinValue && spans[2].Until == 100,
            "stock heal spans: a firm that moved away and came back counts each stay once (" + spans.Count + " spans)");
    }

    // The collapse: the days of a firm taken for days of nothing, and the mend.
    private static void StockHealCollapse()
    {
        // days of nothing, and no days at all
        SxFirm zero = SxMake(9002, 50000, 8000, 600000000L);
        SxFirm none = SxMake(9003, 50000, 8000, 600000000L);
        none.World.Silent = true;
        double revBefore = zero.Stock.Own.RevQ;
        SxRun(zero, 3);
        zero.World.Feeds[zero.Stock.Id] = new[] { 0.0, 0.0 };
        SxRun(zero, 3);
        SxRun(none, 6);
        zero.World.Feeds[zero.Stock.Id] = new[] { 0.0, 0.0 };
        SxRun(zero, 30);
        SxRun(none, 30);
        Check(zero.Stock.Last < none.Stock.Last * 0.5, "stock heal collapse: and the price follows the books down (" + zero.Stock.Last + " cents against " + none.Stock.Last + " for the twin that lost no days)");
        Check(zero.Stock.Own.RevQ < ListingFirm.StarvedShare * 50000 && ListingFirm.Starved(zero.Stock.Own, 50000), "stock heal collapse: days counted as days of nothing starve a stock's books (revQ " + zero.Stock.Own.RevQ.ToString("F0") + " of " + revBefore.ToString("F0") + ")");
        Check(Math.Abs(none.Stock.Own.RevQ - revBefore) < revBefore * 0.02 && !ListingFirm.Starved(none.Stock.Own, 50000),
            "stock heal collapse: days not counted at all leave a stock's books as they were (revQ " + none.Stock.Own.RevQ.ToString("F0") + ")");

        // the mend: the statements' books, the price where it was
        Stock s = zero.Stock;
        int lastBefore = s.Last, midBefore = s.MidCents;
        zero.World.Feeds[s.Id] = new[] { 50000.0, 8000.0 };
        var books = new FirmBooks { RevDay = 50000, ProfitDay = 8000, Books = SxBooks(zero.Engine.State.Day, 50000, 8000) };
        FirmMend done = zero.Engine.MendFirm(SxPlace, books);
        Check((done & FirmMend.Books) != 0 && s.Own.RevQ > 0.9 * 50000 && s.Last == lastBefore && s.MidCents == midBefore,
            "stock heal collapse: the mend gives the stock the statements' books and leaves its price where it was (" + lastBefore + " cents, revQ " + s.Own.RevQ.ToString("F0") + ")");
        Check(zero.Engine.MendFirm(SxPlace, books) == FirmMend.None || (zero.Engine.MendFirm(SxPlace, books) & FirmMend.Books) == 0, "stock heal collapse: books already as the statements say are left alone");
        // recovery: day by day, no jump, and how long
        int before = s.Last, top = 0, days = 0;
                bool healing = ListingFirm.Healing(s);
        while (days < 400 && s.Mis < -0.3)
        {
            SxRun(zero, 1);
            days++;
            if (ShReport && days % 25 == 1)
            {
                Console.WriteLine("  day " + days + ": " + ShPrice(s) + ", twin " + ShPrice(none.Stock));
            }
            top = Math.Max(top, (int)Math.Round((s.Last - before) * 100.0 / Math.Max(1, before)));
            before = s.Last;
        }
        if (ShReport)
        {
            Console.WriteLine("collapse: the stock was mended at " + lastBefore + " cents and was back within a quarter of its worth (" + ShPrice(s) + ") in " + days + " game days (biggest day +" + top + "%)");
        }
        Check(healing && days < 200, "stock heal collapse: a stock that fell to " + lastBefore + " cents is back within a quarter of its worth after " + days + " game days");
        Check(top <= 30, "stock heal collapse: and no day of it is a jump (the biggest was +" + top + "% in a day)");
        // others' stocks and guests
        SxFirm other = SxMake(9004, 50000, 8000);
        other.Stock.Own.Owner = 0x5EED0777UL;
        Check(other.Engine.MendFirm(SxPlace, books) == FirmMend.None, "stock heal collapse: a stock of another player's is never mended from here");
        SxFirm guest = SxMake(9005, 50000, 8000);
        guest.State.Following = true;
        Check(guest.Engine.MendFirm(SxPlace, books) == FirmMend.None, "stock heal collapse: a market followed from a host's is never changed by a mend");
        // a healthy stock is neither pulled nor stopped
        SxFirm well = SxMake(9006, 50000, 8000);
        double mis = well.Stock.Mis;
        Check(!ListingFirm.Healing(well.Stock) && ListingRules.DealBlocked(well.Stock, well.Day, SxYear, 1000) != OwnWhy.Healing && ListingFirm.Pull(mis) == 0.0, "stock heal collapse: a stock at its worth is not pulled and its founder is not stopped (mis " + mis.ToString("F3") + ")");
    }

    // The days after a move that no one counted.
    private static void StockHealGap()
    {
        SxFirm g = SxMake(9007, 50000, 8000);
        Stock s = g.Stock;
        SxRun(g, 3);
        int day = g.Engine.State.Day;
        g.Engine.SweepFirms(new[] { "Elm~4" });
        int moved = day - 1;
        SxRun(g, 4);
        int today = g.Engine.State.Day;
        Check(g.Engine.MoveFirm(SxPlace, "Elm~4", moved) == FirmMove.Revived && s.Listed, "stock heal gap: the stock that left with the move is listed again");
        int bday = g.Engine.State.BusinessDay;
        double qrev = s.QRev + s.PendingRev, equity = s.Equity;
        var gap = new FirmBooks { RevDay = 50000, ProfitDay = 8000, GapCount = 3, GapDay = new[] { bday - 3, bday - 2, bday - 1 }, GapRev = new long[] { 50000, 50000, 50000 }, GapProfit = new long[] { 8000, 8000, 8000 } };
        FirmMend done = g.Engine.MendFirm("Elm~4", gap);
        Check((done & FirmMend.Gap) != 0 && (s.QRev + s.PendingRev) > qrev + 100000 && s.Equity > equity, "stock heal gap: three statement days no one counted go into the quarter they belong to (" + (s.QRev + s.PendingRev - qrev) + ")");
        double again = s.QRev + s.PendingRev;
        var late = new FirmBooks { RevDay = 50000, ProfitDay = 8000, GapCount = 1, GapDay = new[] { bday }, GapRev = new long[] { 50000 }, GapProfit = new long[] { 8000 } };
        g.Engine.MendFirm("Elm~4", late);
        Check(s.QRev + s.PendingRev == again, "stock heal gap: a day from the market's last counted day on is not counted here, the next morning reads it");
        Check(!ListingFirm.Starved(s.Own, 50000), "stock heal gap: a stock whose books were only a few days short is not starved and keeps its price and its books");
    }

    private static void StockHealSources()
    {
        string links = ModSource(@"Wiring\Wiring.ExitStockLinks.cs");
        string env = MemberText(links, "internal static void Env(ref MarketEnv e, int from, int day)");
        Check(env.Contains("if (reg == null && !bank)") && env.IndexOf("continue;", env.IndexOf("if (reg == null && !bank)", StringComparison.Ordinal), StringComparison.Ordinal) > 0 && env.IndexOf("e.FirmStock[found] = s.Id;", StringComparison.Ordinal) > env.IndexOf("if (reg == null && !bank)", StringComparison.Ordinal),
            "stock heal sources: a firm whose business is not found has no day counted, before it takes a column of the day");
        Check(env.Contains("Stood(TalentGame.Place(reg), reg.Address);") && MemberText(links, "private static BookQuarter[] Quarters(").Contains("Stood(place, now);") && !links.Contains("Books.Key(address)"),
            "stock heal sources: the firm's days are read at every building it stood in, in the listing's books, the day's figures and the books' worth alike");
        Check(MemberText(links, "private static bool Stands(").Contains("day >= SpanFrom[i] && day < SpanUntil[i]") && ModSource(@"Tech\TechDirector.ExitStock.cs").Contains("MoveRules.Spans(_talent, place, _spanMoves, into);"),
            "stock heal sources: a building's statements count for the days the firm stood there and no others");
        Check(links.Contains("StockBridges.Mend = Mend;") && ModSource(@"Tech\Venture\StockBridges.cs").Contains("Mend = null;") && MemberText(links, "private static int Mend(string place, int gapFrom)").Contains("m.MendFirm(place, b)"),
            "stock heal sources: the mend is connected to the market and cleared with the other bridges");
        string tech = ModSource(@"Tech\TechDirector.ExitStock.cs");
        string day = MemberText(tech, "private void ExitStockDay(int day)");
        Check(day.Contains("if (open && !_stockMended.Contains(place))") && day.Contains("StockMend(place, 0);") && tech.Contains("StockMend(to, done == StockBridges.StockMove.Listed ? day : 0);")
              && tech.Contains("StockMend(place, done == StockBridges.StockMove.Listed ? r.Day : 0);"),
            "stock heal sources: a load mends each firm's stock once, and a move or a stock listed again mends it at once");
        Check(MemberText(tech, "private bool OpenStock(").Contains("ListValueOf(firm)") && !MemberText(tech, "private bool OpenStock(").Contains("FirmValue(firm, out long book"),
            "stock heal sources: a listing from before there was a stock is priced as a new one is, never under what the market's own model makes of the books");
        string session = ModSource(@"Markets\MarketEngine.Session.cs");
        Check(session.Contains("ListingFirm.Pull(s.Mis)") && !MemberText(session, "private void Step(int day, int k)").Contains("ListingFirm.Pull"),
            "stock heal sources: the pull is made once a market day, at the open, never in each step");
        Check(ModSource(@"Markets\Listing\ListingText.cs").Contains("\"unvested\", \"healing\")") && ModSource(@"Markets\Listing\ListingModel.cs").Contains("Healing,"), "stock heal sources: the refusal has its words");
    }
}
