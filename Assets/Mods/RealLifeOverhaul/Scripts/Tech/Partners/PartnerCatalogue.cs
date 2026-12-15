namespace RealLifeOverhaul.Tech
{
    /// <summary>Who a partner is, saved as a number: never renumber.</summary>
    public static class PartnerKind
    {
        public const int Company = 0, Startup = 1;
    }

    /// <summary>How a partnership ended, saved as a number: never renumber.</summary>
    public static class PartnerEnd
    {
        public const int None = 0, Term = 1, Called = 2, Gone = 3, Partner = 4, Name = 5, Count = 6;
    }

    /// <summary>What lowered the odds of a partner that said no, for the line it says: the firm's name, what was asked, or nothing at all (a bad roll). Saved nowhere.</summary>
    public static class PartnerNoBy
    {
        public const int Name = 1, Ask = 2, Luck = 3;
    }

    /// <summary>Why a partner cannot be asked to the table now (<see cref="PartnerRules.Candidates"/>), saved nowhere.</summary>
    public static class PartnerWhy
    {
        public const int None = 0, Busy = 1, Refused = 2, Taken = 3, Product = 4, Published = 5, Waiting = 6, Desks = 7;

        /// <summary>Whole text keys, one for each reason: the line a page says.</summary>
        public static readonly string[] Keys =
        {
            "reallife_tech_partner_why_none", "reallife_tech_partner_why_busy", "reallife_tech_partner_why_refused", "reallife_tech_partner_why_taken", "reallife_tech_partner_why_product",
            "reallife_tech_partner_why_published", "reallife_tech_partner_why_waiting", "reallife_tech_partner_why_desks"
        };

        public static string Key(int why) => Keys[why < 0 || why >= Keys.Length ? 0 : why];
    }

    /// <summary>
    /// The figures of partnerships between a tech firm and a bigger company or a startup (the plan's section 4.11). Thousandths unless said; cents at the start's prices; a work point is
    /// <see cref="StudioCatalogue.PointCents"/> cents. Every figure is a multiple of one the sector already holds (a company's team and marketing, a startup's team, a feature's cost). Game-free.
    /// </summary>
    public static class PartnerCatalogue
    {
        public const string Key = "reallife:tech_partners";

        // ---------------------------------------------------------------- the four terms, in the order of their desk steps (each has three choices; the number saved is the choice's place)
        public const int Terms = 3;
        public const int HelpLight = 0, HelpFull = 1, HelpLead = 2;
        public const int BringsPeople = 0, BringsMoney = 1, BringsReach = 2;
        public const int CostsEffort = 0, CostsThey = 1, CostsYou = 2;
        public const int TermHalf = 0, TermYear = 1, TermTwo = 2;

        public static readonly int[] HelpMille = { 500, 1000, 2000 };      // the partner's points as a ratio of the points the firm itself puts on the product
        public static readonly int[] TermMonths = { 6, 12, 24 };            // billing months (CalendarRules.BillingMonthDays each): the one clock
        public const int DefaultHelp = HelpFull, DefaultBrings = BringsPeople, DefaultCosts = CostsEffort, DefaultTerm = TermYear;

        // ---------------------------------------------------------------- who can partner, and how much they can put in
        public const int SlotsCompany = 2;           // deals a listed company takes part in at once, the player's and the city's together
        public const int SlotsStartup = 1;           // a startup takes one deal
        public const int CapTimes = 4000;            // thousandths of a listed company's team: a project team of a large company (Signpost 800 points a day)
        public const int StartupCapTimes = 1000;     // thousandths of a startup's whole team (24 to 96 points a day)
        public const int StartupStageMost = 3;       // the rounds that count towards a startup's team
        public const int SoloFloor = 16;             // points a day the firm's own work counts as at the least: a firm with nobody building still gets a start
        public const int ProductsMost = 64;          // deals read back: more than the products the sector keeps

        // ---------------------------------------------------------------- a game's partner (the plan's section 4.9): one company, its people only
        public const int StudioCompany = 4;          // Pixel Harbour Games, its place in HiringCatalogue.RivalFirms: the one partner a game can have
        public const int StudioTeam = 160;           // its team's points a day, as a listed company's CompanyTeam is (a cap of 640 at CapTimes)
        public const int CrewEngineering = 600, CrewDesign = 250;   // thousandths of the partner's points that join the studio's engineers and designers; the rest join its testers

        // ---------------------------------------------------------------- what the partner brings
        public const int AdvanceDays = 90;           // days of the firm's own build cost on the product that an advance is, at PointCents a point
        public const int AdvanceMonths = 3;          // ...but never more than this many months of what the partner can count on from the product's takings
        public const int AdvanceShare = 300;         // thousandths of a month's takings that a month of that is: the advance is paid against takings, never from nothing
        public const int SalesShare = 250;           // thousandths of a listed company's marketing that counts as its effort when it sells the product too
        public const int SalesBoost = 400;           // thousandths of awareness a partner's sales add (the founding channel's own figure)
        public const int SalesBoostMarket = 550;     // ...and when the partner sells in the product's market: it knows the buyers
        public const int BoostMost = 700;            // the most awareness a launch channel and a partner add together

        // ---------------------------------------------------------------- the share of the takings
        public const int SalesPremium = 80;          // thousandths of the takings more when the partner sells it too
        public const int TheyCarryPremium = 150;     // ...when the partner carries all the product's costs
        public const int YouCarryPremium = -100;     // ...and less when the firm does
        public const int ShareLeast = 100;           // a partner always has a stake, once it has put anything in
        public const int ShareMost = 600;            // the firm always keeps two fifths

        // ---------------------------------------------------------------- signing
        public const int FeePoints = 80;             // work points the lawyers and the talks cost: 2,500 dollars at the start's prices
        public const int FeeLawHalf = 5;             // thousandths off the fee for each point of Law: half at 100
        public const int AcceptBase = 500;           // the partner's yes in a thousand, before anything is weighed
        public const int AcceptRelationships = 2;    // thousandths for each point of Relationships
        public const int AcceptNameDivisor = 4;      // the firm's name above or below 500 counts a quarter
        public const int AcceptLeast = 50, AcceptMost = 950;
        public static readonly int[] AskHelp = { 0, 40, 120 };        // what each help asked takes off the partner's yes
        public static readonly int[] AskBrings = { 0, 60, 140 };      // ...what each thing brought
        public static readonly int[] AskCosts = { 0, -150, 80 };      // ...and what each agreement on costs moves it: a partner who carries all is harder to win
        public static readonly int[] AskTerm = { 0, 30, 60 };         // ...a longer term is easier to say yes to
        public const int RivalAsk = 60;              // off, when the partner sells in the product's market and the product is behind it
        public const int StartupAsk = 100;           // on, for a startup: it wants a bigger name beside it
        public const int LiveAsk = 40;               // on, for a product that has paying customers already
        public const int MoodKeen = 700, MoodOpen = 450;   // the odds from which a partner is keen, from which it is open; hard below

        // ---------------------------------------------------------------- the clocks
        public const int NoticeDays = 30;            // days everything runs on after the player calls a deal off
        public const int RefusedDays = 30;           // days a partner will not talk about the product after a refusal
        public const int ApproachDays = 14;          // days an approach to the desk is kept
        public const int ExpiringDays = 30;          // days before the term's end that the player is told it is running out
        public const int LowName = 300;              // a firm's name under this for LowDays running makes the partner step back
        public const int LowDays = 30;
        public const int StockMove = 15;             // basis points a listed partner's shares move when it signs
        public const int GrowSigned = 450, GrowLaw = 300, GrowRefused = 150;   // thousandths of a point of Relationships and Law that the talks teach at no skill (Tech/Venture's own scale)
        public const int LogMost = 12;               // ended deals kept for the page
        public const int CandidatesMost = 8;         // partners the page offers

        // ---------------------------------------------------------------- the desk's minutes (the choices' own; the session's base is in the wiring)
        public const int BaseMinutes = 30;
        public static readonly int[] HelpMinutes = { 0, 15, 30 };
        public static readonly int[] BringsMinutes = { 0, 15, 30 };
        public static readonly int[] CostsMinutes = { 0, 15, 0 };
        public static readonly int[] TermMinutes = { 0, 0, 15 };

        /// <summary>The partner's id in the seeded roll and in a record: a company's index, a startup's id past every company.</summary>
        public static int KeyOf(int kind, int who) => kind == PartnerKind.Startup ? 1000 + who : who;
    }
}
