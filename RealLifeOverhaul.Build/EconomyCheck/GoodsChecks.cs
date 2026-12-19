using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using RealLifeOverhaul.Goods;

// The goods (Scripts/Goods): the catalogue against the game's own item names and prices, the models and icons it names, the
// holidays and seasons as arithmetic over a year of any length, which rival shops stock what, the texts in three languages and
// the wiring that makes a good an item of the game's, reached by the game's own lookups.
internal static partial class Program
{
    private static void Goods()
    {
        var watch = Stopwatch.StartNew();
        int before = _run, failedBefore = _failed;
        GoodsCatalogueChecks();
        GoodsRuleChecks();
        GoodsFileChecks();
        GoodsTexts();
        GoodsWiring();
        Console.WriteLine("  Goods: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    private static void GoodsCatalogueChecks()
    {
        GoodDef[] all = GoodsCatalogue.All;
        Check(all.Length == 18 && GoodsCatalogue.Flowers == 14, "goods: eighteen goods, fourteen of them flowers (" + all.Length + ", " + GoodsCatalogue.Flowers + ")");
        var ids = new HashSet<string>();
        var props = new HashSet<string>();
        HashSet<string> vanilla = GoodsVanillaItems();
        foreach (GoodDef g in all)
        {
            bool id = g.Id.Length > 2 && g.Id.IndexOf('_') < 0 && g.Id == g.Id.ToLowerInvariant() && g.Item == "reallife_" + g.Id;
            Check(id && ids.Add(g.Id), "goods: " + g.Id + " is one lower case word and a name of its own, so the game reads its prefab and icon by the part after the underscore");
            Check(props.Add(g.Prop) && g.Prop.StartsWith("goods_", StringComparison.Ordinal), "goods: " + g.Id + "'s model " + g.Prop + " is its own, in the goods' family");
            Check(!vanilla.Contains(g.Id), "goods: no item of the game's is named " + g.Id + " (the game's own wins a name that is taken)");
            int markup = GoodsRules.Markup(g);
            Check(g.WholesaleCents > 0 && g.WholesaleCents < g.MarketCents && markup >= 2800 && markup <= 4600,
                "goods: " + g.Id + " sells at " + markup / 1000.0 + " times its wholesale price, within the game's own range of about three to four and a half times");
            Check(g.Ratio >= 250 && g.Ratio <= 900 && g.Box >= 40 && g.Box <= 500, "goods: " + g.Id + "'s sales ratio and box size are within the game's own range");
            int sum = 0;
            foreach (int s in g.Seasons)
            {
                sum += s;
            }
            Check(g.Seasons.Length == 4 && sum >= 3880 && sum <= 4240, "goods: " + g.Id + "'s four seasons average out near its own sales (" + sum / 4 + "/1000), as the game's seasons' do");
            Check(g.Sold.Length > 0 && g.Valentine >= 1000 && g.Mothers >= 1000, "goods: " + g.Id + " is sold somewhere and its holidays only raise its sales");
            foreach (GoodSale sale in g.Sold)
            {
                Check(sale.Type.StartsWith("ba:businesstype_", StringComparison.Ordinal) && sale.Impact > 0 && sale.Impact <= 1000, "goods: " + g.Id + " in " + sale.Type + " has a game impact");
            }
        }
        foreach (GoodDef g in all)
        {
            if (g.Kind == GoodKind.Flower)
            {
                bool florist = false;
                foreach (GoodSale s in g.Sold)
                {
                    florist |= s.Type == GoodsCatalogue.Florist;
                }
                Check(florist, "goods: the flower " + g.Id + " is sold at the florist");
            }
            else
            {
                bool gym = false;
                foreach (GoodSale s in g.Sold)
                {
                    gym |= s.Type == GoodsCatalogue.Gym;
                }
                Check(gym, "goods: the gym good " + g.Id + " is sold at the gym");
            }
        }
        // A florist's goods earn more a sale than the game's two flowers do on average, and more of them sell in their season: the point of them.
        long wholesale = 0, market = 0;
        foreach (GoodDef g in all)
        {
            if (g.Kind == GoodKind.Flower)
            {
                wholesale += g.WholesaleCents;
                market += g.MarketCents;
            }
        }
        long margin = (market - wholesale) / GoodsCatalogue.Flowers;
        Check(margin >= 1100, "goods: a flower earns " + margin + " cents on average, more than the game's cheap flower's 1900 less its price share a shop pays to stock it");
        foreach (ShelfPlan plan in GoodsCatalogue.Shelves)
        {
            bool kinds = plan.Rows.Length > 0;
            foreach (ShelfRow row in plan.Rows)
            {
                kinds &= row.Places >= 8 && row.Places <= 60 && row.Container.Length > 0;
            }
            Check(kinds && plan.Item == plan.Item.ToLowerInvariant() && plan.Prefab.ToLowerInvariant() == plan.Item, "goods: the " + plan.Prefab + " shelf has places for each kind it shows, in the game's own names");
        }
        foreach (GoodKind kind in Enum.GetValues(typeof(GoodKind)))
        {
            bool shown = false;
            foreach (ShelfPlan plan in GoodsCatalogue.Shelves)
            {
                foreach (ShelfRow row in plan.Rows)
                {
                    shown |= row.Kind == kind;
                }
            }
            Check(shown, "goods: a shelf shows the kind " + kind);
        }
    }

    private static HashSet<string> GoodsVanillaItems()
    {
        var names = new HashSet<string>();
        try
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(ShopGoodsFile));
            foreach (JsonProperty p in doc.RootElement.GetProperty("items").EnumerateObject())
            {
                names.Add(p.Name.Substring(p.Name.IndexOf('_') + 1));
            }
        }
        catch (Exception)
        {
            Check(false, "goods: the game's item names are read from " + ShopGoodsFile);
        }
        return names;
    }

    private static void GoodsRuleChecks()
    {
        int[] years = { 60, 120, 365 };
        foreach (int year in years)
        {
            int valentine = GoodsRules.HolidayDay(GoodsRules.ValentineDay, year), mothers = GoodsRules.HolidayDay(GoodsRules.MothersDay, year);
            Check(valentine >= 1 && valentine < mothers && mothers <= year, "goods: in a " + year + " day year Valentine's Day (" + valentine + ") comes before Mother's Day (" + mothers + ")");
            Check(GoodsRules.Rise(valentine, valentine, year) == 1000 && GoodsRules.Rise(valentine + 1, valentine, year) == 0
                  && GoodsRules.Rise(valentine - GoodsRules.RunUp(year) - 1, valentine, year) == 0 && GoodsRules.Rise(valentine - 1, valentine, year) > 0,
                "goods: in a " + year + " day year the rise is whole on the holiday, none after it and none before its run-up");
            int last = 0;
            bool rising = true;
            for (int d = valentine - GoodsRules.RunUp(year); d <= valentine; d++)
            {
                int r = GoodsRules.Rise(d, valentine, year);
                rising &= r >= last;
                last = r;
            }
            Check(rising, "goods: in a " + year + " day year the run-up only rises");
            GoodDef rose = GoodsCatalogue.Of("reallife_rosered");
            int flat = GoodsRules.Factor(rose, 0, Math.Max(1, valentine - GoodsRules.RunUp(year) - 3), year);
            int peak = GoodsRules.Factor(rose, 0, valentine, year);
            Check(peak > flat && peak == flat * rose.Valentine / 1000, "goods: in a " + year + " day year the red rose sells " + peak + "/1000 on Valentine's Day against " + flat + " before it");
            bool inside = true;
            foreach (GoodDef g in GoodsCatalogue.All)
            {
                for (int d = 1; d <= year; d++)
                {
                    for (int s = 0; s < 4; s++)
                    {
                        int f = GoodsRules.Factor(g, s, d, year);
                        inside &= f >= GoodsRules.RatioLeast && f <= GoodsRules.RatioMost;
                    }
                }
            }
            Check(inside, "goods: in a " + year + " day year no good's sales are taken below or put above the game's limits any day");
        }
        Check(GoodsRules.HolidayOn(GoodsRules.ValentineDay, 365) == 1 && GoodsRules.HolidayOn(GoodsRules.MothersDay, 365) == 2 && GoodsRules.HolidayOn(200, 365) == 0,
            "goods: the calendar knows Valentine's Day, Mother's Day and an ordinary day");
        // A rival's range: the same every time, near the share, and the strongest goods always.
        GoodDef lily = GoodsCatalogue.Of("reallife_lilyorange");
        int stocked = 0, again = 0;
        for (int i = 0; i < 400; i++)
        {
            string address = "Street" + i + "~" + i % 97;
            stocked += GoodsRules.Stocks(address, lily, 350) ? 1 : 0;
            again += GoodsRules.Stocks(address, lily, 350) == GoodsRules.Stocks(address, lily, 350) ? 1 : 0;
        }
        Check(again == 400 && stocked >= 400 * (GoodsRules.Carry - 12) / 100 && stocked <= 400 * (GoodsRules.Carry + 12) / 100,
            "goods: rival shops stock " + stocked + " of 400 for a good of weak impact, near the " + GoodsRules.Carry + " per cent, the same each time");
        Check(GoodsRules.Stocks("Anywhere~1", lily, 800) && GoodsRules.Stocks("Elsewhere~9", lily, 1000), "goods: a rival's strong goods are always stocked");
        Check(GoodsRules.Hash("a", "b") == GoodsRules.Hash("a", "b") && GoodsRules.Hash("a", "b") != GoodsRules.Hash("b", "a"), "goods: the range's hash is stable and sees the order");
    }

    private static void GoodsFileChecks()
    {
        string root = RepoRoot();
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            string folder = Path.Combine(root, "PropAssets", "models", g.Prop);
            bool model = File.Exists(Path.Combine(folder, g.Prop + ".glb")) && File.Exists(Path.Combine(folder, g.Prop + ".json"));
            Check(model, "goods: " + g.Id + "'s model " + g.Prop + " is in PropAssets/models");
            Check(File.Exists(Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Bundles", "goods_icons", g.Id + ".png")), "goods: " + g.Id + " has its icon");
        }
        string contents = Path.Combine(root, "PropAssets", "contents", "reallife_props_2.json");
        string text = File.Exists(contents) ? File.ReadAllText(contents) : string.Empty;
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            Check(text.Contains("\"" + g.Prop + "\""), "goods: " + g.Prop + " is in the second props bundle's list");
        }
        string script = File.ReadAllText(Path.Combine(root, "PropAssets", "scripts", "goods_models.py"));
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            Check(script.Contains("\"" + g.Prop + "\""), "goods: " + g.Prop + " is made by scripts/goods_models.py");
        }
    }

    private static void GoodsTexts()
    {
        Dictionary<string, string> en = LoadWords(Path.Combine(DesignLocales, "en.json"));
        Dictionary<string, string> pt = LoadWords(Path.Combine(DesignLocales, "pt.json"));
        Dictionary<string, string> zh = LoadWords(Path.Combine(DesignLocales, "zh-cn.json"));
        Check(en != null && pt != null && zh != null, "goods: the three locales are where the checks look");
        if (en == null || pt == null || zh == null)
        {
            return;
        }
        var keys = new List<string>
        {
            GoodsText.Header, GoodsText.Enabled, GoodsText.TestSay, GoodsText.TestToday, GoodsText.SayOk, GoodsText.SayOff, GoodsText.SayMissing, GoodsText.NotLoaded,
            GoodsText.TodayPlain, GoodsText.TodayValentine, GoodsText.TodayMothers, GoodsText.Season0, GoodsText.Season1, GoodsText.Season2, GoodsText.Season3,
            "reallife_opt_tip_goods", "reallife_opt_sec_goods", "reallife_meta_title_goods", "reallife_guide_goods_about", "reallife_guide_goods",
            "reallife_contract_part_goods_items", "reallife_contract_part_goods_prefabs", "reallife_meta_report_goods"
        };
        foreach (GoodDef g in GoodsCatalogue.All)
        {
            keys.Add(g.Item);
        }
        foreach (string key in keys)
        {
            Check(en.ContainsKey(key) && pt.ContainsKey(key) && zh.ContainsKey(key) && !string.IsNullOrWhiteSpace(en[key]) && !string.IsNullOrWhiteSpace(pt[key]) && !string.IsNullOrWhiteSpace(zh[key]),
                "goods: " + key + " is in en, pt and zh-cn");
        }
        foreach (Dictionary<string, string> words in new[] { en, pt, zh })
        {
            Check(words[GoodsText.SayOk].Contains("{count}") && words[GoodsText.SayOk].Contains("{shelves}") && words[GoodsText.SayMissing].Contains("{count}") && words[GoodsText.SayMissing].Contains("{all}")
                  && words[GoodsText.SayOff].Contains("{count}") && words[GoodsText.TodayPlain].Contains("{season}") && words[GoodsText.TodayPlain].Contains("{rose}")
                  && words[GoodsText.TodayPlain].Contains("{sun}") && words[GoodsText.TodayValentine].Contains("{rose}") && words[GoodsText.TodayMothers].Contains("{lily}")
                  && words["reallife_meta_report_goods"].Contains("{count}") && words["reallife_guide_goods"].Contains("{goods_count}"),
                "goods: the notices and the guide keep their placeholders in every language");
        }
        foreach (string key in new[] { GoodsText.SayOk, GoodsText.SayOff, GoodsText.SayMissing, GoodsText.NotLoaded, GoodsText.TodayPlain, GoodsText.TodayValentine, GoodsText.TodayMothers })
        {
            foreach (Dictionary<string, string> words in new[] { en, pt, zh })
            {
                Check(words[key].Length <= 240 && !words[key].Contains('!'), "goods: the notice " + key + " is at most 240 characters and says nothing with an exclamation mark");
            }
        }
        foreach (string key in new[] { "reallife_guide_goods_about", "reallife_guide_goods", "reallife_opt_tip_goods" })
        {
            Check(!en[key].Contains('\u2013') && !en[key].Contains('\u2014') && !en[key].Contains('!'), "goods: " + key + " has no dash or exclamation mark in English");
        }
    }

    private static void GoodsWiring()
    {
        string root = RepoRoot();
        string scripts = Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts");
        string game = File.ReadAllText(Path.Combine(scripts, "Goods", "GoodsGame.cs"));
        string shelves = File.ReadAllText(Path.Combine(scripts, "Goods", "GoodsGame.Shelves.cs"));
        string director = File.ReadAllText(Path.Combine(scripts, "Goods", "GoodsDirector.cs"));
        string mod = File.ReadAllText(Path.Combine(scripts, "Core", "RealLifeOverhaulMod.cs"));
        string settings = File.ReadAllText(Path.Combine(scripts, "Core", "Settings.cs"));
        string steps = File.ReadAllText(Path.Combine(scripts, "Meta", "SaveTools.Steps.cs"));
        Check(game.Contains("ItemsGetter.RegisterModItem(item)") && mod.Contains("Goods.GoodsGame.Start(context)") && mod.IndexOf("Goods.GoodsGame.Start(context)", StringComparison.Ordinal)
              < mod.IndexOf("Careers.PeoplePoolGame.Install", StringComparison.Ordinal),
            "goods: the items are made at the game's start, whatever the option says, before any save is read");
        Check(!game.Contains("Update()") && !director.Contains("Update()") && !director.Contains("FixedUpdate") && director.Contains("WaitForSecondsRealtime(1f)") && director.Contains("DaySpread.Shared.Add"),
            "goods: nothing per frame: a once-a-second look and the day's work queued behind the turn of the day");
        Check(director.Contains("PropLibrary.Settled") && game.Contains("PropLibrary.Ready && PropLibrary.TryGet"), "goods: the models are waited for, and a good without one keeps the game's look");
        Check(game.Contains("ContractItemsForSaleService.RemoveAddress") && game.Contains("ProductsWas") && game.Contains("ShowcaseWas") && game.Contains("Imported[i].Key?.itemsAvailable?.Remove"),
            "goods: each list, product and shelf the goods were put in is put back when the option goes off or the city goes");
        Check(shelves.Contains("reg.RentedByPlayer || reg.BuildingOwnedByPlayer") && shelves.Contains("string.IsNullOrEmpty(reg.businessOwnerRivalId)")
              && shelves.Contains("TryGetItemsForAddress(reg.Address, out _)"), "goods: no listing is made for the player's own places, for another's shop or over a list something else made");
        Check(settings.Contains("GoodsId = \"goods\"") && settings.Contains("Goods = Bool(modId, GoodsId, Goods)") && settings.Contains("public static bool Goods = true;"), "goods: the option is on by default and read at the start");
        Check(steps.Contains("Goods.GoodsGame.Strip(save)"), "goods: preparing a save for removing the mod turns the goods into the game's own");
        Check(game.Contains("GameContract.ItemMarketPrice") && game.Contains("GameContract.GoodsPrefabCache") && game.Contains("GameContract.ItemIcons"), "goods: the game's private members are reached through the contract");
    }
}
