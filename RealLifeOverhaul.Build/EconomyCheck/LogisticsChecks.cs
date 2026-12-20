using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Meta;

internal static partial class Program
{
    // Delivery trips and food spoilage (Economy/Logistics): the trips' departures, timeline, loads, fuel and wages, the stops
    // shared over a warehouse's vehicles, the rivals' supply costs, the goods' batches and their shelf life, and both save lines.
    private static void Logistics()
    {
        TripTimes();
        TripCosts();
        TripSave();
        SpoilBatches();
        SpoilAges();
        SpoilLives();
        SpoilSave();
        SpoilPace();
        SpoilCold();
        ColdStoreChecks();   // LogisticsChecks.Cold.cs: cold rooms, delivery days and the planner
        OrderPartsChecks();   // LogisticsChecks.Parts.cs: orders in parts against the game's weekly counts, urgent ones, shortages and the importers' limits
        FoodGifts();
        SendNowCap();
        SendNowLeaves();
        TwoRoutes();
        StockSent();
        LogisticsTexts();
        LogisticsPage();
    }

    // BizMan's Send now, once a game day for each route: a second send on the day is refused, the next day is allowed, a route
    // is counted alone, the save line reads back (its day only), and a save from before it counts every route as not sent today.
    // Two warehouses whose routes list the same shop with a target for the same product, both leaving at 02:00: together they bring what it lacks and no more.
    private static void TwoRoutes()
    {
        const string shop = "Shop%20St~1", item = "ba:itemname_burger";
        var s = new TripState();
        int Load(string from, int target, int held, int stock)
        {
            int pieces = Math.Max(0, Math.Min(stock, target - held - s.Coming(shop, item)));   // LogisticsDirector.Wants, then the vehicle's room
            if (pieces > 0)
            {
                var stop = new TripStop { Place = shop, Arrive = 200 };
                stop.Items.Add(item);
                stop.Pieces.Add(pieces);
                var t = new Trip { Plan = "p" + from, From = from, Slot = 0, Depart = 120, Back = 300, Out = true };
                t.Stops.Add(stop);
                s.Trips.Add(t);
            }
            return pieces;
        }
        int first = Load("A~1", 500, 100, 300), second = Load("B~2", 500, 100, 900), third = Load("C~3", 500, 100, 900);
        bool once = first == 300 && second == 100 && third == 0 && s.Coming(shop, item) == 400 && s.Coming(shop, "ba:itemname_soda") == 0 && s.Coming("Shop%20St~2", item) == 0;
        s.Trips[0].Stops[0].Done = true;   // the first has delivered: its goods are in what the shop holds now
        bool after = s.Coming(shop, item) == 100 && Load("D~4", 500, 400, 900) == 0;
        s.Trips[1].Out = false;
        Check(once && after && s.Coming(shop, item) == 0, "trips: what is on the road to a place from any warehouse is taken off what it needs, until it is delivered, and a trip that waits brings nothing yet");
        string wants = MemberText(ModSource(@"Economy\Logistics\LogisticsDirector.Trips.cs"), "private void Wants(");
        Check(InOrder(wants, "LogisticsGame.Needs(d, _items, _wanted);", "string place = d.IsTargetExporter ? null : LogisticsGame.Key(d.deliveryTargetAddress);",
                  "int want = _wanted[g] - (place != null ? _trips.Coming(place, _items[g]) + Asked(d, _items[g], first) : 0)", "if (want <= 0)", "continue;", "_entryWant.Add(want);")
              && !wants.Contains("_entryWant.Add(_wanted[g]);"),
            "trips: two routes that list the same shop bring it together what it lacks and not each the whole of it, and one route that lists it twice brings it once; an exporter takes its "
            + "target with every run");
        string deliver = MemberText(ModSource(@"Economy\Logistics\LogisticsGame.cs"), "public static bool Deliver(LogisticsManagerPlan plan,");
        Check(InOrder(deliver, "stop.Items.Contains(c.stockTargets[k].itemName) ? 1 : 0;", "if (named > most)", "d = c;", "plan.DeliverDestination(d);") && !deliver.Contains("&& d == null; i++"),
            "trips: a place a route lists twice, each time with goods of its own, gets each entry's goods by that entry and not all by the first");
    }

    private static void SendNowLeaves()
    {
        string trips = ModSource(@"Economy\Logistics\LogisticsDirector.Trips.cs"), send = MemberText(trips, "public int SendNow(LogisticsManagerPlan plan)");
        string once = MemberText(trips, "public int SendNowOnce(string id)"), leave = MemberText(trips, "private void Leave(Trip t)");
        Check(InOrder(send, "if (_slots[s].Stops <= 0 || _trips.OutTrip(fromKey, s) != null || (t != null && t.Plan != plan.id))", "continue;", "_trips.Trips.Add(t);",
                  "t.Depart = LogisticsGame.Now;", "Leave(t);", "left += t.Out ? 1 : 0;", "return left;")
              && !send.Contains("Depart(plan") && InOrder(once, "int sent = plan != null ? SendNow(plan) : 0;", "if (sent > 0)", "SendNowLimit.Sent(id, LogisticsGame.Day);")
              && Occurs(leave, "_trips.Trips.Remove(t);") == 4 && Occurs(leave, "t.Out = true;") == 1 && Occurs(leave, "return;") == 4,
            "send now: each free vehicle loads and leaves in the press itself, so the player reads how many really left, one on the road is not counted, and the day's one send is used only when "
            + "one left");
    }

    private static void SendNowCap()
    {
        SendNowLimit.Reset();
        bool fresh = SendNowLimit.Allowed("route-a", 40) && SendNowLimit.Allowed("route-b", 40) && SendNowLimit.Allowed(null, 40);
        SendNowLimit.Sent("route-a", 40);
        Check(fresh && !SendNowLimit.Allowed("route-a", 40) && SendNowLimit.Allowed("route-a", 41) && SendNowLimit.Allowed("route-b", 40),
            "send now: a second send of a route on the same day is refused, the next day is allowed, and another route is counted alone");
        SendNowLimit.Sent("route|b^1", 40);
        string line = SendNowLimit.Write(40);
        SendNowLimit.Reset();
        bool read = SendNowLimit.Read(line);
        Check(read && !SendNowLimit.Allowed("route-a", 40) && !SendNowLimit.Allowed("route|b^1", 40) && SendNowLimit.Allowed("route-a", 41) && SendNowLimit.Write(40) == line
              && SendNowLimit.Write(41) == "v=" + SendNowLimit.Version,
            "send now: the save line gives the routes sent today back as they were, and writes nothing for an earlier day");
        var old = new Dictionary<string, string>();
        SendNowLimit.ReadSave(old);
        bool noKey = SendNowLimit.Allowed("route-a", 40);
        SendNowLimit.WriteSave(old, 40);
        var later = new Dictionary<string, string> { { SendNowLimit.Key, "v=9^route-a|40" } };
        SendNowLimit.ReadSave(later);
        bool unread = SendNowLimit.Allowed("route-a", 40);
        SendNowLimit.WriteSave(later, 40);
        var broken = new Dictionary<string, string> { { SendNowLimit.Key, "v=1^route-a|x" } };
        SendNowLimit.ReadSave(broken);
        Check(noKey && old.TryGetValue(SendNowLimit.Key, out string written) && written == "v=1" && unread && later[SendNowLimit.Key] == "v=9^route-a|40"
              && SendNowLimit.Allowed("route-a", 40) && !SendNowLimit.Read("v=1^a|1^b"),
            "send now: a save from before has no line and every route may be sent; a line this version cannot read is kept as it was and allows the send");
        SendNowLimit.Reset();
        string managers = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs"), trips = ModSource(@"Ui\BizMan\Ops\BizManScreen.Trips.cs");
        Check(managers.Contains("Disabled = today || !CanSend(route)") && managers.Contains("\"reallife_ui_bizops_sent_today\"")
              && MemberText(managers, "private bool SendNow()").Contains("SentToday(route)") && MemberText(managers, "private void Sent(string id)").Contains("SentToday(route)")
              && MemberText(managers, "private void Sent(string id)").Contains("Economy.SendNowLimit.Sent(id, TimeHelper.CurrentDay)")
              && MemberText(trips, "private bool SendTrips(LogisticsManagerPlan route)").Contains("SendNowOnce(id)")
              && MemberText(ModSource(@"Economy\Logistics\LogisticsDirector.Trips.cs"), "public int SendNowOnce(string id)").Contains("SendNowLimit.Allowed(id, LogisticsGame.Day)")
              && MemberText(ModSource(@"Economy\Logistics\LogisticsDirector.Trips.cs"), "public int SendNowOnce(string id)").Contains("SendNowLimit.Sent(id, LogisticsGame.Day)")
              && !managers.Contains("RunMainGameTick"),
            "send now: both ways of sending, the game's run and the trips, refuse a route sent today and use the day only when something went out; the 02:00 run is not touched");
        Check(ModSource(@"Core\ModState.cs").Contains("Economy.SendNowLimit.ReadSave(data);") && ModSource(@"Core\ModState.cs").Contains("Economy.SendNowLimit.WriteSave(data, TimeHelper.CurrentDay);")
              && ModSource(@"Core\ModState.cs").Contains("Economy.SendNowLimit.Reset();"),
            "send now: the day each route was sent is read with the save, written with it and let go when there is no save");
    }

    private static void TripTimes()
    {
        var hours = new List<int>();
        Check(TripRules.Hours(2, 2, 12, hours) == 2 && hours[0] == 2 && hours[1] == 14
              && TripRules.Hours(20, 3, 4, hours) == 3 && hours[0] == 0 && hours[1] == 4 && hours[2] == 20
              && TripRules.Hours(5, 4, 6, hours) == 4 && hours[0] == 5 && hours[3] == 23 && TripRules.Hours(3, 3, 12, hours) == 2,
            "trips: a route's departure hours are its first and every gap after it, in the day's order, each once");
        int day = TripRules.DayMinutes;
        Check(TripRules.Next(10 * day + 60, 2, 2, 12, hours) == 10 * day + 120 && TripRules.Next(10 * day + 120, 2, 2, 12, hours) == 10 * day + 14 * 60
              && TripRules.Next(10 * day + 14 * 60, 2, 2, 12, hours) == 11 * day + 120 && TripRules.Next(10 * day + 23 * 60 + 59, 2, 1, 12, hours) == 11 * day + 120,
            "trips: the next departure is the first of the route's hours strictly after the last, into the next day");
        TripRules.Default(false, out int f1, out int r1, out int g1);
        TripRules.Default(true, out int f2, out int r2, out int g2);
        Check(f1 == TripRules.GameRunHour && r1 == 1 && f2 == TripRules.GameRunHour && r2 == 2 && g2 == 12 && g1 == 12,
            "trips: with no departures set a route leaves at the game's own 02:00, and twice a day (02:00 and 14:00) when it carries goods that spoil");
        var legs = new[] { 10, 5, 12 };
        var arrive = new int[2];
        int back = TripRules.Timeline(1000, legs, 2, arrive);
        Check(arrive[0] == 1000 + TripRules.LoadMinutes + 10 && arrive[1] == arrive[0] + TripRules.UnloadMinutes + 5
              && back == arrive[1] + TripRules.UnloadMinutes + 12 && TripRules.Timeline(50, new[] { 0 }, 0, new int[0]) == 50 + TripRules.LoadMinutes,
            "trips: a trip loads, drives each leg, unloads at each stop and drives back; with no stop it never leaves the yard");
    }

    private static void TripCosts()
    {
        Check(TripRules.Drive(22000, TripVehicle.Van) == 60 && TripRules.Drive(1, TripVehicle.Van) == 1 && TripRules.Drive(0, TripVehicle.Truck) == 1
              && TripRules.Drive(18000, TripVehicle.Truck) == 60 && TripRules.Drive(26000, TripVehicle.Car) == 60 && TripRules.Road(1000) == 1350,
            "trips: drive time by the vehicle's pace through the city, a minute at least; an unmeasured road is the straight line and 35 per cent");
        Check(TripRules.Fuel(100000, TripVehicle.Van, 130) == 1560 && TripRules.Fuel(100000, TripVehicle.Truck, 130) == 3380 && TripRules.Fuel(0, TripVehicle.Van, 130) == 0
              && TripRules.Fuel(10000, TripVehicle.Car, 0) == 0,
            "trips: fuel is the vehicle's litres per 100 km over the distance at the pump's price (100 km in a van at 1.30: 15.60)");
        Check(TripRules.Wage(2000, 90) == 3000 && TripRules.Wage(2000, 0) == 0 && TripRules.Wage(-5, 60) == 0,
            "trips: wages are the driver's hourly wage over the trip's minutes");
        int left = 3;
        int a = TripRules.Fit(25, 10, ref left), afterA = left;
        int b = TripRules.Fit(25, 10, ref left);
        int c = TripRules.Fit(5, 10, ref left);
        Check(TripRules.Boxes(25, 10) == 3 && TripRules.Boxes(0, 10) == 0 && TripRules.Boxes(3, 0) == 3 && a == 25 && afterA == 0 && b == 0 && c == 0,
            "trips: goods go in whole boxes, never more than wanted, and nothing once the vehicle is full");
        left = 2;
        Check(TripRules.Fit(25, 10, ref left) == 20 && left == 0, "trips: a load the vehicle cannot hold whole takes the boxes left");
        var shares = new int[3];
        Check(TripRules.Shares(new[] { 2, 0, 3 }, 3, 5, shares) == 5 && shares[0] == 2 && shares[1] == 0 && shares[2] == 3
              && TripRules.Shares(new[] { 2, 0, 3 }, 3, 7, shares) == 7 && shares[0] == 3 && shares[1] == 0 && shares[2] == 4
              && TripRules.Shares(new[] { 2, 0, 3 }, 3, 3, shares) == 3 && shares[0] == 2 && shares[2] == 1
              && TripRules.Shares(new[] { 0, 0, 0 }, 3, 4, shares) == 0,
            "trips: a route's stops are shared over the warehouse's vehicles by the stops each serves, the manager's extra handed out from the first, none to a slot with no driver");
        int trip = TripRules.RivalTrip(2000, 130);
        Check(trip > 0 && TripRules.RivalTrip(4000, 130) > trip && TripRules.RivalDelay(0) == 0 && TripRules.RivalDelay(30000) == 6 && TripRules.RivalDelay(2000000) == 40
              && TripRules.RivalDay(100000, trip, 2, 10) == trip + 1200 && TripRules.RivalDay(1000, 900, 0, 0) == 250 && TripRules.RivalDay(0, trip, 5, 5) == 0
              && TripRules.RivalDay(-500, trip, 5, 5) == 0,
            "trips: a rival shop's day pays a van's round trip, the hours on the road and its spoiled share, never over a quarter of the day nor on a day it made nothing");
        var log = new List<TripLog>
        {
            new TripLog { Day = 3, Plan = "a", Pieces = 700, FuelCents = 70, WageCents = 140 },
            new TripLog { Day = 9, Plan = "a", Pieces = 70, FuelCents = 700, WageCents = 1400 },
            new TripLog { Day = 10, Plan = "b", Pieces = 7, FuelCents = 7, WageCents = 7 },
        };
        TripRules.Week(log, "a", 9, out int runs, out int pieces, out int fuel, out int wages);
        TripRules.Trim(log, 10);
        Check(runs == 2 && pieces == 110 && fuel == 110 && wages == 220 && log.Count == 2 && log[0].Day == 9,
            "trips: the week's figures are a day's average over seven days of a route's runs; the log keeps seven days");
    }

    private static void TripSave()
    {
        var s = new TripState { RivalDay = 41 };
        RouteTimes r = s.Route("plan|1^x;y");
        r.First = 6;
        r.Runs = 2;
        r.Gap = 8;
        r.Last = 41 * TripRules.DayMinutes + 360;
        r.Set = true;
        s.Route("plan2");
        var t = new Trip { Plan = "plan|1^x;y", From = "Main%20St~3", Slot = 1, Vehicle = "v,1", Driver = "d=2", Depart = 59400, Back = 59460, Out = true, Metres = 5400,
            Boxes = 7, Room = 8, FuelCents = 120, WageCents = 300, Kind = TripVehicle.Truck };
        var st = new TripStop { Place = "Side/St~9", Arrive = 59430, Done = true };
        st.Items.Add("ba:itemname_apple");
        st.Pieces.Add(40);
        st.Items.Add("odd:name");
        st.Pieces.Add(3);
        t.Stops.Add(st);
        t.Stops.Add(new TripStop { Place = "Empty~1", Arrive = 59440 });
        s.Trips.Add(t);
        s.Trips.Add(new Trip { Plan = "plan2", From = "W~1", Slot = 0, Depart = 60000 });
        s.Log.Add(new TripLog { Day = 41, Minute = 360, Plan = "plan2", Slot = 0, Stops = 2, Pieces = 43, Boxes = 7, Room = 8, Metres = 5400, Minutes = 60, FuelCents = 120, WageCents = 300 });
        string line = TripStore.Write(s);
        TripState back = TripStore.Read(line);
        Trip bt = back != null && back.Trips.Count == 2 ? back.Trips[0] : null;
        Check(back != null && TripStore.Write(back) == line && back.RivalDay == 41 && back.Routes.Count == 2 && back.Routes["plan|1^x;y"].Set && back.Routes["plan|1^x;y"].Gap == 8
              && !back.Routes["plan2"].Set && bt != null && bt.Out && bt.Kind == TripVehicle.Truck && bt.Vehicle == "v,1" && bt.Driver == "d=2" && bt.Stops.Count == 2
              && bt.Stops[0].Place == "Side/St~9" && bt.Stops[0].Done && bt.Stops[0].Items[1] == "odd:name" && bt.Stops[0].Pieces[0] == 40 && bt.Stops[1].Items.Count == 0
              && !back.Trips[1].Out && back.Log.Count == 1 && back.Log[0].Pieces == 43 && back.Busy("W~1", 0) == back.Trips[1] && back.Busy("W~1", 1) == null,
            "trips' save: routes, trips on the road with their stops and goods, and the week's log read back to the same line, their marks escaped");
        var other = new TripState { RivalDay = 41 };
        other.Route("plan2");
        RouteTimes r2 = other.Route("plan|1^x;y");
        r2.First = 6;
        r2.Runs = 2;
        r2.Gap = 8;
        r2.Last = r.Last;
        r2.Set = true;
        other.Trips.AddRange(back.Trips);
        other.Log.AddRange(back.Log);
        Check(TripStore.Write(other) == line, "trips' save: the same state writes the same line whatever order its routes were made in");
        // A vehicle out on one trip with another waiting behind it: the waiting one is found (a departure queues no second), the one out gives the time it is back.
        var slotTrips = new TripState();
        var onRoad = new Trip { Plan = "p", From = "W~1", Slot = 0, Depart = 100, Back = 400, Out = true };
        var behind = new Trip { Plan = "p", From = "W~1", Slot = 0, Depart = 400 };
        slotTrips.Trips.Add(onRoad);
        slotTrips.Trips.Add(behind);
        Check(slotTrips.Waiting("W~1", 0) == behind && slotTrips.OutTrip("W~1", 0) == onRoad && slotTrips.Busy("W~1", 0) == onRoad && slotTrips.Waiting("W~1", 1) == null && slotTrips.OutTrip("W~1", 1) == null,
            "trips: a vehicle out with a trip waiting behind it shows the waiting trip to a departure, so no second one is queued, and the one out to the page");
        slotTrips.Trips.Reverse();
        Check(slotTrips.Waiting("W~1", 0) == behind && slotTrips.OutTrip("W~1", 0) == onRoad && slotTrips.Busy("W~1", 0) == onRoad,
            "trips: the trip out and the one waiting are found in whatever order they stand in the list");
        TripState empty = TripStore.Read(null);
        Check(empty != null && empty.Trips.Count == 0 && empty.Routes.Count == 0 && TripStore.Read(string.Empty) != null && empty.RivalDay == -1,
            "trips' save: a save from before has no line and loads with no trip on the road");
        Check(TripStore.Read("v=" + (TripStore.Version + 1) + "^D|3") == null && TripStore.Read("v=1^R|p|25|1|12|0|1") == null && TripStore.Read("v=1^T|p|w|x") == null
              && TripStore.Read("v=1^Q|1") == null && TripStore.Read("v=1^L|1|2|p|0|1|2|3|4|5|6|7") == null,
            "trips' save: another version or a broken line reads as none, so it is kept as it was and the trips start afresh");
    }

    // The report that a Monday restock was thrown out as last week's: new stock must never take an old batch's age.
    private static void SpoilAges()
    {
        // Fresh stock under a big old batch: the folding keeps the old batch's day for the old pieces and the new pieces' own day.
        var fold = new List<Cohort>();
        for (int d = 0; d < SpoilRules.CohortsMost; d++)
        {
            SpoilRules.Add(fold, d == 0 ? 0 : 20 + d, d == 0 ? 500 : 10);
        }
        SpoilRules.Add(fold, 30, 40);
        Check(fold.Count == SpoilRules.CohortsMost && SpoilRules.Total(fold) == 500 + 5 * 10 + 40 && fold[0].Day == 0 && fold[0].Count == 500 && fold[fold.Count - 1].Day == 30 && fold[fold.Count - 1].Count == 40,
            "spoilage ages: past the most batches the closest in age fold, so fresh stock is not aged to the oldest batch's day");
        // A place sold out and stocked again between two looks (a sell-out and refill, a skip): read as one figure it would keep the old batch.
        var shelf = new List<Cohort> { new Cohort(10, 100) };
        SpoilRules.Match(shelf, 0, 14);                 // the hour's look: all of it sold
        int came = SpoilRules.Match(shelf, 100, 14);    // the next hour's look: a new delivery
        Check(came == 100 && shelf.Count == 1 && shelf[0].Day == 14 && SpoilRules.Expired(shelf, 4, 14) == 0 && SpoilRules.Expired(new List<Cohort> { new Cohort(10, 100) }, 4, 14) == 100,
            "spoilage ages: stock stocked again after a sell-out carries today's day, not the sold-out batch's");
        // A save from before: the ages are read afresh once, and the saved line says it was done.
        var state = new SpoilState();
        SpoilRules.Add(state.Place("a~1").Of("ba:itemname_milk"), 3, 20);
        state.Mended = true;
        string line = SpoilStore.Write(state);
        SpoilState back = SpoilStore.Read(line);
        Check(line.Contains("^R|1^N|") && back != null && back.Mended && !SpoilStore.Read("v=1^N|-1").Mended && SpoilStore.Read("v=1^R|2^N|-1") == null && SpoilStore.Write(back) == line,
            "spoilage ages: the one-time mend of a save's ages is kept in the save, and a save without it asks for it");
        string spoil = ModSource(@"Economy\Logistics\LogisticsDirector.Spoil.cs"), main = ModSource(@"Economy\Logistics\LogisticsDirector.cs");
        string visit = MemberText(spoil, "private void Visit(BuildingRegistration reg, int today)");
        Check(visit.IndexOf("Settle(reg, today)", StringComparison.Ordinal) >= 0 && visit.IndexOf("Settle(reg, today)", StringComparison.Ordinal) < visit.IndexOf("Turn(reg, p, today)", StringComparison.Ordinal)
              && MemberText(main, "private void OnHour()").Contains("HourRound();") && MemberText(spoil, "private void RoundStep(int today)").Contains("RoundBudgetTicks") && MemberText(spoil, "private void HourRound()").Contains("_roundAgain = true") && MemberText(main, "private void StartUp()").Contains("MendAges();")
              && MemberText(spoil, "private void MendAges()").Contains("Batches.Clear()"),
            "spoilage ages: every place's batches follow its stock before the turn throws anything out, are read again each game hour as a round spread over the seconds within a budget, and a save's ages are mended once at start");
    }

    private static void SpoilBatches()
    {
        var b = new List<Cohort>();
        SpoilRules.Add(b, 5, 10);
        SpoilRules.Add(b, 5, 5);
        SpoilRules.Add(b, 7, 3);
        SpoilRules.Add(b, 6, 2);
        Check(b.Count == 3 && b[0].Day == 5 && b[0].Count == 15 && b[1].Day == 6 && b[2].Day == 7 && SpoilRules.Total(b) == 20,
            "spoilage: stock come in on a day is a batch of that day, merged with the same day's, oldest first");
        var taken = new List<Cohort>();
        Check(SpoilRules.Take(b, 16, taken) == 16 && b.Count == 2 && b[0].Day == 6 && b[0].Count == 1 && taken.Count == 2 && taken[0].Count == 15 && taken[1].Day == 6
              && SpoilRules.Take(b, 50, null) == 4 && b.Count == 0,
            "spoilage: what is sold, used or moved is taken from the oldest batch first");
        var many = new List<Cohort>();
        for (int d = 1; d <= SpoilRules.CohortsMost + 3; d++)
        {
            SpoilRules.Add(many, d * 2, 10);
        }
        bool rising = true;
        for (int i = 1; i < many.Count; i++)
        {
            rising &= many[i].Day > many[i - 1].Day;
        }
        Check(many.Count == SpoilRules.CohortsMost && SpoilRules.Total(many) == (SpoilRules.CohortsMost + 3) * 10 && rising && many[0].Day <= 6,
            "spoilage: past " + SpoilRules.CohortsMost + " batches the two closest in age fold into one at their mean day, every piece kept");
        var m = new List<Cohort> { new Cohort(3, 10), new Cohort(4, 10) };
        Check(SpoilRules.Match(m, 15, 9) == 0 && SpoilRules.Total(m) == 15 && m[0].Day == 3 && m[0].Count == 5 && SpoilRules.Match(m, 20, 9) == 5 && m[m.Count - 1].Day == 9,
            "spoilage: a place's batches follow what it holds: less is sold from the oldest, more came in today");
        var e = new List<Cohort> { new Cohort(3, 4), new Cohort(5, 6), new Cohort(8, 1) };
        Check(SpoilRules.Expired(e, 3, 8) == 10 && SpoilRules.Expired(e, 3, 7) == 4 && SpoilRules.Expired(e, 0, 99) == 0 && SpoilRules.SpoilsIn(e, 3, 5) == 1
              && SpoilRules.SpoilsIn(e, 3, 3) == 3 && SpoilRules.SpoilsIn(e, 0, 3) == -1 && SpoilRules.SpoilsIn(new List<Cohort>(), 3, 3) == -1,
            "spoilage: goods stocked on a day are thrown out at the turn into that day and their life; the oldest batch says when the next spoil");
        var place = new SpoilPlace();
        place.Note(10, 2, 40, 300);
        place.Note(10, 1, 0, 100);
        place.Note(17, 5, 10, 50);
        place.Sum(17, false, out int sp, out int came, out int cents);
        place.Sum(17, true, out int spToday, out int cameToday, out int _);
        place.Sum(16, false, out int spOld, out int _, out int _);
        Check(sp == 5 && came == 10 && cents == 50 && spToday == 5 && cameToday == 10 && spOld == 0 && SpoilRules.Percent(5, 10) == 50 && SpoilRules.Percent(1, 0) == -1,
            "spoilage: a place's seven days of pieces in and spoiled, a day's slot cleared when a new day takes it");
    }

    private static void SpoilLives()
    {
        Check(SpoilRules.Of("ba:itemname_apple", false) == SpoilClass.Produce && SpoilRules.Of("ba:itemname_milk", false) == SpoilClass.Dairy
              && SpoilRules.Of("ba:itemname_croissant", false) == SpoilClass.Bakery && SpoilRules.Of("ba:itemname_groundbeef", false) == SpoilClass.Meat
              && SpoilRules.Of("ba:itemname_burger", false) == SpoilClass.Prepared && SpoilRules.Of("ba:itemname_frozenfood", false) == SpoilClass.Frozen
              && SpoilRules.Of("ba:itemname_sodacan", false) == SpoilClass.Packaged && SpoilRules.Of("ba:itemname_somethingnew", true) == SpoilClass.Produce
              && SpoilRules.Of(null, false) == SpoilClass.Packaged,
            "spoilage: a product's kind by its name; anything weighed at the till is produce; packaged goods and the rest never spoil");
        bool longer = true;
        for (int c = (int)SpoilClass.Produce; c <= (int)SpoilClass.Frozen; c++)
        {
            longer &= SpoilRules.Life((SpoilClass)c, false) > 0 && SpoilRules.Life((SpoilClass)c, true) > SpoilRules.Life((SpoilClass)c, false);
        }
        Check(longer && SpoilRules.Life(SpoilClass.Packaged, false) == 0 && SpoilRules.Life(SpoilClass.Packaged, true) == 0 && SpoilRules.Life("ba:itemname_milk", false, true) == 14,
            "spoilage: every kind of fresh goods keeps longer in a fridge or a freezer; packaged goods never spoil");
        Check(SpoilRules.IsCold("ba:itemname_industrialfridge") && SpoilRules.IsCold("ba:itemname_smallindustrialfreezer") && SpoilRules.IsCold("ba:itemname_drinksfridge")
              && !SpoilRules.IsCold("ba:itemname_storageshelf") && !SpoilRules.IsCold(null),
            "spoilage: a fridge or a freezer of any kind keeps goods cold");
        Check(SpoilRules.OrderCap(2000, 4) == 8 && SpoilRules.OrderCap(2000, 0) == int.MaxValue && SpoilRules.OrderCap(2000, 90) == int.MaxValue && SpoilRules.OrderCap(1, 3) == 1,
            "spoilage: a manager orders no more of a short-lived product than sells before it spoils; goods that keep longer have no cap");
        Check(SpoilRules.RivalLoss("ba:businesstype_fruitandvegetablestore") == 900 * (SpoilRules.RivalHandlingMille + 0) / 1000
              && SpoilRules.RivalLoss("ba:businesstype_fastfoodrestaurant") > 0 && SpoilRules.RivalLoss("ba:businesstype_jewelrystore") == 0 && SpoilRules.RivalLoss(null) == 0
              && SpoilRules.RivalLoss("ba:businesstype_cafe") >= SpoilRules.RivalFresh("ba:businesstype_cafe") * SpoilRules.RivalHandlingMille / 1000,
            "spoilage: a rival shop loses its fresh share of sales to handling, and more where its goods outlive their life between deliveries");
    }

    private static void SpoilSave()
    {
        var s = new SpoilState { Told = 30 };
        SpoilPlace p = s.Place("Main%20St~3");
        SpoilRules.Add(p.Of("ba:itemname_milk"), 28, 12);
        SpoilRules.Add(p.Of("ba:itemname_milk"), 30, 4);
        SpoilRules.Add(p.Of("odd;name=x"), 29, 7);
        p.Of("gone");
        p.Turned = 30;
        p.Note(30, 3, 16, 450);
        s.Place("Side|St~1").Turned = 29;
        string line = SpoilStore.Write(s);
        SpoilState back = SpoilStore.Read(line);
        Check(back != null && SpoilStore.Write(back) == line && back.Told == 30 && back.Places.Count == 2 && back.Places["Main%20St~3"].Batches["ba:itemname_milk"].Count == 2
              && back.Places["Main%20St~3"].Batches["odd;name=x"][0].Count == 7 && !back.Places["Main%20St~3"].Batches.ContainsKey("gone") && back.Places["Side|St~1"].Turned == 29,
            "spoilage's save: every place's batches and its seven days read back to the same line, its marks escaped, an empty product left out");
        Check(SpoilStore.Read(null) != null && SpoilStore.Read(null).Places.Count == 0 && SpoilStore.Read("v=" + (SpoilStore.Version + 1) + "^N|1") == null
              && SpoilStore.Read("v=1^P|a|1|0,0|0|0|0|") == null && SpoilStore.Read("v=1^P|a|1|0,0,0,0,0,0,0|0,0,0,0,0,0,0|0,0,0,0,0,0,0|0,0,0,0,0,0,0|x=5:2,4:1") == null,
            "spoilage's save: a save from before has none (all it holds is stocked on the day it loads); another version or batches out of order read as none");
    }

    private static void LogisticsTexts()
    {
        string[] keys =
        {
            "reallife_trips_enabled", "reallife_spoil_enabled", "reallife_trips_test", "reallife_spoil_test", "reallife_trips_test_done", "reallife_trips_test_off",
            "reallife_spoil_test_done", "reallife_spoil_test_off", "reallife_meta_title_trips", "reallife_guide_trips_about", "reallife_guide_trips",
            "reallife_transaction_trips_fuel", "reallife_trips_departures", "reallife_trips_first", "reallife_trips_runs", "reallife_trips_gap",
            "reallife_trips_gap_value", "reallife_trips_next", "reallife_trips_round", "reallife_trips_minutes", "reallife_trips_moved", "reallife_trips_costs",
            "reallife_trips_costs_value", "reallife_trips_vehicles", "reallife_trips_load", "reallife_trips_on_route", "reallife_trips_waiting", "reallife_trips_parked",
            "reallife_trips_no_driver", "reallife_trips_stop_at", "reallife_trips_stop_done", "reallife_trips_road", "reallife_trips_last", "reallife_trips_none_yet",
            "reallife_trips_note", "reallife_trips_send_body", "reallife_trips_sent", "reallife_trips_sent_none", "reallife_spoil_col", "reallife_spoil_tonight",
            "reallife_spoil_days", "reallife_spoil_today", "reallife_spoil_factory", "reallife_spoil_share", "reallife_spoil_note",
            "reallife_trips_tomorrow", "reallife_trips_on_day", "reallife_ui_bizops_sent_today"
        };
        Check(AllIn(keys, out string missing), "trips and spoilage texts: every key in English, Portuguese and Chinese (" + missing + ")");
        Dictionary<string, string> en = LocaleFile("en");
        bool told = false;
        foreach (KeyValuePair<string, string> row in en)
        {
            told |= row.Key.StartsWith("reallife_changes_", StringComparison.Ordinal) && !row.Key.EndsWith("_title", StringComparison.Ordinal)
                    && row.Value.Contains("delivery trips") && row.Value.Contains("spoil");
        }
        Check(told, "trips and spoilage texts: What's new tells of delivery trips and food spoilage");
        Check(en.TryGetValue("reallife_spoil_note", out string note) && note.Length <= 240 && en.TryGetValue("reallife_guide_trips", out string guide)
              && guide.Contains("{spoil_produce}") && guide.Contains("{trips_unload}") && guide.Contains("<b>Delivery trips</b>") && guide.Contains("<b>Food spoilage</b>"),
            "trips and spoilage texts: the notice fits a toast; the Guide's page names both options and the rules' figures");
    }

    // The food shelf life slider: the usual pace leaves every figure as it was, the ends scale as stated, a change keeps the share
    // of life used, a place's pace is saved only when it is not the usual, and the option is on both interfaces' tables.
    private static void SpoilPace()
    {
        Func<int> was = SpoilRules.PaceSource;
        try
        {
            SpoilRules.PaceSource = null;
            bool usual = SpoilRules.Pace == 100 && SpoilRules.Life(SpoilClass.Produce, false) == 6 && SpoilRules.Life(SpoilClass.Produce, true) == 12
                         && SpoilRules.Life("ba:itemname_milk", false, true) == 14 && SpoilRules.Life(SpoilClass.Frozen, true) == 90 && SpoilRules.Life(SpoilClass.Meat, false) == 3
                         && SpoilRules.Life(SpoilClass.Packaged, true) == 0 && SpoilRules.Life("ba:itemname_somethingnew", true, false) == 6;
            SpoilRules.PaceSource = () => 100;
            usual &= SpoilRules.Life(SpoilClass.Bakery, false) == 4 && SpoilRules.Life(SpoilClass.Dairy, true) == 14 && SpoilRules.Scale(7, 100) == 7
                     && SpoilRules.OrderCap(2000, SpoilRules.Life(SpoilClass.Bakery, false)) == 8
                     && SpoilRules.RivalLoss("ba:businesstype_fastfoodrestaurant") == 650 * (SpoilRules.RivalHandlingMille + 0) / 1000;
            Check(usual, "spoilage pace: the usual pace, set or not, leaves every shelf life, the managers' cap and the rivals' loss as they were");
            SpoilRules.PaceSource = () => SpoilRules.PaceLeast;
            bool quick = SpoilRules.Life(SpoilClass.Produce, false) == 2 && SpoilRules.Life(SpoilClass.Dairy, true) == 4 && SpoilRules.Life(SpoilClass.Frozen, true) == 23
                         && SpoilRules.Life(SpoilClass.Meat, false) == 1 && SpoilRules.Life(SpoilClass.Packaged, false) == 0;
            SpoilRules.PaceSource = () => SpoilRules.PaceMost;
            bool slow = SpoilRules.Life(SpoilClass.Produce, false) == 24 && SpoilRules.Life(SpoilClass.Dairy, true) == 56 && SpoilRules.Life(SpoilClass.Frozen, true) == 360
                        && SpoilRules.Life(SpoilClass.Packaged, true) == 0 && SpoilRules.Life(SpoilClass.Meat, false) == 12;
            SpoilRules.PaceSource = () => 5000;
            bool clamped = SpoilRules.Pace == SpoilRules.PaceMost && SpoilRules.ClampPace(-3) == SpoilRules.PaceLeast && SpoilRules.Scale(1, SpoilRules.PaceLeast) == 1 && SpoilRules.Scale(0, 200) == 0;
            SpoilRules.PaceSource = () => 200;
            bool twice = SpoilRules.Life("ba:itemname_milk", false, false) == 10 && SpoilRules.OrderCap(1000, SpoilRules.Life(SpoilClass.Bakery, false)) == int.MaxValue;   // eight days is no longer a short life
            Check(quick && slow && clamped && twice,
                "spoilage pace: a quarter of the time and four times as long scale every life in whole days, never under one day and never for goods that do not spoil; a value past the ends is held to them");
        }
        finally
        {
            SpoilRules.PaceSource = was;
        }

        // Stock five days old of a life of 6 is five sixths through it; at twice the life it is ten days old, still two thirds through.
        var b = new List<Cohort> { new Cohort(4, 4), new Cohort(7, 2) };
        SpoilRules.Rebase(b, 6, 100, 200, 9);
        bool longer = b.Count == 2 && b[0].Day == 9 - 10 && b[1].Day == 9 - 4 && SpoilRules.Expired(b, 12, 9) == 0;
        var half = new List<Cohort> { new Cohort(6, 5) };
        SpoilRules.Rebase(half, 6, 100, 200, 9);
        bool same = half[0].Day == 3 && SpoilRules.Expired(half, 12, 3 + 11) == 0 && SpoilRules.Expired(half, 12, 3 + 12) == 5;
        SpoilRules.Rebase(half, 6, 200, 100, 9);
        same &= half.Count == 1 && half[0].Day == 6;
        Check(longer && same, "spoilage pace: a longer life makes stock last longer from now on and no fresher than it is; changing back gives the age it had");
        // Shorter: stock near the end of its life is not thrown out by the change itself, and what was already due stays due.
        int life = SpoilRules.Scale(6, 25);
        var near = new List<Cohort> { new Cohort(2, 1), new Cohort(4, 3), new Cohort(8, 2) };
        SpoilRules.Rebase(near, 6, 100, 25, 9);
        bool kept = SpoilRules.Total(near) == 6 && SpoilRules.Expired(near, life, 9) == 1;
        var fresh = new List<Cohort> { new Cohort(4, 3), new Cohort(8, 2) };
        SpoilRules.Rebase(fresh, 6, 100, 25, 9);
        kept &= SpoilRules.Expired(fresh, life, 9) == 0 && SpoilRules.SpoilsIn(fresh, life, 9) >= 1;
        var tiny = new List<Cohort> { new Cohort(8, 2) };
        SpoilRules.Rebase(tiny, 3, 100, 25, 9);
        Check(kept && SpoilRules.Total(tiny) == 2 && SpoilRules.Expired(tiny, SpoilRules.Scale(3, 25), 9) == 0,
            "spoilage pace: a shorter life never throws out at once what had not spoiled, keeps every piece, and keeps what had spoiled due");
        var none = new List<Cohort> { new Cohort(2, 3) };
        SpoilRules.Rebase(none, 6, 100, 100, 9);
        SpoilRules.Rebase(none, 0, 100, 300, 9);
        Check(none.Count == 1 && none[0].Day == 2, "spoilage pace: no change of pace, and goods that never spoil, leave batches as they are");

        var s = new SpoilState();
        SpoilRules.Add(s.Place("a~1").Of("ba:itemname_milk"), 5, 3);
        s.Place("b~1").Pace = 150;
        s.Place("b~1").Turned = 4;
        string line = SpoilStore.Write(s);
        SpoilState back = SpoilStore.Read(line);
        string usualLine = SpoilStore.Write(new SpoilState());
        string ring = "0,0,0,0,0,0,0";
        string head = "v=1^P|a|1|" + ring + "|" + ring + "|" + ring + "|" + ring + "|";
        Check(back != null && SpoilStore.Write(back) == line && back.Places["a~1"].Pace == 100 && back.Places["b~1"].Pace == 150 && line.Contains("|150^")
              && usualLine == "v=1^N|-1" && SpoilStore.Read(head + "|10") == null && SpoilStore.Read(head + "|x") == null && SpoilStore.Read(head + "|400") != null
              && SpoilStore.Read(head) != null && SpoilStore.Read(head).Places["a"].Pace == 100,
            "spoilage pace: a place's pace is saved only when it is not the usual, so a save from before reads at the usual pace and writes the same line as before; a pace out of range reads as none");

        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), guide = ModSource(@"Economy\Logistics\LogisticsGuide.cs");
        Check(settings.Contains("LivingSpoilagePaceId = \"living_spoilage_pace\"") && settings.Contains("public static int LivingSpoilagePace = 100;")
              && settings.Contains("LivingSpoilagePace = global::RealLifeOverhaul.Economy.SpoilRules.ClampPace(Int(modId, LivingSpoilagePaceId, LivingSpoilagePace))")
              && settings.Contains("GoingPublic.InSession ? global::RealLifeOverhaul.Economy.SpoilRules.PaceUsual"),
            "spoilage pace: the option is saved and read back, held to its range, and is the usual one in a Going Public session so every machine spoils the same");
        TreeRow row = OptionsTree.Row("living_spoilage_pace");
        Check(mod.Contains(".AddSlider(Settings.LivingSpoilagePaceId, \"reallife_spoil_pace\", Economy.SpoilRules.PaceLeast, Economy.SpoilRules.PaceMost, Settings.LivingSpoilagePace,")
              && row != null && !row.IsButton && OptionsTree.SectionOf("living_spoilage_pace").Id == "trips" && Array.IndexOf(row.Needs, "living_spoilage") >= 0
              && row.TipKey == "reallife_opt_tip_living_spoilage_pace" && tree.Contains(".Opt(\"living_spoilage_pace\"")
              && guide.Contains("Settings.LivingSpoilagePaceId") && guide.Contains("GoingPublic.SpoilPaceSentence"),
            "spoilage pace: the slider is on the options page's trips and spoilage section, needs the spoilage switch, has its sentence, and the Guide's feature owns it, so the old pages and the kit's draw it from the same row");
        Dictionary<string, string> en = LocaleFile("en");
        Check(en.TryGetValue("reallife_spoil_pace", out string label) && label == "Food shelf life" && en.ContainsKey("reallife_opt_tip_living_spoilage_pace")
              && en.ContainsKey("reallife_gp_aside_spoil_pace") && en["reallife_guide_trips"].Contains("Food shelf life"),
            "spoilage pace: its label, sentence, Going Public line and Guide paragraph are in English");
    }

    private static readonly string ColdFurnitureFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\ShopGoods\cold-furniture-3682.json"));

    // Cold storage for the goods the game lets into no cold shelf (a burger, a hot dog, pizza, a kebab, chips, dough, raw meat): what the
    // game's own data says goes where, how much room each fridge gives, who is covered (the newest pieces, up to the room), each part's own
    // life, the slider scaling both, and that a product with a cold shelf of its own and a home's fridge are left as they were.
    private static void SpoilCold()
    {
        if (!File.Exists(ColdFurnitureFile))
        {
            Check(false, "cold storage: the game's fridges are read from " + ColdFurnitureFile);
            return;
        }
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(ColdFurnitureFile));
        JsonElement furniture = doc.RootElement.GetProperty("furniture"), goods = doc.RootElement.GetProperty("goods");
        var shown = new HashSet<string>(StringComparer.Ordinal);
        bool shelves = true, staff = true, rooms = true;
        int count = 0;
        foreach (JsonProperty f in furniture.EnumerateObject())
        {
            count++;
            bool shelf = (f.Value.GetProperty("type").GetInt32() & 0x40) != 0;   // ItemType.ShowcaseShelf
            foreach (JsonElement one in f.Value.GetProperty("shows").EnumerateArray())
            {
                if (shelf && SpoilRules.IsCold(f.Name))
                {
                    shown.Add(one.GetString());
                }
            }
            string controller = f.Value.GetProperty("controller").GetString();
            shelves &= !shelf || controller == "ShowcaseShelfController";
            staff &= shelf || controller == "FridgeController";
            rooms &= (SpoilRules.ColdRoom(f.Name) > 0) == !f.Name.Contains("drinksfridge");   // every fridge of the game has a room in the mod but the drinks fridges
        }
        string[] noShelf = { "burger", "hotdog", "pizza", "kabob", "frenchfries", "dough", "groundbeef", "rawsausage", "chickenbreast", "milk", "apple", "croissant", "salad" };
        bool none = true;
        foreach (string g in noShelf)
        {
            none &= goods.TryGetProperty("ba:itemname_" + g, out JsonElement _) && !shown.Contains("ba:itemname_" + g) && SpoilRules.Of("ba:itemname_" + g, false) != SpoilClass.Packaged;
        }
        Check(none && shown.Contains("ba:itemname_freshfood") && shown.Contains("ba:itemname_frozenfood") && shown.Contains("ba:itemname_icecream") && shelves && staff && rooms && count == 7,
            "cold storage, the game's data: no fridge or freezer shelf lists a burger, hot dog, pizza, kebab, chips, dough, raw meat, milk, fruit, bakery or salad, only fresh food, frozen food and ice cream (and drinks); every fridge of the game has a room in the mod but the drinks fridges");
        Check(SpoilRules.ColdRoom("ba:itemname_industrialfridge") == 1000 && SpoilRules.ColdRoom("ba:itemname_industrialfreezer") == 1000 && SpoilRules.ColdRoom("ba:itemname_smallindustrialfreezer") == 500
              && SpoilRules.ColdRoom("ba:itemname_standardfridge") == 50 && SpoilRules.ColdRoom("ba:itemname_luxuryfridge") == 50 && SpoilRules.ColdRoom("ba:itemname_drinksfridge") == 0
              && SpoilRules.ColdRoom("ba:itemname_largedrinksfridge") == 0 && SpoilRules.ColdRoom(null) == 0 && SpoilRules.ColdRoom("ba:itemname_storageshelf") == 0,
            "cold storage: an industrial fridge or freezer keeps 1,000 pieces cold, a small freezer 500, a staff fridge 50, a drinks fridge nothing");
        var shareA = new List<int>();
        SpoilRules.Share(new List<int> { 700, 500, 300 }, new List<string> { "a", "b", "c" }, 1000, shareA);
        var shareB = new List<int>();
        SpoilRules.Share(new List<int> { 100, 100 }, new List<string> { "b", "a" }, 101, shareB);
        var allCovered = new List<int>();
        SpoilRules.Share(new List<int> { 300, 200 }, new List<string> { "a", "b" }, 1000, allCovered);
        var noRoom = new List<int>();
        SpoilRules.Share(new List<int> { 300, 200 }, new List<string> { "a", "b" }, 0, noRoom);
        Check(shareA[0] == 467 && shareA[1] == 333 && shareA[2] == 200 && shareB[0] == 50 && shareB[1] == 51
              && allCovered[0] == 300 && allCovered[1] == 200 && noRoom[0] == 0 && noRoom[1] == 0,
            "cold storage: a place's rooms add up and are shared over its goods in proportion to their stock, whole pieces adding to the room exactly, a tie going to the lower name whatever the order, not 1,000 for each good");

        // The rule on batches: a restaurant's burgers, life 4 out of the cold and 8 in it (made food).
        int life = SpoilRules.Life(SpoilClass.Prepared, false), cold = SpoilRules.Life(SpoilClass.Prepared, true);
        var burgers = new List<Cohort> { new Cohort(5, 40) };
        bool bare = life == 4 && cold == 8 && SpoilRules.Expired(burgers, life, cold, 0, 8) == 0
                    && SpoilRules.Expired(burgers, life, cold, 0, 9) == 40 && SpoilRules.SpoilsIn(burgers, life, cold, 0, 5) == 4;
        Check(bare, "cold storage: burgers at a restaurant with no cold furniture keep 4 days, as before");
        int covers = Math.Min(40, SpoilRules.ColdRoom("ba:itemname_industrialfreezer"));
        bool freezer = covers == 40 && SpoilRules.Expired(burgers, life, cold, covers, 9) == 0 && SpoilRules.Expired(burgers, life, cold, covers, 12) == 0
                       && SpoilRules.Expired(burgers, life, cold, covers, 13) == 40 && SpoilRules.SpoilsIn(burgers, life, cold, covers, 5) == 8;
        Check(freezer, "cold storage: 40 burgers with a freezer that covers them keep 8 days");
        var held = new List<Cohort> { new Cohort(5, 30), new Cohort(7, 30), new Cohort(9, 30) };
        int part = SpoilRules.ColdRoom("ba:itemname_standardfridge");   // a staff fridge's room against 90 pieces
        bool split = part == 50 && SpoilRules.Expired(held, life, cold, part, 9) == 30 && SpoilRules.Expired(held, life, cold, part, 11) == 40 && SpoilRules.Expired(held, life, cold, part, 15) == 60
                     && SpoilRules.Expired(held, life, cold, part, 17) == 90 && SpoilRules.Expired(held, life, 0, 0, 12) == 60 && SpoilRules.SpoilsIn(held, life, cold, part, 5) == 4;
        var thrown = new List<Cohort>(held);
        int gone = SpoilRules.Take(thrown, SpoilRules.Expired(held, life, cold, part, 15), null);
        split &= gone == 60 && thrown.Count == 1 && thrown[0].Day == 9 && thrown[0].Count == 30;
        Check(split, "cold storage: with more stock than the furniture covers (a staff fridge's 50 of 90), the newest pieces are the cold ones, a batch across the line is split by pieces, the covered part and the rest each keep their own life, and the day's throwing out takes the oldest first");
        var oneBatch = new List<Cohort> { new Cohort(6, 120) };
        Check(SpoilRules.Expired(oneBatch, life, cold, 50, 10) == 70 && SpoilRules.Expired(oneBatch, life, cold, 50, 14) == 120 && SpoilRules.Expired(oneBatch, life, cold, 500, 10) == 0
              && SpoilRules.Expired(oneBatch, life, cold, -5, 10) == 120 && SpoilRules.Expired(oneBatch, life, 0, 50, 99) == 70 && SpoilRules.SpoilsIn(oneBatch, life, cold, 120, 6) == 8,
            "cold storage: one batch is split by pieces too, a room larger than the stock covers all of it, a negative room covers none, and goods whose cold life is never leave the covered part alone");

        Func<int> was = SpoilRules.PaceSource;
        try
        {
            SpoilRules.PaceSource = () => 200;
            int slowLife = SpoilRules.Life(SpoilClass.Prepared, false), slowCold = SpoilRules.Life(SpoilClass.Prepared, true);
            var one = new List<Cohort> { new Cohort(5, 10), new Cohort(6, 10) };
            Check(slowLife == 8 && slowCold == 16 && SpoilRules.Expired(one, slowLife, slowCold, 10, 12) == 0 && SpoilRules.Expired(one, slowLife, slowCold, 10, 13) == 10
                  && SpoilRules.Expired(one, slowLife, slowCold, 10, 22) == 20 && SpoilRules.SpoilsIn(one, slowLife, slowCold, 10, 5) == 8,
                "cold storage: the shelf life slider scales both lives, the covered part's and the rest's");
        }
        finally
        {
            SpoilRules.PaceSource = was;
        }

        // The game side, read as source: what is left alone, where the rule stops, what the pages say.
        string game = ModSource(@"Economy\Logistics\LogisticsGame.Spoil.cs");
        string look = MemberText(game, "public static void Spoilable(BuildingRegistration reg, List<string> items, List<int> lives, List<int> chilled");
        Check(look.Contains("bool inside = cold && ShownCold(cargo.itemName);") && look.Contains("covered |= !ShownCold(cargo.itemName);") && look.Contains("if (IsShop(reg))")
              && look.Contains("if (room > 0 && (!shown || roomCovers))") && look.Contains("CoverStock.Add(shown ? Outside[i] : Pieces[i]);")
              && look.Contains("roomCovers = true;") && MemberText(game, "public static bool IsShop(BuildingRegistration reg)").Contains("type != Residential"),
            "cold storage: a product with a cold shelf of its own is cold inside a fridge as before, and a fridge's room does not help it: outside one only a cold room covers it "
            + "(LogisticsChecks.Cold.cs); a home's fridge is not shop equipment");
        string spoil = ModSource(@"Economy\Logistics\LogisticsDirector.Spoil.cs"), place = ModSource(@"Economy\Logistics\SpoilState.cs"), store = ModSource(@"Economy\Logistics\SpoilStore.cs");
        Check(spoil.Contains("SpoilRules.Expired(kv.Value, life, coldLife, at >= 0 ? _spoilChilled[at] : 0, today)") && spoil.Contains("p.Chilled.TryGetValue(item, out int cold)")
              && place.Contains("not saved") && !store.Contains("Chilled") && !store.Contains("ColdLives"),
            "cold storage: the turn of a day and the stock page read the covered count, which is read again from the furniture and never saved");
        string stock = ModSource(@"Ui\BizMan\Ops\BizManScreen.Trips.cs");
        Check(stock.Contains("TripsDirector.Instance.Chilled(place, item)") && stock.Contains("reallife_spoil_with_cold"), "cold storage: the stock page's Spoils in cell says how many pieces are kept cold");
        Dictionary<string, string> en = LocaleFile("en");
        string guidePage = en.TryGetValue("reallife_guide_trips", out string g1) ? g1 : "", tip = en.TryGetValue("reallife_opt_tip_living_spoilage", out string t1) ? t1 : "";
        Check(en.TryGetValue("reallife_spoil_with_cold", out string cell) && cell.Contains("{when}") && cell.Contains("{cold}")
              && guidePage.Contains("fresh food, frozen food and ice cream") && guidePage.Contains("burgers, hot dogs, pizza, kebabs") && guidePage.Contains("{cold_big}") && guidePage.Contains("a drinks fridge keeps nothing but drinks") && guidePage.Contains("a fridge at home does not count") && guidePage.Contains("<b>Spoils in</b>")
              && en["reallife_spoil_note"].Length <= 240 && en["reallife_spoil_note"].Contains("how much each covers") && tip.Length <= 190 && tip.Split(' ').Length <= 32 && tip.Contains("Fridges and freezers at your shops")
              && WhatsNewHas(en, "kept cold by the fridges and freezers at your shops"),
            "cold storage texts: the Guide, the notice and the option's tip say which goods go inside a fridge and what a fridge covers for the rest, the stock cell has its words, What's new tells of it");
        string docs = File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\delivery-trips.md")));
        Check(docs.Contains("Cold storage: which products go inside a fridge") && docs.Contains("1,000 pieces for an industrial fridge") && docs.Contains("The **newest** pieces are the covered ones"),
            "cold storage: the feature page states the rule, the rooms and which pieces are covered");
    }
}
