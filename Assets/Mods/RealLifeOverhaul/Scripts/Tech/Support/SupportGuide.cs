using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The entry of the support companies in the mod's feature list: its option, its save line, its tests and the Guide page's figures, each {name} filled from the catalogues when the page
    /// opens. Called once when the feature list is built. COST: nothing per frame.
    /// </summary>
    public static class SupportGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("tech_support", "reallife_meta_title_tech_support")
                .About("reallife_guide_tech_support_about").Help("reallife_guide_tech_support")
                .Owns(Settings.TechSupportId)
                .Test("reallife_sup_test_hand", "reallife_sup_test_pool", "reallife_sup_test_offer", "reallife_sup_test_sign", "reallife_sup_test_money")
                .Data(SupportStore.Key)
                .ResetData(() => TechDirector.Instance?.ForgetSupport())
                .Fact("sup_tickets", () => Whole(FirmsCatalogue.TicketsPerPerson))
                .Fact("sup_effort_standard", () => Mille(SupportCatalogue.EffortMille[1]))
                .Fact("sup_effort_premium", () => Mille(SupportCatalogue.EffortMille[2]))
                .Fact("sup_agents_per_lead", () => Whole(SupportCatalogue.AgentsPerLead))
                .Fact("sup_lead_lift", () => Mille(SupportCatalogue.LeadLift))
                .Fact("sup_fixer_each", () => Mille(SupportCatalogue.FixerCutEach))
                .Fact("sup_fixer_most", () => Mille(SupportCatalogue.FixerCutMost))
                .Fact("sup_accounts_business", () => Whole(SupportCatalogue.AccountsPerManager[1]))
                .Fact("sup_accounts_enterprise", () => Whole(SupportCatalogue.AccountsPerManager[2]))
                .Fact("sup_only_churn", () => Mille(SupportCatalogue.OnlyChurn - 1000))
                .Fact("sup_aim_basic", () => Mille(SupportCatalogue.SatisfactionAim[0]))
                .Fact("sup_aim_standard", () => Mille(SupportCatalogue.SatisfactionAim[1]))
                .Fact("sup_aim_premium", () => Mille(SupportCatalogue.SatisfactionAim[2]))
                .Fact("sup_charge_standard", () => Mille(SupportCatalogue.ChargeMille[1]))
                .Fact("sup_charge_premium", () => Mille(SupportCatalogue.ChargeMille[2]))
                .Fact("sup_sat_step", () => Points(SupportCatalogue.SatStep))
                .Fact("sup_floor", () => Mille(1000 - SupportCatalogue.SatCoverFloor))
                .Fact("sup_account_floor", () => Mille(1000 - SupportCatalogue.AccountFloor))
                .Fact("sup_churn_standard", () => Mille(1000 - SupportRules.ChurnMille(SupportCatalogue.Standard, SupportCatalogue.SatisfactionAim[1])))
                .Fact("sup_churn_premium", () => Mille(1000 - SupportRules.ChurnMille(SupportCatalogue.Premium, SupportCatalogue.SatisfactionAim[2])))
                .Fact("sup_boost_days", () => Whole(SupportCatalogue.BoostDays))
                .Fact("sup_queue_boost", () => Mille(SupportCatalogue.QueueBoost))
                .Fact("sup_roots_boost", () => Mille(SupportCatalogue.RootsBoost - 1000))
                .Fact("sup_roots_cost", () => Mille(SupportCatalogue.RootsCost))
                .Fact("sup_fee_basic", () => Guide.Money(Prices.At(SupportCatalogue.TicketFee[0]) / 100f))
                .Fact("sup_fee_standard", () => Guide.Money(Prices.At(SupportCatalogue.TicketFee[1]) / 100f))
                .Fact("sup_fee_premium", () => Guide.Money(Prices.At(SupportCatalogue.TicketFee[2]) / 100f))
                .Fact("sup_account_business", () => Guide.Money(Prices.At(SupportCatalogue.AccountFee[1][1]) / 100f))
                .Fact("sup_account_enterprise", () => Guide.Money(Prices.At(SupportCatalogue.AccountFee[1][2]) / 100f))
                .Fact("sup_window", () => Whole(SupportCatalogue.RivalWindow))
                .Fact("sup_cycle", () => Whole(SupportCatalogue.WindowCycle))
                .Fact("sup_offer_days", () => Whole(SupportCatalogue.OfferDays))
                .Fact("sup_offers_most", () => Whole(SupportCatalogue.OffersMost))
                .Fact("sup_contracts_most", () => Whole(SupportCatalogue.ContractsMost))
                .Fact("sup_term_short", () => Whole(SupportCatalogue.TermMonths[0]))
                .Fact("sup_term_long", () => Whole(SupportCatalogue.TermMonths[2]))
                .Fact("sup_outside_basic", () => Outside(SupportCatalogue.Basic))
                .Fact("sup_outside_standard", () => Outside(SupportCatalogue.Standard))
                .Fact("sup_outside_premium", () => Outside(SupportCatalogue.Premium))
                .Fact("sup_floor_basic", () => Mille(SupportCatalogue.ServiceFloor[0]))
                .Fact("sup_floor_standard", () => Mille(SupportCatalogue.ServiceFloor[1]))
                .Fact("sup_floor_premium", () => Mille(SupportCatalogue.ServiceFloor[2]))
                .Fact("sup_miss_limit", () => Whole(SupportCatalogue.MissLimit))
                .Fact("sup_name_lost", () => Points(SupportCatalogue.NameLost))
                .Fact("sup_name_ended", () => Points(SupportCatalogue.NameEnded))
                .Fact("sup_name_good", () => Points(SupportCatalogue.NameGood))
                .Fact("sup_repeat", () => Whole(SupportCatalogue.OwnRepeat))
                .Fact("sup_providers", () => Whole(SupportCatalogue.RivalProviders.Length))
                .Fact("sup_rival_keeps", () => Mille(1000 - SupportCatalogue.RivalChurnLeast))
                .Fact("sup_rival_loses", () => Mille(SupportCatalogue.RivalChurnMost - 1000));
        }

        // What an outside client pays for a ticket at a level, at today's prices and at the income option (SupportRules.OutsideTicket).
        private static string Outside(int level) => Guide.Money(Prices.At((int)SupportRules.OutsideTicket(level)) / 100f);

        private static string Whole(int value) => value.ToString(Inv);

        private static string Mille(int thousandths) => (thousandths / 10f).ToString("0.#", Inv) + "%";

        // Thousandths as points of a hundred, with a decimal where there is one: 6 is "0.6", 40 is "4".
        private static string Points(int thousandths) => (thousandths / 10f).ToString("0.#", Inv);
    }
}
