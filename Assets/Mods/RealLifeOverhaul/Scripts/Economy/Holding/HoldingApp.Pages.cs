using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The Group app's four pages: each writes its table's rows and its box from the facts.</summary>
    public sealed partial class HoldingApp
    {
        private static string Money(long amount) => HoldingText.Money(amount);

        // ------------------------------------------------------------------------------------------------- Overview

        private void Overview(InfoBox box)
        {
            HoldingFacts f = _facts;
            _lines.Clear();
            if (f.Signed)
            {
                HoldingView.Group(f, HoldingText.Words, Money, _lines);
            }
            else
            {
                HoldingView.Requirements(f, HoldingText.Words, Money, _lines);
            }
            Lines(_lines);
            box.Title(HoldingText.T(f.Signed ? "reallife_hold_ov_title_signed" : "reallife_hold_ov_title"));
            if (f.InSession)
            {
                box.Line(HoldingText.T("reallife_hold_why_session"), CellTone.Yellow);
            }
            Transform buttons;
            if (!f.Signed)
            {
                box.Note(HoldingText.T("reallife_hold_ov_intro"));
                box.Note(HoldingText.T("reallife_hold_ov_ledger"));
                box.Note(HoldingText.T("reallife_hold_ov_where", "fee", Money(f.Fee)));
                if (f.HasDraft)
                {
                    box.Line(HoldingText.T("reallife_hold_ov_waiting", "what", HoldingView.DraftWhat(f, HoldingText.Words)), CellTone.Yellow);
                }
                buttons = box.ButtonRow();
                if (f.CanDraft && !f.InSession)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_hold_draft_button", HoldingActions.Draft);
                }
                else if (f.Unlock.All && f.HasDraft)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_hold_draft_again", HoldingActions.Draft);
                }
                if (f.HasHq)
                {
                    InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_go_hq", HoldingActions.GoHq);
                }
                return;
            }
            box.Note(HoldingText.T("reallife_hold_ov_ledger"));
            box.Note(HoldingText.T("reallife_hold_ov_capture", "percent", HoldingView.Percent(f.Capture), "span", HoldingText.T("reallife_hold_ov_capture_span", "n", f.SpanLoss.ToString()),
                "clash", HoldingText.T("reallife_hold_ov_capture_clash", "n", f.ClashLoss.ToString())));
            if (f.State == GroupState.Unseated)
            {
                box.Line(HoldingText.T("reallife_hold_ov_unseated", "days", f.UnseatLeft.ToString()), CellTone.Red);
            }
            else if (f.Strained)
            {
                box.Line(HoldingText.T("reallife_hold_ov_strained", "days", HoldingCatalogue.StrainOutDays.ToString()), CellTone.Red);
            }
            else if (f.HeadUnpaid > 0)
            {
                box.Line(HoldingText.T("reallife_hold_ov_unpaid", "days", f.HeadUnpaid.ToString(), "most", HoldingCatalogue.HeadUnpaidDays.ToString()), CellTone.Red);
            }
            if (f.HasDraft)
            {
                box.Line(HoldingText.T("reallife_hold_ov_waiting", "what", HoldingView.DraftWhat(f, HoldingText.Words)), CellTone.Yellow);
            }
            buttons = box.ButtonRow();
            if (f.State == GroupState.Unseated && !f.HasDraft)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_hold_reseat_button", HoldingActions.Reseat);
            }
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_go_hq", HoldingActions.GoHq);
        }

        // ------------------------------------------------------------------------------------------------- Companies

        private TableSpec Companies(InfoBox box, ref string selected)
        {
            HoldingFacts f = _facts;
            HoldingSubFacts picked = null;
            for (int i = 0; i < f.SubList.Count; i++)
            {
                HoldingSubFacts s = f.SubList[i];
                TableRow row = Row(s.Place, true);
                row.Set(0, s.Name);
                row.Set(1, HoldingView.CultureWord(s.Culture, HoldingText.Words));
                row.Set(2, s.Company);
                row.Set(3, HoldingView.PoolWord(s, HoldingText.Words), s.Pending >= 0 ? CellTone.Yellow : CellTone.Plain);
                row.Set(4, Money(s.Takings30), s.Takings30);
                row.Set(5, Money(s.Result), s.Result, s.Result < 0 ? CellTone.Red : CellTone.Plain);
                row.Set(6, HoldingView.StatusWord(f, s, HoldingText.Words), Tone(HoldingView.StatusTone(f, s)));
                if (row.Id == _pick)
                {
                    selected = row.Id;
                    picked = s;
                }
            }
            if (f.SubList.Count == 0)
            {
                Say("none", HoldingText.T(f.Signed ? "reallife_hold_row_no_subs" : "reallife_hold_row_not_signed"));
            }
            if (picked != null)
            {
                WriteSub(box, f, picked);
            }
            else
            {
                box.Title(HoldingText.T("reallife_hold_tab_companies"));
                box.Note(HoldingText.T(f.Signed ? "reallife_hold_companies_intro" : "reallife_hold_companies_unsigned", "days", HoldingCatalogue.UnlockDays.ToString()));
                if (f.Signed)
                {
                    box.Note(HoldingText.T("reallife_hold_companies_pool", "rest", HoldingCatalogue.PoolRestDays.ToString()));
                }
            }
            return HoldingTables.Companies;
        }

        private void WriteSub(InfoBox box, HoldingFacts f, HoldingSubFacts s)
        {
            box.Title(s.Name);
            box.Subtitle(HoldingText.T("reallife_hold_sub_of", "culture", HoldingView.CultureWord(s.Culture, HoldingText.Words), "company", s.Company));
            box.Chip(HoldingView.StatusWord(f, s, HoldingText.Words), Tone(HoldingView.StatusTone(f, s)));
            box.RowWords(HoldingText.T("reallife_hold_row_pool_state"), HoldingView.PoolWord(s, HoldingText.Words));
            box.RowWords(HoldingText.T("reallife_hold_col_takings"), Money(s.Takings30));
            box.RowWords(HoldingText.T("reallife_hold_sub_profit", "days", HoldingCatalogue.PoolWindow.ToString()), Money(s.Profit30), s.Profit30 < 0 ? CellTone.Red : CellTone.Plain);
            box.RowWords(HoldingText.T("reallife_hold_col_result"), s.HasBooks ? Money(s.Result) : HoldingText.T("reallife_hold_no_books"), s.Result < 0 ? CellTone.Red : CellTone.Plain);
            box.RowWords(HoldingText.T("reallife_hold_sub_joined"), HoldingText.Day(s.Joined));
            if (s.RestLeft > 0)
            {
                box.RowWords(HoldingText.T("reallife_hold_sub_rest"), HoldingText.T("reallife_hold_days_left", "days", s.RestLeft.ToString()));
            }
            box.Note(HoldingView.PoolAbout(f, s, HoldingText.Words));
            Transform buttons = box.ButtonRow();
            string place = s.Place, name = s.Name;
            if (f.Signed && f.State == GroupState.Seated && !f.InSession)
            {
                bool wantIn = s.Pending >= 0 ? s.Pending == 1 : !s.InPool;
                bool cancel = s.Pending >= 0;
                InfoBox.Button(buttons, wantIn ? InfoBox.Positive : InfoBox.Negative, cancel ? "reallife_hold_pool_cancel" : wantIn ? "reallife_hold_pool_in_button" : "reallife_hold_pool_out_button",
                    () => HoldingActions.Pool(place, wantIn));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_go_business", () => HoldingActions.Go(place, name));
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_back", ClosePick);
        }

        // ------------------------------------------------------------------------------------------------- Deals

        private TableSpec Deals(InfoBox box, ref string selected)
        {
            HoldingFacts f = _facts;
            HoldingTarget picked = null;
            TableRow slot = Row("slot", true);
            if (f.HasDraft)
            {
                slot.Set(0, HoldingText.T("reallife_hold_row_tray"), CellTone.Yellow);
                slot.Set(1, HoldingView.DraftWhat(f, HoldingText.Words));
                slot.Set(2, Money(f.DraftPrice));
            }
            else
            {
                slot.Set(0, HoldingText.T("reallife_hold_row_tray"));
                slot.Set(1, HoldingText.T("reallife_hold_tray_empty"));
            }
            bool slotPicked = _pick == null || _pick == "slot";
            if (slot.Id == _pick || _pick == null)
            {
                selected = slot.Id;
            }
            for (int i = 0; i < f.Targets.Count; i++)
            {
                HoldingTarget t = f.Targets[i];
                TableRow row = Row("t:" + t.Key, true);
                row.Set(0, t.Name);
                row.Set(1, t.Detail);
                row.Set(2, Money(t.Price));
                if (row.Id == _pick)
                {
                    selected = row.Id;
                    picked = t;
                    slotPicked = false;
                }
            }
            if (picked != null)
            {
                WriteTarget(box, f, picked);
            }
            else
            {
                WriteSlot(box, f);
            }
            return HoldingTables.Deals;
        }

        private void WriteSlot(InfoBox box, HoldingFacts f)
        {
            box.Title(HoldingText.T("reallife_hold_row_tray"));
            Transform buttons;
            if (!f.HasDraft)
            {
                box.Note(HoldingText.T("reallife_hold_deals_empty"));
                box.Note(HoldingText.T(f.Signed ? "reallife_hold_deals_signed" : "reallife_hold_deals_unsigned"));
                if (f.CanDraft && !f.InSession)
                {
                    buttons = box.ButtonRow();
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_hold_draft_button", HoldingActions.Draft);
                }
                return;
            }
            box.Line(HoldingView.DraftWhat(f, HoldingText.Words), CellTone.Plain);
            box.Section("reallife_hold_sec_price");
            if (f.DraftKind == DraftKind.Incorporate)
            {
                box.RowWords(HoldingText.T("reallife_hold_price_register"), Money(f.DraftPrice));
                box.RowWords(HoldingText.T("reallife_hold_price_hall"), Money(HoldingRules.TownHallFee(Math.Max(f.DraftPrice, f.Fee))));
            }
            else if (f.DraftKind == DraftKind.Reseat)
            {
                box.RowWords(HoldingText.T("reallife_hold_price_reseat"), Money(f.DraftPrice));
                box.RowWords(HoldingText.T("reallife_hold_price_hall"), Money(HoldingRules.TownHallFee(f.Fee)));
            }
            else
            {
                box.RowWords(HoldingText.T("reallife_hold_price_deal"), Money(f.DraftPrice));
            }
            box.RowWords(HoldingText.T("reallife_hold_row_quote"), HoldingView.QuoteWord(f, HoldingText.Words));
            string why = HoldingView.WhyWord(f, HoldingText.Words);
            if (why != null)
            {
                box.Line(why, CellTone.Yellow);
            }
            else
            {
                box.Line(HoldingText.T("reallife_hold_deals_ready"), CellTone.Green);
            }
            box.Note(HoldingText.T("reallife_hold_deals_sign"));
            buttons = box.ButtonRow();
            InfoBox.Button(buttons, InfoBox.Positive, "reallife_hold_go_hq", HoldingActions.GoHq);
            InfoBox.Button(buttons, InfoBox.Negative, "reallife_hold_discard", HoldingActions.Discard);
        }

        private void WriteTarget(InfoBox box, HoldingFacts f, HoldingTarget t)
        {
            box.Title(t.Name);
            box.Line(t.Detail, CellTone.Plain);
            box.RowWords(HoldingText.T("reallife_hold_price_deal"), Money(t.Price));
            if (t.Blocked && t.Why.Length > 0)
            {
                box.Line(t.Why, CellTone.Yellow);
            }
            Transform buttons = box.ButtonRow();
            HoldingTarget target = t;
            if (!t.Blocked && f.Signed && f.State == GroupState.Seated && !f.InSession)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_hold_draft_deal", () => HoldingActions.DraftTarget(target));
            }
            if (t.Where.Length > 0)
            {
                string where = t.Where, name = t.Name;
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_go_business", () => HoldingActions.Go(where, name));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_back", ClosePick);
        }

        // ------------------------------------------------------------------------------------------------- Log

        private TableSpec Log(InfoBox box)
        {
            HoldingFacts f = _facts;
            for (int i = 0; i < f.LogList.Count; i++)
            {
                TableRow row = Row("log" + i, false);
                row.Set(0, HoldingText.Day(f.LogList[i].Day));
                row.Set(1, HoldingText.Log(f.LogList[i]));
            }
            box.Title(HoldingText.T("reallife_hold_tab_log"));
            box.Note(HoldingText.T("reallife_hold_log_intro", "n", HoldingCatalogue.LogMost.ToString()));
            return HoldingTables.Log;
        }
    }
}
