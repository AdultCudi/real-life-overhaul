using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Schools;
using SportPlan = RealLifeOverhaul.Schools.Plan;   // the checker has a Plan method of its own

// The player's matches at the field and the court (Scripts/Schools, stage 3 of the campus work): the two spots on the campus's ground, on the paths and clear of every piece, the people
// a match brings, the fixtures that wait for the player (two at most, never two of their own schools against each other), the held match the day's pass leaves alone, the match as the
// player plays it (their plan, their talk and the touchline's three points change the result, the half-time score does not depend on the talk), what a result entered does, the plan
// kept in the save, the court's public question, and the sources (the panel and the sitting in SchoolsGame alone, nothing per frame, every path puts them away).
internal static partial class Program
{
    private static void SchoolFixtureChecks()
    {
        FixtureGroundChecks();
        FixtureWaitingChecks();
        FixtureMatchChecks();
        FixtureMomentChecks();
        FixtureStoreChecks();
        FixtureSourceChecks();
    }

    // A state with the sport counting and the schools of these ids the player's.
    private static SchoolState FixtureState(params int[] mine)
    {
        SchoolState s = SportState();
        foreach (int id in mine)
        {
            s.Files[id].Owner = SchoolOwner.Player;
        }
        return s;
    }

    // A fixture day of a 60 day year for each sport (the game's day 1 is a Monday): the first Wednesday and the first Friday.
    private const int SoccerDay = 3, HoopsDay = 5;

    // ---------------------------------------------------------------- the spots on the ground

    private static void FixtureGroundChecks()
    {
        SchoolGrounds.Touchline(out float tx, out float tz, out float tyaw);
        SchoolGrounds.CourtSide(out float cx, out float cz, out float cyaw);
        var pieces = new List<CampusPiece>();
        var runs = new List<CampusFence>();
        SchoolGrounds.Pieces(pieces, runs);
        CampusPiece pitch = pieces.First(p => p.Kind == CampusPieceKind.Pitch);
        float southLine = pitch.Z - SchoolGrounds.PitchDepth * 0.5f;
        Check(SchoolGrounds.On(tx, tz) && SchoolGrounds.On(cx, cz) && Math.Abs(tx - pitch.X) < 0.01f && Math.Abs(southLine - tz - SchoolGrounds.TouchlineOut) < 0.01f && Math.Abs(tyaw) < 0.01f,
            "schools touchline: the soccer spot is in the middle of the pitch's south line, 1.0 m outside it, facing the pitch");
        Check(SchoolGrounds.TouchlineOut > 0.9f && SchoolGrounds.TouchlineOut < 1.1f && SchoolGrounds.CourtSideOut > 0.7f && SchoolGrounds.CourtSideOut < 1.0f,
            "schools touchline: the spots stand 1.0 m (the pitch) and 0.8 to 1.0 m (the court) outside their lines");
        SchoolGrounds.Ground(out _, out float z0, out _, out _);
        SchoolGrounds.Courtyard(out float courtX, out _);
        float northBaseline = z0 + SchoolGrounds.CourtFrom + SchoolGrounds.CourtLength;
        Check(Math.Abs(cx - courtX) < 0.01f && Math.Abs(cz - northBaseline - SchoolGrounds.CourtSideOut) < 0.01f && Math.Abs(cyaw - 180f) < 0.01f && Math.Abs(cx - courtX) < SchoolGrounds.CourtGap * 0.5f,
            "schools touchline: the court's spot is before the opening in the middle of its north baseline, facing the court");
        Check(!SchoolGrounds.OnCourt(cx, cz + 5f) && SchoolGrounds.OnCourt(courtX, northBaseline - 3f) && !SchoolGrounds.OnCourt(tx, tz),
            "schools touchline: the court's ground is the court and its fence, not the plaza or the field");
        var paths = new List<CampusBox>();
        SchoolGrounds.Paths(paths);
        Check(paths.Any(b => Inside(tx, tz, b, 0.001f)) && paths.Any(b => Inside(cx, cz, b, 0.001f)), "schools touchline: both spots are on a paved path, the field's and the plaza's");
        var bodies = new List<CampusBox>();
        SchoolGrounds.Buildings(bodies);
        bool clear = bodies.All(b => !Inside(tx, tz, b, 0.5f) && !Inside(cx, cz, b, 0.5f));
        foreach (CampusPiece p in pieces)
        {
            SchoolGrounds.RoomOf(p.Kind, out float across, out float deep, out _);
            if (across <= 0f || p.Kind == CampusPieceKind.Pitch || p.Kind == CampusPieceKind.Court)
            {
                continue;
            }
            float reach = Math.Max(across, deep) * 0.5f + 0.3f;
            clear &= (p.X - tx) * (p.X - tx) + (p.Z - tz) * (p.Z - tz) > reach * reach && (p.X - cx) * (p.X - cx) + (p.Z - cz) * (p.Z - cz) > reach * reach;
        }
        Check(clear && !Fenced(runs, tx, tz) && !Fenced(runs, cx, cz), "schools touchline: both spots are clear of every building, piece and run of fence");
        var routes = new List<SchoolGrounds.CampusRoute>();
        SchoolGrounds.TouchRoutes(routes);
        Check(routes.Count == 2 && Math.Abs(routes[0].ToX - tx) < 0.01f && Math.Abs(routes[0].ToZ - tz) < 0.01f && Math.Abs(routes[1].ToX - cx) < 0.01f && Math.Abs(routes[1].ToZ - cz) < 0.01f
              && routes.All(r => !SchoolGrounds.On(r.FromX, r.FromZ)), "schools touchline: two routes lead from a gate's pavement to the two spots");
        var squares = new List<CampusCrowd>();
        SchoolGrounds.Crowds(squares);
        CampusCrowd line = squares.First(s => s.Name == "the touchline"), side = squares.First(s => s.Name == "the court side");
        Check(line.When == CrowdWhen.Soccer && side.When == CrowdWhen.Hoops && line.Inside && side.Inside && Math.Abs(line.X - tx) < 0.01f && Math.Abs(line.Z - tz) < 3f && Math.Abs(side.X - cx) < 0.01f
              && Math.Abs(side.Z - cz) < 4f && squares.Count == SchoolGrounds.CrowdCount && SchoolGrounds.CrowdCount == 11,
            "schools touchline: two squares for a match's people, the soccer one along the pitch's south line and the basketball one in the plaza at the court's open end");
        Check(squares.Where(s => s.Name != "the touchline" && s.Name != "the court side").All(s => (s.When & (CrowdWhen.Soccer | CrowdWhen.Hoops)) == 0)
              && (int)CrowdWhen.Soccer == 32 && (int)CrowdWhen.Hoops == 64, "schools touchline: only those two squares take a match's flags, which are 32 and 64");
        Check(!Inside(tx, tz, new CampusBox(line.X - line.Width * 0.5f, line.Z - line.Depth * 0.5f, line.X + line.Width * 0.5f, line.Z + line.Depth * 0.5f), 0f)
              && !Inside(cx, cz, new CampusBox(side.X - side.Width * 0.5f, side.Z - side.Depth * 0.5f, side.X + side.Width * 0.5f, side.Z + side.Depth * 0.5f), 0f),
            "schools touchline: the people's squares do not stand on the player's spots");
    }

    // ---------------------------------------------------------------- the fixtures that wait for the player

    private static void FixtureWaitingChecks()
    {
        var list = new List<SportAttend>();
        // One school of the player's: one match a day, their school at home, a match not yet played, only once the sport's pass has reached the day.
        SchoolState s = FixtureState(2);
        Check(SportRules.Waiting(s, SoccerDay, 60, list) == 0, "schools fixtures: nothing waits before the sport's pass has reached the day");
        SportRules.Pass(s, SoccerDay, 60, false, null, null);
        int n = SportRules.Waiting(s, SoccerDay, 60, list);
        int slot = n > 0 ? list[0].Slot : 0;
        SportRules.Fixture(s, Sport.Soccer, SoccerDay, 60, slot, out int home, out int away);
        Check(n == 1 && list[0].Home == 2 && list[0].Away != 2 && list[0].Sport == Sport.Soccer && list[0].Day == SoccerDay && home == 2 && away == list[0].Away,
            "schools fixtures: a school of the player's with a match on Wednesday waits for them as the home side");
        Check(SportRules.Waiting(s, 2, 60, list) == 0 && SportRules.Waiting(s, 4, 60, list) == 0, "schools fixtures: nothing waits on a day that is not the one the pass has reached");
        SchoolState f = FixtureState(2);
        SportRules.Pass(f, HoopsDay, 60, false, null, null);
        Check(SportRules.Waiting(f, HoopsDay, 60, list) == 1 && list[0].Sport == Sport.Hoops, "schools fixtures: on Friday the basketball match waits");
        SportRules.Pass(f, HoopsDay + 1, 60, false, null, null);
        Check(SportRules.Waiting(f, HoopsDay + 1, 60, list) == 0, "schools fixtures: nothing waits on a day that is not a fixture day");
        // Once played it no longer waits.
        SportRules.Waiting(s, SoccerDay, 60, list);
        SportAttend a = list[0];
        SportRules.Enter(s, SportRules.PlayAuto(s.Files[a.Home], s.Files[a.Away], a.Sport, a.Day, 1), a.Slot);
        Check(SportRules.Waiting(s, SoccerDay, 60, list) == 0, "schools fixtures: a match entered no longer waits");
        // Two of their schools against each other are played by the rules; several wait two at most, the lowest ids first.
        SchoolState all = FixtureState(Enumerable.Range(0, 12).ToArray());
        SportRules.Pass(all, SoccerDay, 60, false, null, null);
        Check(SportRules.Waiting(all, SoccerDay, 60, list) == 0, "schools fixtures: with every school the player's nothing waits: their own schools meeting are played by the rules");
        SchoolState five = FixtureState(0, 3, 5, 8, 11);
        bool most = true, ordered = true, mine = true, two = false;
        for (int round = 0; round < SportRules.Rounds; round++)
        {
            int day = round * 7 + 3;
            SportRules.Pass(five, day, 100000, false, null, null);
            int count = SportRules.Waiting(five, day, 100000, list);
            most &= count <= 2;
            two |= count == 2;
            for (int i = 0; i < list.Count; i++)
            {
                mine &= five.Files[list[i].Home].Owner == SchoolOwner.Player && five.Files[list[i].Away].Owner != SchoolOwner.Player;
                ordered &= i == 0 || list[i - 1].Home < list[i].Home;
            }
        }
        Check(most && ordered && mine, "schools fixtures: at most two matches a day wait, the player's school of the lowest id first, never one against another school of theirs");
        Check(two, "schools fixtures: with several schools of the player's two matches wait in some round");
        // The option off, no school of the player's: nothing waits.
        var off = new SchoolState();
        off.Files[2].Owner = SchoolOwner.Player;
        SportRules.Pass(off, SoccerDay, 60, false, null, null);
        SchoolState nobody = FixtureState();
        SportRules.Pass(nobody, SoccerDay, 60, false, null, null);
        Check(SportRules.Waiting(off, SoccerDay, 60, list) == 0 && SportRules.Waiting(nobody, SoccerDay, 60, list) == 0, "schools fixtures: with the option off, or with no school of the player's, nothing waits");
        // The kick-off's window.
        SchoolState w = FixtureState(2);
        SportRules.Pass(w, SoccerDay, 60, false, null, null);
        SportRules.Waiting(w, SoccerDay, 60, list);
        SportAttend k = list[0];
        Check(!SportRules.KickOffOpen(w, k, 15 * 60 + 29) && SportRules.KickOffOpen(w, k, 15 * 60 + 30) && SportRules.KickOffOpen(w, k, 16 * 60 + 59) && !SportRules.KickOffOpen(w, k, 17 * 60),
            "schools fixtures: the kick-off is open from 15:30 to 17:00");
        // The match test makes today a fixture day with the window open, and is never saved.
        SchoolState t = FixtureState(2);
        SportRules.Pass(t, 4, 60, false, null, null);
        string before = SchoolStore.Write(t);
        t.TestDay = 4;
        t.TestSport = (int)Sport.Hoops;
        Check(SportRules.Waiting(t, 4, 60, list) == 1 && SportRules.KickOffOpen(t, list[0], 3 * 60) && SchoolStore.Write(t) == before && SportRules.Playing(t, 4, 3 * 60, 60, 0, Sport.Hoops),
            "schools fixtures: the match test makes today a fixture day with the kick-off open, and what it sets is never saved");
        // Timing.
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < 2000; i++)
        {
            SportRules.Pass(five, 3 + (i % 8) * 7, 100000, false, null, null);
            SportRules.Waiting(five, 3 + (i % 8) * 7, 100000, list);
            SportRules.Moments(five, 3 + (i % 8) * 7, 16 * 60, 100000, 0);
        }
        Check(sw.Elapsed.TotalMilliseconds < 250.0, "schools fixtures: two thousand looks at the day's fixtures in under 250 ms: " + sw.Elapsed.TotalMilliseconds.ToString("F1") + " ms");
    }

    // ---------------------------------------------------------------- the match as the player plays it

    private static void FixtureMatchChecks()
    {
        SchoolState s = FixtureState(0);
        var a = new SportAttend { Sport = Sport.Soccer, Day = SoccerDay, Slot = 0, Home = 0, Away = 1 };
        SportResult x = SportRules.Attended(s, a, 1, SportPlan.Control, (int)Talk.Hold), y = SportRules.Attended(s, a, 1, SportPlan.Control, (int)Talk.Hold);
        Check(x.HomeGoals == y.HomeGoals && x.AwayGoals == y.AwayGoals && x.HomeFirst == y.HomeFirst && x.Home == 0 && x.Away == 1 && x.HomePlan == SportPlan.Control && x.HomeTalk == Talk.Hold,
            "schools match: the player's match is the same on every machine, their school the home side with their plan and their talk");
        // The first half does not depend on the talk: the score at half time is read before it is given.
        bool half = true;
        for (int day = 3; day < 400; day += 7)
        {
            var d = new SportAttend { Sport = Sport.Soccer, Day = day, Slot = 0, Home = 0, Away = 1 };
            SportResult none = SportRules.Attended(s, d, 1, SportPlan.Attack, -1);
            for (int talk = 0; talk < 3; talk++)
            {
                SportResult r = SportRules.Attended(s, d, 1, SportPlan.Attack, talk);
                half &= r.HomeFirst == none.HomeFirst && r.AwayFirst == none.AwayFirst && r.HomeGoals >= r.HomeFirst && r.AwayGoals >= r.AwayFirst;
            }
        }
        Check(half, "schools match: the score at half time is the same whatever talk is then given, and the final score never falls below it");
        // The player's choices decide: the right plan against the wrong one, and the touchline against none.
        SchoolFile home = s.Files[0], away = s.Files[1];
        SportPlan style = SportRules.Style(1, Sport.Soccer, 1);
        SportPlan right = SportRules.CounterTo(style), wrong = SportRules.CounterTo(right);
        Check(SportRules.Beats(right, style) && SportRules.Beats(style, wrong) && wrong != style && wrong != right, "schools match: the right plan beats the style and the wrong plan is the one the style beats");
        int rightWins = 0, wrongWins = 0, attendedWins = 0, absentWins = 0, days = 1500;
        for (int i = 0; i < days; i++)
        {
            int day = 3 + i * 7;
            var d = new SportAttend { Sport = Sport.Soccer, Day = day, Slot = 0, Home = 0, Away = 1 };
            SportResult r = SportRules.Attended(s, d, 1, right, -1), w = SportRules.Attended(s, d, 1, wrong, -1);
            rightWins += r.HomeGoals > r.AwayGoals ? 1 : 0;
            wrongWins += w.HomeGoals > w.AwayGoals ? 1 : 0;
            SportResult onTouchline = SportRules.Attended(s, d, 1, style, -1);   // a plan that is neither beaten nor beating: only the touchline moves the edge
            SportResult absent = SportRules.Play(home, away, Sport.Soccer, day, 1, style, SportRules.AutoPlan(away, home, Sport.Soccer, day, 1), -1, -1, false);
            attendedWins += onTouchline.HomeGoals > onTouchline.AwayGoals ? 1 : 0;
            absentWins += absent.HomeGoals > absent.AwayGoals ? 1 : 0;
        }
        Check((rightWins - wrongWins) * 100 >= 12 * days, "schools match: the player's plan decides: the right one wins " + rightWins * 100 / days + " per cent of the fixtures and the wrong one " + wrongWins * 100 / days);
        Check(attendedWins > absentWins && (attendedWins - absentWins) * 100 >= 2 * days, "schools match: the touchline's three points are felt: " + attendedWins * 100 / days + " per cent won there, " + absentWins * 100 / days + " without");
        // The talk changes the second half: behind, pushing on scores more for the home side than holding the shape, over many matches.
        int pushGoals = 0, holdGoals = 0, differ = 0;
        for (int i = 0; i < 1500; i++)
        {
            var d = new SportAttend { Sport = Sport.Soccer, Day = 3 + i * 7, Slot = 0, Home = 0, Away = 1 };
            SportResult first = SportRules.Attended(s, d, 1, SportPlan.Control, -1);
            if (first.HomeFirst >= first.AwayFirst)
            {
                continue;
            }
            SportResult push = SportRules.Attended(s, d, 1, SportPlan.Control, (int)Talk.Push), hold = SportRules.Attended(s, d, 1, SportPlan.Control, (int)Talk.Hold);
            pushGoals += push.HomeGoals - push.HomeFirst;
            holdGoals += hold.HomeGoals - hold.HomeFirst;
            differ += push.HomeGoals != hold.HomeGoals ? 1 : 0;
        }
        Check(pushGoals > holdGoals && differ > 20, "schools match: a side that is behind scores more in the second half pushing on than holding the shape: " + pushGoals + " goals against " + holdGoals);
        // A basketball match has a winner.
        bool winner = true;
        for (int i = 0; i < 200; i++)
        {
            var d = new SportAttend { Sport = Sport.Hoops, Day = 5 + i * 7, Slot = 1, Home = 0, Away = 3 };
            SportResult r = SportRules.Attended(s, d, 1, SportPlan.Control, i % 3);
            winner &= r.HomeGoals != r.AwayGoals;
        }
        Check(winner, "schools match: a basketball match the player plays is never a draw");
        // The day's pass leaves a held match alone; entered, it is in the league and the news once.
        SchoolState e = FixtureState(2);
        var list = new List<SportAttend>();
        SportRules.Pass(e, SoccerDay, 60, false, null, null);
        SportRules.Waiting(e, SoccerDay, 60, list);
        SportAttend m = list[0];
        int bit = SportRules.Bit(m.Sport, m.Slot);
        var played = new List<SportResult>();
        SportRules.Pass(e, SoccerDay, 60, true, played, null, bit);
        Check(played.Count == SportRules.Slots - 1 && (e.FixMask & bit) == 0 && e.Files[2].Sport.Played[0] == 0 && SportRules.Waiting(e, SoccerDay, 60, list) == 1,
            "schools match: at full time the day's pass plays every match but the one the player is at, which still waits for them");
        SportResult entered = SportRules.Enter(e, SportRules.Attended(e, m, 1, SportPlan.Control, (int)Talk.Hold), m.Slot);
        int playedBefore = e.Files.Sum(fl => fl.Sport.Played[0]);
        SportRules.Pass(e, SoccerDay, 60, true, played, null);
        Check((e.FixMask & bit) != 0 && entered.Slot == m.Slot && e.Files[2].Sport.Played[0] == 1 && e.Files.Sum(fl => fl.Sport.Played[0]) == playedBefore && e.News.Count(n => n.Kind == SchoolRules.NewsMatch) == 1,
            "schools match: the player's match is entered once in the league and the news, and no later pass plays it again");
        int points = e.Files[m.Home].Sport.Points[0] + e.Files[m.Away].Sport.Points[0];
        Check(points == 2 || points == 3, "schools match: it gave out two or three points like any match: " + points);
        // Given up: a held match let go is played by the rules by a later pass.
        SchoolState g = FixtureState(2);
        SportRules.Pass(g, SoccerDay, 60, false, null, null);
        SportRules.Waiting(g, SoccerDay, 60, list);
        SportRules.Pass(g, SoccerDay, 60, true, null, null, SportRules.Bit(list[0].Sport, list[0].Slot));
        SportRules.Pass(g, SoccerDay, 60, true, null, null);
        Check(g.Files[2].Sport.Played[0] == 1 && SportRules.Waiting(g, SoccerDay, 60, list) == 0, "schools match: a match the player lets go is played by the rules by the next pass, once");
        // The player's choices are inputs of the one model: nothing in the attended match asks who owns a school.
        string rules = ModSource(@"Schools\SportRules.cs");
        int from = rules.IndexOf("public static SportResult Attended", StringComparison.Ordinal), to = rules.IndexOf("public static CrowdWhen Moments", StringComparison.Ordinal);
        Check(from > 0 && to > from && !rules.Substring(from, to - from).Contains("Owner"), "schools match: the attended match is the one model, the player's choices only its inputs");
    }

    // ---------------------------------------------------------------- the people and the court's question

    private static void FixtureMomentChecks()
    {
        var list = new List<SportAttend>();
        SchoolState s = FixtureState(2);
        SportRules.Pass(s, SoccerDay, 60, false, null, null);
        SportRules.Waiting(s, SoccerDay, 60, list);
        int bit = SportRules.Bit(list[0].Sport, list[0].Slot);
        Check(SportRules.Moments(s, SoccerDay, 14 * 60 + 59, 60, 0) == CrowdWhen.None && SportRules.Moments(s, SoccerDay, 15 * 60, 60, 0) == CrowdWhen.Soccer
              && SportRules.Moments(s, SoccerDay, 16 * 60 + 59, 60, 0) == CrowdWhen.Soccer && SportRules.Moments(s, SoccerDay, 17 * 60, 60, 0) == CrowdWhen.None,
            "schools people: the match's people gather from 15:00 until full time on a soccer day");
        Check(SportRules.Moments(s, SoccerDay, 17 * 60 + 30, 60, bit) == CrowdWhen.Soccer && SportRules.Moments(s, SoccerDay, 19 * 60, 60, bit) == CrowdWhen.None
              && SportRules.Moments(s, SoccerDay, 3 * 60, 60, 0) == CrowdWhen.None, "schools people: they stay while the player's match is on, up to the half-time limit, and are not there at night");
        Check(SportRules.Moments(s, SoccerDay + 1, 16 * 60, 60, 0) == CrowdWhen.None && SportRules.Moments(s, SoccerDay - 1, 16 * 60, 60, 0) == CrowdWhen.None, "schools people: none on a day with no match");
        SchoolState h = FixtureState(2);
        SportRules.Pass(h, HoopsDay, 60, false, null, null);
        Check(SportRules.Moments(h, HoopsDay, 16 * 60, 60, 0) == CrowdWhen.Hoops, "schools people: basketball's people stand at the court's side on a Friday");
        SportRules.Enter(s, SportRules.PlayAuto(s.Files[list[0].Home], s.Files[list[0].Away], list[0].Sport, list[0].Day, 1), list[0].Slot);
        Check(SportRules.Moments(s, SoccerDay, 16 * 60, 60, 0) == CrowdWhen.None, "schools people: once the player's match is played nobody is left waiting for it");
        SchoolState nobody = FixtureState();
        SportRules.Pass(nobody, SoccerDay, 60, false, null, null);
        var off = new SchoolState();
        off.Files[2].Owner = SchoolOwner.Player;
        SportRules.Pass(off, SoccerDay, 60, false, null, null);
        Check(SportRules.Moments(nobody, SoccerDay, 16 * 60, 60, 0) == CrowdWhen.None && SportRules.Moments(off, SoccerDay, 16 * 60, 60, 0) == CrowdWhen.None
              && !SportRules.Playing(off, SoccerDay, 16 * 60, 60, 0, Sport.Soccer), "schools people: none without a school of the player's, and none with the option off");
        // The court's public question: basketball only, from the kick-off to full time, held on while the player is at it.
        SportRules.Waiting(h, HoopsDay, 60, list);
        int hbit = SportRules.Bit(Sport.Hoops, list[0].Slot);
        Check(!SportRules.Playing(h, HoopsDay, 15 * 60 + 29, 60, 0, Sport.Hoops) && SportRules.Playing(h, HoopsDay, 15 * 60 + 30, 60, 0, Sport.Hoops)
              && SportRules.Playing(h, HoopsDay, 16 * 60 + 59, 60, 0, Sport.Hoops) && !SportRules.Playing(h, HoopsDay, 17 * 60, 60, 0, Sport.Hoops)
              && SportRules.Playing(h, HoopsDay, 17 * 60 + 20, 60, hbit, Sport.Hoops) && !SportRules.Playing(h, HoopsDay, 19 * 60, 60, hbit, Sport.Hoops)
              && !SportRules.Playing(h, HoopsDay, 16 * 60, 60, 0, Sport.Soccer), "schools court: a match is being played from 15:30 to 17:00 on a Friday, longer while the player is at it, and only basketball counts");
        SportRules.Pass(h, HoopsDay, 60, true, null, null);
        Check(!SportRules.Playing(h, HoopsDay, 16 * 60 + 30, 60, 0, Sport.Hoops), "schools court: a match played by the rules is no longer being played");
        string director = ModSource(@"Schools\SchoolsDirector.Fixture.cs");
        Check(Regex.IsMatch(director, @"public static bool FixtureAtCourt\(float x, float z\)") && director.Contains("SchoolGrounds.OnCourt(x, z)") && director.Contains("Sport.Hoops")
              && director.Contains("!Running || !_state.SportOn || SchoolsGame.InSession"), "schools court: the director answers FixtureAtCourt(x, z) for another feature, false with the option off, in a session and off the court");
    }

    // ---------------------------------------------------------------- the save

    private static void FixtureStoreChecks()
    {
        SchoolState s = FixtureState(2);
        SportRules.Pass(s, SoccerDay, 60, false, null, null);
        Check(SportRules.PlanOf(s, Sport.Soccer) == SportPlan.Control && SportRules.PlanOf(s, Sport.Hoops) == SportPlan.Control, "schools plan: before a plan is chosen the player's plan is control");
        Check(SportRules.CyclePlan(s, Sport.Soccer) == SportPlan.Counter && SportRules.CyclePlan(s, Sport.Soccer) == SportPlan.Attack && SportRules.CyclePlan(s, Sport.Soccer) == SportPlan.Control
              && SportRules.PlanOf(s, Sport.Hoops) == SportPlan.Control, "schools plan: change plan turns through counter, attack and control and keeps each sport's own");
        SportRules.CyclePlan(s, Sport.Hoops);
        SportRules.CyclePlan(s, Sport.Hoops);
        string line = SchoolStore.Write(s);
        SchoolState back = SchoolStore.Read(line, out _);
        Check(back != null && SchoolStore.Write(back) == line && back.Tactic[0] == (int)SportPlan.Control && back.Tactic[1] == (int)SportPlan.Attack && SportRules.PlanOf(back, Sport.Hoops) == SportPlan.Attack,
            "schools plan: the plan chosen for each sport is saved and read back");
        string[] parts = line.Split('^');
        string old = string.Join("^", parts.Select(p => p.StartsWith("e:") ? string.Join("|", p.Split('|').Take(4)) : p));
        SchoolState was = SchoolStore.Read(old, out _);
        Check(was != null && was.Tactic[0] == -1 && was.Tactic[1] == -1 && was.FixDay == s.FixDay && SportRules.PlanOf(was, Sport.Soccer) == SportPlan.Control,
            "schools plan: a line without the plans (a save of the first stages) loads with none chosen and the day's progress kept");
        string hurt = string.Join("^", parts.Select(p => p.StartsWith("e:") ? string.Join("|", p.Split('|').Take(4)) + "|9|-7" : p));
        SchoolState cut = SchoolStore.Read(hurt, out _);
        Check(cut != null && cut.Tactic[0] >= -1 && cut.Tactic[0] <= 2 && cut.Tactic[1] >= -1 && cut.Tactic[1] <= 2, "schools plan: a damaged plan is cut to its bounds");
        string later = string.Join("^", parts.Select(p => p.StartsWith("e:") ? p + "|something later" : p));
        SchoolState newer = SchoolStore.Read(later, out _);
        Check(newer != null && newer.Tactic[1] == (int)SportPlan.Attack, "schools plan: a later version's extra field after the plans is skipped");
        var fresh = new SchoolState();
        Check(!SchoolStore.Write(fresh).Contains("^e:") && fresh.Tactic[0] == -1, "schools plan: a fresh state writes no extra part");
        s.TestDay = 3;
        s.TestSport = 1;
        Check(SchoolStore.Write(s) == line, "schools plan: the match test's day is never saved");
    }

    // ---------------------------------------------------------------- the sources

    private static void FixtureSourceChecks()
    {
        string game = ModSource(@"Schools\SchoolsGame.Fixture.cs"), director = ModSource(@"Schools\SchoolsDirector.Fixture.cs"), main = ModSource(@"Schools\SchoolsDirector.cs");
        string campus = ModSource(@"Schools\SchoolsDirector.Campus.cs"), tests = ModSource(@"Schools\SchoolsDirector.Tests.cs"), guide = ModSource(@"Schools\SchoolsGuide.cs");
        string sport = ModSource(@"Schools\SchoolsDirector.Sport.cs"), text = ModSource(@"Schools\SchoolsText.cs");
        Check(game.Length > 0 && director.Length > 0, "schools fixture sources: the panel's file and the director's part are there");
        Check(game.Contains("internal sealed class Fixture : ISkippableShift") && game.Contains("ShiftSkip.Offer(_host, this)") && game.Contains("new DoorPanel(logger, \"Schools check (touchline panel)\")")
              && game.Contains("_mark.Keep(host)") && game.Contains("PlayerActivityUI.IsPanelOpen") && game.Contains("BuildingManager.IsInsideBuilding") && game.Contains("PlayerHelper.IsUsingVehicle"),
            "schools fixture sources: the game's panel at the spot, its marker and each half as a sitting on the game's own activity panel live in SchoolsGame, with the neighbours' guards");
        Check(!Regex.IsMatch(game + director, @"void (Update|LateUpdate|FixedUpdate|OnGUI)\(") && !Regex.IsMatch(game + director, @"FindObjectsOfType|FindObjectsByType|GameObject\.Find\b|using System\.Linq|\.Where\(|\.Select\("),
            "schools fixture sources: no frame method of their own, no search of the scene, no LINQ");
        Check(!Regex.IsMatch(director, @"new GameObject\(|AddComponent<|PeopleGame\.|WalkGame\.|PlayerHelper\.|BuildingManager\.|TimeHelper\.|ShiftSkip|DoorPanel|GuideMark|WorldPanel"),
            "schools fixture sources: the director leaves the game's panel, marker, sitting and scene to SchoolsGame");
        Check(Regex.IsMatch(main, @"SportClock\(\);\s*Campus\(\);\s*FixtureTick\(\);") && Regex.IsMatch(campus, @"private void LeaveCampus\(string why\)[\s\S]*?FixtureStop\(why\);"),
            "schools fixture sources: the director looks at the day's fixtures once a second, and everything is put away when the campus stands down");
        Check(director.Contains("bool on = _loaded && _state.SportOn && _campusStood && !SchoolsGame.InSession;") && director.Contains("FixtureStop(on ? \"the day is over\" : \"school sport or the campus is off\");")
              && director.Contains("_fx?.Close(\"school sport or the campus is off\");"), "schools fixture sources: the panel is never offered with the option off or in a Going Public session, and everything is taken down when it goes off");
        Check(director.Contains("SportRules.Attended(_state, a, _season, _plan, -1)") && director.Contains("SportRules.Enter(_state, SportRules.Attended(_state, a, _season, _plan, _talk), a.Slot)")
              && director.Contains("SportRules.KickOffOpen(_state, a, minute)") && sport.Contains("d == day ? _matchBit : 0") && campus.Contains("SportRules.Moments(_state, SchoolsGame.Day, SchoolsGame.Minute, SchoolsGame.Year, _matchBit)"),
            "schools fixture sources: the match is played by the rules' own functions, held from the day's pass while it is on, and its people read the same match");
        Check(director.Contains("FixtureEnded(0, false);") && director.Contains("Release(FixPhase.Pre);") && director.Contains("_phase = FixPhase.Half;"),
            "schools fixture sources: a half stopped early records nothing, and a sitting the game let go without a word is a half not played");
        Check(director.Contains("SchoolsText.FxPlaceSoccer : SchoolsText.FxPlaceHoops, \"campus\", SchoolsGame.Name(SchoolRules.CampusId)"),
            "schools fixture sources: the match day's notice names the ground, the campus's own name");
        Check(Regex.IsMatch(game, @"internal bool Sitting\s*\{\s*get\s*\{[\s\S]*?_skip\.Open && _skip\.Shown[\s\S]*?dropped\.Close\(true\);"),
            "schools fixture sources: a half the game's panel dropped without a word is settled and let go (Open and Shown, as the jobs' clocks ask), so the match is never held for ever");
        Check(Regex.IsMatch(main, @"private static void Load\(\)[\s\S]*?FixtureStop\(""a save was read""\)[\s\S]*?_toldKey = -1;"),
            "schools fixture sources: reading a save puts away the match, panel and marker of the save before, and tells the day's match notice afresh");
        Check(Regex.IsMatch(ModSource(@"World\NearbyInteraction.cs"), @"Schools\.SchoolsDirector\.TakesInteractKey") && director.Contains("public static bool TakesInteractKey"),
            "schools fixture sources: the mod's own interact key stands aside while the touchline's panel is up");
        Check(tests.Contains("\"Schools check (match)") && guide.Contains("\"Schools check (match)\"") && campus.Contains("\"Schools check (touchline)") && director.Contains("\"Schools check (match)"),
            "schools fixture sources: the match test and the touchline's reach line write their lines, and the test is in Options > Tests");
        Check(Regex.Matches(text, "reallife_schools_fx_(win|draw|loss)_[0-3]").Count == 12 && Regex.Matches(text, "reallife_schools_fx_notice_today_[0-3]").Count == 4,
            "schools fixture sources: the final line and the match day's notice have four wordings each");
    }
}
