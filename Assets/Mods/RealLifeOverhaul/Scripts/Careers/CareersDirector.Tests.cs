using System;
using System.Collections;
using PlayerActivity;
using UI.Elements;
using UI.Notification;

namespace RealLifeOverhaul.Careers
{
    /// <summary>The test buttons of education and careers (options page, Tests): each changes the save as the real thing would and says what it did.</summary>
    public sealed partial class CareersDirector
    {
        private bool TestReady()
        {
            if (_broken || !_studyOn || Save == null)
            {
                Notifications.Show(NotificationType.Warning, "reallife_study_test_off", null, 8f);
                return false;
            }
            return true;
        }

        /// <summary>A class of the first course under way, now and here (first aid is enrolled on free if there is none).</summary>
        public void TestClass()
        {
            if (!TestReady())
            {
                return;
            }
            try
            {
                Enrolment e = null;
                for (int i = 0; i < _study.Courses.Count && e == null; i++)
                {
                    e = _study.Courses[i].Stage == (int)EnrolStage.Studying && _study.Courses[i].Def.Timetabled ? _study.Courses[i] : null;
                }
                if (e == null)
                {
                    e = new Enrolment { Course = StudyCatalogue.FirstAid, Start = Save.Day, Instalments = 1 };
                    _study.Courses.Add(e);
                }
                e.SettledDay = Math.Min(e.SettledDay, Save.Day - 1);
                CourseDef c = e.Def;
                string busy = Offer(new Sitting(this, SittingKind.Class, c.Id, c.Hours * 60, CareersText.Course(c.Id), true,
                    CareersText.T("reallife_study_skip_class", "number", (e.Seen + 1).ToString(), "of", c.Sessions.ToString())));
                Logger?.Info("Careers test: a class of " + c.Key + (busy == null ? " offered." : " not offered (" + busy + ")."));
                if (busy != null)
                {
                    Notifications.Show(NotificationType.Warning, busy, null, 8f);
                }
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>The exam of the first course under way, marked now as if it had been sat.</summary>
        public void TestExam()
        {
            if (!TestReady())
            {
                return;
            }
            try
            {
                if (_study.Courses.Count == 0)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_study_test_no_course", null, 8f);
                    return;
                }
                Enrolment e = _study.Courses[0];
                if (e.Stage == (int)EnrolStage.Studying)
                {
                    e.Stage = (int)EnrolStage.Exam;
                    e.ExamFrom = Save.Day;
                    e.ExamTo = Save.Day + StudyCatalogue.ExamWindowDays;
                }
                Logger?.Info("Careers test: the exam of " + e.Def.Key + " marked now.");
                Examine(e, Save.Day);
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        private bool WorkReady()
        {
            if (!TestReady())
            {
                return false;
            }
            if (!_workOn)
            {
                Notifications.Show(NotificationType.Warning, "reallife_work_test_off", null, 8f);
                return false;
            }
            return true;
        }

        /// <summary>An offer now for the first vacancy the player could hold (or the first of all), as if the interview had gone well.</summary>
        public void TestOffer()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                WorkFile w = _study.Work;
                Vacancies(Save.Day);
                Opening pick = null;
                for (int i = 0; i < w.Openings.Count && pick == null; i++)
                {
                    pick = ProRules.Qualified(_study, w.Openings[i].Def, w.Openings[i].Rank) ? w.Openings[i] : null;
                }
                if (pick == null && w.Openings.Count > 0)
                {
                    pick = w.Openings[0];
                }
                if (pick == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_work_test_none", null, 8f);
                    return;
                }
                var a = new Application { Day = Save.Day, Score = Math.Max(70, ProRules.HireScore(CandidateFor(pick))) };
                pick.CopyTo(a.Post);
                Offer(a, Save.Day);
                w.Remember(a, Save.Day);
                Logger?.Info("Careers test: an offer from " + pick.Employer + " for " + pick.Def.Key + " rank " + pick.Rank + ".");
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>The newest application still waiting for an answer turned down now, as the employer would, so the same post there is barred (ProRules.ReapplyDays).</summary>
        public void TestReject()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                WorkFile w = _study.Work;
                Application pick = null;
                for (int i = w.Applications.Count - 1; i >= 0 && pick == null; i--)
                {
                    int stage = w.Applications[i].Stage;
                    pick = stage == (int)ApplyStep.Sent || stage == (int)ApplyStep.Interview ? w.Applications[i] : null;
                }
                if (pick == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_work_test_no_application", null, 8f);
                    return;
                }
                pick.Reject(Save.Day);
                Tell2(NotificationType.Info, "reallife_work_note_rejected", Data("employer", CareersText.Employer(pick.Post.Employer), "title", CareersText.Title(pick.Post.Prof, pick.Post.Rank)),
                    TabApplications, CareerApp.ApplicationRow + pick.Post.Id);
                Logger?.Info("Careers test: the application to " + pick.Post.Employer + " for " + pick.Post.Def.Key + " rank " + pick.Post.Rank + " turned down on day " + Save.Day
                             + "; the same post there can be applied for again from day " + ProRules.ReapplyFrom(Save.Day) + ".");
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        // The job the working day tests use: the player's own, or the city's first vacancy given now (null, said, if none); today not yet counted.
        private Job TestJob()
        {
            WorkFile w = _study.Work;
            if (w.Job == null)
            {
                Vacancies(Save.Day);
                if (w.Openings.Count == 0)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_work_test_none", null, 8f);
                    return null;
                }
                var a = new Application { Day = Save.Day, Score = 70 };
                w.Openings[0].CopyTo(a.Post);
                a.Offer = a.Post.Pay;
                Begin(a, Save.Day);
            }
            Job j = w.Job;
            j.TodayDay = Save.Day;
            j.SettledDay = Math.Min(j.SettledDay, Save.Day - 1);
            return j;
        }

        /// <summary>
        /// A job now at the business at an address, for another feature's test (Uptown's offices, through the wiring): the
        /// first rung of the first profession of the catalogue its type employs that the player could hold now, else of the
        /// first it employs at all, worked on site, as if the interview had gone well. A job held elsewhere ends first as a
        /// resignation (on the CV, said in Player.log). Null when hired, else the locale key of the notice saying why not.
        /// </summary>
        public string TestJobAt(string street, int number)
        {
            if (_broken || !_studyOn || Save == null)
            {
                return "reallife_study_test_off";
            }
            if (!_workOn)
            {
                return "reallife_work_test_off";
            }
            try
            {
                WorkFile w = _study.Work;
                if (w.Job != null && w.Job.Post.Street == street && w.Job.Post.Number == number)
                {
                    Logger?.Info("Careers test: the player works at " + w.Job.Post.Employer + " already, as " + w.Job.Def.Key + " rank " + w.Job.Post.Rank + ".");
                    return null;
                }
                EmployerRef at = WorkGame.EmployerAt(street, number);
                Profession pick = null, first = null;
                for (int i = 0; at != null && i < ProCatalogue.All.Length && pick == null; i++)
                {
                    Profession p = ProCatalogue.All[i];
                    if (p.Public || !ProCatalogue.Holds(at.Professions, p, at.Type))
                    {
                        continue;
                    }
                    first = first ?? p;
                    pick = ProRules.Qualified(_study, p, 0) ? p : null;
                }
                pick = pick ?? first;
                if (pick == null)
                {
                    Logger?.Info("Careers test: no job at " + street + " " + number + ": "
                                 + (at == null ? "no business there that employs a profession" : "its type " + at.Type + " employs none of the catalogue's") + ".");
                    return "reallife_work_test_none";
                }
                if (w.Job != null)
                {
                    Logger?.Info("Careers test: the job at " + w.Job.Post.Employer + " ends as a resignation for the job at " + at.Name + ".");
                    EndJob(LeaveReason.Resigned, Save.Day, false);
                }
                var a = new Application { Day = Save.Day, Score = 70 };
                Opening o = a.Post;
                o.Id = w.Next();
                o.Prof = pick.Id;
                o.Rank = 0;
                o.Kind = (int)at.Kind;
                o.Employer = at.Name;
                o.Street = at.Street;
                o.Number = at.Number;
                o.Rival = at.Rival;
                o.Pay = ProRules.PostPay(pick, 0, at.Kind, CareersBridges.ShortageOf(pick.Family));
                o.Work = (int)WorkMode.OnSite;   // the test is of the day at a desk in the office, never from home
                o.From = o.To = Save.Day;
                o.Via = (int)Via.Board;
                a.Offer = o.Pay;
                Begin(a, Save.Day);
                Logger?.Info("Careers test: a job as " + pick.Key + " at " + at.Name + " (" + at.Type + ") at " + street + " " + number + ", worked on site.");
                Changed();
                return null;
            }
            catch (Exception e)
            {
                Fault("a test", e);
                return "reallife_work_test_none";
            }
        }

        /// <summary>
        /// How many of the city's open posts today (made now if the day has not made them, the same by the seed) are at a
        /// place <paramref name="at"/> picks, and how many are open in all: what Uptown's offices' census counts. One pass.
        /// </summary>
        public int OpeningsAt(Func<string, int, bool> at, out int all)
        {
            all = 0;
            if (!_workOn || _study == null || Save == null || at == null)
            {
                return 0;
            }
            VacanciesNow();
            int found = 0, day = Save.Day;
            System.Collections.Generic.List<Opening> open = _study.Work.Openings;
            for (int i = 0; i < open.Count; i++)
            {
                if (open[i].Open(day))
                {
                    all++;
                    found += at(open[i].Street, open[i].Number) ? 1 : 0;
                }
            }
            return found;
        }

        /// <summary>The rest of a working day now, here, whatever the hour and the place (a job is given for it if there is none).</summary>
        public void TestWorkDay()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                Job j = TestJob();
                if (j == null)
                {
                    return;
                }
                Profession p = j.Def;
                string busy = Offer(new Sitting(this, SittingKind.Work, 0, p.Hours * 60, CareersText.Fill("reallife_work_skip_title", "title", CareersText.Title(j.Post.Prof, j.Post.Rank),
                    "employer", CareersText.Employer(j.Post.Employer)), true, CareersText.T("reallife_work_skip_pay", "pay", CareersText.Rate(Prices.At(j.Pay)))));
                if (busy != null)
                {
                    Notifications.Show(NotificationType.Warning, busy, null, 8f);
                }
                Logger?.Info("Careers test: a working day at " + j.Post.Employer + (busy == null ? " offered." : " not offered (" + busy + ")."));
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>The rest of a working day begun now at the computer at home, whatever the hour and the job's days from home (a job is given if there is none).</summary>
        public void TestComputerWork()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                ComputerController computer = CareersGame.AtHome() ? DeskGame.HomeComputer() : null;
                string why = computer == null ? "reallife_work_test_no_computer" : SeatBusy();   // away from home there is none
                Job j = why == null ? TestJob() : null;
                if (why == null && j == null)
                {
                    return;   // no vacancy in the city: said
                }
                if (why == null)
                {
                    why = StartAtComputer(computer, DaySitting(j, j.Def.Hours * 60), j.Post.Employer);
                    Changed();
                }
                Logger?.Info("Careers test: a working day at the computer at home " + (why == null ? "begun (" + j.Post.Employer + ")." : "not begun (" + why + ")."));
                if (why != null)
                {
                    Notifications.Show(NotificationType.Warning, why, null, 8f);
                }
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>
        /// An interview this hour at the employer nearest the player with a vacancy worked on site: begun at once by its entrance
        /// (in at the door, the black screen, out again), else set for this hour with the employer as the destination.
        /// </summary>
        public void TestInterviewPlace()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                WorkFile w = _study.Work;
                if (w.Openings.Count == 0)
                {
                    Vacancies(Save.Day);
                }
                Opening pick = null;
                float near = float.MaxValue;
                for (int i = 0; i < w.Openings.Count; i++)
                {
                    Opening o = w.Openings[i];
                    if (o.Work == (int)WorkMode.Remote || string.IsNullOrEmpty(o.Street) || !TestInterviewFree(o))
                    {
                        continue;
                    }
                    float d = InterviewGame.Distance(o.Street, o.Number);
                    if (d < near)
                    {
                        near = d;
                        pick = o;
                    }
                }
                if (pick == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_work_test_none", null, 8f);
                    return;
                }
                Application a = TestInterviewOf(pick, false);
                string employer = CareersText.Employer(pick.Employer);
                if (!WorkGame.AtWork(pick.Def, a.Post))
                {
                    DeskGame.Route(pick.Street, pick.Number);
                    Tell2(NotificationType.Info, "reallife_work_test_interview_go", Data("employer", employer, "address", WorkGame.Address(pick.Street, pick.Number)),
                        TabApplications, CareerApp.ApplicationRow + a.Post.Id);
                    Logger?.Info("Careers test: an interview at " + pick.Employer + " set for this hour, "
                                 + near.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " m away; it is the destination.");
                    Changed();
                    return;
                }
                string why = Interview(a.Post.Id);
                Logger?.Info("Careers test: an interview at " + pick.Employer + (why == null ? " begun by its entrance." : " not begun (" + why + ")."));
                if (why != null)
                {
                    Notifications.Show(NotificationType.Warning, why, null, 8f);
                }
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>A video interview now at home: at the home's computer when it has one, else on the game's panel where the player stands, with its one word.</summary>
        public void TestInterviewHome()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                if (!CareersGame.AtHome())
                {
                    Notifications.Show(NotificationType.Warning, "reallife_work_why_interview_home", null, 8f);
                    return;
                }
                WorkFile w = _study.Work;
                if (w.Openings.Count == 0)
                {
                    Vacancies(Save.Day);
                }
                Opening pick = null;
                for (int i = 0; i < w.Openings.Count && (pick == null || pick.Work != (int)WorkMode.Remote); i++)
                {
                    Opening o = w.Openings[i];
                    pick = TestInterviewFree(o) && (pick == null || o.Work == (int)WorkMode.Remote) ? o : pick;   // a post worked from home first
                }
                if (pick == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_work_test_none", null, 8f);
                    return;
                }
                Application a = TestInterviewOf(pick, true);
                string why = Interview(a.Post.Id);
                Logger?.Info("Careers test: a video interview with " + pick.Employer + (why == null ? " begun at home." : " not begun (" + why + ")."));
                if (why != null)
                {
                    Notifications.Show(NotificationType.Warning, why, null, 8f);
                }
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        // A vacancy the interview tests may use: none of the player's applications to it has an offer or has been taken.
        private bool TestInterviewFree(Opening o)
        {
            Application a = _study.Work.ApplicationOf(o.Id);
            return a == null || (a.Stage != (int)ApplyStep.Offered && a.Stage != (int)ApplyStep.Accepted);
        }

        // The player's application to a vacancy, made if there is none, invited to an interview this hour as the employer would; by video if asked.
        private Application TestInterviewOf(Opening o, bool video)
        {
            WorkFile w = _study.Work;
            Application a = w.ApplicationOf(o.Id);
            if (a == null)
            {
                a = new Application { Day = Save.Day };
                o.CopyTo(a.Post);
                w.Remember(a, Save.Day);
            }
            if (video)
            {
                a.Post.Work = (int)WorkMode.Remote;
            }
            a.Stage = (int)ApplyStep.Interview;
            a.Score = ProRules.HireScore(CandidateFor(o));
            a.InterviewDay = Save.Day;
            a.InterviewHour = Save.Hour;
            a.Lapse = Save.Day;
            return a;
        }

        /// <summary>The city's vacancies made again now.</summary>
        public void TestVacancies()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                WorkFile w = _study.Work;
                w.Openings.Clear();
                w.OpeningsDay = -1;
                _employersDay = -1;
                Vacancies(Save.Day);
                Notifications.Show(NotificationType.Success, "reallife_work_test_vacancies_done", Data("count", w.Openings.Count.ToString(), "employers", _employers.Count.ToString()), 8f);
                Logger?.Info("Careers test: " + w.Openings.Count + " vacancies made from " + _employers.Count + " employers, " + _offices.Count + " office buildings.");
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        private Job LifeReady()
        {
            if (!WorkReady())
            {
                return null;
            }
            if (!Settings.CareersLife)
            {
                Notifications.Show(NotificationType.Warning, "reallife_life_test_off", null, 8f);
                return null;
            }
            if (_study.Work.Job == null)
            {
                Notifications.Show(NotificationType.Warning, "reallife_life_test_no_job", null, 8f);
                return null;
            }
            return _study.Work.Job;
        }

        /// <summary>A review of the job now, on the days worked so far.</summary>
        public void TestReview()
        {
            Job j = LifeReady();
            if (j == null)
            {
                return;
            }
            try
            {
                Logger?.Info("Careers test: a review at " + j.Post.Employer + " now.");
                Review(j, Save.Day);
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>An office matter to answer now.</summary>
        public void TestMatter()
        {
            Job j = LifeReady();
            if (j == null)
            {
                return;
            }
            try
            {
                j.Politics = -1;
                j.PoliticsDay = Save.Day;
                Matters(j, Save.Day);
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>A search firm's offer now, as if the last review had been a five.</summary>
        public void TestApproach()
        {
            Job j = LifeReady();
            if (j == null)
            {
                return;
            }
            try
            {
                Approach(j, Save.Day, true);
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>A freelance contract offered now, in the profession the player works in or is best qualified for.</summary>
        public void TestContract()
        {
            if (!WorkReady())
            {
                return;
            }
            if (!OwnOn)
            {
                Notifications.Show(NotificationType.Warning, "reallife_own_test_off", null, 8f);
                return;
            }
            try
            {
                WorkFile w = _study.Work;
                int before = w.Contracts.Count;
                OfferContract(Save.Day, 1 + before, true);
                Contract c = w.Contracts.Count > before ? w.Contracts[w.Contracts.Count - 1] : null;
                if (c == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_own_test_none", null, 8f);
                    return;
                }
                Logger?.Info("Careers test: a contract from " + c.Client + " for " + c.Hours + " hours.");
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>The player leaves their job now to found a company, with colleagues, whatever the rung: the notice is skipped.</summary>
        public void TestFound()
        {
            if (!WorkReady())
            {
                return;
            }
            if (!OwnOn || _study.Work.Job == null)
            {
                Notifications.Show(NotificationType.Warning, "reallife_own_test_no_job", null, 8f);
                return;
            }
            try
            {
                Job j = _study.Work.Job;
                j.NonCompete = true;
                _study.Work.ColleaguesCount = OwnRules.ColleaguesMost;
                _study.Work.ColleaguesProf = j.Post.Prof;
                _study.Work.ColleaguesLevel = 1;
                _study.Work.PracticeAfter = -1;
                EndJob(LeaveReason.SpunOut, Save.Day, true);
                Logger?.Info("Careers test: left to found a company, with colleagues, under a restraint clause.");
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }
        /// <summary>The university away from home without an older save (CampusBuilding.Pretend): each press the next of every office taken, its own taken, home.</summary>
        public void TestAway()
        {
            if (!TestReady())
            {
                return;
            }
            if (!UniversityOpen || _campus == null)
            {
                Notifications.Show(NotificationType.Warning, "reallife_degrees_test_off", null, 8f);
                return;
            }
            try
            {
                if (_campus.Building != null && CareersGame.InsideAt(_campus.Street, _campus.Number))
                {
                    Notifications.Show(NotificationType.Warning, "reallife_degrees_test_away_inside", null, 8f);
                    return;
                }
                CampusBuilding.Pretend = (CampusBuilding.Pretend + 1) % 3;
                _campus.Dispose();
                string key = CampusBuilding.Pretend == 1 ? "reallife_degrees_test_away_school" : CampusBuilding.Pretend == 2 ? "reallife_degrees_test_away_office" : "reallife_degrees_test_away_over";
                Notifications.Show(NotificationType.Info, key, null, 10f);
                Logger?.Info("Careers test: the university's places meanwhile, pretence " + CampusBuilding.Pretend + " (1 every office taken, 2 its own building taken, 0 none); it chooses again.");
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>A degree passed now with a first (the first one under way, else law), and its ceremony set for today.</summary>
        public void TestGraduate()
        {
            if (!TestReady())
            {
                return;
            }
            if (!UniversityOpen)
            {
                Notifications.Show(NotificationType.Warning, "reallife_degrees_test_off", null, 8f);
                return;
            }
            try
            {
                Enrolment e = null;
                for (int i = 0; i < _study.Courses.Count && e == null; i++)
                {
                    e = _study.Courses[i].Def != null && _study.Courses[i].Def.Higher ? _study.Courses[i] : null;
                }
                if (e == null)
                {
                    e = new Enrolment { Course = StudyCatalogue.Law, Start = Save.Day, Instalments = 3 };
                    _study.Courses.Add(e);
                }
                e.Seen = e.Done = e.Def.Sessions;
                e.Homework = e.Def.Homework;
                StudyRules.Sit(e, 75, Save.Day);
                Results(e, Save.Day, true);
                _study.GraduationDay = Save.Day;
                Logger?.Info("Careers test: " + e.Def.Key + " passed with a first, its ceremony today at " + CeremonyHour + ":00.");
                Changed();
            }
            catch (Exception ex)
            {
                Fault("a test", ex);
            }
        }

        /// <summary>A tutoring session now, here, whatever the hour (the skill to tutor is given if there is too little).</summary>
        public void TestTutor()
        {
            if (!TestReady())
            {
                return;
            }
            if (!FamilyOn)
            {
                Notifications.Show(NotificationType.Warning, "reallife_family_test_off", null, 8f);
                return;
            }
            try
            {
                int skill = StudyRules.TutorSkill(_study);
                if (StudyRules.Points(_study, skill) < StudyCatalogue.TutorLeast)
                {
                    StudyRules.Learn(_study, Skills.Teaching, StudyCatalogue.TutorLeast * 1000, Save.Day);
                    skill = Skills.Teaching;
                }
                string busy = Offer(new Sitting(this, SittingKind.Tutoring, skill, StudyCatalogue.TutorMinutes, CareersText.T("reallife_family_skip_tutor"), true,
                    CareersText.T("reallife_family_skip_subject", "subject", CareersText.Skill(skill))));
                if (busy != null)
                {
                    Notifications.Show(NotificationType.Warning, busy, null, 8f);
                }
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>Twenty points more in four of the player's skills, one of the trades among them.</summary>
        public void TestSkills()
        {
            if (!TestReady())
            {
                return;
            }
            try
            {
                int day = Save.Day;
                int[] picks = { Tech.TalentCatalogue.Coding, Tech.TalentCatalogue.Accounting, Tech.TalentCatalogue.Law, Skills.Clinical };
                for (int i = 0; i < picks.Length; i++)
                {
                    StudyRules.Learn(_study, picks[i], 20000, day);
                }
                Notifications.Show(NotificationType.Success, "reallife_study_test_skills_done", null, 8f);
                Logger?.Info("Careers test: twenty points added to coding, accounting, law and clinical care.");
                Changed();
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>A class of the first online course under way (the coding bootcamp, enrolled on free, if none) begun now at the computer at home.</summary>
        public void TestComputer()
        {
            if (!TestReady())
            {
                return;
            }
            try
            {
                string why = !CareersGame.AtHome() ? "reallife_study_why_not_home" : DeskGame.UsableComputer() == null ? "reallife_study_why_no_computer" : SeatBusy();
                Enrolment e = null;
                for (int i = 0; why == null && i < _study.Courses.Count && e == null; i++)
                {
                    Enrolment o = _study.Courses[i];
                    e = o.Stage == (int)EnrolStage.Studying && o.Def != null && o.Def.Timetabled && ClassPlayRules.HeldOnline(o.Def, (StudyMode)o.Mode) ? o : null;
                }
                if (why == null && e == null)
                {
                    e = new Enrolment { Course = StudyCatalogue.CodingBootcamp, Start = Save.Day, Instalments = 1 };
                    _study.Courses.Add(e);
                }
                if (why == null)
                {
                    e.SettledDay = Math.Min(e.SettledDay, Save.Day - 1);
                    why = StartAtComputer(DeskGame.UsableComputer(), ClassSitting(e, e.Def.Hours * 60), e.Def.Key);
                    Changed();
                }
                Logger?.Info("Careers test: a class at the computer at home " + (why == null ? "begun (" + e.Def.Key + ")." : "not begun (" + why + ")."));
                if (why != null)
                {
                    Notifications.Show(NotificationType.Warning, why, null, 8f);
                }
            }
            catch (Exception ex)
            {
                Fault("a test", ex);
            }
        }

        /// <summary>
        /// A class of the first course under way (first aid, enrolled on free, if none) at the nearest study desk, begun as a
        /// Going Public session begins it on either machine: the desk's own panel opened as the walk to a classroom ends, then
        /// Going Public's press for the player, which hides the game's panel and presses the first button named Start
        /// (ClassPlayRules.SessionPick), then one check line, PASS once the class is under way. Only this player's class: no
        /// session is pretended, nothing is sent, and the clock and the other players are not touched.
        /// </summary>
        public void TestSessionDesk()
        {
            if (!TestReady())
            {
                return;
            }
            try
            {
                EducationDoorController door = DeskGame.NearestStudyDoor();
                string why = door == null ? "reallife_study_test_session_desk_none" : SeatBusy();
                Enrolment e = null;
                for (int i = 0; why == null && i < _study.Courses.Count && e == null; i++)
                {
                    Enrolment o = _study.Courses[i];
                    e = o.Stage == (int)EnrolStage.Studying && o.Def != null && o.Def.Timetabled ? o : null;
                }
                if (why == null && e == null)
                {
                    e = new Enrolment { Course = StudyCatalogue.FirstAid, Start = Save.Day, Instalments = 1 };
                    _study.Courses.Add(e);
                }
                if (why == null)
                {
                    e.SettledDay = Math.Min(e.SettledDay, Save.Day - 1);
                    CourseDef c = e.Def;
                    Sitting sitting = ClassSitting(e, c.Hours * 60);
                    var offer = new SchoolDesk.DeskOffer
                    {
                        Course = c.Id, Kind = SittingKind.Class, Can = true, Key = StartKey(SittingKind.Class), Title = CareersText.Course(c.Id), Lines = sitting.Lines, Test = sitting
                    };
                    why = OwnDesk(door, offer, false, true, "the nearest study desk (a test)", false) ?? (_desk != null && DeskGame.Shows(_desk) ? null : "reallife_study_why_game_busy");
                    if (why == null)
                    {
                        StartCoroutine(Guard.Routine(SessionPress(_desk, c.Key)));
                        Changed();
                    }
                }
                Logger?.Info("Careers test: a class at the nearest desk as in a Going Public session " + (why == null ? "opened; Going Public's press follows." : "not opened (" + why + ")."));
                if (why != null)
                {
                    Notifications.Show(NotificationType.Warning, why, null, 8f);
                }
            }
            catch (Exception ex)
            {
                Fault("a test", ex);
            }
        }

        // Going Public's press for the player, a frame after the panel opened (it looks every half second), then the check.
        private IEnumerator SessionPress(SchoolDesk desk, string course)
        {
            yield return null;
            ButtonInfo[] buttons = desk.GetButtons();
            int n = buttons != null ? buttons.Length : 0;
            var names = new string[n];
            var on = new bool[n];
            for (int i = 0; i < n; i++)
            {
                names[i] = buttons[i] != null ? buttons[i].name : null;
                on[i] = buttons[i] != null && buttons[i].interactable;
            }
            ClassPlayRules.SessionPick(names, on, out int start, out int cancel);
            if (start >= 0)
            {
                buttons[start].onClick();
            }
            for (int f = 0; f < 4; f++)
            {
                yield return null;   // the desk sets off two frames after its press
            }
            PlayerActivityState state = desk.GetState();
            bool going = desk.Open && (state == PlayerActivityState.MovingTowardsActivity || state == PlayerActivityState.Started || state == PlayerActivityState.Running);
            string fail = start < 0 ? "no button of the desk's is named for Going Public to press (" + string.Join(", ", names) + ")"
                : cancel < 0 ? "Going Public's stand up finds no Cancel" : !going ? "the class did not begin after Going Public's press (" + state + ")" : null;
            Logger?.Info("Careers check (session desk): a class of " + course + " at the nearest study desk, as in a Going Public session: Going Public presses "
                         + (start >= 0 ? "'" + names[start] + "'" : "nothing") + ", its stand up " + (cancel >= 0 ? "'" + names[cancel] + "'" : "nothing")
                         + "; the class is " + (going ? "under way (" + state + ")" : "not under way") + ": " + (fail == null ? "PASS" : "FAIL, " + fail));
            Notifications.Show(fail == null ? NotificationType.Info : NotificationType.Warning,
                fail == null ? "reallife_study_test_session_desk_pass" : "reallife_study_test_session_desk_fail", null, 8f);
        }

        /// <summary>With the home's internet in an outage now, today's online class and a day from home not yet worked go by now, each excused.</summary>
        public void TestOutage()
        {
            if (!TestReady())
            {
                return;
            }
            try
            {
                int day = Save.Day, now = day * 24 * 60 + CareersGame.MinuteOfDay;
                HomeNet net = CareersBridges.HomeNetBetween(now, now);
                if (net != HomeNet.Outage)
                {
                    Logger?.Info("Careers test: an outage's excuse not tried: the home's internet is " + (net == HomeNet.Online ? "up" : "down (" + net + ")") + ", not in an outage.");
                    Notifications.Show(NotificationType.Warning, "reallife_study_test_outage_none", null, 8f);
                    return;
                }
                Enrolment e = null;
                for (int i = 0; i < _study.Courses.Count && e == null; i++)
                {
                    Enrolment o = _study.Courses[i];
                    e = o.Stage == (int)EnrolStage.Studying && o.Def != null && o.Def.Timetabled && ClassPlayRules.HeldOnline(o.Def, (StudyMode)o.Mode) && !InClass(o.Course) ? o : null;
                }
                if (e == null)
                {
                    e = new Enrolment { Course = StudyCatalogue.CodingBootcamp, Start = day, Instalments = 1 };
                    _study.Courses.Add(e);
                }
                e.SettledDay = Math.Min(e.SettledDay, day - 1);
                if (GoneBy(e, day, now, now))
                {
                    AfterClass(e, day, false);
                }
                Job j = _workOn ? _study.Work.Job : null;
                bool workDay = j != null && ProRules.WorkDay(j.Def, day) && ProRules.FromHome((WorkMode)j.Work, day) && day >= j.Hired && j.SettledDay < day
                               && !(j.TodayDay == day && j.TodayMinutes > 0) && !Working;
                if (workDay)
                {
                    SettleDay(j, day, now, now);
                }
                else
                {
                    Notifications.Show(NotificationType.Info, "reallife_study_test_outage_no_day", null, 8f);
                }
                Logger?.Info("Careers test: in the outage, today's class of " + e.Def.Key + " went by (" + e.Excused + " excused in all)"
                             + (workDay ? " and today's working day from home at " + j.Post.Employer + " was settled." : "; no working day from home today to let go by."));
                Changed();
            }
            catch (Exception ex)
            {
                Fault("a test", ex);
            }
        }

        /// <summary>
        /// The player's next working days, and every vacancy's and application's week, against their places' opening hours as the
        /// game keeps them: PASS when none starts or runs while its place is shut. A line each in the log, one notice.
        /// </summary>
        public void TestShiftHours()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                int day = Save.Day, days = 0, shut = 0;
                WorkFile w = _study.Work;
                Job j = w.Job;
                if (j != null && j.Post.Work != (int)WorkMode.Remote && WorkGame.OpenWeek(j.Post.Street, j.Post.Number, _week))
                {
                    Profession p = j.Def;
                    for (int d = day, n = 0; n < 7; d++, n++)
                    {
                        if (!ProRules.WorkDay(p, d) || d < j.Hired || ProRules.FromHome((WorkMode)j.Work, d))
                        {
                            continue;
                        }
                        int open = _week[OpenHoursRules.Weekday(d)];
                        bool ok = OpenHoursRules.Covers(open, p.Hour, p.Hours);
                        days++;
                        shut += ok ? 0 : 1;
                        Logger?.Info("Careers check (shift hours): the job at " + j.Post.Employer + ", day " + d + " " + Span(p.Hour, p.Hours) + ", open " + OpenText(open) + ": "
                                     + (ok ? "PASS" : "FAIL, it starts or runs while the place is shut"));
                    }
                }
                for (int i = 0; i < w.Openings.Count + w.Applications.Count; i++)
                {
                    Opening o = i < w.Openings.Count ? w.Openings[i] : w.Applications[i - w.Openings.Count].Post;
                    if (o.Work == (int)WorkMode.Remote || !WorkGame.OpenWeek(o.Street, o.Number, _week))
                    {
                        continue;
                    }
                    Profession p = o.Def;
                    int week = OpenHoursRules.Pack(p.Days, p.Hour, p.Hours);
                    int wrong = OpenHoursRules.Count(p.Days & ~OpenHoursRules.DaysCovered(p.Days, p.Hour, p.Hours, _week));
                    days += OpenHoursRules.Count(p.Days);
                    shut += wrong;
                    Logger?.Info("Careers check (shift hours): " + (i < w.Openings.Count ? "the vacancy" : "the application") + " for " + p.Key + " at " + o.Employer + ", " + Week(week)
                                 + ": " + (wrong == 0 ? "PASS" : "FAIL, " + wrong + " of its days start or run while the place is shut"));
                }
                if (days == 0)
                {
                    Notifications.Show(NotificationType.Info, "reallife_work_test_shift_hours_none", null, 8f);
                    return;
                }
                Notifications.Show(shut == 0 ? NotificationType.Success : NotificationType.Error, shut == 0 ? "reallife_work_test_shift_hours_pass" : "reallife_work_test_shift_hours_fail",
                    Data("count", days.ToString(), "shut", shut.ToString()), 10f);
                Logger?.Info("Careers check (shift hours): " + days + " working days against their places' opening hours, " + shut + " while shut: " + (shut == 0 ? "PASS" : "FAIL"));
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        /// <summary>
        /// The owner's case made again: a warehouse job as a save from before the fit holds it, on the profession's 06:00 at a
        /// business of the city that opens later, with the two warnings its shut mornings gave. The load's pass is run on it:
        /// PASS when its week moves inside the opening hours, the warnings are taken back, and a morning shut at the old start
        /// is excused. Given as the job if the player has none, so it can be gone to and worked; otherwise checked on a copy.
        /// </summary>
        public void TestForklift()
        {
            if (!WorkReady())
            {
                return;
            }
            try
            {
                int day = Save.Day;
                ReadEmployers(day);
                Profession own = ProCatalogue.Find(ProCatalogue.Warehouse);
                int oldWeek = OpenHoursRules.Pack(own.Days, own.Hour, own.Hours);
                EmployerRef at = null;
                for (int pass = 0; pass < 2 && at == null; pass++)
                {
                    for (int i = 0; i < _employers.Count && at == null; i++)
                    {
                        EmployerRef e = _employers[i];
                        bool employs = ProCatalogue.Holds(e.Professions, own, e.Type);
                        if ((pass == 0) == employs && WorkGame.OpenWeek(e.Street, e.Number, _week) && OpenHoursRules.AnyShut(oldWeek, _week)
                            && OpenHoursRules.Fit(own.Days, own.Hour, own.Hours, _week) != 0)
                        {
                            at = e;   // a place that employs warehouse staff first, else any business shut at the old start
                        }
                    }
                }
                if (at == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_work_test_forklift_none", Data("start", CareersText.Hour(own.Hour)), 8f);
                    Logger?.Info("Careers check (forklift case): no business of the city keeps hours shut at " + own.Hour.ToString("00") + ":00 on a working day; not set up.");
                    return;
                }
                WorkFile w = _study.Work;
                bool given = w.Job == null;
                var j = new Job { Hired = day - 7, RankDay = day - 7, ReviewDay = day - 7, Work = (int)WorkMode.OnSite, SettledDay = day - 1, Due = 2, Absent = 2, Warnings = 2 };
                j.Post.Id = given ? w.Next() : 0;
                j.Post.Prof = ProCatalogue.Warehouse;
                j.Post.Kind = (int)at.Kind;
                j.Post.Employer = at.Name;
                j.Post.Street = at.Street;
                j.Post.Number = at.Number;
                j.Post.Rival = at.Rival;
                j.Post.Pay = j.Pay = ProRules.PostPay(own, 0, at.Kind, 0);
                j.Post.Work = (int)WorkMode.OnSite;
                j.Post.From = j.Post.To = day;
                j.Post.Shift = 0;   // as a save from before the fit holds it: the profession's own 06:00
                if (given)
                {
                    w.Job = j;
                }
                KeepJobShift(j, day, true);
                WorkGame.OpenWeek(at.Street, at.Number, _week);
                bool moved = j.Post.Shift != 0 && j.Post.Shift != oldWeek && !OpenHoursRules.AnyShut(j.Post.Shift, _week);
                bool righted = j.Warnings == 0 && j.Absent == 0;
                var old = new Job { Hired = j.Hired, Work = j.Work };
                j.Post.CopyTo(old.Post);
                old.Post.Shift = oldWeek;
                int shutMorning = -1;
                for (int d = day; d < day + 7 && shutMorning < 0; d++)
                {
                    shutMorning = ProRules.WorkDay(old.Def, d) && OpenHoursRules.StartsShut(oldWeek, _week, OpenHoursRules.Weekday(d)) ? d : -1;
                }
                bool excused = shutMorning >= 0 && ShutExcused(old, shutMorning);
                bool ok = moved && righted && excused;
                Logger?.Info("Careers check (forklift case): a warehouse job at " + at.Name + " (" + at.Street + " " + at.Number + "), open on Monday " + OpenText(_week[0])
                             + "; the old week " + Week(oldWeek) + " now " + Week(j.Post.Shift) + " (" + (moved ? "inside its hours" : "NOT inside its hours") + "), warnings "
                             + j.Warnings + " and missed days " + j.Absent + " after the load's pass, a morning shut at the old start " + (excused ? "excused" : "NOT excused")
                             + (given ? "; given as the player's job" : "; checked on a copy, the player's own job kept") + ": " + (ok ? "PASS" : "FAIL"));
                Notifications.Show(ok ? NotificationType.Success : NotificationType.Error, ok ? "reallife_work_test_forklift_pass" : "reallife_work_test_forklift_fail",
                    Data("employer", CareersText.Employer(at.Name), "hours", CareersText.Hours(j.Def), "start", CareersText.Hour(own.Hour)), 12f);
                if (given)
                {
                    Changed();
                }
            }
            catch (Exception e)
            {
                Fault("a test", e);
            }
        }

        private static string Span(int hour, int hours) => hour.ToString("00") + ":00 to " + ((hour + hours) % 24).ToString("00") + ":00";

        // A day's opening hours as runs of hours for the log: "08-20", or "shut".
        private static string OpenText(int mask)
        {
            var b = new System.Text.StringBuilder(24);
            for (int h = 0; h < 24; h++)
            {
                if ((mask >> h & 1) == 0 || (h > 0 && (mask >> (h - 1) & 1) != 0))
                {
                    continue;
                }
                int end = h;
                while (end < 24 && (mask >> end & 1) != 0)
                {
                    end++;
                }
                b.Append(b.Length > 0 ? ", " : string.Empty).Append(h.ToString("00")).Append('-').Append(end.ToString("00"));
            }
            return b.Length > 0 ? b.ToString() : "shut";
        }
    }
}
