using System;
using System.Globalization;
using Localizor;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The line tenders' words: the buyer's name, a size, a provider, a price a month, a day, and each page's and notice's text filled with them, through the utilities' one way of filling a
    /// text, so the game's table, the kit and the notices say the same. Cost a frame: nothing; a few strings built when a page is drawn or a notice told.
    /// </summary>
    public static class LineMarketText
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The firm that puts a hall's tender out: its name from the cast of rival firms (the bridge), or a plain word if the cast is not known.</summary>
        public static string Buyer(int hall)
        {
            Func<string[]> names = UtilitiesBridges.RivalNames;
            string[] list = names != null ? names() : null;
            return list != null && hall >= 0 && hall < list.Length ? list[hall] : UtilitiesText.T("reallife_net_lines_buyer_unknown");
        }

        public static string Size(int step) => UtilitiesText.Gbps(LeasedLineCatalogue.Mbps[LeasedLineRules.Step(step)]);

        public static string District(string id) => string.IsNullOrEmpty(id) ? string.Empty : id.GetLocalization();

        /// <summary>A bidder's name: the carriers, one of the three rivals, or the player's company (sold, its buyer's).</summary>
        public static string Bidder(int bidder, bool sold = false)
        {
            if (bidder == LineMarketCatalogue.Company)
            {
                return UtilitiesText.T(sold ? BroadbandCatalogue.SoldNameKey : BroadbandCatalogue.OwnNameKey);
            }
            return bidder >= 1 && bidder <= LineProviderCatalogue.Count ? UtilitiesText.T(LineProviderCatalogue.NameKey[bidder - 1]) : UtilitiesText.T("reallife_net_lines_carriers");
        }

        /// <summary>A line's price a month at a share of the carriers' list at the level, in money as the game writes it.</summary>
        public static string Price(int step, int share, int level) => UtilitiesText.Money(LineMarketRules.MonthCents(step, share, level) / 100f);

        public static string Day(int day) => UtilitiesText.Day(day);

        public static string Whole(int n) => n.ToString(Inv);

        /// <summary>A service level, per mille, as a percentage (99.5).</summary>
        public static string Uptime(int perMille) => (perMille / 10f).ToString("0.#", UtilitiesText.Culture);

        public static string[] StanceKeys = { "reallife_util_line_stance_undercut", "reallife_util_line_stance_match", "reallife_util_line_stance_premium" };

        public static string StanceName(int stance) => UtilitiesText.T(StanceKeys[Math.Max(0, Math.Min(2, stance))]);

        public static string CrewName(int crew)
        {
            return UtilitiesText.T(crew <= 0 ? "reallife_util_line_crew_fast" : crew == 1 ? "reallife_util_line_crew_standard" : "reallife_util_line_crew_economy");
        }

        /// <summary>The session's one line of what it is about: the buyer, the size, the district and the going price (the lowest quote of the rivals).</summary>
        public static string Subject(LineTender t, int level)
        {
            return UtilitiesText.T("reallife_util_line_subject", "buyer", Buyer(t.Hall), "speed", Size(t.Step), "district", District(t.District),
                "price", Price(t.Step, LineMarketRules.Lowest(t.Quotes), level));
        }
    }
}
