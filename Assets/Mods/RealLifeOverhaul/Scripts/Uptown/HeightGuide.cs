using System.Globalization;
using BigAmbitions.Mods;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Uptown
{
    /// <summary>
    /// The height zones' entry in the feature list, its keys written out whole as the options checks read them: its option (the look pick reads it at
    /// each load, the construction game's limits at once), its Guide page's figures and its test. It registers itself (<see cref="DescribesFeatureAttribute"/>).
    /// The test works when pressed or says why not in a notice, and is one of the city expansion's test run's checks.
    /// </summary>
    [DescribesFeature]
    public static class HeightGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static void DescribeFeature()
        {
            Features.Add("uptown_heights", "reallife_meta_title_uptown_heights")
                .About("reallife_guide_uptown_heights_about").Help("reallife_guide_uptown_heights")
                .Row(new ToggleOption(Settings.UptownHeightsId, "reallife_uptown_heights_enabled", true, on => Settings.UptownHeights = on))
                .Owns(Settings.UptownHeightsId)
                .NeedsReload(Settings.UptownHeightsId)
                .Fact("hgt_low_m", () => HeightRules.Cap(HeightRules.Low).ToString("0.#", Inv))
                .Fact("hgt_mid_m", () => HeightRules.Cap(HeightRules.Mid).ToString("0.#", Inv))
                .Fact("hgt_high_m", () => HeightRules.Cap(HeightRules.High).ToString("0.#", Inv))
                .Fact("hgt_tower_m", () => HeightRules.Cap(HeightRules.Tower).ToString("0.#", Inv))
                .Fact("hgt_low_floors", () => HeightRules.Storeys(HeightRules.Low).ToString(Inv))
                .Fact("hgt_mid_floors", () => HeightRules.Storeys(HeightRules.Mid).ToString(Inv))
                .Fact("hgt_high_floors", () => HeightRules.Storeys(HeightRules.High).ToString(Inv))
                .Check("reallife_uptown_heights_test_check", LifeDirector.TestHeights, "Uptown check (heights)");
        }
    }
}
