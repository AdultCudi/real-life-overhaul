using UnityEngine;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The support companies on the old interface: the support card of a product's page and the card of a support company's own page. The lines, steps and buttons are the director's
    /// (<see cref="SupportCard"/>, the same data the kit draws); the game's own selector, buttons and question box carry the choices, and the page is written again when one is pressed.
    /// COST: written when the page is, never per frame.
    /// </summary>
    public sealed partial class TechApp
    {
        // A support card as a section: its lines, with the steps after the line they belong to, and its buttons in a row (a danger asks the game's question first).
        private void WriteSupportCard(InfoBox box, SupportCard card)
        {
            if (!card.Shown)
            {
                return;
            }
            box.Section(card.Title);
            string subject = card.Subject;
            for (int i = 0; i < card.Lines.Count; i++)
            {
                box.Line(Words(card.Lines[i]), Tone(card.Lines[i].Tone));
                for (int s = 0; s < card.Steps.Count && box.HasSelector; s++)
                {
                    SupportStep step = card.Steps[s];
                    if (step.After != i)
                    {
                        continue;
                    }
                    string[] names = step.Names;   // written now: the director's card is written again at the next press
                    int act = step.Act;
                    box.Selector(names.Length, step.Index, k => names[k], k => Do(() => _director.SupportAct(subject, act, k)));
                }
            }
            if (card.Buttons.Count == 0)
            {
                return;
            }
            Transform row = box.ButtonRow();
            for (int i = 0; i < card.Buttons.Count; i++)
            {
                SupportButton b = card.Buttons[i];
                if (!b.Enabled)
                {
                    continue;   // the line above says why; the game's button has no disabled look here
                }
                int act = b.Act, arg = b.Arg;
                string title = b.ConfirmTitle, body = b.ConfirmBody;
                if (b.Danger)
                {
                    InfoBox.Button(row, InfoBox.Negative, b.Key, () => GameConfirm.Show(title, body, () => UiClone.Safe(() => Do(() => _director.SupportAct(subject, act, arg))), null, null, null, true, true));
                }
                else
                {
                    InfoBox.Button(row, InfoBox.Positive, b.Key, () => Do(() => _director.SupportAct(subject, act, arg)));
                }
            }
        }

        // A product's page: the support card, for a product on sale that is not a support company's.
        private void WriteSupportProduct(InfoBox box, Product p)
        {
            if (_director.SupportCardFor(p))
            {
                WriteSupportCard(box, _director.SupportProductCard(p));
            }
        }

        // A support company's page: its team, its pool, products, contracts and offers. The sector's page (markets, products, tenders) says nothing of a firm that makes no product.
        private void WriteSupportFirm(InfoBox box, FirmPlace firm, int day)
        {
            Firm m = firm.File;
            Crew c = firm.Crew;
            string place = m.Place;
            box.Title(m.Name);
            box.Subtitle(TechText.FirmName(m.K));
            box.Chip(TechText.T(day < m.RegisteredUntil ? "reallife_ibox_chip_registered" : "reallife_ibox_chip_unregistered"), day < m.RegisteredUntil ? CellTone.Green : CellTone.Yellow);
            box.Section("reallife_ibox_sec_work");
            Idle idle = WorkLines(box, firm, -1, false);
            WriteSupportCard(box, _director.SupportFirmCard(place));
            box.Section("reallife_ibox_sec_now");
            box.Line(day < m.RegisteredUntil ? TechText.T("reallife_tech_firm_registered", "day", m.RegisteredUntil.ToString())
                : TechText.T("reallife_tech_firm_unregistered", "fee", TechText.Money(Prices.At(FirmsCatalogue.RegisterFee / 100))), day < m.RegisteredUntil ? CellTone.Plain : CellTone.Yellow);
            box.Line(TechText.Fill("reallife_tech_firm_crew", "people", firm.People.ToString(), "engineering", c.Engineering.ToString(), "testing", c.Testing.ToString(), "design", c.Design.ToString(),
                "product", c.Product.ToString(), "selling", c.Selling.ToString(), "support", c.Support.ToString(), "spare", string.Empty));
            _director.OwnDeskLine(box, firm);
            box.Line(TechText.Fill("reallife_sup_firm_standing", "reputation", TechText.Mille(m.Reputation), "takings", TechText.Cents(m.Revenue30)));
            Transform buttons = box.ButtonRow();
            if (day >= m.RegisteredUntil - 7)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_button_register", () => Do(() => _director.Register(place)));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "common_close", ClosePick);
            WorkButtons(box, firm, idle, true);
            Meta.Guide.Point(box, SupportGuideTitle);
        }

        private const string SupportGuideTitle = "reallife_meta_title_tech_support";
    }
}
