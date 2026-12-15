using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul
{
    /// <summary>One of the game's delivery records as the rules read it: a plain copy, so the rules know no game type.</summary>
    public struct DeliveryRecord
    {
        public bool Present;   // the list holds a record at this place: a null entry of the game's list is none
        public bool Sound;     // it has what the game's own pass reads first (an import plan's importer and goods, a contract's lines)
        public bool Mine;      // the player's own, not another player's in a Going Public session
        public bool On;        // the order is on and may be brought: not one already tried today
        public bool Urgent;    // an urgent order (the game sets it for the next day); a regular one comes on a Monday
        public int Due;        // the day of its next delivery
    }

    /// <summary>What is done about one delivery record.</summary>
    public enum DeliveryStep : byte
    {
        Drop,    // a null or hollow entry taken out of the game's list, which its own pass would stop on every morning
        Bring,          // the delivery that was due and did not come, made now and paid now
        MoveUrgent,     // an urgent order stuck from before a load: its day put on the next delivery hour's; nothing brought, nothing paid
        MoveRegular,    // a regular order stuck from before a load: its day put on the game's next regular day, a Monday; nothing brought, nothing paid
        Turn            // the week's counts of its goods turned over, as the game's Monday pass turns them
    }

    /// <summary>One step on one record: the record's place in the list as it was read.</summary>
    public struct DeliveryAction
    {
        public int Index;
        public DeliveryStep Step;
        public bool Late;   // its day is on or before the latest Monday's delivery hour: that Monday's pass never reached it, so its counts were never turned
                            // (a Turn of it is then not skipped for a count of nothing)
        public bool Hold;   // a Bring of a late order made after its Monday's own day: each line's standing amount is kept as that Monday's delivery would have left it
    }

    /// <summary>What a run of steps did: counted, with the places of the records taken out and of those that threw.</summary>
    public sealed class DeliveryRun
    {
        public const int Most = 12;   // places kept for a log line

        public int Dropped, Tried, Brought, MovedRegular, MovedUrgent, Turned, Threw;
        public int Late;                 // late orders (see DeliveryAction.Late) dealt with by a delivery or a new day: the importers' week is cleared once after them
        public int RegularDay, UrgentDay;   // the new days the regular and the urgent orders were put on; 0 when none was
        public readonly List<int> DroppedAt = new List<int>(4);
        public readonly List<int> ThrewAt = new List<int>(4);
        public Exception First;   // the first fault of the run, for the log
        public Exception After;   // the fault of the step after the import plans (the arrival notice, the cargo event), which is no record's

        /// <summary>The orders put on a new day: the regular ones and the urgent ones.</summary>
        public int Moved => MovedRegular + MovedUrgent;

        /// <summary>True when the run did anything at all: a record taken out, a delivery tried, an order put on its day, a count turned, a fault.</summary>
        public bool Acted => Dropped > 0 || Tried > 0 || Moved > 0 || Turned > 0 || Threw > 0;

        public void Clear()
        {
            Dropped = Tried = Brought = MovedRegular = MovedUrgent = Turned = Threw = Late = RegularDay = UrgentDay = 0;
            DroppedAt.Clear();
            ThrewAt.Clear();
            First = After = null;
        }
    }

    /// <summary>One of the game's pricing plans as the rules read it: a plain copy, so the rules know no game type.</summary>
    public struct PlanRecord
    {
        public bool Present;    // the list holds a plan here: a null entry of the game's list is none (its hourly loop stops on it every hour)
        public bool Mine;       // the player's own, not another player's in a Going Public session
        public bool Assigned;   // it has a pricing manager: the game's own step skips a plan that has none
        public bool Due;        // its next update is behind the clock (its own IsUpdateDue)
    }

    /// <summary>What is done about one pricing plan.</summary>
    public enum PlanStep : byte
    {
        Drop,     // a null entry taken out of the game's list
        Update    // its update, done first with the error caught: it moves its next update before it works, so the game's own step skips it
    }

    /// <summary>One step on one pricing plan: the plan's place in the list as it was read.</summary>
    public struct PlanAction
    {
        public int Index;
        public PlanStep Step;
    }

    /// <summary>
    /// The game's hours as one watch sees them. The game runs each hour as one pass (GameManager.RunMainGameTick): the hour event
    /// opens it (GlobalEvents.onNewHour, the first call of it) and the game's own "ba:gameevent_newhour" closes it, as its last
    /// step. A step that throws between them, in the game's code or in another mod's handler of the hour event, leaves the rest of
    /// the pass unrun and the hour never closed; the next hour looks as if nothing happened. Game-free, checked by EconomyCheck.
    /// COST: an assignment an hour opened, a few comparisons an hour closed or looked at.
    /// </summary>
    public sealed class HourMarks
    {
        private const int Ring = 256;           // hours whose opening is remembered (a power of two)
        private const int Kept = 8;             // stopped hours kept for a log line
        private const int Longest = 24 * 400;   // hours: a gap longer than this is another clock, not a stopped hour

        private readonly int[] _opened = new int[Ring];
        private readonly int[] _stopped = new int[Kept];
        private readonly bool[] _stoppedOpened = new bool[Kept];
        private int _accounted = -1;   // the last hour closed or counted stopped; -1 until a close has been seen in this save
        private int _total;            // hours counted stopped since the last Clear
        private int _kept;             // of those, the first few are kept by place
        private bool _any;             // an hour has opened or closed since the save loaded

        public HourMarks()
        {
            Reset();
        }

        /// <summary>The hours stopped since the last <see cref="Clear"/>.</summary>
        public int Total => _total;

        /// <summary>How many of them are kept by place (the first <see cref="Kept"/>).</summary>
        public int Count => _kept;

        /// <summary>True once an hour of this save has opened or closed: the watch has seen the game's clock run, so what it finds missed after that it saw.</summary>
        public bool Any => _any;

        /// <summary>A save has loaded: nothing seen of it yet, so no hour is judged until one has closed in it.</summary>
        public void Reset()
        {
            for (int i = 0; i < Ring; i++)
            {
                _opened[i] = -1;
            }
            _accounted = -1;
            _any = false;
            Clear();
        }

        public void Clear()
        {
            _total = 0;
            _kept = 0;
        }

        /// <summary>The hour <paramref name="abs"/> (<see cref="HourRules.Abs"/>) opened as far as the mod's handler of the hour event knows.</summary>
        public void Open(int abs)
        {
            if (abs >= 0)
            {
                _opened[abs & (Ring - 1)] = abs;
                _any = true;
            }
        }

        /// <summary>True when the mod's handler of the hour event ran in that hour (it is not called when an earlier handler threw first).</summary>
        public bool Opened(int abs)
        {
            return abs >= 0 && _opened[abs & (Ring - 1)] == abs;
        }

        /// <summary>
        /// The game's own end of the hour <paramref name="abs"/>. Hours between the last one accounted for and this one never closed:
        /// a time skip that runs many hours in a frame shows its stopped hour here.
        /// </summary>
        public void Close(int abs)
        {
            if (abs < 0)
            {
                return;
            }
            _any = true;
            if (_accounted < 0 || abs <= _accounted || abs - _accounted > Longest)
            {
                _accounted = abs;   // the first of a save, a clock that went back, or one that went far: nothing is judged
                return;
            }
            for (int hour = _accounted + 1; hour < abs; hour++)
            {
                Stop(hour);
            }
            _accounted = abs;
        }

        /// <summary>
        /// A look between frames, when no pass can be under way: every hour up to the one the clock shows has closed or was stopped.
        /// An hour whose pass threw last frame is found here, before the next hour's pass has closed anything.
        /// </summary>
        public void Look(int clockAbs)
        {
            if (_accounted < 0 || clockAbs <= _accounted)
            {
                return;
            }
            if (clockAbs - _accounted > Longest)
            {
                _accounted = clockAbs;
                return;
            }
            for (int hour = _accounted + 1; hour <= clockAbs; hour++)
            {
                Stop(hour);
            }
            _accounted = clockAbs;
        }

        /// <summary>The hour (<see cref="HourRules.Abs"/>) of the <paramref name="i"/>th stopped hour kept.</summary>
        public int StoppedAt(int i)
        {
            return _stopped[i];
        }

        /// <summary>True when the mod's handler had run in the <paramref name="i"/>th stopped hour kept.</summary>
        public bool StoppedOpened(int i)
        {
            return _stoppedOpened[i];
        }

        /// <summary>True when any of the stopped hours kept is the game's delivery hour of some day.</summary>
        public bool StoppedDeliveryHour()
        {
            for (int i = 0; i < _kept; i++)
            {
                if (_stopped[i] % HourRules.HoursInDay == HourRules.DeliveryHour)
                {
                    return true;
                }
            }
            return false;
        }

        // Counted and, for the first few, kept by place with whether the mod's handler ran in it.
        private void Stop(int hour)
        {
            _total++;
            if (_kept < Kept)
            {
                _stopped[_kept] = hour;
                _stoppedOpened[_kept] = Opened(hour);
                _kept++;
            }
        }
    }

    /// <summary>
    /// The hour watch's own book-keeping of one save, with no game type, so EconomyCheck runs the very code the watch runs: the hour marks, the hour last
    /// looked at, the day the player was last told and the day a stopped hour was last written down, and the day the save was loaded on. That day is what
    /// decides an order is "stuck from before" (see <see cref="HourRules"/>): it is taken when the save is first seen, so an hour that opens in the seconds
    /// before the first look (the game's clock runs on while the mod waits for the world to be up) turns nothing into an order missed in play.
    /// COST: a few comparisons an hour.
    /// </summary>
    public sealed class HourLook
    {
        public readonly HourMarks Marks = new HourMarks();
        private int _scanned = -1;     // the hour (HourRules.Abs) last looked at
        private int _toldDay = -1;     // the day the player was last told of deliveries brought
        private int _loggedDay = -1;   // the day a stopped hour was last written down without a delivery to bring
        private int _loadDay;          // the day the clock showed when this save was first seen: an order due before it was stuck before the load

        /// <summary>The day the save was loaded on (<see cref="Begin"/>); orders due before it are not brought. 0 before any save.</summary>
        public int LoadDay => _loadDay;

        /// <summary>A save has loaded, on <paramref name="day"/>: nothing seen of it, nothing told.</summary>
        public void Begin(int day)
        {
            Marks.Reset();
            _scanned = -1;
            _toldDay = _loggedDay = -1;
            _loadDay = day;
        }

        /// <summary>
        /// The clock shows (day, hour): the hours it has passed are accounted for, and true when this hour has not been looked at yet and the world is
        /// <paramref name="ready"/> (the hour is then taken as looked at: a look that is not yet ready is made at the next hour at the latest).
        /// </summary>
        public bool Arrive(int day, int hour, bool ready)
        {
            int abs = HourRules.Abs(day, hour);
            Marks.Look(abs);
            if (abs == _scanned || !ready)
            {
                return false;
            }
            _scanned = abs;
            return true;
        }

        /// <summary>True, once a day, when deliveries were brought (<see cref="HourRules.Tell"/>): the player is told.</summary>
        public bool TellLate(int day, int brought)
        {
            if (!HourRules.Tell(_toldDay, day, brought))
            {
                return false;
            }
            _toldDay = day;
            return true;
        }

        /// <summary>
        /// True when a look is written down: always when the watch acted, and when it did not only for a stopped hour with nothing to bring, once a day
        /// and not for the night's first hour alone (Core/DayRollGuard writes of that); with <paramref name="verbose"/> a stopped hour counts whatever
        /// the hour.
        /// </summary>
        public bool ToLog(int day, bool acted, bool verbose)
        {
            if (acted)
            {
                return true;
            }
            if (Marks.Total == 0 || _loggedDay == day)
            {
                return false;
            }
            bool tell = Marks.Total > Marks.Count || verbose;
            for (int i = 0; i < Marks.Count && !tell; i++)
            {
                tell = Marks.StoppedAt(i) % HourRules.HoursInDay != 0;
            }
            _loggedDay = tell ? day : _loggedDay;
            return tell;
        }
    }

    /// <summary>
    /// The rules Core/HourWatch brings the game's morning deliveries by when its hour did not run them. The game's wholesale pass
    /// (BusinessHelper.HandleWholesaleDeliveries) and its import pass (ImportPartnership.DoAllDeliveries) run once a day at 08:00 in
    /// the one hour pass, one record after another; each moves a record's next day and only then delivers it. So a throw anywhere
    /// before them in the pass, or in an earlier record's delivery, leaves every later record, and every import after a wholesale
    /// one, with its day in the past and nothing brought, hour after hour. An order that is on with its day past its delivery
    /// hour is one the pass did not reach: nothing the game runs leaves one so. Game-free, checked by EconomyCheck.
    /// TWO CASES, KEPT APART ON PURPOSE (do not fold them into one "bring what is missed"). An order missed while the watch was watching
    /// (an hour seen to stop in this session, a time skip's too), and one due this morning when a save is loaded, is brought at once and
    /// paid then. An order already stuck when the save is loaded (its day before the day the save was loaded on, whatever hours have
    /// passed in the seconds before the first look) is NOT brought and NOT paid: the player may have bought the goods elsewhere since, and a load must not spend a seven
    /// figure sum before they can open BizMan. It is given a new day instead, and the player is told once.
    /// THE NEW DAY IS NOT ALWAYS TOMORROW, AND THE REASON IS THE WEEK: the weekly limits run from Monday to Monday. Every regular order
    /// comes on a Monday (DeliveryHelper.GetNextDeliveryDay). On any other day a wholesale delivery cuts each line's standing amount to what
    /// is left of the week (BusinessHelper.DeliverWholesaleContract), for every Monday after, and below nothing when a Monday's counts were
    /// never turned; and an import plan's late delivery uses up the next Monday's limit (ImportPartnership.itemsOrderedThisWeekByImporter is
    /// cleared only at the end of a Monday's pass). So a regular order goes to the game's own next regular day (<see cref="NextRegularDay"/>,
    /// a Monday), and only an urgent order, which the game itself sets for the next day, to the next 08:00 (<see cref="NextDeliveryDay"/>).
    /// An order whose day is on or before the latest Monday's delivery hour (<see cref="LatestMonday"/>) was never reached by that Monday's
    /// pass, so its week's counts were never turned: they are turned once, a late import plan makes the importers' week clear once, after the
    /// look's late plans are delivered and before its others (as the game clears it at the end of that Monday's pass), and a late order brought after its
    /// Monday's own day is brought with each line's standing amount kept, as that
    /// Monday's delivery would have left it. Nothing of this applies to a healthy game: its counts are all nothing after a Monday's pass.
    /// A REGULAR ORDER THAT COMES ON ANOTHER DAY THROUGH NO CHOICE OF THE PLAYER'S is brought by the game's own pass: the mod's late lorry
    /// (Business/BusinessGame.Delay) puts a Monday's order on the Tuesday, and the game's own repair of a day in the past puts one on any day.
    /// The game then cuts its standing amounts as it does for an urgent order, for every Monday after. Those are put back as they were and what
    /// came is counted to the week it belongs to (<see cref="OtherDay"/>, <see cref="AsMonday"/>). An urgent order, the player's own choice of
    /// another day, keeps the game's rule.
    /// COST: a few integer operations a record, once a game hour.
    /// </summary>
    public static class HourRules
    {
        public const int DeliveryHour = 8;   // hour of the day: the game brings its wholesale and import deliveries (DeliveryHelper.DeliveryHour)
        public const int HoursInDay = 24;    // hours
        public const int DaysInWeek = 7;     // days; day 1 is a Monday (TimeHelper.GetDayOfWeek)

        /// <summary>The hour counted from the first day: its place on the clock's line.</summary>
        public static int Abs(int day, int hour)
        {
            return day * HoursInDay + hour;
        }

        /// <summary>True for a Monday, the day the game turns the week's counts over.</summary>
        public static bool IsMonday(int day)
        {
            return day >= 1 && (day - 1) % DaysInWeek == 0;
        }

        /// <summary>True from the delivery hour of a Monday to its end: the game's pass has turned the week's counts over by then.</summary>
        public static bool WeekDue(int day, int hour)
        {
            return IsMonday(day) && hour >= DeliveryHour;
        }

        /// <summary>
        /// True for an order that is on and whose day has passed its delivery hour (the day is past, or it is today and 08:00 is behind
        /// the clock): the game's pass did not reach it. A day below 1 is no day the game set.
        /// </summary>
        public static bool Missed(bool on, int due, int day, int hour)
        {
            return on && due >= 1 && (due < day || (due == day && hour >= DeliveryHour));
        }

        /// <summary>
        /// The day of the next delivery hour: today while the clock is before 08:00, else tomorrow. The day an order stuck from before a
        /// load is put on (see the summary of this class): the game's own rule puts a day in the past to the next day.
        /// </summary>
        public static int NextDeliveryDay(int day, int hour)
        {
            return hour < DeliveryHour ? day : day + 1;
        }

        /// <summary>
        /// The game's own next regular delivery day (DeliveryHelper.GetNextDeliveryDay): the next Monday, a week on when today is a Monday or the
        /// order lock is on (Sunday from 20:00). The game's own call is what the game side uses; this is its twin for the offline checks.
        /// </summary>
        public static int NextRegularDay(int day, int hour)
        {
            int sinceMonday = (day - 1) % DaysInWeek;
            int next = day + (DaysInWeek - sinceMonday) % DaysInWeek;
            bool locked = sinceMonday == DaysInWeek - 1 && hour >= 20;
            return sinceMonday == 0 || locked ? next + DaysInWeek : next;
        }

        /// <summary>
        /// The next regular day of an order brought now that was due on <paramref name="due"/>: the day the game's pass at that day's delivery hour would
        /// have set (<see cref="NextRegularDay"/> at 08:00, which the order lock of Sunday evening and Monday morning cannot touch), so a repeating order
        /// brought late at Sunday 21:00 keeps its Monday. If that day is already behind the clock's next delivery hour (an order missed for more than a
        /// week) it is the game's own next regular day, <paramref name="gameNext"/> (DeliveryHelper.GetNextDeliveryDay, read now).
        /// </summary>
        public static int RegularDayAfter(int due, int day, int hour, int gameNext)
        {
            int asOf = NextRegularDay(due, DeliveryHour);
            return asOf >= NextDeliveryDay(day, hour) ? asOf : gameNext;
        }

        /// <summary>
        /// True for a record that is the player's own: outside a Going Public session every one is; in one a record is the player's if its business is in
        /// the save and not another player's (<paramref name="found"/>, <paramref name="foreign"/>). Needs no scan of the save's businesses outside a session.
        /// </summary>
        public static bool Owned(bool inSession, bool found, bool foreign)
        {
            return !inSession || (found && !foreign);
        }

        /// <summary>
        /// The latest Monday whose delivery hour is behind the clock: today when it is a Monday from 08:00, else the Monday before; 0 when there
        /// is none. Its pass turned the week's counts, so an order whose day is on or before it that was never delivered was never turned.
        /// </summary>
        public static int LatestMonday(int day, int hour)
        {
            if (day < 1)
            {
                return 0;
            }
            int since = (day - 1) % DaysInWeek;
            int monday = day - since;
            if (since == 0 && hour < DeliveryHour)
            {
                monday -= DaysInWeek;
            }
            return monday >= 1 ? monday : 0;
        }

        /// <summary>
        /// One line of goods turned over as the game's Monday pass turns it (last week's count becomes this week's, this week's nothing): true when
        /// something changed. A line of an order its Monday never reached (<paramref name="unreached"/>, <see cref="DeliveryAction.Late"/>) is turned
        /// whatever its counts, so a stale last week's count goes with it, as the game's unconditional turn would have. Otherwise the game's pass leaves every
        /// count at nothing, so a line whose week's count is nothing may be one it did turn (last week's is then what it left) and is not touched.
        /// </summary>
        public static bool Turned(int thisWeek, int lastWeek, bool unreached, out int last)
        {
            last = lastWeek;
            if (thisWeek == 0 && !unreached)
            {
                return false;
            }
            last = thisWeek;
            return thisWeek != 0 || lastWeek != 0;
        }

        /// <summary>
        /// True when the importers' orders of the week (what the weekly limits count) should be empty and are not: after a Monday's delivery hour,
        /// or when a late import plan (<see cref="DeliveryRun.Late"/>) was dealt with in this look, whose Monday never cleared them.
        /// </summary>
        public static bool ClearWeek(int day, int hour, int entries, bool lateImport)
        {
            return entries > 0 && (WeekDue(day, hour) || lateImport);
        }

        /// <summary>True in the delivery hour of any day but a Monday: a regular order due then comes on another day than its own.</summary>
        public static bool OtherDay(int day, int hour)
        {
            return hour == DeliveryHour && !IsMonday(day);
        }

        /// <summary>
        /// One line of goods of a regular wholesale order that came on another day than a Monday, as its Monday's delivery would have left it: the
        /// standing amount it had before (the game's delivery cut it to what is left of the week), and what came counted to last week, not to
        /// this one. False, with nothing to write, when nothing of it came.
        /// </summary>
        public static bool AsMonday(int amountBefore, int weekBefore, int amount, int week, int lastWeek, out int standing, out int thisWeek, out int last)
        {
            int came = week - weekBefore;
            standing = amount;
            thisWeek = week;
            last = lastWeek;
            if (came <= 0)
            {
                return false;
            }
            standing = Math.Max(amountBefore, amount);
            thisWeek = weekBefore;
            last = lastWeek + came;
            return true;
        }

        /// <summary>True when the player is told the deliveries came late: some were brought, and not yet today.</summary>
        public static bool Tell(int toldDay, int day, int brought)
        {
            return brought > 0 && toldDay != day;
        }

        /// <summary>
        /// The steps a look finds, in the order of the list. A null entry, or a hollow one of the player's, is taken out (the game's own pass stops on it).
        /// A missed order of the player's is brought; one whose day is before the day the save was loaded on (<paramref name="loadDay"/>, 0 for none) was
        /// stuck before the load, whatever hours have passed since, and is only given a new day (a regular order the game's next regular day, an urgent one
        /// the next delivery hour's): see the summary of this class. A missed
        /// order on or before the latest Monday's delivery hour is late: its counts are turned once, and a bring of it after that Monday holds each line's
        /// standing amount. On a Monday after 08:00 every record's counts are turned if not nothing. Another player's records are never touched.
        /// </summary>
        public static void Plan(List<DeliveryRecord> records, int day, int hour, int loadDay, List<DeliveryAction> into)
        {
            into.Clear();
            bool week = WeekDue(day, hour);
            int monday = LatestMonday(day, hour);
            for (int i = 0; i < records.Count; i++)
            {
                DeliveryRecord r = records[i];
                if (!r.Present || (!r.Sound && r.Mine))
                {
                    into.Add(new DeliveryAction { Index = i, Step = DeliveryStep.Drop });
                    continue;
                }
                if (!r.Sound || !r.Mine)
                {
                    continue;
                }
                bool missed = Missed(r.On, r.Due, day, hour);
                bool late = missed && r.Due <= monday;
                if (missed)
                {
                    DeliveryStep step = r.Due >= loadDay ? DeliveryStep.Bring : r.Urgent ? DeliveryStep.MoveUrgent : DeliveryStep.MoveRegular;
                    into.Add(new DeliveryAction { Index = i, Step = step, Late = late, Hold = late && step == DeliveryStep.Bring && !IsMonday(day) });
                }
                if (week || late)
                {
                    into.Add(new DeliveryAction { Index = i, Step = DeliveryStep.Turn, Late = late });
                }
            }
        }

        /// <summary>
        /// Takes out of <paramref name="plan"/> the deliveries of orders that are not late, into <paramref name="later"/>, in their order. A late import plan
        /// is the Monday's: the game delivers it before it clears the importers' week at the end of that pass, and every other plan after the clear, so the
        /// look delivers the late ones first, clears the week, and then these (the week's limit a plan of a later day meets is then the game's own).
        /// </summary>
        public static void Postpone(List<DeliveryAction> plan, List<DeliveryAction> later)
        {
            later.Clear();
            int kept = 0;
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i].Step == DeliveryStep.Bring && !plan[i].Late)
                {
                    later.Add(plan[i]);
                }
                else
                {
                    plan[kept++] = plan[i];
                }
            }
            plan.RemoveRange(kept, plan.Count - kept);
        }

        /// <summary>
        /// Does the steps, each in a try of its own so one bad record never stops the others: first the entries taken out, from the end of
        /// the list backwards (the places of the records that stay do not move), then each delivery, each order given a new day and each turn
        /// in order. <paramref name="bring"/> is told whether to hold the standing amounts; <paramref name="move"/> is told whether the order is
        /// urgent and gives the day it put it on; <paramref name="turn"/> is told whether the order's Monday never reached it. A record that throws is counted
        /// and its place kept; its delivery is not tried again by this run.
        /// </summary>
        public static void Run(List<DeliveryAction> plan, Func<int, bool> drop, Func<int, bool, bool> bring, Func<int, bool, int> move, Func<int, bool, int> turn,
            DeliveryRun into)
        {
            int placed = into.DroppedAt.Count;   // a second run on the same count (the postponed deliveries) has no entries to take out and leaves these as they are
            for (int i = plan.Count - 1; i >= 0; i--)
            {
                if (plan[i].Step != DeliveryStep.Drop)
                {
                    continue;
                }
                try
                {
                    if (drop(plan[i].Index))
                    {
                        into.Dropped++;
                        Note(into.DroppedAt, plan[i].Index);
                    }
                }
                catch (Exception e)
                {
                    Fault(into, plan[i].Index, e);
                }
            }
            into.DroppedAt.Reverse(placed, into.DroppedAt.Count - placed);
            for (int i = 0; i < plan.Count; i++)
            {
                DeliveryAction a = plan[i];
                try
                {
                    switch (a.Step)
                    {
                        case DeliveryStep.Bring:
                            into.Tried++;
                            into.Brought += bring(a.Index, a.Hold) ? 1 : 0;
                            into.Late += a.Late ? 1 : 0;
                            break;
                        case DeliveryStep.MoveUrgent:
                        case DeliveryStep.MoveRegular:
                            Moved(into, a, move(a.Index, a.Step == DeliveryStep.MoveUrgent));
                            break;
                        case DeliveryStep.Turn:
                            into.Turned += turn(a.Index, a.Late);
                            break;
                    }
                }
                catch (Exception e)
                {
                    Fault(into, a.Index, e);
                }
            }
        }

        // An order put on a new day (0 when none was): counted by kind with the day, and a late one counted for the importers' week.
        private static void Moved(DeliveryRun into, DeliveryAction a, int newDay)
        {
            if (newDay <= 0)
            {
                return;
            }
            if (a.Step == DeliveryStep.MoveUrgent)
            {
                into.MovedUrgent++;
                into.UrgentDay = newDay;
            }
            else
            {
                into.MovedRegular++;
                into.RegularDay = newDay;
            }
            into.Late += a.Late ? 1 : 0;
        }

        /// <summary>
        /// The steps for the game's pricing plans in an hour: a null entry is taken out, and each plan of the player's that has a manager and is due is
        /// updated. The game's own hourly step does the same plans after the hour event, and a fault in one stops it, and with it the rest of the hour
        /// (the wholesale and import deliveries come after it): a plan not due, one without a manager, another player's, are never touched.
        /// </summary>
        public static void PlanPricing(List<PlanRecord> plans, List<PlanAction> into)
        {
            into.Clear();
            for (int i = 0; i < plans.Count; i++)
            {
                PlanRecord r = plans[i];
                if (!r.Present)
                {
                    into.Add(new PlanAction { Index = i, Step = PlanStep.Drop });
                }
                else if (r.Mine && r.Assigned && r.Due)
                {
                    into.Add(new PlanAction { Index = i, Step = PlanStep.Update });
                }
            }
        }

        /// <summary>
        /// Does the pricing steps, each in a try of its own so a plan that throws never stops the next: the entries taken out first, from the end of the
        /// list backwards, then each update in order. A plan that throws is counted, its place and first error kept, and <paramref name="faulted"/>
        /// told (it may be null); its next update has moved already, so the game's own step finds it not due.
        /// </summary>
        public static void RunPricing(List<PlanAction> plan, Func<int, bool> drop, Func<int, bool> update, Action<int, Exception> faulted, DeliveryRun into)
        {
            for (int i = plan.Count - 1; i >= 0; i--)
            {
                if (plan[i].Step != PlanStep.Drop)
                {
                    continue;
                }
                try
                {
                    if (drop(plan[i].Index))
                    {
                        into.Dropped++;
                        Note(into.DroppedAt, plan[i].Index);
                    }
                }
                catch (Exception e)
                {
                    Fault(into, plan[i].Index, e);
                }
            }
            into.DroppedAt.Reverse();
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i].Step != PlanStep.Update)
                {
                    continue;
                }
                into.Tried++;
                try
                {
                    if (update(plan[i].Index))
                    {
                        into.Brought++;
                    }
                }
                catch (Exception e)
                {
                    Fault(into, plan[i].Index, e);
                    if (faulted != null)
                    {
                        try
                        {
                            faulted(plan[i].Index, e);
                        }
                        catch (Exception)
                        {
                            // (the plan's own fault is counted above; a fault of the telling is not told again)
                        }
                    }
                }
            }
        }

        /// <summary>True when a plan's fault is written down: once a plan a day, whatever the hour.</summary>
        public static bool TellPlan(int toldDay, int day)
        {
            return toldDay != day;
        }

        /// <summary>The line of Player.log for a pricing plan whose update threw: which plan, when, what the mod did, and the shops found.</summary>
        public static string PricingLine(int day, int hour, string district, string place, string shops)
        {
            var text = new StringBuilder(360);
            text.Append("Hour watch: the pricing plan of ").Append(district).Append(" (headquarters ").Append(place).Append(") threw in its update on day ")
                .Append(day.ToString(CultureInfo.InvariantCulture)).Append(", hour ").Append(hour.ToString("00", CultureInfo.InvariantCulture))
                .Append(", a step of the game's hour pass that comes before its wholesale and import deliveries (at 08:00 they follow it). "
                        + "This mod does the update first with the error caught, so the game's own "
                        + "step finds the plan done and the deliveries are not stopped by it. Shops the plan reads that this game cannot place, by a business type it does not know "
                        + "or a building the city lacks: ").Append(shops)
                .Append(". The error follows.");
            return text.ToString();
        }

        /// <summary>
        /// Writes a pricing plan's fault so its stack always reaches the log: first one line saying which plan, when and which shops the game cannot
        /// read (the shops are asked for in a try of their own, and the line is written in another, so a fault in either costs the line and never
        /// the stack), then the stack. Whatever the writers throw is not let out.
        /// </summary>
        public static void TellPricing(Exception e, int day, int hour, string district, string place, Func<string> shops, Action<string> line, Action<Exception> stack)
        {
            try
            {
                string found;
                try
                {
                    found = shops();
                }
                catch (Exception again)
                {
                    found = "not listed (" + again.GetType().Name + ")";
                }
                line(PricingLine(day, hour, district, place, found));
            }
            catch (Exception)
            {
                // (a line that cannot be made or written is not worth the stack below)
            }
            try
            {
                stack(e);
            }
            catch (Exception)
            {
                // (nothing more can be done for a log that cannot be written)
            }
        }

        private static void Fault(DeliveryRun into, int index, Exception e)
        {
            into.Threw++;
            Note(into.ThrewAt, index);
            if (into.First == null)
            {
                into.First = e;
            }
        }

        private static void Note(List<int> places, int index)
        {
            if (places.Count < DeliveryRun.Most)
            {
                places.Add(index);
            }
        }

        /// <summary>What the hour marks say of the break, in a few words for the log line.</summary>
        public static string Stopped(HourMarks marks)
        {
            if (marks == null || marks.Count == 0)
            {
                return "no stopped hour was seen; the orders' days alone showed the game's pass had not run them";
            }
            int abs = marks.StoppedAt(0);
            var text = new StringBuilder(160);
            text.Append("the game's hour ").Append((abs % HoursInDay).ToString("00", CultureInfo.InvariantCulture)).Append(" of day ")
                .Append((abs / HoursInDay).ToString(CultureInfo.InvariantCulture))
                .Append(marks.StoppedOpened(0) ? " opened and never closed (it stopped after this mod's handler of the hour event)"
                    : " never opened for this mod and never closed (a handler before it, or the game's night, stopped it)");
            if (marks.Total > 1)
            {
                text.Append(", and ").Append((marks.Total - 1).ToString(CultureInfo.InvariantCulture)).Append(" more");
            }
            return text.ToString();
        }

        /// <summary>The one line of Player.log each time the watch acts: when, what stopped, what was due and brought, entries by place.</summary>
        public static string Line(int day, int hour, string stopped, DeliveryRun wholesale, DeliveryRun imports, int weekCleared)
        {
            var text = new StringBuilder(640);
            text.Append("Hour watch: day ").Append(day.ToString(CultureInfo.InvariantCulture)).Append(", hour ")
                .Append(hour.ToString("00", CultureInfo.InvariantCulture)).Append(": ").Append(stopped).Append(". Due and not come: wholesale ")
                .Append(wholesale.Brought.ToString(CultureInfo.InvariantCulture)).Append(" of ").Append(wholesale.Tried.ToString(CultureInfo.InvariantCulture))
                .Append(" brought, import plans ").Append(imports.Brought.ToString(CultureInfo.InvariantCulture)).Append(" of ")
                .Append(imports.Tried.ToString(CultureInfo.InvariantCulture)).Append(" brought");
            if (wholesale.Moved + imports.Moved > 0)
            {
                text.Append("; stuck from before this load, given a new day and not brought or paid for until then: ");
                Moves(text, "regular", wholesale.MovedRegular, imports.MovedRegular, Math.Max(wholesale.RegularDay, imports.RegularDay));
                text.Append(", ");
                Moves(text, "urgent", wholesale.MovedUrgent, imports.MovedUrgent, Math.Max(wholesale.UrgentDay, imports.UrgentDay));
            }
            text.Append("; entries taken out of the game's lists: wholesale ")
                .Append(Places(wholesale.DroppedAt)).Append(", import plans ").Append(Places(imports.DroppedAt)).Append("; threw: wholesale ")
                .Append(Places(wholesale.ThrewAt)).Append(", import plans ").Append(Places(imports.ThrewAt)).Append("; the week's counts turned: ")
                .Append((wholesale.Turned + imports.Turned).ToString(CultureInfo.InvariantCulture)).Append(" line(s), ")
                .Append(weekCleared.ToString(CultureInfo.InvariantCulture)).Append(" importer(s) of the week cleared. ")
                .Append("If the game's hour threw, its own error is just before this line in Player.log: that is its account of where the hour stopped.");
            return text.ToString();
        }

        // "2 regular on day 232 (wholesale 1, import plans 1)": the day only when some were given it.
        private static void Moves(StringBuilder text, string kind, int wholesale, int imports, int day)
        {
            text.Append((wholesale + imports).ToString(CultureInfo.InvariantCulture)).Append(' ').Append(kind);
            if (wholesale + imports > 0)
            {
                text.Append(" on day ").Append(day.ToString(CultureInfo.InvariantCulture));
            }
            text.Append(" (wholesale ").Append(wholesale.ToString(CultureInfo.InvariantCulture)).Append(", import plans ").Append(imports.ToString(CultureInfo.InvariantCulture)).Append(')');
        }

        /// <summary>The places of records in a list for a log line: "none" or "0, 3".</summary>
        public static string Places(List<int> at)
        {
            if (at.Count == 0)
            {
                return "none";
            }
            var text = new StringBuilder(24);
            for (int i = 0; i < at.Count; i++)
            {
                text.Append(i > 0 ? ", " : string.Empty).Append(at[i].ToString(CultureInfo.InvariantCulture));
            }
            return text.ToString();
        }
    }
}
