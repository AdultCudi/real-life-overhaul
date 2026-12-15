using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The chosen row's detail as the mockups draw it, one panel for every tab that has a table or a catalogue: its tile, its title and a chip, a
    /// grid of big figures, then sections of rows, check lines, graded bars, people and notes, and its buttons at the foot. What does not fit the
    /// room is left out from the last section up, never run over the foot. Every part is the kit's own. Game-free. Cost: a layout a change.
    /// </summary>
    public static class WorkPanel
    {
        public const float Least = 400f, Most = 480f, Share = 0.3f;
        private const float PersonLine = 48f;
        private const float LeverWidth = 176f;   // px of a lever's figure with its minus and plus
        private const int TextLines = 8;         // the most lines of a section's paragraph: the panel scrolls, so a longer translation is whole

        public static float WidthFor(float w) => Math.Max(Least, Math.Min(Most, UiDraw.SnapDown(w * Share)));

        /// <summary>Lays the panel into its box; the buttons come from the page's actions that are not chips. Returns the y of its foot.</summary>
        public static float Lay(UiScene s, UiAt at, WorkRow r, UiActionModel[] actions, float x, float y, float w, float h, IUiKeys keys, WorkAmount[] amounts,
            string why = null, WorkScroll scroll = null)
        {
            int box = UiDraw.Box(s, at, x, y, w, h, UiRole.Band, UiRole.None, UiTokens.RadiusLarge, UiFlags.Decor);
            float ix = x + UiTokens.S4, iw = w - UiTokens.S4 * 2f, iy = y + UiTokens.S4;
            float footer = y + h - UiTokens.S4;
            bool buttons = false;
            for (int k = 0; k < actions.Length; k++)
            {
                buttons |= actions[k].Kind != UiButtonKind.Chip;
            }
            float whyH = buttons && !string.IsNullOrEmpty(why) ? UiDraw.Snap(UiTextRules.WrappedHeight(why, UiStyle.Small, iw, 3) + UiTokens.S2) : 0f;
            int rows = buttons ? ButtonRows(actions, iw, keys) : 0;
            float buttonsH = rows * UiTokens.Control + (rows - 1) * UiTokens.S2;
            if (buttons)
            {
                footer -= buttonsH + UiTokens.S3 + whyH;
            }
            iy = Head(s, at, r, ix, iy, iw);
            if (!string.IsNullOrEmpty(r.Sentence))
            {
                int id = UiDraw.Text(s, at, ix, iy, iw, UiStyle.Body, UiRole.Text2, r.Sentence, UiFlags.Wrap | UiFlags.Truncate, 3);
                iy = UiDraw.Snap(s.Items[id].Y + s.Items[id].H) + UiTokens.S3;
            }
            if (r.Figures.Count > 0)
            {
                iy = Figures(s, at, r, ix, iy, iw) + UiTokens.S3;
            }
            if (scroll == null)
            {
                iy = Body(s, at, r, ix, iy, iw, footer, false, false, amounts, keys);
            }
            else
            {
                // What does not fit the room scrolls (the wheel over the panel) where it used to be left out; a pinned section, the choice that the button
                // below acts on, stands above the buttons whatever the room, so it is always in sight and in reach.
                float pinned = Pinned(r, iw);
                bool hold = pinned > 0f && footer - iy - pinned >= ScrollLeast;
                float content = Content(r, iw, !hold);
                float limit = hold ? footer - pinned : footer;
                scroll.Clip = -1;
                if (content <= limit - iy + 0.5f)
                {
                    iy = Body(s, at, r, ix, iy, iw, limit, false, hold, amounts, keys);
                }
                else
                {
                    float view = UiDraw.SnapDown(limit - iy), offset = scroll.Offset;
                    int pane = Controls(r, hold) ? s.Panes.Lay("work " + scroll.Place + " " + (string.IsNullOrEmpty(r.Title) ? r.Name : r.Title), out offset) : 0;
                    offset = Math.Max(0f, Math.Min(offset, Math.Max(0f, content - view)));
                    scroll.Offset = offset;
                    short clip = s.AddClip(ix - UiTokens.S2, iy, iw + UiTokens.S4, view, offset);
                    var inClip = new UiAt { Parent = -1, Clip = clip, Layer = at.Layer, Order = -1, Region = at.Region };
                    int before = s.NodeCount;
                    float end = Body(s, inClip, r, UiTokens.S2, 0f, iw, 0f, true, hold, amounts, keys);
                    s.Clips[clip].ContentHeight = Math.Max(content, end);
                    if (pane > 0)
                    {
                        s.Panes.Set(pane, offset);
                        s.Clips[clip].Pane = pane;   // the host holds its scroll and follows the keys and the pad down its rows, as in a card of facts (UiFactCard)
                        UiPaneRows.Rows(s, clip, before);
                    }
                    UiDraw.ScrollThumb(s, at, ix + iw + UiTokens.S1, iy, view, offset, Math.Max(content, end));
                    scroll.Clip = clip;
                    scroll.Content = Math.Max(content, end);
                    scroll.View = view;
                    iy += view + UiTokens.S3;
                }
                if (hold)
                {
                    for (int i = 0; i < r.Sections.Count; i++)
                    {
                        if (r.Sections[i].Pinned)
                        {
                            iy = Section(s, at, r.Sections[i], ix, iy, iw, amounts, keys) + UiTokens.S3;
                        }
                    }
                }
            }
            // The panel ends under its last line, with its buttons straight beneath: a panel as high as the window held a run of nothing between the two
            // whenever the thing had little to say, and the column beside it ran on while this one stopped.
            float used = Math.Min(y + h, UiDraw.Snap(iy - UiTokens.S3 + UiTokens.S4 + (buttons ? UiTokens.S3 + whyH + buttonsH : 0f)));
            float bottom = used;
            s.Items[box].H = bottom - y;
            if (buttons)
            {
                float by = bottom - UiTokens.S4 - UiTokens.Control, right = ix + iw;
                if (whyH > 0f)
                {
                    UiDraw.Text(s, at, ix, bottom - UiTokens.S4 - buttonsH - whyH, iw, UiStyle.Small, UiRole.WarnText, why, UiFlags.Wrap | UiFlags.Truncate, 3);
                }
                for (int k = 0; k < actions.Length; k++)
                {
                    UiActionModel a = actions[k];
                    if (a.Kind == UiButtonKind.Chip)
                    {
                        continue;
                    }
                    float bw = Math.Min(iw, UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys));
                    if (right - bw < ix - 0.5f)
                    {
                        right = ix + iw;
                        by -= UiTokens.Control + UiTokens.S2;   // the buttons that do not fit stand in a row above
                    }
                    right -= bw;
                    UiDraw.Button(s, at, right, by, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, a.Command, a.Arg, a.Disabled);
                    right -= UiTokens.S3;
                }
            }
            return bottom;
        }

        // Whether the sections that scroll hold a control of their own: a lever, a person's button or an amount.
        private static bool Controls(WorkRow r, bool held)
        {
            for (int i = 0; i < r.Sections.Count; i++)
            {
                WorkSection sec = r.Sections[i];
                if ((sec.Part == WorkPart.Rows || sec.Part == WorkPart.Amount) && !(held && sec.Pinned))
                {
                    return true;
                }
            }
            return false;
        }

        private const float ScrollLeast = 120f;   // px of the detail's own sections that must stay in view: with less, a pinned section scrolls with the rest

        // The sections and the hint as they stand one under another from y: where they are not in a scroll region (<paramref name="clipped"/> false) one that does
        // not fit above <paramref name="limit"/> is left out whole, and a later, shorter one may still stand. Pinned sections are left to their own place when held.
        private static float Body(UiScene s, UiAt at, WorkRow r, float x, float y, float w, float limit, bool clipped, bool held, WorkAmount[] amounts, IUiKeys keys)
        {
            for (int i = 0; i < r.Sections.Count; i++)
            {
                if (held && r.Sections[i].Pinned)
                {
                    continue;
                }
                if (!clipped && y + Height(r.Sections[i], w) > limit)
                {
                    continue;
                }
                y = Section(s, at, r.Sections[i], x, y, w, amounts, keys) + UiTokens.S3;
            }
            if (!string.IsNullOrEmpty(r.Hint) && (clipped || y + NoteHeight(r.HintLead, r.Hint, w) <= limit))
            {
                Note(s, at, r.HintIcon, r.HintLead, r.Hint, x, y, w);
                y += NoteHeight(r.HintLead, r.Hint, w) + UiTokens.S3;
            }
            return y;
        }

        // What the pinned sections take, each with the gap after it.
        private static float Pinned(WorkRow r, float w)
        {
            float h = 0f;
            for (int i = 0; i < r.Sections.Count; i++)
            {
                h += r.Sections[i].Pinned ? Height(r.Sections[i], w) + UiTokens.S3 : 0f;
            }
            return h;
        }

        // What every section and the hint take, with the gap after each; the pinned ones left out when asked not to count them.
        private static float Content(WorkRow r, float w, bool withPinned)
        {
            float h = 0f;
            for (int i = 0; i < r.Sections.Count; i++)
            {
                h += withPinned || !r.Sections[i].Pinned ? Height(r.Sections[i], w) + UiTokens.S3 : 0f;
            }
            return h + (string.IsNullOrEmpty(r.Hint) ? 0f : NoteHeight(r.HintLead, r.Hint, w) + UiTokens.S3);
        }

        // How many rows the buttons take: they stand from the right, and one that does not fit starts a row above.
        private static int ButtonRows(UiActionModel[] actions, float iw, IUiKeys keys)
        {
            int rows = 1;
            float right = iw;
            for (int k = 0; k < actions.Length; k++)
            {
                if (actions[k].Kind == UiButtonKind.Chip)
                {
                    continue;
                }
                float bw = Math.Min(iw, UiDraw.ButtonWidth(actions[k].Kind, actions[k].Label, actions[k].Icon, actions[k].Key, keys));
                if (right - bw < -0.5f)
                {
                    rows++;
                    right = iw;
                }
                right -= bw + UiTokens.S3;
            }
            return rows;
        }

        // The head: a tile with the thing's glyph (or the person's face), the title and a chip under it, the line the title stands on.
        private static float Head(UiScene s, UiAt at, WorkRow r, float x, float y, float w)
        {
            float face = UiTokens.IconTile;
            string title = string.IsNullOrEmpty(r.Title) ? r.Name : r.Title;
            if (!string.IsNullOrEmpty(r.Person))
            {
                UiDraw.Portrait(s, at, x, y, face, r.Person, UiColour.HueOf(r.Person), r.Ring);
            }
            else
            {
                int tile = UiDraw.Tile(s, at, x, y, face, UiRole.None, false);
                if (!string.IsNullOrEmpty(r.Picture))
                {
                    var item = new UiItem
                    {
                        Kind = UiKind.Picture, Flags = UiFlags.Middle | UiFlags.Centre, X = x + UiTokens.Hairline, Y = y + UiTokens.Hairline, W = face - UiTokens.Hairline * 2f,
                        H = face - UiTokens.Hairline * 2f, Text = r.Picture, Value = 1f, Clip = at.Clip, Node = -1, Layer = at.Layer, Order = at.Order, Parent = tile, Alpha = 1f
                    };
                    s.Add(ref item);
                }
                else
                {
                    UiDraw.Icon(s, at.In(tile), x + UiDraw.SnapDown((face - UiTokens.Icon) / 2f), y + UiDraw.SnapDown((face - UiTokens.Icon) / 2f), UiTokens.Icon, r.Icon, r.Tint,
                        UiFlags.Middle | UiFlags.Centre, true);
                }
            }
            float tx = x + face + UiTokens.S3, tw = w - face - UiTokens.S3;
            string below = string.IsNullOrEmpty(r.Chip) ? r.Sub : r.HeadSub;   // with a chip the table's second line is not said again
            bool two = !string.IsNullOrEmpty(below) || !string.IsNullOrEmpty(r.Chip);
            float lh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Number)), sh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Small));
            float top = y + (face - lh - (two ? sh + UiTokens.S1 : 0f)) / 2f;
            UiDraw.Text(s, at, tx, UiDraw.Snap(top), tw, UiStyle.Number, UiRole.Text, UiTextRules.Cut(title ?? string.Empty, UiStyle.Number, tw), UiFlags.Truncate | UiFlags.Middle);
            if (!string.IsNullOrEmpty(r.Chip))
            {
                float cw = UiDraw.Chip(s, at, tx, UiDraw.Snap(top + lh + UiTokens.S1), r.Chip, r.ChipTone, tw);
                if (!string.IsNullOrEmpty(below) && cw + UiTokens.S2 < tw)
                {
                    UiDraw.Text(s, at, tx + cw + UiTokens.S2, UiDraw.Snap(top + lh + UiTokens.S1), tw - cw - UiTokens.S2, UiStyle.Small, UiRole.Text2, below, UiFlags.Truncate | UiFlags.Middle);
                }
            }
            else if (!string.IsNullOrEmpty(below))
            {
                UiDraw.Text(s, at, tx, UiDraw.Snap(top + lh + UiTokens.S1), tw, UiStyle.Small, UiRole.Text2, below, UiFlags.Truncate | UiFlags.Middle);
            }
            return y + face + UiTokens.S4;
        }

        // The big figures, two to a row: their small capital label over the value, on a darker field. A value too long for half the width (a shift's
        // "10:00 AM to 6:00 PM" in a longer language) takes a row to itself, and one too long even for that is set in the body size, never cut short.
        private static float Figures(UiScene s, UiAt at, WorkRow r, float x, float y, float w)
        {
            int n = r.Figures.Count;
            float lh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.SectionHeader)), vh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Number));
            float cell = UiDraw.Snap(lh + vh + UiTokens.S1 + UiTokens.S2);
            float half = UiDraw.SnapDown((w - UiTokens.S4 * 2f) / 2f), full = w - UiTokens.S4 * 2f;
            int rows = FigureRows(r, half);
            float total = rows * cell + UiTokens.S3 * 2f + (rows - 1) * UiTokens.S1;
            UiDraw.Box(s, at, x, y, w, total, UiRole.Field, UiRole.None, UiTokens.RadiusLarge, UiFlags.Decor);
            int row = 0, col = 0;
            for (int i = 0; i < n; i++)
            {
                bool wide = FigureWide(r.Figures[i], half);
                if (wide && col == 1)
                {
                    row++;
                    col = 0;
                }
                float cx = x + UiTokens.S4 + col * half, cy = y + UiTokens.S3 + row * (cell + UiTokens.S1), room = (wide ? full : half) - UiTokens.S2;
                UiStyle style = wide && UiTextRules.Width(r.Figures[i].Value, UiStyle.Number) > room ? UiStyle.Body : UiStyle.Number;
                UiDraw.TextMiddle(s, at, cx, cy, lh, room, UiStyle.SectionHeader, UiRole.Text2, r.Figures[i].Key,
                    UiFlags.Label | UiFlags.Truncate);   // centred in its line: a script with a taller line sits where the Latin one does
                UiDraw.TextMiddle(s, at, cx, cy + lh + UiTokens.S1, vh, room, style, UiRole.Text, r.Figures[i].Value, UiFlags.Truncate);
                if (wide || ++col == 2)
                {
                    row++;
                    col = 0;
                }
            }
            return y + total;
        }

        private static bool FigureWide(KeyValuePair<string, string> f, float half)
        {
            float room = half - UiTokens.S2;
            return UiTextRules.Width(f.Value, UiStyle.Number) > room || UiTextRules.Width(f.Key, UiStyle.SectionHeader) > room;
        }

        // The rows the figures take: the same walk as the drawing's, so the box is as tall as what stands in it.
        internal static int FigureRows(WorkRow r, float half)
        {
            int row = 0, col = 0;
            for (int i = 0; i < r.Figures.Count; i++)
            {
                if (FigureWide(r.Figures[i], half))
                {
                    row += col == 1 ? 2 : 1;
                    col = 0;
                }
                else if (++col == 2)
                {
                    row++;
                    col = 0;
                }
            }
            return row + (col > 0 ? 1 : 0);
        }

        // ------------------------------------------------------------------------------------------------- sections

        public static float Height(WorkSection sec, float w)
        {
            float head = string.IsNullOrEmpty(sec.Title) ? 0f : UiTokens.PairRow + UiTokens.S1;
            switch (sec.Part)
            {
                case WorkPart.Pairs: return head + sec.Pairs.Count * (UiTokens.PairRow + UiTokens.S1);
                case WorkPart.Checks: return head + sec.Checks.Count * (UiTokens.PairRow + UiTokens.S1);
                case WorkPart.Bars: return head + sec.Bars.Count * (UiTokens.PairRow + UiTokens.S1);
                case WorkPart.People: return head + sec.People.Count * PersonLine;
                case WorkPart.Amount: return head + UiTokens.Control;
                case WorkPart.Note: return NoteHeight(sec.Lead, sec.Text, w);
                case WorkPart.Rows:
                    for (int i = 0; i < sec.Rows.Count; i++)
                    {
                        head += RowHeight(sec.Rows[i]);
                    }
                    return head;
                default: return head + UiTextRules.WrappedHeight(sec.Text ?? string.Empty, UiStyle.Body, w, TextLines);
            }
        }

        public static float Section(UiScene s, UiAt at, WorkSection sec, float x, float y, float w, WorkAmount[] amounts, IUiKeys keys)
        {
            if (sec.Part == WorkPart.Note)
            {
                Note(s, at, sec.NoteIcon, sec.Lead, sec.Text, x, y, w);
                return y + NoteHeight(sec.Lead, sec.Text, w);
            }
            if (!string.IsNullOrEmpty(sec.Title))
            {
                y += SectionHead(s, at, x, y, w, sec.Title, sec.Note);
            }
            switch (sec.Part)
            {
                case WorkPart.Pairs:
                    for (int i = 0; i < sec.Pairs.Count; i++)
                    {
                        y += UiDraw.InfoRow(s, at, x, y, w, sec.Pairs[i].Key, sec.Pairs[i].Value) + UiTokens.S1;
                    }
                    break;
                case WorkPart.Checks:
                    for (int i = 0; i < sec.Checks.Count; i++)
                    {
                        WorkNeed n = sec.Checks[i];
                        float have = string.IsNullOrEmpty(n.Have) ? 0f : Math.Min(w * 0.4f, UiTextRules.Width(n.Have, UiStyle.Body) + UiTokens.S2);
                        UiDraw.CheckLine(s, at, x, y, w - have - (have > 0f ? UiTokens.S2 : 0f), n.Words, n.Met, n.Pending);
                        if (have > 0f)
                        {
                            UiDraw.TextMiddle(s, at, x + w - have, y, UiTokens.PairRow, have, UiStyle.Body, UiRole.Text2, n.Have, UiFlags.Right | UiFlags.Truncate);
                        }
                        y += UiTokens.PairRow + UiTokens.S1;
                    }
                    break;
                case WorkPart.Bars:
                    float label = 0f;
                    for (int i = 0; i < sec.Bars.Count; i++)
                    {
                        label = Math.Max(label, UiTextRules.Width(sec.Bars[i].Label ?? string.Empty, UiStyle.Body));
                    }
                    label = Math.Min(UiDraw.Snap(label + UiTokens.S2), UiDraw.SnapDown(w * 0.34f));
                    float value = UiTextRules.Width("100", UiStyle.BodyStrong) + UiTextRules.Width("+00", UiStyle.Small) + UiTokens.S3;
                    for (int i = 0; i < sec.Bars.Count; i++)
                    {
                        WorkBar b = sec.Bars[i];
                        UiDraw.TextMiddle(s, at, x, y, UiTokens.PairRow, label, UiStyle.Body, UiRole.Text, b.Label, UiFlags.Truncate);
                        float bw = UiDraw.SnapDown(w - label - value - UiTokens.S2);
                        UiRole grade = UiTokens.Grade(b.Value);
                        UiDraw.Meter(s, at, x + label, y + (UiTokens.PairRow - UiTokens.S1) / 2f, bw, UiTokens.S1, b.Value, UiRole.Accent);
                        UiDraw.TextMiddle(s, at, x + w - value, y, UiTokens.PairRow, UiTextRules.Width("100", UiStyle.BodyStrong), UiStyle.BodyStrong,
                            grade, b.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                            UiFlags.Right);
                        if (!string.IsNullOrEmpty(b.Note))
                        {
                            UiDraw.TextMiddle(s, at, x + w - UiTextRules.Width("+00", UiStyle.Small) - UiTokens.S1, y, UiTokens.PairRow,
                                UiTextRules.Width("+00", UiStyle.Small) + UiTokens.S1, UiStyle.Small,
                                UiRole.OkText, b.Note, UiFlags.Right);
                        }
                        y += UiTokens.PairRow + UiTokens.S1;
                    }
                    break;
                case WorkPart.People:
                    for (int i = 0; i < sec.People.Count; i++)
                    {
                        y += PersonRow(s, at, sec.People[i], x, y, w);
                    }
                    break;
                case WorkPart.Amount:
                    if (sec.Stepper >= 0 && amounts != null && sec.Stepper < amounts.Length)
                    {
                        WorkAmount a = amounts[sec.Stepper];
                        if (a.Words != null)
                        {
                            UiDraw.Selector(s, at, x, y, w, string.Empty, a.Figure, WorkCmd.Pick, sec.Stepper);
                        }
                        else
                        {
                            UiDraw.Stepper(s, at, x, y, w, a.Figure, a.CanLess, a.CanMore, WorkCmd.Less, WorkCmd.Type, WorkCmd.More, sec.Stepper, false);
                        }
                    }
                    y += UiTokens.Control;
                    break;
                case WorkPart.Rows:
                    for (int i = 0; i < sec.Rows.Count; i++)
                    {
                        Control(s, at, sec.Rows[i], x, y, w, keys);
                        y += RowHeight(sec.Rows[i]);
                    }
                    break;
                default:
                    int id = UiDraw.Text(s, at, x, y, w, UiStyle.Body, UiRole.Text2, sec.Text, UiFlags.Wrap | UiFlags.Truncate, TextLines);
                    y = UiDraw.Snap(s.Items[id].Y + s.Items[id].H);
                    break;
            }
            return y;
        }

        private static float RowHeight(WorkFormRow r) => (r.Person != null ? PersonLine : UiTokens.Control) + UiTokens.S1;

        // A row with a control of its own: a lever's words and its figure between the minus and the plus (greyed at its end), or a person and what can be done with them.
        private static void Control(UiScene s, UiAt at, WorkFormRow r, float x, float y, float w, IUiKeys keys)
        {
            if (r.Person == null)
            {
                string label = r.Label ?? string.Empty;
                float room = w - LeverWidth - UiTokens.S3, high = Math.Min(UiTokens.Control, UiTextRules.WrappedHeight(label, UiStyle.Body, room, 2));
                UiDraw.Text(s, at, x, y + UiDraw.SnapDown((UiTokens.Control - high) / 2f), room, UiStyle.Body, UiRole.Text, label, UiFlags.Wrap | UiFlags.Truncate, 2);
                UiDraw.Stepper(s, at, x + w - LeverWidth, y, LeverWidth, r.Value, r.Act != null && r.Act.Why == null, r.Act2 != null && r.Act2.Why == null, WorkCmd.NudgeLess,
                    WorkCmd.Read, WorkCmd.NudgeMore, r.ActAt, false);
                return;
            }
            float bw = 0f;
            if (r.Act != null)
            {
                bw = UiDraw.Snap(Math.Min(w * 0.5f, UiDraw.ButtonWidth(r.Act.Style, r.Act.Label, r.Act.Icon, UiAction.Count, keys)));
                UiDraw.Button(s, at, x + w - bw, y + (PersonLine - UiTokens.Control) / 2f, bw, UiTokens.Control, r.Act.Style, r.Act.Label, r.Act.Icon, UiAction.Count, keys,
                    UiAppWindow.ActionCommand, r.ActAt, r.Act.Why != null);
                bw += UiTokens.S3;
            }
            PersonRow(s, at, r.Person, x, y, w - bw);
        }

        /// <summary>A capitals label at the left and a quiet note at the right, the way a section opens.</summary>
        public static float SectionHead(UiScene s, UiAt at, float x, float y, float w, string title, string note)
        {
            float nw = string.IsNullOrEmpty(note) ? 0f : Math.Min(w * 0.5f, UiTextRules.Width(note, UiStyle.Small) + UiTokens.S1);
            UiDraw.TextMiddle(s, at, x, y, UiTokens.PairRow, w - nw - UiTokens.S2, UiStyle.SectionHeader, UiRole.Text2, title, UiFlags.Label | UiFlags.Truncate);
            if (nw > 0f)
            {
                UiDraw.TextMiddle(s, at, x + w - nw, y, UiTokens.PairRow, nw, UiStyle.Small, UiRole.Text2, note, UiFlags.Right | UiFlags.Truncate);
            }
            return UiTokens.PairRow + UiTokens.S1;
        }

        /// <summary>A person in a list: their face, name and a line under it, and what stands at the right (a date, a rating).</summary>
        public static float PersonRow(UiScene s, UiAt at, WorkPerson p, float x, float y, float w)
        {
            float face = UiTokens.AvatarRow;
            float ty = y + (PersonLine - face) / 2f;
            if (p.Icon != UiIcon.None)
            {
                int tile = UiDraw.Tile(s, at, x, ty, face, UiRole.None, false);
                UiDraw.Icon(s, at.In(tile), x + (face - UiTokens.Icon) / 2f, ty + (face - UiTokens.Icon) / 2f, UiTokens.Icon, p.Icon, UiRole.None, UiFlags.Middle | UiFlags.Centre, true);
            }
            else
            {
                UiDraw.Portrait(s, at, x, ty, face, p.Name, UiColour.HueOf(p.Name ?? string.Empty), p.Ring);
            }
            float right = string.IsNullOrEmpty(p.Right) ? 0f : UiDraw.Snap(Math.Min(w * 0.3f, UiTextRules.Width(p.Right, UiStyle.BodyStrong) + UiTokens.S1));
            float star = UiTokens.IconSmall, starsW = p.Halves >= 0 ? UiDraw.Snap(5f * (star + UiTokens.Hairline * 2f) + UiTokens.S2) : 0f;
            float chipW = string.IsNullOrEmpty(p.Chip) ? 0f
                : Math.Min(UiDraw.SnapDown(w * 0.34f), UiDraw.Snap(UiTokens.S2 * 3f + UiTokens.StatusDot + UiTextRules.Width(p.Chip, UiStyle.SmallStrong) + UiTokens.S1));
            float tx = x + face + UiTokens.S3, tw = w - face - UiTokens.S3 - right - (right > 0f ? UiTokens.S2 : 0f) - starsW - (chipW > 0f ? chipW + UiTokens.S2 : 0f);
            float lh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Title)), sh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Small));
            float top = y + (PersonLine - lh - sh) / 2f;
            UiDraw.Text(s, at, tx, top, tw, UiStyle.Title, UiRole.Text, p.Name, UiFlags.Truncate | UiFlags.Middle);
            UiDraw.Text(s, at, tx, top + lh, tw, UiStyle.Small, UiRole.Text2, p.Role, UiFlags.Truncate | UiFlags.Middle);
            if (right > 0f)
            {
                UiDraw.TextMiddle(s, at, x + w - right, y, PersonLine, right, UiStyle.BodyStrong, UiRole.Text, p.Right, UiFlags.Right | UiFlags.Truncate);
            }
            float edge = x + w - right - (right > 0f ? UiTokens.S2 : 0f);
            if (p.Halves >= 0)
            {
                UiDraw.Stars(s, at, edge - starsW + UiTokens.S2, y + (PersonLine - star) / 2f, star, p.Halves);
                edge -= starsW;
            }
            if (chipW > 0f)
            {
                UiDraw.Chip(s, at, edge - chipW, y + (PersonLine - UiTokens.Badge - UiTokens.S1) / 2f, p.Chip, p.ChipTone, chipW);
            }
            return PersonLine;
        }

        public static float NoteHeight(string lead, string text, float w)
        {
            float tw = w - UiTokens.S3 * 2f - UiTokens.S3 - (UiTokens.Control - UiTokens.S2);
            float h = (string.IsNullOrEmpty(lead) ? 0f : UiDraw.Snap(UiTextRules.LineHeight(UiStyle.BodyStrong)) + UiTokens.S1) + UiTextRules.WrappedHeight(text ?? string.Empty, UiStyle.Body, tw, 4);
            return UiDraw.Snap(Math.Max(UiTokens.Control - UiTokens.S2, h) + UiTokens.S3 * 2f);
        }

        /// <summary>A quiet aside on a darker field after its glyph, the first words in the strong cut.</summary>
        public static void Note(UiScene s, UiAt at, UiIcon icon, string lead, string text, float x, float y, float w)
        {
            float h = NoteHeight(lead, text, w);
            UiDraw.Box(s, at, x, y, w, h, UiRole.Field, UiRole.None, UiTokens.RadiusLarge, UiFlags.Decor);
            float tile = UiTokens.Control - UiTokens.S2;
            int t = UiDraw.Tile(s, at, x + UiTokens.S3, y + UiTokens.S3, tile, UiRole.None, false);
            UiDraw.Icon(s, at.In(t), x + UiTokens.S3 + (tile - UiTokens.Icon) / 2f, y + UiTokens.S3 + (tile - UiTokens.Icon) / 2f, UiTokens.Icon, icon, UiRole.None,
                UiFlags.Middle | UiFlags.Centre, true);
            float tx = x + UiTokens.S3 * 2f + tile, tw = w - (tx - x) - UiTokens.S3, ty = y + UiTokens.S3;
            if (!string.IsNullOrEmpty(lead))
            {
                UiDraw.Text(s, at, tx, ty, tw, UiStyle.BodyStrong, UiRole.Text, lead, UiFlags.Truncate);
                ty += UiDraw.Snap(UiTextRules.LineHeight(UiStyle.BodyStrong)) + UiTokens.S1;
            }
            UiDraw.Text(s, at, tx, ty, tw, UiStyle.Body, UiRole.Text2, text, UiFlags.Wrap | UiFlags.Truncate, 4);
        }
    }

    /// <summary>
    /// The command numbers of the work apps' own parts (a block free of the Planner's 1200 to 1213 and every other part's, found by a grep of the
    /// command numbers: 1400 to 1419; the kit's are not unique across parts, so every handler tests the page it belongs to first).
    /// </summary>
    public static class WorkCmd
    {
        public const int Less = 1401, Type = 1402, More = 1403, Search = 1405, Card = 1406, PageTab = 1407, Aside = 1408, Sort = 1409,
            Close = 1410, Locate = 1411, Pick = 1412, Diary = 1413, Day = 1414, NudgeLess = 1415, NudgeMore = 1416, Read = 1417;
    }
}
