using System;
using RealLifeOverhaul.Ui;

// Every Flare picker of the player's businesses holds all of them. A row of pills that cannot hold the businesses stands as one choice that opens a scrolling list, and a sheet's
// group of many chips does the same, so none of a dozen or twenty businesses is cut off (a player with 19 saw 10 on the business page and 6 to tag).
internal static partial class Program
{
    private static void FlareBusinessPickChecks()
    {
        UiWords en = UiWords("en");
        var scene = new UiScene();
        string bad = "none";
        foreach (int count in new[] { 3, 12, 30 })
        {
            var names = new string[count];
            for (int i = 0; i < count; i++)
            {
                names[i] = "Business number " + (i + 1);
            }
            foreach (bool open in new[] { false, true })
            {
                // The business page
                FlareFaceModel page = UiSamples.FlareSample(en, "business");
                page.Business.Picker = names;
                page.Business.Chosen = count - 1;
                page.Business.PickOpen = open;
                FlareFace.Lay(scene, UiFrame.FullMenu(16f / 9f, "Flare"), true, UiDefaultKeys.Keyboard, en, page);
                int pills = 0, openers = 0, rows = 0, listCount = 0;
                for (int k = 0; k < scene.NodeCount; k++)
                {
                    pills += scene.Nodes[k].Command == FlareFace.PickCommand && scene.Nodes[k].Layer == 0 ? 1 : 0;
                    openers += scene.Nodes[k].Command == FlareFace.PickOpenCommand ? 1 : 0;
                    rows += scene.Nodes[k].Command == FlareFace.PickCommand && scene.Nodes[k].Layer != 0 ? 1 : 0;
                }
                for (int l = 0; l < scene.ListCount; l++)
                {
                    listCount = Math.Max(listCount, scene.Lists[l].Count);
                }
                bool fits = FlareFace.PicksFit(names, 600f);
                if (count == 3 && (openers != 0 || pills != 3))
                {
                    bad = "three businesses are not three pills (" + pills + " pills, " + openers + " openers)";
                }
                else if (count == 30 && (openers != 1 || pills != 0 || (open && (rows == 0 || listCount != 30))))
                {
                    bad = "thirty businesses on the business page: " + openers + " openers, " + pills + " pills, " + rows + " rows, a list of " + listCount + (open ? " open" : " shut");
                }
                else if (count == 30 && fits)
                {
                    bad = "thirty names claimed to fit a row";
                }
                // The post sheet's tag a place and the hire sheet's business
                FlareFaceModel sheet = UiSamples.FlareSample(en, "compose_report");
                sheet.Sheet0.Groups = new[] { "Tag a place" };
                sheet.Sheet0.Chips = new[] { names };
                sheet.Sheet0.Chosen = new[] { 0 };
                sheet.Sheet0.OpenGroup = open ? 0 : -1;
                FlareFace.Lay(scene, UiFrame.FullMenu(16f / 9f, "Flare"), true, UiDefaultKeys.Keyboard, en, sheet);
                int chips = 0, folds = 0, options = 0;
                listCount = 0;
                for (int k = 0; k < scene.NodeCount; k++)
                {
                    chips += scene.Nodes[k].Command == FlareFace.SheetChipCommand ? 1 : 0;
                    folds += scene.Nodes[k].Command == FlareFace.SheetFoldCommand ? 1 : 0;
                    options += scene.Nodes[k].Command == FlareFace.SheetFoldOptionCommand ? 1 : 0;
                }
                for (int l = 0; l < scene.ListCount; l++)
                {
                    listCount = Math.Max(listCount, scene.Lists[l].Count);
                }
                if (count <= FlareFace.FoldChips && (chips != count || folds != 0))
                {
                    bad = count + " chips on a sheet are not all drawn as chips (" + chips + " chips, " + folds + " folds)";
                }
                else if (count > FlareFace.FoldChips && (chips != 0 || folds != 1 || (open && (options == 0 || listCount != count))))
                {
                    bad = count + " chips on a sheet: " + chips + " chips, " + folds + " folds, " + options + " list rows, a list of " + listCount + (open ? " open" : " shut");
                }
            }
        }
        Check(bad == "none", "flare business pickers: the business page and the sheets hold every business, as pills while they fit and else as one choice with a scrolling list (" + bad + ")");
        string compose = PlayFile("Ui", "Flare", "FlareScreen.Compose.cs"), hire = PlayFile("Ui", "Flare", "FlareScreen.Sheet.cs");
        Check(!System.Text.RegularExpressions.Regex.IsMatch(compose + hire, @"ShopsMost"), "flare business pickers: neither the tag a place chips nor the hire sheet's businesses are cut to a number");
    }
}
