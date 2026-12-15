using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A technology a firm's lab owns: its number and the level it has reached (1 to the node's top). Level 0 is not kept.</summary>
    public sealed class OwnedNode
    {
        public int Id, Level;
    }

    /// <summary>
    /// A project on one of a lab's benches: a technology researched from one level to a higher one, or a tree's next generation (its number is
    /// <see cref="ResearchCatalogue.GenerationId"/>, the generation reached in <see cref="To"/>). Paid at the start: the points and the money are gone, and the level is the
    /// firm's on the day it ends.
    /// </summary>
    public sealed class ResearchProject
    {
        public int Id;
        public int From, To;                  // the level it starts from and reaches (a generation: the one before and the one reached)
        public int Start, Done;               // days: it began, and the day the level is the firm's
        public int Pace;                      // ResearchCatalogue.PaceNormal, PaceFast or PaceRush
        public long Rp;                       // the research points it took, as paid at its pace
        public long Cents;                    // the money it took, cents at the start's prices
    }

    /// <summary>
    /// One tech firm's lab: its bank of research points and what is left over of a day's fractions, the research share it sets, what it owns and what it is working on, and
    /// what the fortnightly review at the owner's desk set. Everything about a day it works out is in <see cref="ResearchRules"/>. Game-free. COST: fields and short lists.
    /// </summary>
    public sealed class LabFirm
    {
        public string Place = string.Empty;
        public long Bank;                     // research points in hand; no cap, no decay
        public int Frac;                      // thousandths of a research point earned and not yet in the bank (0 to 999)
        public int Carry;                     // thousandths of a point of the engineers' that the share has taken and not yet whole (0 to 999)
        public int Share;                     // the research share: steps of ResearchCatalogue.ShareStep of the engineers' points, 0 to ShareMost
        public bool Heritage;                 // the points the firm's earlier work was worth have been given
        public int Since;                     // the day the lab first ran
        public int Reviewed, Until;           // the day of the last review (0 never), and the day its lift ends
        public int Steer = -1, SteerUntil;    // the branch the review pushed (-1 none) and the day that ends
        public int Hard, HardUntil;           // how hard the review pushed (ResearchCatalogue.HardSteady..) and the day that ends
        public int Told;                      // notices of the lab told once, one bit each (ResearchCatalogue.ToldAfford)
        public int DueTold, DriftTold;        // the day of the review each reminder was told for: the review that is due, and the drift that followed it, are each told once
        public int Publish;                   // what the review decided to do with the work (ResearchRules.KeepInHouse, Publish or Patent): how fast the rivals learn from it
        public long LastRp;                   // the research points of the last project begun: what a patent is charged on
        public int Fresh;                     // projects finished since the lab last published or patented (publishing gives the firm's name something only for new work)
        public long LabOwn, LabOwnBefore;     // its own income (no pooling) in thousandths on ResearchFile.LabDay and the day before: what the pooled lab reads, kept over a load
        public readonly long[] Spent = new long[ResearchCatalogue.Trees];   // research points spent on each tree, by tree less one
        public readonly int[] Gen = new int[ResearchCatalogue.Trees];       // generations done in each tree
        public readonly List<OwnedNode> Nodes = new List<OwnedNode>(8);
        public readonly List<ResearchProject> Projects = new List<ResearchProject>(2);

        /// <summary>The level a firm has reached in a technology, 0 for none.</summary>
        public int LevelOf(int id)
        {
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Id == id)
                {
                    return Nodes[i].Level;
                }
            }
            return 0;
        }

        /// <summary>A technology taken to a level: never lowered, never past its top.</summary>
        public void SetLevel(int id, int level)
        {
            ResearchNode node = ResearchCatalogue.ById(id);
            if (node == null)
            {
                return;
            }
            level = Math.Max(0, Math.Min(node.Levels, level));
            for (int i = 0; i < Nodes.Count; i++)
            {
                if (Nodes[i].Id == id)
                {
                    Nodes[i].Level = Math.Max(Nodes[i].Level, level);
                    return;
                }
            }
            if (level > 0 && Nodes.Count < ResearchCatalogue.NodesMost)
            {
                Nodes.Add(new OwnedNode { Id = id, Level = level });
            }
        }

        /// <summary>The project running on a technology (or a tree's generation), or null.</summary>
        public ResearchProject ProjectOn(int id)
        {
            for (int i = 0; i < Projects.Count; i++)
            {
                if (Projects[i].Id == id)
                {
                    return Projects[i];
                }
            }
            return null;
        }

        /// <summary>The levels a tree has reached across its nodes, each node's level summed.</summary>
        public int LevelsIn(int tree)
        {
            int n = 0;
            for (int i = 0; i < Nodes.Count; i++)
            {
                n += ResearchCatalogue.TreeOfNode(Nodes[i].Id) == tree ? Nodes[i].Level : 0;
            }
            return n;
        }

        /// <summary>True when every technology of a tree is at its top level: the tree is done and its generations begin.</summary>
        public bool Complete(int tree)
        {
            if (!ResearchCatalogue.Stands(tree))
            {
                return false;
            }
            int first = ResearchCatalogue.TreeFirst[tree - 1], count = ResearchCatalogue.TreeCount[tree - 1];
            for (int i = first; i < first + count; i++)
            {
                if (LevelOf(ResearchCatalogue.Nodes[i].Id) < ResearchCatalogue.Nodes[i].Levels)
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// What the labs keep in a save: one <see cref="LabFirm"/> for each tech firm that makes products, the day the part last ran (so the days it stood still can be given back to
    /// its clocks) and whether the rivals' labs have been set going. A save with no line loads empty. Game-free.
    /// </summary>
    public sealed class ResearchFile
    {
        public int LastDay;                   // the last game day the part ran; 0 never
        public bool Started;                  // the rivals' labs have been set back by their grace
        public int FirstDay;                  // the day the labs first ran on this save: the rival studios' research counts from it (ResearchRules.StudioEdge)
        public int LabDay;                    // the day LabFirm.LabOwn is of, 0 none (the pooled lab's yesterday after a load)
        public readonly List<LabFirm> Labs = new List<LabFirm>(8);

        /// <summary>The lab of the firm at a place, or null.</summary>
        public LabFirm LabAt(string place)
        {
            for (int i = 0; i < Labs.Count; i++)
            {
                if (Labs[i].Place == place)
                {
                    return Labs[i];
                }
            }
            return null;
        }

        /// <summary>Labs of firms the player no longer has let go, so the save keeps only what still stands; how many went (their projects with them, with no refund).</summary>
        public int Prune(Func<string, bool> keepPlace)
        {
            int n = 0;
            for (int i = Labs.Count - 1; i >= 0; i--)
            {
                if (keepPlace != null && !keepPlace(Labs[i].Place))
                {
                    Labs.RemoveAt(i);
                    n++;
                }
            }
            return n;
        }
    }
}
