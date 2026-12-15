using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The feature's entry in the feature list, and its Guide page's figures from <see cref="PocketCatalogue"/>, filled when the page opens.</summary>
    public static class PocketGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("economy_pocket", "reallife_meta_title_economy_pocket")
                .About("reallife_guide_economy_pocket_about").Help("reallife_guide_economy_pocket")
                .Owns(Settings.EconomyPocketId)
                .OnFrom(Settings.EconomyPocketId, Intensity.Realistic)
                .Data(PocketStore.Key)
                .Test("reallife_pocket_test_fill", "reallife_pocket_test_empty", "reallife_pocket_test_rob", "reallife_pocket_test_check", "reallife_pocket_test_open",
                    "reallife_pocket_test_mark", "reallife_pocket_test_machines")
                .Fact("pocket_start", () => Guide.Money(Prices.At(PocketCatalogue.Start)))
                .Fact("pocket_times", () => PocketCatalogue.TheftTimes.ToString(Inv))
                .Fact("pocket_most", () => Guide.Percent(PocketCatalogue.TheftMostShare))
                .Fact("pocket_moves", () => PocketCatalogue.MovesShown.ToString(Inv))
                .Fact("atm_limit", () => Guide.Money(Prices.At(PocketCatalogue.DayLimit)))
                .Fact("atm_least", () => Guide.Money(Prices.At(PocketCatalogue.Least)))
                .Fact("atm_fee", () => Guide.Money(Prices.At(PocketCatalogue.FeeForeign)))
                .Fact("atm_small", () => Guide.Money(Prices.At(PocketCatalogue.QuickSmall)))
                .Fact("atm_large", () => Guide.Money(Prices.At(PocketCatalogue.QuickLarge)))
                .Cleanup(() => PocketDirector.Instance?.StopAll())
                .ResetData(() => PocketDirector.Instance?.Forget());
        }
    }
}
