using System.Globalization;
using BigAmbitions.Mods;
using RealLifeOverhaul.Meta;
using RealLifeOverhaul.Schools;
using RealLifeOverhaul.TestRun;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The universities' entry in the feature list, its keys written out whole as the options checks read them: its option, its line in the save, its Guide page's
    /// figures, its test entries and its clean-up. It registers itself (<see cref="DescribesFeatureAttribute"/>). Each test works when pressed or says why not in a
    /// notice, and is one of the test run's checks (its .Check line), pressed where the player stands; the put back at the run's end.
    /// </summary>
    [DescribesFeature]
    public static class UniversityGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static void DescribeFeature()
        {
            Features.Add("universities", "reallife_meta_title_universities")
                .About("reallife_guide_universities_about").Help("reallife_guide_universities")
                .Row(new ToggleOption(Settings.PrivateUniversityId, "reallife_university_enabled", true, on => Settings.PrivateUniversity = on))
                .Owns(Settings.PrivateUniversityId)
                .Data(UniversityStore.Key, UniversityStore.TestKey)
                .ResetData(UniversityDirector.Forget)
                .Fact("uni_charter_fee", () => Guide.Money(UniversityGame.Today(UniversityRules.CharterFee)))
                .Fact("uni_charter_days", () => UniversityRules.CharterDays.ToString(Inv))
                .Fact("uni_charter_staff", () => UniversityRules.CharterStaff.ToString(Inv))
                .Fact("uni_charter_desks", () => UniversityRules.CharterDesks.ToString(Inv))
                .Fact("uni_fair_fee", () => Guide.Money(UniversityGame.Today(UniversityRules.FairFee)))
                .Fact("uni_fee_least", () => Guide.Money(UniversityGame.Today(UniversityRules.FeeLeast)))
                .Fact("uni_fee_most", () => Guide.Money(UniversityGame.Today(UniversityRules.FeeMost)))
                .Fact("uni_places_per_staff", () => UniversityRules.PlacesPerStaff.ToString(Inv))
                .Fact("uni_places_most", () => UniversityRules.PlacesMost.ToString(Inv))
                .Fact("uni_scholar_most", () => UniversityRules.ScholarMost.ToString(Inv))
                .Fact("uni_ratio", () => UniversityRules.RatioTarget.ToString(Inv))
                .Fact("uni_pool_least", () => UniversityRules.PoolLeast.ToString(Inv))
                .Fact("uni_term_days", () => SchoolRules.TermDays(GameCalendar.DaysPerYear).ToString(Inv))
                .Fact("uni_grad_days", () => UniversityRules.GraduationDays.ToString(Inv))
                .Fact("uni_lecture_most", () => UniversityRules.LectureMost.ToString(Inv))
                .Fact("uni_grant_day", () => Guide.Money(UniversityGame.Today(UniversityRules.GrantDay)))
                .Fact("uni_audit_chance", () => UniversityRules.AuditChance.ToString(Inv))
                .Fact("uni_audit_gap", () => UniversityRules.AuditGap.ToString(Inv))
                .Fact("uni_gone_days", () => UniversityRules.GoneDays.ToString(Inv))
                .Fact("uni_league_count", () => (UniversityLeague.Count - 1).ToString(Inv))
                .Fact("uni_found_from", () => UniversityLeague.FoundFrom.ToString(Inv))
                .Fact("uni_found_to", () => (UniversityLeague.FoundFrom + UniversityLeague.FoundSpan - 1).ToString(Inv))
                .Fact("uni_demand", () => UniversityLeague.DemandPerCent.ToString(Inv))
                .Fact("uni_refound_years", () => UniversityLeague.RefoundYears.ToString(Inv))
                .Fact("uni_feed_per", () => UniversityRules.FeedPer.ToString(Inv))
                .Fact("uni_feed_most", () => UniversityRules.FeedMost.ToString(Inv))
                .Check("reallife_university_test_lack", UniversityDirector.TestLack, "Universities check (lack)")
                .Check("reallife_university_test_charter", UniversityDirector.TestCharter, "Universities check (charter)")
                .Check("reallife_university_test_results", UniversityDirector.TestResults, "Universities check (results day)")
                .Check("reallife_university_test_board", UniversityDirector.TestBoard, "Universities check (board)")
                .Check("reallife_university_test_league", UniversityDirector.TestLeague, "Universities check (league)")
                .Check("reallife_university_test_open", UniversityDirector.TestOpen, "Universities check (open)")
                .Check("reallife_university_test_back", UniversityDirector.TestBack, "Universities check (back)", RunPlace.Here, RunPhase.End)
                .Cleanup(() => UniversityDirector.Instance?.StandDown("its things were put away"));
        }
    }
}
