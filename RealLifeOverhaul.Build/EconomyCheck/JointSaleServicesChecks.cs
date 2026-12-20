using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Schemes;
using RealLifeOverhaul.Tech;

// A joint firm sold in the Services app (run with --joint-sale, after JointSaleChecks.cs): its worth is that of all its firms by their own books, the price is shared over them only where
// something belongs to one firm alone and the parts always add up to it, its offers are for the firms they were made for through a save and a load, and no firm of it is left with the player
// unpaid for (Scripts/Economy/Services/SaleRules.Joint.cs, ServicesDirector.Joint.cs, ServicesDirector.Sale.cs). The rules are driven; what only the game can do is read from the sources.
internal static partial class Program
{
    private static void JointSaleServices()
    {
        JointSvcWorth();
        JointSvcParts();
        JointSvcBooks();
        JointSvcFirms();
        JointSvcSave();
        JointSvcWhole();
        JointSvcSources();
        JointSvcPages();
        JointSvcTexts();
    }

    private static SaleBreakdown JointSvcFirm(Random r)
    {
        return SaleRules.Value(new SaleInputs
        {
            AvgProfit7 = r.Next(4) == 0 ? -500f : r.Next(40000), DaysOnRecord = r.Next(15), Sector = r.Next(6), Income = 60 + r.Next(81), Phase = r.Next(3) - 1, Fixtures = r.Next(400000),
            Deposit = r.Next(30000), Investors = r.Next(3) == 0 ? r.Next(90000) : 0, Loans = r.Next(3) == 0 ? r.Next(90000) : 0, Quality = r.Next(2) == 0, Interior = r.Next(101), InteriorWant = r.Next(80),
            Rating = r.Next(101), Skill = r.Next(101), Staff = r.Next(30)
        });
    }

    // ---------------------------------------------------------------- one worth, of every firm

    private static void JointSvcWorth()
    {
        var r = new Random(71);
        bool sums = true, means = true, alone = true;
        for (int n = 0; n < 600; n++)
        {
            var firms = new SaleBreakdown[1 + r.Next(4)];
            for (int i = 0; i < firms.Length; i++)
            {
                firms[i] = JointSvcFirm(r);
            }
            SaleBreakdown all = SaleRules.Together(firms);
            sums &= all.Value == firms.Sum(f => f.Value) && all.Value == all.Goodwill + all.Fixtures && all.Base == firms.Sum(f => f.Base) && all.Fixtures == firms.Sum(f => f.Fixtures)
                && all.Investors == firms.Sum(f => f.Investors) && all.Loans == firms.Sum(f => f.Loans) && all.Deposit == firms.Sum(f => f.Deposit) && all.Net == all.Value - all.Investors - all.Loans;
            foreach (Func<SaleBreakdown, int> line in new Func<SaleBreakdown, int>[] { f => f.TypePct, f => f.DistrictPct, f => f.ClimatePct, f => f.HistoryPct, f => f.QualityPct, f => f.InteriorPts, f => f.RatingPts, f => f.SkillPts })
            {
                means &= all.Base == 0 || (line(all) >= firms.Min(line) && line(all) <= firms.Max(line));
            }
            alone &= firms.Length > 1 || all.Equals(firms[0]);
        }
        Check(sums, "joint sale, Services: the worth is that of all the firms, each line theirs added up, and so are what their investors and lenders are owed and the deposits");
        Check(means, "joint sale, Services: the percentages that explain it lie between the firms' own");
        Check(alone, "joint sale, Services: a business alone is worth what it was");
        var most = new SaleBreakdown { Base = int.MaxValue / 4, Goodwill = int.MaxValue / 4, Fixtures = int.MaxValue / 4, Value = int.MaxValue / 4, Deposit = int.MaxValue / 4, TypePct = 100 };
        SaleBreakdown huge = SaleRules.Together(new[] { most, most, most, most, most });
        Check(huge.Value == int.MaxValue / 4 && huge.Base == int.MaxValue / 4 && huge.Deposit == int.MaxValue / 4 && huge.TypePct == 100 && SaleRules.Together(new SaleBreakdown[0]).Value == 0,
            "joint sale, Services: the largest firms there can be add up to no more than a price can hold");
    }

    // ---------------------------------------------------------------- the parts of one price

    private static void JointSvcParts()
    {
        var r = new Random(72);
        bool adds = true, fair = true;
        for (int n = 0; n < 3000; n++)
        {
            var worths = new int[1 + r.Next(6)];
            for (int i = 0; i < worths.Length; i++)
            {
                worths[i] = r.Next(4) == 0 ? 0 : r.Next(int.MaxValue / 8);
            }
            long total = worths.Sum(w => (long)w);
            int price = r.Next(int.MaxValue / 4);
            int[] parts = SaleRules.Split(price, worths);
            adds &= parts.Length == worths.Length && parts.Sum(p => (long)p) == price && parts.All(p => p >= 0);
            for (int i = 0; i < parts.Length; i++)
            {
                fair &= total == 0 ? parts[i] == (i == 0 ? price : 0) : Math.Abs(parts[i] - (double)price * worths[i] / total) <= 1.01;
            }
        }
        Check(adds, "joint sale, Services: a price shared over the firms adds up to it, to the last dollar");
        Check(fair, "joint sale, Services: ...each by its worth, and it is the first one's where none is worth anything");

        // one promise for each kind and district among the firms, each for its part of the price
        var sold = new List<SoldFirm>
        {
            new SoldFirm { Type = "studio", District = "Midtown", Name = "One", Worth = 300000 }, new SoldFirm { Type = "lab", District = "Midtown", Name = "Two", Worth = 100000 },
            new SoldFirm { Type = "studio", District = "Midtown", Name = "Three", Worth = 100000 }, new SoldFirm { Type = "studio", District = "Uptown", Name = "Four", Worth = 500000 }
        };
        List<SoldFirm> promises = SaleRules.Promises(900001, sold);
        Check(promises.Count == 3 && promises.Sum(p => p.Worth) == 900001 && promises[0].Name == "One" && promises[0].Worth == 360000 && promises[1].Name == "Two" && promises[1].Worth == 90000
              && promises[2].Name == "Four" && promises[2].Worth == 450001, "joint sale, Services: a promise for each kind and district among the firms, and their parts of the price add up to it");
        var s = new ServicesState { Seed = 4 };
        foreach (SoldFirm p in promises)
        {
            SaleRules.Clause(s, p.Type, p.District, p.Name, p.Worth, 90, 100, false);
        }
        int midtown = s.Clauses.Count(c => SaleRules.Breaks(c, "studio", "Midtown", 110)), uptown = s.Clauses.Count(c => SaleRules.Breaks(c, "studio", "Uptown", 110)),
            lab = s.Clauses.Count(c => SaleRules.Breaks(c, "lab", "Uptown", 110)), fines = s.Clauses.Sum(c => SaleRules.ClausePenalty(c.Price));
        Check(s.Clauses.Count == 3 && midtown == 1 && uptown == 1 && lab == 0 && fines <= SaleRules.ClausePenalty(900001) && fines >= SaleRules.ClausePenalty(900001) - 3,
            "joint sale, Services: one business opened against a promise breaks one of them, and all of them broken cost what the one promise of a single sale costs (" + fines + ")");
        List<SoldFirm> one = SaleRules.Promises(80000, new List<SoldFirm> { new SoldFirm { Type = "shop", District = "Midtown", Name = "Shop" } });
        Check(one.Count == 1 && one[0].Worth == 80000 && one[0].Name == "Shop" && SaleRules.Promises(80000, new List<SoldFirm>()).Count == 0, "joint sale, Services: a business alone makes its one promise for its whole price, as before");
    }

    // ---------------------------------------------------------------- books that were dressed

    private static void JointSvcBooks()
    {
        var r = new Random(73);
        bool same = true, between = true, plain = true, trail = true;
        for (int n = 0; n < 1500; n++)
        {
            var worths = new int[1 + r.Next(4)];
            var lifts = new int[worths.Length];
            for (int i = 0; i < worths.Length; i++)
            {
                worths[i] = r.Next(8) == 0 ? 0 : 1000 + r.Next(40000000);
                lifts[i] = r.Next(2) == 0 ? 0 : 1 + r.Next(SchemeCatalogue.LiftMost);
            }
            int lift = SaleRules.Lift(worths, lifts);
            int[] counted = Enumerable.Range(0, worths.Length).Where(i => worths[i] > 0).ToArray();
            bool dressed = counted.Any(i => lifts[i] > 0);
            plain &= dressed ? lift > 0 : lift == 0;
            between &= counted.Length == 0 || (lift >= counted.Min(i => lifts[i]) && lift <= counted.Max(i => lifts[i]));
            same &= worths.Length > 1 || worths[0] == 0 || lift == lifts[0];
            int price = (int)(worths.Sum(w => (long)w) * (60 + r.Next(61)) / 100);
            int[] parts = SaleRules.Split(price, worths);
            long each = Enumerable.Range(0, worths.Length).Sum(i => SchemeRules.Over(parts[i], lifts[i]));
            trail &= Math.Abs(SchemeRules.Over(price, lift) - each) <= price / 1000 + worths.Length;
        }
        Check(same && between, "joint sale, Services: the one lift of several firms' books lies between theirs, and is the business's own for one alone");
        Check(plain, "joint sale, Services: it is nothing only when no firm's books were dressed, so a buyer always looks when one was");
        Check(trail, "joint sale, Services: as much of the price goes on the trail as the firms sold one by one would put there");
    }

    // ---------------------------------------------------------------- the firms a price was made for

    private static void JointSvcFirms()
    {
        var r = new Random(74);
        var marks = new Dictionary<int, string>();
        bool order = true, apart = true, positive = true;
        for (int n = 0; n < 3000; n++)
        {
            string[] places = Enumerable.Range(0, 2 + r.Next(5)).Select(i => "Street%20" + (char)('A' + r.Next(26)) + "~" + (1 + r.Next(200))).Distinct().ToArray();
            if (places.Length < 2)
            {
                continue;
            }
            int mark = SaleRules.Firms(places);
            string key = string.Join(",", places.OrderBy(p => p, StringComparer.Ordinal));
            order &= SaleRules.Firms(places.Reverse().ToArray()) == mark;
            positive &= mark > 0;
            apart &= !marks.TryGetValue(mark, out string other) || other == key;
            marks[mark] = key;
        }
        int whole = SaleRules.Firms(JointPlaces);
        Check(order && positive && apart && SaleRules.Firms(new[] { "Elm~1" }) == 0 && whole != SaleRules.Firms(JointPlaces.Take(2).ToArray()) && whole != SaleRules.Firms(new[] { "Elm~1", "Oak~2", "Pine~15" }),
            "joint sale, Services: a listing is marked with the firms its price was made for, whatever their order, and another mark is another set of firms (" + marks.Count + " sets)");

        // one of the firms leaves the table, joins it or moves: what was offered for the others goes, and nothing else does
        var s = new ServicesState { Seed = 9, NextId = 4 };
        SaleListing main = SaleRules.List(s, JointPlaces[0], "Brightwork", 900000, 2, 100, 0, whole), shop = SaleRules.List(s, "Shop~7", "Corner Shop", 80000, 2, 100);
        s.SaleOffers.Add(new SaleOffer { Id = 1, Place = JointPlaces[0], Price = 850000, Deadline = 120 });
        s.SaleOffers.Add(new SaleOffer { Id = 2, Place = "Shop~7", Price = 75000, Deadline = 120 });
        s.SaleOffers.Add(new SaleOffer { Id = 3, Place = JointPlaces[0], Price = 870000, Deadline = 120 });
        var gone = new List<SaleOffer> { new SaleOffer { Id = 99 } };
        Check(main.Firms == whole && shop.Firms == 0 && !SaleRules.OtherFirms(s, main, whole, gone) && !SaleRules.OtherFirms(s, shop, 0, gone) && s.SaleOffers.Count == 3 && gone.Count == 0,
            "joint sale, Services: while the firms are the ones the price was made for, every offer stands");
        int fewer = SaleRules.Firms(JointPlaces.Take(2).ToArray());
        Check(SaleRules.OtherFirms(s, main, fewer, gone) && gone.Select(o => o.Id).SequenceEqual(new[] { 1, 3 }) && s.SaleOffers.Select(o => o.Id).SequenceEqual(new[] { 2 }) && main.Firms == fewer
              && s.Listings.Count == 2 && !SaleRules.OtherFirms(s, main, fewer, gone) && gone.Count == 0,
            "joint sale, Services: once they are others, the offers made for those are gone, once, with no other listing's");
        s.SaleOffers.Add(new SaleOffer { Id = 5, Place = JointPlaces[0], Price = 400000, Deadline = 120 });
        Check(SaleRules.OtherFirms(s, main, 0, gone) && gone.Count == 1 && SaleRules.OtherFirms(s, shop, whole, gone) && gone.Count == 1 && s.SaleOffers.Count == 0,
            "joint sale, Services: ...also when the firm is alone again, and when a business on the market alone becomes a joint one: no offer for one firm ever buys two");
        Check(SaleRules.List(s, JointPlaces[0], "Brightwork", 900000, 3, 110, 0, whole) == main && main.Firms == whole, "joint sale, Services: a price set anew is made for the firms of that moment");
    }

    // ---------------------------------------------------------------- a save and a load in the middle of an offer

    private static void JointSvcSave()
    {
        int mark = SaleRules.Firms(JointPlaces);
        var s = new ServicesState { Seed = 21, NextId = 1 };
        SaleListing main = SaleRules.List(s, JointPlaces[0], "Brightwork", 900000, 2, 100, 40, mark);
        var bidders = new List<SaleBidder> { new SaleBidder { Kind = (int)BuyerKind.Investor, Id = "inv", Name = "Inv", Purse = 0, Count = 0 } };
        SaleOffer offer = null;
        for (int day = 101; day <= 140 && offer == null; day++)
        {
            offer = SaleRules.OfferDue(main, day) ? SaleRules.Offer(s, main, day, bidders) : null;
        }
        string line = ServicesStore.Write(s);
        ServicesState back = ServicesStore.Read(line, out _);
        SaleListing l = back.Listing(JointPlaces[0]);
        SaleOffer o = offer != null ? back.SaleOffer(offer.Id) : null;
        var gone = new List<SaleOffer>();
        Check(offer != null && l != null && l.Firms == mark && l.Value == 900000 && o != null && o.Price == offer.Price && o.Deadline == offer.Deadline && ServicesStore.Write(back) == line
              && !SaleRules.OtherFirms(back, l, SaleRules.Firms(new[] { JointPlaces[0], JointPlaces[2], JointPlaces[1] }), gone) && back.SaleOffers.Count == 1,
            "joint sale, Services: saved in the middle of an offer, the listing and the offer come back for the same firms, and the offer stands");
        Check(SaleRules.OtherFirms(back, l, 0, gone) && gone.Count == 1 && back.SaleOffers.Count == 0, "joint sale, Services: ...and an offer for all the firms does not stand for one of them after the load");
        // a save from before knew no such mark
        var older = new ServicesState { Seed = 21, NextId = 3 };
        SaleRules.List(older, "Shop~7", "Corner Shop", 80000, 2, 100, 25);
        older.SaleOffers.Add(new SaleOffer { Id = 2, Place = "Shop~7", Price = 75000, Ceiling = 78000, Deadline = 120, Lift = 25 });
        string now = ServicesStore.Write(older), then = SchemeWithoutLastColumn(now, "l");
        ServicesState read = ServicesStore.Read(then, out _);
        Check(then.Length == now.Length - 2 && read.Listings.Count == 1 && read.Listings[0].Firms == 0 && read.Listings[0].Lift == 25 && read.Listings[0].Asking == older.Listings[0].Asking
              && !SaleRules.OtherFirms(read, read.Listings[0], SaleRules.Firms(new[] { "Shop~7" }), gone) && read.SaleOffers.Count == 1 && ServicesStore.Write(read) == now,
            "joint sale, Services: a save from before loads unchanged, its listings for one business each and their offers standing");
    }

    // ---------------------------------------------------------------- a joint firm nobody else has shares of

    private static void JointSvcWhole()
    {
        Cap c = VentureRules.NewCap(JointPlaces[0]);
        bool before = PrivateSaleRules.Of(new GainFile(), c, JointPlaces[0], 500000, 20000, 40, 1000, long.MaxValue, false).Shared;
        c.Sites.Add(JointPlaces[1]);
        c.SiteDays.Add(30);
        SaleShares shares = PrivateSaleRules.Of(new GainFile(), c, JointPlaces[0], 500000, 20000, 40, 1000, long.MaxValue, false);
        SaleMoney m = SaleRules.Settle(500000, 0, new SaleBreakdown { Value = 500000, Fixtures = 20000 }, 0, shares);
        Check(!ExitRules.Shared(c) && !before && shares.Shared && shares.Owed == 0 && m.Keep == 500000 && m.Short == 0 && Math.Abs(shares.Gain - 480000) <= 1 && m.Gain == shares.Gain && m.GainHere == 0,
            "joint sale, Services: a joint firm that is the player's whole is settled over its cap table too, which ends with it: the whole price is theirs and its gain is noted once (" + shares.Gain + ")");
        string priv = ModSource(@"Tech\TechDirector.PrivateSale.cs");
        Check(!PrivateSaleRules.Settled(null) && !PrivateSaleRules.Settled(VentureRules.NewCap(JointPlaces[0])) && PrivateSaleRules.Settled(c) && PrivateSaleRules.Settled(JointSaleTable(new Random(5), false))
              && !PrivateSaleRules.Of(new GainFile(), null, "Shop~7", 500000, 20000, 40, 1000, 0, false).Shared
              && MemberText(priv, "internal void PrivateHold(").Contains("c.Acc.Open && PrivateSaleRules.Settled(c)"),
            "joint sale, Services: ...and the wallet's floor is lifted for the same firms the sale settles; a business with no cap table is none of them");
    }

    // ---------------------------------------------------------------- the sale itself

    private static void JointSvcSources()
    {
        string sale = EconomySource(@"Services\ServicesDirector.Sale.cs"), joint = EconomySource(@"Services\ServicesDirector.Joint.cs"), main = EconomySource(@"Services\ServicesDirector.cs");
        string wires = ModSource(@"Wiring\Wiring.ExitLinks.cs"), priv = ModSource(@"Tech\TechDirector.PrivateSale.cs"), game = EconomySource(@"Services\ServicesGame.Sale.cs");
        string sell = MemberText(sale, "private void Sell(string place"), ask = MemberText(sale, "private void Ask(string place"), may = MemberText(sale, "private bool MaySell("),
            rest = MemberText(joint, "private static int CompleteRest(");
        Check(InOrder(MemberText(joint, "private static List<string> SalePlaces(string place)"), "{ place }", "ServicesBridges.Sites?.Invoke(place, places);") && !MemberText(joint, "private static List<string> SalePlaces(string place)").Contains("catch")
              && wires.Contains("TechDirector.Instance?.BoardSites(place, into);"), "joint sale, Services: the firms of a sale are the business and every firm of its cap table, and a fault in asking is never taken for a firm alone");
        Check(InOrder(may, "HeldWhy(reg)", "List<string> places = SalePlaces(reg);", "InTheWay(places, out string at)", "RefuseSale(places, at, way);", "SaleBreakdown b = SaleValue(reg);", "m = Money(reg, price, parts, b, true);")
              && InOrder(MemberText(joint, "private static string InTheWay("), "for (int i = 0; i < places.Count; i++)", "ServicesGame.Blocked(ServicesGame.Find(places[i]))", "at = places[i];"),
            "joint sale, Services: every firm is asked what is in the way before anything moves, and the refusal is about the one it stops");
        Check(InOrder(sell, "MaySell(reg, price, parts, out SaleMoney m)", "SaleRules.Firms(places) != asked", "SaleFirms(places)", "HoldShares(place, true);", "Pay(m.Now", "!InvestorsPaid(firms)", "LoansPaid(firms)",
                "ServicesGame.Complete(reg, keepsStaff, rival", "CompleteRest(firms, keepsStaff, rival, left, ref log)", "ServicesBridges.SharesSettle(place, name", "ServicesBridges.SitesLeft?.Invoke(left, name, buyerName, price);",
                "SaleRules.Due(", "Promise(firms, price, clauseDays, day)", "SaleRules.Record(", "PlainBooks(place, places);", "SoldAway(firms[i]);", "SoldCheck(firms[i]);"),
            "joint sale, Services: the sale ends every firm, then shares the one price, keeps for the buyer what could not go, and makes its promises");
        Check(Occurs(sell, "Pay(m.Now") == 1 && Occurs(sell, "SharesSettle(place") == 1 && Occurs(sell, "SaleRules.Due(") == 1 && Occurs(sell, "SaleRules.Record(") == 1 && Occurs(sell, "ServicesBridges.Sold?.Invoke(") == 1
              && Occurs(sell, "SoldBooks?.Invoke(") == 1, "joint sale, Services: ...with the price paid, shared, noted and told once");
        Check(InOrder(rest, "for (int i = 1; i < firms.Count; i++)", "try", "ServicesGame.Complete(f.Reg, keepsStaff, rival", "catch (Exception e)", "if (ServicesGame.IsSellable(f.Reg))", "left.Add(f.Place);"),
            "joint sale, Services: a firm the game would not end stops none of the others, and is never left with the player as if unsold");
        Check(InOrder(wires, "ServicesBridges.SitesLeft = SitesLeft;", "TechDirector.Instance?.PrivateLeft(left, name, buyer, price);") && MemberText(priv, "internal void PrivateLeft(").Contains("KeepLeft(left, name, buyer, 0, 1, Base("),
            "joint sale, Services: ...it is held for the buyer and handed over as soon as it can be, as on the Exits page");
        Check(InOrder(MemberText(game, "public static SaleAfter Complete("), "Kept.Clear();", "Kept.Add(e.id);"), "joint sale, Services: the staff one firm keeps for the buyer are never counted with the next one's");
        Check(InOrder(ask, "SaleNames(reg)", "SaleRules.Firms(places)", "ServicesGame.StaffAt(ServicesGame.Find(places[i]))", "\"reallife_exit_all_go\", \"names\", all", "reallife_svc_confirm_clause", "reallife_svc_clause_firms", "rival, lift, firms)"),
            "joint sale, Services: the question says that all its firms go and names them, counts the staff of every one, and the sale is for the firms it named");
        // an offer is for the firms it was made for, whenever it is answered
        Check(InOrder(MemberText(sale, "public void Accept(int offerId)"), "!ForThese(o)", "RivalStill(", "SeesThrough(", "Ask(o.Place") && InOrder(MemberText(sale, "public void Counter(int offerId)"), "OtherFirms(l)", "SaleRules.Counter(")
              && MemberText(sale, "private bool ForThese(SaleOffer o)").Contains("these = l == null || !OtherFirms(l);"), "joint sale, Services: an offer made for other firms is gone before it can be taken or countered");
        Check(InOrder(MemberText(sale, "private void SaleDay(int day)"), "HeldWhy(reg) != null", "OtherFirms(l);", "SaleRules.Expired(l, day)", "AllHere(l.Place)", "MakeOffer(l, day);")
              && InOrder(MemberText(sale, "public void List(string place, int step)"), "OtherFirms(had);", "SaleValue(reg)", "SaleRules.List(", "SaleLift(place), SaleRules.Firms(SalePlaces(place))")
              && MemberText(sale, "private SaleOffer MakeOffer(").Contains("Priced(l);") && MemberText(joint, "private void Priced(SaleListing l)").Contains("SaleValue(ServicesGame.Find(l.Place)).Value")
              && MemberText(sale, "public void QuickSale(string place)").Contains("SaleRules.Quick(ServicesGame.IsSellable(reg) ? SaleValue(reg).Value : 0), lift = SaleLift(place)"),
            "joint sale, Services: listed, offered for and sold at once, it is priced with all its firms, and nobody bids while one of them is not found");
        string held = MemberText(main, "private static string HeldWhy(");
        Check(held.Contains("ServicesBridges.Merged(place) ? \"reallife_board_why_site_desk\" : null;") && !(main + sale + joint).Contains("reallife_svc_refuse_sites"),
            "joint sale, Services: a firm that merged into another is never sold by itself, and the one it merged into is sold with it");
        string tests = EconomySource(@"Services\ServicesDirector.Tests.cs");
        Check(InOrder(MemberText(tests, "private BuildingRegistration BestBusiness("), "HeldWhy(_regs[i]) != null", "SaleValue(_regs[i])") && Occurs(tests + EconomySource(@"Services\ServicesDirector.Rivals.cs"), "TestListing(reg, b.Value);") == 2,
            "joint sale, Services: the tests in the options offer for the same firms, and never for one that is not the player's to sell");
    }

    private static void JointSvcPages()
    {
        string kit = ModSource(@"Ui\Services\ServicesLive.Sell.cs"), old = EconomySource(@"Services\ServicesApp.Sale.cs"), joint = EconomySource(@"Services\ServicesDirector.Joint.cs"), company = EconomySource(@"Company\CompanyGame.Kit.cs");
        Check(kit.Contains("_d.SaleValue(reg)") && !kit.Contains("_d.Value(reg)") && Occurs(old, "_director.SaleValue(reg)") == 2 && kit.Contains("ServicesDirector.SaleProfit(reg)"),
            "joint sale, Services: both pages show the worth of everything the sale sells");
        Check(Occurs(kit, "AllGo(reg)") == 2 && Occurs(old, "AllGo(box, reg);") == 2 && Occurs(kit, "\"reallife_svc_clause_firms\"") == 1 && Occurs(old, "\"reallife_svc_clause_firms\"") == 1,
            "joint sale, Services: both pages name all its firms, with its worth and with every offer, and say what a promise covers");
        string refusal = MemberText(joint, "public static bool SaleRefusal(");
        Check(InOrder(refusal, "HeldWhy(reg)", "InTheWay(places, out string at)", "reallife_exit_refuse_site") && kit.Contains("ServicesDirector.SaleRefusal(reg, out string why) ? null : why;")
              && company.Contains("return ServicesDirector.CanSellPlace(place, out why) || why != null;"), "joint sale, Services: the page and the Company app say which firm is in the way before anything is pressed");
        string buildings = MemberText(joint, "public static void Buildings(");
        Check(buildings.Contains("at.BuildingOwnedByPlayer") && kit.Contains("ServicesDirector.Buildings(reg, b.Deposit, buildings);") && !kit.Contains("reg.RentedByPlayer"),
            "joint sale, Services: the page says of each building whether the lease ends or it stays the player's, by who owns it");
    }

    private static void JointSvcTexts()
    {
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            string clause = LocaleText(code, "reallife_svc_clause_firms"), sold = LocaleText(code, "reallife_svc_note_sold_firms"), boards = LocaleText(code, "reallife_guide_economy_boards"), guide = LocaleText(code, "reallife_guide_economy_sale");
            string tab = "<b>" + LocaleText(code, "reallife_svc_tab_sale") + "</b>", app = "<b>" + LocaleText(code, "reallife_svc_app") + "</b>";
            Check(!string.IsNullOrEmpty(clause) && clause.Length <= 120 && !string.IsNullOrEmpty(sold) && sold.Contains("{business}") && sold.Contains("{buyer}") && sold.Contains("{amount}") && sold.Contains("{deposit}")
                  && sold.Length + 60 <= 240, "joint sale, Services: the words for a promise and for a sale of several firms are there in " + code + ", and the notice fits with its names");
            string line = boards.Split('\n').FirstOrDefault(l => l.Contains(tab) && l.Contains(app));
            Check(line != null && guide.Split('\n').Length == LocaleText("en", "reallife_guide_economy_sale").Split('\n').Length && boards.Split('\n').Length == LocaleText("en", "reallife_guide_economy_boards").Split('\n').Length,
                "joint sale, Services: the Guide says in " + code + " how a joint firm is sold, and where");
        }
    }
}
