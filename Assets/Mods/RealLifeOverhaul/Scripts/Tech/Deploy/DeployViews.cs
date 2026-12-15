using System;
using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.Markets;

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
        public readonly List<ViewLine> Rivals = new List<ViewLine>(4);
        public readonly List<ViewLine> History = new List<ViewLine>(6);   // each billed month, newest first
        public bool CallWaits;                         // an incident call waits: the page offers the answer when there is no desk
        public int CallDay;                            // the last day of that call
    }

    /// <summary>
    /// What a deal's page needs of the world outside the deal: what the product reaches at the client, what an own business has been given, and the rivals at
    /// the client. Built by the director.
    /// </summary>
    public sealed class DeployOutside
    {
        public long Covered;            // cents a year of the client's business the product reaches
        public int Footfall;            // per cent more customers written at an own business now
        public bool FootfallOn;         // business pressure runs, so an own business's customers are really written
        public bool RivalsOn;           // the tech markets run, so there are rival products
        public RivalCard Card;          // the rivals at this client, or null for an own business or with the rival side off
        public int Day;                 // today
        public bool PlainOnly;          // an offer that cannot be exclusive: its client is the player's own, a small company, or the product already holds the trade exclusively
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
            int tenths = Math.Max(0, thousandths) / 10;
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

        /// <summary>A share in thousandths as a per cent with a decimal ("5.6%").</summary>
        public static string Pct(int thousandths)
        {
            int abs = Math.Abs(thousandths);
            return (thousandths < 0 ? "-" : string.Empty) + (abs / 10).ToString(Inv) + "." + (abs % 10).ToString(Inv) + "%";
        }

        /// <summary>Basis points as a signed per cent with two decimals ("+0.15%", "-0.35%").</summary>
        public static string Bp(int bp)
        {
            int abs = Math.Abs(bp);
            return (bp < 0 ? "-" : "+") + (abs / 100).ToString(Inv) + "." + (abs % 100).ToString("00", Inv) + "%";
        }

        /// <summary>The key of a department's own words for what a Lift product does for it, or the general one for a company.</summary>
        public static string EffectKey(DeployBrief b)
        {
            switch (b.Id)
            {
                case 1101: return "reallife_dep_effect_1101";
                case 1102: return "reallife_dep_effect_1102";
                case 1103: return "reallife_dep_effect_1103";
                case 1105: return "reallife_dep_effect_1105";
                case 1107: return "reallife_dep_effect_1107";
                case 1108: return "reallife_dep_effect_1108";
                case 1110: return "reallife_dep_effect_1110";
                case 1111: return "reallife_dep_effect_1111";
                case 1112: return "reallife_dep_effect_1112";
                case 1113: return "reallife_dep_effect_1113";
                case 1114: return "reallife_dep_effect_1114";
                default: return "reallife_dep_effect_lift_listed";
            }
        }

        public static string FormKey(DeployForm f) => f == DeployForm.Royalty ? "reallife_dep_form_royalty" : f == DeployForm.Share ? "reallife_dep_form_share" : "reallife_dep_form_flat";

        public static string FormAboutKey(DeployForm f) =>
            f == DeployForm.Royalty ? "reallife_dep_form_royalty_about" : f == DeployForm.Share ? "reallife_dep_form_share_about" : "reallife_dep_form_flat_about";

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
        public static DeployPage Page(Deployment d, DeployBrief b, in DeployMarks marks, string firm, string product, int day, int cycle, int drift, bool desks, IStudioFormat t,
            DeployOutside outside = null)
        {
            var page = new DeployPage { Client = d.ClientName, TagKey = b.TagKey, StageKey = StageKey(d.At), StageTone = StageToneOf(d.At) };
            page.Brief = d.K == DeployClass.Own ? Say("reallife_dep_brief_own", ViewTone.Plain, "client", d.ClientName, "tag", t.Text(b.TagKey)) : Say(b.Key, ViewTone.Plain);
            string days = (d.Open ? d.OfferEnd : d.End).ToString(Inv);
            switch (d.At)
            {
                case DeployStage.Offered:
                    page.Now.Add(d.Renews > 0
                        ? Say("reallife_dep_now_renewal", ViewTone.Good, "client", d.ClientName, "product", product, "value", t.Money(d.Value), "day", days)
                        : Say(desks ? "reallife_dep_now_offered_desk" : "reallife_dep_now_offered_here", ViewTone.Good, "client", d.ClientName, "product", product, "firm", firm, "day", days));
                    break;
                case DeployStage.Pilot:
                    page.Now.Add(Say("reallife_dep_now_pilot", ViewTone.Plain, "client", d.ClientName, "day", (d.Start + FirmsCatalogue.MonthDays).ToString(Inv),
                        "keep", Ten(DeployCatalogue.PilotKeep)));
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
            if (DeployRules.CallOpen(d, day))
            {
                page.CallWaits = true;
                page.CallDay = d.CallBy;
                page.Now.Add(Say(desks ? "reallife_dep_now_call_desk" : "reallife_dep_now_call_here", ViewTone.Bad, "client", d.ClientName, "product", product, "firm", firm,
                    "day", d.CallBy.ToString(Inv)));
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
            if (d.Open && outside != null && outside.PlainOnly)
            {
                page.Terms.Add(Say("reallife_dep_terms_plain_only", ViewTone.Plain, "client", d.ClientName));
            }
            if (d.Signed)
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
                    page.Result.Add(Say("reallife_dep_result_floor", ViewTone.Bad, "floor", Ten(DeployCatalogue.FloorPerf), "days", d.Weak.ToString(Inv),
                            "limit", DeployCatalogue.FloorDays.ToString(Inv)));
                }
            }
            Effects(page.Result, d, b, marks, product, outside, t);
            Failure(page.Result, d, b, product, t);
            History(page.History, d, t);
            Rivals(page.Rivals, d, b, marks, outside, t);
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
                int next = d.LastBilled + FirmsCatalogue.MonthDays;
                if (d.Form != (int)DeployForm.Flat || next < d.End)   // a flat licence is billed in advance: its last month was billed a month before the end, and nothing falls on the end day
                {
                    page.Money.Add(Say("reallife_dep_money_next", ViewTone.Plain, "amount", t.Money(DeployRules.NextBill(d, cycle)), "day", Math.Min(next, d.End).ToString(Inv)));
                }
            }
            return page;
        }

        // ---------------------------------------------------------------- what the deal does to the client

        /// <summary>
        /// What the product does for the client, in the figures that moved: an offer says what it would lift; a deal at work says what the client gains
        /// (customers at an own business, the lift on the covered
        /// base for a company or a department in the department's own words), what a Shield product has kept off, what it has gained in all, how the market and the public took it.
        /// </summary>
        public static void Effects(List<ViewLine> into, Deployment d, DeployBrief b, in DeployMarks marks, string product, DeployOutside o, IStudioFormat t)
        {
            long covered = o != null ? o.Covered : 0;
            string client = d.ClientName;
            if (d.Open)
            {
                int lift = b.Lane == DeployLane.Lift ? UpliftPreview(d, b, marks) : 0;
                if (lift > 0 && covered > 0)
                {
                    into.Add(Say("reallife_dep_effect_preview", ViewTone.Plain, "client", client, "pct", Pct(lift), "amount", t.Money(DeployRules.GainMonth(covered, lift))));
                }
                return;
            }
            if (d.Running)
            {
                int lift = DeployRules.LiftOf(d, b);
                if (b.Lane == DeployLane.Shield)
                {
                    into.Add(d.Attempts > 0
                        ? Say("reallife_dep_effect_shield", d.Incidents > d.Contained ? ViewTone.Warn : ViewTone.Plain, "client", client, "attempts", d.Attempts.ToString(Inv),
                            "repelled", d.Repelled.ToString(Inv), "contained", d.Contained.ToString(Inv), "incidents", (d.Incidents - d.Contained).ToString(Inv))
                        : Say("reallife_dep_effect_shield_quiet", ViewTone.Plain, "client", client));
                }
                else if (d.K == DeployClass.Own)
                {
                    into.Add(o != null && o.FootfallOn
                        ? Say("reallife_dep_effect_lift_own", ViewTone.Good, "client", client, "pct", (o.Footfall).ToString(Inv), "product", product)
                        : Say("reallife_dep_effect_own_off", ViewTone.Warn, "client", client));
                }
                else
                {
                    into.Add(Say(d.K == DeployClass.Department ? EffectKey(b) : "reallife_dep_effect_lift_listed", ViewTone.Good, "client", client, "product", product, "pct", Pct(lift),
                        "amount", t.Money(DeployRules.GainMonth(covered, lift))));
                }
            }
            if (d.Gain > 0 && (d.Running || d.Over))
            {
                into.Add(Say("reallife_dep_effect_gain", ViewTone.Plain, "client", client, "gain", t.Money(d.Gain)));
            }
            if (d.Mood != 0)
            {
                into.Add(Say("reallife_dep_effect_mood", d.Mood > 0 ? ViewTone.Good : ViewTone.Warn, "client", client, "move", Bp(d.Mood)));
            }
            if (d.Fame != 0)
            {
                into.Add(Say("reallife_dep_effect_fame", d.Fame > 0 ? ViewTone.Good : ViewTone.Warn, "client", client, "points", (d.Fame > 0 ? "+" : string.Empty) + d.Fame.ToString(Inv)));
            }
        }

        /// <summary>
        /// What went wrong at the client: for a growth product the attacks and what became of them (a security product's are said with its effect), what the incidents cost the client, and the
        /// suits it has brought. Nothing for an offer or a deal that has met no attack.
        /// </summary>
        public static void Failure(List<ViewLine> into, Deployment d, DeployBrief b, string product, IStudioFormat t)
        {
            if (d.Open)
            {
                return;
            }
            string client = d.ClientName;
            int through = d.Incidents - d.Contained;
            if (b.Lane == DeployLane.Lift && d.Attempts > 0)
            {
                into.Add(Say("reallife_dep_result_hacks", through > 0 ? ViewTone.Warn : ViewTone.Plain, "client", client, "attempts", d.Attempts.ToString(Inv), "repelled", d.Repelled.ToString(Inv),
                    "contained", d.Contained.ToString(Inv), "incidents", through.ToString(Inv)));
            }
            if (d.Loss > 0)
            {
                into.Add(Say(d.K == DeployClass.Own ? "reallife_dep_result_loss_own" : "reallife_dep_result_loss", ViewTone.Warn, "client", client, "loss", t.Money(d.Loss), "product", product));
            }
            if (d.Claims > 0)
            {
                into.Add(Say("reallife_dep_result_claims", ViewTone.Bad, "client", client, "count", d.Claims.ToString(Inv)));
            }
        }

        /// <summary>The month by month list of a deal: each bill's day, the month's average result, what was billed, the attacks and those that got through. Newest first.</summary>
        public static void History(List<ViewLine> into, Deployment d, IStudioFormat t)
        {
            for (int i = d.Months.Count - 1; i >= 0; i--)
            {
                DeployMonth m = d.Months[i];
                into.Add(Say("reallife_dep_history_line", m.Hits > 0 || m.Average < DeployCatalogue.BadPerf ? ViewTone.Warn : m.Average >= DeployCatalogue.GoodPerf ? ViewTone.Good : ViewTone.Plain,
                    "day", m.Day.ToString(Inv), "average", Ten(m.Average), "amount", t.Money(m.Billed), "tries", m.Tries.ToString(Inv), "hits", m.Hits.ToString(Inv)));
            }
        }

        // The lift an offer would give at the marks it is made at: the brief's most in proportion to the result of those marks, held at an own business to what its customers can rise by.
        private static int UpliftPreview(Deployment d, DeployBrief b, in DeployMarks marks)
        {
            int up = DeployRules.UpliftOf(b, DeployRules.Perf0(marks, b));
            return d.K == DeployClass.Own ? DeployRules.OwnLift(up) : up;
        }

        /// <summary>
        /// What the rivals do at this client: who runs the work now and how it rates against the product, when the client looks around, the best rival product
        /// for the work, who took a lapsed offer.
        /// </summary>
        public static void Rivals(List<ViewLine> into, Deployment d, DeployBrief b, in DeployMarks marks, DeployOutside o, IStudioFormat t)
        {
            if (d.K == DeployClass.Own)
            {
                return;
            }
            if (o == null || !o.RivalsOn || o.Card == null)
            {
                into.Add(Say("reallife_dep_rival_off", ViewTone.Plain));
                return;
            }
            RivalCard c = o.Card;
            string client = d.ClientName;
            string mine = Ten(d.Open || d.Running ? DeployRules.Perf0(marks, b) : d.Perf0);
            if (d.At == DeployStage.Lost && c.Took != null)
            {
                into.Add(Say("reallife_dep_rival_took", ViewTone.Warn, "client", client, "tool", c.Took.Title, "rival", c.Took.Name, "perf", Ten(c.TookPerf), "mine", mine));
            }
            else if (d.At == DeployStage.Lost)
            {
                into.Add(Say("reallife_dep_rival_took_gone", ViewTone.Warn, "client", client));
            }
            if (c.Incumbent != null && d.At != DeployStage.Lost)
            {
                into.Add(d.Running
                    ? Say("reallife_dep_rival_before", ViewTone.Plain, "client", client, "tool", c.Incumbent.Title, "rival", c.Incumbent.Name, "perf", Ten(c.IncumbentPerf))
                    : Say("reallife_dep_rival_runs", c.IncumbentPerf >= DeployCatalogue.IncumbentWeak ? ViewTone.Warn : ViewTone.Good, "client", client, "tool", c.Incumbent.Title,
                        "rival", c.Incumbent.Name, "perf", Ten(c.IncumbentPerf), "mine", mine));
                if (d.Open)
                {
                    into.Add(c.InWindow
                        ? Say("reallife_dep_rival_window_now", ViewTone.Good, "client", client, "day", c.WindowTo.ToString(Inv))
                        : Say("reallife_dep_rival_window", ViewTone.Plain, "client", client, "from", c.WindowFrom.ToString(Inv), "weak", Ten(DeployCatalogue.IncumbentWeak)));
                }
            }
            else if (c.Incumbent == null && d.At != DeployStage.Lost)
            {
                into.Add(Say("reallife_dep_rival_none", ViewTone.Plain, "client", client));
            }
            if (c.Best != null)
            {
                into.Add(Say("reallife_dep_rival_best", ViewTone.Plain, "tool", c.Best.Title, "rival", c.Best.Name, "perf", Ten(c.BestPerf), "mine", mine));
            }
        }

        // ---------------------------------------------------------------- a product's card

        /// <summary>
        /// "What clients see" on a product's page: why it is not offered at all (a game, an app, a consumer product, too few features, the firms' books full), or its four marks, up to three clients that would take it or
        /// come near (with the mark that falls short) and how many deals it has at work.
        /// </summary>
        public static void Card(List<ViewLine> into, Product p, Firm firm, in DeployMarks m, DeployFile f, int day, IStudioFormat t, SectorFile world = null)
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
                if (f != null && f.Deals.Count >= DeployCatalogue.OffersRoom)
                {
                    into.Add(Say("reallife_dep_card_full", ViewTone.Warn, "room", DeployCatalogue.OffersRoom.ToString(Inv)));
                }
                Candidates(into, p, firm, m, f, world, day, t);
            }
            int work = f != null ? f.AtWork(p.Id) : 0;
            into.Add(work > 0 ? Say("reallife_dep_card_work", ViewTone.Good, "count", work.ToString(Inv)) : Say("reallife_dep_card_work_none", ViewTone.Plain));
        }

        // Up to three clients the product would be offered to (a brief it meets on every mark), the best fit first; with none, the nearest it comes with the mark that falls short.
        private static void Candidates(List<ViewLine> into, Product p, Firm firm, in DeployMarks m, DeployFile mine, SectorFile world, int day, IStudioFormat t)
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
                    Runs(into, b, who, mine, world, day, t);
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

        // Who runs the work a client of the brief would give the product today: for a department the one client's answer (nobody, a rival's product, or the player's own deal), for a trade how
        // many of its companies are served by a rival's product and how many by the player's. Said only with the rival side on (a world to read), where a client may already be served.
        private static void Runs(List<ViewLine> into, DeployBrief b, string who, DeployFile mine, SectorFile world, int day, IStudioFormat t)
        {
            if (world == null)
            {
                return;
            }
            if (b.Class == DeployClass.Department)
            {
                RivalProduct r = DeployRules.Incumbent(world, DeployClass.Department, b.Id, b, day);
                if (mine != null && DeployRules.Held(mine, DeployClass.Department, b.Id, string.Empty, b.Lane, day, 0))
                {
                    into.Add(Say("reallife_dep_card_runs_mine", ViewTone.Plain, "who", who));
                }
                else if (r != null)
                {
                    into.Add(Say("reallife_dep_card_runs_rival", ViewTone.Plain, "who", who, "rival", r.Name, "tool", r.Title));
                }
                else
                {
                    into.Add(Say("reallife_dep_card_runs_none", ViewTone.Plain, "who", who));
                }
                return;
            }
            CompanyDef[] pool = ClientFilter.Pool(b.Trade);
            int total = 0, rivals = 0, yours = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                if ((int)DeployCatalogue.SizeOf(pool[i].Size) < b.SizeLeast)
                {
                    continue;
                }
                total++;
                if (mine != null && DeployRules.Held(mine, DeployClass.Listed, pool[i].Id, string.Empty, b.Lane, day, 0))
                {
                    yours++;
                }
                else if (DeployRules.Incumbent(world, DeployClass.Listed, pool[i].Id, b, day) != null)
                {
                    rivals++;
                }
            }
            if (total > 0)
            {
                into.Add(rivals + yours == 0 ? Say("reallife_dep_card_runs_trade_none", ViewTone.Plain, "who", who, "total", total.ToString(Inv))
                    : Say("reallife_dep_card_runs_trade", ViewTone.Plain, "who", who, "total", total.ToString(Inv), "rivals", rivals.ToString(Inv), "yours", yours.ToString(Inv)));
            }
        }
    }
}
