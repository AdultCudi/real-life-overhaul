using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Schools
{
    /// <summary>
    /// The director's part for school sport (SportRules): the option's switch into the state, the day's matches played once the match time is past (every school's, the
    /// player's included, by the same model), the season's end, what the player hears of their schools' results, and the two sport levers every school the player runs
    /// has (funding and sports scholarships). Each lever answers a locale key of why not, or null. COST: nothing per frame; once a real second a handful of comparisons
    /// (the day and the hour against the last pass), and on a fixture day after 17:00 the six pairings of its sport once.
    /// </summary>
    public sealed partial class SchoolsDirector
    {
        private static readonly List<SportResult> Played = new List<SportResult>(12);
        private static readonly List<SportCrown> Crowned = new List<SportCrown>(2);
        private static int _sportKey;   // the day (twice, and one more when the match time is past) the sport's pass last went through: nothing again until it changes

        /// <summary>True while school sport counts: its option on, and the schools running.</summary>
        public static bool SportOn => Settings.SchoolSport && _loaded && _state.SportOn;

        // The option into the state, so every sport term of the rules and the pages read it from there.
        private static void SyncSport()
        {
            bool on = Settings.SchoolSport;
            if (_state.SportOn != on)
            {
                _state.SportOn = on;
                _sportKey = 0;
            }
        }

        // Once a second, after the day's pass: the sport's season and matches for the game's day and hour.
        private static void SportClock()
        {
            if (!_state.SportOn)
            {
                return;
            }
            int day = SchoolsGame.Day;
            if (day <= 0)
            {
                return;
            }
            bool over = SchoolsGame.Minute >= SportRules.FullTime;
            int key = day * 2 + (over ? 1 : 0);
            if (key == _sportKey)
            {
                return;
            }
            _sportKey = key;
            Played.Clear();
            Crowned.Clear();
            int from = Math.Max(_state.FixDay > 0 ? _state.FixDay : day, day - CatchUpDays);
            for (int d = from; d <= day; d++)
            {
                SportRules.Pass(_state, d, SchoolsGame.Year, d < day || over, Played, Crowned, d == day ? _matchBit : 0);
            }
            if (Played.Count == 0 && Crowned.Count == 0)
            {
                return;
            }
            Written();
            TellSport(Played, Crowned);
            if (Verbose)
            {
                Logger?.Info("Schools check (sport day " + day + "): " + Played.Count + " match(es) played, " + Crowned.Count + " champion(s) crowned: PASS.");
            }
        }

        // What the player hears of a day's matches and a season's end: each of their schools' result (one notice each up to two, then one for all), and the title of one of theirs.
        private static void TellSport(List<SportResult> played, List<SportCrown> crowned)
        {
            int sides = 0, wins = 0, draws = 0, losses = 0;
            for (int i = 0; i < played.Count; i++)
            {
                SportResult r = played[i];
                bool home = _state.Files[r.Home].Owner == SchoolOwner.Player, away = _state.Files[r.Away].Owner == SchoolOwner.Player;
                sides += (home ? 1 : 0) + (away ? 1 : 0);
                int outcome = r.HomeGoals.CompareTo(r.AwayGoals);
                if (home)
                {
                    wins += outcome > 0 ? 1 : 0;
                    draws += outcome == 0 ? 1 : 0;
                    losses += outcome < 0 ? 1 : 0;
                }
                if (away)
                {
                    wins += outcome < 0 ? 1 : 0;
                    draws += outcome == 0 ? 1 : 0;
                    losses += outcome > 0 ? 1 : 0;
                }
            }
            if (sides > 2)
            {
                SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeMatchMany, "count", sides.ToString(Plain), "wins", wins.ToString(Plain), "draws", draws.ToString(Plain),
                    "losses", losses.ToString(Plain));
            }
            else
            {
                for (int i = 0; i < played.Count; i++)
                {
                    TellMatch(played[i]);
                }
            }
            for (int i = 0; i < crowned.Count; i++)
            {
                SportCrown c = crowned[i];
                if (_state.Files[c.School].Owner == SchoolOwner.Player)
                {
                    SchoolsGame.Tell(NotificationType.Success, SchoolsText.NoticeCup, "school", SchoolsGame.Name(c.School), "sport", SchoolsText.SportName(c.Sport), "points", c.Points.ToString(Plain),
                        "name", _state.Files[c.School].Sport.Name.ToString(Plain));
                }
            }
        }

        // One match of the player's, as the school of the player's sees it (two of the player's own schools meeting are told once).
        private static void TellMatch(SportResult r)
        {
            SchoolFile home = _state.Files[r.Home], away = _state.Files[r.Away];
            bool hm = home.Owner == SchoolOwner.Player, am = away.Owner == SchoolOwner.Player;
            if (hm && am)
            {
                SchoolsGame.Tell(NotificationType.Info, SchoolsText.NoticeMatchOwn, "school", SchoolsGame.Name(r.Home), "other", SchoolsGame.Name(r.Away),
                    "sport", SchoolsText.SportName(r.Sport), "goals", r.HomeGoals.ToString(Plain), "theirs", r.AwayGoals.ToString(Plain));
                return;
            }
            if (!hm && !am)
            {
                return;
            }
            SchoolFile mine = hm ? home : away, other = hm ? away : home;
            int goals = hm ? r.HomeGoals : r.AwayGoals, theirs = hm ? r.AwayGoals : r.HomeGoals, change = hm ? r.HomeName : r.AwayName;
            int outcome = goals.CompareTo(theirs);
            string[] keys = outcome > 0 ? SchoolsText.MatchWin : outcome == 0 ? SchoolsText.MatchDraw : SchoolsText.MatchLoss;
            string key = keys[(int)(SchoolRules.Hash(r.Day, mine.Id, 17 + (int)r.Sport) % (uint)keys.Length)];
            int si = (int)r.Sport;
            SchoolsGame.Tell(outcome > 0 ? NotificationType.Success : outcome == 0 ? NotificationType.Info : NotificationType.Warning, key, "school", SchoolsGame.Name(mine.Id),
                "other", SchoolsGame.Name(other.Id), "sport", SchoolsText.SportName(r.Sport), "goals", goals.ToString(Plain), "theirs", theirs.ToString(Plain),
                "name", mine.Sport.Name.ToString(Plain), "change", SchoolsText.Signed(change), "rank", SportRules.Position(_state, mine.Id, r.Sport).ToString(Plain),
                "count", SchoolRules.Count.ToString(Plain), "points", mine.Sport.Points[si].ToString(Plain));
        }

        // ---------------------------------------------------------------- the player's sport levers

        /// <summary>A school's sports funding a step up (+1) or down (-1).</summary>
        public static string SportFund(int id, int way) => SportLever(id, f => SportRules.StepFund(f, way), "sports funding " + way);

        /// <summary>A school's sports scholarships a step up (+1) or down (-1): five per cent of its places each step, ten at most.</summary>
        public static string SportScholar(int id, int way) => SportLever(id, f => SportRules.StepScholar(f, way), "sports scholarships " + way);

        private static string SportLever(int id, Func<SchoolFile, bool> step, string what)
        {
            if (!Settings.SchoolSport)
            {
                return SchoolsText.SportOffWhy;
            }
            return Lever(id, step, what);   // a school the player runs always charges fees (a council school they buy becomes independent)
        }

        // ---------------------------------------------------------------- the tests

        /// <summary>
        /// "Schools: play every fixture now": the six pairings of the day's round played now for soccer and for basketball by the rules, entered in the leagues, the six results of each
        /// printed; each school plays once in each sport, every score is in its bounds and the points given are the matches' own.
        /// </summary>
        public static void TestFixtures()
        {
            const string test = "Schools fixtures";
            try
            {
                if (Refused(test, false))
                {
                    return;
                }
                SyncSport();
                if (!_state.SportOn)
                {
                    TestRefusals.TellKey(Logger, test, SchoolsText.TestSportOff, "school sport is off in the options");
                    return;
                }
                BeforeTest();
                int day = SchoolsGame.Day, season = SportRules.SeasonOf(day, SchoolsGame.Year);
                var line = new System.Text.StringBuilder(400);
                bool pass = true;
                for (int sp = 0; sp < SportRules.SportCount; sp++)
                {
                    var sport = (Sport)sp;
                    var seen = new bool[SchoolRules.Count];
                    int before = 0, after = 0, matches = 0;
                    for (int i = 0; i < SchoolRules.Count; i++)
                    {
                        before += _state.Files[i].Sport.Played[sp];
                    }
                    line.Append(sp > 0 ? "; " : string.Empty).Append(sport).Append(' ');
                    for (int slot = 0; slot < SportRules.Slots; slot++)
                    {
                        SportRules.Fixture(_state, sport, day, SchoolsGame.Year, slot, out int home, out int away);
                        SportResult r = SportRules.Apply(_state, SportRules.PlayAuto(_state.Files[home], _state.Files[away], sport, day, season));
                        pass &= !seen[home] && !seen[away] && home != away && r.HomeGoals >= 0 && r.AwayGoals >= 0 && r.HomeGoals < 1000 && r.AwayGoals < 1000;
                        pass &= sport == Sport.Soccer ? r.HomeGoals <= 12 && r.AwayGoals <= 12 : r.HomeGoals != r.AwayGoals && r.HomeGoals >= 10 && r.AwayGoals >= 10;
                        seen[home] = true;
                        seen[away] = true;
                        matches++;
                        line.Append(slot > 0 ? ", " : string.Empty).Append(SchoolsGame.Name(home)).Append(' ').Append(r.HomeGoals).Append("-").Append(r.AwayGoals).Append(' ')
                            .Append(SchoolsGame.Name(away));
                    }
                    for (int i = 0; i < SchoolRules.Count; i++)
                    {
                        after += _state.Files[i].Sport.Played[sp];
                        pass &= seen[i];
                    }
                    pass &= after - before == matches * 2;
                }
                Written();
                SchoolsGame.Tell(NotificationType.Info, SchoolsText.TestDone, "what", SchoolsText.T(SchoolsText.TestFixtures));
                Done("Schools check (fixtures): " + line, pass, SchoolsText.T(SchoolsText.TestFixtures));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>
        /// "Schools: end the season now": both leagues closed as at a year's end (a round of each played first when nobody has played), each champion crowned with a title and ten to its sport
        /// name, the tables started again at nought; the two tables as they stood are printed.
        /// </summary>
        public static void TestSeason()
        {
            const string test = "Schools season";
            try
            {
                if (Refused(test, false))
                {
                    return;
                }
                SyncSport();
                if (!_state.SportOn)
                {
                    TestRefusals.TellKey(Logger, test, SchoolsText.TestSportOff, "school sport is off in the options");
                    return;
                }
                BeforeTest();
                int day = SchoolsGame.Day, season = SportRules.SeasonOf(day, SchoolsGame.Year);
                var line = new System.Text.StringBuilder(300);
                bool pass = true;
                for (int sp = 0; sp < SportRules.SportCount; sp++)
                {
                    var sport = (Sport)sp;
                    int played = 0;
                    for (int i = 0; i < SchoolRules.Count; i++)
                    {
                        played += _state.Files[i].Sport.Played[sp];
                    }
                    for (int slot = 0; played == 0 && slot < SportRules.Slots; slot++)
                    {
                        SportRules.Fixture(_state, sport, day, SchoolsGame.Year, slot, out int home, out int away);
                        SportRules.Apply(_state, SportRules.PlayAuto(_state.Files[home], _state.Files[away], sport, day, season));
                    }
                    int[] table = SportRules.Table(_state, sport);
                    int leader = table[0], points = _state.Files[leader].Sport.Points[sp], titles = _state.Files[leader].Sport.Titles[sp], name = _state.Files[leader].Sport.Name;
                    Crowned.Clear();
                    int champion = SportRules.CloseSeason(_state, sport, day, Crowned);
                    SportFile f = _state.Files[leader].Sport;
                    bool good = champion == leader && f.Titles[sp] == titles + 1 && f.Name == Math.Min(SportRules.NameMost, name + SportRules.TitleName) && Crowned.Count == 1;
                    for (int i = 0; i < SchoolRules.Count; i++)
                    {
                        good &= _state.Files[i].Sport.Points[sp] == 0 && _state.Files[i].Sport.Played[sp] == 0;
                    }
                    pass &= good;
                    line.Append(sp > 0 ? "; " : string.Empty).Append(sport).Append(" champion ").Append(SchoolsGame.Name(leader)).Append(" on ").Append(points)
                        .Append(" points, titles ").Append(f.Titles[sp]);
                }
                Written();
                SchoolsGame.Tell(NotificationType.Info, SchoolsText.TestDone, "what", SchoolsText.T(SchoolsText.TestSeason));
                Done("Schools check (season): " + line, pass, SchoolsText.T(SchoolsText.TestSeason));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}
