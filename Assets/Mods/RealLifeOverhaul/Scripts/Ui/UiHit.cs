using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The pointer on a kit screen: entering and leaving a target's face and the wheel over a scroll
    /// region (over a gap in it, or over a target's face standing in it), each told to the view, which tells its host
    /// (UiFocusMode decides what a hover does). Pooled with its object and pointed at the target it shows now. A press is not
    /// its: the engine clicks only the object the pointer went down on, and this one is handed to other targets (UiPointer). Cost a
    /// frame: nothing, the engine calls it on pointer events.
    /// </summary>
    public sealed class UiHit : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IScrollHandler, IPointerMoveHandler
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("ui", "UiHit", typeof(UiHit));   // the engine's calls of it (Core/Guard)

        // The game's cursor module hands on the wheel times a speed of its own, so one notch reached a screen as two or more and took a short list from its top to
        // its foot: the notch is the engine's own count where there is one, and the event's (a pad's virtual mouse) where there is not. A part of a notch
        // is left as it is, so a smooth wheel or a touchpad moves a list as far as the same turn of a notched one (lists that move by rows gather the parts: UiWheelCarry).
        private const float MostNotches = 4f;
        private const float ListSteps = 2f;   // a notch's worth for a screen's own step, so a free list moves about as far as a page of Windows' does

        /// <summary>What a screen is handed for one notch of the wheel: a list that moves by whole rows takes a row for each of these.</summary>
        public const float Notch = ListSteps;

        private UiView _view;
        private int _node = -1;
        private int _clip = -1;

        /// <summary>The target this face shows now, or -1.</summary>
        public int Node => _node;

        /// <summary>The pointer is over this face. A pooled face keeps it across a layout that points it at another target.</summary>
        public bool Inside { get; private set; }

        /// <summary>
        /// Points this at a target's face (or at none, with a null view), and at the scroll region it stands in (-1 for none).
        /// The engine gives the wheel to the first object under the pointer that takes it, and a face takes it (it is a
        /// UiHit), so a face in a list passes the wheel on to its list: without it the wheel over any row went nowhere.
        /// </summary>
        public void Face(UiView view, int node, int clip)
        {
            _view = view;
            _node = view != null ? node : -1;
            _clip = view != null ? clip : -1;
        }

        /// <summary>Points this at a scroll region, for the wheel anywhere over it between its targets.</summary>
        public void Wheel(UiView view, int clip)
        {
            _view = view;
            _clip = clip;
            _node = -1;
        }

        private void OnDisable()
        {
            Inside = false;   // a hidden face never gets its exit, and a stale hover would lift the wrong target
        }

        public void OnPointerEnter(PointerEventData data)
        {
            Inside = true;
            if (FrameGuard.Off || _view == null || _node < 0)
            {
                return;
            }
            try
            {
                _view.PointerEntered?.Invoke(_node);
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
            }
        }

        public void OnPointerExit(PointerEventData data)
        {
            Inside = false;
            if (FrameGuard.Off || _view == null || _node < 0)
            {
                return;
            }
            try
            {
                _view.PointerExited?.Invoke(_node);
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
            }
        }

        // The pointer moving over a face: told only for a target that asked for its moves (a chart's plot), and nothing else.
        public void OnPointerMove(PointerEventData data)
        {
            if (FrameGuard.Off || _view == null || _node < 0 || data == null || _view.Tracked == null || _view.PointerMoved == null || !_view.Tracked(_node))
            {
                return;
            }
            try
            {
                _view.ToLayout(data.position, data.pressEventCamera, out Vector2 px);
                _view.PointerMoved(_node, new UiDragPoint { Phase = UiDrag.Move, X = px.x, Y = px.y });
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
            }
        }

        /// <summary>What a screen is handed for a wheel event: the engine's own notches where they turn the event's way, else the event's.</summary>
        internal static float Turn(float own, float told)
        {
            bool known = own != 0f && own > 0f == told > 0f;
            return Mathf.Clamp(known ? own * ListSteps : told, -MostNotches, MostNotches);
        }

        public void OnScroll(PointerEventData data)
        {
            if (FrameGuard.Off || _view == null || _clip < 0 || data == null)
            {
                return;
            }
            try
            {
                _view.Wheeled?.Invoke(_clip, Turn(Input.mouseScrollDelta.y, data.scrollDelta.y));
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e);
            }
        }
    }
}
