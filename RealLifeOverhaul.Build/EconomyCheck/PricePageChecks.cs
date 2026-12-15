using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.PricePage;

// The lowest market price kept current on the game's own pricing page (Scripts/Economy/PricePage; docs/features/economy-markets.md). The game recounts the
// figure on each edit of a price but not when it clears its cache with the page open, and it leaves the yellow mark of an edited row judged against the old
// figure. The rules say when a shown figure is out of date and how often the page is looked at; the sources show the watch reads only, never forces the
// game's recount, never searches the scene, costs one time comparison a frame, and leaves the RLO interface and the option off alone.
internal static partial class Program
{
    private static void PricePageAll()
    {
        Small50PricePage();
        int before = _run, failedBefore = _failed;
        PricePageRulesChecks();
        PricePageSources();
        PricePageTexts();
        Console.WriteLine("  the lowest price on the pricing page: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed");
    }

    private static void PricePageRulesChecks()
    {
        Check(!PricePageRules.Differs(13.85f, 13.85f), "price page: the same figure is no change");
        Check(PricePageRules.Differs(13.05f, 13.85f) && PricePageRules.Differs(13.85f, 13.05f), "price page: another figure is a change, whichever way");
        Check(PricePageRules.Differs(13.84f, 13.85f), "price page: one cent is a change (prices have two decimals)");
        Check(!PricePageRules.Differs(13.846f, 13.85f) && !PricePageRules.Differs(13.85f, 13.854f), "price page: under half a cent is no change");
        Check(!PricePageRules.Differs(13.85f, -1f) && !PricePageRules.Differs(0f, -1f), "price page: a figure of nothing (minus one) is never put on a row");
        Check(!PricePageRules.Differs(13.85f, float.NaN) && !PricePageRules.Differs(13.85f, float.PositiveInfinity), "price page: a figure that is not a number is never put on a row");
        Check(PricePageRules.Differs(float.NaN, 13.85f) && !PricePageRules.Differs(0f, 0f) && PricePageRules.Differs(0f, 0.01f),
            "price page: a row that holds no number is put right, zero to a cent is a change, zero to zero is not");
        Check(PricePageRules.Differs(13.05f, 13.05f + PricePageRules.Epsilon + 0.001f) && !PricePageRules.Differs(13.05f, 13.05f), "price page: the edge of the epsilon");
        Check(PricePageRules.Every >= 0.25f && PricePageRules.Every <= 1f && PricePageRules.LooksPerSecond <= 2f + 1e-4f, "price page: a look at most twice a second of real time");
        Check(PricePageRules.MaxPerLook >= 1 && PricePageRules.MaxPerLook <= 5, "price page: a look counts a few figures again, never all of them in one frame");
        Check(PricePageRules.TrialPrice(13.85f) == 13.84f && PricePageRules.TrialPrice(0.02f) == 0.01f && PricePageRules.TrialPrice(100f) == 99.99f,
            "price page: the test's price is one cent under the lowest");
        Check(PricePageRules.TrialPrice(0.01f) == -1f && PricePageRules.TrialPrice(0f) == -1f && PricePageRules.TrialPrice(-1f) == -1f && PricePageRules.TrialPrice(float.NaN) == -1f
              && PricePageRules.TrialPrice(float.PositiveInfinity) == -1f, "price page: a lowest of nothing, a cent or less, or not a number is not tried");
        Check(PricePageRules.MarkCanBeJudged(9.99f, 10f) && PricePageRules.MarkCanBeJudged(10f, 10f) && !PricePageRules.MarkCanBeJudged(10.01f, 10f)
              && !PricePageRules.MarkCanBeJudged(0f, 10f) && !PricePageRules.MarkCanBeJudged(5f, 0f) && !PricePageRules.MarkCanBeJudged(-1f, 10f),
            "price page: the marks are judged only for a price at or under the good's usual price (above it the row is yellow whatever the lowest)");
        bool deterministic = true;
        for (int i = 0; i < 50; i++)
        {
            float a = 1f + i * 0.37f, b = a + (i % 3 == 0 ? 0f : 0.01f * i);
            deterministic &= PricePageRules.Differs(a, b) == PricePageRules.Differs(a, b);
        }
        Check(deterministic, "price page: the same two figures always give the same answer");
    }

    private static void PricePageSources()
    {
        string game = ModSource("Economy/PricePage/PricePageGame.cs"), watch = ModSource("Economy/PricePage/PricePageWatch.cs"), test = ModSource("Economy/PricePage/PricePageTest.cs");
        Check(game.Length > 0 && watch.Length > 0 && test.Length > 0, "price page source: the three files are there");
        string live = game.Substring(0, Math.Max(0, game.IndexOf("/// <summary>What one try of the test found.", StringComparison.Ordinal)));
        Check(live.Length > 0 && !live.Contains("forceUpdate: true") && !live.Contains("FindObjectsByType") && !live.Contains("FindObjectOfType") && !live.Contains("Harmony"),
            "price page source: the look never forces the game's recount, never searches the scene, no Harmony");
        Check(game.Contains("ItemHelper.LmpDictionary.TryGetValue(") && game.Contains("ItemHelper.GetLowestMarketPrice(g.Item.itemName, district);") && game.Contains("cell.SetData(g);"),
            "price page source: a figure is read from the game's cache, counted again only on a miss, and the game's own cell writes the row");
        Check(game.Contains("isFocused") && game.Contains("isbag") && game.Contains("isshoppingcontainer"), "price page source: a row being typed in, a bag and a container are left alone");
        Check(!live.Contains("RetailPriceReference.price =") && !live.Contains(".retailPrices") && !live.Contains("StoredRetailPriceReference"), "price page source: the look writes no price and no registration");
        Check(watch.Contains("using var hotSpot = HotSpots.Time(HotUpdate);") && watch.Contains("Guard.For(\"price_page\"") && watch.Contains("now < _next") && watch.Contains("PricePageRules.Every"),
            "price page source: the watch times itself, has its guard, and one time comparison is all a frame costs");
        Check(watch.Contains("Settings.PricePageLive") && watch.Contains("Ui.UiDirector.On"), "price page source: nothing is looked at with the option off or on the RLO interface (the kit reads the game's figure itself)");
        string frame = watch.Substring(Math.Max(0, watch.IndexOf("private void OnUpdate()", StringComparison.Ordinal)));
        Check(frame.Length > 0 && !frame.Contains("new ") && !frame.Contains("ToString(") && !frame.Contains("Find"), "price page source: nothing is allocated or searched in the watch's frame");
        string mod = ModSource("Core/RealLifeOverhaulMod.cs"), settings = ModSource("Core/Settings.cs"), features = ModSource("Meta/FeatureList.Economy.cs"), cities = ModSource("Meta/FeatureCities.cs");
        Check(mod.Contains("Guard.Add<Economy.PricePage.PricePageWatch>(_root)") && mod.Contains("AddToggle(Settings.PricePageLiveId, \"reallife_price_page_live\"")
              && settings.Contains("public static bool PricePageLive = true;") && settings.Contains("PricePageLive = Bool(modId, PricePageLiveId, PricePageLive);"),
            "price page source: the watch is added behind the guard and the option is on by default");
        Check(features.Contains(".Owns(Settings.PricePageLiveId)") && features.Contains(".Test(\"reallife_price_page_test\", Economy.PricePage.PricePageTest.Run)") && cities.Contains("new Line(\"price_page\", CityScope.AnyCity,"),
            "price page source: the feature owns its option and its test, and runs in any city");
        // The kit's own part stays as built in 1.0.17: its lowest price is the game's figure read again, and it is in what lays the page out again.
        string parts = ModSource("Ui/BizMan/BizManScreen.Parts.cs"), page = ModSource("Ui/BizMan/BizManScreen.Page.cs");
        Check(parts.Contains("ItemHelper.GetLowestMarketPrice(g.Item.itemName, district)") && page.Contains("Lowest(g, district).GetHashCode()"),
            "price page source: the RLO interface still reads the game's lowest price and lays the page out again when it moves");
        Check(test.Contains("PricePageGame.Trial(") && test.Contains("PASS.") && test.Contains("FAIL (") && test.Contains("reallife_price_page_test_none"), "price page source: the test says PASS or FAIL, or why it could not try");
        // The test must be reachable: BizMan's Pricing tab and the options page are never on screen together, so the test opens BizMan itself (as BizPaceTest does) and closes it again.
        Check(test.Contains("PricePageGame.OpenPricing(") && test.Contains("PricePageGame.Built(") && test.Contains("PricePageGame.CloseMenu") && test.Contains("wasOpen")
              && game.Contains("app.Open(address, global::UI.Smartphone.Apps.BizMan.BizMan.InventoryPricingTab)"),
            "price page source: the test opens BizMan's Pricing tab itself and closes the menu as it found it");
        // It must refuse, with a sentence, where the watch does nothing, and the watch's own door must refuse there too.
        Check(test.Contains("TestRefusal.FeatureOff") && test.Contains("Settings.PricePageLive") && test.Contains("Ui.UiDirector.On") && test.Contains("GameContract.PricePagePart.Off")
              && test.Contains("reallife_price_page_test_kit") && test.Contains("reallife_price_page_test_build") && test.Contains("PricePageGame.Unsaved()"),
            "price page source: the test says why it was not tried with the option off, on the RLO interface, on a build lacking a member and with unsaved changes");
        string open = game.Substring(Math.Max(0, game.IndexOf("internal static BizManBusiness Open()", StringComparison.Ordinal)), 260);
        Check(open.Contains("!Settings.PricePageLive || Ui.UiDirector.On || GameContract.PricePagePart.Off") && open.Contains("return null;"),
            "price page source: the page is not touched, by the watch or the test, with the option off, on the RLO interface or with the contract part off");
        string contract = ModSource("Core/GameContract.cs");
        Check(contract.Contains("GameMember PriceLowestCache = StaticField(PricePagePart,") && !contract.Contains("Optional(StaticField(PricePagePart"),
            "price page source: the game's cache of lowest prices is a member the part stands on, so a build without it switches the part off");
        string trial = game.Substring(Math.Max(0, game.IndexOf("internal static TrialResult Trial(", StringComparison.Ordinal)));
        Check(trial.Contains("cell.marketPrice.text") && trial.Contains("Colors.Yellow") && trial.Contains("Colors.Red") && trial.Contains("result.Wanted = result.Held.ToCurrencyFormat()"),
            "price page source: the test judges the figure the cell shows and the yellow and red marks, not only the figure on the model");
        Check(trial.Contains("finally") && trial.Contains("g.RetailPriceReference.price = before;"), "price page source: the test's price is put back on every path");
    }

    private static void PricePageTexts()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        string[] keys = { "reallife_price_page_live", "reallife_opt_tip_price_page_live", "reallife_meta_title_price_page", "reallife_contract_part_price_page", "reallife_price_page_test",
            "reallife_price_page_test_none", "reallife_price_page_test_pass", "reallife_price_page_test_fail", "reallife_price_page_test_kit", "reallife_price_page_test_build" };
        bool all = en != null;
        foreach (string key in keys)
        {
            bool has = en != null && en.TryGetValue(key, out string text) && text.Length > 0 && !text.Contains('!') && !text.Contains((char)0x2014) && !text.Contains((char)0x2013) && !text.Contains(';');
            if (!has)
            {
                Console.WriteLine("    price page: the text " + key + " is missing or not plain");
            }
            all &= has;
        }
        Check(all, "price page texts: every key is there in English, plain, no dash, no semicolon, no exclamation mark");
        Check(en != null && en["reallife_opt_tip_price_page_live"].Length <= 190 && en["reallife_opt_tip_price_page_live"].Split(' ').Length <= 32, "price page texts: the option's tip is at most 32 words and 190 characters");
        Check(en != null && en["reallife_price_page_test_pass"].Length <= 240 && en["reallife_price_page_test_fail"].Length <= 240 && en["reallife_price_page_test_none"].Length <= 240
              && en["reallife_price_page_test_pass"].Contains("{shown}") && en["reallife_price_page_test_pass"].Contains("{held}") && en["reallife_price_page_test_fail"].Contains("{shown}"),
            "price page texts: the test's notices fit a notification and carry the two figures");
    }
}
