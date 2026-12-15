using System;
using System.Collections.Generic;
using BAModAPI;
using UnityEngine;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// THE PRIVATE UNIVERSITIES (docs/features/universities.md): an academy of the player's chartered as a university at its owner's desk, run from
    /// the Campus app's Universities tab and the three desk sessions (founding it, the term board, graduation day), beside the city's five other universities
    /// (UniversityLeague) that compete with it for students and are ranked with it. This owns the state and its timing; the
    /// game's side is UniversityGame's alone, the rules UniversityRules', the other features reach it through Wiring/Wiring.UniversityLinks. Runs while the
    /// option is on with Studying, the family, Living population and Desk sessions; off, a chartered academy is an academy again in every rule and keeps its
    /// charter in the line.
    /// COST: one time comparison a frame; once a real second, a look at the clock and the save hook; a day's pass over the files and the league's five (one
    /// scan of the employees for each academy of the player's) when a game day comes; the City Ledger's pieces when the morning's paper is written; nothing else.
    /// </summary>
    public sealed partial class UniversityDirector : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("universities", "UniversityDirector", typeof(UniversityDirector));

        private const int CatchUpDays = 3;             // game days missed that are still gone through one by one
        private const float ReadEvery = 2f;            // real seconds an academy read is kept for a page or a panel

        public static IModLogger Logger;
        public static UniversityDirector Instance { get; private set; }

        private static UniState _state = new UniState();
        private static bool _loaded;          // this save's line is read
        private static bool _broken;          // a fault switched the feature off for the session
        private static bool _unread;          // the save's line could not be read: kept as it was, nothing moves
        private static object _save;          // the save the state was read from
        private static string _beforeTests;   // the line before the first test changed it, for "put back"

        private bool _running;
        private float _next;
        private Action _onSave;

        /// <summary>True while the universities run: their option and what they need on, this save's line read, no fault.</summary>
        public static bool Running => Instance != null && Instance._running && _loaded && !_broken && !_unread;

        /// <summary>The state in use; null before it is read.</summary>
        public static UniState State => _loaded ? _state : null;

        private static bool Verbose => Meta.Dev.Verbose;

        /// <summary>
        /// Why the universities cannot run now, as a locale key, or null when they can: their option, then Studying with the family and academies option,
        /// Living population and Desk sessions (the three desk sessions need the last two).
        /// </summary>
        public static string Needs()
        {
            if (!Settings.PrivateUniversity)
            {
                return UniversityText.WhyOff;
            }
            if (!Settings.CareersStudy || !Settings.CareersFamily)
            {
                return UniversityText.WhyCareers;
            }
            if (!Settings.LivingPopulation)
            {
                return UniversityText.WhyLiving;
            }
            return Settings.LivingDesks ? null : UniversityText.WhyDesks;
        }

        // ---------------------------------------------------------------- the city

        private void Awake()
        {
            Instance = this;
            _onSave = OnSave;
            _loaded = false;
        }

        private void OnDestroy()
        {
            SaveHook.Drop(_onSave);
            try
            {
                if (_running)
                {
                    _running = false;
                    UniversityBridges.Kinds?.Invoke(false);
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            _loaded = false;
            _save = null;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private static readonly int HotUpdate = HotSpots.Slot("Universities: UniversityDirector.Update");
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
            float now = Time.unscaledTime;
            if (now < _next)
            {
                return;
            }
            _next = now + 1f;
            if (_broken)
            {
                return;
            }
            try
            {
                Slow();
            }
            catch (Exception e)
            {
                Fault("the timer", e);
            }
        }

        private void Slow()
        {
            if (UniversityGame.Loading)
            {
                return;
            }
            if (!_loaded || !ReferenceEquals(_save, SaveGameManager.Current))
            {
                Load();
            }
            SaveHook.Keep(_onSave);   // the game clears its event hub on every load: kept attached, whatever the option
            if (_unread || Needs() != null)
            {
                if (_running)
                {
                    StandDown(_unread ? "its line in this save cannot be read" : "its option or something it needs is off");
                }
                return;
            }
            if (!_running)
            {
                _running = true;
                UniversityLeague.Ensure(_state);   // the city's own universities, from the catalogue where the save has none
                UniversityBridges.Kinds?.Invoke(true);
                Logger?.Info("Universities: running" + (UniversityGame.InSession ? " in a Going Public session: only the player's own academies are chartered." : "."));
            }
            Clock();
        }

        // ---------------------------------------------------------------- the state

        private static void Load()
        {
            GameInstance save = SaveGameManager.Current;
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            UniState state = UniversityStore.Load(save.modData, UniversityStore.Key, out int version);
            _unread = state == null;
            Offered.Clear();
            _state = state ?? new UniState();
            _beforeTests = save.modData.TryGetValue(UniversityStore.TestKey, out string before) && !string.IsNullOrEmpty(before) ? before : null;
            _save = save;
            _loaded = true;
            _readAt = -100f;
            Logger?.Info("Universities: " + (_unread ? "this save's line cannot be read (a later version's, or damaged): kept as it is, and nothing moves"
                : version > 0 ? "read (line version " + version + "): " + Describe() : "a new save for the universities: no academy is chartered yet") + ".");
        }

        /// <summary>This save's line forgotten (its modData has just been removed): the next look reads it afresh, a new save's.</summary>
        public static void Forget()
        {
            _loaded = false;
            _beforeTests = null;
            _readAt = -100f;
        }

        private void OnSave()
        {
            try
            {
                GameInstance save = SaveGameManager.Current;
                if (!_loaded || save == null || !ReferenceEquals(_save, save))
                {
                    return;
                }
                if (save.modData == null)
                {
                    save.modData = new Dictionary<string, string>();
                }
                if (SaveLines.IsKept(save.modData, UniversityStore.Key))
                {
                    return;   // a line this version could not read stays as it was read, for the version that can
                }
                if (_state.Files.Count == 0 && _state.League == null && !save.modData.ContainsKey(UniversityStore.Key))
                {
                    return;   // the universities never ran in this save: no line is made
                }
                save.modData[UniversityStore.Key] = UniversityStore.Write(_state);
                if (_beforeTests != null)
                {
                    save.modData[UniversityStore.TestKey] = _beforeTests;   // "put back" still works after a load
                }
                else
                {
                    save.modData.Remove(UniversityStore.TestKey);
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>Everything of the universities put away: the kinds out of the desk sessions' registry; the state stays, and the universities carry on when they are on again.</summary>
        public void StandDown(string why)
        {
            bool was = _running;
            _running = false;
            UniversityBridges.Kinds?.Invoke(false);
            if (was)
            {
                Logger?.Info("Universities: stood down, " + why + ".");
            }
        }

        private void Fault(string where, Exception e)
        {
            _broken = true;
            Logger?.Error(e);
            Logger?.Warn("Universities: switched off for this session after an error in " + where + "; the state is kept as it was.");
            try
            {
                StandDown("after a fault");
            }
            catch (Exception inner)
            {
                Logger?.Error(inner);
            }
        }

        /// <summary>A business moved to another building (BusinessMoves): a university's file goes with its academy. Returns the files moved.</summary>
        public int BusinessMoved(string from, string to, bool replaced)
        {
            return _loaded ? MoveRecords.Own(_state.Files, f => f.Place, (f, p) => { f.Place = p; return f; }, from, to) : 0;
        }

        private static string Describe()
        {
            int active = 0;
            for (int i = 0; i < _state.Files.Count; i++)
            {
                active += _state.Files[i].Active ? 1 : 0;
            }
            int league = 0;
            for (int i = 0; _state.League != null && i < _state.League.Length; i++)
            {
                league += _state.League[i].Active ? 1 : 0;
            }
            return _state.Files.Count + " file(s), " + active + " chartered, first chartered on day " + _state.Opened + "; the league has " + league + " chartered";
        }

        // The line into the save in memory now, so what the game saves next carries it.
        private static void Written()
        {
            GameInstance save = SaveGameManager.Current;
            if (!_loaded || _unread || save == null || !ReferenceEquals(_save, save))
            {
                return;
            }
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            if (!SaveLines.IsKept(save.modData, UniversityStore.Key) && (_state.Files.Count > 0 || _state.League != null || save.modData.ContainsKey(UniversityStore.Key)))
            {
                save.modData[UniversityStore.Key] = UniversityStore.Write(_state);   // no line is made while the universities have never run in this save
            }
        }
    }
}
