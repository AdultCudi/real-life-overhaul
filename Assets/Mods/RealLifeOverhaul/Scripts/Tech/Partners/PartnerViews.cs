using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What a button of the partnership card asks of the director, as a number both interfaces share.</summary>
    public static class PartnerAct
    {
        public const int None = 0, Ask = 1, Way = 2, CallOffTalks = 3, End = 4, Again = 5;
    }

    /// <summary>A button of the partnership card: its text's key and names, what it asks, whether it can be pressed, and whether it is asked to confirm first (the game's red button).</summary>
    public sealed class PartnerButton
    {
        public string Key;
        public string PlainKey;                        // the same button's text with no name in it, for an interface whose buttons take a key alone (the game's own)
        public string[] Pairs;
        public int Act;
        public bool Enabled = true;
        public bool Danger;
    }

    /// <summary>
    /// What the director knows of one product for its partnership card: the deal if it has one, the partners it could ask, the approach waiting at the desk and the figures the lines
    /// quote, all in the cents of the start's prices (the formatter writes them at today's). Filled by the director each time a page is written. Game-free.
    /// </summary>
    public sealed class PartnerSource
    {
        public string Product = string.Empty, Firm = string.Empty;
        public int Day;
        public int ProductWhy;                         // a PartnerWhy of the whole product: None, or Product when it cannot take a partner
        public bool Game;                              // the product is a game of the studio: its partner brings people alone
        public Partnership Deal;                       // the running deal, or null
        public int DealCap;                            // the most points a day the deal's partner can give today
        public int DealPoints;                         // the points it puts on the product today
        public IReadOnlyList<PartnerChoice> Choices;   // the partners it could ask, best fit first
        public int Picked;                             // the one the card offers now
        public int Own;                                // the points a day the firm's own people put on the product
        public long Month;                             // what the product takes a month, cents at the start's prices: what an advance is paid against
        public int Law;                                // the player's Law, 0 to 100
        public bool Figures;                           // the odds are written as a figure (Developer diagnostics, or Law at the terms page's mark)
        public PartnerApproach Approach;               // the approach waiting for this product at the desk, or null
        public string ApproachName = string.Empty;
    }

    /// <summary>The card a product's page shows, as data both interfaces draw: its lines, the partners the selector lists, and its buttons. Reused; written again each time a page is.</summary>
    public sealed class PartnerPage
    {
        public bool Shown;                             // false: the product takes no card (the option off, a game, one withdrawn)
        public int DealId;                             // the running deal's id, 0 none
        public int Picked, Count;                      // the partner offered, and how many are listed (the selector's place)
        public readonly List<ViewLine> Names = new List<ViewLine>(PartnerCatalogue.CandidatesMost);
        public readonly List<ViewLine> Lines = new List<ViewLine>(10);
        public readonly List<PartnerButton> Buttons = new List<PartnerButton>(3);
        public string ConfirmTitle = string.Empty;     // the question the End button asks: its title's key
        public ViewLine ConfirmBody;                   // ...and its body, a line

        public void Clear()
        {
            Shown = false;
            DealId = 0;
            Picked = Count = 0;
            Names.Clear();
            Lines.Clear();
            Buttons.Clear();
            ConfirmTitle = string.Empty;
            ConfirmBody = null;
        }
    }

    /// <summary>
    /// The partnership card of a product, and the Partners and allies card of a firm's Rivals section, as data (the plan's section 4.6): every line is a text's key with its names and
    /// figures already written, chosen here once for the old pages and the kit's alike, so the rules of what is said run in EconomyCheck and not only the figures under them. Game-free.
    /// COST: a few sums when a page is written, never per frame.
    /// </summary>
    public static class PartnerViews
    {
        public const string TitleKey = "reallife_tech_partner_section", CityTitleKey = "reallife_tech_partner_city_section";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // A day as the texts say it: "day {day}" takes the number alone.
        private static string Dn(int day) => day.ToString(Inv);

        private static ViewLine Say(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = key, Pairs = pairs, Tone = tone };

        /// <summary>The card of a product with no deal or one: fills <paramref name="page"/> (cleared first). <paramref name="fmt"/> writes the figures.</summary>
        public static void Card(PartnerPage page, PartnerSource s, IStudioFormat fmt)
        {
            page.Clear();
            page.Shown = true;
            if (s.Deal != null)
            {
                Deal(page, s, fmt);
            }
            else
            {
                Seek(page, s, fmt);
            }
        }

        // ---------------------------------------------------------------- a running deal

        private static void Deal(PartnerPage page, PartnerSource s, IStudioFormat fmt)
        {
            Partnership d = s.Deal;
            page.DealId = d.Id;
            string partner = d.Called;
            page.Lines.Add(Say("reallife_tech_partner_deal_with", ViewTone.Plain, "partner", partner, "since", Dn(d.Start), "until", Dn(d.End)));
            if (d.Notice > 0)
            {
                page.Lines.Add(Say("reallife_tech_partner_deal_notice", ViewTone.Warn, "partner", partner, "day", Dn(d.Notice)));
            }
            page.Lines.Add(Say("reallife_tech_partner_deal_terms", ViewTone.Plain, "help", fmt.Text(PartnerText.Help(d.Help)), "brings", fmt.Text(PartnerText.Brings(d.Brings)),
                "costs", fmt.Text(PartnerText.Costs(d.Costs)), "term", fmt.Text(PartnerText.Term(d.Term))));
            int theirs = PartnerRules.Effort(d.Mine, d.Theirs);
            page.Lines.Add(Say("reallife_tech_partner_deal_effort", ViewTone.Plain, "partner", partner, "mine", fmt.Mille(1000 - theirs), "theirs", fmt.Mille(theirs)));
            page.Lines.Add(Say("reallife_tech_partner_deal_points", ViewTone.Plain, "partner", partner, "points", fmt.Whole(s.DealPoints), "cap", fmt.Whole(s.DealCap)));
            int share = PartnerRules.Share(d);
            page.Lines.Add(Say("reallife_tech_partner_deal_share", ViewTone.Plain, "partner", partner, "share", fmt.Mille(share), "carry", fmt.Mille(PartnerRules.Carry(d.Costs, share))));
            if (d.Advance > 0)
            {
                page.Lines.Add(Say(d.Owed > 0 ? "reallife_tech_partner_deal_advance" : "reallife_tech_partner_deal_advance_back", d.Owed > 0 ? ViewTone.Plain : ViewTone.Good,
                    "amount", fmt.Money(d.Advance), "back", fmt.Money(d.Recouped), "owed", fmt.Money(d.Owed)));
            }
            page.Lines.Add(Say("reallife_tech_partner_deal_paid", ViewTone.Plain, "paid", fmt.Money(d.Paid), "carried", fmt.Money(d.Carried), "partner", partner));
            if (s.Approach != null)
            {
                page.Lines.Add(Say("reallife_tech_partner_approach", ViewTone.Plain, "partner", s.ApproachName, "firm", s.Firm, "day", Dn(s.Approach.Day + PartnerCatalogue.ApproachDays)));
                page.Buttons.Add(new PartnerButton { Key = "reallife_tech_partner_button_way", Act = PartnerAct.Way });
                page.Buttons.Add(new PartnerButton { Key = "reallife_tech_partner_button_calloff_talks", Act = PartnerAct.CallOffTalks });
            }
            else if (d.Notice == 0 && d.End - s.Day <= PartnerCatalogue.ExpiringDays)
            {
                page.Lines.Add(Say("reallife_tech_partner_deal_renew", ViewTone.Plain, "partner", partner, "days", (d.End - s.Day).ToString(Inv)));
                page.Buttons.Add(new PartnerButton { Key = "reallife_tech_partner_button_again", Act = PartnerAct.Again });
            }
            if (PartnerRules.CanCallOff(d, s.Day))   // in the last days of a term a notice would run past it: the term ends first and there is nothing to call off
            {
                page.Buttons.Add(new PartnerButton { Key = "reallife_tech_partner_button_end", Act = PartnerAct.End, Danger = true });
                page.ConfirmTitle = "reallife_tech_partner_confirm_end_title";
                string days = PartnerCatalogue.NoticeDays.ToString(Inv);
                page.ConfirmBody = d.Owed > 0
                    ? Say("reallife_tech_partner_confirm_end_owed", ViewTone.Plain, "partner", partner, "product", s.Product, "days", days, "owed", fmt.Money(d.Owed))
                    : Say("reallife_tech_partner_confirm_end_body", ViewTone.Plain, "partner", partner, "product", s.Product, "days", days);
            }
        }

        // ---------------------------------------------------------------- no deal: who could be asked

        private static void Seek(PartnerPage page, PartnerSource s, IStudioFormat fmt)
        {
            if (s.ProductWhy != PartnerWhy.None)
            {
                page.Lines.Add(Say(PartnerWhy.Key(s.ProductWhy), ViewTone.Warn, "product", s.Product, "partner", string.Empty, "day", string.Empty));
                return;
            }
            page.Lines.Add(Say(s.Game ? "reallife_tech_partner_about_game" : "reallife_tech_partner_about", ViewTone.Plain, "product", s.Product));
            IReadOnlyList<PartnerChoice> list = s.Choices;
            int n = list != null ? list.Count : 0;
            page.Count = n;
            if (n == 0)
            {
                page.Lines.Add(Say("reallife_tech_partner_none", ViewTone.Plain, "product", s.Product));
                return;
            }
            page.Picked = s.Picked < 0 ? 0 : s.Picked >= n ? n - 1 : s.Picked;
            for (int i = 0; i < n; i++)
            {
                PartnerChoice c = list[i];
                string key = c.Why == PartnerWhy.Busy ? "reallife_tech_partner_option_busy" : c.Why == PartnerWhy.Refused ? "reallife_tech_partner_option_refused" : "reallife_tech_partner_option";
                page.Names.Add(Say(key, ViewTone.Plain, "name", c.Name, "mood", fmt.Text(PartnerText.Mood(c.Odds))));
            }
            PartnerChoice x = list[page.Picked];
            if (!x.Open)
            {
                page.Lines.Add(Say(PartnerWhy.Key(x.Why), ViewTone.Warn, "partner", x.Name, "product", s.Product, "day", Dn(x.Until)));
            }
            int light = PartnerRules.Points(x.Cap, s.Own, PartnerCatalogue.HelpLight), full = PartnerRules.Points(x.Cap, s.Own, PartnerCatalogue.HelpFull);
            int lead = PartnerRules.Points(x.Cap, s.Own, PartnerCatalogue.HelpLead);
            page.Lines.Add(Say("reallife_tech_partner_fig_points", ViewTone.Plain, "partner", x.Name, "light", fmt.Whole(light), "full", fmt.Whole(full), "lead", fmt.Whole(lead),
                "cap", fmt.Whole(x.Cap)));
            if (x.Resells)
            {
                page.Lines.Add(Say("reallife_tech_partner_why_resells", ViewTone.Plain, "partner", x.Name, "product", s.Product));
            }
            if (s.Game)
            {
                page.Lines.Add(Say("reallife_tech_partner_fig_game", ViewTone.Plain, "partner", x.Name));
            }
            else
            {
                page.Lines.Add(Say(x.Sells ? "reallife_tech_partner_fig_reach" : "reallife_tech_partner_fig_reach_far", ViewTone.Plain, "partner", x.Name, "reach", fmt.Mille(x.Reach)));
            }
            if (s.Game)
            {
                // a game's partner brings no money: the publisher the pitch offers is the money and the reach
            }
            else if (x.Kind == PartnerKind.Startup)
            {
                page.Lines.Add(Say("reallife_tech_partner_fig_advance_none", ViewTone.Plain, "partner", x.Name));
            }
            else
            {
                long advance = PartnerRules.AdvanceNow(s.Own, PartnerCatalogue.BringsMoney, x.Kind, s.Month, 0);
                page.Lines.Add(advance > 0
                    ? Say("reallife_tech_partner_fig_advance", ViewTone.Plain, "partner", x.Name, "amount", fmt.Money(advance), "product", s.Product)
                    : Say("reallife_tech_partner_fig_advance_nothing", ViewTone.Plain, "partner", x.Name, "product", s.Product));
            }
            page.Lines.Add(Say("reallife_tech_partner_fig_fee", ViewTone.Plain, "amount", fmt.Money(PartnerRules.Fee(s.Law))));
            int mood = PartnerRules.Mood(x.Odds);
            page.Lines.Add(Say(s.Figures ? "reallife_tech_partner_fig_odds_figure" : "reallife_tech_partner_fig_odds", mood == 0 ? ViewTone.Warn : mood == 2 ? ViewTone.Good : ViewTone.Plain,
                "partner", x.Name, "mood", fmt.Text(PartnerText.Mood(x.Odds)), "odds", fmt.Mille(x.Odds)));
            bool waiting = s.Approach != null;
            if (waiting)
            {
                page.Lines.Add(Say("reallife_tech_partner_approach", ViewTone.Plain, "partner", s.ApproachName, "firm", s.Firm, "day", Dn(s.Approach.Day + PartnerCatalogue.ApproachDays)));
            }
            page.Buttons.Add(new PartnerButton
            {
                Key = "reallife_tech_partner_button_ask", PlainKey = "reallife_tech_partner_button_ask_plain", Pairs = new[] { "partner", x.Name }, Act = PartnerAct.Ask, Enabled = x.Open
            });
            if (waiting)
            {
                page.Buttons.Add(new PartnerButton { Key = "reallife_tech_partner_button_way", Act = PartnerAct.Way });
                page.Buttons.Add(new PartnerButton { Key = "reallife_tech_partner_button_calloff_talks", Act = PartnerAct.CallOffTalks });
            }
        }

        // ---------------------------------------------------------------- a firm's Partners and allies

        /// <summary>One of the firm's own deals, for the Rivals card.</summary>
        public struct DealLine
        {
            public string Partner, Product;
            public int Until;
        }

        /// <summary>One of the city's allies, for the Rivals card: a backing (company, startup) or an alliance (company, other).</summary>
        public struct AllyLine
        {
            public int Kind;
            public string Company, Other;
            public int Until;
        }

        /// <summary>
        /// The firm's Partners and allies card: its deals one line each, the city's current backings and alliances, and the last deal that ended, six lines at the most. Fills
        /// <paramref name="into"/> (cleared first). <paramref name="ended"/> is the log's newest entry for the firm, or null.
        /// </summary>
        public static void City(List<ViewLine> into, IReadOnlyList<DealLine> deals, IReadOnlyList<AllyLine> allies, PartnerEnded ended, IStudioFormat fmt)
        {
            into.Clear();
            for (int i = 0; deals != null && i < deals.Count && into.Count < CityLines; i++)
            {
                into.Add(Say("reallife_tech_partner_city_deal", ViewTone.Plain, "partner", deals[i].Partner, "product", deals[i].Product, "day", Dn(deals[i].Until)));
            }
            for (int i = 0; allies != null && i < allies.Count && into.Count < CityLines; i++)
            {
                AllyLine a = allies[i];
                into.Add(Say(a.Kind == RivalryCatalogue.AllyAlliance ? "reallife_tech_partner_city_alliance" : "reallife_tech_partner_city_backing", ViewTone.Plain,
                    "company", a.Company, "other", a.Other, "day", Dn(a.Until)));
            }
            if (ended != null && into.Count < CityLines)
            {
                into.Add(Say("reallife_tech_partner_city_ended", ViewTone.Plain, "partner", ended.Called, "product", ended.Product, "day", Dn(ended.Day)));
            }
            if (into.Count == 0)
            {
                into.Add(Say("reallife_tech_partner_city_none", ViewTone.Plain));
            }
        }

        public const int CityLines = 6;
    }
}
