using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;

// Cash on you (Scripts/Economy/Pocket): the pocket as a marked part of the wallet, the rules of a machine's request and a put back, what each booking key means to
// the pocket, the hook BizBooks runs around every booking, the thieves' take, the save's line and what the sources promise (flag --pocket). Game-free: the wallet is a
// number of this file's, moved by a copy of BizBooks.Book's own steps, and the sources are read for what only the game can do.
internal static partial class Program
{
    private static float _pocketMoney;      // the made-up wallet
    private static long _pocketFloor;       // the investors' part of it
    private static int _pocketDay = 1;
    private static float _pocketClock;
    private static readonly List<PocketNote> PocketSaid = new List<PocketNote>();
    private static readonly List<string> PocketLog = new List<string>();

    private static void PocketChecks()
    {
        Small50Pocket();
        PocketEffective();
        PocketWithdraw();
        PocketHook();
        PocketRoundTrip();
        PocketSeedAndNotice();
        PocketKeysTable();
        PocketThieves();
        PocketSaveLine();
        PocketSources();
        PocketTexts();
        PocketCost();
        PocketOff();
        AtmChecks();
    }

    // The wallet's steps of BizBooks.Book (Economy/BizBooks.cs), with the game's own booking replaced by a plain sum: a payment the wallet cannot make is refused unless forced.
    private static bool PocketBook(float amount, string key, bool force)
    {
        if (!Pocket.Active)
        {
            return PocketSend(amount, force);
        }
        if (Pocket.Enter(amount, key, force, out PocketBooking booking))
        {
            return false;
        }
        bool booked = PocketSend(amount, force);
        Pocket.Leave(booking, booked);
        return booked;
    }

    private static bool PocketSend(float amount, bool force)
    {
        if (!force && _pocketMoney + amount < 0f)
        {
            return false;
        }
        _pocketMoney += amount;
        return true;
    }

    private static void PocketStart(float money, long floor = 0L, bool on = true, bool attach = true)
    {
        _pocketMoney = money;
        _pocketFloor = floor;
        _pocketDay = 1;
        _pocketClock = 100f;
        PocketSaid.Clear();
        PocketLog.Clear();
        Pocket.Enabled = () => on;
        Pocket.Money = () => _pocketMoney;
        Pocket.Floor = () => _pocketFloor;
        Pocket.Today = () => _pocketDay;
        Pocket.Clock = () => _pocketClock;
        Pocket.Notice = (what, a, b) => PocketSaid.Add(what);
        Pocket.Check = line => PocketLog.Add(line);
        Pocket.Detach();
        if (attach)
        {
            Pocket.Attach(new PocketState());
        }
    }

    private static void PocketStop()
    {
        Pocket.Detach();
        Pocket.Enabled = null;
        Pocket.Money = null;
        Pocket.Floor = null;
        Pocket.Today = null;
        Pocket.Clock = null;
        Pocket.Notice = null;
        Pocket.Check = null;
    }

    // Which of these texts any source of the mod holds (one pass over the files).
    private static HashSet<string> PocketFound(IEnumerable<string> needles, string leaveOut = null)
    {
        var wanted = new List<string>(needles);
        var found = new HashSet<string>();
        foreach (string path in Directory.EnumerateFiles(BizScripts(), "*.cs", SearchOption.AllDirectories))
        {
            if (leaveOut != null && path.EndsWith(leaveOut, StringComparison.Ordinal))
            {
                continue;
            }
            string text = File.ReadAllText(path);
            foreach (string needle in wanted)
            {
                if (!found.Contains(needle) && text.Contains(needle))
                {
                    found.Add(needle);
                }
            }
        }
        return found;
    }

    // ------------------------------------------------------------------------------------------------- 1. the pocket against the wallet

    private static void PocketEffective()
    {
        Check(PocketRules.Effective(80, 1000, 0) == 80 && PocketRules.Effective(80, 50, 0) == 50 && PocketRules.Effective(80, 0, 0) == 0 && PocketRules.Effective(80, -500, 0) == 0
              && PocketRules.Effective(-5, 1000, 0) == 0, "pocket: the pocket is what is kept, never over the account and never under nothing, a wallet in the red leaves none");
        Check(PocketRules.Effective(80, 1000, 960) == 40 && PocketRules.Effective(80, 1000, 1000) == 0 && PocketRules.Effective(80, 500, 1000) == 0,
            "pocket: the investors' part holds the pocket down, and a floor over the wallet leaves nothing to carry");
        Check(PocketRules.Free(1000, 0, 80) == 920 && PocketRules.Free(1000, 400, 80) == 520 && PocketRules.Free(50, 0, 80) == 0 && PocketRules.Free(1000, 1000, 0) == 0,
            "pocket: free in the account is what is neither in the pocket nor held, never under nothing");
        Check(PocketRules.Effective(long.MaxValue, long.MaxValue, 0) == long.MaxValue && PocketRules.Free(long.MaxValue, 0, long.MaxValue) == 0 && PocketRules.Free(long.MaxValue, long.MaxValue, 0) == 0,
            "pocket: the largest sums do not wrap");

        // a fall lowers it for good, a rise does not give it back
        PocketStart(1000f);
        Pocket.Seed();
        long start = Pocket.Carried;
        _pocketMoney = 30f;                       // rent
        Check(Pocket.Carried == 30L && Pocket.State.Pocket == 30L, "pocket: a fall of the wallet shrinks the pocket to it and the saved figure with it (" + Pocket.Carried + ")");
        _pocketMoney = 5000f;                     // a rise
        Check(Pocket.Carried == 30L && start == 80L, "pocket: a rise of the wallet does not grow the pocket back (" + Pocket.Carried + ")");
        _pocketFloor = 4990;                      // investors raise a round
        Check(Pocket.Carried == 10L, "pocket: a floor raised under the wallet holds the pocket down (" + Pocket.Carried + ")");
        PocketStop();

        // over many made-up lives the pocket is never over the wallet less the floor, and no booking moves the wallet by anything but its amount
        var rng = new Random(7);
        int bad = 0, moved = 0;
        string[] keys = { "reallife_transaction_coffee", "reallife_transaction_bus_fare", "reallife_transaction_job_busker", "reallife_transaction_rent", "reallife_transaction_mugging", null };
        for (int life = 0; life < 400; life++)
        {
            PocketStart(rng.Next(0, 3000), rng.Next(0, 2) * rng.Next(0, 1500));
            Pocket.Seed();
            for (int step = 0; step < 60; step++)
            {
                float before = _pocketMoney;
                float amount = (rng.Next(0, 2) == 0 ? -1 : 1) * rng.Next(0, 400);
                string key = keys[rng.Next(keys.Length)];
                bool force = rng.Next(0, 3) == 0;
                bool ok = PocketBook(amount, key, force);
                if (ok && Math.Abs(_pocketMoney - (before + amount)) > 0.001f)
                {
                    moved++;
                }
                if (rng.Next(0, 5) == 0)
                {
                    _pocketMoney = Math.Max(-200f, _pocketMoney + rng.Next(-500, 500));   // rent, a rejoin, a merged wallet
                }
                long have = Pocket.Carried;
                long money = Pocket.Account();
                if (have < 0L || have > Math.Max(0L, money - Math.Max(0L, _pocketFloor)))
                {
                    bad++;
                }
            }
            PocketStop();
        }
        Check(bad == 0, "pocket: over 400 made-up lives the pocket is never over the wallet less the investors' part, whatever is spent, taken, rejoined or paid in (" + bad + " out)");
        Check(moved == 0, "pocket: the pocket moves no money of the wallet itself: every booking changed the wallet by exactly its amount (" + moved + " did not)");
    }

    // ------------------------------------------------------------------------------------------------- 2. a request at a machine, a put back

    private static void PocketWithdraw()
    {
        // (asked, pocket, money, floor, takenToday, limit, fee, least)
        Withdrawal ok = PocketRules.Withdraw(50, 0, 1000, 0, 0, 500, 0, 10);
        Check(ok.Verdict == WithdrawVerdict.Ok && ok.Pocket == 50 && ok.Taken == 50 && ok.Room == 450 && ok.Fee == 0, "pocket: a request inside the day and the account is given, the pocket and the day's sum grow");
        Check(PocketRules.Withdraw(9, 0, 1000, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.TooSmall && PocketRules.Withdraw(0, 0, 1000, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.TooSmall
              && PocketRules.Withdraw(-5, 0, 1000, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.TooSmall && PocketRules.Withdraw(10, 0, 1000, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.Ok,
            "pocket: under the least is refused, the least itself is given, nothing and less than nothing are refused");
        Withdrawal day = PocketRules.Withdraw(200, 0, 5000, 0, 400, 500, 0, 10);
        Check(day.Verdict == WithdrawVerdict.OverDay && day.Room == 100 && day.Pocket == 0 && day.Taken == 400 && PocketRules.Withdraw(100, 0, 5000, 0, 400, 500, 0, 10).Verdict == WithdrawVerdict.Ok,
            "pocket: over the day's limit is refused with the room that is left, and the room itself is given");
        Check(PocketRules.Withdraw(600, 0, 5000, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.OverDay && PocketRules.Withdraw(500, 0, 5000, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.Ok
              && PocketRules.Withdraw(1, 0, 5000, 0, 900, 500, 0, 1).Verdict == WithdrawVerdict.OverDay, "pocket: the limit is a limit on the day's whole sum, and a day already past it gives nothing more");
        Check(PocketRules.Withdraw(100, 0, 60, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.Short && PocketRules.Withdraw(100, 50, 140, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.Short
              && PocketRules.Withdraw(100, 50, 150, 0, 0, 500, 0, 10).Verdict == WithdrawVerdict.Ok, "pocket: an account that has not got it refuses, counting what is already carried as gone from it");
        Check(PocketRules.Withdraw(100, 0, 150, 100, 0, 500, 0, 10).Verdict == WithdrawVerdict.Held && PocketRules.Withdraw(50, 0, 150, 100, 0, 500, 0, 10).Verdict == WithdrawVerdict.Ok
              && PocketRules.Withdraw(51, 0, 150, 100, 0, 500, 0, 10).Verdict == WithdrawVerdict.Held && PocketRules.Withdraw(200, 0, 150, 100, 0, 500, 0, 10).Verdict == WithdrawVerdict.Short,
            "pocket: money held for the investors is never given: refused as held when the account has it, as short when it has not");
        Withdrawal fee = PocketRules.Withdraw(100, 0, 102, 0, 0, 500, 3, 10);
        Check(fee.Verdict == WithdrawVerdict.Short && PocketRules.Withdraw(100, 0, 103, 0, 0, 500, 3, 10).Verdict == WithdrawVerdict.Ok && PocketRules.Withdraw(100, 0, 103, 0, 0, 500, 3, 10).Fee == 3
              && PocketRules.Withdraw(100, 0, 150, 48, 0, 500, 3, 10).Verdict == WithdrawVerdict.Held, "pocket: the fee must be in the account too, and it is not held money either");
        Check(PocketRules.TakenOn(5, 300, 5) == 300 && PocketRules.TakenOn(5, 300, 6) == 0 && PocketRules.TakenOn(5, -9, 5) == 0 && PocketRules.TakenOn(0, 0, 0) == 0,
            "pocket: a new day starts the day's sum again");
        Withdrawal big = PocketRules.Withdraw(long.MaxValue / 2, 0, long.MaxValue, 0, 0, long.MaxValue, 5, 10);
        Check(big.Verdict == WithdrawVerdict.Ok && big.Pocket == long.MaxValue / 2 && PocketRules.Withdraw(long.MaxValue, 0, long.MaxValue, 0, 0, long.MaxValue, 0, 10).Verdict == WithdrawVerdict.Ok
              && PocketRules.Withdraw(long.MaxValue, 0, long.MaxValue, 0, 0, long.MaxValue, 5, 10).Verdict == WithdrawVerdict.Short, "pocket: a request at the largest sums wraps nowhere");
        Check(PocketRules.Deposit(50, 80) == 50 && PocketRules.Deposit(500, 80) == 80 && PocketRules.Deposit(50, 0) == 0 && PocketRules.Deposit(0, 80) == 0 && PocketRules.Deposit(-5, 80) == 0,
            "pocket: a put back is the sum asked up to the pocket, nothing from an empty pocket or for no sum");

        // the facade over the day: the limit builds up over requests and starts again on a new day
        PocketStart(5000f);
        Pocket.Seed();
        Withdrawal none = Pocket.Withdraw(0, 0);
        Withdrawal a = Pocket.Withdraw(300, 0), b = Pocket.Withdraw(300, 0), c = Pocket.Withdraw(200, 0);
        Check(none.Verdict == WithdrawVerdict.TooSmall && a.Verdict == WithdrawVerdict.Ok && b.Verdict == WithdrawVerdict.OverDay && b.Room == 200 && c.Verdict == WithdrawVerdict.Ok && Pocket.State.Taken == 500,
            "pocket: two requests on one day add up to the limit and no further (" + a.Verdict + ", " + b.Verdict + ", " + c.Verdict + ")");
        _pocketDay = 2;
        Check(Pocket.Withdraw(500, 0).Verdict == WithdrawVerdict.Ok && Pocket.State.Day == 2 && Pocket.State.Taken == 500, "pocket: the next day gives the whole limit again");
        Check(Pocket.State.Moves.Count == 3 && Pocket.State.Moves[2].Kind == PocketMoveKind.Withdrawn && Pocket.State.Moves[2].Amount == 500 && Pocket.State.Moves[2].Day == 2,
            "pocket: each request given is listed with its day, a refused one is not");
        Check(PocketLog.Count > 0 && PocketLog[PocketLog.Count - 1].StartsWith("Pocket check (withdraw)", StringComparison.Ordinal) && PocketLog[PocketLog.Count - 1].EndsWith("PASS", StringComparison.Ordinal),
            "pocket: a request writes one self-check line that says PASS");
        PocketStop();
    }

    // ------------------------------------------------------------------------------------------------- 3. the hook

    private static void PocketHook()
    {
        // cash only: refused when short and only then, forced it drains the pocket then the account
        PocketStart(1000f);
        Pocket.Seed();                              // 80
        bool paid = PocketBook(-4, "reallife_transaction_coffee", false);
        Check(paid && Pocket.Carried == 76 && _pocketMoney == 996f, "pocket: a coffee is paid from the pocket, and the wallet falls by its price (" + Pocket.Carried + ", " + _pocketMoney + ")");
        bool all = PocketBook(-76, "reallife_transaction_snack", false);
        Check(all && Pocket.Carried == 0 && _pocketMoney == 920f, "pocket: the whole pocket can be spent");
        PocketSaid.Clear();
        bool refused = PocketBook(-4, "reallife_transaction_coffee", false);
        Check(!refused && _pocketMoney == 920f && PocketSaid.Count == 1 && PocketSaid[0] == PocketNote.Short,
            "pocket: a cash-only payment with nothing on you is refused with the account untouched, and the player is told");
        _pocketClock += 1f;
        PocketBook(-4, "reallife_transaction_coffee", false);
        PocketBook(-4, "reallife_transaction_coffee", false);
        Check(PocketSaid.Count == 1, "pocket: the refusal is said once in five seconds, not at every try (" + PocketSaid.Count + ")");
        _pocketClock += 6f;
        PocketBook(-4, "reallife_transaction_coffee", false);
        Check(PocketSaid.Count == 2, "pocket: and said again when the gap is over");
        // A press of the player's (a coffee, a snack, a chess stake, bait) is told why every time: the gap is for a booking tried again and again, not for a player who presses twice.
        Pocket.State.Pocket = 0;
        PocketSaid.Clear();
        bool first = Pocket.Allows(4, "reallife_transaction_coffee", out bool toldFirst);
        _pocketClock += 1f;
        bool second = Pocket.Allows(4, "reallife_transaction_snack", out bool toldSecond);
        bool tellCash = Pocket.Tell(4, "reallife_transaction_chess_stake");
        Check(!first && !second && toldFirst && toldSecond && tellCash && PocketSaid.Count == 3,
            "pocket: a refused press is said again within five seconds, so a caller that sees it told never leaves the player with no word (" + PocketSaid.Count + ")");
        Check(!Pocket.Tell(4, "reallife_transaction_social_meal"), "pocket: a spend that is not cash only has nothing to tell");
        Pocket.State.Pocket = 3;
        bool forced = PocketBook(-10, "reallife_transaction_snack", true);
        Check(forced && Pocket.Carried == 0 && _pocketMoney == 910f, "pocket: a forced cash-only booking drains the pocket and then the account, and is never refused (" + Pocket.Carried + ", " + _pocketMoney + ")");
        Check(PocketBook(-5, "reallife_transaction_coffee", true) && _pocketMoney == 905f, "pocket: forced with nothing on you it is paid from the account whole");
        PocketStop();

        // cash first: never refused, the account makes up the rest
        PocketStart(500f);
        Pocket.Seed();
        Pocket.State.Pocket = 20;
        PocketSaid.Clear();
        Check(PocketBook(-35, "reallife_transaction_social_meal", false) && Pocket.Carried == 0 && _pocketMoney == 465f && PocketSaid.Count == 0,
            "pocket: a meal out takes the pocket first and the account for the rest, with no refusal");
        Check(PocketBook(-10, "reallife_transaction_bus_fare", false) && _pocketMoney == 455f && Pocket.Carried == 0, "pocket: with nothing on you the bus is paid from the account");
        PocketStop();

        // cash in: a taking lands in the pocket as well as the account, a payment of a taking key does not
        PocketStart(500f);
        Pocket.Seed();
        Check(PocketBook(25, "reallife_transaction_job_busker", true) && Pocket.Carried == 105 && _pocketMoney == 525f, "pocket: what the street pays lands in the pocket and the wallet (" + Pocket.Carried + ")");
        Check(PocketBook(30.9f, "reallife_transaction_found_money", true) && Pocket.Carried == 135 && _pocketMoney > 555f, "pocket: a taking in cents lands in whole money, rounded down");
        Check(PocketBook(-20, "reallife_transaction_chess_win", true) && Pocket.Carried == 135, "pocket: a payment under a taking key leaves the pocket alone");
        PocketBook(100, "reallife_transaction_credit_drawn", true);
        Check(Pocket.Carried == 235 && Pocket.State.Moves.Count == 1 && Pocket.State.Moves[0].Kind == PocketMoveKind.Card && Pocket.State.Moves[0].Amount == 100,
            "pocket: cash drawn on a card is cash on you and is listed");
        PocketStop();

        // every other key: the account alone
        PocketStart(1000f);
        Pocket.Seed();
        float before = _pocketMoney;
        Check(PocketBook(-300, "reallife_transaction_rent", false) && _pocketMoney == before - 300f && Pocket.Carried == 80, "pocket: rent comes from the account and the pocket stays");
        Check(PocketBook(-1000, "reallife_transaction_rent", false) == false && _pocketMoney == before - 300f, "pocket: a payment the wallet cannot make is refused as the game refuses it");
        Check(PocketBook(-1000, "reallife_transaction_rent", true) && Pocket.Carried == 0, "pocket: a forced bill that takes the wallet under the pocket takes the pocket's cover with it");
        PocketStop();

        // a payment the game itself refuses leaves the pocket as it was
        PocketStart(50f);
        Pocket.Seed();
        long had = Pocket.Carried;
        bool no = PocketBook(-60, "reallife_transaction_bus_fare", false);
        Check(!no && Pocket.Carried == had && _pocketMoney == 50f, "pocket: a booking the game refuses takes nothing from the pocket");
        PocketStop();
    }

    // ------------------------------------------------------------------------------------------------- 4. withdraw then deposit

    private static void PocketRoundTrip()
    {
        var rng = new Random(11);
        int wrong = 0;
        for (int run = 0; run < 1000; run++)
        {
            PocketStart(rng.Next(100, 20000), rng.Next(0, 3) == 0 ? rng.Next(0, 5000) : 0);
            Pocket.Seed();
            long pocketBefore = Pocket.Carried;
            float walletBefore = _pocketMoney;
            long asked = rng.Next(10, 500);
            Withdrawal w = Pocket.Withdraw(asked, 0);
            if (w.Verdict == WithdrawVerdict.Ok)
            {
                long put = Pocket.Deposit(asked);
                if (put != asked || Pocket.Carried != pocketBefore || _pocketMoney != walletBefore)
                {
                    wrong++;
                }
            }
            else if (Pocket.Carried != pocketBefore || _pocketMoney != walletBefore)
            {
                wrong++;
            }
            PocketStop();
        }
        Check(wrong == 0, "pocket: over a thousand seeded requests, a request then a put back leaves the wallet and the pocket as they were, a refused one changes nothing (" + wrong + " wrong)");
    }

    private static void PocketSeedAndNotice()
    {
        PocketStart(1000f);
        Check(Pocket.Seed() && Pocket.Carried == 80 && PocketSaid.Count == 1 && PocketSaid[0] == PocketNote.Seeded && !Pocket.Seed() && PocketSaid.Count == 1,
            "pocket: the first pocket is the start's, the player is told once, and a second look fills nothing");
        PocketStop();
        PocketStart(30f);
        Pocket.Seed();
        Check(Pocket.Carried == 30, "pocket: the first pocket is never over what the account has");
        PocketStop();
        PocketStart(1000f, 950L);
        Pocket.Seed();
        Check(Pocket.Carried == 50, "pocket: nor over what is free of the investors' part (" + Pocket.Carried + ")");
        PocketStop();
        PocketStart(-40f);
        Pocket.Seed();
        Check(Pocket.Carried == 0 && Pocket.State.Seeded, "pocket: a wallet in the red gives a first pocket of nothing");
        PocketStop();
        PocketStart(1000f);
        Pocket.State.Told = true;
        Pocket.Seed();
        Check(PocketSaid.Count == 0, "pocket: a pocket whose notice was told on an earlier load is filled without telling again");
        PocketStop();
        PocketStart(1000f, 0L, true, false);
        Check(!Pocket.Seed() && !Pocket.Active && Pocket.Carried == 0, "pocket: with no state in play nothing is filled and nothing is carried");
        PocketStop();
        PocketStart(1000f, 0L, false);
        Pocket.Seed();
        Check(!Pocket.Active && Pocket.Carried == 0 && !Pocket.Read().Active, "pocket: with the option off the pocket is not read");
        PocketStop();
        // the readout
        PocketStart(1000f, 300L);
        Pocket.Seed();
        PocketReadout r = Pocket.Read();
        Check(r.Active && r.Account == 1000 && r.Held == 300 && r.Pocket == 80 && r.Free == 620 && r.Pocket + r.Free + r.Held == r.Account, "pocket: the three parts add up to the account the top bar shows");
        PocketStop();
    }

    // ------------------------------------------------------------------------------------------------- 5. the key table

    private static void PocketKeysTable()
    {
        Check(PocketKeys.OnlyKeys.Length == 4 && PocketKeys.FirstKeys.Length == 12 && PocketKeys.InKeys.Length == 7 && PocketKeys.Count == 23,
            "pocket: four cash-only keys, twelve cash-first, seven that land in the pocket, none twice (" + PocketKeys.Count + ")");
        var seen = new HashSet<string>();
        bool twice = false;
        foreach (string[] list in new[] { PocketKeys.OnlyKeys, PocketKeys.FirstKeys, PocketKeys.InKeys })
        {
            foreach (string k in list)
            {
                twice |= !seen.Add(k);
            }
        }
        Check(!twice, "pocket: no key is in two kinds");
        Check(PocketKeys.Of("reallife_transaction_family_outing") == PocketKind.First && PocketKeys.Of("reallife_transaction_social_meal") == PocketKind.First,
            "pocket: a day out with a child (the treat, the lunch at the office) is a round paid cash first, as a date's meal is");
        Check(PocketKeys.Of("reallife_transaction_wealth_gift") == PocketKind.First && PocketKeys.Of("reallife_transaction_wealth_paid") == PocketKind.First && PocketKeys.Of("reallife_transaction_wealth_hush") == PocketKind.First
              && PocketKeys.Of("reallife_transaction_wealth_fast") == PocketKind.None && PocketKeys.Of("reallife_transaction_wealth_giveaway") == PocketKind.None,
            "pocket: a gift, money for somebody's time and money for a quiet night are paid cash first; the hospital's fast lane and a giveaway stay on the account");
        Check(PocketKeys.Of("reallife_transaction_coffee") == PocketKind.Only && PocketKeys.Of("reallife_transaction_bus_fare") == PocketKind.First && PocketKeys.Of("reallife_transaction_job_busker") == PocketKind.In
              && PocketKeys.Of("reallife_transaction_rent") == PocketKind.None && PocketKeys.Of(null) == PocketKind.None && PocketKeys.Of(string.Empty) == PocketKind.None,
            "pocket: each key is what the table says, any other key or none is nothing");
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        var needles = new List<string>();
        foreach (string k in seen)
        {
            needles.Add("\"" + k + "\"");
            needles.Add("\"" + k.Substring("reallife_transaction_".Length) + "\"");   // (the life events name theirs by the end of it)
        }
        needles.Add("\"reallife_transaction_not_a_key_at_all\"");
        HashSet<string> found = PocketFound(needles, "PocketKeys.cs");
        var missing = new List<string>();
        foreach (string k in seen)
        {
            bool booked = found.Contains("\"" + k + "\"") || (k == "reallife_transaction_found_money" && found.Contains("\"found_money\""));
            if (!en.ContainsKey(k) || !en.ContainsKey(k + "_label") || !booked)
            {
                missing.Add(k);
            }
        }
        Check(missing.Count == 0, "pocket: every key of the table is a text of the mod with its label and is booked in the sources (" + string.Join(", ", missing) + ")");
        Check(!found.Contains("\"reallife_transaction_not_a_key_at_all\""), "pocket: the sources scan finds a key nobody books (made to fail once)");
        Check(PocketKeys.MoveOf("reallife_transaction_mugging", out PocketMoveKind m1) && m1 == PocketMoveKind.Thief && PocketKeys.MoveOf("reallife_transaction_credit_drawn", out PocketMoveKind m2)
              && m2 == PocketMoveKind.Card && !PocketKeys.MoveOf("reallife_transaction_coffee", out _), "pocket: a thief's take and a card's cash are listed as movements, a coffee is not");
    }

    // ------------------------------------------------------------------------------------------------- 6. thieves

    private static void PocketThieves()
    {
        Check(Math.Abs(PocketRules.TheftShare(0.15f) - 0.45f) < 0.0001f && Math.Abs(PocketRules.TheftShare(0.06f) - 0.18f) < 0.0001f && PocketRules.TheftShare(0.5f) == 0.60f
              && PocketRules.TheftShare(0f) == 0f && PocketRules.TheftShare(-1f) == 0f, "pocket: a thief's share of a pocket is three times the old one, never over 60 per cent");
        Check(PocketRules.Theft(0, 0.45f, 20, 400) == 0 && PocketRules.Theft(-5, 0.45f, 20, 400) == 0 && PocketRules.Theft(10, 0.45f, 20, 400) == 10 && PocketRules.Theft(80, 0.45f, 20, 400) == 35
              && PocketRules.Theft(1000, 0.45f, 20, 400) == 400 && PocketRules.Theft(1000, 0.001f, 20, 400) == 20, "pocket: a take is the share between the least and the most, in fives, never over what is carried");
        var rng = new Random(3);
        int over = 0;
        for (int i = 0; i < 5000; i++)
        {
            long carried = rng.Next(0, 3000);
            long t = PocketRules.Theft(carried, PocketRules.TheftShare((float)rng.NextDouble() * 0.3f), rng.Next(1, 50), rng.Next(50, 500));
            over += t < 0 || t > carried ? 1 : 0;
        }
        Check(over == 0, "pocket: a thief never takes more than the pocket holds (" + over + " over in 5000)");
        // a thief's take through the hook leaves the account where the pocket was not
        PocketStart(2000f);
        Pocket.Seed();                                // 80
        long take = PocketRules.Theft(Pocket.Carried, PocketRules.TheftShare(0.15f), 20, 400);
        PocketBook(-take, "reallife_transaction_mugging", true);
        Check(take == 35 && Pocket.Carried == 45 && _pocketMoney == 1965f && Pocket.State.Moves.Count == 1 && Pocket.State.Moves[0].Kind == PocketMoveKind.Thief,
            "pocket: a mugger takes from the pocket and the wallet together, and the take is listed (" + take + ", " + Pocket.Carried + ")");
        PocketSaid.Clear();
        Pocket.Stolen(take);
        Check(PocketSaid.Count == 1 && PocketSaid[0] == PocketNote.Stolen, "pocket: the player is told it was cash on them");
        PocketStop();
        PocketStart(2000f, 0L, false);
        Pocket.Stolen(5);
        Check(PocketSaid.Count == 0, "pocket: with the layer off nothing is said of a theft");
        PocketStop();
        // the sources: the player's two scenes ask for the carried cash, the others the whole account
        string crime = ModSource(@"Crime\Crime.cs");
        Check(Regex.Matches(ModSource(@"Crime\Scenes\PlayerMuggingScene.cs"), @"Crime\.Rob\([^;]*carried: true, sceneTells: true\);").Count == 2
              && Regex.Matches(ModSource(@"Crime\Scenes\PlayerPickpocketScene.cs"), @"Crime\.Rob\([^;]*carried: true, sceneTells: true\);").Count == 1,
            "pocket: the mugging and the pickpocket take what is carried (three calls pass carried: true)");
        Check(crime.Contains("bool carried = false, bool sceneTells = false)") && crime.Contains("if (!sceneTells)") && crime.IndexOf("if (!sceneTells)", StringComparison.Ordinal) < crime.IndexOf("Pocket.Stolen(took);", StringComparison.Ordinal)
              && !ModSource(@"Economy\Pocket\PocketDirector.Tests.cs").Contains("sceneTells"),
            "pocket: a scene that tells what was taken in its own line leaves the pocket's notice out, so one robbery shows one notice, and the options test still shows the pocket's");
        Check(crime.Contains("if (carried && RealLifeOverhaul.Economy.Pocket.Active)") && crime.Contains("float cash = Cash;") && crime.Contains("CrimeRules.TillTake(BusinessGame.DailyRevenue(shop), Cash, Prices.Level)")
              && ModSource(@"Crime\OffscreenCrimes.cs").Contains("Crime.Cash < ScamLeast") && !ModSource(@"Crime\OffscreenCrimes.cs").Contains("carried: true"),
            "pocket: a break-in repair, a scam call and a hold-up at the player's own till still reach the account");
        // only the two scenes' gates and the director's need read what is carried: every other reader of Crime.Cash (the courts, bail, fines, fees) means the whole account
        Check(crime.Contains("public static float Cash => SaveGameManager.Current != null") && crime.Contains("public static float Carried => ")
              && ModSource(@"Crime\Scenes\PlayerMuggingScene.cs").Contains("Crime.Carried < Prices.At(Least) * 2") && ModSource(@"Crime\Scenes\PlayerPickpocketScene.cs").Contains("Crime.Carried < Prices.At(Least) * 3")
              && ModSource(@"Crime\CrimeDirector.cs").Contains("Crime.Carried >= Prices.At(CashLeast)"),
            "pocket: the thieves' gates read the cash carried and the courts, bail and fines still read the whole account");
    }

    // ------------------------------------------------------------------------------------------------- 7. the save's line

    private static void PocketSaveLine()
    {
        var s = new PocketState { Pocket = 135, Day = 12, Taken = 300, Seeded = true, Told = true };
        s.Add(10, PocketMoveKind.Withdrawn, 200);
        s.Add(11, PocketMoveKind.Thief, 35);
        s.Add(12, PocketMoveKind.Card, 100);
        string line = PocketStore.Write(s);
        PocketState back = PocketStore.Read(line);
        Check(back != null && back.Pocket == 135 && back.Day == 12 && back.Taken == 300 && back.Seeded && back.Told && back.Moves.Count == 3 && back.Moves[1].Kind == PocketMoveKind.Thief
              && back.Moves[2].Amount == 100 && PocketStore.Write(back) == line, "pocket: the line is read back as it was written, whole, and written again the same (" + line + ")");
        Check(PocketStore.Write(s) == line && line.StartsWith("v=1^c=135|12|300|1|1", StringComparison.Ordinal), "pocket: the line is the same every time (determinism)");
        PocketState fresh = PocketStore.Read(null), empty = PocketStore.Read(string.Empty);
        Check(fresh != null && !fresh.Seeded && fresh.Pocket == 0 && empty != null && !empty.Seeded && empty.Moves.Count == 0, "pocket: a save with no line (every old save) starts new and unseeded");
        PocketState oldLine = PocketStore.Read("v=1^c=40");
        Check(oldLine != null && oldLine.Pocket == 40 && oldLine.Day == 0 && oldLine.Taken == 0 && !oldLine.Seeded && !oldLine.Told, "pocket: a field a line lacks reads as nothing, so a line of an earlier build loads");
        PocketState later = PocketStore.Read("v=1^c=40|3|10|1|1|7|extra^z=whatever^m=1|0|5");
        Check(later != null && later.Pocket == 40 && later.Moves.Count == 1, "pocket: fields and records a later build adds are passed over");
        Check(PocketStore.Read("v=2^c=40|3|10|1|1") == null && PocketStore.Read("garbage") == null && PocketStore.Read("v=1^c=abc") == null && PocketStore.Read("v=1^c=-5") == null
              && PocketStore.Read("v=1^c=40|x") == null && PocketStore.Read("v=1^m=1|9|5") == null && PocketStore.Read("v=1^m=1|0|0") == null && PocketStore.Read("v=1^x") == null,
            "pocket: a line of another version or a damaged one is not read (the save keeps it as it was)");
        var many = new PocketState();
        for (int i = 1; i <= 20; i++)
        {
            many.Add(i, PocketMoveKind.Fee, i);
        }
        PocketState kept = PocketStore.Read(PocketStore.Write(many));
        Check(many.Moves.Count == PocketCatalogue.MovesKept && kept.Moves.Count == PocketCatalogue.MovesKept && kept.Moves[0].Day == 9 && kept.Moves[11].Day == 20,
            "pocket: twelve movements are kept, the oldest dropped first");
        many.Add(21, PocketMoveKind.Fee, 0);
        Check(many.Moves.Count == PocketCatalogue.MovesKept && many.Moves[11].Day == 20, "pocket: a movement of nothing is not listed");
        var big = new PocketState { Pocket = long.MaxValue, Taken = long.MaxValue, Day = int.MaxValue };
        PocketState bigBack = PocketStore.Read(PocketStore.Write(big));
        Check(bigBack != null && bigBack.Pocket == long.MaxValue && bigBack.Day == int.MaxValue, "pocket: the largest figures survive the line");
        string thousand = PocketStore.Write(new PocketState { Pocket = 1234567 });
        Check(!thousand.Contains(",") && !thousand.Contains(" "), "pocket: figures are written in invariant digits");
    }

    // ------------------------------------------------------------------------------------------------- 8. what the sources promise

    private static void PocketSources()
    {
        string books = ModSource(@"Economy\BizBooks.cs");
        Check(books.Contains("Pocket.Enter(") && books.Contains("Pocket.Leave(") && books.Contains("return GameManager.ChangeMoneySafe(amount, transactionInfo, dayOfTransaction, address, force, showNotification);")
              && Regex.Matches(books, @"GameManager\.ChangeMoneySafe\(").Count == 1 && books.Contains("private static bool Send("),
            "pocket: BizBooks runs the pocket around every booking and still books the money once, by the game's call");
        int send = books.IndexOf("return Send(", StringComparison.Ordinal);
        int enter = books.IndexOf("Pocket.Enter(", StringComparison.Ordinal);
        Check(send > 0 && enter > send && books.IndexOf("if (!Pocket.Active)", StringComparison.Ordinal) < send, "pocket: with the layer off a booking goes straight to the game's call, as it did");
        Check(ModSource(@"CityLife\Activities\StallActivity.cs").Contains("Pocket.Allows(Price, \"reallife_transaction_coffee\", out told)")
              && ModSource(@"Events\StreetEventScene.Player.cs").Contains("Pocket.Allows(SnackPrice, \"reallife_transaction_snack\", out told)")
              && ModSource(@"Leisure\Activities\ChessGame.cs").Contains("LeisureMoney.CanPay(Stake, \"reallife_transaction_chess_stake\")")
              && ModSource(@"Leisure\Activities\Fishing.cs").Contains("LeisureMoney.CanPay(Bait, \"reallife_transaction_fishing_bait\")")
              && ModSource(@"Leisure\LeisureApi.cs").Contains("RealLifeOverhaul.Economy.Pocket.Holds(amount, transactionKey)"),
            "pocket: the coffee cart, the street snack, the chess stake and the fishing bait ask the pocket first");
        Check(PocketCatalogue.MovesShown == 6 && PocketCatalogue.MovesShown < PocketCatalogue.MovesKept
              && ModSource(@"Economy\Banking\BankApps\BankApp.cs").Contains("shown < PocketCatalogue.MovesShown")
              && ModSource(@"Ui\Money\BanksLive.cs").Contains("Math.Min(PocketCatalogue.MovesShown,")
              && ModSource(@"Economy\Pocket\PocketGuide.cs").Contains(".Fact(\"pocket_moves\", () => PocketCatalogue.MovesShown.ToString(Inv))"),
            "pocket: the Guide's count of listed cash movements is the count both interfaces draw");
        Check(ModSource(@"Leisure\LeisureDirector.Offer.cs").Contains("Pocket.Tell(") && ModSource(@"Economy\Pocket\PocketDirector.cs").Contains("Pocket.Keep()")
              && !ModSource(@"Economy\Pocket\PocketDirector.cs").Contains("PocketStore.Write(_state)"),
            "pocket: a refused chess stake or bait is told with its price and the nearest machine, and a save writes the line through Pocket.Keep");
        Check(ModSource(@"Wiring\Wiring.PocketLinks.cs").Contains("Pocket.Floor = Held") && ModSource(@"Wiring\Wiring.PocketLinks.cs").Contains("GivingRules.Reserve(tech.FloorNow)")
              && ModSource(@"Wiring\Wiring.cs").Contains("PocketLinks.Connect") && ModSource(@"Wiring\Wiring.cs").Contains("PocketLinks.Disconnect"),
            "pocket: the investors' floor reaches the pocket through the wiring, and lets go with it");
        // only the game file and the director name the wallet; the rules, the table, the state and the facade know no game
        var named = new List<string>();
        foreach (string path in Directory.EnumerateFiles(System.IO.Path.Combine(BizScripts(), "Economy", "Pocket"), "*.cs"))
        {
            string text = File.ReadAllText(path);
            string name = System.IO.Path.GetFileName(path);
            if (text.Contains("SaveGameManager.Current") && name != "PocketGame.cs" && name != "PocketDirector.cs" && name != "PocketDirector.Tests.cs")
            {
                named.Add(name);
            }
            if ((name == "Pocket.cs" || name == "PocketRules.cs" || name == "PocketKeys.cs" || name == "PocketState.cs" || name == "PocketStore.cs" || name == "PocketCatalogue.cs")
                && (text.Contains("UnityEngine") || text.Contains("SaveGameManager") || text.Contains("BAModAPI")))
            {
                named.Add(name + " (not game-free)");
            }
        }
        Check(named.Count == 0, "pocket: the rules, the table, the state and the facade are game-free, and the game is read only in the game file and the director (" + string.Join(", ", named) + ")");
        string director = ModSource(@"Economy\Pocket\PocketDirector.cs");
        Check(director.Contains("using var hotSpot = HotSpots.Time(HotUpdate);") && director.Contains("FrameGuard = Guard.For(\"economy_pocket\", \"PocketDirector\", typeof(PocketDirector))")
              && director.Contains("Guard.Fail(FrameGuard, e, this)") && director.Contains("SaveHook.Keep(_onSave)") && director.Contains("SaveHook.Drop(_onSave)") && director.Contains("SaveLines.Unreadable("),
            "pocket: the director's Update is guarded and timed, and its line goes through the save hook and the unreadable-line keeper");
        Check(ModSource(@"Core\Settings.cs").Contains("public static bool EconomyPocket = false;") && ModSource(@"Meta\FeatureList.Economy.cs").Contains("PocketGuide.Register()")
              && ModSource(@"Economy\Pocket\PocketGuide.cs").Contains(".OnFrom(Settings.EconomyPocketId, Intensity.Realistic)")
              && ModSource(@"Core\RealLifeOverhaulMod.cs").Contains("Settings.EconomyPocketId, \"reallife_pocket_enabled\""),
            "pocket: the option is off by default, on from the Realistic preset, on the options page and in the feature list");
        Check(ModSource(@"Ui\Money\BanksBuild.cs").Contains("f.PocketOn") && ModSource(@"Economy\Banking\BankApps\BankApp.cs").Contains("Pocket.Read()") && ModSource(@"Economy\Finance\FinanceApp.Overview.cs").Contains("Pocket.Read()")
              && ModSource(@"Ui\Money\FinanceLive.Overview.cs").Contains("Pocket.Read()") && ModSource(@"Ui\Money\FinanceFace.Overview.cs").Contains("o.PocketOn"),
            "pocket: the Banks and Finance rows are on both interfaces, the old and the kit");
    }

    // ------------------------------------------------------------------------------------------------- texts

    private static void PocketTexts()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        var keys = new List<string>();
        foreach (string k in en.Keys)
        {
            if (k.StartsWith("reallife_pocket_", StringComparison.Ordinal) || k == "reallife_meta_title_economy_pocket" || k == "reallife_guide_economy_pocket" || k == "reallife_guide_economy_pocket_about")
            {
                keys.Add(k);
            }
        }
        var needles = new List<string>();
        foreach (string k in keys)
        {
            needles.Add("\"" + k + "\"");
        }
        foreach (string name in new[] { "pocket", "price", "left", "least", "limit", "room", "free", "held", "amount" })
        {
            needles.Add("\"" + name + "\"");
        }
        HashSet<string> found = PocketFound(needles);
        var unused = new List<string>();
        var bad = new List<string>();
        foreach (string k in keys)
        {
            string v = en[k];
            if (!found.Contains("\"" + k + "\""))
            {
                unused.Add(k);
            }
            if (v.Contains("!") || v.Contains(";") || v.Contains("—") || v.Contains("–") || v.Contains(" - "))
            {
                bad.Add(k);
            }
            if (v.Length > 240 && !k.StartsWith("reallife_guide_", StringComparison.Ordinal))
            {
                bad.Add(k + " (long)");
            }
        }
        Check(keys.Count >= 30 && unused.Count == 0, "pocket: every text of cash on you is read somewhere in the sources (" + keys.Count + " texts, unused: " + string.Join(", ", unused) + ")");
        Check(bad.Count == 0, "pocket: its texts have no exclamation mark, semicolon or dash and no notice over 240 characters (" + string.Join(", ", bad) + ")");
        string about = en["reallife_guide_economy_pocket_about"];
        Check(about.Length <= 190 && about.Split(' ').Length <= 32, "pocket: the option's tip is at most 32 words and 190 characters (" + about.Length + ")");
        var facts = new HashSet<string>();
        foreach (Match m in Regex.Matches(en["reallife_guide_economy_pocket"], @"\{([a-z_]+)\}"))
        {
            facts.Add(m.Groups[1].Value);
        }
        string registered = ModSource(@"Economy\Pocket\PocketGuide.cs");
        var lacking = new List<string>();
        foreach (string f in facts)
        {
            if (!registered.Contains(".Fact(\"" + f + "\""))
            {
                lacking.Add(f);
            }
        }
        Check(facts.Count >= 4 && lacking.Count == 0, "pocket: every figure the Guide page names is filled from the code (" + string.Join(", ", lacking) + ")");
        var holes = new List<string>();
        foreach (string k in new[] { "reallife_pocket_first", "reallife_pocket_short", "reallife_pocket_stolen", "reallife_pocket_no_small", "reallife_pocket_no_day", "reallife_pocket_test_pass",
                     "reallife_pocket_test_filled", "reallife_pocket_test_emptied" })
        {
            foreach (Match m in Regex.Matches(en[k], @"\{([a-z_]+)\}"))
            {
                if (!found.Contains("\"" + m.Groups[1].Value + "\""))
                {
                    holes.Add(k + " " + m.Value);
                }
            }
        }
        Check(holes.Count == 0, "pocket: every {name} of a notice is a name the code fills (" + string.Join(", ", holes) + ")");
    }

    // ------------------------------------------------------------------------------------------------- cost

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static void PocketHooks(int count, out double ms, out long bytes)
    {
        PocketBooking booking;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < count; i++)
        {
            string key = (i & 3) == 0 ? "reallife_transaction_coffee" : (i & 3) == 1 ? "reallife_transaction_bus_fare" : (i & 3) == 2 ? "reallife_transaction_job_busker" : "reallife_transaction_rent";
            if (!Pocket.Enter(i % 2 == 0 ? -1f : 1f, key, true, out booking))
            {
                Pocket.Leave(booking, true);
            }
        }
        ms = watch.Elapsed.TotalMilliseconds;
        bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    }

    private static void PocketCost()
    {
        PocketStart(1000000f);
        Pocket.Seed();
        PocketHooks(100, out _, out _);
        PocketHooks(10000, out double ms, out long bytes);
        Console.WriteLine("  pocket: ten thousand bookings through the hook took " + ms.ToString("0.00") + " ms and " + bytes + " bytes");
        Check(ms < 20.0 && bytes == 0L, "pocket: ten thousand bookings through the hook cost " + ms.ToString("0.00") + " ms and allocate " + bytes + " bytes");
        PocketStop();
    }

    // ------------------------------------------------------------------------------------------------- the option off

    private static void PocketOff()
    {
        // The save line while the option is off: kept as the player left it, never brought down to a wallet that has fallen since.
        PocketStart(1000f);
        Pocket.State.Pocket = 80;
        string onLine = Pocket.Keep();
        _pocketMoney = 30f;
        string stillOn = Pocket.Keep();
        Check(onLine != null && PocketStore.Read(onLine).Pocket == 80 && PocketStore.Read(stillOn).Pocket == 30,
            "pocket: with the option on the saved pocket is brought down to the wallet at a save (" + PocketStore.Read(stillOn).Pocket + ")");
        PocketStop();
        PocketStart(1000f, 0L, false);
        Pocket.State.Pocket = 80;
        _pocketMoney = 30f;
        string offLine = Pocket.Keep();
        Check(offLine != null && PocketStore.Read(offLine).Pocket == 80 && Pocket.State.Pocket == 80,
            "pocket: with the option off a save keeps the line as it was left, and the pocket is not lowered to a fallen wallet");
        PocketStop();
        Check(Pocket.Keep() == null, "pocket: with no save loaded there is no line to keep");
        PocketStart(1000f, 0L, false);
        Pocket.State.Pocket = 500;
        float before = _pocketMoney;
        bool ok = PocketBook(-4, "reallife_transaction_coffee", false) && PocketBook(-30, "reallife_transaction_social_meal", false) && PocketBook(12, "reallife_transaction_job_busker", false);
        Check(ok && _pocketMoney == before - 4f - 30f + 12f && Pocket.State.Pocket == 500 && PocketSaid.Count == 0, "pocket: with the option off every booking is the wallet's alone and the saved pocket is not touched");
        bool allowed = Pocket.Allows(5, "reallife_transaction_coffee", out bool told);
        Check(allowed && !told && Pocket.Holds(5, "reallife_transaction_coffee") && Pocket.Withdraw(100, 0).Verdict == WithdrawVerdict.Short && Pocket.Deposit(10) == 0,
            "pocket: with the option off a cash-only spend is always allowed by the pocket, and no machine gives or takes anything");
        PocketStop();
        PocketStart(1000f);
        PocketSaid.Clear();
        bool refused = !PocketBook(-4, "reallife_transaction_coffee", false);
        Check(refused && PocketSaid.Count == 1, "pocket: the same booking with the option on, and nothing in the pocket, is refused");
        PocketStop();
    }
}
