using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>A text of the holding company by key, its names filled in as pairs of a name and what goes in its place.</summary>
    public delegate string HoldingWords(string key, params string[] pairs);

    /// <summary>
    /// What the Group app's pages say, written once for both interfaces: the old app puts these lines in its table and its box, the kit's pages in their blocks. Every figure comes
    /// from <see cref="HoldingFacts"/>; every word is a key of en.json. Game-free: EconomyCheck reads it with the English texts.
    /// </summary>
    public static class HoldingView
    {
        public static readonly string[] LogKeys =
        {
            "reallife_hold_log_incorporated", "reallife_hold_log_joined", "reallife_hold_log_left", "reallife_hold_log_pool_in", "reallife_hold_log_pool_out",
            "reallife_hold_log_strained", "reallife_hold_log_recovered", "reallife_hold_log_board", "reallife_hold_log_board_lapsed", "reallife_hold_log_unseated",
            "reallife_hold_log_reseated", "reallife_hold_log_dissolved", "reallife_hold_log_draft", "reallife_hold_log_draft_lapsed", "reallife_hold_log_signed",
            "reallife_hold_log_head_unpaid", "reallife_hold_log_cover", "reallife_hold_log_merged", "reallife_hold_log_demerged", "reallife_hold_log_clash",
            "reallife_hold_log_bought", "reallife_hold_log_bought_merged", "reallife_hold_log_startup_held", "reallife_hold_log_startup_merged", "reallife_hold_log_dividend",
            "reallife_hold_log_raced", "reallife_hold_log_held_gone", "reallife_hold_log_talks_opened", "reallife_hold_log_talks_merged", "reallife_hold_log_talks_refused",
            "reallife_hold_log_talks_ended"
        };

        public static readonly string[] SynergyKeys =
        {
            "reallife_hold_syn_hosting", "reallife_hold_syn_purchasing", "reallife_hold_syn_promotion", "reallife_hold_syn_cover", "reallife_hold_syn_lab"
        };

        public static readonly string[] CourseKeys = { "reallife_hold_course_steady", "reallife_hold_course_integrate", "reallife_hold_course_trim" };
        public static readonly string[] CareKeys = { "reallife_hold_care_nothing", "reallife_hold_care_note", "reallife_hold_care_hall" };
        public static readonly string[] CultureKeys =
        {
            "reallife_hold_culture_retail", "reallife_hold_culture_food", "reallife_hold_culture_office", "reallife_hold_culture_leisure", "reallife_hold_culture_industry"
        };

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private static string N(int n) => n.ToString(Inv);

        private static string N(long n) => n.ToString(Inv);

        /// <summary>The seven requirements of the incorporation, each kept or not, with the player's own figure.</summary>
        public static void Requirements(HoldingFacts f, HoldingWords w, Func<long, string> money, List<HoldingLine> into)
        {
            UnlockResult u = f.Unlock;
            into.Add(Req(w("reallife_hold_req_shops"), w("reallife_hold_of", "have", N(f.ShopsNow), "need", N(HoldingCatalogue.UnlockShops)), u.Shops));
            into.Add(Req(w("reallife_hold_req_takings", "days", N(HoldingCatalogue.UnlockDays)), w("reallife_hold_of", "have", money(f.TakingsNow), "need", money(u.NeedTakings)), u.Takings));
            into.Add(Req(w("reallife_hold_req_hq"), f.HasHq ? f.BestHq : w("reallife_hold_none"), u.Hq));
            bool allOnRota = f.HasHq && !u.Desks && f.Workstations >= HoldingCatalogue.UnlockWorkstations;   // enough desks, and somebody is rostered at every one of them
            string desks = w(allOnRota ? "reallife_hold_of_rota" : "reallife_hold_of", "have", N(f.Workstations), "need", N(HoldingCatalogue.UnlockWorkstations));
            into.Add(Req(w("reallife_hold_req_desks"), desks, u.Desks));
            into.Add(Req(w("reallife_hold_req_diploma"), w(f.Diploma ? "reallife_hold_yes" : "reallife_hold_no"), u.Diploma));
            into.Add(Req(w("reallife_hold_req_clear"), w(u.Clear ? "reallife_hold_clear" : f.Question ? "reallife_hold_question_open" : "reallife_hold_tax_late"), u.Clear));
            into.Add(Req(w("reallife_hold_req_session"), w(u.Session ? "reallife_hold_alone" : "reallife_hold_shared"), u.Session));
        }

        private static HoldingLine Req(string label, string value, bool met)
        {
            return new HoldingLine { Label = label, Value = value, Check = true, Met = met, Tone = met ? HoldingTone.Good : HoldingTone.Plain };
        }

        /// <summary>The group's figures: head office, companies, pool, cover, cost, capture, board, course, takings and result.</summary>
        public static void Group(HoldingFacts f, HoldingWords w, Func<long, string> money, List<HoldingLine> into)
        {
            into.Add(Row(w("reallife_hold_row_seat"), f.HqName.Length > 0 ? f.HqName : w("reallife_hold_none"), f.State == GroupState.Seated ? HoldingTone.Plain : HoldingTone.Bad));
            if (f.State == GroupState.Unseated)
            {
                into.Add(Row(w("reallife_hold_row_unseated"), w("reallife_hold_days_left", "days", N(f.UnseatLeft)), HoldingTone.Bad));
            }
            into.Add(Row(w("reallife_hold_row_companies"), w("reallife_hold_companies_value", "n", N(f.Companies), "free", N(HoldingCatalogue.SpanFree)),
                f.Companies > HoldingCatalogue.SpanFree ? HoldingTone.Warn : HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_pool", "days", N(HoldingCatalogue.PoolWindow)), money(f.Pool30), f.Pool30 > 0 ? HoldingTone.Good : f.Pool30 < 0 ? HoldingTone.Bad : HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_cover"), w(f.Strained ? "reallife_hold_cover_strained" : f.Covered ? "reallife_hold_cover_on" : "reallife_hold_cover_off"),
                f.Strained ? HoldingTone.Bad : f.Covered ? HoldingTone.Good : HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_head"), money(f.HeadDay), f.HeadUnpaid > 0 ? HoldingTone.Bad : HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_capture"), w("reallife_hold_capture_value", "percent", Percent(f.Capture)), f.Capture < 800 ? HoldingTone.Warn : HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_board"), BoardWord(f, w), f.BoardDue ? HoldingTone.Warn : HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_course"), CourseWord(f, w), HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_takings", "days", N(HoldingCatalogue.PoolWindow)), money(f.Takings30), HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_row_result", "days", N(HoldingCatalogue.PoolWindow)), money(f.Profit30), f.Profit30 < 0 ? HoldingTone.Bad : HoldingTone.Plain));
            if (f.Held > 0)
            {
                into.Add(Row(w("reallife_hold_row_held"), w("reallife_hold_held_value", "n", N(f.Held), "most", N(HoldingCatalogue.HeldMost)), HoldingTone.Plain));
            }
            into.Add(Row(w("reallife_hold_row_tray"), f.HasDraft ? DraftWhat(f, w) : w("reallife_hold_tray_empty"), f.HasDraft ? HoldingTone.Warn : HoldingTone.Plain));
        }

        private static HoldingLine Row(string label, string value, HoldingTone tone) => new HoldingLine { Label = label, Value = value, Tone = tone };

        /// <summary>A share per mille as a per cent with one decimal at most: 1000 is 100%, 925 is 92.5%.</summary>
        public static string Percent(int mille) => (mille / 10f).ToString(mille % 10 == 0 ? "0" : "0.#", Inv);

        public static string BoardWord(HoldingFacts f, HoldingWords w)
        {
            if (!f.HasBoard)
            {
                return w("reallife_hold_board_none");
            }
            return f.BoardDue ? w("reallife_hold_board_due") : w("reallife_hold_board_in", "days", N(f.NextBoardIn));
        }

        public static string CourseWord(HoldingFacts f, HoldingWords w)
        {
            string course = w(CourseKeys[(int)f.Course]);
            return f.Course == Course.Steady || f.CourseLeft <= 0 ? w(CourseKeys[0]) : w("reallife_hold_course_left", "course", course, "days", N(f.CourseLeft));
        }

        /// <summary>What the group captures of its synergies, with what takes from it said after: the span of its companies and a culture clash that runs.</summary>
        public static string CaptureNote(HoldingFacts f, HoldingWords w)
        {
            string text = w("reallife_hold_ov_capture", "percent", Percent(f.Capture));
            text += f.SpanLoss > 0 ? " " + w("reallife_hold_ov_capture_span", "n", Percent(f.SpanLoss)) : string.Empty;
            text += f.ClashLoss > 0 ? " " + w("reallife_hold_ov_capture_clash", "n", Percent(f.ClashLoss)) : string.Empty;
            return text;
        }

        /// <summary>Basis points as a signed per cent: 2,000 is +20%, -450 is -4.5%.</summary>
        public static string Signed(int bp)
        {
            return (bp > 0 ? "+" : string.Empty) + (bp / 100f).ToString("0.#", Inv) + "%";
        }

        public static string CareWord(HoldingFacts f, HoldingWords w) => w(CareKeys[(int)f.Care]);

        public static string CultureWord(int culture, HoldingWords w) => w(CultureKeys[HoldingCatalogue.Clamp(culture, 0, CultureKeys.Length - 1)]);

        /// <summary>What a subsidiary's pool state says: in, out, joining or leaving at the next morning.</summary>
        public static string PoolWord(HoldingSubFacts s, HoldingWords w)
        {
            if (s.Pending == 1)
            {
                return w("reallife_hold_pool_to_in");
            }
            if (s.Pending == 0)
            {
                return w("reallife_hold_pool_to_out");
            }
            return w(s.InPool ? "reallife_hold_pool_in" : "reallife_hold_pool_out");
        }

        /// <summary>
        /// What the pool button asks for: the other side of the pool, or, while a switch waits for the morning, the side the business is on, which takes the switch back
        /// (<see cref="HoldingRules.RequestPool"/> answers "already" to the side that waits).
        /// </summary>
        public static bool PoolAsks(int pending, bool inPool) => pending >= 0 ? pending == 0 : !inPool;

        /// <summary>The state chip of a subsidiary: covered, strained, resting.</summary>
        public static string StatusWord(HoldingFacts f, HoldingSubFacts s, HoldingWords w)
        {
            if (!s.InPool)
            {
                return w("reallife_hold_status_out");
            }
            if (f.Strained)
            {
                return w("reallife_hold_status_strained");
            }
            return s.Covered ? w("reallife_hold_status_covered") : w("reallife_hold_status_pooled");
        }

        public static HoldingTone StatusTone(HoldingFacts f, HoldingSubFacts s) => !s.InPool ? HoldingTone.Plain : f.Strained ? HoldingTone.Bad : s.Covered ? HoldingTone.Good : HoldingTone.Plain;

        /// <summary>What the paper in the tray is, in one line.</summary>
        public static string DraftWhat(HoldingFacts f, HoldingWords w)
        {
            switch (f.DraftKind)
            {
                case DraftKind.Incorporate:
                    return w("reallife_hold_draft_incorporate", "hq", f.DraftLabel);
                case DraftKind.Reseat:
                    return w("reallife_hold_draft_reseat", "hq", f.DraftLabel);
                case DraftKind.Merge:
                    return w("reallife_hold_draft_merge", "what", f.DraftLabel);
                case DraftKind.Demerge:
                    return w("reallife_hold_draft_demerge", "name", f.DraftLabel);
                case DraftKind.None:
                    return w("reallife_hold_tray_empty");
                default:
                    return f.DraftLabel.Length > 0 ? f.DraftLabel : w("reallife_hold_draft_other");
            }
        }

        /// <summary>The quote's line: the day it was made and how long it stands.</summary>
        public static string QuoteWord(HoldingFacts f, HoldingWords w)
        {
            return f.QuoteLeft < 0 ? w("reallife_hold_quote_lapsed") : w("reallife_hold_quote_stands", "days", N(f.QuoteLeft));
        }

        /// <summary>Why the paper in the tray cannot be signed now, or null when it can.</summary>
        public static string WhyWord(HoldingFacts f, HoldingWords w)
        {
            switch (f.DraftWhy)
            {
                case Refuse.None:
                    return null;
                case Refuse.Lapsed:
                    return w("reallife_hold_why_lapsed");
                case Refuse.PriceMoved:
                    return w("reallife_hold_why_price");
                case Refuse.NoCash:
                    return w("reallife_hold_why_cash");
                case Refuse.Strained:
                    return w("reallife_hold_why_strained");
                case Refuse.NotMet:
                    return w("reallife_hold_why_not_met");
                case Refuse.Gone:
                    return w("reallife_hold_why_gone");
                case Refuse.NotSeated:
                    return w("reallife_hold_why_seat");
                case Refuse.InSession:
                    return w("reallife_hold_why_session");
                case Refuse.Ineligible:
                    return w("reallife_hold_why_ineligible");
                case Refuse.Takeover:
                    return w("reallife_hold_why_takeover");
                case Refuse.Firm:
                    return w("reallife_hold_why_firm");
                case Refuse.NoDesks:
                    return w("reallife_hold_why_desks");
                default:
                    return w("reallife_hold_why_none");
            }
        }

        /// <summary>A line of the log in words.</summary>
        public static string LogText(HoldingLogFacts r, HoldingWords w, Func<long, string> money)
        {
            string key = LogKeys[HoldingCatalogue.Clamp((int)r.Kind, 0, LogKeys.Length - 1)];
            string name = r.Name ?? string.Empty;
            switch (r.Kind)
            {
                case LogKind.TalksMerged:
                    return w(key, "name", name, "money", money(r.A), "share", Percent((int)r.B));   // what it cost in all, and the player's thousandths of the joint firm
                case LogKind.TalksRefused:
                    // who said no (BoardRules.Key: the kind in the thousands) and the want that weighed most against it
                    return w(key, "name", name, "who", BoardView.OwnerName((int)(r.A / 1000), string.Empty, w), "want", w(BoardView.SayKey((int)r.B, false)));
                case LogKind.TalksEnded:
                    return w(key, "name", name, "why", BoardView.EndedWord(r.A, w));
            }
            return w(key, "name", name, "a", N(r.A), "b", N(r.B), "money", money(r.A), "money_b", money(r.B));
        }

        /// <summary>The words under a subsidiary's page: what being in the pool does and what it costs.</summary>
        public static string PoolAbout(HoldingFacts f, HoldingSubFacts s, HoldingWords w)
        {
            if (!f.Signed)
            {
                return w("reallife_hold_pool_about_unsigned");
            }
            return s.InPool ? w("reallife_hold_pool_about_in") : w("reallife_hold_pool_about_out", "rest", N(HoldingCatalogue.PoolRestDays));
        }

        // ------------------------------------------------------------------------------------------------- acquisitions (stage B)

        /// <summary>
        /// What a rival's business or a startup on offer is, line by line: who sells it, what it takes or earns, how fast it is growing, what the game itself would take for it, and the
        /// price with the advisers' fee. Written once for both interfaces.
        /// </summary>
        public static void TargetLines(HoldingTarget t, HoldingWords w, Func<long, string> money, List<HoldingLine> into)
        {
            if (t.Kind == (int)DraftKind.BuyBusiness)
            {
                into.Add(Row(w("reallife_hold_tl_seller"), t.Seller, HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_daily"), money(t.Daily), HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_growth"), Signed(t.GrowthBp), t.GrowthBp > 0 ? HoldingTone.Good : t.GrowthBp < 0 ? HoldingTone.Warn : HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_assets"), money(t.Assets), HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_price"), money(t.Base), HoldingTone.Plain));
            }
            else if (t.Kind == (int)DraftKind.BuyStartup)
            {
                into.Add(Row(w("reallife_hold_tl_founder"), t.Seller, HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_round"), t.Extra, HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_mrr"), money(t.Daily), HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_cash"), money(t.Assets), HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_multiple"), w("reallife_hold_tl_times", "n", N(t.Multiple)), HoldingTone.Plain));
                into.Add(Row(w("reallife_hold_tl_price"), money(t.Base), HoldingTone.Plain));
                if (t.Back > 0)
                {
                    into.Add(Row(w("reallife_hold_tl_back"), money(t.Back), HoldingTone.Good));
                }
                into.Add(Row(w("reallife_hold_tl_dividend"), w("reallife_hold_tl_per_month", "amount", money(HoldingRules.HeldDividend(t.Daily))), HoldingTone.Plain));
            }
            else
            {
                return;
            }
            into.Add(Row(w("reallife_hold_tl_fee"), money(t.Fee), HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_tl_total"), money(t.Price), HoldingTone.Plain));
        }

        /// <summary>The price of the purchase on the paper, line by line: the price, the advisers' fee, the merger fee of a business merged straight in, and the town hall if one is held.</summary>
        public static void PurchaseLines(HoldingFacts f, HoldingWords w, Func<long, string> money, List<HoldingLine> into)
        {
            PurchaseQuote q = f.Purchase;
            if (q.Total <= 0 && f.DraftPrice > 0)
            {
                q = new PurchaseQuote { Total = f.DraftPrice, Base = f.DraftPrice };
            }
            into.Add(Row(w("reallife_hold_tl_price"), money(q.Base), HoldingTone.Plain));
            into.Add(Row(w("reallife_hold_tl_fee"), money(q.Fee), HoldingTone.Plain));
            if (q.Merge > 0)
            {
                into.Add(Row(w("reallife_hold_price_merge"), money(q.Merge), HoldingTone.Plain));
            }
            into.Add(Row(w("reallife_hold_tl_total"), money(q.Total), HoldingTone.Plain));
            if (f.DraftKind == DraftKind.BuyBusiness || HoldingChosen(f) != null && HoldingChosen(f).Kind == 2)
            {
                into.Add(Row(w("reallife_hold_price_hall"), money(HoldingRules.TownHallFee(q.Total)), HoldingTone.Plain));
            }
        }

        private static HoldingJoin HoldingChosen(HoldingFacts f)
        {
            for (int i = 0; i < f.Joins.Count; i++)
            {
                if (f.Joins[i].Chosen)
                {
                    return f.Joins[i];
                }
            }
            return null;
        }

        /// <summary>How the purchase on the paper joins the group now, in words: apart, merged into a company, or folded into a firm.</summary>
        public static string JoinWord(HoldingFacts f, HoldingWords w)
        {
            HoldingJoin j = HoldingChosen(f);
            if (j == null || j.Kind == 0)
            {
                return w(f.DraftKind == DraftKind.BuyBusiness ? "reallife_hold_join_apart_business" : "reallife_hold_join_apart_startup");
            }
            return w(j.Kind == 1 ? "reallife_hold_join_company" : "reallife_hold_join_firm", "name", j.Label);
        }

        /// <summary>What the chosen joining does, in a few plain sentences: where the business goes, what a merger costs and does, what a held startup pays, what a folded one brings over.</summary>
        public static string JoinNote(HoldingFacts f, HoldingWords w, Func<long, string> money)
        {
            HoldingJoin j = HoldingChosen(f);
            if (f.DraftKind == DraftKind.BuyBusiness)
            {
                if (j == null || j.Kind == 0)
                {
                    return w("reallife_hold_join_note_apart");
                }
                return w("reallife_hold_join_note_merged", "company", j.Label, "fee", money(f.Purchase.Merge), "daily", money(f.Purchase.Daily), "days", N(HoldingCatalogue.IntegrationDays),
                    "distance", N(j.Distance), "sign", N(HoldingCatalogue.ClashSign * j.Distance));
            }
            if (j == null || j.Kind == 0)
            {
                return w("reallife_hold_join_note_held", "days", N(HoldingCatalogue.HeldDividendDays), "percent", Percent(HoldingCatalogue.HeldMarginMille));
            }
            return w("reallife_hold_join_note_firm", "firm", j.Label, "keep", Percent(HoldingCatalogue.BoughtKeepMille));
        }

        /// <summary>One company a business could be merged into, with what it costs or why it cannot be: the line under the paper's choices.</summary>
        public static string JoinChoiceWord(HoldingJoin j, HoldingWords w, Func<long, string> money)
        {
            if (j.Kind != 1)
            {
                return j.Label;
            }
            string why = JoinWhyWord(j, w);
            return why != null ? w("reallife_hold_join_choice_no", "name", j.Label, "why", why) : w("reallife_hold_join_choice", "name", j.Label, "fee", money(j.Merge), "distance", N(j.Distance));
        }

        /// <summary>Why a business cannot be merged straight into a company, in words; null when it can.</summary>
        public static string JoinWhyWord(HoldingJoin j, HoldingWords w)
        {
            return MergeWhyWord(new HoldingPartner { Why = j.Why, Rest = j.Rest }, w);
        }

        /// <summary>A startup held outright, in one line: what was paid, what it pays and when the next dividend is due.</summary>
        public static string HeldLine(HoldingHeldFacts h, HoldingWords w, Func<long, string> money)
        {
            if (h.Gone)
            {
                return w("reallife_hold_held_gone");
            }
            return w("reallife_hold_held_line", "dividend", money(h.Dividend), "monthly", money(h.Monthly), "days", N(h.In), "paid", money(h.Paid));
        }

        // ------------------------------------------------------------------------------------------------- mergers and synergies (stage C)

        /// <summary>Why two companies cannot be merged, in words; null when they can.</summary>
        public static string MergeWhyWord(HoldingPartner p, HoldingWords w)
        {
            switch (p.Why)
            {
                case MergeWhy.Ok:
                    return null;
                case MergeWhy.NotPooled:
                    return w("reallife_hold_merge_why_pool", "pool", N(HoldingCatalogue.MergePooledDays));
                case MergeWhy.Rest:
                    return w("reallife_hold_merge_why_rest", "days", N(p.Rest));
                case MergeWhy.TooBig:
                    return w("reallife_hold_merge_why_big", "most", N(HoldingCatalogue.EntityMost));
                case MergeWhy.Investors:
                    return w("reallife_hold_merge_why_investors");
                case MergeWhy.Strained:
                    return w("reallife_hold_why_strained");
                case MergeWhy.NotSeated:
                    return w("reallife_hold_why_seat");
                case MergeWhy.InSession:
                    return w("reallife_hold_why_session");
                case MergeWhy.Same:
                    return w("reallife_hold_merge_why_same");
                default:
                    return w("reallife_hold_why_gone");
            }
        }

        /// <summary>Why a company cannot be split now, in words; null when it can.</summary>
        public static string DemergeWhyWord(HoldingSubFacts s, HoldingWords w)
        {
            switch (s.DemergeWhy)
            {
                case DemergeWhy.Ok:
                    return null;
                case DemergeWhy.NotMerged:
                    return w("reallife_hold_demerge_why_one");
                case DemergeWhy.TooSoon:
                    return w("reallife_hold_demerge_why_soon", "days", N(s.DemergeWait), "after", N(HoldingCatalogue.DemergeAfterDays));
                case DemergeWhy.Strained:
                    return w("reallife_hold_why_strained");
                case DemergeWhy.NotSeated:
                    return w("reallife_hold_why_seat");
                case DemergeWhy.InSession:
                    return w("reallife_hold_why_session");
                case DemergeWhy.Joined:
                    return w("reallife_board_demerge_why_joined");
                default:
                    return w("reallife_hold_why_gone");
            }
        }

        /// <summary>A partner's line on the Companies page: its kind, how far apart the two are, what the merger costs and what it saves.</summary>
        public static string PartnerLine(HoldingPartner p, HoldingWords w, Func<long, string> money)
        {
            return w("reallife_hold_partner_line", "culture", p.Culture, "distance", N(p.Distance), "fee", money(p.Fee), "daily", money(p.Daily), "days", N(HoldingCatalogue.IntegrationDays),
                "saved", money(p.Saved), "n", N(p.Members));
        }

        /// <summary>What the words say of a clash that a company's businesses are going through, or null when there is none.</summary>
        public static string ClashWord(HoldingSubFacts s, HoldingWords w)
        {
            return s.ClashLeft > 0 ? w("reallife_hold_clash_left", "days", N(s.ClashLeft)) : null;
        }

        /// <summary>One synergy in words: what it does now, with its figure.</summary>
        public static string SynergyNow(HoldingSynergyFacts s, HoldingWords w)
        {
            switch (s.Kind)
            {
                case 0:
                    return s.Active ? w("reallife_hold_syn_hosting_now", "rate", Percent(s.Param), "own", Percent(HoldingCatalogue.HostingOwn), "n", N(s.Count)) : w("reallife_hold_syn_hosting_none");
                case 1:
                    return s.Active ? w("reallife_hold_syn_purchasing_now", "percent", Percent(s.Param), "n", N(s.Count)) : w("reallife_hold_syn_purchasing_none");
                case 2:
                    return s.Active ? w("reallife_hold_syn_promotion_now", "percent", Percent(s.Param), "n", N(s.Count)) : w("reallife_hold_syn_promotion_none");
                case 4:
                    return s.Active ? w("reallife_hold_syn_lab_now", "percent", Percent(s.Param), "most", Percent(HoldingCatalogue.LabPoolMost), "n", N(s.Count)) : w("reallife_hold_syn_lab_none");
                default:
                    return s.Active ? w("reallife_hold_syn_cover_now", "percent", Percent(s.Param), "n", N(s.Count)) : w("reallife_hold_syn_cover_none");
            }
        }

        /// <summary>What a synergy saved yesterday and since the game was loaded.</summary>
        public static string SynergySaved(HoldingSynergyFacts s, HoldingWords w, Func<long, string> money)
        {
            if (s.Kind == 4)
            {
                return w("reallife_hold_syn_lab_saved", "last", Points(s.Last), "total", Points(s.Total));
            }
            return s.Kind == 2 ? w("reallife_hold_syn_promotion_saved") : w("reallife_hold_syn_saved", "last", money(s.Last), "total", money(s.Total));
        }

        /// <summary>Research points from thousandths of a point, to a tenth: "12.4".</summary>
        public static string Points(long milli) => (Math.Max(0L, milli) / 100 / 10.0).ToString("0.0", Inv);

        /// <summary>What lowers the capture, in words: the span, a clash that runs, strain, and the board's course.</summary>
        public static string CaptureLowered(HoldingFacts f, HoldingWords w)
        {
            string text = CaptureNote(f, w);
            text += f.Strained ? " " + w("reallife_hold_ov_capture_strain", "n", Percent(HoldingCatalogue.StrainCapture)) : string.Empty;
            return text;
        }
    }
}
