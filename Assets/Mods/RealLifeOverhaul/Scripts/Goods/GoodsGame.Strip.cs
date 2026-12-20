using System.Collections.Generic;
using BigAmbitions.Items;
using BigAmbitions.Rivals;
using Buildings.Factory;
using Buildings.Office.Headquarters;
using Entities;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods out of a save for good: for "prepare this save for removing the mod" (Meta/SaveTools), and for a build of the
    /// game the goods' prefabs cannot be handed to. Where the save's own step (GoodsGame.Save) keeps the goods out of the file and
    /// puts them back, this changes the save in memory and nothing comes back: every good put down or held as stock becomes the
    /// game's good it stands in for (a flower, an energy drink, a donut, a gift), so the stock and the furniture stay as the
    /// game's own, and every list that names a good loses it. The player's blueprints are files of their own, written without the
    /// goods' names since they are saved that way; the ones from before are cleaned in the same go (GoodsGame.Blueprints).
    /// </summary>
    public static partial class GoodsGame
    {
        /// <summary>
        /// Every good in the save made the game's good it stands in for, or taken out of the lists that only name it. With
        /// <paramref name="placedOnly"/> only what the game would have to make an object for: a good put down, stacked or
        /// carried. Returns how many names changed or left.
        /// </summary>
        public static int Strip(GameInstance save, bool placedOnly = false)
        {
            int n = 0;
            if (save == null)
            {
                return 0;
            }
            if (!placedOnly)
            {
                AfterSave();   // a save's step still open (this runs inside the save's event too): everything is in its list again before it goes for good
            }
            List<BuildingRegistration> all = save.BuildingRegistrations;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (reg == null)
                {
                    continue;
                }
                if (reg.itemInstances != null)
                {
                    foreach (ItemInstance instance in reg.itemInstances.Values)
                    {
                        n += Rename(instance, placedOnly);
                    }
                }
                if (!placedOnly)
                {
                    n += StripPlace(reg);
                }
            }
            ItemInstance held = save.charactersData != null && save.charactersData.Count > 0 && save.charactersData[0] != null ? save.charactersData[0].itemInHands : null;
            n += Rename(held, placedOnly);
            if (placedOnly)
            {
                return n;
            }
            for (int v = 0; save.VehicleInstances != null && v < save.VehicleInstances.Count; v++)
            {
                n += Rename(save.VehicleInstances[v] != null ? save.VehicleInstances[v].cargoInstances : null);
            }
            for (int v = 0; save.privateDriverVehicleInstances != null && v < save.privateDriverVehicleInstances.Count; v++)
            {
                n += Rename(save.privateDriverVehicleInstances[v] != null ? save.privateDriverVehicleInstances[v].cargoInstances : null);
            }
            for (int e = save.productMarketEntries != null ? save.productMarketEntries.Count - 1 : -1; e >= 0; e--)
            {
                if (save.productMarketEntries[e] != null && GoodsCatalogue.Is(save.productMarketEntries[e].itemName))
                {
                    save.productMarketEntries.RemoveAt(e);
                    n++;
                }
            }
            for (int e = save.marketEvents != null ? save.marketEvents.Count - 1 : -1; e >= 0; e--)
            {
                if (save.marketEvents[e] != null && GoodsCatalogue.Is(save.marketEvents[e].itemName))
                {
                    save.marketEvents.RemoveAt(e);
                    n++;
                }
            }
            for (int s = 0; save.financialSummaries != null && s < save.financialSummaries.Count; s++)
            {
                List<FinancialSummary.BusinessIncomeStatement> statements = save.financialSummaries[s] != null ? save.financialSummaries[s].businessIncomeStatements : null;
                for (int b = 0; statements != null && b < statements.Count; b++)
                {
                    if (statements[b] != null)
                    {
                        n += DropLines(statements[b].Sales) + DropLines(statements[b].Resources);   // the day's totals stay; only the goods' own lines go
                    }
                }
            }
            n += StripOrders(save) + StripPlans(save);
            // The save's own line of what its file kept aside goes too, and is not read again: nothing of it may come back.
            if (save.modData != null)
            {
                save.modData.Remove(GoodsLine.Key);
                save.modData.Remove(GoodsLine.MarketKey);
            }
            Later.Clear();
            _kept = null;
            _restoredFor = save;
            return n;
        }

        // One place's lists: what it offers, its prices, its sales of past days, and its orders and exports of the day.
        private static int StripPlace(BuildingRegistration reg)
        {
            int n = Stand(reg.cachedAvailableProducts) + StripPrices(reg.retailPrices) + StripPrices(reg.storedRetailPrices);
            for (int h = 0; reg.orderHistory != null && h < reg.orderHistory.Count; h++)
            {
                List<OrderHistoryEntry.ItemReport> sales = reg.orderHistory[h] != null ? reg.orderHistory[h].itemSales : null;
                for (int i = sales != null ? sales.Count - 1 : -1; i >= 0; i--)
                {
                    if (sales[i] != null && GoodsCatalogue.Is(sales[i].itemName))
                    {
                        sales.RemoveAt(i);   // the day's totals stay; only the good's own line goes
                        n++;
                    }
                }
            }
            for (int o = 0; reg.unprocessedCompletedOrders != null && o < reg.unprocessedCompletedOrders.Count; o++)
            {
                Order order = reg.unprocessedCompletedOrders[o];
                for (int e = 0; order != null && order.entries != null && e < order.entries.Count; e++)
                {
                    string stand = order.entries[e] != null ? StandOf(order.entries[e].itemName) : null;
                    if (stand != null)
                    {
                        order.entries[e].itemName = stand;   // the day's takings are paid as the game's good's
                        n++;
                    }
                }
            }
            for (int x = 0; reg.factoryExports != null && x < reg.factoryExports.Count; x++)
            {
                FactoryExport export = reg.factoryExports[x];
                string stand = export != null ? StandOf(export.itemName) : null;
                if (stand != null)
                {
                    export.itemName = stand;
                    n++;
                }
            }
            if (reg is Entities.Warehouse warehouse && warehouse.deliveryTransactions != null)
            {
                for (int t = 0; t < warehouse.deliveryTransactions.Count; t++)
                {
                    List<DeliveryItem> items = warehouse.deliveryTransactions[t] != null ? warehouse.deliveryTransactions[t].deliveryItems : null;
                    for (int i = 0; items != null && i < items.Count; i++)
                    {
                        string stand = items[i] != null ? StandOf(items[i].itemName) : null;
                        if (stand != null)
                        {
                            items[i].itemName = stand;
                            n++;
                        }
                    }
                }
            }
            return n;
        }

        // The goods leave the delivery contracts, the importers' orders and what was ordered of each this week, and the to-do
        // list, as the game's own check does for a name it does not know.
        private static int StripOrders(GameInstance save)
        {
            int n = 0;
            for (int c = 0; save.DeliveryContracts != null && c < save.DeliveryContracts.Count; c++)
            {
                List<DeliveryContractItem> items = save.DeliveryContracts[c] != null ? save.DeliveryContracts[c].items : null;
                for (int i = items != null ? items.Count - 1 : -1; i >= 0; i--)
                {
                    if (items[i] != null && GoodsCatalogue.Is(items[i].itemName))
                    {
                        items.RemoveAt(i);
                        n++;
                    }
                }
            }
            for (int p = 0; save.importPartnerships != null && p < save.importPartnerships.Count; p++)
            {
                List<ImportProduct> products = save.importPartnerships[p] != null ? save.importPartnerships[p].products : null;
                for (int i = products != null ? products.Count - 1 : -1; i >= 0; i--)
                {
                    if (products[i] != null && GoodsCatalogue.Is(products[i].itemName))
                    {
                        products.RemoveAt(i);
                        n++;
                    }
                }
            }
            if (save.itemsOrderedThisWeekByImporter != null)
            {
                foreach (List<ItemAmountTarget> ordered in save.itemsOrderedThisWeekByImporter.Values)
                {
                    n += StripTargets(ordered);
                }
            }
            for (int t = save.TodoTasks != null ? save.TodoTasks.Count - 1 : -1; t >= 0; t--)
            {
                if (save.TodoTasks[t] != null && GoodsCatalogue.Is(save.TodoTasks[t].itemName))
                {
                    save.TodoTasks.RemoveAt(t);
                    n++;
                }
            }
            return n;
        }

        // The managers' plans and the rivals' defences: every list of theirs that names a good loses it.
        private static int StripPlans(GameInstance save)
        {
            int n = 0;
            for (int p = 0; save.logisticsManagerPlans != null && p < save.logisticsManagerPlans.Count; p++)
            {
                LogisticsManagerPlan plan = save.logisticsManagerPlans[p];
                for (int d = 0; plan != null && plan.destinations != null && d < plan.destinations.Count; d++)
                {
                    n += StripTargets(plan.destinations[d] != null ? plan.destinations[d].stockTargets : null);
                }
            }
            for (int p = 0; save.pricingManagerPlans != null && p < save.pricingManagerPlans.Count; p++)
            {
                PricingManagerPlan plan = save.pricingManagerPlans[p];
                if (plan == null)
                {
                    continue;
                }
                n += StripPrices(plan.appliedPrices);
                for (int i = plan.originalStorePrices != null ? plan.originalStorePrices.Count - 1 : -1; i >= 0; i--)
                {
                    if (plan.originalStorePrices[i] != null && GoodsCatalogue.Is(plan.originalStorePrices[i].itemName))
                    {
                        plan.originalStorePrices.RemoveAt(i);
                        n++;
                    }
                }
                for (int i = plan.cachedSuggestions != null ? plan.cachedSuggestions.Count - 1 : -1; i >= 0; i--)
                {
                    if (plan.cachedSuggestions[i] != null && GoodsCatalogue.Is(plan.cachedSuggestions[i].itemName))
                    {
                        plan.cachedSuggestions.RemoveAt(i);
                        n++;
                    }
                }
                for (int i = 0; plan.manuallyPricedItems != null && i < Made.Length; i++)
                {
                    n += Made[i] != null && plan.manuallyPricedItems.Remove(Made[i].itemName) ? 1 : 0;
                }
            }
            for (int r = 0; save.specialRivalStates != null && r < save.specialRivalStates.Count; r++)
            {
                List<DefenseState> defences = save.specialRivalStates[r] != null ? save.specialRivalStates[r].defenseStates : null;
                for (int d = 0; defences != null && d < defences.Count; d++)
                {
                    List<string> affected = defences[d] != null ? defences[d].affectedItems : null;
                    for (int i = affected != null ? affected.Count - 1 : -1; i >= 0; i--)
                    {
                        if (GoodsCatalogue.Is(affected[i]))
                        {
                            affected.RemoveAt(i);
                            n++;
                        }
                    }
                }
            }
            return n;
        }

        private static int StripTargets(List<ItemAmountTarget> targets)
        {
            int n = 0;
            for (int i = targets != null ? targets.Count - 1 : -1; i >= 0; i--)
            {
                if (targets[i] != null && GoodsCatalogue.Is(targets[i].itemName))
                {
                    targets.RemoveAt(i);
                    n++;
                }
            }
            return n;
        }

        private static int StripPrices(List<RetailPrice> prices)
        {
            int n = 0;
            for (int p = prices != null ? prices.Count - 1 : -1; p >= 0; p--)
            {
                if (prices[p] != null && GoodsCatalogue.Is(prices[p].itemName))
                {
                    prices.RemoveAt(p);   // the game sets a price for the stand-in itself
                    n++;
                }
            }
            return n;
        }

        private static string StandOf(string item)
        {
            GoodDef good = GoodsCatalogue.Of(item);
            return good != null ? GoodsCatalogue.StandIn(good) : null;
        }

        // A list of names with every good made its stand-in, none twice.
        private static int Stand(List<string> names)
        {
            int n = 0;
            for (int p = names != null ? names.Count - 1 : -1; p >= 0; p--)
            {
                string stand = StandOf(names[p]);
                if (stand == null)
                {
                    continue;
                }
                n++;
                if (names.Contains(stand))
                {
                    names.RemoveAt(p);
                }
                else
                {
                    names[p] = stand;
                }
            }
            return n;
        }

        // An item of the save: a good put down becomes its stand-in, the goods stacked on it too, and (unless only what is put
        // down is asked for) its cargo.
        private static int Rename(ItemInstance instance, bool placedOnly)
        {
            if (instance == null)
            {
                return 0;
            }
            int n = 0;
            string stand = StandOf(instance.itemName);
            if (stand != null)
            {
                instance.itemName = stand;
                Forget(instance);
                n++;
            }
            for (int s = 0; instance.stackedItems != null && s < instance.stackedItems.Count; s++)
            {
                string child = instance.stackedItems[s] != null ? StandOf(instance.stackedItems[s].childItemName) : null;
                if (child != null)
                {
                    instance.stackedItems[s].childItemName = child;
                    n++;
                }
            }
            return placedOnly ? n : n + Rename(instance.cargoInstances) + RenameShown(instance);
        }

        // What a sign shows, what a shelf that sells by hand sells, and the good a blueprint kept beside either.
        private static int RenameShown(ItemInstance instance)
        {
            int n = 0;
            string shown = StandOf(instance.linkedItemName);
            if (shown != null)
            {
                instance.linkedItemName = shown;
                n++;
            }
            string sold = instance.playerItemPurchaserSettings != null ? StandOf(instance.playerItemPurchaserSettings.itemName) : null;
            if (sold != null)
            {
                instance.playerItemPurchaserSettings.itemName = sold;
            }
            if (GoodsCatalogue.Is(instance.worldSpaceTextValue))
            {
                instance.worldSpaceTextValue = string.Empty;
            }
            return n;
        }

        // An item of the save remembers the game's record of what it is once asked; after its name changed it must ask again.
        private static void Forget(ItemInstance instance)
        {
            System.Reflection.FieldInfo f = GameContract.GoodsItemCache.Field;
            if (f != null)
            {
                f.SetValue(instance, null);
            }
        }

        private static int Rename(List<CargoInstance> cargo)
        {
            int n = 0;
            for (int c = 0; cargo != null && c < cargo.Count; c++)
            {
                if (cargo[c] == null)
                {
                    continue;
                }
                string stand = StandOf(cargo[c].itemName);
                if (stand != null)
                {
                    cargo[c].itemName = stand;
                    cargo[c].ResetItemCached();
                    n++;
                }
                List<NestedCargoInstance> nested = cargo[c].nestedCargoInstances;
                for (int k = 0; nested != null && k < nested.Count; k++)
                {
                    string inner = nested[k] != null ? StandOf(nested[k].itemName) : null;
                    if (inner != null)
                    {
                        nested[k].itemName = inner;
                        n++;
                    }
                }
            }
            return n;
        }
    }
}
