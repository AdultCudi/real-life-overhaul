using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The order a rival researches in, for one style of company and one tree: the nine technologies of tiers 1 and 2, two levels each, eighteen steps, each with the research points
    /// that have been earned in all when it is done. The same table on every machine: it is worked out from the catalogue alone, with no roll and no state.
    /// </summary>
    public sealed class RivalPlan
    {
        public readonly int[] Node = new int[ResearchCatalogue.RivalPlanSteps];       // the technology of each step
        public readonly int[] Level = new int[ResearchCatalogue.RivalPlanSteps];      // the level that step takes it to
        public readonly long[] Total = new long[ResearchCatalogue.RivalPlanSteps];    // the research points earned in all by the end of the step
        public int Count;                                                             // steps in the plan
    }

    public static partial class ResearchRules
    {
        public const long RivalLabMost = 1000000000000L;   // thousandths of a research point: a rival's lab stops growing here, far past the end of any plan, so it never overflows

        private static readonly RivalPlan[][] Plans = BuildPlans();

        // ---------------------------------------------------------------- who a rival is

        /// <summary>The style a rival researches in: its company's (the order of HiringCatalogue.RivalFirms), or one of three a startup's number picks.</summary>
        public static int StyleOf(RivalProduct r)
        {
            return r.Company >= 0 ? Math.Min(r.Company, ResearchCatalogue.Styles - 4) : ResearchCatalogue.Styles - 3 + Math.Abs(r.Id % 3);
        }

        /// <summary>The tree a market's products are researched in: software for businesses, people and companies the Service tree, apps the App tree, licences the Licence, AI the Model.</summary>
        public static int TreeOfMarket(int market)
        {
            switch ((SectorMarket)Math.Max(0, Math.Min((int)SectorMarket.Count - 1, market)))
            {
                case SectorMarket.Apps: return (int)ResearchTree.App;
                case SectorMarket.Licences: return (int)ResearchTree.Licence;
                case SectorMarket.ConsumerAi:
                case SectorMarket.BusinessAi:
                case SectorMarket.EnterpriseAi:
                    return (int)ResearchTree.Model;
                default: return (int)ResearchTree.Service;
            }
        }

        /// <summary>The plan for a style in a tree.</summary>
        public static RivalPlan PlanOf(int style, int tree)
        {
            return Plans[Math.Max(0, Math.Min(ResearchCatalogue.Styles - 1, style))][Math.Max(1, Math.Min(ResearchCatalogue.Trees, tree)) - 1];
        }

        // ---------------------------------------------------------------- what a rival's lab has learned

        /// <summary>The steps of its plan a rival has done: those whose points have been earned (a lab still in its grace, below nothing, has done none).</summary>
        public static int Held(RivalProduct r)
        {
            if (r.Lab < 1000)
            {
                return 0;
            }
            RivalPlan plan = PlanOf(StyleOf(r), TreeOfMarket(r.Market));
            int held = 0;
            while (held < plan.Count && plan.Total[held] * 1000 <= r.Lab)
            {
                held++;
            }
            return held;
        }

        /// <summary>
        /// What a rival's research does to its product: the changes of the steps it has done, to the channels a rival has (<see cref="ResearchCatalogue.RivalChannels"/>) at the part
        /// of their change a rival's research gives (<see cref="ResearchCatalogue.RivalMille"/>), its appeal through the same curve as the player's. All zero before its first step.
        /// </summary>
        public static ResearchEffect RivalEdge(RivalProduct r)
        {
            var e = new ResearchEffect();
            int held = Held(r);
            if (held == 0)
            {
                return e;
            }
            RivalPlan plan = PlanOf(StyleOf(r), TreeOfMarket(r.Market));
            long appeal = 0;
            for (int s = 0; s < held; s++)
            {
                ResearchNode node = ResearchCatalogue.ById(plan.Node[s]);
                for (int k = 0; k < node.Effects.Length; k++)
                {
                    NodeEffect x = node.Effects[k];
                    int change = x.At(plan.Level[s]) - x.At(plan.Level[s] - 1);
                    if ((ResearchCatalogue.RivalChannels & (1 << (int)x.Channel)) == 0)
                    {
                        continue;
                    }
                    if (x.Channel == ResearchChannel.Appeal)
                    {
                        appeal += change;
                    }
                    else
                    {
                        e.Add(x.Channel, change);
                    }
                }
            }
            for (int c = 0; c < (int)ResearchChannel.Count; c++)
            {
                if (c != (int)ResearchChannel.Appeal && ResearchCatalogue.RivalMille[c] != 1000)
                {
                    var channel = (ResearchChannel)c;
                    e.Add(channel, (int)((long)e.Get(channel) * ResearchCatalogue.RivalMille[c] / 1000) - e.Get(channel));
                }
            }
            e.Appeal = SectorRules.Lift(appeal * ResearchCatalogue.RivalMille[(int)ResearchChannel.Appeal] / 1000, ResearchCatalogue.AppealHalf, ResearchCatalogue.AppealGain);
            return e;
        }

        // ---------------------------------------------------------------- a rival's lab fills

        /// <summary>
        /// What a rival's lab starts behind, thousandths of a research point: <see cref="ResearchCatalogue.RivalGraceDays"/> days of its own income at the moment it is set, so its
        /// research counts from half a year on at the rates the design works through. A product made later is made with the same.
        /// </summary>
        public static long Grace(SectorFile f, RivalProduct r)
        {
            return (long)SectorRules.RivalPoints(f, r) * ResearchCatalogue.RivalLabShare * ResearchCatalogue.RivalGraceDays;
        }

        /// <summary>Every rival product's lab set behind by its grace: the first day the part runs on a save, or on a startup's product made since.</summary>
        public static void RivalsStart(SectorFile f)
        {
            for (int i = 0; i < f.Rivals.Count; i++)
            {
                f.Rivals[i].Lab = -Grace(f, f.Rivals[i]);
            }
        }

        /// <summary>
        /// A rival's day in its lab, on the host or a lone player only: its points a day times <see cref="ResearchCatalogue.RivalLabShare"/> go into the lab, in thousandths of a
        /// research point (so a startup's 24 points are 0.72 of a point a day and none is lost). A step it finishes is noted for the director to tell.
        /// </summary>
        public static void LabDay(SectorFile f, RivalProduct r, int index, List<RivalNote> notes)
        {
            int before = Held(r);
            r.Lab = Math.Min(RivalLabMost, r.Lab + (long)SectorRules.RivalPoints(f, r) * ResearchCatalogue.RivalLabShare);
            int after = Held(r);
            if (after > before)
            {
                notes?.Add(new RivalNote { Rival = index, Kind = SectorRules.NoteResearched, Detail = after - 1 });
            }
        }

        // ---------------------------------------------------------------- the plans

        // The plans of every style in every tree (Plan makes one, and the checks make it again to hold it to the table): each step the best of those open to it (a technology of tiers 1 and 2,
        // its prerequisites done, not past level 2) by the value its
        // channels have for a rival, weighed by the style's branch, for each research point it costs; a tie goes to the cheaper step and then the lower number.
        private static RivalPlan[][] BuildPlans()
        {
            var plans = new RivalPlan[ResearchCatalogue.Styles][];
            for (int style = 0; style < plans.Length; style++)
            {
                plans[style] = new RivalPlan[ResearchCatalogue.Trees];
            }
            Replan(plans);
            return plans;
        }

        // Makes every plan again from the catalogue as it stands: the first time at start, and again when a check has changed the tables to see what they would do.
        internal static void Replan(RivalPlan[][] plans = null)
        {
            plans = plans ?? Plans;
            for (int style = 0; style < plans.Length; style++)
            {
                for (int tree = 1; tree <= ResearchCatalogue.Trees; tree++)
                {
                    plans[style][tree - 1] = ResearchCatalogue.Stands(tree) && tree != (int)ResearchTree.Game ? Plan(style, tree) : new RivalPlan();   // no rival company makes games the labs know of
                }
            }
        }

        internal static RivalPlan Plan(int style, int tree)
        {
            var plan = new RivalPlan();
            int first = ResearchCatalogue.TreeFirst[tree - 1], count = ResearchCatalogue.TreeCount[tree - 1];
            var level = new int[count];
            long total = 0;
            for (int step = 0; step < ResearchCatalogue.RivalPlanSteps; step++)
            {
                int best = -1;
                long bestScore = long.MinValue, bestRp = 0;
                for (int k = 0; k < count; k++)
                {
                    ResearchNode n = ResearchCatalogue.Nodes[first + k];
                    int next = level[k] + 1;
                    if (n.Tier > ResearchCatalogue.RivalStopTier || next > ResearchCatalogue.RivalStopLevel || !Done(n, level, first))
                    {
                        continue;
                    }
                    long rp = ResearchCatalogue.LevelRp(n, next);
                    long score = StepValue(n, next, ResearchCatalogue.RivalChannels) * ResearchCatalogue.StyleWeights[style][n.Branch] / 1000 * 1000000 / Math.Max(1L, rp);
                    if (score > bestScore || (score == bestScore && rp < bestRp))
                    {
                        best = k;
                        bestScore = score;
                        bestRp = rp;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                level[best]++;
                total += bestRp;
                plan.Node[step] = ResearchCatalogue.Nodes[first + best].Id;
                plan.Level[step] = level[best];
                plan.Total[step] = total;
                plan.Count = step + 1;
            }
            return plan;
        }

        // Whether a node's prerequisites are at their levels in a plan's picture of a tree (a level for each node of it, in the tree's order).
        private static bool Done(ResearchNode n, int[] level, int first)
        {
            for (int i = 0; i + 1 < n.Needs.Length; i += 2)
            {
                if (level[ResearchCatalogue.ById(n.Needs[i]).Index - first] < n.Needs[i + 1])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>What one more level of a node is worth over the channels in a mask: each channel's change at the level, times its value (millionths of daily takings a thousandth).</summary>
        public static long StepValue(ResearchNode n, int level, int channels)
        {
            long value = 0;
            for (int k = 0; k < n.Effects.Length; k++)
            {
                NodeEffect x = n.Effects[k];
                if ((channels & (1 << (int)x.Channel)) != 0)
                {
                    value += (long)(x.At(level) - x.At(level - 1)) * ResearchCatalogue.ChannelValue[(int)x.Channel];
                }
            }
            return value;
        }
    }
}
