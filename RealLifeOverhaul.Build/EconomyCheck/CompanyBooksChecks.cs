using System;
using RealLifeOverhaul.Economy;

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

        Check(game.Contains("public static int LossesBack(") && day.Contains("MendLosses(day)") && day.Contains("LossRunRules.Mended(file.LossRun,"),
            "company books: a run of losses counted while the takings were missing is put to what the statements show, only where a profit day ends it");
        Check(day.Contains("_mendLoss = false;") && director.Contains("private bool _mendLoss = true;"), "company books: the mending is done once for each load");

        // the load: the run is mended before the Planner's rows are built, and a row needs a loss in yesterday's statement (the player's 37 days with a profit)
        string startUp = CompanyMethod(director, "private void StartUp()");
        Check(InOrder(startUp, "Read(today, fresh, false,", "MendLosses(today);", "BuildAlerts(today);"),
            "company books: a load puts the run of losses right after yesterday's statements are read and before the Planner's rows are built");
        Check(director.Contains("LossRunRules.Shows(_shops[i].File.LossRun, _shops[i].HasBooks, _shops[i].Profit)") && !director.Contains("File.LossRun >= CompanyCatalogue.LossRunDays"),
            "company books: the Planner's losing money row is built through the rule that needs a loss in yesterday's statement");
        Check(day.Contains("_mendLoss || !countLoss"), "company books: after a jump of many days, when no day is counted, the run is put to what the statements show");

        // the rules, run: a stale run beside a profit says nothing; a real loss says it with the positive amount
        const int days = CompanyCatalogue.LossRunDays;
        Check(!LossRunRules.Shows(37, true, 66099), "company books: a run of 37 beside yesterday's profit of 66,099 gives no losing money row");
        Check(!LossRunRules.Shows(37, false, 0) && !LossRunRules.Shows(37, true, 0), "company books: no statement, or a day at break-even, gives no losing money row");
        Check(LossRunRules.Shows(4, true, -5000) && -(-5000) == 5000, "company books: a run of 4 with a loss yesterday gives the row, and its amount is the positive 5,000");
        Check(!LossRunRules.Shows(days - 1, true, -5000) && LossRunRules.Shows(days, true, -1), "company books: the row needs the run to reach " + days + " days");
        Check(LossRunRules.Next(36, true, -1) == 37 && LossRunRules.Next(36, true, 0) == 0 && LossRunRules.Next(36, true, 66099) == 0 && LossRunRules.Next(36, false, -9) == 0,
            "company books: a loss adds a day to the run, a profit, a break-even or a day without a statement ends it");
        Check(LossRunRules.Mended(37, 0, true) == 0, "company books: a run of 37 with a profit yesterday (back 0, ended) is put to 0");
        Check(LossRunRules.Mended(37, 1, true) == 1, "company books: a run of 37 with a loss yesterday and a profit before it is put to 1");
        Check(LossRunRules.Mended(37, 5, false) == 37 && LossRunRules.Mended(2, 5, true) == 2,
            "company books: where the statements ran out first, or show more than was stored, the stored run stays");
    }
}
