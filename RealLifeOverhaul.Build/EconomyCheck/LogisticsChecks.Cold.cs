using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Meta;
using RealLifeOverhaul.Utilities;

internal static partial class Program
{
    // The cold store (Economy/Logistics: ColdRoomRules, DeliveryDayRules, SpoilPlanRules, ColdStore): a cold room's sizes, costs, service and failures, the room a raw
    // ingredient takes against every recipe of the game, the shares of a place's cold room, the delivery days (masks, the day written on an order, a week's amount in
    // parts, a choice counting from its Monday) run against the game's own 08:00 deliveries for weeks, a business moved to another building with its days, a delivery
    // put off by a late supplier, the days standing off the
    // orders for a while, the hour watch's hold and its bringing of a delivery the game's hour did not reach, what the mod's managers read of it, the routes' days,
    // the planner, the rivals' cost, the save's lines, the texts and the places the feature is wired in.
    private static void ColdStoreChecks()
    {
        ColdRoomSizes();
        ColdRoomFailures();
        ColdIngredientRoom();
        ColdRoomShares();
        DeliveryMasks();
        DeliveryParts();
        DeliveryChoices();
        DeliveryWritten();
        DeliveryWeeks();
        DeliveryMoved();
        DeliveryLateRules();
        DeliveryHistory();
        DeliveryPauses();
        DeliveryFaults();
        DeliveryManagers();
        DeliveryImports();
        DeliveryRouteDays();
        PlannerRules();
        ColdStoreSave();
        ColdRivalCost();
        ColdStoreTexts();
        ColdStoreWiring();
    }

    private static uint _coldRandom = 12345u;

    // A fixed run of numbers, the same on every machine: 0 to most - 1.
    private static int ColdNext(int most)
    {
        _coldRandom = _coldRandom * 1664525u + 1013904223u;
        return (int)((_coldRandom >> 8) % (uint)Math.Max(1, most));
    }

    private static void ColdRoomSizes()
    {
        Check(ColdRoomRules.Sqm(400, 0) == 0 && ColdRoomRules.Sqm(400, 1) == 40 && ColdRoomRules.Sqm(400, 2) == 100 && ColdRoomRules.Sqm(400, 3) == 200 && ColdRoomRules.Sqm(400, 4) == 400
              && ColdRoomRules.Sqm(400, 9) == 400 && ColdRoomRules.Sqm(400, -1) == 0 && ColdRoomRules.Sqm(-5, 4) == 0 && ColdRoomRules.Pieces(400, 1) == 6000
              && ColdRoomRules.Pieces(400, 4) == 60000 && ColdRoomRules.Pieces(0, 4) == 0 && ColdRoomRules.Pieces(int.MaxValue, 4) == int.MaxValue / 4,
            "cold rooms: the four sizes are 10, 25, 50 and 100 per cent of the floor, and a square metre keeps 150 pieces");
        int fridge = ColdRoomRules.FridgeRoom("ba:itemname_industrialfridge", true, true);
        Check(ColdRoomRules.Pieces(400, 1) > fridge && ColdRoomRules.Pieces(400, 4) == 15 * fridge && ColdRoomRules.Pieces(400, 4) == 60 * SpoilRules.ColdRoomBig,
            "cold rooms: at a floor of 400 square metres the smallest room keeps more than an industrial fridge does there and the whole floor as much as fifteen, sixty at a shop's count");
        // The floors the game rents as a warehouse or a factory (BuildingSizeData.squareMeters of its warehouse sizes h, i, p and q, build 3682).
        bool floors = true;
        foreach (int floor in new[] { 690, 1292, 2184, 2610 })
        {
            for (int size = 1; size < ColdRoomRules.Sizes; size++)
            {
                floors &= ColdRoomRules.NextSize(floor, size - 1) == size && ColdRoomRules.Pieces(floor, size) >= 2 * fridge;
            }
        }
        Check(floors && ColdRoomRules.Sqm(690, 1) == 69 && ColdRoomRules.Pieces(690, 1) == 10350 && ColdRoomRules.FitCents(690, 0, false, 1, false) == 414000
              && ColdRoomRules.Sqm(1292, 2) == 323 && ColdRoomRules.Pieces(1292, 2) == 48450 && ColdRoomRules.PowerMilli(323, false) == 775200,
            "cold rooms: on every floor the game rents as a warehouse or a factory all four sizes can be chosen, and the smallest keeps more than two big fridges do there");
        Check(ColdRoomRules.NextSize(400, 0) == 1 && ColdRoomRules.NextSize(400, 3) == 4 && ColdRoomRules.NextSize(400, 4) == -1 && ColdRoomRules.PreviousSize(400, 4) == 3
              && ColdRoomRules.PreviousSize(400, 1) == 0 && ColdRoomRules.MostSize(400) == 4 && ColdRoomRules.NextSize(5, 0) == 2 && ColdRoomRules.PreviousSize(5, 2) == 0
              && ColdRoomRules.PreviousSize(5, 4) == 3 && ColdRoomRules.MostSize(5) == 4 && ColdRoomRules.NextSize(0, 0) == -1 && ColdRoomRules.MostSize(0) == 0,
            "cold rooms: a bigger or a smaller size is the next one that changes the floor by a square metre; a floor too small for a size skips it, and no floor has no size");

        Check(ColdRoomRules.FitCents(400, 0, false, 1, false) == 240000 && ColdRoomRules.FitCents(400, 0, false, 1, true) == 480000
              && ColdRoomRules.FitCents(400, 1, false, 2, false) == 360000 && ColdRoomRules.FitCents(400, 1, false, 1, true) == 240000
              && ColdRoomRules.FitCents(400, 2, false, 1, false) == 0 && ColdRoomRules.FitCents(400, 1, true, 1, false) == 0 && ColdRoomRules.FitCents(400, 1, false, 0, false) == 0
              && ColdRoomRules.FitCents(400, 2, true, 3, false) == 600000,
            "cold rooms: fitting out costs 60 a square metre chilled and 120 frozen; more floor costs its own metres, frozen the difference, and a smaller or warmer room nothing");
        bool difference = true;
        foreach (int floor in new[] { 40, 137, 400, 2500 })
        {
            for (int a = 0; a < ColdRoomRules.Sizes; a++)
            {
                for (int b = a; b < ColdRoomRules.Sizes; b++)
                {
                    for (int t = 0; t < 3; t++)   // chilled to chilled, chilled to frozen, frozen to frozen
                    {
                        bool from = t == 2, to = t >= 1;
                        difference &= ColdRoomRules.FitCents(floor, 0, false, a, from) + ColdRoomRules.FitCents(floor, a, from, b, to) == ColdRoomRules.FitCents(floor, 0, false, b, to);
                    }
                }
            }
        }
        Check(difference, "cold rooms: a room made larger or frozen in steps costs the same as fitting it out at once, on every floor: only the difference is paid");

        int unit = UtilitiesCatalogue.UnitCents[0];
        Check(ColdRoomRules.PowerMilli(40, false) == 96000 && ColdRoomRules.PowerMilli(40, true) == 200000 && ColdRoomRules.PowerMilli(-3, true) == 0
              && ColdRoomRules.PowerCents(1000, PriceRules.Start) == unit && ColdRoomRules.PowerCents(96000, PriceRules.Start) == 96 * unit
              && ColdRoomRules.PowerCents(200000, PriceRules.Start) == 200 * unit && ColdRoomRules.PowerCents(96000, PriceRules.Start * 2) == 192 * unit
              && ColdRoomRules.PowerCents(96000, int.MaxValue) == 96 * unit * PriceRules.Most / PriceRules.Start
              && ColdRoomRules.PowerCents(96000, 0) == 96 * unit * PriceRules.Least / PriceRules.Start && ColdRoomRules.PowerCents(-5, PriceRules.Start) == 0,
            "cold rooms: a chilled square metre uses 2.4 kWh a day and a frozen one 5, charged at the city's own price of a kWh and following the price level within its bounds");
        Check(ColdRoomRules.ServiceCents(40) == 9000 && ColdRoomRules.ServiceCents(400) == 63000 && ColdRoomRules.ServiceCents(-1) == 3000 && ColdRoomRules.RushShare == 2,
            "cold rooms: a service costs 30 and 1.50 a square metre, twice that for a room that has failed");
        Check(ColdRoomRules.FridgeRoom("ba:itemname_industrialfridge", false, true) == 1000 && ColdRoomRules.FridgeRoom("ba:itemname_industrialfridge", true, false) == 1000
              && ColdRoomRules.FridgeRoom("ba:itemname_industrialfreezer", true, true) == 4000 && ColdRoomRules.FridgeRoom("ba:itemname_smallindustrialfreezer", true, true) == 2000
              && ColdRoomRules.FridgeRoom("ba:itemname_standardfridge", true, true) == 50 && ColdRoomRules.FridgeRoom("ba:itemname_luxuryfridge", true, true) == 50
              && ColdRoomRules.FridgeRoom("ba:itemname_drinksfridge", true, true) == 0 && ColdRoomRules.FridgeRoom(null, true, true) == 0,
            "bigger fridges: an industrial fridge or freezer keeps four times as much at a warehouse or a factory while the option is on, the same as before at a shop and with it off; "
            + "a staff fridge and a drinks fridge are as they were");
    }

    private static void ColdRoomFailures()
    {
        var r = new ColdRoom { Size = 1, Built = 10, Serviced = 10 };
        bool none = true;
        for (int day = 10; day <= 10 + ColdRoomRules.ServiceEvery; day++)
        {
            for (int seed = 0; seed < 200; seed++)
            {
                none &= !ColdRoomRules.Fails(r, seed, day) && ColdRoomRules.FailMille(r, day) == 0;
            }
        }
        Check(none && ColdRoomRules.Overdue(r, 41) == 1 && ColdRoomRules.FailMille(r, 41) == 20 && ColdRoomRules.FailMille(r, 59) == 380 && ColdRoomRules.FailMille(r, 60) == 400
              && ColdRoomRules.FailMille(r, 500) == 400,
            "cold rooms: a room does not fail for 30 days after its service; past that it is 2 per cent a day more likely for each day late, 40 at the most");
        int late = 0, later = 0, tries = 20000;
        for (int seed = 1; seed <= tries; seed++)
        {
            late += ColdRoomRules.Fails(r, seed, 41) ? 1 : 0;
            later += ColdRoomRules.Fails(r, seed, 80) ? 1 : 0;
        }
        Check(late > tries * 16 / 1000 && late < tries * 24 / 1000 && later > tries * 370 / 1000 && later < tries * 430 / 1000
              && ColdRoomRules.Fails(r, 77, 80) == ColdRoomRules.Fails(r, 77, 80) && ColdRoomRules.Roll(5, 9) == ColdRoomRules.Roll(5, 9) && ColdRoomRules.Roll(5, 9) != ColdRoomRules.Roll(6, 9)
              && ColdRoomRules.Roll(5, 9) != ColdRoomRules.Roll(5, 10) && ColdRoomRules.Seed("Main%20St~3") != ColdRoomRules.Seed("Main%20St~4") && ColdRoomRules.Seed(null) == ColdRoomRules.Seed(""),
            "cold rooms: the day's roll comes from the place and the day alone, so it is the same on every machine, and over many places it fails as often as stated ("
            + late + " and " + later + " of " + tries + " at 2 and 40 per cent)");

        // A room left without a service fails some day: out for three days from that day, mended by itself, which counts as its service.
        var room = new ColdRoom { Size = 2, Built = 5, Serviced = 5 };
        int key = ColdRoomRules.Seed("Main%20St~3"), failed = -1;
        for (int day = 6; day < 400 && failed < 0; day++)
        {
            failed = ColdRoomRules.Day(room, key, day) ? day : -1;
        }
        bool fell = failed > 5 + ColdRoomRules.ServiceEvery && room.Failed == failed && room.BrokenUntil == failed + ColdRoomRules.RepairDays && ColdRoomRules.Broken(room, failed)
                    && ColdRoomRules.Broken(room, failed + 2) && !ColdRoomRules.Broken(room, failed + 3) && !ColdRoomRules.Day(room, key, failed + 1) && room.BrokenUntil == failed + 3;
        bool mended = !ColdRoomRules.Day(room, key, failed + 3) && room.Serviced == failed + 3 && ColdRoomRules.FailMille(room, failed + 3) == 0 && !ColdRoomRules.Broken(room, failed + 3);
        bool ran = !ColdRoomRules.Ran(room, 4) && ColdRoomRules.Ran(room, 5) && ColdRoomRules.Ran(room, failed - 1) && !ColdRoomRules.Ran(room, failed) && !ColdRoomRules.Ran(room, failed + 2)
                   && ColdRoomRules.Ran(room, failed + 3) && !ColdRoomRules.Ran(null, 9) && !ColdRoomRules.Ran(new ColdRoom(), 9);
        Check(fell && mended && ran,
            "cold rooms: a room past its service fails on a day of its own, is out of use for three days and uses no electricity on them, then works again, which counts as its service");
        var early = new ColdRoom { Size = 2, Built = 5, Serviced = 5 };
        int again = -1;
        for (int day = 6; day < 400 && again < 0; day++)
        {
            again = ColdRoomRules.Day(early, key, day) ? day : -1;
        }
        ColdRoomRules.Service(early, again + 1);
        var sound = new ColdRoom { Size = 1, Built = 5, Serviced = 5 };
        ColdRoomRules.Service(sound, 20);
        Check(again == failed && early.BrokenUntil == again + 1 && early.Serviced == again + 1 && !ColdRoomRules.Broken(early, again + 1) && ColdRoomRules.Ran(early, again - 2)
              && ColdRoomRules.Ran(early, again - 1) && !ColdRoomRules.Ran(early, again) && ColdRoomRules.Ran(early, again + 1) && sound.Serviced == 20 && sound.BrokenUntil == 0
              && sound.Failed == 0 && ColdRoomRules.Ran(sound, 20),
            "cold rooms: a service gets a failed room going on the day it is made, only the days it was out go without electricity, and a sound room's service starts its 30 days again");
    }

    private static readonly string RecipesFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\ShopGoods\recipes-3682.json"));

    // Every recipe of the game (ShopGoods/recipes-3682.json, written by recipes.py from the game's own data): the ingredients that spoil take less cold room than the
    // pieces they make.
    private static void ColdIngredientRoom()
    {
        Check(ColdRoomRules.Weight("ba:itemname_lettuce") == 3 && ColdRoomRules.Weight("ba:itemname_tomato") == 3 && ColdRoomRules.Weight("ba:itemname_onion") == 3
              && ColdRoomRules.Weight("ba:itemname_slicedonions") == 3 && ColdRoomRules.Weight("ba:itemname_grapes") == 3 && ColdRoomRules.Weight("ba:itemname_groundbeef") == 4
              && ColdRoomRules.Weight("ba:itemname_chickenbreast") == 4 && ColdRoomRules.Weight("ba:itemname_rawsausage") == 4 && ColdRoomRules.Weight("ba:itemname_dough") == 4
              && ColdRoomRules.Weight("ba:itemname_cheese") == 4 && ColdRoomRules.Weight("ba:itemname_russetpotatoes") == 4 && ColdRoomRules.Weight("ba:itemname_milk") == 5
              && ColdRoomRules.Weight("ba:itemname_butter") == 6 && ColdRoomRules.Weight("ba:itemname_burger") == ColdRoomRules.RoomTenths
              && ColdRoomRules.Weight("ba:itemname_salad") == 10 && ColdRoomRules.Weight("ba:itemname_somethingnew") == 10 && ColdRoomRules.Weight(null) == 10,
            "ingredients' room: leaves and vegetables take 3 tenths of a finished piece's room, meat, dough, cheese and potatoes 4, milk 5, butter 6; "
            + "a finished piece and anything not listed a whole one");
        if (!File.Exists(RecipesFile))
        {
            Check(false, "ingredients' room: the game's recipes are read from " + RecipesFile);
            return;
        }
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(RecipesFile));
        int recipes = 0, fresh = 0, worst = 0;
        bool fits = true, light = true;
        string over = "none";
        long saladRoom = 0, saladMade = 0;
        foreach (JsonProperty recipe in doc.RootElement.GetProperty("recipes").EnumerateObject())
        {
            recipes++;
            long room = 0;
            foreach (JsonProperty take in recipe.Value.GetProperty("takes").EnumerateObject())
            {
                if (SpoilRules.Of(take.Name, false) != SpoilClass.Packaged)   // an ingredient that spoils is one that wants cold room
                {
                    room += (long)take.Value.GetInt32() * ColdRoomRules.Weight(take.Name);
                    light &= ColdRoomRules.Weight(take.Name) < ColdRoomRules.RoomTenths;
                }
            }
            if (room == 0)
            {
                continue;
            }
            fresh++;
            long made = (long)recipe.Value.GetProperty("amount").GetInt32() * ColdRoomRules.Weight(recipe.Value.GetProperty("makes").GetString());
            if (room > made)
            {
                fits = false;
                over = recipe.Name;
            }
            worst = Math.Max(worst, (int)(room * 1000 / made));
            if (recipe.Name == "Salad")
            {
                saladRoom = room;
                saladMade = made;
            }
        }
        Check(recipes == 62 && fresh == 15 && fits && light && worst == 950,
            "ingredients' room, the game's data: of its 62 recipes the 15 with ingredients that spoil all take less cold room for them than for what they make, 95 per cent at the most "
            + "(pizza and fresh food), and every such ingredient takes less than a finished piece (found " + recipes + ", " + fresh + ", " + worst + ", over: " + over + ")");
        Check(saladRoom == 1200 && saladMade == 2000,
            "ingredients' room: the lettuce, tomato and onion of 200 salads take the room of 120 finished pieces, where they took 400 before");
    }

    private static void ColdRoomShares()
    {
        var into = new List<int>();
        ColdRoomRules.ShareVolume(new List<int> { 300, 200 }, new List<int> { 10, 3 }, new List<string> { "a", "b" }, 10000, into);
        bool all = into.Count == 2 && into[0] == 300 && into[1] == 200;
        ColdRoomRules.ShareVolume(new List<int> { 200, 100, 100 }, new List<int> { 3, 3, 3 }, new List<string> { "lettuce", "tomato", "onion" }, 1200, into);
        all &= into[0] == 200 && into[1] == 100 && into[2] == 100;
        var pieces = new List<int>();
        SpoilRules.Share(new List<int> { 200, 100, 100 }, new List<string> { "lettuce", "tomato", "onion" }, 120, pieces);
        Check(all && pieces[0] == 60 && pieces[1] == 30 && pieces[2] == 30,
            "cold room shares: a room that holds every stock covers all of it, and the room of 120 pieces covers the 400 ingredients of 200 salads, 120 of them by the count of pieces before");
        ColdRoomRules.ShareVolume(new List<int> { 1000, 1000 }, new List<int> { 10, 3 }, new List<string> { "burger", "lettuce" }, 6500, into);
        bool even = into[0] == 500 && into[1] == 500;
        ColdRoomRules.ShareVolume(new List<int> { -5, 10 }, new List<int> { 10, 10 }, new List<string> { "a", "b" }, 50, into);
        even &= into[0] == 0 && into[1] == 5;
        ColdRoomRules.ShareVolume(new List<int> { 300, 200 }, new List<int> { 10, 10 }, new List<string> { "a", "b" }, 0, into);
        even &= into[0] == 0 && into[1] == 0;
        ColdRoomRules.ShareVolume(new List<int> { 300, 200 }, new List<int> { 10, 10 }, new List<string> { "a", "b" }, -40, into);
        even &= into[0] == 0 && into[1] == 0;
        ColdRoomRules.ShareVolume(new List<int> { int.MaxValue, int.MaxValue }, new List<int> { 10, 10 }, new List<string> { "a", "b" }, long.MaxValue, into);
        even &= into[0] == 200000000 && into[1] == 200000000;
        Check(even, "cold room shares: when the room is short every good is covered for the same share of its stock (half the burgers and half the lettuce), a stock below nothing "
                    + "counts as none, no room covers nothing, and the largest numbers stay inside the room");

        bool same = true, inside = true, fair = true, order = true;
        var stock = new List<int>();
        var weights = new List<int>();
        var tens = new List<int>();
        var names = new List<string>();
        var a = new List<int>();
        var b = new List<int>();
        var turnedStock = new List<int>();
        var turnedWeights = new List<int>();
        var turnedNames = new List<string>();
        for (int run = 0; run < 3000; run++)
        {
            stock.Clear();
            weights.Clear();
            tens.Clear();
            names.Clear();
            int goods = 1 + ColdNext(6), room = ColdNext(run % 3 == 0 ? 400 : 6000);
            long total = 0;
            for (int i = 0; i < goods; i++)
            {
                stock.Add(ColdNext(run % 5 == 0 ? 40 : 3000));
                weights.Add(new[] { 3, 4, 5, 6, 10, 10 }[ColdNext(6)]);
                tens.Add(ColdRoomRules.RoomTenths);
                names.Add("good" + (char)('a' + (i * 5 + run) % 7) + i);
                total += (long)stock[i] * weights[i];
            }
            // every piece a whole place: exactly the shares the fridges gave before (SpoilRules.Share), so a shop of finished goods is as it was
            ColdRoomRules.ShareVolume(stock, tens, names, (long)room * ColdRoomRules.RoomTenths, a);
            SpoilRules.Share(stock, names, room, b);
            for (int i = 0; i < goods; i++)
            {
                same &= a[i] == b[i];
            }
            // by room: never over the room, never over the stock, each good its share of the stock to within a piece
            long tenths = (long)room * ColdRoomRules.RoomTenths, used = 0;
            ColdRoomRules.ShareVolume(stock, weights, names, tenths, a);
            for (int i = 0; i < goods; i++)
            {
                used += (long)a[i] * weights[i];
                inside &= a[i] >= 0 && a[i] <= stock[i];
                long floor = total <= tenths ? stock[i] : tenths * stock[i] / total;
                fair &= a[i] >= floor && a[i] <= floor + 1;
            }
            inside &= used <= tenths;
            // the goods in another order: each gets the same
            turnedStock.Clear();
            turnedWeights.Clear();
            turnedNames.Clear();
            for (int i = goods - 1; i >= 0; i--)
            {
                turnedStock.Add(stock[i]);
                turnedWeights.Add(weights[i]);
                turnedNames.Add(names[i]);
            }
            ColdRoomRules.ShareVolume(turnedStock, turnedWeights, turnedNames, tenths, b);
            for (int i = 0; i < goods; i++)
            {
                order &= a[i] == b[goods - 1 - i];
            }
        }
        Check(same, "cold room shares: with every piece a whole place the shares are exactly the ones the fridges gave before, so a shop of finished goods keeps what it kept (3,000 mixes of goods)");
        Check(inside && fair && order,
            "cold room shares: by room the shares never pass the room or the stock, every good gets the same share of its stock to within a piece, and the order of the goods changes nothing");
    }

    private static void DeliveryMasks()
    {
        Check(DeliveryDayRules.Weekday(1) == 0 && DeliveryDayRules.Weekday(7) == 6 && DeliveryDayRules.Weekday(8) == 0 && DeliveryDayRules.Weekday(11) == 3 && DeliveryDayRules.Weekday(0) == 6
              && DeliveryDayRules.Weekday(-6) == 0 && DeliveryDayRules.NextMonday(1) == 8 && DeliveryDayRules.NextMonday(2) == 8 && DeliveryDayRules.NextMonday(7) == 8
              && DeliveryDayRules.NextMonday(8) == 15,
            "delivery days: day 1 is a Monday, as the game counts its week, and the next Monday of a Monday is a week on, as the game's next delivery day is");
        int[] counts = { 1, 2, 3, 5, 7 };
        bool presets = DeliveryDayRules.Presets.Length == 5;
        for (int i = 0; i < DeliveryDayRules.Presets.Length; i++)
        {
            int mask = DeliveryDayRules.Presets[i];
            presets &= (mask & 1) == 1 && DeliveryDayRules.Count(mask) == counts[i] && DeliveryDayRules.PresetOf(mask) == i && DeliveryDayRules.Clean(mask) == mask
                       && DeliveryDayRules.MorePreset(mask) == DeliveryDayRules.Presets[Math.Min(i + 1, DeliveryDayRules.Presets.Length - 1)];
        }
        Check(presets && DeliveryDayRules.Presets[0] == DeliveryDayRules.Weekly && DeliveryDayRules.Presets[4] == DeliveryDayRules.Every && DeliveryDayRules.PresetOf(3) == -1
              && DeliveryDayRules.MorePreset(0) == 1 && DeliveryDayRules.MaskFor(0) == 1 && DeliveryDayRules.MaskFor(128 + 9) == 9 && DeliveryDayRules.MaskFor(256) == 1,
            "delivery days: the five choices are Monday alone, Monday and Thursday, Monday, Wednesday and Friday, Monday to Friday and every day; each has the Monday, "
            + "each is one step of more deliveries than the one before, and no choice reads as Monday alone");
        Check(DeliveryDayRules.On(9, 1) && DeliveryDayRules.On(9, 4) && !DeliveryDayRules.On(9, 2) && DeliveryDayRules.On(9, 11) && !DeliveryDayRules.On(0, 1) && DeliveryDayRules.On(31, 5)
              && !DeliveryDayRules.On(31, 6) && DeliveryDayRules.Next(9, 1, 7) == 1 && DeliveryDayRules.Next(9, 1, 8) == 4 && DeliveryDayRules.Next(9, 4, 9) == 8
              && DeliveryDayRules.Next(1, 1, 8) == 8 && DeliveryDayRules.Next(0, 1, 3) == -1 && DeliveryDayRules.Next(127, 5, 23) == 6 && DeliveryDayRules.Gap(9, 1) == 3
              && DeliveryDayRules.Gap(9, 4) == 4 && DeliveryDayRules.Longest(9) == 4 && DeliveryDayRules.Longest(1) == 7 && DeliveryDayRules.Longest(21) == 3
              && DeliveryDayRules.Longest(31) == 3 && DeliveryDayRules.Longest(127) == 1 && DeliveryDayRules.Longest(0) == 7,
            "delivery days: a day is on a mask by its day of the week, the next delivery is today only before 08:00, and the longest wait between two deliveries is "
            + "7, 4, 3, 3 and 1 days for the five choices");
        Check(DeliveryDayRules.Within(700, 5000, 0, false) == 700 && DeliveryDayRules.Within(700, 5000, 4600, false) == 400 && DeliveryDayRules.Within(700, 5000, 5200, false) == 0
              && DeliveryDayRules.Within(700, 5000, 5200, true) == 700 && DeliveryDayRules.Within(700, 0, 99999, false) == 700 && DeliveryDayRules.Within(-5, 5000, 0, false) == 0
              && DeliveryDayRules.Within(700, 5000, -3, false) == 700,
            "delivery days: a wholesaler's whole delivery on any day but a Monday is held to what the game's weekly limit of the product has left, never below nothing; "
            + "a Monday's is not counted, as in the game, and no limit holds nothing back");
    }

    private static void DeliveryParts()
    {
        bool sums = true, even = true, only = true, weeks = true;
        int[] amounts = { 0, 1, 2, 3, 5, 6, 7, 8, 13, 59, 60, 199, 200, 4999, 5000, 5001, 100000, int.MaxValue };
        foreach (int mask in DeliveryDayRules.Presets)
        {
            foreach (int amount in amounts)
            {
                long sum = 0;
                int least = int.MaxValue, most = 0;
                for (int day = 1; day <= 7; day++)
                {
                    int part = DeliveryDayRules.Part(amount, mask, day);
                    sum += part;
                    only &= DeliveryDayRules.On(mask, day) || part == 0;
                    weeks &= part == DeliveryDayRules.Part(amount, mask, day + 70);
                    if (DeliveryDayRules.On(mask, day))
                    {
                        least = Math.Min(least, part);
                        most = Math.Max(most, part);
                    }
                }
                sums &= sum == amount;
                even &= most - least <= 1 && least >= 0;
            }
        }
        Check(sums && even && only && weeks,
            "delivery days: a week's amount comes in equal parts on the chosen days, the odd pieces spread so that the parts differ by one at the most and add up to the amount exactly, "
            + "nothing on a day not chosen, the same every week, for every choice and amounts from none to the largest number");
        Check(DeliveryDayRules.Part(200, 21, 1) == 66 && DeliveryDayRules.Part(200, 21, 3) == 67 && DeliveryDayRules.Part(200, 21, 5) == 67 && DeliveryDayRules.Part(200, 21, 2) == 0
              && DeliveryDayRules.Part(10, 127, 1) == 1 && DeliveryDayRules.Part(10, 127, 3) == 2 && DeliveryDayRules.Part(10, 127, 7) == 2 && DeliveryDayRules.Part(700, 1, 1) == 700
              && DeliveryDayRules.Part(700, 1, 4) == 0 && DeliveryDayRules.Part(-5, 127, 1) == 0 && DeliveryDayRules.Part(5, 0, 1) == 0,
            "delivery days: 200 a week on Monday, Wednesday and Friday come as 66, 67 and 67, ten a week on every day as one or two a day, and a single day a week brings the whole amount");
    }

    private static void DeliveryChoices()
    {
        var plan = new DayPlan();
        bool fresh = DeliveryDayRules.InForce(plan, 3) == 1 && !DeliveryDayRules.Waits(plan, 3) && DeliveryDayRules.Settled(plan, 3) && DeliveryDayRules.InForce(null, 3) == 1
                     && DeliveryDayRules.Settled(null, 3) && !DeliveryDayRules.Waits(null, 3);
        bool first = DeliveryDayRules.Choose(plan, 9, 3) && plan.Mask == 9 && plan.Old == 1 && plan.From == 8 && DeliveryDayRules.InForce(plan, 3) == 1 && DeliveryDayRules.InForce(plan, 7) == 1
                     && DeliveryDayRules.InForce(plan, 8) == 9 && DeliveryDayRules.Waits(plan, 7) && !DeliveryDayRules.Waits(plan, 8) && !DeliveryDayRules.Settled(plan, 3)
                     && !DeliveryDayRules.Choose(plan, 9, 4) && !DeliveryDayRules.Choose(plan, 128 + 9, 4);
        Check(fresh && first, "delivery days: a choice made in a week counts from the next Monday, the week it is made in ending on the days it began with; the same choice again changes nothing");
        bool second = DeliveryDayRules.Choose(plan, 31, 5) && plan.Mask == 31 && plan.Old == 1 && plan.From == 8;   // before its Monday: it replaces the one waiting
        bool back = DeliveryDayRules.Choose(plan, 1, 6) && plan.Mask == 1 && plan.From == 0 && !DeliveryDayRules.Waits(plan, 6) && DeliveryDayRules.Settled(plan, 6);
        Check(second && back, "delivery days: a choice made again before its Monday replaces the one waiting, and the days in force chosen again leave nothing waiting and no record to keep");
        var held = new DayPlan { Mask = 9, Old = 1, From = 8 };
        bool later = DeliveryDayRules.Choose(held, 127, 10) && held.Old == 9 && held.From == 15 && held.Mask == 127 && DeliveryDayRules.InForce(held, 11) == 9
                     && DeliveryDayRules.InForce(held, 14) == 9 && DeliveryDayRules.InForce(held, 15) == 127;
        var monday = new DayPlan { Mask = 9, Old = 1, From = 8 };
        later &= DeliveryDayRules.Choose(monday, 21, 8) && monday.From == 15 && DeliveryDayRules.InForce(monday, 8) == 9 && DeliveryDayRules.InForce(monday, 15) == 21;
        var none = new DayPlan { Mask = 9, Old = 1, From = 8 };
        later &= DeliveryDayRules.Choose(none, 0, 9) && none.Mask == 1 && none.Old == 9 && none.From == 15 && !DeliveryDayRules.Settled(none, 14) && DeliveryDayRules.Settled(none, 15);
        Check(later, "delivery days: days in force give way to a new choice on the next Monday, a choice made on a Monday a week on, and Monday alone chosen again is the game's own from its Monday");

        // The days of every day of a year of choices against a plain diary of them: a week back, the rules give the days that were in force.
        bool diary = true;
        for (int run = 0; run < 200; run++)
        {
            var kept = new DayPlan();
            var inForce = new int[380];
            int next = 0, waits = 1, now = 1;   // the diary: the days in force now, and the choice waiting for the Monday next
            for (int day = 1; day < 365; day++)
            {
                if (next > 0 && day >= next)
                {
                    now = waits;
                    next = 0;
                }
                inForce[day] = now;
                for (int i = ColdNext(3) == 0 ? 1 + ColdNext(3) : 0; i > 0; i--)
                {
                    int mask = DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)];
                    DeliveryDayRules.Choose(kept, mask, day);
                    waits = mask;
                    next = mask == now ? 0 : DeliveryDayRules.NextMonday(day);
                }
                for (int ago = 0; ago < DeliveryDayRules.LateMost && day - ago >= 1; ago++)
                {
                    diary &= DeliveryDayRules.InForce(kept, day - ago) == inForce[day - ago];
                }
            }
        }
        Check(diary, "delivery days: the days that were in force are known for every day of the week behind, however often other days are chosen (200 years of choices "
                     + "against a diary of them)");
    }

    private static void DeliveryWritten()
    {
        int[] both = Masks(9), none = Masks(0);
        bool due = DeliveryDayRules.Written(both, 8, 8, 7) == 8 && DeliveryDayRules.Written(both, 15, 8, 8) == 11 && DeliveryDayRules.Written(both, 15, 11, 8) == 15
                   && DeliveryDayRules.Written(both, 15, 11, 3) == 15 && DeliveryDayRules.Written(both, 15, 10, 22) == 11 && DeliveryDayRules.Written(both, 8, 9, 0) == 11;
        Check(due, "delivery days: an order due today on a chosen day is left before 08:00; any other is given the next chosen day after today, never today itself, "
                   + "so nothing comes sooner than tomorrow");
        bool sunday = DeliveryDayRules.Written(both, 15, 14, 20) == 15 && DeliveryDayRules.Written(both, 18, 14, 20) == 18 && DeliveryDayRules.Written(both, 18, 14, 19) == 15
                      && DeliveryDayRules.Written(both, 22, 14, 23) == 18;
        Check(sunday, "delivery days: on a Sunday from 20:00 an order is not moved to the Monday unless it was due then already, as the game takes nothing more for it");
        int[] turning = Masks(1);
        for (int i = 5; i < turning.Length; i++)
        {
            turning[i] = 9;   // from the Monday five days on, Monday and Thursday
        }
        int[] ending = Masks(31);
        for (int i = 3; i < ending.Length; i++)
        {
            ending[i] = 1;
        }
        bool turns = DeliveryDayRules.Written(turning, 15, 10, 12) == 15 && DeliveryDayRules.Written(turning, 11, 10, 12) == 15 && DeliveryDayRules.Written(ending, 15, 12, 8) == 15
                     && DeliveryDayRules.Written(none, 15, 10, 12) == 15 && DeliveryDayRules.Written(none, 4, 10, 12) == 4 && DeliveryDayRules.Written(new[] { 9, 9 }, 15, 10, 12) == 11;
        bool never = true;
        foreach (int mask in DeliveryDayRules.Presets)
        {
            int[] masks = Masks(mask);
            for (int day = 1; day <= 21; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    foreach (int current in new[] { day, day + 1, DeliveryDayRules.NextMonday(day), day + 3 })
                    {
                        int w = DeliveryDayRules.Written(masks, current, day, hour);
                        bool left = w == current && current == day && hour < DeliveryDayRules.DeliveryHour && DeliveryDayRules.On(mask, day);
                        never &= left || (w > day && w <= day + 8 && DeliveryDayRules.On(mask, w));
                    }
                }
            }
        }
        Check(turns && never,
            "delivery days: the day written is always a chosen day within eight days, by the days in force on that day (a choice waiting for its Monday counts from it), "
            + "for every choice, day and hour; with no chosen day in sight the order is left as it is");
    }

    private static int[] Masks(int mask)
    {
        var masks = new int[DeliveryDayRules.Ahead];
        for (int i = 0; i < masks.Length; i++)
        {
            masks[i] = mask;
        }
        return masks;
    }

    // The game's own repeating order of one product from a wholesaler, as it runs at 08:00 (BusinessHelper.HandleWholesaleDeliveries and DeliverWholesaleContract, build
    // 3682): an order due today is given the next Monday and delivered whole, or 66 % of the weekly limit at the most in a shortage; on any day but a Monday the standing
    // amount is then cut to the weekly limit less what the week's deliveries brought; a Monday ends the week's count after its own delivery. An urgent order loses its mark
    // where its delivery was made, also of nothing in a backorder, and comes again the day after where the money was short. A shortage begins on a Monday at 08:00 just
    // before its deliveries, so after the mod's hold of them (Morning), and ends at a midnight.
    private sealed class GameOrder
    {
        public int Next, Amount, ThisWeek, LastWeek, Most = 5000;
        public bool Limits = true, Negative, Urgent, Short, Backorder, Broke, Morning;
        public string From = Seller;

        public int Whole => Limits && Short ? Math.Min(Amount, (int)Math.Round(Most * 0.66f)) : Amount;   // DeliveryHelper.GetOrderAmount

        // BusinessHelper.DeliverWholesaleContract: the pieces brought, -1 where it was refused for the money
        public int Bring(int day)
        {
            if (Backorder)
            {
                return 0;
            }
            if (Broke)
            {
                Next = Urgent ? day + 1 : Next;
                return -1;
            }
            int got = Whole;
            ThisWeek += got;
            if (DeliveryDayRules.Weekday(day) != 0 && Limits)
            {
                Amount = Math.Min(Amount, Most - ThisWeek);
            }
            return got;
        }

        public int Deliver(int day)
        {
            bool monday = DeliveryDayRules.Weekday(day) == 0;
            int got = 0;
            Short |= monday && Morning;   // ProductMarketHelper.GenerateShortagesAndBackorders
            Morning &= !monday;
            if (Next < day)
            {
                Next = day + 1;   // DeliveryHelper.EnsureDeliveryDayIsNotInPast
            }
            if (Next == day)
            {
                Next = DeliveryDayRules.NextMonday(day);   // DeliveryHelper.GetNextDeliveryDay at 08:00
                int came = Amount > 0 ? Bring(day) : -1;
                Urgent &= came < 0;
                got = Math.Max(0, came);
            }
            if (monday)
            {
                LastWeek = ThisWeek;   // amountOrderedLastWeek, which the mod's managers read
                ThisWeek = 0;
            }
            Negative |= Amount < 0;
            return got;
        }
    }

    private const string Seller = "Wholesale~9";   // the wholesaler of the model's order
    private const string OrderGoods = "ba:itemname_burger";   // ...and its one product

    // What stands around one game hour of the model: the hour watch's own hold of an order that comes on another day than a Monday (Core/HourWatchGame.HoldOtherDay and
    // LetGo), which of the two features' handlers of the hour runs first and which of the hour's end, and whether the game's own pass stops before its deliveries, so that
    // the watch brings them a second later (Core/HourWatch.Look): whether the mod's own timer has put the held amounts back by then or the watch's hold does, it is
    // the same putting back.
    private struct HourMode
    {
        public bool Watch, WatchFirst, WatchLetsGoFirst, Stopped;
    }

    // Core/HourWatchGame.BringContractAt for an order its hour did not reach, with HourRules' own rules: the day moves first, then the game's own delivery of the amount
    // as it stands; on any day but a Monday the line is kept as its Monday's delivery would have left it, and a Monday's is turned as the game's pass would have.
    // Its hold keeps the line's standing amount (HourWatch.Standing), not the part the line is held to.
    private static int WatchBring(GameOrder o, int standsAt, int day, int hour)
    {
        bool monday = DeliveryDayRules.Weekday(day) == 0, urgent = o.Urgent;
        o.Next = HourRules.RegularDayAfter(o.Next, day, hour, HourRules.NextRegularDay(day, hour));
        int before = monday ? o.Amount : standsAt, weekBefore = o.ThisWeek, came = o.Amount > 0 ? o.Bring(day) : -1, got = Math.Max(0, came);
        o.Urgent &= came < 0;
        if (monday)
        {
            if (HourRules.Turned(o.ThisWeek, o.LastWeek, true, out int turned))
            {
                o.LastWeek = turned;
                o.ThisWeek = 0;
            }
        }
        else if (!urgent && HourRules.AsMonday(before, weekBefore, o.Amount, o.ThisWeek, o.LastWeek, out int standing, out int week, out int last))
        {
            o.Amount = standing;
            o.ThisWeek = week;
            o.LastWeek = last;
        }
        o.Negative |= o.Amount < 0;
        return got;
    }

    private static readonly int[] MasksNow = new int[DeliveryDayRules.Ahead];
    private static int _daysHeld, _daysBack;   // amounts held and amounts counted as put back, over every hour of the model

    // One order as LogisticsGame.HoldContracts holds it.
    private sealed class OrderHold
    {
        public int Part, Standing, Week, Last, Next, On;
        public bool Apart, Urgent, Rest;
    }

    // LogisticsGame.HoldContracts for the one order: what comes of it on the day it comes for, with every part it was due since where it was put off, or all that the week still has to
    // come where it is urgent; whole, it comes within the game's weekly limit. "Last week" stands at nothing until it is put back where it comes in parts.
    private static OrderHold DaysHold(GameOrder o, ColdState s, string key, int on, int day)
    {
        LateOrder note = DeliveryDayRules.LateOf(s.Late, key, o.From);
        int mask = s.MaskAt(key, on), from = DeliveryDayRules.OwedFrom(note, o.Next, on);
        OrderKind kind = DeliveryDayRules.KindOf(true, o.Urgent, DeliveryDayRules.Come(note, on), from < on, mask, on);
        var h = new OrderHold { Standing = o.Amount, Week = o.ThisWeek, Last = o.LastWeek, Next = o.Next, On = on, Urgent = o.Urgent, Rest = kind == OrderKind.Rest };
        h.Apart = kind != OrderKind.Whole && DeliveryDayRules.InParts(mask);
        int came = h.Apart && o.Whole < o.Amount ? s.CameIn(key, o.From, OrderGoods, DeliveryDayRules.MondayOf(on)) : 0;
        int brings = DeliveryDayRules.Brings(kind, o.Amount, o.Whole, came, s.MaskAt, key, from, on);
        h.Part = h.Apart ? brings : DeliveryDayRules.Within(brings, o.Limits ? o.Most : 0, o.ThisWeek, DeliveryDayRules.Weekday(day) == 0);
        o.Amount = h.Part;
        o.LastWeek = h.Apart ? 0 : o.LastWeek;
        _daysHeld++;
        return h;
    }

    // LogisticsGame.ReleaseOrders for the one order: its standing amount back, and whether it counts as put back; then SettleContracts: its two counts, what its parts
    // brought, and the mark of an urgent one.
    private static void DaysRelease(GameOrder o, ColdState s, string key, OrderHold h, int day)
    {
        if (DeliveryDayRules.PutsBack(o.Amount, h.Part, h.Standing, true))
        {
            o.Amount = h.Standing;
            _daysBack++;
        }
        bool reached = o.Next != h.Next;
        int came = 0;
        if (h.Apart && reached)
        {
            came = s.WeekFrom(key, o.From, DeliveryDayRules.MondayOf(h.On), out bool first)
                .Settle(OrderGoods, first, DeliveryDayRules.MondayOf(day) >= h.Next, h.Week, h.Last, ref o.ThisWeek, ref o.LastWeek);
        }
        else if (h.Apart)
        {
            o.LastWeek += h.Last;
        }
        if (reached && h.Urgent && h.Part == 0)
        {
            o.Urgent = false;
        }
        else if (reached && h.Rest && o.Urgent)
        {
            DeliveryDayRules.PutOff(s.Late, key, o.From, h.Next, o.Next);
        }
        else if (reached && h.Rest && came > 0)
        {
            DeliveryDayRules.Forward(s.Late, key, o.From, day, o.Next);
        }
    }

    // LogisticsGame.Retarget for one repeating contract at one place: the next chosen day written while the place has chosen days in sight, but for an order put off
    // that still waits for its late day; a note whose order has another day by now is of no delivery any more.
    private static void DaysRetarget(GameOrder o, ColdState s, string key, int day, int hour)
    {
        bool chosen = false;
        for (int i = 0; i < MasksNow.Length; i++)
        {
            MasksNow[i] = s.MaskAt(key, day + i);
            chosen |= MasksNow[i] != 0;
        }
        if (!chosen || o.Urgent)
        {
            return;
        }
        LateOrder note = DeliveryDayRules.LateOf(s.Late, key, o.From);
        if (DeliveryDayRules.Stands(note, o.Next, day, hour))
        {
            return;
        }
        if (note != null)
        {
            note.Day = 0;
        }
        o.Next = DeliveryDayRules.Written(MasksNow, o.Next, day, hour);
    }

    // BusinessGame.NextDelivery and Delay with LogisticsDirector.OrderDelayed: a late supplier puts the next delivery still to come, within two days, off by a day.
    private static bool DaysDelay(GameOrder o, ColdState s, string key, int day, int hour)
    {
        bool coming = o.Next > day || (o.Next == day && hour < DeliveryDayRules.DeliveryHour);
        if (!coming || o.Urgent || o.Next > day + 2)
        {
            return false;
        }
        int was = o.Next;
        o.Next += 1;
        return DeliveryDayRules.PutOff(s.Late, key, o.From, was, o.Next) != null;
    }

    // One game hour of one contract as the mod and the game run it: LogisticsDirector.DaysHour before the game's own deliveries (nothing at midnight; the notes done with
    // gone, the day written, the day's tidy at 01:00, and at 08:00 the amount held to the day's part, LogisticsGame.HoldOrders), the game's 08:00, then
    // LogisticsDirector.OrdersHourEnd (the amount back, the next day written). With a mode, the hour watch's own hold stands around the same delivery in either order, or the game's pass stops and the
    // watch brings the order instead, between LogisticsDirector.WatchBrings(true) and (false). With a place in movedTo the game's moving company takes the order there in this hour, after its
    // deliveries and before its end of the hour (BusinessHelper.RunHourly).
    private static int DaysGameHour(GameOrder o, ColdState s, string key, int day, int hour, ref bool whole, HourMode mode = default, string movedTo = null)
    {
        int standing = o.Amount, got = 0, keptWeek = 0;
        OrderHold held = null;
        bool delivery = hour == DeliveryDayRules.DeliveryHour, monday = DeliveryDayRules.Weekday(day) == 0, watching = false;
        int clock = delivery ? DeliveryDayRules.DeliveryHour - 1 : hour;   // inside the game's hour its deliveries are still to come
        if (hour == 0)
        {
            return 0;
        }
        s.TidyLate(day, clock);
        if (mode.Watch && mode.WatchFirst && delivery && !monday && !o.Urgent && o.Next == day)
        {
            watching = true;   // HourWatchGame.HoldOtherDay, when the watch's handler of the hour runs before the mod's hold
            keptWeek = o.ThisWeek;
        }
        if (s.Days.Count > 0)
        {
            DaysRetarget(o, s, key, day, clock);
            if (hour == 1 && s.Done(key, s.Plan(key), day))
            {
                s.Days.Remove(key);   // LogisticsDirector.DaysTidy, once a day, in the first hour after midnight, with the orders back on the game's Monday
            }
            if (delivery && o.Next == day && s.MaskAt(key, day) != 0 && o.Amount > 0)
            {
                held = DaysHold(o, s, key, day, day);
            }
            else if (delivery && s.MaskAt(key, day) != 0)
            {
                LateOrder note = DeliveryDayRules.LateOf(s.Late, key, o.From);
                if (DeliveryDayRules.PassedOver(true, o.Urgent, DeliveryDayRules.Come(note, day), DeliveryDayRules.OwedFrom(note, day, day) < day, s.MaskAt(key, day), o.Next, day))
                {
                    DeliveryDayRules.PutOff(s.Late, key, o.From, day, o.Next);
                }
            }
        }
        if (mode.Watch && !mode.WatchFirst && delivery && !monday && !o.Urgent && o.Next == day)
        {
            watching = true;   // ...and when it runs after it: the watch asks for the line's standing amount, for the part is not it
            keptWeek = o.ThisWeek;
        }
        if (delivery && !mode.Stopped)
        {
            got = o.Deliver(day);
            for (int step = 0; step < 2; step++)   // the two handlers of the game's end of the hour, in either order
            {
                if ((step == 0) == mode.WatchLetsGoFirst)
                {
                    if (watching && HourRules.AsMonday(standing, keptWeek, o.Amount, o.ThisWeek, o.LastWeek, out int amount, out int week, out int last))
                    {
                        o.Amount = amount;   // HourWatchGame.LetGo
                        o.ThisWeek = week;
                        o.LastWeek = last;
                    }
                }
                else if (held != null)
                {
                    DaysRelease(o, s, key, held, day);   // (under the place it was held at: the move is followed after the hour, with what is counted there)
                }
            }
            if (s.Days.Count > 0)
            {
                DaysRetarget(o, s, movedTo ?? key, day, hour);   // LogisticsDirector.OrdersHourEnd
            }
        }
        else if (delivery)
        {
            // The game's pass threw before its deliveries, so its end of the hour never came. A second later the mod's timer puts the held amounts back (Slow) and the
            // hour watch looks, in either order; the watch's look brings what was missed between WatchBrings(true), which holds the order to the part of the day it
            // was due (and first puts back what still stood held), and WatchBrings(false).
            if (held != null)
            {
                DaysRelease(o, s, key, held, day);   // Slow's release, or the one HoldOrders begins with: whichever comes first
            }
            held = null;
            bool missed = HourRules.Missed(true, o.Next, day, hour);
            if (missed && s.Days.Count > 0 && s.MaskAt(key, o.Next) != 0 && o.Amount > 0)
            {
                held = DaysHold(o, s, key, o.Next, day);
            }
            if (missed)
            {
                got = WatchBring(o, standing, day, hour);
            }
            else if (monday && HourRules.Turned(o.ThisWeek, o.LastWeek, false, out int turned))
            {
                o.LastWeek = turned;   // the watch turns the week's counts the Monday's pass did not (HourRules.Plan)
                o.ThisWeek = 0;
            }
            if (held != null)
            {
                DaysRelease(o, s, key, held, day);
            }
            if (held != null && s.Days.Count > 0)
            {
                DaysRetarget(o, s, key, day, hour);
            }
        }
        whole &= o.Amount == standing;
        return got;
    }

    // LogisticsDirector.SetDays: the player's choice at a place, at any hour.
    private static bool DaysChoose(GameOrder o, ColdState s, string key, int mask, int day, int hour)
    {
        if (!s.Choose(key, mask, day))
        {
            return false;
        }
        DaysRetarget(o, s, key, day, hour);
        return true;
    }

    // LogisticsDirector.DaysOff and LogisticsGame.RestoreMondays for the one order: the game's own Monday back on it where a chosen day stood.
    private static bool DaysPause(GameOrder o, ColdState s, string key, int day, int hour)
    {
        if (!s.Rest(day, hour))
        {
            return false;
        }
        if (s.MaskAt(key, day) != 0 && DeliveryDayRules.Weekday(o.Next) != 0)
        {
            o.Next = HourRules.NextRegularDay(day, hour);   // DeliveryHelper.GetNextDeliveryDay
        }
        return true;
    }

    // LogisticsDirector.DaysHour(false), on a load or with the option on again: the days taken up, the day written.
    private static int DaysTakenUp(GameOrder o, ColdState s, string key, int day, int hour)
    {
        int anew = s.Resume(day, hour);
        s.TidyLate(day, hour);
        if (s.Days.Count > 0)
        {
            DaysRetarget(o, s, key, day, hour);
        }
        return anew;
    }

    // Weeks of the game's own deliveries with the mod's hour around them, the player choosing other days at any day and hour: every week brings the order's amount exactly.
    private static void DeliveryWeeks()
    {
        const string place = "Main%20St~3";
        const int weeks = 16;
        bool exact = true, chosenDays = true, whole = true, ahead = true, positive = true, moved = false, tidied = true;
        string wrong = "none";
        var got = new int[weeks];
        for (int run = 0; run < 400; run++)
        {
            var state = new ColdState();
            int amount = run < 8 ? new[] { 1, 2, 5, 7, 4999, 5000, 3333, 700 }[run] : 1 + ColdNext(5000);
            var order = new GameOrder { Next = 1, Amount = amount, Limits = run % 4 != 3 };
            Array.Clear(got, 0, got.Length);
            int changes = run % 7 == 0 ? 0 : 1 + ColdNext(9), changeDay = 1 + ColdNext(7 * weeks), changeHour = ColdNext(24);
            for (int day = 1; day <= 7 * weeks; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    int force = state.MaskAt(place, day);   // 0: the game's own Monday
                    int came = DaysGameHour(order, state, place, day, hour, ref whole);
                    if (came > 0)
                    {
                        got[(day - 1) / 7] += came;
                        chosenDays &= DeliveryDayRules.On(DeliveryDayRules.MaskFor(force), day) && hour == DeliveryDayRules.DeliveryHour;
                        moved |= DeliveryDayRules.Weekday(day) != 0;
                    }
                    ahead &= order.Next >= day && (hour < DeliveryDayRules.DeliveryHour || order.Next > day);
                    if (changes > 0 && day == changeDay && hour == changeHour)
                    {
                        DaysChoose(order, state, place, DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)], day, hour);
                        changes--;
                        changeDay = Math.Min(7 * weeks, day + ColdNext(run % 3 == 0 ? 4 : 30));
                        changeHour = changeDay == day ? Math.Min(23, hour + 1 + ColdNext(6)) : ColdNext(24);
                        if (changeDay == day && changeHour <= hour)
                        {
                            changes = 0;
                        }
                    }
                }
            }
            for (int w = 0; w < weeks; w++)
            {
                if (got[w] != amount)
                {
                    exact = false;
                    wrong = "run " + run + ", week " + (w + 1) + ": " + got[w] + " of " + amount;
                }
            }
            positive &= !order.Negative && order.Amount == amount;
            DayPlan left = state.Plan(place);
            tidied &= left == null || !DeliveryDayRules.Settled(left, 7 * weeks);
        }
        Check(exact, "delivery days, weeks of the game's own deliveries: every week from Monday to Sunday brings the order's amount exactly, whatever days are chosen and whenever the "
                     + "choice is changed, with the game's weekly limit on and off (400 runs of 16 weeks; wrong: " + wrong + ")");
        Check(chosenDays && moved && ahead && whole && positive && tidied,
            "delivery days, weeks of the game's own deliveries: a delivery comes only at 08:00 on a day in force, also on other days than Monday, the day on the order is never in "
            + "the past, the order's own amount stands unchanged after every hour and never falls below nothing, and a place back on Monday alone keeps no record");

        // The game alone cuts a standing amount after a delivery on any day but a Monday; held to the limit and put back, it stands.
        var alone = new GameOrder { Next = 4, Amount = 4000, ThisWeek = 1143 };
        int first = alone.Deliver(4);
        var urgent = new GameOrder { Next = 4, Amount = DeliveryDayRules.Within(4000, 5000, 1143, false), ThisWeek = 1143 };
        int second = urgent.Deliver(4);
        Check(first == 4000 && alone.Negative && alone.Amount == -143 && second == 3857 && !urgent.Negative && urgent.Amount == 0 && urgent.ThisWeek == 5000,
            "delivery days: an urgent order that comes whole after others of the week would leave the game's standing amount below nothing; held to what the weekly limit has left "
            + "it brings that much and the amount is put back after");
    }

    // A business the game's moving company moves to another building (Core/BusinessMoves, ColdState.Moved): the game takes its orders there, so its days go too.
    private static void DeliveryMoved()
    {
        const string old = "Main%20St~3", there = "Side%20St~8", other = "Third%20St~1";
        var s = new ColdState();
        s.Rooms[old] = new ColdRoom { Size = 2, Built = 5, Serviced = 5, Paid = 9 };
        s.Choose(old, 21, 3);
        s.Choose(other, 31, 3);
        s.Late.Add(new LateOrder { Place = old, Seller = Seller, Due = 10, Day = 11 });
        s.Late.Add(new LateOrder { Place = other, Seller = Seller, Due = 10, Day = 11 });
        int moved = s.Moved(old, there, 10), again = s.Moved(old, there, 10);
        Check(moved == 2 && again == 0 && s.Plan(old) == null && s.Plan(there) != null && s.Plan(there).Mask == 21 && s.Plan(there).From == 8 && s.Plan(other).Mask == 31 && s.Late[0].Place == there
              && s.Late[0].Due == 10 && s.Late[1].Place == other && s.Room(old) != null && s.Room(there) == null && ColdStore.Write(ColdStore.Read(ColdStore.Write(s))) == ColdStore.Write(s),
            "delivery days, a moved business: its choice of days and the note of its late delivery go with it to the new building and are saved there; another place's stay, its cold "
            + "room stays with the old building, and the same move told again changes nothing");
        var over = new ColdState();
        over.Choose(old, 21, 3);
        over.Choose(there, 127, 3);
        over.Moved(old, there, 10);
        var monday = new ColdState();
        monday.Choose(there, 127, 3);
        bool gone = monday.Moved(old, there, 10) == 1 && monday.Moved(old, there, 10) == 0 && monday.MaskAt(there, 10) == DeliveryDayRules.Weekly && monday.Done(there, monday.Plan(there), 10);
        Check(over.Days.Count == 1 && over.Plan(there).Mask == 21 && gone && new ColdState().Moved(old, there, 10) == 0 && over.Moved(there, there, 10) == 0 && over.Moved(string.Empty, there, 10) == 0
              && over.Moved(there, null, 10) == 0,
            "delivery days, a moved business: over another business of the player's its own days stand there, the game's Monday alone where it had chosen none (a record the day's "
            + "tidy then lets go); no place, or the same one, moves nothing");

        // Weeks of the game's own deliveries with moves at any hour, to empty buildings and over a business with days and an order of its own, late suppliers among them.
        uint kept = _coldRandom;
        _coldRandom = 20261220u;
        bool exact = MovedWeeks(true, out string wrong, out int moves, out int lates, out bool stands, out bool once);
        _coldRandom = 20261220u;
        bool left = MovedWeeks(false, out string _, out int same, out int _, out bool _, out bool _);
        _coldRandom = kept;
        Check(exact && stands && moves > 600 && lates > 100,
            "delivery days, a moved business: over " + moves + " moves in 300 runs of 14 weeks, the order it takes along brings its amount exactly in every week, the week of a move too, and "
            + "in the runs with late deliveries (" + lates + " of them, which may come in the week after) the 14 weeks' amounts in all; its own amount stands (wrong: " + wrong + ")");
        Check(!left && same > 600, "delivery days, a moved business: with the days left behind at the old building such moves bring too much, so the runs above would show it");
        Check(once, "delivery days, a moved business: the order of a business it replaced is out only in the week of that move, by less than two weeks' amounts, and exact in every other, "
                    + "moves on from there with it included");
    }

    // The runs of DeliveryMoved: one business that moves, with its order, and the order of another at the second building, which goes along once its business was
    // replaced (the game moves every order at the old address). follow: whether the days go too (BusinessMoves), at once by the watch of each second or, where hours
    // are skipped, at the next hour's look.
    private static bool MovedWeeks(bool follow, out string wrong, out int moves, out int lates, out bool stands, out bool once)
    {
        const int weeks = 14;
        string[] places = { "Main%20St~3", "Side%20St~8", "Third%20St~1" };
        bool exact = true;
        wrong = "none";
        moves = lates = 0;
        stands = once = true;
        for (int run = 0; run < 300; run++)
        {
            var s = new ColdState();
            var order = new GameOrder { Next = 1, Amount = 1 + ColdNext(2400), Limits = run % 3 != 0 };
            var theirs = new GameOrder { Next = 1, Amount = 1 + ColdNext(2400), Limits = false, From = "Wholesale~7" };
            int amount = order.Amount, other = theirs.Amount, at = 0, beside = 1, left = -1, late = 0, joined = -1;
            long total = 0;
            int[] got = new int[weeks], own = new int[weeks];
            for (int day = 1; day <= 7 * weeks; day++)
            {
                bool quiet = day > 7 * (weeks - 2);   // the last two weeks: no move and no delay, so what was due has come by their end
                for (int hour = 0; hour < 24; hour++)
                {
                    if (left >= 0 && hour != 0)
                    {
                        if (follow)
                        {
                            s.Moved(places[left], places[at], day);   // LogisticsDirector.DaysHour: BusinessMoves.Settle, before the orders are read
                        }
                        left = -1;
                    }
                    int to = !quiet && ColdNext(700) == 0 ? (at + 1 + ColdNext(2)) % 3 : -1;
                    bool along = beside == at;
                    string toKey = to >= 0 ? places[to] : null;
                    int came = DaysGameHour(order, s, places[at], day, hour, ref stands, default, toKey);
                    total += came;
                    own[(day - 1) / 7] += came;
                    got[(day - 1) / 7] += DaysGameHour(theirs, s, places[beside], day, hour, ref stands, default, along ? toKey : null);
                    if (to >= 0)
                    {
                        joined = !along && to == beside ? (day - 1) / 7 : joined;
                        beside = along ? to : beside;
                        left = at;
                        at = to;
                        moves++;
                        if (ColdNext(2) == 0)
                        {
                            if (follow)
                            {
                                s.Moved(places[left], places[at], day);   // FoundingWatch, within the second
                            }
                            left = -1;
                        }
                    }
                    if (left < 0 && ColdNext(400) == 0 && DaysChoose(order, s, places[at], DeliveryDayRules.Presets[ColdNext(5)], day, hour) && beside == at)
                    {
                        DaysRetarget(theirs, s, places[beside], day, hour);
                    }
                    if (beside != at && left < 0 && ColdNext(600) == 0)
                    {
                        DaysChoose(theirs, s, places[beside], DeliveryDayRules.Presets[ColdNext(5)], day, hour);
                    }
                    if (run % 2 == 1 && !quiet && left < 0 && day > late + 1 && ColdNext(300) == 0 && DaysDelay(order, s, places[at], day, hour))
                    {
                        late = order.Next;   // one at a time
                        lates++;
                    }
                }
            }
            if (total != (long)amount * weeks || order.Amount != amount || order.Negative)
            {
                exact = false;
                wrong = "run " + run + ": " + total + " of " + (long)amount * weeks;
            }
            stands &= theirs.Amount == other;
            for (int w = 0; w < weeks; w++)
            {
                once &= w == joined ? got[w] < 2 * other + 2 : got[w] == other;
                if (run % 2 == 0 && own[w] != amount)   // no late delivery in these runs: each week by itself
                {
                    exact = false;
                    wrong = "run " + run + ", week " + (w + 1) + ": " + own[w] + " of " + amount;
                }
            }
        }
        return exact;
    }

    // The rules of a delivery put off (DeliveryDayRules.PutOff, Stands, Over, OwedFrom, Parts): the note, the order left on its late day, and what it brings then.
    private static void DeliveryLateRules()
    {
        var late = new List<LateOrder>();
        const string place = "Main%20St~3";
        bool none = DeliveryDayRules.PutOff(late, place, Seller, 9, 9) == null && DeliveryDayRules.PutOff(late, place, Seller, 9, 8) == null
                    && DeliveryDayRules.PutOff(late, place, Seller, 0, 1) == null && DeliveryDayRules.PutOff(late, null, Seller, 8, 9) == null
                    && DeliveryDayRules.PutOff(null, place, Seller, 8, 9) == null && late.Count == 0 && DeliveryDayRules.LateOf(late, place, Seller) == null
                    && DeliveryDayRules.LateOf(null, place, Seller) == null;
        LateOrder note = DeliveryDayRules.PutOff(late, place, Seller, 8, 9);
        bool made = note != null && late.Count == 1 && note.Due == 8 && note.Day == 9 && ReferenceEquals(DeliveryDayRules.LateOf(late, place, Seller), note)
                    && DeliveryDayRules.LateOf(late, place, "Other~1") == null && DeliveryDayRules.LateOf(late, "Other~1", Seller) == null;
        LateOrder again = DeliveryDayRules.PutOff(late, place, Seller, 9, 10);
        bool kept = ReferenceEquals(again, note) && late.Count == 1 && note.Due == 8 && note.Day == 10;
        LateOrder anew = DeliveryDayRules.PutOff(late, place, Seller, 15, 16);
        bool fresh = ReferenceEquals(anew, note) && late.Count == 1 && note.Due == 15 && note.Day == 16
                     && DeliveryDayRules.PutOff(late, "Other~1", Seller, 15, 16) != null && late.Count == 2;
        Check(none && made && kept && fresh,
            "delivery days, a late supplier: a delivery put off is noted by its place and its wholesaler; put off again before it came it keeps the first day it was due, a "
            + "later delivery of the same order starts anew, and a day that did not move on notes nothing");

        var one = new LateOrder { Place = place, Seller = Seller, Due = 8, Day = 9 };
        bool stands = DeliveryDayRules.Stands(one, 9, 7, 23) && DeliveryDayRules.Stands(one, 9, 8, 12) && DeliveryDayRules.Stands(one, 9, 9, 7) && !DeliveryDayRules.Stands(one, 9, 9, 8)
                      && !DeliveryDayRules.Stands(one, 9, 10, 0) && !DeliveryDayRules.Stands(one, 11, 8, 12) && !DeliveryDayRules.Stands(null, 9, 8, 12)
                      && !DeliveryDayRules.Stands(new LateOrder { Day = 0 }, 0, 0, 0);
        bool over = !DeliveryDayRules.Over(one, 8, 23) && !DeliveryDayRules.Over(one, 9, 7) && DeliveryDayRules.Over(one, 9, 8) && DeliveryDayRules.Over(one, 10, 0)
                    && DeliveryDayRules.Over(new LateOrder { Day = 0 }, 1, 0) && DeliveryDayRules.Over(null, 1, 0);
        var waiting = new List<LateOrder> { one, new LateOrder { Place = "Void~1", Seller = Seller, Due = 3, Day = 0 } };
        over &= DeliveryDayRules.Awaited(waiting, place) && !DeliveryDayRules.Awaited(waiting, "Void~1") && !DeliveryDayRules.Awaited(waiting, "Other~1")
                && !DeliveryDayRules.Awaited(null, place);
        bool owed = DeliveryDayRules.OwedFrom(one, 9, 9) == 8 && DeliveryDayRules.OwedFrom(one, 11, 11) == 11 && DeliveryDayRules.OwedFrom(null, 9, 9) == 9
                    && DeliveryDayRules.OwedFrom(new LateOrder { Due = 12, Day = 9 }, 9, 9) == 9 && DeliveryDayRules.OwedFrom(new LateOrder { Due = 3, Day = 0 }, 0, 9) == 9;
        // Without the note the hourly writing loses the part: Monday and Thursday, the Monday's delivery put off on the Sunday evening to the Tuesday goes to the Thursday,
        // and so does one put off on the Monday morning; put off before the Sunday's lock it is put back on the Monday, as if no supplier had been late.
        bool why = DeliveryDayRules.Written(Masks(9), 9, 7, 21) == 11 && DeliveryDayRules.Written(Masks(9), 9, 8, 7) == 11 && DeliveryDayRules.Written(Masks(9), 9, 7, 12) == 8;
        Check(stands && over && owed && why,
            "delivery days, a late supplier: the order is left on its late day until that day's 08:00 (written by the hour it would go back to its day or pass its part over), "
            + "the note goes once that hour is behind or the order has another day, its parts are owed from the first day it was due, and its place's choice of days "
            + "is kept until it has come");

        var state = new ColdState();
        state.Days[place] = new DayPlan { Mask = 9, Old = 9 };
        state.Days["Daily~1"] = new DayPlan { Mask = 127, Old = 127 };
        state.Days["Change~1"] = new DayPlan { Mask = 1, Old = 127, From = 15 };   // every day until the Monday of day 15, Monday alone from it
        Func<string, int, int> at = state.MaskAt;
        bool own = true;
        for (int day = 1; day <= 21; day++)
        {
            foreach (string key in new[] { place, "Daily~1", "Change~1", "None~1" })
            {
                own &= DeliveryDayRules.Parts(700, at, key, day, day) == DeliveryDayRules.Part(700, DeliveryDayRules.MaskFor(state.MaskAt(key, day)), day);
            }
        }
        int week = 0, capped = DeliveryDayRules.Parts(700, at, "Daily~1", 2, 30);
        for (int day = 24; day <= 30; day++)
        {
            week += DeliveryDayRules.Part(700, 127, day);
        }
        Check(own && DeliveryDayRules.Parts(700, at, place, 8, 9) == 350 && DeliveryDayRules.Parts(700, at, place, 8, 11) == 700 && DeliveryDayRules.Parts(700, at, "Daily~1", 10, 11) == 200
              && DeliveryDayRules.Parts(700, at, "Change~1", 14, 15) == 800 && DeliveryDayRules.Parts(700, at, "None~1", 8, 9) == 700 && DeliveryDayRules.Parts(700, at, "None~1", 9, 10) == 0
              && capped == week && week == 700 && DeliveryDayRules.Parts(0, at, place, 8, 9) == 0 && DeliveryDayRules.Parts(-5, at, place, 8, 9) == 0
              && DeliveryDayRules.Parts(int.MaxValue, at, "Daily~1", 1, 7) == int.MaxValue,
            "delivery days, a late supplier: on its own day an order brings that day's part; a Monday's half put off comes on the Tuesday, two days' parts together where "
            + "both are chosen, each day's by the days in force on it; a week of days at the most, which is the week's amount");
    }

    // A delivery put off across the Monday a choice counts from, and other days chosen at the place before it has come: the parts it is owed are those of the days in force
    // on each day it was due, on both sides of that Monday.
    private static void DeliveryHistory()
    {
        const string place = "Main%20St~3";
        bool brought = true, stands = true;
        string wrong = "none";
        int[][] choices = { new int[0], new[] { 9 }, new[] { 9, 1 }, new[] { 127, 1, 127 } };
        for (int run = 0; run < choices.Length * 6; run++)
        {
            // Every day until the Monday of day 29 and Monday alone from it; the Sunday's 100 of 700 put off twice, to the Tuesday, which brings the Monday's 700 with it:
            // more than the order's own amount. With the hour watch off, its hold in each order of the handlers, and the Tuesday's hour stopped so that the watch brings it.
            int[] again = choices[run / 6];
            int how = run % 6;
            var state = new ColdState();
            state.Days[place] = new DayPlan { Mask = 1, Old = 127, From = 29 };
            var order = new GameOrder { Next = 28, Amount = 700 };
            bool whole = true;
            int came = 0, after = 0;
            for (int day = 28; day <= 35; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    int got = DaysGameHour(order, state, place, day, hour, ref whole, new HourMode { Watch = how > 0, WatchFirst = how == 2 || how == 4, WatchLetsGoFirst = how >= 3 && how < 5,
                        Stopped = how == 5 && day == 30 && hour == 8 });
                    came += day <= 30 ? got : 0;
                    after += day > 30 ? got : 0;
                    if (day == 28 && hour == 5)
                    {
                        whole &= DaysDelay(order, state, place, day, hour) && DaysDelay(order, state, place, day, hour);
                    }
                    for (int i = 0; day == 29 && hour == 12 && i < again.Length; i++)
                    {
                        whole &= DaysChoose(order, state, place, again[i], day, hour);
                    }
                }
            }
            stands &= order.Amount == 700;
            if (!whole || came != 800 || after != 0)
            {
                wrong = brought ? again.Length + " choice(s) made on the Monday, watch " + how + ": " + came + " of 800 on the Tuesday, " + after + " after, the order at " + order.Amount : wrong;
                brought = false;
            }
        }
        Check(brought, "delivery days, a late supplier: a delivery put off across the Monday a choice counts from brings the parts of both sides of it, also when other days are "
                       + "chosen before it has come, and chosen back (wrong: " + wrong + ")");
        Check(stands, "delivery days and the hour watch: a late delivery that brings more than the week's amount leaves the order's own amount as the player set it, whichever of the two "
                      + "holds comes first or is put back first, and when the watch brings it");
    }

    // The days standing off the orders for a while (the option off and on again, the feature stopped by a fault until the next load): the game alone delivers then, a
    // week whole on its Monday. No week may bring more than its amount, and every week in which the days were not taken off brings it exactly.
    private static void DeliveryPauses()
    {
        const string place = "Main%20St~3";
        // Every day, 700 a week; off on the Wednesday of day 17 after that morning's part, the Monday of day 22 being the game's own.
        int Week(int back, int backHour, int from, out int anew, out int before)
        {
            var state = new ColdState();
            state.Days[place] = new DayPlan { Mask = 127, Old = 127 };
            var order = new GameOrder { Next = 15, Amount = 700 };
            bool whole = true, off = false;
            int sum = 0;
            anew = -2;
            before = 0;
            for (int day = 15; day <= 42; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    int got = off ? hour == DeliveryDayRules.DeliveryHour ? order.Deliver(day) : 0 : DaysGameHour(order, state, place, day, hour, ref whole);
                    before += day < from ? got : 0;
                    sum += day >= from && day < from + 7 ? got : 0;
                    if (day == 17 && hour == 12)
                    {
                        off = DaysPause(order, state, place, day, hour) && state.Rests == 22 && order.Next == 22 && !DaysPause(order, state, place, day, hour);
                    }
                    if (day == back && hour == backHour)
                    {
                        anew = DaysTakenUp(order, state, place, day, hour);
                        off = state.Rests != 0;
                    }
                }
            }
            return whole ? sum : -1;
        }
        // On again on the Thursday: the rest of that week goes on from the Friday (the Thursday's part alone is missed), and the weeks after are whole.
        bool soon = Week(18, 12, 22, out int none, out int rest) == 700 && none == 0 && rest == 600 && Week(18, 12, 29, out int _, out int two) == 700 && two == 1300;
        // On again on the Monday before 08:00, in time for its own part; on it after 08:00 or on the Wednesday the week has come whole, and the days count from the 29th.
        bool early = Week(22, 7, 22, out int early0, out int _) == 700 && early0 == 0;
        bool late = Week(22, 8, 22, out int late1, out int _) == 700 && late1 == 1 && Week(24, 12, 22, out int wed1, out int _) == 700 && wed1 == 1 && Week(24, 12, 29, out int _, out int _) == 700;
        var weekly = new DayPlan { Mask = 1, Old = 127, From = 22 };
        bool own = DeliveryDayRules.Resume(weekly, 22, 24, 0) && DeliveryDayRules.Settled(weekly, 24) && !DeliveryDayRules.Resume(new DayPlan { Mask = 9 }, 0, 24, 0);
        Check(soon && early && late && own, "delivery days standing off the orders: taken up again before the game's own Monday delivery they go on as they stood; after it, that week having come "
                                            + "whole, they count from the Monday after, so no week comes whole and then in parts as well");
        bool most = true, exact = true, positive = true;
        string wrong = "none";
        int pauses = 0, begun = 0;
        const int weeks = 12;
        var week = new int[weeks];
        var taken = new bool[weeks];
        for (int run = 0; run < 400; run++)
        {
            var state = new ColdState();
            int amount = 1 + ColdNext(5000), changes = 1 + ColdNext(5), changeDay = 1 + ColdNext(40), switchDay = 1 + ColdNext(20), switchHour = ColdNext(24);
            var order = new GameOrder { Next = 1, Amount = amount, Limits = run % 4 != 3 };
            Array.Clear(week, 0, weeks);
            Array.Clear(taken, 0, weeks);
            bool off = false, whole = true;
            for (int day = 1; day <= 7 * weeks; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    week[(day - 1) / 7] += off ? hour == DeliveryDayRules.DeliveryHour ? order.Deliver(day) : 0 : DaysGameHour(order, state, place, day, hour, ref whole);
                    if (!off && changes > 0 && day == changeDay && hour == 14)
                    {
                        DaysChoose(order, state, place, DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)], day, hour);
                        changes--;
                    }
                    changeDay = day >= changeDay && hour == 23 ? day + 1 + ColdNext(20) : changeDay;
                    if (day == switchDay && hour == switchHour)
                    {
                        if (off)
                        {
                            begun += Math.Max(0, DaysTakenUp(order, state, place, day, hour));
                            off = false;
                        }
                        else if (DaysPause(order, state, place, day, hour))
                        {
                            off = true;
                            pauses++;
                            taken[(day - 1) / 7] = true;
                        }
                        switchDay = day + ColdNext(run % 2 == 0 ? 4 : 18);
                        switchHour = switchDay == day ? hour + 1 + ColdNext(5) : ColdNext(24);
                        switchDay += switchHour > 23 ? 1 : 0;
                        switchHour %= 24;
                    }
                }
            }
            for (int w = 0; w < weeks; w++)
            {
                most &= week[w] <= amount;
                if (week[w] > amount || (!taken[w] && week[w] != amount))
                {
                    exact &= taken[w];
                    wrong = "run " + run + ", week " + (w + 1) + ": " + week[w] + " of " + amount + (taken[w] ? " (taken off in it)" : string.Empty);
                }
            }
            positive &= whole && !order.Negative && (!order.Limits || order.Amount <= amount) && state.Rests >= 0;
        }
        Check(most && exact && positive && pauses > 800 && begun > 100,
            "delivery days standing off the orders, at any day and hour and for any time, with other days chosen in between: no week brings more than its amount, and every week the days "
            + "were not taken off in brings it exactly (" + pauses + " pauses, " + begun + " choices begun anew; wrong: " + wrong + ")");
    }

    // Weeks of deliveries with everything that touches the same orders at once: the player's choices of days, a late supplier putting deliveries off (the Business
    // feature), the hour watch's own hold of an order that comes on another day than a Monday in either order of the handlers, and the game's hour stopping before its
    // deliveries so that the watch brings them. What comes at an 08:00 is that day's part and every part put off before it, and nothing is lost or brought twice.
    private static void DeliveryFaults()
    {
        const string place = "Main%20St~3";
        const int weeks = 12;
        bool exact = true, noted = true, whole = true, ahead = true, positive = true, hours = true, managed = true, late = false, stopped = false, both = false, lateMonday = false;
        bool crossed = false;
        string wrong = "none";
        int looks = 0, partLooks = 0;
        _daysHeld = _daysBack = 0;
        for (int run = 0; run < 400; run++)
        {
            var state = new ColdState();
            int amount = 1 + ColdNext(2500);   // within the weekly limit of 5,000 twice over, so no part is held back by it
            var order = new GameOrder { Next = 1, Amount = amount, Limits = run % 4 != 3 };
            bool watch = run % 2 == 0, quiet = true;   // the hour watch's hold on in every other run; quiet: no pass of this week stopped
            int changes = 1 + ColdNext(6), changeDay = 1 + ColdNext(7 * weeks), changeHour = ColdNext(24);
            int delays = run % 5 == 4 ? 0 : 2 + ColdNext(8), delayDay = 2 + ColdNext(7 * weeks - 6), delayHour = ColdNext(24), stops = run % 3 == 2 ? 0 : 1 + ColdNext(5);
            int stopDay = 1 + ColdNext(7 * weeks);
            bool across = run % 5 == 3;   // each Sunday's or Monday's delivery put off over the Monday, and other days chosen before it has come, from the Monday after
            changes = across ? 0 : changes;
            delays = across ? 0 : delays;
            int againDay = 0, againHour = 0;
            long total = 0, carry = 0, since = 0;
            int look = -1, lookWeek = 0;   // the manager's look of a Sunday noon: the day, and the week's count then
            for (int day = 1; day <= 7 * weeks; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    bool delivery = hour == DeliveryDayRules.DeliveryHour;
                    var mode = new HourMode { Watch = watch, WatchFirst = ColdNext(2) == 0, WatchLetsGoFirst = ColdNext(2) == 0, Stopped = delivery && stops > 0 && day == stopDay };
                    int owed = delivery ? DeliveryDayRules.Part(amount, DeliveryDayRules.MaskFor(state.MaskAt(place, day)), day) : 0;
                    bool carried = carry > 0;
                    int came = DaysGameHour(order, state, place, day, hour, ref whole, mode);
                    hours &= came == 0 || delivery;
                    if (mode.Stopped)
                    {
                        stops--;
                        stopDay = Math.Min(7 * weeks, day + 1 + ColdNext(20));
                        stopped |= came > 0;
                        both |= came > 0 && carried;
                        quiet = false;
                    }
                    if (came > 0)
                    {
                        if (came != carry + owed)
                        {
                            wrong = exact ? "run " + run + ", day " + day + (mode.Stopped ? " (the hour stopped)" : string.Empty) + ": " + came + " for " + carry + " put off and "
                                            + owed + " of the day, days " + state.MaskAt(place, day) : wrong;
                            exact = false;
                        }
                        late |= carried;
                        lateMonday |= carried && DeliveryDayRules.Weekday(day) == 0;
                        carry = 0;
                    }
                    else if (owed > 0)
                    {
                        carry += owed;   // not brought on its day: a note must say why
                        noted &= DeliveryDayRules.LateOf(state.Late, place, Seller) != null;
                    }
                    total += came;
                    since += came;
                    ahead &= order.Next >= day && (hour < DeliveryDayRules.DeliveryHour || order.Next > day);
                    if (DeliveryDayRules.Weekday(day) == 6 && hour == 12)
                    {
                        // Economy/Company: the manager's look of a Sunday noon reads what came since the last, the parts as they are counted by the week where the orders come in
                        // parts, the game's two counts of the week where they do not
                        if (look > 0 && quiet)
                        {
                            int turned = ManagerRules.Turns(look, 12, day, 12);
                            bool inParts = DeliveryDayRules.Count(DeliveryDayRules.MaskFor(state.MaskAt(place, day))) > 1;
                            looks++;
                            partLooks += inParts ? 1 : 0;
                            managed &= since == (inParts
                                ? ManagerRules.DeliveredInParts(turned, look, 12, state.CameIn(place, Seller, OrderGoods, HourRules.LatestMonday(day, 12)), order.ThisWeek)
                                : ManagerRules.Delivered(turned, lookWeek, order.LastWeek, order.ThisWeek));
                        }
                        look = day;
                        lookWeek = Math.Max(0, order.ThisWeek);
                        since = 0;
                        quiet = true;
                    }
                    if (changes > 0 && day == changeDay && hour == changeHour)
                    {
                        DaysChoose(order, state, place, DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)], day, hour);
                        changes--;
                        changeDay = Math.Min(7 * weeks, day + 1 + ColdNext(25));
                        changeHour = ColdNext(24);
                    }
                    if (across && DeliveryDayRules.Weekday(day) == 6 && hour == 5 && day < 7 * weeks)
                    {
                        for (int row = 1 + ColdNext(3); row > 0 && DaysDelay(order, state, place, day, hour); row--)
                        {
                        }
                        LateOrder waits = DeliveryDayRules.LateOf(state.Late, place, Seller);
                        int lateDay = waits != null && waits.Day > day ? waits.Day : day + 1;
                        againDay = day + 1 + ColdNext(lateDay - day);
                        againHour = ColdNext(againDay == lateDay ? DeliveryDayRules.DeliveryHour : 24);
                    }
                    if (across && day == againDay && hour == againHour)
                    {
                        int pick = ColdNext(2) == 0 ? DeliveryDayRules.Every : DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)];
                        crossed |= DaysChoose(order, state, place, pick, day, hour) && carry > 0;
                    }
                    if (delays > 0 && day == delayDay && hour == delayHour && day < 7 * weeks - 4)
                    {
                        // Put off once, or again before it came, three days at a time and never for a week on end (an order put off that long brings its last
                        // week's parts and no more, DeliveryDayRules.LateMost, which the rules' own check shows).
                        for (int row = 1 + ColdNext(3); row > 0; row--)
                        {
                            LateOrder waits = DeliveryDayRules.LateOf(state.Late, place, Seller);
                            if ((waits != null && waits.Day >= 1 && waits.Day - waits.Due >= DeliveryDayRules.LateMost - 2) || !DaysDelay(order, state, place, day, hour))
                            {
                                break;
                            }
                        }
                        delays--;
                        delayDay = day + 1 + ColdNext(12);
                        delayHour = ColdNext(24);
                    }
                }
            }
            if (total != (long)weeks * amount || carry != 0)
            {
                wrong = exact ? "run " + run + ": " + total + " of " + ((long)weeks * amount) + " in all, " + carry + " still owed" : wrong;
                exact = false;
            }
            positive &= !order.Negative && order.Amount == amount;
        }
        Check(exact, "delivery days with a late supplier and a stopped hour: what comes at an 08:00 is that day's part and every part put off before it, and over the weeks "
                     + "the order brings its amount for every week exactly, nothing lost and nothing twice (400 runs of 12 weeks; wrong: " + wrong + ")");
        Check(_daysHeld > 1000 && _daysBack == _daysHeld,
            "delivery days and the hour watch: every amount held is counted as put back, also one the watch's own hold of the same line has put back first, so the log's line of "
            + "the morning says PASS (" + _daysBack + " of " + _daysHeld + ")");
        Check(noted && late && lateMonday && crossed && stopped && both && hours && ahead && whole && positive,
            "delivery days with a late supplier and a stopped hour: a part not brought on its day always has its note; parts came late, on a Monday too, were brought by the "
            + "hour watch when the game's hour stopped, late ones among them; nothing comes outside 08:00, no order's day is in the past, and the standing amount is whole "
            + "after every hour with the hour watch's own hold on or off and in either order of the handlers");
        Check(managed && looks > 2000 && partLooks > 1000,
            "delivery days and the mod's managers: what a manager reads on a Sunday noon as come since the last look (the parts counted by the week, or the game's counts of this week and last "
            + "at a place on Monday alone) is what came, late parts included, with the hour watch's hold on or off, in every week whose hours ran (" + looks + " looks, "
            + partLooks + " of them at a place in parts)");
    }

    // The mod's managers set the week's amount of a place's orders (Economy/Company): what they read at a place with chosen days, and how much of goods that spoil
    // soon they may order there.
    private static void DeliveryManagers()
    {
        Check(ManagerRules.DeliveredInParts(1, 14, 12, 500, 40) == 540 && ManagerRules.DeliveredInParts(1, 14, 8, 500, 0) == 500 && ManagerRules.DeliveredInParts(1, 15, 7, 500, 0) == 500
              && ManagerRules.DeliveredInParts(1, 14, 7, 500, 0) == -1 && ManagerRules.DeliveredInParts(1, 13, 12, 500, 0) == -1 && ManagerRules.DeliveredInParts(0, 9, 12, 500, 0) == -1
              && ManagerRules.DeliveredInParts(2, 14, 12, 500, 0) == -1 && ManagerRules.DeliveredInParts(1, 14, 12, -3, -5) == 0,
            "delivery days and the mod's managers: where a place's orders come on several days, what came since a look is the week's parts and what else was ordered this week, known only where "
            + "the look was made after the last delivery hour of the week before; else the use is not known until the Sunday after");
        // The case: a manager appointed on a Tuesday at a place with deliveries every day, the hour watch's hold on. The game's counts of the order have none of the parts, so the use would
        // read as nothing; the parts counted by the week do not say how many came before the look.
        var order = new GameOrder { Next = 8, Amount = 700 };
        var state = new ColdState();
        state.Days["Main%20St~3"] = new DayPlan { Mask = 127, Old = 127 };
        bool whole = true;
        int lookWeek = 0, came = 0, sunday = 0, read = 0, after = 0;
        for (int day = 8; day <= 21; day++)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                int got = DaysGameHour(order, state, "Main%20St~3", day, hour, ref whole, new HourMode { Watch = true });
                came += day > 9 && day <= 14 ? got : 0;
                if (day == 9 && hour == 12)
                {
                    lookWeek = Math.Max(0, order.ThisWeek);
                }
                if ((day == 14 || day == 21) && hour == 12)
                {
                    int parts = state.CameIn("Main%20St~3", Seller, OrderGoods, HourRules.LatestMonday(day, hour)), from = day == 14 ? 9 : 14;
                    int told = ManagerRules.DeliveredInParts(ManagerRules.Turns(from, 12, day, hour), from, 12, parts, order.ThisWeek);
                    read = day == 14 ? ManagerRules.Delivered(ManagerRules.Turns(9, 12, 14, 12), lookWeek, order.LastWeek, order.ThisWeek) : read;
                    sunday = day == 14 ? told : sunday;
                    after = told;
                }
            }
        }
        Check(came == 500 && read == 0 && sunday == -1 && after == 700 && whole,
            "delivery days and the mod's managers: five parts of 100 came since a Tuesday's look and the game's counts say none, so that Sunday the manager leaves the "
            + "order as it is, and the Sunday after it reads the week's 700 and sets it");
        Check(SpoilRules.OrderCap(2000, 4, 1) == SpoilRules.OrderCap(2000, 4) && SpoilRules.OrderCap(2000, 4, 0) == 8 && SpoilRules.OrderCap(2000, 4, 3) == 24
              && SpoilRules.OrderCap(2000, 4, 7) == 56 && SpoilRules.OrderCap(2000, 90, 7) == int.MaxValue && SpoilRules.OrderCap(2000, 0, 7) == int.MaxValue
              && SpoilRules.OrderCap(int.MaxValue, 7, 1000) == int.MaxValue && SpoilRules.OrderCap(-1, 4, 3) == int.MaxValue,
            "delivery days and the mod's managers: of goods that spoil soon a manager orders no more than sells before they spoil for each delivery, so a week's order "
            + "that comes on three days may be three times as much, and goods that keep are not held back, as before");
        string decide = ModSource(@"Economy\Company\CompanyDirector.ManagerDecisions.cs"), bridges = ModSource(@"Economy\Company\CompanyGame.cs");
        string stock = MemberText(decide, "private void DecideStock(ManagedPlace mp, int skill, int review, string who, int day, int hour)");
        string wired = ModSource(@"Wiring\Wiring.LogisticsLinks.cs");
        Check(stock.Contains("int partsNow = CompanyBridges.OrderDaysAt(reg, day), partsNext = CompanyBridges.OrderDaysAt(reg, day + 1);")
              && stock.Contains("int came = partsNow > 1 ? ManagerRules.DeliveredInParts(turns, m.SnapDay, m.SnapHour, CompanyBridges.PartsCameOf(c, name), line.amountOrderedThisWeek)")
              && stock.Contains(": ManagerRules.Delivered(turns, snap.Week, line.amountOrderedLastWeek, line.amountOrderedThisWeek);")
              && bridges.Contains("public static Func<DeliveryContract, string, int> PartsCame;") && wired.Contains("CompanyBridges.PartsCame = null;")
              && wired.Contains("CompanyBridges.PartsCame = (order, item) => LogisticsDirector.Instance != null ? LogisticsDirector.Instance.PartsCame(order, item) : 0;")
              && stock.Contains("int cap = SpoilRules.OrderCap(use, keeps, partsNext);")
              && bridges.Contains("public static Func<BuildingRegistration, int, int> OrderDays;")
              && MemberText(bridges, "internal static int OrderMaskAt(BuildingRegistration reg, int day)").Contains("DeliveryDayRules.MaskFor(OrderDays != null && reg != null ? OrderDays(reg, day) : 0)")
              && bridges.Contains("internal static int OrderDaysAt(BuildingRegistration reg, int day) => DeliveryDayRules.Count(OrderMaskAt(reg, day));")
              && DeliveryDayRules.Count(DeliveryDayRules.MaskFor(0)) == 1 && DeliveryDayRules.Count(DeliveryDayRules.Weekly) == 1,
            "delivery days and the mod's managers, wiring: the manager's stock decision asks the days in force this week (what it can read) and next week (what it may "
            + "order), and with delivery days off or not wired it is one delivery a week, as before");
    }

    // An importer's partnership brings every product at once, to the warehouse or factory each is assigned to (ImportPartnership.DoDeliveries, build 3682; the amounts
    // are never written by the game): it follows the days of all its places, and each place gets its own part on its own days only.
    private static void DeliveryImports()
    {
        const string a = "North~1", b = "South~2";
        int[] amount = { 700, 300 };
        bool union = true, sums = true, apart = false;
        foreach (int other in new[] { 0, 21, 127 })   // the second place: no choice (the game's Monday), Monday, Wednesday and Friday, every day
        {
            var state = new ColdState();
            state.Days[a] = new DayPlan { Mask = 9, Old = 9 };
            if (other != 0)
            {
                state.Days[b] = new DayPlan { Mask = other, Old = other };
            }
            int next = 1;
            var week = new int[2];
            for (int day = 1; day <= 28; day++)
            {
                // before the game's hour (hour 7 is passed for the game's own 08:00): the union of the places' days is written, and each product held to its part
                var masks = new int[DeliveryDayRules.Ahead];
                bool chosen = false;
                foreach (string place in new[] { a, b })
                {
                    for (int i = 0; i < masks.Length; i++)
                    {
                        int mask = state.MaskAt(place, day + i);
                        chosen |= mask != 0;
                        masks[i] |= DeliveryDayRules.MaskFor(mask);
                    }
                }
                next = chosen ? DeliveryDayRules.Written(masks, next, day, DeliveryDayRules.DeliveryHour - 1) : next;
                int first = DeliveryDayRules.MaskFor(state.MaskAt(a, day)), second = DeliveryDayRules.MaskFor(state.MaskAt(b, day));
                union &= (next == day) == (DeliveryDayRules.On(first, day) || DeliveryDayRules.On(second, day));
                if (next == day)
                {
                    next = DeliveryDayRules.NextMonday(day);   // the game's own
                    int partA = DeliveryDayRules.On(first, day) ? DeliveryDayRules.Part(amount[0], first, day) : 0;   // LogisticsGame.HoldOrders: none for a place whose days do not have today
                    int partB = DeliveryDayRules.On(second, day) ? DeliveryDayRules.Part(amount[1], second, day) : 0;
                    week[0] += partA;
                    week[1] += partB;
                    apart |= (partA == 0) != (partB == 0);
                }
                next = chosen ? DeliveryDayRules.Written(masks, next, day, DeliveryDayRules.DeliveryHour) : next;
                if (DeliveryDayRules.Weekday(day) == 6)
                {
                    sums &= week[0] == amount[0] && week[1] == amount[1];
                    week[0] = week[1] = 0;
                }
            }
        }
        Check(union && sums && apart, "delivery days, importers: a partnership that brings goods to two places comes on the days of either and on no other, each place gets its own part "
                                      + "on its own days only (nothing on the other's), and every week each gets its own amount exactly");
    }

    private static void DeliveryRouteDays()
    {
        var hours = new List<int>();
        int monday = 8 * TripRules.DayMinutes;
        Check(TripRules.Next(monday + 7 * 60, 6, 2, 8, hours, 9) == monday + 14 * 60 && TripRules.Next(monday + 14 * 60, 6, 2, 8, hours, 9) == 11 * TripRules.DayMinutes + 6 * 60
              && TripRules.Next(monday + 14 * 60, 6, 2, 8, hours, DeliveryDayRules.Every) == 9 * TripRules.DayMinutes + 6 * 60
              && TripRules.Next(monday + 14 * 60, 6, 2, 8, hours, 0) == 9 * TripRules.DayMinutes + 6 * 60
              && TripRules.Next(monday + 14 * 60, 6, 2, 8, hours, DeliveryDayRules.Weekly) == 15 * TripRules.DayMinutes + 6 * 60
              && TripRules.Next(monday + 14 * 60, 6, 2, 8, hours) == 9 * TripRules.DayMinutes + 6 * 60,
            "route days: a route departs at its hours on its days only (after Monday's last run, Thursday for Monday and Thursday, the next Monday for Monday alone), "
            + "and every day where no day is set, as before");
        bool days = true;
        foreach (int mask in DeliveryDayRules.Presets)
        {
            for (int run = 0; run < 200; run++)
            {
                int after = TripRules.DayMinutes + ColdNext(60 * TripRules.DayMinutes), first = ColdNext(24), runs = 1 + ColdNext(4), gap = 2 + ColdNext(11);
                int at = TripRules.Next(after, first, runs, gap, hours, mask);
                days &= at > after && at <= after + 8 * TripRules.DayMinutes && DeliveryDayRules.On(mask, at / TripRules.DayMinutes) && hours.Contains(at % TripRules.DayMinutes / 60)
                        && at % 60 == 0;
            }
        }
        Check(days, "route days: the next departure is always after now, within eight days, on a day of the route and at one of its hours, for every choice of days");

        var s = new TripState();
        RouteTimes r = s.Route("plan2");
        r.First = 6;
        r.Runs = 2;
        r.Gap = 8;
        r.Last = 59400;
        r.Set = true;
        string every = TripStore.Write(s);
        r.Days = 9;
        string chosen = TripStore.Write(s);
        TripState back = TripStore.Read(chosen), old = TripStore.Read("v=1^R|plan2|6|2|8|59400|1");
        Check(every.Contains("^R|plan2|6|2|8|59400|1") && !every.Contains("^R|plan2|6|2|8|59400|1|") && chosen.Contains("^R|plan2|6|2|8|59400|1|9") && back != null
              && back.Routes["plan2"].Days == 9 && TripStore.Write(back) == chosen && old != null && old.Routes["plan2"].Days == DeliveryDayRules.Every && old.Routes["plan2"].Gap == 8
              && TripStore.Read("v=1^R|plan2|6|2|8|59400|1|0") == null && TripStore.Read("v=1^R|plan2|6|2|8|59400|1|128") == null
              && TripStore.Read("v=1^R|plan2|6|2|8|59400|1|x") == null,
            "route days' save: a route's days are written only when they are not every day, so a save from before reads as every day and writes the line it had; days out of range read as none");
    }

    private static void PlannerRules()
    {
        var ring = new WeekRing();
        ring.Add(18, 30);
        ring.Add(19, 50);
        ring.Add(20, 99);   // today: not a completed day
        int rate = SpoilPlanRules.RateMilli(ring, 20, out int days);
        var one = new WeekRing();
        one.Add(19, 50);
        int tooFew = SpoilPlanRules.RateMilli(one, 20, out int oneDay);
        ring.Add(17, 0);
        int withNone = SpoilPlanRules.RateMilli(ring, 20, out int three);
        ring.Add(9, 1000);   // eleven days ago: out of the days looked at
        int stale = SpoilPlanRules.RateMilli(ring, 20, out int still);
        var idle = new WeekRing();
        idle.Add(18, 0);
        idle.Add(19, 0);
        var edge = new WeekRing();
        edge.Add(13, 7);
        edge.Add(14, 7);
        Check(rate == 40000 && days == 2 && tooFew == -1 && oneDay == 1 && withNone == 26666 && three == 3 && stale == 26666 && still == 3 && SpoilPlanRules.RateMilli(null, 20, out int _) == -1
              && SpoilPlanRules.RateMilli(idle, 20, out int idleDays) == 0 && idleDays == 2 && SpoilPlanRules.RateMilli(edge, 20, out int week) == 7000 && week == 2
              && SpoilPlanRules.RateMilli(edge, 21, out int past) == -1 && past == 1,
            "the planner's rate: the pieces used a day over the completed days of the last week, a day of no use counting as a day, known from two days on, today and days more than "
            + "a week back left out");
        var used = new Dictionary<string, WeekRing> { { "fresh", ring }, { "gone", new WeekRing() }, { "old", new WeekRing() } };
        used["old"].Add(13, 40);
        var scratch = new List<string> { "left over" };
        Check(SpoilPlanRules.Known(ring, 20) && !SpoilPlanRules.Known(used["old"], 20) && SpoilPlanRules.Known(used["old"], 19) && !SpoilPlanRules.Known(null, 20)
              && SpoilPlanRules.Forget(used, 20, scratch) == 2 && used.Count == 1 && used.ContainsKey("fresh") && scratch.Count == 0,
            "the planner's rate: a product not looked at for a week has no rate left, and its week of use goes at the place's turn of the day");

        var batch = new List<Cohort> { new Cohort(10, 100) };
        bool simple = SpoilPlanRules.Doomed(batch, 4, 0, 0, 10, 20000, out int first) == 20 && first == 4 && SpoilPlanRules.Doomed(batch, 4, 0, 0, 10, 25000, out int inTime) == 0
                      && inTime == -1 && SpoilPlanRules.Doomed(batch, 4, 0, 0, 10, 0, out int allFirst) == 100 && allFirst == 4 && SpoilPlanRules.Doomed(batch, 4, 0, 0, 10, -1, out int _) == 0
                      && SpoilPlanRules.Doomed(batch, 4, 0, 0, 13, 20000, out int tonight) == 80 && tonight == 1 && SpoilPlanRules.Doomed(null, 4, 0, 0, 10, 20000, out int _) == 0
                      && SpoilPlanRules.Doomed(batch, 0, 0, 0, 10, 0, out int _) == 0;
        var two = new List<Cohort> { new Cohort(10, 50), new Cohort(12, 50) };
        bool queued = SpoilPlanRules.Doomed(two, 4, 0, 0, 12, 20000, out int soon) == 20 && soon == 2;   // ten of the first batch, and ten of the second: those thrown out are not in its way
        bool cold = SpoilPlanRules.Doomed(batch, 4, 8, 100, 10, 12500, out int _) == 0 && SpoilPlanRules.Doomed(batch, 4, 8, 60, 10, 10000, out int coldFirst) == 20 && coldFirst == 8
                    && SpoilPlanRules.Doomed(batch, 4, 8, 0, 10, 10000, out int _) == 60;
        Check(simple && queued && cold,
            "the planner: 100 pieces that keep four days at 20 used a day leave 20 to spoil, in four days; none at 25 a day; all of them when none is used; nothing while the rate is "
            + "not known; a second batch is not held up by pieces thrown out before it; pieces kept cold count by their longer life");

        // Against a count day by day: the day's use from the oldest, then the turn of the day throwing out what is past its life.
        bool exact = true;
        string wrong = "none";
        var batches = new List<Cohort>();
        var left = new List<int>();
        var expires = new List<int>();
        for (int run = 0; run < 3000 && exact; run++)
        {
            batches.Clear();
            int today = 20 + ColdNext(10), life = 1 + ColdNext(8), coldLife = life + ColdNext(12), use = ColdNext(run % 4 == 0 ? 8 : 90), count = 1 + ColdNext(4), day = today - ColdNext(life + 2);
            int total = 0;
            for (int i = 0; i < count; i++)
            {
                batches.Add(new Cohort(day, 1 + ColdNext(120)));
                total += batches[i].Count;
                day = Math.Min(today, day + ColdNext(3));
            }
            int chilled = ColdNext(3) == 0 ? 0 : ColdNext(total + 20), warm = Math.Max(0, total - chilled), seen = 0;
            left.Clear();
            expires.Clear();
            for (int i = 0; i < count; i++)
            {
                int inWarm = Math.Max(0, Math.Min(batches[i].Count, warm - seen));
                left.Add(inWarm);
                expires.Add(Math.Max(0, batches[i].Day + life - today));
                left.Add(batches[i].Count - inWarm);
                expires.Add(Math.Max(0, batches[i].Day + coldLife - today));
                seen += batches[i].Count;
            }
            int thrown = 0, soonest = -1;
            for (int turn = 0; turn <= 40; turn++)
            {
                int need = turn == 0 ? 0 : use;   // a day's use before each turn of the day
                for (int i = 0; i < left.Count && need > 0; i++)
                {
                    int take = Math.Min(need, left[i]);
                    left[i] -= take;
                    need -= take;
                }
                for (int i = 0; i < left.Count; i++)
                {
                    if (expires[i] == turn && left[i] > 0)
                    {
                        thrown += left[i];
                        soonest = soonest < 0 ? turn : soonest;
                        left[i] = 0;
                    }
                }
            }
            int doomed = SpoilPlanRules.Doomed(batches, life, coldLife, chilled, today, use * 1000L, out int firstTurn);
            if (doomed != thrown || firstTurn != soonest)
            {
                exact = false;
                wrong = "run " + run + ": " + doomed + " in " + firstTurn + " against " + thrown + " in " + soonest;
            }
        }
        Check(exact, "the planner: what it says will spoil, and how soon, is what a count day by day throws out, with batches of several days and a part kept cold "
                     + "(3,000 stocks; wrong: " + wrong + ")");

        Check(SpoilPlanRules.Safe(40000, 4) == 160 && SpoilPlanRules.Safe(100, 4) == 1 && SpoilPlanRules.Safe(0, 4) == 0 && SpoilPlanRules.Safe(40000, 0) == 0
              && SpoilPlanRules.PerDelivery(40000, 4, 7) == 160 && SpoilPlanRules.PerDelivery(40000, 4, 3) == 120 && SpoilPlanRules.PerDelivery(40000, 0, 3) == 120
              && SpoilPlanRules.PerDelivery(0, 4, 3) == 0 && SpoilPlanRules.PerDelivery(50, 4, 1) == 1,
            "the planner: the most worth holding is what is used in the days the goods keep, and the most a delivery should bring what is used before they spoil or the next one comes");
        Check(SpoilPlanRules.PerWeek(100000, 4, 1) == 400 && SpoilPlanRules.PerWeek(100000, 4, 9) == 700 && SpoilPlanRules.PerWeek(100000, 2, 9) == 400
              && SpoilPlanRules.PerWeek(100000, 2, 127) == 700 && SpoilPlanRules.PerWeek(100000, 30, 1) == 700 && SpoilPlanRules.PerWeek(0, 4, 9) == 0
              && SpoilPlanRules.PerWeek(10, 4, 0) == 1,
            "the planner: 100 used a day of goods that keep four days are worth 400 a week on Monday alone and the whole week's 700 on Monday and Thursday, so more delivery days "
            + "let a place order all it uses");
    }

    private static void ColdStoreSave()
    {
        var s = new ColdState();
        s.Rooms["Main%20St~3"] = new ColdRoom { Size = 2, Frozen = true, Built = 30, Serviced = 44, BrokenUntil = 47, Told = 44, Paid = 45, Failed = 44 };
        s.Rooms["Side|St~1"] = new ColdRoom { Size = 4, Built = 12, Serviced = 12, Paid = 45 };
        s.Rooms["Gone~9"] = new ColdRoom();   // no size: not a room
        s.Days["Main%20St~3"] = new DayPlan { Mask = 31, Old = 9, From = 50 };
        s.Days["Shop^St~7"] = new DayPlan { Mask = 127, Old = 127, Past = 9, Since = 43 };
        s.Late.Add(new LateOrder { Place = "Shop^St~7", Seller = "Whole|sale~2", Due = 49, Day = 50 });
        s.Late.Add(new LateOrder { Place = "Main%20St~3", Seller = "Wholesale~9", Due = 47, Day = 50 });
        s.Late.Add(new LateOrder { Place = "Main%20St~3", Seller = "Gone~1", Due = 44, Day = 0 });   // of no delivery any more: not written
        string line = ColdStore.Write(s);
        ColdState back = ColdStore.Read(line);
        ColdRoom room = back != null && back.Rooms.TryGetValue("Main%20St~3", out ColdRoom found) ? found : null;
        Check(back != null && ColdStore.Write(back) == line && back.Rooms.Count == 2 && room != null && room.Size == 2 && room.Frozen && room.Built == 30 && room.Serviced == 44
              && room.BrokenUntil == 47 && room.Told == 44 && room.Paid == 45 && room.Failed == 44 && room.Looked == -1 && !room.Cut && back.Rooms["Side|St~1"].Size == 4
              && !back.Rooms["Side|St~1"].Frozen && back.Room("Gone~9") == null && back.Days.Count == 2 && back.Days["Main%20St~3"].Mask == 31 && back.Days["Main%20St~3"].Old == 9
              && back.Days["Main%20St~3"].From == 50 && back.Days["Shop^St~7"].Mask == 127 && back.MaskAt("Main%20St~3", 49) == 9 && back.MaskAt("Main%20St~3", 50) == 31
              && back.MaskAt("Nowhere~1", 50) == 0 && back.MaskAt(null, 50) == 0 && back.Plan("Nowhere~1") == null && back.Late.Count == 2
              && back.Late[0].Place == "Main%20St~3" && back.Late[0].Seller == "Wholesale~9" && back.Late[0].Due == 47 && back.Late[0].Day == 50
              && back.Late[1].Place == "Shop^St~7" && back.Late[1].Seller == "Whole|sale~2" && back.Late[1].Due == 49 && line.EndsWith("^L|Shop%5ESt~7|Whole%7Csale~2|49|50")
              && !line.Contains("Gone~1") && line.Contains("^D|Main%2520St~3|31|9|50^") && line.Contains("^D|Shop%5ESt~7|127|127|0|9|43^") && back.Days["Main%20St~3"].Since == 0
              && back.MaskAt("Shop^St~7", 42) == 9 && back.MaskAt("Shop^St~7", 43) == 127 && back.Rests == 0,
            "cold store's save: every room, every place's choice of days and every delivery put off read back to the same line, their marks escaped, a room of no size and a "
            + "note of no delivery left out, the days before the last choice written only where they are kept, what is not saved read again");
        s.Rests = 57;
        string off = ColdStore.Write(s);
        ColdState resting = ColdStore.Read(off);
        Check(off == line + "^O|57" && resting != null && resting.Rests == 57 && ColdStore.Write(resting) == off && !resting.Rest(51, 9) && resting.Late.Count == 2 && resting.Resume(58, 9) == 2
              && resting.Rests == 0 && resting.Plan("Shop^St~7").From == 64 && resting.MaskAt("Shop^St~7", 63) == 1 && resting.MaskAt("Shop^St~7", 64) == 127 && resting.Resume(58, 9) == -1,
            "cold store's save: days that stood off the orders when the save was made are known by their Monday, so a load takes them up again as the option's switch does");
        s.Rests = 0;
        var other = new ColdState();
        other.Days["Shop^St~7"] = new DayPlan { Mask = 127, Old = 127, Past = 9, Since = 43 };
        other.Days["Main%20St~3"] = new DayPlan { Mask = 31, Old = 9, From = 50 };
        other.Rooms["Side|St~1"] = new ColdRoom { Size = 4, Built = 12, Serviced = 12, Paid = 45 };
        other.Rooms["Main%20St~3"] = new ColdRoom { Size = 2, Frozen = true, Built = 30, Serviced = 44, BrokenUntil = 47, Told = 44, Paid = 45, Failed = 44 };
        other.Late.Add(new LateOrder { Place = "Main%20St~3", Seller = "Wholesale~9", Due = 47, Day = 50 });
        other.Late.Add(new LateOrder { Place = "Shop^St~7", Seller = "Whole|sale~2", Due = 49, Day = 50 });
        ColdState before = ColdStore.Read(null), empty = ColdStore.Read("");
        Check(ColdStore.Write(other) == line && before != null && before.Rooms.Count == 0 && before.Days.Count == 0 && before.Late.Count == 0 && empty != null && empty.Rooms.Count == 0
              && ColdStore.Write(before) == "v=" + ColdStore.Version && ColdStore.Read("v=" + ColdStore.Version) != null,
            "cold store's save: the same state writes the same line whatever order it was made in; a save from before has no line, so no rooms and the game's own Monday");
        Check(ColdStore.Read("v=" + (ColdStore.Version + 1) + "^D|a|9|1|8") == null && ColdStore.Read("v=1^X|a") == null && ColdStore.Read("v=1^C|a|5|0|1|1|0|0|1|0") == null
              && ColdStore.Read("v=1^C|a|0|0|1|1|0|0|1|0") == null && ColdStore.Read("v=1^C|a|1|2|1|1|0|0|1|0") == null && ColdStore.Read("v=1^C|a|1|0|1|1|0|0|1") == null
              && ColdStore.Read("v=1^C|a|1|0|1|1|0|0|1|0") != null && ColdStore.Read("v=1^D|a|0|1|8") == null && ColdStore.Read("v=1^D|a|9|128|8") == null
              && ColdStore.Read("v=1^D|a|9|1|-1") == null && ColdStore.Read("v=1^D|a|9|1") == null && ColdStore.Read("v=1^D|a|9|1|8") != null
              && ColdStore.Read("v=1^D|a|9|1|8|127|1") != null && ColdStore.Read("v=1^D|a|9|1|8|127") == null && ColdStore.Read("v=1^D|a|9|1|8|128|1") == null
              && ColdStore.Read("v=1^D|a|9|1|8|127|0") == null && ColdStore.Read("v=1^O|8") != null && ColdStore.Read("v=1^O|0") == null && ColdStore.Read("v=1^O") == null
              && ColdStore.Read("v=1^L|a|b|8|9") != null && ColdStore.Read("v=1^L|a|b|9|8") == null && ColdStore.Read("v=1^L|a|b|0|9") == null && ColdStore.Read("v=1^L|a||8|9") == null
              && ColdStore.Read("v=1^L|a|b|8") == null && ColdStore.Read("v=1^D|a|9|1|8").Late.Count == 0,
            "cold store's save: another version, an unknown record, a size, a mask or a day out of range and a record cut short all read as unreadable, so the line is kept as it was; "
            + "a line with no delivery put off reads as it did");

        // The planner's weeks of use in the spoilage line: a day of no use is kept, and a line from before has none.
        var spoil = new SpoilState { Told = 30 };
        SpoilPlace p = spoil.Place("Main%20St~3");
        SpoilRules.Add(p.Of("ba:itemname_milk"), 28, 12);
        p.Turned = 30;
        string without = SpoilStore.Write(spoil);
        p.UsedRing("ba:itemname_milk").Add(29, 14);
        p.UsedRing("ba:itemname_milk").Add(30, 0);
        p.UsedRing("ba:itemname_lettuce").Add(29, 0);   // held and not used: a rate of none, which is what the planner needs most
        p.UsedRing("never");                           // made and never stamped: not written
        string with = SpoilStore.Write(spoil);
        SpoilState again = SpoilStore.Read(with), old = SpoilStore.Read(without);
        Check(again != null && SpoilStore.Write(again) == with && Regex.Replace(with, @"\^U\|[^\^]*", string.Empty) == without && with.Contains("^U|Main%2520St~3|ba%3Aitemname_lettuce|")
              && with.Contains("^U|Main%2520St~3|ba%3Aitemname_milk|") && !with.Contains("never") && again.Places["Main%20St~3"].Used.Count == 2
              && SpoilPlanRules.RateMilli(again.Places["Main%20St~3"].Used["ba:itemname_milk"], 31, out int milkDays) == 7000 && milkDays == 2
              && SpoilPlanRules.RateMilli(again.Places["Main%20St~3"].Used["ba:itemname_lettuce"], 31, out int _) == -1 && old != null && old.Places["Main%20St~3"].Used.Count == 0
              && SpoilStore.Write(old) == without && SpoilStore.Read(without + "^U|Main%20St~3|x|1,2,3") == null,
            "spoilage's save: a product's week of use is a record of its own, so a line from before is the same line without them, reads as it did and writes the line it had; "
            + "a day of no use is kept, and a week never looked at is not written");
    }

    private static void ColdRivalCost()
    {
        int fast = SpoilRules.RivalFresh("ba:businesstype_fastfoodrestaurant");
        Check(fast == 650 && ColdRoomRules.RivalCold("ba:businesstype_fastfoodrestaurant") == 650 * ColdRoomRules.RivalPowerMille / 1000
              && ColdRoomRules.RivalCold("ba:businesstype_fruitandvegetablestore") == 16 && ColdRoomRules.RivalCold("ba:businesstype_coffeeshop") == 4
              && ColdRoomRules.RivalCold("ba:businesstype_clothingstore") == 0 && ColdRoomRules.RivalCold(null) == 0,
            "rivals' cold store: a rival that keeps fresh goods pays 1.8 per cent of its fresh sales for the electricity, a fast food restaurant 1.1 per cent of all it sells, "
            + "a shop with nothing fresh nothing");
        int day = 200000;
        Check(TripRules.RivalDay(day, 3000, 20, 40) == TripRules.RivalDay(day, 3000, 20, 40, 0) && TripRules.RivalDay(day, 3000, 20, 40, 11) == TripRules.RivalDay(day, 3000, 20, 40) + 2200
              && TripRules.RivalDay(day, 3000, 20, 40, -5) == TripRules.RivalDay(day, 3000, 20, 40)
              && TripRules.RivalDay(day, 3000, 400, 400, 400) == TripRules.RivalDay(day, 3000, 400, 400, 0),
            "rivals' cold store: the electricity is added to a rival's supply costs of the day, a share of its sales, within the same ceiling as before, and nothing while cold rooms are off");
        string rivals = ModSource(@"Economy\Logistics\LogisticsDirector.Rivals.cs");
        Check(rivals.Contains("int cold = _coldOn ? ColdRoomRules.RivalCold(r.businessTypeName) : 0;") && rivals.Contains("TripRules.RivalDay(day, trip, delay, spoil, cold)"),
            "rivals' cold store: the rival shops' daily books take the cost while cold rooms run, as the player's rooms pay theirs");
    }

    private static readonly string[] ColdKeys =
    {
        "reallife_cold_tab", "reallife_cold_none", "reallife_cold_head_plan", "reallife_cold_plan_off", "reallife_cold_plan_none", "reallife_cold_plan_unknown",
        "reallife_cold_plan_doomed", "reallife_cold_plan_when_tonight", "reallife_cold_plan_when_days", "reallife_cold_plan_ok", "reallife_cold_plan_more", "reallife_cold_plan_clear",
        "reallife_cold_plan_total", "reallife_cold_plan_stock", "reallife_cold_btn_send", "reallife_cold_btn_order", "reallife_cold_btn_room", "reallife_cold_fix_note",
        "reallife_cold_sent", "reallife_cold_sent_none", "reallife_cold_ordered", "reallife_cold_ordered_none", "reallife_cold_head_room", "reallife_cold_room_shop",
        "reallife_cold_room_off", "reallife_cold_room_none", "reallife_cold_room_state", "reallife_cold_room_cut", "reallife_cold_room_failed", "reallife_cold_room_service",
        "reallife_cold_room_overdue", "reallife_cold_room_next", "reallife_cold_room_note", "reallife_cold_btn_fit", "reallife_cold_btn_bigger", "reallife_cold_btn_smaller",
        "reallife_cold_btn_frozen", "reallife_cold_btn_chilled", "reallife_cold_btn_service", "reallife_cold_btn_remove", "reallife_cold_kind_chilled", "reallife_cold_kind_frozen",
        "reallife_cold_q_fit_title", "reallife_cold_q_fit_body", "reallife_cold_q_remove_title", "reallife_cold_q_remove_body", "reallife_cold_q_service_title",
        "reallife_cold_q_service_body", "reallife_cold_done", "reallife_cold_done_paid", "reallife_cold_refused_cash", "reallife_cold_refused_floor", "reallife_cold_refused_same",
        "reallife_cold_refused_off", "reallife_cold_failed", "reallife_cold_cut", "reallife_cold_head_days", "reallife_cold_days_off", "reallife_cold_days_orders",
        "reallife_cold_days_no_orders", "reallife_cold_days_from", "reallife_cold_days_next", "reallife_cold_btn_days", "reallife_cold_days_note", "reallife_cold_days_set",
        "reallife_cold_days_kept", "reallife_cold_days_p0", "reallife_cold_days_p1", "reallife_cold_days_p2", "reallife_cold_days_p3", "reallife_cold_days_p4",
        "reallife_cold_trips_note", "reallife_trips_covers_head", "reallife_trips_covers", "reallife_trips_days", "reallife_cold_door_button", "reallife_cold_door_none",
        "reallife_cold_door_room", "reallife_cold_door_cut", "reallife_cold_door_failed", "reallife_cold_enabled", "reallife_cold_fridges", "reallife_days_enabled",
        "reallife_cold_test", "reallife_cold_test_done", "reallife_cold_test_off", "reallife_opt_tip_living_cold_rooms", "reallife_opt_tip_living_cold_fridges",
        "reallife_opt_tip_living_delivery_days", "reallife_transaction_cold_power", "reallife_transaction_cold_power_label", "reallife_transaction_cold_service",
        "reallife_transaction_cold_service_label", "reallife_transaction_cold_fit", "reallife_transaction_cold_fit_label", "reallife_meta_title_coldstore",
        "reallife_guide_coldstore_about", "reallife_guide_coldstore", "reallife_cold_days_guest", "reallife_gp_aside_orders", "reallife_contract_part_cold_tab",
        "reallife_rota_lift_order_days", "reallife_rota_lift_second_days"
    };

    // The texts shown as a notice (a toast holds about 240 characters, before its names are filled in).
    private static readonly string[] ColdNotices =
    {
        "reallife_cold_failed", "reallife_cold_cut", "reallife_cold_days_set", "reallife_cold_days_kept", "reallife_cold_sent", "reallife_cold_sent_none", "reallife_cold_ordered",
        "reallife_cold_ordered_none", "reallife_cold_done", "reallife_cold_done_paid", "reallife_cold_refused_cash", "reallife_cold_refused_floor", "reallife_cold_refused_same",
        "reallife_cold_refused_off", "reallife_cold_test_done", "reallife_cold_test_off"
    };

    private static readonly Regex ColdMark = new Regex(@"\{[^{}]*\}|</?[a-zA-Z][^<>]*>", RegexOptions.Compiled);

    private static string ColdMarks(string text)
    {
        var marks = new List<string>();
        foreach (Match m in ColdMark.Matches(text ?? string.Empty))
        {
            marks.Add(m.Value);
        }
        marks.Sort(StringComparer.Ordinal);
        return string.Join(" ", marks) + " |" + (text ?? string.Empty).Split('\n').Length;
    }

    private static void ColdStoreTexts()
    {
        Check(AllIn(ColdKeys, out string missing) && ColdKeys.Length == 103, "cold store texts: every one of the 103 keys in English, Portuguese and Chinese (" + missing + ")");
        Dictionary<string, string> en = LocaleFile("en"), pt = LocaleFile("pt"), zh = LocaleFile("zh-cn");
        string differs = "none", tooLong = "none", dashed = "none";
        foreach (string key in ColdKeys)
        {
            if (!en.TryGetValue(key, out string text) || !pt.TryGetValue(key, out string inPt) || !zh.TryGetValue(key, out string inZh))
            {
                continue;
            }
            if (ColdMarks(text) != ColdMarks(inPt) || ColdMarks(text) != ColdMarks(inZh))
            {
                differs = key;
            }
            foreach (string one in new[] { text, inPt, inZh })
            {
                if (one.Contains("\u2014") || one.Contains("\u2013") || one.Contains(" - ") || one.Contains("!") || one.Contains("\uFF01"))
                {
                    dashed = key;
                }
                if (Array.IndexOf(ColdNotices, key) >= 0 && one.Length > 240)
                {
                    tooLong = key;
                }
            }
        }
        Check(differs == "none", "cold store texts: each text names the same things and has the same lines in the three languages (differs: " + differs + ")");
        Check(tooLong == "none" && dashed == "none",
            "cold store texts: every notice fits a toast in the three languages, and no text has a dash as punctuation or an exclamation mark (too long: " + tooLong + ", marked: " + dashed + ")");

        string[] labels = { "reallife_cold_enabled", "reallife_cold_fridges", "reallife_days_enabled" };
        string[] tips = { "reallife_opt_tip_living_cold_rooms", "reallife_opt_tip_living_cold_fridges", "reallife_opt_tip_living_delivery_days" };
        bool worded = true;
        foreach (string key in labels)
        {
            string label = en.TryGetValue(key, out string l) ? l : string.Empty;
            worded &= label.Length > 0 && label.Length <= OptionsWording.LabelChars && OptionsWording.WordCount(label) <= OptionsWording.LabelWords && !label.EndsWith(".", StringComparison.Ordinal)
                      && OptionsWording.FirstBanned(label) == null;
        }
        foreach (string key in tips)
        {
            string tip = en.TryGetValue(key, out string t) ? t : string.Empty;
            worded &= tip.Length > 0 && tip.Length <= OptionsWording.TipChars && OptionsWording.WordCount(tip) <= OptionsWording.TipWords && tip.EndsWith(".", StringComparison.Ordinal)
                      && OptionsWording.FirstBanned(tip) == null;
            worded &= pt.TryGetValue(key, out string tipPt) && tipPt.Length <= OptionsWording.TipChars && zh.TryGetValue(key, out string tipZh) && tipZh.Length <= OptionsWording.TipChars;
        }
        string test = en.TryGetValue("reallife_cold_test", out string button) ? button : string.Empty;
        worded &= test.Length > 0 && test.Length <= OptionsWording.TestChars && OptionsWording.WordCount(test) <= OptionsWording.TestWords && !test.StartsWith("Test", StringComparison.Ordinal)
                  && char.IsUpper(test[0]) && OptionsWording.FirstBanned(test) == null;
        Check(worded, "cold store texts: the three options' labels and sentences and the test's button keep to the options page's lengths and words");

        // The Guide page: every figure it names is filled by the feature's entry and every figure of the entry is named, and every name in bold is a text of the mod.
        string guide = en.TryGetValue("reallife_guide_coldstore", out string g) ? g : string.Empty, entry = ModSource(@"Economy\Logistics\ColdGuide.cs");
        bool facts = guide.Length > 0;
        int named = 0;
        foreach (Match m in Regex.Matches(guide, @"\{([a-z_0-9]+)\}"))
        {
            named++;
            facts &= entry.Contains(".Fact(\"" + m.Groups[1].Value + "\"");
        }
        int filled = 0;
        foreach (Match m in Regex.Matches(entry, "\\.Fact\\(\"([a-z_0-9]+)\""))
        {
            filled++;
            facts &= guide.Contains("{" + m.Groups[1].Value + "}");
            facts &= pt["reallife_guide_coldstore"].Contains("{" + m.Groups[1].Value + "}") && zh["reallife_guide_coldstore"].Contains("{" + m.Groups[1].Value + "}");
        }
        Check(facts && filled == 28 && named >= filled, "cold store texts: the Guide page names every figure its entry fills, 28 of them, in the three languages, and fills every figure it names");
        string unknown = "none";
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> texts = LocaleFile(code);
            var values = new HashSet<string>(texts.Values, StringComparer.Ordinal);
            foreach (Match m in Regex.Matches(texts.TryGetValue("reallife_guide_coldstore", out string page) ? page : string.Empty, "<b>(.*?)</b>"))
            {
                if (!values.Contains(m.Groups[1].Value))
                {
                    unknown = code + " " + m.Groups[1].Value;
                }
            }
        }
        Check(unknown == "none" && guide.Contains("<b>" + en["reallife_cold_tab"] + "</b>") && guide.Contains("<b>" + en["reallife_days_enabled"] + "</b>")
              && guide.Contains("<b>" + en["reallife_cold_fridges"] + "</b>") && guide.Contains("<b>" + en["reallife_spoil_enabled"] + "</b>")
              && guide.Contains("<b>" + en["reallife_cold_btn_send"] + "</b>") && guide.Contains("<b>" + en["reallife_cold_btn_order"] + "</b>")
              && guide.Contains("<b>" + en["reallife_cold_btn_room"] + "</b>") && guide.Contains("<b>" + en["reallife_meta_title_utilities"] + "</b>"),
            "cold store texts: every name in bold on the Guide page is a text of the mod in its own language, the tab, the options and the three presses among them (not one: " + unknown + ")");
        Check(guide.Contains("# What trips cover") && guide.Contains("Orders from importers and wholesalers are not trips") && guide.Contains("The game gives a factory no wholesale deliveries")
              && guide.Contains("on Monday at {cs_delivery_hour}") && guide.Contains("from the next Monday") && guide.Contains("no sooner than tomorrow")
              && en["reallife_trips_covers"].Contains("an importer can deliver straight to a factory") && en["reallife_cold_trips_note"].Contains("not trips")
              && en["reallife_cold_trips_note"].Contains("at {hour}, on the days set here")
              && ModSource(@"Economy\Logistics\ColdPage.cs").Contains("Fill(\"reallife_cold_trips_note\", \"hour\", Ui.UiClock.Hour(DeliveryDayRules.DeliveryHour))")
              && guide.Contains("to warehouses, other factories and exporters") && en["reallife_trips_covers"].Contains("to warehouses, other factories and exporters")
              && en["reallife_cold_days_note"].Contains("The amount set on an order is the week's") && en["reallife_cold_days_note"].Contains("A choice counts from the next Monday")
              && guide.Contains("a day late comes with every part it was due") && guide.Contains("A manager who sets a place's stock orders sets the week's amount")
              && guide.Contains("delivery days wait for a guest") && en["reallife_cold_days_guest"].Contains("guest of a Going Public session")
              && en["reallife_gp_aside_orders"].StartsWith("off for a guest of a Going Public session", StringComparison.Ordinal),
            "cold store texts: the Guide, the route's page and the Cold store tab say what trips cover, that the game delivers orders on a Monday at 08:00 (on the player's clock), that an order's amount "
            + "is the week's and that a choice of days counts from the next Monday; the Guide says what a late delivery brings, what a manager sets and that a guest's "
            + "orders are the host's to deliver");
        string docs = File.Exists(DocsPath(@"features\cold-store.md")) ? File.ReadAllText(DocsPath(@"features\cold-store.md")) : string.Empty;
        Check(docs.Contains("living_cold_rooms") && docs.Contains("living_cold_fridges") && docs.Contains("living_delivery_days") && docs.Contains("reallife:coldstore")
              && docs.Contains("HandleWholesaleDeliveries") && docs.Contains("the next Monday") && docs.Contains("What cannot be shown without the game"),
            "cold store: the feature page names the three options and the save's line, how the game's own deliveries are followed, and what only the game can show");
    }

    // The places the feature hangs on, read as source: none of them can be run outside the game, so each is held to the line that makes it work.
    private static void ColdStoreWiring()
    {
        string director = ModSource(@"Economy\Logistics\LogisticsDirector.cs"), cold = ModSource(@"Economy\Logistics\LogisticsDirector.Cold.cs");
        string game = ModSource(@"Economy\Logistics\LogisticsGame.Cold.cs"), spoilGame = ModSource(@"Economy\Logistics\LogisticsGame.Spoil.cs");
        string page0 = ModSource(@"Economy\Logistics\ColdPage.cs");
        string hour = MemberText(director, "private void OnHour()"), ended = MemberText(director, "private void OnGameEvent(string gameEvent)");
        Check(hour.Contains("DaysHour(Save.Day, Save.Hour, true);") && hour.Contains("LogisticsGame.ReleaseOrders();") && ended.Contains("if (gameEvent != \"ba:gameevent_newhour\")")
              && ended.Contains("OrdersHourEnd();") && MemberText(director, "private void OnSave()").Contains("OrdersReleased(\"the save\");")
              && MemberText(director, "private void StandDown(string why)").Contains("OrdersReleased(\"standing down\");")
              && MemberText(director, "private void Slow()").Contains("OrdersReleased(\"the second after the hour\");") && director.Contains("_onEvent = Guard.Wrap<string>(OnGameEvent);"),
            "delivery days, wiring: the orders are held in the economy's hour, inside the game's own and before its deliveries, and put back at the game's end of that hour "
            + "(and only then: the game raises other events in the middle of a delivery), at the second after, at the save and at standing down, so no held amount is ever saved");
        string parts = ModSource(@"Economy\Logistics\LogisticsGame.Parts.cs"), hold = MemberText(parts, "public static int HoldOrders(");
        string daysHour = MemberText(cold, "private void DaysHour(int day, int hour, bool before)"), holdWhole = MemberText(parts, "private static void HoldContracts(");
        string holdImports = MemberText(parts, "private static void HoldImports(") + MemberText(parts, "private static int ReadImports("), release = MemberText(parts, "public static int ReleaseOrders()");
        Check(daysHour.Contains("if (_cold == null || (before && hour == 0))") && Occurs(cold, "DaysHour(") == 2 && Occurs(director, "DaysHour(") == 2,
            "delivery days, wiring: nothing of them is done in the midnight frame, the game's heaviest; the hour after it does the day's tidy");
        string moves = ModSource(@"Core\BusinessMoves.cs"), followed = MemberText(cold, "public int BusinessMoved(string from, string to, bool replaced)");
        Check(moves.Contains("Follow(\"delivery days\", () => LogisticsDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)")
              && followed.Contains("_cold.Moved(from, to, LogisticsGame.Day)") && !followed.Contains("Retarget")
              && InOrder(daysHour, "BusinessMoves.Settle();", "_cold.TidyLate(day, clock);", "LogisticsGame.Retarget(_maskAt, day, clock, _cold.Late);", "DaysTidy(day);", "LogisticsGame.HoldOrders("),
            "delivery days, wiring: a business the moving company moved has its days follow it before its orders are read at the new place, written by the hour's own look and never in "
            + "the telling (which may come inside the 08:00 hour, before its deliveries), and a place's record goes only after the writing");
        Check(daysHour.Contains("if (_cold.Days.Count == 0)") && daysHour.Contains("before && hour == DeliveryDayRules.DeliveryHour ? DeliveryDayRules.DeliveryHour - 1 : hour")
              && daysHour.Contains("LogisticsGame.HoldOrders(_maskAt, day, hour, LogisticsGame.HoldDue, _cold)") && hold.Contains("ReleaseOrders();")
              && InOrder(holdWhole, "int part = DeliveryDayRules.Brings(kind, line.amount, week, came, maskAt, place, from, on);", "if (!h.Apart)",
                  "part = DeliveryDayRules.Within(part, item != null ? item.maxWholesaleOrderAmount : 0, line.amountOrderedThisWeek, monday);") && holdWhole.Contains("if (mask == 0)")
              && holdWhole.Contains("bool taken = Enabled(c) && Taken(c.nextDeliveryDay, _heldDay, hour, _heldWhich);")
              && holdImports.Contains("bool due = Active(p) && Taken(p.nextDeliveryDay, _heldDay, hour, _heldWhich)") && holdImports.Contains("ImportParts.Hold(ImportLines, n, Shares, monday);")
              && MemberText(parts, "private static bool Taken(int next, int day, int hour, int which)")
                  .Contains("which == HoldEvery || (which == HoldDue ? next == day : next >= 1 && (next < day || (next == day && hour >= DeliveryDayRules.DeliveryHour)))")
              && MemberText(game, "public static int Retarget(").Contains("Standing(p) && Ahead(p, maskAt, day)")
              && MemberText(game, "private static int Write(ref int next, int day, int hour)").Contains("DeliveryDayRules.Written(MasksAhead, next, day, hour)")
              && release.Contains("l.Line.amount = l.Amount;") && release.Contains("h.Product.amount = h.Amount;")
              && release.Contains("DeliveryDayRules.PutsBack(l.Line.amount, l.Part, l.Amount, true)") && release.Contains("DeliveryDayRules.PutsBack(h.Product.amount, h.Part, h.Amount, false)")
              && MemberText(game, "private static bool Standing(DeliveryContract c)").Contains("c.repeatingOrder && !c.isUrgentOrder"),
            "delivery days, wiring: a save with no chosen days costs the hour nothing; only orders due today are held, each to its part, and one that comes whole within the game's weekly limit; "
            + "urgent and one-off orders keep the game's own day; every held amount is put back");

        // A late supplier (Business), the hour watch (Core) and a session's guest: the places another feature meets the same orders.
        string business = ModSource(@"Business\BusinessGame.cs"), watch = ModSource(@"Core\HourWatch.cs"), links = ModSource(@"Wiring\Wiring.LogisticsLinks.cs");
        string delay = MemberText(business, "public static void Delay(BuildingRegistration reg, DeliveryContract contract)"), retarget = MemberText(game, "public static int Retarget(");
        string delayed = MemberText(cold, "public void OrderDelayed(Entities.DeliveryContract contract, int was)");
        int moved = delay.IndexOf("contract.nextDeliveryDay += 1;", StringComparison.Ordinal), tidy = daysHour.IndexOf("_cold.TidyLate(day, clock);", StringComparison.Ordinal);
        Check(delay.Contains("int was = contract.nextDeliveryDay;") && moved > 0 && delay.IndexOf("Delayed?.Invoke(contract, was);", StringComparison.Ordinal) > moved
              && business.Contains("public static Action<DeliveryContract, int> Delayed;") && links.Contains("BusinessGame.Delayed = Delayed;") && links.Contains("BusinessGame.Delayed = null;")
              && links.Contains("LogisticsDirector.Instance?.OrderDelayed(contract, was);")
              && delayed.Contains("DeliveryDayRules.PutOff(_cold.Late, place, seller, was, contract.nextDeliveryDay)")
              && delayed.Contains("!LogisticsGame.Delayable(contract, out string place, out string seller)")
              && retarget.Contains("!Waits(LateFor(c, late), c.nextDeliveryDay, day, hour)") && retarget.Contains("!Waits(LateFor(p, late), p.nextDeliveryDay, day, hour)")
              && InOrder(MemberText(game, "private static bool Waits(LateOrder note, int next, int day, int hour)"), "if (DeliveryDayRules.Stands(note, next, day, hour))", "note.Day = 0;")
              && holdWhole.Contains("LateOrder note = LateFor(c, _heldFor.Late);") && holdWhole.Contains("DeliveryDayRules.OwedFrom(note, c.nextDeliveryDay, on)")
              && tidy > 0 && tidy < daysHour.IndexOf("if (_cold.Days.Count == 0)", StringComparison.Ordinal)
              && delayed.Contains("if (!_running || _broken || GoingPublic.IsGuest ||") && Occurs(cold, "LogisticsGame.Retarget(_maskAt, ") == 4
              && MemberText(cold, "private void DaysTidy(int day)").Contains("_cold.Done(kv.Key, kv.Value, day)")
              && MemberText(cold, "public ColdRefusal SetDays(BuildingRegistration reg, int mask)").Contains("if (!_cold.Choose(key, mask, day))")
              && Occurs(cold, "LogisticsGame.Retarget(_maskAt, day, clock, _cold.Late);") == 1 && Occurs(cold, "LogisticsGame.Retarget(_maskAt, Save.Day, Save.Hour, _cold.Late);") == 3,
            "delivery days, wiring: the Business feature's late supplier tells of each delivery it puts off; it is noted whatever the place, the hourly writing of the days leaves "
            + "the order on its late day, the hold brings then every part since it was due, and the notes go when done with, with no days chosen anywhere too");
        string looked = MemberText(watch, "private void Look()"), brings = MemberText(cold, "public void WatchBrings(bool before)");
        int mend = looked.IndexOf("int brought = HourWatchGame.Mend(save, day, hour, _look.LoadDay, _wholesale, _imports, out int weekCleared);", StringComparison.Ordinal);
        int told = looked.IndexOf("Bringing?.Invoke(true);", StringComparison.Ordinal);
        Check(mend > 0 && told > 0 && told < mend && looked.IndexOf("Bringing?.Invoke(false);", StringComparison.Ordinal) > mend && watch.Contains("public static Action<bool> Bringing;")
              && links.Contains("HourWatch.Bringing = Bringing;") && links.Contains("HourWatch.Bringing = null;") && links.Contains("LogisticsDirector.Instance?.WatchBrings(before);")
              && links.Contains("HourWatch.Standing = LogisticsGame.StandingOf;") && links.Contains("HourWatch.Standing = null;")
              && MemberText(ModSource(@"Core\HourWatchGame.cs"), "private static void Hold(DeliveryContract c)").Contains("HourWatch.Standing != null ? HourWatch.Standing(line) : line.amount")
              && MemberText(parts, "public static int StandingOf(DeliveryContractItem line)").Contains("return HeldLines[i].Amount;")
              && brings.Contains("LogisticsGame.HoldOrders(_maskAt, Save.Day, Save.Hour, LogisticsGame.HoldMissed, _cold)") && brings.Contains("OrdersReleased(\"the hour watch's look\");")
              && brings.Contains("LogisticsGame.Retarget(_maskAt, Save.Day, Save.Hour, _cold.Late);") && brings.Contains("LogisticsGame.ReleaseOrders();")
              && parts.Contains("private static int ComesFor(int next) => _heldWhich == HoldMissed ? next : _heldDay;")
              && holdWhole.Contains("int on = taken ? ComesFor(c.nextDeliveryDay) : _heldDay") && holdImports.Contains("int on = due ? ComesFor(p.nextDeliveryDay) : _heldDay;"),
            "delivery days, wiring: the hour watch tells before and after it brings deliveries the game's hour did not reach; the orders of places with chosen days are held "
            + "to the part of the day they were due around it and put back, so a stopped hour brings a part and not the week's amount");
        Check(cold.Contains("public static bool DaysWanted => Settings.Economy && Settings.LivingPopulation && Settings.LivingDeliveryDays && !GoingPublic.IsGuest;")
              && ModSource(@"Core\GoingPublic.cs").Contains("return IsGuest ? \"reallife_gp_aside_orders\".GetLocalization() : null;")
              && ModSource(@"Economy\Logistics\ColdGuide.cs").Contains(".StandsAside(GoingPublic.OrdersSentence, Settings.LivingDeliveryDaysId)")
              && ModSource(@"Economy\Logistics\ColdPage.cs").Contains("(GoingPublic.IsGuest ? \"reallife_cold_days_guest\" : \"reallife_cold_days_off\").GetLocalization()")
              && links.Contains("CompanyBridges.OrderDays = (reg, day) => LogisticsDirector.Instance != null ? LogisticsDirector.Instance.DaysInForce(reg, day) : DeliveryDayRules.Weekly;")
              && links.Contains("CompanyBridges.OrderDays = null;")
              && cold.Contains("public int DaysInForce(BuildingRegistration reg, int day) => DaysOn && _cold.Days.Count > 0 && reg != null && reg.Address != null")
              && cold.Contains("? DeliveryDayRules.InForce(_cold.Plan(LogisticsGame.Key(reg.Address)), day) : DeliveryDayRules.Weekly;"),
            "delivery days, wiring: a guest of a Going Public session has delivery days off (the host's game delivers its orders, and a guest's writing of days and amounts is "
            + "never made), its option's row and the Cold store tab say so, and the managers are told the days in force at a place");
        Check(MemberText(cold, "public ColdRefusal SetDays(BuildingRegistration reg, int mask)")
                  .Contains("!GoingPublic.Mine(reg) || !LogisticsGame.TakesOrders(reg) || DeliveryDayRules.PresetOf(mask) < 0")
              && MemberText(cold, "public ColdRefusal SetRoom(BuildingRegistration reg, int size, bool frozen)").Contains("if (!CanHaveRoom(reg))")
              && cold.Contains("public bool CanHaveRoom(BuildingRegistration reg) => ColdOn && reg != null && reg.RentedByPlayer && GoingPublic.Mine(reg) && LogisticsGame.IsStore(reg);")
              && MemberText(cold, "private void ColdLook(string key, ColdRoom r, int today)").Contains("if (!GoingPublic.Mine(reg))")
              && MemberText(cold, "private void DaysOff()").Contains("LogisticsGame.RestoreMondays(_maskAt, LogisticsGame.Day)"),
            "cold store, wiring: only the player's own places are fitted, chosen for or billed (never another player's in a Going Public session), "
            + "and delivery days switched off give the orders the game's own Monday back");
        string slow = MemberText(director, "private void Slow()"), fault = MemberText(director, "private void Fault(string where, Exception e)");
        string start = MemberText(cold, "private void ColdStart()"), stop = MemberText(cold, "private void DaysStop()"), dayOff = MemberText(cold, "private void DaysOff()");
        int switched = slow.IndexOf("if (_running && !days)", StringComparison.Ordinal), down = slow.IndexOf("StandDown(", StringComparison.Ordinal);
        int gone = slow.LastIndexOf("DaysStop();", StringComparison.Ordinal), broke = fault.IndexOf("DaysStop();", StringComparison.Ordinal);
        Check(switched > 0 && Occurs(slow, "DaysStop();") == 2 && gone > switched && gone < down && broke > 0 && broke < fault.IndexOf("StandDown(\"a fault\");", StringComparison.Ordinal)
              && stop.Contains("DaysOff();") && stop.Contains("LogisticsGame.ReleaseOrders();") && stop.Contains("_daysOn = false;")
              && dayOff.IndexOf("OrdersReleased(", StringComparison.Ordinal) < dayOff.IndexOf("_cold.Rest(LogisticsGame.Day, Save.Hour)", StringComparison.Ordinal)
              && start.Contains("else if (!GoingPublic.IsGuest)") && start.Contains("DaysOff();") && daysHour.Contains("DaysResume(day, hour);")
              && MemberText(cold, "private void DaysResume(int day, int hour)").Contains("_cold.Resume(day, hour)")
              && !MemberText(director, "private void OnDestroy()").Contains("DaysStop"),
            "delivery days, wiring: the orders go back to the game's own Monday wherever nothing holds them to the day's part any more (the option off, also since the save was made, "
            + "the economy not running, a fault), and the days go on them again at the next start; a city that unloads keeps them");
        string floorOf = MemberText(game, "public static int Floor(BuildingRegistration reg)");
        Check(floorOf.Contains("BuildingSizeHelper.GetData(building.BuildingSize)") && floorOf.Contains("size.squareMeters") && !floorOf.Contains("totalSqm")
              && Occurs(cold, "totalSqm") == 0 && Occurs(page0, "totalSqm") == 0,
            "cold rooms, wiring: a place's floor is the one the player rents there, by the building's size, not the area of the whole building it stands in");
        string look = MemberText(spoilGame, "public static void Spoilable(BuildingRegistration reg, List<string> items, List<int> lives, List<int> chilled");
        Check(look.Contains("ColdRoomRules.FridgeRoom(kind.itemName, store, bigger)") && look.Contains("bool bigger = store && BiggerFridges;")
              && look.Contains("ColdCover cover = store && CoverOf != null ? CoverOf(reg) : default;")
              && look.Contains("ColdRoomRules.ShareVolume(CoverStock, CoverWeight, CoverNames, (long)room * ColdRoomRules.RoomTenths, CoverShare)")
              && look.Contains("frozen ? SpoilRules.UsualFrozen(items[i], weighed) : SpoilRules.UsualLife(items[i], weighed, true)")
              && spoilGame.Contains("public static bool IsStore(BuildingRegistration reg) => GameRegistrations.BuildingType(reg) == \"ba:buildingtype_warehouse\";")
              && MemberText(cold, "private ColdCover CoverFor(BuildingRegistration reg)").Contains("if (!Covers(r, reg, "),
            "cold store, wiring: a place's cold room is its fridges' rooms (four times as much at a warehouse or a factory with the option on) and its cold room's pieces together, "
            + "shared by the room each product takes; a room that has failed or whose power is cut covers nothing, and a frozen room keeps goods by its longer lives");
        Check(SpoilRules.UsualFrozen("ba:itemname_lettuce", false) == 30 && SpoilRules.UsualFrozen("ba:itemname_milk", false) == 45 && SpoilRules.UsualFrozen("ba:itemname_groundbeef", false) == 90
              && SpoilRules.UsualFrozen("ba:itemname_burger", false) == 45 && SpoilRules.UsualFrozen("ba:itemname_icecream", false) == 90
              && SpoilRules.UsualFrozen("ba:itemname_sodacan", false) == 0 && SpoilRules.UsualFrozen("ba:itemname_lettuce", false) > SpoilRules.UsualLife("ba:itemname_lettuce", false, true)
              && SpoilRules.UsualFrozen("ba:itemname_croissant", false) >= SpoilRules.UsualLife("ba:itemname_croissant", false, true),
            "cold rooms: a frozen room keeps produce and bakery 30 days, dairy and made food 45, meat and frozen food 90, never less than a fridge does, and goods that do not spoil as before");
        string look2 = MemberText(cold, "private void ColdLook(string key, ColdRoom r, int today)");
        Check(look2.Contains("ColdRoomRules.Ran(r, d)") && look2.Contains("!UtilitiesDirector.Bills(reg)") && look2.Contains("LogisticsGame.ColdPowerKey")
              && MemberText(cold, "private long ColdUse(BuildingRegistration reg, int day)").Contains("ColdRoomRules.Ran(r, day) ? ColdRoomRules.PowerMilli(")
              && cold.Contains("UtilitiesBridges.ExtraPower = ColdUse;") && ModSource(@"Utilities\UtilitiesDirector.cs").Contains("use += UtilitiesBridges.ExtraPower(place.Reg, d);")
              && MemberText(cold, "private void ColdResume(int today)").Contains("r.Paid = Math.Max(r.Paid, today - 1);"),
            "cold rooms, wiring: the electricity is on the building's own power bill where the city's utilities run and booked as a running cost each day where they do not, "
            + "never both, never for a day the room was out, and never for the days cold rooms stood switched off");
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs");
        TreeRow rooms = OptionsTree.Row("living_cold_rooms"), fridges = OptionsTree.Row("living_cold_fridges"), daysRow = OptionsTree.Row("living_delivery_days");
        Check(settings.Contains("LivingColdRoomsId = \"living_cold_rooms\"") && settings.Contains("LivingColdFridgesId = \"living_cold_fridges\"")
              && settings.Contains("LivingDeliveryDaysId = \"living_delivery_days\"") && settings.Contains("public static bool LivingColdRooms = true;")
              && settings.Contains("public static bool LivingColdFridges = true;") && settings.Contains("public static bool LivingDeliveryDays = true;")
              && settings.Contains("LivingColdRooms = Bool(modId, LivingColdRoomsId, LivingColdRooms);")
              && settings.Contains("LivingColdFridges = Bool(modId, LivingColdFridgesId, LivingColdFridges);")
              && settings.Contains("LivingDeliveryDays = Bool(modId, LivingDeliveryDaysId, LivingDeliveryDays);")
              && mod.Contains(".AddToggle(Settings.LivingColdRoomsId, \"reallife_cold_enabled\"") && mod.Contains(".AddToggle(Settings.LivingColdFridgesId, \"reallife_cold_fridges\"")
              && mod.Contains(".AddToggle(Settings.LivingDeliveryDaysId, \"reallife_days_enabled\"") && mod.Contains(".AddButton(\"reallife_cold_test\"")
              && rooms != null && fridges != null && daysRow != null && OptionsTree.SectionOf("living_cold_rooms").Id == "trips" && OptionsTree.SectionOf("living_delivery_days").Id == "trips"
              && Array.IndexOf(rooms.Needs, "living_spoilage") >= 0 && Array.IndexOf(fridges.Needs, "living_spoilage") >= 0 && Array.IndexOf(daysRow.Needs, "living_spoilage") < 0
              && Array.IndexOf(daysRow.Needs, "living_population") >= 0 && rooms.TipKey == "reallife_opt_tip_living_cold_rooms" && tree.Contains("S(\"trips\").For(\"trips\", \"coldstore\")"),
            "cold store, options: three switches, on by default, saved and read back, on the options page's trips section; rooms and fridges need food spoilage and delivery days do not; "
            + "the section stands for the feature, so its Guide page and its test are found there");
        string entry = ModSource(@"Economy\Logistics\ColdGuide.cs");
        Check(entry.Contains("Features.Add(\"coldstore\", \"reallife_meta_title_coldstore\")")
              && entry.Contains(".Owns(Settings.LivingColdRoomsId, Settings.LivingColdFridgesId, Settings.LivingDeliveryDaysId)")
              && entry.Contains(".Data(ColdStore.Key)") && entry.Contains(".Test(\"reallife_cold_test\")") && ModSource(@"Meta\FeatureList.cs").Contains("Economy.ColdGuide.Register();")
              && ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"coldstore\", CityScope.AnyCity,") && MemberText(director, "private void Write(Dictionary<string, string> data)")
                  .Contains("data[ColdStore.Key] = ColdStore.Write(_cold);") && director.Contains("_cold = Load(save.modData, ColdStore.Key, ColdStore.Read) ?? new ColdState();"),
            "cold store, wiring: the feature is on the mod's list with its options, its save line and its test, has its line among the cities, and its state is read at the start "
            + "and written at the save");
        string tab = ModSource(@"Economy\Logistics\ColdTab.cs"), page = ModSource(@"Economy\Logistics\ColdPage.cs"), visit = ModSource(@"Economy\Logistics\ColdVisit.cs");
        string kit = ModSource(@"Ui\BizMan\BizManScreen.Interior.cs"), plant = ModSource(@"Ui\BizMan\Ops\BizManScreen.Plant.cs"), trips = ModSource(@"Ui\BizMan\Ops\BizManScreen.Trips.cs");
        Check(tab.Contains("ColdPage.") && kit.Contains("ColdPage.") && visit.Contains("ColdPage.")
              && page.Contains("public static void SetDays(LogisticsDirector d, BuildingRegistration reg, int mask)")
              && page.Contains("d.FixSend(") && page.Contains("d.FixOrder(") && page.Contains("AskRoom(d, reg") && plant.Contains("Economy.ColdPage.Wanted(b.buildingRegistration)")
              && trips.Contains("reallife_cold_plan_stock") && trips.Contains("trips.RouteDays(r)") && ModSource(@"Ui\BizManRules.cs").Contains("public const string Cold = \"RealLifeCold\";")
              && ModSource(@"Economy\Logistics\TripsPage.cs").Contains("reallife_trips_covers") && ModSource(@"World\NearbyInteraction.cs").Contains("Economy.LogisticsDirector.TakesInteractKey"),
            "cold store, pages: the one page is drawn by the game's own BizMan (a tab), by the RLO interface (the same tab, the stock page's button and its status line) and at the door "
            + "of a warehouse or a factory, each with the planner's presses, the room and the days; both route pages have the days and say what trips cover");
        bool clean = true;
        foreach (string name in new[] { "ColdGuide.cs", "ColdPage.cs", "ColdRoomRules.cs", "ColdStore.cs", "ColdTab.cs", "ColdVisit.cs", "DeliveryDayRules.cs", "LogisticsDirector.Cold.cs",
                     "LogisticsGame.Cold.cs", "LogisticsGame.Parts.cs", "ImportParts.cs", "PartWeek.cs", "SpoilPlanRules.cs" })
        {
            string source = ModSource(@"Economy\Logistics\" + name);
            clean &= source.Length > 0 && !source.Contains("Harmony") && !source.Contains("void Update(") && !source.Contains("void FixedUpdate(") && !source.Contains("TODO")
                     && (name == "ColdTab.cs" || !source.Contains("void LateUpdate("));
        }
        clean &= MemberText(tab, "private void OnLateUpdate()").Contains("if (ColdTab.Dirty)") && Occurs(tab, "void LateUpdate(") == 1;   // BizMan's tab put back, as the Loyalty tab's is
        foreach (string name in new[] { "ColdRoomRules.cs", "DeliveryDayRules.cs", "ImportParts.cs", "PartWeek.cs", "SpoilPlanRules.cs", "ColdStore.cs" })
        {
            string source = ModSource(@"Economy\Logistics\" + name);
            clean &= !source.Contains("UnityEngine") && !source.Contains("SaveGameManager") && !source.Contains("System.Random") && !source.Contains("DateTime");
        }
        Check(clean, "cold store: no patch of the game, nothing run each frame but one flag test while BizMan shows a business (its tab put back, as the Loyalty tab's is), nothing "
                     + "left to do, and the rules free of the game, of chance and of the clock, so they are the same on every machine");
    }
}
