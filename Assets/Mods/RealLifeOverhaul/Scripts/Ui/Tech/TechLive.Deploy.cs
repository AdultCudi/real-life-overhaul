using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    public sealed partial class TechLive
    {
        private static int _useOpen, _useForm, _useKind, _useCall, _useFor = -1;   // the choices of a deal's page with no desk: how it opens, how it is paid, the kind of deal, how a call is answered

        private sealed partial class Page
        {
            private static readonly string[] UseOpenKeys = { "reallife_dep_desk_open_take", "reallife_dep_desk_open_push", "reallife_dep_desk_open_pass" };
            private static readonly string[] UseFormKeys = { "reallife_dep_desk_form_flat", "reallife_dep_desk_form_royalty", "reallife_dep_desk_form_share" };
            private static readonly string[] UseKindKeys = { "reallife_dep_desk_deal_plain", "reallife_dep_desk_deal_exclusive", "reallife_dep_desk_deal_pilot" };
            private static readonly string[] UseCallKeys = { "reallife_dep_call_site", "reallife_dep_call_team", "reallife_dep_call_wait" };

            private static UiRole DealTone(DeployStage s) => Tone(DeployViews.StageToneOf(s));

            private static UiIcon DealGlyph(Deployment d) => TechGlyphs.Of(TechGlyphs.Client, d.K == DeployClass.Department ? (int)ClientKind.Government : (int)ClientKind.Company);

            // The deals as rows of the Contracts tab, after the contracts: the same seven columns, the result as the satisfaction meter.
            private void UseRows(List<UiDataRow> rows, List<string> keys)
            {
                IReadOnlyList<Deployment> deals = _d.DeployDeals;
                var order = new List<Deployment>(deals);
                order.Sort((a, b) => DealRank(a).CompareTo(DealRank(b)) is int r && r != 0 ? r : b.Id.CompareTo(a.Id));
                for (int i = 0; i < order.Count; i++)
                {
                    Deployment d = order[i];
                    DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
                    if (b == null)
                    {
                        continue;
                    }
                    FirmPlace firm = _d.FirmOf(d.Place);
                    UiDataRow row = Row(7);
                    row.Cells[0] = d.ClientName;
                    row.Sub = TechText.Fill("reallife_dep_row_work", "tag", TechText.T(b.TagKey),
                        "form", d.Signed ? TechText.T(DeployViews.FormKey((DeployForm)d.Form)) : TechText.T(d.Open ? "reallife_dep_form_none" : "reallife_dep_form_unsigned"));
                    row.Values[0] = (int)DealGlyph(d);
                    row.Cells[1] = firm != null ? firm.File.Name : "-";
                    row.Cells[2] = Cents(Level(d.Value));
                    int term = d.Signed ? Math.Max(0, Math.Min(100, (_day - d.Start) * 100 / Math.Max(1, d.End - d.Start))) : -1;
                    row.Cells[3] = term < 0 ? "-" : term.ToString(Inv) + "%";
                    row.Cells[4] = d.Open ? TechText.T("reallife_hire_row_day", "day", d.OfferEnd.ToString(Inv)) : d.Signed ? TechText.Day(d.End) : "-";
                    row.Cells[5] = d.Running ? DeployViews.Ten(d.Perf) : "-";
                    row.Values[5] = d.Running ? d.Perf / 10 : 0;
                    row.Cells[6] = TechText.T(DeployViews.StageKey(d.At));
                    row.Tones[6] = DealTone(d.At);
                    rows.Add(row);
                    keys.Add(TechApp.UseRow + d.Id);
                }
            }

            private static int DealRank(Deployment d) => d.Open ? 0 : d.Running ? 2 : 3;

            // ------------------------------------------------------------------------------------------------- one deal

            private void UsePage(string pick)
            {
                Deployment d = int.TryParse(Pick(pick, TechApp.UseRow), out int id) ? (_d.Deploy != null ? _d.Deploy.DealOf(id) : null) : null;
                DeployPage page = d != null ? _d.DeployPageOf(d, W) : null;
                if (page == null)
                {
                    _v.Pick = null;
                    ContractsTab();
                    return;
                }
                _m.Shape = TechShape.Sheet;
                _m.Back = TechText.T("reallife_ui_tech_back_contracts");
                _m.Head = new UiHeadModel { Name = page.Client, Icon = DealGlyph(d), Role = TechText.T(page.TagKey), Status = TechText.T(page.StageKey), StatusTone = Tone(page.StageTone) };
                var brief = new TechCard(_runs, TechText.T("reallife_deal_sec_brief")).Say(Words(page.Brief));
                var now = new TechCard(_runs, TechText.T("reallife_ibox_sec_now"));
                Say(now, page.Now);
                var terms = new TechCard(_runs, TechText.T("reallife_ibox_sec_terms"));
                Say(terms, page.Terms);
                var marks = new TechCard(_runs, TechText.T("reallife_dep_sec_marks"));
                Say(marks, page.Marks);
                var money = new TechCard(_runs, TechText.T("reallife_dep_sec_money"));
                Say(money, page.Money);
                var actions = new List<UiActionModel>(3);
                if (page.CallWaits)
                {
                    if (TechBridges.DesksNow())
                    {
                        string place = d.Place;
                        actions.Add(Button(TechText.T("reallife_tech_mkt_button_desk"), UiButtonKind.Primary, UiAction.Alt, Do(() => _d.SectorDo(SectorAct.Desk, place, 0))));   // the way to the desk
                    }
                    else
                    {
                        CallChoice(terms, id, actions);
                    }
                }
                if (d.Open)
                {
                    actions.Add(Button(TechText.T("reallife_tech_button_decline"), UiButtonKind.Destructive, UiAction.Count, Do(() => _d.DeployDecline(id))));
                    if (TechBridges.DesksNow())
                    {
                        string place = d.Place;
                        actions.Add(Button(TechText.T("reallife_tech_mkt_button_desk"), UiButtonKind.Primary, UiAction.Alt, Do(() =>
                        {
                            _d.DeployFocusOn(id);   // the meeting at the desk is about this offer
                            _d.SectorDo(SectorAct.Desk, place, 0);   // the way to the desk
                        })));
                    }
                    else
                    {
                        Choices(terms, id, actions);
                    }
                }
                else if (d.Running)
                {
                    actions.Add(Button(TechText.T("reallife_dep_button_end"), UiButtonKind.Destructive, UiAction.Count,
                        Ask("reallife_dep_confirm_end_title", "reallife_dep_confirm_end_body", () => _d.DeployEnd(id))));
                }
                _m.HeadActions = actions.ToArray();
                var cards = new List<UiFactCardModel>(3) { now.Build() };
                if (page.Forms.Count > 0)
                {
                    var forms = new TechCard(_runs, TechText.T("reallife_dep_sec_forms"));
                    Say(forms, page.Forms);
                    cards.Add(forms.Build());
                }
                cards.Insert(0, brief.Build());
                _m.Left = cards.ToArray();
                var right = new List<UiFactCardModel>(3) { terms.Build(), marks.Build() };
                if (page.Result.Count > 0)
                {
                    var result = new TechCard(_runs, TechText.T("reallife_dep_sec_result"));
                    Say(result, page.Result);
                    right.Add(result.Build());
                }
                right.Add(money.Build());
                if (page.History.Count > 0)
                {
                    var history = new TechCard(_runs, TechText.T("reallife_dep_sec_history"));
                    Say(history, page.History);
                    right.Add(history.Build());
                }
                if (page.Rivals.Count > 0)
                {
                    var rivals = new TechCard(_runs, TechText.T("reallife_dep_sec_rivals"));
                    Say(rivals, page.Rivals);
                    right.Add(rivals.Build());
                }
                _m.Right = right.ToArray();
            }

            private void Say(TechCard card, List<ViewLine> lines)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    card.Say(Words(lines[i]), Ink(lines[i].Tone));
                }
            }

            // The answer with no desk: how it opens, how it is paid and the kind of deal as steps, and the one button that signs, as the desk meeting would.
            private void Choices(TechCard terms, int id, List<UiActionModel> actions)
            {
                if (_useFor != id)
                {
                    _useFor = id;
                    _useOpen = _useForm = _useKind = _useCall = 0;
                }
                int open = _useOpen, form = _useForm, kind = _useKind;
                terms.Step(TechText.T("reallife_dep_desk_open_step"), TechText.T(UseOpenKeys[open]), null, open > 0, open < 2, Go(v => _useOpen = open - 1), Go(v => _useOpen = open + 1));
                terms.Step(TechText.T("reallife_dep_desk_form_step"), TechText.T(UseFormKeys[form]), null, form > 0, form < 2, Go(v => _useForm = form - 1), Go(v => _useForm = form + 1));
                terms.Step(TechText.T("reallife_dep_desk_deal_step"), TechText.T(UseKindKeys[kind]), null, kind > 0, kind < 2, Go(v => _useKind = kind - 1), Go(v => _useKind = kind + 1));
                actions.Add(Button(TechText.T("reallife_dep_button_sign"), UiButtonKind.Primary, UiAction.Alt, Do(() =>
                {
                    if (_d.DeploySign(id, open, form, kind, out string key, out string[] pairs))
                    {
                        UI.Notification.Notifications.Show(UI.Notification.NotificationType.Info, key, TechDirector.Data(pairs), 10f);
                    }
                })));
            }

            // The client's call with no desk: how the firm answers as a step, and the one button that answers, as the desk session would.
            private void CallChoice(TechCard terms, int id, List<UiActionModel> actions)
            {
                if (_useFor != id)
                {
                    _useFor = id;
                    _useOpen = _useForm = _useKind = _useCall = 0;
                }
                int call = _useCall;
                terms.Step(TechText.T("reallife_dep_call_step"), TechText.T(UseCallKeys[call]), null, call > 0, call < 2, Go(v => _useCall = call - 1), Go(v => _useCall = call + 1));
                actions.Add(Button(TechText.T("reallife_dep_button_answer"), UiButtonKind.Primary, UiAction.Alt, Do(() =>
                {
                    if (_d.DeployCall(id, call, out string key, out string[] pairs))
                    {
                        UI.Notification.Notifications.Show(UI.Notification.NotificationType.Info, key, TechDirector.Data(pairs), 10f);
                    }
                })));
            }

            // "What clients see" on a product's page: its marks, the clients that would take it and its deals at work; none while the part is off.
            private UiFactCardModel DeployCard(Product p)
            {
                var lines = new List<ViewLine>(6);
                _d.DeployCardOf(p, W, lines);
                if (lines.Count == 0)
                {
                    return null;
                }
                var card = new TechCard(_runs, TechText.T("reallife_dep_sec_card"));
                Say(card, lines);
                return card.Build();
            }
        }
    }
}
