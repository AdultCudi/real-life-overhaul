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
        /// A firm's plan for a product built by the firms' rule, as a section of a page (PlanViews): the firm's own people by craft and the points they make a day, beside what the
        /// plan wants at the pace the player set, and the days to the release with the points that reach the product. <paramref name="p"/> is the product, or null on the new
        /// product's page, where <paramref name="scope"/> is the size chosen for a game. Null where the firm has no plan to give, and for a studio's game, whose pages write their own
        /// (StudioViews). COST: a pass over the people and the firm's products when a page is written.
        /// </summary>
        internal ViewSection PlanSection(FirmPlace firm, ProductKind kind, Product p, int scope, IStudioFormat fmt, bool withChoice)
        {
            if (!_firmsOn || firm == null || Save == null || kind == ProductKind.Game && StudioRuns(firm.File.K))
            {
                return null;
            }
            SectorTeam t = TeamAt(firm.File.Place);
            bool living = _sectorOn && SectorRules.MarketOf(kind, 0) >= 0;
            bool full = p != null && !living && p.K != ProductKind.Game && p.Features >= FirmsCatalogue.FeaturesMost;   // the firms' own rule builds no feature past its most
            var input = new PlanInput
            {
                Kind = kind, Living = living, Focus = firm.File.Focus, Crew = firm.Crew, Wanted = firm.File.Want, Left = full ? 0 : p != null ? PointsLeft(p) : PointsToLaunch(kind, scope),
                People = new[] { t.Builders + t.Ml, t.Designers, t.Product, t.Testers }, Now = PlanReach(firm, p), Extra = living && p != null ? p.Edge.Pace : 0, Debt = firm.File.Debt
            };
            return PlanViews.Section(PlanRules.Build(input), TechText.ProductName(kind), fmt, withChoice);
        }

        // The engineers' points a day that reach a product: what its last day gave it, else (no day since the save was loaded, or a product not started yet) its share of the points the
        // firm's contracts leave, by the weights of the firm's products, a new one at the weight every product starts with.
        private long PlanReach(FirmPlace firm, Product p)
        {
            if (p != null && p.Put >= 0)
            {
                return p.Put;
            }
            long shares = p == null ? new Product().Share : 0;
            for (int i = _firmsFile.FirstAt(firm.File.Place); i >= 0; i = _firmsFile.NextAt(i))
            {
                Product q = _firmsFile.Products[i];
                shares += q.Place == firm.File.Place && q.Stage < 2 ? Math.Max(0, q.Share) : 0;
            }
            long free = Math.Max(0L, firm.Crew.Engineering - firm.Contracted), mine = p == null ? new Product().Share : Math.Max(0, p.Share);
            return shares > 0 ? free * mine / shares : 0;
        }

        /// <summary>The work points a new product of a kind needs before it can launch: its first features, or a game's whole size.</summary>
        internal static long PointsToLaunch(ProductKind kind, int scope)
        {
            if (kind == ProductKind.Game)
            {
                return FirmsCatalogue.GameScope[TalentCatalogue.Clamp(scope, 0, 2)];
            }
            long left = 0;
            for (int f = 0; f < FirmsCatalogue.LaunchFeatures; f++)
            {
                left += FirmsRules.FeatureCost(f);
            }
            return left;
        }

        /// <summary>
        /// The work points left to a product's next release by the firms' rule: what the launch needs while it is being built (a game's whole size), the next feature's cost once it is
        /// on sale. None for a withdrawn product, or a game on sale.
        /// </summary>
        internal static long PointsLeft(Product p)
        {
            if (p == null || p.Stage >= 2)
            {
                return 0;
            }
            if (p.K == ProductKind.Game)
            {
                return p.Stage == 0 ? Math.Max(0L, FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)] - (long)p.Progress) : 0;
            }
            long left = 0;
            int to = p.Stage == 0 ? Math.Max(p.Features + 1, FirmsCatalogue.LaunchFeatures) : p.Features + 1;
            for (int f = p.Features; f < to; f++)
            {
                left += FirmsRules.FeatureCost(f);
            }
            return Math.Max(0L, left - p.Progress);
        }
    }
}
