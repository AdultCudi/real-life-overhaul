using System;
using RealLifeOverhaul.Schools;

namespace RealLifeOverhaul.Universities
{
    /// <summary>What a day's pass did to a university that the player should hear of.</summary>
    [Flags]
    public enum UniDayFlags
    {
        None = 0,
        TermStarted = 1,    // the students of a new term were admitted
        Results = 2,        // it was results day
        Audited = 4,        // an audit of grade inflation found it out
        Withdrawn = 8,      // the council withdrew its charter (a second probation in a row)
        Capped = 16         // students left because its staff or places no longer held them
    }

    /// <summary>A lever the player has on a university of theirs.</summary>
    public enum UniLever
    {
        Fee = 0,
        Places = 1,
        Scholar = 2
    }

    /// <summary>Why a lever's step would change nothing: the end of its range it is at, or the staff already holding the places.</summary>
    public enum UniStop
    {
        None = 0,
        Least = 1,
        Most = 2,
        Staff = 3
    }

    /// <summary>What a charter still lacks, in the order the terms are looked at.</summary>
    public enum CharterNeed
    {
        None = 0,
        Chartered = 1,   // it is a university already
        Open = 2,        // the academy has not been open long enough
        Staff = 3,
        Desks = 4,
        Degree = 5,
        Cash = 6
    }

    /// <summary>The facts a charter is judged on; <see cref="UniversityRules.NoDesks"/> for a desk count that is not known (the app is not at the desk).</summary>
    public struct CharterAsk
    {
        public bool Chartered;
        public int DaysOpen, Staff, Desks;
        public bool Degree;
        public long Cash, Fee;
    }

    /// <summary>What a results day moved in Standing, as figures: parts in points (each within the day's most), the press in tenths of a point of recognition.</summary>
    public struct StandMove
    {
        public int Neighbourhood, Customers, Workers, Integrity, PressTenths;
    }

    /// <summary>
    /// The player's private universities (docs/features/universities.md): a chartered academy takes students by its name, fee and
    /// scholarships from the city's pool, teaches them as well as its dean, its staff and its ratio allow, and on results day earns
    /// a mark, the council's accreditation and a place in the city's opinion. Every answer comes from the file, the day and fixed
    /// figures, chance by FNV-1a hashes: the same on every machine in any order. The calendar is the schools' (<see cref="SchoolRules"/>).
    /// Game-free (EconomyCheck's UniversityChecks). COST: nothing per frame; a day's pass over the files.
    /// </summary>
    public static class UniversityRules
    {
        public const string AcademyType = "reallife:businesstype_academy";   // Careers/AcademyType.Type, held equal by the checks
        public const string SessionCharter = "uni_charter", SessionTerm = "uni_term", SessionGraduation = "uni_graduation";

        public const int NoDesks = -1;              // a desk count not known
        public const int PoolLeast = 400;           // the city's students, never fewer: a small or paused city never starves the market
        public const int FairFee = 100;             // a student's day the city calls fair (a school child is 60)
        public const int FeeLeast = 40, FeeMost = 300, FeeStep = 10;
        public const int PlacesPerStaff = 18;       // places never above this many to a member of staff: a student's teaching needs a teacher
        public const int PlacesMost = 800, PlacesStep = 10, PlacesStart = 90;
        public const int ScholarMost = 25, ScholarStep = 5;   // per cent of places free; each point lifts intake two
        public const int RatioTarget = 15;          // students to a member of staff at which the staff teach as well as they can
        public const long CharterFee = 600000;      // whole money at the start's prices: about 55 days of a small university's takings
        public const int CharterDays = 14;          // days the academy has been open
        public const int CharterStaff = 5;
        public const int CharterDesks = 6;          // computer workstations with chairs (SessionDef.DesksLeast)
        public const int StartName = 400;           // tenths of a point: a new university is lesser known than the city's
        public const int GrantDay = 12;             // a student's day of research grants while its focus is research
        public const int GraduationDays = 5;        // days after results day graduation day may be held
        public const int LectureMost = 120;         // minutes of the dean's lectures a term counts
        public const int LectureTerms = 3;          // terms from one results day to the next: their lectures are added up, and results day counts their average
        public const int LectureYearMost = LectureMost * LectureTerms;   // what a file keeps of them between two results days
        public const int AuditGap = 8;              // points its results must stand over what it earned before an audit is rolled
        public const int AuditChance = 35;          // per cent
        public const int AuditName = 80;            // tenths of the name a found audit costs
        public const int GoneDays = 30;             // days its academy may be missing before the charter lapses
        public const int OfferEvery = 7;            // days between two notices that an academy meets the charter's terms (kept in the save, so a load does not tell it again)

        /// <summary>Whether the notice that an academy meets the charter's terms is due: never told (0), told a week or more ago, or told on a day that is not yet (an edited save).</summary>
        public static bool OfferDue(int toldDay, int today)
        {
            return toldDay <= 0 || toldDay > today || today - toldDay >= OfferEvery;
        }
        public const int FameDayMost = 8;           // Standing's day's most for a part (Fame/FameRules.DayMost, held equal by the checks)
        public const int DatesNone = 0;

        public const int FeedMost = 8;              // points of intake the pupils of the player's own schools may add
        public const int FeedPer = 25;              // pupils that make one of them

        public static readonly int[] LectureMinutes = { 0, 60, 120 };   // the term board's third step: none, one hour, two hours

        // ---------------------------------------------------------------- a charter

        /// <summary>
        /// The first term of a charter an academy lacks, or None when all are met. A desk count of <see cref="NoDesks"/> is not judged here
        /// (the desk's own panel counts the furniture).
        /// </summary>
        public static CharterNeed CharterMet(CharterAsk a)
        {
            if (a.Chartered)
            {
                return CharterNeed.Chartered;
            }
            if (a.DaysOpen < CharterDays)
            {
                return CharterNeed.Open;
            }
            if (a.Staff < CharterStaff)
            {
                return CharterNeed.Staff;
            }
            if (a.Desks != NoDesks && a.Desks < CharterDesks)
            {
                return CharterNeed.Desks;
            }
            if (!a.Degree)
            {
                return CharterNeed.Degree;
            }
            return a.Cash < a.Fee ? CharterNeed.Cash : CharterNeed.None;
        }

        /// <summary>A university as a charter makes it: the academy's place, the focus chosen, the catalogue's start; admitted at once, its term board waived for the term it began in.</summary>
        public static UniFile Start(string place, int focus, int day, int year)
        {
            int term = SchoolRules.TermOf(day, year);
            return new UniFile
            {
                Place = place ?? string.Empty, Chartered = Math.Max(1, day), Focus = SchoolRules.Clamp(focus, 0, 2), Places = PlacesStart, Fee = FairFee, Name = StartName, BoardTerm = term,
                Year = ResultsPassed(day, year) ? SchoolRules.YearOf(day, year) : SchoolRules.YearOf(day, year) - 1
            };
        }

        /// <summary>True from results day to the year's end: a charter given after it waits for next year's.</summary>
        public static bool ResultsPassed(int day, int year)
        {
            year = Math.Max(1, year);
            int dayOfYear = (Math.Max(1, day) - 1) % year + 1;
            return dayOfYear >= Math.Max(1, year * 2 / 3);
        }

        // ---------------------------------------------------------------- the student market

        /// <summary>The city's students the universities share: its living students, never fewer than <see cref="PoolLeast"/>.</summary>
        public static int Pool(int students) => Math.Max(PoolLeast, students);

        /// <summary>
        /// A university's pull on the city's students: its name squared, its fee against the fair one (dearer pulls less, never nothing), and its
        /// scholarships; a careers college is judged on four fifths of its fee. 0 with no places open or no charter.
        /// </summary>
        public static double Pull(UniFile f)
        {
            if (f == null || !f.Active || f.Gone > 0 || PlacesOpen(f) <= 0)
            {
                return 0.0;
            }
            double name = SchoolRules.Clamp(f.Name, 0, 1000) / 1000.0;
            double fee = Math.Max(FeeLeast, f.Fee) * (f.Focus == (int)UniFocus.Careers ? 0.8 : 1.0);
            return name * name * Math.Pow(FairFee / Math.Max(FeeLeast, fee), 0.8) * (1.0 + f.Scholar / 100.0);
        }

        /// <summary>
        /// The students who want each university this term (into <paramref name="into"/>, by file): the pool shared by pull against the others'
        /// pull, rounded down, the remainders to the largest shares first, ties by place. What the files do not take stays with the others;
        /// with no others the files take it all. Never negative, never more than the pool; the same in any order of the files.
        /// </summary>
        public static void Applications(UniFile[] files, int count, int pool, double othersPull, int[] into)
        {
            double others = Math.Max(0.0, othersPull), total = others;
            for (int i = 0; i < count; i++)
            {
                into[i] = 0;
                total += Pull(files[i]);
            }
            if (total <= 0.0 || pool <= 0)
            {
                return;
            }
            var rest = new double[count + 1];   // the last is the others'
            int given = 0;
            for (int i = 0; i < count; i++)
            {
                double share = pool * Pull(files[i]) / total;
                into[i] = (int)Math.Floor(share);
                rest[i] = share - into[i];
                given += into[i];
            }
            double keep = pool * others / total;
            rest[count] = keep - Math.Floor(keep);
            given += (int)Math.Floor(keep);
            for (int left = pool - given; left > 0; left--)
            {
                int best = count;   // the others win a tie: a file never takes a student the others are owed on equal terms
                for (int i = 0; i < count; i++)
                {
                    if (Pull(files[i]) <= 0.0 || rest[i] < 0.0)
                    {
                        continue;
                    }
                    bool bigger = rest[i] > rest[best] + 1e-12;
                    bool tie = Math.Abs(rest[i] - rest[best]) <= 1e-12 && best < count && string.CompareOrdinal(files[i].Place, files[best].Place) < 0;
                    if (bigger || tie)
                    {
                        best = i;
                    }
                }
                if (best == count)
                {
                    rest[count] = -1.0;
                    if (others <= 0.0)
                    {
                        break;
                    }
                    continue;
                }
                into[best]++;
                rest[best] = -1.0;
            }
        }

        /// <summary>Places a university can hold this term: what the owner offers, the focus's way with them, and never more than its staff can teach.</summary>
        public static int PlacesOpen(UniFile f)
        {
            long cap = (long)Math.Max(0, f.Staff) * PlacesPerStaff;
            return (int)Math.Min(PlacesMost, Math.Min(cap, Focused(f)));
        }

        // What the owner's offer comes to with the focus's way with places (research a tenth fewer, teaching a tenth more), before the staff's cap.
        private static long Focused(UniFile f)
        {
            int offered = Math.Max(0, Math.Min(PlacesMost, f.Places));
            int pct = f.Focus == (int)UniFocus.Research ? 90 : f.Focus == (int)UniFocus.Teaching ? 110 : 100;
            return (long)offered * pct / 100;
        }

        /// <summary>True when the staff's cap, not the places the owner offers, is what holds the places open now: offering more would change nothing until more staff are hired.</summary>
        public static bool StaffHolds(UniFile f) => Focused(f) >= StaffCap(f);

        /// <summary>The most students a university's staff can teach at all, whatever it offers: <see cref="PlacesPerStaff"/> to a member of staff.</summary>
        public static int StaffCap(UniFile f) => (int)Math.Min(PlacesMost, (long)Math.Max(0, f.Staff) * PlacesPerStaff);

        /// <summary>A term's start for one university: its applicants (halved on probation) take the places, the rest wait. The dean's lectures are kept: they are the year's.</summary>
        public static void Admit(UniFile f, int applicants, int term)
        {
            int apps = f.Accreditation == (int)UniAccreditation.Probation ? applicants / 2 : applicants;
            int places = PlacesOpen(f);
            f.Students = Math.Max(0, Math.Min(places, apps));
            f.Waiting = Math.Max(0, apps - places);
            f.Term = term;
        }

        // ---------------------------------------------------------------- teaching and results

        /// <summary>
        /// How well a university teaches, 0 to 100: the dean, the staff's skill and the students to a member of staff against the ratio. The
        /// schools' weights (<see cref="SchoolRules.Teaching"/>): the head 35, the staff 45, the ratio 20.
        /// </summary>
        public static int Teaching(int head, int skill, int staff, int students)
        {
            int ratio = students <= 0 ? 100 : (int)Math.Min(100L, 100L * RatioTarget * Math.Max(0, staff) / students);
            int q = (35 * SchoolRules.Clamp(head, 0, 100) + 45 * SchoolRules.Clamp(skill, 0, 100) + 20 * ratio + 50) / 100;
            return SchoolRules.Clamp(q, 0, 100);
        }

        /// <summary>A file's teaching: research takes three points off it.</summary>
        public static int Teaching(UniFile f)
        {
            int q = Teaching(f.Head, f.Skill, f.Staff, f.Students);
            return SchoolRules.Clamp(q - (f.Focus == (int)UniFocus.Research ? 3 : 0), 0, 100);
        }

        /// <summary>
        /// The ability its students come with, 0 to 100: scholarships lift it, so does a waiting list to choose from, and so do the pupils of the player's own
        /// schools (<see cref="FeedPer"/> of them a point, <see cref="FeedMost"/> at most).
        /// </summary>
        public static int Intake(UniFile f)
        {
            int places = PlacesOpen(f);
            int choice = places <= 0 ? 0 : (int)Math.Min(20L, 20L * Math.Max(0, f.Waiting) / places);
            int feed = Math.Min(FeedMost, Math.Max(0, f.Feed) / FeedPer);
            return SchoolRules.Clamp(45 + 2 * SchoolRules.Clamp(f.Scholar, 0, ScholarMost) + choice + feed, 0, 100);
        }

        /// <summary>
        /// The minutes of lectures a term counts for a file: the year's lectures (those sat at the term boards since the last results day) shared over its
        /// <see cref="LectureTerms"/> terms, so a lecture in any term of the year lifts the results, and two hours in every term lift them most.
        /// </summary>
        public static int TermLectures(UniFile f) => SchoolRules.Clamp(f.Lecture / LectureTerms, 0, LectureMost);

        /// <summary>The dean's own teaching, 0 to 100: the player's Teaching points, half of them with no lectures, all with two hours of them in each term.</summary>
        public static int DeanSkill(int teachingPoints, int lectureMinutes)
        {
            int lectured = SchoolRules.Clamp(lectureMinutes, 0, LectureMost);
            return SchoolRules.Clamp(SchoolRules.Clamp(teachingPoints, 0, 100) * (50 + lectured * 50 / LectureMost) / 100, 0, 100);
        }

        /// <summary>What marking adds to a result: strict -6, fair 0, generous +6.</summary>
        public static int MarkingShift(int marking) => marking == (int)UniMarking.Strict ? -6 : marking == (int)UniMarking.Generous ? 6 : 0;

        /// <summary>The year's luck, the same on every machine: four points either way (two for a teaching university, whose results are steadier).</summary>
        public static int Luck(UniFile f, int year)
        {
            uint span = f.Focus == (int)UniFocus.Teaching ? 5u : 9u;
            return (int)(SchoolRules.Hash(year, PlaceHash(f.Place), 7919) % span) - (int)(span / 2);
        }

        /// <summary>What teaching, intake and name earn, without marking and luck: the measure an audit holds the result against.</summary>
        public static int EarnedOf(UniFile f)
        {
            int score = (55 * Teaching(f) + 25 * Intake(f) + 20 * (SchoolRules.Clamp(f.Name, 0, 1000) / 10) + 50) / 100 + (f.Focus == (int)UniFocus.Careers ? 3 : 0);
            return SchoolRules.Clamp(score, 0, 100);
        }

        /// <summary>A results day's score, per cent of good degrees: what it earned, the marking and the year's luck.</summary>
        public static int ResultsOf(UniFile f, int year)
        {
            return SchoolRules.Clamp(EarnedOf(f) + MarkingShift(f.Marking) + Luck(f, year), 0, 100);
        }

        /// <summary>The council's verdict: full from 55 per cent of good degrees and teaching of 45, probation under 40 or teaching under 35, else provisional.</summary>
        public static UniAccreditation Accredit(int results, int teaching)
        {
            if (results < 40 || teaching < 35)
            {
                return UniAccreditation.Probation;
            }
            return results >= 55 && teaching >= 45 ? UniAccreditation.Full : UniAccreditation.Provisional;
        }

        /// <summary>What a verdict is worth to a university's name, 0 to 100 (none yet: a fair 60).</summary>
        public static int AccreditScore(int accreditation)
        {
            switch ((UniAccreditation)accreditation)
            {
                case UniAccreditation.Full: return 90;
                case UniAccreditation.Provisional: return 55;
                case UniAccreditation.Probation: return 20;
                default: return 60;
            }
        }

        /// <summary>The name its figures earn it, in tenths of a point: results, teaching and its verdict (research adds forty).</summary>
        public static int NameTarget(UniFile f)
        {
            int teaching = Teaching(f);
            int results = f.Results >= 0 ? f.Results : teaching;
            return SchoolRules.Clamp(5 * results + 3 * teaching + 2 * AccreditScore(f.Accreditation) + (f.Focus == (int)UniFocus.Research ? 40 : 0), 0, 1000);
        }

        /// <summary>A day's drift of its name toward what it earns: a thirtieth of the way, a tenth of a point at least.</summary>
        public static void Drift(UniFile f)
        {
            int gap = NameTarget(f) - f.Name;
            if (gap == 0)
            {
                return;
            }
            int step = gap / 30;
            f.Name = SchoolRules.Clamp(f.Name + (step != 0 ? step : Math.Sign(gap)), 0, 1000);
        }

        /// <summary>True when an audit of grade inflation is rolled: generous marking and results well over what it earned. The roll is the same on every call.</summary>
        public static bool AuditRolled(UniFile f, int year, int results, int earned)
        {
            return f.Marking == (int)UniMarking.Generous && results - earned >= AuditGap && SchoolRules.Hash(year, PlaceHash(f.Place), 4243) % 100u < (uint)AuditChance;
        }

        /// <summary>FNV-1a over a place's key: the stable number chance is rolled on.</summary>
        public static int PlaceHash(string place)
        {
            unchecked
            {
                uint h = 2166136261u;
                string s = place ?? string.Empty;
                for (int i = 0; i < s.Length; i++)
                {
                    h = (h ^ s[i]) * 16777619u;
                }
                return (int)h;
            }
        }

        // ---------------------------------------------------------------- the day

        /// <summary>
        /// One day's pass over every university, the league's and the player's (their staff, skill and dean read from the game beforehand): the trusts charter what
        /// they may, a new term admits the students the market gives each, the students are held to the places, the league's owners run their levers and their
        /// accounts, results day marks and accredits every one and may audit, ranks them against each other and settles what each earned in Standing, and the
        /// names drift. <paramref name="flags"/> is by the player's file, <see cref="UniState.LeagueFlags"/> by the league's. In a Going Public session
        /// (<paramref name="inSession"/>) the league never reads the player's universities and the pool is the session's own, the same on every machine.
        /// <paramref name="council"/> is the council's money for universities (its grants lever: +1 more, -1 less, 0 as the city came).
        /// </summary>
        public static void Day(UniState s, int day, int year, int pool, bool inSession, int council, int[] flags)
        {
            UniversityLeague.Ensure(s);
            int np = s.Files.Count, nl = UniversityLeague.Count;
            for (int i = 0; i < np; i++)
            {
                flags[i] = 0;
            }
            Array.Clear(s.LeagueFlags, 0, s.LeagueFlags.Length);
            if (inSession)
            {
                pool = UniversityLeague.PoolInSession;
            }
            int term = SchoolRules.TermOf(day, year);
            UniversityLeague.Found(s, day, year, pool);
            bool admit = false;
            for (int i = 0; i < nl; i++)
            {
                admit |= Runs(s.League[i]) && s.League[i].Term != term;
            }
            for (int i = 0; i < np; i++)
            {
                admit |= Runs(s.Files[i]) && s.Files[i].Term != term;
            }
            var leagueApps = new int[nl];
            var playerApps = new int[np];
            if (admit)
            {
                UniversityLeague.Market(s, pool, inSession, leagueApps, playerApps);
            }
            for (int i = 0; i < nl; i++)
            {
                s.LeagueFlags[i] = (int)Pass(s.League[i], term, leagueApps[i]);
            }
            for (int i = 0; i < np; i++)
            {
                flags[i] = (int)Pass(s.Files[i], term, playerApps[i]);
            }
            UniversityLeague.Running(s, day, council);
            if (SchoolRules.ResultsDay(day, year))
            {
                ResultsDay(s, day, year, flags);
            }
            for (int i = 0; i < nl; i++)
            {
                if (Runs(s.League[i]))
                {
                    Drift(s.League[i]);
                }
            }
            for (int i = 0; i < np; i++)
            {
                if (Runs(s.Files[i]))
                {
                    Drift(s.Files[i]);
                }
            }
            TrimNews(s, day);
        }

        /// <summary>True while a university runs: it holds a charter and its academy is there (a league university has no academy to miss).</summary>
        public static bool Runs(UniFile f) => f != null && f.Active && f.Gone == 0;

        // A term's start for one university (its applicants admitted), or the staff cap holding the students it has.
        private static UniDayFlags Pass(UniFile f, int term, int applicants)
        {
            if (!Runs(f))
            {
                return UniDayFlags.None;   // not a university, or its academy is not there: nothing runs
            }
            if (f.Term != term)
            {
                Admit(f, applicants, term);
                return UniDayFlags.TermStarted;
            }
            if (f.Students > StaffCap(f))
            {
                f.Students = StaffCap(f);   // staff who left can no longer teach the students they had
                return UniDayFlags.Capped;
            }
            return UniDayFlags.None;
        }

        // Results day for the whole league at once: every university that runs and has not been marked this year is marked, then each is ranked against the others
        // marked and settled, then the paper's pieces are noted.
        private static void ResultsDay(UniState s, int day, int year, int[] flags)
        {
            int y = SchoolRules.YearOf(day, year), np = s.Files.Count, nl = UniversityLeague.Count;
            for (int i = 0; i < nl; i++)
            {
                if (Runs(s.League[i]) && y != s.League[i].Year)
                {
                    s.LeagueFlags[i] |= (int)MarkOf(s.League[i], day, year);
                }
            }
            for (int i = 0; i < np; i++)
            {
                if (Runs(s.Files[i]) && y != s.Files[i].Year)
                {
                    flags[i] |= (int)MarkOf(s.Files[i], day, year);
                }
            }
            // Every university is ranked before any is settled: a withdrawal must not move the places of those after it.
            var ranks = new int[nl + np];
            var counts = new int[nl + np];
            UniFile top = null;
            int topOf = 0;
            for (int i = 0; i < nl + np; i++)
            {
                UniFile f = i < nl ? s.League[i] : s.Files[i - nl];
                int[] mine = i < nl ? s.LeagueFlags : flags;
                if ((mine[i < nl ? i : i - nl] & (int)UniDayFlags.Results) == 0)
                {
                    continue;
                }
                ranks[i] = RankOf(s, f, out counts[i]);
                if (ranks[i] == 1)
                {
                    top = f;
                    topOf = counts[i];
                }
            }
            for (int i = 0; i < nl + np; i++)
            {
                UniFile f = i < nl ? s.League[i] : s.Files[i - nl];
                int[] mine = i < nl ? s.LeagueFlags : flags;
                int at = i < nl ? i : i - nl;
                if ((mine[at] & (int)UniDayFlags.Results) == 0)
                {
                    continue;
                }
                mine[at] |= (int)Settle(f, ranks[i], counts[i]);
                if (i >= nl)
                {
                    AddNews(s, day + 1, UniversityLeague.NewsOwn, f.Place, f.Results, ranks[i], counts[i]);
                }
                if ((mine[at] & (int)UniDayFlags.Audited) != 0)
                {
                    AddNews(s, day + 1, UniversityLeague.NewsAudit, f.Place, f.Results, f.Earned, 0);
                }
                else if (f.Accreditation == (int)UniAccreditation.Probation && f.Active)
                {
                    AddNews(s, day + 1, UniversityLeague.NewsProbation, f.Place, f.Results, f.Probation, 0);
                }
                if ((mine[at] & (int)UniDayFlags.Withdrawn) != 0)
                {
                    AddNews(s, day + 1, UniversityLeague.NewsWithdrawn, f.Place, f.Results, 0, 0);
                }
            }
            if (top != null && topOf >= 2)
            {
                AddNews(s, day + 1, UniversityLeague.NewsResults, top.Place, top.Results, 0, topOf);
            }
        }

        /// <summary>
        /// A university's place in the league by its last results, best first, equals by place: 1 for the best; 0 when it has no results or no charter. <paramref name="count"/>
        /// is how many universities have results in the league now, the player's among them.
        /// </summary>
        public static int RankOf(UniState s, UniFile f, out int count)
        {
            count = 0;
            int rank = 1;
            int nl = s.League != null ? UniversityLeague.Count : 0;
            for (int i = 0; i < nl + s.Files.Count; i++)
            {
                UniFile g = i < nl ? s.League[i] : s.Files[i - nl];
                if (!Runs(g) || g.Results < 0)
                {
                    continue;
                }
                count++;
                if (!ReferenceEquals(g, f) && (g.Results > f.Results || (g.Results == f.Results && string.CompareOrdinal(g.Place, f.Place) < 0)))
                {
                    rank++;
                }
            }
            return f != null && Runs(f) && f.Results >= 0 ? rank : 0;
        }

        /// <summary>
        /// A university's results day in one go, with the league's place it was given: its mark and verdict (<see cref="MarkOf"/>), then what they moved in Standing and the
        /// council's withdrawal (<see cref="Settle"/>). The day's pass marks every university first and ranks them before it settles any.
        /// </summary>
        public static UniDayFlags ResultsDayFor(UniFile f, int day, int year, int rank = 0, int count = 0)
        {
            return MarkOf(f, day, year) | Settle(f, rank, count);
        }

        /// <summary>A university's mark on results day: what it earned, its results, the council's verdict, a second year's probation counted, and an audit when one is rolled.</summary>
        public static UniDayFlags MarkOf(UniFile f, int day, int year)
        {
            int y = SchoolRules.YearOf(day, year);
            UniDayFlags flags = UniDayFlags.Results;
            int earned = EarnedOf(f);
            int results = ResultsOf(f, y);
            f.Earned = earned;
            f.Results = results;
            f.Year = y;
            f.ResultsOn = day;
            f.Accreditation = (int)Accredit(results, Teaching(f));
            f.Probation = f.Accreditation == (int)UniAccreditation.Probation ? f.Probation + 1 : 0;
            if (AuditRolled(f, y, results, earned))
            {
                f.Audit = y;
                f.Name = Math.Max(0, f.Name - AuditName);
                flags |= UniDayFlags.Audited;
            }
            f.Lecture = 0;   // the year's lectures were counted in this mark: the next year's begin afresh
            return flags;
        }

        /// <summary>
        /// What a marked university earned in Standing, kept in its file: an audit's scandal, or the table's move for its results and its place in the league
        /// (<paramref name="rank"/> of <paramref name="count"/>, 0 when it has none); and the council's withdrawal of its charter at a second year on probation.
        /// </summary>
        public static UniDayFlags Settle(UniFile f, int rank, int count)
        {
            UniDayFlags flags = UniDayFlags.None;
            f.Rank = Math.Max(0, rank);
            f.Rivals = Math.Max(0, count);
            StandMove move = f.Audit == f.Year && f.Audit > 0 && f.Results >= 0
                ? new StandMove { Integrity = -4, Customers = -2 }
                : StandingOn(f.Results, rank, count, f.Focus);
            f.StandNeighbourhood = move.Neighbourhood;
            f.StandCustomers = move.Customers;
            f.StandPress = move.PressTenths;
            f.StandIntegrity = move.Integrity;
            if (f.Probation >= 2)
            {
                f.Chartered = 0;   // the council withdraws it: the academy is an academy again
                flags |= UniDayFlags.Withdrawn;
            }
            return flags;
        }

        // ---------------------------------------------------------------- the City Ledger's news

        /// <summary>A thing the paper may print in a morning (the next, as the schools' are): kept for a few days in the state.</summary>
        public static void AddNews(UniState s, int day, int kind, string place, int value, int other, int count)
        {
            s.News.Add(new UniNews { Day = day, Kind = kind, Place = place ?? string.Empty, Value = value, Other = other, Count = count });
        }

        /// <summary>The news kept: what a morning still prints, the last days' only, and at most <see cref="UniversityLeague.NewsKeep"/> of it.</summary>
        public static void TrimNews(UniState s, int today)
        {
            for (int i = s.News.Count - 1; i >= 0; i--)
            {
                if (s.News[i].Day < today - 2)
                {
                    s.News.RemoveAt(i);
                }
            }
            while (s.News.Count > UniversityLeague.NewsKeep)
            {
                s.News.RemoveAt(0);
            }
        }

        // ---------------------------------------------------------------- Standing

        /// <summary>
        /// What a results day moves in Standing: 75 and over +3 in the district, +2 customers, +1.5 points of the press; 65 to 74 +2, +1, +0.8; 50 to 64 +1, 0, +0.3;
        /// 35 to 49 nothing; under 35 -2, -2. Top of a league of two or more: the press +1 and the district +1; last of four or more under 50: customers -1;
        /// a careers focus lifts the district by 1 at 50 and over. Each part within the day's most.
        /// </summary>
        public static StandMove StandingOn(int results, int rank, int count, int focus)
        {
            var m = new StandMove();
            if (results >= 75)
            {
                m.Neighbourhood = 3;
                m.Customers = 2;
                m.PressTenths = 15;
            }
            else if (results >= 65)
            {
                m.Neighbourhood = 2;
                m.Customers = 1;
                m.PressTenths = 8;
            }
            else if (results >= 50)
            {
                m.Neighbourhood = 1;
                m.PressTenths = 3;
            }
            else if (results < 35)
            {
                m.Neighbourhood = -2;
                m.Customers = -2;
            }
            if (rank == 1 && count >= 2)
            {
                m.PressTenths += 10;
                m.Neighbourhood += 1;
            }
            if (count >= 4 && rank == count && results < 50)
            {
                m.Customers -= 1;
            }
            if (focus == (int)UniFocus.Careers && results >= 50)
            {
                m.Neighbourhood += 1;
            }
            return Bound(m);
        }

        /// <summary>
        /// What a graduation address adds to a results day's move: 0 celebrate (the press once more), 1 thank the faculty (the staff's opinion), 2 speak for
        /// the city (the district once more, a point of integrity). Only gains double.
        /// </summary>
        public static StandMove GraduationAdd(int address, StandMove basis)
        {
            var m = new StandMove();
            if (address == 0)
            {
                m.PressTenths = Math.Max(0, basis.PressTenths);
            }
            else if (address == 1)
            {
                m.Workers = 2;
            }
            else
            {
                m.Neighbourhood = Math.Max(0, basis.Neighbourhood);
                m.Integrity = 1;
            }
            return Bound(m);
        }

        private static StandMove Bound(StandMove m)
        {
            m.Neighbourhood = SchoolRules.Clamp(m.Neighbourhood, -FameDayMost, FameDayMost);
            m.Customers = SchoolRules.Clamp(m.Customers, -FameDayMost, FameDayMost);
            m.Workers = SchoolRules.Clamp(m.Workers, -FameDayMost, FameDayMost);
            m.Integrity = SchoolRules.Clamp(m.Integrity, -FameDayMost, FameDayMost);
            return m;
        }

        /// <summary>
        /// The move a file's last results day made, as the file kept it: what the table asked for when the rules settled the day, then what Standing took of it
        /// (the director keeps the figures applied, which are less when Standing is off, the day's most is used or the press is at its cap).
        /// </summary>
        public static StandMove StandingOf(UniFile f)
        {
            return new StandMove { Neighbourhood = f.StandNeighbourhood, Customers = f.StandCustomers, PressTenths = f.StandPress, Integrity = f.StandIntegrity };
        }

        /// <summary>Keeps the figures Standing applied for a results day in the file, in place of the table's: what the player is told and shown afterwards.</summary>
        public static void Applied(UniFile f, StandMove applied)
        {
            f.StandNeighbourhood = SchoolRules.Clamp(applied.Neighbourhood, -FameDayMost, FameDayMost);
            f.StandCustomers = SchoolRules.Clamp(applied.Customers, -FameDayMost, FameDayMost);
            f.StandPress = SchoolRules.Clamp(applied.PressTenths, -1000, 1000);
            f.StandIntegrity = SchoolRules.Clamp(applied.Integrity, -FameDayMost, FameDayMost);
        }

        // ---------------------------------------------------------------- money

        /// <summary>A day's takings at the start's prices: each paying student's fee (scholarships are free places) and, in research, the grants a student brings.</summary>
        public static void Takings(UniFile f, out long fees, out long grants)
        {
            int free = SchoolRules.Clamp(f.Scholar, 0, ScholarMost);
            long paying = (long)Math.Max(0, f.Students) * (100 - free) / 100;
            fees = paying * SchoolRules.Clamp(f.Fee, 0, FeeMost);
            grants = f.Focus == (int)UniFocus.Research ? (long)Math.Max(0, f.Students) * GrantDay : 0L;
        }

        // ---------------------------------------------------------------- the player's levers (each is the step a trust's policy would take)

        /// <summary>
        /// Why a lever cannot be stepped, as the end it is at: the least or the most of its range, or for the places the staff's cap already holding them. None when it can.
        /// A step that would change nothing the player could see says so instead of passing in silence.
        /// </summary>
        public static UniStop StopOf(UniFile f, UniLever lever, int way)
        {
            bool up = way >= 0;
            switch (lever)
            {
                case UniLever.Fee:
                    return up ? (f.Fee >= FeeMost ? UniStop.Most : UniStop.None) : (f.Fee <= FeeLeast ? UniStop.Least : UniStop.None);
                case UniLever.Places:
                    if (up)
                    {
                        if (f.Places >= PlacesMost)
                        {
                            return UniStop.Most;
                        }
                        // the staff hold the places: hiring more helps only below the most a university can open, above it nothing does
                        return StaffHolds(f) ? (StaffCap(f) >= PlacesMost ? UniStop.Most : UniStop.Staff) : UniStop.None;
                    }
                    return f.Places <= 0 ? UniStop.Least : UniStop.None;
                default:
                    return up ? (f.Scholar >= ScholarMost ? UniStop.Most : UniStop.None) : (f.Scholar <= 0 ? UniStop.Least : UniStop.None);
            }
        }

        public static bool StepFee(UniFile f, int way)
        {
            int to = SchoolRules.Clamp(f.Fee + (way >= 0 ? FeeStep : -FeeStep), FeeLeast, FeeMost);
            bool moved = to != f.Fee;
            f.Fee = to;
            return moved;
        }

        public static bool StepPlaces(UniFile f, int way)
        {
            int to = SchoolRules.Clamp(f.Places + (way >= 0 ? PlacesStep : -PlacesStep), 0, PlacesMost);
            bool moved = to != f.Places;
            f.Places = to;
            return moved;
        }

        public static bool StepScholar(UniFile f, int way)
        {
            int to = SchoolRules.Clamp(f.Scholar + (way >= 0 ? ScholarStep : -ScholarStep), 0, ScholarMost);
            bool moved = to != f.Scholar;
            f.Scholar = to;
            return moved;
        }

        // ---------------------------------------------------------------- the term board and graduation day

        /// <summary>True while the term board of this term is still to hold: a chartered university whose board last sat in an earlier term.</summary>
        public static bool BoardDue(UniFile f, int day, int year)
        {
            return f != null && f.Active && f.BoardTerm != SchoolRules.TermOf(day, year);
        }

        /// <summary>True on the days graduation day may be held: five days from results day, once a year, never after an audit found the year out.</summary>
        public static bool GraduationOpen(UniFile f, int day)
        {
            return f != null && f.Active && f.ResultsOn > 0 && day >= f.ResultsOn && day - f.ResultsOn < GraduationDays && f.GraduatedYear != f.Year && f.Audit != f.Year;
        }

        /// <summary>The marking a term board's step 2 chose (0 strict, 1 fair, 2 generous) and the focus of its step 1 are the choices' own indexes.</summary>
        public static int FocusOf(int choice) => SchoolRules.Clamp(choice, 0, 2);
    }
}
