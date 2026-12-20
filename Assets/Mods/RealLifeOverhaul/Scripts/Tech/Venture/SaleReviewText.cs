using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>One line of the reading as a page shows it.</summary>
    public struct ReviewShown
    {
        public int Topic;
        public string Words;
        public bool Warn;
    }

    /// <summary>
    /// The reading a page shows, kept until what it was read from changes (the offer, the terms picked, the day, the Law bar), so a page written again reads the sale's facts once, on the click that
    /// opened it, and not at every write. One per page; nothing per frame.
    /// </summary>
    public sealed class ReviewCache
    {
        private string _sig = string.Empty;
        private readonly List<ReviewShown> _lines = new List<ReviewShown>(12);

        public List<ReviewShown> Get(TechDirector dir, FirmPlace firm, ExitOffer o, in TermChoice c, int day)
        {
            string place = firm.File.Place;
            bool figures = TechDirector.ReviewFigures;
            string sig = place + "|" + o.Id + "|" + o.Price + "|" + c.Kind + "|" + c.Step + "|" + c.Target + "|" + c.Measure + "|" + day + "|" + figures;
            if (sig == _sig)
            {
                return _lines;
            }
            _sig = sig;
            _lines.Clear();
            ReviewFacts f = dir.ReviewFactsFor(place, o, c);
            for (int topic = 0; topic < ReviewTopic.Count; topic++)
            {
                List<ReviewLine> read = SaleReviewRules.Read(f, topic, figures);
                for (int i = 0; i < read.Count; i++)
                {
                    _lines.Add(new ReviewShown { Topic = topic, Words = SaleReviewText.Say(dir, read[i], firm.File.Name, o.Name), Warn = read[i].Warn });
                }
            }
            return _lines;
        }

        /// <summary>Forget what was read: the next page reads again.</summary>
        public void Clear() => _sig = string.Empty;
    }

    /// <summary>
    /// The words of the lawyer's reading of an offer (Tech/Venture/SaleReviewRules), shared by both interfaces and the desk's notice so every place says the same figures. Built on a click or when a
    /// session ends, never per frame: nothing here is read while the game idles.
    /// </summary>
    public static class SaleReviewText
    {
        /// <summary>The keys of the three matters' headings, in the order of <see cref="ReviewTopic"/>.</summary>
        public static readonly string[] HeadKeys = { "reallife_review_head_title", "reallife_review_head_sign", "reallife_review_head_leave" };

        /// <summary>The keys of the desk notice for each matter, in the order of <see cref="ReviewTopic"/>.</summary>
        public static readonly string[] DoneKeys =
        {
            "reallife_tech_desk_exit_review_done_title", "reallife_tech_desk_exit_review_done_sign", "reallife_tech_desk_exit_review_done_leave"
        };

        public const int NoticeFits = 160;   // characters of a reading a desk notice carries (the notice holds 240 with its own words and the firm's name); the page has the rest

        /// <summary>One line in words.</summary>
        public static string Say(TechDirector dir, in ReviewLine l, string firm, string buyer)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            string why = l.Sub != null ? TechText.T(l.Sub) : string.Empty;
            switch (l.Key)
            {
                case ReviewKeys.TitleBlock:
                case ReviewKeys.SignBossNo:
                case ReviewKeys.LeaveOff:
                    return TechText.Fill(l.Key, "firm", l.Firm ?? firm, "buyer", buyer, "why", why);
                case ReviewKeys.TitlePaid:
                    return TechText.Fill(l.Key, "owed", Cents(dir, l.A), "paid", Cents(dir, l.B));
                case ReviewKeys.TitlePartners:
                    return TechText.Fill(l.Key, "paid", Cents(dir, l.A));
                case ReviewKeys.TitleGap:
                    return TechText.Fill(l.Key, "owed", Cents(dir, l.A), "paid", Cents(dir, l.B), "gap", Cents(dir, l.C));
                case ReviewKeys.TitleFraud:
                    return TechText.Fill(l.Key, "taken", Cents(dir, l.A), "gap", Cents(dir, l.B));
                case ReviewKeys.SignLapse:
                case ReviewKeys.SignAgreed:
                    return TechText.Fill(l.Key, "day", l.N.ToString(inv));
                case ReviewKeys.SignBuyerCash:
                case ReviewKeys.SignBuyerShort:
                    return TechText.Fill(l.Key, "buyer", buyer, "cash", Cents(dir, l.A), "price", Cents(dir, l.B));
                case ReviewKeys.LeaveShares:
                    return TechText.Fill(l.Key, "amount", Cents(dir, l.A), "days", l.N.ToString(inv));
                case ReviewKeys.PlainLeaveSlice:
                    return TechText.Fill(l.Key, "years", l.N.ToString(inv));
                case ReviewKeys.LeaveSlice:
                    return TechText.Fill(l.Key, "stake", TechText.Mille(l.M), "years", l.N.ToString(inv), "discount", TechText.Mille(SaleTermCatalogue.MinorityDiscount),
                        "cap", Cents(dir, l.A));
                case ReviewKeys.LeaveEarn:
                    return TechText.Fill(l.Key, "days", l.N.ToString(inv), "held", Cents(dir, l.A), "further", Cents(dir, l.B), "firm", firm);
                case ReviewKeys.LeaveBoss:
                    return TechText.Fill(l.Key, "year1", l.N.ToString(inv), "lost1", Cents(dir, l.A), "year2", l.M.ToString(inv), "lost2", Cents(dir, l.B));
                case ReviewKeys.LeaveBossEarn:
                    return TechText.Fill(l.Key, "further", Cents(dir, l.A));
                case ReviewKeys.LeaveBossRules:
                    return TechText.Fill(l.Key, "days", l.N.ToString(inv), "least", Cents(dir, l.A));
                case ReviewKeys.PlainNote:
                    return TechText.Fill(l.Key, "least", l.N.ToString(inv));
                default:
                    return TechText.Fill(l.Key, "firm", firm, "buyer", buyer, "days", l.N.ToString(inv));
            }
        }

        private static string Cents(TechDirector dir, long cents) => TechText.Cents(dir.Level(cents));

        /// <summary>The lines of a matter in words, in the order the lawyer says them.</summary>
        public static List<string> Words(TechDirector dir, List<ReviewLine> lines, string firm, string buyer)
        {
            var words = new List<string>(lines.Count);
            for (int i = 0; i < lines.Count; i++)
            {
                words.Add(Say(dir, lines[i], firm, buyer));
            }
            return words;
        }

        /// <summary>The lines that fit a desk notice, whole sentences from the first: the first line always, each next one while it still fits.</summary>
        public static string Fit(List<string> words)
        {
            var b = new System.Text.StringBuilder(NoticeFits + 40);
            for (int i = 0; i < words.Count; i++)
            {
                if (i > 0 && b.Length + 1 + words[i].Length > NoticeFits)
                {
                    break;
                }
                b.Append(i > 0 ? " " : string.Empty).Append(words[i]);
            }
            return b.ToString();
        }
    }
}
