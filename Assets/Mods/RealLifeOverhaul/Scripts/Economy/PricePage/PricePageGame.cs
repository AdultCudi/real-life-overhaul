using System;
using System.Collections.Generic;
using BigAmbitions.Tags;
using Extensions;
using UI;
using UI.Smartphone.Apps.BizMan;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy.PricePage
{
    /// <summary>
    /// The one place the lowest-price watch touches the game: BizMan's Pricing tab on the game's own interface. It reads the game's cache of
    /// lowest market prices (ItemHelper.LmpDictionary) for the rows on view, and where a row shows another figure than the game holds it
    /// puts the figure in the row's model and has the game's own cell write itself again (InventoryProductCellView.SetData), which also
    /// judges the price against the new lowest for the yellow and red marks. It never forces the game's recount, never writes a price or a
    /// registration, and never touches the row being typed in. NPC side: none; the figure is the game's, counted from the rivals' and
    /// the city's own shop prices, and the mod changes none of them. COST: nothing per frame (the watch looks twice a second); a look
    /// reads about ten cache entries, counts at most <see cref="PricePageRules.MaxPerLook"/> missing ones (the game's own scan of the
    /// registrations, which it does for the same figures on opening the page) and writes only a row whose figure changed.
    /// </summary>
    internal static class PricePageGame
    {
        /// <summary>
        /// The business BizMan shows, when it is open on its Pricing tab; else null. Also null with the option off, on the RLO interface
        /// (its own page reads the game's figure) and when the game build lacks a member the watch needs (the contract part is off):
        /// the watch and the test both start here, so none of them touches the game's page then.
        /// </summary>
        internal static BizManBusiness Open()
        {
            if (!Settings.PricePageLive || Ui.UiDirector.On || GameContract.PricePagePart.Off)
            {
                return null;
            }
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManBusiness business = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.business : null;
            BizManInventoryPricing page = business != null ? business.bizManInventoryPricing : null;
            return page != null && page.gameObject.activeInHierarchy ? business : null;
        }

        // The district of the business's building: the one its rows' goods are priced in (as Ui/BizMan/BizManScreen.Page.cs reads it).
        private static string District(BizManBusiness business) =>
            business != null && business.building != null && !string.IsNullOrEmpty(business.building.Neighbourhood) ? business.building.Neighbourhood : null;

        /// <summary>One look at the rows on view; returns the rows written again. <paramref name="counted"/> is the figures counted again.</summary>
        internal static int Look(BizManBusiness business, int maxCounts, out int counted)
        {
            counted = 0;
            string district = District(business);
            BizManInventoryPricing page = business != null ? business.bizManInventoryPricing : null;
            InventoryProductsScrollerController table = page != null ? page.inventoryProductsScrollerController : null;
            if (district == null || table == null || table.scroller == null || table.data == null || table.data.Count == 0 || table.scroller.NumberOfCells <= 0)
            {
                return 0;
            }
            int first = Math.Max(0, table.scroller.StartDataIndex), last = Math.Min(table.data.Count - 1, table.scroller.EndDataIndex), written = 0;
            for (int i = first; i <= last; i++)
            {
                if (Row(table, i, district, maxCounts, ref counted))
                {
                    written++;
                }
            }
            return written;
        }

        private static bool Row(InventoryProductsScrollerController table, int index, string district, int maxCounts, ref int counted)
        {
            InventoryProductCellView.InventoryProductModel g = table.data[index];
            if (g == null || g.Item == null || g.Item.HasTag(TagRef.Itemtag.isbag) || g.Item.HasTag(TagRef.Itemtag.isshoppingcontainer))
            {
                return false;
            }
            var cell = table.scroller.GetCellViewAtDataIndex(index) as InventoryProductCellView;
            if (cell == null || Typing(cell))
            {
                return false;
            }
            float now;
            if (!ItemHelper.LmpDictionary.TryGetValue((g.Item.itemName, district), out now))
            {
                if (counted >= maxCounts)
                {
                    return false;   // the next look counts it
                }
                counted++;
                now = ItemHelper.GetLowestMarketPrice(g.Item.itemName, district);   // fills the cache as the game's next read would; never forced
            }
            if (!PricePageRules.Differs(g.MarketPrice, now))
            {
                return false;
            }
            g.MarketPrice = now;
            cell.SetData(g);
            return true;
        }

        // A row whose price is being typed is left alone: writing it again would put back what the field showed before the key.
        private static bool Typing(InventoryProductCellView cell) =>
            cell.retailPrice != null && cell.retailPrice.tmpInputField != null && cell.retailPrice.tmpInputField.isFocused;

        /// <summary>What one try of the test found.</summary>
        internal sealed class TrialResult
        {
            internal float Before;         // the game's lowest before the price was put under it
            internal float Held;           // the game's lowest after the price was put under it
            internal float Shown;          // the figure the row's model carried after the look
            internal string Text;          // the figure the row's cell showed after the look
            internal string Wanted;        // the figure the game would write there
            internal bool MarkJudged;      // the yellow and red marks could be judged on this good (its price is not above its usual one)
            internal bool MarkClear;       // the row showed neither mark while priced under the lowest, as the game's own page would
            internal bool Moved => PricePageRules.Differs(Before, Held);   // the business took part: the game's lowest came down to its price
            internal bool Right => Moved && !PricePageRules.Differs(Shown, Held) && Text == Wanted && (!MarkJudged || MarkClear);
        }

        /// <summary>
        /// The player's own businesses with goods on their shelves, in BizMan's order, at most <paramref name="most"/>: the ones the test may open. One closed for the day, or without a name,
        /// is left out: the game's lowest price does not count it, so a price put under it would move nothing.
        /// </summary>
        internal static void Businesses(List<Address> into, int most)
        {
            into.Clear();
            List<BuildingRegistration> all = SaveGameManager.Current != null ? SaveGameManager.Current.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count && into.Count < most; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg != null && reg.RentedByPlayer && reg.HasEstablishedBusiness && reg.HasValidAddress && GoingPublic.Mine(reg) && GameRegistrations.Found(reg)
                    && !reg.temporarilyClosed && !string.IsNullOrEmpty(reg.BusinessName)
                    && reg.cachedAvailableProducts != null && reg.cachedAvailableProducts.Count > 0)
                {
                    into.Add(reg.Address);
                }
            }
        }

        /// <summary>True when the menu is open and BizMan's business view holds changes to its settings the player has not saved.</summary>
        internal static bool Unsaved()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManBusiness business = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.business : null;
            return business != null && business.isActiveAndEnabled && business.bizManSettings != null && business.bizManSettings.HasUnsavedChanges;
        }

        /// <summary>True while the game's full menu (the phone's apps) is open.</summary>
        internal static bool MenuOpen => global::UI.Smartphone.FullMenu.IsOpen;

        /// <summary>The game's own BizMan opened on a business at its Pricing tab, as a click on the business in the list does.</summary>
        internal static void OpenPricing(Address address)
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            global::UI.Smartphone.Apps.BizMan.BizMan app = uis != null && uis.fullMenu != null ? uis.fullMenu.bizMan : null;
            if (app != null && address != null)
            {
                app.Open(address, global::UI.Smartphone.Apps.BizMan.BizMan.InventoryPricingTab);
            }
        }

        /// <summary>True when the Pricing tab is open on this business with its rows built (the game builds them a frame after the tab opens).</summary>
        internal static bool Built(Address address)
        {
            BizManBusiness business = Open();
            InventoryProductsScrollerController table = business != null && business.bizManInventoryPricing != null
                ? business.bizManInventoryPricing.inventoryProductsScrollerController : null;
            return business != null && business.address == address && table != null && table.scroller != null && table.data != null && table.data.Count > 0
                   && table.scroller.NumberOfCells > 0 && table.scroller.GetCellViewAtDataIndex(Math.Max(0, table.scroller.StartDataIndex)) != null;
        }

        /// <summary>The menu closed, as the player would close it.</summary>
        internal static void CloseMenu()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            if (uis != null && uis.fullMenu != null && global::UI.Smartphone.FullMenu.IsOpen)
            {
                uis.fullMenu.Toggle(false);
            }
        }

        /// <summary>
        /// The test: a row on view has its price put one step under the lowest for a moment, the way an edit does (the game counts the lowest
        /// again), one look is made, and what the row then carries is put against the game's: the figure on its model, the figure its cell
        /// shows and, where the good's usual price lets the marks be judged, that the row is not marked yellow or red. A good whose price
        /// may be judged is taken before one whose may not. The price is put back, counted again and looked at again, so nothing is left
        /// changed. Null with no row on view to try (then <paramref name="why"/> says so).
        /// </summary>
        internal static TrialResult Trial(BizManBusiness business, out string why)
        {
            why = null;
            string district = District(business);
            BizManInventoryPricing page = business != null ? business.bizManInventoryPricing : null;
            InventoryProductsScrollerController table = page != null ? page.inventoryProductsScrollerController : null;
            if (district == null || table == null || table.scroller == null || table.data == null || table.scroller.NumberOfCells <= 0)
            {
                why = "the page has no rows";
                return null;
            }
            int first = Math.Max(0, table.scroller.StartDataIndex), last = Math.Min(table.data.Count - 1, table.scroller.EndDataIndex), pick = -1;
            for (int i = first; i <= last; i++)
            {
                InventoryProductCellView.InventoryProductModel g = table.data[i];
                if (g == null || g.Item == null || g.RetailPriceReference == null || g.Item.HasTag(TagRef.Itemtag.isbag)
                    || g.Item.HasTag(TagRef.Itemtag.isshoppingcontainer) || !(table.scroller.GetCellViewAtDataIndex(i) is InventoryProductCellView cell) || Typing(cell))
                {
                    continue;
                }
                float under = PricePageRules.TrialPrice(ItemHelper.GetLowestMarketPrice(g.Item.itemName, district));
                if (under < 0f)
                {
                    continue;
                }
                if (pick < 0)
                {
                    pick = i;
                }
                if (PricePageRules.MarkCanBeJudged(under, g.Item.DefaultMarketPrice))
                {
                    pick = i;
                    break;
                }
            }
            if (pick < 0)
            {
                why = "no good with a lowest price is on view";
                return null;
            }
            return Try(business, table, pick, district);
        }

        private static TrialResult Try(BizManBusiness business, InventoryProductsScrollerController table, int index, string district)
        {
            InventoryProductCellView.InventoryProductModel g = table.data[index];
            var cell = (InventoryProductCellView)table.scroller.GetCellViewAtDataIndex(index);
            var result = new TrialResult();
            float before = g.RetailPriceReference.price;
            try
            {
                float lowest = ItemHelper.GetLowestMarketPrice(g.Item.itemName, district);
                float under = PricePageRules.TrialPrice(lowest);
                g.RetailPriceReference.price = under;
                ItemHelper.GetLowestMarketPrice(g.Item.itemName, district, forceUpdate: true);   // what the game's own edit does
                g.MarketPrice = lowest;   // the figure the row carried before the edit
                Look(business, PricePageRules.MaxPerLook, out _);
                result.Before = lowest;
                result.Held = ItemHelper.GetLowestMarketPrice(g.Item.itemName, district);
                result.Shown = g.MarketPrice;
                result.Text = cell.marketPrice != null ? cell.marketPrice.text : null;
                result.Wanted = result.Held.ToCurrencyFormat();
                result.MarkJudged = PricePageRules.MarkCanBeJudged(under, g.Item.DefaultMarketPrice) && cell.retailPrice != null;
                if (result.MarkJudged)
                {
                    Image field = cell.retailPrice.GetComponent<Image>();
                    Color32 shown = field != null ? (Color32)field.color : default;
                    Color32 yellow = Colors.Yellow, red = Colors.Red;
                    result.MarkJudged = field != null;
                    result.MarkClear = field != null && !Same(shown, yellow) && !Same(shown, red);
                }
            }
            finally
            {
                g.RetailPriceReference.price = before;
                ItemHelper.GetLowestMarketPrice(g.Item.itemName, district, forceUpdate: true);
                Look(business, PricePageRules.MaxPerLook, out _);
            }
            return result;
        }

        private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;
    }
}
