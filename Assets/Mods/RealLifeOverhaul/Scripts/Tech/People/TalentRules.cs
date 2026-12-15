using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What a professional's day was, as read from the game, for <see cref="TalentRules.Mood"/>.</summary>
    public struct WorkDay
    {
        public int Day, Year;        // today, and the game's year in days
        public int Hours;            // hours worked today
        public int WeekHours;        // hours worked this week so far
        public int MainPoints;       // the main skill in whole points
        public bool Mentored;        // a senior of the family works at the same place and has room for one more
        public int Paid, Going;      // cents an hour: what they are paid and the going rate for their role and skill
        public int Esteem;           // the player's standing as an employer, -10 to 10
        public bool OnCall;          // their business promises uptime and they keep it running
        public bool Wanted;          // the arrangement they would like is the one they have
        public int Comfort;          // thousandths of morale their workplace's comfort adds, 0 to 100
    }

    /// <summary>The rules of professionals. Game-free; every roll is <see cref="TechRandom"/>'s, so the same save gives the same people.</summary>
    public static class TalentRules
    {
        /// <summary>The level a main skill is held at for a role: the highest whose least it reaches, within the role's levels.</summary>
        public static int LevelFor(int mainPoints, RoleDef role)
        {
            int level = role.LeastLevel;
            for (int l = role.LeastLevel; l <= role.MostLevel; l++)
            {
                if (mainPoints >= TalentCatalogue.LevelSkillLeast[l])
                {
                    level = l;
                }
            }
            return level;
        }

        /// <summary>A role for somebody hired under a game skill: a wanted role their skill fits, else a roll; -1 if the skill has none.</summary>
        public static int Pick(string gameSkill, int[] wanted, int wantedCount, int seed, int n)
        {
            for (int i = 0; wanted != null && i < wantedCount && i < wanted.Length; i++)
            {
                RoleDef r = TalentCatalogue.Role(wanted[i]);
                if (r.GameSkill == gameSkill && r.InGame)
                {
                    return r.Id;
                }
            }
            var roles = new int[TalentCatalogue.RoleCount];
            int count = TalentCatalogue.RolesOf(gameSkill, roles);
            if (count == 0)
            {
                return -1;
            }
            int roll = TechRandom.Range(seed, n, 11, 0, 0, count);   // count + 1 faces: the first has two
            return roles[roll >= count ? 0 : roll];
        }

        /// <summary>A newcomer's file for a role at a level; for the game's employees the game's skill stands in for Main.</summary>
        public static Profile Make(int seed, int n, int role, int level, int day)
        {
            RoleDef r = TalentCatalogue.Role(role);
            level = TalentCatalogue.Clamp(level, r.LeastLevel, r.MostLevel);
            int least = TalentCatalogue.LevelSkillLeast[level], most = TalentCatalogue.LevelSkillMost[level];
            var p = new Profile
            {
                Role = r.Id,
                Level = level,
                Main = TechRandom.Range(seed, n, 1, 0, least, most) * 1000,
                A = TechRandom.Range(seed, n, 2, 0, least, most) * 1000,
                B = Math.Max(5, TechRandom.Range(seed, n, 3, 0, least - 10, most - 5)) * 1000,
                YearsDays = TechRandom.Range(seed, n, 4, 0, TalentCatalogue.LevelYearsLeast[level] * 365, TalentCatalogue.LevelYearsMost[level] * 365),
                School = School(seed, n, r, level),
                Morale = TalentCatalogue.MoraleStart,
                Joined = day,
                LevelDay = day,
                Female = TechRandom.Mille(seed, n, 5) < 500,
                Record = TechRandom.Mille(seed, n, 6) < 40
            };
            p.Age = 21 + p.YearsDays / 365 + TechRandom.Range(seed, n, 7, 0, 0, 6);
            if (level >= TalentCatalogue.Senior)
            {
                for (int c = 0; c < TalentCatalogue.Certs.Length; c++)
                {
                    TalentCatalogue.CertDef cert = TalentCatalogue.Certs[c];
                    int score = p.ScoreOf(cert.Skill);
                    if (score >= cert.Needs && TechRandom.Mille(seed, n, 20 + c) < 350)
                    {
                        p.Certs |= 1 << c;
                    }
                }
            }
            return p;
        }

        private static int School(int seed, int n, RoleDef r, int level)
        {
            int roll = TechRandom.Mille(seed, n, 8);
            bool degree = r.Family == Family.Data || r.Family == Family.Corporate || r.Family == Family.Built || r.Id == TalentCatalogue.ResearchScientist;
            if (r.Id == TalentCatalogue.ResearchScientist)
            {
                return roll < 600 ? TalentCatalogue.Doctorate : TalentCatalogue.Master;
            }
            if (degree)
            {
                return roll < 120 && level >= TalentCatalogue.Senior ? TalentCatalogue.Doctorate : roll < 450 ? TalentCatalogue.Master : TalentCatalogue.Bachelor;
            }
            if (r.Family == Family.Support)
            {
                return roll < 450 ? TalentCatalogue.Diploma : roll < 750 ? TalentCatalogue.SelfTaught : TalentCatalogue.Bachelor;
            }
            return roll < 120 ? TalentCatalogue.SelfTaught
                : roll < 300 ? TalentCatalogue.Bootcamp
                : roll < 420 ? TalentCatalogue.Diploma
                : roll < 850 ? TalentCatalogue.Bachelor
                : TalentCatalogue.Master;
        }

        /// <summary>Moves the hours count to a new day; where it was not running the game's own figures stand in (-1 for none).</summary>
        public static void RollHours(Profile p, int day, int gameYesterday, int gameToday)
        {
            if (p.WorkDay == day)
            {
                return;
            }
            if (p.WorkDay == day - 1)
            {
                p.PrevDay = p.WorkDay;
                p.PrevHours = Math.Max(0, p.WorkHours);
            }
            else if (gameYesterday >= 0)
            {
                p.PrevDay = day - 1;
                p.PrevHours = Math.Min(24, gameYesterday);
            }
            else
            {
                p.PrevDay = p.WorkDay;
                p.PrevHours = Math.Max(0, p.WorkHours);
            }
            bool running = p.WorkDay == day - 1;
            p.WorkDay = day;
            p.WorkHours = !running && gameToday > 0 ? Math.Min(24, gameToday) : 0;
        }

        /// <summary>The hours counted for a professional on a day: the day being counted, the day before it, or none.</summary>
        public static int HoursOn(Profile p, int day)
        {
            return day == p.WorkDay ? Math.Max(0, p.WorkHours) : day == p.PrevDay ? Math.Max(0, p.PrevHours) : 0;
        }

        /// <summary>Output in thousandths of a mid-level's in good heart, by level, skill, morale and burnout; nothing while off sick.</summary>
        public static int Output(Profile p, int mainPoints, int day)
        {
            if (p.Sick)
            {
                return 0;
            }
            int skill = (mainPoints * 1000 + p.A + p.B) / 3;           // thousandths of a point
            long o = TalentCatalogue.LevelOutput[TalentCatalogue.Clamp(p.Level, 0, TalentCatalogue.Levels - 1)];
            o = o * (600 + skill * 8 / 1000) / 1000;
            o = o * (700 + p.Morale * 400 / 1000) / 1000;
            o = o * (2000 - p.Burnout) / 2000;
            if (p.Managing)
            {
                o = o * FirmManagerCatalogue.OwnWorkShare / 1000;   // a firm's manager spends part of their hours running the team
            }
            return (int)Math.Max(0, o);
        }

        /// <summary>How often their work needs doing again, thousandths: 300 at a skill of 0, 30 at 100, more when burnt out.</summary>
        public static int Faults(Profile p, int mainPoints)
        {
            int skill = (mainPoints * 1000 + p.A * 2) / 3 / 1000;
            return Math.Max(30, 300 - skill * 27 / 10) * (1000 + p.Burnout / 2) / 1000;
        }

        /// <summary>A day's learning on the specialisms. Returns the thousandths of a point a mentor adds to the main skill.</summary>
        public static int Learn(Profile p, int hours, bool mentored)
        {
            if (hours <= 0)
            {
                return 0;
            }
            int school = TalentCatalogue.SchoolLearning[TalentCatalogue.Clamp(p.School, 0, TalentCatalogue.Schools - 1)];
            int mentor = mentored ? 1000 + TalentCatalogue.MentorBonus : 1000;
            p.A = Grow(p.A, hours, school, mentor);
            p.B = Grow(p.B, hours, school, mentor);
            if (!mentored)
            {
                return 0;
            }
            return hours * TalentCatalogue.MainLearnPerHour;
        }

        private static int Grow(int score, int hours, int school, int mentor)
        {
            long gain = (long)hours * TalentCatalogue.LearnPerHour * (100000 - score) / 100000;
            gain = gain * school / 1000 * mentor / 1000;
            return (int)Math.Min(100000, score + Math.Max(0, gain));
        }

        /// <summary>The day's move of burnout, and of morale an eighth of the way to <see cref="MoraleTarget"/>.</summary>
        public static void Mood(Profile p, in WorkDay d)
        {
            int dayShare = TalentCatalogue.BurnoutLong / 5;
            if (d.Hours <= 0)
            {
                p.Burnout -= TalentCatalogue.BurnoutRest * 2;
            }
            else if (d.Hours > dayShare || d.WeekHours > TalentCatalogue.BurnoutLong)
            {
                p.Burnout += Math.Max(1, d.Hours - dayShare) * TalentCatalogue.BurnoutPerHour;
            }
            else
            {
                p.Burnout -= TalentCatalogue.BurnoutRest;
            }
            if (d.OnCall)
            {
                p.Burnout += 6;
            }
            p.Burnout = TalentCatalogue.Clamp(p.Burnout, 0, 1000);
            int target = MoraleTarget(p, d);
            p.Morale = TalentCatalogue.Clamp(p.Morale + (target - p.Morale) / 8, 0, 1000);
        }

        /// <summary>Where morale is heading, thousandths: 600, moved by pay against the going rate, standing, burnout, a recent rise and the arrangement.</summary>
        public static int MoraleTarget(Profile p, in WorkDay d)
        {
            int target = 600;
            if (d.Going > 0)
            {
                target += TalentCatalogue.Clamp((int)((long)(d.Paid - d.Going) * 2000 / d.Going), -250, 200);
            }
            target += TalentCatalogue.Clamp(d.Esteem, -10, 10) * 15;
            target -= p.Burnout / 3;
            if (d.Day - p.RecognisedDay < TalentCatalogue.Scaled(60, d.Year))
            {
                target += 80;
            }
            target += d.Wanted ? 40 : -30;
            target += TalentCatalogue.Clamp(d.Comfort, 0, 100);
            if (p.Rating == 1)
            {
                target -= 60;
            }
            if (p.NoticeEnd > 0)
            {
                target -= 150;
            }
            return TalentCatalogue.Clamp(target, 0, 1000);
        }

        /// <summary>What morale moves the game's satisfaction by in a day: a few points towards it at most.</summary>
        public static float GameMood(Profile p, float satisfaction)
        {
            float want = p.Morale / 10f;
            float step = TalentCatalogue.MoodToGame;
            return Math.Max(-step, Math.Min(step, (want - satisfaction) / 4f));
        }

        /// <summary>A burnt-out professional goes off sick for the day now and then: 0 to 999 against this.</summary>
        public static int SickChance(Profile p)
        {
            return p.Burnout <= TalentCatalogue.BurnoutSick ? 0 : (p.Burnout - TalentCatalogue.BurnoutSick) / 2;
        }

        /// <summary>
        /// True if the professional goes off sick for the day: only while the option "Staff pay, raises, strikes and sick pay" is on (a sick day is staff trouble, so a
        /// player who switched staff trouble off has none), and then by their burnout and the day's seeded roll.
        /// </summary>
        public static bool GoesSick(bool staffPay, int seed, Profile p, int day)
        {
            return staffPay && TechRandom.Mille(seed, TechRandom.Of(p.Id), day, 91) < SickChance(p);
        }

        /// <summary>True if burnout makes them hand in their notice today.</summary>
        public static bool BurnsOut(int seed, Profile p, int day)
        {
            return p.Burnout > TalentCatalogue.BurnoutQuit && p.NoticeEnd == 0 && TechRandom.Mille(seed, TechRandom.Of(p.Id), day, 31) < 30;
        }

        /// <summary>The first review: half a year after joining.</summary>
        public static int FirstReview(int day, int year)
        {
            return day + Math.Max(7, year / TalentCatalogue.ReviewsAYear);
        }

        /// <summary>A review: a rating of 1 to 5, a 4 or 5 asking for a rise unless one is resting. Returns the rating.</summary>
        public static int Review(Profile p, int seed, int day, int year, int mainPoints)
        {
            int level = TalentCatalogue.Clamp(p.Level, 0, TalentCatalogue.Levels - 1);
            int least = TalentCatalogue.LevelSkillLeast[level], most = TalentCatalogue.LevelSkillMost[level];
            int skill = (mainPoints * 2 + p.A / 1000 + p.B / 1000) / 4;
            int place = most > least ? (skill - least) * 1000 / (most - least) : 500;   // 0 at the band's foot, 1000 at its top
            int score = place / 2 + p.Morale / 4 - p.Burnout / 4 + TechRandom.Range(seed, TechRandom.Of(p.Id), day, 41, -120, 120) + 125;
            int rating = score < 150 ? 1 : score < 330 ? 2 : score < 560 ? 3 : score < 760 ? 4 : 5;
            p.Rating = rating;
            p.LowRuns = rating == 1 ? p.LowRuns + 1 : 0;
            p.RaiseAsk = !CanRise(p, day) ? 0 : rating == 4 ? TalentCatalogue.ReviewRiseBp : rating == 5 ? TalentCatalogue.ReviewRiseBp * 2 : 0;
            p.AskEnd = p.RaiseAsk > 0 ? day + TalentCatalogue.AskDays : 0;
            p.ReviewDay = day + Math.Max(7, year / TalentCatalogue.ReviewsAYear);
            p.PromoteEnd = 0;   // a fresh review opens a fresh window, also for one whose last promotion lapsed
            return rating;
        }

        /// <summary>True if a promotion is open: a good rating, long enough at the level, the skill near the next band and a level left in the role.</summary>
        public static bool CanPromote(Profile p, int day, int year, int mainPoints)
        {
            RoleDef r = p.Def;
            return p.Rating >= TalentCatalogue.PromoteRating && p.Level < r.MostLevel && p.Level + 1 < TalentCatalogue.Levels && p.NoticeEnd == 0 && p.PromoteEnd >= 0
                   && day - p.LevelDay >= TalentCatalogue.Scaled(TalentCatalogue.PromoteDaysInLevel, year)
                   && mainPoints >= TalentCatalogue.LevelSkillLeast[p.Level + 1] - 5;
        }

        /// <summary>True if somebody waits for the player's answer: a request for a rise, a rival's offer or an open promotion. What the Open Roles badge counts.</summary>
        public static bool Waits(Profile p, int day, int year, int mainPoints)
        {
            return p.RaiseAsk > 0 || OfferOpen(p, day) || CanPromote(p, day, year, mainPoints);
        }

        /// <summary>
        /// The day's clock on what waits for an answer, so that nothing waits for ever. A promotion seen open starts a window of
        /// <see cref="TalentCatalogue.PromoteOpenDays"/> and lapses when it ends (true, once) until the next review; one that closed by itself
        /// is forgotten. A request for a rise from a save that kept no end day gets one. A rival's offer and a request already end by their days.
        /// </summary>
        public static bool Clock(Profile p, int day, int year, int mainPoints)
        {
            if (p.RaiseAsk > 0 && p.AskEnd <= 0)
            {
                p.AskEnd = day + TalentCatalogue.AskDays;
            }
            if (!CanPromote(p, day, year, mainPoints))
            {
                p.PromoteEnd = p.PromoteEnd > 0 ? 0 : p.PromoteEnd;
                return false;
            }
            if (p.PromoteEnd == 0)
            {
                p.PromoteEnd = day + TalentCatalogue.PromoteOpenDays;
                return false;
            }
            if (day < p.PromoteEnd)
            {
                return false;
            }
            p.PromoteEnd = -1;
            return true;
        }

        public static void Promote(Profile p, int day)
        {
            p.PromoteEnd = 0;
            p.Level = Math.Min(p.Level + 1, p.Def.MostLevel);
            p.LevelDay = day;
            p.RecognisedDay = day;
            p.RaiseAsk = 0;
            p.Morale = Math.Min(1000, p.Morale + 120);
        }

        /// <summary>True if a rise or promotion may be given today: the last is at least <see cref="WageRules.PeriodDays"/> behind.</summary>
        public static bool CanRise(Profile p, int day)
        {
            return WageRules.Due(p.RecognisedDay, day);
        }

        /// <summary>A rise given: recognised, and any request from the last review settled, since one left open would only lapse into a refusal.</summary>
        public static void Raised(Profile p, int day, int bp)
        {
            p.RecognisedDay = day;
            p.Morale = Math.Min(1000, p.Morale + Math.Min(150, bp / 10));
            p.RaiseAsk = 0;
            p.AskEnd = 0;
        }

        /// <summary>A request for a rise refused, or left unanswered until it lapsed: morale falls.</summary>
        public static void Refused(Profile p)
        {
            p.RaiseAsk = 0;
            p.AskEnd = 0;
            p.Morale = Math.Max(0, p.Morale - TalentCatalogue.RefuseMorale);
        }

        /// <summary>The arrangement a professional would like: on site, hybrid or from home (hybrid where the role cannot be done from home).</summary>
        public static Arrangement Wants(Profile p, int seed)
        {
            int roll = TechRandom.Mille(seed, TechRandom.Of(p.Id), 71);
            if (roll < 200)
            {
                return Arrangement.OnSite;
            }
            return roll < 750 || !p.Def.Remote ? Arrangement.Hybrid : Arrangement.Remote;
        }

        /// <summary>True if they have the arrangement they want; hybrid does for one of the game's employees who would rather be at home.</summary>
        public static bool Content(Profile p, int seed)
        {
            Arrangement want = Wants(p, seed), have = (Arrangement)p.Work;
            return want == have || (want == Arrangement.Remote && have == Arrangement.Hybrid && !p.Payroll);
        }

        /// <summary>A role changed within the skill: the level is kept inside the new role's.</summary>
        public static void Move(Profile p, int role)
        {
            RoleDef r = TalentCatalogue.Role(role);
            p.Role = r.Id;
            p.Level = TalentCatalogue.Clamp(p.Level, r.LeastLevel, r.MostLevel);
        }

        public static bool OnProbation(Profile p, int day, int year)
        {
            return day - p.Joined < TalentCatalogue.Scaled(TalentCatalogue.ProbationDays, year);
        }

        /// <summary>Whole years of service, counted in the game's years.</summary>
        public static int ServiceYears(Profile p, int day, int year)
        {
            return Math.Max(0, day - p.Joined) / Math.Max(60, year);
        }

        /// <summary>The notice either side gives: a week on probation, else a week for each year of service, between a week and twelve.</summary>
        public static int NoticeDays(Profile p, int day, int year)
        {
            if (OnProbation(p, day, year))
            {
                return TalentCatalogue.ProbationNotice;
            }
            return TalentCatalogue.Clamp(TalentCatalogue.NoticePerYear * Math.Max(1, ServiceYears(p, day, year)), TalentCatalogue.NoticeLeast,
                TalentCatalogue.NoticeMost);
        }

        /// <summary>Severance on a lay-off: a week's pay a year of service, two at least; none on probation or for any other leaving.</summary>
        public static long Severance(Profile p, int day, int year, int weekCents, LeaveKind why)
        {
            if (why != LeaveKind.LaidOff || OnProbation(p, day, year))
            {
                return 0;
            }
            int weeks = Math.Max(TalentCatalogue.SeveranceLeastWeeks, ServiceYears(p, day, year) * TalentCatalogue.SeveranceWeeksPerYear);
            return (long)weeks * Math.Max(0, weekCents);
        }

        /// <summary>True if a dismissal would be fair: still on probation, or two ratings of 1 in a row.</summary>
        public static bool FairDismissal(Profile p, int day, int year)
        {
            return OnProbation(p, day, year) || p.LowRuns >= TalentCatalogue.LowRatingsToGo;
        }

        /// <summary>Notice is served: the day they go and why.</summary>
        public static void Notice(Profile p, int day, int year, LeaveKind why)
        {
            p.Leaving = (int)why;
            p.NoticeEnd = day + (why == LeaveKind.Dismissed ? 0 : NoticeDays(p, day, year));
        }

        /// <summary>Points a course adds to a specialism held at a score: fewer near the top, two at least.</summary>
        public static int CourseGain(int scorePoints)
        {
            return Math.Max(2, TalentCatalogue.CourseGain * (100 - TalentCatalogue.Clamp(scorePoints, 0, 100)) / 100);
        }

        /// <summary>A course's fee at the start's prices: by the points it adds, dearer the better they are already.</summary>
        public static int CourseFee(int scorePoints)
        {
            return CourseGain(scorePoints) * TalentCatalogue.CourseFee * (1000 + TalentCatalogue.Clamp(scorePoints, 0, 100) * 10) / 1000;
        }

        /// <summary>A degree sponsored by the business: the slot is the degree's own (2), and it ends after so many days.</summary>
        public static void StartDegree(Profile p, int day, int days)
        {
            p.CourseSkill = 2;
            p.CourseEnd = day + Math.Max(1, days);
            p.Exam = -1;
        }

        public static void StartCourse(Profile p, int slot, int day, int exam)
        {
            p.CourseSkill = slot == 0 ? 0 : 1;
            p.CourseEnd = day + (exam >= 0 ? TalentCatalogue.ExamDays : TalentCatalogue.CourseDays);
            p.Exam = exam;
        }

        /// <summary>The per cent chance of passing a certificate's exam: two more a point over its score, 5 to 95; none under it.</summary>
        public static int ExamChance(Profile p, int cert)
        {
            TalentCatalogue.CertDef c = TalentCatalogue.Certs[TalentCatalogue.Clamp(cert, 0, TalentCatalogue.CertCount - 1)];
            int score = p.ScoreOf(c.Skill);
            if (score < c.Needs)
            {
                return 0;
            }
            return TalentCatalogue.Clamp(TalentCatalogue.ExamPassBase + 2 * (score - c.Needs), 5, 95);
        }

        /// <summary>A course, exam or degree ending today: 1 course, 2 exam passed, 3 failed, 4 degree; 0 if nothing ended.</summary>
        public static int EndCourse(Profile p, int seed, int day)
        {
            if (p.CourseSkill < 0 || day < p.CourseEnd)
            {
                return 0;
            }
            if (p.CourseSkill == 2)
            {
                // a sponsored degree: both skills up, and the schooling a step (a bachelor's at the least)
                p.A = Math.Min(100000, p.A + TalentCatalogue.DegreeGain * 1000);
                p.B = Math.Min(100000, p.B + TalentCatalogue.DegreeGain * 1000);
                p.School = Math.Min(TalentCatalogue.Doctorate, Math.Max(TalentCatalogue.Bachelor, p.School + 1));
                p.Morale = Math.Min(1000, p.Morale + TalentCatalogue.ExamMoraleUp);
                p.CourseSkill = -1;
                return 4;
            }
            int result;
            if (p.Exam >= 0)
            {
                bool pass = TechRandom.Range(seed, TechRandom.Of(p.Id), day, 51, 1, 100) <= ExamChance(p, p.Exam);
                if (pass)
                {
                    p.Certs |= 1 << p.Exam;
                    p.Morale = Math.Min(1000, p.Morale + TalentCatalogue.ExamMoraleUp);
                }
                result = pass ? 2 : 3;
            }
            else
            {
                int score = p.Slot(p.CourseSkill) / 1000;
                int gained = Math.Min(100000, p.Slot(p.CourseSkill) + CourseGain(score) * 1000);
                if (p.CourseSkill == 0)
                {
                    p.A = gained;
                }
                else
                {
                    p.B = gained;
                }
                result = 1;
            }
            p.CourseSkill = -1;
            p.Exam = -1;
            return result;
        }

        /// <summary>What the certificates held add to a professional's going rate, basis points.</summary>
        public static int CertPayBp(Profile p)
        {
            int bp = 0;
            for (int c = 0; c < TalentCatalogue.CertCount; c++)
            {
                bp += p.Has(c) ? TalentCatalogue.Certs[c].PayBp : 0;
            }
            return Math.Min(1500, bp);
        }

        /// <summary>The going rate, cents an hour: the game's wage for the main skill by the role's pay, the shortage and certificates; at least the floor.</summary>
        public static int Going(int gameRateCents, RoleDef role, int shortage, int certBp, int levelBp = 0)
        {
            long rate = (long)gameRateCents * role.Pay / 1000;
            rate = rate * Math.Max(500, shortage) / 1000;
            rate = rate * (10000 + certBp + levelBp) / 10000;
            return (int)Math.Max(TalentCatalogue.RateLeast, rate);
        }

        /// <summary>
        /// True if a rival could come for them today: a senior or above, not working a notice, with no earlier approach resting. Asked before the market's
        /// shortage and the rivals' pull at their workplace are looked up, which most professionals (juniors and mids) never need.
        /// </summary>
        public static bool Approachable(Profile p, int day)
        {
            return p.Level >= TalentCatalogue.PoachLevel && p.NoticeEnd <= 0 && p.PoachDay <= day;
        }

        /// <summary>
        /// Whether a rival comes for a senior or above today; <paramref name="pull"/>, thousandths, is how hard rivals pull at
        /// their workplace (a game studio whose hit paid its team no bonus pulls hard: StudioRules.Pull).
        /// </summary>
        public static bool Approached(int seed, Profile p, int day, int shortage, int esteem, int paid, int going, int pull = 1000)
        {
            if (!Approachable(p, day))
            {
                return false;
            }
            long chance = TalentCatalogue.PoachChance * 1000L;   // millionths
            chance = chance * Math.Max(500, shortage) / 1000;
            chance = chance * (1500 - p.Morale) / 1000;
            if (going > 0 && paid < going)
            {
                chance = chance * (1000 + (going - paid) * 3000L / going) / 1000;
            }
            if (p.NonCompete)
            {
                chance = chance * TalentCatalogue.NonCompetePoach / 1000;
            }
            if (p.Options > 0)
            {
                chance = chance * VentureCatalogue.OptionPoach / 1000;   // unvested options keep people
            }
            chance = chance * (1000 - TalentCatalogue.Clamp(esteem, -10, 10) * 25) / 1000;
            chance = chance * Math.Max(0, pull) / 1000;
            return TechRandom.Hash(seed, TechRandom.Of(p.Id), day, 61) % 1000000u < (uint)Math.Max(0, chance);
        }

        public static void Offer(Profile p, string rival, int day)
        {
            p.PoachBy = rival ?? string.Empty;
            p.PoachBp = TalentCatalogue.PoachPremiumBp;
            p.PoachDay = day + TalentCatalogue.PoachAnswerDays;
        }

        /// <summary>True while a rival's offer waits for an answer.</summary>
        public static bool OfferOpen(Profile p, int day)
        {
            return p.PoachBp > 0 && day <= p.PoachDay;
        }

        /// <summary>
        /// Whether the tech sector's own rival's offer to somebody gives way: the game's own rival offer to them has opened
        /// (its special rivals choose whom they want, and the mod cannot stop them) while the sector's offer is in hand
        /// (waiting, or unanswered on its last day) or the notice they work after one runs. One rival's offer to an employee
        /// at a time: the game's, in their messages, then decides alone whether they stay. A notice the player gave, or one
        /// for burning out, is not an offer's and stands.
        /// </summary>
        public static bool GivesWay(Profile p, bool gameOffer)
        {
            return gameOffer && (p.PoachBp > 0 || (p.NoticeEnd > 0 && p.Leaving == (int)LeaveKind.Poached));
        }

        /// <summary>True while the sector has a rival's offer in hand for somebody (waiting, or unanswered on its last day) or a departure (any notice).</summary>
        public static bool Holds(Profile p)
        {
            return p.PoachBp > 0 || p.NoticeEnd > 0;
        }

        /// <summary>The sector's offer and the notice after it called off, as if never made; no new approach while this one is fresh.</summary>
        public static void GiveWay(Profile p, int day)
        {
            p.PoachBp = 0;
            p.PoachDay = Math.Max(p.PoachDay, day + TalentCatalogue.PoachRestDays);
            if (p.Leaving == (int)LeaveKind.Poached)
            {
                p.Leaving = (int)LeaveKind.None;
                p.NoticeEnd = 0;
            }
        }

        /// <summary>
        /// A request for a rise and a rival's offer in hand called off, for the option that switches raises and rivals' offers off:
        /// nobody is refused or lets go for it. The rest after an offer is kept, so that none follows the day the option is on again.
        /// </summary>
        public static void StandDown(Profile p)
        {
            p.RaiseAsk = 0;
            p.AskEnd = 0;
            p.PoachBp = 0;
        }

        /// <summary>The rival's offer answered: matched with a rise, or not and they hand in their notice.</summary>
        public static void Answer(Profile p, bool match, int day, int year)
        {
            if (match)
            {
                Raised(p, day, p.PoachBp);
            }
            else
            {
                Notice(p, day, year, LeaveKind.Poached);
            }
            p.PoachBp = 0;
            p.PoachDay = day + TalentCatalogue.PoachRestDays;   // no second approach while this one is fresh
        }
    }
}
