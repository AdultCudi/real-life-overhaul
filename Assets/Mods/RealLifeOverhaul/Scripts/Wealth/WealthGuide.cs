using System;
using System.Globalization;
using BigAmbitions.Mods;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// Wealth's entry in the feature list, its keys written out whole as the options checks read them. Its Guide page's numbers are facts filled from <see cref="WealthCatalogue"/> when
    /// the page opens.
    /// </summary>
    public static class WealthGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("wealth", "reallife_meta_title_wealth")
                .Group("reallife_wealth_header")
                .About("reallife_guide_wealth_about").Help("reallife_guide_wealth")
                .Owns(Settings.WealthId)
                .Data(WealthStore.Key, WealthDirector.TestKey)
                .Test("reallife_wealth_test_btn_gift", "reallife_wealth_test_btn_hint", "reallife_wealth_test_btn_fast", "reallife_wealth_test_btn_paid", "reallife_wealth_test_btn_knower",
                      "reallife_wealth_test_btn_demand", "reallife_wealth_test_btn_rival", "reallife_wealth_test_btn_back")
                .Fact("wealth_flowers", () => Guide.Money(WealthCatalogue.GiftPrice[0]))
                .Fact("wealth_present", () => Guide.Money(WealthCatalogue.GiftPrice[1]))
                .Fact("wealth_fine", () => Guide.Money(WealthCatalogue.GiftPrice[2]))
                .Fact("wealth_lavish", () => Guide.Money(WealthCatalogue.GiftPrice[3]))
                .Fact("wealth_ridiculous", () => Guide.Money(WealthCatalogue.GiftPrice[4]))
                .Fact("wealth_window", () => WealthCatalogue.WindowDays.ToString(Inv))
                .Fact("wealth_affection_most", () => WealthCatalogue.GiftAffectionMost.ToString(Inv))
                .Fact("wealth_trust_most", () => WealthCatalogue.GiftTrustMost.ToString(Inv))
                .Fact("wealth_spare_times", () => WealthCatalogue.GiftSpareTimes.ToString(Inv))
                .Fact("wealth_adult_age", () => WealthCatalogue.GrownAge.ToString(Inv))
                .Fact("wealth_quarrel_days", () => WealthCatalogue.QuarrelDays.ToString(Inv))
                .Fact("wealth_hints", () => WealthCatalogue.HintsMost.ToString(Inv))
                .Fact("wealth_ask_gap", () => WealthCatalogue.AskGapDays.ToString(Inv))
                .Fact("wealth_paid_little", () => Guide.Money(WealthCatalogue.PaidPrice[0]))
                .Fact("wealth_paid_well", () => Guide.Money(WealthCatalogue.PaidPrice[1]))
                .Fact("wealth_paid_lot", () => Guide.Money(WealthCatalogue.PaidPrice[2]))
                .Fact("wealth_paid_offend_affection", () => WealthCatalogue.PaidOffendAffection.ToString(Inv))
                .Fact("wealth_paid_offend_trust", () => WealthCatalogue.PaidOffendTrust.ToString(Inv))
                .Fact("wealth_expect_window", () => WealthCatalogue.ExpectWindowDays.ToString(Inv))
                .Fact("wealth_expect_days", () => WealthCatalogue.ExpectDays.ToString(Inv))
                .Fact("wealth_hush_share", () => ((double)WealthCatalogue.HushShare / 10.0).ToString("0.#", Inv) + " in 100")
                .Fact("wealth_hush_least", () => Guide.Money(WealthCatalogue.HushAskLeast))
                .Fact("wealth_hush_most", () => Guide.Money(WealthCatalogue.HushAskMost))
                .Fact("wealth_hushed_days", () => WealthCatalogue.HushedDays.ToString(Inv))
                .Fact("wealth_retry_days", () => WealthCatalogue.HushRetryDays.ToString(Inv))
                .Fact("wealth_knower_days", () => WealthCatalogue.KnowerDays.ToString(Inv))
                .Fact("wealth_knower_percent", () => Math.Round((1.0 - Math.Pow(1.0 - WealthCatalogue.KnowerTalkPerMille / 1000.0, WealthCatalogue.KnowerDays)) * 100.0).ToString("0", Inv))
                .Fact("wealth_demand_most", () => WealthCatalogue.DemandPaysMost.ToString(Inv))
                .Fact("wealth_fast", () => Guide.Money(WealthCatalogue.FastPrice))
                .Fact("wealth_fast_wait", () => WealthCatalogue.FastWaitFrom.ToString(Inv))
                .ResetData(() => WealthDirector.Instance?.Forget());
        }
    }

    /// <summary>Wealth's place on the options page.</summary>
    public static class WealthOptions
    {
        public static ModOptions AddWealth(this ModOptions options)
        {
            return options
                .AddHeader("reallife_wealth_header")
                .AddToggle(Settings.WealthId, "reallife_wealth_enabled", Settings.Wealth, v => { Settings.Wealth = v; })
                .AddButton("reallife_wealth_test_btn_gift", () => WealthDirector.Instance?.TestGift())
                .AddButton("reallife_wealth_test_btn_hint", () => WealthDirector.Instance?.TestHint())
                .AddButton("reallife_wealth_test_btn_fast", () => WealthDirector.Instance?.TestFast())
                .AddButton("reallife_wealth_test_btn_paid", () => WealthDirector.Instance?.TestPaid())
                .AddButton("reallife_wealth_test_btn_knower", () => WealthDirector.Instance?.TestKnower())
                .AddButton("reallife_wealth_test_btn_demand", () => WealthDirector.Instance?.TestDemand())
                .AddButton("reallife_wealth_test_btn_rival", () => WealthDirector.Instance?.TestRival())
                .AddButton("reallife_wealth_test_btn_back", () => WealthDirector.Instance?.TestBack())
                .AddSplitter();
        }
    }
}
