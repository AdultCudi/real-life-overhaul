using System;
using System.Collections;
using BAModAPI;
using UI.Load;
using UnityEngine;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods (docs/features/goods.md) in a city. When the city stands, and whenever the option or a Going Public session's
    /// rule changes what is allowed, the goods are given to or taken from the shops' kinds, the shelves, the importers and the
    /// market (GoodsGame.Apply). Each day their sales ratios follow the season and the two holidays, and the wholesale stores'
    /// and the rivals' ranges are made again, ten places a step, both behind the turn of the day (Core/DaySpread); once the game
    /// has valued the rivals' shops for the day, what they earned with the goods is added, a shop a step. When the player walks
    /// into a wholesale store or a rival's shop that lists goods, its spare shelves sell them. No Update:
    /// a once-a-second look compares a few numbers, and the installation firms' few orders with those of the look before: a shop
    /// a firm has furnished from a blueprint gets its goods. What a save keeps of the goods is GoodsGame.Save's; this only sees that
    /// what a save's step took out of the game's lists is back in them a frame later, should the game's own word that the file
    /// is written not have come.
    /// </summary>
    public sealed class GoodsDirector : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("goods", "GoodsDirector", typeof(GoodsDirector));
        private static readonly int HotTick = HotSpots.Slot("Goods: GoodsDirector.Tick");
        private static readonly int HotDay = HotSpots.Slot("Goods: the day's ratios");
        private static readonly int HotLists = HotSpots.Slot("Goods: the shops' ranges");
        private static readonly int HotEarn = HotSpots.Slot("Goods: the rivals' day");
        private static readonly int HotEnter = HotSpots.Slot("Goods: GoodsDirector.OnEnter");

        public static IModLogger Logger;
        public static GoodsDirector Instance { get; private set; }

        private readonly WaitForSecondsRealtime _wait = new WaitForSecondsRealtime(1f);
        private readonly EarnDay _earn = new EarnDay();
        private Func<bool> _dayStep, _listsStep, _earnStep;
        private Action<Address> _onEnter, _enterSeen;
        private GameInstance _appliedFor;
        private bool _on;         // the goods trade in this city (the option and the session's rule at the last apply)
        private bool _planned;    // the day's pass over the shops has its plan
        private bool _earnPlanned;   // the pass over what the rivals earned has its plan
        private bool _afterSave;  // a look a frame after a save is under way
        private int _day = -1;    // the day whose ratios and ranges are made or queued

        /// <summary>The goods were given to this city (or held back from it, with the option off).</summary>
        public static bool Applied => Instance != null && Instance._appliedFor != null && ReferenceEquals(Instance._appliedFor, SaveGameManager.Current);

        /// <summary>The goods trade in this city.</summary>
        public static bool On => Applied && Instance._on;

        /// <summary>The day of the rivals' shops still lacks what they earned with the goods. A guest of a Going Public session leaves the rivals' books to its host.</summary>
        public static bool Owes
        {
            get
            {
                GameInstance save = SaveGameManager.Current;
                return On && Instance.Keeps && Instance._earn.Owed(save.Day, save.Hour);
            }
        }

        private bool Keeps => _on && !FrameGuard.Off && !GoingPublic.IsGuest;

        private void Awake()
        {
            Instance = this;
            _dayStep = DayStep;
            _listsStep = ListsStep;
            _earnStep = EarnStep;
            _onEnter = Guard.Wrap<Address>(FrameGuard, OnEnter);
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            DaySpread.Shared.Drop(this);
            GlobalEvents.onEnterBuildingDelayed -= _onEnter;
            if (Instance == this)
            {
                Instance = null;
            }
            Guard.Step("the goods a save's step kept aside, back in the save", GoodsGame.SaveEnd);
            Guard.Step("the goods taken out of the game's shops", GoodsGame.Withdraw);
        }

        private IEnumerator Tick()
        {
            while (true)
            {
                yield return Hurry() ? null : _wait;
                if (GoodsGame.SaveOpen)
                {
                    GoodsGame.AfterSave();   // whatever is switched off: nothing a save's step took out stays out
                }
                if (FrameGuard.Off)
                {
                    continue;
                }
                using var hotSpot = HotSpots.Time(HotTick);
                try
                {
                    Look();
                }
                catch (Exception e)
                {
                    Guard.Fail(FrameGuard, e, this);
                }
            }
        }

        // After midnight, while the game values the rivals' shops (some dozens of frames): the goods' part follows in the next one, not up to a second later, since
        // the passes that take the day's costs off wait for it.
        private bool Hurry()
        {
            GameInstance save = SaveGameManager.Current;
            return save != null && ReferenceEquals(_appliedFor, save) && Keeps && _earn.Waits(save.Day, save.Hour);
        }

        private void Look()
        {
            if (PropLibrary.Settled && (GoodsLook.Pending > 0 || GoodsShelf.Pending > 0))
            {
                GoodsLook.DressWaiting();    // the models are read: the goods made before they were get theirs
                GoodsShelf.DressWaiting();
            }
            GameInstance save = SaveGameManager.Current;
            if (save == null || LoadScene.isLoading || !ModState.Loaded || Meta.SaveTools.Dormant)
            {
                return;
            }
            EventHold.Keep(ref GlobalEvents.onEnterBuildingDelayed, _onEnter, ref _enterSeen);
            bool on = GoodsGame.Allowed();
            if (!ReferenceEquals(_appliedFor, save) || _on != on)
            {
                Apply(save, on);
            }
            else if (_day != save.Day)
            {
                _day = save.Day;
                Queue();
            }
            if (Keeps && _earn.Start(save.Day, save.Hour, RivalBooks.Valuing))
            {
                _earnPlanned = false;
                DaySpread.Shared.Add(this, "Goods: the rivals' day", _earnStep, Time.frameCount, HotEarn);
            }
            GoodsGame.LookAtOrders(save, _on);
        }

        // The city stands, or what is allowed changed: the goods in or out, the day's ratios written, the shops' ranges queued.
        private void Apply(GameInstance save, bool on)
        {
            DaySpread.Shared.Drop(this);
            _planned = false;
            _on = on;
            _appliedFor = save;
            _day = save.Day;
            _earn.Begin(save.Day);
            GoodsGame.Apply(on);
            GoodsGame.WriteRatios(on, save.Day);
            if (on)
            {
                DaySpread.Shared.Add(this, "Goods: the shops' ranges", _listsStep, Time.frameCount, HotLists);
            }
            if (Meta.Dev.Verbose)
            {
                bool pass = GoodsGame.Registered == GoodsCatalogue.All.Length && (!on || (GoodsGame.TypesGiven > 0 && GoodsGame.ShelvesGiven > 0));
                Logger?.Info("Goods check (city load): " + GoodsGame.Summary() + ", the goods " + (on ? "trade" : "do not trade") + " here: " + (pass ? "PASS" : "FAIL"));
            }
        }

        // The day turned: the ratios of the new day, then the ranges, each in a later frame than the game's midnight.
        private void Queue()
        {
            DaySpread.Shared.Flush(this);   // a pass still owed to the day before is finished first
            DaySpread.Shared.Add(this, "Goods: the day's ratios", _dayStep, Time.frameCount, HotDay);
            if (_on)
            {
                DaySpread.Shared.Add(this, "Goods: the shops' ranges", _listsStep, Time.frameCount, HotLists);
            }
        }

        private bool DayStep()
        {
            GameInstance save = SaveGameManager.Current;
            if (save != null && ReferenceEquals(_appliedFor, save))
            {
                try
                {
                    GoodsGame.WriteRatios(_on, save.Day);
                    if (_on)
                    {
                        GoodsGame.FlowersMain(save);   // nothing to do unless the city's layouts were still being read when the goods came
                        GoodsTests.TellRunUp(save);
                    }
                }
                catch (Exception e)
                {
                    Guard.Fail(FrameGuard, e, this);
                }
            }
            return true;
        }

        // The pass over the wholesale stores and the rivals' shops: its plan in one step (a walk over the city's places), then ten
        // places a step. True when the pass is done or there is nothing to do.
        private bool ListsStep()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null || !ReferenceEquals(_appliedFor, save) || !_on || FrameGuard.Off)
            {
                _planned = false;
                return true;
            }
            try
            {
                if (!_planned)
                {
                    GoodsGame.ListsPlan(save);
                    _planned = true;
                    return false;
                }
                if (!GoodsGame.ListsStep())
                {
                    return false;
                }
                GoodsGame.StandHere();   // the room the player stood in while its place got its list
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
            _planned = false;
            _earn.Ready(save.Day);
            return true;
        }

        // What the rivals' shops earned with the goods: its plan in one step (a walk over the city's places), then a shop a step. It ends by itself when the day does.
        private bool EarnStep()
        {
            GameInstance save = SaveGameManager.Current;
            try
            {
                if (save != null && ReferenceEquals(_appliedFor, save) && Keeps && _earn.Goes(save.Day, save.Hour))
                {
                    if (!_earnPlanned)
                    {
                        GoodsGame.EarnPlan(save);
                        _earnPlanned = true;
                        return false;
                    }
                    if (!GoodsGame.EarnStep(save.Day))
                    {
                        return false;
                    }
                    if (Meta.Dev.Verbose)
                    {
                        Logger?.Info("Goods: day " + save.Day + ", " + GoodsGame.EarnedShops + " of the rivals' shops earned " + GoodsGame.EarnedMoney.ToString("0") + " with the goods.");
                    }
                }
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
            _earnPlanned = false;
            _earn.Done();
            return true;
        }

        // The game has built the room the player walked into: where the place lists goods, its spare shelves sell them by hand.
        private void OnEnter(Address address)
        {
            using var hotSpot = HotSpots.Time(HotEnter);
            if (!_on || FrameGuard.Off)
            {
                return;
            }
            try
            {
                GoodsGame.Stand(InstanceBehavior<BuildingManager>.Instance);
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        /// <summary>
        /// A save's step took the goods out of the save's lists. They go back when the game says the file is written, which is
        /// before its save call returns; should that word not come, a frame later.
        /// </summary>
        public static void SaveWritten()
        {
            GoodsDirector director = Instance;
            if (director != null && !director._afterSave && director.isActiveAndEnabled)
            {
                director._afterSave = true;
                director.StartCoroutine(Guard.Routine(director.AfterSave()));
            }
        }

        private IEnumerator AfterSave()
        {
            yield return null;
            _afterSave = false;
            GoodsGame.AfterSave();
        }

        /// <summary>The option switched: the goods are given or taken at the next look, within a second.</summary>
        public static void Switch(bool on)
        {
            Settings.Goods = on;
            Logger?.Info("Goods: the option is " + (on ? "on: the shops, the wholesale stores, the importers and the rivals have the goods"
                : "off: nobody offers the goods any more, and what is held of them stays where it is") + ".");
        }
    }
}
