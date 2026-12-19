namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// Every figure of the stock market's extras: seeded and reverse splits and the founder's own, the index fund, block
    /// trades, a bank of the player's on the market and what the rival tycoons do with all of them. Game-free; read by the
    /// Guide and the offline checks. Money is whole units unless a name says cents; shares of something are bp.
    /// </summary>
    public static class ExtrasCatalogue
    {
        // ---- splits
        public const int SplitLevelLeastCents = 18000;   // a board's own level: each company splits over a price between this...
        public const int SplitLevelStepCents = 1000;     // ...in steps of this...
        public const int SplitLevelSteps = 12;           // ...up to the market's old level (MarketCatalogue.SplitAboveCents), by its id
        public const int ReverseAfterDays = 10;          // market days running under a unit before a sound company puts its shares together
        public const double ReverseDistressMost = 0.5;   // a company nearer failing than this does not: the penny rule takes it
        public const int ReverseTargetCents = 1000;      // at the start's prices: the price a consolidation aims over
        public static readonly int[] ReverseRatios = { 2, 5, 10, 20, 50 };   // old shares for one new: the smallest that reaches the target
        public static readonly int[] FounderForward = { 2, 3, 5, 10 };       // the founder's choices: new shares for one old...
        public static readonly int[] FounderReverse = { 2, 5, 10 };          // ...and old shares for one new
        public const int FounderSplitLeastCents = 500;   // at the start's prices: no split takes a share under this
        public const int FounderReverseMostCents = 15000;   // no consolidation takes a share over this: under every board's level, so it is not split again at once
        public const int SplitsKept = 48;                // splits remembered for the charts' notes
        public const int SplitWaitsKept = 16;            // splits decided on this build and still to take effect that are remembered (they are at most a few days long)
        public const int RatioMost = 50;                 // the largest ratio either way a save's line may hold

        // ---- the index fund
        public const string FundName = "City Index Fund";   // a name of its own, as a company's: never translated
        public const string FundTicker = "CIF";
        public const int FundUnitDivisor = 10;           // a unit is the index's points over this, in money: 100 a unit at 1,000 points
        public const int FundFeeBp = 30;                 // a year, taken out of the fund's worth a market day at a time
        public const int FundHoldingBp = 200;            // the most of the whole market's float one holder's units may stand for
        public const int FundDuesMost = 24;              // payment days kept at once (a company pays within a few days of its record)

        // ---- block trades
        public const int BlockListedDays = 20;           // market days a company has traded before a block is dealt in it
        public const int DiscloseStepBp = 500;           // a holding is told to the market at each 5% it passes, up or down
        public const int DisclosuresKept = 64;

        // ---- a bank of the player's own on the market
        public const string BankPlace = "#bank";         // the place of the bank's stock: no business's place is written like it
        public const int BankAgeYears = 1;               // game years the bank has run before it may list
        public const int BankQuartersLeast = 4;          // complete quarters of its own books
        public const int BankProfitQuartersLeast = 3;    // ...of the last four in profit
        public const double BankBookMost = 3.0;          // its worth is never counted over this many times its own capital
        public static readonly int[] BankFloatSteps = { 1000, 1500, 2000, 2500, 3000, 4000 };   // bp of the bank offered
        public const int BankFloatDefault = 2000;
        public const int BankDaysKept = 600;             // days of the bank's own takings, profit and capital kept at the most (three game years of any length the game has)
        public const int BankLookBackYears = ListingCatalogue.BooksLookBackYears;  // game years of the bank's days kept: a whole company's listing look back, so no day is in two stocks
        public const int BankQuartersKept = 12;

        // ---- the rival tycoons
        public const int RivalEveryDays = 30;            // a tycoon looks at the market once in this many days, on a day of their own
        public const int RivalLooksMost = 12;            // looks a tycoon makes at once after days passed unseen (a load, a long sleep): every day passed is played, the rest next second
        public const int RivalFundBp = 150;             // of their worth, what a tycoon keeps in the fund at most
        public const int RivalFundStepBp = 50;           // ...bought this much of their worth at a time
        public const int RivalBlockBp = 100;             // of their worth, a block of another company
        public const int RivalStakesMost = 4;            // companies a tycoon holds blocks of at once
        public const int RivalStakeMostBp = 500;         // of one company, a tycoon's blocks together: under the first disclosure but for a rival's holding
        public const int RivalArmChance = 250;           // per mille a look: a tycoon whose holding is listed puts a bank or a lab of its own on the market
        public const int RivalArmWorthBp = 800;          // of their worth, what the arm is worth when it lists
        public const int RivalSellChance = 200;          // per mille a look: a tycoon sells a block they hold

        // A rival's listed holding merges with a listed company of the city (Extras/MergerRules), by the rules of the player's own boards (Economy/Holding/BoardRules).
        public const int MergerChance = 150;             // per mille a look: a tycoon whose holding is listed and rested proposes a merger
        public const int MergerHeldDays = 60;            // days they have held a block of the company, or with none it has traded, before they propose
        public const int MergerMostBp = 5000;            // the company is worth at most this share of the holding (MergerRules.Carries holds the debt it leaves)
        public const int MergerPremiumLeastBp = 500, MergerPremiumMostBp = 3000, MergerPremiumStepBp = 500;   // what the holders are offered over the close
        public const int MergerNoticeDays = 10;          // market days of notice before the holders vote
        public const int MergerRestDays = 60;            // days a holding rests after a merger made or refused
        public static readonly string[] ArmWords = { "Bank", "Labs" };   // the arm's name after the holding's first word: never translated

        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }

    /// <summary>The keys of the sentences that say why something of the extras cannot be done, each in its enum's order; the first is never shown. Game-free, so the checks count them.</summary>
    public static class ExtrasKeys
    {
        /// <summary>A sentence for each <see cref="SplitWhy"/>, in its order; the first is never shown.</summary>
        public static readonly string[] SplitWhyKeys =
        {
            "reallife_stx_why_none", "reallife_stx_why_off", "reallife_stx_split_why_not_mine", "reallife_stx_split_why_firm", "reallife_stx_split_why_board",
            "reallife_stx_split_why_pending", "reallife_stx_split_why_bid", "reallife_stx_split_why_ratio", "reallife_stx_split_why_low", "reallife_stx_split_why_high"
        };

        /// <summary>A sentence for each <see cref="FundWhy"/>.</summary>
        public static readonly string[] FundWhyKeys =
        {
            "reallife_stx_why_none", "reallife_stx_why_off", "reallife_stx_why_closed", "reallife_stx_why_held", "reallife_stx_fund_why_bad", "reallife_stx_why_money",
            "reallife_stx_fund_why_units", "reallife_stx_fund_why_large", "reallife_stx_fund_why_limit"
        };

        /// <summary>A sentence for each <see cref="BlockWhy"/>.</summary>
        public static readonly string[] BlockWhyKeys =
        {
            "reallife_stx_why_none", "reallife_stx_why_off", "reallife_stx_why_closed", "reallife_stx_why_held", "reallife_stx_block_why_listed", "reallife_stx_block_why_founders",
            "reallife_stx_block_why_bid", "reallife_stx_block_why_young", "reallife_stx_block_why_small", "reallife_stx_block_why_limit", "reallife_stx_block_why_shares",
            "reallife_stx_why_money", "reallife_stx_block_why_margin"
        };

        /// <summary>A sentence for each <see cref="BankWhy"/>.</summary>
        public static readonly string[] BankWhyKeys =
        {
            "reallife_stx_why_none", "reallife_stx_why_off", "reallife_stx_bank_why_none", "reallife_stx_bank_why_test", "reallife_stx_bank_why_young", "reallife_stx_bank_why_books",
            "reallife_stx_bank_why_profit", "reallife_stx_bank_why_regulator", "reallife_stx_bank_why_company", "reallife_stx_bank_why_way", "reallife_stx_bank_why_listed",
            "reallife_stx_why_money", "reallife_stx_bank_why_float", "reallife_stx_bank_why_full"
        };
    }
}
