using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UI.Smartphone;
using UnityEngine;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// The Group app in the game's frame (GameUi.AppShell), for a player with the RLO interface off: Overview, Companies, Deals, Synergies, Log and Boards tabs over a table, and the
    /// white box with what to do. The same facts (<see cref="HoldingFacts"/>) and the same lines (<see cref="HoldingView"/>) and the same director calls as the kit's pages. Nothing runs while it is closed;
    /// nothing per frame when it is open: a page is written again on a click or when the director says so.
    /// </summary>
    public sealed partial class HoldingApp
    {
        private static readonly string[] TabKeys =
        {
            "reallife_hold_tab_overview", "reallife_hold_tab_companies", "reallife_hold_tab_deals", "reallife_hold_tab_synergies", "reallife_hold_tab_log", "reallife_board_tab"
        };

        private readonly HoldingDirector _director;
        private readonly HoldingFacts _facts = new HoldingFacts();
        private readonly List<HoldingLine> _lines = new List<HoldingLine>(16);
        private readonly List<TableRow> _rows = new List<TableRow>(32);
        private readonly List<TableRow> _pool = new List<TableRow>(32);

        private AppShell _shell;
        private DataTable _table;
        private int _tab, _wanted = -1;
        private string _pick;           // a row's id: a business's place, "t:" and a deal's key, "p:" and a company's number, "b:" and a pair of companies, or "o:" and an owner
        private int _partnersFor;       // the company whose merger partners the Companies tab lists; 0 for the businesses
        private bool _ready;            // the director has read the game for this opening
        private bool _writing;          // a page is being written: a change it causes does not write it again

        public HoldingApp(HoldingDirector director)
        {
            _director = director;
        }

        /// <summary>The app's panel, asleep; null if the game's parts are not as expected (each has said so in Player.log).</summary>
        public GameObject Build(FullMenu menu, Transform dormant)
        {
            using var piece = SessionWatch.Piece("holding: the app being built from the game's MyEmployees");   // once per city: a few hundred objects copied in one frame
            _shell = AppShell.Make(menu, dormant, HoldingDirector.AppId);
            _table = DataTable.On(_shell, "Holding");
            if (_table == null || !_shell.SetTabCount(TabKeys.Length) || !_shell.SetColumns(HoldingTables.Lines))
            {
                return null;
            }
            _table.Money = amount => HoldingText.Money((long)amount);
            _table.SelectionLost = ClosePick;
            _table.onRowSelected.AddListener(row => UiClone.Safe(() => RowClicked(row)));
            for (int i = 0; i < TabKeys.Length; i++)
            {
                int tab = i;
                UiClone.Key(_shell.TabLabels[i], TabKeys[i]);
                UiClone.Rewire(_shell.Tabs[i], () => ShowTab(tab));
            }
            return _shell.Root;
        }

        private bool Showing => _shell != null && _shell.Root != null && _shell.Root.activeInHierarchy;

        /// <summary>The tab to show the next time the app opens.</summary>
        public void Want(int tab)
        {
            _wanted = Mathf.Clamp(tab, 0, TabKeys.Length - 1);
            if (Showing)
            {
                TakeWanted();
                Refresh();
            }
        }

        private void TakeWanted()
        {
            if (_wanted >= 0)
            {
                _tab = _wanted;
                _pick = null;
                _wanted = -1;
            }
        }

        public void Opened()
        {
            if (_shell == null || _table == null)
            {
                return;
            }
            TakeWanted();
            _ready = _director.AppOpened();
            Refresh();
        }

        public void Closed()
        {
            _ready = false;
        }

        public void Changed()
        {
            if (Showing && _ready && !_writing)
            {
                TakeWanted();
                Refresh();
            }
        }

        private void ShowTab(int tab)
        {
            if (tab != _tab || _pick != null)
            {
                _tab = tab;
                _pick = null;
                _partnersFor = 0;
                Refresh();
            }
        }

        // A row was clicked, or the kit selected the first row left after a filter took the picked one out.
        private void RowClicked(TableRow row)
        {
            if (row == null || !row.Pick)
            {
                _table.ClearSelection();
                return;
            }
            _pick = row.Id;
            Refresh();
        }

        // Nothing is picked any more: Back was pressed, or a filter left no row to pick.
        private void ClosePick()
        {
            _pick = null;
            _table.ClearSelection();
            Refresh();
        }

        private void Refresh()
        {
            if (_shell == null || _table == null || _writing)
            {
                return;
            }
            _writing = true;
            try
            {
                for (int i = 0; i < _rows.Count; i++)
                {
                    _pool.Add(_rows[i]);
                }
                _rows.Clear();
                _shell.ShowTab(_tab);
                InfoBox box = _shell.Box;
                box.Clear();
                string selected = null;
                TableSpec spec = HoldingTables.Lines;
                _facts.PartnersFor = _tab == HoldingDirector.TabCompanies ? _partnersFor : 0;
                _facts.WantDeals = _tab == HoldingDirector.TabDeals;
                _facts.WantBoards = _tab == HoldingDirector.TabBoards;
                bool ready = _ready && _director.Facts(_facts) && SaveGameManager.Current != null;
                if (!ready)
                {
                    UiClone.Words(_shell.Header, HoldingText.T("reallife_hold_app"));
                    box.Title(HoldingText.T("reallife_hold_off_title"));
                    box.Note(HoldingText.T(_facts.OffKey.Length > 0 ? _facts.OffKey : "reallife_hold_off_waiting"));
                }
                else
                {
                    UiClone.Words(_shell.Header, HoldingText.T(_facts.Founding ? "reallife_hold_headline_unsigned" : "reallife_hold_headline", "companies", _facts.Companies.ToString(),
                        "pool", HoldingText.Money(_facts.Pool30), "have", _facts.ShopsNow.ToString(), "need", HoldingCatalogue.UnlockShops.ToString()));
                    switch (_tab)
                    {
                        case HoldingDirector.TabCompanies:
                            spec = Companies(box, ref selected);
                            break;
                        case HoldingDirector.TabDeals:
                            spec = Deals(box, ref selected);
                            break;
                        case HoldingDirector.TabSynergies:
                            spec = Synergies(box);
                            break;
                        case HoldingDirector.TabLog:
                            spec = Log(box);
                            break;
                        case HoldingDirector.TabBoards:
                            spec = Boards(box, ref selected);
                            break;
                        default:
                            Overview(box);
                            break;
                    }
                    // every page ends with the Guide's page, after its buttons
                    Meta.Guide.Point(box, _tab == HoldingDirector.TabBoards ? "reallife_meta_title_economy_boards" : "reallife_meta_title_economy_holding");
                }
                box.Done();
                _table.Show(spec, _rows, selected);
            }
            finally
            {
                _writing = false;
            }
        }

        // A row from the pool; the caller sets its cells.
        private TableRow Row(string id, bool pick)
        {
            TableRow row;
            if (_pool.Count > 0)
            {
                row = _pool[_pool.Count - 1];
                _pool.RemoveAt(_pool.Count - 1);
            }
            else
            {
                row = new TableRow();
            }
            row.Reset(id);
            row.Pick = pick;
            _rows.Add(row);
            return row;
        }

        private static CellTone Tone(HoldingTone tone)
        {
            return tone == HoldingTone.Good ? CellTone.Green : tone == HoldingTone.Warn ? CellTone.Yellow : tone == HoldingTone.Bad ? CellTone.Red : CellTone.Plain;
        }

        // A line of words where a table has nothing to list.
        private void Say(string id, string words)
        {
            TableRow row = Row(id, false);
            row.Info = true;
            row.A = words;
        }

        private void Lines(List<HoldingLine> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                TableRow row = Row("line" + i, false);
                row.Set(0, lines[i].Label);
                row.Set(1, lines[i].Value, lines[i].Check && !lines[i].Met ? CellTone.Yellow : Tone(lines[i].Tone));
            }
        }

        /// <summary>Leaves the list of merger partners for the businesses.</summary>
        private void StopPartners()
        {
            _partnersFor = 0;
            _pick = null;
            _table.ClearSelection();
            Refresh();
        }

        /// <summary>Opens the boards' talks of two companies and shows the Boards tab, where they stand or the reason is.</summary>
        private void OpenTalks(int a, int b)
        {
            BoardActions.Open(a, b);
            _tab = HoldingDirector.TabBoards;
            _pick = null;
            _partnersFor = 0;
            _table.ClearSelection();
            Refresh();
        }

        /// <summary>Lists the merger partners of a company on the Companies tab.</summary>
        private void StartPartners(int entity)
        {
            _partnersFor = entity;
            _pick = null;
            _table.ClearSelection();
            Refresh();
        }

        private void BackButton(InfoBox box)
        {
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_hold_back", ClosePick);
        }
    }
}
