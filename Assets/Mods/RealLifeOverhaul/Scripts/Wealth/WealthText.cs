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
