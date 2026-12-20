using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The lawyer's reading of an offer for a firm (Tech/Venture/SaleReviewRules): gathers the facts the sale already holds (the plan of the terms, the investors' waterfall, what stands in
    /// the way of the
    /// hand-over, the buyer's means) and puts them to the rules. Read only: it changes no money and saves nothing. Asked on a click of the Exits page, when a desk session ends or by the
    /// test button:
    /// nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>Whether the lawyer gives figures: the player's Law reaches the bar the funding rounds' terms use.</summary>
        internal static bool ReviewFigures => TermsView.Reads;

        /// <summary>The facts of one offer for a way of being paid, as the sale would see them now.</summary>
        internal ReviewFacts ReviewFactsFor(string place, ExitOffer o, TermChoice choice)
        {
            TermPlan plan = TermPlanFor(place, o, choice, out SaleResult sale);
            FirmExit e = _exits != null ? _exits.Exit(place, false) : null;
            Startup buyer = o.Buyer == 1 && _venture != null ? _venture.StartupOf(o.BuyerId) : null;
            List<string> places = SalePlaces(place);
            string hand = SaleWhy(places, false, out string at);
            return new ReviewFacts
            {
                Kind = plan.Kind, PlanOk = plan.Ok, PlanWhy = plan.Why, Price = o.Price, Deferred = plan.Deferred, Grant = plan.Grant, Further = plan.Further,
                Least = plan.Figure * SaleTermCatalogue.KeepMille / 1000, Years = plan.Years, LockDays = plan.LockDays, Mille = plan.Mille, Day = Save != null ? Save.Day : 0,
                Lapse = o.Lapse, AgreedLapse = ExitRules.IsAgreed(e, o.Id) ? e.Agreed.Lapse : 0, Cap = plan.Cap, Owed = sale.Owed, Paid = sale.Paid, Gap = sale.Gap, Taken = sale.Taken,
                Partners = sale.OthersPaid,
                Fraud = sale.Fraud, HandRefusal = hand, HandFirm = places.Count > 1 && hand != null ? SiteName(at) : null, BuyerStartup = o.Buyer == 1,
                SharesBuyable = TermsHaveShares(o), CanBoss = BossReady(place), BuyerCash = buyer != null && buyer.Alive ? Math.Max(0L, buyer.Cash) : 0L
            };
        }

        /// <summary>One matter of an offer in words, for the way of being paid chosen; empty where the firm or its offer is gone.</summary>
        internal List<string> ReviewWords(string place, ExitOffer o, TermChoice choice, int topic)
        {
            FirmPlace firm = FirmOf(place);
            if (firm == null || o == null)
            {
                return new List<string>(0);
            }
            ReviewFacts f = ReviewFactsFor(place, o, choice);
            return SaleReviewText.Words(this, SaleReviewRules.Read(f, topic, ReviewFigures), firm.File.Name, o.Name);
        }

        /// <summary>
        /// The reading a desk session or the test gives for a matter: for the lead offer, on the terms agreed at the desk or else a plain sale for the title and a contract as the boss at
        /// its middle size for the rest (the only
        /// terms that cost something to leave); for "If you leave" the earn-out's held-back sum comes after the contract's own line. The words of the reading that fit a notice are put in
        /// <paramref name="reading"/>.
        /// </summary>
        internal bool ReviewRead(string place, int topic, out string firm, out string reading)
        {
            firm = string.Empty;
            reading = string.Empty;
            FirmPlace fp = FirmOf(place);
            FirmExit e = _exits != null ? _exits.Exit(place, false) : null;
            ExitOffer o = e != null ? ExitRules.Lead(e) : null;
            if (fp == null || o == null || Save == null)
            {
                return false;
            }
            firm = fp.File.Name;
            bool agreed = ExitRules.IsAgreed(e, o.Id);
            TermChoice terms = agreed ? e.Agreed.Terms : topic == ReviewTopic.Title ? default(TermChoice) : SessionTerms(ExitRules.DeskBoss);
            List<string> words = ReviewWords(place, o, terms, topic);
            if (topic == ReviewTopic.Leave && !agreed && !o.Hire && words.Count > 0)
            {
                List<string> earn = ReviewWords(place, o, SessionTerms(ExitRules.DeskEarn), topic);
                if (earn.Count > 0)
                {
                    words.Insert(1, earn[0]);
                }
            }
            reading = SaleReviewText.Fit(words);
            return reading.Length > 0;
        }

        /// <summary>A reading at a desk: the lawyer reads the lead offer on a matter, the Law skill grows a little, and the answer comes as the session's notice. No money, nothing
        /// saved.</summary>
        internal bool ExitReview(string place, string name, int topic, out string key, out string[] pairs)
        {
            pairs = new[] { "firm", name ?? string.Empty };
            key = "reallife_tech_desk_exit_why_none";
            int matter = Math.Max(0, Math.Min(ReviewTopic.Count - 1, topic));
            if (!ReviewRead(place, matter, out string firm, out string reading))
            {
                return false;
            }
            Grow(TalentCatalogue.Law, TermsCatalogue.GrowRead);   // a reading at the desk is practice of the Law, as a funding round's terms are; the page's button teaches nothing
            key = SaleReviewText.DoneKeys[matter];
            pairs = new[] { "firm", firm, "reading", reading };
            Logger?.Info("Tech: a lawyer read the offer for " + firm + " on matter " + matter + " (" + (ReviewFigures ? "with" : "without") + " figures).");
            return true;
        }

        /// <summary>The test of the options page: the lawyer reads the first firm's offer, each matter in a notice of its own.</summary>
        public void TestExitReview()
        {
            if (!TestVentures() || _exits == null)
            {
                return;
            }
            for (int i = 0; i < _firms.Count; i++)
            {
                string place = _firms[i].File.Place;
                FirmExit e = _exits.Exit(place, false);
                if (e == null || e.Offers.Count == 0 || Contracted(place))
                {
                    continue;
                }
                for (int topic = 0; topic < ReviewTopic.Count; topic++)
                {
                    if (ReviewRead(place, topic, out string firm, out string reading))
                    {
                        Notifications.Show(NotificationType.Info, SaleReviewText.DoneKeys[topic], Data("firm", firm, "reading", reading), 14f, null, null, true, false);
                    }
                }
                return;
            }
            Notifications.ShowError("reallife_exit_test_none");
        }
    }
}
