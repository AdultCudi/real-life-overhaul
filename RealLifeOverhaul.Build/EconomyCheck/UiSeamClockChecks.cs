using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Construction;
using RealLifeOverhaul.Ui;

// The time of day a player reads follows the game's 12 hour clock option (the clock-option sweep of 15 Dec 2026): the rota's short hours on both clocks (midnight, noon, 23) and the width
// they stand in, a text of the eleven languages that holds a whole time in its placeholder (never "{hour}:00"), the Guide's hour facts, and the player-facing lines that used to write a
// time by hand. A line that writes to the log, a test's output, a save or a photo's file may still write "09:00": those files are named below, with the reason.
internal static partial class Program
{
    private static void UiSeamClockHands()
    {
        ClockShortChecks();
        ClockRotaFitChecks();
        ClockRulesTwinChecks();
        ClockTextChecks();
        ClockSourceChecks();
        ClockTypedTextChecks();
    }

    // ------------------------------------------------------------------------------------------------- the rota's short hours

    private static void ClockShortChecks()
    {
        Check(UiClockRules.Short(0, false) == "00" && UiClockRules.Short(9, false) == "09" && UiClockRules.Short(12, false) == "12" && UiClockRules.Short(23, false) == "23"
              && UiClockRules.Short(24, false) == "24" && UiClockRules.ShortSpan(9, 17, false) == "09-17" && UiClockRules.ShortSpan(0, 24, false) == "00-24",
            "clock hands: the rota's hours on the 24 hour clock stay as they were (00, 09, 12, 23, and 24 for the end of the day; 09-17)");
        Check(UiClockRules.Short(0, true) == "12a" && UiClockRules.Short(9, true) == "9a" && UiClockRules.Short(12, true) == "12p" && UiClockRules.Short(13, true) == "1p"
              && UiClockRules.Short(23, true) == "11p" && UiClockRules.Short(24, true) == "12a" && UiClockRules.Short(-1, true) == "11p",
            "clock hands: the rota's hours on the 12 hour clock are one or two figures and a letter (midnight 12a, noon 12p, 23 is 11p)");
        Check(UiClockRules.ShortSpan(9, 17, true) == "9a-5p" && UiClockRules.ShortSpan(0, 12, true) == "12a-12p" && UiClockRules.ShortSpan(12, 23, true) == "12p-11p"
              && UiClockRules.ShortSpan(23, 24, true) == "11p-12a",
            "clock hands: a rota run on the 12 hour clock reads 9a-5p, 12a-12p, 12p-11p and 11p-12a");
        bool roundTrip = true, unique = true;
        var seen = new HashSet<string>();
        for (int c = 0; c < 2; c++)
        {
            bool twelve = c == 1;
            seen.Clear();
            for (int from = 0; from < 24; from++)
            {
                unique &= seen.Add(UiClockRules.Short(from, twelve));
                for (int to = from + 1; to <= 24; to++)
                {
                    roundTrip &= UiClockRules.TryShortSpan(UiClockRules.ShortSpan(from, to, twelve), out int a, out int b) && a == from && b == to;
                }
            }
        }
        Check(roundTrip && unique, "clock hands: every run of the day, on both clocks, is read back as the two hours it was written from, and no two hours of a day share a label");
        Check(!UiClockRules.TryShortSpan("bad", out _, out _) && !UiClockRules.TryShortSpan("13p-2p", out _, out _) && !UiClockRules.TryShortSpan("0a-2p", out _, out _)
              && UiClockRules.TryShortSpan("07-15", out int f1, out int t1) && f1 == 7 && t1 == 15 && !UiClockRules.TryShortSpan("07-00", out _, out _),
            "clock hands: a text that is not a run is not read as one, and the 24 hour runs of the live rota read as before");
        string twoRuns = "7a-11a, 1p-5p";
        CompanyRotaPerson[] split = { new CompanyRotaPerson { Name = "Kai", Shifts = new[] { twoRuns, twoRuns, twoRuns, twoRuns, twoRuns, twoRuns, twoRuns } } };
        CompanyFloor floor = CompanyFace.ShapeOf(split, "shape");
        Check(floor != null && floor.Hours.Length == 10 && floor.Hours[0] == "7a" && floor.Hours[9] == "4p" && floor.Crew[0] == 1 && floor.Crew[4] == 0 && floor.Crew[6] == 1,
            "clock hands: the chart of a week written on the 12 hour clock holds the same crew by hour, with its hours written on that clock (7a to 4p)");
        string late10 = "10p-12a";
        CompanyRotaPerson[] night = { new CompanyRotaPerson { Name = "Ola", Shifts = new[] { late10, late10, late10, late10, late10, late10, late10 } } };
        CompanyFloor late = CompanyFace.ShapeOf(night, "shape");
        Check(late != null && late.Hours.Length == 2 && late.Hours[0] == "10p" && late.Hours[1] == "11p" && late.Crew[0] == 1 && late.Crew[1] == 1,
            "clock hands: a run that ends at midnight on the 12 hour clock (10p-12a) is the last two hours of the day");
        var odd = new[] { new CompanyRotaPerson { Name = "One", Shifts = new[] { "7a-3p", null, "", "1p-5p, 7p-9p", "bad", "9a-8a", null } } };
        CompanyFloor oddFloor = CompanyFace.ShapeOf(odd, "shape");
        Check(oddFloor != null && oddFloor.Hours[0] == "7a" && oddFloor.Hours[oddFloor.Hours.Length - 1] == "8p",
            "clock hands: on the 12 hour clock a day off, an empty day, a bad text and a run that ends before it starts are read as they are on the 24 hour one");
        CompanyBlock[] asks = CompanyBlocks.FloorAsks(UiSamples.CompanyWordsOf(UiWords("en")), new[] { 9 }, new[] { 17 }, new[] { 3 }, 4, true);
        CompanyBlock[] asks24 = CompanyBlocks.FloorAsks(UiSamples.CompanyWordsOf(UiWords("en")), new[] { 9 }, new[] { 17 }, new[] { 3 }, 4);
        Check(asks.Length > 1 && asks[1].Value != null && asks[1].Value.EndsWith("9a-5p") && asks24[1].Value.EndsWith("09-17"),
            "clock hands: the busiest block of the floor's asks is written on the player's clock");
    }

    // The widest run and hour of each clock stand in the columns they are drawn in: the sample rota is laid on a 16:9 and a 4:3 screen with every shift, hour label and block of needs
    // written as the live rota writes them (the longest of each), and each is as wide as the box it was given or less. The 24 hour clock is laid the same way as the control.
    private static void ClockRotaFitChecks()
    {
        string[] states = { "rota_big", "rota_one", "rota_edit" };
        float[] aspects = { 16f / 9f, 4f / 3f, 21f / 9f };
        foreach (bool twelve in new[] { false, true })
        {
            int chips = 0, labels = 0, needs = 0, tight = 0;
            string worst = string.Empty;
            foreach (string state in states)
            {
                foreach (float aspect in aspects)
                {
                    UiScene scene = ClockRotaScene(twelve, state, aspect);
                    for (int i = 0; i < scene.ItemCount; i++)
                    {
                        UiItem item = scene.Items[i];
                        if (item.Kind != UiKind.Text || item.Text == null || item.Text.Length == 0)
                        {
                            continue;
                        }
                        bool run = item.Text == ClockWidestRun(twelve) || item.Text == ClockSecondRun(twelve), hour = Array.IndexOf(ClockHours(twelve), item.Text) >= 0;
                        if (!run && !hour)
                        {
                            continue;
                        }
                        chips += run && item.Style == UiStyle.SmallStrong ? 1 : 0;
                        needs += run && item.Style == UiStyle.Body ? 1 : 0;
                        labels += hour ? 1 : 0;
                        if (UiTextRules.Width(item.Text, item.Style) > item.W + 0.01f)
                        {
                            tight++;
                            worst = state + " " + aspect.ToString("0.00") + " '" + item.Text + "' " + UiTextRules.Width(item.Text, item.Style).ToString("0.0") + " in " + item.W.ToString("0.0");
                        }
                    }
                }
            }
            Check(chips > 0 && labels > 0 && needs > 0 && tight == 0,
                "clock hands: on the " + (twelve ? "12" : "24") + " hour clock the rota's day chips, hour labels and needs rows are no wider than their boxes (" + chips + " chips, " + labels
                + " labels, " + needs + " rows laid" + (tight > 0 ? "; too wide: " + worst : string.Empty) + ")");
        }
    }

    private static string ClockWidestRun(bool twelve) => UiClockRules.ShortSpan(0, 23, twelve);

    private static string ClockSecondRun(bool twelve) => UiClockRules.ShortSpan(12, 23, twelve);

    private static string[] ClockHours(bool twelve)
    {
        var hours = new string[24];
        for (int h = 0; h < 24; h++)
        {
            hours[h] = UiClockRules.Short(h, twelve);
        }
        return hours;
    }

    private static UiScene ClockRotaScene(bool twelve, string state, float aspect)
    {
        UiWords en = UiWords("en");
        var source = new CompanyRecorder { Facts = UiSamples.CompanyFactsOf(en, state) };
        CompanyRotaPlace place = source.Facts.Rota.Place;
        string[] hours = ClockHours(twelve);
        if (place != null)
        {
            for (int i = 0; i < place.People.Length; i++)
            {
                var shifts = new string[7];
                for (int d = 0; d < 7; d++)
                {
                    shifts[d] = d % 2 == 0 ? ClockWidestRun(twelve) : ClockSecondRun(twelve) + ", " + ClockWidestRun(twelve);
                }
                place.People[i].Shifts = shifts;
            }
            for (int i = 0; i < place.HourLabels.Length; i++)
            {
                place.HourLabels[i] = hours[i % 3 == 0 ? 0 : i % 3 == 1 ? 12 : 23];   // the widest labels of the clock again and again
            }
            for (int i = 0; i < place.NeedWhen.Length; i++)
            {
                place.NeedWhen[i] = ClockWidestRun(twelve);
            }
        }
        CompanyFloor floor = source.Facts.Rota.Floor;
        for (int i = 0; floor != null && i < floor.Hours.Length; i++)
        {
            floor.Hours[i] = hours[i % 24];
        }
        var scene = new UiScene();
        var screen = new CompanyScreen(source, UiSamples.CompanyWordsOf(en));
        screen.View.CopyFrom(UiSamples.CompanyViewOf(state));
        screen.Lay(scene, UiFrame.FullMenu(aspect, "Company"), true, UiDefaultKeys.Keyboard);
        return scene;
    }

    // ------------------------------------------------------------------------------------------------- the game-free twins

    private static void ClockRulesTwinChecks()
    {
        Check(DesignerRules.Clock(870f) == "14:30" && DesignerRules.Clock(1440f) == "24:00" && DesignerRules.Clock(870f, true) == "02:30 PM" && DesignerRules.Clock(0f, true) == "12:00 AM"
              && DesignerRules.Clock(1440f, true) == "12:00 AM" && DesignerRules.Clock(720f, true) == "12:00 PM",
            "clock hands: the designer's time of day follows the option (14:30 or 02:30 PM; midnight 12:00 AM, noon 12:00 PM)");
        Check(TrackRules.Clock(14) == "14:00" && TrackRules.Clock(14, true) == "02:00 PM" && TrackRules.Clock(0, true) == "12:00 AM" && TrackRules.Clock(23, true) == "11:00 PM",
            "clock hands: the construction track's hour follows the option");
    }

    // ------------------------------------------------------------------------------------------------- the texts

    // The placeholders of the texts that used to end in ":00" (or " h", or the Korean hour mark): each holds the whole time now, in every language. Every other text ends a placeholder in ":00" never.
    private static readonly string[] ClockTextKeys =
    {
        "reallife_justice_file_subtitle:hour", "reallife_civic_vote_cast:hour", "reallife_civic_site_page:opens,shuts", "reallife_family_objective_where:n", "reallife_family_page_date_line:n",
        "reallife_guide_family:family_wedding_from,family_wedding_to,family_holiday_from,family_holiday_to,family_moms_from", "reallife_co_lic_why_late:hour,early",
        "reallife_guide_economy_company:co_late_hour,co_early_hour", "reallife_guide_economy_rota:rota_early_hour,rota_late_hour,rota_round_hour,rota_delivery_hour",
        "reallife_guide_economy_online:online_same_latest,online_warehouse_from,online_warehouse_until,online_next_morning,online_next_hour,online_drive_from,online_drive_until,online_cutoff",
        "reallife_online_set_vans:from,until", "reallife_guide_flare:flare_manager_hour",
        "reallife_guide_economy_managers:mgr_rota_hour,mgr_price_hour,mgr_staff_hour,mgr_hire_hour,mgr_digest_hour,mgr_stock_hour", "reallife_mgr_dec_when:hour", "reallife_mgr_task_rota_when:hour",
        "reallife_guide_economy_hierarchy:mgr_digest_hour,hier_staff_hour", "reallife_lmk_paper_match_day:hour", "reallife_lmk_panel_match_today:hour", "reallife_lmk_panel_match_next:hour",
        "reallife_session_status_manager_due:hour", "reallife_guide_trips:give_hour", "reallife_hc_row_booked_value:hour", "reallife_hc_call_booked:hour", "reallife_hc_call_done:hour",
        "reallife_hc_note_booked:hour", "reallife_guide_rivals_seen:seen_head_from,seen_head_to", "reallife_seen_today:hour", "reallife_seen_dealings_open:from,to",
        "reallife_mgr_limit_reviews_value:hour", "reallife_cold_trips_note:hour", "reallife_guide_coldstore:cs_delivery_hour",
        "reallife_pet_show_today:from,until", "reallife_pet_show_entered_note:from,until", "reallife_pet_note_show_today:from,until",
        "reallife_pet_show_how:from,until", "reallife_guide_pets:pets_show_from,pets_show_until"
    };

    private static string ClockRoot() => System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul"));

    private static void ClockTextChecks()
    {
        string[] languages = { "en", "pt", "zh-cn", "de", "fr", "es", "ru", "nl", "tr", "pl", "ko" };
        int texts = 0, handWritten = 0, lost = 0, missing = 0;
        string first = string.Empty;
        var hand = new Regex(@"\{\w+\}:\d\d");
        foreach (string language in languages)
        {
            string path = System.IO.Path.Combine(ClockRoot(), "Locales", language + ".json");
            if (!File.Exists(path))
            {
                missing++;
                continue;
            }
            var words = new Dictionary<string, string>();
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                foreach (JsonProperty p in doc.RootElement.EnumerateObject())
                {
                    if (p.Value.ValueKind == JsonValueKind.String)
                    {
                        words[p.Name] = p.Value.GetString();
                    }
                }
            }
            foreach (string entry in ClockTextKeys)
            {
                string key = entry.Substring(0, entry.IndexOf(':'));
                if (!words.TryGetValue(key, out string text))
                {
                    continue;   // a language not yet translated reads the English
                }
                foreach (string name in entry.Substring(entry.IndexOf(':') + 1).Split(','))
                {
                    texts++;
                    lost += text.Contains("{" + name + "}") ? 0 : 1;
                    // French writes the hour as "{hour} h" and Korean as "{hour}" and the hour mark: neither stands after a placeholder that now holds the whole time.
                    handWritten += Regex.IsMatch(text, @"\{" + name + @"\}(?:[\u00a0\u202f ]h(?:[\u00a0\u202f ]00)?(?!\p{L})|\uc2dc)") ? 1 : 0;
                    first = first.Length == 0 && handWritten > 0 ? language + " " + key : first;
                }
            }
            foreach (KeyValuePair<string, string> pair in words)
            {
                if (!pair.Key.StartsWith("reallife_changes", StringComparison.Ordinal) && hand.IsMatch(pair.Value))
                {
                    handWritten++;
                    first = first.Length == 0 ? language + " " + pair.Key : first;
                }
            }
        }
        Check(missing == 0 && texts > 300 && lost == 0,
            "clock hands: the texts that stand a time in a placeholder keep every placeholder in all eleven languages (" + texts + " placeholders read, " + lost + " lost, "
            + missing + " files missing)");
        Check(handWritten == 0, "clock hands: no text of the eleven languages writes a time by hand after a placeholder (\"{hour}:00\", and the French \"{hour} h\" and the Korean"
            + " hour mark in the texts that hold a whole time)" + (handWritten > 0 ? "; first: " + first : string.Empty));
    }

    // ------------------------------------------------------------------------------------------------- the sources

    // Files that may still write "hh:00" or "hh:mm" by hand, and why: each writes to the log, shows a self test or a test's own line, writes a file, or is the 24 hour branch of a function that
    // has the 12 hour one beside it.
    private static readonly string[] ClockHandFiles =
    {
        @"Careers\CampusInterior.cs", @"Careers\CareersDirector.Tests.cs", @"Construction\ConstructionDirector.Screens.cs", @"Diagnostics\SelfTest\SelfTestGame.cs",
        @"Diagnostics\SelfTest\SelfTestSteps.Flow.cs", @"Diagnostics\SelfTest\SelfTestSteps.Play.cs", @"Economy\Services\ServicesDirector.Cleaning.cs", @"Events\EventDirector.cs",
        @"Graphics\GraphicsDirector.cs", @"Jobs\ShiftFigures.cs", @"Licences\Driving\PracticalTest.Hud.cs", @"Photos\Cinematic\CineRules.cs", @"Photos\PhotoSeenRules.cs",
        @"Social\PersonDialog.CallBack.cs", @"Texts\TextsDirector.City.cs", @"Ui\ContactsRules.cs", @"Ui\Designer\DesignerRules.cs", @"Ui\UiClockRules.cs"
    };

    private static void ClockSourceChecks()
    {
        string scripts = System.IO.Path.Combine(ClockRoot(), "Scripts");
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string f in ClockHandFiles)
        {
            allowed.Add(f);
        }
        var hand = new Regex(@"\+\s*"":00""|"":00""\s*\+|ToString\(""00""(?:,\s*[\w.]+)?\)\s*\+\s*"":""|"":""\s*\+\s*[\w.() /%]*ToString\(""00""");
        int files = 0, offenders = 0;
        string first = string.Empty;
        foreach (string path in Directory.EnumerateFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            files++;
            string relative = path.Substring(scripts.Length + 1);
            if (allowed.Contains(relative))
            {
                continue;
            }
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                if (hand.IsMatch(lines[i]) && !lines[i].Contains("Logger") && !lines[i].Contains("// clock-free"))
                {
                    offenders++;
                    first = first.Length == 0 ? relative + ":" + (i + 1) : first;
                }
            }
        }
        Check(files > 1000 && offenders == 0,
            "clock hands: no source writes a time of day by hand (a figure with \":00\" or \"00\" and \":\" joined) outside the " + ClockHandFiles.Length
            + " files of the log, the tests, the files and the rules' own 24 hour branch"
            + (offenders > 0 ? "; first: " + first : string.Empty));
        var guide = new Regex(@"\.Fact\(""[\w]+"",\s*\(\)\s*=>[^\n]*"":00""");
        int guideHand = 0;
        foreach (string path in Directory.EnumerateFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            guideHand += guide.Matches(File.ReadAllText(path)).Count;
        }
        Check(guideHand == 0, "clock hands: no fact of the Guide writes an hour with \":00\" by hand (" + guideHand + " found)");
        // Each hour fact the Guide's texts stand in a time reads the option (UiClock.HourFact, or the one helper of its page that calls it).
        string[] facts =
        {
            "pets_show_from", "pets_show_until",
            "family_wedding_from", "family_wedding_to", "family_holiday_from", "family_holiday_to", "family_moms_from", "co_late_hour", "co_early_hour", "rota_early_hour", "rota_late_hour",
            "rota_round_hour", "rota_delivery_hour", "online_same_latest", "online_warehouse_from", "online_warehouse_until", "online_next_morning", "online_next_hour", "online_drive_from",
            "online_drive_until", "online_cutoff", "flare_manager_hour", "mgr_rota_hour", "mgr_price_hour", "mgr_staff_hour", "mgr_hire_hour", "mgr_digest_hour", "mgr_stock_hour",
            "hier_staff_hour", "give_hour", "seen_head_from", "seen_head_to", "carsup_hour", "planner_evening", "macro_eve_hour", "sleep_late_from", "taxi_night_from", "chess_from", "night_from",
            "flare_dark_from", "amn_weekday", "amn_weekend", "amn_until", "biz_roll_hour", "lmk_kick_off", "texts_staff_from", "session_remind", "dealer_auction_from", "hustle_delivery_hour", "season_forecast_hour", "flarecity_plan_hour",
            "cs_delivery_hour"
        };
        int notClock = 0, unfound = 0;
        string notFirst = string.Empty;
        string all = string.Empty;
        foreach (string path in Directory.EnumerateFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(path);
            if (text.Contains(".Fact(\""))
            {
                all += text;
            }
        }
        foreach (string name in facts)
        {
            Match m = Regex.Match(all, @"\.Fact\(""" + name + @""",[^\n]*");
            if (!m.Success)
            {
                unfound++;
            }
            else if (!(m.Value.Contains("HourFact(") || m.Value.Contains("=> Hour(") || m.Value.Contains("Whole(") && name == "flarecity_plan_hour" || m.Value.Contains("GetFormattedTime")))
            {
                notClock++;
                notFirst = notFirst.Length == 0 ? name : notFirst;
            }
        }
        Check(unfound == 0 && notClock == 0, "clock hands: the Guide's hour facts read the player's clock (" + facts.Length + " read" + (notClock > 0 ? "; not: " + notFirst : string.Empty)
            + (unfound > 0 ? ", " + unfound + " not found" : string.Empty) + ")");
        // The listed places write their time through the clock option, each at the line named.
        string[][] places =
        {
            new[] { @"Construction\ConstructionText.cs", "Ui.UiClock.Hour(stamp % 24)" }, new[] { @"Economy\Dealer\DealerText.cs", "Ui.UiClock.Hour(hour)" },
            new[] { @"Events\EventDirector.cs", "return Ui.UiClock.Hour(hour % 24);" }, new[] { @"Schools\SchoolFloors.cs", "Ui.UiClock.Hour(OpenFrom)" },
            new[] { @"Schools\SchoolsDirector.Paper.cs", "Ui.UiClock.Hour(SchoolRules.OpenDayFrom)" },
            new[] { @"Social\Flare\FlareText.cs", "Ui.UiClock.Hour(FlareRules.Clamp(hour, 0, 23))", "Ui.UiClock.AtMinute(minuteOfDay)" },
            new[] { @"Social\SocialLife.cs", "Ui.UiClock.AtMinute(minute)" }, new[] { @"Tech\TechText.cs", "Ui.UiClock.Hour(f.NetWhen % 24)" },
            new[] { @"Ui\Ventures\HealthPages.cs", "\"Day {day} at {hour}\"", "UiClockRules.Format(f.BookedHour, 0, false)" }, new[] { @"Ui\Ventures\ShopLive.cs", "UiClock.Hour(hour)" },
            new[] { @"Ui\Work\CareerLive.cs", "UiClock.Hour(p.Hour % 24)" }, new[] { @"Utilities\UtilitiesDirector.cs", "Ui.UiClock.Hour(account.OutageUntil % 24)" },
            new[] { @"Utilities\UtilitiesText.cs", "Ui.UiClock.Hour(hour)" }, new[] { @"Civic\OfficePhone.cs", "Ui.UiClock.Hour(OfficeRules.RallyFrom)", "Ui.UiClock.Hour(OfficeRules.MeetingHour)" },
            new[] { @"Photos\CameraMode.cs", "Ui.UiClock.At(PhotosGame.Hour, PhotosGame.Minute)" },
            new[] { @"Ui\Company\CompanyFace.Rota.cs", "UiClockRules.Short(h, twelve)", "UiClockRules.TryShortSpan(" },
            new[]
            {
                @"Ui\Company\CompanyLive.Rota.cs", "UiClock.ShortSpan(runs[k] / 100, runs[k] % 100)", "labels.Add(UiClock.Short(h))", "UiClock.ShortSpan(b.From, b.To)",
                "floor.Hours[h - from] = UiClock.Short(h)"
            },
            new[] { @"Ui\Company\CompanyBlocks.cs", "UiClockRules.ShortSpan(busyFrom, busyTo, twelveHour)" },
            new[] { @"Ui\Designer\DesignerGame.Sheets.cs", "DesignerRules.Clock(value, UiClock.TwelveHour)" },
            new[] { @"Construction\ConstructionDirector.Track.cs", "Ui.UiClock.TwelveHour" }, new[] { @"Civic\CityHallDialog.cs", "Ui.UiClock.Hour(CivicCatalogue.SiteOpens(works.Permits))" },
            new[] { @"Civic\CityHallPhone.cs", "Ui.UiClock.Hour(CivicCatalogue.ResultHour)" }, new[] { @"Family\Errands.cs", "Ui.UiClock.Hour(e.ToHour)", "Ui.UiClock.Hour(e.FromHour)" },
            new[] { @"Economy\Company\CompanyApp.Licences.cs", "Ui.UiClock.Hour(CompanyCatalogue.LateHour)" }, new[] { @"Ui\Company\CompanyLive.Tax.cs", "UiClock.Hour(CompanyCatalogue.LateHour)" },
            new[] { @"Economy\Online\OnlineApp.Shops.cs", "Ui.UiClock.Hour(OnlineCatalogue.DriveFrom)" },
            new[] { @"Economy\Company\CompanyApp.Managers.cs", "Ui.UiClock.Hour(ManagerCatalogue.StaffHour)", "Ui.UiClock.Hour(ManagerCatalogue.RotaHour)", "Ui.UiClock.Hour(d.Hour)" },
            new[] { @"Landmarks\LandmarksDirector.Paper.cs", "Ui.UiClock.Hour(LandmarkRules.KickOff)" }, new[] { @"Sessions\SessionDirector.Desk.cs", "Ui.UiClock.Hour(def.Hour)" },
            new[] { @"Health\HealthApp.cs", "Ui.UiClock.Hour(f.BookedHour)" }, new[] { @"Health\HealthDoctor.cs", "Ui.UiClock.Hour(a.Hour)" },
            new[] { @"Ui\Ventures\HealthLive.cs", "UiClock.Hour(a.Hour)" },
            new[] { @"Health\HealthDirector.Facts.cs", "Ui.UiClock.Hour(a.Hour)" }, new[] { @"RivalsSeen\SeenLines.cs", "w.Hour(at)" }, new[] { @"RivalsSeen\SeenText.cs", "Ui.UiClock.Hour(hour)" },
            new[] { @"RivalsSeen\SeenDialog.cs", "Ui.UiClock.Hour(SeenCatalogue.WorkFrom)" }, new[] { @"Pets\PetText.cs", "Ui.UiClock.Hour(hour)" }
        };
        int absent = 0;
        string absentFirst = string.Empty;
        foreach (string[] place in places)
        {
            string source = ModSource(place[0]);
            for (int i = 1; i < place.Length; i++)
            {
                if (!source.Contains(place[i]))
                {
                    absent++;
                    absentFirst = absentFirst.Length == 0 ? place[0] + " lacks " + place[i] : absentFirst;
                }
            }
        }
        Check(absent == 0, "clock hands: each player-facing line that wrote a time by hand writes it through the clock option now (" + places.Length + " files"
            + (absent > 0 ? "; " + absentFirst : string.Empty) + ")");
    }

    // ------------------------------------------------------------------------------------------------- the texts with a time typed in

    // A colon time of a text as the rules read it: one or two figures, a colon, two figures, with no figure, colon, point or brace before it and no figure or colon after it.
    private static readonly Regex ClockTyped = new Regex(@"(?<![\w:.{])(\d{1,2}):(\d\d)(?![\d:])");

    // Phone pages and dialogues the notices' length does not apply to: this one is a page of a conversation, nearly 240 characters long as it stands.
    private static readonly string[] ClockLongPages = { "reallife_civic_volunteer_offer" };

    private static Dictionary<string, string> ClockWords(string language)
    {
        var words = new Dictionary<string, string>();
        string path = System.IO.Path.Combine(ClockRoot(), "Locales", language + ".json");
        using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path)))
        {
            foreach (JsonProperty p in doc.RootElement.EnumerateObject())
            {
                if (p.Value.ValueKind == JsonValueKind.String)
                {
                    words[p.Name] = p.Value.GetString();
                }
            }
        }
        return words;
    }

    // The listed texts of a language, in a table of their own.
    private static Dictionary<string, string> ClockTable(Dictionary<string, string> words)
    {
        var table = new Dictionary<string, string>();
        foreach (string key in UiClockTextRules.Keys)
        {
            if (words.TryGetValue(key, out string text))
            {
                table[key] = text;
            }
        }
        return table;
    }

    // Whether a table holds each listed text once on the 12 hour clock, or word for word as the language has it.
    private static bool ClockTableIs(Dictionary<string, string> table, Dictionary<string, string> words, bool twelve)
    {
        foreach (KeyValuePair<string, string> pair in table)
        {
            if (pair.Value != (twelve ? UiClockTextRules.Twelve(words[pair.Key]) : words[pair.Key]))
            {
                return false;
            }
        }
        return table.Count > 0;
    }

    private static void ClockTypedTextChecks()
    {
        Dictionary<string, string> en = ClockWords("en");
        var listed = new HashSet<string>(UiClockTextRules.Keys);
        var left = new HashSet<string>(UiClockTextRules.LeftAlone);
        var missing = new List<string>();
        var stale = new List<string>();
        foreach (KeyValuePair<string, string> pair in en)
        {
            bool typed = !pair.Key.StartsWith("reallife_changes", StringComparison.Ordinal) && ClockTyped.IsMatch(pair.Value);
            if (typed && !listed.Contains(pair.Key) && !left.Contains(pair.Key))
            {
                missing.Add(pair.Key);
            }
        }
        foreach (string key in UiClockTextRules.Keys)
        {
            if (!en.TryGetValue(key, out string text) || !ClockTyped.IsMatch(text) || left.Contains(key))
            {
                stale.Add(key);
            }
        }
        foreach (string key in UiClockTextRules.LeftAlone)
        {
            if (!en.TryGetValue(key, out string text) || !ClockTyped.IsMatch(text))
            {
                stale.Add(key);
            }
        }
        Check(missing.Count == 0 && stale.Count == 0 && UiClockTextRules.Keys.Length == listed.Count,
            "clock texts: the list holds exactly the texts of en.json with a typed time, apart from the three named; missing: " + string.Join(", ", missing) + "; stale: " + string.Join(", ", stale));

        Check(UiClockTextRules.Twelve("between 9:00 and 17:00, {place}.") == "between 09:00 AM and 05:00 PM, {place}." && UiClockTextRules.Twelve("12:00") == "12:00 PM"
              && UiClockTextRules.Twelve("00:00") == "12:00 AM" && UiClockTextRules.Twelve("24:00") == "12:00 AM" && UiClockTextRules.Twelve("until 23:59.") == "until 11:59 PM."
              && UiClockTextRules.Twelve("at 9:05") == "at 09:05 AM" && UiClockTextRules.Twelve("0:30 and 12:30") == "12:30 AM and 12:30 PM",
            "clock texts: midnight is 12:00 AM, noon 12:00 PM, the end of a day 24:00 is 12:00 AM, and a time in a sentence is written whole");
        string[] same = { "{hour}:00", "ratio 1:1 and 16:9x", "12:345", "1:1:1", "25:00", "9:60", "24:30", "no time", "9:00.5", "1.9:00", string.Empty, "1:5" };
        bool unchanged = true;
        foreach (string text in same)
        {
            unchanged &= ReferenceEquals(UiClockTextRules.Twelve(text), text);
        }
        Check(unchanged && UiClockTextRules.Twelve(null) == null,
            "clock texts: a placeholder, a ratio, a figure with more digits beside it, an hour past 24 and a minute past 59 are left alone, and a text with no time is returned as it came");

        // The tables as the game holds them: turned, asked again with the same tables (a change of the units), off, on again, and with a table made anew.
        var kept = new Dictionary<(string, string), UiClockTextRules.Written>();
        var tables = new Dictionary<string, Dictionary<string, string>> { ["en"] = ClockTable(en), ["none"] = null };
        int turnedCount = UiClockTextRules.Set(tables, kept, true);
        bool turnedAll = turnedCount == UiClockTextRules.Keys.Length && kept.Count == turnedCount && ClockTableIs(tables["en"], en, true);
        int again = UiClockTextRules.Set(tables, kept, true) + UiClockTextRules.Set(tables, kept, true);
        Check(turnedAll && again == 0 && ClockTableIs(tables["en"], en, true) && tables["en"]["reallife_civic_vote_closed"].Contains("07:00 AM to 08:00 PM"),
            "clock texts: every listed text is turned in English, and asked again after a change of the units (the same tables) none is turned a second time");
        int back = UiClockTextRules.Set(tables, kept, false);
        Check(back == turnedCount && kept.Count == 0 && ClockTableIs(tables["en"], en, false) && UiClockTextRules.Set(tables, kept, false) == 0,
            "clock texts: the option turned off puts each text back word for word, whether or not the game has said in between that its language changed");
        UiClockTextRules.Set(tables, kept, true);
        tables["en"] = ClockTable(en);   // a change of the language: the game's table is a new one
        tables["pt"] = ClockTable(ClockWords("pt"));
        int anew = UiClockTextRules.Set(tables, kept, true);
        Check(anew > turnedCount && ClockTableIs(tables["en"], en, true) && ClockTableIs(tables["pt"], ClockWords("pt"), true),
            "clock texts: the texts of tables made anew are turned from what is in them, in each language");
        UiClockTextRules.Set(tables, kept, true);
        UiClockTextRules.Set(tables, kept, false);
        Check(ClockTableIs(tables["en"], en, false) && ClockTableIs(tables["pt"], ClockWords("pt"), false), "clock texts: ...and are put back word for word in each language");

        string[] languages = { "en", "pt", "zh-cn", "de", "fr", "es", "ru", "nl", "tr", "pl", "ko" };
        int bare = 0, lostHolders = 0, tooLong = 0, turnedTexts = 0;
        string firstBare = string.Empty, firstLong = string.Empty;
        var other = new List<string>();
        var holder = new Regex(@"\{\w+\}");
        foreach (string language in languages)
        {
            Dictionary<string, string> words = ClockWords(language);
            int own = 0;
            foreach (string key in UiClockTextRules.Keys)
            {
                if (!words.TryGetValue(key, out string text))
                {
                    continue;
                }
                string turned = UiClockTextRules.Twelve(text);
                turnedTexts += turned != text ? 1 : 0;
                own += turned == text ? 1 : 0;
                foreach (Match m in ClockTyped.Matches(turned))
                {
                    int after = m.Index + m.Length;
                    if (!(turned.Length >= after + 3 && (turned.Substring(after, 3) == " AM" || turned.Substring(after, 3) == " PM")))
                    {
                        bare++;
                        firstBare = firstBare.Length == 0 ? language + " " + key : firstBare;
                    }
                }
                lostHolders += holder.Matches(text).Count == holder.Matches(turned).Count && Same(holder.Matches(text), holder.Matches(turned)) ? 0 : 1;
                if (text.Length <= 240 && turned.Length > 240 && Array.IndexOf(ClockLongPages, key) < 0)
                {
                    tooLong++;
                    firstLong = firstLong.Length == 0 ? language + " " + key : firstLong;
                }
            }
            if (own > 0)
            {
                other.Add(language + " " + own);
            }
        }
        Check(bare == 0 && lostHolders == 0 && turnedTexts > 600,
            "clock texts: in all eleven languages no colon time is left without AM or PM and every placeholder is kept (" + turnedTexts + " texts turned" + (bare > 0 ? "; bare: "
                + firstBare : string.Empty) + ")");
        Check(tooLong == 0, "clock texts: a text that fitted 240 characters still does after its times are written on the 12 hour clock" + (tooLong > 0 ? "; first: " + firstLong : string.Empty));
        Console.WriteLine("clock texts: texts that keep their own form (no colon time) by language: " + string.Join(", ", other));

        string city = ModSource(@"Meta\MetaCity.cs"), game = ModSource(@"Meta\ClockTextsGame.cs");
        Check(Has(city, "ClockTextsGame.Begin();", "ClockTextsGame.End();")
            && city.IndexOf("ClockTextsGame.Begin();", StringComparison.Ordinal) < city.IndexOf("public static void End()", StringComparison.Ordinal),
            "clock texts: they are turned at the city's load and put back at its end");
        Check(Has(game, "LocalizorManager.OnLanguageChanged = (Action)Delegate.Combine(LocalizorManager.OnLanguageChanged, _onLanguage);",
            "LocalizorManager.OnLanguageChanged = (Action)Delegate.Remove(LocalizorManager.OnLanguageChanged, _onLanguage);",
                  "_onLanguage = Guard.Wrap(OnLanguage);")
              && !game.Contains("Kept.Clear()"),
            "clock texts: they are turned again at each change of language, by a handler behind the guard, taken off at the end, and what was kept is never forgotten in between");
        Check(Has(game, "Guard.Routine(Watch(_generation))", "yield return Look;", "Twelve() != _twelve", "TimeHelper.use12h", "GameContract.LocaleTables.Field", "Set(false);",
            "UiClockTextRules.Set(tables, Kept, twelve)")
              && !game.Contains("void Update(") && !game.Contains("LateUpdate") && game.Contains("new WaitForSecondsRealtime(1f)"),
            "clock texts: the option is looked at once a second behind the guard, with nothing per frame, turning the texts when it is on and putting the originals back when it is off");
    }

    private static bool Same(MatchCollection a, MatchCollection b)
    {
        var left = new List<string>();
        var right = new List<string>();
        foreach (Match m in a)
        {
            left.Add(m.Value);
        }
        foreach (Match m in b)
        {
            right.Add(m.Value);
        }
        left.Sort(StringComparer.Ordinal);
        right.Sort(StringComparer.Ordinal);
        return string.Join("|", left) == string.Join("|", right);
    }
}
