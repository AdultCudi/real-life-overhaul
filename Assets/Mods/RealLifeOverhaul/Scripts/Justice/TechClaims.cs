using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A client's civil claim against the player's tech firm over a product that failed it (a hack through it, or a deal it cancelled with losses counted), filed like
    /// <see cref="InvestorClaims"/> and one of Justice's own civil suits from then on: answered in the Legal file (settle, contest with counsel, or ignore it). Nothing here runs on a timer.
    /// </summary>
    public static class TechClaims
    {
        /// <summary>Files a claim for an amount in whole money by a client. Returns its number, or 0 with no court to file with.</summary>
        public static int File(long amount, string firm, string client, string product)
        {
            if (!DebtClaims.Available || amount <= 0)
            {
                return 0;
            }
            int claim = amount > int.MaxValue ? int.MaxValue : (int)amount;
            JusticeSuit suit = DebtClaims.Lodge(claim, "client");
            LegalPhone.Send("reallife_text_justice_suit_client", new Dictionary<string, string>
            {
                { "client", client ?? string.Empty }, { "firm", firm ?? string.Empty }, { "product", product ?? string.Empty }, { "amount", JusticeText.Money(claim) },
                { "day", JusticeText.N(suit.DueDay) }
            });
            JusticeDirector.Logger?.Info("Justice: civil claim " + suit.Number + " for " + claim + " filed by " + client + " against " + firm + " over " + product + ", answer by day "
                                         + suit.DueDay + ".");
            return suit.Number;
        }

        /// <summary>A claim not yet judged is taken back (a test put back). True if there was one.</summary>
        public static bool Withdraw(int number)
        {
            if (!DebtClaims.Remove(number, out int amount))
            {
                return false;
            }
            JusticeDirector.Logger?.Info("Justice: civil claim " + number + " for " + amount + " by a client was taken back unheard (a test put back).");
            return true;
        }
    }
}
