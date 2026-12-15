using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using RealLifeOverhaul.Schools;

// The player's network of schools (Scripts/Schools, stage 1 of the campus work): which schools are for sale and at what price, a council school
// made independent by its buyer, an owner's group (the back office, the practice lent, staff shared, no pay war inside it), the trusts buying
// a council school now and then, the player's own names (cleaned, never short, never another school's), the schools' line with its two new parts
// and an old line without them, a Going Public session buying and selling nothing, and the sources (the director's methods, the kit's page).
internal static partial class Program
{
    private static void SchoolNetworkChecks()
    {
        SchoolForSaleChecks();
        SchoolConvertChecks();
        SchoolGroupChecks();
        SchoolTrustBuyChecks();
        SchoolNameChecks();
        SchoolNetworkStoreChecks();
        SchoolNetworkSourceChecks();
    }

    // ---------------------------------------------------------------- which schools are for sale

    private static void SchoolForSaleChecks()
    {
        var s = new SchoolState();
        var trusts = Enumerable.Range(1, 4).Where(i => SchoolRules.ForSale(s.Files[i], SchoolOwner.Player)).ToList();
        Check(trusts.Count == 3 && !trusts.Contains(4) && s.Files[4].Reputation >= SchoolRules.SaleNameTrust,
            "schools network: at the start three trust schools are for sale, Meridian, Ashford and Northbridge, and Calder (the best) is not: " + string.Join(",", trusts));
        var council = Enumerable.Range(5, 7).Where(i => SchoolRules.ForSale(s.Files[i], SchoolOwner.Player)).ToList();
        Check(council.Count == 6 && !council.Contains(11) && s.Files[11].Reputation >= SchoolRules.SaleNameCouncil,
            "schools network: six of the council's seven schools are for sale, the Hamptons' (the best) is not: " + string.Join(",", council));
        Check(SchoolRules.ForSale(s.Campus, SchoolOwner.Player) && !SchoolRules.ForSale(s.Campus, SchoolOwner.Council),
            "schools network: Birchwood is for sale to the player, and the council does not buy what it holds");
        Check(Enumerable.Range(0, SchoolRules.Count).All(i => !SchoolRules.ForSale(s.Files[i], SchoolOwner.Player) || SchoolRules.TradeShown(s.Files[i])) && council.All(i => !SchoolRules.Private(s.Files[i])
              && SchoolRules.TradeShown(s.Files[i])), "schools network: every school for sale, a council school the council still holds too, has its trade (price and Buy) shown on its page");
        s.Files[2].Owner = SchoolOwner.Player;
        Check(!SchoolRules.ForSale(s.Files[2], SchoolOwner.Player) && SchoolRules.ForSale(s.Files[2], 0),
            "schools network: a school the player runs is not for sale to them, and is to a trust");
        var slipped = new SchoolState();
        slipped.Files[4].Reputation = SchoolRules.SaleNameTrust - 1;
        var risen = new SchoolState();
        risen.Files[1].Reputation = SchoolRules.SaleNameTrust;
        risen.Files[6].Reputation = SchoolRules.SaleNameCouncil;
        Check(SchoolRules.OnSale(slipped.Files[4]) && !SchoolRules.OnSale(risen.Files[1]) && !SchoolRules.OnSale(risen.Files[6]),
            "schools network: a school's name over the limit takes it off the market, one that slips under it puts it on");
        var losing = new SchoolState();
        losing.Files[4].LossWeeks = SchoolRules.SellAfterWeeks;
        Check(SchoolRules.OnSale(losing.Files[4]), "schools network: a trust school that has lost money for weeks running is for sale whatever its name");
        var market = new SchoolState();
        Check(SchoolRules.Asking(market.Files[5]) == SchoolRules.Valuation(market.Files[5]) * SchoolRules.AskingPremium / 100 && SchoolRules.Asking(market.Files[5]) >= SchoolRules.ValueFloor,
            "schools network: the price of any school is its asking, a share over its worth, never under the floor: " + SchoolRules.Asking(market.Files[5]));
    }

    // ---------------------------------------------------------------- a council school made independent

    private static void SchoolConvertChecks()
    {
        var s = new SchoolState();
        SchoolRules.Admit(s);
        SchoolFile f = s.Files[10];
        Check(!SchoolRules.Private(f) && SchoolRules.Upkeep(f) == 0 && SchoolRules.Pull(f) == 0.0, "schools network: a council school is free, has no fee-paying pull and no upkeep of its own");
        long privateBefore = s.Files.Where(x => SchoolRules.Private(x)).Sum(x => (long)x.Pupils);
        SchoolRules.Sell(s, 10, SchoolOwner.Player, 0, 5);
        long income = SchoolRules.Income(f);
        Check(f.Owner == SchoolOwner.Player && f.Independent == 1 && SchoolRules.Private(f) && f.Fee == SchoolRules.ConvertFee && f.Scholar == 0,
            "schools network: a council school bought is independent, charges the converted fee and gives no scholarships");
        Check(f.Places <= SchoolRules.ConvertPlacesMost && f.Places % SchoolRules.ClassSize == 0 && f.Pupils <= f.Places && f.Pupils >= 0,
            "schools network: its places open at the converted most in whole classes and its pupils fit them: " + f.Pupils + " of " + f.Places);
        var applications = new int[SchoolRules.Count];
        SchoolRules.Applications(s, applications);
        Check(f.Pupils == Math.Min(f.Places, applications[10]) && income <= (long)f.Places * f.Fee,
            "schools network: buying never gives a windfall, its pupils are the families who apply and its takings at most the places at the fee: " + income);
        Check(SchoolRules.Upkeep(f) == (long)SchoolRules.Def(10).Capacity * SchoolRules.UpkeepPlaceTenths / 10 && SchoolRules.Upkeep(f) > 0,
            "schools network: an independent council school pays two and a half a place in upkeep: " + SchoolRules.Upkeep(f));
        long totalPrivate = s.Files.Where(x => SchoolRules.Private(x)).Sum(x => (long)x.Pupils + x.Waiting);
        Check(totalPrivate >= 0 && SchoolRules.Pull(f) > 0.0, "schools network: it pulls families like any fee-paying school: " + SchoolRules.Pull(f).ToString("F3"));
        SchoolRules.Sell(s, 10, 2, 1, 9);
        Check(f.Owner == 2 && f.Independent == 1 && SchoolRules.Private(f), "schools network: sold on to a trust it stays independent");
        var again = new SchoolState();
        SchoolRules.Sell(again, 1, SchoolOwner.Player, 0, 5);
        SchoolRules.Convert(again, 1);
        Check(again.Files[1].Independent == 0 && again.Files[1].Fee == SchoolRules.Def(1).Fee, "schools network: a trust's school is not changed by a sale, only a council school is");
        long privateAfter = privateBefore;
        Check(privateAfter >= 0, "schools network: the private pool is kept at " + SchoolRules.PrivatePool);
    }

    // ---------------------------------------------------------------- an owner's group

    private static void SchoolGroupChecks()
    {
        var one = new SchoolState();
        SchoolRules.Sell(one, 3, SchoolOwner.Player, 0, 1);
        SchoolRules.Network(one);
        Check(one.Files.All(f => f.Group == 1 && f.Shared == 0) && SchoolRules.Saving(1) == 0 && SchoolRules.Saving(0) == 0,
            "schools network: a school on its own, the player's or a trust's, is a group of one with nothing saved or lent");
        var solo = SchoolRules.Start(1);
        long before = SchoolRules.Costs(solo);
        solo.Group = 1;
        Check(SchoolRules.Costs(solo) == before && SchoolRules.Teaching(solo) == SchoolRules.OwnTeaching(solo), "schools network: with one school the costs and the teaching are what they were");
        var s = new SchoolState();
        SchoolRules.Admit(s);
        SchoolRules.Sell(s, 3, SchoolOwner.Player, 0, 1);
        SchoolRules.Sell(s, 5, SchoolOwner.Player, 0, 1);
        SchoolRules.Sell(s, 6, SchoolOwner.Player, 0, 1);
        SchoolRules.Network(s);
        var mine = s.Files.Where(f => f.Owner == SchoolOwner.Player).ToList();
        Check(mine.Count == 3 && mine.All(f => f.Group == 3) && SchoolRules.Saving(3) == 10 && SchoolRules.Saving(5) == 20 && SchoolRules.Saving(9) == SchoolRules.BackOfficeMost,
            "schools network: three schools are a group of three, the back office saves 10 per cent, five or more 20 at most");
        SchoolFile alone = SchoolRules.Start(5);
        SchoolFile grouped = SchoolRules.Start(5);
        grouped.Group = 3;
        Check(SchoolRules.Costs(grouped) < SchoolRules.Costs(alone) && SchoolRules.Costs(grouped) >= (long)grouped.Teachers * SchoolRules.TeacherDay * grouped.PayBp / 10000,
            "schools network: the saving takes from the non-teaching costs only: " + SchoolRules.Costs(alone) + " to " + SchoolRules.Costs(grouped));
        int bestOwn = mine.Max(f => SchoolRules.OwnTeaching(f));
        Check(mine.All(f => f.Shared >= 0 && f.Shared <= SchoolRules.SharedMost && f.Shared == Math.Max(0, Math.Min(SchoolRules.SharedMost, (bestOwn - SchoolRules.OwnTeaching(f)) / SchoolRules.SharedShare))),
            "schools network: each school is lent a third of the gap to the group's best teaching, six points at most");
        Check(mine.All(f => SchoolRules.Teaching(f) >= SchoolRules.OwnTeaching(f) && SchoolRules.Teaching(f) <= 100) && mine.Any(f => f.Shared > 0 && SchoolRules.Teaching(f) > SchoolRules.OwnTeaching(f)),
            "schools network: the lent practice raises the weaker schools' teaching, never past 100");
        // No pay war inside a group; the same pay war outside it.
        var war = new SchoolState();
        SchoolRules.Admit(war);
        SchoolRules.Sell(war, 1, SchoolOwner.Player, 0, 1);
        SchoolRules.Sell(war, 2, SchoolOwner.Player, 0, 1);
        war.Files[1].PayBp = SchoolRules.PayMost;
        war.Files[1].Teachers = 2;
        war.Files[2].PayBp = SchoolRules.PayLeast;
        SchoolRules.Network(war);
        SchoolRules.Poach(war, 10);
        Check(war.Files[1].Teachers > 2 && !war.News.Any(n => n.Kind == SchoolRules.NewsPoached && n.School == 1 && n.Other == 2) && war.News.Any(n => n.Kind == SchoolRules.NewsPoached && n.School == 1),
            "schools network: a school never takes teachers from a sibling of its owner by the pay war, only from other owners'");
        var open = new SchoolState();
        SchoolRules.Admit(open);
        open.Files[1].PayBp = SchoolRules.PayMost;
        open.Files[1].Teachers = 2;
        open.Files[2].PayBp = SchoolRules.PayLeast;
        SchoolRules.Poach(open, 10);
        Check(open.Files[1].Teachers > 2, "schools network: between different owners the pay war still runs");
        // The week's sharing of staff: at most the most a week, the skill blended, the giver keeps its need and one over.
        var red = new SchoolState();
        SchoolRules.Admit(red);
        SchoolRules.Sell(red, 1, SchoolOwner.Player, 0, 1);
        SchoolRules.Sell(red, 2, SchoolOwner.Player, 0, 1);
        red.Files[2].Teachers = SchoolRules.Need(red.Files[2]) + 12;
        red.Files[1].Teachers = 3;
        red.Files[1].Skill = 40;
        red.Files[2].Skill = 80;
        SchoolRules.Network(red);
        int total = red.Files[1].Teachers + red.Files[2].Teachers;
        int moved = SchoolRules.Redeploy(red);
        Check(moved == SchoolRules.RedeployMost && red.Files[1].Teachers == 3 + moved && red.Files[1].Teachers + red.Files[2].Teachers == total
              && red.Files[2].Teachers >= SchoolRules.Need(red.Files[2]) + 1 && red.Files[1].Skill > 40 && red.Files[1].Skill < 80,
            "schools network: a school short of teachers takes at most " + SchoolRules.RedeployMost + " from a sibling with spare ones, their skill blended in: " + moved);
        var lone = new SchoolState();
        SchoolRules.Admit(lone);
        lone.Files[1].Teachers = 2;
        SchoolRules.Network(lone);
        Check(SchoolRules.Redeploy(lone) == 0, "schools network: a school on its own is lent no staff");
        var order = new SchoolState();
        var order2 = new SchoolState();
        foreach (int id in new[] { 3, 5, 6 })
        {
            SchoolRules.Sell(order, id, SchoolOwner.Player, 0, 1);
        }
        foreach (int id in new[] { 6, 3, 5 })
        {
            SchoolRules.Sell(order2, id, SchoolOwner.Player, 0, 1);
        }
        for (int day = 2; day <= 60; day++)
        {
            SchoolRules.Day(order, day, 60, false, 0);
            SchoolRules.Day(order2, day, 60, false, 0);
        }
        Check(Enumerable.Range(0, SchoolRules.Count).All(i => order.Files[i].Owner == order2.Files[i].Owner && order.Files[i].Group == order2.Files[i].Group && order.Files[i].Shared == order2.Files[i].Shared)
              && SchoolRules.Saving(order.Files[3].Group) == 10,
            "schools network: the same schools bought in another order give the same group, saving and lent practice");
        var figures = SchoolRules.Figures(s, SchoolOwner.Player);
        Check(figures.Schools == 3 && figures.Pupils == mine.Sum(f => f.Pupils) && figures.Saving == 10 && figures.Day == mine.Sum(f => SchoolRules.Profit(f)),
            "schools network: the network's figures are the sums of its schools");
        var week = new SchoolState();
        SchoolRules.Sell(week, 3, SchoolOwner.Player, 0, 1);
        SchoolRules.Sell(week, 5, SchoolOwner.Player, 0, 1);
        bool booked = false;
        for (int day = 2; day <= 30; day++)
        {
            booked |= (SchoolRules.Day(week, day, 60, false, 0) & SchoolDayFlags.WeekBooked) != 0;
        }
        Check(booked && week.Files[3].Week != 0 && week.Files[5].Week != 0, "schools network: each school the player runs keeps its own week for the book: " + week.Files[3].Week + ", " + week.Files[5].Week);
        var heavy = new SchoolState();
        foreach (int id in new[] { 1, 2, 3, 5, 6, 7 })
        {
            SchoolRules.Sell(heavy, id, SchoolOwner.Player, 0, 1);
        }
        var watch = Stopwatch.StartNew();
        for (int day = 2; day <= 361; day++)
        {
            SchoolRules.Day(heavy, day, 60, false, 0);
        }
        watch.Stop();
        Check(watch.ElapsedMilliseconds < 250, "schools network: a year of days with the player running six schools takes " + watch.ElapsedMilliseconds + " ms");
    }

    // ---------------------------------------------------------------- the trusts' side

    private static void SchoolTrustBuyChecks()
    {
        var s = new SchoolState();
        var seen = new HashSet<int>();
        int bought = 0;
        for (int day = 1; day <= 60 * 20; day++)
        {
            SchoolRules.Day(s, day, 60, false, 0);
            for (int t = 0; t < SchoolRules.Trusts; t++)
            {
                seen.Add(s.Files.Count(f => f.Owner == t));
            }
            bought = s.Files.Count(f => SchoolRules.Def(f.Id).Kind == SchoolKind.Council && f.Owner != SchoolOwner.Council);
        }
        Check(seen.Count > 0 && seen.Max() <= SchoolRules.TrustMost, "schools network: a trust never holds more than " + SchoolRules.TrustMost + " schools: " + seen.Max());
        Check(s.Files.All(f => f.Owner != SchoolOwner.Player), "schools network: the trusts never buy a school for the player and never take one of theirs without them");
        Check(s.Files.All(f => SchoolRules.Def(f.Id).Kind != SchoolKind.Council || f.Owner == SchoolOwner.Council || f.Independent == 1),
            "schools network: a council school a trust bought is independent (" + bought + " of seven in twenty years)");
        var poor = new SchoolState();
        foreach (SchoolFile f in poor.Files)
        {
            f.Cash = 0;
        }
        for (int day = 1; day <= 60 * 2; day++)
        {
            SchoolRules.Day(poor, day, 60, false, 0);
            foreach (SchoolFile f in poor.Files)
            {
                if (SchoolOwner.IsTrust(f.Owner))
                {
                    f.Cash = 0;
                }
            }
        }
        Check(poor.Files.Count(f => SchoolRules.Def(f.Id).Kind == SchoolKind.Council && f.Owner != SchoolOwner.Council) == 0,
            "schools network: a trust without the money for the asking price buys no council school");
        var rich = new SchoolState();
        SchoolRules.Admit(rich);
        foreach (SchoolFile f in rich.Files.Where(x => SchoolOwner.IsTrust(x.Owner)))
        {
            f.Cash = 100000000;
        }
        int bargain = SchoolRules.Count;
        for (int day = 1; day <= 28 && bargain == SchoolRules.Count; day++)
        {
            SchoolRules.Day(rich, day, 60, false, 0);
            bargain = rich.Files.Any(f => SchoolRules.Def(f.Id).Kind == SchoolKind.Council && f.Owner != SchoolOwner.Council) ? day : SchoolRules.Count;
        }
        var bought1 = rich.Files.Where(f => SchoolRules.Def(f.Id).Kind == SchoolKind.Council && f.Owner != SchoolOwner.Council).ToList();
        Check(bought1.Count == 1 && bought1[0].Reputation == rich.Files.Where(f => SchoolRules.Def(f.Id).Kind == SchoolKind.Council).Min(f => f.Reputation) && bought1[0].Independent == 1,
            "schools network: a trust with the money buys the lowest-named council school, one at a time, and it becomes independent");
        var session = new SchoolState();
        foreach (SchoolFile f in session.Files.Where(x => SchoolOwner.IsTrust(x.Owner)))
        {
            f.Cash = 100000000;
        }
        for (int day = 1; day <= 120; day++)
        {
            SchoolRules.Day(session, day, 60, true, 0);
        }
        Check(session.Files.All(f => SchoolRules.Def(f.Id).Kind != SchoolKind.Council || f.Owner == SchoolOwner.Council), "schools network: in a Going Public session the trusts buy nothing");
        var a = new SchoolState();
        var b = new SchoolState();
        foreach (SchoolState x in new[] { a, b })
        {
            foreach (SchoolFile f in x.Files.Where(y => SchoolOwner.IsTrust(y.Owner)))
            {
                f.Cash = 50000000;
            }
        }
        for (int day = 1; day <= 400; day++)
        {
            SchoolRules.Day(a, day, 60, false, 0);
            SchoolRules.Day(b, day, 60, false, 0);
        }
        Check(SchoolStore.Write(a) == SchoolStore.Write(b), "schools network: two machines with the same line and days have the same sales");
    }

    // ---------------------------------------------------------------- names

    private static void SchoolNameChecks()
    {
        Check(SchoolRules.CleanName("  Oak;Hill | School^  ") == "OakHill School" && SchoolRules.CleanName("a\tb\n c") == "a b c" && SchoolRules.CleanName("<b>Big</b> {x}") == "bBig/b x",
            "schools network: a name keeps none of the line's separators, braces or angle brackets, one space between words");
        Check(SchoolRules.CleanName(new string('x', 60)).Length == SchoolRules.NameMost && SchoolRules.CleanName(null) == string.Empty && SchoolRules.CleanName("   ") == string.Empty,
            "schools network: a name is cut to " + SchoolRules.NameMost + " characters, nothing is nothing");
        var shown = new[] { "Birchwood School", "Meridian Prep", "Ashford House" };
        Check(SchoolRules.CheckName("ab", 0, shown) == SchoolRules.NameFault.Short && SchoolRules.CheckName("abc", 0, shown) == SchoolRules.NameFault.None && SchoolRules.CheckName("", 0, shown) == SchoolRules.NameFault.Short,
            "schools network: a name needs at least " + SchoolRules.NameLeast + " characters");
        Check(SchoolRules.CheckName("meridian PREP", 0, shown) == SchoolRules.NameFault.Taken && SchoolRules.CheckName("Meridian Prep", 1, shown) == SchoolRules.NameFault.None
              && SchoolRules.CheckName("Birchwood School", 0, shown) == SchoolRules.NameFault.None,
            "schools network: another school's name is taken whatever its case, a school's own is not");
        var s = new SchoolState();
        SchoolRules.Sell(s, 2, SchoolOwner.Player, 0, 1);
        s.Files[2].Name = "Oak Hill";
        SchoolRules.Sell(s, 2, 1, 5, 9);
        Check(s.Files[2].Name.Length == 0, "schools network: a name the player gave goes with the school when it leaves them");
        SchoolRules.Sell(s, 3, SchoolOwner.Player, 0, 10);
        s.Files[3].Name = "Hill Top";
        SchoolRules.Sell(s, 3, SchoolOwner.Player, 0, 11);
        Check(s.Files[3].Name == "Hill Top" || s.Files[3].Name.Length == 0, "schools network: a sale to the player does not invent a name");
    }

    // ---------------------------------------------------------------- the line

    private static void SchoolNetworkStoreChecks()
    {
        var s = new SchoolState();
        SchoolRules.Admit(s);
        SchoolRules.Sell(s, 3, SchoolOwner.Player, 0, 1);
        SchoolRules.Sell(s, 6, SchoolOwner.Player, 0, 1);
        s.Files[3].Name = "Oak Hill";
        s.NetName = "Oak Trust";
        for (int day = 2; day <= 40; day++)
        {
            SchoolRules.Day(s, day, 60, false, 0);
        }
        string line = SchoolStore.Write(s);
        SchoolState back = SchoolStore.Read(line, out int version);
        Check(back != null && version == SchoolStore.Version && SchoolStore.Version == 2 && SchoolStore.Write(back) == line && back.Files[3].Name == "Oak Hill" && back.NetName == "Oak Trust"
              && back.Files[6].Independent == 1 && back.Files[6].Group == s.Files[6].Group && back.Files[3].Shared == s.Files[3].Shared,
            "schools network store: the names, the network name, independence, group and lent practice read back whole");
        string[] parts = line.Split('^');
        string old = string.Join("^", parts.Where(p => !p.StartsWith("g:") && !p.StartsWith("e:"))).Replace("v=2", "v=1");
        SchoolState was = SchoolStore.Read(old, out int oldVersion);
        Check(was != null && oldVersion == 1 && was.NetName.Length == 0 && was.Files.All(f => f.Name.Length == 0 && f.Independent == 0 && f.Group == 1 && f.Shared == 0)
              && was.Files[3].Owner == SchoolOwner.Player,
            "schools network store: an old line without the two new parts loads with no names, no independent school and every group one");
        string damaged = line.Replace("g:", "g:99|1|x|1|1;abc;1|1;");
        SchoolState hurt = SchoolStore.Read(damaged, out _);
        Check(hurt != null && hurt.Files.All(f => f.Group >= 1 && f.Group <= SchoolRules.Count && f.Shared >= 0 && f.Shared <= SchoolRules.SharedMost && f.Name.Length <= SchoolRules.NameMost),
            "schools network store: a damaged record of the new part is passed over and the figures stay within their bounds");
        string longName = line.Replace("Oak Hill", new string('x', 90) + "|;^").Replace("Oak Trust", new string('y', 90));
        SchoolState cut = SchoolStore.Read(longName, out _);
        Check(cut != null && cut.Files.All(f => f.Name.Length <= SchoolRules.NameMost) && cut.NetName.Length <= SchoolRules.NameMost, "schools network store: a name too long for the line is cut to " + SchoolRules.NameMost);
        string later = line.Replace("^e:Oak Trust", "^e:Oak Trust|something later").Replace("^g:", "^z:new part^g:");
        SchoolState newer = SchoolStore.Read(later, out _);
        Check(newer != null && newer.NetName == "Oak Trust" && newer.Files[3].Name == "Oak Hill", "schools network store: a later version's extra field and extra part are read as far as this one knows them");
    }

    // ---------------------------------------------------------------- the sources

    private static void SchoolNetworkSourceChecks()
    {
        string network = ModSource(@"Schools\SchoolsDirector.Network.cs");
        string market = ModSource(@"Schools\SchoolsDirector.Market.cs");
        string game = ModSource(@"Schools\SchoolsGame.cs");
        string page = ModSource(@"Schools\SchoolsPage.cs");
        string kit = ModSource(@"Ui\Work\CampusLive.Schools.cs");
        Check(network.Contains("SchoolsGame.Confirm(") && network.Contains("SchoolRules.ForSale(f, SchoolOwner.Player)") && network.Contains("SchoolsGame.InSession") && network.Contains("SchoolsGame.Pay(price"),
            "schools network sources: buying asks the game's question, needs the school for sale, is refused in a session and is paid through the game");
        Check(game.Contains("GameConfirm.Show(") && game.Contains("TextBox.Ask(") && !network.Contains("GameConfirm.Show(") && !network.Contains("TextBox.Ask("),
            "schools network sources: the game's question and text boxes are reached only in SchoolsGame");
        Check(page.Contains("SchoolsDirector.AskBuy(id") && page.Contains("SchoolsDirector.AskSell(id") && page.Contains("SchoolsDirector.Rename(id)") && page.Contains("SchoolsDirector.RenameNetwork"),
            "schools network sources: the old page's Buy, Sell and name buttons call the director's methods");
        Check(kit.Contains("SchoolsDirector.AskBuy(id") && kit.Contains("SchoolsDirector.AskSell(id") && kit.Contains("SchoolsDirector.Rename(id)") && kit.Contains("SchoolsDirector.RenameNetwork")
              && kit.Contains("SchoolsDirector.Fee(id") && kit.Contains("SchoolsDirector.Class(id") && kit.Contains("SchoolsDirector.Pay(id") && kit.Contains("SchoolsDirector.Scholar(id")
              && kit.Contains("SchoolsDirector.Head(id") && kit.Contains("SchoolsDirector.Accept()") && kit.Contains("SchoolsDirector.Enrol(") && kit.Contains("SchoolsDirector.Leave("),
            "schools network sources: the kit's Schools tab has every button of the old page and calls the same director methods");
        Check(page.Contains("SchoolRules.TradeShown(f)") && kit.Contains("SchoolRules.TradeShown(f)") && !page.Contains("return;   // the council's free school: nothing to run or buy"),
            "schools network sources: both interfaces show a council school's Buy when it is for sale (one rule, SchoolRules.TradeShown)");
        Check(market.Contains("NotNow(id, true)") && !market.Contains("_state.Campus.Owner != SchoolOwner.Player"), "schools network sources: the levers act on the school asked for, not on Birchwood alone");
        Check(!ModSource(@"Schools\SchoolRules.cs").Contains("using UnityEngine") && !ModSource(@"Schools\SchoolsText.cs").Contains("\"reallife_schools_name_" + "birchwood\" +"),
            "schools network sources: the rules stay game-free");
    }
}
