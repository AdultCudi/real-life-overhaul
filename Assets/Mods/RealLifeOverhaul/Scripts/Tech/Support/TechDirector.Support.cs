using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The support companies (Tech/Support/SupportRules): a kind of tech firm that answers customers for the player's other firms and for outside clients. Its day runs inside the firms' day, before
    /// the products sell (the pool of tickets, each product's cover, the money between the firms), so a product's churn that day already knows how it was answered. Under the option and the firms
    /// part: with the option off nothing is handed over, offered or changed, every product is supported as it always was, and the saved lines stay in the save, inert. COST: nothing per frame;
    /// one pass over the support records, the providers and the contracts on the game day, and a click.
    /// </summary>
    public sealed partial class TechDirector
    {
        internal static readonly int HotDaySupport = HotSpots.Slot("Tech: day, support");

        // What two of the player's firms settle for a day: one sum a pair, so each side is booked once. Booked is what was booked of it, cents at the day's prices.
        private struct SupportSum
        {
            public string Maker, Provider;
            public long Cents, Booked;
        }

        private SupportFile _support;
        private bool _supportOn;
        private bool _supFresh;                               // the pools stand as the records and the teams are now (a day ran, or a page asked since the last change)
        private readonly SupportDay _supDay = new SupportDay();
        private readonly List<SupportProvider> _supProviders = new List<SupportProvider>(8);
        private readonly List<int> _supWentBack = new List<int>(2);
        private readonly List<SupportSum> _supSums = new List<SupportSum>(8);
        private long _supPaid, _supBack, _supCharged, _supOutside;   // the last day's money as booked, cents at its prices: the fees out and in, the customers' charge, the outside bills
        private int _supMoneyDay = -1;                        // ...and the day it was booked on
        private readonly SupportCard _supCard = new SupportCard();
        private int _supPickFor = -1, _supPickAt;             // the provider the product card offers: not saved
        private int _supOfferPick;                            // the offer the player picked on a firm's page, by its number: the talks are about it while it is open; 0 for none. Not saved
        private string _supOfferFor = string.Empty;           // the firm the term and the contract picked belong to
        private int _supTermAt = 1, _supRunAt, _supLevelAt;   // ...and the level step of the talks held on the page (0 as asked, 1 a level up, 2 a level down)

        /// <summary>What the support companies keep; null while the part is off.</summary>
        public SupportFile Support => _supportOn ? _support : null;

        private void StartSupport()
        {
            SupportFile file = SupportStore.Load(Save.modData, out int version);
            bool fresh = file == null;
            if (fresh)
            {
                file = new SupportFile();
            }
            if (file.Seed == 0)
            {
                file.Seed = Math.Max(1, unchecked(_firmsFile.Seed * 17 + 5) & int.MaxValue);   // from the firms' seed: a reload gives the same offers
            }
            _support = file;
            _supportOn = true;
            _supPickFor = -1;
            _supDay.Reset();
            _supFresh = false;
            _supMoneyDay = -1;
            CatchUpMoves(MoveRules.PartSupport);
            int mended = SupportMend(Save.Day);
            try
            {
                SupportBridges.Sessions?.Invoke(true);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            Logger?.Info("Tech: support companies " + (fresh ? "opened for this save" : "loaded (version " + version + ")") + " on day " + Save.Day + ": " + file.Recs.Count + " product(s), "
                         + file.Contracts.Count + " contract record(s)" + (mended > 0 ? ", " + mended + " record(s) mended" : string.Empty) + ".");
        }

        private void StopSupport(bool keep)
        {
            if (!_supportOn)
            {
                return;
            }
            if (keep && Save != null && _support != null)
            {
                WriteSupport(Save.modData);
            }
            try
            {
                SupportBridges.Sessions?.Invoke(false);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            SupportRules.Calm(_sector);   // the rivals' products as they were before the part: nothing of it is left in their day
            _supportOn = false;
            _support = null;
            _supDay.Reset();
            _supFresh = false;
            _supMoneyDay = -1;
            _supPickFor = -1;
        }

        private void WriteSupport(Dictionary<string, string> data)
        {
            if (_support != null && data != null)
            {
                data[SupportStore.Key] = SupportStore.Write(_support);
            }
        }

        /// <summary>
        /// For the save tools: the support companies' line is forgotten; the timer starts the part again from the firms as they stand, with nothing handed over, every product at basic
        /// service and no client.
        /// </summary>
        public void ForgetSupport()
        {
            try
            {
                StopSupport(false);
                _support = null;
                Save?.modData?.Remove(SupportStore.Key);
            }
            catch (Exception e)
            {
                Fault("the save tools", e);
            }
        }

        // ---------------------------------------------------------------- what the firms' day asks

        /// <summary>What a product's day is handed of its support: nothing (the sale goes as it always did) unless the player gave it a service level, a support company or support only.</summary>
        internal Handled SupportHandled(int product) => _supportOn && _supDay.Handled.TryGetValue(product, out Handled h) ? h : default(Handled);

        /// <summary>
        /// The support people a product asks of its own firm's team: what its tickets need at the service level it is sold at (SupportRules.PeopleFor), and none once a support company answers
        /// it, so the maker's pages and its roles stop asking for people it no longer needs. What the firm's support engineers take out is read from its last day at work, as its file keeps it:
        /// the morning's roles are assigned before the day's crew is counted.
        /// </summary>
        internal int SupportNeed(Product p)
        {
            SupportRec r = _supportOn && p != null ? _support.RecOf(p.Id) : null;
            if (p == null || r != null && r.Place.Length > 0)
            {
                return 0;
            }
            Firm maker = r != null ? _firmsFile.FirmAt(p.Place) : null;
            return r == null ? FirmsRules.SupportNeeded(p)
                : SupportRules.PeopleFor(FirmsRules.TicketsMilli(p), r.Level, maker != null ? SupportRules.Cut(new Crew { FixerDays = maker.AtWork.FixerDays }, false) : 0);
        }

        /// <summary>
        /// A place's team week for the people's day: what its weekly team meeting set, and on top the burnout of a week a support company's team is on the queue (long days cost its
        /// people as a pushed week does). Asked once a place a day (PlaceDays).
        /// </summary>
        private void TeamWeekOf(string place, int day, out int output, out int burnout)
        {
            TechBridges.TeamWeekAt(place, day, out output, out burnout);
            if (_supportOn && _support.Desks.Count > 0)
            {
                burnout += SupportRules.QueueBurnout(_support.DeskAt(place, false), day);
            }
        }

        /// <summary>True for a product on support only: it is given no engineering time and no testing, and its makers' points go to the firm's other products.</summary>
        internal bool SupportOnly(int product)
        {
            SupportRec r = _supportOn ? _support.RecOf(product) : null;
            return r != null && r.Only;
        }

        // The firms that can answer customers today: every support company, and every maker with a product at a service level of its own team's. Each with the team it is judged by, so a
        // weekend is answered as the last day at work was: no client is told it was let down, and no fee is cut, because nobody works on a Sunday.
        private void SupportProviders()
        {
            _supProviders.Clear();
            for (int i = 0; i < _firms.Count; i++)
            {
                FirmPlace f = _firms[i];
                if (f.File.K == FirmKind.Support)
                {
                    _supProviders.Add(new SupportProvider { Place = f.File.Place, Support = true, Crew = f.Team, Name = f.File.Reputation });
                }
            }
            for (int i = 0; i < _support.Recs.Count; i++)
            {
                SupportRec r = _support.Recs[i];
                Product p = r.Place.Length == 0 ? _firmsFile.ProductOf(r.Product) : null;
                FirmPlace f = p != null ? FirmOf(p.Place) : null;
                if (f == null || f.File.K == FirmKind.Support || ProviderAt(f.File.Place) >= 0)
                {
                    continue;
                }
                _supProviders.Add(new SupportProvider { Place = f.File.Place, Support = false, Crew = f.Team, Name = f.File.Reputation });
            }
        }

        private int ProviderAt(string place)
        {
            for (int i = 0; i < _supProviders.Count; i++)
            {
                if (_supProviders[i].Place == place)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// The support companies' part of a game day, before the firms sell: offers lapse and are made, the pool is shared out, each product's cover and satisfaction are worked, the rivals'
        /// products take what their own support does to them, and the money is booked: between the player's firms the maker's fee and the support company's recharge, the same sum each way
        /// (no sale, so the group's takings and tax never count it), the customers' charge as the maker's takings, and the outside clients' bills as the support company's.
        /// </summary>
        private void SupportBegin(int day)
        {
            _supDay.Handled.Clear();
            if (!_supportOn || _support == null)
            {
                return;
            }
            using var support = HotSpots.Time(HotDaySupport);
            SupportMend(day);
            SupportProviders();   // after the mending: a product that went back to its maker's team is answered there today
            SupportRules.Day(_support, _firmsFile, _sectorOn ? _sector : null, _supProviders, day, _supDay);
            _supFresh = true;
            int dated = day - 1;
            _supPaid = _supBack = _supCharged = _supOutside = 0;
            _supMoneyDay = day;
            _supSums.Clear();
            for (int i = 0; i < _supDay.Fees.Count; i++)
            {
                SupportSumAdd(_supDay.Fees[i].Maker, _supDay.Fees[i].Provider, _supDay.Fees[i].Cents);
            }
            for (int i = 0; i < _supSums.Count; i++)
            {
                SupportSum sum = _supSums[i];
                FirmPlace maker = FirmOf(sum.Maker), provider = FirmOf(sum.Provider);
                long cents = Level(sum.Cents);
                if (maker == null || provider == null || cents <= 0 || !SupportGame.Pay(cents, maker.Reg, provider.File.Name, dated))
                {
                    continue;
                }
                _supPaid += cents;
                if (SupportGame.Recharge(cents, provider.Reg, maker.File.Name, dated))
                {
                    _supBack += cents;
                    sum.Booked = cents;
                    _supSums[i] = sum;
                }
            }
            for (int i = 0; i < _supProviders.Count; i++)
            {
                if (!_supProviders[i].Support)
                {
                    continue;
                }
                // every support company's thirty days roll each day, a day with nothing billed too. This is its page's figure and never its revenue: the group sold nothing by it.
                long billed = 0;
                for (int k = 0; k < _supSums.Count; k++)
                {
                    billed += _supSums[k].Provider == _supProviders[i].Place ? _supSums[k].Booked : 0;
                }
                SupportRules.RollIn(_support.DeskAt(_supProviders[i].Place, true), day, billed);
            }
            _supSums.Clear();
            for (int i = 0; i < _supDay.Charges.Count; i++)
            {
                SupportSumAdd(_supDay.Charges[i].Maker, null, _supDay.Charges[i].Cents);
            }
            for (int i = 0; i < _supSums.Count; i++)
            {
                FirmPlace maker = FirmOf(_supSums[i].Maker);
                long cents = Level(_supSums[i].Cents);
                if (maker != null && cents > 0 && SupportGame.Charge(cents, maker.Reg, maker.File.Name, dated))
                {
                    maker.Booked += cents;   // the customers' money: the maker's takings, in its revenue with the rest
                    _supCharged += cents;
                }
            }
            for (int i = 0; i < _supDay.Bills.Count; i++)
            {
                FirmPlace provider = FirmOf(_supDay.Bills[i].Place);
                if (provider != null)
                {
                    long cents = Level(_supDay.Bills[i].Cents);
                    provider.Today += cents;   // an outside client's fee is the firm's takings as any contract's is: booked with them when the firm's day closes
                    _supOutside += cents;
                }
            }
            for (int i = 0; i < _supDay.Notes.Count; i++)
            {
                SupportNote(_supDay.Notes[i]);
            }
            if (Verbose)
            {
                Logger?.Info("Tech check (support, day " + day + "): " + _supProviders.Count + " provider(s), " + _supDay.Handled.Count + " product(s) answered, between the player's firms "
                             + TechText.Cents(_supPaid) + " paid and " + TechText.Cents(_supBack) + " received, " + TechText.Cents(_supCharged) + " charged to customers, "
                             + TechText.Cents(_supOutside) + " billed outside, " + _supDay.Notes.Count + " notice(s): " + (_supPaid == _supBack ? "PASS" : "FAIL"));
            }
        }

        // The records put right against the firms as they stand (SupportRules.Mend), and each product told whose support company is no more: its own firm's team answers it again.
        private int SupportMend(int day)
        {
            _supWentBack.Clear();
            int mended = SupportRules.Mend(_support, _firmsFile, day, _supWentBack);
            for (int i = 0; i < _supWentBack.Count; i++)
            {
                Product p = _firmsFile.ProductOf(_supWentBack[i]);
                if (p != null)
                {
                    TellTech(NotificationType.Warning, "reallife_sup_note_back", Data("product", p.Name), TabProducts, TechApp.ProductRow + p.Id);
                }
            }
            return mended;
        }

        // A sum between two firms (or of one firm, with no provider) added to the day's list: a handful of entries, so a pass finds the pair.
        private void SupportSumAdd(string maker, string provider, long cents)
        {
            for (int i = 0; i < _supSums.Count; i++)
            {
                SupportSum s = _supSums[i];
                if (s.Maker == maker && s.Provider == provider)
                {
                    s.Cents += cents;
                    _supSums[i] = s;
                    return;
                }
            }
            _supSums.Add(new SupportSum { Maker = maker, Provider = provider, Cents = cents });
        }

        // The pools as they stand, for a page: worked out again after a load or a change of the player's, with nothing moved, billed or told (SupportRules.Preview).
        private void SupportFreshen()
        {
            if (!_supportOn || _supFresh || Save == null)
            {
                return;
            }
            SupportProviders();
            SupportRules.Preview(_support, _firmsFile, _supProviders, Save.Day, _supDay);
            _supFresh = true;
        }

        // Something the pools are made of changed (a hand-over, a level, a contract): the next page works them out again.
        private void SupportChanged()
        {
            _supFresh = false;
            ChangedTech();
        }

        // One notice of the day. A contract's end moves the firm's name with it.
        private void SupportNote(SupportDay.Note n)
        {
            FirmPlace firm = FirmOf(n.Place);
            if (firm == null)
            {
                return;
            }
            string pick = TechApp.FirmRow + firm.File.Place;
            if (n.Kind == SupportDay.NoteProductShort)
            {
                Product p = _firmsFile.ProductOf(n.Product);
                SupportRec r = p != null ? _support.RecOf(p.Id) : null;
                if (r != null)
                {
                    TellTech(NotificationType.Warning, "reallife_sup_note_product", Data("product", p.Name, "firm", firm.File.Name, "cover", TechText.Mille(r.Cover)), TabProducts,
                             TechApp.ProductRow + p.Id);
                }
                return;
            }
            SupportContract c = _support.ContractOf(n.Contract);
            if (c == null)
            {
                return;
            }
            string level = TechText.T(LevelKey(c.Level));
            switch (n.Kind)
            {
                case SupportDay.NoteOffer:
                    // signed at the desk while desk sessions run, on the firm's page while they do not: each notice says where
                    TellTech(NotificationType.Info, TechBridges.DesksNow() ? "reallife_sup_note_offer" : "reallife_sup_note_offer_here",
                             Data("client", c.Name, "firm", firm.File.Name, "level", level, "fee", TechText.Cents(Level(c.Fee)),
                                  "days", SupportCatalogue.OfferDays.ToString(CultureInfo.InvariantCulture)),
                             TabFirms, pick);
                    break;
                case SupportDay.NoteGone:
                    TellTech(NotificationType.Info, "reallife_sup_note_gone", Data("client", c.Name, "firm", firm.File.Name), TabFirms, pick);
                    break;
                case SupportDay.NoteEnded:
                case SupportDay.NoteLost:
                case SupportDay.NoteShort:
                    firm.File.Reputation = TalentCatalogue.Clamp(firm.File.Reputation + SupportRules.NameFor(n.Kind), 0, 1000);
                    TellTech(n.Kind == SupportDay.NoteEnded ? NotificationType.Success : NotificationType.Warning,
                             n.Kind == SupportDay.NoteLost ? "reallife_sup_note_lost" : n.Kind == SupportDay.NoteEnded ? "reallife_sup_note_ended" : "reallife_sup_note_short",
                             Data("client", c.Name, "firm", firm.File.Name, "level", level), TabFirms, pick);
                    break;
            }
        }

        // The texts of the levels, the customer types, the orders of answering and the team's weeks: each key written whole, so the texts' checks find every one of them.
        private static readonly string[] LevelKeys = { "reallife_sup_level_0", "reallife_sup_level_1", "reallife_sup_level_2" };
        private static readonly string[] SegmentKeys = { "reallife_sup_seg_0", "reallife_sup_seg_1", "reallife_sup_seg_2" };
        private static readonly string[] PolicyKeys = { "reallife_sup_policy_0", "reallife_sup_policy_1", "reallife_sup_policy_2" };
        private static readonly string[] PolicyTradeKeys = { "reallife_sup_policy_0_trade", "reallife_sup_policy_1_trade", "reallife_sup_policy_2_trade" };
        private static readonly string[] ModeKeys = { "reallife_sup_mode_0", "reallife_sup_mode_1", "reallife_sup_mode_2" };
        private static readonly string[] ModeTradeKeys = { "reallife_sup_mode_0_trade", "reallife_sup_mode_1_trade", "reallife_sup_mode_2_trade" };

        internal static string LevelKey(int level) => LevelKeys[TalentCatalogue.Clamp(level, 0, LevelKeys.Length - 1)];

        internal static string SegmentKey(int segment) => SegmentKeys[TalentCatalogue.Clamp(segment, 0, SegmentKeys.Length - 1)];

        internal static string PolicyKey(int policy) => PolicyKeys[TalentCatalogue.Clamp(policy, 0, PolicyKeys.Length - 1)];

        internal static string PolicyTradeKey(int policy) => PolicyTradeKeys[TalentCatalogue.Clamp(policy, 0, PolicyTradeKeys.Length - 1)];

        internal static string ModeKey(int mode) => ModeKeys[TalentCatalogue.Clamp(mode, 0, ModeKeys.Length - 1)];

        internal static string ModeTradeKey(int mode) => ModeTradeKeys[TalentCatalogue.Clamp(mode, 0, ModeTradeKeys.Length - 1)];

        // The text of a reason a contract cannot be signed (SupportRules.CannotSign): the offer gone, run out, the firm full, or nobody to serve it.
        private static string WhyKey(string why)
        {
            switch (why)
            {
                case "late": return "reallife_sup_why_late";
                case "full": return "reallife_sup_why_full";
                case "nobody": return "reallife_sup_why_nobody";
                default: return "reallife_sup_why_gone";
            }
        }

        // ---------------------------------------------------------------- what the player does

        /// <summary>The support companies of the player's now, in the firms' order: their places.</summary>
        internal void SupportFirms(List<FirmPlace> into)
        {
            into.Clear();
            for (int i = 0; _supportOn && i < _firms.Count; i++)
            {
                if (_firms[i].File.K == FirmKind.Support)
                {
                    into.Add(_firms[i]);
                }
            }
        }

        // A product that takes support's say: on sale, not a game, of a firm that is not a support company.
        private bool SupportTakes(Product p) => _supportOn && p != null && p.Live && p.K != ProductKind.Game && FirmOf(p.Place) is FirmPlace f && f.File.K != FirmKind.Support;

        private SupportRec SupportRecFor(Product p) => SupportRules.Rec(_support, p.Id, Save.Day);

        private void SupportTidy(Product p)
        {
            SupportRec r = _support.RecOf(p.Id);
            if (r != null && SupportRules.IsDefault(r))
            {
                _support.Recs.Remove(r);
            }
        }

        /// <summary>Hands a product's support to a support company of the player's. False when it cannot be.</summary>
        internal bool SupportHand(int product, string place)
        {
            Product p = _supportOn ? _firmsFile.ProductOf(product) : null;
            FirmPlace to = FirmOf(place);
            if (!SupportTakes(p) || to == null || to.File.K != FirmKind.Support || to.Team.AgentDays == 0)
            {
                return false;
            }
            SupportRec r = SupportRecFor(p);
            if (r.Place == place)
            {
                return false;
            }
            r.Place = place;
            r.Since = Save.Day;
            r.Told = false;
            SupportChanged();
            return true;
        }

        /// <summary>Takes a product's support back to its own firm's team.</summary>
        internal bool SupportBack(int product)
        {
            Product p = _supportOn ? _firmsFile.ProductOf(product) : null;
            SupportRec r = p != null ? _support.RecOf(product) : null;
            if (r == null || r.Place.Length == 0)
            {
                return false;
            }
            r.Place = string.Empty;
            r.Since = Save.Day;
            r.Told = false;
            SupportTidy(p);
            SupportChanged();
            return true;
        }

        /// <summary>Sets a product's service level.</summary>
        internal bool SupportSetLevel(int product, int level)
        {
            Product p = _supportOn ? _firmsFile.ProductOf(product) : null;
            if (!SupportTakes(p))
            {
                return false;
            }
            SupportRec r = SupportRecFor(p);
            int l = TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1);
            if (r.Level != l)
            {
                r.Level = l;
                r.Since = Save.Day;
                r.Sat = Math.Min(r.Sat, SupportCatalogue.SatisfactionAim[l] + 100);
            }
            SupportTidy(p);
            SupportChanged();
            return true;
        }

        /// <summary>Puts a product on support only, or back into development.</summary>
        internal bool SupportSetOnly(int product, bool only)
        {
            Product p = _supportOn ? _firmsFile.ProductOf(product) : null;
            if (!SupportTakes(p))
            {
                return false;
            }
            SupportRec r = SupportRecFor(p);
            r.Only = only;
            r.Since = Save.Day;
            SupportTidy(p);
            SupportChanged();
            return true;
        }

        /// <summary>Sets who a support company answers first.</summary>
        internal bool SupportSetPolicy(string place, int policy)
        {
            FirmPlace f = _supportOn ? FirmOf(place) : null;
            if (f == null || f.File.K != FirmKind.Support)
            {
                return false;
            }
            _support.DeskAt(place, true).Policy = TalentCatalogue.Clamp(policy, 0, SupportCatalogue.Policies - 1);
            SupportChanged();
            return true;
        }

        /// <summary>
        /// Puts a support company's team on steady work, the queue or root causes for a week from today (the queue review's second step; the page's own while desk sessions are off).
        /// </summary>
        internal bool SupportSetMode(string place, int mode)
        {
            FirmPlace f = _supportOn ? FirmOf(place) : null;
            if (f == null || f.File.K != FirmKind.Support)
            {
                return false;
            }
            SupportDesk d = _support.DeskAt(place, true);
            d.Mode = TalentCatalogue.Clamp(mode, 0, SupportCatalogue.Modes - 1);
            d.ModeUntil = d.Mode == 0 ? 0 : Save.Day + SupportCatalogue.BoostDays;
            SupportChanged();
            return true;
        }

        /// <summary>The way to a support company's desk, where its review is held and its contracts are signed (the firms' own way to a desk).</summary>
        internal void SupportToDesk(string place)
        {
            if (IsSupportAt(place))
            {
                SectorDo(SectorAct.Desk, place, 0);
            }
        }

        /// <summary>The offers that wait at the player's support companies, for the Tech app's badge.</summary>
        internal int SupportWaiting() => SupportWaitingAt(null);

        /// <summary>The offers that wait at one support company (null: at all of them).</summary>
        internal int SupportWaitingAt(string place)
        {
            int n = 0;
            for (int i = 0; _supportOn && i < _support.Contracts.Count; i++)
            {
                n += _support.Contracts[i].Open && (place == null || _support.Contracts[i].Place == place) ? 1 : 0;
            }
            return n;
        }

        /// <summary>Signs an outside client's offer (a term of <see cref="SupportCatalogue.TermMonths"/>, and the level asked or another).</summary>
        internal bool SupportSign(int contract, int term, int level, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_sup_why_none";
            SupportContract c = _supportOn ? _support.ContractOf(contract) : null;
            FirmPlace f = c != null ? FirmOf(c.Place) : null;
            if (c == null || f == null)
            {
                return false;
            }
            string why = SupportRules.CannotSign(_support, c, f.Team.AgentDays, Save.Day);
            if (why != null)
            {
                key = WhyKey(why);
                return false;
            }
            SupportRules.Sign(c, term, level, Save.Day);
            key = "reallife_sup_note_signed";
            pairs = new[] { "client", c.Name, "firm", f.File.Name, "fee", TechText.Cents(Level(c.Fee)), "months", c.Months.ToString(CultureInfo.InvariantCulture) };
            TellTech(NotificationType.Success, key, Data(pairs), TabFirms, TechApp.FirmRow + f.File.Place);
            SupportChanged();
            return true;
        }

        /// <summary>Turns an outside client's offer down.</summary>
        internal bool SupportDecline(int contract)
        {
            SupportContract c = _supportOn ? _support.ContractOf(contract) : null;
            if (c == null || !c.Open)
            {
                return false;
            }
            SupportRules.Decline(c, Save.Day);
            SupportChanged();
            return true;
        }

        /// <summary>Ends a contract at work early: its served days are paid, the client leaves, the firm's name falls a little.</summary>
        internal bool SupportEnd(int contract)
        {
            SupportContract c = _supportOn ? _support.ContractOf(contract) : null;
            FirmPlace f = c != null ? FirmOf(c.Place) : null;
            if (c == null || !c.Running || f == null)
            {
                return false;
            }
            SupportRules.EndEarly(c, Save.Day);   // the days served are billed by the firm's next day, booked with the rest of its takings
            f.File.Reputation = TalentCatalogue.Clamp(f.File.Reputation - SupportCatalogue.NameEnded, 0, 1000);
            SupportChanged();
            return true;
        }

        // ---------------------------------------------------------------- the desk

        // The offer a desk session is about at a support company: the one the player picked on the firm's page while it is open, else the one that runs out first.
        private SupportContract SupportLead(string place)
        {
            SupportContract lead = _supportOn ? _support.ContractOf(_supOfferPick) : null;
            if (lead != null && lead.Open && lead.Place == place)
            {
                return lead;
            }
            lead = null;
            for (int i = 0; _supportOn && i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place == place && c.Open && (lead == null || c.OfferEnd < lead.OfferEnd))
                {
                    lead = c;
                }
            }
            return lead;
        }

        private bool IsSupportAt(string place) => _supportOn && FirmOf(place) is FirmPlace f && f.File.K == FirmKind.Support;

        /// <summary>Why the queue review cannot be held at a place (a text key), or null.</summary>
        internal string SupportQueueBlocked(string place) => IsSupportAt(place) ? null : "reallife_sup_desk_why_none";

        /// <summary>Why the contract talks cannot be held (a text key), or null while an offer waits.</summary>
        internal string SupportTalksBlocked(string place) => !IsSupportAt(place) ? "reallife_sup_desk_why_none" : SupportLead(place) != null ? null : "reallife_sup_desk_why_offer";

        /// <summary>Why the contract talks cannot begin with the choices made (a text key), or null: what the firm cannot sign is refused before the time is sat, not at its end.</summary>
        internal string SupportTalksRefuses(string place, int[] choices)
        {
            SupportContract c = IsSupportAt(place) ? SupportLead(place) : null;
            if (c == null || choices == null || choices.Length < 3 || choices[2] != 0)
            {
                return null;
            }
            string why = SupportRules.CannotSign(_support, c, FirmOf(place).Team.AgentDays, Save.Day);
            return why != null ? WhyKey(why) : null;
        }

        /// <summary>
        /// The sound choice of the talks' steps, taken for the player where the panel cannot be shown (a Going Public session): a year at the level the client asked, signed where the firm can
        /// sign it and its team has the time to keep to the level beside its other work, else left waiting.
        /// </summary>
        internal int SupportTalksPick(string place, int step)
        {
            if (step < 2)
            {
                return step == 0 ? 1 : 0;
            }
            SupportContract c = IsSupportAt(place) ? SupportLead(place) : null;
            return c != null && SupportRules.CannotSign(_support, c, FirmOf(place).Team.AgentDays, Save.Day) == null && SupportRules.Keeps(SupportPoolAt(place), c) ? 0 : 2;
        }

        internal string SupportTalksSubject(string place)
        {
            SupportContract c = SupportLead(place);
            return c == null ? string.Empty : TechText.Fill("reallife_sup_desk_talks_subject", "client", c.Name, "level", TechText.T(LevelKey(c.Level)),
                                                              "fee", TechText.Cents(Level(SupportRules.FeeNow(c))));
        }

        /// <summary>
        /// The sound choice of the queue review's steps, as a manager who holds it judges: the order of answering is left as the owner set it, and the team is put on the queue while tickets
        /// go unanswered, on root causes while it keeps up and has engineers, and left steady otherwise.
        /// </summary>
        internal int SupportQueuePick(string place, int step)
        {
            if (!IsSupportAt(place))
            {
                return 0;
            }
            SupportDesk d = _support.DeskAt(place, false);
            if (step == 0)
            {
                return d != null ? d.Policy : SupportCatalogue.PolicyType;
            }
            SupportFreshen();
            FirmPlace f = FirmOf(place);
            return SupportRules.ModeFor(_supDay.Pools.TryGetValue(place, out SupportPool pool) ? pool : null, f.Team);
        }

        /// <summary>
        /// The queue review held: who the pool answers first (0 customer type, 1 all alike, 2 people first) and what the team is put on for a week (0 steady, 1 the queue, 2 root causes).
        /// </summary>
        internal bool SupportQueueSession(string place, int[] choices, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_sup_desk_why_none";
            FirmPlace f = IsSupportAt(place) ? FirmOf(place) : null;
            if (f == null)
            {
                return false;
            }
            int policy = choices != null && choices.Length > 0 ? choices[0] : 0, mode = choices != null && choices.Length > 1 ? choices[1] : 0;
            SupportDesk d = _support.DeskAt(place, true);
            d.Policy = TalentCatalogue.Clamp(policy, 0, SupportCatalogue.Policies - 1);
            d.Mode = TalentCatalogue.Clamp(mode, 0, SupportCatalogue.Modes - 1);
            d.ModeUntil = d.Mode == 0 ? 0 : Save.Day + SupportCatalogue.BoostDays;
            d.Reviewed = Save.Day;
            key = "reallife_sup_desk_reviewed";
            pairs = new[] { "firm", f.File.Name, "policy", TechText.T(PolicyKey(d.Policy)), "mode", TechText.T(ModeKey(d.Mode)) };
            SupportChanged();
            return true;
        }

        /// <summary>
        /// The contract talks held: the term (0 six months, 1 a year, 2 two years), the level (0 as asked, 1 a step up, 2 a step down) and whether the firm signs (0 sign, 1 turn the
        /// client down, 2 leave the offer waiting).
        /// </summary>
        internal bool SupportTalksSession(string place, int[] choices, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_sup_desk_why_offer";
            SupportContract c = IsSupportAt(place) ? SupportLead(place) : null;
            if (c == null)
            {
                return false;
            }
            int term = choices != null && choices.Length > 0 ? choices[0] : 1, step = choices != null && choices.Length > 1 ? choices[1] : 0;
            int pass = choices != null && choices.Length > 2 ? choices[2] : 0;
            if (pass == 2)
            {
                key = "reallife_sup_desk_later";
                pairs = new[] { "client", c.Name };
                return true;   // the offer waits as it was
            }
            if (pass == 1)
            {
                SupportRules.Decline(c, Save.Day);
                key = "reallife_sup_desk_passed";
                pairs = new[] { "client", c.Name, "provider", SupportRules.ProviderName(c.LostTo) };
                SupportChanged();
                return true;
            }
            return SupportSign(c.Id, term, SupportRules.LevelStep(c.Level, step), out key, out pairs);
        }
    }
}
