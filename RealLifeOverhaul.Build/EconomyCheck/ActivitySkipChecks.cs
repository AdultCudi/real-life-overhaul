using System;
using RealLifeOverhaul.Careers;

// An activity of the mod that offers the game's time machine counts its minutes by the game's clock, once (Scripts/Careers/Study/ClassPlayRules.cs:
// ClassTally; DeskWork, ShiftSkip, SessionPanel, HomeActivity and TestActivity). The game's panel (PlayerActivityUI) performs the minutes the clock moved
// every frame it updates, and performs the whole skip again as it ends (FinishActivityAfterTimeSkip, also when the skip is cancelled part way), so an
// activity that summed what it was given counted a cancelled skip's minutes twice: a working day cancelled at three fifths settled as a whole day. First the
// panel's calls are replayed against the tally as the activities use it, then the activities' sources are read, as the panel cannot be run here.
internal static partial class Program
{
    private static void ActivitySkips()
    {
        ActivitySkipReplay();
        ActivitySkipSources();
    }

    // What an activity settled: the minutes counted, whether the whole was done, and the minutes its per-minute effect was handed.
    private struct SkipRun
    {
        public int Minutes, Effect;
        public bool Whole;
    }

    // The panel's calls on one activity, as the decompiled PlayerActivityUI makes them: from the clock at the start, frames of the given sizes each Performed
    // (when the panel's Update runs under the skip), then at the skip's end the whole skip Performed once more, and Finish if the activity has not finished.
    // naive: the activity sums what it is given (the old count) instead of reading the clock. carried: minutes already sat when it began.
    private static SkipRun ActivitySkipPanel(int length, int[] frames, bool updates, bool skipEnd, bool naive, int carried = 0)
    {
        const int start = 40000;   // the save's minute the activity begins at
        var run = new SkipRun();
        var tally = new ClassTally(length);
        tally.Begin(start, carried);
        int clock = start, summed = carried;
        bool finished = false;

        bool Perform(int minutes)
        {
            if (finished)
            {
                return true;
            }
            int before = tally.Done;
            bool over;
            if (naive)
            {
                summed += minutes;
                over = summed >= length;
            }
            else
            {
                over = tally.Add(minutes, clock);
            }
            run.Effect += naive ? Math.Min(summed, length) - Math.Min(summed - minutes, length) : tally.Done - before;
            if (over)
            {
                Settle();
            }
            return finished;
        }

        void Settle()
        {
            finished = true;
            if (naive)
            {
                run.Minutes = Math.Min(summed, length);
                run.Whole = summed >= length;
                return;
            }
            tally.Settle(clock, out run.Minutes, out run.Whole);
        }

        foreach (int frame in frames)
        {
            clock += frame;
            if (updates && Perform(frame))
            {
                break;
            }
        }
        if (skipEnd && !finished)
        {
            Perform(clock - start);
        }
        if (!finished)
        {
            Settle();
        }
        return run;
    }

    private static int[] ActivityFrames(int total, int step)
    {
        var frames = new System.Collections.Generic.List<int>();
        for (int left = total; left > 0; left -= step)
        {
            frames.Add(Math.Min(step, left));
        }
        return frames.ToArray();
    }

    private static void ActivitySkipReplay()
    {
        const int day = 480;   // a working day's minutes
        // A skip run to its end: the frames add up to the whole day, then the end performs it again.
        SkipRun full = ActivitySkipPanel(day, ActivityFrames(day, 7), true, true, false);
        SkipRun fullNo = ActivitySkipPanel(day, ActivityFrames(day, 7), false, true, false);
        Check(full.Minutes == day && full.Whole && full.Effect == day && fullNo.Minutes == day && fullNo.Whole && fullNo.Effect == day,
            "skip count: a skip run to its end settles the clock's " + day + " minutes once, whether the panel's frames are performed under it or not");
        // A skip cancelled part way: the panel performs the frames, then the skip so far again.
        foreach (int cancelled in new[] { 120, 192, 240, 288, 420 })
        {
            SkipRun run = ActivitySkipPanel(day, ActivityFrames(cancelled, 7), true, true, false);
            SkipRun quiet = ActivitySkipPanel(day, ActivityFrames(cancelled, 7), false, true, false);
            SkipRun old = ActivitySkipPanel(day, ActivityFrames(cancelled, 7), true, true, true);
            Check(run.Minutes == cancelled && !run.Whole && run.Effect == cancelled && quiet.Minutes == cancelled && !quiet.Whole && quiet.Effect == cancelled,
                "skip count: a skip cancelled after " + cancelled + " of " + day + " minutes settles " + cancelled + " minutes, not the whole day, frames performed or not");
            Check(old.Minutes == Math.Min(day, 2 * cancelled) && old.Minutes != cancelled && old.Whole == (2 * cancelled >= day),
                "skip count: the sum of what the panel performs would have settled " + old.Minutes + " minutes for " + cancelled + " passed (the count this replaces)");
        }
        // Plain play: one minute a frame, then Stop.
        SkipRun play = ActivitySkipPanel(day, ActivityFrames(100, 1), true, false, false);
        Check(play.Minutes == 100 && !play.Whole && play.Effect == 100, "skip count: plain play stopped after 100 minutes settles 100 minutes, each minute's effect run once");
        SkipRun skipless = ActivitySkipPanel(day, ActivityFrames(day, 1), true, false, false);
        Check(skipless.Minutes == day && skipless.Whole, "skip count: plain play to the end of the time settles the whole");
        // A sitting taken up from a save: the minutes sat before count, the clock's after.
        SkipRun resumed = ActivitySkipPanel(240, ActivityFrames(60, 5), true, true, false, 90);
        SkipRun resumedFull = ActivitySkipPanel(240, ActivityFrames(150, 5), true, true, false, 90);
        Check(resumed.Minutes == 150 && !resumed.Whole && resumedFull.Minutes == 240 && resumedFull.Whole,
            "skip count: a sitting taken up with 90 of 240 minutes sat counts 150 after an hour and the whole after the rest, once each");
        // A skip that ends where it was begun (nothing passed) counts nothing.
        SkipRun none = ActivitySkipPanel(day, new int[0], true, true, false);
        Check(none.Minutes == 0 && !none.Whole && none.Effect == 0, "skip count: a skip cancelled before a minute passed settles nothing");
        // The clock going on after the end counts nothing more, and the clock's minutes carried in begin the count from there.
        var late = new ClassTally(60);
        late.Begin(1000, 20);
        late.Add(0, 1010);
        Check(late.Done == 30 && late.Left == 30 && !late.Add(0, 1039) && late.Add(0, 1100) && late.Done == 60,
            "skip count: a tally begun with minutes behind it counts the clock on from there and never past its length");
    }

    private static void ActivitySkipSources()
    {
        string[] files = { @"Careers\DeskWork.cs", @"Jobs\ShiftSkip.cs", @"Sessions\SessionPanel.cs", @"Home\HomeActivity.cs", @"Ui\Activity\TestActivity.cs" };
        string[] names = { "DeskWork", "ShiftSkip", "SessionPanel", "HomeActivity", "TestActivity" };
        bool read = true, counted = true, noSum = true;
        for (int i = 0; i < files.Length; i++)
        {
            string source = ModSource(files[i]);
            string perform = MethodText(source, "public void Perform(int minutes)");
            read &= source.Length > 0 && perform.Length > 0;
            counted &= perform.Contains("_tally") && perform.Contains(".Add(minutes, ") && source.Contains("new ClassTally(");
            noSum &= !source.Contains("_done += ") && !source.Contains("Done += ") && !perform.Contains("minutes;");
            Check(source.Contains(".Begin(") && source.Contains("Clock"), "skip count: " + names[i] + " begins its tally with the game's clock");
        }
        Check(read && counted && noSum, "skip count: every activity of the mod that offers the time machine counts its Perform minutes by the clock (ClassTally), none sums them");
        string home = MethodText(ModSource(@"Home\HomeActivity.cs"), "public void Perform(int minutes)");
        Check(home.Contains("Minute(PlayerHelper.PlayerController, _tally.Done - before);") && !home.Contains("Minute(PlayerHelper.PlayerController, minutes);"),
            "skip count: a routine's per-minute effect is handed the minutes the clock passed since the last, so each minute's effect runs once");
        string desk = MethodText(ModSource(@"Careers\DeskWork.cs"), "private void End(bool settle, bool walking)");
        Check(desk.Contains("_tally.Settle(CareersGame.Clock, out int minutes, out _) == TallyEnd.Counted") && desk.Contains("sitting.SkipEnded(minutes, minutes >= _whole);"),
            "skip count: a working day settles the clock's minutes, whole only for the whole rest of the day");
        string session = MethodText(ModSource(@"Sessions\SessionPanel.cs"), "private void End(bool settle, bool walking)");
        Check(session.Contains("_tally.Settle(CareersGame.Clock, out int sat, out bool whole)") && session.Contains("_director.Stopped(Def, sat, _length);"),
            "skip count: a desk session held or stopped is told the clock's minutes sat");
    }
}
