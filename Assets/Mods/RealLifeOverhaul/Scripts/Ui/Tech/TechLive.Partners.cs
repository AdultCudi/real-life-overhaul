using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// Partnerships on the kit (Tech/Partners, the plan's section 4.6): the Partnership card of a product's sheet, the "Look for a partner" step of a new product and the Partners and allies
    /// card of a firm's Rivals section. The lines are the director's (PartnerViews, the same data the old interface draws); every button is the director's call and the page is written
    /// again when it is pressed. Nothing is read in a frame. No coloured bar down any edge: the state is words and figures.
    /// </summary>
    public sealed partial class TechLive
    {
        // Whether a new product asks a partner to its table once it is started (the page's step "Look for a partner", answered no until it is): kept over the page's writing.
        private static bool _newSeek;

        private sealed partial class Page
        {
            // The Partnership card of a product: with a deal, who it is with and how the work, the share and the advance stand, and the buttons to end it or sign it again; without one,
            // the partners that could be asked (a step over them), what each would give and the odds, and the button that asks one to the table. None for a product that takes no card.
            private UiFactCardModel PartnerCard(Product p)
            {
                PartnerPage page = _d.PartnerCard(p, W);
                if (!page.Shown)
                {
                    return null;
                }
                var card = new TechCard(_runs, TechText.T(PartnerViews.TitleKey));
                int id = p.Id;
                for (int i = 0; i < page.Lines.Count; i++)
                {
                    card.Say(Words(page.Lines[i]), Ink(page.Lines[i].Tone));
                    if (i == 0 && page.Names.Count > 0)
                    {
                        int at = page.Picked, n = page.Names.Count;
                        card.Step(TechText.T("reallife_tech_partner_pick"), Words(page.Names[at]), null, at > 0, at < n - 1, Do(() => _d.PartnerPickAt(id, at - 1)),
                            Do(() => _d.PartnerPickAt(id, at + 1)));
                    }
                }
                for (int i = 0; i < page.Buttons.Count; i++)
                {
                    PartnerButton b = page.Buttons[i];
                    int act = b.Act;
                    TechRun run = act == PartnerAct.End
                        ? Ask(TechText.T(page.ConfirmTitle), Words(page.ConfirmBody), () => _d.PartnerAction(id, act))
                        : Do(() => _d.PartnerAction(id, act));
                    card.Button(TechText.Fill(b.Key, b.Pairs ?? Array.Empty<string>()), b.Danger ? UiButtonKind.Destructive : UiButtonKind.Secondary, UiAction.Count, run, !b.Enabled);
                }
                return card.Build();
            }

            // The new product page's question: "Look for a partner", No or Yes, with a line that says what yes does. Only where partnerships are on and the kind sells in a market.
            private void PartnerSeekStep(TechCard card, ProductKind kind)
            {
                if (!_d.PartnerSeekOffered(kind))
                {
                    _newSeek = false;
                    return;
                }
                bool yes = _newSeek;
                card.Step(TechText.T("reallife_tech_partner_seek_label"), TechText.T(yes ? "reallife_tech_partner_seek_yes" : "reallife_tech_partner_seek_no"), null, yes, !yes,
                    Go(v => _newSeek = false), Go(v => _newSeek = true));
                card.Say(TechText.T("reallife_tech_partner_seek_about"), UiRole.Text2);
            }

            // A firm's Partners and allies, the side card of its Rivals table: its deals, the city's backings and alliances and the last deal that ended.
            private UiFactCardModel PartnersCity(string place)
            {
                List<ViewLine> lines = _d.PartnerCity(place, W);
                if (lines.Count == 0)
                {
                    return null;
                }
                var card = new TechCard(_runs, TechText.T(PartnerViews.CityTitleKey));
                PartnerLines(card, lines);
                return card.Build();
            }

            // The same lines as a section of another card (the Rivals page's one side card also carries the rival labs), none when the firm has no partners or allies.
            private void PartnerLines(TechCard card, string place)
            {
                List<ViewLine> lines = _d.PartnerCity(place, W);
                if (lines.Count == 0)
                {
                    return;
                }
                card.Section(TechText.T(PartnerViews.CityTitleKey));
                PartnerLines(card, lines);
            }

            private void PartnerLines(TechCard card, List<ViewLine> lines)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    card.Say(Words(lines[i]), Ink(lines[i].Tone));
                }
            }
        }
    }
}
