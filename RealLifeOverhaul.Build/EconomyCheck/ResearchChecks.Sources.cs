using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The option off, the sources read as text, the exploits tried and the time (the design's 4.12 checks 11 to 14): off, nothing is earned, spent or applied and the clocks stand still; the
// rules read what the lab learned where the design says and nowhere else; a way to get points or technologies for nothing is closed; a day of every lab and rival costs under a millisecond.
internal static partial class Program
{
    // A source file of the mod's, its lines ended with one character.
    private static string ResearchSrc(string relative) => ModSource(relative).Replace("\r\n", "\n");

    private static string ResearchScriptsFolder() => System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));

    // ---------------------------------------------------------------- 11. the option off

    private static void ResearchOffChecks()
    {
        // the rivals' labs fill only with the option on: with it off a year of days leaves every lab where it was
        SectorFile f = SectorFresh(5);
        var before = new long[f.Rivals.Count];
        for (int i = 0; i < before.Length; i++)
        {
            before[i] = f.Rivals[i].Lab;
        }
        for (int day = 2; day <= 365; day++)
        {
            SectorRules.BeginDay(f, day, 1);
            SectorRules.Attract(f);
            SectorRules.RivalDay(f, day, null);
        }
        bool still = true;
        for (int i = 0; i < before.Length; i++)
        {
            still &= f.Rivals[i].Lab == before[i] && !f.Rivals[i].Edge.Any;
        }
        Check(still && before.Length > 5, "research off: with the option off no rival's lab fills in a year and none of them carries anything");
        // the clocks stand still: the days the part did not run are given to every project and review, and never to a day that is not set
        var file = new ResearchFile { LastDay = 100 };
        LabFirm lab = ResearchLab(0);
        lab.Since = 10;
        lab.Reviewed = 40;
        lab.Until = 54;
        lab.Steer = 1;
        lab.SteerUntil = 54;
        lab.Hard = 1;
        lab.HardUntil = 0;
        var project = new ResearchProject { Id = 102, From = 0, To = 1, Start = 90, Done = 130 };
        lab.Projects.Add(project);
        file.Labs.Add(lab);
        int moved = ResearchRules.Shift(file, 30);
        Check(moved == 1 && lab.Since == 40 && lab.Reviewed == 70 && lab.Until == 84 && lab.SteerUntil == 84 && lab.HardUntil == 0 && project.Start == 120 && project.Done == 160
              && ResearchRules.Shift(file, 0) == 0 && ResearchRules.Shift(file, -4) == 0 && ResearchRules.Shift(null, 5) == 0 && project.Done == 160,
            "research off: the days the part stood still move every project's end and every review's day on by as many, and a day never set stays unset");
        // the rival studios' research counts the days the labs ran: the days the part stood still are not among them, and the day it is moved is before the studios read it
        var studioFile = new ResearchFile { FirstDay = 100, LastDay = 150 };
        int edgeAtStop = ResearchRules.StudioEdge(2, 150, studioFile.FirstDay);
        ResearchRules.Shift(studioFile, 800);
        string firmsDay = ResearchSrc(@"Tech\TechDirector.Firms.cs");
        Check(studioFile.FirstDay == 900 && edgeAtStop == 0 && ResearchRules.StudioEdge(2, 950, 100) == 4 && ResearchRules.StudioEdge(2, 950, studioFile.FirstDay) == 0
              && firmsDay.IndexOf("ResearchBegin(day);", StringComparison.Ordinal) < firmsDay.IndexOf("StudioMarketDay(day);", StringComparison.Ordinal),
            "research off: the days the part stood still are not counted towards the rival studios' research, and the clocks are moved before the studios' day reads them");
        // a review told as due is not told again when the part stood still: the day it was told for moves with the review
        var toldLab = new LabFirm { Place = "t", Since = 10, Share = 1, Told = ResearchCatalogue.ToldAfford };
        int firstNote = ResearchRules.Remind(toldLab, 24, 150, true);
        var toldFile = new ResearchFile { LastDay = 24 };
        toldFile.Labs.Add(toldLab);
        ResearchRules.Shift(toldFile, 40);
        Check(firstNote == ResearchRules.NoteDue && toldLab.DueTold == 50 && ResearchRules.Remind(toldLab, 64, 150, true) == ResearchRules.NoteNone,
            "research off: a review told as due is told once, and not again for the same review after the part stood still (" + toldLab.DueTold + ")");
        // the director's way: read as text
        string director = ResearchSrc(@"Tech\TechDirector.Research.cs"), main = ResearchSrc(@"Tech\TechDirector.cs"), sector = ResearchSrc(@"Tech\TechDirector.Sector.cs"), firms = ResearchSrc(@"Tech\TechDirector.Firms.cs");
        string tellEnds = MemberText(director, "private void ResearchTell(FirmPlace firm, List<ResearchDone> done)");
        Check(tellEnds.Contains("_researchDoneTold++ >= ResearchTellMost") && tellEnds.Contains("reallife_research_note_done_more") && tellEnds.Contains("ResearchTreeNews(firm, d);")
              && director.Contains("private const int ResearchTellMost = 2;") && ResearchSrc(@"Wiring\Wiring.ResearchLinks.cs").Contains("Reminds = false") && LocaleFile("en").ContainsKey("reallife_research_note_done_more"),
            "research notices: the projects that end on one day are told two by two names and one line for the rest (the paper's lines kept), and the review is left out of the sessions' reminder, since the lab tells it is due");
        string stop = MemberText(director, "private void StopResearch(bool keep)"), forget = MemberText(director, "public void ForgetResearch()"), edge = MemberText(director, "private ResearchEffect ResearchEdgeOf(Product p)");
        Check(main.Contains("bool research = Settings.TechResearch && _sectorOn;") && main.Contains("StartResearch();") && main.Contains("StopResearch(true);") && main.Contains("WriteResearch(Save.modData);")
              && sector.Contains("StopResearch(keep);") && stop.Contains("WriteResearch(Save.modData)") && stop.Contains("ClearResearchEdges()") && !stop.Contains(".Remove(") && forget.Contains("Remove(ResearchStore.Key)")
              && edge.Contains("if (!_researchOn || p.Stage >= 2)") && edge.Contains("return default(ResearchEffect);") && director.Contains("day - _research.LastDay > 1") && sector.Contains("_sector.Research = _researchOn;"),
            "research off: the part starts and stops with its option and the markets, writes its line when it stops and never removes it, clears every product's and rival's edge, and gives the days it stood still back");
        Check(firms.Contains("if (_researchOn)\n            {\n                ResearchBegin(day);") && firms.Contains("int taken = ResearchFirmDay(firm, engineering, day, out learned);") && firms.Contains("engineering -= taken;")
              && firms.Contains("rndPoints += taken;") && firms.IndexOf("ResearchFirmDay(", StringComparison.Ordinal) < firms.IndexOf("int points = shares > 0 && !supportOnly ? (int)((long)engineering * Math.Max(0, p.Share) / shares) : 0;", StringComparison.Ordinal)
              && firms.Contains("int points = shares > 0 && !supportOnly ? (int)((long)engineering * Math.Max(0, p.Share) / shares) : 0;"),   // (a product on support only is given no time: Tech/Support)
            "research off: with the part off the firms' day is not touched, and with it on the lab takes its engineers before the products share the rest, the points counted as research and development");
    }

    // ---------------------------------------------------------------- 12. the sources, by text

    private static void ResearchSourceChecks()
    {
        string folder = System.IO.Path.Combine(ResearchScriptsFolder(), "Tech", "Research");
        string[] files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.cs") : new string[0];
        string all = ResearchSrc(@"Tech\TechDirector.Research.cs"), gamesPart = ResearchSrc(@"Tech\TechDirector.ResearchGames.cs");
        bool noFrame = !Regex.IsMatch(all + gamesPart, @"\b(Update|LateUpdate|FixedUpdate|StartCoroutine|InvokeRepeating)\b"), costs = true, noPartner = !all.Contains("Partner");
        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            all += text;
            noFrame &= !Regex.IsMatch(text, @"\b(Update|LateUpdate|FixedUpdate|StartCoroutine|InvokeRepeating|MonoBehaviour)\b");
            costs &= System.IO.Path.GetFileNameWithoutExtension(file).Contains(".") || text.Contains("COST:");
            noPartner &= !text.Contains("Partner");
        }
        Check(files.Length >= 12 && noFrame && costs && noPartner,
            "research sources: nothing of the part runs in a frame (no Update, coroutine or component), every class says what it costs, and no partner's points are read by the lab (" + files.Length + " files)");
        Check(ResearchSrc(@"Tech\TechDirector.Research.cs").Contains("using (HotSpots.Time(HotDayResearch))") == false && ResearchSrc(@"Tech\TechDirector.Firms.cs").Contains("using (HotSpots.Time(HotDayResearch))")
              && ResearchSrc(@"Tech\TechDirector.Research.cs").Contains("HotSpots.Slot(\"Tech: day, research\")"), "research sources: the lab's day is timed in the firms' day under a name of its own");
        // each channel is read where the design says, by name
        string rules = ResearchSrc(@"Tech\Sector\SectorRules.cs"), rivals = ResearchSrc(@"Tech\Sector\SectorRules.Rivals.cs"), firmsRules = ResearchSrc(@"Tech\Firms\FirmsRules.cs"), infra = ResearchSrc(@"Tech\Infra\InfraRules.cs");
        string desk = ResearchSrc(@"Tech\Sector\SectorRules.Desk.cs"), niche = ResearchSrc(@"Tech\Founding\NicheRules.cs"), pulls = ResearchSrc(@"Tech\TechDirector.Sector.cs");
        var readers = new Dictionary<ResearchChannel, bool>
        {
            { ResearchChannel.Pace, pulls.Contains("SectorRules.ProductBoost(c) + p.Edge.Pace") && rivals.Contains("r.Edge.Pace") },
            { ResearchChannel.Faults, pulls.Contains("ResearchEffect.Scale(c.Faults * SectorRules.SprintFaults(sf, day) / 1000, p.Edge.Faults)") && rivals.Contains("r.Edge.Faults") },
            { ResearchChannel.Appeal, rules.Contains("a = ResearchEffect.Scale(a, p.Edge.Appeal);") && rivals.Contains("a = ResearchEffect.Scale(a, r.Edge.Appeal);") },
            { ResearchChannel.Churn, rules.Contains("churn = ResearchEffect.Scale(churn, p.Edge.Churn);") && rivals.Contains("r.Edge.Churn") },
            { ResearchChannel.Hosting, rules.Contains("p.Edge.Hosting") },
            { ResearchChannel.Outage, rules.Contains("p.Edge.Outage") && rivals.Contains("r.Edge.Outage") },
            { ResearchChannel.Breach, rules.Contains("p.Edge.Breach") },
            { ResearchChannel.Tickets, firmsRules.Contains("p.Edge.Tickets") },
            { ResearchChannel.Reach, pulls.Contains("SectorRules.Boost(sp, day) + PartnerBoost(p) + p.Edge.Reach") && niche.Contains("+ p.Edge.Reach") && rules.Contains("r.Edge.Reach") },
            { ResearchChannel.Revenue, firmsRules.Contains("p.Edge.Revenue") },
            { ResearchChannel.Ads, firmsRules.Contains("p.Edge.Ads") },
            { ResearchChannel.CustPace, rules.Contains("p.Edge.CustPace") && rivals.Contains("r.Edge.CustPace") },
            { ResearchChannel.Deals, rules.Contains("p.Edge.Deals") },
            { ResearchChannel.Compute, infra.Contains("products[i].Edge.Compute") && desk.Contains("p.Edge.Compute") && rivals.Contains("r.Edge.Compute") },
            { ResearchChannel.Inference, infra.Contains("p.Edge.Inference") }
        };
        string missing = string.Empty;
        foreach (KeyValuePair<ResearchChannel, bool> reader in readers)
        {
            missing += reader.Value ? string.Empty : reader.Key + " ";
        }
        Check(readers.Count == ResearchCatalogue.ProductChannels && missing.Length == 0, "research sources: every channel of the products is read by the rule the design names, in the file that works the figure" + (missing.Length > 0 ? " (not read: " + missing + ")" : string.Empty));
        // no rule changed its signature: the lines of the listed rules carry only the new factor
        // (the sale's last argument is the support companies': what a product's day is handed of its support, nothing by default)
        Check(Regex.IsMatch(rules, @"public static ProductDay SellDay\(FirmsFile f, Firm firm, Product p, in Crew c, int supportDays, int day, SectorMarketDay m, int appeal, int awareness, int hostingRate, long former = 0,\s+in Handled handled = default\)")
              && rules.Contains("public static int Appeal(Product p, Firm firm, in Crew c, SectorMarketDay m)") && rules.Contains("public static int Awareness(long marketingDay, long buyers, long customers, int who, int boost)")
              && rivals.Contains("public static void RivalDay(SectorFile f, int day, List<RivalNote> notes)") && rivals.Contains("public static int RivalAppeal(SectorFile f, RivalProduct r, SectorMarketDay m)")
              && firmsRules.Contains("public static long MonthlyRevenue(Product p)") && firmsRules.Contains("public static int SupportNeeded(Product p)")
              && firmsRules.Contains("public static int Build(Firm firm, Product p, in Crew c, int points, int testing, int most = FirmsCatalogue.FeaturesMost, int boost = NoBoost, int focus = -1)")
              && infra.Contains("public static int Inference(Product p)") && infra.Contains("public static void Train(IList<Product> products, List<ModelCompute> day)"),
            "research sources: no rule of the sector's, the firms' or the cloud's changed what it asks for, only what it multiplies by");
        // the edge is set in the director and in the markets' pull, and nowhere else
        bool onlyThere = true;
        string stray = string.Empty;
        foreach (string file in Directory.GetFiles(System.IO.Path.Combine(ResearchScriptsFolder(), "Tech"), "*.cs", SearchOption.AllDirectories))
        {
            string name = System.IO.Path.GetFileName(file);
            if (name == "TechDirector.Research.cs" || name == "TechDirector.Sector.cs" || name == "SectorRules.cs" || name == "TechDirector.ResearchGames.cs" || name == "TechDirector.Studio.cs")
            {
                continue;
            }
            if (Regex.IsMatch(File.ReadAllText(file), @"\.Edge\s*=[^=]"))
            {
                onlyThere = false;
                stray += name + " ";
            }
        }
        Check(onlyThere && ResearchSrc(@"Tech\Sector\SectorRules.cs").Contains("r.Edge = f.Research ? ResearchRules.RivalEdge(r) : default(ResearchEffect);"),
            "research sources: what a product or a rival carries is set by the director and the markets' pull and nowhere else " + (stray.Length > 0 ? "(" + stray + ")" : string.Empty));
        // the cost's key is in BizLines as a running cost, with its label, and every text the part names is in en.json
        var texts = LocaleFile("en");
        bool booked = RealLifeOverhaul.Economy.BizLines.Of("reallife_transaction_tech_research") == RealLifeOverhaul.Economy.BizLine.Cost && texts.ContainsKey("reallife_transaction_tech_research")
                      && texts.ContainsKey("reallife_transaction_tech_research_label") && ResearchKeyIsBooked("reallife_transaction_tech_research");
        Check(booked, "research sources: a lab's money is booked under a key that BizLines lists as a running cost, with its text and its label");
        bool known = true, short240 = true, plain = true;
        string unknown = string.Empty;
        foreach (Match m in Regex.Matches(all + gamesPart, "\"(reallife_[a-z0-9_]+)\""))
        {
            string key = m.Groups[1].Value;
            bool there = texts.TryGetValue(key, out string said);
            known &= there;
            unknown += there ? string.Empty : key + " ";
            short240 &= !there || !(key.StartsWith("reallife_research_note_", StringComparison.Ordinal) || key == "reallife_research_news_rival") || said.Length <= 240;
            plain &= !there || (said.IndexOf('!') < 0 && said.IndexOf(';') < 0 && said.IndexOf(" - ", StringComparison.Ordinal) < 0 && said.IndexOf('–') < 0 && said.IndexOf('—') < 0);
        }
        Check(known && short240 && plain && all.Contains("\"reallife_research_note_done\""), "research sources: every text the part names is in en.json, a notice at most 240 characters, none with a dash, an exclamation mark or a semicolon" + (unknown.Length > 0 ? " (missing: " + unknown + ")" : string.Empty));
        // the option: its id, its row, its words, its place in the feature list and the cities table
        string settings = ResearchSrc(@"Core\Settings.cs"), tree = ResearchSrc(@"Meta\OptionsTree.cs"), cities = ResearchSrc(@"Meta\FeatureCities.cs"), mod = ResearchSrc(@"Core\RealLifeOverhaulMod.cs"), list = ResearchSrc(@"Meta\FeatureList.cs");
        Check(settings.Contains("TechResearchId = \"tech_research\"") && settings.Contains("public static bool TechResearch = true;") && settings.Contains("TechResearch = Bool(modId, TechResearchId, TechResearch);")
              && tree.Contains(".Opt(\"tech_research\", \"living_firms\")") && cities.Contains("new Line(\"tech_research\", CityScope.AnyCity,") && mod.Contains("AddToggle(Settings.TechResearchId, \"reallife_research_opt\"")
              && list.Contains("Tech.ResearchGuide.Register();") && ResearchSrc(@"Tech\Research\ResearchGuide.cs").Contains(".Data(ResearchStore.Key)") && ResearchSrc(@"Tech\Research\ResearchGuide.cs").Contains("ForgetResearch")
              && texts["reallife_opt_tip_tech_research"].Split(' ').Length <= 32 && texts["reallife_opt_tip_tech_research"].Length <= 190 && texts["reallife_research_opt"].Split(' ').Length <= 9,
            "research sources: the option is on by default under the tech firms' option, with its row, its words within their limits, its line in the feature list and its place in the cities table");
        // the store, the file and the rules are compiled into this checker, as the standard asks
        string project = File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\EconomyCheck.csproj")));
        bool compiled = true;
        foreach (string name in new[] { "ResearchRules.cs", "ResearchRules.Points.cs", "ResearchRules.Quote.cs", "ResearchRules.Day.cs", "ResearchRules.Rivals.cs", "ResearchRules.Games.cs", "ResearchRules.Year.cs", "ResearchStore.cs", "ResearchFile.cs", "ResearchCatalogue.cs", "ResearchViews.cs", "ResearchViews.Lab.cs", "ResearchRules.Desk.cs" })
        {
            compiled &= project.Contains("Tech\\Research\\" + name);
        }
        Check(compiled && !project.Contains("ResearchGame.cs"), "research sources: every rules, store and file of the part is compiled into this checker, and the one file that touches the game is not");
        // the part's notices open the lab's page, which both interfaces have, or the products' tab
        Check(ResearchNoticeOpensFirm(), "research sources: a notice of the part opens the firm's page or the products' tab, which both interfaces have");
    }

    private static bool ResearchKeyIsBooked(string key) => ResearchSrc(@"Tech\Research\ResearchGame.cs").Contains("\"" + key + "\"");

    private static bool ResearchNoticeOpensFirm()
    {
        string d = ResearchSrc(@"Tech\TechDirector.Research.cs");
        return d.Contains("TabFirms, TechApp.LabRow + place") && !d.Contains("TabInfra") && d.Contains("TabProducts, null");
    }

    // ---------------------------------------------------------------- 13. ways to get points or technologies for nothing, each closed

    private static void ResearchExploitChecks()
    {
        // the first lab's heritage is given once: a lab that exists is never opened again, and it keeps its marks through the save
        LabFirm first = ResearchRules.NewLab("a", 10, 90);
        long given = first.Bank;
        var file = new ResearchFile();
        file.Labs.Add(first);
        first.Bank = 0;
        ResearchFile round = ResearchStore.Read(ResearchStore.Write(file), out _);
        Check(given == 1500 && first.Heritage && ResearchRules.NewLab("b", 1, 0).Bank == 0 && ResearchRules.Heritage(10) == 200 && ResearchRules.Heritage(-4) == 0 && round.Labs[0].Heritage && round.Labs[0].Bank == 0,
            "research exploits: the heritage is 20 points a feature to a most of 1,500, given when the first lab opens and marked, so a firm that spends it and loses its products is given nothing again");
        string director = ResearchSrc(@"Tech\TechDirector.Research.cs");
        Check(director.Contains("if (lab == null && Save != null && _research.Labs.Count < ResearchCatalogue.FirmsMost)\n            {\n                lab = ResearchRules.NewLab(place, Save.Day, ResearchFeatures(place));"),
            "research exploits: a lab is made only where there is none, so its heritage is made once");
        // a day of many labs: a project that ends syncs only its own firm's games and the apps are written once after the firms, never a walk over every product for every firm
        string refresh = MemberText(director, "private void ResearchRefresh(string place)"), startAll = MemberText(director, "private void StartResearch()");
        Check(refresh.Contains("SyncGameEdges(place);") && !refresh.Contains("ChangedTech()") && refresh.Contains("_researchWrite = true;")
              && ResearchSrc(@"Tech\TechDirector.Firms.cs").Contains("if (_researchWrite)\n            {\n                _researchWrite = false;\n                ChangedTech();")
              && ResearchSrc(@"Tech\TechDirector.ResearchGames.cs").Contains("(place == null || p.Place == place) ? _studio.GameOf(p.Id)"),
            "research exploits: a project that ends at one firm syncs the games of that firm only, and the apps are written once after the firms' day");
        Check(startAll.Contains("_researchToldDay = _researchAffordDay = _researchNagDay = -1;")
              && ResearchSrc(@"Tech\TechDirector.ResearchPage.cs").Contains("_researchAffordDay != day, _researchNagDay != day);")
              && ResearchSrc(@"Tech\TechDirector.ResearchPage.cs").Contains("&& !(firm.File.K == FirmKind.Games && !StudioRuns(firm.File.K));")
              && ResearchSrc(@"Tech\TechDirector.ResearchGames.cs").Contains("\"reallife_research_patented_free\""),
            "research exploits: a second save starts with no day told, a game studio with the studio part off has no lab page on either interface, and a patent that cost nothing says so");
        // a bulk is cheaper by a price, never a loop: three levels at once cost 90 per cent of three singles, and the top is the top
        LabFirm a = ResearchLab(100000, 101, 1);
        long singles = 0;
        for (int level = 2; level <= 3; level++)
        {
            singles += ResearchRules.Quote(ResearchLab(100000, 101, level - 1), 101, level, 0, 1, 1, long.MaxValue / 8, 1000).Rp;
        }
        ResearchQuote both = ResearchRules.Quote(a, 101, 3, 0, 1, 1, long.MaxValue / 8, 1000);
        ResearchProject p = ResearchRules.Start(a, both, 1);
        var done = new List<ResearchDone>();
        ResearchRules.Finish(a, p.Done, done);
        ResearchQuote over = ResearchRules.Quote(a, 101, 3, 0, 100, 1, long.MaxValue / 8, 1000);
        Check(both.Rp == singles * 950 / 1000 && both.Rp >= singles * 900 / 1000 && a.LevelOf(101) == 3 && over.Why == ResearchWhy.Top && ResearchRules.Quote(ResearchLab(1000000), 101, 3, 0, 1, 1, long.MaxValue / 8, 1000).Rp == 945,
            "research exploits: buying levels together takes 5 per cent off for each past the first, once: the top is the top, and a level is never bought twice (" + both.Rp + " points against " + singles + " for the two singles)");
        // a project on a technology refuses a second; levels never fall
        LabFirm busy = ResearchLab(100000);
        ResearchRules.Start(busy, ResearchRules.Quote(busy, 101, 1, 0, 1, 40, 100000000, 1000), 1);
        busy.SetLevel(105, 3);
        busy.SetLevel(105, 1);
        busy.SetLevel(105, 99);
        Check(ResearchRules.Quote(busy, 101, 2, 0, 2, 40, 100000000, 1000).Why == ResearchWhy.Busy && busy.LevelOf(105) == 3 && busy.Nodes.Count == 1,
            "research exploits: a technology with a project on it takes no second, and a level once reached never falls or passes the top");
        // no engineers, no points; a share set for a day is a day; a scientist's weight once; no pace buys points
        var lone = ResearchLab(0);
        lone.Share = 4;
        Check(ResearchRules.Earn(lone, 1, 0, 0, 5, 0).Milli == 0 && lone.Bank == 0, "research exploits: a share set on a firm with no engineers earns nothing");
        // closing a firm after a rush gives nothing back: the line holds nothing of it
        var closing = new ResearchFile();
        LabFirm rushed = ResearchLab(500000, 101, 1);
        rushed.Place = "Closing Street~5";
        closing.Labs.Add(rushed);
        ResearchRules.Start(rushed, ResearchRules.Quote(rushed, 102, 3, ResearchCatalogue.PaceRush, 3, 1, long.MaxValue / 8, 1000), 3);
        closing.Prune(place => false);
        Check(closing.Labs.Count == 0 && !ResearchStore.Write(closing).Contains("Closing Street"), "research exploits: a firm closed after a rush leaves nothing in the save, the points and money of its project gone");
        // a pace buys days with points and never costs less money
        LabFirm pace = ResearchLab(10000000);
        bool dearer = true;
        foreach (int id in new[] { 101, 102, 105, 109 })
        {
            ResearchQuote n = ResearchRules.Quote(pace, id, 1, 0, 1, 1, long.MaxValue / 8, 1000), q = ResearchRules.Quote(pace, id, 1, 1, 1, 1, long.MaxValue / 8, 1000), r = ResearchRules.Quote(pace, id, 1, 2, 1, 1, long.MaxValue / 8, 1000);
            dearer &= q.Rp > n.Rp && r.Rp > q.Rp && q.Cents == n.Cents && r.Cents == n.Cents && q.Days < n.Days && r.Days <= q.Days && r.Days >= 3;
        }
        Check(dearer, "research exploits: a faster pace costs more points and fewer days and never changes the money");
        // research of one player never reaches another's firms: the labs are the firms of the player's own (GoingPublic.Mine), and no part of the shared city carries them
        string share = ResearchSrc(@"Tech\Sector\SectorStore.cs");
        string shareText = share.Substring(share.IndexOf("public static class SectorShare", StringComparison.Ordinal));
        string firmsGame = ResearchSrc(@"Tech\Firms\FirmsGame.cs");
        Check(!shareText.Contains("ResearchStore") && !shareText.Contains("LabFirm") && !shareText.Contains("ResearchFile") && firmsGame.Contains("GoingPublic.Mine(reg)") && director.Contains("FirmPlace firm = _researchOn ? FirmOf(place) : null;"),
            "research exploits: a player's labs are of the firms they own and never leave their machine; only the rivals' labs, the host's, are shared");
    }

    // ---------------------------------------------------------------- 14. what it costs

    private static void ResearchTimeChecks()
    {
        double day = ResearchDayCost(out int labs, out int rivals, out int products);
        Check(day < 1.0 && labs == 32 && rivals >= 64 && products >= 48, "research time: a day of " + labs + " labs, " + products + " products and " + rivals + " rivals costs " + day.ToString("0.000") + " ms, under 1 (once a game day)");
        double save = ResearchSaveCost(out int length);
        Check(save < 2.0 && length > 1000, "research time: the save's line of 32 firms' labs written and read in " + save.ToString("0.000") + " ms, " + length + " characters");
        double rival = ResearchRivalCost();
        Check(rival < 0.5, "research time: a day of 64 rivals' labs, their steps and their edges costs " + rival.ToString("0.000") + " ms, under 0.5");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double ResearchDayCost(out int labs, out int rivals, out int products)
    {
        var file = new ResearchFile();
        for (int i = 0; i < 32; i++)
        {
            LabFirm lab = ResearchLab(100000);
            lab.Place = "P" + i;
            lab.Share = 2;
            foreach (ResearchNode n in ResearchCatalogue.Nodes)
            {
                lab.SetLevel(n.Id, Math.Min(n.Levels, 1 + i % 3));
            }
            lab.Projects.Add(new ResearchProject { Id = 190, From = 0, To = 1, Start = 1, Done = 1000000 });
            file.Labs.Add(lab);
        }
        SectorFile f = SectorFresh(5);
        f.Research = true;
        var startups = new List<Startup>();
        for (int i = 0; i < 60; i++)
        {
            startups.Add(new Startup { Id = 500 + i, Name = "S" + i, Sector = i % 9, State = (int)StartupState.Running, Stage = i % 3 });
        }
        SectorRules.Startups(f, startups, 3, null);
        var ff = new FirmsFile { Seed = 5 };
        for (int i = 0; i < 48; i++)
        {
            Product p = FirmsRules.NewProduct(ff, "P" + (i % 32), (ProductKind)(i % 4 == 3 ? 4 : i % 4), Segment.Business, 0, "X" + i);
            ff.Products.Add(p);
        }
        var notes = new List<RivalNote>();
        var done = new List<ResearchDone>();
        for (int day = 0; day < 30; day++)
        {
            ResearchDayBurst(file, f, ff, notes, done, 2000 + day);
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        const int days = 200;
        for (int day = 0; day < days; day++)
        {
            ResearchDayBurst(file, f, ff, notes, done, 3000 + day);
        }
        labs = file.Labs.Count;
        rivals = f.Rivals.Count;
        products = ff.Products.Count;
        return watch.Elapsed.TotalMilliseconds / days;
    }

    // A day of the part's own work: every lab's day, every product's edge set, every rival's edge and lab (the markets' day it hangs on is timed by its own check).
    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static void ResearchDayBurst(ResearchFile file, SectorFile f, FirmsFile ff, List<RivalNote> notes, List<ResearchDone> done, int day)
    {
        for (int i = 0; i < file.Labs.Count; i++)
        {
            done.Clear();
            ResearchRules.Finish(file.Labs[i], day, done);
            ResearchRules.Earn(file.Labs[i], i % 5, 160, 2400, day, 0);
        }
        for (int i = 0; i < ff.Products.Count; i++)
        {
            ff.Products[i].Edge = ResearchRules.EffectOf(file.Labs[i % file.Labs.Count], ResearchCatalogue.TreeOf(ff.Products[i].K));
        }
        ResearchRivalPass(f, notes);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double ResearchSaveCost(out int length)
    {
        ResearchFile file = ResearchRichFile();
        for (int i = 3; i < 32; i++)
        {
            LabFirm lab = ResearchLab(100000);
            lab.Place = "Street " + i + "~" + i;
            foreach (ResearchNode n in ResearchCatalogue.Nodes)
            {
                lab.SetLevel(n.Id, n.Levels);
            }
            lab.Projects.Add(new ResearchProject { Id = 190, From = 0, To = 1, Start = 1, Done = 40 });
            file.Labs.Add(lab);
        }
        string line = null;
        for (int i = 0; i < 20; i++)
        {
            line = ResearchStore.Write(file);
            ResearchStore.Read(line, out _);
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        const int rounds = 100;
        for (int i = 0; i < rounds; i++)
        {
            line = ResearchStore.Write(file);
            ResearchStore.Read(line, out _);
        }
        length = line.Length;
        return watch.Elapsed.TotalMilliseconds / rounds;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static double ResearchRivalCost()
    {
        SectorFile f = SectorFresh(5);
        f.Research = true;
        var startups = new List<Startup>();
        for (int i = 0; i < 60; i++)
        {
            startups.Add(new Startup { Id = 500 + i, Name = "S" + i, Sector = i % 9, State = (int)StartupState.Running, Stage = i % 3 });
        }
        SectorRules.Startups(f, startups, 3, null);
        var notes = new List<RivalNote>();
        for (int i = 0; i < f.Rivals.Count; i++)
        {
            f.Rivals[i].Lab = 5000000L;
        }
        for (int i = 0; i < 50; i++)
        {
            ResearchRivalPass(f, notes);
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        const int rounds = 400;
        for (int i = 0; i < rounds; i++)
        {
            ResearchRivalPass(f, notes);
        }
        return watch.Elapsed.TotalMilliseconds / rounds;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static void ResearchRivalPass(SectorFile f, List<RivalNote> notes)
    {
        for (int i = 0; i < f.Rivals.Count; i++)
        {
            RivalProduct r = f.Rivals[i];
            r.Edge = ResearchRules.RivalEdge(r);
            ResearchRules.LabDay(f, r, i, notes);
        }
        notes.Clear();
    }
}
