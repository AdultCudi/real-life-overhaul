using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The figures the Guide's page "Holding company" prints, from the catalogue and the rules, worked out when it opens.</summary>
    public static class HoldingGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void AddFacts(Feature f)
        {
            f.Fact("hold_unlock_shops", () => Whole(HoldingCatalogue.UnlockShops))
                .Fact("hold_unlock_days", () => Whole(HoldingCatalogue.UnlockDays))
                .Fact("hold_unlock_takings", () => Guide.Money(HoldingCatalogue.UnlockTakings))
                .Fact("hold_unlock_desks", () => Whole(HoldingCatalogue.UnlockWorkstations))
                .Fact("hold_fee", () => Guide.Money(HoldingCatalogue.IncorporateFee))
                .Fact("hold_head_day", () => Guide.Money(HoldingCatalogue.HeadDay))
                .Fact("hold_span_free", () => Whole(HoldingCatalogue.SpanFree))
                .Fact("hold_span_step", () => Percent(HoldingCatalogue.SpanStepBp))
                .Fact("hold_span_most", () => Percent(HoldingCatalogue.SpanMostBp))
                .Fact("hold_span_capture", () => Tenths(HoldingCatalogue.SpanCapture))
                .Fact("hold_span_capture_most", () => Tenths(HoldingCatalogue.SpanCaptureMost))
                .Fact("hold_pool_window", () => Whole(HoldingCatalogue.PoolWindow))
                .Fact("hold_pool_rest", () => Whole(HoldingCatalogue.PoolRestDays))
                .Fact("hold_cover_share", () => Percent(HoldingCatalogue.CoverShareBp))
                .Fact("hold_strain_days", () => Whole(HoldingCatalogue.StrainDays))
                .Fact("hold_strain_out", () => Whole(HoldingCatalogue.StrainOutDays))
                .Fact("hold_strain_head", () => Percent(HoldingCatalogue.StrainHeadBp))
                .Fact("hold_strain_capture", () => Tenths(HoldingCatalogue.StrainCapture))
                .Fact("hold_unpaid_days", () => Whole(HoldingCatalogue.HeadUnpaidDays))
                .Fact("hold_board_days", () => Whole(HoldingCatalogue.BoardEveryDays))
                .Fact("hold_board_lapse", () => Whole(HoldingCatalogue.BoardLapseDays))
                .Fact("hold_integrate_cost", () => Tenths(HoldingCatalogue.IntegrateCostMille))
                .Fact("hold_integrate_capture", () => Tenths(HoldingCatalogue.IntegrateCapture))
                .Fact("hold_trim_head", () => Percent(HoldingCatalogue.BoardTrimBp))
                .Fact("hold_trim_capture", () => Tenths(HoldingCatalogue.TrimCapture))
                .Fact("hold_mood_hall", () => Whole(HoldingCatalogue.MoodTownHall))
                .Fact("hold_mood_note", () => Whole(HoldingCatalogue.MoodNote))
                .Fact("hold_hall_fee", () => Percent(HoldingCatalogue.TownHallFeeBp))
                .Fact("hold_quote_days", () => Whole(HoldingCatalogue.QuoteDays))
                .Fact("hold_drift", () => Percent(HoldingCatalogue.QuoteDriftBp))
                .Fact("hold_unseat_days", () => Whole(HoldingCatalogue.UnseatDays))
                .Fact("hold_capture_least", () => Tenths(HoldingCatalogue.CaptureLeast))
                .Fact("hold_capture_most", () => Tenths(HoldingCatalogue.CaptureMost));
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
