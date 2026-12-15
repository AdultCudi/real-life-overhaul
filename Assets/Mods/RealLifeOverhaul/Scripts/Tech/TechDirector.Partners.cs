using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Partnerships (Tech/Partners, the plan's section 4), under the sector and its own option: a product of the player's firms builds with a partner's points, takes the partner's sales and
    /// pays its share of the takings, and the partner carries its part of the costs, for the term agreed at the firm's desk (TechDirector.PartnerDesk). The rules are PartnerRules'; this part
    /// reads the game into them, works a deal's day inside the firms' day (the partner's points joining the product's build, its share and costs booked after the product sold) and tells
    /// what changed. With the option off, nothing runs and the deals stand still in the save, their clocks given back when it is on again. COST: a pass over the deals (at most one a product)
    /// inside the firms' day and a few comparisons per product; the partners of a page are listed only when it is written; nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private PartnerFile _partners;
        private bool _partnersOn;
        private readonly List<PartnerChoice> _partnerChoices = new List<PartnerChoice>(PartnerCatalogue.CandidatesMost + 2);
        private readonly List<PartnerStartup> _partnerStartups = new List<PartnerStartup>(8);
        private int _partnerDeals, _partnerWorking;                  // the day's own check: deals worked, products that had a partner's points
        private long _partnerPointsDay, _partnerPaidDay, _partnerCarriedDay;

        private static readonly CultureInfo PartnerInv = CultureInfo.InvariantCulture;
        private static readonly int HotDayPartners = HotSpots.Slot("Tech: day, partnerships");

        /// <summary>What partnerships keep; null while the part is off.</summary>
        public PartnerFile Partnerships => _partnersOn ? _partners : null;

        /// <summary>True while partnerships run: the options want them and the sector runs.</summary>
        internal bool PartnersOn => _partnersOn;

        // ---------------------------------------------------------------- start, stop and the save

        private void StartPartners()
        {
            PartnerFile file = PartnerStore.Load(Save.modData, out int version);
            bool fresh = file == null;
            if (fresh)
            {
                file = new PartnerFile { Seed = new System.Random().Next(1, int.MaxValue) };
            }
            _partners = file;
            _partnersOn = true;
            TechBridges.PartnerSessionsNow(true);
            Logger?.Info("Tech: partnerships " + (fresh ? "opened for this save" : "loaded (version " + version + ")") + " on day " + Save.Day + ": " + _partners.Deals.Count + " deal(s), "
                         + _partners.Approaches.Count + " approach(es) to a desk.");
            ChangedTech();
        }

        private void StopPartners(bool keep)
        {
            if (!_partnersOn)
            {
                return;
            }
            if (keep && Save != null && _partners != null)
            {
                WritePartners(Save.modData);
            }
            _partnersOn = false;
            TechBridges.PartnerSessionsNow(false);
            _partnerChoices.Clear();
            _partnerStartups.Clear();
            ChangedTech();
        }

        private void WritePartners(Dictionary<string, string> data)
        {
            if (_partners != null && data != null)
            {
                data[PartnerStore.Key] = PartnerStore.Write(_partners);
            }
        }

        /// <summary>For the save tools: the part's line is forgotten; the timer starts it again, empty.</summary>
        public void ForgetPartners()
        {
            try
            {
                StopPartners(false);
                _partners = null;
                Save?.modData?.Remove(PartnerStore.Key);
            }
            catch (Exception e)
            {
                Fault("the save tools", e);
            }
        }

        // ---------------------------------------------------------------- what the rules are told

        // A product that can take a partner under the sector: a product of a kind that sells in a shared market, not withdrawn. Games are the studio's.
        private bool PartnerProduct(Product p) => p != null && _sectorOn && p.Stage < 2 && p.K != ProductKind.Game && SectorRules.MarketOf(p) >= 0;

        private PartnerSight SightOf(FirmPlace firm, Product p, int day)
        {
            int market = SectorRules.MarketOf(p);
            PartnerStartups(day);
            return new PartnerSight
            {
                Place = p.Place, ProductId = p.Id, Market = market, Day = day, Reputation = firm.File.Reputation, Features = p.Features,
                MarketAverage = market >= 0 && _sector != null ? _sector.Markets[market].Average : 1, Live = p.Live && p.Users > 0, Partnerable = PartnerProduct(p),
                Relationships = TechBridges.SkillNow(TalentCatalogue.Relationships), Selling = TechBridges.SkillNow(TalentCatalogue.Selling), Law = TechBridges.SkillNow(TalentCatalogue.Law),
                Startups = _partnerStartups
            };
        }

        // The startups with a product that are running and that no listed company has bought: the venture part knows them, the sector has their product. None for a guest, whose city is the host's.
        private void PartnerStartups(int day)
        {
            _partnerStartups.Clear();
            if (!_ventureOn || _sector == null || SharedCity.Follows(SectorShare.Part))
            {
                return;
            }
            for (int i = 0; i < _sector.Rivals.Count; i++)
            {
                RivalProduct r = _sector.Rivals[i];
                if (r.Startups && r.Startup > 0 && StartupRuns(r))
                {
                    _partnerStartups.Add(new PartnerStartup { Id = r.Startup, Stage = r.Stage, Market = r.Market, Name = r.Name });
                }
            }
        }

        // A startup is still a partner to have: it runs and no listed company has bought its product.
        private bool StartupRuns(RivalProduct r)
        {
            Startup s = _venture != null ? _venture.StartupOf(r.Startup) : null;
            return s != null && s.Alive && !RivalryRules.Kept(_rival, r);
        }

        private RivalProduct StartupOf(int id) => _sector != null ? _sector.StartupProduct(id) : null;

        // A startup that is no longer a partner to have: its product is gone from the sector, it has failed or been sold, or a listed company has bought it.
        private bool StartupGone(int id)
        {
            RivalProduct r = StartupOf(id);
            return r == null || !StartupRuns(r);
        }

        // The most points a day a deal's partner can put on the product today: a listed company's project team, a startup's team by the rounds it has raised (none while it cannot be read).
        private int PartnerCap(Partnership d)
        {
            if (d.Kind != PartnerKind.Startup)
            {
                return PartnerRules.Cap(d.Kind, d.Who, 0);
            }
            RivalProduct r = StartupOf(d.Who);
            return r != null ? PartnerRules.Cap(d.Kind, d.Who, r.Stage) : 0;
        }

        private bool PartnerSells(Partnership d, Product p)
        {
            RivalProduct r = d.Kind == PartnerKind.Startup ? StartupOf(d.Who) : null;
            return PartnerRules.SellsIn(d.Kind, d.Who, SectorRules.MarketOf(p), r != null ? r.Market : -1);
        }

        // ---------------------------------------------------------------- the firms' day

        /// <summary>
        /// Before the markets are begun: the days the part was off given back to every deal's clock, the firm's name watched, and each deal that ends today ended (its advance owed or let go, a
        /// line in the log and a notice). Then the approaches and refusals that have lapsed are cleared.
        /// </summary>
        private void PartnersBegin(int day)
        {
            using var hotSpot = HotSpots.Time(HotDayPartners);
            PartnerFile f = _partners;
            _partnerDeals = _partnerWorking = 0;
            _partnerPointsDay = _partnerPaidDay = _partnerCarriedDay = 0;
            int off = f.Resume(day);
            if (off > 0)
            {
                Logger?.Info("Tech: partnerships were off for " + off + " day(s): every deal's clock moved on by as many, so nothing lapsed meanwhile.");
            }
            f.LastDay = day;
            if (f.Since < 0)
            {
                f.Since = day;
            }
            for (int i = f.Deals.Count - 1; i >= 0; i--)
            {
                Partnership d = f.Deals[i];
                Product p = _firmsFile.ProductOf(d.ProductId);
                FirmPlace firm = FirmOf(d.Place);
                if (p != null)
                {
                    d.Named = p.Name;
                }
                if (firm != null)
                {
                    PartnerRules.Watch(d, firm.File.Reputation);
                }
                bool gone = p == null || p.Stage >= 2 || _firmsFile.FirmAt(d.Place) == null;
                bool partnerGone = d.Kind == PartnerKind.Startup && _ventureOn && !SharedCity.Follows(SectorShare.Part) && StartupGone(d.Who);
                int why = PartnerRules.EndWhy(d, day, gone, partnerGone);
                if (why != PartnerEnd.None)
                {
                    PartnerEnds(d, why, day);
                }
                else if (PartnerRules.Expiring(d, day))
                {
                    TellTech(NotificationType.Info, "reallife_tech_partner_note_expiring", Data("partner", d.Called, "firm", firm != null ? firm.File.Name : string.Empty, "product", d.Named,
                        "days", PartnerCatalogue.ExpiringDays.ToString(PartnerInv)), TabProducts, TechApp.ProductRow + d.ProductId);
                }
            }
            for (int i = f.Approaches.Count - 1; i >= 0; i--)
            {
                PartnerApproach a = f.Approaches[i];
                Product p = _firmsFile.ProductOf(a.ProductId);
                if (day - a.Day > PartnerCatalogue.ApproachDays || p == null || p.Stage >= 2 || FirmOf(a.Place) == null)
                {
                    f.Approaches.RemoveAt(i);
                }
            }
            for (int i = f.Refusals.Count - 1; i >= 0; i--)
            {
                if (f.Refusals[i].Until <= day || _firmsFile.ProductOf(f.Refusals[i].ProductId) == null)
                {
                    f.Refusals.RemoveAt(i);
                }
            }
        }

        /// <summary>After the firms' day: the self check of the part, once a day with Developer diagnostics on.</summary>
        private void PartnersEnd(int day)
        {
            if (Verbose)
            {
                Logger?.Info("Tech check (partners, day " + day + "): " + _partnerDeals + " deal(s), " + _partnerWorking + " with points today, " + _partnerPointsDay + " point(s), paid "
                             + _partnerPaidDay.ToString(PartnerInv) + ", carried " + _partnerCarriedDay.ToString(PartnerInv) + " (cents at the start's prices): PASS");
            }
        }

        /// <summary>
        /// The partner's points a day on a product of the player's, added to the firm's own in the product's build; the ledger of effort takes both, once for a day. Nothing for a product with
        /// no partner. <paramref name="own"/> is the points the firm's day gave the product.
        /// </summary>
        private int PartnerPoints(Product p, int own, int day, bool held)
        {
            Partnership d = _partnersOn ? _partners.DealFor(p.Id) : null;
            if (d == null)
            {
                return 0;
            }
            int points = held ? 0 : PartnerRules.Points(PartnerCap(d), own, d.Help);   // a model held for its safety checks is built by nobody, the partner's money and sales still count their time
            _partnerDeals++;
            if (!PartnerRules.Accrue(d, day, held ? 0 : own, points))
            {
                return 0;
            }
            _partnerWorking += points > 0 ? 1 : 0;
            _partnerPointsDay += points;
            return points;
        }

        /// <summary>The awareness a partner's sales add to a product today, thousandths; 0 for a product with no partner or one asked for no sales.</summary>
        private int PartnerBoost(Product p)
        {
            Partnership d = _partnersOn ? _partners.DealFor(p.Id) : null;
            return d != null ? PartnerRules.Boost(d.Brings, PartnerSells(d, p)) : 0;
        }

        /// <summary>
        /// A product's day of money after it sold: the partner's share of the takings (the part that earns the advance back is not paid out) booked as a cost of the firm, and the part of the
        /// hosting and marketing the partner carries booked as money in. Cents at the start's prices in the deal, today's prices in the books, dated the day that ended.
        /// </summary>
        private void PartnerBooks(FirmPlace firm, Product p, ProductDay r, int level, int day)
        {
            Partnership d = _partnersOn ? _partners.DealFor(p.Id) : null;
            if (d == null || d.LastDay != day)
            {
                return;
            }
            int share = PartnerRules.Share(d);
            PartnerDay x = PartnerRules.Settle(share, PartnerRules.Carry(d.Costs, share), r.Takings, r.Hosting, r.Marketing, d.Owed);
            d.Recouped += x.Repaid;
            d.Paid += x.Paid;
            d.Carried += x.Carried;
            _partnerPaidDay += x.Paid;
            _partnerCarriedDay += x.Carried;
            PartnerGame.Share(x.Paid * level / 1000, firm.Reg, d.Called, day - 1);
            PartnerGame.Costs(x.Carried * level / 1000, firm.Reg, d.Called, day - 1);
        }

        // ---------------------------------------------------------------- the end of a deal

        /// <summary>
        /// A deal over: what the advance has not earned back is given back when the player called it off or the product or firm is gone (at no address for a firm that is gone, so closing one
        /// never keeps a partner's money) and let go otherwise; the deal leaves the list, a line goes into the log and the player is told.
        /// </summary>
        private void PartnerEnds(Partnership d, int why, int day)
        {
            FirmPlace firm = FirmOf(d.Place);
            long owed = PartnerRules.OwedAt(why, d);
            long forgiven = PartnerRules.ForgivenAt(why, d);
            if (owed > 0)
            {
                PartnerGame.Return(Level(owed), why == PartnerEnd.Gone ? null : firm != null ? firm.Reg : null, d.Called);
            }
            _partners.Deals.Remove(d);
            _partners.Say(new PartnerEnded { Day = day, Place = d.Place, Called = d.Called, Product = d.Named, Why = why, Paid = d.Paid, Carried = d.Carried });
            long sum = owed > 0 ? owed : forgiven;
            string key = PartnerText.EndKey(why, sum > 0);
            TellTech(why == PartnerEnd.Name ? NotificationType.Warning : NotificationType.Info, key,
                Data("partner", d.Called, "firm", firm != null ? firm.File.Name : string.Empty, "product", d.Named, "amount", TechText.Cents(Level(sum))),
                TabProducts, TechApp.ProductRow + d.ProductId);
            if (Verbose)
            {
                Logger?.Info("Tech check (partner ends, day " + day + "): " + d.Called + " on " + d.Named + " ended by " + why + ", owed " + owed + ", let go " + forgiven + ", paid "
                             + d.Paid + ", carried "
                             + d.Carried + " (cents at the start's prices): PASS");
            }
            ChangedTech();
        }

        // ---------------------------------------------------------------- what a page and its buttons ask

        /// <summary>
        /// The partners a product could ask to the table, best fit first, in a list that is the director's own (written again at each call): empty for a product that cannot take one or has one.
        /// </summary>
        internal IReadOnlyList<PartnerChoice> PartnerChoices(string place, int productId)
        {
            _partnerChoices.Clear();
            Product p = _partnersOn ? _firmsFile.ProductOf(productId) : null;
            FirmPlace firm = p != null ? FirmOf(p.Place) : null;
            if (firm != null && p.Place == place && Save != null)
            {
                PartnerRules.Candidates(_partners, SightOf(firm, p, Save.Day), _partnerChoices);
            }
            return _partnerChoices;
        }

        /// <summary>Why a product cannot take a partner at all (a <see cref="PartnerWhy"/>), or none: for the card that says why it offers none.</summary>
        internal int PartnerProductWhy(string place, int productId)
        {
            Product p = _partnersOn ? _firmsFile.ProductOf(productId) : null;
            FirmPlace firm = p != null ? FirmOf(p.Place) : null;
            if (firm == null || p.Place != place || Save == null)
            {
                return PartnerWhy.Product;
            }
            return PartnerRules.ProductWhy(_partners, SightOf(firm, p, Save.Day));
        }

        /// <summary>
        /// Asks a partner to the table for a product: the approach is kept for the firm's desk (one a firm, the newest replacing the last) and the way to the desk is marked and told. A deal
        /// in its last days can be asked again by its own partner, to renew it. Returns <see cref="PartnerWhy.None"/>, or why not (told, too).
        /// </summary>
        internal int Ask(string place, int productId, int kind, int who)
        {
            Product p = _partnersOn ? _firmsFile.ProductOf(productId) : null;
            FirmPlace firm = p != null ? FirmOf(p.Place) : null;
            if (firm == null || p.Place != place || Save == null)
            {
                return PartnerWhy.Product;
            }
            int day = Save.Day;
            string name;
            Partnership d = _partners.DealFor(productId);
            PartnerRefusal said = _partners.RefusalOf(productId, kind, who);
            if (d != null && said != null && said.Until > day)
            {
                Notifications.Show(NotificationType.Warning, PartnerWhy.Key(PartnerWhy.Refused), Data("partner", d.Called, "product", p.Name, "day", TechText.Day(said.Until)), 8f);
                return PartnerWhy.Refused;
            }
            if (d != null && RenewableBy(d, kind, who, day) && PartnerProduct(p))
            {
                name = d.Called;
            }
            else
            {
                PartnerSight s = SightOf(firm, p, day);
                PartnerRules.Candidates(_partners, s, _partnerChoices);
                PartnerChoice x = null;
                for (int i = 0; i < _partnerChoices.Count && x == null; i++)
                {
                    x = _partnerChoices[i].Kind == kind && _partnerChoices[i].Who == who ? _partnerChoices[i] : null;
                }
                int why = PartnerRules.ProductWhy(_partners, s);
                why = why != PartnerWhy.None ? why : x == null ? PartnerWhy.Product : x.Why;
                if (why != PartnerWhy.None)
                {
                    Notifications.Show(NotificationType.Warning, PartnerWhy.Key(why),
                        Data("partner", x != null ? x.Name : string.Empty, "product", p.Name, "day", TechText.Day(x != null ? x.Until : 0)), 8f);
                    return why;
                }
                name = x.Name;
            }
            PartnerApproach a = _partners.ApproachOf(place);
            if (a == null)
            {
                a = new PartnerApproach { Place = place };
                _partners.Approaches.Add(a);
            }
            a.ProductId = productId;
            a.Kind = kind;
            a.Who = who;
            a.Day = day;
            bool marked = PartnerGame.Route(place);
            Notifications.Show(NotificationType.Info, marked ? "reallife_tech_partner_note_desk" : "reallife_tech_partner_note_desk_here",
                Data("partner", name, "firm", firm.File.Name, "product", p.Name, "days", PartnerCatalogue.ApproachDays.ToString(PartnerInv)), 10f);
            ChangedTech();
            return PartnerWhy.None;
        }

        // A deal is renewed by its own partner in its last days, with no notice given.
        private static bool RenewableBy(Partnership d, int kind, int who, int day) => d.Kind == kind && d.Who == who && d.Notice == 0 && d.End - day <= PartnerCatalogue.ExpiringDays;

        /// <summary>
        /// The player calls a deal off, after the question box: a notice of thirty days runs, everything goes on meanwhile, then it ends and what the advance has not earned back is given back.
        /// Refused, with the sum told, when the wallet cannot cover it now. True when the notice is given.
        /// </summary>
        internal bool EndDeal(int dealId)
        {
            Partnership d = _partnersOn ? _partners.DealOf(dealId) : null;
            if (d == null || Save == null)
            {
                return false;
            }
            FirmPlace firm = FirmOf(d.Place);
            long owed = Level(d.Owed);
            if (owed > VentureGame.Cash)
            {
                Notifications.Show(NotificationType.Warning, "reallife_tech_partner_note_calloff_cash", Data("partner", d.Called, "amount", TechText.Cents(owed)), 8f);
                return false;
            }
            if (!PartnerRules.CallOff(d, Save.Day))
            {
                return false;
            }
            Notifications.Show(NotificationType.Info, "reallife_tech_partner_note_calling",
                Data("partner", d.Called, "product", d.Named, "firm", firm != null ? firm.File.Name : string.Empty, "day", TechText.Day(d.Notice)), 10f);
            ChangedTech();
            return true;
        }
    }
}
