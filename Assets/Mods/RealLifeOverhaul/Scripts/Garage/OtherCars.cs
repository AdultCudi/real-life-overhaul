using System;
using System.Collections.Generic;
using BAModAPI;
using BigAmbitions.SaveSystem;
using BigAmbitions.Tags;
using Helpers;
using UnityEngine;
using Vehicles.VehicleTypes;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The cars other mods brought (vehicle types registered through the game's mod interface) as the Car Showroom's market may deal in them,
    /// and the one place that meets the game for it. The game remaps a mod car's shaders in one spawn path only (VehicleHelper.CreateAndSpawnVehicle);
    /// a car made again from the save (GameManager.SpawnPlayerVehicles, a load, a walk into the showroom) is made from the prefab as its mod
    /// built it, so it can come out pink or broken. Once a load, behind the loading screen, each such car's prefab is read: judged by
    /// <see cref="OtherCarRules.Fit"/> (a car, a prefab, a controller, a body that fits a place of the lot), its materials are given the game's own
    /// shaders in place on that one prefab, which every spawn path copies (<see cref="BundleShaders.Match"/>), and it must then take the game's
    /// paint (<see cref="OtherCarRules.Look"/>). A car that passes is stocked; one that does not is put back as its mod made it and named once
    /// in the log with the reason. The swaps are recorded and put back (<see cref="Release"/>) at the next load, when the option goes off and when a
    /// car is left out, so what is borrowed is given back as found. Nothing of another mod's car is ever written to a save or sent over the network.
    /// COST: nothing per frame (no Update); a load reads each car of another mod once (none installed: one pass over the vehicle type names and
    /// no more), and <see cref="Stocked"/> is a dictionary look-up asked at a market draw, a purchase or an arrival.
    /// </summary>
    public static class OtherCars
    {
        private sealed class Found
        {
            public string Type;
            public OtherCarVerdict Verdict;
            public OtherCarFacts Facts = new OtherCarFacts();   // never null: a type the game has none for is read as a car with nothing to it
            public bool Matched, Paints;
            public int Materials, Shaders, Repointed, Left;
            public List<BundleShaders.ShaderSwap> Swaps;
            public List<Material> Worn;
        }

        private static readonly List<Found> All = new List<Found>(8);
        private static readonly Dictionary<string, OtherCarVerdict> Verdicts = new Dictionary<string, OtherCarVerdict>(8, StringComparer.Ordinal);
        private static readonly List<BundleShaders.ShaderSwap> Held = new List<BundleShaders.ShaderSwap>(16);   // swaps in place now
        private static readonly List<string> Stock = new List<string>(8);                                     // the offered, in ordinal order
        private static GameInstance _for;
        private static bool _stoodDown, _read;
        private static int _stamp;
        private static readonly int TintId = GarageCar.TintId;   // the vehicle shader's own paint, which the game's car features set

        /// <summary>
        /// A number that changes when what the showroom may stock changes: a load matched cars, the option went off, or a Going Public session started or ended.
        /// The showroom reads its models again when it moves.
        /// </summary>
        public static int Stamp => _stamp * 2 + (GoingPublic.InSession ? 1 : 0);

        /// <summary>Cars of other mods the last load found, offered or not.</summary>
        public static int Installed => All.Count;

        /// <summary>True when the last load read the cars of other mods (the option and the showroom were on at it); the tests say so when they were not.</summary>
        public static bool Read => _read;

        /// <summary>True while something is borrowed or remembered: a swap in place, a verdict or a car found.</summary>
        public static bool Holding => Held.Count > 0 || Verdicts.Count > 0 || All.Count > 0;

        // The showroom's own switches and this one: the cars of other mods are read and offered only where the Car Showroom itself runs (a child option stays set while its parent is off).
        private static bool Wanted => Settings.Economy && Settings.EconomyDealer && Settings.EconomyDealerOtherCars;

        /// <summary>Cars of other mods that pass and are in the market's draw.</summary>
        public static int OfferedCount => Stock.Count;

        /// <summary>The offered model after <paramref name="after"/> in ordinal order, round to the first; null when none.</summary>
        public static string OfferedAfter(int after)
        {
            return Stock.Count > 0 ? Stock[((after % Stock.Count) + Stock.Count) % Stock.Count] : null;
        }

        /// <summary>True when the Car Showroom may deal in this model now: the option is on, it is not a Going Public session, and the car passed at the last load.</summary>
        public static bool Stocked(string typeName)
        {
            return Wanted && !GoingPublic.InSession && !_stoodDown && typeName != null
                   && Verdicts.TryGetValue(typeName, out OtherCarVerdict verdict) && verdict == OtherCarVerdict.Offered;
        }

        /// <summary>
        /// A save has been read (see <see cref="ModCars.Ready"/>): the cars of other mods are read and matched, once for this save. The call that
        /// comes second for the same save, in the city, does nothing.
        /// </summary>
        public static void Ready(GameInstance save, bool early)
        {
            if (!early && save != null && ReferenceEquals(_for, save))
            {
                return;
            }
            _for = save;
            Release();
            if (_stoodDown || !Wanted)
            {
                return;
            }
            if (GameContract.OtherCarMatch.Off)
            {
                StandDown("this build of the game lacks " + GameContract.OtherCarMatch.Why);
                return;
            }
            _read = true;
            List<string> names = Foreign();
            if (names.Count == 0)
            {
                return;   // the common case: no car mod is installed
            }
            if (!early && !SceneFinds.Black)
            {
                // A new game reaches this in play, after its loading screen (the Garage's first walk): the matching looks through the shaders in memory, so it
                // waits for the black screen of the first door to the street (ScenePrewarm), and the save is told apart then in case another was loaded.
                ScenePrewarm.Again("other cars: the shaders of other mods' cars matched to the game's (behind the black screen)", () => Later(save));
                return;
            }
            bool failed = false;
            BundleShaders.Begin();
            try
            {
                Judge(names);
            }
            catch (MissingMemberException e)
            {
                failed = true;
                StandDown("this build of the game lacks a member it needs (" + e.Message + ")");
            }
            catch (Exception e)
            {
                failed = true;
                ModCars.Logger?.Warn("Other cars: the matching stopped on a fault (" + e.GetType().Name + ": " + e.Message + "); no car of another mod is offered in this save.");
            }
            finally
            {
                BundleShaders.End();
            }
            if (failed)
            {
                GiveBack();   // every swap made so far, the held ones and those of the car the fault stopped at, whichever list they are in
                Verdicts.Clear();
                Stock.Clear();
                for (int i = 0; i < All.Count; i++)
                {
                    All[i].Verdict = All[i].Verdict == OtherCarVerdict.Offered ? OtherCarVerdict.Faulted : All[i].Verdict;
                }
            }
            _stamp++;
            Meta.Dev.Always(ModCars.Logger, OtherCarRules.Summary(names.Count, Stock.Count, failed));
        }

        // The matching put off to a black screen: for the save still being played, once; any other save has had its own call.
        private static bool Later(GameInstance save)
        {
            if (ReferenceEquals(SaveGameManager.Current, save) && ReferenceEquals(_for, save))
            {
                _for = null;   // this call is the one its save has been waiting for
                Ready(save, false);
            }
            return true;
        }

        /// <summary>Puts every material back as its mod made it and forgets what was found: at the head of each load, when the option goes off, and when the showroom stops.</summary>
        public static void Release()
        {
            bool held = Holding;
            _read = false;
            GiveBack();
            Verdicts.Clear();
            All.Clear();
            Stock.Clear();
            if (held)
            {
                _stamp++;
            }
        }

        // Every material put back as its mod made it, the last car's first (a material two cars share is put back to the shader it had before either), then the held list.
        private static void GiveBack()
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                BundleShaders.Restore(All[i].Swaps, null, null);
            }
            BundleShaders.Restore(Held, null, null);
        }

        /// <summary>
        /// Once a second from the Garage's walk: when the Car Showroom or the Economy goes off (the option of other mods' cars gives its own back as it is switched),
        /// every swap is put back. Switching a switch on again reads the cars at the next load, behind its loading screen. Two bool reads and a list count.
        /// </summary>
        public static void Follow()
        {
            if (!Wanted && Holding)
            {
                Release();
            }
        }

        /// <summary>Writes each car's line again, for the test button.</summary>
        public static void LogAll(IModLogger logger)
        {
            for (int i = 0; i < All.Count; i++)
            {
                logger?.Info(LineOf(All[i]));
            }
        }

        // ---------------------------------------------------------------- the reading

        private static List<string> Foreign()
        {
            List<string> all = VehicleTypeHelper.GetVehicleTypeNames();
            all.Sort(StringComparer.Ordinal);
            var found = new List<string>(4);
            for (int i = 0; i < all.Count; i++)
            {
                if (VehicleTypeHelper.IsModVehicleType(all[i]) && !ModCarCatalogue.IsOurs(all[i]) && !RoofCargoRules.IsClone(all[i]))   // a roof-box copy of a game car is no other mod's car
                {
                    found.Add(all[i]);
                }
            }
            return found;
        }

        private static void Judge(List<string> names)
        {
            var passed = new List<string>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                var car = new Found { Type = names[i], Swaps = new List<BundleShaders.ShaderSwap>(4) };
                All.Add(car);   // in the list before it is read: a fault part-way still finds its swaps there and gives them back
                Examine(car);
                if (car.Verdict == OtherCarVerdict.Offered)
                {
                    passed.Add(car.Type);
                }
            }
            var kept = new List<string>(OtherCarRules.ModelsMost);
            OtherCarRules.Pick(passed, OtherCarRules.ModelsMost, kept);
            var worn = new HashSet<Material>();   // what the cars in the draw wear: a material two cars share stays matched while either is dealt in
            for (int i = 0; i < All.Count; i++)
            {
                Found car = All[i];
                if (car.Verdict == OtherCarVerdict.Offered && !kept.Contains(car.Type))
                {
                    car.Verdict = OtherCarVerdict.Capped;
                }
                for (int w = 0; car.Verdict == OtherCarVerdict.Offered && car.Worn != null && w < car.Worn.Count; w++)
                {
                    worn.Add(car.Worn[w]);
                }
            }
            for (int i = 0; i < All.Count; i++)
            {
                Found car = All[i];
                if (car.Verdict == OtherCarVerdict.Offered)
                {
                    Held.AddRange(car.Swaps);   // a car that is in keeps its swaps until the next load
                    Stock.Add(car.Type);
                }
                else
                {
                    BundleShaders.Restore(car.Swaps, worn, Held);   // a car that is out is put back as its mod made it, but for a material a car that is in wears too
                }
                Verdicts[car.Type] = car.Verdict;
                Meta.Dev.Always(ModCars.Logger, LineOf(car));
            }
        }

        private static void Examine(Found car)
        {
            string typeName = car.Type;
            VehicleType type = VehicleTypeHelper.GetVehicleType(typeName);
            if (type == null)
            {
                car.Verdict = OtherCarVerdict.NotACar;
                return;
            }
            OtherCarFacts facts = FactsOf(typeName, type);
            GameObject prefab = facts.Motor ? PrefabOf(typeName) : null;
            facts.Prefab = prefab != null;
            CarFeatures looks = null;
            if (prefab != null)
            {
                facts.Controller = ControllerOf(prefab);
                looks = LooksOf(prefab);
                facts.Looks = looks != null;
                facts.BodyKnown = BodyOf(prefab, out facts.Length, out facts.Width);
            }
            car.Facts = facts;
            car.Verdict = OtherCarRules.Fit(facts);
            if (car.Verdict != OtherCarVerdict.Offered)
            {
                return;
            }
            BundleShaders.ShaderMatch match = BundleShaders.Match(new UnityEngine.Object[] { prefab }, car.Swaps);
            car.Matched = true;
            car.Materials = match.Materials;
            car.Shaders = match.Shaders;
            car.Repointed = match.Repointed;
            car.Left = match.Left;
            car.Worn = match.Worn;
            car.Paints = Paints(looks);
            car.Verdict = OtherCarRules.Look(car.Paints, match.Left);
        }

        private static string LineOf(Found car)
        {
            return OtherCarRules.Line(car.Type, car.Verdict, car.Matched ? car.Materials : -1, car.Shaders, car.Repointed, car.Left, car.Facts.Length, car.Facts.Width, car.Paints,
                car.Facts.Price);
        }

        // What the type itself says, which needs no prefab.
        private static OtherCarFacts FactsOf(string typeName, VehicleType type)
        {
            var facts = new OtherCarFacts
            {
                Price = type.price,
                Motor = type.IsMotorVehicle,
                Carried = Carried(type),
                DeliveryJob = OtherCarRules.IsDeliveryJob(typeName)
            };
            CarKind kind = CarCatalogue.For(typeName, new CarTraits(true, false, type.maxSpeed, type.maxCargoCapacity, type.isLuxuryCar, 1200f)).Kind;   // as DealerGame.Models reads it
            facts.Untouched = kind == CarKind.Untouched || kind == CarKind.Truck;
            return facts;
        }

        private static bool Carried(VehicleType type)
        {
            return type.spawnInPlayerObject || type.usePedestrianCam || type.HasTag(TagRef.Vehicletag.ishandvehicle) || type.HasTag(TagRef.Vehicletag.isscooter);
        }

        // The prefab the game makes the car from, found the way the game finds it (a mod's bundle by file name); null when there is none.
        private static GameObject PrefabOf(string typeName)
        {
            string id = typeName.GetIdWithoutType();
            return string.IsNullOrEmpty(id) ? null : PrefabHelper.LoadPrefabAssetByName("Vehicles/PlayerVehicles/" + id);
        }

        private static bool ControllerOf(GameObject prefab)
        {
            return prefab.GetComponent<VehicleController>() != null;
        }

        // The game's car features with at least one body mesh, or null.
        private static CarFeatures LooksOf(GameObject prefab)
        {
            CarFeatures looks = prefab.GetComponent<CarFeatures>();
            Renderer[] meshes = looks != null ? looks.bodyMeshes : null;
            for (int i = 0; meshes != null && i < meshes.Length; i++)
            {
                if (meshes[i] != null)
                {
                    return looks;
                }
            }
            return null;
        }

        // The body collider's two sides as the game reads it (a mesh collider with no mesh makes the game's own clearing of a place throw), in metres.
        private static bool BodyOf(GameObject prefab, out float length, out float width)
        {
            length = 0f;
            width = 0f;
            try
            {
                if (!VehicleHelper.TryGetBodyColliderBounds(prefab.transform, out Bounds local, out Collider shell) || shell == null)
                {
                    return false;
                }
                Vector3 scale = shell.transform.lossyScale;
                OtherCarRules.Sides(local.size.x * scale.x, local.size.z * scale.z, out length, out width);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // True when a body mesh wears a material with the vehicle shader's paint: the game colours the car through it.
        private static bool Paints(CarFeatures looks)
        {
            Renderer[] meshes = looks != null ? looks.bodyMeshes : null;
            for (int i = 0; meshes != null && i < meshes.Length; i++)
            {
                Material[] worn = meshes[i] != null ? meshes[i].sharedMaterials : null;
                for (int m = 0; worn != null && m < worn.Length; m++)
                {
                    if (worn[m] != null && worn[m].HasProperty(TintId))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static void StandDown(string why)
        {
            if (!_stoodDown)
            {
                _stoodDown = true;
                ModCars.Logger?.Warn("Other cars: the showroom's dealing in other mods' cars stands down, " + why + ".");
            }
        }
    }
}
