using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Schools
{
    /// <summary>The two sports the city's schools play against each other.</summary>
    public enum Sport
    {
        Soccer = 0,
        Hoops = 1      // basketball
    }

    /// <summary>A side's plan for a match. Counter beats Attack, Attack beats Control, Control beats Counter.</summary>
    public enum Plan
    {
        Attack = 0,
        Control = 1,
        Counter = 2
    }

    /// <summary>What the coach says at half time.</summary>
    public enum Talk
    {
        Hold = 0,        // keep the shape
        Push = 1,        // push on
        Encourage = 2
    }

    /// <summary>One match played: who, when, the two halves and the final score.</summary>
    public struct SportResult
    {
        public Sport Sport;
        public int Day, Slot;
        public int Home, Away;                 // school ids
        public int HomeGoals, AwayGoals;       // the final score (points in basketball)
        public int HomeFirst, AwayFirst;       // the score at half time
        public Plan HomePlan, AwayPlan;
        public Talk HomeTalk, AwayTalk;
        public int HomeName, AwayName;         // the change to each side's sport name this match made
    }

    /// <summary>A fixture of a day that waits for the player: their school (the home side) against another, in a slot of the day's round.</summary>
    public struct SportAttend
    {
        public Sport Sport;
        public int Day, Slot, Home, Away;
    }

    /// <summary>A season's end: the champion of one sport.</summary>
    public struct SportCrown
    {
        public Sport Sport;
        public int School, Points, Day;
    }

    /// <summary>
    /// School sport (plans/campus.md, docs/features/schools.md): a short league for each of two sports among the city's twelve schools, one match a week
    /// for each school in each sport, every match played by one model for every school, the player's included. Everything here is game-free and
    /// deterministic: the pairings, each school's style, strength, the two halves and the sport's name come from the day, the ids and the saved figures
    /// by FNV-1a hashes (<see cref="SchoolRules.Hash"/>), never a clock or System.Random, so any machine given the same line plays the same year. A school's
    /// sport figures are its <see cref="SportFile"/>; the owners' sport steps (funding and sports scholarships) are SchoolRules'.
    /// COST: nothing per frame; a fixture day's six pairings for each sport, a handful of hashes a half.
    /// </summary>
    public static class SportRules
    {
        public const int SportCount = 2;
        public const int Slots = 6;                   // matches a sport a round: twelve schools in pairs
        public const int Rounds = 11;                 // rounds before a pair meets again (the circle method over twelve)
        public const int SoccerWeekday = 2, HoopsWeekday = 4;   // the game's day 1 is a Monday: Wednesday and Friday
        public const int KickOff = 930;               // minutes of the day: 15:30
        public const int FullTime = 1020;             // 17:00: a match nobody came to is played by then
        public const int CrowdFrom = 900;             // 15:00: people begin to gather at the touchline and the court's side for a match of the player's
        public const int HalfTimeLimit = 1140;        // 19:00: a match the player began and left at half time is given up and played by the rules
        public const int AttendMost = 2;              // the fixtures of a day the player may go to: their two schools of the lowest ids
        public const int SoccerHalf = 30, HoopsHalf = 20;       // minutes of a half
        public const int FundMost = 4, FundStart = 1, FundDay = 1;   // sports funding levels and a pupil's day of money for each level
        public const int SportScholarMost = 10, SportScholarStep = 5; // per cent of places given as sports scholarships
        public const int NameStart = 50, NameMost = 100;
        public const int WinName = 4, DrawName = 1, LossName = 3, TitleName = 10;   // what a match and a title do to a school's sport name
        public const int HomeEdge = 4, TouchlineEdge = 3, PlanEdgeGain = 8;
        public const int EdgeMost = 40;               // the model's edge is cut to this either way
        public const int DriftEvery = 7;              // days without a match after which a school's sport name drifts a point toward the start's
        public const int SoccerBasePpm = 800000;      // a half's mean goals at no edge, in millionths
        private const int BasketHalf = 22, BasketSpread = 8;   // points a side scores a half at no edge, and the luck either way
        private const int GoalsMost = 6;

        public static int HalfMinutes(Sport sport) => sport == Sport.Soccer ? SoccerHalf : HoopsHalf;

        public static int Weekday(Sport sport) => sport == Sport.Soccer ? SoccerWeekday : HoopsWeekday;

        // ---------------------------------------------------------------- the calendar and the pairings

        /// <summary>True when a sport is played on a day: its weekday, on a school day (the game's day 1 is a Monday).</summary>
        public static bool FixtureDay(int day, Sport sport) => day > 0 && SchoolRules.SchoolDay(day) && (day - 1) % 7 == Weekday(sport);

        /// <summary>A day's week in its year, from 0.</summary>
        public static int WeekOfYear(int day, int year) => (Math.Max(1, day) - 1) % Math.Max(1, year) / 7;

        /// <summary>The round a day plays, 0 to <see cref="Rounds"/> - 1.</summary>
        public static int Round(int day, int year) => WeekOfYear(day, year) % Rounds;

        /// <summary>The season a day belongs to: the game's year, from 1.</summary>
        public static int SeasonOf(int day, int year) => SchoolRules.YearOf(day, year);

        /// <summary>
        /// The two schools of a slot (0 to 5) in a day's round: the circle method over the twelve ids, the first fixed and the rest turned by the round, slot i
        /// against slot 11 - i; the home side alternates. A perfect matching of the twelve every round, and each pair meets once in eleven rounds. The same
        /// for both sports (they are played on different days).
        /// </summary>
        public static void Pairing(Sport sport, int day, int year, int slot, out int home, out int away)
        {
            int r = Round(day, year);
            slot = SchoolRules.Clamp(slot, 0, Slots - 1);
            int a = Place(slot, r), b = Place(SchoolRules.Count - 1 - slot, r);
            bool aHome = (r + slot) % 2 == 0;
            home = aHome ? a : b;
            away = aHome ? b : a;
        }

        // The school at a place of the circle in a round: place 0 is fixed, places 1 to 11 are the ids 1 to 11 turned by the round.
        private static int Place(int place, int round) => place == 0 ? 0 : 1 + (place - 1 + round) % (SchoolRules.Count - 1);

        /// <summary>
        /// The fixtures of a day for a sport as they are played: the pairing, the school of the player's turned to the home side where only one is theirs
        /// (a fixture of theirs is on their own ground).
        /// </summary>
        public static void Fixture(SchoolState s, Sport sport, int day, int year, int slot, out int home, out int away)
        {
            Pairing(sport, day, year, slot, out home, out away);
            if (s.Files[away].Owner == SchoolOwner.Player && s.Files[home].Owner != SchoolOwner.Player)
            {
                int t = home;
                home = away;
                away = t;
            }
        }

        // ---------------------------------------------------------------- style, strength

        /// <summary>The plan a school likes in a sport this season: the same all season, a fixed pick by hash. The other side reads it on the panel and counters it.</summary>
        public static Plan Style(int school, Sport sport, int season) => (Plan)(SchoolRules.Hash(school, (int)sport, season * 7 + 3) % 3u);

        /// <summary>True when a plan beats another: Counter beats Attack, Attack beats Control, Control beats Counter.</summary>
        public static bool Beats(Plan a, Plan b) => (a == Plan.Counter && b == Plan.Attack) || (a == Plan.Attack && b == Plan.Control) || (a == Plan.Control && b == Plan.Counter);

        /// <summary>The plan that beats a style.</summary>
        public static Plan CounterTo(Plan style) => style == Plan.Attack ? Plan.Counter : style == Plan.Control ? Plan.Attack : Plan.Control;

        /// <summary>What a plan is worth against the other side's style: +8 if it beats it, -8 if the style beats it, 0 when they are alike.</summary>
        public static int PlanEdge(Plan plan, Plan style) => Beats(plan, style) ? PlanEdgeGain : Beats(style, plan) ? -PlanEdgeGain : 0;

        /// <summary>A school's squad, 0 to 100: its sports scholars and the numbers to pick from.</summary>
        public static int Squad(SchoolFile f) => SchoolRules.Clamp(35 + 4 * SchoolRules.Clamp(f.Sport.Scholar, 0, SportScholarMost) + Math.Min(15, Math.Max(0, f.Pupils) / 60), 0, 100);

        /// <summary>A school's funding as a score, 0 to 100: 25 a level.</summary>
        public static int FundScore(SchoolFile f) => 25 * SchoolRules.Clamp(f.Sport.Fund, 0, FundMost);

        /// <summary>
        /// A school's strength in a sport, 0 to 100: the teachers' skill, the squad, the funding and the school's name. At the start Birchwood stands about 47, Calder
        /// about 55, a council school about 47; a fully funded school with scholarships reaches 70 to 80. The two sports differ in the match model, not here.
        /// </summary>
        public static int Strength(SchoolFile f, Sport sport)
        {
            int rep = SchoolRules.Clamp(f.Reputation, 0, 1000) / 10;
            return SchoolRules.Clamp((35 * SchoolRules.Clamp(f.Skill, 0, 100) + 25 * Squad(f) + 25 * FundScore(f) + 15 * rep + 50) / 100, 0, 100);
        }

        // ---------------------------------------------------------------- the owners' choices (the player's, when they are not there, and every other school's)

        /// <summary>The half-time talk the rules pick for a side that is not told: hold the lead, push when behind, encourage when level.</summary>
        public static Talk TalkFor(int mine, int theirs) => mine > theirs ? Talk.Hold : mine < theirs ? Talk.Push : Talk.Encourage;

        /// <summary>
        /// What a talk is worth in the second half to the side that gave it, given the score at half time: hold +3 ahead, 0 level, -2 behind; push on +5 behind, +2 level, -4 ahead;
        /// encourage +2.
        /// </summary>
        public static int TalkEdge(Talk talk, int mine, int theirs)
        {
            int lead = mine.CompareTo(theirs);   // 1 ahead, 0 level, -1 behind
            switch (talk)
            {
                case Talk.Hold: return lead > 0 ? 3 : lead == 0 ? 0 : -2;
                case Talk.Push: return lead < 0 ? 5 : lead == 0 ? 2 : -4;
                default: return 2;
            }
        }

        /// <summary>
        /// The plan a coach picks without seeing the other side: with the chance of their skill in a hundred (a hash of <paramref name="seed"/>) the plan that
        /// beats the opponent's style, else Control. A coach who comes to the touchline and reads the style does better than this by the same rule that gives
        /// every other school its plan.
        /// </summary>
        public static Plan Choose(int coachSkill, Plan opponentStyle, uint seed)
        {
            return (int)(seed % 100u) < SchoolRules.Clamp(coachSkill, 0, 100) ? CounterTo(opponentStyle) : Plan.Control;
        }

        /// <summary>A school's plan for a fixture when nobody tells it: <see cref="Choose"/> with its teachers' skill against the other's style.</summary>
        public static Plan AutoPlan(SchoolFile f, SchoolFile other, Sport sport, int day, int season)
        {
            return Choose(f.Skill, Style(other.Id, sport, season), SchoolRules.Hash(day, f.Id * 16 + other.Id, 211 + (int)sport));
        }

        // ---------------------------------------------------------------- the match

        // Cumulative chances in millionths that a half has k goals or fewer, for each edge from -EdgeMost to EdgeMost: the mean is 0.8 * 2 ^ (edge / 20), cut to 0.15 to 3.2.
        private static readonly int[][] GoalTable = BuildGoalTable();

        private static int[][] BuildGoalTable()
        {
            var table = new int[EdgeMost * 2 + 1][];
            for (int e = -EdgeMost; e <= EdgeMost; e++)
            {
                double mean = Math.Max(0.15, Math.Min(3.2, SoccerBasePpm / 1000000.0 * Math.Pow(2.0, e / 20.0)));
                var cum = new int[GoalsMost + 1];
                double p = Math.Exp(-mean), c = p;
                for (int k = 0; k <= GoalsMost; k++)
                {
                    cum[k] = k == GoalsMost ? 1000001 : (int)Math.Round(c * 1000000.0, MidpointRounding.AwayFromZero);
                    p *= mean / (k + 1);
                    c += p;
                }
                table[e + EdgeMost] = cum;
            }
            return table;
        }

        /// <summary>Goals in a soccer half for a side with this edge, from a hash: the first count whose cumulative chance the draw falls under, at most six.</summary>
        public static int Goals(int edge, uint hash)
        {
            int[] cum = GoalTable[SchoolRules.Clamp(edge, -EdgeMost, EdgeMost) + EdgeMost];
            int draw = (int)(hash % 1000000u);
            for (int k = 0; k < cum.Length; k++)
            {
                if (draw < cum[k])
                {
                    return k;
                }
            }
            return GoalsMost;
        }

        /// <summary>
        /// Points in a basketball half for a side with this edge and a hash: 22, three tenths of the edge over the whole match (<paramref name="share"/> 0 the first half's part, 1 the second's),
        /// and the luck of a half, up to eight either way.
        /// </summary>
        public static int Points(int edge, uint hash, int share)
        {
            int whole = Div(edge * 3, 10), first = Div(edge * 3, 20);
            return BasketHalf + (share == 0 ? first : whole - first) + (int)(hash % (uint)(2 * BasketSpread + 1)) - BasketSpread;
        }

        // A whole division rounded away from zero at the half.
        private static int Div(int a, int b) => a >= 0 ? (2 * a + b) / (2 * b) : -((2 * -a + b) / (2 * b));

        // A half's hash: a side's own, by the day, the pair, the half and the sport.
        private static uint HalfHash(int day, int home, int away, Sport sport, int half, int side) => SchoolRules.Hash(day, home * 16 + away, 400 + (int)sport * 10 + half * 2 + side);

        /// <summary>
        /// A match: the two halves and the result from the two schools, the sport, the day, the plans and the second half's talk (<paramref name="homeTalk"/> and
        /// <paramref name="awayTalk"/> -1 for the rule's own), and whether the home coach is at the touchline (+3). Pure: the files are not changed (see <see cref="Apply"/>).
        /// Basketball has no draws: a tie goes to the side with the higher edge.
        /// </summary>
        public static SportResult Play(SchoolFile home, SchoolFile away, Sport sport, int day, int season, Plan homePlan, Plan awayPlan, int homeTalk, int awayTalk, bool touchline)
        {
            int baseEdge = Strength(home, sport) - Strength(away, sport) + HomeEdge + PlanEdge(homePlan, Style(away.Id, sport, season))
                           - PlanEdge(awayPlan, Style(home.Id, sport, season)) + (touchline ? TouchlineEdge : 0);
            var r = new SportResult { Sport = sport, Day = day, Home = home.Id, Away = away.Id, HomePlan = homePlan, AwayPlan = awayPlan };
            int h1, a1;
            if (sport == Sport.Soccer)
            {
                h1 = Goals(baseEdge, HalfHash(day, home.Id, away.Id, sport, 0, 0));
                a1 = Goals(-baseEdge, HalfHash(day, home.Id, away.Id, sport, 0, 1));
            }
            else
            {
                h1 = Points(baseEdge, HalfHash(day, home.Id, away.Id, sport, 0, 0), 0);
                a1 = Points(-baseEdge, HalfHash(day, home.Id, away.Id, sport, 0, 1), 0);
            }
            Talk ht = homeTalk >= 0 ? (Talk)homeTalk : TalkFor(h1, a1), at = awayTalk >= 0 ? (Talk)awayTalk : TalkFor(a1, h1);
            int second = baseEdge + TalkEdge(ht, h1, a1) - TalkEdge(at, a1, h1);
            int h2, a2;
            if (sport == Sport.Soccer)
            {
                h2 = Goals(second, HalfHash(day, home.Id, away.Id, sport, 1, 0));
                a2 = Goals(-second, HalfHash(day, home.Id, away.Id, sport, 1, 1));
            }
            else
            {
                h2 = Points(second, HalfHash(day, home.Id, away.Id, sport, 1, 0), 1);
                a2 = Points(-second, HalfHash(day, home.Id, away.Id, sport, 1, 1), 1);
            }
            r.HomeTalk = ht;
            r.AwayTalk = at;
            r.HomeFirst = h1;
            r.AwayFirst = a1;
            r.HomeGoals = h1 + h2;
            r.AwayGoals = a1 + a2;
            if (sport == Sport.Hoops && r.HomeGoals == r.AwayGoals)
            {
                if (baseEdge + second >= 0)
                {
                    r.HomeGoals++;
                }
                else
                {
                    r.AwayGoals++;
                }
            }
            return r;
        }

        /// <summary>A fixture played by the rules alone: each side's plan from <see cref="AutoPlan"/>, the talk the rule's own, nobody at the touchline.</summary>
        public static SportResult PlayAuto(SchoolFile home, SchoolFile away, Sport sport, int day, int season)
        {
            return Play(home, away, sport, day, season, AutoPlan(home, away, sport, day, season), AutoPlan(away, home, sport, day, season), -1, -1, false);
        }

        // ---------------------------------------------------------------- what a result does

        /// <summary>
        /// A result entered: points (3, 1, 0), the games played, each school's sport name (+4, +1, -3, kept from 0 to 100) and its last match, and the result's
        /// name changes written into it. Returns the result with the changes.
        /// </summary>
        public static SportResult Apply(SchoolState s, SportResult r)
        {
            SchoolFile h = s.Files[r.Home], a = s.Files[r.Away];
            int si = (int)r.Sport;
            int hp = r.HomeGoals > r.AwayGoals ? 3 : r.HomeGoals == r.AwayGoals ? 1 : 0;
            int ap = r.AwayGoals > r.HomeGoals ? 3 : r.HomeGoals == r.AwayGoals ? 1 : 0;
            h.Sport.Points[si] += hp;
            a.Sport.Points[si] += ap;
            h.Sport.Played[si]++;
            a.Sport.Played[si]++;
            r.HomeName = Moved(h.Sport, hp);
            r.AwayName = Moved(a.Sport, ap);
            h.Sport.Last = PackLast(r.Day, r.Sport, a.Id, r.HomeGoals, r.AwayGoals);
            a.Sport.Last = PackLast(r.Day, r.Sport, h.Id, r.AwayGoals, r.HomeGoals);
            return r;
        }

        // A school's sport name moved by a match worth this many points; the change made (cut at the bounds).
        private static int Moved(SportFile f, int points)
        {
            int before = f.Name;
            f.Name = SchoolRules.Clamp(f.Name + (points == 3 ? WinName : points == 1 ? DrawName : -LossName), 0, NameMost);
            return f.Name - before;
        }

        /// <summary>A school's last match packed into one number: the day, the sport, the other school, the goals for and against (0 for none).</summary>
        public static long PackLast(int day, Sport sport, int opponent, int goalsFor, int goalsAgainst)
        {
            return ((long)Math.Max(1, day) << 26) | ((long)(int)sport << 25) | ((long)SchoolRules.Clamp(opponent, 0, 15) << 21) | ((long)SchoolRules.Clamp(goalsFor, 0, 1023) << 10)
                   | (long)SchoolRules.Clamp(goalsAgainst, 0, 1023);
        }

        /// <summary>The last match unpacked; false when there is none.</summary>
        public static bool UnpackLast(long packed, out int day, out Sport sport, out int opponent, out int goalsFor, out int goalsAgainst)
        {
            day = (int)(packed >> 26);
            sport = (Sport)(int)((packed >> 25) & 1);
            opponent = (int)((packed >> 21) & 15);
            goalsFor = (int)((packed >> 10) & 1023);
            goalsAgainst = (int)(packed & 1023);
            return packed > 0 && day > 0;
        }

        /// <summary>The day of a school's last match; 0 for none.</summary>
        public static int LastDay(SchoolFile f) => UnpackLast(f.Sport.Last, out int day, out _, out _, out _, out _) ? day : 0;

        /// <summary>A school's league position in a sport this season: 1 for first; points, then sport name, then the lower id (the champion's order).</summary>
        public static int Position(SchoolState s, int school, Sport sport)
        {
            int[] order = Table(s, sport);
            return Array.IndexOf(order, school) + 1;
        }

        /// <summary>The league table of a sport this season: every school by points, then sport name, then the lower id.</summary>
        public static int[] Table(SchoolState s, Sport sport)
        {
            int si = (int)sport;
            var order = new int[SchoolRules.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }
            Array.Sort(order, (a, b) =>
            {
                int byPoints = s.Files[b].Sport.Points[si].CompareTo(s.Files[a].Sport.Points[si]);
                if (byPoints != 0)
                {
                    return byPoints;
                }
                int byName = s.Files[b].Sport.Name.CompareTo(s.Files[a].Sport.Name);
                return byName != 0 ? byName : a.CompareTo(b);
            });
            return order;
        }

        // ---------------------------------------------------------------- the season and the day

        /// <summary>
        /// The sport's season closed: the leader of the table (with a match played) is crowned, adds a title and ten to its sport name and goes in the news for the next morning;
        /// then every school's points and games start again at nought. Returns the champion, or -1 when nobody played.
        /// </summary>
        public static int CloseSeason(SchoolState s, Sport sport, int day, List<SportCrown> crowned)
        {
            int si = (int)sport;
            int champion = Table(s, sport)[0];
            if (s.Files[champion].Sport.Played[si] <= 0)
            {
                champion = -1;
            }
            if (champion >= 0)
            {
                SportFile f = s.Files[champion].Sport;
                f.Titles[si]++;
                f.Name = SchoolRules.Clamp(f.Name + TitleName, 0, NameMost);
                s.News.Add(new SchoolNews { Day = day + 1, Kind = SchoolRules.NewsCup, School = champion, Other = si, Value = f.Points[si] });
                crowned?.Add(new SportCrown { Sport = sport, School = champion, Points = f.Points[si], Day = day });
            }
            for (int i = 0; i < SchoolRules.Count; i++)
            {
                s.Files[i].Sport.Points[si] = 0;
                s.Files[i].Sport.Played[si] = 0;
            }
            return champion;
        }

        /// <summary>
        /// A day's sport, the same on every machine: a new season closes the old one's leagues (once), then, on a fixture day and once <paramref name="dayOver"/> (the
        /// match time is past), every fixture not yet played is played by the rules, in slot order, and entered; the ones played go into <paramref name="played"/> and the
        /// crowned into <paramref name="crowned"/> (either may be null). A fixture whose bit is in <paramref name="held"/> (a match the player is at) is left alone.
        /// Nothing when the sport is off (<see cref="SchoolState.SportOn"/>) or the day is one already gone by.
        /// </summary>
        public static void Pass(SchoolState s, int day, int year, bool dayOver, List<SportResult> played, List<SportCrown> crowned, int held = 0)
        {
            if (!s.SportOn || day <= 0 || day < s.FixDay)
            {
                return;
            }
            int season = SeasonOf(day, year);
            if (s.Season <= 0)
            {
                s.Season = season;
            }
            else if (season > s.Season)
            {
                CloseSeason(s, Sport.Soccer, day, crowned);
                CloseSeason(s, Sport.Hoops, day, crowned);
                s.Season = season;
            }
            if (s.FixDay != day)
            {
                s.FixDay = day;
                s.FixMask = 0;
            }
            if (!dayOver)
            {
                return;
            }
            for (int sp = 0; sp < SportCount; sp++)
            {
                var sport = (Sport)sp;
                if (!FixtureDay(day, sport))
                {
                    continue;
                }
                for (int slot = 0; slot < Slots; slot++)
                {
                    int bit = 1 << (sp * Slots + slot);
                    if ((s.FixMask & bit) != 0 || (held & bit) != 0)
                    {
                        continue;
                    }
                    Fixture(s, sport, day, year, slot, out int home, out int away);
                    SportResult r = Enter(s, PlayAuto(s.Files[home], s.Files[away], sport, day, season), slot);
                    played?.Add(r);
                }
            }
        }

        /// <summary>
        /// A result entered in its day's fixtures: the slot's bit set (so no pass plays it again), points, games, sport names and last match applied, and, when a school of the
        /// player's played, a piece for the next morning's City Ledger. The one way a match is entered, played by the rules or at the touchline. Returns the result with its changes.
        /// </summary>
        public static SportResult Enter(SchoolState s, SportResult r, int slot)
        {
            s.FixMask |= 1 << ((int)r.Sport * Slots + slot);
            r = Apply(s, r);
            r.Slot = slot;
            if (s.Files[r.Home].Owner == SchoolOwner.Player || s.Files[r.Away].Owner == SchoolOwner.Player)
            {
                s.News.Add(new SchoolNews { Day = r.Day + 1, Kind = SchoolRules.NewsMatch, School = r.Home, Other = r.Away, Value = Pack(r) });
            }
            return r;
        }

        /// <summary>A result as the news keeps it: the sport times a million, the home score times a thousand and the away score (each score under 1,000).</summary>
        public static long Pack(SportResult r) => (long)(int)r.Sport * 1000000L + Math.Min(999, r.HomeGoals) * 1000L + Math.Min(999, r.AwayGoals);

        /// <summary>The news's value unpacked.</summary>
        public static void Unpack(long value, out Sport sport, out int homeGoals, out int awayGoals)
        {
            sport = (Sport)(int)(Math.Max(0, value) / 1000000L % 2);
            homeGoals = (int)(Math.Max(0, value) / 1000L % 1000L);
            awayGoals = (int)(Math.Max(0, value) % 1000L);
        }

        /// <summary>The week's end for the sport: a school that has had no match for a week drifts a point toward the start's sport name.</summary>
        public static void Weekly(SchoolState s, int day)
        {
            if (!s.SportOn)
            {
                return;
            }
            for (int i = 0; i < SchoolRules.Count; i++)
            {
                SportFile f = s.Files[i].Sport;
                int last = LastDay(s.Files[i]);
                if (day - last >= DriftEvery && f.Name != NameStart)
                {
                    f.Name += Math.Sign(NameStart - f.Name);
                }
            }
        }

        // ---------------------------------------------------------------- the player at the touchline

        /// <summary>
        /// The fixtures of a day that wait for the player to come (into the list, cleared; how many): a match of a school of theirs against a school that is not theirs (two of
        /// their own meeting are played by the rules), not yet played, the two of their schools of the lowest ids at most, in that order; a third is played by the rules at full time.
        /// Their school is the home side (<see cref="Fixture"/>). Nothing when the sport is off, the day is not the one the sport's pass has reached, or no fixture is waiting.
        /// </summary>
        public static int Waiting(SchoolState s, int day, int year, List<SportAttend> into)
        {
            into.Clear();
            if (!s.SportOn || day <= 0 || s.FixDay != day)
            {
                return 0;
            }
            for (int sp = 0; sp < SportCount; sp++)
            {
                var sport = (Sport)sp;
                if (!FixtureDay(day, sport) && !Testing(s, day, sport))
                {
                    continue;
                }
                for (int slot = 0; slot < Slots; slot++)
                {
                    if ((s.FixMask & (1 << (sp * Slots + slot))) != 0)
                    {
                        continue;
                    }
                    Fixture(s, sport, day, year, slot, out int home, out int away);
                    if ((s.Files[home].Owner == SchoolOwner.Player) == (s.Files[away].Owner == SchoolOwner.Player))
                    {
                        continue;
                    }
                    var a = new SportAttend { Sport = sport, Day = day, Slot = slot, Home = home, Away = away };
                    int at = into.Count;
                    while (at > 0 && into[at - 1].Home > home)
                    {
                        at--;
                    }
                    into.Insert(at, a);
                }
            }
            if (into.Count > AttendMost)
            {
                into.RemoveRange(AttendMost, into.Count - AttendMost);
            }
            return into.Count;
        }

        // The match test (Options > Tests) makes today a fixture day for one sport, and its window always open; never saved.
        private static bool Testing(SchoolState s, int day, Sport sport) => s.TestDay == day && s.TestSport == (int)sport;

        /// <summary>The bit a fixture has in <see cref="SchoolState.FixMask"/>, and in the held mask while the player is at it.</summary>
        public static int Bit(Sport sport, int slot) => 1 << ((int)sport * Slots + slot);

        /// <summary>True while a fixture of a day may be begun: from the kick-off (15:30) to full time (17:00), the sport on and the fixture not yet played.</summary>
        public static bool KickOffOpen(SchoolState s, SportAttend a, int minute) =>
            s.SportOn && s.FixDay == a.Day && (s.FixMask & Bit(a.Sport, a.Slot)) == 0 && ((minute >= KickOff && minute < FullTime) || Testing(s, a.Day, a.Sport));

        /// <summary>The plan the player has for a sport: the one they last chose, or Control before they have chosen.</summary>
        public static Plan PlanOf(SchoolState s, Sport sport)
        {
            int t = s.Tactic[(int)sport & 1];
            return t < 0 || t > (int)Plan.Counter ? Plan.Control : (Plan)t;
        }

        /// <summary>The player's plan for a sport turned to the next one (attack, control, counter, attack ...) and kept for their next kick-off of that sport.</summary>
        public static Plan CyclePlan(SchoolState s, Sport sport)
        {
            var next = (Plan)(((int)PlanOf(s, sport) + 1) % 3);
            s.Tactic[(int)sport & 1] = (int)next;
            return next;
        }

        /// <summary>
        /// A match the player is at: their school as the home side with its plan, the half-time talk they gave and the touchline's three points; the other side picks its plan and its talk
        /// by the rules, as every unattended school does. With <paramref name="talk"/> -1 the second half takes the rule's own talk, which is all the first half needs: it does not
        /// depend on the talk, so the half-time score (<see cref="SportResult.HomeFirst"/>) is read before the talk is given. Pure.
        /// </summary>
        public static SportResult Attended(SchoolState s, SportAttend a, int season, Plan plan, int talk)
        {
            SchoolFile home = s.Files[a.Home], away = s.Files[a.Away];
            return Play(home, away, a.Sport, a.Day, season, plan, AutoPlan(away, home, a.Sport, a.Day, season), talk, -1, true);
        }

        /// <summary>
        /// The people at the touchline and the court's side as <see cref="CrowdWhen"/> flags: from 15:00 until full time on a fixture day, while a match of a school of the player's is
        /// not yet played (<see cref="CrowdWhen.Soccer"/>, <see cref="CrowdWhen.Hoops"/>), and for as long as a match the player began is held (<paramref name="held"/>), up to the
        /// half-time limit. None when the sport is off.
        /// </summary>
        public static CrowdWhen Moments(SchoolState s, int day, int minute, int year, int held)
        {
            if (!s.SportOn || day <= 0 || s.FixDay != day || (minute >= HalfTimeLimit && s.TestDay != day))
            {
                return CrowdWhen.None;
            }
            CrowdWhen f = CrowdWhen.None;
            for (int sp = 0; sp < SportCount; sp++)
            {
                var sport = (Sport)sp;
                if (!FixtureDay(day, sport) && !Testing(s, day, sport))
                {
                    continue;
                }
                for (int slot = 0; slot < Slots; slot++)
                {
                    int bit = Bit(sport, slot);
                    if ((s.FixMask & bit) != 0 || ((held & bit) == 0 && (minute < CrowdFrom || minute >= FullTime) && !Testing(s, day, sport)))
                    {
                        continue;
                    }
                    Fixture(s, sport, day, year, slot, out int home, out int away);
                    if (s.Files[home].Owner == SchoolOwner.Player || s.Files[away].Owner == SchoolOwner.Player)
                    {
                        f |= sport == Sport.Soccer ? CrowdWhen.Soccer : CrowdWhen.Hoops;
                    }
                }
            }
            return f;
        }

        /// <summary>
        /// True while a match of a sport is being played now: a fixture of a school of the player's, not yet played, between the kick-off (15:30) and full time (17:00), or one the player
        /// began and is still at. The people the match brings to the court are the game's own pedestrians; this is what another feature asks of the court (the director's FixtureAtCourt).
        /// </summary>
        public static bool Playing(SchoolState s, int day, int minute, int year, int held, Sport sport)
        {
            if (!s.SportOn || day <= 0 || s.FixDay != day || (minute >= HalfTimeLimit && !Testing(s, day, sport)) || (!FixtureDay(day, sport) && !Testing(s, day, sport)))
            {
                return false;
            }
            for (int slot = 0; slot < Slots; slot++)
            {
                int bit = Bit(sport, slot);
                if ((s.FixMask & bit) != 0 || ((held & bit) == 0 && (minute < KickOff || minute >= FullTime) && !Testing(s, day, sport)))
                {
                    continue;
                }
                Fixture(s, sport, day, year, slot, out int home, out int away);
                if (s.Files[home].Owner == SchoolOwner.Player || s.Files[away].Owner == SchoolOwner.Player)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- the owners' sport levers, one set for all

        /// <summary>Sports funding a step up or down within 0 to <see cref="FundMost"/>; false at a bound.</summary>
        public static bool StepFund(SchoolFile f, int way)
        {
            int next = SchoolRules.Clamp(f.Sport.Fund + way, 0, FundMost);
            bool done = next != f.Sport.Fund;
            f.Sport.Fund = next;
            return done;
        }

        /// <summary>Sports scholarships a step up or down within 0 to <see cref="SportScholarMost"/> per cent; false at a bound.</summary>
        public static bool StepScholar(SchoolFile f, int way)
        {
            int next = SchoolRules.Clamp(f.Sport.Scholar + way * SportScholarStep, 0, SportScholarMost);
            bool done = next != f.Sport.Scholar;
            f.Sport.Scholar = next;
            return done;
        }

        /// <summary>
        /// A day's money of a school's sport: the funding level times its pupils times <see cref="FundDay"/>, at the start's prices; only a school that charges fees pays it (the council's own
        /// is in its grant).
        /// </summary>
        public static long FundCost(SchoolFile f) => SchoolRules.Private(f) ? (long)SchoolRules.Clamp(f.Sport.Fund, 0, FundMost) * Math.Max(0, f.Pupils) * FundDay : 0;

        /// <summary>
        /// A week's sport steps by a trust or the council (never the player): funding up when its account holds more than eight weeks of the sport's cost and its sport name is
        /// under 55, down when its account is in the red; sports scholarships up one step with empty places and a sport name of 50 or more, down with a waiting list of 15
        /// per cent of the places. The council's schools keep their funding and give no sports scholarships.
        /// </summary>
        public static void Policy(SchoolFile f)
        {
            if (!f.Sport.On || f.Owner == SchoolOwner.Player || !SchoolRules.Private(f))
            {
                return;
            }
            long cost = FundCost(f) * 7 * 8;
            if (f.Cash < 0)
            {
                StepFund(f, -1);
            }
            else if (f.Cash > cost && f.Sport.Name < 55)
            {
                StepFund(f, +1);
            }
            if (f.Waiting >= f.Places * 15 / 100 && f.Places > 0)
            {
                StepScholar(f, -1);
            }
            else if (f.Pupils < f.Places * 90 / 100 && f.Sport.Name >= NameStart)
            {
                StepScholar(f, +1);
            }
        }
    }
}
