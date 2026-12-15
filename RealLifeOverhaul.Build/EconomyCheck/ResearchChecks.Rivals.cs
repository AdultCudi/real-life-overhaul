using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The rivals' labs by the same rules (the design's 4.6 and 4.12 check 7): a lab of one number, a plan that turns it into steps, a start half a year late and a stop at the second tier,
// and the same on every machine.
internal static partial class Program
{
    private static void ResearchRivalChecks(bool print)
    {
        // the plans: eighteen steps of tiers 1 and 2 and levels 1 and 2, each node's prerequisites done before it, its levels in order, the points rising, whatever the style or the tree
        bool plans = true, stops = true, order = true, rising = true, every = true;
        int count = 0;
        for (int style = 0; style < ResearchCatalogue.Styles; style++)
        {
            for (int tree = 1; tree <= 4; tree++)
            {
                RivalPlan plan = ResearchRules.PlanOf(style, tree);
                plans &= plan.Count == ResearchCatalogue.RivalPlanSteps;
                var level = new Dictionary<int, int>();
                long last = 0;
                for (int s = 0; s < plan.Count; s++)
                {
                    ResearchNode n = ResearchCatalogue.ById(plan.Node[s]);
                    int have = level.TryGetValue(n.Id, out int reached) ? reached : 0;
                    stops &= n.Tier <= ResearchCatalogue.RivalStopTier && plan.Level[s] <= ResearchCatalogue.RivalStopLevel && n.Tree == tree;
                    order &= plan.Level[s] == have + 1;
                    for (int k = 0; k + 1 < n.Needs.Length; k += 2)
                    {
                        order &= level.TryGetValue(n.Needs[k], out int needed) && needed >= n.Needs[k + 1];
                    }
                    level[n.Id] = plan.Level[s];
                    rising &= plan.Total[s] > last && plan.Total[s] == last + ResearchCatalogue.LevelRp(n, plan.Level[s]);
                    last = plan.Total[s];
                    count++;
                }
                every &= level.Count == 9;
            }
        }
        Check(plans && stops && order && rising && every && count == 15 * 4 * 18,
            "research rivals: every style's plan in every tree is eighteen steps of the nine nodes of tiers 1 and 2 at levels 1 and 2, each after its prerequisites, its points the catalogue's and rising ("
            + count + " steps)");
        // the same table twice, and on another thread: no seed, no state, the same on every machine
        bool again = true;
        for (int style = 0; style < ResearchCatalogue.Styles; style++)
        {
            for (int tree = 1; tree <= 4; tree++)
            {
                RivalPlan cached = ResearchRules.PlanOf(style, tree), again2 = ResearchRules.Plan(style, tree), other = null;
                int s0 = style, t0 = tree;
                var thread = new System.Threading.Thread(() => other = ResearchRules.Plan(s0, t0));
                thread.Start();
                thread.Join();
                for (int s = 0; s < cached.Count; s++)
                {
                    again &= cached.Node[s] == again2.Node[s] && cached.Level[s] == again2.Level[s] && cached.Total[s] == again2.Total[s]
                             && other != null && other.Node[s] == again2.Node[s] && other.Level[s] == again2.Level[s] && other.Total[s] == again2.Total[s];
                }
                again &= cached.Count == again2.Count && other != null && other.Count == again2.Count;
            }
        }
        Check(again, "research rivals: a plan is the same table made twice and on another thread");
        // the styles differ where the design says they lean: a company that favours Grow takes its Grow steps earlier than one that favours Run
        RivalPlan growing = ResearchRules.PlanOf(2, 1), running = ResearchRules.PlanOf(9, 1);
        Check(Position(growing, 109) < Position(running, 109) && Position(running, 105) < Position(growing, 105) && ResearchRules.PlanOf(5, 5).Count == 0,
            "research rivals: a company that leans on Grow reaches Analytics before one that leans on Run, which reaches Cloud infrastructure before it; the studio's tree has no plan yet");
        // a lab's steps held: none before a point is earned or below nothing, more as it fills, all eighteen at last
        SectorFile f = SectorFresh(5);
        RivalProduct r = f.RivalOf(0, (int)SectorMarket.EnterpriseSoftware);
        int held = 0;
        bool monotone = true;
        foreach (long lab in new long[] { long.MinValue / 2, -1, 0, 999, 1000, 60000, 120000, 500000, 2000000, 20000000, 200000000, 2000000000, ResearchRules.RivalLabMost })
        {
            r.Lab = lab;
            int now = ResearchRules.Held(r);
            monotone &= now >= held;
            held = now;
        }
        r.Lab = -5000;
        bool none = ResearchRules.Held(r) == 0 && !ResearchRules.RivalEdge(r).Any;
        r.Lab = ResearchRules.RivalLabMost;
        Check(monotone && none && held == 18 && ResearchRules.Held(r) == 18, "research rivals: the steps a rival has done never fall as its lab fills, are none below nothing, and are all eighteen when it is full");
        // its lab after so many days: its points a day times the share, less the grace it started behind; a rival made later starts as the first day sets the rest
        SectorFile g = SectorFresh(5);
        RivalProduct codeharbour = g.RivalOf(0, (int)SectorMarket.EnterpriseSoftware);
        long points = SectorRules.RivalPoints(g, codeharbour), grace = points * ResearchCatalogue.RivalLabShare * ResearchCatalogue.RivalGraceDays;
        g.Research = true;
        var notes = new List<RivalNote>();
        bool told = false;
        for (int day = 1; day <= 400; day++)
        {
            SectorRules.RivalDay(g, day, notes);
            for (int i = 0; i < notes.Count; i++)
            {
                told |= notes[i].Kind == SectorRules.NoteResearched && g.Rivals[notes[i].Rival] == codeharbour && notes[i].Detail >= 0 && notes[i].Detail < ResearchCatalogue.RivalPlanSteps;
            }
        }
        Check(codeharbour.Lab == points * ResearchCatalogue.RivalLabShare * (400 - ResearchCatalogue.RivalGraceDays) && grace == 80L * 30 * 180 && told && points == 80,
            "research rivals: a company's lab is its points a day times 30 thousandths for each day, less the half year it started behind, and a step it finishes is noted (" + codeharbour.Lab + " thousandths after 400 days)");
        SectorFile fresh = SectorFresh(5);
        foreach (RivalProduct x in fresh.Rivals)
        {
            x.Lab = 0;
        }
        ResearchRules.RivalsStart(fresh);
        var sprouts = new List<Startup> { new Startup { Id = 901, Name = "Sprout", Sector = 0, State = (int)StartupState.Running, Stage = 2 } };
        SectorRules.Startups(fresh, sprouts, 50, null);
        RivalProduct sprout = fresh.StartupProduct(901);
        bool started = true;
        foreach (RivalProduct x in fresh.Rivals)
        {
            started &= x.Lab == -ResearchRules.Grace(fresh, x) && x.Lab < 0;
        }
        Check(started && sprout != null && sprout.Lab == -(24 + 24 * 2) * 30L * 180 && SectorFresh(7).Rivals.TrueForAll(x => x.Lab < 0),
            "research rivals: the first day sets every rival's lab behind by 180 days of its own income, a startup's product made later and every company's product made at the start begin as they do (" + sprout.Lab + ")");
        // what the labs do to a rival's appeal over the years, as a player who never opens the lab meets it
        string[] who = { "a company of Codeharbour's size", "Signpost's", "Tallyrow's", "a startup with no round" };
        var table = new int[4][];
        bool grows = true, bounded = true, nearDesign = true;
        for (int k = 0; k < 4; k++)
        {
            SectorFile s = SectorFresh(5);
            RivalProduct rival = k == 0 ? s.RivalOf(0, (int)SectorMarket.EnterpriseSoftware) : k == 1 ? s.RivalOf(6, (int)SectorMarket.Apps) : k == 2 ? s.RivalOf(5, (int)SectorMarket.BusinessSoftware) : null;
            if (rival == null)
            {
                SectorRules.Startups(s, new List<Startup> { new Startup { Id = 902, Name = "Sprout", Sector = 0, State = (int)StartupState.Running, Stage = 0 } }, 3, null);
                rival = s.StartupProduct(902);
            }
            long perDay = (long)SectorRules.RivalPoints(s, rival) * ResearchCatalogue.RivalLabShare;
            int[] years = { 1, 2, 5, 10 };
            table[k] = new int[4];
            for (int y = 0; y < 4; y++)
            {
                rival.Lab = perDay * (years[y] * 365 - ResearchCatalogue.RivalGraceDays);
                table[k][y] = ResearchRules.RivalEdge(rival).Appeal;
                grows &= y == 0 || table[k][y] >= table[k][y - 1];
            }
            bounded &= table[k][3] <= 90 && table[k][3] >= 3 && (k == 3 || table[k][3] >= table[k][0]);
            nearDesign &= table[k][0] <= 45;
            if (print)
            {
                Console.WriteLine("  " + who[k] + " (" + perDay / 1000.0 + " points a day): appeal after 1, 2, 5 and 10 years +" + table[k][0] / 10.0 + ", +" + table[k][1] / 10.0 + ", +" + table[k][2] / 10.0 + ", +" + table[k][3] / 10.0 + " per cent");
            }
        }
        Check(grows && bounded && nearDesign, "research rivals: a rival's appeal rises with the years from nothing in its first, under 4.5 per cent after one year and under 9 when its plan is done (a company's: " + table[0][0] + " after one year, "
              + table[0][3] + " after ten, in thousandths)");
        // the stop: the most any plan gives is the second tier's second level, never more than 9 per cent of appeal, and none of the player's money channels
        bool stop = true;
        for (int style = 0; style < ResearchCatalogue.Styles; style++)
        {
            for (int tree = 1; tree <= 4; tree++)
            {
                var done = new RivalProduct { Company = style < 12 ? style : -1, Id = 12 + style, Market = tree == 1 ? 1 : tree == 2 ? 3 : tree == 3 ? 4 : 6, Lab = ResearchRules.RivalLabMost };
                ResearchEffect e = ResearchRules.RivalEdge(done);
                stop &= e.Appeal <= 90 && e.Appeal >= 3 && e.Any && e.Hosting == 0 && e.Breach == 0 && e.Tickets == 0 && e.Revenue == 0 && e.Ads == 0 && e.Deals == 0 && e.Inference == 0;
            }
        }
        Check(stop, "research rivals: a rival that has done its whole plan has at most 9 per cent more appeal and nothing of the figures a rival has no money to move (hosting, breaches, tickets, revenue, deals)");
        // a guest takes the host's labs with the host's record and gets the same edge for every rival, in a version of the record an older reader reads as before
        SectorFile host = SectorFresh(5);
        for (int i = 0; i < host.Rivals.Count; i++)
        {
            host.Rivals[i].Lab = 1000L * (500 + i * 400);
        }
        string line = SectorShare.Write(host);
        var guest = new SectorFile { Seed = 99 };
        bool applied = SectorShare.Apply(guest, line);
        bool same = applied && guest.Rivals.Count == host.Rivals.Count;
        for (int i = 0; same && i < host.Rivals.Count; i++)
        {
            same &= guest.Rivals[i].Lab == host.Rivals[i].Lab && ResearchRules.RivalEdge(guest.Rivals[i]).Appeal == ResearchRules.RivalEdge(host.Rivals[i]).Appeal && ResearchRules.Held(guest.Rivals[i]) == ResearchRules.Held(host.Rivals[i]);
        }
        Check(same && SectorShare.Version == 1 && SectorStore.Version == 1, "research rivals: a guest that applies the host's shared record has every rival's lab and so the same edge for each, the record's version unchanged");
        // the guest never steps a lab: the host's day does, in RivalDay, and RivalDay is not run on a guest (the director's source says so)
        string sector = ModSource(@"Tech\TechDirector.Sector.cs").Replace("\r\n", "\n");
        Check(sector.Contains("if (!following)\n            {\n                SectorRules.Settle(_sector, fromRival);\n                SectorRules.RivalDay(_sector, day, _rivalNotes);")
              && sector.Contains("if (_researchOn && !following)\n            {\n                ResearchRivalsBegin();"),
            "research rivals: the rivals' day, where their labs fill, and the first day's set-back are the host's or a lone player's");
        // a rival with no research option behind it is run as before: nothing is added with the flag off
        SectorFile off = SectorFresh(5);
        foreach (RivalProduct x in off.Rivals)
        {
            x.Lab = ResearchRules.RivalLabMost;
        }
        SectorRules.BeginDay(off, 4, 1);
        SectorRules.Attract(off);
        bool plain = true;
        foreach (RivalProduct x in off.Rivals)
        {
            plain &= !x.Edge.Any;
        }
        off.Research = true;
        SectorRules.BeginDay(off, 5, 1);
        SectorRules.Attract(off);
        bool lit = false;
        foreach (RivalProduct x in off.Rivals)
        {
            lit |= x.Edge.Any;
        }
        Check(plain && lit, "research rivals: a rival's lab changes nothing while the option is off, and everything its plan has done once it is on");
    }

    // A node's place in a plan (the step it is first taken at), or 99 if it is not there.
    private static int Position(RivalPlan plan, int node)
    {
        for (int s = 0; s < plan.Count; s++)
        {
            if (plan.Node[s] == node)
            {
                return s;
            }
        }
        return 99;
    }
}
