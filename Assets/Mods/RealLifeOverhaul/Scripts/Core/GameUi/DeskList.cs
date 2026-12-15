using System;
using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The one list window a feature's screens share (a desk's menu, its pages, a test): a widened <see cref="TravelList"/>,
    /// made when first wanted, held by one screen at a time. Null from <see cref="Take"/> for the session if the game's
    /// window cannot be copied. Costs nothing a frame of its own.
    /// </summary>
    public sealed class DeskList
    {
        private readonly string _name;
        private readonly float _width;
        private readonly float _entry;
        private TravelList _list;
        private object _owner;
        private bool _failed;

        /// <param name="name">The window's object name.</param>
        /// <param name="width">In the HUD's units (3,840 across); the game's own list is 775.</param>
        /// <param name="entryHeight">An entry's height; its lines under the name may wrap.</param>
        public DeskList(string name, float width, float entryHeight)
        {
            _name = name;
            _width = width;
            _entry = entryHeight;
        }

        public bool IsOpen => _list != null && _list.IsOpen;

        /// <summary>The window is open with this owner's screen in it.</summary>
        public bool OpenFor(object owner)
        {
            return IsOpen && ReferenceEquals(_owner, owner);
        }

        /// <summary>The game's window could not be copied: the feature uses its plain way.</summary>
        public bool Failed => _failed;

        /// <summary>The window for this owner to fill and open, or null if it cannot be made.</summary>
        public TravelList Take(object owner)
        {
            if (_failed)
            {
                return null;
            }
            if (_list == null || !_list.Alive)
            {
                _list = TravelList.Make(_name);
                if (_list == null)
                {
                    _failed = true;
                    return null;
                }
                RectTransform window = _list.Window;
                window.sizeDelta = new Vector2(_width, window.sizeDelta.y);
                _list.EntryShape(_entry, true);
            }
            if (_list.IsOpen && !ReferenceEquals(_owner, owner))
            {
                _list.Close();
            }
            _owner = owner;
            return _list;
        }

        /// <summary>Closes the window if open; its owner's closing runs.</summary>
        public void Close()
        {
            if (IsOpen)
            {
                _list.Close();
            }
        }

        /// <summary>The window on another canvas (the phone's full menu, which hides the HUD), at the size it has on the HUD's, or back on the HUD's with null.</summary>
        public void Stand(Transform canvas)
        {
            if (_list == null || !_list.Alive)
            {
                return;
            }
            _list.MoveTo(canvas);
            RectTransform window = _list.Window;
            Transform parent = window != null ? window.parent : null;
            Transform home = _list.Home;
            if (window == null)
            {
                return;
            }
            // The game scales its own canvases alike, so this is 1 there; a canvas that has not been on screen yet has no size to go by.
            float here = parent != null ? parent.lossyScale.x : 0f, there = home != null ? home.lossyScale.x : 0f;
            window.localScale = parent != home && here > 0.001f && there > 0.001f ? Vector3.one * (there / here) : Vector3.one;
        }

        /// <summary>The window back on the HUD's canvas.</summary>
        public void Home() => Stand(null);

        /// <summary>The window gone with its feature (the interface is rebuilt with the city); a later <see cref="Take"/> tries again.</summary>
        public void Destroy(Action<Exception> onError)
        {
            try
            {
                _list?.Destroy();
            }
            catch (Exception e)
            {
                onError?.Invoke(e);
            }
            _list = null;
            _owner = null;
            _failed = false;
        }
    }
}
