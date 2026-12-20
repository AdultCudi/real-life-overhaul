using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Tech;

// A tech firm sold privately in the Services app is shared with the other holders of its cap table by the exits' own sums (Scripts/Tech/Venture/PrivateSaleRules.cs,
// Scripts/Tech/TechDirector.PrivateSale.cs, Scripts/Economy/Services/SaleRules.cs). Once the player had the whole price and the others nothing. The rules are driven directly, with the
// expected sums worked out by hand; the game's side is read from the sources.
internal static partial class Program
{
    private static void SaleHoldersChecks()
    {
        HoldersPartners();
        HoldersRound();
        HoldersParts();
        HoldersWhole();
        HoldersTax();
        HoldersExits();
        HoldersSweep();
        HoldersSave();
        HoldersSources();
        HoldersTexts();
    }

    private const string HoldersPlace = "Main~1";

    private static Cap HoldersFounders(int splitMille)
    {
        return FoundRules.Incorporate(HoldersPlace, new List<CoFounder> { new CoFounder { No = 1 } }, splitMille, 5);
    }

    private static SaleShares HoldersOf(Cap c, int price, int fixtures = 0, int level = 1000, GainFile gains = null, long held = long.MaxValue)
    {
        return PrivateSaleRules.Of(gains ?? new GainFile(), c, HoldersPlace, price, fixtures, 40, level, held, false);
    }

    private static void HoldersPartners()
    {
        // a co-founder with a quarter and no money ever raised: a quarter of 100,000, and the gain is 75,000 less three quarters of 20,000 of things
        var b = new SaleBreakdown { Fixtures = 20000, Value = 100000 };
        Cap co = HoldersFounders(250);
        SaleShares s = HoldersOf(co, 100000, 20000);
        SaleMoney m = SaleRules.Settle(100000, 0, b, 0, s);
        Check(s.Shared && s.Investors == 0 && s.Partners == 25000 && m.Left == 75000 && m.Keep == 75000 && m.Short == 0 && m.Gain == 60000,
            "sale holders: a co-founder with a quarter of the firm has a quarter of the price, and the player keeps and is taxed on three quarters (" + s.Partners + ", " + m.Keep + ", " + m.Gain + ")");
        // staff options of a tenth
        Cap pool = VentureRules.NewCap(HoldersPlace);
        VentureRules.Grant(pool, 100);
        SaleShares o = HoldersOf(pool, 100000);
        Check(o.Shared && Math.Abs(o.Partners - 10000) <= 1 && o.Investors == 0 && SaleRules.Settle(100000, 0, b, 0, o).Keep == 100000 - o.Partners,
            "sale holders: staff with options on a tenth of the firm have a tenth of the price (" + o.Partners + ")");
        // half of those options went with people who left, or were never handed out: nobody holds them, and their part stays with the player; a co-founder's never depends on it
        long poolShares = pool.Total - ExitRules.PlayerShares(pool);
        SaleShares half = HoldersOf(pool, 100000, 0, 1000, null, poolShares / 2), nobody = HoldersOf(pool, 100000, 0, 1000, null, 0);
        Check(Math.Abs(half.Partners - 5000) <= 1 && nobody.Partners == 0 && HoldersOf(co, 100000, 0, 1000, null, 0).Partners == 25000,
            "sale holders: only the options somebody holds are paid (" + half.Partners + " for half of them, " + nobody.Partners + " for none)");
        // the same firm at today's prices a third higher: the same share of the dollars paid
        SaleShares late = HoldersOf(co, 133400, 0, 1334);
        Check(Math.Abs(late.Partners - 33350) <= 1, "sale holders: the price is today's dollars and so is the part of it the others get (" + late.Partners + ")");
    }

    private static void HoldersRound()
    {
        // a round of the firm account's checks: the pot is the price and what the account holds; the venture firm takes its money back or its share, whichever is more
        Cap c = FundedCap();
        long total = c.Total, theirs = 0, back = 0;
        foreach (Holder h in c.Holders)
        {
            theirs += h.Kind == (int)HolderKind.Vc ? h.Shares : 0;
            back += h.Kind == (int)HolderKind.Vc ? h.Preference : 0;
        }
        int raise = (int)(Raise / 100);
        SaleShares low = HoldersOf(c, 50000), high = HoldersOf(c, raise * 40);
        long pot = raise * 41L, part = (long)((double)pot * theirs / total);
        Check(theirs > 0 && back == Raise && low.Investors == raise && low.Partners == 0, "sale holders: a small price pays the venture firm its money back first (" + low.Investors + " of " + raise + ")");
        Check(part > raise && Math.Abs(high.Investors - part) <= 2, "sale holders: a large price pays the venture firm its share of the pot (" + high.Investors + ", " + part + ")");
        // the money it put in is in the wallet: a small sale takes it from there, and is refused without it
        var b = new SaleBreakdown { Value = 50000 };
        SaleMoney broke = SaleRules.Settle(50000, 0, b, 0, low), held = SaleRules.Settle(50000, 0, b, raise, low);
        Check(broke.Short == raise - 50000 && held.Short == 0 && held.Keep == 50000 - raise && held.Keep < 0,
            "sale holders: what the price does not cover comes from the cash, and without it the sale is refused before the question");
        // a listed firm's public is paid with the investors, and none of the price is the player's listed company's
        c.Holders.Add(new Holder { Kind = (int)HolderKind.Public, Shares = total / 4 });
        SaleShares pub = PrivateSaleRules.Of(new GainFile(), c, HoldersPlace, raise * 40, 0, 40, 1000, long.MaxValue, true);
        SaleMoney sold = SaleRules.Settle(raise * 40, 0, b, 0, pub);
        Check(pub.Listed && pub.Investors > high.Investors && sold.CompanyPart == 0 && SaleRules.Settle(raise * 40, 0, b, 0, high).CompanyPart == raise * 40 - high.Owed,
            "sale holders: the public of a firm listed by itself is paid too, and the player's listed company is told only of the part that is its own");
        Cap bridge = VentureRules.NewCap(HoldersPlace);
        bridge.Bridge = 1000000;
        Check(ExitRules.Shared(bridge) && HoldersOf(bridge, 50000).Investors == 10000, "sale holders: a bridge loan still out is paid back of the price");
    }

    private static void HoldersParts()
    {
        var b = new SaleBreakdown { Value = 100000, Loans = 5000 };
        SaleShares s = HoldersOf(HoldersFounders(250), 100000);
        SaleMoney thin = SaleRules.Settle(100000, 4, b, 0, s), covered = SaleRules.Settle(100000, 4, b, 5000, s), plain = SaleRules.Settle(100000, 4, b, 5000);
        Check(thin.Now == 25000 && thin.Short == 5000 && covered.Short == 0 && covered.Left == -5000, "sale holders: in parts, the others are paid whole on the day: the first part and the cash must cover it");
        Check(covered.Now == plain.Now && covered.Part == plain.Part && covered.PartsLeft == plain.PartsLeft && covered.Keep == 70000,
            "sale holders: the parts the buyer pays are the same, and the player keeps the price less the loan and the co-founder's quarter");
        var state = new ServicesState();
        SaleDue due = SaleRules.Due(state, "Firm", 1, covered, 40);
        int got = covered.Now - covered.Shares.Owed - covered.Loans;
        for (int day = 41; due.Left > 0 && day < 400; day++)
        {
            got += SaleRules.TakeDue(due, day);
        }
        Check(got == covered.Keep, "sale holders: the day's money and every part after it come to what the page said the player keeps (" + got + ")");
    }

    private static void HoldersWhole()
    {
        int bad = 0;
        Cap own = VentureRules.NewCap(HoldersPlace);
        for (int price = 0; price < 3000000; price += 99991)
        {
            for (int parts = 0; parts <= 4; parts++)
            {
                var b = new SaleBreakdown { Fixtures = 20000, Investors = price % 7 * 900, Loans = price % 5 * 1100, Value = price };
                SaleMoney was = SaleRules.Settle(price, parts, b, 5000), none = SaleRules.Settle(price, parts, b, 5000, HoldersOf(null, price, 20000)),
                    mine = SaleRules.Settle(price, parts, b, 5000, HoldersOf(own, price, 20000, 1234));
                foreach (SaleMoney n in new[] { none, mine })
                {
                    bad += n.Now == was.Now && n.Part == was.Part && n.PartsLeft == was.PartsLeft && n.Left == was.Left && n.Short == was.Short && n.Gain == was.Gain && n.GainHere == was.Gain
                        && n.Investors == was.Investors && n.Loans == was.Loans && n.CompanyPart == Math.Max(0, price) && !n.Shares.Shared && n.Shares.Owed == 0 && n.Keep == price - b.Investors - b.Loans ? 0 : 1;
                }
                bad += was.Gain == Math.Max(0, price - 20000) && was.Left == was.Now - b.Investors - b.Loans ? 0 : 1;
            }
        }
        Check(bad == 0, "sale holders: a business that is no tech firm, or a firm the player owns whole, sells to the dollar as it did, at once and in parts (" + bad + " differ)");
    }

    private static void HoldersTax()
    {
        // what the page says the gain is, what the exits' file notes, and nothing beside it in the Services app's own record: once, not twice
        Cap c = HoldersFounders(250);
        foreach (Holder h in c.Holders)
        {
            h.Invested = h.Kind == (int)HolderKind.Player ? 1000000 : 0;
        }
        var gains = new GainFile();
        gains.BasisOf(HoldersPlace, true).Bought = 200000;
        SaleShares s = HoldersOf(c, 100000, 20000, 1000, gains);
        Check(s.Gain == 75000 - 15000 - 10000 - 2000 && gains.Lines.Count == 0 && gains.Basis.Count == 1, "sale holders: the gain is the player's part less what their shares cost, and asking writes nothing (" + s.Gain + ")");
        SaleResult r = PrivateSaleRules.Result(c, 100000, 40, 1000, s.Held);
        long noted = ExitGains.ForSale(gains, c, HoldersPlace, "Firm", r.Player, 2000000, 40, 1000);
        var state = new ServicesState();
        SaleMoney m = SaleRules.Settle(100000, 0, new SaleBreakdown { Fixtures = 20000 }, 0, s);
        SaleRules.Record(state, "Firm", 100000, m.GainHere, 40);
        Check(noted / 100 == s.Gain && ExitGains.Between(gains, 40, 40) + SaleRules.Gains(state, 40, 40) == s.Gain && gains.Basis.Count == 0,
            "sale holders: the return counts that gain once, and the stake's cost goes with the firm");
    }

    private static void HoldersExits()
    {
        // the same price by an offer on the Exits page and by a private sale: the same people get the same
        Cap c = FundedCap();
        c.Holders.Add(new Holder { Kind = (int)HolderKind.Founders, Who = 1, Shares = c.Total / 5 });
        VentureRules.Grant(c, 100);
        SaleResult exit = ExitRules.Settle(c, Raise * 30, Raise, 40);
        SaleShares priv = HoldersOf(c, (int)(Raise * 30 / 100));
        Check(exit.Owed > 0 && exit.Others > 0 && Math.Abs(exit.Paid / 100 - priv.Investors) <= 1 && Math.Abs(exit.OthersPaid / 100 - priv.Partners) <= 1
              && exit.Player == exit.Price - exit.Paid - exit.OthersPaid,
            "sale holders: an accepted offer and a private sale at one price pay the investors, the co-founders and the staff with options the same");
        // short of money: the investors come first, and what the co-founder misses is nobody's claim
        SaleResult thin = ExitRules.Settle(c, Raise / 2, 0, 40);
        Check(thin.Gap > 0 && thin.OthersPaid == 0 && thin.Gap == thin.Owed - thin.Paid && thin.Player == 0, "sale holders: where the money does not reach, the investors are paid before the co-founders");
    }

    private static void HoldersSweep()
    {
        int bad = 0;
        for (int n = 0; n < 600; n++)
        {
            Cap c = n % 3 == 0 ? HoldersFounders(50 + n % 400) : FundedCap();
            if (n % 2 == 0)
            {
                VentureRules.Grant(c, 20 + n % 130);
            }
            int price = n * 7919 % 900000, level = 900 + n % 1400, fixtures = n * 31 % 50000;
            SaleShares s = HoldersOf(c, price, fixtures, level);
            SaleMoney m = SaleRules.Settle(price, n % 5, new SaleBreakdown { Fixtures = fixtures, Value = price }, n * 101, s);
            bad += s.Shared && s.Investors >= 0 && s.Partners >= 0 && m.Keep + s.Owed == price && s.Gain >= 0 && s.Gain <= Math.Max(0, m.Keep) + 1 && m.GainHere == 0
                && m.Short == Math.Max(0, s.Owed - m.Now - n * 101) && !(n % 3 == 0 && s.Owed > price + 1) ? 0 : 1;
        }
        Check(bad == 0, "sale holders: at any price, price level and cap table the parts make the price, and the gain is never over what the player keeps (" + bad + " of 600 do not)");
    }

    private static void HoldersSave()
    {
        // a save with a price still paid in parts and a sale recorded, from before: the line reads, writes and pays as it did
        var state = new ServicesState { Seed = 3 };
        SaleMoney was = SaleRules.Settle(65610, 4, new SaleBreakdown { Fixtures = 1000 }, 0);
        SaleRules.Due(state, "Firm", 2, was, 30);
        SaleRules.Record(state, "Firm", 65610, was.Gain, 30);
        string line = ServicesStore.Write(state);
        ServicesState back = ServicesStore.Read(line, out _);
        Check(back != null && back.Dues.Count == 1 && back.Dues[0].Part == was.Part && back.Dues[0].Left == 3 && SaleRules.Gains(back, 30, 30) == was.Gain && ServicesStore.Write(back) == line,
            "sale holders: a price still due and a gain recorded load and are written again unchanged, with nothing new in the line");
        string store = EconomySource(@"Services\ServicesStore.cs"), day = MemberText(EconomySource(@"Services\ServicesDirector.Sale.cs"), "private void SaleDay(int day)");
        Check(!store.Contains("Shares") && !day.Contains("Shares"), "sale holders: the parts still to come are the player's as they were agreed; nobody is paid out of them a second time");
    }

    private static void HoldersSources()
    {
        string sale = EconomySource(@"Services\ServicesDirector.Sale.cs"), services = EconomySource(@"Services\ServicesDirector.cs"), old = EconomySource(@"Services\ServicesApp.Sale.cs"),
            kit = ModSource(@"Ui\Services\ServicesLive.Sell.cs"), wires = ModSource(@"Wiring\Wiring.ExitLinks.cs"), priv = ModSource(@"Tech\TechDirector.PrivateSale.cs"),
            exits = ModSource(@"Tech\TechDirector.Exits.cs"), bridges = EconomySource(@"Services\ServicesGame.cs"), all = EconomySource(@"Services\ServicesDirector.Joint.cs");
        string sell = MemberText(sale, "private void Sell(string place"), may = MemberText(sale, "private bool MaySell("), ask = MemberText(sale, "private void Ask(string place");
        Check(may.Contains("m = Money(reg, price, parts, b, true);") && ask.Contains("ServicesText.Holders(m)") && Occurs(sale, "SaleRules.Settle(") == 1
              && old.Contains("_director.Money(reg, o.Price,") && kit.Contains("_d.Money(reg, o.Price,") && !old.Contains("SaleRules.Settle(") && !kit.Contains("SaleRules.Settle("),
            "sale holders: both pages, the question and the sale work the money out in one place");
        Check(old.Contains("_director.Money(reg, b.Value, 0, b)") && kit.Contains("_d.Money(reg, b.Value, 0, b)") && Occurs(old, "ServicesText.Holders(") == 2 && kit.Contains("ServicesText.Holders(m)"),
            "sale holders: both interfaces say what the others get and what the player keeps, at the business's worth and at every offer");
        Check(InOrder(sell, "HoldShares(place, true);", "Pay(m.Now") && InOrder(sell, "!InvestorsPaid(firms)", "HoldShares(_holding, false);") && all.Contains("ServicesBridges.PayInvestors(reg)")
              && InOrder(sell, "HoldShares(_holding, false);", "ServicesGame.Complete(") && InOrder(sell, "ServicesGame.Complete(", "ServicesBridges.SharesSettle(place, name")
              && MemberText(services, "private void SaleFault(").Contains("HoldShares(_holding, false);")
              && sell.Contains("ServicesBridges.Sold?.Invoke(place, m.CompanyPart);") && sell.Contains("SaleRules.Record(_state, name, price, m.GainHere, day)"),
            "sale holders: the wallet's floor is lifted before money moves and put back if the sale is called off, and the others are paid once the business has passed");
        Check(InOrder(priv, "PrivateSaleRules.Result(", "VentureGame.Pay(s.Investors") && InOrder(priv, "VentureGame.Pay(s.Partners", "ExitGains.ForSale(") && InOrder(priv, "ExitGains.ForSale(", "StockSold(place")
              && InOrder(priv, "StockSold(place", "EndCap(c);") && priv.Contains("e.Offers.Clear();") && priv.Contains("e.Agreed = null;") && priv.Contains("RefreshFloor(day);"),
            "sale holders: the gain is noted before the cap table goes, the stock ends, and no offer or agreed sale of the firm is left standing");
        Check(InOrder(exits, "long held = c != null ? HeldIn(c) : 0L;", "JointSaleRules.HandOver(places, p => Passed(p, o.Name), left)") && priv.Contains("Prices.Level, HeldIn(c), HasStock(place))") && priv.Contains("Prices.Level, s.Held);"),
            "sale holders: the options the staff hold are read while they are still the firm's, before the business passes");
        Check(exits.Contains("VentureGame.Pay(Level(r.OthersPaid), VentureGame.PartnersKey") && ModSource(@"Economy\BizLines.cs").Contains("tech_venture_partners")
              && ModSource(@"Tech\TechDirector.Money.cs").Contains("t.transactionType == VentureGame.PartnersKey"), "sale holders: an accepted offer pays them too, under a bank line of its own that is no taking of money from the firm");
        foreach (string bridge in new[] { "Sites", "SitesLeft", "Shares", "SharesHold", "SharesSettle" })
        {
            Check(wires.Contains("ServicesBridges." + bridge + " = ") && wires.Contains("ServicesBridges." + bridge + " = null;") && bridges.Contains("            " + bridge + " = null;"),
                "sale holders: the bridge " + bridge + " is put in with the exits and taken out with them");
        }
        Check(!(services + sale + all).Contains("reallife_svc_refuse_sites") && wires.Contains("TechDirector.Instance?.BoardSites(place, into);") && all.Contains("ServicesBridges.Sites?.Invoke(place, places);"),
            "sale holders: a firm that carries another on its cap table since a merger of their boards is sold with it, as the exits sell it");
        foreach (string page in new[] { ModSource(@"Ui\Tech\TechLive.Exits.cs"), ModSource(@"Tech\Venture\TechApp.Exits.cs") })
        {
            Check(page.Contains("SaleTermText.Partners(") && page.Contains("SaleTermText.CashBody("), "sale holders: both Exits pages say what the co-founders and the staff with options get, also in the game's box");
        }
        var read = new List<string>();
        foreach (ReviewLine l in SaleReviewRules.Read(new ReviewFacts { PlanOk = true, Price = 1000, Partners = 250 }, ReviewTopic.Title, true))
        {
            read.Add(l.Key);
        }
        Check(read.Contains(ReviewKeys.TitlePartners) && !read.Contains(ReviewKeys.TitleFree), "sale holders: the lawyer does not call the whole price the player's where a co-founder has a part of it");
    }

    private static void HoldersTexts()
    {
        string[] keys =
        {
            "reallife_exit_holders_partners", "reallife_exit_note_sold_partners", "reallife_review_title_partners", "reallife_review_plain_title_partners", "reallife_svc_holders_investors",
            "reallife_svc_holders_keep", "reallife_svc_holders_over", "reallife_svc_holders_at_value", "reallife_svc_refuse_short_holders", "reallife_svc_note_holders",
            "reallife_ui_svc_holders", "reallife_ui_svc_check_holders", "reallife_ui_svc_check_holders_short", "reallife_transaction_tech_venture_partners", "reallife_transaction_tech_venture_partners_label"
        };
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(LocalesFolder(), "en.json"));
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> words = LoadWords(System.IO.Path.Combine(LocalesFolder(), code + ".json"));
            string wrong = string.Empty;
            foreach (string key in keys)
            {
                words.TryGetValue(key, out string text);
                en.TryGetValue(key, out string first);
                bool ok = !string.IsNullOrEmpty(text) && first != null && text.Length <= 200 && !text.Contains("!") && !text.Contains(" - ") && text.IndexOf((char)0x2014) < 0;
                foreach (string part in new[] { "{amount}", "{owed}", "{firm}", "{buyer}", "{investors}", "{partners}", "{you}", "{paid}", "{business}", "{name}" })
                {
                    ok &= text != null && first != null && text.Contains(part) == first.Contains(part);
                }
                wrong += ok ? string.Empty : key + " ";
            }
            Check(wrong.Length == 0, "sale holders: every text is there in " + code + ", with its figures in it: " + wrong);
        }
    }
}
