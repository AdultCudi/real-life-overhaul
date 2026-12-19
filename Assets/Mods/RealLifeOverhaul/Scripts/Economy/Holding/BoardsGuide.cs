using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The figures the Guide's page "Boards' talks" prints, from the catalogue and the rules, worked out when it opens.</summary>
    public static class BoardsGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void AddFacts(Feature f)
        {
            f.Fact("board_sittings", () => Whole(HoldingCatalogue.TalksSittingsMost))
                .Fact("board_gap", () => Whole(HoldingCatalogue.TalksGapDays))
                .Fact("board_last", () => Whole(HoldingCatalogue.TalksLastDays))
                .Fact("board_notice", () => Whole(HoldingCatalogue.TalksNoticeDays))
                .Fact("board_rest_failed", () => Whole(HoldingCatalogue.TalksRestFailedDays))
                .Fact("board_rest_walked", () => Whole(HoldingCatalogue.TalksRestWalkedDays))
                .Fact("board_opinion_fee", () => Percent(HoldingCatalogue.OpinionFeeBp))
                .Fact("board_opinion_least", () => Guide.Money(HoldingCatalogue.OpinionFeeLeast))
                .Fact("board_opinion_days", () => Whole(HoldingCatalogue.OpinionDays))
                .Fact("board_fair_band", () => Percent(HoldingCatalogue.FairBandBp))
                .Fact("board_opinion_bonus", () => Tenths(HoldingCatalogue.OpinionBonus))
                .Fact("board_unadvised", () => Tenths(-HoldingCatalogue.UnadvisedPublic))
                .Fact("board_premium_step", () => Percent(HoldingCatalogue.PremiumStepBp))
                .Fact("board_premium_most", () => Percent(HoldingCatalogue.PremiumMostBp))
                .Fact("board_premium_least", () => Percent(-HoldingCatalogue.PremiumLeastBp))
                .Fact("board_cash_step", () => Percent(HoldingCatalogue.CashStepBp))
                .Fact("board_cash_most", () => Percent(HoldingCatalogue.CashMostBp))
                .Fact("board_consent", () => Tenths(HoldingCatalogue.ConsentMille))
                .Fact("board_chance_least", () => Tenths(HoldingCatalogue.ChanceLeast))
                .Fact("board_chance_most", () => Tenths(HoldingCatalogue.ChanceMost))
                .Fact("board_case_most", () => Tenths(HoldingCatalogue.EmphasisMost))
                .Fact("board_trim_cost", () => Percent(10000 - HoldingCatalogue.TrimIntegrationBp))
                .Fact("board_trim_profit", () => Percent(HoldingCatalogue.TrimProfitBp))
                .Fact("board_trim_mood", () => Whole(HoldingCatalogue.TrimMood))
                .Fact("board_staff_mood", () => Whole(HoldingCatalogue.StaffNoMood))
                .Fact("board_fold_keep", () => Tenths(HoldingCatalogue.FoldKeepMille))
                .Fact("board_rival_most", () => Percent(Markets.ExtrasCatalogue.MergerMostBp))
                .Fact("board_rival_held", () => Whole(Markets.ExtrasCatalogue.MergerHeldDays))
                .Fact("board_rival_notice", () => Whole(Markets.ExtrasCatalogue.MergerNoticeDays))
                .Fact("board_rival_rest", () => Whole(Markets.ExtrasCatalogue.MergerRestDays))
                .Fact("board_rival_least", () => Percent(Markets.ExtrasCatalogue.MergerPremiumLeastBp))
                .Fact("board_rival_top", () => Percent(Markets.ExtrasCatalogue.MergerPremiumMostBp));
        }

        private static string Whole(int value)
        {
            return value.ToString(Inv);
        }

        // Basis points as a per cent without its sign: "40", "12.5".
        private static string Percent(int basisPoints)
        {
            return (basisPoints / 100f).ToString("0.#", Inv);
        }

        // Thousandths as a per cent without its sign: "60", "2.5".
        private static string Tenths(int thousandths)
        {
            return (thousandths / 10f).ToString("0.#", Inv);
        }
    }
}
