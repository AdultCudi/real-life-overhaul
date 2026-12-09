using System;
using RealLifeOverhaul.Family;

// Faults found in Scripts/Family and checked in its source (the game's side): a missed errand's handler that drops other errands must
// not run while the list is walked by index; the start gate for a child is the rule the arrival keeps; a wedding's refused tries and
// the in-laws' loan end with the booking and with the partner; and a car given to the partner is the player's again when the two part.
internal static partial class Program
{
    private static void FamilyLifeFixes()
    {
        string errands = MemberText(ModSource(@"Family\Errands.cs"), "public static void Tick(float now)");
        int scan = errands.IndexOf("Expired.Clear();", StringComparison.Ordinal), handler = errands.IndexOf("spec.Missed(e)", StringComparison.Ordinal);
        int scanEnd = errands.IndexOf("for (int i = 0; i < Expired.Count; i++)", StringComparison.Ordinal);
        Check(scan > 0 && scanEnd > scan && handler > scanEnd && !errands.Substring(scan, scanEnd - scan).Contains("Missed"),
            "family fix: a missed errand's handler (a cancelled wedding drops the flowers) runs after the expiry scan, never inside it, so the list is not indexed past its end");

        string children = ModSource(@"Family\Children.cs"), tests = ModSource(@"Family\Children.Tests.cs");
        Check(MemberText(children, "internal static bool HasSlot").Contains("Children.Count < FamilyBalance.MaxChildren") && MemberText(children, "public static bool CanTalk").Contains("HasSlot")
              && !MemberText(children, "public static bool CanTalk").Contains("AtHome()") && tests.Contains("if (!HasSlot)") && !tests.Contains("FamilyState.AtHome() >= FamilyBalance.MaxChildren"),
            "family fix: a pregnancy or an adoption starts only with a place left among the records, the rule the arrival keeps (a grown child still holds one)");

        string day = ModSource(@"Family\WeddingDay.cs"), planner = ModSource(@"Family\WeddingPlanner.cs"), state = ModSource(@"Family\FamilyState.cs");
        Check(MemberText(day, "public static void ResetStaging()").Contains("_stagingFailed = 0;") && MemberText(state, "public static void Reset()").Contains("WeddingDay.ResetStaging();")
              && MemberText(state, "public static void Load()").Contains("WeddingDay.ResetStaging();") && MemberText(planner, "private static DialogEntry Book(int deposit)").Contains("WeddingDay.ResetStaging();")
              && MemberText(planner, "public static void PutBack(WeddingPlan plan, int days)").Contains("WeddingDay.ResetStaging();")
              && MemberText(planner, "public static void Cancel(bool byChoice)").Contains("WeddingDay.ResetStaging();"),
            "family fix: a wedding's refused tries to stage the ceremony start again with a new booking, a day put back, a plan dropped, another save");

        string partner = MemberText(ModSource(@"Family\Partner.cs"), "public static void Part()"), relatives = MemberText(ModSource(@"Family\Relatives.cs"), "public static void EndInLaws(FamilySave s)");
        Check(partner.Contains("Relatives.EndInLaws(s);") && partner.IndexOf("Relatives.EndInLaws(s);", StringComparison.Ordinal) < partner.IndexOf("s.InLaws = false;", StringComparison.Ordinal)
              && relatives.Contains("FamilyState.MoneyIn(LoanAmount);") && relatives.Contains("s.InLawLoanDay = 0;") && relatives.Contains("s.InLawAsk = 0;") && relatives.Contains("s.InLawAskDay = 0;"),
            "family fix: when the two part, a loan to the in-laws still out is paid back at once and nothing they asked is left for the next partner's family");

        string car = ModSource(@"Family\PartnerCar.cs"), reset = MemberText(car, "public static void Reset(FamilySave s)"), back = MemberText(car, "private static void GiveBack(string id)");
        Check(reset.Contains("GiveBack(s.PCarId);") && reset.IndexOf("GiveBack(s.PCarId);", StringComparison.Ordinal) < reset.IndexOf("s.PCarId = null;", StringComparison.Ordinal)
              && back.Contains("Back(v);") && back.Contains("!GoingPublic.InSession") && back.Contains("Park(v)") && back.Contains("reallife_family_car_returned"),
            "family fix: the car given to the partner is made again and the player's when the two part, never in a Going Public session, and the player is told where");
    }
}
