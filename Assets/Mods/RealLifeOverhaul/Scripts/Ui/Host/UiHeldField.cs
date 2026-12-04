using UnityEngine;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Lets a text field of the game's be typed in while the box it sits in is hidden (<see cref="UiConceal"/>). The box's groups are
    /// not interactable, and an input field that is not interactable takes no focus (TMP_InputField.ActivateInputField returns at once).
    /// So for the typing the field's own group ignores the hidden ones above it: still unseen, no pointer, but interactable. What the
    /// group was is given back when the typing ends. A group added here is kept, as UiConceal keeps its own. Cost: nothing while unheld.
    /// </summary>
    public sealed class UiHeldField
    {
        private const float Grace = 0.3f;   // s: after the press, before an unfocused field counts as done with (the game's focus settles)

        private CanvasGroup _group;
        private float _alpha, _at;
        private bool _interactable, _blocks, _ignores;

        /// <summary>True between Take and GiveBack.</summary>
        public bool Held { get; private set; }

        /// <summary>The field made ready to take the focus; a field held before it is given back first.</summary>
        public void Take(GameObject field)
        {
            if (Held && (_group == null || _group.gameObject != field))
            {
                GiveBack(true);
            }
            if (!Held)
            {
                _group = field.GetComponent<CanvasGroup>();
                if (_group == null)
                {
                    _group = field.AddComponent<CanvasGroup>();
                }
                _alpha = _group.alpha;
                _interactable = _group.interactable;
                _blocks = _group.blocksRaycasts;
                _ignores = _group.ignoreParentGroups;
                Held = true;
            }
            _group.ignoreParentGroups = true;
            _group.alpha = 0f;
            _group.interactable = true;
            _group.blocksRaycasts = false;
            _at = Time.unscaledTime;
        }

        /// <summary>The field's group as it was found; unless forced, not within a moment of the press.</summary>
        public void GiveBack(bool force)
        {
            if (!Held || (!force && Time.unscaledTime < _at + Grace))
            {
                return;
            }
            Held = false;
            if (_group != null)
            {
                _group.alpha = _alpha;
                _group.interactable = _interactable;
                _group.blocksRaycasts = _blocks;
                _group.ignoreParentGroups = _ignores;
            }
            _group = null;
        }
    }
}
