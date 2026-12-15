using System;
using System.Collections.Generic;
using Extensions;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Ui
{
    public sealed partial class EstateLive
    {
        /// <summary>The Market tab's second table: the pick that shows every building the game lets for rent.</summary>
        internal const string ToLetPick = "tolet";

        private sealed partial class Page
        {
            // ------------------------------------------------------------------------------------------------- to let

            // Every building the game lets for rent, as a table of the Market tab: filters for the district, the use and the size, a sort on the size, the rent, the rent a
            // square metre and the traffic. A press on a row takes the player to the building on the city map, where the game's own panel and button rent it; nothing here rents.
            // COST: the rows are written when the page is (a press, a sort, a day), from the list EstateGame.ToLet read once; nothing a frame.
            private void ToLet()
            {
                IReadOnlyList<ToLetListing> list = EstateGame.ToLet();
                var rows = new List<UiDataRow>(list.Count);
                var keys = new List<string>(list.Count);
                var locate = new List<int>(list.Count);
                var where = new List<string>(list.Count);   // each row's district, for the first filter
                for (int i = 0; i < list.Count; i++)
                {
                    ToLetListing l = list[i];
                    int per = ToLetRules.PerSqmMilli(l.RentDay, l.Sqm);
                    string at = l.Place;
                    locate.Add(_runs.Do(() => EstateGame.ShowOnMap(at)));
                    where.Add(EstateText.District(l.District));
                    rows.Add(new UiDataRow
                    {
                        Cells = new[] { EstateGame.NameOf(at), EstateText.T("reallife_ui_estate_sqm", "area", l.Sqm.ToString(Inv)), Money(l.RentDay), PerSqm(per),
                            l.Traffic.ToString(Inv), string.Empty },
                        Values = new[] { (int)UseIcon(l.Use), 0, 0, 0, l.Traffic, (int)UiIcon.Locate },
                        Tones = new[] { UiRole.None, UiRole.None, UiRole.None, UiRole.None, UiRole.None, UiRole.None },
                        Subs = new[] { EstateText.Pair(EstateText.Use(l.Use), EstateText.District(l.District)), null, null, null, null, null },
                        SortKeys = new long[] { N, l.Sqm, l.RentDay, per, l.Traffic, N },
                        Kinds = new[] { 0, l.Use, ToLetRules.Band(l.Sqm) }
                    });
                    keys.Add("tl:" + at);
                }
                var cols = new[]
                {
                    new UiDataColumn { Title = EstateText.T("reallife_ui_estate_col_building"), Kind = UiCellKind.Tile, Width = 0f },
                    new UiDataColumn { Title = EstateText.T("reallife_estate_col_tolet_size"), Kind = UiCellKind.Figure, Width = 112f },
                    new UiDataColumn { Title = EstateText.T("reallife_estate_col_tolet_rent"), Kind = UiCellKind.Money, Width = 128f },
                    new UiDataColumn { Title = EstateText.T("reallife_estate_col_tolet_sqm"), Kind = UiCellKind.Figure, Width = 128f },
                    new UiDataColumn { Title = EstateText.T("reallife_estate_col_tolet_traffic"), Kind = UiCellKind.Meter, Width = 136f },
                    new UiDataColumn { Title = string.Empty, Kind = UiCellKind.Action, Width = 56f }
                };
                TableChoice districts = Districts(rows, where, "reallife_tab_all_districts");
                var sizes = new TableChoice
                {
                    All = EstateText.T("reallife_estate_tolet_all_sizes"),
                    Options = new[]
                    {
                        EstateText.T("reallife_estate_tolet_size_small", "most", (ToLetRules.SmallBelow - 1).ToString(Inv)),
                        EstateText.T("reallife_estate_tolet_size_medium", "least", ToLetRules.SmallBelow.ToString(Inv), "most", (ToLetRules.LargeFrom - 1).ToString(Inv)),
                        EstateText.T("reallife_estate_tolet_size_large", "least", ToLetRules.LargeFrom.ToString(Inv))
                    }
                };
                TableShape(UiIcon.Key, EstateText.T("reallife_estate_tolet_title"), EstateText.T("reallife_ui_estate_tolet_sub", "count", rows.Count.ToString(Inv)), null, null, cols, rows, keys,
                    null, EstateText.T("reallife_ui_estate_tolet_empty_title"), EstateText.T("reallife_ui_estate_tolet_empty_body"),
                    new[] { districts, Choice("reallife_tab_all_kinds", "reallife_estate_use_homes", "reallife_estate_use_shops", "reallife_estate_use_offices", "reallife_estate_use_storage"),
                        sizes }, null, EstateText.T("reallife_estate_empty_tolet"));
                _m.RowRuns = Ordered(locate);
                _m.RowGo = _m.RowRuns;   // a press on a row goes the same way its Locate button does
                _m.Notes = new[] { EstateText.T("reallife_ui_estate_tolet_note") };
                _m.TableLink = EstateText.T("reallife_ui_estate_tolet_for_sale");
                _m.TableLinkRun = _runs.Do(() => Show(() =>
                {
                    _v.Pick = null;
                    _v.Offset = 0f;
                }));
            }

            // The rent for a square metre a day, from thousandths, in the game's own money words.
            private static string PerSqm(int milli) => milli > 0 ? ((float)milli / 1000f).ToCurrencyFormat() : string.Empty;
        }
    }
}
