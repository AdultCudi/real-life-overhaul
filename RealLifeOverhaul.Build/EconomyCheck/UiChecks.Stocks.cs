using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Ui;

internal static partial class Program
{
    private static bool _stocksChecked;

    static partial void UiCasesStocks(UiScreenDef def, List<UiScreenCase> cases)
    {
        if (def.Id != "stocks")
        {
            return;
        }
        foreach (string state in UiSamples.StockStates)
        {
            string st = state;
            cases.Add(new UiScreenCase
            {
                Def = def,
                Name = "stocks (" + st + ")",
                Title = "Stocks",
                Commands = StocksCommands,
                Lay = (s, f, dark, k, t) => StocksLay.Lay(s, UiSamples.Stocks(t, st), f, dark, k)
            });
        }
        if (!_stocksChecked)
        {
            _stocksChecked = true;
            StocksRules();
            StocksSheetWordChecks();
        }
    }

    // What a press on a sheet comes to, or why it is refused, is read whole, and so is a note among its fields; the card stands in the window all the while.
    // Two lines held "Add $50,000 to the firm?" and half a sentence of what that means; three lines of the hiring note ended before what the firm takes.
    private static void StocksSheetWordChecks()
    {
        var whole = new System.Text.RegularExpressions.Regex("^reallife_(mkt|lst|stx|stk)_(.*_)?why_|^reallife_mkt_(bot|drv|bond)_confirm_[a-z_]+$|^reallife_lst_box_(not_ready|met|board_lost)$");
        foreach (string lang in ModLanguages.All)
        {
            Dictionary<string, string> file = LocaleFile(lang);
            string Plainly(string key) => System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(file[key], @"\{[a-z]+\}", "$123,456"), "<[^>]+>", "");
            string hire = Plainly("reallife_mkt_bot_confirm_hire") + "\n" + Plainly("reallife_mkt_bot_confirm_hire_body");
            string[] all = file.Keys.Where(k => whole.IsMatch(k)).Select(k => k.EndsWith("_body", StringComparison.Ordinal) && file.ContainsKey(k.Substring(0, k.Length - 5))
                ? Plainly(k.Substring(0, k.Length - 5)) + "\n" + Plainly(k) : Plainly(k)).Distinct().ToArray();
            foreach (float[] size in TaxiPickSizes.Where(z => z[1] >= 1080f))   // a frame of the kit is never lower than that
            {
                var frame = new UiFrame { Width = size[0], Height = size[1], Band = UiFrame.BandHeight };
                frame.Window(out float _, out float wy, out float _, out float wh);
                int cut = 0, most = 0;
                string fault = null;
                for (int i = -1; i < all.Length; i++)
                {
                    // The hiring sheet: its eight settings and its note. Any other: the settings of a firm already hired, its four buttons, and the question over them.
                    var fields = new List<StocksFieldModel>();
                    for (int k = 0; k < 8; k++)
                    {
                        fields.Add(new StocksFieldModel { Kind = StocksFieldKind.Choice, Id = k, Label = "Largest holding", Value = "10% of its worth", Count = 3 });
                    }
                    if (i < 0)
                    {
                        fields.Add(new StocksFieldModel { Kind = StocksFieldKind.Note, Value = hire });
                    }
                    var m = new StocksSheetModel
                    {
                        Kicker = "Bots", Title = "Trading firm", Back = "Back", Name = "Meridian Trend Partners", Big = "$108,400", Sub = "Trend following", About = "Buys when the average rises.",
                        Fields = fields.ToArray(), Reason = i < 0 ? null : all[i], Confirm = i < 0 ? "Hire" : null,
                        Extras = i < 0 ? new UiActionModel[0] : new[] { "Add", "Take out", "Sell up", "Dismiss" }.Select(n => new UiActionModel { Label = n, Key = UiAction.Count }).ToArray(),
                    };
                    string words = i < 0 ? hire : all[i];
                    var s = new UiScene();
                    s.Begin("stocks sheet", frame.Width, frame.Height, true);
                    StocksSheetLay.Lay(s, m, frame, UiDefaultKeys.Keyboard);
                    UiItem card = s.Items[Enumerable.Range(0, s.ItemCount).First(k => s.Items[k].Fill == UiRole.Panel)];
                    if (card.Y < wy - 0.01f || card.Y + card.H > wy + wh + 0.01f)
                    {
                        fault = fault ?? "the card runs out of the window by " + (card.Y + card.H - wy - wh) + ": " + words;
                    }
                    int whole1 = Enumerable.Range(0, s.ItemCount).FirstOrDefault(k => s.Items[k].Kind == UiKind.Text && s.Items[k].Text == words, -1);
                    if (whole1 < 0)
                    {
                        cut++;
                        fault = fault ?? "cut: " + words;   // its last line was cut as it was drawn, so the whole text stands nowhere
                        continue;
                    }
                    UiItem said = s.Items[whole1];
                    int lines = UiTextRules.Lines(words, said.Style, said.W, 0, out float _);
                    most = Math.Max(most, lines);
                    if (lines > said.Value + 0.01f)
                    {
                        cut++;
                        fault = fault ?? lines + " lines in " + said.Value + ": " + words;
                    }
                }
                Check(fault == null && all.Length > 60, "stocks sheet: " + lang + " " + (int)size[0] + "x" + (int)size[1] + ": what a press comes to, why it is refused and the note of "
                    + "hiring a firm are read whole, " + (all.Length + 1) + " texts of up to " + most + " lines" + (cut > 0 ? ", " + cut + " cut" : "") + (fault == null ? "" : " (" + fault + ")"));
            }
        }
    }

    private static readonly int[] StocksCommands =
    {
        UiAppWindow.NavCommand, UiDataTable.First + UiDataTable.Head, UiDataTable.First + UiDataTable.Filter, UiDataTable.First + UiDataTable.Search,
        UiDataTable.First + UiDataTable.Row, UiChart.First + UiChart.Point, UiChartDesk.Command,
        UiTrack.First + UiTrack.Step, UiChartDesk.Rail, StocksCompanyLay.Range, StocksCompanyLay.Type, StocksCompanyLay.Chip, StocksCompanyLay.AddIndicator, StocksCompanyLay.Pick,
        StocksCompanyLay.Big, StocksCompanyLay.Side, StocksCompanyLay.Kind, StocksCompanyLay.Life, StocksCompanyLay.AlertAdd, StocksCompanyLay.PutBack,
        StocksLay.Less, StocksLay.More, StocksLay.Place, StocksLay.View, StocksLay.OrderRow, StocksCompanyLay.AlertLine, StocksCompanyLay.View,
        StocksLay.Alert, StocksLay.Empty, StocksLay.Shares, StocksLay.Act, StocksLay.PriceLess, StocksLay.PriceMore, StocksLay.PricePlain, StocksLay.Watch,
        StocksLay.Second + UiDataTable.Head, StocksLay.Second + UiDataTable.Filter, StocksLay.Second + UiDataTable.Search, StocksLay.Second + UiDataTable.Row,
        StocksLay.Second + UiDataTable.Clear, UiDataTable.First + UiDataTable.Clear, StocksSheetLay.Pick, StocksSheetLay.Switch, StocksSheetLay.Less, StocksSheetLay.More,
        StocksSheetLay.Type, StocksSheetLay.Ok, StocksSheetLay.Cancel, StocksSheetLay.Extra, StocksSheetLay.Plain
    };

    // The tape, the chart set, the rules and the book, off the layout.
    private static void StocksRules()
    {
        var log = new TradeLog();
        log.Note(new TradePrint { StockId = 75, Side = TradeSide.Buy, Size = 4000, PriceCents = 3700, Day = 12, Phase = 4, Who = TradeWho.Fund, WhoId = 0 });
        log.Note(new TradePrint { StockId = 83, Side = TradeSide.Sell, Size = 200, PriceCents = 5400, Day = 12, Phase = 5, Who = TradeWho.You, WhoId = 0 });
        Check(log.Count == 2 && log.Newest(0).StockId == 83 && log.Newest(1).Size == 4000 && log.Latest(75, out TradePrint gmf) && gmf.Who == TradeWho.Fund,
            "stocks: the tape keeps prints newest first and can name the last one in a company");
        TradeLog back = TradeLog.Read(log.Write(), out int version);
        Check(version == TradeLog.Version && back != null && back.Count == 2 && back.Newest(0).PriceCents == 5400 && TradeLog.Read("v9|1|0", out _) == null,
            "stocks: the tape's line reads back, and a newer line is not taken");
        log.NoteFlow(75, 10000, 10040, 50000, 3, 2);
        Check(log.Count == 2, "stocks: a candle that barely moved is not a print");
        log.NoteFlow(75, 10000, 10100, 50000, 3, 2);
        bool named = (75 + 3) % 11 == 2 % 11;
        Check(log.Count == (named ? 3 : 2), "stocks: a notable candle is a print only on its fixed turn, with no new draw");

        var book = new ChartBook();
        book.ToggleLayer(ChartLayer.Sma20);
        book.ToggleLayer(ChartLayer.Sma50);
        book.TogglePane(ChartPane.Rsi);
        book.TogglePane(ChartPane.Macd);
        book.TogglePane(ChartPane.Atr);
        Check(book.LayerOn(ChartLayer.Sma20) && book.LayerOn(ChartLayer.Sma50) && book.FirstPane == ChartPane.Rsi && book.SecondPane == ChartPane.Atr,
            "stocks: several overlays stay on, and a third pane replaces the second");
        book.AddAlert(new PriceAlert { StockId = 75, Kind = AlertKind.Above, Cents = 4000 });
        book.Check(75, 3900, 1);
        Check(book.HitCount == 0, "stocks: a price under an above alert does not fire");
        book.Check(75, 4000, 2);
        Check(book.HitCount == 1 && book.TakeHit(out int hitStock, out int hitCents, out _) && hitStock == 75 && hitCents == 4000 && book.HitCount == 0,
            "stocks: an alert fires once, on the step the price crosses it");

        var closes = new double[60];
        for (int i = 0; i < closes.Length; i++)
        {
            closes[i] = 1000 + i * 5;
        }
        var a = new double[60];
        var b = new double[60];
        var c = new double[60];
        var scratch = new double[60];
        ChartSignal signal = ChartBook.Signals(closes, closes.Length, a, b, c, scratch);
        Check(signal.Sma == 1, "stocks: a rising price reads as over its 50 day average");
        Check(StocksMath.PeTimes100(3700, 5000) > 0 && StocksMath.YieldBp(3700, 20) == 20 * 4 * 10000 / 3700, "stocks: P/E and yield come from the earnings and the dividend");
        Check(MarketTrading.Commission(3700, 5) == 5, "stocks: the fee is the commission, and never under its floor");
        // The worth chart: the player's own trades, today's among them, are taken off the shares held now and walked back in on their days.
        var worthDays = new[] { 10, 11, 12, 13 };
        var worthCloses = new[] { 1000, 1000, 1000, 1000 };
        var worthSteps = new long[4];
        long worthStart = 100;   // held now: 100 after buying 40 on day 11 and 10 more today (day 14, after the last candle), so 50 before day 11 and 90 on the last candle
        worthStart -= StocksMath.Fold(worthDays, 4, 11, 40, worthSteps);
        worthStart -= StocksMath.Fold(worthDays, 4, 14, 10, worthSteps);
        worthStart -= StocksMath.Fold(worthDays, 4, 5, 7, worthSteps);   // before the first candle: the start already holds it
        var worthInto = new long[4];
        StocksMath.Mark(worthDays, worthCloses, 4, worthDays, worthSteps, 4, worthStart, worthInto);
        Check(worthStart == 50 && worthInto[0] == 500 && worthInto[1] == 900 && worthInto[3] == 900, "stocks: the worth chart holds today's purchase from today, not through the whole period (" + worthInto[0] + ", " + worthInto[3] + ")");
        var foldSteps = new long[4];
        StocksMath.Fold(worthDays, 4, 12, -5, foldSteps);   // a trade on no candle's day lands on the next candle
        StocksMath.Fold(worthDays, 4, 13, 2, foldSteps);
        Check(foldSteps[2] == -5 && foldSteps[3] == 2 && foldSteps[0] == 0, "stocks: a trade lands on the first candle on or after its day");

        var state = new MarketState();
        state.Rules.Add(new RuleBot { Id = 1, Kind = RuleKind.Grid, Status = RuleStatus.Running, StockId = 1, Level = 5000, Cash = 100000, Budget = 100000, PerTrade = 10, MaxOpen = 1, Owner = 1, Who = 0 });
        var stock = new Stock { Id = 1, Status = StockStatus.Listed, Last = 4000, Open = 4000 };
        for (int i = 0; i < 5; i++)
        {
            stock.Daily.Add(new Candle(i, 4000, 4100, 3900, 4000, 100));
        }
        state.Stocks.Add(stock);
        long intent = RuleBots.Intent(state.Rules[0], stock, new MarketBots.Work());
        Check(intent == 10, "stocks: a grid rule buys under its level, the same shares every time");
        RuleBots.Step(state, 4, MarketCatalogue.PhaseOpen, null, new MarketBots.Work());
        Check(state.Names.Count == 1 && state.Names.Newest(0).Who == TradeWho.Rival && state.Rules[0].Cash < 100000, "stocks: a rival runs the same rule and the tape records it, not the player's cash");

        var file = new ListingFile { LowCents = 1800, HighCents = 2200, NewShares = 100000, PriceCents = 2000 };
        BookBids.Fill(file, 99UL, 7, 2000);
        Check(file.BidCount == BookBids.Most && file.CoverBp >= 0, "stocks: the book is named bids, and the cover is their size against the offer");
        int set = BookBids.SetPrice(file, 1900);
        Check(set >= file.LowCents && set <= file.HighCents, "stocks: the founder sets the price inside the range");
        long filled = 0;
        for (int i = 0; i < file.BidCount; i++)
        {
            filled += file.Bids[i].Filled;
            if (file.Bids[i].Cents < set)
            {
                Check(file.Bids[i].Cut == BookBids.Under && file.Bids[i].Filled == 0, "stocks: a bid under the price is not filled");
            }
        }
        Check(filled <= file.NewShares, "stocks: the book does not hand out more shares than were offered");
        StocksActionChecks();
        StocksChartChecks();
        StocksAuditChecks();   // the logic audit's fixes (StocksAuditChecks.cs)
    }
}
