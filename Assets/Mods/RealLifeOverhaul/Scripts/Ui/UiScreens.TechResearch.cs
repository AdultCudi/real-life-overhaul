using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    public static partial class UiScreens
    {
        // The Tech app's lab (Tech/Research): the page of a firm's research, its technologies, their figures and the rival companies' labs, every text the page and its lines write.
        private static string[] TechResearchKeys() => new[]
        {
            "reallife_econ_day", "reallife_tech_mkt_market_consumersoftware", "reallife_tech_mkt_market_businesssoftware", "reallife_tech_mkt_market_enterprisesoftware",
            "reallife_tech_mkt_market_apps", "reallife_tech_mkt_market_licences", "reallife_tech_mkt_market_consumerai", "reallife_tech_mkt_market_businessai",
            "reallife_tech_mkt_market_enterpriseai", "reallife_research_tree_1", "reallife_research_tree_2", "reallife_research_tree_3", "reallife_research_tree_4",
            "reallife_research_tree_5", "reallife_research_channel_pace", "reallife_research_channel_faults", "reallife_research_channel_appeal", "reallife_research_channel_churn",
            "reallife_research_channel_hosting", "reallife_research_channel_outage", "reallife_research_channel_breach", "reallife_research_channel_tickets",
            "reallife_research_channel_reach", "reallife_research_channel_revenue", "reallife_research_channel_ads", "reallife_research_channel_custpace",
            "reallife_research_channel_deals", "reallife_research_channel_compute", "reallife_research_channel_inference", "reallife_research_effect", "reallife_research_effects_more",
            "reallife_research_node_101", "reallife_research_node_102", "reallife_research_node_103", "reallife_research_node_104", "reallife_research_node_105",
            "reallife_research_node_106", "reallife_research_node_107", "reallife_research_node_108", "reallife_research_node_109", "reallife_research_node_110",
            "reallife_research_node_111", "reallife_research_node_112", "reallife_research_node_201", "reallife_research_node_202", "reallife_research_node_203",
            "reallife_research_node_204", "reallife_research_node_205", "reallife_research_node_206", "reallife_research_node_207", "reallife_research_node_208",
            "reallife_research_node_209", "reallife_research_node_210", "reallife_research_node_211", "reallife_research_node_212", "reallife_research_node_301",
            "reallife_research_node_302", "reallife_research_node_303", "reallife_research_node_304", "reallife_research_node_305", "reallife_research_node_306",
            "reallife_research_node_307", "reallife_research_node_308", "reallife_research_node_309", "reallife_research_node_310", "reallife_research_node_311",
            "reallife_research_node_312", "reallife_research_node_401", "reallife_research_node_402", "reallife_research_node_403", "reallife_research_node_404",
            "reallife_research_node_405", "reallife_research_node_406", "reallife_research_node_407", "reallife_research_node_408", "reallife_research_node_409",
            "reallife_research_node_410", "reallife_research_node_411", "reallife_research_node_412", "reallife_research_what_101", "reallife_research_what_102",
            "reallife_research_what_103", "reallife_research_what_104", "reallife_research_what_105", "reallife_research_what_106", "reallife_research_what_107",
            "reallife_research_what_108", "reallife_research_what_109", "reallife_research_what_110", "reallife_research_what_111", "reallife_research_what_112",
            "reallife_research_what_201", "reallife_research_what_202", "reallife_research_what_203", "reallife_research_what_204", "reallife_research_what_205",
            "reallife_research_what_206", "reallife_research_what_207", "reallife_research_what_208", "reallife_research_what_209", "reallife_research_what_210",
            "reallife_research_what_211", "reallife_research_what_212", "reallife_research_what_301", "reallife_research_what_302", "reallife_research_what_303",
            "reallife_research_what_304", "reallife_research_what_305", "reallife_research_what_306", "reallife_research_what_307", "reallife_research_what_308",
            "reallife_research_what_309", "reallife_research_what_310", "reallife_research_what_311", "reallife_research_what_312", "reallife_research_what_401",
            "reallife_research_what_402", "reallife_research_what_403", "reallife_research_what_404", "reallife_research_what_405", "reallife_research_what_406",
            "reallife_research_what_407", "reallife_research_what_408", "reallife_research_what_409", "reallife_research_what_410", "reallife_research_what_411",
            "reallife_research_what_412", "reallife_research_title", "reallife_research_figure_bank", "reallife_research_figure_day", "reallife_research_figure_benches",
            "reallife_research_benches", "reallife_research_card_lab", "reallife_research_card_tree", "reallife_research_card_node", "reallife_research_card_rivals",
            "reallife_research_pick", "reallife_research_pick_option", "reallife_research_about", "reallife_research_summary", "reallife_research_share", "reallife_research_share_none",
            "reallife_research_share_value", "reallife_research_share_hint", "reallife_research_share_hint_none", "reallife_research_show_desk", "reallife_research_button_open",
            "reallife_research_button_accept", "reallife_research_tree", "reallife_research_generations", "reallife_research_generation_row", "reallife_research_generation_name",
            "reallife_research_generation_what", "reallife_research_branch_0", "reallife_research_branch_1", "reallife_research_branch_2", "reallife_research_row",
            "reallife_research_node_level", "reallife_research_level_of", "reallife_research_state_owned", "reallife_research_state_working", "reallife_research_state_partly",
            "reallife_research_state_available", "reallife_research_state_locked", "reallife_research_gives", "reallife_research_needs", "reallife_research_need",
            "reallife_research_level", "reallife_research_level_to", "reallife_research_level_option", "reallife_research_pace", "reallife_research_pace_option",
            "reallife_research_pace_0", "reallife_research_pace_1", "reallife_research_pace_2", "reallife_research_pace_0_trade", "reallife_research_pace_1_trade",
            "reallife_research_pace_2_trade", "reallife_research_cost", "reallife_research_quote", "reallife_research_why_off", "reallife_research_why_nolab",
            "reallife_research_why_unknown", "reallife_research_why_top", "reallife_research_why_busy", "reallife_research_why_nobench", "reallife_research_why_nopoints",
            "reallife_research_why_nocash", "reallife_research_why_locked", "reallife_research_why_tree", "reallife_research_income_engineers", "reallife_research_income_staff",
            "reallife_research_income_kind", "reallife_research_income_review_up", "reallife_research_income_review_down", "reallife_research_income_hard_up",
            "reallife_research_income_hard_down", "reallife_research_income_pooled", "reallife_research_income_steer", "reallife_research_standing_never",
            "reallife_research_standing_reviewed", "reallife_research_standing_lift", "reallife_research_standing_due", "reallife_research_standing_adrift",
            "reallife_research_running", "reallife_research_running_generation", "reallife_research_rival_level", "reallife_research_rival_done", "reallife_research_rival_waiting",
            "reallife_research_rival_working", "reallife_research_rival_line", "reallife_research_rival_row", "reallife_research_rival_more", "reallife_research_rival_none",
            "reallife_research_rival_about", "reallife_research_product", "reallife_research_product_more", "reallife_research_confirm_title", "reallife_research_confirm_body",
            "reallife_ui_tech_sec_research"
        };
    }
}
