using System.Globalization;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The Tech app's plan section in the classic pages: a product's points per 100 by craft against what the team makes, on the new product's page, a product's own and a studio's
    /// concept and game pages (which hand their plan's section here, so the pace is set the same way everywhere). A support company's page hands its own here too (Tech/Support).
    /// </summary>
    public sealed partial class TechApp
    {
        // The plan of a firm for a kind of product built by the firms' rule; nothing where the firm has none to give.
        private void WritePlan(InfoBox box, FirmPlace firm, ProductKind kind, Product p, int scope)
        {
            ViewSection sec = firm != null ? _director.PlanSection(firm, kind, p, scope, _studioWords, true) : null;
            if (sec != null)
            {
                DrawPlan(box, sec, firm.File.Place);
            }
        }

        // A plan's section (PlanViews): the pace wanted as a slider over "your team now" and the steps, a number typed in the game's box where the steps are too coarse, then the
        // lines the rules give. Where the game's slider is not to be had the steps stand in a selector.
        private void DrawPlan(InfoBox box, ViewSection sec, string place)
        {
            box.Section(sec.TitleKey);
            ViewChoice c = sec.Choices.Count > 0 ? sec.Choices[0] : null;
            if (c != null && c.Options.Count > 1)
            {
                int last = c.Options.Count - 1, at = Mathf.Clamp(c.Picked, 0, last);
                System.Func<int, string> words = i => c.Options[Mathf.Clamp(i, 0, last)];
                System.Action<int> pick = i => Do(() => _director.SetWant(place, PlanRules.WantAt(Mathf.Clamp(i, 0, last))));
                if (!box.Slider(c.LabelKey, last, at, words, pick) && box.HasSelector)
                {
                    box.Selector(last + 1, at, i => TechText.T(c.LabelKey) + ": " + words(i), pick);
                }
                if (GameUi.TextBox.CanType)
                {
                    int want = _director.WantAt(place);
                    string hint = c.TypeKey ?? "reallife_plan_type_placeholder";
                    InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_plan_button_type", () => GameUi.TextBox.Ask(hint, "common_confirm",
                        text => UiClone.Safe(() => Do(() => _director.SetWant(place, PlanRules.Typed(text)))), null, want > 0 ? want.ToString(CultureInfo.InvariantCulture) : string.Empty,
                        true, PlanRules.TypedLength));
                }
            }
            for (int i = 0; i < sec.Lines.Count; i++)
            {
                box.Line(Words(sec.Lines[i]), Tone(sec.Lines[i].Tone));
            }
        }
    }
}
