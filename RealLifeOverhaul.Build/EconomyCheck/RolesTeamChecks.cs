using System;
using System.Collections.Generic;
using RealLifeOverhaul.Ui;

// A player (avioreyt, 1 Dec 2026): Open Roles' Team page did not show all the employees past a certain number (the tab said 163), they asked for a way to pick one business, and
// the row of buttons ran off the left edge of the window with several firms. The kit's page listed only the first 60 people (a cap that cut silently), had no business filter
// (the old interface has had one), and laid its page buttons and chips right to left with no end, so a firm's switch each pushed them past the window. A raise for the team and a
// move of roles reach only the people shown, which the page never said once a filter was on. This runs the game-free page builder and tool row, and reads the sources.
internal static partial class Program
{
    private static void RolesTeam37()
    {
        RolesTeamPage();
        RolesTeamToolRow();
        RolesTeamSources();
    }

    private static WorkTab RolesTeamTab(int people, int firms, int chips)
    {
        var t = new WorkTab { Shape = WorkShape.Table, Search = "Search people", AllWord = "All businesses" };
        t.Columns = new[] { new UiDataColumn { Title = "Name", Kind = UiCellKind.Person }, new UiDataColumn { Title = "Role", Kind = UiCellKind.Text, Width = 232f } };
        var names = new string[chips];
        for (int c = 0; c < chips; c++)
        {
            names[c] = "Firm " + (c + 1);
        }
        t.Chips = names;
        for (int i = 0; i < people; i++)
        {
            t.Rows.Add(new WorkRow { Id = i, Person = "Person " + i, Name = "Person " + i, Sub = "Firm " + (i % firms + 1), Group = i % firms, Cells = new string[] { null, "Engineer" },
                Values = new int[] { 0, 0 } });
        }
        return t;
    }

    private static WorkApp RolesTeamApp(WorkTab t)
    {
        return new WorkApp { Ready = true, Nav = new[] { new UiNavEntry { Label = "Team" } }, Tabs = new[] { t } };
    }

    private static void RolesTeamPage()
    {
        WorkTab all = RolesTeamTab(163, 4, 4);
        UtilitiesWords words = EnglishWords;
        WorkPage everyone = WorkTabPages.Build(RolesTeamApp(all), new WorkView(), words);
        Check(everyone.Table != null && everyone.Table.RowCount == 163, "roles team: a team of 163 lists all 163 (the page stopped at 60)");
        var firm = new WorkView { Filter = 2 };
        WorkPage second = WorkTabPages.Build(RolesTeamApp(all), firm, words);
        int expect = 0;
        for (int i = 0; i < 163; i++)
        {
            expect += i % 4 == 1 ? 1 : 0;
        }
        Check(second.Table.RowCount == expect && expect > 0 && expect < 163, "roles team: the second business's chip lists only its people (" + second.Table.RowCount + " of 163)");
        bool onlyFirm = true;
        for (int i = 0; i < second.Table.RowCount; i++)
        {
            onlyFirm &= second.Table.Rows[i].Sub == "Firm 2";
        }
        Check(onlyFirm, "roles team: every row under a business's chip is of that business");
        var queried = new WorkView { Filter = 2, Query = "Person 1" };
        WorkPage both = WorkTabPages.Build(RolesTeamApp(all), queried, words);
        Check(both.Table.RowCount > 0 && both.Table.RowCount < second.Table.RowCount, "roles team: the business chip and the search narrow together");
        // a business sold leaves no chip for the number the view still holds: the list shows everybody, as All does, never an empty table with nothing to clear it
        WorkTab one = RolesTeamTab(20, 1, 0);
        WorkPage stale = WorkTabPages.Build(RolesTeamApp(one), new WorkView { Filter = 3 }, words);
        Check(stale.Table.RowCount == 20, "roles team: a chip number the page no longer has shows everyone (" + stale.Table.RowCount + " of 20)");
    }

    // Every button of the tool row stands inside the row, however many a page has (a firm's switch each, six of them, beside the raise and the matching switch) and however many chips.
    private static void RolesTeamToolRow()
    {
        foreach (int chips in new[] { 0, 3, 14 })
        {
            foreach (float width in new[] { 640f, 900f, 1300f })
            {
                var m = new WorkTableModel { SearchHint = "Search people", Query = string.Empty };
                m.Chips = new UiActionModel[chips == 0 ? 0 : chips + 1];
                for (int c = 0; c < m.Chips.Length; c++)
                {
                    m.Chips[c] = new UiActionModel { Label = (c == 0 ? "All businesses 163" : "A business called Number " + c + " 12"), Command = WorkCmd.Pick, Arg = 500 + c };
                }
                var labels = new List<string> { "Raise 20 shown by 5%", "Matching rivals' offers: on", "Move 26 to Front end engineer" };
                for (int f = 0; f < 6; f++)
                {
                    labels.Add("A longer firm name " + f + ": manager assigns roles, on");
                }
                m.PageActs = new UiActionModel[labels.Count];
                for (int a = 0; a < labels.Count; a++)
                {
                    m.PageActs[a] = new UiActionModel { Label = labels[a], Kind = UiButtonKind.Secondary, Command = WorkCmd.Pick, Arg = 900 + a, Key = UiAction.Count };
                }
                var scene = new UiScene();
                const float left = 120f;
                WorkTable.Lay(scene, UiAt.Screen, m, left, 80f, width, 900f, UiDefaultKeys.Keyboard);
                int seen = 0;
                string out_ = null;
                for (int n = 0; n < scene.NodeCount; n++)
                {
                    UiNode node = scene.Nodes[n];
                    if (node.Arg >= 900 && node.Command == WorkCmd.Pick)
                    {
                        seen++;
                        if (node.X < left - 0.5f || node.X + node.W > left + width + 0.5f)
                        {
                            out_ = "a button at " + node.X + " wide " + node.W + " in a row from " + left + " to " + (left + width);
                        }
                    }
                    else if (node.Arg >= 500 && node.Arg < 900 && node.Command == WorkCmd.Pick && (node.X < left - 0.5f || node.X + node.W > left + width + 0.5f))
                    {
                        out_ = "a chip at " + node.X + " wide " + node.W + " in a row from " + left + " to " + (left + width);
                    }
                }
                Check(seen == labels.Count && out_ == null, "roles team: with " + chips + " chips and 9 buttons, every button is drawn once and inside a row " + width + " wide" + (out_ == null ? string.Empty : ": " + out_));
            }
        }
    }

    private static void RolesTeamSources()
    {
        string people = ModSource(@"Ui\Work\RolesLive.People.cs"), moves = ModSource(@"Ui\Work\RolesLive.Moves.cs"), table = ModSource(@"Ui\Work\WorkTable.cs");
        string team = ModSource(@"Tech\People\RolesApp.Team.cs"), old = ModSource(@"Tech\People\RolesApp.Moves.cs"), cols = ModSource(@"Tech\People\RolesColumns.cs");
        Check(!people.Contains("< TeamRows") && people.Contains("TeamFirms(d)") && people.Contains("t.Chips = firms.ToArray()"),
            "roles team: the kit's Team page has no cap on the people it lists and a chip for each business");
        int shown = people.IndexOf("private static void ShownTeam", StringComparison.Ordinal);
        string shownBody = shown >= 0 ? people.Substring(shown, Math.Min(900, people.Length - shown)) : string.Empty;
        Check(shownBody.Contains("FirmChosen(") && shownBody.Contains("p.Business"), "roles team: the people a raise or a move reaches are those under the business chip and the search");
        Check(people.Contains("reallife_work_raise_shown") && people.Contains("reallife_roles_confirm_raise_title_in") && moves.Contains("reallife_roles_confirm_move_title_in") && moves.Contains("reallife_roles_move_lbl_scope"),
            "roles team: with a filter on, the kit's raise button, the questions and the move's preview say how many and which business");
        Check(team.Contains("ScopeNote(box)") && old.Contains("ScopeNote(box)") && team.Contains("reallife_roles_confirm_raise_title_in") && old.Contains("reallife_roles_confirm_move_title_in")
              && cols.Contains(".Filter(\"reallife_tab_all_businesses\")"), "roles team: the old interface keeps its business filter and says what a raise or a move reaches under it");
        Check(table.Contains("ChipWidth(") && table.Contains("beside"), "roles team: the tool row wraps its chips and buttons instead of running past the window");
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        bool texts = en != null;
        foreach (string key in new[] { "reallife_roles_scope_business", "reallife_roles_scope_shown", "reallife_roles_confirm_raise_title_in", "reallife_roles_confirm_move_title_in", "reallife_roles_move_lbl_scope", "reallife_work_raise_shown" })
        {
            texts &= en.TryGetValue(key, out string text) && text.Length > 0 && !text.Contains('!') && !text.Contains((char)0x2014) && !text.Contains((char)0x2013) && !text.Contains(';');
        }
        Check(texts && en["reallife_roles_scope_business"].Contains("{business}") && en["reallife_roles_scope_business"].Contains("{count}") && en["reallife_roles_scope_business"].Contains("{total}")
              && en["reallife_roles_confirm_raise_title_in"].Contains("{business}") && en["reallife_roles_confirm_move_title_in"].Contains("{business}") && en["reallife_work_raise_shown"].Contains("{count}"),
            "roles team: the new texts are in en.json with their figures, no dash, no exclamation mark and no semicolon");
        Check(en != null && WhatsNewHas(en, "now lists everyone instead of stopping at 60"), "roles team: What's new tells of the fix");
    }
}
