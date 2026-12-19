using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>What the pages read: the facts of the group, and the rows the Planner shows.</summary>
    public sealed partial class HoldingDirector
    {
        private readonly HoldingFacts _scratch = new HoldingFacts();

        public HoldingFacts FactsOf()
        {
            Facts(_scratch);
            return _scratch;
        }

        /// <summary>The app has opened: the game is read again, so that a business opened or sold since the morning shows. False while the feature does not run.</summary>
        public bool AppOpened()
        {
            if (!_running || _broken || Save == null)
            {
                return false;
            }
            try
            {
                ReadGame(Save.Day);
                Sync(Save.Day, false);
                OffersStale();
                UnlockWatchQuiet();
                Badge();
                return true;
            }
            catch (Exception e)
            {
                Fault("opening the app", e);
                return false;
            }
        }

        private void UnlockWatchQuiet()
        {
            _unlockWas = UnlockNow(out _, out _, out _).All && HoldingRules.NeedsFounding(_file);
            _unlockKnown = true;
        }

        /// <summary>
        /// Fills the facts the pages show from the state and the last read of the game. False, with the reason in <see cref="HoldingFacts.OffKey"/>, while the feature is not running.
        /// </summary>
        public bool Facts(HoldingFacts f)
        {
            f.SubList.Clear();
            f.LogList.Clear();
            f.Targets.Clear();
            f.Joins.Clear();
            f.HeldList.Clear();
            f.Purchase = default(PurchaseQuote);
            f.Partners.Clear();
            f.Synergies.Clear();
            f.Boards.Clear();
            f.TalksStand = false;
            f.Linked = 0;
            f.CompanyNow = 0;
            f.MergeSaving = 0;
            f.Ready = false;
            f.OffKey = string.Empty;
            if (!_running || _broken || Save == null)
            {
                f.OffKey = !Settings.Economy || !Settings.EconomyHolding ? "reallife_hold_off_option" : "reallife_hold_off_waiting";
                return false;
            }
            int day = Save.Day;
            f.Ready = true;
            f.Day = day;
            f.Level = HoldingGame.Level;
            f.InSession = HoldingGame.InSession;
            f.NoDesks = !HoldingGame.DesksOn;
            f.Unlock = UnlockNow(out f.ShopsNow, out f.TakingsNow, out HoldingHq best);
            f.HasHq = best != null;
            f.Workstations = best != null ? best.Workstations : 0;
            f.BestHq = best != null ? best.Name : string.Empty;
            f.BestHqPlace = best != null ? best.Place : string.Empty;
            f.Diploma = f.Unlock.Diploma;
            f.Question = _question;
            f.TaxLate = _taxLate;
            f.Fee = HoldingRules.IncorporateFee(f.Level);
            HoldingFile g = _file;
            f.Signed = g != null && g.Signed;
            f.State = g != null ? g.State : GroupState.Seated;
            f.HqPlace = g != null ? g.HqPlace : string.Empty;
            f.HqName = g != null && g.Signed ? HqNameOf(g.HqPlace) : string.Empty;
            f.UnseatLeft = HoldingRules.UnseatLeft(g, day);
            f.CanDraft = f.Founding && f.Unlock.All && !f.NoDesks && (g == null || !g.Draft.Any);
            f.Companies = f.Subs = f.Held = 0;
            f.Pool30 = 0;
            f.Covered = f.Strained = false;
            f.HeadDay = 0;
            f.Capture = f.ClashLoss = f.SpanLoss = 0;
            f.Course = Course.Steady;
            f.CourseLeft = 0;
            f.Care = Care.Nothing;
            f.HasBoard = f.BoardDue = false;
            f.NextBoardIn = 0;
            f.Takings30 = f.Profit30 = 0;
            f.NegDays = f.CalmDays = f.HeadUnpaid = 0;
            f.DraftKind = DraftKind.None;
            f.DraftLabel = f.DraftTarget = string.Empty;
            f.DraftPrice = f.DraftPriceNow = 0;
            f.QuoteLeft = 0;
            f.DraftWhy = Refuse.None;
            if (g == null)
            {
                return true;
            }
            if (g.Draft.Any)
            {
                f.DraftKind = g.Draft.Kind;
                f.DraftLabel = g.Draft.Label;
                f.DraftTarget = g.Draft.Target;
                f.DraftPrice = g.Draft.Price;
                f.QuoteLeft = HoldingRules.QuoteLeft(g.Draft, day);
                f.DraftWhy = Evaluate(out f.DraftPriceNow);
            }
            if (!g.Signed)
            {
                return true;
            }
            f.Companies = g.Companies();
            f.Held = g.Held.Count;
            f.Subs = g.Subs.Count;
            f.Pool30 = g.Pool30();
            f.Strained = g.Strained;
            f.Covered = HoldingRules.CoverOn(g);
            f.HeadDay = g.Seated ? HoldingRules.HeadCost(g, day, f.Level) : 0;
            f.Capture = HoldingRules.Capture(g, day);
            f.ClashLoss = HoldingRules.ClashLoss(g, day);
            f.SpanLoss = HoldingRules.SpanLoss(f.Companies);
            f.Course = HoldingRules.CourseNow(g, day);
            f.CourseLeft = f.Course == Course.Steady ? 0 : Math.Max(0, g.CourseUntil - day);
            f.Care = day < g.CareUntil ? g.Care : Care.Nothing;
            f.HasBoard = HoldingRules.HasBoard(g);
            f.BoardDue = HoldingRules.BoardDue(g, day);
            f.NextBoardIn = Math.Max(0, g.NextBoard - day);
            f.NegDays = g.NegDays;
            f.CalmDays = g.CalmDays;
            f.HeadUnpaid = g.HeadUnpaid;
            for (int i = 0; i < g.Subs.Count; i++)
            {
                HoldingSub s = g.Subs[i];
                HoldingBiz b = BizAt(s.Place);
                HoldingEntity e = g.Entity(s.Entity);
                long profit30 = b != null ? b.Profit30 : 0;
                f.Takings30 += s.Takings30;
                f.Profit30 += profit30;
                f.SubList.Add(new HoldingSubFacts
                {
                    Place = s.Place, Name = string.IsNullOrEmpty(s.Name) ? HoldingGame.AddressWords(s.Place) : s.Name, Type = b != null ? b.Type : string.Empty,
                    Company = e != null && e.Name.Length > 0 ? e.Name : s.Name, Members = g.MembersOf(s.Entity), Joined = s.Joined, Culture = s.Culture, InPool = s.InPool,
                    Covered = HoldingRules.Covered(g, s.Place), HasBooks = b != null && b.HasBooks, Pending = s.Pending, RestLeft = HoldingRules.RestLeft(s, day), Takings30 = s.Takings30,
                    Profit30 = profit30, Result = s.Result, Entity = s.Entity, MembersText = g.MembersOf(s.Entity) > 1 ? MembersText(s.Entity) : string.Empty,
                    CompanyValue = CompanyValue(s.Entity), Rest = HoldingRules.RestLeft(g, s.Entity, day), ClashLeft = e != null && day < e.ClashUntil && e.ClashSteps < HoldingCatalogue.ClashMondays
                        ? e.ClashUntil - day : 0,
                    IntegrationLeft = HoldingRules.IntegrationLeft(g, s.Entity, day), IntegrationDay = e != null ? e.IntegrationDay : 0,
                    DemergeWhy = DemergeWhyNow(s.Entity, day), DemergeWait = HoldingRules.DemergeWait(g, s.Entity, day),
                    DemergeFee = HoldingRules.DemergeFee(CompanyValue(s.Entity), f.Level)
                });
            }
            f.MergeSaving = HoldingRules.MergeSaving(f.Level);
            if (g.Seated)
            {
                BuildSynergies(f, day);
                BuildPartners(f, f.PartnersFor);
            }
            for (int i = g.Log.Count - 1; i >= 0; i--)
            {
                LogRow r = g.Log[i];
                f.LogList.Add(new HoldingLogFacts { Day = r.Day, Kind = r.Kind, Name = r.Name, A = r.A, B = r.B });
            }
            if (f.WantDeals && g.Seated)
            {
                BuildOffers(f, day);
            }
            if (f.WantDeals && g.Signed)
            {
                BuildHeld(f, day);
                if (g.Draft.Any && IsPurchase(g.Draft))
                {
                    BuildJoins(f, g.Draft);
                }
            }
            f.TalksStand = g.Talks != null;
            if (f.WantBoards)
            {
                BuildBoards(f, day);
            }
            try
            {
                HoldingBridges.Targets?.Invoke(f.Targets);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                f.Targets.Clear();
            }
            return true;
        }

        private string HqNameOf(string place)
        {
            HoldingHq hq = HqAt(place);
            return hq != null ? hq.Name : HoldingGame.AddressWords(place);
        }

        // ------------------------------------------------------------------------------------------------- the Planner

        private void BuildAlerts(int day)
        {
            _alerts.Clear();
            HoldingFile f = _file;
            if (f == null || Save == null)
            {
                return;
            }
            if (f.Draft.Any && HoldingGame.DesksOn)
            {
                long shown = IsPurchase(f.Draft) ? PriceNow(f.Draft) : f.Draft.Price;   // a purchase is signed at the price now, within the drift: the Planner shows that
                shown = shown > 0 ? shown : f.Draft.Price;
                _alerts.Add(new HoldingAlert
                {
                    A = 1, B = 0, Day = Math.Max(day, Math.Min(f.Draft.Expires, day + 3)), Title = HoldingText.T("reallife_hold_plan_draft_title"),
                    What = HoldingText.T("reallife_hold_plan_draft_what", "what", HoldingView.DraftWhat(FactsOf(), HoldingText.Words), "days", Math.Max(0, f.Draft.Expires - day).ToString()),
                    Money = shown > 0 ? HoldingGame.Money(shown) : null, IfMissed = HoldingText.T("reallife_hold_plan_draft_missed")
                });
            }
            if (!f.Signed)
            {
                return;
            }
            if (HoldingRules.BoardDue(f, day) && HoldingGame.DesksOn)
            {
                _alerts.Add(new HoldingAlert
                {
                    A = 2, B = 0, Day = day, Title = HoldingText.T("reallife_hold_plan_board_title"), What = HoldingText.T("reallife_hold_plan_board_what", "hq", HqNameOf(f.HqPlace)),
                    IfMissed = HoldingText.T("reallife_hold_plan_board_missed", "days", Math.Max(0, f.NextBoard + (HoldingCatalogue.BoardLapseDays - HoldingCatalogue.BoardEveryDays) - day).ToString())
                });
            }
            if (f.Strained && f.State == GroupState.Seated)
            {
                _alerts.Add(new HoldingAlert
                {
                    A = 3, B = 0, Day = day, Title = HoldingText.T("reallife_hold_plan_strain_title"),
                    What = HoldingText.T("reallife_hold_plan_strain_what", "pool", HoldingGame.Money(f.Pool30()), "out", HoldingCatalogue.StrainOutDays.ToString()),
                    IfMissed = HoldingText.T("reallife_hold_plan_strain_missed")
                });
            }
            if (f.State == GroupState.Unseated)
            {
                _alerts.Add(new HoldingAlert
                {
                    A = 4, B = 0, Day = day + Math.Min(3, HoldingRules.UnseatLeft(f, day)), Title = HoldingText.T("reallife_hold_plan_unseated_title"),
                    What = HoldingText.T("reallife_hold_plan_unseated_what", "days", HoldingRules.UnseatLeft(f, day).ToString()), IfMissed = HoldingText.T("reallife_hold_plan_unseated_missed")
                });
            }
            if (f.HeadUnpaid > 0 && f.State == GroupState.Seated)
            {
                _alerts.Add(new HoldingAlert
                {
                    A = 5, B = 0, Day = day, Title = HoldingText.T("reallife_hold_plan_head_title"),
                    What = HoldingText.T("reallife_hold_plan_head_what", "days", f.HeadUnpaid.ToString(), "most", HoldingCatalogue.HeadUnpaidDays.ToString()),
                    IfMissed = HoldingText.T("reallife_hold_plan_head_missed")
                });
            }
            TalksAlert(day);
        }

        private static readonly string[] WhyKeys =
        {
            "reallife_alert_holding_paper", "reallife_alert_holding_board", "reallife_alert_holding_seat", "reallife_alert_holding_talks"
        };

        private readonly int[] _parts = new int[4];

        /// <summary>How many things wait for the player: a paper to sign, a board to hold, a seat to find, the boards' talks to sit or to put to the vote.</summary>
        public int Waiting()
        {
            Array.Clear(_parts, 0, _parts.Length);
            WaitingParts(_parts);
            return PhoneApp.Sum(_parts);
        }

        /// <summary>What the number is made of, for the badge and for the app button's tooltip: the paper in the tray, a board that is due and a seat to find.</summary>
        private void WaitingParts(int[] n)
        {
            if (!_running || _file == null || Save == null)
            {
                return;
            }
            bool desks = HoldingGame.DesksOn;   // with desk sessions off nothing can be signed or sat
            n[0] = _file.Draft.Any && desks ? 1 : 0;
            n[1] = desks && HoldingRules.BoardDue(_file, Save.Day) ? 1 : 0;
            n[2] = _file.State == GroupState.Unseated ? 1 : 0;
            n[3] = TalksWait(Save.Day) ? 1 : 0;
        }

        // ------------------------------------------------------------------------------------------------- what other features ask

        /// <summary>True while a business is covered by the group's pool: the company's loss row is skipped, its manager's top-up is a step higher.</summary>
        public static bool CoveredAt(string place)
        {
            HoldingDirector d = Instance;
            return d != null && d._running && !d._broken && !GoingPublic.InSession && Settings.EconomyHolding && HoldingRules.Covered(d._file, place);
        }

        /// <summary>What a tech firm's account may lean on from the group's pool, in cents at today's prices; 0 when it is not covered.</summary>
        public static long CoverCents(string place)
        {
            HoldingDirector d = Instance;
            if (d == null || !d._running || d._broken || GoingPublic.InSession || !Settings.EconomyHolding)
            {
                return 0;
            }
            long money = HoldingRules.CoverAmount(d._file, place);
            return money > 0 ? money * 100 : 0;
        }
    }
}
