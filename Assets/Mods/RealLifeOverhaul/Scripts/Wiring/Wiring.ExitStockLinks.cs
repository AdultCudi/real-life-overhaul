using System;
using System.Collections.Generic;
using Entities;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// A firm of the player's that listed and the stock market (Tech/Venture/ExitStockRules, Markets/Listing/ListingFirm): the tech sector's bridges to the market,
        /// the firm's own statements as the stock's daily figures on the market's tape (MarketEnv.FirmStock), and the firm's takings kept out of the player's whole
        /// company once they are a stock's, so one set of takings never feeds two stocks. Asked on a game day, a market morning or a click; nothing per frame.
        /// </summary>
        public static class ExitStockLinks
        {
            private static readonly List<Stock> Listed = new List<Stock>(MarketEnv.FirmsMost);
            private static readonly HashSet<string> Places = new HashSet<string>();
            private static readonly List<BuildingRegistration> Mine = new List<BuildingRegistration>(16);
            private static readonly long[] QuarterRev = new long[10], QuarterProfit = new long[10];
            private static readonly int[] QuarterDays = new int[10];
            private static readonly List<StockBridges.PlaceSpan> Spans = new List<StockBridges.PlaceSpan>(10);
            private static readonly string[] SpanStreet = new string[10];                     // the buildings a firm's business stood in, as the game's addresses name them...
            private static readonly int[] SpanNumber = new int[10], SpanFrom = new int[10], SpanUntil = new int[10];   // ...and the days of the statements that are the firm's at each
            private static int _spans;

            internal static void Connect()
            {
                StockBridges.Open = Open;
                StockBridges.Make = Make;
                StockBridges.Look = Look;
                StockBridges.End = End;
                StockBridges.Grow = Grow;
                StockBridges.Join = Join;
                StockBridges.Cancel = Cancel;
                StockBridges.Sweep = Sweep;
                StockBridges.Move = Move;
                StockBridges.Mend = Mend;
                StockBridges.Startup = Startup;
                StockBridges.Show = Show;
                MarketBridges.FirmDealt = Dealt;
                MarketBridges.CompanyDealt = CompanyDealt;
                MarketBridges.CompanyTaken = CompanyTaken;
                ExitBridges.BooksWorth = BooksWorth;
            }

            internal static void Disconnect()
            {
                StockBridges.Reset();
                ExitBridges.BooksWorth = null;
                MarketBridges.FirmDealt = null;
                MarketBridges.CompanyDealt = null;
                MarketBridges.CompanyTaken = null;
                Places.Clear();
            }

            // ------------------------------------------------------------------------------------------------- the tech sector asks the market

            private static bool Open()
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null && m.FirmsOpen;
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Open", e);
                    return false;
                }
            }

            private static StockInfo Info(Stock s)
            {
                return new StockInfo
                {
                    Live = s.Listed, Id = s.Id, Ticker = s.Ticker, Name = s.Name, Shares = s.Shares, Founder = s.Own != null ? s.Own.Founder : 0L, Float = s.Own != null ? s.Own.Float : 0L,
                    Last = s.Last, LockDay = s.Own != null ? s.Own.LockDay : 0
                };
            }

            private static StockWhy Why(FirmWhy why)
            {
                switch (why)
                {
                    case FirmWhy.None: return StockWhy.None;
                    case FirmWhy.Already: return StockWhy.Already;
                    case FirmWhy.TooMany: return StockWhy.TooMany;
                    case FirmWhy.Full: return StockWhy.Full;
                    default: return StockWhy.Off;
                }
            }

            private static StockInfo Look(string place)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    if (m == null || !m.FirmsOpen)
                    {
                        return new StockInfo { Why = StockWhy.Off };   // the market is off or another player's: the player's own is set aside, not gone
                    }
                    Stock s = m.FirmStock(place, true);
                    return s != null ? Info(s) : default(StockInfo);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Look", e);
                    return default(StockInfo);
                }
            }

            private static StockInfo Make(StockAsk a)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    GameInstance save = SaveGameManager.Current;
                    if (m == null || !m.FirmsOpen || save == null)
                    {
                        return new StockInfo { Why = StockWhy.Off };
                    }
                    BuildingRegistration reg = TalentGame.Find(a.Place);
                    int trade = reg != null ? MarketInputs.TradeOf(reg.businessTypeName) : -1;
                    int year = Math.Max(8, m.State.YearDays);
                    var r = new FirmListing
                    {
                        Place = a.Place, Name = a.Name, Sector = trade >= 0 ? (int)ListingSector.SectorOf(trade) : (int)MarketSector.Software, Trade = trade, Shares = a.Shares,
                        Founder = a.Founder, Float = a.Float, PriceCents = a.PriceCents, LockDay = a.LockDay, ListedDay = a.ListedDay, VestBase = a.VestBase, VestDay = a.VestDay,
                        VestCliff = a.VestCliff, VestSpan = a.VestSpan, Debt = a.Debt / 100
                    };
                    r.Books = Quarters(a.Place, reg != null ? reg.Address : null, save.Day, year, out r.RevDay, out r.ProfitDay);
                    Stock s = m.ListFirm(r, out FirmWhy why);
                    if (s == null)
                    {
                        return new StockInfo { Why = Why(why) };
                    }
                    return Info(s);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Make", e);
                    return new StockInfo { Why = StockWhy.Off };
                }
            }

            private static bool End(int id, int reason, int cents)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    GoneReason why = reason == 0 ? GoneReason.Failed : reason == 1 ? GoneReason.TakenOver : GoneReason.Delisted;
                    return m != null && m.EndFirm(id, why, cents);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.End", e);
                    return false;
                }
            }

            private static bool Grow(int id, long shares)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null && m.GrowFirm(id, shares);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Grow", e);
                    return false;
                }
            }

            private static bool Join(int id, long shares)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null && m.JoinFirm(id, shares);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Join", e);
                    return false;
                }
            }

            private static long Cancel(int id, int day)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null ? m.CancelUnvested(id, day) : 0L;
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Cancel", e);
                    return 0L;
                }
            }

            private static int Sweep(IList<string> places)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    return m != null ? m.SweepFirms(places) : 0;
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Sweep", e);
                    return 0;
                }
            }

            private static int Move(string from, string to, int day, bool replaced)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    FirmMove done = m != null ? m.MoveFirm(from, to, day, replaced) : FirmMove.None;
                    return done == FirmMove.Revived ? StockBridges.StockMove.Listed : done == FirmMove.Renamed ? StockBridges.StockMove.Followed : StockBridges.StockMove.None;
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Move", e);
                    return StockBridges.StockMove.None;
                }
            }

            private static void Show(int id)
            {
                try
                {
                    MarketDirector.Instance?.OpenCompany(id);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Show", e);
                }
            }

            // The sector a startup does is the market's sector it competes in.
            private static MarketSector SectorOf(int venture)
            {
                switch ((Venture)venture)
                {
                    case Venture.Fintech: return MarketSector.Finance;
                    case Venture.Health: return MarketSector.Healthcare;
                    case Venture.Games: return MarketSector.Leisure;
                    case Venture.Marketplace: return MarketSector.Stores;
                    case Venture.Climate: return MarketSector.Power;
                    default: return MarketSector.Software;   // software, AI, security and developer tools
                }
            }

            private static StockWhy Startup(StartupAsk a)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    if (m == null)
                    {
                        return StockWhy.Off;
                    }
                    var r = new StartupListing
                    {
                        Name = a.Name, Sector = (int)SectorOf(a.Venture), RevenueM = (int)Math.Max(1L, Math.Min(100000L, a.ArrCents / 100000000L)), Shares = a.Shares, PriceCents = a.PriceCents
                    };
                    m.ListStartup(r, out FirmWhy why);
                    return Why(why);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Startup", e);
                    return StockWhy.Off;
                }
            }

            // The player dealt in a firm's shares on the market: the tech sector follows its cap table.
            private static void Dealt(int stock, long shares, int cents, long money, long fee)
            {
                try
                {
                    TechDirector.Instance?.FirmStockDealt(stock, shares, cents, money, fee);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Dealt", e);
                }
            }

            // The player dealt in their whole company's shares on the market, or paid for a larger share of it: the tax return follows.
            private static void CompanyDealt(string name, long shares, int cents, long money, long fee, long held)
            {
                try
                {
                    TechDirector.Instance?.CompanyDealt(name, shares, money, fee, held);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.CompanyDealt", e);
                }
            }

            // A bid for the player's whole company won: the businesses it hands over still stand, so their stock and furniture are read now, at the game's resale price.
            private static void CompanyTaken(string name, long founder, long total, int cents, long money)
            {
                try
                {
                    long fixtures = 0;
                    var places = new List<string>(16);
                    MarketBridges.Businesses?.Invoke(places);
                    for (int i = 0; i < places.Count; i++)
                    {
                        fixtures += Math.Max(0, ServicesGame.Fixtures(ServicesGame.Find(places[i]))) * 100L;
                    }
                    TechDirector.Instance?.CompanyTaken(name, founder, total, money, fixtures);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.CompanyTaken", e);
                }
            }

            // ------------------------------------------------------------------------------------------------- the firm's days

            /// <summary>True while the player has a firm on the market on its own, so the market's morning asks for its figures.</summary>
            internal static bool Any(MarketDirector market)
            {
                return market != null && market.FirmsOpen && market.ListedFirms(Listed) > 0;
            }

            private static void Refresh()
            {
                Places.Clear();
                MarketDirector m = MarketDirector.Instance;
                if (m == null || !m.FirmsOpen)
                {
                    return;
                }
                m.ListedFirms(Listed);
                for (int i = 0; i < Listed.Count; i++)
                {
                    Places.Add(Listed[i].Own.Place);
                }
                TechDirector.Instance?.AddSites(Places, MarketStore.Clean);   // a firm on a listed firm's cap table since a merger of their boards feeds that stock, and no other
            }

            /// <summary>
            /// True for a business of the player's whose takings are a stock's on their own: they are kept out of the player's whole company's books, places and trades, so the
            /// same takings never feed two stocks and a take over of the company does not hand the firm over.
            /// </summary>
            internal static bool IsListed(BuildingRegistration reg)
            {
                if (reg == null)
                {
                    return false;
                }
                if (Places.Count == 0)
                {
                    return false;
                }
                return Places.Contains(MarketStore.Clean(TalentGame.Place(reg)));
            }

            /// <summary>The set of listed firms' places made again, for a look at the player's businesses (the books, the places, the trades).</summary>
            internal static void Remember()
            {
                Refresh();
            }

            /// <summary>
            /// The day's figures of every firm the player has on the market, from the game's statements at each firm's address over the days the market counts, into the env
            /// the tape keeps: the same on every machine of a session, the founder's alone being the one that writes them.
            /// </summary>
            internal static void Env(ref MarketEnv e, int from, int day)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    TechDirector tech = TechDirector.Instance;
                    GameInstance save = SaveGameManager.Current;
                    if (m == null || save == null || !m.FirmsOpen || m.ListedFirms(Listed) == 0)
                    {
                        return;
                    }
                    int n = Math.Min(Listed.Count, MarketEnv.FirmsMost);
                    e.FirmStock = new int[n];
                    e.FirmRev = new long[n];
                    e.FirmProfit = new long[n];
                    e.FirmDebt = new long[n];
                    e.FirmFrom = from;
                    e.FirmDays = Math.Max(0, day - from);
                    int found = 0;
                    List<BuildingRegistration> all = save.BuildingRegistrations;
                    for (int i = 0; i < n; i++)
                    {
                        Stock s = Listed[i];
                        BuildingRegistration reg = null;
                        for (int k = 0; all != null && k < all.Count && reg == null; k++)
                        {
                            reg = all[k] != null && GoingPublic.Mine(all[k]) && all[k].HasValidAddress && MarketStore.Clean(TalentGame.Place(all[k])) == s.Own.Place ? all[k] : null;
                        }
                        bool bank = BankFloatRules.IsBank(s.Own.Place);
                        if (reg == null && !bank)
                        {
                            continue;   // its business is not found here (sold, closed, moved where no record says): the days are not counted, never as days of nothing
                        }
                        e.FirmStock[found] = s.Id;
                        if (bank)
                        {
                            // The player's bank on the market on its own: its days are the bank's own books, not a business's statements.
                            m.BankDays(from, day, out long bankRevenue, out long bankProfit);
                            e.FirmRev[found] = bankRevenue;
                            e.FirmProfit[found] = bankProfit;
                            found++;
                            continue;
                        }
                        if (reg != null && e.FirmDays > 0)
                        {
                            Stood(TalentGame.Place(reg), reg.Address);
                            Statements(from, day, out long revenue, out long profit);
                            e.FirmRev[found] = revenue;
                            e.FirmProfit[found] = profit;
                        }
                        e.FirmDebt[found] = tech != null && reg != null ? tech.StockDebt(TalentGame.Place(reg)) : 0L;
                        found++;
                    }
                    e.Firms = found;
                }
                catch (Exception ex)
                {
                    Fault("ExitStockLinks.Env", ex);
                    e.Firms = 0;
                }
            }

            // What the market's own model makes of a firm's books, cents at the start's prices: the same model its stock will be priced by from its first day.
            private static long BooksWorth(string place)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    GameInstance save = SaveGameManager.Current;
                    BuildingRegistration reg = TalentGame.Find(place);
                    if (m == null || !m.Running || save == null || reg == null)
                    {
                        return 0L;
                    }
                    MarketState state = m.State;
                    int year = Math.Max(8, state.YearDays), trade = MarketInputs.TradeOf(reg.businessTypeName);
                    var f = new ListingFile { Stage = ListingStage.Listed, Sector = trade >= 0 ? (int)ListingSector.SectorOf(trade) : (int)MarketSector.Software, Trade = trade };
                    BookQuarter[] books = Quarters(place, reg.Address, save.Day, year, out double _, out double _);
                    for (int i = 0; i < books.Length; i++)
                    {
                        if (books[i].Days > 0)
                        {
                            f.Books.Add(books[i]);
                        }
                    }
                    double worth = ListingBook.Worth(f, state.Me, save.Day, year, state.Env, 0L);
                    return worth <= 0.0 ? 0L : (long)Math.Min(long.MaxValue / 4, worth * 100.0 * 1000.0 / Math.Max(100, state.Env.PriceLevel));
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.BooksWorth", e);
                    return 0L;
                }
            }

            // The buildings a firm's business stood in and the days of each (Tech: PlaceSpans), as the game's addresses name them: the statements of those days are the firm's.
            // The place now is the first; a firm that never moved stands in one. Moves are rare and the list short, so nothing is allocated here.
            private static void Stood(string place, Address now)
            {
                _spans = 0;
                Spans.Clear();
                TechDirector tech = TechDirector.Instance;
                if (tech != null)
                {
                    tech.PlaceSpans(place, Spans);
                }
                if (Spans.Count == 0)
                {
                    Spans.Add(new StockBridges.PlaceSpan { Place = place, From = int.MinValue, Until = int.MaxValue });
                }
                for (int i = 0; i < Spans.Count && _spans < SpanStreet.Length; i++)
                {
                    string street;
                    int number;
                    if (i == 0 && now != null)
                    {
                        street = now.streetName;
                        number = now.streetNumber;
                    }
                    else if (!PlaceRules.Street(Spans[i].Place, out street) || !PlaceRules.Number(Spans[i].Place, out number))
                    {
                        continue;
                    }
                    SpanStreet[_spans] = street;
                    SpanNumber[_spans] = number;
                    SpanFrom[_spans] = Spans[i].From;
                    SpanUntil[_spans] = Spans[i].Until;
                    _spans++;
                }
            }

            // Whether a statement of a day at an address is the firm's: at the building it stood in on that day.
            private static bool Stands(Address a, int day)
            {
                for (int i = 0; a != null && i < _spans; i++)
                {
                    if (a.streetNumber == SpanNumber[i] && day >= SpanFrom[i] && day < SpanUntil[i] && string.Equals(a.streetName, SpanStreet[i], StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
                return false;
            }

            // A firm's takings and profit over the statement days from one day up to, not with, another, at the buildings it stood in on those days (Stood first).
            private static void Statements(int from, int to, out long revenue, out long profit)
            {
                revenue = profit = 0;
                GameInstance save = SaveGameManager.Current;
                if (save == null || save.financialSummaries == null || _spans == 0 || to <= from)
                {
                    return;
                }
                double rev = 0.0, gain = 0.0;
                List<FinancialSummary> all = save.financialSummaries;
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    FinancialSummary day = all[i];
                    if (day == null || day.businessIncomeStatements == null)
                    {
                        continue;
                    }
                    if (day.dayNumber < from - 7)
                    {
                        break;   // the statements are in order of days: none older is wanted
                    }
                    if (day.dayNumber < from || day.dayNumber >= to)
                    {
                        continue;
                    }
                    for (int k = 0; k < day.businessIncomeStatements.Count; k++)
                    {
                        FinancialSummary.BusinessIncomeStatement s = day.businessIncomeStatements[k];
                        if (s != null && Stands(s.Address, day.dayNumber))
                        {
                            rev += Math.Max(0f, s.TotalSales);
                            gain += s.TotalProfit;
                        }
                    }
                }
                revenue = (long)Math.Round(rev);
                profit = (long)Math.Round(gain);
            }

            // A firm's own quarters from the game's statements, the last eight and the one under way, oldest first; and its last month's takings and profit a day. The statements of the
            // buildings the firm stood in before a move count for the days it stood there.
            private static BookQuarter[] Quarters(string place, Address now, int today, int year, out double revDay, out double profitDay)
            {
                revDay = profitDay = 0.0;
                GameInstance save = SaveGameManager.Current;
                if (save == null || save.financialSummaries == null || now == null)
                {
                    return new BookQuarter[0];
                }
                Stood(place, now);
                int quarterNow = MarketCatalogue.QuarterOf(today, year), first = quarterNow - 8;
                Array.Clear(QuarterRev, 0, QuarterRev.Length);
                Array.Clear(QuarterProfit, 0, QuarterProfit.Length);
                Array.Clear(QuarterDays, 0, QuarterDays.Length);
                double monthRev = 0.0, monthProfit = 0.0;
                int monthDays = 0, month = Math.Max(7, year / 2);
                List<FinancialSummary> all = save.financialSummaries;
                int least = MarketCatalogue.QuarterStart(first, year);
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    FinancialSummary day = all[i];
                    if (day == null || day.businessIncomeStatements == null)
                    {
                        continue;
                    }
                    if (day.dayNumber < least - 7)
                    {
                        break;
                    }
                    if (day.dayNumber < least || day.dayNumber >= today)
                    {
                        continue;
                    }
                    int q = MarketCatalogue.QuarterOf(day.dayNumber, year) - first;
                    for (int k = 0; k < day.businessIncomeStatements.Count && q >= 0 && q < QuarterRev.Length; k++)
                    {
                        FinancialSummary.BusinessIncomeStatement s = day.businessIncomeStatements[k];
                        if (s != null && Stands(s.Address, day.dayNumber))
                        {
                            QuarterRev[q] += (long)Math.Round(Math.Max(0f, s.TotalSales));
                            QuarterProfit[q] += (long)Math.Round(s.TotalProfit);
                            QuarterDays[q]++;
                            if (today - day.dayNumber <= month)
                            {
                                monthRev += Math.Max(0f, s.TotalSales);
                                monthProfit += s.TotalProfit;
                                monthDays++;
                            }
                            break;
                        }
                    }
                }
                var books = new List<BookQuarter>(10);
                for (int q = 0; q < QuarterRev.Length; q++)
                {
                    if (QuarterDays[q] > 0)
                    {
                        books.Add(new BookQuarter { Quarter = first + q, Revenue = QuarterRev[q], Profit = QuarterProfit[q], Days = QuarterDays[q] });
                    }
                }
                if (monthDays > 0)
                {
                    revDay = monthRev / monthDays;
                    profitDay = monthProfit / monthDays;
                }
                return books.ToArray();
            }

            // The firm's stock brought back to its books: the statements of every building it stood in, and the days after a move that no one counted.
            private static int Mend(string place, int gapFrom)
            {
                try
                {
                    MarketDirector m = MarketDirector.Instance;
                    GameInstance save = SaveGameManager.Current;
                    BuildingRegistration reg = TalentGame.Find(place);
                    if (m == null || !m.FirmsOpen || save == null || reg == null || BankFloatRules.IsBank(MarketStore.Clean(place)))
                    {
                        return 0;
                    }
                    int year = Math.Max(8, m.State.YearDays);
                    var b = new FirmBooks();
                    b.Books = Quarters(place, reg.Address, save.Day, year, out b.RevDay, out b.ProfitDay);   // leaves the buildings it stood in (Stood) for the days below
                    int count = 0;
                    if (gapFrom > 0 && m.State.BusinessDay > gapFrom)
                    {
                        int days = Math.Min(m.State.BusinessDay - gapFrom, 60);
                        b.GapDay = new int[days];
                        b.GapRev = new long[days];
                        b.GapProfit = new long[days];
                        for (int d = m.State.BusinessDay - days; d < m.State.BusinessDay; d++)
                        {
                            Statements(d, d + 1, out long revenue, out long profit);
                            b.GapDay[count] = d;
                            b.GapRev[count] = revenue;
                            b.GapProfit[count] = profit;
                            count++;
                        }
                    }
                    b.GapCount = count;
                    return (int)m.MendFirm(place, b);
                }
                catch (Exception e)
                {
                    Fault("ExitStockLinks.Mend", e);
                    return 0;
                }
            }
        }
    }
}
