using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>One thing the group may buy, merge or do, listed on the Deals tab by the feature that owns it (<see cref="HoldingBridges.Targets"/>).</summary>
    public sealed class HoldingTarget
    {
        public int Kind;                // the draft kind it makes: a value from <see cref="HoldingCatalogue.ExtraKind"/> up, or one of <see cref="DraftKind"/>
        public string Key = string.Empty;       // what it is, for the owner to find again
        public string Name = string.Empty;
        public string Detail = string.Empty;    // one line: what it is
        public long Price;              // whole money at today's prices
        public string Where = string.Empty;     // the place to show on the map or to walk to, or empty
        public bool Blocked;            // it cannot be drafted now
        public string Why = string.Empty;

        // What the group's own purchases (a rival's business, a startup of the city) show on the Deals page; a feature outside the group leaves them empty.
        public string Seller = string.Empty;    // a rival's name, or the founder of a startup
        public long Daily;              // a business: its takings a day. A startup: its recurring revenue a month
        public int GrowthBp;            // a business: its takings this week against last week, basis points
        public long Assets;             // a business: the game's own price for taking it over. A startup: the cash it holds
        public long Base;               // the price of what is bought, before the advisers' fee
        public long Fee;                // the advisers' fee
        public long Back;               // what the player's own lines in a startup are paid back of the price
        public string Extra = string.Empty;     // a startup: its round and its field
        public int Multiple;            // a startup: times a year's revenue the price is read at
        public string Ref = string.Empty;       // a business: its rival's id of the game's, which it must still belong to at the signing
    }

    /// <summary>The tech firms of a company as the boards' talks read them.</summary>
    public sealed class BoardFirmPick
    {
        public int Firms, Capped;
        public string Place = string.Empty;     // the firm the talks are about; empty when the company has none
    }

    /// <summary>What the merger of two cap tables did: the cash paid, who holds what, what was folded. Whole money at today's prices.</summary>
    public sealed class BoardMade
    {
        public bool Ok;
        public string Why = string.Empty;       // a text key, when it was refused
        public long Cash, Accounts, Moved;
        public int PlayerAfter, Lines;
        public bool ControlLost;
        public string Name = string.Empty;
    }

    /// <summary>A rival's business as the game's own takeover prices it, read by the wiring from the rivals' lists (whole money at today's prices).</summary>
    public sealed class HoldingRival
    {
        public string Place = string.Empty, Business = string.Empty, Rival = string.Empty, RivalName = string.Empty;
        public long Daily;              // its mean takings a day over the game's last week of them
        public int GrowthBp;            // that week against the week before, basis points; 0 with under two weeks of figures
        public long Takeover;           // the game's own price for taking it over (revenue and assets)
        public long Refund;             // what the game would pay back if the lease were ended the moment it is taken over (its fittings at the selling rate and the deposit); 0 where unknown
        public int Culture;             // the Ventures sector of its type, as a subsidiary's culture
        public bool Refused;            // the game's own takeover would refuse it now (an office business without its diploma, a rival landlord's building)
    }

    /// <summary>A startup of the city as the Deals page offers it, read by the wiring from the venture part (whole money at today's prices).</summary>
    public sealed class HoldingStartup
    {
        public int Id, Market, Multiple, Customers;
        public string Name = string.Empty, Founder = string.Empty, Stage = string.Empty, Field = string.Empty;
        public long Mrr, Cash, Price, Back;
    }

    /// <summary>One of the player's tech firms a startup can be folded into: it has a live product in the startup's market.</summary>
    public sealed class HoldingFirm
    {
        public string Place = string.Empty, Name = string.Empty;
    }

    /// <summary>What buying a startup out did, as the venture part tells it: the player's own lines paid back, the customers that came over to a firm's product, and its name.</summary>
    public sealed class HoldingBought
    {
        public long Back, Moved;
        public string Product = string.Empty;
    }

    /// <summary>What the group asks of the rest of the mod, filled in by Wiring/HoldingLinks; each has a default, so the group works alone.</summary>
    public static class HoldingBridges
    {
        /// <summary>The staff of a business (by place) feel their mood move by points; returns how many were moved. Default: nobody.</summary>
        public static Func<string, int, int> Mood;

        /// <summary>True while the investors' board of one of the player's tech firms has a question open. Default: never.</summary>
        public static Func<bool> Question;

        /// <summary>True while a tax return of the player's is waiting late. Default: never.</summary>
        public static Func<bool> TaxLate;

        /// <summary>
        /// A feature outside the group adds the deals it offers: it appends <see cref="HoldingTarget"/> rows (made new, never kept). Several features may chain onto it; each calls
        /// the one before. Called when the Deals page is written, never a frame. Default: none.
        /// </summary>
        public static Action<List<HoldingTarget>> Targets;

        /// <summary>
        /// Drafts a deal a feature listed on the Deals page (a row of <see cref="Targets"/>): the feature makes the paper through <see cref="HoldingDirector.PutDraft"/> and returns true.
        /// Default: nothing is drafted.
        /// </summary>
        public static Func<HoldingTarget, bool> Draft;

        /// <summary>
        /// Signs a draft of a kind the group itself does not sign (a value from <see cref="HoldingCatalogue.ExtraKind"/> up, or the deals of the later stages), with a town hall held or not:
        /// returns the notice's key and its name and value pairs, or null to say it cannot be signed now. Called at the desk, after the group has checked its own rules (the seat, the
        /// strain, the cash). Default: null, so such a draft is refused.
        /// </summary>
        public static Func<HoldingDraft, bool, HoldingSigned> Sign;

        /// <summary>
        /// The price of a draft of such a kind now, whole money at today's prices, or -1 when what it is about is gone: the group compares it with the quote. Default: the quote stands.
        /// </summary>
        public static Func<HoldingDraft, long> Requote;

        /// <summary>The rivals' businesses the group may buy, the nearest to the HQ first, at most <see cref="HoldingCatalogue.TargetsMost"/>: appended to the list. Default: none.</summary>
        public static Action<string, List<HoldingRival>> RivalList;

        /// <summary>
        /// One rival's business as it stands now, or null when it is no longer that rival's (sold, closed, taken over). Takes the place, the rival's id and the business's name. Default: none.
        /// </summary>
        public static Func<string, string, string, HoldingRival> RivalNow;

        /// <summary>
        /// The game's own takeover of a rival's business at a price (whole money): its own checks and its own notice when it refuses, then the payment and BizMan's takeover. False when it was
        /// refused or could not be paid; nothing is changed then. Default: refused.
        /// </summary>
        public static Func<string, long, bool> RivalBuy;

        /// <summary>The startups of the city the group may buy out, the cheapest first, at most <see cref="HoldingCatalogue.TargetsMost"/>: appended to the list. Default: none.</summary>
        public static Action<List<HoldingStartup>> StartupList;

        /// <summary>One startup as it stands now, or null when it is gone (sold to a listed company, failed, listed) or held already. Default: none.</summary>
        public static Func<int, HoldingStartup> StartupNow;

        /// <summary>The company that bought a startup the city sold, or empty when it is not known. Default: empty.</summary>
        public static Func<int, string> StartupBuyer;

        /// <summary>The player's tech firms with a live product in a market, for a startup of that market to be folded into: appended to the list. Default: none.</summary>
        public static Action<int, List<HoldingFirm>> StartupFirms;

        /// <summary>
        /// Buys a startup out at a price (whole money, already taken from the player's cash): held as it was when the place is empty, or folded into the firm at the place. Null when it could not
        /// be done; the group gives the money back. Default: null.
        /// </summary>
        public static Func<int, long, string, HoldingBought> StartupBuy;

        /// <summary>
        /// A held startup's recurring revenue a month, whole money at today's prices; <see cref="HoldingCatalogue.HeldGone"/> (-1) when it is gone or no longer held outright,
        /// <see cref="HoldingCatalogue.HeldPaused"/> (-2) while the venture part cannot be read (it is switched off). Default: paused, so nothing is let go of.
        /// </summary>
        public static Func<int, long> HeldMonthly;

        /// <summary>True while the venture part runs, so that a startup it does not list is gone; false while it is off, when a paper for a startup waits. Default: true.</summary>
        public static Func<bool> StartupsRun;

        /// <summary>A held startup's dividend paid to the player (its name, whole money), taxed as a dividend. Default: nothing.</summary>
        public static Action<string, long> Dividend;

        /// <summary>
        /// True while one of the player's tech firms at a place has outside investors (a cap table with a venture firm or the public on it): such a firm is not merged.
        /// Default: never.
        /// </summary>
        public static Func<string, bool> Investors;

        /// <summary>True while a business at a place is one of the player's tech firms. Default: never.</summary>
        public static Func<string, bool> IsTech;

        /// <summary>True while the player's own cloud is open and sells to their firms: the hosting synergy has something to cheapen. Default: never.</summary>
        public static Func<bool> CloudUp;

        /// <summary>
        /// What the lab of a tech firm at a place earned in research points yesterday before any pooling, thousandths of a point; 0 for a business with no lab or while research is off. The pooled
        /// lab gives a lab a part of what the labs linked to it earn. Default: none, so the synergy is never active.
        /// </summary>
        public static Func<string, long> LabIncome;

        /// <summary>The group's desk sessions put into the sessions' registry (true) or taken out (false) as the group starts and stops. Default: nothing.</summary>
        public static Action<bool> Sessions;

        /// <summary>
        /// The business at a place has been let go by the player or by the group (sold, closed, moved over): a feature that holds records of it may drop them. Default: nothing.
        /// </summary>
        public static Action<string> Left;

        /// <summary>
        /// The tech firms among the businesses at some places, for the boards' talks: how many there are, how many have outside owners, and the one the talks are about (the one with
        /// outside owners, else the most valuable). Default: none, so no company can hold talks.
        /// </summary>
        public static Func<List<string>, BoardFirmPick> BoardPick;

        /// <summary>
        /// The plan of merging the cap table of the talks' joining firm into the running firm's at the talks' terms, from the cap tables and the firms' books. Null when it cannot
        /// be read. Default: none.
        /// </summary>
        public static Func<BoardTalks, BoardPlan> BoardPlanner;

        /// <summary>
        /// Makes the merger of two firms' cap tables at the talks' terms: pays the cash to the other firm's outside owners, makes one table, and folds product lines if asked.
        /// Default: refused.
        /// </summary>
        public static Func<BoardTalks, BoardMade> BoardMerge;

        /// <summary>
        /// True for a business whose tech firm stands on one cap table with another's since their boards merged them: its company is not split. The answer is null while the startups' part is off
        /// and cannot say, and the group then goes by what it kept (<see cref="HoldingRules.SharesTable"/>).
        /// </summary>
        public static Func<string, bool?> Joined;

        /// <summary>The Options' test: two of the market's listed companies merge now, as they do on their own days. The sentence that was told, or null when none could.</summary>
        public static Func<string> RivalMergerNow;

        public static void Reset()
        {
            BoardPick = null;
            BoardPlanner = null;
            BoardMerge = null;
            Joined = null;
            RivalMergerNow = null;
            Mood = null;
            Question = null;
            TaxLate = null;
            Targets = null;
            Draft = null;
            Sign = null;
            Requote = null;
            Sessions = null;
            Left = null;
            Investors = null;
            IsTech = null;
            CloudUp = null;
            LabIncome = null;
            RivalList = null;
            RivalNow = null;
            RivalBuy = null;
            StartupList = null;
            StartupNow = null;
            StartupBuyer = null;
            StartupFirms = null;
            StartupBuy = null;
            HeldMonthly = null;
            StartupsRun = null;
            Dividend = null;
        }
    }

    /// <summary>What signing a draft did: the notice that tells it, and the money it cost (whole money), for the log.</summary>
    public sealed class HoldingSigned
    {
        public string Key = string.Empty;
        public string[] Pairs = new string[0];
        public long Cost;
    }
}
