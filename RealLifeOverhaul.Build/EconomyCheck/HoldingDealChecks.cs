using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Tech;

// Checks for the holding company's acquisitions (stage B, run with --holding): a rival business's price by the game's own and by growth, a startup's price by the city's own rule, the
// buy-out's cap table and its money, folding a startup into a firm, the startup held and its dividend, the paper (one slot, its quote, its drift, the target gone, signing once, the
// race), the joining (kept apart or merged straight in by the merger rules), the save, the sources and the texts.
internal static partial class Program
{
    private static void HoldingDealAll()
    {
        HoldingBusinessPriceChecks();
        HoldingStartupPriceChecks();
        HoldingTakeOverChecks();
        HoldingHeldChecks();
        HoldingPurchaseDraftChecks();
        HoldingJoinChecks();
        HoldingDealSaveChecks();
        HoldingDealSourceChecks();
        HoldingDealTextChecks();
        HoldingDealTimingChecks();
        HoldingMendAll();   // what the review of the holding company mended (HoldingMendChecks.cs)
    }

    // ------------------------------------------------------------------------------------------------- check 8: the prices

    private static void HoldingBusinessPriceChecks()
    {
        Check(HoldingRules.BusinessPrice(100000, 0, 0) == 100000 && HoldingRules.GrowthMille(0) == 1000, "holding prices: a business with no growth costs exactly the game's own takeover price");
        Check(HoldingRules.GrowthMille(2000) == 1250 && HoldingRules.BusinessPrice(100000, 2000, 0) == 125000, "holding prices: growth of 20% a week puts a quarter on the price");
        Check(HoldingRules.GrowthMille(-10000) == HoldingCatalogue.GrowthLeast && HoldingRules.BusinessPrice(100000, -10000, 0) == 90000 && HoldingRules.GrowthMille(-800) == 900 && HoldingRules.GrowthMille(-801) == 900,
            "holding prices: a business that is falling is cheaper, never under nine tenths of the game's price");
        Check(HoldingRules.GrowthMille(100000) == HoldingCatalogue.GrowthMost && HoldingRules.BusinessPrice(100000, 100000, 0) == 130000 && HoldingRules.GrowthMille(2400) == 1300 && HoldingRules.GrowthMille(2401) == 1300,
            "holding prices: a business that is racing away costs at most thirteen tenths of the game's price");
        bool monotone = true;
        long prev = -1;
        for (int bp = -12000; bp <= 120000; bp += 37)
        {
            long price = HoldingRules.BusinessPrice(77777, bp, 0);
            monotone &= price >= prev && price >= 77777 * 9 / 10 && price <= 77777 * 13 / 10;
            prev = price;
        }
        prev = -1;
        for (long takeover = 0; takeover <= 5000000; takeover += 4999)
        {
            long price = HoldingRules.BusinessPrice(takeover, 1500, 0);
            monotone &= price >= prev;
            prev = price;
        }
        Check(monotone, "holding prices: a business's price rises with its takeover price and with its growth, and stays between nine and thirteen tenths of the game's");
        Check(HoldingRules.BusinessPrice(-5, 0, 0) == 0 && HoldingRules.BusinessPrice(0, 5000, 0) == 0, "holding prices: a business with no price in the game costs nothing, never less");
        Check(HoldingRules.GrowthBp(1200, 1000) == 2000 && HoldingRules.GrowthBp(800, 1000) == -2000 && HoldingRules.GrowthBp(1000, 1000) == 0 && HoldingRules.GrowthBp(500, 0) == 0 && HoldingRules.GrowthBp(0, 1000) == -10000
              && HoldingRules.GrowthBp(100000000, 1) == 100000, "holding prices: growth is this week against last in basis points, 0 with nothing before it, never under -100% or over 1,000%");
        long end = 300000000000L;
        long big = HoldingRules.BusinessPrice(end, 100000, 0);
        PurchaseQuote q = HoldingRules.Quote(big, true, end, 5000);
        Check(big == end * 13 / 10 && q.Total == q.Base + q.Fee + q.Merge && q.Total > 0 && q.Merge > 0, "holding prices: a business at the end game's scale is priced without overflow");
        Check(HoldingRules.DealFee(100000) == 1500 && HoldingRules.DealFee(0) == 0 && HoldingRules.DealFee(-9) == 0 && HoldingRules.DealFee(333) == 4, "holding prices: the advisers' fee is one and a half per cent of the price");
        PurchaseQuote apart = HoldingRules.Quote(80000, false, 0, PriceRules.Start);
        PurchaseQuote straight = HoldingRules.Quote(80000, true, 120000, PriceRules.Start);
        Check(apart.Merge == 0 && apart.Integration == 0 && apart.Total == 80000 + 1200 && straight.Merge == HoldingRules.MergeFee(120000, 80000, PriceRules.Start) && straight.Integration == HoldingRules.IntegrationTotal(120000, 80000)
              && straight.Total == 80000 + 1200 + straight.Merge && straight.Daily == HoldingRules.IntegrationDaily(straight.Integration),
            "holding prices: a business kept apart costs its price and the fee, one merged straight in the merger fee as well and the integration of any merger");
    }

    private static Startup HoldingStartupOf(int stage, long mrr, long post, long cash)
    {
        var s = new Startup { Id = 7, Name = "Brightline", Stage = stage, State = (int)StartupState.Running, Mrr = mrr, Post = post, Cash = cash, Burn = 4000, Quality = 600, Sector = 0 };
        s.Holders.Add(new Holder { Kind = (int)HolderKind.Founders, Shares = 6000000 });
        s.Holders.Add(new Holder { Kind = (int)HolderKind.Vc, Who = 1, Shares = 3000000, Invested = 30000000, Preference = 30000000, Round = stage });
        s.Holders.Add(new Holder { Kind = (int)HolderKind.Angel, Shares = 1000000, Invested = 4000000, Round = 0 });
        return s;
    }

    private static void HoldingStartupPriceChecks()
    {
        bool same = true, atLeast = true;
        for (int m = VentureCatalogue.AcquireMultipleLeast; m <= VentureCatalogue.AcquireMultipleMost; m++)
        {
            foreach (long mrr in new long[] { 0, 1, 90000, 2500000, 1000000000000L })
            {
                foreach (long post in new long[] { 0, 5000000, 400000000, 10000000000000L })
                {
                    long price = VentureRules.AcquirePrice(mrr, post, m);
                    same &= price == Math.Max(mrr * 12 * m, post / 2);
                    atLeast &= price >= mrr * 12 * 3 && price >= post / 2;
                }
            }
        }
        Check(same && atLeast, "holding prices: a startup costs a multiple of a year's revenue, 3 to 9 times, and never under half its last valuation, as the city's own buyers pay");
        Startup s = HoldingStartupOf((int)RoundStage.SeriesA, 2000000, 300000000, 12000000);
        Check(VentureRules.BuyPrice(s, 8) == VentureRules.AcquirePrice(2000000, 300000000, 8) + 12000000 && VentureRules.BuyPrice(s, 8) == Math.Max(2000000L * 96, 150000000L) + 12000000,
            "holding prices: the player pays the city's price and the cash the startup holds");
        Startup broke = HoldingStartupOf(1, 0, 0, -500);
        Check(VentureRules.BuyPrice(broke, 9) == 0, "holding prices: a startup with no revenue, no valuation and a debt costs nothing, never less");
        bool ranged = true, early = true, raise = true, failed = true;
        for (int stage = 0; stage < (int)RoundStage.Count; stage++)
        {
            for (int fail = 0; fail < 4; fail++)
            {
                int plain = VentureRules.HeldMultiple(stage, false, fail), raising = VentureRules.HeldMultiple(stage, true, fail);
                ranged &= plain >= VentureCatalogue.AcquireMultipleLeast && plain <= VentureCatalogue.AcquireMultipleMost && raising >= plain && raising <= VentureCatalogue.AcquireMultipleMost;
                failed &= fail == 0 || plain <= VentureRules.HeldMultiple(stage, false, 0);
                raise &= raising - plain >= 0 && raising - plain <= 1;
                early &= stage == 0 || VentureRules.HeldMultiple(stage, false, 0) <= VentureRules.HeldMultiple(stage - 1, false, 0);
            }
        }
        Check(ranged && early && raise && failed && VentureRules.HeldMultiple((int)RoundStage.Seed, false, 0) == 9 && VentureRules.HeldMultiple((int)RoundStage.SeriesA, false, 0) == 8
              && VentureRules.HeldMultiple((int)RoundStage.SeriesB, false, 0) == 6 && VentureRules.HeldMultiple((int)RoundStage.Growth, false, 0) == 4 && VentureRules.HeldMultiple((int)RoundStage.SeriesA, true, 1) == 7,
            "holding prices: an early startup is read as growing fastest, a raise under way adds one and a failed raise takes two off, always 3 to 9");
        Startup huge = HoldingStartupOf((int)RoundStage.Growth, 1000000000000L, 10000000000000L, 1000000000000L);
        long hugePrice = VentureRules.BuyPrice(huge, 9);
        long[] pay = VentureRules.Waterfall(huge.Holders, hugePrice);
        long paid = 0;
        foreach (long p in pay)
        {
            paid += p;
        }
        Check(hugePrice == 1000000000000L * 12 * 9 + 1000000000000L && paid == hugePrice, "holding prices: a startup at the end game's scale is priced and paid out without overflow");
        string reactions = ModSource(@"Tech\Rivals\RivalryRules.Reactions.cs"), rules = ModSource(@"Tech\Venture\VentureRules.cs");
        Check(reactions.Contains("VentureRules.AcquirePrice(") && rules.Contains("AcquirePrice(s.Mrr, s.Post,") && !reactions.Contains("s.Mrr * 12 * TechRandom") && !rules.Contains("s.Mrr * 12 * TechRandom"),
            "holding prices: the city's buyers and the player's price come from the one function, no second copy of the formula");
        Check(HoldingCatalogue.BoughtKeepMille == VentureCatalogue.BoughtKeep && HoldingCatalogue.HeldMost == 12, "holding prices: the share of customers that comes over is the tech sector's own number");
    }

    private static void HoldingTakeOverChecks()
    {
        Startup s = HoldingStartupOf((int)RoundStage.SeriesA, 2000000, 300000000, 12000000);
        long price = VentureRules.BuyPrice(s, 8);
        long shares = s.Total;
        var bought = new List<Holder>();
        bool done = VentureRules.TakeOver(s, price, bought, out long back);
        long sum = 0, own = 0;
        foreach (Holder h in bought)
        {
            sum += h.Paid;
            own += h.Players ? h.Paid : 0;
        }
        Check(done && bought.Count == 3 && sum == price && back == own && back > 0, "holding buy-out: every holder is paid by the waterfall, to the full price, and the player's own angel line is paid back");
        Check(s.Holders.Count == 1 && s.Holders[0].Kind == (int)HolderKind.Player && s.Holders[0].Shares == shares && s.Holders[0].Invested == price - back && VentureRules.HeldWhole(s) && s.Total == shares,
            "holding buy-out: what is left is one line of the player's with every share, put in for the price less what came back");
        Check(s.State == (int)StartupState.Running && s.Alive && s.Ask == null, "holding buy-out: the startup runs on as it was");
        Check(VentureRules.PlayerValue(s, out int mille, out long invested) == s.Post && mille == 1000 && invested == price - back, "holding buy-out: the startup is the player's whole, valued at its last round");
        Startup dead = HoldingStartupOf(2, 1000, 1000, 0);
        dead.State = (int)StartupState.Acquired;
        Startup alive = HoldingStartupOf(2, 1000, 1000, 0);
        Check(!VentureRules.TakeOver(dead, 5000, null, out long none) && dead.Holders.Count == 3 && none == 0 && !VentureRules.TakeOver(alive, 0, null, out _) && alive.Holders.Count == 3 && !VentureRules.TakeOver(null, 5, null, out _),
            "holding buy-out: a startup that is gone, a price of nothing and no startup change nothing");
        Startup raced = HoldingStartupOf((int)RoundStage.SeriesB, 5000000, 900000000, 0);
        var file = new VentureFile { Seed = 3 };
        file.Startups.Add(raced);
        VentureRules.Sell(file, raced, VentureRules.AcquirePrice(raced.Mrr, raced.Post, 6), VentureRules.NoteAcquired, null);
        Check(!raced.Alive && !VentureRules.TakeOver(raced, 1000000, null, out _) && raced.State == (int)StartupState.Acquired, "holding buy-out: a startup a listed company bought is gone, and the paper for it cannot be signed");
        Startup fold = HoldingStartupOf((int)RoundStage.Seed, 900000, 80000000, 3000000);
        long[] paid = VentureRules.MergeIn(file, fold, 200000000, 100000, out long moved);
        Check(paid.Length == 3 && fold.State == (int)StartupState.Acquired && !fold.Alive && moved == 60000 && fold.Holders[2].Paid > 0, "holding buy-out: folded into a firm the startup closes, every line is paid and 60% of its customers come over");
        Check(VentureRules.KeepCustomers(0) == 0 && VentureRules.KeepCustomers(1) == 0 && VentureRules.KeepCustomers(-5) == 0 && VentureRules.KeepCustomers(1000) == 600 && VentureRules.KeepCustomers(7) == 4
              && VentureRules.KeepCustomers(long.MaxValue / 2000) == long.MaxValue / 2000 * 600 / 1000, "holding buy-out: none, one and many customers come over by the share, rounded down");
        Check(VentureRules.MergeIn(file, raced, 1000, 50, out long again).Length == 0 && again == 30, "holding buy-out: a startup that is gone cannot be folded in again");
    }

    private static void HoldingHeldChecks()
    {
        Startup s = HoldingStartupOf((int)RoundStage.SeriesA, 2000000, 300000000, 12000000);
        VentureRules.TakeOver(s, VentureRules.BuyPrice(s, 8), null, out _);
        s.Cash = 100;
        s.Burn = 900000;
        long mrr = s.Mrr;
        bool steady = true, grows = true, never = true;
        for (int day = 1; day <= 400; day++)
        {
            long before = s.Mrr;
            VentureRules.HeldDay(s, day / 90 % 4, 1000 + day % 300);
            grows &= s.Mrr >= before;
            steady &= s.State == (int)StartupState.Running && s.Ask == null && s.Cash >= 0 && VentureRules.HeldWhole(s);
            never &= s.Alive && s.FailedRaises == 0;
        }
        Check(steady && never && grows && s.Mrr > mrr, "holding held: for four hundred days the startup grows, stays running with no ask, holds no debt and keeps one line of the player's");
        Startup a = HoldingStartupOf(3, 800000, 100000000, 0), b = HoldingStartupOf(3, 800000, 100000000, 0);
        VentureRules.TakeOver(a, 5000000, null, out _);
        VentureRules.TakeOver(b, 5000000, null, out _);
        for (int day = 1; day <= 60; day++)
        {
            VentureRules.HeldDay(a, 1, 1100);
            VentureRules.HeldDay(b, 1, 1100);
        }
        Check(a.Mrr == b.Mrr && a.Cash == b.Cash && a.Carry == b.Carry, "holding held: two startups held alike grow alike, nothing in a day is a roll");
        Startup gone = HoldingStartupOf(3, 800000, 100000000, 0);
        gone.State = (int)StartupState.Failed;
        long was = gone.Mrr;
        VentureRules.HeldDay(gone, 1, 1000);
        VentureRules.HeldDay(null, 1, 1000);
        Check(gone.Mrr == was && !VentureRules.HeldWhole(null) && !VentureRules.HeldWhole(HoldingStartupOf(1, 1, 1, 1)), "holding held: a startup that is gone is left alone, and only one line of the player's is held whole");
        RivalryBridges.Held = null;
        Check(!RivalryBridges.HeldNow(7), "holding held: with no group nothing is held");
        RivalryBridges.Held = id => id == 7;
        Check(RivalryBridges.HeldNow(7) && !RivalryBridges.HeldNow(8), "holding held: the startup the group holds is held, another is not");
        RivalryBridges.Held = id => throw new InvalidOperationException("a fault");
        Check(!RivalryBridges.HeldNow(7), "holding held: a fault in the group reads as not held");
        RivalryBridges.Reset();
        Check(!RivalryBridges.HeldNow(7), "holding held: the group's hook is let go with the rest");
        Check(HoldingRules.HeldDividend(26000) == 6500 && HoldingRules.HeldDividend(0) == 0 && HoldingRules.HeldDividend(-4) == 0 && HoldingRules.HeldDividend(3) == 0 && HoldingRules.HeldDividend(4) == 1,
            "holding held: the dividend is 25% of a month's revenue, rounded down, never under nothing");
        var f = new HoldingFile();
        HeldStartup h = HoldingRules.Hold(f, 7, "Brightline", 330000, 200);
        Check(h != null && f.Held.Count == 1 && h.LastDividend == 200 && !HoldingRules.DividendDue(h, 229) && HoldingRules.DividendDue(h, 230) && HoldingRules.DividendIn(h, 200) == 30 && HoldingRules.DividendIn(h, 230) == 0
              && HoldingRules.DividendIn(h, 400) == 0, "holding held: the first dividend is due thirty days on, not before");
        Check(HoldingRules.Hold(f, 7, "Brightline", 1, 201) == null && HoldingRules.Hold(f, 0, "x", 1, 201) == null && HoldingRules.Hold(null, 3, "x", 1, 201) == null && f.Held.Count == 1,
            "holding held: a startup is held once, and one with no id is no startup");
        for (int id = 100; id < 100 + HoldingCatalogue.HeldMost + 3; id++)
        {
            HoldingRules.Hold(f, id, "S" + id, 1000, 210);
        }
        Check(f.Held.Count == HoldingCatalogue.HeldMost && HoldingRules.HeldOf(f, 7) != null && HoldingRules.HeldOf(f, 9999) == null && HoldingRules.Release(f, 7) && !HoldingRules.Release(f, 7) && f.Held.Count == HoldingCatalogue.HeldMost - 1,
            "holding held: a group holds at most twelve startups, and lets one go once");
    }

    // ------------------------------------------------------------------------------------------------- check 9: the paper

    private static void HoldingPurchaseDraftChecks()
    {
        HoldingFile f = HoldingGroup(3);
        HoldingRules.PutDraft(f, (int)DraftKind.BuyBusiness, "Bay~4", "Bayside Bagels, bought from Harlow Foods", 150220, 100, 0, 0);
        f.Draft.Seller = "rival_a";
        f.Draft.Business = "Bayside Bagels";
        HoldingDraft d = f.Draft;
        Check(d.Kind == DraftKind.BuyBusiness && d.Price == 150220 && d.QuoteDay == 100 && d.Expires == 114 && d.Target == "Bay~4" && HoldingRules.QuoteLeft(d, 100) == 14 && HoldingRules.QuoteLeft(d, 115) == -1,
            "holding deals: a purchase's paper names what is bought and its price, and its quote stands fourteen days");
        long cash = 400000;
        Check(HoldingRules.CanSign(f, 150220, cash, true, true, 114, false) == Refuse.None && HoldingRules.CanSign(f, 150220, cash, true, true, 115, false) == Refuse.Lapsed,
            "holding deals: a purchase can be signed on the fourteenth day and not on the fifteenth");
        Check(HoldingRules.CanSign(f, 165243, cash, true, true, 105, false) == Refuse.PriceMoved && HoldingRules.CanSign(f, 165242, cash, true, true, 105, false) == Refuse.None && HoldingRules.CanSign(f, 165200, cash, true, true, 105, false) == Refuse.None
              && HoldingRules.CanSign(f, 135198, cash, true, true, 105, false) == Refuse.None && HoldingRules.CanSign(f, 135197, cash, true, true, 105, false) == Refuse.PriceMoved,
            "holding deals: a price that has moved a tenth up or down stands, and a coin more needs a new quote, which is made at the desk");
        Check(HoldingRules.CanSign(f, 150220, cash, true, false, 105, false) == Refuse.Gone && HoldingRules.CanSign(f, 150220, 150219, true, true, 105, false) == Refuse.NoCash
              && HoldingRules.CanSign(f, 150220, cash, true, true, 105, true) == Refuse.InSession, "holding deals: a business or startup that is gone, a coin short of the cash and a shared game each refuse the paper");
        f.Strained = true;
        Check(HoldingRules.CanSign(f, 150220, cash, true, true, 105, false) == Refuse.Strained, "holding deals: a group that is strained signs no purchase");
        f.Strained = false;
        f.State = GroupState.Unseated;
        Check(HoldingRules.CanSign(f, 150220, cash, true, true, 105, false) == Refuse.NotSeated, "holding deals: a group with no seat signs no purchase");
        f.State = GroupState.Seated;
        HoldingRules.PutDraft(f, (int)DraftKind.BuyStartup, string.Empty, "Brightline, founded by Mara Quill", 334950, 102, 0, 4);
        f.Draft.StartupId = 7;
        Check(f.Draft.Kind == DraftKind.BuyStartup && f.Draft.Price == 334950 && f.Draft.Seller.Length == 0 && f.Draft.Business.Length == 0 && f.Draft.B == 4 && f.Draft.StartupId == 7 && f.Draft.Expires == 116,
            "holding deals: the tray holds one paper, and a new one starts clean");
        HoldingRules.Discard(f.Draft);
        Check(!f.Draft.Any && HoldingRules.CanSign(f, 334950, cash, true, true, 103, false) == Refuse.NoDraft && f.Draft.Seller.Length == 0 && f.Draft.StartupId == 0,
            "holding deals: once signed the paper is gone and a second press signs nothing");
        MergeWhy m;
        Check(HoldingRules.PurchaseCheck(f, DraftKind.BuyBusiness, false, 0, 120, false, out m) == PurchaseWhy.Ok && HoldingRules.PurchaseCheck(f, DraftKind.BuyBusiness, false, 0, 120, true, out m) == PurchaseWhy.InSession
              && HoldingRules.PurchaseCheck(null, DraftKind.BuyBusiness, false, 0, 120, false, out m) == PurchaseWhy.NotSeated, "holding deals: a seated group alone in its game may buy a business");
        f.Strained = true;
        Check(HoldingRules.PurchaseCheck(f, DraftKind.BuyStartup, false, 0, 120, false, out m) == PurchaseWhy.Strained, "holding deals: a strained group buys no startup");
        f.Strained = false;
        HoldingFile full = HoldingGroup(HoldingCatalogue.SubsMost);
        Check(HoldingRules.PurchaseCheck(full, DraftKind.BuyBusiness, false, 0, 120, false, out m) == PurchaseWhy.Full && HoldingRules.PurchaseCheck(full, DraftKind.BuyStartup, false, 0, 120, false, out m) == PurchaseWhy.Ok,
            "holding deals: a group with every place taken buys no business, but a startup needs none");
        HoldingFile heldFull = HoldingGroup(2);
        for (int id = 1; id <= HoldingCatalogue.HeldMost; id++)
        {
            HoldingRules.Hold(heldFull, id, "S", 1, 100);
        }
        Check(HoldingRules.PurchaseCheck(heldFull, DraftKind.BuyStartup, false, 0, 120, false, out m) == PurchaseWhy.HeldFull && HoldingRules.PurchaseCheck(heldFull, DraftKind.BuyStartup, true, 0, 120, false, out m) == PurchaseWhy.Ok,
            "holding deals: twelve startups held is the most, and a startup folded into a firm is not held");
    }

    private static void HoldingJoinChecks()
    {
        HoldingFile f = HoldingMerged(0, 2, 4);
        int a = f.Subs[0].Entity, b = f.Subs[1].Entity;
        Check(HoldingRules.MergeInCheck(f, a, 150, false) == MergeWhy.Ok && HoldingRules.PurchaseCheck(f, DraftKind.BuyBusiness, true, a, 150, false, out MergeWhy why) == PurchaseWhy.Ok && why == MergeWhy.Ok,
            "holding join: a business bought may be merged straight into a company that is not resting");
        f.Entity(a).LastMerge = 140;
        Check(HoldingRules.PurchaseCheck(f, DraftKind.BuyBusiness, true, a, 150, false, out why) == PurchaseWhy.Merge && why == MergeWhy.Rest && HoldingRules.PurchaseCheck(f, DraftKind.BuyBusiness, false, a, 150, false, out _) == PurchaseWhy.Ok
              && HoldingRules.MergeInCheck(f, a, 170, false) == MergeWhy.Ok, "holding join: a company that merged lately takes nothing in until its rest is over, and the business may still be kept apart");
        f.Entity(a).LastMerge = 0;
        HoldingRules.Merge(f, a, b, 100, false, 10);
        f.Entity(a).LastMerge = 0;
        f.Entity(a).DemergeRest = 0;
        for (int i = 0; i < HoldingCatalogue.EntityMost - 2; i++)
        {
            HoldingRules.Register(f, "Extra~" + i, "Extra", 0, 100, 1000, HowCame.Own, true);
            HoldingRules.Merge(f, a, f.Sub("Extra~" + i).Entity, 100, false, 1);
        }
        f.Entity(a).LastMerge = 0;
        Check(f.MembersOf(a) == HoldingCatalogue.EntityMost && HoldingRules.MergeInCheck(f, a, 300, false) == MergeWhy.TooBig, "holding join: a company of four takes no fifth");
        HoldingFile g = HoldingMerged(0, 2);
        int ge = g.Subs[0].Entity;
        HoldingRules.Merge(g, ge, g.Subs[1].Entity, 100, false, 5);
        HoldingRules.Demerge(g, ge, 140);
        Check(HoldingRules.MergeInCheck(g, ge, 229, false) == MergeWhy.Rest && HoldingRules.MergeInCheck(g, ge, 230, false) == MergeWhy.Ok, "holding join: the quarter's rest after a demerger blocks buying into it, and ends on the ninetieth day");
        Check(HoldingRules.MergeInCheck(g, 999, 300, false) == MergeWhy.NoSuch && HoldingRules.MergeInCheck(g, ge, 300, true) == MergeWhy.InSession, "holding join: a company that is not there and a shared game take nothing in");
        HoldingFile h = HoldingMerged(0, 0);
        int company = h.Subs[0].Entity;
        PurchaseQuote q = HoldingRules.Quote(60000, true, 60000, PriceRules.Start);
        MergeDone done = HoldingRules.MergeIn(h, company, "Bay~4", "Bayside Bagels", 2, 150, 60000, false, q.Daily);
        HoldingSub bagels = h.Sub("Bay~4");
        Check(bagels != null && bagels.Came == HowCame.BoughtMerged && bagels.Entity == company && bagels.InPool && done.Members == 2 && done.Distance == 2 && done.Points == 6 && done.Daily == q.Daily && h.Companies() == 2,
            "holding join: a business merged straight in joins the company, pooled, with the clash of two steps of culture and the integration of any merger");
        HoldingEntity e = h.Entity(company);
        Check(e.LastMerge == 150 && e.ClashDistance == 2 && e.ClashUntil == 150 + HoldingCatalogue.ClashDays && e.IntegrationEnd == 150 + HoldingCatalogue.IntegrationDays && e.Members.Contains("Bay~4"),
            "holding join: the merged company starts its clash, its integration and its rest from the day of the signing");
        Check(HoldingRules.MergeIn(h, company, "Bay~4", "Bayside Bagels", 2, 151, 60000, false, 1).Members == 0 && h.Subs.Count == 3, "holding join: a business already held is not taken in twice");
        HoldingFile apartFile = HoldingMerged(0, 1);
        HoldingSub apart = HoldingRules.Register(apartFile, "Bay~5", "Bayside Bagels", 1, 150, 60000, HowCame.Bought, true);
        Check(apart != null && apart.Came == HowCame.Bought && apart.InPool && apartFile.Companies() == 3 && apartFile.Entity(apart.Entity).Members.Count == 1,
            "holding join: a business kept apart is a company of its own, pooled, that can be merged later");
        Check(HoldingRules.DistanceTo(apartFile, apartFile.Subs[0].Entity, 2) == 2 && HoldingRules.DistanceTo(apartFile, apartFile.Subs[0].Entity, 0) == 0 && HoldingRules.DistanceTo(apartFile, apartFile.Subs[0].Entity, 1) == 1
              && HoldingRules.DistanceTo(null, 1, 1) == 0 && HoldingRules.DistanceTo(h, 9999, 3) == 0,
            "holding join: the clash a purchase would have is the greatest distance to the company's businesses");
        HoldingBridges.Reset();
        Check(HoldingBridges.RivalList == null && HoldingBridges.RivalNow == null && HoldingBridges.RivalBuy == null && HoldingBridges.StartupList == null && HoldingBridges.StartupNow == null && HoldingBridges.StartupBuy == null
              && HoldingBridges.StartupFirms == null && HoldingBridges.HeldMonthly == null && HoldingBridges.Dividend == null && HoldingBridges.StartupBuyer == null,
            "holding join: with the group off or alone every bridge of the acquisitions is empty");
    }

    // ------------------------------------------------------------------------------------------------- the save

    private static void HoldingDealSaveChecks()
    {
        HoldingFile f = HoldingGroup(3);
        HoldingRules.PutDraft(f, (int)DraftKind.BuyBusiness, "Bay~4", "Bayside Bagels, bought from Harlow Foods", 165000, 100, 2, 0);
        f.Draft.Seller = "rival_a";
        f.Draft.Business = "Bayside Bagels";
        f.Draft.Straight = true;
        HoldingRules.Hold(f, 7, "Brightline", 289000, 120);
        f.Held[0].LastDividend = 150;
        f.Add(LogKind.Bought, 100, "Bayside Bagels", 148000, 2220);
        f.Add(LogKind.BoughtMerged, 101, "Bayside Bagels", 148000, 16999);
        f.Add(LogKind.StartupHeld, 120, "Brightline", 330000, 6500);
        f.Add(LogKind.StartupMerged, 121, "Lumen", 90000, 31000);
        f.Add(LogKind.Dividend, 150, "Brightline", 6500, 26000);
        f.Add(LogKind.DraftRaced, 151, "Lumen");
        f.Add(LogKind.HeldGone, 152, "Brightline");
        string line = HoldingStore.Write(f);
        HoldingFile back = HoldingStore.Read(line, out _);
        Check(back != null && HoldingStore.Write(back) == line && back.Draft.Seller == "rival_a" && back.Draft.Business == "Bayside Bagels" && back.Draft.Straight && back.Draft.A == 2 && back.Held.Count == 1 && back.Held[0].LastDividend == 150
              && back.Held[0].Paid == 289000, "holding deals save: a purchase on the paper, a startup held and its dividend day come back as they went in, written twice the same");
        Check(back.Log.Count == 7 && back.Log[0].Kind == LogKind.Bought && back.Log[6].Kind == LogKind.HeldGone && back.Log[4].B == 26000, "holding deals save: the new kinds of the log come back");
        string old = line.Replace("|rival_a|Bayside Bagels^", "^");
        HoldingFile older = HoldingStore.Read(old, out _);
        Check(older != null && older.Draft.Kind == DraftKind.BuyBusiness && older.Draft.Seller.Length == 0 && older.Draft.Business.Length == 0 && older.Draft.Price == 165000 && older.Held.Count == 1,
            "holding deals save: a paper from before them loads with no seller, as it was");
        string newer = line.Replace("^l:", "^l:140|99|From the future|1|2;");
        HoldingFile skipped = HoldingStore.Read(newer, out _);
        Check(skipped != null && skipped.Log.Count == back.Log.Count, "holding deals save: a log line of a kind this version does not know is skipped");
        HoldingFile torn = HoldingStore.Read(line.Replace("|289000|", "|-5|"), out _);
        Check(torn != null && torn.Held.Count == 1 && torn.Held[0].Paid == 0, "holding deals save: a negative price paid is nothing");
        Check(HoldingStore.Write(new HoldingFile()).Length > 0 && HoldingStore.Read(HoldingStore.Write(new HoldingFile()), out _) != null, "holding deals save: a group with no purchase in it writes and reads as before");
    }

    // ------------------------------------------------------------------------------------------------- the sources and the texts

    private static void HoldingDealSourceChecks()
    {
        string acquire = ModSource(@"Economy\Holding\HoldingDirector.Acquire.cs"), deals = ModSource(@"Economy\Holding\HoldingDirector.Deals.cs"), day = ModSource(@"Economy\Holding\HoldingDirector.Day.cs");
        string link = ModSource(@"Wiring\Wiring.HoldingDeals.cs"), tech = ModSource(@"Tech\TechDirector.Holding.cs"), venture = ModSource(@"Tech\TechDirector.Venture.cs");
        Check(acquire.Length > 0 && link.Length > 0 && tech.Length > 0, "holding deals source: the acquisitions' files are found");
        Check(!Regex.IsMatch(acquire + link + tech, @"\b(void|IEnumerator)\s+(Update|LateUpdate|FixedUpdate|OnGUI)\s*\("), "holding deals source: nothing of the acquisitions runs each frame");
        Check(acquire.Contains("private void RaceDay(int day)") && Regex.IsMatch(day, @"^\s*RaceDay\(day\);", RegexOptions.Multiline) && Regex.IsMatch(day, @"^\s*HeldDay\(day\);", RegexOptions.Multiline) && acquire.Contains("who = HoldingBridges.StartupBuyer"),
            "holding deals source: each day a paper whose target has gone is dropped with the buyer named, and the held startups pay");
        Check(deals.Contains("case DraftKind.BuyBusiness:") && deals.Contains("SignBuyBusiness(") && deals.Contains("SignBuyStartup(") && deals.Contains("PurchaseAllowed(f.Draft)"),
            "holding deals source: the desk signs both purchases and asks the rules again at the signing");
        Check(acquire.Contains("HoldingBridges.RivalBuy(d.Target, q.Base)") && link.Contains("ServicesGame.MayBuy(reg, (int)price)") && link.Contains("ServicesGame.Buy(reg, (int)price)"),
            "holding deals source: a rival's business is taken over by the game's own takeover, with its own checks and notice");
        Check(acquire.IndexOf("RivalBuy(d.Target", StringComparison.Ordinal) < acquire.IndexOf("HoldingGame.Take(q.Fee, HoldingGame.DealKey, r.Business", StringComparison.Ordinal),
            "holding deals source: the fee is taken only after the game's takeover went through, so a refusal costs nothing");
        Check(acquire.Contains("HoldingGame.Give(q.Base, HoldingGame.StartupKey") && acquire.IndexOf("HoldingGame.Take(q.Base, HoldingGame.StartupKey", StringComparison.Ordinal) < acquire.IndexOf("HoldingBridges.StartupBuy(", StringComparison.Ordinal),
            "holding deals source: a startup's price is taken first and given back if the buy-out cannot be done");
        Check(venture.Contains("RivalryBridges.HeldNow(") && venture.Contains("VentureRules.HeldDay(") && ModSource(@"Tech\Rivals\RivalryRules.Reactions.cs").Contains("RivalryBridges.HeldNow(s.Id)"),
            "holding deals source: the city neither sells a startup held nor lets its days fail it");
        Check(ModSource(@"Wiring\Wiring.HoldingDeals.cs").Contains("RivalryBridges.Held = HoldingDirector.IsHeld") && ModSource(@"Wiring\Wiring.HoldingLinks.cs").Contains("RivalryBridges.Held = null"),
            "holding deals source: the hook is connected and let go with the group");
        string terms = ModSource(@"Tech\TechDirector.SaleTerms.cs");
        Check(tech.Contains("PayDividend(name, money * 100)") && terms.Contains("PayDividend(name, cents);") && terms.Contains("WithholdDividend(cents, name);"),
            "holding deals source: a held startup's dividend is taxed as the dividend of a stake kept in a sale is, by the one method");
        string game = ModSource(@"Economy\Holding\HoldingGame.cs");
        Check(game.Contains("DealKey = \"reallife_transaction_holding_deal\"") && game.Contains("StartupKey = \"reallife_transaction_holding_startup\"") && game.Contains("bool deductible = true"),
            "holding deals source: the two new money lines have their keys, and a purchase of an asset is not marked deductible");
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(mod.Contains("reallife_hold_test_buy") && mod.Contains("reallife_hold_test_startup") && mod.Contains("reallife_hold_test_dividend"), "holding deals source: the three test tools of the acquisitions are in Options, Tests");
        Check(acquire.Contains("HoldingBridges.Dividend?.Invoke") && acquire.Contains("catch (Exception e)"), "holding deals source: a fault in the venture part never stops the group's day");
    }

    private static void HoldingDealTextChecks()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        Check(en != null, "holding deals texts: en.json is read");
        if (en == null)
        {
            return;
        }
        string[] need =
        {
            "reallife_transaction_holding_deal", "reallife_transaction_holding_deal_label", "reallife_transaction_holding_startup", "reallife_transaction_holding_startup_label",
            "reallife_hold_sign_buy", "reallife_hold_sign_buy_hall", "reallife_hold_sign_buy_merged", "reallife_hold_sign_buy_merged_hall", "reallife_hold_sign_startup_held", "reallife_hold_sign_startup_merged",
            "reallife_hold_sign_startup_merged_hall", "reallife_hold_note_raced_startup", "reallife_hold_note_raced_startup_unknown", "reallife_hold_note_raced_business", "reallife_hold_note_dividend",
            "reallife_hold_note_dividend_many", "reallife_hold_note_held_gone", "reallife_hold_join_set", "reallife_hold_buy_gone_business", "reallife_hold_buy_gone_startup"
        };
        bool all = true, length = true;
        foreach (string key in need)
        {
            all &= en.ContainsKey(key);
            length &= !en.ContainsKey(key) || en[key].Length <= 240;
        }
        Check(all && length, "holding deals texts: every notice of the acquisitions is a text of the mod and at most 240 characters");
        Check(en["reallife_transaction_holding_deal"].Contains("{name}") && en["reallife_transaction_holding_startup"].Contains("{name}"), "holding deals texts: the two money lines name the business or startup");
        string acquire = ModSource(@"Economy\Holding\HoldingDirector.Acquire.cs");
        bool filled = true;
        foreach (string key in new[] { "reallife_hold_sign_buy", "reallife_hold_sign_buy_hall", "reallife_hold_sign_buy_merged", "reallife_hold_sign_buy_merged_hall", "reallife_hold_sign_startup_held", "reallife_hold_sign_startup_merged", "reallife_hold_sign_startup_merged_hall" })
        {
            foreach (Match m in Regex.Matches(en[key], @"\{([a-z_]+)\}"))
            {
                filled &= acquire.Contains("\"" + m.Groups[1].Value + "\"");
            }
        }
        Check(filled, "holding deals texts: every name a signing notice uses is passed by the director");
        string guide = en["reallife_guide_economy_holding"];
        Check(guide.Contains("# Buying a business") && guide.Contains("{hold_deal_fee}") && guide.Contains("{hold_held_days}") && guide.Contains("{hold_keep}"),
            "holding deals texts: the Guide page explains buying a business and a startup, holding one and folding one in");
        string facts = ModSource(@"Economy\Holding\HoldingGuide.cs");
        bool facted = true;
        foreach (Match m in Regex.Matches(guide, @"\{(hold_[a-z_]+)\}"))
        {
            facted &= facts.Contains("\"" + m.Groups[1].Value + "\"");
        }
        Check(facted, "holding deals texts: every fact the Guide's acquisitions name is filled by the guide facts");
        Check(HoldingView.LogKeys.Length == (int)LogKind.Count, "holding deals texts: every kind of the log has its line");
        bool logs = true;
        foreach (string key in HoldingView.LogKeys)
        {
            logs &= en.ContainsKey(key);
        }
        Check(logs, "holding deals texts: every line of the log is a text of the mod");
    }

    private static void HoldingDealTimingChecks()
    {
        var sw = Stopwatch.StartNew();
        long sum = HoldingPriceLoop(200000);
        sw.Stop();
        Check(sum > 0 && sw.ElapsedMilliseconds < 500, "holding deals: two hundred thousand business prices with their quotes take under half a second (" + sw.ElapsedMilliseconds + " ms)");
        Startup s = HoldingStartupOf(3, 4000000, 900000000, 20000000);
        sw.Restart();
        long total = 0;
        for (int i = 0; i < 20000; i++)
        {
            total += VentureRules.BuyPrice(s, VentureRules.HeldMultiple(s.Stage, i % 2 == 0, i % 3));
        }
        sw.Stop();
        Check(total > 0 && sw.ElapsedMilliseconds < 500, "holding deals: twenty thousand startup prices take under half a second (" + sw.ElapsedMilliseconds + " ms)");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static long HoldingPriceLoop(int n)
    {
        long sum = 0;
        for (int i = 0; i < n; i++)
        {
            PurchaseQuote q = HoldingRules.Quote(HoldingRules.BusinessPrice(50000 + i, (i % 4000) - 1500, 0), i % 3 == 0, 80000, PriceRules.Start);
            sum += q.Total;
        }
        return sum;
    }
}
