using System.Globalization;
using BigAmbitions.Mods;
using RealLifeOverhaul.Meta;
using RealLifeOverhaul.TestRun;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// The amenities' entry in the feature list, its keys written out whole as the options checks read them: its option (the pieces are laid at each
    /// load, so it takes the next load), its Guide page's figures and its test. It registers itself (<see cref="DescribesFeatureAttribute"/>). The test
    /// works when pressed or says why not in a notice, and is one of the city expansion's test run's checks. COST: built once, when the list is.
    /// </summary>
    [DescribesFeature]
    public static class AmenityGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static void DescribeFeature()
        {
            Features.Add("uptown_amenities", "reallife_meta_title_uptown_amenities")
                .About("reallife_guide_uptown_amenities_about").Help("reallife_guide_uptown_amenities")
                .Row(new ToggleOption(Settings.UptownAmenitiesId, "reallife_uptown_amenities_enabled", true, on => Settings.UptownAmenities = on))
                .Owns(Settings.UptownAmenitiesId)
                .NeedsReload(Settings.UptownAmenitiesId)
                .Fact("amn_weekday", () => AmenityCrowds.WeekdayFrom.ToString("00", Inv) + ":00")
                .Fact("amn_weekend", () => AmenityCrowds.WeekendFrom.ToString("00", Inv) + ":00")
                .Fact("amn_until", () => AmenityCrowds.Until.ToString("00", Inv) + ":00")
                .Fact("amn_zones", () => AmenityCrowds.ZonesMost.ToString(Inv))
                .Fact("amn_near", () => AmenityCrowds.Near.ToString("F0", Inv))
                .Fact("amn_squares", () => AmenityRules.CountOf(AmenityKind.Square).ToString(Inv))
                .Fact("amn_runs", () => (AmenityRules.CountOf(AmenityKind.Pocket) + AmenityRules.CountOf(AmenityKind.Court) + AmenityRules.CountOf(AmenityKind.Playground)).ToString(Inv))
                .Fact("amn_pockets", () => AmenityRules.CountOf(AmenityKind.Pocket).ToString(Inv))
                .Fact("amn_courts", () => AmenityRules.CountOf(AmenityKind.Court).ToString(Inv))
                .Fact("amn_playgrounds", () => AmenityRules.CountOf(AmenityKind.Playground).ToString(Inv))
                .Check("reallife_uptown_amenities_test_check", AmenityDirector.TestAmenities, "Uptown check (amenities)")
                .Check("reallife_uptown_amenities_crowd_check", AmenityDirector.TestCrowds, "Uptown check (amenities crowds)", RunPlace.UptownLot, RunPhase.BeforeLoad, 20f)
                .Check("reallife_uptown_amenities_cost_check", AmenityDirector.TestCost, "Uptown check (amenities frame cost)", RunPlace.UptownLot, RunPhase.BeforeLoad, 30f);
        }
    }
}
