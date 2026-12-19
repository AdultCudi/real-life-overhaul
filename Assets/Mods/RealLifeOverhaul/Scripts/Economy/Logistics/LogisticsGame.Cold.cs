using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using Buildings;
using Buildings.Office.Headquarters;
using Entities;
using Helpers;
using Streets;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Where cold rooms and delivery days meet the game: a building's floor, the money a room costs, the days of the game's own orders from the importers and the
    /// wholesalers (ImportPartnership.nextDeliveryDay, DeliveryContract.nextDeliveryDay) and the amounts of those orders and of the routes' stops. Nothing runs per frame.
    /// </summary>
    internal static partial class LogisticsGame
    {
        public const string ColdPowerKey = "reallife_transaction_cold_power";
        public const string ColdServiceKey = "reallife_transaction_cold_service";
        public const string ColdFitKey = "reallife_transaction_cold_fit";

        /// <summary>
        /// The floor a place has, in square metres: the one the player rents and walks about in, by the building's size (BuildingSizeData.squareMeters: 690, 1,292,
        /// 2,184 or 2,610 for the game's warehouses), never the whole building's area (Building.totalSqm, up to 13,400 for a floor of 1,292). 0 when it is not found
        /// or of a size the game has no data of, for which BuildingSizeHelper.GetData throws.
        /// </summary>
        public static int Floor(BuildingRegistration reg)
        {
            Building building = GameRegistrations.BuildingOf(reg);
            if (building == null)
            {
                return 0;
            }
            try
            {
                BuildingSizeData size = BuildingSizeHelper.GetData(building.BuildingSize);
                return size != null ? Mathf.Max(0, size.squareMeters) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>The player's cash in whole money.</summary>
        public static long Cash => Save != null ? EndScaleRules.Whole(Save.Money) : 0;

        /// <summary>Pays a cost at a place, booked there under its key; false (nothing paid) when the cash does not cover it.</summary>
        public static bool Pay(BuildingRegistration reg, long cents, string key)
        {
            if (reg == null || cents <= 0)
            {
                return true;
            }
            if (Cash * 100 < cents)
            {
                return false;
            }
            return BizBooks.Book(-(float)cents / 100f, new TransactionInfo(key), null, reg.Address, true, false);
        }

        /// <summary>Books a running cost at a place whether or not the cash covers it, as the game books a bill (a day's electricity of a room).</summary>
        public static void Run(BuildingRegistration reg, long cents, string key)
        {
            if (reg != null && cents > 0)
            {
                BizBooks.Book(-(float)cents / 100f, new TransactionInfo(key), null, reg.Address, true, false);
            }
        }

        /// <summary>
        /// A place the game delivers orders to: a warehouse or a factory (an importer's products are assigned to them) or a business whose kind of building takes a
        /// wholesaler's deliveries (the game's own tag: shops, cinemas, theatres). Never a home or an office.
        /// </summary>
        public static bool TakesOrders(BuildingRegistration reg)
        {
            Building building = GameRegistrations.BuildingOf(reg);
            if (building == null)
            {
                return false;
            }
            return building.BuildingType == "ba:buildingtype_warehouse"
                   || (BuildingTypeHelper.TryGetData(building, out BuildingTypeData kind) && kind != null && kind.HasTag(BigAmbitions.Tags.TagRef.Buildingtypetag.acceptswholesaledeliveries));
        }

        /// <summary>The player's own warehouses and factories, into the list.</summary>
        public static void Stores(List<BuildingRegistration> into)
        {
            into.Clear();
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration r = all[i];
                if (r != null && r.RentedByPlayer && GoingPublic.Mine(r) && IsStore(r))
                {
                    into.Add(r);
                }
            }
        }

        // ------------------------------------------------------------------------------------------------- delivery days

        private static readonly List<DeliveryContractItem> HeldItems = new List<DeliveryContractItem>(16);   // the wholesalers' items whose amounts are held for this hour's delivery
        private static readonly List<int> HeldItemAmounts = new List<int>(16), HeldItemParts = new List<int>(16);   // each one's standing amount, and the part written for today
        private static readonly List<ImportProduct> HeldProducts = new List<ImportProduct>(16);              // the importers' products, the same
        private static readonly List<int> HeldProductAmounts = new List<int>(16), HeldProductParts = new List<int>(16);
        private static readonly int[] MasksAhead = new int[DeliveryDayRules.Ahead];                          // the days in force on each day from today, for one order

        public const int HoldDue = 0;      // a hold of the orders the game delivers this hour: those due today
        public const int HoldEvery = 1;    // ...of every order whatever its day: the test's dry run, put back at once
        public const int HoldMissed = 2;   // ...of the orders whose delivery hour went by undelivered, which the hour watch is about to bring

        // A repeating order the chosen days are put on: never one the player marked urgent (the game brings that tomorrow, whole, at its surcharge) and never a one-off order.
        private static bool Standing(ImportPartnership p) => p != null && p.isActive && p.isRepeatingOrder && !p.isUrgentOrder && p.products != null;

        private static bool Standing(DeliveryContract c) => Enabled(c) && c.repeatingOrder && !c.isUrgentOrder;

        private static bool Enabled(DeliveryContract c) => c != null && c.enabled && c.items != null && c.businessAddress != null && !c.businessAddress.IsUndefined();

        private static string PlaceOf(ImportProduct product)
        {
            Address to = product != null ? product.assignedWarehouse : null;
            return to != null && !to.IsUndefined() ? Key(to) : null;
        }

        // The days a partnership delivers on, for each day from today: those of every place a product of it with an amount goes to, a place without chosen days
        // counting as the game's own Monday. False when none of its places has chosen days: the partnership is the game's as it is.
        private static bool Ahead(ImportPartnership p, Func<string, int, int> maskAt, int day)
        {
            bool chosen = false;
            Array.Clear(MasksAhead, 0, MasksAhead.Length);
            for (int k = 0; k < p.products.Count; k++)
            {
                string place = p.products[k] != null && p.products[k].amount > 0 ? PlaceOf(p.products[k]) : null;
                if (place == null)
                {
                    continue;
                }
                for (int i = 0; i < MasksAhead.Length; i++)
                {
                    int mask = maskAt(place, day + i);
                    chosen |= mask != 0;
                    MasksAhead[i] |= DeliveryDayRules.MaskFor(mask);
                }
            }
            return chosen;
        }

        // The note of a wholesaler's order put off, where one is kept for it. The keys are made only while there is a note at all.
        private static LateOrder LateFor(DeliveryContract c, List<LateOrder> late) =>
            late != null && late.Count > 0 && c.wholesaleAddress != null ? DeliveryDayRules.LateOf(late, Key(c.businessAddress), Key(c.wholesaleAddress)) : null;

        /// <summary>
        /// Whether a wholesaler's order is one a delay is noted for: a repeating order that is not urgent, whether or not days are chosen at its place yet (a
        /// choice made before the late day must not move it). Its place's key and its wholesaler's come back with it: the game has one contract between the two.
        /// </summary>
        public static bool Noted(DeliveryContract c, out string place, out string seller)
        {
            place = seller = null;
            if (!Standing(c) || c.wholesaleAddress == null || c.wholesaleAddress.IsUndefined())
            {
                return false;
            }
            place = Key(c.businessAddress);
            seller = Key(c.wholesaleAddress);
            return true;
        }

        // The same for a wholesaler's contract, which has one place.
        private static bool Ahead(DeliveryContract c, Func<string, int, int> maskAt, int day)
        {
            string place = Key(c.businessAddress);
            bool chosen = false;
            for (int i = 0; i < MasksAhead.Length; i++)
            {
                MasksAhead[i] = maskAt(place, day + i);
                chosen |= MasksAhead[i] != 0;
            }
            return chosen;
        }

        /// <summary>
        /// Writes the next delivery day on the player's repeating orders (an importer's partnership, a wholesaler's contract) whose destination has chosen days
        /// (<paramref name="maskAt"/>: the days in force at a place on a day, 0 for a place with none chosen): the next chosen day after today
        /// (<see cref="DeliveryDayRules.Written"/>). A partnership delivers at once to every warehouse its products are assigned to, so it follows the days of them
        /// all (<see cref="HoldOrders"/> then keeps each place to its own days). An order marked urgent is left as the game has it, and so is a wholesaler's
        /// order put off by a day that still waits for it (<paramref name="late"/>, <see cref="DeliveryDayRules.Stands"/>); a note whose order has another day by
        /// now is of no delivery any more. Returns the orders moved.
        /// </summary>
        public static int Retarget(Func<string, int, int> maskAt, int day, int hour, List<LateOrder> late)
        {
            GameInstance s = Save;
            if (s == null)
            {
                return 0;
            }
            int moved = 0;
            List<ImportPartnership> partnerships = s.importPartnerships;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                if (Standing(p) && Ahead(p, maskAt, day))
                {
                    moved += Write(ref p.nextDeliveryDay, day, hour);
                }
            }
            List<DeliveryContract> contracts = s.DeliveryContracts;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (!Standing(c) || !Ahead(c, maskAt, day))
                {
                    continue;
                }
                LateOrder note = LateFor(c, late);
                if (DeliveryDayRules.Stands(note, c.nextDeliveryDay, day, hour))
                {
                    continue;   // put off by a day (a late supplier): it comes then, with what it was due
                }
                if (note != null)
                {
                    note.Day = 0;   // delivered, or moved by another hand: the note is of no delivery now
                }
                moved += Write(ref c.nextDeliveryDay, day, hour);
            }
            return moved;
        }

        private static int Write(ref int next, int day, int hour)
        {
            int want = DeliveryDayRules.Written(MasksAhead, next, day, hour);
            if (want == next)
            {
                return 0;
            }
            next = want;
            return 1;
        }

        /// <summary>
        /// Delivery days switched off: the game's own next delivery day (the next Monday, DeliveryHelper.GetNextDeliveryDay) is put back on every repeating order
        /// that a chosen day stood on, so no order comes whole on a day of the week that was the mod's. Returns the orders moved.
        /// </summary>
        public static int RestoreMondays(Func<string, int, int> maskAt, int day)
        {
            GameInstance s = Save;
            int moved = 0;
            int monday = DeliveryHelper.GetNextDeliveryDay();
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                if (Standing(p) && Ahead(p, maskAt, day) && DeliveryDayRules.Weekday(p.nextDeliveryDay) != 0)
                {
                    p.nextDeliveryDay = monday;
                    moved++;
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (Standing(c) && Ahead(c, maskAt, day) && DeliveryDayRules.Weekday(c.nextDeliveryDay) != 0)
                {
                    c.nextDeliveryDay = monday;
                    moved++;
                }
            }
            return moved;
        }

        /// <summary>
        /// Holds the amounts of the orders the game delivers this hour to the places with chosen days, before its own 08:00 deliveries
        /// (BusinessHelper.HandleWholesaleDeliveries, ImportPartnership.DoAllDeliveries): the amount set on an order is the week's, so each chosen day brings its part
        /// (<see cref="DeliveryDayRules.Part"/>), and a partnership's product for a place whose days do not have today brings none. The game's own delivery then moves and
        /// charges the parts; <see cref="ReleaseOrders"/> puts every amount back in the same tick, which also undoes the cut the game makes to a wholesaler's standing
        /// amount after a delivery on any day but a Monday. Because the amount is kept, each wholesaler's part is held within the game's weekly limit of its product
        /// (<see cref="DeliveryDayRules.Within"/>), and so is an urgent or a one-off order to such a place, which comes whole as the game has it. An importer's order
        /// set to a target tops up to it each time and is not split; its urgent and one-off orders are the game's as they are (the game holds an importer to its
        /// weekly limit at each delivery itself). A wholesaler's order put off by a day (<paramref name="late"/>) brings on its late day every part it was due
        /// since (<see cref="DeliveryDayRules.Parts"/>). <paramref name="which"/> chooses the orders: those due today (<see cref="HoldDue"/>, the game's own
        /// hour), every one whatever its day (<see cref="HoldEvery"/>, the test's dry run, released at once), or those whose delivery hour went by undelivered
        /// (<see cref="HoldMissed"/>: the hour watch is about to bring them, each with the part of the day it was due). Returns the amounts held.
        /// </summary>
        public static int HoldOrders(Func<string, int, int> maskAt, int day, int hour, int which, List<LateOrder> late)
        {
            ReleaseOrders();
            GameInstance s = Save;
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                int on = which == HoldMissed && p != null ? p.nextDeliveryDay : day;   // an order brought late brings the part of the day it was due
                if (!Standing(p) || !Taken(p.nextDeliveryDay, day, hour, which) || !Ahead(p, maskAt, on))
                {
                    continue;
                }
                for (int k = 0; k < p.products.Count; k++)
                {
                    ImportProduct product = p.products[k];
                    string place = product != null && product.amount > 0 ? PlaceOf(product) : null;
                    if (place == null)
                    {
                        continue;
                    }
                    int mask = DeliveryDayRules.MaskFor(maskAt(place, on));
                    int part = !DeliveryDayRules.On(mask, on) ? 0 : p.isTarget ? product.amount : DeliveryDayRules.Part(product.amount, mask, on);
                    if (part != product.amount)
                    {
                        HeldProducts.Add(product);
                        HeldProductAmounts.Add(product.amount);
                        HeldProductParts.Add(part);
                        product.amount = part;
                    }
                }
            }
            bool monday = DeliveryDayRules.Weekday(day) == 0, limits = s != null && s.gameVariables != null && !DeliveryHelper.AreWholesaleAndImportLimitsDisabled();
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (!Enabled(c) || !Taken(c.nextDeliveryDay, day, hour, which))
                {
                    continue;
                }
                int on = which == HoldMissed ? c.nextDeliveryDay : day;
                string place = Key(c.businessAddress);
                if (maskAt(place, on) == 0)
                {
                    continue;   // no days chosen at its place: the game's own
                }
                bool standing = Standing(c);
                int from = standing && which != HoldEvery ? DeliveryDayRules.OwedFrom(LateFor(c, late), c.nextDeliveryDay, on) : on;   // a late order's parts since it was first due
                for (int k = 0; k < c.items.Count; k++)
                {
                    DeliveryContractItem item = c.items[k];
                    if (item == null || item.amount <= 0)
                    {
                        continue;
                    }
                    Item kind = limits ? item.ItemCached : null;
                    int part = DeliveryDayRules.Within(standing ? DeliveryDayRules.Parts(item.amount, maskAt, place, from, on) : item.amount,
                        kind != null ? kind.maxWholesaleOrderAmount : 0, item.amountOrderedThisWeek, monday);
                    // Held even where the part is the whole amount (a week of one day, an urgent order): the game's cut after the delivery is undone with it
                    HeldItems.Add(item);
                    HeldItemAmounts.Add(item.amount);
                    HeldItemParts.Add(part);
                    item.amount = part;
                }
            }
            return HeldItems.Count + HeldProducts.Count;
        }

        // Whether a hold takes an order by its day: see the three kinds of hold. An order missed is one the hour watch counts so (HourRules.Missed).
        private static bool Taken(int next, int day, int hour, int which) =>
            which == HoldEvery || (which == HoldDue ? next == day : next >= 1 && (next < day || (next == day && hour >= DeliveryDayRules.DeliveryHour)));

        public static bool HoldingOrders => HeldItems.Count > 0 || HeldProducts.Count > 0;

        /// <summary>
        /// The standing amount of a wholesaler's line: the one it gets back after the delivery while it is held to a part, else its own. The hour watch keeps the same
        /// lines around a delivery on another day than a Monday and asks for it (HourWatch.Standing), whichever of the two holds comes first.
        /// </summary>
        public static int StandingOf(DeliveryContractItem line)
        {
            for (int i = 0; i < HeldItems.Count; i++)
            {
                if (ReferenceEquals(HeldItems[i], line))
                {
                    return HeldItemAmounts[i];
                }
            }
            return line != null ? line.amount : 0;
        }

        /// <summary>
        /// Puts every held order's standing amount back. An amount that is neither the hold's own nor the standing one (the player set another in the second the hold
        /// stood, when the game's own end of the hour did not come) is left as it is (<see cref="DeliveryDayRules.PutsBack"/>). Returns the amounts that stand again.
        /// </summary>
        public static int ReleaseOrders()
        {
            int n = 0;
            for (int i = 0; i < HeldItems.Count; i++)
            {
                if (DeliveryDayRules.PutsBack(HeldItems[i].amount, HeldItemParts[i], HeldItemAmounts[i], true))   // (the game cuts a wholesaler's amount after its delivery)
                {
                    HeldItems[i].amount = HeldItemAmounts[i];
                    n++;
                }
            }
            for (int i = 0; i < HeldProducts.Count; i++)
            {
                if (DeliveryDayRules.PutsBack(HeldProducts[i].amount, HeldProductParts[i], HeldProductAmounts[i], false))
                {
                    HeldProducts[i].amount = HeldProductAmounts[i];
                    n++;
                }
            }
            HeldItems.Clear();
            HeldItemAmounts.Clear();
            HeldItemParts.Clear();
            HeldProducts.Clear();
            HeldProductAmounts.Clear();
            HeldProductParts.Clear();
            return n;
        }

        /// <summary>Every amount of the player's orders added up, for the test: a hold put back leaves it as it was.</summary>
        public static long OrderSum()
        {
            GameInstance s = Save;
            long sum = 0;
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                for (int k = 0; partnerships[i] != null && partnerships[i].products != null && k < partnerships[i].products.Count; k++)
                {
                    sum += partnerships[i].products[k] != null ? partnerships[i].products[k].amount : 0;
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                for (int k = 0; contracts[i] != null && contracts[i].items != null && k < contracts[i].items.Count; k++)
                {
                    sum += contracts[i].items[k] != null ? contracts[i].items[k].amount : 0;
                }
            }
            return sum;
        }

        /// <summary>
        /// The soonest day a repeating order is delivered to a place, by the orders' own dates and the place's days (a partnership also due on another place's day
        /// brings this place nothing then); -1 when no repeating order goes there.
        /// </summary>
        public static int NextOrderDay(string destination, Func<string, int, int> maskAt)
        {
            GameInstance s = Save;
            int soonest = int.MaxValue, today = Day;
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; p != null && p.isActive && p.isRepeatingOrder && p.products != null && k < p.products.Count; k++)
                {
                    if (p.products[k] == null || p.products[k].amount <= 0 || PlaceOf(p.products[k]) != destination)
                    {
                        continue;
                    }
                    int due = Math.Max(today, p.nextDeliveryDay);
                    if (Standing(p) && Ahead(p, maskAt, today))
                    {
                        for (int d = due; d < due + DeliveryDayRules.Ahead; d++)
                        {
                            if (DeliveryDayRules.On(DeliveryDayRules.MaskFor(maskAt(destination, d)), d))
                            {
                                due = d;
                                break;
                            }
                        }
                    }
                    soonest = Math.Min(soonest, due);
                    break;
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (Enabled(c) && c.repeatingOrder && Key(c.businessAddress) == destination && c.HasItemsToDeliver())
                {
                    soonest = Math.Min(soonest, Math.Max(today, c.nextDeliveryDay));
                }
            }
            return soonest == int.MaxValue ? -1 : soonest;
        }

        /// <summary>The player's repeating orders to a place: importers' products with an amount assigned to it and wholesalers' contract items with an amount for it.</summary>
        public static int OrdersTo(string destination)
        {
            GameInstance s = Save;
            int n = 0;
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; p != null && p.isActive && p.isRepeatingOrder && p.products != null && k < p.products.Count; k++)
                {
                    n += p.products[k] != null && p.products[k].amount > 0 && PlaceOf(p.products[k]) == destination ? 1 : 0;
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                for (int k = 0; c != null && c.enabled && c.repeatingOrder && c.items != null && c.businessAddress != null && Key(c.businessAddress) == destination && k < c.items.Count; k++)
                {
                    n += c.items[k] != null && c.items[k].amount > 0 ? 1 : 0;
                }
            }
            return n;
        }

        /// <summary>
        /// Lowers the player's repeating orders of a product to a place: an amount (a wholesaler's item, an importer's product set as an amount), which is the week's, to
        /// <paramref name="weekMost"/>, and an importer's product set to a target to <paramref name="targetMost"/>. Returns the orders lowered.
        /// </summary>
        public static int LowerOrders(string destination, string item, int weekMost, int targetMost)
        {
            GameInstance s = Save;
            int n = 0;
            weekMost = Math.Max(1, weekMost);
            targetMost = Math.Max(1, targetMost);
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; p != null && p.isActive && p.isRepeatingOrder && p.products != null && k < p.products.Count; k++)
                {
                    ImportProduct product = p.products[k];
                    int most = p.isTarget ? targetMost : weekMost;
                    if (product != null && product.itemName == item && PlaceOf(product) == destination && product.amount > most)
                    {
                        product.amount = most;
                        n++;
                    }
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (c == null || !c.enabled || !c.repeatingOrder || c.items == null || c.businessAddress == null || Key(c.businessAddress) != destination)
                {
                    continue;
                }
                for (int k = 0; k < c.items.Count; k++)
                {
                    if (c.items[k] != null && c.items[k].itemName == item && c.items[k].amount > weekMost)
                    {
                        c.items[k].amount = weekMost;
                        n++;
                    }
                }
            }
            return n;
        }

        /// <summary>The player's routes that have a place as a stop, into the list.</summary>
        public static void RoutesTo(string destination, List<LogisticsManagerPlan> into)
        {
            into.Clear();
            List<LogisticsManagerPlan> all = Plans;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                LogisticsManagerPlan plan = all[i];
                if (plan == null || From(plan) == null || plan.destinations == null)
                {
                    continue;
                }
                for (int k = 0; k < plan.destinations.Count; k++)
                {
                    LogisticsManagerPlanDestination d = plan.destinations[k];
                    if (d != null && d.deliveryTargetAddress != null && !d.deliveryTargetAddress.IsUndefined() && Key(d.deliveryTargetAddress) == destination)
                    {
                        into.Add(plan);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Lowers the stock target of a product at a route's stop at a place to <paramref name="most"/> pieces (the route fills a stop up to its target); the
        /// pieces the target came down by is returned, 0 when none was above.
        /// </summary>
        public static int LowerTarget(LogisticsManagerPlan plan, string destination, string item, int most)
        {
            int down = 0;
            for (int k = 0; plan != null && plan.destinations != null && k < plan.destinations.Count; k++)
            {
                LogisticsManagerPlanDestination d = plan.destinations[k];
                if (d == null || d.deliveryTargetAddress == null || d.deliveryTargetAddress.IsUndefined() || Key(d.deliveryTargetAddress) != destination || d.stockTargets == null)
                {
                    continue;
                }
                for (int t = 0; t < d.stockTargets.Count; t++)
                {
                    ItemAmountTarget target = d.stockTargets[t];
                    if (target != null && target.itemName == item && target.targetAmount > most)
                    {
                        down += target.targetAmount - Math.Max(0, most);
                        target.targetAmount = Math.Max(0, most);
                    }
                }
            }
            return down;
        }
    }
}
