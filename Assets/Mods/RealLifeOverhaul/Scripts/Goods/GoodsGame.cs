using System;
using System.Collections.Generic;
using System.Reflection;
using BAModAPI;
using BigAmbitions.Characters;
using BigAmbitions.Items;
using BigAmbitions.SoundSystem;
using Buildings;
using Entities;
using Helpers;
using Seasons;
using UnityEngine;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods' side that touches the game (docs/features/goods.md), in parts. This one makes the items and gives a city its
    /// trade; Looks hands the game their prefabs and pictures; Lists puts them in the wholesale stores' and the rivals' ranges;
    /// Stands gives them a shelf in the rooms the player buys in; Save keeps their names out of the places of a save's file
    /// where the game without the mod would trip over them, and Blueprints out of a blueprint's.
    ///
    /// At the game's start, whatever the option says (a save that holds one must find its item), every good is made an item of
    /// the game's own kind and handed to its item list, where the game's market gives it a price and a demand in every district
    /// like any other good. Before a city is built and again when it stands (<see cref="Ready"/>) their looks and pictures are
    /// where the game looks its own up, what the save kept aside goes back, and with the option on the shops that sell them and
    /// the shelves that show them know them. In the city (<see cref="Apply"/>) the importers list them too. Nothing here runs
    /// per frame; each part runs at a start, a load, the turn of a day or a switch of the option, and <see cref="Withdraw"/>
    /// puts everything the option's off or the city's end back as it was.
    /// </summary>
    public static partial class GoodsGame
    {
        private const string WholesaleType = "ba:businesstype_wholesalestore", ImportType = "ba:businesstype_importexport";
        private const string TagDatabase = "ItemTagDatabase", Decoration = "ba:itemtag_decoration";
        private const string GameItem = "ba:itemname_";

        public static IModLogger Logger;

        private static readonly Item[] Made = new Item[GoodsCatalogue.All.Length];
        private static string _root;
        private static bool _refitted;

        // What a city's trade changed, kept so a switch of the option or the city's end can put it back.
        private static readonly Dictionary<string, BusinessProduct[]> ProductsWas = new Dictionary<string, BusinessProduct[]>(4);
        private static readonly Dictionary<string, string[]> ShowcaseWas = new Dictionary<string, string[]>(5);
        private static readonly List<KeyValuePair<List<string>, string>> Imported = new List<KeyValuePair<List<string>, string>>(64);   // a list of an importer's, and the good put in it

        /// <summary>What the last city load gave the goods to, for the test and the check line.</summary>
        public static int TypesGiven, ShelvesGiven, ImportersGiven;

        /// <summary>The goods are in the shops' kinds, on the shelves' lists and with the importers in this city.</summary>
        public static bool Trading { get; private set; }

        /// <summary>The goods' items are in the game's list.</summary>
        public static int Registered
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Made.Length; i++)
                {
                    n += Made[i] != null && ItemsGetter.GetByName(Made[i].itemName, true) == Made[i] ? 1 : 0;
                }
                return n;
            }
        }

        /// <summary>
        /// Whether the goods trade in this game: the option is on, and in a Going Public session every machine is known to run
        /// this mod in this version, since the shops' ranges and the market's entries of the goods must be on every machine or on
        /// none. A host knows it when its session refuses a player whose mods differ; a guest when no difference was found.
        /// </summary>
        public static bool Allowed()
        {
            if (!Settings.Goods || !LooksWhole)
            {
                return false;   // switched off, or this build of the game cannot be handed the goods' prefabs: a good put down could not be made
            }
            if (GoingPublic.IsHost && !GoingPublic.RefusesOtherMods)
            {
                return false;
            }
            return !GoingPublic.IsGuest || GoingPublic.ModsAsHost;
        }

        // ---------------------------------------------------------------- the items

        /// <summary>At the game's start, before any save is read: each good made an item and handed to the game. Returns how many stand.</summary>
        public static int Start(ModContext context)
        {
            _root = context.ModRootPath;
            for (int i = 0; i < GoodsCatalogue.All.Length; i++)
            {
                GoodDef good = GoodsCatalogue.All[i];
                try
                {
                    Item present = ItemsGetter.GetByName(good.Item, true);
                    if (present != null)
                    {
                        Made[i] = present;   // a second copy of the mod found the first one's: left as it is
                        continue;
                    }
                    Item item = Make(good);
                    ItemsGetter.RegisterModItem(item);
                    if (ItemsGetter.GetByName(good.Item, true) == item)
                    {
                        Made[i] = item;
                    }
                    else
                    {
                        Logger?.Warn("Goods: the game did not take " + good.Item + " into its item list.");
                    }
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
            }
            Guard.Step("the goods' pictures", Pictures);
            Guard.Step("the goods' place in a save", SaveStart);
            Guard.Step("the goods in a blueprint that is saved", BlueprintsStart);
            return Registered;
        }

        // The game's own good of each kind, as its files have it (cheap flower, energy drink, donut, cheap gift), written out
        // because the game's items are not read yet when the mod starts; Refit takes the ways from the game's own once they are.
        private static Item Make(GoodDef good)
        {
            Item it = ScriptableObject.CreateInstance<Item>();
            it.hideFlags = HideFlags.DontUnloadUnusedAsset;
            it.name = good.Item;
            it.itemName = good.Item;
            it.type = ItemType.RetailProduct;
            it.wholesalePrice = good.WholesaleCents / 100f;
            SetMarket(it, good.MarketCents / 100f);
            it.productSalesRatio = good.Ratio / 1000f;
            it.boxSize = good.Box;
            it.showBoxAsHandItem = true;
            it.canBeGrabbed = true;
            it.degreesPerRotation = 45f;
            it.wallOverlapMargin = 0.1f;
            it.isADemandedProduct = true;
            it.limitDemandToNeighbourhoods = new string[0];
            it.itemsThatCanOverlapWith = new string[0];
            it.itemsWhitelist = new string[0];
            it.itemsThatCanShowcase = new string[0];
            it.itemsBySeason = new ItemSeason[0];
            it.suitableSkills = new string[0];
            it.customizationColors = new Color[0];
            it.producerSettings = new Item.ItemProducerSettings { itemsToProduce = new string[0] };
            it.defaultWorldSpaceKey = string.Empty;
            it.defaultShelfItemName = string.Empty;
            it.consumeHeldPrefabName = string.Empty;
            it.itemToReplaceWithWhenOvertakingBusiness = string.Empty;
            it.vehicleType = string.Empty;
            it.placeSoundType = (SoundType)7;
            it.usingAnimation = (AnimationType)30;
            it.providersNeededToStartGeneratingEvents = 8;
            it.maxWholesaleOrderAmount = 5000;
            it.maxOrderAmountPerImporter = 25000;
            it.gridSize = 0.5f;
            bool stands = GoodsCatalogue.Stands(good);
            if (stands)
            {
                it.isFurniture = true;
                it.gridSize = 0.125f;
                it.stackType = (AttachmentPointType)2;
                it.usingAnimation = (AnimationType)(good.Kind == GoodKind.Flower ? 34 : 30);
                it.providersNeededToStartGeneratingEvents = 6;
                it.maxWholesaleOrderAmount = 3000;
                it.maxOrderAmountPerImporter = 15000;
            }
            else if (good.Kind == GoodKind.Drink)
            {
                it.isConsumable = true;
                it.consumeAnimation = (AnimationType)25;
                it.consumeSoundType = (SoundType)52;
                it.consumeHeldPrefabName = "Visuals/EnergyDrinkHeld";
                it.saturation = good.Saturation;
                it.energy = good.Energy;
                it.maxWholesaleOrderAmount = 10000;
                it.maxOrderAmountPerImporter = 50000;
            }
            else
            {
                it.isConsumable = true;
                it.consumeAnimation = (AnimationType)1;
                it.consumeSoundType = (SoundType)18;
                it.saturation = good.Saturation;
                it.energy = good.Energy;
            }
            // No good carries the game's food delivery tag: what the delivery firm brings, and what the courier's job carries, stay the game's own meals.
            if (stands)
            {
                try
                {
                    it.AddTag(Decoration, TagDatabase);
                }
                catch (Exception e)
                {
                    Logger?.Warn("Goods: " + good.Item + " could not be given its tag (" + e.GetType().Name + "); it stays untagged.");
                }
            }
            return it;
        }

        // The market's price is a private field of the game's item; only the mod's own goods are written to.
        private static void SetMarket(Item item, float price)
        {
            FieldInfo f = GameContract.ItemMarketPrice.Field;
            if (f != null)
            {
                f.SetValue(item, price);
            }
        }

        // From the game's own good of the same kind, once those are loaded: how it is held, eaten and put down, which sounds it makes.
        private static void Refit()
        {
            if (_refitted)
            {
                return;
            }
            bool all = true;
            for (int i = 0; i < Made.Length; i++)
            {
                Item item = Made[i];
                if (item == null)
                {
                    continue;
                }
                Item donor = ItemsGetter.GetByName(GoodsCatalogue.DonorOf(GoodsCatalogue.All[i].Kind), true);
                if (donor == null || donor == item)
                {
                    all = false;
                    continue;
                }
                item.usingAnimation = donor.usingAnimation;
                item.placeSoundType = donor.placeSoundType;
                item.customPlaceSound = donor.customPlaceSound;
                item.playGrabSound = donor.playGrabSound;
                item.grabSoundType = donor.grabSoundType;
                item.stackType = donor.stackType;
                item.gridSize = donor.gridSize;
                item.degreesPerRotation = donor.degreesPerRotation;
                item.consumeAnimation = donor.consumeAnimation;
                item.consumeSoundType = donor.consumeSoundType;
                item.consumeHeldPrefabName = donor.consumeHeldPrefabName ?? string.Empty;
                item.wallOverlapMargin = donor.wallOverlapMargin;
                item.itemPanelMetaView = donor.itemPanelMetaView;
            }
            _refitted = all;
        }

        // ---------------------------------------------------------------- a load

        /// <summary>
        /// Before a city is built (the main menu's unload, a save just read) and again when the city stands. Whatever the option
        /// says, since a save may hold any of the goods: their looks are in the game's prefab lookup and their pictures in its
        /// icon lookup, and what the save's file kept aside goes back into the save. With the option on the shops' kinds and the
        /// shelves know the goods too, so the first thing the game works out for a shop already counts them. Safe to call again.
        /// </summary>
        public static void Ready(GameInstance save)
        {
            Guard.Step("the goods' ways, from the game's own goods", Refit);
            Guard.Step("the goods' looks", Looks);
            Guard.Step("the goods' pictures", PictureKeys);
            if (save != null && !ReferenceEquals(_restoredFor, save))
            {
                Guard.Step("the goods a save kept aside", () => Restore(save));
            }
            if (!LooksWhole)
            {
                // The game could not make a good that is put down, and would stop building the room it stands in: each becomes the
                // game's own flower or gift, here and in the save. Stock on the shelves and in the stores stays what it is.
                Guard.Step("the goods put down made the game's own", () => PutDownGone += Strip(save, true));
                Listed(false);
                return;
            }
            Listed(Settings.Goods);   // before a new city's market is made, and before a save's is made again
            if (Settings.Goods)
            {
                Guard.Step("the goods among what the shops sell", Types);
                Guard.Step("the goods among what the shelves show", Showcase);
            }
        }

        /// <summary>Goods put down that were made the game's own flower or gift, since their prefabs could not be handed to this build of the game.</summary>
        public static int PutDownGone { get; private set; }

        /// <summary>
        /// A city stands (or the option was switched in it): with <paramref name="on"/> the shops' kinds, the shelves and the
        /// importers have the goods and the market has an entry for each; without it everything is as the game has it, the
        /// market and the designer's list of furniture too (<see cref="Listed"/>). The
        /// wholesale stores' and rivals' ranges follow in steps of the director's (<see cref="ListsPlan"/>).
        /// </summary>
        public static void Apply(bool on)
        {
            GameInstance save = SaveGameManager.Current;
            bool was = _listed;
            Ready(save);
            Guard.Step("the goods a save kept aside for a place that came back with the city", () => RestoreLater(save));
            Guard.Step("the goods' market tidied to the city's districts", () => Tidy(save));
            Listed(on);
            if (was != on)
            {
                Guard.Step("the goods in the designer's list of furniture", () => DesignerList(on));
            }
            if (!on)
            {
                Withdraw();
                Guard.Step("the market without the goods", () => LeaveMarket(save));
                Guard.Step("the rivals' ranges without the goods", () => ListsSweep(save));
                return;
            }
            Types();
            Showcase();
            Importers();
            Entries(save);
            Trading = true;
            FlowersMainEnd();   // the city's layouts are new ones at each load
            Guard.Step("the flowers among the florist's main goods", () => FlowersMain(save));
            Guard.Step("the goods a blueprint brought to a shop while they were away", () => UnwrapAll(save));
        }

        // The shops that sell the goods list them among their products, after the game's own. None has the impact of a main good (1),
        // which the game reads in too many places (a new city's rivals, the kinds of shop on offer); see FlowersMain for the florist.
        private static void Types()
        {
            for (int i = 0; i < GoodsCatalogue.All.Length; i++)
            {
                GoodDef good = GoodsCatalogue.All[i];
                for (int s = 0; Made[i] != null && s < good.Sold.Length; s++)
                {
                    string name = good.Sold[s].Type;
                    BusinessType type = BusinessTypeHelper.GetData(name);
                    if (type == null || type.businessProducts == null || Has(type.businessProducts, good.Item))
                    {
                        continue;
                    }
                    if (!ProductsWas.ContainsKey(name))
                    {
                        ProductsWas[name] = type.businessProducts;
                        TypesGiven++;
                    }
                    var all = new BusinessProduct[type.businessProducts.Length + 1];
                    Array.Copy(type.businessProducts, all, all.Length - 1);
                    all[all.Length - 1] = new BusinessProduct { itemName = good.Item, impact = Math.Min(good.Sold[s].Impact, GoodsCatalogue.ImpactMost) / 1000f };
                    type.businessProducts = all;
                    Forget(type);
                }
            }
        }

        private static bool Has(BusinessProduct[] products, string item)
        {
            for (int k = 0; k < products.Length; k++)
            {
                if (products[k] != null && products[k].itemName == item)
                {
                    return true;
                }
            }
            return false;
        }

        // The game keeps a kind of shop's products as a set once asked; it is made again from the list when next asked.
        private static void Forget(BusinessType type)
        {
            FieldInfo f = GameContract.GoodsTypeProducts.Field;
            if (f != null)
            {
                f.SetValue(type, null);
            }
        }

        // Each shelf's list of the goods it can show given the goods of the kinds it has places for: the game then lets it be
        // stocked with them, and offers them in the shelf's own choice of what to stock in a business of the player's.
        private static void Showcase()
        {
            for (int s = 0; s < GoodsCatalogue.Shelves.Length; s++)
            {
                ShelfPlan plan = GoodsCatalogue.Shelves[s];
                Item shelf = ItemsGetter.GetByName(GameItem + plan.Item, true);
                if (shelf == null || ShowcaseWas.ContainsKey(shelf.itemName))
                {
                    continue;
                }
                var names = new List<string>(shelf.itemsThatCanShowcase ?? new string[0]);
                int before = names.Count;
                for (int i = 0; i < GoodsCatalogue.All.Length; i++)
                {
                    if (Made[i] != null && RowOf(plan, GoodsCatalogue.All[i].Kind) != null && !names.Contains(GoodsCatalogue.All[i].Item))
                    {
                        names.Add(GoodsCatalogue.All[i].Item);
                    }
                }
                if (names.Count == before)
                {
                    continue;
                }
                ShowcaseWas[shelf.itemName] = shelf.itemsThatCanShowcase;
                shelf.itemsThatCanShowcase = names.ToArray();
                ShelvesGiven++;
            }
        }

        /// <summary>The row of a shelf's plan that shows goods of a kind, or null.</summary>
        internal static ShelfRow RowOf(ShelfPlan plan, GoodKind kind)
        {
            for (int r = 0; plan != null && r < plan.Rows.Length; r++)
            {
                if (plan.Rows[r].Kind == kind)
                {
                    return plan.Rows[r];
                }
            }
            return null;
        }

        /// <summary>The plan of one of the game's shelves by its item name ("ba:itemname_roundedshelf"), or null for any other item.</summary>
        internal static ShelfPlan PlanOf(string shelfItem)
        {
            if (shelfItem == null || shelfItem.Length <= GameItem.Length || !shelfItem.StartsWith(GameItem, StringComparison.Ordinal))
            {
                return null;
            }
            for (int s = 0; s < GoodsCatalogue.Shelves.Length; s++)
            {
                if (string.CompareOrdinal(shelfItem, GameItem.Length, GoodsCatalogue.Shelves[s].Item, 0, int.MaxValue) == 0)
                {
                    return GoodsCatalogue.Shelves[s];
                }
            }
            return null;
        }

        // The importers' lists: every good an importer that brings the game's good of its kind can bring too.
        private static void Importers()
        {
            List<BuildingRegistration> all = SaveGameManager.Current != null ? SaveGameManager.Current.BuildingRegistrations : null;
            var seen = new HashSet<ImportExportSettings>();
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                Building building = reg != null && reg.businessTypeName == ImportType ? GameRegistrations.BuildingOf(reg) : null;
                if (building == null || !(building.SpecialService != null && building.SpecialService.settings is ImportExportSettings settings)
                    || settings.itemsAvailable == null || !seen.Add(settings))
                {
                    continue;
                }
                List<string> every = EveryImport(settings);
                bool gave = false;
                for (int i = 0; i < GoodsCatalogue.All.Length; i++)
                {
                    GoodDef good = GoodsCatalogue.All[i];
                    bool brings = settings.itemsAvailable.Contains(GoodsCatalogue.DonorOf(good.Kind))
                                  || (good.Kind == GoodKind.Flower && settings.itemsAvailable.Contains(GameItem + "expensiveflower"));
                    if (Made[i] != null && brings)
                    {
                        gave |= Import(settings.itemsAvailable, good.Item);
                        Import(every, good.Item);
                    }
                }
                ImportersGiven += gave ? 1 : 0;
            }
        }

        // An importer's second list is of everything it could ever bring: the game makes it once, from the first, and keeps it for a
        // logistics plan and for a game with every product allowed from every importer. It hands out the list itself.
        private static List<string> EveryImport(ImportExportSettings settings)
        {
            try
            {
                return settings.GetItemsAvailable(SaveGameManager.Current, true) as List<string>;
            }
            catch (Exception)
            {
                return null;   // an importer whose lists are not whole in this build brings what its first list names
            }
        }

        private static bool Import(List<string> list, string item)
        {
            if (list == null || list.Contains(item))
            {
                return false;
            }
            list.Add(item);
            Imported.Add(new KeyValuePair<List<string>, string>(list, item));
            return true;
        }

        // The market's entry of each good, made now where the save has none (a save from before the goods, or one whose kept
        // entries could not be read) or where it lacks a district of this city, by the game's own sum, as the game does at its
        // next midnight: a shop that stocks a good asks for its demand at once. An entry that was there keeps its import price,
        // which the game draws anew only at midnight. A guest of a session has the host's market and makes nothing of its own.
        private static void Entries(GameInstance save)
        {
            List<string> districts = NeighborhoodHelper.Neighborhoods;
            if (save == null || save.productMarketEntries == null || districts == null || GoingPublic.IsGuest)
            {
                return;
            }
            int newest = Newest(save);
            for (int i = 0; i < Made.Length; i++)
            {
                if (Made[i] == null)
                {
                    continue;
                }
                ProductMarketEntry entry = EntryOf(save, Made[i].itemName);
                if (entry != null && Whole(entry, districts))
                {
                    Known(entry, newest, save.Day);
                    continue;
                }
                float index = entry != null ? entry.importPriceIndex : 0f;
                ProductMarketHelper.UpdateMarketDemand(Made[i].itemName, Made[i], save);
                if (entry != null)
                {
                    entry.importPriceIndex = index;
                }
                Known(entry ?? EntryOf(save, Made[i].itemName), newest, save.Day);
                EntriesMade++;
            }
        }

        // A good new to a save, or back in one after days without it, counts as on sale until today (GoodsRules.LastSold): the game makes a hype event for a product
        // that was sold nowhere in a district for three weeks and then is, and would make one for every good in every district in one night. It guards its own older
        // saves the same way (InitLastDaySold).
        private static void Known(ProductMarketEntry entry, int newest, int today)
        {
            for (int v = 0; entry != null && entry.demandValues != null && v < entry.demandValues.Count; v++)
            {
                if (entry.demandValues[v] != null)
                {
                    entry.demandValues[v].lastDaySold = GoodsRules.LastSold(entry.demandValues[v].lastDaySold, newest, today);
                }
            }
        }

        // The last day any of the goods was sold in any district, as the save has it: today while they trade, the day they went while they do not.
        private static int Newest(GameInstance save)
        {
            int newest = 0;
            for (int i = 0; i < Made.Length; i++)
            {
                ProductMarketEntry entry = Made[i] != null ? EntryOf(save, Made[i].itemName) : null;
                for (int v = 0; entry != null && entry.demandValues != null && v < entry.demandValues.Count; v++)
                {
                    newest = entry.demandValues[v] != null ? Math.Max(newest, entry.demandValues[v].lastDaySold) : newest;
                }
            }
            return newest;
        }

        /// <summary>Entries of the market made or filled for the goods at the last city load.</summary>
        public static int EntriesMade { get; private set; }

        private static bool Whole(ProductMarketEntry entry, List<string> districts)
        {
            for (int d = 0; d < districts.Count; d++)
            {
                bool has = false;
                for (int v = 0; entry.demandValues != null && !has && v < entry.demandValues.Count; v++)
                {
                    has = entry.demandValues[v] != null && entry.demandValues[v].neighborhood == districts[d];
                }
                if (!has)
                {
                    return false;
                }
            }
            return true;
        }

        private static ProductMarketEntry EntryOf(GameInstance save, string item)
        {
            for (int e = 0; e < save.productMarketEntries.Count; e++)
            {
                if (save.productMarketEntries[e] != null && save.productMarketEntries[e].itemName == item)
                {
                    return save.productMarketEntries[e];
                }
            }
            return null;
        }

        private static bool HasEntry(GameInstance save, string item)
        {
            return EntryOf(save, item) != null;
        }

        // ---------------------------------------------------------------- the day

        /// <summary>Every good's sales ratio for the day: its own, over the season and the holiday. Returns how many were written.</summary>
        public static int WriteRatios(bool on, int day)
        {
            int year = GameCalendar.DaysPerYear;
            int season = CalendarRules.Season(day, year);
            int doy = CalendarRules.DayOfYear(day, year);
            int n = 0;
            for (int i = 0; i < Made.Length; i++)
            {
                if (Made[i] == null)
                {
                    continue;
                }
                GoodDef good = GoodsCatalogue.All[i];
                Made[i].productSalesRatio = on ? GoodsRules.Ratio(good, season, doy, year) : good.Ratio / 1000f;
                n++;
            }
            return n;
        }

        /// <summary>How the ratio of a good stands today, for the test: the item's now, and its own.</summary>
        public static bool RatioOf(int good, out float now, out float own)
        {
            now = own = 0f;
            if (good < 0 || good >= Made.Length || Made[good] == null)
            {
                return false;
            }
            now = Made[good].productSalesRatio;
            own = GoodsCatalogue.All[good].Ratio / 1000f;
            return true;
        }

        /// <summary>True while the player has a florist or a gift shop of their own: the shops the holidays' flowers are sold in.</summary>
        public static bool PlayerSellsFlowers(GameInstance save)
        {
            List<BuildingRegistration> all = save != null ? save.BuildingRegistrations : null;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (reg != null && (reg.businessTypeName == GoodsCatalogue.Florist || reg.businessTypeName == GoodsCatalogue.GiftShop) && GoingPublic.Mine(reg))
                {
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- undoing

        /// <summary>
        /// Everything a city's trade did put back: the shops' products, the shelves' lists, the importers', the wholesale stores'
        /// and the rivals' ranges. The items, their looks and their pictures stay for the run: a save may hold a good whatever the
        /// option says. A rival that offered a good drops it at the game's own next look at its range (<see cref="ListsEnd"/>).
        /// </summary>
        public static void Withdraw()
        {
            foreach (KeyValuePair<string, BusinessProduct[]> pair in ProductsWas)
            {
                BusinessType type = BusinessTypeHelper.GetData(pair.Key);
                if (type != null)
                {
                    type.businessProducts = pair.Value;
                    Forget(type);
                }
            }
            ProductsWas.Clear();
            foreach (KeyValuePair<string, string[]> pair in ShowcaseWas)
            {
                Item shelf = ItemsGetter.GetByName(pair.Key, true);
                if (shelf != null)
                {
                    shelf.itemsThatCanShowcase = pair.Value;
                }
            }
            ShowcaseWas.Clear();
            for (int i = 0; i < Imported.Count; i++)
            {
                Imported[i].Key.Remove(Imported[i].Value);
            }
            Imported.Clear();
            ListsEnd();
            StandsEnd();
            WriteRatios(false, 1);
            FlowersMainEnd();
            TypesGiven = ShelvesGiven = ImportersGiven = 0;
            EntriesMade = 0;
            Trading = false;
        }

        /// <summary>For the test and the check line: what stands, as one line.</summary>
        public static string Summary()
        {
            return Registered + " of " + GoodsCatalogue.All.Length + " items registered, " + LooksMade + " looks of " + LooksWanted + ", " + PicturesGiven
                   + " pictures, " + TypesGiven + " kinds of shop given the goods, " + ShelvesGiven + " shelves, " + ImportersGiven + " importers, "
                   + WholesalersListed + " wholesale stores, " + RivalsListed + " rival shops, " + StandsHere + " shelves selling them by hand in this room with "
                   + SignsHere + " signs (" + StandRooms + " rooms so far)";
        }
    }
}
