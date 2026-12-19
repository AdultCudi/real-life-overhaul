using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Markets;

// Checks for a rival's listed holding that merges with a listed company of the city (Markets/Extras/MergerRules, run with --board-merger): which companies it may ask, one merger at
// a time, the holders' vote by its chance on real closes and on thousands of draws, every unit of worth, turnover, debt and cash before and after, the exact rest, how often a tycoon
// proposes, the price while the vote waits, the save, a load and a guest of a shared game, the news in every language and the sources.
internal static partial class Program
{
    private static readonly MethodInfo BoardVote = typeof(MarketEngine).GetMethod("MergerVote", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly MethodInfo BoardPrice = typeof(MarketEngine).GetMethod("LogFairNow", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly FieldInfo BoardSecret = typeof(MarketEngine).GetField("_secret", BindingFlags.NonPublic | BindingFlags.Instance);

    private static void BoardMarketChecks()
    {
        Check(BoardVote != null && BoardPrice != null && BoardSecret != null, "board market: the engine's vote, its pricing and its secret of the day are where these checks find them");
        if (BoardVote == null || BoardPrice == null || BoardSecret == null)
        {
            return;
        }
        BoardMarketJoinChecks();
        BoardMarketDrawChecks();
        BoardMarketCloseChecks();
        BoardMarketPriceChecks();
        BoardMarketProposeChecks();
        BoardMarketShareChecks();
        BoardMarketWords();
        BoardMarketSources();
    }

    private static int BoardHoldingId(int nth) => MarketCatalogue.All.Where(d => d.Holding).Select(d => d.Id).ElementAt(nth);

    // A market some days old with the first tycoon's holding on it for two months, its tycoon worth so much.
    private static MarketEngine BoardMarket(ulong seed, long worth, out MarketWorld world, out Stock holding)
    {
        MarketEngine m = StockxMarket(seed, 1000000, out world, 10);
        m.ListHolding(BoardHoldingId(0), worth);
        holding = m.State.Stock(BoardHoldingId(0));
        holding.ListedDay = m.State.Day - 60;
        return m;
    }

    private static Stock BoardTarget(MarketEngine m, Stock holding, int nth = 0) => m.State.Stocks.Where(k => MergerRules.CanJoin(m.State, holding, k)).Skip(nth).FirstOrDefault();

    private static ulong BoardDraw(int i) => MarketRandom.Mix64(0x52B0A2DUL + (ulong)i * 0x9E3779B97F4A7C15UL);

    // ---------------------------------------------------------------- which companies a holding may ask, and one at a time

    private static void BoardMarketJoinChecks()
    {
        // a tycoon starts at 40 to 90 million and follows the player's worth: at every size there is somebody to ask, a rival's bank or lab at the least
        var counts = new List<string>();
        bool enough = true, small = true;
        foreach (long worth in new[] { 40000000L, 90000000L, 250000000L, 500000000L, 1000000000L, 3000000000L })
        {
            MarketEngine sized = BoardMarket(5200, worth, out MarketWorld _, out Stock by);
            int can = sized.State.Stocks.Count(k => MergerRules.CanJoin(sized.State, by, k));
            sized.ListStartup(RivalMarket.Arm("Luthor Labs", 1, worth, 1000), out FirmWhy _);
            int more = sized.State.Stocks.Count(k => MergerRules.CanJoin(sized.State, by, k));
            counts.Add(worth / 1000000 + "m: " + can);
            small &= more == can + 1;
            enough &= can >= (worth >= 1000000000L ? 15 : worth >= 500000000L ? 6 : worth >= 250000000L ? 2 : 0);
        }
        Check(enough, "board market: a holding has companies of the city it may merge with once its tycoon is worth a few hundred million, and more the richer they are (" + string.Join(", ", counts) + ")");
        Check(small, "board market: ...and at any fortune another tycoon's listed bank or lab is small enough to ask");

        MarketEngine m = BoardMarket(5201, 1000000000L, out MarketWorld world, out Stock x);
        MarketState st = m.State;
        Stock s = BoardTarget(m, x);
        bool within = st.Stocks.Where(k => MergerRules.CanJoin(st, x, k)).All(k => k.MarketValue <= x.MarketValue * ExtrasCatalogue.MergerMostBp / 10000.0 && k.Own == null && !k.Def.Holding
                                                                                  && !BuilderMarket.OwnRow(k.Id) && k.Listed && k.BidCents <= 0 && k.SplitDay <= 0 && MergerRules.Carries(x, k));
        Stock large = st.Stocks.FirstOrDefault(k => k.Listed && k.Own == null && !k.Def.Holding && k.BidCents <= 0 && k.SplitDay <= 0
                                                    && k.MarketValue > x.MarketValue * ExtrasCatalogue.MergerMostBp / 10000.0);
        Check(s != null && within && large != null && !MergerRules.CanJoin(st, x, large), "board market: only a listed company of the city worth at most " + ExtrasCatalogue.MergerMostBp / 100
            + "% of the holding may be asked");
        double owed = x.Debt;
        x.Debt = x.Rev * x.Margin / x.DebtRate * 0.6;   // the interest on it alone is more than half of what the holding earns
        bool deep = MergerRules.Carries(x, s);
        x.Debt = owed;
        Check(!deep && MergerRules.Carries(x, s), "board market: ...and only one whose price the two together can carry as debt: their profit covers the interest twice over");
        s.Own = new OwnListing { Owner = 5, Founder = 1 };
        bool own = MergerRules.CanJoin(st, x, s);
        s.Own = null;
        s.SplitDay = st.Day + 4;
        bool split = MergerRules.CanJoin(st, x, s);
        s.SplitDay = 0;
        s.BidCents = 100;
        bool bid = MergerRules.CanJoin(st, x, s);
        s.BidCents = 0;
        Check(!own && !split && !bid && MergerRules.CanJoin(st, x, s), "board market: a player's company, one with a split to come and one with a bid on it are never asked");
        m.ListHolding(BoardHoldingId(1), 20000000L);
        Stock other = st.Stock(BoardHoldingId(1));
        Check(other.MarketValue < x.MarketValue * 0.1 && !MergerRules.CanJoin(st, x, other) && !MergerRules.CanJoin(st, large, s) && !MergerRules.CanJoin(st, null, s) && !MergerRules.CanJoin(st, x, x),
            "board market: another tycoon's holding is not asked, however small, and only a holding asks");

        // it stands as a bid by the holding, over the close by the premium, and the holding has one at a time
        double mid = s.Mid;
        Check(m.MergerBy(s.Id, x.Id, 1500) && s.BidCents == (int)Math.Round(mid * 1.15 * 100.0) && s.BidderId == x.Id && s.BidDay == st.Day && s.BidEndDay == MarketTrading.MarketDays(st.Day, ExtrasCatalogue.MergerNoticeDays)
              && MergerRules.IsMerger(st, s) && MergerRules.IsMergerOf(s) && MergerRules.Pending(st, x.Id),
            "board market: a merger agreed stands as the holding's offer 15% over the company's price, with the vote " + ExtrasCatalogue.MergerNoticeDays + " market days on");
        Check(world.Heard.Count(n => n.Kind == MarketNewsKind.Bid && n.Stock == s.Id && n.A == s.BidCents && n.B == s.BidEndDay && n.C == x.Id) == 1, "board market: ...and it is one line of the market's news");
        Stock second = BoardTarget(m, x);
        Check(second != null && second != s && !m.MergerBy(second.Id, x.Id, 1500) && second.BidCents == 0 && !m.MergerBy(s.Id, x.Id, 1500) && !MergerRules.Rested(st, x.Id, st.Day + 5000),
            "board market: while its vote waits the holding is refused a second merger, with the same company or another");
        s.BidCents = 0;
        st.Following = true;
        bool following = m.MergerBy(second.Id, x.Id, 1500);
        st.Following = false;
        Check(!following && m.MergerBy(second.Id, x.Id, 1500), "board market: no merger is proposed on a market that follows another player's, and one is once the first has fallen");
    }

    // ---------------------------------------------------------------- the holders' vote, and what it moves

    private static void BoardMarketDrawChecks()
    {
        MarketEngine m = BoardMarket(5202, 1000000000L, out MarketWorld _, out Stock holding);
        Stock first = BoardTarget(m, holding, 2);
        m.MergerBy(first.Id, holding.Id, 1500);
        int day = first.BidEndDay, id = first.Id, by = holding.Id;
        m.State.Positions.Add(new Position { StockId = id, Shares = 200, Cost = 1000 });
        string line = MarketStore.Write(m.State);
        int runs = 600, yes = 0, wrong = 0, kept = 0, badWorth = 0, badBooks = 0, badCash = 0, under = 0, loose = 0;
        long chances = 0;
        string told = null;
        var r = new Random(5202);
        for (int i = 0; i < runs; i++)
        {
            MarketState st = MarketStore.Read(line, out int _);
            var w = new MarketWorld(52020UL + (ulong)i);
            w.Purse.Money = 0;
            var e = new MarketEngine(st, new MarketTape(st.Id), w);
            Stock s = st.Stock(id), x = st.Stock(by);
            // the offer anywhere from well under what the books give the company to well over it, the holding's price anywhere beside its own worth
            s.BidCents = Math.Max(1, (int)Math.Round(MergerRules.Worth(st, s) / s.Shares * (0.6 + r.NextDouble()) * 100.0));
            x.Mis += r.NextDouble() * 0.4 - 0.2;
            x.Last = x.MidCents;
            ulong secret = BoardDraw(i);
            BoardSecret.SetValue(e, secret);
            int chance = MergerRules.Chance(st, s, x, out int _), cents = s.BidCents;
            bool want = MarketRandom.Unit(secret, MarketRandom.Takeover, id, 2) * 1000.0 < chance;
            double worthX = x.Shares * x.Mid, worthS = MergerRules.Worth(st, s), paid = MergerRules.Paid(s);
            double rev = x.Rev + s.Rev, profit = x.Rev * x.Margin + s.Rev * s.Margin, debt = x.Debt + s.Debt, revX = x.Rev, debtX = x.Debt;
            long shares = x.Shares;
            bool left = (bool)BoardVote.Invoke(e, new object[] { s, day });
            chances += chance;
            yes += left ? 1 : 0;
            wrong += left != want || left != !s.Listed ? 1 : 0;
            kept += MergerRules.VotedDay(x) == day && s.BidCents == 0 ? 1 : 0;
            if (!left)
            {
                badWorth += Math.Abs(x.Shares * x.Mid - worthX) > 1e-9 * worthX || x.Rev != revX || x.Debt != debtX || x.Shares != shares ? 1 : 0;   // a no moves nothing of the holding's
                badCash += w.Purse.Money != 0 ? 1 : 0;
                continue;
            }
            // what both companies' holders had, against what they have: the holding's worth after, and the cash the company's holders were paid
            double before = worthX + worthS, after = x.Shares * x.Mid + s.Shares * (s.GoneCents / 100.0), tolerance = Math.Abs(paid - worthS) * 0.0051 / Math.Min(x.Mid, worthX / x.Shares) + 1.0;
            if (Math.Abs(after - before) > tolerance)
            {
                badWorth++;
                told = told ?? "the two had " + before.ToString("N0") + " and have " + after.ToString("N0") + " (paid " + paid.ToString("N0") + " for a worth of " + worthS.ToString("N0") + ")";
            }
            under += paid < worthS ? 1 : 0;
            loose += paid < worthS && Math.Abs(worthX + paid - before) > tolerance ? 1 : 0;   // with nothing given to the holding for it, as it was once
            badBooks += Math.Abs(x.Rev - rev) > 1e-9 * rev || Math.Abs(x.Rev * x.Margin - profit) > 1e-9 * rev || Math.Abs(x.Debt - debt - paid) > 1e-9 * (debt + paid) || x.Shares != shares ? 1 : 0;
            badCash += s.GoneCents != cents || s.Reason != GoneReason.TakenOver || s.GoneDay != day || w.Purse.Money != MarketTrading.Value(200, cents, false) || st.Held(id) != 0 ? 1 : 0;
        }
        Check(wrong == 0 && yes > 60 && yes < runs - 60, "board market: on " + runs + " draws the vote is the day's secret against its chance and nothing else (" + yes + " yes, " + wrong + " not as drawn)");
        double mean = chances / 1000.0 / runs, seen = yes / (double)runs;
        Check(Math.Abs(mean - seen) < 0.05, "board market: the holders say yes as often as their chances say (" + seen.ToString("0.000") + " against " + mean.ToString("0.000") + ")");
        Check(kept == runs, "board market: the day of the vote, yes or no, is kept on the holding, and the offer is gone");
        Check(badWorth == 0 && yes > 0, "board market: over " + yes + " mergers the worth of the two companies' holders before is their worth after, the cash paid counted, whether the company was paid for over "
            + "its worth or under it (" + under + " under); a no moves nothing (" + (told ?? "all add up") + ")");
        Check(under > 20 && loose == under, "board market: ...and worth would be lost in every merger made under the company's worth if the holding were given nothing for it (made to fail once, " + loose + " of " + under + ")");
        Check(badBooks == 0, "board market: the holding takes on the company's turnover, its profit and its debt, with what was paid as debt of its own, and no new shares");
        Check(badCash == 0, "board market: every holder is paid the price offered for each share, the player among them, to the unit; a no pays nobody");

        // the rule alone, over thousands of figures
        bool adds = true, bounds = true;
        for (int i = 0; i < 20000; i++)
        {
            double h = 1e6 + r.NextDouble() * 1e10, c = h * r.NextDouble() * 0.5 * (0.6 + r.NextDouble() * 0.8), p = c * (0.6 + r.NextDouble() * 0.9), ease = MergerRules.Ease(h, c, p);
            adds &= Math.Abs(h * (1.0 - ease) + p - (h + c)) <= 1e-9 * (h + c + p);
            bounds &= Math.Abs(MergerRules.Ease(r.NextDouble() * 1e6, r.NextDouble() * 1e12, r.NextDouble() * 1e12)) <= MergerRules.EaseMost;
        }
        Check(adds && bounds, "board market: over 20,000 random pairs the holding's worth after and the cash paid are the two worths before, and figures that cannot be never move it by more than its guard");
    }

    // On the market's own closes: the notice runs its days, the vote is drawn from that day's secret, and both companies go on.
    private static void BoardMarketCloseChecks()
    {
        int made = 0, refused = 0, bad = 0, rests = 0, kept = 0, seen = 0;
        double strain = 0.0, step = 0.0;
        string told = null;
        for (int i = 0; i < 36; i++)
        {
            MarketEngine m = BoardMarket(5300UL + (ulong)i, 600000000L + i * 20000000L, out MarketWorld world, out Stock x);
            MarketState st = m.State;
            Stock s = BoardTarget(m, x, i % 5) ?? BoardTarget(m, x);
            if (s == null || !m.MergerBy(s.Id, x.Id, MergerRules.PremiumBp(st, i % 3, i)))
            {
                continue;
            }
            seen++;
            int day = s.BidEndDay, cents = s.BidCents;
            RunTo(m, day, MarketCatalogue.PhaseClose - 1);
            bool waits = s.Listed && s.BidCents == cents && MergerRules.VotedDay(x) == 0;
            double near = s.Mid;
            double worthBy = x.Shares * x.Mid;
            RunTo(m, day);
            m.Tape.Secret(day, out ulong secret);
            double draw = MarketRandom.Unit(secret, MarketRandom.Takeover, s.Id, 2) * 1000.0;
            MarketNews done = world.Heard.LastOrDefault(n => n.Kind == MarketNewsKind.BidDone && n.Stock == s.Id), fell = world.Heard.LastOrDefault(n => n.Kind == MarketNewsKind.BidFailed && n.Stock == s.Id);
            bool ok = waits && MergerRules.VotedDay(x) == day && !MergerRules.Pending(st, x.Id);
            if (s.Listed)
            {
                refused++;
                ok &= fell.Day == day && fell.C == x.Id && fell.B >= HoldingCatalogue.ChanceLeast && draw >= fell.B && fell.A >= 0 && fell.A <= 4 && done.Stock == 0;
                RunTo(m, TradingOnOrAfter(day + 1), MarketCatalogue.PhaseOpen + 3);
                ok &= s.Listed && s.BidCents == 0 && s.Mid > 0.0;
            }
            else
            {
                made++;
                strain = Math.Max(strain, x.Distress);
                step = Math.Max(step, Math.Abs(x.Shares * x.Mid / worthBy - 1.0));
                ok &= done.Day == day && done.C == x.Id && done.A == cents && s.GoneCents == cents && draw < HoldingCatalogue.ChanceMost && fell.Stock == 0;
                RunTo(m, TradingOnOrAfter(day + 1), MarketCatalogue.PhaseOpen + 3);
                ok &= x.Listed && x.Mid > 0.0 && !double.IsNaN(x.Mid) && st.Stock(s.Id) != null && !st.Stock(s.Id).Listed;
            }
            rests += MergerRules.Rested(st, x.Id, day + ExtrasCatalogue.MergerRestDays - 1) || !MergerRules.Rested(st, x.Id, day + ExtrasCatalogue.MergerRestDays) ? 1 : 0;
            MarketState back = MarketStore.Read(MarketStore.Write(st), out int _);
            kept += back != null && MergerRules.VotedDay(back.Stock(x.Id)) == day && !MergerRules.Rested(back, x.Id, day + ExtrasCatalogue.MergerRestDays - 1)
                    && MergerRules.Rested(back, x.Id, day + ExtrasCatalogue.MergerRestDays) ? 1 : 0;
            if (!ok)
            {
                bad++;
                told = told ?? "market " + i + ": " + (waits ? "voted" : "not waiting") + ", day " + day + ", draw " + draw.ToString("0") + ", " + (s.Listed ? "refused at " + fell.B : "made") + ", mid " + near.ToString("0.00");
            }
        }
        Check(bad == 0 && seen >= 30, "board market: on " + seen + " markets the offer stands through its notice, the vote is held at that day's close by its secret, and both companies trade on after it ("
            + (told ?? made + " made, " + refused + " refused") + ")");
        Check(made > 0 && refused > 0, "board market: ...some are made and some refused");
        Check(strain < 0.1 && step < MergerRules.EaseMost, "board market: no holding is brought near failing by the debt of a merger it made, and its price moves by what it paid over or under the worth (strain at most "
            + strain.ToString("0.00") + ", the largest move of that day " + (step * 100.0).ToString("0") + "%)");
        Check(rests == 0, "board market: the holding rests exactly " + ExtrasCatalogue.MergerRestDays + " days from the vote, after a yes as after a no");
        Check(kept == seen, "board market: ...and the rest is the same after a save and a load");

        // the holding leaves before the vote (its tycoon is out of play): the offer falls and there is nothing to vote on
        MarketEngine g = BoardMarket(5390, 1000000000L, out MarketWorld gone, out Stock by);
        Stock left = BoardTarget(g, by);
        g.MergerBy(left.Id, by.Id, 1000);
        int end = left.BidEndDay;
        g.DelistHolding(by.Id);
        RunTo(g, end);
        Check(left.Listed && left.BidCents == 0 && gone.Heard.Any(n => n.Kind == MarketNewsKind.BidFailed && n.Stock == left.Id && n.C == 0), "board market: if the holding leaves the market first the offer falls, with no vote");
        g.ListHolding(by.Id, 1000000000L);
        Check(MergerRules.Rested(g.State, by.Id, g.State.Day), "board market: ...and a holding that comes back to the market starts with no rest of the old one's");
    }

    // ---------------------------------------------------------------- the price while the vote waits, and what the chance reads

    private static void BoardMarketPriceChecks()
    {
        MarketEngine m = BoardMarket(5203, 1000000000L, out MarketWorld _, out Stock x);
        MarketState st = m.State;
        bool priced = true, rises = true, flat = true;
        int moved = 0, asked = 0;
        for (int nth = 0; nth < 12; nth++)
        {
            Stock s = BoardTarget(m, x, nth);
            if (s == null)
            {
                break;
            }
            asked++;
            double fair = MarketValuation.Fair(s, st.Env) + MarketLife.Accrued(s, st.Day, 60);
            s.BidderId = x.Id;
            int was = -1;
            for (int bp = -2000; bp <= 6000; bp += 1000)
            {
                s.BidCents = (int)Math.Round(fair * (10000 + bp) / 10000.0 * 100.0);
                int chance = MergerRules.Chance(st, s, x, out int against);
                double said = Math.Exp((double)BoardPrice.Invoke(m, new object[] { s, st.Env, st.Day })), bid = s.BidCents / 100.0;
                priced &= Math.Abs(said - (bid - (1.0 - chance / 1000.0) * Math.Max(0.0, bid - fair))) < 1e-9 * bid;
                rises &= chance >= was && chance >= HoldingCatalogue.ChanceLeast && chance <= HoldingCatalogue.ChanceMost && against < (int)BoardWant.Control;
                was = chance;
                moved += chance > HoldingCatalogue.ChanceLeast && chance < HoldingCatalogue.ChanceMost ? 1 : 0;
            }
            // a bid of the market's own is priced as it always was, whoever makes it
            foreach (int bidder in new[] { 0, st.Stocks.First(k => k.Listed && !k.Def.Holding && k != s).Id })
            {
                s.BidderId = bidder;
                s.BidCents = (int)Math.Round(fair * 1.3 * 100.0);
                double said = (double)BoardPrice.Invoke(m, new object[] { s, st.Env, st.Day }), bid = s.BidCents / 100.0;
                flat &= said == Math.Log(Math.Max(0.01, bid - MarketCatalogue.TakeoverFailChance * Math.Max(0.0, bid - fair))) && s.BidFail == -1.0;
            }
            s.BidCents = 0;
            s.BidderId = 0;
            flat &= Math.Abs(Math.Exp((double)BoardPrice.Invoke(m, new object[] { s, st.Env, st.Day })) - fair) < 1e-9 * fair;
        }
        Check(asked >= 5 && priced, "board market: while the vote waits a company is priced at the offer less its own chance of a no times what would be lost, on " + asked + " companies");
        Check(rises && moved > asked, "board market: the more the holders are offered the likelier they say yes, between 5% and 95%, and only what a public holder weighs is named against it");
        Check(flat, "board market: a takeover bid of the market's own, and a company with none, are priced to the bit as before");

        // the chance answers the figures, and the news can name each of the four things a public holder weighs
        Stock t = BoardTarget(m, x, 1);
        t.BidderId = x.Id;
        t.BidCents = (int)Math.Round(MergerRules.Worth(st, t) / t.Shares * 1.15 * 100.0);
        int plain = MergerRules.Chance(st, t, x, out int _);
        double owed = x.Debt;
        x.Debt = owed + x.MarketValue * 3.0;
        int deep = MergerRules.Chance(st, t, x, out int _);
        x.Debt = owed;
        Check(deep < plain && MergerRules.Chance(st, t, x, out int _) == plain, "board market: holders asked into a holding deep in debt say yes less often, and the same figures always give the same chance (" + deep
            + " against " + plain + " thousandths)");
        t.BidCents = 0;
        t.BidderId = 0;
        var reasons = new SortedDictionary<int, int>();
        var all = new List<int>();
        for (int bp = -1000; bp <= ExtrasCatalogue.MergerPremiumMostBp; bp += 500)
        {
            foreach (Stock k in st.Stocks.Where(q => MergerRules.CanJoin(st, x, q)).ToList())
            {
                k.BidderId = x.Id;
                k.BidCents = (int)Math.Round(k.Mid * (10000 + bp) / 100.0);
                int chance = MergerRules.Chance(st, k, x, out int why);
                k.BidCents = 0;
                k.BidderId = 0;
                reasons[why] = reasons.TryGetValue(why, out int n) ? n + 1 : 1;
                if (bp >= ExtrasCatalogue.MergerPremiumLeastBp)
                {
                    all.Add(chance);
                }
            }
        }
        Check(new[] { (int)BoardWant.Value, (int)BoardWant.Profit, (int)BoardWant.Growth, (int)BoardWant.Debt }.All(reasons.ContainsKey) && reasons.Keys.All(k => k >= -1 && k < (int)BoardWant.Control),
            "board market: what they are paid, the profit, the growth and the debt each weigh most against some merger, and nothing else does (" + string.Join(", ", reasons.Select(p => p.Key + ": " + p.Value)) + ")");
        Check(all.Min() < 500 && all.Max() > 700 && all.Average() > 450 && all.Average() < 800, "board market: at the offers a holding makes the chance is open, neither sure nor hopeless (" + all.Min() + " to " + all.Max()
            + ", " + all.Average().ToString("0") + " on average)");
    }

    // ---------------------------------------------------------------- a tycoon's look

    private static void BoardMarketProposeChecks()
    {
        MarketEngine m = BoardMarket(5204, 1000000000L, out MarketWorld _, out Stock x);
        MarketState st = m.State;
        Stock a = BoardTarget(m, x), b = BoardTarget(m, x, 1), large = st.Stocks.FirstOrDefault(k => k.Listed && k.Own == null && !k.Def.Holding && !MergerRules.CanJoin(st, x, k) && k.BidCents <= 0);
        var book = new RivalBook();
        book.Stakes.Add(new RivalStake { Stock = a.Id, Shares = 1000, Cost = 1, Day = 40 });
        book.Stakes.Add(new RivalStake { Stock = b.Id, Shares = 1000, Cost = 1, Day = 30 });
        if (large != null)
        {
            book.Stakes.Add(new RivalStake { Stock = large.Id, Shares = 1000, Cost = 1, Day = 1 });
        }
        int asked = 0, looks = 0;
        bool longest = true, again = true;
        var steps = new SortedDictionary<int, int>();
        for (int t = 0; t < 3; t++)
        {
            for (int day = 200; day < 3200; day++)
            {
                looks++;
                int pick = MergerRules.Proposes(st, t, day, book, x), premium = MergerRules.PremiumBp(st, t, day);
                again &= pick == MergerRules.Proposes(st, t, day, book, x) && premium == MergerRules.PremiumBp(st, t, day);
                longest &= pick == 0 || pick == b.Id;
                asked += pick > 0 ? 1 : 0;
                steps[premium] = steps.TryGetValue(premium, out int n) ? n + 1 : 1;
            }
        }
        double rate = asked * 1000.0 / looks;
        Check(Math.Abs(rate - ExtrasCatalogue.MergerChance) < ExtrasCatalogue.MergerChance * 0.1, "board market: a tycoon proposes on about " + ExtrasCatalogue.MergerChance + " looks in a thousand (" + rate.ToString("0") + ")");
        Check(longest && again, "board market: ...to the company they have held a block of longest that the holding may merge with, and the same on the same day");
        int kinds = (ExtrasCatalogue.MergerPremiumMostBp - ExtrasCatalogue.MergerPremiumLeastBp) / ExtrasCatalogue.MergerPremiumStepBp + 1;
        Check(steps.Count == kinds && steps.Keys.First() == ExtrasCatalogue.MergerPremiumLeastBp && steps.Keys.Last() == ExtrasCatalogue.MergerPremiumMostBp
              && steps.Values.All(n => Math.Abs(n - looks / (double)kinds) < looks / (double)kinds * 0.15),
            "board market: the offer is 5% to 30% over the price in steps of 5%, each as likely (" + string.Join(", ", steps.Select(p => p.Key / 100 + "%: " + p.Value)) + ")");
        // a block not held long enough counts for nothing: the pick is the one a tycoon with no block makes; from its day on it is that company
        var fresh = new RivalBook();
        fresh.Stakes.Add(new RivalStake { Stock = a.Id, Shares = 1000, Cost = 1, Day = 1000 });
        var none = new RivalBook();
        bool early = true, due = true, can = true;
        var drawn = new HashSet<int>();
        int proposals = 0;
        Stock young = BoardTarget(m, x, 3);
        int listedDay = young.ListedDay;
        for (int day = 1000; day < 4000; day++)
        {
            young.ListedDay = day - ExtrasCatalogue.MergerHeldDays + 1;
            int mine = MergerRules.Proposes(st, 0, day, fresh, x), open = MergerRules.Proposes(st, 0, day, none, x);
            early &= day - 1000 >= ExtrasCatalogue.MergerHeldDays || mine == open;
            due &= day - 1000 < ExtrasCatalogue.MergerHeldDays || mine == (open > 0 ? a.Id : 0);
            can &= open == 0 || (open != young.Id && MergerRules.CanJoin(st, x, st.Stock(open)));
            proposals += open > 0 ? 1 : 0;
            if (open > 0)
            {
                drawn.Add(open);
            }
        }
        young.ListedDay = listedDay;
        Check(early && due, "board market: a block counts once they have held it " + ExtrasCatalogue.MergerHeldDays + " days");
        Check(can && drawn.Count >= 10 && Math.Abs(proposals / 3000.0 - ExtrasCatalogue.MergerChance / 1000.0) < 0.02, "board market: a tycoon with no such block proposes as often, to one drawn from the companies the holding "
            + "may merge with that have traded " + ExtrasCatalogue.MergerHeldDays + " days (" + drawn.Count + " of them over " + proposals + " proposals), never to a newer one");
        // resting, waiting and off the market
        int firstDay = Enumerable.Range(200, 3000).First(d => MergerRules.Proposes(st, 0, d, book, x) > 0);
        x.BidEndDay = firstDay - ExtrasCatalogue.MergerRestDays + 1;
        bool rest = MergerRules.Proposes(st, 0, firstDay, book, x) == 0;
        x.BidEndDay = firstDay - ExtrasCatalogue.MergerRestDays;
        bool over = MergerRules.Proposes(st, 0, firstDay, book, x) == b.Id;
        x.BidEndDay = 0;
        m.MergerBy(a.Id, x.Id, 1000);
        bool waits = MergerRules.Proposes(st, 0, firstDay, book, x) == 0;
        Check(rest && over && waits, "board market: a holding at rest proposes nothing until its rest is over, and nothing while a vote of its own waits");
        m.DelistHolding(x.Id);
        Check(MergerRules.Proposes(st, 0, firstDay, book, x) == 0 && MergerRules.Proposes(st, 0, firstDay, book, null) == 0, "board market: a holding off the market proposes nothing");
    }

    // ---------------------------------------------------------------- a load, and a guest of a shared game

    private static void BoardMarketShareChecks()
    {
        int same = 0, outcome = 0, runs = 0, yes = 0;
        for (int i = 0; i < 8; i++)
        {
            MarketEngine host = BoardMarket(5400UL + (ulong)i, 1000000000L, out MarketWorld _, out Stock x);
            Stock s = BoardTarget(host, x, i);
            if (s == null || !host.MergerBy(s.Id, x.Id, 1000 + i * 250))
            {
                continue;
            }
            runs++;
            int from = host.State.Day, end = TradingOnOrAfter(s.BidEndDay + 1);
            string saved = MarketStore.Write(host.State), sent = MarketShare.Write(host.State, host.Tape);
            // a guest is given the market whole at this moment
            MarketEngine alone = StockxMarket(9400UL + (ulong)i, 1000000, out MarketWorld _, 10);
            MarketState adopted = MarketShare.Adopt(alone.State, sent, new List<long>(), null, out MarketTape tape, out long frontier);
            var guest = new MarketEngine(adopted, tape, new MarketWorld(77));
            adopted.Following = true;
            guest.Follow(frontier);
            RunTo(host, end, MarketCatalogue.PhaseOpen + 2);
            MarketShare.Follow(guest.Tape, host.Tape.From(from), new List<long>(), ref frontier);
            guest.Follow(frontier);
            RunTo(guest, end, MarketCatalogue.PhaseOpen + 2);
            // a load of the save made when the merger was agreed: the tape plays the same days again
            MarketState loaded = MarketStore.Read(saved, out int _);
            var replay = new MarketEngine(loaded, host.Tape, new MarketWorld(78));
            RunTo(replay, end, MarketCatalogue.PhaseOpen + 2);
            Stock hs = host.State.Stock(s.Id), gs = guest.State.Stock(s.Id), rs = replay.State.Stock(s.Id);
            yes += hs.Listed ? 0 : 1;
            outcome += hs.Status == gs.Status && hs.Status == rs.Status && hs.GoneCents == gs.GoneCents && hs.GoneCents == rs.GoneCents
                       && MergerRules.VotedDay(host.State.Stock(x.Id)) == MergerRules.VotedDay(guest.State.Stock(x.Id)) && MergerRules.VotedDay(host.State.Stock(x.Id)) == MergerRules.VotedDay(replay.State.Stock(x.Id)) ? 1 : 0;
            same += MarketShare.Checksum(host.State) == MarketShare.Checksum(guest.State) && MarketShare.Checksum(host.State) == MarketShare.Checksum(replay.State) ? 1 : 0;
        }
        Check(runs >= 6 && outcome == runs, "board market: the host, a guest who joined while the vote waited and a load of the save from then hold the same vote (" + runs + " markets, " + yes + " made)");
        Check(same == runs, "board market: ...and every company's price is the same on all three the day after (" + same + " of " + runs + ")");
    }

    // ---------------------------------------------------------------- the words

    private static void BoardMarketWords()
    {
        MarketEngine m = BoardMarket(5205, 1000000000L, out MarketWorld _, out Stock x);
        MarketState st = m.State;
        Stock s = BoardTarget(m, x);
        m.MergerBy(s.Id, x.Id, 1000);
        var lines = new List<KeyValuePair<string, string[]>>();
        Action<MarketNews> say = n => lines.Add(new KeyValuePair<string, string[]>(MergerNews.Key(n, st, c => (c / 100.0).ToString("0.00"), out string[] data), data));
        var open = new MarketNews { Day = st.Day, Kind = MarketNewsKind.Bid, Stock = s.Id, A = s.BidCents, B = s.BidEndDay, C = x.Id };
        int chance = MergerRules.Chance(st, s, x, out int _);
        say(open);
        bool shown = lines[0].Key == "reallife_mkt_news_merger" && Array.IndexOf(lines[0].Value, "chance") >= 0 && lines[0].Value[Array.IndexOf(lines[0].Value, "chance") + 1] == (chance / 10).ToString();
        s.BidCents = 0;
        say(open);
        say(new MarketNews { Day = st.Day, Kind = MarketNewsKind.BidDone, Stock = s.Id, A = 1234, C = x.Id });
        for (int against = 0; against <= 4; against++)
        {
            say(new MarketNews { Day = st.Day, Kind = MarketNewsKind.BidFailed, Stock = s.Id, A = against, B = 431, C = x.Id });
        }
        string[] keys =
        {
            "reallife_mkt_news_merger", "reallife_mkt_news_merger_was", "reallife_mkt_news_merged", "reallife_mkt_news_merger_refused", "reallife_mkt_news_merger_refused_value",
            "reallife_mkt_news_merger_refused_profit", "reallife_mkt_news_merger_refused_growth", "reallife_mkt_news_merger_refused_debt"
        };
        Check(shown && lines.Select(p => p.Key).SequenceEqual(keys), "board market: an agreed merger, one already voted on, one made and one refused for each reason are lines of their own, the open one with its chance ("
            + string.Join(", ", lines.Select(p => p.Key.Replace("reallife_mkt_news_", string.Empty))) + ")");
        say(new MarketNews { Day = st.Day, Kind = MarketNewsKind.Bid, Stock = s.Id, A = 100, B = 9, C = 0 });
        say(new MarketNews { Day = st.Day, Kind = MarketNewsKind.BidDone, Stock = s.Id, A = 100 });
        say(new MarketNews { Day = st.Day, Kind = MarketNewsKind.BidFailed, Stock = s.Id });
        say(new MarketNews { Day = st.Day, Kind = MarketNewsKind.Bid, Stock = s.Id, A = 100, B = 9, C = st.Stocks.First(k => k.Listed && !k.Def.Holding && k != s).Id });
        say(new MarketNews { Day = st.Day, Kind = MarketNewsKind.Split, Stock = s.Id, A = 2, B = 9, C = x.Id });
        Check(lines.Skip(keys.Length).All(p => p.Key.Length == 0 && p.Value == null), "board market: a takeover that is no holding's merger, and every other news, keeps the line it had");
        string longestName = MarketCatalogue.All.Where(d => !d.Holding).Select(d => d.Name).OrderByDescending(n => n.Length).First(),
            longestHolding = MarketCatalogue.All.Where(d => d.Holding).Select(d => d.Name).OrderByDescending(n => n.Length).First();
        string worst = null, unfilled = null, absent = null;
        int most = 0;
        string[] written = { "en", "pt", "zh-cn" };   // these have every new text with the feature; the other languages get theirs at the release and read the English until then
        foreach (string lang in ModLanguages.All)
        {
            bool must = written.Contains(lang);
            Dictionary<string, string> words = LoadWords(System.IO.Path.Combine(DesignLocales, lang + ".json"));
            for (int i = 0; i < keys.Length; i++)
            {
                if (words == null || !words.TryGetValue(keys[i], out string text) || text.Length == 0)
                {
                    absent = absent ?? (must || words == null ? lang + " " + keys[i] : null);
                    continue;
                }
                for (int k = 0; k + 1 < lines[i].Value.Length; k += 2)
                {
                    string value = lines[i].Value[k] == "name" ? longestName : lines[i].Value[k] == "bidder" ? longestHolding : lines[i].Value[k] == "price" ? "$12,345.67" : lines[i].Value[k + 1];
                    text = text.Replace("{" + lines[i].Value[k] + "}", value);
                }
                unfilled = unfilled ?? (text.IndexOf('{') >= 0 ? lang + " " + keys[i] : null);
                if (text.Length > most)
                {
                    most = text.Length;
                    worst = lang + " " + keys[i];
                }
            }
            absent = absent ?? (!must || (words != null && words.ContainsKey("reallife_mkt_status_merger")) ? null : lang + " reallife_mkt_status_merger");
        }
        Check(absent == null && unfilled == null, "board market: every line is there in English, Portuguese and Chinese, with every name filled in each language that has it (" + (absent ?? unfilled ?? "all") + ")");
        Check(most <= 240, "board market: with the longest names on the market no line is over a notice's 240 characters (" + most + ", " + worst + ")");
    }

    // ---------------------------------------------------------------- the sources that carry it

    private static void BoardMarketSources()
    {
        string engine = ModSource(@"Markets\Extras\MarketEngine.Extras.cs"), bank = ModSource(@"Markets\Extras\MarketDirector.ExtrasBank.cs"), close = ModSource(@"Markets\MarketEngine.Close.cs"),
            rules = ModSource(@"Markets\Extras\MergerRules.cs"), life = ModSource(@"Markets\MarketLife.cs");
        Check(CountOf(close, "LogFairNow(") == 1 && CountOf(ModSource(@"Markets\MarketEngine.Session.cs"), "LogFairNow(") == 1 && CountOf(ModSource(@"Markets\MarketEngine.cs"), "LogFairNow(") == 1
              && life.Contains("s.BidFail >= 0.0 ? s.BidFail : MarketCatalogue.TakeoverFailChance"),
            "board market (sources): the open, a company's own news and the bank rate's move price a standing merger by its chance");
        Check(bank.Contains("string merger = listed ? RivalProposes(s, t, day, book, holderStock, false) : string.Empty;") && bank.Contains("if (changed)") && CountOf(bank, "Changes();") >= 4,
            "board market (sources): a tycoon proposes on their own look at the market alone, and a change is told to the guests of a shared game");
        Check(!rules.Contains("new Random") && !rules.Contains("UnityEngine") && !engine.Contains("DateTime") && rules.Contains("BoardRules.Verdict("),
            "board market (sources): the holders answer by the boards' own rules, with nothing unseeded");
        string news = ModSource(@"Markets\MarketDirector.News.cs"), text = ModSource(@"Markets\MarketText.cs");
        Check(MemberText(text, "public static string NewsKey(in MarketNews n, MarketState s, out string[] data)").Contains("MergerNews.Key(n, s, PriceWord, out data)"),
            "board market (sources): the market's words, the City Ledger and the notices take a merger's lines from the one place");
        Check(news.Contains("MergerRules.IsMerger(s, k)") && news.Contains("MarketText.NewsKey(news, s, out string[] mergerData)") && news.Contains("MarketText.NewsKey(news, s, out string[] refusedData)"),
            "board market (sources): a holder or a watcher of the company is told by the market's own sentence");
    }
}
