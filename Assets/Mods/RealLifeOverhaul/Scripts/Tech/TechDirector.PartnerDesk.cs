using System;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The desk session of partnerships, "Partnership talks" (Wiring/Wiring.PartnerLinks): held at the owner's own desk in a firm's office, only while a partner has been asked to the table
    /// (TechDirector.Ask) and not delegable, since a manager does not sign a partnership. Four steps of three choices, the help asked, what the partner brings, who carries the costs and the
    /// term, then the sitting; at its end the signing fee is paid, the partner answers by one seeded roll against the odds, and a deal begins, is renewed, or is refused. COST: a click;
    /// nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private const string PartnerHead = "reallife", Pd = PartnerHead + "_tech_desk_partner_";   // the keys' start, written so the source holds no key prefix as a literal

        /// <summary>Why the talks cannot be held at a firm now (a key), or null when they can.</summary>
        internal string PartnerBlocked(string place)
        {
            if (!_partnersOn || !_sectorOn || Save == null)
            {
                return Pd + "why_off";
            }
            PartnerApproach a = _partners.ApproachOf(place);
            int day = Save.Day;
            if (a == null || day - a.Day > PartnerCatalogue.ApproachDays)
            {
                return Pd + "why_none";
            }
            Product p = _firmsFile.ProductOf(a.ProductId);
            if (p == null || p.Place != place || FirmOf(place) == null || !PartnerProduct(p))
            {
                return Pd + "why_product";
            }
            GameDev game = PartnerGameOf(p);
            if (game != null && !PartnerRules.GamePartner(a.Kind, a.Who))
            {
                return Pd + "why_product";
            }
            if (game != null && game.Published)
            {
                return Pd + "why_published";
            }
            Partnership d = _partners.DealFor(p.Id);
            if (d != null && !RenewableBy(d, a.Kind, a.Who, day))
            {
                return Pd + "why_product";
            }
            PartnerRefusal said = _partners.RefusalOf(p.Id, a.Kind, a.Who);
            if (said != null && said.Until > day)
            {
                return Pd + "why_refused";
            }
            if (a.Kind == PartnerKind.Startup && (!_ventureOn || SharedCity.Follows(SectorShare.Part) || StartupGone(a.Who)))
            {
                return Pd + "why_gone";
            }
            CityDeals();
            if (d == null && PartnerRules.Busy(_partners, a.Kind, a.Who, _cityBusy, _cityStartups, out _))
            {
                return Pd + "why_busy";
            }
            return null;
        }

        /// <summary>What the talks are about, named on the session's page: "Signpost Search, for Brightsheet"; empty when nothing is asked.</summary>
        internal string PartnerSubject(string place)
        {
            if (!_partnersOn || Save == null)
            {
                return string.Empty;
            }
            PartnerApproach a = _partners.ApproachOf(place);
            Product p = a != null ? _firmsFile.ProductOf(a.ProductId) : null;
            string partner = a != null ? PartnerName(a.Kind, a.Who) : null;
            return p != null && !string.IsNullOrEmpty(partner) ? TechText.Fill(Pd + "subject", "partner", partner, "product", p.Name) : string.Empty;
        }

        /// <summary>The choice a step offers first: the terms of the deal being renewed, else the usual ones (a full partner, people only, costs as the work is, a year).</summary>
        internal int PartnerPick(string place, int step)
        {
            PartnerApproach a = _partnersOn ? _partners.ApproachOf(place) : null;
            Partnership d = a != null ? _partners.DealFor(a.ProductId) : null;
            PartnerTerms t = d != null ? new PartnerTerms { Help = d.Help, Brings = d.Brings, Costs = d.Costs, Term = d.Term } : PartnerTerms.Default;
            return step == 0 ? t.Help : step == 1 ? t.Brings : step == 2 ? t.Costs : t.Term;
        }

        // The partner's name: a listed company's, a startup's while it can be read.
        private string PartnerName(int kind, int who)
        {
            if (kind == PartnerKind.Startup)
            {
                RivalProduct r = StartupOf(who);
                return r != null ? r.Name : null;
            }
            return who >= 0 && who < HiringCatalogue.RivalFirms.Length ? HiringCatalogue.RivalFirms[who] : null;
        }

        private static int Choice(int[] choices, int step, int otherwise)
        {
            int c = choices != null && step < choices.Length ? choices[step] : otherwise;
            return c < 0 ? 0 : c >= PartnerCatalogue.Terms ? PartnerCatalogue.Terms - 1 : c;
        }

        /// <summary>
        /// The talks held: the choices applied. The fee is paid when the partner says yes (nothing when it says no, and it will not talk about the product for thirty days); a deal is made, or
        /// the deal in its last days renewed on the new terms. False, with the reason, when nothing could be done (the session stays due).
        /// </summary>
        internal bool PartnerSession(string place, string name, int[] choices, out string key, out string[] pairs)
        {
            pairs = new[] { "firm", name ?? string.Empty };
            string why = PartnerBlocked(place);
            PartnerApproach a = why == null ? _partners.ApproachOf(place) : null;
            Product p = a != null ? _firmsFile.ProductOf(a.ProductId) : null;
            FirmPlace firm = p != null ? FirmOf(place) : null;
            string partner = a != null ? PartnerName(a.Kind, a.Who) : null;
            if (why != null || firm == null || partner == null)
            {
                key = why ?? Pd + "why_gone";
                return false;
            }
            int day = Save.Day;
            var terms = new PartnerTerms
            {
                Help = Choice(choices, 0, PartnerCatalogue.DefaultHelp), Brings = Choice(choices, 1, PartnerCatalogue.DefaultBrings), Costs = Choice(choices, 2, PartnerCatalogue.DefaultCosts),
                Term = Choice(choices, 3, PartnerCatalogue.DefaultTerm)
            };
            pairs = new[] { "firm", firm.File.Name, "partner", partner, "product", p.Name };
            bool startup = a.Kind == PartnerKind.Startup;
            if (startup && terms.Brings == PartnerCatalogue.BringsMoney)
            {
                key = Pd + "why_startup_money";
                return false;
            }
            GameDev game = PartnerGameOf(p);
            if (game != null && terms.Brings != PartnerCatalogue.BringsPeople)
            {
                key = Pd + "why_game_brings";   // a game's partner brings its people alone: the pitch's publisher is the money and the reach
                return false;
            }
            if (!startup && game == null && terms.Brings == PartnerCatalogue.BringsMoney && _partners.DealFor(p.Id) == null && MonthOf(p) <= 0)
            {
                key = Pd + "why_no_takings";   // an advance is paid against what a product takes: money up front for one that takes nothing is none
                return false;
            }
            FoundedFirm founded = _founding != null ? _founding.Of(place) : null;
            if (!startup && terms.Brings == PartnerCatalogue.BringsReach && founded != null && founded.Channel == FoundCatalogue.ChannelPartner && founded.Partner == a.Who)
            {
                key = Pd + "why_resells";   // its launch channel already sells the product through this company
                return false;
            }
            RivalProduct rival = startup ? StartupOf(a.Who) : null;
            int market = SectorRules.MarketOf(p);
            bool sells = game == null && PartnerRules.SellsIn(a.Kind, a.Who, market, rival != null ? rival.Market : -1);
            int relationships = TechBridges.SkillNow(TalentCatalogue.Relationships), law = TechBridges.SkillNow(TalentCatalogue.Law);
            int odds = PartnerRules.Accept(terms, relationships, TechBridges.SkillNow(TalentCatalogue.Selling), law, firm.File.Reputation, startup, sells,
                market >= 0 && _sector != null && p.Features < _sector.Markets[market].Average, game != null ? game.OnSale && game.Sold > 0 : p.Live && p.Users > 0);
            int partnerKey = PartnerCatalogue.KeyOf(a.Kind, a.Who);
            if (!PartnerRules.Yes(_partners.Seed, p.Id, partnerKey, day, odds))
            {
                return PartnerRefused(a, p, firm, partner, terms, relationships, odds, out key, out pairs);
            }
            return PartnerSign(a, p, firm, game, partner, terms, odds, law, out key, out pairs);
        }

        /// <summary>
        /// The partner has said yes: the fee is paid (refused with the session left due when the cash does not cover it), the deal begins or is renewed on the terms, the advance is booked, the
        /// approach and any refusal are cleared, the paper and the skills are told, and the notice is written. <paramref name="a"/> is the approach that brought it, or null (the test's).
        /// </summary>
        private bool PartnerSign(PartnerApproach a, Product p, FirmPlace firm, GameDev game, string partner, in PartnerTerms terms, int odds, int law, out string key, out string[] pairs)
        {
            int day = Save.Day;
            string place = p.Place;
            bool startup = a.Kind == PartnerKind.Startup;
            long fee = Level(PartnerRules.Fee(law));
            if (!PartnerGame.Fee(fee, firm.Reg, partner))
            {
                key = Pd + "why_cash";
                pairs = new[] { "firm", firm.File.Name, "partner", partner, "amount", TechText.Cents(fee) };
                return false;
            }
            int own = PartnerOwn(firm, p);
            Partnership d = _partners.DealFor(p.Id);
            long advance = PartnerRules.AdvanceNow(own, terms.Brings, a.Kind, MonthOf(p), d != null ? d.Owed : 0);
            if (d != null)
            {
                d.Help = terms.Help;
                d.Brings = terms.Brings;
                d.Costs = terms.Costs;
                d.Term = terms.Term;
                d.End += PartnerRules.TermDays(terms.Term);   // renewed: the new term begins where the old one ends, and what the advance has not earned back stays to be earned
                d.Advance += advance;
            }
            else
            {
                d = new Partnership
                {
                    Id = _partners.Next(), Place = place, ProductId = p.Id, Kind = a.Kind, Who = a.Who, Called = partner, Start = day, End = day + PartnerRules.TermDays(terms.Term), Help = terms.Help,
                    Brings = terms.Brings, Costs = terms.Costs, Term = terms.Term, Advance = advance, LastDay = day, Named = p.Name,
                    Head = game != null ? PartnerRules.HeadOf(0, (int)Math.Min(int.MaxValue, game.Done)) : PartnerRules.HeadOf(p.Features, p.Progress)
                };
                d.Mine = d.Head;
                _partners.Deals.Add(d);
            }
            if (advance > 0)
            {
                PartnerGame.Advance(Level(advance), firm.Reg, partner);
            }
            _partners.Approaches.Remove(a);
            PartnerRefusal said = _partners.RefusalOf(p.Id, a.Kind, a.Who);
            if (said != null)
            {
                _partners.Refusals.Remove(said);
            }
            if (!startup)
            {
                TechBridges.Stock?.Invoke(CompetitorRules.CompanyStock[TalentCatalogue.Clamp(a.Who, 0, CompetitorRules.CompanyStock.Length - 1)], PartnerCatalogue.StockMove);
            }
            Story("reallife_tech_partner_news_signed", "name", partner, "firm", firm.File.Name);
            Grow(TalentCatalogue.Relationships, PartnerCatalogue.GrowSigned);
            Grow(TalentCatalogue.Law, PartnerCatalogue.GrowLaw);
            int points = PartnerRules.Points(PartnerCap(d), own, terms.Help);
            string extraKey = PartnerText.Extra(terms.Brings, advance > 0);
            key = PartnerText.Pick(PartnerText.SignedKeys, _partners.Seed, p.Id, day);
            pairs = new[]
            {
                "firm", firm.File.Name, "partner", partner, "product", p.Name, "points", points.ToString(CultureInfo.InvariantCulture),
                "extra", TechText.Fill(extraKey, "amount", TechText.Cents(Level(advance)))
            };
            if (Verbose)
            {
                Logger?.Info("Tech check (partner desk, day " + day + "): " + partner + " signs on " + p.Name + " at " + firm.File.Name + ", odds " + odds + ", " + points + " point(s) a day, "
                             + "advance " + advance
                             + ", fee " + fee + ", term " + PartnerRules.TermDays(terms.Term) + " day(s): PASS");
            }
            ChangedTech();
            return true;
        }

        // A partner says no: the product is closed to it for thirty days, nothing is paid, and the notice gives the reason of the bands only.
        private bool PartnerRefused(PartnerApproach a, Product p, FirmPlace firm, string partner, in PartnerTerms terms, int relationships, int odds, out string key, out string[] pairs)
        {
            int day = Save.Day;
            _partners.Refusals.Add(new PartnerRefusal { Place = a.Place, ProductId = p.Id, Kind = a.Kind, Who = a.Who, Until = day + PartnerCatalogue.RefusedDays });
            _partners.Approaches.Remove(a);
            Grow(TalentCatalogue.Relationships, PartnerCatalogue.GrowRefused);
            key = PartnerText.Pick(PartnerText.RefusedKeys(PartnerRules.RefusedBy(terms, firm.File.Reputation, odds)), _partners.Seed, p.Id, day);
            pairs = new[] { "firm", firm.File.Name, "partner", partner, "product", p.Name, "days", PartnerCatalogue.RefusedDays.ToString(CultureInfo.InvariantCulture) };
            if (Verbose)
            {
                Logger?.Info("Tech check (partner desk, day " + day + "): " + partner + " refuses " + p.Name + " at " + firm.File.Name + ", odds " + odds
                             + " (relationships " + relationships + "): PASS");
            }
            ChangedTech();
            return true;
        }
    }
}
