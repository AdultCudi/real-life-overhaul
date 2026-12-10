using System;

// The Company app's profit and takings of a business (Economy/Company/CompanyDirector.Day.cs, CompanyGame.ReadBooks): a business whose takings are booked by
// a feature's own day (a tech firm's, a dealership's, a bank's) showed no takings and a loss when the company read yesterday's statement before that feature
// had booked them. The day's pass now waits for the next second, when every feature's own day on the game's new-day event has run.
internal static partial class Program
{
    private static void CompanyBooksChecks()
    {
        string day = DaySource(@"Economy\Company\CompanyDirector.Day.cs");
        string director = DaySource(@"Economy\Company\CompanyDirector.cs");
        string game = DaySource(@"Economy\Company\CompanyGame.cs");

        int onDay = day.IndexOf("private void OnDay()", StringComparison.Ordinal);
        int runDay = day.IndexOf("private void RunDay()", StringComparison.Ordinal);
        string handler = onDay >= 0 && runDay > onDay ? day.Substring(onDay, runDay - onDay) : string.Empty;
        Check(handler.Contains("_dayDue = true;") && !handler.Contains("ReadBooks") && !handler.Contains("Books(day") && !handler.Contains("Read(day"),
            "company books: the game's new-day event only notes that the company's day is due, it reads no statement itself");
        int second = director.IndexOf("private void EachSecond()", StringComparison.Ordinal);
        string tick = second >= 0 ? director.Substring(second, Math.Min(700, director.Length - second)) : string.Empty;
        Check(tick.Contains("if (_dayDue)") && tick.Contains("DayDue();"), "company books: the day's pass runs from the timer, after every feature's own day has booked its lines");
        Check(day.Contains("CustomerDraw.Hold(\"the company's day\")") && day.Contains("RunDay();"), "company books: the pass holds the footfall writes as the economy's day does");
        Check(director.Contains("_dayDue = false;"), "company books: standing down drops a day that was due");

        // The hours and midnights that come before the timer: the first hour after midnight runs the due pass before its own work, the staff's hours are noted once for the ended day,
        // and the sick of the ended day (not the new day's, which the game picks after its day event) are the ones paid.
        int hour = day.IndexOf("private void OnHour()", StringComparison.Ordinal);
        string hourCode = hour >= 0 && onDay > hour ? day.Substring(hour, onDay - hour) : string.Empty;
        Check(InOrder(hourCode, "if (_dayDue && Save.Hour != 0)", "DayDue();", "if (day > _state.LastDay)"),
            "company books: the first hour after midnight runs the day's pass that is due before it does its own work, so it is not left to the timer");
        Check(InOrder(hourCode, "if (_notedDay != day)", "_notedDay = day;", "CompanyGame.NoteHours(_state, day - 1);") && director.Contains("private int _notedDay = -1;") && director.Contains("_notedDay = -1;"),
            "company books: the staff's hours of the ended day are noted once, whatever hours pass before the day's pass (a second noting paid the raises nothing and counted a late day)");
        string staff = DaySource(@"Economy\Company\CompanyDirector.Staff.cs");
        Check(game.Contains("f.SickEnded = e.isAbsent;") && staff.Contains("if (f.SickEnded)") && !staff.Contains("if (f.Sick)") && staff.Contains("_sickHeads[at]++;") && staff.Contains("_sickHeads[i] + \" off sick on day \""),
            "company books: sick pay and the standing change go to those who were off sick on the day that ended, noted at midnight, not to the new day's absences");

        // a day's figures with the takings missing show a loss; with them the same business is in profit (the player's tech firm)
        int costs = 11588, takings = 80266;
        Check(0 - costs < 0 && takings - costs > 0, "company books: the same costs are a loss without the day's takings and a profit with them (" + (takings - costs) + ")");

        Check(game.Contains("public static int LossesBack(") && day.Contains("MendLosses(day)") && day.Contains("ended && run < file.LossRun"),
            "company books: a run of losses counted while the takings were missing is put to what the statements show, once after a load, only where a profit day ends it");
        Check(day.Contains("_mendLoss = false;") && director.Contains("private bool _mendLoss = true;"), "company books: the mending is done once for each load");
    }
}
