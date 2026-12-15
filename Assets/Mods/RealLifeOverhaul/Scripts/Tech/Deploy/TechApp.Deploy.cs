using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The Tech app's pages of products at work for clients, in the game's frame: the deals as rows of the Contracts tab, a deal's own page and the card of what clients see on a product's page. Every
    /// line comes from <see cref="DeployViews"/>, so the kit's pages say the same words. Nothing runs while the app is closed.
    /// </summary>
    public sealed partial class TechApp
    {
        public const string UseRow = "use:";

        private int _useOpen, _useForm, _useKind, _useCall, _useFor = -1;   // the choices of the page with no desk: how it opens, how it is paid, the kind of deal, how a call is answered

        // The deals as rows after the contracts', and the picked one.
        private Deployment DeployRows(string picked, int day)
        {
            Deployment pick = null;
            IReadOnlyList<Deployment> deals = _director.DeployDeals;
            for (int i = 0; i < deals.Count; i++)
            {
                Deployment d = deals[i];
                DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
                if (b == null)
                {
                    continue;
                }
                FirmPlace firm = _director.FirmOf(d.Place);
                TableRow row = Row(UseRow + d.Id);
                row.Pinned = d.Open;
                row.Set(0, d.ClientName);
                row.Set(1, TechText.Fill("reallife_dep_row_work", "tag", TechText.T(b.TagKey),
                    "form", d.Signed ? TechText.T(DeployViews.FormKey((DeployForm)d.Form)) : TechText.T(d.Open ? "reallife_dep_form_none" : "reallife_dep_form_unsigned")));
                row.Set(2, firm != null ? firm.File.Name : "-");
                Cents(row, 3, Level(d.Value));
                int term = d.Signed ? System.Math.Max(0, System.Math.Min(1000, (day - d.Start) * 1000 / System.Math.Max(1, d.End - d.Start))) : -1;
                row.Set(4, term < 0 ? "-" : TechText.Mille(term), term);
                row.Set(5, d.Open ? TechText.T("reallife_hire_row_day", "day", d.OfferEnd.ToString()) : d.Signed ? d.End.ToString() : "-", d.Open ? d.OfferEnd : d.Signed ? d.End : 0);
                row.Set(6, d.Running ? DeployViews.Ten(d.Perf) : "-", d.Running ? d.Perf : 0, d.Running && d.Perf < DeployCatalogue.FloorPerf ? TableRow.Red : TableRow.Plain);
                row.Set(7, TechText.T(DeployViews.StageKey(d.At)), d.Open ? TableRow.Yellow : TableRow.Plain);
                row.Kind = d.Open ? TechColumns.Waiting : d.Running ? TechColumns.UnderWay : TechColumns.Finished;
                pick = picked == d.Id.ToString() ? d : pick;
            }
            return pick;
        }

        private void WriteUse(InfoBox box, Deployment d, int day)
        {
            DeployPage page = _director.DeployPageOf(d, _studioWords);
            if (page == null)
            {
                _picked = null;
                return;
            }
            int id = d.Id;
            box.Title(page.Client);
            box.Subtitle(TechText.T(page.TagKey));
            box.Chip(TechText.T(page.StageKey), Tone(page.StageTone));
            box.Section("reallife_deal_sec_brief");   // the client's own words
            box.Line(Words(page.Brief));
            box.Section("reallife_ibox_sec_now");
            Lines(box, page.Now);
            if (page.Forms.Count > 0)
            {
                box.Section("reallife_dep_sec_forms");
                Lines(box, page.Forms);
            }
            box.Section("reallife_ibox_sec_terms");
            Lines(box, page.Terms);
            box.Section("reallife_dep_sec_marks");
            Lines(box, page.Marks);
            if (page.Result.Count > 0)
            {
                box.Section("reallife_dep_sec_result");
                Lines(box, page.Result);
            }
            box.Section("reallife_dep_sec_money");
            Lines(box, page.Money);
            if (page.History.Count > 0)
            {
                box.Section("reallife_dep_sec_history");
                Lines(box, page.History);
            }
            if (page.Rivals.Count > 0)
            {
                box.Section("reallife_dep_sec_rivals");
                Lines(box, page.Rivals);
            }
            if (_useFor != id)
            {
                _useFor = id;
                _useOpen = _useForm = _useKind = _useCall = 0;
            }
            bool answerHere = d.Open && !TechBridges.DesksNow();
            bool callHere = page.CallWaits && !TechBridges.DesksNow();
            if (answerHere && box.HasSelector)
            {
                box.Selector(3, _useOpen, i => TechText.T(UseOpenKeys[i]), i => Set(() => _useOpen = i));
                box.Selector(3, _useForm, i => TechText.T(UseFormKeys[i]), i => Set(() => _useForm = i));
                box.Selector(3, _useKind, i => TechText.T(UseKindKeys[i]), i => Set(() => _useKind = i));
            }
            if (callHere && box.HasSelector)
            {
                box.Selector(3, _useCall, i => TechText.T(UseCallKeys[i]), i => Set(() => _useCall = i));
            }
            Transform buttons = box.ButtonRow();
            if (page.CallWaits)
            {
                if (callHere)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_dep_button_answer", () => Do(() => AnswerCall(id)));
                }
                else
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_mkt_button_desk", () => Do(() => _director.SectorDo(SectorAct.Desk, d.Place, 0)));   // the way to the desk
                }
            }
            if (d.Open)
            {
                if (answerHere && box.HasSelector)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_dep_button_sign", () => Do(() => Answer(id)));
                }
                else if (answerHere)
                {
                    // the game's selector could not be built: each way of being paid is a button of its own, and the deal is signed as the client offers it, plain
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_dep_button_sign_flat", () => Do(() => AnswerPaid(id, 0)));
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_dep_button_sign_royalty", () => Do(() => AnswerPaid(id, 1)));
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_dep_button_sign_share", () => Do(() => AnswerPaid(id, 2)));
                }
                else
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_mkt_button_desk", () => Do(() =>
                    {
                        _director.DeployFocusOn(id);   // the meeting at the desk is about this offer
                        _director.SectorDo(SectorAct.Desk, d.Place, 0);   // the way to the desk
                    }));
                }
                InfoBox.Button(buttons, InfoBox.Negative, "reallife_tech_button_decline", () => Do(() => _director.DeployDecline(id)));
            }
            else if (d.Running)
            {
                InfoBox.Button(buttons, InfoBox.Negative, "reallife_dep_button_end", () => GameConfirm.Show("reallife_dep_confirm_end_title", "reallife_dep_confirm_end_body",
                    () => UiClone.Safe(() => Do(() => _director.DeployEnd(id))), null, null, null, true, true));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "common_close", ClosePick);
            Meta.Guide.Point(box, DeployGuideTitle);
        }

        private const string DeployGuideTitle = "reallife_meta_title_tech_deploy";

        private static readonly string[] UseOpenKeys = { "reallife_dep_desk_open_take", "reallife_dep_desk_open_push", "reallife_dep_desk_open_pass" };
        private static readonly string[] UseFormKeys = { "reallife_dep_desk_form_flat", "reallife_dep_desk_form_royalty", "reallife_dep_desk_form_share" };
        private static readonly string[] UseKindKeys = { "reallife_dep_desk_deal_plain", "reallife_dep_desk_deal_exclusive", "reallife_dep_desk_deal_pilot" };
        private static readonly string[] UseCallKeys = { "reallife_dep_call_site", "reallife_dep_call_team", "reallife_dep_call_wait" };

        // The client's call answered on the page with no desk: the same call the desk session makes, and its result told as the desk tells it.
        private void AnswerCall(int id)
        {
            if (_director.DeployCall(id, _useCall, out string key, out string[] pairs))
            {
                UI.Notification.Notifications.Show(UI.Notification.NotificationType.Info, key, TechDirector.Data(pairs), 10f);
            }
        }

        // The page's own answer with no desk: the same call the desk meeting makes, and its result told as the desk tells it.
        private void Answer(int id)
        {
            if (_director.DeploySign(id, _useOpen, _useForm, _useKind, out string key, out string[] pairs))
            {
                UI.Notification.Notifications.Show(UI.Notification.NotificationType.Info, key, TechDirector.Data(pairs), 10f);
            }
        }

        // With no selector: the way to be paid is the button pressed, and the deal is signed as the client offers it, plain.
        private void AnswerPaid(int id, int pay)
        {
            if (_director.DeploySign(id, 0, pay, 0, out string key, out string[] pairs))
            {
                UI.Notification.Notifications.Show(UI.Notification.NotificationType.Info, key, TechDirector.Data(pairs), 10f);
            }
        }

        private void Lines(InfoBox box, List<ViewLine> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                box.Line(Words(lines[i]), Tone(lines[i].Tone));
            }
        }

        private readonly List<ViewLine> _deployCard = new List<ViewLine>(6);

        // "What clients see" on a product's page: its marks, the clients that would take it, and its deals at work.
        private void WriteDeployCard(InfoBox box, Product p)
        {
            _deployCard.Clear();
            _director.DeployCardOf(p, _studioWords, _deployCard);
            if (_deployCard.Count == 0)
            {
                return;
            }
            box.Section("reallife_dep_sec_card");
            Lines(box, _deployCard);
        }
    }
}
