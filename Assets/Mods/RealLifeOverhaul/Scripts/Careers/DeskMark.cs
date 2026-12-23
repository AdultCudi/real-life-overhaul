using System;
using BAModAPI;
using Player.HUD.ItemWarningIcons;
using UnityEngine;

namespace RealLifeOverhaul.Careers
{
    /// <summary>
    /// The game's own floating icon over the player's desk, seen across the whole floor: green while the working day can be
    /// started there, plain otherwise. The icon is lent by the game's pool (<see cref="CampusMarks.Take"/>) and kept over the
    /// desk here, as a fitted desk is no item of the game's. The cost: while it is up, one place worked out a frame.
    /// </summary>
    internal sealed class DeskMark : MonoBehaviour
    {
        private const float Above = 0.45f;   // metres over the top of the desk

        private static readonly FeatureGuard FrameGuard = Guard.For("careers_study", "DeskMark", typeof(DeskMark));   // its LateUpdate's guard (Core/Guard)

        private CampusMarks _icons;
        private ItemWarningIcon _icon;
        private EntityController _desk;
        private Vector3 _at;

        public static DeskMark Make(Transform parent, IModLogger logger)
        {
            var made = new GameObject("RealLife Desk Mark");
            made.transform.SetParent(parent, false);
            var mark = made.AddComponent<DeskMark>();
            mark._icons = new CampusMarks(logger, 0);
            mark.enabled = false;
            return mark;
        }

        /// <summary>The icon over a desk, green if the day can be started; the same again costs two comparisons.</summary>
        public void Show(EntityController desk, bool now)
        {
            WarningIconType type = CampusMarks.IconOf(now ? RoomMark.Soon : RoomMark.Enrolled);
            if (FrameGuard.Off || (_icon != null && ReferenceEquals(_desk, desk) && _icon.currentIconType == type))
            {
                return;
            }
            Hide();
            _icon = _icons.Take(type);
            if (_icon == null)
            {
                return;
            }
            _desk = desk;
            _at = Top(desk);
            enabled = true;
            Place();
        }

        public void Hide()
        {
            enabled = false;
            _desk = null;
            if (_icon != null)
            {
                _icon.rectTransform.localScale = Vector3.one;
                _icons.Give(_icon);
            }
            _icon = null;
        }

        // Over the middle of what is drawn of the desk.
        private static Vector3 Top(EntityController desk)
        {
            Renderer[] drawn = desk.Renderers;
            Vector3 at = desk.transform.position;
            float top = at.y + 1f;
            for (int i = 0; drawn != null && i < drawn.Length; i++)
            {
                if (drawn[i] != null)
                {
                    top = Mathf.Max(top, drawn[i].bounds.max.y);
                }
            }
            return new Vector3(at.x, top + Above, at.z);
        }

        private static readonly int HotLateUpdate = HotSpots.Slot("Careers: DeskMark.LateUpdate");

        private void LateUpdate()
        {
            using var hotSpot = HotSpots.Time(HotLateUpdate);
            if (FrameGuard.Off)
            {
                Hide();
                return;
            }
            try
            {
                if (_icon == null || _desk == null || !BuildingManager.IsInsideBuilding)
                {
                    Hide();   // the building went with the desk
                    return;
                }
                Place();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
            }
        }

        // Where the desk is on the screen, as the game places its own; no size while it is behind the camera.
        private void Place()
        {
            Camera view = GameManager.GetMainCamera();
            if (view == null)
            {
                return;
            }
            Vector3 on = view.WorldToScreenPoint(_at);
            _icon.rectTransform.localScale = on.z > 0f ? Vector3.one : Vector3.zero;
            _icon.rectTransform.position = on;
        }

        private void OnDestroy()
        {
            Hide();
        }
    }
}
