using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What the review's third question did, for the screens to tell: the choice made, the money a patent took (cents at the start's prices) and the name the firm gained.</summary>
    public struct ResearchPublished
    {
        public bool Done;             // the choice is the lab's now
        public ResearchWhy Why;       // when it is not done: NoLab, Off, or NoCash (a patent the wallet cannot pay)
        public int Choice;            // ResearchRules.KeepInHouse, Publish or Patent
        public int Name;              // thousandths of the firm's name gained (only by publishing, and only for work finished since the last time)
        public long Cents;            // what a patent cost, cents at the start's prices (today's: ResearchQuote.Pay's rule, level thousandths)
        public long Short;            // NoCash: cents short at today's prices
        public string Key;            // the text of the notice that tells it (reallife_research_published and the others, with {firm} and for a patent {money})
        public string[] Pairs;        // its names and values: firm, and money for a patent
    }

    public static partial class ResearchRules
    {
        // ---------------------------------------------------------------- the review's third question (design 4.6): what the lab does with what it learned

        public const int KeepInHouse = 0, Publish = 1, Patent = 2, PublishChoices = 3;   // LabFirm.Publish: the default, and what a review may set (a lab never reviewed keeps in house)
        public const int LearnDays = 30;              // days between the rivals' learning from the leader
        public const int LearnKeep = 100, LearnPublish = 200, LearnPatent = 30;   // thousandths of the gap to the leader a rival closes each time, by what the leader does with its work
        public const int PatentRp = 300;              // thousandths of the last project's points that a patent costs in money, at the start's price of a point (ResearchCatalogue.CentsPerRp)
        public const int PublishName = 20;            // thousandths of the firm's name that publishing gives, for work finished since the last time it published

        /// <summary>The choice a desk answer is (the desk lists Publish, Patent and Keep it in house, in that order): 0 publish, 1 patent, anything else keeps it in house.</summary>
        public static int PublishOfDesk(int answer) => answer == 0 ? Publish : answer == 1 ? Patent : KeepInHouse;

        /// <summary>The share of the gap to a leading lab that a rival closes each time it learns, thousandths, by what that lab does with its work.</summary>
        public static int LearnShare(int publish) => publish == Publish ? LearnPublish : publish == Patent ? LearnPatent : LearnKeep;

        /// <summary>What a patent costs the firm now: a share of the points its last project took at the start's price of a point, cents. Nothing before a first project.</summary>
        public static long PatentFee(LabFirm lab)
        {
            return lab == null ? 0 : Math.Max(0L, lab.LastRp) * PatentRp / 1000 * ResearchCatalogue.CentsPerRp;
        }

        /// <summary>
        /// The review's third answer set on a lab: it keeps its work in house, publishes it (the firm's name gains <see cref="PublishName"/> if a project has finished since it last
        /// published) or patents it (the caller has taken <see cref="PatentFee"/> first). A lab that publishes or patents has told the world about all its finished work, so what
        /// there was to publish is used up. Returns the name gained, thousandths, already added to the firm's.
        /// </summary>
        public static int SetPublish(LabFirm lab, Firm firm, int choice)
        {
            if (lab == null)
            {
                return 0;
            }
            lab.Publish = Math.Max(KeepInHouse, Math.Min(PublishChoices - 1, choice));
            int gained = 0;
            if (lab.Publish == Publish && lab.Fresh > 0 && firm != null)
            {
                int before = firm.Reputation;
                firm.Reputation = Math.Max(0, Math.Min(1000, firm.Reputation + PublishName));
                gained = firm.Reputation - before;
            }
            if (lab.Publish != KeepInHouse)
            {
                lab.Fresh = 0;
            }
            return gained;
        }

        // ---------------------------------------------------------------- the rivals learn from the leader

        /// <summary>
        /// Every <see cref="LearnDays"/> days each rival whose lab is behind a lab of the player's on the same tree is given a share of the gap
        /// (<see cref="LearnShare"/>, by what that lab does with its work): the points the player's lab has spent on the tree, against the rival's own. A rival still in its grace learns
        /// nothing, a lab is never lowered and never taken past the end of its plan (its stop), and a rival that is partnered with the player's firm (<paramref name="partnered"/>:
        /// the rival and the firm's place) learns nothing from it. A step crossed is noted for the director to tell. Host or a lone player only: a division of numbers the files hold,
        /// no roll. Returns how many rivals learned.
        /// </summary>
        public static int Learn(SectorFile f, ResearchFile file, int day, List<RivalNote> notes, Func<RivalProduct, string, bool> partnered = null)
        {
            if (f == null || file == null || file.Labs.Count == 0 || day <= 0 || day % LearnDays != 0)
            {
                return 0;
            }
            int learned = 0;
            for (int i = 0; i < f.Rivals.Count; i++)
            {
                RivalProduct r = f.Rivals[i];
                int tree = TreeOfMarket(r.Market);
                RivalPlan plan = PlanOf(StyleOf(r), tree);
                if (r.Lab < 0 || plan.Count == 0)
                {
                    continue;
                }
                LabFirm leader = null;
                for (int k = 0; k < file.Labs.Count; k++)
                {
                    LabFirm lab = file.Labs[k];
                    if (lab.Spent[tree - 1] > (leader != null ? leader.Spent[tree - 1] : 0) && (partnered == null || !partnered(r, lab.Place)))
                    {
                        leader = lab;
                    }
                }
                if (leader == null)
                {
                    continue;
                }
                long gap = Math.Min(RivalLabMost, leader.Spent[tree - 1] * 1000) - r.Lab;
                long credit = Math.Min(gap * LearnShare(leader.Publish) / 1000, plan.Total[plan.Count - 1] * 1000 - r.Lab);
                if (credit <= 0)
                {
                    continue;
                }
                int before = Held(r);
                r.Lab += credit;
                learned++;
                int after = Held(r);
                if (after > before)
                {
                    notes?.Add(new RivalNote { Rival = i, Kind = SectorRules.NoteResearched, Detail = after - 1 });
                }
            }
            return learned;
        }

        // ---------------------------------------------------------------- the rival studios

        public const int StudioEdgeMost = 6;          // points of quality a rival studio's research gives its releases at the most
        public static readonly int[] StudioEdgeDays = { 400, 300, 200 };   // days of research for each point of it, by scope (indie, mid, big): a big studio learns fastest

        /// <summary>
        /// The points of quality a rival studio's research adds to a release, one for each <see cref="StudioEdgeDays"/> days since the labs began, to <see cref="StudioEdgeMost"/>.
        /// A function of the scope and two days the files hold, so a guest and a host read the same release. None before the first point or without a first day.
        /// </summary>
        public static int StudioEdge(int scope, int day, int firstDay)
        {
            if (firstDay <= 0 || day <= firstDay)
            {
                return 0;
            }
            return Math.Min(StudioEdgeMost, (day - firstDay) / StudioEdgeDays[Math.Max(0, Math.Min(StudioEdgeDays.Length - 1, scope))]);
        }

        // ---------------------------------------------------------------- the player's studio: what its lab has learned, read where the studio works

        /// <summary>
        /// The thousandths of a studio's engineers' points that are not spent on its games on a day: the engine's share of them (<paramref name="engineCut"/>) and the lab's research share of
        /// what is left, so the research costs the games exactly what the lab earns of it. The engine's alone with no research share.
        /// </summary>
        public static int StudioCut(int engineCut, int share)
        {
            int taken = SlowerBy(share);
            return taken <= 0 ? engineCut : 1000 - (1000 - Math.Max(0, Math.Min(1000, engineCut))) * (1000 - taken) / 1000;
        }

        /// <summary>The work a new game takes after a lab's engine technologies, thousandths of the work: a cut (minus) of the figure, never less than a third of it.</summary>
        public static long CutWork(long work, int cut) => cut == 0 ? work : Math.Max(work / 3, work * (1000 + cut) / 1000);

        /// <summary>A family's craft with what a lab added (thousandths of a point): the whole points into the craft, never past its top of 100, and the rest carried as thousandths.</summary>
        public static void Craft(ref int craft, ref int extra, int added)
        {
            if (added == 0)
            {
                return;
            }
            int total = craft * 1000 + extra + added;
            craft = Math.Max(0, Math.Min(100, total / 1000));
            extra = craft >= 100 ? 0 : Math.Max(0, total - craft * 1000);
        }

        /// <summary>
        /// A studio's crew with what its lab has learned: the craft figures raised by their thousandths of a point (the whole points into the craft, the rest beside it),
        /// its day's points by the generations' pace, and its faults by the technologies'
        /// (<see cref="ResearchEffect.Scale(int,int)"/>). The crew itself, to the digit, when the lab has learned nothing.
        /// </summary>
        public static StudioCrew StudioCrewOf(StudioCrew c, in ResearchEffect edge)
        {
            if (!edge.Any)
            {
                return c;
            }
            Craft(ref c.CraftEngineering, ref c.ExtraEngineering, edge.CraftEng);
            Craft(ref c.CraftDesign, ref c.ExtraDesign, edge.CraftDesign);
            Craft(ref c.CraftProduct, ref c.ExtraProduct, edge.CraftProduct);
            c.Engineering = ResearchEffect.Scale(c.Engineering, edge.Pace);
            c.Design = ResearchEffect.Scale(c.Design, edge.Pace);
            c.Product = ResearchEffect.Scale(c.Product, edge.Pace);
            c.Faults = ResearchEffect.Scale(c.Faults, edge.Faults);
            return c;
        }
    }
}
