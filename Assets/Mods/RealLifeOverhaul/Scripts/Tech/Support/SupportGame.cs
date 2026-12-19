using System.Collections.Generic;
using BAModAPI;
using Entities;
using Helpers;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the support companies do to the game: their money as dated transactions at each firm. Between two firms of the player's a maker pays its support company a fee, and the same sum
    /// is booked at the support company. It is no sale: the player's group sold nothing to anybody, so neither side is takings and neither is marked tax deductible, and the group's, the
    /// company's and the tax pages count nothing twice. In the game's daily statement the fee is a cost row at the maker and the recharge a credit row at the support company
    /// (<see cref="RowOf"/>, Economy/BizLines.CreditRows), so each firm's own profit is right and the two net to nothing. The charge a product's customers pay for better service is money
    /// from outside: takings at the maker. The one place of this part that touches the game's types. COST: nothing per frame; a few transactions on the game day.
    /// </summary>
    internal static class SupportGame
    {
        /// <summary>A maker's fee to the support company that answers for its product (a cost at the maker; BizLines holds it).</summary>
        public const string FeeKey = "reallife_transaction_tech_support_fee";

        /// <summary>The same money at the support company, positive and under a cost key: a credit among its statement's rows (BizLines holds it, and its row in CreditRows).</summary>
        public const string RechargeKey = "reallife_transaction_tech_support_recharge";

        /// <summary>The charge customers pay for a product's service level: takings at the maker.</summary>
        public const string ChargeKey = "reallife_transaction_tech_support_charge";

        /// <summary>The statement's row of the fees a maker pays its support company.</summary>
        public const string FeeRow = "reallife_books_tech_support";

        /// <summary>The statement's row of what a support company bills the player's other firms: a credit, under nothing (Economy/BizLines.CreditRows names it too).</summary>
        public const string RechargeRow = "reallife_books_tech_support_recharge";

        /// <summary>True for a transaction type that is takings of the support part (for the economy's books).</summary>
        public static bool IsTakings(string type) => type == ChargeKey;

        /// <summary>The row of a business's statement a transaction type of the support part belongs to; null for none.</summary>
        public static string RowOf(string type) => type == FeeKey ? FeeRow : type == RechargeKey ? RechargeRow : null;

        private static GameInstance Save => SaveGameManager.Current;

        private static TransactionInfo Info(string key, string name) => new TransactionInfo(key, new Dictionary<string, string>(2) { { "name", name ?? string.Empty } });

        /// <summary>A maker pays its support company, cents: a cost at the maker's business, dated the day that ended. False when nothing was booked.</summary>
        public static bool Pay(long cents, BuildingRegistration maker, string providerName, int day)
        {
            return cents > 0 && Save != null && maker != null && RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, Info(FeeKey, providerName), day, maker.Address, true);
        }

        /// <summary>The same sum at the support company's business, dated the same day. False when nothing was booked.</summary>
        public static bool Recharge(long cents, BuildingRegistration provider, string makerName, int day)
        {
            return cents > 0 && Save != null && provider != null && RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(RechargeKey, makerName), day, provider.Address, true);
        }

        /// <summary>What a firm's customers pay for its products' service levels, cents, at the maker's business. False when nothing was booked.</summary>
        public static bool Charge(long cents, BuildingRegistration maker, string makerName, int day)
        {
            return cents > 0 && Save != null && maker != null && RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(ChargeKey, makerName), day, maker.Address, true);
        }
    }
}
