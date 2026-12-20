using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The roles a support company's plan counts, in the order its page lists them. Support engineers have a line of their own: no ticket waits for them.</summary>
    public static class SupportCraft
    {
        public const int Agent = 0, Lead = 1, Manager = 2, Count = 3;
    }

    /// <summary>A support company's plan: how many of each role must be at work a day to answer so many tickets, beside who was at work on the team's last day at work.</summary>
    public sealed class SupportPlan
    {
        public bool AsAsked;              // no number was asked for: the plan is for the work asked of the firm now, or for a hundred tickets where nothing is
        public long Wanted;               // basic tickets a day the plan is for, before the engineers take any out
        public long Asked;                // basic tickets a day asked of the firm now, before the engineers too
        public readonly int[] Need = new int[SupportCraft.Count];       // people of a role at work a whole day
        public readonly int[] HaveDays = new int[SupportCraft.Count];   // the time of those there are on their last day at work, thousandths of full days
        public int FixerDays;             // ...and the support engineers'
        public int Cut;                   // thousandths of the tickets they take out in a usual week
        public long NextTenths;           // what one more of them would save a day, tenths of an agent; 0 when they take out the most they can
        public int Share;                 // thousandths of the plan's tickets that this team answers in a usual week, 1000 at most

        /// <summary>People of a role to take on for the plan; 0 when there are enough.</summary>
        public int More(int craft) => (int)(Math.Max(0L, Need[craft] * 1000L - HaveDays[craft] + 999) / 1000);

        /// <summary>People of a role beyond what the plan needs.</summary>
        public int Spare(int craft) => (int)(Math.Max(0L, HaveDays[craft] - Need[craft] * 1000L) / 1000);
    }

    /// <summary>
    /// A support company's team plan, the twin of a product's (PlanRules): the fewest people who answer the tickets asked of the firm, or a number the player wants to be ready for, by the
    /// same sums its day uses (<see cref="Capacity"/>, <see cref="Cut"/>, <see cref="ManagersAsked"/>). The number wanted is kept where a product's pace is (Firm.Want) and moves by the same
    /// steps. Worked out when a page is written, never per frame. Game-free.
    /// </summary>
    public static partial class SupportRules
    {
        /// <summary>
        /// The fewest people at work a day who answer a load (thousandths of a basic ticket, after the engineers' cut) in a usual week. A lead is planned from the seventh agent of a group on:
        /// with fewer to coach a lead adds less than one more agent would. Between two teams of as many people the one with more leads is taken, so the plan does not swing as the load grows.
        /// </summary>
        public static void TeamFor(long load, out int agents, out int leads)
        {
            agents = leads = 0;
            if (load <= 0)
            {
                return;
            }
            long day = FirmsCatalogue.TicketsPerPerson * 1000L, lift = day * SupportCatalogue.LeadLift / 1000;
            int least = int.MaxValue;
            for (int l = 0; ; l++)
            {
                int full = l * SupportCatalogue.AgentsPerLead;
                int a = (int)Math.Max(1L, (Math.Max(0L, load - full * lift) + day - 1) / day);   // with every one of these leads' groups full, the agents whose own pace answers the rest
                if (a < full)
                {
                    a = (full - 1) * (day + lift) >= load ? full - 1 : full;   // the last group may lack one agent and its lead still pays; a smaller one is no group
                }
                if (a + l <= least)
                {
                    least = a + l;
                    agents = a;
                    leads = l;
                }
                if (a <= full)
                {
                    return;   // every agent is coached: one more lead has nobody to coach
                }
            }
        }

        /// <summary>
        /// A support company's plan from the people of its last day at work (the team it is judged by), its pool as it stands (null for none) and the tickets a day the player wants (0: the work
        /// asked now). The engineers count as they are; the account managers are those the products handed over ask for now, since no wanted ticket says whose account it is.
        /// </summary>
        public static SupportPlan Plan(in Crew c, SupportPool pool, int want)
        {
            long asked = pool != null ? pool.Load : 0;
            long load = want > 0 ? PlanRules.Kept(want) * 1000L : asked > 0 ? asked : PlanRules.Hundred * 1000L;
            var r = new SupportPlan { AsAsked = want <= 0, Wanted = (load + 999) / 1000, Asked = (asked + 999) / 1000, FixerDays = c.FixerDays, Cut = Cut(c, false) };
            long left = load * (1000 - r.Cut) / 1000;
            TeamFor(left, out r.Need[SupportCraft.Agent], out r.Need[SupportCraft.Lead]);
            r.Need[SupportCraft.Manager] = pool != null ? (int)((pool.ManagersAsked + 999) / 1000) : 0;
            r.HaveDays[SupportCraft.Agent] = c.AgentDays;
            r.HaveDays[SupportCraft.Lead] = c.LeadDays;
            r.HaveDays[SupportCraft.Manager] = c.ManagerDays;
            int next = Math.Min(SupportCatalogue.FixerCutMost, r.Cut + SupportCatalogue.FixerCutEach) - r.Cut;
            r.NextTenths = next > 0 ? AgentTenths(load * next / 1000) : 0;
            r.Share = left <= 0 ? 1000 : (int)Math.Min(1000L, Capacity(c, SupportCatalogue.ModeSteady) * 1000 / left);
            return r;
        }
    }
}
