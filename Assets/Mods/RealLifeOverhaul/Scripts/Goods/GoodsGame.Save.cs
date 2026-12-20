using System;
using System.Collections.Generic;
using System.Threading;
using BigAmbitions.Items;
using Buildings.Factory;
using Buildings.Office.Headquarters;
using Entities;
using RealLifeOverhaul.DistrictSave;
using UnityEngine;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods and a save. A good is an item of the game's, so stock, furniture, orders and prices of goods are saved as the
    /// game saves its own, and a save loads with the mod exactly as it was. Without the mod the game's own check at a load
    /// (its CompatibilityItemValidator) takes unknown items out of the shops, the vehicles, the delivery contracts and the
    /// importers' orders, and pays back stored stock and furniture, not what is on a shop's shelves; but it does not look at the market's entries and events, a
    /// place's list of what it offers, its prices, its sales of past days and the income statements made from them, its orders
    /// and exports of the day, a logistics plan's stock targets, a pricing plan's lists, what the player carries, or what lies
    /// in a shopping bag that was put down, and the game then faults over a name it does not know (at midnight, in BizMan, in
    /// EconoView, at the till, at the fridge). So, whatever the
    /// option says and whatever is switched off, the file a save writes names no good in those places: at the game's "a save is
    /// being written" they are taken out (or, where the day's money hangs on them, written under the game's good each stands in
    /// for), with a line in the mod's section of the save that says where each was; the moment the file is written everything
    /// is put back in memory, the same objects in the same places (<see cref="GoodsJournal"/>). The next load with the mod
    /// reads the line before the city is built and puts everything back into the save. Nothing here costs a frame: a save
    /// walks the places once, comparing names.
    /// </summary>
    public static partial class GoodsGame
    {
        private const int StatementDays = 5;   // days of income statements kept to the line: the game's EconoView shows the last four
        private const int HistoryDays = 16;    // days the game keeps a place's sales

        private static readonly Action SaveStep = OnSave;
        private static readonly Application.LogCallback Heard = OnLog;
        private static readonly Action<object, string> NameOrder = (o, name) => ((OrderEntry)o).itemName = name;
        private static readonly Action<object, string> NameItem = (o, name) =>
        {
            var item = (ItemInstance)o;
            item.itemName = name;
            Forget(item);   // whatever asks what it is while it carries the other name is not remembered
        };
        private static readonly Action<object, string> NameChild = (o, name) => ((AttachableChild)o).childItemName = name;
        private static readonly Action<object, string> NameExport = (o, name) => ((FactoryExport)o).itemName = name;
        private static readonly Action<object, string> NameNested = (o, name) => ((NestedCargoInstance)o).itemName = name;
        private static readonly Func<OrderHistoryEntry.ItemReport, string> ReportName = r => r.itemName;
        private static readonly Func<FinancialSummary.BusinessIncomeStatement.TransactionGroupEntry, string> LineName = l => l.ItemName;
        private static readonly Func<OriginalStorePrice, string> OriginalName = o => o.itemName;
        private static readonly Func<OriginalStorePrice, OriginalStorePrice, bool> SameShop = (a, b) => a.storeAddress == b.storeAddress;
        private static readonly GoodsJournal Journal = new GoodsJournal();
        private static readonly List<GoodsRow> Rows = new List<GoodsRow>(128);
        private static readonly List<GoodsRow> Later = new List<GoodsRow>(8);   // rows whose place or plan the save does not hold now
        private static readonly List<object> Kept = new List<object>(64);
        private static readonly List<int> Found = new List<int>(16);
        private static readonly Dictionary<string, BuildingRegistration> ByPlace = new Dictionary<string, BuildingRegistration>(512);
        private static readonly HashSet<string> Stocked = new HashSet<string>();
        private static bool _listening, _sameDay, _packFailed;
        private static volatile bool _armed;
        private static int _mainThread = -1, _lost, _statementsCleanTo = int.MinValue;
        private static string _prefix;
        private static GameInstance _restoredFor;
        private static object[] _kept;   // the objects the waiting rows point into

        /// <summary>True between a save's write and the goods going back into the save: the director's next look then calls <see cref="AfterSave"/>.</summary>
        public static bool SaveOpen => Journal.Count > 0;

        /// <summary>What the last save kept out of its file, and what the last load put back, for the test and the check line.</summary>
        public static int SavedOut { get; private set; }

        public static int LoadedBack { get; private set; }

        /// <summary>Rows of the save's line whose place or plan is not in the save now; they are written again at the next save.</summary>
        public static int Waiting => Later.Count;

        private static void SaveStart()
        {
            SaveHook.KeepEssential(SaveStep);
        }

        // ---------------------------------------------------------------- a save

        // In the game's save event. Everything it takes out or renames goes through the journal, so that whatever happens in
        // here the journal alone says what to undo.
        private static void OnSave()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null)
            {
                return;
            }
            if (Journal.Count > 0)
            {
                PutBack();
            }
            if (!ReferenceEquals(_restoredFor, save))
            {
                Restore(save);   // a save that came some way past both of the load's steps: its line is read before it is written over
            }
            Rows.Clear();
            Kept.Clear();
            try
            {
                TakeMarket(save);
                List<BuildingRegistration> all = save.BuildingRegistrations;
                for (int r = 0; all != null && r < all.Count; r++)
                {
                    if (all[r] != null)
                    {
                        TakePlace(all[r]);
                    }
                }
                TakeHands(save);
                TakeBags(save);
                TakeStatements(save);
                TakePlans(save);
                Carry(save);
                object[] whole = Kept.Count > 0 ? Kept.ToArray() : null;
                _kept = Later.Count > 0 ? whole : null;   // the waiting rows point into this save's objects from here on
                if (save.modData == null)
                {
                    save.modData = new Dictionary<string, string>();
                }
                if (Rows.Count > 0)
                {
                    save.modData[GoodsLine.Key] = GoodsLine.Write(save.Day, Rows);
                }
                else
                {
                    save.modData.Remove(GoodsLine.Key);
                }
                save.modData.Remove(GoodsLine.MarketKey);   // never an older save's objects beside this save's rows
                if (whole != null)
                {
                    try
                    {
                        save.modData[GoodsLine.MarketKey] = DistrictSaveCodec.Encode(whole);
                    }
                    catch (Exception e)
                    {
                        if (!_packFailed)
                        {
                            _packFailed = true;
                            Logger?.Warn("Goods: the goods' market entries and sales lines could not be packed for the save (" + e.GetType().Name
                                         + "); the save keeps the goods' prices and lists, and the game makes the market's entries again at a load.");
                        }
                    }
                }
                SavedOut = Journal.Count;
            }
            finally
            {
                Rows.Clear();
                Kept.Clear();
                if (Journal.Count > 0)
                {
                    Arm();
                }
            }
        }

        // The engine's log is listened to for the game's own line that the file is written, which comes while its save call still
        // runs on this thread: the moment everything goes back. The frame after is the fallback (AfterSave).
        private static void Arm()
        {
            _mainThread = Thread.CurrentThread.ManagedThreadId;
            _prefix = DistrictSaveRules.WrittenPrefix(SaveGamePathHelper.GetTempSavePath());
            if (!_listening)
            {
                _listening = true;
                Application.logMessageReceivedThreaded += Heard;
            }
            _armed = true;
            GoodsDirector.SaveWritten();
        }

        // From any thread, for every line logged. Nothing here may log (it would come back here).
        private static void OnLog(string text, string stack, LogType type)
        {
            try
            {
                if (_armed && Thread.CurrentThread.ManagedThreadId == _mainThread && DistrictSaveRules.IsWrittenLine(text, _prefix))
                {
                    PutBack();
                }
            }
            catch (Exception)
            {
                // the director's next look puts back what is left
            }
        }

        /// <summary>After a save, if the game's line did not come: everything back. Says once if a step could not be undone.</summary>
        public static void AfterSave()
        {
            if (Journal.Count > 0)
            {
                PutBack();
            }
            if (_lost > 0)
            {
                Logger?.Warn("Goods: " + _lost + " of the goods' entries could not be put back after a save; the game makes them again at its next midnight.");
                _lost = 0;
            }
        }

        private static void PutBack()
        {
            _armed = false;
            _lost += Journal.PutBack();
        }

        /// <summary>
        /// The goods' director goes. With its city, nothing of the save is held any longer. While the city stands (the save was
        /// prepared for removing the mod) the save is still the one that was read, and its line is not read a second time.
        /// </summary>
        public static void SaveEnd()
        {
            AfterSave();
            if (SaveGameManager.Current != null && InstanceBehavior<GameManager>.Instance != null && !GameManager.isCitySceneBeingUnloaded)
            {
                return;
            }
            Later.Clear();
            _kept = null;
            _restoredFor = null;
            _statementsCleanTo = int.MinValue;
        }

        // The market's entries and events of the goods leave the lists and are kept whole, in the game's own serializer.
        private static void TakeMarket(GameInstance save)
        {
            for (int e = save.productMarketEntries != null ? save.productMarketEntries.Count - 1 : -1; e >= 0; e--)
            {
                ProductMarketEntry entry = save.productMarketEntries[e];
                if (entry != null && GoodsCatalogue.Is(entry.itemName))
                {
                    Kept.Add(Journal.Take(save.productMarketEntries, e));
                }
            }
            for (int e = save.marketEvents != null ? save.marketEvents.Count - 1 : -1; e >= 0; e--)
            {
                MarketEvent happening = save.marketEvents[e];
                if (happening != null && GoodsCatalogue.Is(happening.itemName))
                {
                    Kept.Add(Journal.Take(save.marketEvents, e));
                }
            }
        }

        // One place: what stands in it, what it offers, its prices, its past days' sales, and its orders and exports of the day.
        private static void TakePlace(BuildingRegistration reg)
        {
            TakePieces(reg);
            TakeNames(reg, reg.cachedAvailableProducts);
            TakePrices(reg, reg.retailPrices, GoodsRowKind.Prices);
            TakePrices(reg, reg.storedRetailPrices, GoodsRowKind.Kept);
            for (int h = 0; reg.orderHistory != null && h < reg.orderHistory.Count; h++)
            {
                OrderHistoryEntry day = reg.orderHistory[h];
                if (day != null)
                {
                    TakeWhole(day.itemSales, ReportName, GoodsRowKind.History, reg.StreetName, reg.StreetNumber, day.dayNumber);
                }
            }
            GoodsRow orders = null;
            for (int o = 0; reg.unprocessedCompletedOrders != null && o < reg.unprocessedCompletedOrders.Count; o++)
            {
                Order order = reg.unprocessedCompletedOrders[o];
                for (int e = 0; order != null && order.entries != null && e < order.entries.Count; e++)
                {
                    OrderEntry entry = order.entries[e];
                    GoodDef good = entry != null ? GoodsCatalogue.Of(entry.itemName) : null;
                    if (good == null)
                    {
                        continue;
                    }
                    orders = orders ?? RowFor(reg, GoodsRowKind.Orders);
                    orders.Cells.Add(new GoodsCell { Index = o, Entry = e, Id = good.Id });
                    Journal.Rename(entry, NameOrder, entry.itemName, GoodsCatalogue.StandIn(good));
                }
            }
            GoodsRow exports = null;
            for (int x = 0; reg.factoryExports != null && x < reg.factoryExports.Count; x++)
            {
                FactoryExport export = reg.factoryExports[x];
                GoodDef good = export != null ? GoodsCatalogue.Of(export.itemName) : null;
                if (good == null)
                {
                    continue;
                }
                exports = exports ?? RowFor(reg, GoodsRowKind.Exports);
                exports.Cells.Add(new GoodsCell { Index = x, Id = good.Id });
                Journal.Rename(export, NameExport, export.itemName, GoodsCatalogue.StandIn(good));
            }
        }

        private static void TakePieces(BuildingRegistration reg)
        {
            if (reg.itemInstances == null)
            {
                return;
            }
            foreach (ItemInstance piece in reg.itemInstances.Values)
            {
                if (piece != null)
                {
                    TakeChildren(piece);
                    TakeBags(piece.cargoInstances, reg.StreetName, reg.StreetNumber, piece.id);
                }
            }
        }

        // A counter or a desk keeps the names of the things standing on it, and the game asks each hour what they are where a till or a computer stands there. Its check
        // at a load takes the good itself out of the place and leaves the name, and it then faults over it: the shop's hours are lost, and in a skip of time the clock
        // stands still. So the file names the game's good there. No row is needed: the thing itself says what it is at the next load (RestoreChildren).
        private static void TakeChildren(ItemInstance holder)
        {
            for (int s = 0; holder.stackedItems != null && s < holder.stackedItems.Count; s++)
            {
                AttachableChild child = holder.stackedItems[s];
                GoodDef good = child != null ? GoodsCatalogue.Of(child.childItemName) : null;
                if (good != null)
                {
                    Journal.Rename(child, NameChild, child.childItemName, GoodsCatalogue.StandIn(good));
                }
            }
        }

        // The bags that lie in no place: in a vehicle of the player's, in a private driver's, in a box or on a hand truck the player carries.
        private static void TakeBags(GameInstance save)
        {
            TakeBags(save.VehicleInstances, GoodsLine.InVehicle);
            TakeBags(save.privateDriverVehicleInstances, GoodsLine.InDriversVehicle);
            ItemInstance held = HeldIn(save);
            TakeBags(held != null ? held.cargoInstances : null, string.Empty, GoodsLine.InHands, string.Empty);
        }

        private static void TakeBags(List<VehicleInstance> vehicles, int where)
        {
            for (int v = 0; vehicles != null && v < vehicles.Count; v++)
            {
                if (vehicles[v] != null)
                {
                    TakeBags(vehicles[v].cargoInstances, string.Empty, where, vehicles[v].id);
                }
            }
        }

        // What a bag holds that was put down is cargo inside cargo, where the game's check at a load does not look: a bag of goods in a car or on a shelf would keep
        // names it does not know, show them raw and fault at a fridge. So the file names the game's goods there; the row says what each was.
        private static void TakeBags(List<CargoInstance> cargo, string street, int number, string holder)
        {
            GoodsRow row = null;
            for (int c = 0; cargo != null && c < cargo.Count; c++)
            {
                List<NestedCargoInstance> held = cargo[c] != null ? cargo[c].nestedCargoInstances : null;
                for (int k = 0; held != null && k < held.Count; k++)
                {
                    GoodDef good = held[k] != null ? GoodsCatalogue.Of(held[k].itemName) : null;
                    if (good == null)
                    {
                        continue;
                    }
                    if (row == null)
                    {
                        row = new GoodsRow { Kind = GoodsRowKind.Bags, Street = street ?? string.Empty, Number = number, Extra = holder ?? string.Empty };
                        Rows.Add(row);
                    }
                    row.Cells.Add(new GoodsCell { Index = c, Entry = k, Id = good.Id });
                    Journal.Rename(held[k], NameNested, held[k].itemName, GoodsCatalogue.StandIn(good));
                }
            }
        }

        // What the player has in the hands, or null.
        private static ItemInstance HeldIn(GameInstance save)
        {
            return save.charactersData != null && save.charactersData.Count > 0 && save.charactersData[0] != null ? save.charactersData[0].itemInHands : null;
        }

        private static GoodsRow RowFor(BuildingRegistration reg, GoodsRowKind kind)
        {
            var row = new GoodsRow { Kind = kind, Street = reg.StreetName ?? string.Empty, Number = reg.StreetNumber };
            Rows.Add(row);
            return row;
        }

        // The goods' entries of a list leave it and are kept whole; the row made for them says where each was and which of the
        // kept objects it is.
        private static void TakeWhole<T>(List<T> list, Func<T, string> name, GoodsRowKind kind, string street, int number, int day) where T : class
        {
            Found.Clear();
            for (int i = 0; list != null && i < list.Count; i++)
            {
                if (list[i] != null && GoodsCatalogue.Is(name(list[i])))
                {
                    Found.Add(i);
                }
            }
            if (Found.Count == 0)
            {
                return;
            }
            var row = new GoodsRow { Kind = kind, Street = street ?? string.Empty, Number = number, Day = day };
            Rows.Add(row);
            int first = Kept.Count;
            for (int f = 0; f < Found.Count; f++)
            {
                row.Cells.Add(new GoodsCell { Index = Found[f], Entry = first + f, Id = GoodsCatalogue.Of(name(list[Found[f]])).Id });
                Kept.Add(null);
            }
            for (int f = Found.Count - 1; f >= 0; f--)
            {
                Kept[first + f] = Journal.Take(list, Found[f]);
            }
        }

        private static void TakeNames(BuildingRegistration reg, List<string> names)
        {
            Found.Clear();
            for (int i = 0; names != null && i < names.Count; i++)
            {
                if (GoodsCatalogue.Is(names[i]))
                {
                    Found.Add(i);
                }
            }
            if (Found.Count == 0)
            {
                return;
            }
            GoodsRow row = RowFor(reg, GoodsRowKind.Offered);
            for (int f = 0; f < Found.Count; f++)
            {
                row.Cells.Add(new GoodsCell { Index = Found[f], Id = GoodsCatalogue.Of(names[Found[f]]).Id });
            }
            for (int f = Found.Count - 1; f >= 0; f--)
            {
                Journal.Take(names, Found[f]);
            }
        }

        private static void TakePrices(BuildingRegistration reg, List<RetailPrice> prices, GoodsRowKind kind)
        {
            Found.Clear();
            for (int i = 0; prices != null && i < prices.Count; i++)
            {
                if (prices[i] != null && GoodsCatalogue.Is(prices[i].itemName))
                {
                    Found.Add(i);
                }
            }
            if (Found.Count == 0)
            {
                return;
            }
            GoodsRow row = RowFor(reg, kind);
            for (int f = 0; f < Found.Count; f++)
            {
                RetailPrice price = prices[Found[f]];
                row.Cells.Add(new GoodsCell { Index = Found[f], Id = GoodsCatalogue.Of(price.itemName).Id, Price = price.price });
            }
            for (int f = Found.Count - 1; f >= 0; f--)
            {
                Journal.Take(prices, Found[f]);
            }
        }

        // A good the player carries by itself (a pot picked up) is written as the game's good it stands in for. A box of goods in
        // the hands is cargo, which the game's own check sees to.
        private static void TakeHands(GameInstance save)
        {
            ItemInstance held = HeldIn(save);
            GoodDef good = held != null ? GoodsCatalogue.Of(held.itemName) : null;
            if (good == null)
            {
                return;
            }
            var row = new GoodsRow { Kind = GoodsRowKind.Hands };
            row.Cells.Add(new GoodsCell { Id = good.Id });
            Rows.Add(row);
            Journal.Rename(held, NameItem, held.itemName, GoodsCatalogue.StandIn(good));
        }

        // The days' income statements, which the game makes from a day's sales and EconoView lists by good. The last days' lines of
        // goods leave for the write and are kept whole. An older day's are dropped for good: nothing reads them (EconoView shows
        // four days), the day's totals stay, and a business's year of days would otherwise be walked and kept at every save.
        private static void TakeStatements(GameInstance save)
        {
            List<FinancialSummary> all = save.financialSummaries;
            int exactFrom = save.Day - StatementDays;
            for (int s = 0; all != null && s < all.Count; s++)
            {
                FinancialSummary summary = all[s];
                if (summary == null || summary.businessIncomeStatements == null || summary.dayNumber <= _statementsCleanTo)
                {
                    continue;
                }
                bool exact = summary.dayNumber >= exactFrom;
                for (int b = 0; b < summary.businessIncomeStatements.Count; b++)
                {
                    FinancialSummary.BusinessIncomeStatement statement = summary.businessIncomeStatements[b];
                    if (statement == null)
                    {
                        continue;
                    }
                    if (exact && statement.Address != null)
                    {
                        TakeWhole(statement.Sales, LineName, GoodsRowKind.Sales, statement.Address.streetName, statement.Address.streetNumber, summary.dayNumber);
                        TakeWhole(statement.Resources, LineName, GoodsRowKind.Costs, statement.Address.streetName, statement.Address.streetNumber, summary.dayNumber);
                    }
                    else
                    {
                        DropLines(statement.Sales);
                        DropLines(statement.Resources);
                    }
                }
            }
            _statementsCleanTo = Math.Max(_statementsCleanTo, exactFrom - 1);
        }

        private static int DropLines(List<FinancialSummary.BusinessIncomeStatement.TransactionGroupEntry> lines)
        {
            int n = 0;
            for (int i = lines != null ? lines.Count - 1 : -1; i >= 0; i--)
            {
                if (lines[i] != null && GoodsCatalogue.Is(lines[i].ItemName))
                {
                    lines.RemoveAt(i);
                    n++;
                }
            }
            return n;
        }

        // The managers' plans. A logistics plan's stock targets of goods would have the game's daily round ask for an item it does
        // not know; a pricing plan's goods priced by hand are looked up at each of its rounds, and its prices from before it are
        // written back into the shops when it ends.
        private static void TakePlans(GameInstance save)
        {
            List<LogisticsManagerPlan> logistics = save.logisticsManagerPlans;
            for (int p = 0; logistics != null && p < logistics.Count; p++)
            {
                LogisticsManagerPlan plan = logistics[p];
                for (int d = 0; plan != null && plan.destinations != null && d < plan.destinations.Count; d++)
                {
                    LogisticsManagerPlanDestination to = plan.destinations[d];
                    List<ItemAmountTarget> targets = to != null ? to.stockTargets : null;
                    Found.Clear();
                    for (int i = 0; targets != null && i < targets.Count; i++)
                    {
                        if (targets[i] != null && GoodsCatalogue.Is(targets[i].itemName))
                        {
                            Found.Add(i);
                        }
                    }
                    if (Found.Count == 0)
                    {
                        continue;
                    }
                    Address at = to.deliveryTargetAddress;
                    var row = new GoodsRow
                    {
                        Kind = GoodsRowKind.Targets, Street = plan.id ?? string.Empty, Number = at != null ? at.streetNumber : 0,
                        Extra = at != null ? at.streetName ?? string.Empty : string.Empty
                    };
                    Rows.Add(row);
                    for (int f = 0; f < Found.Count; f++)
                    {
                        ItemAmountTarget target = targets[Found[f]];
                        row.Cells.Add(new GoodsCell { Index = Found[f], Entry = Math.Max(0, target.targetAmount), Id = GoodsCatalogue.Of(target.itemName).Id });
                    }
                    for (int f = Found.Count - 1; f >= 0; f--)
                    {
                        Journal.Take(targets, Found[f]);
                    }
                }
            }
            List<PricingManagerPlan> pricing = save.pricingManagerPlans;
            for (int p = 0; pricing != null && p < pricing.Count; p++)
            {
                PricingManagerPlan plan = pricing[p];
                if (plan == null)
                {
                    continue;
                }
                TakeWhole(plan.originalStorePrices, OriginalName, GoodsRowKind.Originals, plan.id, 0, 0);
                GoodsRow manual = null;
                for (int i = 0; plan.manuallyPricedItems != null && plan.manuallyPricedItems.Count > 0 && i < Made.Length; i++)
                {
                    if (Made[i] != null && Journal.Drop(plan.manuallyPricedItems, Made[i].itemName))
                    {
                        if (manual == null)
                        {
                            manual = new GoodsRow { Kind = GoodsRowKind.Manual, Street = plan.id ?? string.Empty };
                            Rows.Add(manual);
                        }
                        manual.Cells.Add(new GoodsCell { Id = GoodsCatalogue.All[i].Id });
                    }
                }
            }
        }

        // The rows of the last load whose place or plan is not in the save now (a place of the mod's own districts while those
        // are switched off) are written again, with the objects kept for them, so they are there when the place is.
        private static void Carry(GameInstance save)
        {
            for (int r = Later.Count - 1; r >= 0; r--)
            {
                GoodsRow row = Later[r];
                bool old = row.Kind == GoodsRowKind.Orders || row.Kind == GoodsRowKind.Exports || row.Kind == GoodsRowKind.Hands || row.Kind == GoodsRowKind.Bags
                           || (row.Kind == GoodsRowKind.History && row.Day < save.Day - HistoryDays)
                           || ((row.Kind == GoodsRowKind.Sales || row.Kind == GoodsRowKind.Costs) && row.Day < save.Day - StatementDays);
                bool whole = GoodsLine.Dated(row.Kind) || row.Kind == GoodsRowKind.Originals;
                for (int c = row.Cells.Count - 1; !old && whole && c >= 0; c--)
                {
                    GoodsCell cell = row.Cells[c];
                    object kept = _kept != null && cell.Entry < _kept.Length ? _kept[cell.Entry] : null;
                    if (kept == null)
                    {
                        row.Cells.RemoveAt(c);
                        continue;
                    }
                    cell.Entry = Kept.Count;
                    Kept.Add(kept);
                    row.Cells[c] = cell;
                }
                if (old || row.Cells.Count == 0)
                {
                    Later.RemoveAt(r);
                    continue;
                }
                Rows.Add(row);
            }
        }
    }
}
