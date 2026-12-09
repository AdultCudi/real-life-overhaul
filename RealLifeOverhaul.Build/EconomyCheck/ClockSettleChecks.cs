using System;
using System.IO;
using FilePath = System.IO.Path;

// A shift left to the game's clock and cut short (Scripts/Jobs/ShiftSkip.cs, ShiftClock.cs, the jobs' End): the units the clock had done are paid once
// whatever ends the job (the phone's quit, a hearing, an option switched off, a mission, death, no energy), a fault being the one end that pays nothing; and
// a run of the game's time machine is cancelled while the shift is still held, since the game reports its minutes only at the end.
internal static partial class Program
{
    private static void ClockSettles()
    {
        // The count a cut run settles to: the units whole in the minutes that passed, the units after the doors shut not counted.
        Check(RealLifeOverhaul.ClockRules.Units(180, false, 4, 60, int.MaxValue) == 3 && RealLifeOverhaul.ClockRules.Units(170, false, 4, 60, int.MaxValue) == 2
              && RealLifeOverhaul.ClockRules.Units(240, true, 4, 60, int.MaxValue) == 4 && RealLifeOverhaul.ClockRules.Units(180, false, 4, 60, 100) == 1,
            "clock settle: a run cut after three of four hours is three units, a part hour is not one, a closed place stops the count");

        string mod = FilePath.GetFullPath(FilePath.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Assets", "Mods", "RealLifeOverhaul", "Scripts", "Jobs"));
        string skip = File.ReadAllText(FilePath.Combine(mod, "ShiftSkip.cs")), clock = File.ReadAllText(FilePath.Combine(mod, "ShiftClock.cs"));
        string close = MethodText(skip, "public void Close(bool settle)");
        int cancel = close.IndexOf("CancelTimeMachine()", StringComparison.Ordinal), finish = close.IndexOf("Finish();", StringComparison.Ordinal);
        Check(close.Contains("if (!settle || _state == PlayerActivityState.Finished)") && cancel > 0 && finish > cancel && close.LastIndexOf("_shift = null;", StringComparison.Ordinal) > finish
              && skip.Contains("public void Close() => Close(false);"),
            "clock settle: a run that is settled keeps its shift through the time machine's cancel and Finish (the game reports the minutes then), and is let go of only after; a fault lets go first");
        string shiftClose = MethodText(clock, "public void Close(bool settle)");
        Check(shiftClose.IndexOf("skip?.Close(settle);", StringComparison.Ordinal) > 0
              && shiftClose.IndexOf("skip?.Close(settle);", StringComparison.Ordinal) < shiftClose.IndexOf("_closed = true;", StringComparison.Ordinal)
              && shiftClose.Contains("if (_closing)") && clock.Contains("public void Stop() => Close(true);") && MethodText(clock, "public bool Hold()").Contains("dropped.Close(true);"),
            "clock settle: the shift clock settles through the skip before it counts itself closed, a close asked while it settles changes nothing, and a stop is the same settle");

        foreach (string kind in new[] { "CleanerJob", "StockerJob", "FlyerJob", "BuskerJob", "TradeJob" })
        {
            string end = MethodText(File.ReadAllText(FilePath.Combine(mod, "Kinds", kind + ".cs")), "public override void End(JobEnd why)");
            Check(end.Contains("_clock?.Close(why != JobEnd.Fault);"), "clock settle: the " + kind + "'s end pays the clock's units first, once, and a fault pays nothing");
        }
        string vendor = File.ReadAllText(FilePath.Combine(mod, "Kinds", "VendorJob.cs"));
        string vendorEnd = MethodText(vendor, "public override void End(JobEnd why)");
        Check(vendorEnd.Contains("skip.Close(why != JobEnd.Fault);") && vendorEnd.IndexOf("skip.Close(why != JobEnd.Fault);", StringComparison.Ordinal) < vendorEnd.IndexOf("_ending = true;", StringComparison.Ordinal),
            "clock settle: the drinks cart settles its clock before it marks itself ending, which would turn the settle away");
    }
}
