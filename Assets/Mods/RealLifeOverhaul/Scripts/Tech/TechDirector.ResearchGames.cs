using System;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Tech research for the game studio and the city's answer (design 4.6, 4.16 stage 2): what a studio's lab has learned is read where the studio builds and sells its games (the
    /// crew's craft and faults, the work of a new game at its greenlight, servers, piracy, the tail, hype, appeal and copies), the review's third question (what the lab does with its
    /// work, and what a patent costs), the rivals learning from the player's lead, and the rival studios' research counted into their releases. The rules are ResearchRules'
    /// (Research/ResearchRules.Games); this part reads the files into them and tells what happened. COST: a lab's nodes summed once a game a day, and every thirtieth day one pass over
    /// the rival products; nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private static readonly Func<RivalProduct, string, bool> LearnPartnered = TechBridges.ResearchPartneredWith;

        // ---------------------------------------------------------------- what a studio's lab has learned, on its games

        // Every game of the studio (or only those of the firm at <place>, when a project ended there) carries what its product does: the same figures the products' pages read.
        private void SyncGameEdges(string place = null)
        {
            for (int i = 0; _studioOn && _studio != null && _firmsFile != null && i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                GameDev g = p.K == ProductKind.Game && (place == null || p.Place == place) ? _studio.GameOf(p.Id) : null;
                if (g != null)
                {
                    g.Edge = p.Edge;
                }
            }
        }

        // The rival studios count the labs from the day they began, while the option runs.
        private void SyncStudioEdge()
        {
            _studio.EdgeFrom = _researchOn && _research != null && _research.FirstDay > 0 ? _research.FirstDay : -1;
        }

        // The work a new game of a studio takes less, thousandths (a minus): what its lab's engine technologies have learned, 0 with none or with research off.
        internal int ResearchWorkCut(string place)
        {
            LabFirm lab = _researchOn ? _research.LabAt(place) : null;
            return lab != null ? ResearchRules.EffectOf(lab, (int)ResearchTree.Game).WorkCut : 0;
        }

        // True when the studio at a place has built its own engine (the upgrade of it waits for that); a firm that is no studio has no such wait.
        private bool ResearchEngineReady(string place)
        {
            FirmPlace firm = FirmOf(place);
            if (firm == null || firm.File.K != FirmKind.Games)
            {
                return true;
            }
            StudioEngine e = _studioOn ? _studio.EngineAt(place) : null;
            return e != null && e.Ready;
        }

        // The studio's crew's cut with the lab's share added: the engine takes its thousandths of the engineers' points and the lab's research share takes its own of what is left.
        private int ResearchStudioCut(string place, int engineCut)
        {
            LabFirm lab = _researchOn ? _research.LabAt(place) : null;
            return ResearchRules.StudioCut(engineCut, lab != null ? lab.Share : 0);
        }

        // ---------------------------------------------------------------- the review's third question

        /// <summary>
        /// The review's third question answered for a firm's lab: what it does with its work. <paramref name="answer"/> is the desk's (0 publish, 1 patent, 2 keep it in house). A patent
        /// takes its fee from the wallet at the firm first (and is refused with the money short); publishing gives the firm's name something if a project has finished since it last
        /// published; each tells the paper once, if there was new work to tell of. How fast the rivals learn from the lab follows (ResearchRules.Learn). Returns what was done, for the
        /// review's notice; nothing is changed when it is not done.
        /// </summary>
        public ResearchPublished ResearchPublish(string place, int answer)
        {
            var r = new ResearchPublished { Choice = ResearchRules.PublishOfDesk(answer) };
            try
            {
                FirmPlace firm = _researchOn ? FirmOf(place) : null;
                LabFirm lab = firm != null ? ResearchLab(place) : null;
                if (!_researchOn || firm == null || lab == null || Save == null)
                {
                    r.Why = _researchOn ? ResearchWhy.NoLab : ResearchWhy.Off;
                    return r;
                }
                bool fresh = lab.Fresh > 0;
                long pay = 0;
                if (r.Choice == ResearchRules.Patent)
                {
                    r.Cents = ResearchRules.PatentFee(lab);
                    pay = r.Cents * (Prices.Level > 0 ? Prices.Level : 1000) / 1000;
                    if (pay > 0 && !ResearchGame.Pay(pay, firm.Reg, firm.File.Name))
                    {
                        r.Why = ResearchWhy.NoCash;
                        lab.Publish = ResearchRules.KeepInHouse;   // the notice says the lab keeps its work in house: so it does, until the next review
                        r.Short = Math.Max(1L, pay - ResearchGame.Cash);
                        r.Key = "reallife_research_patent_short";
                        r.Pairs = new[] { "firm", firm.File.Name, "money", TechText.Cents(pay) };
                        return r;
                    }
                    firm.File.RnD += pay;   // a patent is research and development in the tax's own words
                    r.Pairs = pay > 0 ? new[] { "firm", firm.File.Name, "money", TechText.Cents(pay) } : null;
                }
                r.Name = ResearchRules.SetPublish(lab, firm.File, r.Choice);
                r.Done = true;
                r.Key = r.Choice == ResearchRules.Patent ? pay > 0 ? "reallife_research_patented" : "reallife_research_patented_free" : r.Choice == ResearchRules.Publish
                    ? r.Name > 0 ? "reallife_research_published" : "reallife_research_published_quiet" : "reallife_research_kept";
                r.Pairs = r.Pairs ?? new[] { "firm", firm.File.Name };
                if (fresh && r.Choice == ResearchRules.Publish)
                {
                    Story("reallife_research_news_published", "name", firm.File.Name);
                }
                else if (fresh && r.Choice == ResearchRules.Patent)
                {
                    Story("reallife_research_news_patented", "name", firm.File.Name);
                }
                if (Verbose)
                {
                    string chose = r.Choice == ResearchRules.Publish ? "to publish" : r.Choice == ResearchRules.Patent ? "to patent" : "to keep its work in house";
                    Logger?.Info("Tech check (research, day " + Save.Day + "): " + firm.File.Name + "'s lab chose " + chose + " (name +" + r.Name + ", " + r.Cents + " cents): PASS");
                }
                ChangedTech();
            }
            catch (Exception e)
            {
                Fault("research, the review's third question", e);
                r.Done = false;
            }
            return r;
        }

        // ---------------------------------------------------------------- the rivals learn

        // Every thirtieth day the rivals behind the player's labs close part of the gap, as the labs' choice lets them; a step crossed is told with the day's other news.
        private void ResearchLearn(int day)
        {
            int learned = ResearchRules.Learn(_sector, _research, day, _rivalNotes, LearnPartnered);
            if (learned > 0 && Verbose)
            {
                Logger?.Info("Tech check (research, rivals, day " + day + "): " + learned + " rival lab(s) learned from the player's labs by what each lab does with its work: PASS");
            }
        }

        // A tree finished at a firm today is a line in the paper (the last of its technologies to reach its top).
        private void ResearchTreeNews(FirmPlace firm, ResearchDone d)
        {
            ResearchNode node = ResearchCatalogue.IsGeneration(d.Id) ? null : ResearchCatalogue.ById(d.Id);
            LabFirm lab = node != null ? _research.LabAt(firm.File.Place) : null;
            if (lab != null && d.To == node.Levels && lab.Complete(node.Tree))
            {
                Story("reallife_research_news_tree", "name", firm.File.Name, "tree", TechText.T(ResearchCatalogue.TreeKeys[node.Tree - 1]));
            }
        }
    }
}
