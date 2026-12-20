using System;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Dynasty;

// The family's children at university when a new head takes over (Scripts/Dynasty/DynastyStudy.HandOver). Every record was
// wiped, whoever the heir was, while the children stayed in the family: a degree paid for never finished, and the next day
// each grown child was offered university again at the full fee, those who had a degree or had turned it down included.
internal static partial class Program
{
    private static void HeirStudies()
    {
        int before = _run, failedBefore = _failed;
        HeirStudyChild();
        HeirStudyPartner();
        HeirStudyUnfinished();
        Console.WriteLine("  the children at university at a handover: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    // A family of four at university: a graduate who will be the heir, one whose degree is paid for and under way, another
    // graduate and one who said no.
    private static StudyFile HeirStudyFile()
    {
        var f = new StudyFile();
        f.Children.Add(new ChildStudy { Name = "Tom", Course = StudyCatalogue.Law, Stage = (int)ChildStep.Graduated, Start = 100, End = 220, Paid = 900, Grade = 3 });
        f.Children.Add(new ChildStudy { Name = "Ann", Course = StudyCatalogue.DataScience, Stage = (int)ChildStep.Studying, Start = 350, End = 470, Paid = 8000 });
        f.Children.Add(new ChildStudy { Name = "Max", Course = StudyCatalogue.Finance, Stage = (int)ChildStep.Graduated, Start = 110, End = 230, Paid = 7000, Grade = 2 });
        f.Children.Add(new ChildStudy { Name = "Ivy", Course = StudyCatalogue.Business, Stage = (int)ChildStep.Declined, Start = 360 });
        return f;
    }

    private static ChildStudy HeirStudyOf(StudyFile f, string name) => f.Children.Find(c => c.Name == name);

    // Ann's degree under way, as it was paid for.
    private static bool HeirStudyRuns(StudyFile f)
    {
        ChildStudy ann = HeirStudyOf(f, "Ann");
        return ann != null && ann.At == ChildStep.Studying && ann.Course == StudyCatalogue.DataScience && ann.Start == 350 && ann.End == 470 && ann.Paid == 8000;
    }

    // Max's degree and Ivy's no, which keep either from being offered university again.
    private static bool HeirStudySettled(StudyFile f)
    {
        ChildStudy max = HeirStudyOf(f, "Max"), ivy = HeirStudyOf(f, "Ivy");
        return max != null && max.At == ChildStep.Graduated && max.Grade == 2 && max.End == 230 && ivy != null && ivy.At == ChildStep.Declined;
    }

    // A child takes over.
    private static void HeirStudyChild()
    {
        StudyFile f = HeirStudyFile();
        DynastyStudy.HandOver(f, "Tom", 500, 400);
        Check(HeirStudyOf(f, "Tom") == null && f.Children.Count == 3 && f.Holds(StudyCatalogue.Law) && f.GradeOf(StudyCatalogue.Law) == 3,
            "heir's study: a child who takes over leaves the list of children at university, with their own degree in hand");
        Check(HeirStudyRuns(f), "heir's study: a brother's or sister's degree under way runs on to its day, paid for as it was");
        Check(HeirStudySettled(f), "heir's study: a brother or sister who graduated or said no is on record still, so university is not offered them again");
        StudyFile back = CareersStore.Read(CareersStore.Write(f), out int version);
        Check(back.Children.Count == 3 && HeirStudyRuns(back) && HeirStudySettled(back) && !back.Holds(StudyCatalogue.Finance),
            "heir's study: they come back from the save after the handover, and none of their degrees is the heir's");
    }

    // A partner, a relative or a friend takes over: every child stays the family's.
    private static void HeirStudyPartner()
    {
        StudyFile f = HeirStudyFile();
        DynastyStudy.HandOver(f, "Nadia Haddad", 250, 400);
        ChildStudy tom = HeirStudyOf(f, "Tom");
        Check(f.Children.Count == 4 && tom != null && tom.At == ChildStep.Graduated && tom.Grade == 3 && HeirStudyRuns(f) && HeirStudySettled(f) && f.Results.Count == 0,
            "heir's study: with no child as the heir every record stays as it is, and no child's degree passes to the heir");
        var none = new StudyFile();
        DynastyStudy.HandOver(none, "Tom", 500, 400);
        Check(none.Children.Count == 0 && none.Results.Count == 0, "heir's study: a family with nobody at university hands over as before");
    }

    // The heir's own degree was not finished.
    private static void HeirStudyUnfinished()
    {
        StudyFile f = HeirStudyFile();
        DynastyStudy.HandOver(f, "Ann", 500, 400);
        Check(HeirStudyOf(f, "Ann") == null && !f.Holds(StudyCatalogue.DataScience) && HeirStudyOf(f, "Tom") != null && HeirStudySettled(f),
            "heir's study: an heir still at university takes no degree with them, and only their own record goes");
    }
}
