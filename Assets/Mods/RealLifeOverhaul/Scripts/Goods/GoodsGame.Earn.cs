using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using BigAmbitions.Tags;
using Buildings;
using Entities;
using Helpers;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// What the rivals' shops earn with the goods. The game values each shop of a rival's once a day from its prices and from
    /// what stands on the shelves of its layout, and adds the day to the shop's books. Its layouts are older than the goods, so
    /// a shop that offers them (GoodsGame.Lists) has a price for each and earned nothing with any. The goods' part is the game's
    /// own sum (GetEstimatedWeeklyIncome: price less wholesale price, the impact, the sales ratio, the district's demand, its
    /// shortages, the shop's customers) asked twice for the same shop, once over shelves that hold the goods alone and once over
    /// none: rent, wages and services are in both and fall out. It goes on the day the game has just written, by the director's
    /// hand, a shop a step behind the turn of the day.
    /// </summary>
    public static partial class GoodsGame
    {
        private static readonly List<BuildingRegistration> EarnShops = new List<BuildingRegistration>(128);
        private static readonly BusinessLayoutSet NoShelves = new BusinessLayoutSet();
        private static BusinessLayoutSet _goodsShelves;
        private static int _earnAt;
        private static bool _earnTold;

        /// <summary>The rivals' shops that were given the goods' part of their last day, and how much money it was, for the check line.</summary>
        public static int EarnedShops { get; private set; }

        public static float EarnedMoney { get; private set; }

        /// <summary>The day's pass is planned: every shop of a rival's that has a price for a good and that the game values each day. One walk over the city's places.</summary>
        public static void EarnPlan(GameInstance save)
        {
            EarnShops.Clear();
            _earnAt = 0;
            EarnedShops = 0;
            EarnedMoney = 0f;
            for (int r = 0; save.BuildingRegistrations != null && r < save.BuildingRegistrations.Count; r++)
            {
                BuildingRegistration reg = save.BuildingRegistrations[r];
                if (reg != null && Valued(reg) && PricesGoods(reg) && GameRegistrations.Found(reg) && !BuildingTypeHelper.GetData(reg).HasTag(TagRef.Buildingtypetag.skipdailyvaluation))
                {
                    EarnShops.Add(reg);
                }
            }
        }

        /// <summary>One shop of the plan a call. True when all of them are done.</summary>
        public static bool EarnStep(int day)
        {
            if (_earnAt < EarnShops.Count)
            {
                BuildingRegistration reg = EarnShops[_earnAt++];
                try
                {
                    Earn(reg, day);
                }
                catch (Exception e)
                {
                    if (!_earnTold)
                    {
                        _earnTold = true;   // a shop the game's sum cannot be made for keeps the day the game gave it; said once a run
                        Logger?.Warn("Goods: what a rival's shop earned with the goods could not be worked out (" + e.GetType().Name + "); its day stays as the game valued it.");
                    }
                }
            }
            if (_earnAt < EarnShops.Count)
            {
                return false;
            }
            EarnShops.Clear();
            return true;
        }

        private static void Earn(BuildingRegistration reg, int day)
        {
            if (!Valued(reg))
            {
                return;   // the player's since the plan
            }
            float a = (reg.GetEstimatedWeeklyIncome(GoodsShelves(), day) - reg.GetEstimatedWeeklyIncome(NoShelves, day)) / 7f;
            if (a == 0f || float.IsNaN(a) || float.IsInfinity(a))
            {
                return;
            }
            reg.dailyIncomes[reg.dailyIncomes.Count - 1] += a;
            EarnedShops++;
            EarnedMoney += a;
        }

        private static bool Valued(BuildingRegistration reg)
        {
            return !reg.RentedByPlayer && !string.IsNullOrEmpty(reg.businessOwnerRivalId) && GoodsCatalogue.Sells(reg.businessTypeName) && reg.dailyIncomes != null && reg.dailyIncomes.Count > 0;
        }

        private static bool PricesGoods(BuildingRegistration reg)
        {
            for (int p = 0; reg.retailPrices != null && p < reg.retailPrices.Count; p++)
            {
                if (reg.retailPrices[p] != null && GoodsCatalogue.Is(reg.retailPrices[p].itemName))
                {
                    return true;
                }
            }
            return false;
        }

        // A layout with a piece for each good and nothing else: what the game's sum asks of a layout is the name each piece sells, and what the piece is for its wages.
        private static BusinessLayoutSet GoodsShelves()
        {
            if (_goodsShelves == null)
            {
                var shelves = new BusinessLayoutSet();
                for (int i = 0; i < Made.Length; i++)
                {
                    if (Made[i] != null)
                    {
                        string good = Made[i].itemName;
                        shelves.Items.Add(new BusinessLayoutSets.Item { itemName = good, playerItemPurchaserSettings = new PlayerItemPurchaserSettings { itemName = good } });
                    }
                }
                _goodsShelves = shelves;
            }
            return _goodsShelves;
        }
    }
}
