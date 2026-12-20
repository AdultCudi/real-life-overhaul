using System;
using System.Collections.Generic;
using System.Reflection;
using RealLifeOverhaul.Markets;

// A player's company on the market round a save and a load: what waits for the market's next moment is in the save (MarketState.Waiting); the businesses a run left behind sold and the audits it
// paid for are not booked again (MarketTape.ForgetBooks); the company's days are read again from this run's books while the city stays the tape's (MarketEngine.OwnToday); something its founder
// asked for that the cash no longer reaches is told, not done (MarketEngine.Unpaid); and a host that plays days again gives its guests no moment it has not played.
internal static partial class Program
{
    private static int LoadKind(OwnAction action) => MarketInputs.EventOwn + (int)action;

    /// <summary>What a save holds of its run: the line, the tape as it stood then, the cash, and how many days' secrets were drawn, so a run goes on from it as if no other had.</summary>
    private sealed class LSave
    {
        public string Line, Tape;
        public ulong Id;
        public long Money;
        public int Secrets;
    }

    private static LSave LKeep(MarketEngine m, OwnWorld world)
    {
        return new LSave { Line = MarketStore.Write(m.State), Tape = m.Tape.Whole(), Id = m.Tape.Id, Money = world.Purse.Money, Secrets = world.Secrets };
    }

    /// <summary>The save loaded: with the tape of a run that went on from it (and that run's world, for the secrets after it), or as it stood when nothing went on.</summary>
    private static MarketEngine LLoad(LSave save, OwnWorld world, MarketEngine gone = null, OwnWorld goneWorld = null)
    {
        MarketState state = MarketStore.Read(save.Line, out _);
        state.Me = LMe;
        world.State = () => state;
        world.Purse.Money = save.Money;
        world.Secrets = goneWorld != null ? goneWorld.Secrets : save.Secrets;
        var m = new MarketEngine(state, MarketTape.Read(save.Id, gone != null ? gone.Tape.Whole() : save.Tape), world);
        m.HoldAfterLoad();
        return m;
    }

    private static bool LSame(MarketEngine a, OwnWorld wa, MarketEngine b, OwnWorld wb, int id, out string said)
    {
        Stock x = a.State.Stock(id), y = b.State.Stock(id);
        said = x == null || y == null ? "one of them has no such company"
            : "cash " + wa.Purse.Money + " and " + wb.Purse.Money + ", reserve a share " + x.Own.Rps.ToString("F4") + " and " + y.Own.Rps.ToString("F4") + ", price " + x.Last + " and " + y.Last;
        return x != null && y != null && wa.Purse.Money == wb.Purse.Money && x.Own.Rps == y.Own.Rps && x.Own.Carry == y.Own.Carry && x.Last == y.Last && x.Equity == y.Equity && x.Own.RevQ == y.Own.RevQ
               && x.Own.NiY == y.Own.NiY && x.Debt == y.Debt && x.Shares == y.Shares && x.Own.Founder == y.Own.Founder;
    }

    private static void ListingLoadChecks()
    {
        LoadLeftRun();
        LoadEvening();
        LoadAsks();
        LoadReserve();
        LoadBooks();
        LoadListedSince();
        LoadOwnColumns();
        LoadSession();
        LoadGuest();
    }

    // Sold and audited in the run the load leaves behind: the business is the player's again, and nobody has paid them for it.
    private static void LoadLeftRun()
    {
        var w = new OwnWorld(601);
        MarketEngine a = LListed(601, w, 4000, out Stock own);
        Check(own != null, "a load: (the company is listed)");
        if (own == null)
        {
            return;
        }
        RunTo(a, a.State.Day + 5);
        LSave save = LKeep(a, w);
        int end = a.State.Day + 12;
        a.Event(LoadKind(OwnAction.Proceeds), own.Id, 900);   // a business sold for 900,000
        a.Event(LoadKind(OwnAction.Audit), own.Id, ListingBook.CashOffBooks);
        RunTo(a, end);
        var wc = new OwnWorld(601);
        MarketEngine never = LLoad(save, wc);
        RunTo(never, end);
        var wl = new OwnWorld(601);
        MarketEngine loaded = LLoad(save, wl, a, w);
        Check(loaded.Held && loaded.Replaying, "a load: (the run left behind is ahead on the tape)");
        RunTo(loaded, end);
        Check(w.Count(MarketNewsKind.OwnAudit) == 1 && w.Purse.Money < wc.Purse.Money - 100000, "a load: (the run left behind shared a sale out and had its books found wanting: " + w.Purse.Money + " against " + wc.Purse.Money + ")");
        bool same = LSame(never, wc, loaded, wl, own.Id, out string said);
        Check(same && wl.Count(MarketNewsKind.OwnAudit) == 0, "a load: a business sold and an audit paid for in the run left behind are not booked again: the company is as if that run had never been (" + said + ")");
        // Sold in this run once the market is past what was played: its price is shared once.
        int others = (int)Math.Floor(900000.0 / loaded.State.Stock(own.Id).Shares * loaded.State.Stock(own.Id).Own.Others(loaded.State.Stock(own.Id)));
        long cash = wl.Purse.Money;
        loaded.Event(LoadKind(OwnAction.Proceeds), own.Id, 900);
        RunTo(loaded, MarketTrading.NextTradingDay(loaded.State.Day), MarketCatalogue.PhaseNone + 1);
        Check(Math.Abs(cash - wl.Purse.Money - others) <= 1, "a load: the same business sold again in this run is shared once (" + (cash - wl.Purse.Money) + " of " + others + ")");
    }

    // Sold after the close: the market hears it the next morning, and a save and a load come between.
    private static void LoadEvening()
    {
        var w = new OwnWorld(602);
        MarketEngine a = LListed(602, w, 4000, out Stock own);
        if (own == null)
        {
            Check(false, "a load: the company is listed for the evening's checks");
            return;
        }
        RunTo(a, TradingOnOrAfter(a.State.Day + 3));
        string quiet = MarketStore.Write(a.State);
        Check(a.State.Waiting.Count == 0 && quiet.IndexOf("~j:", StringComparison.Ordinal) < 0, "a load: a market with nothing waiting is written as before");
        LSave before = LKeep(a, w);
        a.Event(LoadKind(OwnAction.Proceeds), own.Id, 700);
        a.Event(LoadKind(OwnAction.Pay), own.Id, 2000);
        LSave save = LKeep(a, w);
        MarketState read = MarketStore.Read(save.Line, out _);
        Check(read.Waiting.Count == 2 && read.Waiting[0].Kind == LoadKind(OwnAction.Proceeds) && read.Waiting[0].A == own.Id && read.Waiting[0].B == 700 && MarketStore.Write(read) == save.Line,
            "a load: a sale and the founder's pay asked for after the close are in the save, and written again the same");
        Check(MarketStore.Write(a.State, true).IndexOf("~j:", StringComparison.Ordinal) < 0, "a load: and never in the city's line, which a host gives its guests");
        MarketState odd = MarketStore.Read(quiet + "~r:1|2;3|4", out _);
        Check(odd != null && MarketStore.Write(odd) == quiet, "a load: a part a version does not know is passed over, so the line goes back to an older one too");
        Check(MarketStore.Read(quiet + "~j:999|1|2;x;" + LoadKind(OwnAction.Proceeds) + "|5", out _).Waiting.Count == 0, "a load: an event nobody knows or half of one is not read");

        // Nothing was played after the save.
        int morning = MarketTrading.NextTradingDay(a.State.Day);
        var wl = new OwnWorld(602);
        MarketEngine loaded = LLoad(save, wl);
        RunTo(a, morning, MarketCatalogue.PhaseNone + 1);
        RunTo(loaded, morning, MarketCatalogue.PhaseNone + 1);
        Stock mine = loaded.State.Stock(own.Id);
        bool same = LSame(a, w, loaded, wl, own.Id, out string said);
        Check(same && wl.Purse.Money < save.Money - 100000 && mine.Own.PayBp == 2000, "a load: both are heard the next morning as without the load (" + said + ", pay " + mine.Own.PayBp + ")");

        // Another run went on from there, twelve days, before that save was loaded again.
        var wg = new OwnWorld(602);
        MarketEngine gone = LLoad(before, wg);
        int end = TradingOnOrAfter(a.State.Day + 12);
        RunTo(gone, end);
        var wn = new OwnWorld(602);
        MarketEngine late = LLoad(save, wn, gone, wg);
        RunTo(late, end);
        Check(wn.Purse.Money == wg.Purse.Money && late.State.Waiting.Count == 1 && late.State.Waiting[0].Books, "a load: with days played before ahead of it, a sale waits in the save for the first new moment ("
            + wn.Purse.Money + " and " + wg.Purse.Money + ", " + late.State.Waiting.Count + " waiting)");
        gone.Event(LoadKind(OwnAction.Proceeds), own.Id, 700);   // the same sale in the other run, at that moment
        RunTo(gone, end + 20);
        RunTo(late, end + 20);
        Check(LSame(gone, wg, late, wn, own.Id, out said) && late.State.Waiting.Count == 0, "a load: and is shared then, once (" + said + ")");
    }

    // What the founder asked for, with less cash at its moment than it costs.
    private static void LoadAsks()
    {
        var w = new OwnWorld(603);
        MarketEngine a = LListed(603, w, 4000, out Stock own);
        if (own == null)
        {
            Check(false, "a load: the company is listed for what its founder asks for");
            return;
        }
        int day = TradingOnOrAfter(a.State.Day + 1);
        while (ListingRules.Closed(own, day, LYear))
        {
            day = MarketTrading.NextTradingDay(day);
        }
        RunTo(a, day, MarketCatalogue.PhaseOpen + 3);
        int back = (int)Math.Min(own.Own.Others(own) / 20, MarketTrading.MostPerOrder(own));
        long shares = own.Shares;
        int phase = a.State.Phase;
        OwnQuote q = a.Quote(own, OwnAction.BuyBack, back);
        Check(q.Why == OwnWhy.None && q.Total > 1000, "a load: (a buy-back of " + back + " shares costs " + q.Total + ")");
        LSave plain = LKeep(a, w);
        a.Event(LoadKind(OwnAction.BuyBack), own.Id, back);
        LSave asked = LKeep(a, w);

        // The cash is spent before its moment.
        var wp = new OwnWorld(603);
        MarketEngine poor = LLoad(asked, wp);
        wp.Purse.Money = q.Total / 2;
        RunTo(poor, day, phase + 1);
        Stock p = poor.State.Stock(own.Id);
        var told = new List<MarketEvent>();
        poor.Tape.EventsAt(day, phase + 1, told);
        Check(p.Shares == shares && wp.Purse.Money == q.Total / 2 && wp.Count(MarketNewsKind.OwnRefused) == 1 && wp.Last(MarketNewsKind.OwnRefused).B == (int)OwnWhy.NoMoney && told.Count == 0,
            "a load: a buy-back the cash no longer reaches at its moment is told, not done, and is not on the tape (" + p.Shares + " of " + shares + " shares, cash " + wp.Purse.Money + ")");

        // It was done in the run left behind, with the cash that run had; this one has less.
        RunTo(a, day, phase + 1);
        Check(own.Shares == shares - back, "a load: (the run left behind bought them back)");
        RunTo(a, day + 8);
        var wl = new OwnWorld(603);
        MarketEngine loaded = LLoad(plain, wl, a, w);
        wl.Purse.Money = q.Total / 2;
        RunTo(loaded, day, phase + 1);
        Stock l = loaded.State.Stock(own.Id);
        Check(l.Shares == shares && wl.Purse.Money == q.Total / 2 && wl.Count(MarketNewsKind.OwnRefused) == 1 && wl.Last(MarketNewsKind.OwnRefused).B == (int)OwnWhy.NoMoney,
            "a load: one played again from the tape is refused the same way and never takes the cash under nothing (" + wl.Purse.Money + ")");
        var wr = new OwnWorld(603);
        MarketEngine rich = LLoad(asked, wr, a, w);
        RunTo(rich, day, phase + 1);
        Check(rich.State.Stock(own.Id).Shares == shares - back && wr.Count(MarketNewsKind.OwnRefused) == 0 && Math.Abs(asked.Money - wr.Purse.Money - q.Total) <= q.Total / 50 + 2,
            "a load: with the cash there it is done as it was, once, though it waited in the save too (" + (asked.Money - wr.Purse.Money) + ")");

        // Refused in the run left behind: the loaded one's is not on the tape, and its founder is told to ask again.
        RunTo(poor, day + 8);
        var wh = new OwnWorld(603);
        MarketEngine held = LLoad(asked, wh, poor, wp);
        RunTo(held, day, phase + 1);
        Check(held.State.Stock(own.Id).Shares == shares && held.State.Waiting.Count == 0 && wh.Count(MarketNewsKind.OwnRefused) == 1 && wh.Last(MarketNewsKind.OwnRefused).B == (int)OwnWhy.Held,
            "a load: something asked for that the days played before do not have is told, never lost without a word");
    }

    // Number 4: a sale makes the losses good first.
    private static void LoadReserve()
    {
        var w = new OwnWorld(604);
        MarketEngine m = LListed(604, w, 4000, out Stock own);
        if (own == null)
        {
            Check(false, "a load: the company is listed for the reserve's checks");
            return;
        }
        double each = 500000.0 / own.Shares;
        RunTo(m, MarketTrading.NextTradingDay(m.State.Day), MarketCatalogue.PhaseOpen + 3);   // past the open, which books the company's own days
        for (int i = 0; i < 3; i++)
        {
            double was = i == 0 ? -0.25 * each : i == 1 ? -3.0 * each : 0.5 * each;
            double part = i == 0 ? 0.75 * each : i == 1 ? 0.0 : each;   // what lifts the reserve above nothing
            own.Own.Rps = was;
            long cash = w.Purse.Money;
            double equity = own.Equity;
            m.Event(LoadKind(OwnAction.Proceeds), own.Id, 500);
            RunTo(m, m.State.Day, m.State.Phase + 1);
            Check(Math.Abs(own.Own.Rps - (was + each)) < 1e-9 && Math.Abs(cash - w.Purse.Money - Math.Floor(part * own.Own.Others(own))) <= 1 && Math.Abs(own.Equity - equity - 500000.0) < 1e-3,
                "a business sold with a reserve of " + was.ToString("F3") + " a share: the losses the founder's cash carried are made good first, and only what rises over nothing is paid ("
                + (cash - w.Purse.Money) + ")");
        }
    }

    // Another run of the business than the one left behind: the founder's cash is settled by this one's books.
    private static void LoadBooks()
    {
        var w = new OwnWorld(605);
        MarketEngine a = LListed(605, w, 4000, out Stock own);
        if (own == null)
        {
            Check(false, "a load: the company is listed for the books' checks");
            return;
        }
        RunTo(a, a.State.Day + 4);
        LSave save = LKeep(a, w);
        int end = a.State.Day + 40;
        RunTo(a, end);
        OwnWorld Other() => new OwnWorld(605) { Profit = -3000, RevenueOn = d => 20000 + d % 7 * 900, Debt = 650000, Standing = 35, Press = -200 };
        OwnWorld wc = Other(), wl = Other();
        MarketEngine never = LLoad(save, wc);
        RunTo(never, end);
        MarketEngine loaded = LLoad(save, wl, a, w);
        wl.City.RateBp += 400;   // the city of the replayed days is the tape's all the same
        wl.City.Crimes += 50;
        RunTo(loaded, end);
        bool same = LSame(never, wc, loaded, wl, own.Id, out string said);
        Check(same && wl.Purse.Money != w.Purse.Money, "a load: days played again settle the founder's cash by this run's books, to the unit as if no other run had been (" + said + "; the run left behind had " + w.Purse.Money + ")");
        Check(loaded.State.Env.RateBp == a.State.Env.RateBp && loaded.State.Env.Crimes == a.State.Env.Crimes && SamePrices(never.State, loaded.State, out string why) && why == null,
            "a load: and the city, and so every other company's price, stays the tape's");
        loaded.Tape.Env(end, out MarketEnv kept);
        never.Tape.Env(end, out MarketEnv wanted);
        Check(kept.OwnRev == wanted.OwnRev && kept.OwnProfit == wanted.OwnProfit && kept.OwnDebt == 650000 && kept.RateBp == a.State.Env.RateBp, "a load: the tape has the day with this run's books, for a host's guests and the next load");
        RunTo(loaded, end + 5);
        Check(loaded.State.Env.RateBp == wl.City.RateBp, "a load: past what was played the city is the game's again");
    }

    // Listed in this run, on days the run left behind played without it.
    private static void LoadListedSince()
    {
        int day = TradingOnOrAfter(200), end = TradingOnOrAfter(235);
        var without = new OwnWorld(606) { Company = false };
        MarketState s = MarketSetup.Open(606, day, 0, LYear, without.Env(day), 606, null, null, null);
        s.Me = LMe;
        without.State = () => s;
        var gone = new MarketEngine(s, new MarketTape(606), without);
        RunTo(gone, end);
        var wc = new OwnWorld(606);
        MarketEngine never = LMarket(606, day, wc, 3000);
        RunTo(never, end);
        var wl = new OwnWorld(606) { Secrets = without.Secrets };
        MarketEngine fresh = LMarket(606, day, wl, 3000);
        var loaded = new MarketEngine(fresh.State, MarketTape.Read(606, gone.Tape.Whole()), wl);
        loaded.HoldAfterLoad();
        RunTo(loaded, end);
        Stock mine = loaded.MineListed();
        Check(mine != null && mine.Own.RevQ > 0, "a load: a company that comes to the market on days played before without it has its books");
        Check(mine != null && LSame(never, wc, loaded, wl, mine.Id, out string said), "a load: and is worth what it would be had those days never been played");
    }

    // Every column of the player's companies, and no other, is taken from another look at the day.
    private static void LoadOwnColumns()
    {
        object was = MarketEnv.Quiet(), now = MarketEnv.Quiet();
        FieldInfo[] fields = typeof(MarketEnv).GetFields(BindingFlags.Public | BindingFlags.Instance);
        int own = 0;
        for (int i = 0; i < fields.Length; i++)
        {
            Type t = fields[i].FieldType;
            object value = t == typeof(int) ? 1 + i : t == typeof(long) ? (object)(1000L + i) : t == typeof(int[]) ? new[] { i, 2, 3 } : t == typeof(long[]) ? (object)new[] { 10L + i, 2L, 3L } : null;
            Check(value != null, "a load: (the day's column " + fields[i].Name + " is of a kind this check knows)");
            if (value != null)
            {
                fields[i].SetValue(now, fields[i].Name == "Firms" ? 3 : value);
            }
            own += Own(fields[i]) ? 1 : 0;
        }
        var before = new object[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            before[i] = fields[i].GetValue(was);
        }
        var day = (MarketEnv)was;
        bool differed = day.TakeOwn((MarketEnv)now), again = day.TakeOwn((MarketEnv)now);
        object after = day;
        string wrong = null;
        for (int i = 0; i < fields.Length; i++)
        {
            object has = fields[i].GetValue(after);
            if (!Equals(has, Own(fields[i]) ? fields[i].GetValue(now) : before[i]))
            {
                wrong = fields[i].Name;
            }
        }
        Check(own >= 15 && wrong == null && differed && !again, "a load: the day takes every column of the player's companies from this run's books and leaves the city's (" + own + " columns" + (wrong != null ? ", not " + wrong : "") + ")");
        var other = (MarketEnv)now;
        other.FirmProfit = new[] { 10L, 2L, 999L };
        Check(day.TakeOwn(other) && day.FirmProfit[2] == 999L, "a load: a firm's figure alone makes a day different");

        bool Own(FieldInfo f) => f.Name.StartsWith("Own", StringComparison.Ordinal) || f.Name.StartsWith("Firm", StringComparison.Ordinal);
    }

    // A host that loaded an older save plays days again with other books, and a guest follows it.
    private static void LoadSession()
    {
        var w = new OwnWorld(607);
        MarketEngine gone = LListed(607, w, 3000, out Stock own);
        if (own == null)
        {
            Check(false, "a load: the host's company is listed");
            return;
        }
        RunTo(gone, gone.State.Day + 4);
        LSave save = LKeep(gone, w);
        int from = gone.State.Day, end = from + 24;
        RunTo(gone, end);
        var hostWorld = new OwnWorld(607) { Profit = -2500, Revenue = 21000, Debt = 500000 };
        MarketEngine host = LLoad(save, hostWorld, gone, w);
        host.Tape.TakePending();
        var guestWorld = new OwnWorld(608) { Company = false };
        MarketState alone = MarketSetup.Open(608, from, 0, LYear, guestWorld.Env(from), 608, null, null, null);
        alone.Me = LGuest;
        var checks = new List<long>();
        string snapshot = MarketShare.Write(host.State, host.Tape);
        MarketState adopted = MarketShare.Adopt(alone, snapshot, checks, null, out MarketTape tape, out long frontier);
        Check(adopted != null && frontier == host.State.Now && host.Tape.Frontier > frontier, "a load: a guest of a host that plays days again is given no moment its host has not come to");
        MarketTape copy = MarketTape.Read(gone.Tape.Id, gone.Tape.Whole());
        MarketState back = MarketShare.Adopt(alone, snapshot, new List<long>(), copy, out MarketTape kept, out long _);
        Check(back != null && kept == copy && copy.Frontier == host.State.Now && new MarketEngine(back, copy, guestWorld).ReplayUntil == host.State.Now,
            "a load: nor is one that had followed the run its host left, whose copy of the tape goes further");
        if (adopted == null)
        {
            return;
        }
        guestWorld.State = () => adopted;
        adopted.Following = true;
        var guest = new MarketEngine(adopted, tape, guestWorld);
        guest.Follow(frontier);
        long checkedAt = 0;
        int met = 0, different = 0, ahead = 0;
        for (int day = from + 1; day <= end + 3; day++)
        {
            for (int phase = 0; phase <= MarketCatalogue.PhaseClose; phase += 9)
            {
                RunTo(host, day, phase);
                if (!host.Replaying)
                {
                    host.Tape.WriteFrontier();   // as the director does: only a moment past the furthest is told by the tape
                }
                string update = MarketShare.Changes(host.Tape.TakePending(), host.State, ref checkedAt);
                if (update == null)
                {
                    continue;
                }
                different += MarketShare.Follow(guest.Tape, update, checks, ref frontier) ? 0 : 1;
                ahead += frontier > host.State.Now ? 1 : 0;
                guest.Follow(frontier);
                int work = int.MaxValue;
                guest.RunTo(frontier, ref work);
                while (checks.Count >= 2 && checks[0] <= guest.State.Now)
                {
                    if (checks[0] == guest.State.Now)
                    {
                        met++;
                        different += MarketShare.Checksum(guest.State) == checks[1] ? 0 : 1;
                    }
                    checks.RemoveRange(0, 2);
                }
            }
        }
        Stock theirs = guest.State.Stock(own.Id);
        Check(met > 100 && different == 0 && ahead == 0, "a load: the guest plays the days with the books its host has now (" + met + " checks, " + different + " different, " + ahead + " ahead of the host)");
        Check(theirs != null && theirs.Own.Rps == host.State.Stock(own.Id).Own.Rps && SamePrices(host.State, guest.State, out _), "a load: and has the host's company to the last digit");
    }

    // A business sold just before its owner joins another player's city: their company is set aside, and the sale waits with it.
    private static void LoadGuest()
    {
        var hostWorld = new OwnWorld(609);
        MarketEngine host = LListed(609, hostWorld, 2500, out Stock hostCo);
        var w = new OwnWorld(610);
        MarketEngine mine = LListed(610, w, 4000, out Stock own);
        if (hostCo == null || own == null)
        {
            Check(false, "a load: both companies are listed for a guest's checks");
            return;
        }
        mine.State.Me = LGuest;
        own.Own.Owner = LGuest;
        mine.State.Listing.StockId = own.Id;
        mine.Event(LoadKind(OwnAction.Proceeds), own.Id, 600);
        mine.Event(MarketInputs.EventFire, 0, 0);
        MarketState adopted = MarketShare.Adopt(mine.State, MarketShare.Write(host.State, host.Tape), new List<long>(), null, out MarketTape tape, out long frontier);
        Check(adopted != null && adopted.Waiting.Count == 1 && adopted.Waiting[0].Books && adopted.Waiting[0].B == 600, "a load: a guest takes a sale of their own company that waits with them, and no news of their own city");
        if (adopted == null)
        {
            return;
        }
        w.State = () => adopted;
        adopted.Following = true;
        var follow = new MarketEngine(adopted, tape, w);
        int day = TradingOnOrAfter(host.State.Day + 3);
        RunTo(host, day, MarketCatalogue.PhaseOpen + 10);
        long checkedAt = 0, cash = w.Purse.Money;
        MarketShare.Follow(tape, MarketShare.Changes(host.Tape.TakePending(), host.State, ref checkedAt), new List<long>(), ref frontier);
        follow.Follow(frontier);
        int work = int.MaxValue;
        follow.RunTo(frontier, ref work);
        Check(follow.State.Now == host.State.Now && w.Purse.Money == cash && adopted.Waiting.Count == 1, "a load: it waits while they follow the host");
        adopted.Following = false;
        follow.Alone();
        Stock again = follow.MineListed();
        Check(again != null && again.Id != own.Id && hostCo.Id == own.Id, "a load: (their company is back, under another number: the host's has had theirs)");
        if (again == null)
        {
            return;
        }
        cash = w.Purse.Money;
        double part = Math.Floor(600000.0 / again.Shares * again.Own.Others(again));
        RunTo(follow, day, follow.State.Phase + 1);
        Check(Math.Abs(cash - w.Purse.Money - part) <= 1 && adopted.Waiting.Count == 0, "a load: and is shared once their company is back (" + (cash - w.Purse.Money) + " of " + part + ")");
    }
}
