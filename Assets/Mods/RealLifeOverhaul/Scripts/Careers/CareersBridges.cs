using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// The Campus app's Schools tab as the schools write it (Scripts/Schools): the box and the rows (each made through the
    /// app's own row), for the row picked; a press goes through the app's own way of saying why not. Its table, or null.
    /// </summary>
    public delegate TableSpec SchoolsTabWriter(InfoBox box, Func<string, TableRow> row, string picked, Action<Func<string>> act);

    /// <summary>The Campus app's Universities tab as the universities write it (Scripts/Universities): the same shape as the schools' tab.</summary>
    public delegate TableSpec UniversityTabWriter(InfoBox box, Func<string, TableRow> row, string picked, Action<Func<string>> act);

    /// <summary>What careers ask of the rest of the mod; each optional with a default, filled in by Wiring/CareersLinks.cs.</summary>
    public static class CareersBridges
    {
        /// <summary>The home's internet over a span of minutes of the save (a start below 0: now): up, or why it was down (Utilities). Default: up.</summary>
        public static Func<int, int, HomeNet> HomeInternet;

        /// <summary>The council's policy on education: +1 a tuition subsidy, -1 a surcharge, 0 as the city came (Civic). Default: 0.</summary>
        public static Func<int> Council;

        /// <summary>A driving refresher passed: penalty points to take off the licence; returns how many came off (Licences). Default: none.</summary>
        public static Func<int, int> Refresher;

        /// <summary>The player's standing moves: the part (0 customers, 1 workers, 2 neighbourhood, 3 integrity) and the points. Default: nobody is told.</summary>
        public static Action<int, int> Standing;

        /// <summary>The player's standing as a professional, -10 to 10 (Standing's recognition and integrity, as an employer reads a name). Default: 0.</summary>
        public static Func<int> Reputation;

        /// <summary>The rivals' ads on the jobs board the city shares (Tech/Hiring), into the list given. Default: none.</summary>
        public static Action<List<BoardAd>> Board;

        /// <summary>The player took the post of a rival's ad: the ad is filled (a rival's name, the family and the level). Default: nothing.</summary>
        public static Action<string, int, int> TookAd;

        /// <summary>The labour market's shortage of a family of the jobs board, thousandths (1000 as many seekers as places). Default: 1000.</summary>
        public static Func<int, int> Shortage;

        /// <summary>Friends and close friends the player has (social life). Default: none.</summary>
        public static Func<int> Friends;

        /// <summary>True if the player has a record an employer would mind (the law). Default: no.</summary>
        public static Func<bool> Record;

        /// <summary>The city's economy: 0 boom, 1 steady, 2 slowdown, 3 recession. Default: steady.</summary>
        public static Func<int> Cycle;

        /// <summary>Thousandths of the anchor day's residents who want a course (the living population); 0 for none, as before. Default: none.</summary>
        public static Func<int> Learners;

        /// <summary>Thousandths of the anchor day's vacancies in the professions at the city's employers (the living population); 0 for none, as before. Default: none.</summary>
        public static Func<int> Openings;

        /// <summary>The family's children (Family): into the list given. Default: none.</summary>
        public static Action<List<ChildView>> Children;

        /// <summary>The student loan on the credit file: 0 money borrowed (the amount, whole), 1 paid off (Economy's credit rating). Default: nothing is told.</summary>
        public static Action<int, int> Credit;

        /// <summary>A former employer files a civil claim over a restraint clause: the amount (whole money) and its name; the claim's number or 0 (Justice). Default: none.</summary>
        public static Func<int, string, int> Claim;

        /// <summary>A tech firm of the player's (a business of the tech sector's types) to bring colleagues to: its place key, or null. Default: none.</summary>
        public static Func<string> TechFirm;

        /// <summary>Former colleagues join a firm of the player's: the place, the role, the level and how many; returns how many joined (Tech/People). Default: none.</summary>
        public static Func<string, int, int, int, int> JoinFirm;

        /// <summary>
        /// True while a click (or the desk sessions' Work button) in the tech firm the player stands in leads to work at a desk, which a contract of theirs rides on
        /// (Tech/TechDirector.OwnDesk). Default: no.
        /// </summary>
        public static Func<bool> FirmDesk;

        /// <summary>True once the utilities office and the courthouse have chosen their buildings, so the university never takes one. Default: true.</summary>
        public static Func<bool> OthersPicked;

        /// <summary>Where a building is, by the name the city knows it by.</summary>
        public delegate bool PlaceOf(string name, out string street, out int number);

        /// <summary>A tech company's headquarters by its name (Tech/Sites), where its jobs are. Default: none (an office building given by its name).</summary>
        public static PlaceOf Headquarters;

        /// <summary>Changes whenever the tech companies' headquarters do (a tower chosen, moved, or its floors shared out again). Default: never.</summary>
        public static Func<long> HeadquartersStamp;

        /// <summary>The tech company whose floor of a shared tower the player is on now (Tech/Sites), or null. Default: none.</summary>
        public static Func<string> FloorHere;

        public static bool FirmDeskNow()
        {
            try
            {
                return FirmDesk != null && FirmDesk();
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static long HeadquartersStampNow()
        {
            try
            {
                return HeadquartersStamp != null ? HeadquartersStamp() : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static string FloorHereNow()
        {
            try
            {
                return FloorHere != null ? FloorHere() : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The home's internet now: up, or why it is down.</summary>
        public static HomeNet HomeNetNow() => HomeNetBetween(-1, -1);

        /// <summary>The home's internet over a span of minutes of the save (day * 1440 + minute): down at any minute of it, and why; else up.</summary>
        public static HomeNet HomeNetBetween(int fromMinute, int toMinute)
        {
            try
            {
                return HomeInternet != null ? HomeInternet(fromMinute, toMinute) : HomeNet.Online;
            }
            catch (Exception)
            {
                return HomeNet.Online;
            }
        }

        public static int CouncilNow()
        {
            try
            {
                return Council != null ? Math.Max(-1, Math.Min(1, Council())) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static int ReputationNow()
        {
            try
            {
                return Reputation != null ? Math.Max(-10, Math.Min(10, Reputation())) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static int ShortageOf(int family)
        {
            try
            {
                return Shortage != null && family >= 0 ? Math.Max(850, Math.Min(1500, Shortage(family))) : 1000;
            }
            catch (Exception)
            {
                return 1000;
            }
        }

        public static int FriendsNow()
        {
            try
            {
                return Friends != null ? Math.Max(0, Friends()) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static bool RecordNow()
        {
            try
            {
                return Record != null && Record();
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static int CycleNow()
        {
            try
            {
                return Cycle != null ? Math.Max(0, Math.Min(3, Cycle())) : 1;
            }
            catch (Exception)
            {
                return 1;
            }
        }

        /// <summary>The Campus app's Schools tab, written by the schools (Wiring.SchoolLinks). Default: the tab says the schools are away.</summary>
        public static SchoolsTabWriter SchoolsTab;

        /// <summary>
        /// The employers of the gig work (a help-wanted board each) and of the building trades (the practice, the works sites) and where each
        /// does its work (Scripts/Jobs), into the list given. Default: none.
        /// </summary>
        public static Action<List<BoardEmployer>> Boards;

        /// <summary>The destination marker put on an employer's place (an index of <see cref="Boards"/>): null if done, else a reason key. Default: not possible.</summary>
        public static Func<int, string> ShowBoard;

        /// <summary>
        /// A working day of the player's job went by unworked, which is to say under three quarters of it worked: the day, the whole shift's pay in cents, the day the job began,
        /// the shift's minutes and the minutes of it worked (and paid already). Health settles its sick leave. Default: nothing.
        /// </summary>
        public static Action<int, int, int, int, int> DayMissed;

        /// <summary>A working day was worked at a profession whose first skill is this one (Health draws an accident at a risky trade). Default: nothing.</summary>
        public static Action<int> ShiftWorked;

        /// <summary>The city's police precincts (Law): each one's name and address, into the list given. Default: none, so no police post is on the jobs board.</summary>
        public static Action<List<PrecinctView>> Precincts;

        /// <summary>
        /// What the player's police record and the courts say of them over the last so many days (int.MaxValue: ever), and whether they hold a driving
        /// licence in good standing and are well enough for duty (Law, Justice, Licences, Health). Default: a clean record, a licence and well.
        /// </summary>
        public static Func<int, PoliceRules.Conduct> Conduct;

        /// <summary>
        /// The incident near the player that an officer on a shift can answer: a street crime, an accident or a person lying in the road (Crime, Traffic,
        /// Ragdoll). Default: none.
        /// </summary>
        public static Func<DutyCall> Incident;

        /// <summary>An incident answered: the scene plays out what came of it. True if the scene took it. Default: nothing happens to the scene.</summary>
        public static Func<DutyCall, DutyMove, DutyResult, bool> Settle;

        /// <summary>
        /// The officer is hurt on duty (the hours of injury, the incident's danger): Health gives it a name and a course as an accident at work and Permadeath
        /// judges it as it judges every danger; 0 hurt, 1 hurt and warned that the next could be fatal, 2 the life ends. Default: 0 and nothing happens.
        /// </summary>
        public static Func<int, int, int> Hurt;

        /// <summary>True while one of the gig jobs (Scripts/Jobs) is on a shift: the two share the player's work clothes, so only one runs. Default: no.</summary>
        public static Func<bool> GigOn;

        /// <summary>The district the player stands in, as a name key the places are named by (Law's nearest precinct's), for an arrest's case. Default: none.</summary>
        public static Func<string> District;

        public static string DistrictNow()
        {
            try
            {
                return District != null ? District() : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The player's fitness, 0 to 100, or -1 when it is not kept (Home/HomeFitness.Level). Default: not known, so no post asks anything of it.</summary>
        public static Func<int> Fitness;

        public static int FitnessNow()
        {
            try
            {
                return Fitness != null ? Fitness() : -1;
            }
            catch (Exception)
            {
                return -1;
            }
        }

        public static PoliceRules.Conduct ConductOver(int days)
        {
            try
            {
                return Conduct != null ? Conduct(days) : new PoliceRules.Conduct { SinceOffence = -1, Licence = true, Sound = true, Fit = true };
            }
            catch (Exception)
            {
                return new PoliceRules.Conduct { SinceOffence = -1, Licence = true, Sound = true, Fit = true };
            }
        }

        public static DutyCall IncidentNow()
        {
            try
            {
                return Incident != null ? Incident() : default;
            }
            catch (Exception)
            {
                return default;
            }
        }

        public static bool GigOnNow()
        {
            try
            {
                return GigOn != null && GigOn();
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// The player finished a diploma or a certificate (0) or graduated (1), by its name in words; told once as it happens, for Flare's moments.
        /// Default: nothing.
        /// </summary>
        public static Action<int, string> Finished;

        /// <summary>The Campus app's Universities tab, written by the universities (Wiring.UniversityLinks). Default: the tab says the universities are away.</summary>
        public static UniversityTabWriter UniversityTab;

        /// <summary>
        /// True while the academy at a place key holds a university's charter (the universities, Wiring.UniversityLinks): its fees are then the university's,
        /// so the academy books none of its own. Default: no.
        /// </summary>
        public static Func<string, bool> Chartered;

        public static void Reset()
        {
            Finished = null;
            UniversityTab = null;
            Chartered = null;
            Precincts = null;
            Conduct = null;
            Fitness = null;
            Incident = null;
            Settle = null;
            Hurt = null;
            GigOn = null;
            District = null;
            DayMissed = null;
            ShiftWorked = null;
            Learners = null;
            Openings = null;
            SchoolsTab = null;
            Boards = null;
            ShowBoard = null;
            OthersPicked = null;
            Headquarters = null;
            HeadquartersStamp = null;
            FloorHere = null;
            Board = null;
            Claim = null;
            Credit = null;
            Children = null;
            TechFirm = null;
            JoinFirm = null;
            FirmDesk = null;
            TookAd = null;
            Shortage = null;
            Friends = null;
            Record = null;
            Cycle = null;
            HomeInternet = null;
            Council = null;
            Refresher = null;
            Standing = null;
            Reputation = null;
        }
    }

    /// <summary>One employer of the gig work or the building trades and where its work is done, as the Career app lists it.</summary>
    public struct BoardEmployer
    {
        public int Index;        // for <see cref="CareersBridges.ShowBoard"/>
        public string Name;      // the employer's name
        public string Address;   // where its board, its practice's floor or its nearest works site stands, or null: nothing stands for it and the phone is the only way
        public string Place;     // the shop or service the board stands outside (its door is not the office), or null with no board
        public bool Pending;     // no board yet but one is to come (<see cref="Kind"/>), so the line says that and not that the city has none
        public string Kind;      // the game's name for the kind of building that board will stand outside, or null where that is not settled yet
        public bool Works;       // a building trades' employer (no board): the practice's floor or the works sites, with a line of its own
        public string Line;      // that line's text key: its practice, its works sites or that nothing stands (null for an employer with a board)
    }

    /// <summary>One police precinct, as careers read it: where its post is.</summary>
    public struct PrecinctView
    {
        public string Name, Street;   // the name as shown, and the street of its building
        public int Number;
    }

    /// <summary>Which scene an incident is of, for the one that settles it. Not saved.</summary>
    public enum DutySource
    {
        Crime = 0,      // a staged street crime (Crime/CrimeDirector)
        Accident = 1,   // a road accident (Traffic/TrafficAccidents)
        Casualty = 2    // a person lying in the road (Ragdoll/PedestrianIncidents)
    }

    /// <summary>An incident an officer on a shift can answer, as careers read it. Game-free.</summary>
    public struct DutyCall
    {
        public bool Present;
        public DutySource Source;
        public DutyKind Kind;
        public int Danger;      // PoliceRules.Routine to Deadly
        public int Key;         // names this incident among the others, as long as it lasts
        public int Metres;      // from the player, flat
        public float X, Y, Z;   // where it is, for the dispatcher's marker (the game's ground, metres)
        public string Id;       // a crime's id in the catalogue, for the log; null for the others
        public bool Own;        // the person lying there was put there by the officer's own vehicle: tending to them earns nothing
    }

    /// <summary>One rival's ad on the jobs board, as careers read it.</summary>
    public struct BoardAd
    {
        public string Rival;
        public int Family, Level, To, PayBp;
    }

    /// <summary>One child of the family, as careers read them.</summary>
    public struct ChildView
    {
        public string Name;
        public float Age, Closeness;
        public bool Grown;
        public int Fund;     // the college fund, whole money
        public int School;   // 0 none yet, 1 a state school, 2 a private one
    }
}
