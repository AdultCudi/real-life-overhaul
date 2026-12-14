using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Meta;

// The Guide's day-one list and "Your first days" (Scripts/Meta/FirstDaysRules.cs, FirstDaysGame.cs): the ticks from apps, pages and facts, the
// hint on the second city day (once, only when behind, never for a long-played save, off with its option), the one save line and old saves, the
// texts in the three locales, and the sources: the first run opens Getting started, the page is second in the Guide, nothing runs a frame.
internal static partial class Program
{
    private static readonly string[] FirstDaysKeys =
    {
        "reallife_meta_title_firstdays", "reallife_firstdays_hints", "reallife_opt_tip_firstdays_hints", "reallife_guide_firstdays_title", "reallife_guide_dayone",
        "reallife_guide_firstdays", "reallife_guide_firstdays_list", "reallife_firstdays_done", "reallife_firstdays_todo", "reallife_firstdays_count",
        "reallife_firstdays_step_1", "reallife_firstdays_step_2", "reallife_firstdays_step_3", "reallife_firstdays_step_4", "reallife_firstdays_step_5",
        "reallife_firstdays_step_6", "reallife_firstdays_step_7", "reallife_firstdays_step_8", "reallife_guide_firstdays_hint_title", "reallife_guide_firstdays_hint",
        "reallife_firstdays_hint", "reallife_meta_welcome_note_first"
    };

    private static void FirstDaysChecks()
    {
        int before = _run, failedBefore = _failed;
        FirstDaysTicks();
        FirstDaysHint();
        FirstDaysSave();
        FirstDaysWords();
        FirstDaysSources();
        Console.WriteLine("  first days: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    private static void FirstDaysTicks()
    {
        Check(FirstDaysRules.Steps == 8, "first days: eight steps");
        int bits = 0;
        for (int i = 0; i < FirstDaysRules.Steps; i++)
        {
            Check(!FirstDaysRules.Has(bits, i), "first days: step " + i + " starts unticked");
            bits = FirstDaysRules.With(bits, i);
            Check(FirstDaysRules.Has(bits, i) && FirstDaysRules.Count(bits) == i + 1, "first days: step " + i + " ticks, and stays when ticked again");
            Check(FirstDaysRules.With(bits, i) == bits, "first days: a tick set twice changes nothing (step " + i + ")");
        }
        Check(FirstDaysRules.With(0, -1) == 0 && FirstDaysRules.With(0, 8) == 0 && !FirstDaysRules.Has(255, 8) && !FirstDaysRules.Has(255, -1), "first days: a step outside the list is no step");
        Check(FirstDaysRules.StepOfApp(FirstDaysRules.PropertyApp) == FirstDaysRules.Property && FirstDaysRules.StepOfApp(FirstDaysRules.FinanceApp) == FirstDaysRules.Finance
              && FirstDaysRules.StepOfApp(FirstDaysRules.CalendarApp) == FirstDaysRules.Calendar && FirstDaysRules.StepOfApp("RealLifeGuide") == -1
              && FirstDaysRules.StepOfApp(null) == -1, "first days: the Property, Finance and Calendar apps tick their steps and no other app does");
        Check(FirstDaysRules.StepOfPage("presets") == FirstDaysRules.Preset && FirstDaysRules.StepOfPage("feature_careers") == FirstDaysRules.Page
              && FirstDaysRules.StepOfPage("start") == -1 && FirstDaysRules.StepOfPage("firstdays") == -1 && FirstDaysRules.StepOfPage("whatsnew") == -1
              && FirstDaysRules.StepOfPage("") == -1 && FirstDaysRules.StepOfPage(null) == -1, "first days: the Presets page and a feature's page tick their steps, the others none");
        Check(!FirstDaysRules.Behind(FirstDaysRules.With(FirstDaysRules.With(FirstDaysRules.With(FirstDaysRules.With(0, 0), 1), 2), 3))
              && FirstDaysRules.Behind(FirstDaysRules.With(FirstDaysRules.With(FirstDaysRules.With(0, 0), 1), 2)) && FirstDaysRules.Behind(0),
            "first days: behind means fewer than half (three of eight is behind, four is not)");
    }

    private static void FirstDaysHint()
    {
        var fresh = new FirstDaysFile();
        Check(FirstDaysRules.Hint(fresh, 1, true) == HintAction.Wait, "first days hint: nothing on the first day");
        Check(FirstDaysRules.Hint(fresh, 2, true) == HintAction.Show, "first days hint: shown on the second day to a player who has done nothing");
        Check(FirstDaysRules.Hint(fresh, 5, true) == HintAction.Show, "first days hint: a player away on day two gets it on the next day they are in the city");
        Check(FirstDaysRules.Hint(fresh, 2, false) == HintAction.Wait && !fresh.Hinted, "first days hint: with the option off nothing is said and nothing is marked, so switching it on brings it");
        Check(FirstDaysRules.Hint(fresh, FirstDaysRules.StaleDay, true) == HintAction.Show && FirstDaysRules.Hint(fresh, FirstDaysRules.StaleDay + 1, true) == HintAction.Settle,
            "first days hint: a save past day " + FirstDaysRules.StaleDay + " is settled without a word, one at it is not");
        Check(FirstDaysRules.Hint(fresh, FirstDaysRules.StaleDay + 1, false) == HintAction.Settle, "first days hint: an old save is settled even with the option off");
        var half = new FirstDaysFile { Bits = 0b1111 };
        Check(FirstDaysRules.Hint(half, 2, true) == HintAction.Settle, "first days hint: half the steps ticked is settled, not said");
        var some = new FirstDaysFile { Bits = 0b0111 };
        Check(FirstDaysRules.Hint(some, 2, true) == HintAction.Show, "first days hint: three of eight is still behind");
        var given = new FirstDaysFile { Hinted = true };
        Check(FirstDaysRules.Hint(given, 2, true) == HintAction.Wait && FirstDaysRules.Hint(given, 30, true) == HintAction.Wait, "first days hint: once only");
        Check(FirstDaysRules.Hint(null, 2, true) == HintAction.Wait, "first days hint: no file, nothing to say");
        string a = FirstDaysRules.Hint(some, 3, true).ToString() + FirstDaysRules.Hint(half, 3, true) + FirstDaysRules.Hint(fresh, 9, true);
        string b = FirstDaysRules.Hint(some, 3, true).ToString() + FirstDaysRules.Hint(half, 3, true) + FirstDaysRules.Hint(fresh, 9, true);
        Check(a == b, "first days hint: the same answer on every machine (a pure function of the file and the day)");
    }

    private static void FirstDaysSave()
    {
        var file = new FirstDaysFile { Bits = 0b10100101, Hinted = true };
        string line = FirstDaysStore.Write(file);
        Check(line.StartsWith("v=1~f:", StringComparison.Ordinal) && line.IndexOf('\n') < 0, "first days save: one line, versioned (" + line + ")");
        var data = new Dictionary<string, string> { { FirstDaysStore.Key, line } };
        FirstDaysFile back = FirstDaysStore.Load(data, out int version);
        Check(back != null && version == 1 && back.Bits == file.Bits && back.Hinted, "first days save: the ticks and the hint come back");
        Check(FirstDaysStore.Load(new Dictionary<string, string>(), out _) == null && FirstDaysStore.Load(null, out _) == null, "first days save: a save from before has no line and starts with nothing ticked");
        FirstDaysFile later = FirstDaysStore.Load(new Dictionary<string, string> { { FirstDaysStore.Key, "v=1~f:5|0|99|extra" } }, out _);
        Check(later != null && later.Bits == 5 && !later.Hinted, "first days save: fields a later version adds at the end are read as nothing");
        FirstDaysFile wide = FirstDaysStore.Load(new Dictionary<string, string> { { FirstDaysStore.Key, "v=1~f:65535|1" } }, out _);
        Check(wide != null && wide.Bits == 255 && wide.Hinted, "first days save: bits past the last step are dropped");
        FirstDaysFile empty = FirstDaysStore.Load(new Dictionary<string, string> { { FirstDaysStore.Key, "v=1" } }, out _);
        Check(empty != null && empty.Bits == 0 && !empty.Hinted, "first days save: a line with no record reads as nothing ticked");
        Check(FirstDaysStore.Write(new FirstDaysFile()) == FirstDaysStore.Write(new FirstDaysFile()) && FirstDaysStore.Key.StartsWith("reallife:", StringComparison.Ordinal),
            "first days save: written the same each time, under the mod's own key");
    }

    private static void FirstDaysWords()
    {
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Locales"));
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(folder, "en.json"));
        Dictionary<string, string> pt = LoadWords(System.IO.Path.Combine(folder, "pt.json"));
        Dictionary<string, string> zh = LoadWords(System.IO.Path.Combine(folder, "zh-cn.json"));
        Check(en != null && pt != null && zh != null, "first days words: the three locales are where the checks look for them");
        if (en == null || pt == null || zh == null)
        {
            return;
        }
        var holes = new Regex(@"\{[a-z_]+\}");
        var bold = new Regex(@"<b>");
        var missing = new List<string>();
        foreach (string key in FirstDaysKeys)
        {
            if (!en.TryGetValue(key, out string e) || !pt.TryGetValue(key, out string p) || !zh.TryGetValue(key, out string z) || e.Length == 0 || p.Length == 0 || z.Length == 0)
            {
                missing.Add(key);
                continue;
            }
            if (Holes(holes, p) != Holes(holes, e) || Holes(holes, z) != Holes(holes, e) || bold.Matches(p).Count != bold.Matches(e).Count || bold.Matches(z).Count != bold.Matches(e).Count)
            {
                missing.Add(key + " (its {names} or bold names differ)");
            }
        }
        Check(missing.Count == 0, "first days words: every text is in en.json, pt.json and zh-cn.json with the same {names} and bold names (" + FirstDaysKeys.Length + " keys"
                                   + (missing.Count > 0 ? "; " + string.Join(", ", missing) : string.Empty) + ")");
        if (missing.Count > 0)
        {
            return;
        }
        bool plain = true;
        foreach (string key in FirstDaysKeys)
        {
            string e = en[key];
            plain &= e.IndexOf('!') < 0 && e.IndexOf('\u2014') < 0 && e.IndexOf('\u2013') < 0 && e.IndexOf(" - ", StringComparison.Ordinal) < 0;
        }
        Check(plain, "first days words: no exclamation marks and no dashes in the English");
        Check(en["reallife_firstdays_hint"].Length <= 240 && en["reallife_meta_welcome_note_first"].Length <= 240, "first days words: both notices are short enough (240 characters)");
        Check(en["reallife_guide_firstdays_title"] == "Your first days" && en["reallife_guide_dayone"].Contains("<b>Your first days</b>"),
            "first days words: the day-one list names the page by its own title");
        Check(en["reallife_guide_dayone"].StartsWith("# What to do on day one", StringComparison.Ordinal), "first days words: the day-one list opens Getting started with its own heading");
    }

    private static void FirstDaysSources()
    {
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string guide = File.ReadAllText(System.IO.Path.Combine(root, @"Meta\Guide.cs"));
        int start = guide.IndexOf("new GuideTopic(\"start\"", StringComparison.Ordinal);
        int second = guide.IndexOf("new GuideTopic(\"firstdays\"", StringComparison.Ordinal);
        int presets = guide.IndexOf("new GuideTopic(\"presets\"", StringComparison.Ordinal);
        Check(start >= 0 && second > start && presets > second, "first days: the Guide's pages run Getting started, Your first days, Presets");
        Check(guide.Contains("\"reallife_guide_dayone\".GetLocalization() + \"\\n\\n\" + \"reallife_guide_start\".GetLocalization()"), "first days: the day-one list is the top of Getting started");
        string welcome = File.ReadAllText(System.IO.Path.Combine(root, @"Meta\Welcome.cs"));
        Check(welcome.Contains("notice == \"reallife_meta_welcome_note_first\" ? GuideApp.OpenStart : GuideApp.OpenWhatChanged"), "first days: the first run's click opens Getting started, an update's what changed");
        string app = File.ReadAllText(System.IO.Path.Combine(root, @"Meta\GuideApp.cs"));
        Check(app.Contains("Open(\"start\")") && app.Contains("Open(\"firstdays\")"), "first days: the Guide opens on either page by name");
        string city = File.ReadAllText(System.IO.Path.Combine(root, @"Meta\MetaCity.cs"));
        Check(city.Contains("HintWatch(_generation)") && city.Contains("new WaitForSecondsRealtime(30f)") && city.Contains("PhoneApp.AnyOpened = null;"),
            "first days: the hint is a timer of the city load, a look every half minute, and the app tick is let go when the city is");
        string presetsCs = File.ReadAllText(System.IO.Path.Combine(root, @"Meta\Presets.cs"));
        Check(presetsCs.Contains("FirstDaysGame.PresetChosen();"), "first days: pressing a preset ticks its step");
        string game = File.ReadAllText(System.IO.Path.Combine(root, @"Meta\FirstDaysGame.cs"));
        Check(game.Contains("GoingPublic.IsGuest") && !game.Contains("Update()") && !game.Contains("FindObjects") && game.Contains("SaveLines.IsKept"),
            "first days: a guest's city is left alone, no Update, no scene search, a line that cannot be read is kept");
        string settings = File.ReadAllText(System.IO.Path.Combine(root, @"Core\Settings.cs"));
        string mod = File.ReadAllText(System.IO.Path.Combine(root, @"Core\RealLifeOverhaulMod.cs"));
        string tree = File.ReadAllText(System.IO.Path.Combine(root, @"Meta\OptionsTree.cs"));
        Check(settings.Contains("public const string FirstDaysHintsId = \"firstdays_hints\";") && settings.Contains("public static bool FirstDaysHints = true;")
              && settings.Contains("FirstDaysHints = Bool(modId, FirstDaysHintsId, FirstDaysHints);") && mod.Contains("AddToggle(Settings.FirstDaysHintsId, \"reallife_firstdays_hints\"")
              && tree.Contains("S(\"guide\").For(\"firstdays\").Opts(\"firstdays_hints\").Buttons("), "first days: the option is on by default and on the options page under Start here");
    }
}
