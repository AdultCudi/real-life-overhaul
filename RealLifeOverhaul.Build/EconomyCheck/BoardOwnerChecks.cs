using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

// What a firm with other owners does after its boards merged it with another (run with --board-merger): a listed survivor's shares keep their price, the cash part is the player's own, the
// listing is respected while the market is off, both firms' statements count, no window to sell opens, the seat goes to the firm it was offered to, the shareholders' chance told is the one
// they vote on, a round and a demo day price both firms, a firm nobody can buy leaves the market, and the two firms' money, loans and names stay right.
internal static partial class Program
{
    private static void BoardOwnerAll()
    {
        BoardOwnerStock();
        BoardOwnerQuarters();
        BoardOwnerMarketOff();
        BoardOwnerWindow();
        BoardOwnerSeat();
        BoardOwnerVote();
        BoardOwnerLoan();
        BoardOwnerAgreed();
        BoardOwnerIntegration();
        BoardOwnerSplit();
        BoardOwnerOptions();
        BoardOwnerSources();
    }

    // ---------------------------------------------------------------- the stock of a firm that takes another in

    private static void BoardOwnerStock()
    {
        // two firms of one size: the new shares come with the business behind them, so a share is worth what it was
        SxFirm f = SxMake(5301), before = SxMake(5301);
        SxRun(f, 12);
        SxRun(before, 12);
        Stock s = f.Stock, w = before.Stock;
        int day = f.Engine.State.Day, last = s.Last;
        long was = s.Shares, founder = s.Own.Founder, made = was / 2, others = was - made;
        double price = Math.Exp(s.LogFair + s.Mis), rev = s.Rev, quarter = s.Own.RevQ, equity = s.Equity;
        var join = new FirmJoin
        {
            StockId = s.Id, Founder = made, Others = others, Debt = 0, Books = new FirmBooks { Books = SxBooks(day, 50000, 8000), RevDay = 50000, ProfitDay = 8000 }
        };
        bool joined = f.Engine.JoinFirm(join);
        Check(joined && s.Shares == was * 2 && s.Own.Founder == founder + made, "board owners: a firm that joins a listed one gives the stock all its holders' shares at once, the founder's on the founder's line ("
            + was + " to " + s.Shares + ")");
        Check(s.Last == last && Math.Abs(Math.Exp(s.LogFair + s.Mis) - price) < price * 1e-9, "board owners: ...at the price a share had (" + last + " cents)");
        Check(s.Rev > rev * 1.9 && s.Rev < rev * 2.1 && s.Own.RevQ > quarter * 1.9 && s.Equity > equity, "board owners: ...and with its takings, its quarter and its assets in the stock's figures (takings "
            + rev.ToString("F0") + " to " + s.Rev.ToString("F0") + " a year)");
        f.World.Feeds[s.Id] = new[] { 100000.0, 16000.0 };
        before.World.Feeds[w.Id] = new[] { 100000.0, 16000.0 };
        before.Engine.GrowFirm(w.Id, was);   // the shares alone, as the version before gave them
        SxRun(f, 4);
        SxRun(before, 4);
        Check(s.Last > last * 0.85 && s.Last < last * 1.2, "board owners: ...so the next mornings leave the price where the market had it (" + last + " to " + s.Last + " cents)");
        Check(w.Last < last * 0.7, "board owners: (the shares without the business would have cut it, " + last + " to " + w.Last + " cents: the check can fail)");
        int after = s.Last;
        SxRun(f, SxYear);
        Check(s.Last > after * 0.5 && s.Last < after * 2.5 && s.Rev > rev * 1.6, "board owners: ...and a year on the joint firm is followed as one, nothing counted twice (" + s.Last + " cents, takings " + s.Rev.ToString("F0")
            + ")");

        // what the market is told is what the joint cap table has over the stock
        SxFirm g = SxMake(5302);
        SxRun(g, 5);
        Stock t = g.Stock;
        ExitStockRules.Align(g.Cap, Info(t));
        bool sums = true, settled = true;
        int plans = 0;
        for (int n = 0; n < 200; n++)
        {
            Cap o = BoardRandomCap(new Random(900 + n), "O~" + n, false, n % 2 == 0);
            MergeFigures m = CapMerge.Plan(g.Cap, o, 900000000, 200000000 + n * 3000000L, new MergeTerms { PremiumBp = n % 5 * 250, CashBp = n % 3 * 1000 });
            if (!m.Ok)
            {
                continue;
            }
            plans++;
            StockInfo now = Info(t);
            StockJoin j = ExitStockRules.Joining(m.Joint, now, "O~" + n, 1500);
            sums &= j.Id == t.Id && j.Place == "O~" + n && j.Debt == 1500 && j.Founder >= 0 && j.Others >= 0 && now.Shares + j.Founder + j.Others == m.Joint.Total;
            now.Founder += j.Founder;
            now.Shares += j.Founder + j.Others;
            settled &= ExitStockRules.Grown(m.Joint, now) == 0 && !ExitStockRules.Align(m.Joint, now);
        }
        Check(plans > 150 && sums && settled, "board owners: every share the joint cap table makes is made in the stock by that one call, and the two agree after it, over " + plans + " mergers");
        // a firm too small for a share of its own still brings its business; a stock that is not there takes nothing
        long shares = t.Shares;
        double small = t.Rev;
        Check(g.Engine.JoinFirm(new FirmJoin { StockId = t.Id, Books = new FirmBooks { Books = SxBooks(g.Engine.State.Day, 500, 50), RevDay = 500, ProfitDay = 50 } }) && t.Shares == shares && t.Rev > small
              && !g.Engine.JoinFirm(new FirmJoin { StockId = -5, Founder = 10 }), "board owners: a firm too small for one new share brings its takings all the same, and a stock that is not there takes nothing");
    }

    // ---------------------------------------------------------------- the statements of two buildings on one day

    private static void BoardOwnerQuarters()
    {
        var a = new QuarterAdder();
        const int Today = 500;
        a.Start(Today, SxYear);
        bool old = a.Day(a.Least - 1), open = a.Day(Today);
        for (int d = a.Least; d < Today; d++)
        {
            a.Day(d);
            a.Add(1000, 100);       // the small firm's statement comes first
            a.Add(9000, 1900);
        }
        BookQuarter[] books = a.Take(out double rev, out double profit);
        long sales = books.Sum(b => b.Revenue), days = books.Sum(b => b.Days);
        Check(!old && !open && days == Today - a.Least && sales == 10000L * days && books.Sum(b => b.Profit) == 2000L * days && rev == 10000.0 && profit == 2000.0,
            "board owners: a joint firm's books take the statement of every firm of it, and a day with two is one day (" + days + " days, " + rev + " a day)");
        string links = ModSource(@"Wiring\Wiring.ExitStockLinks.cs"), quarters = MemberText(links, "private static BookQuarter[] Quarters(");
        string after = quarters.Substring(Math.Max(0, quarters.IndexOf("if (!Adder.Day(day.dayNumber))", StringComparison.Ordinal)));
        Check(after.Contains("Adder.Add(Math.Max(0f, s.TotalSales), s.TotalProfit);") && !after.Contains("break;") && after.Contains("Adder.Take(out revDay, out profitDay)"),
            "board owners: ...and the listing's books are added up that way, with no statement left out after the first");
    }

    // ---------------------------------------------------------------- a listed firm while the market is off

    private static void BoardOwnerMarketOff()
    {
        var file = new StockFile { LastDay = 300 };
        StockFirm rec = file.Make("New~2");
        rec.ListDay = rec.OpenDay = 100;
        rec.Ticker = "NIM";
        string plain = ExitStockStore.Write(file);
        file.Later("New~2", "Old~1", 310);
        file.Later("New~2", "Other~9", 320);
        Check(rec.Was == "Old~1" && rec.WasDay == 310, "board owners: a cap table that moves to a folded firm while the market is off keeps the place its stock is under there, the first when it moves twice");
        StockFile back = ExitStockStore.Read(ExitStockStore.Write(file), out _), older = ExitStockStore.Read(plain, out _);
        Check(back.Firms[0].Was == "Old~1" && back.Firms[0].WasDay == 310 && back.Firms[0].Ticker == "NIM" && ExitStockStore.Write(back) == ExitStockStore.Write(file),
            "board owners: ...through a save");
        Check(older.Firms[0].Was.Length == 0 && older.Firms[0].WasDay == 0 && ExitStockStore.Write(older) == plain, "board owners: ...and a save from before it loads with none and is written as it was");
        rec.EndDay = 330;
        rec.Was = string.Empty;
        file.Later("New~2", "Old~1", 340);
        Check(rec.Was.Length == 0, "board owners: ...and nothing is kept for a stock that has ended");

        string boards = ModSource(@"Tech\TechDirector.Boards.cs"), look = MemberText(boards, "internal BoardRead BoardLook(string place)"), merge = MemberText(boards, "internal BoardDone BoardMerge(");
        Check(look.Contains("bool stock = HasStock(place), listed = stock || CapMerge.Public(c);") && !look.Contains("info.Live"),
            "board owners: a listed firm is listed for its boards also while the stock market is off, so its shareholders are asked");
        Check(MemberText(boards, "internal bool BoardStockOk(string placeS)").Contains("!HasStock(placeS) || (StockBridges.Join != null && StockOf(placeS).Live)")
              && InOrder(merge, "if (!BoardStockOk(placeS))", "reallife_board_why_market", "bool trades = StockOf(placeS).Live;"),
            "board owners: ...and its merger waits for the market, which makes the new shares");
        Check(InOrder(MemberText(boards, "private bool SitesDay(Cap c, ref FirmPlace firm, int day)"), "bool later = listed && HasStock(from) && !StockBridges.OpenNow();", "MoveRules.Stock(_stock, from, c.Place",
                "_stock.Later(c.Place, from, day);")
              && InOrder(MemberText(ModSource(@"Tech\TechDirector.ExitStock.cs"), "private bool StockFollowMoves(string place)"), "StockBridges.Move(at, place, rec.WasDay, false)", "rec.Was = string.Empty;"),
            "board owners: ...and a joint table that moves meanwhile has its stock follow on the first day the market can be asked");
    }

    // ---------------------------------------------------------------- the window to sell

    private static void BoardOwnerWindow()
    {
        Func<int, int, FirmExit> seen = (stage, round) => new FirmExit { Place = "S~1", StageSeen = stage, RoundDay = round, Sold = 120 };
        Cap joint = FundedCap();
        joint.Stage = 2;
        FirmExit told = seen(1, 40), untold = seen(1, 40), own = seen(0, 40), never = seen(-2, 0);
        ExitRules.Merged(told, 1, 2);
        ExitRules.Round(joint, told, 200);
        ExitRules.Round(joint, untold, 200);
        Check(told.RoundDay == 40 && told.Sold == 120 && told.StageSeen == 2, "board owners: a merger with a firm of a later round opens no window to sell the player's shares, and what was sold in the last one stays counted");
        Check(untold.RoundDay == 200 && untold.Sold == 0, "board owners: (without it the day takes the merger for a round that closed: the check can fail)");
        ExitRules.Merged(own, 1, 2);
        ExitRules.Round(joint, own, 200);
        Check(own.RoundDay == 200 && own.Sold == 0, "board owners: a round of the firm's own that closed the same day still opens its window");
        ExitRules.Merged(never, 1, 2);
        ExitRules.Merged(null, 1, 2);
        ExitRules.Round(joint, never, 200);
        Check(never.StageSeen == 2 && never.RoundDay == 0, "board owners: a firm the day has not looked at yet is seen for the first time with the joint table, and nothing is backdated");
        Cap next = FundedCap();
        next.Stage = 3;
        ExitRules.Round(next, told, 260);
        Check(told.RoundDay == 260 && told.Sold == 0, "board owners: the joint firm's next round opens a window as any other");
    }

    // ---------------------------------------------------------------- the seat

    private static Cap BoardOwnerTable(string place, params Holder[] lines)
    {
        var c = new Cap { Place = place };
        c.Holders.Add(BoardLine(HolderKind.Player, 5000000));
        c.Holders.AddRange(lines);
        c.VcSeats = c.Holders.Count(h => h.Kind == (int)HolderKind.Vc && h.Board);
        c.BoardSeats = 1 + c.VcSeats;
        return c;
    }

    private static Holder BoardVcLine(int who, long shares, bool board) => BoardLine(HolderKind.Vc, shares, shares, who, 1, board);

    private static void BoardOwnerSeat()
    {
        var seat = new MergeTerms { Seat = true };
        Cap s = BoardOwnerTable("S~1", BoardVcLine(2, 1000000, true));
        Func<Cap, Cap, int[]> seats = (a, b) => CapMerge.Plan(a, b, 100000000, 50000000, seat).Joint.Holders.Where(h => h.Kind == (int)HolderKind.Vc && h.Board).Select(h => h.Who).OrderBy(x => x).ToArray();

        Cap sits = BoardOwnerTable("O~1", BoardVcLine(4, 3000000, true), BoardVcLine(4, 900000, false), BoardVcLine(3, 800000, false));
        Check(CapMerge.SeatFor(s, sits) == -1 && seats(s, sits).SequenceEqual(new[] { 2, 4 }),
            "board owners: with the joining firm's largest venture firm on its board already there is no seat to offer, and none goes to a second line of its or to a smaller firm");
        Cap two = BoardOwnerTable("O~2", BoardVcLine(3, 2000000, false), BoardVcLine(5, 1200000, false), BoardVcLine(5, 1300000, false));
        MergeFigures given = CapMerge.Plan(s, two, 100000000, 50000000, seat);
        Check(given.SeatWho == 5 && seats(s, two).SequenceEqual(new[] { 2, 5 }) && given.Joint.VcSeats == 2 && CapMerge.Verify(given, s, two) == null,
            "board owners: the seat goes to the venture firm that holds most of the joining firm by all its lines, once");
        Cap family = BoardOwnerTable("O~3", BoardVcLine(VentureCatalogue.FamilyId, 4000000, false), BoardVcLine(VentureCatalogue.AcceleratorId, 2000000, false), BoardVcLine(1, 300000, false));
        Cap only = BoardOwnerTable("O~4", BoardVcLine(VentureCatalogue.FamilyId, 4000000, false), BoardVcLine(VentureCatalogue.AcceleratorId, 2000000, false));
        Check(CapMerge.SeatFor(s, family) == 1 && seats(s, family).SequenceEqual(new[] { 1, 2 }) && CapMerge.SeatFor(s, only) == -1 && seats(s, only).SequenceEqual(new[] { 2 }),
            "board owners: friends and family and the accelerator take no seat, however much they hold");
        Cap both = BoardOwnerTable("O~5", BoardVcLine(2, 2500000, false));
        Check(CapMerge.SeatFor(s, both) == -1 && CapMerge.SeatFor(s, CapMerge.Plain("O~6")) == -1, "board owners: a firm that sits on the other board already, or no venture firm at all, is offered none");

        // the page: the button and the row follow whether there is a seat to give
        BoardFacts b = BoardOwnerFacts();
        var buttons = new List<BoardButton>();
        BoardView.Buttons(b, buttons);
        bool offered = buttons.Any(x => x.Id == BoardView.BtnSeat), row = BoardOwnerSeatRow(b) == "reallife_board_seat_yes";
        b.Plan.SeatFree = false;
        buttons.Clear();
        BoardView.Buttons(b, buttons);
        Check(offered && row && !buttons.Any(x => x.Id == BoardView.BtnSeat) && BoardOwnerSeatRow(b) == "reallife_board_seat_no",
            "board owners: the talks' page offers a seat only while there is one to give, and says none is offered else, also for talks that had one in their terms");
        Check(ModSource(@"Wiring\Wiring.HoldingBoardLinks.cs").Contains("SeatFree = f.SeatWho >= 0"), "board owners: ...by the cap tables' own answer");
    }

    private static BoardFacts BoardOwnerFacts()
    {
        var b = new BoardFacts
        {
            Stand = true, Talks = new BoardTalks { State = TalksState.Open, Seat = true }, Plan = new BoardPlan { Why = BoardWhy.Ok, SeatFree = true }, RunName = "A", JoinName = "B"
        };
        b.Plan.S = new BoardSide { Value = 100 };
        b.Plan.O = new BoardSide { Value = 50 };
        return b;
    }

    private static string BoardOwnerSeatRow(BoardFacts b)
    {
        var blocks = new List<BoardBlock>();
        BoardView.Terms(b, (key, pairs) => key, n => n.ToString(), blocks);
        return blocks.Where(x => x.Label == "reallife_board_row_seat").Select(x => x.Value).FirstOrDefault();
    }

    // ---------------------------------------------------------------- the shareholders' chance

    private static void BoardOwnerVote()
    {
        var p = new BoardPlan { Why = BoardWhy.Ok, PublicS = true, CoverS = 2000, CoverO = 2000, CoverJoint = 2000 };
        p.S = new BoardSide { Value = 1000000, ProfitDay = 900, GrowthBp = 500 };
        p.O = new BoardSide { Value = 600000, ProfitDay = 1400, GrowthBp = 2500 };
        p.Groups.Add(new BoardGroup { Kind = BoardRules.KindPublic, Sides = 1, Temper = 500, ValueBefore = 200000, ValueAfter = 215000, ShareBeforeMille = 200, ShareAfterMille = 130 });
        var t = new BoardTalks { Id = 7 };
        var answers = new List<BoardVerdict>();
        int alone = BoardRules.VoteChance(p, t, 50, answers), told = 0;
        for (int emphasis = BoardRules.EmphasisMoney; emphasis <= BoardRules.EmphasisRights; emphasis++)
        {
            BoardRules.Verdicts(p, t, emphasis, 50, answers);
            told = Math.Max(told, BoardRules.PublicChance(answers));
        }
        BoardRules.Verdicts(p, t, BoardRules.EmphasisNone, 50, answers);
        BoardRules.Vote(answers, 1, t.Id, out int rolled);
        Check(alone == rolled && told > alone, "board owners: the chance told after a sitting is the one the shareholders' vote is rolled on, with no case made at the desk in it (" + alone + " and not " + told + " thousandths)");
        Check(BoardRules.PublicChance(new List<BoardVerdict>()) == 1000, "board owners: ...and a firm with no public has no vote to lose");
        string talks = ModSource(@"Economy\Holding\HoldingDirector.Talks.cs"), sit = MemberText(talks, "internal bool TalksSit(");
        Check(InOrder(sit, "reallife_board_sit_notice", "BoardRules.VoteChance(p, t, day, _verdicts)") && !sit.Contains("PublicChance(") && MemberText(talks, "internal bool VotePaper(").Contains("BoardRules.VoteChance("),
            "board owners: ...in the sitting's notice and on the meeting's paper");
    }

    // ---------------------------------------------------------------- two directors' loans

    private static void BoardOwnerLoan()
    {
        bool same = true, lapse = true, alone = true;
        var r = new Random(53);
        for (int n = 0; n < 400; n++)
        {
            Cap s = FundedCap(), o = FundedCap();
            o.Place = "O~1";
            s.Acc.Loan = 100000 + r.Next(90000000);
            o.Acc.Loan = 100000 + r.Next(90000000);
            s.Acc.LoanDay = 200 + r.Next(170);
            o.Acc.LoanDay = 200 + r.Next(170);
            int day = 380;
            MergeFigures m = CapMerge.Plan(s, o, 900000000, 500000000, default(MergeTerms));
            CapMerge.JoinAccounts(m.Joint, s, o, day);
            long owed = StartupMoney.LoanOwed(s, day) + StartupMoney.LoanOwed(o, day), joint = StartupMoney.LoanOwed(m.Joint, day);
            long halfDay = (s.Acc.Loan + o.Acc.Loan) * MoneyCatalogue.LoanBp / 365 / 10000 / 2 + 3;
            same &= m.Ok && m.Joint.Acc.Loan == s.Acc.Loan + o.Acc.Loan && Math.Abs(owed - joint) <= halfDay;
            lapse &= m.Joint.Acc.LoanDay >= Math.Min(s.Acc.LoanDay, o.Acc.LoanDay) && m.Joint.Acc.LoanDay <= Math.Max(s.Acc.LoanDay, o.Acc.LoanDay);
            o.Acc.Loan = 0;
            o.Acc.LoanDay = 5;
            CapMerge.JoinAccounts(m.Joint, s, o, day);
            alone &= m.Joint.Acc.LoanDay == s.Acc.LoanDay && StartupMoney.LoanOwed(m.Joint, day) == StartupMoney.LoanOwed(s, day);
        }
        Check(same && lapse, "board owners: two directors' loans that become one owe the interest both had, to half a day of it, and the one day lies between the two");
        Check(alone, "board owners: ...and one loan alone keeps its day");
    }

    // ---------------------------------------------------------------- between the boards' yes and the shareholders' vote

    private static void BoardOwnerAgreed()
    {
        var t = new BoardTalks { PlaceS = "S~1", PlaceO = "O~1", State = TalksState.Open };
        bool open = BoardRules.Agreed(t, "S~1") || BoardRules.Agreed(t, "O~1");
        t.State = TalksState.Notice;
        Check(!open && BoardRules.Agreed(t, "S~1") && BoardRules.Agreed(t, "O~1") && !BoardRules.Agreed(t, "X~1") && !BoardRules.Agreed(t, string.Empty) && !BoardRules.Agreed(null, "S~1"),
            "board owners: between the boards' yes and the vote both firms keep the owners that were asked, and only they");
        string bridge = ModSource(@"Tech\TechBridges.cs"), deals = ModSource(@"Tech\TechDirector.Deals.cs");
        Check(InOrder(MemberText(bridge, "public static bool MergerAgreedAt(string place)"), "MergerAgreed != null && !string.IsNullOrEmpty(place) && MergerAgreed(place)", "catch (Exception)", "return false;")
              && MemberText(bridge, "public static void Reset()").Contains("MergerAgreed = null;"),
            "board owners: ...the tech sector asks the group, and raises as ever when there is no group or it faults");
        Check(InOrder(MemberText(deals, "internal bool StartRaise(string place)"), "if (AgreedRefused(place))", "CapFor(place, true)") && InOrder(MemberText(deals, "internal bool TakeSheet("),
                "if (AgreedRefused(place))", "VentureRules.Accept(")
              && MemberText(deals, "private static bool AgreedRefused(string place)").Contains("Notifications.ShowError(\"reallife_board_why_agreed\");")
              && ModSource(@"Wiring\Wiring.HoldingBoardLinks.cs").Contains("TechBridges.MergerAgreed = HoldingDirector.AgreedAt;")
              && ModSource(@"Wiring\Wiring.HoldingLinks.cs").Contains("TechBridges.MergerAgreed = null;"),
            "board owners: ...so no raise starts and no term sheet is taken until the shareholders have voted, with the reason told");
    }

    // ---------------------------------------------------------------- a second merger while the first one's integration runs

    private static void BoardOwnerIntegration()
    {
        HoldingFile f = HoldingMerged(0, 1, 2, 3);
        int a = f.Subs[0].Entity, b = f.Subs[1].Entity, c = f.Subs[2].Entity, d = f.Subs[3].Entity;
        MergeDone first = HoldingRules.Merge(f, a, b, 100, false, 600), other = HoldingRules.Merge(f, c, d, 110, false, 300);
        long paid = HoldingRules.IntegrationOwed(f, 100, 130), under = HoldingRules.IntegrationRest(f, a, c, 130);
        Check(first.Daily == 600 && other.Daily == 300 && paid == 600 * 30 + 300 * 20 && under == 600 * 30 + 300 * 40, "board owners: what is left of two integrations under way is known (" + under + ")");
        MergeDone both = HoldingRules.Merge(f, a, c, 130, false, 1000);
        long all = paid + HoldingRules.IntegrationOwed(f, 130, 400);
        Check(both.Daily == 1000 + under / HoldingCatalogue.IntegrationDays && all == (600 + 300 + 1000) * HoldingCatalogue.IntegrationDays && HoldingRules.IntegrationLeft(f, a, 130) == HoldingCatalogue.IntegrationDays,
            "board owners: a merger while they run forgives nothing: every integration is paid in full over the new days (" + both.Daily + " a day, " + all + " in all)");
        HoldingFile g = HoldingMerged(0, 1, 2);
        int e = g.Subs[0].Entity;
        HoldingRules.Merge(g, e, g.Subs[1].Entity, 100, false, 601);
        g.Subs.RemoveAt(2);
        MergeDone bought = HoldingRules.MergeIn(g, e, "New~9", "New", 0, 135, 50000, false, 40);
        Check(bought.Daily == 40 + HoldingRules.IntegrationDaily(601 * 25) && bought.Daily * 60 >= 40 * 60 + 601 * 25 && HoldingRules.IntegrationRest(g, e, 0, 500) == 0 && HoldingRules.IntegrationRest(g, 0, 0, 500) == 0,
            "board owners: ...a business bought and merged straight in as well, rounded up and never under what was owed");
        string merge = ModSource(@"Economy\Holding\HoldingDirector.Merge.cs"), talks = ModSource(@"Economy\Holding\HoldingDirector.Talks.cs"), buy = ModSource(@"Economy\Holding\HoldingDirector.Acquire.cs");
        Check(MemberText(merge, "private void BuildPartners(").Contains("q.Daily + HoldingRules.IntegrationDaily(under)") && talks.Contains("HoldingRules.IntegrationDaily(p.Integration) + HoldingRules.IntegrationDaily(under)")
              && Occurs(buy, "HoldingRules.IntegrationRest(") == 2, "board owners: ...and the pages tell the sum a day that will be paid before anything is signed");
    }

    // ---------------------------------------------------------------- a joint company while the startups are switched off

    private static void BoardOwnerSplit()
    {
        HoldingFile f = HoldingMerged(0, 1, 2);
        int a = f.Subs[0].Entity;
        string place = f.Subs[0].Place;
        HoldingRules.Merge(f, a, f.Subs[1].Entity, 100, false, 10);
        Func<string, bool?> yes = p => p == place, no = p => false, off = p => null;
        string plain = HoldingStore.Write(f);
        bool before = HoldingRules.SharesTable(f, a, off);
        bool told = HoldingRules.SharesTable(f, a, yes), kept = HoldingRules.SharesTable(f, a, off) && HoldingRules.SharesTable(f, a, null);
        string line = HoldingStore.Write(f);
        HoldingFile back = HoldingStore.Read(line, out _), older = HoldingStore.Read(plain, out _);
        Check(!before && told && kept && back.Entity(a).Joined && HoldingRules.SharesTable(back, a, off) && HoldingStore.Write(back) == line,
            "board owners: a company whose firms share a cap table is not split while the startups are switched off either, through a save");
        Check(!older.Entity(a).Joined && HoldingStore.Write(older) == plain && line.Length == plain.Length + 2, "board owners: ...and a save without the mark loads and is written as it was");
        Check(!HoldingRules.SharesTable(back, a, no) && !back.Entity(a).Joined && HoldingStore.Write(back) == plain, "board owners: ...until the cap tables say that the two stand apart again");
        Check(!HoldingRules.SharesTable(f, 999, yes) && !HoldingRules.SharesTable(null, a, yes), "board owners: ...and a company that is not there shares nothing");
        HoldingEntity joined = f.Entity(f.Subs[2].Entity);
        joined.Joined = true;
        f.Entity(a).Joined = false;
        HoldingRules.Merge(f, a, joined.Id, 200, false, 10);
        Check(f.Entity(a).Joined, "board owners: ...and a company that takes such a one in has the mark from then on");
        string links = ModSource(@"Wiring\Wiring.HoldingBoardLinks.cs");
        Check(MemberText(links, "private static bool? Joined(string place)").Contains("tech.CapsKnown") && MemberText(ModSource(@"Economy\Holding\HoldingDirector.Merge.cs"), "private bool JoinedIn(int entity)")
                .Contains("HoldingRules.SharesTable(_file, entity, HoldingBridges.Joined)")
              && ModSource(@"Economy\Holding\HoldingDirector.Day.cs").Contains("JoinedDay();") && InOrder(ModSource(@"Economy\Holding\HoldingDirector.Talks.cs"), "HoldingRules.Merge(f, run, join", "f.Entity(run).Joined = true;"),
            "board owners: ...the group asks the cap tables each day, and knows by itself from the merger on");
    }

    // ---------------------------------------------------------------- the staff's options stay with the firm that gave them

    private static Profile BoardOwnerPerson(TalentFile t, string id, string place)
    {
        var p = new Profile { Id = id, Place = place };
        t.People.Add(p);
        return p;
    }

    private static void BoardOwnerOptions()
    {
        var t = new TalentFile();
        Profile stays = BoardOwnerPerson(t, "e1", "A~1"), moved = BoardOwnerPerson(t, "e2", "A~1"), other = BoardOwnerPerson(t, "e3", "B~1");
        Cap a = FundedCap(), b = FundedCap();
        a.Place = "A~1";
        b.Place = "B~1";
        long given = VentureRules.Grant(a, 60), atB = VentureRules.Grant(b, 30);
        StaffOptions.Give(stays, a.Place, given / 2);
        StaffOptions.Give(moved, a.Place, given / 2);
        moved.Place = "B~1";   // they go on to another of the player's firms
        StaffOptions.Give(moved, b.Place, atB / 4);
        StaffOptions.Give(other, b.Place, atB / 4);
        Func<Cap, long> held = c => t.People.Sum(p => (long)StaffOptions.Of(p, c.Place));
        Check(held(a) == given / 2 * 2 && held(b) == atB / 4 * 2 && moved.Options == given / 2 + atB / 4, "board owners: somebody who moves to another firm of the player's keeps the options of the first with the first");
        long price = 900000000;
        SaleResult fair = ExitRules.Settle(a, price, 900000000, 300, held(a)), byPlace = ExitRules.Settle(a, price, 900000000, 300, given / 2);
        Check(fair.Others > byPlace.Others && fair.Player < byPlace.Player, "board owners: ...so the sale of the first pays them their part, " + (fair.Others - byPlace.Others) + " that went to the player before");

        // through a save, and a file from before
        TalentFile back = TalentStore.Read(TalentStore.Write(t), out _);
        Profile m2 = back.Of("e2");
        Check(m2 != null && StaffOptions.Of(m2, "A~1") == given / 2 && StaffOptions.Of(m2, "B~1") == atB / 4 && m2.Options == moved.Options && TalentStore.Write(back) == TalentStore.Write(t),
            "board owners: ...through a save");
        var old = new TalentFile();
        Profile o1 = BoardOwnerPerson(old, "e1", "A~1"), o2 = BoardOwnerPerson(old, "e2", "C~1"), o3 = BoardOwnerPerson(old, "e3", "A~1");
        o1.Options = o2.Options = 500;
        string plain = TalentStore.Write(old);
        TalentFile read = TalentStore.Read(plain, out _);
        StaffOptions.Note(read.Of("e1"), "A~1");
        StaffOptions.Note(read.Of("e2"), string.Empty);
        StaffOptions.Note(read.Of("e3"), "A~1");
        StaffOptions.Note(read.Of("e1"), "B~1");   // noted once
        Check(TalentStore.Write(TalentStore.Read(plain, out _)) == plain && StaffOptions.Of(read.Of("e1"), "A~1") == 500 && StaffOptions.Of(read.Of("e1"), "B~1") == 0 && read.Of("e2").Options == 500
              && StaffOptions.Of(read.Of("e2"), "C~1") == 0 && read.Of("e3").Held == null && o3.Options == 0,
            "board owners: ...and a save from before counts them at the firm they work at, where that firm gave any");

        // a merger of the two boards, a move of the building, the firm's end
        StaffOptions.Follow(t.People, "A~1", "B~1", 0.5m);
        Check(StaffOptions.Of(stays, "B~1") == given / 4 && StaffOptions.Of(moved, "B~1") == given / 4 + atB / 4 && held(a) == 0, "board owners: a merger makes them the joint firm's at the exchange of every share");
        var tiny = new TalentFile();
        StaffOptions.Give(BoardOwnerPerson(tiny, "e9", "A~1"), "A~1", 1);
        StaffOptions.Follow(tiny.People, "A~1", "B~1", 0.001m);
        Check(StaffOptions.Of(tiny.People[0], "B~1") == 1, "board owners: ...and what was something stays something");
        var v = new VentureFile();
        Cap gone = FundedCap();
        gone.Place = "D~1";
        v.Caps.Add(b);
        v.Caps.Add(gone);
        StaffOptions.Give(other, "D~1", 70);
        var n = new MoveCount();
        MoveRules.Caps(v, "B~1", "D~1", true, true, ref n, t);
        Check(b.Place == "D~1" && n.CapsDropped == 1 && StaffOptions.Of(moved, "D~1") == given / 4 + atB / 4 && StaffOptions.Of(other, "D~1") == atB / 4 && held(b) == t.People.Sum(p => (long)p.Options),
            "board owners: the options follow a firm that moves to another building, and those of the firm it replaced are gone with it");
        StaffOptions.End(t.People, "D~1");
        Check(t.People.All(p => p.Options == 0 && StaffOptions.Of(p, "D~1") == 0), "board owners: ...and nobody holds anything of a firm that is sold or closed");
        string venture = ModSource(@"Tech\TechDirector.Venture.cs");
        Check(MemberText(venture, "private long HeldIn(Cap c)").Contains("StaffOptions.Of(_people[i].File, c.Place)") && InOrder(MemberText(venture, "private void StartVenture()"), "FollowMoves();", "NoteOptions();")
              && InOrder(MemberText(venture, "private void EndCap(Cap c)"), "_venture.Caps.Remove(c);", "StaffOptions.End(_talent?.People, c.Place);")
              && Occurs(ModSource(@"Tech\TechDirector.Exits.cs") + ModSource(@"Tech\TechDirector.PrivateSale.cs") + ModSource(@"Tech\TechDirector.Money.cs"), "EndCap(c);") == 3
              && Occurs(ModSource(@"Tech\TechDirector.Exits.cs") + ModSource(@"Tech\TechDirector.PrivateSale.cs") + ModSource(@"Tech\TechDirector.Money.cs"), "Caps.Remove(") == 0
              && MemberText(ModSource(@"Tech\TechDirector.Boards.cs"), "private bool SitesDay(Cap c, ref FirmPlace firm, int day)").Contains("StaffOptions.Follow(_talent?.People, from, c.Place);"),
            "board owners: ...in every sale, a wind down, and a joint table that moves to a folded firm");
    }

    // ---------------------------------------------------------------- the game's side

    private static void BoardOwnerSources()
    {
        string boards = ModSource(@"Tech\TechDirector.Boards.cs"), merge = MemberText(boards, "internal BoardDone BoardMerge(");
        Check(InOrder(merge, "if (cash > VentureGame.Cash)", "if (trades && !StockJoined(placeS, placeO, joint))", "reallife_board_why_market", "VentureGame.Pay(cash, VentureGame.BoardCashKey", "_venture.Caps.Remove(o);",
                "_venture.Caps.Add(joint);", "ExitRules.Merged(es, ss.Stage, joint.Stage);"),
            "board owners: a merger asks the cash and the market first, with the joining firm's own cap table still there, and changes nothing when either says no");
        Check(merge.Contains("VentureGame.Pay(cash, VentureGame.BoardCashKey, fs.File.Name + \" + \" + fo.File.Name, null, true);"),
            "board owners: the player's cash for other owners' shares is booked at no address, so it is no spending of the firm's out of its investors' money");
        Check(Occurs(boards, "StockBridges.Join(") == 0 && ModSource(@"Tech\TechDirector.ExitStock.cs").Contains("StockBridges.Join(ExitStockRules.Joining(joint, now, joins, StockDebt(joint)))"),
            "board owners: the stock is told of the shares and the business in one place");
        Check(MemberText(ModSource(@"Tech\TechDirector.Terms.cs"), "internal long MarketOf(string place)").Contains("+ SitesValue(place, false);")
              && ModSource(@"Tech\TechDirector.Deals.cs").Contains("+ SitesValue(place, false);"),
            "board owners: an offer is compared with the worth it was made on, every firm of the cap table in it");
        string demo = MemberText(ModSource(@"Tech\TechDirector.Founding.cs"), "private void DemoDay(");
        Check(InOrder(demo, "c = c ?? SiteCap(f.Place);", "f.DemoHeld = true;", "+ SitesValue(c.Place, false);", "HasStock(c.Place) ? 0 : FoundCatalogue.DemoSheets", "TechApp.CapRow + c.Place"),
            "board owners: a demo day prices every firm of the cap table, and a firm that joined another since has its day for the joint firm");
        string sale = ModSource(@"Economy\Services\ServicesDirector.Sale.cs");
        Check(InOrder(MemberText(sale, "private void SaleDay(int day)"), "if (HeldWhy(reg) != null)", "_state.Unlist(l.Place);", "if (SaleRules.OfferDue(l, day) && AllHere(l.Place))"),
            "board owners: a firm that merged, or whose sale a contract holds, leaves the market in the morning, before a buyer makes an offer nobody could take");
        Check(InOrder(MemberText(sale, "public void List(string place, int step)"), "string why = HeldWhy(reg);", "Notifications.ShowError(why);", "SaleRules.List("), "board owners: ...and is not put on it, with the reason told");
        Check(InOrder(MemberText(ModSource(@"Tech\TechDirector.Money.cs"), "internal void Siblings("), "Cap c = JointCap(place);", "!OfCap(c, at)"),
            "board owners: a firm of the same cap table is no business to overpay: its money is the same investors'");
        Check(InOrder(MemberText(ModSource(@"Tech\Venture\TechApp.Exits.cs"), "private void ExitOffers("), "SaleTermText.AllGo(_director, place)", "reallife_exit_offer_none")
              && InOrder(MemberText(ModSource(@"Ui\Tech\TechLive.Exits.cs"), "OffersCard("), "SaleTermText.AllGo(_d, place)", "reallife_exit_offer_none")
              && MemberText(ModSource(@"Tech\TechDirector.Exits.cs"), "private void FirmExitsDay(int day)").Contains("long mrr = JointMonth(place);"),
            "board owners: the Exits page of a joint firm says that all its firms go together, and buyers count the takings of them all");
        Check(MemberText(boards, "internal static string BoardOwnerName(int kind, int who)").Contains("FoundText.InvestorName(who)")
              && MemberText(ModSource(@"Tech\Founding\FoundText.cs"), "public static string InvestorName(int who)").Contains("reallife_found_holder_family"),
            "board owners: friends and family go by the player's language at the boards as on the cap table");
    }
}
