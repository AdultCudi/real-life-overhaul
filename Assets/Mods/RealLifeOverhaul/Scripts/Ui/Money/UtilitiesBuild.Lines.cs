using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Ui
{
    public static partial class UtilitiesBuild
    {
        // ------------------------------------------------------------------------------------------------- Lines

        private static UiRole ToneOf(int tone) => tone == 1 ? UiRole.Ok : tone == 2 ? UiRole.Warn : tone == 3 ? UiRole.Danger : UiRole.Muted;

        private static UiRole InkOf(int tone) => tone == 1 ? UiRole.OkText : tone == 2 ? UiRole.WarnText : tone == 3 ? UiRole.DangerText : UiRole.Text;

        // The line tenders: one row for each tender open, line held and result, and beside it the chosen row's quotes, its odds and the button to the desk. The words come ready from the
        // tenders' own view (Utilities/Lines/LineMarketDirector.View), the same the game's table writes.
        private static void Lines(UtilitiesFaceModel m, UtilitiesFacts f, UtilitiesView v, UtilitiesWords w)
        {
            UtilityLinesFact l = f.Lines;
            m.Headline = l.Headline;
            UtilityLineFact[] list = l.Rows;
            var rows = new UiDataRow[list.Length];
            for (int i = 0; i < list.Length; i++)
            {
                UtilityLineFact r = list[i];
                rows[i] = new UiDataRow
                {
                    Cells = new[] { r.Buyer, r.Size, r.Going, r.When, r.State },
                    Subs = new[] { r.District, null, null, null, null },
                    Values = new[] { (int)(r.Kind == 1 ? UiIcon.Handshake : r.Kind == 2 ? UiIcon.Receipt : UiIcon.Megaphone), 0, 0, 0, 0 },
                    Tones = new[] { UiRole.None, UiRole.None, UiRole.None, UiRole.None, ToneOf(r.StateTone) },
                    SortKeys = new[] { 0L, r.Mbps, r.GoingMoney, r.WhenDay, 0L }
                };
            }
            m.LinesTable = new UiDataTableModel
            {
                Columns = new[]
                {
                    Col(w.T("reallife_net_lines_col_buyer", "Buyer"), UiCellKind.Tile, 0f),
                    Col(w.T("reallife_net_lines_col_size", "Size"), UiCellKind.Text, UiTokens.S16 * 1.5f),
                    Col(w.T("reallife_net_lines_col_price", "Price a month"), UiCellKind.Text, UiTokens.S16 * 2f),
                    Col(w.T("reallife_net_lines_col_when", "Closes or ends"), UiCellKind.Text, UiTokens.S16 * 2f),
                    Col(w.T("reallife_net_lines_col_state", "State"), UiCellKind.Chip, UiTokens.S16 * 3f)
                },
                Rows = rows, RowCount = rows.Length, Selected = rows.Length > 0 ? Math.Max(0, Math.Min(rows.Length - 1, v.Line)) : -1,
                EmptyTitle = w.T("reallife_net_lines_empty_title", "No line tenders yet"),
                EmptyBody = w.T("reallife_net_lines_empty", "No line tenders yet. They show here once a cloud firm puts one out, if Competing line providers is on."),
                EmptyIcon = UiIcon.Handshake
            };
            m.LinesCard = LinesCard(l, rows.Length > 0 ? list[m.LinesTable.Selected] : null, w);
        }

        private static UtilitiesCard LinesCard(UtilityLinesFact l, UtilityLineFact r, UtilitiesWords w)
        {
            var card = new UtilitiesCard();
            var lines = new List<UtilitiesLine>(12);
            if (r == null)
            {
                card.Title = l.TabTitle;
                card.Heading = true;
                lines.Add(new UtilitiesLine { Value = l.TabIntro });
                for (int i = 0; l.TabNotes != null && i < l.TabNotes.Length; i++)
                {
                    lines.Add(new UtilitiesLine { Value = l.TabNotes[i] });
                }
                card.Lines = lines.ToArray();
                return card;
            }
            card.Title = r.Title;
            card.Sub = r.Intro;
            card.Chip = r.Chip;
            card.ChipTone = ToneOf(r.ChipTone);
            for (int i = 0; i < r.Labels.Length; i++)
            {
                lines.Add(new UtilitiesLine { Label = r.Labels[i], Value = r.Values[i], Ink = InkOf(i < r.Tones.Length ? r.Tones[i] : 0) });
            }
            for (int i = 0; i < r.Notes.Length; i++)
            {
                lines.Add(new UtilitiesLine { Value = r.Notes[i] });
            }
            card.Lines = lines.ToArray();
            if (r.CanGo)
            {
                card.Actions = new[]
                {
                    new UiActionModel
                    {
                        Label = w.T("reallife_net_lines_go", "Go to the desk"), Kind = UiButtonKind.Primary, Icon = UiIcon.Locate, Key = UiAction.Alt, Command = UtilitiesFace.LinesDesk, Arg = 0
                    }
                };
            }
            return card;
        }
    }
}
