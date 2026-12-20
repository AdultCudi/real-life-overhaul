using System;
using System.Collections.Generic;
using BusinessLayoutSets;
using Entities;
using Helpers;
using UI.Tasks;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The flowers as main goods of the florist. The game sends a shop customers only while it has one of its kind's main goods
    /// to sell (BusinessHelper.IsThereAtLeastOnePrimaryProduct), so a florist with the mod's flowers alone stood empty. A kind's
    /// main goods are a set the game makes once, from its products of impact 1, and reads from then on: while the goods trade,
    /// the flowers are in the florist's. Their impact, and with it what they sell, stays what it was, and no save holds any of
    /// it. The set also tells the game what a shop's layout sells, and so which shop a rival opens where a good is in demand
    /// (CompetitionHelper.GetItemNamesByLayoutSet, which keeps its answer for each layout). No layout of the game's has a new
    /// flower on its shelves, so the florists' layouts are asked for while the set is still the game's own.
    /// </summary>
    public static partial class GoodsGame
    {
        private static readonly Predicate<string> IsGood = GoodsCatalogue.Is;
        private static HashSet<string> _mainGoods;   // the florist's set of main goods while the flowers are in it, null while they are in none

        /// <summary>
        /// The flowers put among the florist's main goods, once a city: when the goods come to it, or at the next day's step if its
        /// layouts were still being read. The player's florists that have the flowers alone to sell get the customers still to come
        /// today, whom the game did not send them, and lose the task that asked for goods.
        /// </summary>
        public static void FlowersMain(GameInstance save)
        {
            BusinessType florist = BusinessTypeHelper.GetData(GoodsCatalogue.Florist);
            if (_mainGoods != null || florist == null || BusinessLayoutSetHelper.loadingLayouts)
            {
                return;
            }
            foreach (KeyValuePair<string, BusinessLayoutSet> layout in BusinessLayoutSetHelper.GetAllBusinessLayoutSets())
            {
                if (layout.Value != null && layout.Value.BusinessType == GoodsCatalogue.Florist)
                {
                    CompetitionHelper.GetItemNamesByLayoutSet(layout.Value);
                }
            }
            _mainGoods = florist.GetPrimaryProducts();
            for (int i = 0; i < Made.Length; i++)
            {
                if (Made[i] != null && GoodsCatalogue.MainIn(GoodsCatalogue.All[i], GoodsCatalogue.Florist))
                {
                    _mainGoods.Add(Made[i].itemName);
                }
            }
            for (int r = 0; save != null && save.BuildingRegistrations != null && r < save.BuildingRegistrations.Count; r++)
            {
                BuildingRegistration reg = save.BuildingRegistrations[r];
                if (reg != null && reg.businessTypeName == GoodsCatalogue.Florist && GoingPublic.Mine(reg) && GameRegistrations.Found(reg)
                    && GoodsRules.ByGoodsAlone(reg.cachedAvailableProducts, _mainGoods))
                {
                    TasksUI.UpdateTasksFromBusiness(reg);
                    CustomerDraw.Redraw(reg);
                }
            }
        }

        // The florist's main goods are the game's own again.
        private static void FlowersMainEnd()
        {
            if (_mainGoods != null)
            {
                _mainGoods.RemoveWhere(IsGood);
                _mainGoods = null;
            }
        }
    }
}
