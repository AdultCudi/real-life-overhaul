using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The lines of a deal's page and of a product's "what clients see" card, as data (keys with their figures written), so the old interface and the kit draw the same words.</summary>
    public sealed class DeployPage
    {
        public string Client = string.Empty;
        public string TagKey = string.Empty;           // what the deal is for
        public string StageKey = string.Empty;
        public ViewTone StageTone;
        public ViewLine Brief;                         // the client's words
        public readonly List<ViewLine> Now = new List<ViewLine>(6);
        public readonly List<ViewLine> Forms = new List<ViewLine>(4);
        public readonly List<ViewLine> Terms = new List<ViewLine>(6);
        public readonly List<ViewLine> Marks = new List<ViewLine>(6);
        public readonly List<ViewLine> Result = new List<ViewLine>(4);
        public readonly List<ViewLine> Money = new List<ViewLine>(4);
    }

    /// <summary>
    /// What a deal's page and a product's card say, chosen once for both interfaces. Game-free: EconomyCheck builds every page offline. COST: a few small objects when a page is written, never per
    /// frame.
    /// </summary>
    public static class DeployViews
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>A mark as a figure out of ten with one decimal ("6.8"): thousandths over a hundred.</summary>
        public static string Ten(int thousandths)
        {
            int tenths = Math.Max(0, thousandths) / 100;
            return (tenths / 10).ToString(Inv) + "." + (tenths % 10).ToString(Inv);
        }

        private static ViewLine Say(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = key, Tone = tone, Pairs = pairs };

        public static string MarkKey(int mark)
        {
            switch (mark)
            {
                case (int)DeployMark.Accuracy: return "reallife_dep_mark_accuracy";
                case (int)DeployMark.Reliability: return "reallife_dep_mark_reliability";
                case (int)DeployMark.Security: return "reallife_dep_mark_security";
                default: return "reallife_dep_mark_price";
            }
        }

        public static string StageKey(DeployStage s)
        {
            switch (s)
            {
                case DeployStage.Offered: return "reallife_dep_stage_offered";
                case DeployStage.Pilot: return "reallife_dep_stage_pilot";
                case DeployStage.Active: return "reallife_dep_stage_active";
                case DeployStage.Ended: return "reallife_dep_stage_ended";
                case DeployStage.Declined: return "reallife_dep_stage_declined";
                case DeployStage.Lost: return "reallife_dep_stage_lost";
                case DeployStage.Cancelled: return "reallife_dep_stage_cancelled";
                default: return "reallife_dep_stage_lapsed";
            }
        }

        public static string FormKey(DeployForm f) => f == DeployForm.Royalty ? "reallife_dep_form_royalty" : f == DeployForm.Share ? "reallife_dep_form_share" : "reallife_dep_form_flat";

        public static string FormAboutKey(DeployForm f) => f == DeployForm.Royalty ? "reallife_dep_form_royalty_about" : f == DeployForm.Share ? "reallife_dep_form_share_about" : "reallife_dep_form_flat_about";

        public static string ClassKey(DeployClass c) => c == DeployClass.Department ? "reallife_dep_class_department" : c == DeployClass.Own ? "reallife_dep_class_own" : "reallife_dep_class_listed";

        public static ViewTone StageToneOf(DeployStage s) => s == DeployStage.Offered || s == DeployStage.Pilot || s == DeployStage.Active ? ViewTone.Good
            : s == DeployStage.Cancelled || s == DeployStage.Lost ? ViewTone.Bad : ViewTone.Warn;

        /// <summary>The four marks against what a brief asks, one line each: a warning where a mark falls short of the need.</summary>
        public static void Marks(List<ViewLine> into, in DeployMarks m, DeployBrief b, IStudioFormat t)
        {
            for (int k = 0; k < (int)DeployMark.Count; k++)
            {
                int fit = DeployRules.FitOf(m.Of(k), b.Need[k]);
                into.Add(Say("reallife_dep_mark_line", fit >= 1000 ? ViewTone.Plain : ViewTone.Warn, "mark", t.Text(MarkKey(k)), "have", Ten(m.Of(k)), "need", Ten(b.Need[k])));
            }
        }

        /// <summary>The three ways to be paid at the marks of today, each with what a year of it pays (the exclusive deal's 30 per cent on top is said apart).</summary>
        public static void Forms(List<ViewLine> into, Deployment d, DeployBrief b, int perf, int cycle, IStudioFormat t)
        {
            for (int f = 0; f < (int)DeployForm.Count; f++)
            {
                var form = (DeployForm)f;
                long year = DeployRules.YearPay(form, d.Value, perf, b, false, cycle);
                into.Add(Say("reallife_dep_forms_line", ViewTone.Plain, "form", t.Text(FormKey(form)), "amount", t.Money(year), "about", t.Text(FormAboutKey(form))));
            }
            into.Add(Say("reallife_dep_forms_extra", ViewTone.Plain, "more", t.Mille(DeployCatalogue.ExclusiveMore), "pilot", t.Mille(DeployCatalogue.PilotShare)));
        }

        /// <summary>
        /// A deal's whole page. <paramref name="marks"/> are the product's marks today (the figures it was signed at, for a deal that is over); <paramref name="desks"/> says whether the offer is
        /// answered at the desk; <paramref name="drift"/> and <paramref name="supportHave"/> are what the product and the engineers give it now.
        /// </summary>
        public static DeployPage Page(Deployment d, DeployBrief b, in DeployMarks marks, string firm, string product, int day, int cycle, int drift, bool desks, IStudioFormat t)
        {
            var page = new DeployPage { Client = d.ClientName, TagKey = b.TagKey, StageKey = StageKey(d.At), StageTone = StageToneOf(d.At) };
            page.Brief = Say(b.Key, ViewTone.Plain);
            string days = (d.Open ? d.OfferEnd : d.End).ToString(Inv);
            switch (d.At)
            {
                case DeployStage.Offered:
                    page.Now.Add(d.Renews > 0
                        ? Say("reallife_dep_now_renewal", ViewTone.Good, "client", d.ClientName, "product", product, "value", t.Money(d.Value), "day", days)
                        : Say(desks ? "reallife_dep_now_offered_desk" : "reallife_dep_now_offered_here", ViewTone.Good, "client", d.ClientName, "product", product, "firm", firm, "day", days));
                    break;
                case DeployStage.Pilot:
                    page.Now.Add(Say("reallife_dep_now_pilot", ViewTone.Plain, "client", d.ClientName, "day", (d.Start + FirmsCatalogue.MonthDays).ToString(Inv), "keep", Ten(DeployCatalogue.PilotKeep)));
                    break;
                case DeployStage.Active:
                    page.Now.Add(Say("reallife_dep_now_active", ViewTone.Good, "product", product, "client", d.ClientName, "day", days));
                    break;
                case DeployStage.Ended:
                    page.Now.Add(Say((d.Told & Deployment.ToldPilotLeft) != 0 ? "reallife_dep_now_pilot_left" : (d.Told & Deployment.ToldByPlayer) != 0 ? "reallife_dep_now_by_player"
                        : "reallife_dep_now_ended", ViewTone.Plain, "client", d.ClientName, "day", d.Closed.ToString(Inv)));
                    break;
                case DeployStage.Cancelled:
                    page.Now.Add(Say("reallife_dep_now_cancelled", ViewTone.Bad, "client", d.ClientName, "day", d.Closed.ToString(Inv)));
                    break;
                case DeployStage.Declined:
                    page.Now.Add(Say("reallife_dep_now_declined", ViewTone.Plain, "client", d.ClientName, "day", d.Closed.ToString(Inv)));
                    break;
                case DeployStage.Lost:
                    page.Now.Add(Say("reallife_dep_now_lost", ViewTone.Warn, "client", d.ClientName, "day", d.Closed.ToString(Inv)));
                    break;
                default:
                    page.Now.Add(Say("reallife_dep_now_lapsed", ViewTone.Warn, "client", d.ClientName, "day", d.Closed.ToString(Inv)));
                    break;
            }
            if (d.Running)
            {
                int need = DeployRules.SupportOf(d);
                page.Now.Add(d.Short > 0
                    ? Say("reallife_dep_support_short", ViewTone.Warn, "points", need.ToString(Inv), "days", d.Short.ToString(Inv), "loss", t.Mille(DeployRules.ShortLoss(d.Short)))
                    : Say("reallife_dep_support", ViewTone.Plain, "points", need.ToString(Inv)));
                if (drift > 0)
                {
                    page.Now.Add(Say("reallife_dep_drift", ViewTone.Warn, "pct", t.Mille(drift)));
                }
            }
            if (d.Open)
            {
                Forms(page.Forms, d, b, DeployRules.Perf0(marks, b), cycle, t);
            }
            page.Terms.Add(Say("reallife_dep_terms_value", ViewTone.Plain, "value", t.Money(d.Value), "months", DeployCatalogue.TermMonths.ToString(Inv), "class", t.Text(ClassKey(d.K))));
            if (!d.Open)
            {
                page.Terms.Add(Say("reallife_dep_terms_form", ViewTone.Plain, "form", t.Text(FormKey((DeployForm)d.Form)), "about", t.Text(FormAboutKey((DeployForm)d.Form))));
                page.Terms.Add(Say("reallife_dep_terms_term", ViewTone.Plain, "start", d.Start.ToString(Inv), "end", d.End.ToString(Inv)));
                if (d.Exclusive)
                {
                    page.Terms.Add(Say("reallife_dep_terms_exclusive", ViewTone.Plain, "more", t.Mille(DeployCatalogue.ExclusiveMore)));
                }
                if (d.Pilot)
                {
                    page.Terms.Add(Say("reallife_dep_terms_pilot", ViewTone.Plain, "share", t.Mille(DeployCatalogue.PilotShare)));
                }
            }
            page.Terms.Add(d.Lag > 0 ? Say("reallife_dep_terms_lag", ViewTone.Plain, "client", d.ClientName, "days", d.Lag.ToString(Inv))
                : Say("reallife_dep_terms_lag_own", ViewTone.Plain, "client", d.ClientName));
            int shown = d.Open || d.Running ? DeployRules.Perf0(marks, b) : d.Perf0;
            page.Marks.Add(Say("reallife_dep_marks_rating", ViewTone.Plain, "perf", Ten(shown)));
            Marks(page.Marks, marks, b, t);
            if (d.Running || d.Over && d.PerfDays > 0)
            {
                page.Result.Add(Say("reallife_dep_result_line", d.Perf < DeployCatalogue.FloorPerf ? ViewTone.Bad : d.Perf < DeployCatalogue.PilotKeep ? ViewTone.Warn : ViewTone.Good,
                    "perf", Ten(d.Perf), "average", Ten(d.Average), "days", d.PerfDays.ToString(Inv)));
                if (d.Running && d.Weak > 0)
                {
                    page.Result.Add(Say("reallife_dep_result_floor", ViewTone.Bad, "floor", Ten(DeployCatalogue.FloorPerf), "days", d.Weak.ToString(Inv), "limit", DeployCatalogue.FloorDays.ToString(Inv)));
                }
            }
            if (d.Bills > 0 || d.Owed > 0 || d.Paid > 0)
            {
                page.Money.Add(Say("reallife_dep_money_paid", ViewTone.Plain, "paid", t.Money(d.Paid), "owed", t.Money(d.Owed), "day", d.PayDay.ToString(Inv)));
            }
            else
            {
                page.Money.Add(Say("reallife_dep_money_none", ViewTone.Plain));
            }
            if (d.Running)
            {
                int next = d.Form == (int)DeployForm.Flat ? d.LastBilled + FirmsCatalogue.MonthDays : d.LastBilled + FirmsCatalogue.MonthDays;
                page.Money.Add(Say("reallife_dep_money_next", ViewTone.Plain, "amount", t.Money(DeployRules.NextBill(d, cycle)), "day", Math.Min(next, d.End).ToString(Inv)));
            }
            return page;
        }

        // ---------------------------------------------------------------- a product's card

        /// <summary>
        /// "What clients see" on a product's page: why it is not offered at all (a game, an app, a consumer product, too few features), or its four marks, up to three clients that would take it or
        /// come near (with the mark that falls short) and how many deals it has at work.
        /// </summary>
        public static void Card(List<ViewLine> into, Product p, Firm firm, in DeployMarks m, DeployFile f, int day, IStudioFormat t)
        {
            bool kind = (DeployCatalogue.AllKinds & (1 << p.Kind)) != 0 && (p.Segment == (int)Segment.Business || p.Segment == (int)Segment.Enterprise);
            if (!kind || DeployRules.Lanes(firm) == 0)
            {
                into.Add(Say("reallife_dep_card_kinds", ViewTone.Plain, "features", DeployCatalogue.MinFeatures.ToString(Inv)));
                return;
            }
            into.Add(Say("reallife_dep_card_marks", ViewTone.Plain, "accuracy", Ten(m.Accuracy), "reliability", Ten(m.Reliability), "security", Ten(m.Security), "price", Ten(m.Price)));
            if (p.Features < DeployCatalogue.MinFeatures)
            {
                into.Add(Say("reallife_dep_card_features", ViewTone.Warn, "least", DeployCatalogue.MinFeatures.ToString(Inv), "have", p.Features.ToString(Inv)));
            }
            else if (!p.Live)
            {
                into.Add(Say("reallife_dep_card_sale", ViewTone.Warn));
            }
            else
            {
                Candidates(into, p, firm, m, t);
            }
            int work = f != null ? f.AtWork(p.Id) : 0;
            into.Add(work > 0 ? Say("reallife_dep_card_work", ViewTone.Good, "count", work.ToString(Inv)) : Say("reallife_dep_card_work_none", ViewTone.Plain));
        }

        // Up to three clients the product would be offered to (a brief it meets on every mark), the best fit first; with none, the nearest it comes with the mark that falls short.
        private static void Candidates(List<ViewLine> into, Product p, Firm firm, in DeployMarks m, IStudioFormat t)
        {
            int lanes = DeployRules.Lanes(firm);
            var best = new DeployBrief[3];
            var fits = new int[3];
            for (int i = 0; i < DeployCatalogue.Briefs.Length; i++)
            {
                DeployBrief b = DeployCatalogue.Briefs[i];
                if ((lanes & (1 << (int)b.Lane)) == 0 || (b.Kinds & (1 << p.Kind)) == 0)
                {
                    continue;
                }
                int fit = DeployRules.Nearest(m, b);
                for (int k = 0; k < best.Length; k++)
                {
                    if (best[k] == null || fit > fits[k])
                    {
                        for (int j = best.Length - 1; j > k; j--)
                        {
                            best[j] = best[j - 1];
                            fits[j] = fits[j - 1];
                        }
                        best[k] = b;
                        fits[k] = fit;
                        break;
                    }
                }
            }
            bool any = false;
            for (int k = 0; k < best.Length && best[k] != null; k++)
            {
                DeployBrief b = best[k];
                string who = b.Class == DeployClass.Department ? b.Name : t.Text(DeployCatalogue.TradeKey(b.Trade));
                int worst = DeployRules.Short(m, b);
                if (worst < 0)
                {
                    into.Add(Say("reallife_dep_card_takes", ViewTone.Good, "who", who, "tag", t.Text(b.TagKey)));
                    any = true;
                }
                else
                {
                    into.Add(Say("reallife_dep_card_short", ViewTone.Warn, "who", who, "tag", t.Text(b.TagKey), "mark", t.Text(MarkKey(worst)), "need", Ten(b.Need[worst]),
                        "have", Ten(m.Of(worst))));
                }
            }
            if (!any)
            {
                into.Add(Say("reallife_dep_card_none", ViewTone.Warn));
            }
        }
    }
}
