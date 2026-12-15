namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The line tenders of the city's cloud firms and what the player's broadband company earns by winning one: every figure with its unit and why it is what it is. A tender is a
    /// rival tech firm's call for a dedicated line to one of its halls; the carriers, the three rival providers and, when the player bids at the headquarters' desk, the company
    /// answer it, and the buyer chooses by a seeded draw weighed by price, wait, service level, who holds the hall now and (for the company) how long the district has trusted
    /// the network. Game-free; checked offline (EconomyCheck, --net-tenders). Nothing per frame.
    /// </summary>
    public static class LineMarketCatalogue
    {
        /// <summary>The buyers: the city's twelve rival tech firms, one hall each (Tech/Hiring/HiringCatalogue.RivalFirms, held equal by a check). Utilities never names Tech: the names come
        /// through a bridge.</summary>
        public const int Halls = 12;

        /// <summary>The hall of the rival firm that is a line provider itself buys from the others (the firm at this place of the list is the provider of this maker, 0 for none); held by a
        /// check against the names.</summary>
        public static readonly int[] OwnMaker = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, LineProviderCatalogue.Signalhill, LineProviderCatalogue.Fibreway };

        /// <summary>Days a tender stays open for bids, and the days before a line ends that the hall puts it out again.</summary>
        public const int OpenDays = 14;

        /// <summary>The first tender of a hall opens this many days after the market began in the save, plus a draw of up to <see cref="FirstSpread"/>, so the twelve are staggered.</summary>
        public const int FirstLeast = 10, FirstSpread = 110;

        /// <summary>A line runs this many days at least, and up to this many more by a draw (the band of Tech/Infra/ColoRules' colocation terms, a year to two).</summary>
        public const int TermLeast = 360, TermSpread = 361;

        /// <summary>
        /// Per mille of a tender's draws that go to a district the company has open, when it has one: a buyer is drawn to where a new network already runs, so a player with one dug district
        /// does not wait years for a tender they can bid on. A balance figure the owner can read; the rest of the draws are over the whole city.
        /// </summary>
        public const int OwnPull = 350;

        /// <summary>Per mille of the tenders by the step of the line asked for (50 racks to 1000 racks): the middle sizes the most, the mean list price about $55,000 a month. A step past the
        /// table (400 Gbps and 1 Tbps, for halls of 4,000 and 10,000 racks) gets <see cref="MoreStepWeight"/>: about one tender in 27 for each.</summary>
        public static readonly int[] StepWeights = { 150, 250, 350, 250 };
        public const int MoreStepWeight = 40;

        /// <summary>
        /// What the company pays to carry a line, per mille of the carriers' list price: it buys the capacity from the carriers in bulk, a fifth under what they sell a hall, and keeps the
        /// lateral up. The own line's price of 800 to the company's own centre was set at no more than this plus the upkeep, so 650 leaves room for a margin.
        /// </summary>
        public const int CostShare = 650;

        /// <summary>The company never quotes under its cost plus this much, per mille of the cost (5 percent): a stance that would is held at that floor and the notice says so.</summary>
        public const int FloorMargin = 1050;

        /// <summary>The company's installation costs this per mille of the carriers' fee where fibre runs, paid at go-live (the engineers and the cross connect).</summary>
        public const int InstallCostShare = 500;

        /// <summary>The company's quote against the lowest rival's, per mille, for the stances Undercut, Match and Premium.</summary>
        public static readonly int[] StanceShare = { 850, 1000, 1150 };

        /// <summary>The installation days against the company's usual, per mille, and the fee against its usual, for Fast crews, Standard and Economy.</summary>
        public static readonly int[] CrewDays = { 600, 1000, 1500 };
        public static readonly int[] CrewFee = { 1250, 1000, 850 };

        /// <summary>The minutes the choices add at the desk (the panel's own skip and fast forward apply), and the session's base: the price stances, then the crews.</summary>
        public static readonly int[] StanceMinutes = { 10, 10, 15 };
        public static readonly int[] CrewMinutes = { 20, 10, 5 };
        public const int BaseMinutes = 20;

        /// <summary>The stance and the crews a manager judges sound, and a player's menu default: Match and Standard.</summary>
        public const int SoundStance = 1, SoundCrew = 1;

        /// <summary>The company's days at least for a line, as the carriers' (no line is live in under this).</summary>
        public const int DaysLeast = 3;

        /// <summary>A buyer weighs the provider that holds the hall now this much better, per mille, on a renewal.</summary>
        public const int HolderWeight = 1100;

        /// <summary>The company's trust weight runs from this per mille at a district's opening to 1000 when the district trusts it fully (9 months): 400 + 600 * trust.</summary>
        public const int TrustFloor = 400, TrustSpan = 600;

        /// <summary>The provider's uptime weighs against the buyer by this many per mille of weight for each per mille under 1000 (999 is 992, 985 is 880).</summary>
        public const int UptimeSlope = 8;

        /// <summary>The wait counts as this many days of delay already (30 days of wait halves the weight).</summary>
        public const int TimeHalf = 30;

        /// <summary>What the books keep: the tenders (the oldest closed dropped), the lines held (the oldest ended dropped), the results the page lists.</summary>
        public const int TendersMost = 40, LinesMost = 24, ResultsShown = 12;

        /// <summary>The purposes of this feature's draws (InternetRules.Draw), apart from every other draw of the internet's and the rival providers' (71, 73).</summary>
        public const int FirstPurpose = 81, TermPurpose = 83, StepPurpose = 84, DistrictPurpose = 85, PullPurpose = 86, ChoicePurpose = 87, VoicePurpose = 89;

        /// <summary>The bidders, in the order a choice is walked: the carriers, the three rival providers (their makers 1 to 3), then the player's company.</summary>
        public const int Carriers = 0, Company = 4, Bidders = 5;

        /// <summary>The transaction keys the company's takings and cost are booked under (the cost reuses the broadband network's).</summary>
        public const string LinesKey = "reallife_transaction_broadband_lines", InstallKey = "reallife_transaction_broadband_lines_install";

        /// <summary>The saved key of the market, and the tender's Guide facts' names.</summary>
        public const string StoreKey = "reallife:linemarket";

        /// <summary>The session of the headquarters' desk.</summary>
        public const string SessionId = "util_line_tender";
    }
}
