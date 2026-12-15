using System;

namespace RealLifeOverhaul.Tech
{
    public static partial class ResearchRules
    {
        public const int NoteNone = 0, NoteAfford = 1, NoteDue = 2, NoteAdrift = 3;   // what a lab has to tell the player on a day, if anything

        // ---------------------------------------------------------------- what a manager chooses at the desk

        /// <summary>
        /// How hard a manager pushes the lab: steady, and careful when the firm's technical debt is over <see cref="ResearchCatalogue.DebtCareful"/> thousandths. Never a crash: a crash is the
        /// owner's choice to make with the debt in view.
        /// </summary>
        public static int SoundHard(int debt) => debt > ResearchCatalogue.DebtCareful ? ResearchCatalogue.HardCareful : ResearchCatalogue.HardSteady;

        /// <summary>The desk's answer a manager gives to the review's third question: keep the work in house (it costs nothing, and it is the owner's to publish or to pay for a patent).</summary>
        public const int SoundWorkAnswer = 2;

        /// <summary>
        /// The branch a manager has the lab push: that of the oldest project under way (a tree's generation is Build's), else the branch with the most levels still to take in the trees the
        /// firm makes products of (<paramref name="trees"/>, one bit a tree), Build first on a tie.
        /// </summary>
        public static int SoundBranch(LabFirm lab, int trees)
        {
            if (lab == null)
            {
                return (int)ResearchBranch.Build;
            }
            ResearchProject oldest = null;
            for (int i = 0; i < lab.Projects.Count; i++)
            {
                oldest = oldest == null || lab.Projects[i].Start < oldest.Start ? lab.Projects[i] : oldest;
            }
            if (oldest != null)
            {
                ResearchNode node = ResearchCatalogue.ById(oldest.Id);
                return node != null ? node.Branch : (int)ResearchBranch.Build;
            }
            int best = (int)ResearchBranch.Build;
            long most = -1;
            for (int b = 0; b < (int)ResearchBranch.Count; b++)
            {
                long left = 0;
                for (int i = 0; i < ResearchCatalogue.Nodes.Length; i++)
                {
                    ResearchNode n = ResearchCatalogue.Nodes[i];
                    left += n.Branch == b && (trees & (1 << n.Tree)) != 0 ? Math.Max(0, n.Levels - lab.LevelOf(n.Id)) : 0;
                }
                if (left > most)
                {
                    most = left;
                    best = b;
                }
            }
            return best;
        }

        // ---------------------------------------------------------------- what a lab tells when the player has not looked

        /// <summary>True for a lab the player has taken up: a share set, a technology taken or under way, or a review held. A lab nobody has touched is never nagged.</summary>
        public static bool Engaged(LabFirm lab) => lab != null && (lab.Share > 0 || lab.Nodes.Count > 0 || lab.Projects.Count > 0 || lab.Reviewed > 0);

        /// <summary>
        /// The one thing a lab has to tell on a day, and it is marked told so it is never said twice: that the bank can pay for a first technology (once, when <paramref name="mayAfford"/>:
        /// the caller tells one a day), that a review is due (once for each review), or that the lab has drifted for want of one (once for each). Nothing for a lab nobody has taken up, but
        /// the first. A review or a drift is told only when <paramref name="mayNag"/> (the caller tells one a day), and a lab that may not yet is told on a later day.
        /// <paramref name="firstRp"/> is the dearest the cheapest first technology of its trees' first level is.
        /// </summary>
        public static int Remind(LabFirm lab, int day, long firstRp, bool mayAfford, bool mayNag = true)
        {
            if (lab == null)
            {
                return NoteNone;
            }
            if ((lab.Told & ResearchCatalogue.ToldAfford) == 0 && lab.Nodes.Count == 0 && lab.Projects.Count == 0 && lab.Bank >= firstRp && mayAfford)
            {
                lab.Told |= ResearchCatalogue.ToldAfford;
                return NoteAfford;
            }
            if (!Engaged(lab))
            {
                return NoteNone;
            }
            if (!mayNag)
            {
                return NoteNone;   // another lab's review was told today: this one waits for tomorrow, still untold
            }
            int last = lab.Reviewed > 0 ? lab.Reviewed : lab.Since;
            if (Adrift(lab, day))
            {
                if (lab.DriftTold != last)
                {
                    lab.DriftTold = last;
                    return NoteAdrift;
                }
                return NoteNone;
            }
            if (day >= lab.Until && day - last >= ResearchCatalogue.ReviewDays && lab.DueTold != last)
            {
                lab.DueTold = last;
                return NoteDue;
            }
            return NoteNone;
        }
    }
}
