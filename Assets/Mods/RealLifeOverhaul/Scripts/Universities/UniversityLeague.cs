using System;
using System.Collections.Generic;
using RealLifeOverhaul.Schools;

namespace RealLifeOverhaul.Universities
{
    /// <summary>One of the city's universities as the catalogue starts it: its name's locale key, who runs it, where it stands and its first figures.</summary>
    public struct UniDef
    {
        public string Key;        // its name's locale key
        public int Owner;         // SchoolOwner.Council, or a trust (0 to 3: the education trusts of the schools' market)
        public string District;   // the game's district it stands in
        public int Places, Fee, Staff, Skill, Head, Name, Focus, Marking, Upkeep;
        public long Cash;         // its owner's account at it at the start, whole money at the start's prices
        public bool Later;        // a trust founds it later, once the city's students fill the others' places

        public UniDef(string key, int owner, string district, int places, int fee, int staff, int skill, int head, int name, int focus, int marking, int upkeep, long cash, bool later)
        {
            Key = key;
            Owner = owner;
            District = district;
            Places = places;
            Fee = fee;
            Staff = staff;
            Skill = skill;
            Head = head;
            Name = name;
            Focus = focus;
            Marking = marking;
            Upkeep = upkeep;
            Cash = cash;
            Later = later;
        }
    }

    /// <summary>
    /// The city's five other universities (docs/features/universities.md), run by the same rules as the player's: each is a <see cref="UniFile"/> of its own with a place
    /// key "#n", takes students from the same pool by the same pull, is taught, marked, accredited and audited by the same functions, and is run each week by the council
    /// or its trust with the levers the player has, by the same steps (<see cref="Policy"/>). Hudson City University is the council's, Meridian University, Calder
    /// University and Northbridge Technical are three trusts' (Northbridge marks generously by its catalogue) and Ashford Institute is chartered later by a trust when the
    /// league's places are about full. Their staff are a count and a skill, abstract as the schools'. Every answer comes from the state, the day and fixed figures, chance
    /// by FNV-1a hashes: the same on every machine, and in a Going Public session the league never reads the player's own universities.
    /// Game-free (EconomyCheck's UniversityLeagueChecks). COST: nothing per frame; a day's pass over five files.
    /// </summary>
    public static class UniversityLeague
    {
        public const int Count = 5;
        public const int Ashford = 4;                // the one founded later
        public const int LecturerDay = 320;          // a lecturer's day at the city's going rate, at the start's prices
        public const int DeanDay = 700;              // a dean's day
        public const int StudentDay = 20;            // a student's day of libraries, labs and cleaning
        public const int CouncilPerStudent = 20;     // the council's grant a student a day at its own university
        public const int CouncilSway = 6;            // points of the council university's staff skill the council's money for universities moves it by
        public const int HireMost = 6;               // lecturers a university can take on in a week
        public const int PlacesLeast = 100;          // a university never offers fewer
        public const int NameBoldLow = 450;          // under this name a league university marks generously
        public const int NameFairAgain = 550;        // and from this name it marks fairly again, unless its catalogue says generous
        public const int FoundFrom = 3, FoundSpan = 3;   // the year Ashford Institute may first be chartered: the third to the fifth, by a hash
        public const int RefoundYears = 2;           // years after its withdrawal a trust may charter a university again
        public const int DemandPerCent = 80;         // the city's students must fill this much of the league's places for a trust to found another
        public const int PoolInSession = 1400;       // the pool of a Going Public session: the same on every machine, whatever each one's population says
        public const long CashLimit = 1000000000000;
        public const int NewsKeep = 24;

        public const int NewsChartered = 1, NewsResults = 2, NewsOwn = 3, NewsAudit = 4, NewsProbation = 5, NewsWithdrawn = 6;

        /// <summary>The league in the order every pass goes through it.</summary>
        public static readonly UniDef[] Catalogue =
        {
            new UniDef("reallife_university_name_hudson", SchoolOwner.Council, "ba:neighborhood_midtown", 800, 70, 60, 62, 64, 640, (int)UniFocus.Teaching, (int)UniMarking.Fair, 3500, 0, false),
            new UniDef("reallife_university_name_meridian", 0, "ba:neighborhood_midtown", 700, 140, 45, 70, 72, 700, (int)UniFocus.Teaching, (int)UniMarking.Fair, 3000, 4000000, false),
            new UniDef("reallife_university_name_calder", 3, "ba:neighborhood_thehamptons", 400, 220, 28, 78, 80, 760, (int)UniFocus.Research, (int)UniMarking.Fair, 2800, 6000000, false),
            new UniDef("reallife_university_name_northbridge", 2, "ba:neighborhood_lowermanhattan", 500, 90, 32, 56, 58, 520, (int)UniFocus.Careers, (int)UniMarking.Generous, 2600, 3000000, false),
            new UniDef("reallife_university_name_ashford", 1, "ba:neighborhood_murrayhill", 450, 120, 30, 62, 64, 480, (int)UniFocus.Teaching, (int)UniMarking.Fair, 2400, 3000000, true)
        };

        public static UniDef Def(int id) => Catalogue[Math.Max(0, Math.Min(Count - 1, id))];

        /// <summary>A league university's place key: "#" and its number.</summary>
        public static string PlaceOf(int id) => "#" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The number a league place key names; -1 for the player's academies' keys and anything else.</summary>
        public static int IdOf(string place)
        {
            if (place == null || place.Length != 2 || place[0] != '#' || place[1] < '0' || place[1] >= '0' + Count)
            {
                return -1;
            }
            return place[1] - '0';
        }

        // ---------------------------------------------------------------- the start

        /// <summary>One university as the catalogue starts it: the later one not yet chartered.</summary>
        public static UniFile Start(int id)
        {
            UniDef d = Def(id);
            return new UniFile
            {
                Place = PlaceOf(id), Chartered = d.Later ? 0 : 1, Focus = d.Focus, Places = d.Places, Fee = d.Fee, Staff = d.Staff, Skill = d.Skill, Head = d.Head,
                Marking = d.Marking, Name = d.Name, Cash = d.Cash
            };
        }

        /// <summary>The league made from the catalogue when the state has none (a new save, or an old one made before the league).</summary>
        public static void Ensure(UniState s)
        {
            if (s.League != null)
            {
                return;
            }
            var league = new UniFile[Count];
            for (int i = 0; i < Count; i++)
            {
                league[i] = Start(i);
            }
            s.League = league;
        }

        // ---------------------------------------------------------------- the student market

        /// <summary>
        /// The students each university takes this term: the league's, and the player's (into the two arrays by their order in the state, zero for a university that
        /// does not run). Out of a session the pool is shared by pull among every university at once, the player's included. In a session the league shares it among
        /// itself alone, as if the player had none (every machine has the same league), and each of the player's universities draws its own share of the pool against
        /// the league's pulls, taking nothing from it.
        /// </summary>
        public static void Market(UniState s, int pool, bool inSession, int[] leagueApps, int[] playerApps)
        {
            int nl = Count, np = s.Files.Count;
            Array.Clear(leagueApps, 0, leagueApps.Length);
            Array.Clear(playerApps, 0, playerApps.Length);
            var files = new UniFile[nl + np];
            var slots = new int[nl + np];   // a league university's number, or -(1 + its place in the player's list)
            int n = 0;
            double leaguePull = 0.0;
            for (int i = 0; i < nl; i++)
            {
                if (s.League[i].Active && s.League[i].Gone == 0)
                {
                    files[n] = s.League[i];
                    slots[n++] = i;
                    leaguePull += UniversityRules.Pull(s.League[i]);
                }
            }
            if (!inSession)
            {
                for (int i = 0; i < np; i++)
                {
                    if (s.Files[i].Active && s.Files[i].Gone == 0)
                    {
                        files[n] = s.Files[i];
                        slots[n++] = -(1 + i);
                    }
                }
            }
            var apps = new int[n];
            UniversityRules.Applications(files, n, pool, 0.0, apps);
            for (int k = 0; k < n; k++)
            {
                if (slots[k] >= 0)
                {
                    leagueApps[slots[k]] = apps[k];
                }
                else
                {
                    playerApps[-slots[k] - 1] = apps[k];
                }
            }
            if (!inSession)
            {
                return;
            }
            var mine = new UniFile[np];
            var mineAt = new int[np];
            int m = 0;
            for (int i = 0; i < np; i++)
            {
                if (s.Files[i].Active && s.Files[i].Gone == 0)
                {
                    mine[m] = s.Files[i];
                    mineAt[m++] = i;
                }
            }
            var own = new int[m];
            UniversityRules.Applications(mine, m, pool, leaguePull, own);
            for (int k = 0; k < m; k++)
            {
                playerApps[mineAt[k]] = own[k];
            }
        }

        /// <summary>The applicants one of the player's universities draws now (a charter given in the middle of a term): its share of the pool beside every other university.</summary>
        public static int ApplicantsOf(UniState s, UniFile file, int pool, bool inSession)
        {
            int at = s.Files.IndexOf(file);
            if (at < 0)
            {
                return 0;
            }
            var leagueApps = new int[Count];
            var playerApps = new int[s.Files.Count];
            Market(s, inSession ? PoolInSession : pool, inSession, leagueApps, playerApps);
            return playerApps[at];
        }

        // ---------------------------------------------------------------- running a league university

        /// <summary>Lecturers a university needs for its students at the ratio it teaches best at: one at least.</summary>
        public static int Need(UniFile f) => Math.Max(1, (Math.Max(0, f.Students) + UniversityRules.RatioTarget - 1) / UniversityRules.RatioTarget);

        /// <summary>
        /// A week's running of a league university by the council or its trust, by the same levers the player has: the fee up with a waiting list and down with empty
        /// places; places opened with a long list and money, closed when three in ten stand empty; scholarships up while its name is weak, down when it is strong; generous
        /// marking while its name is under 450, fair again from 550 (a university whose catalogue marks generously keeps to it); then its staff to the ratio.
        /// </summary>
        public static void Policy(UniFile f, int id, int week)
        {
            int open = UniversityRules.PlacesOpen(f);
            if (f.Waiting > open / 10)
            {
                UniversityRules.StepFee(f, +1);
            }
            else if (f.Students < open * 85 / 100)
            {
                UniversityRules.StepFee(f, -1);
            }
            if (f.Waiting > open * 15 / 100 && f.Cash >= 0 && f.Places < UniversityRules.StaffCap(f))
            {
                UniversityRules.StepPlaces(f, +1);
            }
            else if (f.Students < open * 70 / 100)
            {
                UniversityRules.StepPlaces(f, -1);
                f.Places = Math.Max(PlacesLeast, f.Places);
            }
            if (f.Name < 500)
            {
                UniversityRules.StepScholar(f, +1);
            }
            else if (f.Name > 750)
            {
                UniversityRules.StepScholar(f, -1);
            }
            if (f.Name < NameBoldLow)
            {
                f.Marking = (int)UniMarking.Generous;
            }
            else if (f.Name >= NameFairAgain && Def(id).Marking != (int)UniMarking.Generous)
            {
                f.Marking = (int)UniMarking.Fair;
            }
            Staff(f, id);
        }

        /// <summary>A week's staffing to the ratio: short of lecturers, it takes on up to <see cref="HireMost"/> at its catalogue's skill; two or more over, it lets the spare go but one.</summary>
        public static int Staff(UniFile f, int id)
        {
            int need = Need(f);
            if (f.Staff < need)
            {
                int hire = Math.Min(HireMost, need - f.Staff);
                f.Skill = Blend(f.Skill, f.Staff, Def(id).Skill, hire);
                f.Staff += hire;
                return hire;
            }
            if (f.Staff > need + 2)
            {
                int go = f.Staff - (need + 1);
                f.Staff -= go;
                return -go;
            }
            return 0;
        }

        private static int Blend(int skill, int count, int joining, int joined)
        {
            int total = Math.Max(0, count) + Math.Max(0, joined);
            return total <= 0 ? skill : (int)Math.Round(((double)skill * Math.Max(0, count) + (double)joining * Math.Max(0, joined)) / total, MidpointRounding.AwayFromZero);
        }

        /// <summary>The skill a council university's staff settle at under the council's money for universities (-1, 0 or +1 from the grants lever).</summary>
        public static int CouncilSkill(int id, int council) => SchoolRules.Clamp(Def(id).Skill + Math.Sign(council) * CouncilSway, 0, 100);

        /// <summary>A day's takings: the paying students' fees and a research university's grants; the council's own gets its grant a student too.</summary>
        public static long Income(UniFile f, int id)
        {
            UniversityRules.Takings(f, out long fees, out long grants);
            return fees + grants + (Def(id).Owner == SchoolOwner.Council ? (long)Math.Max(0, f.Students) * CouncilPerStudent : 0L);
        }

        /// <summary>A day's costs: the lecturers at the going rate, the dean, the students' running costs and the buildings' upkeep.</summary>
        public static long Costs(UniFile f, int id)
        {
            return (long)Math.Max(0, f.Staff) * LecturerDay + DeanDay + (long)Math.Max(0, f.Students) * StudentDay + Def(id).Upkeep;
        }

        public static long Profit(UniFile f, int id) => Income(f, id) - Costs(f, id);

        /// <summary>
        /// The league's running for a day: every chartered university's account takes its profit, and on the week's end the owners pull their levers and the council's
        /// money for universities moves its own university's staff by a point.
        /// </summary>
        public static void Running(UniState s, int day, int council)
        {
            for (int i = 0; i < Count; i++)
            {
                UniFile f = s.League[i];
                if (!f.Active)
                {
                    continue;
                }
                f.Cash = Math.Max(-CashLimit, Math.Min(CashLimit, f.Cash + Profit(f, i)));
                if (SchoolRules.WeekDay(day))
                {
                    Policy(f, i, day / 7);
                    if (Def(i).Owner == SchoolOwner.Council)
                    {
                        f.Skill += Math.Sign(CouncilSkill(i, council) - f.Skill);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- founding

        /// <summary>The year a trust may first charter a university the catalogue holds back: the third to the fifth, by a hash.</summary>
        public static int FoundYear(int id) => FoundFrom + (int)(SchoolRules.Hash(id, 6151, 31) % (uint)FoundSpan);

        /// <summary>True on a term's first day.</summary>
        public static bool TermStart(int day, int year) => (Math.Max(1, day) - 1) % SchoolRules.TermDays(year) == 0;

        /// <summary>The league's places open now: what its chartered universities can seat.</summary>
        public static long PlacesOpen(UniState s)
        {
            long places = 0;
            for (int i = 0; i < Count; i++)
            {
                places += s.League[i].Active ? UniversityRules.PlacesOpen(s.League[i]) : 0;
            }
            return places;
        }

        /// <summary>
        /// True when a trust charters a league university now: it is not chartered, its year has come (the first for the catalogue's later one, two after a withdrawal
        /// for another), it is a term's first day, the city's students fill at least <see cref="DemandPerCent"/> of the league's places, and the charter's own terms
        /// (<see cref="UniversityRules.CharterMet"/>, the function the player's are judged by) are met by its staff and its trust's money.
        /// </summary>
        public static bool Foundable(UniState s, int id, int day, int year, int pool)
        {
            UniFile f = s.League[id];
            if (f.Active || !TermStart(day, year))
            {
                return false;
            }
            int y = SchoolRules.YearOf(day, year);
            if (f.Year == 0 ? y < FoundYear(id) : y < f.Year + RefoundYears)
            {
                return false;
            }
            long places = PlacesOpen(s);
            if (places > 0 && (long)pool * 100 < places * DemandPerCent)
            {
                return false;
            }
            UniDef d = Def(id);
            var ask = new CharterAsk
            {
                DaysOpen = UniversityRules.CharterDays, Staff = d.Staff, Desks = UniversityRules.NoDesks, Degree = true, Cash = Math.Max(f.Cash, d.Cash), Fee = UniversityRules.CharterFee
            };
            return UniversityRules.CharterMet(ask) == CharterNeed.None;
        }

        /// <summary>The trusts' chartering for the day: each university that may be founded is, at the start's figures with its trust paying the fee. Returns how many.</summary>
        public static int Found(UniState s, int day, int year, int pool)
        {
            int made = 0;
            for (int i = 0; i < Count; i++)
            {
                if (Foundable(s, i, day, year, pool))
                {
                    Open(s, i, day);
                    made++;
                }
            }
            return made;
        }

        /// <summary>A league university chartered on a day (a trust's choice, or a test's): made afresh from the catalogue, its trust paying the charter fee, in the next morning's paper.</summary>
        public static void Open(UniState s, int id, int day)
        {
            UniFile old = s.League[id];
            UniFile f = Start(id);
            f.Chartered = Math.Max(1, day);
            f.Cash = Math.Max(old.Cash, Def(id).Cash) - UniversityRules.CharterFee;
            s.League[id] = f;
            UniversityRules.AddNews(s, day + 1, NewsChartered, f.Place, UniversityRules.PlacesOpen(f), 0, 0);
        }
    }
}
