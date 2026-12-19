using System;
using RealLifeOverhaul.Economy.Holding;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// A rival tycoon's listed holding and a listed company of the city merge the way the player's own companies do (Economy/Holding/BoardRules): the two boards agree terms, a price
    /// over the company's close; its shareholders are given notice and vote; their chance of saying yes comes from the two companies' figures alone (what they are paid against
    /// what their shares are worth, and the profit, the growth and the debt of the two together against their own) and one draw of the vote day's secret. On yes the company's
    /// holders are paid, the holding takes its turnover and its debt on with what it paid, and it leaves the market; on no the holding rests before it asks anybody again.
    /// A proposal is a bid whose bidder is a holding (<see cref="IsMerger"/>), so the save and the tape carry nothing new. Game-free; asked on a tycoon's look, at a close and
    /// when a news line is written, never per frame.
    /// </summary>
    public static class MergerRules
    {
        private const int DrawPropose = 6, DrawPremium = 7;   // beside RivalMarket's own draws, 1 to 5

        /// <summary>True for a bid that is a merger agreed with a rival's listed holding: its holders vote on it by the boards' rules.</summary>
        public static bool IsMerger(MarketState s, Stock target)
        {
            Stock bidder = s != null && target != null && target.Own == null && target.BidderId > 0 ? s.Stock(target.BidderId) : null;
            return bidder != null && bidder.Def != null && bidder.Def.Holding && target.Def != null && !target.Def.Holding;
        }

        /// <summary>The same from the company alone, for a line that has no market at hand: its bidder's number is a holding's in the catalogue.</summary>
        public static bool IsMergerOf(Stock target)
        {
            CompanyDef by = target != null && target.Own == null && target.BidderId > 0 ? MarketCatalogue.Find(target.BidderId) : null;
            return by != null && by.Holding && target.Def != null && !target.Def.Holding;
        }

        /// <summary>
        /// What a company is worth by its own figures, without the offer for it: the price its books give a share (MarketValuation.Fair) on all its shares. A company under an offer
        /// trades near the offer, so its price says what is offered and not what is given up.
        /// </summary>
        public static double Worth(MarketState s, Stock k)
        {
            return Math.Max(1.0, MarketValuation.Fair(k, s.Env) * k.Shares);
        }

        /// <summary>
        /// A company a holding may merge with: one of the city's own (never a player's, a tycoon's holding, an arm or a builder), on the market, with no bid and no split waiting,
        /// and small enough beside the holding for it to pay for.
        /// </summary>
        public static bool CanJoin(MarketState s, Stock holding, Stock k)
        {
            return s != null && holding != null && k != null && holding.Listed && holding.Def != null && holding.Def.Holding && holding.BidCents <= 0 && k.Listed && k.Own == null
                   && k.Def != null && !k.Def.Holding && k.Id != holding.Id && k.BidCents <= 0 && k.SplitDay <= 0 && !BuilderMarket.OwnRow(k.Id) && k.MarketValue > 0.0
                   && k.MarketValue * 10000.0 <= holding.MarketValue * ExtrasCatalogue.MergerMostBp;
        }

        /// <summary>True while a merger of a holding's own waits for its vote.</summary>
        public static bool Pending(MarketState s, int holdingId)
        {
            for (int i = 0; i < s.Stocks.Count; i++)
            {
                Stock k = s.Stocks[i];
                if (k.BidderId == holdingId && k.Own == null && k.Listed && k.BidCents > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True while a holding has no merger of its own waiting for a vote, and none made or refused within its rest.</summary>
        public static bool Rested(MarketState s, int holdingId, int day)
        {
            for (int i = 0; i < s.Stocks.Count; i++)
            {
                Stock k = s.Stocks[i];
                if (k.BidderId != holdingId || k.Own != null || k.Id == holdingId)
                {
                    continue;
                }
                if (k.Listed && k.BidCents > 0)
                {
                    return false;   // one at a time
                }
                int last = k.Listed ? k.BidEndDay : k.Reason == GoneReason.TakenOver ? k.GoneDay : 0;   // a vote lost leaves its day on the company; a merger made, the day it left
                if (last > 0 && day - last < ExtrasCatalogue.MergerRestDays)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// The company a tycoon's holding proposes a merger to today, 0 for none: on a look in so many, the company they have held a block of longest, if they have held it long
        /// enough to know it and the holding is rested.
        /// </summary>
        public static int Proposes(MarketState s, int tycoon, int day, RivalBook b, Stock holding)
        {
            if (s == null || b == null || holding == null || !holding.Listed || !Rested(s, holding.Id, day)
                || MarketRandom.Unit(s.Id, MarketRandom.Extras, tycoon * 16 + DrawPropose, day) * 1000.0 >= ExtrasCatalogue.MergerChance)
            {
                return 0;
            }
            int best = 0, since = int.MaxValue;
            for (int i = 0; i < b.Stakes.Count; i++)
            {
                Stock k = s.Stock(b.Stakes[i].Stock);
                if (CanJoin(s, holding, k) && day - b.Stakes[i].Day >= ExtrasCatalogue.MergerHeldDays && b.Stakes[i].Day < since)
                {
                    best = k.Id;
                    since = b.Stakes[i].Day;
                }
            }
            return best;
        }

        /// <summary>What the holding offers over the company's close, basis points: a step of the range, drawn from the market's id, the tycoon and the day.</summary>
        public static int PremiumBp(MarketState s, int tycoon, int day)
        {
            int steps = (ExtrasCatalogue.MergerPremiumMostBp - ExtrasCatalogue.MergerPremiumLeastBp) / ExtrasCatalogue.MergerPremiumStepBp + 1;
            int step = (int)Math.Min(steps - 1, Math.Floor(MarketRandom.Unit(s.Id, MarketRandom.Extras, tycoon * 16 + DrawPremium, day) * steps));
            return ExtrasCatalogue.MergerPremiumLeastBp + step * ExtrasCatalogue.MergerPremiumStepBp;
        }

        /// <summary>A listed company as the boards' rules read a firm: its worth, its profit a day, how it grows and what it owes. Money at today's prices.</summary>
        public static BoardSide Side(Stock k, double worth)
        {
            double year = k.Rev * k.Margin - k.Debt * k.DebtRate;   // as things stand, until it has reported
            int n = Math.Min(4, k.Results.Count);
            if (n > 0)
            {
                long sum = 0;
                for (int i = k.Results.Count - n; i < k.Results.Count; i++)
                {
                    sum += k.Results[i].ProfitK;
                }
                year = sum * 1000.0 * 4.0 / n;
            }
            return new BoardSide
            {
                Place = string.Empty, Name = k.Name, Value = (long)Math.Max(1.0, worth), ProfitDay = (long)(year / 360.0), Debt = (long)Math.Max(0.0, k.Debt),
                GrowthBp = (int)Math.Max(-5000.0, Math.Min(20000.0, k.Growth * 10000.0)), Listed = true
            };
        }

        /// <summary>What the company's holders are paid in all at the price offered, in money.</summary>
        public static double Paid(Stock target) => target.Shares * (double)target.BidCents / 100.0;

        /// <summary>
        /// The share of its worth the holding gives up by paying <paramref name="paid"/> for a company worth <paramref name="worth"/>: what it pays over the worth, of its own
        /// worth. Never over half, which a company a holding may merge with cannot come near.
        /// </summary>
        public static double Ease(double holdingWorth, double worth, double paid)
        {
            return Math.Min(0.5, Math.Max(0.0, paid - worth) / Math.Max(1.0, holdingWorth));
        }

        /// <summary>True for a line of news about a merger with a rival's listed holding: the line names the holding, which a takeover's line never is.</summary>
        public static bool IsLine(MarketState s, int stockId, int holdingId)
        {
            Stock k = s != null && stockId > 0 ? s.Stock(stockId) : null, holding = s != null && holdingId > 0 ? s.Stock(holdingId) : null;
            return k != null && holding != null && holding.Def != null && holding.Def.Holding && k.Own == null && k.Def != null && !k.Def.Holding;
        }

        /// <summary>
        /// The chance, in thousandths, that the company's shareholders take the merger at the price offered, and what weighs most against it (a BoardWant; -1 when nothing does):
        /// the answer the boards' rules give a body of public shareholders from these figures. They weigh what they are paid against what the company is worth by its own figures
        /// (<see cref="Worth"/>), and its profit, growth and debt alone against the two together: a company that does better alone holds out for more. An adviser's opinion is on
        /// the table, as a listed company's board always has one, and it backs any price that is not under the worth.
        /// </summary>
        public static int Chance(MarketState s, Stock target, Stock holding, out int against)
        {
            against = -1;
            if (s == null || target == null || holding == null)
            {
                return 0;
            }
            var p = new BoardPlan { Why = BoardWhy.Ok, S = Side(holding, holding.MarketValue), O = Side(target, Worth(s, target)), PublicS = true };
            long before = p.O.Value, paid = (long)Paid(target);
            var g = new BoardGroup
            {
                Kind = BoardRules.KindPublic, Who = 0, Sides = 2, Temper = 500, ValueBefore = before, ValueAfter = 0, CashIn = paid, ShareBeforeMille = 1000, ShareAfterMille = 0
            };
            p.Groups.Add(g);
            BoardVerdict v = BoardRules.Verdict(p, g, false, BoardRules.EmphasisNone, paid >= before, true);
            against = v.Unmet ? v.Against : -1;
            return v.Chance;
        }
    }
}
