using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.Holding;

namespace RealLifeOverhaul.Ui
{
    /// <summary>What the Group pages do in the game: each is the same call the old app's button makes, so a page can only reach what the rules allow.</summary>
    public interface IHoldingActions
    {
        /// <summary>Drafts the incorporation (asks first when a paper is in the tray).</summary>
        void Draft();

        /// <summary>Drafts a new seat for an unseated group.</summary>
        void Reseat();

        /// <summary>Takes the paper out of the tray (asks first).</summary>
        void Discard();

        /// <summary>Asks a subsidiary to switch into the pool or out of it.</summary>
        void Pool(string place, bool on);

        /// <summary>Sets the destination marker on a building.</summary>
        void Go(string place, string name);

        /// <summary>Sets the destination marker on the HQ where the paper is signed.</summary>
        void GoHq();

        /// <summary>Drafts a deal another feature listed on the Deals page.</summary>
        void DraftTarget(HoldingTarget target);
    }

    /// <summary>
    /// The Group pages on the kit: the overview with the requirements or the group's figures, the companies, the deals and the paper in the tray, and the log. A page shows only what the
    /// rules allow, and every number comes from <see cref="HoldingFacts"/>, which the director fills from the state and the game; the lines are the old app's own
    /// (<see cref="HoldingView"/>). Game-free. COST: nothing per frame; a page is written when the director's revision moves or on a press.
    /// </summary>
    public static class HoldingPages
    {
        public const int TabOverview = 0, TabCompanies = 1, TabDeals = 2, TabLog = 3;
        public const string SubKey = "s:", DealKey = "d:";

        public static void Fill(VentModel m, VentView v, HoldingFacts f, IHoldingActions act, VentWords w)
        {
            HoldingWords hw = (key, pairs) => w.F(key, key, pairs);
            m.Title = w.T("reallife_hold_app", "reallife_hold_app");
            m.Icon = UiIcon.Layout;
            m.Prompts = VenPages.Prompts(w);
            var runs = new VentRuns();
            m.Nav = new[]
            {
                new UiNavEntry { Icon = UiIcon.Grid, Label = T(w, "reallife_hold_tab_overview"), Count = f.Ready && f.Signed && f.BoardDue ? "1" : null },
                new UiNavEntry { Icon = UiIcon.Building, Label = T(w, "reallife_hold_tab_companies"), Count = f.SubList.Count > 0 ? f.SubList.Count.ToString() : null },
                new UiNavEntry { Icon = UiIcon.Handshake, Label = T(w, "reallife_hold_tab_deals"), Count = f.Ready && f.HasDraft ? "1" : null },
                new UiNavEntry { Icon = UiIcon.Receipt, Label = T(w, "reallife_hold_tab_log") }
            };
            m.Tab = Math.Max(0, Math.Min(3, v.Tab));
            if (!f.Ready)
            {
                m.Shape = VentShape.Off;
                m.OffTitle = T(w, "reallife_hold_off_title");
                m.OffBody = T(w, f.OffKey.Length > 0 ? f.OffKey : "reallife_hold_off_waiting");
                m.Runs = runs.ToArray();
                return;
            }
            m.HeroFigures = f.Signed
                ? new[]
                {
                    new UiFigureModel { Label = w.F("reallife_hold_row_pool", "reallife_hold_row_pool", "days", HoldingCatalogue.PoolWindow.ToString()), Value = w.Money(f.Pool30) },
                    new UiFigureModel { Label = T(w, "reallife_hold_row_companies"), Value = f.Companies.ToString() },
                    new UiFigureModel { Label = T(w, "reallife_hold_row_head"), Value = w.Money(f.HeadDay) }
                }
                : new[]
                {
                    new UiFigureModel
                    {
                        Label = T(w, "reallife_hold_req_shops"),
                        Value = w.F("reallife_hold_of", "reallife_hold_of", "have", f.ShopsNow.ToString(), "need", HoldingCatalogue.UnlockShops.ToString())
                    },
                    new UiFigureModel { Label = w.F("reallife_hold_req_takings", "reallife_hold_req_takings", "days", HoldingCatalogue.UnlockDays.ToString()), Value = w.Money(f.TakingsNow) },
                    new UiFigureModel { Label = T(w, "reallife_hold_row_fee"), Value = w.Money(f.Fee) }
                };
            switch (m.Tab)
            {
                case TabCompanies: Companies(m, v, f, act, w, hw, runs); break;
                case TabDeals: Deals(m, v, f, act, w, hw, runs); break;
                case TabLog: Log(m, f, w, hw); break;
                default: Overview(m, f, act, w, hw, runs); break;
            }
            m.Runs = runs.ToArray();
        }

        private static string T(VentWords w, string key) => w.T(key, key);

        private static UiRole Ink(HoldingTone tone) => tone == HoldingTone.Good ? UiRole.Ok : tone == HoldingTone.Warn || tone == HoldingTone.Bad ? UiRole.Warn : UiRole.Text;

        private static UiActionModel Button(VentWords w, string key, UiButtonKind kind, UiIcon icon, int run, bool disabled = false, bool alt = false)
        {
            return new UiActionModel { Label = T(w, key), Kind = kind, Icon = icon, Disabled = disabled, Key = alt ? UiAction.Alt : UiAction.Move, Arg = run };
        }

        // ------------------------------------------------------------------------------------------------- Overview

        private static void Overview(VentModel m, HoldingFacts f, IHoldingActions act, VentWords w, HoldingWords hw, VentRuns runs)
        {
            var left = new List<VentBlock>(14);
            var right = new List<VentBlock>(8);
            var lines = new List<HoldingLine>(14);
            left.Add(VentBlock.Section(T(w, f.Signed ? "reallife_hold_ov_title_signed" : "reallife_hold_ov_title")));
            if (f.Signed)
            {
                HoldingView.Group(f, hw, w.Money, lines);
            }
            else
            {
                HoldingView.Requirements(f, hw, w.Money, lines);
            }
            for (int i = 0; i < lines.Count; i++)
            {
                HoldingLine l = lines[i];
                left.Add(l.Check ? VentBlock.Check(l.Label + ": " + l.Value, l.Met) : VentBlock.Row(l.Label, l.Value, Ink(l.Tone)));
            }
            if (f.InSession)
            {
                right.Add(VentBlock.Note(T(w, "reallife_hold_why_session"), UiRole.Warn));
            }
            right.Add(VentBlock.Section(T(w, "reallife_hold_sec_how")));
            var actions = new List<UiActionModel>(3);
            if (!f.Signed)
            {
                right.Add(VentBlock.Note(T(w, "reallife_hold_ov_intro")));
                right.Add(VentBlock.Note(T(w, "reallife_hold_ov_ledger")));
                right.Add(VentBlock.Note(w.F("reallife_hold_ov_where", "reallife_hold_ov_where", "fee", w.Money(f.Fee))));
                if (f.HasDraft)
                {
                    right.Add(VentBlock.Note(w.F("reallife_hold_ov_waiting", "reallife_hold_ov_waiting", "what", HoldingView.DraftWhat(f, hw)), UiRole.Warn));
                }
                if (f.HasHq)
                {
                    actions.Add(Button(w, "reallife_hold_go_hq", UiButtonKind.Secondary, UiIcon.MapPin, runs.Add(() => { act.GoHq(); return true; })));
                }
                if (f.CanDraft || (f.Unlock.All && f.HasDraft))
                {
                    actions.Add(Button(w, f.CanDraft ? "reallife_hold_draft_button" : "reallife_hold_draft_again", UiButtonKind.Primary, UiIcon.Receipt,
                        runs.Add(() => { act.Draft(); return true; }), f.InSession, true));
                }
            }
            else
            {
                right.Add(VentBlock.Note(T(w, "reallife_hold_ov_ledger")));
                right.Add(VentBlock.Note(HoldingView.CaptureNote(f, hw)));
                if (f.State == GroupState.Unseated)
                {
                    right.Add(VentBlock.Note(w.F("reallife_hold_ov_unseated", "reallife_hold_ov_unseated", "days", f.UnseatLeft.ToString()), UiRole.Warn));
                }
                else if (f.Strained)
                {
                    right.Add(VentBlock.Note(w.F("reallife_hold_ov_strained", "reallife_hold_ov_strained", "days", HoldingCatalogue.StrainOutDays.ToString()), UiRole.Warn));
                }
                else if (f.HeadUnpaid > 0)
                {
                    right.Add(VentBlock.Note(w.F("reallife_hold_ov_unpaid", "reallife_hold_ov_unpaid", "days", f.HeadUnpaid.ToString(), "most", HoldingCatalogue.HeadUnpaidDays.ToString()),
                        UiRole.Warn));
                }
                if (f.HasDraft)
                {
                    right.Add(VentBlock.Note(w.F("reallife_hold_ov_waiting", "reallife_hold_ov_waiting", "what", HoldingView.DraftWhat(f, hw)), UiRole.Warn));
                }
                actions.Add(Button(w, "reallife_hold_go_hq", UiButtonKind.Secondary, UiIcon.MapPin, runs.Add(() => { act.GoHq(); return true; })));
                if (f.State == GroupState.Unseated && !f.HasDraft)
                {
                    actions.Add(Button(w, "reallife_hold_reseat_button", UiButtonKind.Primary, UiIcon.Receipt, runs.Add(() => { act.Reseat(); return true; }), false, true));
                }
            }
            if (actions.Count > 0)
            {
                right.Add(VentBlock.Buttons(actions.ToArray()));
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // ------------------------------------------------------------------------------------------------- Companies

        private static void Companies(VentModel m, VentView v, HoldingFacts f, IHoldingActions act, VentWords w, HoldingWords hw, VentRuns runs)
        {
            var left = new List<VentBlock>(4);
            var right = new List<VentBlock>(14);
            left.Add(VentBlock.Section(T(w, "reallife_hold_tab_companies")));
            HoldingSubFacts picked = null;
            var items = new VentItem[f.SubList.Count];
            for (int i = 0; i < items.Length; i++)
            {
                HoldingSubFacts s = f.SubList[i];
                string key = SubKey + s.Place;
                picked = v.Pick == key ? s : picked;
                items[i] = new VentItem
                {
                    Icon = UiIcon.Building, Title = s.Name, Sub = w.F("reallife_hold_item_sub", "reallife_hold_item_sub", "culture", HoldingView.CultureWord(s.Culture, hw), "company", s.Company),
                    Chip = HoldingView.StatusWord(f, s, hw), ChipTone = s.InPool ? (f.Strained ? UiRole.Warn : s.Covered ? UiRole.Ok : UiRole.None) : UiRole.None,
                    Amount = w.Money(s.Takings30), AmountInk = s.Result < 0 ? UiRole.Warn : UiRole.None, Run = runs.Add(() => { v.Pick = key; return true; })
                };
            }
            if (items.Length == 0)
            {
                left.Add(VentBlock.Note(T(w, f.Signed ? "reallife_hold_row_no_subs" : "reallife_hold_row_not_signed")));
            }
            else
            {
                left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
            }
            if (picked == null && items.Length > 0)
            {
                picked = f.SubList[0];
            }
            if (picked == null)
            {
                right.Add(VentBlock.Section(T(w, "reallife_hold_sec_how")));
                string introKey = f.Signed ? "reallife_hold_companies_intro" : "reallife_hold_companies_unsigned";
                right.Add(VentBlock.Note(w.F(introKey, introKey,
                    "days", HoldingCatalogue.UnlockDays.ToString())));
            }
            else
            {
                HoldingSubFacts s = picked;
                right.Add(VentBlock.Section(s.Name));
                right.Add(VentBlock.Row(T(w, "reallife_hold_row_pool_state"), HoldingView.PoolWord(s, hw), s.Pending >= 0 ? UiRole.Warn : UiRole.Text));
                right.Add(VentBlock.Row(T(w, "reallife_hold_col_company"), s.Company));
                right.Add(VentBlock.Row(T(w, "reallife_hold_col_culture"), HoldingView.CultureWord(s.Culture, hw)));
                right.Add(VentBlock.Row(T(w, "reallife_hold_col_takings"), w.Money(s.Takings30)));
                right.Add(VentBlock.Row(w.F("reallife_hold_sub_profit", "reallife_hold_sub_profit", "days", HoldingCatalogue.PoolWindow.ToString()), w.Money(s.Profit30),
                    s.Profit30 < 0 ? UiRole.Warn : UiRole.Text));
                right.Add(VentBlock.Row(T(w, "reallife_hold_col_result"), s.HasBooks ? w.Money(s.Result) : T(w, "reallife_hold_no_books"), s.Result < 0 ? UiRole.Warn : UiRole.Text));
                right.Add(VentBlock.Row(T(w, "reallife_hold_sub_joined"), w.F("reallife_econ_day", "reallife_econ_day", "day", s.Joined.ToString())));
                if (s.RestLeft > 0)
                {
                    right.Add(VentBlock.Row(T(w, "reallife_hold_sub_rest"), w.F("reallife_hold_days_left", "reallife_hold_days_left", "days", s.RestLeft.ToString())));
                }
                right.Add(VentBlock.Note(HoldingView.PoolAbout(f, s, hw)));
                var actions = new List<UiActionModel>(2);
                string place = s.Place, name = s.Name;
                actions.Add(Button(w, "reallife_hold_go_business", UiButtonKind.Secondary, UiIcon.MapPin, runs.Add(() => { act.Go(place, name); return true; })));
                if (f.Signed && f.State == GroupState.Seated && !f.InSession)
                {
                    bool wantIn = s.Pending >= 0 ? s.Pending == 1 : !s.InPool;
                    bool cancel = s.Pending >= 0;
                    actions.Add(Button(w, cancel ? "reallife_hold_pool_cancel" : wantIn ? "reallife_hold_pool_in_button" : "reallife_hold_pool_out_button",
                        wantIn ? UiButtonKind.Primary : UiButtonKind.Secondary, wantIn ? UiIcon.Check : UiIcon.Close, runs.Add(() => { act.Pool(place, wantIn); return true; }), false, true));
                }
                right.Add(VentBlock.Buttons(actions.ToArray()));
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // ------------------------------------------------------------------------------------------------- Deals

        private static void Deals(VentModel m, VentView v, HoldingFacts f, IHoldingActions act, VentWords w, HoldingWords hw, VentRuns runs)
        {
            var left = new List<VentBlock>(12);
            var right = new List<VentBlock>(10);
            left.Add(VentBlock.Section(T(w, "reallife_hold_row_tray")));
            if (!f.HasDraft)
            {
                left.Add(VentBlock.Note(T(w, "reallife_hold_deals_empty")));
                left.Add(VentBlock.Note(T(w, f.Signed ? "reallife_hold_deals_signed" : "reallife_hold_deals_unsigned")));
                if (f.CanDraft)
                {
                    left.Add(VentBlock.Buttons(Button(w, "reallife_hold_draft_button", UiButtonKind.Primary, UiIcon.Receipt, runs.Add(() => { act.Draft(); return true; }), f.InSession, true)));
                }
            }
            else
            {
                left.Add(VentBlock.Row(T(w, "reallife_hold_col_deal"), HoldingView.DraftWhat(f, hw)));
                if (f.DraftKind == DraftKind.Incorporate)
                {
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_register"), w.Money(f.DraftPrice)));
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_hall"), w.Money(HoldingRules.TownHallFee(Math.Max(f.DraftPrice, f.Fee)))));
                }
                else if (f.DraftKind == DraftKind.Reseat)
                {
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_reseat"), w.Money(f.DraftPrice)));
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_hall"), w.Money(HoldingRules.TownHallFee(f.Fee))));
                }
                else
                {
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_deal"), w.Money(f.DraftPrice)));
                }
                left.Add(VentBlock.Row(T(w, "reallife_hold_row_quote"), HoldingView.QuoteWord(f, hw)));
                string why = HoldingView.WhyWord(f, hw);
                left.Add(VentBlock.Note(why ?? T(w, "reallife_hold_deals_ready"), why != null ? UiRole.Warn : UiRole.None));
                left.Add(VentBlock.Note(T(w, "reallife_hold_deals_sign")));
                left.Add(VentBlock.Buttons(
                    Button(w, "reallife_hold_discard", UiButtonKind.Secondary, UiIcon.Close, runs.Add(() => { act.Discard(); return true; })),
                    Button(w, "reallife_hold_go_hq", UiButtonKind.Primary, UiIcon.MapPin, runs.Add(() => { act.GoHq(); return true; }), false, true)));
            }
            right.Add(VentBlock.Section(T(w, "reallife_hold_sec_on_offer")));
            if (f.Targets.Count == 0)
            {
                right.Add(VentBlock.Note(T(w, "reallife_hold_offer_none")));
            }
            else
            {
                var items = new VentItem[f.Targets.Count];
                HoldingTarget picked = null;
                for (int i = 0; i < items.Length; i++)
                {
                    HoldingTarget t = f.Targets[i];
                    string key = DealKey + t.Key;
                    picked = v.Pick == key ? t : picked;
                    items[i] = new VentItem
                    {
                        Icon = UiIcon.Handshake, Title = t.Name, Sub = t.Detail, Amount = w.Money(t.Price), Chip = t.Blocked ? T(w, "reallife_hold_offer_blocked") : null,
                        ChipTone = UiRole.Warn, Run = runs.Add(() => { v.Pick = key; return true; })
                    };
                }
                right.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
                if (picked != null)
                {
                    HoldingTarget t = picked;
                    right.Add(VentBlock.Note(t.Blocked && t.Why.Length > 0 ? t.Why : t.Detail, t.Blocked ? UiRole.Warn : UiRole.None));
                    var actions = new List<UiActionModel>(2);
                    if (t.Where.Length > 0)
                    {
                        actions.Add(Button(w, "reallife_hold_go_business", UiButtonKind.Secondary, UiIcon.MapPin, runs.Add(() => { act.Go(t.Where, t.Name); return true; })));
                    }
                    actions.Add(Button(w, "reallife_hold_draft_deal", UiButtonKind.Primary, UiIcon.Receipt, runs.Add(() => { act.DraftTarget(t); return true; }),
                        t.Blocked || !f.Signed || f.State != GroupState.Seated || f.InSession, true));
                    right.Add(VentBlock.Buttons(actions.ToArray()));
                }
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // ------------------------------------------------------------------------------------------------- Log

        private static void Log(VentModel m, HoldingFacts f, VentWords w, HoldingWords hw)
        {
            var left = new List<VentBlock>(3);
            var right = new List<VentBlock>(3);
            left.Add(VentBlock.Section(T(w, "reallife_hold_tab_log")));
            if (f.LogList.Count == 0)
            {
                left.Add(VentBlock.Note(T(w, "reallife_hold_empty_log")));
            }
            else
            {
                var items = new VentItem[f.LogList.Count];
                for (int i = 0; i < items.Length; i++)
                {
                    items[i] = new VentItem
                    {
                        Icon = UiIcon.Receipt, Title = HoldingView.LogText(f.LogList[i], hw, w.Money), Run = -1,
                        Chip = w.F("reallife_econ_day", "reallife_econ_day", "day", f.LogList[i].Day.ToString())
                    };
                }
                left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
            }
            right.Add(VentBlock.Section(T(w, "reallife_hold_sec_how")));
            right.Add(VentBlock.Note(w.F("reallife_hold_log_intro", "reallife_hold_log_intro", "n", HoldingCatalogue.LogMost.ToString())));
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }
    }
}
