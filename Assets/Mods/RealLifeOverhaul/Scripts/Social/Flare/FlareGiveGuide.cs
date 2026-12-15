using System.Globalization;
using BigAmbitions.Mods;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Flare
{
    /// <summary>
    /// The Flare giveaway's entry in the feature list (under Gifts and money and Flare): its option, its two tests, its Guide page and the figures the page names, each {name} filled
    /// from <see cref="FlareGiveRules"/> when the page opens. A giveaway keeps no save line of its own: it is a post of the player's.
    /// </summary>
    public static class FlareGiveGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("wealth_giveaway", "reallife_meta_title_wealth_giveaway")
                .About("reallife_guide_wealth_give_about").Help("reallife_guide_wealth_give")
                .Owns(Settings.WealthGiveawayId)
                .Test("reallife_wealth_give_test_btn_post", "reallife_wealth_give_test_btn_rival")
                .Fact("give_smallest", () => Guide.Money(Prices.At(FlareGiveRules.Winners[0] * FlareGiveRules.PrizeAtStart[0])))
                .Fact("give_largest", () => Guide.Money(Prices.At(FlareGiveRules.Winners[FlareGiveRules.Presets - 1] * FlareGiveRules.PrizeAtStart[FlareGiveRules.Presets - 1])))
                .Fact("give_spare_times", () => FlareGiveRules.SpareTimes.ToString(Inv))
                .Fact("give_week", () => FlareGiveRules.WeekDays.ToString(Inv))
                .Fact("give_draw_hours", () => FlareGiveRules.DrawHours.ToString(Inv))
                .Fact("give_posts", () => FlareRules.PostsCounted.ToString(Inv))
                .Fact("give_entrants_most", () => FlareText.N(FlareGiveRules.EntrantsMost))
                .Fact("give_follow", () => (FlareGiveRules.EntryShare / 10).ToString(Inv) + "%")
                .Fact("give_stay", () => (FlareGiveRules.StayShare / 10).ToString(Inv) + "%")
                .Fact("give_cap_times", () => FlareGiveRules.GainTimes.ToString(Inv))
                .Fact("give_cap_plus", () => FlareGiveRules.GainPlus.ToString(Inv))
                .Fact("give_stingy", () => Guide.Money(Prices.At(40)))
                .Fact("give_bots", () => "1 in " + (1000 / FlareGiveRules.BotsChance).ToString(Inv))
                .Fact("give_showy", () => Guide.Money(Prices.At(FlareGiveRules.ShowOffPool)))
                .Fact("give_friend", () => FlareGiveRules.FriendAge.ToString(Inv));
        }
    }

    /// <summary>The Flare giveaway's option and its two tests on the options page, after Flare in the city's.</summary>
    public static class FlareGiveOptions
    {
        public static ModOptions AddFlareGive(this ModOptions options)
        {
            return options
                .AddToggle(Settings.WealthGiveawayId, "reallife_wealth_give_enabled", Settings.WealthGiveaway, v => Settings.WealthGiveaway = v)
                .AddButton("reallife_wealth_give_test_btn_post", () => FlareDirector.Instance?.TestGiveaway())
                .AddButton("reallife_wealth_give_test_btn_rival", () => FlareDirector.Instance?.TestTycoonGiveaway());
        }
    }
}
