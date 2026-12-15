using System.Globalization;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>The Exchange House in the mod's feature list, and the figures its Guide page prints, each filled from the catalogue or the house when the page opens.</summary>
    public static class ExchangeGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("exchange_house", "reallife_meta_title_exchange_house")
                .About("reallife_guide_exchange_house_about").Help("reallife_guide_exchange_house")
                .Owns(Settings.ExchangeHouseId)
                .Data(ExchangeCatalogue.PlaceKey)
                .Fact("xh_address", () => ExchangeDirector.Instance != null ? ExchangeDirector.Instance.HouseName() : ExchangeRules.HomeAddress(null))
                .Fact("xh_book_days", () => ListingCatalogue.BookDays.ToString(Inv))
                .Fact("xh_audit_days", () => ListingCatalogue.AuditDays.ToString(Inv))
                .Fact("xh_reach", () => ExchangeCatalogue.ReachAtDoor.ToString("0.0", Inv))
                .Fact("xh_crowd_from", () => Ui.UiClock.HourFact(ExchangeCatalogue.CrowdFrom))
                .Fact("xh_crowd_to", () => Ui.UiClock.HourFact(ExchangeCatalogue.CrowdTo))
                .Fact("xh_register", () => ExchangeCatalogue.RegisterMost.ToString(Inv))
                .Cleanup(() => ExchangeDirector.Instance?.StopAll());
        }
    }
}
