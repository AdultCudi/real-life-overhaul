using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The probe's answer to "whose scripts were they". The step table has one figure for every script of the game and of
    /// every mod together; this part splits off what can be split without patching the game. The mod's own parts are timed
    /// one by one for the window through Core/HotSpots, borrowed from the session record when Developer diagnostics is off
    /// (SessionWatch.Lend), so a report taken by a player who never switched diagnostics on names them all the same. And the
    /// game's two queues of the frames after a midnight (GameManager.pendingRetailPriceRecalculations and
    /// pendingDailyValuationUpdates: ten businesses a frame each, however long ten take) are counted at the end of every
    /// frame, so the frames in which the game worked them are told from the others, with the mod's own share of each kind.
    /// What is left of the scripts' time is the game's other work and other mods', which nothing here can part.
    /// COST: nothing outside a window; inside one, two counts read twice a frame and the timing's own five microseconds.
    /// </summary>
    public sealed partial class PerfProbe
    {
        private const int WhoseParts = 30;           // parts of the mod's named at most
        private const int WhoseFirst = 10;           // of them named however small
        private const double WhosePartMs = 0.005;    // milliseconds a frame under which a later part is not named

        private bool _lent;                          // the timing runs for this window only (Developer diagnostics is off)
        private bool _timedAlone;                    // it did so at some time in the window: what the report says of it
        private Canvas.WillRenderCanvases _lookLate; // the look at a frame's end, after every script's Update
        private bool _lateHooked;
        private bool _queuesOff;                     // the game's queues cannot be read in this version of the game
        private string _queuesNote;
        private bool _inGame;                        // a game was loaded as the window opened
        private int _lookFrame;                      // the frame of the last look
        private int _pricesOpen, _valuesOpen;        // waiting as the window opened
        private int _pricesEnd, _valuesEnd;          // at the last look: the end of the frame it was in
        private int _pricesBefore, _valuesBefore;    // at the end of the frame before that one
        private int _pricesWorked, _valuesWorked;    // businesses the game took off each queue in the window
        private int _turns;                          // frames in which a queue grew: the game turned the day in them
        private double _turnMs, _turnOwnMs;          // the last of them: its length and the mod's own share of it
        private int _busyFrames, _idleFrames;        // frames in which the game took something off a queue, and the others
        private double _busyMs, _idleMs, _busyWorstMs, _idleWorstMs, _busyOwnMs, _idleOwnMs;
        private int _stepsOpen, _linesOpen, _playedOpen;   // the mod's own day work waiting as the window opened
        private string _timeOpen;                    // the game's day and time as the window opened

        private void OpenWhose()
        {
            _lent = SessionWatch.Lend();
            _timedAlone = _lent;
            HotSpots.WindowOpen();
            _queuesOff = false;
            _queuesNote = null;
            _pricesWorked = _valuesWorked = _turns = 0;
            _turnMs = _turnOwnMs = 0.0;
            _busyFrames = _idleFrames = 0;
            _busyMs = _idleMs = _busyWorstMs = _idleWorstMs = _busyOwnMs = _idleOwnMs = 0.0;
            _stepsOpen = DaySpread.Shared.Count;
            _playedOpen = DaySpread.Shared.Played;
            _linesOpen = DayLines.Waiting;
            _timeOpen = GameTime();
            _lookFrame = Time.frameCount;
            _inGame = Queues(out _pricesOpen, out _valuesOpen);
            _pricesEnd = _pricesBefore = _pricesOpen;
            _valuesEnd = _valuesBefore = _valuesOpen;
            _lookLate = _lookLate ?? new Canvas.WillRenderCanvases(Guard.Wrap(LookAtQueues));   // made once, through the guard
            Canvas.preWillRenderCanvases += _lookLate;
            _lateHooked = true;
        }

        private void CloseWhose()
        {
            LookAtQueues();   // the frame before this one is closed, if no look of this frame has closed it yet
            if (_lateHooked)
            {
                _lateHooked = false;
                Canvas.preWillRenderCanvases -= _lookLate;
            }
            HotSpots.WindowClose();
            if (_lent)
            {
                _lent = false;
                SessionWatch.LendEnd();
            }
        }

        // Each frame of the window, in the director's Update.
        private void WatchGame()
        {
            if (!HotSpots.On && SessionWatch.Lend())
            {
                _lent = _timedAlone = true;   // the record stopped inside the window: the window goes on timing by itself
            }
            LookAtQueues();
        }

        // The game's two queues counted; false where no game is loaded, or this version of the game has them no more.
        private bool Queues(out int prices, out int values)
        {
            prices = values = 0;
            if (_queuesOff)
            {
                return false;
            }
            try
            {
                return ReadQueues(out prices, out values);
            }
            catch (Exception e)
            {
                _queuesOff = true;   // a member the game has no more is thrown as the method naming it is compiled
                _queuesNote = e.GetType().Name;
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]   // by itself, so a missing member faults here and not in the caller
        private static bool ReadQueues(out int prices, out int values)
        {
            GameManager game = InstanceBehavior<GameManager>.Instance;
            bool there = game != null && SaveGameManager.Current != null;
            prices = there ? game.pendingRetailPriceRecalculations.Count : 0;
            values = there ? game.pendingDailyValuationUpdates.Count : 0;
            return there;
        }

        // A look at the queues: in the director's Update, and again as the frame's canvases are about to be drawn, which is
        // after every script's Update, so a frame's last look is its end. The first look of a new frame closes the one before.
        private void LookAtQueues()
        {
            if (!Queues(out int prices, out int values))
            {
                return;
            }
            int frame = Time.frameCount;
            if (frame != _lookFrame)
            {
                if (frame == _lookFrame + 1)
                {
                    CloseFrame(_lookFrame);
                }
                _pricesBefore = _pricesEnd;
                _valuesBefore = _valuesEnd;
                _lookFrame = frame;
            }
            _pricesEnd = prices;
            _valuesEnd = values;
        }

        // The frame before this one is whole: what the game took off its queues in it, its length, the mod's own share of it.
        private void CloseFrame(int frame)
        {
            int prices = _pricesBefore - _pricesEnd, values = _valuesBefore - _valuesEnd;
            HotSpots.Settle(Time.frameCount);
            double ms = Time.unscaledDeltaTime * 1000.0, own = HotSpots.FrameMs(frame);
            if (prices < 0 || values < 0)
            {
                _turns++;   // a queue grew: the game filled it as it turned the day
                _turnMs = ms;
                _turnOwnMs = own;
                return;
            }
            _pricesWorked += prices;
            _valuesWorked += values;
            if (prices + values > 0)
            {
                _busyFrames++;
                _busyMs += ms;
                _busyOwnMs += own;
                _busyWorstMs = Math.Max(_busyWorstMs, ms);
            }
            else
            {
                _idleFrames++;
                _idleMs += ms;
                _idleOwnMs += own;
                _idleWorstMs = Math.Max(_idleWorstMs, ms);
            }
        }

        private static string GameTime()
        {
            try
            {
                GameInstance save = SaveGameManager.Current;
                return save == null ? "no game loaded" : "day " + save.Day + " " + save.Hour.ToString("00") + ":" + ((int)save.Minute).ToString("00");   // clock-free: the log's own line, never shown
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        private static string N2(double value) => value.ToString("F2", CultureInfo.InvariantCulture);

        private static string N1(double value) => value.ToString("F1", CultureInfo.InvariantCulture);

        private void DescribeWhose(StringBuilder text, PerfWindow window, PerfLoopResult loop)
        {
            int frames = Math.Max(1, window.Frames);
            double own = HotSpots.WindowTotalMs / frames;
            text.AppendLine("  Real Life Overhaul's own scripts, every part timed by itself: each Update, coroutine, event handler and day step of the mod."
                            + " A part inside another counts under both, once in the total.");
            text.AppendLine("  " + (_timedAlone ? "Timed for this window only: Developer diagnostics is off, and nothing of the mod's is timed outside a probe."
                                : "Timed by the session record, which runs (Developer diagnostics is on)."));
            text.AppendLine("    in all " + N2(own) + " ms a frame" + (loop.Valid && loop.ScriptsMs > 0f
                                ? " of the " + PerfText.F2(loop.ScriptsMs) + " ms a frame in scripts (" + N1(own / loop.ScriptsMs * 100.0) + "%)"
                                : " (the frame's steps were not timed, so the scripts' whole time is not known)")
                            + "; its worst frame " + N2(HotSpots.WindowWorstFrameMs) + " ms; frames in which a part of it ran " + HotSpots.WindowFrames
                            + " (the window has " + window.Frames + ")");
            text.AppendLine("    ms a frame  worst frame  part");
            int named = 0;
            for (int i = 0; i < WhoseParts && HotSpots.WindowTop(i, out int slot, out double total, out double worst); i++)
            {
                if (i >= WhoseFirst && total / frames < WhosePartMs)
                {
                    break;
                }
                named++;
                text.Append("    ").Append(N2(total / frames).PadLeft(10)).Append("  ").Append(N2(worst).PadLeft(11)).Append("  ").AppendLine(HotSpots.Name(slot));
            }
            if (named == 0)
            {
                text.AppendLine("    none of the mod's scripts ran in the window");
            }
            if (loop.Valid && loop.ScriptsMs > 0f)
            {
                text.AppendLine("    what is left of the scripts' time, " + N2(Math.Max(0.0, loop.ScriptsMs - own)) + " ms a frame, is the game's own scripts and other mods'."
                                + " They cannot be told apart by time without patching the game; SCRIPTS below counts, mod by mod, the components the engine calls every frame.");
            }

            text.AppendLine("  The game's own work after a midnight: its GameManager.Update takes ten businesses a frame off two queues, however long ten take.");
            text.AppendLine("    game time " + _timeOpen + " as the window opened, " + GameTime() + " as it closed; time scale " + N2(Time.timeScale)
                            + "; businesses and buildings registered in the save " + Registered());
            if (_queuesOff)
            {
                text.AppendLine("    the queues could not be read in this version of the game (" + _queuesNote + ")");
            }
            else if (!_inGame)
            {
                text.AppendLine("    no game was loaded as the window opened");
            }
            else
            {
                text.AppendLine("    shops' prices to set against the market: " + _pricesOpen + " waiting as the window opened, " + _pricesEnd + " as it closed, " + _pricesWorked + " worked in it");
                text.AppendLine("    rivals' businesses to value: " + _valuesOpen + " waiting as the window opened, " + _valuesEnd + " as it closed, " + _valuesWorked
                                + " worked in it (the game starts on these when the prices are done)");
                text.AppendLine("    frames in which the game worked the queues: " + _busyFrames + (_busyFrames > 0
                                    ? ", " + N1(_busyMs / _busyFrames) + " ms a frame (the longest " + N1(_busyWorstMs) + "), of it the mod's own parts "
                                      + N2(_busyOwnMs / _busyFrames) + " ms"
                                    : string.Empty));
                text.AppendLine("    the other frames: " + _idleFrames + (_idleFrames > 0
                                    ? ", " + N1(_idleMs / _idleFrames) + " ms a frame (the longest " + N1(_idleWorstMs) + "), of it the mod's own parts "
                                      + N2(_idleOwnMs / _idleFrames) + " ms"
                                    : string.Empty));
                if (_turns > 0)
                {
                    text.AppendLine("    the game turned the day inside the window: that frame took " + N1(_turnMs) + " ms, of it the mod's own parts " + N2(_turnOwnMs)
                                    + " ms (it is counted in neither row above)");
                }
                text.AppendLine("    reading: " + WhoseReading());
            }
            text.AppendLine("  The mod's own day work, spread over the frames after a midnight (Core/DaySpread): " + _stepsOpen + " steps waiting as the window opened, "
                            + DaySpread.Shared.Count + " as it closed, " + (DaySpread.Shared.Played - _playedOpen) + " played in it; lines of the log held back "
                            + _linesOpen + " and " + DayLines.Waiting + "; the day's code compiled ahead: " + (DayWarm.Ready ? "yes" : "not yet"));
        }

        private static string Registered()
        {
            try
            {
                GameInstance save = SaveGameManager.Current;
                return save != null && save.BuildingRegistrations != null ? save.BuildingRegistrations.Count.ToString(CultureInfo.InvariantCulture) : "none";
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        // cautious, as the frame's reading: it names only what the numbers show
        private string WhoseReading()
        {
            if (_busyFrames == 0)
            {
                return _pricesEnd + _valuesEnd > 0
                    ? "businesses are waiting in the game's queues and none was taken in the window: the game stood still (a menu, a pause)."
                    : "the game's queues were empty and stayed so: none of its work after a midnight was under way in this window.";
            }
            double busy = _busyMs / _busyFrames, busyOwn = _busyOwnMs / _busyFrames;
            if (QueueRules.TooFew(_idleFrames))
            {
                // a frame or two is no measure (the day's own turn is often one of them, the longest of all)
                return "the game worked its queues in " + (_idleFrames == 0 ? "every frame of the window"
                           : _busyFrames + " of the window's " + (_busyFrames + _idleFrames) + " frames, and the others are too few to compare with")
                       + ". Of their " + N1(busy) + " ms a frame the mod's own parts took " + N2(busyOwn)
                       + " ms (" + N1(busy > 0.0 ? busyOwn / busy * 100.0 : 0.0) + "%); the rest is the game's work on the queues, its other scripts, other mods' and drawing.";
            }
            double idle = _idleMs / _idleFrames, idleOwn = _idleOwnMs / _idleFrames, more = busy - idle, moreOwn = busyOwn - idleOwn;
            if (more <= 1.0)
            {
                return "the frames in which the game worked its queues were no longer than the others (" + N1(busy) + " ms against " + N1(idle)
                       + " ms): the queues are not what slows this window.";
            }
            return "the frames in which the game worked its queues were " + N1(more) + " ms longer than the others (" + N1(busy) + " ms against " + N1(idle)
                   + " ms), and the mod's own parts took " + N2(Math.Abs(moreOwn)) + " ms " + (moreOwn >= 0.0 ? "more" : "less") + " in them: "
                   + (moreOwn >= more * 0.5 ? "the mod's own parts are the larger part of the difference (they are named above)."
                       : "the larger part of the difference is not the mod's own parts: it is the game's work on its queues, or what it calls from there.");
        }
    }
}
