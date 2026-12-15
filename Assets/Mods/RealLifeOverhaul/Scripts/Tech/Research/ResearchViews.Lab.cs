using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Where a technology stands in a lab, in the words a tree's row says: not open yet, open to be researched, being researched, started and open to more, or at its top.</summary>
    public enum ResearchState
    {
        Locked = 0, Available = 1, Working = 2, Partly = 3, Owned = 4
    }

    /// <summary>What the page needs to know of a firm to write its lab: read from the firm and the wallet by the director, so the views stay game-free.</summary>
    public struct LabFacts
    {
        public string Firm;           // the firm's name
        public int Kind;              // FirmKind
        public int People;            // professionals at the firm: its benches
        public int Day;               // today
        public int PriceLevel;        // the city's price level, thousandths
        public long Engineering;      // engineers' points a day after the contracts: what the share takes a part of
        public long CrewMilli;        // thousandths of a point the scientists and the machine learning and data staff put into the lab each day
        public int Pooled;            // a holding's pooled labs, thousandths of the firm's own points (0 without one)
        public long Cash;             // the wallet, cents
        public int Trees;             // one bit for each tree whose kind of product the firm makes (1 << tree)
        public int Debt;              // the firm's technical debt, thousandths
        public bool NoEngine;         // a game studio whose own engine is not built yet (the engine's upgrade waits for it)
        public int FirstDay;          // the day the labs began (the rival studios' research counts from it), 0 when they have not
    }

    /// <summary>One technology as a row of its tree: its state, the level the lab has reached, and what it waits on while it is locked.</summary>
    public sealed class ResearchRow
    {
        public ResearchNode Node;
        public int Level;
        public ResearchState State;
        public int Done;                   // Working: the day the project ends
        public int NeedNode, NeedLevel;    // Locked: the first prerequisite that is short
    }

    /// <summary>A prerequisite of the picked technology, with whether the lab has it.</summary>
    public struct ResearchNeed
    {
        public int Node, Level;
        public bool Met;
    }

    /// <summary>
    /// The picked technology's card: what it is, what the level the page has chosen would give, the prerequisites, what it would cost and take at the pace chosen, and the
    /// reason it cannot be started yet, if there is one. Also the card of a tree's next generation (<see cref="Node"/> null).
    /// </summary>
    public sealed class ResearchCard
    {
        public int Id;                                  // the technology's number, or the tree's generation project number
        public ResearchNode Node;                       // null for a generation
        public int Tree;
        public string NameKey, WhatKey;
        public string[] NamePairs;                      // a generation's name carries its tree and its number
        public int From, To, Top;                       // the level the lab is at, the level the page reaches for, the technology's top (a generation: 0 and the one reached; Top is 0)
        public ResearchQuote Quote;
        public readonly List<ViewLine> Effects = new List<ViewLine>(4);
        public readonly List<ResearchNeed> Needs = new List<ResearchNeed>(2);
        public ViewLine Refusal;                        // null when it can be started
        public ViewLine Cost;                           // "$5,250, 210 research points, 21 days"
    }

    /// <summary>A rival's lab as the page says it: who, in which market, how far along its plan, and what it is working on.</summary>
    public sealed class ResearchRival
    {
        public string Maker, Market;
        public ViewLine Level, Working;
        public int Held, Steps;
    }

    /// <summary>A lab as the page shows it, both interfaces from the same data.</summary>
    public sealed class ResearchLabView
    {
        public string Place, Firm;
        public long Bank;
        public long PerDayMilli;
        public int Share, Benches, Busy;
        public ViewLine Standing;                                // how long since the review
        public ViewLine Slower;                                  // what the share costs the products
        public ViewLine Work;                                    // what the lab does with its work (the review's third question) and what that does for the rivals
        public ViewLine Studios;                                 // a game studio's page: what the rival studios' labs add to their releases, null for a firm that makes no game
        public readonly List<ViewLine> Income = new List<ViewLine>(5);
        public readonly List<ViewLine> Running = new List<ViewLine>(4);   // each project under way: its technology, its level, the day it ends
        public readonly List<int> RunningFill = new List<int>(4);         // ...and how far along it is, 0 to 100
        public readonly List<int> Trees = new List<int>(4);
        public int Tree;                                         // the tree shown
        public readonly List<ResearchRow> Rows = new List<ResearchRow>(12);
        public ResearchRow Next;                                 // the tree's generation row once the tree is done: Node null
        public int NextGeneration;                               // the generation it would reach
        public ResearchCard Card;                                // the picked technology, or null
        public bool Reviewed;                                    // a review has been held at least once
    }

    public static partial class ResearchViews
    {
        // The words of the lab page: all the mod's texts, in en.json under the reallife_research_ prefix.
        private const string Mod = "reallife", P = Mod + "_research_";

        public static string Points(long milli) => (milli / 1000).ToString("N0", CultureInfo.InvariantCulture) + "." + (Math.Abs(milli % 1000) / 100).ToString(CultureInfo.InvariantCulture);

        private static ViewLine Say(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = key, Pairs = pairs, Tone = tone };

        // ---------------------------------------------------------------- the lab

        /// <summary>
        /// The lab's page: its bank and what it earns a day, how it stands with its review, the benches, what the share costs the products, the day's income by source, the projects under way,
        /// the tree of <paramref name="tree"/> (the first the firm makes when it is none) with every technology's state, and the card of <paramref name="pick"/> at the level and pace asked.
        /// Nothing is changed. Null for a firm with no lab.
        /// </summary>
        public static ResearchLabView Lab(LabFirm lab, in LabFacts f, int tree, int pick, int to, int pace, IStudioFormat fmt)
        {
            if (lab == null)
            {
                return null;
            }
            var v = new ResearchLabView { Place = lab.Place, Firm = f.Firm, Bank = lab.Bank, Share = lab.Share, Reviewed = lab.Reviewed > 0 };
            v.PerDayMilli = ResearchRules.PerDayMilli(lab, f.Kind, f.Engineering, f.CrewMilli, f.Day, f.Pooled);
            v.Benches = ResearchRules.Slots(f.People);
            v.Busy = Math.Min(v.Benches, lab.Projects.Count);
            v.Standing = Standing(lab, f.Day, fmt);
            v.Work = Work(lab, fmt);
            v.Studios = (f.Trees & (1 << (int)ResearchTree.Game)) != 0 ? Studios(f.Day, f.FirstDay) : null;
            v.Slower = lab.Share > 0 ? Say(P + "share_hint", ViewTone.Warn, "pct", fmt.Mille(ResearchRules.SlowerBy(lab.Share))) : Say(P + "share_hint_none", ViewTone.Plain);
            Income(v, lab, f, fmt);
            for (int t = 1; t <= ResearchCatalogue.Trees; t++)
            {
                if ((f.Trees & (1 << t)) != 0 && ResearchCatalogue.Stands(t))
                {
                    v.Trees.Add(t);
                }
            }
            v.Tree = v.Trees.Contains(tree) ? tree : v.Trees.Count > 0 ? v.Trees[0] : 0;
            for (int p = 0; p < lab.Projects.Count; p++)
            {
                v.Running.Add(Running(lab.Projects[p], fmt));
                ResearchProject project = lab.Projects[p];
                v.RunningFill.Add(Math.Max(0, Math.Min(100, (f.Day - project.Start) * 100 / Math.Max(1, project.Done - project.Start))));
            }
            if (v.Tree == 0)
            {
                return v;
            }
            int first = ResearchCatalogue.TreeFirst[v.Tree - 1], count = ResearchCatalogue.TreeCount[v.Tree - 1];
            for (int i = first; i < first + count; i++)
            {
                v.Rows.Add(Row(lab, ResearchCatalogue.Nodes[i]));
            }
            if (lab.Complete(v.Tree))
            {
                v.NextGeneration = lab.Gen[v.Tree - 1] + 1;
                ResearchProject gen = lab.ProjectOn(ResearchCatalogue.GenerationId(v.Tree));
                v.Next = new ResearchRow { Node = null, Level = lab.Gen[v.Tree - 1], State = gen != null ? ResearchState.Working : ResearchState.Available };
                v.Next.Done = gen != null ? gen.Done : 0;
            }
            if (pick > 0 && v.Trees.Contains(ResearchCatalogue.TreeOfNode(pick)))   // a pick left from another firm's tree is no pick here
            {
                v.Card = Card(lab, f, pick, to, pace, fmt);
            }
            return v;
        }

        /// <summary>A technology's row: its level, and where it stands.</summary>
        public static ResearchRow Row(LabFirm lab, ResearchNode node)
        {
            int level = lab.LevelOf(node.Id);
            var row = new ResearchRow { Node = node, Level = level };
            ResearchProject project = lab.ProjectOn(node.Id);
            if (project != null)
            {
                row.State = ResearchState.Working;
                row.Done = project.Done;
                return row;
            }
            for (int i = 0; i + 1 < node.Needs.Length; i += 2)
            {
                if (lab.LevelOf(node.Needs[i]) < node.Needs[i + 1])
                {
                    row.State = ResearchState.Locked;
                    row.NeedNode = node.Needs[i];
                    row.NeedLevel = node.Needs[i + 1];
                    return row;
                }
            }
            row.State = level >= node.Levels ? ResearchState.Owned : level > 0 ? ResearchState.Partly : ResearchState.Available;
            return row;
        }

        /// <summary>The words of a row's state, one line: "Owned", "Level 2 of 3, open to more", "Done on day 412", "Needs X level 1".</summary>
        public static ViewLine StateLine(ResearchRow row, IStudioFormat fmt)
        {
            switch (row.State)
            {
                case ResearchState.Owned: return Say(P + "state_owned", ViewTone.Good);
                case ResearchState.Working: return Say(P + "state_working", ViewTone.Plain, "day", fmt.Day(row.Done));
                case ResearchState.Partly: return Say(P + "state_partly", ViewTone.Plain);
                case ResearchState.Available: return Say(P + "state_available", ViewTone.Plain);
                default:
                    ResearchNode need = ResearchCatalogue.ById(row.NeedNode);
                    return Say(P + "state_locked", ViewTone.Warn, "node", need != null ? fmt.Text(need.NameKey) : "-", "level", row.NeedLevel.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>"Level 2 of 3" for a technology's row.</summary>
        public static ViewLine LevelLine(ResearchRow row) => Say(P + "level_of", ViewTone.Plain, "level", row.Level.ToString(CultureInfo.InvariantCulture),
            "top", (row.Node != null ? row.Node.Levels : 0).ToString(CultureInfo.InvariantCulture));

        // ---------------------------------------------------------------- the head, the income, the review

        private static void Income(ResearchLabView v, LabFirm lab, in LabFacts f, IStudioFormat fmt)
        {
            long taken = Math.Max(0L, f.Engineering) * Math.Min(lab.Share, ResearchCatalogue.ShareMost) * ResearchCatalogue.ShareStep / 1000;
            if (lab.Share > 0)
            {
                v.Income.Add(Say(P + "income_engineers", ViewTone.Plain, "points", fmt.Whole(taken), "pct", fmt.Mille(lab.Share * ResearchCatalogue.ShareStep)));
            }
            if (f.CrewMilli > 0)
            {
                v.Income.Add(Say(P + "income_staff", ViewTone.Plain, "points", Points(f.CrewMilli)));
            }
            int kind = f.Kind >= 0 && f.Kind < ResearchCatalogue.KindBonus.Length ? ResearchCatalogue.KindBonus[f.Kind] : 1000;
            v.Income.Add(Say(P + "income_kind", ViewTone.Plain, "pct", fmt.Mille(kind)));
            int review = ResearchRules.ReviewFactor(lab, f.Day);
            if (review != 1000)
            {
                v.Income.Add(Say(P + (review > 1000 ? "income_review_up" : "income_review_down"), review > 1000 ? ViewTone.Good : ViewTone.Warn, "pct", fmt.Mille(Math.Abs(review - 1000))));
            }
            int hard = ResearchRules.HardFactor(lab, f.Day);
            if (hard != 1000)
            {
                v.Income.Add(Say(P + (hard > 1000 ? "income_hard_up" : "income_hard_down"), hard > 1000 ? ViewTone.Good : ViewTone.Warn, "pct", fmt.Mille(Math.Abs(hard - 1000))));
            }
            if (f.Pooled > 0)
            {
                v.Income.Add(Say(P + "income_pooled", ViewTone.Good, "pct", fmt.Mille(Math.Min(ResearchCatalogue.PoolMost, f.Pooled))));
            }
            if (lab.Steer >= 0 && f.Day < lab.SteerUntil)
            {
                v.Income.Add(Say(P + "income_steer", ViewTone.Plain, "branch", fmt.Text(BranchKey(lab.Steer)), "pct", fmt.Mille(ResearchCatalogue.SteerCut), "day", fmt.Day(lab.SteerUntil)));
            }
        }

        /// <summary>How the lab stands with its review, in a line: never reviewed, reviewed a while ago, due, or adrift (a month without one).</summary>
        public static ViewLine Standing(LabFirm lab, int day, IStudioFormat fmt)
        {
            int last = lab.Reviewed > 0 ? lab.Reviewed : lab.Since;
            int since = Math.Max(0, day - last);
            string days = fmt.Whole(since);
            if (ResearchRules.Adrift(lab, day))
            {
                return Say(P + "standing_adrift", ViewTone.Warn, "days", days, "pct", fmt.Mille(ResearchCatalogue.Adrift));
            }
            if (day < lab.Until)
            {
                return Say(P + "standing_lift", ViewTone.Good, "days", days, "pct", fmt.Mille(ResearchCatalogue.ReviewLift), "day", fmt.Day(lab.Until));
            }
            if (since >= ResearchCatalogue.ReviewDays)
            {
                return Say(P + "standing_due", ViewTone.Warn, "day", fmt.Day(last + ResearchCatalogue.ReviewDays));
            }
            return Say(lab.Reviewed > 0 ? P + "standing_reviewed" : P + "standing_never", ViewTone.Plain, "days", days, "day", fmt.Day(last + ResearchCatalogue.ReviewDays));
        }

        /// <summary>
        /// What the lab does with its work, in a line (the review's third question): kept in house, published or patented, with what that does for the rivals' catching up, the name
        /// publishing gives and what a patent would cost at the size of the last project. A lab that has never been asked keeps its work in house.
        /// </summary>
        public static ViewLine Work(LabFirm lab, IStudioFormat fmt)
        {
            int choice = Math.Max(0, Math.Min(ResearchRules.PublishChoices - 1, lab.Publish));
            string pct = fmt.Mille(ResearchRules.LearnShare(choice));
            if (choice == ResearchRules.Publish)
            {
                return Say(P + "work_publish", ViewTone.Plain, "pct", pct, "name", fmt.Mille(ResearchRules.PublishName));
            }
            if (choice == ResearchRules.Patent)
            {
                long fee = ResearchRules.PatentFee(lab);
                return fee > 0 ? Say(P + "work_patent", ViewTone.Plain, "pct", pct, "money", fmt.Money(fee)) : Say(P + "work_patent_free", ViewTone.Plain, "pct", pct);
            }
            return Say(P + "work_keep", ViewTone.Plain, "pct", pct);
        }

        /// <summary>The rival studios' research in a line: what their labs add to a release of an indie, a mid-size and a big studio today (they grow with the years).</summary>
        public static ViewLine Studios(int day, int firstDay)
        {
            return Say(P + "studios", ViewTone.Plain, "indie", ResearchRules.StudioEdge(0, day, firstDay).ToString(CultureInfo.InvariantCulture),
                "mid", ResearchRules.StudioEdge(1, day, firstDay).ToString(CultureInfo.InvariantCulture), "big", ResearchRules.StudioEdge(2, day, firstDay).ToString(CultureInfo.InvariantCulture));
        }

        private static ViewLine Running(ResearchProject p, IStudioFormat fmt)
        {
            if (ResearchCatalogue.IsGeneration(p.Id))
            {
                return Say(P + "running_generation", ViewTone.Plain, "tree", fmt.Text(ResearchCatalogue.TreeKeys[ResearchCatalogue.TreeOfNode(p.Id) - 1]),
                    "generation", p.To.ToString(CultureInfo.InvariantCulture));
            }
            ResearchNode node = ResearchCatalogue.ById(p.Id);
            return Say(P + "running", ViewTone.Plain, "node", node != null ? fmt.Text(node.NameKey) : "-", "level", p.To.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>The key of a branch's name (Build, Run, Grow).</summary>
        public static string BranchKey(int branch) => P + "branch_" + Math.Max(0, Math.Min((int)ResearchBranch.Count - 1, branch)).ToString(CultureInfo.InvariantCulture);

        /// <summary>The key of a pace's name (Normal, Fast, Rush).</summary>
        public static string PaceKey(int pace) => P + "pace_" + Math.Max(0, Math.Min(ResearchCatalogue.Paces - 1, pace)).ToString(CultureInfo.InvariantCulture);

        /// <summary>What a pace trades, one line: the days it saves and the points it costs more (none for the normal pace), from the catalogue's figures.</summary>
        public static ViewLine PaceTrade(int pace, IStudioFormat fmt)
        {
            int p = Math.Max(0, Math.Min(ResearchCatalogue.Paces - 1, pace));
            return Say(PaceKey(p) + "_trade", ViewTone.Plain, "days", fmt.Mille(1000 - ResearchCatalogue.PaceDays[p]), "points", fmt.Mille(ResearchCatalogue.PaceRp[p] - 1000),
                "least", ResearchCatalogue.RushDaysLeast.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>The key of a push's name and of its trade-off at the review's second question.</summary>
        public static string HardKey(int hard) => P + "desk_hard_" + new[] { "steady", "crash", "careful" }[Math.Max(0, Math.Min(ResearchCatalogue.Hards - 1, hard))];

        // ---------------------------------------------------------------- the picked technology

        /// <summary>
        /// The card of a technology (or a tree's generation) at the level and pace the page has chosen: what it is, what the level gives, the prerequisites and whether each is met, the
        /// price, and why it cannot be started if it cannot. The level is kept inside what the lab can take (above its own, up to the top).
        /// </summary>
        public static ResearchCard Card(LabFirm lab, in LabFacts f, int id, int to, int pace, IStudioFormat fmt)
        {
            var c = new ResearchCard { Id = id, Tree = ResearchCatalogue.TreeOfNode(id) };
            if (ResearchCatalogue.IsGeneration(id))
            {
                if (!ResearchCatalogue.Stands(c.Tree))
                {
                    return null;
                }
                c.NameKey = P + "generation_name";
                c.WhatKey = P + "generation_what";
                c.Quote = ResearchRules.Quote(lab, id, 0, pace, f.Day, f.People, f.Cash, f.PriceLevel);
                c.From = c.Quote.From;
                c.To = c.Quote.To;
                c.NamePairs = new[] { "tree", fmt.Text(ResearchCatalogue.TreeKeys[c.Tree - 1]), "generation", c.To.ToString(CultureInfo.InvariantCulture) };
                c.Effects.AddRange(Generation(fmt));
            }
            else
            {
                ResearchNode node = ResearchCatalogue.ById(id);
                if (node == null)
                {
                    return null;
                }
                c.Node = node;
                c.NameKey = node.NameKey;
                c.WhatKey = node.WhatKey;
                c.Top = node.Levels;
                c.From = lab.LevelOf(id);
                c.Quote = ResearchRules.Quote(lab, id, Math.Max(c.From + 1, Math.Min(node.Levels, to)), pace, f.Day, f.People, f.Cash, f.PriceLevel, !f.NoEngine);
                c.To = c.Quote.To;
                c.Effects.AddRange(Effects(node, c.From, c.To, fmt));
                for (int i = 0; i + 1 < node.Needs.Length; i += 2)
                {
                    c.Needs.Add(new ResearchNeed { Node = node.Needs[i], Level = node.Needs[i + 1], Met = lab.LevelOf(node.Needs[i]) >= node.Needs[i + 1] });
                }
            }
            ResearchQuote q = c.Quote;
            c.Cost = Say(P + "quote", ViewTone.Plain, "money", fmt.Money(q.Cents), "points", fmt.Whole(q.Rp), "days", fmt.Whole(q.Days));
            c.Refusal = q.Ok ? null : Refusal(q, f.PriceLevel, fmt);
            return c;
        }

        /// <summary>
        /// The line that says why a project cannot be started yet and what to do about it. A short of cash is at today's prices, so it is scaled back to the start's for the formatter.
        /// </summary>
        public static ViewLine Refusal(in ResearchQuote q, int priceLevel, IStudioFormat fmt)
        {
            switch (q.Why)
            {
                case ResearchWhy.Off: return Say(P + "why_off", ViewTone.Warn);
                case ResearchWhy.NoLab: return Say(P + "why_nolab", ViewTone.Warn);
                case ResearchWhy.Top: return Say(P + "why_top", ViewTone.Plain);
                case ResearchWhy.Busy: return Say(P + "why_busy", ViewTone.Plain);
                case ResearchWhy.NoBench: return Say(P + "why_nobench", ViewTone.Warn, "day", fmt.Day(q.FreeDay));
                case ResearchWhy.NoPoints: return Say(P + "why_nopoints", ViewTone.Warn, "points", fmt.Whole(q.Short));
                case ResearchWhy.NoEngine: return Say(P + "why_engine", ViewTone.Warn);
                case ResearchWhy.NoCash: return Say(P + "why_nocash", ViewTone.Warn, "money", fmt.Money(q.Short * 1000 / Math.Max(1, priceLevel)));
                case ResearchWhy.Locked:
                    ResearchNode need = ResearchCatalogue.ById(q.Need);
                    return ResearchCatalogue.IsGeneration(q.Node) ? Say(P + "why_tree", ViewTone.Warn, "node", need != null ? fmt.Text(need.NameKey) : "-")
                        : Say(P + "why_locked", ViewTone.Warn, "node", need != null ? fmt.Text(need.NameKey) : "-", "level", q.NeedLevel.ToString(CultureInfo.InvariantCulture));
                default: return Say(P + "why_unknown", ViewTone.Warn);
            }
        }

        // ---------------------------------------------------------------- the rivals' labs

        /// <summary>
        /// The rivals' labs in the markets given (one bit a market), each as a row: its maker and market, how many steps of its plan it has done, and what it is working on with how far
        /// along it is. A rival in its grace has not started; one at the end of its plan has finished. Nothing is changed.
        /// </summary>
        public static List<ResearchRival> Rivals(SectorFile f, int markets, IStudioFormat fmt)
        {
            var rows = new List<ResearchRival>(8);
            for (int i = 0; f != null && i < f.Rivals.Count; i++)
            {
                RivalProduct r = f.Rivals[i];
                if ((markets & (1 << r.Market)) != 0)
                {
                    rows.Add(Rival(r, fmt));
                }
            }
            return rows;
        }

        /// <summary>One rival's lab as a row.</summary>
        public static ResearchRival Rival(RivalProduct r, IStudioFormat fmt)
        {
            RivalPlan plan = ResearchRules.PlanOf(ResearchRules.StyleOf(r), ResearchRules.TreeOfMarket(r.Market));
            int held = ResearchRules.Held(r);
            var row = new ResearchRival { Maker = r.Called, Market = fmt.Text(SectorViews.MarketKey(r.Market)), Held = held, Steps = plan.Count };
            row.Level = Say(P + "rival_level", ViewTone.Plain, "level", held.ToString(CultureInfo.InvariantCulture), "max", plan.Count.ToString(CultureInfo.InvariantCulture));
            if (held >= plan.Count)
            {
                row.Working = Say(P + "rival_done", ViewTone.Plain);
            }
            else if (r.Lab < 0)
            {
                row.Working = Say(P + "rival_waiting", ViewTone.Plain);
            }
            else
            {
                long from = held > 0 ? plan.Total[held - 1] * 1000 : 0, span = Math.Max(1, plan.Total[held] * 1000 - from);
                int pct = (int)Math.Max(0, Math.Min(999, (r.Lab - from) * 1000 / span));
                ResearchNode node = ResearchCatalogue.ById(plan.Node[held]);
                row.Working = Say(P + "rival_working", ViewTone.Plain, "node", node != null ? fmt.Text(node.NameKey) : "-", "level", plan.Level[held].ToString(CultureInfo.InvariantCulture),
                    "pct", fmt.Mille(pct));
            }
            return row;
        }

        // ---------------------------------------------------------------- what research gives a product

        /// <summary>
        /// What research gives a product, one line: its figures as a list ("Appeal against rivals +3.0%, Hosting cost +1.0%"). Null when its edge changes nothing. Both interfaces' product
        /// pages say it, so a player sees what their lab does where the product is.
        /// </summary>
        public static ViewLine Product(in ResearchEffect e, IStudioFormat fmt, int most = 4, bool game = false)
        {
            if (!e.Any)
            {
                return null;
            }
            var b = new System.Text.StringBuilder(96);
            int shown = 0, more = 0;
            for (int c = 0; c < (int)ResearchChannel.Count; c++)
            {
                int change = e.Get((ResearchChannel)c);
                if (change == 0)
                {
                    continue;
                }
                if (shown >= most)
                {
                    more++;
                    continue;
                }
                shown++;
                b.Append(shown > 1 ? ", " : string.Empty).Append(fmt.Text(ResearchCatalogue.ChannelKeys[c])).Append(' ').Append(InPoints((ResearchChannel)c) ? SignedPoints(change) : Signed(change));
            }
            string key = game ? P + "game" : P + "product";
            return more > 0 ? Say(key + "_more", ViewTone.Good, "figures", b.ToString(), "count", more.ToString(CultureInfo.InvariantCulture))
                : Say(key, ViewTone.Good, "figures", b.ToString());
        }
    }
}
