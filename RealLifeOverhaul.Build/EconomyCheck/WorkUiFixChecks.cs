using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Ui;

// The work screens' slips of the 45th review: a week index the job's page read one day off, an application's steps ticked
// that never came, a month named a month early, the stepper of an offer built from the wrong applicant, a crew brief that opened
// on the wrong centre, a confirm box with its figures left bare, buttons that said nothing at the cap of ads and searches, and a
// business chip the page no longer has.
internal static partial class Program
{
    private static void WorkUiFixes()
    {
        WkWeekOfJob();
        WkApplicationSteps();
        WkStaleChip();
        WkWorkScreenSources();
    }

    // The job's week is (day - 1) / 7, as ProRules.Worked stores it: read the same way, the seventh, fourteenth ... day still shows the week's hours.
    private static void WkWeekOfJob()
    {
        var j = new Job { Hired = 1 };
        bool same = true;
        for (int day = 1; day <= 60; day++)
        {
            ProRules.Worked(j, day, 60);
            same &= j.WeekOf == ProRules.WeekOf(day);
        }
        Check(same && ProRules.WeekOf(1) == 0 && ProRules.WeekOf(7) == 0 && ProRules.WeekOf(8) == 1 && ProRules.WeekOf(14) == 1 && ProRules.WeekOf(15) == 2,
            "work screens: a job's week is Monday to Sunday (day 1 a Monday), the week the page reads is the week Worked stores, on the seventh day too");
        var w = new Job { Hired = 1 };
        ProRules.Worked(w, 6, 100);
        ProRules.Worked(w, 7, 100);
        Check(w.WeekOf == ProRules.WeekOf(7) && w.WeekMinutes == 200, "work screens: the seventh day's minutes join the week's, which the page then shows as 200 and not 0");
    }

    // An ended application keeps no stage for the interview or the offer: its steps are read from the interview day and the pay it was given.
    private static void WkApplicationSteps()
    {
        var sent = new Application { Stage = (int)ApplyStep.Sent };
        var rejectedFromSent = new Application { Stage = (int)ApplyStep.Rejected };
        var withdrawn = new Application { Stage = (int)ApplyStep.Withdrawn };
        var closed = new Application { Stage = (int)ApplyStep.Closed };
        Check(!ProRules.Interviewed(sent) && !ProRules.WasOffered(sent) && !ProRules.Interviewed(rejectedFromSent) && !ProRules.WasOffered(rejectedFromSent)
              && !ProRules.Interviewed(withdrawn) && !ProRules.WasOffered(withdrawn) && !ProRules.Interviewed(closed) && !ProRules.WasOffered(closed),
            "work screens: an application turned down, withdrawn or closed straight from Sent shows neither Interview nor Offer as met");
        var interview = new Application { Stage = (int)ApplyStep.Interview, InterviewDay = 9 };
        var offered = new Application { Stage = (int)ApplyStep.Offered, InterviewDay = 9, Offer = 1500 };
        var accepted = new Application { Stage = (int)ApplyStep.Accepted, InterviewDay = 9, Offer = 1500 };
        Check(ProRules.Interviewed(interview) && !ProRules.WasOffered(interview) && ProRules.Interviewed(offered) && ProRules.WasOffered(offered)
              && ProRules.Interviewed(accepted) && ProRules.WasOffered(accepted),
            "work screens: a live application shows the steps its stage has reached");
        var declined = new Application { Stage = (int)ApplyStep.Declined, InterviewDay = 9, Offer = 1500 };
        var lapsedAfterInterview = new Application { Stage = (int)ApplyStep.Lapsed, InterviewDay = 9 };
        var rejectedAfterInterview = new Application { Stage = (int)ApplyStep.Rejected, InterviewDay = 9 };
        Check(ProRules.Interviewed(declined) && ProRules.WasOffered(declined) && ProRules.Interviewed(lapsedAfterInterview) && !ProRules.WasOffered(lapsedAfterInterview)
              && ProRules.Interviewed(rejectedAfterInterview) && !ProRules.WasOffered(rejectedAfterInterview),
            "work screens: an ended application still shows the interview it had and the offer it was given, and no step it never reached");
    }

    // A chip the page no longer has (the last person of a business left the team) is All: the rows, the ticks and the page's scope say the same.
    private static void WkStaleChip()
    {
        var t = new WorkTab { Chips = new[] { "Harbour", "Pine" } };
        for (int i = 0; i < 4; i++)
        {
            t.Rows.Add(new WorkRow { Id = i + 1, Name = "Row " + (i + 1), Group = i % 2 });
        }
        var v = new WorkView { Filter = 3 };
        Check(WorkTabPages.ChosenChip(t, v) == 0 && WorkTabPages.ChosenChip(t, new WorkView { Filter = -1 }) == 0 && WorkTabPages.ChosenChip(t, new WorkView { Filter = 2 }) == 2
              && WorkTabPages.ChosenChip(t, new WorkView { Filter = 0 }) == 0,
            "work screens: a filter chip past the last one the page has is All, one it has is kept");
        WorkRow shown = WorkTabPages.ChosenRow(t, v);
        t.Chips = new[] { "Harbour" };
        WorkRow wide = WorkTabPages.ChosenRow(t, new WorkView { Filter = 2 });
        WorkRow narrow = WorkTabPages.ChosenRow(t, new WorkView { Filter = 1 });
        Check(shown != null && shown.Id == 1 && wide != null && wide.Id == 1 && narrow != null && narrow.Id == 1 && WorkTabPages.ChosenRow(t, new WorkView { Filter = 1, Row = 1 }).Id == 3,
            "work screens: with the stale chip the table lists every row, as All does, and not only the last business's");
    }

    // The slips that live in the screens' game side: pinned by the code, as the screens cannot be run here.
    private static void WkWorkScreenSources()
    {
        string campus = ModSource(@"Ui\Work\CampusLive.cs");
        Check(campus.Contains("RealLifeOverhaul.Calendar.CalendarText.Month(inYear)") && !campus.Contains("MonthKeys") && !campus.Contains("inYear - 1"),
            "work screens: the Studying diary names its month from the calendar's own maker, by the month's place in the year counted from 0");
        string career = ModSource(@"Ui\Work\CareerLive.cs");
        Check(career.Contains("j.WeekOf == ProRules.WeekOf(day)") && !career.Contains("day / 7") && career.Contains("ProRules.Interviewed(a)") && career.Contains("ProRules.WasOffered(a)"),
            "work screens: the My job page reads the week and an application's steps through the rules");
        string key = MemberText(career, "private int MetresOf(");
        Check(key.Contains("o.Street.GetHashCode()") && !key.Contains("o.Id") && key.Contains("metres >= 0"),
            "work screens: the distance of a post is kept by its address and the home, never by a post number a loaded save issues again, and a failed lookup is not kept");
        string manage = ModSource(@"Ui\Work\CareerLive.Manage.cs");
        string life = ModSource(@"Careers\CareerApp.Life.cs");
        string text = ModSource(@"Careers\CareersText.cs");
        Check(manage.Contains("\"reallife_life_confirm_retire_body\".Localize(CareersText.RetireFigures())") && life.Contains("\"reallife_life_confirm_retire_body\".Localize(CareersText.RetireFigures())")
              && text.Contains("age = LifeRules.RetireAge") && text.Contains("cut = Percent(LifeRules.EarlyCutBp / 100)"),
            "work screens: both retire questions take the pension age and the cut from one maker, so neither shows them bare");
        string roles = ModSource(@"Ui\Work\RolesLive.cs");
        string crew = MemberText(roles, "private static void CrewCentre(");
        Check(crew.Contains("infra.Centres[i].Place == place") && crew.Contains("view.Set(4, i)") && !crew.Contains("view.Set(2") && !MemberText(roles, "private void ApplyPick(").Contains("view.Set(2"),
            "work screens: a crew brief opens on the data centre asked for (the crew band's own stepper), and leaves the search firm's stepper alone");
        string applicants = MemberText(ModSource(@"Ui\Work\RolesLive.People.cs"), "private WorkTab Applicants(");
        Check(applicants.Contains("WorkTabPages.ChosenRow(t, view)") && applicants.Contains("starts[chosenAt]") && !applicants.Contains("t.Amounts.Count == 0"),
            "work screens: the offer stepper starts from the chosen applicant's ask, not the first one's");
        string director = ModSource(@"Tech\TechDirector.Hiring.cs");
        string post = MemberText(director, "internal bool PostAd(");
        string search = MemberText(director, "internal bool StartSearch(");
        Check(post.Contains("AdRefusal() != null") && search.Contains("SearchRefusal() != null") && director.Contains("AdsOpen() >= HiringCatalogue.AdsMost")
              && director.Contains("SearchesOpen() >= HiringCatalogue.SearchesMost") && roles.Contains("d.AdRefusal()") && ModSource(@"Ui\Work\RolesLive.People.cs").Contains("d.SearchRefusal()"),
            "work screens: Post the ad, New ad and Brief the firm are drawn off with their reason at the cap of ads and of searches, by the same count the director goes by");
    }
}
