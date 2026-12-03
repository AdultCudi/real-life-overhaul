using System;
using System.Collections.Generic;
using RealLifeOverhaul.Ui;

// The kit's BizMan and staff screens against the game's own (the purchasing agents' tab says why no plan is added, an employee's card on
// hover and focus where a person is shown for placing) and the eight screens whose pictures showed cut text and empty columns: a table
// leaves out a column nobody has a value in, a blank cell is a dash, a name wider than its column takes a second line, a head's word is
// never split, a lead's sentence has its room, a count has its thousands separator. Read from the sources where the screen is game UI.
internal static partial class Program
{
    private static void UiBizman20Checks()
    {
        // The purchasing tab: the game has no Add plan there (plans start in the importer's phone call, one to a seated agent, with a rented
        // warehouse in use), so the kit says what is missing and what to do, from the same facts the game's own refusal reads.
        Check(BizManRules.PurchasingNoteKey(false, 3) == "reallife_ui_bizops_buy_note_warehouse" && BizManRules.PurchasingNoteKey(true, 0) == "reallife_ui_bizops_buy_note_agent"
              && BizManRules.PurchasingNoteKey(true, 2) == "reallife_ui_bizops_buy_note_free", "bizman20: the purchasing note names the warehouse, the agent or the free agents as the case is");
        string managers = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs");
        string buying = MemberText(managers, "private void Purchasing(BizManBusiness b, BizOpsModel o)");
        Check(buying.Contains("PurchasingNote(b)") && buying.Contains("o.PlansNote = why;") && buying.Contains("Plans(Get<ReorderableList>(GameContract.BuyPlanOrder, list), null,"),
            "bizman20: the purchasing tab has no Add plan of its own (the game has none) and says why under its plans");
        string note = MemberText(managers, "private static string PurchasingNote(BizManBusiness b)");
        Check(note.Contains("ba:buildingtype_warehouse") && note.Contains("ba:businesstype_empty") && note.Contains("ba:skill_purchasingagent") && note.Contains("IsAssignedToAnyWorkShift()")
              && note.Contains("GetAssignedPlanForPurchasingAgent"), "bizman20: the note counts the game's own conditions: a warehouse in use, a seated purchasing agent, no plan yet");
        string pages = ModSource(@"Ui\BizManPages.Ops.cs");
        Check(pages.Contains("o.PlansNote") && ModSource(@"Ui\BizMan\Ops\BizManScreen.Ops.cs").Contains("o.PlansNote = o.PlansTitle"), "bizman20: the note is drawn under the plans and emptied with the page");
        foreach (string key in new[] { "reallife_ui_bizops_buy_note_warehouse", "reallife_ui_bizops_buy_note_agent", "reallife_ui_bizops_buy_note_free", "reallife_ui_cons_lead_found_title",
                     "reallife_ui_cons_lead_office_title" })
        {
            Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
            Check(ModSource(@"Ui\UiScreens.BizOps.cs").Contains(key) || ModSource(@"Ui\UiScreens.Construction.cs").Contains(key), "bizman20: " + key + " is named in its screen's keys");
            Check(en != null && (!en.TryGetValue(key, out string words) || (!words.Contains('!') && !words.Contains((char)0x2014) && !words.Contains((char)0x2013))),
                "bizman20: " + key + " has no dash and no exclamation mark");
        }

        // The employee's card: built from the reads of the game's own EmployeeTooltip, and asked for where a person is shown to be placed.
        string card = MemberText(ModSource(@"Ui\Tooltips\TooltipEmployee.cs"), "internal static bool Make(UiTooltipModel into, EmployeeInstance e, bool schedule)");
        Check(card.Contains("common_years_amount") && card.Contains("common_hours_per_week") && card.Contains("skill.GetRoundedValue()") && card.Contains("JobDemandHelper.GetByName(e.demands[i])")
              && card.Contains("d.PriorityLocalizeKey") && card.Contains("d.Fulfilled(e, null)") && card.Contains("ScheduleHelper.GetOverworkedDays(e)")
              && card.Contains("bizman_schedule_employee_overworked_days") && card.Contains("awaiting_replacement_from_headhunter") && card.Contains("Extend(into, e);"),
            "bizman20: a person's card reads what the game's employee tooltip reads: years, hours, mood, skills, asks with their priority and whether met, overworked days");
        string host = ModSource(@"Ui\UiHost.cs");
        Check(InOrder(MemberText(host, "private void PointerEntered(int node)"), "PersonCard(node);") && host.Contains("PersonCard(_view.Focus);"),
            "bizman20: a person's card shows on the mouse resting on a target and on the pad's focus coming to it");
        string schedule = ModSource(@"Ui\BizMan\Ops\BizManScreen.Schedule.cs");
        string at = MemberText(schedule, "public string PersonAt(int command, int arg, out bool schedule)");
        Check(at.Contains("UiBoard.ShiftCommand") && at.Contains("BizManPages.Crew + UiDataTable.Row") && at.Contains("BizManPages.People + UiDataTable.Row") && at.Contains("_dragged != null"),
            "bizman20: the schedule gives the card on a shift, on a name beside the board and on a name in the picker, never while a shift is held");
        Check(ModSource(@"Ui\BizMan\BizManScreen.cs").Contains("IUiPersonTip") && ModSource(@"Ui\Company\CompanyScreen.cs").Contains("IUiPersonTip")
              && ModSource(@"Ui\Company\CompanyLive.Rota.cs").Contains("Who = sheet.Workers[wk].id"), "bizman20: the schedule, and the Company app's Staff and Rota, ask for the card");
        UiTooltipRules.BesideRow(100f, 200f, 300f, 40f, 240f, 200f, 1920f, 1080f, 8f, out float bx, out float by);
        UiTooltipRules.BesideRow(1800f, 1000f, 300f, 40f, 240f, 200f, 1920f, 1080f, 8f, out float cx, out float cy);
        Check(bx == 100f && by > 240f && cx + 240f <= 1920f && cy + 200f <= 1000f, "bizman20: a row's card stands under the row, or over it where the screen ends, inside the screen");

        // Columns: a blank one is left out with its sort and totals kept in step; a column with some values dashes the rest.
        var t = new UiDataTableModel
        {
            Columns = new[]
            {
                new UiDataColumn { Title = "Good", Kind = UiCellKind.Text }, new UiDataColumn { Title = "Month", Kind = UiCellKind.Trend, Width = 104f },
                new UiDataColumn { Title = "Today", Kind = UiCellKind.Money, Width = 96f }
            },
            Rows = new[]
            {
                new UiDataRow { Cells = new[] { "Bread", "", "$2.00" }, Values = new[] { 0, 0, 0 } },
                new UiDataRow { Cells = new[] { "Milk", "", "" }, Values = new[] { 0, 0, 0 } }
            },
            RowCount = 2, SortColumn = 2, Totals = new[] { "", "", "$2.00" }
        };
        int gone = UiDataTableRules.LeaveOutBlank(t);
        Check(gone == 1 && t.Columns.Length == 2 && t.Columns[1].Title == "Today" && t.Rows[0].Cells[1] == "$2.00" && t.SortColumn == 1 && t.Totals[1] == "$2.00" && t.Rows[0].Values.Length == 2,
            "bizman20: a column no row has a value in is left out, the sort, the totals and the rows' arrays stay in step");
        int dashed = UiDataTableRules.DashBlank(t);
        Check(dashed == 1 && t.Rows[1].Cells[1] == "-", "bizman20: a cell a column does not apply to in a row is a dash where other rows have a value");
        var none = new UiDataTableModel
        {
            Columns = new[] { new UiDataColumn { Title = "A", Kind = UiCellKind.Text }, new UiDataColumn { Title = "Needs a day", Kind = UiCellKind.Figure } },
            Rows = new[] { new UiDataRow { Cells = new[] { "x", "" } } }, RowCount = 1
        };
        Check(UiDataTableRules.DashBlank(none) == 0 && UiDataTableRules.DashBlank(none, 1, true) == 1 && none.Rows[0].Cells[1] == "-", "bizman20: a table that keeps its columns dashes a column of blanks when asked");
        string live = ModSource(@"Ui\News\NewsLive.cs");
        Check(Occurs(live, "UiDataTableRules.LeaveOutBlank(") == 2, "bizman20: the Economy's prices and districts tables leave out a week or a month the book does not hold yet");
        Check(ModSource(@"Ui\Work\RolesLive.cs").Contains("Cells = new[] { null, w.T(\"common_unknown\", \"Unknown\"), w.T(\"common_unknown\", \"Unknown\"),")
              && ModSource(@"Ui\Services\ServicesLive.Round.cs").Contains("DashBlank(t, 1, true, ServicesText.T(\"reallife_ui_cell_none\"))")
              && ModSource(@"Ui\Money\UtilitiesBuild.cs").Contains("w.Money(a.Owed),") && ModSource(@"Ui\Money\UtilitiesBuild.cs").Contains("w.T(\"reallife_ui_cell_none\", \"None\")"),
            "bizman20: a rival's ad says Unknown for its posts and applicants, services and utilities say None, and an amount owed is an amount, never a bare dash");

        // A narrow table: its tile column's head word is not split, and a name wider than its room takes a second line, whole.
        var narrow = new UiDataTableModel
        {
            Columns = new[]
            {
                new UiDataColumn { Title = "District", Kind = UiCellKind.Tile }, new UiDataColumn { Title = "Pull", Kind = UiCellKind.Meter, Width = 104f },
                new UiDataColumn { Title = "Rent a day", Kind = UiCellKind.Text, Width = 110f }
            },
            Rows = new[]
            {
                new UiDataRow { Cells = new[] { "Garment District", "53", "$41" }, Values = new[] { (int)UiIcon.MapPin, 53, 0 } },
                new UiDataRow { Cells = new[] { "Hell's Kitchen", "189", "$85" }, Values = new[] { (int)UiIcon.MapPin, 100, 0 } }
            },
            RowCount = 2
        };
        var s = new UiScene();
        s.Begin("narrow", 1920f, 1080f, true);
        UiDataTable.Lay(s, UiAt.Screen, narrow, 100f, 100f, 430f, 300f, UiDefaultKeys.Keyboard);
        int cut = 0, whole = 0, split = 0;
        string seen = string.Empty;
        for (int i = 0; i < s.ItemCount; i++)
        {
            ref UiItem it = ref s.Items[i];
            cut += it.Kind == UiKind.Text && it.Text != null && it.Text.Contains("...") ? 1 : 0;
            if (it.Kind == UiKind.Text && it.Text != null && (it.Text.StartsWith("Garm") || it.Text.StartsWith("Hell")))
            {
                seen += it.Text + "@" + (int)it.W + "x" + (int)it.H + ";";
            }
            whole += it.Kind == UiKind.Text && (it.Text == "Garment District" || it.Text == "Hell's Kitchen") ? 1 : 0;
            split += it.Kind == UiKind.Text && it.Text == "District" && UiTextRules.Lines(it.Text, it.Style, it.W, 0, out float _) > 1 ? 1 : 0;
        }
        var found = new List<string>();
        int unfit = UiCheckRules.Unfit(s, line => found.Add(line));
        Check(cut == 0 && whole == 2 && split == 0 && unfit == 0, "bizman20: in a narrow table a district's name is whole on one line or two, and the head's word is not split (cut " + cut + ", whole " + whole
            + ", split " + split + ", seen " + seen + ", unfit " + string.Join(" | ", found) + ")");

        // Columns that share the width are given what their words need: the bank's cards table (every column shared) and the purchasing table (nine columns of
        // their own width and a tile for the name) at a full HD page's width keep every name whole, none cut and no cell run out of the table.
        var cards = new UiDataTableModel
        {
            Columns = new[]
            {
                new UiDataColumn { Title = "Cards for", Kind = UiCellKind.Text }, new UiDataColumn { Title = "Cards", Kind = UiCellKind.Figure },
                new UiDataColumn { Title = "Limit", Kind = UiCellKind.Figure }, new UiDataColumn { Title = "Balance", Kind = UiCellKind.Figure },
                new UiDataColumn { Title = "In arrears", Kind = UiCellKind.Figure }, new UiDataColumn { Title = "Defaults a year", Kind = UiCellKind.Figure },
                new UiDataColumn { Title = "Waiting", Kind = UiCellKind.Figure }, new UiDataColumn { Title = "Issuing", Kind = UiCellKind.Chip }
            },
            Rows = new[]
            {
                new UiDataRow { Cells = new[] { "Starter (Young adults)", "0", "$304", "$0", "$0", "27%", "0", "no" }, Values = new int[8], Tones = new UiRole[8] },
                new UiDataRow { Cells = new[] { "Gold (People with means)", "0", "$4,064", "$0", "$0", "2%", "0", "yes" }, Values = new int[8], Tones = new UiRole[8] },
                new UiDataRow { Cells = new[] { "Corporate (Established companies)", "0", "$25,400", "$0", "$0", "2%", "0", "yes" }, Values = new int[8], Tones = new UiRole[8] }
            },
            RowCount = 3
        };
        string[] cardNames = { "Starter (Young adults)", "Gold (People with means)", "Corporate (Established companies)" };
        int cardCut = 0, cardWhole = 0;
        float cardRight = 0f;
        string cardEdge = string.Empty, cardSeen = string.Empty;
        var cs = new UiScene();
        cs.Begin("cards", 1920f, 1080f, true);
        UiDataTable.Lay(cs, UiAt.Screen, cards, 100f, 100f, 880f, 300f, UiDefaultKeys.Keyboard);
        for (int i = 0; i < cs.ItemCount; i++)
        {
            ref UiItem it = ref cs.Items[i];
            cardCut += it.Kind == UiKind.Text && it.Text != null && (it.Text.Contains("...") || it.Text.Contains(UiTextRules.Ellipsis)) ? 1 : 0;
            cardWhole += it.Kind == UiKind.Text && Array.IndexOf(cardNames, it.Text) >= 0 && UiTextRules.Fits(it.Text, it.Style, it.W) ? 1 : 0;
            if (it.Kind == UiKind.Text && it.X + it.W > cardRight)
            {
                cardRight = it.X + it.W;
                cardEdge = it.Text + "@" + (int)it.X + "+" + (int)it.W;
            }
            cardSeen += it.Kind == UiKind.Text && it.Text != null && it.Text.IndexOf('(') > 0 ? it.Text + "@" + (int)it.W + "x" + UiTextRules.Lines(it.Text, it.Style, it.W, 0, out float _) + ";" : string.Empty;
        }
        Check(cardCut == 0 && cardWhole == 3 && cardRight <= 980.5f,
            "bizman20: the bank's cards table gives its first column the room its names need (cut " + cardCut + ", whole " + cardWhole + ", right edge " + (int)cardRight + " of 980 " + cardEdge + " " + cardSeen + ")");
        var buy = new UiDataTableModel
        {
            Columns = new[]
            {
                new UiDataColumn { Title = "Product", Kind = UiCellKind.Tile }, new UiDataColumn { Title = "Target", Kind = UiCellKind.Figure, Width = 96f },
                new UiDataColumn { Title = "Price", Kind = UiCellKind.Money, Width = 128f }, new UiDataColumn { Title = "Warehouse stock", Kind = UiCellKind.Figure, Width = 136f },
                new UiDataColumn { Title = "Weekly limit", Kind = UiCellKind.Figure, Width = 88f }, new UiDataColumn { Title = "Index", Kind = UiCellKind.Figure, Width = 72f },
                new UiDataColumn { Title = "Ordered last week", Kind = UiCellKind.Figure, Width = 96f }, new UiDataColumn { Title = "Sold last week", Kind = UiCellKind.Figure, Width = 88f },
                new UiDataColumn { Title = "Designated warehouse", Kind = UiCellKind.Text, Width = 200f }
            },
            Rows = new[]
            {
                new UiDataRow { Cells = new[] { "Chocolate Croissants", "10000", "$18,605.34", "7763", "25,000", "1.3", "10,000", "13,250", "Nexus Storage" }, Values = new[] { (int)UiIcon.Package, 0, 0, 0, 0, 0, 0, 0, 0 } },
                new UiDataRow { Cells = new[] { "Smoked Salmon Bagels", "3000", "$11,750.65", "3000", "25,000", "1.1", "3,000", "827", "Nexus Storage" }, Values = new[] { (int)UiIcon.Package, 0, 0, 0, 0, 0, 0, 0, 0 } }
            },
            RowCount = 2
        };
        var bs = new UiScene();
        bs.Begin("buy", 1920f, 1080f, true);
        UiDataTable.Lay(bs, UiAt.Screen, buy, 100f, 100f, 990f, 300f, UiDefaultKeys.Keyboard);
        int buyCut = 0, buyName = 0;
        float buyRight = 0f;
        for (int i = 0; i < bs.ItemCount; i++)
        {
            ref UiItem it = ref bs.Items[i];
            buyCut += it.Kind == UiKind.Text && it.Text != null && (it.Text.Contains("...") || it.Text.Contains(UiTextRules.Ellipsis)) ? 1 : 0;
            buyName += it.Kind == UiKind.Text && (it.Text == "Chocolate Croissants" || it.Text == "Smoked Salmon Bagels") && UiTextRules.Lines(it.Text, it.Style, it.W, 0, out float _) <= 2 ? 1 : 0;
            buyRight = Math.Max(buyRight, it.Kind == UiKind.Text ? it.X + it.W : 0f);
        }
        Check(buyCut == 0 && buyName == 2 && buyRight <= 1090.5f,
            "bizman20: the purchasing table at 990 px keeps its product names whole and no cell past its right edge (cut " + buyCut + ", names " + buyName + ", right edge " + (int)buyRight + " of 1090)");
        var wide = new float[3];
        UiDataTableWidths.Fill(new[] { 100f, 100f, 100f }, new[] { true, true, true }, new[] { false, false, false }, 600f, wide);
        var uneven = new float[3];
        UiDataTableWidths.Fill(new[] { 400f, 64f, 64f }, new[] { true, true, true }, new[] { false, false, false }, 600f, uneven);
        var crowded = new float[2];
        UiDataTableWidths.Fill(new[] { 300f, 100f }, new[] { true, true }, new[] { false, false }, 200f, crowded);
        var figures = new float[3];
        UiDataTableWidths.Fill(new[] { 400f, 80f, 80f }, new[] { true, true, true }, new[] { false, true, true }, 400f, figures);
        Check(wide[0] == wide[1] && wide[1] == wide[2] && wide[0] >= 192f && uneven[0] >= 400f && uneven[1] == uneven[2] && uneven[0] + uneven[1] + uneven[2] <= 600.5f
              && crowded[0] > crowded[1] && crowded[0] + crowded[1] <= 200.5f && figures[1] == 80f && figures[2] == 80f && figures[0] <= 240f,
            "bizman20: shared columns share equally where all fit, a column that needs more takes its need and the rest share what is left, and a crowded table splits by need");
        string tableSource = ModSource(@"Ui\UiDataTable.cs");
        string purchasing = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs");
        Check(tableSource.Contains("UiDataTableWidths.Squeeze(") && tableSource.Contains("UiDataTableWidths.Fill(") && purchasing.Contains("_good = row;   // a press on the chosen good keeps it")
              && !purchasing.Contains("_good = _good == row ? -1 : row;") && purchasing.Contains("o.RowsHold = _good < 0 && n > 0 ? GoodFormHold()"),
            "bizman20: a press on the chosen good in the purchasing table keeps it chosen and the room for its form is held, so the table does not jump");

        // The colour picker's frame is backed with the panel's colour and shows the colour chosen, as a swatch with its hex.
        string picker = ModSource(@"Ui\World\ColourPickerKit.cs");
        Check(UiColourRules.Rgb(0.4941f, 0.3608f, 0.1608f) == 0x7E5C29 && UiColourRules.Hex(0x7E5C29) == "#7E5C29" && UiColourRules.Hex(0x0000FF) == "#0000FF" && UiColourRules.Rgb(2f, -1f, 0.5f) == 0xFF0080
              && picker.Contains("typeof(Image)") && picker.Contains("SetAsFirstSibling()") && picker.Contains("UiColour.Of(UiRole.Panel, dark)") && picker.Contains("UiToolKind.Swatches")
              && picker.Contains("UiDraw.SwatchKey(rgb)") && ModSource(@"Core\GameContract.World2.cs").Contains("\"_colorSelected\""),
            "bizman20: the colour picker's frame is backed with the panel's colour, so the world does not show through it, and shows the chosen colour as a swatch with its hex");

        // The screens' own rooms.
        string face = ModSource(@"Ui\Construction\ConstructionFace.cs");
        Check(face.Contains("LeadLines = 3") && face.Contains("lead.Title, UiFlags.Label | UiFlags.Truncate | UiFlags.Middle") && face.Contains("lead.Body, UiFlags.Wrap | UiFlags.Label, LeadLines"),
            "bizman20: the construction lead's sentence wraps to its lines and its title is read by the fit check");
        string overview = ModSource(@"Construction\Live\ConstructionLive.Overview.cs");
        Check(overview.Contains("Body = office ? ConstructionText.T(\"reallife_bld_glance_found\"") && overview.Contains("\"reallife_ui_cons_lead_office_title\""), "bizman20: the construction start's long sentence is its body, a short line its title");
        string vent = ModSource(@"Ui\Ventures\VentFace.cs");
        Check(vent.Contains("UiTextRules.Width(b.Value ?? string.Empty, UiStyle.BodyStrong)") && vent.Contains("b.Run, b.Disabled, b.Hint, true);") && ModSource(@"Ui\UiDraw.Fields.cs").Contains("(whole ? UiFlags.Label"),
            "bizman20: a stepper's field is as wide as its figure needs and the fit check reads the figure");
        string day = ModSource(@"Ui\UiPlanDay.cs");
        Check(day.Contains("bool two = !UiTextRules.Fits(e.Title, UiStyle.Body, tw)") && day.Contains("UiFlags.Label | UiFlags.Wrap | UiFlags.Right, 2"), "bizman20: a later day's words take a second line before they are cut");
        string mine = ModSource(@"Ui\Estate\EstateLive.Mine.cs");
        Check(!mine.Contains("\"units\", units.ToString(Inv)") && !mine.Contains("\"units\", l.Units.ToString(Inv)") && mine.Contains("\"units\", l.Units.ToString(\"N0\", Inv)"),
            "bizman20: the estate's counts of units carry their thousands separator");
        Check("1911".Length == 4 && 1911.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) == "1,911", "bizman20: a count of 1911 is written 1,911");
    }
}
