using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The tech firms' labs in the mod's feature list: their option, their Guide page and its figures (each {name} filled from the catalogue when the page opens), their five tests, their save
    /// line and what resetting them forgets. Called once when the feature list is built. COST: one registration at the start.
    /// </summary>
    public static class ResearchGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("tech_research", "reallife_meta_title_tech_research")
                .About("reallife_guide_tech_research_about").Help("reallife_guide_tech_research")
                .Owns(Settings.TechResearchId)
                .Data(ResearchStore.Key)
                .Test("reallife_research_test_points", "reallife_research_test_finish", "reallife_research_test_review", "reallife_research_test_rivals", "reallife_research_test_year")
                .ResetData(() => TechDirector.Instance?.ForgetResearch())
                .Fact("research_pool_most", () => Mille(ResearchCatalogue.PoolMost))
                .Fact("research_share_most", () => Mille(ResearchCatalogue.ShareMost * ResearchCatalogue.ShareStep))
                .Fact("research_share_step", () => Mille(ResearchCatalogue.ShareStep))
                .Fact("research_heritage", () => Whole(ResearchCatalogue.HeritagePerFeature))
                .Fact("research_heritage_most", () => Whole(ResearchCatalogue.HeritageMost))
                .Fact("research_bench_people", () => Whole(ResearchCatalogue.BenchPeople))
                .Fact("research_bench_most", () => Whole(ResearchCatalogue.BenchesMost))
                .Fact("research_review_days", () => Whole(ResearchCatalogue.ReviewDays))
                .Fact("research_review_lift", () => Mille(ResearchCatalogue.ReviewLift))
                .Fact("research_steer_cut", () => Mille(ResearchCatalogue.SteerCut))
                .Fact("research_adrift_days", () => Whole(ResearchCatalogue.AdriftDays))
                .Fact("research_adrift", () => Mille(ResearchCatalogue.Adrift))
                .Fact("research_crash", () => Mille(ResearchCatalogue.HardPoints[ResearchCatalogue.HardCrash] - 1000))
                .Fact("research_crash_debt", () => Mille(ResearchCatalogue.HardDebt[ResearchCatalogue.HardCrash]))
                .Fact("research_careful", () => Mille(1000 - ResearchCatalogue.HardPoints[ResearchCatalogue.HardCareful]))
                .Fact("research_careful_debt", () => Mille(-ResearchCatalogue.HardDebt[ResearchCatalogue.HardCareful]))
                .Fact("research_scientist", () => Mille(ResearchCatalogue.LabWeight(TalentCatalogue.ResearchScientist)))
                .Fact("research_ml_staff", () => Mille(ResearchCatalogue.LabWeight(TalentCatalogue.MlEngineer)))
                .Fact("research_money", () => Guide.Money(Prices.At(ResearchCatalogue.DollarsPerRp)))
                .Fact("research_bulk_off", () => Mille(ResearchCatalogue.BulkOff))
                .Fact("research_fast_days", () => Mille(1000 - ResearchCatalogue.PaceDays[ResearchCatalogue.PaceFast]))
                .Fact("research_fast_points", () => Mille(ResearchCatalogue.PaceRp[ResearchCatalogue.PaceFast] - 1000))
                .Fact("research_rush_days", () => Mille(1000 - ResearchCatalogue.PaceDays[ResearchCatalogue.PaceRush]))
                .Fact("research_rush_points", () => Mille(ResearchCatalogue.PaceRp[ResearchCatalogue.PaceRush] - 1000))
                .Fact("research_rush_least", () => Whole(ResearchCatalogue.RushDaysLeast))
                .Fact("research_gen_days", () => Whole(ResearchCatalogue.GenerationDays))
                .Fact("research_gen_points", () => Whole(ResearchCatalogue.GenerationBase))
                .Fact("research_gen_growth", () => Mille(ResearchCatalogue.GenerationGrowth - 1000))
                .Fact("research_rival_days", () => Whole(ResearchCatalogue.RivalGraceDays))
                .Fact("research_rival_steps", () => Whole(ResearchCatalogue.RivalPlanSteps))
                .Fact("research_rival_stop", () => Whole(ResearchCatalogue.RivalStopTier))
                .Fact("research_rival_level", () => Whole(ResearchCatalogue.RivalStopLevel))
                .Fact("research_heritage_game", () => Whole(ResearchCatalogue.HeritageGame * ResearchCatalogue.HeritagePerFeature))
                .Fact("research_publish_name", () => Mille(ResearchRules.PublishName))
                .Fact("research_patent", () => Mille(ResearchRules.PatentRp))
                .Fact("research_learn_keep", () => Mille(ResearchRules.LearnKeep))
                .Fact("research_learn_publish", () => Mille(ResearchRules.LearnPublish))
                .Fact("research_learn_patent", () => Mille(ResearchRules.LearnPatent))
                .Fact("research_studio_indie", () => Whole(ResearchRules.StudioEdgeDays[0]))
                .Fact("research_studio_mid", () => Whole(ResearchRules.StudioEdgeDays[1]))
                .Fact("research_studio_big", () => Whole(ResearchRules.StudioEdgeDays[2]))
                .Fact("research_studio_most", () => Whole(ResearchRules.StudioEdgeMost));
        }

        private static string Whole(int value) => value.ToString(Inv);

        private static string Mille(int thousandths) => (thousandths / 10f).ToString("0.#", Inv) + "%";
    }
}
