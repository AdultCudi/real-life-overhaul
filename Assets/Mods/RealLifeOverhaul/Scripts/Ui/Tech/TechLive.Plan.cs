using System;
using System.Globalization;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    public sealed partial class TechLive
    {
        private sealed partial class Page
        {
            // A firm's plan for a kind of product built by the firms' rule, as a card. Null where the firm has no plan to give.
            private UiFactCardModel PlanCard(FirmPlace firm, ProductKind kind, Product p, int scope)
            {
                ViewSection sec = firm != null ? _d.PlanSection(firm, kind, p, scope, W, true) : null;
                return sec != null ? PlanCard(sec, firm.File.Place) : null;
            }

            // A plan's section (PlanViews) as a card, on a product's page, a studio's and a support company's alike: the pace wanted as a step between a minus and a plus over "your team now" and the
            // steps, a number typed in the game's box where the steps are too coarse, then the rules' lines.
            private UiFactCardModel PlanCard(ViewSection sec, string place)
            {
                var card = new TechCard(_runs, TechText.T(sec.TitleKey));
                ViewChoice c = sec.Choices.Count > 0 ? sec.Choices[0] : null;
                if (c != null && c.Options.Count > 1)
                {
                    // a press goes to the step next to the pace kept, so a typed pace between two steps moves to its neighbours
                    int last = c.Options.Count - 1, at = Math.Max(0, Math.Min(last, c.Picked)), want = _d.WantAt(place);
                    card.Step(TechText.T(c.LabelKey), c.Options[at], null, want > 0, want < PlanRules.Most, Do(() => _d.SetWant(place, PlanRules.Below(want))),
                        Do(() => _d.SetWant(place, PlanRules.Above(want))));
                    if (GameUi.TextBox.CanType)
                    {
                        string now = want > 0 ? want.ToString(CultureInfo.InvariantCulture) : string.Empty, hint = c.TypeKey ?? "reallife_plan_type_placeholder";
                        card.Button(TechText.T("reallife_plan_button_type"), UiButtonKind.Secondary, UiAction.Count, () =>
                        {
                            GameUi.TextBox.Ask(hint, "common_confirm", text => UiClone.Safe(() =>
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
