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
