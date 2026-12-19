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

        private SupportFile _support;
        private bool _supportOn;
        private readonly SupportDay _supDay = new SupportDay();
        private readonly List<SupportProvider> _supProviders = new List<SupportProvider>(8);
        private readonly List<int> _supWentBack = new List<int>(2);
        private readonly Dictionary<string, long> _supSums = new Dictionary<string, long>(8, StringComparer.Ordinal);
        private readonly SupportCard _supCard = new SupportCard();
        private int _supPickFor = -1, _supPickAt;             // the provider the product card offers: not saved
        private string _supOfferFor = string.Empty;           // the firm the offer, the term and the contract picked belong to
        private int _supOfferAt, _supTermAt = 1, _supRunAt;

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
                file.Seed = Math.Max(1, Math.Abs(unchecked(_firmsFile.Seed * 17 + 5)));   // from the firms' seed: a reload gives the same offers
            }
            _support = file;
            _supportOn = true;
            _supPickFor = -1;
            CatchUpMoves(MoveRules.PartSupport);
            SupportProviders();
            _supWentBack.Clear();
            int mended = SupportRules.Mend(_support, _firmsFile, _supProviders, Save.Day, _supWentBack);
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
            _supportOn = false;
            _support = null;
            _supDay.Handled.Clear();
            _supDay.Pools.Clear();
            _supPickFor = -1;
        }

        private void WriteSupport(Dictionary<string, string> data)
        {
            if (_support != null && data != null)
            {
                data[SupportStore.Key] = SupportStore.Write(_support);
            }
        }

        // ---------------------------------------------------------------- what the firms' day asks

        /// <summary>What a product's day is handed of its support: nothing (the sale goes as it always did) unless the player gave it a service level, a support company or support only.</summary>
        internal Handled SupportHandled(int product) => _supportOn && _supDay.Handled.TryGetValue(product, out Handled h) ? h : default(Handled);

        /// <summary>True for a product on support only: it is given no engineering time and no testing, and its makers' points go to the firm's other products.</summary>
        internal bool SupportOnly(int product)
        {
            SupportRec r = _supportOn ? _support.RecOf(product) : null;
            return r != null && r.Only;
        }

        // The firms that can answer customers today: every support company, and every maker with a product at a service level of its own team's.
        private void SupportProviders()
        {
            _supProviders.Clear();
            for (int i = 0; i < _firms.Count; i++)
            {
                FirmPlace f = _firms[i];
                if (f.File.K == FirmKind.Support)
                {
                    _supProviders.Add(new SupportProvider { Place = f.File.Place, Support = true, Crew = f.Crew, Name = f.File.Reputation });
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
                _supProviders.Add(new SupportProvider { Place = f.File.Place, Support = false, Crew = f.Crew, Name = f.File.Reputation });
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
        /// The support companies' part of a game day, before the firms sell: offers lapse and are made, the pool is shared out, each product's cover and satisfaction are worked, and the money
        /// between the firms is booked (the maker's fee and the support company's recharge, the customers' charge) with the day's outside bills and notices.
        /// </summary>
        private void SupportBegin(int day)
        {
            _supDay.Handled.Clear();
            if (!_supportOn || _support == null)
            {
                return;
            }
            using var support = HotSpots.Time(HotDaySupport);
            SupportProviders();
            _supWentBack.Clear();
            SupportRules.Mend(_support, _firmsFile, _supProviders, day, _supWentBack);
            for (int i = 0; i < _supWentBack.Count; i++)
            {
                Product p = _firmsFile.ProductOf(_supWentBack[i]);
                if (p != null)
                {
                    TellTech(NotificationType.Warning, "reallife_sup_note_back", Data("product", p.Name), TabProducts, TechApp.ProductRow + p.Id);
                }
            }
            SupportRules.Offers(_support, _sectorOn ? _sector : null, _supProviders, day, _supDay);
            SupportRules.Run(_support, _firmsFile, _supProviders, day, _supDay);
            _support.LastDay = day;
            int dated = day - 1;
            _supSums.Clear();
            for (int i = 0; i < _supDay.Fees.Count; i++)
            {
                SupportDay.Fee fee = _supDay.Fees[i];
                string key = fee.Maker + "|" + fee.Provider;
                _supSums.TryGetValue(key, out long sum);
                _supSums[key] = sum + fee.Cents;
            }
            foreach (KeyValuePair<string, long> pair in _supSums)
            {
                int bar = pair.Key.IndexOf('|');
                FirmPlace maker = FirmOf(pair.Key.Substring(0, bar)), provider = FirmOf(pair.Key.Substring(bar + 1));
                long cents = Level(pair.Value);
                if (maker == null || provider == null || cents <= 0)
                {
                    continue;
                }
                SupportGame.Fee(cents, maker.Reg, maker.File.Name, provider.Reg, provider.File.Name, dated);
                provider.Booked += cents;
                provider.BookedSelf += cents;
            }
            _supSums.Clear();
            for (int i = 0; i < _supDay.Charges.Count; i++)
            {
                SupportDay.Charge c = _supDay.Charges[i];
                _supSums.TryGetValue(c.Maker, out long sum);
                _supSums[c.Maker] = sum + c.Cents;
            }
            foreach (KeyValuePair<string, long> pair in _supSums)
            {
                FirmPlace maker = FirmOf(pair.Key);
                long cents = Level(pair.Value);
                if (maker == null || cents <= 0)
                {
                    continue;
                }
                SupportGame.Charge(cents, maker.Reg, maker.File.Name, dated);
                maker.Booked += cents;
            }
            for (int i = 0; i < _supDay.Bills.Count; i++)
            {
                SupportDay.Bill b = _supDay.Bills[i];
                FirmPlace provider = FirmOf(b.Place);
                SupportContract c = _support.ContractOf(b.Contract);
                if (provider != null && c != null)
                {
                    long cents = Level(b.Cents);
                    provider.Today += cents;   // an outside client's fee is the firm's takings as any contract's is
                    if ((c.Told & SupportContract.ToldEnd) == 0 && Verbose)
                    {
                        Logger?.Info("Tech: support contract " + c.Id + " billed " + TechText.Cents(cents) + " to " + c.Name + " on day " + day + ".");
                    }
                }
            }
            for (int i = 0; i < _supDay.Notes.Count; i++)
            {
                SupportNote(_supDay.Notes[i], day);
            }
            if (Verbose)
            {
                Logger?.Info("Tech check (support, day " + day + "): " + _supProviders.Count + " provider(s), " + _supDay.Handled.Count + " product(s) answered, " + _supDay.Fees.Count + " fee(s), "
                             + _supDay.Bills.Count + " bill(s), " + _supDay.Notes.Count + " notice(s): PASS");
            }
        }

        // One notice of the day: a contract that ended, was lost or runs short. A firm's name moves with it.
        private void SupportNote(SupportDay.Note n, int day)
        {
            SupportContract c = _support.ContractOf(n.Contract);
            FirmPlace firm = FirmOf(n.Place);
            if (c == null || firm == null)
            {
                return;
            }
            int name = SupportRules.NameFor(n.Kind);
            firm.File.Reputation = TalentCatalogue.Clamp(firm.File.Reputation + name, 0, 1000);
            string key = n.Kind == SupportDay.NoteLost ? "reallife_sup_note_lost" : n.Kind == SupportDay.NoteEnded ? "reallife_sup_note_ended" : "reallife_sup_note_short";
            NotificationType type = n.Kind == SupportDay.NoteEnded ? NotificationType.Success : NotificationType.Warning;
            TellTech(type, key, Data("client", c.Name, "firm", firm.File.Name, "level", TechText.T(LevelKey(c.Level))), TabFirms, TechApp.FirmRow + firm.File.Place);
        }

        internal static string LevelKey(int level) => "reallife_sup_level_" + TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1).ToString(CultureInfo.InvariantCulture);

        internal static string SegmentKey(int segment) => "reallife_sup_seg_" + TalentCatalogue.Clamp(segment, 0, 2).ToString(CultureInfo.InvariantCulture);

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
            if (!SupportTakes(p) || to == null || to.File.K != FirmKind.Support || to.Crew.Agents == 0)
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
            if (r.Level == SupportCatalogue.Basic)
            {
                r.Level = SupportCatalogue.Standard;   // a hand-over is for better service than the maker's own team gave: standard unless the player says otherwise
            }
            ChangedTech();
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
            SupportTidy(p);
            ChangedTech();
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
            ChangedTech();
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
            ChangedTech();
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
            ChangedTech();
            return true;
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
            _supDay.Pools.TryGetValue(c.Place, out SupportPool pool);
            string why = SupportRules.CannotSign(_support, c, pool ?? new SupportPool { Agents = f.Crew.Agents }, Save.Day);
            if (why != null)
            {
                key = "reallife_sup_why_" + why;
                return false;
            }
            SupportRules.Sign(c, term, level, Save.Day);
            key = "reallife_sup_note_signed";
            pairs = new[] { "client", c.Name, "firm", f.File.Name, "fee", TechText.Cents(Level(c.Fee)), "months", c.Months.ToString(CultureInfo.InvariantCulture) };
            TellTech(NotificationType.Success, key, Data(pairs), TabFirms, TechApp.FirmRow + f.File.Place);
            ChangedTech();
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
            SupportRules.Decline(c);
            ChangedTech();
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
            long owed = SupportRules.EndEarly(c, Save.Day);
            f.Today += Level(owed);
            f.File.Reputation = TalentCatalogue.Clamp(f.File.Reputation - SupportCatalogue.NameEnded, 0, 1000);
            ChangedTech();
            return true;
        }

        // ---------------------------------------------------------------- the desk

        // The offer a desk session is about at a support company: its oldest open offer.
        private SupportContract SupportLead(string place)
        {
            SupportContract lead = null;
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
        internal string SupportTalksBlocked(string place) => SupportLead(place) != null ? null : "reallife_sup_desk_why_offer";

        internal string SupportTalksSubject(string place)
        {
            SupportContract c = SupportLead(place);
            return c == null ? string.Empty : TechText.Fill("reallife_sup_desk_talks_subject", "client", c.Name, "level", TechText.T(LevelKey(c.Level)), "fee", TechText.Cents(Level(c.Fee)));
        }

        /// <summary>The queue review held: who the pool answers first (0 customer type, 1 all alike, 2 people first) and what the team is put on for a week (0 steady, 1 the queue, 2 root causes).</summary>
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
            d.Mode = TalentCatalogue.Clamp(mode, 0, 2);
            d.ModeUntil = d.Mode == 0 ? 0 : Save.Day + SupportCatalogue.BoostDays;
            d.Reviewed = Save.Day;
            key = "reallife_sup_desk_reviewed";
            pairs = new[] { "firm", f.File.Name, "policy", TechText.T("reallife_sup_policy_" + d.Policy.ToString(CultureInfo.InvariantCulture)),
                            "mode", TechText.T("reallife_sup_mode_" + d.Mode.ToString(CultureInfo.InvariantCulture)) };
            ChangedTech();
            return true;
        }

        /// <summary>The contract talks held: the term (0 six months, 1 a year, 2 two years), the level (0 as asked, 1 a step up, 2 a step down) and whether the firm signs at all (0 sign, 1 pass).</summary>
        internal bool SupportTalksSession(string place, int[] choices, out string key, out string[] pairs)
        {
            pairs = Array.Empty<string>();
            key = "reallife_sup_desk_why_offer";
            SupportContract c = SupportLead(place);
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
                SupportRules.Decline(c);
                key = "reallife_sup_desk_passed";
                pairs = new[] { "client", c.Name };
                ChangedTech();
                return true;
            }
            int level = TalentCatalogue.Clamp(c.Level + (step == 1 ? 1 : step == 2 ? -1 : 0), 0, SupportCatalogue.Levels - 1);
            return SupportSign(c.Id, term, level, out key, out pairs);
        }
    }
}
