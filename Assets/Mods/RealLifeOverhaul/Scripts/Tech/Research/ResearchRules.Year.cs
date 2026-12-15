using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What a year of a lab came to: the projects it began, the points it earned and spent, and the money at the prices given, cents.</summary>
    public struct ResearchYear
    {
        public int Projects;
        public long Earned;       // research points that went into the bank over the year
        public long Spent;        // research points the projects took
        public long Cents;        // the money the projects cost at the price level given
    }

    public static partial class ResearchRules
    {
        public const int YearDays = 365;   // the days of the labs' year test

        /// <summary>
        /// A year of a lab at the pace it has now, worked on the lab given (the caller gives a copy: this changes it): each day it earns its points as it stands (its share, its people, the
        /// review's state as it is) and ends what is due, and then begins the cheapest technology it can take a level of, on a bench, whenever the points and a bench allow. Money is not
        /// counted against it, only added up. Only the trees of the products the firm makes are taken. This is what the Options test of a year shows, and what the balance reads off.
        /// </summary>
        public static ResearchYear Year(LabFirm lab, int firmKind, long engineering, long crewMilli, int pooled, int people, int day, int priceLevel, bool engine)
        {
            var year = new ResearchYear();
            if (lab == null)
            {
                return year;
            }
            long before = lab.Bank, spentBefore = 0;
            for (int t = 0; t < lab.Spent.Length; t++)
            {
                spentBefore += lab.Spent[t];
            }
            long earned = 0;
            for (int d = day + 1; d <= day + YearDays; d++)
            {
                long bank = lab.Bank;
                Earn(lab, firmKind, engineering, crewMilli, d, pooled);
                earned += lab.Bank - bank;
                Finish(lab, d, null);
                ResearchQuote best = default(ResearchQuote);
                bool found = false;   // a default quote has no reason against it, so whether one was found is its own flag
                for (int n = 0; n < ResearchCatalogue.Nodes.Length; n++)
                {
                    ResearchNode node = ResearchCatalogue.Nodes[n];
                    if (!ResearchCatalogue.MakesTree(firmKind, node.Tree) || !ResearchCatalogue.Stands(node.Tree) || lab.LevelOf(node.Id) >= node.Levels)
                    {
                        continue;
                    }
                    ResearchQuote q = Quote(lab, node.Id, lab.LevelOf(node.Id) + 1, ResearchCatalogue.PaceNormal, d, people, long.MaxValue / 8, priceLevel, engine);
                    if (q.Ok && (!found || q.Rp < best.Rp || (q.Rp == best.Rp && q.Node < best.Node)))
                    {
                        best = q;
                        found = true;
                    }
                }
                if (found)
                {
                    Start(lab, best, d);
                    year.Cents += best.Pay(priceLevel);
                    year.Projects++;
                }
            }
            Finish(lab, day + YearDays, null);
            long spent = 0;
            for (int t = 0; t < lab.Spent.Length; t++)
            {
                spent += lab.Spent[t];
            }
            year.Earned = earned;
            year.Spent = spent - spentBefore;
            return year;
        }
    }
}
