using System.Collections.Generic;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What the venture part does to the game: money as dated transactions, none deductible, and a founder's name.</summary>
    internal static class VentureGame
    {
        public const string InvestKey = "reallife_transaction_tech_venture_investment";
        public const string ReturnKey = "reallife_transaction_tech_venture_return";
        public const string FundKey = "reallife_transaction_tech_venture_fund";
        public const string FundBackKey = "reallife_transaction_tech_venture_fund_back";
        public const string DiligenceKey = "reallife_transaction_tech_venture_diligence_fee";
        public const string RaiseKey = "reallife_transaction_tech_venture_raise";
        public const string BridgeKey = "reallife_transaction_tech_venture_bridge_loan";
        public const string InterestKey = "reallife_transaction_tech_venture_bridge_interest";
        public const string ShareSaleKey = "reallife_transaction_tech_venture_share_sale";
        public const string DividendKey = "reallife_transaction_tech_venture_dividend";
        public const string WindKey = "reallife_transaction_tech_venture_wind_down";
        public const string PartnersKey = "reallife_transaction_tech_venture_partners";   // the co-founders and the staff with options paid for their shares at a sale of the firm
        public const string ExitKey = "reallife_transaction_tech_venture_exit";
        public const string TermSalaryKey = "reallife_transaction_tech_terms_salary";
        public const string TermBonusKey = "reallife_transaction_tech_terms_bonus";
        public const string TermDividendKey = "reallife_transaction_tech_terms_dividend";
        public const string TermBuyoutKey = "reallife_transaction_tech_terms_buyout";
        public const string TermEarnKey = "reallife_transaction_tech_terms_earn_out";
        public const string TermRemitKey = "reallife_transaction_tech_terms_remit";
        public const string TermCoverKey = "reallife_transaction_tech_terms_cover";
        public const string TermDividendTaxKey = "reallife_transaction_tech_terms_dividend_tax";
        public const string BankersKey = "reallife_transaction_tech_listing_bankers";
        public const string RelatedCostKey = "reallife_transaction_tech_related_cost";
        public const string BoardCashKey = "reallife_transaction_tech_board_cash";
        public const string RelatedTakingsKey = "reallife_transaction_tech_related_takings";

        private static GameInstance Save => SaveGameManager.Current;

        public static long Cash => Save != null ? (long)Mathf.Max(0f, Save.Money) * 100 : 0;

        /// <summary>Money out of the player's cash, cents; refused (false) if the cash does not cover it.</summary>
        public static bool Pay(long cents, string key, string name, BuildingRegistration at = null, bool force = false)
        {
            if (cents <= 0)
            {
                return true;
            }
            return Save != null && RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, Info(key, name), null, at != null ? at.Address : null, force);
        }

        /// <summary>
        /// Money out of the player's cash that the game's own tax deducts, under the words given: a contract firm's profit paid to its owner, which is no profit of the player's. The deduction
        /// is the game's own (TaxDeductibleName), so its yearly tax reads it without any change to a statement.
        /// </summary>
        public static bool PayDeductible(long cents, string key, string name, string deductibleWords)
        {
            if (cents <= 0)
            {
                return true;
            }
            if (Save == null)
            {
                return false;
            }
            TransactionInfo info = Info(key, name);
            info.SetTaxDeductibleName(deductibleWords);
            return RealLifeOverhaul.Economy.BizBooks.Book(-cents / 100f, info, null, null, true);
        }

        /// <summary>Money into the player's cash, cents.</summary>
        public static void Give(long cents, string key, string name, BuildingRegistration at = null)
        {
            if (cents > 0 && Save != null)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(cents / 100f, Info(key, name), null, at != null ? at.Address : null, true);
            }
        }

        private static TransactionInfo Info(string key, string name)
        {
            return new TransactionInfo(key, new Dictionary<string, string>(2) { { "name", name ?? string.Empty } });
        }

        /// <summary>A founder's name, the game's own way and one nobody in <paramref name="taken"/> has.</summary>
        public static string Founder(System.Collections.Generic.HashSet<string> taken)
        {
            var s = new Seeker();
            HiringGame.Name(s, taken);
            return s.P.Name;
        }
    }
}
