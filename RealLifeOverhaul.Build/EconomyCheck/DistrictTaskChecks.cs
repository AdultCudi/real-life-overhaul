using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul.DistrictSave;

// The to-do tasks of the mod's districts put back at a load (Scripts/DistrictSave, docs/features/district-save.md "At a load"). The game makes a row
// in its objectives window for each task of the save once, when the window starts, and completes a task only through its row: for a task with no
// row TasksUI.CompleteTodoTaskRoutine ends at once and never takes it out of the save. A task of Uptown or Cedar Heights goes back at the city
// load, after the window started, so it had no row and its alert in BizMan stayed whatever the shop held. The rule says which tasks put back have
// no row; the game's side gives each one through the game's own call for a new task.
internal static partial class Program
{
    private static void DistrictTaskChecks()
    {
        var into = new List<int>();
        var rows = new HashSet<string>(StringComparer.Ordinal) { "b", "Headline", "taskEntry" };

        // the tasks of the city load: the ones the window has a row for are left, the ones it has none for are found, in order
        int n = DistrictSaveRules.WithoutRow(new[] { "a", "b", "c" }, rows, into);
        Check(n == 2 && into.Count == 2 && into[0] == 0 && into[1] == 2, "district tasks: of three tasks put back, the two the window has no row for are found, in order");
        Check(DistrictSaveRules.WithoutRow(new[] { "b" }, rows, into) == 0 && into.Count == 0, "district tasks: a task the window has a row for is left alone");
        Check(DistrictSaveRules.WithoutRow(new string[0], rows, into) == 0 && DistrictSaveRules.WithoutRow(null, rows, into) == 0,
            "district tasks: no tasks put back, no list at all: nothing to give");
        Check(DistrictSaveRules.WithoutRow(new[] { "x", null, "", "y" }, rows, into) == 2 && into[0] == 0 && into[1] == 3,
            "district tasks: a task with no id has no row to ask for and is left");
        Check(DistrictSaveRules.WithoutRow(new[] { "x", "y" }, null, into) == 2, "district tasks: a window that holds nothing has no row for any");
        into.Add(9);
        DistrictSaveRules.WithoutRow(new[] { "b" }, rows, into);
        Check(into.Count == 0, "district tasks: the list handed in is emptied first, so a second look never keeps the first's answer");

        // the wiring: the restore records each task it puts back, and the refresh at the city load gives the ones with no row a row through the game's own call
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(LocalesFolder(), "..", "..", "..", ".."));
        string restore = File.ReadAllText(System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts", "DistrictSave", "DistrictSaveGame.Restore.cs"));
        string director = File.ReadAllText(System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts", "DistrictSave", "DistrictSaveDirector.cs"));
        Check(restore.Contains("r.Tasks.Add(task);") && restore.Contains("GiveRows(r.Tasks);") && restore.Contains("DistrictSaveRules.WithoutRow(ids, rows, without)")
              && restore.Contains("window.CreateTodoTask(old.type, old.address, old.itemName, old.itemInstanceId, old.employeeId, old.priority, old.priorityOffset, old.remainingDays,")
              && restore.Contains("window.forceCheckForCompletedTodoTasks = true;"),
            "district tasks: each task put back is remembered, the ones with no row are made again through the game's own call and the game's check for completed tasks is asked at once");
        Check(director.Contains("DistrictSaveGame.Refresh(r);") && director.IndexOf("if (city)", StringComparison.Ordinal) is int c && c > 0
              && director.IndexOf("DistrictSaveGame.Refresh(r);", StringComparison.Ordinal) > c,
            "district tasks: the refresh that gives the rows runs at the city load, after every record is back");
        string page = File.ReadAllText(System.IO.Path.Combine(root, "docs", "features", "district-save.md"));
        Check(page.Contains("objectives window") && page.Contains("DistrictSaveRules.WithoutRow"), "district tasks: the feature's page says why a task put back at the city load is given a row");
    }
}
