using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The height variance on the game's own interface: on a project's plans and permission pages, what the plans are over the floors the code or the block's height zone allows, the council's
    /// sitting or its answer, and the button that asks it (<see cref="ConstructionDirector.AskVariance"/>), as the RLO interface's page has them. Written on a page's opening or a press.
    /// </summary>
    public sealed partial class ConstructionApp
    {
        private void VarianceRows(InfoBox box, ProjectFile p)
        {
            int over = ConstructionDirector.VarianceOver(p);
            if (!ConstructionDirector.VarianceKind(p) || (over <= 0 && p.Variance == VarianceState.None))
            {
                return;
            }
            box.Section("reallife_ui_cons_sec_variance");
            string limit = ConstructionDirector.HeightLimitOf(p).ToString(), asked = p.VarianceFloors.ToString();
            if (p.Variance == VarianceState.Pending)
            {
                box.Row("reallife_ui_cons_row_variance", ConstructionText.T("reallife_ui_cons_variance_pending", "floors", asked, "day", ConstructionText.Day(p.VarianceDay)), CellTone.Yellow);
                box.Note(ConstructionText.T("reallife_ui_cons_variance_note"));
                return;
            }
            bool covered = ConstructionDirector.VarianceCovers(p);
            if (covered)
            {
                box.Row("reallife_ui_cons_row_variance", ConstructionText.T("reallife_ui_cons_variance_granted", "floors", asked, "limit", limit), CellTone.Green);
            }
            else if (p.Variance == VarianceState.Refused)
            {
                box.Row("reallife_ui_cons_row_variance", ConstructionText.T("reallife_ui_cons_variance_refused", "floors", asked), CellTone.Red);
            }
            if ((covered || p.Variance == VarianceState.Refused) && p.VarianceAyes >= 0)
            {
                box.Note(ConstructionText.T("reallife_ui_cons_variance_vote", "ayes", p.VarianceAyes.ToString(), "noes", p.VarianceNoes.ToString()));
            }
            if (covered || over <= 0)
            {
                return;
            }
            box.Line(ConstructionText.T("reallife_ui_cons_variance_over", "floors", p.Storeys.ToString(), "limit", limit, "over", over.ToString()), CellTone.Yellow);
            string block = _director.VarianceBlock(p);
            if (block == null)
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_ui_cons_button_variance", () =>
                    Confirm("reallife_ui_cons_confirm_variance", "reallife_ui_cons_confirm_variance_body", _director.ProjectName(p),
                        ConstructionDirector.VarianceFee, () => _director.AskVariance(p), false));
            }
            else if (block != "reallife_ui_cons_answer_variance_none")
            {
                box.Note(ConstructionText.T(block));
            }
        }
    }
}
