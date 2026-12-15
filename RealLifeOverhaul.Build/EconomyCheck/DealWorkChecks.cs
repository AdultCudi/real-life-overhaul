using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Ui;

// Work ordered with a car at the game's dealership (the post "More cars", 3 Nov 2026: "being able to customise the car in the dealership"). The game's own Buy runs
// untouched; the mod's order is the custom shop's pages for a car not yet made, priced by the shop's own catalogue, kept in memory while the purchase panel is open, and
// paid and written to the new car's build once the game has made the car. Held here: the rules' own numbers once more (the bill, the verdict, the figures), and over the
// sources that the game's panel is touched in one file only, the Buy listener is made once and kept, nothing is paid before the new car is found and the snapshot is taken
// before the press, every read of the shop's car is behind the order test, the option and its tests, the interface's button and strip, the texts and the docs.
// NavCheck's DealWorkCheck.cs holds the rules against the model. Offline: run with --deal-work (also in the whole run).
internal static partial class Program
{
    private static void DealWork()
    {
        DealWorkRulesOnce();
        DealWorkSources();
        DealWorkOption();
        DealWorkInterface();
        DealWorkTexts();
        DealWorkMended();   // the review's mends: the Interact key, the Buy button given back, the stands' paint, the showroom's figures
        DealWorkStands();   // stage 2: the stands that sell the mod's own cars, and the Car Showroom's pages (the showroom's rules and money are DealerWorkChecks.cs)
    }

    private static void DealWorkRulesOnce()
    {
        var build = new GarageBuild { Paint = 0x0C0D0E, Finish = PaintFinish.Satin, Spoiler = true };
        build.Parts[(int)PartSlot.Engine] = "engine_2";
        foreach (CarKind kind in new[] { CarKind.Economy, CarKind.Saloon, CarKind.Sports, CarKind.Van })
        {
            Check(DealWorkRules.Bill(build, kind) == GarageCatalogue.Price(new GarageBuild(), build, kind, true) && DealWorkRules.Bill(build, kind) > 0,
                "deal work: " + kind + ": the bill is the shop's price of a stock car turned into this build");
        }
        Check(DealWorkRules.Verdict(true, true, false, 5000, 4000, 1000) == DealVerdict.Ok && DealWorkRules.Verdict(true, true, false, 4999, 4000, 1000) == DealVerdict.Cash,
            "deal work: the car and the work together must be covered, to the unit");
        Check(DealWorkRules.WaitSeconds == 4f, "deal work: the new car is awaited four seconds of real time");
        Check(DealWorkRules.NewCar(new HashSet<string> { "x" }, new List<string> { "x", "y" }, new List<string> { "t", "t" }, "t", out int n) == 1 && n == 1,
            "deal work: one new car among the player's is found");
    }

    // The sources: what the order may touch, and in what order the money and the car come.
    private static void DealWorkSources()
    {
        string rules = ModSource(@"Garage\DealWorkRules.cs"), work = ModSource(@"Garage\DealWork.cs"), game = ModSource(@"Garage\DealWorkGame.cs");
        string shop = ModSource(@"Garage\GarageShop.cs"), pages = ModSource(@"Garage\GarageShop.Pages.cs"), car = ModSource(@"Garage\GarageCar.cs"), looks = ModSource(@"Garage\GarageCar.Looks.cs");
        string director = ModSource(@"Garage\GarageDirector.cs"), tests = ModSource(@"Garage\GarageDirector.DealTests.cs"), bay = ModSource(@"Garage\GarageBay.cs");

        // The game's panel and showcase are named in one file of the Garage, and the rules and the owner of the order name no game type at all.
        Check(game.Contains("PurchaseVehicleUI") && game.Contains("ShowcaseVehicleController") && !work.Contains("PurchaseVehicleUI") && !work.Contains("ShowcaseVehicleController")
              && !shop.Contains("PurchaseVehicleUI") && !pages.Contains("PurchaseVehicleUI") && !car.Contains("ShowcaseVehicleController") && !tests.Contains("ShowcaseVehicleController")
              && !rules.Contains("UnityEngine") && !rules.Contains("using Helpers") && !rules.Contains("Settings.") && !rules.Contains("SaveGameManager"),
            "deal work source: the game's purchase panel and showcase car are named in DealWorkGame alone, and the rules have no Unity or game type");
        // Per-frame cost: no Update of its own, one null comparison first in the tick, each class says what it costs.
        Check(!work.Contains("void Update(") && !game.Contains("void Update(") && !game.Contains("LateUpdate(") && Block(work, "public static void Tick(GameManager gm)").Replace(" ", string.Empty).Replace("\r", string.Empty)
                  .Replace("\n", string.Empty).StartsWith("{if(_order==null){return;}") && work.Contains("COST:") && game.Contains("COST:") && rules.Contains("COST:") && game.Contains("never per frame"),
            "deal work source: nothing per frame: no Update, one null comparison first in the director's quarter-second tick, every class says its cost");
        Check(director.Contains("DealWork.Tick(gm);") && InOrder(director, "_shop.Tick(gm);", "DealWork.Tick(gm);", "_bikes.Quick(gm);") && director.Contains("DealWorkGame.Install();")
              && director.Contains("public static void WalkNow()") && director.Contains("Instance._nextSlow = 0f;") && director.Contains("DealWorkGame.Remove();"),
            "deal work source: the director ticks the order with the shop, puts the button in once per city, walks the cars at once after a hand-over and lets everything go with the Garage");
        // The Buy listener: made once, kept in a field, added and removed by that field; it reads nothing of the save's cars.
        Check(game.Contains("_onBuy = Guard.Listener(OnBuy);") && game.Contains("_buy.onClick.AddListener(_onBuy);") && game.Contains("_buy.onClick.RemoveListener(_onBuy);")
              && game.Contains("_onDelivery = Guard.Listener<bool>(OnDelivery);") && game.Contains("_delivery.onValueChanged.AddListener(_onDelivery);")
              && game.Contains("_delivery.onValueChanged.RemoveListener(_onDelivery);") && Regex.Matches(game, "AddListener\\(").Count == 2,
            "deal work source: the Buy and the delivery listeners are made once, kept in fields, added once and taken off with the same field");
        string onBuy = Block(game, "private static void OnBuy()");
        Check(onBuy.Length > 0 && !onBuy.Contains("VehicleInstances") && !onBuy.Contains("Snapshot") && !onBuy.Contains("Crime.") && onBuy.Contains("DealWork.Arm();")
              && !onBuy.Contains("IsShowcaseAnimationRunning"),
            "deal work source: the Buy press only arms the order: it reads no car, takes no snapshot and pays nothing (the game's own Buy has made the car before it runs, so it does not ask whether the animation runs)");
        // The snapshot is taken when the order is kept and while it waits, never in the press.
        Check(Block(work, "public static void Keep(GarageBuild cart, int bill)").Contains("DealWorkGame.Snapshot(_order.Before);") && Block(work, "public static DealOrder Prepare(").Contains("DealWorkGame.Snapshot(_order.Before);")
              && Block(work, "public static void Tick(GameManager gm)").Contains("DealWorkGame.Snapshot(_order.Before);") && !Block(work, "public static void Arm()").Contains("Snapshot"),
            "deal work source: the snapshot of the player's cars is taken when the order is made and kept and while it waits, never at the Buy press");
        // Money: paid in one place, only once the new car was found, with the shop's own transaction.
        Check(Regex.Matches(work, "Crime\\.Pay\\(").Count == 1 && Block(work, "private static void HandOver(string vehicleId)").Contains("Crime.Pay(bill, \"reallife_transaction_garage\")")
              && !game.Contains("Crime.") && !shop.Substring(shop.IndexOf("public bool OpenOrder", StringComparison.Ordinal), shop.IndexOf("private void Keep()", StringComparison.Ordinal)
                  - shop.IndexOf("public bool OpenOrder", StringComparison.Ordinal)).Contains("Crime.")
              && Block(work, "private static void Await()").Contains("DealWorkRules.NewCar(_order.Before, Ids, Types, _order.Type, out int count);")
              && InOrder(Block(work, "private static void Await()"), "DealWorkRules.NewCar(", "HandOver(Ids[at]);"),
            "deal work source: the work is paid in one place, after the new car was found, by the shop's own transaction, and nothing is paid at the pages or the press");
        Check(InOrder(Block(work, "private static void HandOver(string vehicleId)"), "Crime.Pay(bill, \"reallife_transaction_garage\")", "build.Spent = bill;", "GarageState.Set(vehicleId, build);",
                "GarageDirector.WalkNow();", "End();", "reallife_dealwork_done"),
            "deal work source: the car is hand-over is pay, then the build with what was spent, then the director's walk, then the order ends and the player is told");
        Check(work.Contains("_armed = false;   // the game refused") && Block(work, "public static void Drop(string why, string noticeKey, Dictionary<string, string> data)").Contains("DealWorkGame.Release();"),
            "deal work source: a purchase the game refused leaves the order standing, and an order that ends gives the showcase and the Buy button back");
        // The shop: no new kind of list, no payment at an order's pages, every read of the car behind the order test.
        Check(Regex.Match(bay, "public enum GarageListKind : byte\\s*\\{([^}]*)\\}").Groups[1].Value.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).SequenceEqual(new[] { "None", "Workshop", "Shop", "Vehicles", "Stand" }),
            "deal work source: the Garage has no new kind of list: an order's pages are the shop's list, which the garage strip already reads");
        string[] carOnly =
        {
            "private VehicleController _car;", "public VehicleController Car => _car;", "_car == null ? \"the car is gone\"", "_car.transform.position", "_car = car;", "_car = null;", "VehicleController car = _car;",
            "GarageTuning.Figures(_car as CarController, build)", "var car = _car as CarController;", "_car.name, _kind, _saved.Write()", "!CanTakeBoxesOff(_car)",
            "_car != null ? _car.vehicleInstance : null", "_car.vehicleType != null ? _car.vehicleType.vehicleTypeName.GetLocalization() : _car.name", "_car != null && _car.vehicleType != null",
            "(_deal != null ? 0 : GarageBridges.ValueAdded(_car.vehicleInstance.id))", "_deal != null ? 0 : GarageBridges.ValueAdded(_car.vehicleInstance.id)", "_deal != null ? OrderWhy()",
            "private DealOrder _deal;"
        };
        var loose = new List<string>();
        foreach (string line in (shop + "\n" + pages).Split('\n'))
        {
            string trimmed = line.Trim();
            if (Regex.IsMatch(trimmed, "\\b_car\\b") && !trimmed.StartsWith("//", StringComparison.Ordinal) && !trimmed.StartsWith("///", StringComparison.Ordinal) && !carOnly.Any(trimmed.Contains) && !trimmed.Contains("_deal"))
            {
                loose.Add(trimmed);
            }
        }
        Check(loose.Count == 0, "deal work source: every read of the shop's car is a car-only path or behind the order test (" + (loose.Count == 0 ? "none left over" : string.Join(" | ", loose)) + ")");
        Check(Block(shop, "private GarageFigures Figs(GarageBuild build)").Replace("\r", string.Empty).Replace("\n", string.Empty).Replace(" ", string.Empty).StartsWith("{if(_deal==null){returnGarageTuning.Figures(_car")
              && Block(shop, "public string ToFigures()").Contains("if (!_open || _deal != null)") && Block(shop, "private void Pay()").Contains("car == null || car.vehicleInstance == null"),
            "deal work source: the figures of an order are the rules', the car's figures test is shut to an order, and paying needs a car");
        Check(Block(shop, "private string OrderWhy()").Contains("!DealWork.Active") && Block(shop, "private string OrderWhy()").Contains("!DealWorkGame.Showing(_deal.Asset)") && Block(shop, "private string OrderWhy()").Contains("LoadScene.isLoading")
              && Block(shop, "private string OrderWhy()").Contains("GarageList.MenuUp"),
            "deal work source: an order's pages close when the option goes off, the purchase panel goes, the city loads or a menu comes up");
        Check(Block(shop, "public bool OpenOrder(DealOrder order, GarageCar look)").Contains("_saved = new GarageBuild();") && Block(shop, "public bool OpenOrder(DealOrder order, GarageCar look)").Contains("_cart = order.Build.Copy();")
              && !Block(shop, "public bool OpenOrder(DealOrder order, GarageCar look)").Contains("View(gm)") && !Block(shop, "public bool OpenOrder(DealOrder order, GarageCar look)").Contains("DragArea()")
              && Block(shop, "public bool OpenOrder(DealOrder order, GarageCar look)").Contains("look.Forget();"),
            "deal work source: an order's pages are priced from a stock car, start from what was kept, have no turntable and show the whole order on the showcase again");
        Check(Block(shop, "private void Keep()").Contains("DealWork.Keep(_cart, Bill());") && pages.Contains("\"reallife_dealwork_list_keep\", true, _keep);") && pages.Contains("_deal != null"),
            "deal work source: the first row of an order keeps it, and the pages say how what the showcase car cannot show will be shown");
        Check(shop.Contains("DealWorkGame.Show(_fitted, _cart);") && shop.Contains("ReferenceEquals(DealWork.Order, deal) && deal.Kept ? deal.Build : _saved"),
            "deal work source: a choice is shown on the showcase car, and leaving the pages shows the order as it was kept, or none");
        // The car on the showcase: one more way to make a GarageCar, never wheels, never handling, the lamps of the showcase's own.
        Check(car.Contains("public static GarageCar OfShowcase(Component showcase, string typeName, CarKind kind)") && car.Contains("car._root = features.transform;") && car.Contains("if (_root == null || build == null)")
              && car.Contains("private CarKind KindNow => _vehicle == null ? _kind : GarageShop.KindOf(_vehicle);") && car.Contains("root.SetParent(_root, false);")
              && looks.Contains("_features.lights.transform") && looks.Contains("go.transform.SetParent(_root, false);") && !car.Contains("_vehicle.name"),
            "deal work source: a showcase car is a GarageCar of its car-features object, whose lamps are its own and whose catch names its own root");
        string show = Block(game, "internal static void Show(GarageCar look, GarageBuild cart)");
        Check(show.Contains("View.Wheels = string.Empty;") && show.Contains("look.Show(View, true, false, false);") && show.Contains("if (!_frameFits)") && show.Contains("View.Glow = -1;")
              && show.Contains("View.Spoiler = View.Rack = View.RoofCargo = View.Bar = false;"),
            "deal work source: the showcase shows looks only, never wheels, and the fitted parts and underglow only where its frame fits the shop's table");
        string measure = Block(game, "private static bool Measure(GarageCar look, string type, out string line)");
        Check(measure.Contains("root.worldToLocalMatrix * body.localToWorldMatrix") && measure.Contains("mesh.bounds") && measure.Contains("DealWorkRules.FrameFits(fit, minZ, maxZ, half, scale.x, scale.y, scale.z)")
              && measure.Contains("root.lossyScale") && game.Contains("Garage check (dealership order): \" + line + \": PASS."),
            "deal work source: the frame is measured once in the space of the object the table's rows are in, from every body mesh, and the check line says what was found");
        Check(Block(game, "internal static void Release()").Contains("_look.Clear();") && Block(game, "internal static void Release()").Contains("DestroyImmediate(_look)")
              && Block(game, "internal static void Release()").Contains("_buy.interactable = true;") && Block(game, "internal static void PanelHidden()").Contains("CityMap.IsOpen")
              && Block(game, "internal static void PanelHidden()").Contains("DealWork.PanelClosed();")
              && InOrder(Block(ModSource(@"Garage\DealWork.cs"), "public static void PanelClosed()"), "_order.Source != DealSource.Showcase", "Await();", "Drop(\"the purchase panel was closed\", null);"),
            "deal work source: ending an order clears the showcase car, destroys its component and gives the Buy button back; a panel the map hides keeps its order, a closed one looks once for the car just bought and then drops it");
        // The button on the game's own panel: a copy of Cancel put beside it, once, on the object the game switches.
        Check(game.Contains("UiClone.Asleep(cancel.gameObject, holder, \"RealLifeOverhaul Custom Work\")") && game.Contains("Transform list = cancel.transform.parent;") && game.Contains("copy.transform.SetParent(list, false);")
              && game.Contains("_panel = panel.AddComponent<DealWorkPanel>();") && game.Contains("UiClone.Rewire(copy.transform, Clicked);") && game.Contains("UiClone.Key(_label, \"reallife_dealwork_button\");"),
            "deal work source: the old interface's button is a copy of the game's Cancel put beside it under the same parent, once per city, on a panel that the component on the game's own panel object follows");
        Check(game.Contains("DealWork.Drop(\"delivery was switched on\", DealWork.Kept ? \"reallife_dealwork_delivery\" : null);") && Block(game, "private static void OnDelivery(bool _)").Contains("PanelShown();") && Block(game, "private static void OnDelivery(bool _)").Contains("if (Delivery())"),
            "deal work source: switching delivery on drops the order with its notice, and off offers the work again");
    }

    private static void DealWorkOption()
    {
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tests = ModSource(@"Garage\GarageDirector.DealTests.cs"), work = ModSource(@"Garage\DealWork.cs");
        Check(settings.Contains("GarageOrderWorkId = \"garage_order_work\";") && settings.Contains("public static bool GarageOrderWork = true;")
              && settings.Contains("GarageOrderWork = Bool(modId, GarageOrderWorkId, GarageOrderWork);"), "deal work source: the option is on by default and read like the others");
        Check(mod.Contains(".AddToggle(Settings.GarageOrderWorkId, \"reallife_garage_order_work\", Settings.GarageOrderWork,") && mod.Contains("\"reallife_dealwork_test_order\", () => GarageDirector.Instance?.TestDealOrder()")
              && mod.Contains("\"reallife_dealwork_test_check\", () => GarageDirector.Instance?.TestDealCheck()"), "deal work source: the option is a toggle on the options page with its two test buttons");
        Check(ModSource(@"Meta\OptionsTree.cs").Contains("S(\"dealership\").Guide(\"garage\").Opt(\"garage_order_work\", \"garage\")")
              && ModSource(@"Meta\FeatureList.Life.cs").Contains("Settings.GarageRoofCargoId, Settings.GarageOrderWorkId)"),
            "deal work source: the options tree gives the option a section of its own (the Custom shop's has ten rows) and the feature list names it");
        Check(work.Contains("public static bool Active => Settings.Garage && Settings.GarageOrderWork && GarageDirector.Working;"),
            "deal work source: the order needs the Garage, its option and a Garage that has not stood down");
        Check(Block(tests, "public void TestDealOrder()").Contains("TestRefusals.Tell(Logger, \"Dealership order\", TestRefusal.NotLoaded);") && Block(tests, "public void TestDealOrder()").Contains("\"reallife_dealwork_test_no_panel\"")
              && Block(tests, "public void TestDealOrder()").Contains("Garage check (dealership order test):") && Block(tests, "public void TestDealCheck()").Contains("Garage check (dealership order test):")
              && Block(tests, "public void TestDealCheck()").Contains("TestRefusal.NotLoaded") && Block(tests, "public void TestDealCheck()").Contains("DealWorkRules.NewCar(before, ids, types, type, out int oneCount)")
              && !Block(tests, "public void TestDealCheck()").Contains("Crime.Pay") && !Block(tests, "public void TestDealCheck()").Contains("GarageState.Set"),
            "deal work source: both tests work when pressed or say why not, write one check line, and the second buys, pays and writes nothing");
        Check(ModSource(@"Core\GameContract.Buy.cs").Contains("CarAsset = Field(") && !ModSource(@"Core\GameContract.cs").Contains("DealWork"), "deal work source: no new line of the game contract: every member read was already there");
    }

    // The interfaces: the kit's button and line, the strip's main card, where the strip stands, the words the kit reads.
    private static void DealWorkInterface()
    {
        Check(UiVehicleBuy.WorkCommand == 617 && UiVehicleBuy.Commands.Contains(UiVehicleBuy.WorkCommand) && UiVehicleBuy.Commands.Distinct().Count() == UiVehicleBuy.Commands.Length,
            "deal work ui: the Custom work button is a command of its own among the purchase panel's");
        UiVehicleBuyModel plain = UiSamples.VehicleBuy(UiWords("en"), "car"), work = UiSamples.VehicleBuy(UiWords("en"), "car_work");
        var s = new UiScene();
        UiVehicleBuy.Lay(s, work, UiFrame.FullMenu(16f / 9f, "Vehicle"), true, UiDefaultKeys.Keyboard);
        int buttons = 0, buys = 0;
        for (int i = 0; i < s.NodeCount; i++)
        {
            buttons += s.Nodes[i].Command == UiVehicleBuy.WorkCommand ? 1 : 0;
            buys += s.Nodes[i].Command == UiVehicleBuy.BuyCommand ? 1 : 0;
        }
        var s2 = new UiScene();
        UiVehicleBuy.Lay(s2, plain, UiFrame.FullMenu(16f / 9f, "Vehicle"), true, UiDefaultKeys.Keyboard);
        int none = 0;
        for (int i = 0; i < s2.NodeCount; i++)
        {
            none += s2.Nodes[i].Command == UiVehicleBuy.WorkCommand ? 1 : 0;
        }
        Check(buttons == 1 && buys == 1 && none == 0 && UiVehicleBuy.Height(work) > UiVehicleBuy.Height(plain) + UiTokens.Control - 1f,
            "deal work ui: a car offered work has one Custom work button and a line over Cancel and Buy, a boat or an unoffered car has none, and the panel grows by the button");
        work.WorkEnabled = false;
        var s3 = new UiScene();
        UiVehicleBuy.Lay(s3, work, UiFrame.FullMenu(16f / 9f, "Vehicle"), true, UiDefaultKeys.Keyboard);
        bool held = false;
        for (int i = 0; i < s3.NodeCount; i++)
        {
            held |= s3.Nodes[i].Command == UiVehicleBuy.WorkCommand && s3.Nodes[i].Disabled;
        }
        Check(held, "deal work ui: with the showcase animation running the button is drawn held");
        Func<string, string> words = k => "<" + k + ">";
        UiGarageCard keep = GarageCardRules.Card(new UiGarageRow { Name = "Keep this order: $900", Detail = "d", ButtonKey = GarageCardRules.KeepKey, Enabled = true }, UiGarageKind.Shop, true, words);
        Check(GarageCardRules.KeepKey == "reallife_dealwork_list_keep" && keep.Main && keep.Button == "<reallife_dealwork_list_keep>" && keep.Enabled,
            "deal work ui: the first row of an order is the strip's one main card with the list's own word");
        string screen = ModSource(@"Ui\Garage\GarageShopScreen.cs"), buy = ModSource(@"Ui\Buy\VehicleBuyScreen.cs");
        Check(screen.Contains("GarageList.Shop != null && GarageList.Shop.BesideBuyPanel") && screen.Contains("_m.Left += UiVehicleBuy.Width + UiTokens.S4;"),
            "deal work ui: the strip of an order stands to the right of the purchase panel, which docks at the top left as the strip does");
        Check(GarageCardRules.IconFor(UiGarageKind.Shop) == UiIcon.Wrench && ModSource(@"Garage\GarageBay.cs").Contains("_owner is GarageShop ? GarageListKind.Shop"),
            "deal work ui: an order's list is the shop's list for the interface: the same kind and the same glyph");
        Check(buy.Contains("case UiVehicleBuy.WorkCommand:") && buy.Contains("DealWork.Offering(") && buy.Contains("DealWorkGame.Clicked();") && buy.Contains("_m.Work = work ? DealWork.ButtonWords() : null;")
              && buy.Contains("_m.WorkLine = work ? DealWork.LineWords() : null;") && buy.Contains(".Append(_m.Work).Append(_m.WorkLine).Append(_m.WorkEnabled)"),
            "deal work ui: the kit's panel presses the same click, and reads the button's words and line with the rest of the panel, laying out again when they change");
        UiScreenDef vehicle = UiScreens.All.First(d => d.Id == "vehicle_purchase"), shopDef = UiScreens.All.First(d => d.Id == "garage_shop");
        string[] vehicleKeys = { "reallife_dealwork_button", "reallife_dealwork_button_kept", "reallife_dealwork_line_none", "reallife_dealwork_line_kept" };
        Check(vehicleKeys.All(k => Array.IndexOf(vehicle.Keys, k) >= 0) && Array.IndexOf(shopDef.Keys, "reallife_dealwork_list_keep") >= 0,
            "deal work ui: the screens' entries name the keys the kit reads, so the screens' texts are all translated");
    }

    private static void DealWorkTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys =
        {
            "reallife_garage_order_work", "reallife_opt_tip_garage_order_work", "reallife_dealwork_button", "reallife_dealwork_button_kept", "reallife_dealwork_line_none", "reallife_dealwork_line_kept",
            "reallife_dealwork_title", "reallife_dealwork_totals", "reallife_dealwork_short", "reallife_dealwork_keep", "reallife_dealwork_keep_none", "reallife_dealwork_keep_note",
            "reallife_dealwork_keep_none_note", "reallife_dealwork_list_keep", "reallife_dealwork_handed_over", "reallife_dealwork_fig_note", "reallife_dealwork_delivery", "reallife_dealwork_done",
            "reallife_dealwork_not_paid", "reallife_dealwork_two_cars", "reallife_dealwork_test_order", "reallife_dealwork_test_check", "reallife_dealwork_test_no_panel",
            "reallife_dealwork_test_order_done", "reallife_dealwork_test_check_pass", "reallife_dealwork_test_check_fail",
            "reallife_opt_sec_dealership"
        };
        bool present = true, limits = true;
        foreach (string key in keys)
        {
            bool has = en.TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text);
            present &= has;
            text = has ? text : string.Empty;
            limits &= text.Length <= 240 && text.IndexOf('—') < 0 && text.IndexOf('–') < 0 && text.IndexOf('!') < 0 && text.IndexOf(';') < 0 && text.IndexOf(" - ", StringComparison.Ordinal) < 0;
        }
        Check(present && limits, "deal work texts: every text is in en, in plain sentences with no dash, exclamation mark or semicolon, a notice within 240 characters");
        string tip = en.TryGetValue("reallife_opt_tip_garage_order_work", out string tipText) ? tipText : string.Empty;
        string label = en.TryGetValue("reallife_garage_order_work", out string labelText) ? labelText : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32 && label.Length > 0 && label.Length <= 60 && label.Split(' ').Length <= 9,
            "deal work texts: the option's tip is within 32 words and 190 characters (" + tip.Length + ") and its label within 9 words and 60 characters");
        Check(en["reallife_dealwork_button_kept"].Contains("{amount}") && en["reallife_dealwork_line_kept"].Contains("{work}") && en["reallife_dealwork_line_kept"].Contains("{total}")
              && en["reallife_dealwork_title"].Contains("{car}") && en["reallife_dealwork_totals"].Contains("{car}") && en["reallife_dealwork_totals"].Contains("{work}") && en["reallife_dealwork_totals"].Contains("{total}")
              && en["reallife_dealwork_short"].Contains("{amount}") && en["reallife_dealwork_keep"].Contains("{amount}") && en["reallife_dealwork_done"].Contains("{car}") && en["reallife_dealwork_done"].Contains("{amount}")
              && en["reallife_dealwork_test_order_done"].Contains("{n}") && en["reallife_dealwork_test_order_done"].Contains("{car}") && en["reallife_dealwork_test_check_fail"].Contains("{why}"),
            "deal work texts: the lines keep the places of their names");
        Check(en.TryGetValue("reallife_guide_garage", out string guide) && guide.Contains("<b>" + en["reallife_dealwork_button"] + "</b>") && guide.Contains("<b>" + en["reallife_garage_order_work"] + "</b>")
              && guide.Contains("<b>" + en["reallife_dealwork_list_keep"] + "</b>") && guide.Contains("{garage_resale}") && guide.Contains("A delivery to a warehouse cannot carry work"),
            "deal work texts: the Guide's page of the custom shop tells of the button, the option and Keep by their own names, the delivery rule and the sale");
        string docs = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\garage.md"));
        string page = File.Exists(docs) ? File.ReadAllText(docs) : string.Empty;
        Check(page.Contains("## Work ordered with a car") && page.Contains("DealWorkRules") && page.Contains("DealWorkGame") && page.Contains("DealWork`") && page.Contains("garage_order_work")
              && page.Contains("OfShowcase") && page.Contains("dealership order"),
            "deal work: the Garage's docs page has its section on work ordered with a car, the files, the showcase car and the option");
        string iface = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\reference\game-interface.md"));
        string face = File.Exists(iface) ? File.ReadAllText(iface) : string.Empty;
        Check(face.Contains("Custom work") && face.Contains("DealWorkGame"), "deal work: the page of the game's own screens the mod touches names the button in the vehicle purchase panel");
    }

    // Stage 2: the same order made at a stand and in the Car Showroom's market: where it is made and ended, the money order at a stand, the way back, the texts.
    private static void DealWorkStands()
    {
        string work = ModSource(@"Garage\DealWork.cs"), stand = ModSource(@"Garage\TwoWheelers.Shop.cs"), cars = ModSource(@"Garage\ModCars.cs"), shop = ModSource(@"Garage\GarageShop.cs");
        string pages = ModSource(@"Garage\GarageShop.Pages.cs"), game = ModSource(@"Garage\DealWorkGame.cs"), dealer = ModSource(@"Economy\Dealer\DealerGame.cs");
        Check(DealWorkRules.WorthAfter(DealSource.Showroom, 3240, 0.5f) == 3240 && DealWorkRules.WorthAfter(DealSource.Stand, 3240, 0.5f) == 1620 && DealWorkRules.WorthAfter(DealSource.Showcase, 3241, 0.5f) == 1620
              && DealWorkRules.WorthAfter(DealSource.Showroom, 0, 0.5f) == 0 && DealWorkRules.WorthAfter(DealSource.Stand, -3, 0.5f) == 0 && (int)DealSource.Showcase == 0,
            "deal work stands: the Car Showroom values the work at the shop's list price and the item panel at the shop's half, none for no work, and the game's dealership is the first source");
        string row = Block(stand, "private void OpenPanel(BikePlace place)");
        Check(row.Contains("DealWork.KeptFor(DealSource.Stand, car.TypeName, 0)") && row.Contains("\"reallife_dealwork_stand_choose\", true, () => ChooseWork(car, place)") && row.Contains("DealWork.Active && DealWorkGame.Standard(car.TypeName")
              && row.Contains("\"reallife_dealwork_stand_with\"") && InOrder(row, "\"reallife_bike_button_buy\", true, () => BuyCar(car));", "\"reallife_dealwork_stand_row\""),
            "deal work stands: each of the mod's cars at a stand has a second row to choose its work, under its Buy row, which says what is kept and the sum");
        string choose = Block(stand, "private void ChooseWork(ModCarDef car, BikePlace place)");
        Check(choose.Contains("DealWork.Begin(DealSource.Stand, car.TypeName") && choose.Contains("order.Back = () => OpenPanel(place);") && choose.Contains("_ordering = true;") && choose.Contains("finally")
              && choose.Contains("_ordering = false;") && choose.Contains("director.Shop.OpenOrder(order, null)") && choose.Contains("DealWork.Drop(\"the order's pages could not be opened\", null);") && choose.Contains("OpenPanel(place);"),
            "deal work stands: Choose opens the order's pages in the stand list's window, keeps the way back to the stand's list, and gives the list back if the pages cannot open");
        Check(Block(stand, "private void ListClosed()").Contains("!_ordering && DealWork.Order != null && DealWork.Order.Source == DealSource.Stand") && Block(stand, "private void ListClosed()").Contains("DealWork.Drop(")
              && stand.Contains("ModCars.Buy(car, place, DealWork.KeptFor(DealSource.Stand, car.TypeName, 0))"),
            "deal work stands: a stand's order ends when the stand's list is left, but not when its own pages take the window, and only the car it was kept for is bought with it");
        string buy = Block(cars, "public static bool Buy(ModCarDef d, BikePlace place, DealOrder order = null)");
        Check(buy.Contains("DealWorkGame.Money() < d.Price + work") && buy.Contains("\"reallife_garage_cannot_afford\"") && buy.Contains("DealWork.BillOf(order)")
              && InOrder(buy, "DealWorkGame.Money() < d.Price + work", "BizBooks.Book(-d.Price", "WholeCar.Spawn(", "if (car == null)", "return false;", "FitWork(d, order, car, work);", "return true;")
              && Count(buy, "Crime.Pay(") == 0 && Count(cars, "Crime.Pay(work,") == 1,
            "deal work stands: the car and the work are both covered before any money moves, the car is paid and made first, and the work is paid only once the car stands");
        string fit = Block(cars, "private static void FitWork(ModCarDef d, DealOrder order, VehicleController car, int work)");
        Check(InOrder(fit, "Crime.Pay(work, \"reallife_transaction_garage\")", "\"reallife_dealwork_not_paid\"", "DealWork.Done(order);", "return;", "DealWork.Fit(id, order.Build, work);", "DealWork.Done(order);", "\"reallife_dealwork_done\"")
              && !Block(buy, "if (car == null)").Contains("Crime.") && !Block(buy, "if (car == null)").Contains("work"),
            "deal work stands: the work is paid with the shop's own transaction and written to the new car's build; a car that could not be made books nothing for the work");
        Check(Block(shop, "private void Keep()").Contains("DealWork.Returned(deal, false);") && Block(shop, "private void ListClosed()").Contains("DealWork.Returned(deal, true);")
              && Block(shop, "private void ListClosed()").Contains("_open && _listClosing == null ? _deal : null") && Block(shop, "public void Tick(GameManager gm)").Contains("DealWork.Drop(why, null);")
              && Block(shop, "private string OrderWhy()").Contains("StandWhy()") && Block(shop, "private string StandWhy()").Contains("the player walked away") && Block(shop, "private string StandWhy()").Contains("Settings.TwoWheelers"),
            "deal work stands: Keep and the pages' own Cancel lead back to where the order was made, a forced close ends the order, and a stand's pages close when the player walks off");
        string back = Block(work, "internal static void Returned(DealOrder deal, bool cancelled)");
        Check(back.Contains("deal.Back = null;") && InOrder(back, "Action back = deal.Back;", "deal.Back = null;", "if (cancelled && !deal.Kept)", "_order = null;", "back?.Invoke();"),
            "deal work stands: the way back is used once, so the list it opens cannot call it again, and a Cancel with nothing kept ends the order");
        Check(Block(work, "public static DealOrder Begin(").Contains("!Active || !DealWorkGame.Standard(type, out CarKind kind") && Block(work, "private static void Away()").Contains("GarageList.Shop != null && GarageList.Shop.IsOrder")
              && Block(work, "private static void Away()").Contains("DealWorkGame.PhoneUp() && Time.unscaledTime - o.Since > AwayGrace") && Block(work, "public static void Tick(GameManager gm)").Contains("Away();")
              && Block(work, "public static void Arm()").Contains("_order.Source != DealSource.Showcase") && Block(work, "public static bool Offering(object asset)").Contains("_order.Source == DealSource.Showcase")
              && Block(work, "public static void PanelClosed()").Contains("if (_order == null || _order.Source != DealSource.Showcase)"),
            "deal work stands: an order of a stand or the showroom is never armed by the game's purchase panel and never ended by it, and ends with its pages and the place they lead back to");
        Check(Block(work, "public static void Keep(GarageBuild cart, int bill)").Contains("if (_order.Source == DealSource.Showcase)") && Block(work, "public static void Fit(string vehicleId, GarageBuild order, int spent)").Contains("build.Spent = spent;")
              && Block(work, "public static void Fit(string vehicleId, GarageBuild order, int spent)").Contains("GarageDirector.WalkNow();") && Count(work, "Crime.Pay(") == 1,
            "deal work stands: only a purchase at the game's dealership takes the snapshot, a hand-over writes what the shop was paid and walks the cars, and the order's owner still pays in one place");
        Check(shop.Contains("public bool BesideBuyPanel => _deal != null && _deal.Source == DealSource.Showcase;") && ModSource(@"Ui\Garage\GarageShopScreen.cs").Contains("GarageList.Shop.BesideBuyPanel")
              && pages.Contains("\"reallife_dealwork_keep_note_showroom\"") && shop.Contains("\"reallife_dealwork_short_here\"") && pages.Contains("DealWorkRules.WorthAfter(_deal.Source, Bill(), GarageCatalogue.Resale)"),
            "deal work stands: the kit's strip stands beside the purchase panel only at the game's dealership, and the pages say what is true at a stand and at the showroom");
        Check(Block(dealer, "public static bool FitOut(DealerListing l, int carPrice, Func<int, int> charge, Action back)").Contains("DealWork.Begin(DealSource.Showroom") && Block(dealer, "public static bool WorkOffered(string type)").Contains("DealWork.Active"),
            "deal work stands: the showroom's order is made through the dealer's one game file, only while the option is on and for a car the shop works on");
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys =
        {
            "reallife_dealwork_stand_row", "reallife_dealwork_stand_none", "reallife_dealwork_stand_kept", "reallife_dealwork_stand_choose", "reallife_dealwork_stand_with", "reallife_dealwork_stand_unready",
            "reallife_dealwork_short_here", "reallife_dealwork_keep_note_showroom", "reallife_dealwork_fitout", "reallife_dealwork_showroom_line", "reallife_dealwork_showroom_worth",
            "reallife_dealwork_showroom_q_buy", "reallife_dealwork_showroom_q_order", "reallife_dealwork_note_bought", "reallife_dealwork_showroom_unready", "reallife_dealwork_test_stand",
            "reallife_dealwork_test_showroom", "reallife_dealwork_test_no_stand", "reallife_dealwork_test_stand_done", "reallife_dealwork_test_showroom_done", "reallife_dealwork_test_showroom_fail", "reallife_dealwork_stock_work"
        };
        bool present = true, limits = true;
        foreach (string key in keys)
        {
            bool has = en.TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text);
            present &= has;
            text = has ? text : string.Empty;
            limits &= text.Length <= 240 && text.IndexOf('\u2014') < 0 && text.IndexOf('\u2013') < 0 && text.IndexOf('!') < 0 && text.IndexOf(';') < 0 && text.IndexOf(" - ", StringComparison.Ordinal) < 0;
        }
        Check(present && limits, "deal work stands: every new text is in en, in plain sentences with no dash, exclamation mark or semicolon, a notice within 240 characters");
        Check(en["reallife_dealwork_stand_row"].Contains("{car}") && en["reallife_dealwork_stand_kept"].Contains("{what}") && en["reallife_dealwork_stand_kept"].Contains("{work}") && en["reallife_dealwork_stand_with"].Contains("{work}")
              && en["reallife_dealwork_stand_with"].Contains("{total}") && en["reallife_dealwork_short_here"].Contains("{amount}") && en["reallife_dealwork_showroom_line"].Contains("{what}")
              && en["reallife_dealwork_showroom_worth"].Contains("{asking}") && en["reallife_dealwork_showroom_q_buy"].Contains("{total}") && en["reallife_dealwork_showroom_q_order"].Contains("{when}")
              && en["reallife_dealwork_showroom_q_order"].Contains("{supplier}") && en["reallife_dealwork_note_bought"].Contains("{price}") && en["reallife_dealwork_test_stand_done"].Contains("{n}")
              && en["reallife_dealwork_test_showroom_done"].Contains("{work}"), "deal work stands: the lines keep the places of their names");
        string guide = en.TryGetValue("reallife_guide_garage", out string g) ? g : string.Empty, dealerGuide = en.TryGetValue("reallife_guide_economy_dealer", out string d) ? d : string.Empty;
        Check(guide.Contains("<b>" + en["reallife_dealwork_stand_choose"] + "</b>") && guide.Contains("<b>" + en["reallife_dealwork_fitout"] + "</b>") && guide.Contains("A delivery to a warehouse cannot carry work")
              && dealerGuide.Contains("<b>" + en["reallife_dealwork_fitout"] + "</b>") && dealerGuide.Contains("<b>" + en["reallife_dealwork_list_keep"] + "</b>") && dealerGuide.Contains("fades with kilometres and condition"),
            "deal work stands: the Guide's pages of the custom shop and of the Car Showroom tell of Choose and Fit out by their own names, what is paid and what it is worth");
        string docs = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\garage.md"));
        string page = File.Exists(docs) ? File.ReadAllText(docs) : string.Empty;
        Check(page.Contains("### At a stand") && page.Contains("### In the Car Showroom") && page.Contains("DealerRules.Work") && page.Contains("DealerWorkChecks") && page.Contains("WorthAfter") && page.Contains("StockCar.Work"),
            "deal work stands: the Garage's docs page tells of the stands and the Car Showroom, their rules and where they are held");
    }

    // What the review of the finished feature found and mended, each held so that the old fault fails it.
    private static void DealWorkMended()
    {
        string work = ModSource(@"Garage\DealWork.cs"), game = ModSource(@"Garage\DealWorkGame.cs"), shop = ModSource(@"Garage\GarageShop.cs"), pages = ModSource(@"Garage\GarageShop.Pages.cs");
        // The money the panel lacks: the rule, then where it is used.
        Check(DealWorkRules.Missing(5000, 4000, 1000) == 0 && DealWorkRules.Missing(4999, 4000, 1000) == 1 && DealWorkRules.Missing(0, 4000, 0) == 4000 && DealWorkRules.Missing(10, 4000, -50) == 3990
              && DealWorkRules.Missing(long.MaxValue / 2, 4000, 1000) == 0 && DealWorkRules.Missing(3000, 24000, 3000) == 24000,
            "deal work mended: what the money lacks for the car and the work together is the sum less the money, never negative, and a negative work counts as none");
        // The game's Interact key buys without the Buy button: the tick arms the order when the showcase animation shows a car was bought, before it takes any snapshot.
        string tick = Block(work, "public static void Tick(GameManager gm)");
        Check(tick.Contains("DealWorkGame.PurchaseRunning") && InOrder(tick, "DealWorkGame.PurchaseRunning", "Arm();", "if (_armed)", "DealWorkGame.Snapshot(_order.Before);")
              && game.Contains("internal static bool PurchaseRunning => PurchaseVehicleUI.IsShowcaseAnimationRunning;"),
            "deal work mended: a car bought with the game's Interact key, which never presses the Buy button, is found too: the tick arms the order from the showcase animation before it takes a snapshot");
        // The Buy button is given back whether or not an order is kept: asked every tick, and at once when an empty order is kept.
        Check(tick.Contains("DealWorkGame.Hold(missing > 0L, missing);") && InOrder(tick, "if (_order.Kept)", "DealWorkGame.Snapshot(_order.Before);", "DealWorkGame.Hold(missing > 0L, missing);")
              && Block(work, "public static void Keep(GarageBuild cart, int bill)").Contains("DealWorkGame.Hold(false, 0L);") && Block(game, "internal static void Hold(bool moneyShort, long missing)").Contains("\"reallife_dealwork_short\""),
            "deal work mended: the Buy button is given back when an empty order is kept, and the player is told how much is missing when it goes dead");
        Check(Block(work, "public static string LineWords()").Contains("ShortBy()") && Block(work, "public static string LineWords()").Contains("\"reallife_dealwork_short\"") && work.Contains("DealWorkRules.Missing(DealWorkGame.Money(), _order.CarPrice, _order.Bill)"),
            "deal work mended: the RLO interface's line under the price says how much is missing");
        // The delivery switch: the game's own listener may set it back, so the switch is read and not the value the call carries.
        string delivery = Block(game, "private static void OnDelivery(bool _)");
        Check(delivery.Contains("if (Delivery())") && !delivery.Contains("if (on)") && game.Contains("_delivery != null && _delivery.isOn"),
            "deal work mended: the delivery listener reads the switch itself, as the game's own listener may have set it back (no warehouse)");
        // A stand's and the showroom's order has no car to look at, and still offers paint.
        string paintable = shop.Substring(shop.IndexOf("private bool Paintable", StringComparison.Ordinal), 200);
        Check(paintable.Contains("_deal != null && _deal.Source != DealSource.Showcase") && paintable.Contains("_fitted != null && _fitted.Paintable") && pages.Contains("_fitted != null ? GarageCar.ToRgb(StockColour()) : -1"),
            "deal work mended: paint and finish are offered at a stand and in the Car Showroom, where there is no car to look at, and the factory swatch is not drawn grey");
        // The showroom's pages show what is taken.
        Check(work.Contains("public Func<int, int> Charge;") && shop.Contains("_deal.Charge(list)") && pages.Contains("GarageText.Money(Charged())") && Block(shop, "private string Info()").Contains("int bill = Charged();")
              && Block(ModSource(@"Economy\Dealer\DealerGame.cs"), "public static bool FitOut(").Contains("order.Charge = charge;")
              && Block(ModSource(@"Economy\Dealer\DealerDirector.Actions.cs"), "public bool FitOut(int listing, string yardPlace)").Contains("DealerRules.WorkCost(list, rep)"),
            "deal work mended: the Car Showroom's order pages show what the showroom pays for the work (the market page's figure), not the shop's list price");
        // One order at a time, said aloud.
        Check(Block(work, "public static DealOrder Begin(").Contains("\"reallife_dealwork_replaced\"") && Block(work, "public static DealOrder Begin(").Contains("old.Kept ?"),
            "deal work mended: beginning an order for another car tells the player that the kept one was let go");
        // The figures page of an order does not send the player to a car they do not own.
        string unknown = Block(pages, "private string UnknownFigure(string nameKey)");
        Check(unknown.Contains("_deal == null ? \"reallife_tuning_fig_unknown\"") && unknown.Contains("\"reallife_dealwork_fig_unknown_off\"") && unknown.Contains("\"reallife_dealwork_fig_unknown\"")
              && !pages.Contains("GarageText.T(\"reallife_tuning_fig_unknown\")"),
            "deal work mended: the figures an order cannot know yet say they are read once the car is the player's, not to sit in the car");
        Dictionary<string, string> en = LocaleFile("en");
        Check(en.TryGetValue("reallife_dealwork_replaced", out string replaced) && replaced.Contains("{car}") && replaced.Length <= 240 && replaced.IndexOf(';') < 0
              && en.TryGetValue("reallife_dealwork_fig_unknown", out string u1) && u1.Length > 0 && en.TryGetValue("reallife_dealwork_fig_unknown_off", out string u2) && u2.Contains("Realistic car performance")
              && en["reallife_opt_tip_garage_order_work"].Contains("stands") && en["reallife_opt_tip_garage_order_work"].Contains("Car Showroom"),
            "deal work mended: the new texts are in en, and the option's tip names the dealership, the stands and the Car Showroom");
        Check(Block(ModSource(@"Economy\Dealer\DealerDirector.WorkTests.cs"), "public void TestWorkOrder()").Contains("DealerRules.PackBuild(q.Build).IndexOf(';') < 0")
              && !Block(ModSource(@"Economy\Dealer\DealerDirector.WorkTests.cs"), "public void TestWorkOrder()").Contains("!string.IsNullOrEmpty(q.Build) && q.Build.IndexOf(';') < 0"),
            "deal work mended: the showroom test asks that a delivery's build line packs without the save's record mark, not that the line in memory has none");
    }
}
