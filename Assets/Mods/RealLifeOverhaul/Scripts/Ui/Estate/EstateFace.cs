using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The Property app on the kit: an app window with its sections down a sidebar, and a page of the model's shape: the rent roll as a table
    /// under its figures with the repair and landlord lists below it, a tab's table with a card beside it, one flat's page, or a page of
    /// cards about one thing with its way back. Game-free; the model says what, this says where. Cost: a layout when the model changes.
    /// </summary>
    public static partial class EstateFace
    {
        // The block 3000 to 3019 is this screen's: the kit's own commands repeat across parts (a kit nav is 1, a decision's choice is 1).
        public const int ActionCommand = 3000, StepLess = 3001, StepMore = 3002, BackCommand = 3003, SearchCommand = 3010;
        public const int TableBase = UiDataTable.First;
        private const float HeadHeight = 64f, RowHeight = 48f, TileBig = 56f, ListWidthShare = 0.5f, SideWidth = 360f;
        // A short row keeps its glyph, its name, its chip and its amount within this width: the row's hover and target run the whole width of its column, but the eye never has more than
        // this to cross from a name to its figure. Two columns of rows stand side by side where the page is wide enough for two rows of this width.
        private const float RowContentMost = 560f, PairFrom = 1000f;
        private const byte RegionTable = 1, RegionLeft = 2, RegionRight = 3, RegionLists = 4, RegionHead = 5;

        /// <summary>Every command the screen answers, for the checks.</summary>
        public static readonly int[] Commands = AllCommands();

        private static int[] AllCommands()
        {
            var list = new List<int> { UiAppWindow.NavCommand, ActionCommand, StepLess, StepMore, BackCommand, SearchCommand };
            for (int i = 0; i <= UiDataTable.MassAnswer; i++)
            {
                list.Add(TableBase + i);
            }
            list.Add(TableBase + UiDataTable.Act);
            return list.ToArray();
        }

        public static void Lay(UiScene s, EstateModel m, UiFrame frame, bool dark, IUiKeys keys)
        {
            if (m.Shape == EstateShape.Rents && m.Rents != null)
            {
                UiInfoView.Lay(s, m.Rents, frame, dark, keys);   // the city's rents stand over the world with no window, as every info view
                return;
            }
            if (m.Shape == EstateShape.Decide && m.Decision != null)
            {
                DecideLay(s, m, frame, dark, keys);
                return;
            }
            Tidy(m);   // a chart stands on a page only where the source gave a series over time: a chart of a table's own column repeats the table
            if (m.Card && (m.Shape == EstateShape.Detail || m.Shape == EstateShape.Auction))
            {
                CardLay(s, m, frame, dark, keys);
                return;
            }
            s.Begin("estate", frame.Width, frame.Height, dark);
            UiAt at = UiAppWindow.Shell(s, frame, m.Title, m.Icon, m.Nav, m.Tab, m.TabsAcross, keys, out float x, out float y, out float w, out float bottom);
            bottom = GuideNote(s, at, m.Guide, m.Shape, x, w, bottom);
            switch (m.Shape)
            {
                case EstateShape.Roll:
                    RollPage(s, at, m, x, y, w, bottom, keys);
                    break;
                case EstateShape.Table:
                    TablePage(s, at, m, x, y, w, bottom, keys);
                    break;
                case EstateShape.Unit:
                    UnitPage(s, at, m, x, y, w, bottom, keys);
                    break;
                case EstateShape.Detail:
                    DetailPage(s, at, m, x, y, w, bottom, keys);
                    break;
                case EstateShape.Auction:
                    Auction(s, at, m, x, y, w, bottom, keys);
                    break;
                case EstateShape.Catalogue:
                    CataloguePage(s, at, m, x, y, w, bottom, keys);
                    break;
                case EstateShape.Chart:
                    ChartPage(s, at, m, x, y, w, bottom, keys);
                    break;
                case EstateShape.Empty:
                    EmptyPage(s, at, m, x, y, w, bottom, keys);
                    break;
                default:
                    int leave = UiDraw.EmptyState(s, at, x, y, w, bottom - y, m.OffIcon, m.OffTitle, m.OffBody, m.OffAction, UiDraw.CloseCommand, keys);
                    if (leave >= 0)
                    {
                        s.FocusFirst = leave;   // an app that is off has one thing to do, and focus starts on it rather than on the window's close
                    }
                    break;
            }
            for (int i = 0; i < m.Prompts.Length; i++)
            {
                s.AddPrompt(m.Prompts[i].Action, m.Prompts[i].Label);
            }
            UiDraw.PromptBar(s, frame, keys);
        }

        // The Guide's page that explains the screen, as a quiet line under every page of the window (the old app wrote it at the foot of each): the page keeps the room above it.
        public static float GuideNote(UiScene s, UiAt at, string note, EstateShape shape, float x, float w, float bottom)
        {
            if (string.IsNullOrEmpty(note) || shape == EstateShape.Off || shape == EstateShape.Empty)
            {
                return bottom;
            }
            float line = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Small));
            UiDraw.Text(s, at, x, bottom - line, w, UiStyle.Small, UiRole.Muted, note, UiFlags.Label | UiFlags.Truncate | UiFlags.Middle);
            return bottom - line - UiTokens.S2;
        }

        private static short ClipOf(UiScene s, short list) => list >= 0 && list < s.ListCount ? s.Lists[list].Clip : (short)-1;

        // ------------------------------------------------------------------------------------------------- the head

        // A glyph on its tile, the page's title and a line under it, and up to four figures at the right. Returns the height.
        private static float Head(UiScene s, UiAt at, EstateModel m, float x, float y, float w)
        {
            float linkW = string.IsNullOrEmpty(m.TableLink) || m.Shape != EstateShape.Table ? 0f
                : Math.Min(UiDraw.SnapDown(w * 0.3f), UiDraw.Snap(UiTextRules.Width(m.TableLink, UiStyle.Body) + UiTokens.Icon + UiTokens.S4));
            float link2W = string.IsNullOrEmpty(m.TableLink2) || linkW <= 0f ? 0f   // a second link stands to the left of the first
                : Math.Min(UiDraw.SnapDown(w * 0.2f), UiDraw.Snap(UiTextRules.Width(m.TableLink2, UiStyle.Body) + UiTokens.Icon + UiTokens.S4));
            float links = linkW + (link2W > 0f ? link2W + UiTokens.S3 : 0f);
            int tile = UiDraw.Tile(s, at, x, y, TileBig, UiRole.None, false);
            float g = UiTokens.S8;
            UiDraw.Icon(s, at.In(tile), x + (TileBig - g) / 2f, y + (TileBig - g) / 2f, g, m.HeadIcon, UiRole.None, UiFlags.Middle | UiFlags.Centre, true);
            float figW = 0f;
            int n = Math.Min(4, Math.Min(m.FigLabels.Length, m.FigValues.Length));
            var colW = new float[n];
            for (int i = 0; i < n; i++)
            {
                colW[i] = UiDraw.Snap(Math.Max(UiTextRules.Width(m.FigLabels[i], UiStyle.SectionHeader), UiTextRules.Width(m.FigValues[i], UiStyle.Number)) + UiTokens.S1);
                figW += colW[i] + (i > 0 ? UiTokens.S6 : 0f);
            }
            float tx = x + TileBig + UiTokens.S4;
            float room = x + w - tx - (figW > 0f ? figW + UiTokens.S6 : 0f);
            UiDraw.Text(s, at, tx, y + UiTokens.S1, room, UiStyle.Display, UiRole.Text, m.HeadTitle, UiFlags.Truncate | UiFlags.Middle);
            float nh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Display));
            float subX = tx, subY = y + UiTokens.S1 + nh + UiTokens.S2;
            if (m.HeadStars >= 0)
            {
                // A rating as the kit's stars before the line that says whose it is: never "4 stars" in words.
                float size = UiTokens.IconSmall, lineH = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Body));
                subX += UiDraw.Stars(s, at, tx, subY + (lineH - size) / 2f, size, Math.Min(10, m.HeadStars)) + UiTokens.S3;
            }
            UiDraw.Text(s, at, subX, subY, room - (subX - tx) - (links > 0f ? links + UiTokens.S3 : 0f), UiStyle.Body, UiRole.Text2, m.HeadSub, UiFlags.Truncate | UiFlags.Middle);
            if (linkW > 0f)
            {
                float sub = y + UiTokens.S1 + nh + UiTokens.S2;
                UiDraw.LinkRow(s, at, tx + room - linkW,
                    sub - UiDraw.SnapDown((UiTokens.Control - UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Body))) / 2f), linkW, UiTokens.Control, m.TableLink, ActionCommand, m.TableLinkRun);
                if (link2W > 0f)
                {
                    UiDraw.LinkRow(s, at, tx + room - links,
                        sub - UiDraw.SnapDown((UiTokens.Control - UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Body))) / 2f), link2W, UiTokens.Control, m.TableLink2, ActionCommand, m.TableLink2Run);
                }
            }
            float fx = x + w - figW;
            for (int i = 0; i < n; i++)
            {
                UiDraw.Text(s, at, fx, y + UiTokens.S1, colW[i], UiStyle.SectionHeader, UiRole.Muted, m.FigLabels[i], UiFlags.Label | UiFlags.Right | UiFlags.Truncate | UiFlags.Middle);
                UiRole ink = i < m.FigInks.Length && m.FigInks[i] != UiRole.None ? m.FigInks[i] : UiRole.Text;
                UiDraw.Text(s, at, fx, y + UiTokens.S1 + UiDraw.Snap(UiTextRules.LineHeight(UiStyle.SectionHeader)) + UiTokens.S1, colW[i],
                    UiStyle.Number, ink, m.FigValues[i], UiFlags.Right | UiFlags.Truncate | UiFlags.Middle);
                fx += colW[i] + UiTokens.S6;
            }
            // A line under the title ends where the tile's room does, so the band or the table under the head would touch it (the fleet's stars): such a head gives it a gap.
            float lineEnd = UiTokens.S1 + nh + UiTokens.S2 + UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Body));
            bool hasLine = !string.IsNullOrEmpty(m.HeadSub) || m.HeadStars >= 0;
            return Math.Max(TileBig + UiTokens.S3, hasLine ? lineEnd + UiTokens.S2 : 0f) + (links > 0f ? UiTokens.S3 : 0f);
        }

        // ------------------------------------------------------------------------------------------------- the rent roll and a tab's table

        private static void RollPage(UiScene s, UiAt at, EstateModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            y += Head(s, at.InRegion(RegionHead), m, x, y, w);
            float listsH = m.ListA.Length > 0 || m.ListB.Length > 0 || !string.IsNullOrEmpty(m.ListAEmpty) || !string.IsNullOrEmpty(m.ListBEmpty) ? ListsHeight(m) : 0f;
            float lowerLeast = m.Lower != null ? LowerLeast + UiTokens.S3 : 0f;
            float notes = NotesBlock(m, w);
            float room = bottom - y - (listsH > 0f ? listsH + UiTokens.S3 : 0f) - lowerLeast - notes;
            float th = Math.Max(UiTokens.S16, Math.Min(Natural(m.Table, w), room));
            if (m.Lower == null || Natural(m.Table, w) > room)
            {
                // A table that fills the page keeps the lists at the foot and the chart out: the page is whole without it.
                th = bottom - y - (listsH > 0f ? listsH + UiTokens.S3 : 0f) - notes;
                m.Lower = null;
            }
            float[] widths = Spread(m.Table, w);
            m.TableList = UiDataTable.Lay(s, at.InRegion(RegionTable), m.Table, x, y, w, th, keys, TableBase);
            Unspread(m.Table, widths);
            m.TableClip = ClipOf(s, m.TableList);
            float under = y + th + UiTokens.S3;
            Notes(s, at, m, x, under, w);
            under += notes;
            if (listsH > 0f)
            {
                float ly = m.Lower != null ? under : bottom - listsH, half = UiDraw.SnapDown((w - UiTokens.S6) * ListWidthShare);
                under = ly + listsH + UiTokens.S3;
                UiAt lists = at.InRegion(RegionLists);
                List(s, lists, m.ListATitle, m.ListAEmpty, m.ListA, x, ly, half, listsH, ListRows(m));
                List(s, lists, m.ListBTitle, m.ListBEmpty, m.ListB, x + half + UiTokens.S6, ly, w - half - UiTokens.S6, listsH, ListRows(m));
            }
            LowerCard(s, at, m, x, under, w, bottom, LowerLeast, LowerMost);
        }

        private const float LowerLeast = 200f, LowerMost = 560f;   // a series reads at this height: a few months stretched over the floor say no more

        // What the pages say, put in one style before they are drawn: a state chip begins with a capital, an empty cell is blank (no stray hyphen),
        // a graded figure carries its percent, and a side box that only repeats the section's name has no title.
        private static void Tidy(EstateModel m)
        {
            UiDataTableModel t = m.Table;
            for (int c = 0; t != null && t.Columns != null && c < t.Columns.Length; c++)
            {
                UiCellKind kind = t.Columns[c].Kind;
                for (int r = 0; t.Rows != null && r < t.Rows.Length; r++)
                {
                    string[] cells = t.Rows[r].Cells;
                    if (cells == null || c >= cells.Length || cells[c] == null)
                    {
                        continue;
                    }
                    string v = cells[c];
                    if (v == "-")
                    {
                        cells[c] = string.Empty;
                    }
                    else if ((kind == UiCellKind.Person || kind == UiCellKind.Date) && v.Length > 0 && char.IsLower(v[0]))
                    {
                        cells[c] = char.ToUpperInvariant(v[0]) + v.Substring(1);   // "nobody" and "day 490" begin as the rows around them do
                    }
                    else if (kind == UiCellKind.Chip && v.Length > 0 && char.IsLower(v[0]))
                    {
                        cells[c] = char.ToUpperInvariant(v[0]) + v.Substring(1);
                    }
                    else if ((kind == UiCellKind.Meter) && v.Length > 0 && v.Length <= 3 && char.IsDigit(v[v.Length - 1]))
                    {
                        cells[c] = v + "%";
                    }
                    else if (kind == UiCellKind.Meter && v.Length > 0 && char.IsLower(v[0]))
                    {
                        cells[c] = char.ToUpperInvariant(v[0]) + v.Substring(1);
                    }
                }
            }
            CapRows(m.ListA);
            CapRows(m.ListB);
        }

        private static void CapRows(EstateRow[] rows)
        {
            for (int i = 0; rows != null && i < rows.Length; i++)
            {
                string chip = rows[i].Chip;
                if (!string.IsNullOrEmpty(chip) && char.IsLower(chip[0]))
                {
                    rows[i].Chip = char.ToUpperInvariant(chip[0]) + chip.Substring(1);
                }
            }
        }

        // A table's one wide column (the name, the car, the unit) would take every pixel the fixed columns leave, so its figures stood 500 to 900 px from the name it belongs to.
        // The wide column takes what its names need instead and the room it gives up is shared by the columns beside it, so the figures stand near their names and evenly
        // between each other, as a statement's columns do. The widths are the table's own again after the lay, so a resized window works them out anew. Returns the widths
        // to put back, or null when the table is left as it is.
        private static float[] Spread(UiDataTableModel t, float w)
        {
            if (t == null || t.Columns == null || t.Columns.Length < 3 || t.Rows == null)
            {
                return null;
            }
            int flex = -1, flexes = 0, shared = 0;
            float fixedW = 0f;
            for (int c = 0; c < t.Columns.Length; c++)
            {
                ref UiDataColumn col = ref t.Columns[c];
                if (col.Width <= 0f)
                {
                    flex = c;
                    flexes++;
                    continue;
                }
                fixedW += Math.Max(col.Width, UiDraw.Snap(UiTextRules.Width(col.Title ?? string.Empty, UiStyle.SectionHeader) + UiTokens.S1 + (col.Sortable ? UiTokens.IconSmall + UiTokens.S1 : 0f)));
                shared += col.Kind == UiCellKind.Action ? 0 : 1;
            }
            if (flexes != 1 || shared == 0 || (t.Columns[flex].Kind != UiCellKind.Tile && t.Columns[flex].Kind != UiCellKind.Person))
            {
                return null;
            }
            // The kit keeps S4 at the row's right and the pick boxes' room at its left.
            float room = w - UiTokens.S4 - (string.IsNullOrEmpty(t.PickWords) ? 0f : 20f + UiTokens.S3) - fixedW - UiTokens.S4 * (t.Columns.Length - 1);
            float need = UiDraw.Snap(UiTextRules.Width(t.Columns[flex].Title ?? string.Empty, UiStyle.SectionHeader) + UiTokens.S1);
            bool tile = t.Columns[flex].Kind == UiCellKind.Tile;
            float lead = (tile ? UiTokens.ControlSmall + UiTokens.S3 : UiTokens.AvatarSmall + UiTokens.S1 + UiTokens.S3) + UiTokens.S1;
            for (int r = 0; r < t.Rows.Length; r++)
            {
                UiDataRow row = t.Rows[r];
                string words = row.Cells != null && flex < row.Cells.Length ? row.Cells[flex] : null;
                string line = row.Subs != null && flex < row.Subs.Length && row.Subs[flex] != null ? row.Subs[flex] : row.Sub;
                float seen = Math.Max(string.IsNullOrEmpty(words) ? 0f : UiTextRules.Width(words, UiStyle.Title), string.IsNullOrEmpty(line) ? 0f : UiTextRules.Width(line, UiStyle.Small));
                need = Math.Max(need, UiDraw.Snap(lead + seen));
            }
            float keep = Math.Max(UiTokens.S16 * 5f, need + UiTokens.S4);
            float extra = room - keep;
            if (extra < UiTokens.S16 * 2.5f)
            {
                return null;   // the hole is small: the table stands as the kit lays it
            }
            var saved = new float[t.Columns.Length];
            float each = UiDraw.SnapDown(extra / shared);
            for (int c = 0; c < saved.Length; c++)
            {
                saved[c] = t.Columns[c].Width;
                if (c == flex)
                {
                    t.Columns[c].Width = keep + (extra - each * shared);
                }
                else if (t.Columns[c].Width > 0f && t.Columns[c].Kind != UiCellKind.Action)
                {
                    t.Columns[c].Width += each;
                }
            }
            return saved;
        }

        private static void Unspread(UiDataTableModel t, float[] widths)
        {
            for (int c = 0; widths != null && c < widths.Length; c++)
            {
                t.Columns[c].Width = widths[c];
            }
        }

        // The height a table takes with every row showing.
        // An empty table's room is its empty state's block, not a bare head: a room of the head alone made the state spill over the lists under it.
        private static float Natural(UiDataTableModel t, float w) => t == null ? 0f : UiDraw.Snap(UiDataTable.Chrome(t) + (t.RowCount > 0
            ? t.RowCount * UiDataTable.RowHeight(t)
            : UiDraw.EmptyStateHeight(w, t.EmptyTitle, t.EmptyBody, t.EmptyAction) + UiTokens.S2));

        // The chart that fills the floor a short page leaves: it takes what is left, never less than it needs to read, and is not drawn where the page is full.
        private static void LowerCard(UiScene s, UiAt at, EstateModel m, float x, float y, float w, float bottom, float least = LowerLeast, float most = float.MaxValue)
        {
            if (m.Lower == null || bottom - y < least - 0.5f)
            {
                return;
            }
            y = UiDraw.Snap(y);
            UiChart.Lay(s, at.InRegion(RegionChart), m.Lower, x, y, w, UiDraw.SnapDown(Math.Min(most, bottom - y)), UiChart.First);
        }

        // Two rows under the table, three where a list has them: a first flat's page is the lists and the series, not one line under a wall.
        private static int ListRows(EstateModel m) => Math.Max(2, Math.Min(3, Math.Max(m.ListA.Length, m.ListB.Length)));

        private static float ListsHeight(EstateModel m) => UiDraw.Snap(UiTokens.PairRow + UiTokens.S2 + ListRows(m) * RowHeight);

        // A short list under a table: its title in capitals, then its rows.
        private static void List(UiScene s, UiAt at, string title, string empty, EstateRow[] rows, float x, float y, float w, float h, int most)
        {
            if (string.IsNullOrEmpty(title))
            {
                return;
            }
            UiDraw.TextMiddle(s, at, x, y, UiTokens.PairRow, w, UiStyle.SectionHeader, UiRole.Text2, title, UiFlags.Label | UiFlags.Truncate);
            float ry = y + UiTokens.PairRow + UiTokens.S2;
            if (rows.Length == 0)
            {
                if (!string.IsNullOrEmpty(empty))
                {
                    UiDraw.Text(s, at, x, ry + UiTokens.S2, w, UiStyle.Body, UiRole.Text2, empty, UiFlags.Label | UiFlags.Wrap, 2);
                }
                return;
            }
            for (int i = 0; i < rows.Length && i < most && ry + RowHeight <= y + h + 0.5f; i++)
            {
                Row(s, at, rows[i], x, ry, w);
                ry += RowHeight;
            }
        }

        // How far across its column a row's name, chip and amount may spread: the least of the column and RowContentMost, or what the row's own words need where they are longer (a landlord's
        // line in another language), so no name is cut while a figure waits for it.
        private static float RowContent(EstateRow r, float w, float tile)
        {
            if (w <= RowContentMost)
            {
                return w;
            }
            string title = string.IsNullOrEmpty(r.Title) ? r.Title : char.ToUpperInvariant(r.Title[0]) + r.Title.Substring(1);
            float words = Math.Max(string.IsNullOrEmpty(title) ? 0f : UiTextRules.Width(title, UiStyle.Title), string.IsNullOrEmpty(r.Sub) ? 0f : UiTextRules.Width(r.Sub, UiStyle.Small));
            float chip = string.IsNullOrEmpty(r.Chip) ? 0f : Math.Min(UiDraw.SnapDown(w * 0.46f), UiFactCard.ChipWidth(r.Chip)) + UiTokens.S3;
            float amount = string.IsNullOrEmpty(r.Amount) ? 0f : UiDraw.Snap(UiTextRules.Width(r.Amount, UiStyle.BodyStrong) + UiTokens.S1) + UiTokens.S3;
            float stars = r.Stars > 0 ? 5f * UiTokens.IconSmall + 8f * UiTokens.Hairline + UiTokens.S3 : 0f;
            float button = string.IsNullOrEmpty(r.Button) ? 0f : UiDraw.ButtonWidth(UiButtonKind.Secondary, r.Button, UiIcon.None, UiAction.Count, null) + UiTokens.S3;
            float need = tile + UiTokens.S3 + words + UiTokens.S6 + chip + amount + stars + button;
            return Math.Min(w, Math.Max(RowContentMost, UiDraw.Snap(need)));
        }

        /// <summary>A short row: a glyph (or a face) on its tile, a title with a line under it, a state chip and an amount; the whole row a target when it has a run.</summary>
        internal static void Row(UiScene s, UiAt at, EstateRow r, float x, float y, float w)
        {
            int face = UiDraw.Box(s, at, x - UiTokens.S2, y, w + UiTokens.S4, RowHeight, UiRole.None, UiRole.None, UiTokens.RadiusLarge);
            UiAt on = at.In(face);
            float tile = UiTokens.ControlSmall, ty = y + UiDraw.SnapDown((RowHeight - tile) / 2f);
            if (!string.IsNullOrEmpty(r.Face))
            {
                UiDraw.Portrait(s, on, x, ty, tile, r.Face, r.Hue, UiRole.None);
            }
            else if (r.Icon != UiIcon.None)
            {
                int t = UiDraw.Tile(s, on, x, ty, tile, r.Tint, false);
                UiDraw.Icon(s, on.In(t), x + (tile - UiTokens.Icon) / 2f, ty + (tile - UiTokens.Icon) / 2f, UiTokens.Icon, r.Icon, r.Tint, UiFlags.Middle | UiFlags.Centre, true);
            }
            float tx = x + tile + UiTokens.S3, right = x + RowContent(r, w, tile);
            int button = -1;
            if (!string.IsNullOrEmpty(r.Button))
            {
                // The row's own button at its right, over the row's target (laid after it), the pad going to it from the row by a link of its own.
                float bw = Math.Min(UiDraw.SnapDown(w * 0.4f), UiDraw.ButtonWidth(UiButtonKind.Secondary, r.Button, UiIcon.None, UiAction.Count, null));
                button = UiDraw.Button(s, on, right - bw, y + UiDraw.SnapDown((RowHeight - UiTokens.Control) / 2f), bw, UiTokens.Control, UiButtonKind.Secondary, r.Button, UiIcon.None,
                    UiAction.Count, null, ActionCommand, r.ButtonRun, r.ButtonOff);
                right -= bw + UiTokens.S3;
            }
            if (r.Stars > 0 && button < 0)
            {
                float size = UiTokens.IconSmall, starsW = 5f * size + 4f * UiTokens.Hairline * 2f;
                UiDraw.Stars(s, on, right - starsW, y + UiDraw.SnapDown((RowHeight - size) / 2f), size, Math.Min(10, r.Stars));
                right -= starsW + UiTokens.S3;
            }
            float amount = string.IsNullOrEmpty(r.Amount) || button >= 0 ? 0f : UiDraw.Snap(UiTextRules.Width(r.Amount, UiStyle.BodyStrong) + UiTokens.S1);
            if (amount > 0f)
            {
                UiDraw.TextMiddle(s, on, right - amount, y, RowHeight, amount, UiStyle.BodyStrong, r.AmountInk == UiRole.None ? UiRole.Text : r.AmountInk, r.Amount, UiFlags.Right);
                right -= amount + UiTokens.S3;
            }
            float chip = string.IsNullOrEmpty(r.Chip) ? 0f : Math.Min(UiDraw.SnapDown(w * 0.46f), UiFactCard.ChipWidth(r.Chip));
            if (chip > 0f)
            {
                UiDraw.Chip(s, on, right - chip, y + UiDraw.SnapDown((RowHeight - UiTokens.Badge - UiTokens.S1) / 2f), char.ToUpperInvariant(r.Chip[0]) + r.Chip.Substring(1), r.ChipTone, chip);
                right -= chip + UiTokens.S3;
            }
            float lh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Title));
            bool two = !string.IsNullOrEmpty(r.Sub);
            float top = y + UiDraw.SnapDown((RowHeight - (two ? lh + UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Small)) : lh)) / 2f);
            string title = string.IsNullOrEmpty(r.Title) ? r.Title : char.ToUpperInvariant(r.Title[0]) + r.Title.Substring(1);
            UiDraw.Text(s, on, tx, top, right - tx, UiStyle.Title, UiRole.Text, title, UiFlags.Truncate | UiFlags.Middle);
            if (two)
            {
                UiDraw.Text(s, on, tx, top + lh, right - tx, UiStyle.Small, UiRole.Text2, r.Sub, UiFlags.Truncate | UiFlags.Middle);
            }
            if (r.Run >= 0)
            {
                int row = UiDraw.Node(s, at, x - UiTokens.S2, y, w + UiTokens.S4, RowHeight, ActionCommand, r.Run, face);
                if (button >= 0 && !r.ButtonOff)
                {
                    s.Nodes[row].Right = button;
                    s.Nodes[button].Left = row;
                }
            }
        }

        private static void TablePage(UiScene s, UiAt at, EstateModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            y += Head(s, at.InRegion(RegionHead), m, x, y, w);
            y = StripBand(s, at, m.Strip, x, y, w);
            y = OfferBand(s, at, m.Offer, x, y, w, keys);
            bool side = m.Side != null && Acts(m.Side);
            float sw = side ? Math.Min(SideWidth, UiDraw.SnapDown(w * 0.34f)) : 0f;
            float tw = w - (sw > 0f ? sw + UiTokens.S4 : 0f);
            float footH = FootHeight(m, w), foot = footH > 0f ? footH + UiTokens.S4 : 0f;
            float notes = NotesBlock(m, w);
            if (m.FootFirst && foot > 0f)
            {
                Foot(s, at, m, x, y + UiTokens.S1, w, bottom);
                y += foot;
                foot = 0f;
            }
            float room = bottom - y - foot - notes - (m.Lower != null ? LowerLeast + UiTokens.S3 : 0f);
            float sideH = side ? UiFactCard.Height(m.Side, sw, keys, true) : 0f;
            float th = m.Lower != null || foot > 0f ? Math.Max(UiTokens.S16, Math.Min(Math.Max(Natural(m.Table, tw), sideH), room)) : bottom - y - notes;
            float[] widths = Spread(m.Table, tw);
            m.TableList = UiDataTable.Lay(s, at.InRegion(RegionTable), m.Table, x, y, tw, th, keys, TableBase);
            Unspread(m.Table, widths);
            m.TableClip = ClipOf(s, m.TableList);
            if (side)
            {
                UiFactCard.Lay(s, at.InRegion(RegionRight), m.Side, x + tw + UiTokens.S4, y, sw, th, keys, true, true);
            }
            float under = y + th + UiTokens.S3;
            Notes(s, at, m, x, under, w);
            under += notes;
            if (foot > 0f)
            {
                Foot(s, at, m, x, under + UiTokens.S1, w, bottom);
                under += foot;
            }
            LowerCard(s, at, m, x, under, w, bottom);
        }

        private const int NoteLines = 3;

        // The sentences that say what a tab is, in two columns where the page is wide enough for two: the height they take, and the gap above them.
        private static float NotesBlock(EstateModel m, float w)
        {
            float h = NotesHeight(m, w);
            return h > 0f ? h + UiTokens.S3 : 0f;
        }

        private static bool NotesPaired(EstateModel m, float w) => m.Notes != null && m.Notes.Length >= 2 && w >= PairFrom;

        private static float NotesHeight(EstateModel m, float w)
        {
            if (m.Notes == null || m.Notes.Length == 0)
            {
                return 0f;
            }
            bool pair = NotesPaired(m, w);
            float col = pair ? UiDraw.SnapDown((w - UiTokens.S6) / 2f) : w;
            int split = pair ? (m.Notes.Length + 1) / 2 : m.Notes.Length;
            return UiDraw.Snap(Math.Max(NotesColumn(m, 0, split, col), NotesColumn(m, split, m.Notes.Length, col)));
        }

        private static float NotesColumn(EstateModel m, int from, int to, float w)
        {
            float h = 0f;
            for (int i = from; i < to; i++)
            {
                h += UiDraw.Snap(UiTextRules.WrappedHeight(m.Notes[i] ?? string.Empty, UiStyle.Small, w, NoteLines)) + UiTokens.S2;
            }
            return h;
        }

        private static void Notes(UiScene s, UiAt at, EstateModel m, float x, float y, float w)
        {
            if (m.Notes == null || m.Notes.Length == 0)
            {
                return;
            }
            bool pair = NotesPaired(m, w);
            float col = pair ? UiDraw.SnapDown((w - UiTokens.S6) / 2f) : w;
            int split = pair ? (m.Notes.Length + 1) / 2 : m.Notes.Length;
            for (int i = 0; i < m.Notes.Length; i++)
            {
                if (i == split)
                {
                    y -= NotesColumn(m, 0, split, col);
                }
                float nx = i >= split ? x + col + UiTokens.S6 : x;
                string note = m.Notes[i] ?? string.Empty;
                UiDraw.Text(s, at, nx, y, col, UiStyle.Small, UiRole.Text2, note, UiFlags.Label | UiFlags.Wrap, NoteLines);
                y += UiDraw.Snap(UiTextRules.WrappedHeight(note, UiStyle.Small, col, NoteLines)) + UiTokens.S2;
            }
        }

        // ------------------------------------------------------------------------------------------------- a page about one thing

        private static void DetailPage(UiScene s, UiAt at, EstateModel m, float x, float y, float w, float bottom, IUiKeys keys)
        {
            UiAt head = at.InRegion(RegionHead);
            if (!m.Card || m.DetailActions.Length > 0)
            {
                y = TopBar(s, head, m.Card ? null : m.Back, m.DetailActions, x, y, w, keys);   // a card has no back button: its way out is at its foot
            }
            if (!string.IsNullOrEmpty(m.DetailFace))
            {
                UiDraw.Portrait(s, head, x, y, TileBig, m.DetailFace, UiColour.HueOf(m.DetailFace), UiRole.None);
            }
            else
            {
                int tile = UiDraw.Tile(s, head, x, y, TileBig, UiRole.None, false);
                UiDraw.Icon(s, head.In(tile), x + (TileBig - UiTokens.S8) / 2f, y + (TileBig - UiTokens.S8) / 2f, UiTokens.S8, m.DetailIcon, UiRole.None, UiFlags.Middle | UiFlags.Centre, true);
            }
            float tx = x + TileBig + UiTokens.S4;
            float chip = string.IsNullOrEmpty(m.DetailChip) ? 0f : UiFactCard.ChipWidth(m.DetailChip);
            float nh = UiDraw.Snap(UiTextRules.LineHeight(UiStyle.Display));
            float nameW = Math.Min(x + w - tx - (chip > 0f ? chip + UiTokens.S3 : 0f), UiDraw.Snap(UiTextRules.Width(m.DetailTitle ?? string.Empty, UiStyle.Display) + UiTokens.S1));
            UiDraw.Text(s, head, tx, y + UiTokens.S1, nameW, UiStyle.Display, UiRole.Text, m.DetailTitle, UiFlags.Truncate | UiFlags.Middle);
            if (chip > 0f)
            {
                UiDraw.Chip(s, head, tx + nameW + UiTokens.S3, y + UiTokens.S1 + UiDraw.SnapDown((nh - UiTokens.Badge - UiTokens.S1) / 2f), m.DetailChip, m.DetailChipTone, chip);
            }
            float subY = y + UiTokens.S2 + nh + UiTokens.S1;
            float subRoom = x + w - tx;
            if (!string.IsNullOrEmpty(m.DetailLocate))
            {
                float lw = Math.Min(UiDraw.SnapDown(subRoom * 0.4f), UiDraw.Snap(UiTextRules.Width(m.DetailLocate, UiStyle.Body) + UiTokens.Icon + UiTokens.S4));
                UiDraw.LinkRow(s, head, x + w - lw, subY - UiDraw.SnapDown((UiTokens.Control - UiTokens.PairRow) / 2f), lw, UiTokens.Control, m.DetailLocate, ActionCommand, m.DetailLocateRun);
                subRoom -= lw + UiTokens.S3;
            }
            UiDraw.Text(s, head, tx, subY, subRoom, UiStyle.Body, UiRole.Text2, m.DetailSub, UiFlags.Truncate | UiFlags.Middle);
            y += TileBig + UiTokens.S4;
            y = StripBand(s, at, m.Strip, x, y, w);
            bool related = m.Related != null && m.Related.Length > 0, grid = m.Grid != null && m.Grid.Length > 0, shares = m.ShareLabels != null && m.ShareLabels.Length > 0;
            bool related2 = m.Related2 != null && m.Related2.Length > 0, person = m.Person != null && !string.IsNullOrEmpty(m.Person.TenantName);
            bool cards2 = m.Left.Length > 0 && m.Right.Length > 0;
            bool both = cards2 || (related || related2 || grid || shares || person) && (m.Left.Length > 0 || m.Right.Length > 0 || related && (grid || shares || person || related2));
            float cw = both ? UiDraw.SnapDown((w - UiTokens.S4) / 2f) : UiDraw.SnapDown(Math.Min(w, UiTokens.S16 * 40f));
            float rw = w - cw - UiTokens.S4, rx = x + cw + UiTokens.S4;
            UiFactCardModel[] leftCards = m.Left.Length > 0 ? m.Left : m.Right, rightCards = cards2 ? m.Right : new UiFactCardModel[0];
            // The left column holds its cards and then the things related to the page; the right the person, its cards, the equal buttons, the shares and a second list.
            float leftH = Stack(leftCards, cw, keys), rightH = Stack(rightCards, rw, keys);
            float relatedH = RelatedHeight(m), personH = person ? PersonHeight(m.Person, rw) : 0f, gridH = GridHeight(m, rw), related2H = Related2Height(m, w);
            float sharesH = SharesHeight(m.ShareLabels, m.ShareValues, m.ShareTitle, both ? rw : cw);
            float columnsH = Math.Max(leftH + relatedH, personH + rightH + gridH + sharesH);
            float natural = y + columnsH + (related2 ? UiTokens.S3 + related2H : 0f);   // the second list runs the page's width under both columns
            float leftBottom = bottom, rightBottom = bottom, chartX = x, chartW = w, chartY = 0f;
            bool chart = false;
            if (m.Lower != null)
            {
                if (bottom - natural - UiTokens.S3 >= LowerLeast - 0.5f)
                {
                    // Room under both columns: the chart takes the page's width.
                    leftBottom = rightBottom = Math.Max(y + UiTokens.S16 * 2f, natural);
                    chartY = natural + UiTokens.S3;
                    chart = true;
                }
                else if (both && !related2 && bottom - (y + Math.Min(leftH + relatedH, personH + rightH + gridH + sharesH)) - UiTokens.S3 >= LowerLeast - 0.5f)
                {
                    // One column ends well short of the other: the chart stands under it, in its width, and the page stays whole.
                    bool leftShort = leftH + relatedH <= personH + rightH + gridH + sharesH;
                    float shortBottom = y + (leftShort ? leftH + relatedH : personH + rightH + gridH + sharesH);
                    leftBottom = leftShort ? shortBottom : bottom;
                    rightBottom = leftShort ? bottom : shortBottom;
                    chartX = leftShort ? x : rx;
                    chartW = leftShort ? cw : rw;
                    chartY = shortBottom + UiTokens.S3;
                    chart = true;
                }
            }
            float listsBottom = related2 ? leftBottom - related2H - UiTokens.S3 : leftBottom;   // what the columns may take: the second list keeps its own foot
            Column(s, at.InRegion(RegionLeft), leftCards, x, y, cw, listsBottom - relatedH, keys);
            if (related)
            {
                Related(s, at, m, x, y + Math.Min(leftH, listsBottom - relatedH - y), cw, listsBottom);
            }
            if (both)
            {
                float below = y;
                if (person)
                {
                    below = Tenant(s, at.InRegion(RegionTenant), m.Person, rx, below, rw, rightBottom);
                }
                if (rightCards.Length > 0)
                {
                    Column(s, at.InRegion(RegionRight), rightCards, rx, below, rw, listsBottom - gridH - sharesH, keys);
                    below += Math.Min(rightH, listsBottom - gridH - sharesH - below);
                }
                if (grid)
                {
                    below = Grid(s, at, m, rx, below, rw, keys);
                }
                Shares(s, at, m.ShareTitle, m.ShareLabels, m.ShareValues, rx, below, rw, m.ShareTexts, m.SharePlain);
            }
            else
            {
                Shares(s, at, m.ShareTitle, m.ShareLabels, m.ShareValues, x, y + leftH, cw, m.ShareTexts, m.SharePlain);
            }
            if (related2)
            {
                Related2(s, at, m, x, y + columnsH + UiTokens.S3, w, rightBottom);
            }
            if (chart)
            {
                UiChart.Lay(s, at.InRegion(RegionChart), m.Lower, chartX, chartY, chartW, UiDraw.SnapDown(bottom - chartY), UiChart.First);
            }
        }

        // The way back at the left, the page's actions at the right (the main one last). Returns the y under them.
        private static float TopBar(UiScene s, UiAt at, string back, UiActionModel[] actions, float x, float y, float w, IUiKeys keys)
        {
            float h = UiTokens.Control;
            float right = x + w;
            for (int i = actions.Length - 1; i >= 0; i--)
            {
                ref UiActionModel a = ref actions[i];
                float bw = UiDraw.ButtonWidth(a.Kind, a.Label, a.Icon, a.Key, keys);
                right -= bw;
                UiDraw.Button(s, at, right, y, bw, h, a.Kind, a.Label, a.Icon, a.Key, keys, a.Command, a.Arg, a.Disabled);
                right -= UiTokens.S3;
            }
            if (!string.IsNullOrEmpty(back))
            {
                float bw = UiDraw.ButtonWidth(UiButtonKind.Secondary, back, UiIcon.Back, UiAction.Count, keys);
                UiDraw.Button(s, at, x, y, bw, h, UiButtonKind.Secondary, back, UiIcon.Back, UiAction.Count, keys, BackCommand, 0, false);
            }
            return y + h + UiTokens.S4;
        }

        // A card's lines or buttons act when it holds a step, a switch, a link or a button: a card of words alone is not a side box worth its room.
        private static bool Acts(UiFactCardModel c)
        {
            if (c.Actions.Length > 0)
            {
                return true;
            }
            for (int i = 0; i < c.Lines.Length; i++)
            {
                UiFactKind k = c.Lines[i].Kind;
                if (k == UiFactKind.Step || k == UiFactKind.Switch || k == UiFactKind.Link)
                {
                    return true;
                }
            }
            return false;
        }

        // The height a column of cards takes with all of them whole.
        private static float Stack(UiFactCardModel[] cards, float w, IUiKeys keys)
        {
            float h = 0f;
            for (int i = 0; i < cards.Length; i++)
            {
                h += UiFactCard.Height(cards[i], w, keys, true) + UiTokens.S3;
            }
            return h;
        }

        private static void Column(UiScene s, UiAt at, UiFactCardModel[] cards, float x, float y, float w, float bottom, IUiKeys keys)
        {
            float cy = y;
            for (int i = 0; i < cards.Length; i++)
            {
                float left = bottom - cy;
                if (left < UiTokens.S16)
                {
                    break;
                }
                cy += UiFactCard.Lay(s, at, cards[i], x, cy, w, left, keys, true) + UiTokens.S3;
            }
        }
    }
}
