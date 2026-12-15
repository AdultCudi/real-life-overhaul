namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The technologies of the labs, written out one row each: the five trees a tech firm makes products of (Service, App, Licence and Model, and the game studio's Game tree),
    /// twelve nodes a tree, three branches of four. A node is its number (the tree times a hundred and its place), its branch and tier, the node
    /// and level each prerequisite is, and what each of its levels does to which figure, in thousandths (<see cref="ResearchEffect"/>). The
    /// numbers are the design's tables as the balance checks measured them (see <see cref="ResearchCatalogue"/>). A node's name and its one sentence are texts of
    /// the mod. Game-free. COST: built once, when first read.
    /// </summary>
    internal static class ResearchTable
    {
        private const int Svc = (int)ResearchTree.Service, App = (int)ResearchTree.App, Lic = (int)ResearchTree.Licence, Mod = (int)ResearchTree.Model, Gam = (int)ResearchTree.Game;
        private const int Bld = (int)ResearchBranch.Build, Run = (int)ResearchBranch.Run, Gro = (int)ResearchBranch.Grow;
        private const int Pace = (int)ResearchChannel.Pace, Faults = (int)ResearchChannel.Faults, Appeal = (int)ResearchChannel.Appeal;
        private const int Churn = (int)ResearchChannel.Churn, Hosting = (int)ResearchChannel.Hosting, Outage = (int)ResearchChannel.Outage;
        private const int Breach = (int)ResearchChannel.Breach, Tickets = (int)ResearchChannel.Tickets, Reach = (int)ResearchChannel.Reach;
        private const int Revenue = (int)ResearchChannel.Revenue, Ads = (int)ResearchChannel.Ads, CustPace = (int)ResearchChannel.CustPace;
        private const int Deals = (int)ResearchChannel.Deals, Compute = (int)ResearchChannel.Compute, Inference = (int)ResearchChannel.Inference;
        private const int CraftEng = (int)ResearchChannel.CraftEng, CraftDesign = (int)ResearchChannel.CraftDesign, CraftProduct = (int)ResearchChannel.CraftProduct;
        private const int WorkCut = (int)ResearchChannel.WorkCut, Servers = (int)ResearchChannel.Servers, Piracy = (int)ResearchChannel.Piracy, Tail = (int)ResearchChannel.Tail;
        private const int Hype = (int)ResearchChannel.Hype, SalesAppeal = (int)ResearchChannel.SalesAppeal, Audience = (int)ResearchChannel.Audience;

        /// <summary>Every node of the five trees, in tree order.</summary>
        internal static ResearchNode[] All()
        {
            return new[]
            {
                // Tree 1, Service
                N(101, Svc, Bld, 1, "reallife_research_node_101", "reallife_research_what_101",
                    E(Pace, 46, 80, 115)),
                N(102, Svc, Bld, 2, "reallife_research_node_102", "reallife_research_what_102", Needs(101, 1),
                    E(Appeal, 7, 13, 20), E(Hosting, 12, 23, 34)),
                N(103, Svc, Bld, 2, "reallife_research_node_103", "reallife_research_what_103", Needs(101, 1),
                    E(Faults, -64, -116, -170), E(Appeal, 2, 4, 7)),
                N(104, Svc, Bld, 3, "reallife_research_node_104", "reallife_research_what_104", Needs(102, 2, 103, 1),
                    E(Appeal, 13, 25), E(Tickets, 29, 57)),
                N(105, Svc, Run, 1, "reallife_research_node_105", "reallife_research_what_105",
                    E(Hosting, -50, -87, -124), E(Appeal, 2, 4, 7)),
                N(106, Svc, Run, 2, "reallife_research_node_106", "reallife_research_what_106", Needs(105, 1),
                    E(Outage, -124, -203, -283), E(CustPace, 56, 102, 149), E(Appeal, 2, 4, 7), E(Hosting, 12, 23, 34)),
                N(107, Svc, Run, 2, "reallife_research_node_107", "reallife_research_what_107", Needs(105, 1),
                    E(Breach, -155, -261, -367), E(Appeal, 7, 13, 20), E(Pace, -10, -16, -21)),
                N(108, Svc, Run, 3, "reallife_research_node_108", "reallife_research_what_108", Needs(106, 1, 107, 1),
                    E(Tickets, -72, -136), E(Churn, -31, -60), E(Appeal, 4, 9)),
                N(109, Svc, Gro, 1, "reallife_research_node_109", "reallife_research_what_109",
                    E(Churn, -33, -56, -79), E(Appeal, 2, 4, 7), E(Breach, 47, 69, 90)),
                N(110, Svc, Gro, 2, "reallife_research_node_110", "reallife_research_what_110", Needs(109, 1),
                    E(Reach, 4, 7, 11)),
                N(111, Svc, Gro, 2, "reallife_research_node_111", "reallife_research_what_111", Needs(109, 1),
                    E(Revenue, 18, 33, 48), E(Churn, 16, 25, 35)),
                N(112, Svc, Gro, 3, "reallife_research_node_112", "reallife_research_what_112", Needs(111, 2),
                    E(Revenue, 25, 48), E(Appeal, 4, 9)),
                // Tree 2, App
                N(201, App, Bld, 1, "reallife_research_node_201", "reallife_research_what_201",
                    E(Pace, 64, 115, 121)),
                N(202, App, Bld, 2, "reallife_research_node_202", "reallife_research_what_202", Needs(201, 1),
                    E(Appeal, 2, 5, 6), E(Hosting, 10, 20, 22)),
                N(203, App, Bld, 2, "reallife_research_node_203", "reallife_research_what_203", Needs(201, 1),
                    E(Faults, -53, -102, -108), E(Appeal, 1, 2, 2)),
                N(204, App, Bld, 3, "reallife_research_node_204", "reallife_research_what_204", Needs(202, 2, 203, 1),
                    E(Appeal, 2, 3), E(Tickets, 11, 13)),
                N(205, App, Run, 1, "reallife_research_node_205", "reallife_research_what_205",
                    E(Hosting, -91, -165, -174), E(Appeal, 2, 3, 4)),
                N(206, App, Run, 2, "reallife_research_node_206", "reallife_research_what_206", Needs(205, 1),
                    E(Outage, -105, -178, -187), E(CustPace, 11, 23, 25), E(Appeal, 1, 2, 2), E(Pace, -7, -11, -12)),
                N(207, App, Run, 2, "reallife_research_node_207", "reallife_research_what_207", Needs(205, 1),
                    E(Breach, -132, -230, -241), E(Appeal, 2, 5, 6), E(Pace, -7, -11, -12)),
                N(208, App, Run, 3, "reallife_research_node_208", "reallife_research_what_208", Needs(206, 1, 207, 1),
                    E(Tickets, -25, -28), E(Churn, -3, -4), E(Appeal, 1, 1)),
                N(209, App, Gro, 1, "reallife_research_node_209", "reallife_research_what_209",
                    E(Churn, -15, -27, -29), E(Appeal, 2, 3, 4), E(Breach, 89, 131, 136)),
                N(210, App, Gro, 2, "reallife_research_node_210", "reallife_research_what_210", Needs(209, 1),
                    E(Reach, 2, 3, 4)),
                N(211, App, Gro, 2, "reallife_research_node_211", "reallife_research_what_211", Needs(209, 1),
                    E(Ads, 33, 64, 68), E(Churn, 3, 6, 7)),
                N(212, App, Gro, 3, "reallife_research_node_212", "reallife_research_what_212", Needs(210, 2),
                    E(Reach, 1, 2), E(CustPace, 10, 11), E(Appeal, 1, 1)),
                // Tree 3, Licence
                N(301, Lic, Bld, 1, "reallife_research_node_301", "reallife_research_what_301",
                    E(Pace, 53, 93, 134)),
                N(302, Lic, Bld, 2, "reallife_research_node_302", "reallife_research_what_302", Needs(301, 1),
                    E(Appeal, 28, 54, 79), E(Tickets, 12, 22, 32)),
                N(303, Lic, Bld, 2, "reallife_research_node_303", "reallife_research_what_303", Needs(301, 1),
                    E(Faults, -59, -110, -162), E(Appeal, 9, 18, 26)),
                N(304, Lic, Bld, 3, "reallife_research_node_304", "reallife_research_what_304", Needs(302, 2, 303, 1),
                    E(Appeal, 53, 94), E(Deals, 143, 271)),
                N(305, Lic, Run, 1, "reallife_research_node_305", "reallife_research_what_305",
                    E(Hosting, -49, -87, -124), E(Appeal, 10, 18, 28)),
                N(306, Lic, Run, 2, "reallife_research_node_306", "reallife_research_what_306", Needs(305, 1),
                    E(Outage, -116, -193, -270), E(Churn, -22, -40, -59), E(Appeal, 9, 18, 26)),
                N(307, Lic, Run, 2, "reallife_research_node_307", "reallife_research_what_307", Needs(305, 1),
                    E(Breach, -146, -248, -351), E(Appeal, 28, 54, 79), E(Pace, -12, -17, -23)),
                N(308, Lic, Run, 3, "reallife_research_node_308", "reallife_research_what_308", Needs(306, 1, 307, 1),
                    E(Tickets, -66, -127), E(Appeal, 17, 34)),
                N(309, Lic, Gro, 1, "reallife_research_node_309", "reallife_research_what_309",
                    E(Churn, -33, -57, -82), E(Appeal, 10, 18, 28), E(Breach, 47, 69, 90)),
                N(310, Lic, Gro, 2, "reallife_research_node_310", "reallife_research_what_310", Needs(309, 1),
                    E(Reach, 5, 10, 15)),
                N(311, Lic, Gro, 2, "reallife_research_node_311", "reallife_research_what_311", Needs(309, 1),
                    E(Revenue, 46, 85, 125), E(Churn, 16, 24, 34)),
                N(312, Lic, Gro, 3, "reallife_research_node_312", "reallife_research_what_312", Needs(310, 2),
                    E(Deals, 214, 407), E(Reach, 10, 20)),
                // Tree 4, Model
                N(401, Mod, Bld, 1, "reallife_research_node_401", "reallife_research_what_401",
                    E(Compute, 67, 134, 201)),
                N(402, Mod, Bld, 2, "reallife_research_node_402", "reallife_research_what_402", Needs(401, 1),
                    E(Appeal, 16, 32, 49), E(Inference, 60, 120, 180)),
                N(403, Mod, Bld, 2, "reallife_research_node_403", "reallife_research_what_403", Needs(401, 1),
                    E(Faults, -60, -120, -180), E(Appeal, 5, 11, 16)),
                N(404, Mod, Bld, 3, "reallife_research_node_404", "reallife_research_what_404", Needs(402, 2, 403, 1),
                    E(Appeal, 31, 56), E(Inference, 113, 227)),
                N(405, Mod, Run, 1, "reallife_research_node_405", "reallife_research_what_405",
                    E(Hosting, -54, -101, -148), E(Appeal, 6, 12, 18)),
                N(406, Mod, Run, 2, "reallife_research_node_406", "reallife_research_what_406", Needs(405, 1),
                    E(Inference, -90, -180, -271)),
                N(407, Mod, Run, 2, "reallife_research_node_407", "reallife_research_what_407", Needs(405, 1),
                    E(Breach, -150, -271, -391), E(Appeal, 16, 32, 49), E(Pace, -10, -15, -20)),
                N(408, Mod, Run, 3, "reallife_research_node_408", "reallife_research_what_408", Needs(406, 1, 407, 1),
                    E(Outage, -170, -284), E(CustPace, 109, 219), E(Appeal, 10, 20)),
                N(409, Mod, Gro, 1, "reallife_research_node_409", "reallife_research_what_409",
                    E(Churn, -39, -71, -103), E(Appeal, 6, 12, 18), E(Breach, 54, 80, 107)),
                N(410, Mod, Gro, 2, "reallife_research_node_410", "reallife_research_what_410", Needs(409, 1),
                    E(Reach, 5, 10, 15)),
                N(411, Mod, Gro, 2, "reallife_research_node_411", "reallife_research_what_411", Needs(409, 1),
                    E(Revenue, 13, 26, 39), E(Inference, 30, 60, 90)),
                N(412, Mod, Gro, 3, "reallife_research_node_412", "reallife_research_what_412", Needs(410, 2),
                    E(Reach, 9, 18), E(CustPace, 109, 219)),
                // Tree 5, Game: a game studio's games, read by the studio's rules (the craft figures are thousandths of a point of craft, the rest thousandths of their figure)
                N(501, Gam, Bld, 1, "reallife_research_node_501", "reallife_research_what_501",
                    E(CraftEng, 200, 300, 500)),
                N(502, Gam, Bld, 2, "reallife_research_node_502", "reallife_research_what_502", Needs(501, 1),
                    E(CraftDesign, 200, 300, 500)),
                N(503, Gam, Bld, 2, "reallife_research_node_503", "reallife_research_what_503", Needs(501, 1),
                    E(CraftProduct, 200, 300, 500)),
                Engine(N(504, Gam, Bld, 3, "reallife_research_node_504", "reallife_research_what_504", Needs(501, 2, 502, 1),
                    E(CraftEng, 200, 300), E(WorkCut, -20, -35))),
                N(505, Gam, Run, 1, "reallife_research_node_505", "reallife_research_what_505",
                    E(Faults, -30, -50, -70)),
                N(506, Gam, Run, 2, "reallife_research_node_506", "reallife_research_what_506", Needs(505, 1),
                    E(Servers, -100, -175, -250)),
                N(507, Gam, Run, 2, "reallife_research_node_507", "reallife_research_what_507", Needs(505, 1),
                    E(Piracy, -35, -65, -90)),
                N(508, Gam, Run, 3, "reallife_research_node_508", "reallife_research_what_508", Needs(506, 1, 507, 1),
                    E(Tail, 10, 20)),
                N(509, Gam, Gro, 1, "reallife_research_node_509", "reallife_research_what_509",
                    E(Hype, 50, 100, 150)),
                N(510, Gam, Gro, 2, "reallife_research_node_510", "reallife_research_what_510", Needs(509, 1),
                    E(SalesAppeal, 10, 20, 30)),
                N(511, Gam, Gro, 2, "reallife_research_node_511", "reallife_research_what_511", Needs(509, 1),
                    E(Audience, 10, 15, 20)),
                N(512, Gam, Gro, 3, "reallife_research_node_512", "reallife_research_what_512", Needs(510, 2, 511, 1),
                    E(Tail, 10, 20), E(SalesAppeal, 5, 10)),
            };
        }

        // A node: its number, tree, branch and tier, its two texts' keys, its prerequisites (Needs) and its effects.
        private static ResearchNode N(int id, int tree, int branch, int tier, string nameKey, string whatKey, params NodeEffect[] effects)
        {
            return new ResearchNode(id, tree, branch, tier, nameKey, whatKey, NoNeeds, effects);
        }

        private static ResearchNode N(int id, int tree, int branch, int tier, string nameKey, string whatKey, int[] needs, params NodeEffect[] effects)
        {
            return new ResearchNode(id, tree, branch, tier, nameKey, whatKey, needs, effects);
        }

        private static readonly int[] NoNeeds = new int[0];

        // A node that also needs the studio's own engine built (the upgrade of it).
        private static ResearchNode Engine(ResearchNode node)
        {
            node.NeedsEngine = true;
            return node;
        }

        // One prerequisite, or two: the node, then the level it must be at.
        private static int[] Needs(int node, int level) => new[] { node, level };

        private static int[] Needs(int node, int level, int other, int otherLevel) => new[] { node, level, other, otherLevel };

        // What a node does to a figure (a channel) at its levels; a tier 3 node has two, and the third is left out.
        private static NodeEffect E(int channel, int level1, int level2, int level3 = 0) => new NodeEffect((ResearchChannel)channel, level1, level2, level3);
    }
}
