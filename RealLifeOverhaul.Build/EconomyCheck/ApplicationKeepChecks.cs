using System;
using System.Collections.Generic;
using RealLifeOverhaul.Careers;

// The applications the game and its save keep (Scripts/Careers/Work: WorkFile.Remember and Trim, WorkStore): at most
// WorkFile.ApplicationsMost, the oldest that is over let go first, a no still barring its post only when nothing else can go,
// and a live one never. The save cut the list by its place in it, and a search firm's offer was put on the list without
// letting an old one go: from the twenty-fifth application on the newest was not written, so an offer taken, with the notice
// given for it, was gone after a load and the notice ended in no job at all.
internal static partial class Program
{
    private static void ApplicationsKept()
    {
        int before = _run, failedBefore = _failed;
        ApplicationTrim();
        ApplicationLines();
        ApplicationAdders();
        Console.WriteLine("  applications kept: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    // An application told apart by its number, to a post of a profession the save's line knows.
    private static Application ApplicationMade(int id, ApplyStep step, int day, int refused = -1)
    {
        var a = new Application { Day = day, Stage = (int)step, Refused = refused };
        a.Post.Id = id;
        a.Post.Prof = ProCatalogue.Developer;
        a.Post.Employer = "Employer " + id;
        return a;
    }

    private static Application ApplicationIn(List<Application> list, int id) => list.Find(x => x.Post.Id == id);

    // Which ones go, and in what order.
    private static void ApplicationTrim()
    {
        const int most = WorkFile.ApplicationsMost, today = 100;
        // over, a no still barring its post, over, and the rest waiting for an answer: two too many
        var list = new List<Application>
        {
            ApplicationMade(1, ApplyStep.Lapsed, 60), ApplicationMade(2, ApplyStep.Rejected, 90, today - 1), ApplicationMade(3, ApplyStep.Withdrawn, 95)
        };
        for (int i = 0; i < most - 1; i++)
        {
            list.Add(ApplicationMade(10 + i, ApplyStep.Sent, 99));
        }
        WorkFile.Trim(list, today);
        Check(list.Count == most && list[0].Post.Id == 2 && list[1].Post.Id == 10,
            "applications: the oldest that are over go first, and a no still barring its post stays while others can go");

        list = new List<Application> { ApplicationMade(1, ApplyStep.Rejected, 90, today - 1), ApplicationMade(2, ApplyStep.Rejected, 70, today - ProRules.ReapplyDays) };
        for (int i = 0; i < most - 1; i++)
        {
            list.Add(ApplicationMade(10 + i, ApplyStep.Interview, 99));
        }
        WorkFile.Trim(list, today);
        Check(list.Count == most && ApplicationIn(list, 1) != null && ApplicationIn(list, 2) == null, "applications: a no whose wait has run out counts as over");

        // the job accepted is the oldest of all, and every other is a no that still bars its post
        list = new List<Application> { ApplicationMade(1, ApplyStep.Accepted, 90) };
        for (int i = 0; i < most; i++)
        {
            list.Add(ApplicationMade(10 + i, ApplyStep.Rejected, 95, today - 1));
        }
        WorkFile.Trim(list, today);
        Check(list.Count == most && list[0].Post.Id == 1 && list[1].Post.Id == 11,
            "applications: with nothing else to let go the oldest no goes, and a job accepted stays though it is older still");

        list = new List<Application>();
        for (int i = 0; i < most + 2; i++)
        {
            list.Add(ApplicationMade(10 + i, ApplyStep.Offered, 99));
        }
        WorkFile.Trim(list, today);
        Check(list.Count == most + 2, "applications: live ones are never let go, however many there are");

        var w = new WorkFile();
        for (int i = 0; i < most; i++)
        {
            w.Remember(ApplicationMade(10 + i, ApplyStep.Declined, 99), today);
        }
        bool within = w.Applications.Count == most && w.Applications[0].Post.Id == 10;
        w.Remember(ApplicationMade(500, ApplyStep.Offered, today), today);
        Check(within && w.Applications.Count == most && w.Applications[0].Post.Id == 11 && w.Applications[most - 1].Post.Id == 500,
            "applications: none goes while there is room, and a new one past it takes the place of the oldest");
    }

    // The save's line, with a list that nobody has cut.
    private static void ApplicationLines()
    {
        const int most = WorkFile.ApplicationsMost;
        var s = new StudyFile();
        WorkFile w = s.Work;
        w.LastDay = 100;
        for (int i = 0; i < most; i++)
        {
            w.Applications.Add(ApplicationMade(1 + i, ApplyStep.Lapsed, 10 + i));
        }
        Application taken = ApplicationMade(500, ApplyStep.Accepted, 99), offered = ApplicationMade(501, ApplyStep.Offered, 100);
        taken.Offer = 9000;
        taken.StartDay = 107;
        offered.Lapse = 103;
        w.Applications.Add(taken);
        w.Applications.Add(offered);
        string line = CareersStore.Write(s);
        StudyFile back = CareersStore.Read(line, out int version);
        List<Application> read = back.Work.Applications;
        Application start = ApplicationIn(read, 500), answer = ApplicationIn(read, 501);
        Check(start != null && start.At == ApplyStep.Accepted && start.StartDay == 107 && start.Offer == 9000
              && answer != null && answer.At == ApplyStep.Offered && answer.Lapse == 103,
            "applications: a job accepted and an offer to answer survive a save and a load behind " + most + " old applications");
        Check(read.Count == most && ApplicationIn(read, 1) == null && ApplicationIn(read, 2) == null && read[0].Post.Id == 3,
            "applications: the save keeps no more than " + most + ", the oldest that are over left out and the rest in their order");
        Check(w.Applications.Count == most + 2 && w.Applications[0].Post.Id == 1 && CareersStore.Write(back) == line,
            "applications: a save changes nothing in the list in play, and the line reads back the same");

        var many = new StudyFile();
        for (int i = 0; i < most + 2; i++)
        {
            many.Work.Applications.Add(ApplicationMade(1 + i, i % 2 == 0 ? ApplyStep.Offered : ApplyStep.Sent, 100));
        }
        many.Work.Applications.Add(ApplicationMade(90, ApplyStep.Lapsed, 100));
        read = CareersStore.Read(CareersStore.Write(many), out version).Work.Applications;
        Check(read.Count == most + 2 && ApplicationIn(read, 90) == null && ApplicationIn(read, most + 2) != null,
            "applications: more live ones than the save's room are all written and all read");
    }

    // Every path that makes an application goes through the rule.
    private static void ApplicationAdders()
    {
        string apply = MethodText(SaveSource(@"Careers\CareersDirector.Applying.cs"), "public string Apply(int opening)");
        string approach = MethodText(SaveSource(@"Careers\CareersDirector.Life.cs"), "private void Approach(Job j, int day, bool force = false)");
        Check(apply.Contains("w.Remember(a, day);") && approach.Contains("w.Remember(a, day);"),
            "applications: one sent by the player and one a search firm brings let old ones go by the same rule");
        var others = new List<string>();
        foreach (string path in System.IO.Directory.GetFiles(ModPath("Careers"), "*.cs", System.IO.SearchOption.AllDirectories))
        {
            string name = System.IO.Path.GetFileName(path);
            if (name != "WorkModel.cs" && name != "WorkStore.cs" && System.IO.File.ReadAllText(path).Contains("Applications.Add("))
            {
                others.Add(name);
            }
        }
        Check(others.Count == 0, "applications: nothing puts one on the list past the rule (" + string.Join(", ", others) + ")");
    }
}
