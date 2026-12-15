using System;
using System.Collections.Generic;
using BAModAPI;
using BigAmbitions.InputSystem;
using Localizor.LanguageChangeEvent;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// A list of places to travel to, in a copy of the game's subway station window put on the HUD's canvas, with two lines of
    /// text where the game has its search field; entries are made once and reused. Costs nothing while closed; while open,
    /// one look at the cancel key a frame. COST: an entry's object (an Instantiate) is made when the window first shows it: those
    /// that fit the window as it opens, the rest of a long list a few a frame, and none for a list a face draws.
    /// </summary>
    public sealed class TravelList
    {
        public static IModLogger Logger;

        private static readonly string[] Harmless = { "ButtonEffects", "ScrollBarDraggingComponent", "ScrollBarHandleSizeLimiter" };
        private const int RowsAtOnce = 14;   // the objects made in the frame of the press, more than the view holds: of the window's 1,360 a heading and the entry under it take 194
        private const int RowsAFrame = 3;    // the objects made in each frame after it, until the filling has all of its own
        private static int _open;

        /// <summary>True while any such window is on screen: the mod's camera frees the mouse for it.</summary>
        public static bool AnyOpen => _open > 0;

        /// <summary>
        /// Who draws an open list in place of the game's window, when anyone does (the RLO interface's picker, Ui/World): told
        /// at each opening, it says whether it takes the list; while it does, the window stays switched off and the face reads
        /// the list through <see cref="Count"/> and <see cref="Read"/>, picks through <see cref="Pick"/> and closes through
        /// <see cref="Close"/>, so every caller's rules stay its own. Null while the interface is off: the window as before.
        /// </summary>
        public static ITravelFace Face;

        private sealed class Row
        {
            public GameObject Object;
            public Component Label;
            public Component ButtonLabel;
            public Button Button;
            public string ButtonKey;
            public int Id;
            public bool Note;
            public float Height;     // the caller's; 0: the template's
            public string Name;      // the words as the caller gave them, for a face that draws its own
            public string Detail;
            public bool Enabled;
            public string Figure;    // a face's: the figure at its right ("$500"), and why it is greyed ("You are fine"), see Mark
            public string Reason;
        }

        private readonly List<Row> _rows = new List<Row>(48);
        private GameObject _root;
        private GameObject _template;
        private Component _title;
        private Component _info;
        private TextLocalizationComponent _cancel;
        private GameObject _cancelButton;
        private Transform _home;
        private bool _locked;
        private ScrollRect _scroll;
        private Action<int> _onPick;
        private Action _onClosed;
        private int _used;
        private int _made;           // the first of _rows, those that have their object
        private TravelListKeys _keys;
        private string _titleWords, _infoWords;
        private bool _faced;
        private readonly List<string> _facts = new List<string>(4);   // the filling's facts: a label, its value, a label...

        /// <summary>Counts every change a face shows (a filling, its lines, a lock), so it lays out again only after one.</summary>
        public int Version { get; private set; }

        /// <summary>True while a face draws this list in place of the window.</summary>
        public bool Faced => _faced;

        /// <summary>The window's object name ("RealLifeOverhaul Station desk"), which says what the list is for.</summary>
        public string Name => _root != null ? _root.name : null;

        /// <summary>The headline and the lines under it, as the caller gave them (rich text and all).</summary>
        public string TitleWords => _titleWords;
        public string InfoWords => _infoWords;

        /// <summary>The entries and notes of the filling now open.</summary>
        public int Count => _used;

        /// <summary>One entry or note of the filling: its id, its words, its button's locale key, whether it can be picked.</summary>
        public void Read(int index, out int id, out string name, out string detail, out string buttonKey, out bool enabled, out bool note)
        {
            Row row = index >= 0 && index < _used ? _rows[index] : null;
            id = row != null ? row.Id : 0;
            name = row?.Name;
            detail = row?.Detail;
            buttonKey = row?.ButtonKey;
            enabled = row != null && row.Enabled;
            note = row == null || row.Note;
        }

        /// <summary>An entry's figure and the why of its greyed button (<see cref="Mark"/>); null for none.</summary>
        public void ReadMark(int index, out string figure, out string reason)
        {
            Row row = index >= 0 && index < _used ? _rows[index] : null;
            figure = row?.Figure;
            reason = row?.Reason;
        }

        /// <summary>The filling's facts (<see cref="Fact"/>), each a label and its value.</summary>
        public int FactCount => _facts.Count / 2;

        public void ReadFact(int index, out string label, out string value)
        {
            bool there = index >= 0 && index < FactCount;
            label = there ? _facts[index * 2] : null;
            value = there ? _facts[index * 2 + 1] : null;
        }

        /// <summary>A face's press on an entry: what the window's own button for it does, refused as the greyed button refuses.</summary>
        public bool Pick(int id)
        {
            for (int i = 0; i < _used; i++)
            {
                Row row = _rows[i];
                if (row.Id == id && !row.Note)
                {
                    if (!row.Enabled)
                    {
                        return false;
                    }
                    Picked(row);
                    return true;
                }
            }
            return false;
        }

        public bool IsOpen { get; private set; }

        /// <summary>The player may not leave: Cancel hidden, the cancel key left to the game. The owner can still close it; every closing clears it.</summary>
        public bool Locked
        {
            get { return _locked; }
            set
            {
                if (_locked != value)
                {
                    Version++;
                }
                _locked = value;
                if (_cancelButton != null && _cancelButton.activeSelf == value)
                {
                    _cancelButton.SetActive(!value);
                }
            }
        }

        /// <summary>Entries' objects made so far, for the log.</summary>
        public int Made => _made;

        /// <summary>The HUD's canvas the window is made on.</summary>
        public Transform Home => _home;

        /// <summary>The window's rectangle on the HUD's canvas, for an owner that moves or widens it; null once the interface has gone.</summary>
        public RectTransform Window => _root != null ? (RectTransform)_root.transform : null;

        /// <summary>An entry's height, and whether the lines under the name wrap: before the first Add.</summary>
        public void EntryShape(float height, bool wrap)
        {
            if (_template == null)
            {
                return;
            }
            var rect = (RectTransform)_template.transform;
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
            Transform label = _template.transform.Find("Label");
            var text = label != null ? label.GetComponent<TMP_Text>() : null;
            if (text != null)
            {
                text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            }
        }

        /// <summary>The window, asleep. Null, with one line in Player.log, if the game's window is not built as expected.</summary>
        public static TravelList Make(string name)
        {
            GameObject root = null;
            Transform holder = null;
            try
            {
                UIs uis = InstanceBehavior<UIs>.Instance;
                Transform canvas = uis != null && uis.playerHUD != null ? uis.playerHUD.transform : null;
                if (uis == null || uis.cityMapSubwayStations == null || canvas == null)
                {
                    UiClone.Fallback("the game's list of subway stations is not there to copy, so '" + name + "' is not made");
                    return null;
                }
                using var piece = SessionWatch.Piece("game UI: the travel list being copied from the game's list of subway stations");
                holder = UiClone.Dormant(canvas, name + " Holder");
                root = UiClone.Asleep(uis.cityMapSubwayStations.gameObject, holder, name);
                UiClone.StripGameScripts(root, script => Array.IndexOf(Harmless, script.GetType().Name) >= 0);

                var list = new TravelList { _root = root, _home = canvas };
                Transform header = UiClone.Need(root.transform, "Headline/Header", name);
                Transform top = UiClone.Need(root.transform, "Top Controls", name);
                Transform content = UiClone.Need(root.transform, "Scroll View/Viewport/Content", name);
                Transform cancel = UiClone.Need(root.transform, "Cancel", name);
                Transform entry = content != null ? content.Find("Entry") : null;
                if (entry == null && content != null)
                {
                    // Should the game rename it: the first entry with a label and a button.
                    for (int i = 0; i < content.childCount && entry == null; i++)
                    {
                        Transform child = content.GetChild(i);
                        entry = child.Find("Label") != null && child.GetComponentInChildren<Button>(true) != null ? child : null;
                    }
                }
                Transform label = entry != null ? entry.Find("Label") : null;
                Button button = entry != null ? entry.GetComponentInChildren<Button>(true) : null;
                list._scroll = root.GetComponentInChildren<ScrollRect>(true);
                if (header == null || top == null || content == null || cancel == null || label == null || button == null || list._scroll == null)
                {
                    UiClone.Fallback("'" + name + "': the game's list of subway stations is not built as expected");
                    UnityEngine.Object.DestroyImmediate(holder.gameObject);
                    return null;
                }

                UiClone.EntryTemplate(entry, label);
                list._template = entry.gameObject;

                // Where the game has its search field: two lines of text in a copy of an entry's label.
                for (int i = top.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(top.GetChild(i).gameObject);
                }
                GameObject info = UnityEngine.Object.Instantiate(label.gameObject, top, false);
                info.name = "Info";
                var infoRect = (RectTransform)info.transform;
                infoRect.anchorMin = infoRect.anchorMax = new Vector2(0f, 1f);
                infoRect.pivot = new Vector2(0.5f, 0.5f);
                infoRect.sizeDelta = new Vector2(0f, 150f);
                var infoText = info.GetComponent<TMP_Text>();
                if (infoText != null)
                {
                    infoText.richText = true;
                    infoText.textWrappingMode = TextWrappingModes.Normal;
                    infoText.overflowMode = TextOverflowModes.Ellipsis;
                    infoText.alignment = TextAlignmentOptions.TopLeft;
                    TextRoom.On(infoText);
                }
                info.SetActive(true);
                list._info = info.transform;
                list._title = header;

                UiClone.Rewire(cancel, list.Close);
                list._cancel = cancel.GetComponentInChildren<TextLocalizationComponent>(true);
                list._cancelButton = cancel.gameObject;

                UiClone.Visible(root.GetComponent<CanvasGroup>());
                // The middle of the screen, where the game asks the player things: nothing of the HUD stands there.
                root.SetActive(false);
                var rect = (RectTransform)root.transform;
                rect.SetParent(canvas, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(775f, 1360f);
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
                rect.SetAsLastSibling();
                list._keys = root.AddComponent<TravelListKeys>();
                list._keys.Owner = list;
                UnityEngine.Object.DestroyImmediate(holder.gameObject);
                return list;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                UiClone.Fallback("'" + name + "' could not be built from the game's list of subway stations");
                if (holder != null)
                {
                    UnityEngine.Object.DestroyImmediate(holder.gameObject);
                }
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
                return null;
            }
        }

        /// <summary>Stands the window on another canvas (the time skip's own screen), or back on the HUD's with null.</summary>
        public void MoveTo(Transform canvas)
        {
            Transform target = canvas != null ? canvas : _home;
            if (_root == null || target == null || _root.transform.parent == target)
            {
                return;
            }
            _root.transform.SetParent(target, false);
            _root.transform.SetAsLastSibling();
        }

        /// <summary>Back to the top of the entries, for an owner that fills the open window with another page.</summary>
        public void ScrollToTop()
        {
            if (_root != null && _scroll != null)
            {
                _scroll.StopMovement();
                if (_scroll.content != null)
                {
                    _scroll.content.anchoredPosition = Vector2.zero;
                }
            }
        }

        /// <summary>True while the window's objects are there: the game's interface is rebuilt with the city.</summary>
        public bool Alive => _root != null;

        /// <summary>Starts a filling: the headline and the lines under it. Entries follow with Add, then <see cref="Open"/>.</summary>
        public void Begin(string title, string info)
        {
            _used = 0;
            _titleWords = title;
            _facts.Clear();
            Version++;
            UiClone.Words(_title, title);
            Info(info);
        }

        /// <summary>The lines under the headline, as final words.</summary>
        public void Info(string words)
        {
            _infoWords = words;
            Version++;
            UiClone.Words(_info, words);
        }

        /// <summary>One entry: a name, a smaller line under it, and the button's locale key.</summary>
        public void Add(int id, string name, string detail, string buttonKey, bool enabled)
        {
            Entry(id, name, detail, buttonKey, enabled, 0f, false);
        }

        /// <summary>An entry taller than the others, for a detail of several lines (see <see cref="HeightFor"/>).</summary>
        public void Add(int id, string name, string detail, string buttonKey, bool enabled, float height)
        {
            Entry(id, name, detail, buttonKey, enabled, height, false);
        }

        /// <summary>A line of text with no button: something to read before the choices.</summary>
        public void AddNote(string name, string detail, float height)
        {
            Entry(0, name, detail, null, false, height, true);
        }

        /// <summary>
        /// The entry last added: a figure for its right ("$500", "Today, 14:30") and, while its button is greyed, why ("You are
        /// fine"). A face shows the figure at the entry's right and the why as a chip in its place; the window puts them before
        /// the entry's smaller line. Null for none.
        /// </summary>
        public void Mark(string figure, string reason)
        {
            Row row = _used > 0 ? _rows[_used - 1] : null;
            if (row == null || row.Note)
            {
                return;
            }
            row.Figure = figure;
            row.Reason = reason;
            Version++;
            if (_used <= _made)
            {
                Words(row);
            }
        }

        /// <summary>
        /// A fact of the filling, a label and its value ("Held since", "02:10 today, 6 h 35 min"), which a face shows over the
        /// entries; set again by its index while the list is up, the next index adding one. <see cref="Begin"/> clears them; the
        /// window shows none (its lines under the headline say what the caller wants said there).
        /// </summary>
        public void Fact(int index, string label, string value)
        {
            int count = FactCount;
            if (index < 0 || index > count)
            {
                return;
            }
            if (index == count)
            {
                _facts.Add(label);
                _facts.Add(value);
            }
            else if (string.Equals(_facts[index * 2], label, StringComparison.Ordinal) && string.Equals(_facts[index * 2 + 1], value, StringComparison.Ordinal))
            {
                return;
            }
            else
            {
                _facts[index * 2] = label;
                _facts[index * 2 + 1] = value;
            }
            Version++;
        }

        /// <summary>An entry's height for a detail line this long: a name line, then the detail's lines at this window's width.</summary>
        public float HeightFor(int characters, bool button)
        {
            RectTransform window = Window;
            float width = window != null ? window.sizeDelta.x : 775f;
            float perLine = Mathf.Max(24f, (width - (button ? 420f : 150f)) / 13f);   // the smaller line is about 13 units a character
            int lines = Mathf.Max(1, Mathf.CeilToInt(characters / perLine));
            return Mathf.Max(_template != null ? ((RectTransform)_template.transform).sizeDelta.y : 104f, 58f + 28f * lines);
        }

        private void Entry(int id, string name, string detail, string buttonKey, bool enabled, float height, bool note)
        {
            if (_used == _rows.Count)
            {
                _rows.Add(new Row());   // its words alone: the object is made when the window shows it (MakeRows)
            }
            Row row = _rows[_used++];
            row.Id = id;
            row.Name = name;
            row.Detail = detail;
            row.Figure = null;
            row.Reason = null;
            row.Enabled = enabled && !note;
            row.Note = note;
            row.Height = height;
            Version++;
            bool key = !note && !ReferenceEquals(row.ButtonKey, buttonKey);
            if (key)
            {
                row.ButtonKey = buttonKey;
            }
            if (_used <= _made)
            {
                Dress(row, key);
            }
        }

        // An entry on its object: its words, its button (with its words when the key is new to it), its height, and shown.
        private void Dress(Row row, bool key)
        {
            Words(row);
            if (key)
            {
                UiClone.Key(row.ButtonLabel, row.ButtonKey);
            }
            if (row.Button != null)
            {
                row.Button.interactable = row.Enabled;
                if (row.Button.gameObject.activeSelf == row.Note)
                {
                    row.Button.gameObject.SetActive(!row.Note);   // a note has none; an entry reused from a note's has it back
                }
            }
            float high = row.Height > 0f ? row.Height : ((RectTransform)_template.transform).sizeDelta.y;
            var rect = (RectTransform)row.Object.transform;
            if (!Mathf.Approximately(rect.sizeDelta.y, high))
            {
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, high);
            }
            if (!row.Object.activeSelf)
            {
                row.Object.SetActive(true);
            }
        }

        // The objects of the filling's entries up to a count, in the entries' order (the list stands in the order they are made).
        private void MakeRows(int upTo)
        {
            for (int most = Mathf.Min(upTo, _used); _made < most;)
            {
                Row row = _rows[_made];
                GameObject made = UnityEngine.Object.Instantiate(_template, _template.transform.parent, false);
                made.name = "Entry " + (_made + 1);
                row.Object = made;
                row.Label = made.transform.Find("Label");
                row.Button = made.GetComponentInChildren<Button>(true);
                row.ButtonLabel = row.Button != null ? row.Button.GetComponentInChildren<TMP_Text>(true) : null;
                if (row.Button != null)
                {
                    row.Button.onClick = new Button.ButtonClickedEvent();
                    row.Button.onClick.AddListener(Guard.Listener(() => Picked(row)));
                }
                _made++;
                Dress(row, row.ButtonKey != null);
            }
        }

        // The window shows what was filled: the entries that fit it now, the rest by its keys' Update (MoreRows); all of them now should that not run.
        private void ShowRows()
        {
            if (!_faced && _root != null)
            {
                MakeRows(_keys != null && _keys.Runs ? RowsAtOnce : int.MaxValue);
            }
        }

        /// <summary>A long list's next entries, a frame's share of them; two numbers compared once all are made.</summary>
        internal void MoreRows()
        {
            if (_made < _used)
            {
                MakeRows(_made + RowsAFrame);
            }
        }

        /// <summary>Every entry not made yet, at once: the window's Update stops.</summary>
        internal void AllRows() => MakeRows(int.MaxValue);

        // An entry's words in the window: its name over its smaller line, with its figure (greyed with a why: the why) before that
        // line. An entry with no name is the detail alone, in the list's own lettering.
        private static void Words(Row row)
        {
            string name = row.Name, detail = row.Detail;
            string lead = !row.Enabled && !string.IsNullOrEmpty(row.Reason) ? row.Reason : row.Figure;
            if (!row.Note && !string.IsNullOrEmpty(lead))
            {
                detail = string.IsNullOrEmpty(detail) ? lead : lead + ". " + detail;
            }
            UiClone.Words(row.Label, string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(detail) ? detail
                : string.IsNullOrEmpty(detail) ? "<uppercase>" + name + "</uppercase>"
                : "<uppercase>" + name + "</uppercase>\n<size=80%><color=#C9CED3>" + detail + "</color></size>");
        }

        /// <summary>Shows what was filled in. A click calls <paramref name="onPick"/> with the entry's id; it stays open until <see cref="Close"/>.</summary>
        public void Open(Action<int> onPick, Action onClosed)
        {
            for (int i = _used; i < _made; i++)
            {
                if (_rows[i].Object.activeSelf)
                {
                    _rows[i].Object.SetActive(false);
                }
            }
            _onPick = onPick;
            _onClosed = onClosed;
            if (IsOpen || _root == null)
            {
                ShowRows();   // filled again in place
                return;
            }
            if (_cancel != null)
            {
                _cancel.Key = "common_cancel";
                _cancel.Suffix = PlayerAction.Cancel.AsSuffix();   // the player's own binding, as the game's windows write it
            }
            IsOpen = true;
            _open++;
            _root.transform.SetAsLastSibling();
            _faced = TakeFace();
            if (_faced)
            {
                return;   // the face draws it: the window stays off, so its keys and its looks are the face's alone
            }
            ShowRows();
            _root.SetActive(true);
            _scroll.StopMovement();
            if (_scroll.content != null)
            {
                _scroll.content.anchoredPosition = Vector2.zero;   // the content hangs from the top of the view
            }
        }

        /// <summary>Closes the window (Cancel, the cancel key, or the owner). The closed callback runs once.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }
            IsOpen = false;
            _open = Mathf.Max(0, _open - 1);
            Locked = false;
            Unface();
            if (_root != null)
            {
                _root.SetActive(false);
            }
            Action closed = _onClosed;
            _onPick = null;
            _onClosed = null;
            if (closed != null)
            {
                UiClone.Safe(closed);
            }
        }

        public void Destroy()
        {
            if (IsOpen)
            {
                IsOpen = false;
                _open = Mathf.Max(0, _open - 1);
            }
            Unface();
            _onPick = null;
            _onClosed = null;
            _rows.Clear();
            _made = 0;
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
            _root = null;
        }

        // A face asked whether it takes the list; a fault in it leaves the list to the window.
        private bool TakeFace()
        {
            ITravelFace face = Face;
            if (face == null)
            {
                return false;
            }
            try
            {
                return face.Take(this);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        /// <summary>The face gives the list back (its switch went off): the face is told, and an open list's window shows as it would have.</summary>
        public void Release()
        {
            if (!_faced)
            {
                return;
            }
            Unface();
            if (IsOpen && _root != null)
            {
                ShowRows();
                _root.SetActive(true);
                _scroll.StopMovement();
                if (_scroll.content != null)
                {
                    _scroll.content.anchoredPosition = Vector2.zero;
                }
            }
        }

        // The face is told the list is gone, once.
        private void Unface()
        {
            if (!_faced)
            {
                return;
            }
            _faced = false;
            ITravelFace face = Face;
            if (face != null)
            {
                UiClone.Safe(() => face.Gone(this));
            }
        }

        private void Picked(Row row)
        {
            Action<int> pick = _onPick;
            if (IsOpen && pick != null)
            {
                UiClone.Deselect(_root.transform);
                SaveMarks.Player();   // the player picked a row of the list
                int id = row.Id;
                UiClone.Safe(() => pick(id));
            }
        }

        /// <summary>The window's object went with the game's interface while open: the count is put right.</summary>
        internal void Lost()
        {
            if (IsOpen)
            {
                IsOpen = false;
                _open = Mathf.Max(0, _open - 1);
            }
            Unface();
            _root = null;
        }
    }

    /// <summary>
    /// What draws a <see cref="TravelList"/> in place of the game's window (the RLO interface's picker): it takes a list at
    /// its opening or leaves it to the window, and is told when the list it took closes or goes.
    /// </summary>
    public interface ITravelFace
    {
        bool Take(TravelList list);

        void Gone(TravelList list);
    }

    /// <summary>
    /// On the window's own object, so it runs a frame only while the window is open: the cancel key closes it, the press
    /// taken so it does not open the game's menu too (PlayerAction.Reset). Runs before the game's own key handling.
    /// </summary>
    [DefaultExecutionOrder(-31000)]
    public sealed class TravelListKeys : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "TravelListKeys", typeof(TravelListKeys));   // its Update

        public TravelList Owner;

        /// <summary>True while its Update runs in an open window: neither it nor its guard was switched off after a fault.</summary>
        internal bool Runs => enabled && !FrameGuard.Off;

        private static readonly int HotUpdate = HotSpots.Slot("Core: TravelListKeys.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;   // its feature was switched off after its faults
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (System.Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            if (Owner == null || !Owner.IsOpen)
            {
                return;
            }
            Owner.MoreRows();
            try
            {
                if (!Owner.Locked && PlayerAction.Cancel.Pressed())
                {
                    PlayerAction.Cancel.Reset();
                    Owner.Close();
                }
            }
            catch (Exception e)
            {
                TravelList.Logger?.Error(e);
                enabled = false;   // the Cancel button still closes it
                Owner.AllRows();
            }
        }

        private void OnDestroy()
        {
            Owner?.Lost();
        }
    }
}
