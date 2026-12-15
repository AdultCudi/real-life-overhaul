using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// Roof boxes that add cargo room (the post "Roof cargo", 5 Dec 2026). The game keeps a car's room on its vehicle TYPE, so a car with roof boxes is given a
// copy of its model's type whose name is the model's and "_roofbox": the game finds that name's prefab, icon and collider as the model's (it cuts the name at
// the second underscore), every reader of a type name that compares or looks one up goes through RoofCargoRules.Base, and the save never holds a copy's name.
// Held here: the name rules for every car of the Garage's table (the prefab id surviving the suffix is what the whole feature stands on), which cars take
// boxes and where a box stands on each roof, the room, the take-off rule and when the room is wanted at all, the build line (round trip, an old line, a line
// with boxes and no bars) and the price, and over the sources: nothing per frame, no clone name built or written anywhere but where it should be, the option,
// the tests, the texts, the contract's part and the prop. Offline: run with --roof-cargo (also in the whole run).
internal static partial class Program
{
    private static void RoofCargo()
    {
        string table = ModSource(@"Garage\GarageFit.cs");
        var names = new List<string>(24);
        foreach (Match m in Regex.Matches(table, "\\{ \"([a-z0-9:_]+)\", new CarFit\\("))
        {
            string key = m.Groups[1].Value;
            names.Add(key.StartsWith("reallife:", StringComparison.Ordinal) ? key : "ba:vehicletype_" + key);
        }
        Check(names.Count == 24, "roof cargo: the table of the Garage has its 24 bodies (" + names.Count + ")");

        // The names: a copy's name is the model's and the suffix, comes back to the model's, and is cut at the same underscore for its prefab.
        bool back = true, prefab = true, idem = true, fitSame = true, kindSame = true, seatsSame = true, marked = true;
        foreach (string name in names)
        {
            string clone = RoofCargoRules.CloneName(name);
            back &= RoofCargoRules.Base(clone) == name && RoofCargoRules.Base(name) == name;
            prefab &= clone.Split('_')[1] == name.Split('_')[1] && clone.Split('_').Length == name.Split('_').Length + 1;
            idem &= RoofCargoRules.CloneName(clone) == clone && RoofCargoRules.Base(RoofCargoRules.Base(clone)) == name;
            marked &= RoofCargoRules.IsClone(clone) && !RoofCargoRules.IsClone(name) && clone == name + "_roofbox";
            bool a = GarageFit.TryGet(clone, out CarFit fa), b = GarageFit.TryGet(name, out CarFit fb);
            fitSame &= a && b && fa.RoofFrom == fb.RoofFrom && fa.RoofTo == fb.RoofTo && fa.RoofHalfWidth == fb.RoofHalfWidth && fa.RoofFootHeight == fb.RoofFootHeight;
            var traits = new CarTraits(true, false, 70, 8, false, 1400f);
            CarSpec sa = CarCatalogue.For(clone, traits), sb = CarCatalogue.For(name, traits);
            kindSame &= sa.Kind == sb.Kind && sa.Seconds == sb.Seconds && sa.TopKmh == sb.TopKmh && CarCatalogue.IsGameCar(clone) == CarCatalogue.IsGameCar(name);
            seatsSame &= CarCatalogue.Seats(clone, sa.Kind) == CarCatalogue.Seats(name, sb.Kind) && CarCatalogue.SeatsKnown(clone) == CarCatalogue.SeatsKnown(name);
        }
        Check(back && idem && marked, "roof cargo: a copy's name is the model's and _roofbox, gives the model's back, and a name is never made a copy twice");
        Check(prefab, "roof cargo: the game's prefab id (between the first and the second underscore) is the model's in the copy's name, for all 24 bodies");
        Check(fitSame && kindSame && seatsSame, "roof cargo: a copy's name is read as its model by the body table, the car catalogue, the seats and the game-car test");
        Check(RoofCargoRules.Base(null) == null && RoofCargoRules.CloneName(null) == null && !RoofCargoRules.IsClone(null) && !RoofCargoRules.IsClone("_roofbox")
              && RoofCargoRules.Base("ba:vehicletype_x") == "ba:vehicletype_x", "roof cargo: a null stays null, the bare suffix is no copy, and any other name stays as it is");
        bool modPrefab = true;
        foreach (ModCarDef d in ModCarCatalogue.All)
        {
            modPrefab &= ModCarCatalogue.PrefabKey(RoofCargoRules.CloneName(d.TypeName)) == ModCarCatalogue.PrefabKey(d.TypeName)
                         && ModCarCatalogue.OnDisk(RoofCargoRules.CloneName(d.TypeName)) == d.Donor && ModCarCatalogue.OnDisk(d.TypeName) == d.Donor;
        }
        Check(modPrefab, "roof cargo: a copy of one of the mod's own cars has the car's prefab key and is written as the game car it is built on");
        bool never = true;
        foreach (string name in names)
        {
            never &= !RoofCargoRules.IsClone(ModCarCatalogue.OnDisk(RoofCargoRules.CloneName(name)));
        }
        Check(never, "roof cargo: what the save is written with is never a copy's name, for every body");

        // Which cars take boxes: the cars that take bars and have room to add to, but not the limo, a job's van, a sports car or a truck.
        var expected = new HashSet<string>(StringComparer.Ordinal)
        {
            "ba:vehicletype_bima320", "ba:vehicletype_honzamimic", "ba:vehicletype_mersaidis500", "ba:vehicletype_missamvillian", "ba:vehicletype_petrollsfanton",
            "ba:vehicletype_umcdesert", "ba:vehicletype_umcnunavut", "ba:vehicletype_vordtiaravic", "ba:vehicletype_vordv150",
            "reallife:vehicletype_haldenpip", "reallife:vehicletype_haldenmarlow", "reallife:vehicletype_haldenmarlowestate", "reallife:vehicletype_haldendrover",
            "reallife:vehicletype_haldencarrier", "reallife:vehicletype_haldentarn"
        };
        var got = new HashSet<string>(StringComparer.Ordinal);
        bool noRoom = true, copyEligible = true;
        foreach (string name in names)
        {
            CarKind kind = CarCatalogue.For(name, new CarTraits(true, false, 70, 8, false, 1400f)).Kind;
            if (RoofCargoRules.Eligible(name, kind, 8))
            {
                got.Add(name);
            }
            noRoom &= !RoofCargoRules.Eligible(name, kind, 0);
            copyEligible &= RoofCargoRules.Eligible(RoofCargoRules.CloneName(name), kind, 8) == RoofCargoRules.Eligible(name, kind, 8);
        }
        Check(got.SetEquals(expected), "roof cargo: the 15 bodies that take bars and have room take boxes, no sports car, truck, limousine or job's van (" + got.Count + " of 24)");
        Check(noRoom && copyEligible, "roof cargo: a car with no room to add to is refused, and a copy's name is asked as its model");
        Check(!RoofCargoRules.Eligible("ba:vehicletype_umcdesertdeliveryjob", CarKind.Van, 14) && !RoofCargoRules.Eligible("ba:vehicletype_limo", CarKind.Luxury, 8)
              && !RoofCargoRules.Eligible("ba:vehicletype_electricscooter", CarKind.Untouched, 3) && !RoofCargoRules.Eligible("ba:vehicletype_mersaididash", CarKind.Van, 24)
              && !RoofCargoRules.Eligible(null, CarKind.Saloon, 8) && !RoofCargoRules.Eligible("empiremustanggt:vehicletype_mustanggt", CarKind.Sports, 4),
            "roof cargo: the delivery job's van, the limousine, a scooter, the van the table does not know, nothing and another mod's coupe are refused");
        // A model a private driver contract of the game names is kept from boxes: the driver dialog and the garage drop-off compare the type's name exactly, so a copy would be refused there.
        string named = null;
        foreach (string one in expected)
        {
            named = one;
            break;
        }
        CarKind namedKind = CarCatalogue.For(named, new CarTraits(true, false, 70, 8, false, 1400f)).Kind;
        bool before = RoofCargoRules.Eligible(named, namedKind, 8);
        RoofCargoRules.NameByContract(RoofCargoRules.CloneName(named));
        bool after = RoofCargoRules.Eligible(named, namedKind, 8) || RoofCargoRules.Eligible(RoofCargoRules.CloneName(named), namedKind, 8);
        RoofCargoRules.ForgetContracts();
        Check(before && !after && RoofCargoRules.Eligible(named, namedKind, 8) && !RoofCargoRules.IsNamedByContract(named) && !RoofCargoRules.IsNamedByContract(null),
            "roof cargo: a model a private driver contract names is never given boxes (a copy would be refused where the game compares the name), and nothing is kept once forgotten");
        string roofGame = ModSource(@"Garage\RoofCargoGame.cs");
        Check(roofGame.Contains("PrivateDriverHelpers.GetContracts().Values") && roofGame.Contains("RoofCargoRules.NameByContract(usable[i])") && roofGame.Contains("ReadContracts();")
              && roofGame.IndexOf("ReadContracts();", StringComparison.Ordinal) < roofGame.IndexOf("string model = RoofCargoRules.Base(typeName);", StringComparison.Ordinal),
            "roof cargo: the contracts' lists are read once before any model is asked about, so the shop's row and the walk agree");

        // Where a box stands: on the level roof, over both bars, no wider than the roof, on the bars' feet line.
        bool placed = true, covers = true, wide = true, high = true, inside = true;
        foreach (string name in expected)
        {
            GarageFit.TryGet(name, out CarFit fit);
            bool ok = RoofCargoRules.Layout(fit, out RoofBoxFit box);
            placed &= ok;
            float length = fit.RoofTo - fit.RoofFrom;
            float bar1 = fit.RoofFrom + 0.22f * length, bar2 = fit.RoofTo - 0.22f * length;
            covers &= ok && box.Z - box.Length * 0.5f <= bar1 && box.Z + box.Length * 0.5f >= bar2;
            inside &= ok && box.Z - box.Length * 0.5f >= fit.RoofFrom - 1e-4f && box.Z + box.Length * 0.5f <= fit.RoofTo + 1e-4f && box.Length >= RoofCargoRules.LongestToFit - RoofCargoRules.RoofClearance - 1e-4f;
            wide &= ok && box.Width <= RoofCargoRules.ModelWidth + 1e-4f && box.Width <= 2f * fit.RoofHalfWidth * 0.80f + 1e-4f && box.Width > 0.5f;
            high &= ok && Math.Abs(box.Y - (fit.RoofFootHeight + RoofCargoRules.BarTop)) < 1e-4f && box.Height == RoofCargoRules.ModelHeight && box.ScaleY == 1f;
        }
        Check(placed && inside, "roof cargo: a box has a place on each of the 15 roofs, inside the roof's level part");
        Check(covers, "roof cargo: a box covers both bars on every roof, the short roofs and the vans' long ones alike");
        Check(wide && high, "roof cargo: a box is no wider than its roof allows or its model, stands on the bars' feet line and is never stretched in height");
        var shortRoof = new CarFit(-2f, 2f, 1f, 1.4f, 0f, 0.80f, 1.4f, 0.6f, 1.35f, 1f, 5f, 0.7f, 1f, 0.2f, 0.5f, 0.5f, 0.8f);
        var narrowRoof = new CarFit(-2f, 2f, 1f, 1.4f, -1f, 0.5f, 1.4f, 0.39f, 1.35f, 1f, 5f, 0.7f, 1f, 0.2f, 0.5f, 0.5f, 0.8f);
        Check(!RoofCargoRules.Layout(shortRoof, out _) && !RoofCargoRules.Layout(narrowRoof, out _), "roof cargo: a roof that is too short or too narrow takes no box");
        GarageFit.TryGet("ba:vehicletype_honzamimic", out CarFit mimic);
        RoofCargoRules.Layout(mimic, out RoofBoxFit mimicBox);
        Check(Math.Abs(mimicBox.ScaleX - mimicBox.Width / 0.78f) < 1e-6f && Math.Abs(mimicBox.ScaleZ - mimicBox.Length / 1.60f) < 1e-6f && Math.Abs(mimicBox.Length - 1.28f) < 1e-4f,
            "roof cargo: the modelled box is scaled across and along from its width and length, the Mimic's roof of 1.36 m taking a box of 1.28 m");

        // The room, the take-off rule, and when the room is wanted at all.
        Check(RoofCargoRules.Extra == 4 && RoofCargoRules.Room(8, true) == 12 && RoofCargoRules.Room(8, false) == 8 && RoofCargoRules.Room(20, true) == 24
              && RoofCargoRules.Room(14, true) >= 14 && RoofCargoRules.Room(10, true) >= 14 && RoofCargoRules.Room(12, true) >= 14,
            "roof cargo: boxes add four stacks (a Mimic 8 to 12), and a BIMA 320 or a Tiara Vic with boxes reaches the hustles' 14");
        Check(RoofCargoRules.CanTakeOff(0, 8) && RoofCargoRules.CanTakeOff(8, 8) && !RoofCargoRules.CanTakeOff(9, 8) && !RoofCargoRules.CanTakeOff(12, 8) && RoofCargoRules.CanTakeOff(8, 8),
            "roof cargo: the boxes come off an empty car and a car holding as much as its model does, never one holding more (nothing is ever deleted)");
        bool truth = RoofCargoRules.Wanted(true, true, false, true, true, true);
        foreach (int off in new[] { 0, 1, 2, 3, 4, 5 })
        {
            truth &= !RoofCargoRules.Wanted(off != 0, off != 1, off == 2, off != 3, off != 4, off != 5);
        }
        Check(truth, "roof cargo: the room is wanted only with the Garage and the option on, outside a Going Public session, boxes and bars both in the build and a model that takes them");
        Check(RoofCargoRules.Wanted(true, true, false, true, true, true, false) && !RoofCargoRules.Wanted(true, true, false, true, true, true, true),
            "roof cargo: a car held at the private driver's garage or by the tutorial's lesson is not given the room, whatever else is on");

        // The game compares a type name exactly in places a copy's name is not on the list: the private driver's contracts (read from the game's
        // privatedrivercontracts bundle) and the tutorial's warehouse lesson (the quest bundle QuestWarehouseDriver). The lists are the game's, copied here.
        string[] driverBasic = { "vordv150", "vordtiaravic", "honzamimic" };
        string[] driverPremium = { "vordv150", "vordtiaravic", "honzamimic", "vordpony", "petrollsfanton", "mersaidimgagt", "ferdinand112", "umcnunavut", "bima320", "anselmoaf90",
            "missamvillian", "mersaidis500", "limo" };
        var driverKinds = new Dictionary<string, (CarKind, int)>(StringComparer.Ordinal)
        {
            { "vordv150", (CarKind.Utility, 20) }, { "vordtiaravic", (CarKind.Saloon, 12) }, { "honzamimic", (CarKind.Economy, 8) }, { "vordpony", (CarKind.Sports, 5) },
            { "petrollsfanton", (CarKind.Luxury, 8) }, { "mersaidimgagt", (CarKind.Sports, 5) }, { "ferdinand112", (CarKind.Sports, 3) }, { "umcnunavut", (CarKind.Utility, 18) },
            { "bima320", (CarKind.Saloon, 10) }, { "anselmoaf90", (CarKind.Sports, 3) }, { "missamvillian", (CarKind.Luxury, 8) }, { "mersaidis500", (CarKind.Luxury, 8) }, { "limo", (CarKind.Luxury, 8) }
        };
        bool offList = true;
        int takesBoxes = 0;
        foreach (string id in driverPremium)
        {
            string gameName = "ba:vehicletype_" + id;
            takesBoxes += RoofCargoRules.Eligible(gameName, driverKinds[id].Item1, driverKinds[id].Item2) ? 1 : 0;
            offList &= Array.IndexOf(driverPremium, RoofCargoRules.CloneName(gameName).Replace("ba:vehicletype_", string.Empty)) < 0;   // a copy's name is on no contract's list
        }
        Check(offList && takesBoxes == 8 && driverBasic.Length == 3,
            "roof cargo: eight of the private driver's thirteen cars take boxes and a copy's name is on no contract's list, so the zone must hold the model's name (" + takesBoxes + ")");
        Check(RoofCargoRules.HeldForLesson("ba:vehicletype_umcdesert", true, false) && RoofCargoRules.HeldForLesson(RoofCargoRules.CloneName("ba:vehicletype_umcdesert"), true, false)
              && !RoofCargoRules.HeldForLesson("ba:vehicletype_umcdesert", false, false) && !RoofCargoRules.HeldForLesson("ba:vehicletype_umcdesert", true, true)
              && !RoofCargoRules.HeldForLesson("ba:vehicletype_honzamimic", true, false) && !RoofCargoRules.HeldForLesson(null, true, false)
              && RoofCargoRules.LessonDone == "tutorial_quest_warehouse_driver_objective_2",
            "roof cargo: the starter van keeps its model's name only while the tutorial is on and its warehouse lesson has not read it");
        // The lesson names four vans: only the starter van can carry boxes, so it is the one held (a table change that frees another fails here).
        Check(RoofCargoRules.Eligible("ba:vehicletype_umcdesert", CarKind.Van, 14) && !RoofCargoRules.Eligible("ba:vehicletype_mersaididash", CarKind.Van, 24)
              && !RoofCargoRules.Eligible("ba:vehicletype_freighttruckt1", CarKind.Truck, 60) && !RoofCargoRules.Eligible("ba:vehicletype_deliverytruck", CarKind.Truck, 40),
            "roof cargo: of the four vans the tutorial's warehouse lesson names, only the starter van takes boxes");

        // The build line: round trip, an old line, boxes without bars, and the price.
        var build = new GarageBuild { Spoiler = true, Rack = true, RoofCargo = true, Bar = false, Spent = 4200 };
        string line = build.Write();
        GarageBuild read = GarageBuild.Read(line);
        Check(line.Contains("k=src;") && read.Rack && read.RoofCargo && read.Spoiler && !read.Bar && read.Spent == 4200 && read.Write() == line,
            "roof cargo: the build line carries the boxes as a letter of its k field and reads back whole (" + line + ")");
        GarageBuild old = GarageBuild.Read("p=FF0000;k=srb;v=900");
        GarageBuild unbarred = GarageBuild.Read("k=c;v=100"), partly = GarageBuild.Read("k=sc;v=100");
        Check(old.Rack && !old.RoofCargo && old.Bar && old.Spent == 900 && !unbarred.RoofCargo && !unbarred.Rack && !partly.RoofCargo,
            "roof cargo: a line written before boxes loads as it did, and a line with boxes and no bars reads as without boxes");
        var loose = new GarageBuild { Rack = false, RoofCargo = true };
        Check(!loose.Write().Contains("c") && GarageBuild.Read("v=1;k=r;z=9;c=1").Rack, "roof cargo: a build with boxes and no bars writes no boxes, and a field it does not know is skipped");
        var barsOnly = new GarageBuild { Rack = true };
        Check(!new GarageBuild { Rack = true, RoofCargo = true }.IsStock && barsOnly.Copy().Rack && new GarageBuild { Rack = true, RoofCargo = true }.Copy().RoofCargo
              && new GarageBuild().IsStock, "roof cargo: a build with boxes is not stock, and a copy keeps them");
        var unlooked = new GarageBuild();
        unlooked.TakeUnlooked(new GarageBuild { Rack = true, RoofCargo = true, Spent = 50 });
        Check(unlooked.RoofCargo && !unlooked.Rack && unlooked.Spent == 50, "roof cargo: with the looks off the room stays (capacity is not a look) and the bars' look is off");
        bool prices = true;
        foreach (CarKind kind in new[] { CarKind.Economy, CarKind.Saloon, CarKind.Utility, CarKind.Van, CarKind.Luxury })
        {
            int expect = (int)(Prices.At(1500f * GarageCatalogue.BodyFactor(kind)) / 10f + 0.5f) * 10;
            prices &= GarageCatalogue.RoofPrice(kind) == expect && GarageCatalogue.RoofPrice(kind) > GarageCatalogue.RackPrice;
            var none = new GarageBuild();
            var both = new GarageBuild { Rack = true, RoofCargo = true };
            var bars = new GarageBuild { Rack = true };
            prices &= GarageCatalogue.Price(none, both, kind, true) == GarageCatalogue.RackPrice + GarageCatalogue.RoofPrice(kind)
                      && GarageCatalogue.Price(bars, both, kind, true) == GarageCatalogue.RoofPrice(kind)
                      && GarageCatalogue.Price(both, bars, kind, true) == GarageCatalogue.RemovalPrice
                      && GarageCatalogue.Price(both, none, kind, true) == GarageCatalogue.RemovalPrice * 2 && GarageCatalogue.Price(both, both, kind, true) == 0;
        }
        Check(prices, "roof cargo: boxes cost 1,500 times the body's factor at today's prices on top of the bars, and each way of changing the build is billed as fitted or taken off");
        Check(GarageCatalogue.RoofPrice(CarKind.Economy) == 1500 && GarageCatalogue.RoofPrice(CarKind.Saloon) == 1800 && GarageCatalogue.RoofPrice(CarKind.Utility) == 2100
              && GarageCatalogue.RoofPrice(CarKind.Van) == 2250 && GarageCatalogue.RoofPrice(CarKind.Luxury) == 3000, "roof cargo: 1,500 on an economy car, 1,800 a saloon, 2,100 a utility, 2,250 a van, 3,000 a luxury car");
        var rng = new Random(5);
        bool trips = true;
        for (int i = 0; i < 200; i++)
        {
            var b = new GarageBuild { Spoiler = rng.Next(2) == 0, Rack = rng.Next(2) == 0, Bar = rng.Next(2) == 0, RoofCargo = rng.Next(2) == 0, Spent = rng.Next(100000) };
            GarageBuild r = GarageBuild.Read(b.Write());
            trips &= r.Spoiler == b.Spoiler && r.Rack == b.Rack && r.Bar == b.Bar && r.RoofCargo == (b.RoofCargo && b.Rack) && r.Spent == b.Spent;
        }
        Check(trips, "roof cargo: 200 builds of every mix of bars and boxes write and read back (boxes without bars read as none)");

        RoofCargoSources();
        RoofCargoTexts();
    }

    private static void RoofCargoSources()
    {
        string rules = ModSource(@"Garage\RoofCargoRules.cs"), game = ModSource(@"Garage\RoofCargoGame.cs"), director = ModSource(@"Garage\GarageDirector.cs");
        foreach (string source in new[] { rules, game })
        {
            Check(!source.Contains("void Update(") && !source.Contains("void LateUpdate(") && !source.Contains("void FixedUpdate(") && !source.Contains("using System.Linq")
                  && !source.Contains("Harmony") && !source.Contains("FindObjectsOfType") && !source.Contains("FindObjectsByType") && !source.Contains("Resources.FindObjectsOfTypeAll"),
                "roof cargo source: nothing per frame, no LINQ, no Harmony and no search of the scene");
        }
        Check(!rules.Contains("using UnityEngine") && !rules.Contains("using BAModAPI") && !rules.Contains("Vehicles.VehicleTypes") && rules.Contains("COST: nothing per frame")
              && game.Contains("COST: nothing per frame"), "roof cargo source: the rules know no Unity or game type, and both summaries say what they cost per frame");
        Check(!game.Contains("modData") && !game.Contains("SaveGameManager.Save") && !game.Contains("\"_roofbox\""),
            "roof cargo source: the game file writes nothing to a save and names the suffix only through the rules");
        // No other source builds or tests a copy's name by its text.
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        var stray = new List<string>();
        foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            if (!file.EndsWith("RoofCargoRules.cs", StringComparison.Ordinal) && File.ReadAllText(file).Contains("_roofbox"))
            {
                stray.Add(System.IO.Path.GetFileName(file));
            }
        }
        Check(stray.Count == 0, "roof cargo source: no source but the rules names the copy's suffix" + (stray.Count > 0 ? " (" + string.Join(", ", stray) + ")" : string.Empty));
        Check(game.Contains("public static bool On => Settings.Garage && Settings.GarageRoofCargo && !GoingPublic.InSession && !_stoodDown;"),
            "roof cargo source: the room is wanted only with the Garage and the option on, outside a Going Public session, and not once stood down");
        string wants = Block(game, "public static bool Wants(string vehicleId, string typeName)");
        Check(InOrder(wants, "if (!On)", "GarageState.Of(vehicleId)", "build.RoofCargo", "build.Rack", "RoofCargoRules.Wanted(", "Takes(ModelOf(typeName))", "AtDriversGarage(vehicleId)", "LessonHolds(typeName)"),
            "roof cargo source: a car's room is asked of its build (boxes and bars) and of its model, after the option and the session, and never of a car held at the private driver's garage or by the lesson");
        Check(Block(game, "public static bool AtDriversGarage(string vehicleId)").Contains("PrivateDriverGarageTrigger.IsActive")
              && Block(game, "public static bool LessonHolds(string typeName)").Contains("TutorialHelper.IsTutorialEnabled()")
              && Block(game, "public static bool LessonHolds(string typeName)").Contains("CompletedQuestEntries.Contains(RoofCargoRules.LessonDone)")
              && InOrder(Block(game, "public static void Frame(GameManager gm)"), "PrivateDriverGarageTrigger.IsActive", "_atDriver = at;", "Align(seat);")
              && Block(director, "private void OnUpdate()").Contains("RoofCargoGame.Frame(gm);"),
            "roof cargo source: the car in the private driver's zone is given its model's name the frame the zone goes active, and the starter van is held while the tutorial's lesson is open");
        Check(Block(ModSource(@"Garage\GarageShop.Pages.cs"), "private void RoofRow(TravelList list, string type)").Contains("RoofCargoGame.LessonHolds(type) ? \"reallife_garage_roof_lesson\""),
            "roof cargo source: the shop's row says why the starter van takes no boxes while the lesson is open");
        string walk = Block(director, "private void Slow(GameManager gm)");
        Check(InOrder(walk, "GoingPublic.MineVehicle(vehicle)", "RoofCargoGame.Align(vehicle)", "GarageCar.Of(vehicle, build != null)")
              && InOrder(walk, "RoofCargoGame.AlignInstances(save)", "RoofCargoGame.Texts();") && walk.Contains("int roofStamp = RoofCargoGame.Stamp;"),
            "roof cargo source: the walk gives the player's own cars their type once a second, the save's vehicles theirs when the builds, the option or a session change, and the texts follow the language");
        Check(game.Contains("(Settings.GarageRoofCargo ? 1 : 0) + (GoingPublic.InSession ? 2 : 0) + (Settings.Garage ? 4 : 0);"),
            "roof cargo source: the Garage switched off and on again moves the stamp, so the vehicles of the save that no car in the world stands for are given their room again");
        Check(InOrder(walk, "if (roofStamp != _roofStamp && !ModCars.Waiting)", "_roofStamp = roofStamp;", "RoofCargoGame.AlignInstances(save)"),
            "roof cargo source: the stamp of the instance pass is taken only when the pass can run, not in the window of a save's write where it does nothing");
        Check(Block(director, "public static void LetGo()").Contains("RoofCargoGame.RevertAll(SaveGameManager.Current);")
              && Block(director, "private void PutEverythingBack(bool leaving)").Contains("RoofCargoGame.RevertAll(SaveGameManager.Current);"),
            "roof cargo source: the Garage letting go, switching itself off or leaving the city gives every car its model's type back");
        Check(Block(game, "private static void StandDown(string why)").Contains("RevertAll(") && game.Contains("GameContract.RoofCargo.Off") && game.Contains("RegisterModVehicleType(copy)")
              && game.Contains("Instantiate(model)") && game.Contains("DontUnloadUnusedAsset"), "roof cargo source: a type the game would not take stands the feature down with its cars given back; a copy is made from the model's own and kept");
        Check(game.Contains("RoofCargoRules.CloneName(model.vehicleTypeName)") && game.Contains("copy.maxCargoCapacity = RoofCargoRules.Room(model.maxCargoCapacity, true);")
              && Block(game, "private static void SetController(VehicleController car, bool want)").Contains("car.vehicleType = type;")
              && Block(game, "private static void SetInstance(VehicleInstance instance, bool want)").Contains("instance.vehicleTypeName = copy.vehicleTypeName;"),
            "roof cargo source: the copy has the model's room and four more, and both of a car's ways to know its type are set, the instance's only to a name the game can look up");
        Check(InOrder(Block(game, "private static void SetInstance(VehicleInstance instance, bool want)"), "TypeFor(model)", "instance.vehicleTypeName = copy.vehicleTypeName;"),
            "roof cargo source: a copy is registered before any car is given its name");
        string save = Block(ModSource(@"Garage\ModCars.cs"), "private static void OnSave()");
        Check(InOrder(save, "RoofCargoRules.Base(v.vehicleTypeName)", "ModCarCatalogue.OnDisk(named)", "ModCarCatalogue.Find(named) != null", "PendingTypes.Add(v.vehicleTypeName);", "v.vehicleTypeName = disk;")
              && save.Contains("new CarStandIn(v.id, named, disk)"),
            "roof cargo source: the save writes a car with boxes as its model (or the game car a car of the mod's is built on) and puts the copy's name back after the write");
        Check(Block(ModSource(@"Garage\ModCarCatalogue.cs"), "public static string OnDisk(string typeName)").Contains("RoofCargoRules.Base(typeName)"),
            "roof cargo source: the name a vehicle is written under is read through the rules' Base");
        Check(Block(ModSource(@"Garage\GarageFit.cs"), "public static bool TryGet(").Contains("RoofCargoRules.Base(vehicleTypeName)")
              && Block(ModSource(@"Driving\CarCatalogue.cs"), "public static CarSpec For(").Contains("RoofCargoRules.Base(typeName)")
              && Block(ModSource(@"Driving\CarCatalogue.cs"), "public static int Seats(").Contains("RoofCargoRules.Base(typeName)")
              && Block(ModSource(@"Driving\CarCatalogue.cs"), "public static bool SeatsKnown(").Contains("RoofCargoRules.Base(typeName)")
              && Block(ModSource(@"Driving\CarCatalogue.cs"), "public static bool IsGameCar(").Contains("RoofCargoRules.Base(typeName)"),
            "roof cargo source: the central readers of a type name (the body table and the car catalogue) read a copy's as its model's");
        // The copies are registered with the game as mod types, so every walk over the game's vehicle type names must leave them out: they are no model to sell and no other mod's car.
        Check(Block(ModSource(@"Economy\Dealer\DealerGame.cs"), "public static void Models(").Contains("|| RoofCargoRules.IsClone(names[i]))")
              && Block(ModSource(@"Garage\OtherCars.cs"), "private static List<string> Foreign()").Contains("!RoofCargoRules.IsClone(all[i])"),
            "roof cargo source: the showroom's list of models and the search for other mods' cars leave a roof-box copy of a type out");
        string everyWalk = string.Empty;
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        foreach (string file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            if (File.ReadAllText(file).Contains("GetVehicleTypeNames()") && !file.EndsWith("DealerGame.cs", StringComparison.Ordinal) && !file.EndsWith("OtherCars.cs", StringComparison.Ordinal))
            {
                everyWalk += " " + System.IO.Path.GetFileName(file);
            }
        }
        Check(everyWalk.Length == 0, "roof cargo source: no other code walks the game's vehicle type names, where a copy would show as a model" + everyWalk);
        // Every reader of a type name that compares it, looks it up, stores it or draws its picture goes through Base.
        string[,] sites =
        {
            { @"Economy\Banking\Desk\CreditDesk.Finance.cs", "string model = RoofCargoRules.Base(v.vehicleTypeName);" },
            { @"Economy\Estate\EstateDirector.Trade.cs", "Type = RoofCargoRules.Base(v.vehicleTypeName)" },
            { @"Economy\Estate\EstateGame.Trade.cs", "type = RoofCargoRules.Base(type);" },
            { @"Economy\Dealer\CarStandRules.cs", "stood = RoofCargoRules.Base(stood);" },
            { @"RivalsSeen\SeenGame.cs", "RoofCargoRules.Base(car.vehicleInstance.vehicleTypeName)" },
            { @"Garage\GarageSaleGame.cs", "RoofCargoRules.Base(vehicle.vehicleType.vehicleTypeName)" },
            { @"Home\Household\HouseholdGame.cs", "return RoofCargoRules.Base(c.Car.VehicleType != null" },
            { @"Ui\Buy\ItemPanelKit.cs", "string type = RoofCargoRules.Base(" },
            { @"Ui\World\PrivateDriverKit.cs", "string model = RoofCargoRules.Base(v.vehicleTypeName);" },
            { @"Driving\VehicleTow.cs", "GetVehicleColliderCenterAndSize(RoofCargoRules.Base(" },
            { @"Transport\BusZones.Cars.cs", "GetVehicleColliderCenterAndSize(RoofCargoRules.Base(" },
            { @"Driving\Sound\CarSoundGame.cs", "RoofCargoRules.Base(car.vehicleType.vehicleTypeName)" },
            { @"Driving\CarMeasure.cs", "RoofCargoRules.Base(car.vehicleType.vehicleTypeName)" },
        };
        bool all = true;
        string missing = string.Empty;
        for (int i = 0; i < sites.GetLength(0); i++)
        {
            bool has = ModSource(sites[i, 0]).Contains(sites[i, 1]);
            all &= has;
            missing += has ? string.Empty : " " + sites[i, 0];
        }
        Check(all, "roof cargo source: every place that compares, stores or draws a vehicle's type by its name reads the model's name" + missing);
        // The shop and the car: the row, the cart's rules, the payment, the drawing.
        string pages = ModSource(@"Garage\GarageShop.Pages.cs"), shop = ModSource(@"Garage\GarageShop.cs"), car = ModSource(@"Garage\GarageCar.cs");
        string row = Block(pages, "private void RoofRow(TravelList list, string type)");
        Check(InOrder(row, "GarageFit.Roof(type, _kind, room)", "RoofCargoGame.Offered", "GoingPublic.InSession", "CanTakeBoxesOff(_car)", "_cart.RoofCargo = !on;", "_cart.Rack |= !on;")
              && row.Contains("reallife_garage_roof_off") && row.Contains("reallife_garage_roof_session") && row.Contains("reallife_garage_roof_full") && row.Contains("reallife_garage_roof_detail")
              && row.Contains("reallife_garage_roof_needs_bars"), "roof cargo source: the Body page's row refuses in the row itself (no fit, option off, a session, the car too full), fits the bars with the boxes, and says the room");
        Check(pages.Contains("_cart.RoofCargo &= _cart.Rack;") && pages.Contains("RoofRow(list, type);") && pages.Contains("Fitted(_cart.RoofCargo && _cart.Rack, \"reallife_garage_body_roof\");")
              && pages.Contains("\"reallife_garage_cargo_figure\""), "roof cargo source: taking the bars off takes the boxes off, the main page's body line and the figures page name the boxes and the room");
        string pay = Block(shop, "private void Pay()");
        Check(InOrder(pay, "_saved.RoofCargo && !_cart.RoofCargo && !CanTakeBoxesOff(car)", "reallife_garage_roof_full", "return;", "int bill = Bill();", "Crime.Pay(bill"),
            "roof cargo source: paying refuses taking boxes off a car holding too much before anything is paid, with the notice");
        Check(Block(shop, "public static GarageBuild RandomBuild(VehicleController car)").Contains("build.RoofCargo = build.Rack && RoofCargoGame.Offered && GarageFit.Roof(type, kind,"),
            "roof cargo source: the free test build gets boxes only where they fit");
        Check(car.Contains("bool roof = build.RoofCargo && build.Rack && RoofCargoGame.On;") && car.Contains("roof != _partRoof") && car.Contains("Modelled(\"car_roof_box\", root, new Vector3(0f, box.Y, box.Z)")
              && car.Contains("\"Roof box lid\"") && car.Contains("_partSpoiler = _partRack = _partBar = _partRoof = false;"),
            "roof cargo source: the car draws the modelled box (or a shell and a lid of plain shapes while the prop is not in the bundle), only with the option on and outside a session, and clears it");
        Check(ModSource(@"Garage\GarageSummary.cs").Contains("build.RoofCargo && build.Rack"), "roof cargo source: My vehicles lists the boxes beside the bars");
        // The option, the tests, the contract.
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(settings.Contains("GarageRoofCargoId = \"garage_roof_cargo\";") && settings.Contains("public static bool GarageRoofCargo = true;")
              && settings.Contains("GarageRoofCargo = Bool(modId, GarageRoofCargoId, GarageRoofCargo);"), "roof cargo source: the option is on by default and read like the others");
        Check(mod.Contains(".AddToggle(Settings.GarageRoofCargoId, \"reallife_garage_roof_cargo\", Settings.GarageRoofCargo,") && mod.Contains("\"reallife_garage_test_roof\", () => GarageDirector.Instance?.TestRoofBoxes()")
              && mod.Contains("\"reallife_garage_test_roof_save\", () => GarageDirector.Instance?.TestRoofSave()") && mod.Contains("\"reallife_garage_test_roof_off\", () => GarageDirector.Instance?.TestRoofOff()"),
            "roof cargo source: the option is a toggle on the options page with its three test buttons");
        Check(ModSource(@"Meta\OptionsTree.cs").Contains("\"garage_mod_cars\", \"garage_roof_cargo\")") && ModSource(@"Meta\FeatureList.Life.cs").Contains("Settings.GarageModCarsId, Settings.GarageRoofCargoId)")
              && ModSource(@"Meta\FeatureList.Life.cs").Contains(".Fact(\"roof_cargo_extra\"") && ModSource(@"Meta\FeatureList.Life.cs").Contains(".Fact(\"roof_cargo_price\""),
            "roof cargo source: the options tree, the feature list and the Guide's two facts name the option");
        string tests = ModSource(@"Garage\GarageDirector.Tests.cs");
        Check(Block(tests, "public void TestRoofBoxes()").Contains("TestRefusals.Tell(Logger, \"Roof boxes\", why, 20, detail);") && Block(tests, "public void TestRoofBoxes()").Contains("Roof cargo check (car):")
              && Block(tests, "public void TestRoofBoxes()").Contains("\"reallife_garage_test_roof_none\"") && Block(tests, "public void TestRoofSave()").Contains("Roof cargo check (save):")
              && Block(tests, "public void TestRoofSave()").Contains("\"reallife_garage_test_roof_save_none\"") && Block(tests, "public void TestRoofOff()").Contains("Roof cargo check (off):")
              && Block(tests, "public void TestRoofOff()").Contains("RoofCargoRules.CanTakeOff(held, room)"),
            "roof cargo source: the three tests each work when pressed or say why not, and write one check line");
        Check(!Block(tests, "public void TestRoofBoxes()").Contains("before == model.maxCargoCapacity") && Block(tests, "public void TestRoofBoxes()").Contains("after == model.maxCargoCapacity + RoofCargoRules.Extra"),
            "roof cargo source: the test of fitting boxes holds the room at the end, so a car that already wears boxes passes it again");
        Check(ModSource(@"Core\GameContract.cs").Contains("ContractBook.Part(\"roof_cargo\", \"garage\"") && ModSource(@"Core\GameContract.cs").Contains("RoofRoom = Optional(Field(RoofCargo, Game, \"Vehicles.VehicleTypes.VehicleType\", \"maxCargoCapacity\"")
              && ModSource(@"Core\GameContract.cs").Contains("RoofTypeLookup = Optional(StaticMethod(RoofCargo,"), "roof cargo source: the game contract names the part and the members it reads");
        // The prop.
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\PropAssets\models\car_roof_box"));
        Check(File.Exists(System.IO.Path.Combine(folder, "car_roof_box.glb")) && File.Exists(System.IO.Path.Combine(folder, "car_roof_box.json")), "roof cargo: the roof box's model and its settings are in PropAssets/models/car_roof_box");
        string setting = File.Exists(System.IO.Path.Combine(folder, "car_roof_box.json")) ? File.ReadAllText(System.IO.Path.Combine(folder, "car_roof_box.json")) : string.Empty;
        Check(setting.Contains("\"budget\": 600") && setting.Contains("\"material\": \"lit\"") && setting.Contains("underside"), "roof cargo: the roof box's settings give its budget, its material and its pivot");
    }

    private static void RoofCargoTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys =
        {
            "reallife_garage_body_roof", "reallife_garage_roof_detail", "reallife_garage_roof_needs_bars", "reallife_garage_roof_session", "reallife_garage_roof_off", "reallife_garage_roof_full", "reallife_garage_roof_lesson",
            "reallife_garage_cargo_figure", "reallife_garage_unit_stacks", "reallife_garage_roof_cargo", "reallife_opt_tip_garage_roof_cargo", "reallife_garage_test_roof",
            "reallife_garage_test_roof_save", "reallife_garage_test_roof_off", "reallife_garage_test_roof_none", "reallife_garage_test_roof_done", "reallife_garage_test_roof_fail",
            "reallife_garage_test_roof_save_none", "reallife_garage_test_roof_save_pass", "reallife_garage_test_roof_save_fail", "reallife_garage_test_roof_off_done",
            "reallife_garage_test_roof_off_none", "reallife_contract_part_roof_cargo"
        };
        bool present = true, limits = true;
        foreach (string key in keys)
        {
            bool has = en.TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text);
            present &= has;
            text = has ? text : string.Empty;
            limits &= text.Length <= 240 && text.IndexOf('—') < 0 && text.IndexOf('–') < 0 && text.IndexOf('!') < 0 && text.IndexOf(';') < 0 && text.IndexOf(" - ", StringComparison.Ordinal) < 0;
        }
        Check(present && limits, "roof cargo texts: every text is in en, in plain sentences with no dash, exclamation mark or semicolon, a notice within 240 characters");
        string tip = en.TryGetValue("reallife_opt_tip_garage_roof_cargo", out string tipText) ? tipText : string.Empty;
        string label = en.TryGetValue("reallife_garage_roof_cargo", out string labelText) ? labelText : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32 && label.Length > 0 && label.Length <= 60 && label.Split(' ').Length <= 9,
            "roof cargo texts: the option's tip is within 32 words and 190 characters (" + tip.Length + ") and its label within 9 words and 60 characters");
        Check(en.TryGetValue("reallife_garage_roof_detail", out string detail) && detail.Contains("{extra}") && detail.Contains("{total}")
              && en.TryGetValue("reallife_garage_roof_full", out string full) && full.Contains("{stacks}") && full.Contains("{room}")
              && en.TryGetValue("reallife_garage_test_roof_done", out string done) && done.Contains("{car}") && done.Contains("{from}") && done.Contains("{to}")
              && en.TryGetValue("reallife_garage_test_roof_off_done", out string off) && off.Contains("{car}") && off.Contains("{to}")
              && en.TryGetValue("reallife_garage_test_roof_save_pass", out string pass) && pass.Contains("{n}") && en.TryGetValue("reallife_garage_unit_stacks", out string unit) && unit.Contains("{n}"),
            "roof cargo texts: the notices and the row keep their places");
        Check(en.TryGetValue("reallife_guide_garage", out string guide) && en.TryGetValue("reallife_garage_body_roof", out string name) && guide.Contains("<b>" + name + "</b>")
              && guide.Contains("{roof_cargo_extra}") && guide.Contains("{roof_cargo_price}") && guide.Contains("Going Public session"),
            "roof cargo texts: the Guide's page of the custom shop tells of the boxes by their own name, the room and the price from the code's facts, and the session rule");
        Check(guide.Contains("braking, weight, cargo room, ride height and grip."), "roof cargo texts: the Guide lists the figures in the order of the Figures page, cargo room after weight");
        string docs = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\garage.md"));
        string page = File.Exists(docs) ? File.ReadAllText(docs) : string.Empty;
        Check(page.Contains("## Roof boxes and the room of a car") && page.Contains("RoofCargoRules") && page.Contains("RoofCargoGame") && page.Contains("car_roof_box") && page.Contains("garage_roof_cargo"),
            "roof cargo: the Garage's docs page has its section on roof boxes, the files and the prop and the option");
    }
}
