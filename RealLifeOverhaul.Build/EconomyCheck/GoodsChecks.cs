using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Goods;

// The goods (Scripts/Goods): the table against the game's own items, kinds of shop, shelves and importers (read from its bundles
// into ShopGoods, and its layouts on disk), what they earn a shop, the holidays and seasons over years of every length, which rival
// shops stock what, which shelves sell them by hand, the save's line and the journal that undoes a save's step, the models and
// icons, the texts in three languages and the wiring.
internal static partial class Program
{
    private static readonly string GoodsDataFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\ShopGoods\goods-data-3682.json"));
    private static readonly int[] GoodsYears = { 60, 84, 120, 180, 240, 364, 365 };

    private static void Goods()
    {
        var watch = Stopwatch.StartNew();
        int before = _run, failedBefore = _failed;
        GoodsTable();
        GoodsGameData();
        GoodsYear();
        GoodsRivals();
        GoodsLastSold();
        GoodsEarnDays();
        GoodsShelves();
        GoodsRooms();
        GoodsSaveLine();
        GoodsJournalChecks();
        GoodsBlueprintFiles();
        GoodsFiles();
        GoodsTexts();
        GoodsWiring();
        GoodsTiming();
        Console.WriteLine("  Goods: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    // The table itself: eighteen goods, each with a name the game can work with, a fair price, a season and a shop.
    private static void GoodsTable()
    {
        GoodDef[] all = GoodsCatalogue.All;
        Check(all.Length == 18 && GoodsCatalogue.Flowers == 14, "goods: eighteen goods, fourteen of them flowers (" + all.Length + ", " + GoodsCatalogue.Flowers + ")");
        Check(all.Length <= 31, "goods: a bit of one number for each good, as the shops' ranges keep them (" + all.Length + ")");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var props = new HashSet<string>(StringComparer.Ordinal);
        foreach (GoodDef g in all)
        {
            Check(g.Id.All(c => c >= 'a' && c <= 'z') && g.Item == "reallife_" + g.Id && ids.Add(g.Id),
                "goods: " + g.Id + " is one lower case word and a name of its own, so the game reads its prefab and icon by the part after the underscore");
            Check(props.Add(g.Prop) && g.Prop.StartsWith("goods_", StringComparison.Ordinal), "goods: " + g.Id + "'s model " + g.Prop + " is its own, in the goods' family");
            Check(GoodsCatalogue.Of(g.Item) == g && GoodsCatalogue.ById(g.Id) == g && GoodsCatalogue.Is(g.Item) && all[GoodsCatalogue.IndexOf(g)] == g,
                "goods: " + g.Id + " is found by its item's name, by its id and by its place");
            Check(g.WholesaleCents > 0 && g.Ratio >= 250 && g.Ratio <= 900 && g.Box >= 40 && g.Box <= 500, "goods: " + g.Id + "'s wholesale price, sales ratio and box size are within the game's own range");
            Check(g.Seasons.Length == 4 && g.Seasons.Sum() == 4 * GoodsRules.Thousand && g.Seasons.Min() >= 500 && g.Seasons.Max() <= 1500,
                "goods: " + g.Id + "'s four seasons take from each other what they give, so a year sells its own ratio (" + g.Seasons.Sum() / 4 + "/1000)");
            Check(g.Valentine >= 1000 && g.Mothers >= 1000 && g.Valentine <= GoodsRules.RatioMost && g.Mothers <= GoodsRules.RatioMost
                  && (g.Kind == GoodKind.Flower || g.Valentine + g.Mothers == 2000), "goods: " + g.Id + "'s holidays only raise its sales, and only a flower has one");
            var types = new HashSet<string>(StringComparer.Ordinal);
            bool sold = g.Sold.Length > 0;
            foreach (GoodSale sale in g.Sold)
            {
                sold &= types.Add(sale.Type) && sale.Impact > 0 && sale.Impact <= GoodsCatalogue.ImpactMost && GoodsCatalogue.Sells(sale.Type) && GoodsCatalogue.ImpactIn(g, sale.Type) == sale.Impact;
            }
            Check(sold && GoodsCatalogue.ImpactMost < GoodsRules.Thousand, "goods: " + g.Id + " is sold in " + g.Sold.Length + " kinds of shop, and draws less than a main good in each");
            bool flower = g.Kind == GoodKind.Flower;
            Check(g.Sold.All(s => GoodsCatalogue.MainIn(g, s.Type) == (flower && s.Type == GoodsCatalogue.Florist)), "goods: " + g.Id + (flower ? " counts as a main good at the florist alone" : " counts as a main good nowhere"));
            Check(flower == types.Contains(GoodsCatalogue.Florist) && flower != types.Contains(GoodsCatalogue.Gym) && flower != types.Contains(GoodsCatalogue.Supermarket)
                  && (flower || !types.Contains(GoodsCatalogue.GiftShop)),
                "goods: " + g.Id + (flower ? " is sold at the florist, and at no gym or supermarket" : " is sold at the gym and the supermarket, and at no florist or gift shop"));
            string standIn = GoodsCatalogue.StandIn(g);
            Check(!GoodsCatalogue.Is(standIn) && standIn.StartsWith("ba:itemname_", StringComparison.Ordinal) && flower == standIn.EndsWith("flower", StringComparison.Ordinal)
                  && GoodsCatalogue.PrefabOf(g).Length > 0, "goods: without the mod " + g.Id + " is a good of the game's own (" + standIn + ")");
        }
        foreach (string name in new[] { "proteinshake", "proteinbar", "supplements", "shaker", "rosered", "lilywhite", "tulipyellow", "orchidpurple", "sunflower", "lavender", "daisy", "succulent" })
        {
            Check(GoodsCatalogue.ById(name) != null, "goods: there is a " + name);
        }
        Check(GoodsCatalogue.Of(null) == null && GoodsCatalogue.Of(string.Empty) == null && GoodsCatalogue.Of("ba:itemname_cheapflower") == null && GoodsCatalogue.Of("reallife_") == null
              && GoodsCatalogue.Of("reallife_rosegold") == null && GoodsCatalogue.Of("rosered") == null && GoodsCatalogue.ById(null) == null && GoodsCatalogue.ById("rosegold") == null
              && GoodsCatalogue.IndexOf(null) == -1 && GoodsCatalogue.ImpactIn(null, GoodsCatalogue.Florist) == 0 && !GoodsCatalogue.Sells("ba:businesstype_bookstore"),
            "goods: no name, a game's name and an unknown one are none of the goods");
        Check(all.Count(g => GoodsCatalogue.Stands(g)) == 16 && !GoodsCatalogue.Stands(GoodsCatalogue.ById("proteinshake")) && !GoodsCatalogue.Stands(GoodsCatalogue.ById("proteinbar")),
            "goods: the flowers, the tub and the bottle can be put down, the shake and the bar are stock");
        // The Guide says so: the spoilage feature knows the game's two flowers as cut ones and the goods as packaged, which never go off.
        Check(all.All(g => RealLifeOverhaul.Economy.SpoilRules.Of(g.Item, false) == RealLifeOverhaul.Economy.SpoilClass.Packaged)
              && RealLifeOverhaul.Economy.SpoilRules.Of("ba:itemname_cheapflower", false) == RealLifeOverhaul.Economy.SpoilClass.Produce
              && RealLifeOverhaul.Economy.SpoilRules.Of("ba:itemname_expensiveflower", false) == RealLifeOverhaul.Economy.SpoilClass.Produce,
            "goods: with food spoilage on the game's cut flowers wilt and none of the goods goes off");
    }

    // The table against the game's own data: the names that are taken, the shops, the shelves, the importers, and what it all earns.
    private static void GoodsGameData()
    {
        if (!File.Exists(ShopGoodsFile) || !File.Exists(GoodsDataFile))
        {
            Check(false, "goods: the game's goods, shops and importers are read from " + ShopGoodsFile + " and " + GoodsDataFile);
            return;
        }
        using JsonDocument goodsDoc = JsonDocument.Parse(File.ReadAllText(ShopGoodsFile)), shopsDoc = JsonDocument.Parse(File.ReadAllText(GoodsDataFile));
        JsonElement items = goodsDoc.RootElement.GetProperty("items"), types = shopsDoc.RootElement.GetProperty("types"), importers = shopsDoc.RootElement.GetProperty("importers");
        var taken = new HashSet<string>(items.EnumerateObject().Select(p => p.Name.Substring(p.Name.IndexOf('_') + 1)), StringComparer.OrdinalIgnoreCase);
        string gameWords = System.IO.Path.Combine(DesignGameFiles, "locale", "en.json");
        if (File.Exists(gameWords))
        {
            foreach (string key in LoadWords(gameWords).Keys.Where(k => k.StartsWith("ba:itemname_", StringComparison.Ordinal)))
            {
                taken.Add(key.Substring("ba:itemname_".Length));
            }
        }
        double cheapest = double.MaxValue, dearest = 0;
        foreach (string own in new[] { "cheapflower", "expensiveflower", "energydrink", "sodacan", "donut", "cheapgift", "expensivegift" })
        {
            JsonElement it = items.GetProperty("ba:itemname_" + own);
            double markup = it.GetProperty("market").GetDouble() / it.GetProperty("wholesale").GetDouble();
            cheapest = Math.Min(cheapest, markup);
            dearest = Math.Max(dearest, markup);
        }
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            Check(!taken.Contains(g.Id), "goods: no item of the game's is named " + g.Id + " (of " + taken.Count + "), so its prefab and picture are nobody else's");
            double markup = GoodsRules.Markup(g) / 1000.0;
            Check(markup >= cheapest && markup <= dearest, "goods: " + g.Id + " sells at " + markup + " times its wholesale price, within the game's own for such goods (" + cheapest.ToString("0.00")
                  + " to " + dearest.ToString("0.00") + ")");
            Check(items.TryGetProperty(GoodsCatalogue.StandIn(g), out JsonElement stand) && (stand.GetProperty("type").GetInt32() & 2) != 0 && items.TryGetProperty(GoodsCatalogue.DonorOf(g.Kind), out _),
                "goods: the good " + g.Id + " stands in for and the one it takes its ways from are retail goods of the game's");
            foreach (GoodSale sale in g.Sold)
            {
                Check(types.TryGetProperty(sale.Type, out JsonElement type) && type.GetProperty("player").GetBoolean() && !type.GetProperty("products").TryGetProperty(g.Item, out _)
                      && type.GetProperty("products").EnumerateObject().Any(p => p.Value.GetDouble() >= 1.0), "goods: " + sale.Type + " is a kind of shop the player can open, with main goods of its own beside " + g.Id);
            }
            bool imported = importers.EnumerateObject().Any(i => i.Value.EnumerateArray().Any(n => n.GetString() == GoodsCatalogue.DonorOf(g.Kind)));
            Check(imported, "goods: an importer brings " + g.Id + ", the one that brings " + GoodsCatalogue.DonorOf(g.Kind));
            Check(GoodsCatalogue.Shelves.Any(plan => plan.Rows.Any(r => r.Kind == g.Kind)), "goods: a shelf of the game's shows " + g.Id);
        }
        Check(types.GetProperty(GoodsCatalogue.Gym).GetProperty("products").GetProperty("ba:itemname_energydrink").GetDouble() >= 1.0, "goods: the gym's energy drink is the game's own, one of its main goods");
        GoodsMain(types);
        foreach (ShelfPlan plan in GoodsCatalogue.Shelves)
        {
            string name = "ba:itemname_" + plan.Item;
            bool known = items.TryGetProperty(name, out JsonElement it) && (it.GetProperty("type").GetInt32() & 0x40) != 0;
            var shows = known ? new HashSet<string>(it.GetProperty("shows").EnumerateArray().Select(s => s.GetString())) : new HashSet<string>();
            Check(known && plan.Prefab.ToLowerInvariant() == plan.Item && plan.Rows.Length > 0 && plan.Rows.Select(r => r.Kind).Distinct().Count() == plan.Rows.Length
                  && plan.Rows.All(r => r.Places >= 8 && r.Places <= 60 && shows.Contains("ba:itemname_" + r.Container.ToLowerInvariant())),
                "goods: the " + plan.Prefab + " is a shelf of the game's, and each kind of good takes the places of one it shows already");
        }
        Check(GoodsCatalogue.Shelves.Count(p => p.BothSides) == 1 && GoodsCatalogue.Shelves[0].Item == "roundedshelf" && GoodsCatalogue.Shelves[0].BothSides,
            "goods: only the rounded shelf is walked along on both sides");
        // What a customer leaves in a shop when a district wants everything whole: the sum the game makes of each good's price, ratio and impact.
        double florist = GoodsTill(types, items, GoodsCatalogue.Florist, false), flowers = GoodsTill(types, items, GoodsCatalogue.Florist, true);
        double gym = GoodsTill(types, items, GoodsCatalogue.Gym, false), gymGoods = GoodsTill(types, items, GoodsCatalogue.Gym, true);
        double gifts = GoodsTill(types, items, GoodsCatalogue.GiftShop, false), giftFlowers = GoodsTill(types, items, GoodsCatalogue.GiftShop, true);
        double market = GoodsTill(types, items, GoodsCatalogue.Supermarket, false), marketGoods = GoodsTill(types, items, GoodsCatalogue.Supermarket, true);
        Check(flowers >= florist && flowers <= 3 * florist, "goods: every new flower on the shelves at least doubles what a florist's customer leaves, and at most makes it four times as much (" + florist.ToString("0")
              + " and " + flowers.ToString("0") + ")");
        Check(gymGoods >= 0.5 * gym && gymGoods <= 1.5 * gym, "goods: the gym's goods add from half to one and a half times what its customer leaves (" + gym.ToString("0") + " and " + gymGoods.ToString("0") + ")");
        Check(giftFlowers <= 0.5 * gifts && marketGoods <= 0.5 * market, "goods: in a gift shop and a supermarket they are a side line (" + gifts.ToString("0") + " and " + giftFlowers.ToString("0") + ", "
              + market.ToString("0") + " and " + marketGoods.ToString("0") + ")");
    }

    // Dollars a customer of a kind of shop leaves where everything it sells is wanted whole: its own goods, or the new ones.
    private static double GoodsTill(JsonElement types, JsonElement items, string type, bool news)
    {
        double sum = 0;
        if (news)
        {
            foreach (GoodDef g in GoodsCatalogue.All)
            {
                sum += g.MarketCents / 100.0 * g.Ratio / 1000.0 * GoodsCatalogue.ImpactIn(g, type) / 1000.0;
            }
            return sum;
        }
        foreach (JsonProperty p in types.GetProperty(type).GetProperty("products").EnumerateObject())
        {
            if (items.TryGetProperty(p.Name, out JsonElement it))
            {
                sum += it.GetProperty("market").GetDouble() * it.GetProperty("ratio").GetDouble() * p.Value.GetDouble();
            }
        }
        return sum;
    }

    // The game sends a shop customers only while it has one of its kind's main goods to sell (BusinessHelper.IsThereAtLeastOnePrimaryProduct). Each kind's set from the game's own
    // data, with the goods that count in it, and taken out again.
    private static void GoodsMain(JsonElement types)
    {
        foreach (string kind in new[] { GoodsCatalogue.Florist, GoodsCatalogue.GiftShop, GoodsCatalogue.Gym, GoodsCatalogue.Supermarket })
        {
            List<string> own = types.GetProperty(kind).GetProperty("products").EnumerateObject().Where(p => p.Value.GetDouble() >= 1.0).Select(p => p.Name).ToList();
            List<string> goods = GoodsCatalogue.All.Where(g => GoodsCatalogue.MainIn(g, kind)).Select(g => g.Item).ToList();
            var main = new HashSet<string>(own);
            main.UnionWith(goods);
            if (kind == GoodsCatalogue.Florist)
            {
                Check(goods.Count == 14 && GoodsCatalogue.All.Where(g => g.Kind == GoodKind.Flower).All(g => new[] { g.Item }.Any(main.Contains)), "goods: a florist that shows any one of the fourteen flowers and nothing else has customers");
                Check(goods.All(f => GoodsRules.ByGoodsAlone(new List<string> { "ba:itemname_paperbag", f }, main) && !GoodsRules.ByGoodsAlone(new List<string> { f, own[0] }, main))
                      && !GoodsRules.ByGoodsAlone(null, main) && !GoodsRules.ByGoodsAlone(new List<string>(), main) && !GoodsRules.ByGoodsAlone(new List<string> { "ba:itemname_paperbag", null }, main)
                      && !GoodsRules.ByGoodsAlone(new List<string>(own), main), "goods: the customers of the day are drawn again for a florist open by the new flowers alone, and for no other");
                Check(main.First() == own[0], "goods: the first of its main goods, which the game's help points to, stays the game's own");
                Check(RealLifeOverhaul.Economy.Brands.BrandRules.Stock(own.Count, own.Count) == 100 && RealLifeOverhaul.Economy.Brands.BrandRules.Stock(main.Count, own.Count) == 100
                      && RealLifeOverhaul.Economy.Brands.BrandRules.Stock(1, own.Count) == 100 / own.Count && RealLifeOverhaul.Economy.Brands.BrandRules.Stock(0, own.Count) == 0 && RealLifeOverhaul.Economy.Brands.BrandRules.Stock(0, 0) == 100,
                    "goods: a florist with the game's flowers counts as well stocked as it did, and so does one with as many of the new ones");
            }
            else
            {
                Check(goods.Count == 0 && own.Count > 0, "goods: " + kind + " is opened by the game's own main goods");
            }
            main.RemoveWhere(GoodsCatalogue.Is);
            Check(main.SetEquals(own), "goods: without the goods " + kind + "'s main goods are the game's own again (" + own.Count + ")");
        }
    }

    // Years of every length a save can have: the two holidays, their run-up, and no day's sales out of bounds.
    private static void GoodsYear()
    {
        foreach (int year in GoodsYears)
        {
            int valentine = GoodsRules.HolidayDay(GoodsRules.ValentineDay, year), mothers = GoodsRules.HolidayDay(GoodsRules.MothersDay, year), run = GoodsRules.RunUp(year);
            string days = "goods: in a year of " + year + " days ";
            Check(valentine >= 1 && valentine < mothers - run && mothers <= year && run >= GoodsRules.RunUpLeast && run < valentine,
                days + "Valentine's Day (" + valentine + ") comes well before Mother's Day (" + mothers + "), each with " + run + " days of run-up within the year");
            Check(CalendarRules.Season(valentine, year) == CalendarRules.Winter && CalendarRules.Season(mothers, year) == CalendarRules.Spring, days + "the first holiday is in winter and the second in spring");
            foreach (int holiday in new[] { valentine, mothers })
            {
                bool rising = true;
                int last = 0;
                for (int d = holiday - run; d <= holiday; d++)
                {
                    int rise = GoodsRules.Rise(d, holiday, year);
                    rising &= rise > last;
                    last = rise;
                }
                Check(rising && last == GoodsRules.Thousand && GoodsRules.Rise(holiday + 1, holiday, year) == 0 && GoodsRules.Rise(holiday - run - 1, holiday, year) == 0,
                    days + "the sales climb day by day to the holiday on day " + holiday + " and are over the day after it");
            }
            bool bounds = true, ordinary = true;
            int holidays = 0;
            for (int d = 1; d <= year; d++)
            {
                int season = CalendarRules.Season(d, year), on = GoodsRules.HolidayOn(d, year);
                holidays += on != 0 ? 1 : 0;
                foreach (GoodDef g in GoodsCatalogue.All)
                {
                    int f = GoodsRules.Factor(g, season, d, year);
                    bounds &= f >= GoodsRules.RatioLeast && f <= GoodsRules.RatioMost && Math.Abs(GoodsRules.Ratio(g, season, d, year) - g.Ratio / 1000f * f / 1000f) < 1e-5f;
                    ordinary &= on != 0 || f == g.Seasons[season];
                }
            }
            Check(bounds && ordinary && holidays == 2 * (run + 1), days + "every good's sales are its season's but for the " + holidays + " days of the holidays, and never out of bounds");
            GoodDef rose = GoodsCatalogue.ById("rosered"), lily = GoodsCatalogue.ById("lilywhite"), sun = GoodsCatalogue.ById("sunflower"), shake = GoodsCatalogue.ById("proteinshake");
            Check(GoodsRules.Factor(rose, CalendarRules.Winter, valentine, year) == 2300 && GoodsRules.Factor(lily, CalendarRules.Spring, mothers, year) == Math.Min(GoodsRules.RatioMost, 1400 * 1800 / 1000)
                  && GoodsRules.Factor(sun, CalendarRules.Summer, mothers + 5 * run, year) == 1400 && GoodsRules.Factor(shake, CalendarRules.Winter, valentine, year) == 1300,
                days + "red roses sell most on Valentine's Day, white lilies on Mother's Day, sunflowers in summer, and a shake knows no holiday");
        }
        Check(GoodsRules.HolidayOn(GoodsRules.ValentineDay, 365) == 1 && GoodsRules.HolidayOn(GoodsRules.MothersDay, 365) == 2 && GoodsRules.HolidayOn(200, 365) == 0 && GoodsRules.HolidayOn(1, 365) == 0,
            "goods: Valentine's Day, Mother's Day and an ordinary day are told apart");
        Check(GoodsRules.Factor(GoodsCatalogue.All[0], -1, 200, 365) == 1000 && GoodsRules.Factor(GoodsCatalogue.All[0], 9, 200, 365) == 1000 && GoodsRules.HolidayDay(45, 0) == 1 && GoodsRules.RunUp(0) == 2,
            "goods: a season or a year that is none does no harm");
    }

    // The rivals' ranges: few shops a good, the same ones every time, and a district that still wants the good when the player sells it too.
    private static void GoodsRivals()
    {
        bool sums = true;
        foreach (int cents in new[] { 320, 550, 900, 1400, 2000, 2500, 2800, 3400, 4000, 4200, 5600, 12000 })
        {
            int own = (int)Math.Min(7.0, Math.Ceiling(Math.Sqrt(1300.0 / (cents / 100.0))));   // the game's sum (Item.GetOptimalProviders)
            sums &= GoodsRules.Providers(cents) == own;
        }
        Check(sums && GoodsRules.Providers(0) == 7, "goods: a good is made for as many shops of a district as the game's own sum says");
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            int providers = GoodsRules.Providers(g.MarketCents), cap = GoodsRules.RivalCap(g);
            double left = 100.0 - (cap + 1) * 100.0 / providers;
            Check(cap >= 1 && left >= 40.0 && left <= 75.0, "goods: with " + cap + " rival shops and the player's own selling " + g.Id + ", its district still wants " + left.ToString("0") + " in a hundred");
        }
        var random = new Random(52);
        var picked = new List<int>();
        var again = new List<int>();
        bool few = true, same = true, kept = true;
        int most = 0, shopsWith = 0;
        for (int district = 0; district < 60; district++)
        {
            var shops = new List<string>();
            int count = district % 9;
            for (int s = 0; s < count; s++)
            {
                shops.Add(GoodsRules.Key("Street " + random.Next(40), 1 + random.Next(200)));
            }
            shops = shops.Distinct().ToList();
            var range = new int[shops.Count];
            foreach (GoodDef g in GoodsCatalogue.All)
            {
                int cap = GoodsRules.RivalCap(g);
                GoodsRules.Choose(shops, g.Id, cap, picked);
                few &= picked.Count == Math.Min(cap, shops.Count) && picked.Distinct().Count() == picked.Count && picked.All(i => i >= 0 && i < shops.Count);
                var names = new HashSet<string>(picked.Select(i => shops[i]));
                var other = new List<string>(shops);
                other.Reverse();
                GoodsRules.Choose(other, g.Id, cap, again);
                same &= names.SetEquals(again.Select(i => other[i]));
                // A neighbour that did not stock it closes: those that did still do.
                string gone = shops.FirstOrDefault(s => !names.Contains(s));
                if (gone != null)
                {
                    other.Remove(gone);
                    GoodsRules.Choose(other, g.Id, cap, again);
                    kept &= names.SetEquals(again.Select(i => other[i]));
                }
                foreach (int i in picked)
                {
                    range[i]++;
                }
            }
            most = shops.Count >= 4 ? Math.Max(most, range.Max()) : most;
            shopsWith += range.Count(n => n > 0);
        }
        Check(few, "goods: a district's rivals that stock a good are as many as the rules allow, or all there are");
        Check(same, "goods: the same rivals stock a good whatever order the shops are read in");
        Check(kept, "goods: a rival keeps its range when a neighbour that did not stock the good closes");
        Check(most < GoodsCatalogue.All.Length && shopsWith > 100, "goods: no rival of a busy district stocks every good (" + most + " at most), and most stock some (" + shopsWith + " shops)");
        Check(GoodsRules.Hash("a", "b") == GoodsRules.Hash("a", "b") && GoodsRules.Hash("a", "b") != GoodsRules.Hash("b", "a") && GoodsRules.Hash("ab", "c") != GoodsRules.Hash("a", "bc")
              && GoodsRules.Hash(null, null) == GoodsRules.Hash(string.Empty, string.Empty) && GoodsRules.Key("Fifth Avenue", 12) == "Fifth Avenue~12" && GoodsRules.Key(null, 3) == "~3",
            "goods: a shop and a good give one number, the same on every machine");
    }

    // The day a good was last sold, by the game's own rule for a hype (three weeks without a seller in a district, then one): a save new to the goods, one that
    // trades on, and one that was played without them for a while and comes back.
    private static void GoodsLastSold()
    {
        const int weeks = 21;   // the game's own: NeighborhoodDemand, the days without a sale after which a good is new to a district
        Check(GoodsRules.LastSold(0, 0, 60) == 60 && GoodsRules.LastSold(-1, 55, 60) == 60, "goods: a good never sold in a district counts as sold until today");
        Check(GoodsRules.LastSold(60, 60, 60) == 60 && GoodsRules.LastSold(38, 60, 60) == 38, "goods: while the goods trade no day is moved, so a district that has had none for three weeks is new to them");
        bool quiet = true, kept = true;
        for (int away = 0; away <= 400; away += 7)
        {
            int left = 47, today = left + away;
            int[] sold = { left, left, left - 1, left - 10, left - 20, 0 };   // the last day each district had a seller, as the save has it; the last never had one
            for (int d = 0; d < sold.Length; d++)
            {
                int now = GoodsRules.LastSold(sold[d], sold.Max(), today);
                quiet &= now + weeks > today && now <= today;
                kept &= sold[d] <= 0 ? now == today : today - now == left - sold[d];
            }
            kept &= GoodsRules.LastSold(left - 25, left, today) + weeks <= today;   // one that had had no seller for 25 days is still new to its district
        }
        Check(quiet, "goods: a save that was played without them, for a week or a year, makes no hype of every good in every district in the night after");
        Check(kept, "goods: and each district keeps the days it had gone without a good");
    }

    // What the rivals' shops earn with the goods, over days at every speed of the game and on slow and fast PCs. After midnight the game prices the city's shops and then values
    // the rivals', ten of each a frame; its skip of time runs 150 game minutes a second at the most and counts a frame as a fifteenth of a second at the most. The goods' part
    // goes on the day just written, once, and the pass that takes the day's costs off it (from one o'clock, looked at once a second, as the suppliers' is) finds it whole.
    private static void GoodsEarnDays()
    {
        const int priced = 560, valued = 260, withGoods = 70, aFrame = 10, aSlice = 6, ranges = 30, first = 5, last = 12;
        bool once = true, before = true, own = true, all = true, held = true, late = false;
        int given = 0;
        foreach (double speed in new[] { 1.0, 12.0, 150.0, 10080.0 })   // game minutes a second: play, play at a faster pace, the player's skip of time, and the console's week in a second
        {
            foreach (double pace in new[] { 120.0, 60.0, 30.0, 15.0, 8.0 })   // frames a second
            {
                var earn = new EarnDay();
                var entryOf = new int[withGoods];   // the day each shop's last entry is of
                var partOf = new int[withGoods];    // the day whose goods' part it got last
                int today = first, looked = first, costs = first, prices = 0, values = 0, rangesLeft = 0, at = 0, charged = 0;
                double minute = 600.0, look = 0.0, costsLook = 0.4, frame = 1.0 / pace;
                bool step = false;
                earn.Begin(today);
                while (today < last)
                {
                    minute += speed * Math.Min(frame, 1.0 / 15.0);
                    for (; minute >= 1440.0; minute -= 1440.0)
                    {
                        today++;
                        prices += priced;
                        values += valued;
                    }
                    int hour = (int)(minute / 60.0);
                    prices = Math.Max(0, prices - aFrame);
                    for (int n = 0; prices == 0 && values > 0 && n < aFrame; n++, values--)
                    {
                        int shop = (valued - values % valued) % valued;
                        if (shop % 3 == 0 && shop / 3 < withGoods)
                        {
                            entryOf[shop / 3] = today;
                        }
                    }
                    bool valuing = prices > 0 || values > 0;
                    if (rangesLeft > 0 && --rangesLeft == 0)
                    {
                        earn.Ready(today);
                    }
                    look += frame;
                    if (look >= 1.0 || earn.Waits(today, hour))
                    {
                        look = 0.0;
                        if (looked != today)
                        {
                            looked = today;
                            rangesLeft = ranges;
                        }
                        if (earn.Start(today, hour, valuing))
                        {
                            step = true;
                            at = 0;
                        }
                    }
                    for (int n = 0; step && n < aSlice; n++)
                    {
                        if (at >= withGoods || !earn.Goes(today, hour))
                        {
                            earn.Done();
                            step = false;
                            break;
                        }
                        once &= partOf[at] != today;
                        own &= entryOf[at] == today;
                        before &= costs < today;
                        partOf[at++] = today;
                        given++;
                    }
                    costsLook += frame;
                    if (costsLook >= 1.0)
                    {
                        costsLook = 0.0;
                        if (hour >= 1 && !valuing && !earn.Owed(today, hour) && costs < today)
                        {
                            costs = today;
                            charged++;
                            for (int s = 0; s < withGoods; s++)
                            {
                                all &= partOf[s] == today || speed > 150.0;
                            }
                        }
                        late |= hour >= EarnDay.ToHour && !valuing && costs < today;
                    }
                }
                held &= charged == last - first - 1 || speed > 150.0;
            }
        }
        Check(given >= withGoods * (last - first - 1) * 15 && once && own, "goods: a rival's shop gets what it earned with them once a day, on the day the game has just written (" + given + " shop days)");
        Check(before, "goods: never after the suppliers and the deliveries have taken their costs off that day");
        Check(all, "goods: in play and in the game's skip of time, on a slow PC as on a fast one, every shop has it every day");
        Check(held && !late, "goods: the costs are still taken every day, and nothing keeps them waiting past the evening");
        var loaded = new EarnDay();
        loaded.Begin(30);
        loaded.Ready(30);
        Check(!loaded.Owed(30, 0) && !loaded.Start(30, 0, false) && loaded.Owed(31, 0) && !loaded.Start(31, 2, false), "goods: a load gives nothing for the day it is in, which the game does not value again either");
        loaded.Ready(31);
        Check(!loaded.Start(31, 2, true) && loaded.Start(31, 2, false) && !loaded.Start(31, 2, false) && loaded.Goes(31, 2) && !loaded.Goes(32, 0) && !loaded.Goes(31, EarnDay.ToHour), "goods: the pass begins once a day, when the game is done, and stops with its day");
        loaded.Done();
        Check(!loaded.Owed(31, 2) && loaded.Owed(32, 0) && !loaded.Owed(32, EarnDay.ToHour), "goods: and the next day is owed again, up to its morning");
    }

    // The shelves the player buys from by hand, on made-up rooms: every good a shelf of its own, nothing the place sold gone from it.
    private static void GoodsShelves()
    {
        const int every = ~0, flower = 1 << (int)GoodKind.Flower, drink = 1 << (int)GoodKind.Drink;
        GoodDef[] all = GoodsCatalogue.All;
        var sells = new List<string>();
        var shows = new List<int>();
        for (int g = 0; g < 33; g++)
        {
            string good = g == 5 ? "ba:itemname_cheapflower" : g == 6 ? "ba:itemname_expensiveflower" : g == 7 ? "ba:itemname_energydrink" : "ba:itemname_good" + g;
            sells.Add(good);
            sells.Add(good);
            shows.Add(every);
            shows.Add(every);
        }
        var into = new List<int>();
        GoodsRules.Stands(sells, shows, all, into);
        Check(into.Count == all.Length && into.All(i => i >= 0) && into.Distinct().Count() == all.Length, "goods: a wholesale store with two pallets of each of its goods has a pallet for every new one");
        Check(GoodsNothingGone(sells, into), "goods: and still sells everything it sold, from the other pallet");
        Check(sells[into[0]] == "ba:itemname_expensiveflower" && sells[into[GoodsCatalogue.IndexOf(GoodsCatalogue.ById("lilyorange"))]] == "ba:itemname_cheapflower"
              && sells[into[GoodsCatalogue.IndexOf(GoodsCatalogue.ById("proteinshake"))]] == "ba:itemname_energydrink", "goods: a good takes a spare pallet of the game's good it is most like first");
        var second = new List<int>();
        GoodsRules.Stands(sells, shows, all, second);
        Check(into.SequenceEqual(second), "goods: the same room gives its shelves the same goods every time");
        // A shop with one shelf of each good has none to spare; a gym's fridges show a drink and nothing else.
        GoodsRules.Stands(new[] { "a", "b", "c" }, new[] { every, every, every }, all, into);
        Check(into.All(i => i < 0), "goods: a room with one shelf of each good keeps them all");
        GoodsRules.Stands(new[] { "ba:itemname_sodacan", "ba:itemname_sodacan", "ba:itemname_energydrink", "ba:itemname_energydrink" }, new[] { drink, drink, drink, drink }, all, into);
        Check(into.Count(i => i >= 0) == 1 && into[GoodsCatalogue.IndexOf(GoodsCatalogue.ById("proteinshake"))] == 2, "goods: a gym's drinks fridges have a place for the shake alone, and the soda keeps both of its own");
        GoodsRules.Stands(new[] { "ba:itemname_cheapflower", "ba:itemname_cheapflower", "ba:itemname_cheapflower" }, new[] { flower, flower, flower }, all, into);
        Check(into.Count(i => i >= 0) == 2, "goods: of three stands of one flower two are given away and one stays");
        GoodsRules.Stands(new string[0], new int[0], all, into);
        GoodsRules.Stands(sells, shows, new GoodDef[] { null, all[3] }, second);
        Check(into.Count == all.Length && into.All(i => i < 0) && second[0] == -1 && second[1] >= 0, "goods: an empty room and a missing good do no harm");
        var random = new Random(52);
        bool whole = true, own = true;
        for (int room = 0; room < 400; room++)
        {
            sells.Clear();
            shows.Clear();
            int shelves = random.Next(40), kinds = 1 + random.Next(12);
            for (int s = 0; s < shelves; s++)
            {
                sells.Add("good" + random.Next(kinds));
                shows.Add(random.Next(16));
            }
            GoodsRules.Stands(sells, shows, all, into);
            whole &= GoodsNothingGone(sells, into);
            own &= into.Where(i => i >= 0).Distinct().Count() == into.Count(i => i >= 0);
            for (int g = 0; g < into.Count; g++)
            {
                own &= into[g] < 0 || (shows[into[g]] & (1 << (int)all[g].Kind)) != 0;
            }
        }
        Check(whole && own, "goods: in four hundred rooms of every size nothing sold before is gone, no shelf is given twice, and every shelf can show its good");
    }

    // True while everything a room sold is still on a shelf that was not given to a good.
    private static bool GoodsNothingGone(List<string> sells, List<int> given)
    {
        var kept = new HashSet<string>();
        for (int i = 0; i < sells.Count; i++)
        {
            if (!given.Contains(i))
            {
                kept.Add(sells[i]);
            }
        }
        return sells.All(kept.Contains);
    }

    // The same on the rooms the game ships, where it is installed: each wholesale store has a pallet for every good.
    private static void GoodsRooms()
    {
        string root = System.IO.Path.Combine(DesignGameFiles, "BusinessLayouts");
        if (!Directory.Exists(root))
        {
            Console.WriteLine("  (the game is not installed at " + DesignGameFiles + ": its rooms are not tried here)");
            return;
        }
        var into = new List<int>();
        var sells = new List<string>();
        var shows = new List<int>();
        foreach (string folder in new[] { "WholesaleStore", "Florist", "GiftShop", "Gym", "Supermarket" })
        {
            string type = "ba:businesstype_" + folder.ToLowerInvariant(), path = System.IO.Path.Combine(root, folder);
            bool hall = folder == "WholesaleStore";
            GoodDef[] goods = GoodsCatalogue.All.Where(g => hall || GoodsCatalogue.ImpactIn(g, type) > 0).ToArray();
            int rooms = 0, with = 0, most = 0;
            bool whole = true, every = true;
            foreach (string file in Directory.Exists(path) ? Directory.GetFiles(path, "*.json", SearchOption.AllDirectories) : new string[0])
            {
                sells.Clear();
                shows.Clear();
                if (!GoodsRoomShelves(file, hall, sells, shows))
                {
                    continue;
                }
                rooms++;
                GoodsRules.Stands(sells, shows, goods, into);
                int given = into.Count(i => i >= 0);
                with += given > 0 ? 1 : 0;
                most = Math.Max(most, given);
                every &= given == goods.Length;
                whole &= GoodsNothingGone(sells, into);
            }
            Check(rooms > 0 && whole && with > 0 && (!hall || every), "goods: of the game's " + rooms + " " + folder + " rooms " + with + " have shelves for the goods, up to " + most
                  + (hall ? ", every one a pallet for each" : string.Empty) + ", and all still sell what they sold");
        }
    }

    // A layout's shelves that sell something: what each sells and which kinds of good it can show.
    private static bool GoodsRoomShelves(string file, bool hall, List<string> sells, List<int> shows)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(file).TrimStart('\uFEFF'));
            foreach (JsonElement item in doc.RootElement.GetProperty("Items").EnumerateArray())
            {
                if (!item.TryGetProperty("playerItemPurchaserSettings", out JsonElement stock) || stock.ValueKind != JsonValueKind.Object
                    || !stock.TryGetProperty("enabled", out JsonElement on) || on.ValueKind != JsonValueKind.True
                    || !stock.TryGetProperty("itemName", out JsonElement good) || string.IsNullOrEmpty(good.GetString()))
                {
                    continue;
                }
                string shelf = item.GetProperty("itemName").GetString() ?? string.Empty;
                ShelfPlan plan = GoodsCatalogue.Shelves.FirstOrDefault(p => "ba:itemname_" + p.Item == shelf);
                int kinds = plan != null ? plan.Rows.Aggregate(0, (k, r) => k | (1 << (int)r.Kind)) : 0;
                bool box = stock.TryGetProperty("itemQuantity", out JsonElement quantity) && quantity.GetInt32() > 1;
                if (hall ? box : kinds != 0)
                {
                    sells.Add(good.GetString());
                    shows.Add(hall ? ~0 : kinds);
                }
            }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // The save's line: every kind of row there and back, names that hold the line's own marks, and lines that are broken or from later.
    private static void GoodsSaveLine()
    {
        var rows = new List<GoodsRow>();
        var random = new Random(7);
        foreach (GoodsRowKind kind in Enum.GetValues(typeof(GoodsRowKind)))
        {
            for (int n = 0; n < 4; n++)
            {
                var row = new GoodsRow { Kind = kind };
                if (kind != GoodsRowKind.Hands)
                {
                    row.Street = n == 0 ? "Fifth Avenue" : n == 1 ? "50% | of\na \"street\", 7:3" : n == 2 ? string.Empty : "Rua S\u00E3o Jo\u00E3o ~ \u82CF\u5DDE\u8857";
                    row.Number = kind == GoodsRowKind.Manual || kind == GoodsRowKind.Originals ? 0 : 1 + n * 111;
                    row.Day = GoodsLine.Dated(kind) ? 40 + n : 0;
                    row.Extra = !GoodsLine.Named(kind) ? string.Empty : n == 1 ? "A|B%7C" : kind == GoodsRowKind.Bags ? "0+fq3ue0OWJHKUuoBWKQ==" : "Main Street";
                }
                for (int c = 0; c < (kind == GoodsRowKind.Hands ? 1 : 1 + n * 3); c++)
                {
                    var cell = new GoodsCell { Id = GoodsCatalogue.All[random.Next(GoodsCatalogue.All.Length)].Id };
                    if (kind != GoodsRowKind.Hands)
                    {
                        cell.Index = random.Next(300);
                        cell.Entry = GoodsLine.Paired(kind) ? random.Next(5000) : 0;
                        cell.Price = GoodsLine.Priced(kind) ? (float)(random.NextDouble() * 99.0) : 0f;
                    }
                    row.Cells.Add(cell);
                }
                rows.Add(row);
            }
        }
        string line = GoodsLine.Write(417, rows);
        var back = new List<GoodsRow>();
        Check(GoodsLine.Read(line, out int day, back) && day == 417 && back.Count == rows.Count, "goods: the save's line gives back its day and every row (" + back.Count + " of " + rows.Count + ")");
        foreach (GoodsRowKind kind in Enum.GetValues(typeof(GoodsRowKind)))
        {
            bool same = back.Count == rows.Count;
            for (int r = 0; same && r < rows.Count; r++)
            {
                same &= rows[r].Kind != kind || GoodsSameRow(rows[r], back[r]);
            }
            Check(same, "goods: a row of " + kind + " comes back as it was written, whatever its street is called");
        }
        Check(GoodsLine.Write(417, back) == line, "goods: what was read is written again letter for letter");
        Check(line.StartsWith(GoodsLine.Version + "|417\n", StringComparison.Ordinal) && GoodsLine.Key == "reallife:goods" && GoodsLine.MarketKey == "reallife:goods_market",
            "goods: the line carries its version, under the mod's own keys");
        string letters = string.Concat(rows.Where((r, i) => i % 4 == 0).Select(r => GoodsLine.Write(1, new[] { r }).Split('\n')[1][0]));
        Check(letters == "APKSUHXFRLMOB", "goods: each kind of row keeps its letter for good (" + letters + ")");
        Check(GoodsLine.InVehicle == 1 && GoodsLine.InDriversVehicle == 2 && GoodsLine.InHands == 3, "goods: and so does what a bag without a place lies in");
        foreach (string broken in new[] { null, string.Empty, "x", "1", "|", "0|5", "-1|5", "x|5", "1|x", "{}" })
        {
            Check(!GoodsLine.Read(broken, out int none, back) && none == 0 && back.Count == 0, "goods: a line that is none (" + (broken ?? "nothing") + ") gives nothing");
        }
        Check(GoodsLine.Read("1|9", out day, back) && day == 9 && back.Count == 0, "goods: a line without rows is a day and nothing more");
        const string mixed = "3|88|later\nA|Main|5|0:rosered,x:rosered,7,-1:daisy,4:,9:daisy\nZ|what|a|later|version|adds\nA|Main|five|1:daisy\nA\nAA|Main|5|1:daisy\n"
                             + "P|Main|5|0:rosered:12.5,1:daisy:cheap,2:daisy:NaN\nS|Main|5|80|2:0:lavender,3:lavender\nS|Main|5|noon|2:0:lavender\nH|\nH|shaker\n\nU|Main|5|";
        Check(GoodsLine.Read(mixed, out day, back) && day == 88 && back.Count == 4 && back[0].Cells.Count == 2 && back[0].Cells[1].Index == 9 && back[1].Cells.Count == 1 && back[1].Cells[0].Price == 12.5f
              && back[2].Cells.Count == 1 && back[2].Day == 80 && back[3].Kind == GoodsRowKind.Hands && back[3].Cells[0].Id == "shaker",
            "goods: a broken cell, a broken row and a later version's row are passed over, the rest is read");
        const string bags = "1|12\nB||1|0+fq3ue0OWJHKUuoBWKQ==|0:0:rosered,0:x:daisy,2:1:shaker\nB|Main|5|piece|0:-1:daisy\nB||1|0:0:rosered\nB||3||1:4:proteinbar";
        Check(GoodsLine.Read(bags, out day, back) && back.Count == 2 && back[0].Kind == GoodsRowKind.Bags && back[0].Street.Length == 0 && back[0].Number == GoodsLine.InVehicle && back[0].Extra == "0+fq3ue0OWJHKUuoBWKQ=="
              && back[0].Cells.Count == 2 && back[0].Cells[1].Index == 2 && back[0].Cells[1].Entry == 1 && back[0].Cells[1].Id == "shaker" && back[1].Number == GoodsLine.InHands && back[1].Extra.Length == 0
              && back[1].Cells[0].Entry == 4,
            "goods: the rows of bags say whose car or shelf each lies in, and a broken one is passed over");
        Check(GoodsLine.Write(3, new[] { null, new GoodsRow { Kind = GoodsRowKind.Offered }, new GoodsRow { Kind = (GoodsRowKind)40 } }) == "1|3", "goods: a row without goods is not written");
        Check(GoodsLine.Place(3, 10) == 3 && GoodsLine.Place(10, 4) == 4 && GoodsLine.Place(-1, 4) == 4 && GoodsLine.Place(0, 0) == 0, "goods: an entry goes back to its place, or to the end of a shorter list");
    }

    private static bool GoodsSameRow(GoodsRow a, GoodsRow b)
    {
        bool same = a.Kind == b.Kind && a.Street == b.Street && a.Number == b.Number && a.Day == b.Day && a.Extra == b.Extra && a.Cells.Count == b.Cells.Count;
        for (int c = 0; same && c < a.Cells.Count; c++)
        {
            same &= a.Cells[c].Id == b.Cells[c].Id && a.Cells[c].Index == b.Cells[c].Index && a.Cells[c].Entry == b.Cells[c].Entry && a.Cells[c].Price == b.Cells[c].Price;
        }
        return same;
    }

    private sealed class GoodsNamed
    {
        public string Name;
    }

    // The journal of a save's step: whatever was taken out, renamed or dropped is back as it was, the same objects in the same places.
    private static void GoodsJournalChecks()
    {
        var random = new Random(19);
        bool whole = true, emptied = true;
        for (int round = 0; round < 60; round++)
        {
            var lists = new List<List<GoodsNamed>>();
            for (int l = 0; l < 5; l++)
            {
                lists.Add(Enumerable.Range(0, random.Next(12)).Select(i => new GoodsNamed { Name = "item" + i }).ToList());
            }
            var bag = new HashSet<string>(Enumerable.Range(0, 8).Select(i => "name" + i));
            List<List<GoodsNamed>> was = lists.Select(l => new List<GoodsNamed>(l)).ToList();
            List<List<string>> names = lists.Select(l => l.Select(x => x.Name).ToList()).ToList();
            var bagWas = new HashSet<string>(bag);
            var journal = new GoodsJournal();
            int steps = random.Next(40);
            for (int s = 0; s < steps; s++)
            {
                List<GoodsNamed> list = lists[random.Next(lists.Count)];
                int what = random.Next(3);
                if (what == 0 && list.Count > 0)
                {
                    journal.Take(list, random.Next(list.Count));
                }
                else if (what == 1 && list.Count > 0)
                {
                    GoodsNamed one = list[random.Next(list.Count)];
                    journal.Rename(one, (o, n) => ((GoodsNamed)o).Name = n, one.Name, "renamed" + s);
                }
                else
                {
                    journal.Drop(bag, "name" + random.Next(12));
                }
            }
            whole &= journal.PutBack() == 0 && bag.SetEquals(bagWas);
            emptied &= journal.Count == 0 && journal.PutBack() == 0;
            for (int l = 0; l < lists.Count; l++)
            {
                whole &= lists[l].SequenceEqual(was[l]) && lists[l].Select(x => x.Name).SequenceEqual(names[l]);
            }
        }
        Check(whole, "goods: after a save everything its step took out is back, the same objects in the same places with the same names");
        Check(emptied, "goods: a save's step is undone once and no more");
        var third = new GoodsJournal();
        var numbers = new ArrayList { 1, 2, 3 };
        third.Take(numbers, 1);
        third.Rename(numbers, (o, n) => { if (n == "was") { throw new InvalidOperationException(); } }, "was", "now");
        third.Take(numbers, 0);
        Check(!third.Drop(null, "x") && !third.Drop(new HashSet<string>(), "x") && third.Count == 3 && third.PutBack() == 1 && numbers.Count == 3 && (int)numbers[0] == 1 && (int)numbers[1] == 2,
            "goods: a step that cannot be undone is counted and passed over, the others are undone");
    }

    private const string GoodsPiece = "{\"id\":\"a\",\"itemName\":\"ba:itemname_roundedshelf\",\"position\":{\"x\":948.25,\"y\":2.18556941e-08},\"playerItemPurchaserSettings\":{\"enabled\":true,\"itemName\":STOCK,"
                                      + "\"itemQuantity\":1},\"worldSpaceTextValue\":TEXT,\"linkedItemName\":SHOWN}";

    private static string GoodsLayout(string stock, string text, string shown)
    {
        string Quoted(string value) => value == null ? "null" : "\"" + value + "\"";
        return "{\"Items\":[" + GoodsPiece.Replace("STOCK", Quoted(stock)).Replace("TEXT", Quoted(text)).Replace("SHOWN", Quoted(shown)) + "],\"LayoutName\":\"2026-12-20T10:00:00Z\"}";
    }

    // A blueprint's file as the game writes it: no shelf or sign of it names a good once it is saved, so a game without the mod can furnish a shop with it, and
    // a shop furnished where the goods trade has each of them back. On made-up pieces and on the game's own layouts with goods on their shelves.
    private static void GoodsBlueprintFiles()
    {
        bool shelf = true, sign = true, back = true, once = true;
        foreach (GoodDef good in GoodsCatalogue.All)
        {
            string stand = GoodsCatalogue.StandIn(good);
            string saved = GoodsBlueprint.Clean(GoodsLayout(good.Item, string.Empty, null));
            shelf &= GoodsSameJson(saved, GoodsLayout(stand, good.Item, null));
            sign &= GoodsSameJson(GoodsBlueprint.Clean(GoodsLayout(string.Empty, null, good.Item)), GoodsLayout(string.Empty, good.Item, stand));
            once &= GoodsBlueprint.Clean(saved) == null;
            back &= GoodsBlueprint.Back(good.Item, stand, 0) == good.Item && GoodsBlueprint.Back(good.Item, stand, 3) == null && GoodsBlueprint.Back(good.Item, "ba:itemname_book", 0) == null
                    && GoodsBlueprint.Back(good.Item, null, 0) == null && GoodsBlueprint.Back(stand, stand, 0) == null && GoodsBlueprint.Back("Help wanted", stand, 0) == null;
        }
        Check(shelf, "goods: a blueprint's shelf names the game's good each good stands in for, with the good's own name beside it, and nothing else of the file changes");
        Check(sign, "goods: and so does its sign");
        Check(once, "goods: a blueprint cleaned once is not written again");
        Check(back, "goods: a shop furnished from it has each good back, and a shelf that was set to something else or stocked since keeps what it has");
        Check(GoodsBlueprint.Clean(null) == null && GoodsBlueprint.Clean(string.Empty) == null && GoodsBlueprint.Clean("{}{") == null && GoodsBlueprint.Clean(GoodsLayout("ba:itemname_cheapflower", "Help wanted", null)) == null
              && GoodsBlueprint.Clean(GoodsLayout("ba:itemname_cheapflower", "reallife_unknown", null)) == null, "goods: a blueprint without goods is left as the game wrote it");
        Check(GoodsSameJson(GoodsBlueprint.Clean(GoodsLayout("ba:itemname_book", "reallife_rosered", null)), GoodsLayout("ba:itemname_book", string.Empty, null))
              && GoodsSameJson(GoodsBlueprint.Clean(GoodsLayout("reallife_daisy", "reallife_rosered", null)), GoodsLayout("ba:itemname_cheapflower", "reallife_daisy", null))
              && GoodsSameJson(GoodsBlueprint.Clean(GoodsLayout("reallife_daisy", "Help wanted", null)), GoodsLayout("ba:itemname_cheapflower", "Help wanted", null)),
            "goods: the name beside a shelf follows what the shelf is set to, and a text of the player's own stays");

        string root = System.IO.Path.Combine(DesignGameFiles, "BusinessLayouts");
        int files = 0, named = 0;
        bool whole = true;
        foreach (string folder in new[] { "Florist", "GiftShop", "Gym", "Supermarket" })
        {
            string path = System.IO.Path.Combine(root, folder), type = "ba:businesstype_" + folder.ToLowerInvariant();
            GoodDef[] sold = GoodsCatalogue.All.Where(g => GoodsCatalogue.ImpactIn(g, type) > 0).ToArray();
            foreach (string file in Directory.Exists(path) ? Directory.GetFiles(path, "*.json", SearchOption.AllDirectories) : new string[0])
            {
                Newtonsoft.Json.Linq.JObject with = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(file)), without = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(file));
                int set = 0;
                for (int i = 0; i < with["Items"].Count(); i++)
                {
                    if (with["Items"][i]["playerItemPurchaserSettings"] is Newtonsoft.Json.Linq.JObject stock && !string.IsNullOrEmpty((string)stock["itemName"]) && i % 3 != 0)
                    {
                        GoodDef good = sold[set++ % sold.Length];
                        stock["itemName"] = good.Item;
                        without["Items"][i]["playerItemPurchaserSettings"]["itemName"] = GoodsCatalogue.StandIn(good);
                        without["Items"][i]["worldSpaceTextValue"] = good.Item;
                    }
                }
                string clean = GoodsBlueprint.Clean(with.ToString());
                whole &= set == 0 ? clean == null : GoodsSameJson(clean, without.ToString());
                files++;
                named += set;
            }
        }
        if (files == 0)
        {
            Console.WriteLine("  (the game is not installed at " + DesignGameFiles + ": its layouts are not tried here)");
            return;
        }
        Check(whole && named > 0, "goods: of the game's " + files + " layouts of the four shops, " + named + " shelves set to goods name the game's own once saved, and everything else is as it was");
    }

    // Two files that say the same to the game: the same fields in the same order, each number the same to the precision it keeps.
    private static bool GoodsSameJson(string a, string b)
    {
        if (a == null || b == null)
        {
            return false;
        }
        using JsonDocument x = JsonDocument.Parse(a), y = JsonDocument.Parse(b);
        return Same(x.RootElement, y.RootElement);

        static bool Same(JsonElement p, JsonElement q)
        {
            if (p.ValueKind != q.ValueKind)
            {
                return false;
            }
            switch (p.ValueKind)
            {
                case JsonValueKind.Object:
                    JsonProperty[] m = p.EnumerateObject().ToArray(), n = q.EnumerateObject().ToArray();
                    return m.Length == n.Length && m.Zip(n, (i, j) => i.Name == j.Name && Same(i.Value, j.Value)).All(s => s);
                case JsonValueKind.Array:
                    return p.GetArrayLength() == q.GetArrayLength() && p.EnumerateArray().Zip(q.EnumerateArray(), Same).All(s => s);
                case JsonValueKind.Number:
                    return (float)p.GetDouble() == (float)q.GetDouble();
                case JsonValueKind.String:
                    return p.GetString() == q.GetString();
                default:
                    return true;
            }
        }
    }

    private static void GoodsFiles()
    {
        string root = RepoRoot();
        string contents = System.IO.Path.Combine(root, "PropAssets", "contents", "reallife_props_2.json");
        var made = new Dictionary<string, int>(StringComparer.Ordinal);
        if (File.Exists(contents))
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(contents));
            foreach (JsonElement prop in doc.RootElement.GetProperty("props").EnumerateArray())
            {
                made[prop.GetProperty("id").GetString()] = prop.GetProperty("triangles").GetInt32();
            }
            Check(doc.RootElement.GetProperty("triangles").GetInt32() <= doc.RootElement.GetProperty("triangle_limit").GetInt32(), "goods: the second props bundle keeps its own limit of triangles");
        }
        string scriptFile = System.IO.Path.Combine(root, "PropAssets", "scripts", "goods_models.py"), script = File.Exists(scriptFile) ? File.ReadAllText(scriptFile) : string.Empty;
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            string folder = System.IO.Path.Combine(root, "PropAssets", "models", g.Prop), settings = System.IO.Path.Combine(folder, g.Prop + ".json");
            int budget = 0;
            if (File.Exists(settings))
            {
                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(settings));
                budget = doc.RootElement.GetProperty("budget").GetInt32();
            }
            Check(File.Exists(System.IO.Path.Combine(folder, g.Prop + ".glb")) && budget > 0 && budget <= 600 && made.TryGetValue(g.Prop, out int triangles) && triangles > 0 && triangles <= budget,
                "goods: " + g.Id + "'s model " + g.Prop + " is in PropAssets and in the second props bundle, within its " + budget + " triangles");
            Check(script.Contains("\"" + g.Prop + "\"") && File.Exists(System.IO.Path.Combine(root, "PropAssets", "previews", g.Prop + ".png")), "goods: " + g.Prop + " is made by the goods' script and has its render");
            string icon = System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Bundles", "goods_icons", g.Id + ".png");
            byte[] picture = File.Exists(icon) ? File.ReadAllBytes(icon) : new byte[0];
            Check(picture.Length > 1000 && picture.Length < 60000 && picture[1] == (byte)'P' && picture[2] == (byte)'N' && picture[19] == 128 && picture[23] == 128 && picture[25] == 6,
                "goods: " + g.Id + " has its picture, 128 by 128 with a clear ground (" + picture.Length / 1024 + " KB)");
        }
    }

    private static HashSet<string> GoodsMarks(string text)
    {
        var marks = new HashSet<string>(StringComparer.Ordinal);
        for (int at = text.IndexOf('{'); at >= 0; at = text.IndexOf('{', at + 1))
        {
            int end = text.IndexOf('}', at);
            if (end > at)
            {
                marks.Add(text.Substring(at, end - at + 1));
            }
        }
        return marks;
    }

    private static void GoodsTexts()
    {
        var languages = new Dictionary<string, Dictionary<string, string>>();
        foreach (string language in new[] { "en", "pt", "zh-cn" })
        {
            languages[language] = LoadWords(System.IO.Path.Combine(DesignLocales, language + ".json"));
        }
        Check(languages.Values.All(w => w != null), "goods: the three locales are where the checks look");
        if (languages.Values.Any(w => w == null))
        {
            return;
        }
        var notices = typeof(GoodsText).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()).ToList();
        var keys = new List<string>(notices)
        {
            "reallife_opt_tip_goods", "reallife_opt_sec_goods", "reallife_meta_title_goods", "reallife_guide_goods_about", "reallife_guide_goods",
            "reallife_contract_part_goods_items", "reallife_contract_part_goods_prefabs", "reallife_meta_report_goods"
        };
        keys.AddRange(GoodsCatalogue.All.Select(g => g.Item));
        Dictionary<string, string> en = languages["en"];
        foreach (string key in keys)
        {
            bool there = languages.Values.All(w => w.TryGetValue(key, out string t) && !string.IsNullOrWhiteSpace(t));
            Check(there, "goods: " + key + " is in en, pt and zh-cn");
            if (!there)
            {
                continue;
            }
            HashSet<string> marks = GoodsMarks(en[key]);
            Check(languages.Values.All(w => GoodsMarks(w[key]).SetEquals(marks)), "goods: " + key + " has the same " + marks.Count + " figures to fill in every language");
            Check(languages.Values.All(w => w[key].IndexOfAny(new[] { '!', '\uFF01', '\u2013', '\u2014' }) < 0), "goods: " + key + " has no dash and no exclamation mark");
            Check(key.StartsWith("reallife_guide_goods", StringComparison.Ordinal) || languages.Values.All(w => w[key].Length <= 240), "goods: " + key + " is at most 240 characters");
        }
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            Check(languages.Values.All(w => !w.TryGetValue(g.Item, out string name) || name.Length <= 28), "goods: the name of " + g.Id + " fits the game's lists");
        }
        foreach (KeyValuePair<string, Dictionary<string, string>> language in languages)
        {
            Check(GoodsCatalogue.All.Select(g => language.Value.TryGetValue(g.Item, out string name) ? name : g.Item).Distinct().Count() == GoodsCatalogue.All.Length,
                "goods: in " + language.Key + " no two goods share a name");
            string guide = language.Value.TryGetValue("reallife_guide_goods", out string page) ? page : string.Empty;
            // The game pays back what the player paid, and only for what is stored or carried (CompatibilityItemValidator): no wholesale price, and nothing for a full shelf.
            string last = guide.Substring(guide.LastIndexOf('\n') + 1);
            string wholesale = language.Key == "en" ? "wholesale price" : language.Key == "pt" ? "atacado" : "\u6279\u53d1\u4ef7";
            string shelf = language.Key == "en" ? "shelves" : language.Key == "pt" ? "prateleiras" : "\u8d27\u67b6";
            Check(last.Contains("<b>") && !last.Contains(wholesale) && last.Contains(shelf), "goods: the Guide in " + language.Key + " says to prepare a save first, and that stock on a shelf is not paid back");
            foreach (GoodDef g in GoodsCatalogue.All.Where(g => g.Kind != GoodKind.Flower))
            {
                Check(language.Value.TryGetValue(g.Item, out string name) && guide.Contains("<b>" + name + "</b>"), "goods: the Guide in " + language.Key + " calls " + g.Id + " what the game's lists call it");
            }
        }
        // Each figure the Guide's page and the notices name is filled by the feature.
        string entry = ModSource(@"Goods\GoodsGuide.cs");
        foreach (string mark in GoodsMarks(en.TryGetValue("reallife_guide_goods", out string english) ? english : string.Empty))
        {
            Check(entry.Contains(".Fact(\"" + mark.Trim('{', '}') + "\""), "goods: the Guide's " + mark + " is filled");
        }
        foreach (string key in notices)
        {
            foreach (string mark in GoodsMarks(en.TryGetValue(key, out string t) ? t : string.Empty))
            {
                Check(entry.Contains("\"" + mark.Trim('{', '}') + "\""), "goods: " + key + "'s " + mark + " is filled");
            }
        }
    }

    private static void GoodsWiring()
    {
        string[] parts =
        {
            "GoodsGame", "GoodsGame.Lists", "GoodsGame.Looks", "GoodsGame.Stands", "GoodsGame.Save", "GoodsGame.Load", "GoodsGame.Strip", "GoodsGame.Blueprints", "GoodsDirector", "GoodsLook",
            "GoodsShelf", "GoodsGuide", "GoodsGame.Earn", "GoodsGame.Main", "GoodsGame.Market"
        };
        var code = parts.ToDictionary(p => p, p => ModSource(@"Goods\" + p + ".cs").Replace("\r\n", "\n"));
        Check(code.Values.All(c => c.Length > 0) && code.Values.All(c => !c.Contains(" Update()") && !c.Contains(" LateUpdate()") && !c.Contains(" FixedUpdate()")), "goods: no part of them runs each frame");
        string game = code["GoodsGame"], lists = code["GoodsGame.Lists"], stands = code["GoodsGame.Stands"], saves = code["GoodsGame.Save"], loads = code["GoodsGame.Load"], director = code["GoodsDirector"];
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), settings = ModSource(@"Core\Settings.cs");

        Check(game.Contains("ItemsGetter.RegisterModItem(item)") && mod.Contains("Goods.GoodsGame.Start(context)") && !Block(game, "public static int Start(ModContext context)").Contains("Settings."),
            "goods: the items are made at the game's start whatever the option says, so a save that holds one finds it");
        Check(director.Contains("new WaitForSecondsRealtime(1f)") && Occurs(director, "DaySpread.Shared.Add(this,") == 4 && Block(director, "private void Queue()").Contains("DaySpread.Shared.Flush(this);"),
            "goods: a look once a second, and the day's work queued behind the turn of the day");
        Check(Occurs(director, "GoodsGame.WriteRatios(") == 2 && Occurs(director, "GoodsGame.ListsPlan(") == 1 && lists.Contains("private const int ListsAStep = 10;"), "goods: the shops' ranges are made ten places a step");

        Check(InOrder(Block(game, "public static void Withdraw()"), "type.businessProducts = pair.Value;", "ProductsWas.Clear();", "shelf.itemsThatCanShowcase = pair.Value;", "ShowcaseWas.Clear();",
                "Imported[i].Key.Remove(Imported[i].Value);", "Imported.Clear();", "ListsEnd();", "StandsEnd();", "WriteRatios(false, 1);"),
            "goods: with the option off every list of the game's the goods were put in is as it was");
        string importers = Block(game, "private static void Importers()");
        Check(importers.Contains("Import(settings.itemsAvailable, good.Item)") && importers.Contains("Import(every, good.Item)")
              && Block(game, "private static List<string> EveryImport(").Contains("GetItemsAvailable(SaveGameManager.Current, true)"),
            "goods: an importer that brings their like has them in both of its lists, the one for every product too");
        Check(Block(game, "private static void Types()").Contains("Math.Min(good.Sold[s].Impact, GoodsCatalogue.ImpactMost)"), "goods: no good is given the impact of a main good");
        string mains = code["GoodsGame.Main"];
        Check(InOrder(Block(mains, "public static void FlowersMain(GameInstance save)"), "_mainGoods != null || florist == null || BusinessLayoutSetHelper.loadingLayouts",
              "CompetitionHelper.GetItemNamesByLayoutSet(layout.Value);", "_mainGoods = florist.GetPrimaryProducts();", "_mainGoods.Add(Made[i].itemName);",
              "GoodsRules.ByGoodsAlone(reg.cachedAvailableProducts, _mainGoods)", "CustomerDraw.Redraw(reg);"),
            "goods: the flowers join the florist's main goods once the game has noted what its layouts sell, so no rival opens a shop for them, and a florist open by them alone gets the day's customers");
        Check(InOrder(Block(game, "public static void Apply(bool on)"), "Types();", "FlowersMainEnd();", "FlowersMain(save)") && Block(game, "public static void Withdraw()").Contains("FlowersMainEnd();")
              && Block(mains, "private static void FlowersMainEnd()").Contains("_mainGoods.RemoveWhere(IsGood);") && Block(director, "private bool DayStep()").Contains("GoodsGame.FlowersMain(save);")
              && !Block(game, "public static void Ready(GameInstance save)").Contains("FlowersMain"),
            "goods: they leave it with the option and with the city, so a new city is made from the game's own");
        Check(ModSource(@"Ui\BizMan\BizManScreen.Start.cs").Contains("bt.GetProductImpact(item) >= 1f") && ModSource(@"Economy\Brands\BrandsGame.Shops.cs").Contains("BrandRules.Stock(have, own)"),
            "goods: BizMan's start page and a brand's standards go by the game's own main goods");
        string market = code["GoodsGame.Market"], apply = Block(game, "public static void Apply(bool on)"), ready = Block(game, "public static void Ready(GameInstance save)");
        Check(InOrder(Block(market, "private static void Listed(bool on)"), "Made[i].isADemandedProduct = on;", "Made[i].BuildTagCache();", "Made[i].tagIndexes.Clear();")
              && InOrder(ready, "Strip(save, true)", "Listed(false);", "return;", "Listed(Settings.Goods);", "Types") && InOrder(apply, "bool was = _listed;", "Ready(save);", "Listed(on);", "if (!on)", "Entries(save);"),
            "goods: with the option off none of them is an item the market has a demand for or the interior designer offers, from before a city is built");
        Check(InOrder(apply, "if (!on)", "Withdraw();", "LeaveMarket(save)", "return;") && InOrder(Block(market, "private static void LeaveMarket(GameInstance save)"), "save == null || GoingPublic.IsGuest", "return;",
              "save.productMarketEntries.RemoveAt(e);", "save.marketEvents.RemoveAt(e);"), "goods: switched off, their entries and events leave the market, and a guest of a session leaves the host's market alone");
        Check(InOrder(apply, "if (was != on)", "DesignerList(on)") && InOrder(Block(market, "private static void DesignerList(bool on)"), "FurniturePanel();", "names.RemoveAll(IsGood);",
              "GameContract.DesignerFirstOpen.Field.SetValue(panel, true);") && !Regex.IsMatch(string.Concat(code.Values), @"FindObjects?(OfType|ByType)|FindAnyObject|GameObject\.Find\(|SceneFinds\."),
            "goods: a switch in a city whose designer was open before is written into the designer's list, and nothing of the goods searches the scene");
        string allowed = Block(game, "public static bool Allowed()");
        Check(allowed.Contains("!GoingPublic.RefusesOtherMods") && allowed.Contains("GoingPublic.ModsAsHost") && Block(game, "private static void Entries(GameInstance save)").Contains("GoingPublic.IsGuest"),
            "goods: in a Going Public session they trade only where every machine has them, and a guest makes no market of its own");

        string plan = Block(lists, "public static void ListsPlan(GameInstance save)"), offer = Block(lists, "private static void Offer(");
        Check(plan.Contains("reg.RentedByPlayer || reg.AvailableForRent") && offer.Contains("address == null || reg.RentedByPlayer")
              && InOrder(offer, "TryGetItemsForAddress(address, out List<string> was)", "if (!mine && listed)", "return;"),
            "goods: no list is made for a place the player rents, or over one something else made");
        Check(lists.Contains("new List<string>(own)") && Block(lists, "private static void Unlist(").Contains("SetItemsForAddress(address, null)"), "goods: a place's list is a copy of the game's own range, and goes when the place goes");

        string earns = code["GoodsGame.Earn"], links = ModSource(@"Wiring\Wiring.GoodsLinks.cs"), wires = ModSource(@"Wiring\Wiring.cs");
        Check(Block(earns, "private static void Earn(BuildingRegistration reg, int day)").Contains("(reg.GetEstimatedWeeklyIncome(GoodsShelves(), day) - reg.GetEstimatedWeeklyIncome(NoShelves, day)) / 7f;")
              && Block(earns, "private static void Earn(BuildingRegistration reg, int day)").Contains("reg.dailyIncomes[reg.dailyIncomes.Count - 1] += a;")
              && Block(earns, "private static bool Valued(BuildingRegistration reg)").Contains("!reg.RentedByPlayer && !string.IsNullOrEmpty(reg.businessOwnerRivalId)") && earns.Contains("skipdailyvaluation"),
            "goods: a rival's shop earns with them by the game's own sum for its other products, and only where the game values the shop each day");
        Check(director.Contains("_earn.Start(save.Day, save.Hour, RivalBooks.Valuing)") && Block(director, "private bool EarnStep()").Contains("_earn.Goes(save.Day, save.Hour)") && Block(director, "private bool EarnStep()").Contains("_earn.Done();")
              && Block(director, "private bool ListsStep()").Contains("_earn.Ready(save.Day);") && Block(director, "private void Apply(GameInstance save, bool on)").Contains("_earn.Begin(save.Day);")
              && director.Contains("private bool Keeps => _on && !FrameGuard.Off && !GoingPublic.IsGuest;"),
            "goods: it is added behind the turn of the day, by the machine that keeps the rivals' books");
        Check(links.Contains("RivalBooks.Owed = () => GoodsDirector.Owes;") && links.Contains("RivalBooks.Owed = null;") && wires.Contains("GoodsLinks.Connect);") && wires.Contains("GoodsLinks.Disconnect);")
              && ModSource(@"Core\RivalBooks.cs").Contains("Valuing || (Owed != null && Owed())") && ModSource(@"Suppliers\SupplierGame.cs").Contains("public static bool Valuing => RivalBooks.Open;")
              && ModSource(@"Economy\Logistics\LogisticsGame.Spoil.cs").Contains("public static bool Valuing => RivalBooks.Open;"),
            "goods: the suppliers' and the deliveries' costs wait until it is in the day");

        string stand = Block(stands, "public static int Stand(BuildingManager manager)");
        Check(stand.Contains("reg.RentedByPlayer") && stand.Contains("shelf.playerItemPurchaserSettings = new PlayerItemPurchaserSettings {") && !stands.Contains("playerItemPurchaserSettings.itemName = "),
            "goods: a shelf that sells a good has settings of its own, so nothing of it can reach a save's records");
        Check(InOrder(Block(stands, "private static void StandsEnd()"), "shelf.playerItemPurchaserSettings = StandWas[i].Was;", "UnityEngine.Object.Destroy(sign.gameObject);", "sign.transform.position = StandSigns[s].At;",
                "StandsForget();"),
            "goods: with the option off the room the player is in has its shelves and signs back");
        Check(Block(director, "private void OnEnter(Address address)").Contains("GoodsGame.Stand(") && director.Contains("EventHold.Keep(ref GlobalEvents.onEnterBuildingDelayed"),
            "goods: a room gets its shelves once, when the player has walked in");

        Check(saves.Contains("SaveHook.KeepEssential(SaveStep);") && saves.Contains("save.modData[GoodsLine.Key] = GoodsLine.Write(save.Day, Rows);") && saves.Contains("save.modData[GoodsLine.MarketKey]")
              && Occurs(director, "GoodsGame.SaveEnd") == 1 && director.Contains("if (GoodsGame.SaveOpen)"), "goods: each save keeps their names out of its file, and they are back in the game's lists after it");
        Check(Block(game, "public static void Ready(GameInstance save)").Contains("Restore(save)") && Block(game, "public static void Apply(bool on)").Contains("RestoreLater(save)")
              && loads.Contains("GoodsLine.Read(text, out int day, Rows)"), "goods: a load puts back what the save kept aside, before its city is built and again when it stands");
        string pieces = Block(saves, "private static void TakePieces(BuildingRegistration reg)");
        Check(Block(saves, "private static void TakePlace(BuildingRegistration reg)").Contains("TakePieces(reg);") && pieces.Contains("TakeChildren(piece);")
              && Block(saves, "private static void TakeChildren(ItemInstance holder)").Contains("Journal.Rename(child, NameChild, child.childItemName, GoodsCatalogue.StandIn(good));")
              && InOrder(Block(loads, "private static void Restore(GameInstance save)"), "RestoreChildren(save);", "save.modData == null")
              && InOrder(Block(loads, "private static void RestoreLater(GameInstance save)"), "RestoreChildren(save);", "Later.Count == 0")
              && Block(loads, "private static void RestoreChildren(GameInstance save)").Contains("child.childItemName = there.itemName;"),
            "goods: a counter or a desk with a good beside its till or computer names the game's good in the file, so the shop trades on without the mod, and has its own back at a load");
        string inBags = Block(saves, "private static void TakeBags(GameInstance save)");
        Check(pieces.Contains("TakeBags(piece.cargoInstances, reg.StreetName, reg.StreetNumber, piece.id);") && Block(saves, "private static void OnSave()").Contains("TakeBags(save);")
              && inBags.Contains("TakeBags(save.VehicleInstances, GoodsLine.InVehicle);") && inBags.Contains("TakeBags(save.privateDriverVehicleInstances, GoodsLine.InDriversVehicle);") && inBags.Contains("GoodsLine.InHands")
              && Block(saves, "private static void TakeBags(List<CargoInstance> cargo, string street, int number, string holder)").Contains("Journal.Rename(held[k], NameNested, held[k].itemName, GoodsCatalogue.StandIn(good));"),
            "goods: what a shopping bag holds on a shelf, in a vehicle or in the hands names the game's goods in the file");
        Check(Block(saves, "private static void Carry(GameInstance save)").Contains("row.Kind == GoodsRowKind.Bags") && Block(loads, "private static bool Back(GameInstance save, GoodsRow row)").Contains("BackBags(CargoOf(save, row), row);")
              && Block(loads, "private static void BackBags(List<CargoInstance> cargo, GoodsRow row)").Contains("_sameDay && cargo != null") && loads.Contains("thing.itemName == GoodsCatalogue.StandIn(good)"),
            "goods: and has its goods back at the load, on the day it was written and where the bag still lies");
        Check(InOrder(Block(game, "private static void Entries(GameInstance save)"), "int newest = Newest(save);", "Known(entry, newest, save.Day);", "Known(entry ?? EntryOf(save, Made[i].itemName), newest, save.Day);")
              && Block(game, "private static void Known(ProductMarketEntry entry, int newest, int today)").Contains("GoodsRules.LastSold(entry.demandValues[v].lastDaySold, newest, today)"),
            "goods: the days the market last sold each of them are read as the goods come to a city, so no night makes a hype event for every one in every district");
        string prints = code["GoodsGame.Blueprints"], tools = ModSource(@"Meta\SaveTools.cs").Replace("\r\n", "\n");
        Check(Block(game, "public static int Start(ModContext context)").Contains("BlueprintsStart);") && prints.Contains("Guard.Way<bool>(OnBlueprintSaved)")
              && InOrder(Block(prints, "private static void BlueprintsStart()"), "SaveBlueprintUI.onClosed -= BlueprintSaved;", "SaveBlueprintUI.onClosed += BlueprintSaved;")
              && Block(prints, "private static void OnBlueprintSaved(bool saved)").Contains("CleanBlueprint(BlueprintsFolderLoader.GetBlueprintFolder(name));"),
            "goods: every blueprint is cleaned the moment it is saved, whatever the option says");
        Check(InOrder(Block(tools, "private static IEnumerator Prepare()"), "Purge(removed);", "CleanBlueprints);", "RefreshGame();") && Block(tools, "private static void CleanBlueprints()").Contains("Goods.GoodsGame.CleanBlueprints()"),
            "goods: a save prepared for removing the mod has the blueprints of before cleaned too");
        Check(InOrder(Block(game, "public static void Apply(bool on)"), "Types();", "Showcase();", "UnwrapAll(save)") && Block(director, "private void Look()").Contains("GoodsGame.LookAtOrders(save, _on);")
              && Block(prints, "private static void Unwrap(BuildingRegistration reg)").Contains("!GoingPublic.Mine(reg)"),
            "goods: a shop of the player's furnished from a blueprint has its goods back while they trade, no other player's is touched");
        Check(ModSource(@"DistrictSave\DistrictSaveEntry.cs").Contains("Goods.GoodsGame.Ready(SaveGameManager.Current)") && mod.Contains("Goods.GoodsGame.Ready(SaveGameManager.Current)"),
            "goods: both ways into a city pass that step");
        Check(ModSource(@"Meta\SaveTools.Steps.cs").Contains("Goods.GoodsGame.Strip(save)") && ModSource(@"Meta\SaveTools.cs").Contains("\"reallife_meta_report_goods\""),
            "goods: a save prepared for removing the mod holds the game's own goods instead, and its report says how many");

        Check(settings.Contains("GoodsId = \"goods\"") && settings.Contains("Goods = Bool(modId, GoodsId, Goods)") && settings.Contains("public static bool Goods = true;") && mod.Contains("Goods.GoodsOptions.AddGoods(o)")
              && ModSource(@"Meta\FeatureList.cs").Contains("Goods.GoodsGuide.Register();") && mod.Contains("Guard.Add<Goods.GoodsDirector>(_root)"),
            "goods: the option is on by default, on the options page, and in the list of features");
        Check(ModSource(@"Wiring\Wiring.CalendarLinks.cs").Contains("CalendarGoods.Add(calendar);") && ModSource(@"Wiring\Wiring.CalendarGoods.cs").Contains("Settings.Goods && GoodsDirector.On"),
            "goods: the calendar shows the two holidays while the goods trade");
        Check(Block(code["GoodsGuide"], "public static void TellRunUp(GameInstance save)").Contains("!GoodsGame.PlayerSellsFlowers(save)") && Block(game, "public static bool PlayerSellsFlowers(").Contains("GoingPublic.Mine(reg)"),
            "goods: only a player with a florist or a gift shop of their own is told that a holiday nears");
        Check(code["GoodsShelf"].Contains("bothSides && at.z < 0f ? Turned : Quaternion.identity"), "goods: what stands on a shelf looks to the side its customers walk along");
        Check(File.Exists(System.IO.Path.Combine(RepoRoot(), "docs", "features", "goods.md")), "goods: the feature has its page in docs/features");
    }

    // What the turn of a day and a save cost: the ratios, a city's ranges, and the line of a save with a hundred shops that hold goods.
    private static void GoodsTiming()
    {
        GoodDef[] all = GoodsCatalogue.All;
        var watch = Stopwatch.StartNew();
        float sum = 0f;
        for (int day = 1; day <= 365; day++)
        {
            for (int i = 0; i < all.Length; i++)
            {
                sum += GoodsRules.Ratio(all[i], CalendarRules.Season(day, 365), day, 365);
            }
        }
        double ratios = watch.Elapsed.TotalMilliseconds;
        Check(sum > 0f && ratios < 20.0, "goods: a year of days' ratios in " + ratios.ToString("0.00") + " ms");
        var shops = Enumerable.Range(0, 40).Select(i => GoodsRules.Key("Street " + i, i * 7)).ToList();
        var chosen = new List<int>(4);
        GoodsRules.Choose(shops, "warm", 2, chosen);
        watch.Restart();
        for (int district = 0; district < 12; district++)
        {
            for (int i = 0; i < all.Length; i++)
            {
                GoodsRules.Choose(shops, all[i].Id, GoodsRules.RivalCap(all[i]), chosen);
            }
        }
        double ranges = watch.Elapsed.TotalMilliseconds;
        Check(ranges < 8.0, "goods: twelve districts of forty shops have their ranges chosen in " + ranges.ToString("0.00") + " ms");
        var rows = new List<GoodsRow>();
        for (int place = 0; place < 100; place++)
        {
            for (int kind = 0; kind < 4; kind++)
            {
                var row = new GoodsRow { Kind = (GoodsRowKind)kind, Street = "Fifth Avenue", Number = place, Day = 12 };
                for (int c = 0; c < all.Length; c++)
                {
                    row.Cells.Add(new GoodsCell { Index = c, Id = all[c].Id, Price = all[c].MarketCents / 100f });
                }
                rows.Add(row);
            }
        }
        GoodsLine.Read(GoodsLine.Write(1, rows), out _, new List<GoodsRow>());
        watch.Restart();
        string line = GoodsLine.Write(1, rows);
        double wrote = watch.Elapsed.TotalMilliseconds;
        Check(wrote < 15.0, "goods: a hundred shops' goods are written to a save's line in " + wrote.ToString("0.00") + " ms (" + line.Length / 1024 + " KB)");
    }
}
