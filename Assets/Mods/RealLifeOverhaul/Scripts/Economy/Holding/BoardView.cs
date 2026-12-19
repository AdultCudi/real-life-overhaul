using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>What a block of the Boards page is: a heading, a label with its value, or a sentence.</summary>
    public enum BoardBlockKind
    {
        Section = 0, Row = 1, Note = 2
    }

    /// <summary>One block of the Boards page: a heading, a label with its value, or a sentence.</summary>
    public struct BoardBlock
    {
        public BoardBlockKind Kind;
        public string Label, Value;
        public HoldingTone Tone;
    }

    /// <summary>One button of the Boards page: which it is, its word, how it weighs (0 the page's main one, 1 a further one, 2 one that gives something up).</summary>
    public struct BoardButton
    {
        public int Id;
        public string Key;
        public int Weight;
        public bool Disabled;
    }

    /// <summary>
    /// What the boards' talks say, written once for the old app, the kit's page and the desk: the terms, what the merger costs, each body of owners with its share and worth before and
    /// after, what it says in words and what the player can do about it, and what comes next. Every figure comes from <see cref="BoardFacts"/>; every word is a key of en.json.
    /// Game-free: EconomyCheck reads it with the English texts.
    /// </summary>
    public static class BoardView
    {
        public const int BtnPremium = 0, BtnCash = 1, BtnSeat = 2, BtnSwap = 3, BtnStaff = 4, BtnLines = 5, BtnOpinion = 6, BtnHq = 7, BtnVote = 8, BtnWalk = 9;

        public static readonly string[] GoodKeys =
        {
            "reallife_board_good_value", "reallife_board_good_profit", "reallife_board_good_growth", "reallife_board_good_debt", "reallife_board_good_control", "reallife_board_good_terms"
        };

        public static readonly string[] BadKeys =
        {
            "reallife_board_bad_value", "reallife_board_bad_profit", "reallife_board_bad_growth", "reallife_board_bad_debt", "reallife_board_bad_control", "reallife_board_bad_terms"
        };

        public static readonly string[] ActKeys =
        {
            "reallife_board_act_value", "reallife_board_act_profit", "reallife_board_act_growth", "reallife_board_act_debt", "reallife_board_act_control", "reallife_board_act_terms"
        };

        // For a body that holds the larger share of the firm that runs the joint company: a sweeter exchange is what it loses by, so its worth and its say are answered the other way.
        public const string ActValueRun = "reallife_board_act_value_run", ActControlRun = "reallife_board_act_control_run";

        // A body that said no though no want of its own weighs against the terms: they did too little for it. What makes its yes likelier, at a sitting and at the vote.
        public const string BadNone = "reallife_board_bad_none", ActNone = "reallife_board_act_none", ActNonePublic = "reallife_board_act_none_public";

        // Why talks ended with no merger and nobody's no, by the number the log keeps: the player walked away, a company or a firm was gone, the proposal ran out.
        public static readonly string[] EndedKeys = { "reallife_board_log_walked", "reallife_board_log_gone", "reallife_board_log_lapsed" };

        // By the holder's kind (BoardRules.KindFounders and the others); a venture firm goes by its own name.
        public static readonly string[] OwnerKeys =
        {
            "reallife_board_owner_founders", "reallife_board_owner_pool", "reallife_board_owner_vc", "reallife_board_owner_angel", "reallife_board_owner_fund", "reallife_board_owner_player",
            "reallife_board_owner_public"
        };

        public static readonly string[] ButtonKeys =
        {
            "reallife_board_btn_premium", "reallife_board_btn_cash", "reallife_board_btn_seat", "reallife_board_btn_swap", "reallife_board_btn_staff", "reallife_board_btn_lines",
            "reallife_board_btn_opinion", "reallife_hold_go_hq", "reallife_board_btn_vote", "reallife_board_btn_walk"
        };

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static string N(int n) => n.ToString(Inv);

        private static int Want(int want) => want < 0 ? 0 : want >= GoodKeys.Length ? GoodKeys.Length - 1 : want;

        /// <summary>What a body of owners says of a want: that it is met, or that it is not. With no want (-1) it says that the terms do too little for it.</summary>
        public static string SayKey(int want, bool met) => !met && want < 0 ? BadNone : (met ? GoodKeys : BadKeys)[Want(want)];

        /// <summary>
        /// What the player can do about a want that is not met, for a body the exchange serves the way <paramref name="pull"/> says (1 less for the joining firm, else more): the
        /// exchange that pleases one side costs the other. With no want (-1): what makes a yes likelier all the same, at a sitting or, for the shareholders, at their vote.
        /// </summary>
        public static string ActKey(int want, int pull, bool votes = false)
        {
            if (want < 0)
            {
                return votes ? ActNonePublic : ActNone;
            }
            int k = Want(want);
            if (pull == 1 && k == (int)BoardWant.Value)
            {
                return ActValueRun;
            }
            return pull == 1 && k == (int)BoardWant.Control ? ActControlRun : ActKeys[k];
        }

        /// <summary>Why talks ended with no merger and nobody's no, in words (the log's number: 0 walked away, 1 gone, 2 ran out).</summary>
        public static string EndedWord(long why, HoldingWords w) => w(EndedKeys[why < 0 ? 0 : why >= EndedKeys.Length ? EndedKeys.Length - 1 : (int)why]);

        /// <summary>The text of why the boards cannot talk; its names are days, most and pool.</summary>
        public static string WhyKey(BoardWhy why)
        {
            switch (why)
            {
                case BoardWhy.Ok:
                    return "reallife_board_why_ok";
                case BoardWhy.Same:
                    return "reallife_hold_merge_why_same";
                case BoardWhy.NotSeated:
                    return "reallife_hold_why_seat";
                case BoardWhy.Strained:
                    return "reallife_hold_why_strained";
                case BoardWhy.NotPooled:
                    return "reallife_hold_merge_why_pool";
                case BoardWhy.Rest:
                    return "reallife_board_why_rest";
                case BoardWhy.TooBig:
                    return "reallife_hold_merge_why_big";
                case BoardWhy.InSession:
                    return "reallife_hold_why_session";
                case BoardWhy.NoFirm:
                    return "reallife_board_why_nofirm";
                case BoardWhy.TwoBoards:
                    return "reallife_board_why_two";
                case BoardWhy.Raising:
                    return "reallife_board_why_raising";
                case BoardWhy.BothPublic:
                    return "reallife_board_why_both_public";
                case BoardWhy.Talking:
                    return "reallife_board_why_talking";
                case BoardWhy.Off:
                    return "reallife_board_why_off";
                case BoardWhy.NoValue:
                    return "reallife_board_why_value";
                case BoardWhy.NoPlan:
                    return "reallife_board_why_figures";
                case BoardWhy.Cash:
                    return "reallife_board_why_cash";
                case BoardWhy.TooManyLines:
                    return "reallife_board_why_lines";
                case BoardWhy.Plain:
                    return "reallife_board_why_plain";
                case BoardWhy.PublicOther:
                    return "reallife_board_why_public_other";
                case BoardWhy.Contract:
                    return "reallife_board_why_contract";
                case BoardWhy.OnWay:
                    return "reallife_board_why_way";
                default:
                    return "reallife_hold_why_gone";
            }
        }

        /// <summary>Why the boards cannot talk, in words.</summary>
        public static string WhyWord(BoardWhy why, int rest, HoldingWords w)
        {
            return w(WhyKey(why), "days", N(rest), "most", N(HoldingCatalogue.EntityMost), "pool", N(HoldingCatalogue.MergePooledDays));
        }

        /// <summary>A body of owners by name: a venture firm's own, else what it is.</summary>
        public static string OwnerName(int kind, string name, HoldingWords w)
        {
            if (kind == BoardRules.KindVc && !string.IsNullOrEmpty(name))
            {
                return name;
            }
            return w(OwnerKeys[kind < 0 ? 0 : kind >= OwnerKeys.Length ? OwnerKeys.Length - 1 : kind]);
        }

        /// <summary>What a body of owners says of the terms as they stand: the want that is not met, else the one the terms serve best, else that nothing moves it.</summary>
        public static string Says(BoardOwnerFacts o, HoldingWords w)
        {
            if (o.Kind == BoardRules.KindPlayer)
            {
                return w(o.ShareAfterMille < 500 ? "reallife_board_say_you_lost" : "reallife_board_say_you", "share", HoldingView.Percent(o.ShareAfterMille));
            }
            if (o.Against >= 0 && o.ScoreAgainst < 0)
            {
                return w(SayKey(o.Against, false));
            }
            return o.Want >= 0 && o.ScoreWant > 0 ? w(SayKey(o.Want, true)) : w("reallife_board_say_even");
        }

        /// <summary>A body of owners, how likely it is to agree, and what it says: one sentence for the desk's page.</summary>
        public static string OwnerSays(BoardOwnerFacts o, HoldingWords w)
        {
            return w("reallife_board_owner_says", "who", OwnerName(o.Kind, o.Name, w), "chance", HoldingView.Percent(o.Chance), "say", Says(o, w));
        }

        /// <summary>What a body's answer counts for: its yes is needed, it votes at the shareholders' meeting, or it is heard and cannot block.</summary>
        public static string RoleWord(BoardOwnerFacts o, HoldingWords w)
        {
            if (o.Kind == BoardRules.KindPlayer)
            {
                return w("reallife_board_role_you");
            }
            if (o.Votes)
            {
                return w("reallife_board_role_votes", "chance", HoldingView.Percent(o.Chance));
            }
            return w(o.Required ? "reallife_board_role_needed" : "reallife_board_role_heard", "chance", HoldingView.Percent(o.Chance));
        }

        /// <summary>A body's share and worth before and after, with the cash it is paid.</summary>
        public static string OwnerFigures(BoardOwnerFacts o, HoldingWords w, Func<long, string> money)
        {
            return w(o.CashIn > 0 ? "reallife_board_owner_figures_cash" : "reallife_board_owner_figures", "from", HoldingView.Percent(o.ShareBeforeMille), "to", HoldingView.Percent(o.ShareAfterMille),
                "before", money(o.ValueBefore), "after", money(o.ValueAfter), "cash", money(o.CashIn));
        }

        private static HoldingTone ChanceTone(BoardOwnerFacts o)
        {
            if (o.Kind == BoardRules.KindPlayer)
            {
                return o.ShareAfterMille < 500 ? HoldingTone.Warn : HoldingTone.Plain;
            }
            return !o.Required && !o.Votes ? HoldingTone.Plain : o.Chance >= 700 ? HoldingTone.Good : o.Chance < 450 ? HoldingTone.Bad : HoldingTone.Warn;
        }

        private static void Section(List<BoardBlock> into, string words) => into.Add(new BoardBlock { Kind = BoardBlockKind.Section, Label = words });

        private static void Row(List<BoardBlock> into, string label, string value, HoldingTone tone = HoldingTone.Plain)
        {
            into.Add(new BoardBlock { Kind = BoardBlockKind.Row, Label = label, Value = value, Tone = tone });
        }

        private static void Note(List<BoardBlock> into, string words, HoldingTone tone = HoldingTone.Plain) => into.Add(new BoardBlock { Kind = BoardBlockKind.Note, Label = words, Tone = tone });

        /// <summary>Why no pair of companies is listed while no talks stand: the switch is off or the tech sector cannot be read; null when the pairs are listed.</summary>
        public static string PairsOff(BoardFacts b, HoldingWords w)
        {
            return b.Run ? null : w(b.Options == 0 ? "reallife_board_why_off" : "reallife_board_why_figures");
        }

        /// <summary>Two companies whose boards could talk, by name.</summary>
        public static string PairName(BoardPairFacts p, HoldingWords w) => w("reallife_board_pair", "a", p.NameA, "b", p.NameB);

        /// <summary>Whether their boards can talk now, in two words.</summary>
        public static string PairState(BoardPairFacts p, HoldingWords w) => w(p.Why == BoardWhy.Ok ? "reallife_board_pair_ok" : "reallife_board_pair_no");

        /// <summary>What opening the talks of a pair does, or why their boards cannot talk now.</summary>
        public static string PairSays(BoardPairFacts p, HoldingWords w)
        {
            return p.Why == BoardWhy.Ok ? w("reallife_board_pair_ready", "days", N(HoldingCatalogue.TalksLastDays), "most", N(HoldingCatalogue.TalksSittingsMost)) : WhyWord(p.Why, p.Rest, w);
        }

        /// <summary>
        /// For a merger partner the plain rule refuses because a tech firm has outside investors: that the two boards can talk, or why they cannot either. Null when the plain
        /// rule's own refusal is all there is to say (the talks' switch is off, or the partner is not refused for its investors).
        /// </summary>
        public static string PartnerWord(HoldingPartner p, HoldingWords w)
        {
            if (p == null || p.Why != MergeWhy.Investors || p.Board == BoardWhy.Off || p.Board == BoardWhy.NoSuch)
            {
                return null;
            }
            return p.Board == BoardWhy.Ok ? w("reallife_board_partner_ok") : w("reallife_board_partner_no", "why", WhyWord(p.Board, p.BoardRest, w));
        }

        /// <summary>A body's share of its firm before and of the joint firm after: "12.5% to 8.3%".</summary>
        public static string ShareChange(BoardOwnerFacts o, HoldingWords w)
        {
            return w("reallife_board_cell_share", "from", HoldingView.Percent(o.ShareBeforeMille), "to", HoldingView.Percent(o.ShareAfterMille));
        }

        /// <summary>What a body's lines are worth before and after, with the cash it is paid.</summary>
        public static string WorthChange(BoardOwnerFacts o, HoldingWords w, Func<long, string> money)
        {
            return w(o.CashIn > 0 ? "reallife_board_cell_worth_cash" : "reallife_board_cell_worth", "before", money(o.ValueBefore), "after", money(o.ValueAfter), "cash", money(o.CashIn));
        }

        /// <summary>How a body's answer counts, as a cell's tone.</summary>
        public static HoldingTone OwnerTone(BoardOwnerFacts o) => ChanceTone(o);

        /// <summary>
        /// What a body says of the terms: what speaks for them with it, what weighs against them, and what the player can do about a want that is not met.
        /// </summary>
        public static string SaysAndAct(BoardOwnerFacts o, HoldingWords w, out bool unmet)
        {
            string says = Says(o, w);
            unmet = o.Kind != BoardRules.KindPlayer && o.Against >= 0 && o.ScoreAgainst < 0;
            if (!unmet)
            {
                return says;
            }
            string act = w(ActKey(o.Against, o.Pull, o.Votes));
            bool likes = o.Want >= 0 && o.Want != o.Against && o.ScoreWant > 0;
            return likes ? w("reallife_board_say_both", "good", w(SayKey(o.Want, true)), "say", says, "act", act) : w("reallife_board_say_act", "say", says, "act", act);
        }

        /// <summary>A body by name with its share and worth before and after: one line for the page that lists the bodies beside it.</summary>
        public static string OwnerLine(BoardOwnerFacts o, HoldingWords w, Func<long, string> money)
        {
            return w("reallife_board_owner_line", "who", OwnerName(o.Kind, o.Name, w), "figures", OwnerFigures(o, w, money));
        }

        /// <summary>The body the page shows first while none is picked: of those whose yes is needed or who vote, the least likely to agree; else the first.</summary>
        public static int Hardest(BoardFacts b)
        {
            int best = -1;
            for (int i = 0; i < b.Owners.Count; i++)
            {
                BoardOwnerFacts o = b.Owners[i];
                if ((o.Required || o.Votes) && (best < 0 || o.Chance < b.Owners[best].Chance))
                {
                    best = i;
                }
            }
            return best < 0 && b.Owners.Count > 0 ? 0 : best;
        }

        /// <summary>How the talks work, for the page's side: said whether or not talks stand.</summary>
        public static void About(HoldingWords w, List<BoardBlock> into)
        {
            Section(into, w("reallife_board_sec_how"));
            Note(into, w("reallife_board_about_what"));
            Note(into, w("reallife_board_about_sit", "most", N(HoldingCatalogue.TalksSittingsMost), "gap", N(HoldingCatalogue.TalksGapDays), "last", N(HoldingCatalogue.TalksLastDays)));
            Note(into, w("reallife_board_about_vote", "days", N(HoldingCatalogue.TalksNoticeDays)));
            Note(into, w("reallife_board_about_no", "failed", N(HoldingCatalogue.TalksRestFailedDays), "walked", N(HoldingCatalogue.TalksRestWalkedDays)));
        }

        /// <summary>The terms of the talks that stand and what the merger costs at them.</summary>
        public static void Terms(BoardFacts b, HoldingWords w, Func<long, string> money, List<BoardBlock> into)
        {
            BoardTalks t = b.Talks;
            BoardPlan p = b.Plan;
            Section(into, w("reallife_board_sec_terms"));
            Row(into, w("reallife_board_row_runs"), b.RunName);
            Row(into, w("reallife_board_row_joins"), b.JoinName);
            if (t == null || p == null || !p.Ok)
            {
                Note(into, WhyWord(b.Why != BoardWhy.Ok ? b.Why : BoardRules.PlanWhy(p), b.Rest, w), HoldingTone.Warn);
                return;
            }
            Row(into, w("reallife_board_row_worth"), w("reallife_board_worth_value", "a", money(p.S.Value), "b", money(p.O.Value)));
            Row(into, w("reallife_board_row_exchange"), w("reallife_board_exchange_value", "ratio", N(p.RatioMille), "premium", HoldingView.Signed(t.PremiumBp)));
            Row(into, w("reallife_board_row_cash"),
                t.CashBp <= 0 ? w("reallife_board_cash_none") : w("reallife_board_cash_value", "cash", money(p.Cash), "percent", HoldingView.Percent(t.CashBp / 10)));
            Row(into, w("reallife_board_row_seat"), w(t.Seat ? "reallife_board_seat_yes" : "reallife_board_seat_no"));
            Row(into, w("reallife_board_row_staff"), w(t.Staff == 1 ? "reallife_board_staff_cut" : "reallife_board_staff_keep"));
            if (p.Overlap)
            {
                Row(into, w("reallife_board_row_lines"), w(t.Lines == 1 ? "reallife_board_lines_fold" : "reallife_board_lines_keep"));
            }
            Row(into, w("reallife_board_row_you"), w("reallife_board_you_value", "s", HoldingView.Percent(p.PlayerBeforeS), "o", HoldingView.Percent(p.PlayerBeforeO),
                "after", HoldingView.Percent(p.PlayerAfter)), p.ControlLost ? HoldingTone.Bad : HoldingTone.Plain);
            if (p.ControlLost)
            {
                Note(into, w("reallife_board_control_lost"), HoldingTone.Bad);
            }
            Section(into, w("reallife_board_sec_cost"));
            Row(into, w("reallife_hold_price_merge"), money(b.Fee));
            Row(into, w("reallife_hold_price_integration"), w("reallife_hold_price_integration_value", "total", money(b.Integration), "daily", money(b.Daily),
                "days", N(HoldingCatalogue.IntegrationDays)));
            if (b.Cash > 0)
            {
                Row(into, w("reallife_board_row_cash_due"), money(b.Cash));
            }
            string opinion = b.Backed ? w("reallife_board_opinion_fair")
                : b.Advised ? w("reallife_board_opinion_unfair", "band", HoldingView.Percent(HoldingCatalogue.FairBandBp / 10)) : w("reallife_board_opinion_none", "fee", money(b.OpinionFee));
            Row(into, w("reallife_board_row_opinion"), opinion, b.Backed ? HoldingTone.Good : b.Advised ? HoldingTone.Warn : HoldingTone.Plain);
        }

        /// <summary>
        /// The owners' heading and the chance that all whose yes is needed agree (and the shareholders', when they vote); with <paramref name="each"/>, every body after it:
        /// what its answer counts for, its share and worth before and after, and what it says.
        /// </summary>
        public static void Owners(BoardFacts b, HoldingWords w, Func<long, string> money, List<BoardBlock> into, bool each = true)
        {
            if (b.Owners.Count == 0)
            {
                return;
            }
            Section(into, w("reallife_board_sec_owners"));
            Row(into, w(b.PublicToo ? "reallife_board_row_chance_board" : "reallife_board_row_chance"), HoldingView.Percent(b.Overall) + "%",
                b.Overall >= 600 ? HoldingTone.Good : b.Overall < 300 ? HoldingTone.Bad : HoldingTone.Warn);
            if (b.PublicToo)
            {
                Row(into, w("reallife_board_row_chance_vote"), HoldingView.Percent(b.ChanceVote) + "%",
                    b.ChanceVote >= 600 ? HoldingTone.Good : b.ChanceVote < 300 ? HoldingTone.Bad : HoldingTone.Warn);
            }
            if (!each)
            {
                return;
            }
            for (int i = 0; i < b.Owners.Count; i++)
            {
                Owner(b.Owners[i], w, money, into);
            }
        }

        /// <summary>One body of owners: what its answer counts for, its share and worth before and after, what it says and what the player can do about it.</summary>
        public static void Owner(BoardOwnerFacts o, HoldingWords w, Func<long, string> money, List<BoardBlock> into)
        {
            Row(into, OwnerName(o.Kind, o.Name, w), RoleWord(o, w), ChanceTone(o));
            Note(into, OwnerFigures(o, w, money));
            string says = SaysAndAct(o, w, out bool unmet);
            Note(into, says, unmet && (o.Required || o.Votes) ? HoldingTone.Warn : HoldingTone.Plain);
        }

        /// <summary>Where the talks stand and what the player does next.</summary>
        public static void Next(BoardFacts b, HoldingWords w, Func<int, string> day, List<BoardBlock> into)
        {
            BoardTalks t = b.Talks;
            if (t == null)
            {
                return;
            }
            Section(into, w("reallife_board_sec_next"));
            if (b.Options == 0)
            {
                Note(into, w("reallife_board_why_off"), HoldingTone.Warn);
            }
            if (t.State == TalksState.Notice)
            {
                Row(into, w("reallife_board_row_state"), w("reallife_board_state_notice"), HoldingTone.Good);
                Note(into, b.VoteIn > 0 ? w("reallife_board_next_notice", "days", N(b.VoteIn), "day", day(t.VoteDay))
                    : b.AtHouse ? w("reallife_board_next_vote_house", "address", b.HouseWords) : w("reallife_board_next_vote_app"), b.VoteIn > 0 ? HoldingTone.Plain : HoldingTone.Good);
            }
            else
            {
                Row(into, w("reallife_board_row_state"), w("reallife_board_state_open", "held", N(t.Sittings), "most", N(HoldingCatalogue.TalksSittingsMost)));
                if (b.Why != BoardWhy.Ok)
                {
                    Note(into, WhyWord(b.Why, b.Rest, w), HoldingTone.Warn);
                }
                else if (b.NextIn > 0)
                {
                    Note(into, w("reallife_board_next_wait", "days", N(b.NextIn)));
                }
                else
                {
                    Note(into, b.Blocked.Length > 0 ? w(b.Blocked) : w("reallife_board_next_sit"), b.Blocked.Length > 0 ? HoldingTone.Warn : HoldingTone.Good);
                }
                if (t.Last == SittingResult.Adjourned)
                {
                    BoardOwnerFacts last = LastOwner(b, t);
                    Note(into, w("reallife_board_last_adjourned", "who", OwnerName(t.LastKind, last != null ? last.Name : string.Empty, w), "want", w(SayKey(t.LastWant, false)),
                        "act", w(ActKey(t.LastWant, last != null ? last.Pull : 2))), HoldingTone.Warn);
                }
            }
            Row(into, w("reallife_board_row_lapse"), w("reallife_hold_days_left", "days", N(b.ExpiresIn)), b.ExpiresIn <= 7 ? HoldingTone.Warn : HoldingTone.Plain);
        }

        // The body that held the last sitting up, from the owners as they stand now; null when it holds nothing any more.
        private static BoardOwnerFacts LastOwner(BoardFacts b, BoardTalks t)
        {
            for (int i = 0; i < b.Owners.Count; i++)
            {
                if (b.Owners[i].Kind == t.LastKind && b.Owners[i].Who == t.LastWho)
                {
                    return b.Owners[i];
                }
            }
            return null;
        }

        /// <summary>The buttons of the talks that stand, in the page's order: the terms while the boards have not agreed, the opinion, the way to the desk or the vote, and the way out.</summary>
        public static void Buttons(BoardFacts b, List<BoardButton> into)
        {
            BoardTalks t = b.Talks;
            if (t == null)
            {
                return;
            }
            bool open = t.State == TalksState.Open, plan = b.Plan != null && b.Plan.Ok;
            if (open && plan)
            {
                Add(into, BtnPremium, 1, false);
                Add(into, BtnCash, 1, false);
                if (SeatToGive(b))
                {
                    Add(into, BtnSeat, 1, false);
                }
                Add(into, BtnStaff, 1, false);
                if (b.Plan.Overlap)
                {
                    Add(into, BtnLines, 1, false);
                }
            }
            if (open && (b.CanSwap || !plan))
            {
                Add(into, BtnSwap, 1, false);
            }
            if (plan && !b.Advised)
            {
                Add(into, BtnOpinion, 1, false);
            }
            if (open)
            {
                Add(into, BtnHq, 0, false);
            }
            else
            {
                into.Add(new BoardButton { Id = BtnVote, Key = b.AtHouse ? "reallife_xh_go" : ButtonKeys[BtnVote], Weight = 0, Disabled = !b.AtHouse && b.VoteIn > 0 });
            }
            Add(into, BtnWalk, 2, false);
        }

        // True when the firm that joins has a venture holder: only then is there a seat to offer.
        private static bool SeatToGive(BoardFacts b)
        {
            for (int i = 0; b.Plan != null && i < b.Plan.Groups.Count; i++)
            {
                if (b.Plan.Groups[i].Kind == BoardRules.KindVc && (b.Plan.Groups[i].Sides & 2) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Add(List<BoardButton> into, int id, int weight, bool disabled)
        {
            into.Add(new BoardButton { Id = id, Key = ButtonKeys[id], Weight = weight, Disabled = disabled });
        }
    }
}
