using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

// The stock market (Scripts/Markets), the faults the review of 1.0.44 found, each checked against what the old code did wrong: a bank's offer waits while
// the extras are off, the portfolio and the net worth count every listed stake of the player's own, a firm that listed is no pick of a bot, the chart
// follows new candles and reads one candle in its legend, a rule trades at the open and books only what filled, a lock-up elsewhere stops no short sale, an
// empty margin account has no call, the indices stay level through a change of shares, a split carries the lock-up with it, and a move over another listed
// firm ends the stock it replaced.
internal static partial class Program
{
    private static void MarketSweepChecks()
    {
        SweepBankWaits();
        SweepFounderStakes();
        SweepFirmPicks();
        SweepChartView();
        SweepRulesTrade();
        SweepRuleStubs();
        SweepRuleBooking();
        SweepLocksAndShorts();
        SweepLocksSplit();
        SweepMarginCall();
        SweepIndexReshare();
        SweepMoveOverFirm();
    }

    // The bank's offer is priced only while the extras are on and the market is this machine's own: a pause is no reason to call it off for good.
    private static void SweepBankWaits()
    {
        string bank = MemberText(ModSource(@"Markets\Extras\MarketDirector.ExtrasBank.cs"), "private void BankSecond()");
        Check(bank.Contains("!_engine.Held && ExtrasOpen && FirmsOpen && (s.Day > b.PriceDay"),
            "markets sweep, the bank: its offer is priced only while the extras are on and the market is this machine's own, so a pause keeps the retainer");
    }

    private static MarketEngine SweepOwnMarket(ulong seed, out Stock first, out Stock second, out Stock third)
    {
        MarketEngine m = NewMarket(seed, 60);
        m.State.Me = 0x5EEDUL;
        RunTo(m, 30);
        List<Stock> big = m.State.Stocks.Where(s => s.Listed && s.Own == null && s.Size == MarketSize.Large).OrderByDescending(s => s.Adv).ToList();
        first = big[0];
        second = big[1];
        third = big[2];
        return m;
    }

    // The whole company and a firm, or two firms, listed together: every stake is a founder row of the portfolio and a part of the player's worth on the market.
    private static void SweepFounderStakes()
    {
        MarketEngine m = SweepOwnMarket(4501, out Stock company, out Stock firm, out Stock other);
        MarketState s = m.State;
        firm.Own = new OwnListing { Owner = s.Me, Firm = true, Founder = 700 };
        company.Own = new OwnListing { Owner = s.Me, Founder = 1000 };   // the firm is first in the market's order of stocks only when it listed first: either way both count
        other.Own = new OwnListing { Owner = s.Me + 1, Founder = 5000 };   // another player's company is nobody's stake here
        var rows = new List<PortfolioRow>();
        InvestRules.Holdings(s, s.Phase, rows);
        List<PortfolioRow> founders = rows.Where(r => r.Founder).ToList();
        long expected = MarketTrading.Value(1000, MarketTrading.QuoteOf(s, company, s.Phase).Bid, false) + MarketTrading.Value(700, MarketTrading.QuoteOf(s, firm, s.Phase).Bid, false);
        Check(founders.Count == 2 && founders.Any(r => r.Stock == company.Id && r.Shares == 1000) && founders.Any(r => r.Stock == firm.Id && r.Shares == 700) && rows.Take(2).All(r => r.Founder),
            "markets sweep, the portfolio: the whole company and a firm that listed are each a founder row, first (" + founders.Count + " rows)");
        Check(InvestRules.MarketWorth(s, s.Phase) == expected && expected == founders.Sum(r => r.Worth),
            "markets sweep, the worth: every listed stake of the player's own is in what they hold on the market (" + InvestRules.MarketWorth(s, s.Phase) + " of " + expected + ")");
        PortfolioSums sums = new PortfolioSums();
        InvestRules.Sums(rows, sums);
        Check(sums.Founder == expected && sums.Total == 0, "markets sweep, the portfolio: the founder's stakes are added in none of the sums");
    }

    // A firm that listed on its own is never traded by a bot, so a bot is not given it as a pick; a whole company of the player's and a city company are.
    private static void SweepFirmPicks()
    {
        var world = new MarketWorld(4502);
        world.Purse.Money = 5000000;
        MarketEngine m = NewMarket(4502, 60, 1, 0, world);
        m.State.Me = 0x5EEDUL;
        SessionDay(m, 2, 10);
        List<Stock> big = m.State.Stocks.Where(s => s.Listed && s.Own == null && s.Size == MarketSize.Large).OrderByDescending(s => s.Adv).ToList();
        Stock firm = big[0], company = big[1], city = big[2], another = big[3];
        firm.Own = new OwnListing { Owner = m.State.Me, Firm = true, Founder = 500 };
        company.Own = new OwnListing { Owner = m.State.Me, Founder = 900 };
        another.Own = new OwnListing { Owner = m.State.Me + 1, Firm = true, Founder = 900 };
        int id = MarketBots.All[0].Id;
        Bot b = m.Hire(id, Math.Max(m.BotCapitalLeast, 900000), 20, 5, 35, out BotWhy hired);
        if (b == null)
        {
            Check(false, "markets sweep, the picks: a firm hired to pick for (" + hired + ")");
            return;
        }
        bool firmPick = m.PickFor(id, firm.Id, true, out BotWhy why);
        Check(!firmPick && why == BotWhy.NotListed && b.Picks.Count == 0 && !MarketBots.InScope(m.State, b, firm),
            "markets sweep, the picks: a firm of the player's that listed is refused as a pick, as a bot never trades it (" + why + ", " + b.Picks.Count + " picks)");
        Check(m.PickFor(id, company.Id, true, out _) && m.PickFor(id, city.Id, true, out _) && !m.PickFor(id, another.Id, true, out _) && b.Picks.Count == 2,
            "markets sweep, the picks: the player's whole company and a city company are picks, another player's firm is not");
        Check(ModSource(@"Markets\MarketApp.Bots.cs").Contains("(MarketBots.Mine(s, k) && !k.Own.Firm)"), "markets sweep, the picks: the old Stocks app's list of picks leaves out a firm that listed, as the kit's does");
    }

    // The chart's window follows new candles from the newest, stays where a drag left it, and its legend reads the candle it shows.
    private static void SweepChartView()
    {
        int end = 0, shown = 60;
        MarketChartView.Window(100, 0, true, false, 60, 8, ref end, ref shown);
        Check(end == 100 && shown == 60, "markets sweep, the chart: a new view starts at the newest candles, sixty of them (" + end + ", " + shown + ")");
        MarketChartView.Window(101, 100, false, false, 60, 8, ref end, ref shown);
        MarketChartView.Window(102, 101, false, false, 60, 8, ref end, ref shown);
        Check(end == 102 && shown == 60, "markets sweep, the chart: a view at the newest candle follows a candle added (" + end + ")");
        end = 80;
        MarketChartView.Window(103, 102, false, false, 60, 8, ref end, ref shown);
        Check(end == 80 && shown == 60, "markets sweep, the chart: a view dragged back stays where it is (" + end + ")");
        end = 3;
        shown = 3;
        MarketChartView.Window(5, 0, true, true, 48, 8, ref end, ref shown);
        MarketChartView.Window(9, 5, false, true, 48, 8, ref end, ref shown);
        Check(end == 9 && shown == 9, "markets sweep, the chart: the day's bars always show every bar, as they cannot be moved (" + end + ", " + shown + ")");
        end = 10;
        shown = 10;
        MarketChartView.Window(10, 0, true, false, 60, 8, ref end, ref shown);
        MarketChartView.Window(11, 10, false, false, 60, 8, ref end, ref shown);
        Check(end == 11 && shown == 11, "markets sweep, the chart: a history all in view stays all in view as it grows (" + shown + ")");
        end = 150;
        MarketChartView.Window(100, 150, false, false, 60, 8, ref end, ref shown);
        Check(end == 100 && shown >= 8 && shown <= 100, "markets sweep, the chart: fewer candles than the view held start again at the newest (" + end + ", " + shown + ")");
        string drawing = ModSource(@"Markets\MarketChart.Drawing.cs");
        string page = ModSource(@"Markets\MarketPage.cs");
        Check(drawing.Contains("OverlayLegend(shownAt)") && !drawing.Contains("OverlayLegend(Math.Max(first") && page.Contains("_chart.Rewind()"),
            "markets sweep, the chart: the line's legend reads the candle the others do, and another company starts at its newest candle");
    }

    // A market with the player's own rule on a company that pays a dividend: the rule buys at the open of the session, once, and the engine's book agrees with it.
    private static MarketEngine SweepRuleMarket(ulong seed, OrderType type, long perTrade, long money, out MarketWorld world, out RuleBot rule, out Stock stock, out int day)
    {
        world = new MarketWorld(seed);
        world.Purse.Money = money;
        MarketEngine m = NewMarket(seed, 60, 1, 0, world);
        day = TradingOnOrAfter(45);
        RunTo(m, day - 1);
        stock = Liquid(m, MarketSize.Large);
        stock.DpsCents = 40;
        rule = RuleBots.NewRule(m.State, RuleKind.Dividend, stock.Id, 0, 800, type, 1000000, perTrade, 500, true, false, false, 1);
        return m;
    }

    private static void SweepRulesTrade()
    {
        foreach (OrderType type in new[] { OrderType.Market, OrderType.Limit })
        {
            MarketEngine m = SweepRuleMarket(4503, type, 10, 5000000, out MarketWorld world, out RuleBot rule, out Stock stock, out int day);
            RunTo(m, day, MarketCatalogue.PhaseOpen + 3);
            Position p = m.State.Position(stock.Id);
            Trade t = m.State.Trades.Count > 0 ? m.State.Trades[m.State.Trades.Count - 1] : default(Trade);
            long spent = t.Kind == TradeKind.Bought ? -t.Value + t.Fee : -1;
            Check(rule != null && rule.LastDay == day && rule.OpenTrades == 1 && p != null && p.Shares == 10 && rule.Shares == 10 && world.Fills == 1,
                "markets sweep, the rules (" + type + "): a rule of the player's buys at the open of the session, once, and holds what the market filled (" + (p != null ? p.Shares : 0) + " held, " + (rule != null ? rule.Shares : 0) + " booked)");
            Check(rule != null && spent > 0 && rule.Cash == rule.Budget - spent && Math.Abs(rule.Cost - spent) <= 1,
                "markets sweep, the rules (" + type + "): the rule's cash is its budget less what the fill cost with its commission (" + (rule != null ? rule.Cash : 0) + " against " + (rule != null ? rule.Budget - spent : 0) + ")");
            RunTo(m, day, MarketCatalogue.PhaseOpen + 12);
            Check(m.State.Position(stock.Id).Shares == 10 && world.Fills == 1, "markets sweep, the rules (" + type + "): and does not buy again the same day");
        }
        // The same seed plays the same: the rule's trade is part of the market every machine plays.
        MarketEngine a = SweepRuleMarket(4504, OrderType.Market, 10, 5000000, out _, out RuleBot ra, out Stock sa, out int dayA);
        MarketEngine b = SweepRuleMarket(4504, OrderType.Market, 10, 5000000, out _, out RuleBot rb, out Stock sb, out int dayB);
        RunTo(a, dayA + 1, MarketCatalogue.PhaseOpen + 5);
        RunTo(b, dayB, MarketCatalogue.PhaseClose);
        RunTo(b, dayB + 1, MarketCatalogue.PhaseOpen + 5);
        Check(ra.Shares == rb.Shares && ra.Cash == rb.Cash && ra.LastDay == rb.LastDay && sa.Last == sb.Last && MarketStore.Write(a.State) == MarketStore.Write(b.State),
            "markets sweep, the rules: a market with a rule plays the same on a seed, in one go or in pieces");
    }

    // What the rules' step does with what the place says: nothing filled books nothing and is not tried again that day; a part filled books the part.
    private static void SweepRuleStubs()
    {
        var state = new MarketState();
        var stock = new Stock { Id = 5, Status = StockStatus.Listed, Last = 3000, Open = 3000, Name = "Rule Co", Ticker = "RLC", Def = MarketCatalogue.All[0] };
        for (int i = 0; i < 30; i++)
        {
            stock.Daily.Add(new Candle(i, 4000 - i * 30, 4000, 3000, 4000 - i * 30, 100));
        }
        state.Stocks.Add(stock);
        RuleBot rule = RuleBots.NewRule(state, RuleKind.Dip, 5, 30, 800, OrderType.Limit, 1000000, 10, 500, true, false, false, 1);
        int calls = 0;
        int limit = 0;
        RuleBots.Step(state, 40, MarketCatalogue.PhaseOpen, (RuleBot r, int id, bool buy, long qty, int lim, OrderType type, out long value) => { calls++; limit = lim; value = 0; return 0L; }, new MarketBots.Work());
        Check(calls == 1 && rule.LastDay == 40 && rule.OpenTrades == 0 && rule.Shares == 0 && rule.Cost == 0 && rule.Cash == rule.Budget && rule.Closed == 0,
            "markets sweep, the rules: an order that filled nothing (refused, or a limit not met) books no purchase, no shares and no spent budget");
        Quote quote = MarketTrading.QuoteOf(state, stock, state.Phase);
        Check(limit > quote.Ask && limit * 10000L <= quote.Ask * (10000L + RuleBots.LimitSlipBp) + 9999L, "markets sweep, the rules: a limit rule's buy limit is the quoted offer and a little past it, which its own size can be met at (" + limit + " over " + quote.Ask + ")");
        RuleBots.Step(state, 40, MarketCatalogue.PhaseOpen + 1, (RuleBot r, int id, bool buy, long qty, int lim, OrderType type, out long value) => { calls++; value = 0; return qty; }, new MarketBots.Work());
        Check(calls == 1, "markets sweep, the rules: a rule that tried today is not tried again at the next step");
        RuleBots.Step(state, 41, MarketCatalogue.PhaseOpen, (RuleBot r, int id, bool buy, long qty, int lim, OrderType type, out long value) => { calls++; value = 120; return 4L; }, new MarketBots.Work());
        Check(calls == 2 && rule.Shares == 4 && rule.OpenTrades == 1 && rule.Cost == 120 && rule.LastDay == 41,
            "markets sweep, the rules: a part filled books the part, at what it cost (" + rule.Shares + " shares for " + rule.Cost + ")");
    }

    // What a rule's trade does to its own book against the market's: the cash it spent is the trade's money and commission, not shares at the last price.
    private static void SweepRuleBooking()
    {
        MarketEngine m = SweepRuleMarket(4505, OrderType.Limit, 10, 5000000, out MarketWorld world, out RuleBot rule, out Stock stock, out int day);
        // A size that moves the price more than the limit allows is not dealt, and no order is left standing for it.
        long big = 10;
        while (MarketTrading.Impact(m.State, stock, big) <= 2.0 * RuleBots.LimitSlipBp / 10000.0 && big < MarketTrading.MostHeld(stock) / 2)
        {
            big *= 2;
        }
        rule.PerTrade = big;
        rule.Budget = rule.Cash = 900000000000L;
        world.Purse.Money = 900000000000L;
        long cash = world.Purse.Money;
        RunTo(m, day, MarketCatalogue.PhaseOpen + 3);
        bool unmet = m.State.Position(stock.Id) == null && rule.Shares == 0 && rule.OpenTrades == 0 && rule.Cash == rule.Budget && rule.LastDay == day && world.Purse.Money == cash;
        Check(unmet && m.State.Orders.All(o => !o.IsOpen),
            "markets sweep, the rules: a limit its size cannot be met at buys nothing, books nothing and leaves no order standing (" + big + " shares, " + (m.State.Position(stock.Id) != null ? m.State.Position(stock.Id).Shares : 0) + " held, " + m.State.Orders.Count + " orders)");
        Check(ModSource(@"Markets\MarketEngine.Bots.cs").Contains("if (k == 1)") && !ModSource(@"Markets\MarketEngine.Bots.cs").Contains("if (k == 0)"),
            "markets sweep, the rules: the engine's steps start at one, so the rules are passed at that step and not at a step that is never reached");
    }

    // A lock-up on one company stops the sale of its own locked shares only; a short sale of another is no sale of them.
    private static void SweepLocksAndShorts()
    {
        var world = new MarketWorld(4506);
        world.Purse.Money = 50000000;
        MarketEngine m = NewMarket(4506, 60, 1, 0, world);
        SessionDay(m, 2, 10);
        MarketState s = m.State;
        s.Account.Margin = true;
        s.Account.Cash = 50000000;
        List<Stock> big = s.Stocks.Where(k => k.Listed && k.Size == MarketSize.Large && k.BidCents <= 0).OrderByDescending(k => k.Adv).ToList();
        Stock held = big[0], other = big.Skip(1).FirstOrDefault(k => MarketTrading.Borrowable(s, k, s.Day));
        if (other == null)
        {
            Check(false, "markets sweep, the locks: a company that can be sold short");
            return;
        }
        Trade(m, held, OrderSide.Buy, 600);
        s.Locks.Add(new ShareLock { StockId = held.Id, Shares = 500, UntilDay = s.Day + 100 });
        Check(!MarketTrading.BreaksLock(s, other.Id, s.Day, -50) && MarketTrading.BreaksLock(s, held.Id, s.Day, 400) && !MarketTrading.BreaksLock(s, held.Id, s.Day, 500),
            "markets sweep, the locks: a sale breaks a lock-up only of the company it sells, and only below the locked shares");
        OrderWhy shorted = Why(m, other, OrderSide.Sell, 50);
        Check(shorted == OrderWhy.None && s.Held(other.Id) == -50, "markets sweep, the locks: a short sale of another company goes through while a lock-up stands (" + shorted + ")");
        Check(Why(m, held, OrderSide.Sell, 200) == OrderWhy.Locked && s.Held(held.Id) == 600, "markets sweep, the locks: a sale into the locked shares of the company itself is still refused");
        Check(Why(m, held, OrderSide.Sell, 100) == OrderWhy.None && s.Held(held.Id) == 500, "markets sweep, the locks: and the shares that are free are sold");
    }

    // A split changes the holding and the lock-up on it together: the locked part stays the same share of the holding.
    private static void SweepLocksSplit()
    {
        MarketEngine m = NewMarket(4507, 60);
        RunTo(m, 30);
        MarketState s = m.State;
        Stock k = Liquid(m, MarketSize.Large);
        s.Positions.Add(new Position { StockId = k.Id, Shares = 2000, Cost = 100000 });
        s.Locks.Add(new ShareLock { StockId = k.Id, Shares = 500, UntilDay = s.Day + 100 });
        s.Locks.Add(new ShareLock { StockId = k.Id + 1000, Shares = 70, UntilDay = s.Day + 100 });   // another company's lock-up is not this one's
        MarketLife.Split(s, k, 2);
        Check(s.Locks[0].Shares == 1000 && s.Locks[1].Shares == 70 && MarketTrading.Locked(s, k.Id, s.Day) == 1000 && s.Held(k.Id) == 4000,
            "markets sweep, the locks: after a 2 for 1 split the locked shares are doubled with the holding, so as many are free as before (" + MarketTrading.Locked(s, k.Id, s.Day) + " of " + s.Held(k.Id) + ")");
        s.Positions.Clear();
        s.Locks[0].Shares = 500;
        s.Positions.Add(new Position { StockId = k.Id, Shares = 1000, Cost = 100000 });
        SplitRules.Reverse(s, k, 10, false, out _);
        Check(s.Locks[0].Shares == 50 && s.Held(k.Id) == 100 && MarketTrading.Locked(s, k.Id, s.Day) == 50,
            "markets sweep, the locks: after a 10 for 1 consolidation the lock is a tenth of the shares, not the whole holding (" + MarketTrading.Locked(s, k.Id, s.Day) + " of " + s.Held(k.Id) + ")");
        s.Locks[0].Shares = 5;
        SplitRules.Locks(s, k.Id, 1, 10);
        Check(s.Locks[0].Shares == 1, "markets sweep, the locks: a part of a locked share stays locked (rounded up)");
    }

    // A call is made on the margin account; the player sells everything: nothing is held and nothing owed, so no call stands.
    private static void SweepMarginCall()
    {
        var world = new MarketWorld(4508);
        world.Purse.Money = 5000000;
        MarketEngine m = NewMarket(4508, 60, 1, 0, world);
        SessionDay(m, 2, 10);
        RealLifeOverhaul.Markets.Account a = m.State.Account;   // (the checks' own Account, for the credit tests, is another)
        a.Margin = true;
        a.Cash = 100000;
        a.CallDay = m.State.Day + 3;
        a.CallAmount = 5000;
        RunTo(m, m.State.Day, m.State.Phase + 2);
        Check(a.CallDay == 0 && a.CallAmount == 0 && m.State.Positions.Count == 0, "markets sweep, the margin: an account with nothing held and nothing owed has no call standing (" + a.CallDay + ", " + a.CallAmount + ")");
        Stock k = Liquid(m, MarketSize.Large);
        Trade(m, k, OrderSide.Buy, 10);
        a.CallDay = m.State.Day + 3;
        a.CallAmount = 5000;
        RunTo(m, m.State.Day, m.State.Phase + 2);
        Check(m.State.Positions.Count == 1 && a.CallDay > 0 && a.CallAmount > 0, "markets sweep, the margin: a call on an account that still holds shares stands until the close, as it did");
    }

    private static int SweepLevels(MarketEngine m, int sector, out int sectorLevel)
    {
        var levels = typeof(MarketEngine).GetMethod("Index", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        object[] args = { 0 };
        levels.Invoke(m, args);
        sectorLevel = m.State.SectorLast[sector];
        return (int)args[0];
    }

    // A firm made a good part of the city's index, so a change in its shares would show in the levels if the divisors did not take it in.
    private static void SweepBigFirm(SxFirm f, double share)
    {
        SweepLevels(f.Engine, (int)f.Stock.Sector, out _);
        bool[] capped = null;
        double all = MarketIndex.Total(f.Engine.State.Stocks, null, null, ref capped), value = MarketIndex.Value(f.Stock);
        double factor = Math.Max(1.0, share * (all - value) / (1.0 - share) / value);
        f.Stock.Shares = (long)(f.Stock.Shares * factor);
        f.Stock.Own.Founder = (long)(f.Stock.Own.Founder * factor);
        f.Stock.Own.Float = (long)(f.Stock.Own.Float * factor);
    }

    // Shares in issue change for a stock that is in the market: the city's index and the stock's sector keep the level they had, a step of the divisors.
    private static void SweepIndexReshare()
    {
        SxFirm f = SxMake(4509);
        SxRun(f, 3);
        SweepBigFirm(f, 0.06);
        int sector = (int)f.Stock.Sector;
        int index = SweepLevels(f.Engine, sector, out int level);
        bool grown = f.Engine.GrowFirm(f.Stock.Id, f.Stock.Shares / 5);
        int indexAfter = SweepLevels(f.Engine, sector, out int levelAfter);
        Check(grown && Math.Abs(indexAfter - index) * 1000 <= index && Math.Abs(levelAfter - level) * 1000 <= level,
            "markets sweep, the index: shares made for a listed firm leave the city's index and the firm's sector where they were (" + index + " to " + indexAfter + ", sector " + level + " to " + levelAfter + ")");
        f.Stock.Own.VestBase = f.Stock.Own.Founder / 2;   // half of the founder's shares are still vesting
        f.Stock.Own.VestDay = f.Engine.State.Day;
        f.Stock.Own.VestCliff = 365;
        f.Stock.Own.VestSpan = 1460;
        long cancel = f.Stock.Own.Unvested(f.Engine.State.Day);
        index = SweepLevels(f.Engine, sector, out level);
        long taken = f.Engine.CancelUnvested(f.Stock.Id, f.Engine.State.Day);
        indexAfter = SweepLevels(f.Engine, sector, out levelAfter);
        Check(cancel > 0 && taken == cancel && Math.Abs(indexAfter - index) * 1000 <= index && Math.Abs(levelAfter - level) * 1000 <= level,
            "markets sweep, the index: unvested shares cancelled leave both indices where they were (" + index + " to " + indexAfter + ", sector " + level + " to " + levelAfter + ")");
        SxFirm g = SxMake(4510);
        SxRun(g, 3);
        SweepBigFirm(g, 0.06);
        int sectorG = (int)g.Stock.Sector;
        long before = g.Stock.Shares;
        int gi = SweepLevels(g.Engine, sectorG, out int gl);
        var reweigh = typeof(MarketEngine).GetMethod("Reweigh", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        reweigh.Invoke(g.Engine, new object[] { g.Stock, false });
        g.Stock.Shares = before + before / 5;
        reweigh.Invoke(g.Engine, new object[] { g.Stock, true });
        int gi2 = SweepLevels(g.Engine, sectorG, out int gl2);
        Check(Math.Abs(gl2 - gl) * 1000 > gl || Math.Abs(gi2 - gi) * 1000 > gi, "markets sweep, the index: the old pair of calls, a company taken out and put in while it was in, did move a level (" + gi + " to " + gi2 + ", sector " + gl + " to " + gl2 + ")");
        SxFirm h = SxMake(4511);
        SxRun(h, 3);
        SweepBigFirm(h, 0.06);
        int sectorH = (int)h.Stock.Sector;
        Stock sibling = h.Engine.State.Stocks.FirstOrDefault(k => k != h.Stock && k.Listed && (int)k.Sector == sectorH);
        int hi = SweepLevels(h.Engine, sectorH, out int hl);
        h.Engine.SweepFirms(new string[0]);
        int away = SweepLevels(h.Engine, sectorH, out int hlAway);
        FirmMove back = h.Engine.MoveFirm(SxPlace, "Elm~4", h.Engine.State.Day - 5);
        int hi2 = SweepLevels(h.Engine, sectorH, out int hl2);
        Check(sibling != null && back == FirmMove.Revived && Math.Abs(hl2 - hlAway) * 1000 <= hlAway && Math.Abs(hi2 - away) * 1000 <= away,
            "markets sweep, the index: a stock listed again after a move comes back to the sector where it stood without it (" + hlAway + " to " + hl2 + ")");
    }

    private static Stock SweepSecondFirm(SxFirm f, string place, string name)
    {
        Cap cap = FundedCap();
        cap.Place = place;
        var file = new ExitFile { Seed = 5 };
        FirmExit exit = file.Exit(place, true);
        ExitRules.Engage(exit, ExitCatalogue.ListMrrLeast, 0, "Harbour City Bancorp", 0, 6000000000L, 100);
        ExitRules.Hold(exit, VentureRules.Mood(1), 80, 80, 1, 100);
        exit.Stage = ListStage.Roadshow;
        exit.Price = 6000000000L;
        ExitRules.List(cap, exit, f.Day);
        StockAsk ask = ExitStockRules.Ask(cap, exit, place, name, exit.Price, cap.Total - ExitStockRules.PublicShares(cap), SxYear);
        ask.ListedDay = f.Day;
        return f.Engine.ListFirm(SxListingOf(ask, f.Day, 50000, 8000), out FirmWhy _);
    }

    // The move closed the firm that stood at the new building, and both firms are listed: the moved firm's stock takes the place and the replaced firm's ends.
    private static void SweepMoveOverFirm()
    {
        SxFirm f = SxMake(4512);
        Stock mover = f.Stock;
        Stock replaced = SweepSecondFirm(f, "Elm~4", "Replaced Co");
        SxRun(f, 3);
        if (replaced == null || !replaced.Listed || !mover.Listed)
        {
            Check(false, "markets sweep, the move: two listed firms to move one over the other");
            return;
        }
        long shares = mover.Shares, founder = mover.Own.Founder;
        int day = f.Engine.State.Day;
        FirmMove still = f.Engine.MoveFirm(SxPlace, "Elm~4", day);
        Check(still == FirmMove.None && mover.Own.Place == MarketStore.Clean(SxPlace) && replaced.Listed, "markets sweep, the move: a move that replaced nobody, asked about a place with a stock, changes nothing, as it did");
        FirmMove moved = f.Engine.MoveFirm(SxPlace, "Elm~4", day, true);
        Check(moved == FirmMove.Renamed && mover.Listed && mover.Own.Place == MarketStore.Clean("Elm~4") && mover.Shares == shares && mover.Own.Founder == founder && f.Engine.FirmByPlace("Elm~4") == mover,
            "markets sweep, the move: moved over another listed firm, the moved firm's stock takes the new place and keeps its shares (" + moved + ")");
        Check(!replaced.Listed && replaced.Reason == GoneReason.Failed && replaced.GoneCents == 0 && f.Engine.FirmByPlace(SxPlace) == null && f.Engine.SweepFirms(new[] { "Elm~4" }) == 0 && mover.Listed,
            "markets sweep, the move: the replaced firm's stock ends, a failed firm's, and the sweep of the firms the tech sector lists leaves the moved one on the market");
        Check(f.Engine.MoveFirm(SxPlace, "Elm~4", day, true) == FirmMove.None && mover.Listed && mover.Own.Place == MarketStore.Clean("Elm~4"), "markets sweep, the move: asked again it ends nothing more and changes nothing");
        // A save from before the move was followed: the sweep took the moved firm's stock off the market, and the replaced firm's still stands at the new place.
        SxFirm g = SxMake(4513);
        Stock mover2 = g.Stock;
        Stock replaced2 = SweepSecondFirm(g, "Elm~4", "Replaced Co");
        SxRun(g, 3);
        int day2 = g.Engine.State.Day;
        g.Engine.SweepFirms(new[] { "Elm~4" });
        Check(replaced2 != null && !mover2.Listed && replaced2.Listed && g.Engine.MoveFirm(SxPlace, "Elm~4", day2 - 5) == FirmMove.None && replaced2.Listed,
            "markets sweep, the move: a move that replaced nobody leaves a listed stock at the new place alone, even with the moved firm's stock off the market");
        Check(g.Engine.MoveFirm(SxPlace, "Elm~4", day2 - 5, true) == FirmMove.Revived && mover2.Listed && mover2.Own.Place == MarketStore.Clean("Elm~4") && !replaced2.Listed && replaced2.Reason == GoneReason.Failed
              && g.Engine.FirmByPlace("Elm~4") == mover2 && g.Engine.MoveFirm(SxPlace, "Elm~4", day2 - 5, true) == FirmMove.None,
            "markets sweep, the move: a moved firm's stock that was taken off the market is listed again at the new place and the replaced firm's ends, once");
        string wiring = ModSource(@"Wiring\Wiring.ExitStockLinks.cs") + ModSource(@"Tech\TechDirector.Moves.cs") + ModSource(@"Tech\TechDirector.ExitStock.cs");
        Check(wiring.Contains("m.MoveFirm(from, to, day, replaced)") && wiring.Contains("StockFollowMove(from, to, move.Day, n.Closed > 0)") && wiring.Contains("StockBridges.Move(r.From, place, r.Day, r.Replaced)"),
            "markets sweep, the move: the tech sector tells the market whether a move replaced the firm at the new building");
    }
}
