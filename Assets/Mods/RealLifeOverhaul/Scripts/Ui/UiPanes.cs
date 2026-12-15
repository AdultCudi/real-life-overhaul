using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The scroll of the cards of facts whose lines outgrow the room their screen gave them (<see cref="UiFactCard"/>), held by the scene across layouts and moved by the host, so the
    /// wheel, a drag of the lines or of the thumb and the pad work for every screen that lays a card without each screen keeping an offset and answering the wheel for it. A pane is told
    /// from another by its card's title (a second of the same title in one layout is numbered). A layout that lays none of a pane lets it go, so another page opens at the top.
    /// Game-free so the checks run it. Cost: a few comparisons when a card scrolls; nothing otherwise.
    /// </summary>
    public sealed class UiPanes
    {
        private readonly Dictionary<string, float> _offset = new Dictionary<string, float>();
        private readonly List<string> _laid = new List<string>(4);
        private readonly List<string> _gone = new List<string>(4);

        /// <summary>The panes laid in this layout.</summary>
        public int Count => _laid.Count;

        /// <summary>A new layout begins: the panes laid in the one before stay held, the rest are let go; another screen holds none.</summary>
        public void Begin(bool otherScreen)
        {
            if (otherScreen)
            {
                _offset.Clear();
            }
            else if (_offset.Count > 0)
            {
                _gone.Clear();
                foreach (string key in _offset.Keys)
                {
                    if (!_laid.Contains(key))
                    {
                        _gone.Add(key);
                    }
                }
                for (int i = 0; i < _gone.Count; i++)
                {
                    _offset.Remove(_gone[i]);
                }
            }
            _laid.Clear();
        }

        /// <summary>A card lays its pane: its number (from 1, what a clip carries) and the offset held for it (0 for a new one).</summary>
        public int Lay(string key, out float offset)
        {
            string one = key ?? string.Empty;
            for (int again = 2; _laid.Contains(one); again++)
            {
                one = (key ?? string.Empty) + "#" + again.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            _laid.Add(one);
            if (!_offset.TryGetValue(one, out offset))
            {
                offset = 0f;
            }
            return _laid.Count;
        }

        /// <summary>Holds the offset a pane was moved to (never below the top).</summary>
        public void Set(int pane, float offset)
        {
            if (pane >= 1 && pane <= _laid.Count)
            {
                _offset[_laid[pane - 1]] = Math.Max(0f, offset);
            }
        }
    }
}
