using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UnityEngine;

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
            if (!f.Founding)
            {
                HoldingView.Group(f, HoldingText.Words, Money, _lines);
            }
            else
            {
                HoldingView.Requirements(f, HoldingText.Words, Money, _lines);
            }
            Lines(_lines);
            box.Title(HoldingText.T(f.Founding ? "reallife_hold_ov_title" : "reallife_hold_ov_title_signed"));
            if (f.InSession)
            {
                box.Line(HoldingText.T("reallife_hold_why_session"), CellTone.Yellow);
            }
            else if (f.NoDesks)
            {
                box.Line(HoldingText.T("reallife_hold_why_desks"), CellTone.Yellow);
            }
            Transform buttons;
            if (f.Founding)
            {
                if (f.Signed)
                {
                    box.Line(HoldingText.T("reallife_hold_ov_dissolved"), CellTone.Red);   // dissolved: no new seat was found in time; it can be signed again
                }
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
            box.Note(HoldingView.CaptureNote(f, HoldingText.Words));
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
            if (f.PartnersFor > 0)
            {
                return Partners(box, ref selected);
            }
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
            WriteCompany(box, f, s);
            Transform buttons = box.ButtonRow();
            string place = s.Place, name = s.Name;
            if (f.Signed && f.State == GroupState.Seated && !f.InSession)
            {
                bool wantIn = HoldingView.PoolAsks(s.Pending, s.InPool);
                bool cancel = s.Pending >= 0;
                InfoBox.Button(buttons, wantIn ? InfoBox.Positive : InfoBox.Negative, cancel ? "reallife_hold_pool_cancel" : wantIn ? "reallife_hold_pool_in_button" : "reallife_hold_pool_out_button",
                    () => HoldingActions.Pool(place, wantIn));
                int entity = s.Entity;
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_merge_button", () => StartPartners(entity));
                if (s.Members > 1)
                {
                    InfoBox.Button(buttons, InfoBox.Negative, "reallife_hold_demerge_button", () => HoldingActions.DraftDemerge(entity));
                }
            }
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_go_business", () => HoldingActions.Go(place, name));
            InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_back", ClosePick);
        }

        // What a business's company is: its members, its value, what a merger has set running, and what splitting it would cost.
        private void WriteCompany(InfoBox box, HoldingFacts f, HoldingSubFacts s)
        {
            if (!f.Signed)
            {
                return;
            }
            box.Section("reallife_hold_sec_company");
            box.RowWords(HoldingText.T("reallife_hold_col_company"), s.Company);
            box.RowWords(HoldingText.T("reallife_hold_company_value"), Money(s.CompanyValue));
            if (s.Members > 1)
            {
                box.RowWords(HoldingText.T("reallife_hold_company_members"), s.MembersText);
                string clash = HoldingView.ClashWord(s, HoldingText.Words);
                if (clash != null)
                {
                    box.RowWords(HoldingText.T("reallife_hold_company_clash"), clash, CellTone.Yellow);
                }
                if (s.IntegrationLeft > 0)
                {
                    box.RowWords(HoldingText.T("reallife_hold_company_integration"),
                        HoldingText.T("reallife_hold_company_integration_value", "daily", Money(s.IntegrationDay), "days", s.IntegrationLeft.ToString()));
                }
                string why = HoldingView.DemergeWhyWord(s, HoldingText.Words);
                box.Note(why ?? HoldingText.T("reallife_hold_demerge_about", "fee", Money(s.DemergeFee), "rest", HoldingCatalogue.DemergeRestDays.ToString()));
            }
            if (s.Rest > 0)
            {
                box.RowWords(HoldingText.T("reallife_hold_company_rest"), HoldingText.T("reallife_hold_days_left", "days", s.Rest.ToString()));
            }
            box.Note(HoldingText.T("reallife_hold_merge_about", "most", HoldingCatalogue.EntityMost.ToString()));
        }

        // The companies a chosen company could merge with, and the page of the one picked.
        private TableSpec Partners(InfoBox box, ref string selected)
        {
            HoldingFacts f = _facts;
            HoldingPartner picked = null;
            for (int i = 0; i < f.Partners.Count; i++)
            {
                HoldingPartner p = f.Partners[i];
                TableRow row = Row("p:" + p.Entity, true);
                row.Set(0, p.Name);
                row.Set(1, p.Culture);
                row.Set(2, p.Distance.ToString(), p.Distance);
                row.Set(3, Money(p.Fee), p.Fee);
                row.Set(4, p.Why == MergeWhy.Ok ? HoldingText.T("reallife_hold_partner_ok") : HoldingText.T("reallife_hold_partner_no"), p.Why == MergeWhy.Ok ? CellTone.Green : CellTone.Yellow);
                if (row.Id == _pick)
                {
                    selected = row.Id;
                    picked = p;
                }
            }
            if (f.Partners.Count == 0)
            {
                Say("none", HoldingText.T("reallife_hold_empty_partners"));
            }
            if (picked != null)
            {
                box.Title(HoldingText.T("reallife_hold_merge_title", "name", picked.Name));
                box.Line(HoldingView.PartnerLine(picked, HoldingText.Words, Money), CellTone.Plain);
                box.Section("reallife_hold_sec_price");
                box.RowWords(HoldingText.T("reallife_hold_price_merge"), Money(picked.Fee));
                box.RowWords(HoldingText.T("reallife_hold_price_integration"), HoldingText.T("reallife_hold_price_integration_value", "total", Money(picked.Integration),
                    "daily", Money(picked.Daily), "days", HoldingCatalogue.IntegrationDays.ToString()));
                box.RowWords(HoldingText.T("reallife_hold_price_hall"), Money(HoldingRules.TownHallFee(picked.Fee)));
                box.RowWords(HoldingText.T("reallife_hold_price_saving"), Money(picked.Saved));
                string why = HoldingView.MergeWhyWord(picked, HoldingText.Words);
                box.Line(why ?? HoldingText.T("reallife_hold_merge_ready"), why != null ? CellTone.Yellow : CellTone.Green);
                box.Note(HoldingText.T("reallife_hold_merge_clash_note", "sign", HoldingCatalogue.ClashSign.ToString(), "monday", HoldingCatalogue.ClashMonday.ToString()));
                string boards = BoardView.PartnerWord(picked, HoldingText.Words);
                if (boards != null)
                {
                    // a firm's investors refuse the plain merger: the two boards can talk instead, or the reason they cannot
                    box.Line(boards, picked.Board == BoardWhy.Ok ? CellTone.Green : CellTone.Yellow);
                }
                Transform buttons = box.ButtonRow();
                int a = f.PartnersFor, b = picked.Entity;
                if (picked.Why == MergeWhy.Ok)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_hold_merge_draft", () => HoldingActions.DraftMerge(a, b));
                }
                else if (boards != null && picked.Board == BoardWhy.Ok && !f.InSession)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_board_open_button", () => OpenTalks(a, b));
                }
                if (picked.Place.Length > 0)
                {
                    string where = picked.Place, name = picked.Name;
                    InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_go_business", () => HoldingActions.Go(where, name));
                }
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_back", ClosePick);
            }
            else
            {
                box.Title(HoldingText.T("reallife_hold_merge_list_title"));
                box.Note(HoldingText.T("reallife_hold_merge_list_intro", "value", Money(f.CompanyNow)));
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_hold_back", StopPartners);
            }
            return HoldingTables.Partners;
        }

        // ------------------------------------------------------------------------------------------------- Synergies

        private TableSpec Synergies(InfoBox box)
        {
            HoldingFacts f = _facts;
            for (int i = 0; i < f.Synergies.Count; i++)
            {
                HoldingSynergyFacts s = f.Synergies[i];
                TableRow row = Row("syn" + i, false);
                row.Set(0, HoldingText.T(HoldingView.SynergyKeys[Math.Max(0, Math.Min(HoldingView.SynergyKeys.Length - 1, s.Kind))]), s.Active ? CellTone.Green : CellTone.Plain);
                row.Set(1, HoldingView.SynergyNow(s, HoldingText.Words));
                row.Set(2, HoldingView.SynergySaved(s, HoldingText.Words, Money));
            }
            if (f.Synergies.Count == 0)
            {
                Say("none", HoldingText.T(f.Signed ? "reallife_hold_syn_not_seated" : "reallife_hold_syn_unsigned"));
            }
            box.Title(HoldingText.T("reallife_hold_tab_synergies"));
            box.Note(HoldingText.T("reallife_hold_syn_intro"));
            box.Line(HoldingView.CaptureLowered(f, HoldingText.Words), f.Capture < 1000 ? CellTone.Yellow : CellTone.Plain);
            box.Note(HoldingText.T("reallife_hold_syn_linked", "n", f.Linked.ToString()));
            return HoldingTables.Synergies;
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
            HoldingHeldFacts heldPick = null;
            for (int i = 0; i < f.HeldList.Count; i++)
            {
                HoldingHeldFacts h = f.HeldList[i];
                TableRow row = Row("h:" + h.Id, true);
                row.Set(0, h.Name);
                row.Set(1, HoldingText.T("reallife_hold_held_row"));
                row.Set(2, Money(h.Paid));
                if (row.Id == _pick)
                {
                    selected = row.Id;
                    heldPick = h;
                    slotPicked = false;
                    picked = null;
                }
            }
            if (heldPick != null)
            {
                WriteHeld(box, heldPick);
            }
            else if (picked != null)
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
                box.Note(HoldingText.T(f.Founding ? "reallife_hold_deals_unsigned" : "reallife_hold_deals_signed"));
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
            else if (f.DraftKind == DraftKind.Merge)
            {
                box.RowWords(HoldingText.T("reallife_hold_price_merge"), Money(f.DraftPrice));
                box.RowWords(HoldingText.T("reallife_hold_price_hall"), Money(HoldingRules.TownHallFee(f.DraftPrice)));
                box.Note(HoldingText.T("reallife_hold_merge_clash_note", "sign", HoldingCatalogue.ClashSign.ToString(), "monday", HoldingCatalogue.ClashMonday.ToString()));
            }
            else if (f.DraftKind == DraftKind.Demerge)
            {
                box.RowWords(HoldingText.T("reallife_hold_price_demerge"), Money(f.DraftPrice));
                box.RowWords(HoldingText.T("reallife_hold_price_hall"), Money(HoldingRules.TownHallFee(f.DraftPrice)));
                box.Note(HoldingText.T("reallife_hold_demerge_about", "fee", Money(f.DraftPrice), "rest", HoldingCatalogue.DemergeRestDays.ToString()));
            }
            else if (f.DraftKind == DraftKind.BuyBusiness || f.DraftKind == DraftKind.BuyStartup)
            {
                var lines = new List<HoldingLine>(6);
                HoldingView.PurchaseLines(f, HoldingText.Words, Money, lines);
                for (int i = 0; i < lines.Count; i++)
                {
                    box.RowWords(lines[i].Label, lines[i].Value);
                }
                WriteJoin(box, f);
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
            if (t.Kind == (int)DraftKind.BuyBusiness || t.Kind == (int)DraftKind.BuyStartup)
            {
                var lines = new List<HoldingLine>(10);
                HoldingView.TargetLines(t, HoldingText.Words, Money, lines);
                for (int i = 0; i < lines.Count; i++)
                {
                    box.RowWords(lines[i].Label, lines[i].Value);
                }
                box.Note(HoldingText.T(t.Kind == (int)DraftKind.BuyBusiness ? "reallife_hold_target_note_business" : "reallife_hold_target_note_startup"));
            }
            else
            {
                box.RowWords(HoldingText.T("reallife_hold_price_deal"), Money(t.Price));
            }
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

        // How the purchase on the paper joins the group: the choice now, what it does, the companies it could be merged into, and the button that changes it.
        private void WriteJoin(InfoBox box, HoldingFacts f)
        {
            box.Section("reallife_hold_sec_join");
            box.RowWords(HoldingText.T("reallife_hold_join_row"), HoldingView.JoinWord(f, HoldingText.Words));
            box.Note(HoldingView.JoinNote(f, HoldingText.Words, Money));
            for (int i = 0; i < f.Joins.Count; i++)
            {
                if (f.Joins[i].Kind == 1)
                {
                    box.Line(HoldingView.JoinChoiceWord(f.Joins[i], HoldingText.Words, Money), f.Joins[i].Why == MergeWhy.Ok ? CellTone.Plain : CellTone.Yellow);
                }
            }
            if (f.Joins.Count > 1 && !f.InSession)
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_hold_join_change", HoldingActions.CycleJoin);
            }
        }

        private void WriteHeld(InfoBox box, HoldingHeldFacts h)
        {
            box.Title(h.Name);
            box.Line(HoldingView.HeldLine(h, HoldingText.Words, Money), h.Gone ? CellTone.Yellow : CellTone.Plain);
            box.Note(HoldingText.T("reallife_hold_held_note", "days", HoldingCatalogue.HeldDividendDays.ToString(), "percent", HoldingView.Percent(HoldingCatalogue.HeldMarginMille)));
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_hold_back", ClosePick);
        }

        // ------------------------------------------------------------------------------------------------- Boards

        private readonly List<BoardBlock> _blocks = new List<BoardBlock>(24);
        private readonly List<BoardButton> _buttons = new List<BoardButton>(10);

        private void Put(InfoBox box)
        {
            for (int i = 0; i < _blocks.Count; i++)
            {
                BoardBlock k = _blocks[i];
                if (k.Kind == BoardBlockKind.Section)
                {
                    box.SectionWords(k.Label);
                }
                else if (k.Kind == BoardBlockKind.Row)
                {
                    box.RowWords(k.Label, k.Value, Tone(k.Tone));
                }
                else if (k.Tone == HoldingTone.Plain)
                {
                    box.Note(k.Label);
                }
                else
                {
                    box.Line(k.Label, Tone(k.Tone));
                }
            }
            _blocks.Clear();
        }

        // The boards' talks. None stand: the table lists the pairs of companies whose boards could talk, and the box says how the talks go or, for the pair picked, what opening
        // them does or why they cannot. Talks stand: the table lists every body of owners with its share and worth before and after; the box has the terms, what the merger costs,
        // what comes next and the buttons, or for the body picked what it gets, what it says and what the player can do about it.
        private TableSpec Boards(InfoBox box, ref string selected)
        {
            HoldingFacts f = _facts;
            BoardFacts b = f.Boards;
            if (!b.Stand)
            {
                return Pairs(box, f, b, ref selected);
            }
            BoardOwnerFacts picked = null;
            for (int i = 0; i < b.Owners.Count; i++)
            {
                BoardOwnerFacts o = b.Owners[i];
                TableRow row = Row("o:" + o.Kind + ":" + o.Who, true);
                row.Set(0, BoardView.OwnerName(o.Kind, o.Name, HoldingText.Words));
                row.Set(1, BoardView.ShareChange(o, HoldingText.Words));
                row.Set(2, BoardView.WorthChange(o, HoldingText.Words, Money));
                row.Set(3, BoardView.RoleWord(o, HoldingText.Words), Tone(BoardView.OwnerTone(o)));
                if (row.Id == _pick)
                {
                    selected = row.Id;
                    picked = o;
                }
            }
            if (b.Owners.Count == 0)
            {
                Say("none", BoardView.WhyWord(b.Why != BoardWhy.Ok ? b.Why : BoardRules.PlanWhy(b.Plan), b.Rest, HoldingText.Words));
            }
            if (picked != null)
            {
                box.Title(BoardView.OwnerName(picked.Kind, picked.Name, HoldingText.Words));
                BoardView.Owner(picked, HoldingText.Words, Money, _blocks);
                Put(box);
                BackButton(box);
                return HoldingTables.Owners;
            }
            box.Title(HoldingText.T("reallife_hold_merge_names", "a", b.NameA, "b", b.NameB));
            if (f.InSession)
            {
                box.Line(HoldingText.T("reallife_hold_why_session"), CellTone.Yellow);
            }
            _buttons.Clear();
            if (!f.InSession)
            {
                BoardView.Buttons(b, _buttons);
            }
            BoardView.Next(b, HoldingText.Words, HoldingText.Day, _blocks);
            Put(box);
            BoardButtons(box, false, null);
            BoardView.Terms(b, HoldingText.Words, Money, _blocks);
            Put(box);
            BoardButtons(box, true, HoldingText.T("reallife_board_sec_change"));
            BoardView.Owners(b, HoldingText.Words, Money, _blocks, false);
            Put(box);
            return HoldingTables.Owners;
        }

        // The page's buttons of one group in a row of their own: the ones that change a term under a heading, or the others (the way to the desk or the vote, and the way out).
        // A button that cannot be pressed now is left out: the reason is said under "What comes next".
        private void BoardButtons(InfoBox box, bool terms, string heading)
        {
            Transform row = null;
            for (int i = 0; i < _buttons.Count; i++)
            {
                BoardButton k = _buttons[i];
                if (k.Disabled || (k.Weight == 1) != terms)
                {
                    continue;
                }
                if (row == null)
                {
                    if (heading != null)
                    {
                        box.SectionWords(heading);
                    }
                    row = box.ButtonRow();
                }
                int id = k.Id;
                InfoBox.Button(row, k.Weight == 0 ? InfoBox.Positive : k.Weight == 2 ? InfoBox.Negative : InfoBox.Additional, k.Key, () => BoardActions.Press(id));
            }
        }

        private TableSpec Pairs(InfoBox box, HoldingFacts f, BoardFacts b, ref string selected)
        {
            BoardPairFacts picked = null;
            string off = !f.Signed ? HoldingText.T("reallife_hold_row_not_signed") : BoardView.PairsOff(b, HoldingText.Words);
            for (int i = 0; off == null && i < b.Pairs.Count; i++)
            {
                BoardPairFacts p = b.Pairs[i];
                TableRow row = Row("b:" + p.A + ":" + p.B, true);
                row.Set(0, BoardView.PairName(p, HoldingText.Words));
                row.Set(1, BoardView.PairState(p, HoldingText.Words), p.Why == BoardWhy.Ok ? CellTone.Green : CellTone.Yellow);
                if (row.Id == _pick)
                {
                    selected = row.Id;
                    picked = p;
                }
            }
            if (off != null)
            {
                Say("none", off);
            }
            if (picked != null)
            {
                box.Title(BoardView.PairName(picked, HoldingText.Words));
                box.Line(BoardView.PairSays(picked, HoldingText.Words), picked.Why == BoardWhy.Ok ? CellTone.Green : CellTone.Yellow);
                Transform buttons = box.ButtonRow();
                int x = picked.A, y = picked.B;
                if (picked.Why == BoardWhy.Ok && !f.InSession)
                {
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_board_open_button", () => OpenTalks(x, y));
                }
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_hold_back", ClosePick);
                return HoldingTables.Pairs;
            }
            box.Title(HoldingText.T("reallife_board_tab"));
            BoardView.About(HoldingText.Words, _blocks);
            Put(box);
            return HoldingTables.Pairs;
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
