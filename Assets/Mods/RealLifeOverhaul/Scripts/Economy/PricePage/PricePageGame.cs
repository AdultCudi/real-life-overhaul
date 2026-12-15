using System;
using BigAmbitions.Tags;
using UI;
using UI.Smartphone.Apps.BizMan;
using UnityEngine;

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
        /// <summary>The business BizMan shows, when it is open on its Pricing tab; else null.</summary>
        internal static BizManBusiness Open()
        {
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

        /// <summary>
        /// The test: a row on view has its price put one step under the lowest for a moment, the way an edit does (the game counts the lowest
        /// again), one look is made, and the figure on the row's model is put against the game's. The price is put back, counted again and
        /// looked at again, so nothing is left changed. False with no row on view to try (then <paramref name="why"/> says so).
        /// </summary>
        internal static bool Trial(BizManBusiness business, out float held, out float shown, out string why)
        {
            held = shown = -1f;
            why = null;
            string district = District(business);
            BizManInventoryPricing page = business != null ? business.bizManInventoryPricing : null;
            InventoryProductsScrollerController table = page != null ? page.inventoryProductsScrollerController : null;
            if (district == null || table == null || table.scroller == null || table.data == null || table.scroller.NumberOfCells <= 0)
            {
                why = "the page has no rows";
                return false;
            }
            int first = Math.Max(0, table.scroller.StartDataIndex), last = Math.Min(table.data.Count - 1, table.scroller.EndDataIndex);
            for (int i = first; i <= last; i++)
            {
                InventoryProductCellView.InventoryProductModel g = table.data[i];
                if (g == null || g.Item == null || g.RetailPriceReference == null || g.Item.HasTag(TagRef.Itemtag.isbag)
                    || g.Item.HasTag(TagRef.Itemtag.isshoppingcontainer) || !(table.scroller.GetCellViewAtDataIndex(i) is InventoryProductCellView cell) || Typing(cell))
                {
                    continue;
                }
                float before = g.RetailPriceReference.price;
                try
                {
                    float lowest = ItemHelper.GetLowestMarketPrice(g.Item.itemName, district);
                    g.RetailPriceReference.price = Math.Max(0.01f, (float)Math.Round(lowest - 0.01f, 2));
                    ItemHelper.GetLowestMarketPrice(g.Item.itemName, district, forceUpdate: true);   // what the game's own edit does
                    g.MarketPrice = lowest;   // the figure the row carried before the edit
                    Look(business, PricePageRules.MaxPerLook, out _);
                    held = ItemHelper.GetLowestMarketPrice(g.Item.itemName, district);
                    shown = g.MarketPrice;
                }
                finally
                {
                    g.RetailPriceReference.price = before;
                    ItemHelper.GetLowestMarketPrice(g.Item.itemName, district, forceUpdate: true);
                    Look(business, PricePageRules.MaxPerLook, out _);
                }
                return true;
            }
            why = "no good with a price is on view";
            return false;
        }
    }
}
