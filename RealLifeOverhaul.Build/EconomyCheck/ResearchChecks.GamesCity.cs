using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The city's answer to the labs (the design's 4.6): what the review's third question does, how the rivals learn from the player's lead, the rival studios' research counted into their
// releases, the sources by text and the ways of getting something for nothing, each closed.
internal static partial class Program
{
    // ---------------------------------------------------------------- the review's third question

    private static void ResearchPublishChecks()
    {
        Check(ResearchRules.PublishOfDesk(0) == ResearchRules.Publish && ResearchRules.PublishOfDesk(1) == ResearchRules.Patent && ResearchRules.PublishOfDesk(2) == ResearchRules.KeepInHouse
              && ResearchRules.PublishOfDesk(-1) == ResearchRules.KeepInHouse && ResearchRules.PublishOfDesk(9) == ResearchRules.KeepInHouse && ResearchRules.KeepInHouse == 0,
            "research publish: the desk's answers are publish, patent and keep it in house, and an answer out of range keeps it in house, which is what a lab never reviewed does");
        Check(ResearchRules.LearnShare(ResearchRules.KeepInHouse) == 100 && ResearchRules.LearnShare(ResearchRules.Publish) == 200 && ResearchRules.LearnShare(ResearchRules.Patent) == 30
              && ResearchRules.LearnShare(ResearchRules.Publish) >= 2 * ResearchRules.LearnShare(ResearchRules.Patent) && ResearchRules.LearnShare(-5) == 100,
            "research publish: the rivals close a tenth of the gap each time if the work is kept in house, a fifth if it is published and 3 per cent if it is patented");
        LabFirm lab = ResearchLab(0);
        Check(ResearchRules.PatentFee(lab) == 0 && ResearchRules.PatentFee(null) == 0, "research publish: a patent costs nothing before a first project");
        lab.LastRp = 1000;
        Check(ResearchRules.PatentFee(lab) == 1000L * 300 / 1000 * ResearchCatalogue.CentsPerRp && ResearchRules.PatentFee(lab) == 450000, "research publish: a patent costs 30 per cent of the points of the last project in money, $4,500 on 1,000 points");
        // a project begun is the last one a patent is charged on; one that ends is new work to publish
        LabFirm run = ResearchLab(5000);
        ResearchQuote q = ResearchRules.Quote(run, 101, 1, 0, 10, 5, long.MaxValue / 8, 1000);
        ResearchRules.Start(run, q, 10);
        Check(run.LastRp == 150 && run.Fresh == 0, "research publish: beginning a project sets what a patent is charged on and ending it is what there is to publish (" + run.LastRp + ")");
        var done = new List<ResearchDone>();
        ResearchRules.Finish(run, 10 + q.Days, done);
        Check(run.Fresh == 1 && done.Count == 1 && run.LevelOf(101) == 1, "research publish: a project that ends is a piece of new work");
        // publishing gives the firm's name once for new work; patenting and keeping give none and publishing again with nothing new gives none
        var firm = new Firm { Place = "p", Reputation = 700 };
        int gained = ResearchRules.SetPublish(run, firm, ResearchRules.Publish);
        int again = ResearchRules.SetPublish(run, firm, ResearchRules.Publish);
        Check(gained == 20 && again == 0 && firm.Reputation == 720 && run.Publish == ResearchRules.Publish && run.Fresh == 0,
            "research publish: publishing gives the firm's name 20 thousandths once for work finished since the last time, and publishing again with nothing new gives nothing (" + gained + ", then " + again + ")");
        run.Fresh = 3;
        int patent = ResearchRules.SetPublish(run, firm, ResearchRules.Patent);
        run.Fresh = 2;
        int keep = ResearchRules.SetPublish(run, firm, ResearchRules.KeepInHouse);
        Check(patent == 0 && keep == 0 && run.Publish == ResearchRules.KeepInHouse && run.Fresh == 2 && firm.Reputation == 720,
            "research publish: a patent or keeping the work in house gives no name, a patent uses up the new work and keeping it does not");
        firm.Reputation = 995;
        run.Fresh = 1;
        Check(ResearchRules.SetPublish(run, firm, ResearchRules.Publish) == 5 && firm.Reputation == 1000 && ResearchRules.SetPublish(null, firm, 1) == 0 && ResearchRules.SetPublish(run, null, 1) == 0 && run.Publish == 1,
            "research publish: the name never passes its top, and with no lab or no firm nothing happens");
        run.Publish = 9;
        ResearchRules.SetPublish(run, firm, 9);
        Check(run.Publish == ResearchRules.PublishChoices - 1, "research publish: an answer past the last is the last");
        // the three new fields are in the save, and an older line reads them as they start
        ResearchFile file = ResearchRichFile();
        string text = ResearchStore.Write(file);
        ResearchFile back = ResearchStore.Read(text, out _);
        ResearchFile older = ResearchStore.Read(ResearchEdit(text, 'f', r => string.Join("|", new List<string>(r.Split('|')).GetRange(0, 23))), out _);
        Check(back.FirstDay == 55 && back.Labs[1].Publish == 1 && back.Labs[2].Publish == 2 && back.Labs[1].LastRp == 4501 && back.Labs[2].Fresh == 4 && older.FirstDay == 55 && older.Labs[1].Publish == 0 && older.Labs[1].LastRp == 0
              && older.Labs[1].Fresh == 0 && older.Labs[1].Carry == file.Labs[1].Carry,
            "research publish: what a lab does with its work, the last project's points, the new work and the labs' first day are saved, and a line from before them reads them as nothing");
    }

    // ---------------------------------------------------------------- the rivals learn

    // A file of rivals with their labs at a number each, the player's lab having spent so much on the Service tree.
    private static SectorFile LearnWorld(long spent, int publish, out ResearchFile file, long lab = 0)
    {
        SectorFile f = SectorFresh(7);
        for (int i = 0; i < f.Rivals.Count; i++)
        {
            f.Rivals[i].Lab = lab;
        }
        file = new ResearchFile();
        var l = new LabFirm { Place = "lab", Publish = publish };
        l.Spent[0] = spent;
        file.Labs.Add(l);
        return f;
    }

    // The first rival of a company, in the Service tree's markets, that is not the company given (-1: any).
    private static RivalProduct ServiceRival(SectorFile f, int not)
    {
        foreach (RivalProduct r in f.Rivals)
        {
            if (r.Company >= 0 && r.Company != not && ResearchRules.TreeOfMarket(r.Market) == (int)ResearchTree.Service)
            {
                return r;
            }
        }
        return null;
    }

    private static void ResearchLearnChecks()
    {
        RivalProduct Service(SectorFile f) => ServiceRival(f, -1);
        var notes = new List<RivalNote>();
        // a rival behind the lead closes a tenth of the gap on the thirtieth day, a fifth if the work is published, 3 per cent if patented
        long Close(int publish, int day = 30, long lab = 0)
        {
            SectorFile f = LearnWorld(4000, publish, out ResearchFile file, lab);
            ResearchRules.Learn(f, file, day, null);
            return Service(f).Lab - lab;
        }
        long keep = Close(ResearchRules.KeepInHouse), publish = Close(ResearchRules.Publish), patent = Close(ResearchRules.Patent);
        Check(keep == 4000L * 1000 * 100 / 1000 && publish == 2 * keep && patent == 4000L * 1000 * 30 / 1000 && patent < keep,
            "research learn: a rival behind the player's lab closes a tenth of the gap every thirtieth day, a fifth if the lab publishes and 3 per cent if it patents (" + keep + ", " + publish + " and " + patent + " thousandths of a point)");
        Check(Close(0, 29) == 0 && Close(0, 31) == 0 && Close(0, 0) == 0 && Close(0, 60) == keep && Close(0, 3000) == keep, "research learn: the rivals learn on the thirtieth day and every thirtieth after it, and on no other");
        // never lowers, never in its grace, nothing for a rival ahead, never past the end of its plan
        Check(Close(0, 30, 5000000L) == 0 && Close(0, 30, 4000000L) == 0, "research learn: a rival that is level with or ahead of the player's lab is not touched, and a lab is never lowered");
        SectorFile grace = LearnWorld(4000, 0, out ResearchFile gf, -300000);
        Check(ResearchRules.Learn(grace, gf, 30, null) == 0 && Service(grace).Lab == -300000, "research learn: a rival still in the grace of its first half year learns nothing");
        SectorFile big = LearnWorld(900000000L, ResearchRules.Publish, out ResearchFile bf);
        RivalProduct r = Service(big);
        RivalPlan plan = ResearchRules.PlanOf(ResearchRules.StyleOf(r), ResearchRules.TreeOfMarket(r.Market));
        ResearchRules.Learn(big, bf, 30, null);
        Check(r.Lab == plan.Total[plan.Count - 1] * 1000 && ResearchRules.Held(r) == plan.Count && ResearchRules.RivalEdge(r).Appeal <= 100,
            "research learn: a rival is never taken past the end of its plan, whatever the player has spent (" + r.Lab + " thousandths, " + ResearchRules.Held(r) + " steps)");
        ResearchRules.Learn(big, bf, 60, null);
        Check(r.Lab == plan.Total[plan.Count - 1] * 1000, "research learn: and asking again changes nothing once it is there");
        // a step crossed is noted, with the day's other news
        SectorFile step = LearnWorld(900000000L, 0, out ResearchFile sf, 0);
        notes.Clear();
        ResearchRules.Learn(step, sf, 30, notes);
        bool noted = notes.Count > 0;
        for (int i = 0; i < notes.Count; i++)
        {
            noted &= notes[i].Kind == SectorRules.NoteResearched && notes[i].Detail >= 0 && step.Rivals[notes[i].Rival].Lab > 0 && notes[i].Detail == ResearchRules.Held(step.Rivals[notes[i].Rival]) - 1;
        }
        Check(noted, "research learn: each rival that crosses a step of its plan by learning is noted for the paper, as one that earned it is (" + notes.Count + " rivals)");
        // only the tree the player has spent on: a rival of another tree learns nothing
        SectorFile world = LearnWorld(4000, 0, out ResearchFile wf);
        ResearchRules.Learn(world, wf, 30, null);
        bool trees = true;
        int moved = 0;
        foreach (RivalProduct x in world.Rivals)
        {
            bool service = ResearchRules.TreeOfMarket(x.Market) == (int)ResearchTree.Service;
            trees &= service ? x.Lab == 400000 : x.Lab == 0;
            moved += x.Lab != 0 ? 1 : 0;
        }
        Check(trees && moved > 3, "research learn: a rival learns only from what the player has spent on its own tree (" + moved + " rivals)");
        // a partner's rival learns nothing from that firm, the others learn
        SectorFile pw = LearnWorld(4000, 0, out ResearchFile pf);
        int partner = ServiceRival(pw, -1).Company;
        int learned = ResearchRules.Learn(pw, pf, 30, null, (rival, place) => rival.Company == partner && place == "lab");
        bool partnered = true;
        foreach (RivalProduct x in pw.Rivals)
        {
            partnered &= x.Company == partner && ResearchRules.TreeOfMarket(x.Market) == (int)ResearchTree.Service ? x.Lab == 0 : true;
        }
        Check(partnered && learned > 0 && ServiceRival(pw, -1).Lab == 0 && ServiceRival(pw, partner).Lab == 400000,
            "research learn: a rival partnered with the player's firm does not learn from it, and the others do");
        // the best lab leads, and two firms with the same spending are one lead
        SectorFile two = LearnWorld(1000, 0, out ResearchFile tf);
        var second = new LabFirm { Place = "other", Publish = ResearchRules.Publish };
        second.Spent[0] = 3000;
        tf.Labs.Add(second);
        ResearchRules.Learn(two, tf, 30, null);
        Check(Service(two).Lab == 3000L * 1000 * 200 / 1000, "research learn: the rival learns from the lab that has spent most on its tree, by what that lab does with its work");
        // the same on every machine: twice, and on a second thread
        long Sum(SectorFile f)
        {
            long s = 0;
            foreach (RivalProduct x in f.Rivals)
            {
                s = s * 31 + x.Lab;
            }
            return s;
        }
        SectorFile a1 = LearnWorld(4321, 1, out ResearchFile af), a2 = LearnWorld(4321, 1, out ResearchFile bf2), a3 = null;
        ResearchRules.Learn(a1, af, 90, null);
        ResearchRules.Learn(a2, bf2, 90, null);
        var thread = new System.Threading.Thread(() =>
        {
            a3 = LearnWorld(4321, 1, out ResearchFile cf);
            ResearchRules.Learn(a3, cf, 90, null);
        });
        thread.Start();
        thread.Join();
        Check(Sum(a1) == Sum(a2) && Sum(a1) == Sum(a3) && Sum(a1) != 0 && ResearchRules.Learn(null, af, 30, null) == 0 && ResearchRules.Learn(a1, null, 30, null) == 0,
            "research learn: it is the same twice and on a second thread, a division of the numbers the files hold, and it asks for nothing it is not given");
        // a guest applies the host's record and holds the same labs, so the same steps
        SectorFile host = LearnWorld(4321, 1, out ResearchFile hf);
        ResearchRules.Learn(host, hf, 30, null);
        string shared = SectorShare.Write(host);
        SectorFile guest = SectorFresh(7);
        SectorShare.Apply(guest, shared);
        bool same = guest.Rivals.Count == host.Rivals.Count;
        for (int i = 0; same && i < host.Rivals.Count; i++)
        {
            same &= guest.Rivals[i].Lab == host.Rivals[i].Lab && ResearchRules.Held(guest.Rivals[i]) == ResearchRules.Held(host.Rivals[i]) && ResearchRules.RivalEdge(guest.Rivals[i]).Appeal == ResearchRules.RivalEdge(host.Rivals[i]).Appeal;
        }
        Check(same, "research learn: what the rivals learned goes to a guest in the rival record and gives the same steps and the same edge");
        // sixty four rivals and forty labs (forty firms of sixteen products, as the joined branch allows): a pass costs under half a millisecond
        SectorFile many = LearnWorld(5000, 1, out ResearchFile mf);
        for (int i = 1; i < 40; i++)
        {
            var l = new LabFirm { Place = "lab" + i, Publish = i % 3 };
            l.Spent[0] = 100 * i;
            mf.Labs.Add(l);
        }
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < 200; i++)
        {
            for (int k = 0; k < many.Rivals.Count; k++)
            {
                many.Rivals[k].Lab = 0;
            }
            ResearchRules.Learn(many, mf, 30, null);
        }
        double each = watch.Elapsed.TotalMilliseconds / 200;
        Check(each < 0.5, "research learn: a pass of " + many.Rivals.Count + " rivals over " + mf.Labs.Count + " labs takes " + each.ToString("0.000") + " ms, under half a millisecond (once in thirty days)");
    }

    // ---------------------------------------------------------------- the rival studios

    private static void ResearchStudioEdgeChecks()
    {
        bool table = ResearchRules.StudioEdge(0, 1000, 0) == 0 && ResearchRules.StudioEdge(0, 1000, -1) == 0 && ResearchRules.StudioEdge(0, 100, 100) == 0 && ResearchRules.StudioEdge(0, 50, 100) == 0;
        table &= ResearchRules.StudioEdge(0, 100 + 399, 100) == 0 && ResearchRules.StudioEdge(0, 100 + 400, 100) == 1 && ResearchRules.StudioEdge(1, 100 + 300, 100) == 1 && ResearchRules.StudioEdge(2, 100 + 200, 100) == 1
                 && ResearchRules.StudioEdge(2, 100 + 1199, 100) == 5 && ResearchRules.StudioEdge(2, 100 + 1200, 100) == 6 && ResearchRules.StudioEdge(2, 100 + 100000, 100) == 6 && ResearchRules.StudioEdgeMost == 6
                 && ResearchRules.StudioEdge(0, 100 + 100000, 100) == ResearchRules.StudioEdgeMost && ResearchRules.StudioEdge(9, 100 + 600, 100) == 3 && ResearchRules.StudioEdge(-3, 100 + 400, 100) == 1;
        Check(table, "research studios: a rival studio's research gives one point of quality for each 400, 300 or 200 days since the labs began by its scope, never more than six, none before the first day");
        bool monotone = true;
        for (int s = 0; s < 3; s++)
        {
            int last = 0;
            for (int day = 1; day < 5000; day += 7)
            {
                int e = ResearchRules.StudioEdge(s, day, 1);
                monotone &= e >= last && e <= ResearchRules.StudioEdgeMost;
                last = e;
            }
        }
        Check(monotone, "research studios: the edge only rises with the days, in every scope");
        // a release: the same seed, with the labs counted and without
        var plain = new StudioFile { Seed = 11, FirstDay = 0, YearDays = 365 };
        var counted = new StudioFile { Seed = 11, FirstDay = 0, YearDays = 365, EdgeFrom = 1 };
        bool never = true, rises = true, sameGame = true;
        int higher = 0;
        for (int s = 0; s < StudioCatalogue.RivalNames.Length; s++)
        {
            RivalGame a = StudioRules.RivalRelease(plain, s, 3000), b = StudioRules.RivalRelease(counted, s, 3000), c = StudioRules.RivalRelease(new StudioFile { Seed = 11, YearDays = 365, EdgeFrom = -1 }, s, 3000);
            never &= a.Score == c.Score && a.Genre == c.Genre && a.Units == c.Units;
            rises &= b.Score >= a.Score && b.Score <= 100;
            higher += b.Score > a.Score ? 1 : 0;
            sameGame &= a.Genre == b.Genre && a.Platforms == b.Platforms && a.Scope == b.Scope;
            plain.NextRival = 1;
            counted.NextRival = 1;
        }
        Check(never && rises && sameGame && higher >= 4, "research studios: with the labs counted a rival studio's release scores higher or the same, never past 100, the same game in other respects (" + higher + " of " + StudioCatalogue.RivalNames.Length + " score higher); uncounted it is the release it was");
        var guestFile = new StudioFile { Seed = 11, FirstDay = 0, YearDays = 365, EdgeFrom = 1 };
        Check(StudioRules.RivalRelease(guestFile, 2, 3000).Score == StudioRules.RivalRelease(new StudioFile { Seed = 11, YearDays = 365, EdgeFrom = 1 }, 2, 3000).Score,
            "research studios: a release is a function of the numbers the file holds, the same on a guest's machine as on the host's");
    }

    // ---------------------------------------------------------------- the exploits, and the cost of research to a studio

    private static void ResearchGameExploitChecks()
    {
        // the research share is paid for by the games: the engineers it takes are not building, whatever the engine takes first
        Check(ResearchRules.StudioCut(0, 0) == 0 && ResearchRules.StudioCut(300, 0) == 300 && ResearchRules.StudioCut(0, 2) == 200 && ResearchRules.StudioCut(500, 2) == 600 && ResearchRules.StudioCut(1000, 4) == 1000
              && ResearchRules.StudioCut(0, 4) == 400 && ResearchRules.StudioCut(0, 99) == 400 && ResearchRules.StudioCut(0, -3) == 0 && ResearchRules.StudioCut(5000, 1) == 1000,
            "research exploits: a studio's research share takes its part of the engineers the engine has left and never more than all of them, and the engine's own share is not lessened");
        var crew = new StudioCrew { Engineering = 400, CraftEngineering = 60 };
        int cut = ResearchRules.StudioCut(0, 3);
        Check(crew.Engineering * (1000 - cut) / 1000 == 280, "research exploits: with three tenths of its engineers on research a studio's crew builds with seven tenths of its engineering points (" + crew.Engineering * (1000 - cut) / 1000 + " of 400)");
        // a game that is out cannot be cut in work after the fact: the work of a game is its own, the lab's cut only reaches the next greenlight
        var draft = new GameDraft { Place = StudioPlace, Budget = 3, Price = 2 };
        GameDev g = StudioRules.Greenlight(draft, 1, null, false, 5, -35);
        long was = g.Work;
        g.Edge = new ResearchEffect { WorkCut = -900, CraftEng = 5000 };
        StudioRules.Build(g, Crew(5, 2, 1, 1, 60), 1000, 6);
        Check(g.Work == was && was < StudioRules.WorkFor(StudioRules.BudgetAt(3), StudioRules.AsPlanned, false), "research exploits: a technology learned after a greenlight, or one set on a game that is being built, never changes the work it was begun with");
        // publishing again and again with no new work gives the name nothing, and a patent chosen again is paid again
        LabFirm lab = ResearchLab(0);
        lab.LastRp = 600;
        var firm = new Firm { Place = "p", Reputation = 100 };
        int total = 0;
        for (int i = 0; i < 50; i++)
        {
            total += ResearchRules.SetPublish(lab, firm, ResearchRules.Publish);
        }
        lab.Fresh = 1;
        total += ResearchRules.SetPublish(lab, firm, ResearchRules.Publish);
        Check(total == 20 && firm.Reputation == 120 && ResearchRules.PatentFee(lab) == 270000, "research exploits: publishing fifty times with nothing new gives the firm's name nothing, and the next piece of new work gives it 20 thousandths once (" + total + ")");
        // the rivals cannot be pushed past their plan by spending more, nor can one lab's points be counted twice for two firms of one place
        SectorFile f = LearnWorld(2000000000L, ResearchRules.Publish, out ResearchFile file);
        for (int day = 30; day <= 3000; day += 30)
        {
            ResearchRules.Learn(f, file, day, null);
        }
        bool capped = true;
        foreach (RivalProduct r in f.Rivals)
        {
            RivalPlan plan = ResearchRules.PlanOf(ResearchRules.StyleOf(r), ResearchRules.TreeOfMarket(r.Market));
            capped &= plan.Count == 0 || r.Lab <= plan.Total[plan.Count - 1] * 1000;
        }
        Check(capped, "research exploits: a hundred rounds of learning from a lab that spent two billion points never take a rival past the end of its plan");
        // the part is the studio's own: a lab that is not a studio's has no Game tree to buy, and a studio's has none of the other four
        Check(ResearchCatalogue.MakesTree((int)FirmKind.Games, 5) && !ResearchCatalogue.MakesTree((int)FirmKind.Games, 1) && !ResearchCatalogue.MakesTree((int)FirmKind.Software, 5) && ResearchCatalogue.MakesTree((int)FirmKind.Software, 3)
              && ResearchCatalogue.MakesTree((int)FirmKind.AiLab, 4) && !ResearchCatalogue.MakesTree((int)FirmKind.AiLab, 1) && !ResearchCatalogue.MakesTree((int)FirmKind.Design, 1) && !ResearchCatalogue.MakesTree(99, 1) && !ResearchCatalogue.MakesTree(0, 0)
              && ResearchRules.EffectOf(ResearchLab(0, 101, 3), (int)ResearchTree.Game).Any == false && !ResearchRules.EffectOf(ResearchLab(0, 501, 3), (int)ResearchTree.Service).Any,
            "research exploits: a firm researches only the trees of the products it makes, and a technology of one tree does nothing to the products of another");
        Check(ResearchSrc(@"Tech\TechDirector.Research.cs").Contains("!ResearchCatalogue.MakesTree(firm.File.Kind, ResearchCatalogue.TreeOfNode(node))"), "research exploits: a project is quoted and accepted only for a tree the firm makes products of");
    }

    // ---------------------------------------------------------------- the sources

    private static void ResearchGameSourceChecks()
    {
        string sales = ResearchSrc(@"Tech\Studio\StudioRules.Sales.cs"), rules = ResearchSrc(@"Tech\Studio\StudioRules.cs"), rivals = ResearchSrc(@"Tech\Studio\StudioRules.Rivals.cs");
        string studio = ResearchSrc(@"Tech\TechDirector.Studio.cs"), desk = ResearchSrc(@"Tech\TechDirector.StudioDesk.cs"), games = ResearchSrc(@"Tech\TechDirector.ResearchGames.cs");
        string director = ResearchSrc(@"Tech\TechDirector.Research.cs"), sector = ResearchSrc(@"Tech\TechDirector.Sector.cs"), views = ResearchSrc(@"Tech\Studio\StudioViews.cs");
        var readers = new Dictionary<ResearchChannel, bool>
        {
            { ResearchChannel.CraftEng, ResearchSrc(@"Tech\Research\ResearchRules.Games.cs").Contains("Craft(ref c.CraftEngineering, ref c.ExtraEngineering, edge.CraftEng);") && studio.Contains("ResearchRules.StudioCrewOf(c, edge)") },
            { ResearchChannel.CraftDesign, ResearchSrc(@"Tech\Research\ResearchRules.Games.cs").Contains("Craft(ref c.CraftDesign, ref c.ExtraDesign, edge.CraftDesign);") },
            { ResearchChannel.CraftProduct, ResearchSrc(@"Tech\Research\ResearchRules.Games.cs").Contains("Craft(ref c.CraftProduct, ref c.ExtraProduct, edge.CraftProduct);") },
            { ResearchChannel.WorkCut, rules.Contains("work = ResearchRules.CutWork(work, workCut);") && desk.Contains("ResearchWorkCut(place)") && games.Contains(".WorkCut") },
            { ResearchChannel.Servers, sales.Contains("ResearchEffect.Scale(ScaleRules.Servers(g.Active) / 30, g.Edge.Servers)") },
            { ResearchChannel.Piracy, sales.Contains("ResearchEffect.Scale(share, g.Edge.Piracy)") },
            { ResearchChannel.Tail, sales.Contains("life = ResearchEffect.Scale(life, g.Edge.Tail);") },
            { ResearchChannel.Hype, rules.Contains("ResearchEffect.Scale(by, g.Edge.Hype)") },
            { ResearchChannel.SalesAppeal, sales.Contains("ResearchEffect.Scale(AppealOf(score, 0), g.Edge.SalesAppeal)") },
            { ResearchChannel.Audience, sales.Contains("ResearchEffect.Scale(units, g.Edge.Audience)") }
        };
        string missing = string.Empty;
        foreach (KeyValuePair<ResearchChannel, bool> reader in readers)
        {
            missing += reader.Value ? string.Empty : reader.Key + " ";
        }
        Check(readers.Count == 10 && missing.Length == 0, "research sources: every figure of the Game tree is read by the studio's rule that works it" + (missing.Length > 0 ? " (not read: " + missing + ")" : string.Empty));
        Check(rules.Contains("public static long WorkFor(long budget, int ambition, bool ownEngine, int workCut = 0)") && rules.Contains("public static GameDev Greenlight(GameDraft d, int id, int[] choices, bool ownEngine, int day, int workCut = 0)")
              && sales.Contains("public static GameSales SellDay(GameDev g, StudioFile f, int day, long genreAppeal, long[] byPlatform, int spend, int season)")
              && sales.Contains("public static int PirateShare(GameDev g, int day, long[] byPlatform, long audience)") && rules.Contains("public static void MoveHype(GameDev g, int by, int day)")
              && rivals.Contains("public static RivalGame RivalRelease(StudioFile f, int studio, int day)") && rivals.Contains("ResearchRules.StudioEdge(scope, day, f.EdgeFrom)"),
            "research sources: no rule of the studio changed what it asks for beyond a work cut that defaults to none, only what it multiplies by");
        Check(desk.Contains("StudioRules.Greenlight(d, p.Id, choices, e != null && e.Ready, day, ResearchWorkCut(place))") && views.Contains("s.WorkCut") && desk.Contains("s.WorkCut = ResearchWorkCut(s.Place);"),
            "research sources: the concept page and the desk's reckoning of the days read the same cut the greenlight applies");
        Check(studio.Contains("p.Edge = ResearchEdgeOf(p);") && studio.Contains("g.Edge = p.Edge;") && studio.Contains("ResearchStudioCut(file.Place, EngineDay(file.Place, hands, building))") && studio.Contains("CrewFor(hands, g.Genre, firm.Crew, engineCut, g.Edge)")
              && games.Contains("g.Edge = p.Edge;") && director.Contains("SyncGameEdges();") && MemberText(director, "private void ClearResearchEdges()").Contains("SyncGameEdges();") && MemberText(director, "private void ClearResearchEdges()").Contains("_studio.EdgeFrom = -1;"),
            "research sources: a game carries what its studio's lab learned from the morning on, the research share takes its part of the studio's engineers, and with the option off no game and no rival studio carries anything");
        Check(sector.Contains("ResearchLearn(day);") && sector.IndexOf("ResearchLearn(day);", StringComparison.Ordinal) > sector.IndexOf("SectorRules.RivalDay(_sector, day, _rivalNotes);", StringComparison.Ordinal)
              && sector.IndexOf("ResearchLearn(day);", StringComparison.Ordinal) < sector.IndexOf("RivalNews();", StringComparison.Ordinal) && games.Contains("ResearchRules.Learn(_sector, _research, day, _rivalNotes, LearnPartnered)")
              && studio.Contains("SyncStudioEdge();") && games.Contains("_studio.EdgeFrom = _researchOn && _research != null && _research.FirstDay > 0 ? _research.FirstDay : -1;"),
            "research sources: the rivals learn on the host's day between the rivals' own and their news, and the rival studios count the labs from the first day only while the option runs");
        Check(games.Contains("public ResearchPublished ResearchPublish(string place, int answer)") && games.Contains("ResearchGame.Pay(pay, firm.Reg, firm.File.Name)") && games.Contains("firm.File.RnD += pay;")
              && games.Contains("if (!_researchOn || firm == null || lab == null || Save == null)") && games.IndexOf("ResearchGame.Pay(", StringComparison.Ordinal) < games.IndexOf("ResearchRules.SetPublish(", StringComparison.Ordinal),
            "research sources: the review's third question takes a patent's money first and refuses with nothing done when it cannot, and does nothing with the option off");
        Check(director.Contains("firm.File.K == FirmKind.Games && !StudioRuns(firm.File.K)") && director.Contains("ResearchEngineReady(place)") && director.Contains("ResearchCatalogue.HeritageGame")
              && games.Contains("firm.File.K != FirmKind.Games") && MemberText(games, "private bool ResearchEngineReady(string place)").Contains("e.Ready"),
            "research sources: a game studio has a lab only while the studio part runs, and its engine upgrade waits for the engine it asks about");
        Check(games.Contains("return ResearchRules.StudioCut(engineCut, lab != null ? lab.Share : 0);"), "research sources: the research share takes the studio's engineers' points through the rule that is held here");
        ResearchNoFrame(games);
    }

    private static void ResearchNoFrame(string text)
    {
        Check(!System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(Update|LateUpdate|FixedUpdate|StartCoroutine|InvokeRepeating)\b") && text.Contains("COST:"), "research sources: nothing of the games' part runs in a frame and its class says what it costs");
    }
}
