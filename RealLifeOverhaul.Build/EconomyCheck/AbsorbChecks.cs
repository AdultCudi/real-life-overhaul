using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Construction;

// Buying a rival builder whole (Scripts/Construction: AbsorbRules, BuildState.Absorb, BuildStore.Absorb, ConstructionDirector.Absorb and .AbsorbTests, the front desk's offer,
// the Rivals page on both interfaces): the price and its worked figures, the keep and the sites, the field that stays independent, who owns whom and the save's records,
// a bought builder leaving the bids, the quotes and the rings without moving a draw of anybody else's; then, over the sources, the option, Going Public, nothing per frame,
// the bridge to the stock market, both interfaces and the texts.
internal static partial class Program
{
    private static void Absorb()
    {
        Small50Absorb();
        Small50Construction();
        AbsorbPriceChecks();
        AbsorbFieldChecks();
        AbsorbBidChecks();
        AbsorbStoreChecks();
        AbsorbSourceChecks();
        AbsorbTextChecks();
        AbsorbArm();   // the second part: a contract given to a firm, the builders buying each other (AbsorbArmChecks.cs)
    }

    // What a builder is worth at the start of a game, its record's means (the construction game's own figure), no land held.
    private static long AbsorbWorth(int r, int built = 0, int won = 0, int prices = 1000, long gained = 0L)
    {
        return AuctionRules.Worth(BuildCatalogue.RivalReputation[r], built, won, prices, gained);
    }

    private static long AbsorbPriceOf(int r, long landHeld = 0L, int built = 0, int won = 0, int prices = 1000)
    {
        return AbsorbRules.Price(AbsorbRules.Book(AbsorbWorth(r, built, won, prices), landHeld, BuildCatalogue.RivalCrews[r], prices));
    }

    private static void AbsorbPriceChecks()
    {
        long[] worked = { 5600000, 5250000, 5000000, 5800000, 5400000, 5500000, 6000000, 5700000 };
        long[] keeps = { 950, 760, 570, 1140, 760, 570, 1330, 760 };
        bool prices = true, keep = true;
        for (int r = 0; r < BuildCatalogue.RivalCount; r++)
        {
            prices &= AbsorbPriceOf(r) == worked[r];
            keep &= AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], 1000) == keeps[r];
        }
        Check(prices, "absorb: the eight builders' prices at the start of a game are 5.6, 5.25, 5.0, 5.8, 5.4, 5.5, 6.0 and 5.7 million");
        Check(keep, "absorb: the eight builders' keeps a day at the start are 950, 760, 570, 1140, 760, 570, 1330 and 760");
        Check(AbsorbRules.Price(4000000) == 5000000 && AbsorbRules.Price(4000001) == 5000000 && AbsorbRules.Price(4000800) == 5001000 && AbsorbRules.Price(0) == AbsorbRules.PriceRound
              && AbsorbRules.Price(-5) == AbsorbRules.PriceRound, "absorb: the price is a quarter over the book, rounded down to a thousand, a thousand at the least");
        Check(AbsorbRules.PremiumBp == 2500 && AbsorbRules.PremiumBp == RealLifeOverhaul.Rivals.RivalCatalogue.TakeoverPremiumBp, "absorb: the premium is the rival tycoon takeover's, one rule for buying a company");
        // The land a builder holds is not in the deal; a land rich builder is never nearly free.
        long worth = AbsorbWorth(0);
        Check(AbsorbRules.Book(worth, 1000000, 5, 1000) == worth - 1000000 && AbsorbRules.Book(worth, 0, 5, 1000) == worth, "absorb: the land and developments a builder holds come off its book");
        long floor = 5L * BuildCatalogue.OfficeDayPerCrew * AbsorbRules.BookDays;
        Check(AbsorbRules.Book(worth, worth * 10, 5, 1000) == floor && AbsorbRules.Book(worth, 0, 5, 1000) > floor && floor == 1200000L,
            "absorb: a land rich builder's book never falls under its crews' worth (200 days of an office's value for each)");
        Check(AbsorbRules.Book(worth, -9, 5, 1000) == worth && AbsorbRules.Book(-5, 0, 0, 0) >= 0, "absorb: a book is never negative and a negative holding is none");
        Check(AbsorbPriceOf(0, 0, 0, 0, 2000) >= AbsorbPriceOf(0) * 19 / 10 && AbsorbPriceOf(0, 0, 0, 0, 2000) <= AbsorbPriceOf(0) * 21 / 10, "absorb: the price follows the price level (double the prices, double the price)");
        bool monotone = true;
        for (int built = 0; built < 6; built++)
        {
            monotone &= AbsorbPriceOf(3, 0, built + 1, 0) > AbsorbPriceOf(3, 0, built, 0) && AbsorbPriceOf(3, 0, 0, built + 1) > AbsorbPriceOf(3, 0, 0, built);
        }
        Check(monotone, "absorb: a builder that has built more or won more tenders costs more");
        Check(AbsorbRules.GroupPrice(new long[] { 5, 7, 9 }, 3) == 21 && AbsorbRules.GroupPrice(new long[] { 5, 7, 9 }, 2) == 12 && AbsorbRules.GroupPrice(new long[] { 5, -7 }, 2) == 5
              && AbsorbRules.GroupPrice(null, 3) == 0 && AbsorbRules.GroupPrice(new long[] { 5 }, 9) == 5, "absorb: one price for a builder and the firms it owns, each firm's own summed");
        Check(AbsorbRules.KeepPaid(3, 1000) == 570 * 7 && AbsorbRules.KeepDay(0, 1000) == 0 && AbsorbRules.KeepDay(-2, 1000) == 0 && AbsorbRules.KeepDay(4, 2000) == 1520
              && AbsorbRules.KeepDay(4, 0) == AbsorbRules.KeepDay(4, 1), "absorb: the keep is a week of a day's at once, nothing for no crews, and follows the price level");
        bool sevens = AbsorbRules.KeepDaysOwed(0, 0, 0) == 0 && AbsorbRules.KeepDaysOwed(0, -7, -7) == 0 && AbsorbRules.KeepDaysOwed(-9, 0, 7) == 7;
        int owed = 0;
        for (int day = 1; day <= 70; day++)
        {
            int today = AbsorbRules.KeepDaysOwed(0, day - 1, day);
            owed += today;
            sevens &= today == (day % 7 == 0 ? 7 : 0);
        }
        Check(sevens && owed == 70, "absorb: a firm held from the start owes a week of keep on every seventh day, seventy days in seventy days");
        Check(AbsorbRules.KeepDaysOwed(20, 20, 21) == 1 && AbsorbRules.KeepDaysOwed(21, 27, 28) == 7 && AbsorbRules.KeepDaysOwed(21, 21, 27) == 0 && AbsorbRules.KeepDaysOwed(27, 27, 28) == 1,
            "absorb: a firm bought on day 20 owes one day on day 21, not the week; a firm bought on a week's last day owes it fully from the next");
        Check(AbsorbRules.KeepDaysOwed(0, 10, 13) == 0 && AbsorbRules.KeepDaysOwed(0, 10, 20) == 7 && AbsorbRules.KeepDaysOwed(0, 10, 50) == 42 && AbsorbRules.KeepDaysOwed(30, 10, 50) == 19
              && AbsorbRules.KeepDaysOwed(60, 10, 50) == 0, "absorb: a pass that lands after a gap books the weeks it passed once, and never the days before the firm was bought");
        int booked = 0, ownedFrom = 23, last = 21;
        for (int before = 20, day = 21; day <= 140; before = day, day += day % 4 == 0 ? 5 : 1)
        {
            booked += AbsorbRules.KeepDaysOwed(ownedFrom, before, day);
            last = day;
        }
        Check(booked == last / 7 * 7 - ownedFrom, "absorb: every day a firm was held up to the last week's end is paid for once, whatever gaps the day's passes had (" + booked + " days)");
        Check(AbsorbRules.ArmSites(3) == 1 && AbsorbRules.ArmSites(4) == 2 && AbsorbRules.ArmSites(5) == 2 && AbsorbRules.ArmSites(6) == 3 && AbsorbRules.ArmSites(7) == 3 && AbsorbRules.ArmSites(0) == 1
              && AbsorbRules.ArmSites(-3) == 1, "absorb: a firm runs one site for each two crews, one at the least");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        long sum = 0;
        for (int i = 0; i < 200000; i++)
        {
            sum += AbsorbPriceOf(i % BuildCatalogue.RivalCount, i, i % 9, i % 5);
        }
        timer.Stop();
        Check(sum > 0 && timer.Elapsed.TotalMilliseconds < 600.0, "absorb: 200000 prices in " + timer.Elapsed.TotalMilliseconds.ToString("0") + " ms (a press asks for one)");
    }

    private static void AbsorbFieldChecks()
    {
        Check(AbsorbRules.Why(true, false, true, 0, 8, 1, 10000000, 5000000) == AbsorbWhy.None, "absorb: with eight independent builders, a company and the cash, the deal is allowed");
        Check(AbsorbRules.Why(false, true, false, 1, 0, 1, 0, 5) == AbsorbWhy.Option && AbsorbRules.Why(true, true, false, 1, 0, 1, 0, 5) == AbsorbWhy.Session
              && AbsorbRules.Why(true, false, false, 1, 0, 1, 0, 5) == AbsorbWhy.NoCompany && AbsorbRules.Why(true, false, true, 1, 0, 1, 0, 5) == AbsorbWhy.Yours
              && AbsorbRules.Why(true, false, true, 2, 0, 1, 0, 5) == AbsorbWhy.PartOf && AbsorbRules.Why(true, false, true, 0, 4, 1, 0, 5) == AbsorbWhy.Field
              && AbsorbRules.Why(true, false, true, 0, 8, 1, 4, 5) == AbsorbWhy.Cash, "absorb: the reasons are given in order: the option, a session, no company, yours, another's, the field, the cash");
        Check(AbsorbRules.Why(true, false, true, 0, 8, 1, 5, 5) == AbsorbWhy.None && AbsorbRules.Why(true, false, true, 0, 8, 1, 4999999, 5000000) == AbsorbWhy.Cash,
            "absorb: the cash is enough when it equals the price, and not a unit under it");
        Check(AbsorbRules.FieldLeast == 4 && AbsorbRules.FieldAfter(5, 1) == 4 && AbsorbRules.FieldAfter(4, 1) == 3 && AbsorbRules.FieldAfter(2, 9) == 0 && AbsorbRules.FieldAfter(8, -3) == 8,
            "absorb: the field after a deal is what stays independent, never under nought");
        Check(AbsorbRules.Why(true, false, true, 0, 5, 1, 10, 5) == AbsorbWhy.None && AbsorbRules.Why(true, false, true, 0, 4, 1, 10, 5) == AbsorbWhy.Field,
            "absorb: the fifth independent builder can be bought and the fourth never");
        Check(AbsorbRules.Why(true, false, true, 0, 6, 2, 10, 5) == AbsorbWhy.None && AbsorbRules.Why(true, false, true, 0, 5, 2, 10, 5) == AbsorbWhy.Field,
            "absorb: the rule counts every builder a deal takes out of the field");
        int free = 8, bought = 0;
        while (AbsorbRules.Why(true, false, true, 0, free, 1, long.MaxValue, 1) == AbsorbWhy.None)
        {
            free--;
            bought++;
        }
        Check(bought == 4 && free == 4, "absorb: one builder after another, the player buys four and the field stays at four");
        Check(AbsorbRules.WhyKey(AbsorbWhy.None) == null && AbsorbRules.WhyKey(AbsorbWhy.Field) == "reallife_bld_answer_absorb_field" && AbsorbRules.WhyKey(AbsorbWhy.Cash) == "reallife_bld_answer_no_money"
              && AbsorbRules.WhyKey(AbsorbWhy.Session) == "reallife_bld_answer_absorb_session", "absorb: every refusal has its words, a purchase none");
        Check(AbsorbRules.OwnerOfBuilder(0) == 2 && AbsorbRules.OwnerOfBuilder(7) == 9 && AbsorbRules.BuilderOf(2) == 0 && AbsorbRules.BuilderOf(9) == 7 && AbsorbRules.BuilderOf(1) == -1
              && AbsorbRules.BuilderOf(0) == -1, "absorb: an owner number is nothing, the player, or two and the builder's own index");
        Check(AbsorbRules.Clamp(0, 8) == 0 && AbsorbRules.Clamp(1, 8) == 1 && AbsorbRules.Clamp(9, 8) == 9 && AbsorbRules.Clamp(10, 8) == 0 && AbsorbRules.Clamp(-1, 8) == 0 && AbsorbRules.Clamp(2, 0) == 0,
            "absorb: an owner number out of range reads as no owner");
    }

    private static void AbsorbBidChecks()
    {
        TenderBid none = TenderRules.NoBid(3);
        Check(TenderRules.IsNoBid(none) && none.Bidder == 3 && none.Price == 0 && none.Days == 0 && none.Score == int.MaxValue
              && !TenderRules.IsNoBid(TenderRules.RivalBid(5, 6, 3, 4000000, 20, Speciality.Homes, 0)) && !TenderRules.IsNoBid(TenderRules.PlayerBid(4000000, 1000, false, 20, 50, false)),
            "absorb: a builder that puts in no bid has no price, no days and the worst score; no real bid is read as one");
        // With no mask every bid is the one it always was.
        bool same = true;
        var plain = new TenderBid[BuildCatalogue.RivalCount];
        var masked = new TenderBid[BuildCatalogue.RivalCount];
        for (int seed = 1; seed <= 200; seed++)
        {
            long value = 1000000L + seed * 7919L;
            Speciality need = (Speciality)(seed % 6);
            CommissionRules.Bids(seed, seed * 3, value, 10 + seed % 80, need, null, plain);
            CommissionRules.Bids(seed, seed * 3, value, 10 + seed % 80, need, null, masked, 0);
            for (int r = 0; r < plain.Length; r++)
            {
                TenderBid alone = TenderRules.RivalBid(seed, seed * 3, r, value, 10 + seed % 80, need, 0);
                same &= plain[r].Price == masked[r].Price && plain[r].Days == masked[r].Days && plain[r].Score == masked[r].Score && plain[r].Price == alone.Price && plain[r].Score == alone.Score;
            }
        }
        Check(same, "absorb: with no builder out, 200 seeds give every quote bit for bit as before");
        // With a mask the builder has no bid and the others are the same.
        bool others = true, out2 = true, wins = true;
        for (int seed = 1; seed <= 200; seed++)
        {
            int mask = 1 << (seed % 8) | (seed % 3 == 0 ? 1 << ((seed + 3) % 8) : 0);
            long value = 2000000L + seed * 104729L;
            CommissionRules.Bids(seed, 11, value, 30, Speciality.Offices, null, plain);
            CommissionRules.Bids(seed, 11, value, 30, Speciality.Offices, null, masked, mask);
            for (int r = 0; r < plain.Length; r++)
            {
                if ((mask & (1 << r)) != 0)
                {
                    out2 &= TenderRules.IsNoBid(masked[r]) && masked[r].Bidder == r;
                }
                else
                {
                    others &= masked[r].Price == plain[r].Price && masked[r].Days == plain[r].Days && masked[r].Score == plain[r].Score;
                }
            }
            int best = TenderRules.Winner(masked, masked.Length), cheap = CommissionRules.Cheapest(masked, masked.Length), fast = CommissionRules.Fastest(masked, masked.Length);
            wins &= best >= 0 && cheap >= 0 && fast >= 0 && (mask & (1 << best)) == 0 && (mask & (1 << cheap)) == 0 && (mask & (1 << fast)) == 0;
        }
        Check(out2 && others, "absorb: a builder that is out has no bid, and the others' bids are the same as without");
        Check(wins, "absorb: the winner, the cheapest and the fastest are never a builder that is out");
        CommissionRules.Bids(1, 2, 3000000, 30, Speciality.Homes, null, masked, 0xFF);
        Check(TenderRules.Winner(masked, masked.Length) == -1 && CommissionRules.Cheapest(masked, masked.Length) == -1 && CommissionRules.Fastest(masked, masked.Length) == -1,
            "absorb: with every builder out there is no winner, no cheapest and no fastest");
        // A refit's contractor and a redevelopment's still always have a winner, up to four builders out.
        bool refit = true, redev = true, conv = true, same2 = true;
        for (int seed = 1; seed <= 120; seed++)
        {
            int mask = 0;
            for (int k = 0; k < 4; k++)
            {
                mask |= 1 << ((seed + k * 2) % 8);
            }
            RefitQuote q = RefitRules.Quote(seed, seed % 90, 60 + seed * 3, 1000, mask);
            RefitQuote d = RedevelopRules.Quote(seed, seed % 90, 400 + seed * 5, 1000, mask);
            RefitQuote c = RedevelopRules.ConversionQuote(seed, seed % 90, 80 + seed * 2, 1000, mask);
            refit &= q.Price > 0 && q.Rival >= 0 && (mask & (1 << q.Rival)) == 0;
            redev &= d.Price > 0 && d.Rival >= 0 && (mask & (1 << d.Rival)) == 0;
            conv &= c.Price > 0 && c.Rival >= 0 && (mask & (1 << c.Rival)) == 0;
            RefitQuote q0 = RefitRules.Quote(seed, seed % 90, 60 + seed * 3, 1000), q1 = RefitRules.Quote(seed, seed % 90, 60 + seed * 3, 1000, 0);
            same2 &= q0.Rival == q1.Rival && q0.Price == q1.Price && q0.Days == q1.Days;
        }
        Check(refit && redev && conv, "absorb: with four builders out a client's refit, demolition and change of use still have a quote, from one that is not out");
        Check(same2, "absorb: with no builder out a refit's quote is the one it always was");
        // The ring: the same draws with no mask, never an owned member with one.
        bool ringSame = true, ringMask = true, ringThree = true;
        for (int tender = 1; tender <= 300; tender++)
        {
            int seed = 4000 + tender % 7;
            int members = RingRules.Ring(seed, tender, out int leader);
            BuildRandom random = BuildRandom.Of(seed, tender, 311);
            int oldLeader = random.Range(0, BuildCatalogue.RivalCount), oldMembers = 1 << oldLeader, count = 1;
            for (int guard = 0; count < RingRules.Members && guard < 64; guard++)
            {
                int r = random.Range(0, BuildCatalogue.RivalCount);
                if ((oldMembers & (1 << r)) == 0)
                {
                    oldMembers |= 1 << r;
                    count++;
                }
            }
            ringSame &= members == oldMembers && leader == oldLeader && RingRules.Ring(seed, tender, out int again, 0) == members && again == leader;
            int mask = (1 << (tender % 8)) | (1 << ((tender + 1) % 8)) | (1 << ((tender + 4) % 8));
            int masked2 = RingRules.Ring(seed, tender, out int leader2, mask);
            int bits = 0;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                bits += (masked2 & (1 << r)) != 0 ? 1 : 0;
            }
            ringMask &= (masked2 & mask) == 0 && (mask & (1 << leader2)) == 0 && RingRules.Member(masked2, leader2);
            ringThree &= bits == RingRules.Members;
        }
        Check(ringSame, "absorb: with no builder out, 300 tenders' rings are the ones they always were");
        Check(ringMask && ringThree, "absorb: with builders out a ring never has one of them in it, and still has three different members and its leader");
    }

    private static void AbsorbStoreChecks()
    {
        var s = new BuildState { Seed = 55, NextId = 9 };
        string clean = BuildStore.Write(s);
        BuildState empty = BuildStore.Read(clean, out _);
        Check(empty != null && empty.FreeCount() == BuildCatalogue.RivalCount && empty.FirmCount() == 0 && !clean.Contains("^n:"), "absorb store: a game with no builder bought writes no record and reads every builder free");
        s.Rivals[2].Owner = AbsorbRules.Player;
        s.Rivals[2].OwnerDay = 40;
        s.Rivals[2].Paid = 5000000L;
        s.Rivals[5].Owner = AbsorbRules.Player;
        s.Rivals[5].OwnerDay = 93;
        s.Rivals[5].Paid = 5500000L;
        s.Rivals[6].Owner = AbsorbRules.OwnerOfBuilder(3);
        s.Rivals[6].OwnerDay = 120;
        s.Rivals[3].Reputation = 70;
        string line = BuildStore.Write(s);
        BuildState back = BuildStore.Read(line, out _);
        Check(back != null && BuildStore.Write(back) == line && line.Contains("a|2|1|40|5000000") && line.Contains("a|5|1|93|5500000") && line.Contains("a|6|5|120|0"),
            "absorb store: the owners are one record each in the line and read back to the same line");
        Check(back != null && back.Rivals[2].Owner == 1 && back.Rivals[2].OwnerDay == 40 && back.Rivals[2].Paid == 5000000L && back.Rivals[5].Paid == 5500000L && back.Rivals[6].Owner == 5
              && back.Free(0) && !back.Free(2) && back.FreeCount() == 5 && back.FirmCount() == 2 && back.OwnedMask(AbsorbRules.Player) == (1 << 2 | 1 << 5), "absorb store: who owns each builder, the day and the price come back whole");
        Check(back != null && back.Rivals[3].Reputation == s.Rivals[3].Reputation, "absorb store: the other fields of a builder's record are untouched");
        // A line from before: no owner record, every builder free; the records of a game whose other parts follow it read too.
        string older = line.Substring(0, Math.Max(0, line.IndexOf("^n:", StringComparison.Ordinal)));
        BuildState old = BuildStore.Read(older.Length > 0 ? older : clean, out _);
        Check(old != null && old.FreeCount() == BuildCatalogue.RivalCount, "absorb store: a line written before the owners reads with every builder independent");
        // A newer line's extra field and a record kind this version does not know are passed over.
        string newer = line.Replace("a|2|1|40|5000000", "a|2|1|40|5000000|77|abc").Replace("a|5|1|93|5500000", "z|9|9;a|5|1|93|5500000");
        BuildState later = BuildStore.Read(newer, out _);
        Check(later != null && later.Rivals[2].Owner == 1 && later.Rivals[2].Paid == 5000000L && later.Rivals[5].Owner == 1 && later.Rivals[5].OwnerDay == 93, "absorb store: a newer line's added field and an unknown record are passed over");
        // Mended on reading: an owner out of range, a builder owned by itself, by a builder that is owned, and a price without an owner.
        string bad = line.Replace("a|6|5|120|0", "a|6|8|120|-4;a|1|99|3|3;a|4|6|7|7;a|0|2|9|-5;a|7|4|8|8");
        BuildState mended = BuildStore.Read(bad, out _);
        Check(mended != null && mended.Rivals[6].Owner == AbsorbRules.Free && mended.Rivals[1].Owner == AbsorbRules.Free && mended.Rivals[1].Paid == 0L && mended.Rivals[4].Owner == AbsorbRules.Free
              && mended.Rivals[0].Owner == AbsorbRules.Free && mended.Rivals[0].OwnerDay == 0 && mended.Rivals[7].Owner == AbsorbRules.Free,
            "absorb store: an owner out of range, a builder owned by itself or by an owned builder, and a price with no owner are read as no owner");
        var chain = new BuildState();
        chain.Rivals[1].Owner = AbsorbRules.OwnerOfBuilder(1);
        chain.Rivals[2].Owner = AbsorbRules.OwnerOfBuilder(3);
        chain.Rivals[3].Owner = AbsorbRules.OwnerOfBuilder(4);
        chain.Rivals[4].Owner = AbsorbRules.Player;
        chain.Rivals[4].Paid = 12;
        chain.Rivals[0].Paid = -7;
        chain.Rivals[0].OwnerDay = -2;
        chain.MendOwners();
        Check(chain.Rivals[1].Owner == 0 && chain.Rivals[2].Owner == 0 && chain.Rivals[3].Owner == 0 && chain.Rivals[4].Owner == 1 && chain.Rivals[4].Paid == 12
              && chain.Rivals[0].Paid == 0 && chain.Rivals[0].OwnerDay == 0, "absorb store: a builder owned by an owned builder, or by itself, is free; a firm of the player's keeps its price");
        Check(BuildStore.Read("not a line", out _) == null, "absorb store: a line that is no line reads as none");
        var other = new BuildState();
        other.Projects.Add(new ProjectFile { Id = 3, Kind = ProjectKind.Plot, Stage = ProjectStage.Ready, Finish = 2 });
        other.Rivals[1].Gained = 9000;
        other.Rivals[1].Owner = AbsorbRules.Player;
        BuildState other2 = BuildStore.Read(BuildStore.Write(other), out _);
        Check(other2 != null && other2.Rivals[1].Gained == 9000 && other2.Rivals[1].Owner == 1 && other2.Project(3) != null && other2.Project(3).Finish == 2, "absorb store: the records of the other new fields in the same part are not disturbed");
    }

    private static void AbsorbSourceChecks()
    {
        string dir = ModSource(@"Construction\ConstructionDirector.Absorb.cs"), tests = ModSource(@"Construction\ConstructionDirector.AbsorbTests.cs"), rules = ModSource(@"Construction\AbsorbRules.cs");
        string state = ModSource(@"Construction\BuildState.Absorb.cs"), store = ModSource(@"Construction\BuildStore.Absorb.cs"), desk = ModSource(@"Construction\BuilderDesk.cs");
        string guide = ModSource(@"Construction\ConstructionGuide.cs"), settings = ModSource(@"Core\Settings.cs"), tree = ModSource(@"Meta\OptionsTree.cs");
        Check(dir.Length > 0 && tests.Length > 0 && rules.Length > 0 && state.Length > 0 && store.Length > 0, "absorb sources: the rules, the state, the store, the director's part and its test are there");
        Check(settings.Contains("public const string ConstructionAbsorbId = \"construction_absorb\";") && settings.Contains("public static bool ConstructionAbsorb = true;")
              && settings.Contains("ConstructionAbsorb = Bool(modId, ConstructionAbsorbId, ConstructionAbsorb);"), "absorb sources: the option is in Settings in its three places, on by default");
        Check(guide.Contains(".Owns(Settings.ConstructionAbsorbId)") && guide.Contains(".AddToggle(Settings.ConstructionAbsorbId, \"reallife_bld_absorb_option\"") && tree.Contains(".Opts(\"construction_absorb\")")
              && guide.Contains(".Fact(\"bld_absorb_premium\"") && guide.Contains(".Fact(\"bld_arm_keep\"") && guide.Contains(".Fact(\"bld_field_least\"") && guide.Contains(".Fact(\"bld_arm_keep_every\""),
            "absorb sources: the option is the feature's, in the Guide's page and the options tree, with the figures the Guide's words quote");
        Check(guide.Contains("() => ConstructionDirector.TestAbsorbNow(), \"Construction check (absorb: builders bought now)\"") && tests.Contains("\"builders bought now\"")
              && Regex.Matches(tests, @"\(pass \? "": PASS\."" : "": FAIL\.""\)").Count == 4, "absorb sources: the test is a button of the feature and a check of the run, and its line ends PASS or FAIL");
        string owner = MethodText(dir, "public int Owner(");
        Check(owner.Contains("!AbsorbOn()") && owner.Contains("return AbsorbRules.Free;") && dir.Contains("internal static bool AbsorbOn() => Settings.ConstructionAbsorb && !GoingPublic.InSession;"),
            "absorb sources: ownership reads as nobody's with the option off and in a Going Public session, so every machine bids and quotes from the same eight builders");
        string why = MethodText(dir, "private AbsorbWhy WhyNot(");
        Check(why.Contains("Settings.ConstructionAbsorb") && why.Contains("GoingPublic.InSession") && why.Contains("_state.Firm.Founded > 0"), "absorb sources: the deal is refused with the option off, in a session and with no company");
        string absorb = MethodText(dir, "public string Absorb(");
        Check(absorb.Contains("WhyNot(rival, free)") && absorb.Contains("ConstructionGame.Take(price, AbsorbKey, name, false)") && absorb.Contains("BuilderTaken(_groupOf[i])") && absorb.Contains("Changed();")
              && absorb.IndexOf("ConstructionGame.Take(", StringComparison.Ordinal) < absorb.IndexOf("f.Owner = AbsorbRules.Player;", StringComparison.Ordinal),
            "absorb sources: the price is taken before anything changes hands, the market is told, and the save is marked changed");
        Check(MethodText(dir, "private void FirmsKeepDay(").Contains("!AbsorbOn()") && MethodText(dir, "private void FirmsKeepDay(").Contains("AbsorbRules.KeepDaysOwed(_state.Rivals[r].OwnerDay, before, day)")
              && MethodText(dir, "private void FirmsKeepDay(").Contains("ConstructionGame.Force(keep, KeepKey, BuilderName(r), true)")
              && ModSource(@"Construction\ConstructionDirector.Kit.cs").Contains("FirmsKeepDay(day, before);"), "absorb sources: the keep is taken on the day's pass for the days a firm was held, only with the option on");
        string all = dir + tests + rules + state + store;
        Check(!Regex.IsMatch(all, @"void (Update|FixedUpdate|LateUpdate)\(|FindObjectsOfType|FindObjectsByType|GameObject\.Find|using System\.Linq|\.Where\(|\.Select\(|\.ToList\(|\bforeach\b"),
            "absorb sources: no Update, no scene search, no LINQ and no enumerator in the feature's files");
        Check(Regex.IsMatch(rules, @"COST: nothing per frame") && dir.Contains("nothing per frame") && tests.Contains("A public static method") && !Regex.IsMatch(rules, @"UnityEngine|\bRandom\.|DateTime|TickCount|new [A-Z][A-Za-z]*\["),
            "absorb sources: the rules are game-free, draw nothing and allocate nothing, and each class states its cost");
        string market = ModSource(@"Markets\MarketDirector.Builders.cs"), links = ModSource(@"Wiring\Wiring.ConstructionLinks.cs"), mlinks = ModSource(@"Wiring\Wiring.MarketsBuildLinks.cs");
        Check(links.Contains("ConstructionBridges.BuilderTaken = MarketsBuildLinks.BuilderTaken;") && links.Contains("ConstructionBridges.BuilderTaken = null;") && mlinks.Contains("internal static void BuilderTaken(int rival)")
              && mlinks.Contains("Market?.TakeOverBuilder(rival)") && ModSource(@"Construction\ConstructionBridges.cs").Contains("public static Action<int> BuilderTaken;") && ModSource(@"Construction\ConstructionBridges.cs").Contains("BuilderTaken = null;"),
            "absorb sources: the stock market hears of a bought builder through a bridge set when the features connect and put back when they disconnect");
        string take = MethodText(market, "public bool TakeOverBuilder(");
        Check(take.Contains("OwnMarket()") && take.Contains("BuilderMarket.OwnRow(s.Id)") && take.Contains("_engine.Delist(s.Id, GoneReason.TakenOver, s.MidCents)") && take.Contains("Moved();"),
            "absorb sources: a listed builder on a row of its own leaves the market at its last price, the shares anyone holds paid in full, only where the market runs here on its own");
        string sweep = MethodText(market, "private void BuildersSecond(");
        Check(sweep.Contains("MarketBridges.BuilderOwned") && sweep.Contains("BuilderMarket.OwnRow(BuilderMarket.StockOf(r)) && owned(r)") && sweep.Contains("TakeOverBuilder(r);")
              && ModSource(@"Wiring\MarketLinks.cs").Contains("MarketBridges.BuilderOwned = MarketsBuildLinks.BuilderOwned;") && mlinks.Contains("director.Owner(rival) != AbsorbRules.Free")
              && ModSource(@"Markets\MarketBridges.cs").Contains("BuilderOwned = null;"),
            "absorb sources: a builder bought while the market was off, or an NPC builder's purchase, is delisted once the market runs: each second the owned builders' own rows are looked at");
        string award = MethodText(ModSource(@"Construction\ConstructionDirector.Market.cs"), "private void Award(");
        string auction = ModSource(@"Construction\ConstructionDirector.Auction.cs"), landNpc = ModSource(@"Construction\ConstructionDirector.LandMarketNpc.cs");
        Check(award.Contains("if (Owner(r) == AbsorbRules.Free)") && auction.Contains("if (Owner(r) != AbsorbRules.Free)") && landNpc.Contains("Owner(r) == AbsorbRules.Free")
              && ModSource(@"Construction\ConstructionDirector.Hire.cs").Contains("int mask = OutMask()") && ModSource(@"Construction\ConstructionDirector.Rings.cs").Contains("RingRules.Ring(_state.Seed, t.Id, out g.Leader, OutMask())")
              && ModSource(@"Construction\ConstructionDirector.Refits.cs").Contains("OutMask()") && ModSource(@"Construction\ConstructionDirector.Demolish.cs").Contains("OutMask()"),
            "absorb sources: a bought builder is out of the tenders' award, the land auctions, the land trades, the quotes, the refits, the demolitions and the rings");
        Check(ModSource(@"Construction\ConstructionDirector.Kit.cs").Contains("return worth + FirmsWorth();") && ModSource(@"Construction\ConstructionDirector.Hedge.cs").Contains("Instance.Owner(rival) != AbsorbRules.Free"),
            "absorb sources: the company's worth counts the firms at what was paid, and a bought builder makes no more news for the market");
        // Both interfaces carry the same pages: the game's frame and the kit.
        string app = ModSource(@"Construction\ConstructionApp.Rivals.cs"), live = ModSource(@"Construction\Live\ConstructionLive.Rivals.cs");
        foreach (string key in new[] { "reallife_bld_row_absorb_price", "reallife_bld_row_absorb_keep", "reallife_bld_row_absorb_sites", "reallife_bld_absorb_note", "reallife_bld_firm_note" })
        {
            Check(app.Contains("\"" + key + "\"") && live.Contains("\"" + key + "\""), "absorb sources: the Rivals page has " + key + " on the game's frame and on the kit");
        }
        Check(app.Contains("_director.AbsorbBlock(r)") && live.Contains("Director.AbsorbBlock(r)") && app.Contains("RivalTagged(r)") && live.Contains("RivalTagged(r)"),
            "absorb sources: both interfaces say why a builder cannot be bought now and tag the builders that are owned");
        string coApp = ModSource(@"Construction\ConstructionApp.Company.cs"), coLive = ModSource(@"Construction\Live\ConstructionLive.Company.cs");
        Check(coApp.Contains("WriteGroup(box)") && coLive.Contains("WriteGroup(box)") && coApp.Contains("_director.Owner(r) == AbsorbRules.Free") && coLive.Contains("Director.Owner(r) == AbsorbRules.Free"),
            "absorb sources: the Company tab lists the firms on both interfaces and the standing's rank counts independent builders only");
        // The desk: the offer, the question box and the purchase.
        string offer = MethodText(desk, "private static DialogEntry Offer(");
        string sign = MethodText(desk, "private static DialogEntry SignBuy(");
        Check(offer.Contains("d.AbsorbBlock(r)") && offer.Contains("\"reallife_bld_desk_buy\"") && offer.Contains(".Pays(DialogButton.Confirm,") && sign.Contains("GameConfirm.Show(") && sign.Contains("DialogController.current?.FinishDialog();")
              && MethodText(desk, "private static void Bought(").Contains("d.Absorb(rival, false)") && desk.Contains("\"reallife_bld_desk_ask_buy\", Offer"),
            "absorb sources: the receptionist's About page leads to the offer, its button closes the dialogue and asks in the game's question box, and a yes buys the builder");
        Check(MethodText(desk, "private static DialogEntry Hello(").Contains("d.Owner(Rival) != AbsorbRules.Free") && desk.Contains("private static DialogEntry Owned("),
            "absorb sources: a builder that is owned has its own welcome at its desk");
    }

    private static void AbsorbTextChecks()
    {
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string name in new[] { @"Construction\AbsorbRules.cs", @"Construction\ConstructionDirector.Absorb.cs", @"Construction\ConstructionDirector.AbsorbTests.cs", @"Construction\BuilderDesk.cs",
                     @"Construction\ConstructionApp.Rivals.cs", @"Construction\Live\ConstructionLive.Rivals.cs", @"Construction\ConstructionApp.Company.cs", @"Construction\Live\ConstructionLive.Company.cs",
                     @"Construction\ConstructionApp.Hire.cs", @"Construction\Live\ConstructionLive.Hire.cs" })
        {
            foreach (Match m in Regex.Matches(ModSource(name), "\"(reallife_[a-z0-9_]+[a-z0-9])\""))
            {
                keys.Add(m.Groups[1].Value);
            }
        }
        keys.Remove("reallife_builderdesk_calldialogtype");
        foreach (string key in new[] { "reallife_transaction_bld_absorb_label", "reallife_transaction_bld_arm_keep_label", "reallife_opt_tip_construction_absorb", "reallife_opt_sec_buildrivals", "reallife_transaction_bld_arm_keep", "reallife_bld_test_absorb", "reallife_bld_absorb_option" })
        {
            keys.Add(key);
        }
        Check(keys.Contains("reallife_bld_absorb_note") && keys.Contains("reallife_bld_desk_offer") && keys.Contains("reallife_bld_answer_absorbed") && keys.Contains("reallife_bld_test_absorb"), "absorb texts: their keys are found: " + keys.Count);
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("absorb texts", words, codes))
        {
            return;
        }
        string missing = null;
        foreach (string key in keys)
        {
            if (!words[0].TryGetValue(key, out string value) || value.Length == 0 || value.Contains('!') || value.Contains((char)0x2014) || value.Contains((char)0x2013) || value.Contains(" - "))
            {
                missing = missing ?? key;
            }
        }
        Check(missing == null, "absorb texts: every key of buying a builder is in en.json, in the style: no exclamation mark, no dash (" + (missing ?? "all") + ")");
        for (int l = 1; l < words.Length && l < 3; l++)
        {
            string wrong = null;
            foreach (string key in keys)
            {
                if (words[0].TryGetValue(key, out string en) && words[l].TryGetValue(key, out string value) && NamesOf(en) != NamesOf(value) && value != en)
                {
                    wrong = wrong ?? key;
                }
            }
            Check(wrong == null, "absorb texts: where " + codes[l] + ".json has a key of buying a builder, it has the English names in curly brackets (" + (wrong ?? "all") + ")");
        }
        foreach (string key in new[] { "reallife_bld_notice_absorbed", "reallife_bld_paper_absorbed", "reallife_bld_answer_absorbed" })
        {
            string text = words[0].TryGetValue(key, out string t) ? t : string.Empty;
            Check(text.Length > 0 && text.Length + 60 <= 240, "absorb texts: " + key + " stays under 240 characters with a long builder's name (" + text.Length + ")");
        }
        string tip = words[0].TryGetValue("reallife_opt_tip_construction_absorb", out string tipText) ? tipText : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32, "absorb texts: the option's tip is at most 32 words and 190 characters (" + tip.Length + ")");
        string page = words[0].TryGetValue("reallife_guide_construction", out string g) ? g : string.Empty;
        string guide = ModSource(@"Construction\ConstructionGuide.cs");
        Check(page.Contains("# Buying a rival builder") && page.IndexOf("# Buying a rival builder", StringComparison.Ordinal) > page.IndexOf("# Hiring a builder", StringComparison.Ordinal),
            "absorb texts: the Guide's construction page has its Buying a rival builder section, after Hiring a builder");
        foreach (string fact in new[] { "bld_rivals", "bld_absorb_premium", "bld_arm_keep", "bld_arm_keep_every", "bld_field_least" })
        {
            Check(page.Contains("{" + fact + "}") && guide.Contains(".Fact(\"" + fact + "\""), "absorb texts: the Guide's figure {" + fact + "} is in its page and a fact of the feature list");
        }
        string ledger = words[0].TryGetValue("reallife_bld_paper_absorbed", out string paper) ? paper : string.Empty;
        Check(ledger.Contains("{name}"), "absorb texts: the City Ledger's line names the builder");
    }
}
