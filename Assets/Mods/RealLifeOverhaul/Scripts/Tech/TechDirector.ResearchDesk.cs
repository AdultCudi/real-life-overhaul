using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The fortnightly research review at the owner's desk (Wiring/Wiring.ResearchLinks): why it cannot be held at a firm now, the sound choices a manager makes, what the session is about,
    /// and the choices applied to the firm's lab. Three questions: which branch the lab pushes, how hard, and what it does with its work. Run on a click at the desk, a manager's hour or a
    /// button of the options' tests, never per frame. The third question, what the lab does with its work, is ResearchPublish's (TechDirector.ResearchGames). The rules are
    /// ResearchRules.Review's: a review lifts the lab's points for a fortnight, cuts the days of the branch pushed, and a hard push leaves technical debt on the firm.
    /// </summary>
    public sealed partial class TechDirector
    {
        private const string ResearchDeskMod = "reallife", ResearchDeskKeys = ResearchDeskMod + "_research_desk_";   // the keys' start, written so the source holds no key prefix as a literal

        /// <summary>Why the review cannot be held at a firm now (a key), or null when it can.</summary>
        internal string ResearchBlocked(string place)
        {
            if (!_researchOn)
            {
                return ResearchDeskKeys + "why_off";
            }
            return ResearchHas(place) && ResearchLab(place) != null ? null : ResearchDeskKeys + "why_none";
        }

        /// <summary>
        /// The sound choice at a step for a manager to make (ResearchRules.SoundBranch and SoundHard): the branch of the oldest project under way, else the one with the most to learn, and a
        /// steady push, careful when the firm's debt is high, never a crash.
        /// </summary>
        internal int ResearchPick(string place, int step)
        {
            FirmPlace firm = FirmOf(place);
            LabFirm lab = _researchOn ? _research.LabAt(place) : null;
            if (firm == null || lab == null)
            {
                return 0;
            }
            return step == 2 ? ResearchRules.SoundWorkAnswer : step != 0 ? ResearchRules.SoundHard(firm.File.Debt) : ResearchRules.SoundBranch(lab, ResearchFactsOf(firm).Trees);
        }

        /// <summary>What the review is about at a firm, for the desk's page: the project under way, else what the bank holds. Empty for no lab.</summary>
        internal string ResearchSubject(string place)
        {
            LabFirm lab = _researchOn ? _research.LabAt(place) : null;
            if (lab == null)
            {
                return string.Empty;
            }
            if (lab.Projects.Count > 0)
            {
                ResearchProject p = lab.Projects[0];
                ResearchNode n = ResearchCatalogue.ById(p.Id);
                string what = n != null ? TechText.T(n.NameKey) : TechText.Fill("reallife_research_generation_name", "tree",
                    TechText.T(ResearchCatalogue.TreeKeys[Math.Max(1, ResearchCatalogue.TreeOfNode(p.Id)) - 1]), "generation", p.To.ToString(CultureInfo.InvariantCulture));
                return TechText.Fill("reallife_research_desk_subject_running", "node", what, "day", TechText.Day(p.Done), "points", TechText.Whole(lab.Bank));
            }
            return TechText.Fill("reallife_research_desk_subject_bank", "points", TechText.Whole(lab.Bank));
        }

        /// <summary>
        /// The review held: the lab pushes <paramref name="branch"/> as hard as <paramref name="hard"/> says, for the fortnight (a manager's review lasts the share of it their skill gives:
        /// <paramref name="strength"/>, thousandths). Returns false, with the reason, when it could not be held. The notice says what moved.
        /// </summary>
        internal bool ResearchReview(string place, string business, int strength, int[] choices, out string key, out string[] pairs)
        {
            pairs = new[] { "firm", business ?? string.Empty };
            FirmPlace firm = FirmOf(place);
            LabFirm lab = firm != null && ResearchHas(firm) ? ResearchLab(place) : null;
            if (lab == null || Save == null)
            {
                key = _researchOn ? ResearchDeskKeys + "why_none" : ResearchDeskKeys + "why_off";
                return false;
            }
            int branch = choices != null && choices.Length > 0 ? Math.Max(0, Math.Min((int)ResearchBranch.Count - 1, choices[0])) : 0;
            int hard = choices != null && choices.Length > 1 ? Math.Max(0, Math.Min(ResearchCatalogue.Hards - 1, choices[1])) : 0;
            int day = Save.Day;
            int moved = ResearchRules.Review(lab, firm.File, branch, hard, day, strength);
            int window = ResearchCatalogue.ReviewDays * Math.Max(0, Math.Min(1000, strength)) / 1000;
            string push = hard == ResearchCatalogue.HardSteady ? TechText.T("reallife_research_desk_done_steady")
                : TechText.Fill(hard == ResearchCatalogue.HardCrash ? "reallife_research_desk_done_crash" : "reallife_research_desk_done_careful", "pct",
                    TechText.Mille(Math.Abs(ResearchCatalogue.HardPoints[hard] - 1000)), "debt", TechText.Mille(Math.Abs(moved)));
            key = ResearchDeskKeys + "done";
            pairs = new[]
            {
                "firm", firm.File.Name, "branch", TechText.T(ResearchViews.BranchKey(branch)), "lift", TechText.Mille(ResearchCatalogue.ReviewLift),
                "days", window.ToString(CultureInfo.InvariantCulture), "push", push
            };
            if (Verbose)
            {
                Logger?.Info("Tech check (research desk, day " + day + "): " + firm.File.Name + " reviewed, pushing " + TechText.T(ResearchViews.BranchKey(branch))
                             + " " + TechText.T(ResearchViews.HardKey(hard)) + " for " + window + " day(s), the firm's debt moved by " + moved + " thousandths: PASS");
            }
            if (choices != null && choices.Length > 2)
            {
                ResearchPublished work = ResearchPublish(place, choices[2]);   // the third question: its own notice, since the review's says enough already
                if (work.Key != null)
                {
                    Notifications.Show(work.Done ? NotificationType.Success : NotificationType.Warning, work.Key, Data(work.Pairs), 10f);
                }
            }
            ChangedTech();
            return true;
        }
    }
}
