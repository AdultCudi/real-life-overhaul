using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The support companies on the kit: the support card of a product's sheet, and a support company's own pages (its overview, and its Support section with its card, its team plan and the card
    /// of the city's other providers). The lines, steps and buttons are the director's (<see cref="SupportCard"/>, the same data the old interface draws); every press is the director's
    /// <c>SupportAct</c> and the page is written again. Nothing is read in a frame. No coloured bar down any edge: the state is words and figures.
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

            // A support company's Support section: its card on the left, its team plan and the city's other providers on the right. With the part off, the line that says so.
            private void SupportSection(List<UiFactCardModel> left, List<UiFactCardModel> right, string place)
            {
                TechCard card = _d.SupportFirmCardFor(place) ? SupportCardOf(_d.SupportFirmCard(place)) : null;
                if (card == null)
                {
                    ViewLine off = _d.SupportNext(_firm, out _);
                    left.Add(new TechCard(_runs, TechText.T("reallife_sup_firm_title")).Say(Words(off), Ink(off.Tone)).Build());
                    return;
                }
                left.Add(card.Build());   // each card is built before the director writes the next into the same object
                ViewSection plan = _d.SupportPlanSection(place, W);
                if (plan != null)
                {
                    right.Add(PlanCard(plan, place));   // the team its tickets need, with the number set as on a product's plan (TechLive.Plan)
                }
                TechCard rivals = SupportCardOf(_d.SupportRivalsCard(place));
                if (rivals != null)
                {
                    right.Add(rivals.Build());
                }
            }

            // A support company's overview: what to do next with the button that does it, its three figures, the products handed to it, its outside clients and its people. The sector's
            // overview is about building and launching products, which this firm has none of.
            private void SupportOverview()
            {
                Firm m = _firm.File;
                string place = m.Place;
                var app = new UiAppModel();
                _m.Shape = TechShape.Overview;
                _m.App = app;
                ViewLine next = _d.SupportNext(_firm, out int act);
                _m.Next = Words(next);
                var actions = new List<UiActionModel>(2);
                actions.Add(Button(TechText.T("reallife_sup_nav"), UiButtonKind.Secondary, UiAction.Option, Go(v => v.Open("sec:" + TechSection.Market))));
                if (act == SupportActs.Roles)
                {
                    actions.Add(Button(TechText.T("reallife_tech_mkt_button_roles"), UiButtonKind.Primary, UiAction.Alt, Do(() => _d.SupportAct(place, SupportActs.Roles, 0))));
                }
                else if (act == SupportActs.Desk)
                {
                    actions.Add(Button(TechText.T("reallife_tech_mkt_button_desk"), UiButtonKind.Primary, UiAction.Alt, Do(() => _d.SupportAct(place, SupportActs.Desk, 0))));
                }
                _m.Actions = actions.ToArray();
                SupportPool pool = _d.SupportPoolAt(place);
                var takings = new UiFigureModel { Label = TechText.T("reallife_sup_fig_outside"), Value = Cents(m.Revenue30), Trend = Weeks(Ring(m.Days)) };
                if (TechStatusRules.Change(m.Revenue30, m.Prev30, m.PrevDays, out int percent))
                {
                    takings.Change = (percent > 0 ? "+" : string.Empty) + percent.ToString(Inv) + "%";
                    takings.Rising = percent >= 0;
                    takings.Good = percent >= 0;
                }
                app.Figures = new[]
                {
                    takings,
                    new UiFigureModel { Label = TechText.T("reallife_sup_fig_inside"), Value = Cents(_d.SupportBilled30(place)) },
                    new UiFigureModel { Label = TechText.T("reallife_sup_fig_cover"), Value = pool != null && pool.Demand > 0 ? TechText.Mille(pool.Cover) : "-" }
                };
                SupportTables(app, place);
                PeopleBlock(app, place, null);
            }

            // The products handed to the firm (each opens its product's sheet) and, under them, the outside clients under contract and asking.
            private void SupportTables(UiAppModel app, string place)
            {
                SupportFile s = _d.Support;
                app.TableTitle = TechText.T("reallife_sup_tab_products");
                app.Columns = new[]
                {
                    new UiColumn { Title = TechText.T("reallife_ui_tech_col_product") }, new UiColumn { Title = TechText.T("reallife_ui_tech_col_firm"), Width = 160f },
                    new UiColumn { Title = TechText.T("reallife_ui_tech_col_level"), Width = 96f }, new UiColumn { Title = TechText.T("reallife_ui_tech_col_customers"), Width = 96f, Right = true },
                    new UiColumn { Title = TechText.T("reallife_sup_col_answered"), Width = 96f, Right = true },
                    new UiColumn { Title = TechText.T("reallife_sup_col_satisfied"), Width = 136f, Right = true }
                };
                app.GradeColumn = -1;
                var rows = new List<UiAppRow>(6);
                var keys = new List<string>(6);
                for (int i = 0; s != null && i < s.Recs.Count && rows.Count < 6; i++)
                {
                    SupportRec r = s.Recs[i];
                    Product p = r.Place == place ? _f.ProductOf(r.Product) : null;
                    if (p == null)
                    {
                        continue;
                    }
                    FirmPlace maker = _d.FirmOf(p.Place);
                    string pleased = TechText.Mille(r.Sat);
                    rows.Add(new UiAppRow
                    {
                        Icon = TechGlyphs.Of(TechGlyphs.Product, p.Kind), Tint = UiRole.None, Grade = -1, Status = pleased,
                        StatusTone = r.Cover < SupportCatalogue.ProductShort ? UiRole.Danger : r.Cover < SupportCatalogue.ProductFine ? UiRole.Warn : UiRole.Ok,
                        Cells = new[]
                        {
                            p.Name, maker != null ? maker.File.Name : string.Empty, TechText.T(TechDirector.LevelKey(r.Level)), TechText.Whole(p.Users), TechText.Mille(r.Cover), pleased
                        }
                    });
                    keys.Add("prod:" + p.Id);
                }
                app.Rows = rows.ToArray();
                _m.RowKeys = keys.ToArray();
                app.MoreTitle = TechText.T("reallife_sup_tab_clients");
                app.MoreColumns = new[]
                {
                    new UiColumn { Title = TechText.T("reallife_sup_col_client"), Grow = true }, new UiColumn { Title = TechText.T("reallife_ui_tech_col_level"), Width = 96f },
                    new UiColumn { Title = TechText.T("reallife_ui_tech_col_per_month"), Width = 104f, Right = true },
                    new UiColumn { Title = TechText.T("reallife_sup_col_answered"), Width = 96f, Right = true },
                    new UiColumn { Title = TechText.T("reallife_ui_tech_col_status"), Width = 136f, Right = true }
                };
                app.MoreGrade = -1;
                var more = new List<UiAppRow>(5);
                for (int pass = 0; pass < 2 && s != null; pass++)
                {
                    for (int i = 0; i < s.Contracts.Count && more.Count < 5; i++)
                    {
                        SupportContract c = s.Contracts[i];
                        if (c.Place != place || (pass == 0 ? !c.Open : !c.Running))
                        {
                            continue;   // the offers waiting first: they are what asks for an answer
                        }
                        more.Add(new UiAppRow
                        {
                            Icon = c.Kind == 1 ? UiIcon.Package : UiIcon.Briefcase, Tint = UiRole.None, Grade = -1,
                            Cells = new[]
                            {
                                c.Name, TechText.T(TechDirector.LevelKey(c.Level)), Cents(Level(SupportRules.FeeNow(c))), c.Running ? TechText.Mille(c.Cover) : "-",
                                c.Open ? TechText.T("reallife_sup_state_asking", "days", Math.Max(0, c.OfferEnd - _day).ToString(Inv))
                                    : TechText.T("reallife_sup_state_running", "days", Math.Max(0, c.End - _day).ToString(Inv))
                            }
                        });
                    }
                }
                app.MoreRows = more.ToArray();
            }
        }
    }
}
