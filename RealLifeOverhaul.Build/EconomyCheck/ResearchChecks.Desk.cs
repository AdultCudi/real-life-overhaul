using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Ui;

// The labs in the player's hands (the design's 4.12 checks 10, 11 and 12): the review at the owner's desk, what a manager chooses, what a lab tells when nobody has looked, the lab page's
// lines and buttons written from one set of views for both interfaces, the pages' words, the Guide's figures, the tests and the wiring. Run as part of "--research".
internal static partial class Program
{
    // The figures and words of the lab's views over the English file, noting each key it asked for that the file does not have.
    private sealed class ResearchFmt : IStudioFormat
    {
        private readonly Dictionary<string, string> _en = LocaleFile("en");
        public readonly HashSet<string> Asked = new HashSet<string>(StringComparer.Ordinal);
        public readonly List<string> Missing = new List<string>();

        public string Money(long cents) => "$" + (cents / 100).ToString("N0", CultureInfo.InvariantCulture);

        public string Whole(long n) => n.ToString("N0", CultureInfo.InvariantCulture);

        public string Mille(int thousandths) => (thousandths / 10f).ToString("0", CultureInfo.InvariantCulture) + "%";

        public string Day(int day) => "Day " + day.ToString(CultureInfo.InvariantCulture);

        public string Text(string key)
        {
            Asked.Add(key);
            if (_en.TryGetValue(key, out string said))
            {
                return said;
            }
            Missing.Add(key);
            return key;
        }

        public string Say(ViewLine l)
        {
            if (l == null)
            {
                return null;
            }
            string text = Text(l.Key);
            for (int i = 0; l.Pairs != null && i + 1 < l.Pairs.Length; i += 2)
            {
                text = text.Replace("{" + l.Pairs[i] + "}", l.Pairs[i + 1]);
            }
            return text;
        }
    }

    private static LabFacts ResearchFacts(int day = 300, long cash = long.MaxValue / 8, int engineering = 100, int trees = (1 << (int)ResearchTree.Service) | (1 << (int)ResearchTree.App))
    {
        return new LabFacts { Firm = "Atlas Edge Software", Kind = (int)FirmKind.Software, People = 18, Day = day, PriceLevel = 1000, Engineering = engineering, CrewMilli = 1300, Cash = cash, Trees = trees };
    }

    private static void ResearchDeskChecks()
    {
        ResearchSessionChecks();
        ResearchSoundChecks();
        ResearchReminderChecks();
        ResearchPageChecks();
        ResearchPageStateChecks();
        ResearchRivalPageChecks();
        ResearchWordsChecks();
        ResearchWiringChecks();
    }

    // ---------------------------------------------------------------- 10. the review at the desk

    private static void ResearchSessionChecks()
    {
        string links = ResearchSrc(@"Wiring\Wiring.ResearchLinks.cs");
        Dictionary<string, string> en = LocaleFile("en");
        // the def, read back from the wiring's own text: its id, its steps and the choices of each, the minutes each adds
        var steps = new List<SessionStep>();
        foreach (Match m in Regex.Matches(links, @"new SessionStep \{ TitleKey = D \+ ""(\w+)"", Choices = new\[\] \{ ([^}]*) \} \}"))
        {
            var choices = new List<SessionChoice>();
            foreach (Match c in Regex.Matches(m.Groups[2].Value, @"C\(""(\w+)"", (\d+)\)"))
            {
                choices.Add(new SessionChoice { NameKey = "reallife_research_desk_" + c.Groups[1].Value, TradeKey = "reallife_research_desk_" + c.Groups[1].Value + "_trade", Minutes = int.Parse(c.Groups[2].Value) });
            }
            steps.Add(new SessionStep { TitleKey = "reallife_research_desk_" + m.Groups[1].Value, Choices = choices.ToArray() });
        }
        string id = Regex.Match(links, @"public const string Id = ""(\w+)""").Groups[1].Value;
        var def = new SessionDef { Id = id, TitleKey = "reallife_research_desk_title", AboutKey = "reallife_research_desk_about", Types = new[] { "x" }, Steps = steps.ToArray(), Apply = (a, c) => default(SessionOutcome) };
        Check(id == "tech_research" && steps.Count == 3 && steps.All(s => s.Choices.Length == 3) && SessionRules.Whole(def),
            "research desk: the review is one session of three questions of three choices each, whole for the desk's registry (" + steps.Count + " steps)");
        var missing = new List<string> { };
        foreach (string key in new[] { def.TitleKey, def.AboutKey, "reallife_research_desk_why_none", "reallife_research_desk_why_off", "reallife_research_desk_done", "reallife_research_desk_done_steady",
            "reallife_research_desk_done_crash", "reallife_research_desk_done_careful", "reallife_research_desk_subject_running", "reallife_research_desk_subject_bank" })
        {
            if (!en.ContainsKey(key))
            {
                missing.Add(key);
            }
        }
        foreach (SessionStep s in steps)
        {
            missing.AddRange(new[] { s.TitleKey }.Concat(s.Choices.SelectMany(c => new[] { c.NameKey, c.TradeKey })).Where(k => !en.ContainsKey(k)));
        }
        Check(missing.Count == 0, "research desk: every text of the session is in en.json (" + (missing.Count == 0 ? "all" : string.Join(", ", missing)) + ")");
        Check(links.Contains("EveryDays = ResearchCatalogue.ReviewDays") && links.Contains("Delegable = true") && links.Contains("OwnDesk = true") && links.Contains("DesksLeast = 1")
              && links.Contains("ResearchCatalogue.Stands((int)ResearchTree.Game)"), "research desk: due every fortnight, at the owner's own desk, a manager may hold it, and a game studio joins once its tree stands");
        // what each choice says it does is what the rules do
        string push = en["reallife_research_desk_push_build_trade"], steady = en["reallife_research_desk_hard_steady_trade"], crash = en["reallife_research_desk_hard_crash_trade"],
            careful = en["reallife_research_desk_hard_careful_trade"];
        string cut = (ResearchCatalogue.SteerCut / 10).ToString(CultureInfo.InvariantCulture) + " per cent", more = ((ResearchCatalogue.HardPoints[ResearchCatalogue.HardCrash] - 1000) / 10).ToString(CultureInfo.InvariantCulture) + " per cent more",
            less = ((1000 - ResearchCatalogue.HardPoints[ResearchCatalogue.HardCareful]) / 10).ToString(CultureInfo.InvariantCulture) + " per cent fewer";
        Check(push.Contains(cut) && en["reallife_research_desk_push_run_trade"].Contains(cut) && en["reallife_research_desk_push_grow_trade"].Contains(cut)
              && crash.Contains(more) && crash.Contains((ResearchCatalogue.HardDebt[ResearchCatalogue.HardCrash] / 10).ToString(CultureInfo.InvariantCulture) + " per cent")
              && careful.Contains(less) && careful.Contains((-ResearchCatalogue.HardDebt[ResearchCatalogue.HardCareful] / 10).ToString(CultureInfo.InvariantCulture) + " per cent") && steady.Length > 0,
            "research desk: what each choice says it trades is the catalogue's figure (" + cut + ", " + more + ", " + less + ")");
        // the push of each branch cuts its own branch's days only, a crash and being careful leave their debt, a manager's review is worth its strength
        var firm = new Firm { Place = "p", Debt = 300 };
        LabFirm lab = ResearchLab(1000000);
        int debt = ResearchRules.Review(lab, firm, (int)ResearchBranch.Grow, ResearchCatalogue.HardCrash, 50);
        ResearchQuote grow = ResearchRules.Quote(lab, 109, 1, 0, 52, 1, long.MaxValue / 8, 1000), build = ResearchRules.Quote(lab, 101, 1, 0, 52, 1, long.MaxValue / 8, 1000);
        Check(debt == ResearchCatalogue.HardDebt[ResearchCatalogue.HardCrash] && firm.Debt == 360 && grow.Days < build.Days && lab.Steer == (int)ResearchBranch.Grow, "research desk: the answers reach the lab as the trade-offs say (a push, a crash's debt)");
        ResearchRules.Review(lab, firm, 0, ResearchCatalogue.HardCareful, 80, 250);
        Check(firm.Debt == 320 && lab.Until == 80 + ResearchCatalogue.ReviewDays * 250 / 1000, "research desk: being careful pays the debt down, and a weak manager's review lasts a quarter of the fortnight");
        string desk = ResearchSrc(@"Tech\TechDirector.ResearchDesk.cs");
        Check(desk.Contains("why_none") && desk.Contains("why_off") && Regex.IsMatch(desk, @"internal string ResearchBlocked\(string place\)\s*\{\s*if \(!_researchOn\)"),
            "research desk: a review at a firm with no lab, or with the option off, says why instead of being held");
    }

    private static void ResearchSoundChecks()
    {
        bool never = true;
        for (int debt = 0; debt <= 1000; debt += 25)
        {
            int hard = ResearchRules.SoundHard(debt);
            never &= hard != ResearchCatalogue.HardCrash && (debt > ResearchCatalogue.DebtCareful ? hard == ResearchCatalogue.HardCareful : hard == ResearchCatalogue.HardSteady);
        }
        Check(never && ResearchRules.SoundHard(400) == ResearchCatalogue.HardSteady && ResearchRules.SoundHard(401) == ResearchCatalogue.HardCareful,
            "research manager: a manager's push is steady, careful with the debt over four tenths, and never a crash");
        int services = 1 << (int)ResearchTree.Service, apps = 1 << (int)ResearchTree.App;
        LabFirm none = ResearchLab(0);
        Check(ResearchRules.SoundBranch(null, services) == 0 && ResearchRules.SoundBranch(none, services) == (int)ResearchBranch.Build, "research manager: with nothing under way and nothing learnt, Build first");
        LabFirm grown = ResearchLab(0, 101, 3, 102, 3, 103, 3, 104, 2, 105, 3, 106, 3, 107, 3, 108, 2);   // Build and Run done: Grow has the most left
        Check(ResearchRules.SoundBranch(grown, services) == (int)ResearchBranch.Grow, "research manager: with nothing under way, the branch with the most still to learn");
        grown.Projects.Add(new ResearchProject { Id = 106, From = 1, To = 2, Start = 90, Done = 120 });
        grown.Projects.Add(new ResearchProject { Id = 101, From = 0, To = 1, Start = 80, Done = 100 });
        Check(ResearchRules.SoundBranch(grown, services) == (int)ResearchBranch.Build, "research manager: the oldest project under way names the branch");
        LabFirm gen = ResearchLab(0);
        gen.Projects.Add(new ResearchProject { Id = ResearchCatalogue.GenerationId((int)ResearchTree.Service), From = 0, To = 1, Start = 10, Done = 40 });
        Check(ResearchRules.SoundBranch(gen, services) == (int)ResearchBranch.Build, "research manager: a generation counts as Build");
        // a tree the firm makes no product of is not counted: with the Service tree done, the App tree decides
        LabFirm serviceDone = ResearchTreeDone((int)ResearchTree.Service);
        serviceDone.SetLevel(201, 3);
        serviceDone.SetLevel(202, 3);
        serviceDone.SetLevel(203, 3);
        serviceDone.SetLevel(204, 2);
        Check(ResearchRules.SoundBranch(serviceDone, services | apps) != (int)ResearchBranch.Build && ResearchRules.SoundBranch(serviceDone, services) == (int)ResearchBranch.Build,
            "research manager: only the trees the firm makes products of count when the lab looks for what is left to learn");
    }

    // ---------------------------------------------------------------- what a lab tells when nobody has looked

    private static void ResearchReminderChecks()
    {
        var lab = new LabFirm { Place = "a", Since = 100, Bank = 700, Heritage = true };
        Check(ResearchRules.Remind(lab, 101, 150, false) == ResearchRules.NoteNone && (lab.Told & ResearchCatalogue.ToldAfford) == 0, "research notices: the first technology within reach is not told while another firm's was told today");
        Check(ResearchRules.Remind(lab, 101, 800, true) == ResearchRules.NoteNone, "research notices: nothing is told while the bank cannot pay for the cheapest first technology");
        Check(ResearchRules.Remind(lab, 101, 150, true) == ResearchRules.NoteAfford && ResearchRules.Remind(lab, 102, 150, true) == ResearchRules.NoteNone && (lab.Told & ResearchCatalogue.ToldAfford) != 0,
            "research notices: a bank that can pay for a first technology is told once");
        var taken = new LabFirm { Place = "b", Since = 100, Bank = 9000 };
        taken.SetLevel(101, 1);
        Check(ResearchRules.Remind(taken, 101, 150, true) == ResearchRules.NoteNone && !ResearchRules.Engaged(new LabFirm()) && ResearchRules.Engaged(taken) && ResearchRules.Remind(null, 5, 1, true) == ResearchRules.NoteNone,
            "research notices: a lab that already owns something is not told it can afford a first technology");
        // a lab nobody took up is never nagged for a review, a lab taken up is told once a review is due and once more when it drifts
        var idle = new LabFirm { Place = "c", Since = 10, Told = ResearchCatalogue.ToldAfford };
        bool quiet = true;
        for (int day = 10; day < 200; day++)
        {
            quiet &= ResearchRules.Remind(idle, day, 150, true) == ResearchRules.NoteNone;
        }
        var busy = new LabFirm { Place = "d", Since = 10, Share = 1, Told = ResearchCatalogue.ToldAfford };
        var told = new List<string>();
        for (int day = 10; day < 80; day++)
        {
            int note = ResearchRules.Remind(busy, day, 150, true);
            if (note != ResearchRules.NoteNone)
            {
                told.Add(note + "@" + day);
            }
        }
        Check(quiet && string.Join(",", told) == "2@24,3@38", "research notices: a lab nobody took up is never nagged, and one that was is told a review is due on the fourteenth day and that it has drifted on the twenty-eighth (" + string.Join(",", told) + ")");
        busy.Told = ResearchCatalogue.ToldAfford;
        ResearchRules.Review(busy, new Firm(), 0, 0, 80);
        told.Clear();
        for (int day = 80; day < 140; day++)
        {
            int note = ResearchRules.Remind(busy, day, 150, true);
            if (note != ResearchRules.NoteNone)
            {
                told.Add(note + "@" + day);
            }
        }
        Check(string.Join(",", told) == "2@94,3@108", "research notices: a new review starts the count again, so the next one is told in its turn (" + string.Join(",", told) + ")");
        // forty labs opened the same day are all due the same day: the director tells one a day (mayNag), the rest stay untold and are told on the days after, each once
        var forty = new List<LabFirm>();
        for (int i = 0; i < 40; i++)
        {
            forty.Add(new LabFirm { Place = "f" + i, Since = 10, Share = 1, Told = ResearchCatalogue.ToldAfford });
        }
        var perDay = new List<int>();
        for (int day = 24; day < 28; day++)   // days 24 to 27: due, and not yet drifting (that is the twenty-eighth day)
        {
            bool mayNag = true;
            int heard = 0;
            for (int i = 0; i < forty.Count; i++)
            {
                if (ResearchRules.Remind(forty[i], day, 150, true, mayNag) == ResearchRules.NoteDue)
                {
                    mayNag = false;
                    heard++;
                }
            }
            perDay.Add(heard);
        }
        int untold = 0;
        for (int i = 0; i < forty.Count; i++)
        {
            untold += forty[i].DueTold == 0 ? 1 : 0;
        }
        Check(string.Join(",", perDay) == "1,1,1,1" && untold == 36
            && ResearchRules.Remind(new LabFirm { Place = "g", Since = 10, Share = 1, Told = ResearchCatalogue.ToldAfford }, 24, 150, true, false) == ResearchRules.NoteNone,
            "research notices: forty labs due on one day are told one a day, the rest kept for the days after (" + string.Join(",", perDay) + ", " + untold + " still untold)");
        // the told marks are saved: a line written and read back, and an older line with no marks
        var file = new ResearchFile { LastDay = 10 };
        LabFirm a = new LabFirm { Place = "a~1", Told = 1, DueTold = 120, DriftTold = 130 }, b = new LabFirm { Place = "b" };
        file.Labs.Add(a);
        file.Labs.Add(b);
        string line = ResearchStore.Write(file);
        ResearchFile back = ResearchStore.Read(line, out _);
        Check(back.LabAt("a~1").Told == 1 && back.LabAt("a~1").DueTold == 120 && back.LabAt("a~1").DriftTold == 130 && back.LabAt("b").Told == 0, "research notices: what a lab has told is saved and read back");
        int cut = line.IndexOf("~k:", StringComparison.Ordinal);
        string older = cut > 0 ? line.Substring(0, cut) : line;
        ResearchFile old = ResearchStore.Read(older, out _);
        Check(cut > 0 && old.Labs.Count == 2 && old.LabAt("a~1").Told == 0 && old.LabAt("a~1").DueTold == 0, "research notices: a save from before the marks reads with every notice still to tell");
        var plain = new ResearchFile();
        plain.Labs.Add(new LabFirm { Place = "q", Bank = 7 });
        ResearchFile plainBack = ResearchStore.Read(ResearchStore.Write(plain), out _);
        Check(plainBack.Labs.Count == 1 && plainBack.Labs[0].Told == 0 && plainBack.Labs[0].DueTold == 0 && plainBack.Labs[0].DriftTold == 0 && plainBack.Labs[0].Bank == 7,
            "research notices: a lab that has told nothing is saved with nothing told");
        // the pooled lab's yesterday is saved: after a load every lab still has what it earned, and a line from before has none
        var pooled = new ResearchFile { LastDay = 40, LabDay = 40 };
        pooled.Labs.Add(new LabFirm { Place = "p1", LabOwn = 12500, LabOwnBefore = 11000 });
        pooled.Labs.Add(new LabFirm { Place = "p2", LabOwn = 7000 });
        pooled.Labs.Add(new LabFirm { Place = "p3" });
        string pooledLine = ResearchStore.Write(pooled);
        ResearchFile pooledBack = ResearchStore.Read(pooledLine, out _);
        ResearchFile pooledOld = ResearchStore.Read(ResearchStore.Write(new ResearchFile { Labs = { new LabFirm { Place = "p1" } } }), out _);
        Check(pooledBack.LabDay == 40 && pooledBack.LabAt("p1").LabOwn == 12500 && pooledBack.LabAt("p1").LabOwnBefore == 11000 && pooledBack.LabAt("p2").LabOwn == 7000 && pooledBack.LabAt("p3").LabOwn == 0
              && pooledOld.LabDay == 0 && pooledOld.LabAt("p1").LabOwn == 0,
            "research ties: what each lab earned of its own on the last day and the day before is saved and read back, so the pooled lab has yesterday's figures after a load");
        string pooledDirector = ResearchSrc(@"Tech\TechDirector.Research.cs"), pooledTies = ResearchSrc(@"Tech\TechDirector.ResearchTies.cs");
        Check(pooledDirector.Contains("SeedLabBase();") && pooledDirector.Contains("KeepLabBase();") && pooledTies.Contains("_labBaseNow[lab.Place] = lab.LabOwn;") && pooledTies.Contains("lab.LabOwn = _labBaseNow.TryGetValue("),
            "research ties: the labs' own incomes are put into the file when it is written and taken from it when the part starts");
    }

    // ---------------------------------------------------------------- 11. the lab page's lines and buttons

    private static void ResearchPageChecks()
    {
        var fmt = new ResearchFmt();
        Check(ResearchViews.Lab(null, ResearchFacts(), 1, 0, 0, 0, fmt) == null, "research page: a firm with no lab has no page");
        LabFirm lab = ResearchLab(640, 101, 2, 105, 1, 109, 3);
        lab.Share = 2;
        lab.Reviewed = 290;
        lab.Until = 304;
        lab.Projects.Add(new ResearchProject { Id = 102, From = 0, To = 1, Start = 295, Done = 309, Rp = 350, Cents = 525000 });
        ResearchLabView v = ResearchViews.Lab(lab, ResearchFacts(), (int)ResearchTree.Licence, 103, 3, 1, fmt);
        Check(v.Tree == (int)ResearchTree.Service && v.Trees.Count == 2 && v.Trees[0] == 1 && v.Trees[1] == 2 && v.Rows.Count == 12 && v.Bank == 640 && v.Share == 2 && v.Reviewed,
            "research page: a tree the firm makes nothing of falls back to its first, and the firm's trees are those of its products (" + v.Trees.Count + ")");
        Check(v.Benches == ResearchRules.Slots(18) && v.Busy == 1 && v.Running.Count == 1 && v.RunningFill[0] == 100 * (300 - 295) / (309 - 295) && v.PerDayMilli == ResearchRules.PerDayMilli(lab, (int)FirmKind.Software, 100, 1300, 300, 0),
            "research page: the benches, the project's progress and the day's points are the rules' own (" + v.PerDayMilli + ")");
        var states = v.Rows.ToDictionary(r => r.Node.Id, r => r.State);
        Check(states[101] == ResearchState.Partly && states[105] == ResearchState.Partly && states[109] == ResearchState.Owned && states[102] == ResearchState.Working && states[103] == ResearchState.Available
              && states[104] == ResearchState.Locked && states[106] == ResearchState.Available && states[108] == ResearchState.Locked && states[112] == ResearchState.Locked,
            "research page: each technology is owned, open to more, in progress, available or locked as the lab stands");
        ResearchRow locked = v.Rows.First(r => r.Node.Id == 104);
        Check(locked.NeedNode == 102 && locked.NeedLevel == 2 && fmt.Say(ResearchViews.StateLine(locked, fmt)).Contains("Recommendation algorithm") && fmt.Say(ResearchViews.StateLine(locked, fmt)).Contains("level 2"),
            "research page: a locked technology names the first thing it waits on");
        Check(fmt.Say(ResearchViews.StateLine(v.Rows.First(r => r.Node.Id == 102), fmt)).Contains("Day 309") && fmt.Say(ResearchViews.LevelLine(v.Rows.First(r => r.Node.Id == 101))) == "Level 2 of 3"
              && fmt.Say(ResearchViews.StateLine(v.Rows.First(r => r.Node.Id == 109), fmt)) == "Owned", "research page: the words of a row say the level, the day a project ends and what is owned");
        Check(v.Next == null && v.Card != null && v.Card.Id == 103, "research page: the generation row waits for a finished tree");
        // a technology picked at another firm (of a tree this firm makes nothing of) is no pick here: no card with a price and a dead Accept
        int licenceNode = ResearchCatalogue.Nodes[ResearchCatalogue.TreeFirst[(int)ResearchTree.Licence - 1]].Id;
        Check(ResearchViews.Lab(lab, ResearchFacts(), 1, licenceNode, 1, 0, fmt).Card == null && ResearchViews.Lab(lab, ResearchFacts(), 1, 0, 0, 0, fmt).Card == null,
            "research page: a technology picked at another firm, of a tree this firm does not make, shows no card");
        LabFirm done = ResearchTreeDone((int)ResearchTree.Service, 100000);
        done.Gen[0] = 2;
        ResearchLabView g = ResearchViews.Lab(done, ResearchFacts(), 1, ResearchCatalogue.GenerationId(1), 0, 0, fmt);
        Check(g.Next != null && g.Next.Level == 2 && g.NextGeneration == 3 && g.Card != null && g.Card.Node == null && g.Card.Quote.To == 3 && g.Card.Quote.Rp == ResearchCatalogue.GenerationRp(1, 3) && g.Card.Effects.Count == 2
              && fmt.Say(new ViewLine { Key = g.Card.NameKey, Pairs = g.Card.NamePairs }) == "Service generation 3",
            "research page: a finished tree shows its next generation, with its price and what it gives");
        // the card: levels, prerequisites, price
        ResearchCard card = ResearchViews.Lab(lab, ResearchFacts(), 1, 106, 2, 0, fmt).Card;
        ResearchQuote q = ResearchRules.Quote(lab, 106, 2, 0, 300, 18, long.MaxValue / 8, 1000);
        Check(card.From == 0 && card.To == 2 && card.Top == 3 && card.Needs.Count == 1 && card.Needs[0].Node == 105 && card.Needs[0].Met && card.Effects.Count >= 3 && card.Quote.Rp == q.Rp && card.Quote.Cents == q.Cents && card.Quote.Days == q.Days
              && card.Cost.Pairs[1] == "$" + (q.Cents / 100).ToString("N0", CultureInfo.InvariantCulture) && card.Cost.Pairs[3] == fmt.Whole(q.Rp) && card.Cost.Pairs[5] == fmt.Whole(q.Days) && card.Refusal == null,
            "research page: the picked technology's card says its price, points and days as the quote does, with a tick for each need");
        ResearchCard clamp = ResearchViews.Lab(lab, ResearchFacts(), 1, 101, 9, 0, fmt).Card, floor = ResearchViews.Lab(lab, ResearchFacts(), 1, 101, 0, 0, fmt).Card;
        Check(clamp.To == 3 && clamp.From == 2 && floor.To == 3 && ResearchViews.Lab(lab, ResearchFacts(), 1, 109, 1, 0, fmt).Card.Refusal != null, "research page: the level asked for is kept between the next level and the top, and a technology at its top is refused");
        ResearchCard fast = ResearchViews.Lab(lab, ResearchFacts(), 1, 106, 2, ResearchCatalogue.PaceFast, fmt).Card, rush = ResearchViews.Lab(lab, ResearchFacts(), 1, 106, 2, ResearchCatalogue.PaceRush, fmt).Card;
        Check(fast.Quote.Days < card.Quote.Days && rush.Quote.Days < fast.Quote.Days && fast.Quote.Rp > card.Quote.Rp && rush.Quote.Rp > fast.Quote.Rp && fast.Quote.Cents == card.Quote.Cents && rush.Quote.Cents == card.Quote.Cents,
            "research page: the pace trades points for days and never changes the money");
        string trade0 = fmt.Say(ResearchViews.PaceTrade(0, fmt)), trade1 = fmt.Say(ResearchViews.PaceTrade(1, fmt)), trade2 = fmt.Say(ResearchViews.PaceTrade(2, fmt));
        Check(trade1 == "40% fewer days for 50% more points." && trade2 == "65% fewer days, never under 3, for 150% more points." && trade0.Length > 0 && fmt.Say(new ViewLine { Key = ResearchViews.PaceKey(2) }) == "Rush",
            "research page: the pace says what it trades in the catalogue's figures (" + trade1 + ")");
        // each reason a project cannot be started is its own line with its own words, and no other
        var why = new Dictionary<ResearchWhy, string>();
        void Refuse(string label, ResearchWhy expect, LabFirm l, int node, int to, long cash, int people)
        {
            ResearchQuote x = ResearchRules.Quote(l, node, to, 0, 300, people, cash, 1000);
            ViewLine line = x.Ok ? null : ResearchViews.Refusal(x, 1000, fmt);
            why[x.Why] = line != null ? fmt.Say(line) : string.Empty;
            Check(x.Why == expect && (expect == ResearchWhy.None || (line != null && !fmt.Say(line).Contains("{"))), "research page: " + label + " (" + x.Why + ")");
        }
        LabFirm rich = ResearchLab(100000);
        Refuse("a technology with an unmet need is locked and says which", ResearchWhy.Locked, rich, 102, 1, long.MaxValue / 8, 18);
        Refuse("a technology at its top is refused", ResearchWhy.Top, ResearchLab(100000, 101, 3), 101, 3, long.MaxValue / 8, 18);
        LabFirm poor = ResearchLab(10);
        Refuse("a bank short of points says how many", ResearchWhy.NoPoints, poor, 101, 1, long.MaxValue / 8, 18);
        Refuse("a wallet short of the money says how much", ResearchWhy.NoCash, rich, 101, 1, 100, 18);
        LabFirm busy = ResearchLab(100000);
        busy.Projects.Add(new ResearchProject { Id = 101, From = 0, To = 1, Start = 290, Done = 310 });
        Refuse("a technology already under way is refused", ResearchWhy.Busy, busy, 101, 2, long.MaxValue / 8, 18);
        busy.Projects.Add(new ResearchProject { Id = 105, From = 0, To = 1, Start = 291, Done = 305 });
        Refuse("every bench in use says the day one is free", ResearchWhy.NoBench, busy, 109, 1, long.MaxValue / 8, 1);
        Refuse("a firm of one has one bench, a firm of thirty two", ResearchWhy.None, busy, 109, 1, long.MaxValue / 8, 40);
        Refuse("a number no technology has is refused", ResearchWhy.Unknown, rich, 999, 1, long.MaxValue / 8, 18);
        Check(why[ResearchWhy.NoBench].Contains("Day 305") && why[ResearchWhy.NoPoints].Contains("You need 140 more") && why[ResearchWhy.Locked].Contains("Recommendation algorithm") == false && why[ResearchWhy.Locked].Contains("Service framework")
              && why[ResearchWhy.NoCash].Contains("$") && why.Values.Distinct().Count() == why.Count,
            "research page: each refusal names what is short: the day a bench is free, the points, the money, the technology that comes first");
        LabFirm generations = ResearchLab(100000, 101, 3);
        ResearchQuote early = ResearchRules.Quote(generations, ResearchCatalogue.GenerationId(1), 0, 0, 300, 18, long.MaxValue / 8, 1000);
        Check(early.Why == ResearchWhy.Locked && fmt.Say(ResearchViews.Refusal(early, 1000, fmt)).Contains("top level"), "research page: a generation before the tree is done says the tree is not");
        var shortCash = ResearchRules.Quote(rich, 101, 1, 0, 300, 18, 100, 2000);
        Check(shortCash.Why == ResearchWhy.NoCash && fmt.Say(ResearchViews.Refusal(shortCash, 2000, fmt)).Contains("$" + ((shortCash.Short * 1000 / 2000) / 100).ToString("N0", CultureInfo.InvariantCulture)),
            "research page: a short of money at higher prices is written at the start's prices the formatter scales back up");
    }

    private static void ResearchPageStateChecks()
    {
        var fmt = new ResearchFmt();
        // how the lab stands with its review, in each state
        var lab = new LabFirm { Place = "s", Since = 10, Bank = 5, Heritage = true };
        string never = fmt.Say(ResearchViews.Standing(lab, 20, fmt)), due = fmt.Say(ResearchViews.Standing(lab, 30, fmt)), adrift = fmt.Say(ResearchViews.Standing(lab, 41, fmt));
        string due24 = fmt.Say(ResearchViews.Standing(lab, 24, fmt)), never23 = fmt.Say(ResearchViews.Standing(lab, 23, fmt));
        ResearchRules.Review(lab, new Firm(), 0, 0, 100);
        string lift = fmt.Say(ResearchViews.Standing(lab, 105, fmt));
        ResearchRules.Review(lab, new Firm(), 0, 0, 200, 0);
        string reviewed = fmt.Say(ResearchViews.Standing(lab, 205, fmt));
        Check(never.StartsWith("Never reviewed") && never.Contains("Day 24") && due == "A review has been due since Day 24." && due24 == due && never23.StartsWith("Never reviewed") && adrift.StartsWith("No review for 31 days") && adrift.Contains("10% fewer")
              && lift.Contains("Reviewed 5 days ago") && lift.Contains("15%") && lift.Contains("Day 114") && reviewed.StartsWith("Reviewed 5 days ago. The next is due Day 214"),
            "research page: how the lab stands with its review is told in every state (" + never + " | " + due + " | " + adrift + " | " + lift + " | " + reviewed + ")");
        // the income, line by line
        LabFirm idle = ResearchLab(0);
        ResearchLabView none = ResearchViews.Lab(idle, ResearchFacts(day: 5), 1, 0, 0, 0, fmt);
        idle.Share = 3;
        ResearchRules.Review(idle, new Firm(), 0, ResearchCatalogue.HardCrash, 5);
        ResearchLabView lines = ResearchViews.Lab(idle, ResearchFacts(day: 6, engineering: 160), 1, 0, 0, 0, fmt);
        List<string> said = lines.Income.Select(l => fmt.Say(l)).ToList();
        Check(none.Income.All(l => !l.Key.Contains("income_engineers")) && none.Slower.Key.EndsWith("share_hint_none") && lines.Slower.Key.EndsWith("share_hint") && fmt.Say(lines.Slower) == "Your products build 30% slower."
              && said.Any(s => s.StartsWith("Engineers on research: 48 points a day, 30%")) && said.Any(s => s.Contains("Scientists and data staff: 1.3 points")) && said.Any(s => s.Contains("A recent review: 15% more"))
              && said.Any(s => s.Contains("A crash push")) && said.Any(s => s.Contains("The review pushed Build")),
            "research page: the income lines say the engineers on research, the staff, the review and the push, and what the share costs the products (" + string.Join(" | ", said) + ")");
        Check(ResearchViews.Points(1300) == "1.3" && ResearchViews.Points(1234567) == "1,234.5" && ResearchViews.Points(0) == "0.0" && ResearchViews.Signed(150) == "+15.0%" && ResearchViews.Signed(-95) == "-9.5%",
            "research page: points are written to a tenth and changes with their sign, the same on every machine");
        Check(fmt.Missing.Count == 0, "research page: every text of the lines above is in en.json (" + string.Join(", ", fmt.Missing.Distinct()) + ")");
    }

    private static void ResearchRivalPageChecks()
    {
        var fmt = new ResearchFmt();
        var sector = new SectorFile();
        int market = (int)SectorMarket.BusinessSoftware;
        sector.Rivals.Add(new RivalProduct { Id = 1, Company = 0, Market = market, Lab = -400000 });
        RivalPlan plan = ResearchRules.PlanOf(ResearchRules.StyleOf(sector.Rivals[0]), ResearchRules.TreeOfMarket(market));
        sector.Rivals.Add(new RivalProduct { Id = 2, Company = 0, Market = market, Lab = plan.Total[2] * 1000 + (plan.Total[3] - plan.Total[2]) * 500 });
        sector.Rivals.Add(new RivalProduct { Id = 3, Company = 0, Market = market, Lab = plan.Total[plan.Count - 1] * 1000 + 5000 });
        sector.Rivals.Add(new RivalProduct { Id = 4, Company = 1, Market = (int)SectorMarket.Apps, Lab = 5000000 });
        List<ResearchRival> rows = ResearchViews.Rivals(sector, 1 << market, fmt);
        string waiting = fmt.Say(rows[0].Working), mid = fmt.Say(rows[1].Working), end = fmt.Say(rows[2].Working);
        Check(rows.Count == 3 && rows[0].Held == 0 && waiting == "Has not started yet" && fmt.Say(rows[0].Level) == "Level 0 of 18" && rows[1].Held == 3 && fmt.Say(rows[1].Level) == "Level 3 of 18"
              && mid.StartsWith("Working on ") && mid.EndsWith(", 50%") && rows[2].Held == 18 && end == "Has finished its plan" && fmt.Say(rows[2].Level) == "Level 18 of 18",
            "research rivals: a rival's lab says it has not started, how far along it is and what it works on, and that it has finished (" + waiting + " | " + mid + " | " + end + ")");
        Check(ResearchViews.Rivals(sector, 0, fmt).Count == 0 && ResearchViews.Rivals(null, 255, fmt).Count == 0 && ResearchViews.Rivals(sector, 1 << (int)SectorMarket.Apps, fmt).Count == 1
              && fmt.Say(new ViewLine { Key = "reallife_research_rival_row", Pairs = new[] { "maker", rows[1].Maker, "market", rows[1].Market, "level", "x", "working", "y" } }).StartsWith(rows[1].Maker),
            "research rivals: only the markets the firm sells in are shown, and none for a firm that sells nowhere");
        Check(rows[1].Maker.Length > 0 && rows[1].Market == LocaleFile("en")[SectorViews.MarketKey(market)] && fmt.Missing.Count == 0, "research rivals: the maker is the product with its company, the market has its name, every text is in en.json (" + string.Join(", ", fmt.Missing.Distinct()) + ")");
        // what research gives a product, in a line
        var edge = new ResearchEffect();
        Check(ResearchViews.Product(edge, fmt) == null, "research product: a product with no research has no line");
        edge.Appeal = 30;
        edge.Hosting = -40;
        string two = fmt.Say(ResearchViews.Product(edge, fmt));
        edge.Pace = 40;
        edge.Churn = -30;
        edge.Reach = 20;
        string many = fmt.Say(ResearchViews.Product(edge, fmt));
        Check(two == "Research gives this product: Appeal against rivals +3.0%, Hosting cost -4.0%." && many.EndsWith("and 1 more.") && many.StartsWith("Research gives this product: Feature points a day +4.0%, Appeal against rivals +3.0%, Customers lost each month -3.0%"),
            "research product: the card says what the lab gives it, a few figures and how many more (" + two + ")");
    }

    // ---------------------------------------------------------------- the words

    private static void ResearchWordsChecks()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var mine = en.Where(p => p.Key.StartsWith("reallife_research_", StringComparison.Ordinal) || p.Key == "reallife_ui_tech_sec_research" || p.Key == "reallife_guide_tech_research").ToList();
        var bad = new List<string>();
        foreach (KeyValuePair<string, string> p in mine)
        {
            string v = p.Value;
            if (v.Contains("—") || v.Contains("–") || v.Contains(" - ") || v.Contains("!") || v.Contains(";") || v != v.Trim())
            {
                bad.Add(p.Key);
            }
            if ((p.Key.StartsWith("reallife_research_note_", StringComparison.Ordinal) || p.Key.StartsWith("reallife_research_test_", StringComparison.Ordinal)) && v.Length > 240)
            {
                bad.Add(p.Key + " is long");
            }
        }
        Check(mine.Count >= 250 && bad.Count == 0, "research words: no dash, exclamation mark or semicolon in the labs' texts, and a notice is at most 240 characters (" + mine.Count + " texts, " + (bad.Count == 0 ? "none wrong" : string.Join(", ", bad)) + ")");
        // the notices fill with long names and stay within 240 characters
        string longName = new string('W', 40);
        bool fits = true;
        foreach (string key in new[] { "reallife_research_note_afford", "reallife_research_note_due", "reallife_research_note_adrift", "reallife_research_desk_done", "reallife_research_note_started", "reallife_research_note_done" })
        {
            string text = Regex.Replace(en[key], @"\{(\w+)\}", m => m.Groups[1].Value == "effects" || m.Groups[1].Value == "push" ? new string('x', 70) : m.Groups[1].Value == "firm" || m.Groups[1].Value == "node" ? longName : "1,234");
            fits &= text.Length <= 240 + (key == "reallife_research_desk_done" || key == "reallife_research_note_done" ? 70 : 0);
        }
        Check(fits, "research words: the notices stay within 240 characters with a firm and a technology named at forty letters");
        // every key the page asks for is there: the nodes, their sentences, the trees, the branches, the paces and the figures
        var asked = new List<string>();
        asked.AddRange(ResearchCatalogue.Nodes.Select(n => n.NameKey));
        asked.AddRange(ResearchCatalogue.Nodes.Select(n => n.WhatKey));
        asked.AddRange(ResearchCatalogue.TreeKeys);
        asked.AddRange(ResearchCatalogue.ChannelKeys);
        for (int i = 0; i < 3; i++)
        {
            asked.Add(ResearchViews.BranchKey(i));
            asked.Add(ResearchViews.PaceKey(i));
            asked.Add(ResearchViews.PaceKey(i) + "_trade");
            asked.Add(ResearchViews.HardKey(i));
        }
        Check(asked.All(en.ContainsKey) && ResearchViews.HardKey(1) == "reallife_research_desk_hard_crash", "research words: the technologies, trees, branches, paces and pushes the page names are all in en.json");
        // the kit's key list names every text the lab page writes, and nothing it does not
        string keys = ResearchSrc(@"Ui\UiScreens.TechResearch.cs");
        var listed = new HashSet<string>(Regex.Matches(keys, "\"(reallife_[a-z0-9_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
        var page = new HashSet<string>(en.Keys.Where(k => k.StartsWith("reallife_research_", StringComparison.Ordinal) && !k.StartsWith("reallife_research_note_", StringComparison.Ordinal) && !k.StartsWith("reallife_research_news_", StringComparison.Ordinal)
            && !k.StartsWith("reallife_research_desk_", StringComparison.Ordinal) && !k.StartsWith("reallife_research_test_", StringComparison.Ordinal) && !k.StartsWith("reallife_research_transaction", StringComparison.Ordinal) && k != "reallife_research_opt"
            && k != "reallife_research_published" && k != "reallife_research_published_quiet" && k != "reallife_research_patented" && k != "reallife_research_patented_free" && k != "reallife_research_patent_short" && k != "reallife_research_kept"));
        page.Add("reallife_ui_tech_sec_research");
        page.Add("reallife_econ_day");
        for (int mk = 0; mk < (int)SectorMarket.Count; mk++)
        {
            page.Add(SectorViews.MarketKey(mk));   // the markets the rivals' labs are named by
        }
        Check(page.IsSubsetOf(listed) && listed.IsSubsetOf(page) && listed.All(en.ContainsKey), "research words: the kit's key list holds every text of the page and nothing else (" + listed.Count + " listed, " + page.Count + " written)");
        // the Guide's figures: each {name} of the page is a fact of the feature, each fact is used
        string guide = en["reallife_guide_tech_research"], reg = ResearchSrc(@"Tech\Research\ResearchGuide.cs");
        var used = new HashSet<string>(Regex.Matches(guide, @"\{(research_\w+)\}").Cast<Match>().Select(m => m.Groups[1].Value));
        var facts = new HashSet<string>(Regex.Matches(reg, @"\.Fact\(""(research_\w+)""").Cast<Match>().Select(m => m.Groups[1].Value));
        Check(used.Count >= 20 && used.IsSubsetOf(facts) && facts.IsSubsetOf(used), "research guide: every figure the page writes is a fact of the feature and every fact is written (" + used.Count + " of " + facts.Count + (used.IsSubsetOf(facts) ? string.Empty
            : ", missing " + string.Join(",", used.Except(facts))) + (facts.IsSubsetOf(used) ? string.Empty : ", unused " + string.Join(",", facts.Except(used))) + ")");
        Check(Regex.Matches(guide, @"^# ", RegexOptions.Multiline).Count >= 8 && guide.Contains("Research review") && guide.Contains("Show me the desk") && guide.Contains("Accept") && guide.Contains("Generations") && !guide.Contains("TODO"),
            "research guide: the page has its sections and names the buttons and the desk");
        // the Guide's figures are the catalogue's: the share's step, the heritage, the review's lift
        Check(reg.Contains("ResearchCatalogue.ShareStep") && reg.Contains("ResearchCatalogue.HeritageMost") && reg.Contains("ResearchCatalogue.ReviewLift") && reg.Contains("ResearchCatalogue.RivalGraceDays") && reg.Contains(".Help(\"reallife_guide_tech_research\")"),
            "research guide: the figures of the page are read from the catalogue and the page is the feature's help");
    }

    // ---------------------------------------------------------------- 12. both interfaces and the wiring

    private static void ResearchWiringChecks()
    {
        string kit = ResearchSrc(@"Ui\Tech\TechLive.Research.cs"), old = ResearchSrc(@"Tech\Firms\TechApp.Research.cs"), page = ResearchSrc(@"Tech\TechDirector.ResearchPage.cs");
        // one source of data, two drawers: both call the same director methods and the same views
        string[] shared = { "ResearchViewFor(", "ResearchRivalsFor(", "ResearchConfirm(", "ResearchAcceptFrom(", "SetResearchShare(", "ResearchToDesk(", "ResearchViews.StateLine(", "ResearchViews.LevelLine(", "ResearchViews.PaceTrade(",
            "ResearchViews.PaceKey(" };
        string absent = string.Join(", ", shared.Where(s => !kit.Contains(s) || !old.Contains(s)));
        Check(absent.Length == 0, "research screens: the kit and the old interface read the same views and press the same director methods (" + (absent.Length == 0 ? "all " + shared.Length : "missing " + absent) + ")");
        Check(kit.Contains("GameConfirm.Show") == false && kit.Contains("Ask(title") && old.Contains("GameConfirm.Show(") && page.Contains("ResearchConfirm") && !Regex.IsMatch(kit + old, @"HudConfirm"),
            "research screens: Accept asks the game's own question on both interfaces, with the price said first");
        Check(!Regex.IsMatch(kit + old + page, @"\b(Update|LateUpdate|FixedUpdate|StartCoroutine|InvokeRepeating)\b") && kit.Contains("Written when the page changes, never per frame") && page.Contains("COST:") && old.Contains("nothing per frame"),
            "research screens: nothing of the pages runs in a frame and each says what it costs");
        string firmPage = ResearchSrc(@"Ui\Tech\TechLive.FirmPage.cs"), model = ResearchSrc(@"Ui\Tech\TechModel.cs"), products = ResearchSrc(@"Ui\Tech\TechLive.Products.cs"), oldProducts = ResearchSrc(@"Tech\Firms\TechApp.Pages.cs");
        Check(firmPage.Contains("TechSection.Research") && firmPage.Contains("_d.ResearchHas(_firm)") && model.Contains("Research = 7, Count = 8") && model.Contains("Rest(pick, \"lab:\"") && firmPage.Contains("Pick(pick, ResPick) != null && _v.Section == TechSection.Research"),
            "research screens: the firm's page has a Research section, a notice lands on it, and a technology picked on it is kept");
        Check(products.Contains("ResearchOnProduct(p, W)") && oldProducts.Contains("ResearchOnProduct(p, _studioWords)") && oldProducts.Contains("labFor") && ResearchSrc(@"Tech\Sector\TechApp.Sector.cs").Contains("WriteLabSection(box, firm)")
              && ResearchSrc(@"Tech\Firms\TechApp.Rivals.cs").Contains("LabRivalLines") && ResearchSrc(@"Ui\Tech\TechLive.Contracts.cs").Contains("RivalLabRows(labs, place"),
            "research screens: both interfaces say what research gives a product, open the lab from the firm's page and list the rivals' labs on the firm's rivals page");
        Check(ResearchSrc(@"Tech\Firms\TechApp.cs").Contains("LabRow = \"lab:\"") && page.Contains("TechApp.LabRow + place") && ResearchSrc(@"Tech\TechDirector.Research.cs").Contains("TechApp.LabRow + place") && !ResearchSrc(@"Tech\TechDirector.Research.cs").Contains("TechApp.FirmRow"),
            "research screens: every notice of the lab opens the lab's page on either interface");
        var v = new TechView();
        v.Land(0, "lab:p1");
        Check(v.Tab == 0 && v.Firm == "p1" && v.Section == TechSection.Research && v.Pick == null, "research screens: a notice's lab link lands on the firm's Research section");
        // the sample pages build, with something to press, every button carrying a run
        int pressed = 0, wrong = 0;
        foreach (string state in new[] { "research", "research_empty", "research_game" })
        {
            TechModel m = UiSamples.Tech((key, english) => english, state);
            Check(Array.IndexOf(UiSamples.TechStates, state) >= 0 && m.Shape == TechShape.Sheet && m.Runs.Length > 0 && m.Left.Length == 3 && m.Right.Length == 1, "research screens (" + state + "): the page is among the Tech states and builds");
            foreach (UiFactCardModel card in Cards(m))
            {
                foreach (UiActionModel act in card.Actions)
                {
                    pressed++;
                    wrong += act.Arg >= 0 && act.Arg < m.Runs.Length ? 0 : 1;
                }
                foreach (UiFactLine l in card.Lines.Where(l => l.Kind == UiFactKind.Link || l.Kind == UiFactKind.Step))
                {
                    pressed++;
                    wrong += l.Arg >= 0 && l.Arg < m.Runs.Length && (l.Kind != UiFactKind.Step || l.Arg + 1 < m.Runs.Length) ? 0 : 1;
                }
            }
        }
        Check(pressed >= 25 && wrong == 0, "research screens: every button, link and step of the pages carries a run of its own (" + pressed + ")");
        TechModel without = UiSamples.Tech((key, english) => english, "research_empty");
        Check(Cards(without).Any(c => c.Lines.Any(l => l.Value != null && l.Value.Contains("Pick a technology"))) && without.Right[0].Actions.Length == 0, "research screens: with nothing picked the page says to pick one and offers no Accept");
        TechModel picked = UiSamples.Tech((key, english) => english, "research");
        Check(picked.Right[0].Actions.Length == 1 && picked.Right[0].Actions[0].Label == "Accept" && picked.Figures.Length == 3, "research screens: a picked technology has its Accept beside its price");
        // the director's side: the option off leaves no page, no session and no test that works, and each is wired
        string director = ResearchSrc(@"Tech\TechDirector.Research.cs"), tests = ResearchSrc(@"Tech\TechDirector.ResearchTests.cs"), mod = ResearchSrc(@"Core\RealLifeOverhaulMod.cs"), bridges = ResearchSrc(@"Tech\TechBridges.cs");
        Check(page.Contains("internal bool ResearchHas(FirmPlace firm) => _researchOn && firm != null") && page.Contains("ResearchHas(firm) ? ResearchLab(place) : null") && director.Contains("TechBridges.ResearchSessionsNow(false)")
              && director.Contains("TechBridges.ResearchSessionsNow(true)") && bridges.Contains("ResearchSessions = null;"), "research option: off, no page, no lab and no review is offered, and the review leaves the desk with it");
        Check(ResearchSrc(@"Wiring\Wiring.SectorLinks.cs").Contains("ResearchLinks.Connect()") && ResearchSrc(@"Wiring\Wiring.SectorLinks.cs").Contains("ResearchLinks.Disconnect()"), "research wiring: the review is connected and disconnected with the sector's sessions");
        string[] buttons = { "reallife_research_test_points", "reallife_research_test_finish", "reallife_research_test_review", "reallife_research_test_rivals", "reallife_research_test_year" };
        Check(buttons.All(b => mod.Contains(".AddButton(\"" + b + "\"") && ResearchSrc(@"Tech\Research\ResearchGuide.cs").Contains("\"" + b + "\"") && LocaleFile("en").ContainsKey(b)) && tests.Contains("reallife_research_test_off") && tests.Contains("reallife_research_test_no_firm")
              && Regex.Matches(tests, @"catch \(Exception e\)").Count == 4 && ResearchSrc(@"Tech\TechDirector.ResearchYear.cs").Contains("catch (Exception e)"), "research tests: five buttons in Options, Tests, each guarded, each saying in a notice why it cannot run");
        Check(Regex.IsMatch(tests, @"TestResearchPoints\(\)[\s\S]*?lab\.Bank \+= 1000;") && tests.Contains("ResearchRules.Finish(lab, Save.Day, _researchDone)") && tests.Contains("ResearchPick(place, 0), ResearchPick(place, 1)") && tests.Contains("ResearchViews.Rival("),
            "research tests: points go in the bank, projects end by the day's own method, a review is held with a manager's choices and the rivals' labs are read through the views");
        Check(director.Contains("Tech check (research, day") && ResearchSrc(@"Tech\TechDirector.ResearchDesk.cs").Contains("Tech check (research desk, day") && director.Contains("Tech check (research, rivals, day"),
            "research self-checks: with Developer diagnostics on, one line for each lab opened, project begun and ended, review held and rival step, saying PASS");
    }
}
