using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What partnerships show and answer on the screens (Tech/Partners, the plan's section 4.6): the card of a product, the partner it offers and what its buttons do, the question of a new
    /// product that looks for a partner, and the firm's Partners and allies card. Both interfaces draw the same data (PartnerViews); a press is the director's call and the page is written
    /// again. The partner the card offers is kept here, not in a screen, so the notices and both interfaces agree. COST: the candidates are listed and the lines written only when a page is
    /// written or a button pressed; nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private readonly PartnerPage _partnerPage = new PartnerPage();
        private readonly PartnerSource _partnerSource = new PartnerSource();
        private readonly List<ViewLine> _partnerCity = new List<ViewLine>(PartnerViews.CityLines + 1);
        private readonly List<PartnerViews.DealLine> _cityDealLines = new List<PartnerViews.DealLine>(4);
        private readonly List<PartnerViews.AllyLine> _partnerAllies = new List<PartnerViews.AllyLine>(RivalryCatalogue.AlliesMost);
        private readonly int[] _cityBusy = new int[HiringCatalogue.RivalFirms.Length];
        private readonly List<int> _cityStartups = new List<int>(RivalryCatalogue.AlliesMost);
        private int _pickFor = -1, _pickKind = -1, _pickWho = -1;   // the partner the card offers for a product, kept until another is chosen

        // ---------------------------------------------------------------- the city's side of the busy count

        // The deals the city's companies and startups already have, read from its allies: a company in two is full, a startup in a backing takes no deal of the player's. None for a guest,
        // whose city is the host's.
        private void CityDeals()
        {
            Array.Clear(_cityBusy, 0, _cityBusy.Length);
            _cityStartups.Clear();
            if (_rival == null || !_ventureOn || SharedCity.Follows(SectorShare.Part))
            {
                return;
            }
            for (int i = 0; i < _rival.Allies.Count; i++)
            {
                RivalryAlly a = _rival.Allies[i];
                CityBusyAdd(a.Company);
                if (a.Kind == RivalryCatalogue.AllyAlliance)
                {
                    CityBusyAdd(a.Other);
                }
                else if (a.Startup > 0)
                {
                    _cityStartups.Add(a.Startup);
                }
            }
        }

        private void CityBusyAdd(int company)
        {
            if (company >= 0 && company < _cityBusy.Length)
            {
                _cityBusy[company]++;
            }
        }

        // The day a partner the city has taken is free again: the soonest end of the city's allies it is in, 0 when none is.
        private int CityUntil(int kind, int who)
        {
            int until = 0;
            for (int i = 0; _rival != null && i < _rival.Allies.Count; i++)
            {
                RivalryAlly a = _rival.Allies[i];
                bool takes = kind == PartnerKind.Startup ? a.Kind == RivalryCatalogue.AllyBacking && a.Startup == who
                    : a.Company == who || (a.Kind == RivalryCatalogue.AllyAlliance && a.Other == who);
                until = takes && (until == 0 || a.End < until) ? a.End : until;
            }
            return until;
        }

        // The candidates of a product, with the city's deals counted and a partner the city has taken told when it is free again.
        private int PartnerCandidates(FirmPlace firm, Product p, int day)
        {
            CityDeals();
            PartnerSight s = SightOf(firm, p, day);
            s.CityBusy = _cityBusy;
            s.CityStartups = _cityStartups;
            int n = PartnerRules.Candidates(_partners, s, _partnerChoices);
            for (int i = 0; i < n; i++)
            {
                PartnerChoice x = _partnerChoices[i];
                if (x.Why == PartnerWhy.Busy && x.Until == 0)
                {
                    x.Until = CityUntil(x.Kind, x.Who);
                }
            }
            return n;
        }

        // ---------------------------------------------------------------- a product's card

        /// <summary>
        /// True when a product's page has the partnership card: partnerships are on and the product is one of a firm's tech products that is on offer to a partner or has one, or a game the
        /// studio is running (its partner is the one game studio, for its people alone).
        /// </summary>
        internal bool PartnerCardFor(Product p) => _partnersOn && p != null && Save != null && p.Stage < 2 && (p.K != ProductKind.Game || PartnerGameOf(p) != null);

        /// <summary>The card of a product, written into a page of the director's own (the same object each call): the deal, or the partners it could ask. Not shown when it has none.</summary>
        internal PartnerPage PartnerCard(Product p, IStudioFormat fmt)
        {
            _partnerPage.Clear();
            FirmPlace firm = PartnerCardFor(p) ? FirmOf(p.Place) : null;
            if (firm == null)
            {
                return _partnerPage;
            }
            int day = Save.Day;
            PartnerSource s = _partnerSource;
            s.Product = p.Name;
            s.Game = p.K == ProductKind.Game;
            s.Firm = firm.File.Name;
            s.Day = day;
            s.Deal = _partners.DealFor(p.Id);
            s.Own = PartnerOwn(firm, p);
            s.Month = p.K == ProductKind.Game ? 0 : MonthOf(p);
            s.Law = TechBridges.SkillNow(TalentCatalogue.Law);
            s.Figures = Verbose || s.Law >= PartnerFigureLaw;
            PartnerApproach a = _partners.ApproachOf(p.Place);
            s.Approach = a != null && a.ProductId == p.Id && day - a.Day <= PartnerCatalogue.ApproachDays ? a : null;
            s.ApproachName = s.Approach != null ? PartnerName(a.Kind, a.Who) ?? string.Empty : string.Empty;
            s.DealCap = s.Deal != null ? PartnerCap(s.Deal) : 0;
            s.DealPoints = s.Deal != null ? PartnerRules.Points(s.DealCap, s.Own, s.Deal.Help) : 0;
            s.Choices = null;
            s.Picked = 0;
            s.ProductWhy = PartnerWhy.None;
            if (s.Deal == null)
            {
                s.ProductWhy = PartnerRules.ProductWhy(_partners, SightOf(firm, p, day));
                if (s.ProductWhy == PartnerWhy.None)
                {
                    PartnerCandidates(firm, p, day);
                    s.Choices = _partnerChoices;
                    s.Picked = Picked(p.Id);
                }
            }
            PartnerViews.Card(_partnerPage, s, fmt);
            return _partnerPage;
        }

        /// <summary>
        /// The product a founded firm's go to market page shows the partnership card of: its best product on sale in its niche, else its newest tech product that is not withdrawn. Null for a
        /// firm with none or while partnerships are off.
        /// </summary>
        internal Product PartnerPageProduct(string place)
        {
            if (!_partnersOn || _firmsFile == null)
            {
                return null;
            }
            FoundedFirm f = _founding != null ? _founding.Of(place) : null;
            Product best = BestLive(place, f != null ? f.Niche : -1, out _);
            for (int i = 0; best == null && i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                best = p.Place == place && p.K != ProductKind.Game && p.Stage < 2 ? p : null;
            }
            return best;
        }

        /// <summary>The Law at which the card writes the odds as a figure, as the terms page of a round does.</summary>
        private const int PartnerFigureLaw = 40;

        // The place of the partner the card offers among the candidates: the one picked for this product if it is still listed, else the first that can be asked, else the first.
        private int Picked(int productId)
        {
            int at = -1, open = -1;
            for (int i = 0; i < _partnerChoices.Count; i++)
            {
                PartnerChoice x = _partnerChoices[i];
                at = _pickFor == productId && x.Kind == _pickKind && x.Who == _pickWho ? i : at;
                open = open < 0 && x.Open ? i : open;
            }
            at = at >= 0 ? at : open >= 0 ? open : 0;
            if (at < _partnerChoices.Count)
            {
                _pickFor = productId;
                _pickKind = _partnerChoices[at].Kind;
                _pickWho = _partnerChoices[at].Who;
            }
            return at;
        }

        /// <summary>The card offers the partner at a place in its list (the selector's, or a step of the kit).</summary>
        internal void PartnerPickAt(int productId, int index)
        {
            Product p = _partnersOn ? _firmsFile.ProductOf(productId) : null;
            FirmPlace firm = p != null ? FirmOf(p.Place) : null;
            if (firm == null || Save == null || PartnerCandidates(firm, p, Save.Day) == 0)
            {
                return;
            }
            PartnerChoice x = _partnerChoices[Math.Max(0, Math.Min(_partnerChoices.Count - 1, index))];
            _pickFor = productId;
            _pickKind = x.Kind;
            _pickWho = x.Who;
            ChangedTech();
        }

        /// <summary>A button of the card: what it asks of the partnerships (<see cref="PartnerAct"/>) for a product. The page is written again.</summary>
        internal void PartnerAction(int productId, int act)
        {
            Product p = _partnersOn ? _firmsFile.ProductOf(productId) : null;
            FirmPlace firm = p != null ? FirmOf(p.Place) : null;
            if (firm == null || Save == null)
            {
                return;
            }
            Partnership d = _partners.DealFor(productId);
            PartnerApproach a = _partners.ApproachOf(p.Place);
            bool waiting = a != null && a.ProductId == productId && Save.Day - a.Day <= PartnerCatalogue.ApproachDays;
            switch (act)
            {
                case PartnerAct.Ask:
                    if (d == null && PartnerCandidates(firm, p, Save.Day) > 0)
                    {
                        PartnerChoice x = _partnerChoices[Picked(productId)];
                        Ask(p.Place, productId, x.Kind, x.Who);
                    }
                    break;
                case PartnerAct.Again:
                    if (d != null)
                    {
                        Ask(p.Place, productId, d.Kind, d.Who);
                    }
                    break;
                case PartnerAct.Way:
                    if (waiting)
                    {
                        PartnerWay(firm, p, a);
                    }
                    break;
                case PartnerAct.CallOffTalks:
                    if (waiting)
                    {
                        _partners.Approaches.Remove(a);
                        Notifications.Show(NotificationType.Info, "reallife_tech_partner_note_talks_off", Data("partner", PartnerName(a.Kind, a.Who) ?? string.Empty, "product", p.Name), 8f);
                        ChangedTech();
                    }
                    break;
                case PartnerAct.End:
                    if (d != null)
                    {
                        EndDeal(d.Id);
                    }
                    break;
            }
        }

        // The way to the desk marked and told again, for the days the approach has left.
        private void PartnerWay(FirmPlace firm, Product p, PartnerApproach a)
        {
            bool marked = PartnerGame.Route(p.Place);
            int left = Math.Max(1, PartnerCatalogue.ApproachDays - (Save.Day - a.Day));
            Notifications.Show(NotificationType.Info, marked ? "reallife_tech_partner_note_desk" : "reallife_tech_partner_note_desk_here",
                Data("partner", PartnerName(a.Kind, a.Who) ?? string.Empty, "firm", firm.File.Name, "product", p.Name, "days", left.ToString(PartnerInv)), 10f);
        }

        // ---------------------------------------------------------------- a new product that looks for a partner

        /// <summary>True when the new product page asks "Look for a partner": partnerships are on and the kind sells in a market (a game does not: the studio pitches its own).</summary>
        internal bool PartnerSeekOffered(ProductKind kind) => _partnersOn && _sectorOn && Save != null && kind != ProductKind.Game;

        /// <summary>
        /// A product started with the answer yes to "Look for a partner": the partner that fits it best and can be asked is asked to the table (the way to the desk is marked), or the
        /// player is told that none is free and where to see them. Returns true when a partner was asked.
        /// </summary>
        internal bool PartnerSeek(Product p)
        {
            FirmPlace firm = _partnersOn && p != null && Save != null ? FirmOf(p.Place) : null;
            if (firm == null)
            {
                return false;
            }
            int n = PartnerCandidates(firm, p, Save.Day);
            for (int i = 0; i < n; i++)
            {
                PartnerChoice x = _partnerChoices[i];
                if (x.Open)
                {
                    _pickFor = p.Id;
                    _pickKind = x.Kind;
                    _pickWho = x.Who;
                    return Ask(p.Place, p.Id, x.Kind, x.Who) == PartnerWhy.None;
                }
            }
            int why = PartnerRules.ProductWhy(_partners, SightOf(firm, p, Save.Day));
            if (why != PartnerWhy.None || n == 0)
            {
                // the product takes no partner at all, or none is looking at it: say that, not that a page lists who is free
                string none = why != PartnerWhy.None ? PartnerWhy.Key(why) : "reallife_tech_partner_none";
                Notifications.Show(NotificationType.Warning, none, Data("product", p.Name, "partner", string.Empty, "day", string.Empty), 8f);
                return false;
            }
            Notifications.Show(NotificationType.Warning, "reallife_tech_partner_note_seek_none", Data("product", p.Name, "firm", firm.File.Name), 8f);
            return false;
        }

        // ---------------------------------------------------------------- a firm's Partners and allies

        /// <summary>The card of a firm's Rivals section: its deals, the city's backings and alliances and the last deal that ended, written into a list of the director's own.</summary>
        internal List<ViewLine> PartnerCity(string place, IStudioFormat fmt)
        {
            _partnerCity.Clear();
            if (!_partnersOn || FirmOf(place) == null)
            {
                return _partnerCity;
            }
            _cityDealLines.Clear();
            _partnerAllies.Clear();
            for (int i = 0; i < _partners.Deals.Count; i++)
            {
                Partnership d = _partners.Deals[i];
                if (d.Place == place)
                {
                    _cityDealLines.Add(new PartnerViews.DealLine { Partner = d.Called, Product = d.Named, Until = PartnerRules.LastDay(d) });
                }
            }
            bool city = _rival != null && _ventureOn && !SharedCity.Follows(SectorShare.Part);
            for (int i = 0; city && i < _rival.Allies.Count; i++)
            {
                RivalryAlly a = _rival.Allies[i];
                RivalProduct r = a.Kind == RivalryCatalogue.AllyBacking ? StartupOf(a.Startup) : null;
                string other = a.Kind == RivalryCatalogue.AllyAlliance ? CompanyName(a.Other) : r != null ? r.Name : string.Empty;
                _partnerAllies.Add(new PartnerViews.AllyLine { Kind = a.Kind, Company = CompanyName(a.Company), Other = other, Until = a.End });
            }
            PartnerEnded ended = null;
            for (int i = 0; i < _partners.Log.Count && ended == null; i++)
            {
                ended = _partners.Log[i].Place == place ? _partners.Log[i] : null;
            }
            PartnerViews.City(_partnerCity, _cityDealLines, _partnerAllies, ended, fmt);
            return _partnerCity;
        }

        private static string CompanyName(int company) => company >= 0 && company < HiringCatalogue.RivalFirms.Length ? HiringCatalogue.RivalFirms[company] : string.Empty;
    }
}
