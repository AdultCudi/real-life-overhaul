using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Tech research (Tech/Research, design 4.1 to 4.6), under the tech firms' markets and its own option: each tech firm that makes products has a lab that earns research points from
    /// its engineers' share, its scientists and its kind, the player spends them with money on technologies that change how its products sell and cost to run, and the rival
    /// companies and startups research too. The rules are ResearchRules'; this part reads the firms into them, books the money and tells what happened. Accepting a project, setting a
    /// share and reading a quote are the entry points the pages press (their screens are another part's). Off, nothing is earned, spent or applied, the files are kept and the clocks
    /// stand still. COST: one pass over the firms' labs inside the firms' day, a lab's nodes (sixty at the most) summed once a product a morning, and a pass over the rival products
    /// inside the markets' day; nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private ResearchFile _research;
        private bool _researchOn;
        private Func<string, bool> _keepLab;
        private int _researchToldDay = -1;               // the day a rival's step was last told: one a day
        private int _researchDoneDay = -1, _researchDoneTold;   // the day projects' ends were last told, and how many were: two are named, one line stands for the rest
        private bool _researchWrite;                     // a project ended in the firms' day: the apps are written again once, after the last firm
        private readonly List<ResearchDone> _researchDone = new List<ResearchDone>(4);
        private static readonly int HotDayResearch = HotSpots.Slot("Tech: day, research");
        private static readonly TechApp.StudioWords ResearchWords = new TechApp.StudioWords();

        /// <summary>The labs' file; null while the part is off.</summary>
        public ResearchFile Research => _researchOn ? _research : null;

        /// <summary>True while the part runs: the option is on and the tech firms' markets are.</summary>
        internal bool ResearchRuns => _researchOn;

        // ---------------------------------------------------------------- start, stop and the save

        private void StartResearch()
        {
            GameInstance save = Save;
            ResearchFile file = ResearchStore.Load(save.modData, out int version);
            _research = file ?? new ResearchFile();
            _research.FirstDay = _research.FirstDay > 0 ? _research.FirstDay : save.Day;
            _researchToldDay = _researchAffordDay = _researchNagDay = -1;   // the director lives across saves: no day told for another save counts here
            _researchDoneDay = -1;
            _researchWrite = false;
            _keepLab = place => _firmsFile != null && _firmsFile.FirmAt(place) != null;
            _researchOn = true;
            _sector.Research = true;
            CatchUpMoves(MoveRules.PartResearch);
            SeedLabBase();   // the pooled lab's yesterday is in the save: the first night after a load pools as any other
            SetResearchEdges();
            TechBridges.ResearchSessionsNow(true);
            Logger?.Info("Tech: tech research " + (file == null ? "opened for this save" : "loaded (version " + version + ")") + " on day " + save.Day + ": " + _research.Labs.Count
                         + " lab(s); the rivals' labs "
                         + (_research.Started ? "are running" : "are set going on the first day, behind by " + ResearchCatalogue.RivalGraceDays + " days of their income") + ".");
        }

        private void StopResearch(bool keep)
        {
            if (!_researchOn)
            {
                return;
            }
            if (keep && Save != null && _research != null)
            {
                WriteResearch(Save.modData);
            }
            _researchOn = false;
            TechBridges.ResearchSessionsNow(false);
            if (_sector != null)
            {
                _sector.Research = false;
            }
            ClearResearchEdges();
        }

        private void WriteResearch(Dictionary<string, string> data)
        {
            if (_research != null && data != null)
            {
                KeepLabBase();
                data[ResearchStore.Key] = ResearchStore.Write(_research);
            }
        }

        /// <summary>For the save tools: the labs' line is forgotten; the timer starts the part again from the firms as they stand, the rivals' labs set going afresh.</summary>
        public void ForgetResearch()
        {
            try
            {
                StopResearch(false);
                _research = null;
                Save?.modData?.Remove(ResearchStore.Key);
            }
            catch (Exception e)
            {
                Fault("the save tools", e);
            }
        }

        // ---------------------------------------------------------------- what the labs have learned, on the products

        // What a product carries: its firm's lab's technologies for its kind (none while the part is off, for a withdrawn product or a kind with no tree).
        private ResearchEffect ResearchEdgeOf(Product p)
        {
            if (!_researchOn || p.Stage >= 2)
            {
                return default(ResearchEffect);
            }
            int tree = ResearchCatalogue.TreeOf(p.K);
            return tree == (int)ResearchTree.None ? default(ResearchEffect) : ResearchRules.EffectOf(_research.LabAt(p.Place), tree);
        }

        private void SetResearchEdges()
        {
            for (int i = 0; _firmsFile != null && i < _firmsFile.Products.Count; i++)
            {
                _firmsFile.Products[i].Edge = ResearchEdgeOf(_firmsFile.Products[i]);
            }
            SyncGameEdges();
        }

        // The part is off: no product of the player's and no rival carries anything, so every figure is run as it was without research.
        private void ClearResearchEdges()
        {
            for (int i = 0; _firmsFile != null && i < _firmsFile.Products.Count; i++)
            {
                _firmsFile.Products[i].Edge = default(ResearchEffect);
            }
            for (int i = 0; _sector != null && i < _sector.Rivals.Count; i++)
            {
                _sector.Rivals[i].Edge = default(ResearchEffect);
            }
            SyncGameEdges();
            if (_studio != null)
            {
                _studio.EdgeFrom = -1;
            }
        }

        // A project ended at a firm: its products (and its games) carry it from now. The apps are written again once, by the caller, after the day's firms.
        private void ResearchRefresh(string place)
        {
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                if (_firmsFile.Products[i].Place == place)
                {
                    _firmsFile.Products[i].Edge = ResearchEdgeOf(_firmsFile.Products[i]);
                }
            }
            SyncGameEdges(place);
            _researchWrite = true;
        }

        // ---------------------------------------------------------------- the day

        // The first thing of the firms' day: the days the part did not run (it was off, or the firms were) are given back to every clock, so no project is found done for want of a
        // day passing and no review is found drifting.
        private void ResearchBegin(int day)
        {
            if (_research.LastDay > 0 && day - _research.LastDay > 1)
            {
                int away = day - _research.LastDay - 1;
                int moved = ResearchRules.Shift(_research, away);
                Logger?.Info("Tech: tech research stood still for " + away + " day(s); " + moved + " lab(s) have their clocks moved on by as many.");
            }
            _research.LastDay = day;
        }

        // The markets' first moment of a day, on the host or a lone player: the rivals' labs are set going once, each behind by its grace.
        private void ResearchRivalsBegin()
        {
            if (!_research.Started)
            {
                ResearchRules.RivalsStart(_sector);
                _research.Started = true;
                if (_firms.Count > 0)
                {
                    TellTech(NotificationType.Info, "reallife_research_note_rivals_begin", Data("days", ResearchCatalogue.RivalGraceDays.ToString(CultureInfo.InvariantCulture)), TabFirms, null);
                }
                Logger?.Info("Tech: the rivals' labs are set going on day " + Save.Day + ": " + _sector.Rivals.Count + " rival product(s), each behind by " + ResearchCatalogue.RivalGraceDays
                             + " days of its own income, so they begin to count that many days from now.");
            }
        }

        // The labs of firms the player no longer has are let go with their projects (nothing is given back).
        private void PruneResearch()
        {
            if (!_researchOn)
            {
                return;
            }
            int gone = _research.Prune(_keepLab);
            if (gone > 0)
            {
                Logger?.Info("Tech: " + gone + " lab(s) of firms the player no longer has let go, with their projects and what was in their banks.");
            }
        }

        /// <summary>
        /// A firm's lab on a day: its first lab opened (with the heritage of what its products already took), the projects that end today ended, and the day's points earned. Returns the
        /// engineers' points the research share took, which the firm's products do without. <paramref name="changed"/> is true when a project ended.
        /// </summary>
        private int ResearchFirmDay(FirmPlace firm, int engineering, int day, out bool changed)
        {
            changed = false;
            Firm file = firm.File;
            LabFirm lab = ResearchLab(file.Place);
            if (lab == null)
            {
                return 0;
            }
            _researchDone.Clear();
            if (ResearchRules.Finish(lab, day, _researchDone) > 0)
            {
                changed = true;
                ResearchTell(firm, _researchDone);
            }
            LabToday today = ResearchRules.Earn(lab, file.Kind, engineering, firm.Crew.Lab, day, TechBridges.LabPoolAt(file.Place));
            ResearchTies(firm, lab, today, day);
            ResearchNotes(firm, lab, day);
            if (Verbose && lab.Since == day)
            {
                Logger?.Info("Tech check (research, day " + day + "): " + file.Name + " opened a lab with " + lab.Bank + " research point(s) of heritage: PASS");
            }
            return today.Diverted;
        }

        /// <summary>
        /// The lab of a firm of the player's that makes products, made when it has none yet (from the firm's page as well as from the day): null for a firm with no lab, with the
        /// part off, or past the firms a file keeps.
        /// </summary>
        internal LabFirm ResearchLab(string place)
        {
            FirmPlace firm = _researchOn ? FirmOf(place) : null;
            if (firm == null || !ResearchCatalogue.Researches(firm.File.Kind) || firm.File.K == FirmKind.Games && !StudioRuns(firm.File.K))
            {
                return null;   // a game studio's lab is the studio's: with the studio part off its games are the old path's and learn nothing
            }
            LabFirm lab = _research.LabAt(place);
            if (lab == null && Save != null && _research.Labs.Count < ResearchCatalogue.FirmsMost)
            {
                lab = ResearchRules.NewLab(place, Save.Day, ResearchFeatures(place));
                _research.Labs.Add(lab);
            }
            return lab;
        }

        // The features of a firm's products on sale or being built, of the kinds that have a tree: what its earlier work is worth to a first lab.
        private int ResearchFeatures(string place)
        {
            int features = 0;
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                features += p.Place == place && p.Stage < 2 && ResearchCatalogue.Stands(ResearchCatalogue.TreeOf(p.K))
                    ? p.K == ProductKind.Game ? ResearchCatalogue.HeritageGame : Math.Max(0, p.Features) : 0;
            }
            return features;
        }

        // ---------------------------------------------------------------- what the player does: a quote, a project, a share

        /// <summary>
        /// What a project would cost and take at a firm now, and why it cannot be started yet if it cannot (the page shows the price beside the reason). <paramref name="to"/> is the
        /// level it reaches, <paramref name="pace"/> normal, fast or rush. A firm with no lab, or the part off, is a refusal; nothing is changed.
        /// </summary>
        internal ResearchQuote ResearchQuoteFor(string place, int node, int to, int pace)
        {
            FirmPlace firm = _researchOn ? FirmOf(place) : null;
            LabFirm lab = ResearchLab(place);
            if (firm == null || lab == null || Save == null)
            {
                return new ResearchQuote { Why = _researchOn ? ResearchWhy.NoLab : ResearchWhy.Off, Node = node };
            }
            if (!ResearchCatalogue.MakesTree(firm.File.Kind, ResearchCatalogue.TreeOfNode(node)))
            {
                return new ResearchQuote { Why = ResearchWhy.Unknown, Node = node };   // a firm researches the trees of the products it makes, and no others
            }
            return ResearchRules.Quote(lab, node, to, pace, Save.Day, firm.People, ResearchGame.Cash, Prices.Level, ResearchEngineReady(place));
        }

        /// <summary>
        /// The player accepts a project (the question box has been answered): quoted again at this moment by the same rule, its money paid at the firm and counted as research and
        /// development for the quarter's relief, its points taken, the project put on a bench. Returns the quote, whose reason says why nothing was done when it is not ok.
        /// </summary>
        internal ResearchQuote ResearchAccept(string place, int node, int to, int pace)
        {
            ResearchQuote q = ResearchQuoteFor(place, node, to, pace);
            FirmPlace firm = q.Ok ? FirmOf(place) : null;
            LabFirm lab = q.Ok ? _research.LabAt(place) : null;
            if (firm == null || lab == null)
            {
                return q;
            }
            long pay = q.Pay(Prices.Level);
            if (!ResearchGame.Pay(pay, firm.Reg, firm.File.Name))
            {
                q.Why = ResearchWhy.NoCash;
                q.Short = Math.Max(1L, pay - ResearchGame.Cash);
                return q;
            }
            ResearchRules.Start(lab, q, Save.Day);
            firm.File.RnD += pay;   // the lab is research and development in the tax's own words
            string what, when = (Save.Day + q.Days).ToString(CultureInfo.InvariantCulture);
            if (ResearchCatalogue.IsGeneration(node))
            {
                what = TechText.T(ResearchCatalogue.TreeKeys[ResearchCatalogue.TreeOfNode(node) - 1]);
                TellTech(NotificationType.Info, "reallife_research_note_started_generation",
                    Data("firm", firm.File.Name, "tree", what, "generation", q.To.ToString(CultureInfo.InvariantCulture), "day", when), TabFirms, TechApp.LabRow + place);
            }
            else
            {
                what = TechText.T(ResearchCatalogue.ById(node).NameKey);
                TellTech(NotificationType.Info, "reallife_research_note_started",
                    Data("firm", firm.File.Name, "node", what, "level", q.To.ToString(CultureInfo.InvariantCulture), "day", when), TabFirms, TechApp.LabRow + place);
            }
            if (Verbose)
            {
                Logger?.Info("Tech check (research, day " + Save.Day + "): " + firm.File.Name + " began " + what + " to level " + q.To + " for " + q.Rp + " research point(s), " + pay + " cents and "
                             + q.Days + " day(s); " + lab.Bank + " point(s) left in the bank: PASS");
            }
            ChangedTech();
            return q;
        }

        /// <summary>The research share a firm sets (0 to ShareMost steps of a tenth of its engineers' points), read on the day. False for a firm with no lab.</summary>
        internal bool SetResearchShare(string place, int share)
        {
            LabFirm lab = ResearchLab(place);
            if (lab == null)
            {
                return false;
            }
            int set = Math.Max(0, Math.Min(ResearchCatalogue.ShareMost, share));
            if (lab.Share != set)
            {
                lab.Share = set;
                ChangedTech();
            }
            return true;
        }

        // ---------------------------------------------------------------- what is told

        private const int ResearchTellMost = 2;   // projects told one by one on a day; the rest of that day's come as one line

        // The projects that ended at a firm today: one notice each, naming the figures they moved, up to two a day over all firms, then one line for the rest.
        private void ResearchTell(FirmPlace firm, List<ResearchDone> done)
        {
            for (int i = 0; i < done.Count; i++)
            {
                ResearchDone d = done[i];
                string name = firm.File.Name, place = firm.File.Place;
                if (_researchDoneDay != Save.Day)
                {
                    _researchDoneDay = Save.Day;
                    _researchDoneTold = 0;
                }
                if (_researchDoneTold++ >= ResearchTellMost)
                {
                    if (_researchDoneTold == ResearchTellMost + 1)
                    {
                        TellTech(NotificationType.Info, "reallife_research_note_done_more", Data("firm", name), TabFirms, null);   // one line for the rest of the day's, the Tech app has them all
                    }
                    ResearchTreeNews(firm, d);   // the paper's line is not a notice: it is still told
                    continue;
                }
                if (ResearchCatalogue.IsGeneration(d.Id))
                {
                    string tree = TechText.T(ResearchCatalogue.TreeKeys[ResearchCatalogue.TreeOfNode(d.Id) - 1]);
                    TellTech(NotificationType.Success, "reallife_research_note_generation",
                        Data("firm", name, "tree", tree, "generation", d.To.ToString(CultureInfo.InvariantCulture), "effects", EffectsWords(ResearchViews.Generation(ResearchWords))),
                        TabFirms, TechApp.LabRow + place);
                    continue;
                }
                ResearchNode node = ResearchCatalogue.ById(d.Id);
                if (node == null)
                {
                    continue;
                }
                ResearchTreeNews(firm, d);
                TellTech(NotificationType.Success, "reallife_research_note_done",
                    Data("firm", name, "node", TechText.T(node.NameKey), "level", d.To.ToString(CultureInfo.InvariantCulture),
                         "effects", EffectsWords(ResearchViews.Effects(node, d.From, d.To, ResearchWords))),
                    TabFirms, TechApp.LabRow + place);
                if (Verbose)
                {
                    Logger?.Info("Tech check (research, day " + Save.Day + "): " + name + "'s lab finished " + TechText.T(node.NameKey) + ", now level " + d.To + ": PASS");
                }
            }
        }

        // The figures a project moved as one line of a notice: the first three, then how many more.
        internal static string EffectsWords(List<ViewLine> lines)
        {
            const int most = 3;
            var b = new StringBuilder(96);
            for (int i = 0; i < lines.Count && i < most; i++)
            {
                b.Append(i > 0 ? ", " : string.Empty).Append(TechText.Say(lines[i]));
            }
            if (lines.Count > most)
            {
                b.Append(' ').Append(TechText.Fill("reallife_research_effects_more", "count", (lines.Count - most).ToString(CultureInfo.InvariantCulture)));
            }
            return b.ToString();
        }

        // A rival finished a step of its plan (host or a lone player, on the day): told to the player if they sell in its market (one notice a day), and a tier 2 step is a line in the paper.
        private void ResearchRivalStep(RivalProduct r, int step, string market)
        {
            RivalPlan plan = ResearchRules.PlanOf(ResearchRules.StyleOf(r), ResearchRules.TreeOfMarket(r.Market));
            ResearchNode node = step >= 0 && step < plan.Count ? ResearchCatalogue.ById(plan.Node[step]) : null;
            if (node == null)
            {
                return;
            }
            string what = TechText.T(node.NameKey);
            if (_sector.Markets[r.Market].Mine > 0 && _researchToldDay != Save.Day)
            {
                _researchToldDay = Save.Day;
                TellTech(NotificationType.Info, "reallife_research_note_rival", Data("rival", r.Called, "node", what, "market", market), TabProducts, null);
            }
            if (node.Tier == 2)
            {
                Story("reallife_research_news_rival", "name", r.Called, "node", what);
            }
            if (Verbose)
            {
                Logger?.Info("Tech check (research, rivals, day " + Save.Day + "): " + r.Called + " finished " + what + " level " + plan.Level[step]
                             + " (step " + (step + 1) + " of " + plan.Count + "): PASS");
            }
        }
    }
}
