using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the lab's pages read from the director and press on it, for both interfaces: the page's data (<see cref="ResearchViews"/>, game-free), the question the Accept button asks and
    /// what is done when it is answered, the way to the owner's desk, and the notices a lab tells when the player has not looked (a first technology within reach, a review due, a lab
    /// adrift). The firm's page of either interface only draws what it is given here. COST: a page or a question written when the player opens or presses it; the notices are one pass
    /// over the labs inside the firms' day, a few comparisons each.
    /// </summary>
    public sealed partial class TechDirector
    {
        private int _researchNagDay = -1;      // the day a review due or a drift was last told: one a day, so forty labs opened together do not tell forty at once
        private int _researchAffordDay = -1;   // the day a first technology within reach was last told: one a day, so a save of many firms is not buried in them

        // ---------------------------------------------------------------- what a page reads

        /// <summary>
        /// True when a firm of the player's has a lab page: the part runs and the firm makes products of a kind a tree is made for. A game studio's lab is the studio's, so with the
        /// studio part off it has none (as <see cref="ResearchLab"/> says) and neither interface shows the section.
        /// </summary>
        internal bool ResearchHas(FirmPlace firm) => _researchOn && firm != null && ResearchCatalogue.Researches(firm.File.Kind) && !(firm.File.K == FirmKind.Games && !StudioRuns(firm.File.K));

        /// <summary>True when the firm at a place has a lab page.</summary>
        internal bool ResearchHas(string place) => ResearchHas(FirmOf(place));

        // The firm as the page reads it: its engineers' points after the contracts, its scientists' part, its benches' people and the wallet.
        private LabFacts ResearchFactsOf(FirmPlace firm)
        {
            Firm file = firm.File;
            int trees = 0;
            for (int k = 0; k < (int)ProductKind.Count; k++)
            {
                if ((FirmsCatalogue.MakesProducts[file.Kind] & (1 << k)) != 0)
                {
                    int tree = ResearchCatalogue.TreeOf((ProductKind)k);
                    trees |= ResearchCatalogue.Stands(tree) ? 1 << tree : 0;
                }
            }
            return new LabFacts
            {
                Firm = file.Name, Kind = file.Kind, People = firm.People, Day = Save != null ? Save.Day : 0, PriceLevel = Prices.Level,
                Engineering = Math.Max(0, firm.Crew.Engineering - firm.Contracted), CrewMilli = firm.Crew.Lab, Pooled = TechBridges.LabPoolAt(file.Place), Cash = ResearchGame.Cash,
                Trees = trees, Debt = file.Debt, NoEngine = !ResearchEngineReady(file.Place), FirstDay = _research != null ? _research.FirstDay : 0
            };
        }

        /// <summary>
        /// A firm's lab page as data: <paramref name="tree"/> the tree shown (the firm's first when it is not one of its), <paramref name="pick"/> the technology or generation picked (0 for
        /// none), <paramref name="to"/> the level and <paramref name="pace"/> the pace chosen. Null for a firm with no lab or the part off. The lab is opened when the page asks.
        /// </summary>
        internal ResearchLabView ResearchViewFor(string place, int tree, int pick, int to, int pace, IStudioFormat fmt)
        {
            FirmPlace firm = FirmOf(place);
            LabFirm lab = ResearchHas(firm) ? ResearchLab(place) : null;
            return lab == null ? null : ResearchViews.Lab(lab, ResearchFactsOf(firm), tree, pick, to, pace, fmt);
        }

        /// <summary>The rivals' labs in the markets a firm sells in, as rows; empty when it sells in none yet.</summary>
        internal List<ResearchRival> ResearchRivalsFor(string place, IStudioFormat fmt)
        {
            int markets = 0;
            for (int i = 0; _firmsFile != null && _sector != null && i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                int m = p.Place == place && p.Stage < 2 ? SectorRules.MarketOf(p) : -1;
                markets |= m >= 0 ? 1 << m : 0;
            }
            return _researchOn && _sector != null ? ResearchViews.Rivals(_sector, markets, fmt) : new List<ResearchRival>();
        }

        /// <summary>A game studio's rival studios, as a line: what their labs add to their releases today. Null for a firm that makes no game or with research off.</summary>
        internal ViewLine ResearchStudiosFor(string place)
        {
            FirmPlace firm = _researchOn ? FirmOf(place) : null;
            return firm != null && ResearchHas(firm) && ResearchCatalogue.MakesTree(firm.File.Kind, (int)ResearchTree.Game) && Save != null
                ? ResearchViews.Studios(Save.Day, _research.FirstDay) : null;
        }

        /// <summary>What the research of the firm's products says for its page: the product's figures, one line, null when research changes nothing for it.</summary>
        internal ViewLine ResearchOnProduct(Product p, IStudioFormat fmt) => _researchOn ? ResearchViews.Product(p.Edge, fmt) : null;

        // ---------------------------------------------------------------- what the player does

        /// <summary>
        /// The question the Accept button asks (the game's own question box, which the interface shows): what is bought, the price and days, and what it gives. False when there is nothing to
        /// ask because the project cannot be started (the page says why under its button).
        /// </summary>
        internal bool ResearchConfirm(string place, int node, int to, int pace, IStudioFormat fmt, out string title, out string body)
        {
            title = body = null;
            ResearchQuote q = ResearchQuoteFor(place, node, to, pace);
            if (!q.Ok)
            {
                return false;
            }
            string what, effects;
            if (ResearchCatalogue.IsGeneration(node))
            {
                what = TechText.Fill("reallife_research_generation_name", "tree", TechText.T(ResearchCatalogue.TreeKeys[ResearchCatalogue.TreeOfNode(node) - 1]), "generation",
                    q.To.ToString(CultureInfo.InvariantCulture));
                effects = EffectsWords(ResearchViews.Generation(fmt));
            }
            else
            {
                ResearchNode n = ResearchCatalogue.ById(node);
                what = TechText.Fill("reallife_research_node_level", "node", n != null ? TechText.T(n.NameKey) : "-", "level", q.To.ToString(CultureInfo.InvariantCulture));
                effects = EffectsWords(ResearchViews.Effects(n, q.From, q.To, fmt));
            }
            title = TechText.Fill("reallife_research_confirm_title", "node", what);
            body = TechText.Fill("reallife_research_confirm_body", "node", what, "money", fmt.Money(q.Cents),
                "points", TechText.Whole(q.Rp), "days", TechText.Whole(q.Days), "effects", effects);
            return true;
        }

        /// <summary>The player has said yes to the question: the project is started by the same rule that quoted it, and a refusal at this moment (the wallet moved) is said in a notice.</summary>
        internal bool ResearchAcceptFrom(string place, int node, int to, int pace)
        {
            ResearchQuote q = ResearchAccept(place, node, to, pace);
            if (!q.Ok)
            {
                ViewLine why = ResearchViews.Refusal(q, Prices.Level, ResearchWords);
                Notifications.Show(NotificationType.Warning, why.Key, Data(why.Pairs ?? Array.Empty<string>()), 8f, null, null, true, false);
            }
            return q.Ok;
        }

        /// <summary>The way to the firm's desk, where the review is held: the game's marker set, and what to click said.</summary>
        internal void ResearchToDesk(string place)
        {
            FirmPlace firm = FirmOf(place);
            if (firm == null)
            {
                return;
            }
            bool marked = ResearchGame.Route(place);
            Notifications.Show(NotificationType.Info, marked ? "reallife_research_note_desk" : "reallife_research_note_desk_here", Data("firm", firm.File.Name), 10f);
        }

        // ---------------------------------------------------------------- what is told when the player has not looked

        // A lab on a day, after it has earned: the notices that nothing the player did caused (ResearchRules.Remind says which, once). The first, that the heritage can pay for a first
        // technology, is told one firm a day, so a save of many firms is not buried in them.
        private void ResearchNotes(FirmPlace firm, LabFirm lab, int day)
        {
            string place = firm.File.Place, name = firm.File.Name;
            int note = ResearchRules.Remind(lab, day, ResearchFirst(firm.File.Kind), _researchAffordDay != day, _researchNagDay != day);
            if (note == ResearchRules.NoteAfford)
            {
                _researchAffordDay = day;
                TellTech(NotificationType.Info, "reallife_research_note_afford", Data("firm", name, "points", TechText.Whole(lab.Bank)), TabFirms, TechApp.LabRow + place);
            }
            else if (note == ResearchRules.NoteAdrift)
            {
                _researchNagDay = day;
                int last = lab.Reviewed > 0 ? lab.Reviewed : lab.Since;
                TellTech(NotificationType.Warning, "reallife_research_note_adrift", Data("firm", name, "days", (day - last).ToString(CultureInfo.InvariantCulture),
                    "pct", TechText.Mille(ResearchCatalogue.Adrift)), TabFirms, TechApp.LabRow + place);
            }
            else if (note == ResearchRules.NoteDue)
            {
                _researchNagDay = day;
                TellTech(NotificationType.Info, "reallife_research_note_due", Data("firm", name, "pct", TechText.Mille(ResearchCatalogue.ReviewLift)), TabFirms, TechApp.LabRow + place);
            }
        }

        // The points the cheapest first technology of a firm's trees costs at its first level: what the bank must hold before the page says there is something to buy.
        private static long ResearchFirst(int firmKind)
        {
            long least = long.MaxValue;
            for (int k = 0; k < (int)ProductKind.Count; k++)
            {
                int tree = (FirmsCatalogue.MakesProducts[firmKind] & (1 << k)) != 0 ? ResearchCatalogue.TreeOf((ProductKind)k) : 0;
                for (int i = 0; ResearchCatalogue.Stands(tree) && i < ResearchCatalogue.TreeCount[tree - 1]; i++)
                {
                    ResearchNode n = ResearchCatalogue.Nodes[ResearchCatalogue.TreeFirst[tree - 1] + i];
                    least = n.NeedCount == 0 ? Math.Min(least, ResearchCatalogue.LevelRp(n, 1)) : least;
                }
            }
            return least == long.MaxValue ? long.MaxValue : least;
        }
    }
}
