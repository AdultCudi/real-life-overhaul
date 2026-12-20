using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the support companies show and answer on the screens: the support card of a product, the card of a support company's own page and the card of the city's other providers. Both
    /// interfaces draw the same data (<see cref="SupportCard"/>); a press is <see cref="SupportAct"/> and the page is written again. A contract is signed at the firm's desk while desk
    /// sessions run (the card shows the way there), and on the card itself while they are off, as the firms' other deals are. COST: lines are written only when a page is written or a
    /// button pressed; nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private static readonly CultureInfo Inv2 = CultureInfo.InvariantCulture;
        private readonly List<FirmPlace> _supFirms = new List<FirmPlace>(4);
        private readonly int[] _supCompanies = new int[SupportCatalogue.RivalProviders.Length], _supProducts = new int[SupportCatalogue.RivalProviders.Length];
        private const int PageRows = 6;

        // Thousandths as a per cent with one decimal where it has one: "92.5%".
        private static string Tenth(int thousandths) => (thousandths / 10f).ToString("0.#", Inv2) + "%";

        // Tenths of a person as a figure: "2.4".
        private static string Heads(long tenths) => (tenths / 10).ToString(Inv2) + "." + (tenths % 10).ToString(Inv2);

        // ---------------------------------------------------------------- the product's card

        /// <summary>True when a product's page has the support card.</summary>
        internal bool SupportCardFor(Product p) => SupportTakes(p);

        /// <summary>The support card of a product, written into the director's own (the same object each call). Not shown for a product that takes none.</summary>
        internal SupportCard SupportProductCard(Product p)
        {
            SupportCard card = _supCard;
            card.Clear();
            if (!SupportTakes(p))
            {
                return card;
            }
            SupportFreshen();
            FirmPlace maker = FirmOf(p.Place);
            SupportRec r = _support.RecOf(p.Id);
            int level = r != null ? r.Level : SupportCatalogue.Basic;
            bool only = r != null && r.Only;
            string place = r != null ? r.Place : string.Empty;
            FirmPlace provider = place.Length > 0 ? FirmOf(place) : null;
            // a support company whose business was not read this time is held as it is (FirmsKeep): the product is still with it, by the name the firms' file keeps
            string with = provider != null ? provider.File.Name : place.Length > 0 ? _firmsFile.FirmAt(place)?.Name : null;
            bool handed = !string.IsNullOrEmpty(with);
            card.Shown = true;
            card.Title = "reallife_sup_card_title";
            card.Subject = p.Id.ToString(Inv2);
            SupportFirms(_supFirms);
            card.Say(handed ? "reallife_sup_card_with" : "reallife_sup_card_own", ViewTone.Plain, "firm", handed ? with : maker.File.Name);
            FirmPlace picked = null;
            if (_supFirms.Count > 0)
            {
                if (_supPickFor != p.Id)
                {
                    _supPickFor = p.Id;
                    _supPickAt = provider != null ? Math.Max(0, _supFirms.IndexOf(provider)) : 0;
                }
                _supPickAt = TalentCatalogue.Clamp(_supPickAt, 0, _supFirms.Count - 1);
                picked = _supFirms[_supPickAt];
                var names = new string[_supFirms.Count];
                for (int k = 0; k < names.Length; k++)
                {
                    names[k] = _supFirms[k].File.Name;
                }
                card.Step(TechText.T("reallife_sup_card_pick"), SupportActs.PickProvider, _supPickAt, names);
                if (picked != provider && picked.Team.AgentDays == 0)
                {
                    card.Say("reallife_sup_card_noagents", ViewTone.Warn, "firm", picked.File.Name);
                }
            }
            else
            {
                card.Say("reallife_sup_card_none", ViewTone.Plain);
            }
            Handled h = SupportHandled(p.Id);
            _supDay.Pools.TryGetValue(provider != null ? place : p.Place, out SupportPool pool);
            int cut = pool != null && pool.Day >= 0 ? pool.Cut : 0;
            long ticketsMilli = FirmsRules.TicketsMilli(p);
            card.Say("reallife_sup_card_level", ViewTone.Plain, "level", TechText.T(LevelKey(level)), "charge", TechText.Cents(Level(SupportRules.ChargeMonth(p, level))),
                     "share", TechText.Mille(SupportCatalogue.ChargeMille[level]), "aim", TechText.Mille(SupportCatalogue.SatisfactionAim[level]));
            card.Step(TechText.T("reallife_sup_card_level_label"), SupportActs.Level, level, TechText.T(LevelKey(0)), TechText.T(LevelKey(1)), TechText.T(LevelKey(2)));
            card.Say("reallife_sup_card_needs", ViewTone.Plain, "tickets", TechText.Whole(ticketsMilli / 1000), "level", TechText.T(LevelKey(level)),
                     "agents", Heads(SupportRules.AgentTenths(SupportRules.Demand(ticketsMilli, level, cut))),
                     "managers", Heads(SupportRules.ManagerTenths(p.Users, p.Segment, level)));
            if (h.Active)
            {
                card.Say("reallife_sup_card_cover", h.Cover >= SupportCatalogue.ProductFine ? ViewTone.Good : h.Cover >= SupportCatalogue.ProductShort ? ViewTone.Warn : ViewTone.Bad,
                         "cover", TechText.Mille(h.Cover), "sat", TechText.Mille(h.Sat));
                int churn = (int)SupportRules.Churn(1000, h);
                card.Say("reallife_sup_card_churn", churn > 1000 ? ViewTone.Warn : churn < 1000 ? ViewTone.Good : ViewTone.Plain, "churn", Tenth(churn));
            }
            else
            {
                card.Say("reallife_sup_card_tickets", ViewTone.Plain, "need", TechText.Whole(FirmsRules.SupportNeeded(p)), "have", FirmsRules.PeopleText(maker.Crew.SupportDays));
            }
            if (provider != null)
            {
                card.Say("reallife_sup_card_fee", ViewTone.Plain, "fee", TechText.Cents(Level(SupportRules.BillMonth(p, level, cut))), "firm", provider.File.Name, "maker", maker.File.Name);
            }
            if (only)
            {
                card.Say("reallife_sup_card_only", ViewTone.Warn, "product", p.Name, "churn", Tenth(SupportCatalogue.OnlyChurn - 1000));
            }
            if (picked != null && picked != provider)
            {
                card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_hand", Act = SupportActs.Hand, Arg = _supPickAt, Enabled = picked.Team.AgentDays > 0 });
            }
            if (handed)
            {
                card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_back", Act = SupportActs.Back });
            }
            card.Buttons.Add(new SupportButton { Key = only ? "reallife_sup_button_develop" : "reallife_sup_button_only", Act = SupportActs.Only, Arg = only ? 0 : 1 });
            return card;
        }

        // ---------------------------------------------------------------- a support company's card

        /// <summary>True when a firm's page has the support card: it is a support company and the part runs.</summary>
        internal bool SupportFirmCardFor(string place) => IsSupportAt(place);

        /// <summary>True for a support company, whether the part runs or not: its page is the support page (with the part off it says so, as the firm answers nobody then).</summary>
        internal bool SupportPageFor(FirmPlace firm) => firm != null && firm.File.K == FirmKind.Support;

        /// <summary>A support company's pool as it stands, for a page; null before a team is read or with the part off.</summary>
        internal SupportPool SupportPoolAt(string place)
        {
            if (!IsSupportAt(place))
            {
                return null;
            }
            SupportFreshen();
            return _supDay.Pools.TryGetValue(place, out SupportPool pool) && pool.Day >= 0 ? pool : null;
        }

        /// <summary>What a support company billed the player's own firms in the last thirty days, cents: its page's figure, never takings.</summary>
        internal long SupportBilled30(string place)
        {
            SupportDesk d = _supportOn ? _support.DeskAt(place, false) : null;
            return d != null ? d.In30 : 0;
        }

        /// <summary>
        /// What to do next at a support company, always said, and what the button beside it asks (0 for none; <see cref="SupportActs.Roles"/> or <see cref="SupportActs.Desk"/>): the first
        /// thing in the way, in the order a new firm meets them.
        /// </summary>
        internal ViewLine SupportNext(FirmPlace f, out int act)
        {
            act = 0;
            if (f == null || !_supportOn)
            {
                return new ViewLine { Key = "reallife_sup_next_off", Tone = ViewTone.Warn, Pairs = Array.Empty<string>() };
            }
            string place = f.File.Place;
            if (f.People == 0)
            {
                act = SupportActs.Roles;
                return new ViewLine { Key = "reallife_tech_mkt_next_hire_first", Tone = ViewTone.Bad, Pairs = new[] { "roles", TechText.T(SectorViews.FirstRoles((int)FirmKind.Support)) } };
            }
            if (f.Team.AgentDays == 0)
            {
                act = SupportActs.Roles;
                return new ViewLine { Key = "reallife_sup_firm_nobody", Tone = ViewTone.Bad, Pairs = Array.Empty<string>() };
            }
            bool desks = TechBridges.DesksNow();
            SupportContract lead = SupportLead(place);
            if (lead != null)
            {
                act = desks ? SupportActs.Desk : 0;
                return new ViewLine
                {
                    Key = desks ? "reallife_sup_next_offer" : "reallife_sup_next_offer_here", Tone = ViewTone.Good,
                    Pairs = new[] { "client", lead.Name, "firm", f.File.Name, "days", Math.Max(0, lead.OfferEnd - Save.Day).ToString(Inv2) }
                };
            }
            if (desks && SupportReviewDue(place, out _))
            {
                act = SupportActs.Desk;
                return new ViewLine { Key = "reallife_tech_mkt_next_desk", Tone = ViewTone.Plain, Pairs = new[] { "session", TechText.T("reallife_sup_queue_title"), "firm", f.File.Name } };
            }
            SupportPool pool = SupportPoolAt(place);
            if (pool == null || pool.Demand <= 0)
            {
                return new ViewLine { Key = "reallife_sup_next_idle", Tone = ViewTone.Plain, Pairs = Array.Empty<string>() };
            }
            if (pool.Cover < SupportCatalogue.ProductFine)
            {
                act = SupportActs.Roles;
                return new ViewLine { Key = "reallife_sup_next_short", Tone = ViewTone.Warn, Pairs = new[] { "cover", TechText.Mille(pool.Cover) } };
            }
            return new ViewLine { Key = "reallife_sup_next_fine", Tone = ViewTone.Plain, Pairs = Array.Empty<string>() };
        }

        /// <summary>
        /// A support company's team plan as a section of its page (SupportPlanViews): the people at work a day its tickets need, or a number the player wants to be ready for, beside who was at
        /// work on the team's last day at work. The number is kept with the firm as a product's pace is (<see cref="SetWant"/>). Null at any other firm and with the part off.
        /// </summary>
        internal ViewSection SupportPlanSection(string place, IStudioFormat fmt)
        {
            FirmPlace f = IsSupportAt(place) ? FirmOf(place) : null;
            return f != null ? SupportPlanViews.Section(SupportRules.Plan(f.Team, SupportPoolAt(place), f.File.Want), fmt) : null;
        }

        // True while the weekly queue review waits for the owner at the desk: never held, or a week since, and no manager holding it. Days: until the next one is due.
        private bool SupportReviewDue(string place, out int days)
        {
            days = 0;
            if (!TechBridges.DeskRecordAt(place, SupportCatalogue.QueueSession, out int held, out bool delegated))
            {
                return false;
            }
            days = held < 0 ? 0 : Math.Max(0, held + SupportCatalogue.BoostDays - Save.Day);
            return !delegated && days == 0;
        }

        /// <summary>
        /// What the owner's own day at a desk of a support company counts as: an agent's (IT support) or an account manager's (a senior seller), as the firm's own people count; or what
        /// is missing. Null while the owner's standing cannot be read.
        /// </summary>
        internal ViewLine SupportOwnLine(FirmPlace f)
        {
            if (f == null || f.Reg == null)
            {
                return null;
            }
            if (!Settings.CareersOwn)
            {
                return new ViewLine { Key = "reallife_tech_own_page_off", Tone = ViewTone.Warn, Pairs = Array.Empty<string>() };
            }
            if (!TechBridges.OwnerAt(f.Reg.businessTypeName, out OwnerStanding s, out string why, out _))
            {
                return new ViewLine { Key = why == "reallife_tech_own_why_none" ? "reallife_sup_own_none" : "reallife_tech_own_page_off", Tone = ViewTone.Warn, Pairs = Array.Empty<string>() };
            }
            bool manager = s.Role == TalentCatalogue.AccountManager;
            return new ViewLine
            {
                Key = manager ? "reallife_sup_own_manager" : "reallife_sup_own_agent", Tone = ViewTone.Plain,
                Pairs = new[] { "role", TechText.Role(s.Role), "tickets", FirmsCatalogue.TicketsPerPerson.ToString(Inv2) }
            };
        }

        /// <summary>The card of a support company: what to do next, its team, its pool by customer type, its money, who it answers first, its products, its contracts and the offers waiting.</summary>
        internal SupportCard SupportFirmCard(string place)
        {
            SupportCard card = _supCard;
            card.Clear();
            FirmPlace f = IsSupportAt(place) ? FirmOf(place) : null;
            if (f == null)
            {
                return card;
            }
            SupportFreshen();
            card.Shown = true;
            card.Title = "reallife_sup_firm_title";
            card.Subject = place;
            Crew c = f.Team;
            int day = Save.Day;
            bool desks = TechBridges.DesksNow();
            SupportDesk desk = _support.DeskAt(place, false);
            int policy = desk != null ? desk.Policy : SupportCatalogue.PolicyType;
            _supDay.Pools.TryGetValue(place, out SupportPool pool);
            bool asked = pool != null && pool.Day >= 0 && pool.Demand > 0;
            card.Lines.Add(SupportNext(f, out int next));
            card.Say("reallife_sup_firm_team", c.AgentDays == 0 ? ViewTone.Warn : ViewTone.Plain, "agents", FirmsRules.PeopleText(c.AgentDays), "leads", FirmsRules.PeopleText(c.LeadDays),
                     "fixers", FirmsRules.PeopleText(c.FixerDays), "managers", FirmsRules.PeopleText(c.ManagerDays));
            if (asked)
            {
                card.Say("reallife_sup_firm_pool", pool.Cover >= SupportCatalogue.ProductFine ? ViewTone.Good : pool.Cover >= SupportCatalogue.ProductShort ? ViewTone.Warn : ViewTone.Bad,
                         "capacity", TechText.Whole(pool.Capacity / 1000), "demand", TechText.Whole(pool.Demand / 1000), "cover", TechText.Mille(pool.Cover));
                for (int s = 2; s >= 0; s--)
                {
                    if (pool.SegDemand[s] > 0)
                    {
                        card.Say("reallife_sup_firm_seg", ViewTone.Plain, "who", TechText.T(SegmentKey(s)), "demand", TechText.Whole(pool.SegDemand[s] / 1000),
                                 "cover", TechText.Mille(pool.CoverOf(s)));
                    }
                }
                if (pool.AccountCover < 1000)
                {
                    card.Say("reallife_sup_firm_accounts", ViewTone.Warn, "cover", TechText.Mille(pool.AccountCover), "floor", TechText.Mille(1000 - SupportCatalogue.AccountFloor));
                }
                if (pool.FixerDays > 0)
                {
                    card.Say("reallife_sup_firm_cut", ViewTone.Plain, "cut", TechText.Mille(pool.Cut));
                }
                card.Say("reallife_sup_firm_money", ViewTone.Plain, "fees", TechText.Cents(Level(pool.FeesIn)), "outside", TechText.Cents(Level(pool.OutsideIn)));
            }
            else if (c.AgentDays > 0)
            {
                card.Say("reallife_sup_firm_idle", ViewTone.Plain, "capacity", TechText.Whole(SupportRules.Capacity(c, SupportCatalogue.ModeSteady) / 1000));
            }
            card.Say("reallife_sup_firm_month", ViewTone.Plain, "outside", TechText.Cents(f.File.Revenue30), "inside", TechText.Cents(desk != null ? desk.In30 : 0));
            ViewLine own = SupportOwnLine(f);
            if (own != null)
            {
                card.Lines.Add(own);
            }
            card.Say("reallife_sup_firm_policy", ViewTone.Plain, "policy", TechText.T(PolicyKey(policy)), "how", TechText.T(PolicyTradeKey(policy)));
            card.Step(TechText.T("reallife_sup_firm_policy_label"), SupportActs.Policy, policy, TechText.T("reallife_sup_policy_0"), TechText.T("reallife_sup_policy_1"),
                      TechText.T("reallife_sup_policy_2"));
            int mode = desk != null && day < desk.ModeUntil ? desk.Mode : SupportCatalogue.ModeSteady;   // the days that are still to be worked that way
            if (mode != SupportCatalogue.ModeSteady)
            {
                card.Say("reallife_sup_firm_mode", ViewTone.Plain, "mode", TechText.T(ModeKey(mode)), "days", (desk.ModeUntil - day).ToString(Inv2));
            }
            bool atDesk = next == SupportActs.Desk;
            if (desks)
            {
                // the review is held at the desk, by the owner or a manager: the page says when
                bool due = SupportReviewDue(place, out int days);
                TechBridges.DeskRecordAt(place, SupportCatalogue.QueueSession, out _, out bool delegated);
                card.Say(delegated ? "reallife_sup_firm_review_manager" : due ? "reallife_sup_firm_review_due" : "reallife_sup_firm_review_next", due ? ViewTone.Warn : ViewTone.Plain,
                         "days", days.ToString(Inv2));
                atDesk |= due;
            }
            else
            {
                // no desk sessions: the week's work is set here
                card.Say(ModeTradeKey(mode), ViewTone.Plain);
                card.Step(TechText.T("reallife_sup_firm_mode_label"), SupportActs.Mode, mode, TechText.T("reallife_sup_mode_0"), TechText.T("reallife_sup_mode_1"), TechText.T("reallife_sup_mode_2"));
            }
            ProductLines(card, place);
            atDesk |= ContractLines(card, place, f, desks);
            if (atDesk)
            {
                card.Buttons.Insert(0, new SupportButton { Key = "reallife_tech_mkt_button_desk", Act = SupportActs.Desk });
            }
            if (next == SupportActs.Roles)
            {
                card.Buttons.Insert(0, new SupportButton { Key = "reallife_tech_mkt_button_roles", Act = SupportActs.Roles });
            }
            return card;
        }

        private void ProductLines(SupportCard card, string place)
        {
            int shown = 0, more = 0;
            for (int i = 0; i < _support.Recs.Count; i++)
            {
                SupportRec r = _support.Recs[i];
                if (r.Place != place)
                {
                    continue;
                }
                Product p = _firmsFile.ProductOf(r.Product);
                if (p == null)
                {
                    continue;
                }
                if (shown++ >= PageRows)
                {
                    more++;
                    continue;
                }
                FirmPlace maker = FirmOf(p.Place);
                ViewTone tone = r.Cover < SupportCatalogue.ProductShort ? ViewTone.Bad : r.Cover < SupportCatalogue.ProductFine ? ViewTone.Warn : ViewTone.Plain;
                card.Say("reallife_sup_firm_product", tone, "product", p.Name,
                         "firm", maker != null ? maker.File.Name : string.Empty, "level", TechText.T(LevelKey(r.Level)), "who", TechText.T(SegmentKey(p.Segment)),
                         "cover", TechText.Mille(r.Cover), "sat", TechText.Mille(r.Sat));
            }
            if (more > 0)
            {
                card.Say("reallife_sup_firm_more", ViewTone.Plain, "count", more.ToString(Inv2));
            }
            if (shown == 0)
            {
                card.Say("reallife_sup_firm_noproducts", ViewTone.Plain);
            }
        }

        // The contracts at work, the offers waiting and the clients that went elsewhere lately. True when an offer waits to be signed at the desk.
        private bool ContractLines(SupportCard card, string place, FirmPlace f, bool desks)
        {
            if (_supOfferFor != place)
            {
                _supOfferFor = place;
                _supRunAt = 0;
                _supTermAt = 1;
                _supLevelAt = 0;
            }
            int day = Save.Day, running = 0, offered = 0;
            bool rivals = false;
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place == place)
                {
                    running += c.Running ? 1 : 0;
                    offered += c.Open ? 1 : 0;
                    rivals |= c.Kind == 1 && (c.Running || c.Open);
                }
            }
            _supRunAt = TalentCatalogue.Clamp(_supRunAt, 0, Math.Max(0, running - 1));
            SupportContract pickOffer = SupportLead(place), pickRunning = null;   // the offer picked is the one the desk's talks are about
            int shown = 0, runAt = 0, offerAt = 0, picked = 0;
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place != place || !c.Running)
                {
                    continue;
                }
                pickRunning = runAt++ == _supRunAt ? c : pickRunning;
                if (shown++ < PageRows)
                {
                    card.Say("reallife_sup_firm_contract", c.Cover < SupportCatalogue.ServiceFloor[c.Level] ? ViewTone.Warn : ViewTone.Plain, "client", c.Name, "level", TechText.T(LevelKey(c.Level)),
                             "fee", TechText.Cents(Level(c.Fee)), "cover", TechText.Mille(c.Cover), "floor", TechText.Mille(SupportCatalogue.ServiceFloor[c.Level]),
                             "end", Math.Max(0, c.End - day).ToString(Inv2));
                }
            }
            if (running == 0)
            {
                card.Say("reallife_sup_firm_nocontracts", ViewTone.Plain);
            }
            else
            {
                if (running > 1)
                {
                    card.Step(TechText.T("reallife_sup_firm_pick_contract"), SupportActs.PickRunning, _supRunAt, NamesOf(place, true, running));
                }
                if (pickRunning != null)
                {
                    card.Buttons.Add(new SupportButton
                    {
                        Key = "reallife_sup_button_end", Act = SupportActs.End, Arg = pickRunning.Id, Danger = true,
                        ConfirmTitle = TechText.T("reallife_sup_end_title"),
                        ConfirmBody = TechText.Fill("reallife_sup_end_body", "client", pickRunning.Name, "name", (SupportCatalogue.NameEnded / 10).ToString(Inv2),
                                                    "days", SupportCatalogue.OwnRepeat.ToString(Inv2))
                    });
                }
            }
            if (offered == 0)
            {
                card.Say("reallife_sup_firm_nooffers", ViewTone.Plain);
            }
            shown = 0;
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place != place || !c.Open)
                {
                    continue;
                }
                picked = c == pickOffer ? offerAt : picked;
                offerAt++;
                if (shown++ < PageRows)
                {
                    card.Say("reallife_sup_firm_offer", ViewTone.Good, "client", c.Name, "who", TechText.T(SegmentKey(c.Segment)), "level", TechText.T(LevelKey(c.Level)),
                             "tickets", c.Volume.ToString(Inv2), "fee", TechText.Cents(Level(SupportRules.FeeNow(c))), "days", Math.Max(0, c.OfferEnd - day).ToString(Inv2),
                             "provider", SupportRules.ProviderName(SupportRules.ProviderOf(c.Kind, c.Client, day)));
                }
            }
            if (offered > 0)
            {
                if (offered > 1)
                {
                    card.Step(TechText.T("reallife_sup_firm_pick_offer"), SupportActs.PickOffer, picked, NamesOf(place, false, offered));
                }
                bool can = f.Team.AgentDays > 0;
                if (desks)
                {
                    card.Say("reallife_sup_firm_sign_desk", ViewTone.Plain);
                }
                else
                {
                    // no desk sessions: the talks' three choices are the page's own (the term, the level, and Sign or Decline below)
                    int term = TalentCatalogue.Clamp(_supTermAt, 0, SupportCatalogue.TermMonths.Length - 1);
                    int asked = pickOffer != null ? pickOffer.Level : SupportCatalogue.Basic, level = SupportRules.LevelStep(asked, _supLevelAt);
                    var terms = new string[SupportCatalogue.TermMonths.Length];
                    for (int k = 0; k < terms.Length; k++)
                    {
                        terms[k] = TechText.Fill("reallife_sup_firm_term_value", "months", SupportCatalogue.TermMonths[k].ToString(Inv2),
                                                 "fee", pickOffer != null ? TechText.Cents(Level(SupportRules.FeeOf(pickOffer.Volume, pickOffer.Size, level, k))) : "-");
                    }
                    card.Step(TechText.T("reallife_sup_firm_term"), SupportActs.Term, term, terms);
                    card.Step(TechText.T("reallife_sup_card_level_label"), SupportActs.OfferLevel, _supLevelAt, TechText.T("reallife_sup_talks_level_0"), TechText.T("reallife_sup_talks_level_1"),
                              TechText.T("reallife_sup_talks_level_2"));
                    if (level != asked)
                    {
                        card.Say("reallife_sup_firm_offer_level", ViewTone.Plain, "level", TechText.T(LevelKey(level)), "floor", TechText.Mille(SupportCatalogue.ServiceFloor[level]));
                    }
                    if (pickOffer != null)
                    {
                        card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_sign", Act = SupportActs.Sign, Arg = pickOffer.Id, Enabled = can });
                    }
                }
                if (!can)
                {
                    card.Say("reallife_sup_why_nobody", ViewTone.Warn);
                }
                if (pickOffer != null)
                {
                    card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_decline", Act = SupportActs.Decline, Arg = pickOffer.Id });
                }
            }
            if (rivals)
            {
                card.Say("reallife_sup_firm_rival_how", ViewTone.Plain, "most", Tenth(1000 - SupportCatalogue.RivalChurnLeast));
            }
            // the clients that asked and are with another provider now: the two latest
            shown = 0;
            for (int i = _support.Contracts.Count - 1; i >= 0 && shown < 2; i--)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place == place && c.LostTo >= 0 && (c.Stage == (int)SupportStage.Lapsed || c.Stage == (int)SupportStage.Declined))
                {
                    shown++;
                    card.Say(c.Stage == (int)SupportStage.Lapsed ? "reallife_sup_firm_lapsed" : "reallife_sup_firm_declined", ViewTone.Plain, "client", c.Name,
                             "provider", SupportRules.ProviderName(c.LostTo));
                }
            }
            return desks && offered > 0;
        }

        // The number of a firm's open offer by its place in the page's list; 0 for none.
        private int OfferAt(string place, int at)
        {
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place == place && c.Open && at-- == 0)
                {
                    return c.Id;
                }
            }
            return 0;
        }

        // The clients' names of a firm's running contracts or open offers, in the file's order.
        private string[] NamesOf(string place, bool running, int count)
        {
            var names = new string[count];
            int n = 0;
            for (int i = 0; i < _support.Contracts.Count && n < count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place == place && (running ? c.Running : c.Open))
                {
                    names[n++] = c.Name;
                }
            }
            return names;
        }

        // ---------------------------------------------------------------- the city's other providers

        /// <summary>
        /// The card of the city's other providers on a support company's page: who they are, how well each answers and whom each holds today. They are the firm's competitors: every
        /// outside client that is not under contract with a firm of the player's is with one of them.
        /// </summary>
        internal SupportCard SupportRivalsCard(string place)
        {
            SupportCard card = _supCard;
            card.Clear();
            if (!IsSupportAt(place))
            {
                return card;
            }
            card.Shown = true;
            card.Title = "reallife_sup_rivals_title";
            card.Subject = place;
            int mine = SupportRules.Held(_support, _sectorOn ? _sector : null, Save.Day, _supCompanies, _supProducts);
            card.Say("reallife_sup_rivals_about", ViewTone.Plain, "mine", mine.ToString(Inv2));
            for (int k = 0; k < SupportRules.Providers; k++)
            {
                card.Say("reallife_sup_rivals_row", ViewTone.Plain, "provider", SupportRules.ProviderName(k), "cover", TechText.Mille(SupportCatalogue.RivalCover[k]),
                         "companies", _supCompanies[k].ToString(Inv2), "products", _supProducts[k].ToString(Inv2));
            }
            card.Say("reallife_sup_rivals_how", ViewTone.Plain, "days", SupportCatalogue.WindowCycle.ToString(Inv2), "window", SupportCatalogue.RivalWindow.ToString(Inv2));
            return card;
        }

        /// <summary>
        /// What a provider of the city's holds today, for its page among a support company's competitors: its cover and its clients, in words. Empty for any other firm's competitor and
        /// for a competitor that is no provider.
        /// </summary>
        internal string SupportRivalWords(Firm firm, Competitor c)
        {
            int k = _supportOn && firm != null && firm.K == FirmKind.Support && c != null && c.Kind == (int)RivalKind.Company ? SupportRules.ProviderOfCompany(c.Company) : -1;
            if (k < 0)
            {
                return string.Empty;
            }
            SupportRules.Held(_support, _sectorOn ? _sector : null, Save.Day, _supCompanies, _supProducts);
            return TechText.Fill("reallife_sup_rivals_row", "provider", SupportRules.ProviderName(k), "cover", TechText.Mille(SupportCatalogue.RivalCover[k]),
                                 "companies", _supCompanies[k].ToString(Inv2), "products", _supProducts[k].ToString(Inv2));
        }

        // ---------------------------------------------------------------- a press

        /// <summary>A step or a button of a support card pressed: <paramref name="subject"/> is the card's (the product's number or the firm's place).</summary>
        internal void SupportAct(string subject, int act, int arg)
        {
            if (!_supportOn || string.IsNullOrEmpty(subject))
            {
                return;
            }
            int.TryParse(subject, NumberStyles.Integer, Inv2, out int product);
            switch (act)
            {
                case SupportActs.PickProvider:
                    _supPickFor = product;
                    _supPickAt = arg;
                    ChangedTech();
                    break;
                case SupportActs.Level:
                    SupportSetLevel(product, arg);
                    break;
                case SupportActs.Hand:
                    SupportFirms(_supFirms);
                    if (arg >= 0 && arg < _supFirms.Count)
                    {
                        SupportHand(product, _supFirms[arg].File.Place);
                    }
                    break;
                case SupportActs.Back:
                    SupportBack(product);
                    break;
                case SupportActs.Only:
                    SupportSetOnly(product, arg == 1);
                    break;
                case SupportActs.Policy:
                    SupportSetPolicy(subject, arg);
                    break;
                case SupportActs.Mode:
                    if (!TechBridges.DesksNow())
                    {
                        SupportSetMode(subject, arg);   // with desk sessions the week's work is the review's, at the desk
                    }
                    break;
                case SupportActs.Desk:
                    SupportToDesk(subject);
                    break;
                case SupportActs.Roles:
                    SectorDo(SectorAct.OpenRoles, subject, 0);
                    break;
                case SupportActs.OfferLevel:
                    _supLevelAt = TalentCatalogue.Clamp(arg, 0, 2);
                    ChangedTech();
                    break;
                case SupportActs.PickOffer:
                    _supOfferPick = OfferAt(subject, arg);   // the talks at the desk are about this one from now on
                    ChangedTech();
                    break;
                case SupportActs.PickRunning:
                    _supRunAt = Math.Max(0, arg);
                    ChangedTech();
                    break;
                case SupportActs.Term:
                    _supTermAt = TalentCatalogue.Clamp(arg, 0, SupportCatalogue.TermMonths.Length - 1);
                    ChangedTech();
                    break;
                case SupportActs.Sign:
                    {
                        SupportContract c = _support.ContractOf(arg);
                        if (c == null || TechBridges.DesksNow())
                        {
                            break;   // with desk sessions a contract is signed at the desk (the contract talks)
                        }
                        if (!SupportSign(arg, _supTermAt, SupportRules.LevelStep(c.Level, _supLevelAt), out string key, out string[] pairs) && key != null)
                        {
                            TellTech(NotificationType.Warning, key, Data(pairs), TabFirms, TechApp.FirmRow + subject);
                        }
                        break;
                    }
                case SupportActs.Decline:
                    SupportDecline(arg);
                    break;
                case SupportActs.End:
                    SupportEnd(arg);
                    break;
            }
        }
    }
}
