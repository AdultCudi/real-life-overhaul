using System;
using System.Collections.Generic;
using Buildings.Office.Headquarters;
using RealLifeOverhaul.Utilities;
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

    public sealed partial class LogisticsDirector
    {
        private ColdState _cold;
        private bool _coldOn, _daysOn;
        private Func<BuildingRegistration, ColdCover> _cover;
        private Func<string, int> _maskOf;
        private readonly List<BuildingRegistration> _stores = new List<BuildingRegistration>(8);
        private readonly List<string> _roomKeys = new List<string>(8);
        private readonly List<PlanLine> _plan = new List<PlanLine>(8);
        private readonly List<Buildings.Office.Headquarters.LogisticsManagerPlan> _feeding = new List<Buildings.Office.Headquarters.LogisticsManagerPlan>(4);
        private int _coldAt, _coldHour = -1;

        /// <summary>Whether cold rooms run now: the option on and goods spoiling.</summary>
        public bool ColdOn => _running && _coldOn && _spoilOn;

        /// <summary>Whether the chosen delivery days are put on the game's orders now.</summary>
        public bool DaysOn => _running && _daysOn;

        public static bool ColdWanted => SpoilWanted && Settings.LivingColdRooms;

        public static bool DaysWanted => Settings.Economy && Settings.LivingPopulation && Settings.LivingDeliveryDays;

        /// <summary>Counted up whenever a cold room or a delivery day changes, so a page lays itself again only then.</summary>
        public int ColdChanges => _coldChanges;
        private int _coldChanges;

        private void ColdStart()
        {
            _coldAt = 0;
            _coldHour = -1;
            _cover = CoverFor;
            _maskOf = MaskOf;
            LogisticsGame.CoverOf = _cover;
            UtilitiesBridges.ExtraPower = ColdUse;
            if (_daysOn)
            {
                DaysHour(LogisticsGame.Day, Save.Hour);   // a load keeps the days the player chose on the orders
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
            _cover = null;
            _maskOf = null;
        }

        private int MaskOf(string key) => _cold != null && _cold.Days.TryGetValue(key, out int m) ? m : 0;

        // ------------------------------------------------------------------------------------------------- the rooms

        private ColdCover CoverFor(BuildingRegistration reg)
        {
            if (!_coldOn || _cold == null || reg == null || reg.Address == null || _cold.Rooms.Count == 0)
            {
                return default;
            }
            ColdRoom r = _cold.Room(LogisticsGame.Key(reg.Address));
            if (r == null || ColdRoomRules.Broken(r, LogisticsGame.Day) || !UtilitiesDirector.Supplied(reg, Service.Power))
            {
                return default;
            }
            return new ColdCover { Pieces = ColdRoomRules.Pieces(LogisticsGame.Floor(reg), r.Size), Frozen = r.Frozen };
        }

        // The utilities' own bill carries a room's power: thousandths of a kWh a room uses on a day, none when it is out of use.
        private long ColdUse(BuildingRegistration reg, int day)
        {
            if (!_coldOn || _cold == null || reg == null || reg.Address == null)
            {
                return 0;
            }
            ColdRoom r = _cold.Room(LogisticsGame.Key(reg.Address));
            if (r == null || day < r.Built || (r.BrokenUntil > 0 && day < r.BrokenUntil && day >= r.BrokenUntil - ColdRoomRules.RepairDays))
            {
                return 0;
            }
            return ColdRoomRules.PowerMilli(ColdRoomRules.Sqm(LogisticsGame.Floor(reg), r.Size), r.Frozen);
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
            _cold.Rooms.TryGetValue(key, out ColdRoom had);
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
            else if (had == null || had.Size == 0)
            {
                _cold.Rooms[key] = new ColdRoom { Size = size, Frozen = frozen, Built = day, Serviced = day, Paid = day };
            }
            else
            {
                had.Size = size;
                had.Frozen = frozen;
            }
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
            r.Serviced = LogisticsGame.Day;
            r.BrokenUntil = 0;
            _coldChanges++;
            _changes++;
            Logger?.Info("Cold rooms: " + LogisticsGame.NameOf(reg) + "'s room serviced.");
            return ColdRefusal.None;
        }

        /// <summary>The next size and temperature a press of More cold room would fit: a larger room, then frozen; false when the floor has no more.</summary>
        public bool MoreRoom(BuildingRegistration reg, out int size, out bool frozen)
        {
            ColdRoom r = RoomAt(reg);
            int floor = LogisticsGame.Floor(reg);
            size = r != null ? r.Size : 0;
            frozen = r != null && r.Frozen;
            int next = ColdRoomRules.NextSize(floor, size);
            if (CanHaveRoom(reg) && next > 0)
            {
                size = next;
                return true;
            }
            return false;
        }

        // The day's work for the rooms, one a second: the electricity of the days gone by that the city's bill does not carry, the day's roll of a failure, a failed room mended by itself.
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
            if (_cold.Rooms.TryGetValue(at, out ColdRoom room) && room.Paid < today - 1)
            {
                ColdDays(at, room, today);
            }
        }

        // The completed days after the last one looked at, at most two weeks of them: each day's failure roll, its electricity when the mod books it itself.
        private void ColdDays(string key, ColdRoom r, int today)
        {
            BuildingRegistration reg = LogisticsGame.Reg(key);
            if (reg == null)
            {
                return;
            }
            bool billed = UtilitiesDirector.Bills(reg);
            int floor = LogisticsGame.Floor(reg), sqm = ColdRoomRules.Sqm(floor, r.Size), seed = ColdRoomRules.Seed(key), level = Prices.Level;
            long cents = 0;
            int from = Math.Max(r.Paid + 1, today - 14), failed = -1;
            for (int d = from; d < today; d++)
            {
                if (r.BrokenUntil > 0 && d >= r.BrokenUntil)
                {
                    r.Serviced = Math.Max(r.Serviced, r.BrokenUntil);   // mended by itself, which counts as a service
                    r.BrokenUntil = 0;
                }
                if (!ColdRoomRules.Broken(r, d) && ColdRoomRules.Fails(r, seed, d))
                {
                    r.BrokenUntil = d + ColdRoomRules.RepairDays;
                    failed = d;
                }
                if (!billed && !ColdRoomRules.Broken(r, d))
                {
                    cents += ColdRoomRules.PowerCents(ColdRoomRules.PowerMilli(sqm, r.Frozen), level);
                }
            }
            r.Paid = today - 1;
            LogisticsGame.Run(reg, cents, LogisticsGame.ColdPowerKey);
            if (failed >= 0 && r.Told < today)
            {
                r.Told = today;
                Notifications.Show(NotificationType.Warning, "reallife_cold_failed", new Dictionary<string, string>
                {
                    { "name", LogisticsGame.NameOf(reg) }, { "days", ColdRoomRules.RepairDays.ToString(System.Globalization.CultureInfo.InvariantCulture) }
                }, 9f, null, null, true, false);
            }
            _coldChanges++;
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
                int first;
                int doomed = rate >= 0 ? SpoilPlanRules.Doomed(kv.Value, life, coldLife, chilled, today, rate, out first) : SpoilPlanRules.Doomed(kv.Value, life, coldLife, chilled, today, -1, out first);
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

        /// <summary>Send more often: the routes that feed a place run one more step a day (smaller loads, more of them), else its orders come on more days a week. Returns what was moved.</summary>
        public int FixSend(BuildingRegistration place)
        {
            if (place == null || place.Address == null)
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
                    int more = NextRunChoice(r.Runs);
                    if (more > r.Runs)
                    {
                        SetTimes(_feeding[i], r.First, more, r.Gap);
                        n++;
                    }
                }
            }
            if (DaysOn && LogisticsGame.OrdersTo(key) > 0)
            {
                int mask = _cold.DaysOf(key), more = DeliveryDayRules.MorePreset(mask);
                if (more != DeliveryDayRules.Clean(mask))
                {
                    SetDays(place, more);
                    n++;
                }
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
        /// Order less: each product the planner says will spoil has its route stops' targets and its orders' amounts at the place lowered to what the place uses in the days the goods keep. Returns
        /// how many targets and orders were lowered.
        /// </summary>
        public int FixOrder(BuildingRegistration place)
        {
            if (!Plan(place, _plan))
            {
                return 0;
            }
            string key = LogisticsGame.Key(place.Address);
            LogisticsGame.RoutesTo(key, _feeding);
            int n = 0, gap = DeliveryDayRules.Longest(_cold != null ? _cold.DaysOf(key) : DeliveryDayRules.Weekly);
            for (int i = 0; i < _plan.Count; i++)
            {
                PlanLine line = _plan[i];
                if (line.Doomed <= 0 || line.UseMilli <= 0)
                {
                    continue;
                }
                for (int k = 0; k < _feeding.Count; k++)
                {
                    n += LogisticsGame.LowerTarget(_feeding[k], key, line.Item, Math.Max(line.Safe, 1)) > 0 ? 1 : 0;
                }
                n += LogisticsGame.LowerOrders(key, line.Item, SpoilPlanRules.PerDelivery(line.UseMilli, line.Life, gap));
            }
            if (n > 0)
            {
                _changes++;
                Logger?.Info("Cold store: " + n + " target(s) and order(s) lowered at " + LogisticsGame.NameOf(place) + " to what it uses before the goods spoil.");
            }
            return n;
        }

        // ------------------------------------------------------------------------------------------------- delivery days

        /// <summary>The days orders are delivered to a place, a mask: the player's choice, else Monday alone (the game's own).</summary>
        public int DaysAt(BuildingRegistration reg) => reg != null && reg.Address != null && _cold != null ? _cold.DaysOf(LogisticsGame.Key(reg.Address)) : DeliveryDayRules.Weekly;

        /// <summary>The day the next order is delivered to a place, by the game's own dates; -1 when no repeating order goes there.</summary>
        public int NextDelivery(BuildingRegistration reg) => reg != null && reg.Address != null ? LogisticsGame.NextOrderDay(LogisticsGame.Key(reg.Address)) : -1;

        /// <summary>Repeating orders that go to a place.</summary>
        public int OrdersAt(BuildingRegistration reg) => reg != null && reg.Address != null ? LogisticsGame.OrdersTo(LogisticsGame.Key(reg.Address)) : 0;

        /// <summary>Chooses the days orders come to a place and puts them on its orders now; Monday alone gives the orders the game's own next Monday back.</summary>
        public ColdRefusal SetDays(BuildingRegistration reg, int mask)
        {
            if (!DaysOn || reg == null || reg.Address == null || !reg.RentedByPlayer || !GoingPublic.Mine(reg))
            {
                return ColdRefusal.Off;
            }
            string key = LogisticsGame.Key(reg.Address);
            mask = DeliveryDayRules.Clean(mask);
            if (mask == 0 || mask == _cold.DaysOf(key))
            {
                return ColdRefusal.Same;
            }
            if (mask == DeliveryDayRules.Weekly)
            {
                _cold.Days.Remove(key);
                LogisticsGame.Restore(key);
            }
            else
            {
                _cold.Days[key] = mask;
                LogisticsGame.Retarget(_maskOf, Save.Day, Save.Hour == DeliveryDayRules.DeliveryHour ? DeliveryDayRules.DeliveryHour - 1 : Save.Hour);
            }
            _coldChanges++;
            _changes++;
            Logger?.Info("Delivery days: orders to " + LogisticsGame.NameOf(reg) + " now come on days " + mask + " (a mask, Monday the lowest bit).");
            return ColdRefusal.None;
        }

        // The game's hour: at 08:00, before its own deliveries, an order due today is written for today when today is a chosen day; at every other hour the next chosen day.
        private void DaysHour(int day, int hour)
        {
            if (_cold == null || _cold.Days.Count == 0)
            {
                return;
            }
            LogisticsGame.Retarget(_maskOf, day, hour == DeliveryDayRules.DeliveryHour ? DeliveryDayRules.DeliveryHour - 1 : hour);
        }

        // ------------------------------------------------------------------------------------------------- options > tests

        /// <summary>Options > Tests: the player's warehouses and factories read for cold rooms, and the days put on the game's orders; nothing is paid, one line each in the log.</summary>
        public void TestCold()
        {
            if (!ColdOn && !DaysOn)
            {
                Tell("reallife_cold_test_off", 0, 0);
                return;
            }
            LogisticsGame.Stores(_stores);
            int places = 0, ok = 0;
            for (int i = 0; i < _stores.Count; i++)
            {
                BuildingRegistration reg = _stores[i];
                ColdRoom r = RoomAt(reg);
                int pieces = RoomPieces(reg, out bool working, out bool cut), doomed = DoomedAt(reg), mask = DaysAt(reg);
                bool pass = r == null || pieces == ColdRoomRules.Pieces(LogisticsGame.Floor(reg), r.Size);
                places++;
                ok += pass ? 1 : 0;
                Logger?.Info("Cold store check (the test, " + LogisticsGame.NameOf(reg) + "): " + (r == null ? "no cold room" : (r.Frozen ? "frozen" : "chilled") + " room of " + pieces
                             + " piece(s), " + (working ? "working" : cut ? "power cut" : "failed")) + ", " + doomed + " piece(s) would spoil at the present rate, deliveries on days " + mask
                             + " (" + OrdersAt(reg) + " order(s)): " + (pass ? "PASS" : "FAIL"));
            }
            Logger?.Info("Cold store check (the test): " + places + " warehouse(s) or factory(ies), " + _cold.Rooms.Count + " cold room(s), " + _cold.Days.Count + " place(s) with chosen delivery days: "
                         + (ok == places ? "PASS" : "FAIL"));
            Tell("reallife_cold_test_done", places, ok);
        }
    }
}
