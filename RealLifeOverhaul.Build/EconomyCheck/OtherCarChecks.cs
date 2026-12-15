using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using RealLifeOverhaul;

// The cars other mods brought, at the Car Showroom (11 Dec 2026, a player's suggestion: "if the mod could recognize other modded cars on the market that would
// be heavenly"; the owner: "it involves shaders to match, else cars come out broken looking"). The showroom used to leave every vehicle type of another mod out,
// because the game remaps a mod car's shaders in one spawn path only and makes the car again from the save without them. Now the Garage reads each such car once a
// load behind the loading screen, matches its materials to the game's own shaders on the one prefab every spawn path copies, and stocks the car only when it can be
// stood and painted as the game's own cars are. Held here: the rules (what is a car, what fits a place of the lot, what is painted, which twelve are chosen and that
// the choice is the same on every machine), the plain name a car gets where its mod ships no words, the log's line, the sources that keep the showroom's list, its
// purchases and its arrivals behind the one question, the swaps that are put back, and the option, texts and tests. Offline: run with --other-cars.
internal static partial class Program
{
    private static void OtherCarsShowroom()
    {
        // The constants have their reasons and stay inside what the showroom's lot and the game's cars span.
        string dealerGame = ModSource(@"Economy\Dealer\DealerGame.cs");
        Check(OtherCarRules.PriceLeast == 1000 && dealerGame.Contains("t.price < 1000f"), "other cars: the least price is the showroom's own floor, under which the game's cars are not stocked either");
        int dearest = 0;
        foreach (var g in CarsOfTheGame)
        {
            dearest = Math.Max(dearest, g.Price);
        }
        Check(OtherCarRules.PriceMost > dearest * 4 && OtherCarRules.PriceMost <= 10000000, "other cars: the most price (" + OtherCarRules.PriceMost + ") is well above the game's dearest car (" + dearest + ") and no typo's size");
        Check(OtherCarRules.LengthMost <= RealLifeOverhaul.Economy.Dealership.DealerCatalogue.SpotDepth / 100f + 0.3f
              && OtherCarRules.WidthMost <= RealLifeOverhaul.Economy.Dealership.DealerCatalogue.SpotWidth / 100f + 0.3f
              && OtherCarRules.LengthLeast < OtherCarRules.LengthMost && OtherCarRules.WidthLeast < OtherCarRules.WidthMost && OtherCarRules.LengthMost > OtherCarRules.WidthMost,
            "other cars: a body that passes fits a place of the lot to within 0.3 m (length " + OtherCarRules.LengthMost + " of " + RealLifeOverhaul.Economy.Dealership.DealerCatalogue.SpotDepth
            + " cm, width " + OtherCarRules.WidthMost + " of " + RealLifeOverhaul.Economy.Dealership.DealerCatalogue.SpotWidth + " cm)");
        Check(OtherCarRules.ModelsMost * 3 <= OtherCarRules.ModelsMost + ModCarCatalogue.All.Length + CarsOfTheGame.Length,
            "other cars: " + OtherCarRules.ModelsMost + " models of other mods are at most a third of the market with the game's " + CarsOfTheGame.Length + " and the mod's own " + ModCarCatalogue.All.Length);

        // Fit: a good car passes; each fact alone rules it out with its own verdict, in the order the verdicts are told.
        OtherCarFacts good = OtherGood();
        Check(OtherCarRules.Fit(good) == OtherCarVerdict.Offered, "other cars: a motor car with a prefab, a controller, a body and a size that fits is offered");
        Check(OtherFit(g => g.Carried = true) == OtherCarVerdict.NotACar && OtherFit(g => g.Motor = false) == OtherCarVerdict.NotACar && OtherFit(g => g.Untouched = true) == OtherCarVerdict.NotACar
              && OtherFit(g => g.DeliveryJob = true) == OtherCarVerdict.NotACar && OtherFit(g => g.Price = 999) == OtherCarVerdict.NotACar && OtherFit(g => g.Price = 0) == OtherCarVerdict.NotACar
              && OtherFit(g => g.Price = -5) == OtherCarVerdict.NotACar && OtherFit(g => g.Price = float.NaN) == OtherCarVerdict.NotACar,
            "other cars: a hand vehicle or scooter, a thing with no tank, a truck, a delivery job's car and a price under the floor (or none) are not cars the showroom stocks");
        Check(OtherFit(g => g.Price = 1000) == OtherCarVerdict.Offered && OtherFit(g => g.Price = OtherCarRules.PriceMost) == OtherCarVerdict.Offered
              && OtherFit(g => g.Price = OtherCarRules.PriceMost + 1) == OtherCarVerdict.TooDear && OtherFit(g => g.Price = float.PositiveInfinity) == OtherCarVerdict.TooDear,
            "other cars: the price edges are the floor and the most, both inside");
        Check(OtherFit(g => g.Prefab = false) == OtherCarVerdict.NoPrefab && OtherFit(g => g.Controller = false) == OtherCarVerdict.NoController && OtherFit(g => g.Looks = false) == OtherCarVerdict.NoBody
              && OtherFit(g => g.BodyKnown = false) == OtherCarVerdict.NoBody, "other cars: no prefab, no controller and no body each give their own verdict");
        Check(OtherFit(g => { g.Length = 1.8f; g.Width = 0.6f; }) == OtherCarVerdict.WrongSize && OtherFit(g => { g.Length = 9.5f; g.Width = 2.6f; }) == OtherCarVerdict.WrongSize
              && OtherFit(g => { g.Length = 4.5f; g.Width = 3.1f; }) == OtherCarVerdict.WrongSize && OtherFit(g => g.Length = float.NaN) == OtherCarVerdict.WrongSize
              && OtherFit(g => g.Width = 0f) == OtherCarVerdict.WrongSize && OtherFit(g => { g.Length = OtherCarRules.LengthMost; g.Width = OtherCarRules.WidthMost; }) == OtherCarVerdict.Offered
              && OtherFit(g => { g.Length = OtherCarRules.LengthLeast; g.Width = OtherCarRules.WidthLeast; }) == OtherCarVerdict.Offered
              && OtherFit(g => g.Length = OtherCarRules.LengthMost + 0.01f) == OtherCarVerdict.WrongSize, "other cars: a bicycle, a bus, a body wider than a place, none and a NaN do not fit; the least and the most do");
        Check(OtherFit(g => { g.Carried = true; g.Prefab = false; g.Price = 1; }) == OtherCarVerdict.NotACar && OtherFit(g => { g.Price = OtherCarRules.PriceMost + 1; g.Prefab = false; }) == OtherCarVerdict.TooDear
              && OtherFit(g => { g.Prefab = false; g.Controller = false; g.Length = 99f; }) == OtherCarVerdict.NoPrefab && OtherFit(g => { g.Controller = false; g.Looks = false; g.Length = 99f; }) == OtherCarVerdict.NoController
              && OtherFit(g => { g.Looks = false; g.Length = 99f; }) == OtherCarVerdict.NoBody, "other cars: the first failing fact is the one told, in the order not a car, too dear, no prefab, no controller, no body, wrong size");
        Check(OtherCarRules.Look(true, 0) == OtherCarVerdict.Offered && OtherCarRules.Look(false, 0) == OtherCarVerdict.NoPaint && OtherCarRules.Look(true, 1) == OtherCarVerdict.NotDrawn
              && OtherCarRules.Look(false, 2) == OtherCarVerdict.NotDrawn, "other cars: after the match a car left on a shader that is not drawn is NotDrawn, one that takes no paint NoPaint, else offered");
        OtherCarRules.Sides(1.9f, -4.6f, out float length, out float width);
        Check(length == 4.6f && width == 1.9f, "other cars: a body modelled along x has the same length and width as one modelled along z");
        Check(OtherCarRules.IsDeliveryJob("modx:vehicletype_vandeliveryjob") && !OtherCarRules.IsDeliveryJob("empiremustanggt:vehicletype_mustanggt") && !OtherCarRules.IsDeliveryJob(null),
            "other cars: a delivery job's car is told by its name, as the showroom's own list tells it");

        // Pick: at most twelve, the same on every machine and in every order the mods loaded in.
        var names = new List<string>();
        for (int i = 0; i < 40; i++)
        {
            names.Add("pack" + (i % 7) + ":vehicletype_car" + i + (i % 5 == 0 ? "I" : "i"));
        }
        var first = new List<string>();
        OtherCarRules.Pick(names, OtherCarRules.ModelsMost, first);
        bool same = first.Count == OtherCarRules.ModelsMost;
        for (int seed = 1; seed <= 3; seed++)
        {
            var shuffled = new List<string>(names);
            var rng = new Random(seed * 7919);
            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }
            var again = new List<string>();
            OtherCarRules.Pick(shuffled, OtherCarRules.ModelsMost, again);
            same &= again.Count == first.Count;
            for (int i = 0; same && i < first.Count; i++)
            {
                same &= first[i] == again[i];
            }
        }
        Check(same, "other cars: forty names in three shuffles give the same twelve, in the same order");
        CultureInfo was = CultureInfo.CurrentCulture;
        bool turkish = true;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            var under = new List<string>();
            OtherCarRules.Pick(names, OtherCarRules.ModelsMost, under);
            turkish = under.Count == first.Count;
            for (int i = 0; turkish && i < first.Count; i++)
            {
                turkish &= first[i] == under[i];
            }
            turkish &= OtherCarRules.Tidy("pack:vehicletype_isim") == "Isim" && OtherCarRules.Line("t", OtherCarVerdict.Offered, 1, 1, 0, 0, 4.5f, 1.9f, true, 12000.5f).Contains("4.50 x 1.90");
        }
        catch (CultureNotFoundException)
        {
            turkish = true;   // a machine without that culture has only the invariant one: the rest of the check stands
        }
        finally
        {
            CultureInfo.CurrentCulture = was;
        }
        Check(turkish, "other cars: under a Turkish culture the choice, a plain name and the log's numbers are the same (the dotted and dotless i, the decimal comma)");
        var few = new List<string> { "b:vehicletype_b", "a:vehicletype_a", "a:vehicletype_a", null };
        var kept = new List<string>();
        OtherCarRules.Pick(few, OtherCarRules.ModelsMost, kept);
        Check(kept.Count == 2 && kept[0] == "a:vehicletype_a" && kept[1] == "b:vehicletype_b", "other cars: fewer names than the most keep all of them once each, in ordinal order, and a missing name is dropped");
        OtherCarRules.Pick(names, 1, kept);
        Check(kept.Count == 1 && kept[0] == first.Find(n => OtherCarRules.Fnv1a(n) == MinHash(names)), "other cars: a most of one keeps the name with the smallest hash");
        OtherCarRules.Pick(names, 0, kept);
        Check(kept.Count == 0, "other cars: a most of none keeps none");
        OtherCarRules.Pick(null, 5, kept);
        Check(kept.Count == 0, "other cars: no names keep none");
        Check(OtherCarRules.Fnv1a(string.Empty) == 0x811C9DC5u && OtherCarRules.Fnv1a("a") == 0xE40C292Cu && OtherCarRules.Fnv1a("foobar") == 0xBF9CF968u,
            "other cars: the hash is the standard 32-bit FNV-1a (the same on every machine)");

        // Names: where the mod ships no words the car is named plainly, never by its key.
        Check(OtherCarRules.IsKey("empiremustanggt:vehicletype_mustanggt", "empiremustanggt:vehicletype_mustanggt") && OtherCarRules.IsKey("modx:vehicletype_zed", "modx:vehicletype_other")
              && OtherCarRules.IsKey(string.Empty, "modx:vehicletype_zed") && OtherCarRules.IsKey(null, "modx:vehicletype_zed") && OtherCarRules.IsKey("   ", "x"),
            "other cars: no words, the type's own name back, or one word with a colon is a key");
        Check(!OtherCarRules.IsKey("Mustang GT", "empiremustanggt:vehicletype_mustanggt") && !OtherCarRules.IsKey("Zed", "modx:vehicletype_zed") && !OtherCarRules.IsKey("Ford: Mustang", "x:y_z"),
            "other cars: a real name (a word, or a space with a colon) is not a key");
        Check(OtherCarRules.Tidy("empiremustanggt:vehicletype_mustanggt") == "Mustanggt" && OtherCarRules.Tidy("modx:vehicletype_big_red_van") == "Big Red Van" && OtherCarRules.Tidy("plain") == "Plain"
              && OtherCarRules.Tidy("modx:") == "modx:" && OtherCarRules.Tidy(null) == string.Empty && OtherCarRules.Tidy("   ") == string.Empty && OtherCarRules.Tidy("_") == "_"
              && OtherCarRules.Tidy("a:b_c__d") == "C D" && OtherCarRules.Tidy("vehicletype_foo") == "Foo", "other cars: a plain name is what follows the mod's colon and the first underscore, words capitalised, and never throws");
        bool never = true;
        foreach (string odd in new[] { "", ":", "_", "::__", "a_", "_a", "ü:vehicletype_ñandú", new string('x', 500) })
        {
            try
            {
                never &= OtherCarRules.Tidy(odd) != null && OtherCarRules.IsKey(odd, odd);
            }
            catch (Exception)
            {
                never = false;
            }
        }
        Check(never, "other cars: odd type names (empty, only separators, accents, very long) never throw");

        // The log's line: a car's materials, its body, its paint and its price, then the verdict in words; a car left out is named with why.
        string offered = OtherCarRules.Line("empiremustanggt:vehicletype_mustanggt", OtherCarVerdict.Offered, 12, 2, 2, 0, 4.78f, 1.92f, true, 55000f);
        Check(offered == "Other cars check (empiremustanggt:vehicletype_mustanggt): 12 materials, 2 shaders, 2 repointed to the game's own, 0 left; body 4.78 x 1.92 m; paint yes; price 55000: OFFERED",
            "other cars: the line of a car that passes says its materials, shaders, swaps, body, paint and price (" + offered + ")");
        string out1 = OtherCarRules.Line("modx:vehicletype_zed", OtherCarVerdict.NoPaint, 3, 1, 1, 0, 4f, 1.8f, false, 9000f);
        string out2 = OtherCarRules.Line("modx:vehicletype_bus", OtherCarVerdict.NoBody, -1, 0, 0, 0, 0f, 0f, false, 90000f);
        Check(out1.Contains("paint no") && out1.Contains("LEFT OUT (") && out1.Contains("game's colours") && out2.StartsWith("Other cars check (modx:vehicletype_bus): price 90000: LEFT OUT (", StringComparison.Ordinal)
              && out2.Contains("CarHolder/Colliders/BodyCollider"), "other cars: a car left out is named once with the reason in words; one never examined has no counts");
        bool every = true;
        foreach (OtherCarVerdict v in Enum.GetValues(typeof(OtherCarVerdict)))
        {
            every &= OtherCarRules.Why(v).Length > 10 && (v == OtherCarVerdict.Offered || OtherCarRules.Line("t", v, 1, 1, 0, 0, 4f, 1.8f, true, 5000f).Contains("LEFT OUT (" + OtherCarRules.Why(v) + ")"));
        }
        Check(every, "other cars: every verdict has its reason in words");
        Check(OtherCarRules.Summary(3, 2, false) == "Other cars check (load): 3 car(s) of other mods, 2 offered, 1 left out: PASS" && OtherCarRules.Summary(3, 0, true).Contains("WARN"),
            "other cars: the load's summary line is a pass when the matching ran and a warning when it stopped on a fault");

        // Sources: the one game file, no frame cost, no second copy of the game's remap, and the borrowed shaders given back.
        string rules = ModSource(@"Garage\OtherCarRules.cs"), cars = ModSource(@"Garage\OtherCars.cs"), shaders = ModSource(@"Core\BundleShaders.cs");
        foreach (string source in new[] { rules, cars })
        {
            Check(!source.Contains("void Update(") && !source.Contains("void LateUpdate(") && !source.Contains("void FixedUpdate(") && !source.Contains("using System.Linq") && !source.Contains("AssetService")
                  && !source.Contains("RemapShaders") && !source.Contains("FindObjectsOfType") && !source.Contains("Resources.FindObjectsOfTypeAll"),
                "other cars source: nothing per frame, no LINQ, no search of the scene and no second copy of the game's remap");
        }
        Check(!rules.Contains("using UnityEngine") && !rules.Contains("using BAModAPI") && !rules.Contains("Vehicles.VehicleTypes"), "other cars source: the rules know no Unity or game type");
        Check(cars.Contains("COST: nothing per frame") && rules.Contains("Nothing here runs per frame"), "other cars source: the class summaries say what they cost per frame");
        string stocked = Block(cars, "public static bool Stocked(string typeName)");
        Check(stocked.Contains("Wanted &&") && cars.Contains("private static bool Wanted => Settings.Economy && Settings.EconomyDealer && Settings.EconomyDealerOtherCars;")
              && stocked.Contains("!GoingPublic.InSession") && stocked.Contains("!_stoodDown") && stocked.Contains("OtherCarVerdict.Offered"),
            "other cars source: a car is stocked only with the option on, outside a Going Public session, and when it passed at the load");
        string ready = Block(cars, "public static void Ready(GameInstance save, bool early)");
        Check(InOrder(ready, "ReferenceEquals(_for, save)", "_for = save;", "Release();", "!Wanted", "Foreign()", "BundleShaders.Begin();", "Judge(names);", "BundleShaders.End();"),
            "other cars source: a load gives back what the last one changed, then reads the cars once, the second call for the same save does nothing, and the shader search is shared by the batch");
        Check(InOrder(ready, "Foreign()", "!early && !SceneFinds.Black", "ScenePrewarm.Again(", "Later(save)", "BundleShaders.Begin();")
              && InOrder(Block(cars, "private static bool Later(GameInstance save)"), "ReferenceEquals(SaveGameManager.Current, save)", "_for = null;", "Ready(save, false);"),
            "other cars source: a load that did not pass the main menu (a new game) matches the shaders behind the next black screen of a door, not in play, and only for the save still being played");
        Check(Block(cars, "public static void Release()").Contains("GiveBack();") && Block(cars, "public static void Release()").Contains("Verdicts.Clear();"),
            "other cars source: releasing puts every swap back and forgets the verdicts");
        string giveBack = Block(cars, "private static void GiveBack()");
        Check(InOrder(giveBack, "for (int i = All.Count - 1; i >= 0; i--)", "BundleShaders.Restore(All[i].Swaps, null, null);", "BundleShaders.Restore(Held, null, null);"),
            "other cars source: every swap of every car found, the last first, and then the held ones, is put back (a fault part-way gives back what the cars before it, and the car it stopped at, changed)");
        Check(ready.Contains("catch (MissingMemberException") && ready.Contains("StandDown(") && InOrder(ready, "if (failed)", "GiveBack();", "Verdicts.Clear();", "OtherCarVerdict.Faulted") && ready.Contains("failed"),
            "other cars source: a build of the game without a member it needs stands the feature down once, and a fault gives every swap back and leaves nothing offered");
        Check(cars.Contains("public OtherCarFacts Facts = new OtherCarFacts();") && !cars.Contains("public OtherCarFacts Facts;"),
            "other cars source: a car's facts are never null, so a type the game has none for is told in its line and does not stop the reading of the others");
        Check(Block(cars, "public static void Follow()").Contains("!Wanted && Holding") && Block(cars, "public static void Follow()").Contains("Release();")
              && Block(ModSource(@"Garage\GarageDirector.cs"), "private void Slow(GameManager gm)").Contains("OtherCars.Follow();"),
            "other cars source: the Garage's walk gives the swaps back once a second when the Car Showroom or the Economy is off, not only when the option itself is");
        string judge = Block(cars, "private static void Judge(List<string> names)");
        Check(InOrder(judge, "All.Add(car);", "Examine(car);", "OtherCarRules.Pick(", "OtherCarVerdict.Capped", "worn.Add(", "Held.AddRange(car.Swaps);", "BundleShaders.Restore(car.Swaps, worn, Held);", "Verdicts[car.Type] = car.Verdict;"),
            "other cars source: a car left out, or capped, is put back as its mod made it, but for a material a car in the draw wears");
        Check(Block(cars, "private static void Examine(Found car)").Contains("BundleShaders.Match(new UnityEngine.Object[] { prefab }, car.Swaps)")
              && cars.Contains("PrefabHelper.LoadPrefabAssetByName(\"Vehicles/PlayerVehicles/\" + id)") && cars.Contains("VehicleHelper.TryGetBodyColliderBounds(") && cars.Contains("GarageCar.TintId"),
            "other cars source: the one prefab every spawn path copies is matched in place, found as the game finds it, its body read as the game reads it, its paint tested by the game's own property");
        Check(ModSource(@"Garage\GarageCar.cs").Contains("internal static readonly int TintId = Shader.PropertyToID(\"Color_3d0f0cdbe6b74be28a1a5be5bab71dea\");"),
            "other cars source: the paint's property is the one the game's car features set, written once and shared");
        Check(cars.Contains("public static int Stamp => _stamp * 2 + (GoingPublic.InSession ? 1 : 0);") && ModSource(@"Economy\Dealer\DealerDirector.cs").Contains("ReadModelsAgain();")
              && InOrder(Block(ModSource(@"Economy\Dealer\DealerDirector.cs"), "private void Slow()"), "StartUp();", "ReadModelsAgain();")
              && Block(ModSource(@"Economy\Dealer\DealerDirector.cs"), "private void ReadModelsAgain()").Contains("if (stamp == _otherStamp)"),
            "other cars source: the showroom reads its models again when the cars of other mods change (a load that reached the Garage late, the option off, a session), one number compared a second");

        // The shaders: the check of the mod's own bundles is as it was, and the match and the restore are the same work with the record kept.
        string checkedBody = Block(shaders, "private static void Checked(");
        Check(checkedBody.Contains("ShaderMatch m = Match(read, null);") && checkedBody.Contains("BundleShaderRules.Line(bundle, m.Materials, m.Shaders, unsupported, repointed, left, names, drawn,")
              && checkedBody.Contains("Meta.Dev.Always(logger, line);") && checkedBody.Contains("logger?.Warn(line);") && Block(shaders, "public static void Check(").Contains("nothing of the bundle was changed."),
            "other cars source: the shaders' check of the mod's own bundles reads the same match and writes the same line as before");
        string match = Block(shaders, "public static ShaderMatch Match(");
        Check(match.Contains("Gather(read[i], materials);") && match.Contains("Replaced(came[i], materials, came, swaps)") && match.Contains("Draws(materials[i].shader)") && match.Contains("return new ShaderMatch("),
            "other cars source: the match gathers the materials, repoints each to the game's own shader and counts what is left, as the check did");
        string point = Block(shaders, "private static void Point(");
        Check(InOrder(point, "int queue = m.renderQueue;", "string[] keywords = m.shaderKeywords;", "swaps?.Add(new ShaderSwap(m, was, keywords, queue));", "m.shader = shader;"),
            "other cars source: a material's shader, keywords and render queue are recorded before it is changed");
        string restore = Block(shaders, "public static void Restore(");
        Check(restore.Contains("s.Material.shader = s.Was;") && restore.Contains("s.Material.shaderKeywords = s.Keywords;") && restore.Contains("s.Material.renderQueue = s.Queue;")
              && restore.Contains("keep.Contains(s.Material)") && restore.Contains("swaps?.Clear();") && restore.Contains("s.Material == null"),
            "other cars source: a restore puts back the shader, the keywords and the queue, skips a material that is gone or still worn, and clears its list");
        Check(Block(shaders, "private static Shader Own(").Contains("_bookOpen ? Book(name) : null") && Block(shaders, "private static List<Shader> Book(").Contains("SceneFinds.InMemory<Shader>("),
            "other cars source: a batch of matches searches the shaders in memory once, behind the loading screen; a single check still searches as it did");

        // The showroom: its list, its purchases and its arrivals ask one question of a car of another mod, and a car of the mod's own is asked as before.
        Check(Block(dealerGame, "public static void Models(").Contains("(VehicleTypeHelper.IsModVehicleType(names[i]) && !(ModCarCatalogue.IsOurs(names[i]) ? ModCars.Stocked(names[i]) : OtherCarStocked(names[i])))")
              && Block(dealerGame, "public static bool Knows(string type)").Contains("(ModCarCatalogue.IsOurs(type) ? ModCars.Stocked(type) : !VehicleTypeHelper.IsModVehicleType(type) || OtherCarStocked(type))")
              && Block(dealerGame, "private static bool OtherCarStocked(string type)").Contains("DealerBridges.OtherCarStocked != null && DealerBridges.OtherCarStocked(type)"),
            "other cars source: the showroom's list and its purchases and arrivals stock a car of another mod only when the Garage says so, and the mod's own cars are asked of ModCars as before");
        Check(Block(dealerGame, "public static string CarName(string type)").Contains("OtherCarRules.IsKey(words, type) ? OtherCarRules.Tidy(type) : words"),
            "other cars source: a car whose mod ships no words is named plainly in every page of both interfaces (one function)");
        string bridges = Block(dealerGame, "public static class DealerBridges");
        Check(bridges.Contains("public static Func<string, bool> OtherCarStocked;") && bridges.Contains("public static Func<int> OtherCarsStamp;") && Block(bridges, "public static void Reset()").Contains("OtherCarStocked = null;")
              && Block(bridges, "public static void Reset()").Contains("OtherCarsStamp = null;"), "other cars source: the showroom asks the Garage through a bridge with a default, put back on disconnect");
        string links = ModSource(@"Wiring\Wiring.DemandLinks.cs");
        Check(links.Contains("DealerBridges.OtherCarStocked = OtherCars.Stocked;") && links.Contains("DealerBridges.OtherCarsStamp = () => OtherCars.Stamp;") && links.Contains("DealerBridges.Reset();"),
            "other cars source: the bridges are joined in the wiring, and the disconnect puts them back");
        Check(Block(ModSource(@"Garage\ModCars.cs"), "public static void Ready(GameInstance save, bool early)").Contains("Guard.Step(\"other mods' cars matched to the game's shaders\", () => OtherCars.Ready(save, early));"),
            "other cars source: the matching runs where the mod's own cars are turned back, before the city (the main menu's unload) and in the city for a load that did not pass the menu, behind the guard");

        // The option: one id on the options page, the feature list and the search, on by default; off puts every swap back.
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(settings.Contains("EconomyDealerOtherCarsId = \"economy_dealer_other_cars\";") && settings.Contains("public static bool EconomyDealerOtherCars = true;")
              && settings.Contains("EconomyDealerOtherCars = Bool(modId, EconomyDealerOtherCarsId, EconomyDealerOtherCars);"), "other cars source: the option is on by default and read like the others");
        Check(mod.Contains(".AddToggle(Settings.EconomyDealerOtherCarsId, \"reallife_dealer_other_cars\", Settings.EconomyDealerOtherCars,") && mod.Contains("if (!v) { OtherCars.Release(); }")
              && mod.Contains("\"reallife_dealer_test_other_cars\", () => Economy.Dealership.DealerDirector.Instance?.TestOtherCars()")
              && mod.Contains("\"reallife_dealer_test_other_car\", () => Economy.Dealership.DealerDirector.Instance?.TestOtherCar()"),
            "other cars source: the option is a toggle on the options page that gives every swap back when it goes off, with its two test buttons");
        Check(ModSource(@"Meta\OptionsTree.cs").Contains(".Opt(\"economy_dealer_other_cars\", \"economy_dealer\")") && ModSource(@"Meta\OptionsTree.cs").Contains(".Also(\"economy_dealer_other_cars\", \"cars of other mods")
              && ModSource(@"Meta\FeatureList.Economy.cs").Contains("Settings.EconomyDealerOtherCarsId)") && ModSource(@"Meta\FeatureList.Economy.cs").Contains("\"reallife_dealer_test_other_cars\", \"reallife_dealer_test_other_car\""),
            "other cars source: the options tree, its search words and the feature list name the option and both tests");
        string tests = ModSource(@"Economy\Dealer\DealerDirector.Tests.cs");
        Check(Block(tests, "public void TestOtherCars()").Contains("OtherCars.LogAll(Logger);") && Block(tests, "public void TestOtherCars()").Contains("\"reallife_dealer_test_other_report\"")
              && Block(tests, "private bool TestOtherReady(string test)").Contains("TestRefusal.FeatureOff") && Block(tests, "private bool TestOtherReady(string test)").Contains("\"reallife_dealer_test_other_none\"")
              && Block(tests, "private bool TestOtherReady(string test)").Contains("OtherCars.Read ? ")
              && Block(tests, "public void TestOtherCar()").Contains("Arrive(y, type, colour, 5, 1000, 0, 0, (int)DealerGame.ListPrice(type), CarSource.Wholesale, out CarMaking making)")
              && Block(tests, "public void TestOtherCar()").Contains("\"reallife_dealer_test_other_none_offered\"") && Block(tests, "public void TestOtherCar()").Contains("OtherCars.OfferedAfter(_otherNext)"),
            "other cars source: both tests work when pressed or say why not, and the car is made through the showroom's own way");

        // The texts: in English (the other languages come from the translators), within the limits, and the Guide names the option.
        Dictionary<string, string> en = LocaleFile("en");
        string[] keys = { "reallife_dealer_other_cars", "reallife_opt_tip_economy_dealer_other_cars", "reallife_dealer_test_other_cars", "reallife_dealer_test_other_car", "reallife_dealer_test_other_none",
                          "reallife_dealer_test_other_none_offered", "reallife_dealer_test_other_unread", "reallife_dealer_test_other_report", "reallife_dealer_test_other_made", "reallife_dealer_test_other_not" };
        bool all = true, limits = true;
        foreach (string key in keys)
        {
            all &= en.TryGetValue(key, out string said) && !string.IsNullOrWhiteSpace(said);
            string text = all && en.ContainsKey(key) ? en[key] : string.Empty;
            limits &= text.Length <= 240 && text.IndexOf('—') < 0 && text.IndexOf('–') < 0 && text.IndexOf('!') < 0 && text.IndexOf(';') < 0 && text.IndexOf(" - ", StringComparison.Ordinal) < 0;
        }
        Check(all && limits, "other cars texts: every text is in en, in plain sentences with no dash, exclamation mark or semicolon, a notice within 240 characters");
        string tip = en.TryGetValue("reallife_opt_tip_economy_dealer_other_cars", out string tipText) ? tipText : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32, "other cars texts: the option's tip is within 32 words and 190 characters (" + tip.Length + " characters)");
        Check(en.TryGetValue("reallife_dealer_test_other_report", out string report) && report.Contains("{offered}") && report.Contains("{left}")
              && en.TryGetValue("reallife_dealer_test_other_made", out string made) && made.Contains("{car}") && made.Contains("{name}")
              && en.TryGetValue("reallife_dealer_test_other_not", out string not) && not.Contains("{car}") && not.Contains("{name}"), "other cars texts: the notices keep their places");
        Check(en.TryGetValue("reallife_guide_economy_dealer", out string guide) && en.TryGetValue("reallife_dealer_other_cars", out string label) && guide.Contains("<b>" + label + "</b>")
              && guide.Contains("A car this mod cannot draw as the game's own cars are drawn is left out")
              && guide.Contains("Switching the option off takes effect at once, and switching it on at the next load.") && tip.Contains("Switching on takes effect at the next load."),
            "other cars texts: the Guide's page of the showroom tells of the option by its own label and of the cars left out, and the Guide and the tip say when a switch takes effect");
        Check(ModSource(@"Economy\Dealer\DealerGame.cs").Contains("CarName(string type)") && File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\garage.md")))
              && System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\garage.md"))).Contains("## Other mods' cars"),
            "other cars: the Garage's docs page has its section on the cars of other mods");
    }

    private static OtherCarFacts OtherGood()
    {
        return new OtherCarFacts { Price = 55000f, Motor = true, Prefab = true, Controller = true, Looks = true, BodyKnown = true, Length = 4.78f, Width = 1.92f };
    }

    private static OtherCarVerdict OtherFit(Action<OtherCarFacts> change)
    {
        OtherCarFacts facts = OtherGood();
        change(facts);
        return OtherCarRules.Fit(facts);
    }

    private static uint MinHash(List<string> names)
    {
        uint least = uint.MaxValue;
        foreach (string n in names)
        {
            least = Math.Min(least, OtherCarRules.Fnv1a(n));
        }
        return least;
    }
}
