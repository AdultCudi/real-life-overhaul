using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Tech;

// The lawyer's reading of an offer for a firm (flag --sale-review; Scripts/Tech/Venture/SaleReviewRules.cs, SaleReviewText.cs, TechDirector.SaleReview.cs, Wiring.ExitLinks.cs, the exits
// pages of both
// interfaces): every case of the rules gives its line, a contract's loss is never negative nor over the grant and is nothing in its last year, Law under the bar gives words without a
// figure and Law at
// it gives the figures, the same facts give the same lines and are not changed, the layering holds, the desk's session is one step of three, and every text is there and fits. Game-free.
internal static partial class Program
{
    private static void SaleReviewChecks()
    {
        SaleReviewTitleChecks();
        SaleReviewSignChecks();
        SaleReviewLeaveChecks();
        SaleReviewBossLossChecks();
        SaleReviewFiguresChecks();
        SaleReviewPureChecks();
        SaleReviewSourceChecks();
        SaleReviewTextChecks();
    }

    private static ReviewFacts ReviewBase(int kind = TermKind.Cash)
    {
        return new ReviewFacts
        {
            Kind = kind, PlanOk = true, Price = 1000000000L, Deferred = 300000000L, Grant = 400000000L, Further = 200000000L, Least = 4000000L, Years = 4,
                LockDays = SaleTermCatalogue.ShareLockDays,
            Mille = 200, Day = 100, Lapse = 130, Cap = 3000000000L, BuyerStartup = true, SharesBuyable = true, CanBoss = true, BuyerCash = 2000000000L
        };
    }

    private static bool ReviewHas(List<ReviewLine> lines, string key)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Key == key)
            {
                return true;
            }
        }
        return false;
    }

    private static bool ReviewNoMoney(List<ReviewLine> lines)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            ReviewLine l = lines[i];
            if (l.A != 0L || l.B != 0L || l.C != 0L || l.M != 0)
            {
                return false;
            }
        }
        return true;
    }

    private static void SaleReviewTitleChecks()
    {
        ReviewFacts f = ReviewBase();
        List<ReviewLine> clean = SaleReviewRules.Read(f, ReviewTopic.Title, true);
        Check(clean.Count == 2 && clean[0].Key == ReviewKeys.TitleClear && clean[1].Key == ReviewKeys.TitleFree && !clean[0].Warn, "sale review: a clean title and no investors says both");
        f.Kind = TermKind.Boss;
        f.HandRefusal = "reallife_svc_refuse_inside";
        Check(SaleReviewRules.Read(f, ReviewTopic.Title, true)[0].Key == ReviewKeys.TitleBoss, "sale review: a contract hands nothing over now, so nothing is said to stand in the way");
        string[] refusals = { "reallife_svc_refuse_inside", "reallife_svc_refuse_vehicle", "reallife_svc_refuse_gift", "reallife_svc_refuse_busy", "reallife_svc_refuse_stock",
            "reallife_svc_refuse_lot" };
        var waits = new HashSet<string>();
        foreach (string r in refusals)
        {
            ReviewFacts b = ReviewBase();
            b.HandRefusal = r;
            ReviewLine l = SaleReviewRules.Read(b, ReviewTopic.Title, true)[0];
            Check(l.Key == ReviewKeys.TitleBlock && l.Warn && l.Sub == SaleTermRules.WaitKey(r) && l.Sub != "reallife_terms_wait_other", "sale review: the hand-over refusal " + r +
                " is named as what stands in the way");
            waits.Add(l.Sub);
        }
        Check(waits.Count == 5, "sale review: the six refusals come to the five words the sale already has (stock and lot share one)");
        ReviewFacts paid = ReviewBase();
        paid.Owed = 300000000L;
        paid.Paid = 300000000L;
        List<ReviewLine> p = SaleReviewRules.Read(paid, ReviewTopic.Title, true);
        Check(ReviewHas(p, ReviewKeys.TitlePaid) && !ReviewHas(p, ReviewKeys.TitleFree) && p[1].A == paid.Owed && p[1].B == paid.Paid && !p[1].Warn,
            "sale review: investors paid in full say what they are owed and paid");
        ReviewFacts gap = paid;
        gap.Paid = 200000000L;
        gap.Gap = 100000000L;
        List<ReviewLine> g = SaleReviewRules.Read(gap, ReviewTopic.Title, true);
        Check(ReviewHas(g, ReviewKeys.TitleGap) && g[1].Warn && g[1].C == gap.Gap, "sale review: a gap in what the investors are owed warns, with the figure of the gap");
        ReviewFacts fraud = gap;
        fraud.Fraud = true;
        fraud.Taken = 50000000L;
        List<ReviewLine> fr = SaleReviewRules.Read(fraud, ReviewTopic.Title, true);
        Check(ReviewHas(fr, ReviewKeys.TitleFraud) && !ReviewHas(fr, ReviewKeys.TitleGap) && fr[1].Warn && fr[1].A == fraud.Taken && fr[1].B == fraud.Gap,
            "sale review: money taken from the firm is told before the sale, with a claim and a charge, not after it");
    }

    private static void SaleReviewSignChecks()
    {
        ReviewFacts f = ReviewBase();
        List<ReviewLine> s = SaleReviewRules.Read(f, ReviewTopic.Sign, true);
        Check(s[0].Key == ReviewKeys.SignLapse && s[0].N == 130 && s[1].Key == ReviewKeys.SignBuyerCash && !s[1].Warn && s[2].Key == ReviewKeys.SignNone,
            "sale review: a standing offer says its last day and that a buyer with the cash can pay");
        f.AgreedLapse = 125;
        Check(SaleReviewRules.Read(f, ReviewTopic.Sign, true)[0].Key == ReviewKeys.SignAgreed && SaleReviewRules.Read(f, ReviewTopic.Sign, true)[0].N == 125,
            "sale review: an agreed sale says the day it lapses, not the offer's");
        f.BuyerCash = f.Price - 1;
        List<ReviewLine> poor = SaleReviewRules.Read(f, ReviewTopic.Sign, true);
        Check(poor[1].Key == ReviewKeys.SignBuyerShort && poor[1].Warn, "sale review: a buyer a cent short of the price cannot pay");
        f.BuyerCash = f.Price;
        Check(SaleReviewRules.Read(f, ReviewTopic.Sign, true)[1].Key == ReviewKeys.SignBuyerCash, "sale review: a buyer with exactly the price can pay");
        f.BuyerStartup = false;
        Check(SaleReviewRules.Read(f, ReviewTopic.Sign, true)[1].Key == ReviewKeys.SignListedShares, "sale review: a listed buyer whose stock can be bought can pay part in shares");
        f.SharesBuyable = false;
        Check(SaleReviewRules.Read(f, ReviewTopic.Sign, true)[1].Key == ReviewKeys.SignListedCash, "sale review: a listed buyer whose stock cannot be bought pays in cash");
        f.Kind = TermKind.Boss;
        Check(SaleReviewRules.Read(f, ReviewTopic.Sign, true)[2].Key == ReviewKeys.SignBossOk, "sale review: a contract that can be made says so");
        f.CanBoss = false;
        ReviewLine no = SaleReviewRules.Read(f, ReviewTopic.Sign, true)[2];
        Check(no.Key == ReviewKeys.SignBossNo && no.Warn && no.Sub == SaleTermRules.WhyBoss, "sale review: a contract that cannot be made warns and gives the sale's own reason");
    }

    private static void SaleReviewLeaveChecks()
    {
        Check(SaleReviewRules.Read(ReviewBase(TermKind.Cash), ReviewTopic.Leave, true)[0].Key == ReviewKeys.LeaveCash, "sale review: leaving after a cash sale costs nothing and says so");
        List<ReviewLine> sh = SaleReviewRules.Read(ReviewBase(TermKind.Shares), ReviewTopic.Leave, true);
        Check(sh.Count == 1 && sh[0].Key == ReviewKeys.LeaveShares && sh[0].N == SaleTermCatalogue.ShareLockDays && sh[0].A == 300000000L,
            "sale review: shares say their lock-up and the part locked");
        List<ReviewLine> sl = SaleReviewRules.Read(ReviewBase(TermKind.Slice), ReviewTopic.Leave, true);
        Check(sl.Count == 1 && sl[0].Key == ReviewKeys.LeaveSlice && sl[0].M == 200 && sl[0].A == 3000000000L && sl[0].N == SaleTermCatalogue.SliceTermDays / SaleTermCatalogue.YearDays,
            "sale review: a slice says its stake, its years and its cap");
        List<ReviewLine> en = SaleReviewRules.Read(ReviewBase(TermKind.Earn), ReviewTopic.Leave, true);
        Check(en.Count == 1 && en[0].Key == ReviewKeys.LeaveEarn && en[0].Warn && en[0].A == 300000000L && en[0].B == 200000000L && en[0].N == SaleTermCatalogue.EarnDays,
            "sale review: an earn-out says the sum at risk and the prize");
        foreach (int kind in new[] { TermKind.Shares, TermKind.Slice, TermKind.Earn, TermKind.Boss })
        {
            ReviewFacts off = ReviewBase(kind);
            off.PlanOk = false;
            off.PlanWhy = SaleTermRules.WhyOpen;
            List<ReviewLine> o = SaleReviewRules.Read(off, ReviewTopic.Leave, true);
            Check(o.Count == 1 && o[0].Key == ReviewKeys.LeaveOff && o[0].Warn && o[0].Sub == SaleTermRules.WhyOpen, "sale review: terms that cannot be made now (kind " + kind +
                ") say why and nothing more");
        }
        ReviewFacts offCash = ReviewBase(TermKind.Cash);
        offCash.PlanOk = false;
        Check(SaleReviewRules.Read(offCash, ReviewTopic.Leave, true)[0].Key == ReviewKeys.LeaveCash, "sale review: a cash sale needs no plan to be read");
        ReviewFacts nowhy = ReviewBase(TermKind.Slice);
        nowhy.PlanOk = false;
        Check(SaleReviewRules.Read(nowhy, ReviewTopic.Leave, true)[0].Sub == SaleTermRules.WhyNone, "sale review: terms that fail with no reason fall back to the sale's plain one");
        for (int years = 3; years <= 4; years++)
        {
            ReviewFacts b = ReviewBase(TermKind.Boss);
            b.Years = years;
            List<ReviewLine> bl = SaleReviewRules.Read(b, ReviewTopic.Leave, true);
            Check(bl.Count == 3 && bl[0].Key == ReviewKeys.LeaveBoss && bl[1].Key == ReviewKeys.LeaveBossEarn && bl[2].Key == ReviewKeys.LeaveBossRules && bl[0].N == 1 && bl[0].M == years - 1
                  && bl[2].N == SaleTermCatalogue.ReviewDays && bl[2].A == b.Least, "sale review: a contract of " + years +
                      " years says the loss in year one and in the last but one, the earn-out and the reviews");
            b.Further = 0;
            Check(SaleReviewRules.Read(b, ReviewTopic.Leave, true).Count == 2, "sale review: a contract with no earn-out says nothing of one (" + years + " years)");
        }
    }

    private static void SaleReviewBossLossChecks()
    {
        bool ok = true;
        foreach (long g in new[] { 0L, 1L, 99L, 100000000L, 400000001L })
        {
            foreach (int y in new[] { 3, 4 })
            {
                long last = long.MaxValue;
                for (int n = -1; n <= y + 2; n++)
                {
                    long loss = SaleReviewRules.BossLoss(g, y, n);
                    ok &= loss >= 0 && loss <= g && loss <= last && (n < y || loss == 0) && (n > 0 || loss == g);
                    last = loss;
                }
            }
        }
        Check(ok, "sale review: the loss on leaving after n years is the grant's unvested part: never negative, never over the grant, never rising, "
            + "the whole grant at the start and nothing in the last year");
        Check(SaleReviewRules.BossLoss(400, 4, 1) == 300 && SaleReviewRules.BossLoss(400, 4, 3) == 100 && SaleReviewRules.BossLoss(300, 3, 1) == 200 && SaleReviewRules.BossLoss(-5, 4,
            1) == 0 && SaleReviewRules.BossLoss(400, 0, 0) == 400,
            "sale review: a grant of 400 over 4 years loses 300 after year one and 100 after year three; a negative grant loses nothing and no term counts as one year");
        ReviewFacts b = ReviewBase(TermKind.Boss);
        ReviewLine l = SaleReviewRules.Read(b, ReviewTopic.Leave, true)[0];
        Check(l.A == b.Grant * 3 / 4 && l.B == b.Grant / 4, "sale review: the contract's line carries the loss after year one and after year three");
    }

    private static void SaleReviewFiguresChecks()
    {
        int bar = TermsCatalogue.LawToRead;
        Check(bar == 40, "sale review: the lawyer's figures start at the Law the funding rounds' terms use (" + bar + ")");
        bool plain = true, none = true, figures = true, any = false;
        foreach (int kind in new[] { TermKind.Cash, TermKind.Shares, TermKind.Slice, TermKind.Earn, TermKind.Boss })
        {
            foreach (int topic in new[] { ReviewTopic.Title, ReviewTopic.Sign, ReviewTopic.Leave })
            {
                ReviewFacts f = ReviewBase(kind);
                f.Owed = 300000000L;
                f.Paid = 100000000L;
                f.Gap = 200000000L;
                f.Taken = 40000000L;
                f.Fraud = kind % 2 == 0;
                f.HandRefusal = kind == TermKind.Cash ? "reallife_svc_refuse_busy" : null;
                List<ReviewLine> low = SaleReviewRules.Read(f, topic, false), high = SaleReviewRules.Read(f, topic, true);
                none &= ReviewNoMoney(low);
                plain &= low.Count > 0 && low.Count <= SaleReviewRules.LinesMost + 1;
                figures &= high.Count > 0 && high.Count <= SaleReviewRules.LinesMost;
                for (int i = 0; i < low.Count; i++)
                {
                    any |= low[i].Key == ReviewKeys.PlainNote;
                    plain &= low[i].Key != ReviewKeys.PlainNote || low[i].N == bar;
                }
            }
        }
        Check(none, "sale review: Law under the bar gives no money figure and no thousandths in any line, for any way of being paid");
        Check(plain && any, "sale review: Law under the bar names each matter, with a note of the bar where a plain line stands in for a figured one");
        Check(figures, "sale review: with the figures each matter has at most " + SaleReviewRules.LinesMost + " lines");
        ReviewFacts g = ReviewBase(TermKind.Boss);
        g.Owed = 300000000L;
        g.Paid = 300000000L;
        Check(!ReviewNoMoney(SaleReviewRules.Read(g, ReviewTopic.Title, true)) && !ReviewNoMoney(SaleReviewRules.Read(g, ReviewTopic.Leave, true)),
            "sale review: Law at the bar gives the figures");
        Check(SaleReviewRules.Read(g, ReviewTopic.Leave, false)[0].Key == ReviewKeys.PlainLeaveBoss && SaleReviewRules.Read(g, ReviewTopic.Leave, true)[0].Key == ReviewKeys.LeaveBoss,
            "sale review: Law 39 gets the plain contract line and Law 40 the figured one");
        Check(TechDirectorFigures().Contains("TermsView.Reads"), "sale review: whether the lawyer gives figures is the funding rounds' own Law test");
    }

    private static string TechDirectorFigures() => ModSource(@"Tech\TechDirector.SaleReview.cs");

    private static void SaleReviewPureChecks()
    {
        ReviewFacts f = ReviewBase(TermKind.Boss);
        f.Owed = 300000000L;
        f.Paid = 100000000L;
        f.Gap = 200000000L;
        f.HandRefusal = "reallife_svc_refuse_vehicle";
        ReviewFacts before = f;
        bool same = true;
        foreach (int topic in new[] { ReviewTopic.Title, ReviewTopic.Sign, ReviewTopic.Leave })
        {
            foreach (bool figures in new[] { false, true })
            {
                List<ReviewLine> a = SaleReviewRules.Read(f, topic, figures), b = SaleReviewRules.Read(f, topic, figures);
                same &= a.Count == b.Count;
                for (int i = 0; i < a.Count && same; i++)
                {
                    same &= a[i].Key == b[i].Key && a[i].A == b[i].A && a[i].B == b[i].B && a[i].C == b[i].C && a[i].N == b[i].N && a[i].M == b[i].M && a[i].Warn == b[i].Warn &&
                        a[i].Sub == b[i].Sub && a[i].Topic == topic;
                }
            }
        }
        Check(same, "sale review: the same facts give the same lines, each marked with its matter, every time");
        Check(before.Kind == f.Kind && before.Price == f.Price && before.Owed == f.Owed && before.Gap == f.Gap && before.HandRefusal == f.HandRefusal && before.Grant == f.Grant &&
            before.BuyerCash == f.BuyerCash,
            "sale review: reading changes none of the facts");
        string rules = ModSource(@"Tech\Venture\SaleReviewRules.cs");
        Check(!rules.Contains("using UnityEngine") && !rules.Contains("BigAmbitions") && !rules.Contains("UI.") && !rules.Contains("Random") && !rules.Contains("DateTime") &&
            !rules.Contains("Update("),
            "sale review: the rules name no Unity or game type, no clock and no randomness");
        Check(rules.Contains("in ReviewFacts f") && !rules.Contains("ref ReviewFacts") && !rules.Contains("out ReviewFacts"),
            "sale review: the rules take the facts by in and cannot change them");
        Check(SaleReviewRules.Minutes == 20 && SaleReviewRules.Minutes < 40, "sale review: a reading at the desk takes 20 minutes, half a counter's");
        Check(ReviewTopic.Count == 3 && SaleReviewText_HeadCount() == 3, "sale review: three matters, each with its own heading");
    }

    private static int SaleReviewText_HeadCount()
    {
        string text = ModSource(@"Tech\Venture\SaleReviewText.cs");
        return Regex.Matches(text, "\"reallife_review_head_(title|sign|leave)\"").Count;
    }

    private static void SaleReviewSourceChecks()
    {
        string links = ModSource(@"Wiring\Wiring.ExitLinks.cs"), exits = ModSource(@"Tech\TechDirector.Exits.cs"), dir = ModSource(@"Tech\TechDirector.SaleReview.cs");
        string kit = ModSource(@"Ui\Tech\TechLive.Exits.cs"), old = ModSource(@"Tech\Venture\TechApp.Exits.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"),
            guide = ModSource(@"Tech\TechGuide.cs");
        Check(links.Contains("ReviewId = \"tech_exit_review\"") && links.Contains("SessionRegistry.Add(Review())") && links.Contains("SessionRegistry.Remove(ReviewId)"),
            "sale review: the desk's session is put in and taken out with the other two");
        int step = links.IndexOf("internal static SessionDef Review()", StringComparison.Ordinal);
        string def = step >= 0 ? links.Substring(step, Math.Min(700, links.Length - step)) : string.Empty;
        Check(Regex.Matches(def, "Step\\(").Count == 1 && Regex.Matches(def, "C\\(\"read_").Count == 3 && 3 <= RealLifeOverhaul.Sessions.SessionRules.StepChoicesMost &&
            def.Contains("Blocked(ask, 2)"),
            "sale review: the session is one step of three matters, and the panel takes three, blocked as the offer is");
        Check(exits.Contains("which != 1") || exits.Contains("which == 1 ? "), "sale review: the desk session shares the offer's wait while an offer stands");
        Check(dir.Contains("Grow(TalentCatalogue.Law, TermsCatalogue.GrowRead)") && dir.IndexOf("Grow(", StringComparison.Ordinal) == dir.LastIndexOf("Grow(", StringComparison.Ordinal),
            "sale review: only a reading at the desk grows the Law, and by the funding round's own step");
        Check(!dir.Contains("Give(") && !dir.Contains("Take(") && !dir.Contains("Wallet"), "sale review: no money moves");
        Check(!dir.Contains("Update(") && !dir.Contains("FindObjectsByType") && !dir.Contains("Harmony"), "sale review: nothing per frame, no search and no patch");
        Check(!dir.Contains("Random") && !dir.Contains("DateTime") && !dir.Contains("GoingPublic.Mine"), "sale review: no randomness, no clock, nothing machine local");
        Check(kit.Contains("ReviewCache") && kit.Contains("reallife_exit_button_lawyer") && kit.Contains("SaleReviewText.HeadKeys"),
            "sale review: the Exits page of the kit has the button and the three headed matters");
        Check(old.Contains("ReviewCache") && old.Contains("reallife_exit_button_lawyer") && old.Contains("SaleReviewText.HeadKeys"),
            "sale review: the old Exits page has the button and the three headed matters");
        Check(mod.Contains("reallife_exit_test_review") && mod.Contains("TestExitReview"), "sale review: the options page has the test");
        Check(guide.Contains("review_minutes") && guide.Contains("review_law"), "sale review: the Guide's facts are filled from the code");
        string doc = System.IO.File.Exists(DocPath("startup-exits.md")) ? System.IO.File.ReadAllText(DocPath("startup-exits.md")) : string.Empty;
        Check(doc.Contains("The lawyer's reading") && doc.Contains("--sale-review"), "sale review: the docs have the paragraph and the check line");
    }

    private static string DocPath(string page) => System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features", page));

    private static void SaleReviewTextChecks()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var keys = new List<string>();
        foreach (System.Reflection.FieldInfo fi in typeof(ReviewKeys).GetFields())
        {
            keys.Add((string)fi.GetRawConstantValue());
        }
        int lines = keys.Count;
        keys.AddRange(new[]
        {
            "reallife_review_head_title", "reallife_review_head_sign", "reallife_review_head_leave", "reallife_exit_button_lawyer", "reallife_exit_button_lawyer_off",
                "reallife_ui_tech_exit_lawyer",
            "reallife_exit_test_review", "reallife_tech_desk_exit_review_title", "reallife_tech_desk_exit_review_about", "reallife_tech_desk_exit_review_step",
                "reallife_tech_desk_exit_review_done_title",
            "reallife_tech_desk_exit_review_done_sign", "reallife_tech_desk_exit_review_done_leave"
        });
        foreach (string c in new[] { "title", "sign", "leave" })
        {
            keys.Add("reallife_tech_desk_exit_read_" + c);
            keys.Add("reallife_tech_desk_exit_read_" + c + "_trade");
        }
        bool all = true, plain = true;
        foreach (string lang in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> words = LocaleFile(lang);
            foreach (string k in keys)
            {
                bool has = words.TryGetValue(k, out string t) && !string.IsNullOrWhiteSpace(t);
                all &= has;
                plain &= has && !t.Contains("!") && !t.Contains("\u2014") && !t.Contains("\u2013") && !t.Contains(" - ");
                if (!has)
                {
                    Check(false, "sale review: the text " + k + " is missing in " + lang);
                }
            }
        }
        Check(all && plain, "sale review: every text is in en, pt and zh-cn, plain, with no dash or exclamation mark (" + keys.Count + " keys, " + lines + " of them the lawyer's lines)");
        // the longest fill of a desk notice: its frame, a firm's name of 30 letters, and the reading the notice carries (the first line always, then lines while they fit 160)
        const int fits = 160, name = 30, figure = 14;
        bool fit = true;
        int worst = 0;
        foreach (string done in new[] { "title", "sign", "leave" })
        {
            string frame = Regex.Replace(en["reallife_tech_desk_exit_review_done_" + done], "\\{[a-z0-9]+\\}", string.Empty);
            foreach (string k in keys.GetRange(0, lines))
            {
                string filled = Regex.Replace(en[k], "\\{(firm|buyer)\\}", new string('x', name));
                filled = Regex.Replace(filled, "\\{[a-z0-9]+\\}", new string('9', figure));
                int total = frame.Length + name + Math.Max(filled.Length, 0);
                bool alone = filled.Length <= fits;
                worst = Math.Max(worst, alone ? total : 0);
                fit &= alone ? total <= 240 : !k.Contains("_plain_note");
                if (!alone)
                {
                    // a first line may exceed the cut, then the notice carries it whole: it must still fit the notice
                    fit &= frame.Length + name + filled.Length <= 240;
                }
            }
        }
        Check(fit, "sale review: the longest fill of a desk notice stays within 240 characters (longest within the cut: " + worst + ")");
        Check(SaleReviewTextNoticeFits() <= 160, "sale review: the notice carries at most 160 characters of the reading, so its frame and the firm's name fit");
        bool style = true;
        foreach (string k in keys)
        {
            style &= en[k].Length > 0 && (char.IsUpper(en[k][0]) || en[k][0] == '{') && !en[k].Contains("  ");
        }
        Check(style, "sale review: every English text starts with a capital letter and has no double space");
    }

    private static int SaleReviewTextNoticeFits()
    {
        Match m = Regex.Match(ModSource(@"Tech\Venture\SaleReviewText.cs"), "NoticeFits = (\\d+)");
        return m.Success ? int.Parse(m.Groups[1].Value) : int.MaxValue;
    }
}
