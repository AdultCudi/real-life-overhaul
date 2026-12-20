using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;

internal static partial class Program
{
    // Orders that come in parts against the game's own two counts of a week (Economy/Logistics: DeliveryDayRules, PartWeek, ImportParts and LogisticsGame.Parts.cs): what an urgent
    // order brings, where the parts are counted, the game's lower amount in a shortage, an importer's weekly limit with its message and its large purchases, and the
    // save. The models run the game's own 08:00 pass for weeks with the mod's hold around it, beside the same orders delivered whole on their Monday.
    private static void OrderPartsChecks()
    {
        UrgentRules();
        LateOrderNotes();
        PartCounts();
        UrgentWeeks();
        UrgentPause();
        ShortWeeks();
        ImportShares();
        ImportWeeks();
        ImportCases();
        PartsSave();
        PartsWiring();
    }

    private static int PartAt(int amount, ColdState s, string place, int day) => DeliveryDayRules.Part(amount, DeliveryDayRules.MaskFor(s.MaskAt(place, day)), day);

    // ---- an urgent order

    private static void UrgentRules()
    {
        bool rest = true, sooner = true, weeks = true;
        for (int run = 0; run < 4000; run++)
        {
            int amount = 1 + ColdNext(3000), mask = DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)], day = 8 + ColdNext(70), monday = DeliveryDayRules.MondayOf(day), before = 0;
            bool left = false;
            for (int d = monday; d < monday + 7; d++)
            {
                before += d < day ? DeliveryDayRules.Part(amount, mask, d) : 0;
                left |= d >= day && DeliveryDayRules.On(mask, d);
            }
            weeks &= DeliveryDayRules.Weekday(monday) == 0 && monday <= day && day - monday < 7 && DeliveryDayRules.NextMonday(day) == monday + 7 && DeliveryDayRules.Left(mask, day) == left
                     && DeliveryDayRules.InParts(mask) == (mask != 1);
            rest &= DeliveryDayRules.Rest(amount, mask, day) == amount - before && (DeliveryDayRules.Rest(amount, mask, day) > 0) == left;
            int urgent = mask != 1 && left ? amount - before : amount;
            sooner &= DeliveryDayRules.Sooner(amount, mask, day, false, false) == urgent > DeliveryDayRules.Part(amount, mask, day);
        }
        Check(weeks && rest, "delivery days, an urgent order: on any day it brings a place in parts all that its week still has to come, that day's part with it, and nothing of it is left then");
        Check(sooner && DeliveryDayRules.Sooner(700, 127, 11, false, false) && !DeliveryDayRules.Sooner(700, 127, 14, false, false) && DeliveryDayRules.Sooner(700, 127, 15, false, false)
              && !DeliveryDayRules.Sooner(700, 9, 11, false, false) && DeliveryDayRules.Sooner(700, 9, 8, false, false) && !DeliveryDayRules.Sooner(700, 1, 15, false, false)
              && DeliveryDayRules.Sooner(700, 127, 11, true, false) && !DeliveryDayRules.Sooner(700, 1, 9, false, true) && !DeliveryDayRules.Sooner(0, 127, 11, false, false),
            "delivery days, an urgent order: with a delivery due tomorrow it can be made only where it brings more than that does: on every day of the week but for the last part of one, "
            + "never for a Monday's whole delivery or one put off to tomorrow that brings the same");
        Check(DeliveryDayRules.KindOf(false, true, false, true, 127, 10) == OrderKind.Whole && DeliveryDayRules.KindOf(true, false, true, true, 127, 10) == OrderKind.Parts
              && DeliveryDayRules.KindOf(true, true, false, false, 127, 10) == OrderKind.Rest && DeliveryDayRules.KindOf(true, true, true, false, 127, 10) == OrderKind.Whole
              && DeliveryDayRules.KindOf(true, true, false, false, 9, 12) == OrderKind.Whole && DeliveryDayRules.KindOf(true, true, false, true, 9, 12) == OrderKind.Rest
              && DeliveryDayRules.KindOf(true, true, false, false, 1, 8) == OrderKind.Whole && DeliveryDayRules.KindOf(true, true, true, true, 127, 10) == OrderKind.Whole,
            "delivery days, an urgent order: it brings the rest of the week while the week still has parts to come and its whole amount once they have come; a one-off order and "
            + "one to a place on Monday alone come whole, as the game has them");
        Check(DeliveryDayRules.PassedOver(true, true, false, false, 127, 11, 10) && !DeliveryDayRules.PassedOver(true, true, false, false, 127, 12, 10)
              && !DeliveryDayRules.PassedOver(true, true, false, false, 9, 11, 10) && DeliveryDayRules.PassedOver(true, true, false, true, 9, 11, 10)
              && !DeliveryDayRules.PassedOver(true, true, true, false, 127, 11, 10) && !DeliveryDayRules.PassedOver(true, false, false, false, 127, 11, 10)
              && !DeliveryDayRules.PassedOver(false, true, false, false, 127, 11, 10) && !DeliveryDayRules.PassedOver(true, true, false, false, 1, 9, 8),
            "delivery days, an urgent order: made before 08:00 of a delivery day it passes that day's part over, and one put off to that day, and both are owed with it; nothing else is");
        Func<string, int, int> every = (place, day) => 127;
        Check(DeliveryDayRules.Brings(OrderKind.Rest, 700, 700, 0, every, "a", 10, 11) == 500 && DeliveryDayRules.Brings(OrderKind.Parts, 700, 700, 0, every, "a", 11, 11) == 100
              && DeliveryDayRules.Brings(OrderKind.Whole, 700, 300, 0, every, "a", 11, 11) == 700 && DeliveryDayRules.Brings(OrderKind.Parts, 700, 350, 100, every, "a", 11, 11) == 50
              && DeliveryDayRules.Brings(OrderKind.Parts, 700, 350, 330, every, "a", 11, 11) == 20 && DeliveryDayRules.Brings(OrderKind.Parts, 700, 350, 400, every, "a", 11, 11) == 0
              && DeliveryDayRules.Brings(OrderKind.Rest, 700, 350, 100, every, "a", 9, 9) == 250 && DeliveryDayRules.Brings(OrderKind.Rest, 700, 700, 5000, every, "a", 9, 9) == 600
              && DeliveryDayRules.Owed(700, every, "a", 9, 11) == 200 && DeliveryDayRules.Owed(700, every, "a", 11, 11) == 0 && DeliveryDayRules.Owed(700, every, "a", 12, 11) == 0,
            "delivery days: an order brings its day's part, the parts it is owed and, where it is urgent, the rest of the week's; in a shortage the week's lower amount is split, and "
            + "never more comes than that amount still has");
    }

    private static void LateOrderNotes()
    {
        const string place = "Main%20St~3";
        var late = new List<LateOrder>();
        LateOrder note = DeliveryDayRules.Forward(late, place, Seller, 11, 15);
        bool stands = note != null && late.Count == 1 && note.Due == 15 && note.Day == 15 && DeliveryDayRules.Come(note, 11) && DeliveryDayRules.Come(note, 14) && !DeliveryDayRules.Come(note, 15)
                      && !DeliveryDayRules.Come(null, 11) && DeliveryDayRules.Stands(note, 15, 11, 9) && !DeliveryDayRules.Stands(note, 12, 11, 9) && DeliveryDayRules.OwedFrom(note, 15, 15) == 15
                      && DeliveryDayRules.OwedFrom(note, 12, 12) == 12 && !DeliveryDayRules.Over(note, 15, 7) && DeliveryDayRules.Over(note, 15, 8) && DeliveryDayRules.Awaited(late, place);
        LateOrder put = DeliveryDayRules.PutOff(late, place, Seller, 15, 16);   // a late supplier on that Monday
        bool after = ReferenceEquals(put, note) && note.Due == 15 && note.Day == 16 && DeliveryDayRules.OwedFrom(note, 16, 16) == 15 && !DeliveryDayRules.Come(note, 16);
        LateOrder anew = DeliveryDayRules.Forward(late, place, Seller, 17, 22);
        bool again = ReferenceEquals(anew, note) && note.Due == 22 && note.Day == 22 && late.Count == 1;
        bool none = DeliveryDayRules.Forward(late, place, Seller, 11, 16) == null && DeliveryDayRules.Forward(late, place, Seller, 15, 15) == null
                    && DeliveryDayRules.Forward(null, place, Seller, 11, 15) == null && DeliveryDayRules.Forward(late, string.Empty, Seller, 11, 15) == null
                    && DeliveryDayRules.Forward(late, place, null, 11, 15) == null && DeliveryDayRules.PutOff(late, string.Empty, Seller, 8, 9) == null
                    && DeliveryDayRules.PutOff(late, place, string.Empty, 8, 9) == null && late.Count == 1;
        Check(stands && after && again && none,
            "delivery days, an urgent order: once it has brought the week the order is noted on the Monday after, so it waits there and that Monday brings its own part; put off then it is owed "
            + "that part, and no note is made for a day that is no Monday to come or without a key");
        // Ordered urgently in front of a delivery a late supplier had put off: what that one was due comes with it.
        var front = new LateOrder { Place = place, Seller = Seller, Due = 8, Day = 10 };
        late.Clear();
        late.Add(front);
        bool owes = DeliveryDayRules.OwedFrom(front, 9, 9) == 8 && DeliveryDayRules.OwedFrom(front, 10, 10) == 8 && DeliveryDayRules.OwedFrom(front, 11, 11) == 11;
        LateOrder kept = DeliveryDayRules.PutOff(late, place, Seller, 9, 10);
        bool same = ReferenceEquals(kept, front) && front.Due == 8 && front.Day == 10;
        LateOrder other = DeliveryDayRules.PutOff(late, place, Seller, 12, 13);
        Check(owes && same && other != null && front.Due == 12 && front.Day == 13,
            "delivery days, an urgent order in front of one a late supplier put off: the parts owed since the first day it was due come with it, and a later delivery's note starts anew");
        var import = new LateOrder { Place = "q83vZm9vYmFy", Seller = "Port~1", Due = 14, Day = 15 };
        late.Clear();
        late.Add(import);
        bool any = DeliveryDayRules.Awaited(late, place);
        import.Due = 15;
        Check(any && !DeliveryDayRules.Awaited(late, place), "delivery days: an importer's order put off, which may go to any place, keeps every place's choice of days until it has come");
    }

    // ---- where the parts are counted

    private static void PartCounts()
    {
        // (the week's count before the delivery, last week's before it, the two after it) as the game's pass, its Monday's turn and the hour watch leave them
        bool right = true;
        string wrong = "none";
        void Case(string what, bool known, int before, bool first, bool turns, int weekThen, int lastThen, int week, int last, int came, int weekAfter, int lastAfter)
        {
            var w = new PartWeek { Place = "a", Seller = "b", Monday = known ? 8 : 1 };
            w.Add(OrderGoods, before);
            if (first)
            {
                w.Turn(15);
            }
            int held = w.Came(OrderGoods), got = w.Settle(OrderGoods, first, turns, weekThen, lastThen, ref week, ref last);
            if (got != came || week != weekAfter || last != lastAfter || w.Came(OrderGoods) != held + came)
            {
                right = false;
                wrong = what + ": " + got + ", " + week + " and " + last;
            }
        }
        Case("a Tuesday's part", true, 300, false, false, 0, 700, 100, 0, 100, 0, 700);
        Case("a Tuesday's part the hour watch counted to last week", true, 300, false, false, 0, 700, 0, 100, 100, 0, 700);
        Case("a Tuesday's part after an extra order", true, 300, false, false, 250, 700, 350, 0, 100, 250, 700);
        Case("a Monday's part, the week turned", true, 700, true, true, 0, 650, 0, 100, 100, 0, 700);
        Case("a Monday's part after a week with an extra order", true, 700, true, true, 250, 650, 0, 350, 100, 0, 950);
        Case("a week's first part on a Tuesday, the Monday turned before it", true, 700, true, false, 0, 250, 100, 0, 100, 0, 950);
        Case("the first week in parts, after whole ones", false, 0, true, true, 0, 700, 0, 100, 100, 0, 700);
        Case("the first week in parts, an extra order in the last", false, 0, true, true, 250, 700, 0, 350, 100, 0, 950);
        Case("a part of nothing", true, 300, false, false, 0, 700, 0, 0, 0, 0, 700);
        Check(right, "delivery days: each part is taken out of the game's count of the order's week, whether the game's Monday or the hour watch has moved it to the week before by then, what other "
                     + "orders brought stays in it, and \"ordered last week\" is the whole of last week, its parts and the others (wrong: " + wrong + ")");
        var s = new ColdState();
        PartWeek one = s.WeekFrom("a", "b", 8, out bool first);
        one.Add(OrderGoods, 100);
        bool second = !s.WeekFrom("a", "b", 8, out bool turned).Equals(null) && !turned && ReferenceEquals(s.Week("a", "b"), one) && s.Weeks.Count == 1;
        one.Add(null, 5);
        one.Add(string.Empty, 5);
        one.Add("x", 0);
        bool read = s.CameIn("a", "b", OrderGoods, 8) == 100 && s.CameIn("a", "b", OrderGoods, 15) == 0 && s.CameIn("a", "c", OrderGoods, 8) == 0 && s.CameIn("a", "b", "other", 8) == 0
                    && one.Items.Count == 1;
        s.TidyLate(21, 23);
        bool stays = s.Weeks.Count == 1;
        s.WeekFrom("c", "b", 8, out bool _).Add(OrderGoods, 30);
        s.WeekFrom("c", "d", 8, out bool _).Add(OrderGoods, 40);
        int moved = s.Moved("a", "c", 10);
        bool follows = moved == 1 && s.Weeks.Count == 2 && s.CameIn("c", "b", OrderGoods, 8) == 100 && s.CameIn("c", "d", OrderGoods, 8) == 40 && s.Week("a", "b") == null;
        s.TidyLate(22, 1);
        Check(first && second && read && stays && follows && s.Weeks.Count == 0,
            "delivery days: the parts are counted for each order by its week, move with a business to its new building over those of the one it replaced, and go a week after the week is over");
        s.Take("Port~1", OrderGoods, 8, 400);
        s.Take("Port~1", "other", 8, 50);
        s.Take("Port~1", OrderGoods, 15, 300);
        s.Take("Port~1", "other", 15, 0);
        s.Take(string.Empty, "x", 15, 9);
        bool noted = s.Taken.Count == 1 && s.TakenOf("Port~1", OrderGoods, 15) == 300 && s.TakenOf("Port~1", OrderGoods, 8) == 0 && s.TakenOf("Port~2", OrderGoods, 15) == 0;
        s.TidyLate(22, 23);
        bool yet = s.Taken.Count == 1;
        s.TidyLate(23, 0);
        Check(noted && yet && s.Taken.Count == 0,
            "delivery days: what an importer's other orders took of a week's limit is noted on its Monday over the week before's, and goes when the week is over");
        var old = new ColdState();
        bool fresh = !old.Mixed(10, 9) && old.Choose("a", 127, 3) && old.Apart && !old.Mixed(10, 9);
        var mixed = new ColdState();
        mixed.Days["a"] = new DayPlan { Mask = 127, Old = 127 };
        bool needs = mixed.Mixed(10, 9);
        mixed.Rests = 15;
        bool resting = mixed.Mixed(14, 23) && mixed.Mixed(15, 7) && !mixed.Mixed(15, 8) && !mixed.Mixed(20, 1);
        mixed.Apart = true;
        Check(fresh && needs && resting && !mixed.Mixed(10, 9),
            "delivery days: a save made before the parts were counted apart is known by its days without the mark, and not where the game's own Monday has cleared its counts since; a first "
            + "choice of days has nothing to put right");
    }

    // The press for an urgent order as the two BizMan pages make it (BizManContractSettings.MakeUrgentOrder): refused by the game with any delivery due tomorrow, which the mod
    // lets through where the urgent one brings more than the part due then (LogisticsDirector.UrgentOrder).
    private static bool DaysUrgent(GameOrder o, ColdState s, string key, int day)
    {
        int next = day + 1;
        if (o.Next == next)
        {
            LateOrder note = DeliveryDayRules.LateOf(s.Late, key, o.From);
            if (o.Urgent || s.MaskAt(key, next) == 0
                || !DeliveryDayRules.Sooner(o.Amount, DeliveryDayRules.MaskFor(s.MaskAt(key, next)), next, DeliveryDayRules.Come(note, next), DeliveryDayRules.OwedFrom(note, next, next) < next))
            {
                return false;
            }
        }
        o.Next = next;
        o.Urgent = true;
        return true;
    }

    // Weeks of deliveries with urgent orders made at any day and hour, the money short on some mornings, a late supplier, other days chosen, the hour watch's hold in either order and
    // hours that stop, against a plain book of what is due: each day's part once, all of the week's at once with an urgent order, the whole amount on top once the week has come.
    private static void UrgentWeeks()
    {
        const string place = "Main%20St~3";
        const int weeks = 12;
        uint kept = _coldRandom;
        _coldRandom = 20261220u;
        bool exact = true, marks = true, whole = true, press = true, counts = true;
        string wrong = "none", off = "none", figure = "none";
        int pressed = 0, rests = 0, refused = 0, extras = 0, unpaid = 0, owedOver = 0, figures = 0, put = 0;
        for (int run = 0; run < 900; run++)
        {
            var s = new ColdState();
            int amount = run < 6 ? new[] { 1, 2, 3, 7, 1666, 5000 }[run] : 1 + ColdNext(run % 3 == 0 ? 5000 : 1600);
            var o = new GameOrder { Next = 1, Amount = amount, Limits = run % 4 != 3 };
            s.Choose(place, DeliveryDayRules.Presets[1 + ColdNext(4)], 1);
            int[] own = new int[7 * weeks + 8], brought = new int[weeks];
            bool[] apart = new bool[weeks], stuck = new bool[weeks];   // the weeks in parts, and those whose Monday the game's own pass stopped before its turn of the week
            int from = 1, urgent = -1, late = -1, extra = 0;   // the book: the first day whose part is still to come, the day of an urgent order or of one put off, and what came on top this week
            for (int day = 1; day <= 7 * weeks; day++)
            {
                int w = (day - 1) / 7, sunday = DeliveryDayRules.MondayOf(day) + 6;
                bool quiet = w >= weeks - 1;
                own[day] = PartAt(amount, s, place, day);   // (a choice counts from a Monday, so a day's own part is known as it begins)
                apart[w] |= DeliveryDayRules.Count(DeliveryDayRules.MaskFor(s.MaskAt(place, day))) > 1;
                int Due(int a, int b)
                {
                    int n = 0;
                    for (int d = a; d <= b; d++)
                    {
                        n += d <= day ? own[d] : PartAt(amount, s, place, d);
                    }
                    return n;
                }
                for (int hour = 0; hour < 24; hour++)
                {
                    bool delivery = hour == DeliveryDayRules.DeliveryHour, held = s.MaskAt(place, day) != 0;
                    o.Broke = delivery && !quiet && ColdNext(8) == 0;
                    var mode = new HourMode { Watch = run % 2 == 0, WatchFirst = ColdNext(2) == 0, WatchLetsGoFirst = ColdNext(2) == 0, Stopped = delivery && held && ColdNext(15) == 0 };
                    int want = 0;
                    // What the game counts of the week and holds to its limit: an order on top, and one that comes late to a place on Monday alone, which the hour watch counts to last
                    // week as the Monday's it was. The parts are not in it.
                    bool tallied = day != sunday - 6 && !DeliveryDayRules.InParts(DeliveryDayRules.MaskFor(s.MaskAt(place, day)));
                    int room = held && o.Limits && day != sunday - 6 ? Math.Max(0, o.Most - extra) : int.MaxValue;   // (the plain game cuts an amount after a delivery, never the delivery)
                    if (delivery && urgent == day)
                    {
                        int rest = Due(from, sunday), brings = rest == 0 ? Math.Min(amount, room) : tallied ? Math.Min(rest, room) : rest;
                        if (o.Broke && brings > 0)
                        {
                            urgent = day + 1;   // the game brings an urgent order again the day after
                            unpaid++;
                        }
                        else
                        {
                            want = brings;
                            rests += rest > 0 ? 1 : 0;
                            extras += rest == 0 && brings > 0 ? 1 : 0;
                            extra += rest == 0 || tallied ? brings : 0;
                            from = rest > 0 ? sunday + 1 : from;
                            urgent = -1;
                        }
                    }
                    else if (delivery && urgent < 0 && (late == day || (late < 0 && own[day] > 0 && from <= day)))
                    {
                        want = o.Broke ? 0 : Math.Min(Due(from, day), tallied ? room : int.MaxValue);   // money short on an order not urgent: the game passes it over until its next day
                        extra += tallied && !mode.Watch && !mode.Stopped ? want : 0;
                        from = Math.Max(from, day + 1);
                        late = -1;
                    }
                    bool stands = true;
                    int came = DaysGameHour(o, s, place, day, hour, ref stands, mode);
                    brought[w] += came;
                    if (held)
                    {
                        whole &= stands;
                    }
                    else
                    {
                        o.Amount = amount;   // no days kept for the place any more: the plain game cuts the amount itself after an extra order, and the player types it again
                    }
                    extra = delivery && day == sunday - 6 ? 0 : extra;   // a Monday's pass ends the game's count of the week
                    if (came != want)
                    {
                        wrong = exact ? "run " + run + ", day " + day + (mode.Stopped ? " (the hour stopped)" : string.Empty) + ": " + came + " for " + want + " of " + amount + ", days "
                                        + s.MaskAt(place, day) : wrong;
                        exact = false;
                    }
                    if (o.Urgent != (urgent >= 0) || (urgent >= 0 && o.Next != urgent))
                    {
                        off = marks ? "run " + run + ", day " + day + " at " + hour + ": " + (o.Urgent ? "urgent" : "not urgent") + " on day " + o.Next + " for " + urgent : off;
                        marks = false;
                    }
                    stuck[w] |= mode.Stopped && day == sunday - 6;
                    if (hour == 12 && w > 0 && apart[w] && apart[w - 1] && !stuck[w] && s.Week(place, Seller) != null && s.Week(place, Seller).Monday == sunday - 6)
                    {
                        figures++;
                        if (o.LastWeek != brought[w - 1] || o.ThisWeek != extra)
                        {
                            figure = counts ? "run " + run + ", day " + day + ": " + o.LastWeek + " last week and " + o.ThisWeek + " this for " + brought[w - 1] + " and " + extra : figure;
                            counts = false;
                        }
                    }
                    if (quiet)
                    {
                        continue;
                    }
                    // (at a place on Monday alone with nothing waiting the order is the plain game's own)
                    if (ColdNext(45) == 0 && (DeliveryDayRules.InParts(s.MaskAt(place, day + 1)) || DeliveryDayRules.Waits(s.Plan(place), day + 1)))
                    {
                        // what an urgent order would bring tomorrow and what the order due then brings, by the book
                        int end = DeliveryDayRules.MondayOf(day + 1) + 6, all = Due(from, end), then = late == day + 1 || (late < 0 && from <= day + 1) ? Due(from, day + 1) : 0;
                        bool tomorrow = o.Next == day + 1 && !o.Urgent, owed = hour < DeliveryDayRules.DeliveryHour && o.Next == day && Due(from, day) > 0, made = DaysUrgent(o, s, place, day);
                        press &= !tomorrow || made == ((all > 0 ? all : amount) > then);
                        refused += tomorrow && !made ? 1 : 0;
                        pressed += tomorrow && made ? 1 : 0;
                        owedOver += owed && made ? 1 : 0;
                        urgent = made ? day + 1 : urgent;
                        late = made ? -1 : late;
                    }
                    if (ColdNext(110) == 0)
                    {
                        LateOrder waits = DeliveryDayRules.LateOf(s.Late, place, Seller);
                        if ((waits == null || waits.Day - waits.Due < 3) && DaysDelay(o, s, place, day, hour))
                        {
                            late = o.Next;
                            put++;
                        }
                    }
                    if (ColdNext(260) == 0)
                    {
                        DaysChoose(o, s, place, DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)], day, hour);
                    }
                }
            }
        }
        _coldRandom = kept;
        Check(exact && rests > 3000 && extras > 800 && unpaid > 300 && owedOver > 300 && put > 500,
            "delivery days, urgent orders at any day and hour: one brings all the parts the week still has to come, those of the day it passed over and of a late supplier's delivery with them, "
            + "and the next part comes on the Monday after; once the week has come one brings the whole amount on top, as far as the week's limit goes; one the money did not cover comes the "
            + "day after with the same, and nothing comes twice (900 runs of 12 weeks, " + rests + " brought the rest of a week, " + extras + " came on top; wrong: " + wrong + ")");
        Check(marks && whole, "delivery days, urgent orders: the order is marked urgent from the press until it has come and never after, also where the week's limit had nothing left for it, so no "
                              + "later week comes at the urgent price, and its amount stands as the player set it after every hour (wrong: " + off + ")");
        Check(press && pressed > 1500 && refused > 300,
            "delivery days, urgent orders: with a part due tomorrow the press is taken where an urgent order brings more than that part does and refused where it does not (" + pressed + " taken, "
            + refused + " refused)");
        Check(counts && figures > 20000,
            "delivery days: for an order that comes in parts the game's page says as \"ordered last week\" all that last week brought, every day of the week, and the game's own count of this week "
            + "has the orders on top alone, so its weekly limit goes by those (" + figures + " looks; wrong: " + figure + ")");
    }

    // An urgent order has brought the week, and the days stand off the orders (the option off and on again) before the week is over.
    private static void UrgentPause()
    {
        const string place = "Main%20St~3";
        var s = new ColdState();
        s.Days[place] = new DayPlan { Mask = 127, Old = 127 };
        s.Apart = true;
        var o = new GameOrder { Next = 8, Amount = 700 };
        bool whole = true, made = false;
        var got = new int[22];
        for (int day = 8; day <= 21; day++)
        {
            for (int hour = 0; hour < 24; hour++)
            {
                bool off = s.Rests != 0;
                got[day] += off ? hour == DeliveryDayRules.DeliveryHour ? o.Deliver(day) : 0 : DaysGameHour(o, s, place, day, hour, ref whole);
                made |= day == 10 && hour == 12 && DaysUrgent(o, s, place, day);
                whole &= day != 12 || hour != 12 || DaysPause(o, s, place, day, hour);
                if (day == 13 && hour == 12)
                {
                    ColdState loaded = ColdStore.Read(ColdStore.Write(s));   // saved and loaded while they stood off
                    whole &= loaded != null && loaded.Rests == 15 && loaded.Late.Count == 1;
                    s = loaded ?? s;
                    whole &= DaysTakenUp(o, s, place, day, hour) == 0;
                }
            }
        }
        Check(made && whole && got[8] == 100 && got[10] == 100 && got[11] == 400 && got[12] + got[13] + got[14] == 0 && got[15] == 100 && got[21] == 100,
            "delivery days, urgent orders: the week one has brought stays brought with the days taken off the orders and put on again before its end, and through a save (" + got[11]
            + " on the Thursday, " + (got[12] + got[13] + got[14]) + " after it, " + got[15] + " on the Monday)");
    }

    // ---- a shortage at the wholesaler's

    // The same order in parts and whole, through weeks of shortages that begin on a Monday's 08:00 and last one or two weeks: what each week brings is the same.
    private static void ShortWeeks()
    {
        const string place = "Main%20St~3";
        const int weeks = 14;
        uint kept = _coldRandom;
        _coldRandom = 20261221u;
        bool same = true, whole = true;
        string wrong = "none";
        int cut = 0, urgent = 0, on = 0;
        for (int run = 0; run < 500; run++)
        {
            var s = new ColdState();
            int amount = 1 + ColdNext(5000), left = 0;
            var o = new GameOrder { Next = 1, Amount = amount };
            var plain = new GameOrder { Next = 1, Amount = amount };
            int[] got = new int[weeks], as1 = new int[weeks];
            s.Choose(place, DeliveryDayRules.Presets[1 + ColdNext(4)], 1);
            for (int day = 1; day <= 7 * weeks; day++)
            {
                int w = (day - 1) / 7;
                if (DeliveryDayRules.Weekday(day) == 0)
                {
                    left = Math.Max(0, left - 1);   // an event ends at a midnight
                    o.Short = plain.Short = left > 0;
                    o.Morning = plain.Morning = left == 0 && ColdNext(3) == 0;   // ...and begins at 08:00
                    on += left > 0 ? 1 : 0;
                    left = o.Morning ? 1 + ColdNext(2) : left;
                }
                for (int hour = 0; hour < 24; hour++)
                {
                    got[w] += DaysGameHour(o, s, place, day, hour, ref whole, new HourMode { Watch = run % 2 == 0, WatchFirst = ColdNext(2) == 0, WatchLetsGoFirst = ColdNext(2) == 0 });
                    as1[w] += hour == DeliveryDayRules.DeliveryHour ? plain.Deliver(day) : 0;
                    // an urgent order while the week still has parts to come
                    if (ColdNext(90) == 0 && DeliveryDayRules.Weekday(day) < 6 && DeliveryDayRules.Count(s.MaskAt(place, day + 1)) > 1 && DeliveryDayRules.Left(s.MaskAt(place, day + 1), day + 1)
                        && !DeliveryDayRules.Come(DeliveryDayRules.LateOf(s.Late, place, Seller), day + 1))
                    {
                        urgent += DaysUrgent(o, s, place, day) ? 1 : 0;
                    }
                    if (ColdNext(400) == 0)
                    {
                        DaysChoose(o, s, place, DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)], day, hour);
                    }
                }
            }
            for (int w = 0; w < weeks; w++)
            {
                cut += as1[w] < amount ? 1 : 0;
                if (got[w] != as1[w])
                {
                    wrong = same ? "run " + run + ", week " + (w + 1) + ": " + got[w] + " for " + as1[w] + " of " + amount : wrong;
                    same = false;
                }
            }
        }
        _coldRandom = kept;
        Check(same && whole && cut > 500 && urgent > 500 && on > 200,
            "delivery days in a shortage: a week in parts brings what the same order brings whole, no more than 66 % of the weekly limit, whether the shortage begins that Monday or goes on from the "
            + "week before, with urgent orders among them (500 runs of 14 weeks, " + cut + " weeks cut; wrong: " + wrong + ")");
    }

    // ---- the importers

    private static ImportLine ImportRow(string item, int amount, int mask, bool regular = true, bool due = true) =>
        new ImportLine { Importer = Port, Item = item, Amount = amount, Mask = mask, Day = 8, Regular = regular, Due = due, Chosen = true };

    private const string Port = "Port~1";

    private static void ImportShares()
    {
        var shares = new List<ImportShare>();
        var lines = new List<ImportLine> { ImportRow(OrderGoods, 600, 127), ImportRow(OrderGoods, 600, 1), ImportRow("b", 300, 1), ImportRow("c", 50, 9), ImportRow(OrderGoods, 10, 127) };
        ImportParts.Find(lines, 4, shares);
        bool found = shares.Count == 2 && shares[0].Item == OrderGoods && shares[1].Item == "c" && ImportParts.Of(shares, Port, "b") == null && ImportParts.Of(shares, "Port~2", OrderGoods) == null;
        shares[0].Most = 1000;
        ImportParts.Hold(lines, 4, shares, true);
        bool monday = lines[0].Brings == DeliveryDayRules.Part(600, 127, 8) && lines[0].Parts && lines[1].Brings == 400 && !lines[1].Parts && lines[2].Brings == -1 && lines[3].Brings == 25
                      && shares[0].Others == 400 && shares[0].Wants == 1200 && shares[0].Short && !shares[1].Short && ImportParts.Week(shares[0], 1000) == 1000
                      && ImportParts.Week(shares[0], 660) == 660;
        // in the list's order: the whole order first takes its 600 and leaves the parts 400 of their 600
        ImportLine first = lines[0];
        lines[0] = lines[1];
        lines[1] = first;
        ImportParts.Hold(lines, 4, shares, true);
        monday &= lines[0].Brings == -1 && lines[1].Brings == DeliveryDayRules.Part(400, 127, 8) && shares[0].Others == 600 && !shares[0].Short;
        // the Thursday after: the Monday's whole order is not due, what it took is noted; an extra order has the game's count alone
        foreach (ImportLine l in lines)
        {
            l.Day = 11;
            l.Due = l.Mask != 1;
        }
        shares[0].Taken = 600;
        shares[0].Count = 100;
        ImportParts.Hold(lines, 4, shares, false);
        bool thursday = lines[0].Brings == -1 && lines[1].Brings == DeliveryDayRules.Part(400, 127, 11) && lines[3].Brings == 25;
        lines[1].Arrived = 380;   // a shortage since has left the week 400 in all
        ImportParts.Hold(lines, 4, shares, false);
        thursday &= lines[1].Brings == 20;
        lines[1].Amount = 400;   // ...and an amount that is not cut is never held to what came
        ImportParts.Hold(lines, 4, shares, false);
        thursday &= lines[1].Brings == DeliveryDayRules.Part(400, 127, 11);
        var extra = new ImportLine { Importer = Port, Item = OrderGoods, Amount = 950, Mask = 1, Day = 11, Regular = true, Due = true, Urgent = true };
        lines.Insert(2, extra);
        ImportParts.Hold(lines, 5, shares, false);
        bool top = extra.Brings == 900 && !extra.Parts && shares[0].Short && shares[0].Others == 0;
        Check(found && monday && thursday && top,
            "delivery days, importers: each product that comes in parts shares its importer's weekly limit on the Monday in the list's order, as whole orders would; the parts of the days after are "
            + "split from that share, and an order on top has what the game's own count leaves");
        var target = new ImportLine { Importer = Port, Item = OrderGoods, Amount = 800, Mask = 127, Day = 11, Due = true, Target = true, Lacks = 500, Chosen = true };
        lines[2] = target;
        shares[0].Count = 800;
        ImportParts.Hold(lines, 5, shares, false);
        bool tops = target.Brings == 200 && ImportParts.Written(target) == 500 && ImportParts.Written(lines[1]) == lines[1].Brings;
        target.Mask = 9;
        target.Day = 12;
        ImportParts.Hold(lines, 5, shares, false);
        tops &= target.Brings == 0 && ImportParts.Written(target) == 0;
        Check(tops, "delivery days, importers: an order set to a target that the limit holds short is written so that the game brings exactly the rest, and nothing on another place's day");
        Check(ImportParts.Came(50, 150, 900, false) == 100 && ImportParts.Came(50, 50, 900, false) == 0 && ImportParts.Came(50, 0, 150, true) == 100 && ImportParts.Came(50, 0, 20, true) == 0
              && ImportParts.CountAfter(-100, 100, 100) == -100 + 100 - 100 + 0 && ImportParts.CountAfter(200, 100, 100) == 200 && ImportParts.CountAfter(130, 100, 30) == 200
              && ImportParts.Large(900, 1000, 90) && !ImportParts.Large(899, 1000, 90) && !ImportParts.Large(900, 0, 90),
            "delivery days, importers: what a part brought is read from the product's own count, also where the Monday has turned it, the importer's count after it is the other orders' again, "
            + "and a large purchase is the game's own share of the limit");
    }

    // One partnership with an importer as the game has it (ImportPartnership, build 3682): the day it comes, its products' amounts (none: 0) and places, the two counts of each,
    // and what it has brought in all.
    private sealed class GameImport
    {
        public string Id;
        public int Next = 1;
        public bool Active = true, Repeating = true, Urgent, Target;
        public int[] Amount, Week, Last, Stock, Got;
        public string[] Place;
    }

    // The importer and the game's 08:00 pass over its partnerships (ImportPartnership.DoAllDeliveries and DoDeliveries): each delivery held to the weekly limit less the importer's
    // own count, which the Monday's pass ends by clearing; the message for the products it cut, and a large purchase by what ONE pass brought.
    private sealed class GameImporter
    {
        public int[] Most, Count, Pass;
        public bool[] Short, Morning, Backorder, NoStock, Exceeded, Large;
        public bool Limits = true;
        public readonly List<GameImport> Orders = new List<GameImport>();

        public GameImporter(params int[] most)
        {
            int n = most.Length;
            Most = most;
            Count = new int[n];
            Pass = new int[n];
            Short = new bool[n];
            Morning = new bool[n];
            Backorder = new bool[n];
            NoStock = new bool[n];
            Exceeded = new bool[n];
            Large = new bool[n];
        }

        public int Limit(int k) => Short[k] ? (int)Math.Round(Most[k] * 0.66f) : Most[k];

        public void Deliver(int day)
        {
            bool monday = DeliveryDayRules.Weekday(day) == 0;
            Array.Clear(Pass, 0, Pass.Length);
            Array.Clear(Exceeded, 0, Exceeded.Length);
            for (int k = 0; monday && k < Most.Length; k++)
            {
                Short[k] |= Morning[k];   // ProductMarketHelper.GenerateShortagesAndBackorders, just before the deliveries
                Backorder[k] |= NoStock[k];
                Morning[k] = NoStock[k] = false;
            }
            foreach (GameImport p in Orders)
            {
                Bring(p, day);
                for (int k = 0; monday && k < Most.Length; k++)
                {
                    p.Last[k] = p.Week[k];
                    p.Week[k] = 0;
                }
            }
            for (int k = 0; k < Most.Length; k++)
            {
                Large[k] = (float)Pass[k] / Limit(k) >= 0.9f;
                Count[k] = monday ? 0 : Count[k];
            }
        }

        private void Bring(GameImport p, int day)
        {
            if (p.Active && p.Next < day)
            {
                p.Next = day + 1;
            }
            if (p.Next != day || !p.Active)
            {
                return;
            }
            p.Next = DeliveryDayRules.NextMonday(day);
            p.Active = p.Repeating;
            p.Urgent = false;
            for (int k = 0; k < Most.Length; k++)
            {
                int want = Backorder[k] ? 0 : p.Target ? Math.Max(0, p.Amount[k] - p.Stock[k]) : p.Amount[k], left = Math.Max(0, (Limits ? Limit(k) : int.MaxValue) - Count[k]);
                Exceeded[k] |= want > left;
                int got = Math.Min(want, left);
                Pass[k] += got;
                p.Week[k] += got;
                p.Stock[k] += got;
                p.Got[k] += got;
                Count[k] += got;
            }
        }
    }

    private static string GoodsOf(int k) => k == 0 ? OrderGoods : "ba:itemname_" + (char)('a' + k);

    // The 08:00 hour of one importer as the mod runs it: LogisticsGame.Retarget before and after, HoldImports (with ReadImports and HoldImport), the game's pass, SettleImports and
    // AfterOrders. told: the products the importer has told the player about, by the game's own message or the mod's; large: those with a large purchase.
    private static void ImportHour(GameImporter g, ColdState s, int day, bool[] told, bool[] large)
    {
        int items = g.Most.Length;
        bool monday = DeliveryDayRules.Weekday(day) == 0, any = false, days = s.Days.Count > 0 && s.Rests == 0;
        s.TidyLate(day, DeliveryDayRules.DeliveryHour - 1);
        bool Ahead(GameImport p, int[] masks)
        {
            bool chosen = false;
            Array.Clear(masks, 0, masks.Length);
            for (int k = 0; k < items; k++)
            {
                for (int i = 0; p.Amount[k] > 0 && i < masks.Length; i++)
                {
                    int mask = s.MaskAt(p.Place[k], day + i);
                    chosen |= mask != 0;
                    masks[i] |= DeliveryDayRules.MaskFor(mask);
                }
            }
            return chosen;
        }
        void Retarget(int hour)
        {
            foreach (GameImport p in g.Orders)
            {
                LateOrder note = DeliveryDayRules.LateOf(s.Late, p.Id, Port);
                if (days && p.Active && p.Repeating && !p.Urgent && Ahead(p, MasksNow) && !DeliveryDayRules.Stands(note, p.Next, day, hour))
                {
                    p.Next = DeliveryDayRules.Written(MasksNow, p.Next, day, hour);
                }
            }
        }
        Retarget(DeliveryDayRules.DeliveryHour - 1);
        var lines = new List<ImportLine>();
        var shares = new List<ImportShare>();
        var of = new List<KeyValuePair<GameImport, int>>();
        foreach (GameImport p in g.Orders)
        {
            any |= days && p.Active && p.Repeating && (p.Next == day || monday) && Ahead(p, MasksNow);
        }
        foreach (GameImport p in g.Orders)
        {
            LateOrder note = p.Repeating ? DeliveryDayRules.LateOf(s.Late, p.Id, Port) : null;
            bool due = p.Next == day, chosen = any && p.Active && due && p.Repeating && !p.Urgent && Ahead(p, MasksNow);
            for (int k = 0; any && p.Active && k < items; k++)
            {
                if (p.Amount[k] <= 0)
                {
                    continue;
                }
                var l = new ImportLine
                {
                    Importer = Port, Item = GoodsOf(k), Amount = p.Amount[k], Day = day, Mask = DeliveryDayRules.MaskFor(s.MaskAt(p.Place[k], day)), Regular = p.Repeating && !p.Target, Due = due,
                    Urgent = p.Urgent, Come = DeliveryDayRules.Come(note, day), Chosen = chosen, Target = p.Target
                };
                l.Owed = l.Regular && due ? DeliveryDayRules.Owed(l.Amount, s.MaskAt, p.Place[k], DeliveryDayRules.OwedFrom(note, p.Next, day), day) : 0;
                l.Arrived = l.InParts ? s.CameIn(p.Id, Port, l.Item, DeliveryDayRules.MondayOf(day)) : 0;
                l.Lacks = l.Target ? Math.Max(0, l.Amount - p.Stock[k]) : 0;
                lines.Add(l);
                of.Add(new KeyValuePair<GameImport, int>(p, k));
            }
        }
        ImportParts.Find(lines, lines.Count, shares);
        foreach (ImportShare share in shares)
        {
            int k = ItemOf(share.Item, items);
            share.Most = g.Limits ? g.Limit(k) : int.MaxValue;
            share.Count = g.Count[k];
            share.Taken = monday ? share.Count : s.TakenOf(Port, share.Item, DeliveryDayRules.MondayOf(day));
        }
        ImportParts.Hold(lines, lines.Count, shares, monday);
        var standing = new int[lines.Count];
        var weekThen = new int[lines.Count];
        for (int i = 0; i < lines.Count; i++)
        {
            GameImport p = of[i].Key;
            int k = of[i].Value;
            standing[i] = p.Amount[k];
            weekThen[i] = p.Week[k];
            if (lines[i].Brings >= 0)
            {
                p.Amount[k] = ImportParts.Written(lines[i]);
                if (lines[i].Parts)
                {
                    ImportParts.Of(shares, Port, lines[i].Item).Off += lines[i].Brings;
                }
            }
        }
        foreach (ImportShare share in shares)
        {
            g.Count[ItemOf(share.Item, items)] -= share.Most != int.MaxValue ? share.Off : 0;
        }
        g.Deliver(day);
        for (int i = 0; i < lines.Count; i++)
        {
            GameImport p = of[i].Key;
            int k = of[i].Value;
            ImportShare share = ImportParts.Of(shares, Port, lines[i].Item);
            if (lines[i].Brings < 0)
            {
                continue;
            }
            p.Amount[k] = standing[i];
            if (share == null || p.Next == day)
            {
                continue;
            }
            share.Reached = true;
            if (lines[i].Parts)
            {
                int came = ImportParts.Came(weekThen[i], p.Week[k], p.Last[k], monday);
                share.Came += came;
                if (came > 0)
                {
                    s.WeekFrom(p.Id, Port, DeliveryDayRules.MondayOf(day), out bool _).Add(lines[i].Item, came);
                }
            }
        }
        for (int k = 0; k < items; k++)
        {
            told[k] |= g.Exceeded[k];
            large[k] |= g.Large[k];
        }
        foreach (ImportShare share in shares)
        {
            int k = ItemOf(share.Item, items);
            if (!monday)
            {
                g.Count[k] = ImportParts.CountAfter(g.Count[k], share.Most != int.MaxValue ? share.Off : 0, share.Came);   // (a Monday's pass has cleared it)
            }
            int most = g.Limits ? g.Limit(k) : int.MaxValue;
            told[k] |= !g.Backorder[k] && ImportParts.Tells(share, most, monday);
            if (monday)
            {
                s.Take(Port, share.Item, day, g.Backorder[k] || most == int.MaxValue ? 0 : share.Count + share.Others);
                large[k] |= !g.Backorder[k] && share.Came > 0 && ImportParts.Large(ImportParts.Week(share, most), g.Limit(k), 90);
            }
        }
        Retarget(DeliveryDayRules.DeliveryHour);
    }

    private static int ItemOf(string item, int items)
    {
        int k = 0;
        while (k < items - 1 && GoodsOf(k) != item)
        {
            k++;
        }
        return k;
    }

    private static GameImport Import(int run, int index, int[] amount, string[] place, bool target, bool once)
    {
        int n = amount.Length;
        return new GameImport
        {
            Id = "order" + run + "x" + index, Amount = (int[])amount.Clone(), Place = place, Target = target, Repeating = !once, Week = new int[n], Last = new int[n], Stock = new int[n],
            Got = new int[n]
        };
    }

    // Two cities with the same importer and the same orders: in one the orders to some places come on chosen days, in the other every order comes whole on its Monday. Amounts about the
    // weekly limits, orders set to targets, one-off and urgent orders to places on Monday alone, shortages and backorders, other days chosen and the days taken off and put on
    // again: week for week each order brings the same, the importer's count is the same every day, and so are its messages and the large purchases.
    private static void ImportWeeks()
    {
        const int weeks = 12;
        uint kept = _coldRandom;
        _coldRandom = 20261222u;
        bool same = true, sums = true, counted = true, messages = true, purchases = true, standing = true, whole = true;
        string wrong = "none", other = "none", said = "none";
        int cuts = 0, shorts = 0, tells = 0, larges = 0, pauses = 0, tops = 0, compared = 0;
        string[] inParts = { "North~1", "East~2" }, alone = { "South~3", "West~4" };
        for (int run = 0; run < 700; run++)
        {
            var s = new ColdState();
            var g = new GameImporter(1000, 600) { Limits = run % 9 != 8 };
            var plain = new GameImporter(1000, 600) { Limits = g.Limits };
            int orders = 2 + ColdNext(3);
            for (int i = 0; i < orders; i++)
            {
                // The first goes to the places with chosen days, the last to those on Monday alone; those between to either, or to one of each
                bool target = i == orders - 1 && ColdNext(3) == 0, once = !target && i > 0 && ColdNext(6) == 0;
                int a = once || target || i == orders - 1 ? 0 : 1 + ColdNext(3);
                var place = new[] { a == 1 || a == 3 ? inParts[ColdNext(2)] : alone[ColdNext(2)], a >= 2 ? inParts[ColdNext(2)] : alone[ColdNext(2)] };
                int[] amount = { ColdNext(10) == 0 ? 0 : 1 + ColdNext(900), ColdNext(3) == 0 ? 0 : 1 + ColdNext(500) };
                int at = ColdNext(g.Orders.Count + 1);
                g.Orders.Insert(at, Import(run, i, amount, place, target, once));
                plain.Orders.Insert(at, Import(run, i, amount, place, target, once));
            }
            foreach (string key in inParts)
            {
                s.Choose(key, DeliveryDayRules.Presets[1 + ColdNext(4)], 1);
            }
            int[] left = new int[2], none = new int[2];
            var taken = new bool[weeks + 1];
            int offDay = run % 3 == 0 ? 9 + ColdNext(40) : -1, backDay = offDay + ColdNext(20);
            for (int week = 0; week < weeks; week++)
            {
                int first = 7 * week + 1;
                bool[] begins = new bool[2], gone = new bool[2];
                int[] mondays = new int[2];
                for (int k = 0; k < 2; k++)
                {
                    left[k] = Math.Max(0, left[k] - 1);
                    none[k] = Math.Max(0, none[k] - 1);
                    g.Short[k] = plain.Short[k] = left[k] > 0;
                    g.Backorder[k] = plain.Backorder[k] = none[k] > 0;
                    begins[k] = left[k] == 0 && none[k] == 0 && ColdNext(6) == 0;
                    gone[k] = !begins[k] && none[k] == 0 && ColdNext(14) == 0;
                    g.Morning[k] = plain.Morning[k] = begins[k];
                    g.NoStock[k] = plain.NoStock[k] = gone[k];
                    left[k] = begins[k] ? 1 + ColdNext(2) : left[k];
                    none[k] = gone[k] ? 1 : none[k];
                    shorts += begins[k] ? 1 : 0;
                }
                int[][] before = new int[orders][], beforePlain = new int[orders][];
                for (int i = 0; i < orders; i++)
                {
                    GameImport p = g.Orders[i], q = plain.Orders[i];
                    before[i] = (int[])p.Got.Clone();
                    beforePlain[i] = (int[])q.Got.Clone();
                    for (int k = 0; k < 2; k++)
                    {
                        p.Stock[k] = q.Stock[k] = ColdNext(700);   // what the place has left of its stock, the same in both
                    }
                    if (!p.Repeating && !p.Active && ColdNext(2) == 0)
                    {
                        p.Active = q.Active = true;   // a one-off order made again, for the Monday after or for tomorrow
                        p.Next = q.Next = first;
                    }
                }
                for (int day = first; day < first + 7; day++)
                {
                    bool[] told = new bool[2], large = new bool[2], toldPlain = new bool[2];
                    if (day == offDay && s.Rest(day, 0))
                    {
                        pauses++;
                        taken[week] = true;
                        foreach (GameImport p in g.Orders)
                        {
                            p.Next = p.Active && p.Repeating && !p.Urgent && DeliveryDayRules.Weekday(p.Next) != 0 ? HourRules.NextRegularDay(day, 0) : p.Next;   // LogisticsGame.RestoreMondays
                        }
                    }
                    if (day == backDay && s.Rests != 0)
                    {
                        taken[week] = true;
                        s.Resume(day, 0);
                    }
                    ImportHour(g, s, day, told, large);
                    plain.Deliver(day);
                    for (int k = 0; k < 2; k++)
                    {
                        toldPlain[k] = plain.Exceeded[k];
                        mondays[k] += day == first ? g.Pass[k] : 0;
                        tells += told[k] ? 1 : 0;
                        larges += large[k] ? 1 : 0;
                        bool parts = false;
                        foreach (GameImport p in g.Orders)
                        {
                            parts |= p.Repeating && !p.Target && p.Amount[k] > 0 && DeliveryDayRules.Count(s.MaskAt(p.Place[k], day)) > 1;
                        }
                        // (a part and an order on top in one morning are one purchase to the game, which goes by what its pass brought)
                        bool buys = taken[week] || large[k] == plain.Large[k] || (large[k] && (begins[k] || (day != first && parts && g.Pass[k] > plain.Pass[k])));
                        bool says = taken[week] || told[k] == toldPlain[k], tallies = g.Count[k] == plain.Count[k];
                        counted &= tallies;
                        messages &= says;
                        purchases &= buys;
                        if ((!says || !buys || !tallies) && said == "none")
                        {
                            said = "run " + run + ", day " + day + ", " + GoodsOf(k) + (parts ? " in parts: " : ": ") + (told[k] ? "told, " : "not told, ") + (large[k] ? "large, " : "not large, ")
                                   + g.Count[k] + " counted for " + plain.Count[k];
                        }
                    }
                    for (int i = 0; i < orders; i++)
                    {
                        GameImport p = g.Orders[i], q = plain.Orders[i];
                        bool days = DeliveryDayRules.Count(s.MaskAt(p.Place[0], day)) > 0 || DeliveryDayRules.Count(s.MaskAt(p.Place[1], day)) > 0;
                        for (int k = 0; k < 2; k++)
                        {
                            standing &= p.Amount[k] == q.Amount[k];
                        }
                        // An urgent order to places on Monday alone: on top, by the game's count. (Not one set to a target in a week whose shortage began, for what the Monday brought of it
                        // is not the same there, and neither is what it lacks then.)
                        if (!days && p.Active && p.Next != day + 1 && !p.Urgent && !(p.Target && (begins[0] || begins[1])) && ColdNext(12) == 0)
                        {
                            p.Next = q.Next = day + 1;
                            p.Urgent = q.Urgent = true;
                            tops++;
                        }
                        whole &= p.Active == q.Active && (days || p.Next == q.Next);
                    }
                    if (ColdNext(25) == 0)
                    {
                        s.Choose(inParts[ColdNext(2)], DeliveryDayRules.Presets[ColdNext(DeliveryDayRules.Presets.Length)], day);
                    }
                }
                for (int k = 0; k < 2 && !taken[week]; k++)
                {
                    int all = 0, allPlain = 0, asked = 0;
                    for (int i = 0; i < orders; i++)
                    {
                        int got = g.Orders[i].Got[k] - before[i][k], gotPlain = plain.Orders[i].Got[k] - beforePlain[i][k];
                        all += got;
                        allPlain += gotPlain;
                        asked += plain.Orders[i].Amount[k];
                        compared++;
                        if (!begins[k] && got != gotPlain)
                        {
                            wrong = same ? "run " + run + ", week " + (week + 1) + ", order " + i + ", " + GoodsOf(k) + ": " + got + " for " + gotPlain : wrong;
                            same = false;
                        }
                    }
                    cuts += allPlain < asked ? 1 : 0;
                    if (begins[k] && (all < allPlain || all > allPlain + mondays[k]))
                    {
                        other = sums ? "run " + run + ", week " + (week + 1) + ", " + GoodsOf(k) + ": " + all + " for " + allPlain + " and " + mondays[k] + " on the Monday" : other;
                        sums = false;
                    }
                }
            }
        }
        _coldRandom = kept;
        Check(same && standing && whole && cuts > 1000 && tops > 500 && pauses > 100,
            "delivery days, importers: week for week every order brings what it would whole on its Monday, held to the same weekly limit, with targets, one-off and urgent orders beside it, "
            + "other days chosen, and the option switched off and on (700 runs of 12 weeks, " + compared + " looked at, " + cuts + " held by the limit, " + tops + " urgent on top; wrong: "
            + wrong + ")");
        Check(sums && shorts > 500,
            "delivery days, importers: in the week a shortage begins, which the game makes after that morning's hold, the orders bring no less than whole ones and at most that Monday's pieces more ("
            + shorts + " shortages; wrong: " + other + ")");
        Check(counted && messages && purchases && tells > 1000 && larges > 1000,
            "delivery days, importers: the importer's count of the week, by which the game holds later orders and the amount a player types, is the same every day as with whole orders; so are its "
            + "messages that the weekly limit was reached (" + tells + ") and the large purchases that may bring a shortage (" + larges + "; wrong: " + said + ")");
    }

    // The two cases of the report: an order of 1,000 a week at a limit of 1,000 on every day, put back to Monday alone or the option switched off, and an amount typed on a Friday.
    private static void ImportCases()
    {
        foreach (bool option in new[] { false, true })
        {
            var s = new ColdState();
            s.Days["North~1"] = new DayPlan { Mask = 127, Old = 127 };
            s.Apart = true;
            var g = new GameImporter(1000);
            g.Orders.Add(Import(0, 0, new[] { 1000 }, new[] { "North~1" }, false, false));
            bool told = false;
            var got = new int[4];
            int typed = 0;
            for (int day = 1; day <= 28; day++)
            {
                bool[] says = new bool[1], large = new bool[1];
                if (day == 12 && option && s.Rest(day, 0))
                {
                    g.Orders[0].Next = HourRules.NextRegularDay(day, 0);
                }
                int had = g.Orders[0].Got[0];
                ImportHour(g, s, day, says, large);
                got[(day - 1) / 7] += g.Orders[0].Got[0] - had;
                told |= says[0];
                typed = day == 5 ? Math.Min(1000, g.Most[0] - g.Count[0]) : typed;   // PurchasingAgentProductModel.UpdateAmount holds a typed amount to that
                if (day == 12 && !option)
                {
                    s.Choose("North~1", 1, day);
                }
            }
            Check(got[0] == 1000 && got[1] == (option ? 572 - 1 : 1000) && got[2] == 1000 && got[3] == 1000 && !told && typed == 1000,
                "delivery days, importers: an order of 1,000 at a limit of 1,000 on every day brings its 1,000 on the first Monday after "
                + (option ? "the option is switched off" : "Monday alone is chosen") + ", and 1,000 can be typed for it on a Friday (" + string.Join(", ", got) + "; typed " + typed + ")");
        }
    }

    // ---- the save

    private static void PartsSave()
    {
        var s = new ColdState();
        s.Days["Main%20St~3"] = new DayPlan { Mask = 31, Old = 31 };
        string before = ColdStore.Write(s);   // as version 1.0.53 wrote it
        s.Apart = true;
        string marked = ColdStore.Write(s);
        s.Late.Add(new LateOrder { Place = "Main%20St~3", Seller = Seller, Due = 50, Day = 50 });
        s.Late.Add(new LateOrder { Place = "q83v/Zm9+Yg==", Seller = Port, Due = 46, Day = 47 });
        PartWeek w = s.WeekFrom("Main%20St~3", Seller, 43, out bool _);
        w.Add(OrderGoods, 120);
        w.Add("ba:itemname_apple", 7);
        s.WeekFrom("Main%20St~3", "Other~1", 43, out bool _);   // a week whose orders brought nothing
        s.Take(Port, OrderGoods, 43, 400);
        s.Rests = 57;
        string line = ColdStore.Write(s);
        ColdState back = ColdStore.Read(line);
        Check(before == "v=1^D|Main%2520St~3|31|31|0" && marked == before + "^N|1"
              && line == marked + "^L|Main%2520St~3|Wholesale~9|50|50^L|q83v%2FZm9+Yg%3D%3D|Port~1|46|47^W|Main%2520St~3|Other~1|43"
              + "^W|Main%2520St~3|Wholesale~9|43|ba%3Aitemname_apple|7|ba%3Aitemname_burger|120^T|Port~1|ba%3Aitemname_burger|43|400^O|57"
              && back != null && ColdStore.Write(back) == line && back.Apart && back.Late.Count == 2 && back.Late[0].Due == 50 && back.Late[1].Place == "q83v/Zm9+Yg=="
              && back.CameIn("Main%20St~3", Seller, OrderGoods, 43) == 120 && back.CameIn("Main%20St~3", Seller, "ba:itemname_apple", 43) == 7 && back.Week("Main%20St~3", "Other~1") != null
              && back.TakenOf(Port, OrderGoods, 43) == 400 && back.Rests == 57,
            "cold store's save: what the parts brought by order and week, what was taken of an importer's limit, an order whose week has come and the mark of the parts' own count read back to "
            + "the same line");
        ColdState old = ColdStore.Read(before), none = ColdStore.Read("v=1");
        Check(old != null && !old.Apart && old.Mixed(47, 9) && old.Weeks.Count == 0 && ColdStore.Write(old) == before && none != null && !none.Mixed(47, 9)
              && ColdStore.Write(new ColdState { Apart = true }) == "v=1",
            "cold store's save: a line from before reads as it did and is the one that is put right, and a save with no chosen days writes the line it had");
        bool broken = true;
        foreach (string bad in new[]
                 {
                     "N", "N|0", "N|1|1", "W|a|b", "W|a|b|0", "W|a|b|8|x", "W|a|b|8|x|0", "W|a|b|8||5", "W||b|8", "W|a||8", "T|a|b|8", "T|a|b|8|0", "T|a||8|5", "T||b|8|5", "T|a|b|0|5",
                     "L|a|b|10|9"
                 })
        {
            broken &= ColdStore.Read("v=1^" + bad) == null;
        }
        Check(broken && ColdStore.Read("v=1^W|a|b|8|x|5") != null && ColdStore.Read("v=1^T|a|b|8|5") != null && ColdStore.Read("v=1^N|1") != null && ColdStore.Read("v=1^L|a|b|9|9") != null,
            "cold store's save: a record of the parts cut short or out of range reads as unreadable, so the line is kept as it was");
    }

    // ---- the game's side, read as source

    private static void PartsWiring()
    {
        string parts = ModSource(@"Economy\Logistics\LogisticsGame.Parts.cs"), cold = ModSource(@"Economy\Logistics\LogisticsDirector.Cold.cs");
        string whole = MemberText(parts, "private static void HoldContracts("), settle = MemberText(parts, "private static void SettleContracts()");
        string noted = MemberText(parts, "private static void Noted("), days = ModSource(@"Economy\Logistics\LogisticsGame.Cold.cs");
        Check(whole.Contains("OrderKind kind = DeliveryDayRules.KindOf(c.repeatingOrder, c.isUrgentOrder, come, from < on, mask, on);")
              && whole.Contains("int week = item != null && shop != null ? DeliveryHelper.GetOrderAmount(line, item, shop) : line.amount;")
              && whole.Contains("_heldFor.CameIn(place, seller, line.itemName, DeliveryDayRules.MondayOf(on))")
              && whole.Contains("DeliveryDayRules.PutOff(_heldFor.Late, place, seller, _heldDay, c.nextDeliveryDay);")
              && InOrder(whole, "HeldOrders.Add(h);", "HeldLines.Add(", "line.amount = part;", "line.amountOrderedLastWeek = 0;")
              && settle.Contains("bool reached = h.Order.nextDeliveryDay != h.Next") && settle.Contains("DeliveryDayRules.MondayOf(_heldDay) >= h.Next, l.Week, l.Last,")
              && settle.Contains("l.Line.amountOrderedLastWeek += l.Last;")
              && InOrder(settle, "if (reached && h.Urgent && h.Nothing)", "h.Order.isUrgentOrder = false;", "else if (reached && h.Rest)", "Noted(h.Place, h.Seller,")
              && InOrder(noted, "if (urgent)", "DeliveryDayRules.PutOff(_heldFor.Late, order, seller, was, next);", "else if (came > 0)",
                  "DeliveryDayRules.Forward(_heldFor.Late, order, seller, _heldDay, next);"),
            "delivery days, wiring: a wholesaler's lines are held by the order's kind to the week's amount as the game would deliver it whole, their two counts are put right once the delivery was "
            + "reached, and an urgent order is noted for the Monday after, or for tomorrow where the money did not cover it, its mark cleared where nothing was left for it");
        string hold = MemberText(parts, "private static void HoldImports("), read = MemberText(parts, "private static int ReadImports(");
        Check(InOrder(read, "ImportGoods.Clear();", "ImportOrders.Clear();", "int n = 0;", "ImportGoods.Add(product);"),
            "import parts: each hold reads the orders into empty lists, also after one that held nothing and so was never released");
        string one = MemberText(parts, "private static void HoldImport(int i)"), back = MemberText(parts, "private static void SettleImports()");
        string after = MemberText(parts, "public static void AfterOrders()"), release = MemberText(parts, "public static int ReleaseOrders()");
        Check(InOrder(hold, "ImportParts.Find(ImportLines, n, Shares);", "share.Most = limits ? MostOf(importer, share.Item) : int.MaxValue;",
                  "share.Taken = monday ? share.Count : _heldFor.TakenOf(share.Importer, share.Item, DeliveryDayRules.MondayOf(from));", "ImportParts.Hold(ImportLines, n, Shares, monday);",
                  "HoldImport(i);", "ShareEntry[i].targetAmount -= Shares[i].Off;")
              && hold.Contains("DeliveryDayRules.PutOff(_heldFor.Late, p.id, Key(p.importAddress), _heldDay, p.nextDeliveryDay);") && read.Contains("l.Regular = p.isRepeatingOrder && !p.isTarget;")
              && read.Contains("DeliveryDayRules.Owed(product.amount, maskAt, place, owed, on)") && read.Contains("_heldFor.CameIn(p.id, importer, product.itemName, DeliveryDayRules.MondayOf(on))")
              && one.Contains("if (l.Brings < 0 || (!l.Parts && Another(ImportOrders[i])))") && InOrder(one, "int amount = ImportParts.Written(l)", "HeldProducts.Add(", "product.amount = amount;")
              && back.Contains("ImportParts.Came(h.Week, h.Product.amountOrderedThisWeek, h.Product.amountOrderedLastWeek, DeliveryDayRules.MondayOf(_heldDay) >= plan.Next)")
              && back.Contains("entry.targetAmount = ImportParts.CountAfter(entry.targetAmount, ShareEntry[i] != null ? share.Off : 0, share.Came);")
              && after.Contains("share.Short = !none && ImportParts.Tells(share, most, monday);") && after.Contains("cold.Take(share.Importer, share.Item, _heldDay,")
              && after.Contains("LargePurchase(share.Item, ImportParts.Week(share, most), ShareAt[i]);") && after.Contains("TellLimits();")
              && parts.Contains("\"ba:messagetype_phone_import_partnership_delivery_weekly_limit_exceeded\"") && parts.Contains("MarketEventType.LargePlayerPurchase, item, null, importer)"),
            "delivery days, wiring: an importer's orders are read in the game's list order and held by the shares, the day's parts taken off the importer's count for the delivery and what they "
            + "brought after it, and the message and the large purchase of a Monday are given by the week's whole amount");
        string released = MemberText(cold, "private void OrdersReleased(string when)"), start = MemberText(cold, "private void ColdStart()"), apart = MemberText(cold, "private void DaysApart()");
        string older = MemberText(parts, "public static int TakeApart(");
        Check(InOrder(release, "SettleContracts();", "SettleImports();", "finally", "_heldFor = null;")
              && InOrder(released, "LogisticsGame.ReleaseOrders();", "try", "LogisticsGame.AfterOrders();", "catch (Exception e)")
              && InOrder(start, "if (!GoingPublic.IsGuest)", "DaysApart();", "if (_daysOn)") && apart.Contains("_cold.Mixed(LogisticsGame.Day, Save.Hour) ? LogisticsGame.TakeApart(")
              && apart.Contains("_cold.Apart = true;")
              && older.Contains("entry.targetAmount -= Math.Min(entry.targetAmount, product.amountOrderedThisWeek);")
              && older.Contains("Math.Min(line.amountOrderedLastWeek, DeliveryDayRules.Parts(line.amount, maskAt, at, monday, last))")
              && MemberText(days, "public static long OrderSum()").Contains("(long)line.amount + line.amountOrderedThisWeek + line.amountOrderedLastWeek"),
            "delivery days, wiring: the amounts and counts are put back whatever fails in between, a message can never break the game's hour, a save from before has its parts taken out of the "
            + "game's counts once as it is loaded, never a guest's, and the test's dry run compares the counts as well");
        string page = ModSource(@"Ui\BizMan\BizManScreen.Press.cs"), buying = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs");
        string deal = MemberText(parts, "public static bool Sooner(DeliveryContract c,"), bought = MemberText(parts, "public static bool Sooner(ImportPartnership p,");
        string dealPress = MemberText(parts, "public static bool PressUrgent(DeliveryContract c,"), boughtPress = MemberText(parts, "public static bool PressUrgent(ImportPartnership p,");
        Check(page.Contains("Economy.LogisticsDirector.Urgent(Get<Entities.DeliveryContract>(GameContract.DealContract, deal),") && Occurs(page, "urgentOrderButton") == 1
              && buying.Contains("Economy.LogisticsDirector.Urgent(Get<ImportPartnership>(GameContract.BuyPartnership, plan), () => Click(plan?.urgentOrderButton,")
              && Occurs(cold, "LogisticsGame.Sooner(order, d._maskAt, d._cold.Late)) ? LogisticsGame.PressUrgent(order, press) : press();") == 2
              && MemberText(cold, "private static bool Past(").Contains("d != null && d.DaysOn && !d._broken && d._cold.Days.Count > 0 && sooner(d)")
              && deal.Contains("Standing(c) && c.nextDeliveryDay == tomorrow") && deal.Contains("DeliveryDayRules.Sooner(c.items[i].amount, mask, tomorrow, come, owes)")
              && bought.Contains("if (!Standing(p) || p.isTarget || p.importAddress == null || p.nextDeliveryDay != tomorrow || !Ahead(p, maskAt, tomorrow))")
              && InOrder(dealPress, "int next = c.nextDeliveryDay;", "c.nextDeliveryDay = next + 1;", "return press();", "finally", "c.nextDeliveryDay = next;")
              && InOrder(boughtPress, "int next = p.nextDeliveryDay;", "p.nextDeliveryDay = next + 1;", "return press();", "finally", "p.nextDeliveryDay = next;"),
            "delivery days, wiring: the RLO interface's press for an urgent order goes past the game's refusal only with a part due tomorrow that an urgent order brings more than, the order's "
            + "own day is back as soon as the game has asked its question, and the game's button, question and writing are its own");
        bool told = true;
        foreach (string lang in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> texts = LocaleFile(lang);
            string note = texts["reallife_cold_days_note"], guide = texts["reallife_guide_coldstore"];
            told &= !note.Contains("as before") && !note.Contains("como antes") && !note.Contains("仍按之前的方式") && !guide.Contains("An order marked urgent and") && !guide.Contains("um pedido avulso chegam inteiros")
                    && !guide.Contains("紧急订单和一次性订单仍按");
        }
        Check(told, "delivery days: the tab's note and the Guide say what an urgent order brings to a place with chosen days, in the three languages of the mod's own texts");
    }
}
