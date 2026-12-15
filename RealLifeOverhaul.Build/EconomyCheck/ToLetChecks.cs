using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul.Economy;

// The Property app's to let table (the owner's player suggestion, Dec 2026): the size bands, the rent a square metre, the one fixed order the list is written in,
// the sources (one read, built when the table opens and never a frame, no rent or registration written, the same list in the kit and in the game's frame) and the texts.
internal static partial class Program
{
    private static readonly string[] ToLetKeys =
    {
        "reallife_estate_tolet_tab", "reallife_estate_tolet_title", "reallife_ui_estate_tolet_sub", "reallife_ui_estate_tolet_for_sale", "reallife_estate_col_tolet_size",
        "reallife_estate_col_tolet_rent", "reallife_estate_col_tolet_sqm", "reallife_estate_col_tolet_traffic", "reallife_estate_tolet_all_sizes",
        "reallife_estate_tolet_size_small", "reallife_estate_tolet_size_medium", "reallife_estate_tolet_size_large", "reallife_ui_estate_tolet_empty_title",
        "reallife_ui_estate_tolet_empty_body", "reallife_estate_empty_tolet", "reallife_ui_estate_tolet_note", "reallife_estate_tolet_row_none", "reallife_estate_tolet_what"
    };

    private static ToLetListing LetOf(string place, int use, int sqm, int rent, int traffic)
    {
        return new ToLetListing { Place = place, District = "ba:neighborhood_midtown", Use = use, Sqm = sqm, RentDay = rent, Traffic = traffic };
    }

    private static void ToLetChecks()
    {
        Check(ToLetRules.Band(0) == ToLetRules.Small && ToLetRules.Band(99) == ToLetRules.Small && ToLetRules.Band(100) == ToLetRules.Medium
              && ToLetRules.Band(399) == ToLetRules.Medium && ToLetRules.Band(400) == ToLetRules.Large && ToLetRules.Band(8496) == ToLetRules.Large,
            "to let: a unit under 100 m2 is small, up to 399 medium, from 400 large");
        Check(ToLetRules.Band(54) == ToLetRules.Small && ToLetRules.Band(96) == ToLetRules.Small && ToLetRules.Band(225) == ToLetRules.Medium && ToLetRules.Band(285) == ToLetRules.Medium
              && ToLetRules.Band(660) == ToLetRules.Large && ToLetRules.Band(2610) == ToLetRules.Large,
            "to let: the game's own unit sizes (flats 54 to 589, shops 75 to 1000, offices 75 to 660, warehouses 690 up) fall in the bands a player would call them");
        Check(ToLetRules.PerSqmMilli(345, 100) == 3450 && ToLetRules.PerSqmMilli(1, 3) == 333 && ToLetRules.PerSqmMilli(500, 1) == 500000,
            "to let: the rent a square metre is the rent over the area, in thousandths");
        Check(ToLetRules.PerSqmMilli(100, 0) == 0 && ToLetRules.PerSqmMilli(100, -5) == 0 && ToLetRules.PerSqmMilli(0, 50) == 0 && ToLetRules.PerSqmMilli(-3, 50) == 0
              && ToLetRules.PerSqmMilli(int.MaxValue, 1) > 0,
            "to let: no area or no rent gives 0 and the largest rent does not overflow");

        var list = new List<ToLetListing>
        {
            LetOf("b~3", 1, 100, 500, 40), LetOf("a~9", 0, 50, 300, 10), LetOf("a~1", 2, 200, 1000, 70), LetOf("c~2", 3, 400, 4000, 20), LetOf("a~2", 0, 100, 400, 55)
        };
        var shuffled = new List<ToLetListing>(list);
        shuffled.Reverse();
        shuffled.Add(shuffled[0]);
        shuffled.RemoveAt(0);
        list.Sort(ToLetRules.Order);
        shuffled.Sort(ToLetRules.Order);
        bool same = list.Count == shuffled.Count;
        for (int i = 0; same && i < list.Count; i++)
        {
            same = list[i].Place == shuffled[i].Place;
        }
        Check(same, "to let: the same buildings in any order are written in the same order (the list is the same on every machine)");
        // per m2: a~9 6.0, a~1 5.0, a~2 4.0, b~3 5.0, c~2 10.0: so a~2 (4.0), then a~1 and b~3 (5.0, by address), then a~9 (6.0), then c~2 (10.0)
        Check(list[0].Place == "a~2" && list[1].Place == "a~1" && list[2].Place == "b~3" && list[3].Place == "a~9" && list[4].Place == "c~2",
            "to let: the cheapest square metre first, equal ones by address");

        string rules = ModSource(@"Economy\Estate\ToLetRules.cs"), game = ModSource(@"Economy\Estate\EstateGame.ToLet.cs");
        string kit = ModSource(@"Ui\Estate\EstateLive.ToLet.cs"), market = ModSource(@"Ui\Estate\EstateLive.Market.cs"), app = ModSource(@"Economy\Estate\EstateApp.ToLet.cs");
        string frame = ModSource(@"Economy\Estate\EstateApp.cs"), screen = ModSource(@"Ui\Estate\EstateScreen.cs"), live = ModSource(@"Ui\Estate\EstateLive.cs");
        Check(!rules.Contains("UnityEngine") && !rules.Contains("Buildings;") && !rules.Contains("SaveGameManager"), "to let: the rules touch no game or Unity type, so the checks run them");
        Check(game.Contains("save.BuildingRegistrations") && game.Contains("reg.AvailableForRent") && game.Contains("reg.RentedByPlayer") && game.Contains("EmptyType")
              && game.Contains("SpecialBuildings.Holds"),
            "to let: the list is the map's For rent test (available, not the player's, nothing trading in it) and leaves out the mod's own buildings");
        Check(game.Contains("_toLetStale") && game.Contains("_toLetDay == save.Day") && game.Contains("GetBuildingDailyMarketRent()") && game.Contains("ToLetRows.Sort(ToLetRules.Order)"),
            "to let: read once and kept for the game day, again when the app opens, in the one fixed order, with the game's own daily market rent");
        Check(!game.Contains("AvailableForRent =") && !game.Contains("RentedByPlayer =") && !game.Contains("RentPerDay =") && !game.Contains("customMarketPrice")
              && !kit.Contains("Rent(") && !app.Contains("Rent("),
            "to let: nothing writes a registration, a rent or a price: renting stays the game's own button");
        Check(!game.Contains("Update(") && !kit.Contains("Update(") && !app.Contains("Update(") && !game.Contains("FindObjectsBy") && !game.Contains("FindObjectOfType")
              && !game.Contains("Physics."),
            "to let: no per frame work and no search of the scene");
        Check(game.Contains("city.cityMap.FocusOnBuilding(controller)") && game.Contains("CityMap.CanOpenMap()") && game.Contains("return Locate(place)"),
            "to let: a row goes to the building on the city map, and sets the game's destination where the map cannot open");
        Check(kit.Contains("EstateGame.ToLet()") && kit.Contains("ToLetRules.Band(l.Sqm)") && kit.Contains("ToLetRules.PerSqmMilli(l.RentDay, l.Sqm)") && kit.Contains("_m.RowGo = _m.RowRuns")
              && kit.Contains("Kinds = new[] { 0, l.Use, ToLetRules.Band(l.Sqm) }") && kit.Contains("sizes }"),
            "to let: the kit's table is the one list with its three filters (district, use, size) and a press on a row going to the map");
        Check(app.Contains("EstateGame.ToLet()") && app.Contains("ToLetRules.PerSqmMilli(l.RentDay, l.Sqm)") && app.Contains("EstateGame.ShowOnMap(") && frame.Contains("EstateGame.ToLetStale()")
              && frame.Contains("EstateTables.ToLet : Specs[_tab]"),
            "to let: the game's frame writes the same list, reads again when the app opens, and a click on a row goes to the map");
        Check(market.Contains("_m.TableLink2 = EstateText.T(\"reallife_estate_tolet_tab\")") && market.Contains("_v.Pick == ToLetPick") && market.Contains("_v.TableFor != table")
              && live.Contains("EstateGame.ToLetStale()") && screen.Contains("_m.RowGo[arg]"),
            "to let: the Market tab opens it from a link, its filters start over for it, and the list is read again when the app opens");

        string[][] words = { ReadLocale("en"), ReadLocale("pt"), ReadLocale("zh-cn") };
        string[] codes = { "en", "pt", "zh-cn" };
        for (int c = 0; c < codes.Length; c++)
        {
            int missing = 0;
            var table = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i + 1 < words[c].Length; i += 2)
            {
                table[words[c][i]] = words[c][i + 1];
            }
            for (int k = 0; k < ToLetKeys.Length; k++)
            {
                missing += table.TryGetValue(ToLetKeys[k], out string text) && !string.IsNullOrWhiteSpace(text) ? 0 : 1;
            }
            Check(missing == 0, "to let: every text is in " + codes[c] + " (" + missing + " missing)");
            Check(table.TryGetValue("reallife_estate_tolet_size_medium", out string medium) && medium.Contains("{least}") && medium.Contains("{most}")
                  && table["reallife_estate_tolet_size_small"].Contains("{most}") && table["reallife_estate_tolet_size_large"].Contains("{least}")
                  && table["reallife_ui_estate_tolet_sub"].Contains("{count}"),
                "to let: the size and count texts keep their placeholders in " + codes[c]);
        }
    }

    private static string[] ReadLocale(string code)
    {
        string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Locales", code + ".json"));
        var flat = new List<string>(80000);
        using (var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)))
        {
            foreach (System.Text.Json.JsonProperty p in doc.RootElement.EnumerateObject())
            {
                flat.Add(p.Name);
                flat.Add(p.Value.GetString());
            }
        }
        return flat.ToArray();
    }
}
