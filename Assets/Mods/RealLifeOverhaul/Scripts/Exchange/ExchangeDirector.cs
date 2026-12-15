using System;
using BAModAPI;
using RealLifeOverhaul.GameUi;
using UI.Load;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>
    /// The Exchange House: the claimed office tower where companies are listed and banks are chartered. It keeps the building (<see cref="ExchangeOffice"/>),
    /// the game's panel over its door while the player stands there, the desk (<see cref="ExchangeDesk"/>) where each provider's papers are signed, and the crowd at
    /// its door on a listing day (ExchangeDirector.Crowd.cs).
    /// The decision whether papers are signed here or in the apps is <see cref="AtDesk"/>. Stands down cleanly with the option off, in another save and when
    /// the mod unloads. Cost a frame: one comparison of the clock against the next second; once a second a counter, a few reads every fifth second and,
    /// near the door, a distance test and the crowd's key (three integer operations); the crowd's squares are made and taken away only when the key changes (a listing
    /// day's start and end); the desk's list is built when it is spoken to.
    /// </summary>
    public sealed partial class ExchangeDirector : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("exchange_house", "ExchangeDirector", typeof(ExchangeDirector));

        public static IModLogger Logger;
        public static ExchangeDirector Instance { get; private set; }

        /// <summary>True while the house's panel is up, or its button was pressed this frame.</summary>
        public static bool TakesInteractKey => Instance != null && Instance._door != null && Instance._door.TakesKey;

        private GameInstance _save;
        private bool _loaded, _failed;
        private float _nextSecond;
        private bool _wayKnown;
        private ExchangeWay _wayThen;
        private ExchangeOffice _office;
        private ExchangeDesk _desk;
        private DoorPanel _door;
        private DeskList _window;
        private Action _onDesk;

        public ExchangeOffice Office => _office;
        public DeskList Window => _window;

        /// <summary>True once the house has failed and stands down for the session.</summary>
        public static bool Failed => Instance != null && Instance._failed;

        /// <summary>
        /// True while papers are signed at the desk (<see cref="ExchangeRules.Way"/>): the option is on, the house is found with a door front, no test holds
        /// it away, nothing failed, the director still runs (its guard is not off and the component is on) and the game's list window for the desk has not
        /// failed to be made. Every app's button is then a way to the desk; otherwise each is exactly as without the Exchange House.
        /// </summary>
        public bool AtDesk => enabled && !FrameGuard.Off && _loaded && !_failed && !WindowFailed && _office != null && _office.Way == ExchangeWay.Desk;

        // The game's list window could not be copied (latched for the session until the house stops): no desk can be shown, so the apps sign their own papers.
        private bool WindowFailed => _window != null && _window.Failed;

        /// <summary>True while the desk may be shown again after a signature.</summary>
        public bool CanResume => AtDesk;

        /// <summary>The house's address, for the lines that say where papers are signed.</summary>
        public string HouseName() => _office != null && _office.Searched && _office.Building != null ? _office.Name : ExchangeRules.HomeAddress(null);

        private void Awake()
        {
            Instance = this;
            _door = new DoorPanel(Logger, "Exchange check (office panel)");
            _window = new DeskList("RealLifeOverhaul Exchange Desk", ExchangeCatalogue.DeskWidth, ExchangeCatalogue.DeskEntry);
            _onDesk = _door.Press(DeskClicked);
        }

        private void OnDestroy()
        {
            Stop("the mod is unloading");
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private static readonly int HotUpdate = HotSpots.Slot("Exchange: ExchangeDirector.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            if (_failed)
            {
                return;
            }
            if (!Settings.ExchangeHouse)
            {
                if (_loaded)
                {
                    Stop("switched off");
                }
                return;
            }
            GameManager game = InstanceBehavior<GameManager>.Instance;
            GameInstance save = SaveGameManager.Current;
            if (_loaded && !ReferenceEquals(save, _save))
            {
                Stop("another save");
            }
            if (game == null || game.playerController == null || save == null || LoadScene.isLoading || !ModState.Loaded)
            {
                return;
            }
            try
            {
                if (!_loaded)
                {
                    Load(save);
                }
                if (Time.unscaledTime >= _nextSecond)
                {
                    _nextSecond = Time.unscaledTime + 1f;
                    Second();
                }
            }
            catch (Exception e)
            {
                _failed = true;
                Stop("an error");
                Logger?.Error(e);
                Logger?.Warn("Exchange: the Exchange House stood down after the error above; papers are signed in the apps.");
            }
        }

        private void Load(GameInstance save)
        {
            _save = save;
            _loaded = true;
            _wayKnown = false;
            _office = new ExchangeOffice(Logger);
            _office.Tick();   // looked for before the apps' first look, so their buttons send the player to the house or keep the paper as it is
            _desk = new ExchangeDesk(this);
            Logger?.Info("Exchange: the house is ready (" + (_office.Building != null ? _office.Name : "no building yet") + ").");
        }

        /// <summary>For the guard's switch-off, the save tools and the options page: the panel, the window and the crowd put away; the house starts again on its next second if it may.</summary>
        public void StopAll()
        {
            try
            {
                Stop("the feature was stopped");
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void Stop(string why)
        {
            if (!_loaded)
            {
                return;
            }
            _door.Hide(why);
            _window.Destroy(e => Logger?.Error(e));
            ClearCrowd();
            _listDay = -1;
            _listings = 0;
            _listCounted = false;
            _testDay = false;
            _office?.Dispose();
            _office = null;
            _desk = null;
            _wayKnown = false;
            _loaded = false;
            _save = null;
            Logger?.Info("Exchange: stopped (" + why + ").");
        }

        private void Second()
        {
            _office?.Tick();
            WayWatch();
            OfficePanel();
            Crowds();
        }

        // The desk opening again after a spell with none, or closing to the apps, told once and logged with its reason.
        private void WayWatch()
        {
            if (_office == null || !_office.Searched)
            {
                return;   // between a move off a building and the next pick: nothing has changed for the player yet
            }
            ExchangeWay way = _office.Way;
            if (_wayKnown && way == _wayThen)
            {
                return;
            }
            bool change = _wayKnown;
            ExchangeWay before = _wayThen;
            _wayKnown = true;
            _wayThen = way;
            if (way == ExchangeWay.Desk)
            {
                if (change && before != ExchangeWay.Desk)
                {
                    ExchangeText.Toast(NotificationType.Info, ExchangeText.T("reallife_xh_toast_back", "house", HouseName()), 12f);
                }
                Logger?.Info("Exchange: the desk is open at " + HouseName() + "; papers are signed there.");
                return;
            }
            if (change && before == ExchangeWay.Desk && way != ExchangeWay.Held)
            {
                ExchangeText.Toast(NotificationType.Info, ExchangeText.T("reallife_xh_toast_none"), 12f);
            }
            Logger?.Info("Exchange: no desk (" + ExchangeRules.WayWords(way) + "); papers are signed in the apps.");
        }

        private void OfficePanel()
        {
            bool have = ExchangeGame.PlayerAt(out Vector3 at);
            bool can = have && _office != null && _office.Usable && !WindowFailed && ExchangeGame.MayShowPanel(_window.IsOpen);
            if (!can || !_office.InReach(at))
            {
                _door.Hide("the player left the desk");
                return;
            }
            WorldPanel panel = _door.Panel;
            panel.Lines(ExchangeText.T("reallife_xh_panel_title"), ExchangeText.T("reallife_xh_panel_line"), string.Empty, new Color32(255, 255, 255, 255));
            panel.Button(0, "reallife_xh_panel_button", _onDesk, true, true);
            _door.Show(_office.Front, at, ExchangeCatalogue.PanelUp, () => "the desk at " + _office.Name);
        }

        private void DeskClicked()
        {
            if (!_loaded)
            {
                return;
            }
            _door.Hide("the desk was spoken to");
            if (!OpenDesk())
            {
                ExchangeText.Toast(NotificationType.Warning, ExchangeText.T("reallife_xh_desk_fallback"), 8f);
            }
        }

        /// <summary>The desk's window opened on its first page, wherever the player stands; false if it cannot be (no house, or the game's window could not be made).</summary>
        public bool OpenDesk()
        {
            return _loaded && _desk != null && _desk.Open();
        }

        /// <summary>The game's destination set at the house, as the game's own Set destination does; false with no building.</summary>
        public bool GoThere()
        {
            return _loaded && _office != null && _office.Building != null && ExchangeGame.Destination(_office.Street, _office.Number, ExchangeText.T("reallife_xh_name"));
        }
    }
}
