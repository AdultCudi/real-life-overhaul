namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The three rival line providers that sell a data centre business fibre beside the carriers and the player's own company: every figure with its unit and why it is what
    /// it is. They are the city's listed telecom companies (Markets/MarketCatalogue ids 43, 44 and 45), so a name the player meets on the Stocks page is the one that quotes a
    /// line. A provider is a "maker" here: 0 is the carriers (or, with <see cref="Account.LineOwn"/>, the player's own company), 1 to 3 are the rows below, in the order of
    /// the tables. A picker lists each at <see cref="InternetCatalogue.ChallengerFirst"/> plus its row. Checked offline (EconomyCheck, --net-providers). Nothing per frame.
    /// </summary>
    public static class LineProviderCatalogue
    {
        public const int Count = 3;
        public const int Fibreway = 1, Wirecastle = 2, Signalhill = 3;   // the makers, in the tables' order

        /// <summary>The providers' ids, for the log and the checks.</summary>
        public static readonly string[] Id = { "fibreway", "wirecastle", "signalhill" };

        /// <summary>Their names: the listed company's own, a key each.</summary>
        public static readonly string[] NameKey = { "reallife_net_provider_fibreway", "reallife_net_provider_wirecastle", "reallife_net_provider_signalhill" };

        /// <summary>The company each is on the Stocks page (Markets/MarketCatalogue id): Fibreway Networks, Wirecastle Broadband, Signalhill Telecom.</summary>
        public static readonly int[] MarketId = { 45, 44, 43 };

        /// <summary>A line's price a month, thousandths of the carriers' list at the step, before the quarter's wobble: Fibreway the cheapest and smallest, Signalhill the national operator and the dearest.</summary>
        public static readonly int[] PriceShare = { 880, 940, 1060 };

        /// <summary>The installation fee, thousandths of the carriers' fee at the class the provider lays by (<see cref="DistrictClass"/>).</summary>
        public static readonly int[] FeeShare = { 900, 1000, 850 };

        /// <summary>Days added to the wait: Fibreway's small crews are slow, Wirecastle's a little, Signalhill's fastest crews take days off (never under <see cref="DaysLeast"/>).</summary>
        public static readonly int[] DaysOffset = { 4, 2, -3 };

        /// <summary>True where the wait and the fee follow what the district has (fibre, cable, nothing) as the carriers' do; false where the provider lays only in a street its own fibre already runs in.</summary>
        public static readonly bool[] DistrictClass = { false, false, true };

        /// <summary>The largest line each sells, Mbps (a ceiling, never a step, so a step the carriers add later needs no edit): the picker lists only the steps up to it.</summary>
        public static readonly int[] LargestMbps = { 10000, 40000, int.MaxValue };

        /// <summary>Per mille of days a provider's service holds: shown beside each offer and used to weigh a bid. No outage is drawn for a line (the carriers hold a service level), so it is never a charge.</summary>
        public static readonly int[] Uptime = { 985, 990, 999 };

        /// <summary>The service level the carriers hold, per mille.</summary>
        public const int CarriersUptime = 995;

        /// <summary>The districts each has fibre in on the day it begins (a save's first day of the feature), and the days between one more being laid; Signalhill is everywhere (<see cref="Everywhere"/>).</summary>
        public static readonly int[] StartDistricts = { 2, 3, 0 };
        public static readonly int[] DigEvery = { 90, 120, 0 };

        /// <summary>True for the provider that has fibre in every district from the start and needs none laid: it quotes the carriers' dig where nothing runs.</summary>
        public static readonly bool[] Everywhere = { false, false, true };

        /// <summary>A quote's share never under three quarters of the carriers' list (a rack still pays at every step: the floor the own line's price keeps too) and never over this.</summary>
        public const int ShareLeast = 750, ShareMost = 1100;

        /// <summary>A quarter's wobble on a provider's share, thousandths either way (plus or minus 4 percent), drawn from the save's seed.</summary>
        public const int Swing = 40;

        /// <summary>The wait is never under this many days, whatever a provider's crews do.</summary>
        public const int DaysLeast = 3;

        /// <summary>Months to a quarter: a quote moves with the quarter and is held for the life of the line once ordered.</summary>
        public const int QuarterMonths = 3;

        /// <summary>The purposes of this feature's draws (InternetRules.Draw), apart from every other draw of the internet's.</summary>
        public const int WobblePurpose = 71, VariantPurpose = 73;

        /// <summary>The notices a provider's new fibre is told in, two voices each (a seeded pick); null for the provider that lays none.</summary>
        public static readonly string[][] LaidKeys =
        {
            new[] { "reallife_net_toast_line_laid_fibreway_1", "reallife_net_toast_line_laid_fibreway_2" },
            new[] { "reallife_net_toast_line_laid_wirecastle_1", "reallife_net_toast_line_laid_wirecastle_2" },
            null
        };

        /// <summary>The notice that a line was ordered, in each provider's own voice.</summary>
        public static readonly string[] BoughtKey =
        {
            "reallife_net_toast_line_bought_fibreway", "reallife_net_toast_line_bought_wirecastle", "reallife_net_toast_line_bought_signalhill"
        };

        /// <summary>What each is, in a line under the picker.</summary>
        public static readonly string[] AboutKey = { "reallife_net_box_line_about_fibreway", "reallife_net_box_line_about_wirecastle", "reallife_net_box_line_about_signalhill" };
    }
}
