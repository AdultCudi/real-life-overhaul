using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What a tech firm's lab has learned, as the changes it makes to the figures a product is run by, in thousandths of each figure (all zero is neutral: a product
    /// whose <see cref="Product.Edge"/> is the default is run to the digit as it was without research). A product of the player's has one set each morning from its firm's
    /// lab (<see cref="ResearchRules.EffectOf"/>), a rival's from its lab number (<see cref="ResearchRules.RivalEdge"/>); the rules read it where they work the figure, so
    /// no rule asks for more than it did and every page, valuation and neighbouring feature sees the same figure. A minus on a cost is a gain (hosting -40 is a hosting
    /// bill 4.0 per cent smaller). Never saved. Game-free. COST: a struct of twenty five numbers copied once a product a day.
    /// </summary>
    public struct ResearchEffect
    {
        public int Pace;         // feature points a day, added to the product people's boost
        public int Faults;       // bugs left by each feature point
        public int Appeal;       // the product's appeal against its rivals, after the curve (<see cref="ResearchRules.EffectOf"/>)
        public int Churn;        // customers lost each month
        public int Hosting;      // what each customer's hosting costs
        public int Outage;       // the daily chance of an outage
        public int Breach;       // the daily chance of a breach
        public int Tickets;      // support tickets each customer raises
        public int Reach;        // awareness: thousandths of its market that know of the product, added
        public int Revenue;      // a subscription's, an app's or a licence's recurring revenue
        public int Ads;          // an app's advertising revenue (a part of its revenue)
        public int CustPace;     // how fast customers move to the product's share
        public int Deals;        // a licence's deals a day
        public int Compute;      // the training compute credited for each unit trained
        public int Inference;    // the compute an AI model's customers use
        // a game studio's games (the Game tree; read by StudioRules): the three craft figures are thousandths of a point of craft added to what the people bring,
        // the rest are thousandths of their figure
        public int CraftEng;     // thousandths of a point of engineering craft
        public int CraftDesign;  // ...of design craft
        public int CraftProduct; // ...of product craft
        public int WorkCut;      // the work a new game takes, at its greenlight (a minus is less)
        public int Servers;      // what an online game's servers cost
        public int Piracy;       // the share of would-be buyers who pirate
        public int Tail;         // how long a game's sales last: its half-life
        public int Hype;         // the hype a game's news and campaign gain
        public int SalesAppeal;  // a game's appeal against the genre's other games, after the curve
        public int Audience;     // the copies a game sells over its life

        /// <summary>True when any figure is changed.</summary>
        public bool Any =>
            (Pace | Faults | Appeal | Churn | Hosting | Outage | Breach | Tickets | Reach | Revenue | Ads | CustPace | Deals | Compute | Inference
             | CraftEng | CraftDesign | CraftProduct | WorkCut | Servers | Piracy | Tail | Hype | SalesAppeal | Audience) != 0;

        /// <summary>A figure scaled by a change in thousandths: the figure itself, to the digit, when the change is none (so a product with no research is run as it was).</summary>
        public static long Scale(long value, int mille) => mille == 0 ? value : value * Math.Max(0, 1000 + mille) / 1000;

        /// <summary>The same for a whole number.</summary>
        public static int Scale(int value, int mille) => mille == 0 ? value : (int)Math.Min(int.MaxValue, (long)value * Math.Max(0, 1000 + mille) / 1000);

        /// <summary>One channel's figure.</summary>
        public int Get(ResearchChannel channel)
        {
            switch (channel)
            {
                case ResearchChannel.Pace: return Pace;
                case ResearchChannel.Faults: return Faults;
                case ResearchChannel.Appeal: return Appeal;
                case ResearchChannel.Churn: return Churn;
                case ResearchChannel.Hosting: return Hosting;
                case ResearchChannel.Outage: return Outage;
                case ResearchChannel.Breach: return Breach;
                case ResearchChannel.Tickets: return Tickets;
                case ResearchChannel.Reach: return Reach;
                case ResearchChannel.Revenue: return Revenue;
                case ResearchChannel.Ads: return Ads;
                case ResearchChannel.CustPace: return CustPace;
                case ResearchChannel.Deals: return Deals;
                case ResearchChannel.Compute: return Compute;
                case ResearchChannel.Inference: return Inference;
                case ResearchChannel.CraftEng: return CraftEng;
                case ResearchChannel.CraftDesign: return CraftDesign;
                case ResearchChannel.CraftProduct: return CraftProduct;
                case ResearchChannel.WorkCut: return WorkCut;
                case ResearchChannel.Servers: return Servers;
                case ResearchChannel.Piracy: return Piracy;
                case ResearchChannel.Tail: return Tail;
                case ResearchChannel.Hype: return Hype;
                case ResearchChannel.SalesAppeal: return SalesAppeal;
                case ResearchChannel.Audience: return Audience;
                default: return 0;
            }
        }

        /// <summary>A change added to one channel.</summary>
        public void Add(ResearchChannel channel, int mille)
        {
            switch (channel)
            {
                case ResearchChannel.Pace: Pace += mille; break;
                case ResearchChannel.Faults: Faults += mille; break;
                case ResearchChannel.Appeal: Appeal += mille; break;
                case ResearchChannel.Churn: Churn += mille; break;
                case ResearchChannel.Hosting: Hosting += mille; break;
                case ResearchChannel.Outage: Outage += mille; break;
                case ResearchChannel.Breach: Breach += mille; break;
                case ResearchChannel.Tickets: Tickets += mille; break;
                case ResearchChannel.Reach: Reach += mille; break;
                case ResearchChannel.Revenue: Revenue += mille; break;
                case ResearchChannel.Ads: Ads += mille; break;
                case ResearchChannel.CustPace: CustPace += mille; break;
                case ResearchChannel.Deals: Deals += mille; break;
                case ResearchChannel.Compute: Compute += mille; break;
                case ResearchChannel.Inference: Inference += mille; break;
                case ResearchChannel.CraftEng: CraftEng += mille; break;
                case ResearchChannel.CraftDesign: CraftDesign += mille; break;
                case ResearchChannel.CraftProduct: CraftProduct += mille; break;
                case ResearchChannel.WorkCut: WorkCut += mille; break;
                case ResearchChannel.Servers: Servers += mille; break;
                case ResearchChannel.Piracy: Piracy += mille; break;
                case ResearchChannel.Tail: Tail += mille; break;
                case ResearchChannel.Hype: Hype += mille; break;
                case ResearchChannel.SalesAppeal: SalesAppeal += mille; break;
                case ResearchChannel.Audience: Audience += mille; break;
            }
        }

        /// <summary>The channels' changes from <paramref name="before"/> to this, channel by channel (what a project that finished added).</summary>
        public ResearchEffect Minus(in ResearchEffect before)
        {
            return new ResearchEffect
            {
                Pace = Pace - before.Pace, Faults = Faults - before.Faults, Appeal = Appeal - before.Appeal, Churn = Churn - before.Churn, Hosting = Hosting - before.Hosting,
                Outage = Outage - before.Outage, Breach = Breach - before.Breach, Tickets = Tickets - before.Tickets, Reach = Reach - before.Reach, Revenue = Revenue - before.Revenue,
                Ads = Ads - before.Ads, CustPace = CustPace - before.CustPace, Deals = Deals - before.Deals, Compute = Compute - before.Compute, Inference = Inference - before.Inference,
                CraftEng = CraftEng - before.CraftEng, CraftDesign = CraftDesign - before.CraftDesign, CraftProduct = CraftProduct - before.CraftProduct, WorkCut = WorkCut - before.WorkCut,
                Servers = Servers - before.Servers, Piracy = Piracy - before.Piracy, Tail = Tail - before.Tail, Hype = Hype - before.Hype, SalesAppeal = SalesAppeal - before.SalesAppeal,
                Audience = Audience - before.Audience
            };
        }
    }
}
