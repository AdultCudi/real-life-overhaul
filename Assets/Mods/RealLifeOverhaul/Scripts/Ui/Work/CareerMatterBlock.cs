using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The office matter on My job: what happened in full over the two answers, each answer's button with what it may bring and cost in plain words under it, and the list of the last
    /// few matters settled with what came of each. Every part is the kit's own (a quiet note, buttons, a section head, text); nothing is drawn in a colour of its own. Game-free.
    /// </summary>
    public static class CareerMatterBlock
    {
        private const int StoryLines = 4, BringLines = 4, ResultLines = 3;

        /// <summary>The height the matter takes in a width: its note, then the two answers side by side.</summary>
        public static float Height(CareerMatter m, float cw)
        {
            float col = Column(cw);
            return WorkPanel.NoteHeight(m.Title, m.Story, cw) + UiTokens.S2 + Answers(m, col) + UiTokens.S3;
        }

        /// <summary>Lays the matter at y and returns its height.</summary>
        public static float Lay(UiScene s, UiAt at, CareerMatter m, float x, float y, float cw, IUiKeys keys)
        {
            float top = y;
            WorkPanel.Note(s, at, UiIcon.Warning, m.Title, m.Story, x, y, cw);
            y += WorkPanel.NoteHeight(m.Title, m.Story, cw) + UiTokens.S2;
            float col = Column(cw), h = Answers(m, col);
            for (int i = 0; i < 2; i++)
            {
                float cx = x + i * (col + UiTokens.S3);
                UiActionModel a = m.Buttons[i];
                if (a.Label != null)
                {
                    float bw = Math.Min(col, UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, UiAction.Count, keys));
                    UiDraw.Button(s, at, cx, y, bw, UiTokens.Control, a.Kind, a.Label, a.Icon, UiAction.Count, keys, a.Command, a.Arg, a.Disabled);
                }
                UiDraw.Text(s, at, cx, y + UiTokens.Control + UiTokens.S1, col, UiStyle.Body, UiRole.Text2, m.Brings[i], UiFlags.Wrap | UiFlags.Truncate, BringLines);
            }
            return y + h + UiTokens.S3 - top;
        }

        // Each answer's column: half the width less the gap between.
        private static float Column(float cw) => UiDraw.SnapDown((cw - UiTokens.S3) / 2f);

        // The answers' height: a button and the longer of the two texts under them.
        private static float Answers(CareerMatter m, float col)
        {
            float one = UiTextRules.WrappedHeight(m.Brings[0] ?? string.Empty, UiStyle.Body, col, BringLines);
            float text = Math.Max(one, UiTextRules.WrappedHeight(m.Brings[1] ?? string.Empty, UiStyle.Body, col, BringLines));
            return UiTokens.Control + UiTokens.S1 + text;
        }

        /// <summary>The height of one line of the list of settled matters.</summary>
        public static float RowHeight(CareerOutcome o, float cw)
        {
            float result = UiTextRules.WrappedHeight(o.Result ?? string.Empty, UiStyle.Body, cw - UiTokens.StatusDot - UiTokens.S2, ResultLines);
            return UiDraw.Snap(UiTextRules.LineHeight(UiStyle.BodyStrong)) + UiTokens.S1 + result + UiTokens.S2;
        }

        /// <summary>The list of the last few matters settled, as far as the room to <paramref name="bottom"/> goes; returns the height used.</summary>
        public static float LayRecent(UiScene s, UiAt at, List<CareerOutcome> list, string title, float x, float y, float cw, float bottom)
        {
            float top = y;
            y += WorkPanel.SectionHead(s, at, x, y, cw, title, list.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            for (int i = 0; i < list.Count; i++)
            {
                CareerOutcome o = list[i];
                float h = RowHeight(o, cw);
                if (y + h > bottom + 0.5f)
                {
                    break;
                }
                float lead = UiTokens.StatusDot + UiTokens.S2, line = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.BodyStrong));
                UiDraw.Circle(s, at, x, y + (line - UiTokens.StatusDot) / 2f, UiTokens.StatusDot, UiTokens.StatusDot, o.Tone, UiFlags.Middle);
                UiDraw.Text(s, at, x + lead, y, cw - lead, UiStyle.BodyStrong, UiRole.Text, o.Day + ", " + o.Title + ": " + o.Choice, UiFlags.Truncate);
                UiDraw.Text(s, at, x + lead, y + line + UiTokens.S1, cw - lead, UiStyle.Body, UiRole.Text2, o.Result, UiFlags.Wrap | UiFlags.Truncate, ResultLines);
                y += h;
            }
            return y - top + UiTokens.S3;
        }
    }
}
