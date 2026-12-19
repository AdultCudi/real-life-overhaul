using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using Controllers;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods on the shelves the player buys from by hand. The game builds the room of a wholesale store or a rival's shop
    /// from its layout each time the player walks in, and each shelf of it sells one good: a pallet a box of it, a shop's shelf
    /// one piece. A place that lists goods (GoodsGame.Lists) has a spare shelf given to each good it can show, by the rule
    /// (GoodsRules.Stands): a wholesale store one of the two pallets it keeps of most goods, a florist, gift shop, gym or
    /// supermarket one of two shelves of the same good, so nothing the place sold is gone from it. The shelf then sells the good
    /// as the game sells any other: its price, its box or its one piece, the basket and the till are the game's own. A wholesale
    /// store names its goods on signs over the aisles, so a pallet given a good has a sign of its own (<see cref="NameOver"/>).
    /// Nothing of it is saved (the room is built anew at the next visit) and nothing runs but once when a room has been built.
    /// </summary>
    public static partial class GoodsGame
    {
        private const int EveryKind = ~0;
        private const float SignReach = 5f;   // metres: a sign of the hall's hangs this near the pallets it names, over the middle of two or three
        private const float SignWide = 2.9f;  // metres: two signs hung nearer than this side by side would stand in each other

        // A shelf that was given a good, and what it sold before.
        private struct StandShelf
        {
            public ItemController Shelf;
            public PlayerItemPurchaserSettings Was;
        }

        // A sign of the hall's that was moved or renamed, as the game had it, or one the mod hung (Was is null).
        private struct StandSign
        {
            public SignController Sign;
            public Vector3 At;
            public string Was;
        }

        private static readonly List<ItemController> StandShelves = new List<ItemController>(96);
        private static readonly List<string> StandSells = new List<string>(96);
        private static readonly List<int> StandShows = new List<int>(96);
        private static readonly List<GoodDef> StandGoods = new List<GoodDef>(GoodsCatalogue.All.Length);
        private static readonly List<int> StandAt = new List<int>(GoodsCatalogue.All.Length);
        private static readonly List<StandShelf> StandWas = new List<StandShelf>(GoodsCatalogue.All.Length);
        private static readonly List<StandSign> StandSigns = new List<StandSign>(GoodsCatalogue.All.Length * 2);
        private static readonly Comparison<ItemController> ByPlaceInRoom = InRoom;

        /// <summary>Shelves that sell goods in the room the player is in, the signs hung over them, and rooms given such shelves since the city stood, for the test.</summary>
        public static int StandsHere => StandWas.Count;

        public static int SignsHere { get; private set; }

        public static int StandRooms { get; private set; }

        /// <summary>
        /// The room the player has walked into, once it is built: where the place lists goods, its spare shelves sell them.
        /// Returns how many shelves were given. Safe to call again for the same room: a room that has its goods is left alone.
        /// </summary>
        public static int Stand(BuildingManager manager)
        {
            BuildingRegistration reg = manager != null ? manager.buildingRegistration : null;
            List<ItemController> all = manager != null ? manager.allItemControllers : null;
            if (reg == null || all == null || reg.RentedByPlayer || !GameRegistrations.Found(reg) || !ListedGoods.TryGetValue(reg.Address, out int goods) || goods == 0)
            {
                StandsForget();   // another room, or one of the player's own: the last room's shelves went with it
                return 0;
            }
            bool wholesale = reg.businessTypeName == WholesaleType;
            StandShelves.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                ItemController shelf = all[i];
                PlayerItemPurchaserSettings sale = shelf != null ? shelf.playerItemPurchaserSettings : null;
                if (sale == null || !sale.enabled || string.IsNullOrEmpty(sale.itemName))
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
            StandsForget();
            StandShelves.Sort(ByPlaceInRoom);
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
                PlayerItemPurchaserSettings was = shelf.playerItemPurchaserSettings;
                StandWas.Add(new StandShelf { Shelf = shelf, Was = was });
                // Settings of its own: what it had may be a record of the place's, which a save would write.
                shelf.playerItemPurchaserSettings = new PlayerItemPurchaserSettings { name = was.name, enabled = true, itemName = good.Item, itemQuantity = was.itemQuantity };
                shelf.PlayerItemPurchaser?.UpdatePriceInfo();   // its price, and the shelf shows it; a shelf that has not woken yet reads the good when it does
                if (wholesale)
                {
                    NameOver(all, shelf, was.itemName, good);
                }
            }
            StandShelves.Clear();
            StandRooms += StandWas.Count > 0 ? 1 : 0;
            return StandWas.Count;
        }

        // Aisle by aisle (a metre of the room's width at a time) and along each: where the layout stands a shelf is the same on every
        // machine, whatever order the room was built in, and the goods come to stand in neighbouring aisles instead of all over a hall.
        private static int InRoom(ItemController a, ItemController b)
        {
            Vector3 p = a.transform.position, q = b.transform.position;
            int by = Mathf.RoundToInt(p.x).CompareTo(Mathf.RoundToInt(q.x));
            by = by != 0 ? by : p.z.CompareTo(q.z);
            by = by != 0 ? by : p.x.CompareTo(q.x);
            by = by != 0 ? by : p.y.CompareTo(q.y);
            return by != 0 ? by : string.CompareOrdinal(a.ItemInstance?.id, b.ItemInstance?.id);
        }

        // A wholesale store hangs a sign with the name and price of a good over the middle of that good's two or three pallets. One
        // of them sells something else now: a sign of the same kind is hung over it, and the hall's own moves over the pallets that
        // still sell what it names. A pallet that was alone under its sign takes the sign. A hall without signs stays so.
        private static void NameOver(List<ItemController> all, ItemController shelf, string was, GoodDef good)
        {
            Vector3 at = shelf.transform.position;
            SignController sign = null;
            float near = SignReach * SignReach;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] is SignController hung && hung != null && hung.ItemInstance != null && hung.ItemInstance.linkedItemName == was)
                {
                    float far = Flat(hung.transform.position, at);
                    if (far < near)
                    {
                        near = far;
                        sign = hung;
                    }
                }
            }
            if (sign == null)
            {
                return;
            }
            Vector3 from = sign.transform.position, rest = Vector3.zero, next = Vector3.zero;
            float nextTo = float.MaxValue;
            int others = 0;
            for (int i = 0; i < StandShelves.Count; i++)
            {
                ItemController other = StandShelves[i];
                Vector3 place = other.transform.position;
                if (other == shelf || other.playerItemPurchaserSettings.itemName != was || Flat(place, from) >= SignReach * SignReach)
                {
                    continue;
                }
                others++;
                rest += place;
                if (Flat(place, at) < nextTo)
                {
                    nextTo = Flat(place, at);
                    next = place;
                }
            }
            Remember(sign, was);
            if (others == 0)
            {
                sign.playerItemPurchaserSettings = SignSale(sign, good.Item);
                Write(sign, sign.ItemInstance, good.Item);
                SignsHere++;
                return;
            }
            Vector3 hangs = from - (rest + at) / (others + 1);   // how the hall hangs a sign from the middle of the pallets it names
            Vector3 middle = rest / others;
            if (Flat(middle, at) < SignWide * SignWide)
            {
                middle = next;   // the given pallet stood between the others
            }
            ItemController made = PrefabHelper.CreatePrefabItem(sign.itemName, sign.transform.parent);
            if (!(made is SignController mine))
            {
                if (made != null)
                {
                    UnityEngine.Object.Destroy(made.gameObject);
                }
                return;
            }
            sign.transform.position = middle + hangs;
            mine.transform.SetPositionAndRotation(at + hangs, sign.transform.rotation);
            mine.customColors = sign.customColors;
            mine.playerItemPurchaserSettings = SignSale(sign, good.Item);
            Write(mine, ItemHelper.InitializeNewInstance(sign.itemName), good.Item);
            all.Add(mine);
            StandSigns.Add(new StandSign { Sign = mine });
            SignsHere++;
        }

        // What a sign is told of its good: not for sale itself, and priced by the box as the hall's own signs are.
        private static PlayerItemPurchaserSettings SignSale(SignController like, string item)
        {
            return new PlayerItemPurchaserSettings
            {
                enabled = false, itemName = item, itemQuantity = like.playerItemPurchaserSettings != null ? like.playerItemPurchaserSettings.itemQuantity : 1
            };
        }

        // The good a sign names. Giving a sign its record is the game's own word that it is ready: it then writes the name and the price.
        private static void Write(SignController sign, ItemInstance record, string item)
        {
            record.linkedItemName = item;
            sign.ItemInstance = record;
        }

        // A sign of the hall's as the game hung it, once.
        private static void Remember(SignController sign, string named)
        {
            for (int s = 0; s < StandSigns.Count; s++)
            {
                if (ReferenceEquals(StandSigns[s].Sign, sign))
                {
                    return;
                }
            }
            StandSigns.Add(new StandSign { Sign = sign, At = sign.transform.position, Was = named });
        }

        private static float Flat(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return x * x + z * z;
        }

        private static void StandsForget()
        {
            StandWas.Clear();
            StandSigns.Clear();
            SignsHere = 0;
        }

        /// <summary>The room the player is in, if any: its shelves given their goods. For a place whose list was made after the player walked in.</summary>
        public static int StandHere()
        {
            BuildingManager manager = InstanceBehavior<BuildingManager>.Instance;
            return manager != null && manager.buildingRegistration != null ? Stand(manager) : 0;
        }

        // The goods no longer trade: the shelves of the room the player is in sell the game's goods again, and the hall's signs hang
        // where they hung.
        private static void StandsEnd()
        {
            BuildingManager manager = InstanceBehavior<BuildingManager>.Instance;
            List<ItemController> all = manager != null && manager.buildingRegistration != null ? manager.allItemControllers : null;
            for (int i = 0; i < StandWas.Count; i++)
            {
                ItemController shelf = StandWas[i].Shelf;
                if (shelf == null)
                {
                    continue;   // the room is gone, and its shelves with it
                }
                try
                {
                    shelf.playerItemPurchaserSettings = StandWas[i].Was;
                    shelf.PlayerItemPurchaser?.UpdatePriceInfo();
                }
                catch (Exception)
                {
                    // a shelf half gone with its room: the next room is built from the layout anyway
                }
            }
            for (int s = 0; s < StandSigns.Count; s++)
            {
                SignController sign = StandSigns[s].Sign;
                if (sign == null)
                {
                    continue;
                }
                try
                {
                    if (StandSigns[s].Was == null)
                    {
                        all?.Remove(sign);
                        UnityEngine.Object.Destroy(sign.gameObject);
                        continue;
                    }
                    sign.transform.position = StandSigns[s].At;
                    if (sign.ItemInstance != null && sign.ItemInstance.linkedItemName != StandSigns[s].Was)
                    {
                        sign.playerItemPurchaserSettings = SignSale(sign, StandSigns[s].Was);
                        Write(sign, sign.ItemInstance, StandSigns[s].Was);
                    }
                }
                catch (Exception)
                {
                    // a sign half gone with its room
                }
            }
            StandsForget();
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
