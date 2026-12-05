using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>One notice: its kind's glyph, what happened, a line more, and how long ago.</summary>
    public struct UiNotice
    {
        public UiIcon Icon;       // the kind's one glyph, in its own colour (UiIconTints)
        public string Header;
        public string Body;       // the rest of it; null when the header says it all
        public string Age;        // "Day 412, 14:32", as the game stamps it; null for none
    }

    /// <summary>The notice cards the game is showing now, newest last, where its own stack stands.</summary>
    public sealed class UiNoticeCardsModel
    {
        public UiNotice[] Cards = new UiNotice[0];
        public int CardCount;
        public string More;               // "5 more, open the list" under the cards while more notices wait than are drawn: a button that opens the list; null for none
        public float Top = UiTokens.S4;   // px: where the game's stack starts (the mod's panels push it down)
        public float AvoidX, AvoidY, AvoidW, AvoidH;   // px of the layout: the mod's minimap card, kept clear of; 0 wide for none
    }

    /// <summary>The notice list: every notice the game kept, newest first, with Clear all.</summary>
    public sealed class UiNoticeListModel
    {
        public string Title;
        public UiNotice[] Rows = new UiNotice[0];
        public int RowCount;
        public int First;                 // the first row in view
        public int Shown;                 // set by the layout: how many rows the room held from First, for the paging keys
        public int MaxFirst;              // set by the layout: the last first row that still fills the room, so the end of the list shows whole rows
        public string Empty;             // the sentence when there are none
        public string ClearLabel;
        public bool CanClear;
        public UiPrompt[] Prompts = new UiPrompt[0];
        public int PromptCount;
    }

    /// <summary>
    /// The rules of the game's toast stack the kit draws cards over, game-free so EconomyCheck holds them: which entry of the stack is a
    /// toast, which entry a card's press runs, and what the once-a-session line may call a pass. Cost: a few comparisons.
    /// </summary>
    public static class UiNoticeRules
    {
        /// <summary>An entry of the stack is a toast when it is switched on and has the game's Text child; a template or another mod's own child is not.</summary>
        public static bool IsToast(bool standing, bool hasText) => standing && hasText;

        /// <summary>The entry a press runs: a card's number, as drawn, when the command is a card's and the entry is still there; else -1.</summary>
        public static int EntryFor(int command, int arg, int entries) => command == UiNotices.CardCommand && arg >= 0 && arg < entries ? arg : -1;

        /// <summary>Why the cards are not what the once-a-session line should call a pass (null when they are): drawn, and every toast's own entry unseen.</summary>
        public static string Wrong(int toasts, int hidden, int drawn, bool showing)
        {
            if (!showing)
            {
                return "the kit's cards are not showing";
            }
            if (toasts <= 0 || drawn <= 0)
            {
                return "no card was drawn for the " + toasts + " toast(s)";
            }
            if (hidden < toasts)
            {
                return "the game's own entry is still seen in " + (toasts - hidden) + " of " + toasts + " toast(s)";
            }
            return null;
        }
    }

    /// <summary>One toast the cards hold: what it says, how long it still has to show, and what a press on it runs.</summary>
    public sealed class UiNoticeSlot
    {
        public int Id;                    // the game's entry it was made from
        public float Left;                // seconds of showing still to run; it runs only while the card is one of those drawn and the pointer is not over the stack
        public UiNotice Card;
        public Action Click;              // the click the sender gave the game's entry
        public object Entry;              // the game's entry while it stands, to press its own button
    }

    /// <summary>
    /// The timing of the cards, game-free so EconomyCheck holds it. The game shows a toast for the seconds its sender asked and takes it away
    /// whether or not it was read, so a burst (midnight's bills, a night's news) went by with only the newest three drawn and the older ones timing out
    /// behind them. Here each toast waits its turn in the order it came, is drawn for long enough to read (<see cref="Hold"/>), keeps its
    /// time while the pointer is over the stack, and the cards past the few drawn are folded into one row that opens the list. Cost: a few
    /// comparisons a look, four looks a second while a toast stands.
    /// </summary>
    public static class UiNoticeQueue
    {
        public const float LeastHold = 3f;        // seconds: the least any toast is drawn
        public const float MostHold = 20f;        // seconds: the most a long text is held for
        public const float PerLetter = 0.05f;     // seconds a letter adds, as a person reads (about twenty letters a second is quick)
        public const int MostWaiting = 6;         // toasts waiting behind the cards drawn; older ones past it are only in the list

        /// <summary>How long a toast is drawn: what its sender asked, or long enough to read its words, whichever is longer, never past <see cref="MostHold"/>.</summary>
        public static float Hold(float asked, int letters) => Math.Min(MostHold, Math.Max(asked, LeastHold + Math.Max(0, letters) * PerLetter));

        /// <summary>
        /// Time passes by <paramref name="seconds"/>: the first <paramref name="drawn"/> toasts, the ones on show, lose it unless the pointer is over
        /// the stack, and a toast whose time is used goes. True when any went.
        /// </summary>
        public static bool Tick(System.Collections.Generic.List<UiNoticeSlot> slots, float seconds, bool paused, int drawn)
        {
            bool gone = false;
            for (int i = 0; i < slots.Count && i < drawn;)
            {
                if (!paused)
                {
                    slots[i].Left -= seconds;
                }
                if (slots[i].Left <= 0f)
                {
                    slots.RemoveAt(i);
                    gone = true;
                    continue;
                }
                i++;
            }
            return gone;
        }

        /// <summary>The oldest of those waiting go beyond <see cref="MostWaiting"/>: how many were folded into the list this look.</summary>
        public static int Fold(System.Collections.Generic.List<UiNoticeSlot> slots, int drawn)
        {
            int folded = 0;
            while (slots.Count - drawn > MostWaiting)
            {
                slots.RemoveAt(drawn);
                folded++;
            }
            return folded;
        }
    }

    /// <summary>
    /// The game's notices in the kit's parts. The cards: slate cards where the game's stack sits at the top right, each
    /// with its kind's glyph on a tile in its own colour, the header in the title's style with its age at the right in the
    /// quiet grey, the rest whole in up to six lines; three at once stand S2 apart. They take no key (a toast never steals
    /// the player's walk): the pointer presses one, which runs the game's own entry. The list: a panel rising from the
    /// status bar's alerts pill at the bottom right, its title strip, the notices as rows of glyph, header, one line and
    /// age (the wheel and the tab keys move it, as the game's list takes no press), Clear all as its second action (P), and
    /// a sentence when there are none. Commands: <see cref="CardCommand"/> and <see cref="ClearCommand"/>. Game-free.
    /// Cost: a layout a change.
    /// </summary>
    public static class UiNotices
    {
        public const int CardCommand = 1, ClearCommand = 3, MoreCommand = 4;   // the last is the row under the cards that opens the list
        public const int MostCards = 3;           // cards at once: the game's stack shows a few, the rest wait their turn (UiNoticeQueue)
        public const float CardWidth = 400f;      // px
        public const float ListWidth = 440f;      // px: as the info panel and All apps
        // A notice of the mod's holds 240 characters at most (NoticeCheck): six lines of a card. A card of lines (an outing's: what it cost, what changed and how far
        // each figure is from its next step, in any language) takes up to this many, and only a body longer than that ends at a whole word.
        public const int BodyLines = 18;
        private const float Glyph = 40f;          // px: a card's tile
        private const float RowTile = 32f;        // px: a row's tile

        /// <summary>The cards over the world, no status bar of their own: whatever stands under them keeps its own.</summary>
        public static void LayCards(UiScene s, UiNoticeCardsModel m, UiFrame frame, bool dark, IUiKeys keys)
        {
            s.Begin("notices", frame.Width, frame.Height, dark);
            s.Pointer = true;   // the keys stay the player's: a card is pressed by pointing
            s.Floats = true;
            int from = Math.Max(0, m.CardCount - MostCards);
            StackBox(m, frame, out float x, out float y, out _, out _);
            for (int i = from; i < m.CardCount; i++)
            {
                y += Card(s, ref m.Cards[i], i, x, y) + UiTokens.S2;
            }
            if (!string.IsNullOrEmpty(m.More))
            {
                // The toasts that wait come forward as these go; the row says how many, and a press opens the list, where every one of them stands.
                float bw = Math.Min(CardWidth, UiDraw.ButtonWidth(UiButtonKind.Secondary, m.More, UiIcon.Bell, UiAction.Count, keys));
                UiDraw.Button(s, UiAt.Screen, x + CardWidth - bw, y, bw, UiTokens.Control, UiButtonKind.Secondary, m.More, UiIcon.Bell, UiAction.Count, keys, MoreCommand, 0);
            }
        }

        /// <summary>Where the stack of cards stands, px of the layout: at the top right under the game's stack top, off the minimap's card; 0 high for none.</summary>
        public static void StackBox(UiNoticeCardsModel m, UiFrame frame, out float x, out float y, out float w, out float h)
        {
            int from = Math.Max(0, m.CardCount - MostCards);
            y = UiDraw.Snap(m.Top);
            x = UiDraw.SnapDown(frame.Width - UiTokens.S4 - CardWidth);
            w = CardWidth;
            h = StackHeight(m, from);
            UiHudRules.Clear(ref x, ref y, w, h, frame.Width, m.AvoidX, m.AvoidY, m.AvoidW, m.AvoidH);
        }

        // The cards shown, the steps between them included: what the stack covers, to keep it off the minimap's card.
        private static float StackHeight(UiNoticeCardsModel m, int from)
        {
            float h = 0f;
            for (int i = from; i < m.CardCount; i++)
            {
                h += CardHeight(ref m.Cards[i]) + (i > from ? UiTokens.S2 : 0f);
            }
            return string.IsNullOrEmpty(m.More) ? h : h + UiTokens.S2 + UiTokens.Control;
        }

        /// <summary>A card's height for its words.</summary>
        public static float CardHeight(ref UiNotice n)
        {
            float inner = CardWidth - UiTokens.S4 * 3f - Glyph;
            float h = UiTextRules.LineHeight(UiStyle.Title);
            if (!string.IsNullOrEmpty(n.Body))
            {
                h += UiTokens.S1 + UiTextRules.WrappedHeight(Clip(n.Body, inner), UiStyle.Body, inner, BodyLines);
            }
            return UiDraw.Snap(Math.Max(Glyph, h) + UiTokens.S4 * 2f);
        }

        private static float Card(UiScene s, ref UiNotice n, int index, float x, float y)
        {
            float h = CardHeight(ref n);
            int card = UiDraw.Box(s, UiAt.Screen, x, y, CardWidth, h, UiRole.Panel, UiRole.None, UiTokens.RadiusPanel, UiFlags.Panel);
            UiAt at = UiAt.Screen.In(card);
            float tx = x + UiTokens.S4, ty = y + UiTokens.S4;
            int tile = UiDraw.Tile(s, at, tx, ty, Glyph, UiIconTints.Of(n.Icon), false);
            float g = UiTokens.S6;
            UiDraw.Icon(s, at.In(tile), tx + (Glyph - g) / 2f, ty + (Glyph - g) / 2f, g, n.Icon, UiRole.None, UiFlags.Middle | UiFlags.Centre, true);
            float cx = tx + Glyph + UiTokens.S4, cw = x + CardWidth - UiTokens.S4 - cx;
            float lh = UiTextRules.LineHeight(UiStyle.Title);
            float aw = string.IsNullOrEmpty(n.Age) ? 0f : UiDraw.Snap(UiTextRules.Width(n.Age, UiStyle.Small) + UiTokens.S1);
            UiDraw.Text(s, at, cx, ty, cw - (aw > 0f ? aw + UiTokens.S3 : 0f), UiStyle.Title, UiRole.Text, n.Header, UiFlags.Truncate | UiFlags.Middle);
            if (aw > 0f)
            {
                UiDraw.Text(s, at, cx + cw - aw, ty + (lh - UiTextRules.LineHeight(UiStyle.Small)) / 2f, aw, UiStyle.Small, UiRole.Muted, n.Age, UiFlags.Right | UiFlags.Middle);
            }
            if (!string.IsNullOrEmpty(n.Body))
            {
                UiDraw.Text(s, at, cx, ty + lh + UiTokens.S1, cw, UiStyle.Body, UiRole.Text2, Clip(n.Body, cw), UiFlags.Wrap | UiFlags.Middle, BodyLines);
            }
            UiDraw.Node(s, UiAt.Screen, x, y, CardWidth, h, CardCommand, index, card);
            return h;
        }

        // A card's body at most BodyLines lines, which hold a notice of 240 characters whole and a card of lines whole; a longer one (another mod's) ends at a whole word. Once a layout.
        private static string Clip(string body, float width)
        {
            if (UiTextRules.Lines(body, UiStyle.Body, width, BodyLines + 1, out float _) <= BodyLines)
            {
                return body;
            }
            string cut = body;
            int space = cut.LastIndexOf(' ');
            while (space > 0)
            {
                cut = cut.Substring(0, space).TrimEnd(' ', ',', '.', ':', ';');
                if (UiTextRules.Lines(cut + "…", UiStyle.Body, width, BodyLines + 1, out float _) <= BodyLines)
                {
                    return cut + "…";
                }
                space = cut.LastIndexOf(' ');
            }
            return UiTextRules.Cut(body, UiStyle.Body, width);
        }

        /// <summary>How many rows of the least height the list shows in its room: the most it can show, and the paging keys' first guess before a layout says how many it did.</summary>
        public static int RowsFit(UiFrame frame) => Math.Max(3, (int)(BodyRoom(frame) / RowHeight));

        private static float BodyRoom(UiFrame frame) => UiDraw.SnapDown(ListRoom(frame) - UiFrame.Strip - UiTokens.S2 * 2f - UiTokens.Control - UiTokens.S4);

        // The least a row takes: its header and one line.
        private static float RowHeight => UiDraw.Snap(UiTokens.S2 * 2f + UiTextRules.LineHeight(UiStyle.BodyStrong) + UiTextRules.LineHeight(UiStyle.Small));

        // A row's height: the header, and the rest whole in as many lines as it takes (a body past BodyLines lines ends at a whole word), as the cards show it.
        private static float RowHeightOf(ref UiNotice n, float textWidth)
        {
            float h = UiTokens.S2 * 2f + UiTextRules.LineHeight(UiStyle.BodyStrong);
            if (!string.IsNullOrEmpty(n.Body))
            {
                h += UiTextRules.WrappedHeight(Clip(n.Body, textWidth), UiStyle.Small, textWidth, BodyLines);
            }
            return UiDraw.Snap(Math.Max(RowHeight, h));
        }

        // The list's tallest: the world's room above the status bar, less a margin top and bottom.
        private static float ListRoom(UiFrame frame) => UiDraw.SnapDown(Math.Min(frame.BandY - UiTokens.S16 * 2f, UiTokens.S16 * 9f));

        /// <summary>The notice list over the world, rising from the status bar at the right.</summary>
        public static void LayList(UiScene s, UiNoticeListModel m, UiFrame frame, bool dark, IUiKeys keys)
        {
            s.Begin("notice list", frame.Width, frame.Height, dark);
            s.Pointer = frame.Pointer;
            s.Floats = true;
            float room = BodyRoom(frame), textW = ListWidth - UiTokens.S4 * 2f - RowTile - UiTokens.S3;
            // The last first row that still fills the room, so the end of the list stands whole; then the rows the room holds from the first one in view.
            int maxFirst = Math.Max(0, m.RowCount - 1);
            float back = 0f;
            for (int i = m.RowCount - 1; i >= 0; i--)
            {
                back += RowHeightOf(ref m.Rows[i], textW);
                if (back > room && i < m.RowCount - 1)
                {
                    break;
                }
                maxFirst = i;
            }
            m.MaxFirst = maxFirst;
            m.First = Math.Max(0, Math.Min(m.First, maxFirst));
            int shown = 0;
            float used = 0f;
            for (int i = m.First; i < m.RowCount; i++)
            {
                float rh = RowHeightOf(ref m.Rows[i], textW);
                if (shown > 0 && used + rh > room)
                {
                    break;
                }
                used += rh;
                shown++;
            }
            m.Shown = shown;
            float emptyH = UiDraw.Snap(UiTextRules.WrappedHeight(m.Empty, UiStyle.Body, ListWidth - UiTokens.S4 * 2f, 3)) + UiTokens.S4 * 2f;
            float bodyH = m.RowCount == 0 ? emptyH : maxFirst > 0 ? room : used;   // a list longer than its room keeps one height as it scrolls
            float h = UiDraw.Snap(UiFrame.Strip + UiTokens.S2 + bodyH + UiTokens.S2 + UiTokens.Control + UiTokens.S4);
            float x = UiDraw.SnapDown(frame.Width - UiTokens.S4 - ListWidth), y = UiDraw.SnapDown(frame.BandY - UiTokens.S4 - h);
            int panel = UiDraw.Box(s, UiAt.Screen, x, y, ListWidth, h, UiRole.Panel, UiRole.None, UiTokens.RadiusPanel, UiFlags.Panel);
            UiAt at = UiAt.Screen.In(panel);
            float cy = UiDraw.TitleStrip(s, at, x, y, ListWidth, UiIcon.Bell, m.Title, true) + UiTokens.S2;
            float ix = x + UiTokens.S4, iw = ListWidth - UiTokens.S4 * 2f;
            if (m.RowCount == 0)
            {
                UiDraw.Text(s, at, ix, cy + UiTokens.S4, iw, UiStyle.Body, UiRole.Text2, m.Empty, UiFlags.Wrap | UiFlags.Label | UiFlags.Middle | UiFlags.Centre, 3);
                cy += bodyH;
            }
            else
            {
                // The rows stand in a scroll region over the body's room, which is what takes the wheel and the thumb's drag (the screen's Wheel moves First);
                // its rows are laid from the region's top, only those in view, so it keeps its own offset at 0.
                short clip = s.AddClip(ix, cy, iw, bodyH, 0f);
                s.Clips[clip].Fills = true;
                s.Clips[clip].ContentHeight = bodyH;
                var inClip = new UiAt { Parent = -1, Clip = clip, Layer = at.Layer, Order = -1, Region = at.Region };
                float ry = 0f;
                for (int i = 0; i < shown; i++)
                {
                    float rh = RowHeightOf(ref m.Rows[m.First + i], textW);
                    Row(s, inClip.Arriving(i), ref m.Rows[m.First + i], 0f, ry, iw, rh);
                    ry += rh;
                }
                if (maxFirst > 0)
                {
                    // More above or below: the thumb in the panel's right margin says where the rows in view stand, by the rows' mean height.
                    float mean = shown > 0 ? used / shown : RowHeight;
                    UiDraw.ScrollThumb(s, at, x + ListWidth - UiTokens.S2, cy, bodyH, m.First * mean, m.RowCount * mean);
                }
                cy += bodyH;
            }
            cy += UiTokens.S2;
            UiDraw.Box(s, at, x, cy - UiTokens.Hairline, ListWidth, UiTokens.Hairline, UiRole.Line, UiRole.None, 0f, UiFlags.Decor);
            float bw = UiDraw.ButtonWidth(UiButtonKind.Secondary, m.ClearLabel, UiIcon.Trash, UiAction.Option, keys);
            UiDraw.Button(s, at, x + ListWidth - UiTokens.S4 - bw, cy + UiTokens.S2, bw, UiTokens.Control, UiButtonKind.Secondary, m.ClearLabel, UiIcon.Trash,
                UiAction.Option, keys, ClearCommand, 0, !m.CanClear);
            for (int i = 0; i < m.PromptCount; i++)
            {
                s.AddPrompt(m.Prompts[i].Action, m.Prompts[i].Label);
            }
            UiDraw.PromptBar(s, frame, keys);
        }

        // A row: the kind's glyph on its tile, the header and its age, the rest whole under them. The game's list takes no press,
        // so neither does the row: the wheel and the tab keys move the list.
        private static void Row(UiScene s, UiAt at, ref UiNotice n, float x, float y, float w, float h)
        {
            int tile = UiDraw.Tile(s, at, x, y + UiTokens.S2, RowTile, UiIconTints.Of(n.Icon), false);
            float gy = y + UiTokens.S2 + (RowTile - UiTokens.Icon) / 2f;
            UiDraw.Icon(s, at.In(tile), x + (RowTile - UiTokens.Icon) / 2f, gy, UiTokens.Icon, n.Icon, UiRole.None, UiFlags.Middle | UiFlags.Centre, true);
            float cx = x + RowTile + UiTokens.S3, cw = w - RowTile - UiTokens.S3;
            float lh = UiTextRules.LineHeight(UiStyle.BodyStrong);
            float ty = y + UiTokens.S2;
            float aw = string.IsNullOrEmpty(n.Age) ? 0f : UiDraw.Snap(UiTextRules.Width(n.Age, UiStyle.Small) + UiTokens.S1);
            UiDraw.Text(s, at, cx, ty, cw - (aw > 0f ? aw + UiTokens.S3 : 0f), UiStyle.BodyStrong, UiRole.Text, n.Header, UiFlags.Truncate | UiFlags.Middle);
            if (aw > 0f)
            {
                UiDraw.Text(s, at, cx + cw - aw, ty + (lh - UiTextRules.LineHeight(UiStyle.Small)) / 2f, aw, UiStyle.Small, UiRole.Muted, n.Age, UiFlags.Right | UiFlags.Middle);
            }
            if (!string.IsNullOrEmpty(n.Body))
            {
                string body = Clip(n.Body, cw);
                UiDraw.Text(s, at, cx, ty + lh, cw, UiStyle.Small, UiRole.Text2, body, UiFlags.Wrap | UiFlags.Middle, BodyLines);
            }
        }
    }
}
