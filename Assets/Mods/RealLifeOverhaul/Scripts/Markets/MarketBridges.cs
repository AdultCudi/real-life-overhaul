using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.Ventures;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// What the stock market needs from the rest of the mod, set by Wiring/MarketLinks on every city load and put back by
    /// <see cref="Reset"/>; the market calls no other feature itself. Each is read when needed, never per frame.
    /// </summary>
    public static class MarketBridges
    {
        /// <summary>The city on a market day as the market reads it; null: a quiet city at today's price level.</summary>
        public static Func<int, MarketEnv> City;

        /// <summary>The game's named rivals: their names and the game's ids for them, in the same order.</summary>
        public static Action<List<string>, List<string>> Rivals;

        /// <summary>The save's old Ventures market, brought over once; null while Ventures is still opening its file, so ask again.</summary>
        public static Func<OldMarket> Old;

        /// <summary>Asked once a second: what happened since the last look, each told as MarketEngine.Event takes it.</summary>
        public static Action<Action<int, int, int>> Poll;

        /// <summary>The player's own businesses' takings and profit over the statement days from one day up to, not with, another.</summary>
        public static Func<int, int, OwnBooks> Books;

        /// <summary>
        /// The player's own businesses' statements over the days from one up to, not with, another, by business and by kind of cost (the company's page, Markets/MarketBreakdown);
        /// the same businesses and days <see cref="Books"/> reads. Known false: nothing read.
        /// </summary>
        public static Func<int, int, OwnMix> Mix;

        /// <summary>What the advisers and the auditors read of the player; null: nothing known.</summary>
        public static Func<ListingFacts> Facts;

        /// <summary>The places of the player's own businesses now, which a takeover would hand over.</summary>
        public static Action<List<string>> Businesses;

        /// <summary>One business handed over after a takeover: true once it is no longer the player's, false while it cannot be done.</summary>
        public static Func<string, string, bool> HandOver;

        /// <summary>A name for the player's company to begin with.</summary>
        public static Func<string> Name;

        /// <summary>The player's own businesses' takings by trade (MarketInputs.Trades), into the array, over the statement days from one day up to, not with, another.</summary>
        public static Action<int, int, long[]> TradeTakings;

        /// <summary>The names of the city's three largest banks, the largest first, each offering a certificate of deposit.</summary>
        public static Action<List<string>> Banks;

        /// <summary>The player's worth as the Finance app's Overview says it, counting nothing on the market; null: the game's alone.</summary>
        public static Func<long> NetWorth;

        /// <summary>An item's own wholesale price before any of the mod's (Economy/City); under nothing for one it has not read.</summary>
        public static Func<string, float> OwnWholesale;

        /// <summary>Whether the city's economy runs, and so writes the raw materials exchange's prices as the importers'.</summary>
        public static Func<bool> CityPrices;

        /// <summary>The exchange has set new prices at a close, or its option changed: the importers' prices written again.</summary>
        public static Action MaterialsFixed;

        /// <summary>The player's construction company's own takings over the days from one up to, not with, another; under nothing for none.</summary>
        public static Func<int, int, long> BuilderBooks;

        /// <summary>True when a rival builder (by its number) is owned now, the player's or another builder's: it has no business on the market.</summary>
        public static Func<int, bool> BuilderOwned;

        /// <summary>The founder dealt in a firm's shares: the stock, the shares (under nothing: sold), the price in cents,
        /// the money before commission and the commission.</summary>
        public static Action<int, long, int, long, long> FirmDealt;

        /// <summary>The founder dealt in the whole company's shares, or put money into the stake without shares: its name, the shares (under nothing: sold; nothing: money put in), the
        /// price in cents, the money after the reserve the deal moved, the commission with a short swing paid back, and the shares held before. The tax return follows.</summary>
        public static Action<string, long, int, long, long, long> CompanyDealt;

        /// <summary>A bid for the whole company won, every share the founder held paid: its name, the founder's shares, the shares in issue, the price in cents and the money.</summary>
        public static Action<string, long, long, int, long> CompanyTaken;

        public static void Reset()
        {
            FirmDealt = null;
            CompanyDealt = null;
            CompanyTaken = null;
            City = null;
            Rivals = null;
            Old = null;
            Poll = null;
            Books = null;
            Mix = null;
            Facts = null;
            Businesses = null;
            HandOver = null;
            Name = null;
            TradeTakings = null;
            Banks = null;
            NetWorth = null;
            OwnWholesale = null;
            CityPrices = null;
            MaterialsFixed = null;
            BuilderBooks = null;
            BuilderOwned = null;
        }
    }

        /// <summary>A stretch of the player's own businesses' statements: takings and profit in money, and the days found.</summary>
    public struct OwnBooks
    {
        public long Revenue, Profit;
        public int Days;
    }

        /// <summary>The old market's file as the wiring hands it over, and what to do once it is changed.</summary>
    public sealed class OldMarket
    {
        public VenturesFile File;

        /// <summary>Writes the file back into the save when it is not Ventures' live one.</summary>
        public Action Done;
    }
}
