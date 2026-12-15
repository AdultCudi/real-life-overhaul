using System.Globalization;
using BigAmbitions.Mods;
using RealLifeOverhaul.Meta;
using RealLifeOverhaul.TestRun;

namespace RealLifeOverhaul.Schools
{
    /// <summary>
    /// The schools' entry in the feature list, its keys written out whole as the options checks read them: its option, its
    /// lines in the save, its Guide page's figures, its test entries and its clean-up. It registers itself
    /// (<see cref="DescribesFeatureAttribute"/>). Each test works when pressed or says why not in a notice, and is one of the
    /// city expansion's test run's checks (its .Check line), pressed where the player stands; the put back at the run's end.
    /// </summary>
    [DescribesFeature]
    public static class SchoolsGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static void DescribeFeature()
        {
            Features.Add("schools", "reallife_meta_title_schools")
                .About("reallife_guide_schools_about").Help("reallife_guide_schools")
                .Row(new ToggleOption(Settings.SchoolsId, "reallife_schools_enabled", true, on => Settings.Schools = on))
                .Row(new ToggleOption(Settings.SchoolSportId, "reallife_schools_sport_enabled", true, on => Settings.SchoolSport = on))
                .Owns(Settings.SchoolsId, Settings.SchoolSportId)
                .Data(SchoolStore.Key, SchoolStore.TestKey)
                .ResetData(SchoolsDirector.Forget)
                .Objects("RealLifeOverhaul Schools campus")
                .Fact("school_places", () => SchoolRules.Def(SchoolRules.CampusId).Capacity.ToString(Inv))
                .Fact("school_class", () => SchoolRules.ClassSize.ToString(Inv))
                .Fact("school_pool", () => SchoolRules.PrivatePool.ToString(Inv))
                .Fact("school_ratio", () => SchoolRules.RatioTarget.ToString(Inv))
                .Fact("school_inspect_days", () => SchoolRules.InspectEvery.ToString(Inv))
                .Fact("school_sale_days", () => SchoolRules.SaleDays.ToString(Inv))
                .Fact("school_asking", () => SchoolRules.AskingPremium.ToString(Inv))
                .Fact("school_sale_part", () => SchoolRules.SalePart.ToString(Inv))
                .Fact("school_poach", () => (SchoolRules.PoachPremium / 100 - 100).ToString(Inv))
                .Fact("school_age_from", () => ((int)SchoolRules.SchoolFrom).ToString(Inv))
                .Fact("school_age_to", () => ((int)SchoolRules.SchoolTo - 1).ToString(Inv))
                .Fact("school_count", () => SchoolRules.Count.ToString(Inv))
                .Fact("school_trusts", () => SchoolRules.Trusts.ToString(Inv))
                .Fact("school_hire_most", () => SchoolRules.HireMost.ToString(Inv))
                .Fact("school_head_days", () => SchoolRules.HeadHireDays.ToString(Inv))
                .Fact("school_pay_least", () => (SchoolRules.PayLeast / 100).ToString(Inv) + "%")
                .Fact("school_pay_most", () => (SchoolRules.PayMost / 100).ToString(Inv) + "%")
                .Fact("school_lift", () => SchoolRules.LiftReach.ToString(Inv))
                .Fact("school_sale_trust", () => (SchoolRules.SaleNameTrust / 10).ToString(Inv))
                .Fact("school_sale_council", () => (SchoolRules.SaleNameCouncil / 10).ToString(Inv))
                .Fact("school_trust_most", () => SchoolRules.TrustMost.ToString(Inv))
                .Fact("school_convert_fee", () => SchoolRules.ConvertFee.ToString(Inv))
                .Fact("school_convert_places", () => SchoolRules.ConvertPlacesMost.ToString(Inv))
                .Fact("school_net_step", () => SchoolRules.BackOfficeStep.ToString(Inv))
                .Fact("school_net_most", () => SchoolRules.BackOfficeMost.ToString(Inv))
                .Fact("school_shared_most", () => SchoolRules.SharedMost.ToString(Inv))
                .Fact("school_redeploy", () => SchoolRules.RedeployMost.ToString(Inv))
                .Fact("school_name_most", () => SchoolRules.NameMost.ToString(Inv))
                .Fact("school_fund_most", () => SportRules.FundMost.ToString(Inv))
                .Fact("school_fund_day", () => Guide.Money(SchoolsGame.Today(SportRules.FundDay)))
                .Fact("school_sport_scholar_step", () => SportRules.SportScholarStep.ToString(Inv))
                .Fact("school_sport_scholar_most", () => SportRules.SportScholarMost.ToString(Inv))
                .Fact("school_sport_win", () => SportRules.WinName.ToString(Inv))
                .Fact("school_sport_draw", () => SportRules.DrawName.ToString(Inv))
                .Fact("school_sport_loss", () => SportRules.LossName.ToString(Inv))
                .Fact("school_sport_title", () => SportRules.TitleName.ToString(Inv))
                .Fact("school_kick_off", () => (SportRules.KickOff / 60).ToString("00", Inv) + ":" + (SportRules.KickOff % 60).ToString("00", Inv))
                .Fact("school_full_time", () => (SportRules.FullTime / 60).ToString("00", Inv) + ":" + (SportRules.FullTime % 60).ToString("00", Inv))
                .Fact("school_plan_edge", () => SportRules.PlanEdgeGain.ToString(Inv))
                .Fact("school_touchline_edge", () => SportRules.TouchlineEdge.ToString(Inv))
                .Fact("school_home_edge", () => SportRules.HomeEdge.ToString(Inv))
                .Fact("school_attend_most", () => SportRules.AttendMost.ToString(Inv))
                .Check("reallife_schools_test_census", SchoolsDirector.TestCensus, "Schools check (census)")
                .Check("reallife_schools_test_take", SchoolsDirector.TestTake, "Schools check (take me)")
                .Check("reallife_schools_test_run", SchoolsDirector.TestRun, "Schools check (school run)")
                .Check("reallife_schools_test_results", SchoolsDirector.TestResults, "Schools check (results day)")
                .Check("reallife_schools_test_inspect", SchoolsDirector.TestInspect, "Schools check (inspection)")
                .Check("reallife_schools_test_term", SchoolsDirector.TestTerm, "Schools check (term)")
                .Check("reallife_schools_test_mine", SchoolsDirector.TestMine, "Schools check (make it mine)")
                .Check("reallife_schools_test_enrol", SchoolsDirector.TestEnrol, "Schools check (enrol)")
                .Check("reallife_schools_test_network", SchoolsDirector.TestNetwork, "Schools check (network)")
                .Check("reallife_schools_test_name", SchoolsDirector.TestRename, "Schools check (name)")
                .Check("reallife_schools_test_fixtures", SchoolsDirector.TestFixtures, "Schools check (fixtures)")
                .Check("reallife_schools_test_season", SchoolsDirector.TestSeason, "Schools check (season)")
                .Check("reallife_schools_test_match", SchoolsDirector.TestMatch, "Schools check (match)")
                .Check("reallife_schools_test_look", SchoolsDirector.TestLook, "Schools check (look)")
                .Check("reallife_schools_test_compare", SchoolsDirector.TestCompare, "Schools check (compare)")
                .Check("reallife_schools_test_back", SchoolsDirector.TestBack, "Schools check (back)", RunPlace.Here, RunPhase.End)
                .Cleanup(() => SchoolsDirector.Instance?.StandDown("its things were put away"));
        }
    }
}
