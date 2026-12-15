using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy.Dealership;

// The custom shop's work ordered with a new car at the Car Showroom's market (docs/features/garage.md, "Work ordered with a car"; Economy/Dealer/DealerRules.Work.cs, DealerDirector.Actions.cs,
// DealerDirector.Supply.cs, DealerStore.cs). Held here: what the showroom pays (the shop's list price, a respected showroom's perk, never more), what the market values the work at (as the
// car's own list price is, aged the same way, never more than was paid), how a buyer sets a fitted car beside plain ones, the line of the save with an old line and a damaged field, and over the
// sources that the money is one transaction, a car that cannot be made gives all of it back, a car on order carries the work and has it fitted once on arrival, a car sold on the way
// is paid for its work, and that no part of the Car Showroom names a game screen. Offline: --dealer runs it (and the whole run).
internal static partial class Program
{
    private static void DealerWork()
    {
        DealerWorkRules();
        DealerWorkSave();
        DealerWorkSources();
    }

    private static void DealerWorkRules()
    {
        Check(DealerRules.WorkCost(0, 0) == 0 && DealerRules.WorkCost(-5, 900) == 0 && DealerRules.WorkCost(3240, 0) == 3240,
            "dealer work: no work costs nothing, and an unrespected showroom pays the shop's list price");
        bool never = true, perk = false;
        for (int list = 1; list < 30000; list += 137)
        {
            for (int rep = 0; rep <= DealerCatalogue.RepMost; rep += 50)
            {
                int cost = DealerRules.WorkCost(list, rep);
                never &= cost <= list && cost >= 0;
                perk |= cost < list;
            }
        }
        int top = DealerRules.WorkCost(3240, DealerCatalogue.RepMost);
        Check(never && perk && top < 3240 && top >= 3240 * 9 / 10, "dealer work: a showroom never pays more than the shop's list price, and a respected one pays a little less (" + top + " of 3240)");
        Check(DealerRules.WorkWorth(0, 0, 1000) == 0 && DealerRules.WorkWorth(-4, 0, 1000) == 0 && DealerRules.WorkWorth(3240, 0, 1000) == 3240 * DealerRules.WorthShare(0, 1000) / 1000,
            "dealer work: the work on a new car is worth what was paid for it, as its list price is, and no work is worth nothing");
        bool falls = true, atMost = true;
        for (int km = 0; km < 400000; km += 10000)
        {
            for (int c = 0; c <= 1000; c += 100)
            {
                int w = DealerRules.WorkWorth(5000, km, c);
                atMost &= w <= 5000 && w >= 0;
                falls &= DealerRules.WorkWorth(5000, km + 10000, c) <= w && DealerRules.WorkWorth(5000, km, Math.Max(0, c - 100)) <= w;
            }
        }
        Check(falls && atMost, "dealer work: the work is worth less with every kilometre and every point of condition lost, and never more than the shop was paid");
        Check(DealerRules.PlainAsking(10500, 9000, 0) == 10500 && DealerRules.PlainAsking(10500, 9000, -5) == 10500 && DealerRules.PlainAsking(0, 9000, 1000) == 0
              && DealerRules.PlainAsking(10500, 9000, 1000) == 9450 && DealerRules.PlainAsking(10500, 0, 0) == 10500 && DealerRules.PlainAsking(10500, 0, 1000) == 0 && DealerRules.PlainAsking(10500, -50, 0) == 10500,
            "dealer work: a car's plain asking price is its asking price in the share of the plain car's worth, equal with no work");
        bool below = true;
        for (int work = 0; work <= 6000; work += 250)
        {
            for (int plain = 1000; plain <= 40000; plain += 3900)
            {
                int ask = DealerRules.Asking(plain + work);
                below &= DealerRules.PlainAsking(ask, plain, work) <= ask && (work > 0 || DealerRules.PlainAsking(ask, plain, work) == ask);
            }
        }
        int rival = 9000, asking = DealerRules.Asking(9000 + 3000);
        Check(below && RivalRules.Compare(DealerRules.PlainAsking(asking, 9000, 3000), rival) >= RivalRules.Compare(asking, rival)
              && RivalRules.Compare(DealerRules.PlainAsking(DealerRules.Asking(9000), 9000, 0), rival) == RivalRules.Compare(DealerRules.Asking(9000), rival),
            "dealer work: a buyer sets a fitted car beside the other dealers' plain cars without its work, never worse than by its asking price, and a plain car is compared as it was");
        var builds = new List<GarageBuild>
        {
            new GarageBuild { Paint = 0x2E3033, Finish = PaintFinish.Matte, Lamps = LampTint.Ice, Glow = 0xFF2D95, Spoiler = true, Spent = 4000 },
            new GarageBuild { Rack = true, RoofCargo = true, Bar = true, Wheels = "wheel_mesh", Spent = 12 }
        };
        builds[0].Parts[(int)PartSlot.Engine] = "engine_2";
        builds[1].Parts[(int)PartSlot.Brakes] = "brakes_sport";
        bool roundTrip = true, clean = true;
        foreach (GarageBuild b in builds)
        {
            string line = b.Write(), packed = DealerRules.PackBuild(line);
            roundTrip &= DealerRules.UnpackBuild(packed) == line && GarageBuild.Read(DealerRules.UnpackBuild(packed)).Write() == line;
            clean &= packed.IndexOfAny(new[] { ';', '|', '^', '\n', '\r' }) < 0 && DealerStore.Clean(packed) == packed;
        }
        Check(roundTrip && clean && DealerRules.PackBuild(null) == string.Empty && DealerRules.UnpackBuild(string.Empty) == string.Empty,
            "dealer work: a build's line travels through the dealership's line of the save whole, with none of the line's own marks in it");
    }

    private static DealerState WorkState()
    {
        var s = new DealerState { Seed = 5, FirstDay = 1, LastHour = 100, LastDay = 4, NextId = 70, MarketDay = 4, NoBidsUntil = -1 };
        DealerYard y = BizYard("Work St~1", 2, 900);
        y.Cars[1].Work = 3240;
        y.Cars[1].Cost = 20240;
        s.Yards.Add(y);
        var b = new GarageBuild { Paint = 0x2E3033, Spoiler = true };
        b.Parts[(int)PartSlot.Engine] = "engine_2";
        s.Deliveries.Add(new DealerDelivery { Id = 31, Place = y.Place, Type = BizModels[1].Type, Colour = "Red", Km = 0, Condition = 1000, Cost = 24000, Due = 140, Work = 3240, Build = b.Write() });
        s.Deliveries.Add(new DealerDelivery { Id = 32, Place = y.Place, Type = BizModels[2].Type, Colour = "Black", Km = 10, Condition = 990, Cost = 30000, Due = 150 });
        return s;
    }

    private static void DealerWorkSave()
    {
        DealerState s = WorkState();
        string line = DealerStore.Write(s);
        DealerState back = DealerStore.Read(line, out int version);
        Check(DealerStore.Version == 3 && back != null && version == 3 && DealerStore.Write(back) == line && line.StartsWith("v=3^", StringComparison.Ordinal),
            "dealer work save: the line is version 3 and reads back to exactly what was written");
        DealerYard by = back != null && back.Yards.Count == 1 ? back.Yards[0] : null;
        Check(by != null && by.Cars[1].Work == 3240 && by.Cars[0].Work == 0 && by.Cars[1].Cost == 20240 && back.Deliveries.Count == 2 && back.Deliveries[0].Work == 3240
              && back.Deliveries[0].Build == s.Deliveries[0].Build && GarageBuild.Read(back.Deliveries[0].Build).Spoiler && back.Deliveries[1].Work == 0 && back.Deliveries[1].Build == null,
            "dealer work save: the work on a car, and the work and build of a car on order, come back, and a plain car and delivery come back plain");
        // A version 2 line has none of the new fields: each car's record is one field shorter, each delivery's two.
        string[] parts = line.Split('^');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].StartsWith("c:", StringComparison.Ordinal) || parts[i].StartsWith("q:", StringComparison.Ordinal))
            {
                int drop = parts[i][0] == 'c' ? 1 : 2;
                parts[i] = parts[i].Substring(0, 2) + string.Join(";", parts[i].Substring(2).Split(';').Select(r =>
                {
                    string[] f = r.Split('|');
                    return string.Join("|", f.Take(Math.Max(0, f.Length - drop)));
                }));
            }
        }
        parts[0] = "v=2";
        string old = string.Join("^", parts);
        DealerState read = DealerStore.Read(old, out int oldVersion);
        Check(read != null && oldVersion == 2 && read.Yards[0].Cars.Count == 2 && read.Yards[0].Cars[1].Work == 0 && read.Yards[0].Cars[1].Cost == 20240 && read.Deliveries.Count == 2
              && read.Deliveries[0].Work == 0 && read.Deliveries[0].Build == null && read.Deliveries[0].Cost == 24000 && read.Deliveries[0].Due == 140 && DealerStore.Write(read).StartsWith("v=3^", StringComparison.Ordinal),
            "dealer work save: a line written before the work reads as it did, with no work, and is written again as the new version");
        string damaged = line.Replace(s.Deliveries[0].Work + "|" + DealerRules.PackBuild(s.Deliveries[0].Build), "x|not a build line");
        DealerState odd = DealerStore.Read(damaged, out _);
        Check(odd != null && odd.Deliveries.Count == 2 && odd.Deliveries[0].Work == 0 && odd.Deliveries[0].Build == "not a build line" && odd.Deliveries[0].Cost == 24000 && odd.Deliveries[1].Due == 150
              && GarageBuild.Read(odd.Deliveries[0].Build).IsStock,
            "dealer work save: a damaged work field reads as none and the line is kept as it was read, so the rest of the line and the car on order still load, and a build that cannot be read fits nothing");
        string later = line.Replace(DealerRules.PackBuild(s.Deliveries[0].Build) + ";", DealerRules.PackBuild(s.Deliveries[0].Build) + "|extra|9;");
        DealerState newer = DealerStore.Read(later, out _);
        Check(later != line && newer != null && newer.Deliveries.Count == 2 && newer.Deliveries[0].Work == 3240 && newer.Deliveries[0].Build == s.Deliveries[0].Build && DealerStore.Write(newer) == line,
            "dealer work save: fields a later version adds after the build are skipped, and the line reads as it was");
    }

    private static void DealerWorkSources()
    {
        string actions = ModSource(@"Economy\Dealer\DealerDirector.Actions.cs"), supply = ModSource(@"Economy\Dealer\Supply\DealerDirector.Supply.cs"), business = ModSource(@"Economy\Dealer\DealerDirector.Business.cs");
        string director = ModSource(@"Economy\Dealer\DealerDirector.cs"), game = ModSource(@"Economy\Dealer\DealerGame.cs"), customers = ModSource(@"Economy\Dealer\DealerRules.Customers.cs");
        string rules = ModSource(@"Economy\Dealer\DealerRules.Work.cs"), old = ModSource(@"Economy\Dealer\DealerApp.Market.cs"), kit = ModSource(@"Ui\Estate\DealerLive.Market.cs");
        string tests = ModSource(@"Economy\Dealer\DealerDirector.WorkTests.cs"), store = ModSource(@"Economy\Dealer\DealerStore.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");

        string buy = Block(actions, "public bool Buy(int listing, string yardPlace, int price, bool withWork = false)");
        Check(buy.Length > 0 && Count(buy, "DealerGame.Take(") == 1 && buy.Contains("int paid = price + workCost;") && buy.Contains("DealerGame.Take(paid, DealerLines.BoughtType")
              && InOrder(buy, "workCost = withWork ? WorkFor(l, y, out work, out workList) : 0;", "DealerGame.Take(paid", "Arrive(y, l.Type", "DealerGame.FitWork(car.VehicleId, work, workList);"),
            "dealer work source: the car and its work are one transaction, taken once, before the car is made, and the work is fitted to the car that was made");
        Check(buy.Contains("DealerGame.Give(CarStandRules.Refund(paid)") && buy.Contains("StandNot(l.Type, paid, making)") && InOrder(buy, "if (car == null)", "CarStandRules.Refund(paid)", "return StandNot", "l.Gone = true;", "Book(y, 0, paid, 0, 0);",
                "DealerGame.FitWork"), "dealer work source: a car that could not be made gives back the car and the work together, and nothing is fitted or booked for it");
        Check(buy.Contains("withWork ? WorkFor(") && !Block(actions, "public HaggleAnswer Haggle(").Contains("withWork") && Block(supply, "private int SupplyOrders(int day, int now, Func<DealerYard, bool> decides)").Contains("Buy(o.Listing, o.Place, o.Price)"),
            "dealer work source: only a purchase that asks for the work takes it; a manager's standing order and a haggled used car never do");
        string workFor = Block(actions, "internal int WorkFor(DealerListing l, DealerYard y, out GarageBuild build, out int list)");
        Check(workFor.Contains("l.Kind != ListingKind.Wholesale") && workFor.Contains("!DealerGame.WorkOn") && workFor.Contains("DealerRules.WorkCost(list, y != null ? y.Rep : 0)") && workFor.Contains("DealerGame.WorkKept(l)"),
            "dealer work source: work is only for a new car, only while the option is on, and the showroom pays the shop's list price less its respected showroom's perk");
        string shipped = Block(supply, "private bool BuyShipped(");
        Check(shipped.Contains("int paid = price + workCost;") && shipped.Contains("Cost = paid") && shipped.Contains("Work = workList, Build = workList > 0 && work != null ? work.Write() : null") && shipped.Contains("Book(y, 0, paid, 0, 0);")
              && InOrder(shipped, "DealerGame.Take(paid", "_state.Deliveries.Add(q);", "DealerGame.WorkBought(l);"),
            "dealer work source: a car on order is paid with its work in one transaction and carries the work and its build in its delivery, whose cost is all in");
        string arrivals = Block(business, "private void Arrivals(int now)");
        Check(arrivals.Contains("out making, true, q.Work)") && InOrder(arrivals, "_state.Deliveries.Remove(q);", "if (q.Work > 0)", "DealerGame.FitWork(car.VehicleId, DealerGame.ReadBuild(q.Build), q.Work);", "DealerRules.Count(y, DealerCatalogue.TallyDelivered, 1);")
              && Count(business, "DealerGame.FitWork(") == 1,
            "dealer work source: the work of a car on order is fitted once, as the car is stood on the lot, and the car's worth and asking price carry it");
        string way = Block(business, "private void SellOnTheWay(DealerDelivery q)");
        Check(way.Contains("DealerRules.WorkWorth(q.Work, q.Km, q.Condition)") && InOrder(way, "WorkWorth(q.Work", "DealerRules.TradePrice(worth)"),
            "dealer work source: a car sold on its way, with no showroom left, is paid for its work too, and one that could not be stood is paid back its whole cost, which has the work in it");
        Check(Block(director, "internal static int Worth(StockCar car, int level)").Contains("+ DealerRules.WorkWorth(car.Work, car.Km, car.Condition)")
              && customers.Contains("PlainAsking(car.Asking, worths[c] - work, work)") && customers.Contains("WorkWorth(car.Work, car.Km, car.Condition)"),
            "dealer work source: a fitted car's worth, asking price and offers follow the work as they follow the car, and a buyer compares the car without it with other dealers' cars");
        Check(Block(game, "public static void RemoveCar(string vehicleId)").Contains("GarageState.Set(vehicleId, null);") && InOrder(Block(game, "public static void RemoveCar(string vehicleId)"), "GarageState.Set(vehicleId, null);", "v.Delete(controller);"),
            "dealer work source: a car that leaves the showroom takes its work with it before it is deleted, so it is never paid as a sale at the item panel");
        // The Car Showroom reaches the shop only through its one game file, and names no game screen.
        string[] apart = { actions, supply, business, director, old, kit, rules, tests };
        Check(apart.All(t => !t.Contains("DealWork.") && !t.Contains("DealWorkGame") && !t.Contains("FullMenu") && !t.Contains("GarageList") && !t.Contains("GarageShop") && !t.Contains("GarageState.")),
            "dealer work source: only DealerGame names the shop, its pages, its state or the phone; the showroom's rules, director, tests and both interfaces do not");
        Check(game.Contains("DealWorkGame.ClosePhone();") && InOrder(Block(game, "public static bool FitOut(DealerListing l, int carPrice, Func<int, int> charge, Action back)"), "DealWorkGame.ClosePhone();", "director.Shop.OpenOrder(order, null)", "back?.Invoke();")
              && Block(actions, "public bool FitOut(int listing, string yardPlace)").Contains("Open(TabMarket, \"list:\" + id)") && Block(actions, "public bool FitOut(int listing, string yardPlace)").Contains("l.Kind != ListingKind.Wholesale"),
            "dealer work source: Fit out closes the phone for the pages, opens them, and Keep or Cancel open the market's page of the same car again; it is only for a new car");
        Check(old.Contains("InfoBox.Button(buttons, InfoBox.Additional, \"reallife_dealwork_fitout\", () => _director.FitOut(l.Id, yard));") && old.Contains("_director.NewQuestion(l, price, work)") && old.Contains("_director.Buy(l.Id, yard, price, work > 0)")
              && old.Contains("DealerGame.WorkOffered(l.Type)") && Block(old, "private void WriteUsed(").IndexOf("FitOut", StringComparison.Ordinal) < 0 && Block(old, "private void WriteLot(").IndexOf("FitOut", StringComparison.Ordinal) < 0,
            "dealer work source: on the old interface a new car's page has a Fit out button and the question and the purchase carry the work; a used car's page and a lot's have none");
        Check(kit.Contains("UiIcon.Wrench, UiAction.Option, () => Show(() => _d.FitOut(lid, yard))") && kit.Contains("_d.NewQuestion(l, price, work)") && kit.Contains("_d.Buy(lid, yard, price, work > 0)")
              && kit.Contains("DealerGame.WorkOffered(l.Type)") && Block(kit, "private void UsedPage(").IndexOf("FitOut", StringComparison.Ordinal) < 0 && Block(kit, "private void AuctionPage(").IndexOf("FitOut", StringComparison.Ordinal) < 0,
            "dealer work source: on the RLO interface a new car's page has the same Fit out and the same bill, and a used car's page and a lot's have none");
        Check(store.Contains("public const int Version = 3;") && store.Contains("car.ShopUntil, car.Work);") && store.Contains("q.Told ? 1 : 0, q.Work);") && store.Contains("Clean(DealerRules.PackBuild(q.Build))"),
            "dealer work source: the work is written at the end of a car's record and of a delivery's, and the build with the line's own marks taken out");
        Check(Block(tests, "public void TestWorkOrder()").Contains("Dealership check (test, work with a new car)") && Block(tests, "public void TestWorkOrder()").Contains("TestRefusal.FeatureOff")
              && Block(tests, "public void TestWorkOrder()").Contains("Buy(pick.Id, y.Place, price, true)") && mod.Contains("\"reallife_dealwork_test_showroom\", () => Economy.Dealership.DealerDirector.Instance?.TestWorkOrder()")
              && mod.Contains("\"reallife_dealwork_test_stand\", () => GarageDirector.Instance?.TestStandOrder()"),
            "dealer work source: both stage 2 tests are on the Tests page, work when pressed or say why not, and write a check line");
    }
}
