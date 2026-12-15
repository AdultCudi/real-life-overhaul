using System.Globalization;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The entry of products at work for clients in the mod's feature list: its option, its save line, its tests and the Guide page's figures, each {name} filled from the catalogues when the page
    /// opens. Called once when the feature list is built. COST: nothing per frame.
    /// </summary>
    public static class DeployGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static void Register()
        {
            Features.Add("tech_deploy", "reallife_meta_title_tech_deploy")
                .About("reallife_guide_tech_deploy_about").Help("reallife_guide_tech_deploy")
                .Owns(Settings.TechDeployId)
                .Test("reallife_dep_test_offer", "reallife_dep_test_sign", "reallife_dep_test_month", "reallife_dep_test_rival", "reallife_dep_test_hack",
                    "reallife_dep_test_claim")
                .Data(DeployStore.Key)
                .Cleanup(() => TechDirector.Instance?.StopAll(), -2)
                .ResetData(() => TechDirector.Instance?.Forget())
                .Fact("dep_accuracy_most", () => DeployViews.Ten(DeployCatalogue.AccuracyMost))
                .Fact("dep_edge_reliability", () => DeployViews.Ten(DeployCatalogue.EdgeReliabilityMost))
                .Fact("dep_edge_security", () => (DeployCatalogue.EdgeSecurityMost / 10f).ToString("0.#", Inv) + "%")
                .Fact("dep_features", () => Whole(DeployCatalogue.MinFeatures))
                .Fact("dep_fit", () => Mille(DeployCatalogue.OfferFitLeast))
                .Fact("dep_offer_days", () => Whole(DeployCatalogue.OfferDays))
                .Fact("dep_open_most", () => Whole(DeployCatalogue.OpenOffersMost))
                .Fact("dep_term_months", () => Whole(DeployCatalogue.TermMonths))
                .Fact("dep_flat", () => Mille(DeployCatalogue.FlatShare))
                .Fact("dep_royalty", () => Mille(DeployCatalogue.RoyaltyShare))
                .Fact("dep_share", () => Mille(DeployCatalogue.GainShare))
                .Fact("dep_exclusive", () => Mille(DeployCatalogue.ExclusiveMore))
                .Fact("dep_pilot", () => Mille(DeployCatalogue.PilotShare))
                .Fact("dep_keep", () => DeployViews.Ten(DeployCatalogue.PilotKeep))
                .Fact("dep_floor", () => DeployViews.Ten(DeployCatalogue.FloorPerf))
                .Fact("dep_floor_days", () => Whole(DeployCatalogue.FloorDays))
                .Fact("dep_free_days", () => Whole(DeployCatalogue.DriftFree))
                .Fact("dep_support_small", () => Whole(DeployCatalogue.SupportListed[(int)DeploySize.Small]))
                .Fact("dep_support_large", () => Whole(DeployCatalogue.SupportListed[(int)DeploySize.Large]))
                .Fact("dep_support_dept", () => Whole(DeployCatalogue.SupportDepartment))
                .Fact("dep_renewal", () => Mille(DeployCatalogue.RenewalMore))
                .Fact("dep_lag_listed", () => Whole(DeployCatalogue.Lag[(int)DeployClass.Listed]))
                .Fact("dep_lag_dept", () => Whole(DeployCatalogue.Lag[(int)DeployClass.Department]))
                .Fact("dep_leave", () => Whole(-DeployCatalogue.LeaveReputation / 10))
                .Fact("dep_footfall_most", () => Whole(DeployCatalogue.OwnFootfallMost))
                .Fact("dep_window", () => Whole(DeployCatalogue.WindowDays))
                .Fact("dep_weak", () => DeployViews.Ten(DeployCatalogue.IncumbentWeak))
                .Fact("dep_story", () => DeployViews.Ten(DeployCatalogue.StoryPerf))
                .Fact("dep_attack_bank", () => PerYear(DeployCatalogue.Attempt(DeployClass.Listed, ClientTrade.Bank), DeployCatalogue.Exposure[(int)DeployLane.Shield]))
                .Fact("dep_attack_bank_lift", () => PerYear(DeployCatalogue.Attempt(DeployClass.Listed, ClientTrade.Bank), DeployCatalogue.Exposure[(int)DeployLane.Lift]))
                .Fact("dep_call_days", () => Whole(DeployCatalogue.CallDays))
                .Fact("dep_claim", () => Mille(DeployCatalogue.ClaimBase))
                .Fact("dep_claim_exclusive", () => Mille(DeployCatalogue.ClaimExclusive))
                .Fact("dep_claim_share", () => Mille(DeployCatalogue.ClaimShare))
                .Fact("dep_claim_cancel", () => Mille(DeployCatalogue.CancelClaim))
                .Fact("dep_relief_site", () => Mille(1000 - DeployCatalogue.CallRelief[DeployRules.CallSite]))
                .Fact("dep_relief_team", () => Mille(1000 - DeployCatalogue.CallRelief[DeployRules.CallTeam]))
                .Fact("dep_hack_name", () => Whole(-DeployCatalogue.HackReputation / 10))
                .Fact("dep_hack_mood", () => (-DeployCatalogue.MoodHack / 100f).ToString("0.00", Inv))
                .Fact("dep_hack_trust", () => Whole(-DeployCatalogue.FameHack));
        }

        private static string Whole(int value) => value.ToString(Inv);

        // A trade's attacks a year, as a client of that lane meets them: its per mille a day over the money year.
        private static string PerYear(int perMille, int exposure) => (perMille * exposure * DeployCatalogue.YearDays / 1000000f).ToString("0.0", Inv);

        private static string Mille(int thousandths) => (thousandths / 10f).ToString("0", Inv) + "%";
    }
}
