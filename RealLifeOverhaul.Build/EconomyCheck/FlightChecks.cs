using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// Holidays that leave from the airport (Travel/FlightRules, Holidays.Flights, Terminals, TravelDirector.Gate, TravelAgentDialog.Flights; the option "Holidays leave from the
// airport"): when check-in opens and closes, which flights a day offers, when the player is told, what a missed flight and a change cost, how long a ticket lasts, the
// saved flight, the texts, and the places that carry the flight into the agent's pages, the phone, the Planner and the terminal's door.
internal static partial class Program
{
    private static void FlightChecks()
    {
        Small50Flights();
        int before = _run, failedBefore = _failed;
        var watch = Stopwatch.StartNew();
        FlightWindows();
        FlightSleep();
        FlightPlans();
        FlightTimetable();
        FlightStages();
        FlightFees();
        FlightExpiry();
        FlightSave();
        FlightSources();
        FlightTexts();
        FlightCost();
        Console.WriteLine("  flights: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    private static int FlightAt(int day, int hour) => FlightRules.Abs(day, hour * 60);

    // The agent says, before a ticket is paid, how many dated promises of the family a trip would keep the player from (cross review, life-1).
    private static void FlightPlans()
    {
        // A trip that sets off on day 10 for 5 days keeps the player from days 10 to 14 and is back on the morning of day 15.
        Check(RealLifeOverhaul.Family.HolidayRules.FallsInTrip(10, 10, 5) && RealLifeOverhaul.Family.HolidayRules.FallsInTrip(14, 10, 5) && !RealLifeOverhaul.Family.HolidayRules.FallsInTrip(15, 10, 5)
              && !RealLifeOverhaul.Family.HolidayRules.FallsInTrip(9, 10, 5) && !RealLifeOverhaul.Family.HolidayRules.FallsInTrip(0, 10, 5) && !RealLifeOverhaul.Family.HolidayRules.FallsInTrip(11, 10, 0),
            "flights: a dated promise of the family falls in a trip from the day it sets off to the day before it is back, and an errand with no day, or a trip of no days, never");
        string api = ModSource(@"Family\FamilyBridges.cs"), links = ModSource(@"Wiring\LifeLinks.cs"), agent = ModSource(@"Travel\TravelAgentDialog.cs"), days = ModSource(@"Travel\TravelAgentDialog.Flights.cs");
        string outings = ModSource(@"Family\Outings.cs");
        Dictionary<string, string> en = LocaleFile("en");
        Check(CodeAt(api, "HolidayRules.FallsInTrip(errands[i].Day, fromDay, days) && !OutingRules.Known(errands[i].Kind)") > 0 && CodeAt(links, "FamilyApi.PlansBetween(fromDay, days)") > 0
              && CodeAt(agent, "line += Host.PlansWarning(TimeHelper.CurrentDay, trip.Days);") > 0 && CodeAt(days, "line += Host.PlansWarning(day, trip.Days);") > 0
              && en.TryGetValue("reallife_travel_absence_family", out string plans) && plans.Contains("{count}")
              && CodeAt(outings, "\"reallife_family_outing_lapsed\"") > 0 && en.TryGetValue("reallife_family_outing_lapsed", out string lapsed) && lapsed.Contains("{child}"),
            "flights: the agent's page of a trip that leaves today, and the day page of each flight, say how many dated promises of the family the days away would miss, and a day out that lapses says so");
        // A party booked and paid for that falls in the days away is lost with its money (cross review round 2, life-1): the same sentence says so.
        var file = new RealLifeOverhaul.Parties.PartyFile();
        file.Parties.Add(new RealLifeOverhaul.Parties.Party { Id = 1, Day = 10, State = RealLifeOverhaul.Parties.PartyState.Planned, Paid = 1200 });
        file.Parties.Add(new RealLifeOverhaul.Parties.Party { Id = 2, Day = 14, State = RealLifeOverhaul.Parties.PartyState.Planned, Paid = 300 });
        file.Parties.Add(new RealLifeOverhaul.Parties.Party { Id = 3, Day = 15, State = RealLifeOverhaul.Parties.PartyState.Planned, Paid = 900 });
        file.Parties.Add(new RealLifeOverhaul.Parties.Party { Id = 4, Day = 12, State = RealLifeOverhaul.Parties.PartyState.Held, Paid = 500 });
        file.Parties.Add(new RealLifeOverhaul.Parties.Party { Id = 5, Day = 11, State = RealLifeOverhaul.Parties.PartyState.Cancelled, Paid = 80 });
        int inTrip = RealLifeOverhaul.Parties.PartyRules.BookedBetween(file, 10, 5, out int paid);
        Check(inTrip == 2 && paid == 1500 && RealLifeOverhaul.Parties.PartyRules.BookedBetween(file, 10, 0, out int none) == 0 && none == 0
              && RealLifeOverhaul.Parties.PartyRules.BookedBetween(null, 10, 5, out int nobody) == 0 && nobody == 0 && RealLifeOverhaul.Parties.PartyRules.BookedBetween(file, 16, 3, out int later) == 0,
            "flights: a booked party that falls from the day a trip sets off to the day before it is back counts with the money paid; a party held, called off, on the day it is back, or a trip of no days does not");
        string holidays = ModSource(@"Travel\Holidays.cs");
        Check(CodeAt(holidays, "TravelBridges.Family.PartiesBetween(fromDay, days, out int paid)") > 0 && CodeAt(links, "parties.BookedBetween(fromDay, days, out paid)") > 0
              && en.TryGetValue("reallife_travel_absence_party", out string party) && party.Contains("{count}") && party.Contains("{paid}"),
            "flights: the agent's sentence on the days away names the parties booked in them and the money paid");
        // A client waiting for a call about a hack whose last day falls in the days away would be left unanswered with the whole claim chance (cross review round 2, life-2).
        var deals = new RealLifeOverhaul.Tech.DeployFile();
        deals.Deals.Add(new RealLifeOverhaul.Tech.Deployment { Id = 1, CallBy = 12 });   // open today (day 10) and ends inside a trip of days 11 to 14
        deals.Deals.Add(new RealLifeOverhaul.Tech.Deployment { Id = 2, CallBy = 10 });   // ends today: answered before leaving, not in the trip
        deals.Deals.Add(new RealLifeOverhaul.Tech.Deployment { Id = 3, CallBy = 15 });   // ends the day the trip is back
        deals.Deals.Add(new RealLifeOverhaul.Tech.Deployment { Id = 4, CallBy = 0 });    // no call
        deals.Deals.Add(new RealLifeOverhaul.Tech.Deployment { Id = 5, CallBy = 9 });    // already past
        Check(RealLifeOverhaul.Tech.DeployRules.CallsFalling(deals, 10, 11, 4) == 1 && RealLifeOverhaul.Tech.DeployRules.CallsFalling(deals, 10, 10, 6) == 3
              && RealLifeOverhaul.Tech.DeployRules.CallsFalling(deals, 10, 11, 0) == 0 && RealLifeOverhaul.Tech.DeployRules.CallsFalling(null, 10, 11, 4) == 0
              && RealLifeOverhaul.Tech.DeployRules.CallsFalling(deals, 10, 13, 4) == 1,
            "flights: a call a client waits for that still has its last day inside the days away counts, one that ends before the trip or the day it is back, none and a past one do not");
        string tech = ModSource(@"Tech\TechDirector.Deploy.Failure.cs");
        Check(CodeAt(holidays, "TravelBridges.Family.CallsBetween(fromDay, days)") > 0 && CodeAt(links, "tech.DeployCallsBetween(fromDay, days)") > 0 && CodeAt(tech, "TechBridges.DesksNow() ? DeployRules.CallsFalling(") > 0
              && en.TryGetValue("reallife_travel_absence_calls", out string callsText) && callsText.Contains("{count}"),
            "flights: the agent's sentence on the days away names the hack calls that would go unanswered, when the call is held at the desk");
    }

    // The hotel room's sleep entry says when the wake-up call would ring after check-in for a held flight has closed (cross review, life-7).
    private static void FlightSleep()
    {
        int f = FlightAt(5, 7);   // a flight at 07:00 on day 5: check-in closes at 06:30
        int evening = FlightAt(4, 23);
        Check(FlightRules.CallTooLate(f, evening, 7) && !FlightRules.CallTooLate(f, evening, 6) && !FlightRules.CallTooLate(f, evening, 5)
              && FlightRules.CallTooLate(f, FlightAt(5, 6), 7) && !FlightRules.CallTooLate(f, f - 29, 5) && !FlightRules.CallTooLate(f, f + 600, 7),
            "flights: a night's sleep whose call rings after check-in has closed is told (a 07:00 call against a 07:00 flight), and a call before it, or check-in already closed, is not");
        Check(!FlightRules.CallTooLate(FlightAt(9, 7), evening, 7) && !FlightRules.CallTooLate(FlightAt(5, 15), evening, 10) && FlightRules.CallTooLate(FlightAt(5, 10), FlightAt(5, 0), 10),
            "flights: a flight days away, or an afternoon one, is no worry of tonight's call; a call after the same day's check-in is");
        string room = ModSource(@"Travel\HotelStay.Room.cs");
        Dictionary<string, string> en = LocaleFile("en");
        Check(CodeAt(room, "FlightRules.CallTooLate(") > 0 && CodeAt(room, "Add(Sleep, TravelText.T(\"reallife_travel_btn_sleep\", \"time\", wake), SleepDetail()") > 0
              && en.TryGetValue("reallife_travel_list_sleep_late", out string late) && late.Contains("{trip}") && late.Contains("{close}") && late.Contains("{time}"),
            "flights: the room's sleep entry names a held flight whose check-in closes before the wake-up call (its line has the trip, the closing time and the call)");
    }

    private static void FlightWindows()
    {
        int f = FlightAt(5, 7);
        Check(FlightRules.OpensAt(f) == f - 150 && FlightRules.ClosesAt(f) == f - 30 && FlightRules.CheckInOpens == 150 && FlightRules.CheckInCloses == 30,
            "flights: check-in opens 150 minutes and closes 30 minutes before departure");
        Check(FlightRules.Window(f, f - 151) == FlightWindow.Early && FlightRules.Window(f, f - 150) == FlightWindow.Open && FlightRules.Window(f, f - 31) == FlightWindow.Open
              && FlightRules.Window(f, f - 30) == FlightWindow.Closed && FlightRules.Window(f, f) == FlightWindow.Closed && FlightRules.Window(f, f + 5000) == FlightWindow.Closed,
            "flights: check-in is early before it opens, open until the closing minute, closed from it and after the flight has gone");
        int night = FlightRules.Abs(6, 60);   // 01:00: its check-in opens the evening before
        Check(FlightRules.Window(night, FlightRules.Abs(5, 22 * 60 + 29)) == FlightWindow.Early && FlightRules.Window(night, FlightRules.Abs(5, 22 * 60 + 30)) == FlightWindow.Open
              && FlightRules.Window(night, FlightRules.Abs(6, 29)) == FlightWindow.Open && FlightRules.Window(night, FlightRules.Abs(6, 30)) == FlightWindow.Closed
              && FlightRules.FloorDay(FlightRules.OpensAt(night)) == 5,
            "flights: a flight just after midnight opens its check-in the evening before, counted in absolute minutes and never modulo a day");
        Check(FlightRules.FloorDay(0) == 0 && FlightRules.FloorDay(1439) == 0 && FlightRules.FloorDay(1440) == 1 && FlightRules.FloorDay(-1) == -1 && FlightRules.FloorDay(-1440) == -1
              && FlightRules.FloorDay(-1441) == -2,
            "flights: the day of a minute rounds down, before day zero too");
    }

    private static void FlightTimetable()
    {
        // The table: each trip's gate and hours.
        var expected = new Dictionary<string, (TripGate gate, int[] hours)>
        {
            { "ski", (TripGate.Airport, new[] { 7, 10, 14 }) }, { "miami", (TripGate.Airport, new[] { 7, 11, 15 }) }, { "europe", (TripGate.Airport, new[] { 10, 18, 21 }) },
            { "tradefair", (TripGate.Airport, new[] { 7, 9, 12 }) }, { "cruise", (TripGate.Harbour, new[] { 11, 15 }) }
        };
        bool table = true;
        foreach (KeyValuePair<string, (TripGate gate, int[] hours)> row in expected)
        {
            RealLifeOverhaul.Trip trip = TravelCatalogue.TripById(row.Key);
            table &= trip != null && trip.Gate == row.Value.gate && trip.Departures != null && trip.Departures.Length == row.Value.hours.Length && trip.DepartGateKey != null;
            for (int i = 0; trip != null && trip.Departures != null && i < row.Value.hours.Length && i < trip.Departures.Length; i++)
            {
                table &= trip.Departures[i] == row.Value.hours[i];
            }
        }
        RealLifeOverhaul.Trip hamptons = TravelCatalogue.TripById("hamptons");
        Check(table && hamptons != null && hamptons.Gate == TripGate.None && (hamptons.Departures == null || hamptons.Departures.Length == 0),
            "flights: the ski trip, the Miami week, the Europe tour and the trade fair leave from the airport, the cruise from the harbour, and the Hamptons weekend from nowhere");
        bool order = true;
        foreach (RealLifeOverhaul.Trip trip in TravelCatalogue.Trips)
        {
            for (int i = 0; trip.Departures != null && i < trip.Departures.Length; i++)
            {
                order &= trip.Departures[i] >= 0 && trip.Departures[i] < 24 && (i == 0 || trip.Departures[i] > trip.Departures[i - 1]);
            }
        }
        Check(order, "flights: every trip's hours are hours of the day in time order");

        var days = new int[FlightRules.DayChoices.Length];
        var times = new int[8];
        RealLifeOverhaul.Trip ski = TravelCatalogue.TripById("ski");
        int n = FlightRules.Flights(10, 10, 6 * 60, ski.Departures, times);
        Check(n == 2 && times[0] == 10 * 60 && times[1] == 14 * 60, "flights: at six in the morning the ski trip's 07:00 is gone and its 10:00 and 14:00 can be booked (" + n + ")");
        Check(FlightRules.Flights(10, 10, 6 * 60 + 29, ski.Departures, times) == 2 && FlightRules.Flights(10, 10, 6 * 60 + 31, ski.Departures, times) == 1,
            "flights: a flight can be booked while its check-in has three hours left, not within the notice of " + FlightRules.Notice + " minutes");
        Check(FlightRules.Bookable(10, 600, 10, 600 - FlightRules.Notice) && !FlightRules.Bookable(10, 600, 10, 600 - FlightRules.Notice + 1), "flights: the notice is exactly " + FlightRules.Notice + " minutes");
        Check(FlightRules.Bookable(24, 600, 10, 0) && !FlightRules.Bookable(25, 600, 10, 0) && FlightRules.BookAhead == 14, "flights: a flight can be booked up to " + FlightRules.BookAhead + " days ahead and no further");
        Check(FlightRules.Flights(10, 10, 23 * 60, ski.Departures, times) == 0, "flights: late in the evening nothing is left today");
        int count = FlightRules.Days(10, 23 * 60, ski.Departures, days);
        Check(count == 7 && days[0] == 11 && days[1] == 12 && days[2] == 13 && days[3] == 15 && days[4] == 17 && days[5] == 20 && days[6] == 24,
            "flights: late in the evening the days offered start tomorrow, and run 1, 2, 3, 5, 7, 10 and 14 days on (" + count + " days)");
        count = FlightRules.Days(10, 6 * 60, ski.Departures, days);
        Check(count == 8 && days[0] == 10 && days[7] == 24, "flights: in the morning today is offered first, and the last is 14 days on");
        Check(FlightRules.Days(10, 6 * 60, hamptons.Departures, days) == 0 && FlightRules.Flights(10, 10, 0, null, times) == 0, "flights: the Hamptons weekend has no day and no hour to pick");
        Check(FlightRules.Days(10, 6 * 60, ski.Departures, new int[3]) == 3 && FlightRules.Flights(11, 10, 0, ski.Departures, new int[2]) == 2, "flights: a short list is filled only as far as it goes");
        bool same = true;
        var other = new int[days.Length];
        for (int now = 0; now < 1440; now += 37)
        {
            int a = FlightRules.Days(33, now, ski.Departures, days), b = FlightRules.Days(33, now, ski.Departures, other);
            same &= a == b;
            for (int i = 0; i < a; i++)
            {
                same &= days[i] == other[i];
            }
        }
        Check(same, "flights: two machines are offered the same days at every minute of the day");
        // A flight offered is always one the rules let be booked.
        bool honest = true;
        foreach (RealLifeOverhaul.Trip trip in TravelCatalogue.Trips)
        {
            for (int now = 0; now < 1440; now += 71)
            {
                int d = FlightRules.Days(40, now, trip.Departures, days);
                for (int i = 0; i < d; i++)
                {
                    int t = FlightRules.Flights(days[i], 40, now, trip.Departures, times);
                    honest &= t > 0 && days[i] - 40 <= FlightRules.BookAhead;
                    for (int k = 0; k < t; k++)
                    {
                        honest &= FlightRules.Bookable(days[i], times[k], 40, now);
                    }
                }
            }
        }
        Check(honest, "flights: every day and hour offered can be booked, and every day offered has a flight");
    }

    private static void FlightStages()
    {
        // The first message: four hours before, never in the small hours.
        bool quiet = true, ahead = true;
        foreach (RealLifeOverhaul.Trip trip in TravelCatalogue.Trips)
        {
            for (int i = 0; trip.Departures != null && i < trip.Departures.Length; i++)
            {
                int f = FlightAt(20, trip.Departures[i]);
                int at = FlightRules.HeadAt(f);
                int hour = (at - FlightRules.FloorDay(at) * 1440) / 60;
                quiet &= hour < FlightRules.QuietFrom && hour >= FlightRules.QuietUntil;
                ahead &= at <= f - FlightRules.HeadLead && f - at <= FlightRules.HeadLead + 12 * 60;
            }
        }
        Check(quiet && ahead, "flights: the first message is four hours before the flight or earlier, and never between 23:00 and 06:00");
        Check(FlightRules.HeadAt(FlightAt(20, 10)) == FlightRules.Abs(20, 6 * 60) && FlightRules.HeadAt(FlightAt(20, 14)) == FlightRules.Abs(20, 10 * 60),
            "flights: a 10:00 flight is told at 06:00 and a 14:00 one at 10:00");
        Check(FlightRules.HeadAt(FlightAt(20, 7)) == FlightRules.Abs(19, 21 * 60) && FlightRules.HeadAt(FlightAt(20, 9)) == FlightRules.Abs(19, 21 * 60),
            "flights: a flight at 07:00 or 09:00 is told at 21:00 the evening before, not in the night");
        Check(FlightRules.HeadAt(FlightRules.Abs(20, 3 * 60)) == FlightRules.Abs(19, 21 * 60) && FlightRules.HeadAt(FlightRules.Abs(20, 4 * 60)) == FlightRules.Abs(19, 21 * 60),
            "flights: a flight in the small hours is told at 21:00 the evening before, across midnight");

        int fl = FlightAt(20, 14), head = FlightRules.HeadAt(fl), lastCall = fl - 60, close = FlightRules.ClosesAt(fl);
        Check(FlightRules.NextStage(fl, head - 1, 0, false) == FlightRules.StageNone && FlightRules.NextStage(fl, head, 0, false) == FlightRules.StageHead,
            "flights: nothing before the first message's time, and it is sent at it");
        Check(FlightRules.NextStage(fl, head + 10, FlightRules.StageHead, false) == FlightRules.StageNone && FlightRules.NextStage(fl, lastCall - 1, FlightRules.StageHead, false) == FlightRules.StageNone
              && FlightRules.NextStage(fl, lastCall, FlightRules.StageHead, false) == FlightRules.StageLastCall,
            "flights: the first message is sent once, and the last call comes an hour before the flight");
        Check(FlightRules.NextStage(fl, close - 1, FlightRules.StageLastCall, false) == FlightRules.StageNone && FlightRules.NextStage(fl, close, FlightRules.StageLastCall, false) == FlightRules.StageMissed,
            "flights: the missed flight is told when check-in closes");
        Check(FlightRules.NextStage(fl, close + 5000, FlightRules.StageNone, false) == FlightRules.StageMissed && FlightRules.NextStage(fl, close + 5000, FlightRules.StageHead, false) == FlightRules.StageMissed
              && FlightRules.NextStage(fl, lastCall + 5, FlightRules.StageNone, false) == FlightRules.StageLastCall,
            "flights: after a long skip only the latest stage that is due is sent, never the earlier ones as well");
        Check(FlightRules.NextStage(fl, close + 5000, FlightRules.StageMissed, false) == FlightRules.StageNone && FlightRules.NextStage(fl, close + 5000, FlightRules.StageCheckedIn, false) == FlightRules.StageNone
              && FlightRules.NextStage(fl, fl - 10, FlightRules.StageCheckedIn, false) == FlightRules.StageNone,
            "flights: a flight told as missed, or checked in for, sends nothing more");
        Check(FlightRules.NextStage(fl, close + 5000, FlightRules.StageNone, true) == FlightRules.StageNone && FlightRules.NextStage(fl, head, FlightRules.StageNone, true) == FlightRules.StageNone,
            "flights: with the clock shared in a Going Public session nothing is sent and nothing is missed");
        // Run the clock through a whole day in steps: each stage fires once, in order.
        int sent = 0, fired = 0;
        string order = string.Empty;
        for (int now = fl - 24 * 60; now < fl + 60; now += 5)
        {
            int s = FlightRules.NextStage(fl, now, sent, false);
            if (s != FlightRules.StageNone)
            {
                sent = s;
                fired++;
                order += s;
            }
        }
        Check(fired == 3 && order == "123", "flights: stepping the clock a day sends the first message, the last call and the missed flight once each, in that order (" + order + ")");
        Check(FlightRules.NextStageAt(fl, 0) == head && FlightRules.NextStageAt(fl, FlightRules.StageHead) == lastCall && FlightRules.NextStageAt(fl, FlightRules.StageLastCall) == close
              && FlightRules.NextStageAt(fl, FlightRules.StageMissed) == int.MaxValue && FlightRules.NextStageAt(fl, FlightRules.StageCheckedIn) == int.MaxValue,
            "flights: the time of the next stage follows the stage last sent");
        Check(FlightRules.StageAtBooking(fl, head - 1) == FlightRules.StageNone && FlightRules.StageAtBooking(fl, head) == FlightRules.StageHead && FlightRules.StageAtBooking(fl, fl - 100) == FlightRules.StageHead,
            "flights: a booking made inside the first message's window sends no first message");
        int variants = 0;
        bool stable = true;
        var seen = new bool[4];
        for (int f = 1000; f < 1200; f++)
        {
            int v = FlightRules.Variant(f * 60, FlightRules.StageHead, 4);
            seen[v] = true;
            stable &= v == FlightRules.Variant(f * 60, FlightRules.StageHead, 4) && v >= 0 && v < 4;
        }
        foreach (bool one in seen)
        {
            variants += one ? 1 : 0;
        }
        Check(stable && variants == 4 && FlightRules.Variant(5, 1, 1) == 0 && FlightRules.Variant(5, 1, 0) == 0, "flights: the variant of a message is picked by the flight, the same each time, and all four are used");
    }

    private static void FlightFees()
    {
        Check(FlightRules.ChangeFee(2400, false, true, 0) == 240 && FlightRules.ChangeFee(2400, false, false, 0) == 600,
            "flights: moving a flight costs a tenth of the fare paid early and a quarter late (240 and 600 of 2,400)");
        Check(FlightRules.ChangeFee(2400, true, true, 0) == 0 && FlightRules.ChangeFee(2400, true, false, 0) == 240, "flights: with insurance an early change is free and a late one a tenth");
        Check(FlightRules.ChangeFee(2400, false, true, 150) == 390 && FlightRules.ChangeFee(2400, true, true, 150) == 150 && FlightRules.ChangeFee(2400, false, true, -400) == 240,
            "flights: a rise in the fare between the days is added, and a fall is never refunded");
        Check(FlightRules.ChangeFee(2415, false, true, 0) % 10 == 0 && FlightRules.ChangeFee(2415, false, true, 0) == 240 && FlightRules.ChangeFee(0, false, false, 0) == 0 && FlightRules.ChangeFee(-5, false, false, 0) == 0,
            "flights: a fee is rounded to ten dollars as the fare is, and nothing paid costs nothing to move");
        bool scales = true;
        for (int paid = 900; paid <= 40000; paid += 1700)
        {
            int one = FlightRules.ChangeFee(paid, false, false, 0), two = FlightRules.ChangeFee(paid * 2, false, false, 0);
            scales &= Math.Abs(two - 2 * one) <= 20 && one % 10 == 0;
        }
        Check(scales, "flights: a fee moves with the fare paid, so with the prices of the day it was bought");
        Check(FlightRules.ChangeIsEarly(10000, 10000 - 361, false) && !FlightRules.ChangeIsEarly(10000, 10000 - 360, false) && !FlightRules.ChangeIsEarly(10000, 10000 - 1000, true)
              && !FlightRules.ChangeIsEarly(10000, 10001, false),
            "flights: a change is early when more than six hours are left, and never after a miss");
        Check(FlightRules.ChangeEarly < FlightRules.ChangeLate && FlightRules.ChangeLateInsured < FlightRules.ChangeLate, "flights: a late change costs more than an early one, and insurance makes both cheaper");
        Check(FlightRules.FareRise(3000, 2400) == 600 && FlightRules.FareRise(2400, 3000) == 0 && FlightRules.FareRise(2400, 2400) == 0 && FlightRules.FareRise(0, 0) == 0,
            "flights: a dearer day adds its rise, a day of the same or a lower fare adds nothing (a fall is never refunded)");
    }

    private static void FlightExpiry()
    {
        Check(FlightRules.ExpiryDay(10, 15, TravelCatalogue.TicketDays) == 18 && FlightRules.MissedGraceDays == 3, "flights: a ticket with a flight is kept to three days after the flight");
        Check(FlightRules.ExpiryDay(10, 0, TravelCatalogue.TicketDays) == 17 && TravelCatalogue.TicketDays == 7, "flights: a ticket with no flight keeps its seven days from the day it was bought, as before");
    }

    private static void FlightSave()
    {
        TravelState.Reset();
        TravelState.TicketId = "miami";
        TravelState.TicketDay = 12;
        TravelState.TicketPaid = 2400;
        TravelState.FlightDay = 15;
        TravelState.FlightMinute = 11 * 60;
        TravelState.FlightMissed = true;
        TravelState.FlightStage = FlightRules.StageMissed;
        TravelState.FlightChanges = 2;
        TravelState.CompanionId = "reallife-family";
        TravelState.CompanionName = "Mia";
        TravelState.KinAdults = 1;
        TravelState.KinKids = "Ben,Zoe";
        string line = TravelState.Write();
        TravelState.Reset();
        TravelState.Read(line);
        Check(TravelState.HasFlight && TravelState.FlightDay == 15 && TravelState.FlightMinute == 660 && TravelState.FlightMissed && TravelState.FlightStage == FlightRules.StageMissed && TravelState.FlightChanges == 2,
            "flights: the flight, its missing, the stage told and the changes made are saved and read back");
        Check(TravelState.CompanionName == "Mia" && TravelState.KinAdults == 1 && TravelState.KinKids == "Ben,Zoe" && TravelState.TicketPaid == 2400 && TravelState.TicketDay == 12,
            "flights: the family and the price on the ticket still round-trip beside the flight");
        TravelState.Reset();
        TravelState.Read("ticket=ski;paid=2900;day=3;");
        Check(TravelState.HasTicket && !TravelState.HasFlight && TravelState.FlightDay == 0 && TravelState.FlightStage == 0 && !TravelState.FlightMissed,
            "flights: a save from before flights reads as a ticket with no flight");
        TravelState.Reset();
        TravelState.Read("ticket=ski;fday=9;fmin=420;zzzz=7;fstage=1;");
        Check(TravelState.HasFlight && TravelState.FlightDay == 9 && TravelState.FlightMinute == 420 && TravelState.FlightStage == 1, "flights: a key an older or newer mod wrote is ignored and the rest is read");
        TravelState.Reset();
        TravelState.Read("ticket=ski;fday=-4;fmin=99999;fchg=-2;fstage=-1;");
        Check(!TravelState.HasFlight && TravelState.FlightMinute == 1439 && TravelState.FlightChanges == 0 && TravelState.FlightStage == 0, "flights: a damaged flight is read as none, a minute past the day as the last of it");
        TravelState.Reset();
        TravelState.Read("fday=9;fmin=420;fstage=1;");
        Check(!TravelState.HasFlight && TravelState.FlightDay == 0 && TravelState.FlightStage == 0, "flights: a flight with no ticket is not kept");
        TravelState.Reset();
        TravelState.TicketId = "ski";
        TravelState.FlightDay = 9;
        TravelState.FlightMinute = 600;
        TravelState.FlightMissed = true;
        TravelState.FlightStage = 3;
        TravelState.FlightChanges = 1;
        TravelState.ClearTicket();
        Check(!TravelState.HasFlight && TravelState.FlightDay == 0 && TravelState.FlightMinute == 0 && !TravelState.FlightMissed && TravelState.FlightStage == 0 && TravelState.FlightChanges == 0,
            "flights: a ticket given up or used takes its flight with it");
        TravelState.Reset();
        TravelState.TicketId = "ski";
        string plain = TravelState.Write();
        TravelState.FlightDay = 9;
        TravelState.FlightMinute = 420;
        string with = TravelState.Write();
        Check(!plain.Contains("fday=") && !plain.Contains("fmin=") && with.StartsWith(plain, StringComparison.Ordinal) && with.IndexOf("fday=9;", StringComparison.Ordinal) >= plain.Length,
            "flights: a ticket with no flight is written as it always was, and a flight's keys come after the old ones, so an older mod reads its own and skips them");
        TravelState.Reset();
    }

    private static string FlightPath(string relative)
    {
        return System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts", relative));
    }

    private static string FlightBody(string source, string from, string to)
    {
        int a = source.IndexOf(from, StringComparison.Ordinal), b = a < 0 ? -1 : source.IndexOf(to, a + from.Length, StringComparison.Ordinal);
        return a >= 0 && b > a ? source.Substring(a, b - a) : string.Empty;
    }

    private static void FlightSources()
    {
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), list = ModSource(@"Meta\FeatureList.Life.cs");
        Check(settings.Contains("public const string HolidayFlightsId = \"holiday_flights\";") && settings.Contains("public static bool HolidayFlights = true;")
              && settings.Contains("HolidayFlights = Bool(modId, HolidayFlightsId, HolidayFlights);"),
            "flights: the option exists, is on by default and is read from the saved settings");
        Check(mod.Contains(".AddToggle(Settings.HolidayFlightsId, \"reallife_travel_flights\", Settings.HolidayFlights,") && tree.Contains(".Opt(\"holiday_flights\", \"travel_holidays\")")
              && list.Contains("Settings.HolidayRestId, Settings.HolidayFlightsId"),
            "flights: the option is on the options page under travel and owned by the travel feature");
        Check(mod.Contains("TravelDirector.Instance?.TestFlight()") && mod.Contains("TestFlightClock(FlightRules.LastCall)") && mod.Contains("TestFlightClock(FlightRules.CheckInCloses - 10)"),
            "flights: the three test entries are on the options page");
        string facts = "flight_check_open flight_check_close flight_head flight_notice flight_ahead flight_change_early flight_change_late flight_change_late_insured flight_grace";
        bool all = true;
        foreach (string fact in facts.Split(' '))
        {
            all &= list.Contains(".Fact(\"" + fact + "\"");
        }
        Check(all, "flights: every number the Guide page gives is a fact of the travel feature");
        string contract = ModSource(@"Core\GameContract.cs");
        Check(contract.Contains("ContractBook.Part(\"airport_gate\", \"travel\"") && contract.Contains("TypeOf(AirportGate, Game, \"Buildings.TaxiDestinationData\")")
              && contract.Contains("Field(AirportGate, Game, \"Buildings.TaxiDestinationData\", \"nameKey\", \"String\")"),
            "flights: the game's destination data the terminals are found from is a line of the contract");

        string terminals = ModSource(@"Travel\Terminals.cs"), flights = ModSource(@"Travel\Holidays.Flights.cs"), gate = ModSource(@"Travel\TravelDirector.Gate.cs");
        string director = ModSource(@"Travel\TravelDirector.cs"), door = ModSource(@"Travel\TravelDirector.Door.cs"), holidays = ModSource(@"Travel\Holidays.cs"), catalogue = ModSource(@"Travel\TravelCatalogue.cs");
        Check(terminals.Contains("SceneFinds.All<TaxiDestinationData>(") && terminals.Contains("data.nameKey == AirportKey") && terminals.Contains("data.nameKey == HarbourKey")
              && terminals.Contains("data.neighbourhood != TravelCatalogue.Hamptons") && terminals.Contains("b.x < a.x || (b.x == a.x && b.z < a.z)") && terminals.Contains("GetNavMeshTargetPosition(0)")
              && terminals.Contains("NavMesh.SamplePosition"),
            "flights: the terminals are found by the key of their name and their district through the game's destination data, the lowest by position when there are two, at the game's own arrival point");
        Check(terminals.Contains("EntityController controller = data.GetComponent<EntityController>();") && !terminals.Contains("GetComponent<TaxiDestinationController>()")
              && contract.Contains("GameMember GateController = TypeOf(AirportGate, Game, \"EntityController\")"),
            "flights: the arrival point is read from the entity on the destination's object, the airport's controller and the yacht club's alike, so the harbour has the game's own point and not a guess in front of the building");
        Check(!terminals.Contains("FindObjectsByType") && !terminals.Contains("FindObjectOfType") && !terminals.Contains(".Find(") && terminals.Contains("static void Find()") && gate.Contains("ScenePrewarm.Add(")
              && gate.Contains("Terminals.Resolve") && director.Contains("AwakeGate();"),
            "flights: the search runs only through the scene prewarm, behind the loading screen, started in Awake");
        Check(director.Contains("Holidays.FlightTick();") && director.Contains("Terminals.Tick(player);") && director.Contains("GateMarkTick(street);") && director.Contains("GateEnds();"),
            "flights: the quarter-second block runs the flight's clock, the one-second block the terminal's reach and the marker, and the director lets go of both");
        string tick = FlightBody(flights, "public void FlightTick()", "private void Announce(");
        Check(tick.Length > 100 && !tick.Contains("new ") && !tick.Contains("Find") && !tick.Contains("Linq") && !tick.Contains(".Select(") && !tick.Contains(".Where(") && tick.Contains("TravelState.FlightDay <= 0")
              && tick.Contains("FlightRules.NextStage(FlightAbs, now, TravelState.FlightStage, false)"),
            "flights: the flight's clock is one comparison with no flight held, and never allocates or searches");
        Check(flights.Contains("public bool FlightsLive => Settings.Holidays && Settings.HolidayFlights && !GoingPublic.ClockShared;") && flights.Contains("trip.Gate != TripGate.None && FlightsLive && Terminals.Of(trip.Gate) != null")
              && tick.Contains("!FlightsLive"),
            "flights: with trips or the option off, in a shared clock, or with no terminal found, no trip is gated and no flight's message is sent");
        Check(holidays.Contains("if (!sure && !atGate && Gated(trip))") && holidays.Contains("reallife_travel_depart_at_gate") && holidays.Contains("if (atGate)")
              && holidays.Contains("TravelState.FlightStage = FlightRules.StageCheckedIn;") && holidays.Contains("TravelBridges.Justice.MayLeaveTown(trip.Days, out string reasonKey)")
              && holidays.Contains("GoingPublic.ClockShared") && holidays.Contains("_director.CanSeclude(out TestRefusal refusal)") && holidays.Contains("TravelCatalogue.CancelChance"),
            "flights: a gated trip is refused from anywhere but the terminal, and a check-in meets every refusal and the chance of a fall-through that setting off did");
        Check(flights.Contains("bool began = Depart(out why, false, true);") && flights.Contains("window == FlightWindow.Early") && flights.Contains("TravelState.FlightMissed || window == FlightWindow.Closed"),
            "flights: checking in begins the trip only while check-in is open");
        Check(holidays.Contains("FlightRules.ExpiryDay(TravelState.TicketDay, TravelState.FlightDay, TravelCatalogue.TicketDays)") && holidays.Contains("FlightRules.Bookable(flightDay, flightMinute, TimeHelper.CurrentDay, MinuteOfDay)")
              && holidays.Contains("Price(trip, flightDay > 0 ? flightDay : TimeHelper.CurrentDay,"),
            "flights: a ticket lasts by its flight, a flight is booked only where the rules allow, and the fare is that of the flight's day");
        Check(door.Contains("Terminals.InReach != null && Settings.Holidays && Settings.HolidayFlights && !GoingPublic.ClockShared") && door.Contains("kind == 4 ? GateKey() : 0") && door.Contains("gate != _doorGate")
              && gate.Contains("panel.Buttons(ButtonCheckIn, _onGate, open,") && gate.Contains("bool open = window == FlightWindow.Open && !TravelState.FlightMissed;") && gate.Contains("Holidays.CheckIn(terminal, out string why)"),
            "flights: the game's panel stands at the terminal with its check-in on the interact key, on only while check-in is open, and is written again only when what it says changes");
        Check(catalogue.Contains("public const TripGate CruiseGate = TripGate.Harbour;") && catalogue.Contains("Gate = CruiseGate,") && L24Count(catalogue, "TripGate.Harbour") == 1,
            "flights: the cruise's gate is one constant, the one switch if the harbour cannot be walked to");
        string dialog = ModSource(@"Travel\TravelAgentDialog.cs"), pages = ModSource(@"Travel\TravelAgentDialog.Flights.cs"), phone = ModSource(@"Travel\TravelPhone.cs");
        Check(dialog.Contains("if (Host.Gated(trip))") && dialog.Contains("DayPage(new FlightPick(trip, first, companion, insured, FlightMode.Book), 0)") && pages.Contains("Host.Buy(trip, pick.First, pick.Companion, pick.Insured, out string failKey, day, minute)")
              && pages.Contains("Host.ChangeFlight(day, minute, out string failKey)") && pages.Contains("Host.ChooseFlight(day, minute, out string failKey)") && pages.Contains("reallife_travel_agent_hand_back"),
            "flights: the agent books a gated trip on the page of its day and hour, and a held ticket's page changes the flight, chooses one for an old ticket or hands it back");
        Check(pages.Contains("OnConfirm = () => Say(TravelDirector.Instance != null ? TravelDirector.Instance.PointToGate()") && phone.Contains("reallife_travel_trips_gate_way") && phone.Contains("!gated;")
              && phone.Contains("flights.PointToGate()") && phone.Contains("Agent = Register("),
            "flights: the Trips contact says the flight and points the way instead of setting off, and the agent's contact is kept to text the stages from");
        // What the pages show is what is taken: a gated trip's fare is quoted as the lowest of the days on offer and says so, never as today's fare.
        string flightPick = pages.Substring(pages.IndexOf("private static int LowestFare(", StringComparison.Ordinal));
        Check(pages.Contains("private static int LowestFare(") && flightPick.Contains("FlightRules.Days(TimeHelper.CurrentDay, Holidays.MinuteOfDay, trip.Departures, DayList)") && flightPick.Contains("Mathf.Min(best, Host.Price(trip, DayList[i],")
              && dialog.Contains("int price = gated ? LowestFare(trip, first, companion, insured) : Host.Price(trip, first, companion, insured, true);")
              && dialog.Contains("int economy = gated ? LowestFare(trip, false, null, false)") && dialog.Contains("int firstClass = gated ? LowestFare(trip, true, null, false)")
              && dialog.Contains("TravelText.T(\"reallife_travel_agent_fare_by_day\")"),
            "flights: before a day is picked the pitch and the ways to travel quote a gated trip's lowest fare and say it follows the day, so the page shows no fare that is not taken");
        // A ticket with no flight is given one for the rise in the fare, in the agent's day and hour pages and in the charge.
        string choose = FlightBody(flights, "public bool ChooseFlight(", "public bool ChangeFlight(");
        Check(flights.Contains("public int ChooseQuote(int day)") && flights.Contains("FlightRules.FareRise(TicketFare(day), TicketFare(TravelState.TicketDay))") && choose.Contains("int rise = ChooseQuote(day);")
              && choose.Contains("TravelEffects.Pay(rise, \"reallife_transaction_holiday_change\")") && choose.Contains("TravelState.TicketPaid += rise;")
              && pages.Contains("Host.ChooseQuote(day)") && pages.Contains("reallife_travel_agent_choose_for") && pages.Contains("reallife_travel_flight_day_choose_rise"),
            "flights: choosing a flight for a ticket with none costs the rise in the fare of the day, and the pages say and charge it");
        string travelText = ModSource(@"Travel\TravelText.cs"), travelPhone = ModSource(@"Travel\TravelPhone.cs");
        Check(Regex.IsMatch(travelText, @"return ahead >= 2\s") && travelText.Contains("\"reallife_travel_flight_when_far\"") && travelText.Contains("Number(ahead)"),
            "flights: a flight more than a day away is named with its weekday and how many days away, so one Thursday is never mistaken for the next");
        Check(travelPhone.Contains("public static bool CanRing => Agent != null && Settings.PhoneContacts && Settings.Holidays;") && travelText.Contains("TravelPhone.CanRing ? \"reallife_travel_ring_agent\" : \"reallife_travel_visit_agency\"")
              && flights.Contains("{ \"ring\", TravelText.RingMe() }") && gate.Contains("\"ring\", TravelText.Ring()") && phone.Contains("\"ring\", TravelText.Ring()") && flights.Contains("\"ring\", TravelText.Ring()"),
            "flights: the texts that send the player to the travel agent say to ring only while the agent is a phone contact, and else to visit an agency");
        string planner = ModSource(@"Planner\Sources\LifeSources.cs");
        Check(planner.Contains("public bool Available => TravelState.HasRoom || FlightHeld;") && planner.Contains("e.JoinBy = FlightRules.ClosesAt(flight)") && planner.Contains("e.Attend = true;")
              && planner.Contains("e.IfMissed = PlannerText.T(\"reallife_planner_flight_missed\"") && planner.Contains("e.HasPlace = true;") && planner.Contains("Settings.Holidays && Settings.HolidayFlights"),
            "flights: the Planner and the Calendar list the flight at the terminal's door with its check-in window, what a miss costs, and only with the option on");
        string trip = ModSource(@"Travel\Holidays.Trip.cs");
        Check(trip.Contains("BoardingWait() > 0") && trip.Contains("_director.Run(BoardRoutine());") && flights.Contains("_director.Skip(goal, \"reallife_travel_tm_flight\", true)") && trip.Contains("bool landed = AtGate(trip);")
              && trip.Contains("reallife_travel_welcome_harbour") && trip.Contains("reallife_travel_welcome_air"),
            "flights: a later flight is waited for with the game's time machine, and the trip ends where it began");
        Check(FlightRules.CarLeft(0f) && FlightRules.CarLeft(FlightRules.CarLeftWithin) && !FlightRules.CarLeft(FlightRules.CarLeftWithin + 0.1f) && !FlightRules.CarLeft(-1f)
              && !FlightRules.CarLeft(float.NaN) && !FlightRules.CarLeft(float.PositiveInfinity) && FlightRules.CarLeftWithin >= 100f && FlightRules.CarLeftWithin <= 220f
              && InOrder(Block(trip, "private void ShowStep()"), "bool gate = AtGate(trip);", "gate && CarLeftNear()", "reallife_travel_depart_car")
              && Block(trip, "private static bool CarLeftNear()").Contains("FlightRules.CarLeft(apart.magnitude)") && Block(trip, "private static bool CarLeftNear()").Contains("GoingPublic.MineVehicle(car)")
              && LocaleFile("en").TryGetValue("reallife_travel_depart_car", out string carCard) && carCard.Contains("parking") && carCard.Length <= 240,
            "flights: the departure card at a gate says that the player's car left near the terminal stays and the city's parking rules go on, and only then");
        string tests = ModSource(@"Travel\TravelDirector.Tests.cs");
        Check(tests.Contains("public void TestFlight()") && tests.Contains("public void TestFlightClock(int minutesBefore)") && tests.Contains("Refuse(test, \"reallife_travel_test_no_gate\"")
              && tests.Contains("Refuse(test, \"reallife_travel_test_no_flight\"") && tests.Contains("Refuse(test, \"reallife_travel_test_flight_past\""),
            "flights: each test entry works when pressed or says why not");
        string logs = flights + terminals;
        Check(logs.Contains("Travel check (terminal):") && logs.Contains("Travel check (flight):") && logs.Contains("Travel check (check-in):") && logs.Contains("Meta.Dev.Verbose"),
            "flights: the self-check lines are written with Developer diagnostics on, one per event");
        // The car left in the lot or at the harbour is left alone while the trip runs: the night's car break-in is not rolled against it.
        string crime = ModSource(@"Crime\OffscreenCrimes.cs");
        Check(crime.Contains("if (day - _carDay >= CarRestDays && !TravelState.Away && Random.value < CarChance * Frequency)"),
            "flights: no car break-in is rolled against the player's cars while a trip is under way");
    }

    private static void FlightTexts()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("flights' texts", words, codes))
        {
            return;
        }
        Dictionary<string, string> en = words[0];
        // Every key the travel sources and the Planner's flight entry name is in English.
        var named = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in System.IO.Directory.GetFiles(FlightPath("Travel"), "*.cs"))
        {
            foreach (Match m in Regex.Matches(System.IO.File.ReadAllText(file), "\"(reallife_(?:travel|planner_flight)_[a-z0-9_]+)\""))
            {
                named.Add(m.Groups[1].Value);
            }
        }
        foreach (Match m in Regex.Matches(ModSource(@"Planner\Sources\LifeSources.cs"), "\"(reallife_planner_flight_[a-z0-9_]+)\""))
        {
            named.Add(m.Groups[1].Value);
        }
        string lost = null;
        foreach (string key in named)
        {
            if (key.EndsWith("_", StringComparison.Ordinal))
            {
                for (int v = 1; v <= 4; v++)
                {
                    if (!en.ContainsKey(key + v))
                    {
                        lost = key + v;
                    }
                }
            }
            else if (!en.ContainsKey(key) && key != "reallife_travelagent_calldialogtype")
            {
                lost = key;
            }
        }
        Check(lost == null && named.Count > 60, "flights' texts: every key the travel sources name is in English (" + named.Count + " keys" + (lost != null ? ", missing " + lost : string.Empty) + ")");

        // The words each family of text is given.
        var data = new[] { "trip", "gate", "when", "open", "close", "metres", "fee", "ring" };
        var carries = new List<KeyValuePair<string, string[]>>
        {
            new KeyValuePair<string, string[]>("reallife_travel_flight_head_", data), new KeyValuePair<string, string[]>("reallife_travel_flight_last_", data), new KeyValuePair<string, string[]>("reallife_travel_flight_missed_", data),
            new KeyValuePair<string, string[]>("reallife_travel_flight_day_book", new[] { "day", "trip", "price" }), new KeyValuePair<string, string[]>("reallife_travel_flight_day_change", new[] { "day", "trip", "fee" }),
            new KeyValuePair<string, string[]>("reallife_travel_flight_day_choose", new[] { "day", "trip" }), new KeyValuePair<string, string[]>("reallife_travel_flight_time", new[] { "trip", "when", "gate", "open", "close" }),
            new KeyValuePair<string, string[]>("reallife_travel_agent_booked_flight", new[] { "trip", "when", "gate", "open", "close" }), new KeyValuePair<string, string[]>("reallife_travel_agent_changed", new[] { "trip", "when", "gate", "open", "close" }),
            new KeyValuePair<string, string[]>("reallife_travel_agent_chosen", new[] { "trip", "when", "gate", "open", "close" }), new KeyValuePair<string, string[]>("reallife_travel_agent_ticket_flight", new[] { "trip", "when", "gate", "open", "close" }),
            new KeyValuePair<string, string[]>("reallife_travel_agent_ticket_back", new[] { "amount" }), new KeyValuePair<string, string[]>("reallife_travel_agent_ticket_choose", new[] { "trip", "gate", "days" }),
            new KeyValuePair<string, string[]>("reallife_travel_agent_ticket_missed", new[] { "trip", "when", "fee", "days" }), new KeyValuePair<string, string[]>("reallife_travel_agent_leaves_from", new[] { "gate" }),
            new KeyValuePair<string, string[]>("reallife_travel_agent_change_for", new[] { "price" }), new KeyValuePair<string, string[]>("reallife_travel_day_in", new[] { "day", "days" }),
            new KeyValuePair<string, string[]>("reallife_travel_flight_when", new[] { "time", "day" }), new KeyValuePair<string, string[]>("reallife_travel_gate_way", new[] { "gate", "metres" }),
            new KeyValuePair<string, string[]>("reallife_travel_door_gate_other", new[] { "trip", "gate" }), new KeyValuePair<string, string[]>("reallife_travel_door_gate_noflight", new[] { "trip", "ring" }),
            new KeyValuePair<string, string[]>("reallife_travel_door_gate_missed", new[] { "ring" }), new KeyValuePair<string, string[]>("reallife_travel_flight_when_far", new[] { "time", "day", "days" }),
            new KeyValuePair<string, string[]>("reallife_travel_flight_day_choose_rise", new[] { "day", "trip", "fee" }), new KeyValuePair<string, string[]>("reallife_travel_agent_choose_for", new[] { "price" }),
            new KeyValuePair<string, string[]>("reallife_travel_door_gate_flight", new[] { "trip", "when" }), new KeyValuePair<string, string[]>("reallife_travel_door_gate_early", new[] { "time" }),
            new KeyValuePair<string, string[]>("reallife_travel_door_gate_open", new[] { "time" }), new KeyValuePair<string, string[]>("reallife_travel_checkin_early", new[] { "time" }),
            new KeyValuePair<string, string[]>("reallife_travel_checkin_closed", new[] { "trip", "ring" }), new KeyValuePair<string, string[]>("reallife_travel_depart_at_gate", new[] { "trip", "gate" }),
            new KeyValuePair<string, string[]>("reallife_travel_depart_no_flight", new[] { "trip", "gate", "ring" }), new KeyValuePair<string, string[]>("reallife_travel_list_wait_board", new[] { "time", "minutes" }),
            new KeyValuePair<string, string[]>("reallife_travel_trips_flight", new[] { "when", "gate", "open", "close" }), new KeyValuePair<string, string[]>("reallife_travel_trips_flight_missed", new[] { "when", "gate", "ring" }),
            new KeyValuePair<string, string[]>("reallife_travel_trips_flight_none", new[] { "gate", "ring" }), new KeyValuePair<string, string[]>("reallife_planner_flight_title", new[] { "trip" }),
            new KeyValuePair<string, string[]>("reallife_planner_flight_what", new[] { "gate", "open", "close", "time" }), new KeyValuePair<string, string[]>("reallife_planner_flight_missed", new[] { "days", "fee", "ring" })
        };
        string bad = null;
        int checkedKeys = 0;
        foreach (KeyValuePair<string, string> pair in en)
        {
            if (!(pair.Key.StartsWith("reallife_travel_", StringComparison.Ordinal) || pair.Key.StartsWith("reallife_planner_flight_", StringComparison.Ordinal) || pair.Key.StartsWith("reallife_opt_tip_holiday_flights", StringComparison.Ordinal)))
            {
                continue;
            }
            bool mine = pair.Key.StartsWith("reallife_planner_flight_", StringComparison.Ordinal) || pair.Key.Contains("flight") || pair.Key.Contains("_gate") || pair.Key.Contains("checkin") || pair.Key.Contains("wait_board")
                        || pair.Key.Contains("welcome_air") || pair.Key.Contains("welcome_harbour") || pair.Key.Contains("depart_gate_") || pair.Key.Contains("agent_change") || pair.Key.Contains("agent_choose")
                        || pair.Key.Contains("agent_that_") || pair.Key.Contains("agent_other_day") || pair.Key.Contains("agent_other_time") || pair.Key.Contains("agent_pick_day") || pair.Key.Contains("day_today")
                        || pair.Key.Contains("day_tomorrow") || pair.Key.Contains("day_in");
            if (!mine)
            {
                continue;
            }
            checkedKeys++;
            string value = pair.Value;
            if (value.Length == 0 || value.Contains('!') || value.Contains((char)0x2014) || value.Contains((char)0x2013) || value.Contains(" - ") || value.Contains(';') || value.Contains("harbor") || value.Contains("Harbor"))
            {
                bad = pair.Key + " (style)";
                break;
            }
            if (value.Length > 240)
            {
                bad = pair.Key + " (over 240 characters)";
                break;
            }
            foreach (KeyValuePair<string, string[]> c in carries)
            {
                if (pair.Key == c.Key || (c.Key.EndsWith("_", StringComparison.Ordinal) && pair.Key.StartsWith(c.Key, StringComparison.Ordinal)) || (c.Key == "reallife_travel_flight_day_change" && pair.Key == c.Key + "_free")
                    || (c.Key == "reallife_travel_agent_changed" && pair.Key == "reallife_travel_agent_changed_free"))
                {
                    foreach (Match m in Regex.Matches(value, @"\{([a-z_]+)\}"))
                    {
                        if (Array.IndexOf(c.Value, m.Groups[1].Value) < 0)
                        {
                            bad = pair.Key + " ({" + m.Groups[1].Value + "} is not given)";
                        }
                    }
                }
            }
            if (bad != null)
            {
                break;
            }
        }
        Check(bad == null && checkedKeys > 60, "flights' texts: no dash, exclamation mark, semicolon or American spelling, none over 240 characters, and only the words each text is given (" + checkedKeys + " keys" + (bad != null ? ", " + bad : string.Empty) + ")");
        // Nothing sends the player to ring the agent in so many words: it is {ring}, which is a visit to an agency where there is no contact to ring.
        string ringBad = null;
        foreach (KeyValuePair<string, string> pair in en)
        {
            if (pair.Key.StartsWith("reallife_travel_", StringComparison.Ordinal) || pair.Key.StartsWith("reallife_planner_flight_", StringComparison.Ordinal))
            {
                string v = pair.Value;
                if (pair.Key != "reallife_travel_ring_agent" && pair.Key != "reallife_travel_ring_me" && (v.Contains("Ring the travel agent") || v.Contains("Ring me") || v.Contains("ring me") || v.Contains("Ring Getaways")
                                                                                                            || v.Contains("ring the travel agent") || v.Contains("I will text you")))
                {
                    ringBad = pair.Key;
                    break;
                }
            }
        }
        bool carriesRing = true;
        foreach (string key in new[] { "reallife_travel_door_gate_noflight", "reallife_travel_door_gate_missed", "reallife_travel_checkin_closed", "reallife_travel_depart_no_flight", "reallife_travel_trips_flight_missed",
                                       "reallife_travel_trips_flight_none", "reallife_planner_flight_missed", "reallife_travel_flight_missed_1", "reallife_travel_flight_missed_2", "reallife_travel_flight_missed_3",
                                       "reallife_travel_flight_missed_4" })
        {
            carriesRing &= en[key].Contains("{ring}");
        }
        Check(ringBad == null && carriesRing && en["reallife_travel_ring_agent"] == "Ring the travel agent" && en["reallife_travel_visit_agency"].StartsWith("Visit", StringComparison.Ordinal),
            "flights' texts: every text that sends the player to the travel agent takes the words from {ring}" + (ringBad != null ? ", " + ringBad + " says to ring in so many words" : string.Empty));
        // The fee quoted after a miss is the fee before the rise in a dearer day's fare: each text that names it says that a dearer day adds to it.
        bool riseSaid = true;
        foreach (string key in new[] { "reallife_travel_flight_missed_1", "reallife_travel_flight_missed_2", "reallife_travel_flight_missed_3", "reallife_travel_flight_missed_4", "reallife_travel_agent_ticket_missed",
                                       "reallife_planner_flight_missed" })
        {
            riseSaid &= en[key].Contains("{fee}") && en[key].Contains("dearer");
        }
        Check(riseSaid, "flights' texts: each text that quotes the fee for moving a missed flight says that a dearer day's fare is added to it");
        string label = en["reallife_travel_flights"], tip = en["reallife_opt_tip_holiday_flights"];
        Check(label.Split(' ').Length <= 9 && label.Length <= 60 && tip.Split(' ').Length <= 32 && tip.Length <= 190, "flights' texts: the option's label is at most nine words and its tip at most 32 words and 190 characters");
        Check(en.ContainsKey("reallife_transaction_holiday_change") && en.ContainsKey("reallife_transaction_holiday_change_label"), "flights' texts: the fee of a change is a bank transaction with its label");
        string guide = en["reallife_guide_travel"];
        bool facts = true;
        foreach (string fact in new[] { "flight_check_open", "flight_check_close", "flight_head", "flight_notice", "flight_ahead", "flight_change_early", "flight_change_late", "flight_change_late_insured", "flight_grace" })
        {
            facts &= guide.Contains("{" + fact + "}");
        }
        Check(facts && guide.Contains("# Flights (option: 'Holidays leave from the airport')") && guide.Contains("<b>Check in</b>") && guide.Contains("<b>Wait for boarding</b>") && guide.Contains("<b>Show me the way</b>"),
            "flights' texts: the travel Guide page has its Flights section, with the facts filled from the code");
        string docs = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\travel.md")));
        Check(docs.Contains("## Flights") && docs.Contains("Terminals.cs") && docs.Contains("FlightRules") && !docs.Contains("no airport building"), "flights' texts: the travel docs page describes the flights and no longer says there is no airport");
        // Each of the three stage notices has four variants, all of them told for some flight.
        bool four = true;
        foreach (string prefix in new[] { "reallife_travel_flight_head_", "reallife_travel_flight_last_", "reallife_travel_flight_missed_" })
        {
            var distinct = new HashSet<string>(StringComparer.Ordinal);
            for (int v = 1; v <= 4; v++)
            {
                distinct.Add(en[prefix + v]);
            }
            four &= distinct.Count == 4;
        }
        Check(four, "flights' texts: each stage's message has four different variants");
    }

    // The flight's clock and the reach tests run often while a flight is held: they allocate nothing.
    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static int FlightLoop(int flight, int rounds)
    {
        int total = 0;
        for (int i = 0; i < rounds; i++)
        {
            int now = flight - 400 + i % 500;
            total += FlightRules.NextStage(flight, now, i & 3, false) + (int)FlightRules.Window(flight, now);
        }
        return total;
    }

    private static void FlightCost()
    {
        FlightLoop(FlightAt(20, 14), 1000);   // warm up
        long before = GC.GetAllocatedBytesForCurrentThread();
        int sum = FlightLoop(FlightAt(20, 14), 1000000);
        long used = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(sum != 0 && used < 4096, "flights: a million flight clock steps allocate nothing (" + used + " bytes)");
    }
}
