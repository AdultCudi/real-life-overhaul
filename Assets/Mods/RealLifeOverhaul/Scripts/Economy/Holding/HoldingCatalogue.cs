using System;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>What the group's draft is. Saved as a number: never renumber. A feature that adds a deal takes a value from <see cref="HoldingCatalogue.ExtraKind"/> up.</summary>
    public enum DraftKind
    {
        None = 0,
        Incorporate = 1,    // the HQ becomes the group's head office (stage A)
        Merge = 2,          // two companies of the group become one (stage C)
        Demerge = 3,        // a merged company is split again (stage C)
        BuyBusiness = 4,    // a rival's business bought (stage B)
        BuyStartup = 5,     // a startup of the city bought out (stage B)
        Reseat = 6          // the group moves its head office to another HQ of the player's
    }

    /// <summary>The board's course for a month. Saved as a number.</summary>
    public enum Course
    {
        Steady = 0,         // nothing pushed, nothing trimmed
        Integrate = 1,      // the group's synergies are pushed for a month, at a cost
        Trim = 2            // the head office is run lean for a month, at the cost of synergy
    }

    /// <summary>What the board did for the staff at the month's meeting. Saved as a number.</summary>
    public enum Care
    {
        Nothing = 0,
        Note = 1,           // a written note to every business
        TownHall = 2        // the owner told them in person
    }

    /// <summary>Where the group stands. Saved as a number.</summary>
    public enum GroupState
    {
        Seated = 0,         // the group runs from its head office
        Unseated = 1,       // its HQ is gone: the pool and the deals wait for a new seat
        Dissolved = 2       // the seat was not found in time: the group is no more
    }

    /// <summary>How a subsidiary came to the group. Saved as a number.</summary>
    public enum HowCame
    {
        Own = 0,            // a business the player already ran
        Bought = 1,         // a rival's business bought through the group (stage B)
        BoughtMerged = 2    // bought and merged straight into a company (stage B)
    }

    /// <summary>Why a draft cannot be signed. None: it can.</summary>
    public enum Refuse
    {
        None = 0,
        NoDraft = 1,
        Lapsed = 2,         // its quote has run out
        PriceMoved = 3,     // the price moved by more than the drift: a new quote is made
        NoCash = 4,
        Strained = 5,       // the group is strained: no new deal
        NotMet = 6,         // the requirements are no longer met
        Gone = 7,           // the thing it was about is no longer there
        NotSeated = 8,      // the group has no seat
        InSession = 9,      // a Going Public session: the group stands down
        Ineligible = 10,    // a merger or demerger the rules no longer allow (a rest, the pool, the size of the company)
        Takeover = 11,      // the game's own takeover would refuse a rival's business now (an office business without its diploma, a rival landlord's building)
        Firm = 12,          // the firm a startup was to be folded into has no live product in the startup's market any more
        NoDesks = 13        // desk sessions are off: no paper can be signed at a desk
    }

    /// <summary>
    /// Every number of the holding company, with its unit and why. Money is whole money at the start's prices (<see cref="PriceRules"/> scales it); shares are per mille or basis
    /// points as named. Game-free. A later stage that needs a number adds it here, never as a literal in a rule.
    /// </summary>
    public static class HoldingCatalogue
    {
        public const string Key = "reallife:economy_holding";
        public const string TestKey = "reallife:economy_holding_before_tests";
        public const int Version = 1;

        /// <summary>The first draft kind a feature outside the group may add (<see cref="DraftKind"/> ends below it).</summary>
        public const int ExtraKind = 20;

        // The requirements (HoldingRules.Unlock): the poster's "number of companies or total revenue".
        public const int UnlockShops = 4;           // businesses with a month of books, counted once each: where one owner starts to need a head office
        public const int UnlockDays = 30;           // days of statements a business needs: a real figure, not a one week wonder
        public const int UnlockTakings = 120000;    // takings of those businesses over the last UnlockDays days, at the start's prices: about four businesses of 1,000 a day each
        public const int UnlockWorkstations = 2;    // computer workstations at the HQ: the owner's desk and one more
        public const int IncorporateFee = 20000;    // once, at the signing: between a premium accountant's year and a small business's value

        // The head office.
        public const int HeadDay = 40;              // a day for each company, at the start's prices: about a premium accountant's month for each company a month
        public const int MergedMemberHeadBp = 4000; // a further member of a merged company is a shared head office: 40% of a company's cost
        public const int SpanFree = 6;              // companies the group holds with no penalty
        public const int SpanStepBp = 1000;         // each company beyond adds this to the head cost of every company, basis points
        public const int SpanMostBp = 10000;        // at most double
        public const int SpanCapture = 30;          // per mille of every synergy lost for each company beyond SpanFree
        public const int SpanCaptureMost = 300;     // at most
        public const int BoardTrimBp = 2000;        // the trim course takes this off the head cost for its month

        // The pool: a ledger of the pooled members' daily results, never a movement of money.
        public const int PoolWindow = 30;           // days the ledger remembers: a bad month does not follow a business for ever
        public const int PoolRestDays = 30;         // a business that has switched in or out waits this long before it can switch again
        public const int StrainDays = 14;           // a fortnight of shared loss is a trend
        public const int StrainOutDays = 7;         // a week of recovery is a recovery
        public const int StrainHeadBp = 5000;       // strain adds this to the head cost
        public const int StrainCapture = 100;       // per mille of every synergy lost while strained
        public const int HeadUnpaidDays = 7;        // days the head office cost could not be paid in a row that also strain the group
        public const int CoverShareBp = 5000;       // the share of a positive pool a tech firm's account may lean on, basis points

        // What the group captures of every synergy.
        public const int CaptureLeast = 400;        // per mille, never under
        public const int CaptureMost = 1100;        // never over
        public const int ClashCapture = 100;        // per mille of capture lost for each point of culture distance of a clash that is running
        public const int ClashCaptureMost = 200;    // at most

        // The board.
        public const int BoardEveryDays = 30;       // a meeting a month, at the owner's desk
        public const int BoardHour = 10;            // the hour of the day it is due
        public const int BoardLapseDays = 45;       // a board not held in this many days counts as Steady with no town hall
        public const int IntegrateCostMille = 2;    // the integrate course costs this per mille of the pooled 30 day takings: 0.2%
        public const int IntegrateCapture = 100;    // per mille of capture the integrate course adds for its month
        public const int TrimCapture = 100;         // per mille of capture the trim course takes for its month
        public const int MoodTownHall = 2;          // the game's mood points each employee of the group's businesses gains from a town hall
        public const int MoodNote = 1;              // ... from a written note
        public const int TownHallFeeBp = 300;       // a town hall at a signing costs this much of the deal's fee more

        // The draft.
        public const int QuoteDays = 14;            // a quote lasts a fortnight
        public const int QuoteDriftBp = 1000;       // a price that has moved by more than this needs a new quote
        public const int UnseatDays = 30;           // time to sign a new seat when the HQ has gone

        // The records.
        public const int SubsMost = 24;             // subsidiaries a group keeps
        public const int EntityMost = 4;            // businesses in one company (stage C)
        public const int LogMost = 30;              // the log's events
        public const int HeldMost = 12;             // startups held outright (stage B)

        // Mergers and demergers. A merger is organisational: the buildings, staff and stock stay where they are; the books, the head office, the purchasing and the cover are one.
        public const int MergeFeeBp = 300;          // the merger fee: 3% of the two companies' combined value (60 days of profit each)
        public const int MergeFeeLeast = 15000;     // never under this, at the start's prices
        public const int IntegrationBp = 200;       // the integration: a further 2% of that value, booked over IntegrationDays at the HQ
        public const int IntegrationDays = 60;
        public const int MergeRestDays = 30;        // a company that has merged waits this long before it merges again
        public const int MergePooledDays = 30;      // both companies must have been in the pool this long
        public const int DemergeAfterDays = 30;     // a merged company may be split once this long after its merger
        public const int DemergeFeeBp = 500;        // the demerger fee: 5% of the company's value, all at once and never refunded
        public const int DemergeFeeLeast = 25000;
        public const int DemergeRestDays = 90;      // the cooldown: its members cannot be merged or bought in for a quarter
        public const int DemergeClashBp = 5000;     // a demerger's clash is half a merger's signing clash, once
        public const int ClashSign = 3;             // mood points lost for each point of culture distance at a merger's signing
        public const int ClashMonday = 2;           // ... and on each of the next four Mondays
        public const int ClashMondays = 4;
        public const int ClashDays = 29;            // the clash runs this long from the signing: four Mondays always fall inside
        public const int TownHallBp = 5000;         // a town hall at the signing, or at a board while the clash runs, takes this much off each point lost
        public const int NoteBp = 2500;             // a written note at a board takes this much off

        // The synergies, each between linked businesses (both in the pool, or members of one company) and each multiplied by the capture.
        public const int HostingOwn = 650;          // thousandths of the list price the player's own cloud charges their firms (Tech's InfraCatalogue.OwnHostingShare; a check holds the two equal)
        public const int SupplyOff = 20;            // the most pooled purchasing can take off a supplier's price: the larger volume tier (SupplierCatalogue.VolumeOff2; a check holds the two equal)
        public const int HostingLeast = 450;        // ...and never under this (Tech's InfraCatalogue.GroupHostingLeast; a check holds the two equal)
        public const int HostingOff = 100;          // thousandths of the list price a linked tech firm's hosting falls by at full capture: 650 becomes 550
        public const int HaloBp = 500;              // a campaign's footfall at one business gives its linked businesses of the district this share of its percent
        public const int CoverGroupMille = 80;      // thousandths off every premium for each further member of a merged company
        public const int CoverGroupMost = 250;      // at most a quarter
        public const int SavingGuessLowBp = 100;    // what the synergies save of the linked businesses' takings, as the Guide puts it to a player weighing a group: about this much at the least...
        public const int SavingGuessHighBp = 200;   // ...and this much at the most. Only the Guide reads these two: no rule does
        public const int SynergyCapBp = 600;        // the synergies of a day never add up to more than this share of the pooled takings: no money printer
        public const int Synergies = 5;             // hosting, purchasing, cross-promotion, cover and licences, the pooled lab (the Synergies tab's rows)
        public const int LabPoolMille = 100;        // thousandths of the other linked labs' research income a firm's lab is given at full capture (the pooled lab)
        public const int LabPoolMost = 500;         // ...and never more than this many thousandths of the firm's own (Tech's ResearchCatalogue.PoolMost; a check holds the two equal)
        public const int LabPointCents = 3125;      // what a research point is worth to the cap: a work point's wage at the start's prices (Tech's StudioCatalogue.PointCents; a check holds both)

        // Acquisitions: a rival's business through the game's own takeover, a startup of the city bought out whole.
        public const int DealFeeBp = 150;           // the advisers' fee on a purchase: 1.5% of its price, a deductible cost at the HQ
        public const int GrowthDivisor = 8;         // a business's week on week growth in basis points over this is what its price rises by, per mille: 2,000 basis points is 250
        public const int GrowthLeast = 900;         // per mille of the game's own takeover price, never under: a business that is falling is cheaper
        public const int GrowthMost = 1300;         // ...and never over
        public const int RefundOverBp = 11000;      // a business's price is never under this share of what ending its lease at once pays back (ServicesGame.LeaseBack): no buying it to hand it back
        public const int GrowthDays = 7;            // days of takings read on each side of the growth, as the game's own Rivals app sums a week
        public const int TargetsMost = 12;          // rival businesses and startups each listed on the Deals tab, the nearest and the cheapest
        public const int HeldMarginMille = 250;     // per mille of a held startup's monthly revenue paid to the player every HeldDividendDays: the slice's own margin (SaleTermCatalogue)
        public const int HeldDividendDays = 30;     // a month between a held startup's dividends
        public const long HeldGone = -1;            // what the venture part answers for a startup that is gone (sold, failed, listed) or no longer held outright
        public const long HeldPaused = -2;          // ...and for a startup it cannot read now (the venture part is switched off, or not up yet): nothing is known, so nothing is let go of
        public const int BoughtKeepMille = 600;     // per mille of a bought startup's customers who come over to a firm's product (Tech's VentureCatalogue.BoughtKeep; a check holds them equal)

        // The boards' talks (stage D): a merger of two companies one or both of which have outside owners on a cap table. The group's own merger rules stay as they were for businesses with none.
        public const int TalksSittingsMost = 3;     // sittings of the boards for one proposal: the third no ends it
        public const int TalksGapDays = 7;          // days between two sittings, so a sweetener is a day's wait and not a click
        public const int TalksLastDays = 45;        // a proposal stands this long, then the boards lose interest
        public const int TalksNoticeDays = 14;      // the notice shareholders of a listed firm are given before they vote
        public const int TalksRestFailedDays = 60;  // both companies rest this long after the boards said no for good
        public const int TalksRestWalkedDays = 30;  // ...and this long after the player walked away
        public const int OpinionFeeBp = 50;         // a fairness opinion costs this much of the two firms' combined worth: 0.5%
        public const int OpinionFeeLeast = 5000;    // never under this, at the start's prices
        public const int OpinionDays = 30;          // an opinion is good for this long
        public const int FairBandBp = 500;          // the band of a premium the opinion calls fair, either way (Tech's CapMerge.FairBandBp; a check holds them equal)
        public const int OpinionBonus = 60;         // thousandths of chance every outside owner gives a deal inside the band that an opinion backs
        public const int UnadvisedPublic = -40;     // ...and the public's distrust of a deal with no opinion behind it
        public const int PremiumStepBp = 500;       // a sweetener on the exchange: the joining firm's owners get this much more
        public const int PremiumMostBp = 2000;
        public const int PremiumLeastBp = -1000;
        public const int CashStepBp = 1000;         // a sweetener in cash: this much more of the joining firm's outside owners' new shares is bought for cash
        public const int CashMostBp = 4000;
        public const int ConsentMille = 200;        // an investor with this share of either firm needs to agree even without a seat
        public const int LeanFactor = 4;            // thousandths of chance for each point of lean
        public const int ChanceLeast = 50;
        public const int ChanceMost = 950;
        public const int EmphasisMost = 60;         // the most a case made at the sitting adds to a chance
        public const int TrimIntegrationBp = 7000;  // cutting the posts the two firms share costs this much of the integration
        public const int TrimMood = 3;              // ...and each employee of both companies loses this many mood points more
        public const int SeatScore = 40;            // a seat gained on the joint board counts this much for an owner's say (of 100); a seat lost, as much against
        public const int TrimProfitBp = 300;        // ...and the owners expect this much more profit of the joint firm
        public const int StaffNoMood = 2;           // staff who were against it lose this many mood points more
        public const int FoldKeepMille = 600;       // per mille of a folded line's customers that move to the stronger one (Tech's VentureCatalogue.BoughtKeep; a check holds them equal)

        public static int Clamp(int v, int least, int most) => v < least ? least : v > most ? most : v;

        public static long Clamp(long v, long least, long most) => v < least ? least : v > most ? most : v;
    }
}
