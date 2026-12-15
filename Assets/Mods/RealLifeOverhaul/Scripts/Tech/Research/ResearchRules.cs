using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The rules of the tech firms' labs (design 4.1 to 4.5): what a lab has learned as the changes a product is run by, the first lab's heritage, how many projects a firm can run at
    /// once, how a review at the owner's desk steers the lab, and where the days a part stood still are given back. The points a day are in ResearchRules.Points, a project's price
    /// and its start in ResearchRules.Quote, its end in ResearchRules.Day, and the rivals' labs in ResearchRules.Rivals. Whole numbers only, no roll: the same on every machine.
    /// Game-free; EconomyCheck's ResearchChecks hold it. COST: a walk over a lab's nodes (sixty at the most) when the day sets a product's figures.
    /// </summary>
    public static partial class ResearchRules
    {
        // ---------------------------------------------------------------- what a lab has learned

        /// <summary>
        /// What a lab's technologies of a tree do to its products: each owned node's levels summed channel by channel, then each generation's pace and appeal. Appeal alone goes through
        /// the curve, the one change that stacks with no top in the rules it moves (<see cref="SectorRules.Lift"/>): slope one at nothing, never past
        /// <see cref="ResearchCatalogue.AppealGain"/>. All zero for a lab that owns nothing of the tree, so a product with no research is run as it was.
        /// </summary>
        public static ResearchEffect EffectOf(LabFirm lab, int tree)
        {
            var e = new ResearchEffect();
            if (lab == null || !ResearchCatalogue.Stands(tree))
            {
                return e;
            }
            long appeal = 0;
            bool game = tree == (int)ResearchTree.Game;   // a game's sales appeal is its tree's appeal: it goes through the same curve into its own figure
            for (int i = 0; i < lab.Nodes.Count; i++)
            {
                ResearchNode node = ResearchCatalogue.ById(lab.Nodes[i].Id);
                if (node == null || node.Tree != tree)
                {
                    continue;
                }
                for (int k = 0; k < node.Effects.Length; k++)
                {
                    NodeEffect x = node.Effects[k];
                    int change = x.At(lab.Nodes[i].Level);
                    if (x.Channel == ResearchChannel.Appeal || x.Channel == ResearchChannel.SalesAppeal)
                    {
                        appeal += change;
                    }
                    else
                    {
                        e.Add(x.Channel, change);
                    }
                }
            }
            int generations = lab.Gen[tree - 1];
            e.Pace += ResearchCatalogue.GenerationPace * generations;
            appeal += (long)ResearchCatalogue.GenerationAppeal * generations;
            int curved = SectorRules.Lift(appeal, ResearchCatalogue.AppealHalf, ResearchCatalogue.AppealGain);
            if (game)
            {
                e.SalesAppeal = curved;
            }
            else
            {
                e.Appeal = curved;
            }
            return e;
        }

        /// <summary>The research points a firm's first lab is given for the work its products already took: so much a feature, once, to a most.</summary>
        public static long Heritage(int features) => Math.Min(ResearchCatalogue.HeritageMost, (long)Math.Max(0, features) * ResearchCatalogue.HeritagePerFeature);

        /// <summary>A firm's first lab on a day: empty of technologies, no share set, the heritage bank in hand and marked given, so it is never given again.</summary>
        public static LabFirm NewLab(string place, int day, int features)
        {
            return new LabFirm { Place = place ?? string.Empty, Since = day, Heritage = true, Bank = Heritage(features) };
        }

        /// <summary>The projects a firm can run at once: one bench, and one more for each <see cref="ResearchCatalogue.BenchPeople"/> professionals, to a most.</summary>
        public static int Slots(int people) => Math.Min(ResearchCatalogue.BenchesMost, 1 + Math.Max(0, people) / ResearchCatalogue.BenchPeople);

        // ---------------------------------------------------------------- the review at the owner's desk

        /// <summary>The thousandths of its points a lab earns for its review's state on a day: more while a review's lift lasts, fewer once it has drifted a month, else as it is.</summary>
        public static int ReviewFactor(LabFirm lab, int day)
        {
            if (lab == null)
            {
                return 1000;
            }
            if (day < lab.Until)
            {
                return 1000 + ResearchCatalogue.ReviewLift;
            }
            return Adrift(lab, day) ? 1000 - ResearchCatalogue.Adrift : 1000;
        }

        /// <summary>True when a month has gone since the lab's last review, or since it first ran if it was never reviewed: a lab left alone drifts.</summary>
        public static bool Adrift(LabFirm lab, int day)
        {
            if (lab == null || day < lab.Until)
            {
                return false;
            }
            int last = lab.Reviewed > 0 ? lab.Reviewed : lab.Since;
            return last > 0 && day - last >= ResearchCatalogue.AdriftDays;
        }

        /// <summary>The thousandths of its points a lab earns for how hard its last review pushed it, while that lasts.</summary>
        public static int HardFactor(LabFirm lab, int day)
        {
            return lab != null && day < lab.HardUntil ? ResearchCatalogue.HardPoints[Math.Max(0, Math.Min(ResearchCatalogue.Hards - 1, lab.Hard))] : 1000;
        }

        /// <summary>
        /// A review held at the owner's desk, or a manager's: the lab's points lift for the fortnight, the branch asked for is cut in days for projects begun in it, and how hard it
        /// pushes sets the points and leaves its debt on the firm (a crash adds some, being careful pays some down). A manager's review is worth their <paramref name="strength"/>,
        /// thousandths: it lasts that share of the fortnight. Returns the technical debt it moved the firm's by, thousandths.
        /// </summary>
        public static int Review(LabFirm lab, Firm firm, int branch, int hard, int day, int strength = 1000)
        {
            int window = ResearchCatalogue.ReviewDays * Math.Max(0, Math.Min(1000, strength)) / 1000;
            int pushed = Math.Max(0, Math.Min(ResearchCatalogue.Hards - 1, hard));
            lab.Reviewed = day;
            lab.Until = day + window;
            lab.Steer = Math.Max(0, Math.Min((int)ResearchBranch.Count - 1, branch));
            lab.SteerUntil = day + window;
            lab.Hard = pushed;
            lab.HardUntil = day + window;
            int before = firm != null ? firm.Debt : 0;
            if (firm != null)
            {
                firm.Debt = Math.Max(0, Math.Min(1000, firm.Debt + ResearchCatalogue.HardDebt[pushed]));
            }
            return firm != null ? firm.Debt - before : 0;
        }

        /// <summary>The thousandths of a project's days a review's push takes off a technology's project begun on a day: its branch is the one pushed, and the push still lasts.</summary>
        public static int SteerCut(LabFirm lab, ResearchNode node, int day)
        {
            return lab != null && node != null && lab.Steer == node.Branch && day < lab.SteerUntil ? ResearchCatalogue.SteerCut : 0;
        }

        // ---------------------------------------------------------------- the days a part stood still

        /// <summary>
        /// The clocks of every lab moved on by the days the part did not run (the option was off, or the firms were), so a project is not found done and a review not drifting for
        /// want of a day passing. Nothing earned meanwhile, nothing lost. Returns how many labs moved.
        /// </summary>
        public static int Shift(ResearchFile file, int days)
        {
            if (file == null || days <= 0)
            {
                return 0;
            }
            file.FirstDay = Later(file.FirstDay, days);   // the rival studios' research counts days the labs ran: the days it stood still are not among them
            for (int i = 0; i < file.Labs.Count; i++)
            {
                LabFirm lab = file.Labs[i];
                lab.Since = Later(lab.Since, days);
                lab.Reviewed = Later(lab.Reviewed, days);
                lab.Until = Later(lab.Until, days);
                lab.SteerUntil = Later(lab.SteerUntil, days);
                lab.HardUntil = Later(lab.HardUntil, days);
                lab.DueTold = Later(lab.DueTold, days);     // the day of the review each notice was told for moves with it, so the same review is not told twice
                lab.DriftTold = Later(lab.DriftTold, days);
                for (int p = 0; p < lab.Projects.Count; p++)
                {
                    lab.Projects[p].Start += days;
                    lab.Projects[p].Done += days;
                }
            }
            return file.Labs.Count;
        }

        // A day moved on, unless it is 0 (never).
        private static int Later(int day, int days) => day > 0 ? day + days : day;
    }
}
