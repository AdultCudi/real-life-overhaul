using System;
using Extensions;
using Localizor;

namespace RealLifeOverhaul.Markets
{
    /// <summary>The stock market's words: prices with their cents, sums in whole units. Built when a page is written, never per frame.</summary>
    public static class MarketText
    {
        private const string P = "reallife";   // apart, so a key made of parts is not taken for a whole key

        private static readonly string[] WhyKeys = Keys(P + "_mkt_why_", "none", "closed", "held", "behind", "no_shares", "no_money", "too_large", "holding_limit", "not_listed",
            "no_borrow", "no_margin", "below_margin", "bad_price", "too_many", "halted", "expired", "cancelled", "company_gone", "forced", "nothing_held", "stop_side", "profit_side",
            "switched", "locked");

        private static string[] Keys(string prefix, params string[] names)
        {
            var keys = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                keys[i] = prefix + names[i];
            }
            return keys;
        }

        public static string T(string key)
        {
            return key.GetLocalization();
        }

        /// <summary>A text with its names filled in: name, value, name, value.</summary>
        public static string Fill(string key, params string[] pairs)
        {
            string text = key.GetLocalization();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                text = text.Replace("{" + pairs[i] + "}", pairs[i + 1] ?? string.Empty);
            }
            return text;
        }

        public static string Why(OrderWhy why)
        {
            int i = (int)why;
            return T(i >= 0 && i < WhyKeys.Length ? WhyKeys[i] : WhyKeys[0]);
        }

        /// <summary>
        /// The same, with the company's own most when the holding option is not the tenth: the old sentence says "a tenth",
        /// and every language has it, so it stays for the default.
        /// </summary>
        public static string Why(OrderWhy why, Stock s)
        {
            int bp = s != null && why == OrderWhy.HoldingLimit ? MarketTrading.MostHeldBp(s) : MarketCatalogue.HoldingShareBp;
            return bp == MarketCatalogue.HoldingShareBp ? Why(why) : Fill("reallife_mkt_why_holding_most", "pct", Share(bp));
        }

        /// <summary>A whole share in basis points: "25%".</summary>
        public static string Share(int bp)
        {
            return (bp / 100).ToString() + "%";
        }

        public static string Price(int cents)
        {
            return (cents / 100f).ToCurrencyFormat();
        }

        /// <summary>Money a share in hundredths of a cent, written with its cents.</summary>
        public static string PerShare(int tenThousandths)
        {
            return (tenThousandths / 10000f).ToCurrencyFormat();
        }

        public static string Money(long amount)
        {
            return ((double)amount).ToShortCurrencyFormat();
        }

        /// <summary>A large sum shortened: "1.2M".</summary>
        public static string Large(double amount)
        {
            return amount.ToShortCurrencyFormat(true);
        }

        /// <summary>A move in basis points with its sign: "+1.25%", "-0.80%".</summary>
        public static string Change(int bp)
        {
            return (bp > 0 ? "+" : string.Empty) + (bp / 100f).ToString("0.00") + "%";
        }

        /// <summary>A share of something in basis points: "4.2%".</summary>
        public static string Percent(int bp)
        {
            return (bp / 100f).ToString("0.0") + "%";
        }

        public static string News(in MarketNews n, MarketState s)
        {
            string key = NewsKey(n, s, out string[] data);
            return key.Length > 0 ? Fill(key, data) : string.Empty;
        }

        // Why a company's holders voted a merger with a rival's holding down: nothing named, then what weighed most against it (a BoardWant: what they were paid, the profit, the
        // growth and the debt of the two together; the last two wants are an owner's with a say or a preference, which a public holder has not).
        private static readonly string[] MergerRefusedKeys =
        {
            "reallife_mkt_news_merger_refused", "reallife_mkt_news_merger_refused_value", "reallife_mkt_news_merger_refused_profit", "reallife_mkt_news_merger_refused_growth",
            "reallife_mkt_news_merger_refused_debt", "reallife_mkt_news_merger_refused", "reallife_mkt_news_merger_refused"
        };

        /// <summary>A company's standing offer in a few words: a bid for it, or the merger its shareholders are to vote on (Extras/MergerRules).</summary>
        public static string BidStatus(Stock k)
        {
            return Fill(MergerRules.IsMergerOf(k) ? "reallife_mkt_status_merger" : "reallife_mkt_status_bid", "price", Price(k.BidCents), "day", k.BidEndDay.ToString());
        }

        // True for a line about a merger of a company with a rival's listed holding (Extras/MergerRules): the line names the holding (C), which a takeover's never is.
        private static bool Merger(in MarketNews n, MarketState s, Stock k) => k != null && MergerRules.IsLine(s, n.Stock, n.C);

        /// <summary>A piece of news as its sentence's key and names, which the City Ledger keeps; an empty key for a kind it does not know.</summary>
        public static string NewsKey(in MarketNews n, MarketState s, out string[] data)
        {
            Stock k = n.Stock > 0 && s != null ? s.Stock(n.Stock) : null;
            string name = k != null ? k.Name : string.Empty;
            switch (n.Kind)
            {
                case MarketNewsKind.Close:
                    data = new[] { "level", (n.A / 100.0).ToString("N2"), "change", Change(n.B) };
                    return "reallife_mkt_news_close";
                case MarketNewsKind.Mover:
                    data = new[] { "name", name, "change", Percent(Math.Abs(n.A)) };   // the verb carries the sign
                    return n.A >= 0 ? "reallife_mkt_news_up" : "reallife_mkt_news_down";
                case MarketNewsKind.Results:
                    data = new[] { "name", name, "eps", PerShare(n.A), "consensus", PerShare(n.B), "move", Change(n.C) };
                    return n.A >= n.B ? "reallife_mkt_news_results_beat" : "reallife_mkt_news_results_miss";
                case MarketNewsKind.Dividend:
                    data = new[] { "name", name, "amount", Price(n.A), "record", n.B.ToString(), "pay", n.C.ToString() };
                    return "reallife_mkt_news_dividend";
                case MarketNewsKind.Listing:
                    if (n.A > 0)
                    {
                        data = new[] { "name", name, "price", Price(n.A) };
                        return "reallife_mkt_news_listed";
                    }
                    data = new[] { "name", NameOf(n.Stock), "day", n.B.ToString() };
                    return "reallife_mkt_news_listing";
                case MarketNewsKind.Failure:
                    data = new[] { "name", name, "price", Price(n.A) };
                    return n.A > 0 ? "reallife_mkt_news_failed_paid" : "reallife_mkt_news_failed";
                case MarketNewsKind.Bid:
                    if (Merger(n, s, k))
                    {
                        // a rival's holding and the company agreed to merge (Extras/MergerRules): the chance is the holders' as the figures stand when the line is read
                        Stock holding = s.Stock(n.C);
                        bool open = k.BidCents > 0 && k.BidderId == n.C && k.BidEndDay == n.B;   // the vote has not been held yet
                        int chance = open ? MergerRules.Chance(s, k, holding, out int _) : 0;
                        data = new[] { "name", name, "price", Price(n.A), "day", n.B.ToString(), "bidder", holding.Name, "chance", (chance / 10).ToString() };
                        return open ? "reallife_mkt_news_merger" : "reallife_mkt_news_merger_was";
                    }
                    data = new[] { "name", name, "price", Price(n.A), "day", n.B.ToString(), "bidder", s != null && s.Stock(n.C) != null ? s.Stock(n.C).Name : string.Empty };
                    return n.C > 0 ? "reallife_mkt_news_bid_by" : "reallife_mkt_news_bid";
                case MarketNewsKind.BidDone:
                    if (Merger(n, s, k))
                    {
                        data = new[] { "name", name, "price", Price(n.A), "bidder", s.Stock(n.C).Name };
                        return "reallife_mkt_news_merged";
                    }
                    data = new[] { "name", name, "price", Price(n.A) };
                    return "reallife_mkt_news_taken_over";
                case MarketNewsKind.BidFailed:
                    if (Merger(n, s, k))
                    {
                        data = new[] { "name", name, "bidder", s.Stock(n.C).Name, "chance", (n.B / 10).ToString(), "days", ExtrasCatalogue.MergerRestDays.ToString() };
                        return MergerRefusedKeys[Math.Max(0, Math.Min(MergerRefusedKeys.Length - 1, n.A))];
                    }
                    data = new[] { "name", name };
                    return "reallife_mkt_news_bid_failed";
                case MarketNewsKind.Split:
                    data = new[] { "name", name, "ratio", n.A.ToString(), "day", n.B.ToString() };
                    return "reallife_mkt_news_split";
                case MarketNewsKind.Crash:
                    data = new[] { "change", Change(n.A) };
                    return "reallife_mkt_news_crash";
                case MarketNewsKind.Sector:
                    data = new[] { "sector", Sector((MarketSector)Math.Max(0, Math.Min((int)MarketSector.Count - 1, n.A))), "change", Change(n.B) };
                    return n.B >= 0 ? "reallife_mkt_news_sector_up" : "reallife_mkt_news_sector_down";
                case MarketNewsKind.Rate:
                    data = new[] { "points", (Math.Abs(n.A) / 100f).ToString("0.00"), "change", Change(n.B) };
                    return n.A > 0 ? "reallife_mkt_news_rate_up" : "reallife_mkt_news_rate_down";
                case MarketNewsKind.Mania:
                    data = new[] { "sector", Sector((MarketSector)Math.Max(0, Math.Min((int)MarketSector.Count - 1, n.A))) };
                    return n.B == 1 ? "reallife_mkt_news_craze" : "reallife_mkt_news_craze_burst";
                case MarketNewsKind.Crisis:
                    data = new[] { "name", name, "change", Percent(n.A) };
                    return "reallife_mkt_news_crisis";
                case MarketNewsKind.Windfall:
                    data = new[] { "name", name, "change", Percent(n.A) };
                    return "reallife_mkt_news_windfall";
                case MarketNewsKind.Delisted:
                    data = new[] { "name", name, "price", Price(n.A) };
                    return "reallife_mkt_news_delisted";
                // A player's own company: what the city hears of it; its founder's refusals and another city's company leaving
                // are no news.
                case MarketNewsKind.OwnPriced:
                    data = new[] { "name", s != null && k == null ? s.Listing.Name : name, "price", Price(n.A), "day", n.B.ToString() };
                    return "reallife_mkt_news_own_priced";
                case MarketNewsKind.OwnPulled:
                    data = new[] { "name", s != null ? s.Listing.Name : string.Empty, "price", Price(n.A) };
                    return "reallife_mkt_news_own_pulled";
                case MarketNewsKind.OwnDeal:
                    data = new[] { "name", name, "count", Math.Abs((long)n.A).ToString("N0"), "price", Price(n.B) };
                    return n.A > 0 ? "reallife_mkt_news_own_deal_buy" : "reallife_mkt_news_own_deal_sell";
                case MarketNewsKind.OwnBuyBack:
                    data = new[] { "name", name, "count", n.A.ToString("N0"), "price", Price(n.B) };
                    return "reallife_mkt_news_own_buyback";
                case MarketNewsKind.OwnIssue:
                    data = new[] { "name", name, "count", n.A.ToString("N0"), "price", Price(n.B) };
                    return "reallife_mkt_news_own_issue";
                case MarketNewsKind.OwnMeeting:
                    data = new[] { "name", name, "result", ListingText.Meeting(n.A), "against", Percent(n.B) };
                    return (n.A & (ListingVotes.PayLost | ListingVotes.PayoutVoted | ListingVotes.BoardLost | ListingVotes.DemandPassed)) != 0
                        ? "reallife_mkt_news_own_meeting_revolt" : "reallife_mkt_news_own_meeting";
                case MarketNewsKind.OwnActivist:
                    data = new[] { "name", name, "stake", Percent(n.A), "demand", ListingText.Demand((ActivistDemand)n.B), "day", n.C.ToString() };
                    return "reallife_mkt_news_own_activist";
                case MarketNewsKind.OwnWithdrawn:
                    data = new[] { "name", name };
                    return "reallife_mkt_news_own_withdrawn";
                case MarketNewsKind.OwnPrivate:
                    data = new[] { "name", name, "price", Price(n.A) };
                    return "reallife_mkt_news_own_private";
                case MarketNewsKind.OwnDisgorged:
                    data = new[] { "name", name, "amount", Money(n.A) };
                    return "reallife_mkt_news_own_disgorged";
                case MarketNewsKind.OwnBidBlocked:
                    data = new[] { "name", name };
                    return n.A == 1 ? "reallife_mkt_news_own_bid_blocked" : "reallife_mkt_news_own_bid_refused";
                case MarketNewsKind.OwnAudit:
                    data = new[] { "name", name, "found", ListingText.Findings(n.A) };
                    return "reallife_mkt_news_own_audit";
                case MarketNewsKind.OwnSector:
                    data = new[] { "name", name, "from", Sector((MarketSector)Math.Max(0, Math.Min((int)MarketSector.Count - 1, n.A))),
                        "to", Sector((MarketSector)Math.Max(0, Math.Min((int)MarketSector.Count - 1, n.B))) };
                    return "reallife_mkt_news_own_sector";
                case MarketNewsKind.Builder:
                    data = new[] { "name", name, "change", Percent(Math.Abs(n.B)) };   // the sentence carries the way it went
                    return BuilderKey((BuilderNewsKind)n.A, n.C);
                case MarketNewsKind.Paid:
                {
                    // A dividend paid to this machine's player, never in the city's line nor the Ledger.
                    BotFirm f = n.B > 0 ? MarketBots.Firm(n.B) : null;
                    data = new[] { "name", name, "amount", Money(n.A), "firm", f != null ? f.Name : string.Empty };
                    return f != null ? "reallife_mkt_news_paid_bot" : "reallife_mkt_news_paid";
                }
                case MarketNewsKind.Reverse:
                    data = new[] { "name", name, "ratio", n.A.ToString(), "day", n.B.ToString() };
                    return "reallife_mkt_news_reverse";
                case DerivedNews.Why:
                {
                    // Why a sector or a large company moved: only a cause the engine applied that day (MarketWhy).
                    return MarketWhyText.Line(n, s, out _, out data);
                }
                case DerivedNews.OwnFall:
                    if (k == null || k.Own == null || k.Own.Fall.PeakCents <= 0)
                    {
                        data = new string[0];
                        return string.Empty;   // the figures it was told by are not kept past a load
                    }
                    data = OwnFallText.Pairs(k.Own.Fall, k);
                    return "reallife_own_fall_note";
                case DerivedNews.Segment:
                    data = new[] { "name", name, "segment", Size((MarketSize)Math.Max(0, Math.Min((int)MarketSize.Small, n.A))), "worth", Large(n.C * 1000000.0) };
                    return n.A < n.B ? "reallife_mkt_news_segment_up" : "reallife_mkt_news_segment_down";
                case MarketNewsKind.Block:
                {
                    // A holding that passed a 5% step: the player's is "a holder", a tycoon's is their holding by name.
                    Stock holder = n.C > 0 && s != null ? s.Stock(n.C) : null;
                    data = new[] { "name", name, "stake", Percent(n.A), "holder", holder != null ? holder.Name : NameOf(n.C) };
                    return n.C > 0 ? (n.B >= 0 ? "reallife_mkt_news_block_rival" : "reallife_mkt_news_block_rival_sold") : n.B >= 0 ? "reallife_mkt_news_block" : "reallife_mkt_news_block_sold";
                }
                default:
                    data = new string[0];
                    return string.Empty;
            }
        }

        // A builder's news by what it was and, for a tender, how big the works were; empty for a kind this version does not know.
        private static string BuilderKey(BuilderNewsKind kind, int weight)
        {
            switch (kind)
            {
                case BuilderNewsKind.TenderWon: return weight >= BuilderMarket.WeightMost ? "reallife_mkt_news_builder_won_landmark"
                    : weight >= BuilderMarket.PublicWeight ? "reallife_mkt_news_builder_won_public" : "reallife_mkt_news_builder_won";
                case BuilderNewsKind.Finished: return "reallife_mkt_news_builder_finished";
                case BuilderNewsKind.Late: return "reallife_mkt_news_builder_late";
                case BuilderNewsKind.Developed: return "reallife_mkt_news_builder_developed";
                case BuilderNewsKind.Bribery: return "reallife_mkt_news_builder_bribery";
                case BuilderNewsKind.Strike: return "reallife_mkt_news_builder_strike";
                case BuilderNewsKind.Rigged: return "reallife_mkt_news_builder_rigged";
                case BuilderNewsKind.Award: return "reallife_mkt_news_builder_award";
                default: return string.Empty;
            }
        }

        // A company not in the market yet, a listing announced: its name from the catalogue.
        private static string NameOf(int id)
        {
            CompanyDef d = MarketCatalogue.Find(id);
            return d != null ? d.Name : string.Empty;
        }

        public static string Sector(MarketSector sector)
        {
            int i = (int)sector;
            return T(i >= 0 && i < MarketCatalogue.SectorKeys.Length ? MarketCatalogue.SectorKeys[i] : MarketCatalogue.SectorKeys[0]);
        }

        public static string Size(MarketSize size)
        {
            int i = (int)size;
            return T(i >= 0 && i < MarketCatalogue.SizeKeys.Length ? MarketCatalogue.SizeKeys[i] : MarketCatalogue.SizeKeys[0]);
        }
    }
}
