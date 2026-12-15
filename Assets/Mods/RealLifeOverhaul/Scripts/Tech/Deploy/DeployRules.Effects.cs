using System;
using System.Collections.Generic;
using RealLifeOverhaul.Markets;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What a deal does to its client: the base of the client's business the product reaches, the lift on it, the customers an own business gains, what a month's result does to a listed client's
    /// share price and to the public's trust in a department, and the own businesses a deal may be with. Whole numbers only. Game-free. COST: a few integer sums a deal a day.
    /// </summary>
    public static partial class DeployRules
    {
        /// <summary>
        /// What a year of the client's business the product reaches comes to, cents: a listed company's turnover times its size's share (a division of it, never the whole firm), a department's
        /// work as the catalogue has it, an own business's takings of yesterday over a year (<paramref name="ownYear"/>).
        /// </summary>
        public static long CoveredYear(DeployClass cls, int size, int client, long ownYear)
        {
            switch (cls)
            {
                case DeployClass.Department: return DeployCatalogue.DepartmentCovered;
                case DeployClass.Own: return Math.Max(0L, ownYear);
                default:
                    CompanyDef c = MarketCatalogue.Find(client);
                    return c == null ? 0L : (long)c.RevenueM * DeployCatalogue.TurnoverUnit * DeployCatalogue.Coverage[Clamp(size, 0, (int)DeploySize.Count - 1)] / 10000;
            }
        }

        /// <summary>
        /// The lift a deal gives its client now, thousandths of the covered base: a Lift deal's, held to what an own business's customers can rise by (the written figure is bounded again by
        /// business pressure); none for a Shield deal, which keeps attacks off instead.
        /// </summary>
        public static int LiftOf(Deployment d, DeployBrief b)
        {
            if (b == null || b.Lane != DeployLane.Lift)
            {
                return 0;
            }
            int up = Math.Max(0, d.Uplift);
            return d.K == DeployClass.Own ? OwnLift(up) : up;
        }

        /// <summary>
        /// The lift an own business can show: whole per cent of customers (a tenth of the thousandths), at most 6 per cent, so what the page says and what is written are one figure.
        /// </summary>
        public static int OwnLift(int lift) => Math.Min(Math.Max(0, lift), DeployCatalogue.OwnFootfallMost * 10) / 10 * 10;

        /// <summary>What the lift gains the client in a day, cents (the covered year spread over the money year).</summary>
        public static long GainDay(long coveredYear, int lift) => Math.Max(0L, coveredYear) * Math.Max(0, lift) / 1000 / DeployCatalogue.YearDays;

        /// <summary>What the lift gains the client in a month, cents: the figure the page shows.</summary>
        public static long GainMonth(long coveredYear, int lift) => Math.Max(0L, coveredYear) * Math.Max(0, lift) / 1000 / DeployCatalogue.TermMonths;

        /// <summary>
        /// The per cent more customers a deal brings an own business now: a Lift deal at work, a tenth of its lift, at most 6. None for another class, a Shield
        /// deal or a deal not at work.
        /// </summary>
        public static int FootfallPct(Deployment d, DeployBrief b) => d.K == DeployClass.Own && d.Running ? Math.Min(DeployCatalogue.OwnFootfallMost, LiftOf(d, b) / 10) : 0;

        /// <summary>
        /// The per cent each own business has now from the deals at work, by place: the sum of its Lift deals' (one a lane, so one), at most 6. <paramref name="into"/> is cleared first and holds
        /// only places with something.
        /// </summary>
        public static void Footfalls(DeployFile f, Dictionary<string, int> into)
        {
            into.Clear();
            for (int i = 0; f != null && i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                int pct = d.K == DeployClass.Own && d.ClientPlace.Length > 0 ? FootfallPct(d, DeployCatalogue.BriefOf(d.Brief)) : 0;
                if (pct > 0)
                {
                    into.TryGetValue(d.ClientPlace, out int had);
                    into[d.ClientPlace] = Math.Min(DeployCatalogue.OwnFootfallMost, had + pct);
                }
            }
        }

        /// <summary>
        /// The places whose figure differs between two tables (new, gone or changed), into <paramref name="into"/> (cleared first): the businesses whose
        /// promotion is written again, and only those.
        /// </summary>
        public static void Changed(Dictionary<string, int> had, Dictionary<string, int> now, List<string> into)
        {
            into.Clear();
            foreach (KeyValuePair<string, int> n in now)
            {
                if (!had.TryGetValue(n.Key, out int before) || before != n.Value)
                {
                    into.Add(n.Key);
                }
            }
            foreach (KeyValuePair<string, int> h in had)
            {
                if (!now.ContainsKey(h.Key))
                {
                    into.Add(h.Key);
                }
            }
        }

        /// <summary>The move on a listed client's share price a month's result brings, basis points: up for a good month, down for a poor one, nothing between.</summary>
        public static int MonthMood(int average) => average >= DeployCatalogue.GoodPerf ? DeployCatalogue.MoodGood : average < DeployCatalogue.BadPerf ? DeployCatalogue.MoodBad : 0;

        /// <summary>The move on the public's trust a month's result brings a department, points: a good month earns one.</summary>
        public static int MonthFame(int average) => average >= DeployCatalogue.GoodPerf ? DeployCatalogue.FameGood : 0;

        /// <summary>
        /// A mood move on a listed client's price, held so the deal never moves it more than <see cref="DeployCatalogue.MoodMost"/> in all, either way. Returns what moves now, basis points
        /// (zero for a class that is not listed); the deal remembers the total.
        /// </summary>
        public static int Mood(Deployment d, int bp)
        {
            if (d.K != DeployClass.Listed || d.Client <= 0 || bp == 0)
            {
                return 0;
            }
            int total = Clamp(d.Mood + bp, -DeployCatalogue.MoodMost, DeployCatalogue.MoodMost);
            int moved = total - d.Mood;
            d.Mood = total;
            return moved;
        }

        /// <summary>A move on the public's trust at a department's deal, points; the deal remembers the total. Zero for another class.</summary>
        public static int Trust(Deployment d, int points)
        {
            if (d.K != DeployClass.Department || points == 0)
            {
                return 0;
            }
            d.Fame = Clamp(d.Fame + points, -1000, 1000);
            return points;
        }

        /// <summary>
        /// An own client's place no longer one of the player's businesses that can be one (sold, closed, no longer a business that takes customers): its offer is
        /// declined, its deal ends quietly and its
        /// renewal goes. Returns how many records changed. <paramref name="stands"/> null means it could not be asked today: nothing is touched.
        /// </summary>
        public static int OwnGone(DeployFile f, Func<string, bool> stands, int day)
        {
            if (stands == null)
            {
                return 0;
            }
            int changed = 0;
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                if (d.K != DeployClass.Own || d.Over || stands(d.ClientPlace))
                {
                    continue;
                }
                bool open = d.Open;
                Close(d, open ? DeployStage.Declined : DeployStage.Ended, day);
                if (!open)
                {
                    DeclineRenewals(f, d.Id, day);
                }
                changed++;
            }
            return changed;
        }
    }
}
