using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The labs' last stage (the design's 4.16 stage 2 on the screens, and what it left): the review's third question at the desk, on the lab's page and in the manager's hands, the Game tree on
// the pages of both interfaces, what the studio's lab gives a game said where the game is, the year test, and the save carrying the told marks and the new fields together. Part of "--research".
internal static partial class Program
{
    private static void ResearchFinishChecks()
    {
        ResearchWorkQuestionChecks();
        ResearchWorkLineChecks();
        ResearchGamePageChecks();
        ResearchYearChecks();
        ResearchFinishSaveChecks();
        ResearchFinishSourceChecks();
    }

    private static LabFacts ResearchStudioFacts(int day = 300, bool noEngine = false, int firstDay = 40) =>
        new LabFacts { Firm = "Pixel Barn", Kind = (int)FirmKind.Games, People = 18, Day = day, PriceLevel = 1000, Engineering = 100, CrewMilli = 0, Cash = long.MaxValue / 8, Trees = 1 << (int)ResearchTree.Game, NoEngine = noEngine, FirstDay = firstDay };

    // ---------------------------------------------------------------- the third question at the desk

    private static void ResearchWorkQuestionChecks()
    {
        string links = ResearchSrc(@"Wiring\Wiring.ResearchLinks.cs");
        Dictionary<string, string> en = LocaleFile("en");
        Match step = Regex.Match(links, @"TitleKey = D \+ ""step_results"", Choices = new\[\] \{ C\(""(\w+)"", (\d+)\), C\(""(\w+)"", (\d+)\), C\(""(\w+)"", (\d+)\) \}");
        Check(step.Success && step.Groups[1].Value == "results_publish" && step.Groups[3].Value == "results_patent" && step.Groups[5].Value == "results_keep"
              && ResearchRules.PublishOfDesk(0) == ResearchRules.Publish && ResearchRules.PublishOfDesk(1) == ResearchRules.Patent && ResearchRules.PublishOfDesk(2) == ResearchRules.KeepInHouse,
            "research work: the review's third question lists publish, patent and keep it in house in the order the director reads them");
        Check(links.Contains("TitleKey = D + \"step_push\"") && links.Contains("TitleKey = D + \"step_hard\"") && links.IndexOf("step_hard", StringComparison.Ordinal) < links.IndexOf("step_results", StringComparison.Ordinal)
              && Regex.Matches(links, @"new SessionStep").Count == 3,
            "research work: the review asks where the lab pushes, how hard, and then what it does with its work");
        string publish = en["reallife_research_desk_results_publish_trade"], patent = en["reallife_research_desk_results_patent_trade"], keep = en["reallife_research_desk_results_keep_trade"];
        Check(publish.Contains((ResearchRules.PublishName / 10).ToString(CultureInfo.InvariantCulture) + " per cent") && ResearchRules.LearnPublish == 200 && publish.Contains("a fifth")
              && patent.Contains((ResearchRules.PatentRp / 10).ToString(CultureInfo.InvariantCulture) + " per cent of the last project's points") && patent.Contains((ResearchRules.LearnPatent / 10).ToString(CultureInfo.InvariantCulture) + " per cent")
              && ResearchRules.LearnKeep == 100 && keep.Contains("a tenth") && keep.Contains("nothing"),
            "research work: what each answer says it trades is the rules' figure (a name of " + ResearchRules.PublishName / 10 + " per cent, a patent of " + ResearchRules.PatentRp / 10 + " per cent, the rivals closing a fifth, 3 per cent or a tenth)");
        Check(ResearchRules.SoundWorkAnswer == 2 && ResearchRules.PublishOfDesk(ResearchRules.SoundWorkAnswer) == ResearchRules.KeepInHouse && ResearchRules.PatentFee(new LabFirm { LastRp = 99999 }) > 0
              && ResearchSrc(@"Tech\TechDirector.ResearchDesk.cs").Contains("step == 2 ? ResearchRules.SoundWorkAnswer"),
            "research work: a manager's review keeps the work in house, which costs nothing, so a manager never spends the owner's money on a patent");
        string desk = ResearchSrc(@"Tech\TechDirector.ResearchDesk.cs");
        Check(desk.Contains("if (choices != null && choices.Length > 2)") && desk.Contains("ResearchPublish(place, choices[2])") && desk.Contains("Notifications.Show(work.Done ? NotificationType.Success : NotificationType.Warning, work.Key, Data(work.Pairs), 10f);")
              && desk.IndexOf("ResearchRules.Review(lab, firm.File", StringComparison.Ordinal) < desk.IndexOf("ResearchPublish(place, choices[2])", StringComparison.Ordinal),
            "research work: the answer to the third question reaches the lab after the review is held, and its own notice tells what it did");
        Check(ResearchSrc(@"Tech\TechDirector.ResearchTests.cs").Contains("ResearchPick(place, 0), ResearchPick(place, 1), ResearchPick(place, 2)") && ResearchSrc(@"Tech\TechDirector.ResearchDesk.cs").Contains("ResearchRules.SoundHard(firm.File.Debt)"),
            "research work: the test review is held with all three of a manager's sound answers");
        Check(ResearchSrc(@"Tech\TechDirector.ResearchGames.cs").Contains("lab.Publish = ResearchRules.KeepInHouse;   // the notice says the lab keeps its work in house"),
            "research work: a patent the wallet cannot pay leaves the lab keeping its work in house, as the notice says, and not on its last answer");
    }

    // ---------------------------------------------------------------- what the lab says it does with its work

    private static void ResearchWorkLineChecks()
    {
        var fmt = new ResearchFmt();
        var lab = ResearchLab(0);
        string keep = fmt.Say(ResearchViews.Work(lab, fmt));
        lab.Publish = ResearchRules.Publish;
        string publish = fmt.Say(ResearchViews.Work(lab, fmt));
        lab.Publish = ResearchRules.Patent;
        string free = fmt.Say(ResearchViews.Work(lab, fmt));
        lab.LastRp = 1000;
        string patent = fmt.Say(ResearchViews.Work(lab, fmt));
        lab.Publish = 9;
        string beyond = fmt.Say(ResearchViews.Work(lab, fmt));
        lab.Publish = -4;
        string below = fmt.Say(ResearchViews.Work(lab, fmt));
        Check(keep == "Its work stays in house. The rivals close 10% of the gap to your lab each month." && publish.Contains("2%") && publish.Contains("20%") && publish.StartsWith("Its work is published")
              && free.Contains("costs nothing until a project") && free.Contains("3%") && patent.Contains("$" + (ResearchRules.PatentFee(lab) / 100).ToString("N0", CultureInfo.InvariantCulture)) && patent.Contains("3%")
              && beyond == patent && below == keep && fmt.Missing.Count == 0,
            "research work: the lab's page says what it does with its work, what that does for the rivals, and what a patent would cost (" + keep + " | " + publish + " | " + patent + ")");
        ResearchLabView view = ResearchViews.Lab(ResearchLab(100), ResearchFacts(), 1, 0, 0, 0, fmt);
        Check(view.Work != null && view.Work.Key == "reallife_research_work_keep" && view.Studios == null, "research work: every lab's page carries the line, and only a game studio's page carries the rival studios' line");
        // a game studio's page says what the rival studios' labs add: the rules' own numbers
        LabFirm studio = ResearchLab(100);
        ResearchLabView sv = ResearchViews.Lab(studio, ResearchStudioFacts(day: 700, firstDay: 40), 5, 0, 0, 0, fmt);
        string said = fmt.Say(sv.Studios);
        Check(sv.Studios != null && said.Contains(ResearchRules.StudioEdge(0, 700, 40) + " points of quality to a small studio's") && said.Contains("to a mid-size one's") && said.Contains("and " + ResearchRules.StudioEdge(2, 700, 40) + " to a big one's")
              && ResearchRules.StudioEdge(0, 700, 40) == 1 && ResearchRules.StudioEdge(1, 700, 40) == 2 && ResearchRules.StudioEdge(2, 700, 40) == 3,
            "research work: a game studio's page says what the rival studios' labs add to their releases today (" + said + ")");
        ViewLine before = ResearchViews.Studios(10, 0), early = ResearchViews.Studios(100, 90);
        Check(fmt.Say(before).Contains("add 0 points of quality") && fmt.Say(early).Contains("add 0 points"), "research work: before the labs began, or before the first point, the rival studios add nothing and the line says 0");
    }

    // ---------------------------------------------------------------- the Game tree on the pages

    private static void ResearchGamePageChecks()
    {
        var fmt = new ResearchFmt();
        LabFirm lab = ResearchLab(100000);
        ResearchLabView v = ResearchViews.Lab(lab, ResearchStudioFacts(), 1, 501, 0, 0, fmt);
        Check(v.Trees.Count == 1 && v.Trees[0] == (int)ResearchTree.Game && v.Tree == (int)ResearchTree.Game && v.Rows.Count == 12 && v.Rows.All(r => r.Node.Tree == 5) && v.Card != null && v.Card.Id == 501
              && fmt.Say(new ViewLine { Key = ResearchCatalogue.TreeKeys[4] }) == "Game",
            "research game page: a studio's lab page shows the Game tree and its twelve technologies, and the picked one's card");
        Check(v.Card.Effects.Count == 1 && fmt.Say(v.Card.Effects[0]) == "Engineering craft +0.2" && v.Card.Quote.Ok && v.Card.Refusal == null && v.Card.Top == 3,
            "research game page: a technology's card says the figure it moves in the unit the studio reads it in (" + fmt.Say(v.Card.Effects[0]) + ")");
        LabFirm ready = ResearchLab(100000, 501, 2, 502, 1);   // what the engine upgrade needs first
        ResearchLabView hold = ResearchViews.Lab(ready, ResearchStudioFacts(noEngine: true), 5, 504, 0, 0, fmt), open = ResearchViews.Lab(ready, ResearchStudioFacts(noEngine: false), 5, 504, 0, 0, fmt);
        ResearchLabView locked = ResearchViews.Lab(lab, ResearchStudioFacts(noEngine: true), 5, 504, 0, 0, fmt);
        Check(hold.Card.Refusal != null && hold.Card.Quote.Why == ResearchWhy.NoEngine && fmt.Say(hold.Card.Refusal) == "The studio's own engine is not built yet." && !hold.Card.Quote.Ok
              && fmt.Say(hold.Card.Cost).Contains("$") && open.Card.Quote.Why == ResearchWhy.None && open.Card.Refusal == null && locked.Card.Quote.Why == ResearchWhy.Locked,
            "research game page: the studio engine upgrade, once its other needs are met, says the engine is not built with its price still shown, and says nothing of it once it is");
        Check(ResearchViews.Lab(lab, ResearchStudioFacts(noEngine: true), 5, 501, 0, 0, fmt).Card.Quote.Why != ResearchWhy.NoEngine, "research game page: only the engine upgrade waits for the engine, no other technology does");
        // a studio's finished tree offers its generation, and the studio is not offered another firm's tree
        LabFirm finished = ResearchTreeDone((int)ResearchTree.Game, 100000);
        ResearchLabView g = ResearchViews.Lab(finished, ResearchStudioFacts(), 5, ResearchCatalogue.GenerationId(5), 0, 0, fmt);
        Check(g.Next != null && g.NextGeneration == 1 && g.Card != null && g.Card.Quote.Ok && fmt.Say(new ViewLine { Key = g.Card.NameKey, Pairs = g.Card.NamePairs }) == "Game generation 1",
            "research game page: a finished Game tree offers its generations, as the others do");
        ResearchLabView software = ResearchViews.Lab(lab, ResearchFacts(), 5, 0, 0, 0, fmt);
        Check(!software.Trees.Contains(5) && software.Tree != 5, "research game page: a software firm is never offered the Game tree");
        // what the studio's lab gives a game, said where the game is
        var e = new ResearchEffect { CraftEng = 400, Servers = -100, Piracy = -65 };
        ViewLine line = ResearchViews.Product(e, fmt, 5, true), plain = ResearchViews.Product(e, fmt);
        var many = new ResearchEffect { CraftEng = 200, CraftDesign = 200, CraftProduct = 200, WorkCut = -20, Servers = -100, Piracy = -65, Hype = 50 };
        ViewLine more = ResearchViews.Product(many, fmt, 5, true);
        Check(line.Key == "reallife_research_game" && fmt.Say(line) == "Research gives this game: Engineering craft +0.4, Server cost -10.0%, Share who pirate -6.5%." && plain.Key == "reallife_research_product"
              && more.Key == "reallife_research_game_more" && more.Pairs[3] == "2" && ResearchViews.Product(default(ResearchEffect), fmt, 5, true) == null && fmt.Missing.Count == 0,
            "research game page: a game's page says what its studio's lab gives it, in the figures the studio reads, and nothing when it gives none (" + fmt.Say(line) + ")");
        string desk = ResearchSrc(@"Tech\TechDirector.StudioDesk.cs"), kit = ResearchSrc(@"Ui\Tech\TechLive.Game.cs"), old = ResearchSrc(@"Tech\Firms\TechApp.Pages.cs");
        Check(desk.Contains("ViewLine research = _researchOn && screen != null ? ResearchViews.Product(p.Edge, fmt, 5, true) : null;") && desk.Contains("screen.Section(\"reallife_ui_tech_sec_research\").Lines.Add(research);")
              && kit.Contains("_d.StudioGameScreen(") && old.Contains("p.K == ProductKind.Game && WriteGame(box, p)"),
            "research game page: both interfaces draw a game from the one studio screen, which carries the lab's line");
        string pageApp = ResearchSrc(@"Tech\Firms\TechApp.Research.cs"), pageKit = ResearchSrc(@"Ui\Tech\TechLive.Research.cs"), rivalsApp = ResearchSrc(@"Tech\Firms\TechApp.Rivals.cs"), rivalsKit = ResearchSrc(@"Ui\Tech\TechLive.Contracts.cs");
        Check(pageApp.Contains("box.Line(Words(v.Work), Tone(v.Work.Tone));") && pageKit.Contains("card.Say(Words(v.Work), Ink(v.Work.Tone));") && pageApp.Contains("LabRivalLines(box, rivals, v.Studios);") && pageKit.Contains("RivalLabRows(card, place, v.Studios);")
              && rivalsApp.Contains("_director.ResearchStudiosFor(m.Place)") && rivalsKit.Contains("_d.ResearchStudiosFor(place)"),
            "research game page: both interfaces say what the lab does with its work and what the rival studios add, on the lab's page and on the firm's rivals page");
        string page = ResearchSrc(@"Tech\TechDirector.ResearchPage.cs");
        Check(page.Contains("NoEngine = !ResearchEngineReady(file.Place)") && page.Contains("FirstDay = _research != null ? _research.FirstDay : 0") && page.Contains("ResearchCatalogue.MakesTree(firm.File.Kind, (int)ResearchTree.Game)"),
            "research game page: the page reads from the game whether the engine is built and the day the labs began");
    }

    // ---------------------------------------------------------------- the year

    private static void ResearchYearChecks()
    {
        LabFirm lab = ResearchLab(0);
        lab.Share = 3;
        string before = ResearchStore.Write(new ResearchFile { Labs = { lab } });
        LabFirm copy = ResearchStore.Read(before, out _).LabAt("lab");
        ResearchYear year = ResearchRules.Year(copy, (int)FirmKind.Software, 160, 1300, 0, 40, 300, 1000, true);
        LabFirm again = ResearchStore.Read(before, out _).LabAt("lab");
        ResearchYear twice = ResearchRules.Year(again, (int)FirmKind.Software, 160, 1300, 0, 40, 300, 1000, true);
        long perDay = ResearchRules.PerDayMilli(lab, (int)FirmKind.Software, 160, 1300, 300, 0);
        Check(year.Projects > 3 && year.Spent > 0 && year.Earned >= year.Spent - 1 && year.Earned <= perDay * ResearchRules.YearDays / 1000 + 1 && year.Cents > 0 && twice.Projects == year.Projects && twice.Spent == year.Spent && twice.Cents == year.Cents
              && ResearchStore.Write(new ResearchFile { Labs = { lab } }) == before && ResearchDifferences(new ResearchFile { Labs = { copy } }, new ResearchFile { Labs = { again } }) == 0,
            "research year: a year of a lab with a share and staff buys several technologies, spends no more than it earns, comes out the same twice, and leaves the lab it was copied from as it was (" + year.Projects + " projects, " + year.Spent + " of " + year.Earned + " points)");
        var nothing = new LabFirm { Place = "n", Since = 1 };
        ResearchYear idle = ResearchRules.Year(nothing, (int)FirmKind.Software, 0, 0, 0, 5, 300, 1000, true);
        Check(idle.Projects == 0 && idle.Earned == 0 && idle.Spent == 0 && idle.Cents == 0 && ResearchRules.Year(null, 0, 0, 0, 0, 0, 0, 1000, true).Projects == 0,
            "research year: a lab with no engineers, no staff and no points buys nothing in a year, and no lab is no year");
        // the tree it takes is the firm's: a studio without its engine never takes the engine upgrade, one with it does in time, and neither takes another firm's tree
        LabFirm studioLab = ResearchLab(0);
        studioLab.Share = 4;
        ResearchYear noEngine = ResearchRules.Year(studioLab, (int)FirmKind.Games, 4000, 0, 0, 40, 300, 1000, false);
        LabFirm withEngine = ResearchLab(0);
        withEngine.Share = 4;
        ResearchYear engine = ResearchRules.Year(withEngine, (int)FirmKind.Games, 4000, 0, 0, 40, 300, 1000, true);
        bool onlyGame = true;
        foreach (OwnedNode n in withEngine.Nodes.Concat(studioLab.Nodes))
        {
            onlyGame &= ResearchCatalogue.TreeOfNode(n.Id) == (int)ResearchTree.Game;
        }
        Check(noEngine.Projects > 0 && engine.Projects > 0 && studioLab.LevelOf(504) == 0 && withEngine.LevelOf(504) > 0 && onlyGame && ResearchRules.EffectOf(withEngine, (int)ResearchTree.Game).Any,
            "research year: a studio's year takes only the Game tree, never the engine upgrade before the engine is built, and ends with technologies the games carry (" + noEngine.Projects + " and " + engine.Projects + " projects)");
        string director = ResearchSrc(@"Tech\TechDirector.ResearchYear.cs"), mod = ResearchSrc(@"Core\RealLifeOverhaulMod.cs");
        Check(director.Contains("ResearchStore.Read(ResearchStore.Write(one), out _).LabAt(place);") && director.Contains("ResearchRules.Year(lab,") && director.Contains("new RivalProduct { Id = r.Id") && !director.Contains("_research.LabAt(place).")
              && !Regex.IsMatch(director, @"\.Bank\s*[-+]?=") && !director.Contains("Pay(") && Regex.Matches(director, @"catch \(Exception e\)").Count == 1
              && mod.Contains(".AddButton(\"reallife_research_test_year\"") && ResearchSrc(@"Tech\Research\ResearchGuide.cs").Contains("\"reallife_research_test_year\""),
            "research year: the test works on copies of the lab and of each rival, takes no money, is guarded and is a button in Options, Tests");
        string rules = ResearchSrc(@"Tech\Research\ResearchRules.Year.cs");
        Check(!Regex.IsMatch(rules + director, @"\b(Update|LateUpdate|FixedUpdate|StartCoroutine|InvokeRepeating)\b") && director.Contains("COST:") && rules.Contains("YearDays = 365"),
            "research year: nothing of it runs in a frame and its class says what it costs");
    }

    // ---------------------------------------------------------------- the save: the told marks and the games' fields together

    private static void ResearchFinishSaveChecks()
    {
        var file = new ResearchFile { LastDay = 500, Started = true, FirstDay = 60 };
        var a = new LabFirm { Place = "Mill Lane~3", Bank = 900, Publish = ResearchRules.Patent, LastRp = 321, Fresh = 4, Told = 3, DueTold = 120, DriftTold = 140, Since = 5, Heritage = true };
        var b = new LabFirm { Place = "Mill Lane~4", Publish = ResearchRules.Publish, Fresh = 1 };
        file.Labs.Add(a);
        file.Labs.Add(b);
        ResearchFile back = ResearchStore.Read(ResearchStore.Write(file), out _);
        LabFirm x = back.LabAt("Mill Lane~3"), y = back.LabAt("Mill Lane~4");
        Check(back.FirstDay == 60 && x.Publish == ResearchRules.Patent && x.LastRp == 321 && x.Fresh == 4 && x.Told == 3 && x.DueTold == 120 && x.DriftTold == 140 && y.Publish == ResearchRules.Publish && y.Fresh == 1 && y.Told == 0 && y.DueTold == 0,
            "research save: what a lab does with its work and the notices it has told are both saved, side by side, and read back (" + ResearchStore.Write(file).Length + " characters)");
        string line = ResearchStore.Write(file);
        Check(line.Contains("|2|321|4"), "research save: the lab's answer, its last project's points and its new work are the fields the next checks reach");
        ResearchFile noMarks = ResearchStore.Read(line.Substring(0, line.IndexOf("~k:", StringComparison.Ordinal)), out _);
        Check(noMarks.LabAt("Mill Lane~3").Publish == ResearchRules.Patent && noMarks.LabAt("Mill Lane~3").Told == 0 && noMarks.LabAt("Mill Lane~3").LastRp == 321,
            "research save: a line with the games' fields and no told marks reads both as they were saved or as they start");
        ResearchFile weird = ResearchStore.Read(line.Replace("|2|321|4", "|77|-5|-9"), out _);
        LabFirm w = weird.LabAt("Mill Lane~3");
        Check(w == null || (w.Publish >= 0 && w.Publish < ResearchRules.PublishChoices && w.LastRp >= 0 && w.Fresh >= 0), "research save: an answer past the last, or a negative points count, is kept inside its limits when read");
    }

    private static void ResearchFinishSourceChecks()
    {
        string guide = ResearchSrc(@"Tech\Research\ResearchGuide.cs");
        Dictionary<string, string> en = LocaleFile("en");
        string text = en["reallife_guide_tech_research"];
        var facts = new HashSet<string>(Regex.Matches(guide, @"\.Fact\(""(\w+)""").Cast<Match>().Select(m => m.Groups[1].Value));
        var used = Regex.Matches(text, @"\{(\w+)\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        Check(used.Count > 30 && used.All(facts.Contains) && facts.All(used.Contains), "research guide: every figure of the Guide page is a fact the catalogue fills in, and every fact is used (" + used.Count + ")");
        string[] must = { "five trees", "Game tree", "greenlight", "<b>Publish it</b>", "<b>Patent it</b>", "<b>Keep it in house</b>", "rival game studios", "Rivals learn from your lead", "A manager keeps the work in house" };
        Check(must.All(text.Contains) && !text.Contains("four trees") && text.Contains("<b>Research review</b>"), "research guide: the page tells the Game tree, the third question, what rivals learn and the rival studios");
        string docs = System.IO.File.ReadAllText(System.IO.Path.Combine(RepoRoot(), "docs", "features", "tech-research.md"));
        string studioDocs = System.IO.File.ReadAllText(System.IO.Path.Combine(RepoRoot(), "docs", "features", "game-studio.md"));
        Check(docs.Contains("Game tree") && docs.Contains("Publish") && docs.Contains("Patent") && !docs.Contains("come with the next part") && !studioDocs.Contains("has no lab yet") && studioDocs.Contains("tech-research.md")
              && docs.Contains("ResearchRules.Games.cs") && docs.Contains("ResearchRules.Year.cs") && docs.Contains("a year of the labs"),
            "research docs: the feature's page tells the Game tree, the third question, the rivals learning and the year test, and the studio's page no longer says it has no lab");
    }
}
