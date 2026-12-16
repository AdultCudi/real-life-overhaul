using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// What a card holds when it outgrows its room: a scroll region under the card's title and above its buttons, moved by the wheel, a drag, the keys and
    /// the pad, its offset held by the host (<see cref="UiPanes"/>) as a card of facts' lines are (<see cref="UiFactCard"/>). The controls in it are the rows
    /// of one list: those that stand level are one row, left and right go along it, and up and down keep to the same place in the next, so a stepper's plus
    /// leads to the plus below it and the host scrolls the row into view. Game-free. Cost: a pass over the card's own targets at a layout.
    /// </summary>
    public static class UiPaneRows
    {
        /// <summary>One open region: what is laid between <see cref="Open"/> and <see cref="Close"/> stands in it, from its own top left.</summary>
        public struct Pane
        {
            public UiAt At;          // where its content is laid: x from UiTokens.S2, y from 0
            public float W;          // the width its content has: the thumb takes the rest
            public short Clip;
            public int Number;       // as the scene's panes count it, from 1
            internal int From;       // the targets laid before it
            internal float X, Y, View, Offset;
        }

        /// <summary>Opens the region over a room; <paramref name="content"/> is the height of what it will hold at <see cref="WidthIn"/>.</summary>
        public static Pane Open(UiScene s, UiAt on, string key, float x, float y, float w, float view, float content)
        {
            var p = new Pane { W = WidthIn(w), X = x, Y = y, View = view, From = s.NodeCount };
            p.Number = s.Panes.Lay(key, out float offset);
            p.Offset = Math.Max(0f, Math.Min(offset, Math.Max(0f, content - view)));
            s.Panes.Set(p.Number, p.Offset);
            p.Clip = s.AddClip(x - UiTokens.S2, y, w + UiTokens.S4, view, p.Offset);   // a control's face reaches a little past its row
            s.Clips[p.Clip].ContentHeight = content;
            s.Clips[p.Clip].Pane = p.Number;
            p.At = new UiAt { Parent = -1, Clip = p.Clip, Layer = on.Layer, Order = -1, Region = on.Region };
            return p;
        }

        /// <summary>The width what scrolls has beside its thumb.</summary>
        public static float WidthIn(float w) => w - UiTokens.S3;

        /// <summary>Ends the region: its controls become its list's rows (or the lines themselves its one stop, where it holds none), and its thumb is drawn.</summary>
        public static void Close(UiScene s, UiAt on, in Pane p)
        {
            if (s.NodeCount == p.From)
            {
                short list = s.AddList(1, 0, 1, p.Clip, -1);
                UiDraw.Node(s, p.At, UiTokens.S2, p.Offset, p.W, p.View, UiFactCard.PaneStop, p.Number, -1, false, list, 0);   // moves with the scroll: it is always what the card shows
            }
            else
            {
                Rows(s, p.Clip, p.From);
            }
            UiDraw.ScrollThumb(s, on, p.X + p.W + UiTokens.S1, p.Y, p.View, p.Offset, s.Clips[p.Clip].ContentHeight);
        }

        /// <summary>Makes the targets laid since <paramref name="from"/> in a region the rows of one list, linked as the class says.</summary>
        public static void Rows(UiScene s, short clip, int from)
        {
            short list = s.AddList(1, 0, 1, clip, -1);
            int row = 0, start = from, above = -1, aboveEnd = -1;
            while (start < s.NodeCount)
            {
                int end = start + 1;
                float bottom = s.Nodes[start].Y + s.Nodes[start].H;
                while (end < s.NodeCount && s.Nodes[end].Y < bottom - 0.5f)
                {
                    bottom = Math.Max(bottom, s.Nodes[end].Y + s.Nodes[end].H);
                    end++;
                }
                Level(s, start, end, list, row++);
                if (above >= 0)
                {
                    Between(s, above, aboveEnd, start, end);
                }
                above = start;
                aboveEnd = end;
                start = end;
            }
            s.Lists[list].Count = Math.Max(1, row);
            s.Lists[list].Shown = Math.Max(1, row);
        }

        // One row: its targets share the list's index and are linked along it; a greyed one is passed over.
        private static void Level(UiScene s, int start, int end, short list, int row)
        {
            int last = -1;
            for (int i = start; i < end; i++)
            {
                s.Nodes[i].List = list;
                s.Nodes[i].Index = row;
                if (s.Nodes[i].Disabled)
                {
                    continue;
                }
                if (last >= 0)
                {
                    s.Nodes[i].Left = last;
                    s.Nodes[last].Right = i;
                }
                last = i;
            }
        }

        // Two rows, one under the other: down from each target of the upper goes to the same place in the lower, up the other way.
        private static void Between(UiScene s, int above, int aboveEnd, int below, int belowEnd)
        {
            for (int i = above; i < aboveEnd; i++)
            {
                s.Nodes[i].Down = s.Nodes[i].Disabled ? -1 : Place(s, i - above, below, belowEnd);
            }
            for (int i = below; i < belowEnd; i++)
            {
                s.Nodes[i].Up = s.Nodes[i].Disabled ? -1 : Place(s, i - below, above, aboveEnd);
            }
        }

        // The target at a place of a row, or the nearest one to it that is not greyed; -1 where the whole row is.
        private static int Place(UiScene s, int at, int start, int end)
        {
            int best = -1;
            for (int i = start; i < end; i++)
            {
                if (!s.Nodes[i].Disabled && (best < 0 || Math.Abs(i - start - at) < Math.Abs(best - start - at)))
                {
                    best = i;
                }
            }
            return best;
        }
    }
}
