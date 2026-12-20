using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Where a support contract stands: the saved number.</summary>
    public enum SupportStage
    {
        Offered = 0, Active = 1, Ended = 2, Lost = 3, Lapsed = 4, Declined = 5, Count = 6
    }

    /// <summary>
    /// How a product's support is run, kept for a product that has a say in it: the level of service it is sold at, whom it is handed to (a support company's place, empty for its own team) and
    /// whether it is on support only. A product with none of these has no record and is supported as it always was; one that had a say keeps its record until its customers are over it.
    /// </summary>
    public sealed class SupportRec
    {
        public int Product;                       // the product's number
        public string Place = string.Empty;       // the support company's building it is handed to; empty: its own firm's team answers
        public int Level;                         // SupportCatalogue.Basic to Premium
        public bool Only;                         // no new features: its makers are free for other work
        public int Sat = SupportCatalogue.SatStart;   // how pleased its customers are, thousandths
        public int Since;                         // the day the hand-over, the level or the support-only began
        public int Cover = 1000;                  // the share of its tickets answered on the last day worked, thousandths
        public bool Told;                         // the notice of its cover falling short has been given, until it is fine again
    }

    /// <summary>
    /// A support company's own settings and its billing within the group: who it answers first, what the team was put on at the desk, and what it billed the player's own firms in the last
    /// thirty days. That billing is no takings (the group sold nothing by it), so it is kept here for the firm's page and never in the firm's revenue. Place is the firm's building.
    /// </summary>
    public sealed class SupportDesk
    {
        public string Place = string.Empty;
        public int Policy;                        // SupportCatalogue.PolicyType...
        public int Mode;                          // 0 steady, 1 on the queue, 2 on root causes
        public int ModeUntil;                     // the last day of the mode
        public int Reviewed = -1000;              // the day of the last review at the desk
        public long In30;                         // billed to the player's own firms in the last thirty days, cents at each day's prices
        public readonly long[] InDays = new long[FirmsCatalogue.MonthDays];   // ...by day, the ring In30 is the sum of
    }

    /// <summary>An outside client's support contract, offered to a support company or at work.</summary>
    public sealed class SupportContract
    {
        public int Id;
        public string Place = string.Empty;       // the support company that answers for it
        public int Kind;                          // 0 a company of the city, 1 a rival's product
        public int Client;                        // the company's number in the market's catalogue, or the rival product's number
        public string Name = string.Empty;        // the client as the contract says it
        public int Segment;                       // who its customers are: 0 people, 1 businesses, 2 companies (the pool's priority)
        public int Size;                          // 0 small, 1 mid-sized, 2 large
        public int Customers;                     // the customers it has, when it asked
        public int Volume;                        // tickets a day
        public int Level;                         // the service level asked, then agreed
        public int Stage;                         // SupportStage
        public int Offered, OfferEnd;             // the day it asked and the last day to answer
        public int Start, End;                    // the term, when it is at work
        public int Months;                        // the term, in months
        public long Fee;                          // a month's fee, cents at the start's prices
        public long Owed;                         // what its days of service have earned since the last bill
        public int LastBill;                      // the day of the last bill
        public int Missed;                        // the count of days its cover fell under what its level asks: a day under adds one, a good day takes one off (SupportCatalogue.MissEase)
        public int Told;                          // bits of the notices given
        public int LostTo = -1;                   // the provider the client is with instead, once its offer lapsed or was turned down (an index of SupportCatalogue.RivalProviders), or -1
        public int Cover = 1000;                  // the share of its tickets answered on the last day worked, thousandths
        public long Earned;                       // all it has paid, cents (for its page)

        public const int ToldShort = 1, ToldEnd = 2;

        public bool Open => Stage == (int)SupportStage.Offered;
        public bool Running => Stage == (int)SupportStage.Active;
    }

    /// <summary>Everything the support companies keep in a save.</summary>
    public sealed class SupportFile
    {
        public int Seed, LastDay = -1, NextId = 1;
        public readonly List<SupportRec> Recs = new List<SupportRec>(8);
        public readonly List<SupportDesk> Desks = new List<SupportDesk>(4);
        public readonly List<SupportContract> Contracts = new List<SupportContract>(8);

        public SupportRec RecOf(int product)
        {
            for (int i = 0; i < Recs.Count; i++)
            {
                if (Recs[i].Product == product)
                {
                    return Recs[i];
                }
            }
            return null;
        }

        public SupportDesk DeskAt(string place, bool make)
        {
            for (int i = 0; i < Desks.Count; i++)
            {
                if (Desks[i].Place == place)
                {
                    return Desks[i];
                }
            }
            if (!make || string.IsNullOrEmpty(place))
            {
                return null;
            }
            var d = new SupportDesk { Place = place };
            Desks.Add(d);
            return d;
        }

        public SupportContract ContractOf(int id)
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

    /// <summary>
    /// What a product's day takes from its support, handed to the sale (FirmsRules.Sell, SectorRules.SellDay): whether the product has a say in its support at all (<see cref="Active"/>; if not the
    /// sale goes as it always did), how much of its tickets were answered, how pleased its customers are, the level it is sold at and whether it is on support only.
    /// </summary>
    public struct Handled
    {
        public bool Active;
        public bool Only;
        public int Level;
        public int Cover;        // thousandths of its tickets answered, 0 to 1000
        public int Sat;          // thousandths
    }

    /// <summary>One thing that asks the pool for answers: a product or a contract.</summary>
    public struct SupportItem
    {
        public int Kind;         // 0 a product, 1 a contract
        public int Id;
        public int Segment;
        public int Level;
        public long Demand;      // milli-tickets a day, after the engineers' cut and the level's effort
        public long Load;        // ...and before the cut
        public long Given;       // milli-tickets answered
        public int Cover;        // thousandths
        public long Customers;
    }

    /// <summary>One provider's day for its page: the team, what it was asked and what it answered. Never saved.</summary>
    public sealed class SupportPool
    {
        public string Place = string.Empty;
        public bool Own;                          // the maker's own team answering its levelled products, not a support company
        public int AgentDays, LeadDays, FixerDays, ManagerDays;   // the team's time by role, thousandths of full days (Crew)
        public long Capacity;                     // milli-tickets a day
        public long Demand, Given;
        public long Load;                         // what was asked before the engineers took their share out, milli-tickets a day at each level's effort
        public long ManagersAsked;                // account managers its products ask for, thousandths of a person
        public int Cut;                           // thousandths of the tickets the engineers took out
        public int AccountCover = 1000;
        public readonly long[] SegDemand = new long[3];
        public readonly long[] SegGiven = new long[3];
        public int Products, Contracts;
        public long FeesIn;                       // billed to the player's own firms today, cents at the start's prices
        public long OutsideIn;                    // what outside clients' days earned today
        public int Day = -1;

        public int CoverOf(int segment) => SegDemand[segment] <= 0 ? 1000 : (int)(SegGiven[segment] * 1000 / SegDemand[segment]);

        public int Cover => Demand <= 0 ? 1000 : (int)(Given * 1000 / Demand);

        public void Clear()
        {
            AgentDays = LeadDays = FixerDays = ManagerDays = 0;
            Capacity = Demand = Given = Load = ManagersAsked = 0;
            Cut = 0;
            AccountCover = 1000;
            for (int i = 0; i < 3; i++)
            {
                SegDemand[i] = SegGiven[i] = 0;
            }
            Products = Contracts = 0;
            FeesIn = OutsideIn = 0;
        }
    }
}
