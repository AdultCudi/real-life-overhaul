using System;
using System.Collections;
using BigAmbitions.DayNightCycle;
using PlayerActivity;
using RealLifeOverhaul.FitOut;
using UI.Elements;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// A working day of a professional job at the player's own desk on the game's work panel, as WorkActivity is to the game's
    /// own job: its labels, Start working or Work late, the walk and the pose; the minutes are the director's to settle.
    /// </summary>
    internal sealed class DeskWork : IPlayerActivity
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("careers_study", "DeskWork", typeof(DeskWork));   // the game's calls of it (Core/Guard)

        private readonly CareersDirector _director;
        private readonly EmployeeStationController _station;   // the game's station; or null, and
        private readonly FitDesk _desk;                         // ...a fitted desk of the mod's
        private readonly LabelInfo _title;
        private readonly LabelInfo[] _labels;
        private readonly bool _canStart, _canLate;
        private ButtonInfo[] _offer, _stop;
        private Sitting _sitting;
        private PlayerActivityState _state = PlayerActivityState.NotStarted;
        private PlayerActivityState _before = PlayerActivityState.NotStarted;
        private int _length;
        private ClassTally _tally = new ClassTally(1);          // the minutes worked: the game's clock's from the desk on, counted once (see ClassTally)
        private int _whole;                                     // the minutes the day's sitting asked for: the whole rest of the day
        private int _hours;                                     // the hours chosen to stay on the slider before it starts; 0: the whole rest
        private bool _late;                                     // begun as overtime
        private int _plan;                                      // the minutes a day begun now would run (CareersDirector.DeskPlan), looked at...
        private float _planAt = -1f;                            // ...twice a second while the panel asks
        private bool _pressed;                                  // Start working or Work late pressed: on its way from the next frame
        private bool _seated;                                   // at a desk, on its chair (else on their feet at the station)...
        private Vector3 _stood;                                 // ...and where they stood before sitting, to stand up on
        private float _nextType;
        private int _orderFrame = -1;                           // the frame the walk order to the desk was given in (DeskGame.SetOffSeen)

        public DeskWork(CareersDirector director, EmployeeStationController station, FitDesk desk, string title, LabelInfo[] labels, bool canStart, bool canLate)
        {
            _director = director;
            _station = station;
            _desk = desk;
            _title = DeskGame.Label(title, 0);
            _labels = labels;
            _canStart = canStart;
            _canLate = canLate;
        }

        /// <summary>True from the click until it is over, whichever way.</summary>
        public bool Open => _state != PlayerActivityState.Finished;

        /// <summary>The station it is at (null for a fitted desk).</summary>
        public EmployeeStationController Station => _station;

        /// <summary>The fitted desk it is at (null for a station).</summary>
        public FitDesk Desk => _desk;

        /// <summary>A working day (not overtime): before it starts, one that can start now; after, the one begun.</summary>
        internal bool Day => _pressed ? !_late : _canStart;

        /// <summary>Minutes worked so far, and the minutes it runs (the hours chosen, or the rest of the day).</summary>
        internal int Done => _tally.Done;

        internal int Length => _length;

        /// <summary>The most whole hours a day begun now could run (its last hour may be a part): the slider's right end.</summary>
        internal int MostHours => Math.Max(1, (Plan() + 59) / 60);

        /// <summary>The minutes the day would run as the slider stands: the hours chosen, never past the end of the day.</summary>
        internal int ChosenMinutes => _hours > 0 ? Math.Min(Plan(), _hours * 60) : Plan();

        // The minutes a working day begun now would run; looked at twice a second, as the clock stands while the panel waits.
        private int Plan()
        {
            if (_planAt < 0f || Time.unscaledTime - _planAt > 0.5f)
            {
                _planAt = Time.unscaledTime;
                _plan = _director != null ? _director.DeskPlan() : 0;
            }
            return _plan;
        }

        private void StartDay() => Begin(false);

        private void StartLate() => Begin(true);

        private void Begin(bool late)
        {
            if (_pressed || _state != PlayerActivityState.NotStarted)
            {
                return;
            }
            if (SaveGameManager.Current == null || SaveGameManager.Current.Energy <= 0f)
            {
                Notifications.ShowInsufficientEnergy();
                return;
            }
            string why = _director.DeskBegin(late, this, out Sitting sitting);
            if (why != null)
            {
                CareersDirector.Say(NotificationType.Warning, why);
                return;
            }
            _pressed = true;
            _sitting = sitting;
            _length = Math.Max(1, sitting.SkipMinutes);
            _whole = _length;
            _late = late;
            if (!late && _hours > 0 && _hours * 60 < _length)
            {
                _length = _hours * 60;   // the hours chosen: it ends early, settled as a part of the day as Stop working would
            }
            _tally = new ClassTally(_length);
            _director.StartCoroutine(Guard.Routine(Walk()));
        }

        // Set off as the game's activities are ("Setting off" in docs/features/careers.md), then the last step to the station.
        private IEnumerator Walk()
        {
            yield return null;
            if (_state != PlayerActivityState.NotStarted)
            {
                yield break;   // cancelled meanwhile
            }
            _state = PlayerActivityState.MovingTowardsActivity;
            yield return null;
            if (_state != PlayerActivityState.MovingTowardsActivity)
            {
                yield break;
            }
            _orderFrame = Time.frameCount;
            bool going = _station != null ? DeskGame.WalkTo(_station, Arrived) : _desk != null && DeskGame.WalkTo(_desk, Arrived);
            if (!going)
            {
                End(true, true);
            }
        }

        private void Arrived()
        {
            if (_state != PlayerActivityState.MovingTowardsActivity)
            {
                return;
            }
            try
            {
                Transform seat = _desk != null ? _desk.Seat : DeskGame.SeatOf(_station);
                bool seated = seat != null;
                _seated = seated;   // how End stands them up, once begun
                // a till, a counter (no seat): on their feet at it, as the game's own job
                if (!(seated ? DeskGame.SitOn(seat, _station, out _stood) : DeskGame.SitAt(_station)))
                {
                    End(true, false);   // never at work: DeskGame gave the player back free to walk and said why, and the day's sitting is let go
                    return;
                }
                _state = PlayerActivityState.Started;   // at once: every way out from here stands the player up (End); the game's panel makes it Running on its next frame
                _tally.Begin(CareersGame.Clock);   // the minutes are the clock's from here, a skip's included; begun with the state, so every way out settles it
                if (seated)
                {
                    _nextType = Time.time + UnityEngine.Random.Range(0f, 6f);
                    if (_desk != null)
                    {
                        DeskScreens.OnDesk(_desk.Desk, "the player at their desk");   // a fitted desk is a copy of the game's furniture: its monitors are lit here (a station's by DeskGame.SitOn)
                    }
                }
                _sitting.SkipStarted();
                DeskGame.SetOffSeen("the work desk", true, _orderFrame);
            }
            catch (Exception e)
            {
                CareersDirector.Logger?.Error(e);
                if (_state == PlayerActivityState.MovingTowardsActivity)
                {
                    End(true, false);   // a fault before the seat: nothing held, nothing left on its way
                }
            }
        }

        private void Cancel()
        {
            if (_state == PlayerActivityState.NotStarted)
            {
                End(true, false);   // pressed already: the day's sitting is let go with nothing counted
            }
        }

        public bool RequiresEnergy() => false;

        public bool BlocksAutoSave() => true;

        public PlayerActivityState GetState()
        {
            if (FrameGuard.Off)
            {
                return Guard.Ended(this);   // its feature is off: ended as its Finish ends it, and the panel closes
            }
            try
            {
                return _state;
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
                return Guard.Ended(this);
            }
        }

        public PlayerActivityState GetStateBeforeFinishing() => _before;

        public void ChangeState(PlayerActivityState state)
        {
            try
            {
                if (state == PlayerActivityState.Finished)
                {
                    End(true, true);   // however the panel ends it: the minutes worked settled once, and the player stood up
                    return;
                }
                if (_state == PlayerActivityState.MovingTowardsActivity && state == PlayerActivityState.NotStarted)
                {
                    DeskGame.SetOffSeen("the work desk", false, _orderFrame);
                    End(true, false);   // the game's panel called the walk off for a click elsewhere and let it go: the player walks there
                    return;
                }
                if (_state != PlayerActivityState.Finished)
                {
                    _state = state;
                }
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        public void Perform(int minutes)
        {
            if (FrameGuard.Off)
            {
                return;
            }
            try
            {
                if (_state != PlayerActivityState.Running)
                {
                    return;
                }
                bool over = _tally.Add(minutes, CareersGame.Clock);
                _sitting?.SkipWorked(_tally.Done);
                if (over)
                {
                    Finish();
                }
                else if (_seated && Time.time >= _nextType)
                {
                    DeskGame.Type();
                    _nextType = Time.time + UnityEngine.Random.Range(5f, 10f);
                }
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        /// <summary>Over: by the end of the time, Stop working, the game calling it off. The minutes worked are settled.</summary>
        public void Finish()
        {
            try
            {
                End(true, true);
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        /// <summary>The job is stopping for a reason of its own (it ended, the part was switched off): over, and nothing more is said to it.</summary>
        public void Close()
        {
            try
            {
                UI.UIs uis = InstanceBehavior<UI.UIs>.Instance;
                if (_state == PlayerActivityState.Running && uis != null && uis.timeMachine != null && uis.timeMachine.isRunning)
                {
                    uis.timeMachine.CancelTimeMachine();   // the game's panel then finishes the activity itself
                }
            }
            catch (Exception e)
            {
                CareersDirector.Logger?.Error(e);
            }
            End(false, true);
        }

        // Every way out. settle: the minutes go to the director (else it has let the sitting go); walking: the walk is called off here.
        private void End(bool settle, bool walking)
        {
            if (_state == PlayerActivityState.Finished)
            {
                return;
            }
            PlayerActivityState was = _state;
            _before = was;
            _state = PlayerActivityState.Finished;   // first: whatever the game's calls below do, nothing here runs twice
            bool begun = was == PlayerActivityState.Started || was == PlayerActivityState.Running;
            try
            {
                if (was == PlayerActivityState.MovingTowardsActivity && walking)
                {
                    DeskGame.StopWalking();
                }
                else if (begun && _seated)
                {
                    DeskGame.StandUp(_desk != null ? _desk.Stand : _stood, _station);
                    if (_desk != null)
                    {
                        DeskScreens.OffDesk(_desk.Desk, "the player at their desk");   // dark again, on every way out
                    }
                }
                else if (begun)
                {
                    DeskGame.StandFrom(_station);
                }
            }
            catch (Exception e)
            {
                CareersDirector.Logger?.Error(e);
            }
            Sitting sitting = _sitting;
            _sitting = null;
            if (sitting == null)
            {
                return;
            }
            if (!settle)
            {
                if (begun)
                {
                    CareersGame.Tiring(false);
                }
                return;
            }
            if (!begun)
            {
                sitting.CalledOff();   // pressed, but never at work: nothing counted, nothing said
                return;
            }
            if (_tally.Settle(CareersGame.Clock, out int minutes, out _) == TallyEnd.Counted)
            {
                sitting.SkipEnded(minutes, minutes >= _whole);   // whole only for the whole rest of the day, not the hours chosen
            }
        }

        public LabelInfo GetHeadlineLabel()
        {
            if (FrameGuard.Off)
            {
                return Guard.Blank();
            }
            try
            {
                return _sitting != null && _state != PlayerActivityState.NotStarted ? DeskGame.Label(_sitting.SkipTitle, 0) : _title;
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, Guard.Blank());
            }
        }

        public LabelInfo[] GetLabels()
        {
            return _state == PlayerActivityState.NotStarted ? _labels : null;
        }

        public ButtonInfo[] GetButtons()
        {
            if (FrameGuard.Off)
            {
                return (ButtonInfo[])null;
            }
            try
            {
                switch (_state)
                {
                    case PlayerActivityState.NotStarted:
                        if (_offer == null)
                        {
                            int n = 1 + (_canStart ? 1 : 0) + (_canLate ? 1 : 0), k = 0;
                            _offer = new ButtonInfo[n];
                            _offer[k++] = new ButtonInfo("CancelRealLifeWork", "common_cancel", "gray", Guard.Way(Cancel), PlayerAction.Cancel);
                            if (_canStart)
                            {
                                _offer[k++] = new ButtonInfo("StartRealLifeWork", "workui_start", "blue", Guard.Wrap(StartDay), PlayerAction.Confirm);
                            }
                            if (_canLate)
                            {
                                PlayerAction key = _canStart ? PlayerAction.SecondaryInteract : PlayerAction.Confirm;   // beside Start, the other key
                                // named Start: in a Going Public session the panel is hidden and only a button so named is pressed (ClassPlayRules.SessionPick)
                                _offer[k] = new ButtonInfo("StartLateRealLifeWork", "reallife_life_button_late", "blue", Guard.Wrap(StartLate), key);
                            }
                        }
                        return _offer;
                    case PlayerActivityState.Running:
                        return _stop ?? (_stop = new[] { new ButtonInfo("StopRealLifeWork", "workui_stop", "gray", Guard.Way(Finish), PlayerAction.Cancel) });
                    default:
                        return null;
                }
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, (ButtonInfo[])null);
            }
        }

        public bool HasFastForward() => _state == PlayerActivityState.Running;

        public bool HasTimeMachine() => _state == PlayerActivityState.Running;

        public int GetRemainingMinutesForTimeMachine()
        {
            if (FrameGuard.Off)
            {
                return 0;
            }
            try
            {
                return _tally.Left;
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, 0);
            }
        }

        public Timestamp GetTimeMachineGoal()
        {
            if (FrameGuard.Off)
            {
                return TimeHelper.Now();
            }
            try
            {
                return TimeHelper.Now().AddMinutes(GetRemainingMinutesForTimeMachine());
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, TimeHelper.Now());
            }
        }

        public bool HasProgressBar() => _state == PlayerActivityState.Running;

        public float GetProgressBarPercentageValue()
        {
            if (FrameGuard.Off)
            {
                return 0f;
            }
            try
            {
                return 100f * _tally.Done / _tally.Length;
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, 0f);
            }
        }

        public (string key, object arguments) GetProgressBarLabel()
        {
            if (FrameGuard.Off)
            {
                return (string.Empty, (object)null);
            }
            try
            {
                int left = _tally.Left;
                return ("playeractivityui_time_remaining", new { hours = left / 60, minutes = left % 60 });
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, (string.Empty, (object)null));
            }
        }

        // How long to stay, in hours, before a working day starts: from one hour to the rest of the day (the panel's slider with
        // its keys and their repeat, or the kit's). Overtime keeps its own length.
        public bool HasSlider()
        {
            if (FrameGuard.Off)
            {
                return false;
            }
            try
            {
                return _state == PlayerActivityState.NotStarted && !_pressed && _canStart && MostHours >= 2;
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, false);
            }
        }

        public int GetMinSliderValue() => 1;

        public int GetMaxSliderValue()
        {
            try
            {
                return MostHours;
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, 1);
            }
        }

        public float GetCurrentSliderValue()
        {
            try
            {
                return _hours > 0 ? Math.Min(_hours, MostHours) : MostHours;
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, 1f);
            }
        }

        public void OnSliderValueChanged(int value)
        {
            try
            {
                _hours = value >= MostHours ? 0 : Math.Max(1, value);   // the right end is the whole rest of the day, its part hour too
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        public (string key, object arguments) GetSliderInfo()
        {
            if (FrameGuard.Off)
            {
                return (null, null);
            }
            try
            {
                return HasSlider() ? ("common_hours", (object)new { hours = (int)GetCurrentSliderValue() }) : (null, null);
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, (string.Empty, (object)null));
            }
        }
    }
}
