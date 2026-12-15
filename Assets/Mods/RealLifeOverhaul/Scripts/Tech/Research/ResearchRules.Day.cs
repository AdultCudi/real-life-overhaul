using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A project that ended: the technology (or the tree's generation project) and the levels it went between, for the director to tell.</summary>
    public struct ResearchDone
    {
        public int Id, From, To;
    }

    public static partial class ResearchRules
    {
        /// <summary>
        /// The projects of a lab that end on a day or before it (the day's clock never goes back): the level is the firm's from now on, or the tree's generation is done, and the bench
        /// is free. Oldest first. Returns how many ended, each added to <paramref name="into"/> if it is given.
        /// </summary>
        public static int Finish(LabFirm lab, int day, List<ResearchDone> into)
        {
            int ended = 0;
            for (int i = 0; lab != null && i < lab.Projects.Count; i++)
            {
                ResearchProject p = lab.Projects[i];
                if (p.Done > day)
                {
                    continue;
                }
                if (ResearchCatalogue.IsGeneration(p.Id))
                {
                    int tree = ResearchCatalogue.TreeOfNode(p.Id) - 1;
                    lab.Gen[tree] = Math.Max(lab.Gen[tree], p.To);
                }
                else
                {
                    lab.SetLevel(p.Id, p.To);
                }
                lab.Fresh++;
                into?.Add(new ResearchDone { Id = p.Id, From = p.From, To = p.To });
                lab.Projects.RemoveAt(i--);
                ended++;
            }
            return ended;
        }
    }
}
