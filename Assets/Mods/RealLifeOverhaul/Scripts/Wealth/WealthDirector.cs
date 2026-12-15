using System;
using System.Collections;
using System.Collections.Generic;
using BAModAPI;
using Helpers;
using UI.Load;
using UnityEngine;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// Wealth: money as a way to get on with people, to keep a night quiet, and to get past the hospital's wait (docs/features/wealth.md). It owns the state and its timing; the steps are
    /// <see cref="WealthDesk"/>'s, written against the world <see cref="WealthGame"/> answers, and the dialogs are <see cref="WealthTalk"/>'s. It has no app and no page of its own:
    /// everything is done where the player already is (a call or a person's page, the hospital's desk). A second at a time it looks whether a save is ready (and loads or lets go of its
    /// line); once an hour it makes one pass over who leans for more or asks again, and once a day one over who knows of a night and over the rival tycoons. No Update. COST: nothing per
    /// frame; a few comparisons a second, one short pass over a handful of records an hour and a day.
    /// </summary>
    public sealed partial class WealthDirector : MonoBehaviour
    {
        public static IModLogger Logger;
        public static WealthDirector Instance { get; private set; }
        public const string TestKey = "reallife:wealth_test";

        private static readonly int HotHour = HotSpots.Slot("Wealth: the hour's pass");

        private WealthState _state;
        private bool _loaded, _broken;
        private Action _onSave;
        private int _lastHour = -1;
        private string _beforeTests;

        public static void Attach(GameObject root, IModLogger logger)
        {
            Logger = logger;
            WealthGame.Logger = logger;
            root.AddComponent<WealthDirector>();
        }

        /// <summary>True while a save is read, the option is on and nothing has failed.</summary>
        public bool Running => _loaded && !_broken && Settings.Wealth;

        /// <summary>The state in use. Read it only while <see cref="Running"/>.</summary>
        public WealthState State => _state;

        private void Awake()
        {
            Instance = this;
            _onSave = OnSave;
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            SaveHook.Drop(_onSave);
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private IEnumerator Tick()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return wait;
                if (_broken)
                {
                    continue;
                }
                try
                {
                    Look();
                }
                catch (Exception e)
                {
                    _broken = true;
                    Logger?.Error(e);
                    Logger?.Warn("Wealth: switched off for this session after the error above. The save keeps the gifts as they were.");
                }
            }
        }

        private void Look()
        {
            var game = InstanceBehavior<GameManager>.Instance;
            if (game == null || game.playerController == null || SaveGameManager.Current == null || LoadScene.isLoading || !ModState.Loaded || !SocialState.Loaded)
            {
                return;
            }
            if (!Settings.Wealth)
            {
                if (_loaded)
                {
                    PutAway();
                }
                return;
            }
            if (!_loaded)
            {
                Load();
            }
            SaveHook.Keep(_onSave);
            int day = WealthGame.DayNow, hour = TimeHelper.CurrentHour, stamp = day * 24 + hour;
            if (stamp != _lastHour)
            {
                _lastHour = stamp;
                Pass(day);
            }
        }

        private void Load()
        {
            GameInstance save = SaveGameManager.Current;
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            _state = WealthStore.Load(save.modData, out int version) ?? new WealthState();
            if (_state.Seed == 0)
            {
                _state.Seed = WealthRules.SeedOf(SocialState.CastSeed);   // from the social life's seed the save holds: a reload before the first save gives the same answers
                if (_state.Seed == 0)
                {
                    _state.Seed = UnityEngine.Random.Range(1, int.MaxValue);   // the social life not read yet: once a save, then kept
                }
            }
            _state.LastDay = 0;
            _beforeTests = save.modData.TryGetValue(TestKey, out string before) && !string.IsNullOrEmpty(before) ? before : null;
            _loaded = true;
            _lastHour = -1;
            Logger?.Info("Wealth: " + (version > 0 ? "read the save's line (version " + version + "): " + _state.People.Count + " person(s) touched by gifts" : "nothing given yet") + ".");
        }

        private void OnSave()
        {
            try
            {
                if (_loaded)
                {
                    Write();
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void Write()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null)
            {
                return;
            }
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            save.modData[WealthStore.Key] = WealthStore.Write(_state);
            if (_beforeTests != null)
            {
                save.modData[TestKey] = _beforeTests;
            }
            else
            {
                save.modData.Remove(TestKey);
            }
        }

        // The option was switched off: the line stays as it is, nothing runs, no button is shown and no hint is sent. A gift the cast was already leaning for waits.
        private void PutAway()
        {
            Write();
            _loaded = false;
            Logger?.Info("Wealth: switched off; the gifts are kept in the save and go on when it is on again.");
        }

        /// <summary>Forgets everything of this save. The next look opens the feature afresh.</summary>
        public void Forget()
        {
            GameInstance save = SaveGameManager.Current;
            if (save != null && save.modData != null)
            {
                save.modData.Remove(WealthStore.Key);
                save.modData.Remove(TestKey);
            }
            _state = new WealthState();
            _beforeTests = null;
            _loaded = false;
        }

        // ---- the hour

        // The day's pass when the day is new, then who leans for more or asks again: one ask at most, only when the one place for an ask is free.
        private void Pass(int day)
        {
            using var hotSpot = HotSpots.Time(HotHour);
            if (_state.LastDay != day)
            {
                WealthDesk.Days(_state, WealthGame.World);
            }
            if (!WealthDesk.Hints(_state, WealthGame.World))
            {
                WealthDesk.Demands(_state, WealthGame.World);
            }
        }

        // ---- somebody let go

        /// <summary>
        /// The player lost touch with whoever had this place in the social life's cast (Wiring: SocialLinks.WealthForget), or the played heir left it: what money did between them
        /// (the gifts and their window, the paid plans, the night they knew of) goes before somebody new takes the slot. Works on the save's line while the option is off, so that
        /// nothing comes back with it. True when anything was dropped.
        /// </summary>
        public bool ForgetPerson(int person)
        {
            if (_loaded && _state != null)
            {
                return WealthStore.Drop(_state, person);
            }
            GameInstance save = SaveGameManager.Current;
            if (save == null || save.modData == null || !save.modData.ContainsKey(WealthStore.Key))
            {
                return false;
            }
            WealthState line = WealthStore.Load(save.modData, out _);
            if (line == null || !WealthStore.Drop(line, person))
            {
                return false;
            }
            save.modData[WealthStore.Key] = WealthStore.Write(line);
            return true;
        }

        // ---- a night somebody knows of, and the City Ledger

        /// <summary>
        /// The love life says the player had an awkward or a regretted night while taken: the other person knows of it, and may be paid to keep it quiet. Read only while wealth runs.
        /// </summary>
        public void Knows(int person, int nightDay)
        {
            if (Running)
            {
                WealthDesk.Knows(_state, WealthGame.World, person, nightDay);
            }
        }

        /// <summary>Whether this person took the player's money for their time these days (the love life has no offer from them after an evening then).</summary>
        public bool PaidCompany(int person) => Running && WealthRules.PaidCompany(_state.PersonOf(person, false), SocialLife.Day);

        /// <summary>The morning's pieces for the City Ledger: each rival's secret that did not hold and came out yesterday, once. Empty while wealth is off.</summary>
        public void Stories(int day, List<WealthStory> into)
        {
            into.Clear();
            if (Running)
            {
                WealthDesk.Stories(_state, day, into);
            }
        }

        // ---- the hospital's desk

        /// <summary>
        /// The price of the hospital's fast lane for a wait of so many minutes and a visit that costs <paramref name="fee"/>, today's whole money; 0 when it is not put to the player (the
        /// option is off, an appointment is kept, the desk is strict today, or the wallet cannot hold the fee, the price and the investors' floor).
        /// </summary>
        public int FastOffer(int minutes, int fee)
        {
            if (!Running)
            {
                return 0;
            }
            int price = WealthRules.FastPrice(WealthGame.Level);
            bool offered = WealthRules.FastOffered(_state.Seed, WealthGame.DayNow, minutes, fee, price, WealthGame.Cash, WealthGame.ReservedNow);
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Wealth check (the hospital desk, a wait of " + minutes + " minutes, a fee of " + fee + "): "
                             + (offered ? "the fast lane at " + price + " is put to the player" : "no offer (strict desk, an appointment kept or too little money)") + ": PASS");
            }
            return offered ? price : 0;
        }

        /// <summary>
        /// The fast lane is paid for: the price through the one money door. False, nothing taken, when the wallet cannot hold the price and the visit's fee by now (the question box
        /// leaves the clock running).
        /// </summary>
        public bool FastPay(int price, int fee)
        {
            if (!Running || price <= 0 || price != WealthRules.FastPrice(WealthGame.Level) || !WealthRules.FastCovers(WealthGame.Cash, WealthGame.ReservedNow, fee, price))
            {
                return false;
            }
            bool paid = WealthGame.PayNow(price, WealthDesk.FastKey);
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Wealth check (the fast lane paid for, " + price + "): " + (paid ? "taken through the one money door: PASS" : "not taken (the wallet could not hold it)"));
            }
            return paid;
        }
    }
}
