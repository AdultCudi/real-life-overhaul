using System;
using System.Collections.Generic;
using RealLifeOverhaul.Uptown;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Schools
{
    /// <summary>
    /// The director's part for the player's matches at the field and the court: the fixtures of the day that wait for them, the game's destination marker and panel at the touchline
    /// (soccer) or the court's open end (basketball), the plan they pick, the kick-off, the first half and the second as sittings on the game's own activity panel, the half-time talk, and
    /// the result entered by the same rules as every other match (SportRules.Attended: their plan, their talk and three points for the touchline). A match is optional: one nobody comes
    /// to is played by the rules at 17:00 (SportClock). The game's panel and marker are SchoolsGame.Fixture's alone. Also the small public question another feature may ask of the court
    /// (<see cref="FixtureAtCourt"/>). COST: nothing per frame; once a second, while school sport is on and the campus stands, a look at the day's fixtures (a handful of comparisons) and a
    /// distance test; the panel's words are made only while the player is within 40 m of the spot.
    /// </summary>
    public sealed partial class SchoolsDirector
    {
        private enum FixPhase
        {
            Pre = 0,      // the fixture on the panel, before the kick-off
            First = 1,    // the first half is a sitting on the game's panel
            Half = 2,     // half time: the talk is the player's to give
            Second = 3,   // the second half is a sitting
            Full = 4      // the final score is on the panel for a minute
        }

        private const float FixtureNear = 40f;   // m from the spot within which the panel's words are made
        private const float FullShown = 60f;     // real seconds the final score stays on the panel
        private const float NoteShown = 6f;      // real seconds a line about the game's own panel being busy stays
        private const int MarkFrom = 870;        // 14:30: the marker goes up on the spot and the player is told

        private static int _matchBit;                // the FixMask bit of the match the player has begun, 0 for none: the day's pass leaves it alone
        private readonly List<SportAttend> _wait = new List<SportAttend>(SportRules.AttendMost);
        private SchoolsGame.Fixture _fx;
        private FixPhase _phase;
        private SportAttend _match;              // the match under way (or just played)
        private SportResult _final;
        private Plan _plan;
        private int _talk = -1, _pick, _matchDay = -1, _toldKey = -1, _markKey = -1, _season, _firstHome, _firstAway;
        private float _fullUntil, _noteUntil;
        private string _markName, _note;

        /// <summary>True while the panel at the touchline or the court is up, or in the frame one of its buttons ran: the mod's own interact key stands aside.</summary>
        public static bool TakesInteractKey => Instance != null && Instance._fx != null && Instance._fx.TakesKey;

        /// <summary>
        /// The small public question for the court: true while a match is being played at Birchwood's court (a basketball match of a school of the player's, from the kick-off at 15:30
        /// to full time at 17:00 on its day, or one the player began and is still at) and the point (x, z) is on that court's ground. False with the option off, in a session, before
        /// the schools have loaded and for a point anywhere else. Cheap: a few comparisons and six pairings; asked on a press or a second's look, never per frame.
        /// </summary>
        public static bool FixtureAtCourt(float x, float z)
        {
            if (!Running || !_state.SportOn || SchoolsGame.InSession)
            {
                return false;
            }
            return SchoolGrounds.OnCourt(x, z) && SportRules.Playing(_state, SchoolsGame.Day, SchoolsGame.Minute, SchoolsGame.Year, _matchBit, Sport.Hoops);
        }

        // ---------------------------------------------------------------- once a second

        // The fixtures that wait for the player, the marker and the panel at the spot of the one on show, and what a half's end or a given-up match leaves.
        private void FixtureTick()
        {
            int day = SchoolsGame.Day, minute = SchoolsGame.Minute;
            bool on = _loaded && _state.SportOn && _campusStood && !SchoolsGame.InSession;
            if (_phase != FixPhase.Pre && (!on || _matchDay != day))
            {
                FixtureStop(on ? "the day is over" : "school sport or the campus is off");
            }
            if (!on)
            {
                _wait.Clear();
                _fx?.Close("school sport or the campus is off");
                return;
            }
            SportRules.Waiting(_state, day, SchoolsGame.Year, _wait);
            if ((_phase == FixPhase.First || _phase == FixPhase.Second) && (_fx == null || !_fx.Sitting))
            {
                FixtureEnded(0, false);   // the game's panel let the sitting go without a word: the half was not played
            }
            if (_phase == FixPhase.Half && minute >= SportRules.HalfTimeLimit && _state.TestDay != day)
            {
                FixtureStop("the player did not come back for the second half");
                Logger?.Info("Schools check (match): a match left at half time is given up and played by the rules: PASS.");
            }
            if (_phase == FixPhase.Full && Time.unscaledTime > _fullUntil)
            {
                _phase = FixPhase.Pre;
            }
            bool live = _phase == FixPhase.First || _phase == FixPhase.Half || _phase == FixPhase.Second;
            if (!live && _phase != FixPhase.Full && _wait.Count == 0)
            {
                _fx?.Close("no match waits");
                _markKey = -1;
                return;
            }
            if (!live && _phase != FixPhase.Full)
            {
                _pick = Math.Min(_pick, _wait.Count - 1);
                _match = _wait[_pick];
            }
            SportAttend a = _match;
            _season = SportRules.SeasonOf(day, SchoolsGame.Year);
            _fx = _fx ?? new SchoolsGame.Fixture(this, Logger, FxPlan, FxKick, FxNext, FxTalk, FixtureEnded);
            int key = day * 64 + (int)a.Sport * 16 + a.Home;
            if (key != _markKey)
            {
                _markKey = key;
                _markName = SchoolsText.Fill(SchoolsText.FxTitle, "school", SchoolsGame.Name(a.Home), "other", SchoolsGame.Name(a.Away));
            }
            bool skipping = SchoolsGame.Skipping;   // a trip's day passing: the touchline is not asked for, nor marked, until the player is back
            if (_phase == FixPhase.Pre && minute >= MarkFrom && _toldKey != day * 2 + (int)a.Sport && !skipping)
            {
                _toldKey = day * 2 + (int)a.Sport;
                if (minute < SportRules.FullTime)
                {
                    string[] words = SchoolsText.FxNoticeToday;
                    SchoolsGame.Tell(NotificationType.Info, words[(int)(SchoolRules.Hash(day, a.Home, 41 + (int)a.Sport) % (uint)words.Length)], "sport", SchoolsText.SportName(a.Sport),
                        "school", SchoolsGame.Name(a.Home), "other", SchoolsGame.Name(a.Away), "time", Clock(SportRules.KickOff), "full", Clock(SportRules.FullTime),
                        "place", SchoolsText.Fill(a.Sport == Sport.Soccer ? SchoolsText.FxPlaceSoccer : SchoolsText.FxPlaceHoops, "campus", SchoolsGame.Name(SchoolRules.CampusId)));
                }
            }
            SchoolGrounds.Spot(a.Sport, out float x, out float z);
            var spot = new Vector3(x, UptownLots.GroundY, z);
            bool marked = _phase != FixPhase.Full && minute >= MarkFrom && (live || minute < SportRules.FullTime) && !skipping;
            Vector3 p = SchoolsGame.Player;
            float dx = p.x - x, dz = p.z - z;
            if (!SchoolsGame.Outdoors || dx * dx + dz * dz > FixtureNear * FixtureNear)
            {
                _fx.Second(spot, _markName, marked, default(FixtureView));
                return;
            }
            FixtureView view = View(a, minute);
            _fx.Second(spot, _markName, marked, in view);
        }

        // What the panel says now: the fixture before the kick-off, half time, or the final score.
        private FixtureView View(SportAttend a, int minute)
        {
            string school = SchoolsGame.Name(a.Home), other = SchoolsGame.Name(a.Away);
            var v = new FixtureView { NextOn = _wait.Count > (_phase == FixPhase.Full ? 0 : 1) };
            switch (_phase)
            {
                case FixPhase.Half:
                case FixPhase.Second:
                    v.Mode = FixtureMode.Half;
                    v.Title = SchoolsText.Fill(SchoolsText.FxHalfTitle, "school", school, "other", other);
                    v.Left = SchoolsText.Fill(SchoolsText.FxHalf, "school", school, "other", other, "goals", _firstHome.ToString(Plain), "theirs", _firstAway.ToString(Plain));
                    v.Right = SchoolsText.T(SchoolsText.FxHalfPick);
                    break;
                case FixPhase.Full:
                    v.Mode = FixtureMode.Full;
                    v.Title = SchoolsText.Fill(SchoolsText.FxFullTitle, "school", school, "other", other);
                    v.Left = SchoolsText.Fill(SchoolsText.FxFull, "school", school, "other", other, "goals", _final.HomeGoals.ToString(Plain), "theirs", _final.AwayGoals.ToString(Plain),
                        "rank", SportRules.Position(_state, a.Home, a.Sport).ToString(Plain), "count", SchoolRules.Count.ToString(Plain));
                    int outcome = _final.HomeGoals.CompareTo(_final.AwayGoals);
                    string[] remarks = outcome > 0 ? SchoolsText.FxWin : outcome == 0 ? SchoolsText.FxDraw : SchoolsText.FxLoss;
                    v.Right = SchoolsText.T(remarks[(int)(SchoolRules.Hash(_final.Day, a.Home, 37 + (int)a.Sport) % (uint)remarks.Length)]);
                    break;
                default:
                    v.Mode = FixtureMode.Pre;
                    v.Title = _markName;
                    v.Left = SchoolsText.Fill(SchoolsText.FxPre, "sport", SchoolsText.SportName(a.Sport), "time", Clock(SportRules.KickOff),
                        "style", SchoolsText.PlanName(SportRules.Style(a.Away, a.Sport, _season)));
                    v.Right = Time.unscaledTime < _noteUntil && _note != null ? SchoolsText.T(_note)
                        : SchoolsText.Fill(SchoolsText.FxPlan, "plan", SchoolsText.PlanName(SportRules.PlanOf(_state, a.Sport)));
                    v.KickOn = SportRules.KickOffOpen(_state, a, minute);
                    break;
            }
            return v;
        }

        private static string Clock(int minuteOfDay) => SchoolsText.Clock(minuteOfDay);

        // ---------------------------------------------------------------- the panel's presses

        // Change plan: the next of attack, control and counter, kept for the next kick-off of that sport.
        private void FxPlan()
        {
            if (_phase != FixPhase.Pre || _wait.Count == 0)
            {
                return;
            }
            SportRules.CyclePlan(_state, _wait[Math.Min(_pick, _wait.Count - 1)].Sport);
            Written();
            FixtureTick();
        }

        // Next fixture: the panel shows the player's other match of the day (or, after the final score, the one that is left).
        private void FxNext()
        {
            if (_phase == FixPhase.Full)
            {
                _phase = FixPhase.Pre;
                _pick = 0;
            }
            else if (_phase == FixPhase.Pre && _wait.Count > 1)
            {
                _pick = (_pick + 1) % _wait.Count;
            }
            FixtureTick();
        }

        // Kick off: the first half is offered on the game's activity panel; nothing is held until it is.
        private void FxKick()
        {
            int minute = SchoolsGame.Minute;
            if (_phase != FixPhase.Pre || _wait.Count == 0 || SchoolsGame.InSession)
            {
                return;
            }
            SportAttend a = _wait[Math.Min(_pick, _wait.Count - 1)];
            if (!SportRules.KickOffOpen(_state, a, minute))
            {
                return;
            }
            _match = a;
            _matchDay = a.Day;
            _season = SportRules.SeasonOf(a.Day, SchoolsGame.Year);
            _plan = SportRules.PlanOf(_state, a.Sport);
            _talk = -1;
            SportResult first = SportRules.Attended(_state, a, _season, _plan, -1);   // the first half does not depend on the talk
            _firstHome = first.HomeFirst;
            _firstAway = first.AwayFirst;
            _matchBit = SportRules.Bit(a.Sport, a.Slot);
            _phase = FixPhase.First;
            _sportKey = 0;
            if (!Sit(false))
            {
                Release(FixPhase.Pre);
                Hint(SchoolsText.FxBusy);
                return;
            }
            Logger?.Info("Schools check (match): " + SchoolsGame.Name(a.Home) + " v " + SchoolsGame.Name(a.Away) + " (" + a.Sport + ") kicks off at " + Clock(minute) + ", plan " + _plan
                         + ", their style "
                         + SportRules.Style(a.Away, a.Sport, _season) + ": PASS.");
        }

        // The talk at half time: the second half is offered the same way.
        private void FxTalk(int talk)
        {
            if (_phase != FixPhase.Half)
            {
                return;
            }
            int before = _talk;
            _talk = talk;
            _phase = FixPhase.Second;
            if (!Sit(true))
            {
                _talk = before;   // the talk counts only for a half that is played
                _phase = FixPhase.Half;
                Hint(SchoolsText.FxBusy);
            }
        }

        // A half offered on the game's panel with its lines; false when the game's panel is busy.
        private bool Sit(bool second)
        {
            SportAttend a = _match;
            string school = SchoolsGame.Name(a.Home), other = SchoolsGame.Name(a.Away);
            string[] facts =
            {
                SchoolsText.Fill(SchoolsText.FxFactStyle, "style", SchoolsText.PlanName(SportRules.Style(a.Away, a.Sport, _season))),
                SchoolsText.Fill(SchoolsText.FxFactPlan, "plan", SchoolsText.PlanName(_plan)),
                second ? SchoolsText.Fill(SchoolsText.FxFactTalk, "talk", SchoolsText.TalkName(_talk)) : SchoolsText.Fill(SchoolsText.FxFactScore, "school", school, "other", other)
            };
            return _fx.Sit(SchoolsText.Fill(second ? SchoolsText.FxSitSecond : SchoolsText.FxSitFirst, "school", school, "other", other), SportRules.HalfMinutes(a.Sport), facts);
        }

        // A half's sitting is over: whole, the match goes on (half time, or the final whistle); stopped early, nothing is recorded and it waits for another go.
        private void FixtureEnded(int minutes, bool whole)
        {
            try
            {
                if (_phase == FixPhase.First)
                {
                    if (whole)
                    {
                        _phase = FixPhase.Half;
                        Logger?.Info("Schools check (match): half time, " + SchoolsGame.Name(_match.Home) + " " + _firstHome + ", " + SchoolsGame.Name(_match.Away) + " " + _firstAway + ": PASS.");
                    }
                    else
                    {
                        Release(FixPhase.Pre);
                    }
                }
                else if (_phase == FixPhase.Second)
                {
                    if (whole)
                    {
                        FullTime();
                    }
                    else
                    {
                        _phase = FixPhase.Half;
                    }
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                FixtureStop("a fault at the final whistle");
            }
        }

        // The final whistle: the match as the player played it, entered by the rules' own function, and told as every match of theirs is.
        private void FullTime()
        {
            SportAttend a = _match;
            SportResult r = SportRules.Enter(_state, SportRules.Attended(_state, a, _season, _plan, _talk), a.Slot);
            _final = r;
            _matchBit = 0;
            _sportKey = 0;
            _phase = FixPhase.Full;
            _fullUntil = Time.unscaledTime + FullShown;
            Written();
            TellMatch(r);
            Logger?.Info("Schools check (match): full time, " + SchoolsGame.Name(r.Home) + " " + r.HomeGoals + ", " + SchoolsGame.Name(r.Away) + " " + r.AwayGoals + " (" + r.Sport + ", plan "
                         + _plan + ", talk "
                         + (Talk)_talk + ", the sport name " + SchoolsText.Signed(r.HomeName) + "), entered once in the league: PASS.");
        }

        // A match let go: nothing is held, the day's pass plays it by the rules once the match time is past.
        private void Release(FixPhase to)
        {
            _matchBit = 0;
            _sportKey = 0;
            _phase = to;
        }

        private void Hint(string key)
        {
            _note = key;
            _noteUntil = Time.unscaledTime + NoteShown;
        }

        /// <summary>Everything of the player's match put away: the game's panel, the marker and a half's sitting, nothing held. Safe at any time.</summary>
        private void FixtureStop(string why)
        {
            _fx?.Close(why);
            _matchBit = 0;
            _sportKey = 0;
            _phase = FixPhase.Pre;
            _pick = 0;
            _markKey = -1;
        }

        // ---------------------------------------------------------------- the test

        private static int _testSport = -1;   // the sport the last press of the test took

        /// <summary>
        /// "Schools: a match at the field now": today made a fixture day for soccer (or basketball) with the kick-off open, a match of one of the player's schools waiting, and the player taken
        /// to the touchline (or the court's side) so the panel can be pressed. Refused with a notice when school sport is off, or none of the player's schools has a match against another.
        /// </summary>
        public static void TestMatch()
        {
            const string test = "Schools match";
            try
            {
                if (Refused(test, true))
                {
                    return;
                }
                SyncSport();
                if (!_state.SportOn)
                {
                    TestRefusals.TellKey(Logger, test, SchoolsText.TestSportOff, "school sport is off in the options");
                    return;
                }
                if (SchoolsGame.InSession)
                {
                    TestRefusals.TellKey(Logger, test, SchoolsText.NoticeSession, "a Going Public session plays every match by the rules");
                    return;
                }
                if (SchoolRules.Held(_state, SchoolOwner.Player) == 0)
                {
                    TestRefusals.TellKey(Logger, test, SchoolsText.TestNoOwned, "the player runs no school");
                    return;
                }
                BeforeTest();
                int day = SchoolsGame.Day, year = SchoolsGame.Year;
                SchoolsDirector d = Instance;
                d.FixtureStop("a test");
                SportRules.Pass(_state, day, year, false, null, null);   // today is the sport's day as far as it goes, so the fixtures' record is today's
                int waiting = 0;
                Sport sport = Sport.Soccer;
                for (int k = 0; k < SportRules.SportCount && waiting == 0; k++)
                {
                    int sp = (_testSport + 1 + k) % SportRules.SportCount;   // each press starts with the other sport, so both sides can be tried
                    sport = (Sport)sp;
                    _state.TestDay = day;
                    _state.TestSport = sp;
                    waiting = SportRules.Waiting(_state, day, year, d._wait);
                }
                if (waiting == 0)
                {
                    _state.TestDay = 0;
                    _state.TestSport = -1;
                    Done("Schools check (match): none of the player's schools has a match against another school today", false, SchoolsText.T(SchoolsText.TestMatch));
                    return;
                }
                _testSport = (int)sport;
                SportAttend a = d._wait[0];
                _matchWords = SchoolsGame.Name(a.Home) + " v " + SchoolsGame.Name(a.Away) + " (" + sport + ", " + waiting + " waiting)";
                _takeKind = sport == Sport.Soccer ? 1 : 2;
                d._toldKey = -1;
                if (!TakeNow())
                {
                    _takeUntil = Time.unscaledTime + TakeWait;
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}
