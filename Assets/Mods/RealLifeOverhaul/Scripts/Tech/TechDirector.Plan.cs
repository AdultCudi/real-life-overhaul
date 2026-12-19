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

        /// <summary>Sets the points a day a firm's plan page is worked out for (one of <see cref="PlanRules.Steps"/>, or a typed number held to the range); 0 puts it back to the team as it is.</summary>
        internal void SetWant(string place, int points)
        {
            Firm file = _firmsOn && place != null ? _firmsFile.FirmAt(place) : null;
            if (file == null)
            {
                return;
            }
            file.Want = points <= 0 ? 0 : Math.Max(PlanRules.Steps[0], Math.Min(PlanRules.Most, points));
            ChangedTech();
        }

        /// <summary>
        /// A firm's plan for a kind of product as a section of a page (PlanViews), or null where the firm or the kind has none: the firm's own people by craft and the points they make a day,
        /// beside what the plan wants at the pace the player set. <paramref name="left"/> is the work points left to the release it names the days of (0: none to name).
        /// </summary>
        internal ViewSection PlanSection(FirmPlace firm, ProductKind kind, long left, IStudioFormat fmt, bool withChoice)
        {
            if (!_firmsOn || firm == null || Save == null)
            {
                return null;
            }
            SectorTeam t = TeamAt(firm.File.Place);
            var input = new PlanInput
            {
                Kind = kind, Focus = firm.File.Focus, Crew = firm.Crew, Wanted = firm.File.Want, Left = left,
                People = new[] { t.Builders + t.Ml, t.Designers, t.Product, t.Testers }
            };
            PlanResult r = PlanRules.Build(input);
            return PlanViews.Section(r, TechText.ProductName(kind), TechText.FocusName((Focus)r.Focus), fmt, firm.Crew.Faults, withChoice);
        }

        /// <summary>The work points left to a service product's next release: what the launch needs while it is being built, the next feature's cost once it is on sale.</summary>
        internal static long PointsLeft(Product p)
        {
            if (p == null || p.K == ProductKind.Game || p.Stage >= 2)
            {
                return 0;
            }
            long left = 0;
            int from = p.Features;
            int to = p.Stage == 0 ? FirmsCatalogue.LaunchFeatures : p.Features + 1;
            for (int f = from; f < to; f++)
            {
                left += FirmsRules.FeatureCost(f);
            }
            return Math.Max(0L, left - p.Progress);
        }
    }
}
