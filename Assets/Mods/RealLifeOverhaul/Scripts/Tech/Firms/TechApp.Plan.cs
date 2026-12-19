using System.Globalization;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The Tech app's plan section: a product's points per 100 by craft against what the team makes, in the classic pages (the new product's and a product's own).</summary>
    public sealed partial class TechApp
    {
        // The plan of a firm for a kind of product: the pace wanted as a slider (and a number typed), then the lines the rules give (PlanViews).
        private void WritePlan(InfoBox box, FirmPlace firm, ProductKind kind, Product p)
        {
            ViewSection sec = firm != null ? _director.PlanSection(firm, kind, TechDirector.PointsLeft(p), _studioWords, true) : null;
            if (sec == null)
            {
                return;
            }
            string place = firm.File.Place;
            box.Section(sec.TitleKey);
            ViewChoice c = sec.Choices.Count > 0 ? sec.Choices[0] : null;
            if (c != null)
            {
                int last = c.Options.Count - 1;
                System.Func<int, string> words = i => c.Options[UnityEngine.Mathf.Clamp(i, 0, last)];
                if (!box.Slider(c.LabelKey, last, c.Picked, words, i => Do(() => _director.SetWant(place, PlanRules.Steps[UnityEngine.Mathf.Clamp(i, 0, last)]))))
                {
                    box.Selector(last + 1, c.Picked, i => TechText.T(c.LabelKey) + ": " + words(i), i => Do(() => _director.SetWant(place, PlanRules.Steps[UnityEngine.Mathf.Clamp(i, 0, last)])));
                }
                if (GameUi.TextBox.CanType)
                {
                    InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_plan_button_type", () => GameUi.TextBox.Ask("reallife_plan_type_placeholder", "common_confirm",
                        text => UiClone.Safe(() => Do(() => _director.SetWant(place, PlanRules.Typed(text)))), null, firm.File.Want > 0 ? firm.File.Want.ToString(CultureInfo.InvariantCulture) : string.Empty,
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
