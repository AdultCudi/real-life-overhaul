using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// Tech research (Scripts/Tech/Research: ResearchCatalogue, ResearchRules, ResearchStore, ResearchViews; the design's section 4.12): the technologies of the four trees and what each
// costs, how a lab earns its points and spends them on a project, what a project does to a product's figures, the rivals' labs, the balance over ten years, the save, the review's
// rules, the option off, the sources and the time. Run with "--research" alone; "print" after it prints the measured balance. The Service, App, Licence and Model trees are held here, the
// studio's Game tree and the city's answer (the review's third question, the rivals' learning, the rival studios) in ResearchChecks.Games.
internal static partial class Program
{
    private static void ResearchChecks()
    {
        int before = _run, failedBefore = _failed;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        string[] words = Environment.GetCommandLineArgs();
        bool print = Array.IndexOf(words, "print") >= 0 || Array.IndexOf(words, "--research-print") >= 0;
        ResearchCatalogueChecks();
        ResearchPointsChecks();
        ResearchQuoteChecks();
        ResearchCurveChecks();
        ResearchEffectChecks();
        ResearchNeutralChecks();
        ResearchRivalChecks(print);
        ResearchBalanceChecks(print);
        ResearchGameChecks(print);
        ResearchSaveChecks();
        ResearchReviewChecks();
        ResearchOffChecks();
        ResearchSourceChecks();
        ResearchExploitChecks();
        ResearchDeskChecks();
        ResearchFinishChecks();
        ResearchTimeChecks();
        Console.WriteLine("  Tech research: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    // A lab of a firm that owns the technologies given, as (node, level) pairs, with plenty of points and nothing under way.
    private static LabFirm ResearchLab(long bank, params int[] owned)
    {
        var lab = new LabFirm { Place = "lab", Bank = bank, Since = 1, Heritage = true };
        for (int i = 0; i + 1 < owned.Length; i += 2)
        {
            lab.SetLevel(owned[i], owned[i + 1]);
        }
        return lab;
    }

    // Every technology of a tree at its top level.
    private static LabFirm ResearchTreeDone(int tree, long bank = 0)
    {
        var lab = ResearchLab(bank);
        for (int i = ResearchCatalogue.TreeFirst[tree - 1]; i < ResearchCatalogue.TreeFirst[tree - 1] + ResearchCatalogue.TreeCount[tree - 1]; i++)
        {
            lab.SetLevel(ResearchCatalogue.Nodes[i].Id, ResearchCatalogue.Nodes[i].Levels);
        }
        return lab;
    }

    // ---------------------------------------------------------------- 1. the catalogue

    // What is wrong with a table of technologies, one line each: the checks hold it to these and run them on a doctored table too, so they can fail.
    private static List<string> ResearchProblems(ResearchNode[] nodes)
    {
        var problems = new List<string>();
        var ids = new HashSet<int>();
        foreach (ResearchNode n in nodes)
        {
            int place = n.Id % 100;
            if (!ids.Add(n.Id))
            {
                problems.Add("the number " + n.Id + " twice");
            }
            if (n.Id / 100 != n.Tree || place < 1 || place > ResearchCatalogue.TreeNodes)
            {
                problems.Add(n.Id + " is not in its tree's band");
            }
            if (n.Levels != (n.Tier >= 3 ? 2 : 3) || n.Tier < 1 || n.Tier > 3)
            {
                problems.Add(n.Id + " has " + n.Levels + " levels at tier " + n.Tier);
            }
            if (n.Needs.Length % 2 != 0 || n.Needs.Length > 4)
            {
                problems.Add(n.Id + " has a half prerequisite");
            }
            if ((n.Tier == 1) != (n.Needs.Length == 0))
            {
                problems.Add(n.Id + " at tier " + n.Tier + " has " + n.NeedCount + " prerequisite(s)");
            }
            for (int i = 0; i + 1 < n.Needs.Length; i += 2)
            {
                ResearchNode needed = null;
                foreach (ResearchNode m in nodes)
                {
                    needed = m.Id == n.Needs[i] ? m : needed;
                }
                if (needed == null || needed.Tree != n.Tree || needed.Tier >= n.Tier || n.Needs[i + 1] < 1 || n.Needs[i + 1] > needed.Levels)
                {
                    problems.Add(n.Id + " needs " + n.Needs[i] + " at " + n.Needs[i + 1] + ", which is not a lower tier of its tree at a level it has");
                }
            }
            var channels = new HashSet<ResearchChannel>();
            if (n.Effects.Length == 0)
            {
                problems.Add(n.Id + " does nothing");
            }
            foreach (NodeEffect x in n.Effects)
            {
                if (!channels.Add(x.Channel))
                {
                    problems.Add(n.Id + " moves " + x.Channel + " twice");
                }
                bool rises = Math.Abs(x.L1) <= Math.Abs(x.L2) && (n.Levels == 2 || Math.Abs(x.L2) <= Math.Abs(x.L3)) && x.L1 != 0 && x.L1 * x.L2 >= 0;
                if (!rises || (n.Levels == 2 && x.L3 != 0))
                {
                    problems.Add(n.Id + " moves " + x.Channel + " by " + x.L1 + ", " + x.L2 + ", " + x.L3 + ": not a rising change of one sign over its levels");
                }
            }
        }
        return problems;
    }

    private static void ResearchCatalogueChecks()
    {
        ResearchNode[] nodes = ResearchCatalogue.Nodes;
        List<string> problems = ResearchProblems(nodes);
        Check(nodes.Length == 60 && problems.Count == 0, "research catalogue: the five trees' 60 technologies each stand in their tree's band, with prerequisites of a lower tier at levels they have, rising changes and no figure twice ("
              + nodes.Length + " nodes" + (problems.Count > 0 ? ", " + problems[0] : string.Empty) + ")");
        // the same rules made to fail: a prerequisite that is a higher tier, one that does not exist, a number twice, a node that does nothing, a change that falls with the level
        ResearchNode a = nodes[1], b = nodes[3];
        var doctored = new List<ResearchNode>(nodes);
        doctored[1] = new ResearchNode(a.Id, a.Tree, a.Branch, a.Tier, a.NameKey, a.WhatKey, new[] { b.Id, 1 }, a.Effects);
        Check(ResearchProblems(doctored.ToArray()).Count > 0, "research catalogue: a prerequisite that is a higher tier of the tree is found");
        doctored[1] = new ResearchNode(a.Id, a.Tree, a.Branch, a.Tier, a.NameKey, a.WhatKey, new[] { 199, 1 }, a.Effects);
        Check(ResearchProblems(doctored.ToArray()).Count > 0, "research catalogue: a prerequisite that is no node is found");
        doctored[1] = new ResearchNode(nodes[0].Id, a.Tree, a.Branch, a.Tier, a.NameKey, a.WhatKey, a.Needs, a.Effects);
        Check(ResearchProblems(doctored.ToArray()).Count > 0, "research catalogue: a number twice is found");
        doctored[1] = new ResearchNode(a.Id, a.Tree, a.Branch, a.Tier, a.NameKey, a.WhatKey, a.Needs, new NodeEffect[0]);
        Check(ResearchProblems(doctored.ToArray()).Count > 0, "research catalogue: a node that does nothing is found");
        doctored[1] = new ResearchNode(a.Id, a.Tree, a.Branch, a.Tier, a.NameKey, a.WhatKey, a.Needs, new[] { new NodeEffect(ResearchChannel.Appeal, 30, 15, 45) });
        Check(ResearchProblems(doctored.ToArray()).Count > 0, "research catalogue: a change that falls with the level is found");
        // the layout: twelve to a tree, the studio's tree the fifth, each tree's first node
        bool layout = true;
        for (int tree = 1; tree <= 5; tree++)
        {
            layout &= ResearchCatalogue.TreeCount[tree - 1] == 12 && ResearchCatalogue.Nodes[ResearchCatalogue.TreeFirst[tree - 1]].Id == tree * 100 + 1 && ResearchCatalogue.Stands(tree);
        }
        Check(layout && ResearchCatalogue.Stands(5) && !ResearchCatalogue.Stands(0) && !ResearchCatalogue.Stands(6) && ResearchCatalogue.ById(299) == null && ResearchCatalogue.ById(-1) == null && ResearchCatalogue.ById(105).Index == 4,
            "research catalogue: twelve technologies a tree in tree order, the studio's tree the fifth, a number the tables do not know is none");
        // the prices, by hand: 102 level 2, 107 level 1, 404 level 1, and a tree's whole price
        long Rp(int node, int step) => ResearchCatalogue.LevelRp(ResearchCatalogue.ById(node), step);
        Check(Rp(102, 2) == 700 && Rp(107, 1) == 140 && Rp(404, 1) == 1125 && Rp(101, 3) == 600 && Rp(112, 2) == 1500 && Rp(105, 1) == 60 && Rp(108, 2) == 600 && Rp(412, 2) == 2250 && Rp(104, 3) == 0 && Rp(999, 1) == 0,
            "research catalogue: 102 level 2 is 700 points, 107 level 1 is 140, 404 level 1 is 1,125, a Run technology is two fifths of a Build one's, a level a node does not have costs nothing");
        long[] totals = new long[5];
        int[] benchDays = new int[5];
        for (int i = 0; i < nodes.Length; i++)
        {
            for (int level = 1; level <= nodes[i].Levels; level++)
            {
                totals[nodes[i].Tree - 1] += ResearchCatalogue.LevelRp(nodes[i], level);
                benchDays[nodes[i].Tree - 1] += ResearchCatalogue.LevelDays(nodes[i], level);
            }
        }
        Check(totals[0] == 19680 && totals[0] * ResearchCatalogue.CentsPerRp == 29520000 && benchDays[0] == 630 && totals[1] == 19680 && totals[2] == 21648 && totals[3] == 29520 && totals[4] == 25584 && benchDays[4] == 630,
            "research catalogue: the Service tree is 19,680 points, $295,200 and 630 bench days, the App tree the same, the Licence tree a tenth more, the Model tree half as much again, the Game tree three tenths more ("
            + totals[0] + ", " + totals[1] + ", " + totals[2] + ", " + totals[3] + " and " + totals[4] + " points)");
        bool days = true, dearer = true;
        for (int i = 0; i < nodes.Length; i++)
        {
            for (int level = 2; level <= nodes[i].Levels; level++)
            {
                days &= ResearchCatalogue.LevelDays(nodes[i], level) > ResearchCatalogue.LevelDays(nodes[i], level - 1);
                dearer &= ResearchCatalogue.LevelRp(nodes[i], level) > ResearchCatalogue.LevelRp(nodes[i], level - 1);
            }
        }
        Check(days && dearer && ResearchCatalogue.LevelDays(ResearchCatalogue.ById(101), 1) < ResearchCatalogue.LevelDays(ResearchCatalogue.ById(102), 1) && ResearchCatalogue.LevelDays(ResearchCatalogue.ById(102), 1) < ResearchCatalogue.LevelDays(ResearchCatalogue.ById(104), 1),
            "research catalogue: each level takes more days and more points than the one before, a higher tier more than a lower");
        // every channel a technology moves has a reader: the rule that works the figure reads it (the sources are held by name in ResearchSourceChecks)
        var used = new HashSet<ResearchChannel>();
        foreach (ResearchNode n in nodes)
        {
            foreach (NodeEffect x in n.Effects)
            {
                used.Add(x.Channel);
            }
        }
        Check(used.Count == (int)ResearchChannel.Count && ResearchCatalogue.ChannelKeys.Length == (int)ResearchChannel.Count && ResearchCatalogue.ChannelValue.Length == (int)ResearchChannel.Count
              && ResearchCatalogue.TreeKeys.Length == ResearchCatalogue.Trees && ResearchCatalogue.TreeMult.Length == ResearchCatalogue.Trees && ResearchCatalogue.BranchMult.Length == (int)ResearchBranch.Count,
            "research catalogue: every one of the twenty five channels is moved by some technology, and each table is as long as what it is a table of");
        var texts = LocaleFile("en");
        bool texted = true;
        foreach (ResearchNode n in nodes)
        {
            texted &= texts.ContainsKey(n.NameKey) && texts.ContainsKey(n.WhatKey) && n.NameKey == "reallife_research_node_" + n.Id && n.WhatKey == "reallife_research_what_" + n.Id;
        }
        foreach (string key in ResearchCatalogue.ChannelKeys)
        {
            texted &= texts.ContainsKey(key);
        }
        foreach (string key in ResearchCatalogue.TreeKeys)
        {
            texted &= texts.ContainsKey(key);
        }
        Check(texted, "research catalogue: every technology has its name and its sentence in en.json, every channel and every tree its plain name");
        Check(ResearchCatalogue.Researches((int)FirmKind.Software) && ResearchCatalogue.Researches((int)FirmKind.AiLab) && ResearchCatalogue.Researches((int)FirmKind.Consultancy)
              && ResearchCatalogue.Researches((int)FirmKind.Security) && ResearchCatalogue.Researches((int)FirmKind.WebAgency) && !ResearchCatalogue.Researches((int)FirmKind.Design)
              && ResearchCatalogue.Researches((int)FirmKind.Games) && !ResearchCatalogue.Researches(-1) && !ResearchCatalogue.Researches(99)
              && ResearchCatalogue.TreeOf(ProductKind.Saas) == 1 && ResearchCatalogue.TreeOf(ProductKind.Model) == 4 && ResearchCatalogue.TreeOf(ProductKind.Game) == 5 && ResearchCatalogue.TreeOf(ProductKind.Count) == 0,
            "research catalogue: a software studio, an AI lab, a consultancy, a security firm and a web agency have a lab, a game studio has one of its own and a design studio none, each kind of product its tree");
        Check(ResearchCatalogue.GenerationId(1) == 190 && ResearchCatalogue.IsGeneration(490) && !ResearchCatalogue.IsGeneration(401) && !ResearchCatalogue.IsGeneration(90) && !ResearchCatalogue.IsGeneration(690)
              && ResearchCatalogue.GenerationRp(1, 1) == 3000 && ResearchCatalogue.GenerationRp(1, 2) == 3900 && ResearchCatalogue.GenerationRp(4, 1) == 4500 && ResearchCatalogue.GenerationRp(1, 20) > 430000
              && ResearchCatalogue.GenerationRp(1, 20) < 450000 && ResearchCatalogue.GenerationRp(1, 100000) > 0 && ResearchCatalogue.GenerationRp(1, 100000) <= ResearchCatalogue.GenerationMost * 2,
            "research catalogue: a tree's generations are numbered at its own 90, cost 3,000 points and a third more each time (generation 20 about 440,000), and never overflow");
    }

    // ---------------------------------------------------------------- 2. the points

    private static void ResearchPointsChecks()
    {
        // a table of firms against the formula, worked here by hand: engineers' points left after the contracts, the share, the roles' part, the kind, the review and how hard
        int[] engineers = { 0, 1, 4, 32, 160, 1923 };
        int[] shares = { 0, 1, 2, 3, 4 };
        bool formula = true, never = true;
        int rows = 0;
        foreach (int e in engineers)
        {
            foreach (int s in shares)
            {
                foreach (long crewMilli in new[] { 0L, 4800L })
                {
                    foreach (int kind in new[] { (int)FirmKind.Software, (int)FirmKind.AiLab, (int)FirmKind.Consultancy })
                    {
                        foreach (int review in new[] { 900, 1000, 1150 })
                        {
                            foreach (int hard in new[] { 900, 1000, 1300 })
                            {
                                int carry = 0;
                                long taken = ResearchRules.Divert(e, s, ref carry);
                                long viaRules = ResearchRules.IncomeMilli(taken, crewMilli, kind, review, hard, 0);
                                long by = (taken * 1000 + crewMilli) * ResearchCatalogue.KindBonus[kind] / 1000 * review / 1000 * hard / 1000;
                                formula &= viaRules == by && taken == (long)e * s * 100 / 1000 && carry == (int)((long)e * s * 100 % 1000);
                                never &= viaRules >= 0 && taken >= 0 && taken <= e;
                                rows++;
                            }
                        }
                    }
                }
            }
        }
        Check(formula && never && rows > 1000, "research points: a day's points are the engineers' share and the roles' part, times the kind's bonus, the review and how hard it is pushed, never below nothing ("
              + rows + " cases against the formula worked by hand)");
        int c0 = 0, plainKind = ResearchCatalogue.KindBonus[(int)FirmKind.Consultancy];
        Check(ResearchRules.IncomeMilli(32L * 2 * ResearchCatalogue.ShareStep / 1000, 0, (int)FirmKind.Consultancy, 1000, 1000, 0) == 6000L * plainKind / 1000 && ResearchRules.Divert(32, 2, ref c0) == 6 && c0 == 400
              && ResearchRules.IncomeMilli(6, 0, (int)FirmKind.Consultancy, 1000 + ResearchCatalogue.ReviewLift, 1000, 0) == 6000L * plainKind / 1000 * (1000 + ResearchCatalogue.ReviewLift) / 1000,
            "research points: a firm of four engineers (32 points) at a fifth earns six points and four tenths over the day, kept for the next, and a fortnightly review lifts it by a sixth");
        // a share read on the day: set to the most for one day and none the next gives one day of it, nothing is banked as a rate
        var lab = ResearchLab(0);
        lab.Share = 4;
        ResearchRules.Earn(lab, (int)FirmKind.Consultancy, 100, 0, 5, 0);
        long afterOne = lab.Bank * 1000 + lab.Frac;
        lab.Share = 0;
        for (int day = 6; day < 40; day++)
        {
            ResearchRules.Earn(lab, (int)FirmKind.Consultancy, 100, 0, day, 0);
        }
        Check(afterOne == ResearchRules.IncomeMilli(40, 0, (int)FirmKind.Consultancy, 1000, 1000, 0) && lab.Bank * 1000 + lab.Frac == afterOne,
            "research points: a share set to the most for one day takes that day's points and no more, and a rate is never banked (" + afterOne + " thousandths after one day and after thirty-four more)");
        // the bank over a thousand days is the sum of the days, to the thousandth: nothing lost in a fraction, the products lose exactly what the lab gets
        var steady = ResearchLab(0);
        steady.Share = 2;
        long sum = 0, tookTotal = 0;
        for (int day = 1; day <= 1000; day++)
        {
            LabToday t = ResearchRules.Earn(steady, (int)FirmKind.Consultancy, 32, 0, day, 0);
            sum += t.Milli;
            tookTotal += t.Diverted;
        }
        Check(steady.Bank * 1000 + steady.Frac == sum && tookTotal == 6400,
            "research points: a thousand days at a fifth of 32 points put into the bank every thousandth a day earned, and take exactly 6,400 points from the products (" + steady.Bank + " in the bank, " + tookTotal + " taken)");
        // a firm of one engineer on a tenth: eight points, 0.8 a day, four whole points in five days
        var tiny = ResearchLab(0);
        tiny.Share = 1;
        long tinyTook = 0;
        for (int day = 1; day <= 5; day++)
        {
            tinyTook += ResearchRules.Earn(tiny, (int)FirmKind.Consultancy, 8, 0, day, 0).Diverted;
        }
        Check(tinyTook == 4 && tiny.Bank * 1000 + tiny.Frac == 4L * plainKind, "research points: one engineer at a tenth takes four points in five days into the lab, not nothing for ever (" + tinyTook + " points, "
            + (tiny.Bank * 1000 + tiny.Frac) + " thousandths in the bank)");
        // nothing from no engineers, a lab with no share, an engineer count that is huge
        var none = ResearchLab(0);
        none.Share = 4;
        LabToday zero = ResearchRules.Earn(none, (int)FirmKind.Software, 0, 0, 3, 0), noShare = ResearchRules.Earn(ResearchLab(0), (int)FirmKind.Software, 5000, 0, 3, 0);
        int big = 0;
        long huge = ResearchRules.IncomeMilli(ResearchRules.Divert(1000000000L, 4, ref big), 4800, (int)FirmKind.AiLab, 1150, 1300, 500);
        Check(zero.Diverted == 0 && zero.Milli == 0 && none.Bank == 0 && none.Carry == 0 && noShare.Diverted == 0 && noShare.Milli == 0 && huge > 0 && huge < long.MaxValue / 2,
            "research points: a share on no engineers earns nothing, no share takes nothing, and a billion points do not overflow (" + huge + ")");
        // the roles' part: a scientist's lab weight, joined once
        var crew = new Crew();
        int seniors = 0;
        long faultWeighted = 0;
        FirmsRules.Join(ref crew, TalentCatalogue.Role(TalentCatalogue.ResearchScientist), 8, 480, false, 100, ref seniors, ref faultWeighted);
        FirmsRules.Join(ref crew, TalentCatalogue.Role(TalentCatalogue.MlEngineer), 8, 480, false, 100, ref seniors, ref faultWeighted);
        FirmsRules.Join(ref crew, TalentCatalogue.Role(TalentCatalogue.DataScientist), 8, 480, false, 100, ref seniors, ref faultWeighted);
        FirmsRules.Join(ref crew, TalentCatalogue.Role(TalentCatalogue.SoftwareEngineer), 8, 480, false, 100, ref seniors, ref faultWeighted);
        FirmsRules.Join(ref crew, TalentCatalogue.Role(TalentCatalogue.QaTester), 8, 480, false, 100, ref seniors, ref faultWeighted);
        Check(crew.Lab == 8 * 600 + 8 * 250 + 8 * 250 && crew.Engineering == 32 && crew.Testing == 8 && ResearchCatalogue.LabWeight(TalentCatalogue.SoftwareEngineer) == 0 && ResearchCatalogue.LabWeight(-1) == 0,
            "research points: a scientist puts 0.6 of a day's points into the lab, a machine learning engineer or a data scientist a quarter, others none, and every one's product points stay in the firm's engineering ("
            + crew.Lab + " thousandths)");
        Crew own = default(Crew), together = crew;
        own.Lab = 1200;
        OwnDeskRules.Add(ref together, in own);
        Crew slow = crew;
        FirmsRules.Connected(ref slow, 500);
        Check(together.Lab == crew.Lab + 1200 && slow.Lab == crew.Lab / 2 && slow.Engineering == crew.Engineering / 2,
            "research points: the owner's own lab points at a desk of theirs are added once, and a connection that gives half the work gives the lab half too");
        int[] bonus = ResearchCatalogue.KindBonus;
        Check(bonus.Length == (int)FirmKind.Count && bonus[(int)FirmKind.AiLab] > bonus[(int)FirmKind.Software] && bonus[(int)FirmKind.Software] == bonus[(int)FirmKind.Games]
              && bonus[(int)FirmKind.Software] > bonus[(int)FirmKind.Consultancy] && bonus[(int)FirmKind.Consultancy] == bonus[(int)FirmKind.Security] && bonus[(int)FirmKind.Security] == bonus[(int)FirmKind.WebAgency]
              && bonus[(int)FirmKind.WebAgency] == bonus[(int)FirmKind.Design] && bonus[(int)FirmKind.Design] == bonus[(int)FirmKind.Support] && bonus[(int)FirmKind.Consultancy] > 0,
            "research points: an AI lab researches best, a software studio and a game studio a little better than the rest (" + bonus[(int)FirmKind.AiLab] + ", " + bonus[(int)FirmKind.Software] + " and "
            + bonus[(int)FirmKind.Consultancy] + " thousandths of a point for each point of work)");
        // a holding's pooled labs add up to half the firm's own, never more, and nothing when there is none
        long own1 = ResearchRules.IncomeMilli(10, 0, (int)FirmKind.Consultancy, 1000, 1000, 0);
        Check(ResearchRules.IncomeMilli(10, 0, (int)FirmKind.Consultancy, 1000, 1000, 100) == own1 * 11 / 10 && ResearchRules.IncomeMilli(10, 0, (int)FirmKind.Consultancy, 1000, 1000, 9000) == own1 * 3 / 2
              && ResearchRules.IncomeMilli(10, 0, (int)FirmKind.Consultancy, 1000, 1000, -50) == own1,
            "research points: labs pooled by a holding add the thousandths asked, to half the firm's own at the most, and never take away");
        // the page's figure for a lab as it stands
        var page = ResearchLab(0);
        page.Share = 3;
        Check(ResearchRules.PerDayMilli(page, (int)FirmKind.Software, 100, 2400, 10, 0) == ResearchRules.IncomeMilli(30, 2400, (int)FirmKind.Software, ResearchRules.ReviewFactor(page, 10), 1000, 0)
              && ResearchRules.PerDayMilli(null, 0, 100, 0, 1, 0) == 0 && ResearchRules.SlowerBy(3) == 300 && ResearchRules.SlowerBy(9) == 400 && ResearchRules.SlowerBy(-1) == 0,
            "research points: what a page says a lab earns a day is what its day would earn, and what a share costs the products is its thousandths of their points");
    }

    // ---------------------------------------------------------------- 3. a quote and a project

    private static void ResearchQuoteChecks()
    {
        const int Rich = 2000000000;
        // each technology at each level, each pace and each target a lab can reach, against the price worked by hand
        bool prices = true;
        string wrong = string.Empty;
        int quotes = 0;
        foreach (ResearchNode n in ResearchCatalogue.Nodes)
        {
            for (int from = 0; from < n.Levels; from++)
            {
                for (int to = from + 1; to <= n.Levels; to++)
                {
                    for (int pace = 0; pace < ResearchCatalogue.Paces; pace++)
                    {
                        LabFirm lab = ResearchLab(Rich);
                        for (int k = 0; k + 1 < n.Needs.Length; k += 2)
                        {
                            lab.SetLevel(n.Needs[k], n.Needs[k + 1]);
                        }
                        lab.SetLevel(n.Id, from);
                        ResearchQuote q = ResearchRules.Quote(lab, n.Id, to, pace, 100, 100, long.MaxValue / 8, 1000);
                        long rp = 0;
                        int d = 0;
                        for (int level = from + 1; level <= to; level++)
                        {
                            rp += (long)ResearchCatalogue.RpBase[n.Tier - 1][level - 1] * ResearchCatalogue.BranchMult[n.Branch] / 1000 * ResearchCatalogue.TreeMult[n.Tree - 1] / 1000;
                            d += ResearchCatalogue.DaysBase[n.Tier - 1][level - 1];
                        }
                        rp = rp * (1000 - 50 * (to - from - 1)) / 1000;
                        long paid = (rp * ResearchCatalogue.PaceRp[pace] + 999) / 1000;
                        int days = Math.Max(pace == ResearchCatalogue.PaceRush ? 3 : 1, (int)(((long)d * ResearchCatalogue.PaceDays[pace] + 999) / 1000));
                        bool right = q.Ok && q.Rp == paid && q.Cents == rp * 1500 && q.Days == days && q.From == from && q.To == to && q.Node == n.Id;
                        prices &= right;
                        wrong = right || wrong.Length > 0 ? wrong : n.Id + " " + from + " to " + to + " pace " + pace + ": " + q.Why + ", " + q.Rp + " points (" + paid + "), " + q.Days + " days (" + days + "), " + q.Cents + " cents (" + rp * 1500 + ")";
                        quotes++;
                    }
                }
            }
        }
        Check(prices && quotes > 700, "research quote: every technology at every level, pace and target costs the points, the money and the days of the tables with 5 per cent off each level past the first ("
              + quotes + " quotes against the arithmetic worked by hand" + (wrong.Length > 0 ? "; first wrong: " + wrong : string.Empty) + ")");
        // the money never changes with the pace; the points and the days do, the rush at least three days
        LabFirm base1 = ResearchLab(Rich);
        ResearchQuote normal = ResearchRules.Quote(base1, 101, 1, 0, 1, 1, Rich, 1000), fast = ResearchRules.Quote(base1, 101, 1, 1, 1, 1, Rich, 1000), rush = ResearchRules.Quote(base1, 101, 1, 2, 1, 1, Rich, 1000);
        Check(normal.Cents == fast.Cents && fast.Cents == rush.Cents && normal.Rp == 150 && fast.Rp == 225 && rush.Rp == 375 && normal.Days == 7 && fast.Days == 5 && rush.Days == 3,
            "research quote: a faster pace buys days with points and never changes the money (150 points and 7 days, 225 and 5, 375 and 3)");
        // each refusal on its own input, and no other
        LabFirm good = ResearchLab(10000, 101, 1, 103, 1);
        ResearchQuote ok = ResearchRules.Quote(good, 102, 1, 0, 5, 15, 10000000, 1000);
        ResearchQuote none = ResearchRules.Quote(null, 102, 1, 0, 5, 15, 10000000, 1000);
        ResearchQuote unknown = ResearchRules.Quote(good, 999, 1, 0, 5, 15, 10000000, 1000);
        ResearchQuote top = ResearchRules.Quote(ResearchLab(10000, 101, 3), 101, 3, 0, 5, 15, 10000000, 1000);
        ResearchQuote locked = ResearchRules.Quote(ResearchLab(10000, 101, 1), 104, 1, 0, 5, 15, 10000000, 1000);
        LabFirm busy = ResearchLab(10000, 101, 1);
        ResearchRules.Start(busy, ResearchRules.Quote(busy, 102, 1, 0, 5, 40, 10000000, 1000), 5);
        ResearchQuote again = ResearchRules.Quote(busy, 102, 2, 0, 6, 40, 10000000, 1000);
        LabFirm full = ResearchLab(100000, 101, 1, 105, 1, 109, 1);
        ResearchRules.Start(full, ResearchRules.Quote(full, 102, 1, 0, 5, 1, 100000000, 1000), 5);
        ResearchQuote noBench = ResearchRules.Quote(full, 106, 1, 0, 6, 1, 100000000, 1000);
        ResearchQuote noPoints = ResearchRules.Quote(ResearchLab(100, 101, 1), 102, 1, 0, 5, 15, 10000000, 1000);
        ResearchQuote noCash = ResearchRules.Quote(good, 102, 1, 0, 5, 15, 100000, 1000);
        Check(ok.Ok && none.Why == ResearchWhy.NoLab && unknown.Why == ResearchWhy.Unknown && top.Why == ResearchWhy.Top && locked.Why == ResearchWhy.Locked && locked.Need == 102 && locked.NeedLevel == 2
              && again.Why == ResearchWhy.Busy && noBench.Why == ResearchWhy.NoBench && noBench.FreeDay == 5 + 14
              && noPoints.Why == ResearchWhy.NoPoints && noPoints.Short == 350 - 100 && noCash.Why == ResearchWhy.NoCash && noCash.Short == 350 * 1500 - 100000,
            "research quote: each reason a project cannot start is raised on its own input: no lab, no such technology, the top, a prerequisite (and which), a project on it, no bench (and the day), too few points (and how many), too little money (and how much)");
        Check(noPoints.Rp == 350 && noPoints.Cents == 350 * 1500 && noCash.Days == 14 && locked.Rp == 750 && locked.Days == 21 && noBench.Rp > 0 && none.Why != ResearchWhy.None && !none.Ok,
            "research quote: a refused quote still carries its price, so a page shows the price beside the reason");
        // a quote changes nothing
        LabFirm same = ResearchLab(5000, 101, 2);
        long bank = same.Bank;
        int nodes = same.Nodes.Count, projects = same.Projects.Count;
        for (int i = 0; i < 20; i++)
        {
            ResearchRules.Quote(same, 102, 3, i % 3, 10 + i, 20, 1000000, 1000);
        }
        Check(same.Bank == bank && same.Nodes.Count == nodes && same.Projects.Count == projects && same.Spent[0] == 0, "research quote: asking for a price changes nothing");
        // starting takes exactly the quote; the project ends on its day, not before; the level is raised once; the bench is free again
        LabFirm run = ResearchLab(3000, 101, 1);
        ResearchQuote q1 = ResearchRules.Quote(run, 102, 2, 1, 30, 1, 100000000, 1000);
        ResearchProject p1 = ResearchRules.Start(run, q1, 30);
        var done = new List<ResearchDone>();
        int endsBefore = ResearchRules.Finish(run, p1.Done - 1, done);
        int levelBefore = run.LevelOf(102);
        int endsOn = ResearchRules.Finish(run, p1.Done, done);
        int endsTwice = ResearchRules.Finish(run, p1.Done + 5, done);
        Check(q1.Ok && p1 != null && run.Bank == 3000 - q1.Rp && run.Spent[0] == q1.Rp && p1.Rp == q1.Rp && p1.Cents == q1.Cents && p1.Done == 30 + q1.Days && p1.From == 0 && p1.To == 2
              && endsBefore == 0 && levelBefore == 0 && endsOn == 1 && run.LevelOf(102) == 2 && endsTwice == 0 && run.Projects.Count == 0 && done.Count == 1 && done[0].Id == 102 && done[0].To == 2,
            "research project: starting takes exactly what the quote said, the technology is the firm's on the day it ends and not before, once, and the bench is free again");
        Check(ResearchRules.Start(run, ResearchRules.Quote(run, 102, 3, 0, 40, 1, 0, 1000), 40) == null && ResearchRules.Start(null, q1, 1) == null && run.Projects.Count == 0,
            "research project: a quote that is refused starts nothing");
        // the benches: one, and one more for each fifteen professionals, four at the most
        Check(ResearchRules.Slots(0) == 1 && ResearchRules.Slots(14) == 1 && ResearchRules.Slots(15) == 2 && ResearchRules.Slots(29) == 2 && ResearchRules.Slots(30) == 3 && ResearchRules.Slots(45) == 4
              && ResearchRules.Slots(1000000) == 4 && ResearchRules.Slots(-5) == 1, "research project: a bench for the firm and one for each fifteen professionals, four at the most");
        // money at the city's price level: the same quote at 1,000 and 2,500
        ResearchQuote dear = ResearchRules.Quote(good, 102, 1, 0, 5, 15, long.MaxValue / 8, 2500);
        Check(dear.Cents == ok.Cents && dear.Pay(1000) == ok.Cents && dear.Pay(2500) == ok.Cents * 5 / 2 && dear.Pay(0) == ok.Cents,
            "research quote: the money is written at the start's prices and paid at the city's (" + dear.Pay(2500) + " cents at 2,500 against " + ok.Cents + " at 1,000)");
        // a firm closed mid-project drops it, with no refund (the file keeps nothing of it)
        var file = new ResearchFile();
        LabFirm closing = ResearchLab(2000, 101, 1);
        closing.Place = "closing";
        file.Labs.Add(closing);
        ResearchRules.Start(closing, ResearchRules.Quote(closing, 102, 1, 0, 5, 1, 100000000, 1000), 5);
        int gone = file.Prune(place => place != "closing");
        Check(gone == 1 && file.Labs.Count == 0 && file.LabAt("closing") == null && file.Prune(null) == 0, "research project: a firm that closes loses its lab with its projects and gets nothing back");
        // a generation: only when the tree is done, one at a time, the generation reached in To, dearer each time
        LabFirm trunk = ResearchTreeDone(1, 100000);
        ResearchQuote g1 = ResearchRules.Quote(trunk, 190, 99, 0, 1, 1, long.MaxValue / 8, 1000), early = ResearchRules.Quote(ResearchLab(100000, 101, 3), 190, 1, 0, 1, 1, long.MaxValue / 8, 1000);
        ResearchProject gp = ResearchRules.Start(trunk, g1, 1);
        var gdone = new List<ResearchDone>();
        ResearchRules.Finish(trunk, gp.Done, gdone);
        ResearchQuote g2 = ResearchRules.Quote(trunk, 190, 1, 0, 40, 1, long.MaxValue / 8, 1000);
        Check(g1.Ok && g1.From == 0 && g1.To == 1 && g1.Rp == 3000 && g1.Days == 30 && trunk.Gen[0] == 1 && g2.From == 1 && g2.To == 2 && g2.Rp == 3900 && early.Why == ResearchWhy.Locked && early.Need == 102
              && gdone.Count == 1 && gdone[0].Id == 190 && ResearchRules.Quote(trunk, 690, 1, 0, 1, 1, 1, 1000).Why == ResearchWhy.Unknown && ResearchRules.Quote(trunk, 590, 1, 0, 1, 1, long.MaxValue / 8, 1000).Why == ResearchWhy.Locked
              && ResearchRules.Quote(ResearchTreeDone(5, 100000), 590, 1, 0, 1, 1, long.MaxValue / 8, 1000).Rp == 3900,
            "research project: a tree's generations begin when every technology of it is at its top, one at a time, each dearer, the studio's tree's after its own twelve and a tree that is not there none");
    }

    // ---------------------------------------------------------------- 6. the appeal's curve

    private static void ResearchCurveChecks()
    {
        bool monotone = true, under = true;
        int last = -1;
        for (long raw = 0; raw <= 3000; raw++)
        {
            int lifted = SectorRules.Lift(raw, ResearchCatalogue.AppealHalf, ResearchCatalogue.AppealGain);
            monotone &= lifted >= last;
            under &= lifted < ResearchCatalogue.AppealGain;
            last = lifted;
        }
        under &= SectorRules.Lift(1000000, ResearchCatalogue.AppealHalf, ResearchCatalogue.AppealGain) < ResearchCatalogue.AppealGain && SectorRules.Lift(long.MaxValue / 1000, ResearchCatalogue.AppealHalf, ResearchCatalogue.AppealGain) <= ResearchCatalogue.AppealGain;
        Check(monotone && under && SectorRules.Lift(10, 500, 500) >= 9 && SectorRules.Lift(10, 500, 500) <= 10 && SectorRules.Lift(0, 500, 500) == 0,
            "research appeal: the curve only rises, runs at slope one from nothing (10 raw is 9) and never reaches 500, whatever the sum");
        LabFirm whole = ResearchTreeDone(1);
        ResearchEffect e = ResearchRules.EffectOf(whole, 1);
        int raw245 = 0;
        foreach (ResearchNode n in ResearchCatalogue.Nodes)
        {
            foreach (NodeEffect x in n.Effects)
            {
                raw245 += n.Tree == 1 && x.Channel == ResearchChannel.Appeal ? x.At(n.Levels) : 0;
            }
        }
        Check(raw245 > 100 && e.Appeal == SectorRules.Lift(raw245, ResearchCatalogue.AppealHalf, ResearchCatalogue.AppealGain) && e.Appeal < raw245 && e.Appeal > raw245 / 2 && e.Appeal < ResearchCatalogue.AppealGain,
            "research appeal: a whole Service tree adds " + raw245 + " raw and " + e.Appeal + " after the curve, which is the curve's figure and under the sum");
        LabFirm many = ResearchTreeDone(1);
        many.Gen[0] = 10;
        ResearchEffect g10 = ResearchRules.EffectOf(many, 1);
        many.Gen[0] = 1000000;
        ResearchEffect g6 = ResearchRules.EffectOf(many, 1);
        Check(g10.Appeal > e.Appeal && g10.Pace == e.Pace + 100 && g6.Appeal < 500 && g6.Appeal > g10.Appeal && ResearchRules.EffectOf(ResearchLab(0), 1).Any == false,
            "research appeal: each generation adds ten of pace and five of raw appeal, which goes through the same curve and stays under the top (generation 10: " + g10.Appeal + ", a millionth: " + g6.Appeal + ")");
        // the other trees' totals come out under the curve too
        bool all = true;
        string tops = string.Empty;
        for (int tree = 1; tree <= 4; tree++)
        {
            ResearchEffect t = ResearchRules.EffectOf(ResearchTreeDone(tree), tree);
            all &= t.Appeal > 10 && t.Appeal < ResearchCatalogue.AppealGain;
            tops += (tops.Length > 0 ? ", " : string.Empty) + t.Appeal;
        }
        Check(all, "research appeal: every tree at its top is worth some appeal after the curve, and under its 500 (" + tops + ")");
    }
}
