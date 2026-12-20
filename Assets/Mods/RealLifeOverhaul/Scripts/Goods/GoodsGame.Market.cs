using System.Collections.Generic;
using Entities;
using UI;
using UI.InteriorDesigner;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods on the two lists the game makes by itself from what an item says of itself. The market keeps an entry with a
    /// demand in each district for every item that is demanded, made again at midnight, and Market Insider shows them all; the
    /// interior designer offers every item that can be carried and has one of its tags. With the goods off they say neither, so
    /// nobody is shown a product in high demand that no wholesaler sells. What is left of them goes on as it was: a customer
    /// buys an item that is not demanded as at a demand of 100, and a flower that stands in a room still has the tag that makes
    /// it decoration.
    /// </summary>
    public static partial class GoodsGame
    {
        private static bool _listed = true;   // as the items are made

        // What the goods say of themselves. The tags are read again first, since the game tells a tag from a list of its own (HasTag) and the designer from this one.
        private static void Listed(bool on)
        {
            for (int i = 0; i < Made.Length; i++)
            {
                if (Made[i] == null)
                {
                    continue;
                }
                Made[i].isADemandedProduct = on;
                Made[i].BuildTagCache();
                if (!on)
                {
                    Made[i].tagIndexes.Clear();
                }
            }
            _listed = on;
        }

        // The goods leave the market with their entries and the events about them; they come back new (Entries). A guest of a session has the host's market.
        private static void LeaveMarket(GameInstance save)
        {
            if (save == null || GoingPublic.IsGuest)
            {
                return;
            }
            for (int e = save.productMarketEntries != null ? save.productMarketEntries.Count - 1 : -1; e >= 0; e--)
            {
                if (save.productMarketEntries[e] != null && GoodsCatalogue.Is(save.productMarketEntries[e].itemName))
                {
                    save.productMarketEntries.RemoveAt(e);
                }
            }
            for (int e = save.marketEvents != null ? save.marketEvents.Count - 1 : -1; e >= 0; e--)
            {
                if (save.marketEvents[e] != null && GoodsCatalogue.Is(save.marketEvents[e].itemName))
                {
                    save.marketEvents.RemoveAt(e);
                }
            }
        }

        // The designer makes its list of furniture once in a city, when it first opens, so a switch after that is written into the list, and the panel lays it out again at
        // the next opening. The goods have the tag of the game's flowers: they are shown where those are.
        private static void DesignerList(bool on)
        {
            FurnitureActionPanelUi panel = FurniturePanel();
            var names = panel != null && GameContract.DesignerAvailable.Field != null ? GameContract.DesignerAvailable.Field.GetValue(panel) as List<string> : null;
            if (names == null || names.Count == 0)
            {
                return;   // not opened in this city: it asks the goods themselves when it is
            }
            bool shows = names.Contains(GameItem + "cheapflower");
            names.RemoveAll(IsGood);
            for (int i = 0; on && shows && i < Made.Length; i++)
            {
                if (Made[i] != null && GoodsCatalogue.Stands(GoodsCatalogue.All[i]))
                {
                    names.Add(Made[i].itemName);
                }
            }
            if (GameContract.DesignerFirstOpen.Field != null)
            {
                GameContract.DesignerFirstOpen.Field.SetValue(panel, true);
            }
        }

        // The designer's panel of furniture, from the list the game keeps of its panels, never searched for in the scene; null where this build has none.
        private static FurnitureActionPanelUi FurniturePanel()
        {
            UIs uis = InstanceBehavior<UIs>.IsInitialized ? InstanceBehavior<UIs>.Instance : null;
            InteriorDesignerUI designer = uis != null ? uis.interiorDesignerUI : null;
            object root = designer != null && GameContract.DesignerActionPanels.Field != null ? GameContract.DesignerActionPanels.Field.GetValue(designer) : null;
            var panels = root != null && GameContract.DesignerPanelList.Field != null ? GameContract.DesignerPanelList.Field.GetValue(root) as List<ActionPanelUI> : null;
            for (int p = 0; panels != null && p < panels.Count; p++)
            {
                if (panels[p] is FurnitureActionPanelUi furniture)
                {
                    return furniture;
                }
            }
            return null;
        }
    }
}
