using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Schools;
using SportPlan = RealLifeOverhaul.Schools.Plan;   // the checker has a Plan method of its own

// School sport (Scripts/Schools, stage 2 of the campus work): the pairings of the twelve schools, the fixture days, each school's style and strength, the plan triangle, the
// half-time talk, the match model (bounds, determinism, how often the stronger side and the right plan win), what a result does to points, names and the last match, the
// season's close, a day's pass (once, in order, off with the option), the sport's terms in the families' pull, the takings, the costs and the intake (none with the option
// off), the owners' sport steps for the trusts and the player alike, the schools' line with its new parts and an old line without them, and the sources.
internal static partial class Program
{
    private static void SchoolSportChecks()
    {
        SportPairingChecks();
        SportStrengthChecks();
        SportMatchChecks();
        SportResultChecks();
        SportSeasonChecks();
        SportTermChecks();
        SportPolicyChecks();
        SportStoreChecks();
        SportSourceChecks();
    }

    // A state with the sport counting.
    private static SchoolState SportState()
    {
        var s = new SchoolState();
        s.SportOn = true;
        return s;
    }

    // ---------------------------------------------------------------- the pairings and the calendar

    private static void SportPairingChecks()
    {
        bool matching = true, once = true, deterministic = true;
        var met = new int[SchoolRules.Count, SchoolRules.Count];
        for (int round = 0; round < SportRules.Rounds; round++)
        {
            int day = round * 7 + 3;   // a day of week 'round' of a year long enough that the round is the week
            var seen = new bool[SchoolRules.Count];
            for (int slot = 0; slot < SportRules.Slots; slot++)
            {
                SportRules.Pairing(Sport.Soccer, day, 1000000, slot, out int h, out int a);
                SportRules.Pairing(Sport.Soccer, day, 1000000, slot, out int h2, out int a2);
                SportRules.Pairing(Sport.Hoops, day, 1000000, slot, out int hh, out int ha);
                deterministic &= h == h2 && a == a2 && hh == h && ha == a;
                matching &= h != a && !seen[h] && !seen[a] && h >= 0 && h < SchoolRules.Count && a >= 0 && a < SchoolRules.Count;
                seen[h] = true;
                seen[a] = true;
                met[Math.Min(h, a), Math.Max(h, a)]++;
            }
            matching &= seen.All(x => x);
        }
        for (int i = 0; i < SchoolRules.Count; i++)
        {
            for (int j = i + 1; j < SchoolRules.Count; j++)
            {
                once &= met[i, j] == 1;
            }
        }
        foreach (int year in new[] { 30, 60, 120 })
        {
            for (int week = 0; week * 7 < year; week++)
            {
                var seen = new bool[SchoolRules.Count];
                for (int slot = 0; slot < SportRules.Slots; slot++)
                {
                    SportRules.Pairing(Sport.Soccer, week * 7 + 3, year, slot, out int h, out int a);
                    matching &= h != a && !seen[h] && !seen[a];
                    seen[h] = true;
                    seen[a] = true;
                }
                matching &= seen.All(x => x);
            }
        }
        Check(matching, "schools sport: every round of the circle pairs the twelve schools, each once, in both sports and in years of 30, 60 and 120 days");
        Check(once, "schools sport: in eleven rounds every pair of schools meets exactly once");
        Check(deterministic && SportRules.Round(1, 60) == 0 && SportRules.Round(8, 60) == 1 && SportRules.Round(1 + 7 * 11, 1000000) == 0 && SportRules.Round(61, 60) == 0,
            "schools sport: the same day, year and slot give the same pair, the round turns with the week of the year and starts again with the year");
        int soccer = 0, hoops = 0, wrong = 0;
        for (int day = 1; day <= 60; day++)
        {
            soccer += SportRules.FixtureDay(day, Sport.Soccer) ? 1 : 0;
            hoops += SportRules.FixtureDay(day, Sport.Hoops) ? 1 : 0;
            wrong += SportRules.FixtureDay(day, Sport.Soccer) && ((day - 1) % 7 != 2 || !SchoolRules.SchoolDay(day)) ? 1 : 0;
            wrong += SportRules.FixtureDay(day, Sport.Hoops) && ((day - 1) % 7 != 4 || !SchoolRules.SchoolDay(day)) ? 1 : 0;
        }
        Check(soccer == 9 && hoops == 8 && wrong == 0 && !SportRules.FixtureDay(0, Sport.Soccer) && SportRules.FixtureDay(3, Sport.Soccer) && SportRules.FixtureDay(5, Sport.Hoops) && !SportRules.FixtureDay(5, Sport.Soccer),
            "schools sport: soccer is on Wednesdays and basketball on Fridays, on school days only: " + soccer + " and " + hoops + " in a 60 day year");
        var s = new SchoolState();
        s.Files[3].Owner = SchoolOwner.Player;
        bool turned = true, swapped = false;
        for (int round = 0; round < SportRules.Rounds; round++)
        {
            for (int slot = 0; slot < SportRules.Slots; slot++)
            {
                SportRules.Pairing(Sport.Soccer, round * 7 + 3, 1000000, slot, out int ph, out int pa);
                SportRules.Fixture(s, Sport.Soccer, round * 7 + 3, 1000000, slot, out int home, out int away);
                turned &= away != 3 && ((home == ph && away == pa) || (home == pa && away == ph));
                swapped |= pa == 3 && home == 3;
            }
        }
        Check(turned && swapped, "schools sport: a fixture of a school the player runs is always on its own ground when the other is not theirs");
    }

    // ---------------------------------------------------------------- style and strength

    private static void SportStrengthChecks()
    {
        var s = new SchoolState();
        bool inRange = true, deterministic = true;
        int differ = 0;
        for (int id = 0; id < SchoolRules.Count; id++)
        {
            for (int season = 1; season <= 4; season++)
            {
                SportPlan a = SportRules.Style(id, Sport.Soccer, season);
                inRange &= (int)a >= 0 && (int)a <= 2;
                deterministic &= a == SportRules.Style(id, Sport.Soccer, season);
                differ += a != SportRules.Style(id, Sport.Hoops, season) ? 1 : 0;
            }
        }
        Check(inRange && deterministic && differ > 5, "schools sport: a school's style is one of the three plans, fixed for a season and not the same in every sport");
        var counts = new int[3];
        for (int id = 0; id < SchoolRules.Count; id++)
        {
            for (int season = 1; season <= 20; season++)
            {
                counts[(int)SportRules.Style(id, Sport.Soccer, season)]++;
            }
        }
        Check(counts.All(c => c > 50), "schools sport: the three styles are all liked by some school: " + string.Join(",", counts));
        bool triangle = true;
        foreach (SportPlan p in new[] { SportPlan.Attack, SportPlan.Control, SportPlan.Counter })
        {
            foreach (SportPlan q in new[] { SportPlan.Attack, SportPlan.Control, SportPlan.Counter })
            {
                int e = SportRules.PlanEdge(p, q);
                triangle &= p == q ? e == 0 : (e == 8 || e == -8) && e == -SportRules.PlanEdge(q, p) && (e == 8) == SportRules.Beats(p, q);
            }
            triangle &= SportRules.PlanEdge(SportRules.CounterTo(p), p) == 8;
        }
        Check(triangle && SportRules.Beats(SportPlan.Counter, SportPlan.Attack) && SportRules.Beats(SportPlan.Attack, SportPlan.Control) && SportRules.Beats(SportPlan.Control, SportPlan.Counter),
            "schools sport: counter beats attack, attack beats control, control beats counter, by 8 either way, and a plan against its own style is worth nothing");
        SchoolFile birch = s.Files[0], calder = s.Files[4], council = s.Files[5];
        int sb = SportRules.Strength(birch, Sport.Soccer), sc = SportRules.Strength(calder, Sport.Soccer), sn = SportRules.Strength(council, Sport.Hoops);
        Check(sb >= 40 && sb <= 52 && sc >= 48 && sc <= 60 && sn >= 40 && sn <= 55 && sc > sb, "schools sport: at the start strengths stand near 45 to 55: Birchwood " + sb + ", Calder " + sc + ", a council school " + sn);
        SchoolFile f = SchoolRules.Start(1);
        int plain = SportRules.Strength(f, Sport.Soccer);
        f.Sport.Fund = 4;
        int funded = SportRules.Strength(f, Sport.Soccer);
        f.Sport.Scholar = 10;
        int scholars = SportRules.Strength(f, Sport.Soccer);
        f.Skill = 90;
        int skilled = SportRules.Strength(f, Sport.Soccer);
        f.Sport.Fund = 0;
        f.Sport.Scholar = 0;
        f.Skill = 0;
        f.Reputation = 0;
        int least = SportRules.Strength(f, Sport.Soccer);
        f.Sport.Fund = 4;
        f.Sport.Scholar = 10;
        f.Skill = 100;
        f.Reputation = 1000;
        f.Pupils = 10000;
        int most = SportRules.Strength(f, Sport.Soccer);
        Check(plain < funded && funded < scholars && scholars < skilled && skilled <= 100 && least >= 0 && least < 20 && most <= 100 && most >= 90,
            "schools sport: strength rises with funding, sports scholarships and skill, and stays within 0 to 100: " + plain + ", " + funded + ", " + scholars + ", " + skilled + ", least " + least + ", most " + most);
        Check(SportRules.Strength(birch, Sport.Soccer) == SportRules.Strength(birch, Sport.Hoops), "schools sport: the two sports differ in the match model, not in a school's strength");
        Check(SportRules.Squad(SchoolRules.Start(1)) >= 35 && SportRules.FundScore(SchoolRules.Start(1)) == 25, "schools sport: a school starts with funding level 1 and a squad of about 35 to 50");
    }

    // ---------------------------------------------------------------- the match

    private static void SportMatchChecks()
    {
        bool talk = SportRules.TalkFor(2, 1) == Talk.Hold && SportRules.TalkFor(0, 3) == Talk.Push && SportRules.TalkFor(1, 1) == Talk.Encourage;
        talk &= SportRules.TalkEdge(Talk.Hold, 1, 0) == 3 && SportRules.TalkEdge(Talk.Hold, 1, 1) == 0 && SportRules.TalkEdge(Talk.Hold, 0, 1) == -2;
        talk &= SportRules.TalkEdge(Talk.Push, 0, 1) == 5 && SportRules.TalkEdge(Talk.Push, 1, 1) == 2 && SportRules.TalkEdge(Talk.Push, 1, 0) == -4;
        talk &= SportRules.TalkEdge(Talk.Encourage, 3, 0) == 2 && SportRules.TalkEdge(Talk.Encourage, 0, 3) == 2 && SportRules.TalkEdge(Talk.Encourage, 2, 2) == 2;
        Check(talk, "schools sport: the half-time talk: hold the lead, push on when behind, encourage when level, worth 3, 5, 2 and the rest as written");
        var s = SportState();
        SchoolFile a = s.Files[1], b = s.Files[2];
        string before = SchoolStore.Write(s);
        SportResult r = SportRules.PlayAuto(a, b, Sport.Soccer, 17, 1);
        SportResult again = SportRules.PlayAuto(a, b, Sport.Soccer, 17, 1);
        Check(SchoolStore.Write(s) == before && r.HomeGoals == again.HomeGoals && r.AwayGoals == again.AwayGoals && r.HomeFirst == again.HomeFirst && r.HomePlan == again.HomePlan
              && r.AwayTalk == again.AwayTalk, "schools sport: a match changes no file (the result is applied separately) and the same day and schools give the same match");
        bool bounds = true, hoopsBounds = true, noDraw = true, variety = false;
        int first = -1;
        for (int day = 1; day <= 400; day++)
        {
            for (int i = 1; i < 5; i++)
            {
                SportResult m = SportRules.PlayAuto(s.Files[i], s.Files[i + 5], Sport.Soccer, day, 1 + day / 60);
                bounds &= m.HomeGoals >= 0 && m.HomeGoals <= 12 && m.AwayGoals >= 0 && m.AwayGoals <= 12 && m.HomeFirst <= m.HomeGoals && m.AwayFirst <= m.AwayGoals;
                SportResult h = SportRules.PlayAuto(s.Files[i], s.Files[i + 5], Sport.Hoops, day, 1 + day / 60);
                hoopsBounds &= h.HomeGoals >= 12 && h.HomeGoals <= 90 && h.AwayGoals >= 12 && h.AwayGoals <= 90;
                noDraw &= h.HomeGoals != h.AwayGoals;
                first = first < 0 ? m.HomeGoals : first;
                variety |= m.HomeGoals != first;
            }
        }
        Check(bounds && variety, "schools sport: a soccer match has goals from 0 to 12 in all, the second half adds to the first, and the scores vary with the day");
        Check(hoopsBounds && noDraw, "schools sport: a basketball match scores in the tens and is never a draw");
        // The equal sides: two copies of one school, side by side.
        SchoolFile home = SchoolRules.Start(1), away = SchoolRules.Start(1);
        away.Id = 2;
        int homeWin = 0, draw = 0, awayWin = 0, rightWin = 0, wrongWin = 0, n = 3000;
        for (int day = 1; day <= n; day++)
        {
            SportPlan awayStyle = SportRules.Style(2, Sport.Soccer, 1 + day / 60), homeStyle = SportRules.Style(1, Sport.Soccer, 1 + day / 60);
            SportResult same = SportRules.Play(home, away, Sport.Soccer, day, 1 + day / 60, awayStyle, homeStyle, -1, -1, false);   // each plays the style the other plays against: nothing either way
            homeWin += same.HomeGoals > same.AwayGoals ? 1 : 0;
            draw += same.HomeGoals == same.AwayGoals ? 1 : 0;
            awayWin += same.HomeGoals < same.AwayGoals ? 1 : 0;
            SportPlan right = SportRules.CounterTo(awayStyle), wrongPlan = SportPlan.Control;
            foreach (SportPlan p in new[] { SportPlan.Attack, SportPlan.Control, SportPlan.Counter })
            {
                if (SportRules.Beats(awayStyle, p))
                {
                    wrongPlan = p;   // the plan the other side's style beats
                }
            }
            SportResult withRight = SportRules.Play(home, away, Sport.Soccer, day, 1 + day / 60, right, awayStyle, -1, -1, false);
            SportResult withWrong = SportRules.Play(home, away, Sport.Soccer, day, 1 + day / 60, wrongPlan, awayStyle, -1, -1, false);
            rightWin += withRight.HomeGoals > withRight.AwayGoals ? 1 : 0;
            wrongWin += withWrong.HomeGoals > withWrong.AwayGoals ? 1 : 0;
        }
        double hw = homeWin * 100.0 / n, dr = draw * 100.0 / n, aw = awayWin * 100.0 / n;
        Check(hw > 40.0 && hw < 56.0 && dr > 18.0 && dr < 30.0 && aw > 22.0 && aw < 38.0 && hw > aw,
            "schools sport: equal sides in soccer, home with no plan edge: " + hw.ToString("F0") + "% home wins, " + dr.ToString("F0") + "% draws, " + aw.ToString("F0") + "% away wins");
        Check((rightWin - wrongWin) * 100.0 / n >= 12.0, "schools sport: the right plan against the style wins at least 12 points more often than the wrong one: " + (rightWin * 100.0 / n).ToString("F0") + "% against " + (wrongWin * 100.0 / n).ToString("F0") + "%");
        // A basketball favourite ten points stronger at home, no plan edge.
        SchoolFile big = SchoolRules.Start(1), small = SchoolRules.Start(1);
        small.Id = 2;
        big.Skill = 80;
        small.Skill = 51;   // 35 of every hundred of skill is a point of strength: about ten points apart
        small.Reputation = big.Reputation;
        int gap = SportRules.Strength(big, Sport.Hoops) - SportRules.Strength(small, Sport.Hoops);
        int fav = 0, trials = 3000;
        for (int day = 1; day <= trials; day++)
        {
            SportPlan homeStyle = SportRules.Style(1, Sport.Hoops, 1 + day / 60), awayStyle = SportRules.Style(2, Sport.Hoops, 1 + day / 60);
            SportResult m = SportRules.Play(big, small, Sport.Hoops, day, 1 + day / 60, awayStyle, homeStyle, -1, -1, false);
            fav += m.HomeGoals > m.AwayGoals ? 1 : 0;
        }
        double favShare = fav * 100.0 / trials;
        Check(gap >= 9 && gap <= 11 && favShare >= 75.0 && favShare <= 85.0, "schools sport: a basketball side " + gap + " points stronger, at home, wins " + favShare.ToString("F0") + "% (75 to 85)");
        // Choose: the counter with the chance of the coach's skill.
        int counter = 0, total = 6000;
        for (int i = 0; i < total; i++)
        {
            counter += SportRules.Choose(70, SportPlan.Attack, SchoolRules.Hash(i, 3, 211)) == SportPlan.Counter ? 1 : 0;
        }
        bool control = SportRules.Choose(0, SportPlan.Attack, 5u) == SportPlan.Control && SportRules.Choose(100, SportPlan.Attack, 99u) == SportPlan.Counter && SportRules.Choose(100, SportPlan.Control, 7u) == SportPlan.Attack
                       && SportRules.Choose(100, SportPlan.Counter, 7u) == SportPlan.Control;
        Check(Math.Abs(counter * 100.0 / total - 70.0) < 3.0 && control, "schools sport: an owner who is not at the touchline picks the counter to the other's style with the chance of their teachers' skill: " + (counter * 100.0 / total).ToString("F1") + "%");
        // The touchline, the talk and a coach who came: more goals for the side.
        SchoolFile x = SchoolRules.Start(1), y = SchoolRules.Start(1);
        y.Id = 2;
        int with = 0, without = 0;
        for (int day = 1; day <= 2000; day++)
        {
            SportPlan ps = SportRules.Style(2, Sport.Soccer, 1);
            SportResult p1 = SportRules.Play(x, y, Sport.Soccer, day, 1, ps, SportRules.Style(1, Sport.Soccer, 1), -1, -1, true);
            SportResult p0 = SportRules.Play(x, y, Sport.Soccer, day, 1, ps, SportRules.Style(1, Sport.Soccer, 1), -1, -1, false);
            with += p1.HomeGoals - p1.AwayGoals;
            without += p0.HomeGoals - p0.AwayGoals;
        }
        Check(with > without, "schools sport: a coach at the touchline is worth goals over a coach who is not: " + with + " against " + without + " in 2000 matches");
    }

    // ---------------------------------------------------------------- what a result does

    private static void SportResultChecks()
    {
        var s = SportState();
        var win = new SportResult { Sport = Sport.Soccer, Day = 3, Home = 1, Away = 2, HomeGoals = 2, AwayGoals = 1 };
        SportResult done = SportRules.Apply(s, win);
        SportFile h = s.Files[1].Sport, a = s.Files[2].Sport;
        Check(h.Points[0] == 3 && a.Points[0] == 0 && h.Played[0] == 1 && a.Played[0] == 1 && h.Played[1] == 0 && h.Name == 54 && a.Name == 47 && done.HomeName == 4 && done.AwayName == -3,
            "schools sport: a win is three points and four on the sport's name, a defeat none and minus three, a game played for each");
        SportRules.Apply(s, new SportResult { Sport = Sport.Soccer, Day = 10, Home = 1, Away = 2, HomeGoals = 1, AwayGoals = 1 });
        Check(h.Points[0] == 4 && a.Points[0] == 1 && h.Name == 55 && a.Name == 48, "schools sport: a draw is a point each and one on each side's sport name");
        SportRules.Apply(s, new SportResult { Sport = Sport.Hoops, Day = 12, Home = 2, Away = 1, HomeGoals = 40, AwayGoals = 51 });
        Check(h.Points[1] == 3 && a.Points[1] == 0 && h.Played[1] == 1 && h.Points[0] == 4, "schools sport: the two sports keep their own tables");
        SportRules.UnpackLast(h.Last, out int day, out Sport sport, out int opp, out int gf, out int ga);
        Check(day == 12 && sport == Sport.Hoops && opp == 2 && gf == 51 && ga == 40, "schools sport: the last match is kept from the school's side: day, sport, the other school and the score");
        foreach (var t in new[] { (1, Sport.Soccer, 0, 0, 0), (100000, Sport.Hoops, 11, 999, 0), (17, Sport.Soccer, 5, 0, 999), (123456, Sport.Hoops, 7, 120, 119) })
        {
            long packed = SportRules.PackLast(t.Item1, t.Item2, t.Item3, t.Item4, t.Item5);
            bool ok = SportRules.UnpackLast(packed, out int d2, out Sport s2, out int o2, out int f2, out int g2);
            Check(ok && d2 == t.Item1 && s2 == t.Item2 && o2 == t.Item3 && f2 == t.Item4 && g2 == t.Item5, "schools sport: the last match packs and unpacks whole: day " + t.Item1 + ", " + t.Item2 + ", " + t.Item4 + " to " + t.Item5);
        }
        Check(!SportRules.UnpackLast(0, out _, out _, out _, out _, out _) && SportRules.LastDay(new SchoolState().Files[0]) == 0, "schools sport: no match is no match");
        var r = new SportResult { Sport = Sport.Hoops, HomeGoals = 71, AwayGoals = 64 };
        SportRules.Unpack(SportRules.Pack(r), out Sport ps, out int pg, out int ag);
        SportRules.Unpack(SportRules.Pack(new SportResult { Sport = Sport.Soccer, HomeGoals = 0, AwayGoals = 0 }), out Sport ps0, out int pg0, out int ag0);
        Check(ps == Sport.Hoops && pg == 71 && ag == 64 && ps0 == Sport.Soccer && pg0 == 0 && ag0 == 0, "schools sport: a result goes into the news and comes back whole");
        var edge = SportState();
        edge.Files[1].Sport.Name = 99;
        edge.Files[2].Sport.Name = 1;
        SportRules.Apply(edge, new SportResult { Sport = Sport.Soccer, Day = 3, Home = 1, Away = 2, HomeGoals = 3, AwayGoals = 0 });
        Check(edge.Files[1].Sport.Name == 100 && edge.Files[2].Sport.Name == 0, "schools sport: a sport's name stays between 0 and 100");
        var week = SportState();
        week.Files[3].Sport.Name = 60;
        week.Files[4].Sport.Name = 40;
        week.Files[5].Sport.Name = 50;
        SportRules.Apply(week, new SportResult { Sport = Sport.Soccer, Day = 3, Home = 6, Away = 7, HomeGoals = 1, AwayGoals = 0 });
        SportRules.Weekly(week, 7);
        Check(week.Files[3].Sport.Name == 59 && week.Files[4].Sport.Name == 41 && week.Files[5].Sport.Name == 50 && week.Files[6].Sport.Name == 54, "schools sport: a school with no match for a week drifts a point toward 50 a week, one that has played does not");
        SportRules.Weekly(week, 14);
        Check(week.Files[6].Sport.Name == 53, "schools sport: and drifts again once a week has passed since its last match");
    }

    // ---------------------------------------------------------------- the season, the day

    private static void SportSeasonChecks()
    {
        var s = SportState();
        var table = SportRules.Table(s, Sport.Soccer);
        Check(table.SequenceEqual(Enumerable.Range(0, 12)) && SportRules.CloseSeason(s, Sport.Soccer, 60, null) == -1 && s.Files.All(f => f.Sport.Titles[0] == 0) && s.News.Count == 0,
            "schools sport: with no match played nobody is crowned and nothing is in the news");
        SportRules.Apply(s, new SportResult { Sport = Sport.Soccer, Day = 3, Home = 5, Away = 6, HomeGoals = 2, AwayGoals = 0 });
        SportRules.Apply(s, new SportResult { Sport = Sport.Soccer, Day = 3, Home = 7, Away = 8, HomeGoals = 2, AwayGoals = 1 });
        s.Files[7].Sport.Name = 80;
        var crowned = new List<SportCrown>();
        int champion = SportRules.CloseSeason(s, Sport.Soccer, 61, crowned);
        Check(champion == 7 && s.Files[7].Sport.Titles[0] == 1 && s.Files[7].Sport.Name == 90 && s.Files[5].Sport.Titles[0] == 0 && crowned.Count == 1 && crowned[0].School == 7 && crowned[0].Points == 3
              && s.News.Count == 1 && s.News[0].Kind == SchoolRules.NewsCup && s.News[0].School == 7 && s.News[0].Other == 0 && s.News[0].Day == 62
              && s.Files.All(f => f.Sport.Points[0] == 0 && f.Sport.Played[0] == 0),
            "schools sport: the leader is crowned with a title and ten on its name, is in the next morning's news once, and the table starts again (ties go to the higher sport name)");
        Check(SportRules.CloseSeason(s, Sport.Soccer, 61, null) == -1 && s.Files[7].Sport.Titles[0] == 1, "schools sport: a season closed again, with nobody having played, crowns nobody");
        var lowId = SportState();
        SportRules.Apply(lowId, new SportResult { Sport = Sport.Soccer, Day = 3, Home = 9, Away = 10, HomeGoals = 1, AwayGoals = 1 });
        Check(SportRules.CloseSeason(lowId, Sport.Soccer, 61, null) == 9, "schools sport: a tie of points and name goes to the lower school");
        // A day's pass.
        var off = new SchoolState();
        string line = SchoolStore.Write(off);
        for (int day = 1; day <= 70; day++)
        {
            SportRules.Pass(off, day, 60, true, null, null);
        }
        Check(SchoolStore.Write(off) == line, "schools sport: with the option off a day's pass changes nothing, and the sport's saved figures stay as they were");
        var a = SportState();
        var b = SportState();
        var played = new List<SportResult>();
        int firstDay = 0;
        for (int day = 1; day <= 60; day++)
        {
            int before = played.Count;
            SportRules.Pass(a, day, 60, false, played, null);
            bool early = played.Count == before;
            SportRules.Pass(a, day, 60, true, played, null);
            SportRules.Pass(a, day, 60, true, played, null);
            firstDay += early ? 0 : 1;
        }
        Check(firstDay == 0 && played.Count == 17 * 6, "schools sport: before the match time nothing is played, after it each fixture is played once however often the pass runs: " + played.Count + " in a 60 day year");
        for (int day = 1; day <= 60; day++)
        {
            SportRules.Pass(b, day, 60, true, null, null);
        }
        a.FixDay = b.FixDay;
        a.FixMask = b.FixMask;
        Check(SchoolStore.Write(a) == SchoolStore.Write(b), "schools sport: the same days give the same year on any machine, however often the pass looks in");
        Check(a.Files.All(f => f.Sport.Played[0] == 9 && f.Sport.Played[1] == 8), "schools sport: each school plays nine matches in soccer and eight in basketball in a 60 day year, the player's alike: " + a.Files[0].Sport.Played[0] + ", " + a.Files[0].Sport.Played[1]);
        int sumPoints = a.Files.Sum(f => f.Sport.Points[0]);
        Check(sumPoints >= 9 * 6 * 2 && sumPoints <= 9 * 6 * 3, "schools sport: every match gives out two or three points: " + sumPoints);
        var late = SportState();
        SportRules.Pass(late, 3, 60, true, null, null);
        int playedFirst = late.Files.Sum(f => f.Sport.Played[0]);
        SportRules.Pass(late, 61, 60, false, null, null);
        Check(playedFirst == 12 && late.Season == 2 && late.Files.All(f => f.Sport.Played[0] == 0) && late.Files.Count(f => f.Sport.Titles[0] == 1) == 1 && late.News.Count(n => n.Kind == SchoolRules.NewsCup) == 1,
            "schools sport: a new year closes the old season once, crowns one champion in each sport that was played and begins the tables again");
        int titles = late.Files.Sum(f => f.Sport.Titles[0]);
        SportRules.Pass(late, 61, 60, true, null, null);
        SportRules.Pass(late, 62, 60, true, null, null);
        Check(late.Files.Sum(f => f.Sport.Titles[0]) == titles && late.Files.Sum(f => f.Sport.Titles[1]) == 0, "schools sport: the same season is never closed twice");
        var gone = SportState();
        SportRules.Pass(gone, 10, 60, true, null, null);
        int total = gone.Files.Sum(f => f.Sport.Played[0] + f.Sport.Played[1]);
        SportRules.Pass(gone, 3, 60, true, null, null);
        Check(gone.Files.Sum(f => f.Sport.Played[0] + f.Sport.Played[1]) == total, "schools sport: a day already gone by plays nothing");
        // The player's school plays as the others do, and is told of it in the news.
        var mine = SportState();
        mine.Files[2].Owner = SchoolOwner.Player;
        SportRules.Pass(mine, 3, 60, true, null, null);
        Check(mine.News.Count(n => n.Kind == SchoolRules.NewsMatch && (n.School == 2 || n.Other == 2)) == 1 && mine.News.Count(n => n.Kind == SchoolRules.NewsMatch) == 1 && mine.Files[2].Sport.Played[0] == 1,
            "schools sport: a match of the player's school goes in the news, one of the other schools' does not, and each plays");
        // A custom year: the pairings and the season by its length.
        foreach (int year in new[] { 30, 120 })
        {
            var y = SportState();
            for (int day = 1; day <= year * 2; day++)
            {
                SportRules.Pass(y, day, year, true, null, null);
            }
            Check(y.Season == 2 && y.Files.Sum(f => f.Sport.Titles[0]) == 1, "schools sport: a year of " + year + " days is a season of its own length");
        }
        // Timing.
        var timing = SportState();
        timing.Files[0].Owner = SchoolOwner.Player;
        var sw = Stopwatch.StartNew();
        for (int day = 1; day <= 365; day++)
        {
            SchoolRules.Day(timing, day, 60, false, 0);
            SportRules.Pass(timing, day, 60, true, null, null);
        }
        Check(sw.Elapsed.TotalMilliseconds < 250.0, "schools sport: a year of days' passes with the sport in under 250 ms: " + sw.Elapsed.TotalMilliseconds.ToString("F1") + " ms");
    }

    // ---------------------------------------------------------------- the sport's terms in the market

    private static void SportTermChecks()
    {
        SchoolFile f = SchoolRules.Start(1);
        f.Sport.Name = 90;
        f.Sport.Scholar = 10;
        f.Sport.Fund = 4;
        SchoolFile baseline = SchoolRules.Start(1);
        Check(SchoolRules.Pull(f) == SchoolRules.Pull(baseline) && SchoolRules.Income(f) == SchoolRules.Income(baseline) && SchoolRules.Costs(f) == SchoolRules.Costs(baseline)
              && SchoolRules.Intake(f) == SchoolRules.Intake(baseline) && SchoolRules.Teaching(f) == SchoolRules.Teaching(baseline),
            "schools sport: with the option off the sport's name, scholarships and funding change no pull, takings, cost or intake");
        f.Sport.On = true;
        baseline.Sport.On = true;
        Check(SchoolRules.Pull(f) > SchoolRules.Pull(baseline) * 1.2, "schools sport: a good side with scholarships draws more families: " + SchoolRules.Pull(f).ToString("F3") + " against " + SchoolRules.Pull(baseline).ToString("F3"));
        SchoolFile weak = SchoolRules.Start(1);
        weak.Sport.On = true;
        weak.Sport.Name = 10;
        Check(SchoolRules.Pull(weak) < SchoolRules.Pull(baseline), "schools sport: a losing side draws fewer");
        SchoolFile named = SchoolRules.Start(1);
        named.Sport.On = true;
        named.Sport.Name = 100;
        Check(Math.Abs(SchoolRules.Pull(named) / SchoolRules.Pull(baseline) - 1.1) < 0.001, "schools sport: the sport's name moves the pull by a tenth either way at most");
        Check(SchoolRules.Costs(f) - SchoolRules.Costs(SchoolRules.Start(1)) == SportRules.FundCost(f)
              && SportRules.FundCost(f) == 4L * f.Pupils * 1 && SportRules.FundDay == 1, "schools sport: funding costs a pupil a day for each level: " + SportRules.FundCost(f));
        long paying = SchoolRules.Income(f);
        Check(paying == (long)(f.Pupils - f.Pupils * (f.Scholar + 10) / 100) * f.Fee && paying < SchoolRules.Income(SchoolRules.Start(1)), "schools sport: sports scholars pay no fee");
        SchoolFile both = SchoolRules.Start(1);
        both.Sport.On = true;
        both.Scholar = 20;
        both.Sport.Scholar = 10;
        Check(SchoolRules.Income(both) == (long)(both.Pupils - both.Pupils * 30 / 100) * both.Fee, "schools sport: academic and sports scholarships add up");
        Check(SchoolRules.Intake(f) < SchoolRules.Intake(baseline) && SchoolRules.Intake(f) == SchoolRules.Intake(baseline) - 5, "schools sport: sports scholars are picked for talent, which costs five points of intake at ten per cent");
        SchoolFile council = SchoolRules.Start(5);
        council.Sport.On = true;
        council.Sport.Fund = 4;
        Check(SportRules.FundCost(council) == 0 && SchoolRules.Costs(council) == SchoolRules.Costs(SchoolRules.Start(5)), "schools sport: a free council school pays no funding of its own, it is in the council's grant");
        var s = SportState();
        SchoolRules.Sell(s, 6, SchoolOwner.Player, 0, 5);
        s.Files[6].Sport.Scholar = 10;
        SchoolRules.Sell(s, 6, 1, 0, 6);
        s.Files[7].Sport.Scholar = 10;
        SchoolRules.Convert(s, 7);
        Check(s.Files[7].Sport.Scholar == 0 && s.Files[7].Independent == 1 && s.Files[6].Independent == 1, "schools sport: a council school made independent starts with no sports scholarships");
        Check(SchoolRules.CanStep(f, SchoolLever.Fund, +1) == false && SchoolRules.CanStep(f, SchoolLever.Fund, -1) && SchoolRules.CanStep(f, SchoolLever.SportScholar, +1) == false
              && SchoolRules.CanStep(f, SchoolLever.SportScholar, -1) && SchoolRules.CanStep(weak, SchoolLever.Fund, +1),
            "schools sport: the funding and sports scholarship levers dim at their bounds");
        SchoolFile lever = SchoolRules.Start(1);
        bool steps = SportRules.StepFund(lever, +1) && SportRules.StepFund(lever, +1) && SportRules.StepFund(lever, +1) && !SportRules.StepFund(lever, +1) && lever.Sport.Fund == 4;
        steps &= SportRules.StepFund(lever, -1) && lever.Sport.Fund == 3;
        steps &= SportRules.StepScholar(lever, +1) && SportRules.StepScholar(lever, +1) && !SportRules.StepScholar(lever, +1) && lever.Sport.Scholar == 10 && SportRules.StepScholar(lever, -1) && lever.Sport.Scholar == 5;
        for (int i = 0; i < 6; i++)
        {
            SportRules.StepFund(lever, -1);
        }
        steps &= lever.Sport.Fund == 0 && !SportRules.StepFund(lever, -1);
        Check(steps, "schools sport: funding goes 0 to 4 a step and sports scholarships 0, 5, 10 per cent, each stopping at its bound");
    }

    // ---------------------------------------------------------------- the owners' week

    private static void SportPolicyChecks()
    {
        var s = SportState();
        SchoolFile t = s.Files[1];
        t.Cash = 100000000;
        t.Sport.Name = 50;
        SportRules.Policy(t);
        Check(t.Sport.Fund == 2, "schools sport: a trust school with money to spare and a sport name under 55 raises its funding");
        t.Sport.Name = 60;
        SportRules.Policy(t);
        Check(t.Sport.Fund == 2, "schools sport: a good sport name leaves its funding as it is");
        t.Cash = -5;
        SportRules.Policy(t);
        Check(t.Sport.Fund == 1, "schools sport: a school in the red lowers its funding");
        t.Pupils = t.Places / 2;
        t.Waiting = 0;
        t.Sport.Name = 55;
        int before = t.Sport.Scholar;
        SportRules.Policy(t);
        Check(before == 0 && t.Sport.Scholar == 5, "schools sport: a trust school with empty places and a sport name of 50 or more gives sports scholarships");
        t.Waiting = t.Places;
        SportRules.Policy(t);
        Check(t.Sport.Scholar == 0, "schools sport: a long waiting list takes the sports scholarships away again");
        t.Pupils = t.Places / 2;
        t.Waiting = 0;
        t.Sport.Name = 40;
        SportRules.Policy(t);
        Check(t.Sport.Scholar == 0, "schools sport: a weak sport name gives none");
        SchoolFile council = s.Files[5];
        council.Cash = 100000000;
        council.Pupils = 0;
        SportRules.Policy(council);
        Check(council.Sport.Fund == 1 && council.Sport.Scholar == 0, "schools sport: the council's schools keep their funding and give no sports scholarships");
        SchoolFile mine = s.Files[2];
        mine.Owner = SchoolOwner.Player;
        mine.Cash = 100000000;
        mine.Sport.Name = 10;
        SportRules.Policy(mine);
        Check(mine.Sport.Fund == 1 && mine.Sport.Scholar == 0, "schools sport: the player's own levers are theirs alone, no owner's week moves them");
        var off = new SchoolState();
        off.Files[1].Cash = 100000000;
        off.Files[1].Sport.Name = 10;
        SportRules.Policy(off.Files[1]);
        Check(off.Files[1].Sport.Fund == 1, "schools sport: with the option off the trusts' weeks leave the sport alone");
        var years = SportState();
        foreach (SchoolFile f in years.Files.Where(f => SchoolOwner.IsTrust(f.Owner)))
        {
            f.Cash = 50000000;
        }
        for (int day = 1; day <= 400; day++)
        {
            SchoolRules.Day(years, day, 60, false, 0);
            SportRules.Pass(years, day, 60, true, null, null);
        }
        Check(years.Files.All(f => f.Sport.Fund >= 0 && f.Sport.Fund <= SportRules.FundMost && f.Sport.Scholar >= 0 && f.Sport.Scholar <= SportRules.SportScholarMost && f.Sport.Name >= 0 && f.Sport.Name <= 100
                                    && f.Sport.Points[0] >= 0 && f.Sport.Titles[0] >= 0), "schools sport: after 400 days of the trusts' weeks every figure of every school is within its bounds");
        Check(years.Files.Sum(f => f.Sport.Titles[0]) >= 5 && years.Files.Sum(f => f.Sport.Titles[1]) >= 5, "schools sport: six finished seasons crown at least five champions in each sport: " + years.Files.Sum(f => f.Sport.Titles[0]) + " and " + years.Files.Sum(f => f.Sport.Titles[1]));
    }

    // ---------------------------------------------------------------- the line

    private static void SportStoreChecks()
    {
        var s = SportState();
        s.Files[0].Owner = SchoolOwner.Player;
        for (int day = 1; day <= 70; day++)
        {
            SchoolRules.Day(s, day, 60, false, 0);
            SportRules.Pass(s, day, 60, true, null, null);
        }
        s.Files[0].Sport.Fund = 3;
        s.Files[0].Sport.Scholar = 10;
        s.NetName = "Oak Trust";
        string line = SchoolStore.Write(s);
        SchoolState back = SchoolStore.Read(line, out int version);
        Check(back != null && version == SchoolStore.Version && SchoolStore.Write(back) == line && back.Files[0].Sport.Fund == 3 && back.Files[0].Sport.Scholar == 10
              && back.Files[0].Sport.Last == s.Files[0].Sport.Last && back.Season == s.Season && back.FixDay == s.FixDay && back.FixMask == s.FixMask && back.NetName == "Oak Trust"
              && back.Files.Select((f, i) => f.Sport.Titles[0] == s.Files[i].Sport.Titles[0] && f.Sport.Points[1] == s.Files[i].Sport.Points[1] && f.Sport.Name == s.Files[i].Sport.Name).All(x => x),
            "schools sport store: funding, sports scholarships, the sport's name, the season's tables, titles, the last match and the day's progress read back whole");
        string[] parts = line.Split('^');
        string old = string.Join("^", parts.Where(p => !p.StartsWith("p:")).Select(p => p.StartsWith("e:") ? "e:Oak Trust" : p));
        SchoolState was = SchoolStore.Read(old, out _);
        Check(was != null && was.NetName == "Oak Trust" && was.Season == 0 && was.FixDay == 0 && was.FixMask == 0
              && was.Files.All(f => f.Sport.Fund == SportRules.FundStart && f.Sport.Scholar == 0 && f.Sport.Name == SportRules.NameStart && f.Sport.Points[0] == 0 && f.Sport.Last == 0 && f.Sport.Titles[1] == 0),
            "schools sport store: a line without the sport's parts loads with the sport at its start and the first season beginning at the next fixture day");
        string damaged = line.Replace("^e:", ";1|9|7|999|-4|x|1|1|1|1|-5;99|1|1|1|1|1|1|1|1|1|1;abc^e:");
        SchoolState hurt = SchoolStore.Read(damaged, out _);
        Check(hurt != null && hurt.Files.All(f => f.Sport.Fund >= 0 && f.Sport.Fund <= 4 && f.Sport.Scholar >= 0 && f.Sport.Scholar <= 10 && f.Sport.Scholar % 5 == 0 && f.Sport.Name >= 0 && f.Sport.Name <= 100
                                                 && f.Sport.Points[0] >= 0 && f.Sport.Last >= 0 && f.Sport.Played[0] >= 0),
            "schools sport store: a damaged sport record is passed over or cut to its bounds");
        string later = line.Replace(parts.First(p => p.StartsWith("e:")), parts.First(p => p.StartsWith("e:")) + "|something later").Replace("^p:", "^z:new part^p:");
        SchoolState newer = SchoolStore.Read(later, out _);
        Check(newer != null && newer.NetName == "Oak Trust" && newer.Files[0].Sport.Fund == 3 && newer.FixDay == s.FixDay, "schools sport store: a later version's extra field and extra part are read as far as this one knows them");
        string cut = string.Join("^", parts.Select(p => p.StartsWith("e:") ? "e:Oak Trust|2" : p));
        SchoolState partial = SchoolStore.Read(cut, out _);
        Check(partial != null && partial.Season == 2 && partial.FixDay == 0 && partial.FixMask == 0, "schools sport store: a part with fewer fields reads what it has");
        var fresh = new SchoolState();
        string freshLine = SchoolStore.Write(fresh);
        Check(!freshLine.Contains("^e:") && freshLine.Contains("^p:") && SchoolStore.Write(SchoolStore.Read(freshLine, out _)) == freshLine, "schools sport store: a fresh state writes no extra part and reads back the same");
        string loaded = SchoolStore.Write(back);
        back.SportOn = true;
        Check(SchoolStore.Write(back) == loaded, "schools sport store: whether the option is on is never saved");
    }

    // ---------------------------------------------------------------- the sources

    private static void SportSourceChecks()
    {
        string rules = ModSource(@"Schools\SportRules.cs"), director = ModSource(@"Schools\SchoolsDirector.Sport.cs"), page = ModSource(@"Schools\SchoolsPage.cs");
        string kit = ModSource(@"Ui\Work\CampusLive.Schools.cs"), guide = ModSource(@"Schools\SchoolsGuide.cs"), settings = ModSource(@"Core\Settings.cs"), main = ModSource(@"Schools\SchoolsDirector.cs");
        string state = ModSource(@"Schools\SchoolState.cs"), text = ModSource(@"Schools\SchoolsText.cs");
        Check(rules.Length > 0 && director.Length > 0 && !Regex.IsMatch(rules, @"\bUnityEngine\b|\bRandom\.|\bnew Random\b|DateTime|TickCount|\bTime\.|GetHashCode|Settings\.|SchoolsGame"),
            "schools sport sources: the sport's rules are game-free, read no option and leave chance and time to their callers");
        Check(!Regex.IsMatch(rules, @"using System\.Linq|\.Where\(|\.Select\(|\.OrderBy\(|\.ToList\(\)|\.ToArray\(\)") && !Regex.IsMatch(rules, @"\bTODO\b|\bFIXME\b|NotImplementedException"), "schools sport sources: no LINQ and no stub in the sport's rules");
        string play = rules.Substring(rules.IndexOf("public static SportResult PlayAuto", StringComparison.Ordinal));
        play = play.Substring(0, play.IndexOf("// ----", StringComparison.Ordinal));
        Check(!play.Contains("Owner") && !rules.Substring(rules.IndexOf("public static SportResult Play(", StringComparison.Ordinal), 1500).Contains("Owner"),
            "schools sport sources: a match is played by one model whoever owns the schools, the player's included");
        Check(director.Contains("SportRules.Pass(_state") && director.Contains("SchoolsGame.Minute >= SportRules.FullTime") && main.Contains("SportClock();") && main.Contains("SyncSport();"),
            "schools sport sources: the director goes through the sport's day once a second, from the match time on, and sets the option into the state first");
        Check(director.Contains("SportRules.StepFund(f, way)") && director.Contains("SportRules.StepScholar(f, way)") && ModSource(@"Schools\SchoolRules.cs").Contains("SportRules.Policy(f);")
              && director.Contains("Settings.SchoolSport"), "schools sport sources: the player's funding and sports scholarship buttons call the same steps the trusts' weeks do, and the option guards them");
        Check(page.Contains("SchoolsDirector.SportFund(id, +1)") && page.Contains("SchoolsDirector.SportScholar(id, +1)") && kit.Contains("SchoolsDirector.SportFund(id") && kit.Contains("SchoolsDirector.SportScholar(id")
              && page.Contains("SportRules.Table(s, sport)") && kit.Contains("SportRules.Table(s, sport)") && page.Contains("SchoolsDirector.SportOn") && kit.Contains("SchoolsDirector.SportOn"),
            "schools sport sources: both interfaces show the sport, its two tables and its two levers, only while the option is on");
        Check(kit.Contains("LeagueBand(t, s, Sport.Soccer, SchoolsText.SecLeagueSoccer)") && kit.Contains("LeagueBand(t, s, Sport.Hoops, SchoolsText.SecLeagueHoops)") && kit.Contains("t.Below.Add(band)"),
            "schools sport sources: the RLO interface's Schools tab shows both league tables under its list, as the old page's overview does (the Guide sends the player there)");
        Check(settings.Contains("SchoolSportId = \"schools_sport\"") && settings.Contains("SchoolSport = Bool(modId, SchoolSportId, SchoolSport)") && settings.Contains("public static bool SchoolSport = true;")
              && guide.Contains("new ToggleOption(Settings.SchoolSportId, \"reallife_schools_sport_enabled\", true") && guide.Contains(".Owns(Settings.SchoolsId, Settings.SchoolSportId)"),
            "schools sport sources: the option is declared, read, on by default and in the schools' feature");
        foreach (string line in new[] { "fixtures", "season" })
        {
            Check(director.Contains("\"Schools check (" + line + ")") && guide.Contains("\"Schools check (" + line + ")\""), "schools sport sources: the test '" + line + "' writes its line and is in Options > Tests");
        }
        Check(state.Contains("public bool SportOn") && state.Contains("public readonly SportFile Sport") && director.Contains("_state.SportOn = on;"), "schools sport sources: the option reaches the rules through the state, not a global");
        Check(text.Contains("MatchWin") && text.Contains("MatchDraw") && text.Contains("MatchLoss") && Regex.Matches(text, "reallife_schools_notice_match_(win|draw|loss)_[0-3]").Count == 12,
            "schools sport sources: a result has four wordings for a win, a draw and a defeat");
        Check(ModSource(@"Schools\SchoolsDirector.Paper.cs").Contains("case SchoolRules.NewsCup:") && ModSource(@"Schools\SchoolsDirector.Paper.cs").Contains("case SchoolRules.NewsMatch:"),
            "schools sport sources: a champion and a match of the player's are in the City Ledger");
        Check(!Regex.IsMatch(director + page, @"void (Update|LateUpdate|FixedUpdate|OnGUI)\("), "schools sport sources: the sport's director part and page have no frame method of their own");
    }
}
