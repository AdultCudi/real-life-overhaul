using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The tech firms' labs in the mod's feature list: their option, their save line and what resetting them forgets. Called once when the feature list is built.
    /// COST: one registration at the start.
    /// </summary>
    public static class ResearchGuide
    {
        public static void Register()
        {
            Features.Add("tech_research", "reallife_meta_title_tech_research")
                .About("reallife_guide_tech_research_about")
                .Owns(Settings.TechResearchId)
                .Data(ResearchStore.Key)
                .ResetData(() => TechDirector.Instance?.ForgetResearch());
        }
    }
}
