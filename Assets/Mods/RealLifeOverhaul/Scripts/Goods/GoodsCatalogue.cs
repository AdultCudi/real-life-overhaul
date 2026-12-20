namespace RealLifeOverhaul.Goods
{
    /// <summary>What a good is: a potted flower of the florist's kind, or something sold for the body and the gym.</summary>
    public enum GoodKind
    {
        Flower,
        Drink,
        Bar,
        Gear
    }

    /// <summary>A business type that sells a good, and how strongly it draws next to the type's other goods (the game's impact, thousandths).</summary>
    public sealed class GoodSale
    {
        public readonly string Type;       // the game's business type, with its "ba:businesstype_"
        public readonly int Impact;        // thousandths, under 1000: at 1000 the game takes a good for one of the type's main goods (GoodsCatalogue.ImpactMost)

        public GoodSale(string type, int impact)
        {
            Type = type;
            Impact = impact;
        }
    }

    /// <summary>One kind of good a shelf of the game's shows: the places of the game's own good it takes over, and how many of them it keeps.</summary>
    public sealed class ShelfRow
    {
        public readonly GoodKind Kind;
        public readonly string Container;    // the shelf's container of the game's good whose places the new good stands on ("CheapFlower")
        public readonly int Places;          // the most places a container keeps: every shelf of the kind in the city carries them, so a few spread over it show it as well

        public ShelfRow(GoodKind kind, string container, int places)
        {
            Kind = kind;
            Container = container;
            Places = places;
        }
    }

    /// <summary>A shelf of the game's whose copy shows the goods: its item (without "ba:itemname_"), its prefab's name, the rows it shows.</summary>
    public sealed class ShelfPlan
    {
        public readonly string Item;
        public readonly string Prefab;
        public readonly bool BothSides;      // customers walk along both sides of it: what stands on its far half looks the other way
        public readonly ShelfRow[] Rows;

        public ShelfPlan(string item, string prefab, bool bothSides, params ShelfRow[] rows)
        {
            Item = item;
            Prefab = prefab;
            BothSides = bothSides;
            Rows = rows;
        }
    }

    /// <summary>One of the mod's own goods: an item of the game's kind, made at the game's start, with its model, price, seasons and holidays.</summary>
    public sealed class GoodDef
    {
        public string Id;                    // "rosered": the item is "reallife_rosered", its name's locale key too, and its prefab and icon are named by it
        public string Prop;                  // the model in the second props bundle, "goods_rose_red"
        public GoodKind Kind;
        public int WholesaleCents;           // what the wholesaler asks for one
        public int MarketCents;              // the market's price for one at a balanced city
        public int Ratio;                    // thousandths: the game's productSalesRatio, how much of a district buys it
        public int Box;                      // items in a wholesale box
        public int Saturation;               // a drink's: what it feeds
        public int Energy;                   // a drink's: what it gives
        public int[] Seasons;                // thousandths of its ratio in winter, spring, summer, autumn
        public int Valentine;                // thousandths of its ratio at the peak of Valentine's Day (1000: no rise)
        public int Mothers;                  // the same at Mother's Day
        public GoodSale[] Sold;              // the game's business types that sell it

        private string _item;

        /// <summary>The item's name in the game, and the locale key of its name: "reallife_" and the id.</summary>
        public string Item => _item ?? (_item = GoodsCatalogue.ItemPrefix + Id);
    }

    /// <summary>
    /// The goods (docs/features/goods.md), game-free so the offline checks read the same table: fourteen potted flowers in
    /// colours for the florist, the gift shop and the home, and four goods for the gym (a protein shake, protein bars, a tub of
    /// supplements and a shaker bottle) which the gym and the supermarket sell next to the game's energy drink.
    /// Prices keep the game's own markup (a flower costs a quarter of what it sells for, a drink about a third), so a shop
    /// that stocks them earns what the game's shops do, and the dearer ones earn more a sale. No good has the impact of a main
    /// good (1000): they are what a shop sells its customers beside its own. The flowers count as main goods of the florist all
    /// the same (<see cref="MainIn"/>), so one that sells them alone has customers.
    /// </summary>
    public static class GoodsCatalogue
    {
        public const string Prefix = "reallife_";
        public const string ItemPrefix = Prefix;   // the item names: "reallife_" and the id, which has no underscore of its own (the game reads the part after the first one as the id)
        public const string Florist = "ba:businesstype_florist";
        public const string GiftShop = "ba:businesstype_giftshop";
        public const string Gym = "ba:businesstype_gym";
        public const string Supermarket = "ba:businesstype_supermarket";
        public const int Thousand = 1000;
        public const int ImpactMost = 950;   // thousandths: the strongest a good draws in a shop. At 1000 the game would take it for a main good of the type by itself.

        private static readonly GoodSale[] FlowerShops = { new GoodSale(Florist, 900) };
        private static readonly GoodSale[] DearFlowerShops = { new GoodSale(Florist, 800) };
        private static readonly GoodSale[] GiftFlowerShops = { new GoodSale(Florist, 800), new GoodSale(GiftShop, 300) };   // roses and orchids are given
        private static readonly GoodSale[] GymDrinks = { new GoodSale(Gym, 900), new GoodSale(Supermarket, 600) };
        private static readonly GoodSale[] GymBars = { new GoodSale(Gym, 900), new GoodSale(Supermarket, 600) };
        private static readonly GoodSale[] GymTubs = { new GoodSale(Gym, 800), new GoodSale(Supermarket, 300) };
        private static readonly GoodSale[] GymBottles = { new GoodSale(Gym, 700), new GoodSale(Supermarket, 300) };

        // Winter, spring, summer, autumn. A flower's year averages near its own ratio: its season is a lift, its off season a dip.
        private static readonly int[] Flat = { 1000, 1000, 1000, 1000 };
        private static readonly int[] SpringBloom = { 800, 1400, 1000, 800 };
        private static readonly int[] SummerBloom = { 700, 1000, 1400, 900 };
        private static readonly int[] AllYearHome = { 1100, 1000, 900, 1000 };
        private static readonly int[] GymSeason = { 1300, 1000, 800, 900 };   // the new year's resolutions, and the swimsuit season

        public static readonly GoodDef[] All =
        {
            Flower("rosered", "goods_rose_red", 850, 3400, 500, GiftFlowerShops, Flat, 2300, 1500),
            Flower("rosepink", "goods_rose_pink", 800, 3200, 500, GiftFlowerShops, Flat, 1500, 1900),
            Flower("rosewhite", "goods_rose_white", 800, 3200, 450, GiftFlowerShops, Flat, 1200, 1700),
            Flower("lilywhite", "goods_lily_white", 700, 2800, 450, DearFlowerShops, SpringBloom, 1000, 1800),
            Flower("lilyorange", "goods_lily_orange", 500, 2000, 550, FlowerShops, SummerBloom, 1000, 1400),
            Flower("tulipred", "goods_tulip_red", 450, 1800, 600, FlowerShops, SpringBloom, 1300, 1500),
            Flower("tulipyellow", "goods_tulip_yellow", 420, 1700, 600, FlowerShops, SpringBloom, 1000, 1500),
            Flower("tulippurple", "goods_tulip_purple", 440, 1800, 550, FlowerShops, SpringBloom, 1000, 1400),
            Flower("orchidpurple", "goods_orchid_purple", 1400, 5600, 300, GiftFlowerShops, AllYearHome, 1200, 1700),
            Flower("orchidwhite", "goods_orchid_white", 1400, 5600, 300, GiftFlowerShops, AllYearHome, 1000, 1700),
            Flower("sunflower", "goods_sunflower", 400, 1600, 650, FlowerShops, SummerBloom, 1000, 1200),
            Flower("lavender", "goods_lavender", 450, 1700, 550, FlowerShops, SummerBloom, 1000, 1300),
            Flower("daisy", "goods_daisy", 360, 1400, 700, FlowerShops, SpringBloom, 1000, 1300),
            Flower("succulent", "goods_succulent", 500, 2000, 500, FlowerShops, Flat, 1000, 1100),
            new GoodDef
            {
                Id = "proteinshake", Prop = "goods_protein_shake", Kind = GoodKind.Drink, WholesaleCents = 160, MarketCents = 550, Ratio = 700, Box = 200,
                Saturation = 18, Energy = 25, Seasons = GymSeason, Valentine = 1000, Mothers = 1000, Sold = GymDrinks
            },
            new GoodDef
            {
                Id = "proteinbar", Prop = "goods_protein_bar", Kind = GoodKind.Bar, WholesaleCents = 90, MarketCents = 320, Ratio = 800, Box = 400,
                Saturation = 22, Energy = 8, Seasons = GymSeason, Valentine = 1000, Mothers = 1000, Sold = GymBars
            },
            new GoodDef
            {
                Id = "supplements", Prop = "goods_supplement_tub", Kind = GoodKind.Gear, WholesaleCents = 1400, MarketCents = 4200, Ratio = 350, Box = 40,
                Seasons = GymSeason, Valentine = 1000, Mothers = 1000, Sold = GymTubs
            },
            new GoodDef
            {
                Id = "shaker", Prop = "goods_shaker", Kind = GoodKind.Gear, WholesaleCents = 220, MarketCents = 900, Ratio = 550, Box = 100,
                Seasons = GymSeason, Valentine = 1000, Mothers = 1000, Sold = GymBottles
            }
        };

        /// <summary>The game's shelves that show the goods, each by the places of a good of the game's it already shows.</summary>
        public static readonly ShelfPlan[] Shelves =
        {
            new ShelfPlan("roundedshelf", "RoundedShelf", true, new ShelfRow(GoodKind.Flower, "CheapFlower", 12), new ShelfRow(GoodKind.Gear, "ExpensiveGift", 12),
                new ShelfRow(GoodKind.Bar, "ExpensiveGift", 12)),
            new ShelfPlan("productdisplaystandtiered", "ProductDisplayStandTiered", false, new ShelfRow(GoodKind.Flower, "CheapFlower", 12)),
            new ShelfPlan("drinksfridge", "DrinksFridge", false, new ShelfRow(GoodKind.Drink, "EnergyDrink", 30)),
            new ShelfPlan("largedrinksfridge", "LargeDrinksFridge", false, new ShelfRow(GoodKind.Drink, "EnergyDrink", 40)),
            new ShelfPlan("productpanel", "ProductPanel", false, new ShelfRow(GoodKind.Bar, "CheapGift", 16), new ShelfRow(GoodKind.Gear, "CheapGift", 16))
        };

        /// <summary>The game's goods' prefabs a good that can be put down is a copy of: the dear flower's for a dear flower, the cheap one's for the rest, a gift's for the gym's.</summary>
        public static string PrefabOf(GoodDef good)
        {
            return good.Kind != GoodKind.Flower ? "CheapGift" : FlowerFor(good) == "ba:itemname_expensiveflower" ? "ExpensiveFlower" : "CheapFlower";
        }

        /// <summary>True for a good that is put down as furniture (a flower, a tub, a bottle), which so has a prefab of its own; a drink and a bar are only ever stock.</summary>
        public static bool Stands(GoodDef good)
        {
            return good.Kind == GoodKind.Flower || good.Kind == GoodKind.Gear;
        }

        /// <summary>The game's good an item of this kind takes its ways from (how it is held, eaten and put down, its sounds): found once its items are loaded.</summary>
        public static string DonorOf(GoodKind kind)
        {
            return kind == GoodKind.Flower ? "ba:itemname_cheapflower" : kind == GoodKind.Drink ? "ba:itemname_energydrink" : kind == GoodKind.Bar ? "ba:itemname_donut" : "ba:itemname_cheapgift";
        }

        /// <summary>The game's good an item of the goods is saved as when the mod is taken out: a flower, an energy drink, a donut, a gift.</summary>
        public static string StandIn(GoodDef good)
        {
            return good.Kind == GoodKind.Flower ? FlowerFor(good) : DonorOf(good.Kind);
        }

        /// <summary>How many of the goods are flowers.</summary>
        public static int Flowers
        {
            get
            {
                int n = 0;
                for (int i = 0; i < All.Length; i++)
                {
                    n += All[i].Kind == GoodKind.Flower ? 1 : 0;
                }
                return n;
            }
        }

        private static System.Collections.Generic.Dictionary<string, GoodDef> _byItem, _byId;

        /// <summary>The good with this item name, or null. A name of the game's own ("ba:...") is turned away at its first letter.</summary>
        public static GoodDef Of(string item)
        {
            if (item == null || item.Length <= Prefix.Length || item[0] != 'r' || item[Prefix.Length - 1] != '_')
            {
                return null;
            }
            if (_byItem == null)
            {
                var made = new System.Collections.Generic.Dictionary<string, GoodDef>(All.Length, System.StringComparer.Ordinal);
                for (int i = 0; i < All.Length; i++)
                {
                    made[All[i].Item] = All[i];
                }
                _byItem = made;
            }
            return _byItem.TryGetValue(item, out GoodDef good) ? good : null;
        }

        /// <summary>The good with this id ("rosered"), or null: a save's line names the goods by their ids.</summary>
        public static GoodDef ById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (_byId == null)
            {
                var made = new System.Collections.Generic.Dictionary<string, GoodDef>(All.Length, System.StringComparer.Ordinal);
                for (int i = 0; i < All.Length; i++)
                {
                    made[All[i].Id] = All[i];
                }
                _byId = made;
            }
            return _byId.TryGetValue(id, out GoodDef good) ? good : null;
        }

        /// <summary>The place of a good in <see cref="All"/>, or -1.</summary>
        public static int IndexOf(GoodDef good)
        {
            return good == null ? -1 : System.Array.IndexOf(All, good);
        }

        /// <summary>True for an item of these goods.</summary>
        public static bool Is(string item)
        {
            return Of(item) != null;
        }

        /// <summary>
        /// True for a good that counts among a kind of shop's main goods: a flower at the florist. The game sends a shop customers
        /// only while it has a main good to sell. The gift shop, the gym and the supermarket have goods of their own for that.
        /// </summary>
        public static bool MainIn(GoodDef good, string type)
        {
            return good != null && good.Kind == GoodKind.Flower && type == Florist;
        }

        /// <summary>A good's impact in a business type, thousandths, or 0 where the type does not sell it.</summary>
        public static int ImpactIn(GoodDef good, string type)
        {
            for (int s = 0; good != null && s < good.Sold.Length; s++)
            {
                if (good.Sold[s].Type == type)
                {
                    return good.Sold[s].Impact;
                }
            }
            return 0;
        }

        /// <summary>True for a business type that sells any of the goods.</summary>
        public static bool Sells(string type)
        {
            return type == Florist || type == GiftShop || type == Gym || type == Supermarket;
        }

        /// <summary>The game's flower an item of the goods stands in for when the save is prepared for removing the mod: the cheap or the dear one.</summary>
        public static string FlowerFor(GoodDef good)
        {
            return good.MarketCents >= 2800 ? "ba:itemname_expensiveflower" : "ba:itemname_cheapflower";
        }

        private static GoodDef Flower(string id, string prop, int wholesale, int market, int ratio, GoodSale[] sold, int[] seasons, int valentine, int mothers)
        {
            return new GoodDef
            {
                Id = id, Prop = prop, Kind = GoodKind.Flower, WholesaleCents = wholesale, MarketCents = market, Ratio = ratio, Box = 100,
                Seasons = seasons, Valentine = valentine, Mothers = mothers, Sold = sold
            };
        }
    }
}
