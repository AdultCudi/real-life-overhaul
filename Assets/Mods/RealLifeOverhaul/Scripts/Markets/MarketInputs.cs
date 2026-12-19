using System;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// What everything in the city does to the market, by sector. A day's <see cref="MarketEnv"/> moves margins, growth and
    /// mood; an event moves prices at once by a "kick" that fades. A new source of news is an Event kind, its row in
    /// <see cref="EventKicks"/> and a line in Wiring/MarketLinks.
    /// </summary>
    public static class MarketInputs
    {
        private const int Sectors = (int)MarketSector.Count;

        /// <summary>Parts of the game's business type ids a listed company can share a trade with (CompanyDef.Trade).</summary>
        public static readonly string[] Trades =
        {
            "supermarket", "fruitandvegetable", "liquorstore", "coffeeshop", "fastfood", "clothing", "electronics", "appliance", "furniture", "jewelry", "giftshop",
            "bookstore", "florist", "hairdresser", "gym", "nightclub", "cinema", "theater", "casino", "lawfirm", "webdevelopment", "graphicdesign", "marketingagency",
            "recruitment", "cardealership", "gasstation", "movingservice", "warehouse", "wholesale", "importexport", "factory", "officesupply", "travelagency",
            "eventplanning", "hospital", "clinic", "interiorinstallation", "truckgarage", "bank", "construction"
        };

        // The tech sector's own business types (Tech/Firms/TechTypes), furnished as the web development agency: software
        // companies on the market, so a tech firm counts towards its owner's company's sector and competes as one.
        private static readonly string[] TechTypes = { "reallife:businesstype_softwarestudio", "reallife:businesstype_gamestudio", "reallife:businesstype_itconsultancy",
            "reallife:businesstype_cybersecurity", "reallife:businesstype_ailab", "reallife:businesstype_supportcompany" };
        private static readonly int TechTrade = Array.IndexOf(Trades, "webdevelopment");

        /// <summary>The trade the tech sector counts as: software. A data centre's takings, the cloud's among them, count in it though its building is a warehouse.</summary>
        public static int SoftwareTrade => TechTrade;

        /// <summary>The trade of one of the game's business types, by its id; -1 for one no listed company is in.</summary>
        public static int TradeOf(string businessType)
        {
            if (string.IsNullOrEmpty(businessType))
            {
                return -1;
            }
            for (int i = 0; i < Trades.Length; i++)
            {
                if (businessType.IndexOf(Trades[i], StringComparison.Ordinal) >= 0)
                {
                    return i;
                }
            }
            return Array.IndexOf(TechTypes, businessType) >= 0 ? TechTrade : -1;
        }

        public const double PlayerShareTaken = 0.5;      // of the player's takings in a trade, what is taken from the listed companies in it
        public const double CompetitionMost = 0.25;      // of one company's turnover, at most

        // Supply: margin bp for each tenth a kind of goods is dearer than usual (cheaper: the other way), by kind and sector.
        private static readonly int[][] SupplyMargin = Table(
            new[] { G(MarketSector.Groceries, -25), G(MarketSector.Restaurants, -30), G(MarketSector.Goods, -10) },                              // fresh produce
            new[] { G(MarketSector.Groceries, -30), G(MarketSector.Restaurants, -40), G(MarketSector.Goods, 15), G(MarketSector.Leisure, -10) }, // groceries and drink
            new[] { G(MarketSector.Stores, -25), G(MarketSector.Specialists, -30), G(MarketSector.Goods, 10) },                                  // clothing
            new[] { G(MarketSector.Specialists, -30), G(MarketSector.Stores, -10), G(MarketSector.Hardware, 25) },                              // electronics
            new[] { G(MarketSector.Stores, -20), G(MarketSector.Specialists, -20), G(MarketSector.Industry, 10), G(MarketSector.Construction, -10) },   // home and office
            new[] { G(MarketSector.Stores, -15), G(MarketSector.Logistics, 5) });                                                                // general goods

        public static int SupplyBp(in MarketEnv env, MarketSector sector)
        {
            if (env.Supply == null)
            {
                return 0;
            }
            int bp = 0;
            for (int k = 0; k < SupplyMargin.Length && k < env.Supply.Length; k++)
            {
                bp += (env.Supply[k] - 1000) * SupplyMargin[k][(int)sector] / 100;
            }
            return bp;
        }

        // The council's policies: margin bp for each step a lever is tightened, in the order of Civic's levers (policing,
        // traffic, business tax, trade levy, grants, rents, parking, transit, cleaning, night life, permits, events, wages).
        // Business tax moves the tax rate itself (MarketCatalogue.TaxPerStep), not a margin.
        private static readonly int[][] LeverMargin = Table(
            new[] { G(MarketSector.Services, 30), G(MarketSector.Stores, 10), G(MarketSector.Specialists, 10), G(MarketSector.Insurance, 15) },
            new[] { G(MarketSector.Transport, -20), G(MarketSector.Logistics, -25), G(MarketSector.Energy, -10), G(MarketSector.Stores, -10) },
            new Cell[0],
            new[] { G(MarketSector.Stores, -25), G(MarketSector.Specialists, -25), G(MarketSector.Logistics, -10), G(MarketSector.Groceries, -15) },
            new[] { G(MarketSector.Services, 10), G(MarketSector.Construction, 10), G(MarketSector.Software, 5) },
            new[] { G(MarketSector.Property, -60), G(MarketSector.Trusts, -80), G(MarketSector.Stores, 10), G(MarketSector.Restaurants, 10) },
            new[] { G(MarketSector.Stores, -15), G(MarketSector.Specialists, -15), G(MarketSector.Restaurants, -10), G(MarketSector.Transport, 15) },
            new[] { G(MarketSector.Transport, 40), G(MarketSector.Stores, 5) },
            new[] { G(MarketSector.Services, 25) },
            new[] { G(MarketSector.Leisure, -50), G(MarketSector.Restaurants, -20), G(MarketSector.Goods, -10) },
            new[] { G(MarketSector.Construction, -40), G(MarketSector.Property, -15), G(MarketSector.Trusts, -10) },
            new[] { G(MarketSector.Leisure, 20), G(MarketSector.Media, 15), G(MarketSector.Restaurants, 10) },
            new[] { G(MarketSector.Restaurants, -40), G(MarketSector.Groceries, -25), G(MarketSector.Stores, -25), G(MarketSector.Leisure, -25), G(MarketSector.Services, -30),
                G(MarketSector.Healthcare, -15) });

        public const int BusinessTaxLever = 2;

        public static int LeversBp(in MarketEnv env, MarketSector sector)
        {
            int bp = 0;
            for (int lever = 0; lever < LeverMargin.Length; lever++)
            {
                bp += env.Lever(lever) * LeverMargin[lever][(int)sector];
            }
            return bp;
        }

        public static double TaxRate(in MarketEnv env)
        {
            return MarketCatalogue.TaxRate + env.Lever(BusinessTaxLever) * MarketCatalogue.TaxPerStep;
        }

        // One-off moves of a sector at the next open, in bp: rain, a storm; a heat wave, a cold snap, ice; the street event
        // as the city's economy counts them (a market, the farmers' market, a parade, a protest, a fun run, a shoot, fireworks).
        private static readonly int[][] SkyKick = Table(
            new Cell[0],
            new[] { G(MarketSector.Stores, -8), G(MarketSector.Leisure, -10), G(MarketSector.Restaurants, -5), G(MarketSector.Transport, 5) },
            new[] { G(MarketSector.Insurance, -40), G(MarketSector.Transport, -30), G(MarketSector.Stores, -25), G(MarketSector.Leisure, -25), G(MarketSector.Power, 15),
                G(MarketSector.Construction, 15) });
        private static readonly int[][] SpellKick = Table(
            new Cell[0],
            new[] { G(MarketSector.Power, 25), G(MarketSector.Goods, 15), G(MarketSector.Leisure, 10), G(MarketSector.Groceries, 5), G(MarketSector.Healthcare, 5) },
            new[] { G(MarketSector.Power, 30), G(MarketSector.Water, 20), G(MarketSector.Energy, 20), G(MarketSector.Stores, -12), G(MarketSector.Transport, -10) },
            new[] { G(MarketSector.Transport, -30), G(MarketSector.Insurance, -25), G(MarketSector.Logistics, -20), G(MarketSector.Healthcare, 5) });
        private static readonly int[][] StreetKick = Table(
            new Cell[0],
            new[] { G(MarketSector.Groceries, 8), G(MarketSector.Restaurants, 10) },
            new[] { G(MarketSector.Groceries, 10), G(MarketSector.Restaurants, 6) },
            new[] { G(MarketSector.Restaurants, 12), G(MarketSector.Leisure, 15), G(MarketSector.Media, 5) },
            new[] { G(MarketSector.Stores, -15), G(MarketSector.Specialists, -10), G(MarketSector.Services, 5) },
            new[] { G(MarketSector.Restaurants, 8), G(MarketSector.Leisure, 10), G(MarketSector.Healthcare, 3) },
            new[] { G(MarketSector.Media, 20), G(MarketSector.Leisure, 5) },
            new[] { G(MarketSector.Restaurants, 12), G(MarketSector.Leisure, 15) });

        /// <summary>A sector's one-off move at the open, in bp, from the day's weather, street event and what was reported yesterday.</summary>
        public static int DayKickBp(in MarketEnv env, MarketSector sector)
        {
            int s = (int)sector;
            int bp = Row(SkyKick, env.Sky)[s] + Row(SpellKick, env.Spell)[s] + Row(StreetKick, env.Event)[s];
            bp += Capped(env.Crimes * CrimeKick[s], 20) + Capped(env.BreakIns * BreakInKick[s], 25) + Capped(env.Fires * FireKick[s], 30) + Capped(env.Accidents * AccidentKick[s], 15);
            return bp;
        }

        /// <summary>
        /// A sector's one-off move at the open apart into what made it, in bp: the sky, the spell, the street event, then the crimes, break-ins, fires and accidents reported
        /// yesterday (the parts of <see cref="DayKickBp"/>, which they add up to), so a move can be said to be the weather's or a fire's.
        /// </summary>
        public static void DayKickParts(in MarketEnv env, MarketSector sector, int[] into)
        {
            int s = (int)sector;
            into[0] = Row(SkyKick, env.Sky)[s];
            into[1] = Row(SpellKick, env.Spell)[s];
            into[2] = Row(StreetKick, env.Event)[s];
            into[3] = Capped(env.Crimes * CrimeKick[s], 20);
            into[4] = Capped(env.BreakIns * BreakInKick[s], 25);
            into[5] = Capped(env.Fires * FireKick[s], 30);
            into[6] = Capped(env.Accidents * AccidentKick[s], 15);
        }

        private static readonly int[] CrimeKick = Row(G(MarketSector.Services, 3), G(MarketSector.Stores, -2), G(MarketSector.Specialists, -2), G(MarketSector.Insurance, -1));
        private static readonly int[] BreakInKick = Row(G(MarketSector.Services, 5), G(MarketSector.Insurance, -5), G(MarketSector.Stores, -2));
        private static readonly int[] FireKick = Row(G(MarketSector.Insurance, -10), G(MarketSector.Construction, 5));
        private static readonly int[] AccidentKick = Row(G(MarketSector.Insurance, -4), G(MarketSector.Transport, -2), G(MarketSector.Healthcare, 1));

        private static int Capped(int bp, int most)
        {
            return bp > most ? most : bp < -most ? -most : bp;
        }

        /// <summary>
        /// What happened (MarketEvent.Kind); on the tape as a number, never renumber. Trade (A the company, B the move in
        /// millionths) and Volume (B shares) are a Going Public player's; Buzz is Flare's; Company is a tech news item;
        /// Builder is the construction game's news of a rival builder (A the builder, B BuilderMarket.Packed).
        /// </summary>
        public const int EventFire = 1, EventCrime = 2, EventBreakIn = 3, EventAccident = 4, EventPolicy = 5, EventElection = 6, EventStorm = 7, EventBuzz = 8, EventTrade = 9, EventVolume = 10,
            EventOwn = 11, EventCompany = EventOwn + (int)OwnAction.Count, EventBuilder = EventCompany + 1,
            EventSplit = EventBuilder + 1,   // a split by a board's own level, a consolidation or a founder's own (Extras): A the company, B the ratio, under nothing for old shares put together
            EventSegment = EventSplit + 1,   // a company's size segment changed at the quarter's review (MarketSegments): A the company, B the segment (MarketSize)
            EventCount = EventSegment + 1;

        public const int CompanyMicrosMost = 50000;   // millionths of the log price, either way

        /// <summary>In the millionths the tape keeps it in.</summary>
        public static int TradeMicros(double move)
        {
            double micros = Math.Round(move * 1000000.0);
            return micros > 1000000.0 ? 1000000 : micros < -1000000.0 ? -1000000 : (int)micros;
        }

        // A sector's move in bp the moment the market hears of an event; a buzz moves only its trade's sector (BuzzKickBp).
        private static readonly int[][] EventKicks = Table(
            new Cell[0],
            new[] { G(MarketSector.Insurance, -12), G(MarketSector.Construction, 4) },
            new[] { G(MarketSector.Services, 3), G(MarketSector.Stores, -2), G(MarketSector.Insurance, -1) },
            new[] { G(MarketSector.Services, 5), G(MarketSector.Insurance, -5), G(MarketSector.Stores, -2) },
            new[] { G(MarketSector.Insurance, -4), G(MarketSector.Transport, -2) },
            new Cell[0],
            new Cell[0],
            new[] { G(MarketSector.Insurance, -25), G(MarketSector.Transport, -15), G(MarketSector.Stores, -10), G(MarketSector.Power, 8) },
            new Cell[0]);

        public const int ElectionKickBp = 30;            // the whole market when an election is counted: the doubt is over
        public const int FireTradeKickBp = -60;          // a listed company in the trade of a business that burned
        public const int BuzzKickBp = 25;                // the sector of a trade social media buzzes about, at most, either way

        /// <summary>A buzz's move of a sector in bp: A the trade, B which way, for the sector of the trade's listed companies.</summary>
        public static int BuzzBp(in MarketEvent e, MarketSector sector, MarketSector tradeSector)
        {
            return e.Kind == EventBuzz && sector == tradeSector ? Capped(Math.Sign(e.B) * BuzzKickBp, BuzzKickBp) : 0;
        }

        /// <summary>A policy has no move: it is priced as part of the business.</summary>
        public static int EventBp(in MarketEvent e, MarketSector sector)
        {
            if (e.Kind == EventPolicy)
            {
                return 0;
            }
            if (e.Kind == EventElection)
            {
                return ElectionKickBp;
            }
            return e.Kind > 0 && e.Kind < EventKicks.Length ? EventKicks[e.Kind][(int)sector] : 0;
        }

        /// <summary>How much a sector's turnover follows the districts' income, per cent.</summary>
        public static readonly int[] IncomeShare = Row(G(MarketSector.Stores, 60), G(MarketSector.Specialists, 80), G(MarketSector.Restaurants, 70), G(MarketSector.Leisure, 90),
            G(MarketSector.Goods, 30), G(MarketSector.Groceries, 20), G(MarketSector.Property, 40), G(MarketSector.Banks, 30), G(MarketSector.Media, 40), G(MarketSector.Transport, 30),
            G(MarketSector.Trusts, 40));

        private struct Cell
        {
            public MarketSector Sector;
            public int Bp;
        }

        private static Cell G(MarketSector sector, int bp)
        {
            return new Cell { Sector = sector, Bp = bp };
        }

        private static int[] Row(params Cell[] cells)
        {
            var row = new int[Sectors];
            for (int i = 0; cells != null && i < cells.Length; i++)
            {
                row[(int)cells[i].Sector] += cells[i].Bp;
            }
            return row;
        }

        private static int[][] Table(params Cell[][] rows)
        {
            var table = new int[rows.Length][];
            for (int r = 0; r < rows.Length; r++)
            {
                table[r] = Row(rows[r]);
            }
            return table;
        }

        private static int[] Row(int[][] table, int index)
        {
            return index > 0 && index < table.Length ? table[index] : table[0];
        }
    }
}
