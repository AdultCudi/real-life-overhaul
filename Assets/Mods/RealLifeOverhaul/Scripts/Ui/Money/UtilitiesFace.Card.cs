using System;

namespace RealLifeOverhaul.Ui
{
    public static partial class UtilitiesFace
    {
        private const float StepBox = 160f;      // px: the figure between a stepper's minus and plus, at least
        private const float StepLabel = 0.34f;   // of a card's width, a step's name
        private const int SubLines = 4;          // the words under a card's title, at most

        /// <summary>
        /// A card of facts and what to do about them, on its band: a title with its state chip, a line under it, the lines
        /// (a label and its value, or a sentence with its tick), the steps (an amount between a minus and a plus, with what
        /// it means under it), a switch, and the buttons at the foot, the main one last. What does not fit the height given
        /// scrolls between the title and the buttons (<see cref="UiPaneRows"/>), never spilled and never left out; only a card
        /// with no room for even a line says how many it left out (<see cref="UiFactCard.LeaveOut"/>). Returns the height the
        /// card takes; draws nothing when <paramref name="draw"/> is false.
        /// </summary>
        internal static float Card(UiScene s, UiAt at, UtilitiesCard c, float x, float y, float w, float limit, int switchCommand, int lessCommand, int moreCommand,
            IUiKeys keys, bool band, bool draw)
        {
            float pad = band ? UiTokens.S4 : 0f;
            float x0 = x + pad, iw = w - pad * 2f;
            UiAt on = at;
            int box = -1;
            if (draw && band)
            {
                box = UiDraw.Box(s, at, x, y, w, UiDraw.SnapDown(Math.Min(limit, CardHeight(c, w, keys, band))), UiRole.Band, UiRole.None, UiTokens.RadiusLarge, UiFlags.Decor);
                on = at.In(box);
            }
            float actionsH = ActionsHeight(c.Actions, iw, keys);
            float foot = y + UiDraw.SnapDown(Math.Max(0f, limit)) - pad - actionsH;
            float cy = y + pad;
            if (!string.IsNullOrEmpty(c.Title))
            {
                float chip = string.IsNullOrEmpty(c.Chip) ? 0f : ChipWidth(c.Chip);
                if (draw)
                {
                    UiDraw.TextMiddle(s, on, x0, cy, UiTokens.S8, iw - (chip > 0f ? chip + UiTokens.S3 : 0f), c.Heading ? UiStyle.SectionHeader : UiStyle.Number, UiRole.Text, c.Title,
                        c.Heading ? UiFlags.Label | UiFlags.Truncate : UiFlags.Truncate);
                    if (chip > 0f)
                    {
                        UiDraw.Chip(s, on, x0 + iw - chip, cy + (UiTokens.S8 - UiTokens.Badge - UiTokens.S1) / 2f, c.Chip, c.ChipTone, chip);
                    }
                }
                cy += UiTokens.S8;
            }
            if (!string.IsNullOrEmpty(c.Sub))
            {
                if (draw)
                {
                    if (SubWraps(c, iw))
                    {
                        UiDraw.Text(s, on, x0, cy, iw, UiStyle.Body, UiRole.Text2, c.Sub, UiFlags.Wrap, SubLines);
                    }
                    else
                    {
                        UiDraw.TextMiddle(s, on, x0, cy, UiTokens.PairRow, iw, UiStyle.Body, UiRole.Text2, c.Sub, UiFlags.Truncate);
                    }
                }
                cy += SubHeight(c, iw);
            }
            cy += UiTokens.S2;
            float need = Body(s, on, c, x0, cy, iw, switchCommand, lessCommand, moreCommand, false), gap = c.Actions.Length > 0 ? UiTokens.S3 : 0f;
            // The gap after a last line is not needed, and a card in its own box may come a little nearer to its lower edge before it scrolls for a few pixels.
            bool lineLast = c.Lines.Length > 0 && c.Steps.Length == 0 && (c.SwitchFirst || string.IsNullOrEmpty(c.SwitchLabel));
            float slack = band ? pad - UiTokens.S2 : 0f;
            if (cy + need + gap - (lineLast ? UiTokens.S1 : 0f) > foot + slack)
            {
                if (draw)
                {
                    float view = UiDraw.SnapDown(foot + (gap > 0f ? -gap : slack) - cy);
                    if (view < UiTokens.S8)
                    {
                        UiFactCard.LeaveOut(c.Title, c.Lines.Length + c.Steps.Length, need);
                    }
                    else
                    {
                        // The last cash movements of the Banks page stood as two of six beside a tall account card, the rest dropped without a word.
                        float within = UiPaneRows.WidthIn(iw), content = Body(s, on, c, 0f, 0f, within, switchCommand, lessCommand, moreCommand, false);
                        UiPaneRows.Pane pane = UiPaneRows.Open(s, on, c.Title, x0, cy, iw, view, content);
                        Body(s, pane.At, c, UiTokens.S2, 0f, within, switchCommand, lessCommand, moreCommand, true);
                        UiPaneRows.Close(s, on, pane);
                    }
                    if (c.Actions.Length > 0)
                    {
                        Actions(s, on, c.Actions, x0, foot, iw, keys);
                    }
                }
                return limit;
            }
            cy += Body(s, on, c, x0, cy, iw, switchCommand, lessCommand, moreCommand, draw);
            if (c.Actions.Length > 0)
            {
                float ay = cy + UiTokens.S3;
                if (draw)
                {
                    Actions(s, on, c.Actions, x0, ay, iw, keys);
                }
                cy = ay + actionsH;
            }
            return Math.Min(limit, UiDraw.Snap(cy - y + pad));
        }

        // What stands between a card's title and its buttons, from y down: the switch where it comes first, the lines, the steps, the switch; returns the height it all takes.
        private static float Body(UiScene s, UiAt at, UtilitiesCard c, float x, float y, float w, int switchCommand, int lessCommand, int moreCommand, bool draw)
        {
            float cy = y;
            bool hasSwitch = !string.IsNullOrEmpty(c.SwitchLabel);
            for (int part = 0; part < 2; part++)
            {
                if (hasSwitch && c.SwitchFirst == (part == 0))
                {
                    if (draw)
                    {
                        SwitchRow(s, at, c, x, cy, w, switchCommand);
                    }
                    cy += UiTokens.Control;
                }
                for (int i = 0; part == 0 && i < c.Lines.Length; i++)
                {
                    if (draw)
                    {
                        Line(s, at, c.Lines[i], x, cy, w);
                    }
                    cy += LineHeight(c.Lines[i], w) + UiTokens.S1;
                }
                for (int i = 0; part == 0 && i < c.Steps.Length; i++)
                {
                    if (draw)
                    {
                        Step(s, at, c.Steps[i], i, x, cy, w, lessCommand, moreCommand);
                    }
                    cy += StepHeight(c.Steps[i], w);
                }
            }
            return cy - y;
        }

        private static void SwitchRow(UiScene s, UiAt at, UtilitiesCard c, float x, float y, float w, int switchCommand)
        {
            UiDraw.TextMiddle(s, at, x, y, UiTokens.Control, w - UiTokens.S16 * 2f, UiStyle.Body, UiRole.Text2, c.SwitchLabel, UiFlags.Label | UiFlags.Truncate);
            UiDraw.Switch(s, at, x, y, w, c.SwitchOn, null, switchCommand, 0, c.SwitchDisabled);
        }

        /// <summary>The height a card takes at a width with everything it holds.</summary>
        internal static float CardHeight(UtilitiesCard c, float w, IUiKeys keys, bool band)
        {
            float pad = band ? UiTokens.S4 : 0f, iw = w - pad * 2f;
            float cy = pad;
            cy += string.IsNullOrEmpty(c.Title) ? 0f : UiTokens.S8;
            cy += SubHeight(c, iw);
            cy += UiTokens.S2;
            for (int i = 0; i < c.Lines.Length; i++)
            {
                cy += LineHeight(c.Lines[i], iw) + UiTokens.S1;
            }
            for (int i = 0; i < c.Steps.Length; i++)
            {
                cy += StepHeight(c.Steps[i], iw);
            }
            cy += string.IsNullOrEmpty(c.SwitchLabel) ? 0f : UiTokens.Control;
            cy += c.Actions.Length > 0 ? UiTokens.S3 + ActionsHeight(c.Actions, iw, keys) : 0f;
            return UiDraw.Snap(cy + pad);
        }

        // The words under a card's title: a row, or as high as they are wrapped. What became of a line put out to tender is two sentences, which one row cut
        // before its price and the day.
        private static bool SubWraps(UtilitiesCard c, float w) => UiTextRules.Width(c.Sub, UiStyle.Body) > w;

        private static float SubHeight(UtilitiesCard c, float w) => string.IsNullOrEmpty(c.Sub) ? 0f
            : SubWraps(c, w) ? UiDraw.Snap(UiTextRules.WrappedHeight(c.Sub, UiStyle.Body, w, SubLines)) + UiTokens.S1 : UiTokens.PairRow;

        internal static float ChipWidth(string words) => UiDraw.Snap(UiTokens.S2 * 3f + UiTokens.StatusDot + UiTextRules.Width(words, UiStyle.SmallStrong) + UiTokens.S1);

        // Whether a value is too long for its place at the right of its label (a leased line with the one that follows it, a carrier's quote): it stands under the label then,
        // wrapped, where the row cut its end off. So does one that leaves its label too little room.
        private static bool Under(UtilitiesLine l, float w)
        {
            if (string.IsNullOrEmpty(l.Value))
            {
                return false;
            }
            float value = UiTextRules.Width(l.Value, UiStyle.Body) + UiTokens.S1;
            return value > UiDraw.SnapDown(w * UiDraw.ValuePart) || UiTextRules.Width(l.Label, UiStyle.Body) + UiTokens.S3 + value > w;
        }

        // A line's height: a row of a label and its value, or a sentence wrapped to four lines at most.
        internal static float LineHeight(UtilitiesLine l, float w)
        {
            if (l.Label != null)
            {
                return UiTokens.PairRow + (Under(l, w) ? UiDraw.Snap(UiTextRules.WrappedHeight(l.Value, UiStyle.Body, w, 3)) + UiTokens.S1 : 0f);
            }
            float room = w - (l.Check ? UiTokens.Icon + UiTokens.S2 : 0f);
            return UiDraw.Snap(UiTextRules.WrappedHeight(l.Value ?? string.Empty, UiStyle.Body, room, 4)) + UiTokens.S1;
        }

        internal static void Line(UiScene s, UiAt at, UtilitiesLine l, float x, float y, float w)
        {
            if (l.Label != null)
            {
                UiRole ink = l.Ink == UiRole.None ? UiRole.Text : l.Ink;
                bool under = Under(l, w);
                UiDraw.InfoRow(s, at, x, y, w, l.Label, under ? null : l.Value, false, -1, 0, ink);
                if (under)
                {
                    UiDraw.Text(s, at, x, y + UiTokens.PairRow, w, UiStyle.Body, ink, l.Value, UiFlags.Wrap | UiFlags.Label, 3);
                }
                return;
            }
            float tx = x;
            if (l.Check)
            {
                UiDraw.Icon(s, at, x, y + UiTokens.S1, UiTokens.Icon, l.Met ? UiIcon.Check : UiIcon.Warning, UiRole.None, UiFlags.None, true);
                tx = x + UiTokens.Icon + UiTokens.S2;
            }
            UiDraw.Text(s, at, tx, y + UiTokens.S1, w - (tx - x), UiStyle.Body, l.Ink == UiRole.None ? UiRole.Text2 : l.Ink, l.Value, UiFlags.Wrap | UiFlags.Label, 4);
        }

        private static float StepHeight(UtilitiesStep step, float w)
        {
            float hint = string.IsNullOrEmpty(step.Hint) ? 0f : UiDraw.Snap(UiTextRules.WrappedHeight(step.Hint, UiStyle.Small, w, 2)) + UiTokens.S1;
            return UiTokens.Control + hint + UiTokens.S3;
        }

        // An amount: its name at the left, the minus, the figure and the plus at the right, what the figure means under them.
        private static void Step(UiScene s, UiAt at, UtilitiesStep step, int index, float x, float y, float w, int lessCommand, int moreCommand)
        {
            float lw = Math.Max(UiDraw.SnapDown(w * StepLabel), Math.Min(UiDraw.SnapDown(w * 0.5f), UiDraw.Snap(UiTextRules.Width(step.Label ?? string.Empty, UiStyle.Body)) + UiTokens.S3));
            UiDraw.TextMiddle(s, at, x, y, UiTokens.Control, lw - UiTokens.S2, UiStyle.Body, UiRole.Text, step.Label, UiFlags.Label | UiFlags.Truncate);
            float cx = x + lw, cw = w - lw, b = UiDraw.StepButton, by = y + (UiTokens.Control - b) / 2f;
            if (step.TypeCommand != 0)
            {
                // A figure that is typed too: the kit's stepper, with its caret.
                UiDraw.Stepper(s, at, cx, y, cw, step.Value, step.CanLess, step.CanMore, lessCommand, step.TypeCommand, moreCommand, step.TypeArg, false);
                if (!string.IsNullOrEmpty(step.Hint))
                {
                    UiDraw.Text(s, at, x, y + UiTokens.Control + UiTokens.S1, w, UiStyle.Small, UiRole.Text2, step.Hint, UiFlags.Wrap | UiFlags.Label, 2);
                }
                return;
            }
            Square(s, at, cx, by, b, UiIcon.Minus, lessCommand, index, !step.CanLess);
            Square(s, at, cx + cw - b, by, b, UiIcon.Plus, moreCommand, index, !step.CanMore);
            float fx = cx + b + UiTokens.S2, fw = cw - (b + UiTokens.S2) * 2f;
            int field = UiDraw.Box(s, at, fx, y, fw, UiTokens.Control, UiRole.Field, UiRole.None, UiTokens.RadiusLarge);
            UiDraw.TextMiddle(s, at.In(field), fx + UiTokens.S2, y, UiTokens.Control, fw - UiTokens.S4, UiStyle.BodyStrong, UiRole.Text, step.Value, UiFlags.Centre | UiFlags.Truncate);
            if (!string.IsNullOrEmpty(step.Hint))
            {
                UiDraw.Text(s, at, x, y + UiTokens.Control + UiTokens.S1, w, UiStyle.Small, UiRole.Text2, step.Hint, UiFlags.Wrap | UiFlags.Label, 2);
            }
        }

        // A square button with a glyph on its slate tile, greyed and never pressable at the end of its range.
        private static void Square(UiScene s, UiAt at, float x, float y, float size, UiIcon icon, int command, int arg, bool disabled)
        {
            int face = UiDraw.Box(s, at, x, y, size, size, UiRole.Tile, UiRole.None, UiTokens.RadiusLarge, UiFlags.Middle | (disabled ? UiFlags.Disabled : UiFlags.None));
            float g = UiTokens.Icon;
            UiDraw.Icon(s, at.In(face), x + (size - g) / 2f, y + (size - g) / 2f, g, icon, disabled ? UiRole.Muted : UiRole.AccentText,
                UiFlags.Middle | UiFlags.Centre | (disabled ? UiFlags.Disabled : UiFlags.None));
            UiDraw.Node(s, at, x, y, size, size, command, arg, face, disabled);
        }

        // The buttons in rows from the right, the last the main one; a row that does not fit the width wraps under.
        private static float ActionsHeight(UiActionModel[] actions, float w, IUiKeys keys)
        {
            if (actions.Length == 0)
            {
                return 0f;
            }
            int rows = 1;
            float used = 0f;
            for (int i = 0; i < actions.Length; i++)
            {
                float bw = UiDraw.ButtonWidth(actions[i].Kind, actions[i].Label, actions[i].Icon, actions[i].Key, keys);
                if (used > 0f && used + bw > w)
                {
                    rows++;
                    used = 0f;
                }
                used += bw + UiTokens.S3;
            }
            return rows * UiTokens.Control + (rows - 1) * UiTokens.S2;
        }

        private static void Actions(UiScene s, UiAt at, UiActionModel[] actions, float x, float y, float w, IUiKeys keys)
        {
            float right = x + w, ry = y;
            for (int i = actions.Length - 1; i >= 0; i--)
            {
                ref UiActionModel a = ref actions[i];
                float bw = Math.Min(w, UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys));
                if (right - bw < x)
                {
                    right = x + w;
                    ry += UiTokens.Control + UiTokens.S2;
                }
                right -= bw;
                UiDraw.Button(s, at, right, ry, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, a.Key, keys, a.Command, a.Arg, a.Disabled);
                right -= UiTokens.S3;
            }
        }
    }
}
