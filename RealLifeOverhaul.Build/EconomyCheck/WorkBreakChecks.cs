using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// A player's suggestion (5 Dec 2026): the coffee machine and the water cooler of an office, or of any business the player places them in,
// should be usable for a little energy. The coffee machine's click at home already existed (HomeOffers, CoffeeActivity); it now also stands
// in a business the player rents and in the building of their job, with a water cooler's click beside it (WorkBreakRules, WorkBreaks,
// WaterActivity), behind the option home_work_breaks. Offline: run with --work-break.
internal static partial class Program
{
    private static void WorkBreakChecks()
    {
        WorkBreakRuleChecks();
        WorkBreakSourceChecks();
        WorkBreakTextChecks();
    }

    private static void WorkBreakRuleChecks()
    {
        // Where: a business of the player's, or the job's building; never their home, never another player's business.
        Check(WorkBreakRules.Workplace(true, false, false) && WorkBreakRules.Workplace(true, false, true),
            "work break: a business the player rents is a workplace, whether or not their job is there");
        Check(!WorkBreakRules.Workplace(true, true, false) && !WorkBreakRules.Workplace(true, true, true),
            "work break: a home the player rents is not a workplace (it has its own routines)");
        Check(WorkBreakRules.Workplace(false, false, true) && WorkBreakRules.Workplace(false, true, true),
            "work break: the building of the player's job is a workplace");
        Check(!WorkBreakRules.Workplace(false, false, false) && !WorkBreakRules.Workplace(false, true, false),
            "work break: a building that is neither rented nor the job's is no workplace");

        // The option and the home life that holds the player's routines.
        Check(WorkBreakRules.Offered(true, true, true) && !WorkBreakRules.Offered(false, true, true) && !WorkBreakRules.Offered(true, false, true)
              && !WorkBreakRules.Offered(true, true, false),
            "work break: the machines are offered only with the option on, the home life on and the player at a workplace");

        // The numbers sit with a bought cup: the same cup as at home, a glass a quarter of it, a wait between two.
        Check(WorkBreakRules.Energy(BreakKind.Coffee) == HomeBalance.CoffeeEnergy && WorkBreakRules.Energy(BreakKind.Water) == WorkBreakRules.WaterEnergy
              && WorkBreakRules.WaterEnergy > 0f && WorkBreakRules.WaterEnergy <= WorkBreakRules.Energy(BreakKind.Coffee) / 2f,
            "work break: a cup gives what a cup gives at home and a glass gives a very little");
        Check(WorkBreakRules.Minutes(BreakKind.Coffee) == 10 && WorkBreakRules.Minutes(BreakKind.Water) < WorkBreakRules.Minutes(BreakKind.Coffee),
            "work break: a cup takes the ten minutes it takes at home and a glass less");
        Check(WorkBreakRules.Wait(BreakKind.Coffee) >= 30 && WorkBreakRules.Wait(BreakKind.Water) >= 15,
            "work break: the wait between two is long enough that a break cannot be pressed on end");

        // The wait.
        Check(WorkBreakRules.Left(BreakKind.Coffee, 1000f, -1f) == 0, "work break: the first cup has no wait");
        Check(WorkBreakRules.Left(BreakKind.Coffee, 1000f, 1000f) == WorkBreakRules.CoffeeWait, "work break: straight after a cup the whole wait is left");
        Check(WorkBreakRules.Left(BreakKind.Coffee, 1000f + WorkBreakRules.CoffeeWait / 2, 1000f) == WorkBreakRules.CoffeeWait - WorkBreakRules.CoffeeWait / 2,
            "work break: half way through the wait half of it is left");
        Check(WorkBreakRules.Left(BreakKind.Coffee, 1000f + WorkBreakRules.CoffeeWait, 1000f) == 0, "work break: when the wait is over a cup may be had");
        Check(WorkBreakRules.Left(BreakKind.Water, 1000.2f, 1000f) == WorkBreakRules.WaterWait, "work break: a part of a minute is counted up, never down, so the wait is never short");
        Check(WorkBreakRules.Left(BreakKind.Water, 500f, 1000f) == 0, "work break: a clock behind the last glass (an earlier save loaded) has no wait");
        Check(WorkBreakRules.Left(BreakKind.Water, 1000f, 1000f) == WorkBreakRules.WaterWait && WorkBreakRules.Left(BreakKind.Coffee, 1000f, 1000f) != WorkBreakRules.Left(BreakKind.Water, 1000f, 1000f),
            "work break: a cup and a glass have a wait of their own");

        // What is given inside the game's daily limit.
        Check(WorkBreakRules.Given(BreakKind.Coffee, 100f) == HomeBalance.CoffeeEnergy && WorkBreakRules.Given(BreakKind.Water, 100f) == WorkBreakRules.WaterEnergy,
            "work break: with room left a cup and a glass give all they give");
        Check(WorkBreakRules.Given(BreakKind.Coffee, 3f) == 3f && WorkBreakRules.Given(BreakKind.Water, 1f) == 1f,
            "work break: with less room left they give only that");
        Check(WorkBreakRules.Given(BreakKind.Coffee, 0f) == 0f && WorkBreakRules.Given(BreakKind.Water, -5f) == 0f,
            "work break: with no room left, or less, they give nothing and never take energy away");
    }

    private static void WorkBreakSourceChecks()
    {
        string rules = ModSource(@"Home\WorkBreakRules.cs"), breaks = ModSource(@"Home\WorkBreaks.cs"), water = ModSource(@"Home\WaterActivity.cs");
        string coffee = ModSource(@"Home\CoffeeActivity.cs"), offers = ModSource(@"Home\HomeOffers.cs"), place = ModSource(@"Home\HomePlace.cs");
        string director = ModSource(@"Home\HomeDirector.Offers.cs"), routines = ModSource(@"Home\HomeDirector.Routines.cs");
        string settings = ModSource(@"Core\Settings.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string careers = ModSource(@"Careers\CareersDirector.Work.cs"), links = ModSource(@"Wiring\CareersLinks.cs");

        // The option: on by default, read at load, on the options page beside the other routines, with its switch.
        Check(settings.Contains("public static bool HomeWorkBreaks = true;") && settings.Contains("HomeWorkBreaks = Bool(modId, HomeWorkBreaksId, HomeWorkBreaks);")
              && settings.Contains("HomeWorkBreaksId = \"home_work_breaks\""),
            "work break source: the option is on by default, read at load, under its id");
        Check(tree.Contains("\"home_jog\", \"home_work_breaks\")") && mod.Contains("Settings.HomeWorkBreaksId, \"reallife_home_work_breaks\", Settings.HomeWorkBreaks"),
            "work break source: the option has its switch and its row beside the home routines");

        // The click: the same entry in the game's list, one more kind, offered at a workplace only with the option, and at home as before.
        string offersMethod = MethodText(offers, "private static bool Offers(EntityController entity)");
        Check(offersMethod.Contains("WorkBreakRules.Offered(Settings.HomeWorkBreaks, Settings.HomeLife, _atWork)") && offersMethod.Contains("wish != HomeWish.Cook")
              && offersMethod.Contains("wish != HomeWish.Water && Settings.HomeRoutines && HomeTidy.AtHome()"),
            "work break source: a cooker is clicked at home only, a coffee machine at home or at work, a water cooler at work only");
        Check(offers.Contains("WaterKey = \"reallife_work_cta_water\"") && offers.Contains("wish == HomeWish.Water ? WaterKey : CookKey"),
            "work break source: the water cooler's click has its own words");
        Check(Occurs(offers, "_list.Insert(0, _behaviour)") == 1 && Occurs(offers, "CtaBehaviours") == 1, "work break source: still one entry in the game's list of click actions");

        // Which furniture: an office's coffee machine, never the industrial one of a coffee shop; the cooler and the drinking fountain.
        Check(place.Contains("name.IndexOf(\"industrial\", StringComparison.Ordinal) < 0") && place.Contains("OfficeCoffeeMachines.Add(item)")
              && place.Contains("name.IndexOf(\"watercooler\", StringComparison.Ordinal) >= 0") && place.Contains("WaterCoolers.Add(item)"),
            "work break source: the office's coffee machines and the water coolers are found, the industrial coffee machines left alone");
        string offer = MethodText(director, "private void Offer(PlayerController player, bool free, bool atHome)");
        Check(offer.Contains("bool atWork = !atHome && Settings.HomeWorkBreaks && WorkBreaks.AtWork();")
              && offer.Contains("HomeOffers.Mark(_none, HomePlace.OfficeCoffeeMachines, HomePlace.WaterCoolers)")
              && offer.Contains("HomeOffers.Mark(HomePlace.Cookers, HomePlace.CoffeeMachines, _none)"),
            "work break source: at work the office's machines are marked, at home the home's, each once a second");
        Check(offer.Contains("HomeOffers.Mark(_none, _none, _none);") && offer.IndexOf("HomeOffers.Mark(_none, _none, _none);", StringComparison.Ordinal) < offer.IndexOf("HomeOffers.Mark(HomePlace.Cookers", StringComparison.Ordinal),
            "work break source: the machines are given back as found on leaving the workplace or switching the option off, before the home's are marked again");

        // The start: refused outside a workplace, in the wait, with no machine; the activity walks to the machine like the game's own.
        string coffeeCase = routines.Substring(routines.IndexOf("case HomeWish.Coffee:", StringComparison.Ordinal), routines.IndexOf("case HomeWish.Water:", StringComparison.Ordinal) - routines.IndexOf("case HomeWish.Coffee:", StringComparison.Ordinal));
        string waterCase = routines.Substring(routines.IndexOf("case HomeWish.Water:", StringComparison.Ordinal), routines.IndexOf("case HomeWish.Tidy:", StringComparison.Ordinal) - routines.IndexOf("case HomeWish.Water:", StringComparison.Ordinal));
        Check(coffeeCase.Contains("WorkBreaks.Left(BreakKind.Coffee) > 0") && coffeeCase.Contains("HomePlace.OfficeCoffeeMachines") && coffeeCase.Contains("new CoffeeActivity(this, item, atWork)")
              && coffeeCase.Contains("reallife_work_refused_wait") && coffeeCase.Contains("reallife_work_refused_no_coffee_machine"),
            "work break source: a cup at work waits its turn, uses the office's machine and says so when there is none");
        Check(waterCase.Contains("WorkBreaks.Left(BreakKind.Water) > 0") && waterCase.Contains("HomePlace.WaterCoolers") && waterCase.Contains("new WaterActivity(this, cooler)")
              && waterCase.Contains("Settings.HomeWorkBreaks") && waterCase.Contains("reallife_work_refused_no_water_cooler") && waterCase.Contains("HomeTidy.AtHome() || !WorkBreaks.AtWork()"),
            "work break source: a glass is only at a workplace with the option on, waits its turn and says so when there is no cooler");

        // The gain: the game's own daily limit for energy from food and drink, as a bought coffee and the home cup do; the wait is noted when it was had.
        Check(water.Contains("EnergyHelper.MaxDailyEnergyGeneratedFromConsumables - save.EnergyGeneratedFromConsumables") && water.Contains("save.EnergyGeneratedFromConsumables += energy;")
              && water.Contains("EnergyHelper.GenerateEnergy(energy);") && water.Contains("WorkBreaks.Took(BreakKind.Water);") && water.Contains("if (!completed)"),
            "work break source: a glass gives energy inside the game's daily limit and notes its time only when it was drunk to the end");
        Check(coffee.Contains("EnergyHelper.MaxDailyEnergyGeneratedFromConsumables - save.EnergyGeneratedFromConsumables") && coffee.Contains("WorkBreakRules.Given(BreakKind.Coffee, room)")
              && coffee.Contains("if (_atWork)") && coffee.Contains("WorkBreaks.Took(BreakKind.Coffee);") && coffee.Contains("HomeState.CoffeesToday++;"),
            "work break source: a cup at work counts with the day's cups, gives energy inside the game's limit and notes its time");
        Check(coffee.IndexOf("WorkBreaks.Took(BreakKind.Coffee);", StringComparison.Ordinal) < coffee.IndexOf("if (HomeState.CoffeesToday > HomeBalance.CoffeesADay)", StringComparison.Ordinal),
            "work break source: even a cup that is one too many starts the wait");

        // Whose building: the player's own, never another player's (Going Public); the job's building comes through the careers' bridge.
        Check(breaks.Contains("GoingPublic.Mine(manager.buildingRegistration)") && breaks.Contains("!mine && job != null && job()") && !breaks.Contains("RentedByPlayer"),
            "work break source: the building is the player's through Going Public's own test, or the job's");
        Check(careers.Contains("CareersGame.InsideAt(j.Post.Street, j.Post.Number)") && links.Contains("WorkBreaks.InJobBuilding = () =>") && links.Contains("WorkBreaks.InJobBuilding = null;"),
            "work break source: the job's building is asked of the careers through the wiring, which takes it back on disconnect");

        // Nothing per frame, nothing saved, nothing sent.
        foreach (string file in new[] { rules, breaks, water })
        {
            Check(!Regex.IsMatch(file, @"void (Update|LateUpdate|FixedUpdate)\(|FindObjects|GameObject\.Find|Physics\.|GetComponentsIn|Resources\.Load|SaveHook|Network|Serialize"),
                "work break source: nothing runs each frame, searches the scene, is saved or is sent");
        }
        Check(!breaks.Contains("SaveGameManager") && !rules.Contains("SaveGameManager"), "work break source: the wait is kept in memory, the save holds nothing new");
    }

    private static void WorkBreakTextChecks()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys =
        {
            "reallife_home_work_breaks", "reallife_opt_tip_home_work_breaks", "reallife_work_cta_water", "reallife_work_water_title", "reallife_work_water_start",
            "reallife_work_water_info", "reallife_work_water_done", "reallife_work_water_no_kick", "reallife_work_refused_not_here", "reallife_work_refused_wait",
            "reallife_work_refused_no_coffee_machine", "reallife_work_refused_no_water_cooler", "reallife_test_work_water"
        };
        foreach (string key in keys)
        {
            Check(en.TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text), "work break texts: " + key + " is written");
        }
        string tip = en.TryGetValue("reallife_opt_tip_home_work_breaks", out string t) ? t : string.Empty;
        Check(tip.Split(' ').Length <= 32 && tip.Length <= 190, "work break texts: the option's tip is at most 32 words and 190 characters");
        Check(en.TryGetValue("reallife_home_work_breaks", out string label) && label.Length <= 40, "work break texts: the option's label is short");
        foreach (string key in new[] { "reallife_work_water_done", "reallife_work_water_no_kick", "reallife_work_refused_not_here", "reallife_work_refused_wait",
                                      "reallife_work_refused_no_coffee_machine", "reallife_work_refused_no_water_cooler" })
        {
            Check(en.TryGetValue(key, out string notice) && notice.Length <= 240, "work break texts: the notice " + key + " is at most 240 characters");
        }
        Check(en.TryGetValue("reallife_guide_home", out string guide) && guide.Contains("<b>Coffee and water at work</b>") && guide.Contains("water cooler"),
            "work break texts: the Guide's Home page tells of the machines at work and names the option as the game shows it");
        Check(WhatsNewHas(en, "now lets you click its coffee machine and water cooler for a little energy"), "work break texts: What's new tells of the feature, with no fix mark");
    }
}
