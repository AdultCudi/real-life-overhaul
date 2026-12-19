using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using BAModAPI;
using RealLifeOverhaul.GameUi;
using UI.Load;
using UnityEngine;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>One row the Planner shows about the group, made on the day event and when the player changes something.</summary>
    public struct HoldingAlert
    {
        public int A, B;        // what it is and which one: the Planner's id for the row
        public int Day;
        public string Title, What, Money, IfMissed;
    }

    /// <summary>
    /// The holding company: keeps the group going. Per frame: nothing, it has no Update; a coroutine wakes once a second for a dozen comparisons while idle, and the credit side's
    /// day event does the rest (the day's books of the businesses, the pool, the head office, the board, the seat). The app's install runs in a second of its own. A fault switches the
    /// feature off for the session. The group is a ledger and a set of rules over the game's own businesses: no money ever moves between two of them.
    /// </summary>
    public sealed partial class HoldingDirector : MonoBehaviour
    {
        public const string AppId = "RealLifeHolding";
        public const int TabOverview = 0, TabCompanies = 1, TabDeals = 2, TabSynergies = 3, TabLog = 4;

        private static readonly string[] AppGlyphs = { "Icon-Building", "Icon-Neighborhood", "Icon-Shop" };
        private static readonly int HotSecond = HotSpots.Slot("Economy: HoldingDirector.Second");
        private static readonly int HotStart = HotSpots.Slot("Economy: HoldingDirector start (the save's group and the businesses read)");
        private static readonly int HotDay = HotSpots.Slot("Economy: HoldingDirector.OnDay");

        public static IModLogger Logger;
        public static HoldingDirector Instance { get; private set; }

        private readonly List<HoldingBiz> _biz = new List<HoldingBiz>(16);
        private readonly List<HoldingBiz> _pool = new List<HoldingBiz>(16);
        private readonly List<HoldingHq> _hqs = new List<HoldingHq>(4);
        private readonly List<HoldingAlert> _alerts = new List<HoldingAlert>(8);

        private HoldingFile _file;
        private string _beforeTests;        // the group's line before the first test tool changed it; null with no test change in place
        private bool _lineGone;             // the test tool put back "no group": the line a test made is taken out of the save at the next write
        private bool _running;
        private bool _broken;               // a fault: off for the session
        private bool _question, _taxLate;
        private bool _unlockWas, _unlockKnown;
        private Action _onSave, _onDay;
        private int _revision;

        /// <summary>True while the group's part is running: the option is on and nothing has failed.</summary>
        public bool Running => _running;

        /// <summary>The group as kept; null while the feature is not running or no group or draft exists.</summary>
        public HoldingFile File => _running ? _file : null;

        /// <summary>Moves whenever something a page shows may have changed.</summary>
        public int Revision => _revision;

        public IReadOnlyList<HoldingAlert> Alerts => _alerts;

        /// <summary>A business moved to another building (BusinessMoves): the group's records of it follow. Returns the records moved.</summary>
        public int BusinessMoved(string from, string to, bool replaced)
        {
            return _file != null ? _file.Moved(from, to, replaced) : 0;
        }

        private static GameInstance Save => SaveGameManager.Current;
        private static bool Verbose => Meta.Dev.Verbose;

        /// <summary>True while the group is signed and seated, the feature running and no shared session on: the rules of the group act on the game.</summary>
        public static bool On => Instance != null && Instance._running && Instance._file != null && Instance._file.Seated && !GoingPublic.InSession;

        public static void Attach(GameObject root, IModLogger logger)
        {
            Logger = logger;
            HoldingGame.Logger = logger;
            Guard.Add<HoldingDirector>(root);
        }

        private void Awake()
        {
            Instance = this;
            GameSprites.Want(AppGlyphs);   // asked for before the one look behind the loading screen (GameSprites.Prewarm)
            _onSave = OnSave;
            _onDay = OnDay;
            EconomyDirector.AfterDay += _onDay;
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            EconomyDirector.AfterDay -= _onDay;
            SaveHook.Drop(_onSave);
            if (Instance != this)
            {
                RemoveApp();
                return;   // another city's director has started since: the state is its
            }
            try
            {
                StandDown("the city is unloading", false, false);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                _running = false;
            }
            Instance = null;
        }

        private IEnumerator Tick()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return wait;
                using var hotSpot = HotSpots.Time(HotSecond);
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
                    Fault("the timer", e);
                }
            }
        }

        private void Look()
        {
            if (Save == null || LoadScene.isLoading || !ModState.Loaded)
            {
                return;
            }
            EconomyDirector credit = EconomyDirector.Instance;
            if (!Settings.Economy || !Settings.EconomyHolding || credit == null || !credit.Running)
            {
                if (_running)
                {
                    StandDown(!Settings.EconomyHolding ? "the option is off" : "the credit side is not running", true, true);
                }
                return;
            }
            if (!_running)
            {
                using (HotSpots.Time(HotStart))
                {
                    StartUp();
                }
                SaveHook.Keep(_onSave);
                return;   // the app goes on the phone at the next second, in a frame of its own
            }
            SaveHook.Keep(_onSave);
            if (_app == null && !_gaveUp)
            {
                Install();
            }
            if (HoldingGame.InSession != _inSession)
            {
                _inSession = HoldingGame.InSession;
                Changed();   // the pages say it stands down, or take it back
            }
        }

        private bool _inSession;

        private void StartUp()
        {
            GameInstance save = Save;
            int today = save.Day;
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            HoldingFile file = HoldingStore.Load(save.modData, HoldingCatalogue.Key, out int version);
            _beforeTests = save.modData.TryGetValue(HoldingCatalogue.TestKey, out string before) && !string.IsNullOrEmpty(before) ? before : null;
            if (file != null)
            {
                file.LastDay = today;   // days that passed while this was off are not counted
            }
            _file = file;
            _running = true;
            _unlockKnown = false;
            _inSession = HoldingGame.InSession;
            HoldingBridges.Sessions?.Invoke(true);
            ReadGame(today);
            Seats();
            BuildAlerts(today);
            Logger?.Info("Holding: " + (file == null ? "no group in this save" : "group loaded (version " + version + ")") + " on day " + today
                         + (file != null ? ": " + (file.Signed ? "signed on day " + file.Incorporated + ", " + file.Subs.Count + " subsidiary(ies), " + file.Companies() + " company(ies)"
                         : "a draft only") + "." : ".") + " " + _biz.Count + " business(es) read, " + _hqs.Count + " HQ(s).");
        }

        // Every figure the feature kept is the game's own again: nothing of the group's is in the game's numbers, so this is only the sessions and the app.
        private void StandDown(string why, bool tell, bool keep)
        {
            bool was = _running;
            if (keep && _running && Save != null)
            {
                Write(Save);
            }
            _running = false;
            DaySpread.Shared.Drop(this);   // the talks' day, if it is still queued
            HoldingBridges.Sessions?.Invoke(false);
            _alerts.Clear();
            RemoveApp();
            if (was && (tell || Verbose))
            {
                Logger?.Info("Holding check (restored, " + why + "): the group's desk sessions taken out, the pool's cover and the links off, no cost charged: PASS");
            }
        }

        /// <summary>A fault: one line, and nothing more of the feature this session.</summary>
        private void Fault(string where, Exception e)
        {
            _broken = true;
            Logger?.Error(e);
            try
            {
                StandDown("a fault", false, false);
            }
            catch (Exception second)
            {
                Logger?.Error(second);
                _running = false;
            }
            Logger?.Warn("Holding: switched off for this session after an error in " + where + ". The group's cover and links are off; no business, wage or price was changed by it.");
        }

        // The game is read: the businesses and their books, the HQs, and whether the investors' board or the tax office have something open.
        private void ReadGame(int day)
        {
            HoldingGame.ReadBusinesses(_biz, _pool, day);
            HoldingGame.ReadHqs(_hqs);
            _question = SafeBool(HoldingBridges.Question);
            _taxLate = SafeBool(HoldingBridges.TaxLate);
        }

        private static bool SafeBool(Func<bool> f)
        {
            try
            {
                return f != null && f();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        private void OnSave()
        {
            try
            {
                if (_running && Save != null)
                {
                    Write(Save);
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void Write(GameInstance save)
        {
            if (save.modData == null)
            {
                save.modData = new Dictionary<string, string>();
            }
            HoldingStore.Keep(save.modData, HoldingCatalogue.Key, _file, _lineGone);
            _lineGone = false;
            if (_beforeTests != null)
            {
                save.modData[HoldingCatalogue.TestKey] = _beforeTests;
            }
            else
            {
                save.modData.Remove(HoldingCatalogue.TestKey);
            }
        }

        /// <summary>The group's record, made when the first paper is drafted.</summary>
        private HoldingFile Make()
        {
            if (_file == null)
            {
                _file = new HoldingFile { Seed = new System.Random().Next(1, int.MaxValue), LastDay = Save != null ? Save.Day : 0 };
            }
            return _file;
        }

        /// <summary>The group's seat: an HQ of the player's that is open and is the seat's place; null if there is none.</summary>
        private HoldingHq HqAt(string place)
        {
            for (int i = 0; place != null && i < _hqs.Count; i++)
            {
                if (string.Equals(_hqs[i].Place, place, StringComparison.Ordinal))
                {
                    return _hqs[i];
                }
            }
            return null;
        }

        /// <summary>The HQ the paper is made for: one that has the desks the requirement asks for, else the one with the most workstations, the first of them.</summary>
        private HoldingHq BestHq()
        {
            HoldingHq best = null;
            for (int i = 0; i < _hqs.Count; i++)
            {
                bool ready = HoldingRules.DesksMet(_hqs[i].Workstations, _hqs[i].OnRota);
                bool bestReady = best != null && HoldingRules.DesksMet(best.Workstations, best.OnRota);
                if (best == null || (ready && !bestReady) || (ready == bestReady && _hqs[i].Workstations > best.Workstations))
                {
                    best = _hqs[i];
                }
            }
            return best;
        }

        private HoldingBiz BizAt(string place)
        {
            for (int i = 0; place != null && i < _biz.Count; i++)
            {
                if (string.Equals(_biz[i].Place, place, StringComparison.Ordinal))
                {
                    return _biz[i];
                }
            }
            return null;
        }

        /// <summary>The requirements as they stand now, from the last read of the game.</summary>
        internal UnlockResult UnlockNow(out int shops, out long takings, out HoldingHq hq)
        {
            shops = 0;
            takings = 0;
            for (int i = 0; i < _biz.Count; i++)
            {
                if (_biz[i].Days >= HoldingCatalogue.UnlockDays)
                {
                    shops++;
                    takings += _biz[i].Takings30;
                }
            }
            hq = BestHq();
            var inputs = new UnlockInputs
            {
                Shops = shops, Takings = takings, HasHq = hq != null, Workstations = hq != null ? hq.Workstations : 0, OnRota = hq != null ? hq.OnRota : 0, Diploma = HoldingGame.Diploma(),
                Question = _question, TaxLate = _taxLate, InSession = HoldingGame.InSession
            };
            return HoldingRules.Unlock(inputs, HoldingGame.Level);
        }

        // The group's part of a notice: its name and the day.
        internal static string Day(int day) => FinanceText.Day(day);

        internal static string Num(long n) => n.ToString(CultureInfo.InvariantCulture);
    }
}
