using System.Collections.Generic;
using Services;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// Who lists the goods. The game asks one service what a place offers before it reads the place's own range (a contract's
    /// items for an address, the game's mod interface); the wholesale stores are given every good there, so BizMan's deliveries
    /// offer them, and a few rival shops of each district the goods their kind of shop sells (GoodsRules.Choose), so the
    /// player's florist or gym has competitors that take their share of the district's demand, as with the game's own goods.
    /// A list is the game's own range of the place with the goods after it, made anew each day (the game's range changes with
    /// the season), ten places a step behind the turn of the day. It is the same on every machine of a session, kept in memory
    /// only, never a place the player rents, and never a place something else already lists for.
    /// </summary>
    public static partial class GoodsGame
    {
        private const int ListsAStep = 10;
        private const byte Wholesale = 1, Rival = 2;

        private static readonly Dictionary<Address, byte> Listed = new Dictionary<Address, byte>(128);
        private static readonly Dictionary<Address, int> ListedGoods = new Dictionary<Address, int>(128);   // a bit for each good a place lists
        private static readonly List<BuildingRegistration> Work = new List<BuildingRegistration>(128);
        private static readonly List<int> WorkGoods = new List<int>(128);   // by the place in Work: a bit for each good the place lists
        private static readonly List<BuildingRegistration> Shops = new List<BuildingRegistration>(128);   // the pass's rival shops that could sell a good
        private static readonly List<string> ShopKeys = new List<string>(128);
        private static readonly List<string> ShopDistricts = new List<string>(128);
        private static readonly List<int> ShopGoods = new List<int>(128);
        private static readonly List<string> Districts = new List<string>(16);
        private static readonly List<string> Keys = new List<string>(32);
        private static readonly List<int> KeyShops = new List<int>(32);
        private static readonly List<int> Chosen = new List<int>(4);
        private static readonly List<Address> Gone = new List<Address>(8);
        private static readonly HashSet<Address> Planned = new HashSet<Address>();
        private static int _workAt;

        /// <summary>Places whose list holds the goods now.</summary>
        public static int WholesalersListed, RivalsListed;

        /// <summary>True while a pass over the places is under way.</summary>
        public static bool ListsBusy => _workAt < Work.Count;

        /// <summary>
        /// The pass's plan, one walk over the city's places: every wholesale store lists every good; of a district's rival shops
        /// that could sell a good, the few the rules choose list it. A place that listed and is no longer in the plan (closed,
        /// another kind now, or the player's) has its list taken back. <see cref="ListsStep"/> then does the places.
        /// </summary>
        public static void ListsPlan(GameInstance save)
        {
            Work.Clear();
            WorkGoods.Clear();
            Shops.Clear();
            ShopKeys.Clear();
            ShopDistricts.Clear();
            ShopGoods.Clear();
            Districts.Clear();
            Planned.Clear();
            _workAt = 0;
            List<BuildingRegistration> all = save != null ? save.BuildingRegistrations : null;
            int every = 0;
            for (int i = 0; i < Made.Length; i++)
            {
                every |= Made[i] != null ? 1 << i : 0;
            }
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                if (reg == null || reg.RentedByPlayer || reg.AvailableForRent || string.IsNullOrEmpty(reg.businessTypeName) || reg.BuildingCached == null)
                {
                    continue;
                }
                if (reg.businessTypeName == WholesaleType)
                {
                    Work.Add(reg);
                    WorkGoods.Add(every);
                }
                else if (GoodsCatalogue.Sells(reg.businessTypeName) && !string.IsNullOrEmpty(reg.businessOwnerRivalId))
                {
                    string district = reg.BuildingCached.Neighbourhood ?? string.Empty;
                    Shops.Add(reg);
                    ShopKeys.Add(GoodsRules.Key(reg.StreetName, reg.StreetNumber));
                    ShopDistricts.Add(district);
                    ShopGoods.Add(0);
                    if (!Districts.Contains(district))
                    {
                        Districts.Add(district);
                    }
                }
            }
            for (int d = 0; d < Districts.Count; d++)
            {
                for (int i = 0; i < GoodsCatalogue.All.Length; i++)
                {
                    GoodDef good = GoodsCatalogue.All[i];
                    if (Made[i] == null)
                    {
                        continue;
                    }
                    Keys.Clear();
                    KeyShops.Clear();
                    for (int s = 0; s < Shops.Count; s++)
                    {
                        if (ShopDistricts[s] == Districts[d] && GoodsCatalogue.ImpactIn(good, Shops[s].businessTypeName) > 0)
                        {
                            Keys.Add(ShopKeys[s]);
                            KeyShops.Add(s);
                        }
                    }
                    GoodsRules.Choose(Keys, good.Id, GoodsRules.RivalCap(good), Chosen);
                    for (int c = 0; c < Chosen.Count; c++)
                    {
                        ShopGoods[KeyShops[Chosen[c]]] |= 1 << i;
                    }
                }
            }
            for (int s = 0; s < Shops.Count; s++)
            {
                if (ShopGoods[s] != 0)
                {
                    Work.Add(Shops[s]);
                    WorkGoods.Add(ShopGoods[s]);
                }
            }
            for (int w = 0; w < Work.Count; w++)
            {
                Planned.Add(Work[w].Address);
            }
            Gone.Clear();
            foreach (KeyValuePair<Address, byte> pair in Listed)
            {
                if (!Planned.Contains(pair.Key))
                {
                    Gone.Add(pair.Key);
                }
            }
            for (int g = 0; g < Gone.Count; g++)
            {
                Unlist(Gone[g], true);
            }
            Gone.Clear();
            Planned.Clear();
            Shops.Clear();
            ShopKeys.Clear();
            ShopDistricts.Clear();
            ShopGoods.Clear();
        }

        /// <summary>The next ten places of the plan given their lists. True when the pass is done.</summary>
        public static bool ListsStep()
        {
            for (int n = 0; n < ListsAStep && _workAt < Work.Count; n++, _workAt++)
            {
                Offer(Work[_workAt], WorkGoods[_workAt]);
            }
            if (_workAt < Work.Count)
            {
                return false;
            }
            Work.Clear();
            WorkGoods.Clear();
            _workAt = 0;
            return true;
        }

        // One place given its list: the game's own range of it, read now, with the goods after it.
        private static void Offer(BuildingRegistration reg, int goods)
        {
            Address address = reg != null && reg.BuildingCached != null ? reg.Address : null;
            if (address == null || reg.RentedByPlayer)
            {
                return;
            }
            bool mine = Listed.ContainsKey(address);
            bool listed = ContractItemsForSaleService.TryGetItemsForAddress(address, out List<string> was);
            if (!mine && listed)
            {
                return;   // something else lists for this place: left as it is
            }
            if (mine)
            {
                ContractItemsForSaleService.SetItemsForAddress(address, null);   // so the game's own range is read, as it is today
            }
            List<string> own = reg.GetListOfItemsForSale();
            var list = own != null ? new List<string>(own) : new List<string>();   // a copy: the game's list may be one it keeps
            bool wholesale = reg.businessTypeName == WholesaleType;
            int added = 0;
            for (int i = 0; i < GoodsCatalogue.All.Length && list.Count > 0; i++)
            {
                if ((goods & (1 << i)) != 0 && Made[i] != null && !list.Contains(Made[i].itemName))
                {
                    list.Add(Made[i].itemName);
                    added++;
                }
            }
            if (added == 0)
            {
                if (mine)
                {
                    Count(Listed[address], -1);
                    Listed.Remove(address);
                    ListedGoods.Remove(address);
                }
                return;   // a place that offers nothing (no layout): it stays so
            }
            ContractItemsForSaleService.SetItemsForAddress(address, list);
            ListedGoods[address] = goods;
            if (!mine)
            {
                Listed[address] = wholesale ? Wholesale : Rival;
                Count(Listed[address], 1);
            }
            // A rival's shop that does not offer its goods yet, or whose own range is another today than the list it was read from
            // at midnight (the season turned), has its range and prices worked out again by the game, within moments.
            if (!wholesale && (Lacks(reg.cachedAvailableProducts, goods) || (mine && !Same(was, list))))
            {
                Requeue(reg);
            }
        }

        private static bool Same(List<string> a, List<string> b)
        {
            if (a == null || b == null || a.Count != b.Count)
            {
                return false;
            }
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static bool Lacks(List<string> offered, int goods)
        {
            for (int i = 0; i < Made.Length; i++)
            {
                if ((goods & (1 << i)) != 0 && Made[i] != null && (offered == null || !offered.Contains(Made[i].itemName)))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Count(byte kind, int by)
        {
            if (kind == Wholesale)
            {
                WholesalersListed += by;
            }
            else
            {
                RivalsListed += by;
            }
        }

        // A place's list taken back: the game reads its own range again. A rival's shop is put in the game's own queue of shops
        // whose range and prices are worked out anew, a few a frame, so what it offers and asks follows within moments.
        private static void Unlist(Address address, bool requeue)
        {
            if (!Listed.TryGetValue(address, out byte kind))
            {
                return;
            }
            ContractItemsForSaleService.SetItemsForAddress(address, null);
            Listed.Remove(address);
            ListedGoods.Remove(address);
            Count(kind, -1);
            if (requeue && kind == Rival)
            {
                BuildingRegistration reg = Helpers.BuildingHelper.GetBuildingRegistration(address);
                if (reg != null && !reg.RentedByPlayer)
                {
                    Requeue(reg);
                }
            }
        }

        // The game's own queue (GameManager), which it empties ten shops a frame: each has its range read and its prices set.
        private static void Requeue(BuildingRegistration reg)
        {
            GameManager game = InstanceBehavior<GameManager>.Instance;
            if (game != null && game.pendingRetailPriceRecalculations != null && !game.pendingRetailPriceRecalculations.Contains(reg))
            {
                game.pendingRetailPriceRecalculations.Enqueue(reg);
            }
        }

        /// <summary>
        /// Where the goods do not trade, a rival's shop that still offers one (a save written while they did) is put in the game's
        /// queue, and the game's own look at its range takes the goods out of what it offers and asks. One walk over the places.
        /// </summary>
        private static void ListsSweep(GameInstance save)
        {
            List<BuildingRegistration> all = save != null ? save.BuildingRegistrations : null;
            for (int r = 0; all != null && r < all.Count; r++)
            {
                BuildingRegistration reg = all[r];
                List<string> offered = reg != null && !reg.RentedByPlayer && !reg.AvailableForRent ? reg.cachedAvailableProducts : null;
                for (int i = 0; offered != null && i < offered.Count; i++)
                {
                    if (GoodsCatalogue.Is(offered[i]))
                    {
                        Requeue(reg);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Every list taken back (the option's off, or the city's end). While the city stands the rivals' shops are queued for the
        /// game's own look at their ranges, which drops the goods from what they offer and ask; at the city's end nothing is
        /// queued, the save's own step having kept the goods out of the file.
        /// </summary>
        private static void ListsEnd()
        {
            Work.Clear();
            WorkGoods.Clear();
            _workAt = 0;
            ListedGoods.Clear();
            if (Listed.Count == 0)
            {
                WholesalersListed = RivalsListed = 0;
                return;
            }
            bool standing = SaveGameManager.Current != null && InstanceBehavior<GameManager>.Instance != null && !GameManager.isCitySceneBeingUnloaded;
            Gone.Clear();
            foreach (KeyValuePair<Address, byte> pair in Listed)
            {
                Gone.Add(pair.Key);
            }
            for (int g = 0; g < Gone.Count; g++)
            {
                try
                {
                    Unlist(Gone[g], standing);
                }
                catch (System.Exception)
                {
                    ContractItemsForSaleService.SetItemsForAddress(Gone[g], null);   // the list goes whatever the place has become
                }
            }
            Gone.Clear();
            Listed.Clear();
            WholesalersListed = RivalsListed = 0;
        }
    }
}
