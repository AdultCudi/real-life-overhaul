using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Ui;

// The Finance app fixed, each reproduced here:
//   1. an approval's interest was taken with no word of it before, and cancelling took it with no question
//      (the warning is here; the charge itself is the credit products', changed with them);
//   2. net worth counted an approval's money, which goes back, as the player's own;
//   3. what leaves tomorrow had the game's rent without the city's change to it (CityFixChecks.cs);
//   4. a bank loan's amounts offered 500, under the least a bank lends once prices have risen;
//   5. a game loan picked in Accounts was known by its place in the list, so another could show as picked;
//   6. during a payment plan, "the next miss brings" named the step of the count, not the one a broken plan takes;
//   7. a test account's next payment was in the table's total;
//   8. a Standing notification could open the page on the row picked last time;
//   9. the Overview read the game's wealth without the fallback net worth has.
internal static partial class Program
{
    private static readonly string[] FinanceFixSteps =
    {
        "reallife_tab_step_reminder", "reallife_tab_step_fee", "reallife_tab_step_penalty", "reallife_tab_step_collections", "reallife_tab_step_repossession", "reallife_tab_step_claim"
    };

    private static void FinanceFixes()
    {
        FinanceFixNextStep();
        FinanceFixSources();
    }

    private static LadderState FinanceFixPlan()
    {
        return new LadderState { PlanLeft = 3000, PlanPerDay = 300, PlanUsed = true, Overdue = 3000, Step = (int)LadderStep.Collections };
    }

    private static void FinanceFixNextStep()
    {
        bool same = true;
        string seen = string.Empty;
        for (int level = ProductCatalogue.Relaxed; level <= ProductCatalogue.Hardcore; level++)
        {
            foreach (bool secured in new[] { true, false })
            {
                LadderState s = FinanceFixPlan(), copy = FinanceFixPlan();
                LadderStep expect = LadderRules.Missed(copy, level, secured, copy.Overdue);
                bool has = FinanceTables.NextStep(s, level, secured, out string key, out int away);
                bool right = expect != LadderStep.None ? has && away == 1 && key == FinanceFixSteps[(int)expect - 1] : !has || away > 1;
                same &= right && s.PlanLeft == 3000 && s.Misses == 0;
                seen += right ? string.Empty : " level " + level + (secured ? " secured" : string.Empty) + ": " + key + " in " + away;
            }
        }
        Check(same, "finance fix: during a payment plan the next miss names the step a broken plan takes, and the plan is untouched" + seen);
        FinanceTables.NextStep(FinanceFixPlan(), ProductCatalogue.Standard, true, out string car, out int carAway);
        Check(car == "reallife_tab_step_repossession" && carAway == 1, "finance fix: car finance in a plan: the next miss takes the car (" + car + " in " + carAway + ")");
        bool relaxed = FinanceTables.NextStep(FinanceFixPlan(), ProductCatalogue.Relaxed, false, out string after, out int afterAway);
        Check(!relaxed || afterAway > 1, "finance fix: where a broken plan takes no step, the next one named is a miss further on");
        Check(FinanceTables.NextStep(new LadderState(), ProductCatalogue.Standard, false, out string first, out int firstAway) && first == "reallife_tab_step_reminder" && firstAway == 1,
            "finance fix: with no plan the count's next step is named as before");
    }

    private static void FinanceFixSources()
    {
        string books = EconomySource(@"Finance\Books.cs"), overview = EconomySource(@"Finance\FinanceApp.Overview.cs");
        string worth = MemberText(books, "public static long NetWorth(");
        Check(worth.Contains("file.Relief.HasApproval ? file.Relief.ApprovedAmount") && worth.Contains("Wealth(out PersonalWealthData wealth)"),
            "finance fix: net worth leaves out an approval's money, which goes back to the lender");
        Check(overview.Contains("FinanceText.Money(Books.NetWorth())") && overview.Contains("Books.Wealth(out PersonalWealthData wealth)") && !overview.Contains("PlayerHelper.GetPersonalWealth()")
              && MemberText(books, "public static bool Wealth(").Contains("catch (Exception)"),
            "finance fix: the Overview shows net worth as the market and the rich list read it, and the game's wealth with its fallback");
        Check(MemberText(EconomySource(@"Finance\FinanceApp.Borrow.cs"), "private void Amounts(").Contains("AmountSteps[i] >= CreditCatalogue.LoanLeast"),
            "finance fix: a bank loan's amounts start at the least a bank lends at today's prices");
        string accounts = EconomySource(@"Finance\FinanceApp.Accounts.cs");
        Check(accounts.Contains("Row(LoanRowId(m))") && !accounts.Contains("Row(\"loan:\" + i)") && MemberText(accounts, "internal static string LoanRowId(").Contains("m.FirstDay"),
            "finance fix: a game loan's row is known by the loan, not its place in the list");
        Check(accounts.Contains("PaymentCells(row, next, day, today, !a.Test)") && MemberText(accounts, "private static void PaymentCells(").Contains("inTotal ? amount : double.NaN"),
            "finance fix: a test account's next payment is in no total");
        Check(MemberText(EconomySource(@"Finance\FinanceApp.cs"), "public void Opened(").Contains("_standingPick = _standing ? null : _standingPick"),
            "finance fix: a Standing notification opens the page with nothing picked");
        string products = EconomySource(@"Finance\FinanceApp.Products.cs");
        string finance = MemberText(products, "private void WriteFinance("), approval = MemberText(products, "internal static void WriteApproval(");   // the page Finance and the bank apps share
        Check(finance.Contains("WriteApproval(box, desk, relief, After);") && approval.Contains("\"reallife_econ_approval_charge\"") && approval.Contains("\"reallife_econ_confirm_cancel_approval\".Localize(")
              && finance.Contains("per_day = FinanceText.Money(ProductTerms.AdvanceCharge(")
              && approval.IndexOf("desk.CancelApproval(false)", System.StringComparison.Ordinal) > approval.IndexOf("GameConfirm.Show(\"reallife_econ_approval_cancel\"", System.StringComparison.Ordinal),
            "finance fix: an approval's interest is named before it is approved, on its page, and in a question before a cancel takes it");
        // The pay stepper shows what the player chose and moves on every press; the Pay press pays the same sum.
        int[] steps = { 500, 1000, 2500, 5000, 10000 };
        int once = FinanceRules.PayAmount(0, 1200, 9000), more = FinanceRules.StepAmount(once, 1, 9000, true, steps), twice = FinanceRules.PayAmount(more, 1200, 9000);
        Check(once == 1200 && more == 2500 && twice == 2500 && FinanceRules.StepAmount(twice, 1, 9000, true, steps) == 5000 && FinanceRules.PayAmount(77000, 1200, 9000) == 9000
              && FinanceRules.PayAmount(0, 0, 9000) == 1 && FinanceRules.PayAmount(-5, 1200, 800) == 800,
            "finance fix: the pay stepper starts at the suggested sum, follows the sum chosen, steps again from it and is kept to what is owed (" + once + ", " + more + ", " + twice + ")");
        string live = Read(@"Ui\Money\FinanceLive.Accounts.cs");
        string range = MemberText(live, "private static void PayRange(");
        Check(range.Contains("FinanceRules.PayAmount(v.Pay, suggested, most)") && !range.Contains("facts.PayAmount >") && live.Contains("FinanceRules.PayAmount(v.Pay, SuggestedPay(acct, RivalGame.Day), acct.Owed)")
              && live.Contains("a.PayAmount = a.PayLeast = a.PayMost = 0;"),
            "finance fix: the Accounts pay stepper reads the sum the player chose, never the figure it showed last time, and Pay pays that sum");
        // A card's Draw has its own sum, limited by the free limit and never by what is owed; untouched it takes the whole limit, which is the figure its stepper shows.
        // The real case is a card with a balance owed and a suggested payment of 0 (mid-cycle): the Pay stepper then reads 1, and the Draw must not follow it.
        int suggestedPay = 0, owedNow = 300, limit = 5000, drawShown = FinanceRules.DrawAmount(0, limit);
        Check(drawShown == limit && FinanceRules.PayAmount(0, suggestedPay, owedNow) == 1 && FinanceRules.DrawAmount(0, limit) != FinanceRules.PayAmount(0, suggestedPay, owedNow)
              && FinanceRules.DrawAmount(0, 4000) == 4000 && FinanceRules.DrawAmount(500, 4000) == 500 && FinanceRules.DrawAmount(3000, 4000) == 3000
              && FinanceRules.DrawAmount(9000, 4000) == 4000 && FinanceRules.DrawAmount(-5, 4000) == 4000 && FinanceRules.DrawAmount(0, 0) == 1,
            "finance fix: a card's Draw untouched takes the whole free limit even when the suggested payment is 0 and a balance is owed, "
            + "a chosen sum above the balance is kept, and never over the limit ("
            + drawShown + ")");
        string drawRange = MemberText(live, "private static void DrawRange(");
        string drawPress = MemberText(live, "private bool DoAccount(");
        Check(drawRange.Contains("FinanceRules.DrawAmount(v.Draw, most)") && drawRange.Contains("facts.DrawMost = most;") && !drawRange.Contains("Owed")
              && live.Contains("DrawRange(facts, v, AccountRules.MostDraw(acct));") && live.Contains("FinanceRules.DrawAmount(v.Draw, AccountRules.MostDraw(acct))")
              && !live.Contains("FinanceRules.DrawAmount(v.Pay") && !drawPress.Contains("v.Pay > 0 ? v.Pay : AccountRules.MostDraw(acct)")
              && live.Contains("a.CardDraw = false;"),
            "finance fix: the Draw stepper has its own range (the free limit) and sum, the press reads the same sum, and the Pay stepper's range stays the balance owed");
        string screen = Read(@"Ui\Money\FinanceScreen.cs");
        Check(screen.Contains("FinanceFace.ArgDraw") && screen.Contains("_view.Draw = to;") && screen.Contains("_view.Draw = value;") && screen.Contains("_view.TypingArg = arg;")
              && Read(@"Ui\Money\FinanceFace.Lists.cs").Contains("ArgDraw, false);"),
            "finance fix: the Draw stepper steps, types and shows its own typed digits, apart from the Pay stepper's");
        // The bank app draws on its own sum, the free limit untouched, and never reads the Pay stepper's sum.
        string bankApply = Read(@"Ui\Money\BanksLive.Apply.cs");
        Check(bankApply.Contains("view.F[MoneyView.FDraw] > 0 ? view.F[MoneyView.FDraw] : most") && !bankApply.Contains("view.F[MoneyView.FPay] > 0 ? view.F[MoneyView.FPay] : most"),
            "finance fix: the bank app's card Draw has its own sum (FDraw) limited by the free limit");
    }
}
