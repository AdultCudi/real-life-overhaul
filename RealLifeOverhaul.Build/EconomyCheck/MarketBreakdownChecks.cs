using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;

// The player's company's page: takings by source and costs by kind (Scripts/Markets/MarketBreakdown.cs, MarketFigures.cs, MarketDirector.OwnBooks.cs, Wiring/ListingLinks.cs). The rows share
// out the totals of the statement lines the page already shows, by the shares the game's statements give, and add up to them to the unit; the rows are made on a page build, saved nowhere,
// and left out for any company that is not the player's. The page's wording and the game's own reading are held by source checks. Run by --market-why.
internal static partial class Program
{
    private static OwnMix BreakdownMix(string[] names, long[] takings, long works, long stock, long wages, long rent, long marketing, long licences, long theft, long spentOnWorks, long costs)
    {
        var kinds = new long[(int)BookKind.Count];
        kinds[(int)BookKind.Stock] = stock;
        kinds[(int)BookKind.Wages] = wages;
        kinds[(int)BookKind.Rent] = rent;
        kinds[(int)BookKind.Marketing] = marketing;
        kinds[(int)BookKind.Licences] = licences;
        kinds[(int)BookKind.Losses] = theft;
        kinds[(int)BookKind.Works] = spentOnWorks;
        return new OwnMix { Known = true, Keys = names.Select(n => "key:" + n).ToArray(), Names = names, Takings = takings, Kinds = kinds, Works = works, Sales = takings.Sum() + works, Costs = costs };
    }

    private static void MarketBreakdownRules()
    {
        // sharing out: every share adds up to the total, none is under nothing, and nothing in gives nothing out
        var rng = new Random(77);
        bool sums = true, plain = true, floors = true;
        for (int i = 0; i < 1000; i++)
        {
            int count = 1 + rng.Next(9);
            var parts = new long[count];
            for (int p = 0; p < count; p++)
            {
                parts[p] = rng.Next(4) == 0 ? 0L : (long)(rng.NextDouble() * Math.Pow(10, rng.Next(1, 12)));
            }
            long total = rng.Next(5) == 0 ? rng.Next(0, 5) : (long)(rng.NextDouble() * Math.Pow(10, rng.Next(1, 13)));
            long[] shares = MarketBreakdown.Apportion(total, parts);
            bool any = parts.Any(x => x > 0L);
            sums &= shares.Length == count && shares.Sum() == (any ? total : 0L);
            plain &= shares.All(x => x >= 0L);
            for (int p = 0; p < count; p++)
            {
                floors &= parts[p] > 0L || shares[p] == 0L;   // a part of nothing is given nothing
            }
        }
        Check(sums && plain && floors, "breakdown: a total shared out by 1000 random shares adds up to the total exactly, no share is negative and a part of nothing gets nothing");
        long[] none = MarketBreakdown.Apportion(0L, new long[] { 5, 5 });
        long[] negative = MarketBreakdown.Apportion(-9L, new long[] { 5, 5 });
        long[] noParts = MarketBreakdown.Apportion(100L, new long[] { 0, 0, -3 });
        Check(none.Sum() == 0 && negative.Sum() == 0 && noParts.Sum() == 0 && MarketBreakdown.Apportion(100L, null).Length == 0 && MarketBreakdown.Apportion(7L, new long[] { 1, 1, 1 }).SequenceEqual(new long[] { 3, 2, 2 }),
            "breakdown: a total of nothing or under, or no share to go by, gives nothing; a remainder goes to the earlier part first on a tie, the same every time");
        Check(MarketBreakdown.Apportion(long.MaxValue / 2, new long[] { long.MaxValue / 4, long.MaxValue / 4, 3 }).Sum() == long.MaxValue / 2, "breakdown: the largest sums do not overflow");

        // the sources: six businesses and the building works
        string[] names = { "Corner Cafe", "Book Barn", "Daily Bread", "Zed Gym", "Tiny Kiosk", "Old Press" };
        OwnMix trailing = BreakdownMix(names, new long[] { 400000, 300000, 200000, 60000, 30000, 10000 }, 50000, 100, 200, 300, 400, 500, 600, 40000, 600000);
        OwnMix now = BreakdownMix(names, new long[] { 150000, 120000, 80000, 20000, 9000, 1000 }, 20000, 100, 200, 300, 400, 500, 600, 8000, 200000);
        long revenueNow = 400001, revenueNext = 1234567, costsNow = 210001, costsNext = 700001;
        var sources = new List<SourceRow>();
        MarketBreakdown.Sources(trailing, now, revenueNow, revenueNext, MarketBreakdown.BusinessesShown, sources);
        Check(sources.Count == 6 && sources[0].Name == "Corner Cafe" && sources[3].Name == "Zed Gym" && sources[4].IsOther && sources[5].IsWorks && sources.Take(4).All(r => !r.IsOther && !r.IsWorks),
            "breakdown: four businesses named the most first, the rest together as other businesses, the building works as their own row (" + sources.Count + " rows)");
        Check(sources.Sum(r => r.Now) == revenueNow && sources.Sum(r => r.Next) == revenueNext, "breakdown: the takings by source add up to the statement lines' takings, so far and next quarter, to the unit");
        Check(sources[0].Now > sources[1].Now && sources[1].Now > sources[2].Now && sources[0].Next > sources[1].Next && sources[4].Now == revenueNow - sources.Where(r => !r.IsOther).Sum(r => r.Now),
            "breakdown: the larger business gets the larger share, and other businesses are what the named ones leave of their two");
        var again = new List<SourceRow>();
        MarketBreakdown.Sources(trailing, now, revenueNow, revenueNext, MarketBreakdown.BusinessesShown, again);
        Check(again.Count == sources.Count && again.Zip(sources, (a, b) => a.Name == b.Name && a.Now == b.Now && a.Next == b.Next && a.IsOther == b.IsOther && a.IsWorks == b.IsWorks).All(x => x),
            "breakdown: the same books give the same rows every time");
        // fewer sources than the shortlist: no other row; one business; the works alone
        var few = new List<SourceRow>();
        MarketBreakdown.Sources(BreakdownMix(new[] { "A", "B" }, new long[] { 70, 30 }, 0, 0, 0, 0, 0, 0, 0, 0, 0), BreakdownMix(new[] { "A", "B" }, new long[] { 7, 3 }, 0, 0, 0, 0, 0, 0, 0, 0, 0), 1000, 3000, 4, few);
        Check(few.Count == 2 && few[0].Name == "A" && few[0].Now == 700 && few[1].Now == 300 && few[0].Next == 2100 && !few.Any(r => r.IsOther || r.IsWorks), "breakdown: two businesses are two rows, with no other row and no works row");
        var works = new List<SourceRow>();
        MarketBreakdown.Sources(BreakdownMix(new string[0], new long[0], 900, 0, 0, 0, 0, 0, 0, 500, 500), default, 100, 200, 4, works);
        Check(works.Count == 1 && works[0].IsWorks && works[0].Now == 100 && works[0].Next == 200, "breakdown: a company that only builds has the building works as its one source, even with no quarter so far");
        // a quarter's first day: nothing yet so far, the last quarter's shares stand in
        var quiet = new List<SourceRow>();
        MarketBreakdown.Sources(trailing, default, 0, 600, 4, quiet);
        Check(quiet.Count > 0 && quiet.All(r => r.Now == 0) && quiet.Sum(r => r.Next) == 600, "breakdown: a quarter with nothing taken yet still shows the next quarter, shared by the last quarter's takings");
        var ranked = new List<SourceRow>();
        MarketBreakdown.Sources(BreakdownMix(new[] { "Old", "New" }, new long[] { 100, 0 }, 0, 0, 0, 0, 0, 0, 0, 0, 0), BreakdownMix(new[] { "Old", "New" }, new long[] { 0, 100 }, 0, 0, 0, 0, 0, 0, 0, 0, 0), 200, 100, 1, ranked);
        Check(ranked.Count == 2 && ranked.Take(1).All(r => !r.IsOther) && ranked[1].IsOther && ranked.Sum(r => r.Now) == 200, "breakdown: a shortlist of one names the business with the most over both windows and folds the other");
        var nothingTaken = new List<SourceRow>();
        MarketBreakdown.Sources(trailing, now, 0, 0, 4, nothingTaken);
        MarketBreakdown.Sources(default, default, 1000, 1000, 4, nothingTaken);
        Check(nothingTaken.Count == 0, "breakdown: no takings or no books read gives no row");

        // the costs by kind
        var costs = new List<CostRow>();
        MarketBreakdown.Costs(trailing, now, costsNow, costsNext, costs);
        Check(costs.Sum(r => r.Now) == costsNow && costs.Sum(r => r.Next) == costsNext && costs.Select(r => r.Kind).SequenceEqual(costs.Select(r => r.Kind).OrderBy(k => (int)k)),
            "breakdown: the costs by kind add up to the statement lines' costs, so far and next quarter, to the unit, in the page's order");
        CostRow other = costs.FirstOrDefault(r => r.Kind == BookKind.Other);
        long readNow = 100 + 200 + 300 + 400 + 500 + 600 + 8000;
        Check(other.Kind == BookKind.Other && other.Now == costsNow - readNow && costs.Any(r => r.Kind == BookKind.Works && r.Now == 8000), "breakdown: what the costs come to beyond the kinds read is other costs, and the building works' spending its own kind");
        var two = new List<CostRow>();
        MarketBreakdown.Costs(BreakdownMix(names, new long[6], 0, 3000, 1000, 0, 0, 0, 0, 0, 4000), BreakdownMix(names, new long[6], 0, 300, 100, 0, 0, 0, 0, 0, 400), 400, 4000, two);
        Check(two.Count == 2 && two[0].Kind == BookKind.Stock && two[0].Now == 300 && two[1].Kind == BookKind.Wages && two[1].Next == 1000, "breakdown: a company with only stock and wages in its books has two rows and no others");
        var short1 = new List<CostRow>();
        MarketBreakdown.Costs(BreakdownMix(names, new long[6], 0, 900, 0, 0, 0, 0, 0, 0, 900), BreakdownMix(names, new long[6], 0, 5000, 0, 0, 0, 0, 0, 0, 100), 100, 900, short1);
        Check(short1.Count == 1 && short1[0].Kind == BookKind.Stock && short1[0].Now == 100 && short1[0].Next == 900, "breakdown: kinds that came to more than the statement's costs are shared down to them, never past");
        var firstDay = new List<CostRow>();
        MarketBreakdown.Costs(trailing, default, 0, 600000, firstDay);
        Check(firstDay.Count > 0 && firstDay.All(r => r.Now == 0) && firstDay.Sum(r => r.Next) == 600000, "breakdown: with no quarter so far the next quarter's costs are still shared by the last quarter's");
        var nothing = new List<CostRow>();
        MarketBreakdown.Costs(default, default, 500, 500, nothing);
        MarketBreakdown.Costs(trailing, now, 0, 0, nothing);
        Check(nothing.Count == 0, "breakdown: no books read or no costs gives no row");

        // against the page's own statement: its revenue and costs are what the rows add up to
        var env = MarketEnv.Quiet();
        var stock = new Stock { Growth = 0.1, QRev = 7000, QNi = 700, Own = new OwnListing { PayBp = 2000, RevQ = 1000, NiQ = 100, RevY = 1000, NiY = 120 } };
        QuarterStatement soFar = MarketStatement.Now(stock, env), next = MarketStatement.Next(stock, env, 5, 60, out int _);
        var rowsA = new List<SourceRow>();
        var rowsB = new List<CostRow>();
        MarketBreakdown.Sources(trailing, now, (long)Math.Round(soFar.Revenue), (long)Math.Round(next.Revenue), 4, rowsA);
        MarketBreakdown.Costs(trailing, now, (long)Math.Round(soFar.Costs), (long)Math.Round(next.Costs), rowsB);
        Check(rowsA.Sum(r => r.Now) == 7000 && rowsA.Sum(r => r.Next) == (long)Math.Round(next.Revenue) && rowsB.Sum(r => r.Now) == (long)Math.Round(soFar.Costs) && rowsB.Sum(r => r.Next) == (long)Math.Round(next.Costs),
            "breakdown: against the market's own statement of a company the rows add up to its revenue and costs, so far and next quarter (" + rowsA.Sum(r => r.Next) + " and " + rowsB.Sum(r => r.Next) + " next)");
        BreakdownSources();
    }

    private static void BreakdownSources()
    {
        string figures = ModSource(@"Markets\MarketFigures.cs"), page = ModSource(@"Markets\MarketPage.cs"), kit = ModSource(@"Ui\Stocks\StocksBuild.Figures.cs"), links = ModSource(@"Wiring\ListingLinks.cs");
        string director = ModSource(@"Markets\MarketDirector.OwnBooks.cs"), bridges = ModSource(@"Markets\MarketBridges.cs"), tests = ModSource(@"Markets\MarketDirector.OwnTests.cs");
        string store = ModSource(@"Markets\MarketStore.cs") + ModSource(@"Markets\MarketCodec.cs") + ModSource(@"Markets\Listing\ListingStore.cs");
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), breakdown = ModSource(@"Markets\MarketBreakdown.cs");
        // the rows come after the statement lines and only for a company the page is the player's own, with books read
        int nextRow = figures.IndexOf("\"reallife_mkt_fig_q_next\"", StringComparison.Ordinal), breakdownCall = figures.IndexOf("Breakdown(now, trailing, soFar, next, into);", StringComparison.Ordinal);
        int expectRow = figures.IndexOf("\"reallife_mkt_fig_q_expect\"", StringComparison.Ordinal);
        Check(nextRow > 0 && breakdownCall > nextRow && breakdownCall < expectRow && figures.Contains("if (!mine || k.Own == null || k.Own.Firm)") && figures.Contains("if (now.Known || trailing.Known)")
              && figures.Contains("MarketBreakdown.Sources(") && figures.Contains("MarketBreakdown.Costs("),
            "breakdown: the rows come under the statement lines, only for the player's own company and only where the books were read");
        // both interfaces write the same rows, from one call each
        Check(page.Contains("MarketDirector.BooksOf(s, mine, out OwnMix booksNow, out OwnMix booksLast);") && page.Contains("MarketFigures.Rows(s, k, s.Env, s.Day, mine, more, booksNow, booksLast);")
              && kit.Contains("MarketDirector.BooksOf(state, mine, out OwnMix booksNow, out OwnMix booksLast);") && kit.Contains("MarketFigures.Rows(state, k, state.Env, state.Day, mine, more, booksNow, booksLast);")
              && kit.Contains("Row(words(more[i].Key, more[i].English), more[i].Value)"),
            "breakdown: the old page and the kit's page both read the books and write the rows from MarketFigures.Rows, the kit with the English of each key");
        Check(page.Contains("Fits(_results, _text.ToString())") && page.Contains("ResultRowsLeast"), "breakdown: the old page's box gives up old quarters of its table before it cuts the rows under it");
        // the game is read in one place, by one pass that the books the price is made from also use
        string statements = MemberText(links, "private static OwnBooks Statements(int from, int to)"), mix = MemberText(links, "private static OwnMix Mix(int from, int to)");
        string pass = MemberText(links, "private static bool Pass(int from, int to, bool mix, out double revenue, out double profit, out int days)");
        int passEnd = pass.IndexOf("\n            private ", 1, StringComparison.Ordinal);   // the links are a nested class: its members sit one level deeper than MemberText stops at
        pass = passEnd > 0 ? pass.Substring(0, passEnd) : pass;
        Check(statements.Contains("Pass(from, to, false,") && mix.Contains("Pass(from, to, true,") && pass.Contains("Keys.IndexOf(Books.Key(s.Address))") && pass.Contains("day.dayNumber < from - 7")
              && links.Contains("MarketBridges.Mix = Mix;") && links.Contains("MarketBridges.Mix = null;"),
            "breakdown: the statements are read by one pass for the books and the breakdown alike, and the bridge is set and put back with the books'");
        Check(mix.Contains("MarketsBuildLinks.ConstructionBooks(Businesses, from, to, ref earned, ref net);") && statements.Contains("MarketsBuildLinks.ConstructionBooks(Businesses, from, to, ref revenue, ref profit);")
              && MemberText(links, "private static void Kinds(FinancialSummary.BusinessIncomeStatement s, int at)").Contains("s.Theft") && !pass.Contains(".Sales") && !pass.Contains(".Resources"),
            "breakdown: the building works are read as the books read them, and no list of sales or goods is walked");
        Check(bridges.Contains("public static Func<int, int, OwnMix> Mix;") && bridges.Contains("Mix = null;"), "breakdown: the bridge is reset with the others");
        // the director: cached for the game day, left out for a guest, a bank trading alone, a company that is not the player's
        Check(director.Contains("if (!mine || d == null || !d.Running || !ReferenceEquals(d._engine.State, s) || d._following)") && director.Contains("if (mix == null || BankListed)") && director.Contains("if (_mixDay != day)")
              && links.Contains("Fault(\"ListingLinks.Mix\", e);"),
            "breakdown: the books are read once a game day, and not for another player's company, a guest, a bank trading alone or a fault");
        Check(!store.Contains("OwnMix") && !store.Contains("MarketBreakdown") && !breakdown.Contains("MarketRandom") && !breakdown.Contains("UnityEngine") && !breakdown.Contains("Random"),
            "breakdown: nothing is saved, put on the tape or drawn: the rows are made from the statements each machine already has");
        Check(tests.Contains("public void TestBooks()") && tests.Contains("\"Own books check (mix)\"") && tests.Contains("sums to the statement: ") && mod.Contains("\"reallife_lst_test_books\", () => Markets.MarketDirector.Instance?.TestBooks()"),
            "breakdown: the Options > Tests entry reads the books as the page does and writes its check line");
        // the words
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys =
        {
            "reallife_mkt_fig_src", "reallife_mkt_fig_src_value", "reallife_mkt_fig_src_other", "reallife_mkt_fig_src_works", "reallife_mkt_fig_cost", "reallife_mkt_fig_cost_value", "reallife_mkt_cost_stock",
            "reallife_mkt_cost_wages", "reallife_mkt_cost_rent", "reallife_mkt_cost_marketing", "reallife_mkt_cost_licences", "reallife_mkt_cost_losses", "reallife_mkt_cost_works", "reallife_mkt_cost_other",
            "reallife_lst_test_books", "reallife_lst_test_books_none", "reallife_lst_test_books_pass", "reallife_lst_test_books_fail"
        };
        bool all = true, whole = true, style = true;
        foreach (string k in keys)
        {
            all &= en.TryGetValue(k, out string said) && !string.IsNullOrWhiteSpace(said) && said.Length <= 240;
            whole &= figures.Contains("\"" + k + "\"") || tests.Contains("\"" + k + "\"") || mod.Contains("\"" + k + "\"");
            style &= en.TryGetValue(k, out string s2) && !s2.Contains('—') && !s2.Contains('–') && !s2.Contains(" - ") && !s2.Contains('!') && !s2.Contains(';');
        }
        Check(all && whole && style, "breakdown: every new text is in the English file, written whole in the code that uses it, at most 240 characters, with no dash, semicolon or exclamation mark");
        Check(en["reallife_mkt_fig_src_value"].Contains("{name}") && en["reallife_mkt_fig_src_value"].Contains("{now}") && en["reallife_mkt_fig_src_value"].Contains("{next}") && en["reallife_mkt_fig_cost_value"].Contains("{kind}")
              && en["reallife_mkt_fig_cost_value"].Contains("{now}") && en["reallife_mkt_fig_cost_value"].Contains("{next}") && en["reallife_mkt_fig_src_value"].Length < 100 && en["reallife_mkt_fig_cost_value"].Length < 100,
            "breakdown: each row's text takes its name, the quarter so far and the next quarter, and is short enough for a page");
        Check(en.TryGetValue("reallife_guide_markets", out string guide) && guide.Contains("Takings by source") && guide.Contains("Costs by kind"), "breakdown: the Guide's markets page says what the two groups of rows are");
        Check(!en["reallife_guide_markets"].Contains("a sector or a large company"), "breakdown: the Guide says a company, of any size, was told why it moved");
    }
}
