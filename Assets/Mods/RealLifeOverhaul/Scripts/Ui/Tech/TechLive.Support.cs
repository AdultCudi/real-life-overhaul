using System;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The support companies on the kit: the support card of a product's sheet and the card of a support company's own page. The lines, steps and buttons are the director's
    /// (<see cref="SupportCard"/>, the same data the old interface draws); every press is the director's <c>SupportAct</c> and the page is written again. Nothing is read in a frame. No coloured
    /// bar down any edge: the state is words and figures.
    /// </summary>
    public sealed partial class TechLive
    {
        private sealed partial class Page
        {
            // A support card as a card: its lines, a step after the line it belongs to, and its buttons. A danger asks the game's question first.
            private TechCard SupportCardOf(SupportCard data)
            {
                if (!data.Shown)
                {
                    return null;
                }
                var card = new TechCard(_runs, TechText.T(data.Title));
                string subject = data.Subject;
                for (int i = 0; i < data.Lines.Count; i++)
                {
                    card.Say(Words(data.Lines[i]), Ink(data.Lines[i].Tone));
                    for (int s = 0; s < data.Steps.Count; s++)
                    {
                        SupportStep step = data.Steps[s];
                        if (step.After != i)
                        {
                            continue;
                        }
                        int at = step.Index, n = step.Names.Length, act = step.Act;
                        card.Step(step.Label, step.Value, null, at > 0, at < n - 1, Do(() => _d.SupportAct(subject, act, at - 1)), Do(() => _d.SupportAct(subject, act, at + 1)));
                    }
                }
                for (int i = 0; i < data.Buttons.Count; i++)
                {
                    SupportButton b = data.Buttons[i];
                    int act = b.Act, arg = b.Arg;
                    TechRun run = b.Danger ? Ask(b.ConfirmTitle, b.ConfirmBody, () => _d.SupportAct(subject, act, arg)) : Do(() => _d.SupportAct(subject, act, arg));
                    card.Button(TechText.T(b.Key), b.Danger ? UiButtonKind.Destructive : UiButtonKind.Secondary, UiAction.Count, run, !b.Enabled);
                }
                return card;
            }

            // A product's sheet: the support card, for a product on sale that is not a support company's.
            private UiFactCardModel SupportProductCard(Product p) => _d.SupportCardFor(p) ? SupportCardOf(_d.SupportProductCard(p))?.Build() : null;

            // A support company's page: its pool, products, contracts and offers, as a card for the page's side.
            private UiFactCardModel SupportFirmCard(string place) => _d.SupportFirmCardFor(place) ? SupportCardOf(_d.SupportFirmCard(place))?.Build() : null;
        }
    }
}
