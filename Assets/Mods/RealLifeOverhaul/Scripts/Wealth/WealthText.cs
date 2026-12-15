using System.Collections.Generic;
using Localizor;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>The words of wealth that are filled in from what happened: a gift's name and price. Every other text is a locale key written whole where it is used.</summary>
    public static class WealthText
    {
        /// <summary>The names of the gifts, by tier: flowers, a present, a fine gift, a lavish gift, a ridiculous gift.</summary>
        public static readonly string[] TierName =
        {
            "reallife_wealth_tier_0", "reallife_wealth_tier_1", "reallife_wealth_tier_2", "reallife_wealth_tier_3", "reallife_wealth_tier_4"
        };

        /// <summary>The words of a person's answer to money offered, for the tests' notice.</summary>
        public static string Verdict(WealthVerdict verdict) => VerdictKey[WealthCatalogue.Clamp((int)verdict, 0, VerdictKey.Length - 1)].GetLocalization();

        private static readonly string[] VerdictKey = { "reallife_wealth_verdict_0", "reallife_wealth_verdict_1", "reallife_wealth_verdict_2", "reallife_wealth_verdict_3" };

        /// <summary>The three offers' prices at today's, written for the tests' log.</summary>
        public static string PaidPrices() => WealthCatalogue.PaidPrice[0] + "/" + WealthCatalogue.PaidPrice[1] + "/" + WealthCatalogue.PaidPrice[2] + " at the start's prices";

        public static string Tier(int tier) => TierName[WealthCatalogue.Clamp(tier, 0, TierName.Length - 1)].GetLocalization();

        /// <summary>The names a person's lines are filled with, and what the gift is and costs.</summary>
        public static Dictionary<string, string> Data(SocialPerson p, int tier, int price)
        {
            Dictionary<string, string> data = SocialLife.Data(p);
            data["gift"] = Tier(tier);
            data["amount"] = SocialLife.Money(price);
            return data;
        }
    }
}
