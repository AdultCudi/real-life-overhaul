using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

// Products at work for clients, the review's mending, 15 Dec 2026. Money across a renewal (the old deal's last days are billed, a flat licence's paid days count towards the new one), the
// pages of an offer that was never signed, the next bill of a flat licence's last month, an offer that can only be plain, the own-voice brief, the card's "who runs it" lines, no security
// deal for an own business, the test offer that tries every class, and the sources of the desk focus, the tests' state and the month test. Run with --techdeploy, and in the whole suite.
internal static partial class Program
{
    private static void DepMend()
    {
        DepMendMoney();
        DepMendPages();
        DepMendOffers();
        DepMendSources();
    }

    // A deal signed at day 100 and run day by day (the engineers giving its points, the client paying what is due) up to a day.
    private static void DepMendRun(DeployFile f, Deployment d, DeployInput input, int to)
    {
        for (int day = d.Start + 1; day <= to; day++)
        {
            d.Gave = DeployRules.SupportOf(d);
            DeployRules.Day(f, d, input, day, 1, null);
            DeployRules.Due(d, day);
        }
    }

    private static void DepMendMoney()
    {
        DeployBrief b = DeployCatalogue.BriefOf(1001);
        foreach (DeployForm form in new[] { DeployForm.Royalty, DeployForm.Share })
        {
            // a deal paid in arrears, its renewal signed five days into its last month: the days it ran since its last bill are billed then, at a month's pay for those days
            var f = new DeployFile { Seed = 21 };
            Firm firm = DepFirm(FirmKind.Consultancy, 500);
            DeployInput input = DepInput(DepProduct(1, features: 20), firm, DepStrong());
            Deployment d = DepSigned(f, input, b, form, false, false);
            int signDay = d.End - FirmsCatalogue.MonthDays + 5;
            DepMendRun(f, d, input, signDay);
            Deployment again = f.Deals.FirstOrDefault(x => x.Renews == d.Id);
            int served = signDay - d.LastBilled, billsBefore = d.Bills;
            long before = d.Paid + d.Owed, expected = DeployRules.NextBill(d, 1) * served / FirmsCatalogue.MonthDays;
            bool signed = again != null && DeployRules.Sign(f, again, form, false, false, input.Marks, signDay, 1, firm);
            long got = d.Paid + d.Owed - before;
            Check(signed && served == 5 && got == expected && got > 0 && d.Bills == billsBefore + 1 && d.Stage == (int)DeployStage.Ended && d.Closed == signDay && d.LastBilled == signDay,
                "deploy mend: signing the renewal of a " + form + " deal bills the " + served + " days it ran since its last bill, so its last days are paid (" + got + " cents of " + expected + ")");
            long due = DeployRules.Due(d, signDay + d.Lag);
            Check(due > 0 && d.Owed == 0 && d.Over, "deploy mend: the last bill of a renewed deal is paid on its day though the deal is over");
            // and with no renewal signed the last month is billed whole at the end, so a renewal loses no more than the days it spared
            var g = new DeployFile { Seed = 21 };
            Deployment plain = DepSigned(g, input, b, form, false, false);
            DepMendRun(g, plain, input, plain.End);
            Check(plain.Bills == DeployCatalogue.TermMonths && plain.Stage == (int)DeployStage.Ended,
                "deploy mend: a " + form + " deal left to run bills its twelve months and ends");
        }
        // a flat licence was paid in advance: the days it had paid for beyond the signing day are taken off the new licence's first bill
        foreach (int after in new[] { 0, 10, 29 })
        {
            var f = new DeployFile { Seed = 22 };
            Firm firm = DepFirm(FirmKind.Consultancy, 500);
            DeployInput input = DepInput(DepProduct(1, features: 20), firm, DepStrong());
            Deployment d = DepSigned(f, input, b, DeployForm.Flat, false, false);
            int lastMonth = d.End - FirmsCatalogue.MonthDays;
            DepMendRun(f, d, input, lastMonth + after);
            Deployment again = f.Deals.FirstOrDefault(x => x.Renews == d.Id);
            int signDay = lastMonth + after;
            long oldBefore = d.Paid + d.Owed;
            bool signed = again != null && DeployRules.Sign(f, again, DeployForm.Flat, false, false, input.Marks, signDay, 1, firm);
            long whole = again != null ? DeployRules.NextBill(again, 1) : 0;
            long wanted = whole * after / FirmsCatalogue.MonthDays;
            Check(signed && d.LastBilled == lastMonth && d.Paid + d.Owed == oldBefore && again.Owed == wanted && again.Bills == 1 && (after > 0 || again.Owed == 0),
                "deploy mend: a flat licence renewed " + after + " days into its last month has a first bill of " + after + " thirtieths of a month, the rest being paid for already: "
                + (again != null ? again.Owed : -1) + " of " + whole + " cents");
        }
    }

    private static void DepMendPages()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var words = new PlainWords();
        DeployBrief lift = DepBrief(DeployLane.Lift);
        // an offer never signed has no way of being paid and no term: its page, and the rows, do not say it has
        bool noTerms = true, rowsOk = true;
        foreach (DeployStage stage in new[] { DeployStage.Declined, DeployStage.Lapsed, DeployStage.Lost })
        {
            var d = new Deployment { Id = 1, Class = (int)DeployClass.Listed, Client = 1, ClientName = "Northgate", Brief = lift.Id, Stage = (int)stage, Offered = 100, OfferEnd = 107, Closed = 110, Value = 5000000, Perf0 = 700 };
            DeployPage page = DeployViews.Page(d, lift, DepStrong(), "Northgate Software", "Sales assistant", 120, 1, 0, true, words);
            noTerms &= !d.Signed && !page.Terms.Any(l => l.Key == "reallife_dep_terms_form" || l.Key == "reallife_dep_terms_term");
        }
        foreach (DeployStage stage in new[] { DeployStage.Pilot, DeployStage.Active, DeployStage.Ended, DeployStage.Cancelled })
        {
            var d = new Deployment { Id = 1, Class = (int)DeployClass.Listed, Client = 1, ClientName = "Northgate", Brief = lift.Id, Stage = (int)stage, Form = 1, Start = 100, End = 460, Value = 5000000, Perf0 = 700, Closed = stage >= DeployStage.Ended ? 300 : 0 };
            DeployPage page = DeployViews.Page(d, lift, DepStrong(), "Northgate Software", "Sales assistant", 120, 1, 0, true, words);
            noTerms &= d.Signed && page.Terms.Any(l => l.Key == "reallife_dep_terms_form") && page.Terms.Any(l => l.Key == "reallife_dep_terms_term");
        }
        Check(noTerms && !new Deployment { Stage = (int)DeployStage.Offered }.Signed, "deploy mend: the page of an offer that was declined, lapsed or lost to a rival does not say how it is paid or give a term, and a deal that was at work does");
        string app = string.Concat(DepSourceFiles(@"Tech\Deploy", "TechApp.Deploy.cs")), live = ModSource(@"Ui\Tech\TechLive.Deploy.cs");
        rowsOk &= app.Contains("d.Signed ? TechText.T(DeployViews.FormKey((DeployForm)d.Form))") && live.Contains("d.Signed ? TechText.T(DeployViews.FormKey((DeployForm)d.Form))")
                  && app.Contains("d.Signed ? d.End.ToString() : \"-\"") && live.Contains("d.Signed ? TechText.Day(d.End) : \"-\"") && app.Contains("int term = d.Signed ?") && live.Contains("int term = d.Signed ?")
                  && en.ContainsKey("reallife_dep_form_unsigned");
        Check(rowsOk, "deploy mend: the rows of both interfaces show a deal that was never signed with no way of being paid and no due day");
        // the next bill: a flat licence is billed in advance, so the month before its end has no bill on the end day; the others do
        bool flatNone = true, arrearsKept = true;
        foreach (DeployForm form in new[] { DeployForm.Flat, DeployForm.Royalty })
        {
            for (int back = 0; back <= 30; back += 15)
            {
                var d = new Deployment { Id = 1, Class = (int)DeployClass.Listed, Client = 1, ClientName = "Northgate", Brief = lift.Id, Stage = (int)DeployStage.Active, Form = (int)form, Start = 100, End = 460,
                    LastBilled = 460 - FirmsCatalogue.MonthDays + back - 15, Value = 5000000, Perf0 = 700, Uplift = 40, Bills = 11 };
                DeployPage page = DeployViews.Page(d, lift, DepStrong(), "Northgate Software", "Sales assistant", 440, 1, 0, true, words);
                bool next = page.Money.Any(l => l.Key == "reallife_dep_money_next");
                bool lastMonth = d.LastBilled + FirmsCatalogue.MonthDays >= d.End;
                flatNone &= form != DeployForm.Flat || next == !lastMonth;
                arrearsKept &= form == DeployForm.Flat || next;
            }
        }
        Check(flatNone && arrearsKept, "deploy mend: a flat licence's last month promises no bill on the end day, a licence billed in arrears does");
        // an offer that can only be plain says so on its page; an own business's offer is in its own voice
        var offer = new Deployment { Id = 2, Class = (int)DeployClass.Own, ClientPlace = "shop~1", ClientName = "Corner shop", Brief = lift.Id, Stage = (int)DeployStage.Offered, OfferEnd = 130, Value = 2000000, Perf0 = 700 };
        DeployPage plain = DeployViews.Page(offer, lift, DepStrong(), "Northgate Software", "Sales assistant", 125, 1, 0, true, words, new DeployOutside { PlainOnly = true, Day = 125 });
        DeployPage open = DeployViews.Page(offer, lift, DepStrong(), "Northgate Software", "Sales assistant", 125, 1, 0, true, words, new DeployOutside { Day = 125 });
        var listed = new Deployment { Id = 3, Class = (int)DeployClass.Listed, Client = 1, ClientName = "Northgate", Brief = lift.Id, Stage = (int)DeployStage.Offered, OfferEnd = 130, Value = 5000000, Perf0 = 700 };
        DeployPage big = DeployViews.Page(listed, lift, DepStrong(), "Northgate Software", "Sales assistant", 125, 1, 0, true, words, new DeployOutside { PlainOnly = true, Day = 125 });
        DeployPage none = DeployViews.Page(listed, lift, DepStrong(), "Northgate Software", "Sales assistant", 125, 1, 0, true, words, new DeployOutside { Day = 125 });
        Check(plain.Terms.Any(l => l.Key == "reallife_dep_terms_plain_only") && !open.Terms.Any(l => l.Key == "reallife_dep_terms_plain_only") && big.Terms.Any(l => l.Key == "reallife_dep_terms_plain_only")
              && !none.Terms.Any(l => l.Key == "reallife_dep_terms_plain_only") && plain.Brief.Key == "reallife_dep_brief_own" && big.Brief.Key == lift.Key && none.Brief.Key == lift.Key
              && DeployRules.ExclusiveWhy(offer) != 0 && en.ContainsKey("reallife_dep_terms_plain_only") && en.ContainsKey("reallife_dep_desk_subject_plain") && en.ContainsKey("reallife_dep_brief_own"),
            "deploy mend: an offer that cannot be exclusive says it can only be plain, and an own business's offer reads in the business's own voice and not a listed company's");
        // the card says who runs the work for each client that would take the product, with the rival side on; with it off it says nothing of rivals
        SectorFile world = SectorFresh(9);
        Firm firm = DepFirm(FirmKind.Consultancy, 500);
        Product p = DepProduct(features: 20);
        var withWorld = new List<ViewLine>();
        var without = new List<ViewLine>();
        var file = new DeployFile { Seed = 3 };
        DeployViews.Card(withWorld, p, firm, DepStrong(), file, 120, words, world);
        DeployViews.Card(without, p, firm, DepStrong(), file, 120, words);
        int takes = withWorld.Count(l => l.Key == "reallife_dep_card_takes"), runs = withWorld.Count(l => l.Key.StartsWith("reallife_dep_card_runs", StringComparison.Ordinal));
        bool placeholders = true;
        foreach (ViewLine l in withWorld)
        {
            if (!l.Key.StartsWith("reallife_dep_card_runs", StringComparison.Ordinal))
            {
                continue;
            }
            foreach (Match m in Regex.Matches(en.TryGetValue(l.Key, out string text) ? text : "{missing}", @"\{(\w+)\}"))
            {
                placeholders &= l.Pairs != null && Enumerable.Range(0, l.Pairs.Length / 2).Any(i => l.Pairs[i * 2] == m.Groups[1].Value);
            }
        }
        Check(takes > 0 && runs == takes && placeholders && !without.Any(l => l.Key.StartsWith("reallife_dep_card_runs", StringComparison.Ordinal)),
            "deploy mend: the product's card says who runs the work under each client that would take it (" + runs + " lines for " + takes + "), and says nothing of rivals with the tech markets off");
        // a department held by the player's own deal is said so; one a rival runs names the rival
        DeployBrief dept = DeployCatalogue.Briefs.First(x => x.Class == DeployClass.Department && x.Lane == DeployLane.Lift);
        var held = new DeployFile { Seed = 3 };
        held.Deals.Add(new Deployment { Id = 1, Class = (int)DeployClass.Department, Client = dept.Id, Brief = dept.Id, Stage = (int)DeployStage.Active, Start = 100, End = 460 });
        var heldLines = new List<ViewLine>();
        DeployViews.Card(heldLines, DepProduct(features: 20), DepFirm(FirmKind.Consultancy, 500), DepStrong(), held, 120, words, world);
        int named = 0;
        foreach (DeployBrief x in DeployCatalogue.Briefs.Where(y => y.Class == DeployClass.Department))
        {
            named += DeployRules.Incumbent(world, DeployClass.Department, x.Id, x, 120) != null ? 1 : 0;
        }
        Check(heldLines.Count(l => l.Key == "reallife_dep_card_runs_mine") <= 1 && named > 0, "deploy mend: a department held by the player's own deal is said to be, and the markets name a rival at some departments");
    }

    private static void DepMendOffers()
    {
        Dictionary<string, string> en = LocaleFile("en");
        // the test offer tries every class: a security firm with an own business, whose day's roll says Own and has nothing to offer, still gets an offer
        var shops = new List<DeployOwn> { new DeployOwn { Place = "shop~1", Name = "Corner Grocers", Trade = ClientTrade.Grocer, Year = 400000000 } };
        Firm security = DepFirm(FirmKind.Security, 1000);
        int made = 0, tried = 0, ownShield = 0;
        for (int day = 100; day < 700; day++)
        {
            var f = new DeployFile { Seed = 31 };
            DeployInput input = DepInput(DepProduct(features: 20), security, DepStrong());
            Deployment d = DeployRules.OfferNow(f, input, shops, day, 0);
            tried++;
            made += d != null ? 1 : 0;
            ownShield += d != null && d.K == DeployClass.Own ? 1 : 0;
        }
        Check(made == tried && ownShield == 0, "deploy mend: the test offer tries every class, so a strong product is offered to someone on every day (" + made + " of " + tried + "), and a security firm never to its own business");
        DeployInput strong = DepInput(DepProduct(features: 20), security, DepStrong()), weak = DepInput(DepProduct(features: 20), security, DepMarks(100, 100, 50, 200));
        Check(DeployRules.MeetsAny(strong) && !DeployRules.MeetsAny(weak) && en.ContainsKey("reallife_dep_test_full") && en.ContainsKey("reallife_dep_test_weak"),
            "deploy mend: a product that meets a brief but cannot be offered is told apart from one that is too weak");
        // an own business is offered growth products only
        Firm both = DepFirm(FirmKind.Consultancy, 1000);
        int ownOffers = 0, shield = 0;
        var g = new DeployFile { Seed = 32 };
        for (int day = 100; day < 3100; day++)
        {
            DeployRules.Offers(g, new List<DeployInput> { DepInput(DepProduct(features: 20), both, DepStrong()) }, shops, day, 0, null);
            foreach (Deployment d in g.Deals.Where(x => x.Open && x.Offered == day).ToList())
            {
                ownOffers += d.K == DeployClass.Own ? 1 : 0;
                shield += d.K == DeployClass.Own && DeployCatalogue.BriefOf(d.Brief).Lane == DeployLane.Shield ? 1 : 0;
                DeployRules.Decline(d, day);
            }
            DeployRules.Lapse(g, day, null);
        }
        Check(ownOffers > 5 && shield == 0, "deploy mend: an own business is offered growth products only, never a security deal that nothing would ever make it need (" + ownOffers + " own offers)");
    }

    private static void DepMendSources()
    {
        string director = ModSource(@"Tech\TechDirector.Deploy.cs"), tests = ModSource(@"Tech\TechDirector.Deploy.Tests.cs"), desk = ModSource(@"Tech\TechDirector.Deploy.Desk.cs");
        string app = string.Concat(DepSourceFiles(@"Tech\Deploy", "TechApp.Deploy.cs")), live = ModSource(@"Ui\Tech\TechLive.Deploy.cs");
        // the meeting is about the offer the player went to the desk for
        string lead = MethodText(director, "internal Deployment DeployLead(");
        Check(lead.Contains("d.Id == _deployFocus") && director.Contains("internal void DeployFocusOn(int id)") && app.Contains("_director.DeployFocusOn(id);") && live.Contains("_d.DeployFocusOn(id);")
              && desk.Contains("DeployPlainOnly(d, b) ? \"reallife_dep_desk_subject_plain\""), "deploy mend: Go to the desk on an offer's page makes the meeting about that offer, and a meeting that cannot be exclusive says so");
        // nothing of a test or of the desk is kept from another save
        string start = MethodText(director, "private void StartDeploy("), stop = MethodText(director, "private void StopDeploy(");
        Check(start.Contains("_deployTestSuit = 0;") && start.Contains("_deployTestDeal = 0;") && start.Contains("_deployFocus = 0;") && stop.Contains("_deployTestSuit = 0;") && stop.Contains("_deployTestDeal = 0;") && stop.Contains("_deployFocus = 0;"),
            "deploy mend: the claim test's suit and the desk's chosen offer are cleared when the part starts and when it stops, so another save's numbers never reach the courts");
        // the month test runs the one deal's day, not the whole day a second time
        string month = MethodText(tests, "public void TestDeployMonth(");
        Check(month.Contains("DeployMonthOf(d, Save.Day);") && !month.Contains("DeployRun(") && MethodText(tests, "private void DeployMonthOf(").Contains("DeployRules.Day(_deploy, d, input, day, HiringGame.Cycle, _deployNotes);")
              && !MethodText(tests, "private void DeployMonthOf(").Contains("DeployRules.Hacks(") && !MethodText(tests, "private void DeployMonthOf(").Contains("DeployRules.Offers("),
            "deploy mend: the month test works the one deal's day and never runs the day's attacks, offers and counters of every deal a second time");
        // the offer test says what it did with the offer notices off
        string offer = MethodText(tests, "public void TestDeployOffer(");
        Check(offer.Contains("_deployTestTell = true;") && director.Contains("(Settings.TechOfferNotes || _deployTestTell)") && offer.Contains("reallife_dep_test_full"), "deploy mend: the offer test tells its offer with the offer notices off, and says why when a strong product cannot be offered");
        // with no selector each way of being paid is a button of its own
        Check(app.Contains("answerHere && box.HasSelector") && app.Contains("reallife_dep_button_sign_flat") && app.Contains("reallife_dep_button_sign_royalty") && app.Contains("reallife_dep_button_sign_share")
              && app.Contains("private void AnswerPaid(int id, int pay)") && app.Contains("_director.DeploySign(id, 0, pay, 0, out string key"), "deploy mend: where the game's selector cannot be built, the page has a button for each way of being paid and no hidden default");
    }
}
