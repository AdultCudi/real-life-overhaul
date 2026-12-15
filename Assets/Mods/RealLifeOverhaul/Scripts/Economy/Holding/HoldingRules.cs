using System;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>What the requirements are asked about (<see cref="HoldingRules.Unlock"/>): read from the game by the director, never by a rule.</summary>
    public struct UnlockInputs
    {
        public int Shops;               // businesses of the player's that are open, rented, not empty and not the HQ, each with at least UnlockDays days of statements
        public long Takings;            // their takings over the last UnlockDays days, whole money at today's prices
        public bool HasHq;              // an HQ of the player's that is open
        public int Workstations;        // its computer workstations with chairs
        public int OnRota;              // of those, the ones somebody is rostered at: the desk sessions need a desk that nobody is rostered at as well (0: none is)
        public bool Diploma;            // the HQ diploma
        public bool Question;           // the investors' board has a question open
        public bool TaxLate;            // a tax return is waiting late
        public bool InSession;          // a Going Public session
    }

    /// <summary>The requirements, each met or not, with what each needs.</summary>
    public struct UnlockResult
    {
        public bool Shops, Takings, Hq, Desks, Diploma, Clear, Session;
        public long NeedTakings;        // the takings needed at today's prices

        public bool All => Shops && Takings && Hq && Desks && Diploma && Clear && Session;
    }

    /// <summary>What a day of the group changed, for the director to tell.</summary>
    public struct GroupDay
    {
        public bool StrainBegan, StrainEnded;
        public int Switched;            // subsidiaries whose pool switch was made this morning
        public long Pool;               // the pool's 30 days after today's result
        public long Result;             // today's result of the pooled members
        public int Pooled;              // members that were in the pool
    }

    /// <summary>The answer to a request to switch a subsidiary in or out of the pool.</summary>
    public enum PoolAnswer
    {
        Ok = 0, NoSuch = 1, Same = 2, Rest = 3, NotSeated = 4
    }

    /// <summary>
    /// The group's rules: who may incorporate, who joins, the pool and its cover, strain, the head office's cost, span, what is captured of the synergies, the board and the seat. Whole
    /// numbers only, so every machine decides the same. Game-free: EconomyCheck's holding checks hold it. COST: a few comparisons and a loop over at most 24 subsidiaries.
    /// </summary>
    public static partial class HoldingRules
    {
        // ------------------------------------------------------------------------------------------------- the requirements

        /// <summary>The takings the requirement asks for at a price level (tenths of a point, 1000 at the start).</summary>
        public static long NeedTakings(int level) => PriceRules.At(HoldingCatalogue.UnlockTakings, level);

        /// <summary>The fee for incorporating at a price level.</summary>
        public static long IncorporateFee(int level) => PriceRules.At(HoldingCatalogue.IncorporateFee, level);

        /// <summary>
        /// The HQ's desks are enough: <see cref="HoldingCatalogue.UnlockWorkstations"/> of them, and one of them with nobody rostered at it, the owner's desk the sessions are signed at
        /// (SessionGame.OwnDesk asks for both).
        /// </summary>
        public static bool DesksMet(int workstations, int onRota) => workstations >= HoldingCatalogue.UnlockWorkstations && workstations > onRota;

        public static UnlockResult Unlock(in UnlockInputs i, int level)
        {
            long need = NeedTakings(level);
            return new UnlockResult
            {
                Shops = i.Shops >= HoldingCatalogue.UnlockShops, Takings = i.Takings >= need, Hq = i.HasHq, Desks = i.HasHq && DesksMet(i.Workstations, i.OnRota),
                Diploma = i.Diploma, Clear = !i.Question && !i.TaxLate, Session = !i.InSession, NeedTakings = need
            };
        }

        // ------------------------------------------------------------------------------------------------- joining

        /// <summary>A business joins the group, as a company of its own. False if the group holds it already or is full.</summary>
        public static HoldingSub Register(HoldingFile f, string place, string name, int culture, int day, long value, HowCame came, bool inPool)
        {
            if (f == null || string.IsNullOrEmpty(place) || f.Sub(place) != null || f.Subs.Count >= HoldingCatalogue.SubsMost)
            {
                return null;
            }
            var e = new HoldingEntity { Id = f.NextId++, Name = name ?? string.Empty, Created = day };
            e.Members.Add(place);
            f.Concerns.Add(e);
            var s = new HoldingSub
            {
                Place = place, Entity = e.Id, InPool = inPool, PoolSince = day, RestUntil = 0, Culture = HoldingCatalogue.Clamp(culture, 0, 4), Joined = day, Value = Math.Max(0, value), Came = came,
                Name = name ?? string.Empty
            };
            f.Subs.Add(s);
            return s;
        }

        /// <summary>A subsidiary the group lets go (the business is no longer the player's): its company goes with it when it was the only one.</summary>
        public static bool Leave(HoldingFile f, string place)
        {
            HoldingSub s = f != null ? f.Sub(place) : null;
            if (s == null)
            {
                return false;
            }
            f.Subs.Remove(s);
            HoldingEntity e = f.Entity(s.Entity);
            if (e != null)
            {
                e.Members.Remove(place);
                if (f.MembersOf(e.Id) == 0)
                {
                    f.Concerns.Remove(e);
                }
            }
            return true;
        }

        // ------------------------------------------------------------------------------------------------- the pool

        /// <summary>A switch in or out of the pool asked for. It is made at the next morning; a business that has switched waits <see cref="HoldingCatalogue.PoolRestDays"/> days.</summary>
        public static PoolAnswer RequestPool(HoldingFile f, string place, bool on, int day)
        {
            HoldingSub s = f != null ? f.Sub(place) : null;
            if (s == null)
            {
                return PoolAnswer.NoSuch;
            }
            if (!f.Seated)
            {
                return PoolAnswer.NotSeated;
            }
            if (s.Pending == (on ? 1 : 0) || (s.Pending < 0 && s.InPool == on))
            {
                return PoolAnswer.Same;
            }
            if (s.Pending >= 0)
            {
                s.Pending = -1;   // taking back a switch asked for and not yet made is free
                return PoolAnswer.Ok;
            }
            if (day < s.RestUntil)
            {
                return PoolAnswer.Rest;
            }
            s.Pending = on ? 1 : 0;
            return PoolAnswer.Ok;
        }

        /// <summary>Days a subsidiary has to wait before it may switch; 0 when it may now.</summary>
        public static int RestLeft(HoldingSub s, int day) => s == null ? 0 : Math.Max(0, s.RestUntil - day);

        /// <summary>
        /// The group's day: yesterday's results of the pooled members go into the ring, the strain's counters are moved, and the pool switches asked for are made. Returns what changed.
        /// Called once for a day, after the results are read (<see cref="HoldingSub.Result"/> of each seen subsidiary).
        /// </summary>
        public static GroupDay StepDay(HoldingFile f, int day)
        {
            var o = new GroupDay();
            long result = 0;
            for (int i = 0; i < f.Subs.Count; i++)
            {
                if (f.Subs[i].InPool && f.Subs[i].Seen)
                {
                    result += f.Subs[i].Result;
                    o.Pooled++;
                }
            }
            f.RingAt = (f.RingAt + 1) % f.Ring.Length;
            f.Ring[f.RingAt] = HoldingCatalogue.Clamp(result, -1000000000000L, 1000000000000L);
            o.Result = result;
            o.Pool = f.Pool30();
            if (o.Pool < 0)
            {
                f.NegDays++;
                f.CalmDays = 0;
            }
            else
            {
                f.CalmDays++;
                f.NegDays = 0;
            }
            if (!f.Strained && (f.NegDays >= HoldingCatalogue.StrainDays || f.HeadUnpaid >= HoldingCatalogue.HeadUnpaidDays))
            {
                f.Strained = true;
                o.StrainBegan = true;
            }
            else if (f.Strained && f.CalmDays >= HoldingCatalogue.StrainOutDays && f.HeadUnpaid == 0)
            {
                f.Strained = false;
                o.StrainEnded = true;
            }
            for (int i = 0; i < f.Subs.Count; i++)
            {
                HoldingSub s = f.Subs[i];
                if (s.Pending >= 0)
                {
                    s.InPool = s.Pending == 1;
                    s.PoolSince = day;
                    s.RestUntil = day + HoldingCatalogue.PoolRestDays;
                    s.Pending = -1;
                    o.Switched++;
                }
            }
            return o;
        }

        /// <summary>True while the group covers its weak members: seated, not strained, and the pool over zero.</summary>
        public static bool CoverOn(HoldingFile f) => f != null && f.Seated && !f.Strained && f.Pool30() > 0;

        /// <summary>True if a business is covered by the pool: it is a pooled subsidiary and the cover is on.</summary>
        public static bool Covered(HoldingFile f, string place)
        {
            HoldingSub s = f != null && f.Seated ? f.Sub(place) : null;
            return s != null && s.InPool && CoverOn(f);
        }

        /// <summary>What a covered tech firm's account may lean on, whole money: the cover's share of the positive pool.</summary>
        public static long CoverAmount(HoldingFile f, string place)
        {
            return Covered(f, place) ? f.Pool30() * HoldingCatalogue.CoverShareBp / 10000 : 0;
        }

        // ------------------------------------------------------------------------------------------------- the head office

        /// <summary>The companies the group counts.</summary>
        public static int Companies(HoldingFile f) => f != null ? f.Companies() : 0;

        /// <summary>The span's addition to every company's head cost, basis points: nothing up to the free number, a step for each company beyond, at most the most.</summary>
        public static int SpanBp(int companies)
        {
            return HoldingCatalogue.Clamp((companies - HoldingCatalogue.SpanFree) * HoldingCatalogue.SpanStepBp, 0, HoldingCatalogue.SpanMostBp);
        }

        /// <summary>What the span takes off every synergy, per mille.</summary>
        public static int SpanLoss(int companies)
        {
            return HoldingCatalogue.Clamp((companies - HoldingCatalogue.SpanFree) * HoldingCatalogue.SpanCapture, 0, HoldingCatalogue.SpanCaptureMost);
        }

        /// <summary>
        /// The head office's cost a day, whole money at today's prices: a company costs <see cref="HoldingCatalogue.HeadDay"/>, a further member of a merged company
        /// <see cref="HoldingCatalogue.MergedMemberHeadBp"/> of it; every company's cost grows with the span; strain adds to it and the trim course takes from it. Never under zero.
        /// </summary>
        public static long HeadCost(HoldingFile f, int day, int level)
        {
            if (f == null || !f.Signed || f.Subs.Count == 0)
            {
                return 0;
            }
            int companies = f.Companies();
            long unitsBp = 0;   // companies and their further members, in basis points of one company's cost
            for (int i = 0; i < f.Concerns.Count; i++)
            {
                int members = f.MembersOf(f.Concerns[i].Id);
                if (members > 0)
                {
                    unitsBp += 10000 + (long)(members - 1) * HoldingCatalogue.MergedMemberHeadBp;
                }
            }
            long baseDay = PriceRules.At(HoldingCatalogue.HeadDay, level);
            long cost = baseDay * unitsBp;
            cost = cost * (10000 + SpanBp(companies)) / 10000;
            int bp = 10000 + (f.Strained ? HoldingCatalogue.StrainHeadBp : 0) - (CourseNow(f, day) == Course.Trim ? HoldingCatalogue.BoardTrimBp : 0);
            cost = cost * Math.Max(0, bp) / 10000;
            return Math.Max(0, (cost + 5000) / 10000);
        }

        // ------------------------------------------------------------------------------------------------- what is captured of the synergies

        /// <summary>The board's course in force on a day: Steady once its month has run out.</summary>
        public static Course CourseNow(HoldingFile f, int day) => f != null && f.Course != Course.Steady && day < f.CourseUntil ? f.Course : Course.Steady;

        /// <summary>The culture clash that is running at the group's companies, per mille of capture lost: the worst of them, at most the cap.</summary>
        public static int ClashLoss(HoldingFile f, int day)
        {
            int worst = 0;
            for (int i = 0; f != null && i < f.Concerns.Count; i++)
            {
                if (day < f.Concerns[i].ClashUntil)
                {
                    worst = Math.Max(worst, f.Concerns[i].ClashDistance * HoldingCatalogue.ClashCapture);
                }
            }
            return Math.Min(HoldingCatalogue.ClashCaptureMost, worst);
        }

        /// <summary>How much of every synergy the group captures, per mille: a thousand less the clash, the span and the strain, plus the course's push. Between the least and the most.</summary>
        public static int Capture(HoldingFile f, int day)
        {
            if (f == null || !f.Seated)
            {
                return 0;
            }
            int c = 1000 - ClashLoss(f, day) - SpanLoss(f.Companies()) - (f.Strained ? HoldingCatalogue.StrainCapture : 0);
            Course course = CourseNow(f, day);
            c += course == Course.Integrate ? HoldingCatalogue.IntegrateCapture : course == Course.Trim ? -HoldingCatalogue.TrimCapture : 0;
            return HoldingCatalogue.Clamp(c, HoldingCatalogue.CaptureLeast, HoldingCatalogue.CaptureMost);
        }

        // ------------------------------------------------------------------------------------------------- the board

        /// <summary>A board is held with two companies or more.</summary>
        public static bool HasBoard(HoldingFile f) => f != null && f.Seated && f.Companies() >= 2;

        /// <summary>The board's meeting is due: it has a board and its day has come.</summary>
        public static bool BoardDue(HoldingFile f, int day) => HasBoard(f) && day >= f.NextBoard;

        /// <summary>The cost of the integrate course, whole money: its per mille of the pooled members' last 30 days' takings.</summary>
        public static long IntegrateCost(long pooledTakings30) => Math.Max(0, pooledTakings30) * HoldingCatalogue.IntegrateCostMille / 1000;

        /// <summary>The board's meeting held: the course and the care for a month, and the next meeting's day. Returns the mood points each employee gains.</summary>
        public static int HoldBoard(HoldingFile f, Course course, Care care, int day)
        {
            f.Course = course;
            f.CourseUntil = day + HoldingCatalogue.BoardEveryDays;
            f.Care = care;
            f.CareUntil = day + HoldingCatalogue.BoardEveryDays;
            f.LastBoard = day;
            f.NextBoard = day + HoldingCatalogue.BoardEveryDays;
            return care == Care.TownHall ? HoldingCatalogue.MoodTownHall : care == Care.Note ? HoldingCatalogue.MoodNote : 0;
        }

        /// <summary>
        /// A board not held within <see cref="HoldingCatalogue.BoardLapseDays"/> of its day counts as Steady with no care: the course and the care run out and the next day is set.
        /// Returns true on the day it lapses.
        /// </summary>
        public static bool BoardLapse(HoldingFile f, int day)
        {
            if (!HasBoard(f) || day < f.NextBoard + (HoldingCatalogue.BoardLapseDays - HoldingCatalogue.BoardEveryDays))
            {
                return false;
            }
            f.Course = Course.Steady;
            f.Care = Care.Nothing;
            f.NextBoard = day + HoldingCatalogue.BoardEveryDays;
            return true;
        }

        // ------------------------------------------------------------------------------------------------- the seat

        /// <summary>The group's HQ has gone: it is unseated, and has <see cref="HoldingCatalogue.UnseatDays"/> days to sign a new seat.</summary>
        public static bool Unseat(HoldingFile f, int day)
        {
            if (f == null || !f.Signed || f.State != GroupState.Seated)
            {
                return false;
            }
            f.State = GroupState.Unseated;
            f.UnseatedFrom = day;
            if (f.Draft.Kind != DraftKind.Reseat)
            {
                Discard(f.Draft);
            }
            return true;
        }

        /// <summary>Days left to sign a new seat; 0 when the time is out or the group is not unseated.</summary>
        public static int UnseatLeft(HoldingFile f, int day)
        {
            return f != null && f.State == GroupState.Unseated ? Math.Max(0, f.UnseatedFrom + HoldingCatalogue.UnseatDays - day) : 0;
        }

        /// <summary>True on the day an unseated group's time runs out.</summary>
        public static bool UnseatOut(HoldingFile f, int day) => f != null && f.State == GroupState.Unseated && UnseatLeft(f, day) <= 0;

        /// <summary>The group is dissolved with no cost: its companies stay as they were, its held startups stay held, its costs stop.</summary>
        public static void Dissolve(HoldingFile f)
        {
            f.State = GroupState.Dissolved;
            f.Draft.Kind = DraftKind.None;
            f.Strained = false;
            f.NegDays = f.CalmDays = f.HeadUnpaid = 0;
            f.Course = Course.Steady;
            f.Care = Care.Nothing;
        }

        /// <summary>
        /// True while the group is still to be founded: there is no record yet, it was never signed, or it was dissolved because no new seat was found in time. A dissolved group is signed
        /// again by the incorporation, which seats it with the businesses and the startups it kept.
        /// </summary>
        public static bool NeedsFounding(HoldingFile f) => f == null || !f.Signed || f.State == GroupState.Dissolved;

        /// <summary>The group is signed at a head office (the first time, a new seat, or again after it was dissolved).</summary>
        public static void Seat(HoldingFile f, string hq, int day)
        {
            f.HqPlace = hq ?? string.Empty;
            if (f.Incorporated < 0 || f.State == GroupState.Dissolved)
            {
                f.Incorporated = f.Incorporated < 0 ? day : f.Incorporated;
                f.NextBoard = day + HoldingCatalogue.BoardEveryDays;
                f.LastBoard = -1;
            }
            f.State = GroupState.Seated;
            f.UnseatedFrom = 0;
            f.HeadPaidDay = day;
        }

        // ------------------------------------------------------------------------------------------------- the draft

        /// <summary>The incorporation's draft: the fee at today's prices, a quote that stands <see cref="HoldingCatalogue.QuoteDays"/> days.</summary>
        public static void DraftIncorporate(HoldingFile f, string hqPlace, string hqName, int day, int level)
        {
            Draft(f.Draft, DraftKind.Incorporate, hqPlace, hqName, IncorporateFee(level), day);
        }

        /// <summary>A new seat's draft: free.</summary>
        public static void DraftReseat(HoldingFile f, string hqPlace, string hqName, int day)
        {
            Draft(f.Draft, DraftKind.Reseat, hqPlace, hqName, 0, day);
        }

        /// <summary>A paper of a kind a later stage or another feature signs: the kind, what it is about, its name, its price at the quote's day and the two numbers it keeps.</summary>
        public static void PutDraft(HoldingFile f, int kind, string target, string label, long price, int day, int a, int b)
        {
            Draft(f.Draft, (DraftKind)kind, target, label, price, day);
            f.Draft.A = a;
            f.Draft.B = b;
        }

        private static void Draft(HoldingDraft d, DraftKind kind, string target, string label, long price, int day)
        {
            d.Kind = kind;
            d.A = d.B = d.StartupId = d.RivalId = d.Extra = 0;
            d.Target = target ?? string.Empty;
            d.Label = label ?? string.Empty;
            d.TechPlace = d.Seller = d.Business = string.Empty;
            d.Straight = false;
            d.Price = Math.Max(0, price);
            d.QuoteDay = day;
            d.Expires = day + HoldingCatalogue.QuoteDays;
        }

        public static void Discard(HoldingDraft d)
        {
            d.Kind = DraftKind.None;
            d.Target = d.Label = d.TechPlace = d.Seller = d.Business = string.Empty;
            d.Price = 0;
            d.A = d.B = d.StartupId = d.RivalId = d.Extra = 0;
            d.Straight = false;
        }

        /// <summary>True if a price has moved from its quote by more than <see cref="HoldingCatalogue.QuoteDriftBp"/>.</summary>
        public static bool Drifted(long quoted, long now)
        {
            if (quoted <= 0 && now <= 0)
            {
                return false;
            }
            long moved = Math.Abs(now - quoted) * 10000;
            return moved > Math.Max(1, quoted) * HoldingCatalogue.QuoteDriftBp;
        }

        /// <summary>The days a quote still has (0 on its last day); negative once it has run out.</summary>
        public static int QuoteLeft(HoldingDraft d, int day) => d.Expires - day;

        /// <summary>Why a draft cannot be signed now, or None. The caller gives what it read: the price now, the cash, whether the requirements and the target still stand.</summary>
        public static Refuse CanSign(HoldingFile f, long priceNow, long cash, bool unlockMet, bool targetThere, int day, bool inSession)
        {
            if (f == null || !f.Draft.Any)
            {
                return Refuse.NoDraft;
            }
            HoldingDraft d = f.Draft;
            if (inSession)
            {
                return Refuse.InSession;
            }
            if (day > d.Expires)
            {
                return Refuse.Lapsed;
            }
            if (!targetThere)
            {
                return Refuse.Gone;
            }
            if (d.Kind == DraftKind.Incorporate)
            {
                if (!NeedsFounding(f))
                {
                    return Refuse.NoDraft;
                }
                if (!unlockMet)
                {
                    return Refuse.NotMet;
                }
            }
            else if (d.Kind == DraftKind.Reseat)
            {
                if (f.State != GroupState.Unseated)
                {
                    return Refuse.NoDraft;
                }
            }
            else
            {
                if (!f.Seated)
                {
                    return Refuse.NotSeated;
                }
                if (f.Strained)
                {
                    return Refuse.Strained;
                }
            }
            if (Drifted(d.Price, priceNow))
            {
                return Refuse.PriceMoved;
            }
            return cash < priceNow ? Refuse.NoCash : Refuse.None;
        }

        /// <summary>The town hall at a signing costs this much more, whole money.</summary>
        public static long TownHallFee(long fee) => Math.Max(0, fee) * HoldingCatalogue.TownHallFeeBp / 10000;
    }
}
