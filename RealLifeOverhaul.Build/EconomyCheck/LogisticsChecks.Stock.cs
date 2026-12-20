using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

internal static partial class Program
{
    // Stock that a warehouse says it sent and a shop never got (Economy/Logistics): a full vehicle shared over all the stops, every
    // piece accounted for in every ending of a trip, the day's tally and its line, nothing arriving spoiled at once at any pace,
    // thrown-out food not written as goods sent, and the player told.
    private static void StockSent()
    {
        TripShares();
        TripEndings();
        TripTallyBook();
        SpoilArrival();
        StockSentSource();
    }

    private static int AllotRun(int[] wantBoxes, int size, int pool, int room, int start, int[] pieces)
    {
        int stops = wantBoxes.Length;
        var stopOf = new int[stops];
        var poolOf = new int[stops];
        var wanted = new int[stops];
        var sizes = new int[stops];
        for (int i = 0; i < stops; i++)
        {
            stopOf[i] = i;
            wanted[i] = wantBoxes[i] * size;
            sizes[i] = size;
        }
        return TripRules.Allot(stops, stopOf, poolOf, wanted, sizes, stops, start, room, new[] { pool }, pieces);
    }

    private static void TripShares()
    {
        // Eight shops each wanting ten boxes, a vehicle of sixteen: the first two used to take it all and six got nothing, every day.
        var pieces = new int[8];
        int used = AllotRun(new[] { 10, 10, 10, 10, 10, 10, 10, 10 }, 10, 100000, 16, 0, pieces);
        bool every = used == 16;
        int total = 0;
        for (int i = 0; i < pieces.Length; i++)
        {
            every &= pieces[i] == 20;
            total += pieces[i];
        }
        var old = new int[8];
        int left = 16;
        for (int i = 0; i < old.Length; i++)
        {
            old[i] = TripRules.Fit(100, 10, ref left);
        }
        Check(every && total == 160 && old[0] == 100 && old[1] == 60 && old[2] == 0 && old[7] == 0,
            "stock sent: a full vehicle shares its boxes over every stop of the route, where the old fill gave the first two stops everything and the last six nothing");
        // Fewer boxes than stops: the stop the round begins at moves with the day, so every stop is served in turn.
        var days = new bool[5];
        for (int day = 0; day < 5; day++)
        {
            var p = new int[5];
            AllotRun(new[] { 3, 3, 3, 3, 3 }, 10, 1000, 2, day, p);
            for (int i = 0; i < 5; i++)
            {
                days[i] |= p[i] > 0;
            }
        }
        bool turn = true;
        foreach (bool d in days)
        {
            turn &= d;
        }
        Check(turn, "stock sent: when the boxes are fewer than the stops each stop is first in its turn, so none is left out every day");
        // A shared stock: four stops want 40 each of one product and the warehouse holds 50: none over its want, the stock all given, no stop empty.
        var shared = new int[4];
        int boxes = AllotRun(new[] { 4, 4, 4, 4 }, 10, 50, 100, 0, shared);
        int sum = 0;
        bool fair = boxes == 5;
        for (int i = 0; i < 4; i++)
        {
            sum += shared[i];
            fair &= shared[i] <= 40 && shared[i] >= 10;
        }
        Check(fair && sum == 50, "stock sent: a product the warehouse holds too little of is shared over the stops that want it, none given more than it wants, all of it given");
        // Pieces never over the want, the pool or the room; a partly filled last box counts as a box.
        var part = new int[2];
        int partBoxes = AllotRun(new[] { 1, 1 }, 10, 15, 5, 0, part);
        Check(partBoxes == 2 && part[0] == 10 && part[1] == 5 && TripRules.Allot(0, new int[0], new int[0], new int[0], new int[0], 0, 0, 5, new int[0], new int[0]) == 0
              && AllotRun(new[] { 2 }, 10, 100, 0, 0, new int[1]) == 0,
            "stock sent: a box is never more than its size, a want or the stock, and nothing is loaded with no room");
        // Several products at one stop each take a turn, so the first product does not take the stop's whole share.
        var stopOf = new[] { 0, 0 };
        var poolOf = new[] { 0, 1 };
        var wants = new[] { 100, 100 };
        var sizes = new[] { 10, 10 };
        var got = new int[2];
        TripRules.Allot(2, stopOf, poolOf, wants, sizes, 1, 0, 6, new[] { 1000, 1000 }, got);
        Check(got[0] == 30 && got[1] == 30, "stock sent: a stop's products take the boxes by turns, so a long list of goods is not cut off at its second product");
    }

    // Units through a trip in every ending. A warehouse, three shops and a trip are modelled with the mod's own rules (Allot, Settle,
    // the trip's stops and the save's line); every piece is in the warehouse, on a stop's shelves or recorded lost, never anywhere else.
    private static void TripEndings()
    {
        string[] endings =
        {
            "arrives", "late", "no driver", "no manager", "full shop", "closed shop", "day ends", "save and load", "option off", "city left", "stale", "stop left",
            "warehouse sold some", "game counted none"
        };
        bool all = true;
        string failed = "none";
        foreach (string ending in endings)
        {
            bool ok = TripEnding(ending, out string why);
            all &= ok;
            failed = ok ? failed : ending + ": " + why;
        }
        Check(all, "stock sent: every piece is in the warehouse, on a shop's shelves or counted lost in every ending (" + failed + ")");
    }

    private static bool TripEnding(string ending, out string why)
    {
        why = string.Empty;
        const int ShopRoom = 1000;
        int warehouse = 500;
        var shop = new[] { 0, 0, 0 };
        int lostPieces = 0;
        var want = new[] { 120, 120, 120 };
        const int room = 20, size = 10;
        int initial = warehouse;
        // The departure.
        bool away = ending == "no driver" || ending == "no manager";
        var tally = new RouteTally();
        tally.Clear(10, "W");
        var trip = new Trip { Plan = "p", From = "w", Slot = 0 };
        if (!away)
        {
            var stopOf = new[] { 0, 1, 2 };
            var pieces = new int[3];
            int[] pool = { warehouse };
            TripRules.Allot(3, stopOf, new[] { 0, 0, 0 }, want, new[] { size, size, size }, 3, 10, room, pool, pieces);
            for (int k = 0; k < 3; k++)
            {
                var st = new TripStop { Place = "s" + k, Arrive = 100 + k * 30, Loaded = pieces[k] };
                st.Items.Add("x");
                st.Pieces.Add(pieces[k]);
                trip.Stops.Add(st);
                tally.Left += want[k] - pieces[k];
            }
            trip.Out = true;
            trip.Depart = 60;
            trip.Back = 300;
            tally.Taken = trip.Pieces();
            tally.Runs = 1;
        }
        else
        {
            tally.Left = want[0] + want[1] + want[2];
            tally.Why = ending == "no driver" ? TripWhy.NoDriver : TripWhy.NoManager;
        }
        if (ending == "save and load" || ending == "option off" || ending == "city left")
        {
            // The line the save keeps, read back: the trip comes back as it was, with what each stop was loaded with.
            var state = new TripState();
            state.Trips.Add(trip);
            TripState back = TripStore.Read(TripStore.Write(state));
            if (back == null || back.Trips.Count != 1 || back.Trips[0].Pieces() != trip.Pieces() || back.Trips[0].LoadedPieces() != trip.LoadedPieces()
                || back.Trips[0].Stops.Count != trip.Stops.Count || back.Trips[0].Carried() != trip.Carried())
            {
                why = "the saved trip is not the trip";
                return false;
            }
            trip = back.Trips[0];
        }
        // The stops.
        for (int k = 0; k < trip.Stops.Count; k++)
        {
            TripStop st = trip.Stops[k];
            if (ending == "day ends" && k == 1)
            {
                tally.Day = 10;   // the day's tally is read at the turn; the stop falls in the next day's
                tally = new RouteTally();
                tally.Clear(11, "W");
            }
            if (ending == "stale")
            {
                break;
            }
            int load = st.Pieces[0], held = warehouse, moved, credited;
            st.Done = true;
            if (ending == "stop left" && k == 1)
            {
                tally.Returned += load;
                st.Pieces[0] = 0;
                continue;
            }
            moved = Math.Min(load, warehouse);
            if (ending == "warehouse sold some" && k == 0)
            {
                warehouse -= 30;   // sold or used between the departure and the stop
                held = warehouse;
                moved = Math.Min(load, warehouse);
            }
            if (ending == "full shop" && k == 2)
            {
                moved = Math.Min(moved, Math.Max(0, ShopRoom - 1000));   // no room on its shelves: the game hands the goods back
            }
            credited = ending == "game counted none" && k == 2 ? 0 : moved;
            TripWhy kind = TripRules.Settle(load, held, moved, credited, out int delivered, out int handed, out int gone);
            if (delivered + handed + gone != load)
            {
                why = "settle does not add up";
                return false;
            }
            if ((handed > 0 && kind == TripWhy.None) || (gone > 0 && (kind & TripWhy.Lost) == 0))
            {
                why = "a failure with no reason";
                return false;
            }
            warehouse -= moved;
            shop[k] += delivered;
            lostPieces += gone;
            tally.Delivered += delivered;
            tally.Returned += handed;
            tally.Lost += gone;
            st.Pieces[0] = delivered;
        }
        if (ending == "stale")
        {
            int carried = trip.Carried();
            tally.Returned += carried;
        }
        int now = warehouse + shop[0] + shop[1] + shop[2] + lostPieces;
        if (ending == "warehouse sold some")
        {
            now += 30;
        }
        if (now != initial)
        {
            why = "pieces " + initial + " before and " + now + " after";
            return false;
        }
        if (!away && ending != "day ends" && TripTally.Unaccounted(tally) != 0)
        {
            why = "the tally is out by " + TripTally.Unaccounted(tally);
            return false;
        }
        return true;
    }

    private static void TripTallyBook()
    {
        var book = new TripTally();
        RouteTally a = book.Of("a", 5, "North");
        a.Runs = 2;
        a.Taken = 100;
        a.Delivered = 70;
        a.Returned = 20;
        a.Lost = 10;
        a.Left = 40;
        a.Why = TripWhy.Full | TripWhy.ShelvesFull;
        book.Of("b", 6, "South").Runs = 1;
        book.Of("quiet", 5, "Idle");
        var written = new List<KeyValuePair<string, RouteTally>>();
        int n = book.Take(6, false, written);
        string line = TripTally.Line(a);
        Check(n == 2 && written[0].Key == "a" && written[1].Key == "quiet" && book.Peek("b", 6) != null && book.Peek("a", 5) == null && written[1].Value.Quiet && !a.Quiet
              && TripTally.Unaccounted(a) == 0
              && line == "Delivery trips (day 5, North): 2 run(s), taken 100 piece(s), delivered 70, returned 20, lost 10; wanted but not loaded 40; because: vehicle full, shelves and storage full.",
            "stock sent: a route's day is one line, units taken, delivered, returned and lost and what was left behind and why, written once the day has turned");
        RouteTally again = book.Of("b", 7, "South");
        Check(again.Day == 7 && again.Runs == 0 && book.Take(0, true, written) == 1 && book.Peek("b", 7) == null,
            "stock sent: a new day starts a route's tally afresh, and standing down writes every day that is open");
        Check(TripTally.First(TripWhy.Full | TripWhy.NoDriver) == TripWhy.NoDriver && TripTally.First(TripWhy.Full | TripWhy.NoStock) == TripWhy.NoStock && TripTally.First(TripWhy.None) == TripWhy.None
              && TripTally.ReasonKey(TripWhy.ShelvesFull) == "reallife_trips_why_shelves" && TripTally.AdviceKey(TripWhy.Full) == "reallife_trips_fix_full",
            "stock sent: the reason a player is told first is the one they can mend soonest, and each reason has its words and its advice");
        // The log: a run keeps what was loaded, left behind and why; a log from before reads as none of these.
        var s = new TripState();
        s.Log.Add(new TripLog { Day = 3, Plan = "p", Pieces = 40, Loaded = 60, Left = 25, Why = (int)(TripWhy.Full | TripWhy.ShelvesFull) });
        var trip = new Trip { Plan = "p", From = "w", Slot = 0, Out = true, Depart = 60, Back = 200 };
        var stop = new TripStop { Place = "a~1", Arrive = 100, Loaded = 12 };
        stop.Items.Add("x");
        stop.Pieces.Add(9);
        trip.Stops.Add(stop);
        s.Trips.Add(trip);
        TripState back = TripStore.Read(TripStore.Write(s));
        string olderLog = "v=1^L|3|60|p|0|2|40|7|8|5400|60|120|300^D|-1";
        TripState older = TripStore.Read(olderLog);
        Check(back != null && back.Log[0].Loaded == 60 && back.Log[0].Left == 25 && back.Log[0].Why == (int)(TripWhy.Full | TripWhy.ShelvesFull) && back.Trips[0].Stops[0].Loaded == 12
              && TripStore.Write(back) == TripStore.Write(s) && older != null && older.Log[0].Loaded == 0 && older.Log[0].Pieces == 40
              && TripStore.Read("v=1^L|3|60|p|0|2|40|7|8|5400|60|120|300|1|2") == null,
            "stock sent: the save keeps what each stop was loaded with and each run's loaded, left behind and why; a save from before reads as none of them");
    }

    // Goods that come to a place read at another pace arrive not yet due if they were not due where they came from, at every pace.
    private static void SpoilArrival()
    {
        int[] paces = { SpoilRules.PaceLeast, 50, 75, 100, 150, 200, 300, SpoilRules.PaceMost };
        int[] lives = { 3, 4, 5, 6, 7, 8, 12, 14, 90 };
        bool never = true;
        bool kept = true;
        bool fresh = true;
        string sample = "none";
        foreach (int usual in lives)
        {
            foreach (int from in paces)
            {
                foreach (int to in paces)
                {
                    int was = SpoilRules.Scale(usual, from), now = SpoilRules.Scale(usual, to);
                    for (int age = 0; age <= was + 2; age++)
                    {
                        var batch = new List<Cohort> { new Cohort(100 - age, 7) };
                        SpoilRules.Arrive(batch, usual, from, to, 100);
                        kept &= SpoilRules.Total(batch) == 7;
                        bool due = SpoilRules.Expired(batch, now, 100) > 0;
                        if (age < was && due)
                        {
                            never = false;
                            sample = "life " + usual + " pace " + from + " to " + to + " age " + age;
                        }
                        if (age == 0 && due)
                        {
                            fresh = false;
                        }
                    }
                }
            }
        }
        Check(never && fresh && kept,
            "stock sent: goods arriving at a place that reads age at another pace are not thrown out at once if they were not due, and fresh goods never, at every pace and life (" + sample + ")");
        // The old way used the cold life for goods that came to a warm place: three days of meat at a quarter pace was thrown out on arrival.
        var meat = new List<Cohort> { new Cohort(98, 4) };
        int cold = SpoilRules.UsualLife("ba:itemname_groundbeef", false, true);
        SpoilRules.Rebase(meat, cold, 100, SpoilRules.PaceLeast, 100);
        bool wasThrown = SpoilRules.Expired(meat, SpoilRules.Scale(3, SpoilRules.PaceLeast), 100) > 0;
        var warm = new List<Cohort> { new Cohort(98, 4) };
        SpoilRules.Arrive(warm, 3, 100, SpoilRules.PaceLeast, 100);
        Check(wasThrown && SpoilRules.Expired(warm, SpoilRules.Scale(3, SpoilRules.PaceLeast), 100) == 0,
            "stock sent: goods arriving are aged by the life of the place they come to, not the fridge's, which had thrown meat out the day it came at a short shelf life");
    }

    // Goods out of the cold: the share of the life used goes with them, so nothing long kept is thrown out the night it comes to a shop, and nothing is made fresh.
    private static void OutOfColdChecks()
    {
        bool kept = true, safe = true, due = true, order = true;
        foreach (int cold in new[] { 8, 14, 30, 45, 90 })
        {
            foreach (int life in new[] { 3, 4, 6, 8 })
            {
                foreach (bool freezer in new[] { false, true })   // covered by a room (its own count of cold pieces), or in a fridge or a freezer of the goods' own (the place's one life of them)
                {
                    int last = -1;
                    for (int age = 0; age <= cold + 2 && cold > life; age++)
                    {
                        var batch = new List<Cohort> { new Cohort(100 - age, 7) };
                        SpoilRules.OutOfCold(batch, freezer ? 7 : 0, freezer ? cold : 3, freezer ? 0 : cold, life, 100);
                        int came = 100 - batch[0].Day;
                        kept &= SpoilRules.Total(batch) == 7;
                        safe &= age >= cold || SpoilRules.Expired(batch, life, 100) == 0;
                        due &= age < cold || SpoilRules.Expired(batch, life, 100) == 7;
                        order &= came >= last;
                        last = came;
                    }
                }
            }
        }
        Check(kept && safe && due && order,
            "stock sent: goods out of a cold room, a fridge or a freezer keep the share of their life they have used: none not yet due is thrown out on arrival, and none past it is made fresh");
        var mixed = new List<Cohort> { new Cohort(98, 5), new Cohort(99, 5) };
        SpoilRules.OutOfCold(mixed, 7, 3, 90, 3, 100);
        var same = new List<Cohort> { new Cohort(98, 5) };
        SpoilRules.OutOfCold(same, 0, 3, 3, 8, 100);
        var both = new List<Cohort> { new Cohort(96, 5), new Cohort(55, 5) };   // four days of a fridge's eight, then forty five of a frozen room's ninety: half of their life, both
        SpoilRules.OutOfCold(both, 5, 8, 90, 4, 100);
        Check(mixed.Count == 3 && mixed[0].Day == 98 && mixed[0].Count == 5 && mixed[1].Day == 99 && mixed[1].Count == 2 && mixed[2].Day == 100 && mixed[2].Count == 3 && same[0].Day == 98
              && both.Count == 2 && both[0].Day == 98 && both[1].Day == 98,
            "stock sent: the pieces that kept no longer where they lay keep their day, each of the others brings its own share, and goods that come to a place that keeps them longer keep their day");
        string spoil = ModSource(@"Economy\Logistics\LogisticsDirector.Spoil.cs"), give = ModSource(@"Economy\Logistics\LogisticsDirector.Give.cs");
        string arrive = MemberText(ModSource(@"Economy\Logistics\LogisticsDirector.Trips.cs"), "private void Arrive(Trip t, TripStop stop)");
        string moved = MemberText(spoil, "private void Moved(string fromKey, string toKey, string item, int count)"), there = MemberText(spoil, "private int LifeThere(string toKey, string item, int usual)");
        int read = arrive.IndexOf("Leaving(from, stop);", StringComparison.Ordinal), went = arrive.IndexOf("LogisticsGame.Deliver(", StringComparison.Ordinal);
        Check(read > 0 && read < went && MemberText(spoil, "private void Leaving(BuildingRegistration from, TripStop stop)").Contains("Settle(from, LogisticsGame.Day);")
              && moved.Contains("SpoilRules.OutOfCold(_taken, warm, SpoilRules.Scale(life, from.Pace), SpoilRules.Scale(coldLife, from.Pace), SpoilRules.Scale(there, from.Pace), today);")
              && moved.Contains("_spoilLives[at]") && moved.Contains("_spoilColdLives[at]") && !moved.Contains(".ColdLives") && !moved.Contains(".Chilled")
              && there.Contains("LogisticsGame.Spoilable(reg, _otherItems, _otherLives, _otherChilled, _otherColdLives);") && there.Contains("_otherChilled[at] >= LogisticsGame.InStock(reg, item)"),
            "stock sent: how long a product kept at the warehouse is read just before the trip's goods leave it, and how long it keeps where they came to from that place as it is then, "
            + "not from a look before (there is none after a load, nor of a product the place was out of)");
        var room = new ColdRoom { Size = 2, Frozen = true, Built = 1, Serviced = 1, Failed = 50, BrokenUntil = 50 + ColdRoomRules.RepairDays };
        Check(ColdRoomRules.Keeps(room, 50) && !ColdRoomRules.Keeps(room, 51) && ColdRoomRules.Keeps(room, 50 + ColdRoomRules.RepairDays) && !ColdRoomRules.Keeps(null, 50),
            "cold rooms: the day a room fails on still keeps its goods, so a service that day saves them; from the next midnight it keeps nothing until it works again");
        string visit = ModSource(@"Economy\Logistics\ColdVisit.cs"), director = ModSource(@"Economy\Logistics\LogisticsDirector.Cold.cs"), trips = ModSource(@"Economy\Logistics\LogisticsDirector.Trips.cs");
        Check(visit.Contains("panel.Button(1, \"reallife_cold_door_button\"") && !visit.Contains("panel.Button(0,") && visit.Contains("TookKey => _door.TookKey") && director.Contains("Instance._visit.TookKey"),
            "cold store, at the door: the interact key goes into the player's own warehouse or factory; the Cold store list is on the second key");
        RouteLooks(trips);
        ColdNextTurn(spoil, give, director);
    }

    // A route looked at every few minutes through the changes a player can make to it: what leaves is what its times say from then on, never an hour that has passed.
    private static void RouteLooks(string trips)
    {
        int monday = 1;
        while (!DeliveryDayRules.On(1, monday))
        {
            monday++;
        }
        const int Day = TripRules.DayMinutes;
        var hours = new List<int>();
        var left = new List<int>();
        var r = new RouteTimes { First = 2, Runs = 1, Gap = 12, Last = monday * Day - 600 };
        int now = monday * Day - 600, days = 1;
        void Until(int end)
        {
            for (; now <= end; now += 7)
            {
                for (int at = TripRules.Due(r, now, days, hours); at >= 0; at = TripRules.Due(r, now, days, hours))
                {
                    left.Add(at);
                }
            }
        }
        Until((monday + 4) * Day + 720);                       // Monday only, to the Friday's noon
        bool first = left.Count == 1 && left[0] == monday * Day + 120;
        days = DeliveryDayRules.Every;                         // every day, chosen on the Friday's noon
        Until((monday + 6) * Day - 1);
        bool chosen = left.Count == 2 && left[1] == (monday + 5) * Day + 120;
        Until((monday + 6) * Day + 720);
        r.First = 8;                                           // and on the Sunday's noon the first departure moved to 08:00
        Until((monday + 6) * Day + 1430);
        bool moved = left.Count == 3 && left[2] == (monday + 6) * Day + 120;
        r.Runs = 2;                                            // late that evening twice a day: 08:00 and 20:00, both past
        Until((monday + 7) * Day + 700);
        bool twice = left.Count == 4 && left[3] == (monday + 7) * Day + 480;
        now = (monday + 9) * Day + 720;                        // two days skipped: what those days had is made up, in its order
        Until(now);
        bool skipped = left.Count == 8 && left[4] == (monday + 7) * Day + 1200 && left[7] == (monday + 9) * Day + 480;
        Check(first && chosen && moved && twice && skipped,
            "delivery trips: more days, a later hour or more runs a day chosen for a route send nothing for an hour that has passed, and time skipped is still made up (" + left.Count + " departures)");
        var loaded = new RouteTimes { First = 2, Last = monday * Day };
        TripRules.Resume(loaded, monday * Day + 600, false);
        var inPlay = new RouteTimes { First = 2, Last = monday * Day };
        TripRules.Resume(inPlay, monday * Day + 600, true);
        var old = new RouteTimes { First = 2, Last = monday * Day };
        TripRules.Resume(old, (monday + 3) * Day + 600, false);
        var seen = new RouteTimes { First = 2 };
        Check(TripRules.Due(loaded, monday * Day + 600, DeliveryDayRules.Every, hours) == monday * Day + 120 && TripRules.Due(inPlay, monday * Day + 600, DeliveryDayRules.Every, hours) == -1
              && TripRules.Due(old, (monday + 3) * Day + 600, DeliveryDayRules.Every, hours) == -1 && TripRules.Due(seen, monday * Day + 600, DeliveryDayRules.Every, hours) == -1
              && seen.Last == monday * Day + 600,
            "delivery trips: a load makes up the departures of its last day alone; trips switched on in the middle of play, and a route first seen, none");
        string slow = MemberText(ModSource(@"Economy\Logistics\LogisticsDirector.cs"), "private void Slow()").Replace("\r\n", "\n");
        int on = slow.IndexOf("if (trips && !_tripsOn)", StringComparison.Ordinal);
        Check(on > 0 && slow.IndexOf("TripsStart(LogisticsGame.Now, true);", StringComparison.Ordinal) > on && slow.IndexOf("_tripsOn = trips;", StringComparison.Ordinal) > on
              && MemberText(trips, "private void Schedule(int now)").Contains("TripRules.Due(r, now, RouteDays(r), _hours)")
              && MemberText(trips, "private void TripsStart(int now, bool inPlay)").Contains("TripRules.Resume(r, now, inPlay);"),
            "delivery trips, wiring: each second's look is the rule's, and the option switched on in play begins the routes afresh though the feature ran on for the spoilage");
    }

    // A room that stops on a day costs its goods at the next turn of the day, not at that one, and the pages, the planner and the evening's gift go by the next.
    private static void ColdNextTurn(string spoil, string give, string cold)
    {
        string settle = MemberText(spoil, "private SpoilPlace Settle(BuildingRegistration reg, int today)"), next = MemberText(spoil, "private void NextTurn(BuildingRegistration reg, SpoilPlace p)");
        string evening = MemberText(give, "private void GiveEvening(BuildingRegistration reg, SpoilPlace p, int today)"), turn = MemberText(spoil, "private void Turn(BuildingRegistration reg, SpoilPlace p, int today)");
        Check(cold.Contains("private static bool Covers(ColdRoom r, BuildingRegistration reg, int day) => ColdRoomRules.Keeps(r, day) && UtilitiesDirector.Carried(reg, Service.Power, day);")
              && MemberText(cold, "private ColdCover CoverFor(BuildingRegistration reg)").Contains("if (!Covers(r, reg, LogisticsGame.Day + _coverAhead))")
              && MemberText(cold, "private bool CoverChanges(string key, BuildingRegistration reg)").Contains("Covers(r, reg, LogisticsGame.Day) != Covers(r, reg, LogisticsGame.Day + 1)"),
            "cold rooms: a power cut costs a room's goods at the next turn of the day and not in the minute it is made, as a failure does");
        Check(settle.Contains("if (CoverChanges(key, reg))") && settle.Contains("NextTurn(reg, p);") && next.Contains("_coverAhead = 1;") && next.Contains("_coverAhead = 0;") && next.Contains("finally")
              && next.Contains("p.Chilled[_otherItems[i]]") && turn.Contains("_spoilChilled[at]") && !turn.Contains("p.Chilled") && evening.Contains("p.Lives.TryGetValue(kv.Key") && evening.Contains("p.Chilled.TryGetValue(kv.Key")
              && !evening.Contains("_spoilItems") && MemberText(spoil, "private int LifeThere(string toKey, string item, int usual)").Contains("!CoverChanges(toKey, reg)"),
            "cold rooms: the day a room stops on, today's turn judges its goods as kept, and the pages, the planner, the evening's gift and what a trip brings go by the next one");
    }

    private static void StockSentSource()
    {
        OutOfColdChecks();
        string trips = ModSource(@"Economy\Logistics\LogisticsDirector.Trips.cs"), tell = ModSource(@"Economy\Logistics\LogisticsDirector.Tell.cs");
        string spoilGame = ModSource(@"Economy\Logistics\LogisticsGame.Spoil.cs"), game = ModSource(@"Economy\Logistics\LogisticsGame.cs");
        string spoil = ModSource(@"Economy\Logistics\LogisticsDirector.Spoil.cs"), page = ModSource(@"Ui\BizMan\Ops\BizManScreen.Trips.cs");
        string leave = MemberText(trips, "private void Leave(Trip t)"), arrive = MemberText(trips, "private void Arrive(Trip t, TripStop stop)");
        Check(leave.Contains("TripRules.Allot(") && !leave.Contains("TripRules.Fit(") && leave.Contains("Behind(plan, from, null, wantedAll,")
              && leave.Contains("Behind(plan, from, LogisticsGame.Key(d.deliveryTargetAddress), behind, why)") && leave.Contains("tally.Taken += loadedAll"),
            "stock sent: a trip's load is handed round the stops, and a trip that cannot leave, or leaves goods behind, says so");
        Check(arrive.Contains("TripRules.Settle(") && arrive.Contains("Missed(plan, from, stop.Place, back + lost, why)") && arrive.Contains("LogisticsGame.Deliver(plan, from, stop, _moved, _credited, _wasHeld)")
              && MemberText(game, "public static bool Deliver(").Contains("credited.Add(") && MemberText(game, "public static bool Deliver(").Contains("finally"),
            "stock sent: what a stop took is counted from the stop's own count, what it did not take is handed back and told, and the targets are put back whatever happens");
        Check(!spoilGame.Contains("deliveryTransactions") && !spoilGame.Contains("DeliveryTransaction"),
            "stock sent: food thrown out for age is not written into a warehouse's record of goods sent");
        Check(spoil.Contains("SpoilRules.Arrive(_taken, there, from.Pace, to.Pace, today);") && spoil.Contains("int there = LifeThere(toKey, item, usual);"), "stock sent: goods a trip moves are aged by the place they come to");
        Check(tell.Contains("Notifications.Show(NotificationType.Warning, \"reallife_trips_fail_note\"") && tell.Contains("if (t.Told)") && tell.Contains("Logger?.Info(TripTally.Line(t))")
              && MemberText(trips, "private void TripsSecond(int now)").Contains("TallyWrite(now / TripRules.DayMinutes, false)")
              && MemberText(trips, "private void TripsStop()").Contains("TallyWrite(0, true)") && trips.Contains("Abandoned(t);"),
            "stock sent: a failed delivery is told once a day for a route with its reason and advice, and Player.log gets one line for each route each day");
        Check(page.Contains("t.Carried()") && page.Contains("LastOutcome(") && page.Contains("NotSent(trips, route)") && page.Contains("reallife_trips_parked_away"),
            "stock sent: BizMan's route and warehouse pages say how many pieces a vehicle carries and when it is back, what the last run delivered and why the rest did not arrive");
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys =
        {
            "reallife_trips_fail_note", "reallife_trips_its_stops", "reallife_trips_why_full", "reallife_trips_why_stock", "reallife_trips_why_shelves", "reallife_trips_why_stop",
            "reallife_trips_why_driver", "reallife_trips_why_manager", "reallife_trips_why_stale", "reallife_trips_why_lost", "reallife_trips_why_unknown", "reallife_trips_fix_full",
            "reallife_trips_fix_stock", "reallife_trips_fix_shelves", "reallife_trips_fix_stop", "reallife_trips_fix_driver", "reallife_trips_fix_manager", "reallife_trips_fix_stale",
            "reallife_trips_fix_lost", "reallife_trips_on_route_load", "reallife_trips_parked_away", "reallife_trips_stop_short", "reallife_trips_road_carry", "reallife_trips_last_moved",
            "reallife_trips_last_left", "reallife_trips_today_left"
        };
        string missing = string.Empty;
        foreach (string k in keys)
        {
            missing += en.ContainsKey(k) ? string.Empty : k + " ";
        }
        int longest = 0;
        foreach (TripWhy w in new[] { TripWhy.Full, TripWhy.NoStock, TripWhy.ShelvesFull, TripWhy.StopGone, TripWhy.NoDriver, TripWhy.NoManager, TripWhy.Stale, TripWhy.Lost })
        {
            if (en.TryGetValue("reallife_trips_fail_note", out string note) && en.TryGetValue(TripTally.ReasonKey(w), out string r) && en.TryGetValue(TripTally.AdviceKey(w), out string a))
            {
                longest = Math.Max(longest, note.Replace("{warehouse}", new string('w', 30)).Replace("{count}", "99999").Replace("{place}", new string('p', 30)).Replace("{reason}", r).Replace("{advice}", a).Length);
            }
        }
        Check(missing.Length == 0 && longest > 0 && longest <= 240,
            "stock sent: every text is in English and the longest notice, with a 30 letter warehouse and shop, fits 240 characters (" + longest + " " + missing + ")");
    }
}
