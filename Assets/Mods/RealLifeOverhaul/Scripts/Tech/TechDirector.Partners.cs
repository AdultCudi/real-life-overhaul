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
            CatchUpMoves(MoveRules.PartPartners);   // a firm moved while the part was off (or before it was) has its deals follow it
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

        // A product that can take a partner under the sector: a product of a kind that sells in a shared market, not withdrawn, or a game of the studio that has not ended.
        private bool PartnerProduct(Product p)
        {
            if (p == null || !_sectorOn || p.Stage >= 2)
            {
                return false;
            }
            return p.K == ProductKind.Game ? PartnerGameOf(p) != null : SectorRules.MarketOf(p) >= 0;
        }

        // The game a product is while the studio runs it and it has not ended; null for any other product, or while the studio is off.
        private GameDev PartnerGameOf(Product p)
        {
            GameDev g = _studioOn && _studio != null && p != null && p.K == ProductKind.Game ? _studio.GameOf(p.Id) : null;
            return g != null && g.Phase != (int)GamePhase.Ended ? g : null;
        }

        // A game whose record the studio has lost or whose run is over: its deal ends. Nothing is read while the studio is off, so a deal on a game stands still then.
        private bool PartnerGameOver(Product p)
        {
            if (p.K != ProductKind.Game || _studio == null)
            {
                return false;
            }
            GameDev g = _studio.GameOf(p.Id);
            return g == null || g.Phase == (int)GamePhase.Ended;
        }

        private PartnerSight SightOf(FirmPlace firm, Product p, int day)
        {
            int market = SectorRules.MarketOf(p);
            PartnerStartups(day);
            GameDev game = PartnerGameOf(p);
            FoundedFirm founded = _founding != null ? _founding.Of(p.Place) : null;
            return new PartnerSight
            {
                Place = p.Place, ProductId = p.Id, Market = market, Day = day, Reputation = firm.File.Reputation, Features = p.Features,
                MarketAverage = market >= 0 && _sector != null ? _sector.Markets[market].Average : 1,
                Live = game != null ? game.OnSale && game.Sold > 0 : p.Live && p.Users > 0, Partnerable = PartnerProduct(p), Game = game != null, Published = game != null && game.Published,
                NoDesks = !TechBridges.DesksNow(),
                Reseller = founded != null && founded.Channel == FoundCatalogue.ChannelPartner && founded.Partner >= 0 ? founded.Partner + 1 : 0,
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
            return s != null && s.Alive && !RivalryRules.Kept(_rival, r) && !RivalryBridges.HeldNow(s.Id);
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
                bool gone = p == null || p.Stage >= 2 || _firmsFile.FirmAt(d.Place) == null || PartnerGameOver(p);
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
                             + _partnerPaidDay.ToString(PartnerInv) + ", carried " + _partnerCarriedDay.ToString(PartnerInv) + " (cents at the start's prices): " + PartnerLedgerFault());
            }
        }

        // The day's self check: what a deal keeps must hold together (wanted: no sum below zero, no advance earned back beyond itself,
        // one deal a product, each at a firm that stands). PASS or the first fault.
        private string PartnerLedgerFault()
        {
            for (int i = 0; i < _partners.Deals.Count; i++)
            {
                Partnership d = _partners.Deals[i];
                if (d.Advance < 0 || d.Paid < 0 || d.Carried < 0 || d.Recouped < 0)
                {
                    return "deal " + d.Id + " holds a sum below zero";
                }
                if (d.Recouped > d.Advance)
                {
                    return "deal " + d.Id + " earned back more than its advance";
                }
                if (_partners.DealFor(d.ProductId) != d && _partners.DealFor(d.ProductId) != null)
                {
                    return "product " + d.ProductId + " has two deals";
                }
                if (_firmsFile.ProductOf(d.ProductId) != null && FirmOf(d.Place) == null)
                {
                    return "deal " + d.Id + " names a place with no firm: " + d.Place;
                }
            }
            return "PASS";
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

        // The points a day a product's partner puts in beside so many of the firm's own, as the deal stands: what a page reckons with, with nothing entered in its books. None without a deal.
        private int PartnerGives(Product p, int own)
        {
            Partnership d = _partnersOn && p != null ? _partners.DealFor(p.Id) : null;
            return d != null ? PartnerRules.Points(PartnerCap(d), own, d.Help) : 0;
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
            PartnerSettle(firm, d, r.Takings, r.Hosting, r.Marketing, level, day - 1);
        }

        // One day's money of a deal, cents at the start's prices into the ledger and at today's into the books: the partner's share (the part that earns the advance back is not paid out) as
        // a cost of the firm, the costs it carries as money in, dated.
        private void PartnerSettle(FirmPlace firm, Partnership d, long takings, long hosting, long marketing, int level, int dated)
        {
            int share = PartnerRules.Share(d);
            PartnerDay x = PartnerRules.Settle(share, PartnerRules.Carry(d.Costs, share), takings, hosting, marketing, d.Owed);
            d.Recouped += x.Repaid;
            d.Paid += x.Paid;
            d.Carried += x.Carried;
            _partnerPaidDay += x.Paid;
            _partnerCarriedDay += x.Carried;
            PartnerGame.Share(x.Paid * level / 1000, firm.Reg, d.Called, dated);
            PartnerGame.Costs(x.Carried * level / 1000, firm.Reg, d.Called, dated);
        }

        /// <summary>
        /// A game's crew for the day with its partner's points joined (the plan's section 4.9): the points go to the studio's engineers, designers and testers and the studio's build takes them in
        /// whole. The ledger takes the studio's points on the game and the partner's, once a day, while the game is built or a patch or project is worked on; a game on sale and left alone is not
        /// worked, so neither side's effort grows. <paramref name="partnerPoints"/> is what the partner put in today. A copy of the crew: the cached one is never written.
        /// </summary>
        private StudioCrew PartnerCrew(Product p, GameDev g, StudioCrew crew, long studioPoints, int share, int day, out int partnerPoints)
        {
            partnerPoints = 0;
            int own = PartnerRules.GameOwn(studioPoints, share);
            p.Put = own;   // what the page quotes as the points the studio puts on it
            Partnership d = _partners.DealFor(p.Id);
            if (d == null)
            {
                return crew;
            }
            _partnerDeals++;
            bool worked = share > 0 && (g.Building || g.Project != StudioRules.ProjectNone);
            int points = worked ? PartnerRules.Points(PartnerCap(d), own, d.Help) : 0;
            if (!worked || !PartnerRules.Accrue(d, day, own, points))
            {
                return crew;
            }
            partnerPoints = points;
            _partnerWorking += points > 0 ? 1 : 0;
            _partnerPointsDay += points;
            return PartnerRules.Crew(crew, points, share);
        }

        /// <summary>
        /// A game's day of money after it sold and its campaign ran: the partner's share of what the studio kept, and the part of the servers and the campaign it carries, booked as a product's
        /// are. Nothing for a game with no partner or a day with no takings and no costs.
        /// </summary>
        private void PartnerBooksGame(FirmPlace firm, Product p, long takings, long costs, int level, int dated)
        {
            Partnership d = _partnersOn ? _partners.DealFor(p.Id) : null;
            if (d == null || (takings <= 0 && costs <= 0))
            {
                return;
            }
            PartnerSettle(firm, d, takings, costs, 0, level, dated);
        }

        /// <summary>
        /// A firm's recurring revenue a year for pricing, cents: each live product's less the partner's share of it, so that what a buyer, a listing or a round pays for is the firm's own part and
        /// the partner's share is not sold twice. The pages keep the gross figure (<see cref="FirmsRules.Arr"/>). COST: a pass over the products of the firm, on a sale, a listing or a sheet.
        /// </summary>
        internal long ArrNet(string place)
        {
            if (!_partnersOn || _firmsFile == null)
            {
                return _firmsFile != null ? FirmsRules.Arr(_firmsFile, place) : 0L;
            }
            long arr = 0;
            for (int i = _firmsFile.FirstAt(place); i >= 0; i = _firmsFile.NextAt(i))
            {
                Product p = _firmsFile.Products[i];
                if (p.Place != place || !p.Live)
                {
                    continue;
                }
                Partnership d = _partners.DealFor(p.Id);
                long gross = FirmsRules.MonthlyRevenue(p) * 12;
                arr += d != null ? PartnerRules.ArrNet(gross, PartnerRules.Share(d)) : gross;
            }
            return arr;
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
                             + d.Carried + " (cents at the start's prices): " + (owed + forgiven == d.Owed && owed >= 0 && forgiven >= 0 ? "PASS" : "owed and let go do not add up to what was owed"));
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
                PartnerCandidates(firm, p, Save.Day);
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
        /// Asks a partner to the table for a product: the approach is kept for the firm's desk (one a firm: another product's talks wait until those are held, lapse or are called off,
        /// the same product's are asked again in place) and the way to the desk is marked and told. A deal in its last days can be asked again by its own partner, to renew it.
        /// Returns <see cref="PartnerWhy.None"/>, or why not (told, too).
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
            if (!TechBridges.DesksNow())
            {
                // the talks are held at the owner's desk, a desk session: with Desk sessions off nothing could be clicked there and the approach would only lapse
                Notifications.Show(NotificationType.Warning, PartnerWhy.Key(PartnerWhy.Desks), Data("partner", string.Empty, "product", p.Name, "day", string.Empty), 8f);
                return PartnerWhy.Desks;
            }
            Partnership d = _partners.DealFor(productId);
            PartnerRefusal said = _partners.RefusalOf(productId, kind, who);
            if (d != null && said != null && said.Until > day)
            {
                Notifications.Show(NotificationType.Warning, PartnerWhy.Key(PartnerWhy.Refused), Data("partner", d.Called, "product", p.Name, "day", said.Until.ToString(PartnerInv)), 8f);
                return PartnerWhy.Refused;
            }
            if (d != null && RenewableBy(d, kind, who, day) && PartnerProduct(p))
            {
                name = d.Called;
            }
            else
            {
                PartnerSight s = SightOf(firm, p, day);
                PartnerCandidates(firm, p, day);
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
                        Data("partner", x != null ? x.Name : string.Empty, "product", p.Name, "day", (x != null ? x.Until : 0).ToString(PartnerInv)), 8f);
                    return why;
                }
                name = x.Name;
            }
            PartnerApproach a = _partners.ApproachOf(place);
            if (a != null)
            {
                Product waiting = a.ProductId != productId && day - a.Day <= PartnerCatalogue.ApproachDays ? _firmsFile.ProductOf(a.ProductId) : null;
                if (waiting != null)
                {
                    // one partner waits at a firm's desk: another product's talks are held or called off first, not dropped without a word
                    Notifications.Show(NotificationType.Warning, PartnerWhy.Key(PartnerWhy.Waiting),
                        Data("partner", PartnerName(a.Kind, a.Who) ?? string.Empty, "product", waiting.Name, "day", (a.Day + PartnerCatalogue.ApproachDays).ToString(PartnerInv)), 8f);
                    return PartnerWhy.Waiting;
                }
            }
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

        /// <summary>
        /// The points a day the firm puts on a product, for what the card quotes and the desk signs on: as its last day at work gave them, and, before a day has run since the save was loaded (the
        /// figure is not saved), what its people would give it today, by the product's share of the firm's work: the engineers its contracts left, or for a game the studio's points.
        /// </summary>
        private int PartnerOwn(FirmPlace firm, Product p)
        {
            int given = firm != null && firm.DayOff ? p.Usual : p.Put;
            if (given >= 0)
            {
                return given;
            }
            if (firm == null || _firmsFile == null)
            {
                return 0;
            }
            bool game = PartnerGameOf(p) != null;
            long shares = 0;
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                Product q = _firmsFile.Products[i];
                bool counts = q.Place == p.Place && q.Stage < 2 && (!game || (_studio != null && _studio.GameOf(q.Id) != null));
                shares += counts ? Math.Max(0, q.Share) : 0;
            }
            if (shares <= 0)
            {
                return 0;
            }
            if (game)
            {
                long points = StudioPointsAt(p.Place) > 0 ? StudioPointsAt(p.Place) : firm.TeamPoints;
                return PartnerRules.GameOwn(points, (int)(Math.Max(0, p.Share) * 1000L / shares));
            }
            return (int)Math.Min(int.MaxValue, Math.Max(0L, firm.Team.Engineering - firm.Contracted) * Math.Max(0, p.Share) / shares);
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
            if (d.Notice > 0)
            {
                return false;
            }
            FirmPlace firm = FirmOf(d.Place);
            if (!PartnerRules.CanCallOff(d, Save.Day))
            {
                Notifications.Show(NotificationType.Info, "reallife_tech_partner_note_calloff_late",
                    Data("partner", d.Called, "product", d.Named, "day", d.End.ToString(PartnerInv), "days", PartnerCatalogue.NoticeDays.ToString(PartnerInv)), 8f);
                return false;
            }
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
                Data("partner", d.Called, "product", d.Named, "firm", firm != null ? firm.File.Name : string.Empty, "day", d.Notice.ToString(PartnerInv)), 10f);
            ChangedTech();
            return true;
        }
    }
}
