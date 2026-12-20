using System;
using System.Collections.Generic;
using Localizor;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// The boards' talks (stage D of the group): two of the player's companies merge where a tech firm of either has outside owners. The terms are drafted on the Group app's Boards
    /// page; the boards sit at the owner's desk at the group's HQ, where each body of owners says what it wants and the player answers, sweetens or leaves it; a listed firm's
    /// shareholders vote after a notice, at the Exchange House where one stands. On yes the tech sector makes one cap table (HoldingBridges.BoardMerge) and the group's own merger
    /// follows by its own rules; on no the companies rest and the reason is named. Every chance comes from the two firms' figures and one seeded roll a sitting
    /// (<see cref="BoardRules"/>). Nothing per frame: a page, a click, a sitting, and one step of the day's spread work while talks stand.
    /// </summary>
    public sealed partial class HoldingDirector
    {
        public const int TabBoards = 5;
        public const int AnswerHold = 0, AnswerSweeten = 1, AnswerCash = 2;

        private static readonly int HotTalks = HotSpots.Slot("Economy: HoldingDirector the boards' talks (a day's step)");

        private readonly List<string> _talkPlaces = new List<string>(8);
        private readonly List<BoardVerdict> _verdicts = new List<BoardVerdict>(12);
        private Func<bool> _talksStep;
        private BoardPlan _planKept;        // the plan last read, for the pages and the desk's page built in the same frame
        private int _planFrame = -1;
        private long _planStamp;
        private int _talksDay = -1;         // the last day the talks' step ran this session

        /// <summary>True while the talks' own switch is on beside the group's.</summary>
        private static bool TalksOn => Settings.EconomyHoldingBoards;

        // ------------------------------------------------------------------------------------------------- what is read

        // The tech firms of a company, as the tech sector reads them; none when it cannot be asked.
        private BoardFirmPick PickOf(int entity)
        {
            _talkPlaces.Clear();
            for (int i = 0; _file != null && i < _file.Subs.Count; i++)
            {
                if (_file.Subs[i].Entity == entity)
                {
                    _talkPlaces.Add(_file.Subs[i].Place);
                }
            }
            try
            {
                return (HoldingBridges.BoardPick != null ? HoldingBridges.BoardPick(_talkPlaces) : null) ?? new BoardFirmPick();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return new BoardFirmPick();
            }
        }

        /// <summary>Whether the boards of two companies may talk now, with every reason the group's rules and the firms give.</summary>
        internal BoardWhy TalksWhy(int a, int b, out BoardFirmPick pa, out BoardFirmPick pb)
        {
            pa = pb = null;
            if (!_running || _file == null || Save == null)
            {
                return BoardWhy.NoSuch;
            }
            if (!TalksOn || HoldingBridges.BoardPick == null || HoldingBridges.BoardPlanner == null || HoldingBridges.BoardMerge == null)
            {
                return BoardWhy.Off;
            }
            pa = PickOf(a);
            pb = PickOf(b);
            return BoardRules.Eligible(_file, a, b, Save.Day, HoldingGame.InSession, pa.Firms, pa.Capped, pb.Firms, pb.Capped);
        }

        /// <summary>
        /// The plan of the talks at their terms now, from the cap tables and the firms' books, with the group's own fee and integration; null when the tech sector cannot be asked.
        /// Read once a frame: the desk's page asks for it several times as it is built.
        /// </summary>
        internal BoardPlan PlanOf(BoardTalks t)
        {
            if (t == null || HoldingBridges.BoardPlanner == null || _file == null)
            {
                return null;
            }
            long stamp = ((long)t.Id << 40) ^ ((long)(t.PremiumBp + 20000) << 24) ^ ((long)t.CashBp << 8) ^ (t.Seat ? 1 : 0) ^ (t.Staff << 1) ^ (t.Lines << 2) ^ ((long)t.PlaceS.GetHashCode() << 3);
            if (_planFrame == Time.frameCount && _planStamp == stamp)
            {
                return _planKept;
            }
            BoardPlan p;
            try
            {
                p = HoldingBridges.BoardPlanner(t);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                p = null;
            }
            if (p != null)
            {
                int run = EntityAt(t.PlaceS, t.A), join = EntityAt(t.PlaceO, t.B);
                MergeQuote q = QuoteMerge(run, join);
                p.Fee = q.Fee;
                p.Integration = t.Staff == 1 ? q.Integration * HoldingCatalogue.TrimIntegrationBp / 10000 : q.Integration;
                p.OpinionFee = BoardRules.OpinionFee(p.S.Value, p.O.Value, HoldingGame.Level);
            }
            _planKept = p;
            _planFrame = Time.frameCount;
            _planStamp = stamp;
            return p;
        }

        // The company a business belongs to, or the one given when it is not found.
        private int EntityAt(string place, int fallback)
        {
            HoldingSub s = _file != null ? _file.Sub(place) : null;
            return s != null ? s.Entity : fallback;
        }

        private static string FirmWords(BoardSide side) => !string.IsNullOrEmpty(side.Name) ? side.Name : HoldingGame.AddressWords(side.Place);

        // Why the talks that stand cannot go on now: the group's own merger rules first (they must hold on the day of the merger too), then the plan.
        private BoardWhy TalksNow(BoardTalks t, BoardPlan p, int day)
        {
            HoldingFile f = _file;
            if (f.Entity(t.A) == null || f.Entity(t.B) == null)
            {
                return BoardWhy.NoSuch;
            }
            if (!TalksOn || HoldingBridges.BoardMerge == null)
            {
                return BoardWhy.Off;
            }
            switch (HoldingRules.MergeCheck(f, t.A, t.B, day, false, HoldingGame.InSession))
            {
                case MergeWhy.Ok:
                    break;
                case MergeWhy.NotSeated:
                    return BoardWhy.NotSeated;
                case MergeWhy.Strained:
                    return BoardWhy.Strained;
                case MergeWhy.NotPooled:
                    return BoardWhy.NotPooled;
                case MergeWhy.Rest:
                    return BoardWhy.Rest;
                case MergeWhy.TooBig:
                    return BoardWhy.TooBig;
                case MergeWhy.InSession:
                    return BoardWhy.InSession;
                default:
                    return BoardWhy.NoSuch;
            }
            return BoardRules.PlanWhy(p);
        }

        // ------------------------------------------------------------------------------------------------- opening and the terms

        /// <summary>Opens the boards' talks between two companies. False, with a notice of the reason, when they cannot talk.</summary>
        public bool OpenTalks(int a, int b)
        {
            if (!_running || _file == null || Save == null || !_file.Seated)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_seat", null);
                return false;
            }
            if (!HoldingGame.DesksOn)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_desks", null);
                return false;
            }
            int day = Save.Day;
            ReadGame(day);
            Sync(day, false);
            HoldingFile f = _file;
            BoardWhy why = TalksWhy(a, b, out BoardFirmPick pa, out BoardFirmPick pb);
            if (why != BoardWhy.Ok)
            {
                TellWhy(why, PairRest(a, b, day));
                return false;
            }
            var t = new BoardTalks
            {
                Id = f.NextId, A = a, B = b, PlaceS = pa.Place, PlaceO = pb.Place, Opened = day, Expires = day + HoldingCatalogue.TalksLastDays, Next = day, State = TalksState.Open
            };
            BoardPlan p = PlanOf(t);
            if (p != null && (p.Why == BoardWhy.PublicOther || (p.Ok && !p.PublicS && p.O.Value > p.S.Value)))
            {
                // the listed firm must run the joint company; with neither listed the larger runs it until the player says otherwise
                t.PlaceS = pb.Place;
                t.PlaceO = pa.Place;
                p = PlanOf(t);
            }
            if (p == null || !p.Ok)
            {
                TellWhy(BoardRules.PlanWhy(p), 0);
                return false;
            }
            f.NextId++;
            f.Talks = t;
            string names = HoldingText.T("reallife_hold_merge_names", "a", EntityName(a), "b", EntityName(b));
            f.Add(LogKind.TalksOpened, day, names, p.S.Value + p.O.Value);
            HoldingGame.Tell(NotificationType.Info, "reallife_board_note_opened", HoldingGame.Data("a", FirmWords(p.S), "b", FirmWords(p.O), "days", Num(HoldingCatalogue.TalksLastDays),
                "most", Num(HoldingCatalogue.TalksSittingsMost)), () => Open(TabBoards));
            if (Verbose)
            {
                Logger?.Info("Holding check (talks opened): " + names + ", " + FirmWords(p.S) + " runs it, " + p.Groups.Count + " body(ies) of owners, ratio " + p.RatioMille + " per 1000: PASS");
            }
            Changed();
            return true;
        }

        // Days two companies still rest from talks that ended.
        private int TalksRestLeft(int a, int b, int day)
        {
            HoldingEntity ea = _file != null ? _file.Entity(a) : null, eb = _file != null ? _file.Entity(b) : null;
            return Math.Max(0, Math.Max(ea != null ? ea.TalksRest - day : 0, eb != null ? eb.TalksRest - day : 0));
        }

        /// <summary>The days two companies still rest before their boards may talk: the longer of either's rest from a merger or a demerger and of either's rest from talks.</summary>
        internal int PairRest(int a, int b, int day)
        {
            return Math.Max(Math.Max(HoldingRules.RestLeft(_file, a, day), HoldingRules.RestLeft(_file, b, day)), TalksRestLeft(a, b, day));
        }

        private void TellWhy(BoardWhy why, int rest)
        {
            TellWhyKey(BoardView.WhyKey(why), rest);
        }

        // A reason by its key, with the figures its sentence may name: the days left, the size a company may reach and the pool's days.
        private void TellWhyKey(string key, int days)
        {
            HoldingGame.Tell(NotificationType.Warning, key, HoldingGame.Data("days", Num(days), "most", Num(HoldingCatalogue.EntityMost), "pool", Num(HoldingCatalogue.MergePooledDays)),
                () => Open(TabBoards));
        }

        // The days a reason of standing talks names: of the shareholders' notice for the vote's own reason, else of the two companies' rest.
        private int WhyDays(BoardTalks t, string key, int day)
        {
            return t == null ? 0 : key == "reallife_board_vote_why_notice" ? Math.Max(0, t.VoteDay - day) : PairRest(t.A, t.B, day);
        }

        // A test that did not start, for a reason whose sentence may name the rules' figures: written to the log as every test's refusal is, and told with them.
        private void TestWhy(string test, string key, int days)
        {
            Logger?.Info(test + " test: not started (" + key + ").");
            TellWhyKey(key, days);
        }

        // The talks whose terms a button may change now: they stand, the boards have not agreed yet, and the game is the player's own.
        private BoardTalks TalksToChange()
        {
            BoardTalks t = _running && _file != null && Save != null ? _file.Talks : null;
            if (t == null)
            {
                return null;
            }
            if (HoldingGame.InSession)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_session", null);
                return null;
            }
            if (t.State != TalksState.Open)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_board_why_agreed", null);
                return null;
            }
            return t;
        }

        /// <summary>
        /// Changes a term of the talks: 0 the exchange's premium a step up (round to the least after the most), 1 the cash part a step up (round to none), 2 the seat for the joining
        /// firm's largest venture holder, 3 who runs the joint company, 4 a hard or a gentle integration of the staff, 5 two product lines in one market. Says why in a notice when it cannot.
        /// </summary>
        public bool ChangeTerm(int term)
        {
            BoardTalks t = TalksToChange();
            if (t == null)
            {
                return false;
            }
            int premium = t.PremiumBp, cash = t.CashBp, staff = t.Staff, lines = t.Lines;
            bool seat = t.Seat;
            string s = t.PlaceS, o = t.PlaceO;
            switch (term)
            {
                case 0:
                    t.PremiumBp = BoardRules.NextPremium(t.PremiumBp);
                    break;
                case 1:
                    t.CashBp = BoardRules.NextCash(t.CashBp);
                    break;
                case 2:
                    t.Seat = !t.Seat;
                    break;
                case 3:
                    t.PlaceS = o;
                    t.PlaceO = s;
                    break;
                case 4:
                    t.Staff = t.Staff == 1 ? 0 : 1;
                    break;
                case 5:
                    t.Lines = t.Lines == 1 ? 0 : 1;
                    break;
                default:
                    return false;
            }
            BoardPlan p = PlanOf(t);
            if (p == null || !p.Ok)
            {
                // the terms as they were: a change the cap tables cannot carry is not kept
                t.PremiumBp = premium;
                t.CashBp = cash;
                t.Seat = seat;
                t.Staff = staff;
                t.Lines = lines;
                t.PlaceS = s;
                t.PlaceO = o;
                TellWhy(BoardRules.PlanWhy(p), 0);
                return false;
            }
            Changed();
            return true;
        }

        /// <summary>Buys a fairness opinion for the talks: the fee is paid at the HQ and the opinion stands for its days. False, with a notice, when it cannot be bought.</summary>
        public bool BuyOpinion()
        {
            BoardTalks t = _running && _file != null && Save != null ? _file.Talks : null;
            if (t == null)
            {
                return false;
            }
            if (HoldingGame.InSession)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_session", null);
                return false;
            }
            int day = Save.Day;
            if (t.Opinion > 0 && day <= t.Opinion + HoldingCatalogue.OpinionDays)
            {
                HoldingGame.Tell(NotificationType.Info, "reallife_board_note_opinion_stands", HoldingGame.Data("days", Num(t.Opinion + HoldingCatalogue.OpinionDays - day)));
                return false;
            }
            BoardPlan p = PlanOf(t);
            if (p == null || !p.Ok)
            {
                TellWhy(BoardRules.PlanWhy(p), 0);
                return false;
            }
            string names = FirmWords(p.S) + " + " + FirmWords(p.O);
            if (!HoldingGame.Take(p.OpinionFee, HoldingGame.OpinionKey, names, _file.HqPlace, false))
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_board_why_opinion_cash", HoldingGame.Data("fee", HoldingGame.Money(p.OpinionFee)));
                return false;
            }
            t.Opinion = day;
            bool fair = BoardRules.Backed(t.Opinion, t.PremiumBp, day);
            HoldingGame.Tell(NotificationType.Info, fair ? "reallife_board_note_opinion_fair" : "reallife_board_note_opinion_unfair",
                HoldingGame.Data("fee", HoldingGame.Money(p.OpinionFee), "days", Num(HoldingCatalogue.OpinionDays), "band", HoldingView.Percent(HoldingCatalogue.FairBandBp / 10),
                    "premium", HoldingView.Signed(t.PremiumBp)), () => Open(TabBoards));
            Changed();
            return true;
        }

        /// <summary>The player walks away from the talks: both companies rest, and the log says so.</summary>
        public bool WalkAway()
        {
            BoardTalks t = _running && _file != null && Save != null ? _file.Talks : null;
            if (t == null)
            {
                return false;
            }
            if (HoldingGame.InSession)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_session", null);
                return false;
            }
            string names = TalksNames(t);
            EndTalks(t, Save.Day, HoldingCatalogue.TalksRestWalkedDays, LogKind.TalksEnded, 0, 0);
            HoldingGame.Tell(NotificationType.Info, "reallife_board_note_walked", HoldingGame.Data("name", names, "days", Num(HoldingCatalogue.TalksRestWalkedDays)), () => Open(TabBoards));
            Changed();
            return true;
        }

        private string TalksNames(BoardTalks t) => HoldingText.T("reallife_hold_merge_names", "a", EntityName(t.A), "b", EntityName(t.B));

        // The talks are over without a merger: the companies that are still there rest, the log keeps who said no and what weighed with them.
        private void EndTalks(BoardTalks t, int day, int rest, LogKind kind, long a, long b)
        {
            HoldingFile f = _file;
            string names = TalksNames(t);
            HoldingEntity ea = f.Entity(t.A), eb = f.Entity(t.B);
            if (ea != null)
            {
                ea.TalksRest = Math.Max(ea.TalksRest, day + rest);
            }
            if (eb != null)
            {
                eb.TalksRest = Math.Max(eb.TalksRest, day + rest);
            }
            f.Add(kind, day, names, a, b);
            f.Talks = null;
        }

        // ------------------------------------------------------------------------------------------------- the sitting at the desk

        /// <summary>Why the boards cannot sit at a desk now: a text key with no placeholder, or null when they can. Cheap: it reads the talks alone, never the firms.</summary>
        internal string TalksBlocked(string place)
        {
            if (!_running || _file == null || !_file.Signed || Save == null || _file.Talks == null)
            {
                return "reallife_board_desk_why_none";
            }
            HoldingFile f = _file;
            BoardTalks t = f.Talks;
            if (HoldingGame.InSession)
            {
                return "reallife_hold_desk_board_why_session";
            }
            if (f.State != GroupState.Seated || !string.Equals(place, f.HqPlace, StringComparison.Ordinal))
            {
                return "reallife_board_desk_why_seat";
            }
            if (!TalksOn)
            {
                return "reallife_board_desk_why_off";
            }
            if (t.State == TalksState.Notice)
            {
                return "reallife_board_desk_why_notice";
            }
            return Save.Day < t.Next ? "reallife_board_desk_why_wait" : null;
        }

        // The talks' terms as an answer at the sitting would leave them: the exchange a step sweeter, or a step more of cash, never past the most.
        private static void Answer(BoardTalks t, int answer)
        {
            if (answer == AnswerSweeten)
            {
                t.PremiumBp = Math.Min(HoldingCatalogue.PremiumMostBp, t.PremiumBp + HoldingCatalogue.PremiumStepBp);
            }
            else if (answer == AnswerCash)
            {
                t.CashBp = Math.Min(HoldingCatalogue.CashMostBp, t.CashBp + HoldingCatalogue.CashStepBp);
            }
        }

        // The plan and every owner's answer at the terms an answer would leave, without keeping the answer. Null when the plan cannot be read.
        private BoardPlan Weigh(BoardTalks t, int answer, int emphasis, int day, List<BoardVerdict> into, out int overall)
        {
            int premium = t.PremiumBp, cash = t.CashBp;
            Answer(t, answer);
            BoardPlan p = PlanOf(t);
            overall = 0;
            if (p != null && p.Ok)
            {
                BoardRules.Verdicts(p, t, emphasis, day, into);
                overall = BoardRules.Overall(into, false);
            }
            t.PremiumBp = premium;
            t.CashBp = cash;
            return p;
        }

        /// <summary>
        /// Why the sitting cannot begin with the answer chosen, said before any time is spent (a key with no placeholder), or null: the terms must be ones the cap tables can carry,
        /// the group's own rules must allow the merger today, and the cash must cover the fee and the cash part, which are paid the moment the boards agree.
        /// </summary>
        internal string TalksEarly(int answer)
        {
            BoardTalks t = _running && _file != null && Save != null ? _file.Talks : null;
            if (t == null)
            {
                return "reallife_board_desk_why_none";
            }
            int premium = t.PremiumBp, cash = t.CashBp;
            Answer(t, answer);
            BoardPlan after = PlanOf(t);
            BoardWhy why = TalksNow(t, after, Save.Day);
            t.PremiumBp = premium;
            t.CashBp = cash;
            if (why != BoardWhy.Ok)
            {
                return "reallife_board_desk_why_plan";
            }
            return HoldingGame.Cash < after.Fee + after.Cash ? "reallife_board_desk_why_cash" : null;
        }

        /// <summary>
        /// The desk's own words for the talks' pages. The first page (step -1): the terms, the chance that all who must agree do, and what the hardest of them say. The answer's step:
        /// before each answer, the chance it would leave. The case's step: before each case, the chance with it made. Empty when no talks stand.
        /// </summary>
        internal string[] TalksLines(int step, int[] choices)
        {
            BoardTalks t = _running && _file != null && Save != null ? _file.Talks : null;
            if (t == null || t.State != TalksState.Open)
            {
                return null;
            }
            int day = Save.Day;
            if (step < 0)
            {
                BoardPlan p = Weigh(t, AnswerHold, BoardRules.EmphasisNone, day, _verdicts, out int overall);
                if (p == null || !p.Ok)
                {
                    return new[] { BoardView.WhyWord(BoardRules.PlanWhy(p), 0, HoldingText.Words) };
                }
                var lines = new List<string>(5)
                {
                    HoldingText.T("reallife_board_desk_line_terms", "a", FirmWords(p.S), "b", FirmWords(p.O), "ratio", Num(p.RatioMille), "premium", HoldingView.Signed(t.PremiumBp),
                        "cash", HoldingGame.Money(p.Cash)),
                    HoldingText.T("reallife_board_desk_line_chance", "chance", HoldingView.Percent(overall), "n", Num(t.Sittings + 1), "most", Num(HoldingCatalogue.TalksSittingsMost))
                };
                Hardest(p, _verdicts, lines, 2);
                return lines.ToArray();
            }
            var own = new string[3];
            for (int i = 0; i < own.Length; i++)
            {
                int answer = step == 0 ? i : choices != null && choices.Length > 0 ? choices[0] : AnswerHold;
                int emphasis = step == 0 ? BoardRules.EmphasisNone : i + 1;
                BoardPlan p = Weigh(t, answer, emphasis, day, _verdicts, out int overall);
                if (p == null || !p.Ok)
                {
                    continue;
                }
                bool same = step == 0 && ((i == AnswerSweeten && t.PremiumBp >= HoldingCatalogue.PremiumMostBp) || (i == AnswerCash && t.CashBp >= HoldingCatalogue.CashMostBp));
                own[i] = HoldingText.T(same ? "reallife_board_desk_line_most" : "reallife_board_desk_line_option", "chance", HoldingView.Percent(overall), "cash", HoldingGame.Money(p.Cash));
            }
            return own;
        }

        // The bodies whose say is needed and that are least likely to agree, each with what it says: at most so many lines.
        private void Hardest(BoardPlan p, List<BoardVerdict> verdicts, List<string> into, int most)
        {
            int last = -1;
            for (int n = 0; n < most; n++)
            {
                int best = -1;
                for (int i = 0; i < verdicts.Count; i++)
                {
                    BoardVerdict v = verdicts[i];
                    bool after = last < 0 || v.Chance > verdicts[last].Chance || (v.Chance == verdicts[last].Chance && i > last);
                    if (v.Required && after && (best < 0 || v.Chance < verdicts[best].Chance))
                    {
                        best = i;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                last = best;
                into.Add(BoardView.OwnerSays(OwnerOf(p, verdicts[best]), HoldingText.Words));
            }
            if (last < 0)
            {
                into.Add(HoldingText.T("reallife_board_desk_line_nobody"));
            }
        }

        // One body of owners as the pages show it, from the plan's figures and its answer.
        private static BoardOwnerFacts OwnerOf(BoardPlan p, BoardVerdict v)
        {
            BoardGroup g = null;
            for (int i = 0; i < p.Groups.Count; i++)
            {
                g = p.Groups[i].Key == v.Key && p.Groups[i].Kind == v.Kind ? p.Groups[i] : g;
            }
            return new BoardOwnerFacts
            {
                Name = g != null ? g.Name : string.Empty, Kind = v.Kind, Who = v.Who, Pull = g != null ? g.Pull : 0, Chance = v.Chance, Lean = v.Lean, Want = v.Want, Against = v.Against,
                ScoreWant = v.ScoreWant,
                ScoreAgainst = v.ScoreAgainst, Required = v.Required, Votes = v.Votes, ValueBefore = g != null ? g.ValueBefore : 0, ValueAfter = g != null ? g.ValueAfter : 0,
                CashIn = g != null ? g.CashIn : 0, ShareBeforeMille = g != null ? g.ShareBeforeMille : 0, ShareAfterMille = g != null ? g.ShareAfterMille : 0, Seats = g != null ? g.Seats : 0,
                SeatsAfter = g != null ? g.SeatsAfter : 0
            };
        }

        /// <summary>
        /// The boards sit: the answer is kept in the terms, every body whose say is needed rolls its chance once for this sitting, and the result is told. All agree: a firm whose
        /// shares trade gives its shareholders notice of a vote, any other is merged on the spot. Else the body that held it up is named with what weighed with it; after the last
        /// sitting the talks are over and both companies rest. False, with the reason's key, when the sitting could not be held: nothing is changed then.
        /// </summary>
        internal bool TalksSit(string place, int answer, int emphasis, out string key, out string[] pairs, out bool bad)
        {
            pairs = new string[0];
            bad = false;
            key = TalksBlocked(place) ?? TalksEarly(answer);
            if (key != null)
            {
                return false;
            }
            HoldingFile f = _file;
            BoardTalks t = f.Talks;
            int day = Save.Day, premium = t.PremiumBp, cash = t.CashBp;
            Answer(t, answer);
            BoardPlan p = PlanOf(t);
            BoardRules.Verdicts(p, t, emphasis, day, _verdicts);
            int overall = BoardRules.Overall(_verdicts, false);
            SittingOutcome o = BoardRules.Sit(_verdicts, f.Seed, t.Id, t.Sittings + 1, out bool staffNo);
            string a = FirmWords(p.S), b = FirmWords(p.O);
            if (o.Agreed && !p.PublicS)
            {
                if (!MakeMerger(t, p, staffNo, day, out key, out pairs))
                {
                    t.PremiumBp = premium;   // the sitting did not count: the same boards give the same answer when it can be held
                    t.CashBp = cash;
                    return false;
                }
                return true;
            }
            t.Sittings++;
            t.LastDay = day;
            if (o.Agreed)
            {
                t.State = TalksState.Notice;
                t.VoteDay = day + HoldingCatalogue.TalksNoticeDays;
                t.Expires = Math.Max(t.Expires, t.VoteDay + HoldingCatalogue.TalksNoticeDays);
                t.Last = SittingResult.Agreed;
                t.LastKind = staffNo ? 1 : 0;   // the staff's answer is kept for the day of the merger
                key = "reallife_board_sit_notice";
                pairs = new[] { "a", a, "b", b, "days", Num(HoldingCatalogue.TalksNoticeDays), "day", HoldingText.Day(t.VoteDay), "chance",
                    HoldingView.Percent(BoardRules.VoteChance(p, t, day, _verdicts)) };
                Sat(t, p, o, overall, true);
                Changed();
                return true;
            }
            bad = true;
            string who = BoardView.OwnerName(o.Kind, GroupName(p, o.Kind, o.Who), HoldingText.Words), want = HoldingText.T(BoardView.SayKey(o.Want, false));
            string act = HoldingText.T(BoardView.ActKey(o.Want, PullOf(p, o.Kind, o.Who)));
            if (t.Sittings >= HoldingCatalogue.TalksSittingsMost)
            {
                EndTalks(t, day, HoldingCatalogue.TalksRestFailedDays, LogKind.TalksRefused, BoardRules.Key(o.Kind, o.Who), o.Want);
                key = "reallife_board_sit_refused";
                pairs = new[] { "a", a, "b", b, "who", who, "want", want, "act", act, "days", Num(HoldingCatalogue.TalksRestFailedDays) };
            }
            else
            {
                t.Last = SittingResult.Adjourned;
                t.LastKind = o.Kind;
                t.LastWho = o.Who;
                t.LastWant = o.Want;
                t.Next = day + HoldingCatalogue.TalksGapDays;
                key = "reallife_board_sit_adjourned";
                pairs = new[] { "who", who, "want", want, "act", act, "days", Num(HoldingCatalogue.TalksGapDays), "left", Num(HoldingCatalogue.TalksSittingsMost - t.Sittings) };
            }
            Sat(t, p, o, overall, false);
            Changed();
            return true;
        }

        private static string GroupName(BoardPlan p, int kind, int who)
        {
            for (int i = 0; p != null && i < p.Groups.Count; i++)
            {
                if (p.Groups[i].Kind == kind && p.Groups[i].Who == who)
                {
                    return p.Groups[i].Name;
                }
            }
            return string.Empty;
        }

        // Which way the exchange serves a body of owners (BoardGroup.Pull); the joining firm's way when it is not found.
        private static int PullOf(BoardPlan p, int kind, int who)
        {
            for (int i = 0; p != null && i < p.Groups.Count; i++)
            {
                if (p.Groups[i].Kind == kind && p.Groups[i].Who == who)
                {
                    return p.Groups[i].Pull;
                }
            }
            return 2;
        }

        private void Sat(BoardTalks t, BoardPlan p, SittingOutcome o, int overall, bool agreed)
        {
            if (Verbose)
            {
                Logger?.Info("Holding check (boards' sitting " + t.Sittings + " of talks " + t.Id + "): " + o.Votes + " of " + o.Needed + " bodies whose say is needed agreed at a chance of " + overall
                             + " thousandths for all, premium " + t.PremiumBp + " bp, cash part " + t.CashBp + " bp; " + (agreed ? "agreed" : "held up by kind " + o.Kind + " over want " + o.Want)
                             + "; the same seed, talks and sitting give the same answer again: PASS");
            }
        }

        // ------------------------------------------------------------------------------------------------- the shareholders' vote

        /// <summary>True while the shareholders' meeting of the talks' listed firm is held at the Exchange House's desk and not from the app's page.</summary>
        internal static bool VoteAtHouse => PaperDesk.AtDesk;

        /// <summary>Why the shareholders cannot vote now: a text key, or null when the meeting can be held.</summary>
        internal string VoteBlocked()
        {
            BoardTalks t = _running && _file != null && Save != null ? _file.Talks : null;
            if (t == null || t.State != TalksState.Notice)
            {
                return "reallife_board_vote_why_none";
            }
            if (HoldingGame.InSession)
            {
                return "reallife_hold_why_session";
            }
            if (Save.Day < t.VoteDay)
            {
                return "reallife_board_vote_why_notice";
            }
            BoardPlan p = PlanOf(t);
            BoardWhy why = TalksNow(t, p, Save.Day);
            if (why != BoardWhy.Ok)
            {
                return BoardView.WhyKey(why);
            }
            return HoldingGame.Cash < p.Fee + p.Cash ? "reallife_board_desk_why_cash" : null;
        }

        /// <summary>
        /// The shareholders' meeting: the public's one roll for these talks. Passed: the merger is made. Lost: the talks are over and both companies rest. The result is told in a
        /// notice; false when the meeting could not be held, with the reason told.
        /// </summary>
        public bool HoldVote()
        {
            string blocked = VoteBlocked();
            if (blocked != null)
            {
                TellWhyKey(blocked, _file != null && Save != null ? WhyDays(_file.Talks, blocked, Save.Day) : 0);
                return false;
            }
            HoldingFile f = _file;
            BoardTalks t = f.Talks;
            int day = Save.Day;
            BoardPlan p = PlanOf(t);
            BoardRules.Verdicts(p, t, BoardRules.EmphasisNone, day, _verdicts);
            bool passed = BoardRules.Vote(_verdicts, f.Seed, t.Id, out int chance);
            string a = FirmWords(p.S), b = FirmWords(p.O);
            if (Verbose)
            {
                Logger?.Info("Holding check (shareholders' vote of talks " + t.Id + "): the public's chance " + chance + " thousandths, " + (passed ? "passed" : "lost") + ": PASS");
            }
            if (!passed)
            {
                BoardVerdict pub = default(BoardVerdict);
                for (int i = 0; i < _verdicts.Count; i++)
                {
                    pub = _verdicts[i].Votes ? _verdicts[i] : pub;
                }
                int against = pub.Unmet ? pub.Against : -1;   // no want of theirs weighs against the terms: they did too little for the shareholders
                EndTalks(t, day, HoldingCatalogue.TalksRestFailedDays, LogKind.TalksRefused, BoardRules.Key(BoardRules.KindPublic, 0), against);
                HoldingGame.Tell(NotificationType.Warning, "reallife_board_vote_lost", HoldingGame.Data("a", a, "b", b, "chance", HoldingView.Percent(chance),
                    "want", HoldingText.T(BoardView.SayKey(against, false)), "act", HoldingText.T(BoardView.ActKey(against, PullOf(p, BoardRules.KindPublic, 0), true)),
                    "days", Num(HoldingCatalogue.TalksRestFailedDays)), () => Open(TabBoards));
                Changed();
                return true;
            }
            if (!MakeMerger(t, p, t.LastKind == 1, day, out string key, out string[] pairs))
            {
                HoldingGame.Tell(NotificationType.Warning, key, HoldingGame.Data(pairs), () => Open(TabBoards));
                return false;
            }
            HoldingGame.Tell(NotificationType.Success, key, HoldingGame.Data(pairs), () => Open(TabCompanies));
            return true;
        }

        /// <summary>
        /// The shareholders' meeting as a paper of the Exchange House's desk (Wiring/Wiring.ExchangeLinks): no page while no vote is called; a line to read while the notice
        /// runs; from the vote day a line with its button, greyed with the reason while the meeting cannot be held. Asked when the desk opens, never per frame.
        /// </summary>
        internal bool VotePaper(int page, List<PaperOffer> into)
        {
            BoardTalks t = _running && !_broken && _file != null && Save != null ? _file.Talks : null;
            if (page != 0 || t == null || t.State != TalksState.Notice || !TalksOn)
            {
                return false;
            }
            int day = Save.Day;
            BoardPlan p = PlanOf(t);
            string name = HoldingText.T("reallife_board_paper_name", "a", p != null ? FirmWords(p.S) : EntityName(t.A), "b", p != null ? FirmWords(p.O) : EntityName(t.B));
            if (day < t.VoteDay)
            {
                into.Add(new PaperOffer { Note = true, Name = name, Detail = HoldingText.T("reallife_board_paper_wait", "days", Num(t.VoteDay - day), "day", HoldingText.Day(t.VoteDay)) });
                return true;
            }
            int chance = p != null && p.Ok ? BoardRules.VoteChance(p, t, day, _verdicts) : 0;
            string blocked = VoteBlocked();
            into.Add(new PaperOffer
            {
                Id = 0, Name = name,
                Detail = HoldingText.T("reallife_board_paper_detail", "chance", HoldingView.Percent(chance), "fee", HoldingGame.Money(p != null ? p.Fee : 0), "cash",
                    HoldingGame.Money(p != null ? p.Cash : 0), "days", Num(Math.Max(0, t.Expires - day))),
                Figure = HoldingView.Percent(chance) + "%", Enabled = blocked == null, ButtonKey = "reallife_board_paper_button",
                Why = blocked == null ? string.Empty : HoldingText.T(blocked, "days", Num(WhyDays(t, blocked, day)), "most", Num(HoldingCatalogue.EntityMost),
                    "pool", Num(HoldingCatalogue.MergePooledDays))
            });
            return true;
        }

        /// <summary>The paper's button at the Exchange House's desk: the question, the meeting, and the desk shown again whatever the answer.</summary>
        internal void VoteSign(Action again)
        {
            BoardFacts b = FactsOfBoards();
            if (b == null || !b.Stand)
            {
                again?.Invoke();
                return;
            }
            BoardActions.AskVote(this, b, again);
        }

        /// <summary>True while the boards of the firm at a place have agreed a merger its shareholders vote on next, for the tech sector: no round of it is raised meanwhile.</summary>
        public static bool AgreedAt(string place)
        {
            HoldingDirector d = Instance;
            return d != null && ActsFor(d) && TalksOn && d._file != null && BoardRules.Agreed(d._file.Talks, place);
        }

        // ------------------------------------------------------------------------------------------------- the merger

        // The boards (and the shareholders) said yes: the tech sector makes one cap table and takes the cash part, then the group's fee is paid and the two companies become one
        // by the group's own rule, with the clash, the integration and the staff's mood. False, with the reason's key, when it could not be made: nothing is changed then.
        private bool MakeMerger(BoardTalks t, BoardPlan p, bool staffNo, int day, out string key, out string[] pairs)
        {
            HoldingFile f = _file;
            pairs = new string[0];
            int run = EntityAt(t.PlaceS, t.A), join = EntityAt(t.PlaceO, t.B);
            if (run == join || f.Entity(run) == null || f.Entity(join) == null)
            {
                key = "reallife_board_why_gone";
                return false;
            }
            if (HoldingGame.Cash < p.Fee + p.Cash)
            {
                key = "reallife_board_why_cash";
                return false;
            }
            string nameRun = EntityName(run), nameJoin = EntityName(join), a = FirmWords(p.S), b = FirmWords(p.O);
            var places = new List<string>(8);
            for (int i = 0; i < f.Subs.Count; i++)
            {
                if (f.Subs[i].Entity == run || f.Subs[i].Entity == join)
                {
                    places.Add(f.Subs[i].Place);
                }
            }
            BoardMade made;
            try
            {
                made = HoldingBridges.BoardMerge != null ? HoldingBridges.BoardMerge(t) : null;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                made = null;
            }
            if (made == null || !made.Ok)
            {
                key = made != null && !string.IsNullOrEmpty(made.Why) ? made.Why : "reallife_board_why_gone";
                return false;
            }
            long fee = p.Fee;
            HoldingGame.Take(fee, HoldingGame.MergeKey, nameRun + " + " + nameJoin, f.HqPlace, true);   // the cap tables are one already: the fee is owed whatever the cash says now
            MergeDone done = HoldingRules.Merge(f, run, join, day, false, HoldingRules.IntegrationDaily(p.Integration));
            f.Entity(run).Joined = true;   // two firms of it share one cap table: kept with the company, for when the tech sector cannot be asked
            int points = done.Points + (t.Staff == 1 ? HoldingCatalogue.TrimMood : 0) + (staffNo ? HoldingCatalogue.StaffNoMood : 0);
            int staff = Lift(places, -points, out int shops);
            if (points > 0 && staff > 0)
            {
                HoldingGame.Tell(NotificationType.Warning, "reallife_board_note_mood", HoldingGame.Data("a", a, "b", b, "staff", Num(staff), "shops", Num(shops), "points", Num(points)),
                    () => Open(TabCompanies));
            }
            if (made.Lines > 0)
            {
                HoldingGame.Tell(NotificationType.Info, "reallife_board_note_folded", HoldingGame.Data("a", a, "b", b, "lines", Num(made.Lines), "moved", Num(made.Moved)), () => Open(TabCompanies));
            }
            f.Add(LogKind.TalksMerged, day, nameRun + " + " + nameJoin, fee + made.Cash, made.PlayerAfter);
            f.Talks = null;
            key = made.ControlLost ? "reallife_board_note_merged_lost" : "reallife_board_note_merged";
            pairs = new[]
            {
                "a", a, "b", b, "paid", HoldingGame.Money(fee + made.Cash), "share", HoldingView.Percent(made.PlayerAfter), "daily", HoldingGame.Money(done.Daily),
                "days", Num(HoldingCatalogue.IntegrationDays)
            };
            if (Verbose)
            {
                Logger?.Info("Holding check (boards' merger): " + nameRun + " + " + nameJoin + " on day " + day + ", fee " + fee + ", cash part " + made.Cash + ", the player holds " + made.PlayerAfter
                             + " thousandths" + (made.ControlLost ? " (control lost)" : string.Empty) + ", " + done.Members + " business(es) in one company, " + made.Lines
                             + " product line(s) folded with " + made.Moved + " customer(s), the two firms' accounts together " + made.Accounts + ": PASS");
            }
            Changed();
            return true;
        }

        // ------------------------------------------------------------------------------------------------- the day

        // Queued by the day event while talks stand, and played in a later frame (Core/DaySpread): midnight does none of it.
        private void TalksQueue()
        {
            if (_file == null || _file.Talks == null || HoldingGame.InSession)
            {
                return;
            }
            DaySpread.Shared.Add(this, "Holding: the boards' talks", _talksStep ?? (_talksStep = TalksDay), Time.frameCount, HotTalks);
        }

        // The talks' day: a company or a firm of theirs gone, the proposal lapsed, the day the boards may sit again, the day the shareholders may vote.
        private bool TalksDay()
        {
            using var hotSpot = HotSpots.Time(HotTalks);
            try
            {
                HoldingFile f = _file;
                BoardTalks t = f != null ? f.Talks : null;
                if (!_running || _broken || t == null || Save == null || HoldingGame.InSession)
                {
                    return true;
                }
                int day = Save.Day, before = _talksDay;
                _talksDay = day;
                string names = TalksNames(t);
                if (f.Entity(t.A) == null || f.Entity(t.B) == null || f.Sub(t.PlaceS) == null || f.Sub(t.PlaceO) == null)
                {
                    EndTalks(t, day, 0, LogKind.TalksEnded, 1, 0);
                    HoldingGame.Tell(NotificationType.Warning, "reallife_board_note_gone", HoldingGame.Data("name", names), () => Open(TabBoards));
                }
                else if (day > t.Expires)
                {
                    EndTalks(t, day, HoldingCatalogue.TalksRestWalkedDays, LogKind.TalksEnded, 2, 0);
                    HoldingGame.Tell(NotificationType.Warning, "reallife_board_note_lapsed", HoldingGame.Data("name", names, "days", Num(HoldingCatalogue.TalksRestWalkedDays)), () => Open(TabBoards));
                }
                else if (t.State == TalksState.Notice && day >= t.VoteDay && (before < 0 ? day == t.VoteDay : before < t.VoteDay))
                {
                    HoldingGame.Tell(NotificationType.Info, VoteAtHouse ? "reallife_board_note_vote_house" : "reallife_board_note_vote_app",
                        HoldingGame.Data("name", names, "address", PaperDesk.Where != null ? PaperDesk.Where() ?? string.Empty : string.Empty, "days", Num(Math.Max(0, t.Expires - day))),
                        () => Open(TabBoards));
                }
                else if (t.State == TalksState.Open && t.Sittings > 0 && day >= t.Next && (before < 0 ? day == t.Next : before < t.Next) && HoldingGame.DesksOn)
                {
                    HoldingGame.Tell(NotificationType.Info, "reallife_board_note_sit_again", HoldingGame.Data("name", names, "hq", HqNameOf(f.HqPlace),
                        "left", Num(HoldingCatalogue.TalksSittingsMost - t.Sittings)), () => Open(TabBoards));
                }
                Changed();
            }
            catch (Exception e)
            {
                Fault("the boards' talks", e);
            }
            return true;
        }

        // True on a day the player can do something for the talks: sit with the boards, or hold the shareholders' meeting.
        private bool TalksWait(int day)
        {
            BoardTalks t = _file != null ? _file.Talks : null;
            if (t == null || !TalksOn || HoldingGame.InSession)
            {
                return false;
            }
            return t.State == TalksState.Notice ? day >= t.VoteDay : day >= t.Next && HoldingGame.DesksOn && _file.Seated;
        }

        // The Planner's row for the talks: the next thing to do for them and by when.
        private void TalksAlert(int day)
        {
            BoardTalks t = _file != null ? _file.Talks : null;
            if (t == null || !TalksOn)
            {
                return;
            }
            string names = TalksNames(t);
            bool vote = t.State == TalksState.Notice;
            _alerts.Add(new HoldingAlert
            {
                A = 6, B = 0, Day = Math.Max(day, vote ? t.VoteDay : t.Next), Title = HoldingText.T(vote ? "reallife_board_plan_vote_title" : "reallife_board_plan_sit_title"),
                What = HoldingText.T(vote ? (VoteAtHouse ? "reallife_board_plan_vote_house" : "reallife_board_plan_vote_app") : "reallife_board_plan_sit_what", "name", names,
                    "hq", HqNameOf(_file.HqPlace)),
                IfMissed = HoldingText.T("reallife_board_plan_missed", "days", Num(Math.Max(0, t.Expires - day)), "rest", Num(HoldingCatalogue.TalksRestWalkedDays))
            });
        }

        // ------------------------------------------------------------------------------------------------- the page's facts

        private readonly HoldingFacts _boardScratch = new HoldingFacts();
        private readonly List<BoardFirmPick> _picks = new List<BoardFirmPick>(8);

        /// <summary>The Boards page's facts alone, for a button's question: null while the feature does not run.</summary>
        internal BoardFacts FactsOfBoards()
        {
            if (!_running || _broken || Save == null || _file == null)
            {
                return null;
            }
            BuildBoards(_boardScratch, Save.Day);
            return _boardScratch.Boards;
        }

        /// <summary>Fills the Boards page's facts: the talks that stand with the plan at their terms and every owner's answer, or the pairs of companies that could talk.</summary>
        private void BuildBoards(HoldingFacts f, int day)
        {
            BoardFacts b = f.Boards;
            b.Clear();
            HoldingFile g = _file;
            b.Day = day;
            b.Options = TalksOn ? 1 : 0;
            b.Desks = HoldingGame.DesksOn;
            b.Run = TalksOn && HoldingBridges.BoardPick != null && HoldingBridges.BoardPlanner != null && HoldingBridges.BoardMerge != null;
            if (g == null || !g.Signed)
            {
                return;
            }
            BoardTalks t = g.Talks;
            if (t == null)
            {
                int n = b.Run && g.Seated ? g.Concerns.Count : 0;
                _picks.Clear();
                for (int i = 0; i < n; i++)
                {
                    _picks.Add(PickOf(g.Concerns[i].Id));   // each company's firms are read once, not once a pair
                }
                bool session = HoldingGame.InSession;
                for (int i = 0; i < n; i++)
                {
                    for (int j = i + 1; j < n; j++)
                    {
                        int x = g.Concerns[i].Id, y = g.Concerns[j].Id;
                        if (_picks[i].Capped + _picks[j].Capped == 0)
                        {
                            continue;   // no firm of theirs has outside owners: the plain merger is theirs, on the Companies page
                        }
                        BoardWhy why = BoardRules.Eligible(g, x, y, day, session, _picks[i].Firms, _picks[i].Capped, _picks[j].Firms, _picks[j].Capped);
                        b.Pairs.Add(new BoardPairFacts
                        {
                            A = x, B = y, NameA = EntityName(x), NameB = EntityName(y), Why = why, Rest = PairRest(x, y, day)
                        });
                    }
                }
                return;
            }
            b.Stand = true;
            b.Talks = t;
            b.NameA = EntityName(t.A);
            b.NameB = EntityName(t.B);
            BoardPlan p = PlanOf(t);
            b.Plan = p;
            b.Why = TalksNow(t, p, day);
            b.Rest = PairRest(t.A, t.B, day);
            b.SittingsLeft = Math.Max(0, HoldingCatalogue.TalksSittingsMost - t.Sittings);
            b.NextIn = Math.Max(0, t.Next - day);
            b.ExpiresIn = Math.Max(0, t.Expires - day);
            b.VoteIn = t.State == TalksState.Notice ? Math.Max(0, t.VoteDay - day) : 0;
            b.Backed = BoardRules.Backed(t.Opinion, t.PremiumBp, day);
            b.Advised = t.Opinion > 0 && day <= t.Opinion + HoldingCatalogue.OpinionDays;
            b.AtHouse = VoteAtHouse;
            b.HouseWords = PaperDesk.Where != null ? PaperDesk.Where() ?? string.Empty : string.Empty;
            b.Blocked = t.State == TalksState.Open ? (!b.Desks ? "reallife_hold_why_desks" : TalksBlocked(g.HqPlace) ?? string.Empty) : string.Empty;
            if (p == null)
            {
                return;
            }
            b.RunName = FirmWords(p.S);
            b.JoinName = FirmWords(p.O);
            b.Fee = p.Fee;
            b.Cash = p.Cash;
            b.OpinionFee = p.OpinionFee;
            long under = HoldingRules.IntegrationRest(g, EntityAt(t.PlaceS, t.A), EntityAt(t.PlaceO, t.B), day);   // what the two still owe on mergers of before
            b.Integration = p.Integration + under;
            b.Daily = HoldingRules.IntegrationDaily(p.Integration) + HoldingRules.IntegrationDaily(under);
            if (!p.Ok)
            {
                return;
            }
            b.PublicToo = p.PublicS;
            b.CanSwap = !p.PublicS && t.State == TalksState.Open;
            BoardRules.Verdicts(p, t, BoardRules.EmphasisNone, day, _verdicts);
            b.Overall = BoardRules.Overall(_verdicts, false);
            b.ChanceVote = BoardRules.PublicChance(_verdicts);
            for (int i = 0; i < _verdicts.Count; i++)
            {
                b.Owners.Add(OwnerOf(p, _verdicts[i]));
            }
        }

        // ------------------------------------------------------------------------------------------------- the tests

        /// <summary>Opens the boards' talks between the first two companies that can hold them, their rests lifted, as the page's button does.</summary>
        public void TestTalksOpen()
        {
            if (!TestReady("Boards' talks"))
            {
                return;
            }
            TestGuard("boards' talks", () =>
            {
                if (_file == null || !_file.Seated || _file.Concerns.Count < 2)
                {
                    TestRefusals.TellKey(Logger, "Boards' talks", "reallife_hold_test_no_two");
                    return;
                }
                BeforeTest();
                int day = Save.Day;
                _file.Talks = null;
                BoardWhy last = BoardWhy.NoFirm;
                for (int i = 0; i < _file.Concerns.Count; i++)
                {
                    for (int j = i + 1; j < _file.Concerns.Count; j++)
                    {
                        HoldingEntity a = _file.Concerns[i], b = _file.Concerns[j];
                        TestLift(a, day);
                        TestLift(b, day);
                        BoardWhy why = TalksWhy(a.Id, b.Id, out _, out _);
                        last = why == BoardWhy.Ok || last == BoardWhy.NoFirm || last == BoardWhy.Plain ? why : last;
                        if (why == BoardWhy.Ok && OpenTalks(a.Id, b.Id))
                        {
                            TestDone(HoldingText.T("reallife_board_test_opened", "a", EntityName(a.Id), "b", EntityName(b.Id)), TabBoards);
                            return;
                        }
                    }
                }
                TestWhy("Boards' talks", BoardView.WhyKey(last), 0);   // every rest was lifted above
            });
        }

        // A company made ready for a test: in the pool long enough, rested.
        private void TestLift(HoldingEntity e, int day)
        {
            for (int i = 0; i < _file.Subs.Count; i++)
            {
                HoldingSub s = _file.Subs[i];
                if (s.Entity == e.Id)
                {
                    s.InPool = true;
                    s.Pending = -1;
                    s.PoolSince = Math.Min(s.PoolSince, day - HoldingCatalogue.MergePooledDays);
                }
            }
            e.LastMerge = 0;
            e.DemergeRest = 0;
            e.TalksRest = 0;
        }

        /// <summary>Holds a sitting of the boards now, without the desk and without its time: the terms held, no case made, the same seeded answer the desk would give.</summary>
        public void TestTalksSit()
        {
            if (!TestReady("Boards' sitting"))
            {
                return;
            }
            TestGuard("boards' sitting", () =>
            {
                BoardTalks t = _file != null ? _file.Talks : null;
                if (t == null || !_file.Seated)
                {
                    TestRefusals.TellKey(Logger, "Boards' sitting", "reallife_board_desk_why_none");
                    return;
                }
                BeforeTest();
                if (t.State == TalksState.Open)
                {
                    t.Next = Math.Min(t.Next, Save.Day);
                }
                if (TalksSit(_file.HqPlace, AnswerHold, BoardRules.EmphasisNone, out string key, out string[] pairs, out bool bad))
                {
                    HoldingGame.Tell(bad ? NotificationType.Warning : NotificationType.Success, key, HoldingGame.Data(pairs), () => Open(TabBoards));
                    TestDone(HoldingText.T("reallife_board_test_sat"), TabBoards);
                }
                else
                {
                    TestRefusals.TellKey(Logger, "Boards' sitting", key);
                }
            });
        }

        /// <summary>Brings the shareholders' vote forward to today and holds the meeting, as the Exchange House's desk does.</summary>
        public void TestTalksVote()
        {
            if (!TestReady("Shareholders' vote"))
            {
                return;
            }
            TestGuard("shareholders' vote", () =>
            {
                BoardTalks t = _file != null ? _file.Talks : null;
                if (t == null || t.State != TalksState.Notice)
                {
                    TestRefusals.TellKey(Logger, "Shareholders' vote", "reallife_board_vote_why_none");
                    return;
                }
                BeforeTest();
                t.VoteDay = Math.Min(t.VoteDay, Save.Day);
                string blocked = VoteBlocked();
                if (blocked != null)
                {
                    TestWhy("Shareholders' vote", blocked, WhyDays(t, blocked, Save.Day));
                    return;
                }
                HoldVote();
                TestDone(HoldingText.T("reallife_board_test_voted"), TabBoards);
            });
        }

        /// <summary>Has two of the market's listed companies merge now, as they do on their own days, with the paper's line and the market's news.</summary>
        public void TestRivalMerger()
        {
            if (!TestReady("Listed merger"))
            {
                return;
            }
            TestGuard("listed merger", () =>
            {
                string told = null;
                try
                {
                    told = HoldingBridges.RivalMergerNow != null ? HoldingBridges.RivalMergerNow() : null;
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                if (string.IsNullOrEmpty(told))
                {
                    TestRefusals.TellKey(Logger, "Listed merger", "reallife_board_test_rival_none");
                    return;
                }
                Logger?.Warn("Holding test: " + told);   // asked for by a button: written whether or not diagnostics are on
                HoldingGame.Tell(NotificationType.Info, "reallife_board_test_rival_done", HoldingGame.Data("what", told));   // the market's own news line: nothing of the group changed
            });
        }
    }

    /// <summary>The Boards page's buttons for both interfaces: a question where the player could lose something, then the director's own call.</summary>
    public static class BoardActions
    {
        public static bool Open(int a, int b)
        {
            HoldingDirector d = HoldingDirector.Instance;
            return d != null && d.OpenTalks(a, b);
        }

        public static void Opinion()
        {
            HoldingDirector d = HoldingDirector.Instance;
            BoardFacts b = d != null ? d.FactsOfBoards() : null;
            if (b == null || !b.Stand || b.Plan == null)
            {
                return;
            }
            Ask("reallife_board_confirm_opinion_title", "reallife_board_confirm_opinion",
                new { fee = HoldingText.Money(b.OpinionFee), days = HoldingCatalogue.OpinionDays.ToString(), band = HoldingView.Percent(HoldingCatalogue.FairBandBp / 10) },
                () => d.BuyOpinion(), false);
        }

        public static void Walk()
        {
            HoldingDirector d = HoldingDirector.Instance;
            BoardFacts b = d != null ? d.FactsOfBoards() : null;
            if (b == null || !b.Stand)
            {
                return;
            }
            Ask("reallife_board_confirm_walk_title", "reallife_board_confirm_walk",
                new { a = b.NameA, b = b.NameB, days = HoldingCatalogue.TalksRestWalkedDays.ToString() }, () => d.WalkAway(), true);
        }

        private static void Ask(string titleKey, string bodyKey, object data, Action yes, bool negative)
        {
            GameConfirm.Show(titleKey.Localize(), bodyKey.Localize(data), Guard.Wrap(yes), null, null, null, false, negative);
        }

        /// <summary>The page's button by its number (<see cref="BoardView.BtnPremium"/> and the others).</summary>
        public static void Press(int button)
        {
            HoldingDirector d = HoldingDirector.Instance;
            if (d == null)
            {
                return;
            }
            switch (button)
            {
                case BoardView.BtnPremium:
                    d.ChangeTerm(0);
                    break;
                case BoardView.BtnCash:
                    d.ChangeTerm(1);
                    break;
                case BoardView.BtnSeat:
                    d.ChangeTerm(2);
                    break;
                case BoardView.BtnSwap:
                    d.ChangeTerm(3);
                    break;
                case BoardView.BtnStaff:
                    d.ChangeTerm(4);
                    break;
                case BoardView.BtnLines:
                    d.ChangeTerm(5);
                    break;
                case BoardView.BtnOpinion:
                    Opinion();
                    break;
                case BoardView.BtnHq:
                    HoldingActions.GoHq();
                    break;
                case BoardView.BtnVote:
                    Vote();
                    break;
                case BoardView.BtnWalk:
                    Walk();
                    break;
            }
        }

        /// <summary>The shareholders' meeting from the page: held here where no Exchange House takes it, else the way there is shown.</summary>
        public static void Vote()
        {
            HoldingDirector d = HoldingDirector.Instance;
            BoardFacts b = d != null ? d.FactsOfBoards() : null;
            if (b == null || !b.Stand || b.Talks == null || b.Talks.State != TalksState.Notice)
            {
                return;
            }
            if (HoldingDirector.VoteAtHouse)
            {
                PaperDeskUi.Go();
                return;
            }
            AskVote(d, b, null);
        }

        /// <summary>The question before the shareholders vote, with the chance and what passing costs; <paramref name="after"/> is called when it is over, either way.</summary>
        internal static void AskVote(HoldingDirector d, BoardFacts b, Action after)
        {
            string blocked = d.VoteBlocked();
            if (blocked != null)
            {
                d.HoldVote();   // tells why
                after?.Invoke();
                return;
            }
            GameConfirm.Show("reallife_board_confirm_vote_title".Localize(),
                "reallife_board_confirm_vote".Localize(new
                {
                    a = b.RunName, b = b.JoinName, chance = HoldingView.Percent(b.ChanceVote), fee = HoldingText.Money(b.Fee), cash = HoldingText.Money(b.Cash),
                    days = HoldingCatalogue.TalksRestFailedDays.ToString()
                }),
                Guard.Wrap(() =>
                {
                    d.HoldVote();
                    after?.Invoke();
                }), after != null ? Guard.Wrap(after) : null, null, null, false, false);
        }
    }
}
