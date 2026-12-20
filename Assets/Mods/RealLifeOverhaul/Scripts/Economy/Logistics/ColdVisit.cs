using System;
using System.Collections.Generic;
using BAModAPI;
using Buildings;
using Helpers;
using PlayerActivity;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.GameUi;
using Streets;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The cold store by hand at the place: the game's panel over the door of a warehouse or factory of the player's while they stand at it on foot, and from it the
    /// game's list window with the same presses as BizMan's Cold store page (the room's size and temperature, its service, the delivery days, the planner's three fixes).
    /// Told once a second by the director while cold rooms or delivery days run: a walk over the doors found, which are read again each game hour, and no more.
    /// Nothing at all otherwise, and nothing a frame.
    /// </summary>
    internal sealed class ColdVisit
    {
        private const float Reach = 3.5f;   // m from the spot in front of the door
        private const int RowBack = -1, RowBigger = 1, RowSmaller = 2, RowTemp = 3, RowService = 4, RowRemove = 5, RowDays = 6, RowSend = 7, RowOrder = 8, RowRoom = 9;
        private const int RowDay = 20;   // and the five choices of days from here on

        private readonly DoorPanel _door;
        private readonly Action _onPress;
        private readonly DeskList _window = new DeskList("RealLife Cold store", 1000f, 124f);
        private readonly object _owner = new object();
        private readonly Action<int> _onPick;
        private readonly Action _onClosed;
        private readonly Dictionary<string, Vector3> _fronts = new Dictionary<string, Vector3>(StringComparer.Ordinal);   // the doors found this session, by place
        private readonly List<BuildingRegistration> _doorOf = new List<BuildingRegistration>(8);                          // the stores with a door found, and
        private readonly List<Vector3> _doorAt = new List<Vector3>(8);                                                    // the spot in front of each
        private int _doorsHour = -1;        // the game hour the doors were read in
        private readonly Func<string> _what;
        private BuildingRegistration _at;   // the store the panel stands at, and whose list is open
        private string _name, _state, _fault = string.Empty;   // the panel's words for it, and
        private int _wordsAt = -1;                              // the director's count of changes they were written at
        private bool _days;                 // the list shows the choices of delivery days

        public ColdVisit(IModLogger logger)
        {
            _door = new DoorPanel(logger, "Cold store check (door panel)");
            _onPress = _door.Press(Pressed);
            _onPick = Picked;
            _onClosed = Closed;
            _what = () => "the cold store at " + _name;
        }

        /// <summary>True in the frame its button ran, and no longer: the interact key stays the door's own (the player goes in here every day).</summary>
        public bool TookKey => _door.TookKey;

        /// <summary>Once a second: the panel at the door of the store the player stands at, or none.</summary>
        public void Second(LogisticsDirector d)
        {
            if (!d.ColdOn && !d.DaysOn)
            {
                Close("cold rooms and delivery days are off");
                return;
            }
            PlayerController player = PlayerHelper.PlayerController;
            if (player == null || BuildingManager.IsInsideBuilding || PlayerHelper.IsUsingVehicle || ThirdPersonCamera.IsUiOpen() || PlayerActivityUI.IsPanelOpen
                || JobDirector.TakesInteractKey || CareersDirector.TakesInteractKey)
            {
                _door.Hide(player == null ? "no player" : "something else is open");
                return;
            }
            Vector3 here = player.transform.position;
            int hour = LogisticsGame.Now / 60;
            if (hour != _doorsHour)
            {
                _doorsHour = hour;
                Doors(d.StoresNow());
            }
            for (int i = 0; i < _doorAt.Count; i++)
            {
                Vector3 offset = _doorAt[i] - here;
                if (offset.y > -2f && offset.y < 2f && offset.x * offset.x + offset.z * offset.z < Reach * Reach)
                {
                    Show(d, _doorOf[i], _doorAt[i], here);
                    return;
                }
            }
            _door.Hide("the player left the door");
        }

        // The player's warehouses and factories with the spot in front of each one's door, read once a game hour: a door found is kept for the session, one not found
        // yet (its part of the city not there) is asked for again the next hour.
        private void Doors(List<BuildingRegistration> stores)
        {
            _doorOf.Clear();
            _doorAt.Clear();
            for (int i = 0; i < stores.Count; i++)
            {
                BuildingRegistration reg = stores[i];
                if (reg != null && reg.Address != null && Front(reg, out Vector3 front))
                {
                    _doorOf.Add(reg);
                    _doorAt.Add(front);
                }
            }
        }

        private bool Front(BuildingRegistration reg, out Vector3 front)
        {
            string key = LogisticsGame.Key(reg.Address);
            if (_fronts.TryGetValue(key, out front))
            {
                return true;
            }
            CityManager city = InstanceBehavior<CityManager>.Instance;
            CityBuildingController building = null;
            try
            {
                building = city != null ? city.FindCityBuildingController(reg.Address) : null;
            }
            catch (Exception)
            {
                return false;   // the city is going: no door to show
            }
            if (building != null && JobSpots.Front(building, out front))
            {
                _fronts[key] = front;
                return true;
            }
            return false;
        }

        private void Show(LogisticsDirector d, BuildingRegistration reg, Vector3 front, Vector3 here)
        {
            if (!ReferenceEquals(reg, _at) || d.ColdChanges != _wordsAt)   // the panel's words only when the place or its room changed, not each second
            {
                _at = reg;
                _wordsAt = d.ColdChanges;
                ColdRoom r = d.RoomAt(reg);
                int pieces = d.RoomPieces(reg, out bool working, out bool cut);
                _name = LogisticsGame.NameOf(reg);
                _state = r == null ? Ui.UiText.T("reallife_cold_door_none") : Ui.UiText.Fill("reallife_cold_door_room", "kind", ColdPage.Kind(r.Frozen), "pieces", Ui.UiText.Whole(pieces));
                _fault = !working ? Ui.UiText.T(cut ? "reallife_cold_door_cut" : "reallife_cold_door_failed") : string.Empty;
            }
            WorldPanel panel = _door.Panel;
            panel.Lines(_name, _state, _fault, _fault.Length == 0 ? WorldPanel.White() : WorldPanel.Red());
            panel.Button(1, "reallife_cold_door_button", _onPress, true, true);   // the second key: the interact key goes in, as at every door
            _door.Show(front, here, 1.4f, _what);
        }

        /// <summary>The panel and the window let go (the feature stands down, the city unloads).</summary>
        public void Close(string why)
        {
            _door.Hide(why);
            _window.Close();
            _at = null;
            _wordsAt = -1;
        }

        /// <summary>The city unloads: the window goes with it, the doors found are forgotten.</summary>
        public void End(Action<Exception> onError)
        {
            Close("the city is unloading");
            _window.Destroy(onError);
            _fronts.Clear();
            _doorOf.Clear();
            _doorAt.Clear();
            _doorsHour = -1;
        }

        // ------------------------------------------------------------------------------------------------- the list

        private void Pressed()
        {
            _door.Hide("the list was opened");
            _days = false;
            Fill();
        }

        private void Fill()
        {
            LogisticsDirector d = LogisticsDirector.Instance;
            BuildingRegistration reg = _at;
            if (d == null || reg == null || reg.Address == null)
            {
                _window.Close();
                return;
            }
            TravelList list = _window.Take(_owner);
            if (list == null)
            {
                UiClone.Fallback("the game's list window cannot be made, so the cold store is not listed at the door");
                return;
            }
            if (_days && d.DaysOn)
            {
                FillDays(list, d, reg);
                return;
            }
            _days = false;
            int floor = LogisticsGame.Floor(reg);
            ColdRoom r = d.RoomAt(reg);
            list.Begin(Ui.UiText.T("reallife_cold_tab"), LogisticsGame.NameOf(reg));
            string info = Info(d, reg, r, floor);
            list.AddNote(Ui.UiText.T("reallife_cold_head_room"), info, list.HeightFor((int)(info.Length * 1.3f), false));
            if (d.CanHaveRoom(reg))
            {
                int next = ColdRoomRules.NextSize(floor, r != null ? r.Size : 0);
                bool frozen = r != null && r.Frozen;
                list.Add(RowBigger, Ui.UiText.T(r == null ? "reallife_cold_btn_fit" : "reallife_cold_btn_bigger"), next > 0 ? ColdPage.NextWords(d, reg, floor, next, frozen) : null,
                    "common_select", next > 0);
                if (r != null)
                {
                    int smaller = ColdRoomRules.PreviousSize(floor, r.Size);
                    list.Add(RowSmaller, Ui.UiText.T("reallife_cold_btn_smaller"), null, "common_select", smaller > 0);
                    list.Add(RowTemp, Ui.UiText.T(r.Frozen ? "reallife_cold_btn_chilled" : "reallife_cold_btn_frozen"), null, "common_select", true);
                    list.Add(RowService, Ui.UiText.T("reallife_cold_btn_service"), Ui.UiText.Money(d.ServiceCost(reg) / 100f), "common_select", true);
                    list.Add(RowRemove, Ui.UiText.T("reallife_cold_btn_remove"), null, "common_select", true);
                }
            }
            if (d.DaysOn)
            {
                string waits = ColdPage.WaitWords(d, reg), days = ColdPage.DaysWords(d, reg) + (waits != null ? " " + waits : string.Empty);
                list.Add(RowDays, Ui.UiText.T("reallife_cold_btn_days"), days, "common_select", true, list.HeightFor((int)(days.Length * 1.3f), true));
            }
            if (d.SpoilOn)
            {
                int doomed = d.DoomedAt(reg);
                list.Add(RowSend, Ui.UiText.T("reallife_cold_btn_send"), doomed > 0 ? Ui.UiText.Fill("reallife_cold_plan_total", "count", Ui.UiText.Whole(doomed))
                    : Ui.UiText.T("reallife_cold_plan_clear"), "common_select", doomed > 0);
                list.Add(RowOrder, Ui.UiText.T("reallife_cold_btn_order"), null, "common_select", doomed > 0);
                bool more = d.CanHaveRoom(reg) && d.MoreRoom(reg, out _, out _);
                list.Add(RowRoom, Ui.UiText.T("reallife_cold_btn_room"), null, "common_select", doomed > 0 && more);
            }
            list.ScrollToTop();
            list.Open(_onPick, _onClosed);
        }

        // The choices of delivery days, the one chosen greyed, and what a choice does.
        private void FillDays(TravelList list, LogisticsDirector d, BuildingRegistration reg)
        {
            list.Begin(Ui.UiText.T("reallife_cold_head_days"), LogisticsGame.NameOf(reg));
            list.Add(RowBack, Ui.UiText.T("common_back"), null, "common_back", true);
            int chosen = d.DaysAt(reg);
            for (int i = 0; i < DeliveryDayRules.Presets.Length; i++)
            {
                list.Add(RowDay + i, ColdPage.Words(DeliveryDayRules.Presets[i]), null, "common_select", DeliveryDayRules.Presets[i] != chosen);
            }
            string note = Ui.UiText.T("reallife_cold_days_note");
            list.AddNote(ColdPage.DaysWords(d, reg), note, list.HeightFor((int)(note.Length * 1.3f), false));
            list.ScrollToTop();
            list.Open(_onPick, _onClosed);
        }

        private static string Info(LogisticsDirector d, BuildingRegistration reg, ColdRoom r, int floor)
        {
            if (!d.ColdOn)
            {
                return Ui.UiText.T("reallife_cold_room_off");
            }
            if (r == null)
            {
                return Ui.UiText.Fill("reallife_cold_room_none", "sqm", Ui.UiText.Whole(floor));
            }
            int pieces = d.RoomPieces(reg, out bool working, out bool cut);
            string state = Ui.UiText.Fill("reallife_cold_room_state", "kind", ColdPage.Kind(r.Frozen), "sqm", Ui.UiText.Whole(ColdRoomRules.Sqm(floor, r.Size)), "pieces", Ui.UiText.Whole(pieces),
                "amount", Ui.UiText.Money(d.RoomDayCents(reg) / 100f));
            return working ? state : state + " " + Ui.UiText.T(cut ? "reallife_cold_room_cut" : "reallife_cold_door_failed");
        }

        private void Picked(int id)
        {
            LogisticsDirector d = LogisticsDirector.Instance;
            BuildingRegistration reg = _at;
            if (d == null || reg == null)
            {
                _window.Close();
                return;
            }
            if (_days)
            {
                _days = false;   // a choice, or back: the first list again
                if (id >= RowDay && id < RowDay + DeliveryDayRules.Presets.Length)
                {
                    ColdPage.Press(() => ColdPage.SetDays(d, reg, DeliveryDayRules.Presets[id - RowDay]));
                }
                Fill();
                return;
            }
            ColdRoom r = d.RoomAt(reg);
            int floor = LogisticsGame.Floor(reg);
            switch (id)
            {
                case RowBigger:
                    _window.Close();
                    ColdPage.AskRoom(d, reg, ColdRoomRules.NextSize(floor, r != null ? r.Size : 0), r != null && r.Frozen);
                    return;
                case RowSmaller when r != null:
                    _window.Close();
                    ColdPage.AskRoom(d, reg, ColdRoomRules.PreviousSize(floor, r.Size), r.Frozen);
                    return;
                case RowTemp when r != null:
                    _window.Close();
                    ColdPage.AskRoom(d, reg, r.Size, !r.Frozen);
                    return;
                case RowRemove when r != null:
                    _window.Close();
                    ColdPage.AskRoom(d, reg, 0, false);
                    return;
                case RowService:
                    _window.Close();
                    ColdPage.AskService(d, reg);
                    return;
                case RowRoom when d.MoreRoom(reg, out int size, out bool frozen):
                    _window.Close();
                    ColdPage.AskRoom(d, reg, size, frozen);
                    return;
                case RowDays:
                    _days = true;
                    break;
                case RowSend:
                    ColdPage.Press(() => ColdPage.Send(d, reg));
                    break;
                case RowOrder:
                    ColdPage.Press(() => ColdPage.Order(d, reg));
                    break;
                case RowBack:
                    _window.Close();
                    return;
            }
            Fill();
        }

        private void Closed()
        {
            _window.Home();
        }
    }
}
