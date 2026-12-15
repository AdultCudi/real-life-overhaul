using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Rivals;

// Checks for a seat on a tycoon's board (Scripts/Rivals: RivalRules.Board, RivalDirector.Board): the figures and their tie to the market's disclosure step, the run of days
// the stake must stand, a seat's effect on the draw of a move over four hundred days (one tycoon seated, all three, the option off), what taking it ends and what it leaves,
// its loss and the board's rest, the save's line (an old one, a later one, a skipped stretch of days), the sixth counter's tables, the cost of a day's watch, and the words
// and the wiring in the sources. Run under EconomyCheck --rivals and --rivals-board.
internal static partial class Program
{
    private static void RivalBoard()
    {
        RivalBoardFigures();
        RivalBoardRun();
        RivalBoardTake();
        RivalBoardLoss();
        RivalBoardSave();
        RivalBoardSpeed();
        RivalBoardWords();
        RivalBoardSources();
    }

    // The watch of one tycoon on one day with the player's shares out of a million.
    private static BoardEvent RivalBoardDay(RivalFile f, int tycoon, long held, int day, bool listed = true, bool on = true)
    {
        return RivalRules.BoardWatch(f, tycoon, held, 1000000L, listed, day, day - 1, on);
    }

    // ---------------------------------------------------------------- the figures

    private static void RivalBoardFigures()
    {
        bool onStep = RivalCatalogue.BoardBp == ExtrasCatalogue.DiscloseStepBp && BlockRules.StepOf(RivalCatalogue.BoardBp) == RivalCatalogue.BoardBp
                      && BlockRules.StepOf(RivalCatalogue.BoardBp - 1) == 0 && RivalCatalogue.BoardBp == 500;
        bool reachable = RivalCatalogue.BoardBp <= MarketCatalogue.HoldingCapBp[0] && RivalCatalogue.BoardBp <= MarketCatalogue.HoldingFloatBp;
        Check(onStep && reachable && RivalCatalogue.BoardWaitDays == 7 && RivalCatalogue.BoardRestDays == 30,
            "rivals board: a seat needs 5% of a holding, the market's own first disclosure step, under the smallest cap of one holder and under the float, so it can be had at every setting; a week to wait, a month of rest");
        int n = (int)RivalCounter.Count;
        bool tables = n == 6 && RivalCounter.Board == (RivalCounter)5 && RivalCatalogue.CounterShare.Length == n && RivalCatalogue.CounterLeast.Length == n && RivalCatalogue.CounterMost.Length == n
                      && RivalCatalogue.CounterTierScale.Length == n && RivalCatalogue.CounterRestDays.Length == n && RivalCatalogue.CounterNames.Length == n && new Tycoon().CounterDay.Length == n
                      && (int)RivalWhy.Count == 11 && (int)RivalWhy.BoardShort == 7 && (int)RivalWhy.BoardClosed == 10;
        Check(tables, "rivals board: the sixth counter has a row in every table indexed by the counters, and the four reasons are numbered after the old ones");
        bool hostile = RivalCatalogue.Hostile.Length == (int)RivalMoveKind.Count;
        for (int k = 0; k < (int)RivalMoveKind.Count; k++)
        {
            hostile &= RivalCatalogue.Hostile[k] == (k != (int)RivalMoveKind.Borrowed && k != (int)RivalMoveKind.Shares);
        }
        Check(hostile, "rivals board: nine kinds of move are aimed at the player; the loan and the block of shares are the tycoon's own business");
        Check(RivalRules.CounterCost(RivalCounter.Board, 5000000000L, 1000) == 0 && RivalCatalogue.CounterRestDays[(int)RivalCounter.Board] == 0,
            "rivals board: a seat costs nothing, and the stake is its price");
    }

    // ---------------------------------------------------------------- the run of days

    private static void RivalBoardRun()
    {
        // The run of days: 499 bp is nothing, 500 starts it, a day under ends it, a full week on the seat opens it, once.
        var f = RivalRules.Open(3, 1, 1000);
        RivalRules.Activate(f, 3, 1, 1000);
        Tycoon t = f.Tycoons[0];
        RivalBoardDay(f, 0, 49999L, 10);
        bool none = t.BoardSince == -1 && RivalRules.BoardWhy(f, 0, 499, true, 10, true) == RivalWhy.BoardShort;
        RivalBoardDay(f, 0, 50000L, 11);
        bool started = t.BoardSince == 11 && RivalRules.BoardWhy(f, 0, 500, true, 11, true) == RivalWhy.BoardWait && RivalRules.BoardOpenDay(t, 11) == 18;
        RivalBoardDay(f, 0, 49999L, 12);
        bool reset = t.BoardSince == -1;
        BoardEvent said = BoardEvent.None;
        for (int day = 13; day <= 20; day++)
        {
            BoardEvent e = RivalBoardDay(f, 0, 52000L, day);
            said = e != BoardEvent.None ? e : said;
            if (day == 19)
            {
                // six days after the run began: not yet
                none &= e == BoardEvent.None && RivalRules.BoardWhy(f, 0, 520, true, day, true) == RivalWhy.BoardWait && !RivalRules.BoardClaimable(t, day);
            }
        }
        bool seventh = t.BoardSince == 13 && said == BoardEvent.Ready && RivalRules.BoardClaimable(t, 20) && RivalRules.BoardWhy(f, 0, 520, true, 20, true) == RivalWhy.None;
        Check(none && started && reset && seventh,
            "rivals board: 499 bp starts no run, 500 does, a day under ends it, and a week after the run began the seat opens (told once)");
        Check(RivalBoardDay(f, 0, 52000L, 21) == BoardEvent.None && RivalBoardDay(f, 0, 52000L, 22) == BoardEvent.None && RivalRules.BoardWhy(f, 0, 520, true, 22, true) == RivalWhy.None,
            "rivals board: once open the seat stays open and says so only the first day");

        // The day named before the stake has been seen by a pass is the day the seat can really be asked: bought on day 40 after that day's pass, the run starts at day 41's.
        var early = RivalRules.Open(6, 1, 1000);
        RivalRules.Activate(early, 3, 1, 1000);
        Tycoon et = early.Tycoons[0];
        RivalBoardDay(early, 0, 1L, 40);
        int named = RivalRules.BoardOpenDay(et, 40);
        BoardEvent asked = BoardEvent.None;
        bool onNamed = true;
        for (int day = 41; day <= named; day++)
        {
            asked = RivalBoardDay(early, 0, 50000L, day);
            onNamed &= day < named ? !RivalRules.BoardClaimable(et, day) && RivalRules.BoardWhy(early, 0, 500, true, day, true) == RivalWhy.BoardWait
                : RivalRules.BoardClaimable(et, day) && RivalRules.BoardWhy(early, 0, 500, true, day, true) == RivalWhy.None && asked == BoardEvent.Ready;
        }
        Check(named == 48 && onNamed && RivalRules.BoardOpenDay(et, 44) == 48, "rivals board: a stake bought after a day's pass names the day its run really opens the seat, and the seat is open on that day and not before");

        // The share is written as it is tested: a stake short of the least never reads as the least.
        bool written = RivalRules.ShareTenths(RivalCatalogue.BoardBp) * 10 == RivalCatalogue.BoardBp && RivalRules.ShareTenths(497) == 49 && RivalRules.ShareTenths(310) == 31 && RivalRules.ShareTenths(-5) == 0;
        for (int bp = 0; bp < RivalCatalogue.BoardBp; bp++)
        {
            written &= RivalRules.ShareTenths(bp) * 10 <= bp && RivalRules.ShareTenths(bp) < RivalRules.ShareTenths(RivalCatalogue.BoardBp);
        }
        Check(written, "rivals board: a stake short of the least is never written as the least (4.97 per cent is 4.9%, not 5%)");

        // A stake sold under the least at least once a week buys nothing.
        var g = RivalRules.Open(4, 1, 1000);
        RivalRules.Activate(g, 3, 1, 1000);
        bool flip = true;
        for (int day = 30; day < 60; day++)
        {
            BoardEvent e = RivalBoardDay(g, 1, day % 7 == 6 ? 10000L : 900000L, day);
            flip &= e != BoardEvent.Ready && !RivalRules.BoardClaimable(g.Tycoons[1], day);
        }
        Check(flip, "rivals board: a stake that falls under the least at least once a week never opens the seat");

        // The holding off the market, the tycoon out, the option off: no run.
        var h = RivalRules.Open(5, 1, 1000);
        RivalRules.Activate(h, 3, 1, 1000);
        RivalBoardDay(h, 0, 90000L, 5, false);
        RivalBoardDay(h, 1, 90000L, 5, true, false);
        RivalBoardDay(h, 2, 90000L, 5);
        Check(h.Tycoons[0].BoardSince == -1 && h.Tycoons[1].BoardSince == -1 && h.Tycoons[2].BoardSince == 5 && RivalRules.BoardWhy(h, 0, 900, false, 5, true) == RivalWhy.NoHolding
              && RivalRules.BoardWhy(h, 1, 900, true, 5, false) == RivalWhy.Out && RivalRules.BoardWhy(new RivalFile(), 0, 900, true, 5, true) == RivalWhy.Out
              && RivalRules.BoardWhy(h, 7, 900, true, 5, true) == RivalWhy.Out && RivalBoardDay(h, 9, 1L, 5) == BoardEvent.None,
            "rivals board: no run while their holding is off the market or the option is off, and a tycoon who is out or unknown has no seat to ask for");

        // The draw: a seated tycoon starts no move against the player but goes on with their own loans and blocks; the others go on whole; all three seated: nothing against the player, and tomorrow is asked again.
        string seated = RivalBoardMoves(1 << 1, true, out int[] one, out int[] oneOwn);
        Check(one[1] == 0 && oneOwn[1] > 3 && one[0] > 3 && one[2] > 3,
            "rivals board: four hundred days with the second tycoon seated: no move against the player, their own loans and blocks go on, the others' go on (" + one[0] + ", " + one[1] + ", " + one[2] + "; own " + oneOwn[1] + ")");
        RivalBoardMoves(7, true, out int[] all, out int[] allOwn);
        var k = RivalRules.Open(6, 1, 1000);
        RivalRules.Activate(k, 3, 1, 1000);
        for (int i = 0; i < 3; i++)
        {
            k.Tycoons[i].BoardDay = 40;
        }
        RivalWorld w = RivalWorldOf(4000000000L);
        w.Board = true;
        k.NextMoveDay = 100;
        RivalMove none3 = RivalRules.Announce(k, w, 100, RivalCatalogue.Hard, false);
        bool noneHostile = true;
        bool someOwn = false;
        for (int i = 0; i < k.Tycoons.Length; i++)
        {
            for (int kind = 0; kind < (int)RivalMoveKind.Count; kind++)
            {
                bool can = RivalRules.Available(k, k.Tycoons[i], (RivalMoveKind)kind, w, 100, 3);
                noneHostile &= !(can && RivalCatalogue.Hostile[kind]);
                someOwn |= can && !RivalCatalogue.Hostile[kind];
            }
        }
        Check(all[0] == 0 && all[1] == 0 && all[2] == 0 && allOwn[0] > 3 && allOwn[1] > 3 && allOwn[2] > 3 && noneHostile && someOwn && none3 != null && !RivalCatalogue.Hostile[(int)none3.Kind] && k.Moves.Count == 1,
            "rivals board: with all three seated no move against the player is announced or available, and their own loans and blocks go on (" + allOwn[0] + ", " + allOwn[1] + ", " + allOwn[2] + ", " + noneHostile + ", " + someOwn + ")");
        string noSeats = RivalBoardMoves(0, true, out int[] free, out int[] _);
        string optionOff = RivalBoardMoves(7, false, out int[] _, out int[] _);
        string again = RivalBoardMoves(1 << 1, true, out int[] _, out int[] _);
        Check(optionOff == noSeats && again == seated && seated != noSeats && free[1] > 3,
            "rivals board: with the option off seats change nothing (the same moves as with none, line for line), and the same seats give the same moves every time");
    }

    // Four hundred days of a rich player's rivals with the seats in the mask held from the start; the moves announced as one line, and how many each tycoon made.
    // byTycoon counts the moves against the player, own the tycoon's own loans and blocks of listed companies.
    private static string RivalBoardMoves(int mask, bool on, out int[] byTycoon, out int[] own)
    {
        var f = RivalRules.Open(4242, 1, 1000);
        RivalRules.Activate(f, 3, 1, 1000);
        for (int i = 0; i < 3; i++)
        {
            if ((mask & (1 << i)) != 0)
            {
                f.Tycoons[i].BoardDay = 1;
                f.Tycoons[i].BoardSince = 1;
            }
        }
        RivalWorld w = RivalWorldOf(4000000000L);
        w.Board = on;
        byTycoon = new int[3];
        own = new int[3];
        var b = new StringBuilder();
        var land = new List<RivalMove>();
        var end = new List<RivalMove>();
        for (int day = 2; day <= 401; day++)
        {
            w.Cycle = day / 90 % 4;
            RivalDayReport r = RivalRules.Day(f, w, day, RivalCatalogue.Hard);
            RivalMove made = r.Announced > 0 ? f.Move(r.Announced) : null;
            if (made != null)
            {
                (RivalCatalogue.Hostile[(int)made.Kind] ? byTycoon : own)[made.Tycoon]++;
                b.Append(day).Append(':').Append(made.Id).Append(':').Append(made.Tycoon).Append(':').Append((int)made.Kind).Append(';');
            }
            RivalRules.Due(f, day, land, end);
            foreach (RivalMove m in land)
            {
                RivalRules.Landed(f, m, day, true);
            }
            foreach (RivalMove m in end)
            {
                RivalRules.Ended(m);
            }
        }
        return b.ToString();
    }

    // ---------------------------------------------------------------- taking the seat

    private static void RivalBoardTake()
    {
        var f = RivalRules.Open(7, 1, 1000);
        RivalRules.Activate(f, 3, 1, 1000);
        RivalWorld w = RivalWorldOf(3000000000L);
        int day = 30;
        Tycoon me = f.Tycoons[0];
        RivalMove Running(RivalMoveKind kind)
        {
            RivalMove m = RivalRules.Make(f, me, kind, w, day, 3, RivalCatalogue.Normal);
            RivalRules.Landed(f, m, day + 2, true);
            return m;
        }
        RivalMove property = Running(RivalMoveKind.Property), outlet = Running(RivalMoveKind.Outlet), lobby = Running(RivalMoveKind.Lobby), prices = Running(RivalMoveKind.PriceRise);
        RivalMove over = Running(RivalMoveKind.Property);
        RivalRules.Ended(over);
        var coming = new List<RivalMove>();
        foreach (RivalMoveKind kind in new[] { RivalMoveKind.Poach, RivalMoveKind.Suit, RivalMoveKind.Press, RivalMoveKind.Stake, RivalMoveKind.Bid })
        {
            coming.Add(RivalRules.Make(f, me, kind, w, day + 3, 3, RivalCatalogue.Normal));
        }
        RivalMove loan = RivalRules.Make(f, me, RivalMoveKind.Borrowed, w, day + 3, 3, RivalCatalogue.Normal);
        RivalMove block = Running(RivalMoveKind.Shares);
        bool before = RivalRules.Premium(f, property.District) > 0 && RivalRules.OutletDip(f, outlet.District, outlet.Type) < 0 && RivalRules.PriceWar(f) < 0 && RivalRules.InspectionWeight(f) > 0
                      && RivalRules.RentRise(f, property.Place, 1000) > 0;
        Check(before && over.State == RivalMoveState.Over && block.State == RivalMoveState.Over && coming.Count == 5,
            "rivals board: the file before the seat has every kind of move running, announced or over");

        RivalCounterNote note = RivalRules.TakeBoard(f, 0, day + 4, out int stopped);
        bool ended = property.State == RivalMoveState.Stopped && outlet.State == RivalMoveState.Stopped && lobby.State == RivalMoveState.Stopped && prices.State == RivalMoveState.Stopped;
        foreach (RivalMove m in coming)
        {
            ended &= m.State == RivalMoveState.Stopped;
        }
        Check(ended && stopped == 9 && note != null && note.Kind == RivalCounter.Board && note.Cost == 0 && note.Tycoon == 0 && note.Move == property.Id && f.Counters.Count == 1,
            "rivals board: taking the seat ends the four running moves and the five announced ones aimed at the player (" + stopped + " of them), and notes it, free, against the first");
        Check(RivalRules.Premium(f, property.District) == 0 && RivalRules.OutletDip(f, outlet.District, outlet.Type) == 0 && RivalRules.PriceWar(f) == 0 && RivalRules.InspectionWeight(f) == 0
              && RivalRules.RentRise(f, property.Place, 1000) == 0 && f.Pending() == loan,
            "rivals board: with the seat the buying up's premium and rent rise, the business near yours, the price war and the lobbying read nothing");
        Check(loan.State == RivalMoveState.Announced && block.State == RivalMoveState.Over && over.State == RivalMoveState.Over && me.BoardDay == day + 4 && me.Seated
              && me.CounterDay[(int)RivalCounter.Board] == day + 4 && RivalRules.Seated(f, me, new RivalWorld { Board = true }) && !RivalRules.Seated(f, me, new RivalWorld()),
            "rivals board: their loan, their block of shares and a move that was over are left alone, and a seat counts only with the option on");

        // Another tycoon's moves are not touched, and their reads stay.
        var g = RivalRules.Open(8, 1, 1000);
        RivalRules.Activate(g, 3, 1, 1000);
        RivalMove mine = RivalRules.Make(g, g.Tycoons[0], RivalMoveKind.Lobby, w, 40, 3, RivalCatalogue.Normal);
        RivalMove theirs = RivalRules.Make(g, g.Tycoons[1], RivalMoveKind.Lobby, w, 40, 3, RivalCatalogue.Normal);
        RivalRules.Landed(g, mine, 42, true);
        RivalRules.Landed(g, theirs, 42, true);
        RivalRules.TakeBoard(g, 0, 43, out int _);
        Check(mine.State == RivalMoveState.Stopped && theirs.State == RivalMoveState.Running && RivalRules.InspectionWeight(g) == (int)theirs.Amount && RivalRules.TakeBoard(g, 5, 43, out int _) == null,
            "rivals board: only the seated tycoon's moves end, the others' run on, and there is no seat on a tycoon who is not there");
        var out3 = RivalRules.Open(9, 1, 1000);
        Check(RivalRules.TakeBoard(out3, 0, 5, out int none) == null && none == 0 && out3.Counters.Count == 0 && out3.Tycoons[0].BoardDay == -1,
            "rivals board: a tycoon who has not come forward cannot be given a seat");
    }

    // ---------------------------------------------------------------- losing it

    private static void RivalBoardLoss()
    {
        var f = RivalRules.Open(11, 1, 1000);
        RivalRules.Activate(f, 3, 1, 1000);
        Tycoon t = f.Tycoons[2];
        t.BoardDay = 10;
        t.BoardSince = 3;
        Check(RivalBoardDay(f, 2, 50000L, 20) == BoardEvent.None && t.BoardDay == 10 && RivalRules.BoardWhy(f, 2, 500, true, 20, true) == RivalWhy.BoardHeld,
            "rivals board: a seat is kept while the stake stands at the least, and the seat cannot be asked for twice");
        BoardEvent lost = RivalBoardDay(f, 2, 49999L, 21);
        Check(lost == BoardEvent.Lost && t.BoardDay == -1 && t.BoardSince == -1 && t.BoardRestUntil == 21 + RivalCatalogue.BoardRestDays && !t.Seated,
            "rivals board: a stake that falls under the least loses the seat on that day's watch, and the board closes for " + RivalCatalogue.BoardRestDays + " days");
        // Held all through the rest: closed until the rest is over, then open at once (the week is long since served), told on the first day it is.
        bool closed = true;
        BoardEvent early = BoardEvent.None;
        for (int day = 22; day <= 50; day++)
        {
            early = RivalBoardDay(f, 2, 60000L, day) == BoardEvent.Ready ? BoardEvent.Ready : early;
            closed &= RivalRules.BoardWhy(f, 2, 600, true, day, true) == RivalWhy.BoardClosed;
        }
        BoardEvent first = RivalBoardDay(f, 2, 60000L, 51);
        Check(closed && early == BoardEvent.None && first == BoardEvent.Ready && RivalRules.BoardWhy(f, 2, 600, true, 51, true) == RivalWhy.None && RivalRules.BoardWhy(f, 2, 400, true, 51, true) == RivalWhy.BoardShort,
            "rivals board: the board stays closed until its rest is over, and a stake held all through it opens the seat that day, told once");
        // Sold under the least during the rest, bought back: the week runs from the day it was bought back, and the rest is the later of the two.
        var h = RivalRules.Open(16, 1, 1000);
        RivalRules.Activate(h, 3, 1, 1000);
        h.Tycoons[0].BoardDay = 2;
        RivalBoardDay(h, 0, 1L, 21);
        RivalBoardDay(h, 0, 60000L, 40);
        BoardEvent heldAt = RivalBoardDay(h, 0, 60000L, 52);
        Check(h.Tycoons[0].BoardRestUntil == 51 && h.Tycoons[0].BoardSince == 40 && heldAt == BoardEvent.None && RivalRules.BoardWhy(h, 0, 600, true, 52, true) == RivalWhy.None
              && RivalBoardDay(h, 0, 1L, 53) == BoardEvent.None && RivalRules.BoardWhy(h, 0, 600, true, 54, true) == RivalWhy.BoardWait && RivalRules.BoardOpenDay(h.Tycoons[0], 54) == 62,
            "rivals board: a stake sold during the rest and bought back starts its week again from the day it was bought, and the line says the day it opens");

        // The option off drops a seat without a rest; a holding off the market does too; a tycoon taken over loses it.
        var g = RivalRules.Open(12, 1, 1000);
        RivalRules.Activate(g, 3, 1, 1000);
        for (int i = 0; i < 3; i++)
        {
            g.Tycoons[i].BoardDay = 5;
            g.Tycoons[i].BoardSince = 1;
        }
        BoardEvent off = RivalBoardDay(g, 0, 90000L, 30, true, false);
        BoardEvent gone = RivalBoardDay(g, 1, 90000L, 30, false);
        RivalRules.Defeat(g, 2, 30, 0, 0);
        Check(off == BoardEvent.None && g.Tycoons[0].BoardDay == -1 && g.Tycoons[0].BoardRestUntil == 0 && gone == BoardEvent.Lost && g.Tycoons[1].BoardDay == -1 && g.Tycoons[1].BoardRestUntil == 0
              && g.Tycoons[2].BoardDay == -1 && g.Tycoons[2].BoardSince == -1 && !g.Tycoons[2].Seated,
            "rivals board: with the option off or the holding off the market a seat is dropped with no rest, and a takeover takes it with the tycoon");
        Tycoon lastly = g.Tycoons[0];
        lastly.BoardDay = 7;
        RivalRules.BoardLose(lastly, 50, true);
        Check(lastly.BoardDay == -1 && lastly.BoardRestUntil == 50 + RivalCatalogue.BoardRestDays, "rivals board: a lost seat sets the rest from the day it was lost");
    }

    // ---------------------------------------------------------------- the save's line

    private static void RivalBoardSave()
    {
        var f = RivalRules.Open(13, 3, 1200);
        RivalRules.Activate(f, 3, 3, 1200);
        f.Tycoons[1].BoardSince = 21;
        f.Tycoons[1].BoardDay = 28;
        f.Tycoons[1].BoardRestUntil = 90;
        f.Tycoons[1].CounterDay[(int)RivalCounter.Board] = 28;
        RivalRules.TakeBoard(f, 2, 33, out int _);
        string line = RivalStore.Write(f);
        RivalFile back = RivalStore.Read(line, out int version);
        Check(back != null && version == RivalStore.Version && RivalStore.Write(back) == line && back.Tycoons[1].BoardSince == 21 && back.Tycoons[1].BoardDay == 28 && back.Tycoons[1].BoardRestUntil == 90
              && back.Tycoons[1].CounterDay[(int)RivalCounter.Board] == 28 && back.Tycoons[2].Seated && back.Counters.Count == 1 && back.Counters[0].Kind == RivalCounter.Board,
            "rivals board save: a seat, its run and its rest, and the counter of kind five round trip, and the line is written again exactly");

        // An older line: a tycoon with five counter days and none of the three new fields (the version before the seats wrote exactly this).
        var rows = new List<string>(line.Split('\n'));
        for (int i = 0; i < rows.Count; i++)
        {
            if (!rows[i].StartsWith("T|", StringComparison.Ordinal))
            {
                continue;
            }
            string[] c = rows[i].Split('|');
            string[] days = c[13].Split(',');
            c[13] = string.Join(",", days, 0, 5);
            rows[i] = string.Join("|", c, 0, 16);
        }
        RivalFile old = RivalStore.Read(string.Join("\n", rows), out int _);
        Check(old != null && old.Tycoons[1].BoardDay == -1 && old.Tycoons[1].BoardSince == -1 && old.Tycoons[1].BoardRestUntil == 0 && !old.Tycoons[1].Seated && !old.Tycoons[2].Seated
              && old.Tycoons[1].CounterDay[(int)RivalCounter.Board] == -1000 && old.Tycoons[1].Worth == f.Tycoons[1].Worth && old.Tycoons[1].CounterDay[2] == f.Tycoons[1].CounterDay[2],
            "rivals board save: a line from before the seats loads with no seat, no run and no rest, and everything else as it was");

        // A later version's tycoon line: more fields than this one knows.
        var more = new List<string>(line.Replace("RV|1|", "RV|2|").Split('\n'));
        for (int i = 0; i < more.Count; i++)
        {
            if (more[i].StartsWith("T|", StringComparison.Ordinal))
            {
                more[i] += "|7|8";
            }
        }
        RivalFile newer = RivalStore.Read(string.Join("\n", more), out int laterVersion);
        Check(newer != null && laterVersion == 2 && newer.Tycoons[1].BoardDay == 28 && newer.Tycoons[2].Seated, "rivals board save: a later version's line, with more fields on a tycoon, is read as far as it goes");

        // The old reader's side: the first sixteen fields of the new tycoon line are what it read, and its five counter days are the first five.
        string[] fields = Array.Find(line.Split('\n'), r => r.StartsWith("T|1|", StringComparison.Ordinal)).Split('|');
        string[] known = fields[13].Split(',');
        bool oldReads = fields.Length == 19 && known.Length == 6;
        for (int k = 0; k < 5; k++)
        {
            oldReads &= int.TryParse(known[k], out int _);
        }
        Check(oldReads, "rivals board save: what an older version reads of a tycoon (sixteen fields, five counter days) is where it was");

        // A skipped stretch of days moves the three dates on; a date never set stays unset, and a rest already over is left.
        var r2 = RivalRules.Open(14, 1, 1000);
        RivalRules.Activate(r2, 3, 1, 1000);
        r2.SettledDay = 100;
        r2.Tycoons[0].BoardSince = 20;
        r2.Tycoons[0].BoardDay = 25;
        r2.Tycoons[0].BoardRestUntil = 160;
        r2.Tycoons[1].BoardRestUntil = 50;
        int skipped = RivalRules.Resume(r2, 111);
        Check(skipped == 10 && r2.Tycoons[0].BoardSince == 30 && r2.Tycoons[0].BoardDay == 35 && r2.Tycoons[0].BoardRestUntil == 170 && r2.Tycoons[1].BoardSince == -1 && r2.Tycoons[1].BoardDay == -1
              && r2.Tycoons[1].BoardRestUntil == 50 && r2.Tycoons[2].BoardRestUntil == 0,
            "rivals board save: after days when nothing was played the run, the seat and the rest move on by them, a date never set stays unset and a rest already over is left");
    }

    // ---------------------------------------------------------------- a day's watch in time

    private static void RivalBoardSpeed()
    {
        RivalBoardWatches(1000, out int _);
        long before = GC.GetAllocatedBytesForCurrentThread();
        double ns = RivalBoardWatches(1000000, out int told);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(told >= 0 && bytes < 4096 && ns < 2000.0, "rivals board speed: a tycoon's day on the watch takes " + ns.ToString("0") + " nanoseconds on average (under 2000) and allocates nothing (" + bytes + " bytes in a million)");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double RivalBoardWatches(int times, out int told)
    {
        var f = RivalRules.Open(15, 1, 1000);
        RivalRules.Activate(f, 3, 1, 1000);
        told = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < times; i++)
        {
            long held = i % 40 < 20 ? 60000L : 10000L;
            told += (int)RivalRules.BoardWatch(f, i % 3, held, 1000000L, true, 10 + i / 3, 9 + i / 3, true);
        }
        sw.Stop();
        return sw.Elapsed.TotalMilliseconds * 1000000.0 / times;
    }

    // ---------------------------------------------------------------- the words (English: the translator comes after)

    private static readonly string[] RivalBoardKeys =
    {
        "reallife_rival_counter_board", "reallife_rival_about_board", "reallife_rival_confirm_board", "reallife_rival_done_board", "reallife_rival_done_board_quiet", "reallife_rival_paper_done_board",
        "reallife_rival_free", "reallife_rival_label_board", "reallife_rival_board_short", "reallife_rival_board_wait", "reallife_rival_board_ready", "reallife_rival_board_held",
        "reallife_rival_board_closed", "reallife_rival_why_board_short", "reallife_rival_why_board_wait", "reallife_rival_why_board_held", "reallife_rival_why_board_closed",
        "reallife_rival_note_board_ready", "reallife_rival_note_board_lost", "reallife_rival_note_board_gone", "reallife_rival_test_board", "reallife_rival_test_board_lost",
        "reallife_rival_test_board_done",
        "reallife_rival_test_board_lost_done", "reallife_rival_test_board_none", "reallife_rival_test_board_all", "reallife_rival_board_opt", "reallife_opt_tip_rivals_board"
    };

    private static void RivalBoardWords()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] _);
        if (words.Length == 0 || words[0] == null)
        {
            Check(false, "rivals board words: the English file is not where the checks look for it");
            return;
        }
        Dictionary<string, string> en = words[0];
        var missing = new List<string>();
        var rough = new List<string>();
        foreach (string key in RivalBoardKeys)
        {
            if (!en.TryGetValue(key, out string text) || string.IsNullOrWhiteSpace(text))
            {
                missing.Add(key);
                continue;
            }
            if (text.Contains("!") || text.Contains(";") || text.Contains("—") || text.Contains("–") || text.Contains(" - "))
            {
                rough.Add(key);
            }
        }
        Check(missing.Count == 0 && rough.Count == 0, "rivals board words: every text of the seat is in English, with no exclamation mark, semicolon or dash"
                                                      + (missing.Count > 0 ? "; missing " + string.Join(", ", missing) : string.Empty) + (rough.Count > 0 ? "; style " + string.Join(", ", rough) : string.Empty));
        // The names each text is filled with, as the code gives them.
        var want = new Dictionary<string, string>
        {
            { "reallife_rival_confirm_board", "holding needed rival" }, { "reallife_rival_done_board", "count holding needed rival" }, { "reallife_rival_done_board_quiet", "holding needed rival" },
            { "reallife_rival_paper_done_board", "holding quip rival" }, { "reallife_rival_board_short", "held needed" }, { "reallife_rival_board_wait", "day held" },
            { "reallife_rival_board_ready", "held" }, { "reallife_rival_board_held", "needed" }, { "reallife_rival_board_closed", "day" },
            { "reallife_rival_note_board_ready", "holding rival" }, { "reallife_rival_note_board_lost", "days holding needed rival" }, { "reallife_rival_note_board_gone", "holding rival" },
            { "reallife_rival_test_board_done", "count holding needed rival" }, { "reallife_rival_test_board_lost_done", "days rival" }
        };
        var wrong = new List<string>();
        foreach (KeyValuePair<string, string> w in want)
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            if (en.TryGetValue(w.Key, out string text))
            {
                foreach (Match m in Regex.Matches(text, @"\{([a-z_]+)\}"))
                {
                    names.Add(m.Groups[1].Value);
                }
            }
            if (string.Join(" ", names) != w.Value)
            {
                wrong.Add(w.Key + " (" + string.Join(" ", names) + ")");
            }
        }
        Check(wrong.Count == 0, "rivals board words: each text is filled with the names the code gives it" + (wrong.Count > 0 ? ": " + string.Join(", ", wrong) : string.Empty));
        var longNotes = new List<string>();
        foreach (string key in RivalBoardKeys)
        {
            if ((key.StartsWith("reallife_rival_note_", StringComparison.Ordinal) || key.StartsWith("reallife_rival_done_", StringComparison.Ordinal) || key.StartsWith("reallife_rival_test_board_", StringComparison.Ordinal))
                && en.TryGetValue(key, out string e) && e.Length > 240)
            {
                longNotes.Add(key);
            }
        }
        string label = en.TryGetValue("reallife_rival_board_opt", out string l) ? l : string.Empty, tip = en.TryGetValue("reallife_opt_tip_rivals_board", out string t) ? t : string.Empty;
        Check(longNotes.Count == 0 && label.Split(' ').Length <= 9 && label.Length <= 60 && tip.Split(' ').Length <= 32 && tip.Length <= 190 && label.Length > 0 && tip.Length > 0,
            "rivals board words: every notice at most 240 characters, the option's label at most 9 words and 60 characters and its tip at most 32 words and 190 (" + label.Split(' ').Length + ", "
            + tip.Split(' ').Length + " words, " + tip.Length + " characters)");
        string guide = en.TryGetValue("reallife_guide_rivals", out string g) ? g : string.Empty;
        Check(guide.Contains("# A seat on their board") && guide.Contains("{rival_board_share}") && guide.Contains("{rival_board_wait}") && guide.Contains("{rival_board_rest}")
              && guide.Contains("<b>Take a seat on the board</b>") && guide.Contains("<b>Board seat for a big stake in a rival</b>") && en["reallife_rival_counter_board"] == "Take a seat on the board"
              && en["reallife_rival_label_board"] == "Board seat" && en["reallife_rival_board_opt"] == "Board seat for a big stake in a rival",
            "rivals board words: the Guide's page has its section on the seat and the option, and the names it writes in bold are the texts of the counter, the row and the option");
    }

    // ---------------------------------------------------------------- the wiring in the sources

    private static void RivalBoardSources()
    {
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul"));
        string Read(string path) => System.IO.File.ReadAllText(System.IO.Path.Combine(root, path)).Replace("\r\n", "\n");
        string settings = Read(@"Scripts\Core\Settings.cs"), mod = Read(@"Scripts\Core\RealLifeOverhaulMod.cs"), tree = Read(@"Scripts\Meta\OptionsTree.cs"), guide = Read(@"Scripts\Rivals\RivalGuide.cs");
        Check(settings.Contains("RivalsBoardId = \"rivals_board\"") && settings.Contains("public static bool RivalsBoard = true;") && settings.Contains("RivalsBoard = Bool(modId, RivalsBoardId, RivalsBoard);")
              && mod.Contains("AddToggle(Settings.RivalsBoardId, \"reallife_rival_board_opt\"") && tree.Contains("\"rivals_holdings\", \"rivals_board\")") && guide.Contains("Settings.RivalsBoardId")
              && guide.Contains(".Fact(\"rival_board_share\"") && guide.Contains(".Fact(\"rival_board_wait\"") && guide.Contains(".Fact(\"rival_board_rest\""),
            "rivals board sources: the option is saved, read, on the options page, in the options tree and the Guide's list, and the Guide fills its three figures");
        Check(mod.Contains("AddButton(\"reallife_rival_test_board\", () => Rivals.RivalDirector.Instance?.TestBoard())") && mod.Contains("AddButton(\"reallife_rival_test_board_lost\", () => Rivals.RivalDirector.Instance?.TestBoardLost())")
              && guide.Contains("\"reallife_rival_test_board\", \"reallife_rival_test_board_lost\""),
            "rivals board sources: the two test buttons are on the page and in the Guide's list of tests");

        string director = Read(@"Scripts\Rivals\RivalDirector.cs"), board = Read(@"Scripts\Rivals\RivalDirector.Board.cs"), counters = Read(@"Scripts\Rivals\RivalDirector.Counters.cs");
        Check(board.Contains("listed ? \"reallife_rival_note_board_lost\" : \"reallife_rival_note_board_gone\""),
            "rivals board sources: a seat lost because the holding left the market is told in words that name no closing of the board");
        int holdings = director.IndexOf("            Holdings();\n            BoardPass(day);", StringComparison.Ordinal);
        Check(holdings > 0 && director.IndexOf("RivalRules.Day(_file, _world, day, Strength)", holdings, StringComparison.Ordinal) > holdings && Read(@"Scripts\Rivals\RivalGame.cs").Contains("into.Board = Settings.RivalsBoard;")
              && Read(@"Scripts\Rivals\RivalRules.Moves.cs").Contains("if (Seated(f, t, w) && RivalCatalogue.Hostile[(int)kind])") && !Read(@"Scripts\Rivals\RivalRules.Moves.cs").Contains("|| Seated(f, t, w)"),
            "rivals board sources: the day's watch runs after the holdings are read and before the rules announce a move, the world carries the option, and a seated tycoon is drawn for the moves that are not against the player only");
        int take = counters.IndexOf("return TakeBoard(tycoon, day);", StringComparison.Ordinal);
        Check(counters.Contains("kind == RivalCounter.Board") && take > 0 && take < counters.IndexOf("RivalGame.Take(cost", StringComparison.Ordinal)
              && board.Contains("_resting") && board.Contains("Settings.RivalsBoard") && board.Contains("Per frame: nothing"),
            "rivals board sources: the seat is taken before any money is asked for, never in a Going Public session or with the option off, and the part says it costs nothing per frame");
        string page = Read(@"Scripts\Rivals\RivalPage.cs"), kit = Read(@"Scripts\Ui\Money\FinanceLive.Rivals.cs");
        Check(page.Contains("director.BoardLine(who)") && page.Contains("reallife_rival_label_board") && page.Contains("reallife_rival_confirm_board") && kit.Contains("director.BoardLine(who)")
              && kit.Contains("reallife_rival_label_board") && kit.Contains("reallife_rival_confirm_board") && kit.Contains("kind != RivalCounter.Board"),
            "rivals board sources: the Board seat row, the button and the game's own question are on the old page and on the kit's");
        string texts = Read(@"Scripts\Rivals\RivalText.cs");
        Check(texts.Contains("RivalRules.ShareTenths(bp) / 10.0"), "rivals board: the words take the share from that rule");
        Check(texts.Contains("\"reallife_rival_paper_done_board\"") && texts.Contains("\"reallife_rival_done_board\"") && texts.Contains("\"reallife_rival_about_board\"") && texts.Contains("\"reallife_rival_why_board_closed\""),
            "rivals board sources: the key tables of the texts have an entry for the sixth counter and each new reason");
        string store = Read(@"Scripts\Rivals\RivalStore.cs");
        Check(store.Contains("t.BoardSince, t.BoardDay, t.BoardRestUntil") && store.Contains("c.Length > 18") && store.Contains("public const int Version = 1;"),
            "rivals board sources: the three fields are appended to a tycoon's line and the version stays one");
    }
}
