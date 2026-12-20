using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The director's part of the product planning pages: what the pages read of the markets and the firm's crew, nothing they change but the firm's wanted pace.</summary>
    public sealed partial class TechDirector
    {
        /// <summary>
        /// The buyers of the market a product of a kind sold to a segment would sell into today, or -1 with the living markets off (the old fixed ceiling, <see cref="FirmsCatalogue.Market"/>,
        /// is then the market's size). COST: a lookup.
        /// </summary>
        internal long BuyersToday(ProductKind kind, int segment)
        {
            int market = SectorRules.MarketOf(kind, segment);
            return _sectorOn && _sector != null && market >= 0 && market < _sector.Markets.Length && _sector.Markets[market] != null ? Math.Max(0L, _sector.Markets[market].Buyers) : -1L;
        }

        /// <summary>The points a day a firm's plan is worked out for, as it is kept: 0 while the plan is for the team as it is.</summary>
        internal int WantAt(string place)
        {
            Firm file = _firmsOn && place != null ? _firmsFile.FirmAt(place) : null;
            return file != null ? file.Want : 0;
        }

        /// <summary>
        /// Sets the points a day a firm's plan page is worked out for (a step of <see cref="PlanRules.Steps"/>, or a typed number held to the range); 0 puts it back to the team as
        /// it is.
        /// </summary>
        internal void SetWant(string place, int points)
        {
            Firm file = _firmsOn && place != null ? _firmsFile.FirmAt(place) : null;
            if (file == null)
            {
                return;
            }
            file.Want = PlanRules.Kept(points);
            ChangedTech();
        }

        /// <summary>
        /// A firm's plan for a product built by the firms' rule, as a section of a page (PlanViews): the firm's own people by craft and the points they make on a day at work, beside what the
        /// plan wants at the pace the player set, and the days to the release with the points that reach the product, their days off among them. <paramref name="p"/> is the product, or null
        /// on the new product's page, where <paramref name="scope"/> is the size chosen for a game. Null where the firm has no plan to give, for a product on support only, and for a studio's
        /// game, whose pages write their own (StudioViews). COST: a pass over the people and the firm's products when a page is written.
        /// </summary>
        internal ViewSection PlanSection(FirmPlace firm, ProductKind kind, Product p, int scope, IStudioFormat fmt, bool withChoice)
        {
            if (!_firmsOn || firm == null || Save == null || kind == ProductKind.Game && StudioRuns(firm.File.K) || p != null && SupportOnly(p.Id))
            {
                return null;   // a product on support only is given no work, so it has no release to plan a team for (Tech/Support)
            }
            SectorTeam t = TeamAt(firm.File.Place);
            bool living = _sectorOn && SectorRules.MarketOf(kind, 0) >= 0;
            bool full = p != null && !living && p.K != ProductKind.Game && p.Features >= FirmsCatalogue.FeaturesMost;   // the firms' own rule builds no feature past its most
            long own = PlanReach(firm, p), partner = PartnerGives(p, (int)Math.Min(int.MaxValue, own));
            var input = new PlanInput
            {
                Kind = kind, Living = living, Focus = firm.File.Focus, Crew = firm.Team, Wanted = firm.File.Want, DaysAWeek = FirmsRules.DaysAWeek(firm.Days),
                Left = full ? 0 : p != null ? PlanRules.PointsLeft(p) : PlanRules.PointsToLaunch(kind, scope),
                People = new[] { t.Builders + t.Ml, t.Designers, t.Product, t.Testers }, Now = own + partner, Partner = partner, Owe = p != null ? p.Owe : 0,
                Extra = living && p != null ? p.Edge.Pace : 0, Debt = firm.File.Debt
            };
            return PlanViews.Section(PlanRules.Build(input), TechText.ProductName(kind), fmt, withChoice);
        }

        // The firm's own engineers' points a day that reach a product: what its last day at work gave it, else (no day since the save was loaded, or a product not started yet) its share of the points
        // the firm's contracts leave, by the weights of the firm's products, a new one at the weight every product starts with. One on support only takes no share, as on the firm's day.
        private long PlanReach(FirmPlace firm, Product p)
        {
            int given = p == null ? -1 : firm.DayOff ? p.Usual : p.Put;
            if (given >= 0)
            {
                return given;
            }
            long shares = p == null ? new Product().Share : 0;
            for (int i = _firmsFile.FirstAt(firm.File.Place); i >= 0; i = _firmsFile.NextAt(i))
            {
                Product q = _firmsFile.Products[i];
                shares += q.Place == firm.File.Place && q.Stage < 2 && !SupportOnly(q.Id) ? Math.Max(0, q.Share) : 0;
            }
            long free = Math.Max(0L, firm.Team.Engineering - firm.Contracted), mine = p == null ? new Product().Share : Math.Max(0, p.Share);
            return shares > 0 ? free * mine / shares : 0;
        }
    }
}
