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

        /// <summary>Changes how the purchase on the paper joins the group: kept apart, or merged straight into the next company or firm that can take it.</summary>
        void CycleJoin();

        /// <summary>Drafts the merger of two companies (asks first when a paper is in the tray).</summary>
        void DraftMerge(int a, int b);

        /// <summary>Drafts the demerger of a merged company (asks first when a paper is in the tray).</summary>
        void DraftDemerge(int entity);

        /// <summary>Opens the boards' talks between two companies (a notice says why when they cannot talk).</summary>
        void OpenTalks(int a, int b);

        /// <summary>A button of the Boards page by its number (BoardView.BtnPremium and the others): a term changed, the opinion, the way to the desk, the vote, or the way out.</summary>
        void Board(int button);
    }

    /// <summary>
    /// The Group pages on the kit: the overview with the requirements or the group's figures, the companies, the deals and the paper in the tray, and the log. A page shows only what the
    /// rules allow, and every number comes from <see cref="HoldingFacts"/>, which the director fills from the state and the game; the lines are the old app's own
    /// (<see cref="HoldingView"/>). Game-free. COST: nothing per frame; a page is written when the director's revision moves or on a press.
    /// </summary>
    public static class HoldingPages
    {
        public const int TabOverview = 0, TabCompanies = 1, TabDeals = 2, TabSynergies = 3, TabLog = 4, TabBoards = 5;
        public const int TabLast = TabBoards;
        public const string SubKey = "s:", DealKey = "d:", PairKey = "b:", OwnerKey = "o:";

        /// <summary>The key of the company page of a picked business and, after a bar, of the partner picked on it: the partner list is asked for while the first part is picked.</summary>
        public static int PartnerEntity(VentView v, HoldingFacts f)
        {
            if (v == null || f == null || !f.Signed || (v.Pick != null && !v.Pick.StartsWith(SubKey, StringComparison.Ordinal)))
            {
                return 0;
            }
            if (v.Pick == null)
            {
                return f.SubList.Count > 0 ? f.SubList[0].Entity : 0;   // the page shows the first business when none is picked
            }
            string place = v.Pick.Substring(SubKey.Length);
            for (int i = 0; i < f.SubList.Count; i++)
            {
                if (f.SubList[i].Place == place)
                {
                    return f.SubList[i].Entity;
                }
            }
            return 0;
        }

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
                new UiNavEntry { Icon = UiIcon.Percent, Label = T(w, "reallife_hold_tab_synergies") },
                new UiNavEntry { Icon = UiIcon.Receipt, Label = T(w, "reallife_hold_tab_log") },
                new UiNavEntry { Icon = UiIcon.People, Label = T(w, "reallife_board_tab"), Count = f.Ready && f.TalksStand ? "1" : null }
            };
            m.Tab = Math.Max(0, Math.Min(TabLast, v.Tab));
            if (!f.Ready)
            {
                m.Shape = VentShape.Off;
                m.OffTitle = T(w, "reallife_hold_off_title");
                m.OffBody = T(w, f.OffKey.Length > 0 ? f.OffKey : "reallife_hold_off_waiting");
                m.Runs = runs.ToArray();
                return;
            }
            m.HeroFigures = !f.Founding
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
                case TabSynergies: Synergies(m, f, w, hw); break;
                case TabLog: Log(m, f, w, hw); break;
                case TabBoards: Boards(m, v, f, act, w, hw, runs); break;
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
            left.Add(VentBlock.Section(T(w, f.Founding ? "reallife_hold_ov_title" : "reallife_hold_ov_title_signed")));
            if (!f.Founding)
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
            else if (f.NoDesks)
            {
                right.Add(VentBlock.Note(T(w, "reallife_hold_why_desks"), UiRole.Warn));
            }
            right.Add(VentBlock.Section(T(w, "reallife_hold_sec_how")));
            var actions = new List<UiActionModel>(3);
            if (f.Founding)
            {
                if (f.Signed)
                {
                    right.Add(VentBlock.Note(T(w, "reallife_hold_ov_dissolved"), UiRole.Warn));   // dissolved: no new seat was found in time; it can be signed again
                }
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
                Company(right, v, f, s, act, w, hw, runs);
                var actions = new List<UiActionModel>(2);
                string place = s.Place, name = s.Name;
                actions.Add(Button(w, "reallife_hold_go_business", UiButtonKind.Secondary, UiIcon.MapPin, runs.Add(() => { act.Go(place, name); return true; })));
                if (f.Signed && f.State == GroupState.Seated && !f.InSession)
                {
                    bool wantIn = HoldingView.PoolAsks(s.Pending, s.InPool);
                    bool cancel = s.Pending >= 0;
                    actions.Add(Button(w, cancel ? "reallife_hold_pool_cancel" : wantIn ? "reallife_hold_pool_in_button" : "reallife_hold_pool_out_button",
                        wantIn ? UiButtonKind.Primary : UiButtonKind.Secondary, wantIn ? UiIcon.Check : UiIcon.Close, runs.Add(() => { act.Pool(place, wantIn); return true; }), false, true));
                }
                right.Add(VentBlock.Buttons(actions.ToArray()));
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        // The company of the business picked: its members, its value, what a merger has set running and the partners it could merge with. The partner picked is kept in the view's S1.
        private static void Company(List<VentBlock> right, VentView v, HoldingFacts f, HoldingSubFacts s, IHoldingActions act, VentWords w, HoldingWords hw, VentRuns runs)
        {
            if (!f.Signed)
            {
                return;
            }
            right.Add(VentBlock.Section(T(w, "reallife_hold_sec_company")));
            right.Add(VentBlock.Row(T(w, "reallife_hold_company_value"), w.Money(s.CompanyValue)));
            if (s.Members > 1)
            {
                right.Add(VentBlock.Row(T(w, "reallife_hold_company_members"), s.MembersText));
                string clash = HoldingView.ClashWord(s, hw);
                if (clash != null)
                {
                    right.Add(VentBlock.Row(T(w, "reallife_hold_company_clash"), clash, UiRole.Warn));
                }
                if (s.IntegrationLeft > 0)
                {
                    string running = w.F("reallife_hold_company_integration_value", "reallife_hold_company_integration_value", "daily", w.Money(s.IntegrationDay), "days",
                        s.IntegrationLeft.ToString());
                    right.Add(VentBlock.Row(T(w, "reallife_hold_company_integration"), running));
                }
                string why = HoldingView.DemergeWhyWord(s, hw);
                right.Add(VentBlock.Note(why ?? w.F("reallife_hold_demerge_about", "reallife_hold_demerge_about", "fee", w.Money(s.DemergeFee), "rest", HoldingCatalogue.DemergeRestDays.ToString()),
                    why != null ? UiRole.Warn : UiRole.None));
            }
            if (s.Rest > 0)
            {
                right.Add(VentBlock.Row(T(w, "reallife_hold_company_rest"), w.F("reallife_hold_days_left", "reallife_hold_days_left", "days", s.Rest.ToString())));
            }
            if (f.State != GroupState.Seated || f.InSession)
            {
                return;
            }
            right.Add(VentBlock.Note(w.F("reallife_hold_merge_about", "reallife_hold_merge_about", "most", HoldingCatalogue.EntityMost.ToString())));
            right.Add(VentBlock.Section(T(w, "reallife_hold_merge_list_title")));
            string bar = SubKey + s.Place + "|";
            string chosen = v.S1 != null && v.S1.StartsWith(bar, StringComparison.Ordinal) ? v.S1.Substring(bar.Length) : null;
            if (f.Partners.Count == 0)
            {
                right.Add(VentBlock.Note(T(w, "reallife_hold_empty_partners")));
            }
            else
            {
                var items = new VentItem[f.Partners.Count];
                HoldingPartner picked = null;
                for (int i = 0; i < items.Length; i++)
                {
                    HoldingPartner p = f.Partners[i];
                    string key = p.Entity.ToString();
                    picked = chosen == key ? p : picked;
                    items[i] = new VentItem
                    {
                        Icon = UiIcon.Building, Title = p.Name, Sub = w.F("reallife_hold_partner_sub", "reallife_hold_partner_sub", "culture", p.Culture, "distance", p.Distance.ToString()),
                        Amount = w.Money(p.Fee), Chip = T(w, p.Why == MergeWhy.Ok ? "reallife_hold_partner_ok" : "reallife_hold_partner_no"), ChipTone = p.Why == MergeWhy.Ok ? UiRole.Ok : UiRole.Warn,
                        Run = runs.Add(() => { v.S1 = bar + key; return true; })
                    };
                }
                right.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
                if (picked != null)
                {
                    HoldingPartner p = picked;
                    right.Add(VentBlock.Note(HoldingView.PartnerLine(p, hw, w.Money)));
                    right.Add(VentBlock.Row(T(w, "reallife_hold_price_merge"), w.Money(p.Fee)));
                    string over = w.F("reallife_hold_price_integration_value", "reallife_hold_price_integration_value", "total", w.Money(p.Integration), "daily", w.Money(p.Daily), "days",
                        HoldingCatalogue.IntegrationDays.ToString());
                    right.Add(VentBlock.Row(T(w, "reallife_hold_price_integration"), over));
                    right.Add(VentBlock.Row(T(w, "reallife_hold_price_saving"), w.Money(p.Saved)));
                    string no = HoldingView.MergeWhyWord(p, hw);
                    right.Add(VentBlock.Note(no ?? T(w, "reallife_hold_merge_ready"), no != null ? UiRole.Warn : UiRole.Ok));
                    int a = s.Entity, b = p.Entity;
                    string boards = BoardView.PartnerWord(p, hw);
                    if (boards != null)
                    {
                        // a firm's investors refuse the plain merger: the two boards can talk instead, or the reason they cannot
                        right.Add(VentBlock.Note(boards, p.Board == BoardWhy.Ok ? UiRole.Ok : UiRole.Warn));
                        int talk = runs.Add(() =>
                        {
                            act.OpenTalks(a, b);
                            v.Tab = TabBoards;
                            v.Pick = null;
                            return true;
                        });
                        right.Add(VentBlock.Buttons(Button(w, "reallife_board_open_button", UiButtonKind.Primary, UiIcon.People, talk, p.Board != BoardWhy.Ok)));
                    }
                    else
                    {
                        int draft = runs.Add(() => { act.DraftMerge(a, b); return true; });
                        right.Add(VentBlock.Buttons(Button(w, "reallife_hold_merge_draft", UiButtonKind.Primary, UiIcon.Receipt, draft, p.Why != MergeWhy.Ok)));
                    }
                }
            }
            var actions = new List<UiActionModel>(2);
            int entity = s.Entity;
            int split = runs.Add(() => { act.DraftDemerge(entity); return true; });
            actions.Add(Button(w, "reallife_hold_demerge_button", UiButtonKind.Secondary, UiIcon.Close, split, s.DemergeWhy != DemergeWhy.Ok));
            right.Add(VentBlock.Buttons(actions.ToArray()));
        }

        // ------------------------------------------------------------------------------------------------- Synergies

        private static void Synergies(VentModel m, HoldingFacts f, VentWords w, HoldingWords hw)
        {
            var left = new List<VentBlock>(8);
            var right = new List<VentBlock>(6);
            left.Add(VentBlock.Section(T(w, "reallife_hold_tab_synergies")));
            if (f.Synergies.Count == 0)
            {
                left.Add(VentBlock.Note(T(w, f.Signed ? "reallife_hold_syn_not_seated" : "reallife_hold_syn_unsigned")));
            }
            for (int i = 0; i < f.Synergies.Count; i++)
            {
                HoldingSynergyFacts s = f.Synergies[i];
                string name = T(w, HoldingView.SynergyKeys[Math.Max(0, Math.Min(HoldingView.SynergyKeys.Length - 1, s.Kind))]);
                left.Add(VentBlock.Row(name, T(w, s.Active ? "reallife_hold_syn_on_short" : "reallife_hold_syn_off"), s.Active ? UiRole.Ok : UiRole.Text));
                left.Add(VentBlock.Note(HoldingView.SynergyNow(s, hw)));
                left.Add(VentBlock.Note(HoldingView.SynergySaved(s, hw, w.Money)));
            }
            right.Add(VentBlock.Section(T(w, "reallife_hold_sec_how")));
            right.Add(VentBlock.Note(T(w, "reallife_hold_syn_intro")));
            right.Add(VentBlock.Note(HoldingView.CaptureLowered(f, hw), f.Capture < 1000 ? UiRole.Warn : UiRole.None));
            right.Add(VentBlock.Note(w.F("reallife_hold_syn_linked", "reallife_hold_syn_linked", "n", f.Linked.ToString())));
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
                left.Add(VentBlock.Note(T(w, f.Founding ? "reallife_hold_deals_unsigned" : "reallife_hold_deals_signed")));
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
                else if (f.DraftKind == DraftKind.Merge)
                {
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_merge"), w.Money(f.DraftPrice)));
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_hall"), w.Money(HoldingRules.TownHallFee(f.DraftPrice))));
                    left.Add(VentBlock.Note(w.F("reallife_hold_merge_clash_note", "reallife_hold_merge_clash_note", "sign", HoldingCatalogue.ClashSign.ToString(), "monday",
                        HoldingCatalogue.ClashMonday.ToString())));
                }
                else if (f.DraftKind == DraftKind.Demerge)
                {
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_demerge"), w.Money(f.DraftPrice)));
                    left.Add(VentBlock.Row(T(w, "reallife_hold_price_hall"), w.Money(HoldingRules.TownHallFee(f.DraftPrice))));
                    left.Add(VentBlock.Note(w.F("reallife_hold_demerge_about", "reallife_hold_demerge_about", "fee", w.Money(f.DraftPrice), "rest", HoldingCatalogue.DemergeRestDays.ToString())));
                }
                else if (f.DraftKind == DraftKind.BuyBusiness || f.DraftKind == DraftKind.BuyStartup)
                {
                    var lines = new List<HoldingLine>(6);
                    HoldingView.PurchaseLines(f, hw, x => w.Money(x), lines);
                    for (int i = 0; i < lines.Count; i++)
                    {
                        left.Add(VentBlock.Row(lines[i].Label, lines[i].Value));
                    }
                    left.Add(VentBlock.Section(T(w, "reallife_hold_sec_join")));
                    left.Add(VentBlock.Row(T(w, "reallife_hold_join_row"), HoldingView.JoinWord(f, hw)));
                    left.Add(VentBlock.Note(HoldingView.JoinNote(f, hw, x => w.Money(x))));
                    for (int i = 0; i < f.Joins.Count; i++)
                    {
                        if (f.Joins[i].Kind == 1)
                        {
                            left.Add(VentBlock.Note(HoldingView.JoinChoiceWord(f.Joins[i], hw, x => w.Money(x)), f.Joins[i].Why == MergeWhy.Ok ? UiRole.None : UiRole.Warn));
                        }
                    }
                    if (f.Joins.Count > 1)
                    {
                        left.Add(VentBlock.Buttons(Button(w, "reallife_hold_join_change", UiButtonKind.Secondary, UiIcon.Handshake, runs.Add(() => { act.CycleJoin(); return true; }), f.InSession)));
                    }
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
            if (f.HeldList.Count > 0)
            {
                left.Add(VentBlock.Section(T(w, "reallife_hold_sec_held")));
                var held = new VentItem[f.HeldList.Count];
                for (int i = 0; i < held.Length; i++)
                {
                    HoldingHeldFacts h = f.HeldList[i];
                    held[i] = new VentItem
                    {
                        Icon = UiIcon.Building, Title = h.Name, Sub = HoldingView.HeldLine(h, hw, x => w.Money(x)), Amount = w.Money(h.Paid), Run = -1,
                        Chip = h.Gone ? T(w, "reallife_hold_offer_blocked") : null, ChipTone = UiRole.Warn
                    };
                }
                left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = held });
                left.Add(VentBlock.Note(w.F("reallife_hold_held_note", "reallife_hold_held_note", "days", HoldingCatalogue.HeldDividendDays.ToString(), "percent",
                    HoldingView.Percent(HoldingCatalogue.HeldMarginMille))));
            }
            HoldingTarget picked = null;
            if (f.Targets.Count == 0)
            {
                right.Add(VentBlock.Section(T(w, "reallife_hold_sec_on_offer")));
                right.Add(VentBlock.Note(T(w, "reallife_hold_offer_none")));
            }
            else
            {
                // the rivals' businesses first, then the startups, then what other features list
                for (int group = 0; group < 3; group++)
                {
                    int count = 0;
                    for (int i = 0; i < f.Targets.Count; i++)
                    {
                        count += OfferGroup(f.Targets[i]) == group ? 1 : 0;
                    }
                    if (count == 0)
                    {
                        continue;
                    }
                    right.Add(VentBlock.Section(T(w, group == 0 ? "reallife_hold_sec_rivals" : group == 1 ? "reallife_hold_sec_startups" : "reallife_hold_sec_on_offer")));
                    var items = new VentItem[count];
                    int at = 0;
                    for (int i = 0; i < f.Targets.Count; i++)
                    {
                        HoldingTarget t = f.Targets[i];
                        if (OfferGroup(t) != group)
                        {
                            continue;
                        }
                        string key = DealKey + t.Key;
                        picked = v.Pick == key ? t : picked;
                        items[at++] = new VentItem
                        {
                            Icon = UiIcon.Handshake, Title = t.Name, Sub = t.Detail, Amount = w.Money(t.Price), Chip = t.Blocked ? T(w, "reallife_hold_offer_blocked") : null,
                            ChipTone = UiRole.Warn, Run = runs.Add(() => { v.Pick = key; return true; })
                        };
                    }
                    right.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
                }
                if (picked != null)
                {
                    HoldingTarget t = picked;
                    right.Add(VentBlock.Section(t.Name));
                    right.Add(VentBlock.Note(t.Blocked && t.Why.Length > 0 ? t.Why : t.Detail, t.Blocked ? UiRole.Warn : UiRole.None));
                    if (t.Kind == (int)DraftKind.BuyBusiness || t.Kind == (int)DraftKind.BuyStartup)
                    {
                        var lines = new List<HoldingLine>(10);
                        HoldingView.TargetLines(t, hw, x => w.Money(x), lines);
                        for (int i = 0; i < lines.Count; i++)
                        {
                            right.Add(VentBlock.Row(lines[i].Label, lines[i].Value));
                        }
                        right.Add(VentBlock.Note(T(w, t.Kind == (int)DraftKind.BuyBusiness ? "reallife_hold_target_note_business" : "reallife_hold_target_note_startup")));
                    }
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

        // Which list an offer is in: a rival's business 0, a startup 1, anything another feature lists 2.
        private static int OfferGroup(HoldingTarget t) => t.Kind == (int)DraftKind.BuyBusiness ? 0 : t.Kind == (int)DraftKind.BuyStartup ? 1 : 2;

        // ------------------------------------------------------------------------------------------------- Boards

        private static UiRole NoteInk(HoldingTone tone) => tone == HoldingTone.Plain ? UiRole.None : Ink(tone);

        private static void Put(List<VentBlock> into, List<BoardBlock> blocks)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                BoardBlock k = blocks[i];
                into.Add(k.Kind == BoardBlockKind.Section ? VentBlock.Section(k.Label)
                    : k.Kind == BoardBlockKind.Row ? VentBlock.Row(k.Label, k.Value, Ink(k.Tone)) : VentBlock.Note(k.Label, NoteInk(k.Tone)));
            }
            blocks.Clear();
        }

        private static UiIcon BoardIcon(int button)
        {
            switch (button)
            {
                case BoardView.BtnPremium: return UiIcon.Percent;
                case BoardView.BtnCash: return UiIcon.Coin;
                case BoardView.BtnSeat: return UiIcon.Person;
                case BoardView.BtnSwap: return UiIcon.Handshake;
                case BoardView.BtnStaff: return UiIcon.People;
                case BoardView.BtnLines: return UiIcon.Grid;
                case BoardView.BtnOpinion: return UiIcon.Receipt;
                case BoardView.BtnHq: return UiIcon.MapPin;
                case BoardView.BtnVote: return UiIcon.Check;
                default: return UiIcon.Close;
            }
        }

        // The boards' talks. None stand: the pairs of companies whose boards could talk, with the reason or the button, and how the talks go. Talks stand: at the left the terms,
        // what the merger costs and the buttons that change a term; at the right what comes next with the way to the desk or the vote, then every body of owners with its chance,
        // and under them what the one picked gets and says.
        private static void Boards(VentModel m, VentView v, HoldingFacts f, IHoldingActions act, VentWords w, HoldingWords hw, VentRuns runs)
        {
            BoardFacts b = f.Boards;
            var left = new List<VentBlock>(24);
            var right = new List<VentBlock>(20);
            var blocks = new List<BoardBlock>(24);
            if (!b.Stand)
            {
                left.Add(VentBlock.Section(T(w, "reallife_board_sec_pairs")));
                string off = !f.Signed ? T(w, "reallife_hold_row_not_signed") : BoardView.PairsOff(b, hw);
                BoardPairFacts picked = null;
                if (off != null)
                {
                    left.Add(VentBlock.Note(off, UiRole.Warn));
                }
                else if (b.Pairs.Count == 0)
                {
                    left.Add(VentBlock.Note(T(w, "reallife_board_pairs_none")));
                }
                else
                {
                    var items = new VentItem[b.Pairs.Count];
                    for (int i = 0; i < items.Length; i++)
                    {
                        BoardPairFacts p = b.Pairs[i];
                        string key = PairKey + p.A + ":" + p.B;
                        picked = v.Pick == key ? p : picked;
                        items[i] = new VentItem
                        {
                            Icon = UiIcon.People, Title = BoardView.PairName(p, hw), Chip = BoardView.PairState(p, hw), ChipTone = p.Why == BoardWhy.Ok ? UiRole.Ok : UiRole.Warn,
                            Run = runs.Add(() => { v.Pick = key; return true; })
                        };
                    }
                    picked = picked ?? b.Pairs[0];   // the page shows the first pair while none is picked
                    left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
                }
                if (picked != null)
                {
                    BoardPairFacts p = picked;
                    left.Add(VentBlock.Section(BoardView.PairName(p, hw)));
                    left.Add(VentBlock.Note(BoardView.PairSays(p, hw), p.Why == BoardWhy.Ok ? UiRole.Ok : UiRole.Warn));
                    int x = p.A, y = p.B;
                    left.Add(VentBlock.Buttons(Button(w, "reallife_board_open_button", UiButtonKind.Primary, UiIcon.People, runs.Add(() => { act.OpenTalks(x, y); return true; }),
                        p.Why != BoardWhy.Ok || f.InSession, true)));
                }
                BoardView.About(hw, blocks);
                Put(right, blocks);
                m.Left = left.ToArray();
                m.Right = right.ToArray();
                return;
            }
            var buttons = new List<BoardButton>(10);
            BoardView.Buttons(b, buttons);
            BoardView.Terms(b, hw, w.Money, blocks);
            Put(left, blocks);
            var terms = new List<UiActionModel>(7);
            var main = new List<UiActionModel>(3);
            for (int i = 0; i < buttons.Count; i++)
            {
                BoardButton k = buttons[i];
                int id = k.Id;
                UiActionModel a = Button(w, k.Key, k.Weight == 0 ? UiButtonKind.Primary : UiButtonKind.Secondary, BoardIcon(id), runs.Add(() => { act.Board(id); return true; }),
                    k.Disabled || f.InSession, k.Weight == 0);
                (k.Weight == 1 ? terms : main).Add(a);
            }
            if (terms.Count > 0)
            {
                left.Add(VentBlock.Buttons(terms.ToArray()));
            }
            BoardView.Next(b, hw, day => w.F("reallife_econ_day", "reallife_econ_day", "day", day.ToString()), blocks);
            Put(right, blocks);
            if (main.Count > 0)
            {
                right.Add(VentBlock.Buttons(main.ToArray()));
            }
            if (b.Owners.Count > 0)
            {
                BoardView.Owners(b, hw, w.Money, blocks, false);
                Put(right, blocks);
                int at = -1;
                var items = new VentItem[b.Owners.Count];
                for (int i = 0; i < items.Length; i++)
                {
                    BoardOwnerFacts o = b.Owners[i];
                    string key = OwnerKey + o.Kind + ":" + o.Who;
                    at = v.Pick == key ? i : at;
                    items[i] = new VentItem
                    {
                        Icon = o.Kind == BoardRules.KindPlayer ? UiIcon.Person : o.Kind == BoardRules.KindPublic ? UiIcon.Chart : o.Kind == BoardRules.KindVc ? UiIcon.Briefcase : UiIcon.People,
                        Title = BoardView.OwnerName(o.Kind, o.Name, hw), Sub = BoardView.ShareChange(o, hw), Chip = BoardView.RoleWord(o, hw), ChipTone = NoteInk(BoardView.OwnerTone(o)),
                        Amount = w.Money(o.ValueAfter + o.CashIn), Run = runs.Add(() => { v.Pick = key; return true; })
                    };
                }
                right.Add(new VentBlock { Kind = VentBlockKind.Items, Items = items });
                at = at < 0 ? BoardView.Hardest(b) : at;
                if (at >= 0)
                {
                    BoardOwnerFacts o = b.Owners[at];
                    right.Add(VentBlock.Note(BoardView.OwnerName(o.Kind, o.Name, hw) + ": " + BoardView.OwnerFigures(o, hw, w.Money)));
                    string says = BoardView.SaysAndAct(o, hw, out bool unmet);
                    right.Add(VentBlock.Note(says, unmet && (o.Required || o.Votes) ? UiRole.Warn : UiRole.None));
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
