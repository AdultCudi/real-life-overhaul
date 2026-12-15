using RealLifeOverhaul.Markets;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Who a product deal is with. Saved on the deal: never renumber, add at the end.</summary>
    public enum DeployClass
    {
        Listed = 0, Department = 1, Own = 2, Count = 3
    }

    /// <summary>What a product does for the client: Lift makes the client sell or serve more, Shield keeps it safe. Saved: never renumber.</summary>
    public enum DeployLane
    {
        Lift = 0, Shield = 1, Count = 2
    }

    /// <summary>How the client pays: a flat licence, a fee for each use, a share of the gain. Saved: never renumber.</summary>
    public enum DeployForm
    {
        Flat = 0, Royalty = 1, Share = 2, Count = 3
    }

    /// <summary>Where a deal stands. Saved: never renumber.</summary>
    public enum DeployStage
    {
        Offered = 0, Pilot = 1, Active = 2, Ended = 3, Declined = 4, Lost = 5, Cancelled = 6, Lapsed = 7, Count = 8
    }

    /// <summary>The size of a listed client (the market's own size, turned about so a bigger number is a bigger company). Saved on the deal.</summary>
    public enum DeploySize
    {
        Small = 0, Mid = 1, Large = 2, Count = 3
    }

    /// <summary>The four marks a client rates a product by.</summary>
    public enum DeployMark
    {
        Accuracy = 0, Reliability = 1, Security = 2, Price = 3, Count = 4
    }

    /// <summary>The four marks of a product, thousandths: derived each time from the product and its firm, never stored except as the figures a deal was signed at.</summary>
    public struct DeployMarks
    {
        public int Accuracy, Reliability, Security, Price;

        public int Of(int mark)
        {
            switch (mark)
            {
                case (int)DeployMark.Accuracy: return Accuracy;
                case (int)DeployMark.Reliability: return Reliability;
                case (int)DeployMark.Security: return Security;
                default: return Price;
            }
        }
    }

    /// <summary>
    /// One client's brief for a product: what it needs of the four marks, what the product gives it at most, how big the deal is and the client's own words (the text keys). A trade
    /// brief is met by a listed company of its trade from the city's pool; a department brief names its department. Its number is saved on the deal: never reused.
    /// </summary>
    public sealed class DeployBrief
    {
        public readonly int Id;
        public readonly DeployLane Lane;
        public readonly DeployClass Class;
        public readonly ClientTrade Trade;      // a trade brief's trade; None for a department's
        public readonly int Kinds;              // the product kinds it takes, one bit per ProductKind
        public readonly int[] Need;             // thousandths of Accuracy, Reliability, Security and Price it asks for
        public readonly int UpMax;              // thousandths of the covered base the product lifts the client by at a result of 1000 (a notional index for a Shield brief)
        public readonly int Scale;              // thousandths: the size of the deal against its class's base
        public readonly int SizeLeast;          // the smallest listed company it is written for (a DeploySize); 0 any
        public readonly string Key;             // the brief in the client's own voice
        public readonly string TagKey;          // what the deal is for, in a few words
        public readonly string Name;            // a department's proper name; empty for a trade brief

        public DeployBrief(int id, DeployLane lane, DeployClass cls, ClientTrade trade, int accuracy, int reliability, int security, int upMax, int scale, int sizeLeast, string key,
            string tagKey, string name = "")
        {
            Id = id;
            Lane = lane;
            Class = cls;
            Trade = trade;
            Kinds = DeployCatalogue.AllKinds;
            Need = new[] { accuracy, reliability, security, DeployCatalogue.PriceNeed };
            UpMax = upMax;
            Scale = scale;
            SizeLeast = sizeLeast;
            Key = key;
            TagKey = tagKey;
            Name = name;
        }

        public int Weight(int mark) => DeployCatalogue.Weights[(int)Lane][mark];
    }

    /// <summary>
    /// The figures of products at work for clients (a deployment): who is offered what, how it is paid, what holds a deal up and what ends it. Game-free; money in cents at the start's prices
    /// (the page and the books read it at today's level). Each constant says its unit and its reason; the checks hold them.
    /// </summary>
    public static class DeployCatalogue
    {
        // Which products and how many deals.
        public const int AllKinds = (1 << (int)ProductKind.Saas) | (1 << (int)ProductKind.Licence) | (1 << (int)ProductKind.Model);   // the kinds a client can run
        public const int MinFeatures = 4;           // features a product has before a client looks at it
        public const int Most = 64;                 // deals kept in a save at one firm, closed ones included (each firm has its own, so a newer firm is not locked out by the first ones)
        public const int OpenOffersMost = 3;        // offers waiting at one firm
        public const int PerProductLeast = 3, PerProductMost = 8, FeaturesPerExtra = 6;   // deals a product may hold: 3 and one more for each 6 features, at most 8
        public const int PerFirmMost = 16;          // deals at work at one firm
        public const int KeepDays = 30;             // a closed deal stays in the list this long; a client whose deal ended is left alone as long

        // Offers.
        public const int OfferDays = 7;             // an offer waits this long (days)
        public const int OfferChance = 35;          // per mille a day for one eligible product at a reputation of 500 and no sellers
        public const int OfferFitLeast = 700;       // thousandths of a need every mark must reach before a client makes an offer
        public const int DepartmentBase = 100, DepartmentMost = 225;   // per mille of offers that come from a department: 100 and an eighth of the firm's name, at most 225
        public const int OwnShare = 150;            // per mille of offers that come from a business of the player's, when the player has one the brief fits

        // Money: cents a year for a deal at a result of 1000 at the usual price, by the client's size, and for a department and an own business.
        public static readonly long[] ListedBase = { 4000000, 11000000, 32000000 };   // a Mid client's year is 3.7 enterprise subscriptions, so a deal adds to a product and never replaces it
        public const long DepartmentValue = 15000000;
        public const long OwnValue = 2000000;
        public const int ValueFloor = 800, ValueSlope = 5;   // the value runs from 800 thousandths of the base up by the result over 5 (so 1000 gives 1000)
        public const int PerfMost = 1300;           // the most a deal's result reaches (thousandths)
        public const int Fit = 1400;                // the most a mark's fit reaches (thousandths of its need)
        public const int AccuracyMost = 1500;       // the most the Accuracy mark reaches
        public const int EdgeReliabilityMost = 62;  // the most a lab's outage cut adds to the Reliability mark (a quarter of the cut, thousandths)
        public const int EdgeSecurityMost = 325;    // the most a lab's breach cut closes of the gap between the firm's security and 1000 (thousandths of the gap)
        public const int PriceNeed = 700;           // every brief asks as much of the price mark: a dear product is the one that loses

        // The ways to be paid (thousandths of a deal's value a year at a result of 800, the result a good product gives).
        public const int FlatShare = 800;           // a flat licence: billed in advance, whatever the result
        public const int RoyaltyShare = 1000;       // a fee for each use: billed in arrears, with the client's volume (the city's cycle) and half the lift
        public const int GainShare = 1250;          // a share of the gain: billed in arrears, in proportion to the lift against a good product's
        public const int GainMost = 2000;           // a share pays at most twice what it does at a good product's lift
        public const int GainTypical = 800;         // thousandths of a brief's lift a good product (a result of 800) gives
        public const int ExclusiveMore = 300;       // an exclusive deal pays this much more
        public const int PilotShare = 500;          // the pilot month pays half
        public const int PilotKeep = 600;           // a pilot is kept when its result averaged this
        public const int RenewalMore = 50;          // a renewal is worth this much more (thousandths)
        public const int RenewalLeast = 600;        // a deal renews when its result averaged this

        // Pay days: the client's lag after a bill, by class. Both are shorter than a month, so two bills never overlap.
        public static readonly int[] Lag = { 14, 25, 0 };   // listed (the company terms), department (the departments' 21 to 35), own (from its own books)

        // Term and what ends a deal.
        public const int TermMonths = 12;
        public const int TermDays = TermMonths * FirmsCatalogue.MonthDays;
        public const int FloorPerf = 350;           // a result under this for FloorDays in a row and the client cancels
        public const int FloorDays = 30;
        public const int DriftFree = 90;            // days a product may go without a new feature before clients notice
        public const int DriftPerDay = 1, DriftPerDayModel = 2;   // thousandths of the result lost for each day after that: a model dates faster
        public const int DriftMost = 250;
        public const int ShortPenalty = 15;         // thousandths of the result lost for each day the engineers did not give the deal its points
        public const int ShortMost = 20;
        public const int LeaveReputation = -30, CancelReputation = -60;   // the firm's name when the player ends a deal or the client does (thousandths)

        // What a deal takes of the firm's engineers a day (work points), by the client's size and class.
        public static readonly int[] SupportListed = { 1, 2, 4 };
        public const int SupportDepartment = 3, SupportOwn = 1;

        // The desk meeting. Pushing for more: a seeded roll.
        public const int PushMore = 150;            // per mille of pushes that bring more
        public const int PushMoreBy = 150;          // thousandths more
        public const int PushWalk = 250;            // of the pushes that do not, per mille that walk away
        public const int PushDays = 7;              // the client waits no longer than this after a push

        // What a deal does to the client (stage 2). A Lift deal lifts the client's takings by the deal's lift; a Shield deal keeps its attacks off (stage 3 draws them).
        public const int OwnFootfallMost = 6;       // per cent more customers a product brings an own business at most (the Ambient chain's own part is bounded again by business pressure)
        public static readonly int[] Coverage = { 200, 100, 30 };   // ten-thousandths of a listed company's turnover the product reaches, Small, Mid and Large: a division, not the whole firm
        public const long TurnoverUnit = 100000000; // cents in the million a listed company's turnover is counted in (CompanyDef.RevenueM)
        public const long DepartmentCovered = 1200000000;   // cents a year of a department's work the product reaches
        public const int YearDays = CalendarRules.MoneyYearDays;   // the money year the covered base is spread over

        // What the market and the public make of it (stage 2). Basis points on the listed client's share price; far inside what the market's tape bounds (MarketInputs.CompanyMicrosMost).
        public const int MoodSigned = 15;           // a deal signed with a listed company
        public const int MoodGood = 8, MoodBad = -8;   // a month's result of GoodPerf or more, and under BadPerf
        public const int MoodCancelled = -25;       // the client cancelled
        public const int MoodHack = -35;            // an incident the product did not contain (stage 3 draws it)
        public const int GoodPerf = 700, BadPerf = 400;
        public const int StoryPerf = 900;           // a month at this result or better is a story for the paper
        public const int FameGood = 1, FameHack = -2;   // standing with the public (integrity) at a department: a good month, an incident
        public const int FamePart = 3;              // the part of the public's standing a department's trust moves (the same as a breach)
        public const int MoodMost = 400;            // basis points a deal ever moves its client's price in all, either way, so a long deal never runs the price away

        // The rival side (stage 2): pure of these and the shared rivals. A rival's incumbency at a client is a hash, so every machine says the same.
        public const int WorldSeed = 48048;
        public const int IncumbentChance = 400;     // per mille of (client, lane) pairs a rival already serves
        public const int IncumbentAccuracy = 600;   // a rival product serves a brief when its accuracy mark is this per mille of what the brief asks, and in a market for businesses
        public const int IncumbentWeak = 600;       // a rival's result under this opens its client to the player's offer
        public const int WindowDays = 14;           // the days of each term a client looks at other products, staggered by hash
        public const int RivalSecurity = 300, RivalSecurityStartup = 450;   // the security mark of a company's product (plus half its reputation) and of a startup's
        public const int RivalRoom = 12, RivalRoomBase = 10;   // the bugs a rival product can hold: its features times 12, and 10 (the player's allowance)
        public const int RivalStoryChance = 6;      // per mille a day for each rival product that it makes news at a client
        public const int RivalStorySign = 600, RivalStoryGood = 250;   // per mille of those that are a signing and a good month; the rest an incident
        public const int RivalStoryMost = 32;       // rival products that are asked each day

        // Failure (stage 3): hacks at a client, how a product holds, what an incident costs and the claims that follow. Attempts are drawn each day for each deal at work, seeded.
        public const int AttemptScale = 100000;     // an attempt's chance is drawn out of this: a trade's per mille times the lane's exposure over ten, so a fraction of a per mille still counts
        public static readonly int[] Exposure = { 250, 1000 };   // thousandths of its trade's attempts a client meets: a growth product opens a door now and then, a security product draws the attacks
        public static readonly int[] CutShare = { 500, 1000 };   // thousandths of the security mark that turns an attempt away: a growth product is only half a lock
        public const int CutMost = 950;             // an attempt is never turned away more than this per mille of the time
        public const int LossDays = 10;             // days of the covered base an incident that got through costs, at a severity of 1000
        public const int SeverityLeast = 500, SeverityMost = 2000;   // thousandths: how bad an uncontained incident is, seeded
        public const int ContainedLoss = 50;        // thousandths of LossDays a contained incident costs: a small thing
        public const int HackReputation = -30;      // the firm's name falls for an incident that got through (thousandths)
        public const int CallDays = 2;              // days a client waits for the firm to call after an incident that got through
        public static readonly int[] CallRelief = { 500, 750, 1000 };   // thousandths of the claim chance left after the firm sent engineers on site, rang the client's team, or waited for its report
        public const int ClaimBase = 300, ClaimExclusive = 200, ClaimShare = 100;   // per mille chance a client sues after an incident that got through, and more for an exclusive deal and a share
        public const int CancelClaim = 350, CancelClaimExclusive = 600;   // per mille chance a client that cancels with losses counted sues
        public const int ClaimMostParts = 2;        // a claim is at most a half of the deal's year (all of it for an exclusive deal)
        public const int ClaimLeastParts = 12;      // and at least a twelfth: a month of the deal
        public const int MonthsMost = 14;           // months of a deal's history kept on it: a term and a pilot

        /// <summary>The attempts a client's trade draws each day, per mille: a bank is attacked most, a builder least. A department 9, an own business 5.</summary>
        public static int Attempt(DeployClass cls, ClientTrade trade)
        {
            if (cls == DeployClass.Department)
            {
                return 9;
            }
            if (cls == DeployClass.Own)
            {
                return 5;
            }
            switch (trade)
            {
                case ClientTrade.Bank: return 12;
                case ClientTrade.Health: return 10;
                case ClientTrade.Insurer:
                case ClientTrade.Law:
                case ClientTrade.Utility: return 9;
                case ClientTrade.Retail:
                case ClientTrade.Logistics:
                case ClientTrade.Hotel:
                case ClientTrade.Industry: return 6;
                case ClientTrade.Grocer:
                case ClientTrade.Property: return 5;
                default: return 4;   // restaurants and builders
            }
        }

        public static readonly int[][] Weights =
        {
            new[] { 400, 300, 150, 150 },   // Lift: it sells more when it is right and does not break
            new[] { 150, 250, 500, 100 }    // Shield: it is only as good as its security
        };

        /// <summary>What a mark's reputation moves by at a month's bill, by the month's result: 900 or more, 700 or more, 400 or more, under 400.</summary>
        public static int MonthReputation(int perf) => perf >= 900 ? 10 : perf >= 700 ? 6 : perf >= 400 ? 0 : -10;

        /// <summary>The lanes a firm's products serve: a security firm's the Shield, an AI lab's and a software studio's the Lift, a consultancy's both. A bit per lane.</summary>
        public static int Lanes(FirmKind kind)
        {
            switch (kind)
            {
                case FirmKind.Security: return 1 << (int)DeployLane.Shield;
                case FirmKind.Consultancy: return (1 << (int)DeployLane.Lift) | (1 << (int)DeployLane.Shield);
                case FirmKind.Software:
                case FirmKind.AiLab: return 1 << (int)DeployLane.Lift;
                default: return 0;
            }
        }

        /// <summary>The size of a listed company as a deal counts it.</summary>
        public static DeploySize SizeOf(MarketSize size) => size == MarketSize.Large ? DeploySize.Large : size == MarketSize.Mid ? DeploySize.Mid : DeploySize.Small;

        /// <summary>The key of a trade's name in the plural ("Banks"), for the page's lines about who would take a product.</summary>
        public static string TradeKey(ClientTrade trade)
        {
            switch (trade)
            {
                case ClientTrade.Retail: return "reallife_dep_trade_retail";
                case ClientTrade.Grocer: return "reallife_dep_trade_grocer";
                case ClientTrade.Logistics: return "reallife_dep_trade_logistics";
                case ClientTrade.Bank: return "reallife_dep_trade_bank";
                case ClientTrade.Insurer: return "reallife_dep_trade_insurer";
                case ClientTrade.Restaurant: return "reallife_dep_trade_restaurant";
                case ClientTrade.Hotel: return "reallife_dep_trade_hotel";
                case ClientTrade.Law: return "reallife_dep_trade_law";
                case ClientTrade.Health: return "reallife_dep_trade_health";
                case ClientTrade.Property: return "reallife_dep_trade_property";
                case ClientTrade.Industry: return "reallife_dep_trade_industry";
                case ClientTrade.Utility: return "reallife_dep_trade_utility";
                case ClientTrade.Builder: return "reallife_dep_trade_builder";
                default: return "reallife_dep_trade_department";
            }
        }

        /// <summary>
        /// Every brief: 26 for the city's companies (each trade asks for a growth product and a security product) and 14 for its departments.
        /// Numbers are saved: add at the end, never reuse one.
        /// </summary>
        public static readonly DeployBrief[] Briefs =
        {
            new DeployBrief(1001, DeployLane.Lift, DeployClass.Listed, ClientTrade.Retail, 700, 550, 200, 70, 1000, 0, "reallife_dep_brief_1001", "reallife_dep_tag_1001"),
            new DeployBrief(1002, DeployLane.Shield, DeployClass.Listed, ClientTrade.Retail, 500, 600, 550, 40, 900, 0, "reallife_dep_brief_1002", "reallife_dep_tag_1002"),
            new DeployBrief(1003, DeployLane.Lift, DeployClass.Listed, ClientTrade.Grocer, 650, 600, 200, 60, 900, 0, "reallife_dep_brief_1003", "reallife_dep_tag_1003"),
            new DeployBrief(1004, DeployLane.Shield, DeployClass.Listed, ClientTrade.Grocer, 450, 600, 500, 40, 850, 0, "reallife_dep_brief_1004", "reallife_dep_tag_1004"),
            new DeployBrief(1005, DeployLane.Lift, DeployClass.Listed, ClientTrade.Logistics, 700, 650, 250, 60, 1000, 0, "reallife_dep_brief_1005", "reallife_dep_tag_1005"),
            new DeployBrief(1006, DeployLane.Shield, DeployClass.Listed, ClientTrade.Logistics, 500, 650, 600, 40, 950, 0, "reallife_dep_brief_1006", "reallife_dep_tag_1006"),
            new DeployBrief(1007, DeployLane.Lift, DeployClass.Listed, ClientTrade.Bank, 850, 750, 500, 50, 1200, 1, "reallife_dep_brief_1007", "reallife_dep_tag_1007"),
            new DeployBrief(1008, DeployLane.Shield, DeployClass.Listed, ClientTrade.Bank, 650, 750, 800, 40, 1250, 1, "reallife_dep_brief_1008", "reallife_dep_tag_1008"),
            new DeployBrief(1009, DeployLane.Lift, DeployClass.Listed, ClientTrade.Insurer, 800, 700, 450, 50, 1150, 1, "reallife_dep_brief_1009", "reallife_dep_tag_1009"),
            new DeployBrief(1010, DeployLane.Shield, DeployClass.Listed, ClientTrade.Insurer, 600, 700, 750, 40, 1150, 1, "reallife_dep_brief_1010", "reallife_dep_tag_1010"),
            new DeployBrief(1011, DeployLane.Lift, DeployClass.Listed, ClientTrade.Restaurant, 600, 500, 150, 80, 800, 0, "reallife_dep_brief_1011", "reallife_dep_tag_1011"),
            new DeployBrief(1012, DeployLane.Shield, DeployClass.Listed, ClientTrade.Restaurant, 450, 550, 500, 40, 800, 0, "reallife_dep_brief_1012", "reallife_dep_tag_1012"),
            new DeployBrief(1013, DeployLane.Lift, DeployClass.Listed, ClientTrade.Hotel, 650, 550, 200, 70, 900, 0, "reallife_dep_brief_1013", "reallife_dep_tag_1013"),
            new DeployBrief(1014, DeployLane.Shield, DeployClass.Listed, ClientTrade.Hotel, 500, 600, 550, 40, 900, 0, "reallife_dep_brief_1014", "reallife_dep_tag_1014"),
            new DeployBrief(1015, DeployLane.Lift, DeployClass.Listed, ClientTrade.Law, 750, 650, 450, 40, 1100, 0, "reallife_dep_brief_1015", "reallife_dep_tag_1015"),
            new DeployBrief(1016, DeployLane.Shield, DeployClass.Listed, ClientTrade.Law, 600, 700, 750, 40, 1100, 0, "reallife_dep_brief_1016", "reallife_dep_tag_1016"),
            new DeployBrief(1017, DeployLane.Lift, DeployClass.Listed, ClientTrade.Health, 800, 750, 450, 40, 1150, 1, "reallife_dep_brief_1017", "reallife_dep_tag_1017"),
            new DeployBrief(1018, DeployLane.Shield, DeployClass.Listed, ClientTrade.Health, 650, 750, 800, 40, 1200, 1, "reallife_dep_brief_1018", "reallife_dep_tag_1018"),
            new DeployBrief(1019, DeployLane.Lift, DeployClass.Listed, ClientTrade.Property, 650, 550, 250, 60, 950, 0, "reallife_dep_brief_1019", "reallife_dep_tag_1019"),
            new DeployBrief(1020, DeployLane.Shield, DeployClass.Listed, ClientTrade.Property, 500, 600, 550, 40, 900, 0, "reallife_dep_brief_1020", "reallife_dep_tag_1020"),
            new DeployBrief(1021, DeployLane.Lift, DeployClass.Listed, ClientTrade.Industry, 700, 700, 300, 50, 1000, 0, "reallife_dep_brief_1021", "reallife_dep_tag_1021"),
            new DeployBrief(1022, DeployLane.Shield, DeployClass.Listed, ClientTrade.Industry, 550, 700, 650, 40, 1000, 0, "reallife_dep_brief_1022", "reallife_dep_tag_1022"),
            new DeployBrief(1023, DeployLane.Lift, DeployClass.Listed, ClientTrade.Utility, 750, 750, 350, 40, 1100, 1, "reallife_dep_brief_1023", "reallife_dep_tag_1023"),
            new DeployBrief(1024, DeployLane.Shield, DeployClass.Listed, ClientTrade.Utility, 600, 750, 750, 40, 1150, 1, "reallife_dep_brief_1024", "reallife_dep_tag_1024"),
            new DeployBrief(1025, DeployLane.Lift, DeployClass.Listed, ClientTrade.Builder, 650, 600, 250, 60, 900, 0, "reallife_dep_brief_1025", "reallife_dep_tag_1025"),
            new DeployBrief(1026, DeployLane.Shield, DeployClass.Listed, ClientTrade.Builder, 450, 600, 500, 40, 850, 0, "reallife_dep_brief_1026", "reallife_dep_tag_1026"),
            new DeployBrief(1101, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 800, 700, 400, 60, 1100, 0, "reallife_dep_brief_1101", "reallife_dep_tag_1101", "City Treasury"),
            new DeployBrief(1102, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 700, 650, 300, 60, 1000, 0, "reallife_dep_brief_1102", "reallife_dep_tag_1102", "Department of Buildings"),
            new DeployBrief(1103, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 700, 700, 300, 60, 1050, 0,
                "reallife_dep_brief_1103", "reallife_dep_tag_1103", "Metropolitan Transit Authority"),
            new DeployBrief(1104, DeployLane.Shield, DeployClass.Department, ClientTrade.None, 650, 750, 750, 40, 1100, 0,
                "reallife_dep_brief_1104", "reallife_dep_tag_1104", "Municipal Health Service"),
            new DeployBrief(1105, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 650, 650, 300, 60, 950, 0, "reallife_dep_brief_1105", "reallife_dep_tag_1105", "Board of Education"),
            new DeployBrief(1106, DeployLane.Shield, DeployClass.Department, ClientTrade.None, 600, 750, 800, 40, 1000, 0, "reallife_dep_brief_1106", "reallife_dep_tag_1106", "Elections Office"),
            new DeployBrief(1107, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 650, 600, 300, 70, 900, 0, "reallife_dep_brief_1107", "reallife_dep_tag_1107", "Parking Authority"),
            new DeployBrief(1108, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 650, 650, 300, 50, 950, 0, "reallife_dep_brief_1108", "reallife_dep_tag_1108", "Housing Office"),
            new DeployBrief(1109, DeployLane.Shield, DeployClass.Department, ClientTrade.None, 600, 700, 700, 40, 1050, 0,
                "reallife_dep_brief_1109", "reallife_dep_tag_1109", "Emergency Management Office"),
            new DeployBrief(1110, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 600, 600, 200, 50, 800, 0, "reallife_dep_brief_1110", "reallife_dep_tag_1110", "Public Library Service"),
            new DeployBrief(1111, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 600, 600, 200, 60, 850, 0, "reallife_dep_brief_1111", "reallife_dep_tag_1111", "Office of Tourism"),
            new DeployBrief(1112, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 650, 650, 300, 50, 900, 0,
                "reallife_dep_brief_1112", "reallife_dep_tag_1112", "Department of Consumer Affairs"),
            new DeployBrief(1113, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 650, 650, 250, 60, 950, 0, "reallife_dep_brief_1113", "reallife_dep_tag_1113", "Sanitation Department"),
            new DeployBrief(1114, DeployLane.Lift, DeployClass.Department, ClientTrade.None, 600, 600, 200, 50, 800, 0, "reallife_dep_brief_1114", "reallife_dep_tag_1114", "Department of Parks"),
        };

        /// <summary>A brief by its saved number, or null for a number this version does not know.</summary>
        public static DeployBrief BriefOf(int id)
        {
            for (int i = 0; i < Briefs.Length; i++)
            {
                if (Briefs[i].Id == id)
                {
                    return Briefs[i];
                }
            }
            return null;
        }
    }
}
