using System;
using BAModAPI;
using Buildings;
using Helpers;
using PlayerActivity;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.GameUi;
using UI.Elements;
using UnityEngine;

namespace RealLifeOverhaul.Schools
{
    /// <summary>What the touchline panel is saying: the fixture before the kick-off, half time with the talk to give, or the final score.</summary>
    internal enum FixtureMode
    {
        Pre = 0,
        Half = 1,
        Full = 2
    }

    /// <summary>The touchline panel's words and which of its buttons work, made by the director once a second and handed to <see cref="SchoolsGame.Fixture"/>.</summary>
    internal struct FixtureView
    {
        public FixtureMode Mode;
        public string Title, Left, Right;
        public bool KickOn;       // before the kick-off: its button works (the window is open)
        public bool NextOn;       // another fixture of the player's waits: its button is shown
    }

    internal static partial class SchoolsGame
    {
        /// <summary>
        /// The player's match at the touchline or the court's side, as the game sees it: its destination marker on the spot, the game's own panel there while the player stands at it on
        /// foot with nothing else open, and each half as a sitting on the game's own activity panel (<see cref="ShiftSkip"/>, with its skip and fast forward) that passes the game's clock.
        /// The director tells it what to say once a second and answers its presses; it holds no rule and no state of the match. Everything is put away on every path (<see cref="Close"/>).
        /// COST: nothing per frame; once a second a distance test and, when the words change, the panel's lines; no search of objects, the spots are fixed numbers.
        /// </summary>
        internal sealed class Fixture : ISkippableShift
        {
            private const float Reach = 3.5f;   // m from the spot the panel shows within

            private readonly MonoBehaviour _host;
            private readonly DoorPanel _door;
            private readonly GuideMark _mark = new GuideMark("a school match");
            private readonly Action _onPlan, _onKick, _onNext, _onHold, _onPush, _onEncourage;
            private readonly Action<int, bool> _ended;
            private ShiftSkip _skip;
            private string _title = string.Empty;
            private string[] _facts = new string[0];
            private int _minutes;

            internal Fixture(MonoBehaviour host, IModLogger logger, Action plan, Action kick, Action next, Action<int> talk, Action<int, bool> ended)
            {
                _host = host;
                _ended = ended;
                _door = new DoorPanel(logger, "Schools check (touchline panel)");
                _onPlan = _door.Press(plan);
                _onKick = _door.Press(kick);
                _onNext = _door.Press(next);
                _onHold = _door.Press(() => talk((int)Talk.Hold));
                _onPush = _door.Press(() => talk((int)Talk.Push));
                _onEncourage = _door.Press(() => talk((int)Talk.Encourage));
                _mark.Keep(host);   // goes with the director, or when the guard stops it
            }

            /// <summary>True while the panel is up, and in the frame one of its buttons ran: the mod's own interact key stands aside.</summary>
            internal bool TakesKey => _door.TakesKey;

            /// <summary>
            /// True while a half is a sitting on the game's activity panel (its offer or its clock still there). A sitting the game's panel dropped without a word, or that is over, is
            /// settled and let go here, once (a half it had begun reports what the clock passed through <see cref="ISkippableShift.SkipEnded"/>), and the answer is false.
            /// </summary>
            internal bool Sitting
            {
                get
                {
                    if (_skip == null)
                    {
                        return false;
                    }
                    if (_skip.Open && _skip.Shown)
                    {
                        return true;
                    }
                    ShiftSkip dropped = _skip;
                    _skip = null;
                    dropped.Close(true);
                    return false;
                }
            }

            /// <summary>True while the panel is up.</summary>
            internal bool Up => _door.Up;

            /// <summary>
            /// Once a second while a match waits or is under way: the marker on the spot while <paramref name="marked"/>, and the panel there with these words while the player stands at it
            /// on foot with nothing else open. Returns true when the player is at the spot (whether or not the game gave the panel).
            /// </summary>
            internal bool Second(Vector3 spot, string markName, bool marked, in FixtureView view)
            {
                if (!Sitting)
                {
                    _skip = null;   // over, or dropped by the game's panel (Sitting has settled it)
                }
                if (marked)
                {
                    _mark.Show(spot + Vector3.up * 1.4f, markName);
                }
                else
                {
                    _mark.Hide();
                }
                PlayerController player = PlayerHelper.PlayerController;
                Vector3 at = player != null ? player.transform.position : Vector3.zero;
                Vector3 offset = spot - at;
                bool near = player != null && offset.y > -2f && offset.y < 2f && offset.x * offset.x + offset.z * offset.z < Reach * Reach;
                bool free = near && !BuildingManager.IsInsideBuilding && !PlayerHelper.IsUsingVehicle && !ThirdPersonCamera.IsUiOpen() && !PlayerActivityUI.IsPanelOpen
                            && !JobDirector.TakesInteractKey && !CareersDirector.TakesInteractKey && _skip == null;
                if (!free)
                {
                    _door.Hide(near ? "something else is open" : "the player left the spot");
                    return near;
                }
                WorldPanel panel = _door.Panel;
                panel.Lines(view.Title, view.Left, view.Right, WorldPanel.White());
                switch (view.Mode)
                {
                    case FixtureMode.Pre:
                        panel.Button(0, SchoolsText.FxButtonPlan, _onPlan, true, false);
                        panel.Button(1, SchoolsText.FxButtonKick, _onKick, view.KickOn, true);
                        panel.Button(2, view.NextOn ? SchoolsText.FxButtonNext : null, view.NextOn ? _onNext : null, true, false);
                        panel.Button(3, null, null, false, false);
                        break;
                    case FixtureMode.Half:
                        panel.Button(0, SchoolsText.FxButtonHold, _onHold, true, true);
                        panel.Button(1, SchoolsText.FxButtonPush, _onPush, true, true);
                        panel.Button(2, SchoolsText.FxButtonEncourage, _onEncourage, true, true);
                        panel.Button(3, null, null, false, false);
                        break;
                    default:
                        panel.Button(0, view.NextOn ? SchoolsText.FxButtonNext : null, view.NextOn ? _onNext : null, true, true);
                        panel.Button(1, null, null, false, false);
                        panel.Button(2, null, null, false, false);
                        panel.Button(3, null, null, false, false);
                        break;
                }
                _door.Show(spot, at, 1.4f, null);
                return true;
            }

            /// <summary>The panel taken down (the marker stays); safe at any time.</summary>
            internal void HidePanel(string why) => _door.Hide(why);

            /// <summary>
            /// A half offered on the game's activity panel: <paramref name="minutes"/> of game time, with these lines before it starts. False when the game's panel is busy or its time machine
            /// runs (nothing was begun).
            /// </summary>
            internal bool Sit(string title, int minutes, string[] facts)
            {
                _title = title;
                _minutes = Math.Max(1, minutes);
                _facts = facts ?? new string[0];
                _door.Hide("a half is under way");
                _skip = ShiftSkip.Offer(_host, this);
                return _skip != null;
            }

            /// <summary>Everything put away: the panel, the marker and a half's sitting (not settled: the director has reset its own state). Safe at any time.</summary>
            internal void Close(string why)
            {
                _door.Hide(why);
                _mark.Hide();
                if (_skip != null)
                {
                    ShiftSkip skip = _skip;
                    _skip = null;
                    skip.Close();
                }
            }

            string ISkippableShift.SkipTitle => _title;

            int ISkippableShift.SkipMinutes => _minutes;

            LabelInfo[] ISkippableShift.SkipLabels()
            {
                var labels = new LabelInfo[_facts.Length];
                for (int i = 0; i < labels.Length; i++)
                {
                    labels[i] = DeskGame.Label(_facts[i], i == labels.Length - 1 ? 1 : 0);
                }
                return labels;
            }

            void ISkippableShift.SkipStarted()
            {
            }

            void ISkippableShift.SkipWorked(int minutes)
            {
            }

            void ISkippableShift.SkipEnded(int minutes, bool whole)
            {
                _skip = null;
                _ended?.Invoke(minutes, whole);   // stopped early, nothing is recorded and the match waits for another go
            }
        }
    }
}
