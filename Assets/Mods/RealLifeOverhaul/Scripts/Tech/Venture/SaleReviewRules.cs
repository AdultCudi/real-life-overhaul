using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The three matters a lawyer reads in an offer for a firm. Not saved.</summary>
    public static class ReviewTopic
    {
        public const int Title = 0, Sign = 1, Leave = 2, Count = 3;
    }

    /// <summary>The keys of the lawyer's lines, written whole so the text checks find each one.</summary>
    public static class ReviewKeys
    {
        public const string TitleClear = "reallife_review_title_clear", TitleBoss = "reallife_review_title_boss", TitleBlock = "reallife_review_title_block",
            TitleFree = "reallife_review_title_free", TitlePaid = "reallife_review_title_paid", TitleGap = "reallife_review_title_gap", TitleFraud = "reallife_review_title_fraud",
            PlainTitlePaid = "reallife_review_plain_title_paid", PlainTitleGap = "reallife_review_plain_title_gap", PlainTitleFraud = "reallife_review_plain_title_fraud",
            TitlePartners = "reallife_review_title_partners", PlainTitlePartners = "reallife_review_plain_title_partners",
            SignLapse = "reallife_review_sign_lapse", SignAgreed = "reallife_review_sign_agreed", SignBuyerCash = "reallife_review_sign_buyer_cash",
            SignBuyerShort = "reallife_review_sign_buyer_short", PlainSignBuyerCash = "reallife_review_plain_sign_buyer_cash", PlainSignBuyerShort = "reallife_review_plain_sign_buyer_short",
            SignListedShares = "reallife_review_sign_listed_shares", SignListedCash = "reallife_review_sign_listed_cash", SignBossOk = "reallife_review_sign_boss_ok",
            SignBossNo = "reallife_review_sign_boss_no", SignNone = "reallife_review_sign_none",
            LeaveCash = "reallife_review_leave_cash", LeaveShares = "reallife_review_leave_shares", PlainLeaveShares = "reallife_review_plain_leave_shares",
            LeaveSlice = "reallife_review_leave_slice", PlainLeaveSlice = "reallife_review_plain_leave_slice", LeaveEarn = "reallife_review_leave_earn",
            PlainLeaveEarn = "reallife_review_plain_leave_earn", LeaveBoss = "reallife_review_leave_boss", PlainLeaveBoss = "reallife_review_plain_leave_boss",
            LeaveBossEarn = "reallife_review_leave_boss_earn", PlainLeaveBossEarn = "reallife_review_plain_leave_boss_earn", LeaveBossRules = "reallife_review_leave_boss_rules",
            PlainLeaveBossRules = "reallife_review_plain_leave_boss_rules", LeaveOff = "reallife_review_leave_off", PlainNote = "reallife_review_plain_note";
    }

    /// <summary>What the lawyer is told about an offer: every figure is one the sale already holds. Cents at the start's prices; the text layer levels them.</summary>
    public struct ReviewFacts
    {
        public int Kind;                 // the way to be paid being read (<see cref="TermKind"/>)
        public bool PlanOk;              // the terms can be made now
        public string PlanWhy;           // the key of the words that say why not, when not PlanOk
        public long Price, Deferred, Grant, Further, Least;   // the price, the part held back or kept, a contract's grant, the prize, the takings a review wants a month
        public int Years, LockDays, Mille, Day, Lapse, AgreedLapse;   // a contract's years, a share lock-up, the stake kept, today, the offer's last day, and the agreed one's (0 none)
        public long Cap;                 // a stake's most
        public long Owed, Paid, Gap, Taken;
        public long Partners;            // what the co-founders and the staff with options are paid for their shares
        public bool Fraud;
        public string HandRefusal;       // the key a hand-over refusal has (SaleBlock), or null for nothing in the way
        public string HandFirm;          // the firm of a joint sale that refusal is about; null for a firm that goes alone
        public bool BuyerStartup, SharesBuyable, CanBoss;
        public long BuyerCash;
    }

    /// <summary>One line the lawyer says: a key, the figures its words take and whether it warns. With no figures every number is zero.</summary>
    public struct ReviewLine
    {
        public int Topic;
        public string Key;
        public string Sub;                // the key of a short phrase a line takes in its words ("the game is busy"), or null
        public string Firm;               // the name of the firm a line is about, where that may not be the one on offer; else null
        public bool Warn;
        public long A, B, C;              // cents
        public int N, M;                  // days, years, thousandths: counts that are not money
    }

    /// <summary>
    /// A lawyer's reading of an offer for a firm, game-free: the title (what stands in the way of the hand-over, and what the investors may claim), who may sign (how long the offer
    /// stands, whether the buyer can pay, whether a contract can be made) and what leaving costs for the way of being paid. Read only: it takes its facts by <c>in</c> and changes nothing.
    /// With <c>figures</c> false (the player's Law is under the bar the funding rounds use) each matter is named in words with no number of money in it. Run on a click or at a desk, never
    /// per frame.
    /// </summary>
    public static class SaleReviewRules
    {
        public const int LinesMost = 4;   // a matter has at most this many lines
        public const int Minutes = 20;    // a reading at the desk takes this long: as long as accepting an offer there and half a counter's, so the desk costs time the page does not

        /// <summary>The loss of leaving a contract after <paramref name="year"/> years have vested: the grant's years not yet vested. Never negative, never over the grant, 0 in the last
        /// year.</summary>
        public static long BossLoss(long grant, int years, int year)
        {
            int y = Math.Max(1, years);
            int n = Math.Max(0, Math.Min(y, year));
            return Math.Max(0L, grant) * (y - n) / y;
        }

        /// <summary>The lines of one matter, at most <see cref="LinesMost"/>, the same for the same facts.</summary>
        public static List<ReviewLine> Read(in ReviewFacts f, int topic, bool figures)
        {
            var into = new List<ReviewLine>(LinesMost);
            switch (topic)
            {
                case ReviewTopic.Title:
                    Title(f, figures, into);
                    break;
                case ReviewTopic.Sign:
                    Sign(f, figures, into);
                    break;
                default:
                    Leave(f, figures, into);
                    break;
            }
            if (!figures && NeedsNote(into))
            {
                into.Add(new ReviewLine { Topic = topic, Key = ReviewKeys.PlainNote, N = TermsCatalogue.LawToRead });
            }
            return into;
        }

        private static bool NeedsNote(List<ReviewLine> lines)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Key.IndexOf("_plain_", StringComparison.Ordinal) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static ReviewLine Line(int topic, string key, bool warn = false, string sub = null) => new ReviewLine { Topic = topic, Key = key, Warn = warn, Sub = sub };

        private static void Title(in ReviewFacts f, bool figures, List<ReviewLine> into)
        {
            if (f.Kind == TermKind.Boss)
            {
                into.Add(Line(ReviewTopic.Title, ReviewKeys.TitleBoss));   // a contract hands the business over at its end, so nothing has to pass now
            }
            else if (f.HandRefusal != null)
            {
                ReviewLine block = Line(ReviewTopic.Title, ReviewKeys.TitleBlock, true, SaleTermRules.WaitKey(f.HandRefusal));
                block.Firm = f.HandFirm;
                into.Add(block);
            }
            else
            {
                into.Add(Line(ReviewTopic.Title, ReviewKeys.TitleClear));
            }
            if (f.Owed <= 0)
            {
                if (f.Partners <= 0)
                {
                    into.Add(Line(ReviewTopic.Title, ReviewKeys.TitleFree));   // all of the price is the player's only with nobody else holding shares
                }
            }
            else if (f.Gap <= 0)
            {
                ReviewLine l = Line(ReviewTopic.Title, figures ? ReviewKeys.TitlePaid : ReviewKeys.PlainTitlePaid);
                if (figures)
                {
                    l.A = f.Owed;
                    l.B = f.Paid;
                }
                into.Add(l);
            }
            else if (!f.Fraud)
            {
                ReviewLine l = Line(ReviewTopic.Title, figures ? ReviewKeys.TitleGap : ReviewKeys.PlainTitleGap, true);
                if (figures)
                {
                    l.A = f.Owed;
                    l.B = f.Paid;
                    l.C = f.Gap;
                }
                into.Add(l);
            }
            else
            {
                ReviewLine l = Line(ReviewTopic.Title, figures ? ReviewKeys.TitleFraud : ReviewKeys.PlainTitleFraud, true);
                if (figures)
                {
                    l.A = f.Taken;
                    l.B = f.Gap;
                }
                into.Add(l);
            }
            if (f.Partners > 0)
            {
                ReviewLine l = Line(ReviewTopic.Title, figures ? ReviewKeys.TitlePartners : ReviewKeys.PlainTitlePartners);
                l.A = figures ? f.Partners : 0L;
                into.Add(l);
            }
        }

        private static void Sign(in ReviewFacts f, bool figures, List<ReviewLine> into)
        {
            ReviewLine when = Line(ReviewTopic.Sign, f.AgreedLapse > 0 ? ReviewKeys.SignAgreed : ReviewKeys.SignLapse);
            when.N = f.AgreedLapse > 0 ? f.AgreedLapse : f.Lapse;
            into.Add(when);
            if (f.BuyerStartup)
            {
                bool pays = f.BuyerCash >= f.Price;
                ReviewLine l = Line(ReviewTopic.Sign, pays ? (figures ? ReviewKeys.SignBuyerCash : ReviewKeys.PlainSignBuyerCash)
                    : (figures ? ReviewKeys.SignBuyerShort : ReviewKeys.PlainSignBuyerShort), !pays);
                if (figures)
                {
                    l.A = f.BuyerCash;
                    l.B = f.Price;
                }
                into.Add(l);
            }
            else
            {
                into.Add(Line(ReviewTopic.Sign, f.SharesBuyable ? ReviewKeys.SignListedShares : ReviewKeys.SignListedCash));
            }
            if (f.Kind == TermKind.Boss)
            {
                into.Add(f.CanBoss ? Line(ReviewTopic.Sign, ReviewKeys.SignBossOk) : Line(ReviewTopic.Sign, ReviewKeys.SignBossNo, true, SaleTermRules.WhyBoss));
            }
            else
            {
                into.Add(Line(ReviewTopic.Sign, ReviewKeys.SignNone));
            }
        }

        private static void Leave(in ReviewFacts f, bool figures, List<ReviewLine> into)
        {
            int t = ReviewTopic.Leave;
            if (f.Kind != TermKind.Cash && !f.PlanOk)
            {
                into.Add(Line(t, ReviewKeys.LeaveOff, true, f.PlanWhy ?? SaleTermRules.WhyNone));
                return;
            }
            switch (f.Kind)
            {
                case TermKind.Shares:
                {
                    ReviewLine l = Line(t, figures ? ReviewKeys.LeaveShares : ReviewKeys.PlainLeaveShares);
                    l.N = f.LockDays;
                    l.A = figures ? f.Deferred : 0L;
                    into.Add(l);
                    break;
                }
                case TermKind.Slice:
                {
                    ReviewLine l = Line(t, figures ? ReviewKeys.LeaveSlice : ReviewKeys.PlainLeaveSlice);
                    l.N = SaleTermCatalogue.SliceTermDays / SaleTermCatalogue.YearDays;
                    if (figures)
                    {
                        l.M = f.Mille;
                        l.A = f.Cap;
                    }
                    into.Add(l);
                    break;
                }
                case TermKind.Earn:
                {
                    ReviewLine l = Line(t, figures ? ReviewKeys.LeaveEarn : ReviewKeys.PlainLeaveEarn, true);
                    l.N = SaleTermCatalogue.EarnDays;
                    if (figures)
                    {
                        l.A = f.Deferred;
                        l.B = f.Further;
                    }
                    into.Add(l);
                    break;
                }
                case TermKind.Boss:
                {
                    int last = Math.Max(1, f.Years - 1);
                    ReviewLine l = Line(t, figures ? ReviewKeys.LeaveBoss : ReviewKeys.PlainLeaveBoss, true);
                    if (figures)
                    {
                        l.A = BossLoss(f.Grant, f.Years, 1);
                        l.B = BossLoss(f.Grant, f.Years, last);
                        l.N = 1;
                        l.M = last;
                    }
                    into.Add(l);
                    ReviewLine earn = Line(t, figures ? ReviewKeys.LeaveBossEarn : ReviewKeys.PlainLeaveBossEarn, f.Further > 0);
                    earn.A = figures ? f.Further : 0L;
                    if (f.Further > 0)
                    {
                        into.Add(earn);
                    }
                    ReviewLine rules = Line(t, figures ? ReviewKeys.LeaveBossRules : ReviewKeys.PlainLeaveBossRules);
                    rules.N = SaleTermCatalogue.ReviewDays;
                    rules.A = figures ? f.Least : 0L;
                    into.Add(rules);
                    break;
                }
                default:
                    into.Add(Line(t, ReviewKeys.LeaveCash));
                    break;
            }
        }
    }
}
