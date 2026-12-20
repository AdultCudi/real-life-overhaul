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
