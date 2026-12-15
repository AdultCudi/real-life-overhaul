using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Market tab's table of every building the game lets for rent, in the game's frame: the district and use filters, a sort on the size, the rent, the rent a
    /// square metre and the traffic. A click on a row takes the player to the building on the city map, where the game's own panel and button rent it; nothing here rents.
    /// The rows are written when the tab is (a click, a sort, an opening), from the list EstateGame.ToLet read once; nothing a frame.
    /// </summary>
    public sealed partial class EstateApp
    {
        private const string ToLetPick = "tolet";

        private bool ToLetShowing => _tab == EstateDirector.TabMarket && _pick == ToLetPick;

        private void OpenToLet()
        {
            _pick = ToLetPick;
            Refresh();
        }

        private void GoToLet(TableRow row)
        {
            _table.ClearSelection();
            EstateGame.ShowOnMap(row.Id.Substring("tl:".Length));
        }

        private void WriteToLet(InfoBox box, ref string selected)
        {
            IReadOnlyList<ToLetListing> list = EstateGame.ToLet();
            List<string> districts = EstateTables.ToLet.Filters[0].Names;
            districts.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                ToLetListing l = list[i];
                TableRow row;
                Pick("tl:" + l.Place, ref selected, out row);
                string district = EstateText.District(l.District);
                int per = ToLetRules.PerSqmMilli(l.RentDay, l.Sqm);
                row.Kind = KindOf(districts, district);
                row.Kind2 = l.Use;
                row.Set(0, EstateGame.NameOf(l.Place));
                row.Set(1, district);
                row.Set(2, EstateText.Use(l.Use));
                row.Set(3, EstateText.T("reallife_ui_estate_sqm", "area", l.Sqm.ToString()), l.Sqm);
                row.Set(4, EstateText.Money(l.RentDay), l.RentDay);
                row.Set(5, per > 0 ? EstateText.Money(per / 1000f) : string.Empty, per);
                row.Set(6, l.Traffic.ToString(), l.Traffic);
            }
            if (_rows.Count == 0)
            {
                Say("none", EstateText.T("reallife_estate_tolet_row_none"));
            }
            box.Title(EstateText.T("reallife_estate_tolet_title"));
            box.Chip(EstateText.T("reallife_ui_estate_tolet_sub", "count", list.Count.ToString()));
            box.Section("reallife_ibox_sec_how");
            box.Note(EstateText.T("reallife_estate_tolet_what"));
            BackButton(box.ButtonRow());
            Meta.Guide.Point(box, GuideTitle);
        }
    }
}
