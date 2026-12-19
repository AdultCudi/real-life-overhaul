using System;
using System.Collections.Generic;
using System.Text;
using Extensions;
using Localizor;
using RealLifeOverhaul.Calendar;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Interiors;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Cold store page of a place written as lines: the planner on the left (what will spoil before it is used, and the three presses that prevent it), the cold room
    /// and the delivery days on the right. The game's own BizMan tab (ColdTab) and the RLO interface's page both ask for these lines, and the door's list window
    /// (ColdVisit) works the same presses, so the three say the same. Written when a business opens or a button is pressed, never a frame.
    /// </summary>
    internal static class ColdPage
    {
        public const string GuideTitle = "reallife_meta_title_coldstore";   // the Guide's page of the cold store, the planner and the delivery days
        private const int ListMost = 8;                                       // products the planner lists

        private static readonly List<PlanLine> Planned = new List<PlanLine>(8);

        /// <summary>Set by the game's tab: written afresh after a press, when its boxes are showing.</summary>
        public static Action Changed;

        /// <summary>
        /// A place the page is for: one of the player's own shops, warehouses or factories (a place the game delivers orders to, never a home or an office), while
        /// spoilage or delivery days run.
        /// </summary>
        public static bool Wanted(BuildingRegistration reg)
        {
            LogisticsDirector d = LogisticsDirector.Instance;
            return d != null && d.Running && reg != null && GoingPublic.Mine(reg) && LogisticsGame.TakesOrders(reg) && (d.SpoilOn || d.DaysOn);
        }

        public static void Lines(BuildingRegistration reg, IInteriorLines left, IInteriorLines right)
        {
            LogisticsDirector d = LogisticsDirector.Instance;
            if (d == null || !Wanted(reg))
            {
                left.Title(reg != null ? LogisticsGame.NameOf(reg) : string.Empty);
                left.Line("reallife_cold_none".GetLocalization());
                left.Guide(GuideTitle);
                return;
            }
            Plan(left, d, reg);
            Room(right, d, reg);
            Days(right, d, reg);
            right.Note(Ui.UiText.Fill("reallife_cold_trips_note", "hour", Ui.UiClock.Hour(DeliveryDayRules.DeliveryHour)));
            right.Settings("trips");
            right.Guide(GuideTitle);
        }

        // ------------------------------------------------------------------------------------------------- the planner

        private static void Plan(IInteriorLines b, LogisticsDirector d, BuildingRegistration reg)
        {
            b.Title(LogisticsGame.NameOf(reg));
            b.Headline("reallife_cold_head_plan");
            if (!d.SpoilOn)
            {
                b.Line("reallife_cold_plan_off".GetLocalization());
                return;
            }
            if (!d.Plan(reg, Planned))
            {
                b.Line("reallife_cold_plan_none".GetLocalization());
                return;
            }
            int doomed = 0, shown = 0;
            for (int i = 0; i < Planned.Count; i++)
            {
                doomed += Planned[i].Doomed;
            }
            for (int i = 0; i < Planned.Count && shown < ListMost; i++, shown++)
            {
                PlanLine line = Planned[i];
                string name = line.Item.GetLocalization();
                if (line.UseMilli < 0)
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_plan_unknown", "item", name, "held", Ui.UiText.Whole(line.Held)));
                }
                else if (line.Doomed > 0)
                {
                    string when = line.FirstDays <= 1 ? "reallife_cold_plan_when_tonight".GetLocalization() : Ui.UiText.Fill("reallife_cold_plan_when_days", "days", Ui.UiText.Whole(line.FirstDays));
                    b.Line(Ui.UiText.Fill("reallife_cold_plan_doomed", "item", name, "doomed", Ui.UiText.Whole(line.Doomed), "held", Ui.UiText.Whole(line.Held),
                        "when", when, "use", Use(line.UseMilli), "life", Ui.UiText.Whole(line.Life), "safe", Ui.UiText.Whole(line.Safe)), CellTone.Red);
                }
                else
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_plan_ok", "item", name, "held", Ui.UiText.Whole(line.Held), "use", Use(line.UseMilli)), CellTone.Green);
                }
            }
            if (Planned.Count > shown)
            {
                b.Note(Ui.UiText.Fill("reallife_cold_plan_more", "count", Ui.UiText.Whole(Planned.Count - shown)));
            }
            if (doomed <= 0)
            {
                b.Line("reallife_cold_plan_clear".GetLocalization(), CellTone.Green);
                return;
            }
            b.Line(Ui.UiText.Fill("reallife_cold_plan_total", "count", Ui.UiText.Whole(doomed)), CellTone.Red);
            b.Button(InfoBox.Additional, "reallife_cold_btn_send", () => Press(() => Send(d, reg)));
            b.Button(InfoBox.Additional, "reallife_cold_btn_order", () => Press(() => Order(d, reg)));
            if (d.CanHaveRoom(reg) && d.MoreRoom(reg, out int size, out bool frozen))
            {
                b.Button(InfoBox.Additional, "reallife_cold_btn_room", () => AskRoom(d, reg, size, frozen));
            }
            b.Note("reallife_cold_fix_note".GetLocalization());
        }

        // Pieces a day in words: whole from ten a day, a decimal place under that, two under one a day.
        private static string Use(int milli) => milli >= 10000 ? Ui.UiText.Whole((milli + 500) / 1000)
            : (milli / 1000f).ToString(milli >= 1000 ? "0.#" : "0.##", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Send more often, and the notice of what it did.</summary>
        public static void Send(LogisticsDirector d, BuildingRegistration reg)
        {
            int n = d.FixSend(reg);
            Notifications.Show(n > 0 ? NotificationType.Info : NotificationType.Warning, n > 0 ? "reallife_cold_sent" : "reallife_cold_sent_none", null, 8f, null, null, true, false);
        }

        /// <summary>Order less, and the notice of what it did.</summary>
        public static void Order(LogisticsDirector d, BuildingRegistration reg)
        {
            int n = d.FixOrder(reg);
            Notifications.Show(n > 0 ? NotificationType.Info : NotificationType.Warning, n > 0 ? "reallife_cold_ordered" : "reallife_cold_ordered_none",
                n > 0 ? new Dictionary<string, string> { { "count", Ui.UiText.Whole(n) } } : null, 8f, null, null, true, false);
        }

        // ------------------------------------------------------------------------------------------------- the room

        private static void Room(IInteriorLines b, LogisticsDirector d, BuildingRegistration reg)
        {
            b.Title("reallife_cold_head_room".GetLocalization());
            if (!LogisticsGame.IsStore(reg))
            {
                b.Line("reallife_cold_room_shop".GetLocalization());
            }
            else if (!d.ColdOn)
            {
                b.Line("reallife_cold_room_off".GetLocalization());
            }
            else
            {
                RoomLines(b, d, reg);
            }
        }

        private static void RoomLines(IInteriorLines b, LogisticsDirector d, BuildingRegistration reg)
        {
            int floor = LogisticsGame.Floor(reg);
            ColdRoom r = d.RoomAt(reg);
            if (r == null)
            {
                b.Line(Ui.UiText.Fill("reallife_cold_room_none", "sqm", Ui.UiText.Whole(floor)));
            }
            else
            {
                int pieces = d.RoomPieces(reg, out bool working, out bool cut);
                b.Line(Ui.UiText.Fill("reallife_cold_room_state", "kind", Kind(r.Frozen), "sqm", Ui.UiText.Whole(ColdRoomRules.Sqm(floor, r.Size)), "pieces", Ui.UiText.Whole(pieces),
                    "amount", Ui.UiText.Money(d.RoomDayCents(reg) / 100f)));
                if (cut)
                {
                    b.Line("reallife_cold_room_cut".GetLocalization(), CellTone.Red);
                }
                else if (!working)
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_room_failed", "days", Ui.UiText.Whole(Math.Max(1, r.BrokenUntil - LogisticsGame.Day))), CellTone.Red);
                }
                int due = d.ServiceInDays(reg);
                if (due >= 0)
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_room_service", "days", Ui.UiText.Whole(due)));
                }
                else
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_room_overdue", "days", Ui.UiText.Whole(-due), "chance", (ColdRoomRules.FailMille(r, LogisticsGame.Day) / 10f).ToString("0.#",
                        System.Globalization.CultureInfo.InvariantCulture)), CellTone.Yellow);
                }
            }
            int next = ColdRoomRules.NextSize(floor, r != null ? r.Size : 0);
            if (next > 0)
            {
                bool frozen = r != null && r.Frozen;
                b.Line(NextWords(d, reg, floor, next, frozen));
                b.Button(InfoBox.Positive, r == null ? "reallife_cold_btn_fit" : "reallife_cold_btn_bigger", () => AskRoom(d, reg, next, frozen));
            }
            if (r != null)
            {
                int smaller = ColdRoomRules.PreviousSize(floor, r.Size);
                if (smaller > 0)
                {
                    b.Button(InfoBox.Additional, "reallife_cold_btn_smaller", () => AskRoom(d, reg, smaller, r.Frozen));
                }
                b.Button(InfoBox.Additional, r.Frozen ? "reallife_cold_btn_chilled" : "reallife_cold_btn_frozen", () => AskRoom(d, reg, r.Size, !r.Frozen));
                b.Button(InfoBox.Additional, "reallife_cold_btn_service", () => AskService(d, reg));
                b.Button(InfoBox.Negative, "reallife_cold_btn_remove", () => AskRoom(d, reg, 0, false));
            }
            b.Note("reallife_cold_room_note".GetLocalization());
        }

        /// <summary>The next size in words: its floor, the pieces it keeps, what fitting it out costs from what the place has, and its electricity a day.</summary>
        public static string NextWords(LogisticsDirector d, BuildingRegistration reg, int floor, int size, bool frozen)
        {
            int sqm = ColdRoomRules.Sqm(floor, size);
            return Ui.UiText.Fill("reallife_cold_room_next", "sqm", Ui.UiText.Whole(sqm), "pieces", Ui.UiText.Whole(ColdRoomRules.Pieces(floor, size)),
                "cost", Ui.UiText.Money(d.RoomCost(reg, size, frozen) / 100f), "amount", Ui.UiText.Money(ColdRoomRules.PowerCents(ColdRoomRules.PowerMilli(sqm, frozen), Prices.Level) / 100f));
        }

        public static string Kind(bool frozen) => (frozen ? "reallife_cold_kind_frozen" : "reallife_cold_kind_chilled").GetLocalization();

        /// <summary>The question before a room is fitted, resized or taken out: what it costs, then the press.</summary>
        public static void AskRoom(LogisticsDirector d, BuildingRegistration reg, int size, bool frozen)
        {
            long cents = d.RoomCost(reg, size, frozen);
            int floor = LogisticsGame.Floor(reg), sqm = ColdRoomRules.Sqm(floor, size);
            string body = size == 0 ? "reallife_cold_q_remove_body".GetLocalization()
                : Ui.UiText.Fill("reallife_cold_q_fit_body", "kind", Kind(frozen), "sqm", Ui.UiText.Whole(sqm), "pieces", Ui.UiText.Whole(ColdRoomRules.Pieces(floor, size)),
                    "cost", Ui.UiText.Money(cents / 100f), "amount", Ui.UiText.Money(ColdRoomRules.PowerCents(ColdRoomRules.PowerMilli(sqm, frozen), Prices.Level) / 100f));
            GameConfirm.Show((size == 0 ? "reallife_cold_q_remove_title" : "reallife_cold_q_fit_title").GetLocalization(), body,
                () => UiClone.Safe(() => Press(() => Told(d.SetRoom(reg, size, frozen), cents))), null, null, null, false, size == 0);
        }

        public static void AskService(LogisticsDirector d, BuildingRegistration reg)
        {
            long cents = d.ServiceCost(reg);
            GameConfirm.Show("reallife_cold_q_service_title".GetLocalization(), Ui.UiText.Fill("reallife_cold_q_service_body", "cost", Ui.UiText.Money(cents / 100f)),
                () => UiClone.Safe(() => Press(() => Told(d.ServiceRoom(reg), cents))), null, null, null, false, false);
        }

        private static void Told(ColdRefusal why, long cents)
        {
            if (why == ColdRefusal.None)
            {
                Notifications.Show(NotificationType.Info, cents > 0 ? "reallife_cold_done_paid" : "reallife_cold_done",
                    cents > 0 ? new Dictionary<string, string> { { "amount", Ui.UiText.Money(cents / 100f) } } : null, 8f, null, null, true, false);
                return;
            }
            Refused(why);
        }

        private static void Refused(ColdRefusal why)
        {
            string key = why == ColdRefusal.Cash ? "reallife_cold_refused_cash" : why == ColdRefusal.Floor ? "reallife_cold_refused_floor" : why == ColdRefusal.Same ? "reallife_cold_refused_same"
                : "reallife_cold_refused_off";
            Notifications.Show(NotificationType.Warning, key, null, 8f, null, null, true, false);
        }

        // ------------------------------------------------------------------------------------------------- the days

        private static void Days(IInteriorLines b, LogisticsDirector d, BuildingRegistration reg)
        {
            b.Headline("reallife_cold_head_days");
            if (!d.DaysOn)
            {
                b.Line((GoingPublic.IsGuest ? "reallife_cold_days_guest" : "reallife_cold_days_off").GetLocalization());
                return;
            }
            b.Line(DaysWords(d, reg));
            string waits = WaitWords(d, reg);
            if (waits != null)
            {
                b.Line(waits, CellTone.Yellow);
            }
            int next = d.NextDelivery(reg);
            if (next >= 0)
            {
                b.Line(Ui.UiText.Fill("reallife_cold_days_next", "day", CalendarText.Weekday(next), "date", Ui.UiText.Whole(next)));
            }
            int chosen = d.DaysAt(reg);
            for (int i = 0; i < DeliveryDayRules.Presets.Length; i++)
            {
                int mask = DeliveryDayRules.Presets[i];
                if (mask != chosen)   // the four other choices, each a press
                {
                    b.Button(InfoBox.Additional, DayKey(i), () => Press(() => SetDays(d, reg, mask)));
                }
            }
            b.Note("reallife_cold_days_note".GetLocalization());
        }

        private static string DayKey(int preset) => "reallife_cold_days_p" + preset.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The place's repeating orders and the days they come on now, in a line.</summary>
        public static string DaysWords(LogisticsDirector d, BuildingRegistration reg)
        {
            int orders = d.OrdersAt(reg);
            return Ui.UiText.Fill(orders > 0 ? "reallife_cold_days_orders" : "reallife_cold_days_no_orders", "count", Ui.UiText.Whole(orders), "days", Words(d.DaysNow(reg)));
        }

        /// <summary>The days chosen that still wait for their Monday, in a line; null when the days chosen are the days in force.</summary>
        public static string WaitWords(LogisticsDirector d, BuildingRegistration reg)
        {
            int from = d.DaysFrom(reg);
            return from > 0 ? Ui.UiText.Fill("reallife_cold_days_from", "date", Ui.UiText.Whole(from), "days", Words(d.DaysAt(reg))) : null;
        }

        /// <summary>A choice of days put on the place's orders, and the notice of it.</summary>
        public static void SetDays(LogisticsDirector d, BuildingRegistration reg, int mask)
        {
            ColdRefusal why = d.SetDays(reg, mask);
            if (why != ColdRefusal.None)
            {
                Refused(why);
                return;
            }
            int from = d.DaysFrom(reg);
            var data = new Dictionary<string, string> { { "name", LogisticsGame.NameOf(reg) }, { "days", Words(mask) } };
            if (from > 0)
            {
                data["date"] = Ui.UiText.Whole(from);
            }
            Notifications.Show(NotificationType.Info, from > 0 ? "reallife_cold_days_set" : "reallife_cold_days_kept", data, 8f, null, null, true, false);
        }

        /// <summary>The days of a mask in words: the names of the days, or every day.</summary>
        public static string Words(int mask)
        {
            mask = DeliveryDayRules.Clean(mask);
            int preset = DeliveryDayRules.PresetOf(mask);
            if (preset >= 0)
            {
                return DayKey(preset).GetLocalization();
            }
            var t = new StringBuilder(48);
            for (int i = 0; i < 7; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    t.Append(t.Length > 0 ? ", " : string.Empty).Append(CalendarText.Weekday(i + 1));
                }
            }
            return t.ToString();
        }

        // A press: done, and the page written afresh where it shows.
        public static void Press(Action act)
        {
            act();
            Changed?.Invoke();
        }
    }
}
