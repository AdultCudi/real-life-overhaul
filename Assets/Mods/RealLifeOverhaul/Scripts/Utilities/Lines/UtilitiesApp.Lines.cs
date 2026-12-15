using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The Utilities app's Lines tab: the cloud firms' line tenders, the lines the broadband company holds and the last results, with the box for the row picked (the quotes, what the company would
    /// keep and its odds, where a bid is made). The bid itself is never an app button: it is made at the headquarters' desk, and the box only says where to go and sets the destination.
    /// Cost a frame: nothing. A page is written when the app is opened, a row is picked or the market changes, and nothing runs while the app is closed.
    /// </summary>
    public sealed partial class UtilitiesApp
    {
        private readonly List<LineRowView> _lineRows = new List<LineRowView>(24);
        private readonly LineBoxView _lineBox = new LineBoxView();

        private static CellTone Tone(LineTone tone)
        {
            return tone == LineTone.Green ? CellTone.Green : tone == LineTone.Yellow ? CellTone.Yellow : tone == LineTone.Red ? CellTone.Red : CellTone.Plain;
        }

        private void WriteLines(InfoBox box, UtilitiesState state, ref string selected)
        {
            LineMarketDirector lines = _director.Lines;
            if (lines == null)
            {
                box.Title(UtilitiesText.T("reallife_net_lines_box_title"));
                box.Note(UtilitiesText.T("reallife_net_lines_box_off"));
                return;
            }
            lines.Rows(_lineRows);
            string picked = null;
            for (int i = 0; i < _lineRows.Count; i++)
            {
                LineRowView v = _lineRows[i];
                TableRow row = Row(v.Id);
                row.Pick = true;
                row.Kind = (int)v.Kind;
                if (v.Id == _pick)
                {
                    selected = v.Id;
                    picked = v.Id;
                }
                row.Set(0, v.Buyer);
                row.Set(1, v.District);
                row.Set(2, v.Size, v.Mbps);
                row.Set(3, v.Going, v.GoingMoney);
                row.Set(4, v.When, v.WhenDay);
                row.Set(5, v.State, Tone(v.Tone));
            }
            if (picked == null)
            {
                _pick = null;
            }
            UiClone.Words(_shell.Header, lines.Headline());
            lines.Box(picked, _lineBox);
            box.Title(_lineBox.Title);
            if (_lineBox.Chip.Length > 0)
            {
                box.Chip(_lineBox.Chip, Tone(_lineBox.ChipTone));
            }
            if (_lineBox.Intro.Length > 0)
            {
                box.Line(_lineBox.Intro);
            }
            for (int i = 0; i < _lineBox.Lines.Count; i++)
            {
                LineBoxLine l = _lineBox.Lines[i];
                box.RowWords(l.Label, l.Value, Tone(l.Tone));
            }
            for (int i = 0; i < _lineBox.Notes.Count; i++)
            {
                box.Note(_lineBox.Notes[i]);
            }
            Transform buttons = box.ButtonRow();
            if (_lineBox.CanGo)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_net_lines_go", () => UiClone.Safe(() =>
                {
                    if (!lines.GoToDesk(out string why))
                    {
                        UtilitiesText.Toast(NotificationType.Warning, UtilitiesText.T(why), 8f);
                    }
                }));
            }
            if (picked != null)
            {
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_util_box_back", Back);
            }
            Meta.Guide.Point(box, GuideTitle);
        }
    }
}
