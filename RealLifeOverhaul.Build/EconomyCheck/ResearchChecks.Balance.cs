using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The balance of a lab over ten years (the design's 4.7), measured with SectorProductSim: a firm that researches as a player would run it well against one that does not, in the
// documented city against the rivals by the same rules. A band that breaks is mended in the catalogue (its costs and its effects), never in the band. "print" after "--research"
// prints the measured table, so the design's estimates can be put beside it. At the end sits the search that set the catalogue's figures: with "print" and a research_tune.txt beside the
// project (its first line the seconds to run, then one "name=value" a line, see ResearchTune) it moves the tables' groups, the rivals' strength and the labs' income to bring every band
// inside its limits, and prints the figures it ends on; the checks then run on those tables. It is for whoever changes the catalogue next (the game tree will).
internal static partial class Program
{
    private const int ResearchYears = 3650;

    // A lab run by the player in a sim: its share of the engineers set from the first day, a review each fortnight, and what it buys each day by payback; or only the changes of a whole
    // tree set on the product, or nothing but the rivals' labs. It earns and spends by the rules the director does (ResearchRules), and its figures go onto the product the sim sells.
    private sealed class ResearchSim
    {
        public readonly LabFirm Lab = new LabFirm { Place = "p", Since = 1, Heritage = true };
        public int Tree, Share = 1, Horizon = 1200;
        public bool Buys = true, Reviews = true;
        public bool RivalsOn;               // the rivals' labs fill and tell on their products
        public bool Behind;                 // ...but are held behind, so none has taken a step
        public bool Off;                    // the option is off: the lab does nothing and the product carries nothing
        public bool WholeTree;              // every technology of the tree at its top from the first day, nothing spent, no share taken
        public long Takings;                // the product's takings of the day before, cents: what a step's worth is reckoned on
        public long Spent;                  // cents the projects have cost, in all
        public int Bought;                  // levels bought
        private long _pending;              // cents the projects begun today cost
        private readonly List<ResearchDone> _done = new List<ResearchDone>(4);

        public ResearchSim(int tree)
        {
            Tree = tree;
        }

        // The morning: what the lab has learned goes onto the product, and a rival held behind is held.
        public void Morning(int day, Product p, SectorFile f)
        {
            if (Behind)
            {
                for (int i = 0; i < f.Rivals.Count; i++)
                {
                    f.Rivals[i].Lab = Math.Min(f.Rivals[i].Lab, -1000000000L);
                }
            }
            if (Off)
            {
                p.Edge = default(ResearchEffect);
                return;
            }
            if (WholeTree && day == 1)
            {
                for (int i = ResearchCatalogue.TreeFirst[Tree - 1]; i < ResearchCatalogue.TreeFirst[Tree - 1] + ResearchCatalogue.TreeCount[Tree - 1]; i++)
                {
                    Lab.SetLevel(ResearchCatalogue.Nodes[i].Id, ResearchCatalogue.Nodes[i].Levels);
                }
            }
            p.Edge = ResearchRules.EffectOf(Lab, Tree);
        }

        // The lab's day: a review when one is due, the projects that end today, the points earned from the share of the engineers (returned, for the products to do without) and
        // what is bought of them. Cash is the firm's, cents.
        public int Today(int day, int engineering, Firm firm, Product p, int people, long cash)
        {
            if (Off || WholeTree)
            {
                return 0;
            }
            Lab.Share = Share;
            if (Reviews && day - Math.Max(Lab.Reviewed, Lab.Since - ResearchCatalogue.ReviewDays) >= ResearchCatalogue.ReviewDays)
            {
                ResearchRules.Review(Lab, firm, Best(day, p, people, cash, out _, true), ResearchCatalogue.HardSteady, day);
            }
            _done.Clear();
            ResearchRules.Finish(Lab, day, _done);
            LabToday t = ResearchRules.Earn(Lab, firm.Kind, engineering, 0, day, 0);
            while (Buys && Lab.Projects.Count < ResearchRules.Slots(people))
            {
                int branch = Best(day, p, people, cash - _pending, out ResearchQuote q, false);
                if (!q.Ok)
                {
                    break;
                }
                long pay = q.Pay(1000);
                ResearchRules.Start(Lab, q, day);
                _pending += pay;
                Spent += pay;
                Bought += q.To - q.From;
            }
            return t.Diverted;
        }

        // The cents the projects begun today cost, taken once.
        public long TakeCost()
        {
            long cost = _pending;
            _pending = 0;
            return cost;
        }

        // The step that pays back soonest within the horizon among those that can be started now, or (peek) among those open whatever the bank; its branch, and its quote.
        private int Best(int day, Product p, int people, long cash, out ResearchQuote best, bool peek)
        {
            best = new ResearchQuote { Why = ResearchWhy.Unknown };
            int branch = 0;
            double soonest = double.MaxValue;
            for (int i = ResearchCatalogue.TreeFirst[Tree - 1]; i < ResearchCatalogue.TreeFirst[Tree - 1] + ResearchCatalogue.TreeCount[Tree - 1]; i++)
            {
                ResearchNode n = ResearchCatalogue.Nodes[i];
                int next = Lab.LevelOf(n.Id) + 1;
                if (next > n.Levels)
                {
                    continue;
                }
                ResearchQuote q = ResearchRules.Quote(Lab, n.Id, next, ResearchCatalogue.PaceNormal, day, people, Math.Max(0L, cash), 1000);
                bool open = q.Why == ResearchWhy.None || (peek && (q.Why == ResearchWhy.NoPoints || q.Why == ResearchWhy.NoCash || q.Why == ResearchWhy.NoBench));
                if (!open)
                {
                    continue;
                }
                double daily = ResearchRules.StepValue(n, next, (1 << (int)ResearchChannel.Count) - 1) * (double)Math.Max(0L, Takings) / 1000000.0;   // cents a day the step is worth
                double payback = daily > 0 ? ResearchCatalogue.LevelRp(n, next) * 4625.0 / daily : double.MaxValue;   // days: its points at what a point costs, wages and money, over the gain
                if (payback <= Horizon && payback < soonest)
                {
                    soonest = payback;
                    best = q;
                    branch = n.Branch;
                }
            }
            return branch;
        }
    }

    // A firm of the sims run for ten years: with a lab, or without (and with the rivals' labs or not).
    private static SectorRun ResearchRun(ProductKind kind, Segment segment, int engineers, int designers, int support, int sellers, int sres, int marketing, int days, int seed, int year, ResearchSim lab)
    {
        return SectorProductSim(kind, segment, engineers, designers, support, sellers, sres, marketing, days, seed, 1, 1, null, year, lab);
    }

    // The kinds the check runs: a business service, a company service, an app, licences, an AI model; small and large firms as the sims make them.
    private struct ResearchCase
    {
        public string Name;
        public ProductKind Kind;
        public Segment Segment;
        public int Engineers, Designers, Support, Sellers, Sres, Marketing, Seed;
    }

    private static ResearchCase[] ResearchCases(bool large)
    {
        int e = large ? 2 : 1;   // a larger firm has twice the engineers in the same market and a step more marketing (twice every team pays back after the band, with no research at all)
        int more = large ? 1 : 0;
        return new[]
        {
            new ResearchCase { Name = "a business service", Kind = ProductKind.Saas, Segment = Segment.Business, Engineers = 4 * e, Designers = 1, Support = 1, Sellers = 1, Sres = 1, Marketing = 2 + more, Seed = 11 },
            new ResearchCase { Name = "a company service", Kind = ProductKind.Saas, Segment = Segment.Enterprise, Engineers = 5 * e, Designers = 1, Support = 2, Sellers = 2, Sres = 1, Marketing = 2 + more, Seed = 12 },
            new ResearchCase { Name = "an app for people", Kind = ProductKind.App, Segment = Segment.Consumer, Engineers = 4 * e, Designers = 1, Support = 1, Sellers = 0, Sres = 1, Marketing = 3 + more, Seed = 13 },
            new ResearchCase { Name = "licences", Kind = ProductKind.Licence, Segment = Segment.Enterprise, Engineers = 4 * e, Designers = 1, Support = 1, Sellers = 2, Sres = 0, Marketing = 2 + more, Seed = 14 },
            new ResearchCase { Name = "a model for companies", Kind = ProductKind.Model, Segment = Segment.Enterprise, Engineers = 4 * e, Designers = 0, Support = 1, Sellers = 1, Sres = 1, Marketing = 2 + more, Seed = 15 }
        };
    }

    private static SectorRun ResearchRunOf(ResearchCase c, int year, ResearchSim lab, int days = ResearchYears)
    {
        return ResearchRun(c.Kind, c.Segment, c.Engineers, c.Designers, c.Support, c.Sellers, c.Sres, c.Marketing, days, c.Seed, year, lab);
    }

    // What one case measured, in the thousandths and days the bands are in.
    private struct ResearchResult
    {
        public string Name;
        public bool Large;
        public long PlainProfit;
        public long Fell;          // the profit the rivals' labs leave a firm that does not research, of the plain profit
        public long Ratio;         // the profit of a firm that researches, of one that does not (the rivals' labs on for both)
        public long Tree;          // the whole tree's net takings in the last year, of the plain run's
        public int Payback;        // the researcher's payback day
        public int Rivals;         // the non-researcher's, the rivals' labs on
        public int Least, Most;    // the kind's band
        public bool Conserved;
        public int Bought;
        public long Spent;
    }

    // One case on both sides: the plain run (given, as it does not change with the tables), the rivals' labs alone, a firm that researches and the whole tree.
    private static ResearchResult ResearchMeasure(ResearchCase c, bool large, int year, SectorRun plain)
    {
        int tree = ResearchCatalogue.TreeOf(c.Kind);
        SectorRun rivals = ResearchRunOf(c, year, new ResearchSim(tree) { Buys = false, Share = 0, Reviews = false, RivalsOn = true });
        var mine = new ResearchSim(tree) { RivalsOn = true };
        SectorRun researched = ResearchRunOf(c, year, mine);
        SectorRun top = ResearchRunOf(c, year, new ResearchSim(tree) { WholeTree = true });
        int kind = ResearchPaybackKind(c);
        return new ResearchResult
        {
            Name = c.Name + (large ? ", large" : ", small") + ", years of " + year + " days",
            Large = large,
            PlainProfit = plain.Profit,
            Fell = rivals.Profit * 1000 / Math.Max(1L, plain.Profit),
            Ratio = researched.Profit * 1000 / Math.Max(1L, rivals.Profit),
            Tree = top.NetYear * 1000 / Math.Max(1L, plain.NetYear),
            Payback = researched.Payback,
            Rivals = rivals.Payback,
            Least = ScaleCatalogue.PaybackLeast[kind],
            Most = ScaleCatalogue.PaybackMost[kind],
            Conserved = researched.Conserved && researched.Customers <= researched.Buyers,
            Bought = mine.Bought,
            Spent = mine.Spent
        };
    }

    // The bands of the design's 4.7, case by case. A firm that is already later than its kind's band without research (the sims' larger firm in a small market) is held to 15 per cent
    // more days than it takes without; and licences, which pay their build back with their first deals before the band begins (the sector's own check says so), to no fewer days than they take without.
    private static bool ResearchLossOk(ResearchResult r) => r.PlainProfit <= 0 || r.Fell >= 920;
    private static bool ResearchGainOk(ResearchResult r) => r.PlainProfit <= 0 || (r.Ratio >= 950 && r.Ratio <= 1250);
    private static int ResearchPaybackLeast(ResearchResult r) => Math.Min(r.Least, r.Rivals);
    private static int ResearchPaybackMost(ResearchResult r) => Math.Max(r.Most, r.Rivals) * 115 / 100;
    private static bool ResearchPaybackOk(ResearchResult r) => r.Payback >= ResearchPaybackLeast(r) && r.Payback <= ResearchPaybackMost(r);
    private static bool ResearchTreeOk(ResearchResult r) => r.Tree >= (r.Large ? 1050 : 1200) && r.Tree <= 1320;

    private static void ResearchBalanceChecks(bool print)
    {
        bool noLoss = true, gains = true, paybacks = true, treeBand = true, years = true;
        string[] first = { string.Empty, string.Empty, string.Empty, string.Empty };
        if (print && File.Exists("research_tune.txt"))
        {
            ResearchTune();
        }
        foreach (int year in new[] { SectorYear, CalendarRules.YearDefault })
        {
            foreach (bool large in new[] { false, true })
            {
                foreach (ResearchCase c in ResearchCases(large))
                {
                    SectorRun plain = ResearchRunOf(c, year, null);                                     // today's rules, the rivals' labs off
                    ResearchResult r = ResearchMeasure(c, large, year, plain);
                    string line = r.Name + ": plain profit $" + (r.PlainProfit / 100).ToString("N0") + ", payback " + plain.Payback + ", with the rivals' labs " + r.Fell + "/1000, a researcher " + r.Ratio
                                  + "/1000 of that (payback " + r.Payback + " days against " + r.Rivals + ", " + r.Bought + " levels, $" + (r.Spent / 100).ToString("N0") + "), the whole tree " + r.Tree + "/1000";
                    noLoss &= ResearchLossOk(r);
                    gains &= ResearchGainOk(r);
                    paybacks &= ResearchPaybackOk(r);
                    treeBand &= ResearchTreeOk(r);
                    years &= r.Conserved;
                    first[0] = first[0].Length == 0 && !ResearchLossOk(r) ? line : first[0];
                    first[1] = first[1].Length == 0 && !ResearchGainOk(r) ? line : first[1];
                    first[2] = first[2].Length == 0 && !ResearchPaybackOk(r) ? line : first[2];
                    first[3] = first[3].Length == 0 && !ResearchTreeOk(r) ? line : first[3];
                    if (print)
                    {
                        Console.WriteLine("  " + line);
                    }
                }
            }
        }
        Check(noLoss, "research balance: the rivals' labs cost a firm that does not research at most 8 per cent of its ten-year profit" + (first[0].Length > 0 ? " (" + first[0] + ")" : string.Empty));
        Check(gains, "research balance: a firm that researches from the first day at a tenth of its engineers, buying by payback, makes between 95 and 125 per cent of the ten-year profit of one that does not, in every kind, size and calendar"
              + (first[1].Length > 0 ? " (" + first[1] + ")" : string.Empty));
        Check(paybacks, "research balance: its payback day stays inside its kind's band, within 15 per cent more days" + (first[2].Length > 0 ? " (" + first[2] + ")" : string.Empty));
        Check(treeBand, "research balance: a whole tree at its top is worth 20 to 32 per cent of the last year's net takings to a kind's firm and 5 to 32 to a larger one, in both calendars"
              + (first[3].Length > 0 ? " (" + first[3] + ")" : string.Empty));
        Check(years, "research balance: every day of every run keeps the market's customers within its buyers");
    }

    // The payback band a kind of product's firm is held to (ScaleCatalogue.PaybackKind): software, an AI lab.
    private static int ResearchPaybackKind(ResearchCase c) => c.Kind == ProductKind.Model ? (int)PaybackKind.AiLab : (int)PaybackKind.Software;

    // ---------------------------------------------------------------- tuning (print mode with a research_tune.txt beside the project)

    // The figures of the tables a tuning moves, in groups: the tree's appeal (its raw sum, before the curve), its reach, its growth (customers lost and how fast they come), its money (revenue, ads and
    // deals), its build pace and its risks and costs (faults, hosting, outages, breaches, tickets, compute). A multiplier is thousandths.
    private const int TuneGroups = 6;
    private static readonly string[] TuneGroupNames = { "Appeal", "Reach", "Growth", "Money", "Build", "Risk" };
    private static NodeEffect[][] _tuneOriginal;
    private static readonly int[] _tuneTreeMult = (int[])ResearchCatalogue.TreeMult.Clone();
    private static readonly int[] _tuneBonus = (int[])ResearchCatalogue.KindBonus.Clone();

    private static int TuneGroupOf(ResearchChannel c)
    {
        switch (c)
        {
            case ResearchChannel.Appeal: return 0;
            case ResearchChannel.Reach: return 1;
            case ResearchChannel.Churn:
            case ResearchChannel.CustPace: return 2;
            case ResearchChannel.Revenue:
            case ResearchChannel.Ads:
            case ResearchChannel.Deals: return 3;
            case ResearchChannel.Pace: return 4;
            default: return 5;
        }
    }

    private static int TuneScaled(int value, int mille) => value >= 0 ? (int)(((long)value * mille + 500) / 1000) : -(int)(((long)-value * mille + 500) / 1000);

    // The figures that follow the tree's groups in the search: the rivals' appeal, the rivals' other figures, the income of a lab in a software firm, the income of an AI lab, then for each tree its
    // front (how much of a technology's top effect its first levels give, thousandths of the way from the level to the top), its early (how much more the first tier gives and half as much less the
    // third), its cost (the multiplier of what its technologies cost, tried for the App and Licence trees only) and its tail (how much of the last level's step to the one before is given
    // up: later levels give less). The groups of the trees come first, tree 1 first.
    private const int TuneRivalAppeal = 0, TuneRivalOther = 1, TuneIncomeSoft = 2, TuneIncomeAi = 3, TuneFront = 4, TuneEarly = 9, TuneCost = 14, TuneTail = 19, TuneEnd = 24;

    private static int TuneOwn => ResearchCatalogue.Trees * TuneGroups;

    // The tables as the figures make them.
    private static void TuneApply(int[] m)
    {
        if (_tuneOriginal == null)
        {
            _tuneOriginal = new NodeEffect[ResearchCatalogue.Nodes.Length][];
            for (int i = 0; i < _tuneOriginal.Length; i++)
            {
                _tuneOriginal[i] = (NodeEffect[])ResearchCatalogue.Nodes[i].Effects.Clone();
            }
        }
        int own = TuneOwn;
        for (int i = 0; i < ResearchCatalogue.Nodes.Length; i++)
        {
            ResearchNode n = ResearchCatalogue.Nodes[i];
            for (int k = 0; k < n.Effects.Length; k++)
            {
                NodeEffect o = _tuneOriginal[i][k];
                int mille = m[(n.Tree - 1) * TuneGroups + TuneGroupOf(o.Channel)], early = m[own + TuneEarly + n.Tree - 1];
                mille = mille * (n.Tier == 1 ? 1000 + early : n.Tier == 3 ? 1000 - early / 2 : 1000) / 1000;
                int l1 = TuneScaled(o.L1, mille), l2 = TuneScaled(o.L2, mille), l3 = TuneScaled(o.L3, mille), front = m[own + TuneFront + n.Tree - 1];
                if (n.Levels == 3)
                {
                    l1 += (int)((long)(l3 - l1) * front / 1000);
                    l2 += (int)((long)(l3 - l2) * front / 1000);
                }
                else
                {
                    l1 += (int)((long)(l2 - l1) * front / 1000);
                }
                int tail = m[own + TuneTail + n.Tree - 1];
                if (n.Levels == 3)
                {
                    l3 -= (int)((long)(l3 - l2) * tail / 1000);
                }
                else
                {
                    l2 -= (int)((long)(l2 - l1) * tail / 1000);
                }
                int sign = o.L1 < 0 ? -1 : 1, a1 = Math.Max(1, Math.Abs(l1)), a2 = Math.Max(a1, Math.Abs(l2)), a3 = n.Levels == 3 ? Math.Max(a2, Math.Abs(l3)) : 0;
                n.Effects[k] = new NodeEffect(o.Channel, sign * a1, sign * a2, sign * a3);   // every level moves it the same way, no level less than the one before, none nothing
            }
        }
        for (int c = 0; c < (int)ResearchChannel.Count; c++)
        {
            ResearchCatalogue.RivalMille[c] = c == (int)ResearchChannel.Appeal ? m[own + TuneRivalAppeal] : m[own + TuneRivalOther];
        }
        for (int t = 0; t < ResearchCatalogue.Trees; t++)
        {
            ResearchCatalogue.TreeMult[t] = (int)((long)_tuneTreeMult[t] * m[own + TuneCost + t] / 1000);
        }
        for (int k = 0; k < ResearchCatalogue.KindBonus.Length; k++)
        {
            ResearchCatalogue.KindBonus[k] = (int)((long)_tuneBonus[k] * m[own + (k == (int)FirmKind.AiLab ? TuneIncomeAi : TuneIncomeSoft)] / 1000);
        }
        int[] bonus = ResearchCatalogue.KindBonus;   // an AI lab researches best: never below the design's lead over a software studio
        bonus[(int)FirmKind.AiLab] = Math.Max(bonus[(int)FirmKind.AiLab], (int)((long)bonus[(int)FirmKind.Software] * _tuneBonus[(int)FirmKind.AiLab] / _tuneBonus[(int)FirmKind.Software]));
        ResearchRules.Replan();
    }

    // How far a value is below a limit, and a tenth as much again for being within a comfort zone above it; and above one.
    private static double TuneLow(double value, double limit, double zone) => Math.Max(0, limit - value) + 0.1 * Math.Max(0, limit + zone - value);
    private static double TuneHigh(double value, double limit, double zone) => Math.Max(0, value - limit) + 0.1 * Math.Max(0, value - (limit - zone));

    // How far a result is outside its bands (with a small margin inside them, and a slope toward the middle): in thousandths and days, summed over the cases.
    private static double TunePenalty(ResearchResult r)
    {
        double v = TuneLow(r.Fell, 928, 25);
        v += TuneLow(r.Ratio, 958, 40) + TuneHigh(r.Ratio, 1242, 40);
        v += TuneLow(r.Tree, r.Large ? 1056 : 1208, 40) + TuneHigh(r.Tree, 1312, 40);
        v += TuneLow(r.Payback, ResearchPaybackLeast(r) + 1, 10) + TuneHigh(r.Payback, ResearchPaybackMost(r) - 3, 20);
        return v;
    }

    // The penalty of one kind of product's two firms (in both calendars, or the first alone); the tables must be applied.
    private static double TuneKind(int kind, Dictionary<string, SectorRun> plains, List<ResearchResult> sink, bool both)
    {
        double score = 0;
        foreach (int year in both ? new[] { SectorYear, CalendarRules.YearDefault } : new[] { SectorYear })
        {
            foreach (bool large in new[] { false, true })
            {
                ResearchCase c = ResearchCases(large)[kind];
                string key = kind + "|" + large + "|" + year;
                if (!plains.TryGetValue(key, out SectorRun plain))
                {
                    plain = ResearchRunOf(c, year, null);
                    plains[key] = plain;
                }
                ResearchResult r = ResearchMeasure(c, large, year, plain);
                score += TunePenalty(r);
                sink?.Add(r);
            }
        }
        if (!both)
        {
            // the other calendar's tree alone (its other figures are close to the first's): a whole tree against a plain run
            foreach (bool large in new[] { false, true })
            {
                ResearchCase c = ResearchCases(large)[kind];
                string key = kind + "|" + large + "|" + CalendarRules.YearDefault;
                if (!plains.TryGetValue(key, out SectorRun plain))
                {
                    plain = ResearchRunOf(c, CalendarRules.YearDefault, null);
                    plains[key] = plain;
                }
                SectorRun top = ResearchRunOf(c, CalendarRules.YearDefault, new ResearchSim(ResearchCatalogue.TreeOf(c.Kind)) { WholeTree = true });
                double tree = top.NetYear * 1000 / Math.Max(1L, plain.NetYear);
                score += TuneLow(tree, large ? 1056 : 1208, 40) + TuneHigh(tree, 1312, 40);
            }
        }
        return score;
    }

    // Whether a figure is added to (a front, an early, a tail) and not multiplied (the rest).
    private static bool TuneAdditive(int i) => i >= TuneOwn + TuneFront && i < TuneOwn + TuneCost || i >= TuneOwn + TuneTail;

    // What it costs to be far from the design's tables: a little for each figure, by the square of its distance in logarithms.
    private static double TuneKeep(int[] m)
    {
        double score = 0;
        int own = TuneOwn;
        for (int i = 0; i < m.Length; i++)
        {
            if (TuneAdditive(i))
            {
                continue;
            }
            double ln = Math.Log(Math.Max(1, m[i]) / 1000.0);
            score += (i < own ? 12 : 4) * ln * ln;
        }
        return score;
    }

    // Whether a group has a figure in a tree at all (the others cannot be tuned).
    private static bool TuneHas(int tree, int group)
    {
        for (int i = ResearchCatalogue.TreeFirst[tree - 1]; i < ResearchCatalogue.TreeFirst[tree - 1] + ResearchCatalogue.TreeCount[tree - 1]; i++)
        {
            for (int k = 0; k < ResearchCatalogue.Nodes[i].Effects.Length; k++)
            {
                if (TuneGroupOf(ResearchCatalogue.Nodes[i].Effects[k].Channel) == group)
                {
                    return true;
                }
            }
        }
        return false;
    }

    // Whether a figure of the search can be moved: a tree's group that has a figure in it, a tree's front where the tree has technologies, or any of the others.
    private static bool TuneMovable(int i)
    {
        int own = TuneOwn;
        if (i < own)
        {
            return TuneHas(i / TuneGroups + 1, i % TuneGroups);
        }
        if (i < own + TuneFront)
        {
            return true;
        }
        int tree = (i - own - TuneFront) % ResearchCatalogue.Trees;
        return tree < TuneKindsOf.Length && (i < own + TuneCost || i >= own + TuneTail);   // what the technologies cost stays the design's (the checks work its totals by hand)
    }

    // The values to try for a figure a step from where it is: a multiplier either way, a front's thousandths either way.
    private static int[] TuneTries(int i, int was, int step)
    {
        if (TuneAdditive(i))
        {
            int move = (step - 1000) / 4 + 10, most = i < TuneOwn + TuneEarly ? 900 : i < TuneOwn + TuneCost ? 1500 : 900;
            return new[] { Math.Min(most, was + move), Math.Max(0, was - move) };
        }
        return new[] { Math.Min(3000, (int)((long)was * step / 1000)), Math.Max(150, (int)((long)was * 1000 / step)) };
    }

    // The kinds of product that read the tree a figure belongs to (a move in a tree's figures changes only their cases), by tree.
    private static readonly int[][] TuneKindsOf = { new[] { 0, 1 }, new[] { 2 }, new[] { 3 }, new[] { 4 } };

    // The kinds of product a move of a figure (or of two) changes: those that read the tree, an AI lab's income the model's alone, the rest all.
    private static int[] TuneKinds(int i, int j)
    {
        var any = new bool[5];
        foreach (int x in new[] { i, j })
        {
            if (x < 0)
            {
                continue;
            }
            int own = TuneOwn;
            for (int k = 0; k < 5; k++)
            {
                if (x < own)
                {
                    any[k] |= Array.IndexOf(TuneKindsOf[x / TuneGroups], k) >= 0;
                }
                else if (x >= own + TuneFront)
                {
                    any[k] |= Array.IndexOf(TuneKindsOf[(x - own - TuneFront) % ResearchCatalogue.Trees], k) >= 0;
                }
                else if (x == own + TuneIncomeAi)
                {
                    any[k] |= k == 4;
                }
                else if (x == own + TuneIncomeSoft)
                {
                    any[k] |= k != 4;
                }
                else
                {
                    any[k] = true;
                }
            }
        }
        var list = new List<int>();
        for (int k = 0; k < 5; k++)
        {
            if (any[k])
            {
                list.Add(k);
            }
        }
        return list.ToArray();
    }

    // Applies the figures and scores them; keeps the scores of the kinds changed (and says so) when the total is better than the best.
    private static bool TuneTry(int[] m, int[] kinds, double[] kindScore, ref double best, Dictionary<string, SectorRun> plains)
    {
        TuneApply(m);
        var now = new double[5];
        double total = TuneKeep(m);
        for (int k = 0; k < 5; k++)
        {
            now[k] = Array.IndexOf(kinds, k) >= 0 ? TuneKind(k, plains, null, false) : kindScore[k];
            total += now[k];
        }
        if (total < best - 0.01)
        {
            best = total;
            Array.Copy(now, kindScore, 5);
            return true;
        }
        return false;
    }

    // One figure at a time, each way, from a coarse step to a fine one, until none gains or the time is up.
    private static void TuneEach(int[] m, string[] names, int[] steps, double until, double[] kindScore, ref double best, Dictionary<string, SectorRun> plains, System.Diagnostics.Stopwatch watch)
    {
        foreach (int step in steps)
        {
            bool improved = true;
            while (improved && watch.Elapsed.TotalSeconds < until)
            {
                improved = false;
                for (int i = 0; i < m.Length && watch.Elapsed.TotalSeconds < until; i++)
                {
                    if (!TuneMovable(i))
                    {
                        continue;
                    }
                    int was = m[i];
                    foreach (int to in TuneTries(i, was, step))
                    {
                        m[i] = to;
                        if (TuneTry(m, TuneKinds(i, -1), kindScore, ref best, plains))
                        {
                            improved = true;
                            Console.WriteLine("  TUNING " + best.ToString("N1") + " at " + (int)watch.Elapsed.TotalSeconds + "s: " + names[i] + "=" + to);
                            break;
                        }
                        m[i] = was;
                    }
                    if (m[i] == was)
                    {
                        TuneApply(m);
                    }
                }
            }
        }
    }

    // A search over the figures, from research_tune.txt (a line "name=value" each; the first line is the seconds it runs; what is not named is the design's tables): one figure at a time, then two
    // at once (which the one at a time cannot make: a gain in one that costs in another is a gain in both together), then one at a time again. It ends printing the figures to write into the tables.
    private static void ResearchTune()
    {
        int own = TuneOwn, n = own + TuneEnd;
        var m = new int[n];
        var names = new string[n];
        for (int i = 0; i < n; i++)
        {
            int tree = (i - own - TuneFront) % ResearchCatalogue.Trees + 1;
            m[i] = TuneAdditive(i) ? 0 : 1000;
            names[i] = i < own ? (i / TuneGroups + 1) + "." + TuneGroupNames[i % TuneGroups] : i < own + TuneFront ? new[] { "RivalAppeal", "RivalOther", "IncomeSoft", "IncomeAi" }[i - own]
                       : i < own + TuneEarly ? tree + ".Front" : i < own + TuneCost ? tree + ".Early" : i < own + TuneTail ? tree + ".Cost" : tree + ".Tail";
        }
        int seconds = 240;
        foreach (string text in File.ReadAllLines("research_tune.txt"))
        {
            string[] part = text.Trim().Split('=');
            if (part.Length == 1 && int.TryParse(part[0], out int set))
            {
                seconds = set;
            }
            else if (part.Length == 2)
            {
                int at = Array.IndexOf(names, part[0].Trim());
                if (at >= 0 && int.TryParse(part[1].Trim(), out int value))
                {
                    m[at] = value;
                }
            }
        }
        var plains = new Dictionary<string, SectorRun>();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var kindScore = new double[5];
        TuneApply(m);
        double best = TuneKeep(m);
        for (int k = 0; k < 5; k++)
        {
            kindScore[k] = TuneKind(k, plains, null, false);
            best += kindScore[k];
        }
        Console.WriteLine("  TUNING from " + best.ToString("N1") + " for " + seconds + " seconds");
        TuneEach(m, names, new[] { 1300, 1150, 1080 }, seconds * 0.4, kindScore, ref best, plains, watch);
        var random = new Random(20261215);
        int pairs = 0;
        while (watch.Elapsed.TotalSeconds < seconds * 0.85)
        {
            int a1 = random.Next(n), a2 = random.Next(n);
            if (a1 == a2 || !TuneMovable(a1) || !TuneMovable(a2))
            {
                continue;
            }
            int w1 = m[a1], w2 = m[a2];
            m[a1] = TuneTries(a1, w1, 1080 + random.Next(250))[random.Next(2)];
            m[a2] = TuneTries(a2, w2, 1080 + random.Next(250))[random.Next(2)];
            pairs++;
            if (TuneTry(m, TuneKinds(a1, a2), kindScore, ref best, plains))
            {
                Console.WriteLine("  TUNING " + best.ToString("N1") + " at " + (int)watch.Elapsed.TotalSeconds + "s: " + names[a1] + "=" + m[a1] + " and " + names[a2] + "=" + m[a2] + " (pair " + pairs + ")");
            }
            else
            {
                m[a1] = w1;
                m[a2] = w2;
                TuneApply(m);
            }
        }
        TuneEach(m, names, new[] { 1080, 1040, 1020 }, seconds, kindScore, ref best, plains, watch);
        TuneApply(m);
        var all = new List<ResearchResult>();
        double sum = TuneKeep(m);
        for (int k = 0; k < 5; k++)
        {
            sum += TuneKind(k, plains, all, true);
        }
        Console.WriteLine("  TUNED " + sum.ToString("N1") + " over both calendars (" + pairs + " pairs tried):");
        for (int i = 0; i < n; i++)
        {
            Console.WriteLine("TUNEDPARAM " + names[i] + "=" + m[i]);
        }
        foreach (ResearchResult r in all)
        {
            Console.WriteLine("  TUNEDCASE " + r.Name + ": rivals " + r.Fell + ", researcher " + r.Ratio + ", tree " + r.Tree + ", payback " + r.Payback + " of " + ResearchPaybackLeast(r) + " to " + ResearchPaybackMost(r)
                              + (ResearchLossOk(r) && ResearchGainOk(r) && ResearchPaybackOk(r) && ResearchTreeOk(r) ? string.Empty : " OUT"));
        }
    }
}
