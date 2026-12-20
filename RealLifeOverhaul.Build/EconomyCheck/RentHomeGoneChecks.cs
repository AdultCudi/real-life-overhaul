using System;
using RealLifeOverhaul.Roommates;

// A roommate's last week when the home is given up on a rent day (Scripts/Home/Roommates: RoommateState.Reckon and
// RoommateDirector.RentDue). Between midnight's round and the rent hour the home was gone, and the rent hour took it for one
// that lets for nothing: the week's figure became 0 and the rent day moved on, so nothing was paid for the week as they left.
internal static partial class Program
{
    private static void RentHomeGone()
    {
        int before = _run, failedBefore = _failed;
        RoommateState s = RoommateLiving();   // moved in on day 20 at 315 a week: the first rent day is 27
        bool reckoned = s.Reckon(false, false, 0);
        Check(!reckoned && s.Weekly == 315 && s.LastRentDay == 20 && s.RentDay == 27,
            "roommate, home gone: a rent day with no home reckons nothing and leaves the week, its figure and its day as they were");
        Check(RoommateRules.FinalRent(s.Weekly, 28 - s.LastRentDay) == 315, "roommate, home gone: the next day's round, as they leave, has the whole week to pay");
        Check(s.Reckon(true, false, 420) && s.Weekly == 420 && s.LastRentDay == 20 && s.RentDay == 27,
            "roommate, home gone: one who moved along pays the week that waited, at what the home they share now comes to");
        bool lodger = s.Reckon(true, true, 280) && s.Lodger && s.Weekly == 280;
        Check(lodger && !s.Reckon(false, false, 0) && s.Lodger && s.Weekly == 280, "roommate, home gone: a lodger whose home was sold pays the last days as a lodger");
        Check(s.Reckon(true, false, 0) && s.Weekly == 0 && !s.Lodger && RoommateRules.FinalRent(s.Weekly, 5) == 0,
            "roommate, home gone: a home that lets for nothing is still a home, and its week is owed by nobody");

        string life = SaveSource(@"Home\Roommates\RoommateDirector.Life.cs");
        string due = MethodText(life, "private bool RentDue(int rentDay, bool forceShort)"), hourly = MethodText(life, "private void Hourly(int day, int hour, int stamp)");
        Check(InOrder(due, "RoommateGame.HomeAt(s.HomeStreet, s.HomeNumber)", "if (!s.Reckon(home != null, owned, RoommateRules.Weekly(perDay, m.SharePct)))", "return false;",
                  "s.LastRentDay = rentDay;") && !due.Contains("s.Weekly =") && !due.Contains("s.Lodger ="),
            "roommate, home gone: the rent day asks the home first, and moves on only once the week is reckoned");
        Check(InOrder(hourly, "if (!RentDue(s.RentDay, false))", "break;")
              && MethodText(life, "private void End(EndWhy why, int day)").Contains("RoommateRules.FinalRent(s.Weekly, day - s.LastRentDay)"),
            "roommate, home gone: the hour leaves the week to the day's round, which pays it as they go");
        Console.WriteLine("  a roommate's last week: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }
}
