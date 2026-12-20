using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using Buildings.Factory;
using Buildings.Office.Headquarters;
using Entities;
using RealLifeOverhaul.DistrictSave;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods and a load: what a save's file kept aside (GoodsGame.Save) goes back into the save, before its city is built
    /// where the load passed the main menu, else when the city stands. Each row of the save's line goes to the list it names,
    /// by the place's address or the plan's id; a row whose place the save does not hold yet (a shop of the mod's own
    /// districts, which come back with the city) waits and is tried once more when the city stands. Nothing is added twice,
    /// and a name the save's step wrote as the game's good is turned back only on the day it was written.
    /// </summary>
    public static partial class GoodsGame
    {
        // What the save's file kept aside goes back into the save, once for each save read. Every step is safe against a line that
        // no longer fits (the save was played without the mod in between): nothing is added twice, a name is turned back only
        // where the stand-in still stands and the day is the line's own. A row whose place or plan the save does not hold yet
        // waits (RestoreLater).
        private static void Restore(GameInstance save)
        {
            _restoredFor = save;
            _statementsCleanTo = int.MinValue;
            _kept = null;
            Later.Clear();
            LoadedBack = 0;
            RestoreChildren(save);
            if (save == null || save.modData == null)
            {
                return;
            }
            save.modData.TryGetValue(GoodsLine.Key, out string text);
            save.modData.TryGetValue(GoodsLine.MarketKey, out string packed);
            object[] kept = null;
            if (!string.IsNullOrEmpty(packed))
            {
                try
                {
                    kept = DistrictSaveCodec.Decode(packed);
                }
                catch (Exception e)
                {
                    Logger?.Warn("Goods: what this save kept of the goods' market and sales could not be read (" + e.GetType().Name + "); the game makes its entries again.");
                }
            }
            for (int k = 0; kept != null && k < kept.Length; k++)
            {
                if (kept[k] is ProductMarketEntry entry && save.productMarketEntries != null && GoodsCatalogue.Is(entry.itemName) && !HasEntry(save, entry.itemName))
                {
                    save.productMarketEntries.Add(entry);
                    LoadedBack++;
                }
                else if (kept[k] is MarketEvent happening && save.marketEvents != null && GoodsCatalogue.Is(happening.itemName) && !HasEvent(save, happening))
                {
                    save.marketEvents.Add(happening);
                    LoadedBack++;
                }
            }
            if (!GoodsLine.Read(text, out int day, Rows) || Rows.Count == 0)
            {
                Rows.Clear();
                return;
            }
            _sameDay = day == save.Day;
            _kept = kept;
            PlaceRows(save, true);
            if (Later.Count == 0)
            {
                _kept = null;
            }
        }

        // The names a counter or a desk keeps of the goods standing on it, which the file has as the game's good: read from the things themselves.
        private static void RestoreChildren(GameInstance save)
        {
            List<BuildingRegistration> all = save != null ? save.BuildingRegistrations : null;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (reg == null || reg.itemInstances == null)
                {
                    continue;
                }
                foreach (ItemInstance holder in reg.itemInstances.Values)
                {
                    for (int s = 0; holder != null && holder.stackedItems != null && s < holder.stackedItems.Count; s++)
                    {
                        AttachableChild child = holder.stackedItems[s];
                        if (child != null && child.childId != null && reg.itemInstances.TryGetValue(child.childId, out ItemInstance there) && there != null
                            && child.childItemName != there.itemName && GoodsCatalogue.Is(there.itemName))
                        {
                            child.childItemName = there.itemName;
                        }
                    }
                }
            }
        }

        // The city stands, and every place of the mod's own districts is back in the save: their counters and desks name their goods again, and the rows that
        // waited for a place go to it.
        private static void RestoreLater(GameInstance save)
        {
            if (!ReferenceEquals(_restoredFor, save))
            {
                return;
            }
            RestoreChildren(save);
            if (Later.Count == 0)
            {
                return;
            }
            Rows.Clear();
            Rows.AddRange(Later);
            Later.Clear();
            PlaceRows(save, true);   // what still finds no place is written again at each save, until its place is there
            if (Later.Count == 0)
            {
                _kept = null;
            }
        }

        private static bool HasEvent(GameInstance save, MarketEvent happening)
        {
            for (int e = 0; e < save.marketEvents.Count; e++)
            {
                MarketEvent other = save.marketEvents[e];
                if (other != null && other.type == happening.type && other.itemName == happening.itemName && other.neighbourhood == happening.neighbourhood
                    && other.startDay == happening.startDay)
                {
                    return true;
                }
            }
            return false;
        }

        // Each of Rows to its list; one whose owner the save does not hold goes to Later when asked to wait.
        private static void PlaceRows(GameInstance save, bool wait)
        {
            ByPlace.Clear();
            List<BuildingRegistration> all = save.BuildingRegistrations;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                if (all[r] != null)
                {
                    ByPlace[GoodsRules.Key(all[r].StreetName, all[r].StreetNumber)] = all[r];
                }
            }
            for (int r = 0; r < Rows.Count; r++)
            {
                GoodsRow row = Rows[r];
                bool placed;
                try
                {
                    placed = Back(save, row);
                }
                catch (Exception e)
                {
                    placed = true;   // a row that cannot be read is passed over, not tried again
                    Logger?.Warn("Goods: a row of this save's line could not be put back (" + e.GetType().Name + "); it is passed over.");
                }
                if (!placed && wait)
                {
                    Later.Add(row);
                }
            }
            Rows.Clear();
            ByPlace.Clear();
            Stocked.Clear();
        }

        // One row back. False when the place, the day or the plan it belongs to is not in the save.
        private static bool Back(GameInstance save, GoodsRow row)
        {
            switch (row.Kind)
            {
                case GoodsRowKind.Hands:
                    BackHands(save, row);
                    return true;
                case GoodsRowKind.Sales:
                case GoodsRowKind.Costs:
                    return BackStatement(save, row);
                case GoodsRowKind.Targets:
                    return BackTargets(save, row);
                case GoodsRowKind.Manual:
                case GoodsRowKind.Originals:
                    return BackPricing(save, row);
                case GoodsRowKind.Bags when row.Street.Length == 0:
                    BackBags(CargoOf(save, row), row);
                    return true;
            }
            if (!ByPlace.TryGetValue(GoodsRules.Key(row.Street, row.Number), out BuildingRegistration reg))
            {
                return false;
            }
            switch (row.Kind)
            {
                case GoodsRowKind.Offered:
                    BackNames(reg, row);
                    break;
                case GoodsRowKind.Prices:
                    reg.retailPrices = BackPrices(reg.retailPrices, row);
                    break;
                case GoodsRowKind.Kept:
                    reg.storedRetailPrices = BackPrices(reg.storedRetailPrices, row);
                    break;
                case GoodsRowKind.History:
                    for (int h = 0; reg.orderHistory != null && h < reg.orderHistory.Count; h++)
                    {
                        OrderHistoryEntry day = reg.orderHistory[h];
                        if (day != null && day.dayNumber == row.Day)
                        {
                            day.itemSales = BackWhole(day.itemSales, ReportName, row, null);
                            break;
                        }
                    }
                    break;
                case GoodsRowKind.Orders:
                    BackOrders(reg, row);
                    break;
                case GoodsRowKind.Bags:
                    BackBags(reg.itemInstances != null && reg.itemInstances.TryGetValue(row.Extra, out ItemInstance piece) && piece != null ? piece.cargoInstances : null, row);
                    break;
                case GoodsRowKind.Exports:
                    for (int c = 0; _sameDay && reg.factoryExports != null && c < row.Cells.Count; c++)
                    {
                        GoodDef good = GoodsCatalogue.ById(row.Cells[c].Id);
                        FactoryExport export = row.Cells[c].Index < reg.factoryExports.Count ? reg.factoryExports[row.Cells[c].Index] : null;
                        if (good != null && export != null && export.itemName == GoodsCatalogue.StandIn(good))
                        {
                            export.itemName = good.Item;
                            LoadedBack++;
                        }
                    }
                    break;
            }
            return true;
        }

        // The kept objects of a row back into their list, each where it was, unless the list has one of that name already.
        private static List<T> BackWhole<T>(List<T> list, Func<T, string> name, GoodsRow row, Func<T, T, bool> same) where T : class
        {
            list = list ?? new List<T>();
            for (int c = 0; c < row.Cells.Count; c++)
            {
                GoodDef good = GoodsCatalogue.ById(row.Cells[c].Id);
                int slot = row.Cells[c].Entry;
                if (good == null || _kept == null || slot >= _kept.Length || !(_kept[slot] is T item) || name(item) != good.Item)
                {
                    continue;
                }
                bool has = false;
                for (int i = 0; !has && i < list.Count; i++)
                {
                    has = list[i] != null && name(list[i]) == good.Item && (same == null || same(list[i], item));
                }
                if (!has)
                {
                    list.Insert(GoodsLine.Place(row.Cells[c].Index, list.Count), item);
                    LoadedBack++;
                }
            }
            return list;
        }

        // A place offers a good again. The player's own place only while a shelf or a till of it still holds the good as its
        // stock: that is the game's own rule for what a business of the player's offers, and the game's check at a load without
        // the mod empties such a shelf.
        private static void BackNames(BuildingRegistration reg, GoodsRow row)
        {
            if (reg.cachedAvailableProducts == null)
            {
                reg.cachedAvailableProducts = new List<string>();
            }
            List<string> names = reg.cachedAvailableProducts;
            if (reg.RentedByPlayer)
            {
                Stocked.Clear();
                if (reg.itemInstances != null)
                {
                    foreach (ItemInstance instance in reg.itemInstances.Values)
                    {
                        if (instance == null || instance.cargoInstances == null || instance.cargoInstances.Count != 1 || instance.cargoInstances[0] == null
                            || !GoodsCatalogue.Is(instance.cargoInstances[0].itemName))
                        {
                            continue;
                        }
                        Item shelf = ItemsGetter.GetByName(instance.itemName, true);
                        if (shelf != null && (shelf.type & (ItemType.PointOfSale | ItemType.ShowcaseShelf)) != 0)
                        {
                            Stocked.Add(instance.cargoInstances[0].itemName);
                        }
                    }
                }
            }
            for (int c = 0; c < row.Cells.Count; c++)
            {
                GoodDef good = GoodsCatalogue.ById(row.Cells[c].Id);
                if (good == null || names.Contains(good.Item) || (reg.RentedByPlayer && !Stocked.Contains(good.Item)))
                {
                    continue;
                }
                names.Insert(GoodsLine.Place(row.Cells[c].Index, names.Count), good.Item);
                LoadedBack++;
            }
        }

        private static List<RetailPrice> BackPrices(List<RetailPrice> prices, GoodsRow row)
        {
            prices = prices ?? new List<RetailPrice>();
            for (int c = 0; c < row.Cells.Count; c++)
            {
                GoodDef good = GoodsCatalogue.ById(row.Cells[c].Id);
                bool has = good == null;
                for (int p = 0; !has && p < prices.Count; p++)
                {
                    has = prices[p] != null && prices[p].itemName == good.Item;
                }
                if (has)
                {
                    continue;
                }
                prices.Insert(GoodsLine.Place(row.Cells[c].Index, prices.Count), new RetailPrice { itemName = good.Item, price = row.Cells[c].Price });
                LoadedBack++;
            }
            return prices;
        }

        // What a bag holds has its goods' names back, where it still lies where the file had it.
        private static void BackBags(List<CargoInstance> cargo, GoodsRow row)
        {
            for (int c = 0; _sameDay && cargo != null && c < row.Cells.Count; c++)
            {
                GoodsCell cell = row.Cells[c];
                GoodDef good = GoodsCatalogue.ById(cell.Id);
                List<NestedCargoInstance> held = cell.Index < cargo.Count && cargo[cell.Index] != null ? cargo[cell.Index].nestedCargoInstances : null;
                NestedCargoInstance thing = held != null && cell.Entry < held.Count ? held[cell.Entry] : null;
                if (good != null && thing != null && thing.itemName == GoodsCatalogue.StandIn(good))
                {
                    thing.itemName = good.Item;
                    LoadedBack++;
                }
            }
        }

        // The cargo a row of bags without a place lies in: a vehicle's by its id, or what the player carries.
        private static List<CargoInstance> CargoOf(GameInstance save, GoodsRow row)
        {
            if (row.Number == GoodsLine.InHands)
            {
                ItemInstance held = HeldIn(save);
                return held != null ? held.cargoInstances : null;
            }
            List<VehicleInstance> vehicles = row.Number == GoodsLine.InVehicle ? save.VehicleInstances : row.Number == GoodsLine.InDriversVehicle ? save.privateDriverVehicleInstances : null;
            for (int v = 0; vehicles != null && v < vehicles.Count; v++)
            {
                if (vehicles[v] != null && vehicles[v].id == row.Extra)
                {
                    return vehicles[v].cargoInstances;
                }
            }
            return null;
        }

        private static void BackOrders(BuildingRegistration reg, GoodsRow row)
        {
            List<Order> orders = reg.unprocessedCompletedOrders;
            for (int c = 0; _sameDay && orders != null && c < row.Cells.Count; c++)
            {
                GoodsCell cell = row.Cells[c];
                GoodDef good = GoodsCatalogue.ById(cell.Id);
                Order order = cell.Index < orders.Count ? orders[cell.Index] : null;
                OrderEntry entry = good != null && order != null && order.entries != null && cell.Entry < order.entries.Count ? order.entries[cell.Entry] : null;
                if (entry != null && entry.itemName == GoodsCatalogue.StandIn(good))
                {
                    entry.itemName = good.Item;
                    LoadedBack++;
                }
            }
        }

        private static void BackHands(GameInstance save, GoodsRow row)
        {
            GoodDef good = row.Cells.Count > 0 ? GoodsCatalogue.ById(row.Cells[0].Id) : null;
            ItemInstance held = save.charactersData != null && save.charactersData.Count > 0 && save.charactersData[0] != null ? save.charactersData[0].itemInHands : null;
            if (_sameDay && good != null && held != null && held.itemName == GoodsCatalogue.StandIn(good) && ItemLooks[GoodsCatalogue.IndexOf(good)] != null)
            {
                held.itemName = good.Item;
                Forget(held);
                LoadedBack++;
            }
        }

        private static bool BackStatement(GameInstance save, GoodsRow row)
        {
            List<FinancialSummary> all = save.financialSummaries;
            for (int s = 0; all != null && s < all.Count; s++)
            {
                FinancialSummary summary = all[s];
                if (summary == null || summary.dayNumber != row.Day || summary.businessIncomeStatements == null)
                {
                    continue;
                }
                for (int b = 0; b < summary.businessIncomeStatements.Count; b++)
                {
                    FinancialSummary.BusinessIncomeStatement statement = summary.businessIncomeStatements[b];
                    if (statement == null || statement.Address == null || statement.Address.streetNumber != row.Number || statement.Address.streetName != row.Street)
                    {
                        continue;
                    }
                    if (row.Kind == GoodsRowKind.Sales)
                    {
                        statement.Sales = BackWhole(statement.Sales, LineName, row, null);
                    }
                    else
                    {
                        statement.Resources = BackWhole(statement.Resources, LineName, row, null);
                    }
                    return true;
                }
            }
            return false;
        }

        private static bool BackTargets(GameInstance save, GoodsRow row)
        {
            List<LogisticsManagerPlan> plans = save.logisticsManagerPlans;
            for (int p = 0; plans != null && p < plans.Count; p++)
            {
                LogisticsManagerPlan plan = plans[p];
                if (plan == null || plan.id != row.Street || plan.destinations == null)
                {
                    continue;
                }
                for (int d = 0; d < plan.destinations.Count; d++)
                {
                    LogisticsManagerPlanDestination to = plan.destinations[d];
                    Address at = to != null ? to.deliveryTargetAddress : null;
                    if (at == null || at.streetNumber != row.Number || at.streetName != row.Extra)
                    {
                        continue;
                    }
                    if (to.stockTargets == null)
                    {
                        to.stockTargets = new List<ItemAmountTarget>();
                    }
                    for (int c = 0; c < row.Cells.Count; c++)
                    {
                        GoodDef good = GoodsCatalogue.ById(row.Cells[c].Id);
                        bool has = good == null;
                        for (int i = 0; !has && i < to.stockTargets.Count; i++)
                        {
                            has = to.stockTargets[i] != null && to.stockTargets[i].itemName == good.Item;
                        }
                        if (!has)
                        {
                            to.stockTargets.Insert(GoodsLine.Place(row.Cells[c].Index, to.stockTargets.Count), new ItemAmountTarget(good.Item, row.Cells[c].Entry));
                            LoadedBack++;
                        }
                    }
                    return true;
                }
                return false;   // the plan is there, its destination (a place of the mod's districts) is not
            }
            return false;
        }

        private static bool BackPricing(GameInstance save, GoodsRow row)
        {
            List<PricingManagerPlan> plans = save.pricingManagerPlans;
            for (int p = 0; plans != null && p < plans.Count; p++)
            {
                PricingManagerPlan plan = plans[p];
                if (plan == null || plan.id != row.Street)
                {
                    continue;
                }
                if (row.Kind == GoodsRowKind.Originals)
                {
                    plan.originalStorePrices = BackWhole(plan.originalStorePrices, OriginalName, row, SameShop);
                    return true;
                }
                if (plan.manuallyPricedItems == null)
                {
                    plan.manuallyPricedItems = new HashSet<string>();
                }
                for (int c = 0; c < row.Cells.Count; c++)
                {
                    GoodDef good = GoodsCatalogue.ById(row.Cells[c].Id);
                    if (good != null && plan.manuallyPricedItems.Add(good.Item))
                    {
                        LoadedBack++;
                    }
                }
                return true;
            }
            return false;
        }

        // The city stands, so its districts are known: what the kept entries and events of the goods say of a district of the
        // mod's own that is not in this city (switched off since the save) goes, as the mod's own records of such a district stay
        // out of the game's lists. Then each good has its entry, with every district of the city in it.
        private static void Tidy(GameInstance save)
        {
            List<string> districts = NeighborhoodHelper.Neighborhoods;
            if (save == null || districts == null || districts.Count == 0)
            {
                return;
            }
            for (int e = 0; save.productMarketEntries != null && e < save.productMarketEntries.Count; e++)
            {
                ProductMarketEntry entry = save.productMarketEntries[e];
                if (entry == null || entry.demandValues == null || !GoodsCatalogue.Is(entry.itemName))
                {
                    continue;
                }
                for (int d = entry.demandValues.Count - 1; d >= 0; d--)
                {
                    NeighborhoodDemand demand = entry.demandValues[d];
                    if (demand != null && DistrictSaveRules.IsModId(demand.neighborhood) && !districts.Contains(demand.neighborhood))
                    {
                        entry.demandValues.RemoveAt(d);
                    }
                }
            }
            for (int e = save.marketEvents != null ? save.marketEvents.Count - 1 : -1; e >= 0; e--)
            {
                MarketEvent happening = save.marketEvents[e];
                if (happening != null && GoodsCatalogue.Is(happening.itemName) && DistrictSaveRules.IsModId(happening.neighbourhood) && !districts.Contains(happening.neighbourhood))
                {
                    save.marketEvents.RemoveAt(e);
                }
            }
        }
    }
}
