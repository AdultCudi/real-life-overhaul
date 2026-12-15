using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What a tech firm's lab has learned, as the changes it makes to the figures a product is run by, in thousandths of each figure (all zero is neutral: a product
    /// whose <see cref="Product.Edge"/> is the default is run to the digit as it was without research). A product of the player's has one set each morning from its firm's
    /// lab (<see cref="ResearchRules.EffectOf"/>), a rival's from its lab number (<see cref="ResearchRules.RivalEdge"/>); the rules read it where they work the figure, so
    /// no rule asks for more than it did and every page, valuation and neighbouring feature sees the same figure. A minus on a cost is a gain (hosting -40 is a hosting
    /// bill 4.0 per cent smaller). Never saved. Game-free. COST: a struct of fifteen numbers copied once a product a day.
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

        /// <summary>True when any figure is changed.</summary>
        public bool Any =>
            (Pace | Faults | Appeal | Churn | Hosting | Outage | Breach | Tickets | Reach | Revenue | Ads | CustPace | Deals | Compute | Inference) != 0;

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
            }
        }

        /// <summary>The channels' changes from <paramref name="before"/> to this, channel by channel (what a project that finished added).</summary>
        public ResearchEffect Minus(in ResearchEffect before)
        {
            return new ResearchEffect
            {
                Pace = Pace - before.Pace, Faults = Faults - before.Faults, Appeal = Appeal - before.Appeal, Churn = Churn - before.Churn, Hosting = Hosting - before.Hosting,
                Outage = Outage - before.Outage, Breach = Breach - before.Breach, Tickets = Tickets - before.Tickets, Reach = Reach - before.Reach, Revenue = Revenue - before.Revenue,
                Ads = Ads - before.Ads, CustPace = CustPace - before.CustPace, Deals = Deals - before.Deals, Compute = Compute - before.Compute, Inference = Inference - before.Inference
            };
        }
    }
}
