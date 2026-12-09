using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BigAmbitions.InputSystem;
using Localizor;
using Player.HUD.ControlHints;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The game's control hints as key chips over the bar's right end, never a strip of their own: while the game shows its
    /// hints (ControlsHintsUI, for whatever its providers say: driving, placing, building), each hint's keys and words as the
    /// game wrote them; while walking with the game's hint setting on, the keys that open the map and the pause; and after
    /// either, the game's menu key as the way back, as every prompt row of the interface says how to go back.
    /// The game's hint panel stays up, hidden by leaf while the HUD shows, and is given back while it does not (the interior
    /// designer hides the top bar, and its hints are the game's own there). The chips name the game's own bindings, so a
    /// rebound key shows as bound. Cost: four reads a second of the game's few hint lines while the HUD shows. The game builds
    /// a key's name afresh each time it is asked, with calls to Windows, so the walking keys' and the menu key's names are
    /// kept until the bindings, the keyboard's layout or the language change; and a hint line's chip is made again only when
    /// one of its texts holds other words, so a look at lines nothing changed in makes no string.
    /// </summary>
    internal static class HudHints
    {
        private const int PickSlots = 9;   // the kit's chips name their keys on Pick1 to Pick9; a line past them carries its key in its words, so no hint line is left out
        private const int LinesKept = 64;  // hint lines kept before the old ones are forgotten: the game reuses its few, so this is not reached in play

        private static readonly UiConceal Hidden = new UiConceal();
        private static readonly List<SingleControlHintEntry> Entries = new List<SingleControlHintEntry>(8);
        private static readonly string[] Names = new string[PickSlots];
        private static UiPrompt[] _prompts = new UiPrompt[PickSlots + 1];
        private static readonly HintKeys Keys = new HintKeys();
        private static readonly PlayerAction[] Walking = { PlayerAction.OpenMap, PlayerAction.Pause };
        private static readonly string[] WalkingWords = { "input_key_openmap", "input_key_pause" };
        private static readonly Dictionary<int, Line> Lines = new Dictionary<int, Line>();   // each hint line as last read, by its object

        // The game's names for the walking keys and its menu key, with their words, kept while the bindings (the game says when
        // they change: GlobalEvents.onBindingsChanged, emptied by the game on each load, so held at each look), the keyboard's
        // layout (the Input System says when it changes: its onDeviceChange, the engine's own, joined when the names are first
        // asked) and the language stand.
        private static readonly string[] WalkingKeys = new string[Walking.Length];
        private static readonly string[] WalkingSaid = new string[Walking.Length];
        private static string _menuKey, _menuSaid;
        private static bool _named;
        private static string _namedLanguage;
        private static readonly Action OnRebound = Guard.Wrap(Rebound);
        private static Action _reboundSeen;
        private static readonly Action<InputDevice, InputDeviceChange> OnDeviceChange = Guard.Wrap<InputDevice, InputDeviceChange>(DeviceChanged);
        private static bool _hearing;   // the device changes heard: the engine's event stands for the whole run, so it is joined once

        private static ControlsHintsUI _hints;
        private static int _count;    // the chips, the way back among them
        private static int _picks;    // the chips on Pick1 to Pick9
        private static string _back;  // the game's name for its menu key, the way back's chip; null for none
        private static bool _shown;
        private static bool _kept;   // the interior designer's face has the chips
        private static bool _looked;

        /// <summary>True while the HUD has chips to show: its frame lets the keys lead so they are drawn.</summary>
        public static bool Chips => _shown && _count > 0;

        /// <summary>The kit's keys with the chips' own key names on Pick1 to Pick9.</summary>
        public static IUiKeys Wrap(IUiKeys inner)
        {
            Keys.Inner = inner;
            return Keys;
        }

        /// <summary>The HUD shown or hidden: the game's hint panel hidden under it, or given back (the interior designer's face keeps it hidden while it shows).</summary>
        public static void Shown(bool shown)
        {
            _shown = shown;
            Find();
            if (shown || _kept)
            {
                Hidden.Hide();
            }
            else
            {
                Hidden.Show();
            }
        }

        /// <summary>
        /// The interior designer's face shows the game's hint lines as chips of its own while the HUD is away: the game's panel stays hidden for as long as it does,
        /// whichever comes first, the HUD or the face.
        /// </summary>
        public static void Keep(bool on)
        {
            _kept = on;
            if (on)
            {
                Find();
                Hidden.Hide();
            }
            else if (!_shown)
            {
                Hidden.Show();
            }
        }

        /// <summary>
        /// The game's hint lines alone as above, into an array that grows to hold every line (the interior designer's may be
        /// more than nine, as a mod adds its own); how many.
        /// </summary>
        public static int Mirror(ref UiPrompt[] into, out int sig)
        {
            int n = Mirror(into, out sig);
            if (_count > into.Length)
            {
                into = new UiPrompt[_count];
                Array.Copy(_prompts, into, _count);
                n = _count;
            }
            return n;
        }

        /// <summary>The game's hint lines alone (no walking keys and no way back) read into chips: how many, and a number that changes when a line does.</summary>
        public static int Mirror(UiPrompt[] into, out int sig)
        {
            _count = _picks = 0;
            _back = null;
            sig = 0;
            Find();
            try
            {
                if (_hints != null && _hints.gameObject.activeInHierarchy)
                {
                    Entries.Clear();
                    _hints.GetComponentsInChildren(false, Entries);
                    for (int i = 0; i < Entries.Count; i++)
                    {
                        sig = unchecked(sig * 31 + Hint(Entries[i].transform));
                    }
                }
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                Guard.DoesWithout(e, "the interior designer's key chips");
                _count = _picks = 0;
            }
            int n = Math.Min(_count, into.Length);
            Array.Copy(_prompts, into, n);
            sig = unchecked(sig * 31 + n);
            return n;
        }

        /// <summary>The game's hints given back as found.</summary>
        public static void End()
        {
            Hidden.Clear();
            _shown = false;
            _kept = false;
            _count = _picks = 0;
            _back = null;
            _looked = false;
            _named = false;   // the keys' names are asked again, once, when the HUD is back (and in a new city, whose load emptied the game's events)
        }

        /// <summary>A new city: the hint panel is looked for again.</summary>
        public static void Rearm()
        {
            End();
            _hints = null;
            Lines.Clear();
        }

        // The game's hint panel, looked for once a city: under the interface's root as the game builds it.
        private static void Find()
        {
            if (_looked)
            {
                return;
            }
            _looked = true;
            UIs uis = InstanceBehavior<UIs>.Instance;
            Transform at = uis != null ? uis.transform.Find("ControlsHintUIController/Container") : null;
            _hints = at != null ? at.GetComponent<ControlsHintsUI>() : null;
            if (_hints != null)
            {
                Hidden.Add(_hints.transform.Find("Panel"));
            }
        }

        /// <summary>The hints read again into the HUD's model; the signature of what shows.</summary>
        public static int Look(UiHudModel model)
        {
            _count = _picks = 0;
            _back = null;
            int sig = 0;
            try
            {
                sig = Read();
                if (_count > 0)
                {
                    sig = Back(sig);
                }
            }
            catch (Exception e) when (Guard.Missing(e))
            {
                Guard.DoesWithout(e, "the HUD's key chips");
                _count = _picks = 0;
                _back = null;
            }
            if (model.Prompts.Length < _count)
            {
                model.Prompts = new UiPrompt[Math.Max(_count, PickSlots + 1)];
            }
            Array.Copy(_prompts, model.Prompts, _count);
            model.PromptCount = _count;
            return unchecked(sig * 31 + _count);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Read()
        {
            int sig = 0;
            if (_hints != null && _hints.gameObject.activeInHierarchy)
            {
                Entries.Clear();
                _hints.GetComponentsInChildren(false, Entries);
                for (int i = 0; i < Entries.Count; i++)
                {
                    sig = unchecked(sig * 31 + Hint(Entries[i].transform));
                }
                return sig;
            }
            if (!PlayerPrefSettings.ControlHints)
            {
                return 0;
            }
            KeyNames();
            for (int i = 0; i < Walking.Length; i++)
            {
                string key = WalkingKeys[i];
                if (!string.IsNullOrEmpty(key))
                {
                    Add(key, WalkingSaid[i], null);
                    sig = unchecked(sig * 31 + key.GetHashCode());
                }
            }
            return sig;
        }

        // The way back after the hints: the game's own menu key, which opens its menu wherever the player is.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int Back(int sig)
        {
            KeyNames();
            string key = _menuKey;
            if (string.IsNullOrEmpty(key))
            {
                return sig;
            }
            _back = key;
            Grow();
            _prompts[_count++] = new UiPrompt { Action = UiAction.Back, Label = _menuSaid };
            return unchecked(sig * 31 + key.GetHashCode());
        }

        // The walking keys' and the menu key's names and words, asked of the game again only when the bindings, the keyboard's
        // layout (another layout names the same key otherwise) or the language changed since they were asked. Not marked never
        // inlined, as Read and Back are: on a game without one of its members it fails through them into the look's guard.
        private static void KeyNames()
        {
            EventHold.Keep(ref GlobalEvents.onBindingsChanged, OnRebound, ref _reboundSeen);
            if (!_hearing)
            {
                _hearing = true;
                InputSystem.onDeviceChange += OnDeviceChange;
            }
            string language = LocalizorManager.LoadedLocale;
            if (_named && string.Equals(language, _namedLanguage))
            {
                return;
            }
            for (int i = 0; i < Walking.Length; i++)
            {
                WalkingKeys[i] = Walking[i].GetDisplayName();
                WalkingSaid[i] = UiText.T(WalkingWords[i]);
            }
            _menuKey = PlayerAction.Menu.GetDisplayName();
            _menuSaid = UiText.T("input_key_menu");
            _namedLanguage = language;
            _named = true;
        }

        // The player bound another key: the names are asked again at the next look.
        private static void Rebound()
        {
            _named = false;
        }

        // The keyboard's layout changed, which the Input System tells as a change of the keyboard's configuration (the same
        // change that renames its keys): the names are asked again at the next look. The keyboard itself is never read here.
        private static void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (change == InputDeviceChange.ConfigurationChanged && device is Keyboard)
            {
                _named = false;
            }
        }

        // A hint line as last read: each shown part's words, kept with the string they were made from, and whether it is a key's
        // cap; and the chip made from them, made again only when one of them changed.
        private sealed class Line
        {
            public int Count;
            public UiWidgets.KeptText[] Parts = new UiWidgets.KeptText[8];
            public bool[] Cap = new bool[8];
            public string Key, Words, Joined;   // Joined: the key and the words as one label, for a line past the chips' keys
            public int Sig;
        }

        // One of the game's hint lines: its bindings' names joined as the chip's key, its words between them as its label.
        private static int Hint(Transform entry)
        {
            Line line = LineOf(entry);
            int k = 0;
            bool same = true;
            for (int i = 0; i < entry.childCount; i++)
            {
                Transform part = entry.GetChild(i);
                if (!part.gameObject.activeSelf)
                {
                    continue;   // the renderer's two templates
                }
                bool cap = part.GetComponent<ControlsHintBindingUI>() != null;
                TMP_Text text = cap ? part.GetComponentInChildren<TMP_Text>(false) : part.GetComponent<TMP_Text>();
                if (k >= line.Parts.Length)
                {
                    Array.Resize(ref line.Parts, line.Parts.Length * 2);
                    Array.Resize(ref line.Cap, line.Cap.Length * 2);
                }
                string was = line.Parts[k].Words;
                string said = UiWidgets.Text(text, ref line.Parts[k]);
                same &= k < line.Count && line.Cap[k] == cap && ReferenceEquals(was, said);
                line.Cap[k++] = cap;
            }
            if (!same || k != line.Count)
            {
                line.Count = k;
                Join(line);
            }
            if (line.Key == null && line.Words == null)
            {
                return 0;
            }
            Add(line.Key, line.Words, line);   // as the game's list shows it: keys with their words, a line of words alone, a line of keys alone
            return line.Sig;
        }

        // A line's chip from its parts' words: the caps' names joined as its key, the words between them as its label.
        private static void Join(Line line)
        {
            string key = null, words = null;
            for (int k = 0; k < line.Count; k++)
            {
                string said = line.Parts[k].Words;
                if (string.IsNullOrEmpty(said))
                {
                    continue;
                }
                if (line.Cap[k])
                {
                    key = key == null ? said : key + " " + said;
                    continue;
                }
                said = said.Trim();
                words = words == null ? said : words + " " + said;
            }
            line.Key = key;
            line.Words = words;
            line.Joined = null;
            line.Sig = unchecked((key != null ? key.GetHashCode() : 0) * 7 + (words != null ? words.GetHashCode() : 0));
        }

        // A hint line's record, by the game's object for it (the game keeps a few and reuses them).
        private static Line LineOf(Transform entry)
        {
            int id = entry.GetInstanceID();
            if (!Lines.TryGetValue(id, out Line line))
            {
                if (Lines.Count >= LinesKept)
                {
                    Lines.Clear();
                }
                line = new Line();
                Lines[id] = line;
            }
            return line;
        }

        private static void Grow()
        {
            if (_count >= _prompts.Length)
            {
                Array.Resize(ref _prompts, _prompts.Length * 2);
            }
        }

        // A hint line as a chip: its key on a cap and its words. A line of words alone is a chip without a cap, and the lines past the ones the
        // kit's number actions can name carry their key as the first of their words, so every line of the game's list stands.
        private static void Add(string key, string words, Line from)
        {
            Grow();
            if (key == null)
            {
                _prompts[_count++] = new UiPrompt { Action = UiAction.Count, Label = words };
                return;
            }
            if (_picks >= PickSlots)
            {
                _prompts[_count++] = new UiPrompt { Action = UiAction.Count, Label = words == null ? key : Joined(key, words, from) };
                return;
            }
            Names[_picks] = key;
            _prompts[_count++] = new UiPrompt { Action = (UiAction)((int)UiAction.Pick1 + _picks), Label = words ?? string.Empty };
            _picks++;
        }

        // A line's key and words as one label, made once a change of the line.
        private static string Joined(string key, string words, Line from)
        {
            if (from == null)
            {
                return key + " " + words;
            }
            return from.Joined ?? (from.Joined = key + " " + words);
        }

        /// <summary>The kit's keys, with the game's hint keys named on the number actions the chips carry.</summary>
        private sealed class HintKeys : IUiKeys
        {
            public IUiKeys Inner;

            public UiPad Pad => Inner != null ? Inner.Pad : UiPad.None;

            public string Name(UiAction action)
            {
                int at = action - UiAction.Pick1;
                if (at >= 0 && at < _picks)
                {
                    return Names[at];
                }
                if (action == UiAction.Back && _back != null)
                {
                    return _back;
                }
                return Inner != null ? Inner.Name(action) : null;
            }

            public UiIcon Glyph(UiAction action)
            {
                int at = action - UiAction.Pick1;
                if (at >= 0 && at < _picks)
                {
                    return UiIcon.None;
                }
                if (action == UiAction.Back && _back != null)
                {
                    return UiIcon.None;
                }
                return Inner != null ? Inner.Glyph(action) : UiIcon.None;
            }
        }
    }
}
