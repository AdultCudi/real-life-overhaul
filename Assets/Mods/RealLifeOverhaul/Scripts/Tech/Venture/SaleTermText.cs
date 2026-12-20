using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The words of the terms of a sale, shared by both interfaces so the old Tech app and the kit say the same figures: the choices, every line of what a choice comes to (shown on the
    /// exits page and again in the game's confirm box), and the lines of a deal that stands. Built when a page is written or a box opened, never per frame.
    /// </summary>
    public static class SaleTermText
    {
        /// <summary>The whole keys of the ways to be paid, in the order of <see cref="TermKind"/>, so the text checks find each one.</summary>
        public static readonly string[] KindKeys =
        {
            "reallife_terms_kind_cash", "reallife_terms_kind_shares", "reallife_terms_kind_slice", "reallife_terms_kind_earn", "reallife_terms_kind_boss"
        };

        public static readonly string[] ShareKeys = { "reallife_terms_share_0", "reallife_terms_share_1", "reallife_terms_share_2" };
        public static readonly string[] SliceKeys = { "reallife_terms_slice_0", "reallife_terms_slice_1", "reallife_terms_slice_2" };
        public static readonly string[] TargetKeys = { "reallife_terms_target_0", "reallife_terms_target_1", "reallife_terms_target_2" };
        public static readonly string[] MeasureKeys = { "reallife_terms_measure_0", "reallife_terms_measure_1" };
        public static readonly string[] YearKeys = { "reallife_terms_years_0", "reallife_terms_years_1" };

        /// <summary>The kind of a deal in words, with its size: "Keeps 20%", "Earn-out", "Contract".</summary>
        public static string KindWords(TermDeal d)
        {
            if (d.OnlyWaits)
            {
                return TechText.T("reallife_terms_row_handing");   // no contract, only a firm of a joint sale still to pass to its buyer
            }
            return d.Kind == TermKind.Slice ? TechText.Fill("reallife_terms_deal_slice", "stake", TechText.Mille(d.Mille)) : TechText.T(KindKeys[Math.Max(0, Math.Min(KindKeys.Length - 1, d.Kind))]);
        }

        /// <summary>
        /// The terms a player chose in words, for the line of a sale agreed at a desk: the way to be paid and, in brackets, what was picked for it ("Part in the buyer's shares (Half in
        /// shares)"). Built when a page is written, never per frame.
        /// </summary>
        public static string Words(in TermChoice c)
        {
            int kind = Math.Max(0, Math.Min(KindKeys.Length - 1, c.Kind));
            string head = TechText.T(KindKeys[kind]);
            string detail;
            switch (kind)
            {
                case TermKind.Shares:
                    detail = TechText.T(ShareKeys[Math.Max(0, Math.Min(ShareKeys.Length - 1, c.Step))]);
                    break;
                case TermKind.Slice:
                    detail = TechText.T(SliceKeys[Math.Max(0, Math.Min(SliceKeys.Length - 1, c.Step))]);
                    break;
                case TermKind.Earn:
                    detail = TechText.T(TargetKeys[Math.Max(0, Math.Min(TargetKeys.Length - 1, c.Target))]) + ", " + TechText.T(MeasureKeys[Math.Max(0, Math.Min(MeasureKeys.Length - 1, c.Measure))]);
                    break;
                case TermKind.Boss:
                    detail = TechText.T(YearKeys[Math.Max(0, Math.Min(YearKeys.Length - 1, c.Step))]) + ", " + TechText.T(TargetKeys[Math.Max(0, Math.Min(TargetKeys.Length - 1, c.Target))])
                        + ", " + TechText.T(MeasureKeys[Math.Max(0, Math.Min(MeasureKeys.Length - 1, c.Measure))]);
                    break;
                default:
                    return head;
            }
            return head + " (" + detail + ")";
        }

        /// <summary>The written target of a deal in the words of its measure.</summary>
        public static string TargetWords(TechDirector dir, TermDeal d)
        {
            return Target(dir, d.Measure, SaleTermRules.Aim(d));
        }

        private static string Target(TechDirector dir, int measure, long aim)
        {
            return measure == TermMeasure.Customers ? TechText.Fill("reallife_terms_target_customers", "count", TechText.Whole(aim))
                : TechText.Fill("reallife_terms_target_takings", "amount", TechText.Cents(dir.Level(aim)));
        }

        /// <summary>Every line of what a choice of terms comes to for an offer, in the order a player reads them; empty for cash, whose lines the page already has.</summary>
        public static List<string> Lines(TechDirector dir, TermPlan p, SaleResult r, ExitOffer o, int day, bool explain = true)
        {
            var lines = new List<string>(5);
            if (p.Kind == TermKind.Cash)
            {
                return lines;
            }
            if (p.Kind == TermKind.Boss && explain)
            {
                lines.Add(TechText.Fill("reallife_terms_boss_what", "buyer", o.Name));   // what staying as the boss means, where the choice is made
            }
            if (!p.Ok)
            {
                lines.Add(TechText.T(p.Why ?? SaleTermRules.WhyNone));
                return lines;
            }
            CultureInfo inv = CultureInfo.InvariantCulture;
            string you = TechText.Cents(dir.Level(Math.Max(0L, r.Player - p.Deferred)));
            lines.Add(TechText.Fill("reallife_terms_line_now", "now", TechText.Cents(dir.Level(p.Now)), "price", TechText.Cents(dir.Level(p.Price)), "you", you));
            string target = Target(dir, p.Measure, p.Figure * p.Target / 1000);
            switch (p.Kind)
            {
                case TermKind.Shares:
                    lines.Add(TechText.Fill("reallife_terms_line_shares", "shares", TechText.Whole(p.Shares), "buyer", o.Name, "price", TechText.Cents(p.ShareCents),
                        "amount", TechText.Cents(dir.Level(p.Deferred)), "days", p.LockDays.ToString(inv)));
                    break;
                case TermKind.Slice:
                    lines.Add(TechText.Fill("reallife_terms_line_slice", "stake", TechText.Mille(p.Mille), "amount", TechText.Cents(dir.Level(p.Deferred)),
                        "month", TechText.Cents(dir.Level(p.Figure * SaleTermCatalogue.SliceMargin / 1000 * p.Mille / 1000)),
                        "years", (SaleTermCatalogue.SliceTermDays / SaleTermCatalogue.YearDays).ToString(inv), "buyer", o.Name, "discount", TechText.Mille(SaleTermCatalogue.MinorityDiscount),
                        "cap", TechText.Cents(dir.Level(p.Cap))));
                    break;
                case TermKind.Earn:
                    lines.Add(TechText.Fill("reallife_terms_line_earn", "held", TechText.Cents(dir.Level(p.Deferred)), "target", target,
                        "day", (day + SaleTermCatalogue.EarnDays).ToString(inv), "further", TechText.Cents(dir.Level(p.Further)), "buyer", o.Name));
                    break;
                default:
                    lines.Add(TechText.Fill("reallife_terms_line_boss", "years", p.Years.ToString(inv), "salary", TechText.Cents(dir.Level(p.Salary)), "buyer", o.Name,
                        "cover", TechText.Cents(dir.Level(p.Figure * SaleTermCatalogue.CoverMille / 1000))));
                    lines.Add(p.Shares > 0
                        ? TechText.Fill("reallife_terms_line_boss_shares", "grant", TechText.Cents(dir.Level(p.Grant)), "shares", TechText.Whole(p.Shares), "buyer", o.Name)
                        : TechText.Fill("reallife_terms_line_boss_bonus", "grant", TechText.Cents(dir.Level(p.Grant))));
                    lines.Add(TechText.Fill("reallife_terms_line_earn", "held", TechText.Cents(dir.Level(p.Deferred - p.Grant)), "target", target,
                        "day", (day + SaleTermCatalogue.EarnDays).ToString(inv), "further", TechText.Cents(dir.Level(p.Further)), "buyer", o.Name));
                    lines.Add(TechText.Fill("reallife_terms_line_boss_rules", "days", SaleTermCatalogue.ReviewDays.ToString(inv), "buyer", o.Name,
                        "least", TechText.Cents(dir.Level(p.Figure * SaleTermCatalogue.KeepMille / 1000))));
                    break;
            }
            return lines;
        }

        /// <summary>What a sale pays the co-founders and the staff with options for their shares, in a sentence; null when there are none to pay.</summary>
        public static string Partners(TechDirector dir, in SaleResult r)
        {
            return r.OthersPaid > 0 ? TechText.Fill("reallife_exit_holders_partners", "amount", TechText.Cents(dir.Level(r.OthersPaid))) : null;
        }

        /// <summary>That a joint firm is sold with all its firms, and which they are, in a sentence for its page and for the question before its sale; null for a firm that goes alone.</summary>
        public static string AllGo(TechDirector dir, string place)
        {
            string names = dir.SaleNames(place);
            return names != null ? TechText.Fill("reallife_exit_all_go", "names", names) : null;
        }

        /// <summary>The body of the game's confirm box for a sale paid in cash: the sale, the firms that go with it (<see cref="AllGo"/>, null for none), and who else is paid out of it.</summary>
        public static string CashBody(TechDirector dir, string firm, ExitOffer o, in SaleResult r, string all)
        {
            string partners = Partners(dir, r);
            return TechText.Fill(o.Hire ? "reallife_exit_confirm_hire_body" : "reallife_exit_confirm_accept_body", "firm", firm, "buyer", o.Name, "amount", TechText.Cents(dir.Level(o.Price)))
                + (all != null ? " " + all : string.Empty) + (partners != null ? " " + partners : string.Empty);
        }

        /// <summary>The body of the game's confirm box: the sale, the firms that go with it (<see cref="AllGo"/>, null for none), then every line of its terms.</summary>
        public static string ConfirmBody(TechDirector dir, string firm, ExitOffer o, TermPlan p, SaleResult r, int day, string all)
        {
            List<string> lines = Lines(dir, p, r, o, day, false);
            if (all != null)
            {
                lines.Insert(0, all);
            }
            string partners = Partners(dir, r);
            if (partners != null)
            {
                lines.Add(partners);
            }
            return TechText.Fill("reallife_terms_confirm_body", "firm", firm, "buyer", o.Name, "amount", TechText.Cents(dir.Level(o.Price)), "terms", string.Join("\n", lines.ToArray()));
        }

        /// <summary>The lines of a deal that stands: what it was, what it has paid, what is still to come, and where the written target is.</summary>
        public static List<string> DealLines(TechDirector dir, TermDeal d, int day)
        {
            var lines = new List<string>(6);
            CultureInfo inv = CultureInfo.InvariantCulture;
            TermWorld w = dir.TermWorldOf(d);
            lines.Add(TechText.Fill("reallife_terms_deal_head", "firm", d.Firm, "buyer", d.Buyer, "day", d.Day.ToString(inv), "price", TechText.Cents(dir.Level(d.Price)),
                "now", TechText.Cents(dir.Level(d.Now))));
            if (d.OnlyWaits)
            {
                if (d.Live)
                {
                    lines.Add(dir.HandWaitWords(d));
                }
                return lines;
            }
            if (d.Live && d.Sites.Count > 0)
            {
                lines.Add(TechText.Fill("reallife_exit_all_go", "names", dir.DealNames(d)));
            }
            switch (d.Kind)
            {
                case TermKind.Shares:
                    lines.Add(d.Open
                        ? TechText.Fill("reallife_terms_deal_shares", "shares", TechText.Whole(d.Shares), "days", SaleTermRules.LockLeft(d, day).ToString(inv), "day", d.LockTo.ToString(inv))
                        : TechText.T("reallife_terms_deal_shares_free"));
                    break;
                case TermKind.Slice:
                    lines.Add(TechText.Fill("reallife_terms_deal_stake", "stake", TechText.Mille(d.Mille), "worth", TechText.Cents(dir.Level(SaleTermRules.SliceWorth(d))),
                        "paid", TechText.Cents(dir.Level(d.Paid)), "day", d.EndDay.ToString(inv), "month", TechText.Cents(dir.Level(SaleTermRules.SliceMonth(d, w)))));
                    lines.Add(TechText.Fill("reallife_terms_deal_firm_now", "takings", TechText.Cents(dir.Level(SaleTermRules.Takings(d, w))), "then", TechText.Cents(dir.Level(d.Mrr0))));
                    break;
                case TermKind.Earn:
                    lines.Add(EarnLine(dir, d, w));
                    break;
                case TermKind.Boss:
                    lines.Add(TechText.Fill("reallife_terms_deal_boss", "salary", TechText.Cents(dir.Level(d.Salary)), "day", d.EndDay.ToString(inv), "vested", d.Vested.ToString(inv),
                        "years", d.Years.ToString(inv), "paid", TechText.Cents(dir.Level(d.Paid)), "strikes", d.Strikes.ToString(inv)));
                    if (d.EarnState == 0 && d.Further > 0)
                    {
                        lines.Add(EarnLine(dir, d, w));
                    }
                    break;
            }
            if (!d.Open)
            {
                if (d.Kind == TermKind.Boss && !d.Handed)
                {
                    // ended, not yet handed over: whose it is and who bears its costs until it is, and for a joint sale which of its firms is in the way
                    lines.Add(d.Sites.Count > 0 ? dir.HandWaitWords(d) : TechText.Fill("reallife_terms_deal_waiting", "buyer", d.Buyer));
                }
                lines.Add(TechText.T(d.State == TermState.Done ? "reallife_terms_deal_over_done" : d.State == TermState.Resigned ? "reallife_terms_deal_over_resigned"
                    : d.State == TermState.Dismissed ? "reallife_terms_deal_over_dismissed" : d.State == TermState.Gone ? "reallife_terms_deal_over_gone" : "reallife_terms_deal_over_lapsed"));
            }
            return lines;
        }

        private static string EarnLine(TechDirector dir, TermDeal d, in TermWorld w)
        {
            long have = SaleTermRules.Progress(d, w), aim = SaleTermRules.Aim(d);
            string progress = d.Measure == TermMeasure.Customers ? TechText.Whole(have) : TechText.Cents(dir.Level(have));
            return TechText.Fill("reallife_terms_deal_earn", "target", TargetWords(dir, d), "day", d.Due.ToString(CultureInfo.InvariantCulture), "now", progress,
                "pct", TechText.Mille(aim > 0 ? (int)Math.Min(9990L, have * 1000 / aim) : 0), "further", TechText.Cents(dir.Level(d.Further)));
        }
    }
}
