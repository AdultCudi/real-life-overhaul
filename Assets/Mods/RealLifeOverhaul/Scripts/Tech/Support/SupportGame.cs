using System.Collections.Generic;
using BAModAPI;
using Entities;
using Helpers;
using Localizor;
using Streets;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the support companies do to the game: the money between the player's own firms as dated transactions at each firm. A product's maker pays its support company a fee (a cost at the maker)
    /// and the support company books the same amount back under a cost line of its own, positive, so the group's statement nets to nothing and no sale is counted twice; neither side is marked
    /// tax deductible, so the tax pages count the money once too. The charge a product's customers pay for better service is takings at the maker. The one place of this part that touches the
    /// game's types. COST: nothing per frame; a few transactions on the game day.
    /// </summary>
    internal static class SupportGame
    {
        /// <summary>A maker's fee to the support company that answers for its product (a cost at the maker; BizLines holds it).</summary>
        public const string FeeKey = "reallife_transaction_tech_support_fee";

        /// <summary>The same money at the support company, positive and under a cost line, counted against its costs as a refund is (BizLines holds it).</summary>
        public const string RechargeKey = "reallife_transaction_tech_support_recharge";

        /// <summary>The charge customers pay for a product's service level: takings at the maker.</summary>
        public const string ChargeKey = "reallife_transaction_tech_support_charge";

        /// <summary>True for a transaction type that is takings of the support part (for the economy's books).</summary>
        public static bool IsTakings(string type) => type == ChargeKey;

        private static GameInstance Save => SaveGameManager.Current;

        private static TransactionInfo Info(string key, string name) => new TransactionInfo(key, new Dictionary<string, string>(2) { { "name", name ?? string.Empty } });

        /// <summary>A maker pays a support company, cents: a cost at the maker's business, dated the day that ended, and the same sum back at the support company's.</summary>
        public static void Fee(long cents, BuildingRegistration maker, string makerName, BuildingRegistration provider, string providerName, int day)
        {
            if (cents <= 0 || Save == null || maker == null || provider == null)
            {
                return;
            }
            RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, Info(FeeKey, providerName), day, maker.Address, true);
            RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(RechargeKey, makerName), day, provider.Address, true);
        }

        /// <summary>What a product's customers pay for its service level, cents, at the maker's business.</summary>
        public static void Charge(long cents, BuildingRegistration maker, string productName, int day)
        {
            if (cents > 0 && Save != null && maker != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(ChargeKey, productName), day, maker.Address, true);
            }
        }
    }
}
