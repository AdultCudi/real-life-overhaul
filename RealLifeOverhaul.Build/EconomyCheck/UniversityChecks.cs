using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Fame;
using RealLifeOverhaul.Schools;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Universities;

// The player's private universities (Scripts/Universities): a charter's terms judged one at a time, a university as a charter starts it, the students the
// city shares out (any pull, any order), teaching held equal to the schools' formula, results bounded and monotone with marking and luck apart from what
// is earned, the audit's roll, the council's verdict and a second probation's withdrawal, what results day moves in Standing at every band edge, a
// day's pass over years, the three desk sessions whole, the save's line (round trip, a later version, damage, an old save), the sources (the game in
// UniversityGame alone, one guarded Update, no LINQ, every bridge wired and put back, the shared lines) and the texts.
internal static partial class Program
{
    // The pull of the city's other universities together as the checks of the market fix it (the league's own pulls replaced the constant the first stage had).
    private const double CityOthers = 1.5;

    private static void UniversityChecks()
    {
        UniCharterChecks();
        UniMarketChecks();
        UniResultsChecks();
        UniStandingChecks();
        UniDayChecks();
        UniFilesMost();
        UniSessionChecks();
        UniStoreChecks();
        UniLeagueChecks();
        UniSourceChecks();
        UniNoticeChecks();
        UniTextChecks();
    }

    // The notices of the universities (cross review, life-3, life-4): a weak result is news (Info), and results day at more than two academies is one line for all.
    private static void UniNoticeChecks()
    {
        string day = ModSource(@"Universities\UniversityDirector.Day.cs");
        Dictionary<string, string> en = LocaleFile("en");
        Check(CodeAt(day, "_foldTold = plain > SchoolRules.ResultsNamed;") > 0 && CodeAt(day, "UniversityText.NoticeResultsMany") > 0 && CodeAt(day, "else if (_foldTold)") > 0
              && !Regex.IsMatch(day, @"f\.Results >= 50 \? NotificationType\.Success : NotificationType\.Warning")
              && ModSource(@"Universities\UniversityText.cs").Contains("NoticeResultsMany = \"reallife_university_notice_results_many\";")
              && en.TryGetValue("reallife_university_notice_results_many", out string many) && many.Contains("{count}") && many.Contains("{best}") && many.Contains("{worst}") && many.Contains("{league}"),
            "universities: a weak result is news (Info), and results day at more than two academies is told in one line for all of them (the audits and withdrawals each)");
    }

    // A university as a test makes it: staff, skill, dean, places and students given, the rest as a charter leaves it.
    private static UniFile UniMade(string place, int staff = 6, int skill = 60, int head = 50, int students = 80, int focus = (int)UniFocus.Teaching)
    {
        UniFile f = UniversityRules.Start(place, focus, 100, 360);
        f.Staff = staff;
        f.Skill = skill;
        f.Head = head;
        f.Students = students;
        return f;
    }

    // ---------------------------------------------------------------- the charter

    private static void UniCharterChecks()
    {
        CharterAsk ok = CAsk();
        Check(UniversityRules.CharterMet(ok) == CharterNeed.None, "universities charter: an academy open 14 days with 5 staff, 6 workstations, a degree and the fee in hand lacks nothing");
        var cases = new (string what, CharterAsk ask, CharterNeed need)[]
        {
            ("a university already", CAsk(chartered: true), CharterNeed.Chartered),
            ("13 days open", CAsk(days: 13), CharterNeed.Open),
            ("no days open", CAsk(days: 0), CharterNeed.Open),
            ("4 staff", CAsk(staff: 4), CharterNeed.Staff),
            ("no staff", CAsk(staff: 0), CharterNeed.Staff),
            ("5 workstations", CAsk(desks: 5), CharterNeed.Desks),
            ("no degree", CAsk(degree: false), CharterNeed.Degree),
            ("a pound short", CAsk(cash: 599999), CharterNeed.Cash),
            ("no money", CAsk(cash: 0), CharterNeed.Cash)
        };
        foreach (var c in cases)
        {
            Check(UniversityRules.CharterMet(c.ask) == c.need, "universities charter: " + c.what + " lacks " + c.need + " (" + UniversityRules.CharterMet(c.ask) + ")");
        }
        Check(UniversityRules.CharterMet(CAsk(desks: UniversityRules.NoDesks)) == CharterNeed.None,
            "universities charter: a desk count not known is not judged (the desk's own panel counts the furniture)");
        Check(UniversityRules.CharterMet(CAsk(cash: 600000, days: 14)) == CharterNeed.None, "universities charter: exactly the fee, exactly the days: met");
        Check(UniversityRules.CharterMet(CAsk(days: 0, staff: 0, degree: false, cash: 0)) == CharterNeed.Open,
            "universities charter: with everything lacking, the first term is named: days open");
        Check(UniversityRules.CharterFee == 600000 && UniversityRules.CharterDays == 14 && UniversityRules.CharterStaff == 5 && UniversityRules.CharterDesks == 6
              && UniversityRules.PlacesPerStaff == 18 && UniversityRules.FairFee == 100, "universities charter: the figures as the design sets them (600,000, 14 days, 5 staff, 6 workstations, 18 places a member of staff, fee 100)");
        UniFile f = UniversityRules.Start("5 Elm Street", (int)UniFocus.Research, 100, 360);
        Check(f.Active && f.Place == "5 Elm Street" && f.Focus == (int)UniFocus.Research && f.Fee == UniversityRules.FairFee && f.Name == UniversityRules.StartName && f.Places == UniversityRules.PlacesStart
              && f.Results == -1 && f.Accreditation == 0 && f.BoardTerm == SchoolRules.TermOf(100, 360), "universities charter: a new university starts at the catalogue's figures with this term's board waived");
        Check(UniversityRules.Start("x", 9, 1, 360).Focus == (int)UniFocus.Careers && UniversityRules.Start("x", -3, 1, 360).Focus == (int)UniFocus.Teaching && UniversityRules.Start(null, 0, 0, 360).Place.Length == 0
              && UniversityRules.Start("x", 0, 0, 360).Chartered == 1, "universities charter: a focus out of range is bounded, no place is an empty one, day 0 still charters");
        Check(UniversityRules.Start("x", 0, 100, 360).Year == 0 && UniversityRules.Start("x", 0, 250, 360).Year == 1 && UniversityRules.Start("x", 0, 241, 360).Year == 1 && UniversityRules.Start("x", 0, 239, 360).Year == 0,
            "universities charter: a charter given after results day waits for next year's (day 239 is before it, 240 is results day)");
        Check(UniversityRules.ResultsPassed(240, 360) && !UniversityRules.ResultsPassed(239, 360) && UniversityRules.ResultsPassed(360, 360) && !UniversityRules.ResultsPassed(361, 360),
            "universities charter: results day to the year's end is 'passed' and the new year starts clear");
    }

    // A charter's facts as a test sets them: an academy that meets every term unless a figure is given.
    private static CharterAsk CAsk(int days = 14, int staff = 5, int desks = 6, bool degree = true, long cash = 1000000, bool chartered = false)
    {
        return new CharterAsk { Chartered = chartered, DaysOpen = days, Staff = staff, Desks = desks, Degree = degree, Cash = cash, Fee = 600000 };
    }

    // ---------------------------------------------------------------- the students

    private static void UniMarketChecks()
    {
        UniFile a = UniMade("1 A Street"), b = UniMade("2 B Street"), c = UniMade("3 C Street", 6, 60, 50, 80, (int)UniFocus.Careers);
        b.Name = 700;
        b.Fee = 200;
        c.Scholar = 25;
        var files = new[] { a, b, c };
        var into = new int[3];
        UniversityRules.Applications(files, 3, 1400, CityOthers, into);
        int sum = into.Sum();
        Check(sum <= 1400 && into.All(n => n >= 0) && sum > 0, "universities market: the applications are never negative and never more than the pool (" + string.Join(", ", into) + " of 1400)");
        UniversityRules.Applications(files, 3, 1400, 0.0, into);
        Check(into.Sum() == 1400, "universities market: with no other university the files take the whole pool (" + into.Sum() + ")");
        int[] one = new int[1];
        UniversityRules.Applications(new[] { a }, 1, 777, 0.0, one);
        Check(one[0] == 777, "universities market: one university alone with room takes every student (" + one[0] + ")");
        UniversityRules.Applications(new[] { a }, 1, 777, CityOthers, one);
        Check(one[0] > 0 && one[0] < 777, "universities market: one university among the city's takes a share (" + one[0] + " of 777)");
        UniFile shut = UniMade("4 D Street");
        shut.Places = 0;
        var two = new int[2];
        UniversityRules.Applications(new[] { a, shut }, 2, 500, CityOthers, two);
        Check(two[1] == 0 && UniversityRules.Pull(shut) == 0.0, "universities market: a university with no places open draws nobody");
        UniFile gone = UniMade("5 E Street");
        gone.Chartered = 0;
        Check(UniversityRules.Pull(gone) == 0.0 && UniversityRules.Pull(null) == 0.0, "universities market: a university without a charter, or none, has no pull");
        gone.Chartered = 1;
        gone.Gone = 3;
        Check(UniversityRules.Pull(gone) == 0.0, "universities market: a university whose academy is missing has no pull");
        UniversityRules.Applications(files, 3, 0, CityOthers, into);
        Check(into.All(n => n == 0), "universities market: an empty pool sends nobody");
        var untouched = new[] { 7 };
        UniversityRules.Applications(files, 0, 100, CityOthers, untouched);
        Check(untouched[0] == 7, "universities market: no files at all is no work");
        // any order of the files gives each its own number
        var baseline = new Dictionary<string, int>();
        var big = new List<UniFile>();
        for (int i = 0; i < 7; i++)
        {
            UniFile f = UniMade(i + " Q Street", 4 + i, 40 + i * 5, 30 + i * 9, 50);
            f.Name = 300 + i * 90;
            f.Fee = 60 + i * 25;
            f.Scholar = (i % 4) * 5;
            f.Focus = i % 3;
            f.Places = 40 + i * 30;
            big.Add(f);
        }
        var buffer = new int[7];
        UniversityRules.Applications(big.ToArray(), 7, 1431, CityOthers, buffer);
        for (int i = 0; i < 7; i++)
        {
            baseline[big[i].Place] = buffer[i];
        }
        uint seed = 12345;
        int same = 0;
        for (int round = 0; round < 300; round++)
        {
            var shuffled = new List<UniFile>(big);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                seed = seed * 1664525u + 1013904223u;
                int j = (int)((seed >> 8) % (uint)(i + 1));
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            UniversityRules.Applications(shuffled.ToArray(), 7, 1431, CityOthers, buffer);
            bool equal = true;
            for (int i = 0; i < 7; i++)
            {
                equal &= baseline[shuffled[i].Place] == buffer[i];
            }
            same += equal ? 1 : 0;
        }
        Check(same == 300, "universities market: the same applications in 300 shuffles of the files (" + same + " alike)");
        // ties: equal files take equal shares, the odd student to the first place by name
        var ties = new[] { UniMade("9 Z Street"), UniMade("1 A Street") };
        var t2 = new int[2];
        UniversityRules.Applications(ties, 2, 101, 0.0, t2);
        Check(t2.Sum() == 101 && t2[1] == 51 && t2[0] == 50, "universities market: two equal files share an odd pool and the odd student goes to the first place by name (" + t2[0] + ", " + t2[1] + ")");
        // dearer pulls less, never nothing; scholarships and name pull more
        UniFile cheap = UniMade("1 A Street"), dear = UniMade("1 A Street");
        dear.Fee = UniversityRules.FeeMost;
        Check(UniversityRules.Pull(dear) < UniversityRules.Pull(cheap) && UniversityRules.Pull(dear) > 0.0, "universities market: a dearer university draws fewer students and never none");
        UniFile grant = UniMade("1 A Street");
        grant.Scholar = UniversityRules.ScholarMost;
        UniFile famous = UniMade("1 A Street");
        famous.Name = 900;
        Check(UniversityRules.Pull(grant) > UniversityRules.Pull(cheap) && UniversityRules.Pull(famous) > UniversityRules.Pull(cheap), "universities market: scholarships and a name pull more");
        UniFile careers = UniMade("1 A Street", 6, 60, 50, 80, (int)UniFocus.Careers);
        Check(UniversityRules.Pull(careers) > UniversityRules.Pull(cheap), "universities market: a careers college is judged on four fifths of its fee");
        // places
        UniFile p = UniMade("1 A Street", 3, 60, 50, 0);
        p.Places = 800;
        Check(UniversityRules.PlacesOpen(p) == 3 * UniversityRules.PlacesPerStaff && UniversityRules.StaffCap(p) == 54, "universities market: places never pass 18 to a member of staff (3 staff, " + UniversityRules.PlacesOpen(p) + ")");
        p.Staff = 100;
        Check(UniversityRules.PlacesOpen(p) == UniversityRules.PlacesMost, "universities market: places never pass the most of 800");
        p.Staff = 0;
        Check(UniversityRules.PlacesOpen(p) == 0, "universities market: no staff, no places");
        p.Staff = 40;
        p.Places = 100;
        p.Focus = (int)UniFocus.Research;
        int research = UniversityRules.PlacesOpen(p);
        p.Focus = (int)UniFocus.Teaching;
        int teaching = UniversityRules.PlacesOpen(p);
        Check(research == 90 && teaching == 110, "universities market: research offers a tenth fewer places and teaching a tenth more (" + research + ", " + teaching + ")");
        // admit
        UniFile adm = UniMade("1 A Street", 5, 60, 50, 0);
        adm.Places = 90;
        adm.Lecture = 90;
        UniversityRules.Admit(adm, 120, 4);
        Check(adm.Students == 90 && adm.Waiting == 30 && adm.Term == 4, "universities market: 120 applicants for 90 places: 90 join, 30 wait, the term is kept (" + adm.Students + ", " + adm.Waiting + ")");
        Check(adm.Lecture == 90, "universities market: a new term's start leaves the year's lectures as they are (a lecture sat in any term still counts on results day)");
        UniversityRules.Admit(adm, 40, 5);
        Check(adm.Students == 40 && adm.Waiting == 0, "universities market: fewer applicants than places: all join, nobody waits");
        adm.Accreditation = (int)UniAccreditation.Probation;
        UniversityRules.Admit(adm, 100, 6);
        Check(adm.Students == 50 && adm.Waiting == 0, "universities market: on probation the applicants are halved (" + adm.Students + ")");
        UniversityRules.Admit(adm, 0, 7);
        Check(adm.Students == 0, "universities market: no applicants, no students");
        // levers
        UniFile lever = UniMade("1 A Street");
        lever.Fee = UniversityRules.FeeMost;
        bool up = UniversityRules.StepFee(lever, +1);
        lever.Fee = UniversityRules.FeeLeast;
        bool down = UniversityRules.StepFee(lever, -1);
        lever.Places = 0;
        bool placesDown = UniversityRules.StepPlaces(lever, -1);
        lever.Places = UniversityRules.PlacesMost;
        bool placesUp = UniversityRules.StepPlaces(lever, +1);
        lever.Scholar = UniversityRules.ScholarMost;
        bool grantUp = UniversityRules.StepScholar(lever, +1);
        lever.Scholar = 0;
        bool grantDown = UniversityRules.StepScholar(lever, -1);
        Check(!up && !down && !placesDown && !placesUp && !grantUp && !grantDown && lever.Fee == UniversityRules.FeeLeast && lever.Places == UniversityRules.PlacesMost && lever.Scholar == 0,
            "universities market: every lever stops at its end and says nothing moved");
        UniFile ends = UniMade("1 A Street", 30, 60, 50, 0);
        ends.Fee = UniversityRules.FeeMost;
        ends.Places = UniversityRules.PlacesMost;
        ends.Scholar = UniversityRules.ScholarMost;
        Check(UniversityRules.StopOf(ends, UniLever.Fee, +1) == UniStop.Most && UniversityRules.StopOf(ends, UniLever.Places, +1) == UniStop.Most && UniversityRules.StopOf(ends, UniLever.Scholar, +1) == UniStop.Most
              && UniversityRules.StopOf(ends, UniLever.Fee, -1) == UniStop.None && UniversityRules.StopOf(ends, UniLever.Places, -1) == UniStop.None && UniversityRules.StopOf(ends, UniLever.Scholar, -1) == UniStop.None,
            "universities market: at the top of a lever's range a step up says so, and a step down is free");
        ends.Fee = UniversityRules.FeeLeast;
        ends.Places = 0;
        ends.Scholar = 0;
        Check(UniversityRules.StopOf(ends, UniLever.Fee, -1) == UniStop.Least && UniversityRules.StopOf(ends, UniLever.Places, -1) == UniStop.Least && UniversityRules.StopOf(ends, UniLever.Scholar, -1) == UniStop.Least
              && UniversityRules.StopOf(ends, UniLever.Fee, +1) == UniStop.None && UniversityRules.StopOf(ends, UniLever.Scholar, +1) == UniStop.None,
            "universities market: at the bottom of a lever's range a step down says so, and a step up is free");
        UniFile held = UniMade("1 A Street", 5, 60, 50, 0);
        held.Places = 90;
        Check(UniversityRules.PlacesOpen(held) == 90 && UniversityRules.StaffHolds(held) && UniversityRules.StopOf(held, UniLever.Places, +1) == UniStop.Staff && UniversityRules.StopOf(held, UniLever.Places, -1) == UniStop.None,
            "universities market: with the staff's cap already holding the places (5 staff, 90 offered, 99 wanted) offering more says the staff hold them");
        held.Staff = 20;
        Check(!UniversityRules.StaffHolds(held) && UniversityRules.StopOf(held, UniLever.Places, +1) == UniStop.None && UniversityRules.PlacesOpen(held) == 99,
            "universities market: with more staff hired the offer is what holds the places again, and offering more changes them (99 then 110)");
        UniFile most = UniMade("1 A Street", 50, 60, 50, 0);
        most.Places = 790;
        Check(UniversityRules.PlacesOpen(most) == UniversityRules.PlacesMost && UniversityRules.StaffHolds(most) && UniversityRules.StopOf(most, UniLever.Places, +1) == UniStop.Most,
            "universities market: where a university already opens the most places there is, offering more says it is the most and not that hiring would help (50 staff, 790 offered)");
        UniversityRules.StepPlaces(held, +1);
        Check(UniversityRules.PlacesOpen(held) == 110, "universities market: a step of places is ten offered and eleven open under a teaching focus");
        lever.Fee = 100;
        lever.Places = 90;
        lever.Scholar = 10;
        Check(UniversityRules.StepFee(lever, +1) && lever.Fee == 110 && UniversityRules.StepFee(lever, -1) && lever.Fee == 100 && UniversityRules.StepPlaces(lever, +1) && lever.Places == 100
              && UniversityRules.StepScholar(lever, +1) && lever.Scholar == 15, "universities market: a lever moves by its step");
    }

    // ---------------------------------------------------------------- teaching, results, the audit, the council

    private static void UniResultsChecks()
    {
        bool alike = true;
        for (int staff = 0; staff <= 12; staff++)
        {
            for (int students = 0; students <= UniversityRules.RatioTarget * staff; students += 7)
            {
                for (int head = 0; head <= 100; head += 25)
                {
                    for (int skill = 0; skill <= 100; skill += 20)
                    {
                        var school = new SchoolFile { HeadSkill = head, Skill = skill, Teachers = staff, Pupils = students };
                        alike &= SchoolRules.Teaching(school) == UniversityRules.Teaching(head, skill, staff, students);
                    }
                }
            }
        }
        Check(alike, "universities results: teaching is the schools' formula (head 35, staff 45, ratio 20) wherever the ratio holds at its best");
        var stricter = new SchoolFile { HeadSkill = 50, Skill = 50, Teachers = 10, Pupils = 170 };
        Check(UniversityRules.RatioTarget < SchoolRules.RatioTarget && UniversityRules.Teaching(50, 50, 10, 170) < SchoolRules.Teaching(stricter),
            "universities results: a university asks more staff to the student than a school (" + UniversityRules.RatioTarget + " to a member against the school's " + SchoolRules.RatioTarget + ")");
        Check(UniversityRules.Teaching(100, 100, 5, 0) == 100 && UniversityRules.Teaching(0, 0, 5, 0) == 20 && UniversityRules.Teaching(0, 0, 0, 10) == 0 && UniversityRules.Teaching(500, 500, 5, 10) == 100
              && UniversityRules.Teaching(-9, -9, 5, 10) == 20, "universities results: teaching is bounded 0 to 100 (no students is the best ratio; nobody to teach them the worst)");
        Check(UniversityRules.Teaching(50, 50, 4, 120) < UniversityRules.Teaching(50, 50, 8, 120) && UniversityRules.Teaching(50, 50, 4, 60) == UniversityRules.Teaching(50, 50, 4, 30),
            "universities results: more students to a member of staff teach worse, and the ratio is at its best from 15 to a member");
        UniFile research = UniMade("1 A Street", 6, 60, 50, 60, (int)UniFocus.Research), plain = UniMade("1 A Street", 6, 60, 50, 60);
        Check(UniversityRules.Teaching(research) == UniversityRules.Teaching(plain) - 3, "universities results: research takes three points off teaching");
        // monotone in teaching (skill), intake (scholarships) and name
        bool monotone = true;
        int lastResult = -1;
        for (int skill = 0; skill <= 100; skill += 10)
        {
            UniFile f = UniMade("2 B Street", 6, skill, 50, 60);
            int r = UniversityRules.EarnedOf(f);
            monotone &= r >= lastResult;
            lastResult = r;
        }
        Check(monotone, "universities results: what a university earns never falls as its staff's skill rises");
        monotone = true;
        lastResult = -1;
        for (int scholar = 0; scholar <= UniversityRules.ScholarMost; scholar += 5)
        {
            UniFile f = UniMade("2 B Street", 6, 60, 50, 60);
            f.Scholar = scholar;
            int r = UniversityRules.EarnedOf(f);
            monotone &= r >= lastResult;
            lastResult = r;
        }
        Check(monotone, "universities results: what a university earns never falls as its scholarships rise (a better intake)");
        monotone = true;
        lastResult = -1;
        for (int name = 0; name <= 1000; name += 100)
        {
            UniFile f = UniMade("2 B Street", 6, 60, 50, 60);
            f.Name = name;
            int r = UniversityRules.EarnedOf(f);
            monotone &= r >= lastResult;
            lastResult = r;
        }
        Check(monotone, "universities results: what a university earns never falls as its name rises");
        UniFile intake = UniMade("2 B Street", 6, 60, 50, 60);
        intake.Waiting = 0;
        int plainIntake = UniversityRules.Intake(intake);
        intake.Waiting = 1000;
        Check(UniversityRules.Intake(intake) > plainIntake && UniversityRules.Intake(intake) <= 100 && plainIntake == 45, "universities results: a waiting list to choose from lifts the intake (" + plainIntake + " to " + UniversityRules.Intake(intake) + ")");
        // marking and luck
        UniFile m = UniMade("3 C Street", 6, 60, 50, 60);
        m.Marking = (int)UniMarking.Fair;
        int fair = UniversityRules.ResultsOf(m, 7);
        m.Marking = (int)UniMarking.Strict;
        int strict = UniversityRules.ResultsOf(m, 7);
        m.Marking = (int)UniMarking.Generous;
        int generous = UniversityRules.ResultsOf(m, 7);
        Check(fair - strict == 6 && generous - fair == 6, "universities results: strict marking takes six points off and generous adds six (" + strict + ", " + fair + ", " + generous + ")");
        Check(UniversityRules.MarkingShift(0) == -6 && UniversityRules.MarkingShift(1) == 0 && UniversityRules.MarkingShift(2) == 6, "universities results: the marking's shifts");
        int earned = UniversityRules.EarnedOf(m);
        m.Marking = (int)UniMarking.Strict;
        Check(UniversityRules.EarnedOf(m) == earned, "universities results: what is earned leaves out the marking and the year's luck");
        bool luck = true, bounded = true;
        var seen = new HashSet<int>();
        for (int year = 1; year <= 60; year++)
        {
            foreach (int focus in new[] { 0, 1, 2 })
            {
                UniFile f = UniMade("3 C Street", 6, 60, 50, 60, focus);
                int l = UniversityRules.Luck(f, year);
                luck &= Math.Abs(l) <= 4 && (focus != 0 || Math.Abs(l) <= 2) && l == UniversityRules.Luck(f, year);
                seen.Add(l);
                int r = UniversityRules.ResultsOf(f, year);
                bounded &= r >= 0 && r <= 100;
            }
        }
        Check(luck && seen.Count >= 5, "universities results: the year's luck is four points either way (two for a teaching university), the same on every call, and varies (" + seen.Count + " values)");
        UniFile top = UniMade("3 C Street", 100, 100, 100, 10);
        top.Name = 1000;
        top.Scholar = 25;
        top.Waiting = 1000;
        top.Marking = (int)UniMarking.Generous;
        UniFile bottom = UniMade("3 C Street", 1, 0, 0, 400);
        bottom.Name = 0;
        bottom.Marking = (int)UniMarking.Strict;
        for (int year = 1; year <= 30; year++)
        {
            bounded &= UniversityRules.ResultsOf(top, year) <= 100 && UniversityRules.ResultsOf(bottom, year) >= 0;
        }
        Check(bounded, "universities results: results stay between 0 and 100 at the best and the worst a university can be");
        // the dean
        Check(UniversityRules.DeanSkill(80, 0) == 40 && UniversityRules.DeanSkill(80, 120) == 80 && UniversityRules.DeanSkill(80, 60) == 60 && UniversityRules.DeanSkill(80, 999) == 80
              && UniversityRules.DeanSkill(0, 120) == 0 && UniversityRules.DeanSkill(500, 120) == 100 && UniversityRules.DeanSkill(-5, 0) == 0,
            "universities results: the dean teaches half their Teaching with no lectures and all of it with two hours, bounded 0 to 100");
        // the year's lectures: any term's count on results day
        UniFile lecturer = UniMade("6 F Street");
        lecturer.Lecture = 0;
        bool shared = UniversityRules.TermLectures(lecturer) == 0;
        lecturer.Lecture = UniversityRules.LectureMost;
        shared &= UniversityRules.TermLectures(lecturer) == UniversityRules.LectureMost / UniversityRules.LectureTerms;
        lecturer.Lecture = UniversityRules.LectureYearMost;
        shared &= UniversityRules.TermLectures(lecturer) == UniversityRules.LectureMost;
        lecturer.Lecture = int.MaxValue;
        shared &= UniversityRules.TermLectures(lecturer) == UniversityRules.LectureMost;
        Check(shared && UniversityRules.LectureYearMost == UniversityRules.LectureMost * UniversityRules.LectureTerms && UniversityRules.LectureTerms == 3,
            "universities results: the year's lectures are shared over its three terms, two hours in each the most a term counts");
        UniFile idle = UniMade("6 F Street"), taught = UniMade("6 F Street");
        taught.Lecture = 2 * UniversityRules.LectureMost;   // two hours at the first term's board and two at the third, none at the second's: results day still counts them
        idle.Head = UniversityRules.DeanSkill(80, UniversityRules.TermLectures(idle));
        taught.Head = UniversityRules.DeanSkill(80, UniversityRules.TermLectures(taught));
        Check(taught.Head > idle.Head && UniversityRules.Teaching(taught) > UniversityRules.Teaching(idle) && UniversityRules.EarnedOf(taught) >= UniversityRules.EarnedOf(idle),
            "universities results: lectures sat in terms other than the one that holds results day lift the teaching the results are judged on (" + idle.Head + " against " + taught.Head + ")");
        taught.Lecture = 90;
        UniversityRules.MarkOf(taught, 240, 360);
        Check(taught.Lecture == 0, "universities results: results day counts the year's lectures and the next year's begin afresh");
        // the audit
        UniFile audit = UniMade("6 F Street");
        audit.Marking = (int)UniMarking.Generous;
        int rolled = 0, yearsTried = 400;
        bool deterministic = true, onlyWhenGenerous = true;
        for (int year = 1; year <= yearsTried; year++)
        {
            bool first = UniversityRules.AuditRolled(audit, year, 70, 60);
            deterministic &= first == UniversityRules.AuditRolled(audit, year, 70, 60);
            rolled += first ? 1 : 0;
            UniFile fair2 = UniMade("6 F Street");
            fair2.Marking = (int)UniMarking.Fair;
            onlyWhenGenerous &= !UniversityRules.AuditRolled(fair2, year, 90, 20);
            fair2.Marking = (int)UniMarking.Strict;
            onlyWhenGenerous &= !UniversityRules.AuditRolled(fair2, year, 90, 20);
            onlyWhenGenerous &= !UniversityRules.AuditRolled(audit, year, 67, 60);   // 7 over: not enough
        }
        Check(deterministic && onlyWhenGenerous, "universities results: the audit's roll is the same on every call and only possible with generous marking and results 8 or more over what was earned");
        Check(rolled > yearsTried * 25 / 100 && rolled < yearsTried * 45 / 100, "universities results: about 35 per cent of inflated years are audited (" + rolled + " of " + yearsTried + ")");
        Check(UniversityRules.AuditRolled(audit, 1, 68, 60) == UniversityRules.AuditRolled(audit, 1, 100, 0), "universities results: once the gap is 8 the roll is the same however large it is");
        // the council
        Check(UniversityRules.Accredit(55, 45) == UniAccreditation.Full && UniversityRules.Accredit(54, 45) == UniAccreditation.Provisional && UniversityRules.Accredit(55, 44) == UniAccreditation.Provisional
              && UniversityRules.Accredit(40, 35) == UniAccreditation.Provisional && UniversityRules.Accredit(39, 80) == UniAccreditation.Probation && UniversityRules.Accredit(80, 34) == UniAccreditation.Probation
              && UniversityRules.Accredit(100, 100) == UniAccreditation.Full && UniversityRules.Accredit(0, 0) == UniAccreditation.Probation, "universities results: the council's verdict at every edge");
        UniFile weak = UniMade("7 G Street", 1, 0, 0, 18);
        weak.Name = 0;
        weak.Marking = (int)UniMarking.Strict;
        UniDayFlags first1 = UniversityRules.ResultsDayFor(weak, 240, 360);
        bool onProbation = weak.Accreditation == (int)UniAccreditation.Probation && weak.Probation == 1 && weak.Active && (first1 & UniDayFlags.Withdrawn) == 0;
        UniDayFlags second = UniversityRules.ResultsDayFor(weak, 600, 360);
        Check(onProbation && weak.Probation == 2 && !weak.Active && (second & UniDayFlags.Withdrawn) != 0, "universities results: a second year on probation in a row withdraws the charter, the first only warns");
        UniFile recover = UniMade("7 G Street", 1, 0, 0, 18);
        recover.Name = 0;
        recover.Marking = (int)UniMarking.Strict;
        UniversityRules.ResultsDayFor(recover, 240, 360);
        recover.Skill = 100;
        recover.Head = 100;
        recover.Staff = 20;
        recover.Name = 1000;
        recover.Marking = (int)UniMarking.Generous;
        UniversityRules.ResultsDayFor(recover, 600, 360);
        Check(recover.Probation == 0 && recover.Active, "universities results: a year off probation clears the count");
        UniFile results = UniMade("8 H Street");
        UniDayFlags rf = UniversityRules.ResultsDayFor(results, 240, 360);
        Check((rf & UniDayFlags.Results) != 0 && results.Year == 1 && results.ResultsOn == 240 && results.Results == UniversityRules.ResultsOf(results, 1) && results.Earned == UniversityRules.EarnedOf(results),
            "universities results: results day keeps the year, the day, the mark and what was earned");
        UniFile drifting = UniMade("8 H Street");
        drifting.Name = 100;
        int before = drifting.Name;
        UniversityRules.Drift(drifting);
        Check(drifting.Name > before && UniversityRules.NameTarget(drifting) <= 1000, "universities results: a low name drifts up toward what its figures earn");
        drifting.Name = 1000;
        drifting.Results = 0;
        drifting.Accreditation = (int)UniAccreditation.Probation;
        UniversityRules.Drift(drifting);
        Check(drifting.Name < 1000, "universities results: a high name with bad results drifts down");
        UniFile steady = UniMade("8 H Street");
        steady.Name = UniversityRules.NameTarget(steady);
        int atTarget = steady.Name;
        UniversityRules.Drift(steady);
        Check(steady.Name == atTarget, "universities results: a name at its target stays");
        UniFile rp = UniMade("1 A Street", 6, 60, 50, 60, (int)UniFocus.Research), tp = UniMade("1 A Street", 6, 60, 50, 60);
        rp.Results = tp.Results = 50;
        rp.Accreditation = tp.Accreditation = (int)UniAccreditation.Full;
        Check(UniversityRules.NameTarget(rp) - UniversityRules.NameTarget(tp) == 40 - 3 * 3, "universities results: research adds forty tenths to its name's target and loses nine in its three points less teaching");
    }

    // ---------------------------------------------------------------- Standing

    private static void UniStandingChecks()
    {
        (int results, int hood, int customers, int press)[] table =
        {
            (100, 3, 2, 15), (75, 3, 2, 15), (74, 2, 1, 8), (65, 2, 1, 8), (64, 1, 0, 3), (50, 1, 0, 3), (49, 0, 0, 0), (35, 0, 0, 0), (34, -2, -2, 0), (0, -2, -2, 0)
        };
        foreach (var row in table)
        {
            StandMove m = UniversityRules.StandingOn(row.results, 0, 0, (int)UniFocus.Teaching);
            Check(m.Neighbourhood == row.hood && m.Customers == row.customers && m.PressTenths == row.press && m.Workers == 0 && m.Integrity == 0,
                "universities standing: results of " + row.results + " move the district " + row.hood + ", customers " + row.customers + " and the press " + row.press + " tenths (" + m.Neighbourhood + ", " + m.Customers + ", " + m.PressTenths + ")");
        }
        StandMove topOfFour = UniversityRules.StandingOn(80, 1, 4, 0);
        Check(topOfFour.PressTenths == 25 && topOfFour.Neighbourhood == 4, "universities standing: top of the league adds a point of the press and one in the district (" + topOfFour.PressTenths + ", " + topOfFour.Neighbourhood + ")");
        Check(UniversityRules.StandingOn(80, 1, 1, 0).PressTenths == 15, "universities standing: a league of one has no top");
        StandMove last = UniversityRules.StandingOn(45, 4, 4, 0);
        Check(last.Customers == -1, "universities standing: last of four under 50 loses a point of customers");
        Check(UniversityRules.StandingOn(55, 4, 4, 0).Customers == 0 && UniversityRules.StandingOn(45, 3, 4, 0).Customers == 0 && UniversityRules.StandingOn(45, 3, 3, 0).Customers == 0,
            "universities standing: last place costs nothing at 50 and over, nor in a league of fewer than four, nor to those not last");
        Check(UniversityRules.StandingOn(50, 0, 0, (int)UniFocus.Careers).Neighbourhood == 2 && UniversityRules.StandingOn(49, 0, 0, (int)UniFocus.Careers).Neighbourhood == 0,
            "universities standing: a careers college lifts its district by one from 50 per cent");
        bool most = true;
        for (int results = 0; results <= 100; results++)
        {
            foreach (int rank in new[] { 0, 1, 4 })
            {
                foreach (int focus in new[] { 0, 1, 2 })
                {
                    StandMove m = UniversityRules.StandingOn(results, rank, 4, focus);
                    most &= Math.Abs(m.Neighbourhood) <= FameRules.DayMost && Math.Abs(m.Customers) <= FameRules.DayMost && m.Integrity == 0 && m.Workers == 0 && m.PressTenths >= 0 && m.PressTenths <= 300;
                }
            }
        }
        Check(most && UniversityRules.FameDayMost == FameRules.DayMost, "universities standing: no part passes the day's most (" + FameRules.DayMost + ") and results day touches no integrity or staff");
        StandMove basis = UniversityRules.StandingOn(80, 0, 0, 0);
        StandMove celebrate = UniversityRules.GraduationAdd(0, basis), thank = UniversityRules.GraduationAdd(1, basis), city = UniversityRules.GraduationAdd(2, basis);
        Check(celebrate.PressTenths == basis.PressTenths && celebrate.Neighbourhood == 0 && thank.Workers == 2 && thank.PressTenths == 0 && city.Neighbourhood == basis.Neighbourhood
              && city.Integrity == 1 && city.PressTenths == 0, "universities standing: the graduation address doubles the press, or thanks the staff, or doubles the district and adds a point of integrity");
        StandMove bad = UniversityRules.StandingOn(10, 0, 0, 0);
        Check(UniversityRules.GraduationAdd(0, bad).PressTenths == 0 && UniversityRules.GraduationAdd(2, bad).Neighbourhood == 0 && UniversityRules.GraduationAdd(2, bad).Integrity == 1,
            "universities standing: an address only doubles gains, never a loss");
        int audits = 0;
        for (int year = 1; year <= 400 && audits < 3; year++)
        {
            UniFile f = UniMade("9 I Street", 6, 60, 50, 60, (int)UniFocus.Research);
            f.Marking = (int)UniMarking.Generous;
            int day = year * 360 - 120;
            UniDayFlags flags = UniversityRules.ResultsDayFor(f, day, 360);
            if ((flags & UniDayFlags.Audited) != 0)
            {
                audits++;
                StandMove move = UniversityRules.StandingOf(f);
                Check(move.Integrity == -4 && move.Customers == -2 && move.Neighbourhood == 0 && move.PressTenths == 0 && f.Audit == f.Year && f.Name <= 1000 - UniversityRules.AuditName,
                    "universities standing: an audited year is a scandal on integrity (-4) and customers (-2) and costs the name eighty tenths, with no gain");
                Check(!UniversityRules.GraduationOpen(f, day), "universities standing: no graduation day after an audit found the year out");
            }
        }
        Check(audits > 0, "universities standing: a year inflated enough was found out (" + audits + ")");
        UniFile calm = UniMade("9 I Street");
        UniversityRules.ResultsDayFor(calm, 240, 360);
        StandMove kept = UniversityRules.StandingOf(calm);
        Check(kept.Neighbourhood == calm.StandNeighbourhood && kept.Customers == calm.StandCustomers && kept.PressTenths == calm.StandPress && kept.Integrity == calm.StandIntegrity && kept.Integrity == 0,
            "universities standing: the move of a results day is kept in the file and read back");
        // what Standing really took replaces what the table asked for, in the file, where the notice and the tab read it
        var asked = new StandMove { Neighbourhood = 3, Customers = 2, PressTenths = 15, Integrity = -4 };
        calm.StandNeighbourhood = asked.Neighbourhood;
        calm.StandCustomers = asked.Customers;
        calm.StandPress = asked.PressTenths;
        calm.StandIntegrity = asked.Integrity;
        UniversityRules.Applied(calm, new StandMove { Neighbourhood = 1, Customers = 0, PressTenths = 0, Integrity = 0 });
        StandMove took = UniversityRules.StandingOf(calm);
        Check(took.Neighbourhood == 1 && took.Customers == 0 && took.PressTenths == 0 && took.Integrity == 0 && took.Workers == 0,
            "universities standing: what a results day moved is what Standing took (a part held back, or Standing off, reads as less or nothing), not what the table asked");
        UniversityRules.Applied(calm, new StandMove { Neighbourhood = 99, Customers = -99, PressTenths = 5000, Integrity = -99 });
        took = UniversityRules.StandingOf(calm);
        Check(took.Neighbourhood == UniversityRules.FameDayMost && took.Customers == -UniversityRules.FameDayMost && took.PressTenths == 1000 && took.Integrity == -UniversityRules.FameDayMost,
            "universities standing: a figure the file keeps stays inside what the line can hold");
    }

    // ---------------------------------------------------------------- a day's pass

    private static void UniDayChecks()
    {
        var state = new UniState();
        state.Files.Add(UniversityRules.Start("1 A Street", (int)UniFocus.Teaching, 1, 360));
        state.Files.Add(UniversityRules.Start("2 B Street", (int)UniFocus.Research, 1, 360));
        foreach (UniFile f in state.Files)
        {
            f.Staff = 6;
            f.Skill = 60;
            f.Head = 50;
        }
        var flags = new int[2];
        int resultsDays = 0, terms = 0;
        bool bounded = true, takings = true, onResultsDay = true;
        var perYear = new Dictionary<int, int>();
        for (int day = 1; day <= 360 * 3; day++)
        {
            UniversityRules.Day(state, day, 360, 1400, false, 0, flags);
            for (int i = 0; i < 2; i++)
            {
                UniFile f = state.Files[i];
                bounded &= f.Students >= 0 && f.Students <= UniversityRules.PlacesOpen(f) && f.Name >= 0 && f.Name <= 1000 && f.Results <= 100 && f.Waiting >= 0;
                UniversityRules.Takings(f, out long fees, out long grants);
                takings &= fees == (long)f.Students * (100 - f.Scholar) / 100 * f.Fee && (f.Focus == (int)UniFocus.Research ? grants == (long)f.Students * UniversityRules.GrantDay : grants == 0);
                terms += (flags[i] & (int)UniDayFlags.TermStarted) != 0 ? 1 : 0;
                if ((flags[i] & (int)UniDayFlags.Results) != 0)
                {
                    resultsDays++;
                    onResultsDay &= SchoolRules.ResultsDay(day, 360);
                    int key = i * 100 + f.Year;
                    perYear[key] = perYear.TryGetValue(key, out int seenBefore) ? seenBefore + 1 : 1;
                }
            }
        }
        Check(bounded, "universities day: three years of days keep students within the places, the name within 0 to 1000 and the results within 100");
        Check(takings, "universities day: a day's fees are the paying students' fees (scholarships free) and research adds a student's grants");
        Check(resultsDays == 6 && onResultsDay && perYear.Count == 6 && perYear.Values.All(n => n == 1), "universities day: results day comes once a year to each university, on the council's day (" + resultsDays + " in three years for two)");
        Check(terms == 18, "universities day: a new term admits at every third of the year, from the first day (" + terms + " admissions for two over nine terms)");
        UniState again = new UniState();
        again.Files.Add(UniversityRules.Start("1 A Street", (int)UniFocus.Teaching, 1, 360));
        again.Files.Add(UniversityRules.Start("2 B Street", (int)UniFocus.Research, 1, 360));
        foreach (UniFile f in again.Files)
        {
            f.Staff = 6;
            f.Skill = 60;
            f.Head = 50;
        }
        var flags2 = new int[2];
        for (int day = 1; day <= 360 * 3; day++)
        {
            UniversityRules.Day(again, day, 360, 1400, false, 0, flags2);
        }
        Check(UniversityStore.Write(state) == UniversityStore.Write(again), "universities day: the same days give the same universities, byte for byte (nothing left to chance)");
        // staff who left: students are held to what the staff can teach
        UniState lean = new UniState();
        UniFile l = UniversityRules.Start("3 C Street", 0, 1, 360);
        l.Staff = 10;
        l.Skill = 50;
        lean.Files.Add(l);
        var one = new int[1];
        UniversityRules.Day(lean, 1, 360, 1400, false, 0, one);
        int joined = l.Students;
        l.Staff = 2;
        UniversityRules.Day(lean, 2, 360, 1400, false, 0, one);
        Check(joined > UniversityRules.StaffCap(l) && l.Students == UniversityRules.StaffCap(l) && (one[0] & (int)UniDayFlags.Capped) != 0, "universities day: staff who leave cap the students at what the rest can teach (" + joined + " to " + l.Students + ")");
        // a university whose academy is missing, or not chartered, takes no part
        l.Gone = 1;
        l.Students = 500;
        UniversityRules.Day(lean, 3, 360, 1400, false, 0, one);
        Check(l.Students == 500 && one[0] == 0, "universities day: a file whose academy is missing is left as it is");
        l.Gone = 0;
        l.Chartered = 0;
        UniversityRules.Day(lean, 4, 360, 1400, false, 0, one);
        Check(l.Students == 500 && one[0] == 0, "universities day: a file without a charter is left as it is");
        // the board and graduation
        UniFile board = UniversityRules.Start("4 D Street", 0, 100, 360);
        Check(!UniversityRules.BoardDue(board, 100, 360) && !UniversityRules.BoardDue(board, 120, 360) && UniversityRules.BoardDue(board, 121, 360),
            "universities day: the term board is waived for the term of the charter and due from the next (term 0 ends at day 120)");
        board.BoardTerm = SchoolRules.TermOf(130, 360);
        Check(!UniversityRules.BoardDue(board, 130, 360) && UniversityRules.BoardDue(board, 250, 360) && !UniversityRules.BoardDue(null, 1, 360), "universities day: a board held is not due again in its term; none for no university");
        UniFile grad = UniversityRules.Start("4 D Street", 0, 100, 360);
        grad.ResultsOn = 240;
        grad.Year = 1;
        Check(UniversityRules.GraduationOpen(grad, 240) && UniversityRules.GraduationOpen(grad, 244) && !UniversityRules.GraduationOpen(grad, 245) && !UniversityRules.GraduationOpen(grad, 239)
              && !UniversityRules.GraduationOpen(null, 240), "universities day: graduation day is open for five days from results day (240 to 244)");
        grad.GraduatedYear = 1;
        Check(!UniversityRules.GraduationOpen(grad, 241), "universities day: it is held once a year");
        Check(UniversityRules.BoardDue(UniversityRules.Start("4 D Street", 0, 100, 360), 200, 360) && !UniversityRules.GraduationOpen(UniversityRules.Start("4 D Street", 0, 100, 360), 200),
            "universities day: a university that has had no results day has no graduation");
    }

    // ---------------------------------------------------------------- the desk sessions

    private static void UniSessionChecks()
    {
        Func<SessionAsk, string> blocked = a => null;
        Func<SessionAsk, int[], SessionOutcome> apply = (a, c) => new SessionOutcome { Done = true };
        Func<SessionAsk, int, int> pick = (a, s) => 0;
        SessionDef[] kinds = { UniversityKinds.Charter(blocked, apply, pick), UniversityKinds.Term(blocked, apply, pick), UniversityKinds.Graduation(blocked, apply, pick) };
        string[] ids = { UniversityRules.SessionCharter, UniversityRules.SessionTerm, UniversityRules.SessionGraduation };
        for (int i = 0; i < kinds.Length; i++)
        {
            SessionDef d = kinds[i];
            Check(d.Id == ids[i] && SessionRules.Whole(d), "universities sessions: " + d.Id + " is a whole kind the desk sessions take");
            Check(d.Steps.All(s => s.Choices.Length >= 1 && s.Choices.Length <= SessionRules.StepChoicesMost) && d.Types.Length == 1 && d.Types[0] == UniversityRules.AcademyType && d.OwnDesk,
                "universities sessions: " + d.Id + " has steps of at most three choices and is held at the academy, at the owner's own desk");
            bool keys = d.TitleKey.StartsWith("reallife_university_") && d.AboutKey.StartsWith("reallife_university_") && d.Steps.All(s => s.TitleKey.StartsWith("reallife_university_")
                && s.Choices.All(c => c.NameKey.StartsWith("reallife_university_") && c.TradeKey == c.NameKey + "_trade"));
            Check(keys, "universities sessions: " + d.Id + "'s texts are keys of the universities, each choice with its trade-off");
            Check(!d.Id.Any(ch => "#^|%".IndexOf(ch) >= 0), "universities sessions: " + d.Id + "'s id holds no reserved character");
        }
        Check(kinds[0].Offer && !kinds[1].Offer && !kinds[2].Offer,
            "universities sessions: the charter is an offer, never a reminder; the term board and graduation day are duties the desk reminds of");
        Check(!kinds[0].Delegable && kinds[1].Delegable && !kinds[2].Delegable, "universities sessions: only the term board is for a manager; the founding and the graduation address are the owner's");
        Check(kinds[0].DesksLeast == UniversityRules.CharterDesks && kinds[0].Steps.Length == 1 && kinds[1].Steps.Length == 3 && kinds[2].Steps.Length == 1,
            "universities sessions: the charter asks six workstations and one step, the term board three steps, graduation one");
        Check(kinds[1].Steps[2].Choices.Select(c => c.Minutes).SequenceEqual(UniversityRules.LectureMinutes) && UniversityRules.LectureMinutes[2] == UniversityRules.LectureMost,
            "universities sessions: the lecture step's minutes are none, one hour and two hours, and the most the dean counts");
        string source = ModSource(@"Universities\UniversityDirector.Sessions.cs");
        Check(Regex.IsMatch(source, @"TermPick\(SessionAsk ask, int step\)[\s\S]*?_state\.Charter\(ask\.Place\)[\s\S]*?UniversityRules\.FocusOf\(f\.Focus\)[\s\S]*?f\.Marking") && source.Contains("ask.ByManager ? 0 :"),
            "universities sessions: a manager keeps the university's own focus and marking as the owner set them and never lectures");
        Check(Regex.IsMatch(source, @"f\.Lecture = Math\.Min\(UniversityRules\.LectureYearMost, f\.Lecture \+ lecture\)") && source.Contains("UniversityRules.TermLectures(f)")
              && Regex.IsMatch(source, @"StandMove add = ApplyStanding\(UniversityRules\.GraduationAdd\("),
            "universities sessions: the term board adds its lectures to the year's, and graduation day tells what Standing took");
        Check(source.Contains("CharterPick(SessionAsk ask, int step) => (int)UniFocus.Teaching") && source.Contains("GraduationPick(SessionAsk ask, int step) => 0"),
            "universities sessions: the sound choices of the founding and the graduation, for a Going Public session that takes them unseen");
        Check(Regex.IsMatch(source, @"CharterApply[\s\S]*?UniversityGame\.Pay\(UniversityRules\.CharterFee[\s\S]*?Found\(a, focus\)") && source.Contains("Done = false, Key = why"),
            "universities sessions: the founding pays the fee when the sitting is whole and a refusal leaves the session due");
        Check(SessionRules.Minutes(kinds[1], new[] { 0, 1, 2 }) - SessionRules.Minutes(kinds[1], new[] { 0, 1, 0 }) == UniversityRules.LectureMost && SessionRules.Minutes(kinds[0], new[] { 0 }) == kinds[0].BaseMinutes,
            "universities sessions: two hours of lectures add two hours to the sitting, and the founding is its own half hour");
    }

    // ---------------------------------------------------------------- the save's line

    private static void UniStoreChecks()
    {
        var state = new UniState { Opened = 40, LastDay = 99 };
        UniFile a = UniMade("1 Elm Street", 7, 66, 44, 120, (int)UniFocus.Research);
        a.Fee = 130;
        a.Places = 140;
        a.Scholar = 15;
        a.Marking = (int)UniMarking.Generous;
        a.Name = 555;
        UniversityRules.ResultsDayFor(a, 240, 360);
        a.Audit = 1;
        a.GraduatedYear = 1;
        a.Lecture = 60;
        a.StandIntegrity = -4;
        a.BoardTerm = 3;
        a.Term = 3;
        a.Gone = 2;
        state.Files.Add(a);
        state.Files.Add(UniMade("22 Oak Road"));
        string line = UniversityStore.Write(state);
        UniState back = UniversityStore.Read(line, out int version);
        Check(back != null && version == UniversityStore.Version && UniversityStore.Write(back) == line && back.Files.Count == 2 && back.Opened == 40 && back.LastDay == 99,
            "universities store: the line reads back whole and writes the same line");
        UniFile b = back != null ? back.Find("1 Elm Street") : null;
        Check(b != null && b.Staff == 7 && b.Skill == 66 && b.Head == 44 && b.Students == 120 && b.Focus == (int)UniFocus.Research && b.Fee == 130 && b.Places == 140 && b.Scholar == 15
              && b.Marking == (int)UniMarking.Generous && b.Results == a.Results && b.Earned == a.Earned && b.Accreditation == a.Accreditation && b.Audit == 1 && b.GraduatedYear == 1
              && b.Lecture == 60 && b.BoardTerm == 3 && b.Term == 3 && b.Gone == 2 && b.StandCustomers == a.StandCustomers && b.StandPress == a.StandPress && b.StandIntegrity == -4,
            "universities store: every figure of a university comes back");
        // the notice that an academy meets the charter's terms is kept a week in the line (an appended part), so a load does not tell it again; an older line has none
        Check(!UniversityRules.OfferDue(100, 100) && !UniversityRules.OfferDue(100, 106) && UniversityRules.OfferDue(100, 107) && UniversityRules.OfferDue(0, 5) && UniversityRules.OfferDue(-3, 5)
              && UniversityRules.OfferDue(120, 100), "universities store: a charter notice is due when never told, a week after the last, or when its day is not yet");
        var offered = new UniState();
        offered.OfferToldDay["1 Elm Street"] = 120;
        offered.OfferToldDay["22 Oak Road"] = 133;
        UniState offeredBack = UniversityStore.Read(UniversityStore.Write(offered), out _);
        Check(offeredBack != null && offeredBack.OfferToldDay.Count == 2 && offeredBack.OfferToldDay["1 Elm Street"] == 120 && offeredBack.OfferToldDay["22 Oak Road"] == 133
              && UniversityStore.Write(offeredBack) == UniversityStore.Write(offered) && back != null && back.OfferToldDay.Count == 0 && !line.Contains("^o:"),
            "universities store: the day an academy was last told it meets the charter's terms comes back, and a line from before it reads as never told");
        UniState wildOffer = UniversityStore.Read("v=1^o:1 Elm Street|-4;|9;Pine|x;Birch|77;Birch|78", out _);
        Check(wildOffer != null && wildOffer.OfferToldDay.Count == 1 && wildOffer.OfferToldDay["Birch"] == 78,
            "universities store: a damaged notice record is bounded");
        Check(UniversityStore.Read("v=1", out _) != null && UniversityStore.Read("garbage", out _) == null && UniversityStore.Read(null, out _) == null && UniversityStore.Read("", out _) == null
              && UniversityStore.Read("v=0", out _) == null && UniversityStore.Read("v=x", out _) == null, "universities store: an empty line is a fresh one, a strange one unread");
        var data = new Dictionary<string, string>();
        Check(UniversityStore.Load(data, UniversityStore.Key, out int none) != null && none == 0 && UniversityStore.Load(null, UniversityStore.Key, out _) != null,
            "universities store: an old save with no line has no university and loads unchanged");
        Check(UniversityStore.Load(new Dictionary<string, string> { { UniversityStore.Key, "" } }, UniversityStore.Key, out _).Files.Count == 0, "universities store: an empty line is no university");
        string[] parts = line.Split('^');
        string files = parts.First(p => p.StartsWith("u:"));
        string longer = files.Replace(";", "|99;") + "|99";
        UniState newer = UniversityStore.Read(line.Replace(files, longer).Replace("v=1", "v=2").Replace("^a:", "^z:a part from the future^a:"), out int v2);
        Check(newer != null && v2 == 2 && UniversityStore.Write(newer).Replace("v=1", "v=2") == line.Replace("v=1", "v=2"),
            "universities store: a later version's line (a new part, a field more on each record) is read as far as this one knows it");
        UniState shorter = UniversityStore.Read(line.Replace(files, "u:1 Elm Street|5|0|90"), out _);
        Check(shorter != null && shorter.Files.Count == 0, "universities store: a record too short to read is passed over, not guessed");
        string hash = line.Replace(files, files + ";#2|5|0|90|90|0|100|5|60|50|0|1|400|-1|-1|0|0|0|-1|-1|0|0|0|0|0|0|0|0|0");
        UniState league = UniversityStore.Read(hash, out _);
        Check(league != null && league.Files.Count == 2 && league.Find("#2") == null, "universities store: a record of the league's own ('#') is passed over");
        UniState twice = UniversityStore.Read(line.Replace(files, files + ";" + files.Substring(2).Split(';')[0]), out _);
        Check(twice != null && twice.Files.Count == 2, "universities store: a place repeated is read once");
        string wild = "v=1^a:-5|999999999999^u:5 Pine Lane|-9|77|-5|99999|-1|5|-4|900|-9|-9|9|5000|500|500|9|-1|900|-9|-5|-1|-3|-2|-1|-7|-2|99|9999|-99";
        UniState bounded = UniversityStore.Read(wild, out _);
        UniFile w = bounded != null && bounded.Files.Count == 1 ? bounded.Files[0] : null;
        Check(w != null && w.Chartered == 0 && w.Focus == (int)UniFocus.Careers && w.Places == 0 && w.Students == UniversityRules.PlacesMost && w.Waiting == 0 && w.Fee == UniversityRules.FeeLeast
              && w.Staff == 0 && w.Skill == 100 && w.Head == 0 && w.Scholar == 0 && w.Marking == (int)UniMarking.Generous, "universities store: every figure of a record is bounded on reading");
        Check(w != null && w.Name == 1000 && w.Results == 100 && w.Earned == 100 && w.Accreditation == (int)UniAccreditation.Probation && w.Probation == 0 && w.Lecture == UniversityRules.LectureYearMost && w.StandIntegrity == -UniversityRules.FameDayMost
              && w.BoardTerm == -1 && w.Term == -1 && w.Year == 0 && w.ResultsOn == 0 && w.Audit == 0 && w.Gone == 0 && w.StandNeighbourhood == -2 && w.StandCustomers == UniversityRules.FameDayMost
              && w.StandPress == 1000 && bounded.Opened == 0 && bounded.LastDay == 0, "universities store: names, results, lectures and what Standing moved are bounded, a negative or huge day is none");
        var many = new StringBuilder();
        for (int i = 0; i < 80; i++)
        {
            many.Append(i > 0 ? ";" : "u:").Append(i).Append(" Long Road|1|0|90|90|0|100|5|60|50|0|1|400|-1|-1|0|0|0|-1|-1|0|0|0|0|0|0|0|0|0");
        }
        UniState crowd = UniversityStore.Read("v=1^" + many, out _);
        Check(crowd != null && crowd.Files.Count == UniversityStore.FilesMost, "universities store: a damaged line cannot make more than " + UniversityStore.FilesMost + " universities (" + crowd?.Files.Count + ")");
        Check(UniversityStore.Clean("1 Elm;Street|x^y") == "1 ElmStreetxy" && UniversityStore.Clean(null).Length == 0, "universities store: a place keeps none of the line's own separators");
        UniFile cleaned = UniMade("1 Elm;Street|x^y");
        var odd = new UniState();
        odd.Files.Add(cleaned);
        UniState oddBack = UniversityStore.Read(UniversityStore.Write(odd), out _);
        Check(oddBack != null && oddBack.Files.Count == 1 && oddBack.Files[0].Place == "1 ElmStreetxy", "universities store: a place with separators in it is written clean and comes back");
        string culture = null;
        var old = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
            culture = UniversityStore.Write(state);
        }
        finally
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = old;
        }
        Check(culture == line, "universities store: the line is the same in any culture (invariant numbers)");
        UniState moved = new UniState();
        moved.Files.Add(UniMade("1 Elm Street"));
        Check(moved.Charter("1 Elm Street") != null && moved.Charter("2 Elm Street") == null && moved.Find("1 Elm Street") != null, "universities store: a file is found by its place, a charter only while it holds one");
        moved.Files[0].Chartered = 0;
        Check(moved.Charter("1 Elm Street") == null && moved.Find("1 Elm Street") != null, "universities store: a withdrawn file stays in the line but holds no charter");
    }

    // ---------------------------------------------------------------- the sources

    private static void UniSourceChecks()
    {
        string[] files =
        {
            "UniversityRules.cs", "UniversityLeague.cs", "UniState.cs", "UniversityStore.cs", "UniversityKinds.cs", "UniversityBridges.cs", "UniversityGame.cs", "UniversityDirector.cs", "UniversityDirector.Day.cs",
            "UniversityDirector.Market.cs", "UniversityDirector.Sessions.cs", "UniversityDirector.Paper.cs", "UniversityDirector.Tests.cs", "UniversityPage.cs", "UniversityText.cs", "UniversityGuide.cs"
        };
        var code = new Dictionary<string, string>();
        foreach (string name in files)
        {
            code[name] = ModSource(@"Universities\" + name);
            Check(code[name].Length > 0, "universities sources: " + name + " is there");
        }
        string all = string.Join("\n", code.Values);
        Check(!Regex.IsMatch(all, @"using System\.Linq|\.Where\(|\.Select\(|\.OrderBy\(|\.ToList\(\)|\.Any\(|\.First\("), "universities sources: no LINQ");
        Check(!Regex.IsMatch(all, @"FindObjectsOfType|FindObjectsByType|GameObject\.Find\b|OverlapSphere\(|RaycastAll\(|\bHarmony\b|\bMPClient\b|\bMPServer\b|DlcIsOwned|requiredDLC|SteamApps"),
            "universities sources: no whole-scene search, no patch, nothing sent over the network, no DLC read");
        Check(!Regex.IsMatch(all, @"\bTODO\b|\bFIXME\b|NotImplementedException"), "universities sources: no stub");
        foreach (string name in new[] { "UniversityRules.cs", "UniversityLeague.cs", "UniState.cs", "UniversityStore.cs", "UniversityKinds.cs" })
        {
            Check(!Regex.IsMatch(code[name], @"\bUnityEngine\b|\bRandom\.|\bnew Random\b|DateTime|TickCount|\bTime\.|GetHashCode|\bGameManager\b|SaveGameManager"),
                "universities sources: " + name + " is game-free and leaves nothing to chance");
        }
        foreach (string name in files)
        {
            if (name == "UniversityGame.cs")
            {
                continue;
            }
            Check(!Regex.IsMatch(code[name], @"new GameObject\(|AddComponent<|PlayerHelper\.|BuildingManager\.|TimeHelper\.|\bGameManager\.|Notifications\.Show|EmployeeInstance|BuildingRegistration\b|BizBooks\."),
                "universities sources: " + name + " leaves the game's scene, clock, employees, registrations and money to UniversityGame");
            Check(!Regex.IsMatch(code[name], @"\b(FameDirector|CareersDirector|PopulationState|SessionDirector|FamilyDirector|SchoolsDirector)\b"),
                "universities sources: " + name + " reaches Standing, careers, the population and the desk sessions only through its bridges");
        }
        string director = code["UniversityDirector.cs"];
        Check(Regex.Matches(director, @"private void Update\(\)").Count == 1 && director.Contains("using var hotSpot = HotSpots.Time(HotUpdate);") && director.Contains("Guard.Fail(FrameGuard, e, this);")
              && director.Contains("if (now < _next)") && director.Contains("Guard.For(\"universities\", \"UniversityDirector\", typeof(UniversityDirector))"), "universities sources: one guarded Update, a time comparison a frame");
        Check(!Regex.IsMatch(all, @"void (LateUpdate|FixedUpdate|OnGUI)\(") && !Regex.IsMatch(all, @"StartCoroutine|InvokeRepeating"), "universities sources: no other frame method, no coroutine");
        Check(director.Contains("<summary>") && director.Contains("COST:") && code["UniversityGame.cs"].Contains("COST:") && code["UniversityRules.cs"].Contains("COST:"), "universities sources: the classes state their cost");
        string wiring = ModSource(@"Wiring\Wiring.UniversityLinks.cs");
        Check(wiring.Contains("UniversityBridges.Students = ") && wiring.Contains("UniversityBridges.TeachingPoints = ") && wiring.Contains("UniversityBridges.Taught = ") && wiring.Contains("UniversityBridges.Degree = ")
              && wiring.Contains("UniversityBridges.Standing = ") && wiring.Contains("UniversityBridges.Press = ") && wiring.Contains("UniversityBridges.Kinds = ") && wiring.Contains("CareersBridges.UniversityTab = ")
              && wiring.Contains("CareersBridges.Chartered = ") && wiring.Contains("UniversityBridges.Reset();") && wiring.Contains("CareersBridges.UniversityTab = null;") && wiring.Contains("CareersBridges.Chartered = null;"),
            "universities sources: every bridge wired, and put back");
        Check(wiring.Contains("SessionRegistry.Add(UniversityKinds.Charter(") && wiring.Contains("SessionRegistry.Add(UniversityKinds.Term(") && wiring.Contains("SessionRegistry.Add(UniversityKinds.Graduation(")
              && wiring.Contains("SessionRegistry.Remove(UniversityRules.SessionCharter)") && wiring.Contains("SessionRegistry.Remove(UniversityRules.SessionTerm)") && wiring.Contains("SessionRegistry.Remove(UniversityRules.SessionGraduation)"),
            "universities sources: the three kinds are listed while the universities run and taken out when they stop");
        Check(wiring.Contains("FameCause.University") && wiring.Contains("FameCause.Scandal") && wiring.Contains("Publicised(tenths, FameCause.University)"), "universities sources: Standing moves by the university's own cause, a fall in integrity as a scandal");
        Check(wiring.Contains("private static int Standing(UniPart part, int points, string district)") && wiring.Contains("return fame.Moved(FamePart.Neighbourhood, FameCause.University, points, district);")
              && wiring.Contains("private static int Press(int tenths)") && wiring.Contains("fame.Publicised(tenths, FameCause.University)")
              && Regex.IsMatch(code["UniversityBridges.cs"], @"Func<UniPart, int, string, int> Standing;") && Regex.IsMatch(code["UniversityBridges.cs"], @"Func<int, int> Press;"),
            "universities sources: the bridges to Standing answer the points it really took, not the points asked");
        string day = code["UniversityDirector.Day.cs"];
        Check(Regex.IsMatch(day, @"StandMove move = ApplyStanding\(UniversityRules\.StandingOf\(f\), a\.District\);\s*UniversityRules\.Applied\(f, move\);") && day.Contains("internal static StandMove ApplyStanding(")
              && Regex.IsMatch(day, @"applied\.Neighbourhood = Push\(") && Regex.IsMatch(day, @"applied\.PressTenths = press\(m\.PressTenths\)"),
            "universities sources: results day keeps and tells what Standing took of the table's move, never the table's own figures");
        Check(Regex.IsMatch(day, @"OfferTold\(academies, day\)") && day.Contains("UniversityText.NoticeOffer") && day.Contains("UniversityRules.OfferDue(told, day)") && day.Contains("_state.OfferToldDay[a.Place] = day;")
              && !day.Contains("Offered.Add(a.Place)"),
            "universities sources: an academy that meets the charter's terms is told at most once in seven days, kept in the save, the charter being an offer and not a daily reminder");
        Check(ModSource(@"Sessions\SessionRules.cs").Contains("public bool Offer;") && Regex.IsMatch(ModSource(@"Sessions\SessionDirector.Day.cs"), @"if \(def\.Offer\)\s*\{\s*continue;")
              && ModSource(@"Sessions\SessionDirector.Desk.cs").Contains("if (!Due(def) || def.Offer)"),
            "universities sources: an offer is left out of the desk sessions' one reminder a day and out of the desk's marker");
        string market = code["UniversityDirector.Market.cs"];
        Check(market.Contains("public static string WhyNot()") && market.Contains("_broken ? UniversityText.WhyBroken : _unread && _loaded ? UniversityText.WhyUnread : UniversityText.WhyStarting")
              && !market.Contains("UniversityText.WhyOff") && code["UniversityPage.cs"].Contains("UniversityDirector.WhyNot()") && !code["UniversityPage.cs"].Contains("UniversityText.WhyOff")
              && ModSource(@"Ui\Work\CampusLive.Universities.cs").Contains("UniversityDirector.WhyNot()"),
            "universities sources: when the universities do not run for a reason other than their option and needs, every surface and refusal says that reason, never that the option is off");
        Check(Regex.IsMatch(market, @"UniversityRules\.StopOf\(f, lever, way\)[\s\S]*?return stop;") && market.Contains("UniLever.Places, way"),
            "universities sources: a lever at the end of its range, or places the staff already hold, answers why instead of passing in silence");
        string kit = ModSource(@"Ui\Work\CampusLive.Universities.cs");
        Check(kit.Contains("_uniPlaces[act.Arg]") && !Regex.IsMatch(Regex.Match(kit, @"private bool UniDo\([\s\S]*").Value, @"Listed\(") && kit.Contains("_uniPlaces.Add(_uniAcademies[i].Place)"),
            "universities sources: a press on the kit's tab means the academy of the row the player saw, not the list as it is by then");
        Check(Regex.IsMatch(kit, @"_uniAcademies\.Count == 0[\s\S]*?t\.NoteText = t\.EmptyBody") && kit.Contains("\"reallife_university_row_offered\"") && code["UniversityPage.cs"].Contains("UniversityText.RowOffered")
              && code["UniversityPage.cs"].Contains("\"offered\", f.Places") && kit.Contains("\"offered\", f.Places"),
            "universities sources: both interfaces say how to start a university with no academy, and show the places offered beside the places open");
        string wire = ModSource(@"Wiring\Wiring.cs");
        int connectSchools = wire.IndexOf("Step(\"the schools\", SchoolLinks.Connect);", StringComparison.Ordinal), connectUni = wire.IndexOf("Step(\"the universities\", UniversityLinks.Connect);", StringComparison.Ordinal);
        int disconnectSchools = wire.IndexOf("Step(\"the schools\", SchoolLinks.Disconnect);", StringComparison.Ordinal), disconnectUni = wire.IndexOf("Step(\"the universities\", UniversityLinks.Disconnect);", StringComparison.Ordinal);
        Check(connectSchools > 0 && connectUni > connectSchools && disconnectUni > 0 && disconnectUni < disconnectSchools, "universities sources: connected after the schools, disconnected before them");
        Check(ModSource(@"Fame\FameModel.cs").Contains("University = 31") && ModSource(@"Fame\FameStore.cs").Contains("(int)FameCause.University + 1") && ModSource(@"Fame\FameText.cs").Contains("\"reallife_fame_cause_31\"")
              && (int)FameCause.University == 31, "universities sources: FameCause.University is 31, in the save's causes and in the cause's words");
        Check(ModSource(@"Core\Settings.cs").Contains("PrivateUniversityId = \"private_university\"") && ModSource(@"Core\Settings.cs").Contains("PrivateUniversity = Bool(modId, PrivateUniversityId, PrivateUniversity)")
              && ModSource(@"Core\Settings.cs").Contains("public static bool PrivateUniversity = true;") && ModSource(@"Meta\OptionsTree.cs").Contains("S(\"universities\").For(\"universities\").Opt(\"private_university\", \"careers_study\", \"careers_family\", \"living_population\", \"living_desks\")")
              && ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"universities\", CityScope.NewYork") && ModSource(@"Core\FeatureOwners.cs").Contains("{ \"RealLifeOverhaul.Universities\", \"universities\" }"),
            "universities sources: the option, on by default, in the settings, the options tree, the city lines and the feature owners");
        Check(ModSource(@"Core\RealLifeOverhaulMod.cs").Contains("Guard.Add<Universities.UniversityDirector>(_root)") && ModSource(@"Core\BusinessMoves.cs").Contains("Follow(\"universities\""),
            "universities sources: the director is added behind the guard and a moved academy keeps its charter");
        string family = ModSource(@"Careers\CareersDirector.Family.cs");
        Check(family.Contains("if (CharteredAsUniversity(reg))") && family.Contains("CareersBridges.Chartered(PlaceRules.Key(reg.StreetName, reg.StreetNumber))"),
            "universities sources: a chartered academy's course fees are the university's own, never booked twice");
        Check(ModSource(@"Careers\CampusApp.cs").Contains("case TabUniversities: table = WriteUniversities(box); break;") && ModSource(@"Careers\CampusApp.Universities.cs").Contains("CareersBridges.UniversityTab")
              && ModSource(@"Ui\Work\CampusLive.cs").Contains("Universities(d)") && ModSource(@"Ui\Work\CampusLive.Universities.cs").Contains("Opens = true"), "universities sources: the Campus tab on the old interface and on the kit");
        Check(ModSource(@"Ui\Work\CampusLive.Universities.cs").Contains("UniversityDirector.Fee(place, +1)") && ModSource(@"Ui\Work\CampusLive.Universities.cs").Contains("UniversityDirector.Go(place)")
              && !Regex.IsMatch(ModSource(@"Ui\Work\CampusLive.Universities.cs"), @"Found\(|CharterApply|SessionRegistry"), "universities sources: the kit's tab pulls the director's levers and only sets the way to the desk; nothing is started from it");
        Check(ModSource(@"Careers\AcademyType.cs").Contains("\"University\", \"College\"") && UniversityRules.AcademyType == "reallife:businesstype_academy", "universities sources: the academy is found in BizMan as a University and a College, and its type is the one the kinds are held at");
        string tests = code["UniversityDirector.Tests.cs"], guide = code["UniversityGuide.cs"];
        foreach (string line in new[] { "lack", "charter", "results day", "board", "back" })
        {
            Check(tests.Contains("\"Universities check (" + line + ")") && guide.Contains("\"Universities check (" + line + ")\""), "universities sources: the test '" + line + "' writes its line and is in Options > Tests");
        }
        Check(guide.Contains("[DescribesFeature]") && guide.Contains(".Data(UniversityStore.Key, UniversityStore.TestKey)") && guide.Contains(".ResetData(UniversityDirector.Forget)") && guide.Contains(".Cleanup("),
            "universities sources: the feature entry holds its option, its save lines, its reset and its clean-up");
        string game = code["UniversityGame.cs"];
        Check(code["UniversityDirector.Day.cs"].Contains("UniversityGame.Academies") && game.Contains("TalentGame.Businesses(Mine)") && ModSource(@"Tech\People\TalentGame.cs").Contains("GoingPublic.Mine(reg)"),
            "universities sources: only the player's own academies are read (the tech firms' list of the player's businesses, which leaves other players' out)");
        Check(director.Contains("UniversityGame.InSession") && director.Contains("Needs()") && Regex.IsMatch(director, @"Needs\(\)\s*\{\s*if \(!Settings\.PrivateUniversity\)"), "universities sources: the option decides first, and a session says so in the log");
        Check(Regex.IsMatch(code["UniversityDirector.Market.cs"], @"WhyNot\(\)[\s\S]*?Needs\(\)[\s\S]*?NotNow\(\) => WhyNot\(\)") && Regex.IsMatch(code["UniversityDirector.Sessions.cs"], @"CharterBlocked[\s\S]*?NotNow\(\)") && code["UniversityDirector.Sessions.cs"].Contains("TermBlocked")
              && code["UniversityDirector.Sessions.cs"].Contains("GraduationBlocked"), "universities sources: every lever and every kind answers the option first, and says why not");
    }

    // ---------------------------------------------------------------- the texts

    private static void UniTextChecks()
    {
        var keys = new SortedSet<string>();
        foreach (string file in new[] { @"Universities\UniversityText.cs", @"Universities\UniversityGuide.cs", @"Universities\UniversityKinds.cs", @"Universities\UniversityRules.cs", @"Universities\UniversityPage.cs",
                     @"Universities\UniversityLeague.cs", @"Universities\UniversityDirector.Paper.cs",
                     @"Universities\UniversityDirector.cs", @"Universities\UniversityDirector.Tests.cs", @"Careers\CampusApp.Universities.cs", @"Ui\Work\CampusLive.Universities.cs" })
        {
            foreach (Match m in Regex.Matches(ModSource(file), "\"(reallife_(?:university_|meta_title_universities|guide_universities|transaction_university_)[a-z0-9_]*)\""))
            {
                keys.Add(m.Groups[1].Value);
            }
        }
        foreach (string k in new[] { "reallife_opt_sec_universities", "reallife_opt_tip_private_university", "reallife_fame_cause_31" })
        {
            keys.Add(k);
        }
        foreach (string k in keys.Where(k => k.StartsWith("reallife_transaction_university_") && !k.EndsWith("_label")).ToList())
        {
            keys.Add(k + "_label");
        }
        foreach (SessionDef d in new[] { UniversityKinds.Charter(null, null, null), UniversityKinds.Term(null, null, null), UniversityKinds.Graduation(null, null, null) })
        {
            keys.Add(d.TitleKey);
            keys.Add(d.AboutKey);
            foreach (SessionStep s in d.Steps)
            {
                keys.Add(s.TitleKey);
                foreach (SessionChoice c in s.Choices)
                {
                    keys.Add(c.NameKey);
                    keys.Add(c.TradeKey);
                }
            }
        }
        Check(keys.Count > 150, "universities texts: their keys are found: " + keys.Count);
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("universities texts", words, codes))
        {
            return;
        }
        int missing = 0, styled = 0, places = 0;
        foreach (string key in keys)
        {
            if (!words[0].TryGetValue(key, out string english) || english.Length == 0)
            {
                missing++;
                Check(false, "universities texts: " + key + " is in en.json");
                continue;
            }
            if (english.Contains('!') || english.Contains((char)0x2014) || english.Contains((char)0x2013) || english.Replace("\n- ", "\n").StartsWith("- ") || english.Replace("\n- ", "\n").Contains(" - ") || english.Contains(';'))
            {
                styled++;
                Check(false, "universities texts: " + key + " has no exclamation mark, dash or semicolon in en");
            }
            for (int l = 1; l < words.Length; l++)
            {
                // a language that lacks a key of the universities reads it in English until its translation is made; one that has it holds the same placeholders
                if (words[l].TryGetValue(key, out string value) && value.Length > 0 && value != english)
                {
                    var mine = new SortedSet<string>(Regex.Matches(value, @"\{[a-z_]+\}").Select(m => m.Value));
                    var theirs = new SortedSet<string>(Regex.Matches(english, @"\{[a-z_]+\}").Select(m => m.Value));
                    if (!mine.SetEquals(theirs))
                    {
                        places++;
                        Check(false, "universities texts: " + key + " has the English text's placeholders in " + codes[l]);
                    }
                }
            }
        }
        Check(missing == 0 && styled == 0 && places == 0, "universities texts: every key of the universities is in en.json, in the style, and has its placeholders wherever it is translated");
        foreach (string notice in keys.Where(k => k.Contains("_notice_") || k.Contains("_test_") || k.Contains("_why_")))
        {
            Check(words[0].TryGetValue(notice, out string text) && text.Length <= 240, "universities texts: the notice " + notice + " is 240 characters at most in en");
        }
        string tip = words[0].TryGetValue("reallife_opt_tip_private_university", out string t) ? t : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32, "universities texts: the option's tip is 190 characters and 32 words at most (" + tip.Length + ", " + tip.Split(' ').Length + ")");
        string label = words[0].TryGetValue("reallife_university_enabled", out string lbl) ? lbl : string.Empty;
        Check(label.Length > 0 && label.Length <= 60 && label.Split(' ').Length <= 9 && !label.Contains('('), "universities texts: the option's label is nine words and 60 characters at most, with no tail");
        // every placeholder a notice names is one the code fills
        string director = ModSource(@"Universities\UniversityDirector.Day.cs") + ModSource(@"Universities\UniversityDirector.Sessions.cs") + ModSource(@"Universities\UniversityDirector.Tests.cs");
        foreach (string key in new[] { "reallife_university_notice_chartered", "reallife_university_notice_term", "reallife_university_notice_term_2", "reallife_university_notice_term_3", "reallife_university_notice_term_4",
                     "reallife_university_notice_results", "reallife_university_notice_results_2", "reallife_university_notice_results_3", "reallife_university_notice_results_4", "reallife_university_notice_audit",
                     "reallife_university_notice_graduation_2", "reallife_university_notice_graduation_3", "reallife_university_notice_withdrawn",
                     "reallife_university_notice_lapsed", "reallife_university_notice_board", "reallife_university_notice_graduation", "reallife_university_notice_offer" })
        {
            string text = words[0].TryGetValue(key, out string v) ? v : string.Empty;
            var named = Regex.Matches(text, @"\{([a-z_]+)\}").Select(m => m.Groups[1].Value).Distinct().ToList();
            Check(text.Length > 0 && named.All(n => director.Contains("\"" + n + "\"")), "universities texts: every name in " + key + " is one the code fills (" + string.Join(", ", named) + ")");
        }
        // the Guide's figures are all facts the entry fills
        string guideText = words[0].TryGetValue("reallife_guide_universities", out string g) ? g : string.Empty;
        string entry = ModSource(@"Universities\UniversityGuide.cs");
        var facts = Regex.Matches(guideText, @"\{(uni_[a-z_]+)\}").Select(m => m.Groups[1].Value).Distinct().ToList();
        Check(facts.Count > 10 && facts.All(f => entry.Contains("\"" + f + "\"")), "universities texts: every figure of the Guide page is a fact the entry fills (" + facts.Count + ")");
        Check(Regex.Matches(guideText, @"<b>([^<]+)</b>").Select(m => m.Groups[1].Value).Distinct().All(n => n.Length > 0), "universities texts: the Guide page's bold names are whole");
    }

    // Every file the line holds comes back: a 65th place takes the room of the oldest file with no charter, and a chartered one is never the one dropped at a save.
    private static void UniFilesMost()
    {
        var state = new UniState();
        for (int i = 1; i <= UniversityStore.FilesMost + 6; i++)
        {
            UniFile f = UniversityRules.Start(i + " Elm Street", (int)UniFocus.Teaching, 1, 360);
            f.Chartered = i % 2 == 0 ? 0 : 1;   // the even ones are withdrawn
            state.AddFile(f);
        }
        UniState back = UniversityStore.Read(UniversityStore.Write(state), out _);
        string lastPlace = (UniversityStore.FilesMost + 5) + " Elm Street";   // the last chartered one
        Check(state.Files.Count == UniversityStore.FilesMost && back.Files.Count == state.Files.Count && back.Charter(lastPlace) != null && state.Charter(lastPlace) != null,
              "universities: past the line's bound a new place takes the room of the oldest withdrawn file, so every charter comes back from the save");
    }
}
