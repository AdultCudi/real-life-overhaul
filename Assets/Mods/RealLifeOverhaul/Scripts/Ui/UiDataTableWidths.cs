using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// How a big table shares its width out between its columns, so no column is given less than its words need while another keeps room it does
    /// not use: a shared column (width 0) asks for what its widest cell and its head's longest word need, the columns with a width of their own give
    /// up what they hold above their content when the shared ones cannot be given theirs, and what is left is shared equally as it always was. Only
    /// a table whose shared columns do not all fit in an equal share is laid any differently. Game-free. Cost: one pass over at most
    /// <see cref="MostRows"/> rows of a column, once for each layout, which is made on a change and not each frame.
    /// </summary>
    public static class UiDataTableWidths
    {
        /// <summary>The rows of a column measured: a longer table is judged by its first rows, as the rest scroll in as they are reached.</summary>
        public const int MostRows = 256;

        /// <summary>What a column that draws from its values (a meter, a stepper, a spark, stars, steps, a trend, an action) asks for, px: a bar and its figure.</summary>
        public const float Drawn = 96f;

        /// <summary>The widest a column asks for, px, so one very long cell does not take the room of the others.</summary>
        public const float MostNeed = 360f;

        /// <summary>
        /// What column <paramref name="c"/> needs to show its words whole, px: the widest of its cells (as its kind draws them, after the face or
        /// the tile of a person's or a thing's name) or its head's longest word with the sort's arrow, never more than <see cref="MostNeed"/> and
        /// never less than a grid step of its own (a column of no words, as a meter or a spark, asks for that alone).
        /// </summary>
        public static float Need(UiDataTableModel m, int c)
        {
            UiDataColumn col = m.Columns[c];
            float least = HeadNeed(col.Title, col.Sortable);
            float most = Measured(col.Kind) ? 0f : Drawn;
            int rows = Math.Min(Math.Min(m.RowCount, m.Rows.Length), MostRows);
            for (int r = 0; r < rows; r++)
            {
                string[] cells = m.Rows[r].Cells;
                string words = cells != null && c < cells.Length ? cells[c] : null;
                if (!string.IsNullOrEmpty(words))
                {
                    most = Math.Max(most, Cell(col.Kind, c, words));
                }
            }
            return Math.Max(UiTokens.S8, Math.Min(MostNeed, Math.Max(least, most)));
        }

        // A cell's words and what stands before them, px, in the style its kind draws them in.
        private static float Cell(UiCellKind kind, int c, string words)
        {
            switch (kind)
            {
                case UiCellKind.Person:
                    return UiTokens.S1 + UiTokens.AvatarSmall + UiTokens.S3 + UiTextRules.Width(words, UiStyle.Title) + UiTokens.S1;
                case UiCellKind.Tile:
                    return UiTokens.ControlSmall + UiTokens.S3 + UiTextRules.Width(words, UiStyle.Title) + UiTokens.S1;
                case UiCellKind.Chip:
                    return UiTokens.S2 * 3f + UiTokens.StatusDot + UiTextRules.Width(words, UiStyle.SmallStrong) + UiTokens.S1;
                case UiCellKind.Text:
                case UiCellKind.Figure:
                case UiCellKind.Money:
                case UiCellKind.Date:
                    return UiTextRules.Width(words, c == 0 && kind == UiCellKind.Text ? UiStyle.Title : UiStyle.BodyStrong) + UiTokens.S1;
                default:
                    return 0f;   // a stepper, meter, trend or spark draws from its values and keeps the width its column gives it
            }
        }

        /// <summary>
        /// The least width a column's head needs, px: its title on at most two lines with no word split (the head's own rule), with the sort's
        /// arrow where the column sorts. A column given less shows its title on three lines or breaks a word.
        /// </summary>
        public static float HeadNeed(string title, bool sortable)
        {
            float arrow = sortable ? UiTokens.IconSmall + UiTokens.S1 : 0f;
            float whole = UiDraw.Snap(UiTextRules.Width(title, UiStyle.SectionHeader) + UiTokens.S1 + arrow);
            for (float w = UiDraw.Snap(LongestWord(title) + UiTokens.S1 + arrow); w < whole; w += UiTokens.Grid)
            {
                if (UiTextRules.Lines(title, UiStyle.SectionHeader, w - arrow - UiTokens.S1, 0, out float _) <= 2)
                {
                    return w;
                }
            }
            return whole;
        }

        /// <summary>
        /// The width of a column of its own, px: <paramref name="least"/>, or what its title needs on two lines where a longer translation needs more.
        /// A page that names the width of a column beside shared ones calls it, so a language's title is never put on three lines or split mid-word
        /// because the squeeze below the title's two lines came after the page's choice. Cost: a few text measures, made when the page is built.
        /// </summary>
        public static float OfHead(string title, float least) => Math.Max(least, HeadNeed(title, false));

        private static float LongestWord(string title)
        {
            float most = 0f;
            int start = 0;
            for (int i = 0; title != null && i <= title.Length; i++)
            {
                if (i == title.Length || title[i] == ' ')
                {
                    most = Math.Max(most, UiTextRules.Width(title, start, i, UiStyle.SectionHeader));
                    start = i + 1;
                }
            }
            return most;
        }

        /// <summary>
        /// Takes from the columns with a width of their own (<paramref name="widths"/> where <paramref name="shared"/> is false) up to
        /// <paramref name="deficit"/> px, each only down to its <paramref name="floors"/>, in proportion to what it holds above it. Returns what
        /// was taken in all.
        /// </summary>
        public static float Squeeze(float[] widths, float[] floors, bool[] shared, float deficit)
        {
            float slack = 0f;
            for (int c = 0; c < widths.Length; c++)
            {
                slack += shared[c] ? 0f : Math.Max(0f, widths[c] - floors[c]);
            }
            if (slack <= 0f || deficit <= 0f)
            {
                return 0f;
            }
            float take = Math.Min(deficit, slack), taken = 0f;
            for (int c = 0; c < widths.Length; c++)
            {
                if (shared[c])
                {
                    continue;
                }
                float cut = UiDraw.SnapDown(Math.Max(0f, widths[c] - floors[c]) * take / slack);
                widths[c] -= cut;
                taken += cut;
            }
            return taken;
        }

        /// <summary>Whether a column of this kind is words or figures its cells' widths can be measured from, as against one drawn from values.</summary>
        public static bool Measured(UiCellKind kind) => kind == UiCellKind.Text || kind == UiCellKind.Figure || kind == UiCellKind.Money || kind == UiCellKind.Date
                                                        || kind == UiCellKind.Chip || kind == UiCellKind.Tile || kind == UiCellKind.Person;

        /// <summary>Whether a column of this kind is figures or a chip, which are not cut or wrapped where the words of the other columns can be.</summary>
        public static bool Firm(UiCellKind kind) => kind == UiCellKind.Figure || kind == UiCellKind.Money || kind == UiCellKind.Date || kind == UiCellKind.Chip;

        /// <summary>
        /// Gives each shared column (<paramref name="shared"/> true) its width out of <paramref name="room"/> px: an equal share where every
        /// column's need fits it; else the columns that need more take their need and the rest share what is left equally; and where the needs
        /// together are more than the room, the columns of figures (<paramref name="firm"/>) keep their need and the columns of words share what is
        /// left in proportion to theirs (all in proportion where even the figures do not fit).
        /// </summary>
        public static void Fill(float[] need, bool[] shared, bool[] firm, float room, float[] into)
        {
            int count = 0;
            float sum = 0f;
            for (int c = 0; c < need.Length; c++)
            {
                if (shared[c])
                {
                    count++;
                    sum += need[c];
                }
            }
            if (count == 0)
            {
                return;
            }
            if (sum >= room)
            {
                float figures = 0f, words = 0f;
                for (int c = 0; c < need.Length; c++)
                {
                    figures += shared[c] && firm[c] ? UiDraw.Snap(need[c]) : 0f;
                    words += shared[c] && !firm[c] ? need[c] : 0f;
                }
                bool keep = figures < room && words > 0f;
                for (int c = 0; c < need.Length; c++)
                {
                    if (shared[c])
                    {
                        into[c] = keep ? (firm[c] ? UiDraw.Snap(need[c]) : UiDraw.SnapDown((room - figures) * need[c] / words)) : UiDraw.SnapDown(room * need[c] / sum);
                    }
                }
                return;
            }
            var held = new bool[need.Length];
            float level;
            while (true)
            {
                int free = 0;
                float taken = 0f;
                for (int c = 0; c < need.Length; c++)
                {
                    free += shared[c] && !held[c] ? 1 : 0;
                    taken += shared[c] && held[c] ? need[c] : 0f;
                }
                level = free > 0 ? (room - taken) / free : 0f;
                bool more = false;
                for (int c = 0; c < need.Length; c++)
                {
                    if (shared[c] && !held[c] && need[c] > level)
                    {
                        held[c] = true;
                        more = true;
                    }
                }
                if (!more)
                {
                    break;
                }
            }
            level = UiDraw.SnapDown(level);
            for (int c = 0; c < need.Length; c++)
            {
                if (shared[c])
                {
                    into[c] = held[c] ? UiDraw.Snap(need[c]) : level;
                }
            }
        }
    }
}
