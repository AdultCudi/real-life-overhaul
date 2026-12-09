using System;
using System.Collections.Generic;
using Localizor.LanguageChangeEvent;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// What the objectives' read keeps of the game's window between reads, so a read of a window nothing changed in reads no
    /// name and makes no string for any piece of it (the reads come four times a second while the HUD shows).
    /// Each group, entry and mission item is known by its instance id: an entry is told once by its name whether it is a line
    /// at all (a group's headline and the window's templates are not), and the pieces of each are found once, the first time a
    /// read meets it. Its words are made again only when its text holds other words (UiWidgets.KeptText), a mission's items
    /// are joined again only when one of their words changed, and the bands' notes are made again only when their counts or
    /// their words changed. What the window no longer holds is dropped once enough of it is kept. Cost: a lookup a piece a
    /// read; a record made for a piece the first time it is met.
    /// </summary>
    internal static partial class HudGoals
    {
        private const int KnownSlack = 64;   // pieces gone from the window kept before they are dropped together: a drop is rare, not one a read

        private static readonly Dictionary<int, Seen> Known = new Dictionary<int, Seen>();   // the window's groups, entries and items as first met, by object
        private static readonly List<int> Gone = new List<int>(16);                          // ...those the last read did not meet, as they are dropped
        private static int _read, _met;                  // the reads so far, and the pieces this read met
        private static UiWidgets.KeptText _titleWords;   // the window's title
        private static KeptNote _bandNote, _openNote;    // the goals' band's note, and the strip's count of the lines open

        // A group, an entry or a mission's item of the window as first met: its pieces, and its words, items and note as last made.
        private sealed class Seen
        {
            public int Stamp;                         // the read that last met it
            public bool Skip;                         // an entry that is no line: the group's headline or a template
            public TMP_Text Label;                    // an entry's words, a group's headline or an item's line
            public TextLocalizationComponent Named;   // a group's headline's key
            public CanvasGroup Fade;
            public Toggle Tick;
            public Button Close, Locate;
            public Transform Subs;
            public UiWidgets.KeptText Words;
            public string[] Items;                    // an entry's items' words as last joined...
            public int ItemCount;
            public string Sub;                        // ...and the line they made
            public KeptNote Note;                     // a group's note
        }

        // A note as last made and what it was made from (two counts and its key's words): made again only when one changed.
        private struct KeptNote
        {
            public int A, B;
            public string Words, Text;

            public bool Holds(int a, int b, string words) => Words != null && A == a && B == b && string.Equals(Words, words);

            public string Keep(int a, int b, string words, string text)
            {
                A = a;
                B = b;
                Words = words;
                Text = text;
                return text;
            }
        }

        // A read begins: the pieces it meets are marked with it.
        private static void NewRead()
        {
            _read++;
            _met = 0;
        }

        // A read ended: the pieces it did not meet are dropped, once more of them are kept than a drop is worth.
        private static void DropGone()
        {
            if (Known.Count <= _met + KnownSlack)
            {
                return;
            }
            Gone.Clear();
            foreach (KeyValuePair<int, Seen> piece in Known)
            {
                if (piece.Value.Stamp != _read)
                {
                    Gone.Add(piece.Key);
                }
            }
            for (int i = 0; i < Gone.Count; i++)
            {
                Known.Remove(Gone[i]);
            }
            Gone.Clear();
        }

        // A new city: nothing of the old window is kept.
        private static void ForgetSeen()
        {
            Known.Clear();
            _titleWords = default;
            _bandNote = default;
            _openNote = default;
        }

        // A piece's record, made the first time a read meets it (known false then), and marked as met by this read.
        private static Seen Meet(Transform piece, out bool known)
        {
            int id = piece.GetInstanceID();
            known = Known.TryGetValue(id, out Seen s);
            if (!known)
            {
                s = new Seen();
                Known[id] = s;
            }
            if (s.Stamp != _read)
            {
                s.Stamp = _read;
                _met++;
            }
            return s;
        }

        // A group: its headline's label and the key the game titled it with.
        private static Seen GroupOf(Transform group)
        {
            Seen s = Meet(group, out bool known);
            if (!known)
            {
                s.Label = Text(group, "Headline/Label");
                s.Named = s.Label != null ? s.Label.GetComponent<TextLocalizationComponent>() : null;
            }
            return s;
        }

        // An entry: told by its one name read whether it is a line (the game names an entry by its task, and its copies of a
        // template otherwise), and its pieces.
        private static Seen EntryOf(Transform entry)
        {
            Seen s = Meet(entry, out bool known);
            if (known)
            {
                return s;
            }
            string name = entry.name;
            s.Skip = name == "Headline" || name == "EntryTemplate" || name == "NestedEntryTemplate";
            if (!s.Skip)
            {
                s.Fade = entry.GetComponent<CanvasGroup>();
                s.Label = Text(entry, "Label") ?? Text(entry, "Task/Label");
                s.Tick = Child<Toggle>(entry, "Checkmark");
                s.Close = Child<Button>(entry, "CloseButton");
                s.Locate = Child<Button>(entry, "DestinationButton");
                s.Subs = entry.Find("Task/Subtasks");
            }
            return s;
        }

        // A nested entry's items, as the game lists them under its address: joined again only when one of their words changed.
        private static string Subtasks(Seen entry)
        {
            Transform subs = entry.Subs;
            if (subs == null)
            {
                return null;
            }
            int n = 0;
            bool same = true;
            for (int i = 0; i < subs.childCount; i++)
            {
                Transform sub = subs.GetChild(i);
                if (!sub.gameObject.activeSelf)
                {
                    continue;
                }
                Seen item = Meet(sub, out bool known);
                if (!known)
                {
                    item.Label = sub.GetComponent<TMP_Text>();
                }
                string words = UiWidgets.Text(item.Label, ref item.Words);
                if (string.IsNullOrEmpty(words))
                {
                    continue;
                }
                if (entry.Items == null || n >= entry.Items.Length)
                {
                    Array.Resize(ref entry.Items, Math.Max(4, n * 2));
                }
                same &= n < entry.ItemCount && ReferenceEquals(entry.Items[n], words);
                entry.Items[n++] = words;
            }
            if (!same || n != entry.ItemCount)
            {
                entry.ItemCount = n;
                entry.Sub = n == 0 ? null : n == 1 ? entry.Items[0] : string.Join(", ", entry.Items, 0, n);
            }
            return entry.Sub;
        }
    }
}
