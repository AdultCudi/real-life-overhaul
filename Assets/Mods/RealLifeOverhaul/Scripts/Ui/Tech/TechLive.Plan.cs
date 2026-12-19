using System.Globalization;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    public sealed partial class TechLive
    {
        private sealed partial class Page
        {
            // A firm's plan for a kind of product (PlanViews) as a card: the pace wanted as a step between a minus and a plus, a number typed in the game's box, and the rules' lines.
            // Null where the firm has no plan to give.
            private UiFactCardModel PlanCard(FirmPlace firm, ProductKind kind, Product p)
            {
                ViewSection sec = firm != null ? _d.PlanSection(firm, kind, TechDirector.PointsLeft(p), W, true) : null;
                if (sec == null)
                {
                    return null;
                }
                string place = firm.File.Place;
                var card = new TechCard(_runs, TechText.T(sec.TitleKey));
                ViewChoice c = sec.Choices.Count > 0 ? sec.Choices[0] : null;
                if (c != null)
                {
                    int at = c.Picked, last = c.Options.Count - 1;
                    card.Step(TechText.T(c.LabelKey), c.Options[System.Math.Max(0, System.Math.Min(last, at))], null, at > 0, at < last,
                        Do(() => _d.SetWant(place, PlanRules.Steps[System.Math.Max(0, at - 1)])), Do(() => _d.SetWant(place, PlanRules.Steps[System.Math.Min(last, at + 1)])));
                    if (GameUi.TextBox.CanType)
                    {
                        string now = firm.File.Want > 0 ? firm.File.Want.ToString(CultureInfo.InvariantCulture) : string.Empty;
                        card.Button(TechText.T("reallife_plan_button_type"), UiButtonKind.Secondary, UiAction.Count, () =>
                        {
                            GameUi.TextBox.Ask("reallife_plan_type_placeholder", "common_confirm", text => UiClone.Safe(() =>
                            {
                                _d.SetWant(place, PlanRules.Typed(text));
                                _live.Touch();
                            }), null, now, true, PlanRules.TypedLength);
                            return true;
                        });
                    }
                }
                for (int i = 0; i < sec.Lines.Count; i++)
                {
                    card.Say(Words(sec.Lines[i]), Ink(sec.Lines[i].Tone));
                }
                return card.Build();
            }
        }
    }
}
