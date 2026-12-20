using System;
using RealLifeOverhaul.Family;

// A child's coming and the save (Scripts/Family: Children.Arrival, ChildYearRules.CutShort). A birth was paid for and taken off
// the list of errands before the eight hours it takes, and the child came after them: a save written in those hours (the game
// writes one at 23:00) held the bill and no child, and the family waited for good, with no other child to be had. An adoption's
// home visit and the day the child is fetched stood the same way. Each now stays on the list until it is over, with what it
// costs and brings in one moment, and a save that was cut off in one is put right at the load with nothing charged again.
internal static partial class Program
{
    private static void ChildArrivals()
    {
        int before = _run, failedBefore = _failed;
        ChildCutShort();
        ChildArrivalOrder();
        ChildArrivalMend();
        Console.WriteLine("  a child's coming and the save: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    // Which saves are taken for one cut off in a step: every kind, every step, every list of errands.
    private static void ChildCutShort()
    {
        Check(ChildYearRules.CutShort(1, 10, true, false, false, false) == CutStep.Birth,
            "child's coming: a save with the birth begun, no birth on its list and no child is cut off in the birth");
        Check(ChildYearRules.CutShort(1, 10, true, true, false, false) == CutStep.None,
            "child's coming: a birth still on the list is the player's to go to, and is not finished for them");
        bool births = true, adoptions = true, alone = true, nothing = true;
        for (int step = -1; step <= 12; step++)
        {
            for (int list = 0; list < 8; list++)
            {
                bool birth = (list & 1) != 0, visit = (list & 2) != 0, meeting = (list & 4) != 0;
                CutStep born = step >= 10 && !birth ? CutStep.Birth : CutStep.None;
                births &= ChildYearRules.CutShort(1, step, true, birth, visit, meeting) == born
                          && ChildYearRules.CutShort(1, step, false, birth, visit, meeting) == born;
                CutStep adopted = step == 1 && !visit ? CutStep.HomeVisit : step == 3 && !meeting ? CutStep.Meeting : CutStep.None;
                adoptions &= ChildYearRules.CutShort(2, step, true, birth, visit, meeting) == adopted;
                alone &= ChildYearRules.CutShort(2, step, false, birth, visit, meeting) == CutStep.None;
                nothing &= ChildYearRules.CutShort(0, step, true, birth, visit, meeting) == CutStep.None
                           && ChildYearRules.CutShort(3, step, true, birth, visit, meeting) == CutStep.None;
            }
        }
        Check(births, "child's coming: a pregnancy is cut off only where the birth has begun and is not on the list, a couple that parted included");
        Check(adoptions, "child's coming: an adoption is cut off only in the home visit (step 1) or the meeting (step 3), each with its own errand gone");
        Check(alone, "child's coming: an adoption by two who have parted is left to end by itself");
        Check(nothing, "child's coming: with nothing under way there is nothing to finish");
    }

    // The order of things: the hours first, then the bill, the child and the list in one moment.
    private static void ChildArrivalOrder()
    {
        string arrival = SaveSource(@"Family\Children.Arrival.cs");
        string birth = MethodText(arrival, "public static void Birth(Errand errand)"), deliver = MethodText(arrival, "private static void Deliver(Errand errand)");
        string early = birth + deliver;
        Check(birth.Contains("Deliver(errand);") && !early.Contains("Errands.Remove(") && !early.Contains("FamilyTalk.") && !early.Contains("MoneyOut("),
            "child's coming: nothing of a birth is paid for or taken off the list before its hours have passed");
        Check(InOrder(deliver, "if (!FamilyState.S.Errands.Contains(errand))", "return;", "director.Pass(\"reallife_family_passage_birth\"",
                  "if (FamilyState.S.Errands.Contains(errand))", "Born(true);"),
            "child's coming: a birth gone to twice, or whose passage is refused while another runs, is settled once, by its errand on the list");
        string born = MethodText(arrival, "private static void Born(bool present)"), arrive = MethodText(arrival, "private static void Arrive(bool adopted, float age, bool present)");
        Check(InOrder(born, "FamilyTalk.Move(", "FamilyState.MoneyOut(", "Arrive(false, 0f, present);") && !born.Contains("Pass(") && !born.Contains("WhenFree(")
              && InOrder(arrive, "s.Children.Add(child);", "ClearProcess();") && Occurs(arrival, "\"reallife_transaction_family_clinic\"") == 3,
            "child's coming: the clinic's bill, the child and the end of the errand are one moment, and nothing else pays for a birth");
        string over = MethodText(arrival, "private static void ClearProcess()");
        Check(over.Contains("DropErrand(Errands.Birth);") && over.Contains("DropErrand(Errands.HomeVisit);") && over.Contains("DropErrand(Errands.AdoptMeet);"),
            "child's coming: what ends it takes its errands off the list");
        string missed = MethodText(arrival, "public static void BirthMissed(Errand errand)");
        Check(birth.Contains("errand.Number = 1;") && InOrder(missed, "if (FamilyState.S.PCarrier != 1 && errand.Number == 0)", "Born(false);", "return;", "Errands.Add(Errands.Birth, ",
                  "again.Number = 1;", "WhenFree(() => Deliver(again));"),
            "child's coming: the player's own birth, and one they were there for when the game was saved, is on the list again before it waits for them to be free");
        string visit = MethodText(arrival, "public static void HomeVisit(Errand errand)"), meet = MethodText(arrival, "public static void AdoptArrive(Errand errand)");
        Check(InOrder(visit, "director.Pass(\"reallife_family_passage_home_visit\"", "if (FamilyState.S.Errands.Remove(errand))", "Visited();") && Occurs(visit, "Errands.Remove(") == 1,
            "child's coming: the home visit leaves the list as it is done, not before its hour");
        Check(InOrder(meet, "director.Pass(\"reallife_family_passage_adopt\"", "if (FamilyState.S.Errands.Contains(errand))", "Met();") && !meet.Contains("Errands.Remove("),
            "child's coming: the day an adopted child is fetched leaves the list as the child comes, not before its hours");
    }

    // A save from before, or one written by a build that left a step half done.
    private static void ChildArrivalMend()
    {
        string arrival = SaveSource(@"Family\Children.Arrival.cs"), children = SaveSource(@"Family\Children.cs"), director = SaveSource(@"Family\FamilyDirector.cs");
        string mend = MethodText(arrival, "public static void Mend()");
        Check(InOrder(mend, "if (!Settings.FamilyChildren || FamilyState.Process == ProcessKind.None)", "ChildYearRules.CutShort(", "if (step == CutStep.None)", "return;",
                  "Arrive(false, 0f, true);", "Visited();", "Met();"),
            "child's coming: a step a save was cut off in is finished by the rule, and only then");
        Check(mend.Length > 0 && !mend.Contains("Born(") && !mend.Contains("FamilyTalk.") && !mend.Contains("MoneyOut("),
            "child's coming: finishing it charges nothing, as that save has the bill in it");
        Check(InOrder(director, "FamilyState.Load();", "Partner.Resync();", "Guarded(Children.Mend);", "_started = true;") && Occurs(director, "Children.Mend") == 1,
            "child's coming: it is finished once at a load, when the partner is known");
        string hourly = MethodText(children, "public static void Hourly(int day, int hour)"), timeline = MethodText(children, "private static void Timeline(int day)");
        Check(InOrder(hourly, "if (!Settings.FamilyChildren)", "return;", "Mend();", "Errands.Add(Errands.Birth, "),
            "child's coming: the hour finishes it too, so the option switched on after the load does");
        Check(hourly.Contains("s.PStep = " + ChildYearRules.BirthStep + ";") && timeline.Contains("s.PStep = " + ChildYearRules.MeetStep + ";")
              && MethodText(arrival, "private static void Filed()").Contains("s.PStep = " + ChildYearRules.VisitStep + ";")
              && SaveSource(@"Family\FamilyState.cs").Contains("enum ProcessKind { None = 0, Pregnancy = " + ChildYearRules.Pregnancy + ", Adoption = " + ChildYearRules.Adoption + " }"),
            "child's coming: the steps and kinds the rule knows are the ones family life writes in the save");
    }
}
