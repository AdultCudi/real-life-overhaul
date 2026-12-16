using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Ui;

// A player's reports on money: the bank's Cards page, EconoView's business page, and the company's listing page. Each check here would have caught the report.
//   1. Cards: the bank-wide "Issue cards" switch was the first thing a short card dropped, a kind said "yes" while the business was off, the Black card and the
//      player's own card were cut to a title, and a kind's page had no way to the switch.
//   2. EconoView: a business whose takings are the mod's own (an office, a bank, a construction company, a showroom) showed its sales with a Money in of "nothing",
//      and a heading's total stood at the far edge, under neither column.
//   3. Listing: the Engage advisers sheet gave a count with no list, and a business sold stayed as the company's name.
internal static partial class Program
{
    private static void Money37()
    {
        Money37Cards();
        Money37Statement();
        Money37Sources();
        Money37Texts();
    }

    private static OwnBankFacts Money37Facts(bool cardsOn, bool blackOn)
    {
        OwnBankFacts f = UiSamples.OwnBankFactsOf("bank");
        f.CardsOn = cardsOn;
        f.BlackOn = blackOn;
        f.CardFees = new long[] { 0, 2000, 5000 };
        f.CardKinds = new OwnCardKindFact[5];
        f.CardLimits = new long[5][];
        for (int j = 0; j < 5; j++)
        {
            f.CardKinds[j] = new OwnCardKindFact { Tier = "Tier " + j, Name = "People " + j, Issue = j != 0, LimitCents = 30400L * (j + 1), Wanted = 22, AutoShare = 800, QueueShare = 190 };
            f.CardLimits[j] = new long[] { 30400L, 60800L, 121600L };
        }
        f.CardFig = new long[CardTerms.Figures];
        f.CardLast = new long[CardTerms.Figures];
        f.BlackFig = new long[CardTerms.Figures];
        f.BlackWealths = new long[] { 100000000L, 200000000L };
        f.BlackFees = new long[] { 0, 50000, 100000 };
        f.BlackRewards = new[] { 50, 100, 150 };
        f.OwnName = "Black";
        f.OwnMost = 5000000L;
        f.OwnLeast = 100000L;
        f.OwnStep = 100000L;
        return f;
    }

    private static MoneyModel Money37Page(OwnBankFacts f, string row)
    {
        var m = new MoneyModel { App = MoneyApp.OwnBank, Tab = OwnBankBuild.CardsTab };
        m.View.Row = row;
        OwnBankBuild.Fill(m, f, BankWords());
        return m;
    }

    private static string Money37Cell(MoneyModel m, int row, int cell) => m.Table.Rows[row].Cells[cell];

    private static void Money37Cards()
    {
        // The Issuing column tells the truth: a kind that is on while the card business is off is Stopped, never "yes".
        MoneyModel off = Money37Page(Money37Facts(false, true), null);
        MoneyModel on = Money37Page(Money37Facts(true, true), null);
        Check(Money37Cell(off, 1, 7) == "Stopped" && Money37Cell(off, 0, 7) == "no" && Money37Cell(on, 1, 7) == "yes" && Money37Cell(on, 0, 7) == "no",
            "money37 cards: the Issuing column says Stopped for a kind that is on while the card business is off, yes when it issues, no when the kind is off");
        Check(off.Table.Rows.Length == 6 && Money37Cell(off, 5, 0) == "Black card service" && Money37Cell(off, 5, 7) == "Stopped" && off.RowIds[5] == OwnBankBuild.BlackRow,
            "money37 cards: the Black card is the sixth row of the table, Stopped while the business is off");
        Check(off.Cards.Length == 3 && off.Cards[0].SwitchFirst && off.Cards[0].SwitchLabel == "Issue cards" && !off.Cards[0].SwitchOn,
            "money37 cards: with no kind picked the page holds the rules (the bank-wide switch first), the month and the owner's own card");

        // A kind's page offers the bank-wide switch while it is off, with the reason, and not while it is on.
        MoneyModel kindOff = Money37Page(Money37Facts(false, false), "c|1");
        MoneyModel kindOn = Money37Page(Money37Facts(true, false), "c|1");
        bool start = false;
        foreach (UiActionModel a in kindOff.Cards[0].Actions)
        {
            start |= a.Command == MoneyCommands.CardAct && (a.Arg & 0xFF) == (int)MoneyAct.CardsStart && a.Label == "Issue cards";
        }
        bool startOn = false;
        foreach (UiActionModel a in kindOn.Cards[0].Actions)
        {
            startOn |= (a.Arg & 0xFF) == (int)MoneyAct.CardsStart;
        }
        Check(start && !startOn && kindOff.Cards[0].Chip == "Stopped" && kindOn.Cards[0].Chip == "Issuing" && kindOff.Cards[0].Lines[0].Value != null
              && kindOff.Cards[0].Lines[0].Value.Contains("card business is off"),
            "money37 cards: a kind's page says the card business is off and offers a button that starts it, only while it is off");

        // Every part of the page is drawn in a full window: the switch, the rules, the month, the owner's card, and the Black card's terms and books.
        string page = TextsOf(LayBankModel(Money37Page(Money37Facts(false, true), null)));
        Check(page.Contains("Issue cards") && page.Contains("Your card rate") && page.Contains("Yearly fee") && page.Contains("Approved at once from a score of")
              && page.Contains("Declined under a score of") && page.Contains("Interest") && page.Contains("Written off") && page.Contains("Your Black card") && page.Contains("Open the card business first."),
            "money37 cards: the page's switch, its four rules, the month and the owner's card all show in a full window, none cut off");
        string black = TextsOf(LayBankModel(Money37Page(Money37Facts(false, true), OwnBankBuild.BlackRow)));
        Check(black.Contains("Offer the Black card") && black.Contains("Rewards on what is spent") && black.Contains("Savers who qualify by wealth") && black.Contains("Open the card business first."),
            "money37 cards: the Black card's page shows its switch, its four terms and its books in a full window");

        // A card short of room scrolls: a switch asked first stands in sight at once, one asked last is reached by its scroll. Neither is dropped.
        var card = new UtilitiesCard { Title = "Credit cards", Sub = "Bank", SwitchLabel = "Issue cards", SwitchFirst = true, Lines = new[] { BankParts.Pair("A", "1"), BankParts.Pair("B", "2"), BankParts.Pair("C", "3") },
            Steps = new[] { new UtilitiesStep { Label = "Rate", Value = "5%" }, new UtilitiesStep { Label = "Fee", Value = "None" } } };
        var s = new UiScene();
        UtilitiesFace.Card(s, UiAt.Screen, card, 0f, 0f, 480f, 150f, 1, 2, 3, UiDefaultKeys.Keyboard, true, true);
        card.SwitchFirst = false;
        var s2 = new UiScene();
        UtilitiesFace.Card(s2, UiAt.Screen, card, 0f, 0f, 480f, 150f, 1, 2, 3, UiDefaultKeys.Keyboard, true, true);
        int first = SwitchSight(s, "Issue cards"), last = SwitchSight(s2, "Issue cards");
        Check(first == 1 && last == 2, "money37 cards: a short card shows a switch asked first at once and one asked last by its scroll (" + first + ", " + last + ")");

        // The cards that do not fit at the right of a short table stand under it: all are laid and their controls are targets.
        var scene = new UiScene();
        MoneyModel full = Money37Page(Money37Facts(false, true), null);
        MoneyPages.Lay(scene, full, UiFrame.FullMenu(16f / 9f, "Banks"), true, UiDefaultKeys.Keyboard);
        int switches = 0;
        for (int i = 0; i < scene.NodeCount; i++)
        {
            switches += scene.Nodes[i].Command >= MoneyCommands.CardSwitch && scene.Nodes[i].Command < MoneyCommands.CardSwitch + MoneyCommands.CardsMost ? 1 : 0;
        }
        Check(switches >= 1 && NodeOf(scene, MoneyCommands.CardSwitch + 0, 0) >= 0, "money37 cards: the bank-wide switch is a target of the page");
    }

    private static void Money37Statement()
    {
        UiWords en = UiWords("en");
        var v = new EconoState
        {
            Page = UiEcono.Business, Money = x => "$" + x.ToString("N0"), DayNames = new[] { "Yesterday (Day 249)", "Day 248" }, DayNumbers = new[] { 249, 248 },
            Businesses = new[] { "SpaceX" }, BusinessChosen = 0, BusinessKind = "Software Studio", BusinessDays = new[] { "Yesterday (Day 249)", "Day 248" },
            BusinessRows = new[]
            {
                new EconoIncomeRow { Key = "econoview_row_sales", Name = "Sales", Parent = -1, Texts = new[] { "$353,566.00", null, null, null } },
                new EconoIncomeRow { Key = "econoview_row_ongoing_expenses", Name = "Ongoing Expenses", Parent = -1, Texts = new[] { "-$103,026.60", null, null, null } },
                new EconoIncomeRow { Key = "econoview_row_salaries", Name = "Salaries", Parent = 1, Kind = -1, Texts = new[] { "$92,035.65", null, null, null } },
                new EconoIncomeRow { Key = "econoview_row_rent", Name = "Rent", Parent = 1, Kind = -1, Texts = new[] { "$10,991.00", null, null, null } },
            },
            BusinessSales = new[] { 353566f, 0f }, BusinessProfit = new[] { 249459f, 0f },
            BusinessCosts = new[] { new[] { 92035.65f, 10991f, 0f, 0f, 0f, 0f }, new float[6] },
            BusinessItems = new[] { new[] { "Software takings" }, new string[0] }, BusinessItemSales = new[] { new[] { 353566f }, new float[0] }
        };
        var m = new UiEconoModel();
        EconoViews.Page(m, en, v);
        Check(m.In != null && m.In.Labels.Length == 1 && m.In.Labels[0] == "Software takings" && m.In.Shares[0] == 353566f,
            "money37 econoview: the money in of a business whose takings are the mod's own is told by what brought it, and adds up to its sales");
        UiStatementGroup sales = m.Statement.Groups[0], ongoing = m.Statement.Groups[1];
        Check(sales.TotalColumn == 2 && sales.Total == "$353,566.00" && ongoing.TotalColumn == 3 && ongoing.Total == "$103,026.60",
            "money37 econoview: a heading's total stands in the column of its lines, money out without its minus");

        // The band's total ends where its lines' figures of the same column end.
        var scene = new UiScene();
        UiStatement.Lay(scene, UiAt.Screen, m.Statement, 0f, 0f, 1000f, 500f, UiDefaultKeys.Keyboard);
        float bandRight = -1f, lineRight = -2f, farRight = -3f;
        for (int i = 0; i < scene.ItemCount; i++)
        {
            ref UiItem it = ref scene.Items[i];
            if (it.Kind != UiKind.Text)
            {
                continue;
            }
            bandRight = it.Text == "$103,026.60" ? it.X + it.W : bandRight;
            lineRight = it.Text == "$92,035.65" ? it.X + it.W : lineRight;
            farRight = it.Text == "$353,566.00" ? it.X + it.W : farRight;
        }
        Check(Math.Abs(bandRight - lineRight) < 0.5f && farRight > 0f && farRight < 1000f - UiTokens.S4 - 80f,
            "money37 econoview: the band's money out ends where the lines' money out ends, and a money in total stands left of the edge (" + bandRight + " " + lineRight + " " + farRight + ")");
    }

    private static void Money37Sources()
    {
        string books = ModSource(@"Economy\GameBooks.Takings.cs"), refresh = ModSource(@"Economy\GameBooks.cs"), read = ModSource(@"Ui\EconoView\EconoViewScreen.Read.cs");
        string own = MemberText(books, "private static bool IsOwnTakings(Transaction t)");
        Check(own.Contains("type == CityGame.TakingsKey || type == OnlineGame.TakingsKey || type == OnlineGame.RefundsKey || type == EstateGame.CommissionKey")
              && own.Contains("BizLines.Of(type) == BizLine.Takings") && own.Contains("EconomyBridges.Takings") && own.Contains("Dealership.DealerLines.Of(type) == DealerLine.Takings")
              && own.Contains("EmpireMotors.LineOf(t, Dealers.Count) == DealerLine.Takings")
              && refresh.Contains("t.transactionType == CityGame.TakingsKey")
              && refresh.Contains("t.transactionType == OnlineGame.TakingsKey || t.transactionType == OnlineGame.RefundsKey || t.transactionType == EstateGame.CommissionKey")
              && refresh.Contains("kind == BizLine.Takings"),
            "money37 books: the takings the business page lists are the kinds Refresh counts into the day's sales, no others");
        string sold = MemberText(read, "private static void OwnTakings(EconoState v,");
        Check(sold.Contains("day.TotalSales - listed <= 0.5f") && sold.Contains("GameBooks.OwnTakings(v.DayNumbers[index], at, OwnKeys, OwnAmounts)") && sold.Contains("LabelSuffix"),
            "money37 econoview: the mod's takings are added only where the game's goods fall short of the day's sales, named by their kind's label");

        string listing = ModSource(@"Markets\MarketDirector.Listing.cs"), day = ModSource(@"Markets\MarketDirector.Own.cs"), sheet = ModSource(@"Ui\Stocks\StocksBuild.Own.cs");
        string named = MemberText(listing, "private void Named(ListingFile f)");
        Check(named.Contains("f.Stage < ListingStage.Building") && named.Contains("!f.Test") && named.Contains("Save.Day != _namedDay") && named.Contains("if (now != f.Name)"),
            "money37 listing: the company's name is read again once a day until the prospectus, so a business sold is no longer the company");
        Check(MemberText(day, "private void OwnDay(int day)").Contains("Named(f);"), "money37 listing: the day's pass reads the name again, so the page is right before it is opened");
        string engage = sheet.Substring(Math.Max(0, sheet.IndexOf("case OwnEngage:", StringComparison.Ordinal)), 1600);
        Check(engage.Contains("ListingText.Need(i)") && engage.Contains("MarketApp.Figure(r[i], r[i].Has") && engage.Contains("MarketApp.Figure(r[i], r[i].Needed") && engage.Contains("r[i].Met ? 1 : -1")
              && engage.Contains("for (int i = 0; i < r.Length; i++)"), "money37 listing: the Engage advisers sheet lists every requirement with what is held against what is asked, met or not");
        string cards = ModSource(@"Economy\OwnBank\OwnBankApp.Growth.cs");
        Check(cards.Contains("\"reallife_ibox_chip_stopped\"));") && cards.Contains("reallife_ob_card_business_off") && cards.Contains("box.Switch(\"reallife_ob_card_switch\", f.CardsOn"),
            "money37 cards: the old interface's list and kind page tell the same truth about a stopped card business and carry the switch");
        Check(ModSource(@"Ui\Money\OwnBankLive.cs").Contains("case MoneyAct.CardsStart: director.SetCards(true); return true;"), "money37 cards: the kit's start button runs the director's own switch");
    }

    private static void Money37Texts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        Check(en.TryGetValue("reallife_ob_card_business_off", out string said) && said.Length > 0 && !said.Contains("!") && !said.Contains("—") && !said.Contains("–") && !said.Contains(" - "),
            "money37 texts: the card business notice is in en, in plain words");
        Check(WhatsNewHas(en, "EconoView shows where the money came from") && WhatsNewHas(en, "no longer keeps a business you sold")
              && WhatsNewHas(en, "shows the switch that starts issuing cards"), "money37 texts: What's new tells of the three fixes");
        string keys = ModSource(@"Ui\UiScreens.Money.Bank.cs");
        Check(keys.Contains("\"reallife_ob_card_business_off\"") && keys.Contains("\"reallife_ibox_sec_now\""), "money37 texts: the Your bank screen lists the keys the cards page now writes");
    }

    // Where a text of a short card stands: 0 nowhere, 1 in sight at once, 2 under the edge of a region that scrolls to it.
    private static int SwitchSight(UiScene s, string words)
    {
        for (int i = 0; i < s.ItemCount; i++)
        {
            if (s.Items[i].Text != words)
            {
                continue;
            }
            int clip = s.Items[i].Clip;
            if (clip < 0 || s.Items[i].Y + s.Items[i].H <= s.Clips[clip].H)
            {
                return 1;
            }
            return s.Items[i].Y + s.Items[i].H <= s.Clips[clip].ContentHeight + 0.5f ? 2 : 0;
        }
        return 0;
    }
}
