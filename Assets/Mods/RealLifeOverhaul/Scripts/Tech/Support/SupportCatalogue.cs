namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Every figure of the support companies (Tech/Support): service levels, staffing, fees, the support charge, outside clients. Game-free; cents at the start's prices; each constant carries its
    /// unit and its reason. The Guide page reads them from here.
    /// </summary>
    public static class SupportCatalogue
    {
        // Service levels, per product
        public const int Basic = 0, Standard = 1, Premium = 2, Levels = 3;

        /// <summary>Time one ticket takes at each level, thousandths of a basic answer: a standard answer follows the ticket up, a premium one has a named person on it.</summary>
        public static readonly int[] EffortMille = { 1000, 1500, 2500 };

        /// <summary>How pleased customers are at each level when every ticket is answered, thousandths; basic is the neutral level (it leaves churn as it was before support companies).</summary>
        public static readonly int[] SatisfactionAim = { 550, 700, 850 };

        /// <summary>The support charge, thousandths of what a customer pays a month: basic is included in the price.</summary>
        public static readonly int[] ChargeMille = { 0, 80, 180 };

        /// <summary>What a support company bills the product's maker for each ticket it answers, cents at each level.</summary>
        public static readonly int[] TicketFee = { 600, 900, 1500 };

        /// <summary>
        /// What it bills a month for each customer on the product, cents, by level and then by segment (people, businesses, companies): the account work. Set so that the accounts one
        /// manager looks after (<see cref="AccountsPerManager"/>) pay about a manager's month, and so that with the dearer tickets it stays under what the customers are charged for the
        /// level (<see cref="ChargeMille"/> of the segment's price): the maker keeps a margin on a level it sells, and the support company covers the people the level asks for.
        /// </summary>
        public static readonly int[][] AccountFee = { new[] { 0, 0, 0 }, new[] { 1, 350, 14000 }, new[] { 3, 700, 28000 } };

        /// <summary>
        /// Customers one account manager looks after at a standard level, by segment; a premium level asks twice the managers. People need none. A company's account is worth about forty
        /// businesses' (FirmsCatalogue.Price), so one manager holds as much money in either: a thousand businesses, or twenty-five companies.
        /// </summary>
        public static readonly int[] AccountsPerManager = { 0, 1000, 25 };

        // Staffing
        public const int AgentsPerLead = 8;       // agents one team lead coaches
        public const int LeadLift = 150;          // thousandths of an agent's tickets that a coached agent answers more
        public const int FixerCutEach = 25;       // thousandths of the tickets a support engineer takes out for good, by fixing what raised them
        public const int FixerCutMost = 300;      // ...and the most all of them take out
        public const int QueueBoost = 100;        // thousandths more tickets answered in a week the owner puts the team on the queue (the desk session)...
        public const int QueueBurnout = 12;       // ...and thousandths of burnout each day worked of that week adds to its people, as a pushed team week does (MeetingRules.PushBurnout)
        public const int RootsBoost = 1500;       // thousandths of the engineers' cut in a week the owner puts them on root causes...
        public const int RootsCost = 50;          // ...and thousandths of the agents' day that week takes: they reproduce the faults for the engineers
        public const int BoostDays = 7;           // days a desk session's choice stands, and the days between two queue reviews
        public const int Modes = 3;               // what the team is put on for those days: 0 steady, 1 on the queue, 2 on root causes
        public const int ModeSteady = 0, ModeQueue = 1, ModeRoots = 2;
        public const int QueueCover = 900;        // a manager who holds the review puts the team on the queue while its cover is under this, thousandths

        /// <summary>The desk sessions' ids, saved in each session's record: never renamed.</summary>
        public const string QueueSession = "tech_support_queue", TalksSession = "tech_support_talks";

        // Satisfaction
        public const int SatStep = 40;            // thousandths a day it moves towards where the service puts it
        public const int SatCoverFloor = 300;     // thousandths of its aim that a product with nobody answering is held to
        // thousandths of its aim that a business or enterprise product without any account manager is held to: a premium level then pleases less than basic service
        public const int AccountFloor = 600;
        public const int ChurnNeutral = 1275;     // churn, thousandths, is this less half the satisfaction: basic service at its aim (550) is churn as it was
        public const int ChargeChurn = 250;       // thousandths of the support charge that comes back as customers leaving
        public const int OnlyChurn = 1150;        // churn thousandths of a product put on support only: no new features, so it ages (its rivals' features add to this as they ever did)
        public const int SatStart = 550;          // where a product's satisfaction begins

        // Pool
        public const int Policies = 3;            // who is answered first: 0 by customer type (companies, businesses, people), 1 all alike, 2 people first
        public const int PolicyType = 0, PolicyEven = 1, PolicyPeople = 2;

        // Outside clients
        public const int OfferChance = 70;        // per mille a day that a support company with a team is asked for a contract, at a name of 500
        public const int OfferNameLift = 80;      // ...more at a name of 1000 (scaled by the name above 500)
        public const int OfferChanceLeast = 10;   // ...and never under this, whatever the name
        public const int OfferDays = 7;           // an offer waits this long
        public const int RivalAsks = 333;         // per mille of the days a firm is asked on which the asker is a rival's product, if one of them is shopping and free (a city's company otherwise)
        public const int OffersMost = 3;          // offers open at a firm at once
        public const int ContractsMost = 12;      // contracts at work at one firm
        public const int RecordsMost = 48;        // contract records kept at a firm, the ended ones too
        public const int RivalShare = 400;        // per mille of the rivals' products that buy support from outside at all (fixed by their number, never saved)
        public const int RivalLeast = 300;        // customers a rival's product needs before it buys support from outside
        public const int RivalWindow = 14;        // days of every cycle (WindowCycle) a client shops for a provider, staggered by its number
        public const int OutsidePremium = 1250;   // thousandths: an outside client pays this much over what a firm of the player's is billed for the same tickets
        public const int TermsKinds = 3;          // terms to choose at the table
        public static readonly int[] TermMonths = { 6, 12, 24 };
        public static readonly int[] TermFee = { 1100, 1000, 920 };   // thousandths of the fee, by term: a longer term is cheaper a month
        public static readonly int[] SizeTickets = { 18, 55, 160 };   // tickets a day of a small, a mid-sized and a large company
        public static readonly int[] LevelRetainer = { 500, 1000, 2000 };   // thousandths of the retainer, by level
        public static readonly int[] SizeRetainer = { 40000, 120000, 400000 };   // a month's retainer for the account, cents, before the level
        public const int RivalTicketsPerThousand = 4;   // a rival product's tickets a day for each thousand customers, all segments alike (its volume is capped by the bounds below)
        public const int RivalTicketsLeast = 12, RivalTicketsMost = 300;
        public static readonly int[] ServiceFloor = { 600, 750, 900 };   // the cover a client of each level expects, thousandths
        public const int MissLimit = 6;           // the count of days under it that makes the client leave...
        public const int MissEase = 1;            // ...and what a day at it takes off that count
        public const int NameLost = 40;           // a firm's name lost when a client leaves for bad service
        public const int NameEnded = 20;          // ...and when the owner ends a contract early
        public const int NameGood = 6;            // gained when a contract runs its term with good service
        public const int Cover = 1000;
        public const int OwnRepeat = 90;          // days a client that left or ended does not ask the same firm again
        public const int WindowCycle = 120;       // days of a client's shopping cycle

        // The other providers: the city's companies that run customer support as a service. A client that is not with a firm of the player's is with one of them.
        /// <summary>
        /// Their places in HiringCatalogue.RivalFirms: the four companies that take on managed work and make no product of their own (CompetitorRules.CompanySupports says the same).
        /// </summary>
        public static readonly int[] RivalProviders = { 1, 7, 10, 11 };

        /// <summary>The share of a client's tickets each of them answers, thousandths, in the same order: the service a client gets while it is with them.</summary>
        public static readonly int[] RivalCover = { 990, 950, 970, 930 };

        public const int RivalChurnLeast = 900;   // the least and the most that bought support makes of a rival product's churn, thousandths of what it was
        public const int RivalChurnMost = 1150;

        // Telling
        public const int ProductShort = 600;      // a handed product's cover under this is told once...
        public const int ProductFine = 900;       // ...and again only after it was back at this

        public const int SegmentConsumers = 0, SegmentBusinesses = 1, SegmentCompanies = 2;
    }
}
