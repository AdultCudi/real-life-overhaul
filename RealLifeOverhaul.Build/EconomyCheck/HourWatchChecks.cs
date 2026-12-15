using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;

// The game's morning deliveries kept whole (Scripts/Core/HourRules.cs, HourWatch.cs, HourWatchGame.cs). The case: a player's import
// plans (two importers, each with a purchasing agent, on a repeating order) and wholesale contracts stopped delivering for good, the
// dates of the orders left in the past (a plan's 225 when the day was 226, an urgent order's 226 on the day, two wholesale contracts'
// 232 at 17:05 on day 232) with the orders on. The game's hour pass runs both deliveries once a day at 08:00, after the handlers of the
// hour event and its helpers and after its pricing plans, and moves a record's day before it delivers it: so one throw before them, or
// in an earlier record's delivery, strands every later record every morning. Reproduced here with the game's pass as steps, the stop in
// four places and the records as the game keeps them; then the watch's answers, and what a load of a stuck save does (HourPricingChecks
// has the pricing plans). The model below is the game's own rules as read from its code: a delivery moves the order's day first, a
// regular order's next day is a Monday, a delivery on any day but a Monday cuts a contract's standing amount to what is left of the
// week, the Monday's pass turns every count and clears the importers' week.
internal static partial class Program
{
    private enum HwStop
    {
        None,
        BeforeMod,   // another mod's handler of the hour event threw before this mod's was called
        Helper,      // a handler after this mod's, or one of the game's helpers before the deliveries, threw
    }

    private sealed class HwOrder
    {
        public string Name;
        public bool On = true, Repeat = true, Urgent, Mine = true, Poison;
        public int Due, ThisWeek, LastWeek, Standing = 100, Max = 100;
        public int Delivered, Charged, LastAmount;   // deliveries made, money taken, the amount of the last delivery
    }

    private sealed class HwPlan
    {
        public string Name = "plan";
        public bool Assigned = true, Mine = true, Poison, PoisonFirst;   // Poison throws after its next update has moved; PoisonFirst before
        public int NextDay, NextHour = HourRules.DeliveryHour, Every = 24, Updates, Faults;
    }

    private sealed class HwWorld
    {
        public readonly List<HwOrder> Wholesale = new List<HwOrder>();
        public readonly List<HwOrder> Imports = new List<HwOrder>();
        public readonly List<HwPlan> Plans = new List<HwPlan>();
        public readonly HourLook Look = new HourLook();   // the watch's own book-keeping, the real class
        public HourMarks Marks => Look.Marks;
        public readonly List<DeliveryRecord> Records = new List<DeliveryRecord>();
        public readonly List<DeliveryAction> Steps = new List<DeliveryAction>();
        public readonly HashSet<HwOrder> Tried = new HashSet<HwOrder>();
        public readonly List<(HwOrder Order, int Amount, int Week)> Held = new List<(HwOrder, int, int)>();   // HourWatchGame.Held: a regular order that comes on another day than its Monday
        public readonly DeliveryRun WholesaleRun = new DeliveryRun();
        public readonly DeliveryRun ImportRun = new DeliveryRun();
        public readonly DeliveryRun PricingRun = new DeliveryRun();
        public readonly Dictionary<HwPlan, int> PlanTold = new Dictionary<HwPlan, int>();
        public readonly List<DeliveryAction> Later = new List<DeliveryAction>();
        public bool Watch, Guest;
        public int Day, Hour, TriedDay = -1, HoursRun;
        public int ImportMax, WeekUsed;   // the importer's weekly limit (0: none modelled) and what the week's orders have used of it
        public int Cleared, LogLines;      // the importers' orders of the week cleared by the last look; the lines the watch wrote
        public int WeekEntries, WeekClears, Notices, StuckNotices, StuckCount, Lines, Acts;
        public int PlanLines, PlanStacks, PlanDropLogs;
        public string LastLine = string.Empty, LastStopped = string.Empty, LastPlanLine = string.Empty;
    }

    // DeliveryHelper.GetNextDeliveryDay as the game's code reads, kept apart from the rules' twin so the two are held to each other.
    private static int HwGameNextDelivery(int day, int hour)
    {
        int sinceMonday = (day - 1) % 7;                // TimeHelper.GetDayOfWeek: 0 Monday ... 6 Sunday
        int next = day + (0 - sinceMonday + 7) % 7;     // TimeHelper.GetNextDayOfWeekNumber(Monday)
        bool lockPeriod = (sinceMonday == 6 && hour >= 20) || (sinceMonday == 0 && hour < 8);
        return lockPeriod || sinceMonday == 0 ? next + 7 : next;
    }

    // One delivery as the game makes it: the money, the goods and the week's counts; and, on any day but a Monday, a contract's cut standing amount.
    private static void HwDeliver(HwWorld w, HwOrder o, bool imports)
    {
        o.Delivered++;
        o.Charged++;
        int amount = o.Standing;
        if (imports && w.ImportMax > 0)
        {
            amount = Math.Max(0, Math.Min(amount, w.ImportMax - w.WeekUsed));   // ImportPartnership.DoDeliveries: the week's limit is a clamp of the one delivery
            w.WeekUsed += amount;
        }
        o.LastAmount = amount;
        o.ThisWeek += amount;
        if (imports)
        {
            w.WeekEntries++;
        }
        else if (!HourRules.IsMonday(w.Day))
        {
            o.Standing = Math.Min(o.Standing, o.Max - o.ThisWeek);
        }
    }

    // BusinessHelper.HandleWholesaleDeliveries' loop and ImportPartnership.DoAllDeliveries' (the one body here): each record's day is made not past
    // (to tomorrow), a due one has its next day moved first and is then delivered (a poison one throws there), and on a Monday its counts turn.
    private static void HwGameLoop(HwWorld w, List<HwOrder> list, bool imports)
    {
        bool monday = HourRules.IsMonday(w.Day);
        foreach (HwOrder o in new List<HwOrder>(list))
        {
            if (o == null)
            {
                throw new NullReferenceException("a null entry in the game's list");
            }
            if (o.On && o.Due < w.Day)
            {
                o.Due = w.Day + 1;
            }
            if (o.On && o.Due == w.Day)
            {
                o.Due = HwGameNextDelivery(w.Day, w.Hour);
                o.On = o.Repeat;
                if (o.Poison)
                {
                    throw new InvalidOperationException("a delivery that throws after its day has moved");
                }
                HwDeliver(w, o, imports);
                o.Urgent = false;
            }
            if (monday)
            {
                o.LastWeek = o.ThisWeek;
                o.ThisWeek = 0;
            }
        }
        if (imports && monday)
        {
            w.WeekEntries = 0;
            w.WeekUsed = 0;
        }
    }

    // One hour of the game's pass: the hour event (this mod's handler opens the hour and does the pricing plans first), the helpers, the game's own
    // pricing step, at 08:00 the two deliveries, the end of the hour.
    private static void HwPass(HwWorld w, HwStop stop)
    {
        int abs = HourRules.Abs(w.Day, w.Hour);
        if (stop == HwStop.BeforeMod)
        {
            return;
        }
        if (w.Watch && !w.Guest)
        {
            w.Marks.Open(abs);
            HwHoldOtherDay(w);
            HwPricingStep(w);
        }
        if (stop == HwStop.Helper)
        {
            return;
        }
        try
        {
            HwGamePricing(w);
            if (w.Hour == HourRules.DeliveryHour)
            {
                HwGameLoop(w, w.Wholesale, false);
                HwGameLoop(w, w.Imports, true);
            }
        }
        catch (Exception)
        {
            return;   // a plan or a record threw: the rest of the pass and the end of the hour never ran
        }
        if (w.Watch && !w.Guest)
        {
            w.Marks.Close(abs);
            HwLetGo(w);
        }
    }

    // HourWatchGame.HoldOtherDay and LetGo: the player's regular contracts due on a delivery morning that is no Monday's kept as they stand, and put
    // back after the delivery by the rule.
    private static void HwHoldOtherDay(HwWorld w)
    {
        HwLetGo(w);
        if (!HourRules.OtherDay(w.Day, w.Hour))
        {
            return;
        }
        foreach (HwOrder o in w.Wholesale)
        {
            if (o != null && o.On && !o.Urgent && o.Due == w.Day && o.Mine)
            {
                w.Held.Add((o, o.Standing, o.ThisWeek));
            }
        }
    }

    private static void HwLetGo(HwWorld w)
    {
        foreach ((HwOrder o, int amount, int week) in w.Held)
        {
            if (HourRules.AsMonday(amount, week, o.Standing, o.ThisWeek, o.LastWeek, out int standing, out int thisWeek, out int last))
            {
                o.Standing = standing;
                o.ThisWeek = thisWeek;
                o.LastWeek = last;
            }
        }
        w.Held.Clear();
    }

    // HourWatchGame's steps for one list, in the game's own order: the record's day moves first, then the goods come, the counts turn once. A
    // contract's next day is the one the game's 08:00 pass would have set (the rules' RegularDayAfter), an import plan's the same; the plans of the
    // import list run in two parts with the importers' week cleared between (HourWatchGame.Mend), the late ones first.
    private static void HwMend(HwWorld w, List<HwOrder> list, DeliveryRun run, bool imports, int loadDay)
    {
        var snapshot = new List<HwOrder>(list);
        w.Records.Clear();
        foreach (HwOrder o in snapshot)
        {
            w.Records.Add(new DeliveryRecord
            {
                Present = o != null, Sound = true, Mine = o == null || o.Mine, On = o != null && o.On && !w.Tried.Contains(o),
                Urgent = o != null && o.Urgent, Due = o != null ? o.Due : 0
            });
        }
        HourRules.Plan(w.Records, w.Day, w.Hour, loadDay, w.Steps);
        if (imports)
        {
            HourRules.Postpone(w.Steps, w.Later);
        }
        Func<int, bool> drop = i =>
        {
            if (i >= list.Count || !ReferenceEquals(list[i], snapshot[i]))
            {
                return false;
            }
            list.RemoveAt(i);
            return true;
        };
        Func<int, bool, bool> bring = (i, hold) =>
        {
            HwOrder o = snapshot[i];
            w.Tried.Add(o);
            o.Due = HourRules.RegularDayAfter(o.Due, w.Day, w.Hour, HwGameNextDelivery(w.Day, w.Hour));
            o.On = o.Repeat;
            if (o.Poison)
            {
                throw new InvalidOperationException("a delivery that throws after its day has moved");
            }
            int standing = o.Standing;
            if (!imports && !hold && !o.Urgent && !HourRules.IsMonday(w.Day))
            {
                w.Held.Add((o, o.Standing, o.ThisWeek));
            }
            HwDeliver(w, o, imports);
            o.Standing = hold ? standing : o.Standing;
            HwLetGo(w);
            o.Urgent = false;
            return true;
        };
        Func<int, bool, int> move = (i, urgent) =>
        {
            HwOrder o = snapshot[i];
            o.Due = urgent ? HourRules.NextDeliveryDay(w.Day, w.Hour) : HwGameNextDelivery(w.Day, w.Hour);
            return o.Due;
        };
        Func<int, bool, int> turn = (i, unreached) =>
        {
            HwOrder o = snapshot[i];
            if (!HourRules.Turned(o.ThisWeek, o.LastWeek, unreached, out int last))
            {
                return 0;
            }
            o.LastWeek = last;
            o.ThisWeek = 0;
            return 1;
        };
        HourRules.Run(w.Steps, drop, bring, move, turn, run);
        if (!imports)
        {
            return;
        }
        w.Cleared = 0;
        if (HourRules.ClearWeek(w.Day, w.Hour, w.WeekEntries, run.Late > 0))
        {
            w.Cleared = w.WeekEntries;
            w.WeekEntries = 0;
            w.WeekUsed = 0;
            w.WeekClears++;
        }
        if (w.Later.Count > 0)
        {
            HourRules.Run(w.Later, drop, bring, move, turn, run);
        }
    }

    // HourWatch.Look between frames, with the real HourLook: the hours the clock has passed are accounted for; once an hour the lists are looked at, an
    // order due before the day the save was loaded on being given a new day instead of brought, whatever hours have passed since the load.
    private static void HwWatch(HwWorld w)
    {
        if (w.Guest)
        {
            return;
        }
        HwLetGo(w);
        if (!w.Look.Arrive(w.Day, w.Hour, true))
        {
            return;
        }
        if (w.Tried.Count > 0 && w.TriedDay != w.Day)
        {
            w.Tried.Clear();
        }
        w.TriedDay = w.Day;
        w.WholesaleRun.Clear();
        w.ImportRun.Clear();
        w.Cleared = 0;
        HwMend(w, w.Wholesale, w.WholesaleRun, false, w.Look.LoadDay);
        HwMend(w, w.Imports, w.ImportRun, true, w.Look.LoadDay);
        int cleared = w.Cleared;
        bool acted = w.WholesaleRun.Acted || w.ImportRun.Acted || cleared > 0;
        if (w.Look.ToLog(w.Day, acted, false))
        {
            w.Lines++;
            w.LastStopped = HourRules.Stopped(w.Marks);
            w.LastLine = HourRules.Line(w.Day, w.Hour, w.LastStopped, w.WholesaleRun, w.ImportRun, cleared);
            if (acted)
            {
                w.Acts++;
            }
            else
            {
                w.LogLines++;
            }
            if (w.Look.TellLate(w.Day, w.WholesaleRun.Brought + w.ImportRun.Brought))
            {
                w.Notices++;
            }
            int stuck = w.WholesaleRun.Moved + w.ImportRun.Moved;
            w.StuckNotices += stuck > 0 ? 1 : 0;
            w.StuckCount += stuck;
        }
        w.Marks.Clear();
    }

    // A save loaded: the watch sees it for the first time, nothing of its hours yet, on the day the clock shows.
    private static void HwLoad(HwWorld w)
    {
        w.Watch = true;
        w.Look.Begin(w.Day);
        w.Tried.Clear();
        w.TriedDay = -1;
    }

    private static HwWorld HwWorldAt(int day, int hour, bool watch, Action<HwWorld> setup)
    {
        var w = new HwWorld { Watch = watch, Day = day, Hour = hour };
        setup(w);
        return w;
    }

    // The clock run on hour by hour to (day, hour), each hour's pass with the stop 'stops' asks for, the watch looking every 'tickEvery' hours.
    private static void HwTo(HwWorld w, int day, int hour, Func<int, int, HwStop> stops, int tickEvery)
    {
        while (w.Day < day || (w.Day == day && w.Hour < hour))
        {
            w.Hour++;
            if (w.Hour == HourRules.HoursInDay)
            {
                w.Hour = 0;
                w.Day++;
            }
            HwPass(w, stops(w.Day, w.Hour));
            w.HoursRun++;
            if (w.Watch && w.HoursRun % tickEvery == 0)
            {
                HwWatch(w);
            }
        }
    }

    private static HwStop HwNever(int day, int hour)
    {
        return HwStop.None;
    }

    // The pass stops at 08:00 from day 224 on, in a helper before the deliveries.
    private static HwStop HwStoppedFor224(int day, int hour)
    {
        return day >= 224 && hour == HourRules.DeliveryHour ? HwStop.Helper : HwStop.None;
    }

    // The pass stops at 08:00 every day, in a helper before the deliveries.
    private static HwStop HwStoppedAt8(int day, int hour)
    {
        return hour == HourRules.DeliveryHour ? HwStop.Helper : HwStop.None;
    }

    private static HwOrder HwOrderOf(string name, int due)
    {
        return new HwOrder { Name = name, Due = due };
    }

    // The report's save: two import plans (a regular one and an urgent one out for the day after) and two wholesale one-offs due on Monday 232, the
    // importers' week holding the orders of the week before the stop.
    private static void HwReportSetup(HwWorld w)
    {
        HwOrder jet = HwOrderOf("JetCargo", 225);
        jet.ThisWeek = 100;
        HwOrder sea = HwOrderOf("SeaSide", 226);
        sea.Urgent = true;
        sea.ThisWeek = 30;
        w.Imports.Add(jet);
        w.Imports.Add(sea);
        for (int i = 1; i <= 2; i++)
        {
            HwOrder metro = HwOrderOf("Metro " + i, 232);
            metro.Repeat = false;
            w.Wholesale.Add(metro);
        }
        w.WeekEntries = 2;
    }

    // The report's save as the game left it: run from day 224 to (day, hour) with the pass stopped each morning and no watch.
    private static HwWorld HwStuckSave(int day, int hour)
    {
        HwWorld w = HwWorldAt(224, 0, false, HwReportSetup);
        HwTo(w, day, hour, HwStoppedFor224, 1);
        return w;
    }

    private static int HwDelivered(HwWorld w)
    {
        int sum = 0;
        foreach (HwOrder o in w.Imports)
        {
            sum += o != null ? o.Delivered : 0;
        }
        foreach (HwOrder o in w.Wholesale)
        {
            sum += o != null ? o.Delivered : 0;
        }
        return sum;
    }

    // Every figure a look could change, in one line: what a healthy load must leave as it was.
    private static string HwState(HwWorld w)
    {
        var text = new System.Text.StringBuilder();
        foreach (List<HwOrder> list in new[] { w.Wholesale, w.Imports })
        {
            foreach (HwOrder o in list)
            {
                text.Append(o == null ? "null" : o.Name + ":" + o.On + o.Urgent + o.Due + "/" + o.ThisWeek + "/" + o.LastWeek + "/" + o.Standing + "/" + o.Delivered + "/" + o.Charged).Append(';');
            }
        }
        return text.Append(w.WeekEntries).ToString();
    }

    private static void HourWatchChecks()
    {
        HwReport();
        HwLoadedStuck();
        HwLoadedWeekRules();
        HwHealthyLoads();
        HwStopsAndSkips();
        HwBadRecords();
        HwMonday();
        HwOtherDay();
        HwPricing();
        HwRulesEdges();
        HwMarks();
        HwReviewed();
        HwCost();
        HwSources();
        HwWords();
    }

    // The rules run once a game hour over every contract and plan the player has: a look at 200 records and 50 pricing plans stays far under a millisecond.
    private static void HwCost()
    {
        var records = new List<DeliveryRecord>(200);
        for (int i = 0; i < 200; i++)
        {
            records.Add(new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Urgent = i % 5 == 0, Due = 224 + i % 4 });
        }
        var plans = new List<PlanRecord>(50);
        for (int i = 0; i < 50; i++)
        {
            plans.Add(new PlanRecord { Present = true, Mine = true, Assigned = i % 2 == 0, Due = i % 3 == 0 });
        }
        var steps = new List<DeliveryAction>(600);
        var planSteps = new List<PlanAction>(50);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int n = 0; n < 2000; n++)
        {
            HourRules.Plan(records, 226, 9, n % 2 == 0 ? 226 : 0, steps);
            HourRules.PlanPricing(plans, planSteps);
        }
        double each = clock.Elapsed.TotalMilliseconds / 2000;
        Check(each < 1.0 && steps.Count > 200, "hour watch: a look at 200 records and 50 pricing plans takes under a budget of 1 ms (" + each.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " ms, "
            + steps.Count + " steps)");
    }

    private static void HwReport()
    {
        HwWorld tuesday = HwStuckSave(226, 16);
        bool stuck = tuesday.Imports[0].Due == 225 && tuesday.Imports[0].On && tuesday.Imports[1].Due == 226 && tuesday.Imports[1].On && tuesday.Imports[1].Urgent;
        Check(stuck && HwDelivered(tuesday) == 0,
            "hour watch: the report reproduced on Tuesday 226 at 16:00: the game's pass stops at 08:00, so neither importer's plan is reached: both still on, the regular plan's day 225 and the urgent order's 226 "
            + "left in the past (" + tuesday.Imports[0].Due + " and " + tuesday.Imports[1].Due + "), " + HwDelivered(tuesday) + " deliveries");
        HwWorld monday = HwStuckSave(232, 17);
        Check(monday.Wholesale[0].Due == 232 && monday.Wholesale[0].On && monday.Wholesale[1].Due == 232 && monday.Wholesale[1].On && HwDelivered(monday) == 0,
            "hour watch: and on Monday 232 at 17:00 the two wholesale contracts still show day 232 undelivered, " + HwDelivered(monday) + " deliveries in nine days");

        // The same days with the watch looking every hour from the start: each morning's stop is found and what it missed is brought that morning, once.
        HwWorld watched = HwWorldAt(224, 0, true, w =>
        {
            HwReportSetup(w);
            w.Wholesale.Clear();
            HwOrder metro = HwOrderOf("Metro", 225);
            metro.ThisWeek = 100;
            w.Wholesale.Add(metro);
        });
        HwTo(watched, 232, 17, HwStoppedFor224, 1);
        HwOrder jet = watched.Imports[0];
        HwOrder sea = watched.Imports[1];
        HwOrder contract = watched.Wholesale[0];
        Check(jet.Delivered == 2 && jet.Charged == 2 && sea.Delivered == 2 && sea.Charged == 2 && contract.Delivered == 2 && contract.Charged == 2 && jet.Due == 239 && contract.Due == 239,
            "hour watch: with the watch from the start the same days bring each plan and contract on the mornings it was due (Monday 225, Monday 232, the urgent order on Tuesday 226), each once and charged once, and the next "
            + "day is the Monday after (" + jet.Due + ")");
        Check(watched.Acts == 3 && watched.Notices == 3 && watched.StuckNotices == 0 && watched.LastLine.Contains("hour 08 of day 232") && watched.LastLine.Contains("opened and never closed"),
            "hour watch: the player is told and the log written once on each of the mornings it brought (" + watched.Acts + " mornings, " + watched.Notices + " notices) and never told of stuck orders: the watch saw each stop; "
            + watched.LastLine);
    }

    // What a load of a stuck save does: nothing is brought or paid for what was stuck before; a regular order goes to the game's next regular day, an urgent
    // one to the next delivery hour's; what was due this morning is brought; the week's counts of an order its Monday never reached are turned once.
    private static void HwLoadedStuck()
    {
        HwWorld w = HwStuckSave(226, 16);
        HwLoad(w);
        HwWatch(w);
        HwOrder jet = w.Imports[0];
        HwOrder sea = w.Imports[1];
        Check(jet.Due == 232 && jet.On && jet.Repeat && jet.Delivered == 0 && jet.Charged == 0,
            "hour watch: a save loaded on Tuesday 226 at 16:00: the regular import plan stuck on Monday 225 is given the game's own next regular day, Monday " + jet.Due + ", and nothing is brought or paid for it");
        Check(jet.LastWeek == 100 && jet.ThisWeek == 0,
            "hour watch: its week's counts, which Monday 225's pass never turned, are turned once (last week " + jet.LastWeek + ", this week " + jet.ThisWeek + ")");
        Check(sea.Delivered == 1 && sea.Charged == 1 && !sea.Urgent && sea.Due == 232 && sea.ThisWeek == 130 && sea.LastWeek == 0,
            "hour watch: the urgent order due today (Tuesday 226) with 08:00 behind the clock is this morning's delivery and is brought at once like one missed while watching, paid once, its counts left as the game would "
            + "(this week " + sea.ThisWeek + ": it is not late, its day is after Monday 225)");
        Check(w.Wholesale[0].Due == 232 && w.Wholesale[1].Due == 232 && w.Wholesale[0].Delivered == 0 && w.Wholesale[1].Delivered == 0,
            "hour watch: orders due on Monday 232 are not due yet and are left alone");
        Check(w.StuckNotices == 1 && w.StuckCount == 1 && w.Notices == 1 && w.WeekClears == 1 && w.WeekEntries == 1,
            "hour watch: one notice for the stuck order (" + w.StuckNotices + ", naming " + w.StuckCount + "), one for the brought one (" + w.Notices + "), the importers' week of a Monday that never ran cleared once before the look's "
            + "plan of the day is delivered (" + w.WeekClears + "), the delivered plan's own entry left in it (" + w.WeekEntries + ")");
        Check(w.LastLine.Contains("1 regular on day 232") && w.LastLine.Contains("0 urgent (") && w.LastLine.Contains("not brought or paid for until then") && w.LastLine.Contains("no stopped hour was seen"),
            "hour watch: the log line says how many were given which day, and that no stopped hour was seen: " + w.LastLine);
        HwWatch(w);
        w.Hour = 17;
        HwWatch(w);
        Check(jet.Due == 232 && jet.LastWeek == 100 && sea.Delivered == 1 && w.Acts == 1 && w.StuckNotices == 1,
            "hour watch: looked at again in the hours after, nothing is moved, turned or told twice");

        // the next regular day comes: the game's pass brings the plan whole, once
        HwTo(w, 232, 9, HwNever, 1);
        Check(jet.Delivered == 1 && jet.Charged == 1 && jet.LastAmount == 100 && jet.Due == 239 && sea.Delivered == 2 && w.Acts == 1,
            "hour watch: and Monday 232's 08:00, run by the game, brings the plan once (" + jet.Delivered + "), whole (" + jet.LastAmount + "), the watch doing nothing more (" + w.Acts + " act)");

        // the same load, the next regular 08:00 stopped again: the watch brings it once that morning
        HwWorld again = HwStuckSave(226, 16);
        HwLoad(again);
        HwWatch(again);
        HwTo(again, 232, 9, (d, h) => d == 232 && h == HourRules.DeliveryHour ? HwStop.Helper : HwStop.None, 1);
        Check(again.Imports[0].Delivered == 1 && again.Imports[0].Charged == 1 && again.Notices == 2 && again.Acts == 2,
            "hour watch: the same save, Monday 232's 08:00 stopped again: the watch brings the plan once that morning (" + again.Imports[0].Delivered + ") and tells the player (" + again.Notices + " notices in all)");

        // a regular order at the weekly maximum, due Monday 225, loaded on the Tuesday
        HwOrder max = HwOrderOf("Metro at its maximum", 225);
        max.ThisWeek = 100;
        HwWorld tue = HwWorldAt(226, 16, false, x => x.Wholesale.Add(max));
        HwLoad(tue);
        HwWatch(tue);
        Check(max.Due == 232 && max.Standing == 100 && max.LastWeek == 100 && max.ThisWeek == 0 && max.Delivered == 0 && max.Charged == 0 && tue.StuckNotices == 1,
            "hour watch: a regular order at the weekly maximum, due Monday 225, loaded on Tuesday 226: day " + max.Due + ", amount unchanged (" + max.Standing + "), counts turned once ("
            + max.LastWeek + " and " + max.ThisWeek + "), nothing brought or paid");
        HwTo(tue, 232, 9, HwNever, 1);
        Check(max.Delivered == 1 && max.Charged == 1 && max.LastAmount == 100 && max.Standing == 100 && tue.Acts == 1,
            "hour watch: the 08:00 of day 232 brings it whole (" + max.LastAmount + "), once, and its standing amount is still " + max.Standing);

        // loaded on the Monday itself in the evening: this morning's delivery
        HwOrder monday = HwOrderOf("Metro at its maximum", 225);
        monday.ThisWeek = 100;
        HwWorld mon = HwWorldAt(225, 17, false, x => x.Wholesale.Add(monday));
        HwLoad(mon);
        HwWatch(mon);
        Check(monday.Delivered == 1 && monday.Charged == 1 && monday.Standing == 100 && monday.LastWeek == 200 && monday.ThisWeek == 0 && monday.Due == 232 && mon.Notices == 1 && mon.StuckNotices == 0,
            "hour watch: the same order loaded on Monday 225 at 17:05 is brought now (" + monday.Delivered + "), its amount unchanged (" + monday.Standing + "), its counts turned with the delivery (" + monday.LastWeek + ")");

        // urgent orders: the next delivery hour's day, and a turn only when a Monday passed over it
        HwOrder friday = HwOrderOf("Urgent, due Wednesday", 227);
        friday.Urgent = true;
        friday.ThisWeek = 30;
        HwWorld fri = HwWorldAt(229, 16, false, x => x.Wholesale.Add(friday));
        HwLoad(fri);
        HwWatch(fri);
        Check(friday.Due == 230 && friday.Urgent && friday.ThisWeek == 30 && friday.LastWeek == 0 && friday.Delivered == 0,
            "hour watch: an urgent order due Wednesday, loaded on Friday: Saturday (" + friday.Due + "), still urgent, no turn (Monday 225's pass was not the last it could have missed: its day is after it)");
        HwOrder later = HwOrderOf("Urgent, due Wednesday", 227);
        later.Urgent = true;
        later.ThisWeek = 30;
        HwWorld next = HwWorldAt(233, 16, false, x => x.Wholesale.Add(later));
        HwLoad(next);
        HwWatch(next);
        Check(later.Due == 234 && later.Urgent && later.LastWeek == 30 && later.ThisWeek == 0 && later.Delivered == 0,
            "hour watch: due Wednesday and loaded the Tuesday after: Wednesday (" + later.Due + "), turned (Monday 232's pass passed over it: " + later.LastWeek + ")");

        // loaded before 08:00: an urgent order stuck is put on today, one due today is left alone; a regular one is put on the Monday
        HwOrder old = HwOrderOf("Urgent, stuck", 225);
        old.Urgent = true;
        HwOrder todayOrder = HwOrderOf("Urgent, due today", 226);
        todayOrder.Urgent = true;
        HwOrder regular = HwOrderOf("Regular, stuck", 225);
        HwWorld early = HwWorldAt(226, 7, false, x =>
        {
            x.Imports.Add(old);
            x.Imports.Add(todayOrder);
            x.Imports.Add(regular);
        });
        HwLoad(early);
        HwWatch(early);
        Check(old.Due == 226 && todayOrder.Due == 226 && todayOrder.Delivered == 0 && regular.Due == 232 && early.StuckCount == 2 && early.StuckNotices == 1,
            "hour watch: loaded at 07:00 an urgent order stuck from before is put on today (" + old.Due + "), one due today is not touched (" + todayOrder.Due + ", " + todayOrder.Delivered + " delivered), a regular one is put on Monday "
            + regular.Due);
        HwTo(early, 226, 9, HwNever, 1);
        Check(old.Delivered == 1 && todayOrder.Delivered == 1 && regular.Delivered == 0 && early.Notices == 0,
            "hour watch: and that morning's 08:00, run by the game, brings each of the two once and the regular one not at all");

        // a stuck order put on tomorrow, tomorrow's 08:00 stopped: brought once by the watch; run, brought once by the game
        HwOrder urgent = HwOrderOf("Urgent, stuck", 225);
        urgent.Urgent = true;
        HwWorld stopped = HwWorldAt(226, 16, false, x => x.Imports.Add(urgent));
        HwLoad(stopped);
        HwWatch(stopped);
        Check(urgent.Due == 227 && urgent.Urgent && urgent.Delivered == 0, "hour watch: an urgent order stuck from before, loaded at 16:00, is put on tomorrow, 08:00 on day " + urgent.Due);
        HwTo(stopped, 227, 9, (d, h) => d == 227 && h == HourRules.DeliveryHour ? HwStop.Helper : HwStop.None, 1);
        Check(urgent.Delivered == 1 && urgent.Charged == 1 && stopped.Notices == 1,
            "hour watch: if that 08:00 stops, the watch brings it once the same morning (" + urgent.Delivered + ") and tells the player");
        HwOrder runs = HwOrderOf("Urgent, stuck", 225);
        runs.Urgent = true;
        HwWorld ran = HwWorldAt(226, 16, false, x => x.Imports.Add(runs));
        HwLoad(ran);
        HwWatch(ran);
        HwTo(ran, 227, 9, HwNever, 1);
        Check(runs.Delivered == 1 && runs.Charged == 1 && ran.Acts == 1 && ran.Notices == 0, "hour watch: if that 08:00 runs, the game brings it once and the watch does nothing more");

        // the reporter's second picture: Monday 232 at 17:05
        HwWorld mond = HwStuckSave(232, 17);
        HwLoad(mond);
        HwWatch(mond);
        HwOrder m1 = mond.Wholesale[0], m2 = mond.Wholesale[1], plan = mond.Imports[0], urg = mond.Imports[1];
        Check(m1.Delivered == 1 && m2.Delivered == 1 && m1.Charged == 1 && m2.Charged == 1 && !m1.On && !m2.On,
            "hour watch: the two one-off contracts due on Monday 232, loaded at 17:05, are this morning's and are brought once each, and are off after it as the game leaves a one-off");
        Check(plan.Due == 239 && plan.Delivered == 0 && plan.LastWeek == 100 && urg.Due == 233 && urg.Urgent && urg.Delivered == 0 && urg.LastWeek == 30 && mond.WeekClears == 1 && mond.WeekEntries == 0,
            "hour watch: the regular plan stuck since 225 goes to Monday " + plan.Due + " and the urgent order stuck since 226 to " + urg.Due + ", neither brought, their counts turned once and the importers' week cleared once");
        Check(mond.StuckCount == 2 && mond.Notices == 1 && mond.LastLine.Contains("1 regular on day 239") && mond.LastLine.Contains("1 urgent on day 233"),
            "hour watch: the log line names one regular on day 239 and one urgent on day 233: " + mond.LastLine);
        mond.Hour = 18;
        HwWatch(mond);
        Check(mond.Acts == 1 && plan.LastWeek == 100 && urg.LastWeek == 30, "hour watch: and the next hour's look does nothing more");
        HwTo(mond, 233, 9, HwNever, 1);
        Check(urg.Delivered == 1 && urg.Charged == 1 && plan.Delivered == 0 && mond.Acts == 1, "hour watch: the urgent order is brought once by the game's 08:00 on day 233");
        HwTo(mond, 239, 9, HwNever, 1);
        Check(plan.Delivered == 1 && plan.Charged == 1, "hour watch: and the regular plan on Monday 239");
    }

    // The weeks' counts of an order a Monday never reached, and the limits that hang on them.
    private static void HwLoadedWeekRules()
    {
        // a time skip from Sunday 22:00 to Tuesday 09:00 whose Monday 08:00 stopped: brought on Tuesday as Monday's
        HwOrder metro = HwOrderOf("Metro at its maximum", 225);
        metro.ThisWeek = 100;
        HwOrder jet = HwOrderOf("JetCargo", 225);
        jet.ThisWeek = 100;
        HwWorld skip = HwWorldAt(224, 22, true, w =>
        {
            w.Wholesale.Add(metro);
            w.Imports.Add(jet);
            w.WeekEntries = 3;
        });
        HwWatch(skip);   // the first look of the save, before the skip: nothing is due
        HwTo(skip, 226, 9, HwStoppedAt8, 100000);   // the same stop every morning, as in the report: Tuesday's pass has not put the day on by its own rule
        HwWatch(skip);
        Check(metro.Delivered == 1 && metro.Charged == 1 && metro.Standing == 100 && metro.LastWeek == 200 && metro.ThisWeek == 0 && jet.Delivered == 1 && jet.Charged == 1,
            "hour watch: a time skip from Sunday 22:00 to Tuesday 09:00 whose Monday 08:00 stopped (and Tuesday's): both brought on Tuesday once, as Monday's: the standing amount unchanged (" + metro.Standing + ", not cut to "
            + Math.Min(100, 100 - 200) + "), the counts turned (" + metro.LastWeek + ")");
        Check(skip.WeekClears == 1 && skip.WeekEntries == 0 && skip.Notices == 1 && skip.StuckNotices == 0 && skip.LastLine.Contains("hour 08 of day 225"),
            "hour watch: the importers' week cleared once after the deliveries (" + skip.WeekClears + "), the player told that they came late, the stopped hour named");
        skip.Hour = 10;
        HwWatch(skip);
        Check(metro.Delivered == 1 && jet.Delivered == 1 && skip.WeekClears == 1 && metro.LastWeek == 200, "hour watch: and nothing is done twice in the hours after");

        // the game's own delivery on a Tuesday cuts a contract at its maximum with an unturned count below nothing: what holding the amount prevents
        HwOrder cut = HwOrderOf("Cut", 225);
        cut.ThisWeek = 100;
        var oracle = new HwWorld { Day = 226, Hour = 9 };
        HwDeliver(oracle, cut, false);
        Check(cut.Standing < 0, "hour watch: the game's own delivery on a Tuesday cuts a contract at its weekly maximum with an unturned count to " + cut.Standing + " for every Monday after, which is what holding the amount prevents");

        // an order brought on the Monday itself is not held: the game does not cut there
        var plan225 = new List<DeliveryRecord> { new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 225 } };
        var steps = new List<DeliveryAction>();
        HourRules.Plan(plan225, 225, 17, 0, steps);
        Check(steps.Count == 2 && steps[0].Step == DeliveryStep.Bring && steps[0].Late && !steps[0].Hold && steps[1].Step == DeliveryStep.Turn,
            "hour watch: an order brought on its Monday is late and not held (the game does not cut on a Monday), and its counts are turned after the delivery");
        HourRules.Plan(plan225, 226, 9, 0, steps);
        Check(steps.Count == 2 && steps[0].Step == DeliveryStep.Bring && steps[0].Late && steps[0].Hold && steps[1].Step == DeliveryStep.Turn,
            "hour watch: the same order brought the day after is late and held, and turned");
        var today = new List<DeliveryRecord> { new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 227, Urgent = true } };
        HourRules.Plan(today, 227, 9, 0, steps);
        Check(steps.Count == 1 && steps[0].Step == DeliveryStep.Bring && !steps[0].Late && !steps[0].Hold,
            "hour watch: an urgent order due on a Wednesday and missed that morning is an ordinary delivery: not late, not held, no turn");
        HourRules.Plan(today, 227, 9, 227, steps);
        Check(steps.Count == 1 && steps[0].Step == DeliveryStep.Bring, "hour watch: and one due this morning is brought even in the first look after a load");
        HourRules.Plan(today, 228, 9, 228, steps);
        Check(steps.Count == 1 && steps[0].Step == DeliveryStep.MoveUrgent && !steps[0].Late, "hour watch: the same order a day later, in the first look after a load, is only given a new day");
        HourRules.Plan(plan225, 226, 9, 226, steps);
        Check(steps.Count == 2 && steps[0].Step == DeliveryStep.MoveRegular && steps[0].Late && !steps[0].Hold && steps[1].Step == DeliveryStep.Turn,
            "hour watch: a regular order stuck since a Monday, in the first look after a load: given the Monday, late, turned, nothing held (nothing is brought)");

        // the game's own next regular day against the rules' twin, every hour of five weeks
        bool same = true;
        for (int day = 1; day <= 35; day++)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                same &= HourRules.NextRegularDay(day, hour) == HwGameNextDelivery(day, hour);
            }
        }
        Check(same, "hour watch: the rules' next regular day is the game's own DeliveryHelper.GetNextDeliveryDay on every hour of five weeks (a Monday gives the Monday after, Sunday from 20:00 the one after that)");
        Check(HourRules.LatestMonday(226, 16) == 225 && HourRules.LatestMonday(225, 8) == 225 && HourRules.LatestMonday(225, 7) == 218 && HourRules.LatestMonday(231, 23) == 225
              && HourRules.LatestMonday(232, 8) == 232 && HourRules.LatestMonday(1, 7) == 0 && HourRules.LatestMonday(1, 8) == 1 && HourRules.LatestMonday(0, 12) == 0 && HourRules.LatestMonday(3, 0) == 1,
            "hour watch: the latest Monday whose 08:00 is behind the clock: today from 08:00 on a Monday, the one before until then, none before day 1 at 08:00");
    }

    // A healthy save loaded on every day and hour of a week: nothing is moved, brought, turned, cleared or told.
    private static void HwHealthyLoads()
    {
        int changed = 0, noted = 0, loads = 0;
        string first = string.Empty;
        for (int day = 225; day <= 231; day++)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                HwWorld w = HwWorldAt(218, 0, false, HwHealthySetup);
                HwTo(w, day, hour, HwNever, 1);
                string before = HwState(w);
                HwLoad(w);
                HwWatch(w);
                loads++;
                if (before != HwState(w))
                {
                    changed++;
                    first = first.Length == 0 ? "day " + day + " hour " + hour : first;
                }
                if (w.Acts != 0 || w.Notices != 0 || w.StuckNotices != 0 || w.WeekClears != 0)
                {
                    noted++;
                }
            }
        }
        Check(changed == 0 && noted == 0,
            "hour watch: a healthy save, its game's pass run every morning, loaded on every day and every hour of a week (" + loads + " loads, Monday 225 to Sunday 231): " + changed + " change a figure (" + first + "), " + noted
            + " move, bring, turn, clear or tell anything");
        HwWorld a = HwWorldAt(218, 0, false, HwHealthySetup);
        HwWorld b = HwWorldAt(218, 0, true, HwHealthySetup);
        HwTo(a, 245, 23, HwNever, 1);
        HwTo(b, 245, 23, HwNever, 1);
        Check(HwState(a) == HwState(b) && b.Acts == 0 && b.Notices == 0 && b.StuckNotices == 0 && b.Marks.Total == 0 && HwDelivered(b) == 12,
            "hour watch: four weeks with the game's pass running every morning give the same figures with the watch looking every hour as without it, the watch acting " + b.Acts + " times (" + HwDelivered(b)
            + " deliveries)");
    }

    // A healthy week's orders: a regular contract, a one-off, a regular import plan and an urgent one out for a Wednesday.
    private static void HwHealthySetup(HwWorld w)
    {
        HwOrder regular = HwOrderOf("Metro regular", 218);
        HwOrder oneOff = HwOrderOf("Metro one-off", 225);
        oneOff.Repeat = false;
        HwOrder plan = HwOrderOf("JetCargo", 218);
        HwOrder urgent = HwOrderOf("SeaSide", 227);
        urgent.Urgent = true;
        w.Wholesale.Add(regular);
        w.Wholesale.Add(oneOff);
        w.Imports.Add(plan);
        w.Imports.Add(urgent);
    }

    private static void HwStopsAndSkips()
    {
        // one day only: the game's pass stops on 225 alone and runs on 226 and after
        HwWorld oneDay = HwWorldAt(224, 0, true, HwReportSetup);
        oneDay.Wholesale.Clear();
        oneDay.Wholesale.Add(HwOrderOf("Metro", 225));
        HwTo(oneDay, 233, 12, (d, h) => d == 225 && h == HourRules.DeliveryHour ? HwStop.Helper : HwStop.None, 1);
        Check(oneDay.Imports[0].Delivered == 2 && oneDay.Imports[0].Charged == 2 && oneDay.Wholesale[0].Delivered == 2 && oneDay.Wholesale[0].Charged == 2 && oneDay.Acts == 1,
            "hour watch: a pass that stops on one morning only: the watch brings that morning's deliveries (the urgent order's the day after is run by the game) and the game's own pass brings the next Monday's, "
            + "each regular order delivered and charged twice, never a third time (" + oneDay.Acts + " act)");

        // another mod's handler threw before this mod's: the hour never opened for the mod, the watch finds it and brings the same
        HwWorld before = HwWorldAt(224, 0, true, w => w.Imports.Add(HwOrderOf("JetCargo", 225)));
        HwTo(before, 226, 0, (d, h) => d == 225 && h == HourRules.DeliveryHour ? HwStop.BeforeMod : HwStop.None, 1);
        Check(before.Imports[0].Delivered == 1 && before.LastStopped.Contains("never opened for this mod") && before.LastLine.Contains("hour 08 of day 225"),
            "hour watch: another mod's handler of the hour event threw before this mod's was called: no opening is seen, the missing end of the hour shows it all the same, the plan is brought (" + before.Imports[0].Delivered
            + ") and the line says it never opened for this mod");

        // a time skip: hours 0 to 11 pass in one frame with 08:00 stopped; the watch looks once, after hour 11
        HwWorld skip = HwWorldAt(224, 23, true, w =>
        {
            w.Imports.Add(HwOrderOf("JetCargo", 225));
            w.Wholesale.Add(HwOrderOf("Metro", 225));
        });
        HwWatch(skip);
        HwTo(skip, 225, 11, HwStoppedAt8, 100000);
        HwWatch(skip);
        Check(HwDelivered(skip) == 2 && skip.Acts == 1 && skip.LastLine.Contains("hour 11") && skip.LastLine.Contains("hour 08 of day 225"),
            "hour watch: a skip that runs the hours 00 to 11 in a frame with 08:00 stopped: the one look after it finds the stopped hour among the eleven that closed and brings both (" + HwDelivered(skip)
            + "), at the hour the clock shows (11)");

        // the watch is not run twice for an hour, nor a brought record tried again the same day
        HwWorld hourly = HwWorldAt(224, 23, true, w =>
        {
            w.Imports.Add(HwOrderOf("JetCargo", 225));
            w.Wholesale.Add(HwOrderOf("Metro", 225));
        });
        HwTo(hourly, 225, 23, HwStoppedAt8, 1);
        Check(HwDelivered(hourly) == 2 && hourly.Acts == 1, "hour watch: looked at every hour of the stopped morning's day, the watch brings both once and does nothing at any later hour (" + hourly.Acts + " act)");

        // a Going Public guest: the host's game runs the deliveries and the clock; nothing is done
        HwWorld guest = HwWorldAt(224, 0, true, w =>
        {
            w.Imports.Add(HwOrderOf("JetCargo", 225));
            w.Guest = true;
        });
        HwTo(guest, 227, 0, HwStoppedFor224, 1);
        Check(guest.Imports[0].Delivered == 0 && guest.Imports[0].Due == 225 && guest.Acts == 0, "hour watch: a Going Public guest's lists are not touched");
    }

    private static void HwBadRecords()
    {
        // a null contract first in the list: the game's own pass throws on it every morning; the watch takes it out at its first look and logs its place
        HwWorld holed = HwWorldAt(224, 0, true, w =>
        {
            w.Wholesale.Add(null);
            w.Wholesale.Add(HwOrderOf("Metro 1", 225));
            w.Wholesale.Add(HwOrderOf("Metro 2", 225));
            w.Imports.Add(HwOrderOf("JetCargo", 225));
        });
        HwWatch(holed);
        Check(!holed.Wholesale.Contains(null) && holed.Wholesale.Count == 2 && holed.Acts == 1 && holed.LastLine.Contains("wholesale 0, import plans none"),
            "hour watch: a null contract first in the list is taken out at the first look (the list holds " + holed.Wholesale.Count + ") and its place, 0, is logged");
        HwTo(holed, 233, 12, HwNever, 1);
        Check(holed.Wholesale[0].Delivered == 2 && holed.Wholesale[1].Delivered == 2 && holed.Imports[0].Delivered == 2,
            "hour watch: with it gone the game's own pass brings every record on Monday 225 and Monday 232, each twice in the two weeks, none twice in a morning");
        HwWorld bare = HwWorldAt(224, 0, false, w =>
        {
            w.Wholesale.Add(null);
            w.Wholesale.Add(HwOrderOf("Metro 1", 225));
            w.Imports.Add(HwOrderOf("JetCargo", 225));
        });
        HwTo(bare, 233, 12, HwNever, 1);
        Check(HwDelivered(bare) == 0 && bare.Wholesale.Contains(null), "hour watch: without the watch the null contract stops every later record every morning (" + HwDelivered(bare) + " deliveries in ten days)");

        // a null entry that appears during the session, in a pass with the watch on: the pass stops on it, the watch takes it out and brings the rest
        HwWorld late = HwWorldAt(224, 0, true, w =>
        {
            w.Wholesale.Add(HwOrderOf("Metro 1", 225));
            w.Imports.Add(HwOrderOf("JetCargo", 225));
        });
        HwWatch(late);
        late.Wholesale.Insert(0, null);
        HwTo(late, 225, 12, HwNever, 1);
        Check(!late.Wholesale.Contains(null) && late.Wholesale[0].Delivered == 1 && late.Imports[0].Delivered == 1,
            "hour watch: a null entry that comes during the session stops that morning's pass; the watch takes it out and brings the rest the same morning");

        // a contract that throws part way, ahead of others: the game's pass has moved its day and stranded the rest; the watch brings the rest and never the poison again
        HwWorld poison = HwWorldAt(224, 0, true, w =>
        {
            HwOrder bad = HwOrderOf("Poison", 225);
            bad.Poison = true;
            w.Wholesale.Add(bad);
            w.Wholesale.Add(HwOrderOf("Metro 2", 225));
            w.Imports.Add(HwOrderOf("JetCargo", 225));
        });
        HwTo(poison, 227, 0, HwNever, 1);
        Check(poison.Wholesale[0].Delivered == 0 && poison.Wholesale[0].Charged == 0 && poison.Wholesale[0].Due == 232 && poison.Wholesale[1].Delivered == 1 && poison.Imports[0].Delivered == 1,
            "hour watch: a contract that threw part way ahead of the others (its day already moved) is left, neither delivered nor charged by the watch; the contract after it and the import plan, which the game's loops "
            + "never reached, are brought once each");

        // the watch itself meets a poison one: the pass did not run at all, so it is tried once, counted, its stack kept, and the others still come
        HwWorld hit = HwWorldAt(224, 0, true, w =>
        {
            HwOrder bad = HwOrderOf("Poison", 225);
            bad.Poison = true;
            w.Wholesale.Add(bad);
            w.Wholesale.Add(HwOrderOf("Metro 2", 225));
            w.Imports.Add(HwOrderOf("JetCargo", 225));
        });
        HwTo(hit, 227, 0, HwStoppedAt8, 1);
        Check(hit.Wholesale[0].Due == 232 && hit.Wholesale[0].Delivered == 0 && hit.Wholesale[1].Delivered == 1 && hit.Imports[0].Delivered == 1 && hit.Acts == 1,
            "hour watch: the watch meets the poison contract itself: it moves its day as the game does and throws, nothing is delivered or charged for it, the others come (" + HwDelivered(hit)
            + " deliveries) and the log is written once");
        var steps = new List<DeliveryAction>();
        var run = new DeliveryRun();
        var recs = new List<DeliveryRecord>
        {
            new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 225 }, new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 225 },
            new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 225 }
        };
        HourRules.Plan(recs, 225, 9, 0, steps);
        HourRules.Run(steps, i => true, (i, hold) => i == 1 ? throw new InvalidOperationException("the middle one") : true, (i, urgent) => 0, (i, late) => 0, run);
        Check(run.Tried == 3 && run.Brought == 2 && run.Threw == 1 && run.ThrewAt.Count == 1 && run.ThrewAt[0] == 1 && run.First != null && run.First.Message == "the middle one" && run.Late == 2,
            "hour watch: of three due records the middle one throws: the first and the last are brought (" + run.Brought + " of " + run.Tried + "), the middle one's place and error are kept, nothing stops");
        Check(HourRules.Line(225, 9, "x", run, new DeliveryRun(), 0).Contains("threw: wholesale 1, import plans none"), "hour watch: the log line names the place of a record that threw");

        // another player's records are never touched, hollow or due
        HwWorld theirs = HwWorldAt(224, 0, true, w =>
        {
            HwOrder o = HwOrderOf("Theirs", 225);
            o.Mine = false;
            o.ThisWeek = 30;
            w.Wholesale.Add(o);
        });
        HwTo(theirs, 226, 0, HwStoppedAt8, 1);
        Check(theirs.Wholesale[0].Delivered == 0 && theirs.Wholesale[0].Due == 225 && theirs.Wholesale[0].ThisWeek == 30 && theirs.Acts == 0,
            "hour watch: another player's contract, due and missed, is left as it is: not delivered, its day and its counts kept, nothing written");
        var records = new List<DeliveryRecord> { new DeliveryRecord { Present = true, Sound = false, Mine = false, On = true, Due = 225 } };
        HourRules.Plan(records, 225, 9, 0, steps);
        Check(steps.Count == 0, "hour watch: another player's hollow entry is not taken out of the list either");
        records = new List<DeliveryRecord> { new DeliveryRecord { Present = true, Sound = false, Mine = true, On = true, Due = 225 } };
        HourRules.Plan(records, 226, 9, 0, steps);
        Check(steps.Count == 1 && steps[0].Step == DeliveryStep.Drop, "hour watch: the player's own hollow entry (no importer's address, no goods) is taken out, as the game's own pass would stop on it");
        records = new List<DeliveryRecord>
        {
            new DeliveryRecord { Present = false }, new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 225 }
        };
        HourRules.Plan(records, 225, 9, 0, steps);
        Check(steps.Count >= 2 && steps[0].Step == DeliveryStep.Drop && steps[0].Index == 0 && steps[1].Step == DeliveryStep.Bring && steps[1].Index == 1,
            "hour watch: the plan for a null entry first and a due record second is to take the first out and bring the second, by their places in the list");
    }

    private static void HwMonday()
    {
        // the Monday pass stopped with the watch looking: the brought delivery's counts are turned once with the week's
        HwOrder metro = HwOrderOf("Metro", 225);
        metro.ThisWeek = 30;
        HwOrder jet = HwOrderOf("JetCargo", 225);
        jet.ThisWeek = 30;
        HwWorld w = HwWorldAt(224, 0, true, x =>
        {
            x.Wholesale.Add(metro);
            x.Imports.Add(jet);
            x.WeekEntries = 2;
        });
        HwTo(w, 225, 12, HwStoppedAt8, 1);
        Check(metro.LastWeek == 130 && metro.ThisWeek == 0 && jet.LastWeek == 130 && jet.ThisWeek == 0 && metro.Standing == 100,
            "hour watch: a stopped Monday: the brought delivery's 100 are counted with the week's 30 and the week's count becomes last week's (130), this week's nothing, once, the standing amount unchanged on the Monday");
        Check(w.WeekEntries == 0 && w.WeekClears == 1, "hour watch: the importers' orders of the week, which the game clears at the end of its Monday pass, are cleared at that Monday's look after the delivery");

        // the same Monday healthy: the game turned them; the watch changes nothing
        HwWorld healthy = HwWorldAt(224, 0, true, x =>
        {
            HwOrder m = HwOrderOf("Metro", 225);
            m.ThisWeek = 30;
            x.Wholesale.Add(m);
        });
        HwTo(healthy, 225, 12, HwNever, 1);
        Check(healthy.Wholesale[0].LastWeek == 130 && healthy.Wholesale[0].ThisWeek == 0 && healthy.Acts == 0 && healthy.WeekClears == 0,
            "hour watch: a Monday that ran: the counts are the game's own and the same, the watch touches nothing, writes nothing and clears nothing (" + healthy.Acts + " acts)");

        // a record the stopped pass had turned before it stopped is not turned again: the half-done pass
        var wk = new HwWorld { Watch = true, Day = 225, Hour = 9 };
        HwOrder done = HwOrderOf("Turned already", 232);
        done.LastWeek = 50;
        done.ThisWeek = 0;
        HwOrder behind = HwOrderOf("Behind", 225);
        behind.ThisWeek = 30;
        wk.Wholesale.Add(done);
        wk.Wholesale.Add(behind);
        wk.Marks.Close(HourRules.Abs(225, 7));
        HwWatch(wk);
        Check(done.LastWeek == 50 && done.ThisWeek == 0 && behind.LastWeek == 130 && behind.ThisWeek == 0 && behind.Delivered == 1,
            "hour watch: of two contracts on a stopped Monday, the one the pass had turned keeps last week's 50 and the one it had not is brought and turned (130): a week's counts are turned over exactly once");
        HwWatch(wk);
        wk.Hour = 10;
        HwWatch(wk);
        Check(done.LastWeek == 50 && behind.LastWeek == 130 && behind.Delivered == 1, "hour watch: and looked at again at the next hours of that Monday, neither is turned or delivered again");

        // a Tuesday's counts (an urgent delivery of the day) are never turned by the watch
        var tue = new HwWorld { Watch = true, Day = 226, Hour = 9 };
        HwOrder urgent = HwOrderOf("Urgent", 232);
        urgent.ThisWeek = 10;
        tue.Wholesale.Add(urgent);
        HwWatch(tue);
        Check(urgent.ThisWeek == 10 && urgent.LastWeek == 0, "hour watch: on any day but a Monday the week's counts of an order that is not missed are left alone");
    }

    // A regular order that comes on another day than its Monday through no choice of the player's: the mod's late lorry (BusinessGame.Delay) puts a Monday's
    // order on the Tuesday. The game then treats it as an urgent one and cuts its standing amount to what is left of the week, for every Monday after.
    private static void HwOtherDay()
    {
        HwOrder Lorry(bool watch, Func<int, int, HwStop> stops, Action<HwWorld> more, out HwWorld w)
        {
            w = HwWorldAt(224, 20, watch, x =>
            {
                HwOrder late = HwOrderOf("Metro", 225);
                late.Due += 1;   // BusinessGame.Delay on the evening before
                x.Wholesale.Add(late);
                more?.Invoke(x);
            });
            HwTo(w, 226, 12, stops, 1);
            return w.Wholesale[0];
        }

        HwOrder plain = Lorry(false, (d, h) => HwStop.None, null, out HwWorld without);
        bool cut = plain.Delivered == 1 && plain.LastAmount == 100 && plain.Standing == 0;
        HwTo(without, 232, 12, (d, h) => HwStop.None, 1);
        Check(cut && plain.Delivered == 2 && plain.LastAmount == 0,
            "hour watch: the fault reproduced: a Monday's order at the weekly most that the mod's late lorry brings on the Tuesday loses its standing amount in the game's own delivery, and the Monday after brings "
            + plain.LastAmount + " of 100");

        HwOrder kept = Lorry(true, (d, h) => HwStop.None, null, out HwWorld with);
        bool held = kept.Delivered == 1 && kept.Charged == 1 && kept.LastAmount == 100 && kept.Standing == 100 && kept.ThisWeek == 0 && kept.LastWeek == 100 && kept.Due == 232;
        int acts = with.Acts;
        HwTo(with, 232, 12, (d, h) => HwStop.None, 1);
        Check(held && acts == 0 && with.Acts == 0 && with.Notices == 0 && kept.Delivered == 2 && kept.LastAmount == 100 && kept.Standing == 100,
            "hour watch: with the watch the same order comes on the Tuesday, once, keeps its standing amount of " + kept.Standing + ", counts to the week before, and the Monday after brings " + kept.LastAmount
            + "; no notice and no line of a stopped hour, for none stopped");

        HwOrder stopped = Lorry(true, (d, h) => d == 226 && h == 8 ? HwStop.Helper : HwStop.None, null, out HwWorld halted);
        Check(stopped.Delivered == 1 && stopped.Charged == 1 && stopped.Standing == 100 && stopped.ThisWeek == 0 && stopped.LastWeek == 100 && halted.Notices == 1 && halted.Held.Count == 0,
            "hour watch: when that Tuesday's hour stops before its deliveries the watch brings the order the same morning and its standing amount is kept too (" + stopped.Standing + ")");

        HwOrder before = Lorry(true, (d, h) => HwStop.None, x =>
        {
            HwOrder poison = HwOrderOf("poison", 225);
            poison.Due = 226;
            poison.Poison = true;
            x.Wholesale.Add(poison);
        }, out HwWorld broken);
        Check(before.Delivered == 1 && before.Standing == 100 && before.ThisWeek == 0 && broken.Held.Count == 0,
            "hour watch: when a later record stops the pass after the order has come, its amount is put back at the next look between frames (" + before.Standing + ")");

        HwOrder urgent = Lorry(true, (d, h) => HwStop.None, x => x.Wholesale[0].Urgent = true, out _);
        HwOrder theirs = Lorry(true, (d, h) => HwStop.None, x => x.Wholesale[0].Mine = false, out _);
        Check(urgent.Delivered == 1 && urgent.Standing == 0 && urgent.ThisWeek == 100 && theirs.Standing == 0 && theirs.ThisWeek == 100,
            "hour watch: an urgent order, the player's own choice of the day, keeps the game's weekly rule, and another player's order is not touched");

        bool rules = HourRules.OtherDay(226, 8) && !HourRules.OtherDay(225, 8) && !HourRules.OtherDay(226, 7) && !HourRules.OtherDay(226, 9)
            && !HourRules.AsMonday(80, 20, 80, 20, 5, out int a0, out int w0, out int l0) && a0 == 80 && w0 == 20 && l0 == 5
            && HourRules.AsMonday(80, 20, 0, 100, 5, out int a1, out int w1, out int l1) && a1 == 80 && w1 == 20 && l1 == 85
            && HourRules.AsMonday(80, 0, 120, 30, 0, out int a2, out int w2, out int l2) && a2 == 120 && w2 == 0 && l2 == 30;
        Check(rules, "hour watch: the rule: only the 08:00 of a day that is no Monday; nothing written when nothing came; a cut amount put back, one raised meanwhile left as raised, what came moved from this week's count to last week's");

        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(LocalesFolder(), "..", "..", "..", ".."));
        string scripts = System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts");
        string watch = File.ReadAllText(System.IO.Path.Combine(scripts, "Core", "HourWatch.cs"));
        string game = File.ReadAllText(System.IO.Path.Combine(scripts, "Core", "HourWatchGame.cs"));
        string business = File.ReadAllText(System.IO.Path.Combine(scripts, "Business", "BusinessGame.cs"));
        int opens = watch.IndexOf("private void OnHour()", StringComparison.Ordinal);
        int keeps = watch.IndexOf("Amounts(save);", opens, StringComparison.Ordinal);
        int prices = watch.IndexOf("PricePlans(save);", opens, StringComparison.Ordinal);
        int closes = watch.IndexOf("_look.Marks.Close(", StringComparison.Ordinal);
        int looks = watch.IndexOf("private void Look()", StringComparison.Ordinal);
        Check(opens > 0 && keeps > opens && prices > keeps && watch.IndexOf("Amounts(null);", closes, StringComparison.Ordinal) > closes
              && watch.IndexOf("Amounts(null);", looks, StringComparison.Ordinal) is int put && put > looks && put < watch.IndexOf("_look.Arrive(day, hour,", looks, StringComparison.Ordinal)
              && game.Contains("c.enabled && !c.isUrgentOrder && c.nextDeliveryDay == day && Mine(save, c.businessAddress)") && game.Contains("if (!HourRules.OtherDay(day, hour))")
              && game.Contains("if (!hold && !c.isUrgentOrder && !HourRules.IsMonday(_day))") && business.Contains("contract.nextDeliveryDay += 1;"),
            "hour watch: the amounts are kept in the hour event before anything else of the hour, put back at its end and at every look between frames, only for the player's regular orders due that day; the late lorry still only moves the day");
    }

    private static void HwRulesEdges()
    {
        Check(HourRules.Missed(true, 225, 226, 0) && HourRules.Missed(true, 226, 226, 8) && HourRules.Missed(true, 226, 226, 23) && !HourRules.Missed(true, 226, 226, 7)
              && !HourRules.Missed(true, 227, 226, 12) && !HourRules.Missed(false, 225, 226, 9) && !HourRules.Missed(true, 0, 226, 9) && !HourRules.Missed(true, -3, 226, 9),
            "hour watch: an order is missed when it is on and its day is past, or it is today and 08:00 is behind the clock; never when it is off, due later, due today before 08:00, or has no day");
        Check(HourRules.IsMonday(1) && HourRules.IsMonday(225) && HourRules.IsMonday(232) && !HourRules.IsMonday(226) && !HourRules.IsMonday(231) && !HourRules.IsMonday(0) && !HourRules.IsMonday(-6),
            "hour watch: day 1 is a Monday and every seventh after it (225, 232), as TimeHelper.GetDayOfWeek counts; no day below 1 is one");
        Check(HourRules.WeekDue(225, 8) && HourRules.WeekDue(225, 23) && !HourRules.WeekDue(225, 7) && !HourRules.WeekDue(226, 9), "hour watch: the week's counts are due from 08:00 on a Monday only");
        Check(HourRules.NextDeliveryDay(226, 7) == 226 && HourRules.NextDeliveryDay(226, 8) == 227 && HourRules.NextDeliveryDay(226, 0) == 226 && HourRules.NextDeliveryDay(226, 23) == 227,
            "hour watch: the next delivery hour's day is today before 08:00 and tomorrow from then on");
        int last;
        Check(!HourRules.Turned(0, 5, false, out last) && last == 5 && HourRules.Turned(7, 5, false, out last) && last == 7 && HourRules.Turned(-2, 5, false, out last) && last == -2
              && HourRules.Turned(0, 5, true, out last) && last == 0 && !HourRules.Turned(0, 0, true, out last) && last == 0 && HourRules.Turned(7, 5, true, out last) && last == 7,
            "hour watch: a count is turned only when it is not nothing, and then last week's is this week's; a line of an order its Monday never reached is turned whatever its counts, a stale last week's with it");
        Check(HourRules.ClearWeek(225, 9, 3, false) && !HourRules.ClearWeek(225, 9, 0, false) && !HourRules.ClearWeek(226, 9, 3, false) && !HourRules.ClearWeek(225, 7, 3, false)
              && HourRules.ClearWeek(226, 9, 3, true) && !HourRules.ClearWeek(226, 9, 0, true),
            "hour watch: the importers' week is cleared after a Monday's delivery hour, or on any day after a late import plan was dealt with, and only when it holds something");
        Check(HourRules.Tell(-1, 225, 2) && !HourRules.Tell(225, 225, 2) && HourRules.Tell(225, 226, 1) && !HourRules.Tell(-1, 225, 0), "hour watch: the player is told once a day and only when something was brought");
        Check(HourRules.Abs(225, 8) == 5408 && HourRules.Abs(0, 0) == 0 && HourRules.Abs(1, 0) == 24, "hour watch: an hour's place on the clock's line is its day times 24 and its hour");
        var steps = new List<DeliveryAction> { new DeliveryAction() };
        HourRules.Plan(new List<DeliveryRecord>(), 225, 9, 0, steps);
        Check(steps.Count == 0, "hour watch: nothing to look at is nothing to do");
        // an order of the player's that is not missed is never moved, at a load or not
        var healthy = new List<DeliveryRecord>
        {
            new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 232 }, new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 226 },
            new DeliveryRecord { Present = true, Sound = true, Mine = true, On = false, Due = 220 }
        };
        HourRules.Plan(healthy, 226, 7, 226, steps);
        Check(steps.Count == 0, "hour watch: a healthy list at 07:00 (one due later, one due today before 08:00, one switched off) is no step at all, in the first look after a load too");
    }

    private static void HwMarks()
    {
        var marks = new HourMarks();
        marks.Close(100);
        marks.Close(101);
        marks.Close(102);
        Check(marks.Total == 0 && marks.Any, "hour marks: hours that close one after another stop none (" + marks.Total + ") and show the clock has run");
        marks.Open(103);
        marks.Close(105);   // 103 opened and 104 never did, neither closed
        Check(marks.Total == 2 && marks.Count == 2 && marks.StoppedAt(0) == 103 && marks.StoppedOpened(0) && marks.StoppedAt(1) == 104 && !marks.StoppedOpened(1),
            "hour marks: a gap in the closes is a stopped hour (103 and 104), and one the mod's handler never saw open (104) says so");
        marks.Clear();
        marks.Open(106);
        marks.Look(106);   // 106 opened and its pass stopped: the look between frames finds it
        Check(marks.Total == 1 && marks.StoppedAt(0) == 106 && marks.StoppedOpened(0), "hour marks: a look between frames finds the hour the clock shows if it did not close, and that it opened");
        marks.Look(106);
        Check(marks.Total == 1, "hour marks: a hour found is counted once (looked at again, then closed by the next hour: no second count)");
        marks.Close(107);
        Check(marks.Total == 1, "hour marks: the hour after a stopped one closing counts nothing more");
        marks.Clear();
        marks.Close(108);
        marks.Look(108);
        Check(marks.Total == 0, "hour marks: after a look at the clock's own hour, which has closed, with nothing stopped there is nothing to find");
        var skip = new HourMarks();
        skip.Close(0);
        for (int h = 1; h <= 12; h++)
        {
            if (h != 8)
            {
                skip.Open(h);
                skip.Close(h);
            }
        }
        skip.Look(12);
        Check(skip.Total == 1 && skip.StoppedAt(0) == 8 && skip.StoppedDeliveryHour(), "hour marks: a skip that runs twelve hours in one frame shows the one that never closed, and that it was the delivery hour");
        var fresh = new HourMarks();
        Check(!fresh.Any, "hour marks: a save just loaded has seen no hour");
        fresh.Open(40);
        Check(fresh.Any, "hour marks: one opening is an hour seen");
        fresh.Reset();
        Check(!fresh.Any, "hour marks: and a new load forgets it");
        skip.Reset();
        skip.Look(500);
        skip.Close(50);
        Check(skip.Total == 0, "hour marks: a new save judges nothing before its first hour closes; a clock that went back is a new start, not a stopped hour");
        skip.Close(50 + 24 * 500);
        Check(skip.Total == 0, "hour marks: a clock that jumps more than a year is another clock, not four hundred stopped hours");
        var ring = new HourMarks();
        ring.Open(10);
        ring.Open(10 + 256);
        Check(!ring.Opened(10) && ring.Opened(10 + 256) && !ring.Opened(-1), "hour marks: an opening is remembered for 256 hours, then the place is the newer hour's");
        var many = new HourMarks();
        many.Close(0);
        many.Close(30);
        Check(many.Total == 29 && many.Count == 8 && many.StoppedAt(0) == 1 && many.StoppedAt(7) == 8, "hour marks: of twenty-nine stopped hours the first eight are kept by place and all are counted");
        Check(HourRules.Stopped(new HourMarks()).Contains("orders' days alone") && HourRules.Stopped(many).Contains("and 28 more"),
            "hour marks: the line says it was found from the orders' days alone when no hour was seen to stop, and how many more when several were");
    }

    // What a review of the watch found: the load's own day decides what was stuck (not the hours that pass before the first look), a late repeating order
    // keeps the Monday the game's 08:00 pass would have set, the importers' week is cleared between the late plans and the rest, a late order's counts are
    // turned whatever they are, and the watch's own book-keeping, which the checks run as the watch does.
    private static void HwReviewed()
    {
        // an hour opens in the seconds between the load and the first look (the game's clock runs on while the mod waits for the world): still stuck from before
        HwOrder regular = HwOrderOf("Regular, stuck", 225);
        HwOrder urgentOld = HwOrderOf("Urgent, stuck", 225);
        urgentOld.Urgent = true;
        HwOrder urgentToday = HwOrderOf("Urgent, today", 226);
        urgentToday.Urgent = true;
        HwWorld window = HwWorldAt(226, 16, false, x =>
        {
            x.Wholesale.Add(regular);
            x.Imports.Add(urgentOld);
            x.Imports.Add(urgentToday);
        });
        HwLoad(window);
        HwTo(window, 226, 18, HwNever, 100000);   // two game hours pass, and close, before the first look is made
        bool seen = window.Marks.Any;
        HwWatch(window);
        Check(seen && regular.Delivered == 0 && regular.Charged == 0 && regular.Due == 232 && urgentOld.Delivered == 0 && urgentOld.Charged == 0 && urgentOld.Due == 227 && urgentToday.Delivered == 1
              && urgentToday.Charged == 1 && window.StuckNotices == 1 && window.StuckCount == 2,
            "hour watch: two game hours that pass between a load and the first look do not turn what was stuck before the load into a missed order: the regular one (" + regular.Due + ") and the urgent one ("
            + urgentOld.Due + ") get a new day, nothing of them is brought or charged, and the one due on the load's own day is brought (" + urgentToday.Delivered + ")");
        // the same with the clock moved on past midnight in that time and the next 08:00 stopped: what was due on the load's day is brought, what was due before it is only given its new day
        HwOrder dueOnLoad = HwOrderOf("Due on the load's day", 226);
        HwOrder dueBefore = HwOrderOf("Due before", 225);
        HwWorld overnight = HwWorldAt(226, 20, false, x =>
        {
            x.Wholesale.Add(dueOnLoad);
            x.Wholesale.Add(dueBefore);
        });
        HwLoad(overnight);
        HwTo(overnight, 227, 9, HwStoppedAt8, 100000);
        HwWatch(overnight);
        Check(dueBefore.Delivered == 0 && dueBefore.Due == 232 && dueOnLoad.Delivered == 1 && dueOnLoad.Charged == 1 && dueOnLoad.Due == 232,
            "hour watch: with a night passing between a load and the first look, an order due on the load's day is brought (" + dueOnLoad.Delivered + ") and one due before it is only given its new day ("
            + dueBefore.Due + ", " + dueBefore.Delivered + " delivered)");

        // the first look of a save when nothing is stuck is a look like the rest: a Going Public guest, the hour looked at once
        var look = new HourLook();
        look.Begin(226);
        Check(look.LoadDay == 226 && look.Arrive(226, 16, true) && !look.Arrive(226, 16, true) && look.Arrive(226, 17, true) && !look.Arrive(226, 18, false) && look.Arrive(226, 18, true),
            "hour watch: the watch's own book-keeping looks at an hour once, only when the world is up, and keeps the day the save was loaded on");

        // a repeating order brought late in the order lock keeps the Monday the game's 08:00 pass would have set
        HwOrder weekly = HwOrderOf("Weekly, stopped on Sunday", 231);
        HwWorld sunday = HwWorldAt(230, 0, true, x => x.Wholesale.Add(weekly));
        HwTo(sunday, 232, 6, (d, h) => d == 231 && h == HourRules.DeliveryHour ? HwStop.Helper : HwStop.None, 100000);   // the first look is Monday 06:00, the order lock
        HwWatch(sunday);
        Check(weekly.Delivered == 1 && weekly.Charged == 1 && weekly.Due == 232,
            "hour watch: a repeating order whose Sunday 08:00 stopped, brought at Monday 06:00 in the order lock, is put on Monday " + weekly.Due + " as the game's Sunday pass would have, not a week on (" + HwGameNextDelivery(232, 6) + ")");
        HwTo(sunday, 232, 9, HwNever, 1);
        Check(weekly.Delivered == 2 && weekly.Charged == 2, "hour watch: and the game's own 08:00 on Monday delivers it that morning (" + weekly.Delivered + " deliveries)");
        HwOrder evening = HwOrderOf("Weekly, loaded on Sunday evening", 231);
        HwWorld sundayLoad = HwWorldAt(231, 21, false, x => x.Wholesale.Add(evening));
        HwLoad(sundayLoad);
        HwWatch(sundayLoad);
        Check(evening.Delivered == 1 && evening.Due == 232, "hour watch: a repeating order due on Sunday, loaded at 21:00 with 08:00 behind the clock, is brought and put on Monday (" + evening.Due + ")");
        Check(HourRules.RegularDayAfter(231, 232, 6, 239) == 232 && HourRules.RegularDayAfter(231, 231, 21, 239) == 232 && HourRules.RegularDayAfter(226, 226, 9, 232) == 232
              && HourRules.RegularDayAfter(225, 225, 17, 232) == 232 && HourRules.RegularDayAfter(225, 233, 9, 239) == 239 && HourRules.RegularDayAfter(225, 232, 7, 239) == 232,
            "hour watch: the next regular day of an order brought late is the game's 08:00 day for its own day, or the game's own next regular day when that has already gone");
        bool lockKept = true;
        for (int due = 1; due <= 35; due++)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                lockKept &= HourRules.RegularDayAfter(due, due, hour, HwGameNextDelivery(due, hour)) == HwGameNextDelivery(due, 8) || hour < HourRules.DeliveryHour;
            }
        }
        Check(lockKept, "hour watch: an order brought on its own day, 08:00 behind the clock, gets the game's own 08:00 day at every hour of five weeks, the order lock never moving it");

        // the importers' week is cleared between the late plans and the rest, as the game's Monday pass clears it before the Tuesday's
        HwOrder late = HwOrderOf("Plan stuck since Monday", 225);
        HwOrder tuesday = HwOrderOf("Urgent plan due on Tuesday", 226);
        tuesday.Urgent = true;
        HwWorld week = HwWorldAt(226, 12, false, x =>
        {
            x.Imports.Add(late);
            x.Imports.Add(tuesday);
            x.ImportMax = 100;
            x.WeekUsed = 80;
            x.WeekEntries = 1;
        });
        HwLoad(week);
        HwWatch(week);
        Check(tuesday.LastAmount == 100 && tuesday.Delivered == 1 && week.WeekUsed == 100 && week.WeekEntries == 1 && week.WeekClears == 1 && late.Due == 232 && late.Delivered == 0,
            "hour watch: a plan stuck since Monday, only moved on a load, makes the importers' week clear before the Tuesday plan is delivered: it gets its whole " + tuesday.LastAmount
            + " (not the 20 that last week's 80 would have left), and its own " + week.WeekUsed + " is not wiped by the clear after it");
        HwOrder lateBrought = HwOrderOf("Plan missed on Monday", 225);
        HwOrder tuesdayBrought = HwOrderOf("Urgent plan due on Tuesday", 226);
        tuesdayBrought.Urgent = true;
        HwWorld watched = HwWorldAt(224, 0, true, x =>
        {
            x.Imports.Add(lateBrought);
            x.Imports.Add(tuesdayBrought);
            x.ImportMax = 100;
            x.WeekUsed = 80;
            x.WeekEntries = 1;
        });
        HwTo(watched, 226, 12, HwStoppedAt8, 100000);
        HwWatch(watched);
        Check(lateBrought.LastAmount == 20 && tuesdayBrought.LastAmount == 100 && watched.WeekUsed == 100 && watched.WeekEntries == 1 && watched.WeekClears == 1 && lateBrought.Due == 232,
            "hour watch: a plan missed on Monday and brought on Tuesday is delivered against the week it belonged to (" + lateBrought.LastAmount + " of the 20 left), the week is cleared, and the Tuesday plan after it gets its "
            + tuesdayBrought.LastAmount + " and keeps it in the week (" + watched.WeekUsed + ")");

        // a stale last week's count goes with the turn of an order its Monday never reached
        HwOrder stale = HwOrderOf("Stuck, nothing ordered since", 225);
        stale.LastWeek = 100;
        HwWorld staleWorld = HwWorldAt(226, 12, false, x => x.Wholesale.Add(stale));
        HwLoad(staleWorld);
        HwWatch(staleWorld);
        Check(stale.LastWeek == 0 && stale.ThisWeek == 0 && stale.Due == 232,
            "hour watch: an order its Monday never reached and whose week had no order has last week's 100 turned to nothing, as the game's unconditional turn would (" + stale.LastWeek + ")");
        HwOrder reached = HwOrderOf("Turned by its Monday", 232);
        reached.LastWeek = 100;
        HwWorld reachedWorld = HwWorldAt(226, 12, false, x => x.Wholesale.Add(reached));
        HwLoad(reachedWorld);
        HwWatch(reachedWorld);
        Check(reached.LastWeek == 100, "hour watch: an order that is not stuck keeps last week's count, which its Monday's pass left");

        // the postponed deliveries and the places of the entries taken out
        var records = new List<DeliveryRecord>
        {
            new DeliveryRecord { Present = false },
            new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 226 },
            new DeliveryRecord { Present = false },
            new DeliveryRecord { Present = true, Sound = true, Mine = true, On = true, Due = 225 }
        };
        var steps = new List<DeliveryAction>();
        var later = new List<DeliveryAction>();
        HourRules.Plan(records, 226, 9, 0, steps);
        HourRules.Postpone(steps, later);
        var run = new DeliveryRun();
        Func<int, bool> drop = i => true;
        Func<int, bool, bool> bring = (i, hold) => true;
        Func<int, bool, int> none = (i, flag) => 0;
        HourRules.Run(steps, drop, bring, none, none, run);
        HourRules.Run(later, drop, bring, none, none, run);
        Check(later.Count == 1 && later[0].Index == 1 && run.Dropped == 2 && run.DroppedAt.Count == 2 && run.DroppedAt[0] == 0 && run.DroppedAt[1] == 2 && run.Brought == 2 && run.Late == 1,
            "hour watch: the delivery of an order that is not late is kept for after the week's clear, the places of the entries taken out are named in order, and each delivery is made once (" + run.Brought + ")");

        // the log line of a fault in the step after the plans is not the line of a plan
        var after = new DeliveryRun { After = new InvalidOperationException("the notice") };
        after.Clear();
        Check(after.After == null && !new DeliveryRun { After = new Exception() }.Acted, "hour watch: a fault of the step after the plans is a run's own and is cleared with it, and is no record that threw");

        // whose a record is
        Check(HourRules.Owned(false, false, false) && HourRules.Owned(false, true, false) && HourRules.Owned(true, true, false) && !HourRules.Owned(true, true, true) && !HourRules.Owned(true, false, false),
            "hour watch: outside a session every record is the player's without looking for it, in a session one the save holds and another player does not own");

        // the log writes a stopped hour once a day, and the player is told once a day
        var book = new HourLook();
        book.Begin(226);
        book.Marks.Close(HourRules.Abs(226, 9));
        book.Marks.Close(HourRules.Abs(226, 11));
        bool first = book.ToLog(226, false, false);
        bool again = book.ToLog(226, false, false);
        book.Marks.Clear();
        book.Marks.Close(HourRules.Abs(226, 14));
        bool laterThatDay = book.ToLog(226, false, false);
        book.Marks.Clear();
        book.Marks.Close(HourRules.Abs(227, 5));
        book.Marks.Close(HourRules.Abs(227, 7));
        bool nextDay = book.ToLog(227, false, false);
        Check(first && !again && !laterThatDay && nextDay && book.ToLog(227, true, false) && !new HourLook().ToLog(226, false, false),
            "hour watch: a stopped hour with nothing to bring is written down once a day and not every hour, and a look that acted is always written");
        var night = new HourLook();
        night.Begin(226);
        night.Marks.Close(HourRules.Abs(226, 23));
        night.Marks.Close(HourRules.Abs(227, 1));
        Check(!night.ToLog(227, false, false) && night.ToLog(227, false, true), "hour watch: the night's first hour alone is left to the day roll's own line, unless the developer's lines are on");
        var told = new HourLook();
        told.Begin(226);
        Check(told.TellLate(226, 2) && !told.TellLate(226, 3) && !told.TellLate(227, 0) && told.TellLate(227, 1) && !told.TellLate(227, 1),
            "hour watch: the player is told of late deliveries once a day, and only when some were brought");

        // the plain words of the logs
        string line = HourRules.PricingLine(227, 14, "Uptown", "5 High Street", "none found");
        Check(!line.Contains("morning") && line.Contains("hour 14") && line.Contains("08:00") && line.Contains("its update"), "hour watch: a pricing plan's line does not call an update at 14:00 a morning one");
    }

    private static void HwSources()
    {
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(LocalesFolder(), "..", "..", "..", ".."));
        string core = System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts", "Core");
        string watch = File.ReadAllText(System.IO.Path.Combine(core, "HourWatch.cs"));
        string game = File.ReadAllText(System.IO.Path.Combine(core, "HourWatchGame.cs"));
        string rules = File.ReadAllText(System.IO.Path.Combine(core, "HourRules.cs"));
        string start = File.ReadAllText(System.IO.Path.Combine(core, "RealLifeOverhaulMod.cs"));
        string contract = File.ReadAllText(System.IO.Path.Combine(core, "GameContract.cs"));
        Check(watch.Contains("EventHold.Keep(ref GlobalEvents.onNewHour, _onHour, ref _hourSeen)") && watch.Contains("EventHold.Keep(ref GameEvent.onGameEventTriggered, _onGameEvent, ref _gameEventSeen)")
              && watch.Contains("Guard.Wrap(FrameGuard, OnHour)") && watch.Contains("Guard.Wrap<string>(FrameGuard, OnGameEvent)") && watch.Contains("Guard.Routine(Tick())")
              && watch.Contains("\"ba:gameevent_newhour\"") && watch.Contains("_look.Marks.Open(") && watch.Contains("_look.Marks.Close(") && rules.Contains("Marks.Look(abs)"),
            "hour watch: the watch puts a guarded handler on the hour event (opens the hour) and on the game's events (the end of the hour), kept on them each second, and looks at the hours between frames");
        Check(watch.Contains("GoingPublic.IsGuest") && watch.Contains("HourWatchGame.Ready") && watch.Contains("HourWatchGame.Mend(save, day, hour, _look.LoadDay, _wholesale, _imports, out int weekCleared)")
              && watch.Contains("_look.Begin(save.Day)") && watch.Contains("_look.Arrive(day, hour,") && !watch.Contains("_marks.Any") && !watch.Contains("fromBefore") && watch.Contains("_look.TellLate(day, brought)")
              && watch.Contains("_look.ToLog(day, acted, Meta.Dev.Verbose)") && watch.Contains("reallife_hourwatch_note_late")
              && watch.Contains("reallife_hourwatch_note_stuck") && watch.Contains("Logger?.Error(run.First)"),
            "hour watch: a Going Public guest does nothing, the lists are looked at once an hour once the game's world is up, an order stuck before the day the save was loaded on is told apart, the player is told once a day of "
            + "late deliveries and once a load of stuck orders, and the stack of a record that threw is written");
        int wholesale = game.IndexOf("private static bool BringContractAt", StringComparison.Ordinal);
        int moved = game.IndexOf("c.nextDeliveryDay = NextDayAfter(c.nextDeliveryDay);", wholesale, StringComparison.Ordinal);
        int delivered = game.IndexOf("Deliver(c)", wholesale, StringComparison.Ordinal);
        int imports = game.IndexOf("private static bool BringPlanAt", StringComparison.Ordinal);
        int due = game.IndexOf("p.nextDeliveryDay = _day;", imports, StringComparison.Ordinal);
        int does = game.IndexOf("p.DoDeliveries()", imports, StringComparison.Ordinal);
        Check(wholesale > 0 && moved > wholesale && delivered > moved && game.Contains("c.enabled = c.repeatingOrder;") && game.Contains("c.isUrgentOrder = false;") && game.Contains("c.HasItemsToDeliver()")
              && imports > 0 && due > imports && does > due,
            "hour watch: a wholesale contract is moved on, switched off if it was a one-off, and only then delivered by the game's own call, as the game's loop does; a plan is made due today and done by its own DoDeliveries");
        Check(game.Contains("StandingOf(c)") && game.Contains("PutBack(c, standing)") && game.Contains("finally") && game.Contains("lines[k].amount = standing[k];"),
            "hour watch: a late contract brought after its Monday's own day has each line's standing amount kept and put back, also when the delivery throws");
        Check(game.Contains("DeliveryHelper.GetNextDeliveryDay()") && game.Contains("HourRules.NextDeliveryDay(_day, _hour)") && game.Contains("Contracts[i].nextDeliveryDay = day;") && game.Contains("Plans[i].nextDeliveryDay = day;")
              && game.Contains("Urgent = c != null && c.isUrgentOrder") && game.Contains("Urgent = p != null && p.isUrgentOrder"),
            "hour watch: a stuck order is given only a new day: an urgent one the next delivery hour's, a regular one the game's own DeliveryHelper.GetNextDeliveryDay, nothing else of it changed");
        Check(game.Contains("HourRules.Turned(line.amountOrderedThisWeek, line.amountOrderedLastWeek, unreached, out int last)") && game.Contains("HourRules.Turned(product.amountOrderedThisWeek, product.amountOrderedLastWeek, unreached, out int last)")
              && game.Contains("HourRules.ClearWeek(day, hour, week.Count, imports.Late > 0)") && game.Contains("week.Clear();"),
            "hour watch: the week's counts of contracts and of plans are turned only by the rule, and the importers' week is cleared by it, a late plan's included");
        int firstRun = game.IndexOf("HourRules.Run(Steps, DropPlan, BringPlan, MovePlan, TurnPlan, imports);", StringComparison.Ordinal);
        int clearing = game.IndexOf("week.Clear();", firstRun, StringComparison.Ordinal);
        int secondRun = game.IndexOf("HourRules.Run(Later, DropPlan, BringPlan, MovePlan, TurnPlan, imports);", clearing, StringComparison.Ordinal);
        int notice = game.IndexOf("AfterImports(imports);", secondRun, StringComparison.Ordinal);
        Check(firstRun > 0 && game.IndexOf("HourRules.Postpone(Steps, Later);", StringComparison.Ordinal) is int post && post > 0 && post < firstRun && clearing > firstRun && secondRun > clearing && notice > secondRun,
            "hour watch: the import plans are done in the game's order for a Monday that never ran: the late ones first, then the importers' week cleared, then the plans of later days, then the arrival notice");
        Check(game.Contains("HourRules.RegularDayAfter(due, _day, _hour, DeliveryHelper.GetNextDeliveryDay())") && game.Contains("int next = NextDayAfter(p.nextDeliveryDay);") && game.Contains("p.nextDeliveryDay = next;")
              && watch.Contains("Logger?.Error(run.After)") && watch.Contains("HourWatchGame.Forget();") && watch.Contains("_pricing.Clear();") && game.Contains("PlanToldDay.Clear();") && game.Contains("Tried.Clear();")
              && game.Contains("imports.After ??= e;") && game.Contains("HourRules.Owned(true, reg != null, reg != null && GoingPublic.Foreign(reg))") && game.Contains("if (!GoingPublic.InSession)"),
            "hour watch: a brought order's next day is the one the game's 08:00 pass would have set, a fault of the step after the plans is kept apart from the plans', and no record's owner is looked for by a scan outside a session");
        Check(game.Contains("GoingPublic.Foreign(reg)") && game.Contains("GoingPublic.InSession") && game.Contains("Mine(save, c.businessAddress)") && game.Contains("Mine(save, p.headquartersAddress)")
              && game.Contains("ReferenceEquals(all[i], Contracts[i])") && game.Contains("ReferenceEquals(all[i], Plans[i])") && game.Contains("all.RemoveAt(i);")
              && game.Contains("GameContract.WholesaleDeliver.Method") && game.Contains("GameContract.ImportNotify.Method") && game.Contains("ExceptionDispatchInfo.Capture(e.InnerException).Throw()"),
            "hour watch: only the player's own records are touched, an entry is taken out only where it still stands, the game's per-contract step and arrival notice come through the contract, and what they throw is thrown as it was");
        Check(start.Contains("Guard.Add<HourWatch>(_root)") && start.Contains("HourWatch.Logger = context.Logger")
              && contract.Contains("ImportNotify = Optional(StaticMethod(HourWatchPart, Game, \"Entities.ImportPartnership\", \"NotifyDeliveries\", \"Void\"))"),
            "hour watch: the watch is started with the city, with its logger, and the game's arrival notice is a line of the game contract");
        string page = System.IO.Path.Combine(root, "docs", "features", "hour-watch.md");
        string docs = File.Exists(page) ? File.ReadAllText(page) : string.Empty;
        Check(rules.Contains("TWO CASES, KEPT APART ON PURPOSE") && rules.Contains("THE NEW DAY IS NOT ALWAYS TOMORROW, AND THE REASON IS THE WEEK") && docs.Contains("stuck from before")
              && docs.Contains("Monday to Monday") && docs.Contains("not sent"),
            "hour watch: the reason a stuck order is not brought and not always put on tomorrow is written in the rules' summary and in the feature page, so nobody simplifies it later");
    }

    private static void HwWords()
    {
        var langs = LanguageWords(out string[] codes);
        if (!LanguagesRead("hour watch", langs, codes))
        {
            return;
        }
        bool texts = true, plain = true, holder = true;
        string[] keys = { "reallife_hourwatch_note_late", "reallife_hourwatch_note_stuck", "reallife_contract_part_hour_watch" };
        for (int l = 0; l < 3 && l < langs.Length; l++)
        {
            foreach (string key in keys)
            {
                bool has = langs[l].TryGetValue(key, out string text) && text.Length > 20;
                texts &= has && (l == 0 || text != langs[0][key]);
                plain &= has && !text.Contains("!") && !text.Contains("—") && !text.Contains("–") && !text.Contains(" - ") && text.Length <= 240;
                if (key == "reallife_hourwatch_note_late" || key == "reallife_hourwatch_note_stuck")
                {
                    holder &= has && text.Contains("{count}") && !text.Contains("{day}");
                }
            }
        }
        Check(texts && plain && holder,
            "hour watch: the two notices and the contract part's words are in English, Portuguese and Chinese, each notice keeping its {count} and no day (the days differ by order: BizMan shows each), each within 240 characters, "
            + "with no dash and no exclamation mark");
        bool en = langs[0].TryGetValue("reallife_hourwatch_note_stuck", out string stuck) && stuck.Contains("delivery day") && stuck.Contains("BizMan") && stuck.Contains("Urgent Order");
        bool whole = !stuck.Contains("{count} orders") && stuck.Contains("{count} of your orders") && langs[1].TryGetValue("reallife_hourwatch_note_stuck", out string stuckPt)
                     && !stuckPt.Contains("{count} pedidos") && !stuckPt.Contains("encomenda") && stuckPt.Contains("Pedido Urgente");
        Check(whole, "hour watch: the stuck notice reads right for one order and for many ('1 of your orders', not '1 orders'), in English and Portuguese, the Portuguese in the game's own word for an order (pedido)");
        Check(en, "hour watch: the stuck notice says the orders had a delivery day that has passed, that they have a new one, that BizMan shows each, and that an Urgent Order brings one sooner");
    }
}
