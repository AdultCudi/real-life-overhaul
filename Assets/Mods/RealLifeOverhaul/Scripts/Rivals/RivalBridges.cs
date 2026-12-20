using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Rivals
{
    /// <summary>A rival's holding as the market has it: listed here, its shares, the player's, the most one holder may have, its price in cents.</summary>
    public delegate bool HoldingLook(int stockId, out long shares, out long held, out long most, out int midCents);

    /// <summary>A rival's offer to the player's most skilled employee: who and where; false with nobody to offer it to.</summary>
    public delegate bool RivalOffer(string rival, int premiumPermille, out string name, out string business);

    /// <summary>The City Ledger's front page of the rich list, as words.</summary>
    public sealed class RichListPage
    {
        public int Day;
        public string Header = string.Empty, EarLeftLabel = string.Empty, EarLeft = string.Empty, EarRightLabel = string.Empty, EarRight = string.Empty;
        public string DateMiddle = string.Empty, DateRight = string.Empty, Kicker = string.Empty, Headline = string.Empty, Stand = string.Empty, Byline = string.Empty, Body = string.Empty;
        public string NoticeHead = string.Empty, Notice = string.Empty;
        public readonly List<string> Labels = new List<string>(3);
        public readonly List<List<string>> Texts = new List<List<string>>(3);
        public readonly List<string> BoxLabels = new List<string>(2);
        public readonly List<List<string>> BoxLines = new List<List<string>>(2);
    }

    /// <summary>
    /// What the rival tycoons ask of the rest of the mod, set by Wiring/RivalLinks: every move goes through the feature
    /// that owns what it touches, and a bridge left unset makes its kind of move come to nothing.
    /// </summary>
    public static class RivalBridges
    {
        // ---- what the city is
        /// <summary>A line on what a tycoon (by index) has given to the city's charities this year; empty for nothing (Giving). Default: none.</summary>
        public static Func<int, string> GivingLine;
        /// <summary>A line on a tycoon (by index) who is off sick or in hospital; empty while they are well (Health). Default: none.</summary>
        public static Func<int, string> HealthLine;
        /// <summary>A line on the health plan a tycoon (by index) holds and what it has paid of their hospital bills this year; empty for none (Insurance). Default: none.</summary>
        public static Func<int, string> CoverLine;
        /// <summary>A line on the pet goods a tycoon (by index) sells in their shops, or their dog in the city's show ring; empty for none (Pets). Default: none.</summary>
        public static Func<int, string> PetLine;
        /// <summary>A line on the parking space a tycoon (by index) holds in a building's car park; empty for none (ParkSpaces). Default: none.</summary>
        public static Func<int, string> SpaceLine;
        /// <summary>A line on what supply has done to a tycoon's (by index) outlets this month; empty for nothing (Suppliers). Default: none.</summary>
        public static Func<int, string> SupplyLine;
        /// <summary>What a tycoon (by index) holds on the stock market beside their holding: units of the fund, blocks, an arm they listed (Markets/Extras). Default: none.</summary>
        public static Func<int, string> MarketLine;
        /// <summary>
        /// A tycoon's (by index) announced purchase of shares comes: a block of a listed company for the sum, bought through the market. True if one was
        /// bought. Default: nothing is.
        /// </summary>
        public static Func<int, long, bool> Shares;
        /// <summary>A line on the car a tycoon (by index) drives and where they tend to be found; empty for nothing (RivalsSeen). Default: none.</summary>
        public static Func<int, string> SeenLine;
        /// <summary>A tycoon's (by index) head office as one line, the address and the district; empty with none (RivalsSeen). Default: none.</summary>
        public static Func<int, string> HeadLine;
        /// <summary>Show on map for a tycoon's head office, by index: the game's own destination marker. False if it could not be shown (RivalsSeen). Default: nothing.</summary>
        public static Func<int, bool> ShowHead;
        /// <summary>A line on who leads a tycoon's holding (by index), their age and what the last handover cost; empty for nothing (Dynasty). Default: none.</summary>
        public static Func<int, string> DynastyLine;
        /// <summary>The player's net worth as the Finance app shows it. Default: the game's own figure.</summary>
        public static Func<long> Worth;
        /// <summary>The city's cycle: 0 boom, 1 steady, 2 slowdown, 3 recession (Economy/City). Default: steady.</summary>
        public static Func<int> Cycle;
        /// <summary>The playthrough's id the stock market keeps, for a new file's seed. Default: none (the money is used).</summary>
        public static Func<ulong> Playthrough;

        // ---- the rivals' own businesses (RivalFirms): what the city's landlords have been asking, and a rival's renewal told to the company that sets that trend
        /// <summary>What the city's landlords have been asking at a renewal, per mille. Default: nothing known (the landlord's own draw alone).</summary>
        public static Func<int> LeaseTrend;
        /// <summary>A rival's lease renewed in a district with this rise, per mille over its rent. Default: nobody is told.</summary>
        public static Action<string, int> LeaseRenewed;
        /// <summary>Parties: the outlets' staff events of a day, by the rule the player's are held by: the file, the day and the price level in, what was paid (already off the fortunes)
        /// out.</summary>
        public static Func<RivalFile, int, int, long> StaffEvents;
        /// <summary>Parties: the paper's pieces about the outlets' staff events for a morning, added to the list, so many at most; how many were added.</summary>
        public static Func<int, List<NewsItem>, int, int> StaffEventsPaper;

        // ---- the stock market (Markets)
        /// <summary>The market runs on this machine on its own (not following another player's). Default: no.</summary>
        public static Func<bool> MarketHere;
        /// <summary>The player's company is listed and trading. Default: no.</summary>
        public static Func<bool> Listed;
        /// <summary>Days the player's company has traded on the market (the market's own listing day); -1 while it is not listed.</summary>
        public static Func<int> CompanyDays;
        /// <summary>The market's year in days (60 to 365, as the save was started).</summary>
        public static Func<int> YearDays;
        /// <summary>A holding (stock id) listed now, sized by its tycoon's fortune in dollars; true if listed, or already was.</summary>
        public static Func<int, long, bool> ListHolding;
        /// <summary>A holding with no tycoon in play leaves the market at its price, the player's shares paid out at it. True if it did.</summary>
        public static Func<int, bool> DelistHolding;
        public static HoldingLook Holding;
        /// <summary>A rival's holding (its stock id) buys a block of the player's company and presses its board. True if it did.</summary>
        public static Func<int, bool> Stake;
        /// <summary>A rival's holding (its stock id) bids for the player's company. True if the bid stands.</summary>
        public static Func<int, bool> Bid;
        /// <summary>The player takes a holding (stock id) over for the cost: paid from cash, the holding off the market. True if done.</summary>
        public static Func<int, long, bool> TakeOver;
        /// <summary>Opens the Stocks app on a company (its stock id).</summary>
        public static Action<int> OpenStock;

        // ---- business pressure (Business)
        public static Func<bool> IssuesOn;
        /// <summary>Business pressure's own smear at the player's business at a place. True if it started.</summary>
        public static Func<string, bool> Smear;
        /// <summary>An inspection (or a licence check) called in at the player's business at a place. True if one started.</summary>
        public static Func<string, bool> Inspect;
        /// <summary>The business at a place has its customers written again now (business pressure's one writer).</summary>
        public static Action<string> Footfall;

        // ---- the company (Economy/Company)
        public static Func<bool> StaffOn;
        public static RivalOffer Offer;
        /// <summary>The player has a campaign running today at a business, hired on Flare or booked from the company. Default: no.</summary>
        public static Func<bool> CampaignOn;

        // ---- the courts (Justice)
        public static Func<bool> CourtOn;
        /// <summary>A rival's civil claim (the amount, the claimant's name). Its number in the court's books, or 0.</summary>
        public static Func<long, string, int> Sue;
        /// <summary>A claim not yet judged withdrawn (a test put back). True if there was one.</summary>
        public static Func<int, bool> Withdraw;

        // ---- property (Economy/Estate)
        /// <summary>The buildings' values written again now, with a buying up's premium (EstateDirector.Revalue).</summary>
        public static Action Revalue;

        // ---- Standing (Fame)
        /// <summary>Points on the customers' reputation, for a piece in the paper.</summary>
        public static Action<int> Customers;

        // ---- the City Ledger (Ledger)
        public static Func<bool> PaperOn;
        /// <summary>The rich list as a page of the City Ledger, opened now. False if the paper cannot show it yet.</summary>
        public static Func<RichListPage, bool> ShowList;

        // ---- the Finance app (Economy/Finance)
        /// <summary>Opens the Finance app on the rivals' page.</summary>
        public static Action Open;

        // ---- the game's rival businesses (RivalSeatsGame): the crew and rent an outlet stands on
        public static IRivalSeats Seats;

        public static void Reset()
        {
            Seats = null;
            GivingLine = null;
            HealthLine = null;
            CoverLine = null;
            PetLine = null;
            SpaceLine = null;
            SupplyLine = null;
            MarketLine = null;
            Shares = null;
            SeenLine = null;
            HeadLine = null;
            ShowHead = null;
            DynastyLine = null;
            LeaseTrend = null;
            LeaseRenewed = null;
            Worth = null;
            Cycle = null;
            Playthrough = null;
            MarketHere = null;
            Listed = null;
            CompanyDays = null;
            YearDays = null;
            ListHolding = null;
            DelistHolding = null;
            Withdraw = null;
            Revalue = null;
            Holding = null;
            Stake = null;
            Bid = null;
            TakeOver = null;
            OpenStock = null;
            IssuesOn = null;
            Smear = null;
            Inspect = null;
            Footfall = null;
            StaffOn = null;
            Offer = null;
            CampaignOn = null;
            CourtOn = null;
            Sue = null;
            Customers = null;
            PaperOn = null;
            ShowList = null;
            Open = null;
        }

        /// <summary>A bridge's answer, or the default when it is not set.</summary>
        public static bool Ask(Func<bool> bridge) => bridge != null && bridge();
    }
}
