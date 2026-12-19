using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the support companies show and answer on the screens: the support card of a product and the card of a support company's own page. Both interfaces draw the same data
    /// (<see cref="SupportCard"/>); a press is <see cref="SupportAct"/> and the page is written again. COST: lines are written only when a page is written or a button pressed; nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private static readonly CultureInfo Inv2 = CultureInfo.InvariantCulture;
        private readonly List<FirmPlace> _supFirms = new List<FirmPlace>(4);
        private const int PageRows = 6;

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
            FirmPlace maker = FirmOf(p.Place);
            SupportRec r = _support.RecOf(p.Id);
            int level = r != null ? r.Level : SupportCatalogue.Basic;
            bool only = r != null && r.Only;
            string place = r != null ? r.Place : string.Empty;
            FirmPlace provider = place.Length > 0 ? FirmOf(place) : null;
            card.Shown = true;
            card.Title = "reallife_sup_card_title";
            card.Subject = p.Id.ToString(Inv2);
            SupportFirms(_supFirms);
            card.Say(provider != null ? "reallife_sup_card_with" : "reallife_sup_card_own", ViewTone.Plain, "firm", provider != null ? provider.File.Name : maker.File.Name);
            if (_supFirms.Count > 0)
            {
                if (_supPickFor != p.Id)
                {
                    _supPickFor = p.Id;
                    _supPickAt = provider != null ? Math.Max(0, _supFirms.IndexOf(provider)) : 0;
                }
                _supPickAt = TalentCatalogue.Clamp(_supPickAt, 0, _supFirms.Count - 1);
                var names = new string[_supFirms.Count];
                for (int k = 0; k < names.Length; k++)
                {
                    names[k] = _supFirms[k].File.Name;
                }
                card.Step(TechText.T("reallife_sup_card_pick"), SupportActs.PickProvider, _supPickAt, names);
            }
            else
            {
                card.Say("reallife_sup_card_none", ViewTone.Plain);
            }
            Handled h = SupportHandled(p.Id);
            int aim = SupportCatalogue.SatisfactionAim[level];
            card.Say("reallife_sup_card_level", ViewTone.Plain, "level", TechText.T(LevelKey(level)), "charge", TechText.Cents(Level(SupportRules.ChargeMonth(p, level))),
                     "share", TechText.Mille(SupportCatalogue.ChargeMille[level]), "aim", TechText.Mille(aim));
            card.Step(TechText.T("reallife_sup_card_level_label"), SupportActs.Level, level, TechText.T(LevelKey(0)), TechText.T(LevelKey(1)), TechText.T(LevelKey(2)));
            int tickets = (int)Math.Min(int.MaxValue, FirmsRules.TicketsMilli(p) / 1000);
            if (h.Active)
            {
                card.Say("reallife_sup_card_cover", h.Cover >= 900 ? ViewTone.Good : h.Cover >= 600 ? ViewTone.Warn : ViewTone.Bad, "tickets", TechText.Whole(tickets), "cover", TechText.Mille(h.Cover),
                         "sat", TechText.Mille(h.Sat));
            }
            else
            {
                card.Say("reallife_sup_card_tickets", ViewTone.Plain, "tickets", TechText.Whole(tickets), "need", TechText.Whole(FirmsRules.SupportNeeded(p)), "have", TechText.Whole(maker.Crew.Support));
            }
            if (provider != null)
            {
                int cut = _supDay.Pools.TryGetValue(place, out SupportPool pool) ? pool.Cut : 0;
                card.Say("reallife_sup_card_fee", ViewTone.Plain, "fee", TechText.Cents(Level(SupportRules.BillMonth(p, level, cut))), "firm", provider.File.Name);
            }
            if (only)
            {
                card.Say("reallife_sup_card_only", ViewTone.Warn, "product", p.Name);
            }
            if (_supFirms.Count > 0 && (provider == null || _supFirms[_supPickAt].File.Place != place))
            {
                card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_hand", Act = SupportActs.Hand, Arg = _supPickAt, Enabled = _supFirms[_supPickAt].Crew.Agents > 0 });
            }
            if (provider != null)
            {
                card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_back", Act = SupportActs.Back });
            }
            card.Buttons.Add(new SupportButton { Key = only ? "reallife_sup_button_develop" : "reallife_sup_button_only", Act = SupportActs.Only, Arg = only ? 0 : 1 });
            return card;
        }

        // ---------------------------------------------------------------- a support company's card

        /// <summary>True when a firm's page has the support card: it is a support company and the part runs.</summary>
        internal bool SupportFirmCardFor(string place) => IsSupportAt(place);

        /// <summary>The card of a support company: its team, its pool by customer type, who it answers first, its products, its contracts and the offers waiting.</summary>
        internal SupportCard SupportFirmCard(string place)
        {
            SupportCard card = _supCard;
            card.Clear();
            FirmPlace f = IsSupportAt(place) ? FirmOf(place) : null;
            if (f == null)
            {
                return card;
            }
            card.Shown = true;
            card.Title = "reallife_sup_firm_title";
            card.Subject = place;
            Crew c = f.Crew;
            SupportDesk desk = _support.DeskAt(place, false);
            int policy = desk != null ? desk.Policy : SupportCatalogue.PolicyType;
            _supDay.Pools.TryGetValue(place, out SupportPool pool);
            bool fresh = pool != null && pool.Day >= 0;
            card.Say("reallife_sup_firm_team", c.Agents == 0 ? ViewTone.Warn : ViewTone.Plain, "agents", TechText.Whole(c.Agents), "leads", TechText.Whole(c.Leads), "fixers", TechText.Whole(c.Fixers),
                     "managers", TechText.Whole(c.AccountMgrs));
            if (c.Agents == 0)
            {
                card.Say("reallife_sup_firm_nobody", ViewTone.Warn);
            }
            else if (fresh && pool.Demand > 0)
            {
                card.Say("reallife_sup_firm_pool", pool.Cover >= 900 ? ViewTone.Good : pool.Cover >= 600 ? ViewTone.Warn : ViewTone.Bad, "capacity", TechText.Whole(pool.Capacity / 1000),
                         "demand", TechText.Whole(pool.Demand / 1000), "cover", TechText.Mille(pool.Cover));
                for (int s = 2; s >= 0; s--)
                {
                    if (pool.SegDemand[s] > 0)
                    {
                        card.Say("reallife_sup_firm_seg", ViewTone.Plain, "who", TechText.T(SegmentKey(s)), "demand", TechText.Whole(pool.SegDemand[s] / 1000), "cover", TechText.Mille(pool.CoverOf(s)));
                    }
                }
                if (pool.Fixers > 0)
                {
                    card.Say("reallife_sup_firm_cut", ViewTone.Plain, "cut", TechText.Mille(pool.Cut));
                }
                card.Say("reallife_sup_firm_money", ViewTone.Plain, "fees", TechText.Cents(Level(pool.FeesIn)), "outside", TechText.Cents(Level(pool.OutsideIn)));
            }
            else
            {
                card.Say("reallife_sup_firm_idle", ViewTone.Plain);
            }
            card.Say("reallife_sup_firm_policy", ViewTone.Plain, "policy", TechText.T("reallife_sup_policy_" + policy.ToString(Inv2)));
            card.Step(TechText.T("reallife_sup_firm_policy_label"), SupportActs.Policy, policy, TechText.T("reallife_sup_policy_0"), TechText.T("reallife_sup_policy_1"),
                      TechText.T("reallife_sup_policy_2"));
            if (desk != null && Save.Day <= desk.ModeUntil && desk.Mode > 0)
            {
                card.Say("reallife_sup_firm_mode", ViewTone.Good, "mode", TechText.T("reallife_sup_mode_" + desk.Mode.ToString(Inv2)), "days", Math.Max(0, desk.ModeUntil - Save.Day + 1).ToString(Inv2));
            }
            ProductLines(card, place);
            ContractLines(card, place, f);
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
                Handled h = SupportHandled(p.Id);
                card.Say("reallife_sup_firm_product", h.Active && h.Cover < 600 ? ViewTone.Bad : h.Active && h.Cover < 900 ? ViewTone.Warn : ViewTone.Plain, "product", p.Name,
                         "firm", FirmOf(p.Place) != null ? FirmOf(p.Place).File.Name : string.Empty, "level", TechText.T(LevelKey(r.Level)), "who", TechText.T(SegmentKey(p.Segment)),
                         "cover", h.Active ? TechText.Mille(h.Cover) : "-", "sat", TechText.Mille(r.Sat));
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

        private void ContractLines(SupportCard card, string place, FirmPlace f)
        {
            if (_supOfferFor != place)
            {
                _supOfferFor = place;
                _supOfferAt = 0;
                _supRunAt = 0;
                _supTermAt = 1;
            }
            int running = 0, offered = 0;
            SupportContract pickOffer = null, pickRunning = null;
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place != place)
                {
                    continue;
                }
                if (c.Running)
                {
                    pickRunning = running++ == _supRunAt ? c : pickRunning;
                }
                else if (c.Open)
                {
                    pickOffer = offered++ == _supOfferAt ? c : pickOffer;
                }
            }
            _supRunAt = TalentCatalogue.Clamp(_supRunAt, 0, Math.Max(0, running - 1));
            _supOfferAt = TalentCatalogue.Clamp(_supOfferAt, 0, Math.Max(0, offered - 1));
            int shown = 0;
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place != place || !c.Running || shown++ >= PageRows)
                {
                    continue;
                }
                card.Say("reallife_sup_firm_contract", c.Cover < SupportCatalogue.ServiceFloor[c.Level] ? ViewTone.Warn : ViewTone.Plain, "client", c.Name, "level", TechText.T(LevelKey(c.Level)),
                         "fee", TechText.Cents(Level(c.Fee)), "cover", TechText.Mille(c.Cover), "end", (c.End - Save.Day).ToString(Inv2));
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
                        ConfirmBody = TechText.Fill("reallife_sup_end_body", "client", pickRunning.Name, "name", (SupportCatalogue.NameEnded / 10).ToString(Inv2))
                    });
                }
            }
            if (offered == 0)
            {
                card.Say("reallife_sup_firm_nooffers", ViewTone.Plain);
                return;
            }
            int count = 0;
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Place == place && c.Open && count++ < PageRows)
                {
                    card.Say("reallife_sup_firm_offer", ViewTone.Good, "client", c.Name, "who", TechText.T(SegmentKey(c.Segment)), "level", TechText.T(LevelKey(c.Level)),
                             "tickets", c.Volume.ToString(Inv2), "fee", TechText.Cents(Level(c.Fee)), "days", Math.Max(0, c.OfferEnd - Save.Day).ToString(Inv2));
                }
            }
            if (offered > 1)
            {
                card.Step(TechText.T("reallife_sup_firm_pick_offer"), SupportActs.PickOffer, _supOfferAt, NamesOf(place, false, offered));
            }
            int term = TalentCatalogue.Clamp(_supTermAt, 0, SupportCatalogue.TermMonths.Length - 1);
            var terms = new string[SupportCatalogue.TermMonths.Length];
            for (int k = 0; k < terms.Length; k++)
            {
                terms[k] = TechText.Fill("reallife_sup_firm_term_value", "months", SupportCatalogue.TermMonths[k].ToString(Inv2));
            }
            card.Step(TechText.T("reallife_sup_firm_term"), SupportActs.Term, term, terms);
            if (pickOffer != null)
            {
                bool can = f.Crew.Agents > 0;
                card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_sign", Act = SupportActs.Sign, Arg = pickOffer.Id, Enabled = can });
                card.Buttons.Add(new SupportButton { Key = "reallife_sup_button_decline", Act = SupportActs.Decline, Arg = pickOffer.Id });
            }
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
                case SupportActs.PickOffer:
                    _supOfferAt = Math.Max(0, arg);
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
                        if (c != null && !SupportSign(arg, _supTermAt, c.Level, out string key, out string[] pairs) && key != null)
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
