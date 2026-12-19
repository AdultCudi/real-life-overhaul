using System;
using System.Collections;
using System.Collections.Generic;
using BAModAPI;
using Entities;
using UI.Load;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Keeps the game's morning deliveries whole (the why is in <see cref="HourRules"/>). The game's hour pass runs the wholesale
    /// and import deliveries once a day, at 08:00, after everything its own and other mods' handlers of the hour event do; one
    /// throw before them, or in an earlier delivery, and every later contract keeps a day in the past with nothing brought, every
    /// morning. This watches the hours (the hour event opens one, the game's "ba:gameevent_newhour" closes it, so an hour that
    /// never closed was stopped, also in a time skip, and also when another mod's handler threw before this mod's), and once an
    /// hour looks at the player's orders: one that is on with its delivery hour behind it was not reached, and is brought by the
    /// game's own steps, each record in a try of its own, never twice. Logged each time with what is known of the stop, and told
    /// to the player once a day. An order already stuck when a save is loaded (its day before the day the save was loaded on) is different on
    /// purpose (see <see cref="HourRules"/>): it is not brought and not paid, it is given a new day (a regular one the next Monday) and the player is told once. A game whose passes run is
    /// never touched. The game's pricing plans are updated in the hour event, before the game's own step, each in a try of its own, so
    /// a fault in one (a shop of a business type the game does not know) no longer ends the hour before its deliveries. A regular order
    /// that comes on another day than its Monday (a late lorry's) keeps its standing amounts, held from the hour event to the end of the
    /// hour. On a Going Public guest nothing is done.
    /// COST: no Update; a one-second real-time timer keeping two handlers; the hour event is one assignment and a few comparisons a
    /// pricing plan (the update itself, once a day a plan, is the game's own work done a moment earlier), the game's events one string
    /// comparison each; once a game hour a pass over the contracts and plans.
    /// </summary>
    public sealed class HourWatch : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "HourWatch", typeof(HourWatch));   // its handlers and timer

        public static IModLogger Logger;

        /// <summary>
        /// Told around the look's bringing of missed deliveries, true before and false after (set by Wiring/LogisticsLinks: orders that come in parts on chosen
        /// days are held to their part, as in the game's own delivery hour, and put back). It does not throw.
        /// </summary>
        public static Action<bool> Bringing;

        /// <summary>
        /// The standing amount of a wholesale order's line (set by Wiring/LogisticsLinks): the line may be held to a part of it for this hour's delivery, and what a
        /// late delivery brings may be more than the whole, so the line's own amount is not what to keep. Null until linked. It does not throw.
        /// </summary>
        public static Func<DeliveryContractItem, int> Standing;

        private const string NewHourEvent = "ba:gameevent_newhour";   // the game's own end of an hour's pass
        private const float ReadyAfter = 4f;                           // seconds of real time after a save is first seen: the game's world is up by then

        private static readonly int HotScan = HotSpots.Slot("Core: HourWatch, the hour's look at the deliveries");
        private static readonly int HotPricing = HotSpots.Slot("Core: HourWatch, the game's pricing plans updated in the hour event (the game's own work, done earlier)");

        private readonly HourLook _look = new HourLook();   // the marks, the hour last looked at, what was told, the day the save was loaded on
        private readonly DeliveryRun _wholesale = new DeliveryRun();
        private readonly DeliveryRun _imports = new DeliveryRun();
        private readonly DeliveryRun _pricing = new DeliveryRun();
        private Action _onHour, _hourSeen;
        private Action<string> _onGameEvent, _gameEventSeen;
        private GameInstance _of;      // the save the marks and the records tried belong to
        private float _readyAt;        // real time before which nothing is done in that save
        private bool _pricingOff;      // the pricing step broke in reading the plans: off for this session; the delivery watch goes on
        private bool _holdOff;         // keeping the amounts of an order that comes on another day broke: off for this session, the same way

        private static GameInstance Save => SaveGameManager.Current;

        private void Awake()
        {
            _onHour = Guard.Wrap(FrameGuard, OnHour);
            _onGameEvent = Guard.Wrap<string>(FrameGuard, OnGameEvent);
            StartCoroutine(Guard.Routine(Tick()));
        }

        private void OnDestroy()
        {
            GlobalEvents.onNewHour -= _onHour;
            GameEvent.onGameEventTriggered -= _onGameEvent;
        }

        private IEnumerator Tick()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (true)
            {
                yield return wait;
                if (FrameGuard.Off || Save == null || LoadScene.isLoading || !ModState.Loaded)
                {
                    continue;
                }
                EventHold.Keep(ref GlobalEvents.onNewHour, _onHour, ref _hourSeen);   // the game empties its events on every load
                EventHold.Keep(ref GameEvent.onGameEventTriggered, _onGameEvent, ref _gameEventSeen);
                try
                {
                    Look();
                }
                catch (Exception e)
                {
                    Guard.Fail(FrameGuard, e);
                }
            }
        }

        // The hour event: this hour has opened as far as this mod's handler knows; then the game's pricing plans that are due are updated, before the
        // game's own step does them a few steps later in the same pass (the one that, when it throws, ends the hour before its deliveries).
        private void OnHour()
        {
            GameInstance save = Save;
            if (save == null)
            {
                return;
            }
            _look.Marks.Open(HourRules.Abs(save.Day, save.Hour));
            if (GoingPublic.IsGuest)
            {
                return;
            }
            Amounts(save);
            if (!_pricingOff)
            {
                PricePlans(save);
            }
        }

        // The standing amounts of a regular order that comes on another day than its Monday: kept before the game's pass (save given), put back after it
        // (null). In a try of its own for the same reason as the pricing plans below.
        private void Amounts(GameInstance before)
        {
            if (_holdOff)
            {
                return;
            }
            try
            {
                if (before != null)
                {
                    HourWatchGame.HoldOtherDay(before, before.Day, before.Hour);
                    return;
                }
                int back = HourWatchGame.LetGo();
                if (back > 0)
                {
                    Logger?.Info("Hour watch: a regular wholesale order came on another day than a Monday; " + back + " line(s) of goods keep the amounts they had, counted to the week before.");
                }
            }
            catch (Exception e)
            {
                _holdOff = true;
                Logger?.Warn("Hour watch: keeping the amounts of an order that comes on another day than its Monday is off for this session after an error; the delivery watch goes on.");
                Logger?.Error(e);
            }
        }

        // Each plan in a try of its own inside the rules; this one only keeps a fault of the reading from reaching the guard, which would switch the watch off.
        private void PricePlans(GameInstance save)
        {
            try
            {
                using var hotSpot = HotSpots.Time(HotPricing);
                _pricing.Clear();
                HourWatchGame.PricePlans(save, save.Day, save.Hour, _pricing);
                if (_pricing.Dropped > 0)
                {
                    Logger?.Warn("Hour watch: " + _pricing.Dropped + " null entry(ies) taken out of the game's list of pricing plans, at " + HourRules.Places(_pricing.DroppedAt)
                                 + ". The game's own hourly step stops on a null plan every hour, and with it the hour's deliveries.");
                }
            }
            catch (Exception e)
            {
                _pricingOff = true;
                Logger?.Warn("Hour watch: the pricing plans' step is off for this session after an error in reading them; the delivery watch goes on.");
                Logger?.Error(e);
            }
        }

        // The game's end of an hour's pass: this hour closed.
        private void OnGameEvent(string name)
        {
            if (name != NewHourEvent)
            {
                return;
            }
            GameInstance save = Save;
            if (save != null)
            {
                _look.Marks.Close(HourRules.Abs(save.Day, save.Hour));
                Amounts(null);
            }
        }

        // A save just loaded: nothing seen of it, and what was tried in another is forgotten.
        private void Begin(GameInstance save)
        {
            _of = save;
            _look.Begin(save.Day);   // the day the clock shows now: an order due before it was stuck before this load, whenever the first look is made
            _wholesale.Clear();
            _imports.Clear();
            HourWatchGame.Forget();
            _pricing.Clear();
            _readyAt = Time.unscaledTime + ReadyAfter;
        }

        // Between frames, so no pass is under way: the hours the clock has passed are accounted for, and once an hour the lists are looked at.
        private void Look()
        {
            GameInstance save = Save;
            if (!ReferenceEquals(_of, save))
            {
                Begin(save);
            }
            if (GoingPublic.IsGuest)
            {
                _look.Marks.Clear();   // the host's game runs the deliveries and the clock is the host's
                return;
            }
            Amounts(null);   // a pass that stopped after a delivery never closed its hour
            int day = save.Day, hour = save.Hour;
            if (!_look.Arrive(day, hour, Time.unscaledTime >= _readyAt && HourWatchGame.Ready))
            {
                return;
            }
            using var hotSpot = HotSpots.Time(HotScan);
            _wholesale.Clear();
            _imports.Clear();
            Bringing?.Invoke(true);
            int brought = HourWatchGame.Mend(save, day, hour, _look.LoadDay, _wholesale, _imports, out int weekCleared);   // what is due before the load's day was stuck before it
            Bringing?.Invoke(false);
            bool acted = _wholesale.Acted || _imports.Acted || weekCleared > 0;
            Report(day, hour, brought, weekCleared, acted);
            _look.Marks.Clear();
        }

        // The line for the log and, once a day, the notice.
        private void Report(int day, int hour, int brought, int weekCleared, bool acted)
        {
            if (!_look.ToLog(day, acted, Meta.Dev.Verbose))
            {
                return;
            }
            Logger?.Warn(HourRules.Line(day, hour, HourRules.Stopped(_look.Marks), _wholesale, _imports, weekCleared));
            LogFault("wholesale", _wholesale);
            LogFault("import", _imports);
            if (_look.TellLate(day, brought))
            {
                var data = new Dictionary<string, string>(1) { { "count", brought.ToString() } };
                Notifications.Show(NotificationType.Warning, "reallife_hourwatch_note_late", data, 14f, null, null, true, false);
            }
            int stuck = _wholesale.Moved + _imports.Moved;
            if (stuck > 0)
            {
                // Once a load: only an order stuck before the load is given a new day, so it is told as it is moved. Brought orders in the same look are told by the notice above.
                var data = new Dictionary<string, string>(1) { { "count", stuck.ToString() } };
                Notifications.Show(NotificationType.Warning, "reallife_hourwatch_note_stuck", data, 14f, null, null, true, false);
            }
        }

        // The stack of the first record of a run that threw: what will settle the cause.
        private static void LogFault(string what, DeliveryRun run)
        {
            if (run.First != null)
            {
                Logger?.Warn("Hour watch: the first " + what + " record that threw (" + run.Threw + " in all, at " + HourRules.Places(run.ThrewAt) + ") threw this:");
                Logger?.Error(run.First);
            }
            if (run.After != null)
            {
                Logger?.Warn("Hour watch: the step after the " + what + " records (the game's arrival notice and its cargo event), which belongs to none of them, threw this:");
                Logger?.Error(run.After);
            }
        }
    }
}
