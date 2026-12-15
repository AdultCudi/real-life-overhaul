using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Partnerships on the old interface (the plan's section 4.6): the Partnership section of a product's page, the "Look for a partner" question of a new product and the Partners and
    /// allies section of a firm's Competitors page. The lines are the director's (PartnerViews, the same data the kit draws); the game's own selector, buttons and question box carry the
    /// choices, and the page is written again when one is pressed. COST: written when the page is, never per frame.
    /// </summary>
    public sealed partial class TechApp
    {
        private bool _newSeek;   // the new product page's "Look for a partner" answer, no until it is changed

        // The Partnership section of a product's page: with a deal, who it is with and how the work, the share and the advance stand; without one, a selector over the partners that could be
        // asked, what each would give and the odds. Its buttons ask a partner to the table, show the way to the desk, call the talks off, end the deal (after the game's own question)
        // or sign it again. Nothing for a product that takes no card.
        private void WritePartnerCard(InfoBox box, Product p)
        {
            PartnerPage page = _director.PartnerCard(p, _studioWords);
            if (!page.Shown)
            {
                return;
            }
            int id = p.Id;
            box.Section(PartnerViews.TitleKey);
            int shown = page.Lines.Count;
            for (int i = 0; i < shown; i++)
            {
                box.Line(Words(page.Lines[i]), Tone(page.Lines[i].Tone));
                if (i == 0 && page.Names.Count > 0 && box.HasSelector)
                {
                    var names = new string[page.Names.Count];   // written now: the director's page is written again at the next press
                    for (int k = 0; k < names.Length; k++)
                    {
                        names[k] = Words(page.Names[k]);
                    }
                    box.Selector(names.Length, page.Picked, k => names[k], k => Do(() => _director.PartnerPickAt(id, k)));
                }
            }
            if (page.Buttons.Count == 0)
            {
                return;
            }
            string title = page.ConfirmTitle, body = page.ConfirmBody != null ? Words(page.ConfirmBody) : string.Empty;
            Transform row = box.ButtonRow();
            for (int i = 0; i < page.Buttons.Count; i++)
            {
                PartnerButton b = page.Buttons[i];
                int act = b.Act;
                if (!b.Enabled)
                {
                    continue;   // a partner that cannot be asked now says why in a line above; the game's button has no disabled look here
                }
                string key = b.PlainKey ?? b.Key;
                if (act == PartnerAct.End)
                {
                    InfoBox.Button(row, InfoBox.Negative, key,
                        () => GameConfirm.Show(title, body, () => UiClone.Safe(() => Do(() => _director.PartnerAction(id, act))), null, null, null, true, true));
                }
                else
                {
                    InfoBox.Button(row, act == PartnerAct.Ask || act == PartnerAct.Again ? InfoBox.Positive : InfoBox.Additional, key, () => Do(() => _director.PartnerAction(id, act)));
                }
            }
        }

        // The new product page's question, "Look for a partner": no or yes, with a line that says what yes does. Only where partnerships are on and the kind sells in a market.
        private void WritePartnerSeek(InfoBox box, ProductKind kind)
        {
            if (!_director.PartnerSeekOffered(kind))
            {
                _newSeek = false;
                return;
            }
            if (box.HasSelector)
            {
                box.Selector(2, _newSeek ? 1 : 0, i => TechText.T(i == 1 ? "reallife_tech_partner_seek_pick_yes" : "reallife_tech_partner_seek_pick_no"), i => Set(() => _newSeek = i == 1));
            }
            box.Note(TechText.T("reallife_tech_partner_seek_about"));
        }

        // A firm's Partners and allies, on its Competitors page: its deals, the city's backings and alliances and the last deal that ended.
        private void WritePartnerCity(InfoBox box, string place)
        {
            List<ViewLine> lines = _director.PartnerCity(place, _studioWords);
            if (lines.Count == 0)
            {
                return;
            }
            box.Section(PartnerViews.CityTitleKey);
            for (int i = 0; i < lines.Count; i++)
            {
                box.Line(Words(lines[i]), Tone(lines[i].Tone));
            }
        }
    }
}
