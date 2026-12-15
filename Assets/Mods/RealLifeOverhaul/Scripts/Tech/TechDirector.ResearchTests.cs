using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The labs' entries in Options, Tests, each on the player's own firms and for real: points put in a bank, the projects of a lab ended at once, a review held with a manager's sound
    /// choices, and the rival labs as they stand. Each says in a notice why it cannot run. Run on a click, never per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        // The part running with a firm that has a lab, or null with a notice why.
        private FirmPlace ResearchTestFirm()
        {
            if (!_researchOn || Save == null || _firmsFile == null)
            {
                Notifications.Show(NotificationType.Warning, Settings.TechResearch ? "reallife_research_test_not_ready" : "reallife_research_test_off", null, 8f);
                return null;
            }
            for (int i = 0; i < _firms.Count; i++)
            {
                if (ResearchHas(_firms[i]) && ResearchLab(_firms[i].File.Place) != null)
                {
                    return _firms[i];
                }
            }
            Notifications.Show(NotificationType.Warning, "reallife_research_test_no_firm", null, 8f);
            return null;
        }

        /// <summary>Puts a thousand research points in the bank of the player's first firm that has a lab.</summary>
        public void TestResearchPoints()
        {
            try
            {
                FirmPlace firm = ResearchTestFirm();
                if (firm == null)
                {
                    return;
                }
                LabFirm lab = _research.LabAt(firm.File.Place);
                lab.Bank += 1000;
                Logger?.Info("Tech check (research test): " + firm.File.Name + " was given 1,000 research points, " + lab.Bank + " in the bank: PASS");
                Notifications.Show(NotificationType.Success, "reallife_research_test_points_done", Data("firm", firm.File.Name, "bank", TechText.Whole(lab.Bank)), 10f);
                ChangedTech();
            }
            catch (Exception e)
            {
                Fault("the research test", e);
            }
        }

        /// <summary>Ends every project of the first lab that has one today, as on their day: the levels are the firm's, the products carry them, the notices are told.</summary>
        public void TestResearchFinish()
        {
            try
            {
                FirmPlace firm = ResearchTestFirm();
                if (firm == null)
                {
                    return;
                }
                LabFirm lab = null;
                for (int i = 0; i < _firms.Count && lab == null; i++)
                {
                    LabFirm l = ResearchHas(_firms[i]) ? _research.LabAt(_firms[i].File.Place) : null;
                    if (l != null && l.Projects.Count > 0)
                    {
                        lab = l;
                        firm = _firms[i];
                    }
                }
                if (lab == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_research_test_no_project", null, 8f);
                    return;
                }
                for (int i = 0; i < lab.Projects.Count; i++)
                {
                    lab.Projects[i].Done = Save.Day;
                }
                _researchDone.Clear();
                int ended = ResearchRules.Finish(lab, Save.Day, _researchDone);
                ResearchTell(firm, _researchDone);
                ResearchRefresh(firm.File.Place);
                ChangedTech();
                Logger?.Info("Tech check (research test): " + ended + " project(s) of " + firm.File.Name + " ended today: PASS");
                Notifications.Show(NotificationType.Success, "reallife_research_test_finish_done", Data("firm", firm.File.Name, "count", ended.ToString(CultureInfo.InvariantCulture)), 10f);
            }
            catch (Exception e)
            {
                Fault("the research test", e);
            }
        }

        /// <summary>Holds the review at the first firm that has a lab, with a manager's sound choices.</summary>
        public void TestResearchReview()
        {
            try
            {
                FirmPlace firm = ResearchTestFirm();
                if (firm == null)
                {
                    return;
                }
                string place = firm.File.Place;
                var choices = new[] { ResearchPick(place, 0), ResearchPick(place, 1), ResearchPick(place, 2) };
                bool done = ResearchReview(place, firm.File.Name, 1000, choices, out string key, out string[] pairs);
                Notifications.Show(done ? NotificationType.Success : NotificationType.Warning, key, Data(pairs), 10f);
            }
            catch (Exception e)
            {
                Fault("the research test", e);
            }
        }

        /// <summary>Says what each rival product's lab holds: one line each in the log and the best in a notice.</summary>
        public void TestResearchRivals()
        {
            try
            {
                if (!_researchOn || _sector == null || Save == null)
                {
                    Notifications.Show(NotificationType.Warning, Settings.TechResearch ? "reallife_research_test_not_ready" : "reallife_research_test_off", null, 8f);
                    return;
                }
                RivalProduct best = null;
                int bestHeld = -1;
                for (int i = 0; i < _sector.Rivals.Count; i++)
                {
                    RivalProduct r = _sector.Rivals[i];
                    ResearchRival row = ResearchViews.Rival(r, ResearchWords);
                    Logger?.Info("Tech check (research, rivals): " + r.Called + " in " + row.Market + ": lab " + ResearchViews.Points(r.Lab) + " points, " + TechText.Say(row.Level) + ", "
                                 + TechText.Say(row.Working) + ": PASS");
                    if (row.Held > bestHeld)
                    {
                        bestHeld = row.Held;
                        best = r;
                    }
                }
                if (best == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_research_test_no_rivals", null, 8f);
                    return;
                }
                ResearchRival top = ResearchViews.Rival(best, ResearchWords);
                Notifications.Show(NotificationType.Success, "reallife_research_test_rivals_done", Data("rivals", _sector.Rivals.Count.ToString(CultureInfo.InvariantCulture), "maker", top.Maker,
                    "level", TechText.Say(top.Level), "working", TechText.Say(top.Working)), 10f);
            }
            catch (Exception e)
            {
                Fault("the research test", e);
            }
        }
    }
}
