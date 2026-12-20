using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A record kept under a firm's place, its building. Each place given is counted, for each kind of record by itself, so that a look-up kept by place (ListIndex, ListGroups)
    /// is made again after a move, whoever followed it, and never answers for the building a firm has left. Game-free. COST: one addition when a place is given.
    /// </summary>
    public abstract class PlaceRecord<TRecord>
    {
        private string _place = string.Empty;

        /// <summary>The places given to records of this kind so far: the stamp of the look-ups by place.</summary>
        public static int Given { get; private set; }

        public string Place
        {
            get => _place;
            set
            {
                _place = value;
                Given++;
            }
        }
    }

    /// <summary>One of the player's tech firms: a business of the sector's types, or the game's web agency or graphic designer.</summary>
    public sealed class Firm : PlaceRecord<Firm>
    {
        public int Kind;                 // FirmKind
        public int Founded;              // day
        public int Focus;                // Focus
        public int Debt;                 // technical debt, thousandths
        public int Reputation = 500;     // with clients and customers, thousandths
        public int RegisteredUntil;      // the data protection register: paid up to this day
        public int Breaches, Outages;
        public long RnD;                 // qualifying research and development costs of the open quarter, cents
        public int ReliefDay;            // the day the last relief was given
        public bool Assign;              // its manager (or an executive) assigns its professionals to roles each morning (AssignRules); off until the player says
        public string AssignedBy = string.Empty;   // who assigned yesterday's moves, and what they were: the Team page's line; not saved
        public long Revenue30;           // takings of the last 30 days, cents (rolled each day)
        public readonly long[] Days = new long[FirmsCatalogue.MonthDays];   // takings by day, the ring Revenue30 is the sum of
        public long Prev30;              // the month before the ring's, cents: aged a day at a time (TechStatusRules.Age), so the table can say how takings moved
        public int PrevDays;             // the days Prev30 has gathered, up to a month
        public long Prev60;              // the month before Prev30, cents: what Prev30 sheds a day, gathered then aged the same way, so a growth can be read over three months
        public int Prev60Days;           // the days Prev60 has gathered, up to a month (TechStatusRules.ThirdFromDays)
        public int Want;                 // the points a day its plan page is worked out for (PlanRules); 0: as the team is now
        // Of the takings above, what the player's own other businesses paid the firm (a contract with a client that is theirs): money from one pocket to the other, so a
        // listing never counts it. The same three figures as the takings' own, rolled by the same day.
        public long Self30;
        public readonly long[] SelfDays = new long[FirmsCatalogue.MonthDays];
        public long SelfPrev30;
        // the owner's own minutes at a desk here (OwnDeskRules.Credit): the day being counted and the one before, as a professional's hours are kept
        public int OwnDay = -1, OwnMinutes;
        public int OwnPrevDay = -1, OwnPrevMinutes;
        public TeamDays AtWork;          // what its people brought on their last day at work and the week's days off, a day more each morning (FirmsRules.Counted)
        // read from the game each day, never saved
        public string Name = string.Empty;
        public bool Seen;

        public FirmKind K => (FirmKind)Kind;
    }

    /// <summary>One product of a firm's, under the firm's place.</summary>
    public sealed class Product : PlaceRecord<Product>
    {
        public int Id;
        public string Name = string.Empty;
        public int Kind, Segment;
        public int Stage;                     // 0 being built, 1 on sale, 2 withdrawn
        public int Features;
        public int Progress;                  // work points on the next feature (or, for a game, on the whole game)
        public int Bugs;
        public long Users;                    // paying customers (a consumer service: its paying users; a game: copies sold)
        public long Free;                     // a consumer service's free users
        public int Tier = 1, Marketing;       // price tier and marketing level
        public int Share = 100;               // its weight in sharing out the firm's engineering time, per cent
        public int Launched;                  // day
        public int Hype;                      // a game's hype before launch, thousandths
        public int Scope;                     // a game's size: 0 small, 1 mid-sized, 2 big
        public long Revenue;                  // all its takings, cents
        public int RivalFeatures;
        public int RivalTier = 1;
        public int LastRelease;               // day
        public long Carry;                    // millionths of a customer carried from one day's growth to the next
        public long Compute;                  // an AI model's training so far towards its next generation, AI compute unit-days
        public int Train;                     // how hard an AI model is trained, a level of InfraRules.TrainLevels: past 4 only with the player's own AI racks (InfraRules.TrainMost)
        public int Moving;                    // an AI model re-launched for another segment (SegmentRules): off sale until this day, 0 never
        public int Owe;                       // ...and the work points of that re-launch its engineers have still to put in before the next feature
        public int Ended;                     // the day it was withdrawn; 0 not withdrawn, or withdrawn before the day was kept
        public bool Wide;                     // made for the whole market, not the niche its firm was founded in (chosen when it was started; false: as every older product, in its niche)
        public int Put = -1;                  // the engineering points the firm's day gave it, as its last day gave them; -1 until a day has; not saved
        public int Usual = -1;                // ...as the last day its firm's people were at work gave them: a day off gives none, and a plan or a deal goes by this one; not saved
        public ProductDay Last;               // its last day on sale, for the page and its founded firm's fit; not saved (empty until the next day after a load)
        public int LastDay = -1;              // the day Last is of
        public int LastAppeal;                // ...the appeal it was sold with that day in the market it sold in (its firm's niche, or the whole one), thousandths...
        public long LastBuyers;               // ...and that market's buyers; both 0 with the sector off, and not saved
        public ResearchEffect Edge;           // what its firm's lab has learned for products of its kind (ResearchRules.EffectOf), set each morning by the director; not saved, none with research off

        public ProductKind K => (ProductKind)Kind;
        public Segment S => (Segment)Segment;
        public bool Live => Stage == 1;
    }

    /// <summary>A contract: offered to the player's firms, put out to tender by the council, or under way at one of them.</summary>
    public sealed class Contract
    {
        public int Id;
        public string Place = string.Empty;   // the firm doing it; empty while it is offered
        public int Kind;                      // WorkKind
        public string Client = string.Empty;
        public string OwnPlace = string.Empty;   // a business of the player's that is the client
        public bool Council;
        public int Points, Done;
        public long Value;                    // a project's price, or a managed service's fee a month, cents
        public long Paid;
        public int Start, Due, End;           // End: an offer's or a tender's last day, or a managed service's
        public int Satisfaction = 700;        // thousandths
        public int Stage;                     // WorkStage
        public long Bid;                      // the player's bid on a tender, cents
        public int Rivals;                    // firms bidding against the player
        public int LastBilled;                // day
        public int Gave = -1;                 // the points it was given the day before, -1 until a day has run (never saved)
        public int Told;                      // bits: ToldNobody, ToldBehind
        // Who is asking and on what terms (ClientRules). Appended to the saved record: a contract from before the kinds has 0 in each and is a classic client's.
        public int Deal;                      // ClientKind
        public int Brief;                     // the client's brief (ClientCatalogue.BriefOf); 0 none
        public int NeedSecurity, NeedReliability;   // the posture the firm must hold to take it, thousandths
        public int Lag;                       // days after delivery that the client pays; 0 on the day
        public long Owed;                     // delivered and not yet paid, cents
        public int PayDay;                    // the day Owed is paid
        public int CreepMille;                // per mille chance that the client asks for one more change
        public int Changes;                   // the points of the work at which a change was weighed (0, 1 or 2 of them passed)
        public int Extra;                     // the points those changes added, unpaid
        public long Fair;                     // a tender's fair price, cents; 0 for the council's old tenders, whose fair price is worked from their points

        public const int ToldNobody = 1;      // taken on with nobody able to work on it
        public const int ToldBehind = 2;      // a day went by with nobody working on it (cleared once somebody does again)

        public WorkKind K => (WorkKind)Kind;
        public WorkStage At => (WorkStage)Stage;
        public bool Monthly => Kind == (int)WorkKind.Managed;
    }

    /// <summary>What a day of one product came to.</summary>
    public struct ProductDay
    {
        public long Won, Lost, Takings, Hosting, Marketing;
        public long LostChurn, LostDrift, LostIncident;   // Lost, by cause: churn, drifting to the rivals that took its share (the sector's day only), an outage or breach
        public int ChurnWhy;                              // bits of SectorRules.Why*: what made the churn higher than a sound, supported, current product's
        public bool Outage, Breach, RivalShipped;
        public long Affected, Fine;
    }

    /// <summary>
    /// What a product's next feature still waits for (<see cref="FirmsRules.Wait"/>): the work still to put in, the work already past
    /// the feature's cost, and for an AI model the training still to come. Nothing here is below zero. A withdrawn product waits
    /// for nothing (<see cref="Closed"/>): the day builds no work into it and the cloud trains nothing for it.
    /// </summary>
    public readonly struct FeatureWait
    {
        public readonly int Points;      // work points still to put in; 0 once the feature's cost is in
        public readonly int Ahead;       // work points in beyond the cost: kept for the features after it, while a model waits for its training
        public readonly long Training;   // AI compute unit-days a model's generation still needs; 0 for any other product, or once it is trained
        public readonly int Days;        // days that training takes at the model's daily level; 0 when none is to come, -1 when the level gives none
        public readonly int Done;        // thousandths of the feature done: the lesser of its work and its training
        public readonly bool Closed;     // the product is withdrawn: no work is built into it and no training is run for it, so every figure above is 0

        public FeatureWait(int points, int ahead, long training, int days, int done, bool closed = false)
        {
            Points = points;
            Ahead = ahead;
            Training = training;
            Days = days;
            Done = done;
            Closed = closed;
        }

        /// <summary>The work is in and the feature waits for its training alone.</summary>
        public bool Trains => !Closed && Points == 0 && Training > 0;
    }

    /// <summary>What a firm's people can do on a day, counted from their files.</summary>
    public struct Crew
    {
        public int Engineering;      // work points a day of the engineering, data, security and infrastructure people
        public int Testing;          // ...of those who are testers
        public int Design;           // ...of the designers
        public int Web;              // ...of the web designers among them (who build websites too)
        public int Product;          // ...of the product people (each makes a feature's points go further)
        public int Selling;          // points of the sales and account people
        public int SupportDays;      // the time of those who answer customers, in thousandths of a full working day (FirmsRules.DayMille)
        public int SeniorShare;      // thousandths of the engineering points from seniors and above
        public int Security;         // the security posture, 0 to 1000: the analysts' skill and certificates, a data protection officer
        public int Reliability;      // 0 to 1000: the site reliability and DevOps people
        public int Seats;            // professionals at the firm (the software they use is paid by the seat)
        public int Faults;           // thousandths: how often their work needs doing again, on average (TalentRules.Faults)
        public long Wages;           // their day's pay, cents (for the research and development relief)
        public long Lab;             // thousandths of a point a day the lab is given by its scientists, machine learning engineers and data scientists, by their role (ResearchCatalogue.LabWeight)
        public long SecurityBrought; // what the security people at work bring, thousandths summed with no per person top (the sector's curve; TeamNeedRules reads it)
        public long ReliabilityBrought;   // ...and the site reliability and DevOps people at work
        public int SecurityWorking, ReliabilityWorking;   // how many of them worked yesterday (those the sums above are of)
        // the same time by what they do: agents (any support role but the next two), team leads, support engineers, and beside them the account managers (a support company's: Tech/Support)
        public int AgentDays, LeadDays, FixerDays, ManagerDays;
    }

    /// <summary>
    /// What a firm's people brought on their last day at work, and which of the last seven days they had off (FirmsRules.Counted): those who build and those who answer customers apart, since they
    /// may keep different days. Kept with the firm; a new firm, or one from a save before it was kept, has nothing here and is judged by each day as it is.
    /// </summary>
    public struct TeamDays
    {
        public int Day;                                                        // the day last counted; 0 none yet
        public int Engineering, Design, Product, Testing, Faults;              // those who build: their points by craft and how often the work needs doing again (Crew)
        public long Lab;                                                       // ...and what their scientists gave the lab
        public int BuildAway, BuildOff;                                        // their last seven days as bits, the newest the lowest: a day away, and a day off the last day at work stands in for
        public int SupportDays, AgentDays, LeadDays, FixerDays, ManagerDays;   // those who answer customers, the account managers with them: their time (Crew)
        public int AnswerAway, AnswerOff;                                      // ...and their seven days
    }

    /// <summary>Why nobody at a firm can work, or worked yesterday (FirmsRules.Why). The last two are of yesterday only.</summary>
    public enum Idle
    {
        None = 0,           // somebody can work (or worked)
        NoStaff = 1,        // nobody works at the firm
        NoWorkers = 2,      // nobody there whose role does this work
        NetNone = 3,        // closed: no internet plan
        NetInstalling = 4,  // closed: the connection is still being installed
        NetOutage = 5,      // closed: the connection is down for a while
        NoPower = 6,        // closed: no power
        Shut = 7,           // closed by the game's switch on the business's page
        NoHours = 8,        // no day of the week with opening hours
        NoStations = 9,     // no workstation the workers can use
        NoShifts = 10,      // no shift for the workers anywhere in the week
        DayOff = 11,        // yesterday the business did not open, or the workers had no shift that day
        Away = 12,          // on a shift yesterday but not at work: off sick, hired since, or before the hours were counted
        Count = 13
    }

    /// <summary>What decides whether a firm's people can work, as read from the game (FirmsGame.Facts).</summary>
    public struct FirmFacts
    {
        public int Staff;            // professionals at the firm
        public int Workers;          // of them, those whose role does the work asked
        public bool Closed;          // temporarily closed (the game's switch, which the mod's utilities use too)
        public int Net;              // the internet, where the firm needs it: 0 working or not needed, 1 no plan, 2 being installed, 3 down
        public int NetWhen;          // the day it connects (2), or the hour it is back (3)
        public bool Dark;            // no power
        public int OpenDays;         // days of the week it opens, with opening hours
        public int Stations;         // workstations the workers can use
        public int ShiftHours;       // the workers' hours on shifts in the week, on the days it opens
        public int ShiftsYesterday;  // the workers' hours on shifts on yesterday's weekday, if it opened that day
        public int Worked;           // the hours the workers worked yesterday
    }

    /// <summary>Everything the firms part keeps in a save.</summary>
    public sealed class FirmsFile
    {
        public int Seed, FirstDay, LastDay = -1, NextId = 1, LastTender;
        public int GovHold;                   // no public work is put out to the firms before this day (a department's audit of a late job); 0 none
        public readonly List<Firm> Firms = new List<Firm>(8);
        public readonly List<Product> Products = new List<Product>(FirmsCatalogue.ProductsMost);
        public readonly List<Contract> Contracts = new List<Contract>(FirmsCatalogue.ContractsMost);
        private readonly NumberIndex<Product> _byId = new NumberIndex<Product>(p => p.Id);
        private readonly ListGroups<Product> _byFirm = new ListGroups<Product>(p => p.Place);

        public Firm FirmAt(string place)
        {
            for (int i = 0; i < Firms.Count; i++)
            {
                if (Firms[i].Place == place)
                {
                    return Firms[i];
                }
            }
            return null;
        }

        /// <summary>The product with an id; null if none. COST: one look-up, never a walk: nothing limits the products across the firms, and the day asks for each of them.</summary>
        public Product ProductOf(int id) => _byId.Of(Products, id);

        /// <summary>
        /// Where a firm's first product is in <see cref="Products"/>, -1 for none; <see cref="NextAt"/> gives its others, in the list's order. The day works every firm's products
        /// one firm after the other, so it goes along each firm's own and never past all the others' for each. COST: one look-up, made again once a product is added, gone or moved.
        /// </summary>
        public int FirstAt(string place) => _byFirm.First(Products, place, Product.Given);

        /// <summary>Where the same firm's next product is, after the one at a place in the list; -1 after its last.</summary>
        public int NextAt(int at)
        {
            int next = _byFirm.Next(at);
            return next < Products.Count ? next : -1;
        }

        public Contract ContractOf(int id)
        {
            for (int i = 0; i < Contracts.Count; i++)
            {
                if (Contracts[i].Id == id)
                {
                    return Contracts[i];
                }
            }
            return null;
        }

        public int Next() => NextId++;
    }
}
