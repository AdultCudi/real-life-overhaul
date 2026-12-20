using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Tech;

// The sale of a joint firm, one whose cap table holds the firms a merger of boards folded into it (run with --joint-sale): all of its firms go together for one price, every one is asked before
// anything moves, one the game would not take after the first had gone is its buyer's and never the player's again, the parts paid add up to the price over the joint cap table, and a save in
// the middle of an offer, of a sale agreed and of a contract brings back every firm of it. Game-free; the sources are read for what only the game can do.
internal static partial class Program
{
    private static void JointSaleAll()
    {
        JointSaleFirms();
        JointSaleContract();
        JointSaleLeft();
        JointSaleSave();
        JointSalePrice();
        JointSaleMoves();
        JointSaleSources();
        JointSaleTexts();
        JointSaleServices();   // ...and the Services app's way to sell it (JointSaleServicesChecks.cs)
    }

    private static readonly string[] JointPlaces = { "Elm~1", "Oak~2", "Pine~14" };

    // One firm before it merged: any cap table, or one with a round's money still in its account and perhaps a director's loan out.
    private static Cap JointSaleFirm(Random r, string place, bool common)
    {
        if (r.Next(3) > 0)
        {
            return BoardRandomCap(r, place, false, common);
        }
        Cap c = FundedCap(r.Next(7), 10000000 + r.Next(90000000));
        c.Place = place;
        c.Acc.Loan = r.Next(2) * r.Next(5000000);
        c.Acc.LoanDay = 150;
        return c;
    }

    // A joint firm of three: the survivor, and two that joined it one after the other.
    private static Cap JointSaleTable(Random r, bool common = false)
    {
        Cap c = JointSaleFirm(r, JointPlaces[0], common);
        for (int i = 1; i < JointPlaces.Length; i++)
        {
            Cap o = JointSaleFirm(r, JointPlaces[i], common);
            MergeFigures m = CapMerge.Plan(c, o, 400000000 + r.Next(600000000), 100000000 + r.Next(300000000), new MergeTerms { PremiumBp = r.Next(5) * 250, CashBp = r.Next(3) * 1000 });
            if (!m.Ok)
            {
                return null;
            }
            CapMerge.JoinAccounts(m.Joint, c, o, 200);
            CapMerge.JoinRights(m.Joint, c, o, 200);
            c = m.Joint;
        }
        return c;
    }

    // ---------------------------------------------------------------- every firm is asked, and every firm passes

    private static void JointSaleFirms()
    {
        var asked = new List<string>();
        string why = JointSaleRules.Blocked(JointPlaces, p =>
        {
            asked.Add(p);
            return p == "Oak~2" ? "reallife_svc_refuse_vehicle" : null;
        }, out string at);
        Check(why == "reallife_svc_refuse_vehicle" && at == "Oak~2" && asked.SequenceEqual(new[] { "Elm~1", "Oak~2" }), "joint sale: one firm that cannot go stops the sale of them all, and the refusal is about that firm");
        asked.Clear();
        why = JointSaleRules.Blocked(JointPlaces, p =>
        {
            asked.Add(p);
            return null;
        }, out at);
        Check(why == null && at == null && asked.SequenceEqual(JointPlaces), "joint sale: with nothing in the way every firm was asked");

        var left = new List<string> { "stale" };
        asked.Clear();
        Func<string, Func<string, bool>> but = bad => p =>
        {
            asked.Add(p);
            return p != bad;
        };
        Check(!JointSaleRules.HandOver(JointPlaces, but("Elm~1"), left) && left.Count == 0 && asked.SequenceEqual(new[] { "Elm~1" }), "joint sale: when the first firm does not go, none does and nothing is sold");
        asked.Clear();
        Check(JointSaleRules.HandOver(JointPlaces, but(null), left) && left.Count == 0 && asked.SequenceEqual(JointPlaces), "joint sale: every firm is handed over, its own first");
        asked.Clear();
        Check(JointSaleRules.HandOver(JointPlaces, but("Oak~2"), left) && left.SequenceEqual(new[] { "Oak~2" }) && asked.SequenceEqual(JointPlaces),
            "joint sale: one that fails after the first leaves the others alone, and is named as left");
        Check(!JointSaleRules.HandOver(new string[0], but(null), left) && JointSaleRules.HandOver(new[] { "Elm~1" }, but(null), left), "joint sale: a firm alone passes as it did");
    }

    // ---------------------------------------------------------------- a contract holds all the firms it was made for

    private static TermDeal JointBoss(TermFile f, int day = 100)
    {
        var choice = new TermChoice { Kind = TermKind.Boss };
        return SaleTermRules.Begin(f, TermPlanOf(TermKind.Boss), choice, JointPlaces[0], "Brightwork", "Northgate", 5, 0, day, 6000000, 800, JointPlaces);
    }

    private static void JointSaleContract()
    {
        var f = new TermFile { Seed = 3 };
        TermDeal d = JointBoss(f);
        Check(d.Place == "Elm~1" && d.Sites.SequenceEqual(new[] { "Oak~2", "Pine~14" }) && JointPlaces.All(p => f.BossOf(p) == d) && f.BossOf("Ash~3") == null && f.BossOf(string.Empty) == null,
            "joint sale: the player who stays as the boss stays at all the firms, and the contract holds every one of them for the buyer");
        TermDeal slice = SaleTermRules.Begin(f, TermPlanOf(TermKind.Slice), new TermChoice { Kind = TermKind.Slice }, "Ash~1", "Other", "Northgate", 5, 0, 100, 6000000, 800, new[] { "Ash~1", "Ash~2" });
        Check(slice.Sites.Count == 0 && f.BossOf("Ash~1") == null && f.BossOf("Ash~2") == null, "joint sale: every other way to be paid hands all of them over at once, so its deal holds none");
        TermDeal alone = TermBegin(f, TermPlanOf(TermKind.Boss), TermKind.Boss);
        Check(alone.Sites.Count == 0 && !alone.OnlyWaits && !d.OnlyWaits, "joint sale: a firm alone is held as it was");
        f.Deals.Remove(alone);

        // a firm of the contract that is gone, or that passed, leaves the others held
        Check(d.Leave("Oak~2") && f.BossOf("Oak~2") == null && f.BossOf("Elm~1") == d && f.BossOf("Pine~14") == d, "joint sale: a firm of the contract that is gone leaves the rest of it as it is");
        Check(d.Leave("Elm~1") && d.Place == "Pine~14" && d.Sites.Count == 0 && f.BossOf("Elm~1") == null && f.BossOf("Pine~14") == d, "joint sale: ...and the one it was kept under hands its place to the next");
        Check(!d.Leave("Pine~14") && d.Place.Length == 0 && f.BossOf("Pine~14") == null && f.BossOf(string.Empty) == null, "joint sale: with none left the contract holds nothing");
        // as many firms as a joint table keeps, each once
        var many = new List<string>();
        for (int i = 0; i < 40; i++)
        {
            many.Add("S~" + i / 2);
        }
        TermDeal big = SaleTermRules.Begin(f, TermPlanOf(TermKind.Boss), new TermChoice { Kind = TermKind.Boss }, "S~0", "Big", "Northgate", 5, 0, 100, 1, 1, many);
        Check(big.Sites.Count == SaleTermCatalogue.SitesMost && big.Sites.Distinct().Count() == big.Sites.Count && !big.Sites.Contains("S~0"), "joint sale: a contract names each firm once, as many as a joint cap table keeps in a save");
        // all the firms' pay days, reviews and target run once, on the one deal
        var g = new TermFile { Seed = 3 };
        TermDeal one = JointBoss(g);
        var ev = new List<TermEvent>();
        var w = new TermWorld { FirmHere = true, Takings = one.Mrr0, Customers = one.Cust0 };
        for (int day = 100; day <= 100 + SaleTermCatalogue.MonthDays * 3; day++)
        {
            SaleTermRules.Day(g, one, day, w, ev);
        }
        Check(ev.Count(e => e.Kind == TermEventKind.Salary) == 3 && ev.Count(e => e.Kind == TermEventKind.Remit) == 3, "joint sale: the boss of three firms is paid one salary a month and settles with the buyer once");
    }

    // ---------------------------------------------------------------- the second firm is never left behind

    private static void JointSaleLeft()
    {
        // every way one or both of the others can fail on the day of the sale, with a save and a load on each day until they pass
        int runs = 0, back = 0, wrong = 0, paid = 0;
        for (int bad = 1; bad < 4; bad++)
        {
            for (int free = 1; free <= 45; free += 11)
            {
                var f = new TermFile { Seed = 9 };
                var mine = new HashSet<string>(JointPlaces);
                int today = 200;
                Func<string, bool> give = p =>
                {
                    int i = Array.IndexOf(JointPlaces, p);
                    return i == 0 || (bad & (1 << (i - 1))) == 0 || today >= 200 + free ? mine.Remove(p) : false;
                };
                var left = new List<string>();
                bool sold = JointSaleRules.HandOver(JointPlaces, give, left);
                wrong += sold && left.Count > 0 ? 0 : 1;
                SaleTermRules.Left(f, left, "Brightwork", "Northgate", 5, 0, 900000000, today);
                var ev = new List<TermEvent>();
                for (; today <= 260 && f.Deals[0].Live; today++)
                {
                    runs++;
                    // whatever the player still runs of the sale is the buyer's, and nothing else is
                    back += mine.All(p => f.BossOf(p) != null) && JointPlaces.Where(p => !mine.Contains(p)).All(p => f.BossOf(p) == null) ? 0 : 1;
                    TermDeal d = f.Deals[0];
                    ev.Clear();
                    SaleTermRules.Day(f, d, today, new TermWorld { FirmHere = true }, ev);
                    paid += ev.Count(e => e.Kind != TermEventKind.Remit) + (d.Open || d.Paid != 0 ? 1 : 0);
                    var places = new List<string> { d.Place };
                    places.AddRange(d.Sites);
                    var wait = new List<string>();
                    if (JointSaleRules.HandOver(places, give, wait))
                    {
                        if (wait.Count == 0)
                        {
                            d.Handed = true;
                        }
                        else
                        {
                            places.Where(p => !wait.Contains(p)).ToList().ForEach(p => d.Leave(p));
                        }
                    }
                    f = SaleTermStore.Read(SaleTermStore.Write(f), out _);
                }
                wrong += mine.Count == 0 && !f.Deals[0].Live && JointPlaces.All(p => f.BossOf(p) == null) ? 0 : 1;
            }
        }
        Check(wrong == 0 && runs > 100, "joint sale: a firm the game would not take with the first one is tried again each day and goes to its buyer in the end, whichever it was and whenever it could (" + runs + " days)");
        Check(back == 0, "joint sale: until then it is held for the buyer, every day and after every load, so it cannot be sold, listed or kept a second time");
        Check(paid == 0, "joint sale: it is no contract: no pay, no shares, no target and no review come of it, only the settling of its profit with the buyer");

        var file = new TermFile { Seed = 9 };
        TermDeal waits = SaleTermRules.Left(file, new[] { "Oak~2", "Pine~14" }, "Brightwork", "Northgate", 5, 1, 900000000, 200);
        Check(waits.OnlyWaits && waits.Live && !waits.Open && waits.Now == waits.Price && waits.Deferred == 0 && SaleTermRules.WithinRules(waits) && file.BossOf("Oak~2") == waits && file.BossOf("Pine~14") == waits,
            "joint sale: the firms that wait were paid for with the rest, and nothing more is owed for them");
        Check(SaleTermRules.GapDays(waits, 200, 230) == 30 && SaleTermRules.Cover(-5000, 30, SaleTermRules.GapDays(waits, 200, 230), 0) == 5000, "joint sale: a loss they make while they wait is the buyer's whole");
    }

    // ---------------------------------------------------------------- a save in the middle

    private static void JointSaleSave()
    {
        // an offer standing, then a sale agreed, for a firm whose table holds two others
        bool tables = true, offers = true;
        int made = 0;
        for (int n = 0; n < 60; n++)
        {
            var r = new Random(700 + n);
            Cap c = JointSaleTable(r);
            if (c == null)
            {
                continue;
            }
            made++;
            var v = new VentureFile();
            v.Caps.Add(c);
            VentureFile saved = VentureStore.Read(VentureStore.Write(v), out _);
            string rights = TermsStore.Write(v);   // what each round was promised has a line of its own
            TermsStore.Apply(rights != null ? new Dictionary<string, string> { { TermsStore.Key, rights } } : new Dictionary<string, string>(), saved);
            Cap again = saved.CapOf(JointPlaces[0]);
            long price = 200000000 + r.Next(800000000), wallet = r.Next(50000000);
            SaleResult was = ExitRules.Settle(c, price, wallet, 300), now = ExitRules.Settle(again, price, wallet, 300);
            tables &= again != null && again.Sites.SequenceEqual(c.Sites) && now.Player == was.Player && now.Paid == was.Paid && now.OthersPaid == was.OthersPaid && now.Gap == was.Gap;
            var file = new ExitFile { Seed = 11, LastDay = 300 };
            FirmExit e = file.Exit(JointPlaces[0], true);
            e.Offers.Add(new ExitOffer { Id = 5, Name = "Pocketloop", Buyer = 1, BuyerId = 9, Price = price, Made = 295, Lapse = 320 });
            FirmExit stands = ExitStore.Read(ExitStore.Write(file), out _).Exit(JointPlaces[0], false);
            ExitRules.Agree(e, e.Offers[0], 301, new TermChoice { Kind = TermKind.Boss });
            FirmExit word = ExitStore.Read(ExitStore.Write(file), out _).Exit(JointPlaces[0], false);
            offers &= stands != null && stands.Agreed == null && stands.Offers.Count == 1 && stands.Offers[0].Price == price && stands.Offers[0].Lapse == 320 && stands.Offers[0].Name == "Pocketloop"
                && word.Agreed != null && word.Agreed.Offer == 5 && word.Agreed.Price == price && word.Agreed.Terms.Kind == TermKind.Boss && ExitRules.Check(word, 320) == ExitRules.AgreedState.Standing;
        }
        Check(made > 30 && tables, "joint sale: saved in the middle of an offer, the joint firm comes back with all its firms and the same part of the price for everybody (" + made + " tables)");
        Check(offers, "joint sale: ...and so do the offer and the player's word on it, to the same last day");

        // a contract with all its firms, and one written by a version that knew of none
        var f = new TermFile { Seed = 321 };
        TermDeal boss = JointBoss(f), alone = HeldBoss(f);
        alone.Place = "Ash~3";
        TermFile back = SaleTermStore.Read(SaleTermStore.Write(f), out _);
        TermDeal got = back.BossOf("Pine~14");
        Check(got != null && got.Id == boss.Id && got.Place == "Elm~1" && got.Sites.SequenceEqual(boss.Sites) && back.BossOf("Oak~2") == got && back.BossOf("Ash~3").Id == alone.Id && SaleTermStore.Write(back) == SaleTermStore.Write(f),
            "joint sale: a contract comes back from the save with every firm it holds");
        var before = new TermFile { Seed = 321 };
        TermDeal old = HeldBoss(before);
        old.Absent = 1;
        string line = SaleTermStore.Write(before), bare = Regex.Replace(line, @"(~d:[^~]*)\|0(?=~|$)", "$1");
        TermFile read = SaleTermStore.Read(bare, out _);
        Check(bare.Length == line.Length - 2 && read.Deals.Count == 1 && read.Deals[0].Sites.Count == 0 && read.Deals[0].Absent == 1 && read.BossOf("Elm~1") == read.Deals[0] && SaleTermStore.Write(read) == line,
            "joint sale: a save from before loads unchanged, its contracts each with the one firm");
    }

    // ---------------------------------------------------------------- one price, shared once

    private static void JointSalePrice()
    {
        bool sums = true, whole = true, parts = true, dollars = true;
        int sales = 0;
        for (int n = 0; n < 400; n++)
        {
            var r = new Random(4100 + n);
            Cap c = JointSaleTable(r, n % 3 == 0);
            if (c == null)
            {
                continue;
            }
            sales++;
            long price = 1000000 + (long)(r.NextDouble() * 3000000000L), wallet = r.Next(3) == 0 ? 0 : r.Next(2000000000), held = r.Next(4) == 0 ? r.Next(400000) : long.MaxValue;
            c.Bridge = r.Next(3) == 0 ? r.Next(40000000) : 0;
            SaleResult s = ExitRules.Settle(c, price, wallet, 300, held);
            // what the others are paid and what the player keeps are the buyer's price, to the cent
            sums &= s.Paid + s.OthersPaid + s.Player == price && s.Paid <= s.Owed && s.OthersPaid <= s.Others && s.Gap == s.Owed - s.Paid;
            // every line of the waterfall is a part of the one pot
            whole &= VentureRules.Waterfall(c.Holders, s.Pot).Sum() == s.Pot && s.Pot + s.Bridge == s.Price + s.Cash + s.Loan;
            // a private sale in the Services app: the same pot in today's dollars, the parts after the loans and the others are the player's
            int dollarsPrice = (int)(price / 100);
            SaleShares shares = PrivateSaleRules.Of(new GainFile(), c, JointPlaces[0], dollarsPrice, 20000, 300, 1250, held, false);
            foreach (int pays in new[] { 0, 4, 8 })
            {
                SaleMoney m = SaleRules.Settle(dollarsPrice, pays, new SaleBreakdown { Value = dollarsPrice, Loans = 12000 }, 2000000000, shares);
                parts &= m.Keep + m.Loans + m.Shares.Owed == dollarsPrice && m.Now + (long)m.Part * m.PartsLeft == dollarsPrice;
            }
            SaleResult again = PrivateSaleRules.Result(c, dollarsPrice, 300, 1250, held);
            dollars &= !shares.Shared || (Math.Abs(shares.Investors - ExitGains.Level(again.Paid, 1250) / 100) <= 1 && Math.Abs(shares.Partners - ExitGains.Level(again.OthersPaid, 1250) / 100) <= 1);
        }
        Check(sales > 200 && sums, "joint sale: the investors, the co-founders, the staff with options and the player are paid the buyer's price between them, to the cent, over " + sales + " joint firms");
        Check(whole, "joint sale: every holder's part is of the one pot, the price with what the joint account holds");
        Check(parts && dollars, "joint sale: sold in the Services app it is the same shares in whole dollars, at once and in parts");

        // the staff of both firms hold options of the one table, and one sale pays them all
        var t = new TalentFile();
        Profile first = BoardOwnerPerson(t, "e1", "Elm~1"), second = BoardOwnerPerson(t, "e2", "Oak~2");
        Cap a = FundedCap(), b = FundedCap();
        a.Place = "Elm~1";
        b.Place = "Oak~2";
        StaffOptions.Give(first, a.Place, VentureRules.Grant(a, 60));
        StaffOptions.Give(second, b.Place, VentureRules.Grant(b, 60));
        MergeFigures merged = CapMerge.Plan(a, b, 600000000, 300000000, default(MergeTerms));
        StaffOptions.Follow(t.People, b.Place, a.Place, merged.Ratio);
        long mine = StaffOptions.Of(first, a.Place), theirs = StaffOptions.Of(second, a.Place);
        SaleResult all = ExitRules.Settle(merged.Joint, 900000000, 0, 300, mine + theirs), firstOnly = ExitRules.Settle(merged.Joint, 900000000, 0, 300, mine);
        Check(merged.Ok && mine > 0 && theirs > 0 && all.Others > firstOnly.Others && firstOnly.Others > 0 && Math.Abs(all.Others - firstOnly.Others - (double)firstOnly.Others * theirs / mine) <= 2,
            "joint sale: the options of the staff of every firm are paid out of it, share for share (" + firstOnly.Others + " and " + (all.Others - firstOnly.Others) + ")");
        // the player's gain: the price less what was paid for both firms and what is sold with them, noted once
        var gains = new GainFile();
        long gain = ExitGains.SaleGain(gains, merged.Joint, a.Place, all.Player, 30000 * 100L, 1000);
        Check(gain <= all.Player && gain >= 0 && ExitGains.SaleGain(gains, merged.Joint, a.Place, all.Player, 60000 * 100L, 1000) <= gain, "joint sale: the things of every firm count as the cost of what was sold");
    }

    // ---------------------------------------------------------------- a firm of the contract moves

    private static void JointSaleMoves()
    {
        var f = new TermFile { Seed = 7 };
        TermDeal d = JointBoss(f);
        var n = new MoveCount();
        MoveRules.More(new MoveExtras { Terms = f }, "Oak~2", "Ash~9", true, false, ref n);
        Check(d.Place == "Elm~1" && d.Sites.SequenceEqual(new[] { "Ash~9", "Pine~14" }) && f.BossOf("Oak~2") == null && f.BossOf("Ash~9") == d && n.Terms == 1, "joint sale: a firm of a contract that moves to another building is held there");
        n = new MoveCount();
        MoveRules.More(new MoveExtras { Terms = f }, "Elm~1", "Pine~14", true, true, ref n);
        Check(d.Place == "Pine~14" && d.Sites.SequenceEqual(new[] { "Ash~9" }) && f.BossOf("Elm~1") == null && f.BossOf("Pine~14") == d && n.Terms == 1 && n.Dropped == 1,
            "joint sale: ...and one that moves over another of the same contract takes its place in it, named once");
        n = new MoveCount();
        MoveRules.More(new MoveExtras { Terms = f }, "Far~1", "Ash~9", true, true, ref n);
        Check(f.BossOf("Ash~9") == null && f.BossOf("Pine~14") == d && d.Live && n.Dropped == 1, "joint sale: a firm of it that another business replaced leaves it, and the contract goes on with the others");
    }

    // ---------------------------------------------------------------- every way to sell it

    private static void JointSaleSources()
    {
        string joint = ModSource(@"Tech\TechDirector.JointSale.cs"), exits = ModSource(@"Tech\TechDirector.Exits.cs"), agreed = ModSource(@"Tech\TechDirector.ExitAgreed.cs"), terms = ModSource(@"Tech\TechDirector.SaleTerms.cs");
        string boards = ModSource(@"Tech\TechDirector.Boards.cs");
        Check(InOrder(MemberText(joint, "internal List<string> SalePlaces(string place)"), "{ place }", "BoardSites(place, places);"), "joint sale: the firms of a sale are the firm itself and every firm of its cap table");
        string accept = MethodText(exits, "internal bool ExitAccept(");
        Check(!accept.Contains("HasSites(") && InOrder(accept, "List<string> places = SalePlaces(place);", "SaleWhy(places, boss, out string at)", "RefuseSale(places, at, why);", "SaleFixtures(places)", "c.Acc.Wound = true;",
                "JointSaleRules.HandOver(places, p => Passed(p, o.Name), left)", "ExitRules.Settle(c, o.Price, Base(VentureGame.Cash), day, held)", "EndCap(c);", "TermsBegin(terms, choice, o, places,", "KeepLeft(left, name, o.Name"),
            "joint sale: an offer taken asks every firm before any money moves, hands every firm over, shares the one price once over the joint table, and keeps what could not go for its buyer");
        Check(Occurs(accept, "ExitRules.Settle(") == 1 && Occurs(accept, "ExitGains.ForSale(") == 1 && Occurs(accept, "StockSold(") == 1, "joint sale: ...with one settling, one gain and one end of the listing");
        Check(MemberText(joint, "private string SaleWhy(").Contains("places.Count > 1 && !StillHere(p) ? ExitBridges.GenericRefusal"), "joint sale: a firm of it whose business is not the player's at this moment stops the sale");
        string day = MethodText(exits, "private void FirmExitsDay(int day)");
        Check(day.Contains("long mrr = JointMonth(place);") && day.Contains("|| !SitesFound(c) ||") && !day.Contains("HasSites(") && exits.Contains("FirmsRules.Steady(firm.File)) + SitesValue(firm.File.Place, true);"),
            "joint sale: buyers bid for a joint firm, at the worth of all its firms and by the takings of them all, on days all of them are found");
        string session = MemberText(exits, "internal bool ExitSession(string place, string name, int which, int choice, out string key, out string[] pairs)");
        Check(InOrder(session, "SalePlaces(place)", "(why == null && places.Count > 1)", "ExitAgree(place, o, terms)", "reallife_exit_all_go", "SaleNames(place)", "reallife_exit_refuse_site", "SiteName(at)"),
            "joint sale: at the desk the player's word is kept until they leave, with every firm named, and a refusal names its firm");
        Check(InOrder(MemberText(agreed, "private bool FinishAgreed(FirmExit e, int day)"), "SalePlaces(e.Place)", "SaleWhy(places, false, out string at)", "SaleWhyWords(places, at, why)", "ExitAccept(e.Place, offer, e.Agreed.Terms)"),
            "joint sale: a sale agreed completes once the player stands in none of the firms");
        // a contract: all the firms, until all have passed
        string hand = MethodText(terms, "private void TermHand(TermDeal d, FirmPlace firm)"), left = MemberText(joint, "internal void KeepLeft(");
        Check(InOrder(hand, "DealPlaces(d)", "DealWhy(d, places, out string at)", "TermRemit(d, firm, day);", "JointSaleRules.HandOver(places, p => Passed(p, d.Buyer), left)", "d.Leave(places[i]);", "if (left.Count > 0)", "d.Handed = true;"),
            "joint sale: the firms of a contract that is over pass together once all of them can, and the deal goes on for one that stays");
        Check(left.Contains("SaleTermRules.Left(_terms, left,") && left.Contains("TellHandWait(") && InOrder(MethodText(terms, "private void TermsDay(int day)"), "DealFirms(d);", "TermWorldOf(d)", "SaleTermRules.Day(", "TermHand(d, firm);"),
            "joint sale: a firm left behind is kept for its buyer, told to the player and tried again on every day");
        Check(MethodText(terms, "private void TermRemit(").Contains("FirmProfitSum(firm, days) + DealProfit(d, days)") && MethodText(terms, "internal TermWorld TermWorldOf(TermDeal d)").Contains("DealFigures(d, firm, out w.Takings, out w.Customers)"),
            "joint sale: the profit settled with the buyer, the target and the reviews are about all the firms of the contract");
        // the offers are for the firms they were made for
        string sites = MemberText(boards, "private bool SitesDay(Cap c, ref FirmPlace firm, int day)");
        Check(Occurs(sites, "OffersBack(c.Place);") == 2 && MemberText(joint, "private void OffersBack(string place)").Contains("reallife_exit_note_buyer_gone") && boards.Contains("ClearOffers(placeS);") && boards.Contains("ClearOffers(placeO);"),
            "joint sale: when a firm joins or leaves the table, the offers made for the others are gone");
        // what the player is asked and shown
        string words = ModSource(@"Tech\Venture\SaleTermText.cs"), kit = ModSource(@"Ui\Tech\TechLive.Exits.cs"), old = ModSource(@"Tech\Venture\TechApp.Exits.cs");
        Check(MemberText(words, "public static string CashBody(").Contains("(all != null ? \" \" + all : string.Empty)") && MemberText(words, "public static string ConfirmBody(").Contains("lines.Insert(0, all);")
              && kit.Contains("SaleTermText.CashBody(_d, firm.File.Name, o, r, all)") && kit.Contains("o, plan, r, _day, all)") && old.Contains("SaleTermText.CashBody(_director, firm.File.Name, o, r, all)") && old.Contains("o, plan, r, day, all)"),
            "joint sale: the question before the sale says that all its firms go and names them, on both interfaces and for every way to be paid");
        Check(ModSource(@"Ui\Tech\TechLive.Venture.cs").Contains("_d.HandWaitWords(contract)") && ModSource(@"Tech\Venture\TechApp.Venture.cs").Contains("_director.HandWaitWords(contract)"),
            "joint sale: the cap page of a firm that only waits to pass promises no pay");
        string review = ModSource(@"Tech\TechDirector.SaleReview.cs");
        Check(InOrder(review, "SaleWhy(places, false, out string at)", "HandRefusal = hand", "HandFirm = places.Count > 1 && hand != null ? SiteName(at) : null"), "joint sale: the lawyer asks every firm and names the one in the way");
    }

    private static void JointSaleTexts()
    {
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            string all = LocaleText(code, "reallife_exit_all_go"), refuse = LocaleText(code, "reallife_exit_refuse_site");
            Check(!string.IsNullOrEmpty(all) && all.Contains("{names}") && all.Length <= 120 && !string.IsNullOrEmpty(refuse) && refuse.Contains("{firm}") && refuse.Contains("{why}") && refuse.Length <= 60,
                "joint sale: the words for all the firms and for the one in the way are there in " + code);
        }
        int longest = 0;
        foreach (string refusal in new[] { "reallife_svc_refuse_inside", "reallife_svc_refuse_vehicle", "reallife_svc_refuse_gift", "reallife_svc_refuse_busy", "reallife_svc_refuse_stock", "reallife_svc_refuse_lot",
            "reallife_svc_refuse_not_business", "reallife_exit_refuse_hand_over", SaleTermRules.WhyBoss })
        {
            longest = Math.Max(longest, (LocaleText("en", refusal) ?? string.Empty).Length);
        }
        int note = LocaleText("en", "reallife_exit_refuse_site").Length - "{firm}{why}".Length + 30 + longest;
        Check(longest > 0 && note <= 240, "joint sale: a refusal that names its firm fits a notice with the longest reason (" + note + ")");
    }
}
