using System;
using System.Collections.Generic;
using BAModAPI;
using Helpers;
using RealLifeOverhaul.GameUi;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Cash on you, the machines' half of the director: once a second, with the option on, the cash machines at the banks' doors are read from the city, put up as the
    /// player comes near, and the game's own panel over the one the player stands at offers it on the interact key. Off, they are taken down and the panel put away.
    /// COST: the once-a-second look of <see cref="PocketDirector"/>: a hundred and fifty null checks until the city's list has been read, then a distance to each bank and at most one
    /// ask; the panel is written when what it says changes. Nothing per frame.
    /// </summary>
    public sealed partial class PocketDirector
    {
        private const float MarkSeconds = 240f;     // real seconds a mark on the nearest machine stays
        private const float MarkArrived = 6f;       // metres from the mark: the player is there and the mark goes

        private static bool _machinesOk = true;

        private JobProps _atmProps;
        private AtmPoints _atms;
        private readonly WorldPanel _atmPanel = new WorldPanel { Name = "cash machine" };
        private Action _onUse;
        private GuideMark _mark;
        private float _markUntil;
        private Vector3 _markAt;
        private int _panelBank = -1;      // the bank whose machine the panel is for, -1 when it is down
        private long _panelPocket = -1L;
        private int _keyFrame = -1;
        private bool _panelUp;

        /// <summary>The city has banks to put a machine at (or the list is still being read) and the machines did not fail. False leaves the layer off: nobody could take cash out.</summary>
        public static bool MachinesOk => _machinesOk;

        /// <summary>True while a machine's panel has the game's interact key, and in the frame it was pressed: the mod's own E and F stand aside.</summary>
        public static bool TakesInteractKey => Instance != null && (Instance._panelUp || Instance._keyFrame == Time.frameCount);

        /// <summary>The machines the city has, for the checks and the Guide: banks found, machines standing.</summary>
        public int MachinesStanding => _atms != null ? _atms.Count : 0;

        public int BanksFound => _atms != null ? _atms.Banks : 0;

        // Once a second with the option on, whatever the layer's own state.
        private void Machines()
        {
            if (_atms == null)
            {
                _atmProps = new JobProps(transform);
                _atms = new AtmPoints(_atmProps, Logger);
                _onUse = Use;
                _mark = new GuideMark("the nearest cash machine").Keep(this).While(MarkWanted);
                PanelPlaces.Set("cash machine", MachinesNear);   // somebody waiting for the player is stood clear of them
            }
            PlayerController player = PlayerHelper.PlayerController;
            bool onFoot = player != null && !PlayerHelper.IsUsingVehicle && !BuildingManager.IsInsideBuilding && TrafficTools.Street;
            if (!onFoot)
            {
                _atms.Away();
                HidePanel();
                if (!Transit())
                {
                    _atms.Survey();   // where the machines belong is settled from the city's list whatever the player is doing
                }
            }
            else
            {
                _atms.Tick(player.transform.position);
            }
            bool usable = _atms.Usable;
            if (usable != _machinesOk)
            {
                _machinesOk = usable;
                Logger?.Info(usable ? "Cash on you: cash machines are available again." : "Cash on you: no cash machine can stand in this city, so the layer is off.");
            }
            if (onFoot && Pocket.Active && _atms.InReach && !UiOpen())
            {
                ShowPanel();
            }
            else
            {
                HidePanel();
            }
            TickMark(player);
        }

        // Everything of the machines given back: taken down, the panel and the mark put away, the layer's gate open again for the next look.
        private void MachinesStop()
        {
            HidePanel();
            HideMark();
            if (_atms != null)
            {
                _atms.Dispose();
            }
            _machinesOk = true;
        }

        private void MachinesGone()
        {
            MachinesStop();
            if (_atmProps != null)
            {
                _atmProps.Dispose();
                _atmProps = null;
            }
            _atms = null;
        }

        private static bool Transit()
        {
            var premises = InstanceBehavior<BuildingManager>.Instance;
            return premises != null && (premises.enteringBuilding || premises.exitingBuilding);
        }

        // A screen of the game's has the keys: its menus, and the face-to-face dialogue a machine opens.
        private static bool UiOpen()
        {
            if (ThirdPersonCamera.IsUiOpen())
            {
                return true;
            }
            var uis = InstanceBehavior<UI.UIs>.Instance;
            return uis != null && uis.playerHUD != null && uis.playerHUD.dialogUI != null && uis.playerHUD.dialogUI.isPanelOpen;
        }

        // The machines standing near a point, with the reach of the panel from where a user stands (Core/GameUi/PanelPlaces).
        private int MachinesNear(Vector3 around, float within, float[] x, float[] z, float[] reach, int count)
        {
            for (int i = 0; _atms != null && i < _atms.Banks; i++)
            {
                if (_atms.Placed(i))
                {
                    count = PanelPlaces.Add(around, within, _atms.Front(i), AtmCatalogue.Reach, x, z, reach, count);
                }
            }
            return count;
        }

        // ------------------------------------------------------------------------------------------------- the panel

        private void ShowPanel()
        {
            int bank = _atms.Near;
            if (bank < 0)
            {
                HidePanel();
                return;
            }
            long pocket = Pocket.Carried;
            if (bank != _panelBank || pocket != _panelPocket)
            {
                _panelBank = bank;
                _panelPocket = pocket;
                _atmPanel.Lines(FinanceText.T("reallife_atm_name"), _atms.Place(bank), FinanceText.T("reallife_atm_panel_pocket", "pocket", FinanceText.Money(pocket)), WorldPanel.Green());
                _atmPanel.Buttons("reallife_atm_use", _onUse, true, null, null, false);
                _atmPanel.For(_atms.At(bank));
                _atmPanel.Position = _atms.At(bank) + Vector3.up * AtmCatalogue.PanelUp;
                if (Verbose)
                {
                    Logger?.Info("Pocket check (machine panel): at the machine outside " + _atms.Place(bank) + ": the game's own panel offers it on the game's interact key: PASS");
                }
            }
            _panelUp = _atmPanel.Show();
        }

        private void HidePanel()
        {
            if (_panelBank != -1 || _panelUp)
            {
                _panelBank = -1;
                _panelPocket = -1L;
                _panelUp = false;
                _atmPanel.Hide();
            }
        }

        // The button of the panel: run by the game on its interact key or on a click.
        private void Use()
        {
            _keyFrame = Time.frameCount;   // the key that pressed the button does nothing else this frame
            int bank = _panelBank;
            HidePanel();
            try
            {
                if (_atms == null || bank < 0 || bank >= _atms.Banks || !Pocket.Active)
                {
                    return;
                }
                AtmDialog.Open(_atms.Place(bank), _atms.Foreign(bank));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        // ------------------------------------------------------------------------------------------------- the nearest machine

        private bool MarkWanted() => Time.time < _markUntil && Pocket.Active;

        private static Vector3 PlayerAt()
        {
            PlayerController player = PlayerHelper.PlayerController;
            return player != null ? player.transform.position : Vector3.zero;
        }

        /// <summary>The nearest bank's name (where its machine stands, or will when the player comes near), or null when the city has none or the list is not read yet.</summary>
        public string NearestBankName()
        {
            _atms?.Complete();   // a press, once: the list is read to its end before it is said that there is no bank
            if (_atms == null || !_atms.Searched || _atms.Banks == 0)
            {
                return null;
            }
            int bank = _atms.NearestBank(PlayerAt());
            return bank >= 0 ? _atms.Place(bank) : null;
        }

        /// <summary>The cash machine nearest a point within <paramref name="max"/> metres that stands now, for the city's passers-by (Wiring/Wiring.PocketLinks).</summary>
        public bool NearestFront(Vector3 from, float max, out Vector3 front, out Vector3 outward)
        {
            front = default;
            outward = default;
            return _atms != null && _atms.Searched && Pocket.Active && _atms.NearestFront(from, max, out front, out outward);
        }

        /// <summary>Marks the nearest cash machine on the game's destination guider and says whose it is. False, with a notice, when there is none to mark.</summary>
        public bool ShowNearest()
        {
            if (!Pocket.Active || _atms == null || _atms.Failed)
            {
                Notifications.Show(NotificationType.Warning, "reallife_pocket_find_none", null, 8f);
                return false;
            }
            _atms.Complete();   // a press, once: the list is read to its end before it is said that there is none
            int bank = _atms.Searched && _atms.Banks > 0 ? _atms.NearestBank(PlayerAt()) : -1;
            if (bank < 0)
            {
                Notifications.Show(NotificationType.Warning, "reallife_pocket_find_none", null, 8f);
                return false;
            }
            _markAt = _atms.Placed(bank) ? _atms.Front(bank) : _atms.At(bank);
            _markUntil = Time.time + MarkSeconds;
            _mark.Until = _markUntil;
            bool shown = _mark.Show(_markAt, FinanceText.T("reallife_atm_mark", "bank", _atms.Place(bank)));
            var data = new Dictionary<string, string>(1) { { "bank", _atms.Place(bank) } };
            Notifications.Show(NotificationType.Info, shown ? "reallife_pocket_find_marked" : "reallife_pocket_find_there", data, 10f);
            Say("Pocket check (nearest machine): outside " + _atms.Place(bank) + ", " + (_atms.Placed(bank) ? "its machine stands there" : "its machine is put up when you come near")
                + ", mark " + (shown ? "up" : "not taken by the game's guider") + ": PASS");
            return true;
        }

        private void TickMark(PlayerController player)
        {
            if (_markUntil <= 0f)
            {
                return;
            }
            if (Time.time >= _markUntil || (player != null && CitySpots.Flat(player.transform.position - _markAt) < MarkArrived * MarkArrived))
            {
                HideMark();
            }
        }

        private void HideMark()
        {
            if (_markUntil > 0f)
            {
                _markUntil = 0f;
                _mark?.Hide();
            }
        }
    }
}
