using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// Shift lengths of a rota plan on the game's own shapes (Scripts/Economy/Company/RotaShiftRules.cs, RotaSolver.Table.cs, RotaAdvisor.Grid, RotaLadder.Lay): the
// week is made as the director makes it, through the advice and the ladder from a shop's customers, opening hours and stations, and "Fill the rota"'s week is
// read. In the game the worth of an hour comes from the customers: a station the customers do not need in an hour is worth nothing then, and cleaning is wanted
// only for the hours chosen at the day's end. 1.0.41 cut those wanted hours, not the open hours, so a 24 hour gym's shifts began at 05:00, ran 12 hours and left
// a 4 or 7 hour piece, and a station not needed had no shift at all; checks on a problem made by hand, every hour wanted, could not see it.
internal static partial class Program
{
    private static void RotaShiftGameChecks()
    {
        ShiftGameCut();
        ShiftGameGym();
        ShiftGameDays();
        ShiftGameKinds();
        ShiftGameDemands();
        ShiftGameShort();
        ShiftGameWidened();
        ShiftGameTiming();
        ShiftGameWiring();
    }

    // A shop of service stations of 20 customers an hour, support stations and cleaning stations, open as given, with people who can each stand only at
    // stations of their own kind (0 service, 1 support, 2 cleaning), each allowed so many hours a week at most.
    private static RotaCase ShiftShop(int service, int support, int cleaning, int[] people, int hoursMost, int scale = 300)
    {
        int stations = service + support + cleaning, workers = 0;
        foreach (int n in people)
        {
            workers += n;
        }
        var c = new RotaCase { Shop = new RotaShop(), Problem = new RotaProblem() };
        RotaShop shop = c.Shop;
        int groups = (service > 0 ? 1 : 0) + (support > 0 ? 1 : 0) + (cleaning > 0 ? 1 : 0);
        shop.Size(stations, groups);
        int g = 0, serviceGroup = -1, supportGroup = -1, cleaningGroup = -1;
        if (service > 0)
        {
            serviceGroup = g;
            shop.GroupKind[g++] = RotaGroupKind.Service;
        }
        if (support > 0)
        {
            supportGroup = g;
            shop.GroupKind[g++] = RotaGroupKind.Support;
        }
        if (cleaning > 0)
        {
            cleaningGroup = g;
            shop.GroupKind[g] = RotaGroupKind.Cleaning;
        }
        RotaProblem p = c.Problem;
        p.Size(stations, workers);
        for (int s = 0; s < stations; s++)
        {
            int kind = s < service ? 0 : s < service + support ? 1 : 2;
            shop.Group[s] = kind == 0 ? serviceGroup : kind == 1 ? supportGroup : cleaningGroup;
            shop.Cap[s] = kind == 0 ? 20 : 0;
            shop.StationWage[s] = 1500;
            p.Kind[s] = kind == 2 ? RotaKind.Cleaning : RotaKind.Work;
        }
        shop.Margin = 400;
        shop.Takings = 900;
        shop.HasCustomers = true;
        for (int cell = 0; cell < RotaCells; cell++)
        {
            int come = RotaCurve[cell % 24] * scale / 100;
            shop.Wanting[cell] = come;
            shop.Customers[cell] = Math.Min(come, Math.Max(1, service) * 20);
        }
        int w = 0;
        for (int kind = 0; kind < 3; kind++)
        {
            for (int k = 0; k < people[kind]; k++, w++)
            {
                p.Worker[w].Wage = 1500 + k;
                p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, hoursMost) };
                for (int s = 0; s < stations; s++)
                {
                    int sk = s < service ? 0 : s < service + support ? 1 : 2;
                    p.Can[w * stations + s] = (byte)(sk == kind ? 50 : 0);
                }
            }
        }
        c.Now.Size(stations);
        return c;
    }

    // The rota "Fill the rota" writes, made as the director makes it.
    private static RotaPlan ShiftFill(RotaCase c, RotaShiftRule rule)
    {
        c.Problem.Shift = rule;
        return RotaClimb(c).Fill;
    }

    // What is wrong with a table, by this file's own reading: every station staffed through every open hour, each day's shifts back to back from its first
    // open hour, every shift exactly as long as asked but the last of a run of open hours where they do not divide (never longer, never more than one
    // shorter); nobody in two places, over their hours or over 14 hours a day. Null if nothing is.
    private static string TableFault(RotaCase c, RotaPlan plan, int length, int hoursMost)
    {
        int S = c.Shop.Stations;
        for (int d = 0; d < 7; d++)
        {
            for (int s = 0; s < S; s++)
            {
                for (int h = 0; h < 24;)
                {
                    if (!c.Shop.Open[d * 24 + h])
                    {
                        if (plan.At[(d * 24 + h) * S + s] >= 0)
                        {
                            return "station " + s + " has somebody at " + h + ":00 on day " + d + ", a shut hour";
                        }
                        h++;
                        continue;
                    }
                    int a = h;
                    while (h < 24 && c.Shop.Open[d * 24 + h])
                    {
                        h++;
                    }
                    // One run of open hours [a, h): shifts back to back from a.
                    for (int x = a; x < h;)
                    {
                        int who = plan.At[(d * 24 + x) * S + s];
                        if (who < 0)
                        {
                            return "station " + s + " has nobody at " + x + ":00 on day " + d + " (open " + a + " to " + h + ")";
                        }
                        int y = x;
                        while (y < h && plan.At[(d * 24 + y) * S + s] == who)
                        {
                            y++;
                        }
                        bool last = y == h;
                        if (y - x > length || (y - x < length && !(last && (h - a) % length == y - x)))
                        {
                            return "station " + s + " on day " + d + " has a shift of " + (y - x) + " hours at " + x + ":00 (asked " + length + ", open " + a + " to " + h + ")";
                        }
                        x = y;
                    }
                }
            }
        }
        for (int w = 0; w < c.Problem.Workers; w++)
        {
            int week = 0;
            for (int d = 0; d < 7; d++)
            {
                int day = 0;
                for (int h = 0; h < 24; h++)
                {
                    int here = 0;
                    for (int s = 0; s < S; s++)
                    {
                        here += plan.At[(d * 24 + h) * S + s] == w ? 1 : 0;
                    }
                    if (here > 1)
                    {
                        return "worker " + w + " is in two places on day " + d + " at " + h + ":00";
                    }
                    day += here;
                }
                if (day > RotaCatalogue.DayCap)
                {
                    return "worker " + w + " works " + day + " hours on day " + d;
                }
                week += day;
            }
            if (week > hoursMost)
            {
                return "worker " + w + " works " + week + " hours, more than " + hoursMost;
            }
        }
        return null;
    }

    private static void ShiftGameCut()
    {
        var into = new int[RotaShiftRules.PiecesMost];
        int n = RotaShiftRules.Split(10, new RotaShiftRule { Least = 8, Most = 9 }, into);
        Check(n == 2 && into[0] == 9 && into[1] == 1, "shift cut: hours a range cannot cut give shifts of the longest and the rest last, one shorter shift and no more (10 at 8 to 9: 9, 1)");
        n = RotaShiftRules.Split(5, new RotaShiftRule { Least = 8, Most = 12 }, into);
        Check(n == 1 && into[0] == 5 && RotaShiftRules.First(10, new RotaShiftRule { Least = 8, Most = 9 }) == 9, "shift cut: a run shorter than the least is one shift, and the first of a cut is the cut's first");
        var eight = new RotaShiftRule { Least = 8, Most = 8 };
        uint day = 0xFFF00u;    // open 08:00 to 20:00
        Check(RotaShiftRules.Cover(0x1C00u, day, eight) == 0x3FC00u, "shift cover: three wanted hours from 10:00 widen to an eight hour shift, the later side first (10 to 18)");
        Check(RotaShiftRules.Cover(0xE0000u, day, eight) == 0xFF000u, "shift cover: three wanted hours before closing widen backwards (12 to 20)");
        Check(RotaShiftRules.Cover(0x1C00u, 0x1C00u, eight) == 0x1C00u, "shift cover: with no room beside them the wanted hours stay as they are");
        Check(RotaShiftRules.Cover(0x1C00u, day, new RotaShiftRule { Least = 8, Most = 8, NoGaps = true }) == day && RotaShiftRules.Cover(0x1C00u, 0u, new RotaShiftRule { NoGaps = true }) == 0x1C00u,
            "shift cover: with no gaps every hour the station may be worked, the wanted ones where nothing else is known");
        Check(RotaShiftRules.Cover(0x1C00u, day, new RotaShiftRule { Most = 6 }) == 0x1C00u, "shift cover: with no shortest set nothing is widened");

        // The hours a station may be worked: open, nobody left alone there; none for a whole-week desk or cleaning a service does; with no gaps all wanted.
        var p = new RotaProblem();
        p.Size(3, 0);
        p.Kind[2] = RotaKind.Cleaning;
        p.Whole[1] = true;
        p.Shift = new RotaShiftRule { NoGaps = true };
        var open = new bool[RotaCells];
        var taken = new bool[RotaCells * 3];
        for (int h = 8; h < 20; h++)
        {
            open[h] = true;
        }
        taken[10 * 3] = true;
        p.Value[9 * 3] = 500;
        RotaShiftRules.Lanes(p, open, taken, false);
        Check(p.Open[0] == (0xFFF00u & ~(1u << 10)) && p.Open[1] == 0 && p.Open[2] == 0xFFF00u && p.Value[8 * 3] == RotaCatalogue.ValueSupport && p.Value[9 * 3] == 500
              && p.Value[10 * 3] == 0 && p.Value[8 * 3 + 1] == 0 && p.Value[8 * 3 + 2] == RotaCatalogue.ValueSupport && p.Open[3] == 0,
            "shift lanes: the open hours less those taken, none for a whole-week desk, and with no gaps each of them wanted, a worth already there kept");
        RotaShiftRules.Lanes(p, open, taken, true);
        Check(p.Open[2] == 0, "shift lanes: no cleaning hours where a cleaning service cleans");
    }

    private static void ShiftGameGym()
    {
        // The player's case on the game's shapes: five trainer stations and three cleaning stations open all week, 21 trainers and 13 cleaners at 40 hours,
        // customers by the hour as a gym has them (none at three in the morning). Eight hour shifts: every station every hour, three shifts a day each.
        var rule = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true };
        RotaCase c = ShiftShop(5, 0, 3, new[] { 21, 0, 13 }, 40);
        RotaOpenHours(c, 0x7F, 0, 24);
        RotaPlan fill = ShiftFill(c, rule);
        string fault = TableFault(c, fill, 8, 40);
        Check(fault == null && fill.CoveredHours == 8 * 168 && fill.WantedHours == 8 * 168,
            "shift game: a 24 hour gym of 5 trainer and 3 cleaning stations, 21 and 13 people at 40 hours, 8 hour shifts, no gaps: every station every hour in shifts from midnight ("
            + fault + ", " + fill.CoveredHours + " of " + fill.WantedHours + ")");
        Check(fill.Shortest == 8 && fill.Gaps.Count == 0, "shift game: no shift shorter than 8 hours and no gap to name (shortest " + fill.Shortest + ")");

        // The same with 12 hour shifts, as in the player's picture: two shifts a day from midnight, never a 4 or 7 hour piece; 40 hours hold three of them, so
        // what is left is named, and it is not one day left bare.
        var twelve = new RotaShiftRule { Least = 12, Most = 12, NoGaps = true };
        c = ShiftShop(5, 0, 3, new[] { 21, 0, 13 }, 40);
        RotaOpenHours(c, 0x7F, 0, 24);
        fill = ShiftFill(c, twelve);
        bool whole = true, fromMidnight = true;
        foreach (int[] r in ShiftRuns(fill))
        {
            whole &= r[3] == 12;
            fromMidnight &= r[2] == 0 || r[2] == 12;
        }
        int leastDay = int.MaxValue;
        for (int d = 0; d < 7; d++)
        {
            int day = 0;
            for (int h = 0; h < 24; h++)
            {
                for (int s = 0; s < 5; s++)
                {
                    day += fill.At[(d * 24 + h) * 8 + s] >= 0 ? 1 : 0;
                }
            }
            leastDay = Math.Min(leastDay, day);
        }
        Check(whole && fromMidnight && fill.CoveredHours == 63 * 12 + 39 * 12 && fill.WantedHours == 8 * 168,
            "shift game: 12 hour shifts are whole and start at midnight or noon, all the staff can hold covered (" + fill.CoveredHours + " of " + fill.WantedHours + ")");
        Check(fill.Gaps.Count > 0 && RotaShiftRules.Uncovered(fill.WantedHours, fill.CoveredHours) == 7 * 12 + 3 * 12,
            "shift game: the hours left are gaps to name, " + RotaShiftRules.Uncovered(fill.WantedHours, fill.CoveredHours) + " of them");
        Check(leastDay >= 8 * 12, "shift game: what the trainers cannot cover is spread over the week, every day keeps at least 8 of its 10 trainer shifts (" + leastDay / 12 + ")");

        // Stepped as the director steps it, the same week.
        c = ShiftShop(5, 0, 3, new[] { 21, 0, 13 }, 40);
        RotaOpenHours(c, 0x7F, 0, 24);
        c.Problem.Shift = rule;
        RotaPlan stepped = RotaClimb(c, RotaMode.Auto, true).Fill;
        RotaCase again = ShiftShop(5, 0, 3, new[] { 21, 0, 13 }, 40);
        RotaOpenHours(again, 0x7F, 0, 24);
        RotaPlan once = ShiftFill(again, rule);
        bool same = true;
        for (int i = 0; i < RotaCells * 8; i++)
        {
            same &= stepped.At[i] == once.At[i];
        }
        Check(same, "shift game: the week made a step at a time is the one made in one go");
    }

    private static void ShiftGameDays()
    {
        // Opening hours that differ by the day, as the game keeps them (a list of slots a day): weekdays 08:00 to 20:00, Saturday 10:00 to 16:00, Sunday shut,
        // and Friday in two slots, 08:00 to 12:00 and 14:00 to 22:00. Two tills and a cleaning station, 6 hour shifts: each day's first shift at its first open hour.
        var six = new RotaShiftRule { Least = 6, Most = 6, NoGaps = true };
        RotaCase c = ShiftShop(2, 0, 1, new[] { 8, 0, 4 }, 40);
        RotaOpenHours(c, 0x0F, 8, 20);
        RotaOpenHours(c, 0x10, 8, 12);
        RotaOpenHours(c, 0x10, 14, 22);
        RotaOpenHours(c, 0x20, 10, 16);
        RotaPlan fill = ShiftFill(c, six);
        string fault = TableFault(c, fill, 6, 40);
        Check(fault == null && fill.Full, "shift game: hours by the day, 6 hour shifts, no gaps: each day's shifts from its first open hour, back to back, every station (" + fault + ")");
        bool friday = fill.At[(4 * 24 + 8) * 3] >= 0 && fill.At[(4 * 24 + 12) * 3] < 0 && fill.At[(4 * 24 + 14) * 3] >= 0 && fill.At[(4 * 24 + 21) * 3] >= 0
                      && fill.At[(4 * 24 + 14) * 3] != fill.At[(4 * 24 + 8) * 3];
        Check(friday, "shift game: a day of two slots starts again at the second slot's first hour, nobody across the shut hours between");

        // Eight hours exactly where a day's hours do not divide: weekdays are 8 and 4, Saturday's six hours one shift of 6, said as the shortest.
        c = ShiftShop(2, 0, 1, new[] { 8, 0, 4 }, 40);
        RotaOpenHours(c, 0x1F, 8, 20);
        RotaOpenHours(c, 0x20, 10, 16);
        fill = ShiftFill(c, new RotaShiftRule { Least = 8, Most = 8, NoGaps = true });
        fault = TableFault(c, fill, 8, 40);
        bool tails = fill.At[(0 * 24 + 16) * 3] >= 0 && fill.At[(0 * 24 + 16) * 3] != fill.At[(0 * 24 + 15) * 3];
        Check(fault == null && fill.Full && tails && fill.Shortest == 4,
            "shift game: open hours that do not divide by 8 leave one shorter last shift a day, 16:00 to 20:00, and nothing else short (" + fault + ", shortest " + fill.Shortest + ")");
    }

    private static void ShiftGameKinds()
    {
        // Several kinds of station, each worked only by its own people: three tills, a guard's post and two cleaning stations, open 09:00 to 21:00 every day.
        // The guard's post and the second cleaning station are not needed by the customers at all: with no gaps they are staffed like the rest.
        var six = new RotaShiftRule { Least = 6, Most = 6, NoGaps = true };
        RotaCase c = ShiftShop(3, 1, 2, new[] { 13, 5, 9 }, 40, 100);
        RotaOpenHours(c, 0x7F, 9, 21);
        RotaPlan fill = ShiftFill(c, six);
        string fault = TableFault(c, fill, 6, 40);
        Check(fault == null && fill.Full && fill.WantedHours == 6 * 7 * 12,
            "shift game: tills, a guard and cleaning, each by its own people, 6 hour shifts, no gaps: every station of every kind through the open hours (" + fault + ", "
            + fill.CoveredHours + " of " + fill.WantedHours + ")");
        bool kinds = true;
        for (int cell = 0; cell < RotaCells; cell++)
        {
            for (int s = 0; s < 6; s++)
            {
                int w = fill.At[cell * 6 + s];
                kinds &= w < 0 || c.Problem.Can[w * 6 + s] != 0;
            }
        }
        Check(kinds, "shift game: nobody stands at a station of a kind they cannot work");
    }

    private static void ShiftGameDemands()
    {
        // Staff with demands as the game gives them: a free weekend, a part-timer's set hours (no work outside 08:00 to 16:00), a range of hours a week.
        // 24 hours a day at four tills with 8 hour shifts: what they ask for is kept, every shift is whole, and what is left is named.
        var rule = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true };
        RotaCase c = ShiftShop(4, 0, 0, new[] { 18, 0, 0 }, 40);
        RotaOpenHours(c, 0x7F, 0, 24);
        RotaProblem p = c.Problem;
        uint outside = 0xFFFFFFu & ~0xFF00u;
        p.Worker[0].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 30, 40), RotaAsk(RotaDemandKind.FreeDays, RotaCatalogue.PriorityHigh, 0, 0, 0x60) };
        p.Worker[1].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 16, 24), RotaAsk(RotaDemandKind.NoHours, RotaCatalogue.PriorityHigh, 0, 0, outside) };
        p.Worker[2].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 32, 32) };
        RotaPlan fill = ShiftFill(c, rule);
        bool weekend = RotaHoursOf(fill, 0, 5) == 0 && RotaHoursOf(fill, 0, 6) == 0, inside = true;
        for (int cell = 0; cell < RotaCells; cell++)
        {
            for (int s = 0; s < 4; s++)
            {
                inside &= fill.At[cell * 4 + s] != 1 || ((outside >> (cell % 24)) & 1u) == 0;
            }
        }
        bool eights = true;
        foreach (int[] r in ShiftRuns(fill))
        {
            eights &= r[3] == 8 && r[2] % 8 == 0;
        }
        int left = RotaShiftRules.Uncovered(fill.WantedHours, fill.CoveredHours);
        Check(weekend && inside && RotaHoursOf(fill, 1) <= 24 && RotaHoursOf(fill, 2) <= 32 && eights,
            "shift game: a free weekend, set hours of 08:00 to 16:00 and a range a week are kept, and every shift is a whole 8 hours from midnight, eight or sixteen");
        Check(fill.WantedHours == 4 * 168 && fill.CoveredHours % 8 == 0 && left == fill.WantedHours - fill.CoveredHours && (left == 0) == (fill.Gaps.Count == 0),
            "shift game: every till every hour is wanted, and what the staff cannot hold is named as gaps (" + left + " hours)");
    }

    private static void ShiftGameShort()
    {
        // Too few people: six for five stations all week. Whole shifts only, the hours left named, and no station with nobody all week where the staff
        // could stand at it some of the time.
        var rule = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true };
        RotaCase c = ShiftShop(5, 0, 0, new[] { 6, 0, 0 }, 40);
        RotaOpenHours(c, 0x7F, 0, 24);
        RotaPlan fill = ShiftFill(c, rule);
        bool whole = true;
        foreach (int[] r in ShiftRuns(fill))
        {
            whole &= r[3] == 8;
        }
        Check(whole && fill.CoveredHours == 6 * 40 && fill.Gaps.Count > 0, "shift game: short of staff, every shift whole and the rest named (" + fill.CoveredHours + " covered)");
    }

    private static void ShiftGameWidened()
    {
        // Without no gaps, a shortest of 8 hours: the customers want a second till only for a few busy hours, which are widened into a whole shift within the
        // open hours rather than given as a short one, and the shifts the rule could cut are never under 8 hours.
        var rule = new RotaShiftRule { Least = 8, Most = 8 };
        RotaCase c = ShiftShop(2, 0, 0, new[] { 8, 0, 0 }, 40, 250);
        RotaOpenHours(c, 0x7F, 8, 22);
        RotaPlan fill = ShiftFill(c, rule);
        int shortest = RotaShortestShift(fill), longest = RotaLongestShift(fill);
        bool shortLast = true;
        foreach (int[] r in ShiftRuns(fill))
        {
            shortLast &= r[3] == 8 || r[2] + r[3] == 22 || r[2] == 8;
        }
        Check(longest == 8 && shortLast && fill.Full, "shift game: without no gaps the wanted hours are covered in 8 hour shifts, a shorter one only where 14 open hours do not divide (shortest "
                                                     + shortest + ", longest " + longest + ")");
    }

    private static void ShiftGameTiming()
    {
        // The largest business the timing check of the ladder uses, open all week with 8 hour shifts and no gaps: the cut of the week is one step, and no
        // step of the ladder takes a frame's share.
        RotaProblem p = RotaGenerate(7, 40, 60, true);
        var c = new RotaCase { Shop = new RotaShop(), Problem = p };
        c.Shop.Size(40, 4);
        c.Shop.GroupKind[3] = RotaGroupKind.Cleaning;
        c.Shop.GroupKind[2] = RotaGroupKind.Support;
        for (int s = 0; s < 40; s++)
        {
            c.Shop.Group[s] = s < 20 ? 0 : s < 32 ? 1 : s < 36 ? 2 : 3;
            c.Shop.Cap[s] = s < 32 ? 20 : 0;
            c.Shop.StationWage[s] = 1500;
            p.Kind[s] = s >= 36 ? RotaKind.Cleaning : RotaKind.Work;
        }
        c.Shop.Margin = 400;
        c.Shop.Takings = 900;
        c.Shop.HasCustomers = true;
        for (int cell = 0; cell < RotaCells; cell++)
        {
            c.Shop.Wanting[cell] = RotaCurve[cell % 24] * 30;
            c.Shop.Customers[cell] = Math.Min(c.Shop.Wanting[cell], 240);
        }
        RotaOpenHours(c, 0x7F, 0, 24);
        c.Now.Size(40);
        p.Shift = new RotaShiftRule { Least = 8, Most = 8, NoGaps = true };
        RotaClimb(c);   // once to grow the arrays
        var into = new RotaLadderResult();
        var clock = new System.Diagnostics.Stopwatch();
        double longest = double.MaxValue;
        for (int run = 0; run < 3; run++)
        {
            double runLongest = 0;
            c.Maker.Begin(c.Shop, c.Problem, c.Solver, c.Advisor, c.Outlook, c.Now, null, RotaMode.Auto, into);
            for (bool done = false; !done;)
            {
                clock.Restart();
                done = c.Maker.Step(1);
                runLongest = Math.Max(runLongest, clock.Elapsed.TotalMilliseconds);
            }
            longest = Math.Min(longest, runLongest);
        }
        Console.WriteLine("  rota shift lengths timing, 40 stations and 60 employees all week, 8 hour shifts and no gaps: " + into.Steps + " steps, the longest " + longest.ToString("0.000") + " ms");
        Check(longest < 2.0, "shift game: no step of a large business's ladder with shift lengths takes a frame's share of two milliseconds here, the best of three runs (" + longest.ToString("0.000") + " ms)");
    }

    private static void ShiftGameWiring()
    {
        string grid = MemberText(CompanySource("RotaAdvisor.cs"), "public void Grid("), lay = MemberText(CompanySource("RotaLadder.Week.cs"), "private void Lay(");
        Check(grid.Contains("RotaShiftRules.Lanes(into, open, shop.Taken, shop.Cleaned);") && lay.Contains("RotaShiftRules.Lanes(_work, _open, shop.Taken, shop.Cleaned);"),
            "shift wiring: every grid of worth, and the ladder's after its cleaning, says the hours each station may be worked and with no gaps wants them all");
        string app = CompanySource("CompanyApp.RotaPlans.cs"), live = ModSource(@"Ui\Company\CompanyLive.Rota.cs");
        Check(app.Contains("ShiftGapWords(sheet)") && app.Contains("ShiftRemainderWords(plan.Shift, sheet.Ladder.Fill)") && live.Contains("CompanyApp.ShiftGapWords(sheet)")
              && live.Contains("CompanyApp.ShiftRemainderWords(plan.Shift, sheet.Ladder.Fill)"),
            "shift wiring: both interfaces name the uncovered hours and the shorter last shift");
        string en = ModSource(@"..\Locales\en.json");
        Check(en.Contains("\"reallife_rota_shift_gaps\":") && en.Contains("\"reallife_rota_shift_gap_at\":") && en.Contains("\"reallife_rota_shift_remainder\":"),
            "shift wiring: the texts that name the hours left are in en.json");
    }
}
