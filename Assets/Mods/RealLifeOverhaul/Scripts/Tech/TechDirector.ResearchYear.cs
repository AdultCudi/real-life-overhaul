using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The labs' test of a year (Options, Tests): the first lab of the player's, on a copy that is never saved, is run for 365 days at the pace it has now (its share and its people as they
    /// stand, a review's lift as it stands, the cheapest technology it can start taken whenever a bench and the points allow, money not counted against it) and the rival labs for the same
    /// days by their own rule, and what comes out is told: the points, the technologies, the money, what the products would carry, and how far the rivals get. It is how a player (and
    /// the balance table of the docs) sees what a year of research is worth before spending any. COST: one pass of 365 days over at most 60 technologies, on a click and never per frame;
    /// nothing of the player's or the city's is changed.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>A year of the first lab and of every rival's lab, worked on copies and told; nothing is saved or spent.</summary>
        public void TestResearchYear()
        {
            try
            {
                FirmPlace firm = ResearchTestFirm();
                if (firm == null)
                {
                    return;
                }
                string place = firm.File.Place;
                LabFirm real = _research.LabAt(place);
                var one = new ResearchFile();
                one.Labs.Add(real);
                LabFirm lab = ResearchStore.Read(ResearchStore.Write(one), out _).LabAt(place);   // the copy: the real lab is never touched
                if (lab == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_research_test_no_firm", null, 8f);
                    return;
                }
                LabFacts f = ResearchFactsOf(firm);
                ResearchYear year = ResearchRules.Year(lab, f.Kind, f.Engineering, f.CrewMilli, f.Pooled, f.People, f.Day, Prices.Level > 0 ? Prices.Level : 1000, ResearchEngineReady(place));
                int start = f.Day, bought = year.Projects;
                long spent = year.Spent, cents = year.Cents;
                int rivals = 0, held = 0, best0 = 0, bestFrom = 0, bestTo = 0;
                for (int i = 0; _sector != null && i < _sector.Rivals.Count; i++)
                {
                    RivalProduct r = _sector.Rivals[i];
                    long after = Math.Min(ResearchRules.RivalLabMost, r.Lab + (long)SectorRules.RivalPoints(_sector, r) * ResearchCatalogue.RivalLabShare * ResearchRules.YearDays);
                    int before = ResearchRules.Held(r);
                    // a stand-in: the rivals' labs are the city's and this is only a look
                    var probe = new RivalProduct { Id = r.Id, Company = r.Company, Startup = r.Startup, Market = r.Market, Lab = after };
                    int then = ResearchRules.Held(probe);
                    rivals++;
                    held += then - before;
                    if (then - before > best0)
                    {
                        best0 = then - before;
                        bestFrom = before;
                        bestTo = then;
                    }
                }
                string words = string.Empty;
                for (int t = 1; t <= ResearchCatalogue.Trees; t++)
                {
                    ViewLine line = (f.Trees & (1 << t)) != 0 ? ResearchViews.Product(ResearchRules.EffectOf(lab, t), ResearchWords, 12) : null;
                    words += line != null ? TechText.T(ResearchCatalogue.TreeKeys[t - 1]) + ": " + TechText.Say(line) + " " : string.Empty;
                }
                Logger?.Info("Tech check (research year, day " + start + "): " + firm.File.Name + "'s lab over " + ResearchRules.YearDays + " days: " + bought + " project(s), "
                             + spent + " points of the bank, " + cents + " cents at today's prices, "
                             + (words.Length > 0 ? words : "nothing yet") + "; " + rivals + " rival lab(s) take " + held + " step(s) between them: PASS");
                Notifications.Show(NotificationType.Success, "reallife_research_test_year_done", Data("firm", firm.File.Name, "count", bought.ToString(CultureInfo.InvariantCulture),
                    "points", TechText.Whole(spent), "money", TechText.Cents(cents), "from", bestFrom.ToString(CultureInfo.InvariantCulture),
                    "to", bestTo.ToString(CultureInfo.InvariantCulture)), 14f);
            }
            catch (Exception e)
            {
                Fault("the research test", e);
            }
        }
    }
}
