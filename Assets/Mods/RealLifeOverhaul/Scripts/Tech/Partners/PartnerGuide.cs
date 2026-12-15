using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Partnerships' entry in the mod's feature list: their option, their save line and the Guide page's figures, each {name} filled from the catalogue when the page opens. Called once when
    /// the feature list is built.
    /// </summary>
    public static class PartnerGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("tech_partners", "reallife_meta_title_tech_partners")
                .About("reallife_guide_tech_partners_about").Help("reallife_guide_tech_partners")
                .Owns(Settings.TechPartnersId)
                .Test("reallife_tech_partner_test_sign", "reallife_tech_partner_test_month", "reallife_tech_partner_test_end", "reallife_tech_partner_test_ally")
                .Data(PartnerStore.Key)
                .ResetData(() => TechDirector.Instance?.ForgetPartners())
                .Fact("partners_slots", () => Whole(PartnerCatalogue.SlotsCompany))
                .Fact("partners_help_light", () => Times(PartnerCatalogue.HelpMille[PartnerCatalogue.HelpLight]))
                .Fact("partners_help_full", () => Times(PartnerCatalogue.HelpMille[PartnerCatalogue.HelpFull]))
                .Fact("partners_help_lead", () => Times(PartnerCatalogue.HelpMille[PartnerCatalogue.HelpLead]))
                .Fact("partners_floor", () => Whole(PartnerCatalogue.SoloFloor))
                .Fact("partners_share_least", () => Mille(PartnerCatalogue.ShareLeast))
                .Fact("partners_share_most", () => Mille(PartnerCatalogue.ShareMost))
                .Fact("partners_sales_premium", () => Mille(PartnerCatalogue.SalesPremium))
                .Fact("partners_they_premium", () => Mille(PartnerCatalogue.TheyCarryPremium))
                .Fact("partners_you_premium", () => Mille(-PartnerCatalogue.YouCarryPremium))
                .Fact("partners_advance_days", () => Whole(PartnerCatalogue.AdvanceDays))
                .Fact("partners_advance_months", () => Whole(PartnerCatalogue.AdvanceMonths))
                .Fact("partners_advance_share", () => Mille(PartnerCatalogue.AdvanceShare))
                .Fact("partners_fee_points", () => Whole(PartnerCatalogue.FeePoints))
                .Fact("partners_term_half", () => Whole(PartnerCatalogue.TermMonths[PartnerCatalogue.TermHalf]))
                .Fact("partners_term_year", () => Whole(PartnerCatalogue.TermMonths[PartnerCatalogue.TermYear]))
                .Fact("partners_term_two", () => Whole(PartnerCatalogue.TermMonths[PartnerCatalogue.TermTwo]))
                .Fact("partners_notice_days", () => Whole(PartnerCatalogue.NoticeDays))
                .Fact("partners_refused_days", () => Whole(PartnerCatalogue.RefusedDays))
                .Fact("partners_approach_days", () => Whole(PartnerCatalogue.ApproachDays))
                .Fact("partners_low_name", () => Mille(PartnerCatalogue.LowName))
                .Fact("partners_low_days", () => Whole(PartnerCatalogue.LowDays))
                .Fact("partners_expiring_days", () => Whole(PartnerCatalogue.ExpiringDays))
                .Fact("partners_game_cap", () => Whole(PartnerRules.Cap(PartnerKind.Company, PartnerCatalogue.StudioCompany, 0)))
                .Fact("partners_reach_most", () => Mille(PartnerCatalogue.BoostMost))
                .Fact("partners_allies_most", () => Whole(RivalryCatalogue.AlliesMost))
                .Fact("partners_ally_months", () => Whole(RivalryCatalogue.AllyMonths))
                .Fact("partners_ally_buy", () => Whole(RivalryCatalogue.AllyBuy));
        }

        private static string Whole(int value) => value.ToString(Inv);

        private static string Mille(int thousandths) => (thousandths / 10f).ToString("0", Inv) + "%";

        private static string Times(int thousandths) => (thousandths / 1000f).ToString("0.#", Inv);
    }
}
