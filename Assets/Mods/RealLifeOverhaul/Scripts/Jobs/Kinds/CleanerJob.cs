using System;
using BigAmbitions.Characters;
using Helpers;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Contract cleaner: clean the floor of an open business near the player, not theirs, to 100 % the game's own way, with
    /// its dirt (<see cref="JobDirt"/>) and its mop (<see cref="JobMop"/>), inside that one building (<see cref="WorksInside"/>).
    /// Pay follows the share of the dirt taken off; half is a shift done. Without the game's dirt the mod's spills stand in;
    /// the rest of the floor can be left to the game's clock (<see cref="ShiftClock"/>). In the cleaner's uniform.
    /// </summary>
    public sealed partial class CleanerJob : Job, IClockedShift
    {
        private enum Step { ToClient, Floor, Mopping }
        private enum Mode { Undecided, Game, Spills }

        private const float Debounce = 0.7f;           // seconds after a mopping in which Let time pass does nothing
        private const float PanelUp = 1.6f;            // metres over the door
        private const float PanelOver = 2.1f;          // ...and over the player
        private const float Settle = 0.6f;             // seconds after going in for the shop to finish arriving round the player
        private const string ButtonEnter = "reallife_job_button_enter";
        private const string ButtonMop = "reallife_job_cleaner_button_mop";
        private const string ButtonTake = "reallife_job_cleaner_button_take";
        private const string ButtonSkip = "reallife_job_button_skip";

        private const float ClientMin = 15f;           // metres from the player
        private const float ClientMax = 260f;          // metres
        private const float DoorReach = 3.2f;          // metres
        private const float Seconds = 330f;            // seconds for the whole floor, the walk there included
        private const float SecondsPerMetre = 0.5f;    // seconds a metre more for a client further off
        private const float Spotless = DirtRules.Spotless;   // the game's cleanliness at which a floor shows no dirt
        private const float RedoShare = 0.3f;          // share of the dirtied cells a difficult client has put back
        private const float RedoStrength = 0.8f;       // ...at this share of the dirt they had
        private const float Half = 0.5f;               // share of the floor at which a shift is done rather than failed
        private const string MopClip = "mop_floor";

        /// <summary>Whether a floor could be offered here: the same search the job makes. The reason as a key when not.</summary>
        public static bool CanBegin(Vector3 from, JobDef def, int units, out string why)
        {
            return JobSites.Probe(from, def, units, ClientMin, ClientMax, Seconds, SecondsPerMetre, JobSites.AnyClient, null, out why);
        }

        private static readonly string[] PercentText = new string[101];

        private readonly JobDef _def = JobCatalogue.Find(JobCatalogue.Cleaner);
        private readonly JobPanel _panel;
        private readonly JobDirt _dirt = new JobDirt();
        private JobMop _mop;
        private ShiftFigures _figures;
        private ShiftClock _clock;
        private Action _onSave;

        private Step _step;
        private Mode _mode;
        private DoorSpot _client;
        private string _clientName;
        private int _units;            // the fee is this many units' pay at 100 %
        private float _endsAt;
        private System.Random _dice;
        private float _start;          // the game's cleanliness when the dirt was laid
        private float _clean;          // ...and the last reading of it
        private int _pct = -1;         // ...as the whole number on the panel
        private int _clockUnits;       // units of the floor the clock did
        private int _leftAtClock;      // units that were left when the clock began
        private int _clockPay;         // what the clock was paid
        private float _mopOver = -10f;
        private float _arriveAt;
        private bool _arrived;
        private bool _autoMop;        // hand the mop over as soon as the hands are empty
        private bool _wasCleaning;
        private bool _wasInside;
        private bool _paid;
        private bool _redone;          // the difficult client has had their say
        private bool _dressed;
        private int _hint = -1;
        private int _shownSeconds = int.MinValue;
        private string _panelDoor;
        private string _panelHands;
        private string _panelClean;
        private string _panelTarget;
        private string _objClock;
        private string _doorLabel;

        public CleanerJob()
        {
            _panel = new JobPanel("cleaner panel", Act, OfferSkip);
        }

        public override JobDef Def => _def;

        public override bool PassingTime => _clock != null && _clock.Working;

        public override bool OwnsInteractKey => _panel.Up;

        int IClockedShift.ClockLeft => LeftUnits();

        float IClockedShift.ClockPay => UnitPay();

        public override bool QuitIsFailure => TotalShare < Half;

        public override bool WorksInside(Buildings.Building building)
        {
            return _client.Building != null && GameRegistrations.Same(_client.Building.building, building);
        }

        private float GameShare => _start >= Spotless ? 1f : Mathf.Clamp01((_clean - _start) / (Spotless - _start));

        /// <summary>The share of the dirt that has been taken off, by hand and by the clock: 0 to 1.</summary>
        private float TotalShare => _mode == Mode.Game ? GameShare : Mathf.Clamp01(_mopped / (float)_units);

        /// <summary>The share done by hand: what the player is paid for at the end (the clock was paid as it went).</summary>
        private float HandShare => Mathf.Max(0f, TotalShare - _clockUnits / (float)_units);

        /// <summary>Units still to do; part of a unit counts as a whole one.</summary>
        private int LeftUnits()
        {
            return Mathf.Clamp(_units - Mathf.FloorToInt(TotalShare * _units + 0.001f), 0, _units);
        }

        private static string Percent(int value)
        {
            return PercentText[value] ?? (PercentText[value] = value.ToString() + "%");
        }

        // The game's cleanliness is a whole number, read while the dirt is on the registration.
        private void ReadClean()
        {
            if (_dirt.InPlace)
            {
                _clean = _dirt.Cleanliness;
            }
        }

        protected override bool OnBegin(float now)
        {
            if (Ctx.Driving || PlayerHelper.IsUsingVehicle)
            {
                Refusal = "reallife_job_on_foot";
                return false;
            }
            if (!(ClipLibrary.Ready && ClipLibrary.TryGet(MopClip, out _)) && !Ctx.Self.Knows(PermanentAnimationType.Cleaning))
            {
                Refusal = "reallife_job_no_here";
                Ctx.Logger?.Info("Jobs: no cleaning work: neither the mop clip nor the game's own cleaning animation can be played on the player.");
                return false;
            }
            _units = ShiftSize();   // the offer's floor: the bigger, the dirtier and the better paid
            if (_units <= 0)
            {
                Refusal = "reallife_job_no_daily";
                return false;
            }
            if (!JobSites.RandomClient(Ctx, Def, _units, ClientMin, ClientMax, Seconds, SecondsPerMetre, JobSites.AnyClient, out _client, out string why))
            {
                Refusal = why;
                return false;
            }
            _clientName = JobSites.NameOf(_client);
            _doorLabel = JobText.T("reallife_job_cleaner_marker_door");
            _panelDoor = JobText.T("reallife_job_cleaner_panel_door", "place", _clientName);
            _panelHands = JobText.T("reallife_job_obj_hands");
            _panelClean = JobText.T("reallife_job_cleaner_panel_clean");
            _panelTarget = JobText.T("reallife_job_cleaner_panel_target");
            _objClock = JobText.T("reallife_job_cleaner_obj_clock");
            _endsAt = now + Seconds + JobSpots.Flat(Ctx.PlayerPosition, _client.Front) * SecondsPerMetre;
            _dice = new System.Random(Ctx.Offer.Seed != 0u ? unchecked((int)Ctx.Offer.Seed) : unchecked(Environment.TickCount * 397 + _units));   // where the dirt lies is part of the offer's seed
            BeginSpeed(now, _endsAt - now);
            _mop = new JobMop(Ctx.Logger);
            _step = Step.ToClient;
            _mode = Mode.Undecided;
            _figures = new ShiftFigures(Ctx, Def, "reallife_job_cleaner_card_done");
            _clock = new ShiftClock(Ctx, this, this, "cleaner", "reallife_job_cleaner_unit", "reallife_job_cleaner_units", "reallife_job_cleaner_slip", canWork: ClientOpen,
                openFor: ClientOpenFor);
            SaveHook.Keep(_onSave ?? (_onSave = OnSaveGame));   // a save never carries the job's dirt or its mop
            Mark(_client.Front, _doorLabel);
            Hint(0);
            Figures(now);
            Ctx.Logger?.Info("Jobs: cleaning at " + _clientName + " (" + _client.Name + "), a floor of " + _units + " units.");
            if (Meta.Dev.Verbose)
            {
                Ctx.Logger?.Info("Jobs: cleaner: " + JobSpots.Flat(Ctx.PlayerPosition, _client.Front).ToString("F0") + " m to the client's door; shown in the game's own interface: job panel "
                                 + (_figures.Shown ? "copied" : "NOT copied (the panels over the door and the player are all there is)") + ", " + ShiftRates.Minutes(Def)
                                 + " game minutes a unit by the clock at " + ShiftRates.Percent + "%.");
            }
            return true;
        }

        // The game is about to save: the client's registration and the player's hands are as the game had them meanwhile.
        private void OnSaveGame()
        {
            if (Over)
            {
                return;
            }
            ReadClean();
            _dirt.Suspend();
            if (JobMop.Holding)
            {
                _mop.Take();
                _autoMop = true;   // handed back on the next tick
            }
        }

        public override void Tick(float now)
        {
            if (!ClientOpen())
            {
                return;
            }
            if (_clock.Hold())
            {
                Figures(now);   // the clock is working, or its offer is up with the game paused
                return;
            }
            if (!_dressed && !Ctx.Driving && !PlayerHelper.IsUsingVehicle && Ctx.Player.Character.visible)
            {
                _dressed = true;
                Ctx.Uniform.Wear(Ctx.Player, CityLook.Cleaner);   // once: the director takes it off however the shift ends
            }
            if (now >= _endsAt && _step != Step.Mopping)
            {
                Ctx.Say("reallife_job_cleaner_time", 8f);
                _panel.Hide();
                Conclude();
                return;
            }
            bool inside = JobSites.Inside(_client);
            if (inside != _wasInside)
            {
                _wasInside = inside;
                _hint = -1;
                if (inside)
                {
                    _step = Step.Floor;
                    _arrived = false;
                    _arriveAt = now + Settle;   // a moment for the shop to finish arriving round them
                }
                else
                {
                    LeftPremises();
                }
            }
            switch (_step)
            {
                case Step.ToClient: ToClient(); break;
                case Step.Floor: Floor(now); break;
                case Step.Mopping: Mopping(now); break;
            }
            if (!Over)
            {
                Figures(now);
            }
        }

        // Out of the shop: its registration is the game's again, the mop goes back, and the dirt waits for them.
        private void LeftPremises()
        {
            ReadClean();
            _mop.Take();
            _dirt.Release();
            StopMopping();
            ClearPatch();
            _hasPatch = false;
            _panel.Hide();
            _step = Step.ToClient;
        }

        private void Figures(float now)
        {
            bool clock = _clock.Working;
            if (clock)
            {
                Show(_objClock);
            }
            _figures.Objective(Objective);
            if (_mode == Mode.Game)
            {
                _figures.Units(Mathf.Max(0, _pct), 100);
            }
            else if (_mode == Mode.Spills)
            {
                _figures.Units(Mathf.RoundToInt((_mopped + _clock.Done) * 100f / _units), 100);   // the same line: how much of the dirt is off
            }
            int seconds = clock ? int.MaxValue : Mathf.Max(0, Mathf.CeilToInt(_endsAt - now));
            if (seconds != _shownSeconds)
            {
                _shownSeconds = seconds;
                _figures.Limit(clock ? null : JobText.T("reallife_job_card_time_left", "time", ShiftFigures.Clock(seconds)), seconds <= 60 ? WorldPanel.Yellow() : _panel.White);
            }
            _figures.Money(Mathf.RoundToInt(HandShare * _units * UnitPay()) + _clockPay, 0);
            _figures.Time(Mathf.Max(0, LeftUnits() - (clock ? _clock.Done : 0)) * _clock.MinutesEach);
        }

        private void ToClient()
        {
            Mark(_client.Front, _doorLabel);
            Hint(TotalShare > 0f ? 1 : 0);
            if (!Ctx.Driving && !PlayerHelper.IsUsingVehicle && JobSpots.Flat(Ctx.PlayerPosition, _client.Front) < DoorReach)
            {
                _panel.Offer(_panelDoor, _panelTarget, Percent(100), _panel.White, ButtonEnter, true, null, false);
                _panel.Show(_client.Front + Vector3.up * PanelUp);
            }
            else
            {
                _panel.Hide();
            }
        }

        private void Floor(float now)
        {
            if (!_arrived)
            {
                if (now < _arriveAt)
                {
                    return;
                }
                _arrived = true;
                Unmark();
                if (_mode == Mode.Undecided)
                {
                    Decide();
                }
                if (_mode == Mode.Game)
                {
                    _dirt.Adopt();
                    _autoMop = true;
                    ReadClean();
                }
            }
            if (_mode == Mode.Game)
            {
                FloorGame(now);
            }
            else
            {
                FloorSpills(now);
            }
        }

        // The game's dirt if the floor can have it, else the mod's own spills (said once in the log).
        private void Decide()
        {
            string why = "the game's cleaning animation cannot be played on the player";
            bool laid = false;
            if (Ctx.Self.Knows(PermanentAnimationType.Cleaning))
            {
                try
                {
                    laid = _dirt.Lay(_client.Building != null ? _client.Building.buildingRegistration : null, _units, _dice, out why);
                }
                catch (Exception e)
                {
                    Ctx.Logger?.Error(e);
                    why = e.GetType().Name;
                    _dirt.Discard();
                }
            }
            if (!laid)
            {
                _mode = Mode.Spills;
                Ctx.Logger?.Info("Jobs: cleaner: the game's own dirt could not be had at " + _clientName + " (" + why + "); this job uses the mod's own spills instead.");
                return;
            }
            _mode = Mode.Game;
            _clean = _dirt.Cleanliness;
            _start = _clean;
            _pct = Mathf.FloorToInt(_clean + 0.001f);
            Ctx.Logger?.Info("Jobs: cleaner: the game's own dirt is down at " + _clientName + ": " + _dirt.Dirtied + " of " + _dirt.Cells + " floor cells, " + _dirt.Mean.ToString("F0")
                             + " dirty on average; the game reads the floor " + _pct + "% clean, the job wants 100%." + (_dirt.ReachNote.Length > 0 ? " " + _dirt.ReachNote + "." : ""));
        }

        private void FloorGame(float now)
        {
            _dirt.Resume();   // after a save
            ReadClean();
            bool cleaning = JobMop.Cleaning;
            if (cleaning != _wasCleaning)
            {
                _wasCleaning = cleaning;
                _hint = -1;
                if (!cleaning)
                {
                    _mopOver = now;
                    _mop.Show(_clean);   // the game resets its bar to 100 when a spot is done; this floor is not the player's
                }
            }
            int pct = Mathf.FloorToInt(_clean + 0.001f);
            if (pct != _pct)
            {
                if (Meta.Dev.Verbose)
                {
                    Ctx.Logger?.Info("Jobs: cleaner: the floor reads " + pct + "% clean (was " + _pct + "%); " + Mathf.RoundToInt(GameShare * 100f) + "% of the dirt is off, "
                                     + Mathf.Max(0, Mathf.CeilToInt(_endsAt - now)) + " s of the floor's time left.");
                }
                _pct = pct;
                _mop.Show(_clean);
            }
            bool done = FloorDone(cleaning);
            if (done && Ctx.Offer.RedoAt > 0 && !_redone)
            {
                // The difficult client, if the offer drew one, finds a missed patch: some dirt is put back, and the pay follows the floor.
                _redone = true;
                int back = _dirt.Redo(RedoShare, RedoStrength);
                ReadClean();
                Ctx.Say("reallife_gig_redo_clean", 7f);
                Ctx.Logger?.Info("Jobs: cleaner event: a difficult client points out a missed patch: " + back + " cells are dirty again, the floor reads "
                                 + Mathf.FloorToInt(_clean + 0.001f) + "% clean.");
                return;
            }
            if (done)
            {
                if (_clean < Spotless - 0.001f)
                {
                    // A patch or two the game's mop would not take: the floor is as good as done, so it is, whole work and all.
                    Ctx.Logger?.Info("Jobs: cleaner: the floor reads " + pct + "% clean with " + _dirt.Left + " dirty cells the mop did not take; it counts as clean.");
                    _dirt.Clean(1f);
                    ReadClean();
                }
                if (_clockUnits == 0)
                {
                    EndSpeed(now);   // the whole floor by hand
                }
                Ctx.Say("reallife_job_cleaner_done", 7f);
                _panel.Hide();
                Conclude();
                return;
            }
            bool holding = JobMop.Holding;
            bool full = JobMop.HandsFull;
            if (_autoMop && !holding && !full)
            {
                _autoMop = false;
                holding = _mop.Give();
                if (holding)
                {
                    _mop.Show(_clean);
                    if (Meta.Dev.Verbose)
                    {
                        Ctx.Logger?.Info("Jobs: cleaner: the game's mop is in the player's hands (the highlighting is the game's, with it).");
                    }
                }
            }
            if (cleaning)
            {
                _panel.Hide();   // the game's own stance and cursor are on: nothing of the mod's stands over them
                Hint(3);
                return;
            }
            Hint(full ? 4 : holding ? 2 : 5);
            _panel.Offer(full ? _panelHands : _panelDoor, _panelClean, Percent(pct), _panel.White, holding ? null : ButtonTake, !full, ButtonSkip, !full);
            _panel.Show(Ctx.Player.transform, PanelOver);
        }

        // Spotless as the game reads it; or nearly, with only what the mop would not take left (the count of dirty cells is asked only then).
        private bool FloorDone(bool cleaning)
        {
            return _clean >= Spotless - 0.001f || (_clean >= DirtRules.NearlyClean && DirtRules.Finished(_clean, _dirt.Left, cleaning));
        }

        private void Act(string action)
        {
            if (Over)
            {
                return;
            }
            if (ReferenceEquals(action, ButtonEnter))
            {
                if (!ClientClosed(_client) && !JobSites.Enter(_client))
                {
                    ClientClosed(_client, true);
                }
                return;
            }
            if (ReferenceEquals(action, ButtonTake) && _step == Step.Floor && _mode == Mode.Game)
            {
                if (_mop.Give())
                {
                    _panel.Hide();
                    _hint = -1;
                }
                return;
            }
            if (ReferenceEquals(action, ButtonMop))
            {
                ActMop();
            }
        }

        private void Conclude()
        {
            Pay();
            // A floor with no room to work on is nobody's fault; half the floor or more is a shift done.
            Finish(TotalShare >= Half || _tries >= MostTries ? JobEnd.Done : JobEnd.Failed, TotalShare >= 0.999f);
        }

        private void Pay()
        {
            if (!Owed(out PaySlip slip))
            {
                return;
            }
            _paid = true;
            if (Meta.Dev.Verbose)
            {
                Ctx.Logger?.Info("Jobs: cleaner: pay slip: " + Mathf.RoundToInt(HandShare * 100f) + "% of the floor by hand (" + _units + " units at " + UnitPay() + ") = " + slip.Base
                                 + "; the clock's " + _clockUnits + " units were paid " + _clockPay + " as they went.");
            }
            Ctx.Pay(this, slip, "reallife_job_cleaner_slip");
        }

        protected override bool Owed(out PaySlip slip)
        {
            slip = default;
            if (_paid)
            {
                return false;
            }
            float share = HandShare;
            if (share <= 0.0001f)
            {
                return false;
            }
            slip = new PaySlip { Units = Mathf.Max(1, Mathf.RoundToInt(share * _units)), Base = Mathf.RoundToInt(share * _units * UnitPay()) };
            return true;
        }

        protected override ShiftClock Clocked => _clock;

        private bool ClientOpen() => !ClientClosed(_client);

        private int ClientOpenFor() => JobSites.MinutesOpen(_client);

        private void OfferSkip()
        {
            if (Over || _step != Step.Floor || JobMop.HandsFull || JobMop.Cleaning || Time.time - _mopOver < Debounce || LeftUnits() <= 0)
            {
                return;
            }
            bool hadMop = JobMop.Holding;
            _mop.Take();   // the game's activity panel is for empty hands
            if (!_clock.Offer())
            {
                if (hadMop)
                {
                    _autoMop = true;
                }
                return;
            }
            _panel.Hide();   // the game's activity panel has the keys while it is up
        }

        void IClockedShift.ClockStarted()
        {
            // The floor is left to the clock: the mop is put away, and any spills go back.
            _mop.Take();
            _leftAtClock = LeftUnits();
            ClearPatch();
            _hasPatch = false;
            Unmark();
            _panel.Hide();
        }

        void IClockedShift.ClockEnded(int count, int pay, float away)
        {
            _clockUnits += count;
            _clockPay += pay;
            if (_mode == Mode.Game)
            {
                // The clock cleaned that share of what was left: the floor really is that much cleaner.
                _dirt.Clean(_leftAtClock > 0 ? Mathf.Min(1f, count / (float)_leftAtClock) : 1f);
                ReadClean();
                if (Meta.Dev.Verbose)
                {
                    Ctx.Logger?.Info("Jobs: cleaner: the clock cleaned " + count + " of " + _leftAtClock + " units; the floor now reads " + Mathf.FloorToInt(_clean + 0.001f) + "% clean.");
                }
            }
            else
            {
                _mopped += count;
            }
            _autoMop = true;
            _endsAt += away;   // the minutes the clock took are not the floor's own time
            _mopOver = Time.time;
            _hint = -1;
            _shownSeconds = int.MinValue;
        }

        public override void End(JobEnd why)
        {
            SaveHook.Drop(_onSave);
            _panel.Hide();
            _clock?.Close(why != JobEnd.Fault);   // the game's activity panel goes; the units the clock had done are paid first, once (a fault pays nothing)
            _mop?.Take();      // never a mop in the hands once the job is over
            Ctx.Self.Rest();
            Ctx.Self.Free();
            ClearPatch();
            if (why != JobEnd.Fault)
            {
                ReadClean();
                Pay();
            }
            _dirt.Discard();   // the client's registration is the game's again
        }

        private void Hint(int which)
        {
            if (which == _hint)
            {
                return;
            }
            _hint = which;
            switch (which)
            {
                case 0: Show(JobText.T("reallife_job_cleaner_obj_go", "place", _clientName)); break;
                case 1: Show(JobText.T("reallife_job_cleaner_obj_back", "place", _clientName)); break;
                case 2: Show(JobText.T(_mode == Mode.Game ? "reallife_job_cleaner_obj_dirt" : "reallife_job_cleaner_obj_spill")); break;
                case 3: Show(JobText.T("reallife_job_cleaner_obj_mopping")); break;
                case 5: Show(JobText.T("reallife_job_cleaner_obj_take")); break;
                default: Show(JobText.T("reallife_job_obj_hands")); break;
            }
        }
    }
}
