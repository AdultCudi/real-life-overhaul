using System;
using System.Collections.Generic;
using Buildings.Office.Headquarters;
using RealLifeOverhaul.Utilities;
using UI.Load;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>Why a press on a cold store's page did nothing.</summary>
    public enum ColdRefusal
    {
        None = 0,    // it was done
        Off,         // the feature is off, or the place is not one it serves
        Cash,        // the cash does not cover it
        Same,        // it is as chosen already
        Floor        // the floor has no room for it
    }

    /// <summary>
    /// The cold store's side of the director: the cold rooms at the player's warehouses and factories (fitted, serviced, failing, their electricity), the planner of what
    /// will spoil with its three presses, and the days the game's orders are delivered on, held to their parts for the hour of the game's own deliveries. One room is
    /// looked at a second, each once a game hour; the orders are read once a game hour, inside the game's own hour. Nothing a frame.
    /// </summary>
    public sealed partial class LogisticsDirector
    {
        private ColdState _cold;
        private bool _coldOn, _daysOn;
        private Func<BuildingRegistration, ColdCover> _cover;
        private Func<string, int, int> _maskAt;
        private readonly List<BuildingRegistration> _stores = new List<BuildingRegistration>(8);
        private readonly List<string> _roomKeys = new List<string>(8);
        private readonly List<PlanLine> _plan = new List<PlanLine>(8);
        private readonly List<LogisticsManagerPlan> _feeding = new List<LogisticsManagerPlan>(4);
        private readonly List<string> _dayKeys = new List<string>(4);
        private int _coldAt, _coldHour = -1, _storesHour = -1;
        private int _heldOrders;           // order amounts held for the game's deliveries of this hour
        private int _daysLooked = -1;      // the day the places' choices of days were last gone through
        private bool _watchHeld;           // the hour watch is bringing deliveries the game's hour did not reach, with the orders held to their parts
        private int _coverAhead;           // 1 while a place is read as the next turn of the day will find it (NextTurn), else 0

        /// <summary>Whether cold rooms run now: the option on and goods spoiling.</summary>
        public bool ColdOn => _running && _coldOn && _spoilOn;

        /// <summary>Whether the chosen delivery days are put on the game's orders and the routes now.</summary>
        public bool DaysOn => _running && _daysOn;

        public static bool ColdWanted => SpoilWanted && Settings.LivingColdRooms;

        /// <summary>
        /// Whether delivery days are asked for: the option on, and not a guest of a Going Public session, whose orders the host's game delivers (a guest's own
        /// writing of days and amounts would not be the host's, and is never made).
        /// </summary>
        public static bool DaysWanted => Settings.Economy && Settings.LivingPopulation && Settings.LivingDeliveryDays && !GoingPublic.IsGuest;

        /// <summary>Counted up whenever a cold room or a delivery day changes, so a page lays itself again only then.</summary>
        public int ColdChanges => _coldChanges;
        private int _coldChanges;

        /// <summary>The cold store's panel at a door has the interact key for the frame its button ran, so the same press does not also walk in.</summary>
        public static bool TakesInteractKey => Instance != null && Instance._visit != null && Instance._visit.TookKey;

        private void ColdStart()
        {
            _coldAt = 0;
            _coldHour = -1;
            _storesHour = -1;
            _heldOrders = 0;
            _daysLooked = -1;
            _watchHeld = false;
            _cover = CoverFor;
            _maskAt = MaskAt;
            LogisticsGame.CoverOf = _cover;
            UtilitiesBridges.ExtraPower = ColdUse;
            if (_coldOn)
            {
                ColdResume(LogisticsGame.Day);
            }
            if (!GoingPublic.IsGuest)
            {
                DaysApart();   // (a guest's orders and their counts are the host's)
            }
            if (_daysOn)
            {
                DaysHour(LogisticsGame.Day, Save.Hour, false);   // a load keeps the days the player chose on the orders
            }
            else if (!GoingPublic.IsGuest)
            {
                DaysOff();   // switched off since the save was made: no order is left on a chosen day, where it would bring the whole week (a guest's orders are the host's)
            }
        }

        // A save from before the parts were counted apart from the game's own counts of a week (version 1.0.54): this week's are taken out of them, once.
        private void DaysApart()
        {
            int n = _cold.Mixed(LogisticsGame.Day, Save.Hour) ? LogisticsGame.TakeApart(_maskAt, LogisticsGame.Day, Save.Hour, _cold) : 0;
            _cold.Apart = true;
            if (n > 0)
            {
                Logger?.Info("Delivery days: an older save; what this week's parts brought is counted apart from the game's weekly limits now, for " + n + " product(s).");
            }
        }

        // Cold rooms begin to run (a load, or the option switched on): a room not looked at while they were off owes yesterday's electricity at the most.
        private void ColdResume(int today)
        {
            foreach (ColdRoom r in _cold.Rooms.Values)
            {
                r.Paid = Math.Max(r.Paid, today - 1);
            }
        }

        private void ColdStop()
        {
            if (ReferenceEquals(LogisticsGame.CoverOf, _cover))
            {
                LogisticsGame.CoverOf = null;
            }
            if (UtilitiesBridges.ExtraPower != null && ReferenceEquals(UtilitiesBridges.ExtraPower.Target, this))
            {
                UtilitiesBridges.ExtraPower = null;
            }
            _stores.Clear();
            _roomKeys.Clear();
            _plan.Clear();
            _feeding.Clear();
            _dayKeys.Clear();
            _cover = null;
            _maskAt = null;
        }

        // The days in force at a place on a day; 0 where no choice was made, so the game's own Monday is left to the game.
        private int MaskAt(string key, int day) => _cold != null ? _cold.MaskAt(key, day) : 0;

        /// <summary>The days a route departs on: its own while delivery days are on, every day otherwise.</summary>
        public int RouteDays(RouteTimes r) => DaysOn && r != null && DeliveryDayRules.Clean(r.Days) != 0 ? DeliveryDayRules.Clean(r.Days) : DeliveryDayRules.Every;

        /// <summary>The player's own warehouses and factories, read again each game hour (the door's panel asks every second).</summary>
        internal List<BuildingRegistration> StoresNow()
        {
            int hour = LogisticsGame.Now / 60;
            if (hour != _storesHour)
            {
                _storesHour = hour;
                LogisticsGame.Stores(_stores);
            }
            return _stores;
        }

        // ------------------------------------------------------------------------------------------------- the rooms

        private ColdCover CoverFor(BuildingRegistration reg)
        {
            if (!_coldOn || _cold == null || reg == null || reg.Address == null || _cold.Rooms.Count == 0)
            {
                return default;
            }
            ColdRoom r = _cold.Room(LogisticsGame.Key(reg.Address));
            if (!Covers(r, reg, LogisticsGame.Day + _coverAhead))
            {
                return default;
            }
            return new ColdCover { Pieces = ColdRoomRules.Pieces(LogisticsGame.Floor(reg), r.Size), Frozen = r.Frozen };
        }

        // Whether a room keeps a place's goods at the turn into a day: it works and has power, or stopped on that very day (a failure is rolled and a cut made in the first
        // seconds after midnight, with the turn of the day: what goes wrong then costs its goods at the next turn, so the player has the day to put it right).
        private static bool Covers(ColdRoom r, BuildingRegistration reg, int day) => ColdRoomRules.Keeps(r, day) && UtilitiesDirector.Carried(reg, Service.Power, day);

        // Whether the next turn of the day will find a place's room otherwise than today's does: it failed or lost its power today, or it is back by then.
        private bool CoverChanges(string key, BuildingRegistration reg)
        {
            ColdRoom r = _coldOn && _cold != null && _cold.Rooms.Count > 0 ? _cold.Room(key) : null;
            return r != null && Covers(r, reg, LogisticsGame.Day) != Covers(r, reg, LogisticsGame.Day + 1);
        }

        // The utilities' own bill carries a room's power: thousandths of a kWh a room used on a day, none on a day it was out of use.
        private long ColdUse(BuildingRegistration reg, int day)
        {
            if (!_coldOn || _cold == null || reg == null || reg.Address == null || _cold.Rooms.Count == 0)
            {
                return 0;
            }
            ColdRoom r = _cold.Room(LogisticsGame.Key(reg.Address));
            return ColdRoomRules.Ran(r, day) ? ColdRoomRules.PowerMilli(ColdRoomRules.Sqm(LogisticsGame.Floor(reg), r.Size), r.Frozen) : 0;
        }

        /// <summary>A place's cold room; null when it has none (or cold rooms are off).</summary>
        public ColdRoom RoomAt(BuildingRegistration reg) => ColdOn && reg != null && reg.Address != null ? _cold.Room(LogisticsGame.Key(reg.Address)) : null;

        /// <summary>Whether a place can be fitted with a cold room: the player's own warehouse or factory, while cold rooms run.</summary>
        public bool CanHaveRoom(BuildingRegistration reg) => ColdOn && reg != null && reg.RentedByPlayer && GoingPublic.Mine(reg) && LogisticsGame.IsStore(reg);

        /// <summary>The state of a room at a place read for a page: the pieces it keeps (whatever its state), and whether it works now and why not.</summary>
        public int RoomPieces(BuildingRegistration reg, out bool working, out bool cut)
        {
            working = true;
            cut = false;
            ColdRoom r = RoomAt(reg);
            if (r == null)
            {
                return 0;
            }
            cut = !UtilitiesDirector.Supplied(reg, Service.Power);
            working = !ColdRoomRules.Broken(r, LogisticsGame.Day) && !cut;
            return ColdRoomRules.Pieces(LogisticsGame.Floor(reg), r.Size);
        }

        /// <summary>Cents to fit a room out to a size and temperature at today's prices, from what the place has.</summary>
        public long RoomCost(BuildingRegistration reg, int size, bool frozen)
        {
            ColdRoom r = RoomAt(reg);
            long cents = ColdRoomRules.FitCents(LogisticsGame.Floor(reg), r != null ? r.Size : 0, r != null && r.Frozen, size, frozen);
            return cents * Prices.Level / PriceRules.Start;
        }

        /// <summary>Cents of a service at today's prices; a room that has failed costs more to get back at once.</summary>
        public long ServiceCost(BuildingRegistration reg)
        {
            ColdRoom r = RoomAt(reg);
            if (r == null)
            {
                return 0;
            }
            long cents = (long)ColdRoomRules.ServiceCents(ColdRoomRules.Sqm(LogisticsGame.Floor(reg), r.Size)) * Prices.Level / PriceRules.Start;
            return ColdRoomRules.Broken(r, LogisticsGame.Day) ? cents * ColdRoomRules.RushShare : cents;
        }

        /// <summary>A room's electricity a day at today's prices, cents.</summary>
        public int RoomDayCents(BuildingRegistration reg)
        {
            ColdRoom r = RoomAt(reg);
            return r == null ? 0 : ColdRoomRules.PowerCents(ColdRoomRules.PowerMilli(ColdRoomRules.Sqm(LogisticsGame.Floor(reg), r.Size), r.Frozen), Prices.Level);
        }

        /// <summary>Days till the room's service is due (negative: days past it); a room not yet built reads 0.</summary>
        public int ServiceInDays(BuildingRegistration reg)
        {
            ColdRoom r = RoomAt(reg);
            return r == null ? 0 : r.Serviced + ColdRoomRules.ServiceEvery - LogisticsGame.Day;
        }

        /// <summary>Fits a place's floor out as a cold room of a size and temperature (size 0 takes it out); the cost is paid now and a smaller or warmer room gives nothing back.</summary>
        public ColdRefusal SetRoom(BuildingRegistration reg, int size, bool frozen)
        {
            if (!CanHaveRoom(reg))
            {
                return ColdRefusal.Off;
            }
            string key = LogisticsGame.Key(reg.Address);
            int floor = LogisticsGame.Floor(reg), day = LogisticsGame.Day;
            size = Math.Max(0, Math.Min(ColdRoomRules.Sizes - 1, size));
            ColdRoom had = _cold.Room(key);
            if (size > 0 && ColdRoomRules.Sqm(floor, size) <= 0)
            {
                return ColdRefusal.Floor;
            }
            int hadSize = had != null ? had.Size : 0;
            if (size == hadSize && (size == 0 || frozen == had.Frozen))
            {
                return ColdRefusal.Same;
            }
            long cents = RoomCost(reg, size, frozen);
            if (!LogisticsGame.Pay(reg, cents, LogisticsGame.ColdFitKey))
            {
                return ColdRefusal.Cash;
            }
            if (size == 0)
            {
                _cold.Rooms.Remove(key);
            }
            else if (had == null)
            {
                _cold.Rooms[key] = new ColdRoom { Size = size, Frozen = frozen, Built = day, Serviced = day, Paid = day };
            }
            else
            {
                had.Size = size;
                had.Frozen = frozen;
            }
            _coldHour = -1;   // the list of rooms is read again
            _coldChanges++;
            _changes++;
            Logger?.Info("Cold rooms: " + LogisticsGame.NameOf(reg) + " fitted " + (size == 0 ? "without a cold room" : "with a " + (frozen ? "frozen" : "chilled") + " room of size " + size
                                                                                         + " (" + ColdRoomRules.Sqm(floor, size) + " m2)") + " for " + cents + " cents.");
            return ColdRefusal.None;
        }

        /// <summary>Services a room: due or not, its timer starts again, and a room that has failed is back at once for more.</summary>
        public ColdRefusal ServiceRoom(BuildingRegistration reg)
        {
            ColdRoom r = RoomAt(reg);
            if (r == null || !CanHaveRoom(reg))
            {
                return ColdRefusal.Off;
            }
            if (!LogisticsGame.Pay(reg, ServiceCost(reg), LogisticsGame.ColdServiceKey))
            {
                return ColdRefusal.Cash;
            }
            ColdRoomRules.Service(r, LogisticsGame.Day);
            _coldChanges++;
            _changes++;
            Logger?.Info("Cold rooms: " + LogisticsGame.NameOf(reg) + "'s room serviced.");
            return ColdRefusal.None;
        }

        /// <summary>The next size a press of More cold room would fit, at the temperature the place has; false when the floor has no more.</summary>
        public bool MoreRoom(BuildingRegistration reg, out int size, out bool frozen)
        {
            ColdRoom r = RoomAt(reg);
            size = r != null ? r.Size : 0;
            frozen = r != null && r.Frozen;
            int next = ColdRoomRules.NextSize(LogisticsGame.Floor(reg), size);
            if (CanHaveRoom(reg) && next > 0)
            {
                size = next;
                return true;
            }
            return false;
        }

        // One room a second, each once a game hour: its day's look when a day has turned, and whether its power is cut.
        private void ColdSecond(int today)
        {
            if (!ColdOn || _cold.Rooms.Count == 0)
            {
                return;
            }
            int hour = LogisticsGame.Now / 60;
            if (hour != _coldHour)
            {
                _coldHour = hour;
                _roomKeys.Clear();
                foreach (string key in _cold.Rooms.Keys)
                {
                    _roomKeys.Add(key);
                }
                _roomKeys.Sort(StringComparer.Ordinal);
            }
            if (_roomKeys.Count == 0)
            {
                return;
            }
            if (_coldAt >= _roomKeys.Count)
            {
                _coldAt = 0;
            }
            string at = _roomKeys[_coldAt++];
            if (_cold.Rooms.TryGetValue(at, out ColdRoom room) && room.Looked != hour)
            {
                room.Looked = hour;
                ColdLook(at, room, today);
            }
        }

        // A room looked at. Once a day: the day before's electricity where the city's power bill does not carry it, a failed room mended by itself when its days are over,
        // and the day's roll of a failure. Each hour: whether its power is cut, told once when it is.
        private void ColdLook(string key, ColdRoom r, int today)
        {
            BuildingRegistration reg = LogisticsGame.Reg(key);
            if (reg == null || !reg.RentedByPlayer)
            {
                _cold.Rooms.Remove(key);   // the place was given up: its fittings went with it
                _coldHour = -1;
                _coldChanges++;
                Logger?.Info("Cold rooms: the room at " + key + " went with the place, which is no longer rented.");
                return;
            }
            if (!GoingPublic.Mine(reg))
            {
                return;   // another player's place: theirs to run
            }
            bool changed = false;
            if (r.Paid < today)
            {
                int ran = 0;
                for (int d = Math.Max(r.Paid, today - WeekRing.Days); d < today; d++)   // each day since the last look (one, but for days skipped), a week at the most
                {
                    ran += ColdRoomRules.Ran(r, d) ? 1 : 0;
                }
                if (ran > 0 && !UtilitiesDirector.Bills(reg))
                {
                    long milli = ColdRoomRules.PowerMilli(ColdRoomRules.Sqm(LogisticsGame.Floor(reg), r.Size), r.Frozen);
                    LogisticsGame.Run(reg, (long)ColdRoomRules.PowerCents(milli, Prices.Level) * ran, LogisticsGame.ColdPowerKey);
                }
                if (ColdRoomRules.Day(r, ColdRoomRules.Seed(key), today))
                {
                    Logger?.Info("Cold rooms: " + LogisticsGame.NameOf(reg) + "'s room failed, " + ColdRoomRules.Overdue(r, today) + " day(s) past its service; out of use for "
                                 + ColdRoomRules.RepairDays + " day(s) unless it is serviced.");
                    if (r.Told < today)
                    {
                        r.Told = today;
                        Notifications.Show(NotificationType.Warning, "reallife_cold_failed", new Dictionary<string, string>
                        {
                            { "name", LogisticsGame.NameOf(reg) }, { "days", ColdRoomRules.RepairDays.ToString(System.Globalization.CultureInfo.InvariantCulture) }
                        }, 9f, null, null, true, false);
                    }
                }
                r.Paid = today;
                changed = true;   // the days to its service moved with the day
            }
            bool cut = !UtilitiesDirector.Supplied(reg, Service.Power);
            if (cut != r.Cut)
            {
                r.Cut = cut;
                changed = true;
                if (cut && r.Told < today)
                {
                    r.Told = today;
                    Notifications.Show(NotificationType.Warning, "reallife_cold_cut", new Dictionary<string, string> { { "name", LogisticsGame.NameOf(reg) } }, 9f, null, null, true, false);
                }
            }
            if (changed)
            {
                _coldChanges++;
            }
        }

        // ------------------------------------------------------------------------------------------------- the planner

        /// <summary>
        /// The planner for a place: each product that spoils there, what is used a day, what will spoil before it is used at that rate, worst first. False when spoilage is off or
        /// the place holds none.
        /// </summary>
        public bool Plan(BuildingRegistration place, List<PlanLine> into)
        {
            into.Clear();
            if (!SpoilOn || place == null || place.Address == null || !_spoil.Places.TryGetValue(LogisticsGame.Key(place.Address), out SpoilPlace p))
            {
                return false;
            }
            int today = LogisticsGame.Day;
            foreach (KeyValuePair<string, List<Cohort>> kv in p.Batches)
            {
                int held = SpoilRules.Total(kv.Value);
                if (held <= 0)
                {
                    continue;
                }
                int life = p.Lives.TryGetValue(kv.Key, out int l) ? l : SpoilRules.Life(kv.Key, LogisticsGame.Weighed(kv.Key), false);
                int coldLife = p.ColdLives.TryGetValue(kv.Key, out int cl) ? cl : 0, chilled = p.Chilled.TryGetValue(kv.Key, out int c) ? c : 0;
                int rate = p.Used.TryGetValue(kv.Key, out WeekRing ring) ? SpoilPlanRules.RateMilli(ring, today, out int _) : -1;
                int doomed = SpoilPlanRules.Doomed(kv.Value, life, coldLife, chilled, today, rate, out int first);   // none while the rate is not known
                int keeps = chilled >= held && coldLife > 0 ? coldLife : life;
                into.Add(new PlanLine { Item = kv.Key, Held = held, UseMilli = rate, Doomed = doomed, FirstDays = first, Safe = SpoilPlanRules.Safe(rate, keeps), Life = keeps });
            }
            into.Sort(ComparePlan);
            return into.Count > 0;
        }

        private static int ComparePlan(PlanLine a, PlanLine b)
        {
            int by = b.Doomed.CompareTo(a.Doomed);
            return by != 0 ? by : string.CompareOrdinal(a.Item, b.Item);
        }

        /// <summary>The total pieces the planner says will spoil at a place at the present rate; 0 when none or not known.</summary>
        public int DoomedAt(BuildingRegistration place)
        {
            if (!Plan(place, _plan))
            {
                return 0;
            }
            int n = 0;
            for (int i = 0; i < _plan.Count; i++)
            {
                n += _plan[i].Doomed;
            }
            return n;
        }

        /// <summary>
        /// Send more often: each route that feeds a place departs on more days of the week, or once more a day where it departs every day already, and the place's
        /// orders come on more days (the week's amount in more and smaller parts). Returns the routes and the place's days moved.
        /// </summary>
        public int FixSend(BuildingRegistration place)
        {
            if (place == null || place.Address == null || !GoingPublic.Mine(place))
            {
                return 0;
            }
            string key = LogisticsGame.Key(place.Address);
            int n = 0;
            if (TripsOn)
            {
                LogisticsGame.RoutesTo(key, _feeding);
                for (int i = 0; i < _feeding.Count; i++)
                {
                    RouteTimes r = Times(_feeding[i]);
                    int days = RouteDays(r), moreDays = DeliveryDayRules.MorePreset(days), moreRuns = NextRunChoice(r.Runs);
                    if (DaysOn && moreDays != days)
                    {
                        SetRouteDays(_feeding[i], moreDays);
                        n++;
                    }
                    else if (moreRuns > r.Runs)
                    {
                        SetTimes(_feeding[i], r.First, moreRuns, r.Gap);
                        n++;
                    }
                }
            }
            if (DaysOn && LogisticsGame.OrdersTo(key) > 0)
            {
                int mask = DaysAt(place), more = DeliveryDayRules.MorePreset(mask);
                n += more != mask && SetDays(place, more) == ColdRefusal.None ? 1 : 0;
            }
            return n;
        }

        private static int NextRunChoice(int runs)
        {
            for (int i = 0; i < TripRules.RunChoices.Length; i++)
            {
                if (TripRules.RunChoices[i] > runs)
                {
                    return TripRules.RunChoices[i];
                }
            }
            return runs;
        }

        /// <summary>
        /// Order less: each product the planner says will spoil has the targets of the route stops at the place lowered to what the place uses in the days the goods keep,
        /// and its orders' amounts to what it uses in a week (never more a delivery than it uses before the goods spoil). Returns how many targets and orders were lowered.
        /// </summary>
        public int FixOrder(BuildingRegistration place)
        {
            if (!GoingPublic.Mine(place) || !Plan(place, _plan))
            {
                return 0;
            }
            string key = LogisticsGame.Key(place.Address);
            LogisticsGame.RoutesTo(key, _feeding);
            int n = 0, mask = DaysAt(place);   // the days chosen, whether or not their Monday has come: the amounts are set for the weeks ahead
            for (int i = 0; i < _plan.Count; i++)
            {
                PlanLine line = _plan[i];
                if (line.Doomed <= 0 || line.UseMilli <= 0)
                {
                    continue;   // nothing was used in the days known: no rate to order by
                }
                for (int k = 0; k < _feeding.Count; k++)
                {
                    n += LogisticsGame.LowerTarget(_feeding[k], key, line.Item, Math.Max(line.Safe, 1)) > 0 ? 1 : 0;
                }
                n += LogisticsGame.LowerOrders(key, line.Item, SpoilPlanRules.PerWeek(line.UseMilli, line.Life, mask),
                    SpoilPlanRules.PerDelivery(line.UseMilli, line.Life, DeliveryDayRules.Longest(mask)));
            }
            if (n > 0)
            {
                _changes++;
                Logger?.Info("Cold store: " + n + " target(s) and order(s) lowered at " + LogisticsGame.NameOf(place) + " to what it uses before the goods spoil.");
            }
            return n;
        }

        // ------------------------------------------------------------------------------------------------- delivery days

        /// <summary>The days chosen for a place's orders, a mask, whether or not their Monday has come: the player's last choice, else Monday alone (the game's own).</summary>
        public int DaysAt(BuildingRegistration reg)
        {
            DayPlan plan = DaysOn && reg != null && reg.Address != null ? _cold.Plan(LogisticsGame.Key(reg.Address)) : null;
            return plan != null ? DeliveryDayRules.MaskFor(plan.Mask) : DeliveryDayRules.Weekly;
        }

        /// <summary>The days orders come to a place on now, a mask: those in force today.</summary>
        public int DaysNow(BuildingRegistration reg) => DaysInForce(reg, LogisticsGame.Day);

        /// <summary>The Monday a place's chosen days count from, while they still wait for it; 0 when the days chosen are the days in force.</summary>
        public int DaysFrom(BuildingRegistration reg)
        {
            DayPlan plan = DaysOn && reg != null && reg.Address != null ? _cold.Plan(LogisticsGame.Key(reg.Address)) : null;
            return DeliveryDayRules.Waits(plan, LogisticsGame.Day) ? plan.From : 0;
        }

        /// <summary>The day the next order is delivered to a place, by the game's own dates and the place's days; -1 when no repeating order goes there.</summary>
        public int NextDelivery(BuildingRegistration reg) => _running && reg != null && reg.Address != null ? LogisticsGame.NextOrderDay(LogisticsGame.Key(reg.Address), _maskAt) : -1;

        /// <summary>Repeating orders that go to a place.</summary>
        public int OrdersAt(BuildingRegistration reg) => reg != null && reg.Address != null ? LogisticsGame.OrdersTo(LogisticsGame.Key(reg.Address)) : 0;

        /// <summary>
        /// Chooses the days orders come to a place, one of the choices offered. The choice counts from the next Monday (DeliveryDayRules.Choose), and the amounts on
        /// the orders are not touched: they are the week's, and each chosen day brings its part.
        /// </summary>
        public ColdRefusal SetDays(BuildingRegistration reg, int mask)
        {
            if (!DaysOn || reg == null || reg.Address == null || !GoingPublic.Mine(reg) || !LogisticsGame.TakesOrders(reg) || DeliveryDayRules.PresetOf(mask) < 0)
            {
                return ColdRefusal.Off;
            }
            string key = LogisticsGame.Key(reg.Address);
            int day = LogisticsGame.Day;
            if (!_cold.Choose(key, mask, day))
            {
                return ColdRefusal.Same;
            }
            LogisticsGame.Retarget(_maskAt, Save.Day, Save.Hour, _cold.Late);
            _coldChanges++;
            _changes++;
            DayPlan plan = _cold.Plan(key);   // null once the place is back on the game's own Monday with nothing waiting
            Logger?.Info("Delivery days: orders to " + LogisticsGame.NameOf(reg) + " come on days " + DeliveryDayRules.MaskFor(mask) + " (a mask, Monday the lowest bit)"
                         + (DeliveryDayRules.Waits(plan, day) ? " from day " + plan.From + ", on days " + DeliveryDayRules.InForce(plan, day) + " until then." : "."));
            return ColdRefusal.None;
        }

        // The chosen days written on the game's orders: on a load or with the option on again, and each game hour but midnight, whose frame is the game's heaviest (the day
        // written stands till 01:00, which does the day's tidy). Inside the game's own hour (before, true) at its delivery hour the orders it is about to deliver are
        // held to today's part of their week's amount. Once a day the choices that are the game's own again, and those of places given up, go.
        private void DaysHour(int day, int hour, bool before)
        {
            if (_cold == null || (before && hour == 0))
            {
                return;
            }
            if (!before)
            {
                DaysResume(day, hour);
            }
            else
            {
                BusinessMoves.Settle();   // a move made since the last hour is followed before its orders are read at the new place (hours skipped leave the watch no second)
            }
            int clock = before && hour == DeliveryDayRules.DeliveryHour ? DeliveryDayRules.DeliveryHour - 1 : hour;   // inside the game's hour its deliveries are still to come
            _cold.TidyLate(day, clock);
            if (_cold.Days.Count == 0)
            {
                return;
            }
            LogisticsGame.Retarget(_maskAt, day, clock, _cold.Late);
            if (day != _daysLooked)
            {
                _daysLooked = day;
                DaysTidy(day);   // after the writing: a place's record goes only with its orders back on the game's own Monday
            }
            if (before && hour == DeliveryDayRules.DeliveryHour)
            {
                _heldOrders = LogisticsGame.HoldOrders(_maskAt, day, hour, LogisticsGame.HoldDue, _cold);
            }
        }

        /// <summary>
        /// The game's moving company moved a business of the player's (BusinessMoves): its delivery days and its late deliveries go with its orders
        /// (<see cref="ColdState.Moved"/>), over those of a business it replaced. The next hour's look writes the days: this may be told inside the game's 08:00
        /// hour with its deliveries still to come, where a day written now would pass today's over. Its cold room stays with the building.
        /// </summary>
        public int BusinessMoved(string from, string to, bool replaced)
        {
            int n = _running && !_broken && _cold != null ? _cold.Moved(from, to, LogisticsGame.Day) : 0;
            _coldChanges += n > 0 ? 1 : 0;
            return n;
        }

        // The days go on the orders again after they stood off them: each choice as it stood, or counting from the next Monday where the game has brought a week's
        // whole amount since, so no week's amount comes twice.
        private void DaysResume(int day, int hour)
        {
            int anew = _cold.Resume(day, hour);
            if (anew < 0)
            {
                return;
            }
            _coldChanges++;
            Logger?.Info("Delivery days: on the orders again at " + _cold.Days.Count + " place(s), " + anew + " of them from the next Monday, the game having brought this week's orders whole.");
        }

        /// <summary>
        /// A wholesaler's delivery was put off (the Business feature's late supplier moved the order's day on from <paramref name="was"/>). At a place with chosen
        /// days the hourly writing of the days would put it back or pass its part over, so it is noted: the order stays on its late day and brings then every
        /// part it was due (DeliveryDayRules.PutOff, LogisticsGame.Retarget and HoldOrders). Noted at a place without chosen days too, and while the days stand off
        /// the orders, so that days chosen or taken up again before the late day do not move it; there the game delivers it whole, as it is.
        /// </summary>
        public void OrderDelayed(Entities.DeliveryContract contract, int was)
        {
            if (!_running || _broken || GoingPublic.IsGuest || _cold == null || contract == null || !LogisticsGame.Delayable(contract, out string place, out string seller))
            {
                return;
            }
            LateOrder note = DeliveryDayRules.PutOff(_cold.Late, place, seller, was, contract.nextDeliveryDay);
            if (note != null)
            {
                _coldChanges++;
                Logger?.Info("Delivery days: the delivery to " + place + " from " + seller + " due on day " + note.Due + " comes on day " + note.Day
                             + " with every part it was due since.");
            }
        }

        /// <summary>
        /// The RLO interface's press on the game's own button for an urgent order of a wholesaler's contract. The game refuses one while any delivery is due tomorrow, and with
        /// chosen days there is one most of the week, though it brings a part only. Where an urgent order brings more than that part the press goes past the refusal to the game's
        /// question (<see cref="LogisticsGame.PressUrgent(Entities.DeliveryContract, Func{bool})"/>); in every other case it is the game's own press as it is.
        /// </summary>
        public static bool Urgent(Entities.DeliveryContract order, Func<bool> press) =>
            Past(d => LogisticsGame.Sooner(order, d._maskAt, d._cold.Late)) ? LogisticsGame.PressUrgent(order, press) : press();

        /// <summary>The same for an order with an importer.</summary>
        public static bool Urgent(Entities.ImportPartnership order, Func<bool> press) =>
            Past(d => LogisticsGame.Sooner(order, d._maskAt, d._cold.Late)) ? LogisticsGame.PressUrgent(order, press) : press();

        private static bool Past(Func<LogisticsDirector, bool> sooner)
        {
            LogisticsDirector d = Instance;
            try
            {
                return d != null && d.DaysOn && !d._broken && d._cold.Days.Count > 0 && sooner(d);
            }
            catch (Exception e)
            {
                Logger?.Error(e);   // the game's own press then, refusal and all
                return false;
            }
        }

        /// <summary>
        /// The days of the week the game's orders come to a place on, in force on a day, a mask: Monday alone for a place with none chosen (the game's own) and while
        /// delivery days are off. For the mod's managers, who set the week's amount of a place's orders, and the rota planner, which counts what comes on each day
        /// and asks with each stamp it takes: no key is made while no place has days chosen.
        /// </summary>
        public int DaysInForce(BuildingRegistration reg, int day) => DaysOn && _cold.Days.Count > 0 && reg != null && reg.Address != null
            ? DeliveryDayRules.InForce(_cold.Plan(LogisticsGame.Key(reg.Address)), day) : DeliveryDayRules.Weekly;

        /// <summary>
        /// Pieces of a product the parts of a wholesaler's order have brought since the last Monday at 08:00, for the mod's managers, who work out from it what their
        /// place uses: they are counted apart from the game's two counts of the order.
        /// </summary>
        public int PartsCame(Entities.DeliveryContract contract, string item) => _running && _cold != null && LogisticsGame.Between(contract, out string place, out string seller)
            ? _cold.CameIn(place, seller, item, HourRules.LatestMonday(LogisticsGame.Day, Save.Hour)) : 0;

        /// <summary>
        /// The hour watch is about to bring deliveries the game's own hour did not reach (true), and has brought them (false). The orders of the places with chosen
        /// days whose hour went by are held to the part of the day they were due, as in the game's own delivery hour, then put back, with the next chosen day
        /// written on what was brought. One pass over the orders once a game hour, in the watch's own look; nothing is held while the game's hours run.
        /// </summary>
        public void WatchBrings(bool before)
        {
            try
            {
                if (before)
                {
                    _watchHeld = false;
                    if (DaysOn && !_broken && Save != null && !LoadScene.isLoading && _cold.Days.Count > 0)
                    {
                        _heldOrders = LogisticsGame.HoldOrders(_maskAt, Save.Day, Save.Hour, LogisticsGame.HoldMissed, _cold);
                        _watchHeld = LogisticsGame.HoldingOrders;
                    }
                    return;
                }
                if (!_watchHeld)
                {
                    return;
                }
                _watchHeld = false;
                OrdersReleased("the hour watch's look");
                if (DaysOn && !_broken && Save != null && _cold.Days.Count > 0)
                {
                    LogisticsGame.Retarget(_maskAt, Save.Day, Save.Hour, _cold.Late);
                }
            }
            catch (Exception e)
            {
                _watchHeld = false;
                LogisticsGame.ReleaseOrders();
                Fault("the hour watch's deliveries", e);
            }
        }

        private void DaysTidy(int day)
        {
            _dayKeys.Clear();
            foreach (KeyValuePair<string, DayPlan> kv in _cold.Days)
            {
                BuildingRegistration reg = _cold.Done(kv.Key, kv.Value, day) ? null : LogisticsGame.Reg(kv.Key);
                if (reg == null || !reg.RentedByPlayer)
                {
                    _dayKeys.Add(kv.Key);
                }
            }
            for (int i = 0; i < _dayKeys.Count; i++)
            {
                _cold.Days.Remove(_dayKeys[i]);
            }
            if (_dayKeys.Count > 0)
            {
                _coldChanges++;
                Logger?.Info("Delivery days: " + _dayKeys.Count + " place(s) are on the game's own Monday again, or were given up.");
            }
            _dayKeys.Clear();
        }

        // Delivery days switched off in the options, or the feature stopping in the middle of play: the game's own Monday goes back on the orders a chosen day stood on,
        // for no hour of the mod's holds them to the day's part from here on. The choices stay in the save for when the days are taken up again (DaysResume).
        private void DaysOff()
        {
            if (_cold == null || Save == null)
            {
                return;
            }
            OrdersReleased("delivery days switched off");
            if (!_cold.Rest(LogisticsGame.Day, Save.Hour))
            {
                return;   // no choice of days, or off already when the save was made
            }
            int n = LogisticsGame.RestoreMondays(_maskAt, LogisticsGame.Day);
            _coldChanges++;
            Logger?.Info("Delivery days: switched off; " + n + " order(s) are back on the game's own Monday.");
        }

        // The same where the feature stops: in a try of its own, for what stopped it may be in the orders themselves, and the rest of the stop goes on.
        private void DaysStop()
        {
            if (!_daysOn)
            {
                return;
            }
            try
            {
                DaysOff();
            }
            catch (Exception e)
            {
                LogisticsGame.ReleaseOrders();
                Logger?.Error(e);
            }
            _daysOn = false;
        }

        // The game's own hour is over: every held amount back, and at the delivery hour the next chosen day written at once on what the game has just delivered.
        private void OrdersHourEnd()
        {
            if (LogisticsGame.HoldingOrders)
            {
                OrdersReleased("the end of the game's hour");
            }
            if (DaysOn && !_broken && Save != null && Save.Hour == DeliveryDayRules.DeliveryHour && _cold.Days.Count > 0)
            {
                LogisticsGame.Retarget(_maskAt, Save.Day, Save.Hour, _cold.Late);   // (a late order that came this hour has its note made void here)
            }
        }

        private void OrdersReleased(string when)
        {
            int n = LogisticsGame.ReleaseOrders();
            if (n > 0 && (Verbose || when != "the end of the game's hour"))
            {
                Logger?.Info("Delivery days check (the morning's deliveries): " + n + " order amount(s) held to the day's part and put back at " + when + ": "
                             + (n == _heldOrders ? "PASS" : "FAIL"));
            }
            _heldOrders = 0;
            try
            {
                LogisticsGame.AfterOrders();
            }
            catch (Exception e)
            {
                Logger?.Error(e);   // the orders stand as they should: only a message or a note of the week's limit is missing
            }
        }

        // ------------------------------------------------------------------------------------------------- options > tests

        /// <summary>
        /// Options > Tests: the player's warehouses and factories read for cold rooms, and the orders of the places with chosen days held to today's part and put back at
        /// once; nothing is paid or delivered, one line each in the log.
        /// </summary>
        public void TestCold()
        {
            if (!ColdOn && !DaysOn)
            {
                Tell("reallife_cold_test_off", 0, 0);
                return;
            }
            LogisticsGame.Stores(_stores);
            _storesHour = LogisticsGame.Now / 60;
            int places = 0, ok = 0;
            for (int i = 0; i < _stores.Count; i++)
            {
                BuildingRegistration reg = _stores[i];
                ColdRoom r = RoomAt(reg);
                int pieces = RoomPieces(reg, out bool working, out bool cut), doomed = DoomedAt(reg), mask = DaysNow(reg);
                bool pass = r == null || pieces == ColdRoomRules.Pieces(LogisticsGame.Floor(reg), r.Size);
                places++;
                ok += pass ? 1 : 0;
                Logger?.Info("Cold store check (the test, " + LogisticsGame.NameOf(reg) + "): floor " + LogisticsGame.Floor(reg) + " m2, " + (r == null ? "no cold room"
                             : (r.Frozen ? "frozen" : "chilled") + " room of " + pieces + " piece(s), " + (working ? "working" : cut ? "power cut" : "failed")) + ", " + doomed
                             + " piece(s) would spoil at the present rate, deliveries on days " + mask + " (" + OrdersAt(reg) + " order(s), next on day " + NextDelivery(reg) + "): "
                             + (pass ? "PASS" : "FAIL"));
            }
            bool orders = true, held0 = DaysOn && !LogisticsGame.HoldingOrders;
            if (held0)
            {
                long before = LogisticsGame.OrderSum();
                int held = LogisticsGame.HoldOrders(_maskAt, LogisticsGame.Day, Save.Hour, LogisticsGame.HoldEvery, _cold), back = LogisticsGame.ReleaseOrders();
                orders = held == back && before == LogisticsGame.OrderSum();
                Logger?.Info("Delivery days check (the test): " + held + " order amount(s) of the places with chosen days held to today's part and " + back + " put back, the amounts "
                             + (before == LogisticsGame.OrderSum() ? "as they were" : "NOT as they were") + ": " + (orders ? "PASS" : "FAIL"));
            }
            Logger?.Info("Cold store check (the test): " + places + " warehouse(s) or factory(ies), " + _cold.Rooms.Count + " cold room(s), " + _cold.Days.Count
                         + " place(s) with chosen delivery days: " + (ok == places && orders ? "PASS" : "FAIL"));
            Tell("reallife_cold_test_done", places + (held0 ? 1 : 0), ok + (held0 && orders ? 1 : 0));   // the orders' dry run is one more thing read
        }
    }
}
