using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using RealLifeOverhaul;
using RealLifeOverhaul.Population;

// The game's midnight in two players' reports of December 2026: a save of day 893 with 6,400 employees whose midnight frame held 520 to 1,200 ms
// of the mod's work, and a slow laptop that crawled for two minutes after midnight. What was found and is held here:
// the newest transaction is read from the game's queue by one copy and not by a walk to its end (Core/LookupRules.QueueEnd); the population's two
// daily passes over its links find each link in one look-up and each person in their slot, and leave exactly what the walks left, over many days of
// hires, leavers, loads and people gone (Population/PopulationLinks); the lines held in the day's frame keep their order and their level, a warning
// among them (Core/LineHold, Core/DayLines); a slice of work is bound by the clock, so items that cost more are fewer a frame, whatever the machine
// (Core/WorkSlice); and the sources say that the day's steps, the save and the probe are wired as the rules above need.
internal static partial class Program
{
    private static void MidnightAll()
    {
        MidnightQueueEnd();
        MidnightLines();
        MidnightBudget();
        MidnightLinks();
        MidnightLinksCost();
        MidnightSources();
    }

    // ---------------------------------------------------------------- the newest of a queue

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static T MnWalkLast<T>(Queue<T> queue) where T : class
    {
        T last = null;
        foreach (T item in queue)
        {
            last = item;   // the walk the money hook made before
        }
        return last;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static int MnLooksByWalk(Queue<string> queue, int looks)
    {
        int found = 0;
        for (int i = 0; i < looks; i++)
        {
            found += MnWalkLast(queue) != null ? 1 : 0;
        }
        return found;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static int MnLooksByCopy(QueueEnd<string> end, Queue<string> queue, int looks)
    {
        int found = 0;
        for (int i = 0; i < looks; i++)
        {
            found += end.Of(queue) != null ? 1 : 0;
        }
        return found;
    }

    private static void MidnightQueueEnd()
    {
        var end = new QueueEnd<string>();
        Check(end.Of(null) == null && end.Of(new Queue<string>()) == null, "newest of a queue: none for no queue and for an empty one");
        // A queue used as the game uses its transactions: added to at its end, trimmed from its head, so its array wraps round many times.
        var r = new Random(1217);
        var queue = new Queue<string>();
        bool same = true;
        int n = 0, asked = 0, wrapped = 0;
        for (int round = 0; round < 4000; round++)
        {
            for (int add = r.Next(1, 6); add > 0; add--)
            {
                queue.Enqueue("t" + n++);
            }
            while (queue.Count > 300 && r.Next(3) > 0)
            {
                queue.Dequeue();
                wrapped++;
            }
            if (r.Next(2) == 0)
            {
                same &= ReferenceEquals(end.Of(queue), MnWalkLast(queue));
                asked++;
            }
        }
        Check(same && asked > 1500 && wrapped > 5000, "newest of a queue: the queue's own copy gives the item a walk to its end gives, " + asked + " times over a queue that grew and was trimmed (" + wrapped + " taken from its head)");
        var one = new Queue<string>();
        one.Enqueue("only");
        Check(end.Of(one) == "only" && end.Of(queue) == MnWalkLast(queue), "newest of a queue: a queue of one, and a large one after a small one");

        // The cost: a save's 35,000 transactions, 20 looks a day (MoneyCatalogue.ScansPerDay). Held against the walk on this machine, not against a clock alone.
        var big = new Queue<string>();
        for (int i = 0; i < 35000; i++)
        {
            big.Enqueue("t" + i);
        }
        MnLooksByWalk(big, 3);
        MnLooksByCopy(end, big, 3);
        double walk = double.MaxValue, copy = double.MaxValue;
        for (int round = 0; round < 5; round++)
        {
            long began = Stopwatch.GetTimestamp();
            int a = MnLooksByWalk(big, 20);
            long mid = Stopwatch.GetTimestamp();
            int b = MnLooksByCopy(end, big, 20);
            long done = Stopwatch.GetTimestamp();
            same &= a == 20 && b == 20;
            walk = Math.Min(walk, (mid - began) * 1000.0 / Stopwatch.Frequency);
            copy = Math.Min(copy, (done - mid) * 1000.0 / Stopwatch.Frequency);
        }
        // (This runtime walks a queue far faster than the game's does: there 200 walks were 120 ms of a midnight. Here the copy only has to be no slower.)
        Check(same && copy <= walk, "newest of a queue: 20 looks at 35,000 transactions by the copy take no longer than the walk on this machine ("
            + copy.ToString("0.00") + " ms against " + walk.ToString("0.00") + " ms)");
        long before = GC.GetAllocatedBytesForCurrentThread();
        MnLooksByCopy(end, big, 200);
        long made = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(made < 1024, "newest of a queue: nothing made once its array has grown (" + made + " bytes over 200 looks)");
        if (Environment.GetEnvironmentVariable("RLO_MIDNIGHT_REPORT") == "1")
        {
            Console.WriteLine("  newest of a queue: 20 looks at 35,000 by the copy " + copy.ToString("0.000") + " ms, by the walk " + walk.ToString("0.000") + " ms");
        }
    }

    // ---------------------------------------------------------------- the lines the day's frame holds

    private static void MidnightLines()
    {
        var held = new LineHold();
        Check(held.Count == 0 && !held.Next(out _, out string none) && none == null, "held lines: none to begin with");
        var r = new Random(77);
        var said = new List<string>();
        var levels = new List<byte>();
        for (int i = 0; i < 500; i++)
        {
            byte level = r.Next(5) == 0 ? LineHold.Warn : LineHold.Info;
            held.Add(level, "line " + i);
            said.Add("line " + i);
            levels.Add(level);
        }
        bool same = held.Count == 500;
        int at = 0, warnings = 0;
        // written as the pump writes them: a few a frame, and more added behind while the first still wait
        while (held.Count > 0)
        {
            for (int take = r.Next(1, 9); take > 0 && held.Next(out byte level, out string text); take--)
            {
                same &= text == said[at] && level == levels[at];
                warnings += level == LineHold.Warn ? 1 : 0;
                at++;
            }
            if (said.Count < 700)
            {
                byte level = r.Next(4) == 0 ? LineHold.Warn : LineHold.Info;
                held.Add(level, "line " + said.Count);
                levels.Add(level);
                said.Add("line " + said.Count);
            }
        }
        Check(same && at == 700 && warnings > 100, "held lines: 700 lines come out in the order they were logged, each with its level, " + warnings + " warnings among them in their places");
    }

    // ---------------------------------------------------------------- the budget: by the clock, whatever the machine

    // An item of work that costs a set time on any machine: the clock is watched until it has passed.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void MnSpin(double ms)
    {
        long until = Stopwatch.GetTimestamp() + (long)(ms * Stopwatch.Frequency / 1000.0);
        while (Stopwatch.GetTimestamp() < until)
        {
        }
    }

    // Frames of a job of items, each costing the same, played a slice a frame: the frames it took and the most items one frame held.
    private static int MnFramesOf(int items, double itemMs, double sliceMs, int lookEvery, out int most, out double worstMs)
    {
        int done = 0, frames = 0;
        most = 0;
        worstMs = 0;
        while (done < items)
        {
            long began = Stopwatch.GetTimestamp();
            WorkSlice slice = WorkSlice.Of(sliceMs, lookEvery);
            int inFrame = 0;
            while (done < items && slice.More())
            {
                MnSpin(itemMs);
                done++;
                inFrame++;
            }
            frames++;
            most = Math.Max(most, inFrame);
            worstMs = Math.Max(worstMs, (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency);
        }
        return frames;
    }

    private static void MidnightBudget()
    {
        // The same job on a fast machine (an item a twentieth of a millisecond) and on one a hundred times slower (5 ms an item): the slice is the
        // same 2 ms, so the slow one does one item a frame and takes more frames. Nothing here depends on how fast this machine is: the items' cost
        // is set by the clock.
        int fastFrames = MnFramesOf(60, 0.05, 2.0, 1, out int fastMost, out _);
        int slowFrames = MnFramesOf(60, 5.0, 2.0, 1, out int slowMost, out _);
        Check(slowMost == 1 && slowFrames == 60, "work budget: items of 5 ms in a slice of 2 ms are one a frame (" + slowFrames + " frames for 60, " + slowMost + " at most in one)");
        Check(fastMost > 4 && fastMost <= 41 && fastFrames < 15 && fastFrames >= 2,
            "work budget: the same items at a twentieth of a millisecond share their frames, and never more than the slice has room for (" + fastFrames + " frames, " + fastMost + " at most in one)");
        Check(slowFrames >= fastFrames * 4, "work budget: the slower machine spreads the same work over more frames (" + slowFrames + " against " + fastFrames + "), it does not do more in one");
        // The held lines late in a long session, 3 ms a line: the clock is read after every line, so a frame writes one. Read every fourth line, as the
        // pump did before, a frame wrote four.
        int lineFrames = MnFramesOf(40, 3.0, 0.5, 1, out int lineMost, out _);
        int oldFrames = MnFramesOf(40, 3.0, 0.5, 4, out int oldMost, out _);
        Check(lineMost == 1 && lineFrames == 40 && oldMost == 4 && oldFrames == 10,
            "work budget: held lines that cost 3 ms each are written one a frame with the clock read after every line (four a frame when it was read every fourth: "
            + oldMost + ")");
        // A step of the shared queue that is longer than the pump's slice is alone in its frame; short ones share it.
        var queue = new DaySpread();
        int played = 0;
        for (int i = 0; i < 6; i++)
        {
            queue.Add("heavy", "step " + i, () => { MnSpin(4.0); played++; return true; }, 0);
        }
        int frame = 1, mostSteps = 0;
        while (queue.Busy && frame < 100)
        {
            WorkSlice slice = WorkSlice.Of(MnPumpSliceMs, 1);
            int inFrame = 0;
            while (queue.Due(frame) && slice.More())
            {
                queue.PlayOne(frame);
                inFrame++;
            }
            mostSteps = Math.Max(mostSteps, inFrame);
            frame++;
        }
        Check(played == 6 && mostSteps == 1 && frame == 7, "work budget: six steps of 4 ms each are played one a frame by the pump's slice of " + MnPumpSliceMs.ToString("0") + " ms (" + (frame - 1) + " frames)");
    }

    private const double MnPumpSliceMs = 2.0;   // Core/DayPump.SliceMs (the pump is the game's side; the sources check holds the figure)

    // ---------------------------------------------------------------- the population's links: the passes against the walks

    // The walks as the day's passes made them before (Population/PopulationLinks.cs of 1.0.51), kept here as the reference.
    private static int MnWalkSlotOf(PopulationState s, PersonLink link)
    {
        if (link.Slot >= 0 && link.Slot < s.People.Count && s.People.Id[link.Slot] == link.Person)
        {
            return link.Slot;
        }
        for (int p = 0; p < s.People.Count; p++)
        {
            if (s.People.Id[p] == link.Person)
            {
                return p;
            }
        }
        return -1;
    }

    private static int MnWalkLinked(PopulationState s, LinkKind kind, string key)
    {
        for (int i = 0; i < s.Links.Count; i++)
        {
            if (s.Links[i].Kind == kind && string.Equals(s.Links[i].Key, key, StringComparison.Ordinal))
            {
                int p = MnWalkSlotOf(s, s.Links[i]);
                if (p >= 0)
                {
                    return p;
                }
                s.Links.RemoveAt(i);
                return -1;
            }
        }
        return -1;
    }

    private static int MnWalkStaff(PopulationState s, List<StaffRef> staff, int day)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int made = 0;
        for (int i = 0; staff != null && i < staff.Count; i++)
        {
            StaffRef r = staff[i];
            if (string.IsNullOrEmpty(r.Id) || !seen.Add(r.Id))
            {
                continue;
            }
            int p = MnWalkLinked(s, LinkKind.Employee, r.Id);
            if (p < 0)
            {
                p = PopulationLinks.Link(s, LinkKind.Employee, r.Id, r.Age, r.Female, day);
                made += p >= 0 ? 1 : 0;
            }
            if (p < 0)
            {
                continue;
            }
            PersonTable pt = s.People;
            int e = s.EmployerOfKey(r.Key);
            if (pt.Job[p] != e)
            {
                if (e >= 0)
                {
                    LabourRules.Hire(s, p, e, day);
                }
                else
                {
                    LabourRules.Lose(s, p, day, false);
                    pt.Status[p] = (byte)Status.Worker;
                }
            }
            pt.Status[p] = (byte)Status.Worker;
            pt.Pay[p] = Math.Max(0, r.Pay);
            pt.Hours[p] = (byte)PopulationCatalogue.Clamp(r.Hours, 1, 80);
        }
        for (int i = s.Links.Count - 1; i >= 0; i--)
        {
            PersonLink link = s.Links[i];
            if (link.Kind != LinkKind.Employee || seen.Contains(link.Key))
            {
                continue;
            }
            int p = MnWalkSlotOf(s, link);
            if (p >= 0)
            {
                s.People.Flags[p] = (byte)(s.People.Flags[p] & ~PersonFlags.Linked);
                if (s.People.Status[p] == (byte)Status.Worker && !HoldRules.Held(s, p))
                {
                    LabourRules.Lose(s, p, day, false);
                }
            }
            s.Links.RemoveAt(i);
        }
        return made;
    }

    private static int MnWalkPeople(PopulationState s, List<LinkAsk> asks, int day)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int made = 0;
        for (int i = 0; asks != null && i < asks.Count; i++)
        {
            LinkAsk a = asks[i];
            if (string.IsNullOrEmpty(a.Key) || !seen.Add((int)a.Kind + ":" + a.Key))
            {
                continue;
            }
            if (MnWalkLinked(s, a.Kind, a.Key) < 0 && PopulationLinks.Link(s, a.Kind, a.Key, a.Age, a.Female, day, a.Prefer) >= 0)
            {
                made++;
            }
        }
        for (int i = s.Links.Count - 1; i >= 0; i--)
        {
            PersonLink link = s.Links[i];
            if (link.Kind == LinkKind.Employee || seen.Contains((int)link.Kind + ":" + link.Key))
            {
                continue;
            }
            int p = MnWalkSlotOf(s, link);
            if (p >= 0)
            {
                s.People.Flags[p] = (byte)(s.People.Flags[p] & ~PersonFlags.Linked);
            }
            s.Links.RemoveAt(i);
        }
        return made;
    }

    // What the links and the people they touch are, as text: the links in their order (kind, key, person), and of every person what a pass may write.
    private static long MnLinkPrint(PopulationState s)
    {
        unchecked
        {
            long h = 1469598103934665603L;
            for (int i = 0; i < s.Links.Count; i++)
            {
                PersonLink link = s.Links[i];
                h = (h ^ (int)link.Kind) * 1099511628211L;
                h = (h ^ link.Person) * 1099511628211L;
                for (int c = 0; link.Key != null && c < link.Key.Length; c++)
                {
                    h = (h ^ link.Key[c]) * 1099511628211L;
                }
            }
            PersonTable pt = s.People;
            for (int p = 0; p < pt.Count; p++)
            {
                h = (h ^ pt.Id[p]) * 1099511628211L;
                h = (h ^ pt.Status[p]) * 1099511628211L;
                h = (h ^ pt.Job[p]) * 1099511628211L;
                h = (h ^ pt.Pay[p]) * 1099511628211L;
                h = (h ^ pt.Hours[p]) * 1099511628211L;
                h = (h ^ pt.Flags[p]) * 1099511628211L;
            }
            for (int e = 0; e < s.Employers.Count; e++)
            {
                h = (h ^ s.Employers.Filled[e]) * 1099511628211L;
            }
            return h;
        }
    }

    // A load: the save keeps a link's kind, key and person, and reads no slot (PopulationStore).
    private static void MnLinksLoaded(PopulationState s)
    {
        for (int i = 0; i < s.Links.Count; i++)
        {
            PersonLink link = s.Links[i];
            link.Slot = -1;
            s.Links[i] = link;
        }
    }

    private static readonly LinkKind[] MnAskKinds = { LinkKind.Professional, LinkKind.Seeker, LinkKind.Partner, LinkKind.Roommate, LinkKind.Staff, LinkKind.Met, LinkKind.Founder };

    private static void MidnightLinks()
    {
        // Two cities made alike: one lives its days with the passes as they are now, the other with the walks.
        PopulationSim simNow = PopulationMade(1893, out PopulationState now, out List<BusinessSeed> seedsNow, 60);
        PopulationSim simWas = PopulationMade(1893, out PopulationState was, out List<BusinessSeed> seedsWas, 60);
        bool same = MnLinkPrint(now) == MnLinkPrint(was) && now.People.Live > 40000;
        var r = new Random(893);
        var staff = new List<StaffRef>();
        var asks = new List<LinkAsk>();
        int nextStaff = 0, nextAsk = 0, days = 0, loads = 0, goneForced = 0, doubles = 0, madeAll = 0, most = 0, differsAt = -1;
        for (int day = 2; day <= 46; day++)
        {
            // the staff: some taken on (now and then a whole business's at once), some let go, some moved to another address, one listed twice
            int hires = day == 2 ? 400 : r.Next(8) == 0 ? 60 : r.Next(0, 7);
            for (int i = 0; i < hires; i++)
            {
                CityBuilding at = now.Buildings[r.Next(now.Buildings.Count)];
                staff.Add(new StaffRef
                {
                    Id = "emp-" + nextStaff++, Key = r.Next(12) == 0 ? null : PopulationState.KeyOf(at.Street, at.Number), Pay = 1500 + r.Next(3000), Hours = 10 + r.Next(40), Age = 17 + r.Next(55),
                    Female = r.Next(2) == 0
                });
            }
            for (int i = r.Next(0, 6); i > 0 && staff.Count > 0; i--)
            {
                staff.RemoveAt(r.Next(staff.Count));
            }
            for (int i = r.Next(0, 4); i > 0 && staff.Count > 0; i--)
            {
                int k = r.Next(staff.Count);
                StaffRef moved = staff[k];
                CityBuilding at = now.Buildings[r.Next(now.Buildings.Count)];
                moved.Key = PopulationState.KeyOf(at.Street, at.Number);
                staff[k] = moved;
            }
            if (r.Next(5) == 0 && staff.Count > 0)
            {
                staff.Add(staff[r.Next(staff.Count)]);   // the same id twice in the game's list
            }
            // the other systems' people: of seven kinds, asked for and no longer asked for, one key under two kinds
            for (int i = day == 2 ? 150 : r.Next(0, 5); i > 0; i--)
            {
                asks.Add(new LinkAsk { Kind = MnAskKinds[r.Next(MnAskKinds.Length)], Key = "who-" + (r.Next(6) == 0 ? r.Next(40) : 1000 + nextAsk++), Age = 18 + r.Next(60), Female = r.Next(2) == 0, Prefer = r.Next(3) == 0 ? 1 + r.Next(4) : 0 });
            }
            for (int i = r.Next(0, 4); i > 0 && asks.Count > 0; i--)
            {
                asks.RemoveAt(r.Next(asks.Count));
            }
            if (day % 7 == 3)
            {
                MnLinksLoaded(now);
                MnLinksLoaded(was);
                loads++;
            }
            if (day > 30)
            {
                // people gone without their links knowing (as one who dies or leaves the city is), and a link written twice by an old save
                for (int i = r.Next(0, 4); i > 0 && now.Links.Count > 0; i--)
                {
                    PersonLink link = now.Links[r.Next(now.Links.Count)];
                    for (int p = 0; p < now.People.Count; p++)
                    {
                        if (now.People.Id[p] == link.Person)
                        {
                            now.People.Id[p] = 0;
                            was.People.Id[p] = 0;
                            goneForced++;
                            break;
                        }
                    }
                }
                if (r.Next(3) == 0 && now.Links.Count > 0)
                {
                    PersonLink twice = now.Links[r.Next(now.Links.Count)];
                    twice.Slot = -1;
                    now.Links.Add(twice);
                    was.Links.Add(twice);
                    doubles++;
                }
            }
            else
            {
                // the population's own day between two passes, as the game plays it
                simNow.BeginDay(day, Ordinary, seedsNow);
                simNow.RunAll();
                simWas.BeginDay(day, Ordinary, seedsWas);
                simWas.RunAll();
            }
            int a = PopulationLinks.Staff(now, staff, day), b = MnWalkStaff(was, staff, day);
            int c = PopulationLinks.People(now, asks, day), d = MnWalkPeople(was, asks, day);
            madeAll += a + c;
            most = Math.Max(most, now.Links.Count);
            bool dayHolds = a == b && c == d && now.Links.Count == was.Links.Count && MnLinkPrint(now) == MnLinkPrint(was);
            if (!dayHolds && differsAt < 0)
            {
                differsAt = day;
            }
            same &= dayHolds;
            days++;
        }
        Check(same, "population links: over " + days + " days the day's two passes leave the links, the people and the employers exactly as the walks they replace do"
            + (differsAt >= 0 ? " (they differ first on day " + differsAt + ")" : string.Empty));
        Check(madeAll > 500 && most > 400 && loads >= 6 && goneForced > 10 && doubles > 1,
            "population links: the days cover " + madeAll + " links made, " + most + " held at once, " + loads + " loads, " + goneForced + " people gone under their links and " + doubles + " links written twice");
        // One asking outside the day's passes is the walk still, and keeps the slot it found.
        MnLinksLoaded(now);
        PersonLink first = now.Links[0];
        int slot = PopulationLinks.Linked(now, first.Kind, first.Key);
        Check(slot >= 0 && now.Links[0].Slot == slot && now.People.Id[slot] == first.Person, "population links: a single asking after a load finds the person by a walk once and keeps their slot in the link");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double MnStaffByWalkMs(PopulationState s, List<StaffRef> staff, int day)
    {
        long began = Stopwatch.GetTimestamp();
        MnWalkStaff(s, staff, day);
        return (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double MnStaffByPassMs(PopulationState s, List<StaffRef> staff, int day)
    {
        long began = Stopwatch.GetTimestamp();
        PopulationLinks.Staff(s, staff, day);
        return (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency;
    }

    private static void MidnightLinksCost()
    {
        // The save of the report: 6,400 employees, linked already, read from a save (no slots). The pass against the walk on the same machine and the
        // same city, so the verdict does not depend on how fast the machine is.
        PopulationMade(2026, out PopulationState now, out _, 60);
        PopulationMade(2026, out PopulationState was, out _, 60);
        var r = new Random(6400);
        var staff = new List<StaffRef>(6400);
        for (int i = 0; i < 6400; i++)
        {
            CityBuilding at = now.Buildings[r.Next(now.Buildings.Count)];
            staff.Add(new StaffRef { Id = "emp-" + i, Key = PopulationState.KeyOf(at.Street, at.Number), Pay = 2000, Hours = 40, Age = 18 + r.Next(45), Female = r.Next(2) == 0 });
        }
        int madeNow = PopulationLinks.Staff(now, staff, 2), madeWas = MnWalkStaff(was, staff, 2);
        bool same = madeNow == madeWas && MnLinkPrint(now) == MnLinkPrint(was);
        double pass = double.MaxValue, walk = double.MaxValue;
        for (int day = 3; day <= 5; day++)
        {
            MnLinksLoaded(now);
            MnLinksLoaded(was);
            pass = Math.Min(pass, MnStaffByPassMs(now, staff, day));
            walk = Math.Min(walk, MnStaffByWalkMs(was, staff, day));
            same &= MnLinkPrint(now) == MnLinkPrint(was);
        }
        Check(same && madeNow > 6000, "population links: 6,400 employees linked and kept over three days and loads, the pass and the walk alike (" + madeNow + " linked)");
        Check(pass * 20.0 <= walk, "population links: the day's pass over 6,400 employees after a load takes a twentieth of the walk's time or less on this machine ("
            + pass.ToString("0.0") + " ms against " + walk.ToString("0.0") + " ms)");
        // A day with no load between: the slots hold.
        double held = Math.Min(MnStaffByPassMs(now, staff, 6), MnStaffByPassMs(now, staff, 7));
        Check(held * 20.0 <= walk, "population links: and as little on a day with no load before it (" + held.ToString("0.0") + " ms)");
        if (Environment.GetEnvironmentVariable("RLO_MIDNIGHT_REPORT") == "1")
        {
            Console.WriteLine("  population links: 6,400 employees, the day's pass after a load " + pass.ToString("0.00") + " ms, with no load " + held.ToString("0.00") + " ms, the walk " + walk.ToString("0.0") + " ms");
        }
    }

    // ---------------------------------------------------------------- the sources

    private static void MidnightSources()
    {
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(LocalesFolder(), @"..\Scripts"));
        string logger = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Meta\MetaCity.cs"));
        string lines = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Core\DayLines.cs"));
        string pump = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Core\DayPump.cs"));
        string money = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Tech\TechDirector.Money.cs"));
        string director = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Population\PopulationDirector.cs"));
        string game = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Population\PopulationGame.cs"));
        // (the logger is a class inside another: its members are told apart by their signatures here)
        int warnAt = logger.IndexOf("public void Warn(string message)", StringComparison.Ordinal), errorAt = logger.IndexOf("public void Error(string message)", StringComparison.Ordinal),
            faultAt = logger.IndexOf("public void Error(Exception exception)", StringComparison.Ordinal), afterAt = logger.IndexOf("private static bool _verbose;", StringComparison.Ordinal);
        bool found = warnAt > 0 && errorAt > warnAt && faultAt > errorAt && afterAt > faultAt;
        string warn = found ? logger.Substring(warnAt, errorAt - warnAt) : string.Empty;
        Check(warn.Contains("DayLines.Hold(_inner, message, LineHold.Warn)") && !warn.Contains("DayLines.Flush()"),
            "midnight: a warning in the day's frame waits its turn among the lines held, and does not bring them all with it");
        Check(found && logger.Substring(errorAt, faultAt - errorAt).Contains("DayLines.Flush()") && logger.Substring(faultAt, afterAt - faultAt).Contains("DayLines.Flush()"),
            "midnight: an error writes what is held first, so the log is in order when it matters");
        Check(lines.Contains("_inner?.Warn(message)") && lines.Contains("Held.Add(level, message)"), "midnight: a held warning is written as a warning");
        Check(pump.Contains("WorkSlice.Of(DayLines.SliceMs, 1)") && pump.Contains("public const double SliceMs = " + MnPumpSliceMs.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ";"),
            "midnight: the pump reads the clock after every held line, and its steps' slice is the one the budget check plays");
        Check(MemberText(money, "private static Transaction LastTransaction(GameInstance save)").Contains("Newest.Of(save.Transactions)") && !money.Contains("foreach (Transaction"),
            "midnight: the money hook reads the newest transaction by the queue's copy, not by a walk over every transaction");
        string step = MemberText(director, "private bool DayStep()");
        int staffAt = step.IndexOf("LinkStaff(_state, _jobDay);", StringComparison.Ordinal), peopleAt = step.IndexOf("PopulationLinks.People(_state, _asks, _jobDay);", StringComparison.Ordinal),
            beginAt = step.IndexOf("_sim.BeginDay(_jobDay, Inputs(_state), new List<BusinessSeed>(_seeds));", StringComparison.Ordinal);
        Check(staffAt > 0 && peopleAt > staffAt && beginAt > peopleAt && step.Substring(staffAt, peopleAt - staffAt).Contains("return false;") && step.Substring(peopleAt, beginAt - peopleAt).Contains("return false;"),
            "midnight: the population's day links the staff, then the others' people, then begins the sim's day, each in a step call of its own and in that order");
        string look = MemberText(game, "public static BuildingRegistration Registration(string key)");
        int tryAt = look.IndexOf("try", StringComparison.Ordinal), catchAt = look.IndexOf("catch (NullReferenceException)", StringComparison.Ordinal);
        Check(look.Contains("if (BuildingHelper.GetBuilding(address) != null)") && Occurs(look, "return BuildingHelper.GetBuildingRegistration(address);") == 2
              && tryAt > 0 && catchAt > tryAt && look.Substring(catchAt).Contains("return null;"),
            "midnight: a business whose building has gone gives no registration instead of the game's fault, and every other asking is the game's own answer");
        MidnightProbeSources(scripts);
    }

    // The performance probe names the mod's own parts whether Developer diagnostics is on or off, and counts the game's queues.
    private static void MidnightProbeSources(string scripts)
    {
        string probe = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Performance\PerfProbe.cs"));
        string whose = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Performance\PerfProbe.Whose.cs"));
        string lend = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Diagnostics\SessionWatch.Lend.cs"));
        string spots = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Core\HotSpots.cs"));
        string calculators = System.IO.File.ReadAllText(System.IO.Path.Combine(scripts, @"Population\PopulationGame.Calculators.cs"));
        string begin = MemberText(probe, "public void Begin()"), cancel = MemberText(probe, "public void Cancel()"), finish = MemberText(probe, "private void Finish()"),
               step = MemberText(probe, "public void Step()");
        Check(begin.Contains("OpenWhose();") && InOrder(begin, "OpenWhose();", "Running = true;") && cancel.Contains("CloseWhose();") && finish.Contains("CloseWhose();")
              && InOrder(finish, "CloseWhose();", "_sampler.Close();") && InOrder(step, "WatchGame();", "Finish();"),
            "probe: the window on the mod's own parts opens with every capture, is looked at each frame and closes with it, kept or dropped");
        Check(MemberText(probe, "private string Describe(PerfWindow window, PerfLoopResult loop)").Contains("DescribeWhose(text, window, loop);"),
            "probe: its report has the part that says whose the scripts were");
        string open = MemberText(whose, "private void OpenWhose()"), close = MemberText(whose, "private void CloseWhose()"), watch = MemberText(whose, "private void WatchGame()");
        Check(InOrder(open, "_lent = SessionWatch.Lend();", "HotSpots.WindowOpen();") && InOrder(close, "HotSpots.WindowClose();", "SessionWatch.LendEnd();")
              && watch.Contains("if (!HotSpots.On && SessionWatch.Lend())"),
            "probe: with Developer diagnostics off it borrows the timing for its window and gives it back, and takes it again if the record stops inside the window");
        string lending = MemberText(lend, "public static bool Lend()"), ending = MemberText(lend, "public static void LendEnd()");
        Check(InOrder(lending, "if (Recording || HotSpots.On)", "HotSpots.Reset();") && InOrder(lending, "HotSpots.Reset();", "HotSpots.On = true;") && lending.Contains("HotSpots.HeapSource = null;")
              && InOrder(ending, "if (!Recording)", "HotSpots.On = false;"),
            "probe: the timing is lent only while the record is off, starts from nothing, reads no heap, and stops with the loan unless the record has started");
        string roll = MemberText(spots, "private static void Roll(int frame)");
        Check(InOrder(roll, "_lastTotal = _nowTotal;", "if (_window && _nowCount > 0)") && InOrder(roll, "WindowFrame();", "_nowCount = 0;"),
            "probe: a frame goes into the window as it closes, with all its parts, before the next one starts");
        string read = MemberText(whose, "private static bool ReadQueues(out int prices, out int values)"), queues = MemberText(whose, "private bool Queues(out int prices, out int values)");
        Check(whose.Contains("[MethodImpl(MethodImplOptions.NoInlining)]   // by itself, so a missing member faults here and not in the caller")
              && read.Contains("game.pendingRetailPriceRecalculations.Count") && read.Contains("game.pendingDailyValuationUpdates.Count")
              && InOrder(queues, "try", "return ReadQueues(out prices, out values);") && InOrder(queues, "catch (Exception e)", "_queuesOff = true;"),
            "probe: the game's two queues are read in a method of their own, so a game without them costs the report one line and not the probe");
        string scaled = MemberText(calculators, "private static float Scaled(BuildingRegistration reg, float initial, float promotionNow, bool usesPromotion)");
        Check(InOrder(scaled, "using var hotSpot = HotSpots.Time(HotScaled);", "if (!PopulationCustomers.On"),
            "probe: the mod's share of an hour's customers the game asks for is timed by itself, so it shows inside the game's own work");
    }
}
