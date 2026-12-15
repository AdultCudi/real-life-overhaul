using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Schools;
using RealLifeOverhaul.Universities;

// The city's five other universities (Scripts/Universities/UniversityLeague.cs), run by the player's rules: the catalogue, the weekly levers an owner pulls, the market in
// and out of a Going Public session, years of days (bounded, deterministic, ranked, a results day for each), the later one's chartering and a withdrawn one's, the council's
// money, the league's line in the save, the paper's news, the pupils who feed the intake, and the sources and texts that tie them to the game.
internal static partial class Program
{
    private const int LeagueYear = 360;

    // A state with the league from the catalogue and the given players' universities (staff 8, skill 60, dean 50), run for some days; each day is shown to the callback.
    private static UniState LeagueRun(int days, int pool, bool inSession, int council, int[] fees = null, Action<UniState, int, int[]> each = null)
    {
        var state = new UniState();
        UniversityLeague.Ensure(state);
        for (int i = 0; fees != null && i < fees.Length; i++)
        {
            UniFile mine = UniversityRules.Start((i + 1) + " Mine Street", (int)UniFocus.Teaching, 1, LeagueYear);
            mine.Staff = 8;
            mine.Skill = 60;
            mine.Head = 50;
            mine.Fee = fees[i];
            state.Files.Add(mine);
        }
        var flags = new int[state.Files.Count];
        for (int day = 1; day <= days; day++)
        {
            UniversityRules.Day(state, day, LeagueYear, pool, inSession, council, flags);
            each?.Invoke(state, day, flags);
        }
        return state;
    }

    private static string LeagueLine(UniState s)
    {
        var t = new StringBuilder();
        for (int i = 0; i < UniversityLeague.Count; i++)
        {
            UniFile f = s.League[i];
            t.Append(f.Place).Append(':').Append(f.Chartered).Append('/').Append(f.Students).Append('/').Append(f.Waiting).Append('/').Append(f.Fee).Append('/').Append(f.Places).Append('/')
                .Append(f.Staff).Append('/').Append(f.Name).Append('/').Append(f.Results).Append('/').Append(f.Cash).Append(';');
        }
        return t.ToString();
    }

    private static void UniLeagueChecks()
    {
        UniLeagueCatalogueChecks();
        UniLeaguePolicyChecks();
        UniLeagueMarketChecks();
        UniLeagueYearsChecks();
        UniLeagueFoundingChecks();
        UniLeagueRankChecks();
        UniLeagueStoreChecks();
        UniLeagueFeedChecks();
        UniLeagueSourceChecks();
    }

    // ---------------------------------------------------------------- the catalogue

    private static void UniLeagueCatalogueChecks()
    {
        Check(UniversityLeague.Count == 5 && UniversityLeague.Catalogue.Length == 5 && UniversityLeague.Ashford == 4 && UniversityLeague.Catalogue.Count(d => d.Later) == 1 && UniversityLeague.Catalogue[4].Later,
            "universities league: five other universities, the fifth (Ashford Institute) chartered later");
        Check(UniversityLeague.Catalogue.Select(d => d.Key).Distinct().Count() == 5 && UniversityLeague.Catalogue.All(d => d.Key.StartsWith("reallife_university_name_")),
            "universities league: each has a name of its own");
        Check(UniversityLeague.Catalogue[0].Owner == SchoolOwner.Council && UniversityLeague.Catalogue.Skip(1).All(d => SchoolOwner.IsTrust(d.Owner))
              && UniversityLeague.Catalogue.Skip(1).Select(d => d.Owner).Distinct().Count() == 4, "universities league: the council runs Hudson City University and each of the four trusts one of the others");
        bool within = true;
        foreach (UniDef d in UniversityLeague.Catalogue)
        {
            within &= d.Places > 0 && d.Places <= UniversityRules.PlacesMost && d.Fee >= UniversityRules.FeeLeast && d.Fee <= UniversityRules.FeeMost && d.Staff > 0 && d.Skill > 0 && d.Skill <= 100
                      && d.Head > 0 && d.Head <= 100 && d.Name > 0 && d.Name <= 1000 && d.Focus >= 0 && d.Focus <= 2 && d.Marking >= 0 && d.Marking <= 2 && d.Cash >= 0 && d.District.StartsWith("ba:neighborhood_");
            within &= (long)d.Staff * UniversityRules.PlacesPerStaff >= d.Places * (d.Focus == (int)UniFocus.Teaching ? 110 : d.Focus == (int)UniFocus.Research ? 90 : 100) / 100;
        }
        Check(within, "universities league: every university starts inside the rules' bounds, its staff able to teach the places it offers");
        Check(UniversityLeague.Catalogue[3].Marking == (int)UniMarking.Generous && UniversityLeague.Catalogue.Where((d, i) => i != 3).All(d => d.Marking == (int)UniMarking.Fair),
            "universities league: Northbridge Technical marks generously by its catalogue and the others fairly");
        bool places = true;
        for (int i = 0; i < 5; i++)
        {
            string key = UniversityLeague.PlaceOf(i);
            places &= UniversityLeague.IdOf(key) == i && key == "#" + i;
        }
        Check(places && UniversityLeague.IdOf("#5") == -1 && UniversityLeague.IdOf("#a") == -1 && UniversityLeague.IdOf("#10") == -1 && UniversityLeague.IdOf("5 Elm Street") == -1
              && UniversityLeague.IdOf("") == -1 && UniversityLeague.IdOf(null) == -1 && UniversityLeague.IdOf("#") == -1, "universities league: a league place is '#' and its number, and nothing else reads as one");
        var s = new UniState();
        Check(s.League == null && s.Find("#0") == null, "universities league: a state starts with no league");
        UniversityLeague.Ensure(s);
        UniFile[] first = s.League;
        UniversityLeague.Ensure(s);
        Check(s.League.Length == 5 && ReferenceEquals(first, s.League) && s.Find("#2") == s.League[2] && s.Find("#9") == null && s.League.All(f => f.InLeague),
            "universities league: the league is made once from the catalogue and found by its places");
        Check(s.League.Take(4).All(f => f.Active && f.Staff > 0) && !s.League[4].Active && s.League[0].Name == 640 && s.League[1].Name == 700 && s.League[2].Name == 760 && s.League[3].Name == 520 && s.League[4].Name == 480
              && s.League[0].Fee == 70 && s.League[1].Fee == 140 && s.League[2].Fee == 220 && s.League[3].Fee == 90,
            "universities league: the four start chartered at the catalogue's names and fees and the fifth is not chartered");
        Check(s.Charter("#0") == s.League[0] && s.Charter("#4") == null, "universities league: a league university's charter is found like the player's");
    }

    // ---------------------------------------------------------------- the owners' levers

    private static UniFile LeagueFile(int id, int students, int waiting)
    {
        UniFile f = UniversityLeague.Start(id);
        f.Students = students;
        f.Waiting = waiting;
        return f;
    }

    private static void UniLeaguePolicyChecks()
    {
        UniFile f = LeagueFile(1, 700, 200);
        int open = UniversityRules.PlacesOpen(f);
        UniversityLeague.Policy(f, 1, 1);
        Check(open == 770 && f.Fee == 150, "universities league: a waiting list of over a tenth of the places raises the fee a step (" + f.Fee + ")");
        f = LeagueFile(1, 300, 0);
        UniversityLeague.Policy(f, 1, 1);
        Check(f.Fee == 130, "universities league: places standing under 85% full lower the fee a step (" + f.Fee + ")");
        f = LeagueFile(1, 700, 20);
        UniversityLeague.Policy(f, 1, 1);
        Check(f.Fee == 140, "universities league: a full university with a short list leaves its fee");
        f = LeagueFile(1, 500, 150);
        f.Cash = 1000;
        UniversityLeague.Policy(f, 1, 1);
        Check(f.Places == 710, "universities league: a long list and money open ten more places (" + f.Places + ")");
        f.Cash = -1;
        f.Waiting = 200;
        int before = f.Places;
        UniversityLeague.Policy(f, 1, 1);
        Check(f.Places == before, "universities league: a long list without money opens no places");
        f = LeagueFile(1, 200, 0);
        UniversityLeague.Policy(f, 1, 1);
        Check(f.Places == 690, "universities league: places standing under 70% full close ten (" + f.Places + ")");
        f = LeagueFile(1, 5, 0);
        f.Places = UniversityLeague.PlacesLeast;
        UniversityLeague.Policy(f, 1, 1);
        Check(f.Places == UniversityLeague.PlacesLeast, "universities league: no university offers fewer than " + UniversityLeague.PlacesLeast + " places");
        f = LeagueFile(2, 300, 0);
        f.Name = 400;
        UniversityLeague.Policy(f, 2, 1);
        Check(f.Scholar == UniversityRules.ScholarStep && f.Marking == (int)UniMarking.Generous, "universities league: a weak name draws scholarships and generous marking");
        f.Name = 800;
        UniversityLeague.Policy(f, 2, 2);
        Check(f.Scholar == 0 && f.Marking == (int)UniMarking.Fair, "universities league: a strong name drops them again and marks fairly from 550");
        f = LeagueFile(3, 400, 0);
        f.Name = 700;
        UniversityLeague.Policy(f, 3, 1);
        Check(f.Marking == (int)UniMarking.Generous, "universities league: a university whose catalogue marks generously keeps to it at any name");
        f = LeagueFile(0, 500, 0);
        f.Name = 500;
        UniversityLeague.Policy(f, 0, 1);
        Check(f.Marking == (int)UniMarking.Fair, "universities league: between 450 and 550 a university keeps the marking it has");
        // staffing to the ratio
        f = LeagueFile(2, 280, 0);
        f.Staff = 10;
        f.Skill = 60;
        Check(UniversityLeague.Need(f) == 19 && UniversityLeague.Staff(f, 2) == 6 && f.Staff == 16 && f.Skill == (int)Math.Round((60.0 * 10 + 78.0 * 6) / 16, MidpointRounding.AwayFromZero),
            "universities league: short of lecturers it takes on six a week at its catalogue's skill, the skill blending (" + f.Staff + ", " + f.Skill + ")");
        f.Staff = 40;
        Check(UniversityLeague.Staff(f, 2) == -(40 - 20) && f.Staff == 20, "universities league: two or more over, it lets the spare go but one (" + f.Staff + ")");
        f.Staff = 21;
        Check(UniversityLeague.Staff(f, 2) == 0 && f.Staff == 21, "universities league: one or two over is left alone");
        Check(UniversityLeague.Need(LeagueFile(2, 0, 0)) == 1 && UniversityLeague.Need(LeagueFile(2, 15, 0)) == 1 && UniversityLeague.Need(LeagueFile(2, 16, 0)) == 2, "universities league: the staff needed is the students over the ratio, one at least");
        // two hundred weeks of levers never leave the bounds
        f = LeagueFile(1, 100, 0);
        bool bounded = true;
        for (int w = 1; w <= 200; w++)
        {
            f.Students = w % 3 == 0 ? 600 : w % 3 == 1 ? 40 : 330;
            f.Waiting = w % 2 == 0 ? 300 : 0;
            f.Name = (w * 37) % 1001;
            UniversityLeague.Policy(f, 1, w);
            bounded &= f.Fee >= UniversityRules.FeeLeast && f.Fee <= UniversityRules.FeeMost && f.Places >= UniversityLeague.PlacesLeast && f.Places <= UniversityRules.PlacesMost
                       && f.Scholar >= 0 && f.Scholar <= UniversityRules.ScholarMost && f.Staff >= 1 && f.Skill >= 0 && f.Skill <= 100;
        }
        Check(bounded, "universities league: two hundred weeks of any students, lists and names keep fee, places, scholarships and staff within their bounds");
        // money
        f = LeagueFile(0, 500, 0);
        UniversityRules.Takings(f, out long fees, out long grants);
        UniFile trust = LeagueFile(1, 500, 0);
        Check(UniversityLeague.Income(f, 0) == fees + grants + 500L * UniversityLeague.CouncilPerStudent && UniversityLeague.Income(trust, 1) == 500L * 140,
            "universities league: the council's own university is granted a student a day, a trust's is not");
        f = LeagueFile(2, 280, 0);
        UniversityRules.Takings(f, out fees, out grants);
        Check(UniversityLeague.Income(f, 2) == fees + grants && grants == 280L * UniversityRules.GrantDay, "universities league: a research university's grants are in its takings");
        Check(UniversityLeague.Costs(f, 2) == 28L * UniversityLeague.LecturerDay + UniversityLeague.DeanDay + 280L * UniversityLeague.StudentDay + UniversityLeague.Def(2).Upkeep && UniversityLeague.Profit(f, 2) == UniversityLeague.Income(f, 2) - UniversityLeague.Costs(f, 2),
            "universities league: a day's costs are the lecturers, the dean, the students and the buildings");
        // the council's money for universities moves its own university's staff a point a week, by a limit, and nobody else's
        UniState s = new UniState();
        UniversityLeague.Ensure(s);
        UniFile hudson = s.League[0];
        int skill0 = hudson.Skill;
        int[] otherSkills = s.League.Skip(1).Select(x => x.Skill).ToArray();
        for (int day = 7; day <= 7 * 12; day += 7)
        {
            UniversityLeague.Running(s, day, +1);
        }
        Check(UniversityLeague.CouncilSkill(0, +1) == skill0 + UniversityLeague.CouncilSway && UniversityLeague.CouncilSkill(0, -1) == skill0 - UniversityLeague.CouncilSway && UniversityLeague.CouncilSkill(0, 0) == skill0
              && hudson.Skill == skill0 + UniversityLeague.CouncilSway, "universities league: more money for grants lifts the council's staff a point a week up to six points (" + hudson.Skill + ")");
        for (int day = 7 * 13; day <= 7 * 40; day += 7)
        {
            UniversityLeague.Running(s, day, -1);
        }
        Check(hudson.Skill == skill0 - UniversityLeague.CouncilSway || hudson.Skill == UniversityLeague.CouncilSkill(0, -1), "universities league: less money for grants lowers them again to six below (" + hudson.Skill + ")");
        Check(s.League.Skip(1).Select(x => x.Skill).SequenceEqual(otherSkills), "universities league: a trust's staff do not follow the council's money");
        var rich = new UniState();
        UniversityLeague.Ensure(rich);
        rich.League[1].Students = 300;
        long cash = rich.League[1].Cash;
        UniversityLeague.Running(rich, 3, 0);
        Check(rich.League[1].Cash == cash + UniversityLeague.Profit(rich.League[1], 1), "universities league: each day a university's account takes its profit");
        rich.League[1].Cash = UniversityLeague.CashLimit;
        UniversityLeague.Running(rich, 4, 0);
        Check(rich.League[1].Cash <= UniversityLeague.CashLimit, "universities league: an account is held within its limit");
    }

    // ---------------------------------------------------------------- the market, in a session and out

    private static void UniLeagueMarketChecks()
    {
        var s = new UniState();
        UniversityLeague.Ensure(s);
        foreach (UniFile f in s.League)
        {
            f.Students = 0;
        }
        var league = new int[5];
        var none = new int[0];
        UniversityLeague.Market(s, 1400, false, league, none);
        Check(league.Sum() == 1400 && league[4] == 0 && league.Take(4).All(n => n > 0), "universities league: the four chartered universities share the whole pool, the unchartered one nothing (" + string.Join(", ", league) + ")");
        UniFile mine = UniversityRules.Start("1 Mine Street", 0, 1, LeagueYear);
        mine.Staff = 8;
        s.Files.Add(mine);
        var leagueOut = new int[5];
        var playerOut = new int[1];
        UniversityLeague.Market(s, 1400, false, leagueOut, playerOut);
        Check(leagueOut.Sum() + playerOut.Sum() == 1400 && playerOut[0] > 0 && leagueOut.Sum() < 1400, "universities league: out of a session the player's university takes its share from the league's (" + playerOut[0] + ")");
        var leagueIn = new int[5];
        var playerIn = new int[1];
        UniversityLeague.Market(s, 1400, true, leagueIn, playerIn);
        Check(leagueIn.SequenceEqual(league) && playerIn[0] > 0, "universities league: in a session the league is what it is without the player's university, which draws its students on top (" + playerIn[0] + ")");
        mine.Fee = 40;
        mine.Scholar = 25;
        mine.Name = 900;
        var leagueIn2 = new int[5];
        var playerIn2 = new int[1];
        UniversityLeague.Market(s, 1400, true, leagueIn2, playerIn2);
        var leagueOut2 = new int[5];
        var playerOut2 = new int[1];
        UniversityLeague.Market(s, 1400, false, leagueOut2, playerOut2);
        Check(leagueIn2.SequenceEqual(league) && playerIn2[0] > playerIn[0], "universities league: in a session whatever the player does to their fee, scholarships and name leaves every league university's applicants unchanged");
        Check(!leagueOut2.SequenceEqual(leagueOut) && playerOut2[0] > playerOut[0], "universities league: out of a session the same changes draw students from the league");
        Check(UniversityLeague.ApplicantsOf(s, mine, 1400, false) == playerOut2[0] && UniversityLeague.ApplicantsOf(s, mine, 99999, true) == UniversityLeague.ApplicantsOf(s, mine, 1, true)
              && UniversityLeague.ApplicantsOf(s, UniversityRules.Start("x", 0, 1, LeagueYear), 1400, false) == 0, "universities league: a charter given in the middle of a term draws its share of the pool; in a session the pool is the session's own");
        // the player's order of universities changes nothing
        var two = new UniState();
        UniversityLeague.Ensure(two);
        foreach (string place in new[] { "1 A Street", "2 B Street", "3 C Street" })
        {
            UniFile m = UniversityRules.Start(place, 0, 1, LeagueYear);
            m.Staff = 8;
            m.Fee = 100 + place[0] * 3 % 40;
            two.Files.Add(m);
        }
        var a1 = new int[5];
        var p1 = new int[3];
        UniversityLeague.Market(two, 1400, false, a1, p1);
        two.Files.Reverse();
        var a2 = new int[5];
        var p2 = new int[3];
        UniversityLeague.Market(two, 1400, false, a2, p2);
        Check(a1.SequenceEqual(a2) && p1.SequenceEqual(p2.Reverse()) && a1.Sum() + p1.Sum() == 1400, "universities league: the students each university takes do not depend on the order the player's are kept in");
        two.Files[0].Gone = 3;
        var a3 = new int[5];
        var p3 = new int[3];
        UniversityLeague.Market(two, 1400, false, a3, p3);
        Check(p3[0] == 0 && a3.Sum() + p3.Sum() == 1400, "universities league: a university of the player's whose academy is missing draws no students");
        // the league's pool alone: pool of nothing sends nobody
        var empty = new int[5];
        UniversityLeague.Market(s, 0, false, empty, new int[1]);
        Check(empty.All(n => n == 0), "universities league: an empty pool sends nobody");
    }

    // ---------------------------------------------------------------- years of days

    private static void UniLeagueYearsChecks()
    {
        int resultsDays = 0, terms = 0;
        bool bounded = true, onDays = true, ranked = true, news = true;
        var perYear = new Dictionary<int, int>();
        UniState run = LeagueRun(LeagueYear * 6, 1400, false, 0, null, (st, day, flags) =>
        {
            for (int i = 0; i < 5; i++)
            {
                UniFile f = st.League[i];
                bounded &= f.Students >= 0 && f.Students <= Math.Max(UniversityRules.PlacesOpen(f), 0) && f.Name >= 0 && f.Name <= 1000 && f.Fee >= UniversityRules.FeeLeast && f.Fee <= UniversityRules.FeeMost
                           && f.Places <= UniversityRules.PlacesMost && f.Results <= 100 && f.Waiting >= 0 && f.Staff >= 0;
                if ((st.LeagueFlags[i] & (int)UniDayFlags.TermStarted) != 0)
                {
                    terms++;
                }
                if ((st.LeagueFlags[i] & (int)UniDayFlags.Results) != 0)
                {
                    resultsDays++;
                    onDays &= SchoolRules.ResultsDay(day, LeagueYear);
                    perYear[i * 100 + f.Year] = perYear.TryGetValue(i * 100 + f.Year, out int n) ? n + 1 : 1;
                }
            }
            if (SchoolRules.ResultsDay(day, LeagueYear))
            {
                int[] ranks = st.League.Where(f => f.Active && f.Results >= 0).Select(f => UniversityRules.RankOf(st, f, out int count)).OrderBy(r => r).ToArray();
                ranked &= ranks.Length >= 4 && ranks.SequenceEqual(Enumerable.Range(1, ranks.Length));
                news &= st.News.Any(n => n.Kind == UniversityLeague.NewsResults && n.Day == day + 1 && n.Count == ranks.Length && n.Value == st.League.Where(f => f.Active).Max(f => f.Results));
            }
        });
        Check(bounded, "universities league: six years of days keep every league university's students within its places and its fee, places, name and staff within their bounds");
        Check(onDays && perYear.Values.All(n => n == 1) && resultsDays >= 4 * 6 && resultsDays <= 5 * 6, "universities league: results day comes once a year to each chartered university, on the council's day (" + resultsDays + " marked in six years)");
        Check(terms >= 4 * 18 && terms <= 5 * 18, "universities league: a new term admits each chartered university's students at every third of the year (" + terms + " admissions)");
        Check(ranked, "universities league: on every results day the marked universities are ranked one to the last, none twice");
        Check(news, "universities league: every results day puts the league table in the next morning's news, with its best score and how many were marked");
        Check(run.News.Count <= UniversityLeague.NewsKeep && run.News.All(n => n.Day >= LeagueYear * 6 - 2), "universities league: the news kept is the last days' only and no more than " + UniversityLeague.NewsKeep + " pieces (" + run.News.Count + ")");
        UniState again = LeagueRun(LeagueYear * 6, 1400, false, 0);
        Check(UniversityStore.Write(run) == UniversityStore.Write(again) && LeagueLine(run) == LeagueLine(again), "universities league: the same days give the same league, byte for byte (nothing left to chance)");
        // the league does not read the player's universities in a session
        UniState alone = LeagueRun(LeagueYear * 4, 1400, true, 0);
        UniState beside = LeagueRun(LeagueYear * 4, 1400, true, 0, new[] { 100, 40, 300 });
        Check(LeagueLine(alone) == LeagueLine(beside), "universities league: in a session four years of days leave the league the same whatever the player's universities do");
        // the league's own events in eight years of a session, each as it was put into the news the day it happened
        Func<int[], string> ownNews = withFees =>
        {
            var seen = new StringBuilder();
            LeagueRun(LeagueYear * 8, 1400, true, 0, withFees, (st, day, f) =>
            {
                foreach (UniNews n in st.News.Where(n => n.Day == day + 1 && n.Place.StartsWith("#") && n.Kind != UniversityLeague.NewsOwn && n.Kind != UniversityLeague.NewsResults))
                {
                    seen.Append(n.Day).Append(':').Append(n.Kind).Append(':').Append(n.Place).Append(':').Append(n.Value).Append(':').Append(n.Other).Append(';');
                }
            });
            return seen.ToString();
        };
        string aloneNews = ownNews(null), besideNews = ownNews(new[] { 40, 300 });
        Check(aloneNews.Length > 0 && aloneNews == besideNews, "universities league: eight years in a session leave the league's own news, its charterings, audits and withdrawals the same with or without the player's universities ("
            + aloneNews.Split(';').Length + " pieces)");
        UniState offA = LeagueRun(LeagueYear * 2, 1400, false, 0);
        UniState offB = LeagueRun(LeagueYear * 2, 1400, false, 0, new[] { 40 });
        Check(LeagueLine(offA) != LeagueLine(offB), "universities league: out of a session a university of the player's changes what the league's draw");
        UniState sessionPool = LeagueRun(LeagueYear, 1400, true, 0);
        UniState sessionOther = LeagueRun(LeagueYear, 5000, true, 0);
        Check(LeagueLine(sessionPool) == LeagueLine(sessionOther), "universities league: in a session the pool is the session's own, whatever this machine's population says");
        UniState small = LeagueRun(LeagueYear, 400, false, 0);
        UniState big = LeagueRun(LeagueYear, 3000, false, 0);
        Check(small.League.Take(4).Sum(f => f.Students) < big.League.Take(4).Sum(f => f.Students), "universities league: a bigger city's pool fills the league's places more");
        // the player's ranking and Standing through the league
        var flagsAt = new int[1];
        var st2 = new UniState();
        UniversityLeague.Ensure(st2);
        UniFile you = UniversityRules.Start("1 Mine Street", (int)UniFocus.Teaching, 1, LeagueYear);
        you.Staff = 12;
        you.Skill = 95;
        you.Head = 95;
        you.Name = 950;
        you.Scholar = 25;
        st2.Files.Add(you);
        for (int day = 1; day <= 240; day++)
        {
            UniversityRules.Day(st2, day, LeagueYear, 1400, false, 0, flagsAt);
        }
        int rank = UniversityRules.RankOf(st2, you, out int count);
        Check(you.Results >= 0 && you.Rank == rank && you.Rivals == count && count == 5 && rank >= 1 && rank <= 5, "universities league: results day ranks the player's university among the league's and keeps its place in its file (" + you.Rank + " of " + you.Rivals + ")");
        StandMove expected = UniversityRules.StandingOn(you.Results, you.Rank, you.Rivals, you.Focus);
        Check(you.StandNeighbourhood == expected.Neighbourhood && you.StandCustomers == expected.Customers && you.StandPress == expected.PressTenths,
            "universities league: what results day moved in Standing is the table's move for its results and its place");
        Check(st2.News.Any(n => n.Kind == UniversityLeague.NewsOwn && n.Place == "1 Mine Street" && n.Other == you.Rank && n.Count == you.Rivals && n.Value == you.Results),
            "universities league: the player's own place in the league is in the news");
    }

    // ---------------------------------------------------------------- founding and withdrawal

    private static void UniLeagueFoundingChecks()
    {
        int from = UniversityLeague.FoundYear(4);
        Check(from >= 3 && from <= 5 && UniversityLeague.FoundYear(4) == from && Enumerable.Range(0, 5).All(i => UniversityLeague.FoundYear(i) >= 3 && UniversityLeague.FoundYear(i) <= 5),
            "universities league: the year Ashford Institute may first be chartered is the third to the fifth, the same on every call (" + from + ")");
        int openedOn = 0;
        UniState run = LeagueRun(LeagueYear * 9, 1400, false, 0, null, (st, day, flags) =>
        {
            if (openedOn == 0 && st.League[4].Active)
            {
                openedOn = day;
            }
        });
        int y = openedOn > 0 ? SchoolRules.YearOf(openedOn, LeagueYear) : 0;
        Check(openedOn > 0 && y >= from && UniversityLeague.TermStart(openedOn, LeagueYear), "universities league: Ashford Institute is chartered on a term's first day, never before its year (day " + openedOn + ", year " + y + ", from " + from + ")");
        Check(run.League[4].Students > 0 && run.League[4].Results >= 0, "universities league: once chartered it takes students and is marked like the others (" + run.League[4].Students + " students, results " + run.League[4].Results + ")");
        UniState empty = LeagueRun(LeagueYear * 9, 400, false, 0);
        Check(!empty.League[4].Active, "universities league: a trust does not charter another while the city's students fill under 80% of the league's places");
        var s = new UniState();
        UniversityLeague.Ensure(s);
        Check(!UniversityLeague.Foundable(s, 4, 1, LeagueYear, 1400) && !UniversityLeague.Foundable(s, 0, 1, LeagueYear * 5, 1400), "universities league: nothing is chartered before its year, and a university that is chartered is not chartered again");
        int day2 = (from - 1) * LeagueYear + 1;
        foreach (UniFile f in s.League.Take(4))
        {
            f.Students = 0;
        }
        long places = UniversityLeague.PlacesOpen(s);
        Check(UniversityLeague.Foundable(s, 4, day2, LeagueYear, (int)places) && !UniversityLeague.Foundable(s, 4, day2 + 1, LeagueYear, (int)places) && !UniversityLeague.Foundable(s, 4, day2, LeagueYear, (int)(places * 79 / 100)),
            "universities league: on a term's first day of its year it is chartered at 80% demand and not at 79%, and not on any other day");
        int made = UniversityLeague.Found(s, day2, LeagueYear, (int)places);
        UniFile ash = s.League[4];
        Check(made == 1 && ash.Active && ash.Chartered == day2 && ash.Name == 480 && ash.Cash == Math.Max(0, UniversityLeague.Def(4).Cash) - UniversityRules.CharterFee
              && s.News.Any(n => n.Kind == UniversityLeague.NewsChartered && n.Place == "#4" && n.Day == day2 + 1), "universities league: a charter is given by the same terms, paid by its trust, and is in the next morning's news");
        var poor = new UniState();
        UniversityLeague.Ensure(poor);
        poor.League[4].Cash = -9000000;
        // a trust's money never keeps it from chartering what its catalogue funds
        Check(UniversityLeague.Foundable(poor, 4, day2, LeagueYear, (int)places), "universities league: the charter's money terms are the trust's catalogue funds, not a debt it ran into");
        // withdrawal: a second year on probation withdraws a league university, and it is chartered again two years on
        var w = new UniState();
        UniversityLeague.Ensure(w);
        w.League[3].Staff = 1;   // far too few lecturers
        w.League[3].Skill = 5;
        w.League[3].Head = 5;
        w.League[3].Name = 100;
        bool withdrawn = false;
        int withdrawnYear = 0, back = 0;
        var flags = new int[0];
        for (int day = 1; day <= LeagueYear * 9 && back == 0; day++)
        {
            w.League[3].Staff = Math.Min(w.League[3].Staff, 1);   // its owner's weekly hiring never lasts a day: it stays a university with no one to teach
            w.League[3].Skill = Math.Min(w.League[3].Skill, 5);
            w.League[3].Head = Math.Min(w.League[3].Head, 5);
            UniversityRules.Day(w, day, LeagueYear, 1400, false, 0, flags);
            if (!withdrawn && !w.League[3].Active && w.League[3].Year > 0)
            {
                withdrawn = true;
                withdrawnYear = w.League[3].Year;
                Check((w.LeagueFlags[3] & (int)UniDayFlags.Withdrawn) != 0 && w.News.Any(n => n.Kind == UniversityLeague.NewsWithdrawn && n.Place == "#3"), "universities league: a second year on probation withdraws a league university's charter, and the paper says so");
            }
            else if (withdrawn && w.League[3].Active)
            {
                back = day;
            }
        }
        UniFile weak = w.League[3];
        Check(withdrawn, "universities league: the council withdraws a league university the same way it withdraws the player's (year " + weak.Year + ", probation " + weak.Probation + ", verdict " + weak.Accreditation
              + ", results " + weak.Results + ", teaching " + UniversityRules.Teaching(weak) + ", students " + weak.Students + ", staff " + weak.Staff + ", chartered " + weak.Chartered + ")");
        Check(back > 0 && SchoolRules.YearOf(back, LeagueYear) >= withdrawnYear + UniversityLeague.RefoundYears && UniversityLeague.TermStart(back, LeagueYear),
            "universities league: a trust charters a withdrawn university again " + UniversityLeague.RefoundYears + " years on, on a term's first day (day " + back + ", withdrawn in year " + withdrawnYear + ")");
    }

    // ---------------------------------------------------------------- ranks

    private static void UniLeagueRankChecks()
    {
        var s = new UniState();
        UniversityLeague.Ensure(s);
        for (int i = 0; i < 4; i++)
        {
            s.League[i].Results = 50 + i * 5;   // 50, 55, 60, 65
        }
        UniFile mine = UniversityRules.Start("1 Mine Street", 0, 1, LeagueYear);
        mine.Results = 60;
        s.Files.Add(mine);
        int count;
        Check(UniversityRules.RankOf(s, s.League[3], out count) == 1 && count == 5 && UniversityRules.RankOf(s, s.League[0], out _) == 5, "universities league: the best results rank first and the worst last");
        Check(UniversityRules.RankOf(s, s.League[2], out _) == 2 && UniversityRules.RankOf(s, mine, out _) == 3, "universities league: equal results go to the lower place key first (the league's '#' before a street)");
        Check(UniversityRules.RankOf(s, s.League[4], out count) == 0 && count == 5, "universities league: a university that is not chartered has no place and is not counted");
        mine.Results = -1;
        Check(UniversityRules.RankOf(s, mine, out count) == 0 && count == 4, "universities league: a university with no results yet has no place and is not counted");
        mine.Results = 99;
        mine.Gone = 2;
        Check(UniversityRules.RankOf(s, mine, out count) == 0 && count == 4, "universities league: a university whose academy is missing has no place and is not counted");
        mine.Gone = 0;
        s.League[3].Chartered = 0;
        Check(UniversityRules.RankOf(s, mine, out count) == 1 && count == 4, "universities league: a withdrawn university leaves the table");
        Check(UniversityRules.RankOf(new UniState(), null, out count) == 0 && count == 0, "universities league: nothing ranks nothing");
        // a withdrawal must not move the places of the universities after it on the same day: all are ranked before any is settled
        var d = new UniState();
        UniversityLeague.Ensure(d);
        foreach (UniFile f in d.League.Take(4))
        {
            f.Staff = Math.Max(f.Staff, 40);
            f.Skill = 90;
            f.Head = 90;
            f.Students = 100;
            f.Term = SchoolRules.TermOf(240, LeagueYear);
        }
        d.League[0].Staff = 1;
        d.League[0].Skill = 5;
        d.League[0].Head = 5;
        d.League[0].Probation = 1;
        d.League[0].Name = 50;
        d.League[0].Term = SchoolRules.TermOf(240, LeagueYear);
        UniversityRules.Day(d, 240, LeagueYear, 1400, false, 0, new int[0]);
        int[] ranks = d.League.Take(4).Select(f => f.Rank).OrderBy(r => r).ToArray();
        Check((d.LeagueFlags[0] & (int)UniDayFlags.Withdrawn) != 0 && ranks.SequenceEqual(new[] { 1, 2, 3, 4 }) && d.League.Take(4).All(f => f.Rivals == 4),
            "universities league: a university withdrawn on results day still counts in that day's table, and the others keep their places (" + string.Join(", ", ranks) + ")");
    }

    // ---------------------------------------------------------------- the line

    private static void UniLeagueStoreChecks()
    {
        UniState s = LeagueRun(LeagueYear * 2 + 100, 1400, false, 0, null);
        UniFile mine = UniversityRules.Start("7 Elm Street", (int)UniFocus.Research, 5, LeagueYear);
        mine.Rank = 3;
        mine.Rivals = 5;
        mine.Cash = 1234;
        s.Files.Add(mine);
        UniversityRules.AddNews(s, 800, UniversityLeague.NewsOwn, "7 Elm Street", 61, 3, 5);
        string line = UniversityStore.Write(s);
        UniState back = UniversityStore.Read(line, out int version);
        Check(back != null && version == UniversityStore.Version && UniversityStore.Write(back) == line && line.Contains("^l:#0|") && line.Contains("^n:") && back.League != null && back.League.Length == 5
              && back.League[4].Place == "#4" && back.Files.Count == 1 && back.Files[0].Rank == 3 && back.Files[0].Rivals == 5 && back.Files[0].Cash == 1234, "universities league store: the league, the news and the ranks round trip byte for byte in the same version");
        Check(LeagueLine(back) == LeagueLine(s) && back.News.Count == s.News.Count && back.News.Zip(s.News, (a, b) => a.Day == b.Day && a.Kind == b.Kind && a.Place == b.Place && a.Value == b.Value && a.Other == b.Other && a.Count == b.Count).All(x => x),
            "universities league store: every figure of every league university and every piece of news comes back");
        var old = new UniState();
        old.Files.Add(UniversityRules.Start("7 Elm Street", 0, 5, LeagueYear));
        string oldLine = UniversityStore.Write(old);
        UniState readOld = UniversityStore.Read(oldLine, out _);
        Check(!oldLine.Contains("^l:") && !oldLine.Contains("^n:") && readOld != null && readOld.League == null && readOld.Files.Count == 1, "universities league store: an older line with no league reads with none, and the league starts from the catalogue");
        // a record of stage one (29 fields, no account, no rank)
        string stageOne = "v=1^a:5|9^u:7 Elm Street|5|0|90|40|3|100|6|60|50|0|1|400|-1|-1|0|0|0|-1|-1|0|0|0|0|0|0|0|0|0";
        UniState one = UniversityStore.Read(stageOne, out _);
        Check(one != null && one.Files.Count == 1 && one.Files[0].Cash == 0 && one.Files[0].Rank == 0 && one.Files[0].Rivals == 0 && one.Files[0].Students == 40, "universities league store: a record made before the league's fields reads with them empty");
        // damage and bounds
        string wide = string.Join("|", new[] { "#0", "1", "0", "99999" }.Concat(Enumerable.Repeat("9", 25)).Concat(new[] { "0", "99999999999999999999" }));
        string damaged = "v=1^a:1|1^l:" + wide + ";#0|1|0|1|0|0|40|1|1|1|0;#9|1|0|1;banana;#2^n:1|99|#0|1|1|1;x|1|#0|1|1|1|1;5|2|#1|1|2|3";
        UniState dmg = UniversityStore.Read(damaged, out _);
        Check(dmg != null && dmg.League != null && dmg.League.Length == 5 && dmg.League.All(f => f != null && f.Place == UniversityLeague.PlaceOf(Array.IndexOf(dmg.League, f))),
            "universities league store: a damaged league part still gives five universities, a missing or broken one from the catalogue");
        Check(dmg.League[0].Places == UniversityRules.PlacesMost && dmg.League[0].Cash == 0 && dmg.League[2].Staff == UniversityLeague.Def(2).Staff && dmg.League[1].Fee == UniversityLeague.Def(1).Fee,
            "universities league store: a figure out of bounds is held to its bound, a repeated record is passed over, a short one starts from the catalogue (" + dmg.League[0].Places + ")");
        Check(dmg.News.Count == 1 && dmg.News[0].Kind == UniversityLeague.NewsResults && dmg.News[0].Place == "#1" && dmg.News[0].Day == 5,
            "universities league store: news of an unknown kind, with no day or too short to read is passed over (" + dmg.News.Count + " kept)");
        var crowd = new StringBuilder("v=1^a:1|1^n:");
        for (int i = 0; i < 60; i++)
        {
            crowd.Append(i > 0 ? ";" : string.Empty).Append(1000 + i).Append("|2|#0|50|0|5");
        }
        Check(UniversityStore.Read(crowd.ToString(), out _).News.Count == UniversityLeague.NewsKeep, "universities league store: a line cannot hold more than " + UniversityLeague.NewsKeep + " pieces of news");
        string future = line.Replace("v=1", "v=2") + "^q:whatever";
        UniState newer = UniversityStore.Read(future, out int v2);
        Check(newer != null && v2 == 2 && newer.League != null && UniversityStore.Write(newer).Replace("v=1", "v=2") == line.Replace("v=1", "v=2"), "universities league store: a later version's line is read as far as this one knows it");
        // the league never turns up among the player's
        UniState mixed = UniversityStore.Read("v=1^a:1|1^u:#1|1|0|90|40|3|100|6|60|50|0|1|400|-1|-1|0|0|0|-1|-1|0|0|0|0|0|0|0|0|0", out _);
        Check(mixed != null && mixed.Files.Count == 0 && mixed.League == null, "universities league store: a league record among the player's is passed over and starts no league");
        // the data of a save without a line is a state without a league, and the league's first day makes it
        UniState fresh = UniversityStore.Load(new Dictionary<string, string>(), UniversityStore.Key, out int none);
        Check(fresh != null && fresh.League == null && none == 0 && fresh.News.Count == 0, "universities league store: a save with no line has no league until the universities first run");
    }

    // ---------------------------------------------------------------- the schools' pupils feed the intake

    private static void UniLeagueFeedChecks()
    {
        UniFile f = UniversityRules.Start("1 Mine Street", 0, 1, LeagueYear);
        int plain = UniversityRules.Intake(f);
        f.Feed = UniversityRules.FeedPer - 1;
        int under = UniversityRules.Intake(f);
        f.Feed = UniversityRules.FeedPer;
        int one = UniversityRules.Intake(f);
        f.Feed = UniversityRules.FeedPer * UniversityRules.FeedMost;
        int most = UniversityRules.Intake(f);
        f.Feed = 100000;
        int over = UniversityRules.Intake(f);
        f.Feed = -50;
        Check(under == plain && one == plain + 1 && most == plain + UniversityRules.FeedMost && over == most && UniversityRules.Intake(f) == plain,
            "universities league: every " + UniversityRules.FeedPer + " pupils of the player's own schools lift the intake a point, up to " + UniversityRules.FeedMost + " (" + plain + ", " + one + ", " + most + ")");
        f.Feed = 400;
        int earnedFed = UniversityRules.EarnedOf(f);
        f.Feed = 0;
        Check(earnedFed >= UniversityRules.EarnedOf(f) && UniversityRules.Intake(f) == plain, "universities league: pupils feeding a university never lower what it earns");
    }

    // ---------------------------------------------------------------- the sources and the texts

    private static void UniLeagueSourceChecks()
    {
        string league = ModSource(@"Universities\UniversityLeague.cs"), paper = ModSource(@"Universities\UniversityDirector.Paper.cs"), wiring = ModSource(@"Wiring\Wiring.UniversityLinks.cs");
        string bridges = ModSource(@"Universities\UniversityBridges.cs"), day = ModSource(@"Universities\UniversityDirector.Day.cs"), rules = ModSource(@"Universities\UniversityRules.cs");
        string page = ModSource(@"Universities\UniversityPage.cs"), kit = ModSource(@"Ui\Work\CampusLive.Universities.cs"), tests = ModSource(@"Universities\UniversityDirector.Tests.cs");
        Check(league.Contains("<summary>") && league.Contains("COST:") && paper.Contains("COST:"), "universities league sources: the classes state their cost");
        Check(league.Contains("UniversityRules.CharterMet(ask) == CharterNeed.None") && ModSource(@"Universities\UniversityDirector.Sessions.cs").Contains("NeedKey(Need(a))") && ModSource(@"Universities\UniversityDirector.Market.cs").Contains("UniversityRules.CharterMet(AskOf(a))"),
            "universities league sources: a trust's chartering and the player's are judged by the same function, UniversityRules.CharterMet");
        Check(!Regex.IsMatch(league, @"\bUnityEngine\b|\bRandom\b|DateTime|\bTime\.|GetHashCode|SaveGameManager|Notifications"), "universities league sources: the league's rules are game-free and leave nothing to chance");
        Check(wiring.Contains("_paperBefore = News.Extra;") && wiring.Contains("News.Extra = Paper;") && wiring.Contains("News.Extra = _paperBefore;") && wiring.Contains("_paperBefore?.Invoke(day, into);")
              && wiring.Contains("UniversityDirector.Stories(day, Stories)") && wiring.Contains("into.Insert(1, item)"), "universities league sources: the paper's pieces are chained after the others', the lead after the masthead, and put back when the universities stop");
        Check(wiring.Contains("UniversityBridges.Council = () => CivicPolicy.Position(Lever.Grants);") && wiring.Contains("UniversityBridges.Feeder = Feeder;") && wiring.Contains("i < schools.Files.Length") && wiring.Contains("f.Owner == SchoolOwner.Player"),
            "universities league sources: the council's money and the player's schools' pupils are wired, the pupils only while the player owns the school");
        Check(bridges.Contains("public static Func<int> Council;") && bridges.Contains("public static Func<int> Feeder;") && bridges.Contains("Council = null;") && bridges.Contains("Feeder = null;"), "universities league sources: both bridges have a default and are put back");
        Check(day.Contains("UniversityRules.Day(_state, day, year, UniversityRules.Pool(UniversityBridges.StudentsNow()), UniversityGame.InSession, UniversityBridges.CouncilNow(), flags)") && day.Contains("UniversityLeague.Ensure(_state);"),
            "universities league sources: the day's pass hands the rules the session and the council's money, and makes the league when the save has none");
        Check(rules.Contains("pool = UniversityLeague.PoolInSession;") && rules.Contains("UniversityLeague.Found(s, day, year, pool);") && !Regex.IsMatch(rules, @"inSession\s*\?\s*\w+\.Files"),
            "universities league sources: in a session the pool is the session's own and the chartering looks at the league alone");
        Check(page.Contains("LeaguePrefix") && page.Contains("LeagueBox(box, s, league)") && page.Contains("ColRunBy") && page.Contains("ColRank") && kit.Contains("UniLeagueRow(w, state, i)") && kit.Contains("UniLeagueId + id")
              && kit.Contains("\"reallife_university_col_rank\""), "universities league sources: the league's rows and its box are on the old interface and on the kit");
        int rowAt = kit.IndexOf("private static WorkRow UniLeagueRow(", StringComparison.Ordinal), rowEnd = kit.IndexOf("private static void UniCharter(", StringComparison.Ordinal);
        Check(rowAt > 0 && rowEnd > rowAt && !kit.Substring(rowAt, rowEnd - rowAt).Contains("Acts.Add"), "universities league sources: a league university's row has nothing to press on the kit");
        Check(tests.Contains("TestLeague()") && tests.Contains("TestOpen()") && ModSource(@"Universities\UniversityGuide.cs").Contains("\"Universities check (league)\"") && ModSource(@"Universities\UniversityGuide.cs").Contains("\"Universities check (open)\""),
            "universities league sources: the league's census and the later university's chartering are test entries that write their lines");
        Check(!Regex.IsMatch(rules, @"CityPull") && !Regex.IsMatch(day, @"OthersPull"), "universities league sources: the fixed pull of the city's other universities is gone, the league's own pulls stand in its place");
        Check(Regex.IsMatch(paper, @"Piece\(UniversityText\.PaperResults\(n\.Day\), true,") && paper.Contains("n.Other == 1, ") && paper.Contains("PaperAudit(n.Day, n.Place, mine), mine,"),
            "universities league sources: the league table leads the paper, a first place leads, and the player's own audit leads");
        // every placeholder of a paper key is one the paper fills
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("universities league texts", words, codes))
        {
            return;
        }
        var filled = new HashSet<string>(Regex.Matches(paper, "\"([a-z]+)\"").Select(m => m.Groups[1].Value));
        foreach (string key in words[0].Keys.Where(k => k.StartsWith("reallife_university_paper_") && k != "reallife_university_paper_the_city"))
        {
            var named = Regex.Matches(words[0][key], @"\{([a-z_]+)\}").Select(m => m.Groups[1].Value).Distinct().ToList();
            Check(named.Count > 0 && named.All(filled.Contains) && words[0][key].Length <= 240, "universities league texts: every name in " + key + " is one the paper fills, and the piece is short (" + string.Join(", ", named) + ")");
        }
        foreach (string key in new[] { "reallife_university_league_about", "reallife_university_league_later", "reallife_university_league_withdrawn" })
        {
            var named = Regex.Matches(words[0][key], @"\{([a-z_]+)\}").Select(m => m.Groups[1].Value).Distinct().ToList();
            Check(named.All(n => page.Contains("\"" + n + "\"") && kit.Contains("\"" + n + "\"")), "universities league texts: every name in " + key + " is one both interfaces fill");
        }
        Check(Enumerable.Range(0, 5).All(i => words[0].ContainsKey(UniversityLeague.Def(i).Key) && words[0][UniversityLeague.Def(i).Key].Length > 0)
              && words[0]["reallife_university_name_hudson"] == "Hudson City University", "universities league texts: each league university's name is in en.json");
        string guideText = words[0].TryGetValue("reallife_guide_universities", out string g) ? g : string.Empty;
        Check(guideText.Contains("{uni_league_count}") && guideText.Contains("{uni_found_from}") && guideText.Contains("{uni_demand}") && guideText.Contains("{uni_feed_per}") && guideText.Contains("# The league"),
            "universities league texts: the Guide page has the league, its chartering and the schools' pupils");
        var paperKeys = words[0].Keys.Where(k => k.StartsWith("reallife_university_paper_")).ToList();
        Check(paperKeys.Count(k => k.StartsWith("reallife_university_paper_results")) == 3 && paperKeys.Count(k => k.StartsWith("reallife_university_paper_own")) == 6 && paperKeys.Count(k => k.StartsWith("reallife_university_paper_audit")) == 3
              && paperKeys.Count(k => k.StartsWith("reallife_university_paper_chartered")) == 2, "universities league texts: the lines the paper prints each year have several tellings");
    }
}
