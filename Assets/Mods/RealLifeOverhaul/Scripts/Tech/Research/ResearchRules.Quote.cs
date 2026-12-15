using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Why a project cannot be started now: one reason at a time, the first that is true (a page says it under its button and the button waits).</summary>
    public enum ResearchWhy
    {
        None = 0,         // it can
        Off = 1,          // the option is off, or the part is not running
        NoLab = 2,        // the firm has no lab
        Unknown = 3,      // no such technology
        Top = 4,          // the technology is at its top level already
        Locked = 5,       // a technology that must come first is not at its level yet
        Busy = 6,         // the technology has a project under way
        NoBench = 7,      // every bench is in use
        NoPoints = 8,     // the bank is short of research points
        NoCash = 9,       // the wallet is short of the money
        NoEngine = 10     // the studio's own engine is not built yet (the engine's upgrade needs it)
    }

    /// <summary>
    /// What a project would cost and take, worked out before the player is asked and again at the moment they accept (the same rule both times): the reason it cannot be started, if
    /// there is one, the levels it goes between, the research points the bank pays at the pace chosen, the money (at the start's prices: today's is <see cref="Pay"/>) and the days.
    /// Every figure is filled in whenever it can be worked out, so a page can show the price beside the reason.
    /// </summary>
    public struct ResearchQuote
    {
        public ResearchWhy Why;
        public int Node;                // the technology, or the tree's generation project number
        public int From, To;            // the level it is at and the level the project reaches (a generation: the one before and the one reached)
        public int Pace;                // ResearchCatalogue.PaceNormal, PaceFast or PaceRush
        public long Rp;                 // research points the bank pays, as the pace asks
        public long Cents;              // the money, cents at the start's prices: the pace never changes it
        public int Days;                // days on a bench
        public int Need, NeedLevel;     // Locked: the technology and level that must come first (a tree not done: the first node of it that is short)
        public int FreeDay;             // NoBench: the day the first bench is free
        public long Short;              // NoPoints: research points short; NoCash: cents short, at today's prices

        public bool Ok => Why == ResearchWhy.None;

        /// <summary>The money at today's prices (<paramref name="level"/> thousandths of the start's, the start's when there is none), cents.</summary>
        public long Pay(int level) => Cents * (level > 0 ? level : 1000) / 1000;
    }

    public static partial class ResearchRules
    {
        /// <summary>
        /// A project's price and whether it can be started: <paramref name="to"/> is the level it reaches (a technology from the level the lab is at up to its top, a bulk of levels taking
        /// <see cref="ResearchCatalogue.BulkOff"/> off for each past the first; a tree's generation is always the next one). The pace buys days with points, the money is the same at
        /// every pace, a review's push cuts the days of its branch. <paramref name="people"/> are the firm's professionals (its benches), <paramref name="cash"/> the wallet in cents and
        /// <paramref name="priceLevel"/> the city's price level, thousandths, and <paramref name="engine"/> whether the studio's own engine is built (a node of the Game tree that
        /// upgrades it waits for that; every other firm's is true). Nothing is changed.
        /// </summary>
        public static ResearchQuote Quote(LabFirm lab, int node, int to, int pace, int day, int people, long cash, int priceLevel, bool engine = true)
        {
            var q = new ResearchQuote { Node = node, Pace = Math.Max(0, Math.Min(ResearchCatalogue.Paces - 1, pace)) };
            if (lab == null)
            {
                q.Why = ResearchWhy.NoLab;
                return q;
            }
            ResearchNode n = ResearchCatalogue.ById(node);
            int tree = ResearchCatalogue.TreeOfNode(node);
            long rp = 0;
            int days = 0;
            if (ResearchCatalogue.IsGeneration(node))
            {
                if (!ResearchCatalogue.Stands(tree))
                {
                    q.Why = ResearchWhy.Unknown;
                    return q;
                }
                q.From = lab.Gen[tree - 1];
                q.To = q.From + 1;
                rp = ResearchCatalogue.GenerationRp(tree, q.To);
                days = ResearchCatalogue.GenerationDays;
                if (!lab.Complete(tree))
                {
                    q.Why = ResearchWhy.Locked;
                    FirstShort(lab, tree, ref q);
                }
            }
            else
            {
                if (n == null)
                {
                    q.Why = ResearchWhy.Unknown;
                    return q;
                }
                q.From = lab.LevelOf(node);
                q.To = Math.Max(q.From + 1, Math.Min(n.Levels, to));
                if (q.From >= n.Levels)
                {
                    q.Why = ResearchWhy.Top;
                    q.To = q.From;
                    return q;
                }
                for (int level = q.From + 1; level <= q.To; level++)
                {
                    rp += ResearchCatalogue.LevelRp(n, level);
                    days += ResearchCatalogue.LevelDays(n, level);
                }
                rp = rp * (1000 - ResearchCatalogue.BulkOff * (q.To - q.From - 1)) / 1000;
                for (int i = 0; i + 1 < n.Needs.Length && q.Why == ResearchWhy.None; i += 2)
                {
                    if (lab.LevelOf(n.Needs[i]) < n.Needs[i + 1])
                    {
                        q.Why = ResearchWhy.Locked;
                        q.Need = n.Needs[i];
                        q.NeedLevel = n.Needs[i + 1];
                    }
                }
                if (q.Why == ResearchWhy.None && n.NeedsEngine && !engine)
                {
                    q.Why = ResearchWhy.NoEngine;
                }
            }
            q.Cents = rp * ResearchCatalogue.CentsPerRp;
            q.Rp = Up(rp * ResearchCatalogue.PaceRp[q.Pace], 1000);
            days = (int)Up((long)days * ResearchCatalogue.PaceDays[q.Pace], 1000);
            int cut = n != null ? SteerCut(lab, n, day) : 0;
            if (cut > 0)
            {
                days = (int)Up((long)days * (1000 - cut), 1000);
            }
            q.Days = Math.Max(q.Pace == ResearchCatalogue.PaceRush ? ResearchCatalogue.RushDaysLeast : 1, days);
            if (q.Why != ResearchWhy.None)
            {
                return q;
            }
            if (lab.ProjectOn(node) != null)
            {
                q.Why = ResearchWhy.Busy;
            }
            else if (lab.Projects.Count >= Slots(people))
            {
                q.Why = ResearchWhy.NoBench;
                q.FreeDay = int.MaxValue;
                for (int i = 0; i < lab.Projects.Count; i++)
                {
                    q.FreeDay = Math.Min(q.FreeDay, lab.Projects[i].Done);
                }
            }
            else if (lab.Bank < q.Rp)
            {
                q.Why = ResearchWhy.NoPoints;
                q.Short = q.Rp - lab.Bank;
            }
            else if (cash < q.Pay(priceLevel))
            {
                q.Why = ResearchWhy.NoCash;
                q.Short = q.Pay(priceLevel) - Math.Max(0L, cash);
            }
            return q;
        }

        /// <summary>
        /// A project started: the points leave the bank, the project goes on a bench to end on its day. The money is the caller's to have taken first (the same quote said the wallet
        /// covers it). Returns the project, or null when the quote is not one that can be started.
        /// </summary>
        public static ResearchProject Start(LabFirm lab, in ResearchQuote q, int day)
        {
            if (lab == null || !q.Ok)
            {
                return null;
            }
            var p = new ResearchProject { Id = q.Node, From = q.From, To = q.To, Start = day, Done = day + q.Days, Pace = q.Pace, Rp = q.Rp, Cents = q.Cents };
            lab.Bank -= q.Rp;
            lab.LastRp = q.Rp;
            lab.Spent[ResearchCatalogue.TreeOfNode(q.Node) - 1] += q.Rp;
            lab.Projects.Add(p);
            return p;
        }

        // The first technology of a tree that is not at its top, for a generation's refusal to name.
        private static void FirstShort(LabFirm lab, int tree, ref ResearchQuote q)
        {
            int first = ResearchCatalogue.TreeFirst[tree - 1], count = ResearchCatalogue.TreeCount[tree - 1];
            for (int i = first; i < first + count; i++)
            {
                ResearchNode n = ResearchCatalogue.Nodes[i];
                if (lab.LevelOf(n.Id) < n.Levels)
                {
                    q.Need = n.Id;
                    q.NeedLevel = n.Levels;
                    return;
                }
            }
        }

        // A product divided and rounded up: a pace never makes a project cheaper or shorter than it says by a rounding.
        private static long Up(long value, long by) => (value + by - 1) / by;
    }
}
