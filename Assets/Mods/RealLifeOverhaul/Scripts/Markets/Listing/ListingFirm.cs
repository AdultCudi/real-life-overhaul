using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Markets
{
    /// <summary>Why a firm or a startup could not be put on the market now.</summary>
    public enum FirmWhy
    {
        None = 0,
        Off,        // the market is not running here, or this machine follows another player's
        NotMine,    // no player of this machine to own it
        Already,    // it is on the market already
        TooMany,    // as many of the player's firms, or of the city's startups, as the market holds
        Full        // the market holds as many companies as it may
    }

    /// <summary>What a move of a firm's business to another building did to its stock (<see cref="MarketEngine.MoveFirm"/>).</summary>
    public enum FirmMove
    {
        None = 0,
        Renamed,    // the listed stock now names the firm's new place
        Revived     // a stock that left the market for the move, with nothing paid, is listed again under the new place
    }

    /// <summary>
    /// A firm of the player's that listed, as the market needs it to make its stock: the firm as the tech sector knows it, in the market's own
    /// figures (whole units of money, a share's price in cents at today's prices). Game-free.
    /// </summary>
    public struct FirmListing
    {
        public string Place, Name;
        public int Sector;                // MarketSector
        public int Trade;                 // MarketInputs.Trades, -1 for none
        public long Shares;               // in issue, every holder's
        public long Founder;              // the player's
        public long Float;                // the public's
        public int PriceCents;            // the price it listed at
        public int LockDay;               // the founder sells nothing before this day
        public int ListedDay;             // the day it first listed; 0 for today (a firm that listed before there was a stock keeps its own day, so no first morning's pop is drawn)
        public long VestBase;             // the founder's shares that were vesting...
        public int VestDay, VestCliff, VestSpan;   // ...from this day, with a cliff and an end this many days on
        public long Debt;                 // money
        public double RevDay, ProfitDay;  // money a day over the last month, for a firm with no complete quarter yet
        public BookQuarter[] Books;       // the firm's own quarters from the game's statements, oldest first (the one under way too)
    }

    /// <summary>
    /// What a mend of a firm's stock reads (<see cref="MarketEngine.MendFirm"/>): the firm's books from the game's statements over every building it has stood in,
    /// and the days since a move that no one counted.
    /// </summary>
    public struct FirmBooks
    {
        public double RevDay, ProfitDay;  // money a day over the last month
        public BookQuarter[] Books;       // the last quarters and the one under way, oldest first
        public int GapCount;              // statement days not counted for the stock (it was off the market, or its place was not found): the first this many of the arrays below
        public int[] GapDay;
        public long[] GapRev, GapProfit;  // money
    }

    /// <summary>
    /// A firm of the player's taken in by one that trades (<see cref="MarketEngine.JoinFirm"/>): the shares made for its holders, and the business that came with them.
    /// </summary>
    public struct FirmJoin
    {
        public int StockId;               // the firm that trades
        public long Founder;              // shares made for the founder
        public long Others;               // ...and for holders who are neither the founder nor the public
        public long Debt;                 // what the two firms owe together, money
        public FirmBooks Books;           // the joining firm's own books (its days no one counted are not read)
    }

    /// <summary>What a mend did.</summary>
    [Flags]
    public enum FirmMend
    {
        None = 0,
        Gap = 1,      // days no one counted were put into the quarter under way
        Books = 2     // the stock's own books had been starved of takings: they are the statements' again, and the price is where it was
    }

    /// <summary>A city startup that listed, as the market needs it to make a company of it. Game-free.</summary>
    public struct StartupListing
    {
        public string Name;
        public int Sector;                // MarketSector
        public int RevenueM;              // a year's turnover in millions at the start's prices
        public long Shares;               // in issue
        public int PriceCents;            // the price it listed at, today's
    }

    /// <summary>
    /// A firm of the player's on the market as a company of its own. It is a player's company (<see cref="OwnListing"/>) with the firm's marker: its
    /// founder is the player, its founder's shares and lock-up are the ones the stock keeps, and its daily figures are the firm's statements, one
    /// column of the day's env a firm (<see cref="MarketEnv.FirmStock"/>). It never goes through the way to the market of the player's whole company:
    /// the tech sector's bankers, roadshow and pricing day have done that, and the money of the offer went into the firm's account. Nothing here
    /// moves money but the founder's own deals. Game-free and the same on every machine.
    /// </summary>
    public static class ListingFirm
    {
        /// <summary>A stock id for a firm of a founder, in the player's range, from a hash of both (the engine finds a free one).</summary>
        public static int IdFor(ulong owner, string place)
        {
            ulong h = 14695981039346656037UL;
            string text = place ?? string.Empty;
            for (int i = 0; i < text.Length; i++)
            {
                h = unchecked((h ^ text[i]) * 1099511628211UL);
            }
            return ListingCatalogue.IdFirst + (int)(MarketRandom.Mix64(owner ^ h) % (ulong)ListingCatalogue.IdCount);
        }

        /// <summary>The founder's shares of a firm they can sell now: those that have vested and are not in the lock-up's way.</summary>
        public static long Sellable(OwnListing o, int day)
        {
            return o == null ? 0L : Math.Max(0L, o.Founder - o.Unvested(day));
        }

        /// <summary>
        /// A ticker of three or four capitals from the name that no company of the market has: the name's own first, then its three letters with another
        /// letter, then with a digit. The same for the same name and market.
        /// </summary>
        public static string UniqueTicker(string name, IList<Stock> stocks, int forId)
        {
            string wanted = ListingRules.TickerOf(name);
            if (!Taken(wanted, stocks, forId))
            {
                return wanted;
            }
            string three = wanted.Substring(0, 3);
            for (char c = 'A'; c <= 'Z'; c++)
            {
                if (!Taken(three + c, stocks, forId))
                {
                    return three + c;
                }
            }
            for (int d = 0; d <= 9; d++)
            {
                if (!Taken(three + (char)('0' + d), stocks, forId))
                {
                    return three + (char)('0' + d);
                }
            }
            return wanted;
        }

        private static bool Taken(string ticker, IList<Stock> stocks, int forId)
        {
            for (int i = 0; i < stocks.Count; i++)
            {
                if (stocks[i].Id != forId && string.Equals(stocks[i].Ticker, ticker, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The day's env as one firm's stock reads it: its own window, takings, profit and debt in the columns the player's whole company has. Nothing counted when it has none.</summary>
        public static MarketEnv EnvFor(in MarketEnv env, int stockId)
        {
            MarketEnv fe = env;
            fe.OwnDays = 0;
            fe.OwnRev = 0;
            fe.OwnProfit = 0;
            fe.OwnDebt = 0;
            for (int i = 0; i < env.Firms && env.FirmStock != null && i < env.FirmStock.Length && i < env.FirmRev.Length && i < env.FirmProfit.Length && i < env.FirmDebt.Length; i++)
            {
                if (env.FirmStock[i] == stockId)
                {
                    fe.OwnFrom = env.FirmFrom;
                    fe.OwnDays = env.FirmDays;
                    fe.OwnRev = env.FirmRev[i];
                    fe.OwnProfit = env.FirmProfit[i];
                    fe.OwnDebt = env.FirmDebt[i];
                    break;
                }
            }
            return fe;
        }

        // A firm's price follows its books. What it was listed at, or a mood, can leave it far under what its books are worth; the pull below takes it back at a pace that is
        // the market's own kind of move (a day's pull is about what a good set of results does), so no day jumps and the gain comes over weeks, never in one day.
        public const double HealFrom = 0.5;       // ln: a firm's price this far under its worth (about 40% under) is pulled back
        public const double HealShare = 0.15;     // of the part of the gap beyond that, a market day
        public const double HealMost = 0.05;      // ln, the most a market day's pull moves the price (5%)
        public const double StarvedShare = 0.3;   // a firm whose quarter's takings are followed under this share of its last month's has books starved of takings, not a business that fell

        /// <summary>
        /// A market day's pull of a firm's price (ln) towards its worth, from how far under it stands (<see cref="Stock.Mis"/>, negative under); 0 at and above <see cref="HealFrom"/>.
        /// </summary>
        public static double Pull(double mis)
        {
            double beyond = -mis - HealFrom;
            return beyond <= 0.0 ? 0.0 : Math.Min(HealMost, HealShare * beyond);
        }

        /// <summary>True for a firm's stock whose price stands far enough under its worth to be pulled back. A founder buys none of it then: the books are what they know first.</summary>
        public static bool Healing(Stock s)
        {
            return s != null && s.Own != null && s.Own.Firm && s.Listed && s.BidCents <= 0 && s.Mis < -HealFrom;
        }

        /// <summary>True when a firm's books follow far less than the statements say it takes now: its last month's takings against the quarter's it is valued on.</summary>
        public static bool Starved(OwnListing o, double revDay)
        {
            return o != null && revDay > 0.0 && o.RevQ < StarvedShare * revDay;
        }

        /// <summary>A firm with no complete quarter in its books yet is followed from the last month's rates: a quarter made of them, before the one under way.</summary>
        public static void WithMonth(ListingFile f, double revDay, double profitDay, int day, int year)
        {
            int now = MarketCatalogue.QuarterOf(day, year);
            if (ListingBook.Last(f, day, year, 1, out long _, out long _, out int _) == 0 && revDay > 0.0)
            {
                int days = Math.Max(1, MarketCatalogue.QuarterStart(now, year) - MarketCatalogue.QuarterStart(now - 1, year));
                f.Books.Add(new BookQuarter { Quarter = now - 1, Revenue = (long)Math.Round(revDay * days), Profit = (long)Math.Round(profitDay * days), Days = days });
                f.Books.Sort((a, b) => a.Quarter.CompareTo(b.Quarter));
            }
        }

        /// <summary>
        /// A firm's books as rates a day, from what was read of its statements: the year's takings and profit after fair pay, the last quarter's, and the year's growth
        /// (<see cref="ListingRules.Books"/>). A firm with no complete quarter yet is read from its last month.
        /// </summary>
        public static void Rates(in FirmBooks b, int day, int year, out double revY, out double niY, out double revQ, out double niQ, out double growth)
        {
            var f = new ListingFile { Stage = ListingStage.Listed };
            for (int i = 0; b.Books != null && i < b.Books.Length && f.Books.Count < 12; i++)
            {
                if (b.Books[i].Days > 0)
                {
                    f.Books.Add(b.Books[i]);
                }
            }
            WithMonth(f, b.RevDay, b.ProfitDay, day, year);
            ListingRules.Books(f, day, year, out revY, out niY, out revQ, out niQ, out growth);
        }

        /// <summary>
        /// Another firm's business put into a stock's figures, once the shares for its holders are in issue: its takings, profit and growth, the debt of the two, and what the quarter under way is
        /// expected to make in the days it has left. The price a share stays where it was, since the exchange was struck at it; only the worth under it is now of both firms. The joining firm's
        /// own statements count for the stock from this day on (Wiring/ExitStockLinks), so no day of its is counted twice. A merger only, no cost else.
        /// </summary>
        public static void Join(Stock s, in MarketEnv env, int day, int year, in FirmBooks b, double debt)
        {
            OwnListing o = s.Own;
            Rates(b, day, year, out double revY, out double niY, out double revQ, out double niQ, out double growth);
            double days = Math.Max(8, year), turnover = revQ * days, after = niY > 0.0 ? niY * (1.0 - MarketInputs.TaxRate(env)) : niY;
            if (revY > 0.0)
            {
                if (s.Rev + turnover > 0.0)
                {
                    s.Growth = (s.Rev * s.Growth + turnover * ListingRules.GrowthFrom(growth, env)) / (s.Rev + turnover);
                }
                o.RevY += revY;
                o.NiY += niY;
                o.RevQ += revQ;
                o.NiQ += niQ;
                o.Expect += after * Math.Max(0, MarketCatalogue.QuarterStart(s.Quarter + 1, year) - day);
                s.Equity += Math.Max(turnover * 0.1, after * days / MarketCatalogue.RoeLong);   // as the books of a firm that lists are taken (ListingRules.Seed)
            }
            s.Debt = Math.Max(0.0, debt);
            ListingRules.Figures(s, env, year);
            Keep(s, env, day, year);
        }

        /// <summary>The worth a share of a stock whose figures were changed outside its days, worked out again; its price stays where it was, only what it is measured against has moved.</summary>
        public static void Keep(Stock s, in MarketEnv env, int day, int year)
        {
            double was = s.LogFair;
            s.LogFair = MarketLife.LogFairOf(s, env, day, year);
            double moved = s.LogFair - was;
            s.Mis -= moved;
            s.Sent -= moved;
        }

        /// <summary>
        /// The stock of a firm on its first day: made as a player's company is (its price, its results from the books' quarters), with the firm's own shares,
        /// price and lock-up in place of a way to the market's. A firm with no complete quarter yet is followed from the last month's rates until it has one.
        /// </summary>
        public static Stock Build(in FirmListing r, ulong owner, int day, int year, in MarketEnv env, int indexNow, int id, string ticker)
        {
            var f = new ListingFile
            {
                Stage = ListingStage.Listed, Name = r.Name ?? string.Empty, Ticker = ticker, Sector = MarketValuation.Clamp(r.Sector, 0, (int)MarketSector.Count - 1),
                Trade = r.Trade >= 0 && r.Trade < MarketInputs.Trades.Length ? r.Trade : -1, StockId = id, OldShares = Math.Max(0L, r.Founder),
                NewShares = Math.Max(1L, r.Shares - Math.Max(0L, r.Founder)), PriceCents = Math.Max(1, r.PriceCents), ListDay = day
            };
            for (int i = 0; r.Books != null && i < r.Books.Length && f.Books.Count < 12; i++)
            {
                if (r.Books[i].Days > 0)
                {
                    f.Books.Add(r.Books[i]);
                }
            }
            WithMonth(f, r.RevDay, r.ProfitDay, day, year);
            Stock s = ListingBook.Make(f, owner, day, year, env, Math.Max(0L, r.Debt), indexNow);
            OwnListing o = s.Own;
            o.Firm = true;
            o.Place = MarketStore.Clean(r.Place);
            o.Float = Math.Max(0L, Math.Min(r.Float, s.Shares - o.Founder));
            o.LockDay = r.LockDay;
            o.VestBase = Math.Max(0L, Math.Min(r.VestBase, o.Founder));
            o.VestDay = r.VestDay;
            o.VestCliff = Math.Max(0, r.VestCliff);
            o.VestSpan = Math.Max(0, r.VestSpan);
            if (r.ListedDay > 0 && r.ListedDay < day)
            {
                s.ListedDay = r.ListedDay;   // a listing from before there was a stock: no new listing's first morning for it
            }
            o.Mixed = false;   // a firm keeps the sector it listed in: its trades are not the player's other businesses'
            o.PayBp = ListingCatalogue.PayRefBp;
            s.Adv = Math.Max(1000.0, o.Float * s.Def.TurnoverBp / 10000.0);   // only the public's shares trade
            return s;
        }
    }
}
