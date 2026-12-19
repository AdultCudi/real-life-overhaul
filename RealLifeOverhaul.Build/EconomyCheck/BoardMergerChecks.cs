using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Tech;

// Checks for the boards' talks (stage D of the group, run with --board-merger): the merging of two cap tables over thousands of random ones (every share, every cent of value and of cash,
// the seats and the control), the firm accounts, the owners' weighing and the rolls of a sitting, the shareholders' vote, the terms' cycles and fees, who may talk, the save's line and the sources.
internal static partial class Program
{
    private static void BoardMergerAll()
    {
        BoardCapChecks();
        BoardCapSurveys();
        BoardAccountChecks();
        BoardWeighChecks();
        BoardSittingChecks();
        BoardTermsChecks();
        BoardSaveChecks();
        BoardSourceChecks();
        BoardPageAll();
        BoardMarketChecks();
    }

    private static Holder BoardLine(HolderKind kind, long shares, long invested = 0, int who = 0, int round = 0, bool board = false, Terms t = null, bool preference = true)
    {
        return new Holder
        {
            Kind = (int)kind, Who = who, Shares = shares, Invested = invested, Round = round, Board = board, T = t,
            Preference = preference && invested > 0 ? invested * (t != null ? t.Pref : 1000) / 1000 : 0
        };
    }

    // A random cap table: the player's line, a staff pool, up to three venture rounds on random terms, an angel, and the public if it trades.
    private static Cap BoardRandomCap(Random r, string place, bool listed, bool common)
    {
        var c = new Cap { Place = place, Stage = r.Next(-1, 4) };
        c.Holders.Add(BoardLine(HolderKind.Player, 2000000 + r.Next(8000000)));
        if (r.Next(3) > 0)
        {
            c.Holders.Add(BoardLine(HolderKind.Pool, 100000 + r.Next(1500000)));
        }
        int rounds = r.Next(0, 4);
        for (int i = 0; i < rounds; i++)
        {
            Terms t = common || r.Next(2) == 0 ? null : new Terms { Pref = new[] { 1000, 1500, 2000 }[r.Next(3)], Participating = r.Next(3) == 0, Anti = r.Next(3) };
            long shares = 200000 + r.Next(3000000);
            c.Holders.Add(BoardLine(HolderKind.Vc, shares, shares * (50 + r.Next(400)), r.Next(7), i + 1, r.Next(2) == 0, t, !common));
        }
        if (r.Next(4) == 0)
        {
            c.Holders.Add(BoardLine(HolderKind.Angel, 50000 + r.Next(400000), 0, 0, 0, false, null, false));
        }
        if (listed)
        {
            c.Holders.Add(BoardLine(HolderKind.Public, 500000 + r.Next(2000000), 0, 0, 0, false, null, false));
        }
        c.VcSeats = c.Holders.Count(h => h.Kind == (int)HolderKind.Vc && h.Board);
        c.BoardSeats = 1 + c.VcSeats;
        return c;
    }

    private static void BoardCapChecks()
    {
        // a worked case by hand: two common tables of the same worth, the other one's holders take the survivor's shares at the same price
        var s = new Cap { Place = "S~1" };
        s.Holders.Add(BoardLine(HolderKind.Player, 6000000, preference: false));
        s.Holders.Add(BoardLine(HolderKind.Vc, 4000000, 4000000, 2, 1, true, null, false));
        s.VcSeats = 1;
        s.BoardSeats = 2;
        var o = new Cap { Place = "O~1" };
        o.Holders.Add(BoardLine(HolderKind.Player, 5000000, preference: false));
        o.Holders.Add(BoardLine(HolderKind.Angel, 5000000, 1000000, 0, 1, false, null, false));
        MergeFigures f = CapMerge.Plan(s, o, 10000000, 20000000, default(MergeTerms));
        Check(f.Ok && f.RatioMille == 1000 * 2 && f.Issued == 20000000 && f.Joint.Total == 30000000, "board merger: a firm worth twice as much at the same shares takes two survivor shares for one (ratio " + f.RatioMille + ", issued "
            + f.Issued + ")");
        Check(CapMerge.Verify(f, s, o) == null, "board merger: the worked case adds up (" + CapMerge.Verify(f, s, o) + ")");
        Check(f.PlayerAfter == (int)((6000000L + 10000000L) * 1000 / 30000000L) && !f.ControlLost, "board merger: the player's share is the survivor's line and the other's swapped (" + f.PlayerAfter + " thousandths)");
        MergeGroup player = f.Groups.First(g => g.Kind == (int)HolderKind.Player);
        MergeGroup angel = f.Groups.First(g => g.Kind == (int)HolderKind.Angel);
        Check(angel.ValueBefore == 10000000 && angel.ValueAfter == 10000000, "board merger: a holder swapped at the fair exchange is worth what it was (" + angel.ValueBefore + " to " + angel.ValueAfter + ")");
        Check(player.ValueBefore == 6000000 + 10000000 && Math.Abs(player.ValueAfter - player.ValueBefore) <= 2 * 4, "board merger: the player's lines are worth what they were together ("
            + player.ValueBefore + " to " + player.ValueAfter + ")");

        // a premium moves value from the survivor's owners to the other firm's, and the total stays
        MergeFigures dear = CapMerge.Plan(s, o, 10000000, 20000000, new MergeTerms { PremiumBp = 1000 });
        MergeGroup vc = dear.Groups.First(g => g.Kind == (int)HolderKind.Vc), angelDear = dear.Groups.First(g => g.Kind == (int)HolderKind.Angel);
        Check(dear.Ok && vc.ValueAfter < vc.ValueBefore && angelDear.ValueAfter > angelDear.ValueBefore && CapMerge.Verify(dear, s, o) == null,
            "board merger: a premium of 10% takes from the survivor's owners and gives to the joining firm's, and the whole still adds up");

        // cash: the player buys a part of the outside owner's new shares at their deal value
        MergeFigures cash = CapMerge.Plan(s, o, 10000000, 20000000, new MergeTerms { CashBp = 5000 });
        MergeGroup angelCash = cash.Groups.First(g => g.Kind == (int)HolderKind.Angel);
        Check(cash.Ok && cash.Bought == 5000000 && Math.Abs(cash.Cash - 5000000) <= 1 && angelCash.CashIn == cash.Cash && angelCash.SharesAfter == 5000000 && CapMerge.Verify(cash, s, o) == null,
            "board merger: half of an angel's new shares bought for cash pays half their worth (" + cash.Cash + " for " + cash.Bought + " shares)");
        Check(cash.PlayerAfter > f.PlayerAfter, "board merger: shares the player buys count to the player's share (" + f.PlayerAfter + " to " + cash.PlayerAfter + ")");

        // control: a firm much larger than the player's own takes the player under half, and the venture holders are given the majority
        var big = new Cap { Place = "O~2" };
        big.Holders.Add(BoardLine(HolderKind.Player, 2000000, preference: false));
        big.Holders.Add(BoardLine(HolderKind.Vc, 8000000, 8000000, 3, 1, true, null, false));
        big.VcSeats = 1;
        big.BoardSeats = 2;
        MergeFigures lost = CapMerge.Plan(s, big, 10000000, 30000000, default(MergeTerms));
        Check(lost.Ok && lost.ControlLost && lost.PlayerAfter < 500 && lost.Joint.VcSeats * 2 > lost.Joint.BoardSeats && CapMerge.Verify(lost, s, big) == null,
            "board merger: a player under half of the joint firm has lost control, and the venture holders have the board (" + lost.PlayerAfter + " thousandths, seats " + lost.Joint.VcSeats + " of "
            + lost.Joint.BoardSeats + ")");
        MergeFigures kept = CapMerge.Plan(s, o, 20000000, 10000000, default(MergeTerms));
        Check(kept.Ok && !kept.ControlLost, "board merger: a small firm joining a large one keeps the player's half (" + kept.PlayerAfter + ")");

        // the refusals
        var listed = BoardRandomCap(new Random(5), "L~1", true, true);
        Check(CapMerge.Plan(listed, listed, 1, 1, default(MergeTerms)).Why == MergeNo.BothPublic, "board merger: two listed firms are refused");
        Check(CapMerge.Plan(s, listed, 10000000, 10000000, default(MergeTerms)).Why == MergeNo.PublicOther, "board merger: the listed firm must be the survivor");
        Check(CapMerge.Plan(listed, s, 10000000, 10000000, default(MergeTerms)).Ok, "board merger: a listed survivor takes a private firm in");
        Check(CapMerge.Plan(s, o, 0, 10, default(MergeTerms)).Why == MergeNo.NoValue && CapMerge.Plan(s, o, 10, -1, default(MergeTerms)).Why == MergeNo.NoValue, "board merger: a firm worth nothing is refused");
        var raising = BoardRandomCap(new Random(6), "R~1", false, true);
        raising.RaiseUntil = 50;
        Check(CapMerge.Plan(s, raising, 10000000, 10000000, default(MergeTerms)).Why == MergeNo.Raising, "board merger: a firm raising a round is refused");
        Check(CapMerge.Plan(s, o, 10000000, 20000000, default(MergeTerms)).Joint.Sites.SequenceEqual(new[] { "O~1" }), "board merger: the joining firm becomes a site of the joint table");
        Check(s.Holders.Count == 2 && s.Total == 10000000 && o.Total == 10000000, "board merger: planning changes neither table");

        // a seat for the joining firm's venture holder
        var vo = new Cap { Place = "O~3" };
        vo.Holders.Add(BoardLine(HolderKind.Player, 7000000, preference: false));
        vo.Holders.Add(BoardLine(HolderKind.Vc, 3000000, 3000000, 4, 1, false, null, false));
        vo.BoardSeats = 1;
        MergeFigures seat = CapMerge.Plan(s, vo, 10000000, 10000000, new MergeTerms { Seat = true }), noSeat = CapMerge.Plan(s, vo, 10000000, 10000000, default(MergeTerms));
        Check(seat.Joint.VcSeats == noSeat.Joint.VcSeats + 1 && CapMerge.Verify(seat, s, vo) == null, "board merger: the seat goes to the joining firm's venture holder that had none");
        Check(CapMerge.Ratio(10, 10, 20, 10, 0) == 2m && CapMerge.Ratio(0, 10, 20, 10, 0) == 0m && CapMerge.Ratio(10, 10, 20, 10, 1000) > 2m, "board merger: the exchange follows the two worths and the premium");
        Check(CapMerge.FairBandBp == HoldingCatalogue.FairBandBp && HoldingCatalogue.FoldKeepMille == VentureCatalogue.BoughtKeep && BoardRules.KindPool == (int)HolderKind.Pool
            && BoardRules.KindVc == (int)HolderKind.Vc && BoardRules.KindAngel == (int)HolderKind.Angel && BoardRules.KindFund == (int)HolderKind.Fund && BoardRules.KindPlayer == (int)HolderKind.Player
            && BoardRules.KindPublic == (int)HolderKind.Public, "board merger: the group's numbers for the band, the folded customers and the holders' kinds are the tech sector's");
    }

    // Thousands of random tables: everything adds up, and a fair swap of common shares moves no value.
    private static void BoardCapSurveys()
    {
        var r = new Random(52);
        int ok = 0, refused = 0, bad = 0, control = 0, fairBad = 0, fairRuns = 0;
        string first = null;
        for (int n = 0; n < 6000; n++)
        {
            bool common = n % 3 == 0;
            bool listed = n % 7 == 0;
            Cap s = BoardRandomCap(r, "S~" + n, listed, common), o = r.Next(5) == 0 ? CapMerge.Plain("O~" + n) : BoardRandomCap(r, "O~" + n, false, common);
            long vs = 100000 + (long)(r.NextDouble() * 5e9), vo = 100000 + (long)(r.NextDouble() * 5e9);
            var t = new MergeTerms { PremiumBp = common ? 0 : r.Next(-1000, 2001), CashBp = common ? 0 : r.Next(0, 5) * 1000, Seat = r.Next(4) == 0 };
            MergeFigures f = CapMerge.Plan(s, o, vs, vo, t);
            if (!f.Ok)
            {
                refused++;
                continue;
            }
            ok++;
            string why = CapMerge.Verify(f, s, o);
            if (why != null)
            {
                bad++;
                first = first ?? "case " + n + ": " + why;
            }
            control += f.ControlLost ? 1 : 0;
            if (f.ControlLost && f.Joint.VcSeats > 0 && !(f.Joint.VcSeats * 2 > f.Joint.BoardSeats) && f.Joint.Holders.Any(h => h.Kind == (int)HolderKind.Vc && !h.Board))
            {
                bad++;
                first = first ?? "case " + n + ": control lost with a venture line left unseated and no majority";
            }
            if (common && t.PremiumBp == 0 && !f.Joint.Holders.Any(h => h.Preference > 0))
            {
                fairRuns++;
                long tolerance = (f.Joint.Holders.Count + 4) * (Math.Max(vs / Math.Max(1, f.TotalS), vo / Math.Max(1, f.TotalO)) + 1) + 4;
                foreach (MergeGroup g in f.Groups)
                {
                    if (Math.Abs(g.ValueAfter + g.CashIn - g.ValueBefore) > tolerance + (g.Kind == (int)HolderKind.Player ? 4 * tolerance : 0))
                    {
                        fairBad++;
                        first = first ?? "case " + n + ": group " + g.Kind + " moved " + (g.ValueAfter - g.ValueBefore) + " by a fair swap (tolerance " + tolerance + ")";
                        break;
                    }
                }
            }
        }
        Check(bad == 0, "board merger: 6,000 random pairs of tables, " + ok + " merged and " + refused + " refused, every share, cent, seat and control adds up (" + (first ?? "no failure") + ")");
        Check(ok > 4000 && control > 100 && control < ok, "board merger: the survey reaches merged cases, and some lose control and some do not (" + ok + " merged, " + control + " lost control)");
        Check(fairBad == 0 && fairRuns > 500, "board merger: a fair swap of common shares moves no group's worth by more than the shares' rounding, " + fairRuns + " tables (" + fairBad + " moved)");
        // determinism and no change to the inputs
        var a = BoardRandomCap(new Random(9), "A~1", false, false);
        var b = BoardRandomCap(new Random(10), "B~1", false, false);
        long ta = a.Total, tb = b.Total;
        MergeFigures x = CapMerge.Plan(a, b, 400000000, 300000000, new MergeTerms { PremiumBp = 500, CashBp = 2000 }), y = CapMerge.Plan(a, b, 400000000, 300000000, new MergeTerms { PremiumBp = 500, CashBp = 2000 });
        Check(x.Ok == y.Ok && (!x.Ok || (x.Joint.Total == y.Joint.Total && x.Cash == y.Cash && x.PlayerAfter == y.PlayerAfter)) && a.Total == ta && b.Total == tb, "board merger: the same tables and terms give the same joint table, and the inputs stay as they were");
    }

    private static void BoardAccountChecks()
    {
        bool balance = true, none = true;
        var r = new Random(77);
        for (int n = 0; n < 500; n++)
        {
            Cap s = BoardRandomCap(r, "S", false, true), o = BoardRandomCap(r, "O", false, true);
            bool openS = r.Next(3) > 0, openO = r.Next(3) > 0;
            s.Acc.Open = openS;
            o.Acc.Open = openO;
            s.Acc.Raised = openS ? r.Next(1000000) : 0;
            s.Acc.Own = openS ? r.Next(500000) : 0;
            s.Acc.Out = openS ? r.Next(100000) : 0;
            o.Acc.Raised = openO ? r.Next(1000000) : 0;
            o.Acc.Own = openO ? r.Next(500000) : 0;
            o.Acc.Out = openO ? r.Next(100000) : 0;
            o.Acc.Wound = openO && r.Next(10) == 0;
            MergeFigures f = CapMerge.Plan(s, o, 10000000, 10000000, default(MergeTerms));
            long before = CapMerge.JoinAccounts(f.Joint, s, o, 100);
            long want = (openS ? StartupMoney.Balance(s) : 0) + (openO && !o.Acc.Wound ? StartupMoney.Balance(o) : 0);
            balance &= before == want && (!f.Joint.Acc.Open || StartupMoney.Balance(f.Joint) == want);
            none &= openS || (openO && !o.Acc.Wound) || !f.Joint.Acc.Open;
        }
        Check(balance, "board merger: the joint firm's account holds exactly what the two held, over 500 random accounts");
        Check(none, "board merger: no account is opened where neither firm had one");
        var one = BoardRandomCap(new Random(3), "S", false, true);
        var two = BoardRandomCap(new Random(4), "O", false, true);
        one.Acc.Open = true;
        one.Acc.Step = 1;
        two.Acc.Open = true;
        two.Acc.Step = 3;
        two.Acc.Loan = 500;
        MergeFigures m = CapMerge.Plan(one, two, 1000000, 1000000, default(MergeTerms));
        CapMerge.JoinAccounts(m.Joint, one, two, 90);
        Check(m.Joint.Acc.Step == 3 && m.Joint.Acc.Loan == 500, "board merger: the worse step of the board's ladder and a director's loan come into the joint account");
        BoardRecordChecks();
    }

    // What the two boards hold on record is one board's after a merger: nothing a board knows is wiped, and nothing is asked twice.
    private static void BoardRecordChecks()
    {
        var one = BoardRandomCap(new Random(3), "S", false, true);
        var two = BoardRandomCap(new Random(4), "O", false, true);
        two.Rt.Breaches = 2;
        two.Rt.BreachDay = 60;
        two.Rt.RefusedUntil = 95;
        two.Rt.SlipDay = 70;
        two.Misses = 1;
        two.Pressure = 1;
        MergeFigures m = CapMerge.Plan(one, two, 1000000, 1000000, default(MergeTerms));
        CapMerge.JoinRights(m.Joint, one, two, 90);
        CapRights r = m.Joint.Rt;
        Check(r.Breaches == 2 && r.BreachDay == 60 && r.RefusedUntil == 95 && r.SlipDay == 70 && VentureTerms.Extra(m.Joint, 90) == VentureTerms.Extra(two, 90) && VentureTerms.Extra(two, 90) > 0,
            "board merger: the joining firm's breaches, a refusal and a slip in its pack weigh on the joint firm as they did on it");
        Check(m.Joint.Misses == 1 && m.Joint.Pressure == 1, "board merger: a target the joining firm missed and its board's warning stay on the joint firm's record");
        one.Rt.Breaches = 1;
        one.Rt.BreachDay = 80;
        CapMerge.JoinRights(m.Joint, one, two, 90);
        Check(r.Breaches == 3 && r.BreachDay == 80, "board merger: the live breaches of both firms count together from the later one");
        one.Rt.BreachDay = 300;
        CapMerge.JoinRights(m.Joint, one, two, 60 + TermsCatalogue.BreachDays);
        Check(r.Breaches == 1 && r.BreachDay == 300, "board merger: a breach that no longer weighs is not brought back by the other firm's");
        one.Rt.Approved = 100;
        one.Rt.ApprovedUntil = 99;
        two.Rt.Approved = 900;
        two.Rt.ApprovedUntil = 95;
        CapMerge.JoinRights(m.Joint, one, two, 90);
        bool larger = r.Approved == 900 && r.ApprovedUntil == 95;
        CapMerge.JoinRights(m.Joint, one, two, 97);
        Check(larger && r.Approved == 100 && r.ApprovedUntil == 99, "board merger: the larger big spend agreed stays agreed, and one that has run out is never taken for the one that stands");
        one.Stage = 1;
        one.Rt.RaiseStage = 1;
        two.Stage = 3;
        two.Rt.RaiseStage = 3;
        MergeFigures n = CapMerge.Plan(one, two, 1000000, 1000000, default(MergeTerms));
        CapMerge.JoinRights(n.Joint, one, two, 90);
        bool asked = n.Joint.Rt.RaiseStage == n.Joint.Stage;
        two.Rt.RaiseStage = -2;
        CapMerge.JoinRights(n.Joint, one, two, 90);
        Check(asked && n.Joint.Rt.RaiseStage != n.Joint.Stage, "board merger: a salary vote of this round is not asked again, and one of an earlier round does not bar the next");
        one.OptionsGranted = two.OptionsGranted = 50;
        one.OptionsChecked = two.OptionsChecked = 1;
        one.Unassigned = 7;
        two.Unassigned = 1000;
        MergeFigures q = CapMerge.Plan(one, two, 1000000, 500000, default(MergeTerms));
        Check(q.Ok && q.Joint.Unassigned == 7 + CapMerge.Swap(1000, q.Ratio) && q.Ratio == CapMerge.Ratio(1000000, one.Total, 500000, two.Total, 0) && q.Joint.OptionsChecked == 1,
            "board merger: options waiting for the joining firm's staff come in at the exchange, as every share does");
        two.OptionsGranted = 0;
        two.OptionsChecked = 0;
        bool none = CapMerge.Plan(one, two, 1000000, 500000, default(MergeTerms)).Joint.OptionsChecked == 1;
        two.OptionsGranted = 50;
        Check(none && CapMerge.Plan(one, two, 1000000, 500000, default(MergeTerms)).Joint.OptionsChecked == 0,
            "board merger: a firm with no options is looked over already, so the other's are not looked for again; one not looked over yet is");
        two.Pressure = 2;
        one.Pressure = 0;
        bool warned = CapMerge.Plan(one, two, 1000000, 1000000, default(MergeTerms)).Joint.Pressure == 1;
        one.Pressure = 2;
        Check(warned && CapMerge.Plan(one, two, 1000000, 1000000, default(MergeTerms)).Joint.Pressure == 2,
            "board merger: a chief executive put in by the board stays with the firm that runs the joint one, and is a warning for the other's");
    }

    private static BoardPlan BoardPlanOf(long vs, long vo, long ps, long po, int gs, int go, int playerAfter, params BoardGroup[] groups)
    {
        var p = new BoardPlan
        {
            S = new BoardSide { Place = "S", Name = "S", Value = vs, ProfitDay = ps, GrowthBp = gs, Debt = vs / 10 },
            O = new BoardSide { Place = "O", Name = "O", Value = vo, ProfitDay = po, GrowthBp = go, Debt = vo / 10 },
            PlayerAfter = playerAfter, CoverS = 3000, CoverO = 3000, CoverJoint = 3000
        };
        p.Groups.AddRange(groups);
        return p;
    }

    private static BoardGroup BoardVc(long before, long after, int share = 300, int shareAfter = 250, int seats = 1, int temper = 500)
    {
        return new BoardGroup { Kind = BoardRules.KindVc, Who = 2, Sides = 1, Seats = seats, SeatsAfter = seats, Temper = temper, ValueBefore = before, ValueAfter = after, ShareBeforeMille = share, ShareAfterMille = shareAfter };
    }

    private static void BoardWeighChecks()
    {
        bool sums = true;
        foreach (int kind in new[] { 1, 2, 3, 4, 5, 6 })
        {
            foreach (int temper in new[] { 0, 300, 500, 700, 1000 })
            {
                foreach (long pref in new[] { 0L, 100L })
                {
                    int[] w = BoardRules.Weights(new BoardGroup { Kind = kind, Temper = temper, PrefBefore = pref });
                    sums &= w.Sum() == 100 && w.All(x => x >= 0) && (pref > 0 || w[(int)BoardWant.Terms] == 0);
                }
            }
        }
        Check(sums, "board weighing: every body of owners weighs six wants that add to 100, and none weighs a preference it does not carry");
        BoardPlan plan = BoardPlanOf(1000000, 1000000, 1000, 1000, 100, 100, 700, BoardVc(500000, 560000));
        BoardVerdict better = BoardRules.Verdict(plan, plan.Groups[0], false, 0, false, false);
        plan.Groups[0].ValueAfter = 400000;
        BoardVerdict worse = BoardRules.Verdict(plan, plan.Groups[0], false, 0, false, false);
        Check(better.Chance > worse.Chance && better.Chance <= HoldingCatalogue.ChanceMost && worse.Chance >= HoldingCatalogue.ChanceLeast, "board weighing: a fund whose lines gain says yes more often than one whose lines lose (" + better.Chance + " against "
            + worse.Chance + " thousandths)");
        Check(worse.Against == (int)BoardWant.Value && worse.ScoreAgainst < 0 && better.Want == (int)BoardWant.Value, "board weighing: what weighs most against a firm whose lines lose is their value, and the reason can be named");
        plan.Groups[0].ValueAfter = 560000;
        BoardVerdict plain = BoardRules.Verdict(plan, plan.Groups[0], false, 0, false, false), backed = BoardRules.Verdict(plan, plan.Groups[0], false, 0, true, true), money = BoardRules.Verdict(plan, plan.Groups[0], false, BoardRules.EmphasisMoney, false, false);
        Check(backed.Chance == Math.Min(HoldingCatalogue.ChanceMost, plain.Chance + HoldingCatalogue.OpinionBonus) && money.Chance >= plain.Chance && money.Chance <= plain.Chance + HoldingCatalogue.EmphasisMost,
            "board weighing: a fairness opinion adds its bonus and a case made on money adds no more than its most (" + plain.Chance + ", " + backed.Chance + ", " + money.Chance + ")");
        BoardVerdict hard = BoardRules.Verdict(plan, BoardVc(500000, 560000, temper: 950), false, 0, false, false), easy = BoardRules.Verdict(plan, BoardVc(500000, 560000, temper: 50), false, 0, false, false);
        Check(hard.Chance < easy.Chance, "board weighing: a demanding venture firm is harder to please than an easy one (" + hard.Chance + " against " + easy.Chance + ")");
        var player = new BoardGroup { Kind = BoardRules.KindPlayer, ShareBeforeMille = 800, ShareAfterMille = 400, ValueBefore = 1, ValueAfter = 1 };
        BoardVerdict you = BoardRules.Verdict(plan, player, false, 0, false, false);
        Check(you.Chance == 1000 && !you.Required && BoardRules.Scores(plan, player, false)[(int)BoardWant.Control] < 0, "board weighing: the player always agrees with themselves and sees their control fall under half");
        var staff = new BoardGroup { Kind = BoardRules.KindPool, ValueBefore = 100, ValueAfter = 100, ShareBeforeMille = 100, ShareAfterMille = 100 };
        var pub = new BoardGroup { Kind = BoardRules.KindPublic, ValueBefore = 100, ValueAfter = 100, ShareBeforeMille = 100, ShareAfterMille = 100 };
        Check(!BoardRules.Verdict(plan, staff, false, 0, false, false).Required && BoardRules.Verdict(plan, pub, false, 0, false, false).Votes
            && BoardRules.Verdict(plan, pub, false, 0, false, false).Chance < BoardRules.Verdict(plan, pub, false, 0, false, true).Chance, "board weighing: the staff are asked and do not block, the public votes, and a deal with no opinion behind it chills the public");
        // a larger holder or one with a seat must agree; a small one with no seat need not
        Check(BoardRules.Verdict(plan, BoardVc(100, 100, share: 50, seats: 0), false, 0, false, false).Required == false && BoardRules.Verdict(plan, BoardVc(100, 100, share: 250, seats: 0), false, 0, false, false).Required
            && BoardRules.Verdict(plan, BoardVc(100, 100, share: 50, seats: 1), false, 0, false, false).Required, "board weighing: a seat or a fifth of a firm gives a veto, a small stake with no seat does not");
        // profit, growth and debt are read from the firms
        BoardPlan rich = BoardPlanOf(1000000, 1000000, 100, 3000, 0, 0, 700, BoardVc(500000, 560000));
        BoardPlan poor = BoardPlanOf(1000000, 1000000, 3000, 100, 0, 0, 700, BoardVc(500000, 560000));
        int[] richSc = BoardRules.Scores(rich, rich.Groups[0], false), poorSc = BoardRules.Scores(poor, poor.Groups[0], false);
        Check(richSc[(int)BoardWant.Profit] > 0 && poorSc[(int)BoardWant.Profit] < 0, "board weighing: joining a more profitable firm pleases a firm's owners and joining a poorer one does not (" + richSc[1] + ", " + poorSc[1] + ")");
        BoardPlan fast = BoardPlanOf(1000000, 1000000, 1000, 1000, 100, 1500, 700, BoardVc(500000, 560000));
        Check(BoardRules.Scores(fast, fast.Groups[0], false)[(int)BoardWant.Growth] > 0 && BoardRules.Scores(plan, plan.Groups[0], false)[(int)BoardWant.Growth] == 0, "board weighing: growth is read against the owners' own firm");
        BoardPlan debt = BoardPlanOf(1000000, 1000000, 1000, 1000, 0, 0, 700, BoardVc(500000, 560000));
        debt.O.Debt = 900000;
        Check(BoardRules.Scores(debt, debt.Groups[0], false)[(int)BoardWant.Debt] < 0, "board weighing: taking on a heavily indebted firm is held against it");
        Check(BoardRules.Scores(plan, plan.Groups[0], true)[(int)BoardWant.Profit] > BoardRules.Scores(plan, plan.Groups[0], false)[(int)BoardWant.Profit], "board weighing: a hard integration raises the profit the owners expect");
        bool bounded = true;
        var rr = new Random(11);
        for (int i = 0; i < 4000; i++)
        {
            BoardPlan q = BoardPlanOf(1 + rr.Next(1 << 30), 1 + rr.Next(1 << 30), rr.Next(-100000, 100000), rr.Next(-100000, 100000), rr.Next(-3000, 3000), rr.Next(-3000, 3000), rr.Next(0, 1000),
                BoardVc(rr.Next(0, 1 << 20), rr.Next(0, 1 << 20), rr.Next(0, 1000), rr.Next(0, 1000), rr.Next(0, 3), rr.Next(0, 1001)));
            q.Groups[0].PrefBefore = rr.Next(2) * 1000;
            q.CoverJoint = rr.Next(0, 5001);
            BoardVerdict v = BoardRules.Verdict(q, q.Groups[0], rr.Next(2) == 0, rr.Next(4), rr.Next(2) == 0, rr.Next(2) == 0);
            int[] sc = BoardRules.Scores(q, q.Groups[0], false);
            bounded &= v.Chance >= HoldingCatalogue.ChanceLeast && v.Chance <= HoldingCatalogue.ChanceMost && sc.All(x => x >= -100 && x <= 100) && v.Lean >= -100 && v.Lean <= 100;
        }
        Check(bounded, "board weighing: over 4,000 random figures every score stays between -100 and 100 and every chance between 5% and 95%");
    }

    private static void BoardSittingChecks()
    {
        BoardPlan plan = BoardPlanOf(1000000, 1000000, 1000, 1000, 100, 100, 700, BoardVc(500000, 560000), BoardVc(400000, 300000));
        plan.Groups[1].Who = 5;
        plan.Groups.Add(new BoardGroup { Kind = BoardRules.KindPool, ValueBefore = 100, ValueAfter = 100, ShareBeforeMille = 100, ShareAfterMille = 100 });
        plan.Groups.Add(new BoardGroup { Kind = BoardRules.KindPublic, ValueBefore = 100, ValueAfter = 100, ShareBeforeMille = 100, ShareAfterMille = 100 });
        var talks = new BoardTalks { Id = 3 };
        var v = new List<BoardVerdict>();
        BoardRules.Verdicts(plan, talks, 0, 100, v);
        Check(v.Count == 4 && v[0].Required && v[1].Required && !v[2].Required && v[3].Votes, "board sitting: the venture holders' say is needed, the staff's is asked and the public votes");
        int overall = BoardRules.Overall(v, false), withPublic = BoardRules.Overall(v, true);
        Check(overall == v[0].Chance * v[1].Chance / 1000 && withPublic <= overall, "board sitting: the chance shown is the product of the chances of those whose say is needed (" + overall + ", with the public " + withPublic + ")");
        bool again = true;
        int yes = 0, no = 0;
        for (int sitting = 1; sitting <= 3; sitting++)
        {
            SittingOutcome a = BoardRules.Sit(v, 7, talks.Id, sitting, out bool staffA), b = BoardRules.Sit(v, 7, talks.Id, sitting, out bool staffB);
            again &= a.Agreed == b.Agreed && a.Kind == b.Kind && a.Who == b.Who && staffA == staffB && a.Needed == 2;
        }
        Check(again, "board sitting: the same talks, sitting and seed always give the same answer, so loading and sitting again changes nothing");
        // over many talks the rate of yes follows the chance
        int trials = 4000;
        for (int id = 1; id <= trials; id++)
        {
            SittingOutcome o = BoardRules.Sit(v, 9, id, 1, out _);
            yes += o.Agreed ? 1 : 0;
            no += o.Agreed ? 0 : 1;
        }
        double expect = overall / 1000.0, seen = yes / (double)trials;
        Check(Math.Abs(seen - expect) < 0.04, "board sitting: over " + trials + " talks the boards agree as often as the chance says (" + seen.ToString("0.000") + " against " + expect.ToString("0.000") + ")");
        // the one that holds it up is named, with the want that weighs against the terms with it or none (BoardPageChecks.cs has both cases apart)
        bool named = true;
        for (int id = 1; id <= 200; id++)
        {
            SittingOutcome o = BoardRules.Sit(v, 9, id, 2, out _);
            BoardVerdict by = o.Who == 2 ? v[0] : v[1];
            named &= o.Agreed || (o.Kind == BoardRules.KindVc && (o.Who == 2 || o.Who == 5) && o.Want == (by.Unmet ? by.Against : -1) && o.Want < (int)BoardWant.Count);
        }
        Check(named, "board sitting: a refusal names who held it up, and what weighs against the terms with them when something does");
        bool vote = true;
        int passed = 0;
        for (int id = 1; id <= trials; id++)
        {
            vote &= BoardRules.Vote(v, 4, id, out int chance) == BoardRules.Vote(v, 4, id, out _) && chance == v[3].Chance;
            passed += BoardRules.Vote(v, 4, id, out _) ? 1 : 0;
        }
        Check(vote && Math.Abs(passed / (double)trials - v[3].Chance / 1000.0) < 0.04, "board sitting: the shareholders' vote is deterministic and passes as often as the public's chance says (" + (passed / (double)trials).ToString("0.000") + ")");
        Check(BoardRules.Vote(new List<BoardVerdict>(), 1, 1, out int none) && none == 1000, "board sitting: a vote with no public in it passes");
        Check(BoardRules.Roll(1, 2, 3, 4) == BoardRules.Roll(1, 2, 3, 4) && BoardRules.Roll(1, 2, 3, 4) != BoardRules.Roll(1, 2, 4, 4) || BoardRules.Roll(1, 2, 3, 5) != BoardRules.Roll(1, 2, 3, 4),
            "board sitting: the roll is a hash of the save, the talks, the sitting and the owner");
        Check(BoardRules.Key(BoardRules.KindVc, 3) == 2003 && BoardRules.Key(BoardRules.KindPublic, 9) == 6000, "board sitting: a body of owners' number is its kind and, for a venture firm, which");
    }

    private static void BoardTermsChecks()
    {
        int p = HoldingCatalogue.PremiumLeastBp, steps = 0;
        var seen = new List<int>();
        do
        {
            seen.Add(p);
            p = BoardRules.NextPremium(p);
            steps++;
        }
        while (p != HoldingCatalogue.PremiumLeastBp && steps < 50);
        Check(seen[0] == HoldingCatalogue.PremiumLeastBp && seen.Last() == HoldingCatalogue.PremiumMostBp && seen.Contains(0) && seen.SequenceEqual(seen.OrderBy(x => x)), "board terms: the premium cycles from -10% to +20% in steps of 5% and starts over (" + string.Join(",", seen) + ")");
        int c = 0;
        var cashes = new List<int>();
        do
        {
            cashes.Add(c);
            c = BoardRules.NextCash(c);
        }
        while (c != 0 && cashes.Count < 50);
        Check(cashes.SequenceEqual(new[] { 0, 1000, 2000, 3000, 4000 }), "board terms: the cash part cycles from none to 40% in steps of 10%");
        Check(BoardRules.OpinionFee(100000, 100000, PriceRules.Start) == 5000 && BoardRules.OpinionFee(50000000, 50000000, PriceRules.Start) == 500000 && BoardRules.OpinionFee(1, 1, 2000) == 10000,
            "board terms: a fairness opinion costs half a per cent of the two worths, never under 5,000, and follows prices");
        Check(BoardRules.Backed(100, 0, 120) && BoardRules.Backed(100, 500, 130) && !BoardRules.Backed(100, 600, 120) && !BoardRules.Backed(100, 0, 131) && !BoardRules.Backed(0, 0, 10),
            "board terms: an opinion backs a premium inside the band for thirty days, and not one outside it, or an opinion never bought");
        long full = BoardRules.Integration(1000000, 1000000, false), trim = BoardRules.Integration(1000000, 1000000, true);
        Check(full == HoldingRules.IntegrationTotal(1000000, 1000000) && trim == full * HoldingCatalogue.TrimIntegrationBp / 10000 && trim < full, "board terms: a hard integration makes the integration cheaper");

        // who may talk
        HoldingFile f = HoldingMerged(0, 1, 2);
        Check(BoardRules.Eligible(f, 1, 2, 100, false, 1, 1, 1, 0) == BoardWhy.Ok && BoardRules.Eligible(f, 1, 1, 100, false, 1, 1, 1, 0) == BoardWhy.Same && BoardRules.Eligible(f, 1, 9, 100, false, 1, 1, 1, 0) == BoardWhy.NoSuch,
            "board talks: two companies of the group, one with outside owners, may talk; one company cannot talk to itself and one that is not there cannot be talked to");
        Check(BoardRules.Eligible(f, 1, 2, 100, false, 0, 0, 1, 1) == BoardWhy.NoFirm && BoardRules.Eligible(f, 1, 2, 100, false, 2, 2, 1, 1) == BoardWhy.TwoBoards && BoardRules.Eligible(f, 1, 2, 100, false, 1, 0, 1, 0) == BoardWhy.Plain,
            "board talks: both companies need a firm, a company with two boards is refused, and two companies with no outside owners are merged on a paper as before");
        Check(BoardRules.Eligible(f, 1, 2, 100, true, 1, 1, 1, 0) == BoardWhy.InSession, "board talks: a shared game stands them down");
        f.Entity(1).TalksRest = 150;
        Check(BoardRules.Eligible(f, 1, 2, 100, false, 1, 1, 1, 0) == BoardWhy.Rest && BoardRules.Eligible(f, 1, 2, 150, false, 1, 1, 1, 0) == BoardWhy.Ok && BoardRules.Eligible(f, 1, 3, 100, false, 1, 1, 1, 0) == BoardWhy.Rest,
            "board talks: companies rest after a no, and the rest ends on its day");
        f.Entity(1).TalksRest = 0;
        f.Talks = new BoardTalks { Id = 1, A = 1, B = 2, PlaceS = "Shop~1", PlaceO = "Shop~2" };
        Check(BoardRules.Eligible(f, 1, 3, 100, false, 1, 1, 1, 0) == BoardWhy.Talking, "board talks: one talks at a time");
        f.Talks = null;
        HoldingRules.Register(f, "Shop~9", "Shop 9", 3, 100, 1000, HowCame.Own, true);
        Check(BoardRules.Eligible(f, 1, f.Concerns.Last().Id, 101, false, 1, 1, 1, 1) == BoardWhy.NotPooled, "board talks: the group's own rules still stand (a business must have been in the pool)");
        f.Strained = true;
        Check(BoardRules.Eligible(f, 1, 2, 100, false, 1, 1, 1, 0) == BoardWhy.Strained, "board talks: a strained group holds no talks");
        // the group's own rule for a firm with outside owners is as it was
        Check(HoldingRules.MergeCheck(HoldingMerged(0, 1), 1, 2, 100, true, false) == MergeWhy.Investors && HoldingRules.MergeCheck(HoldingMerged(0, 1), 1, 2, 100, false, false) == MergeWhy.Ok,
            "board talks: a paper for a merger still refuses a firm with outside owners and merges one without, exactly as before");
    }

    private static void BoardSaveChecks()
    {
        HoldingFile f = HoldingMerged(0, 1, 2);
        f.Entity(2).TalksRest = 222;
        f.NextId = 42;
        f.Talks = new BoardTalks
        {
            Id = 41, A = 1, B = 2, PlaceS = "Shop~1", PlaceO = "Shop~2", PremiumBp = 1500, CashBp = 2000, Seat = true, Staff = 1, Lines = 1, Opened = 90, Expires = 135, Opinion = 95, Sittings = 2, Next = 107,
            State = TalksState.Notice, VoteDay = 121, Last = SittingResult.Agreed, LastKind = 2, LastWho = 3, LastWant = (int)BoardWant.Terms, LastDay = 100
        };
        string line = HoldingStore.Write(f);
        HoldingFile g = HoldingStore.Read(line, out int version);
        BoardTalks t = g != null ? g.Talks : null;
        Check(t != null && t.Id == 41 && t.A == 1 && t.B == 2 && t.PlaceS == "Shop~1" && t.PlaceO == "Shop~2" && t.PremiumBp == 1500 && t.CashBp == 2000 && t.Seat && t.Staff == 1 && t.Lines == 1 && t.Opened == 90
            && t.Expires == 135 && t.Opinion == 95 && t.Sittings == 2 && t.Next == 107 && t.State == TalksState.Notice && t.VoteDay == 121 && t.Last == SittingResult.Agreed && t.LastKind == 2 && t.LastWho == 3
            && t.LastWant == (int)BoardWant.Terms && t.LastDay == 100, "board save: the talks round-trip with every field (" + line.Length + " characters)");
        Check(g != null && g.Entity(2).TalksRest == 222 && g.NextId > 41, "board save: a company's rest after talks and the number the next talks takes round-trip");
        string again = HoldingStore.Write(g);
        Check(again == line, "board save: writing what was read gives the same line" + (again == line ? string.Empty : " (" + line + " against " + again + ")"));
        f.Talks = null;
        string plain = HoldingStore.Write(f);
        Check(!plain.Contains("^b:") && HoldingStore.Read(plain, out _).Talks == null, "board save: a group with no talks writes no part for them, and an older line loads with none");
        string old = plain.Replace("|222^", "^").Replace("|222;", ";");
        Check(HoldingStore.Read(old, out _) != null, "board save: a line from before the rest field still loads");
        Check(HoldingStore.Read(line.Replace("^b:41|1|2|", "^b:41|7|9|"), out _).Talks == null, "board save: talks about companies that are not there are dropped");
        Check(HoldingStore.Read(line.Replace("^b:41|1|2|Shop~1|Shop~2|1500|2000|1|1|1|90|135|95|2|107|1|121|1|2|3|5|100", "^b:41|1|2|Shop~1|Shop~2|9999999|-5|1|1|1|90|135|95|2|107|1|121|1|2|3|5|100"), out _).Talks.PremiumBp
            == HoldingCatalogue.PremiumMostBp, "board save: a figure out of bounds is put inside them");
        Check(HoldingStore.Read(line + "^z:later|part", out _).Talks != null && HoldingStore.Read(line.Replace("^b:41|1|2|Shop~1|Shop~2", "^b:41|1|2||"), out _).Talks == null, "board save: a part with a letter this reader does not know is skipped, and talks with no firm are dropped");
        // a place that moves
        f.Talks = new BoardTalks { Id = 5, A = 1, B = 2, PlaceS = "Shop~1", PlaceO = "Shop~2" };
        int moved = f.Moved("Shop~2", "Shop~22", false);
        Check(moved >= 1 && f.Talks.PlaceO == "Shop~22" && f.Talks.PlaceS == "Shop~1", "board save: a firm that moves building takes the talks with it");
    }

    private static void BoardSourceChecks()
    {
        string root = System.IO.Path.Combine(RepoRoot(), "Assets", "Mods", "RealLifeOverhaul", "Scripts");
        string rules = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Economy/Holding/BoardRules.cs")), merge = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Tech/Venture/CapMerge.cs"));
        Check(!rules.Contains("using UnityEngine") && !merge.Contains("using UnityEngine") && !rules.Contains("RealLifeOverhaul.Tech") && !rules.Contains("TechRandom"), "board sources: the rules name no Unity and the group's rules name no other feature");
        string boards = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Tech/TechDirector.Boards.cs")), venture = System.IO.File.ReadAllText(System.IO.Path.Combine(root, "Tech/TechDirector.Venture.cs"));
        Check(boards.Contains("CapMerge.JoinRights(joint, ss, oo, day);") && boards.Contains("SwapOptions(oo, f.Ratio);") && boards.Contains("CapMerge.Swap(p.Options, ratio)")
            && venture.Contains("private static bool OfCap(Cap c, string place) => place == c.Place || c.Sites.Contains(place);") && venture.Contains("if (OfCap(c, p.Place))"),
            "board sources: both boards' records and the joining firm's staff options come into the joint table, and new options go to the people of every firm in it");
        // a merged firm is not sold by itself, says so in its own words, and feeds one set of books
        Func<string, string> read = path => System.IO.File.ReadAllText(System.IO.Path.Combine(root, path));
        string exitLinks = read("Wiring/Wiring.ExitLinks.cs"), stockLinks = read("Wiring/Wiring.ExitStockLinks.cs"), sale = read("Economy/Services/ServicesDirector.Sale.cs"), services = read("Economy/Services/ServicesDirector.cs");
        Check(exitLinks.Contains("ServicesBridges.Contracted = place => TechDirector.Instance != null && TechDirector.Instance.ContractHolds(place);")
            && exitLinks.Contains("ServicesBridges.Merged = place => TechDirector.Instance != null && TechDirector.Instance.IsSite(place);") && exitLinks.Contains("ServicesBridges.Merged = null;")
            && services.Contains("ServicesBridges.Merged(ServicesGame.Place(reg)) ? \"reallife_board_why_site_desk\"") && sale.Contains("string held = HeldWhy(reg);") && !read("Wiring/ListingLinks.cs").Contains("Merged"),
            "board sources: a merged firm is refused a private sale for its own reason, and a contract's question is not answered yes for it");
        Check(stockLinks.Contains("TechDirector.Instance?.AddSites(Places, MarketStore.Clean);") && boards.Contains("firms.Contains(clean(c.Place))") && boards.Contains("firms.Add(clean(c.Sites[k]))"),
            "board sources: a firm merged into a listed one leaves the whole company's books for that stock's, and one merged into an unlisted firm stays in them");
        Check(!merge.Contains("Random(") && !rules.Contains("new Random") && !rules.Contains("DateTime"), "board sources: nothing in the rules is unseeded or reads the clock, so every machine gets the same answer");
    }
}
