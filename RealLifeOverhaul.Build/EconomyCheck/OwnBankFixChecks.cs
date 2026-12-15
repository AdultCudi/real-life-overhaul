using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Ui;

// The player's own bank fixed, each reproduced here:
//   1. switched back on after its option or the credit side was off, it ran and booked up to a week of the days it stood still;
//   2. the extra capital asked of a bank founded after a closure could be taken straight back out as a dividend;
//   3. what a written-off loan brings back never finished within its months: each day took a part of what was left;
//   4. the founding and sale questions confirmed sums worked out again when Yes was pressed, after a day may have passed;
//   5. founding paid the licence and the capital as two transactions, and kept the licence if the game refused the capital;
//   6. the regulator's watch notice was told again after every load, as the day it was told was not saved;
//   7. a month run by the test tools left that notice held back, and the store moved a rewound bank's days to nothing;
//   8. the credit file's own card was joined to the bank only at the start, so a bank founded in the session refused every draw on it.
//   9. repaying other banks was kept to the room left to borrow, one step at a time, with no sum of its own.
internal static partial class Program
{
    private static void OwnBankFixes()
    {
        OwnBankFixStill();
        OwnBankFixAgainCapital();
        OwnBankFixRecovery();
        OwnBankFixConfirmed();
        OwnBankFixWatch();
        OwnBankFixRepay();
    }

    private static void OwnBankFixStill()
    {
        BankCity c = BankCity.Quiet(BankYear);
        OwnBank b = NewBank(c, 50);
        b.LastDay = 99;                       // stood down on day 100
        b.Still = true;
        OwnBank back = OwnBankStore.Read(OwnBankStore.Write(b), out _);
        Check(back != null && back.Still, "own bank fix: a line written while the feature stood down says so");
        OwnBankRules.Resume(back, 120, 7);
        Check(back.LastDay == 119 && !back.Still, "own bank fix: switched on again on day 120 after standing still from day 100, no day it stood still is run (" + back.LastDay + ")");
        OwnBank jump = NewBank(c, 50);
        jump.LastDay = 99;
        OwnBankRules.Resume(jump, 120, 7);
        Check(jump.LastDay == 112, "own bank fix: a bank that did not stand down still catches up a week at most");
        OwnBank recent = NewBank(c, 50);
        recent.LastDay = 118;
        OwnBankRules.Resume(recent, 120, 7);
        Check(recent.LastDay == 118, "own bank fix: a day not yet run when the save was made is still run");
        string director = EconomySource(@"OwnBank\OwnBankDirector.cs");
        string down = MemberText(director, "private void StandDown(");
        Check(down.IndexOf("_bank.Still = true", System.StringComparison.Ordinal) >= 0 && down.IndexOf("_bank.Still = true", System.StringComparison.Ordinal) < down.IndexOf("Write(Save)", System.StringComparison.Ordinal)
              && MemberText(director, "private void StartUp(").Contains("OwnBankRules.Resume(bank, save.Day, CatchUpDays)"),
            "own bank fix: the director marks the line it writes on standing down, and reads it back through the rule");
        string second = MemberText(director, "private void EachSecond(");
        string join = MemberText(director, "private void JoinCard(");
        Check(join.Contains("OwnCardSink.Bank = _bank.Running ? _bank : null;") && second.Contains("JoinCard();") && MemberText(director, "public bool Found(").Contains("JoinCard();")
              && MemberText(director, "private void StartUp(").Contains("JoinCard();") && Occurs(director, "OwnCardSink.Bank = ") == 4,
            "own bank fix: the credit file's own card is joined to the bank while it runs, also one founded or put back in the session, not only at the start");
    }

    private static void OwnBankFixAgainCapital()
    {
        BankCity c = BankCity.Quiet(BankYear);
        foreach (int closures in new[] { 0, 1, 2 })
        {
            var b = new OwnBank { Closures = closures };
            long capital = OwnBankRules.CapitalLeast(c.Level, closures, 0);
            OwnBankRules.Found(b, 10, 7, capital, "Again");
            b.FoundedLeast = OwnBankRules.LeastAt(0, b.Closures);
            Check(OwnBankRules.MostOut(b, c.Level) == 0 && b.FoundedLeast == OwnBankRules.LeastAt(0) * (1000 + closures * OwnBankCatalogue.AgainCapital) / 1000,
                "own bank fix: on the day a bank is founded after " + closures + " closure(s) no dividend can be taken (" + OwnBankRules.MostOut(b, c.Level) + ")");
        }
        Check(MemberText(EconomySource(@"OwnBank\OwnBankDirector.cs"), "public bool Found(").Contains("_bank.FoundedLeast = OwnBankRules.TierLeastAt(BankTiers.Community, EndScaleRules.Buying(Settings.EndScale), _bank.Closures)")
              && MemberText(EconomySource(@"OwnBank\OwnBankDirector.cs"), "public string FoundWhy(").Contains("share = EndScaleRules.Buying(Settings.EndScale)")
              && MemberText(EconomySource(@"OwnBank\OwnBankDirector.cs"), "public string FoundWhy(").Contains("capital = FoundCapital(level, _bank.Closures, share)"),
            "own bank fix: the bank keeps the capital it was founded with, closures and all (the least it was founded at is the tier's at the same scale and closures the capital asked was worked out at)");
    }

    private static void OwnBankFixRecovery()
    {
        BankCity c = BankCity.Quiet(BankYear);
        var day = new BankDay();
        OwnBank b = NewBank(c);
        for (int j = 0; j < OwnBankCatalogue.Segments; j++)
        {
            b.Lending[j] = false;
        }
        int months = OwnBankCatalogue.RecoverMonths * c.MonthDays;
        b.Recovering[OwnBankCatalogue.Shops] = 50000000L;
        b.Recover[OwnBankCatalogue.Shops] = months;
        long back = 0;
        RunBank(b, c, 2, months, null, day, d => back += day.Recovered);
        Check(b.Recovering[OwnBankCatalogue.Shops] == 0 && back == 50000000L,
            "own bank fix: a write-off's part comes back within its " + OwnBankCatalogue.RecoverMonths + " months (" + b.Recovering[OwnBankCatalogue.Shops] + " cents left)");
        OwnBank half = NewBank(c);
        for (int j = 0; j < OwnBankCatalogue.Segments; j++)
        {
            half.Lending[j] = false;
        }
        half.Recovering[OwnBankCatalogue.Shops] = 50000000L;
        half.Recover[OwnBankCatalogue.Shops] = months;
        RunBank(half, c, 2, months / 2, null, day);
        Check(System.Math.Abs(half.Recovering[OwnBankCatalogue.Shops] - 25000000L) <= 1000000L, "own bank fix: it comes back evenly, half by half way (" + half.Recovering[OwnBankCatalogue.Shops] + ")");
    }

    private static void OwnBankFixConfirmed()
    {
        string director = EconomySource(@"OwnBank\OwnBankDirector.cs"), app = EconomySource(@"OwnBank\OwnBankApp.cs"), asks = EconomySource(@"OwnBank\OwnBankDirector.Exchange.cs");
        string live = ModSource(@"Ui\Money\OwnBankLive.cs");
        string found = MemberText(director, "public bool Found("), sell = MemberText(director, "public bool Sell(");
        // The founding question is the director's one (the bank's two pages and the Exchange House's desk all ask it): it works the two sums out once, shows them in the game's question, and
        // the yes answers Found with those same sums, which is refused when a day has changed them. No page calls Found with sums of its own.
        string ask = MemberText(asks, "public bool AskToFound(Action after)"), askFound = MemberText(asks, "private void AskFound(string name, long licence, long capital, Action after)");
        bool founding = found.Contains("licence != licenceAsked || capital != capitalAsked") && ask.Contains("licence = FoundLicence(level, buy), capital = FoundCapital(level, _bank.Closures, buy)")
                        && Occurs(ask, "AskFound(") == 2 && ask.Contains("licence, capital, after)")
                        && askFound.Contains("OwnBankText.Money(licence)") && askFound.Contains("OwnBankText.Money(capital)") && askFound.Contains("Found(name, licence, capital, out string why)")
                        && app.Contains("_director.AskToFound(Refresh)") && live.Contains("director.AskToFound(Moved)") && asks.Contains("AskToFound(again)")
                        && Occurs(app, ".Found(") == 0 && Occurs(live, "director.Found(") == 0;
        Check(founding && sell.Contains("OwnBankRules.SaleValue(_bank) != priceAsked") && app.Contains("_director.Sell(value, out string why)") && live.Contains("director.Sell(value, out string why)"),
            "own bank fix: founding and selling go ahead only at the sums the player confirmed");
        int pay = found.IndexOf("OwnBankGame.Pay(capital", System.StringComparison.Ordinal);
        Check(pay > 0 && found.IndexOf("OwnBankGame.Give(licence, OwnBankCatalogue.LicenceKey, hq, named, GameBooks.Licensing)", pay, System.StringComparison.Ordinal) > pay
              && found.IndexOf("|| !OwnBankGame.Pay(capital", System.StringComparison.Ordinal) < 0,
            "own bank fix: a capital payment the game refuses gives the licence back");
    }

    private static void OwnBankFixWatch()
    {
        BankCity c = BankCity.Quiet(BankYear);
        OwnBank b = NewBank(c, 30);
        b.WatchTold = 57;
        OwnBank back = OwnBankStore.Read(OwnBankStore.Write(b), out _);
        Check(back != null && back.WatchTold == 57 && OwnBankRules.WatchDue(60, back.WatchTold, c.MonthDays) == false,
            "own bank fix: the day the watch was told is saved, so a load does not tell it again within the month");
        string line = OwnBankStore.Write(NewBank(c, 30));
        int head = line.IndexOf("^s:", System.StringComparison.Ordinal), end = line.IndexOf('^', head + 3);
        string[] fields = line.Substring(head + 3, end - head - 3).Split('|');
        string older = line.Substring(0, head + 3) + string.Join("|", fields, 0, 33) + line.Substring(end);
        OwnBank old = OwnBankStore.Read(older, out _);
        Check(fields.Length >= 35 && old != null && old.WatchTold == int.MinValue && !old.Still, "own bank fix: a line written before both fields reads as never told and not stood still");
        Check(EconomySource(@"OwnBank\OwnBankDirector.cs").IndexOf("_watchTold", System.StringComparison.Ordinal) < 0, "own bank fix: the director keeps no watch day of its own");

        OwnBank t = NewBank(c, 3);
        t.WatchTold = 5;
        OwnBankRules.Rewind(t, 10);
        OwnBank rewound = OwnBankStore.Read(OwnBankStore.Write(t), out _);
        Check(t.WatchTold == -5 && rewound != null && rewound.FoundedDay == -7 && rewound.LastDay == t.LastDay && rewound.MonthFrom == -7 && rewound.WatchTold == -5,
            "own bank fix: a test's month moves the watch day back with the bank, and a rewound bank's days read back as they were");
        OwnBank never = NewBank(c, 3);
        OwnBankRules.Rewind(never, 10);
        Check(never.WatchTold == int.MinValue, "own bank fix: a watch never told stays never told through a rewind");
    }

    private static void OwnBankFixRepay()
    {
        var f = new OwnBankFacts { CapitalStep = OwnBankCatalogue.CapitalStepCents, Borrowed = D(450000), BorrowRoom = 0 };
        var v = new MoneyView();
        int whole = OwnBankBuild.RepayDollars(v, f);
        v.F[MoneyView.FRepay] = 200000;
        int typed = OwnBankBuild.RepayDollars(v, f);
        v.F[MoneyView.FRepay] = 900000;
        int over = OwnBankBuild.RepayDollars(v, f);
        v.F[MoneyView.FRepay] = 150000;
        int stepped = OwnBankBuild.RepayDollars(v, f);
        f.Borrowed = D(50000);
        v.F[MoneyView.FRepay] = 0;
        int little = OwnBankBuild.RepayDollars(v, f);
        Check(whole == 400000 && typed == 200000 && over == 400000 && stepped == 100000 && little == 100000,
            "own bank fix: repaying other banks starts at the whole sum owed, takes a sum of its own to the step and is not kept to the room to borrow (" + whole + ", " + typed + ", " + over + ", " + stepped + ", " + little + ")");
        string live = Read(@"Ui\Money\OwnBankLive.cs");
        Check(live.Contains("director.Repay(OwnBankBuild.RepayDollars(view, _facts) * 100L, out string why)"), "own bank fix: the Repay press repays the sum the stepper shows");
    }
}
