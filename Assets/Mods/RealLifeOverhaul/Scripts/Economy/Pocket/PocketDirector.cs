using System;
using BAModAPI;
using UI.Load;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Cash on you: owns the pocket's state for the save in play, its line in the save, its first filling, and the delegates the rules read the game
    /// through (<see cref="Pocket"/>). Once a second it settles the pocket against the wallet, so a fall of the wallet (rent, a rejoin) lowers the
    /// pocket for good. The option off leaves the layer inert and the save's line as it was; the pocket moves no money, so nothing is undone.
    /// COST: per frame one time comparison; once a second a field read, a comparison and a short sum. Nothing allocated per frame.
    /// </summary>
    public sealed partial class PocketDirector : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("economy_pocket", "PocketDirector", typeof(PocketDirector));
        private static readonly int HotUpdate = HotSpots.Slot("Economy: PocketDirector.Update");

        private const float Every = 1f;           // real seconds between two looks

        public static IModLogger Logger;
        public static PocketDirector Instance { get; private set; }

        private float _next, _nextHook;
        private GameInstance _save;
        private PocketState _state;
        private bool _failed;
        private Action _onSave;

        private static bool Verbose => Meta.Dev.Verbose;

        private void Awake()
        {
            Instance = this;
            _onSave = OnSaveGame;
            Pocket.Enabled = () => PocketGame.On;
            Pocket.Money = PocketGame.Money;
            Pocket.Today = PocketGame.Day;
            Pocket.Clock = PocketGame.Clock;
            Pocket.Notice = PocketGame.Say;
            Pocket.Check = Say;
        }

        private void OnDestroy()
        {
            SaveHook.Drop(_onSave);
            Unload("the mod is unloading");
            MachinesGone();
            Pocket.Enabled = null;
            Pocket.Money = null;
            Pocket.Today = null;
            Pocket.Clock = null;
            Pocket.Notice = null;
            Pocket.Check = null;
            if (Instance == this)
            {
                Instance = null;
            }
        }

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
            _next = now + Every;
            if (_failed)
            {
                return;
            }
            try
            {
                Look(now);
            }
            catch (Exception e)
            {
                _failed = true;
                Logger?.Error(e);
                Logger?.Warn("Cash on you: switched off for this session after an error. The wallet is as it was; nothing is refused or taken from a pocket now.");
                Unload("a fault");
            }
        }

        private void Look(float now)
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null || LoadScene.isLoading || !ModState.Loaded)
            {
                if (_save != null)
                {
                    Unload("no game");
                }
                if (_atms != null)
                {
                    MachinesStop();   // the city is going: its banks are not the next city's
                }
                return;
            }
            if (_save != null && !ReferenceEquals(save, _save))
            {
                Unload("another save");
            }
            if (!PocketGame.OptionOn)
            {
                if (_atms != null)
                {
                    MachinesStop();   // switched off: the machines come down, the line stays as it is, nothing is read, the layer answers as the game does
                }
                return;
            }
            Machines();
            if (!PocketGame.On)
            {
                return;   // the city has no bank to put a machine at: the layer stays off, and the line as it is
            }
            if (_save == null)
            {
                Load(save);
            }
            if (now >= _nextHook)
            {
                _nextHook = now + 2f;
                SaveHook.Keep(_onSave);   // the game clears its event hub on every load: the save hook is kept attached
            }
            Pocket.Seed();
            Pocket.Settle();
        }

        private void Load(GameInstance save)
        {
            _save = save;
            string line = null;
            PocketState state = save.modData != null && save.modData.TryGetValue(PocketStore.Key, out line) ? PocketStore.Read(line) : new PocketState();
            if (state == null)
            {
                SaveLines.Unreadable(save.modData, PocketStore.Key, "it could not be read");   // put back as read at every save
                Logger?.Warn("Cash on you: the save's line could not be read (" + PocketStore.Key + "); it starts again and the line is kept in the save as it is.");
                state = new PocketState();
            }
            _state = state;
            Pocket.Attach(state);
            Logger?.Info("Cash on you: on in this save" + (state.Seeded ? ", " + state.Pocket + " on you as last kept" : ", the first pocket is filled next") + ".");
        }

        private void OnSaveGame()
        {
            if (_state == null || _save == null || !ReferenceEquals(_save, SaveGameManager.Current) || _save.modData == null)
            {
                return;
            }
            string line = Pocket.Keep();   // settled to the wallet only while the layer is on: with it off the line is kept as it was left
            if (line != null)
            {
                _save.modData[PocketStore.Key] = line;
            }
        }

        // Everything given back: the layer answers as the game does without it.
        private void Unload(string why)
        {
            if (_save != null)
            {
                Logger?.Info("Cash on you: stopped (" + why + ").");
            }
            Pocket.Detach();
            _state = null;
            _save = null;
            MachinesStop();   // the machines, the panel and the mark go with it: the next look puts them up again if the layer is still wanted
        }

        private static void Say(string line)
        {
            if (Verbose)
            {
                Logger?.Info(line);
            }
        }

        /// <summary>Takes the layer off for the mod's removal.</summary>
        public void StopAll()
        {
            Unload("taken off");
        }

        /// <summary>Forgets everything of this save: its line was removed. The next look opens a new pocket from the (now empty) save.</summary>
        public void Forget()
        {
            Unload("its data was removed");
        }
    }
}
