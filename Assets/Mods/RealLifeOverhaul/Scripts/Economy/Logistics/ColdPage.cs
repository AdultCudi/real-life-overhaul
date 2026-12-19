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
        public const string GuideTitle = "reallife_meta_title_trips";   // the Guide's page of delivery trips and spoilage, where the cold store is described
        private const int ListMost = 8;                                   // products the planner lists

        private static readonly List<PlanLine> Lines_ = new List<PlanLine>(8);

        /// <summary>Set by the game's tab: written afresh after a press, when its boxes are showing.</summary>
        public static Action Changed;

        /// <summary>A place the page is for: one of the player's own businesses, warehouses or factories (never a home), while spoilage or delivery days run.</summary>
        public static bool Wanted(BuildingRegistration reg)
        {
            LogisticsDirector d = LogisticsDirector.Instance;
            return d != null && d.Running && reg != null && reg.RentedByPlayer && GoingPublic.Mine(reg) && LogisticsGame.IsShop(reg) && (d.SpoilOn || d.DaysOn);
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
            right.Note("reallife_cold_trips_note".GetLocalization());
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
            if (!d.Plan(reg, Lines_))
            {
                b.Line("reallife_cold_plan_none".GetLocalization());
                return;
            }
            int doomed = 0, shown = 0;
            for (int i = 0; i < Lines_.Count; i++)
            {
                doomed += Lines_[i].Doomed;
            }
            for (int i = 0; i < Lines_.Count && shown < ListMost; i++, shown++)
            {
                PlanLine line = Lines_[i];
                string name = line.Item.GetLocalization();
                if (line.UseMilli < 0)
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_plan_unknown", "item", name, "held", Ui.UiText.Whole(line.Held)));
                }
                else if (line.Doomed > 0)
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_plan_doomed", "item", name, "doomed", Ui.UiText.Whole(line.Doomed), "held", Ui.UiText.Whole(line.Held),
                        "days", Ui.UiText.Whole(Math.Max(0, line.FirstDays)), "use", Use(line.UseMilli), "life", Ui.UiText.Whole(line.Life), "safe", Ui.UiText.Whole(line.Safe)), CellTone.Red);
                }
                else
                {
                    b.Line(Ui.UiText.Fill("reallife_cold_plan_ok", "item", name, "held", Ui.UiText.Whole(line.Held), "use", Use(line.UseMilli)), CellTone.Green);
                }
            }
            if (Lines_.Count > shown)
            {
                b.Note(Ui.UiText.Fill("reallife_cold_plan_more", "count", Ui.UiText.Whole(Lines_.Count - shown)));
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

        private static string Use(int milli) => milli < 100 ? (milli / 1000f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : Ui.UiText.Whole((milli + 500) / 1000);

        private static void Send(LogisticsDirector d, BuildingRegistration reg)
        {
            int n = d.FixSend(reg);
            Notifications.Show(n > 0 ? NotificationType.Info : NotificationType.Warning, n > 0 ? "reallife_cold_sent" : "reallife_cold_sent_none", null, 8f, null, null, true, false);
        }

        private static void Order(LogisticsDirector d, BuildingRegistration reg)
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
                b.Line(Ui.UiText.Fill("reallife_cold_room_next", "sqm", Ui.UiText.Whole(ColdRoomRules.Sqm(floor, next)), "pieces", Ui.UiText.Whole(ColdRoomRules.Pieces(floor, next)),
                    "cost", Ui.UiText.Money(d.RoomCost(reg, next, frozen) / 100f), "amount", Ui.UiText.Money(ColdRoomRules.PowerCents(ColdRoomRules.PowerMilli(ColdRoomRules.Sqm(floor, next), frozen),
                        Prices.Level) / 100f)));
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

        public static string Kind(bool frozen) => (frozen ? "reallife_cold_kind_frozen" : "reallife_cold_kind_chilled").GetLocalization();

        /// <summary>The question before a room is fitted, resized or taken out: what it costs, then the press.</summary>
        public static void AskRoom(LogisticsDirector d, BuildingRegistration reg, int size, bool frozen)
        {
            long cents = d.RoomCost(reg, size, frozen);
            int floor = LogisticsGame.Floor(reg);
            string body = size == 0 ? "reallife_cold_q_remove_body".GetLocalization()
                : Ui.UiText.Fill("reallife_cold_q_fit_body", "kind", Kind(frozen), "sqm", Ui.UiText.Whole(ColdRoomRules.Sqm(floor, size)), "pieces", Ui.UiText.Whole(ColdRoomRules.Pieces(floor, size)),
                    "cost", Ui.UiText.Money(cents / 100f), "amount", Ui.UiText.Money(ColdRoomRules.PowerCents(ColdRoomRules.PowerMilli(ColdRoomRules.Sqm(floor, size), frozen), Prices.Level) / 100f));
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
                Notifications.Show(NotificationType.Info, "reallife_cold_done", new Dictionary<string, string> { { "amount", Ui.UiText.Money(cents / 100f) } }, 8f, null, null, true, false);
                return;
            }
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
                b.Line("reallife_cold_days_off".GetLocalization());
                return;
            }
            int orders = d.OrdersAt(reg), mask = d.DaysAt(reg), next = d.NextDelivery(reg);
            b.Line(Ui.UiText.Fill(orders > 0 ? "reallife_cold_days_orders" : "reallife_cold_days_no_orders", "count", Ui.UiText.Whole(orders), "days", Words(mask)));
            if (next >= 0)
            {
                b.Line(Ui.UiText.Fill("reallife_cold_days_next", "day", CalendarText.Weekday(next), "date", Ui.UiText.Whole(next)));
            }
            b.Button(InfoBox.Additional, "reallife_cold_btn_days", () => Press(() => Told(d.SetDays(reg, DeliveryDayRules.NextPreset(mask)), 0)));
            b.Note("reallife_cold_days_note".GetLocalization());
        }

        /// <summary>The days of a mask in words: the names of the days, or every day.</summary>
        public static string Words(int mask)
        {
            mask = DeliveryDayRules.Clean(mask);
            if (mask == DeliveryDayRules.Every)
            {
                return "reallife_cold_days_every".GetLocalization();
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
