using System;

namespace RealLifeOverhaul.Markets
{
    /// <summary>A rule the player or a rival runs. Saved as a number: never renumber, add at the end.</summary>
    public enum RuleKind : byte
    {
        Dip = 0,          // buy while RSI is under the level
        Rider = 1,        // buy while the 20 day average is over the 50
        Dividend = 2,     // buy a payer, sell when the dividend is gone
        Rebalance = 3,    // buy up to the budget, sell a gain
        Grid = 4,         // buy under the level, sell the gain above it
        Earnings = 5,     // buy after a profitable quarter
        StopGuard = 6,    // sell through the stop
        Gap = 7           // buy a gap down at the open
    }

    /// <summary>Where a rule bot stands. Saved as a number. Waiting, paused and out of budget are derived, not stored.</summary>
    public enum RuleStatus : byte
    {
        Running = 0,
        Paused = 1,
        Stopped = 2
    }

    /// <summary>
    /// One rule bot. The player's orders go through the market's own place; a rival runs the same rule and only the
    /// tape and its own budget move, never the player's cash. Game-free apart from the place it is handed.
    /// </summary>
    public sealed class RuleBot
    {
        public int Id;
        public RuleKind Kind;
        public int Owner;            // 0 the player, 1 a rival
        public int Who;              // the rival's index when Owner is 1
        public int StockId;
        public int Level = 30;       // RSI, or a price in cents for a grid and a stop guard, or a gap in basis points
        public int GainBp = 800;     // a gain that sells, basis points
        public OrderType Type = OrderType.Market;
        public long Budget;
        public long PerTrade;        // shares a purchase, or 0 for what the budget buys; a sale is of all it holds
        public int StopBp = 500;
        public bool OpenOnly = true; // kept in the save only: every rule trades at the open of a session and at no other time
        public bool Reinvest;
        public bool Tell;
        public int MaxOpen = 1;      // the most purchases it holds at once, one a day
        public RuleStatus Status;
        public long Cash;
        public long DayGain;         // gain or loss taken on what it sold today (money, not cash flow: a purchase is no loss)
        public long WeekGain;        // ...and this week; both set to nothing at the day and the week turn (RuleBots.Turn)
        public int FigDay;           // the day those two are counted for
        public long Shares, Cost;    // what it holds now and what that cost: a sale's gain is its price less its part of the cost
        public int OpenTrades;       // purchases not sold yet
        public int Closed;           // ...and those that were
        public long Peak;            // the most its cash and holding were worth at a close
        public int DrawdownBp;       // the deepest fall from that peak so far
        public int LastDay;
        public int ToldStock;        // a trade to mention, cleared when the director has said it

        /// <summary>Running, waiting, paused, out of budget or stopped, as the screen's chip says it.</summary>
        public int Chip
        {
            get
            {
                if (Status == RuleStatus.Stopped)
                {
                    return 4;
                }
                if (Status == RuleStatus.Paused)
                {
                    return 2;
                }
                if (Cash <= 0 && Budget > 0)
                {
                    return 3;
                }
                if (OpenTrades <= 0)
                {
                    return 1;   // waiting on the rule
                }
                return 0;
            }
        }
    }

    /// <summary>
    /// What a rule would trade, from the candles and the indicators, the same for the player and a rival. No draw:
    /// the same company and day give the same order. The caller places a player's order through the engine.
    /// </summary>
    public static class RuleBots
    {
        public const int Most = 12;          // every rule of the save: the rivals' four and the player's
        public const int PlayerMost = 8;     // the player's own
        public const int LimitSlipBp = 100;  // basis points past the quote a limit rule's order may be dealt at: its own size moves the price, and a limit at the quote itself is never met
        public const int DipLevel = 30;      // RSI under which a dip rule buys: the sheet's first level, and the one a rival's dip rule is seeded with
        public const int RsiMost = 100;      // an RSI is never over this, so a dip level over it would buy at every look

        /// <summary>Places a player's rule order. The shares that really filled, 0 when none did (refused, or a
        /// limit not met); <paramref name="value"/> is what they cost or brought in, commission in it.</summary>
        public delegate long PlaceRule(RuleBot rule, int stockId, bool buy, long qty, int limitCents, OrderType type, out long value);

        /// <summary>Shares to buy, under nothing to sell, or 0 to stand still.</summary>
        public static long Intent(RuleBot rule, Stock stock, MarketBots.Work work)
        {
            long intent = IntentRaw(rule, stock, work);
            if (intent > 0 && stock != null && stock.Last > 0)
            {
                long affordable = Spendable(rule) * 100L / stock.Last;   // its budget is a cap on what it buys, not a hope
                intent = Math.Min(intent, affordable);
            }
            return intent;
        }

        /// <summary>
        /// What a rule may spend on a purchase, in money. With the switch to reinvest on, all its cash, the gains it has made included; with it off,
        /// no more than its budget less what the shares it holds cost, so a gain is kept and not put back.
        /// </summary>
        public static long Spendable(RuleBot rule)
        {
            long cash = Math.Max(0L, rule.Cash);
            return rule.Reinvest ? cash : Math.Min(cash, Math.Max(0L, rule.Budget - Math.Max(0L, rule.Cost)));
        }

        private static long IntentRaw(RuleBot rule, Stock stock, MarketBots.Work work)
        {
            if (rule == null || stock == null || !stock.Listed || rule.Status != RuleStatus.Running || work == null)
            {
                return 0;
            }
            int n = Math.Min(stock.Daily.Count, work.Closes.Length);
            int from = stock.Daily.Count - n;
            for (int i = 0; i < n; i++)
            {
                work.Closes[i] = stock.Daily[from + i].C;
            }
            if (n < 2 || stock.Last <= 0)
            {
                return 0;
            }
            bool held = rule.OpenTrades > 0, room = rule.OpenTrades < rule.MaxOpen;
            long qty = rule.PerTrade > 0 ? rule.PerTrade : Spendable(rule) * 100L / stock.Last;
            if (qty < 1)
            {
                qty = 1;
            }
            long all = rule.Shares > 0 ? rule.Shares : qty;   // what a sale is of; a rule saved before it kept its shares holds a trade's worth
            // Every kind asks for its sale first: with more than one trade open it may want to sell and to buy on the same day.
            switch (rule.Kind)
            {
                case RuleKind.Dip:
                    MarketIndicators.Rsi(work.Closes, n, 14, work.A);
                    if (double.IsNaN(work.A[n - 1]))
                    {
                        return 0;
                    }
                    if (held && work.A[n - 1] > 70.0)
                    {
                        return -all;
                    }
                    return room && work.A[n - 1] < rule.Level ? qty : 0;
                case RuleKind.Rider:
                    if (n < 50)
                    {
                        return 0;
                    }
                    MarketIndicators.Sma(work.Closes, n, 20, work.A);
                    MarketIndicators.Sma(work.Closes, n, 50, work.B);
                    if (double.IsNaN(work.A[n - 1]) || double.IsNaN(work.B[n - 1]))
                    {
                        return 0;
                    }
                    bool up = work.A[n - 1] > work.B[n - 1];
                    if (held && !up)
                    {
                        return -all;
                    }
                    return room && up ? qty : 0;
                case RuleKind.Dividend:
                    if (held && stock.DpsCents <= 0)
                    {
                        return -all;
                    }
                    return room && stock.DpsCents > 0 ? qty : 0;
                case RuleKind.Rebalance:
                    if (held && Gain(rule, stock) >= rule.GainBp)
                    {
                        return -all;
                    }
                    return room && rule.Cash > 0 ? qty : 0;
                case RuleKind.Grid:
                    if (held && stock.Last > rule.Level + rule.Level * (long)rule.GainBp / 10000)
                    {
                        return -all;
                    }
                    return room && stock.Last < rule.Level ? qty : 0;
                case RuleKind.Earnings:
                    int eps = stock.Results.Count > 0 ? stock.Results[stock.Results.Count - 1].Eps : 0;
                    if (held && eps < 0)
                    {
                        return -all;
                    }
                    return room && eps > 0 ? qty : 0;
                case RuleKind.StopGuard:
                    return held && stock.Last * 10000L < rule.Level * (10000L - rule.StopBp) ? -all : 0;
                default:
                    if (n < 2)
                    {
                        return 0;
                    }
                    long prev = (long)work.Closes[n - 1];   // the rule is stepped at the open, before today's candle is written: the last one is yesterday's
                    long gap = prev > 0 ? (prev - stock.Open) * 10000L / prev : 0L;
                    if (held && Gain(rule, stock) >= rule.GainBp)
                    {
                        return -all;
                    }
                    return room && gap >= rule.Level ? qty : 0;
            }
        }

        /// <summary>
        /// The gain on what a rule holds, in basis points: the price against what each share cost it on average. From the shares and the cost
        /// the rule keeps, which stay true after a gain, a loss or a purchase smaller than a trade; the budget less the cash says it only
        /// for a rule that has made no sale.
        /// </summary>
        public static int Gain(RuleBot rule, Stock stock)
        {
            if (stock.Last <= 0)
            {
                return 0;
            }
            long cost;
            if (rule.Shares > 0)
            {
                cost = rule.Cost * 100L / rule.Shares;
            }
            else
            {
                if (rule.PerTrade <= 0 || rule.Cash >= rule.Budget)
                {
                    return 0;
                }
                cost = (rule.Budget - rule.Cash) * 100L / rule.PerTrade;   // a rule saved before it kept its shares: what it holds is what it spent of its budget
            }
            if (cost <= 0)
            {
                return 0;
            }
            return (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (stock.Last - cost) * 10000L / cost));
        }

        /// <summary>
        /// A rule of the player's counts as its own the shares it bought, which lie in the player's one holding. Those sold by hand since, or paid out with a company that left, are the rule's no
        /// more: what they cost is free in its budget again, and the fall of its worth that comes of it is none of the rule's. Asked once a day before it trades; a few comparisons.
        /// </summary>
        public static void Follow(RuleBot rule, Stock stock, long holding)
        {
            long before = Worth(rule, stock);
            if (rule.Shares > holding)
            {
                long cost = rule.Cost * holding / rule.Shares;
                rule.OpenTrades = (int)((rule.OpenTrades * holding + rule.Shares - 1L) / rule.Shares);   // rounded up: what is left of a trade is still one
                rule.Cash += rule.Cost - cost;
                rule.Cost = cost;
                rule.Shares = holding;
            }
            else if (rule.Shares <= 0 && holding <= 0 && rule.OpenTrades > 0)
            {
                rule.OpenTrades = 0;   // a rule saved before it kept its shares, and nothing of the company held
                rule.Cash = Math.Max(rule.Cash, rule.Budget);
            }
            if (rule.Shares > 0 && rule.OpenTrades <= 0)
            {
                rule.OpenTrades = 1;   // shares left over from a sale of fewer than it held: it has them to sell before it buys again
            }
            if (rule.Peak > 0)
            {
                rule.Peak = Math.Max(1L, rule.Peak - Math.Max(0L, before - Worth(rule, stock)));
            }
        }

        /// <summary>
        /// One pass at the open of a session. A player's order is placed through <paramref name="place"/>. A rival's
        /// is the same rule and a print, and never the player's book.
        /// </summary>
        public static void Step(MarketState state, int day, int phase, PlaceRule place, MarketBots.Work work)
        {
            if (state == null || phase < MarketCatalogue.PhaseOpen || phase >= MarketCatalogue.PhaseClose)
            {
                return;
            }
            Turn(state, day);   // the day's figures are of this day, whatever turned (a replay, a load) before it
            for (int i = 0; i < state.Rules.Count; i++)
            {
                RuleBot rule = state.Rules[i];
                if (rule.LastDay == day)
                {
                    continue;   // once a day, so a replay of the step does not deal twice
                }
                Stock stock = state.Stock(rule.StockId);
                bool guard = rule.Kind == RuleKind.StopGuard && rule.Owner == 0;
                long holding = rule.Owner == 0 ? Math.Max(0L, state.Held(rule.StockId)) : 0L;
                if (guard)
                {
                    rule.OpenTrades = holding > 0 ? Math.Max(1, rule.OpenTrades) : 0;   // it guards what is held: it never buys, so a trade count would stay empty
                }
                else if (rule.Owner == 0)
                {
                    Follow(rule, stock, holding);
                }
                long intent = Intent(rule, stock, work);
                if (intent == 0)
                {
                    continue;
                }
                bool buy = intent > 0;
                long qty = buy ? intent : -intent;
                if (!buy && rule.Owner == 0)
                {
                    // A stop sells the whole holding, any other rule what it bought: never shares that are not there, which a margin account would sell short.
                    qty = guard ? holding : Math.Min(qty, holding);
                }
                int limit = 0;
                if (rule.Type == OrderType.Limit)
                {
                    Quote quote = MarketTrading.QuoteOf(state, stock, state.Phase);
                    limit = buy ? (int)Math.Min(int.MaxValue, (quote.Ask * (10000L + LimitSlipBp) + 9999L) / 10000L) : (int)Math.Max(1L, quote.Bid * (10000L - LimitSlipBp) / 10000L);
                }
                int price = stock.Last;
                Position held = rule.Owner == 0 && !buy ? state.Position(stock.Id) : null;
                // What a stop sells from, as it stood before the order filled.
                long heldShares = held != null && held.Shares > 0 ? held.Shares : 0L;
                long heldCost = held != null && held.Shares > 0 ? held.Cost : 0L;
                if (rule.Owner == 0)
                {
                    if (place == null)
                    {
                        continue;
                    }
                    long value = 0L;
                    long filled = place(rule, stock.Id, buy, qty, limit, rule.Type, out value);
                    if (filled <= 0)
                    {
                        rule.LastDay = day;   // it tried today: a refused or unmet order is not tried again at every step
                        continue;
                    }
                    qty = Math.Min(qty, filled);   // what it holds and has spent follow what really filled
                    price = value > 0 ? (int)Math.Min(int.MaxValue, (value * 100L + qty / 2) / qty) : stock.Last;
                }
                else
                {
                    long value = qty * stock.Last / 100L;
                    if (buy && value > rule.Cash)
                    {
                        continue;
                    }
                    state.Names.Note(new TradePrint
                    {
                        StockId = stock.Id,
                        Side = buy ? TradeSide.Buy : TradeSide.Sell,
                        Size = qty,
                        PriceCents = stock.Last,
                        Day = day,
                        Phase = phase,
                        Who = TradeWho.Rival,
                        WhoId = rule.Who
                    });
                    rule.Cash += buy ? -value : value;
                }
                // A sale of all it holds closes every trade it had open; of a part (an order is not for more than a day's fifth) none yet: the rest goes on the next days its rule says so.
                bool done = !buy && qty >= (guard ? holding : rule.Shares);
                if (rule.Reinvest && done)
                {
                    rule.Budget = rule.Cash;   // the player's rule and a rival's alike: the budget follows the cash, gains in it
                }
                rule.LastDay = day;
                if (rule.Tell)
                {
                    rule.ToldStock = stock.Id;
                }
                Fill(rule, buy, qty, price, day, heldShares, heldCost, done ? Math.Max(1, rule.OpenTrades) : 0);
                rule.OpenTrades = buy ? rule.OpenTrades + 1 : done ? 0 : rule.OpenTrades;
            }
        }

        /// <summary>
        /// A trade of a rule booked: a purchase adds to what it holds and what that cost; a sale's gain is what it brought less its part of
        /// the cost, so a purchase is never a loss and a sale of the same shares at the same price is none. Shares it did not buy itself (a
        /// stop guard sells the player's holding) take their cost from <paramref name="otherShares"/> and <paramref name="otherCost"/>; with none
        /// known, the gain on them is nothing. The price is the one the rule saw, so a fee is not in it. <paramref name="closes"/> is how many of
        /// its trades a sale closes, none for a part of them.
        /// </summary>
        public static void Fill(RuleBot rule, bool buy, long qty, int priceCents, int day, long otherShares = 0, long otherCost = 0, int closes = 1)
        {
            Turn(rule, day);
            long value = qty * priceCents / 100L;
            if (buy)
            {
                rule.Shares += qty;
                rule.Cost += value;
                return;
            }
            long own = Math.Min(qty, Math.Max(0L, rule.Shares));
            long ownCost = own > 0 ? rule.Cost * own / rule.Shares : 0L;
            long basis = ownCost;
            long rest = qty - own;
            if (rest > 0)
            {
                long used = Math.Min(rest, Math.Max(0L, otherShares));
                basis += used > 0 ? otherCost * used / otherShares : 0L;
                basis += (rest - used) * priceCents / 100L;   // no cost known: no gain, no loss
            }
            if (own > 0)
            {
                rule.Shares -= own;
                rule.Cost -= ownCost;
                if (rule.Shares <= 0)
                {
                    rule.Shares = 0;
                    rule.Cost = 0;
                }
            }
            if (qty > 0 && rule.Closed < int.MaxValue - closes)
            {
                rule.Closed += closes;
            }
            long gain = value - basis;
            rule.DayGain += gain;
            rule.WeekGain += gain;
        }

        /// <summary>
        /// The day turn: today's gain is nothing again, and this week's on the first day of a week. Called for every day the market moves
        /// on and at the open of a session, so a Saturday does not read Friday's gain as today's; a day gone back to changes nothing.
        /// </summary>
        public static void Turn(RuleBot rule, int day)
        {
            if (day <= rule.FigDay)
            {
                return;
            }
            rule.DayGain = 0;
            if (MarketCatalogue.WeekOf(day) != MarketCatalogue.WeekOf(rule.FigDay))
            {
                rule.WeekGain = 0;
            }
            rule.FigDay = day;
        }

        /// <summary>What a rule's cash and its holding are worth at the stock's last price.</summary>
        public static long Worth(RuleBot rule, Stock stock)
        {
            long held = stock != null && rule.Shares > 0 ? rule.Shares * stock.Last / 100L : 0L;
            return Math.Max(0L, rule.Cash) + held;
        }

        /// <summary>
        /// A rule's worth marked at a close: a new peak, or the fall from the peak if it is deeper than any before. The peak starts at the budget
        /// so a rule that buys at the open and loses by the close still shows the fall.
        /// </summary>
        public static void Mark(RuleBot rule, Stock stock)
        {
            if (rule == null || stock == null || stock.Last <= 0)
            {
                return;
            }
            long worth = Worth(rule, stock);
            if (rule.Peak <= 0)
            {
                rule.Peak = Math.Max(rule.Budget, worth);
            }
            if (worth > rule.Peak)
            {
                rule.Peak = worth;
            }
            else if (rule.Peak > 0)
            {
                rule.DrawdownBp = Math.Max(rule.DrawdownBp, (int)Math.Min(10000L, (rule.Peak - worth) * 10000L / rule.Peak));
            }
        }

        /// <summary>Every rule marked at the close.</summary>
        public static void Close(MarketState state)
        {
            for (int i = 0; state != null && i < state.Rules.Count; i++)
            {
                RuleBot rule = state.Rules[i];
                Mark(rule, state.Stock(rule.StockId));
            }
        }

        /// <summary>The rule kinds' texts, by kind.</summary>
        public static readonly string[] NameKeys =
        {
            "reallife_stk_rule_dip", "reallife_stk_rule_rider", "reallife_stk_rule_div", "reallife_stk_rule_rebalance",
            "reallife_stk_rule_grid", "reallife_stk_rule_earn", "reallife_stk_rule_stop", "reallife_stk_rule_gap"
        };

        /// <summary>Every rule's figures turned to the day.</summary>
        public static void Turn(MarketState state, int day)
        {
            for (int i = 0; state != null && i < state.Rules.Count; i++)
            {
                Turn(state.Rules[i], day);
            }
        }

        /// <summary>A rule's gain of the day asked for: nothing when it was counted for another.</summary>
        public static long DayOf(RuleBot rule, int day) => rule.FigDay == day ? rule.DayGain : 0L;

        /// <summary>A rule's gain of the week the day is in: nothing when it was counted for another week.</summary>
        public static long WeekOf(RuleBot rule, int day) => MarketCatalogue.WeekOf(rule.FigDay) == MarketCatalogue.WeekOf(day) ? rule.WeekGain : 0L;

        /// <summary>How many of the save's rules are the player's.</summary>
        public static int PlayerCount(MarketState state)
        {
            int n = 0;
            for (int i = 0; state != null && i < state.Rules.Count; i++)
            {
                n += state.Rules[i].Owner == 0 ? 1 : 0;
            }
            return n;
        }

        /// <summary>
        /// A rule of the player's, written on a listed company with its budget: null when the company is not listed, the budget is
        /// under nothing, or the player runs as many as they may. Its id is one past the largest, so a removed rule's is not reused.
        /// </summary>
        public static RuleBot NewRule(MarketState state, RuleKind kind, int stockId, int level, int gainBp, OrderType type, long budget, long perTrade, int stopBp,
            bool openOnly, bool reinvest, bool tell, int maxOpen)
        {
            Stock stock = state != null ? state.Stock(stockId) : null;
            if (stock == null || !stock.Listed || stock.Own != null || budget <= 0 || PlayerCount(state) >= PlayerMost || state.Rules.Count >= Most)
            {
                return null;
            }
            int id = 0;
            for (int i = 0; i < state.Rules.Count; i++)
            {
                id = Math.Max(id, state.Rules[i].Id);
            }
            var rule = new RuleBot
            {
                Id = id + 1, Kind = kind, Owner = 0, StockId = stockId, Level = level, GainBp = gainBp, Type = type, Budget = budget, Cash = budget,
                PerTrade = Math.Max(1L, perTrade), StopBp = stopBp, OpenOnly = openOnly, Reinvest = reinvest, Tell = tell, MaxOpen = Math.Max(1, maxOpen), Status = RuleStatus.Running
            };
            state.Rules.Add(rule);
            return rule;
        }

        /// <summary>A rule of the player's taken away; a rival's is never touched.</summary>
        public static bool Remove(MarketState state, int index)
        {
            if (state == null || index < 0 || index >= state.Rules.Count || state.Rules[index].Owner != 0)
            {
                return false;
            }
            state.Rules.RemoveAt(index);
            return true;
        }

        /// <summary>A rival rule's level in the unit its kind reads: an RSI for a dip, a gap in basis points for a gap, else the price in cents.</summary>
        private static int SeedLevel(RuleKind kind, Stock stock)
        {
            switch (kind)
            {
                case RuleKind.Dip: return DipLevel;
                case RuleKind.Gap: return 200;   // 2%, as the sheet starts a gap rule
                default: return stock.Last;
            }
        }

        /// <summary>One rule for each rival template, on a listed company, seeded from the catalogue. Once, when the list is empty.</summary>
        public static void SeedRivals(MarketState state)
        {
            if (state == null || state.Rules.Count > 0 || state.Stocks.Count == 0)
            {
                return;
            }
            int n = MarketCatalogue.RivalTemplates.Length;
            for (int i = 0; i < n && state.Rules.Count < Most; i++)
            {
                Stock stock = null;
                for (int s = 0; s < state.Stocks.Count; s++)
                {
                    Stock k = state.Stocks[(s + i) % state.Stocks.Count];
                    if (k.Listed && k.Own == null)
                    {
                        stock = k;
                        break;
                    }
                }
                if (stock == null)
                {
                    return;
                }
                long budget = Math.Max(1000L, stock.Last * 20L);
                state.Rules.Add(new RuleBot
                {
                    Id = i + 1,
                    Kind = (RuleKind)(i % 8),
                    Owner = 1,
                    Who = i,
                    StockId = stock.Id,
                    Level = SeedLevel((RuleKind)(i % 8), stock),
                    Budget = budget,
                    Cash = budget,
                    PerTrade = 10,
                    Status = RuleStatus.Running
                });
            }
        }
    }
}
