using System;
using System.Collections.Generic;
using BigAmbitions.Items;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods on the shelves the player buys from by hand. The game builds the room of a wholesale store or a rival's shop
    /// from its layout each time the player walks in, and each shelf of it sells one good: a pallet a box of it, a shop's shelf
    /// one piece. A place that lists goods (GoodsGame.Lists) has a spare shelf given to each good it can show, by the rule
    /// (GoodsRules.Stands): a wholesale store one of the two pallets it keeps of most goods, a florist, gift shop, gym or
    /// supermarket one of two shelves of the same good, so nothing the place sold is gone from it. The shelf then sells the good
    /// as the game sells any other: its price, its box or its one piece, the basket and the till are the game's own. Nothing of
    /// it is saved (the room is built anew at the next visit) and nothing runs but once when a room has been built.
    /// </summary>
    public static partial class GoodsGame
    {
        private const int EveryKind = ~0;

        private static readonly List<ItemController> StandShelves = new List<ItemController>(96);
        private static readonly List<string> StandSells = new List<string>(96);
        private static readonly List<int> StandShows = new List<int>(96);
        private static readonly List<GoodDef> StandGoods = new List<GoodDef>(GoodsCatalogue.All.Length);
        private static readonly List<int> StandAt = new List<int>(GoodsCatalogue.All.Length);
        private static readonly List<KeyValuePair<ItemController, string>> StandWas = new List<KeyValuePair<ItemController, string>>(GoodsCatalogue.All.Length);
        private static readonly Comparison<ItemController> ByRecord = (a, b) => string.CompareOrdinal(a.ItemInstance.id, b.ItemInstance.id);

        /// <summary>Shelves that sell goods in the room the player is in, and rooms given such shelves since the city stood, for the test.</summary>
        public static int StandsHere => StandWas.Count;

        public static int StandRooms { get; private set; }

        /// <summary>
        /// The room the player has walked into, once it is built: where the place lists goods, its spare shelves sell them.
        /// Returns how many shelves were given. Safe to call again for the same room: a room that has its goods is left alone.
        /// </summary>
        public static int Stand(BuildingManager manager)
        {
            BuildingRegistration reg = manager != null ? manager.buildingRegistration : null;
            List<ItemController> all = manager != null ? manager.allItemControllers : null;
            if (reg == null || all == null || reg.RentedByPlayer || reg.BuildingCached == null || !ListedGoods.TryGetValue(reg.Address, out int goods) || goods == 0)
            {
                StandWas.Clear();   // another room, or one of the player's own: the last room's shelves went with it
                return 0;
            }
            bool wholesale = reg.businessTypeName == WholesaleType;
            StandShelves.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                ItemController shelf = all[i];
                PlayerItemPurchaserSettings sale = shelf != null ? shelf.playerItemPurchaserSettings : null;
                if (sale == null || !sale.enabled || string.IsNullOrEmpty(sale.itemName) || shelf.ItemInstance == null || shelf.ItemInstance.id == null)
                {
                    continue;
                }
                if (GoodsCatalogue.Is(sale.itemName))
                {
                    StandShelves.Clear();
                    return 0;   // this room has its goods already
                }
                if (wholesale ? sale.isQuantityItem : Kinds(PlanOf(shelf.itemName)) != 0)
                {
                    StandShelves.Add(shelf);
                }
            }
            StandWas.Clear();
            StandShelves.Sort(ByRecord);   // the layout's own ids: the same order on every machine, whatever order the room was built in
            StandSells.Clear();
            StandShows.Clear();
            for (int i = 0; i < StandShelves.Count; i++)
            {
                StandSells.Add(StandShelves[i].playerItemPurchaserSettings.itemName);
                StandShows.Add(wholesale ? EveryKind : Kinds(PlanOf(StandShelves[i].itemName)));
            }
            StandGoods.Clear();
            for (int i = 0; i < GoodsCatalogue.All.Length; i++)
            {
                if ((goods & (1 << i)) != 0 && Made[i] != null)
                {
                    StandGoods.Add(GoodsCatalogue.All[i]);
                }
            }
            GoodsRules.Stands(StandSells, StandShows, StandGoods, StandAt);
            for (int g = 0; g < StandGoods.Count; g++)
            {
                if (StandAt[g] < 0)
                {
                    continue;
                }
                ItemController shelf = StandShelves[StandAt[g]];
                GoodDef good = StandGoods[g];
                if (!wholesale)
                {
                    // A shop's shelf shows what it sells; one that cannot show the good (a build of the game whose shelf the
                    // goods' copy could not be made from) keeps the game's own good.
                    GoodsShelf look = shelf.GetComponent<GoodsShelf>();
                    if (look == null || !look.Offer(good))
                    {
                        continue;
                    }
                }
                StandWas.Add(new KeyValuePair<ItemController, string>(shelf, shelf.playerItemPurchaserSettings.itemName));
                shelf.playerItemPurchaserSettings.itemName = good.Item;
                shelf.PlayerItemPurchaser?.UpdatePriceInfo();   // its price, and the shelf shows it; a shelf that has not woken yet reads the good when it does
            }
            StandShelves.Clear();
            StandRooms += StandWas.Count > 0 ? 1 : 0;
            return StandWas.Count;
        }

        /// <summary>The room the player is in, if any: its shelves given their goods. For a place whose list was made after the player walked in.</summary>
        public static int StandHere()
        {
            BuildingManager manager = InstanceBehavior<BuildingManager>.Instance;
            return manager != null && manager.buildingRegistration != null ? Stand(manager) : 0;
        }

        // The goods no longer trade: the shelves of the room the player is in sell the game's goods again.
        private static void StandsEnd()
        {
            for (int i = 0; i < StandWas.Count; i++)
            {
                ItemController shelf = StandWas[i].Key;
                if (shelf == null || shelf.playerItemPurchaserSettings == null)
                {
                    continue;   // the room is gone, and its shelves with it
                }
                try
                {
                    shelf.playerItemPurchaserSettings.itemName = StandWas[i].Value;
                    shelf.PlayerItemPurchaser?.UpdatePriceInfo();
                }
                catch (Exception)
                {
                    // a shelf half gone with its room: the next room is built from the layout anyway
                }
            }
            StandWas.Clear();
            StandRooms = 0;
        }

        // The kinds of good a shelf of this plan can show, a bit for each.
        private static int Kinds(ShelfPlan plan)
        {
            int kinds = 0;
            for (int r = 0; plan != null && r < plan.Rows.Length; r++)
            {
                kinds |= 1 << (int)plan.Rows[r].Kind;
            }
            return kinds;
        }
    }
}
