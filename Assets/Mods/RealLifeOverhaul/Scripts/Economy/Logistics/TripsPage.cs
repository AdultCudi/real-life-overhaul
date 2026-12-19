using System;
using System.Collections.Generic;
using Buildings.Office.Headquarters;
using Extensions;
using Helpers;
using RealLifeOverhaul.GameUi;
using UI;
using UI.Notification;
using UI.Smartphone.Apps.BizMan.LogisticsManagers;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The route's departures on the game's own Logistics Managers page, the old interface's: a Departures button beside Show warehouse (a copy of it,
    /// put between it and Add new destination) that opens the game's list window with the route's first run, runs a day and hours between runs, each
    /// chosen from a list of its own, and Send now. It stands only while the routes run as delivery trips (Living population and Delivery trips) and the
    /// route is the player's own to run so; the kit's route page (Ui/BizMan/Ops/BizManScreen.Trips.cs) has the same settings and both read and write
    /// the director's own (LogisticsDirector.Times, SetTimes, SendNowOnce). The button is made once BizMan's page is there and looked at once a second
    /// from the director; nothing runs a frame. It is put in place, and put again where the page's buttons moved, only while the page is on screen
    /// (the game's page lays its buttons out when it opens, so a place worked out earlier can lie across Add new destination). The list window stands on
    /// the phone's full menu while that is open, since the HUD it is made on is hidden then, and closes with the menu, with the page, or when another
    /// route is picked. A page the game does not build as expected is left as it is, with one line in Player.log.
    /// </summary>
    internal static class TripsPage
    {
        private const string ButtonName = "RealLifeDepartures";
        private const string Select = "common_select";   // the game's own word on a list's button
        private const float Gap = 16f;                   // the game's units between this button and the two beside it, where it stands between them
        private const float Least = 180f;                // and the width it must keep to read, or it stands under Show warehouse instead

        private const int PageMenu = 0, PageFirst = 1, PageRuns = 2, PageGap = 3, PageDays = 4;
        private const int RowFirst = 1, RowRuns = 2, RowGap = 3, RowSend = 4, RowDays = 5, RowBack = -1;

        private static readonly DeskList Window = new DeskList("RealLife Departures", 1000f, 124f);
        private static readonly object Owner = new object();
        private static readonly Action<int> OnPick = Picked;
        private static readonly Action OnClosed = Closed;

        private static LogisticsManagerPlanUI _ui;
        private static GameObject _button;
        private static RectTransform _show, _add;   // the game's Show warehouse and Add new destination, which the button stands between
        private static readonly Vector3[] Corners = new Vector3[4];
        private static Vector4 _placed;             // the two buttons' edges (show left, show right, add left, add right) the button was last placed against
        private static bool _failed;
        private static string _route;     // the route whose list is open
        private static int _page;
        private static Action<bool> _menuToggled;
        private static bool _heard;       // the menu's opening and closing is listened to, only while the window stands on it

        /// <summary>A city loaded: the button may be made again.</summary>
        public static void Begin()
        {
            _failed = false;
            _ui = null;
            _button = null;
            _show = null;
            _add = null;
            _route = null;
        }

        /// <summary>The city is unloading: the window and the button go with it.</summary>
        public static void End()
        {
            Hear(false);
            Window.Destroy(e => LogisticsDirector.Logger?.Error(e));
            _ui = null;
            _button = null;
            _show = null;
            _add = null;
            _route = null;
        }

        /// <summary>Once a second from the director: the button is made once BizMan's logistics page is there, and shows while a route it serves is chosen.</summary>
        public static void Keep(bool wanted)
        {
            if (_failed)
            {
                return;
            }
            try
            {
                if (_button == null)
                {
                    if (!wanted)
                    {
                        return;
                    }
                    Make();
                    if (_button == null)
                    {
                        return;
                    }
                }
                bool show = wanted && Chosen() != null && Placed();
                if (_button.activeSelf != show)
                {
                    _button.SetActive(show);
                }
                if (Window.IsOpen && _route != null && (!show || Chosen().id != _route))
                {
                    Window.Close();   // the page is gone, or it shows another route than the one the window sets
                }
            }
            catch (Exception e)
            {
                _failed = true;
                LogisticsDirector.Logger?.Error(e);
                Remove();
            }
        }

        // The route the game's page shows now, when it runs as trips.
        private static LogisticsManagerPlan Chosen()
        {
            var plan = _ui != null && GameContract.TripUiPlan.Field != null ? GameContract.TripUiPlan.Field.GetValue(_ui) as LogisticsManagerPlan : null;
            return plan != null && LogisticsGame.From(plan) != null ? plan : null;
        }

        private static void Make()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManBusiness business = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.business : null;
            LogisticsManagerPlanUI ui = business != null && business.logisticsLogisticsManagersPlanList != null ? business.logisticsLogisticsManagersPlanList.logisticsManagerPlanUI : null;
            if (ui == null)
            {
                return;   // BizMan is not built yet
            }
            var show = GameContract.TripUiShow.Field != null ? GameContract.TripUiShow.Field.GetValue(ui) as Button : null;
            var add = GameContract.TripUiAdd.Field != null ? GameContract.TripUiAdd.Field.GetValue(ui) as Button : null;
            var label = GameContract.TripUiShowLabel.Field != null ? GameContract.TripUiShowLabel.Field.GetValue(ui) as Component : null;
            if (show == null || add == null || label == null || GameContract.TripUiPlan.Field == null || !(show.transform is RectTransform) || show.transform.parent == null
                || !label.transform.IsChildOf(show.transform))
            {
                UiClone.Fallback("the game's Logistics Managers page is not built as expected, so the route's departures are not put on it");
                _failed = true;
                return;
            }
            GameObject copy = UnityEngine.Object.Instantiate(show.gameObject, show.transform.parent, false);
            copy.name = ButtonName;
            Transform words = Counterpart(show.transform, label.transform, copy.transform);
            UiClone.Key(words, "reallife_trips_departures");
            UiClone.Rewire(copy.transform, Clicked);
            copy.SetActive(false);
            _ui = ui;
            _button = copy;
            _show = (RectTransform)show.transform;
            _add = add.transform as RectTransform;
            _placed = new Vector4(float.NaN, 0f, 0f, 0f);
            LogisticsDirector.Logger?.Info("Delivery trips: a Departures button is on the game's Logistics Managers page.");
        }

        // The same place in the copy as a part stands in the original.
        private static Transform Counterpart(Transform root, Transform part, Transform copy)
        {
            var path = new Stack<int>(4);
            for (Transform t = part; t != null && t != root; t = t.parent)
            {
                path.Push(t.GetSiblingIndex());
            }
            Transform at = copy;
            while (path.Count > 0 && at != null)
            {
                int i = path.Pop();
                at = i < at.childCount ? at.GetChild(i) : null;
            }
            return at != null ? at : copy;
        }

        // True while the button stands clear of the game's two buttons, put there as the page lays them now: false while the page is not on screen, where
        // its buttons have not been laid out and a place worked out would be a stale one. The place is worked out again only when an edge of either button
        // moved, which a page opening, a tab and a window of another size all do.
        private static bool Placed()
        {
            if (_show == null || _add == null || !_show.gameObject.activeInHierarchy || !_add.gameObject.activeInHierarchy)
            {
                return false;
            }
            _show.GetWorldCorners(Corners);
            float showLeft = Corners[0].x, showRight = Corners[2].x;
            _add.GetWorldCorners(Corners);
            var edges = new Vector4(showLeft, showRight, Corners[0].x, Corners[2].x);
            if (!Moved(edges, _placed))
            {
                return true;
            }
            _placed = edges;
            Place((RectTransform)_button.transform, _show, _add);
            return true;
        }

        private static bool Moved(Vector4 a, Vector4 b) =>
            float.IsNaN(b.x) || Mathf.Abs(a.x - b.x) > 0.01f || Mathf.Abs(a.y - b.y) > 0.01f || Mathf.Abs(a.z - b.z) > 0.01f || Mathf.Abs(a.w - b.w) > 0.01f;

        // Where the game lays its buttons out itself, the copy is one more of them. Where it stands them at the card's two ends (Show warehouse at the left,
        // Add new destination at the right), the copy stands in the middle of the clear gap between their edges, as wide as that gap leaves, and when the gap
        // is too narrow under Show warehouse.
        private static void Place(RectTransform copy, RectTransform show, RectTransform add)
        {
            if (copy.parent.GetComponent<LayoutGroup>() != null || add == null || add.parent != show.parent)
            {
                return;
            }
            float scale = Mathf.Max(0.0001f, show.lossyScale.x);
            if (TripRules.DeparturesFit(_placed.y, _placed.z, scale, Gap, Least, show.rect.width, out float width, out float centre) && copy.anchorMin == copy.anchorMax)
            {
                copy.sizeDelta = new Vector2(width, show.sizeDelta.y);
                copy.position = new Vector3(centre, show.position.y, show.position.z);
                copy.GetWorldCorners(Corners);
                copy.position += new Vector3(centre - (Corners[0].x + Corners[2].x) / 2f, 0f, 0f);   // its pivot may not be its middle
                return;
            }
            copy.sizeDelta = show.sizeDelta;
            copy.position = show.position + new Vector3(0f, -(show.rect.height + Gap) * scale, 0f);
        }

        private static void Remove()
        {
            Window.Close();   // nothing looks at it after this
            if (_button != null)
            {
                UnityEngine.Object.Destroy(_button);
            }
            _button = null;
            _show = null;
            _add = null;
        }

        // ------------------------------------------------------------------------------------------------- the list

        private static void Clicked()
        {
            LogisticsManagerPlan plan = Chosen();
            if (plan == null || LogisticsDirector.Instance == null || !LogisticsDirector.Instance.TripsOn)
            {
                return;
            }
            _route = plan.id;
            Fill(PageMenu);
        }

        // The game's list window written with a page: the route's three settings and Send now, or the choices of one setting.
        private static void Fill(int page)
        {
            LogisticsDirector trips = LogisticsDirector.Instance;
            LogisticsManagerPlan plan = LogisticsGame.Plan(_route);
            if (trips == null || plan == null || !trips.TripsOn || LogisticsGame.From(plan) == null)
            {
                Window.Close();
                return;
            }
            TravelList list = Window.Take(Owner);
            if (list == null)
            {
                UiClone.Fallback("the game's list window cannot be made, so the route's departures are not listed");
                return;
            }
            _page = page;
            RouteTimes r = trips.Times(plan);
            string title = Ui.UiText.T("reallife_trips_departures");
            if (page == PageMenu)
            {
                int next = trips.NextRun(plan);
                list.Begin(title, LogisticsGame.NameOf(LogisticsGame.From(plan)) + (next >= 0 ? ". " + Ui.UiText.T("reallife_trips_next") + ": " + When(next) : string.Empty));
                list.Add(RowFirst, Ui.UiText.T("reallife_trips_first"), Hour(r.First), Select, true);
                list.Add(RowRuns, Ui.UiText.T("reallife_trips_runs"), Ui.UiText.Whole(r.Runs), Select, true);
                list.Add(RowGap, Ui.UiText.T("reallife_trips_gap"), Hours(r.Gap), Select, r.Runs > 1);
                if (trips.DaysOn)
                {
                    list.Add(RowDays, Ui.UiText.T("reallife_trips_days"), ColdPage.Words(trips.RouteDays(r)), Select, true);
                }
                bool sentToday = !SendNowLimit.Allowed(plan.id, LogisticsGame.Day);
                list.Add(RowSend, Ui.UiText.T("reallife_ui_bizops_send_now"), Ui.UiText.T(sentToday ? "reallife_ui_bizops_sent_today" : "reallife_trips_send_body"),
                    "reallife_ui_bizops_send_now", !sentToday && LogisticsGame.CanSendNow(plan));
                string covers = Ui.UiText.T("reallife_trips_covers");   // what a trip does and does not cover, to read
                list.AddNote(Ui.UiText.T("reallife_trips_covers_head"), covers, list.HeightFor((int)(covers.Length * 1.3f), false));
            }
            else
            {
                list.Begin(Ui.UiText.T(page == PageFirst ? "reallife_trips_first" : page == PageRuns ? "reallife_trips_runs" : page == PageDays ? "reallife_trips_days" : "reallife_trips_gap"), title);
                list.Add(RowBack, Ui.UiText.T("common_back"), null, "common_back", true);
                if (page == PageFirst)
                {
                    for (int h = 0; h < 24; h++)
                    {
                        list.Add(h, Hour(h), null, Select, h != r.First);   // the one it is now is not offered again
                    }
                }
                else if (page == PageDays)
                {
                    for (int i = 0; i < DeliveryDayRules.Presets.Length; i++)
                    {
                        list.Add(i, ColdPage.Words(DeliveryDayRules.Presets[i]), null, Select, DeliveryDayRules.Presets[i] != trips.RouteDays(r));
                    }
                }
                else
                {
                    int[] choices = page == PageRuns ? TripRules.RunChoices : TripRules.GapChoices;
                    for (int i = 0; i < choices.Length; i++)
                    {
                        list.Add(i, page == PageRuns ? Ui.UiText.Whole(choices[i]) : Hours(choices[i]), null, Select, choices[i] != (page == PageRuns ? r.Runs : r.Gap));
                    }
                }
                list.ScrollToTop();
            }
            Stand();
            list.Open(OnPick, OnClosed);
            if (Meta.Dev.Verbose)
            {
                Transform on = list.Window != null ? list.Window.parent : null;
                LogisticsDirector.Logger?.Info("Trips check (the old page's list): page " + page + " of a route's departures is open, " + list.Count + " entries, on "
                    + (on != null ? on.name + (on == list.Home ? " (the HUD)" : " (the full menu)") : "nothing") + ": PASS.");
            }
        }

        private static void Picked(int id)
        {
            LogisticsDirector trips = LogisticsDirector.Instance;
            LogisticsManagerPlan plan = LogisticsGame.Plan(_route);
            if (trips == null || plan == null || !trips.TripsOn || LogisticsGame.From(plan) == null)
            {
                Window.Close();
                return;
            }
            if (id == RowBack)
            {
                Fill(PageMenu);
                return;
            }
            RouteTimes r = trips.Times(plan);
            if (_page == PageMenu)
            {
                if (id == RowSend)
                {
                    string route = _route;
                    Window.Close();
                    Send(route);
                    return;
                }
                Fill(id == RowFirst ? PageFirst : id == RowRuns ? PageRuns : id == RowDays ? PageDays : PageGap);
                return;
            }
            if (_page == PageDays)
            {
                if (id >= 0 && id < DeliveryDayRules.Presets.Length)
                {
                    trips.SetRouteDays(plan, DeliveryDayRules.Presets[id]);
                }
                Fill(PageMenu);
                return;
            }
            int first = r.First, runs = r.Runs, gap = r.Gap;
            if (_page == PageFirst)
            {
                first = id;
            }
            else if (_page == PageRuns && id >= 0 && id < TripRules.RunChoices.Length)
            {
                runs = TripRules.RunChoices[id];
            }
            else if (_page == PageGap && id >= 0 && id < TripRules.GapChoices.Length)
            {
                gap = TripRules.GapChoices[id];
            }
            trips.SetTimes(plan, first, runs, gap);
            LogisticsDirector.Logger?.Info("Delivery trips: a route's departures changed from the game's own page");
            Fill(PageMenu);
        }

        private static void Closed()
        {
            _route = null;
            Hear(false);
            Window.Home();
        }

        // The game's page is in the phone's full menu, which hides the HUD (its canvas group goes to no alpha), and the list window is made on the HUD:
        // opened there it is on screen to nobody and still takes the clicks. So while the menu is open the window stands on the menu's own canvas, in the
        // size it has on the HUD's, and goes back to the HUD when it closes.
        private static void Stand()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            Transform menu = uis != null && uis.fullMenu != null && uis.fullMenu.canvasGroup != null && UI.Smartphone.FullMenu.IsOpen ? uis.fullMenu.canvasGroup.transform : null;
            Window.Stand(menu);
            Hear(menu != null);
        }

        // The menu switches its canvas off when it has faded, and a window left open on it would still count as open and not hear the cancel key: it closes
        // the moment the menu does, not at the next look at the page a second later.
        private static void Hear(bool on)
        {
            if (on == _heard)
            {
                return;
            }
            _heard = on;
            _menuToggled ??= Guard.Wrap<bool>(MenuToggled);
            if (on)
            {
                GlobalEvents.onFullMenuToggle += _menuToggled;
            }
            else
            {
                GlobalEvents.onFullMenuToggle -= _menuToggled;
            }
        }

        private static void MenuToggled(bool open)
        {
            if (!open)
            {
                Window.Close();
            }
        }

        // Send now as trips: the game's question box first, then every free vehicle of the route leaves at once, and the answer is a notice.
        private static void Send(string id)
        {
            GameConfirm.Show("reallife_ui_bizops_send_title", "reallife_trips_send_body", () =>
            {
                int sent = LogisticsDirector.Instance != null ? LogisticsDirector.Instance.SendNowOnce(id) : 0;
                if (sent < 0)
                {
                    return;   // sent while the question stood
                }
                if (sent > 0)
                {
                    Notifications.Show(NotificationType.Info, "reallife_trips_sent", new Dictionary<string, string> { { "count", Ui.UiText.Whole(sent) } }, 8f, null, null, true, false);
                }
                else
                {
                    Notifications.Show(NotificationType.Warning, "reallife_trips_sent_none", null, 8f, null, null, true, false);
                }
            }, null, "reallife_ui_bizops_send_now", null, true, false);
        }

        // ------------------------------------------------------------------------------------------------- words

        private static string Hour(int hour) => hour.GetFormattedTime(0f);

        private static string Hours(int count) => Ui.UiText.Fill("reallife_trips_gap_value", "count", Ui.UiText.Whole(count));

        /// <summary>An absolute game minute as the game writes a time, with the day when it is not today (both interfaces' words for a departure).</summary>
        public static string When(int minute)
        {
            int day = minute >= 0 ? minute / TripRules.DayMinutes : 0, inDay = minute - day * TripRules.DayMinutes;
            string at = (inDay / 60).GetFormattedTime(inDay % 60);
            int today = TimeHelper.CurrentDay;
            return day == today ? at : day == today + 1 ? Ui.UiText.Fill("reallife_trips_tomorrow", "time", at)
                : Ui.UiText.Fill("reallife_trips_on_day", "day", Ui.UiText.Whole(day), "time", at);
        }
    }
}
