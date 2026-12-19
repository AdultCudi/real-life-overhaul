using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cold store's entry in the mod's feature list: its three options, its save line and its test, and the Guide page's figures, each {name} filled from the rules
    /// when the page opens. Called once when the list is built.
    /// </summary>
    public static class ColdGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("coldstore", "reallife_meta_title_coldstore")
                .About("reallife_guide_coldstore_about").Help("reallife_guide_coldstore")
                .Owns(Settings.LivingColdRoomsId, Settings.LivingColdFridgesId, Settings.LivingDeliveryDaysId)
                .Data(ColdStore.Key)
                .Test("reallife_cold_test")
                .Fact("cs_big", () => Whole(SpoilRules.ColdRoomBig))
                .Fact("cs_small", () => Whole(SpoilRules.ColdRoomSmall))
                .Fact("cs_staff", () => Whole(SpoilRules.ColdRoomStaff))
                .Fact("cs_factor", () => Whole(ColdRoomRules.FridgeFactor))
                .Fact("cs_shares", () => Shares())
                .Fact("cs_pieces_sqm", () => Whole(ColdRoomRules.PiecesPerSqm))
                .Fact("cs_fit_chilled", () => Money(ColdRoomRules.FitChilledCents))
                .Fact("cs_fit_frozen", () => Money(ColdRoomRules.FitFrozenCents))
                .Fact("cs_service_base", () => Money(ColdRoomRules.ServiceBaseCents))
                .Fact("cs_service_sqm", () => Money(ColdRoomRules.ServiceSqmCents))
                .Fact("cs_rush", () => Whole(ColdRoomRules.RushShare))
                .Fact("cs_power_chilled", () => Tenths(ColdRoomRules.PowerChilled / 100))   // thousandths of a kWh: 2400 as "2.4"
                .Fact("cs_power_frozen", () => Tenths(ColdRoomRules.PowerFrozen / 100))
                .Fact("cs_weight_leaf", () => Whole(ColdRoomRules.Weight("ba:itemname_lettuce")))
                .Fact("cs_weight_meat", () => Whole(ColdRoomRules.Weight("ba:itemname_groundbeef")))
                .Fact("cs_weight_milk", () => Whole(ColdRoomRules.Weight("ba:itemname_milk")))
                .Fact("cs_weight_butter", () => Whole(ColdRoomRules.Weight("ba:itemname_butter")))
                .Fact("cs_service_days", () => Whole(ColdRoomRules.ServiceEvery))
                .Fact("cs_fail_step", () => Tenths(ColdRoomRules.FailMillePerDay))
                .Fact("cs_fail_most", () => Whole(ColdRoomRules.FailMilleMost / 10))
                .Fact("cs_repair_days", () => Whole(ColdRoomRules.RepairDays));
        }

        // The floor shares of the sizes, "10, 25, 50 and 100".
        private static string Shares()
        {
            var t = new System.Text.StringBuilder(24);
            for (int i = 1; i < ColdRoomRules.Sizes; i++)
            {
                t.Append(i > 1 ? (i == ColdRoomRules.Sizes - 1 ? " and " : ", ") : string.Empty).Append(Whole(ColdRoomRules.FloorShare[i]));
            }
            return t.ToString();
        }

        private static string Whole(int n) => n.ToString(Inv);

        // Cents written at the start's prices, as money at today's: scaled as the room's own costs are (LogisticsDirector.RoomCost), not rounded to a named price.
        private static string Money(int cents) => Guide.Money(cents * (long)Prices.Level / PriceRules.Start / 100f);

        // Tenths: 24 as "2.4", 20 as "2".
        private static string Tenths(int tenths) => (tenths / 10f).ToString("0.#", Inv);
    }
}
