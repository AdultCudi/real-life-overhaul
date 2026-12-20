using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Markets
{
    /// <summary>Whether a company's shares can be traded. Saved as a number.</summary>
    public enum StockStatus { Listed = 0, Gone = 2 }

    /// <summary>Why a company left the market. Saved as a number.</summary>
    public enum GoneReason { None = 0, Failed = 1, TakenOver = 2, Delisted = 3 }

    /// <summary>One candle of a stretch of trading: prices in cents (an index in hundredths of a point), from the game day it began.</summary>
    public struct Candle
    {
        public int Day;
        public int O, H, L, C;
        public long V;

        public Candle(int day, int o, int h, int l, int c, long v)
        {
            Day = day;
            O = o;
            H = h;
            L = l;
            C = c;
            V = v;
        }

        public bool Empty => C <= 0;

        /// <summary>This candle followed by the next: first open, highest high, lowest low, last close, volumes added.</summary>
        public Candle Then(in Candle next)
        {
            if (Empty)
            {
                return next;
            }
            if (next.Empty)
            {
                return this;
            }
            return new Candle(Day, O, Math.Max(H, next.H), Math.Min(L, next.L), next.C, V + next.V);
        }
    }

    /// <summary>A quarter's results as the company gave them out.</summary>
    public struct QuarterResult
    {
        public int Quarter;          // counted from the start of the game
        public int Day;              // the day they were given out
        public long RevenueK;        // turnover in the quarter, thousands
        public long ProfitK;         // profit after tax in the quarter, thousands
        public int Eps;              // earnings a share in the quarter, hundredths of a cent
        public int Consensus;        // what the market expected, hundredths of a cent
        public int DpsCents;         // the dividend declared with them, a share
    }

    /// <summary>
    /// One listed company as it stands: price, business, results, dividends and history. ln price = LogFair + Mis, where
    /// LogFair is the business's worth with its outlook and Mis today's moves on top of the mood. At each close a move's
    /// news part goes into Outlook, which the figures bear out over years, and its mood part into Sent, which fades.
    /// </summary>
    public sealed class Stock
    {
        public int Id;
        public CompanyDef Def;
        public string Name = string.Empty;
        public string Ticker = string.Empty;
        public MarketSector Sector;
        public MarketSize Size;
        public string RivalId;                   // the game's id of the rival whose holding it is; else null

        public StockStatus Status;
        public int ListedDay;
        public int GoneDay;
        public GoneReason Reason;
        public int GoneCents;                    // what each share was paid out at when it left; 0 nothing

        public double LogFair;                   // ln of what the market thinks a share is worth, in money
        public double Mis;                       // ln of the price less LogFair: today's moves so far and the mood
        public double Sent;                      // the market's mood about it (ln), which fades
        public double Outlook;                   // what the market expects of the business beyond its figures (ln)
        public long Shares;                      // in issue
        public double Impact;                    // the player's recent trading in it, in shares, fading
        public double Flow;                      // ...and its side: the shares bought less the shares sold, fading with it
        public int PrevClose, Open, High, Low, Last;   // cents; PrevClose is what today's move is from (MarketLife.DayBases)
        public long DayVolume;

        public double Rev;                      // turnover a year, in money at today's prices
        public double Margin;                   // operating profit on turnover
        public double Growth;                   // real growth a year as things stand
        public double MarginShift;               // its usual margin has moved by this for good
        public double MarginTarget, GrowthTarget;   // the city's part at the last open, kept apart from its own swings
        public double Debt;                      // in money
        public double DebtRate;                  // what the debt costs a year
        public double Equity;                    // book value, in money
        public double Distress;                  // 0 to 1: how near it is to failing
        public double Competition;               // the share of its turnover the player's businesses in its trade take

        // This quarter so far, and the quarter waiting for its results
        public int Quarter = -1;
        public double QRev, QNi;                 // turnover and profit after tax so far
        public int PendingQuarter = -1;
        public double PendingRev, PendingNi;
        public int ResultsDay;                   // when the pending quarter's results come out; 0 none
        public readonly List<QuarterResult> Results = new List<QuarterResult>(MarketCatalogue.QuartersKept + 1);

        public int DpsCents;                     // the last quarterly dividend declared, a share
        public int DeclaredCents;                // a dividend declared and not yet paid
        public int RecordDay;                    // holders at the close of this day are paid it
        public int PayDay;                       // ...on this day
        public bool ExDone;                      // the price has already dropped by it
        public int LastExDay;                    // the day the last dividend left the price

        public double Adv;                       // shares traded on an ordinary day
        public int SplitDay, SplitRatio;         // a split announced, effective at the open of that day
        public int BidDay, BidEndDay, BidCents;  // a takeover bid: made, completes on, at; whether it completes is drawn on that day
        public int BidderId;                     // the listed company that bids, or 0 for a private buyer
        public double BidFail = -1.0;            // the chance the bid falls through where it is not the market's flat one (a merger's vote); not saved: set before every pricing
        public int ResultsBoostDay;              // its own moves are larger on this day (its results)
        public int LowDays;                      // market days running it has closed under PennyCents
        public int SizeQuarter = -1;             // the quarter its segment was last reviewed in (MarketSegments); -1 never: it has the catalogue's
        public int SizeDay;                      // the day its segment last changed (0 never)

        public readonly Candle[] Bars = new Candle[MarketCatalogue.IntradayBars];   // today's, one a step
        public int BarCount;
        public readonly Candle[] LastBars = new Candle[MarketCatalogue.IntradayBars];  // the session before today's
        public int LastBarCount;
        public int LastBarsDay;
        public readonly List<Candle> Daily = new List<Candle>(MarketCatalogue.DailyKept + 1);
        public readonly List<Candle> Monthly = new List<Candle>(16);

        /// <summary>A player's own company, listed: its founder, reserve and board. Null for every city company.</summary>
        public OwnListing Own;

        public bool Listed => Status == StockStatus.Listed;

        /// <summary>The middle price, in money.</summary>
        public double Mid => Math.Exp(LogFair + Mis);

        /// <summary>The middle price in whole cents, one at least.</summary>
        public int MidCents => Math.Max(1, (int)Math.Round(Mid * 100.0));

        /// <summary>All its shares at the last price, in money.</summary>
        public double MarketValue => Shares * (Last > 0 ? Last : MidCents) / 100.0;
    }

    /// <summary>
    /// Shares of the player's that cannot be sold before a day: those a firm's buyer paid part of the price in, for the lock-up its terms stated. Saved in the desk's part of the
    /// market's line, so an older reader never sees it. Game-free.
    /// </summary>
    public sealed class ShareLock
    {
        public int StockId;
        public long Shares;
        public int UntilDay;      // the first day they may be sold
    }

    /// <summary>The player's shares in one company. Shares under nothing are shares sold short (a margin account only).</summary>
    public sealed class Position
    {
        public int StockId;
        public long Shares;
        public long Cost;            // commission included; for a short, what selling brought less commission
        public long Dividends;       // received; for a short, paid
        public long Realised;        // gains and losses taken so far
        public bool Test;
        public int OpenedDay;
        public int Reinvest;         // per cent of each dividend after tax put back at the next open; 0 none
    }

    /// <summary>Whether an order buys or sells. Saved as a number.</summary>
    public enum OrderSide { Buy = 0, Sell = 1 }

    /// <summary>What price an order fills at. Saved as a number.</summary>
    public enum OrderType { Market = 0, Limit = 1, Stop = 2 }

    /// <summary>How long an order stands. Saved as a number; UntilDone is a worked order's and never in the save.</summary>
    public enum OrderLife { Day = 0, UntilCancelled = 1, UntilDone = 2 }

    /// <summary>Where an order stands. Saved as a number.</summary>
    public enum OrderState { Open = 0, Filled = 1, Cancelled = 2, Expired = 3, Refused = 4 }

    /// <summary>Why an order was refused or stopped. Saved as a number; each has a sentence (MarketText).</summary>
    public enum OrderWhy
    {
        None = 0, Closed, Held, Behind, NoShares, NoMoney, TooLarge, HoldingLimit, NotListed, NoBorrow, NoMargin, BelowMargin, BadPrice, TooMany,
        Halted, Expired, Cancelled, CompanyGone, Forced,
        NothingHeld,    // a stop loss or a take profit with nothing (left) to close
        StopSide,       // a stop loss on the wrong side of the price
        ProfitSide,     // a take profit on the wrong side: to sell it is over the bid, to buy back under the offer
        Switched,       // worked orders or dividends put back switched off in the options
        Locked,         // shares paid in a sale are locked up: a sale of them waits for the lock-up's last day
        Count
    }

        /// <summary>An order to buy or sell; prices in cents.</summary>
    public sealed class Order
    {
        public int Id;
        public int StockId;
        public OrderSide Side;
        public OrderType Type;
        public OrderLife Life;
        public long Qty;
        public long Filled;
        public long FilledValue;     // money paid or received for what is filled, before commission
        public int LimitCents;
        public int StopCents;
        public int PlacedDay, PlacedPhase;
        public int ExpireDay;        // the last day it stands
        public OrderState State;
        public OrderWhy Why;
        public bool Triggered;       // a stop has been reached and is now an order at the market
        public bool Test;
        public bool Forced;          // the broker's own order (a margin call)
        public bool Closing;         // a stop loss or take profit: only closes what is held, holds nothing back

        // A worked order (MarketEngine.Invest.cs) fills a slice of each step's trading until done; its life is UntilDone. A
        // payout put back (Back) buys at the next open with its Budget.
        public bool Worked;
        public bool Back;
        public long Budget;          // a payout put back: the money it buys with
        public int EndDay;           // the day a worked order stopped; kept for the app ten days
        public int DayOf;            // a worked order: the last day it filled a slice...
        public long DayQty, DayValue;    // ...and the shares and money of that day's slices (the day's notification at the close)
        public int SlicePct;         // never saved: that day's largest slice against its step's trading, per cent
        public long StepQty;         // never saved: what a limit filled in this step, so all the player's limits on a side share one part of its trading
        // A worked order on a cash account settles once a day: a purchase parks a day's money at its first slice and gives
        // back the rest at the close, a sale's takings wait here until the close. Both stay the player's (BrokerWallet).
        public long Parked;          // money parked for today's slices of a purchase, whole units
        public long Due;             // takings of today's slices of a sale after the commission, whole units
        public int ParkedDay;        // the market day its money was parked; 0 none yet

        public long Left => Qty - Filled;
        public bool IsOpen => State == OrderState.Open;
    }

    /// <summary>
    /// What a line of the account's history is. BotAdded and BotTaken (capital given to or taken from a running bot, no money
    /// moving) are saved as a deposit and a withdrawal with a mark, so an older reader takes them as those.
    /// </summary>
    public enum TradeKind { Bought = 0, Sold = 1, Dividend = 2, DividendPaid = 3, Payout = 4, Interest = 5, BorrowFee = 6, Deposit = 7, Withdrawal = 8, Shortfall = 9, BotAdded = 10, BotTaken = 11 }

    /// <summary>One line of the account's history.</summary>
    public sealed class Trade
    {
        public int Day, Phase;
        public int StockId;
        public TradeKind Kind;
        public long Qty;
        public int PriceCents;
        public long Value;           // money in (more than nothing) or out, before commission
        public long Fee;
        public bool Test;
        public int Bot;              // a trading bot's firm (MarketBots); 0 the player's own
        public int Order;            // a worked order's id: a day's slices on one line; 0 any other
        public bool Back;            // bought with a dividend put back
    }

    /// <summary>The player's account with the broker.</summary>
    public sealed class Account
    {
        public bool Margin;          // a margin account: may borrow and sell short
        public long Cash;            // a margin account's own money (under nothing: borrowed)
        public int CallDay;          // a margin call to be met by the close of this day; 0 none
        public long CallAmount;
        public long Commission, Interest, BorrowFees, Dividends, DividendsPaid, Realised, Payouts;
        public int OpenedDay;
    }

    /// <summary>What the city was like on a market day, as the market reads it; kept on the tape so a replayed day is the day played.</summary>
    public struct MarketEnv
    {
        public const int SupplyKinds = 6, LeverCount = 13, TradesMost = 12;

        public int Cycle;            // boom 0, steady 1, slowdown 2, recession 3
        public int RateBp;           // the bank rate, a year
        public int RateNextBp;       // the next decision as prices and the bank's rule read it
        public int InflationBp;      // a year
        public int PriceLevel;       // tenths of a point (1000 at the start)
        public int DistrictIncome;   // the districts' mean income, tenths of a point (1000 ordinary)
        public int[] Supply;         // each kind of goods' price factor, thousandths
        public int Levers;           // the council's policies: a base-3 digit each, 0 relaxed, 1 as was, 2 tightened
        public int Campaign;         // an election campaign is on
        public int Elections;        // elections counted so far
        public int Sky;              // 0 fair, 1 rain, 2 a storm
        public int Spell;            // 0 none, 1 a heat wave, 2 a cold snap, 3 ice
        public int Event;            // the street event on, as the city's economy counts them; 0 none
        public int Crimes, BreakIns, Fires, Accidents;   // reported yesterday
        public int Trades;           // how many of the next two are given
        public int[] TradeOf;        // the player's businesses' trades (MarketInputs.Trades)...
        public int[] TradeSales;     // ...and their takings yesterday, in money
        public int RivalMood;        // the game's rivals: their income against a month ago, per cent (100 the same)

        // The player's own listed company, from the game's daily statements: the days counted (OwnDays from OwnFrom), their
        // takings and profit, the Standing (-1 not known), the papers (tenths of a point), a scandal and loan debt.
        public int OwnFrom, OwnDays;
        public long OwnRev, OwnProfit;
        public int OwnStanding;
        public int OwnPress;
        public int OwnScandal;
        public long OwnDebt;

        // The player's firms that listed on their own (ListingFirm): the days counted (FirmDays from FirmFrom) and, for each firm's stock, its takings, profit and
        // debt over them, from the game's statements at the firm's address. Written after the columns above on the tape, so an older reader stops before them.
        public const int FirmsMost = 8;
        public int Firms, FirmFrom, FirmDays;
        public int[] FirmStock;
        public long[] FirmRev, FirmProfit, FirmDebt;

        public static MarketEnv Quiet()
        {
            return new MarketEnv
            {
                Cycle = 1, RateBp = 300, InflationBp = 200, PriceLevel = 1000, DistrictIncome = 1000, Supply = new[] { 1000, 1000, 1000, 1000, 1000, 1000 }, Levers = Packed(null),
                TradeOf = new int[TradesMost], TradeSales = new int[TradesMost], RivalMood = 100, OwnStanding = -1
            };
        }

        /// <summary>
        /// The player's own companies of the day (every column from <see cref="OwnFrom"/> on) taken from another look at it, the city left as it is. True when any of them was different.
        /// </summary>
        public bool TakeOwn(in MarketEnv now)
        {
            bool same = OwnFrom == now.OwnFrom && OwnDays == now.OwnDays && OwnRev == now.OwnRev && OwnProfit == now.OwnProfit && OwnStanding == now.OwnStanding && OwnPress == now.OwnPress
                        && OwnScandal == now.OwnScandal && OwnDebt == now.OwnDebt && Firms == now.Firms && FirmFrom == now.FirmFrom && FirmDays == now.FirmDays;
            for (int i = 0; same && i < Firms; i++)
            {
                same = FirmStock[i] == now.FirmStock[i] && FirmRev[i] == now.FirmRev[i] && FirmProfit[i] == now.FirmProfit[i] && FirmDebt[i] == now.FirmDebt[i];
            }
            OwnFrom = now.OwnFrom;
            OwnDays = now.OwnDays;
            OwnRev = now.OwnRev;
            OwnProfit = now.OwnProfit;
            OwnStanding = now.OwnStanding;
            OwnPress = now.OwnPress;
            OwnScandal = now.OwnScandal;
            OwnDebt = now.OwnDebt;
            Firms = now.Firms;
            FirmFrom = now.FirmFrom;
            FirmDays = now.FirmDays;
            FirmStock = now.FirmStock;
            FirmRev = now.FirmRev;
            FirmProfit = now.FirmProfit;
            FirmDebt = now.FirmDebt;
            return !same;
        }

        /// <summary>Lever positions (-1, 0, 1 each; null all 0) packed as base-3 digits.</summary>
        public static int Packed(int[] positions)
        {
            int packed = 0;
            for (int i = LeverCount - 1; i >= 0; i--)
            {
                int p = positions != null && i < positions.Length ? positions[i] : 0;
                packed = packed * 3 + (p < 0 ? 0 : p > 0 ? 2 : 1);
            }
            return packed;
        }

        public int Lever(int lever)
        {
            int packed = Levers;
            for (int i = 0; i < lever; i++)
            {
                packed /= 3;
            }
            return packed % 3 - 1;
        }
    }

    /// <summary>Something during a day the market answers at once (a fire, a crime, a policy changed). Kept on the tape.</summary>
    public struct MarketEvent
    {
        public int Day, Phase;
        public int Kind;             // MarketInputs.Event...
        public int A, B;

        /// <summary>
        /// The books of the player's own company, which nobody asks the market for: a business of it sold, the year's audit. They belong to the run they happened in, and their money or their fee
        /// is booked outside the market, so a load neither plays the other run's again (<see cref="MarketTape.ForgetBooks"/>) nor drops this run's that wait.
        /// </summary>
        public bool Books => Kind == MarketInputs.EventOwn + (int)OwnAction.Proceeds || Kind == MarketInputs.EventOwn + (int)OwnAction.Audit;
    }

    /// <summary>A dividend owed to the player, or by them on a short: worked out at the close of its record day.</summary>
    public struct DividendDue
    {
        public int StockId;
        public long Cents;           // shares at the record day times the dividend; negative: owed
        public int PayDay;
        public bool Test;
        public int Bot;              // a trading bot's firm: paid to the player and into the bot; 0 the player's own
    }

    /// <summary>What kind of piece the market has for the paper or a notification. Saved as a number.</summary>
    public enum MarketNewsKind
    {
        Close = 0,          // the day's close: A the index in hundredths, B its change in bp
        Mover = 1,          // a company that moved most: Stock, A the change in bp
        Results = 2,        // results: Stock, A eps (hundredths of a cent), B consensus, C the price move in bp
        Dividend = 3,       // a dividend declared: Stock, A cents a share, B record day, C pay day
        Listing = 4,        // a company comes to the market: Stock, A the price in cents, B the day
        Failure = 5,        // a company fails: Stock, A cents a share paid out
        Bid = 6,            // a takeover bid: Stock, A cents a share, B the day it completes, C the bidder (0 private)
        BidDone = 7,        // a takeover completed: Stock, A cents a share
        BidFailed = 8,      // a takeover fell through: Stock
        Split = 9,          // a split announced: Stock, A the ratio, B the day
        Crash = 10,         // the market fell hard: A the change in bp
        Sector = 11,        // a sector moved most: A the sector, B the change in bp
        Rate = 12,          // the market answered the bank rate: A the move in bp, B the index change
        Mania = 13,         // a sector craze: A the sector, B 1 begun, 2 burst
        Crisis = 14,        // Stock, A the change to its worth in bp; the price follows at the open
        Windfall = 15,      // a company's windfall: Stock, A the same
        Delisted = 16,      // shares that traded under a unit for weeks leave the market: Stock, A cents a share paid out
        // A player's own company:
        OwnPriced = 17,     // Stock its coming id, A the price in cents, B its first day, C the share offered in bp
        OwnPulled = 18,     // its listing called off: A the price the book came to, B the least the player would take
        OwnDeal = 19,       // its founder bought or sold: Stock, A shares (under nothing: sold), B the price in cents
        OwnBuyBack = 20,    // it bought back shares: Stock, A shares, B the price in cents
        OwnIssue = 21,      // it sold new shares: Stock, A shares, B the price in cents
        OwnMeeting = 22,    // Stock, A what passed (ListingVotes bits), B against the board in bp, C 1 extraordinary
        OwnActivist = 23,   // Stock, A their stake in bp, B the demand, C the meeting's day
        OwnPrivate = 24,    // taken off the market by its founder: Stock, A the price paid a share
        OwnDisgorged = 25,  // the founder paid back a short-swing gain: Stock, A the money
        OwnBidBlocked = 26,   // Stock, A 1 the founder's holding stood in its way, 0 the holders said no
        OwnRefused = 27,    // something the founder asked failed when its moment came: Stock, A the action, B why
        OwnWithdrawn = 28,  // an investor dropped a demand that was met: Stock, A the demand
        OwnAway = 29,       // another player's company left this market: Stock, A cents a share paid out
        OwnAudit = 30,      // its yearly audit found the books wanting: Stock, A what it found (ListingBook bits)
        // This machine's player's own money, never in the city's line nor in the City Ledger:
        Paid = 31,          // a dividend paid to them: Stock, A the money before tax, B the bot's firm (0 their own)
        Builder = 32,       // a builder's news (BuilderMarket): Stock, A the BuilderNewsKind, B the price's move in bp, C the weight
        OwnSector = 33,     // a player's company moved to the sector it earns most in now: Stock, A the sector it was in, B the new one
        Reverse = 34,       // shares to be put together (Extras/SplitRules): Stock, A how many old shares make one new, B the day
        Block = 35,         // a holding that passed a 5% step (Extras/BlockRules): Stock, A the holding in bp, B 1 bought or -1 sold,
                            // C 0 the player or the holding (its stock id) of the tycoon who dealt
        Count
    }

    /// <summary>One piece of market news.</summary>
    public struct MarketNews
    {
        public int Day;
        public MarketNewsKind Kind;
        public int Stock;
        public int A, B, C;
    }

    /// <summary>Everything the market keeps of a save: one line of save data (<see cref="MarketStore"/>) and the tape outside it. Game-free.</summary>
    public sealed class MarketState
    {
        /// <summary>
        /// Lines the market derives on each machine from what it has (why a sector or a company moved, a segment changed: <see cref="DerivedNews"/>). Never saved and never on the
        /// tape or in a session's lines, so an older peer sees the same tape; a load starts with none.
        /// </summary>
        public readonly List<MarketNews> Derived = new List<MarketNews>(32);

        /// <summary>The market's news and the derived lines together, oldest first, into <paramref name="into"/> (cleared): for a page, never per frame.</summary>
        public void NewsAll(List<MarketNews> into)
        {
            into.Clear();
            into.AddRange(News);
            for (int i = 0; i < Derived.Count; i++)
            {
                int at = into.Count;
                while (at > 0 && into[at - 1].Day > Derived[i].Day)
                {
                    at--;
                }
                into.Insert(at, Derived[i]);
            }
        }

        public ulong Id;                         // the playthrough's: the tape's name
        public int CreatedDay;
        public int YearDays = 60;                // the game's year, in days
        public int Day, Phase;                   // the market clock: the day and the phase of it last done
        public int FrontierDay, FrontierPhase;   // the furthest market time played in this playthrough, from the tape
        public int HeldDay, HeldPhase;           // after a load: no order until the clock is past this
        public double Variance = 1.0;            // the market's variance against the ordinary, today
        public double LastShock;                 // yesterday's market shock, for the variance
        public double DayZ, DayVar;              // today's market shock so far, and the share of the day's variance it is for
        public readonly double[] SectorDayZ = new double[(int)MarketSector.Count];
        public readonly double[] SectorVar = new double[(int)MarketSector.Count];
        public readonly double[] SectorShock = new double[(int)MarketSector.Count];
        public readonly int[] ManiaDays = new int[(int)MarketSector.Count];      // a craze: days it has run; 0 none
        public readonly double[] ManiaAdded = new double[(int)MarketSector.Count]; // what it has added so far (ln)
        public double IndexDivisor;              // the index is the market value of every listed company over this
        public bool Weighted;                    // divisors of the float-weighted, capped index; false: an old save, set at its first step
        public int ListingId, ListingDay;        // a listing announced: the company and its first day
        public int NextOrderId = 1;
        public bool CarriedOver;                 // the Ventures market's shares have been brought over
        public int RateSeenBp = -1;              // the bank rate as the market last priced it
        public int ElectionsSeen = -1;
        public MarketEnv Env = MarketEnv.Quiet();

        public readonly List<Stock> Stocks = new List<Stock>(160);
        public readonly List<Position> Positions = new List<Position>(16);
        public readonly List<Order> Orders = new List<Order>(16);
        public const int LocksMost = 24;
        public readonly List<ShareLock> Locks = new List<ShareLock>(2);   // shares the player may not sell yet (a sale of a firm's terms)
        public readonly List<Trade> Trades = new List<Trade>(MarketCatalogue.TradesKept + 1);
        public readonly List<int> Watch = new List<int>(16);
        public readonly Account Account = new Account();
        public readonly List<MarketNews> News = new List<MarketNews>(32);   // the last few days' pieces
        public readonly List<DividendDue> Dues = new List<DividendDue>(8);  // dividends worked out at a record day, to be paid

        // What happened since the market's last moment, heard and put on the tape at its next one: the city's news, what a founder asked for, a business of theirs sold. Saved, as the
        // moment after a close is the next morning's and a save between the two would lose it; never in the city's line, since a host's guests hear it from the tape.
        public readonly List<MarketEvent> Waiting = new List<MarketEvent>(16);
        public readonly List<Bot> Bots = new List<Bot>(4);                  // one a firm
        public readonly BondBook Bonds = new BondBook();                    // never in the city's line
        public readonly List<RawMaterial> Materials = new List<RawMaterial>(64);  // the raw materials exchange, the city's (Derivatives)
        public readonly DerivBook Derivs = new DerivBook();                 // the player's futures and options; never in the city's line
        public int BusinessDay;                 // the last day of the calendar the companies' business has been run for

        // Me is a hash of this machine's player's save, set at every start and never saved: a listed company whose Own.Owner
        // is Me is theirs. Listing is their way to the market (saved, never shared); Following is set while this market
        // follows a Going Public host's, when nothing of the player's own company moves.
        public ulong Me;
        public bool Following;
        public ListingFile Listing = new ListingFile();

        // The city's index and the sector indices: today's bars and the daily history (hundredths of a point).
        public readonly Candle[] IndexBars = new Candle[MarketCatalogue.IntradayBars];
        public int IndexBarCount;
        public readonly Candle[] IndexLastBars = new Candle[MarketCatalogue.IntradayBars];
        public int IndexLastBarCount, IndexLastBarsDay;
        public readonly List<Candle> IndexDaily = new List<Candle>(MarketCatalogue.DailyKept + 1);
        public readonly List<Candle> IndexMonthly = new List<Candle>(16);
        public int IndexOpen, IndexHigh, IndexLow, IndexLast, IndexPrevClose;
        public readonly double[] SectorDivisor = new double[(int)MarketSector.Count];
        public readonly int[] SectorLast = new int[(int)MarketSector.Count];
        public readonly int[] SectorPrevClose = new int[(int)MarketSector.Count];
        public readonly List<int>[] SectorDaily = NewSectorLists();

        // The named tape, the chart the player keeps, and rule bots. The tape has its own save line. The rest sit at the
        // end of this market's line. None of them is in the line a host sends.
        public readonly TradeLog Names = new TradeLog();
        public readonly ChartBook Charts = new ChartBook();
        public readonly List<RuleBot> Rules = new List<RuleBot>(4);

        // The stock market's extras (Markets/Extras): the fund, splits for the charts, the player's push, the rivals' books, the bank's way to the market.
        // A save line of their own; never in the line a host sends.
        public readonly ExtrasState Extras = new ExtrasState();

        private static List<int>[] NewSectorLists()
        {
            var lists = new List<int>[(int)MarketSector.Count];
            for (int i = 0; i < lists.Length; i++)
            {
                lists[i] = new List<int>(MarketCatalogue.DailyKept + 1);
            }
            return lists;
        }

        public Stock Stock(int id)
        {
            for (int i = 0; i < Stocks.Count; i++)
            {
                if (Stocks[i].Id == id)
                {
                    return Stocks[i];
                }
            }
            return null;
        }

        public Position Position(int stockId)
        {
            for (int i = 0; i < Positions.Count; i++)
            {
                if (Positions[i].StockId == stockId)
                {
                    return Positions[i];
                }
            }
            return null;
        }

        public Order Order(int id)
        {
            for (int i = 0; i < Orders.Count; i++)
            {
                if (Orders[i].Id == id)
                {
                    return Orders[i];
                }
            }
            return null;
        }

        public long Held(int stockId)
        {
            Position p = Position(stockId);
            return p != null ? p.Shares : 0L;
        }

        public bool Watching(int stockId)
        {
            return Watch.Contains(stockId);
        }

        /// <summary>The market time as one number that only grows: day and phase.</summary>
        public static long Time(int day, int phase)
        {
            return (long)day * 100 + phase;
        }

        public long Now => Time(Day, Phase);

        public long Frontier => Time(FrontierDay, FrontierPhase);

        /// <summary>True from a market day's open to its close.</summary>
        public bool InSession => MarketCatalogue.TradingDay(Day) && Phase >= MarketCatalogue.PhaseOpen && Phase < MarketCatalogue.PhaseClose;
    }
}
