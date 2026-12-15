using System;
using System.Collections.Generic;
using RealLifeOverhaul.NewBuildings;

namespace RealLifeOverhaul.Uptown
{
    /// <summary>
    /// A business another feature runs from one of the district's leased office lots (BuildingsRules.Leased): the game's
    /// business type it is, the type whose layouts, hours and sign it is set up with, its name (a proper name, the same in
    /// every language), the locale key of BizMan's description of it, and the daily income the game's valuation reads.
    /// Fixed data, the same on every machine, whatever the options say.
    /// </summary>
    public sealed class DistrictLease
    {
        public string Owner;            // the leasing feature's own word, its hold in the special buildings' book and the log's
        public string BusinessType;     // the game's business type id, one registered with the game (a mod's own)
        public string LayoutsFrom;      // the game's business type whose AI businesses lend their hours, layout and sign
        public string Name;             // the business's name, the same in every language
        public string DescriptionKey;   // the locale key of BizMan's description of it
        public float DailyIncome;       // dollars a day: the game values an AI business by its days' income
    }

    /// <summary>
    /// Uptown's buildings for the construction game (Scripts/Construction; docs/features/uptown.md, "For the construction
    /// game"): which lots hold a building, a building finished on an empty lot made one of the district's from the next load
    /// (in the game's own lists and simulation, its records kept by the district save), one standing over several lots of
    /// its block (a landmark's, Scripts/Landmarks), the plan's lots built from the first day, the office lots leased to
    /// other features' businesses (the city's rival builders), a lot's traffic index and the price of the district's land,
    /// the same on every machine with the same mod. Lot ids are the ground's plan's (UptownLots).
    /// Read while <see cref="Lives"/>; a look once a second is one comparison with <see cref="Stamp"/>.
    /// COST: nothing per frame; each call a pass over the district's lots at most.
    /// </summary>
    public static class DistrictBuildings
    {
        /// <summary>
        /// Blocks kept open from the first day for buildings still to come (Scripts/Landmarks: each landmark's own block), set
        /// once at game start whatever any option says, so every machine builds the same lots. Unset: none kept open.
        /// </summary>
        public static Func<int, bool> KeptOpen;

        /// <summary>
        /// The business leased in the district's leased office lot of that index (0 up to BuildingsRules.LeasedOffices), or
        /// null to leave it an office to let; set once at game start (Scripts/Construction: the city's rival builders) whatever
        /// any option says. Unset: every leased lot is an office to let like the rest.
        /// </summary>
        public static Func<int, DistrictLease> Lessee;

        /// <summary>The lot leased to the business of that index, or null: fixed data, known before the city loads.</summary>
        public static string LeasedLot(int lease)
        {
            return LifeDirector.LeasedLot(lease);
        }

        /// <summary>True when the leased business of that index stands at this load (its building, and its business the lessee's); its address as the game writes it.</summary>
        public static bool LeaseStands(int lease, out string address)
        {
            return LifeDirector.LeaseStands(lease, out address);
        }

        /// <summary>The game's own destination set at the door of the leased business of that index; false when it does not stand.</summary>
        public static bool LeaseDestination(int lease)
        {
            return LifeDirector.LeaseDestination(lease);
        }

        /// <summary>The leased business of that index the player is inside now, while it may receive them (its lessee's, nobody's to rent or own); -1 elsewhere.</summary>
        public static int LeaseHere()
        {
            return LifeDirector.LeaseHere();
        }

        /// <summary>The standing leased business whose door is nearest a point on the ground (m); -1 when none stands.</summary>
        public static int LeaseNearest(float x, float z)
        {
            return LifeDirector.LeaseNearest(x, z);
        }

        /// <summary>True while Uptown is a district of the game with its buildings standing at this load.</summary>
        public static bool Lives => LifeDirector.Lives;

        /// <summary>Changes whenever a lot's state does.</summary>
        public static int Stamp => LifeDirector.Stamp;

        /// <summary>
        /// What stands near a lot lifts its traffic (a landmark's crowds): points over the lot's own index, 0 for none. Set once
        /// at game start by the feature whose places do it (Scripts/Landmarks, from its own line of the save alone, so it is
        /// asked while the city loads); the same on every machine with the same save. Unset: no lift.
        /// </summary>
        public static Func<string, int> TrafficLift;

        /// <summary>
        /// Lots a feature holds for buildings of its own still to come (Scripts/Landmarks: a landmark's site), so nothing else
        /// is put on them; set once at game start. Unset: none held.
        /// </summary>
        public static Func<string, bool> HeldFor;

        private static bool _heldFaulted;

        /// <summary>
        /// True when the lot is not free for anything new: a district building on it (from the first day, or finished), one
        /// finished there waiting for the next load, or the lot held for a landmark (<see cref="HeldFor"/>). Not for sale.
        /// </summary>
        public static bool Taken(string lotId)
        {
            return LifeDirector.Taken(lotId) || Held(lotId);
        }

        /// <summary>True when a district building stands on the lot or waits for the next load there, held or not: what a feature holding lots asks of its own.</summary>
        public static bool Occupied(string lotId)
        {
            return LifeDirector.Taken(lotId);
        }

        // A lot held for buildings still to come, as the feature holding it says; none after a fault (said once).
        private static bool Held(string lotId)
        {
            Func<string, bool> held = HeldFor;
            if (held == null || _heldFaulted || string.IsNullOrEmpty(lotId))
            {
                return false;
            }
            try
            {
                return held(lotId);
            }
            catch (Exception e)
            {
                _heldFaulted = true;
                LifeDirector.Logger?.Error(e);
                return false;
            }
        }

        /// <summary>True when a district building stands on the lot at this load (its copy made behind the loading screen): place no look of your own there.</summary>
        public static bool Finished(string lotId)
        {
            return LifeDirector.StandsOn(lotId);
        }

        /// <summary>The district's buildings standing at this load, into the caller's list (not cleared): each one's Spec.Id is its own lot's id.</summary>
        public static void Standing(List<MadeBuilding> into)
        {
            LifeDirector.Buildings(into);
        }

        /// <summary>True for a lot the plan builds from the first day: fixed data, known before the city loads and whether or not the district lives.</summary>
        public static bool FirstDay(string lotId)
        {
            return LifeDirector.FirstDay(lotId);
        }

        /// <summary>
        /// A building finished on an empty lot, a district building from the next load: in the design given (a DesignEntry's name,
        /// or null for the copy engine's pick, the same on every machine), the game's size, version and type, <paramref name="storeys"/>
        /// of floor area (1 to 12; 0 for that of the game's building its design copies). <see cref="FinishOwner.Player"/>: the game's own
        /// deed at its first load (<paramref name="price"/> its purchase price), never in a Going Public session; <see cref="FinishOwner.City"/>:
        /// let to the city's businesses. False, with why, when refused (Uptown not living, the lot unknown or taken, a size its class
        /// does not take, a structure the game lacks).
        /// </summary>
        public static bool Finish(string lotId, string design, string size, int version, string type, int storeys, FinishOwner owner, double price, out string why)
        {
            return LifeDirector.Finish(lotId, design, size, version, type, storeys, owner, price, out why);
        }

        /// <summary>
        /// As above, on ground kept clear for it (a landmark's side lot): a building of any size of the grid that stands on no more of its
        /// spaces than the lot holds, as on ground a demolition cleared, not only of the plan's size for the lot.
        /// </summary>
        public static bool FinishClear(string lotId, string design, string size, int version, string type, int storeys, FinishOwner owner, double price, out string why)
        {
            return LifeDirector.FinishClear(lotId, design, size, version, type, storeys, owner, price, out why);
        }

        /// <summary>
        /// As above, the building wearing <paramref name="look"/> (null for none): another feature's look over it (Scripts/Corners: a
        /// corner building's model), kept in its record and stood over it at every load and as it stands in play (<see cref="LookStand"/>).
        /// Its building beneath stands on the ground the look gives it (<see cref="LookGround"/>), so its size need only stand on the
        /// lot's spaces.
        /// </summary>
        public static bool Finish(string lotId, string design, string size, int version, string type, int storeys, FinishOwner owner, double price, string look, out string why)
        {
            return LifeDirector.Finish(lotId, design, size, version, type, storeys, owner, price, look, out why);
        }

        /// <summary>
        /// As <see cref="Finish"/>, the building standing over <paramref name="over"/> as well: other empty lots of the same block
        /// (a landmark's site). Its address is its own lot's, its ground the rectangle round all of them, its door on its own
        /// lot's street; its size need not be one its own lot's class takes, as its design stands only on ground it fits. Every lot
        /// is Taken from then on, and Finished while it stands. Refused, with why, for a lot not in the plan, in another block,
        /// taken, or named twice.
        /// </summary>
        public static bool FinishOver(string lotId, IList<string> over, string design, string size, int version, string type, int storeys, FinishOwner owner, double price,
                                      out string why)
        {
            return LifeDirector.FinishOver(lotId, over, design, size, version, type, storeys, owner, price, out why);
        }

        /// <summary>As the call above, wearing <paramref name="look"/> (null for none).</summary>
        public static bool FinishOver(string lotId, IList<string> over, string design, string size, int version, string type, int storeys, FinishOwner owner, double price,
                                      string look, out string why)
        {
            return LifeDirector.FinishOver(lotId, over, design, size, version, type, storeys, owner, price, look, out why);
        }

        // ---------------------------------------------------------------- a look of another feature's over a finished building

        /// <summary>
        /// The ground the copy engine's building beneath a look stands on (Scripts/Corners: the corner site less the corner its entrance
        /// keeps): the look's id, the lot's id and its ground (the rectangle round every lot it stands over); false to stand it on the
        /// lot's own ground. Set once at game start by Wiring; unset: none.
        /// </summary>
        public static LookGroundCall LookGround;

        public delegate bool LookGroundCall(string look, string lotId, BuildingsLot ground, out MadeLot copy);

        /// <summary>
        /// A look stood over a finished building made at a load or in play, before it joins the game's lists (its door moved to the look's
        /// entrance, its own look hidden): null when it stands, else why not (its own look is kept). Set once at game start by Wiring.
        /// </summary>
        public static Func<MadeBuilding, string, string> LookStand;

        /// <summary>What <see cref="LookStand"/> answers while it waits for its parts (the props bundles): <see cref="LooksTick"/> is asked once a second until it is done.</summary>
        public const string LookWaits = "the props bundles are not read yet";

        /// <summary>Once a second while a look waits (<see cref="LookWaits"/>): true when nothing waits any more. Set once at game start by Wiring.</summary>
        public static Func<bool> LooksTick;

        /// <summary>A building wearing a look knocked down: its look taken away. Set once at game start by Wiring.</summary>
        public static Action<MadeBuilding> LookGone;

        /// <summary>A load's buildings about to be set in place, behind the loading screen: what the looks keep from the last city let go. Set once at game start by Wiring.</summary>
        public static Action LooksLoading;

        /// <summary>The look a finished building on a lot wears (its record's), or null.</summary>
        public static string LookOn(string lotId)
        {
            return LifeDirector.LookOn(lotId);
        }

        /// <summary>
        /// A building handed to the district (<see cref="Finish"/>, <see cref="FinishOver"/>) stood now, in play: at once when none of its
        /// ground is in the camera's picture and the player is not on it, else at the next black screen or the moment nobody sees it; the
        /// building is made by the code that makes it at a load, put in the game's lists, its deed written, and the record marked so
        /// the next load stands the same building and sets nothing up twice. True when it stands or waits to; false, with why, when it
        /// is left to the next load (a Going Public session, the district not living, the make refused: Player.log says). Never changes
        /// what is recorded: a refusal leaves the building as <see cref="Finish"/> made it.
        /// </summary>
        public static bool StandNow(string lotId, out string why)
        {
            return LifeDirector.StandNow(lotId, out why);
        }

        /// <summary>
        /// A block of the player's finished on a lot given to its residents once its last flat is sold: the record the city's, now and
        /// from every load, and the player's deed gone as the game's own sale leaves a building (its landlord given as every city
        /// building's is). Null when done or the city's already, else why not (a Going Public session, the district's line unreadable,
        /// a block set up as the player's not standing at this load). The construction game asks again until it is done.
        /// </summary>
        public static string ToResidents(string lotId)
        {
            return LifeDirector.ToResidents(lotId);
        }

        /// <summary>
        /// A block finished on a lot on a day (<paramref name="handed"/>) that an earlier version gave its residents though flats were
        /// unsold, the player's again: its record theirs, now and from every load, their deed written at <paramref name="price"/> as a
        /// handover writes it and the landlord named for it gone. Null when done or the player's already, else why not (the record is
        /// not that handover's, a Going Public session, the district's line unreadable, not standing at this load).
        /// </summary>
        public static string GiveBack(string lotId, int handed, double price)
        {
            return LifeDirector.GiveBack(lotId, handed, price);
        }

        /// <summary>How many finished buildings wait to stand until nobody sees their ground or the screen is black.</summary>
        public static int StandWaiting => LifeDirector.StandWaiting;

        /// <summary>
        /// The building finished on a lot checked now as a whole building of the game's (plans/build-mode.md section 4): its address,
        /// name, type, owner, market, card, BizMan page, the map's filters and search, listings, door and occupants, one line in
        /// Player.log. False when an item fails or no finished building stands there.
        /// </summary>
        public static bool CompleteNow(string lotId)
        {
            return LifeDirector.CompleteNow(lotId, "a test");
        }

        /// <summary>Every finished building standing now checked as a whole building of the game's; how many failed an item.</summary>
        public static int CompleteAll()
        {
            return LifeDirector.CompleteAll("a test");
        }

        /// <summary>
        /// A building stood on a ground in play (lot id, x and z from, to): whatever keeps the ground meanwhile gives it up in the same
        /// moment (the construction sites' props and the finished building's look over it, Scripts/Civic). Set once at game start by
        /// Wiring; unset: nothing is told.
        /// </summary>
        public static Action<string, float, float, float, float> GroundGiven;

        /// <summary>A building finished but not yet stood at any load taken back (a test's way back): false, with why, once a load has stood it.</summary>
        public static bool Withdraw(string lotId, out string why)
        {
            return LifeDirector.Withdraw(lotId, out why);
        }

        /// <summary>The district's building standing on a lot (its own) at this load, as redevelopment reads it; false for none.</summary>
        public static bool StandingOn(string lotId, out DistrictBuilding building)
        {
            return LifeDirector.StandingOn(lotId, out building);
        }

        /// <summary>The district's building standing at an address at this load; false for none.</summary>
        public static bool StandingAt(string street, int number, out DistrictBuilding building)
        {
            return LifeDirector.StandingAt(street, number, out building);
        }

        /// <summary>
        /// A standing building knocked down now: every record naming its address let go for good (the district save's clear),
        /// out of the game's lists, hidden, its ground walked on again, its lots cleared so nothing stands there from the next load
        /// until a building is finished there. False, with why, when refused (none standing, one of the district's own places,
        /// the player inside it). The caller asks it only outside a Going Public session.
        /// </summary>
        public static bool Demolish(string lotId, out string why)
        {
            return LifeDirector.Demolish(lotId, out why);
        }

        /// <summary>True for a lot whose building was knocked down and on which nothing has been finished since: free ground of whoever knocked it down.</summary>
        public static bool Cleared(string lotId)
        {
            return LifeDirector.Cleared(lotId);
        }

        /// <summary>A standing building's look hidden while it comes down behind its wrap, or shown again; false when nothing changed.</summary>
        public static bool HideLook(string lotId, bool hide)
        {
            return LifeDirector.HideLook(lotId, hide);
        }

        /// <summary>Every one of the district's buildings standing at this load, as redevelopment reads them, into the caller's list (cleared).</summary>
        public static void StandingAll(List<DistrictBuilding> into)
        {
            LifeDirector.StandingAll(into);
        }

        /// <summary>
        /// A standing building given so many storeys of floor area in all, its look its own: its record and the player's deed now,
        /// the district's line from every load. False, with why, when refused. The caller asks it only outside a Going Public session.
        /// </summary>
        public static bool Extend(string lotId, int storeys, out string why)
        {
            return LifeDirector.Extend(lotId, storeys, out why);
        }

        /// <summary>
        /// A standing building made another use its structure takes (a game building type), now and from every load. False, with
        /// why, when refused. The caller asks it only outside a Going Public session, with the unit emptied.
        /// </summary>
        public static bool Convert(string lotId, string type, out string why)
        {
            return LifeDirector.Convert(lotId, type, out why);
        }

        /// <summary>
        /// The unit of the city's building standing on a lot let to its tenant now, as the district's mix lets one (a shop or office
        /// given a business of the kind its street holds fewest of, a home let to residents): a grown building's tenant (Scripts/
        /// Construction, the city's growth). Null when it was, else why not. Never the player's, never in a Going Public session.
        /// </summary>
        public static string LetUnit(string lotId)
        {
            return LifeDirector.LetUnit(lotId);
        }

        /// <summary>
        /// A building's traffic lowered by so many points for its poor condition (0: its own again), its rent and value following it
        /// by the game's own arithmetic; asked again after each load. False when no building stands on the lot.
        /// </summary>
        public static bool Retraffic(string lotId, int drop)
        {
            return LifeDirector.Retraffic(lotId, drop);
        }

        /// <summary>
        /// The traffic index a building on the lot gets (Building.trafficIndex, 10 to 60, lifted by <see cref="TrafficLift"/>
        /// to 80 at most), as the rules give it; -1 for a lot not in the plan.
        /// </summary>
        public static int TrafficOf(string lotId)
        {
            return LifeDirector.TrafficOf(lotId);
        }

        /// <summary>What <see cref="TrafficLift"/> answers changed (a landmark finished): <see cref="Stamp"/> moves, so readers read the lots again.</summary>
        public static void LiftsChanged()
        {
            LifeDirector.LiftsChanged();
        }

        /// <summary>The index of the band's district a lot is in (<see cref="DistrictSplit.Uptown"/> or <see cref="DistrictSplit.CedarHeights"/>); Uptown for a lot not in the plan.</summary>
        public static int DistrictOf(string lotId)
        {
            Lot lot = UptownLots.Get(lotId) ?? UptownLots.PlaceOf(lotId);   // a big place's ground is in its block's district as a lot's is
            return lot != null ? lot.District : DistrictSplit.Uptown;
        }

        /// <summary>The id of the game's district a lot is in ("reallife_neighborhood_uptown" or "reallife_neighborhood_cedarheights"), also its name's locale key.</summary>
        public static string DistrictIdOf(string lotId)
        {
            return DistrictSplit.IdOf(DistrictOf(lotId));
        }

        /// <summary>
        /// The price of a square metre of the land of the district a lot is in, as the game prices a building there before its type and
        /// traffic (base price times the district's multiplier).
        /// </summary>
        public static float LandPricePerSqm(string lotId) => LandPricePerSqm(DistrictOf(lotId));

        /// <summary>The price of a square metre of a district's land (base price times its multiplier, at its market level, LifeDirector.Market).</summary>
        public static float LandPricePerSqm(int district) => DistrictValues.LandPerSqm(DistrictSplit.Figures(district)) * LifeDirector.MarketLevelOf(district) / 1000f;

        /// <summary>
        /// A use's demand in a district now, 0 to 100 (homes, shops, offices, warehouses: Construction's BuildUse order), or -1
        /// while not known (a Going Public session, not counted yet). Each of the band's two districts has its own.
        /// </summary>
        public static int Demand(int use, int district) => LifeDirector.DemandOf(use, district);

        /// <summary>A use's demand in the district a lot is in.</summary>
        public static int Demand(int use, string lotId) => LifeDirector.DemandOf(use, DistrictOf(lotId));

        /// <summary>A district's market level, thousandths of its rents and values.</summary>
        public static int MarketLevel(int district) => LifeDirector.MarketLevelOf(district);

        /// <summary>The market level of the district a lot is in.</summary>
        public static int MarketLevel(string lotId) => LifeDirector.MarketLevelOf(DistrictOf(lotId));
    }
}
