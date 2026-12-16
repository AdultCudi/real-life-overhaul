using System;
using System.Diagnostics;
using RealLifeOverhaul.Ledger;

// The City Ledger's edition written again and the Going Public state it holds (Scripts/Ledger: LedgerRules.Since,
// LedgerDirector, LedgerDirector.Share): a reprint of today's edition takes the market news the first print of the day took,
// not the oldest news again, and the paper standing down forgets what a session held, so another save loaded in the same run
// does not meet it; the morning's edition waits for the city's own paper, after a night slept past seven too. Run by --ledgerstories.
internal static partial class Program
{
    private static void LedgerReprintChecks()
    {
        var watch = Stopwatch.StartNew();
        int before = _run, failedBefore = _failed;
        ReprintWindow();
        ReprintForgets();
        ReprintWaits();
        Console.WriteLine("  the City Ledger's reprint and what a session held: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    private static void ReprintWindow()
    {
        int back = LedgerCatalogue.MarketNewsDays;
        Check(LedgerRules.Since(null, 20, -1, -1) == 20 - back, "ledger reprint: with no edition before it, a paper takes the news of the days back the catalogue allows");
        Check(LedgerRules.Since(new LedgerEdition { Day = 19 }, 20, -1, -1) == 19, "ledger reprint: the first print of a day takes the news since the edition before it");
        Check(LedgerRules.Since(new LedgerEdition { Day = 20 - back - 3 }, 20, -1, -1) == 20 - back, "ledger reprint: after a long gap it reaches back no further than the catalogue allows");
        int first = LedgerRules.Since(new LedgerEdition { Day = 19 }, 20, -1, -1);
        Check(LedgerRules.Since(new LedgerEdition { Day = 20 }, 20, 20, first) == 19, "ledger reprint: today's edition written again keeps the first print's window, not four days back");
        Check(LedgerRules.Since(new LedgerEdition { Day = 20 }, 20, 20, 17) == 17, "ledger reprint: whatever window the first print took is the one kept");
        Check(LedgerRules.Since(new LedgerEdition { Day = 20 }, 20, -1, -1) == 20 - back && LedgerRules.Since(new LedgerEdition { Day = 20 }, 20, 19, 18) == 20 - back,
            "ledger reprint: after a load, which forgot the first print, it falls back to the catalogue's days");
        Check(LedgerRules.Since(new LedgerEdition { Day = 20 }, 21, 20, 19) == 20, "ledger reprint: the next day's first print follows today's edition, not the window kept");
    }

    private static void ReprintWaits()
    {
        int round = LedgerCatalogue.DeliveryHour, looks = LedgerCatalogue.PaperLooks;
        bool before = true, through = true, late = true, most = true;
        for (int look = 0; look < looks * 3; look++)
        {
            before &= LedgerRules.Waits(20, round - 1, 20, look) && LedgerRules.Waits(20, 0, 19, look);
            through &= LedgerRules.Waits(20, round, 19, look) && !LedgerRules.Waits(20, round, 20, look);
            late &= LedgerRules.Waits(20, 10, 19, look) == look < looks && !LedgerRules.Waits(20, 10, 20, look);
            most &= LedgerRules.Waits(20, 23, 0, look) == look < looks;
        }
        Check(before, "ledger edition: none is written before the round's hour");
        Check(through, "ledger edition: through the round's hour it waits for the city's own paper, and is written once that is out");
        Check(late && most && looks >= 5 && looks <= 30,
            "ledger edition: first due past that hour (a night slept past seven) it still waits a few looks for the city's paper, and is written without it only where none comes");
        string director = ModSource(@"Ledger\LedgerDirector.cs"), share = ModSource(@"Ledger\LedgerDirector.Share.cs"), waiting = MemberText(director, "private bool Waiting(int day, int hour)");
        Check(director.Contains("if (!Waiting(day, hour))") && MemberText(share, "private void GuestPieces(int day, int hour)").Contains("if (Waiting(day, hour))")
              && waiting.Contains("_waitLooks = 0;") && MemberText(director, "private void StandDown(bool keep)").Contains("_waitDay = -1;") && waiting.Contains("LedgerRules.Waits(day, hour, ") && waiting.Contains("_waitLooks += waits && hour > LedgerCatalogue.DeliveryHour ? 1 : 0;"),
            "ledger edition: the player's own edition and a guest's pieces for the host's wait by the same rule, counted afresh each day");
    }

    private static void ReprintForgets()
    {
        string share = ModSource(@"Ledger\LedgerDirector.Share.cs");
        string director = ModSource(@"Ledger\LedgerDirector.cs");
        string reset = MemberText(share, "private void ShareReset()");
        bool all = true;
        foreach (string field in new[] { "_hostEdition = false", "_ownToday = null", "_guestPieces.Clear()", "_taken.Clear()", "_guestPiecesDay = _sentPiecesDay = -1", "_reprintAt = -1f" })
        {
            all &= reset.Contains(field);
        }
        Check(all, "ledger reprint: the session's state (the host's edition, the guest's own, the guests' pieces, the days, the wait) is forgotten together");
        string stand = MemberText(director, "private void StandDown(bool keep)");
        int guard = stand.IndexOf("if (!keep)", StringComparison.Ordinal);
        Check(guard > 0 && stand.IndexOf("ShareReset();", StringComparison.Ordinal) > guard && stand.IndexOf("_sinceFor = _sinceDay = -1;", StringComparison.Ordinal) > guard,
            "ledger reprint: the paper leaving its save forgets the session's state and the window of its last print; a stop of the same save keeps them (a guest's own edition is still to come back)");
    }
}
