using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;
using RealLifeOverhaul.Ui;

internal static partial class Program
{
    private static bool _personaChecked;

    // Persona, Rivals and Market Insider, every state of each: laid out by the screen checks in every language and frame,
    // with the commands each page answers. The views' own rules are checked once, beside them.
    static partial void UiCasesPersona(UiScreenDef def, List<UiScreenCase> cases)
    {
        if (def.Id == "persona")
        {
            foreach (string state in UiSamples.PersonaStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "persona (" + st + ")", Title = "Persona", Commands = PersonaCommands,
                    Lay = (s, f, dark, k, t) => UiPersona.Lay(s, UiSamples.Persona(t, st), f, dark, k)
                });
            }
        }
        else if (def.Id == "rivals")
        {
            foreach (string state in UiSamples.RivalsStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "rivals (" + st + ")", Title = "Rivals", Commands = RivalsCommands,
                    Lay = (s, f, dark, k, t) => UiRivals.Lay(s, UiSamples.Rivals(t, st), f, dark, k)
                });
            }
        }
        else if (def.Id == "market_insider")
        {
            foreach (string state in UiSamples.MarketStates)
            {
                string st = state;
                cases.Add(new UiScreenCase
                {
                    Def = def, Name = "market insider (" + st + ")", Title = "Market Insider", Commands = MarketCommands,
                    Lay = (s, f, dark, k, t) => UiMarket.Lay(s, UiSamples.Market(t, st), f, dark, k)
                });
            }
        }
        else
        {
            return;
        }
        if (!_personaChecked)
        {
            _personaChecked = true;
            PersonaChecks();
            RivalsChecks();
            MarketChecks();
            WiringChecks();
            DataCellChecks();
            FaceChecks();
        }
    }


    // "The picture of a person": the one rule (UiFaceRules), the painted face that follows the recorded traits, the two sample
    // rivals (one the game has a picture of, one it has none of), and that every screen draws its people through the rule.
    private static void FaceChecks()
    {
        var game = new UiFaceFacts { HasGame = true, GameReady = true };
        var coming = new UiFaceFacts { HasGame = true };
        var painted = new UiFaceFacts { HasTraits = true, Female = true, Age = 70 };
        Check(UiFaceRules.From(game) == UiFaceFrom.Game && UiFaceRules.From(coming) == UiFaceFrom.Waiting && UiFaceRules.From(painted) == UiFaceFrom.Painted
              && UiFaceRules.From(new UiFaceFacts { HasGame = true, HasTraits = true, GameReady = true }) == UiFaceFrom.Game,
            "faces: a person the game has a picture of shows it (a plain disc while it comes, never a painted face); only a person it has none of is painted");
        string name = "Aaron Quill";
        Check((UiFaceRules.PaintSeed(name, painted) & 3) == 1 && (UiFaceRules.PaintSeed(name, new UiFaceFacts { HasTraits = true }) & 3) == 2
              && UiFaceRules.PaintSeed(name, default(UiFaceFacts)) == UiPortraits.Seed(name) && UiFaceRules.PaintAge(painted) == 70 && UiFaceRules.PaintAge(default(UiFaceFacts)) == 0,
            "faces: a painted face takes the sex the mod records, whatever the name suggests, and the name's own hash only for a person it records nothing of");
        var plain = new byte[64 * 64 * 4];
        var same = new byte[plain.Length];
        var old = new byte[plain.Length];
        bool greyer = false, unchanged = true;
        for (int i = 0; i < 12; i++)
        {
            int seed = UiPortraits.SeedFor("Person " + i, i % 2 == 0);
            UiPortraits.Paint(seed, 64, plain, 150f);
            UiPortraits.Paint(seed, 64, same, 150f, 0);
            UiPortraits.Paint(seed, 64, old, 150f, UiFaceRules.GreyFrom + 10);
            unchanged &= SameFace(plain, same);
            greyer |= !SameFace(plain, old);
        }
        Check(unchanged && greyer, "faces: an age the mod does not record changes nothing about a painted face, and an old person's hair is grey");
        UiFaceBook.Clear();
        UiFaceBook.KnowGame("Ana Cole");
        int v = UiFaceBook.Version;
        UiFaceBook.KnowGame("Ana Cole");
        UiFaceBook.KnowTraits("Ana Cole", true, 41);
        UiFaceBook.KnowTraits("Ana Cole", true, 0);
        UiFaceBook.TryGet("Ana Cole", out UiFaceFacts known);
        Check(UiFaceBook.Version == v + 1 && known.HasGame && known.HasTraits && known.Age == 41 && UiFaceBook.HasGame("Ana Cole") && !UiFaceBook.HasGame("Nobody Known"),
            "faces: telling the book what it knows already changes nothing (a screen is not laid out again for it), and an age once told stays");
        UiFaceBook.Clear();
        UiSamples.Rivals(UiWords("en"), "league_faces");   // as a screen reading the game tells it
        bool withPicture = true, without = true;
        foreach (string rival in UiSamples.GameFaces)
        {
            UiFaceBook.TryGet(rival, out UiFaceFacts f);
            withPicture &= UiFaceRules.From(f) != UiFaceFrom.Painted && UiFaceRules.From(new UiFaceFacts { HasGame = true, GameReady = true }) == UiFaceFrom.Game;
        }
        UiFaceBook.TryGet("Marcus Hale", out UiFaceFacts marcus);
        UiFaceBook.TryGet("Priya Raman", out UiFaceFacts priya);
        UiFaceBook.TryGet("Owen Pryce", out UiFaceFacts owen);
        without = UiFaceRules.From(marcus) == UiFaceFrom.Painted && (UiFaceRules.PaintSeed("Marcus Hale", marcus) & 3) == 2 && (UiFaceRules.PaintSeed("Priya Raman", priya) & 3) == 1
                  && UiFaceRules.From(owen) == UiFaceFrom.Painted && UiFaceRules.PaintAge(marcus) == 44;
        Check(withPicture && without && UiSamples.RivalsStates.Length > 0 && Array.IndexOf(UiSamples.RivalsStates, "league_faces") >= 0,
            "faces: the rivals sample has rivals the game has a picture of and rivals it has none of, painted from their recorded sex and age");
        UiFaceBook.Clear();
        string ui = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Ui"));
        string slots = File.ReadAllText(System.IO.Path.Combine(ui, "UiView.Slots.cs")), rivals = File.ReadAllText(System.IO.Path.Combine(ui, "Rivals", "RivalsScreen.cs"));
        string persona = File.ReadAllText(System.IO.Path.Combine(ui, "Persona", "PersonaScreen.cs")), host = File.ReadAllText(System.IO.Path.Combine(ui, "UiHost.cs"));
        string portrait = Between(slots, "case UiKind.Portrait:", "case UiKind.Picture:");
        Check(portrait.Contains("UiFaces.Of(it.Text, it.Value, out bool plain)") && !portrait.Contains("UiSprites.") && host.Contains("UiFaces.Version != _laidFaces"),
            "faces: every portrait the view draws asks the one rule, and a screen shown is laid out again when a game picture arrives");
        Check(rivals.Contains("FaceSources.Rival(d)") && persona.Contains("FaceSources.Player(_v.Name)") && !rivals.Contains("UiSprites.") && !persona.Contains("UiSprites."),
            "faces: the Rivals and Persona screens give their people's pictures to the one rule (the rivals' own, the player's from the HUD), never a painted one");
        int painters = 0;
        foreach (string path in Directory.GetFiles(System.IO.Path.Combine(ui, ".."), "*.cs", SearchOption.AllDirectories))
        {
            if (!path.EndsWith("UiFaces.cs", StringComparison.Ordinal) && !path.EndsWith("UiSprites.cs", StringComparison.Ordinal))
            {
                string text = File.ReadAllText(path);
                painters += text.Contains("UiSprites.Painted(") || text.Contains("UiSprites.Portrait(") ? 1 : 0;
            }
        }
        string staff = File.ReadAllText(System.IO.Path.Combine(ui, "Employees", "EmployeesScreen.View.cs")), rivalStaff = File.ReadAllText(System.IO.Path.Combine(ui, "Employees", "RivalStaffScreen.cs"));
        string contacts = File.ReadAllText(System.IO.Path.Combine(ui, "Contacts", "ContactsScreen.Read.cs")), pictures = File.ReadAllText(System.IO.Path.Combine(ui, "..", "Phone", "Contacts", "ContactPictures.cs"));
        Check(painters == 0 && staff.Contains("FaceSources.Employee(") && rivalStaff.Contains("FaceSources.Employee(") && contacts.Contains("Face(c);") && contacts.Contains("FaceSources.Player(")
              && pictures.Contains("Ui.UiFaces.Source(p.Id,"),
            "faces: no screen paints a face of its own; employees, a rival's staff, contacts and the mod's people (the cast, a partner, a roommate) are told to the one rule");
        string director = ModSource("Ui/UiDirector.cs");
        string forget = MemberText(director, "private static void ForgetFaces()");
        Check(forget.Contains("UiFaces.Clear();") && forget.Contains("ContactFaces.Forget();") && forget.Contains("FaceSources.Forget();") && Between(director, "private static void ForgetCity()", "private static void ForgetFaces()").Contains("ForgetFaces"),
            "faces: a new city forgets everybody told, the picture sources and both caches together, so a name the next save has no picture for is painted");
        TycoonFaceChecks();
    }

    private static bool SameFace(byte[] a, byte[] b)
    {
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i])
            {
                return false;
            }
        }
        return true;
    }

    private static readonly int[] PersonaCommands =
    {
        UiAppWindow.NavCommand, UiPersona.LinkCommand, UiChart.First + UiChart.Point, UiDataTable.First + UiDataTable.Head, UiDataTable.First + UiDataTable.Row,
        UiDataTable.First + UiDataTable.Clear
    };

    private static readonly int[] RivalsCommands =
    {
        UiAppWindow.NavCommand, UiAppWindow.ActionCommand, UiRivals.ChartTabCommand, UiRivals.RowActionCommand, UiRivals.RowLinkCommand, UiChart.First + UiChart.Point,
        UiDataTable.First + UiDataTable.Head, UiDataTable.First + UiDataTable.Row, UiDataTable.First + UiDataTable.Clear
    };

    private static readonly int[] MarketCommands =
    {
        UiAppWindow.NavCommand, UiMarket.MapCommand, UiMarket.TableTabCommand, UiMarket.SwitchCommand, UiMarket.EventCommand, UiMarket.OptionCommand,
        UiDataTable.First + UiDataTable.Head, UiDataTable.First + UiDataTable.Filter, UiDataTable.First + UiDataTable.Search, UiDataTable.First + UiDataTable.Row,
        UiDataTable.First + UiDataTable.Clear
    };

    // What the Persona view promises beyond the layout: the worth as the game adds it, a debt kept out of the donut and shown
    // under it, the ring the happiness's grade, the modifiers' sign as the game writes it, the courses and goals counted as
    // the game's header counts them, and a course group's glyph by its heading.
    private static void PersonaChecks()
    {
        UiWords en = UiWords("en");
        var v = new PersonaView { Name = "Maya Okafor", Cash = 100f, Investments = 50f, Assets = 200f, Loans = 80f, Happiness = 81 };
        Check(PersonaViews.Worth(v) == 270f, "persona: the worth is cash, investments and assets less the loans, as the game adds it");
        var m = new UiPersonaModel();
        PersonaViews.Persona(m, en, v);
        Check(m.WealthShares.Length == 3 && m.WealthShares[0] == 100f && m.LoansValue != null && m.LoansValue.StartsWith("-"),
            "persona: what is owned are the donut's slices and the loans stand under them, with their minus");
        Check(m.Profile.Ring == UiTokens.Grade(81) && PersonaViews.Mood(-5) == UiTokens.Grade(0), "persona: the face's ring is the happiness on the mood scale");
        Check(PersonaViews.Signed(15) == "+15%" && PersonaViews.Signed(-4) == "-4%" && PersonaViews.Signed(0) == "+0%", "persona: a modifier's share is written with its sign, as the game writes it");
        var courses = new[]
        {
            new PersonaCourse { State = PersonaCourseState.Done }, new PersonaCourse { State = PersonaCourseState.Under }, new PersonaCourse { State = PersonaCourseState.Done },
        };
        Check(PersonaViews.Done(courses) == 2 && PersonaViews.Done(null) == 0, "persona: the courses done are counted, none for no list");
        Check(PersonaViews.GoalsDone(new[] { new PersonaGoal { Tiers = 3 }, new PersonaGoal { Tiers = 2 } }) == 1, "persona: a goal counts as done with its three tiers reached");
        Check(PersonaViews.GroupIcon(null) == UiIcon.Briefcase && PersonaViews.GroupIcon("reallife_persona_edu_group_nursing") == UiIcon.Heartbeat
              && PersonaViews.GroupIcon("reallife_persona_edu_group_some_new_one") == UiIcon.Cap,
            "persona: the game's diplomas wear the business school's glyph, each of the mod's groups its own, one the kit does not know the cap");
        Check(PersonaViews.StateTone(PersonaCourseState.Done) == UiRole.Ok && PersonaViews.StateTone(PersonaCourseState.Stopped) == UiRole.Danger
              && PersonaViews.StateTone(PersonaCourseState.NotStarted) == UiRole.Muted, "persona: a course's chip says done, under way, waiting or stopped in its tone");
        Check(PersonaViews.StateOf("persona_education_completed", false) == PersonaCourseState.Done && PersonaViews.StateOf("reallife_persona_edu_exam", false) == PersonaCourseState.Waiting
              && PersonaViews.StateOf("persona_education_completed_percentage", false) == PersonaCourseState.Under && PersonaViews.StateOf("reallife_persona_edu_withdrawn", false)
              == PersonaCourseState.Stopped && PersonaViews.StateOf("persona_education_not_started", false) == PersonaCourseState.NotStarted
              && PersonaViews.StateOf("reallife_persona_edu_classes", true) == PersonaCourseState.Done, "persona: a course's state is read from its status words' key, its tick meaning done");
        Check(System.Math.Abs(PersonaViews.Fraction("$186,420 / $1,000,000") - 0.18642f) < 1e-4f && System.Math.Abs(PersonaViews.Fraction("1.234 / 2.468") - 0.5f) < 1e-4f
              && PersonaViews.Fraction(null) < 0f && PersonaViews.Fraction("Done") < 0f && PersonaViews.Fraction("7 / 5") == 1f,
            "persona: a goal's way through its tier is read from the game's progress words, its separators passed over, none without them");
        var mods = new[] { new PersonaModifier { Name = "a", Amount = 5 }, new PersonaModifier { Name = "b", Amount = -12 }, new PersonaModifier { Name = "c", Amount = 8 },
            new PersonaModifier { Name = "d", Amount = 1 } };
        UiPersonaLine[] top = PersonaViews.TopMoods(mods);
        Check(top.Length == UiPersona.MostLines && top[0].Words == "b" && top[0].Sign == -1 && top[1].Words == "c", "persona: the overview shows the moods that move the happiness most, a fall as much as a lift");
        var next = PersonaViews.NextGoals(en, new[] { new PersonaGoal { Title = "done", Tiers = 3, Progress = "5 / 5" }, new PersonaGoal { Title = "far", Tiers = 1, Progress = "1 / 10" },
            new PersonaGoal { Title = "near", Tiers = 0, Progress = "9 / 10" } });
        Check(next.Length == 2 && next[0].Words == "near" && PersonaViews.GoalIcon("BankBalanceGoal") == UiIcon.Bank && PersonaViews.GoalIcon("SomeNewGoal") == UiIcon.Trophy,
            "persona: the goals on their way leave out those with every tier and put the nearest first, each with its kind's glyph");
        UiPersonaModel fresh = UiSamples.Persona(en, "new_overview");
        Check(fresh.Profile.FactValues.Length == 1 && fresh.WealthShares.Length == 1, "persona: a new character's head and donut show what there is, not rows of zeros");
        UiPersonaModel goals = UiSamples.Persona(en, "rich_goals");
        Check(goals.Table.SortColumn == 1 && goals.Table.Columns[1].Kind == UiCellKind.Steps && goals.Table.Columns[1].Steps == PersonaViews.GoalsTiers,
            "persona: the goals' tiers stand as three pips under the game's own sort of the current tier");
    }

    // The league's rules: stars by place, a week's change and its colour from the player's side, and the chosen rival's head.
    private static void RivalsChecks()
    {
        Check(RivalsViews.Stars(0, 9, false) == 10 && RivalsViews.Stars(8, 9, false) == 1 && RivalsViews.Stars(3, 9, true) == 0 && RivalsViews.Stars(0, 1, false) == 10,
            "rivals: the league's top rates five stars, its foot a half, a defeated rival none");
        Check(float.IsNaN(RivalsViews.Change(100f, float.NaN)) && float.IsNaN(RivalsViews.Change(100f, 0f)) && System.Math.Abs(RivalsViews.Change(150f, 100f) - 0.5f) < 1e-4f
              && System.Math.Abs(RivalsViews.Change(-50f, -100f) - 0.5f) < 1e-4f, "rivals: a week's change is a share of where it stood, none without a week's history or from nothing");
        UiWords en = UiWords("en");
        UiRivalsModel league = UiSamples.Rivals(en, "league");
        Check(league.Table.Selected == 1 && league.ProfileActions.Length == 2 && league.ProfileActions[0].Key == UiAction.Option && league.ProfileActions[1].Key == UiAction.Count && league.Profile.Ring == UiRole.None,
            "rivals: the chosen rival is the league's chosen row, Open in Contacts on P beside Show on map, and no mood ring on a rival's face");
        int change = RivalsViews.ColumnChange;
        Check(league.Table.Rows[0].Tones[change] == UiRole.Danger && league.Table.Rows[2].Tones[change] == UiRole.Ok && league.Table.Rows[0].Values[change] == 1
              && league.Table.Columns[2].Kind == UiCellKind.Money && league.Table.Columns[change].Kind == UiCellKind.Trend,
            "rivals: good and bad are the player's: a rival's rise reads bad, the player's own good");
        UiRivalsModel businesses = UiSamples.Rivals(en, "businesses");
        Check(businesses.RowActions.Length == 2 && businesses.RowActions[1].Key == UiAction.Alt && businesses.RowLink != null && businesses.Table.Columns[0].Kind == UiCellKind.Tile,
            "rivals: a business's row offers its locate link, Open in BizMan and Set destination on F, its type on a tile");
        UiRivalsModel empty = UiSamples.Rivals(en, "league_empty");
        Check(empty.Table.RowCount == 0 && empty.ProfileActions.Length == 0 && empty.Profile.Rating == -1, "rivals: an empty league asks nothing of a rival and rates no one");
        RivalsDayChecks(en);
    }

    // The chart of the chosen rival's development and the league's week column on the early days of a save (the owner's day 5): days in
    // order and none before day 1, the count as the table's, an axis that fits the data, and a week that waits for day 8.
    private static void RivalsDayChecks(UiWords en)
    {
        RivalsViews.Tidy(new[] { -1, 1, 0, 2, 3, 4, 5 }, new float[] { 10, 11, 12, 13, 14, 15, 16 }, 5, out int[] days, out float[] values);
        Check(days.Length == 5 && days[0] == 1 && days[1] == 2 && days[4] == 5 && values[0] == 11f && values[1] == 13f && values[4] == 16f,
            "rivals: the game's chart window (day -1, 1, 0, 2 to 5 as the owner saw it) is cut to the days that exist and put in order");
        RivalsViews.Tidy(new[] { 9, 7, 8, 8, 12 }, new float[] { 1, 2, 3, 4, 5 }, 10, out days, out values);
        Check(days.Length == 3 && days[0] == 7 && days[1] == 8 && days[2] == 9 && values[1] == 4f, "rivals: a day twice is one point (its last value) and no day after today is charted");
        UiRivalsModel count = UiSamples.Rivals(en, "league_early");
        UiRivalsModel income = UiSamples.Rivals(en, "league_early_income");
        bool ordered = true, plain = true;
        foreach (UiRivalsModel m in new[] { count, income })
        {
            int last = 0;
            for (int i = 0; i < m.Chart.Points.Length; i++)
            {
                int day = int.Parse(m.Chart.Points[i].Replace("Day ", ""));
                ordered &= day > last && day >= RivalsViews.FirstDay;
                last = day;
                plain &= !m.Chart.Points[i].Contains("-") && m.Chart.Points[i] != "Day 0";
            }
        }
        Check(ordered && plain && count.Chart.Points.Length == 5 && income.Chart.Points.Length == 5 && count.Chart.Points[0] == "Day 1" && count.Chart.Points[4] == "Day 5",
            "rivals: on day 5 the chart reads Day 1 to Day 5 in order, with no Day 0 and no negative day");
        float[] line = count.Chart.Series[0].Values;
        int tableCount = int.Parse(count.Table.Rows[count.Table.Selected].Cells[3]);
        Check(line.Length == 5 && line[line.Length - 1] == tableCount && tableCount == 11 && Array.TrueForAll(line, v => v == tableCount),
            "rivals: the count chart ends on the same number of businesses as the table says (" + line[line.Length - 1] + " and " + tableCount + ")");
        UiChart.Scale(count.Chart, out float lo, out float hi, out float step);
        Check(count.Chart.Whole && lo < line[0] && hi > line[0] && hi - lo >= 2f && UiChart.OnStep(lo, step) && UiChart.OnStep(hi, step) && step == (float)Math.Round(step)
              && line[0] - lo > 0f && hi - line[0] > 0f && Math.Abs((line[0] - lo) - (hi - line[0])) <= step,
            "rivals: a count that has not moved stands as a flat line in the middle of a real range of whole steps (" + lo + " to " + hi + " by " + step + "), not on the foot of 30 to 31");
        var flat = new UiChartModel { Kind = UiChartKind.Line, Whole = true, Series = new[] { new UiSeries { Values = new[] { 29f, 29f, 29f } } } };
        UiChart.Scale(flat, out float flo, out float fhi, out float fstep);
        var rising = new UiChartModel { Kind = UiChartKind.Line, Whole = true, Series = new[] { new UiSeries { Values = new[] { 28f, 29f, 30f } } } };
        UiChart.Scale(rising, out float rlo, out float rhi, out float rstep);
        Check(flo < 29f && fhi > 29f && fstep >= 1f && rlo == 28f && rhi == 30f && rstep == 1f && UiChart.WholeStep(2.5f) == 5f && UiChart.WholeStep(0.4f) == 1f && UiChart.WholeStep(30f) == 50f,
            "rivals: counts step by 1, 2, 5 of a power of ten, so no two ticks of a count read alike");
        float[] money = income.Chart.Series[0].Values;
        UiChart.Scale(income.Chart, out float mlo, out float mhi, out float mstep);
        Check(!income.Chart.Whole && mlo <= money[0] && mhi >= money[4] && mhi - mlo <= (money[4] - money[0]) * 6f && mlo > 0f,
            "rivals: the weekly income chart's axis is fitted to its days' own values, not run from nothing");
        bool waits = count.Table.Columns.Length == 5 && Array.TrueForAll(count.Table.Columns, c => c.Kind != UiCellKind.Trend), empty = true;
        foreach (UiDataRow r in count.Table.Rows)
        {
            empty &= r.Cells.Length == 5 && r.Values.Length == 5 && r.Tones.Length == 5;
        }
        UiRivalsModel later = UiSamples.Rivals(en, "league");
        bool shown = later.Table.Columns[RivalsViews.ColumnChange].Title == "7 day change";
        int figures = 0;
        foreach (UiDataRow r in later.Table.Rows)
        {
            figures += string.IsNullOrEmpty(r.Cells[RivalsViews.ColumnChange]) ? 0 : 1;
        }
        Check(waits && empty && shown && figures > 10 && !RivalsViews.WeekShown(5) && !RivalsViews.WeekShown(7) && RivalsViews.WeekShown(8),
            "rivals: before day 8 the league has no week column at all (it would be empty); from day 8 it is headed 7 day change and compares");
        RivalsFactsFit();
        string ui = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Ui"));
        string screen = File.ReadAllText(System.IO.Path.Combine(ui, "Rivals", "RivalsScreen.cs"));
        Check(screen.Contains("_v.Today = SaveGameManager.Current != null ? SaveGameManager.Current.Day : 0;"), "rivals: the screen tells the view the game's day, which the chart and the week column keep to");
    }


    // The chosen rival's head with a three digit count of buildings and an eleven digit worth (the game cut "183 buildings" with an ellipsis): in every language and
    // frame every fact's value is drawn whole, in the league and on the other tabs. The general fit rule skips a value that may truncate, so this reads them itself.
    private static void RivalsFactsFit()
    {
        int cut = 0, seen = 0;
        string first = string.Empty;
        foreach (string state in new[] { "league", "businesses", "buildings" })
        {
            foreach (string lang in ModLanguages.All)
            {
                UiWords t = UiWords(lang);
                UiRivalsModel m = UiSamples.Rivals(t, state);
                foreach (float aspect in UiAspects)
                {
                    var scene = new UiScene();
                    UiRivals.Lay(scene, m, UiFrame.FullMenu(aspect, m.Title), true, UiDefaultKeys.Keyboard);
                    for (int i = 0; i < scene.ItemCount; i++)
                    {
                        UiItem it = scene.Items[i];
                        if (it.Kind != UiKind.Text || Array.IndexOf(m.Profile.FactValues, it.Text) < 0)
                        {
                            continue;
                        }
                        seen++;
                        if (!UiTextRules.Fits(it.Text, it.Style, it.W))
                        {
                            cut++;
                            first = first.Length == 0 ? state + " " + lang + " " + aspect.ToString("0.00") + ": " + it.Text + " in " + (int)it.W : first;
                        }
                    }
                }
            }
        }
        UiRivalsModel rich = UiSamples.Rivals(UiWords("en"), "league");
        string all = string.Join("|", rich.Profile.FactValues);
        Check(cut == 0 && seen > 500 && all.Contains("183 buildings worth $29,691,160,576") && rich.Profile.Wrap,
            "rivals: a head with 183 buildings worth eleven digits shows every fact whole in every language and frame (" + seen + " read" + (cut > 0 ? ", cut: " + first : "") + ")");
    }

    // Market Insider's rules: the import price graded, every district its colour with the mod's own apart, and the glyphs.
    private static void MarketChecks()
    {
        Check(MarketViews.ImportGrade(0.5f) == 100 && MarketViews.ImportGrade(1.3f) == 0 && MarketViews.ImportGrade(0.9f) == 50 && MarketViews.ImportGrade(3f) == 0,
            "market: an import price index grades best at the game's lowest and poorest at its highest");
        var tints = new HashSet<UiRole>();
        string[] districts =
        {
            "ba:neighborhood_garmentdistrict", "ba:neighborhood_hellskitchen", "ba:neighborhood_industrycity", "ba:neighborhood_lowermanhattan", "ba:neighborhood_midtown",
            "ba:neighborhood_murrayhill", "ba:neighborhood_thehamptons", "reallife_neighborhood_uptown", "reallife_neighborhood_cedarheights"
        };
        foreach (string d in districts)
        {
            tints.Add(MarketViews.DistrictTint(d));
        }
        Check(tints.Count == districts.Length && !tints.Contains(UiRole.Text2) && MarketViews.DistrictTint("ba:neighborhood_some_new_one") == UiRole.Text2,
            "market: every district the mod knows wears a colour of its own, the mod's two among them, and a new one the quiet grey");
        Check(MarketViews.EventIcon("Hype") == UiIcon.Fire && MarketViews.EventIcon("SomethingNew") == UiIcon.Info && MarketViews.BusinessIcon("ba:businesstype_coffeeshop") == UiIcon.Coffee
              && MarketViews.BusinessIcon("ba:businesstype_some_new_one") == UiIcon.Store && MarketViews.BuildingIcon("ba:buildingtype_residential") == UiIcon.Home,
            "market: events, business types and building types wear their glyphs, one the kit does not know a plain one");
        UiWords en = UiWords("en");
        UiMarketModel sale = UiSamples.Market(en, "estate_for_sale");
        Check(sale.SwitchLabel != null && sale.SwitchOn && sale.Table.Columns[0].Kind == UiCellKind.Tile, "market: real estate has its for sale switch, on, and each type on its tile");
        UiMarketModel demands = UiSamples.Market(en, "uptown_demands");
        Check(demands.SwitchLabel == null && demands.Districts.Length == 9 && demands.Table.Columns[3].Graded && demands.TableTabs.Length == 3,
            "market: the demand has no switch, every district is listed, the import price graded, and the events are a tab of their own");
        var scene = new UiScene();
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "Market Insider");
        UiMarketModel open = UiSamples.Market(en, "filter_open");
        UiMarket.Lay(scene, open, frame, true, UiDefaultKeys.Keyboard);
        Check(ListUnder(scene, UiDataTable.FilterLeft(open.Table, 0, open.TableX), open.TableY + UiTokens.Control), "market: the filter's list opens under its own choice");
        string longer = "Riverside Wholesale is currently experiencing a shortage of Croissant, Baguette, Muffin and Pain au Chocolat. Expected duration is 4 days and then some more.";
        string cut = UiEventList.Lines(longer, UiStyle.Small, 300f, 2);
        Check(UiTextRules.Lines(cut, UiStyle.Small, 300f, 0, out float _) <= 2 && cut.EndsWith("…") && UiEventList.Lines("Short", UiStyle.Small, 300f, 2) == "Short",
            "market: an event's sentence is cut at a whole word to its two lines, a short one left whole");
    }

    // The big table's picture cells: a trend's arrow follows its sign in good or bad's colour, a tile wears its type's glyph,
    // steps fill gold up to those reached.
    private static void DataCellChecks()
    {
        var table = new UiDataTableModel
        {
            Columns = new[]
            {
                new UiDataColumn { Title = "Type", Kind = UiCellKind.Tile, Width = 200f }, new UiDataColumn { Title = "Change", Kind = UiCellKind.Trend, Width = 96f },
                new UiDataColumn { Title = "Tiers", Kind = UiCellKind.Steps, Steps = 3, Width = 144f },
            },
            Rows = new[]
            {
                new UiDataRow { Cells = new[] { "Office", "+12%", "Silver" }, Values = new[] { (int)UiIcon.Briefcase, 1, 2 } },
                new UiDataRow { Cells = new[] { "Retail", "-4%", null }, Values = new[] { (int)UiIcon.Store, -1, 0 } },
            },
            RowCount = 2, Selected = -1
        };
        var s = new UiScene();
        s.Begin("cells", 1920f, 1080f, true);
        UiDataTable.Lay(s, UiAt.Screen, table, 100f, 100f, 900f, 300f, UiDefaultKeys.Keyboard);
        int up = 0, down = 0, tiles = 0, gold = 0;
        for (int i = 0; i < s.ItemCount; i++)
        {
            ref UiItem it = ref s.Items[i];
            up += it.Kind == UiKind.Icon && it.Icon == UiIcon.TrendUp && it.Fill == UiRole.Ok ? 1 : 0;
            down += it.Kind == UiKind.Icon && it.Icon == UiIcon.TrendDown && it.Fill == UiRole.Danger ? 1 : 0;
            tiles += it.Kind == UiKind.Icon && (it.Icon == UiIcon.Briefcase || it.Icon == UiIcon.Store) ? 1 : 0;
            gold += it.Kind == UiKind.Box && it.Fill == UiRole.Gold ? 1 : 0;
        }
        Check(up == 1 && down == 1 && tiles == 2 && gold == 2,
            "kit: the big table's trend arrow follows its sign in its own colour, a type's glyph stands on its tile and steps fill gold to those reached ("
            + up + " up, " + down + " down, " + tiles + " tiles, " + gold + " gold pips)");
        Check(UiDataCells.StepsWidth(3) % UiTokens.Grid == 0f, "kit: a steps column's width is on the grid");
    }
}
