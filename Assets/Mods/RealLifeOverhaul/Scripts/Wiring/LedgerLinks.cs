using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Events;
using RealLifeOverhaul.Ledger;
using RealLifeOverhaul.Markets;
using UnityEngine;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The City Ledger (LedgerBridges) with what it prints, read once a morning: the city's paper, the market's last
        /// close and news, the economy's figures, the street's events, the weather, the night life, the council and the
        /// player's office, the listed companies' worth with their sectors and which are a rival tycoon's, and the rivals taken
        /// over (the paper's milestone, sector lead and rival stories), the street's other fixtures, the City Ledger's contact,
        /// the internet at the player's homes for Newsstand, and the Planner. In a Going Public session a guest's street news
        /// goes to the host's paper.
        /// </summary>
        public static class LedgerLinks
        {
            private static readonly StringBuilder Positions = new StringBuilder(32);

            internal static void Connect()
            {
                LedgerBridges.PaperDay = () => News.PaperDay;
                LedgerBridges.Paper = Paper;
                LedgerBridges.Market = Market;
                LedgerBridges.Economy = EconomyFigures;
                LedgerBridges.Extra = Extra;
                LedgerBridges.Council = Council;
                LedgerBridges.Taken = Taken;
                LedgerBridges.Say = SocialPhone.LedgerMessage;
                SocialPhone.LedgerDesk = LedgerDesk.First;
                LedgerBridges.Connection = Connection;
                LedgerBridges.OpenUtilities = () => Utilities.UtilitiesDirector.Instance != null && Utilities.UtilitiesDirector.Instance.OpenInternet();
                Planner.PlannerDirector.Instance?.AddSource(Renewals);
                // only the city's kinds (LedgerShare.CityKind)
                News.Forward = (kind, where, detail, amount) => LedgerDirector.Instance?.GuestReport((int)kind, where.x, where.z, detail, amount);
                LedgerBridges.Filter = Flare.FlareDirector.Filter;
                LedgerBridges.Report = (kind, x, z, detail, amount) => News.Report((NewsKind)kind, new Vector3(x, 0f, z), detail, amount);
                LedgerBridges.Companies = Companies;
                LedgerBridges.SectorName = SectorName;
                LedgerBridges.Beaten = Beaten;
                LedgerBridges.Opened = Opened;
                LedgerBridges.TestBeat = TestBeat;
            }

            internal static void Disconnect()
            {
                LedgerBridges.Reset();
                News.Forward = null;
                SocialPhone.LedgerDesk = null;
                LedgerCta.Remove();
            }

            private static void Paper(List<LedgerPiece> into)
            {
                try
                {
                    IReadOnlyList<NewsItem> today = News.Today;
                    for (int i = 0; i < today.Count; i++)
                    {
                        NewsItem item = today[i];
                        LedgerPiece piece = LedgerRules.Piece(item.Key, Pairs(item.Data));
                        if (piece != null)
                        {
                            into.Add(piece);
                        }
                    }
                }
                catch (Exception e)
                {
                    Fault("LedgerLinks.Paper", e);
                }
            }

            private static string[] Pairs(Dictionary<string, string> data)
            {
                if (data == null || data.Count == 0)
                {
                    return LedgerPiece.NoData;
                }
                var pairs = new string[data.Count * 2];
                int at = 0;
                foreach (KeyValuePair<string, string> pair in data)
                {
                    pairs[at++] = pair.Key;
                    pairs[at++] = pair.Value ?? string.Empty;
                }
                return pairs;
            }

            private static void Market(LedgerEdition e, int since)
            {
                try
                {
                    MarketDirector market = MarketDirector.Instance;
                    MarketState s = market != null ? market.State : null;
                    if (s == null || s.IndexDaily.Count == 0)
                    {
                        return;
                    }
                    Candle last = s.IndexDaily[s.IndexDaily.Count - 1];
                    e.HasMarket = true;
                    e.MarketDay = last.Day;
                    e.IndexLevel = last.C;
                    e.IndexChangeBp = Move(last.C, s.IndexDaily.Count >= 2 ? s.IndexDaily[s.IndexDaily.Count - 2].C : last.C);
                    e.IndexWeekBp = Move(last.C, s.IndexDaily.Count >= 6 ? s.IndexDaily[s.IndexDaily.Count - 6].C : s.IndexDaily[0].C);
                    for (int i = Math.Max(0, s.IndexDaily.Count - LedgerCatalogue.ChartDays); i < s.IndexDaily.Count; i++)
                    {
                        e.IndexCloses.Add(s.IndexDaily[i].C);
                    }
                    for (int sec = 0; sec < (int)MarketSector.Count; sec++)
                    {
                        List<int> closes = s.SectorDaily[sec];
                        int close = closes.Count > 0 ? closes[closes.Count - 1] : s.SectorLast[sec];
                        e.Sectors.Add(new LedgerSector
                        {
                            Key = MarketCatalogue.SectorKeys[sec], Level = close, ChangeBp = Move(close, closes.Count >= 2 ? closes[closes.Count - 2] : close)
                        });
                    }
                    for (int i = 0; i < s.Stocks.Count; i++)
                    {
                        Stock k = s.Stocks[i];
                        if (!k.Listed || k.Daily.Count == 0)
                        {
                            continue;
                        }
                        Candle c = k.Daily[k.Daily.Count - 1];
                        int flags = (k.BidCents > 0 && k.BidEndDay >= e.Day ? LedgerQuote.Bid : 0) | (k.DeclaredCents > 0 && k.RecordDay == c.Day ? LedgerQuote.ExDividend : 0)
                                    | (k.ListedDay >= c.Day - 5 ? LedgerQuote.New : 0) | (k.SplitDay == e.Day && k.SplitRatio > 1 ? LedgerQuote.Split : 0);
                        e.Quotes.Add(new LedgerQuote
                        {
                            Name = k.Name, Ticker = k.Ticker, Sector = (int)k.Sector, Close = c.C, ChangeBp = Move(c.C, k.Daily.Count >= 2 ? k.Daily[k.Daily.Count - 2].C : c.O),
                            Volume = c.V, Flags = flags
                        });
                    }
                    var allNews = new List<MarketNews>(s.News.Count + s.Derived.Count);
                    s.NewsAll(allNews);
                    for (int i = 0; i < allNews.Count; i++)
                    {
                        MarketNews n = allNews[i];
                        if (n.Day < since || n.Day >= e.Day || n.Kind == MarketNewsKind.Paid)
                        {
                            continue;   // a dividend paid to the player is their own news, not the city's
                        }
                        LedgerPiece bought = n.Kind == MarketNewsKind.BidDone && Settings.LedgerStories ? Bought(n, s) : null;
                        if (bought != null)
                        {
                            e.Pieces.Add(bought);   // the buyer named: a business story in place of the markets' line
                            continue;
                        }
                        string key = MarketText.NewsKey(n, s, out string[] data);
                        if (key.Length == 0)
                        {
                            continue;
                        }
                        LedgerPiece piece = LedgerRules.Piece(key, data, Heavier(n));
                        if (piece != null)
                        {
                            e.Pieces.Add(piece);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Market", ex);
                }
            }

            // What makes one piece of the market's news weigh more than another of its kind: the size of the move.
            private static int Heavier(in MarketNews n)
            {
                switch (n.Kind)
                {
                    case MarketNewsKind.Results: return Math.Min(30, Math.Abs(n.C) / 40);
                    case MarketNewsKind.Mover: return Math.Min(25, Math.Abs(n.A) / 40);
                    case MarketNewsKind.Crisis:
                    case MarketNewsKind.Windfall: return Math.Min(20, Math.Abs(n.A) / 50);
                    case MarketNewsKind.Crash: return Math.Min(8, Math.Abs(n.A) / 100);
                    default: return 0;
                }
            }

            // A takeover completed with a listed bidder (the bid's bidder stays on the company when it leaves; a bid that failed
            // clears BidDay): the business story naming both. Null for a private buyer, or a rival's holding the player took,
            // and for a merger its holders voted for (Markets/Extras/MergerRules): the markets' own line says that one.
            private static LedgerPiece Bought(in MarketNews n, MarketState s)
            {
                if (MergerRules.IsLine(s, n.Stock, n.C))
                {
                    return null;
                }
                Stock k = s.Stock(n.Stock);
                Stock bidder = k != null && k.BidderId > 0 && k.BidDay > 0 ? s.Stock(k.BidderId) : null;
                if (bidder == null || ReferenceEquals(bidder, k))
                {
                    return null;
                }
                return LedgerStories.Bought(bidder.Name, k.Name, MarketText.Price(n.A), k.Own != null);
            }

            // Every listed company at its last close with its sector, a player's own marked (in a session, any player's: the same on every
            // machine) and a rival tycoon's holding marked.
            private static bool Companies(List<LedgerCompany> into)
            {
                try
                {
                    MarketDirector market = MarketDirector.Instance;
                    MarketState s = Settings.Markets && market != null ? market.State : null;
                    if (s == null)
                    {
                        return false;
                    }
                    for (int i = 0; i < s.Stocks.Count; i++)
                    {
                        Stock k = s.Stocks[i];
                        if (!k.Listed || k.Daily.Count == 0 || k.Shares <= 0)
                        {
                            continue;
                        }
                        into.Add(new LedgerCompany
                        {
                            Id = k.Id, Name = k.Name, Value = k.Shares * (double)k.Daily[k.Daily.Count - 1].C / 100.0, Player = k.Own != null,
                            Rival = IsRivalHolding(k), Sector = (int)k.Sector
                        });
                    }
                    return into.Count > 0;
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Companies", ex);
                    return false;
                }
            }

            // A rival tycoon's holding company: one of the mod's tycoons' (a catalogue holding, listed when its tycoon comes forward) or one of the
            // game's own rivals', which the market lists under the rival's name.
            private static bool IsRivalHolding(Stock k)
            {
                return k.Own == null && ((k.Def != null && k.Def.Holding) || !string.IsNullOrEmpty(k.RivalId) || MarketCatalogue.IsRival(k.Id));
            }

            // A part of the market as the markets pages name it, for the stories of a sector's lead; empty for a number the market does not have.
            private static string SectorName(int sector)
            {
                try
                {
                    return sector >= 0 && sector < (int)MarketSector.Count ? MarketText.Sector((MarketSector)sector) : string.Empty;
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.SectorName", ex);
                    return string.Empty;
                }
            }

            // The rivals the player took over on the days from 'since' up to 'day': read from the rivals' own file, which keeps
            // the day for good, the takeover's cost among the counters and the break-up money until it is paid.
            private static void Beaten(int since, int day, List<LedgerBeat> into)
            {
                try
                {
                    Rivals.RivalDirector rivals = Rivals.RivalDirector.Instance;
                    Rivals.RivalFile f = rivals != null ? rivals.File : null;
                    for (int i = 0; f != null && i < f.Tycoons.Length; i++)
                    {
                        Rivals.Tycoon t = f.Tycoons[i];
                        if (t.DefeatedDay < since || t.DefeatedDay >= day || t.DefeatedDay < 0)
                        {
                            continue;
                        }
                        double cost = 0.0;
                        for (int c = f.Counters.Count - 1; c >= 0; c--)
                        {
                            Rivals.RivalCounterNote note = f.Counters[c];
                            if (note.Tycoon == t.Index && note.Kind == Rivals.RivalCounter.Takeover && note.Day == t.DefeatedDay)
                            {
                                cost = note.Cost;
                                break;
                            }
                        }
                        into.Add(Beat(f.Seed, t.Index, t.DefeatedDay, t.BreakUp > 0 ? cost : 0.0, t.BreakUp, Math.Max(1, t.BreakUpDay - day)));
                    }
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Beaten", ex);
                }
            }

            // The businesses the population recorded as opened on the days from 'since' up to 'day': the city's firms and the rivals', each with its name and its day.
            private static readonly List<Population.FirmEvent> OpenedNow = new List<Population.FirmEvent>(4);

            private static void Opened(int since, int day, List<LedgerOpening> into)
            {
                try
                {
                    Population.PopulationState pop = Population.PopulationDirector.Instance != null ? Population.PopulationDirector.Instance.State : null;
                    if (pop == null)
                    {
                        return;
                    }
                    pop.Events.Between(Population.FirmEventKind.Opened, since, day, OpenedNow);
                    for (int i = 0; i < OpenedNow.Count; i++)
                    {
                        into.Add(new LedgerOpening { Firm = OpenedNow[i].Name, Day = OpenedNow[i].Day, Rival = OpenedNow[i].Owner == Population.Owner.Rival });
                    }
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Opened", ex);
                }
            }

            // The test's takeover: the first rival in play (else the catalogue's first), priced from their fortune at the
            // takeover's premium and break-up share; nothing of the rivals changes.
            private static LedgerBeat TestBeat(int day)
            {
                try
                {
                    Rivals.RivalDirector rivals = Rivals.RivalDirector.Instance;
                    Rivals.RivalFile f = rivals != null ? rivals.File : null;
                    int index = 0;
                    for (int i = 0; f != null && i < f.Tycoons.Length; i++)
                    {
                        if (f.Tycoons[i].Active)
                        {
                            index = i;
                            break;
                        }
                    }
                    Rivals.TycoonDef d = Rivals.RivalCatalogue.Tycoons[index];
                    double worth = f != null && f.Tycoons[index].Worth > 0 ? f.Tycoons[index].Worth : Prices.At((int)Math.Min(int.MaxValue, d.StartWorth));
                    return Beat(f != null ? f.Seed : 0, index, day, worth * (1.0 + Rivals.RivalCatalogue.TakeoverPremiumBp / 10000.0),
                        worth * Rivals.RivalCatalogue.BreakUpPermille / 1000.0, Rivals.RivalCatalogue.BreakUpDays);
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.TestBeat", ex);
                    return null;
                }
            }

            private static LedgerBeat Beat(int seed, int tycoon, int day, double cost, double back, int days)
            {
                Rivals.TycoonDef d = Rivals.RivalCatalogue.Tycoons[Rivals.RivalCatalogue.Clamp(tycoon, 0, Rivals.RivalCatalogue.TycoonCount - 1)];
                MarketDirector market = MarketDirector.Instance;
                Stock own = market != null ? market.MyCompany : null;
                string player = Rivals.RivalGame.PlayerName();
                return new LedgerBeat
                {
                    Tycoon = tycoon, Day = day, Seed = seed, Rival = d.Name, Holding = d.Holding, Buyer = own != null ? own.Name : player, Owner = player,
                    Quip = Rivals.RivalText.Quip(tycoon), Cost = cost, Back = back, Days = days
                };
            }

            private static int Move(int now, int before)
            {
                return before > 0 ? (int)Math.Round((now - before) * 10000.0 / before) : 0;
            }

            private static void EconomyFigures(LedgerEdition e)
            {
                try
                {
                    if (!CityEconomy.Running)
                    {
                        return;
                    }
                    e.RateBp = MarketLinks.RateBp();   // the paper and the Stocks app agree
                    e.InflationBp = (int)Math.Round(CityEconomy.InflationPercent * 100f);
                    e.CycleKey = CityText.StateKeys[MacroCatalogue.Clamp((int)CityEconomy.State, 0, CityText.StateKeys.Length - 1)];
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Economy", ex);
                }
            }

            private static readonly string SpellPrefix = "reallife" + "_ledger_spell_";
            private static readonly string NightPrefix = "reallife" + "_ledger_night_";
            private const int NightPieces = 3;   // night life pieces, one a day in turn

            private static void Extra(int day, List<LedgerPiece> into)
            {
                try
                {
                    if (Settings.StreetEvents)
                    {
                        PlannedEvent plan = EventCalendar.For(day);
                        if (plan.Kind != EventKind.None)
                        {
                            LedgerPiece piece = LedgerRules.Piece(EventCalendar.Today(plan.Kind), new[] { "from", plan.From.GetFormattedTime(0f, true), "to", plan.To.GetFormattedTime(0f, true) });
                            if (piece != null)
                            {
                                into.Add(piece);
                            }
                        }
                        PlannedEvent next = EventCalendar.For(day + 1);
                        if (next.Kind != EventKind.None)
                        {
                            LedgerPiece piece = LedgerRules.Piece(EventCalendar.Tomorrow(next.Kind), new[] { "from", next.From.GetFormattedTime(0f, true), "to", next.To.GetFormattedTime(0f, true) });
                            if (piece != null)
                            {
                                into.Add(piece);
                            }
                        }
                    }
                    if (Settings.Leisure && Settings.NightLife && Settings.CityLife)
                    {
                        // the city after dark: night life's hours, from eight in the evening to three in the morning
                        LedgerPiece piece = LedgerRules.Piece(NightPrefix + (1 + day % NightPieces).ToString(CultureInfo.InvariantCulture),
                            new[] { "from", 20.GetFormattedTime(0f, true), "to", 3.GetFormattedTime(0f, true) });
                        if (piece != null)
                        {
                            into.Add(piece);
                        }
                    }
                    CivicOffice office = Settings.Civic && CivicDirector.Instance != null ? CivicDirector.Instance.Office : null;
                    for (int i = 0; office != null && i < office.State.Stories.Count; i++)
                    {
                        OfficeStory story = office.State.Stories[i];
                        if (story.Day == day)
                        {
                            LedgerPiece piece = LedgerRules.Piece(story.Key, new[] { "name", story.Name ?? string.Empty, "value", story.Value ?? string.Empty });
                            if (piece != null)
                            {
                                into.Add(piece);
                            }
                        }
                    }
                    if (Settings.WeatherMatters)
                    {
                        Events.Spell spell = Weather.SpellOf(day);
                        string name = spell == Events.Spell.HeatWave ? "heat" : spell == Events.Spell.ColdSnap ? "cold" : spell == Events.Spell.Ice ? "ice" : null;
                        if (name != null)
                        {
                            LedgerPiece piece = LedgerRules.Piece(SpellPrefix + name, null);
                            if (piece != null)
                            {
                                into.Add(piece);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Extra", ex);
                }
            }

            private static readonly string PolicyOn = "reallife" + "_ledger_policy_on", PolicyOff = "reallife" + "_ledger_policy_off";

            // The council's levers written as "-1,0,1,...": one piece for each that stands elsewhere than at the last edition.
            private static string Council(string before, List<LedgerPiece> into)
            {
                try
                {
                    if (!Settings.Civic)
                    {
                        return before;
                    }
                    Positions.Length = 0;
                    for (int i = 0; i < CivicCatalogue.Levers; i++)
                    {
                        Positions.Append(i > 0 ? "," : string.Empty).Append(CivicPolicy.Position((Lever)i).ToString(CultureInfo.InvariantCulture));
                    }
                    string now = Positions.ToString();
                    if (before == null || before == now)
                    {
                        return now;
                    }
                    string[] was = before.Split(',');
                    for (int i = 0; i < CivicCatalogue.Levers && i < was.Length; i++)
                    {
                        int old = int.TryParse(was[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out int o) ? o : 0;
                        int position = CivicPolicy.Position((Lever)i);
                        if (old == position)
                        {
                            continue;
                        }
                        PolicyDef policy = CivicCatalogue.Find((Lever)i, position);
                        PolicyDef ended = CivicCatalogue.Find((Lever)i, old);
                        LedgerPiece piece = policy != null
                            ? LedgerRules.Piece(PolicyOn, new[] { "policy", CivicText.T(policy.Name), "effect", CivicText.Effect(policy) })
                            : ended != null ? LedgerRules.Piece(PolicyOff, new[] { "policy", CivicText.T(ended.Name) }) : null;
                        if (piece != null)
                        {
                            into.Add(piece);
                        }
                    }
                    return now;
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Council", ex);
                    return before;
                }
            }

            // The best connection among the player's homes: a working one, else one down for a few hours, one being put
            // in, one cut, none. NotKept while the utilities are off: the paper then counts a home as connected.
            private static NetState Connection(out string home)
            {
                home = null;
                try
                {
                    Utilities.UtilitiesDirector d = Utilities.UtilitiesDirector.Instance;
                    Utilities.UtilitiesState state = d != null ? d.State : null;
                    GameInstance save = SaveGameManager.Current;
                    if (!Settings.Utilities || state == null || Utilities.UtilitiesDirector.Failed || save == null)
                    {
                        return NetState.NotKept;
                    }
                    int hour = save.Day * 24 + save.Hour;
                    NetState best = NetState.NoHome;
                    IReadOnlyList<Utilities.PlaceInfo> places = d.Places;
                    for (int i = 0; i < places.Count; i++)
                    {
                        Utilities.PlaceInfo place = places[i];
                        if (place.Kind != Utilities.PlaceKind.Home)
                        {
                            continue;
                        }
                        Utilities.Account a = state.Find(place.Place, Utilities.Service.Internet);
                        NetState here = a == null || a.State == Utilities.SupplyState.Closed ? NetState.NoLine
                            : a.State == Utilities.SupplyState.Pending ? NetState.Installing
                            : a.State == Utilities.SupplyState.Cut ? NetState.Cut
                            : a.State != Utilities.SupplyState.Active ? NetState.NoLine
                            : Utilities.InternetRules.InOutage(a, hour) ? NetState.Outage : NetState.Online;
                        if (here < best)
                        {
                            best = here;
                            home = place.Name;
                        }
                    }
                    return best;
                }
                catch (Exception e)
                {
                    Fault("LedgerLinks.Connection", e);
                    return NetState.NotKept;
                }
            }

            private static readonly NewsstandRenewals Renewals = new NewsstandRenewals();

            // Newsstand's renewals in the Planner, and a cancelled subscription's last edition.
            private sealed class NewsstandRenewals : Planner.IPlannerSource
            {
                public string Id => "newsstand";

                public bool Available => Settings.SocialNewspaper && Settings.LedgerOnline && LedgerDirector.Instance != null && LedgerDirector.Instance.Online != null
                                         && SaveGameManager.Current != null;

                public void Collect(int fromDay, int toDay, Planner.PlannerList into)
                {
                    LedgerDirector d = LedgerDirector.Instance;
                    NewsstandState s = d.Online;
                    for (int i = 0; i < s.Subs.Length; i++)
                    {
                        OnlineSub x = s.Subs[i];
                        if (!x.Subscribed)
                        {
                            continue;
                        }
                        bool ends = x.Cancelled;
                        Planner.PlannerEntry e = into.Add(Id, ends ? 2 : 1, i, Planner.PlannerCategory.Money, ends ? x.PaidUntil : x.PaidUntil + 1);
                        if (e == null || !into.WantText)
                        {
                            continue;
                        }
                        string title = LedgerText.T(NewsstandCatalogue.NameKeys[i]), price = LedgerText.Money(d.OnlinePrice(i));
                        if (ends)
                        {
                            e.Title = LedgerText.Fill("reallife_ledger_online_plan_ends_title", "title", title);
                            e.What = LedgerText.Fill("reallife_ledger_online_plan_ends_what", "title", title);
                            continue;
                        }
                        e.Title = LedgerText.Fill("reallife_ledger_online_plan_renews_title", "title", title);
                        e.What = LedgerText.Fill("reallife_ledger_online_plan_renews_what", "title", title, "price", price);
                        Planner.PlannerText.Costs(e, d.OnlinePrice(i), price);
                        e.IfMissed = LedgerText.T("reallife_ledger_online_plan_renews_missed");
                    }
                }
            }

            // Bus stops, help-wanted boards and bike docks, which a kiosk keeps clear of.
            private static bool Taken(Vector3 at, float within)
            {
                float sqr = within * within;
                try
                {
                    List<TransitStop> stops = TransitMap.Stops;
                    for (int i = 0; i < stops.Count; i++)
                    {
                        if (stops[i] != null && CitySpots.Flat(stops[i].Sign - at) < sqr)
                        {
                            return true;
                        }
                    }
                    JobDirector jobs = JobDirector.Instance;
                    JobBoards boards = jobs != null ? jobs.HelpBoards : null;
                    for (int i = 0; boards != null && i < boards.Count; i++)
                    {
                        if (CitySpots.Flat(boards.At(i) - at) < sqr)
                        {
                            return true;
                        }
                    }
                    GarageDirector garage = GarageDirector.Instance;
                    BikePlaces bikes = garage != null && garage.Bikes != null ? garage.Bikes.Places : null;
                    IReadOnlyList<BikePlace> all = bikes != null ? bikes.All : null;
                    for (int i = 0; all != null && i < all.Count; i++)
                    {
                        if (all[i] != null && CitySpots.Flat(all[i].Position - at) < sqr)
                        {
                            return true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Fault("LedgerLinks.Taken", ex);
                }
                return false;
            }
        }
    }
}
