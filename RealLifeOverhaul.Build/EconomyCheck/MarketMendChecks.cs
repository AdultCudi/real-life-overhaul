using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul.Markets;

// The stock market (Scripts/Markets), the faults a review of the older code found after 1.0.52, each checked against what the old code did wrong: the dividend on a short is owed whatever
// became of the account, the pieces of an order move a price as one order does, a rule sells what it holds and holds as many trades as it is told, no rule is written while orders are held,
// a guest's shares in a company the host's city has not are paid out, and no open contract is lost at a load.
internal static partial class Program
{
    private static void MarketMendChecks()
    {
        MendDividendOwed();
        MendLastingMove();
        MendLimitPieces();
        MendLimitPart();
        MendPumped();
        MendRuleSells();
        MendRuleTrades();
        MendRuleFollows();
        MendGuardSplit();
        MendRuleWritten();
        MendGuestLeft();
        MendGuestFollowed();
        MendGoneHealed();
        MendContractsKept();
    }

    // ---------------------------------------------------------------- the dividend on a short

    // A short held over a record day, bought back the next morning: what it owes is paid on the payment day, out of the account, or out of the player's money when the account was closed since.
    private static void MendDividendOwed()
    {
        int cases = 0, open = 0, closed = 0, loaded = 0, again = 0;
        string seen = string.Empty;
        for (ulong seed = 41; seed <= 47; seed++)
        {
            MarketEngine m = LogMarket(seed, 1000000000L, out LogWorld _, 2, 10);
            Stock s = null;
            for (int d = 3; d < 80 && s == null; d++)
            {
                RunTo(m, d, MarketCatalogue.PhaseOpen);
                s = m.State.Stocks.FirstOrDefault(k => k.Listed && k.Own == null && k.DeclaredCents > 0 && !k.ExDone && k.RecordDay > d + 1 && k.Size != MarketSize.Small && k.BidCents <= 0
                    && k.SplitDay <= 0 && !TrustRules.Is(k) && MarketTrading.Borrowable(m.State, k, k.RecordDay));
            }
            if (s == null)
            {
                continue;
            }
            int ex = MarketTrading.NextTradingDay(s.RecordDay), pay = s.PayDay;
            RunTo(m, s.RecordDay, MarketCatalogue.PhaseOpen + 70);
            m.State.Account.Margin = true;
            m.State.Account.Cash = 100000000L;
            Trade(m, s, OrderSide.Sell, 1000);
            bool shorted = m.State.Held(s.Id) == -1000;
            RunTo(m, ex, MarketCatalogue.PhaseOpen + 2);
            Trade(m, s, OrderSide.Buy, 1000);
            List<DividendDue> dues = m.State.Dues.Where(x => x.StockId == s.Id && x.Cents < 0).ToList();
            if (!shorted || m.State.Positions.Count > 0 || dues.Count != 1 || ex >= pay)
            {
                continue;
            }
            cases++;
            long owed = (-dues[0].Cents + 99) / 100;
            string line = MarketStore.Write(m.State), tape = m.Tape.Whole();
            (long Cash, long Account, long Bank) Pay(Action<MarketState> change, bool load)
            {
                var w = new LogWorld(seed + 500);
                w.Purse.Money = 1000000L;
                MarketState state = MarketStore.Read(line, out _);
                change(state);
                state = load ? MarketStore.Read(MarketStore.Write(state), out _) : state;
                var e = new MarketEngine(state, MarketTape.Read(m.Tape.Id, tape), w);
                long had = state.Account.Cash;
                RunTo(e, pay);
                return (w.Purse.Money - 1000000L, state.Account.Cash - had, w.Purse.Sum(MarketMoney.DividendOwed));
            }
            void Close(MarketState a)
            {
                a.Account.Cash = 0;   // as a withdrawal of all of it leaves the account (MarketDirector.Withdraw)
                a.Account.Margin = false;
            }
            open += Pay(a => { }, false) == (0L, -owed, 0L) ? 1 : 0;
            var shut = Pay(Close, false);
            closed += shut == (-owed, 0L, -owed) ? 1 : 0;
            loaded += Pay(Close, true) == (-owed, 0L, -owed) ? 1 : 0;
            again += Pay(a => { Close(a); a.Account.Margin = true; a.Account.Cash = 5000000L; }, false) == (0L, -owed, 0L) ? 1 : 0;
            seen = owed + " owed, " + -shut.Cash + " taken";
        }
        Check(cases >= 4 && open == cases, "markets mend, a short's dividend: with the account open it is taken from the account on the payment day (" + open + " of " + cases + ")");
        Check(cases >= 4 && closed == cases && loaded == cases,
            "markets mend, a short's dividend: with the shares bought back and the account closed since the record day it is taken from the player's money, after a save and a load too (" + closed + " and "
            + loaded + " of " + cases + ", " + seen + ")");
        Check(cases >= 4 && again == cases, "markets mend, a short's dividend: an account opened again in between pays it (" + again + " of " + cases + ")");
        Check(LocaleText("en", MarketMoney.DividendOwed).Length > 0 && LocaleText("en", MarketMoney.DividendOwed + "_label").Length > 0, "markets mend, a short's dividend: its line in the bank's list has its text");
    }

    // ---------------------------------------------------------------- what a trade leaves in the price

    private static double MendScale(MarketEngine m, Stock s) => MarketCatalogue.ImpactPermanent * MarketCatalogue.ImpactTemporary * MarketTrading.DayVol(m.State, s);

    private static void MendLastingMove()
    {
        MarketEngine m = InvestMarket(601, 4000000000000L, out MarketWorld _, 3, 20);
        MarketState st = m.State;
        Stock s = Liquid(m, MarketSize.Mid), t = Liquid(m, MarketSize.Mid, 1);
        long most = MarketTrading.MostPerOrder(s);
        double start = s.Mis;
        Trade(m, s, OrderSide.Buy, most);
        double one = s.Mis - start, rule = MendScale(m, s) * Math.Sqrt(most / s.Adv);
        Check(one > 0.0 && Math.Abs(one - rule) < 1e-12, "markets mend, the lasting move: an order with none of the player's before it leaves in the price what it always did");
        Trade(m, s, OrderSide.Sell, most);
        Check(Math.Abs(s.Mis - start) < 1e-12 && s.Flow == 0.0 && s.Impact > most * 1.9, "markets mend, the lasting move: shares bought and sold again at once leave the price as it was, so the trip lifts nothing");

        long part = MarketTrading.MostPerOrder(t) / 10;
        double was = t.Mis;
        for (int i = 0; i < 10; i++)
        {
            Trade(m, t, OrderSide.Buy, part);
        }
        double ten = t.Mis - was, block = MendScale(m, t) * Math.Sqrt(part * 10 / t.Adv);
        Check(st.Held(t.Id) == part * 10 && Math.Abs(ten - block) < 1e-12,
            "markets mend, the lasting move: ten orders together leave the move of one order of their size, not ten moves (" + (ten * 100.0).ToString("0.000") + "% and " + (block * 100.0).ToString("0.000") + "%)");

        // The side of the recent trading is the player's own: in their save, never in the city's line, and gone for an older version.
        string line = MarketStore.Write(st);
        MarketState back = MarketStore.Read(line, out _);
        Check(back != null && back.Stock(t.Id).Flow == t.Flow && t.Flow == part * 10 && back.Stock(s.Id).Flow == 0.0 && MarketStore.Write(back) == line, "markets mend, the lasting move: the side of the recent trading is saved and read back as it was");
        Check(MarketStore.Write(st, true).IndexOf("~r:", StringComparison.Ordinal) < 0, "markets mend, the lasting move: and it is not in the line a host sends its guests");
        MarketState older = MarketStore.Read(line.Replace("~r:" + Part(line, 'r'), string.Empty), out _);
        Check(older != null && older.Stock(t.Id).Flow == 0.0 && older.Stock(t.Id).Impact == t.Impact, "markets mend, the lasting move: a save from before loads with none, all else as it was");
        MarketState odd = MarketStore.Read(line.Replace("~r:" + Part(line, 'r'), "~r:" + t.Id + "|99999999999;0|5;x"), out _);
        Check(odd != null && odd.Stock(t.Id).Flow == odd.Stock(t.Id).Impact, "markets mend, the lasting move: a damaged figure is held to the recent trading");

        // A market from the save plays and trades on as the one that was never saved.
        var twin = new MarketEngine(back, MarketTape.Read(m.Tape.Id, m.Tape.Whole()), new MarketWorld(601) { Purse = { Money = 4000000000000L } });
        int day = st.Day, phase = st.Phase + 6;
        RunTo(m, day, phase);
        RunTo(twin, day, phase);
        Trade(m, t, OrderSide.Sell, part * 4);
        Trade(twin, back.Stock(t.Id), OrderSide.Sell, part * 4);
        Check(SamePrices(st, back, out string why) && back.Stock(t.Id).Flow == t.Flow && t.Flow > 0.0 && t.Flow < part * 6, "markets mend, the lasting move: a save and a load in the hour after a trade change nothing in the prices after it (" + why + ")");

        double flow = t.Flow, impact = t.Impact;
        MarketLife.Split(st, t, 3);
        bool split = Math.Abs(t.Flow - flow * 3.0) < 1e-6 && Math.Abs(t.Impact - impact * 3.0) < 1e-6;
        SplitRules.Reverse(st, t, 3, false, out _);
        Check(split && Math.Abs(t.Flow - flow) < 1e-6 && Math.Abs(t.Impact - impact) < 1e-6, "markets mend, the lasting move: a split and a reverse split count the recent trading again in the new shares, its side with it");
    }

    // A limit far over the price, placed with the market shut, fills a piece a step through the next day.
    private static void MendLimitPieces()
    {
        double worst = 0.0, least = double.MaxValue;
        int cases = 0, pieces = 0;
        foreach (ulong seed in new ulong[] { 602, 603, 604 })
        {
            MarketEngine m = InvestMarket(seed, 4000000000000L, out MarketWorld _, 3, 5);
            RunTo(m, m.State.Day);
            Stock s = Liquid(m, MarketSize.Mid);
            long sum = 0;
            int told = 0;
            m.TradeSink = (stock, micros, shares) =>
            {
                sum += stock == s.Id ? micros : 0;   // what each piece leaves in the price, in millionths
                told++;
            };
            long most = MarketTrading.MostPerOrder(s);
            Order o = Trade(m, s, OrderSide.Buy, most, OrderType.Limit, s.Last * 2, 0, OrderLife.UntilCancelled);
            UntilDone(m, o, 6);
            double ratio = sum / 1000000.0 / (MendScale(m, s) * Math.Sqrt(most / s.Adv));
            cases += o.State == OrderState.Filled ? 1 : 0;
            pieces = Math.Max(pieces, told);
            worst = Math.Max(worst, ratio);
            least = Math.Min(least, ratio);
        }
        Check(cases == 3 && pieces > 20 && worst < 1.6 && least > 0.5,
            "markets mend, the lasting move: a limit order that fills in pieces leaves about the move of one order of its size, where each piece moved the price as an order of its own (" + pieces + " pieces, "
            + least.ToString("0.00") + " to " + worst.ToString("0.00") + " times one order's)");
    }

    // All the player's limits on one side of a company together take no more than a resting order's part of a step's trading, the first placed first.
    private static void MendLimitPart()
    {
        MarketEngine m = InvestMarket(605, 4000000000000L, out MarketWorld _, 3, 5);
        RunTo(m, m.State.Day);
        Stock s = Liquid(m, MarketSize.Mid);
        var orders = new List<Order>();
        for (int i = 0; i < 4; i++)
        {
            orders.Add(Trade(m, s, OrderSide.Buy, MarketTrading.MostPerOrder(s), OrderType.Limit, s.Last * 2, 0, OrderLife.UntilCancelled));
        }
        int day = TradingOnOrAfter(m.State.Day + 1), over = 0, steps = 0, jumped = 0;
        RunTo(m, day, MarketCatalogue.PhaseOpen);
        for (int k = 1; k <= MarketCatalogue.Steps; k++)
        {
            long before = orders.Sum(o => o.Filled);
            RunTo(m, day, MarketCatalogue.PhaseOpen + k);
            long now = orders.Sum(o => o.Filled) - before, part = Math.Max(1L, (long)(s.Bars[s.BarCount - 1].V * MarketCatalogue.ParticipationPct / 100.0));
            steps += now > 0 ? 1 : 0;
            over += now > part ? 1 : 0;
            for (int i = 1; i < orders.Count; i++)
            {
                jumped += orders[i].Filled > 0 && orders[i - 1].IsOpen ? 1 : 0;
            }
        }
        Check(orders.All(o => o != null) && steps > 40 && over == 0,
            "markets mend, the limits: four large limits on one side of a company fill no more than a quarter of any step's trading between them (" + over + " of " + steps + " steps over)");
        Check(orders[0].Filled > 0 && jumped == 0, "markets mend, the limits: and the one placed first fills first");
    }

    // The reviewer's cycle: ten of the largest limits far over the price, all filled, then the whole holding sold at the market an hour apart; measured against the same market without it.
    private static void MendPumped()
    {
        int cases = 0, gained = 0;
        string seen = string.Empty;
        for (ulong seed = 611; seed <= 616; seed++)
        {
            MarketEngine m = InvestMarket(seed, 4000000000000L, out MarketWorld _, 3, 5), quiet = InvestMarket(seed, 4000000000000L, out MarketWorld _, 3, 5);
            RunTo(m, m.State.Day);
            RunTo(quiet, quiet.State.Day);
            Stock s = Liquid(m, MarketSize.Mid, (int)(seed % 3)), q = quiet.State.Stock(s.Id);
            long shares = s.Shares;
            var orders = new List<Order>();
            for (int i = 0; i < 10; i++)
            {
                orders.Add(Trade(m, s, OrderSide.Buy, MarketTrading.MostPerOrder(s), OrderType.Limit, s.Last * 3, 0, OrderLife.UntilCancelled));
            }
            double over = 0.0, spent = 0.0;
            int day = m.State.Day;
            for (int days = 0; days < 16 && orders.Any(o => o.IsOpen); days++)
            {
                day = TradingOnOrAfter(day + 1);
                for (int k = 0; k <= MarketCatalogue.Steps; k++)
                {
                    long had = orders.Sum(o => o.Filled), paid = orders.Sum(o => o.FilledValue);
                    RunTo(m, day, MarketCatalogue.PhaseOpen + k);
                    RunTo(quiet, day, MarketCatalogue.PhaseOpen + k);
                    long now = orders.Sum(o => o.Filled) - had;
                    double price = k == 0 || q.BarCount == 0 ? q.Open : q.Bars[q.BarCount - 1].O;
                    over -= orders.Sum(o => o.FilledValue) - paid - now * price / 100.0;   // paid over what the shares cost in the quiet market at that moment
                    spent += orders.Sum(o => o.FilledValue) - paid;
                }
                RunTo(m, day);
                RunTo(quiet, day);
            }
            double lifted = s.Mid / q.Mid - 1.0;
            bool bought = orders.All(o => o.State == OrderState.Filled);
            while (m.State.Held(s.Id) > 0 && day < 60)
            {
                day = TradingOnOrAfter(day + 1);
                for (int k = 6; k < MarketCatalogue.Steps && m.State.Held(s.Id) > 0; k += 12)
                {
                    RunTo(m, day, MarketCatalogue.PhaseOpen + k);
                    RunTo(quiet, day, MarketCatalogue.PhaseOpen + k);
                    Order o = Trade(m, s, OrderSide.Sell, Math.Min(m.State.Held(s.Id), MarketTrading.MostPerOrder(s)));
                    over += o.FilledValue - o.Filled * q.Mid;
                }
            }
            if (!bought || !s.Listed || s.BidCents > 0 || s.Shares != shares || m.State.Held(s.Id) != 0)
            {
                continue;   // a split or a bid in those days: another case
            }
            cases++;
            gained += over >= 0.0 ? 1 : 0;
            seen += (seen.Length > 0 ? "; " : string.Empty) + (lifted * 100.0).ToString("0.0") + "% up, " + (over / spent * 100.0).ToString("0.0") + "% made";
        }
        Console.WriteLine("  ten limits far over the price, then all of it sold an hour apart: " + seen);
        Check(cases >= 3 && gained == 0, "markets mend, the pump: ten of the largest limits far over the price, then all of it sold an hour apart, gain nothing against the same market left alone (" + seen + ")");
    }

    // ---------------------------------------------------------------- the player's rules

    // A market with a rule on a company that pays a dividend: what it buys on one market day and what is held on the next, once the dividend is cut and the rule sells.
    private static (long Bought, long Left, RuleBot Rule, MarketEngine Market, Stock Stock, int Day) MendRule(ulong seed, long perTrade, long budgetShares, bool margin, long others,
        Action<MarketEngine, RuleBot, Stock> between = null)
    {
        var world = new MarketWorld(seed);
        world.Purse.Money = 500000000000L;
        MarketEngine m = NewMarket(seed, 60, 1, 0, world);
        int day = TradingOnOrAfter(45);
        RunTo(m, day - 1);
        Stock s = Liquid(m, MarketSize.Large);
        if (margin)
        {
            m.State.Account.Margin = true;
            m.State.Account.Cash = 100000000L;
        }
        if (others > 0)
        {
            PutHolding(m, s, others);
        }
        s.DpsCents = 40;
        RuleBot rule = RuleBots.NewRule(m.State, RuleKind.Dividend, s.Id, 0, 800, OrderType.Market, (budgetShares * 2 + 1) * s.Last / 200, perTrade, 500, true, false, false, 1);
        RunTo(m, day, MarketCatalogue.PhaseOpen + 3);
        long bought = rule.Shares;
        between?.Invoke(m, rule, s);
        s.DpsCents = 0;
        day = TradingOnOrAfter(day + 1);
        RunTo(m, day, MarketCatalogue.PhaseOpen + 3);
        return (bought, m.State.Held(s.Id), rule, m, s, day);
    }

    private static void MendRuleSells()
    {
        // (a) the budget buys fewer shares than a trade of the rule: it sells those and no others.
        var plain = MendRule(621, 50, 16, false, 0);
        Check(plain.Bought >= 10 && plain.Bought <= 18 && plain.Left == 0 && plain.Rule.Shares == 0 && plain.Rule.OpenTrades == 0 && plain.Rule.Closed == 1 && plain.Rule.Cost == 0,
            "markets mend, a rule's sale: one whose budget bought fewer shares than a trade sells them all, where its order for a whole trade was refused at every open (" + plain.Bought + " bought, " + plain.Left + " left)");
        var mixed = MendRule(622, 50, 16, false, 100);
        Check(mixed.Bought >= 10 && mixed.Bought <= 18 && mixed.Left == 100, "markets mend, a rule's sale: the player's own shares of the company stay (" + mixed.Left + " of 100)");
        var borrowed = MendRule(623, 50, 16, true, 0);
        Check(borrowed.Bought >= 10 && borrowed.Bought <= 18 && borrowed.Left == 0, "markets mend, a rule's sale: on a margin account it leaves nothing sold short (" + borrowed.Left + ")");

        // (b) the trade's size changed on its sheet after it bought.
        var larger = MendRule(624, 10, 30, true, 0, (m, r, s) => r.PerTrade = 100);
        Check(larger.Bought == 10 && larger.Left == 0, "markets mend, a rule's sale: a larger trade set after a purchase is for the next one, the sale is of what it holds (" + larger.Left + ")");

        // (c) its shares sold by hand: there is nothing for it to sell, its budget is free again, and it buys when its rule says so.
        var byHand = MendRule(625, 10, 30, true, 0, (m, r, s) => Trade(m, s, OrderSide.Sell, 10));
        Check(byHand.Bought == 10 && byHand.Left == 0 && byHand.Rule.Shares == 0 && byHand.Rule.OpenTrades == 0 && Math.Abs(byHand.Rule.Cash - byHand.Rule.Budget) <= 2 && byHand.Rule.Closed == 0,
            "markets mend, a rule's sale: shares the player sold by hand are not sold again, and what they cost is in its budget again (" + byHand.Left + " held, " + byHand.Rule.Cash + " of " + byHand.Rule.Budget + ")");
        byHand.Stock.DpsCents = 40;
        RunTo(byHand.Market, TradingOnOrAfter(byHand.Day + 1), MarketCatalogue.PhaseOpen + 3);
        Check(byHand.Rule.Shares == 10 && byHand.Market.State.Held(byHand.Stock.Id) == 10 && byHand.Rule.OpenTrades == 1, "markets mend, a rule's sale: and it buys again on the next day its rule says so");

        // (d) more than one order may be of: some a day until it is done, one trade closed at the end.
        var world = new MarketWorld(626);
        world.Purse.Money = 500000000000L;
        MarketEngine big = NewMarket(626, 60, 1, 0, world);
        int day = TradingOnOrAfter(45);
        RunTo(big, day - 1);
        Stock k = Liquid(big, MarketSize.Large);
        long all = MarketTrading.MostPerOrder(k) * 5 / 2;
        Position held = PutHolding(big, k, all);
        RuleBot rule = RuleBots.NewRule(big.State, RuleKind.Dividend, k.Id, 0, 800, OrderType.Market, held.Cost * 2, all, 500, true, true, false, 1);
        rule.Shares = all;
        rule.Cost = held.Cost;
        rule.Cash -= held.Cost;
        rule.OpenTrades = 1;
        k.DpsCents = 0;
        long budget = rule.Budget;
        RunTo(big, day, MarketCatalogue.PhaseOpen + 3);
        long first = all - big.State.Held(k.Id);
        bool half = first > 0 && first < all && rule.Shares == all - first && rule.OpenTrades == 1 && rule.Closed == 0 && rule.Budget == budget;
        int days = 1;
        for (; days < 6 && big.State.Held(k.Id) > 0; days++)
        {
            day = TradingOnOrAfter(day + 1);
            RunTo(big, day, MarketCatalogue.PhaseOpen + 3);
        }
        Check(half && days >= 3 && big.State.Held(k.Id) == 0 && rule.Shares == 0 && rule.OpenTrades == 0 && rule.Closed == 1 && rule.Budget == rule.Cash,
            "markets mend, a rule's sale: more shares than one order may be of go over some days, as one trade, and the gains are put back when the last is sold (" + first + " of " + all + " the first day, " + days + " days)");
    }

    // "Most open": a purchase a day up to that many, and all of them sold when the rule says so.
    private static void MendRuleTrades()
    {
        foreach (int most in new[] { 1, 3 })
        {
            var world = new MarketWorld(631);
            world.Purse.Money = 500000000000L;
            MarketEngine m = NewMarket(631, 60, 1, 0, world);
            int day = TradingOnOrAfter(45);
            RunTo(m, day - 1);
            Stock s = Liquid(m, MarketSize.Large);
            RuleBot rule = RuleBots.NewRule(m.State, RuleKind.Dividend, s.Id, 0, 800, OrderType.Market, 200L * s.Last / 100, 10, 500, true, false, false, most);
            string held = string.Empty;
            for (int i = 0; i < 5; i++)
            {
                s.DpsCents = 40;
                RunTo(m, day, MarketCatalogue.PhaseOpen + 3);
                held += (held.Length > 0 ? ", " : string.Empty) + m.State.Held(s.Id);
                day = TradingOnOrAfter(day + 1);
            }
            bool full = rule.OpenTrades == most && rule.Shares == 10 * most && m.State.Held(s.Id) == 10 * most && rule.Closed == 0;
            s.DpsCents = 0;
            RunTo(m, day, MarketCatalogue.PhaseOpen + 3);
            Check(full && held == (most == 1 ? "10, 10, 10, 10, 10" : "10, 20, 30, 30, 30") && m.State.Held(s.Id) == 0 && rule.OpenTrades == 0 && rule.Closed == most,
                "markets mend, a rule's trades: with " + most + " as the most open it buys a trade a day up to that and sells them all at its sign (" + held + ", then " + m.State.Held(s.Id) + ", " + rule.Closed + " closed)");
        }
        // Its budget is the cap whatever the most open says.
        var rich = new MarketWorld(632);
        rich.Purse.Money = 500000000000L;
        MarketEngine e = NewMarket(632, 60, 1, 0, rich);
        int from = TradingOnOrAfter(45);
        RunTo(e, from - 1);
        Stock k = Liquid(e, MarketSize.Large);
        RuleBot small = RuleBots.NewRule(e.State, RuleKind.Dividend, k.Id, 0, 800, OrderType.Market, 26L * k.Last / 100, 10, 500, true, false, false, 8);
        long spent = 0;
        for (int i = 0; i < 6; i++)
        {
            k.DpsCents = 40;
            RunTo(e, from, MarketCatalogue.PhaseOpen + 3);
            spent = Math.Max(spent, small.Cost);
            from = TradingOnOrAfter(from + 1);
        }
        Check(small.Shares > 10 && small.Shares < 30 && spent <= small.Budget && small.OpenTrades >= 2, "markets mend, a rule's trades: however many may be open, its budget is the most it spends (" + small.Shares + " shares for " + spent + " of " + small.Budget + ")");

        // The sheet offers only what does something: every rule trades at the open, so there was nothing for "Only while open" to choose.
        string sheet = ModSource(@"Ui\Stocks\StocksBuild.Pages.cs"), screen = ModSource(@"Ui\Stocks\StocksScreen.Sheet.cs"), ids = ModSource(@"Ui\Stocks\StocksSheets.cs");
        Check(sheet.Contains("StocksSheets.MaxOpen") && !sheet.Contains("only_open") && !screen.Contains("StocksSheets.OpenOnly") && !ids.Contains("OpenOnly") && !ModSource(@"Ui\UiScreens.Stocks.cs").Contains("only_open"),
            "markets mend, a rule's trades: its sheet has the most open, and no switch that does nothing");
    }

    // The shares a rule counts as its own against the one holding they lie in.
    private static void MendRuleFollows()
    {
        var stock = new Stock { Id = 5, Status = StockStatus.Listed, Last = 20000, Open = 20000 };   // bought at 100 each, worth 200 each now
        RuleBot Three() => new RuleBot { Id = 1, StockId = 5, Budget = 10000, Cash = 7000, Cost = 3000, Shares = 30, OpenTrades = 3, MaxOpen = 3, PerTrade = 10, Peak = 13000, Status = RuleStatus.Running };
        RuleBot same = Three(), some = Three(), few = Three(), none = Three();
        RuleBots.Follow(same, stock, 45);
        RuleBots.Follow(some, stock, 11);
        RuleBots.Follow(few, stock, 10);
        RuleBots.Follow(none, stock, 0);
        Check(same.Shares == 30 && same.OpenTrades == 3 && same.Cash == 7000 && same.Peak == 13000, "markets mend, a rule's shares: with all of them still held nothing changes");
        Check(some.Shares == 11 && some.OpenTrades == 2 && some.Cost == 1100 && some.Cash == 8900 && few.Shares == 10 && few.OpenTrades == 1 && none.Shares == 0 && none.OpenTrades == 0 && none.Cash == 10000 && none.Cost == 0,
            "markets mend, a rule's shares: those sold by hand come off it with their part of the cost, and a part of a trade left is still a trade (" + some.OpenTrades + ", " + few.OpenTrades + ", " + none.OpenTrades + ")");
        RuleBots.Mark(some, stock);
        RuleBots.Mark(none, stock);
        Check(some.DrawdownBp == 0 && none.DrawdownBp == 0, "markets mend, a rule's shares: and their leaving it is no fall of the rule's (" + some.DrawdownBp + ", " + none.DrawdownBp + ")");
        var gone = Three();
        RuleBots.Follow(gone, null, 0);
        Check(gone.Shares == 0 && gone.OpenTrades == 0 && gone.Cash == 10000, "markets mend, a rule's shares: a company that is not in the market leaves the rule with its budget, not with shares for ever");
        var old = new RuleBot { Id = 2, StockId = 5, Budget = 1000, Cash = 900, PerTrade = 10, OpenTrades = 1, Status = RuleStatus.Running };
        RuleBots.Follow(old, stock, 10);
        bool stays = old.OpenTrades == 1 && old.Cash == 900;
        RuleBots.Follow(old, stock, 0);
        Check(stays && old.OpenTrades == 0 && old.Cash == 1000, "markets mend, a rule's shares: a rule from before it kept its shares holds its trade while any are held, and none when they are gone");
        // A sale cut short once left shares with no trade to them: they are sold before it buys again.
        var left = new RuleBot { Id = 3, StockId = 5, Budget = 1000, Cash = 900, PerTrade = 10, Shares = 4, Cost = 4, Status = RuleStatus.Running };
        RuleBots.Follow(left, stock, 4);
        Check(left.OpenTrades == 1 && left.Shares == 4, "markets mend, a rule's shares: shares left over from an older sale count as a trade to sell");
    }

    // A stop guard's level is a price, so it follows a split of its company as the holding does: at the old one the guard would sell all of it at the next open.
    private static void MendGuardSplit()
    {
        var world = new MarketWorld(635);
        world.Purse.Money = 500000000000L;
        MarketEngine m = NewMarket(635, 60, 1, 0, world);
        int day = TradingOnOrAfter(45);
        RunTo(m, day - 1);
        Stock s = Liquid(m, MarketSize.Large);
        PutHolding(m, s, 100);
        int level = s.Last;
        RuleBot guard = RuleBots.NewRule(m.State, RuleKind.StopGuard, s.Id, level, 800, OrderType.Market, 1000, 1, 1500, true, false, false, 1);
        s.SplitDay = day;
        s.SplitRatio = 2;
        RunTo(m, day, MarketCatalogue.PhaseOpen + 3);
        Check(s.SplitDay == 0 && m.State.Held(s.Id) == 200 && Math.Abs(guard.Level * 2 - level) <= 1 && guard.Closed == 0,
            "markets mend, a stop guard: its level follows a split, so the new price is no fall and the holding stays (" + m.State.Held(s.Id) + " held, level " + level + " then " + guard.Level + ")");
        guard.Level = s.Last * 2;
        RunTo(m, TradingOnOrAfter(day + 1), MarketCatalogue.PhaseOpen + 3);
        Check(m.State.Held(s.Id) == 0 && guard.Closed == 1, "markets mend, a stop guard: and a price under its stop still sells all that is held (" + m.State.Held(s.Id) + ")");
        guard.Level = 500;
        SplitRules.Rules(m.State, s.Id, 1, 5);
        Check(guard.Level == 2500, "markets mend, a stop guard: shares put together raise its level as they raise the price (" + guard.Level + ")");
    }

    // While orders wait after a load nobody may write a rule: it would buy at the next open what the days before the load have shown to rise.
    private static void MendRuleWritten()
    {
        string screen = ModSource(@"Ui\Stocks\StocksScreen.Sheet.cs"), director = ModSource(@"Markets\MarketDirector.Bots.cs");
        string save = MemberText(screen, "private bool SaveRule()"), extra = MemberText(screen, "private bool RuleExtra(MarketState s, int index)"), asks = MemberText(screen, "private bool RulesOpen()");
        Check(InOrder(save, "if (!RulesOpen())", "return false;", "RuleBots.NewRule(") && InOrder(save, "if (!RulesOpen())", "r.Cash = ") && InOrder(extra, "!RulesOpen()", "return false;", "r.Status = ", "RuleBots.Remove("),
            "markets mend, a rule written: it is written, changed, paused and taken away only after the market says that orders are taken");
        Check(asks.Contains("_market.RuleWhy") && asks.Contains("Refused(MarketText.Why(why))") && InOrder(director, "public OrderWhy RuleWhy", "!Running ? OrderWhy.Closed", "Behind ? OrderWhy.Behind", "_engine.Held ? OrderWhy.Held"),
            "markets mend, a rule written: and while orders are held after a load it is refused with the sentence an order gives");
        Check(Occurs(screen, "RuleBots.NewRule(") == 1 && Occurs(screen, "RuleBots.Remove(") == 1 && !ModSource(@"Markets\MarketApp.Bots.cs").Contains("NewRule("), "markets mend, a rule written: there is no other place a player writes one");
    }

    // ---------------------------------------------------------------- a guest in another city

    // What a guest has in companies the host's city has not: one still to come there, one that failed there, and one whose number is another company's.
    private static void MendGuestLeft()
    {
        MarketEngine host = NewMarket(641, 60, 1, 0, new MarketWorld(641));
        host.TradesAsEvents = true;
        RunTo(host, 4, MarketCatalogue.PhaseOpen + 20);

        MarketEngine own = DerivMarket(642, 5000000000L, out MarketWorld world);
        RunTo(own, 3, MarketCatalogue.PhaseOpen + 5);
        MarketState mine = own.State;
        CompanyDef d = MarketCatalogue.All.First(x => x.Pipeline && !x.Holding && mine.Stock(x.Id) == null && host.State.Stock(x.Id) == null);
        Stock coming = MarketLife.Make(d, null, mine.Day, mine.Env, 60, 991, 0);
        mine.Stocks.Add(coming);
        Stock failed = Liquid(own, MarketSize.Large), kept = Liquid(own, MarketSize.Large, 1);
        host.Delist(failed.Id, GoneReason.Failed, 0);
        Stock start = own.ListStartup(new StartupListing { Name = "Ember Robotics", Sector = 0, RevenueM = 30, Shares = 15000000, PriceCents = 1200 }, out _);
        Stock theirs = host.ListStartup(new StartupListing { Name = "Harbour Batteries", Sector = 0, RevenueM = 40, Shares = 9000000, PriceCents = 9900 }, out _);
        host.Tape.TakePending();
        Trade(own, coming, OrderSide.Buy, 300);
        Trade(own, failed, OrderSide.Buy, 400);
        Trade(own, kept, OrderSide.Buy, 500);
        Trade(own, start, OrderSide.Buy, 600);
        int[] days = DerivDays(own);
        DerivContract call = Buy(own, ContractKind.Call, null, failed.Id, days[days.Length - 1], -1000, 1000);
        Order waits = Trade(own, failed, OrderSide.Buy, 10, OrderType.Limit, failed.Last / 2, 0, OrderLife.UntilCancelled);
        Order works = Worked(own, failed, OrderSide.Buy, MarketTrading.MostPerOrder(failed) * 2, out _);
        RunTo(own, 3, MarketCatalogue.PhaseOpen + 12);   // some slices of it dealt, the day's money with the broker
        Bot bot = own.Hire(MarketBots.All[0].Id, 9000000, 25, 5, 35, out _);
        bot?.Holdings.Add(new BotHolding { StockId = failed.Id, Shares = 70, Cost = 70L * failed.Last / 100, OpenedDay = mine.Day });
        RuleBot rule = RuleBots.NewRule(mine, RuleKind.Rebalance, start.Id, 0, 800, OrderType.Market, 5000, 1, 500, true, false, false, 1);
        rule.Status = RuleStatus.Paused;
        mine.Watch.Add(start.Id);
        mine.Watch.Add(kept.Id);
        mine.Charts.AddAlert(new PriceAlert { StockId = start.Id, Kind = AlertKind.Above, Cents = start.Last * 2, Drawing = -1 });
        mine.Charts.AddDrawing(new ChartDrawing { StockId = start.Id, Kind = ChartMark.Level, FromCents = start.Last, ToCents = start.Last });

        bool ready = bot != null && call != null && waits != null && waits.IsOpen && works != null && works.IsOpen && start.Id == theirs.Id && mine.Held(coming.Id) == 300 && mine.Held(start.Id) == 600
            && mine.Held(failed.Id) > 400 && mine.Held(kept.Id) == 500;
        long broker = InvestRules.WithBroker(mine, out _, out _), before = world.Purse.Money;
        long option = call != null ? DerivRules.Money(call.Qty, OptionRules.Intrinsic(true, (long)failed.Last * (DerivCatalogue.Micro / 100), call.Price), false) : 0L;
        long want = broker + option + MarketTrading.Value(300, coming.Last, false) + MarketTrading.Value(mine.Held(failed.Id), failed.Last, false) + MarketTrading.Value(600, start.Last, false)
            + MarketTrading.Value(70, failed.Last, false);
        int wasPaid = mine.Trades.Count(t => t.Kind == TradeKind.Payout), startTrades = mine.Trades.Count(t => t.StockId == start.Id);
        var checks = new List<long>();
        string text = MarketShare.Write(host.State, host.Tape);
        MarketState city = MarketShare.Adopt(mine, text, checks, null, out MarketTape tape, out long frontier, own.LeaveBehind);
        long got = world.Purse.Money - before;
        Check(ready && city != null && got == want,
            "markets mend, a guest's shares: in a company the host's city never had, has lost, or gives the number of to another, they are paid the last price in the guest's own market, a bot's and an option with them (" + got + " of " + want + ")");
        Check(city != null && city.Positions.Count == 1 && city.Held(kept.Id) == 500 && MarketBots.Held(city, failed.Id) == 0 && city.Trades.Count(t => t.Kind == TradeKind.Payout) == wasPaid + 4,
            "markets mend, a guest's shares: none is left standing, and the shares the host's city knows come along (" + (city != null ? city.Positions.Count : 0) + " holding)");
        Check(city != null && !waits.IsOpen && waits.Why == OrderWhy.CompanyGone && !works.IsOpen && works.Why == OrderWhy.CompanyGone && InvestRules.WithBroker(city, out _, out _) == 0 && call != null && call.End == ContractEnd.Gone,
            "markets mend, a guest's shares: the orders on it are off, a worked one's money back, and its option is settled");
        Check(city != null && startTrades > 0 && city.Trades.All(t => t.StockId != start.Id) && !city.Watching(start.Id) && city.Watching(kept.Id) && city.Charts.Alerts.Count == 0 && city.Charts.Drawings.Count == 0 && rule.StockId == 0,
            "markets mend, a guest's shares: nothing the guest noted of a startup speaks of the host's startup of that number");
        Check(city != null && city.Stock(coming.Id) == null && ModSource(@"Ui\Stocks\StocksBuild.Views.cs").Contains("k != null ? k.Name : MarketText.NameOf(t.StockId)")
              && MemberText(ModSource(@"Markets\MarketText.cs"), "internal static string NameOf(int id)").Contains("MarketCatalogue.Find(id)"),
            "markets mend, a guest's shares: a company still to come to the host's market is not in the guest's copy, and the list of trades has its name from the catalogue");

        // The guest then plays the host's days to the cent, the companies listed in them too.
        if (city != null)
        {
            var guest = new MarketEngine(city, tape, world) { TradeSink = (stock, micros, traded) => { } };   // its bot trades too: in a session those moves are the host's to play
            guest.Follow(frontier);
            city.Following = true;
            int listed = host.State.Stocks.Count;
            long at = 0;
            bool same = true;
            string why = null;
            for (int day = 5; day <= 130 && same; day++)
            {
                RunTo(host, day);
                host.Tape.WriteFrontier();
                MarketShare.Follow(guest.Tape, MarketShare.Changes(host.Tape.TakePending(), host.State, ref at), checks, ref frontier);
                guest.Follow(frontier);
                int work = int.MaxValue;
                guest.RunTo(frontier, ref work);
                same = SamePrices(host.State, city, out why);
            }
            Check(same && host.State.Stocks.Count > listed, "markets mend, a guest's shares: and the guest's market lists the same companies as the host's after that, to the cent (" + (host.State.Stocks.Count - listed) + " listed, " + why + ")");
        }

        // A short in such a company is closed at the same price, out of the margin account.
        MarketEngine lender = DerivMarket(643, 5000000000L, out MarketWorld _);
        RunTo(lender, 3, MarketCatalogue.PhaseOpen + 5);
        lender.State.Account.Margin = true;
        lender.State.Account.Cash = 100000000L;
        Stock shorted = lender.State.Stock(failed.Id);
        Trade(lender, shorted, OrderSide.Sell, 100);
        long cash = lender.State.Account.Cash;
        bool sold = lender.State.Held(shorted.Id) == -100;
        MarketState after = MarketShare.Adopt(lender.State, text, new List<long>(), null, out _, out _, lender.LeaveBehind);
        Check(sold && after != null && after.Positions.Count == 0 && after.Account.Cash == cash - MarketTrading.Value(100, shorted.Last, true),
            "markets mend, a guest's shares: a short in one is closed at that price and costs no more fees (" + (after != null ? cash - after.Account.Cash : 0) + ")");
    }

    // A guest who follows the host's market when a company leaves it outside the tape (the host's own firm sold, say): the market comes whole, and the guest is paid what the holders were.
    private static void MendGuestFollowed()
    {
        MarketEngine host = NewMarket(651, 60, 1, 0, new MarketWorld(651));
        host.TradesAsEvents = true;
        RunTo(host, 4, MarketCatalogue.PhaseOpen + 20);
        host.Tape.TakePending();
        var world = new MarketWorld(652) { Purse = { Money = 50000000 } };
        MarketEngine own = NewMarket(652, 60, 1, 0, world);
        RunTo(own, 3, MarketCatalogue.PhaseOpen + 5);
        var checks = new List<long>();
        MarketState state = MarketShare.Adopt(own.State, MarketShare.Write(host.State, host.Tape), checks, null, out MarketTape tape, out long frontier, own.LeaveBehind);
        var guest = new MarketEngine(state, tape, world);
        guest.Follow(frontier);
        state.Following = true;
        Stock s = Liquid(guest, MarketSize.Large);
        s.Own = host.State.Stock(s.Id).Own = new OwnListing { Owner = 77UL, Firm = true, Place = "Street#1", Founder = s.Shares / 2 };   // the host's firm
        Trade(guest, s, OrderSide.Buy, 200);
        int last = s.Last, paid = last * 3 / 2;
        host.EndFirm(s.Id, GoneReason.TakenOver, paid);
        long before = world.Purse.Money;
        MarketState next = MarketShare.Adopt(state, MarketShare.Write(host.State, host.Tape), checks, guest.Tape, out _, out _, guest.LeaveBehind);
        long got = world.Purse.Money - before;
        Check(next != null && got == MarketTrading.Value(200, paid, false) && next.Positions.Count == 0, "markets mend, a guest's shares: in a firm that left the market the guest follows they are paid what its holders were (" + got + ")");

        // Alone since, in a market that went its own way: the guest's own last price, never the host's, which would be a price seen beforehand.
        MarketEngine again = NewMarket(652, 60, 1, 0, new MarketWorld(652) { Purse = { Money = 50000000 } });
        RunTo(again, 3, MarketCatalogue.PhaseOpen + 5);
        again.State.Id = host.State.Id;
        Stock t = again.State.Stock(s.Id);
        Trade(again, t, OrderSide.Buy, 200);
        var purse = (MarketWorld)WorldOf(again);
        before = purse.Purse.Money;
        MarketShare.Adopt(again.State, MarketShare.Write(host.State, host.Tape), new List<long>(), null, out _, out _, again.LeaveBehind);
        Check(purse.Purse.Money - before == MarketTrading.Value(200, t.Last, false) && t.Last != paid, "markets mend, a guest's shares: after days alone the price is the guest's own market's (" + (purse.Purse.Money - before) + ")");
        string director = ModSource(@"Markets\MarketDirector.GoingPublic.cs");
        Check(director.Contains("_engine.LeaveBehind(s, cents)") && InOrder(director, "int told = _notes.Count", "MarketShare.Adopt(", "_notes.RemoveRange(0, Math.Min(told, _notes.Count))") && !director.Contains("_notes.Clear()"),
            "markets mend, a guest's shares: the director pays them as it takes the host's market, and the notice of it is told");
    }

    // A save in which an older version left shares standing on a company that is gone: paid once at the load.
    private static void MendGoneHealed()
    {
        var world = new MarketWorld(661) { Purse = { Money = 50000000 } };
        MarketEngine m = NewMarket(661, 60, 1, 0, world);
        RunTo(m, 3, MarketCatalogue.PhaseOpen + 5);
        Stock s = Liquid(m, MarketSize.Large), other = Liquid(m, MarketSize.Large, 1);
        Trade(m, s, OrderSide.Buy, 250);
        Trade(m, other, OrderSide.Buy, 50);
        s.Status = StockStatus.Gone;
        s.Reason = GoneReason.Delisted;
        s.GoneDay = m.State.Day;
        s.GoneCents = 1234;
        var e = new MarketEngine(MarketStore.Read(MarketStore.Write(m.State), out _), MarketTape.Read(m.Tape.Id, m.Tape.Whole()), world);
        long before = world.Purse.Money;
        int paid = e.PayGone();
        long got = world.Purse.Money - before;
        Check(paid == 1 && got == MarketTrading.Value(250, 1234, false) && e.State.Positions.Count == 1 && e.State.Held(other.Id) == 50 && e.PayGone() == 0 && world.Purse.Money == before + got,
            "markets mend, a guest's shares: those an older version left standing on a company that is gone are paid what its holders were, once, at the load (" + got + ")");
        Check(InOrder(ModSource(@"Markets\MarketDirector.cs"), "private void StartUp()", "ExtrasStore.Load(save.modData, state);", "_engine.PayGone()"), "markets mend, a guest's shares: the director does it as a save's market starts");
    }

    // ---------------------------------------------------------------- futures and options

    // More contracts than a save keeps: the ones that ended first go, never an open one.
    private static void MendContractsKept()
    {
        var book = new DerivBook();
        void Add(int id, ContractEnd end, int endDay) => book.Contracts.Add(new DerivContract
        {
            Id = id, Kind = ContractKind.Call, StockId = 7, Qty = 100, Price = 5000000, Premium = 100000, Mark = 100000, OpenedDay = 10, SettleDay = 90, End = end, EndDay = endDay
        });
        int most = DerivStore.ContractsKeptMost;
        for (int i = 1; i <= most + 60; i++)
        {
            Add(i, ContractEnd.Lapsed, i % 2 == 0 ? 40 + i / 20 : 60);   // the odd ones ended on one later day, so the first in the list are not the first that ended
        }
        for (int i = 1; i <= 30; i++)
        {
            Add(most + 60 + i, ContractEnd.Open, 0);
        }
        book.NextId = most + 91;
        var line = new System.Text.StringBuilder();
        DerivStore.WriteBook(line, book);
        var back = new DerivBook();
        DerivStore.ReadBook(line.ToString(), back);
        int openKept = back.Contracts.Count(c => c.IsOpen);
        Check(openKept == 30 && back.Contracts.Count == most && back.NextId == book.NextId, "markets mend, the contracts: with more than the save keeps, every open one is read, the newest among them (" + openKept + " of 30 open, " + back.Contracts.Count + " in all)");
        List<int> lost = book.Contracts.Where(c => back.Contract(c.Id) == null).Select(c => c.EndDay).ToList();
        int earliestKept = back.Contracts.Where(c => !c.IsOpen).Min(c => c.EndDay);
        Check(lost.Count == 90 && lost.All(x => x > 0 && x <= earliestKept), "markets mend, the contracts: those that make room are the ones that ended first (to day " + (lost.Count > 0 ? lost.Max() : 0) + ", kept from day " + earliestKept + ")");
        var again = new System.Text.StringBuilder();
        DerivStore.WriteBook(again, back);
        var twice = new DerivBook();
        DerivStore.ReadBook(again.ToString(), twice);
        var third = new System.Text.StringBuilder();
        DerivStore.WriteBook(third, twice);
        Check(again.ToString() == third.ToString(), "markets mend, the contracts: a second save and load change nothing");
        DerivRules.Trim(book, 61);
        Check(book.Contracts.Count == most && book.Contracts.Count(c => c.IsOpen) == 30 && book.Contracts.Select(c => c.Id).SequenceEqual(back.Contracts.Select(c => c.Id)),
            "markets mend, the contracts: a close keeps the same ones as a load does, so a save in between changes nothing");
    }
}
