using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The three branches every tree has, the same everywhere so the desk and the screens read alike: what the product is, keeping it standing, and the buyers.</summary>
    public enum ResearchBranch
    {
        Build = 0, Run = 1, Grow = 2, Count = 3
    }

    /// <summary>The trees of technologies, one for each kind of product a lab learns about. Saved as numbers (a node's number is its tree times a hundred and its place): never renumber.</summary>
    public enum ResearchTree
    {
        None = 0, Service = 1, App = 2, Licence = 3, Model = 4, Game = 5, Count = 6
    }

    /// <summary>The figures a technology moves, each a field of <see cref="ResearchEffect"/> and read by one rule of the sector's day. Never renumbered.</summary>
    public enum ResearchChannel
    {
        Pace = 0, Faults = 1, Appeal = 2, Churn = 3, Hosting = 4, Outage = 5, Breach = 6, Tickets = 7, Reach = 8, Revenue = 9, Ads = 10, CustPace = 11, Deals = 12,
        Compute = 13, Inference = 14,
        // the game studio's figures (the Game tree): craft is in points of craft, not thousandths; each is read by the studio's rules (ResearchRules.Games)
        CraftEng = 15, CraftDesign = 16, CraftProduct = 17, WorkCut = 18, Servers = 19, Piracy = 20, Tail = 21, Hype = 22, SalesAppeal = 23, Audience = 24,
        Count = 25
    }

    /// <summary>What a node does to one figure at each of its levels: the change in thousandths at the level (not the step from the level before).</summary>
    public readonly struct NodeEffect
    {
        public readonly ResearchChannel Channel;
        public readonly int L1, L2, L3;

        public NodeEffect(ResearchChannel channel, int level1, int level2, int level3)
        {
            Channel = channel;
            L1 = level1;
            L2 = level2;
            L3 = level3;
        }

        /// <summary>The change at a level, 1 to the node's top; none below the first.</summary>
        public int At(int level) => level <= 0 ? 0 : level == 1 ? L1 : level == 2 ? L2 : L3;
    }

    /// <summary>One technology: its number, place in its tree, prerequisites, texts and what its levels do. Built once by <see cref="ResearchTable"/>.</summary>
    public sealed class ResearchNode
    {
        public readonly int Id, Tree, Branch, Tier;
        public readonly int Levels;                   // two for a tier 3 node, else three
        public readonly string NameKey, WhatKey;      // its name and one sentence in en.json
        public readonly int[] Needs;                  // prerequisites: a node, then the level it must be at, twice at most
        public readonly NodeEffect[] Effects;
        public int Index;                             // its place in ResearchCatalogue.Nodes
        public bool NeedsEngine;                      // it also needs the studio's own engine built (the engine's upgrade, 504)

        public ResearchNode(int id, int tree, int branch, int tier, string nameKey, string whatKey, int[] needs, NodeEffect[] effects)
        {
            Id = id;
            Tree = tree;
            Branch = branch;
            Tier = tier;
            Levels = tier >= 3 ? 2 : 3;
            NameKey = nameKey;
            WhatKey = whatKey;
            Needs = needs;
            Effects = effects;
        }

        /// <summary>How many prerequisites it has, 0 to 2.</summary>
        public int NeedCount => Needs.Length / 2;
    }

    /// <summary>
    /// The figures of the tech firms' labs (design 4.3 to 4.7): the technologies of the four trees a tech firm makes products of, what each costs in research points, money and
    /// days, how a lab earns its points, the generations that follow a finished tree, the rivals' labs and the value model their plans and the checks' player buy by. Research
    /// points (RP) are earned each day, in thousandths of a point where a fraction matters. Money is at the start's prices, cents. Stable numbers: a node's, a tree's and a
    /// channel's are saved, so none is ever renumbered or reused. Game-free; EconomyCheck's ResearchChecks hold it. COST: tables read by index.
    /// </summary>
    public static class ResearchCatalogue
    {
        // ---------------------------------------------------------------- the trees

        public const int Trees = 5;                   // trees in the tables (the studio's Game tree is the fifth)
        public const int ProductChannels = 15;        // the channels of the four trees of products (the first fifteen); the Game tree's ten follow them
        public const int TreeNodes = 12;              // nodes in a tree: three branches of a root, two second nodes and a third that needs two
        public const int NodesMost = 60;              // nodes a firm can own: five trees of twelve
        public const int FirmsMost = FirmsCatalogue.FirmsMost;   // firms the part keeps a lab for: the firms' own most once the product limit is gone
        public const int GensMost = 100;              // generations a tree reaches at the most: a generation's price stops growing near the eighty-fifth, so a saved figure past this is a damaged line

        /// <summary>Every node of the five trees, in tree order, twelve a tree.</summary>
        public static readonly ResearchNode[] Nodes = Index(ResearchTable.All());

        private static readonly int[] IndexById = IndexOf(Nodes);

        /// <summary>The first node of each tree in <see cref="Nodes"/> and how many it has (none for a tree whose nodes are not in the tables).</summary>
        public static readonly int[] TreeFirst = TreeAt(true), TreeCount = TreeAt(false);

        /// <summary>The node with a number, or null for one the tables do not know.</summary>
        public static ResearchNode ById(int id)
        {
            int at = id >= 0 && id < IndexById.Length ? IndexById[id] - 1 : -1;
            return at >= 0 ? Nodes[at] : null;
        }

        /// <summary>The tree a node's number is in.</summary>
        public static int TreeOfNode(int id) => id / 100;

        /// <summary>The tree of a kind of product, or none for a kind that has no tree.</summary>
        public static int TreeOf(ProductKind kind)
        {
            switch (kind)
            {
                case ProductKind.Saas: return (int)ResearchTree.Service;
                case ProductKind.App: return (int)ResearchTree.App;
                case ProductKind.Licence: return (int)ResearchTree.Licence;
                case ProductKind.Model: return (int)ResearchTree.Model;
                case ProductKind.Game: return (int)ResearchTree.Game;
                default: return (int)ResearchTree.None;
            }
        }

        /// <summary>True for a tree whose nodes are in the tables.</summary>
        public static bool Stands(int tree) => tree >= 1 && tree <= Trees && TreeCount[tree - 1] > 0;

        /// <summary>True for a node's number that is its tree's generation project: the tree times a hundred and ninety (one at a time, the generation reached in its To).</summary>
        public static bool IsGeneration(int id) => id % 100 == GenerationSlot && id / 100 >= 1 && id / 100 <= Trees;

        public const int GenerationSlot = 90;         // the place after the twelve nodes a tree's generation project is numbered at

        /// <summary>The project number a tree's generations are researched under.</summary>
        public static int GenerationId(int tree) => tree * 100 + GenerationSlot;

        // ---------------------------------------------------------------- what a level costs

        /// <summary>Research points a level costs at tiers 1, 2 and 3 (rows) for levels 1, 2 and 3 (columns; a tier 3 node has two levels), before the branch's and the tree's multipliers.</summary>
        public static readonly int[][] RpBase = { new[] { 150, 300, 600 }, new[] { 350, 700, 1400 }, new[] { 750, 1500, 0 } };

        /// <summary>Days a level takes on a bench at the same tiers and levels, at the normal pace.</summary>
        public static readonly int[][] DaysBase = { new[] { 7, 10, 14 }, new[] { 14, 21, 28 }, new[] { 21, 32, 0 } };

        /// <summary>A branch's multiplier on the points and money, thousandths, by <see cref="ResearchBranch"/>: the Run nodes are cheap because their direct returns are small.</summary>
        public static readonly int[] BranchMult = { 1000, 400, 1000 };

        /// <summary>A tree's multiplier, thousandths, by tree less one: an AI lab's work is the dearest, a game's next, licences a little over software.</summary>
        public static readonly int[] TreeMult = { 1000, 1000, 1100, 1500, 1300 };

        public const int DollarsPerRp = 15;           // dollars of the lab's money a research point costs at the start's prices: a lab's tools, data and time on the cloud
        public const int CentsPerRp = DollarsPerRp * 100;   // ...in cents
        public const int BulkOff = 50;                // thousandths off the points and money for each level past the first that one project reaches: the price of one set-up, not of a loop
        public const int PaceNormal = 0, PaceFast = 1, PaceRush = 2, Paces = 3;   // how a project is run: research points buy days

        /// <summary>The days a project takes at each pace, thousandths of the normal days.</summary>
        public static readonly int[] PaceDays = { 1000, 600, 350 };

        /// <summary>The research points a project costs at each pace, thousandths of the normal points (the money never changes with the pace).</summary>
        public static readonly int[] PaceRp = { 1000, 1500, 2500 };

        public const int RushDaysLeast = 3;           // days: the fewest a rushed project takes
        public const int GenerationBase = 3000;       // research points the first generation of a tree costs, before the tree's multiplier
        public const int GenerationGrowth = 1300;     // thousandths: each generation costs this much of the last, so the sum never runs away and the lab is never idle
        public const long GenerationMost = 10000000000000L;   // research points: where a generation's price stops growing, far past anything a lab earns, so it never overflows
        public const int GenerationDays = 30;         // days a generation takes at the normal pace
        public const int GenerationPace = 10;         // thousandths of feature points each generation adds...
        public const int GenerationAppeal = 5;        // ...and of raw appeal (which goes through the curve with the nodes')

        // The appeal curve: the one channel that stacks without a top in the rule, so it goes through the mod's own curve (SectorRules.Lift): 500 x a / (a + 500).
        public const int AppealHalf = 500, AppealGain = 500;   // thousandths: the raw sum at which half the gain is reached, and the most appeal research ever adds

        // ---------------------------------------------------------------- how a lab earns its points

        public const int ShareStep = 100;             // thousandths of a firm's engineers' points each step of the research share takes
        public const int ShareMost = 4;               // steps: 0, 10, 20, 30 or 40 per cent of the engineers

        /// <summary>
        /// A lab's bonus by kind of firm, thousandths: an AI lab researches best, a software studio and a game studio a little better than the rest (a support company among the rest).
        /// </summary>
        public static readonly int[] KindBonus = { 565, 565, 514, 514, 642, 514, 514, 514 };

        /// <summary>The thousandths of a point a professional's day puts into the lab as well as the products, by role: scientists most, machine learning engineers and data scientists less.</summary>
        public static int LabWeight(int role)
        {
            return role == TalentCatalogue.ResearchScientist ? 600 : role == TalentCatalogue.MlEngineer || role == TalentCatalogue.DataScientist ? 250 : 0;
        }

        public const int ReviewDays = 14;             // days a review's lift lasts, and between reviews
        public const int ReviewLift = 150;            // thousandths more research points while a review's lift lasts
        public const int AdriftDays = 28;             // days after the last review (or the lab's first) before a lab drifts
        public const int Adrift = 100;                // thousandths fewer research points while it drifts
        public const int SteerCut = 150;              // thousandths fewer days a project of the branch a review pushed takes while that lasts
        public const int HardSteady = 0, HardCrash = 1, HardCareful = 2, Hards = 3;   // how hard a review pushes the lab

        /// <summary>The research points a day by how hard the lab is pushed, thousandths: a crash 30 per cent more, being careful 10 per cent less.</summary>
        public static readonly int[] HardPoints = { 1000, 1300, 900 };

        /// <summary>The technical debt a review's push leaves on its firm, thousandths: a crash adds 60 and being careful pays down 40.</summary>
        public static readonly int[] HardDebt = { 0, 60, -40 };

        public const int ToldAfford = 1;              // the notice that the bank can pay for a first technology has been told (a bit of LabFirm.Told)
        public const int DebtCareful = 400;           // thousandths of technical debt over which a manager's review is careful, never a crash
        public const int BenchPeople = 15;            // professionals at a firm for each bench beyond the first
        public const int Stored = FirmsMost * (NodesMost + BenchesMost + 1);   // records the save reads back: a lab, its sixty nodes and its projects for every firm
        public const int BenchesMost = 4;             // projects a lab runs at once, at the most
        public const int PoolMost = 500;              // thousandths of a firm's own points that labs pooled by a holding may add at the most
        public const int HeritagePerFeature = 20;     // research points a firm's first lab is given for each feature of its products: the work they took counts as learning
        public const int HeritageMost = 1500;         // research points: the most that is given, once
        public const int HeritageGame = 25;           // features a studio's game on sale or being built counts as for the heritage: about that much learning went into it

        // ---------------------------------------------------------------- the rivals' labs

        public const int RivalLabShare = 30;          // thousandths of a rival's points a day that go into its lab, carved from the three quarters not modelled as feature work
        public const int RivalGraceDays = 180;        // days of its own lab income a rival's lab starts behind: nothing counts for half a year
        public const int RivalStopTier = 2;           // the highest tier a rival researches...
        public const int RivalStopLevel = 2;          // ...and the highest level: a rival's lab has no desk, no money and no generations, so it stops here
        public const int RivalPlanSteps = 18;         // a plan's steps: nine nodes of tiers 1 and 2, two levels each

        /// <summary>
        /// How much of a step's change a rival's research gives its product, a channel at a time, thousandths: a rival has no desk to put its money where it matters, so its technologies work at a
        /// part of what a player's do. Set by the balance check (a firm that does not research loses at most 8 per cent of its ten-year profit to the rivals' labs).
        /// </summary>
        public static readonly int[] RivalMille = { 626, 626, 390, 626, 626, 626, 626, 626, 626, 626, 626, 626, 626, 626, 626, 1000, 1000, 1000, 1000, 1000, 1000, 1000, 1000, 1000, 1000 };

        /// <summary>The figures a rival has (one bit a channel): the rest, its money, are not modelled, so those channels are the player's alone.</summary>
        public const int RivalChannels = (1 << (int)ResearchChannel.Pace) | (1 << (int)ResearchChannel.Faults) | (1 << (int)ResearchChannel.Appeal) | (1 << (int)ResearchChannel.Churn)
                                         | (1 << (int)ResearchChannel.Outage) | (1 << (int)ResearchChannel.Reach) | (1 << (int)ResearchChannel.CustPace) | (1 << (int)ResearchChannel.Compute);

        public const int Styles = 15;                 // the plans' styles: a company each (the first twelve, in the order of HiringCatalogue.RivalFirms) and three for startups

        /// <summary>
        /// The weight a rival's style gives each branch (Build, Run, Grow), thousandths, by style: the first twelve are the companies of HiringCatalogue.RivalFirms (the ones that sell
        /// software lean as the design says: Codeharbour Software Run and Build, Abacus Lane Grow, Shopfront Online Grow and Run, Tallyrow Analytics Build, Signpost Search Build and
        /// Grow, Ledgerline Payments Run), the last three a startup's by its number's remainder over three.
        /// </summary>
        public static readonly int[][] StyleWeights =
        {
            new[] { 1200, 1200, 600 }, new[] { 1000, 1000, 1000 }, new[] { 700, 700, 1600 }, new[] { 600, 1300, 1300 }, new[] { 1000, 1000, 1000 }, new[] { 1600, 700, 700 },
            new[] { 1300, 600, 1300 }, new[] { 1000, 1000, 1000 }, new[] { 1000, 1000, 1000 }, new[] { 700, 1600, 700 }, new[] { 1000, 1000, 1000 }, new[] { 1000, 1000, 1000 },
            new[] { 1200, 900, 900 }, new[] { 900, 1200, 900 }, new[] { 900, 900, 1200 }
        };

        /// <summary>
        /// What a thousandth of change in each channel is worth, in millionths of a product's daily takings (the design's value model: appeal 0.9 per cent of takings for ten thousandths,
        /// awareness 2.6, revenue 1.0, build pace 0.22, and so on); a minus is a figure that is better lower. It orders what a rival's plan and the checks' player buy first. The balance
        /// itself is measured with EconomyCheck's sims (--research print), never read from this table.
        /// </summary>
        public static readonly int[] ChannelValue = { 220, -40, 900, -70, -25, -6, -7, -60, 2600, 1000, 150, 50, 600, 150, -40, 900, 900, 900, -900, -25, -200, 700, 400, 900, 1000 };

        // ---------------------------------------------------------------- the texts of the channels (the plain name of the figure a technology moves)

        /// <summary>The key of each channel's plain name in en.json, by <see cref="ResearchChannel"/>.</summary>
        public static readonly string[] ChannelKeys =
        {
            "reallife_research_channel_pace", "reallife_research_channel_faults", "reallife_research_channel_appeal", "reallife_research_channel_churn",
            "reallife_research_channel_hosting", "reallife_research_channel_outage", "reallife_research_channel_breach", "reallife_research_channel_tickets",
            "reallife_research_channel_reach", "reallife_research_channel_revenue", "reallife_research_channel_ads", "reallife_research_channel_custpace",
            "reallife_research_channel_deals", "reallife_research_channel_compute", "reallife_research_channel_inference",
            "reallife_research_channel_craft_eng", "reallife_research_channel_craft_design", "reallife_research_channel_craft_product", "reallife_research_channel_workcut",
            "reallife_research_channel_servers", "reallife_research_channel_piracy", "reallife_research_channel_tail", "reallife_research_channel_hype",
            "reallife_research_channel_salesappeal", "reallife_research_channel_audience"
        };

        /// <summary>The key of each tree's name in en.json, by tree less one.</summary>
        public static readonly string[] TreeKeys =
        {
            "reallife_research_tree_1", "reallife_research_tree_2", "reallife_research_tree_3", "reallife_research_tree_4", "reallife_research_tree_5"
        };

        // ---------------------------------------------------------------- costs

        /// <summary>The research points a node's level costs, 0 for a level it does not have.</summary>
        public static long LevelRp(ResearchNode node, int level)
        {
            if (node == null || level < 1 || level > node.Levels)
            {
                return 0;
            }
            return (long)RpBase[node.Tier - 1][level - 1] * BranchMult[node.Branch] / 1000 * TreeMult[node.Tree - 1] / 1000;
        }

        /// <summary>The days a node's level takes at the normal pace, 0 for a level it does not have.</summary>
        public static int LevelDays(ResearchNode node, int level)
        {
            return node == null || level < 1 || level > node.Levels ? 0 : DaysBase[node.Tier - 1][level - 1];
        }

        /// <summary>The research points a tree's generation costs, thousandths of the tree's multiplier applied: each dearer than the last, to <see cref="GenerationMost"/>.</summary>
        public static long GenerationRp(int tree, int generation)
        {
            long rp = GenerationBase;
            for (int g = 1; g < generation && rp < GenerationMost; g++)
            {
                rp = Math.Min(GenerationMost, rp * GenerationGrowth / 1000);
            }
            return rp * TreeMult[Math.Max(1, Math.Min(Trees, tree)) - 1] / 1000;
        }

        // ---------------------------------------------------------------- which firms research

        /// <summary>True when a kind of firm makes a product of a tree that stands in the tables: only those have a lab (a design studio makes none).</summary>
        public static bool Researches(int firmKind)
        {
            if (firmKind < 0 || firmKind >= FirmsCatalogue.MakesProducts.Length)
            {
                return false;
            }
            for (int k = 0; k < (int)ProductKind.Count; k++)
            {
                if ((FirmsCatalogue.MakesProducts[firmKind] & (1 << k)) != 0 && Stands(TreeOf((ProductKind)k)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True when a kind of firm makes a product of a tree's kind: only then can its lab research that tree (a software studio has no Game tree, a studio none of the others).</summary>
        public static bool MakesTree(int firmKind, int tree)
        {
            if (firmKind < 0 || firmKind >= FirmsCatalogue.MakesProducts.Length)
            {
                return false;
            }
            for (int k = 0; k < (int)ProductKind.Count; k++)
            {
                if ((FirmsCatalogue.MakesProducts[firmKind] & (1 << k)) != 0 && TreeOf((ProductKind)k) == tree && tree != (int)ResearchTree.None)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- the tables, built once

        private static ResearchNode[] Index(ResearchNode[] nodes)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                nodes[i].Index = i;
            }
            return nodes;
        }

        private static int[] IndexOf(ResearchNode[] nodes)
        {
            var at = new int[(Trees + 1) * 100];
            for (int i = 0; i < nodes.Length; i++)
            {
                at[nodes[i].Id] = i + 1;
            }
            return at;
        }

        private static int[] TreeAt(bool first)
        {
            var at = new int[Trees];
            for (int tree = 1; tree <= Trees; tree++)
            {
                int start = -1, count = 0;
                for (int i = 0; i < Nodes.Length; i++)
                {
                    if (Nodes[i].Tree == tree)
                    {
                        start = start < 0 ? i : start;
                        count++;
                    }
                }
                at[tree - 1] = first ? Math.Max(0, start) : count;
            }
            return at;
        }
    }
}
