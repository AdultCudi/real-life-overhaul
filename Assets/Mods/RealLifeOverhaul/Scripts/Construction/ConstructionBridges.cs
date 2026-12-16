using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealLifeOverhaul.Construction
{
    /// <summary>A design of the city's own that fits some ground, as the copy engine lists it (Scripts/NewBuildings).</summary>
    public struct DesignChoice
    {
        public string Name;
        public string Size;
        public int Version;
        public string Type;
        public float Height;    // m
        public float Width;     // m along its door's side
        public float Depth;     // m back from it
        public int TotalSqm;    // the floor area of the city's own building it is measured on
        public string Look;     // a corner building's model worn over it (Scripts/Corners), or null for the design's own look
        public string LookKey;  // that corner building's name, a text key
        public float LookX;     // m: where it stands, its root at the street corner
        public float LookZ;
        public int LookYaw;     // degrees: its turn to the corner's two streets
    }

    /// <summary>A corner building the corner buildings offer a corner site (Scripts/Corners): its model, where it stands, and the ground of the game's building beneath it.</summary>
    public struct CornerOffer
    {
        public string Look;          // the model's prop id
        public string NameKey;       // its name, a text key
        public int Uses;             // bits of the BuildUse values it is offered for
        public float X, Z;           // m: its root, the street corner
        public int Yaw;              // degrees: 0, 90, 180 or 270
        public float CopyX, CopyZ;   // m: the middle of the ground the game's building beneath it stands on
        public float CopyWidth;      // m along the site's street
        public float CopyDepth;      // m back from it
        public float Height;         // m: its body's height, the storeys the plans count
    }

    /// <summary>A lot's height zone as the construction game reads it (Scripts/Uptown/HeightRules): none while Storeys is 0.</summary>
    public struct ZoneView
    {
        public int Storeys;     // the storeys the construction game allows on the lot's block, before the permits policy
        public float Cap;       // m: the height the looks of its block's buildings keep to
        public string NameKey;  // the tier's name, a text key ("Low rise block")
    }

    /// <summary>What a site of the city's programme is, for a tender: its kind, address, hours and place.</summary>
    public struct SiteFacts
    {
        public int Id;
        public int Kind;        // the programme's kind (Civic's SiteKind)
        public string Street;
        public int Number;
        public float Hours;     // its working hours
        public float Done;
        public Vector3 At;
        public int Contractor;
        public bool Known;      // the site is in the programme
        public bool Mine;       // the refit the player ordered for their own shop
    }

    /// <summary>One of the district's buildings standing at this load, as redevelopment reads it (the new district's own buildings).</summary>
    public struct StandingView
    {
        public string Lot;          // its own lot, its address's
        public string Street;
        public int Number;
        public string Size;         // the game's structure it stands as
        public int Version;
        public string Type;
        public string Design;       // the look it wears
        public int Storeys;         // storeys of floor area its record has now
        public int SizeSqm;         // one storey of its size
        public int Sqm;             // its floor area at this load
        public int Height;          // m: its look's height
        public string[] Over;       // the other lots it stands over, or null
        public bool Finished;       // finished by the construction game
        public bool Kept;           // one of the district's own places: never redeveloped
    }

    /// <summary>A show flat's design as the construction game reads it (Scripts/Designs, scored by Scripts/Interiors).</summary>
    public struct ShowDesignView
    {
        public string Id;          // Designs' id for it, kept in the project's line
        public string Name;        // in the player's language: the game's design and its finish
        public string Size;        // the game's size id of the apartment structure it stands on
        public int Version;
        public int Sqm;            // that structure's floor area
        public string Design;      // the game's design's file name, laid by the floors core
        public int Interior;       // the game's interior score of its walls and floors
        public int Decor;          // Interiors' decor score of its pieces
        public long Furniture;     // its pieces at the game's market prices
        public long Fee;           // the installation firm's fee
        public int Pieces;
        public Func<string, bool> Keeps;   // the pieces of the game's design it keeps, by their id
    }

    /// <summary>
    /// What the construction game asks of the rest of the mod, each with a default so it works alone; Wiring/Wiring.ConstructionLinks
    /// fills them in. The district's lots and buildings (Scripts/Uptown), the city's sites (Scripts/Civic), the copy engine's
    /// designs (Scripts/NewBuildings), the credit side and the raw materials exchange (Economy, Markets), the record, the
    /// courts, Flare and Standing, the weather, the trades' careers (Scripts/BuildTrades), and the stock market's builders and
    /// futures (Scripts/Markets). Each is asked on an hour, a day, a page or a press, never per frame.
    /// </summary>
    public static class ConstructionBridges
    {
        /// <summary>What the city's people bring the company now, thousandths of the anchor day's (the living population); 0 for none, as before. Default: none.</summary>
        public static Func<BuildDemand, int> People;

        // ------------------------------------------------------------------ the district

        /// <summary>The district's lots at this load, into the caller's list (cleared). Default: none, so no land is for sale.</summary>
        public static Action<List<LotView>> Lots;

        /// <summary>Changes whenever a lot opens, closes or holds a building now. Default: never.</summary>
        public static Func<int> LotsStamp;

        /// <summary>
        /// The height zone of a lot's block (Uptown's HeightRules, with its option on): the storeys it allows, the metres its looks keep to and its name;
        /// a zone of no storeys where the lot has none. Default: none.
        /// </summary>
        public static Func<string, ZoneView> LotZone;

        /// <summary>The storeys a height tier allows (0 Low, 1 Mid), with the zones' option on; 0 with it off. Only for the council page's words. Default: 0.</summary>
        public static Func<int, int> TierStoreys;

        /// <summary>True while the district is a district of the game's at this load. Default: no.</summary>
        public static Func<bool> DistrictLives;

        /// <summary>True when a building of the district stands on a lot, or one finished waits to stand (for a moment nobody sees it, or the next load). Default: no.</summary>
        public static Func<string, bool> LotTaken;

        /// <summary>True when a building of the district stands on a lot at this load. Default: no.</summary>
        public static Func<string, bool> LotBuilt;

        /// <summary>True for a lot of an earlier plan of the district's, which is no more: what a save holds on it is retired. Default: none.</summary>
        public static Func<string, bool> LotRetired;

        /// <summary>True when a lot of the district takes a building of one of the game's sizes (its class's sizes). Default: any size.</summary>
        public static Func<string, string, bool> SizeTaken;

        /// <summary>The price a square metre of the land of the district a lot is in (its base price times its real estate multiplier, at its market level). Default: not known.</summary>
        public static Func<string, double> LandPrice;

        /// <summary>
        /// A finished building handed to the district, the player's or the city's: it stands at once when nobody sees its ground,
        /// else at the next black screen (from the next load only in a session).
        /// </summary>
        public static FinishCall Finish;

        public delegate bool FinishCall(string lot, string design, string size, int version, string type, int storeys, bool player, double price, string look, out string why);

        /// <summary>A finished building handed to the district standing over a site's other spaces as well as its first: one building, one address. Default: none.</summary>
        public static FinishOverCall FinishOver;

        public delegate bool FinishOverCall(string lot, IList<string> over, string design, string size, int version, string type, int storeys, bool player, double price, string look,
                                            out string why);

        /// <summary>
        /// A block of the player's on a lot whose last flat is sold given to its residents: the district's record the city's, the player's
        /// deed gone as the game's own sale leaves a building. Null when done, else why not (a session, not standing). Default: refused.
        /// </summary>
        public static Func<string, string> ToResidents;

        /// <summary>
        /// A block on a lot handed over on a day (the second) that an earlier version gave its residents though flats were unsold, the
        /// player's again: the district's record theirs, their deed written at the price (the third), the landlord named for it gone.
        /// Null when done, else why not (another building's record, a session, not standing). Default: refused.
        /// </summary>
        public static Func<string, int, double, string> GiveBack;

        // ------------------------------------------------------------------ the corner buildings (Scripts/Corners)

        /// <summary>
        /// The corner buildings that stand on a corner site's ground (plans/build-mode.md section 12), into the caller's list (cleared): each
        /// model that fits it, turned to its two streets, with the ground the game's building beneath it takes. Default: none.
        /// </summary>
        public static CornerOffersCall CornerOffers;

        public delegate void CornerOffersCall(CellCorner ground, List<CornerOffer> into);

        /// <summary>A corner building's name in the player's language by its model's id, or null for none. Default: none.</summary>
        public static Func<string, string> CornerName;

        /// <summary>The spaces of the district's grid a size and version takes, 0 for one off the grid. Default: none known.</summary>
        public static Func<string, int, int> SpacesOf;

        /// <summary>The district's building standing at an address at this load. Default: none, so nothing of the district is redeveloped.</summary>
        public static StandingRead StandingAt;

        public delegate bool StandingRead(string street, int number, out StandingView building);

        /// <summary>The district's building standing on a lot (its own) at this load. Default: none.</summary>
        public static LotStandingRead StandingOn;

        public delegate bool LotStandingRead(string lot, out StandingView building);

        /// <summary>A standing building knocked down now, its records let go for good and its lots cleared: null when done, else why not. Default: refused.</summary>
        public static Func<string, string> Demolish;

        /// <summary>True for a lot whose building was knocked down and on which nothing has been finished since. Default: no.</summary>
        public static Func<string, bool> Cleared;

        /// <summary>A standing building's look hidden while it comes down behind its wrap, or shown again. Default: nothing.</summary>
        public static Func<string, bool, bool> HideLook;

        /// <summary>Every one of the district's buildings standing at this load, into the caller's list (cleared). Default: none.</summary>
        public static Action<List<StandingView>> StandingAll;

        /// <summary>The holdings of the rival tycoons in play, into the caller's list (cleared): the city's other developers. Default: none.</summary>
        public static Action<List<string>> Holdings;

        /// <summary>A district building on a lot given so many storeys of floor area in all, its look its own: null when done, else why not. Default: none.</summary>
        public static Func<string, int, string> Extend;

        /// <summary>A district building on a lot made another use, a game building type its structure takes: null when done, else why not. Default: none.</summary>
        public static Func<string, string, string> Convert;

        /// <summary>
        /// The city's growth started a building in a district (0 Uptown, 1 Cedar Heights) of a use (BuildUse) and so many m2 of floor: the living population
        /// counts the year's homes and offices started against those it wants.
        /// </summary>
        public static Action<int, int, int> GrowthStarted;

        /// <summary>The unit of the city's building on a lot let to its tenant now (a grown building's, plans/growables.md): null when done, else why not. Default: refused.</summary>
        public static Func<string, string> LetUnit;

        /// <summary>A district building's traffic lowered by so many points for its poor condition (0: its own again); false when none stands. Default: nothing.</summary>
        public static Func<string, int, bool> Retraffic;

        /// <summary>A rival builder's office (its index among the city's contractors) as the game writes its address, or null when it has none standing at this load. Default: none.</summary>
        public static Func<int, string> RivalOffice;

        /// <summary>The game's own destination set at a rival builder's office; false when it has none standing. Default: no.</summary>
        public static Func<int, bool> RivalOfficeGo;

        /// <summary>The rival builder whose office the player is inside now, while it may receive them (its own, nobody's to rent or own); -1 elsewhere. Default: none.</summary>
        public static Func<int> RivalHere;

        /// <summary>The rival builder whose standing office's door is nearest a point on the ground (m); -1 when none stands. Default: none.</summary>
        public static Func<float, float, int> RivalNearest;

        // ------------------------------------------------------------------ the copy engine

        /// <summary>A building's footprint as the copy engine measures it, with its slack round it: m along its door's side and back from it. Default: not known.</summary>
        public static FootprintCall Footprint;

        /// <summary>
        /// How high the building at an address stands now, m over its ground, without what stands on its roof: any building's of the city, also one the copy engine never copies and with
        /// the copies switched off. 0 while it cannot be read. Default: not known.
        /// </summary>
        public static Func<string, int, float> StandingHeight;

        public delegate bool FootprintCall(string street, int number, out float width, out float depth);

        /// <summary>The designs that fit ground for a type of the game's, the best covering first; false while they are being looked through. Default: none.</summary>
        public static DesignList Designs;

        public delegate bool DesignList(float width, float depth, string type, int most, List<DesignChoice> into);

        // ------------------------------------------------------------------ the city's sites

        /// <summary>A new building's site on a lot's ground: its middle, yaw, width and depth, storeys, contractor and hours. The site's id, or 0 with why.</summary>
        public static PlotStart StartPlot;

        public delegate int PlotStart(Vector3 middle, int yaw, int width, int depth, int storeys, int contractor, int hours, out string why);

        /// <summary>A car park's works on a lot's ground: its middle, yaw, width and depth (whole metres), contractor and hours (the storeys are not used). The site's id, or 0 with why.</summary>
        public static PlotStart StartLot;

        /// <summary>A car park has stood in play on a ground (x and z from, to): the works' props on it come down in the same moment, so the works and the car park are never seen together.</summary>
        public static Action<float, float, float, float> GroundGiven;

        /// <summary>A site of a kind at one of the city's buildings (a rebuild, a scaffold), the player's own or a contractor's. The site's id, or 0 with why.</summary>
        public static WorksStart StartWorks;

        public delegate int WorksStart(string street, int number, int kind, bool mine, int contractor, int hours, out string why);

        /// <summary>What a site of the programme is now. Default: not known.</summary>
        public static Func<int, SiteFacts> Site;

        /// <summary>Every site of the programme now, into the caller's list (cleared): build mode's plots under construction. Default: none.</summary>
        public static Action<List<SiteFacts>> AllSites;

        /// <summary>A site's contractor set (a rival who won its tender). Default: nothing.</summary>
        public static Action<int, int> SetContractor;

        /// <summary>A site's works set to so many of its hours done (a project's site set out again where its works had reached). Default: nothing.</summary>
        public static Action<int, float> SiteDone;

        /// <summary>A site handed over now, its works done. False for one not in the programme. Default: no.</summary>
        public static Func<int, bool> FinishSite;

        /// <summary>A site taken out of the programme with nothing handed over. Default: no.</summary>
        public static Func<int, bool> DropSite;

        /// <summary>How many sites the programme holds now, every builder's included. Default: none.</summary>
        public static Func<int> SiteCount;

        /// <summary>Test: a site of the programme moves on to its next stage now; false once its last has handed it over. Default: no.</summary>
        public static Func<int, bool> AdvanceSite;

        /// <summary>Test: whether a lot's ground is clear of buildings, with the ground's height at its middle. Default: no.</summary>
        public static GroundCall Ground;

        public delegate bool GroundCall(Vector3 middle, int yaw, int width, int depth, out float ground);

        /// <summary>Where the council's permits policy stands, -1 to 1. Default: 0.</summary>
        public static Func<int> Permits;

        // ------------------------------------------------------------------ the city's council and its courts

        /// <summary>A change of the permits policy on its way (its position and day) and the next election's day; false for no change. Default: none.</summary>
        public static CodeChange CodeAhead;

        public delegate bool CodeChange(out int position, out int day, out int election);

        /// <summary>The day the city's one council next hears planning business, from a day. Default: a Thursday's sitting (LandRules.CouncilDay).</summary>
        public static Func<int, int> CouncilDay;

        /// <summary>The council hears a zoning application: 1 carried, 0 refused, -1 before it still (a meeting the player sits in). Default: the planners' own odds.</summary>
        public static CouncilHearing Council;

        public delegate int CouncilHearing(string lot, int lotClass, int use, int suit, int reputation, bool now, out int ayes, out int noes);

        /// <summary>A civil claim the company brings for a debt: the amount, the defendant in words, its strength in thousandths. Its number, or 0. Default: none.</summary>
        public static Func<long, string, int, int> Sue;

        /// <summary>Where a claim the company brought stands: -1 before the court, 1 won (paid), 0 lost, -2 not known. Default: not known.</summary>
        public static Func<int, int> SuitResult;

        /// <summary>A civil claim against the player for a debt of the company's: the amount, the claimant, what it is for. Its number, or 0. Default: none.</summary>
        public static Func<long, string, string, int> Unpaid;

        /// <summary>A case opened for bid rigging that came out: the cut taken. Its number, or 0. Default: none.</summary>
        public static Func<long, int> BidRigging;

        /// <summary>Test: a case (0), a claim against the player (1) or a claim of the company's (2) taken back unheard. Default: no.</summary>
        public static Func<int, int, bool> Withdraw;

        /// <summary>The player's followers on Flare, for the city's vote on the building of the year. Default: none.</summary>
        public static Func<int> Followers;

        /// <summary>True while the courts take cases and claims (the justice system running). Default: no.</summary>
        public static Func<bool> CourtOpen;

        /// <summary>Test: the court hears one claim of the company's now; false for none to hear. Default: no.</summary>
        public static Func<int, bool> HearClaim;

        // ------------------------------------------------------------------ money

        /// <summary>The business loan's rate at the player's rating, per cent a year; NaN for none. Default: none.</summary>
        public static Func<double> BusinessRate;

        /// <summary>The bank that lends, by name. Default: none (the text says "the bank").</summary>
        public static Func<string> BankName;

        /// <summary>Tells the credit file of a loan drawn (0, with the amount) or repaid in full (1). Default: nothing.</summary>
        public static Action<int, int> Credit;

        /// <summary>
        /// A raw material's move on the exchange against its own price at the city's price level (by the exchange's name),
        /// since a load's list price already follows the price level; NaN for none. Default: none.
        /// </summary>
        public static Func<string, double> MaterialFactor;

        // ------------------------------------------------------------------ the record, the courts, the paper, Standing

        /// <summary>True while a conviction counts against the player. Default: no.</summary>
        public static Func<bool> Record;

        /// <summary>True while the player has a lawyer of their own. Default: no.</summary>
        public static Func<bool> Lawyer;

        /// <summary>A civil claim filed against the player for faults: the amount, the claimant's name, the building. Its number, or 0. Default: none.</summary>
        public static Func<long, string, string, int> Claim;

        /// <summary>The day a claim against the player (its number) must be answered by while the court has it; -1 once it has not. Default: -1.</summary>
        public static Func<int, int> ClaimDue;

        /// <summary>A case opened for a bribe to an inspector that came out: the amount. Its number, or 0. Default: none.</summary>
        public static Func<int, int> Bribery;

        /// <summary>The player's own moment on Flare: the place and the building's name (an opening). Default: nothing.</summary>
        public static Action<string, string> Opened;

        /// <summary>Standing moved: points of recognition, and whether it is a scandal. Default: nothing.</summary>
        public static Action<int, bool> Standing;

        /// <summary>True while a storm is on (damage to a frame). Default: no.</summary>
        public static Func<bool> Storm;

        // ------------------------------------------------------------------ the trades' careers

        /// <summary>True when the player is qualified for a role of the trades (by its id: "architect", "engineer"). Default: no.</summary>
        public static Func<string, bool> Qualified;

        /// <summary>A brief put to the player at the architects' office: the project's id, storeys, units and budget. False when the office did not take it. Default: none.</summary>
        public static Func<string, int, int, long, bool> Commission;

        /// <summary>True when the architects' office would take a brief for a project (its id) now: asked before the plans' fee is taken. Default: no.</summary>
        public static Func<string, bool> CommissionRoom;

        /// <summary>A project's brief taken off the architects' office (its id): the project was given up or its design changed. Default: nothing.</summary>
        public static Action<string> WithdrawBrief;

        /// <summary>The player's own design for a project, once finished: its score (0 to 100), its cost against the budget in thousandths, its storeys and its flats.</summary>
        public static DesignAnswer DesignOf;

        public delegate bool DesignAnswer(string projectId, out int total, out int costPermille, out int storeys, out int units);

        // ------------------------------------------------------------------ the stock market

        /// <summary>
        /// A rival builder's news for the stock market: its number (-1 the player's company winning a tender), what happened
        /// (Markets.BuilderNewsKind's number) and a weight from 1 to 3 by the works' size. Default: nothing.
        /// </summary>
        public static Action<int, int, int> RivalNews;

        /// <summary>
        /// A rival builder the player has bought (its index among the city's contractors): the stock market takes the builder's listing off the market
        /// at its last price when it has one of its own, the shares anyone holds paid in full. Default: nothing.
        /// </summary>
        public static Action<int> BuilderTaken;

        /// <summary>A hedge of a project's purchases to come as it would be bought now, its futures into the list. False while the exchange cannot hedge. Default: none.</summary>
        public static HedgePlanCall HedgePlan;

        public delegate bool HedgePlanCall(List<MaterialNeed> needs, List<HedgeLine> lines, out HedgeQuote quote);

        /// <summary>A hedge bought now (a test's by the test tools): its futures' ids into the list; how many, with why not as a text key. Default: none.</summary>
        public static HedgeCall Hedge;

        public delegate int HedgeCall(List<MaterialNeed> needs, bool test, List<int> opened, out string whyKey);

        /// <summary>A future of a hedge as the exchange's book has it now; false while the exchange is not running. Default: not running.</summary>
        public static ContractCall Contract;

        public delegate bool ContractCall(int id, out HedgeLook look);

        /// <summary>Test: the given futures settle now at today's prices. How many. Default: none.</summary>
        public static Func<List<int>, int> SettleTest;

        /// <summary>Test: every future the test tools bought undone, its money given back. How many. Default: none.</summary>
        public static Func<int> UndoTests;
        // ------------------------------------------------------------------ the district's landmarks (Scripts/Landmarks)

        /// <summary>
        /// Each landmark's site with its ground settled, as a lot of the construction game's (its id the site's, its ground
        /// the works' plot), into the caller's list (cleared). Default: none.
        /// </summary>
        public static Action<List<LotView>> LandmarkSites;

        /// <summary>True for a lot of the district a landmark's site holds: not for sale, never a development's. Default: no.</summary>
        public static Func<string, bool> LandmarkHeld;

        /// <summary>A landmark's name by its site's id, in the player's language; null for none. Default: none.</summary>
        public static Func<string, string> LandmarkName;

        /// <summary>Where a landmark stands, in words for the Land tab (out to tender, being built by whom and when it is due, open), by its site's id; null for none. Default: none.</summary>
        public static Func<string, string> LandmarkWords;

        /// <summary>The design a landmark's main building wears, by its site's id; false for none (the stadium's is the mod's own) or not known yet. Default: none.</summary>
        public static LandmarkDesignCall LandmarkDesign;

        public delegate bool LandmarkDesignCall(string site, out DesignChoice design);

        /// <summary>A landmark's tender awarded: its site, the winner (-1 the player, else a rival), the price and the days bid. Default: nothing.</summary>
        public static Action<string, int, long, int> LandmarkAwarded;

        /// <summary>The player's company handed a landmark over: its site's id. True once the landmark has it. Default: no.</summary>
        public static Func<string, bool> LandmarkHanded;

        /// <summary>The landmark's site a site of the programme shows, when its works are a rival's or the city's own; null for none. Default: none.</summary>
        public static Func<int, string> LandmarkWorks;

        /// <summary>The hours a landmark's own works site does in one of its working hours (its timetable's pace). Default: as given.</summary>
        public static Func<int, double, double, float, float> LandmarkPace;

        /// <summary>True when a landmark's site needs no look of the programme's on it now (the stadium's own, or the district's building standing). Default: no.</summary>
        public static Func<string, bool> LandmarkBuilt;

        // ------------------------------------------------------------------ show flats and refits: designs, interiors, the businesses

        /// <summary>The show flat designs for flats of a floor area (Scripts/Designs, scored by Interiors), into the caller's list (cleared); false for none. Default: none.</summary>
        public static ShowList ShowDesigns;

        public delegate bool ShowList(int flatArea, List<ShowDesignView> into);

        /// <summary>A show flat's design by its id; false for one the game's files no longer give. Default: none.</summary>
        public static ShowFind ShowDesign;

        public delegate bool ShowFind(string id, out ShowDesignView design);

        /// <summary>The standard a district of the game's expects of an interior (Interiors), 0 to 100; -1 for not known. Default: not known.</summary>
        public static Func<string, int> Standard;

        /// <summary>A refit done at a business of the player's (street, number, the new fittings' grade): Interiors' wear and decor. False when not recorded. Default: no.</summary>
        public static Func<string, int, int, bool> Refitted;

        /// <summary>A business of the player's kept closed for its refit so many hours more (business pressure's closure). False when it cannot be. Default: no.</summary>
        public static Func<string, int, int, bool> CloseShop;

        /// <summary>A refit's closure of a business ended (it opens unless something else of the mod's keeps it closed). Default: nothing.</summary>
        public static Action<string, int> OpenShop;

        /// <summary>A business's decor score, the points a refit still gives it and its wear now (Interiors). Default: not known.</summary>
        public static InteriorRead Interior;

        public delegate bool InteriorRead(string street, int number, out int decor, out int refit, out int wear);

        /// <summary>Test: a business's interior record kept as it is now, to be put back. Default: nothing.</summary>
        public static Action<string, int> KeepInterior;

        /// <summary>Test: every interior record kept put back as it was; how many. Default: none.</summary>
        public static Func<int> InteriorsBack;

        public static void Reset()
        {
            People = null;
            Lots = null;
            LotsStamp = null;
            LotZone = null;
            TierStoreys = null;
            DistrictLives = null;
            CornerOffers = null;
            CornerName = null;
            LotTaken = null;
            LotBuilt = null;
            LotRetired = null;
            SizeTaken = null;
            LandPrice = null;
            Finish = null;
            FinishOver = null;
            ToResidents = null;
            GiveBack = null;
            StandingAt = null;
            StandingOn = null;
            Demolish = null;
            Cleared = null;
            HideLook = null;
            Extend = null;
            LetUnit = null;
            Retraffic = null;
            Convert = null;
            GrowthStarted = null;
            StandingAll = null;
            Holdings = null;
            SpacesOf = null;
            RivalOffice = null;
            RivalOfficeGo = null;
            RivalHere = null;
            RivalNearest = null;
            Designs = null;
            Footprint = null;
            StandingHeight = null;
            StartPlot = null;
            StartLot = null;
            GroundGiven = null;
            StartWorks = null;
            Site = null;
            AllSites = null;
            SetContractor = null;
            SiteDone = null;
            FinishSite = null;
            DropSite = null;
            SiteCount = null;
            AdvanceSite = null;
            Ground = null;
            Permits = null;
            CodeAhead = null;
            CouncilDay = null;
            Council = null;
            Sue = null;
            SuitResult = null;
            Unpaid = null;
            BidRigging = null;
            Withdraw = null;
            Followers = null;
            CourtOpen = null;
            HearClaim = null;
            BusinessRate = null;
            BankName = null;
            Credit = null;
            MaterialFactor = null;
            Record = null;
            Lawyer = null;
            Claim = null;
            ClaimDue = null;
            Bribery = null;
            Opened = null;
            Standing = null;
            Storm = null;
            Qualified = null;
            Commission = null;
            CommissionRoom = null;
            WithdrawBrief = null;
            DesignOf = null;
            RivalNews = null;
            BuilderTaken = null;
            HedgePlan = null;
            Hedge = null;
            Contract = null;
            SettleTest = null;
            UndoTests = null;
            LandmarkSites = null;
            LandmarkHeld = null;
            LandmarkName = null;
            LandmarkWords = null;
            LandmarkDesign = null;
            LandmarkAwarded = null;
            LandmarkHanded = null;
            LandmarkWorks = null;
            LandmarkPace = null;
            LandmarkBuilt = null;
            ShowDesigns = null;
            ShowDesign = null;
            Standard = null;
            Refitted = null;
            CloseShop = null;
            OpenShop = null;
            Interior = null;
            KeepInterior = null;
            InteriorsBack = null;
        }
    }
}
