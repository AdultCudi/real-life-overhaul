using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Meta;

// Sweep 52, "small": the names file's folder and file (opened with backslashes, the file picked out, a .json of pairs read as well, the path told where the explorer
// cannot be run), and the Open Roles request for a raise (asked only after the managers' round, only if still open).
internal static partial class Program
{
    private static void Small()
    {
        SmallExplorer();
        SmallJson();
        SmallRaises();
        SmallCampus();
        SmallMatters();
    }

    private static void SmallExplorer()
    {
        // Application.persistentDataPath on Windows has forward slashes; Path.Combine adds backslashes: a mixed path, which the explorer reads as nothing and opens Documents for.
        string mixed = "C:/Users/Ann/AppData/LocalLow/Hovgaard Games/Big Ambitions\\RealLifeOverhaul\\RealNames";
        Check(BugReportRules.WindowsPath(mixed) == "C:\\Users\\Ann\\AppData\\LocalLow\\Hovgaard Games\\Big Ambitions\\RealLifeOverhaul\\RealNames", "small: a mixed path becomes one with backslashes only");
        Check(BugReportRules.ExplorerOpen(mixed) == "\"C:\\Users\\Ann\\AppData\\LocalLow\\Hovgaard Games\\Big Ambitions\\RealLifeOverhaul\\RealNames\"", "small: the explorer opens the folder by a quoted path with backslashes");
        Check(BugReportRules.ExplorerOpen(mixed + "\\") == BugReportRules.ExplorerOpen(mixed), "small: no backslash is left at the end of the folder");
        Check(BugReportRules.ExplorerSelect("C:/Users/Ann/x/RealNames.txt") == "/select,\"C:\\Users\\Ann\\x\\RealNames.txt\"", "small: the explorer picks out the file by a path with backslashes");
        Check(BugReportRules.WindowsPath(null) == string.Empty && BugReportRules.WindowsPath("D:\\a\\b") == "D:\\a\\b", "small: a path that is right already is left alone, none is nothing");
        string music = ModSource(@"Jobs\GigMusicGame.cs");
        string names = ModSource(@"Core\RealNamesGame.cs");
        Check(music.Contains("BugReportRules.ExplorerOpen(folder)") && music.Contains("BugReportRules.ExplorerSelect(pick)") && !music.Contains("\"\\\"\" + folder"), "small: the music folder and the names folder are opened through the one explorer rule, never by a raw path");
        Check(names.Contains("GigMusicGame.Explore(folder, FilePath)") && names.Contains("reallife_real_names_path") && names.Contains("public static void OpenFile()") && names.Contains("UseShellExecute = true"),
            "small: the names folder opens with the file picked out, the path is told where it cannot, and a button opens the file itself");
    }

    private static void SmallJson()
    {
        int pairs, left;
        string t = RealNamesRules.FromJson("{\"Alpha Corp\": \"Beta Ltd\", \"Gamma\": \"Delta | DLT\"}", out pairs, out left);
        Check(t == "Alpha Corp = Beta Ltd\nGamma = Delta | DLT\n" && pairs == 2 && left == 0, "small: a .json of pairs becomes the lines of a [Names] part");
        t = RealNamesRules.FromJson("\uFEFF {\n  \"A\" : \"B\" ,\n \"C\": 5, \"D\": [1,{\"x\":\"y\"}], \"=E\": \"F\", \"G\": \"line\\nbreak\", \"H\": \"\\u00e9t\\u00e9\\\"q\" }", out pairs, out left);
        Check(t == "A = B\nH = \u00e9t\u00e9\"q\n" && pairs == 2 && left == 4, "small: a byte order mark, blanks, escapes and values that are no text are told apart (" + pairs + " pairs, " + left + " left out)");
        Check(RealNamesRules.FromJson("[1,2]", out pairs, out left) == null && RealNamesRules.FromJson("{\"a\": \"b\"", out pairs, out left) == null && RealNamesRules.FromJson("{\"a\" \"b\"}", out pairs, out left) == null
              && RealNamesRules.FromJson("", out pairs, out left) == null && RealNamesRules.FromJson(null, out pairs, out left) == null, "small: what is no object of pairs gives nothing, and the file is said not to be read");
        Check(RealNamesRules.FromJson("{}", out pairs, out left) == string.Empty && pairs == 0, "small: an empty object is a file of no pairs");
        // The pairs take the names as a line of the text file would.
        var origins = new List<RealNamesOrigin> { new RealNamesOrigin(RealNamesGroup.Tech, "Alder Software", "ALD", 900, 10, 0, true), new RealNamesOrigin(RealNamesGroup.Tech, "Birch Systems", "BIR", 800, 11, 1, true) };
        string json = RealNamesRules.FromJson("{\"Alder Software\": \"Made Up One | MUO\", \"Nobody Ltd\": \"X\"}", out pairs, out left);
        RealNamesResult r = RealNamesRules.Parse("[Names]\nBirch Systems = Birch Renamed\n" + "\n[Names]\n" + json, origins);
        Check(r.Names.ContainsKey("Alder Software") && r.Names["Alder Software"] == "Made Up One" && r.Tickers["ALD"] == "MUO" && r.Names["Birch Systems"] == "Birch Renamed" && r.Unknown == 1,
            "small: the text file and a .json together name the companies, and an original no company has is counted as unknown");
        Check(RealNamesRules.FromJson("{\"A\": \"B\"}", out pairs, out left) == RealNamesRules.FromJson("{\"A\": \"B\"}", out pairs, out left), "small: the same file gives the same lines every time");
        string names = ModSource(@"Core\RealNamesGame.cs");
        Check(names.Contains("Directory.GetFiles(Folder, \"*.json\")") && names.Contains("MostJson = 3") && names.Contains("reallife_real_names_files") && names.Contains("reallife_real_names_json_bad"),
            "small: the .json files of the names folder are read (the first three by name) and the notice says which files gave the names, or that one is not of pairs");
    }

    private static void SmallRaises()
    {
        string people = ModSource(@"Tech\TechDirector.People.cs");
        string manager = ModSource(@"Tech\TechDirector.Manager.cs");
        string main = ModSource(@"Tech\TechDirector.cs");
        Check(people.Contains("ManagerMayAnswer(p)") && people.Contains("_askLater.Add(p.Id)"), "small: a request for a rise at a firm with a raises manager is not told at the review");
        int day = main.IndexOf("ManagerDay(Save.Day);", StringComparison.Ordinal), after = main.IndexOf("AskedAfterManagers();", StringComparison.Ordinal);
        Check(day > 0 && after > day && after < main.IndexOf("FirmsDay(Save.Day);", StringComparison.Ordinal), "small: it is told after the managers' round of the same morning, whether or not a manager ran");
        string ask = MemberText(manager, "private void AskedAfterManagers()");
        Check(ask.Contains("p.RaiseAsk <= 0") && ask.Contains("reallife_talent_note_review_ask") && ask.Contains("NoticesMost") && ask.Contains("_askLater.Clear()"),
            "small: only a request still open is told (by name up to the daily most, the rest in one notice); one the manager settled is not");
        Check(!manager.Contains("ManagerNameAt(p.Place) == null)") || !manager.Contains("bool ManagerHandles"), "small: the notice no longer guesses a manager's answer from a sick flag the day's loop has not reached");
    }
}
