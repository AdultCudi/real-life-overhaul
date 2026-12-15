using System;
using System.Collections.Generic;
using System.Reflection;
using BAModAPI;
using BigAmbitions.Tags;
using Buildings.BuildingTypes.Special.PrivateDriverService;
using Helpers;
using Localizor;
using UnityEngine;
using Vehicles.VehicleTypes;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The one place roof boxes meet the game's cargo room. The game keeps a car's room on its vehicle TYPE, shared by every car of the
    /// model and found by a name, and reads it two ways that must agree: through the car's instance (its type's name, looked up) and through
    /// the car's controller (its own type field). A car with roof boxes is therefore given a type of its own: a copy of its model's with the
    /// room raised (<see cref="RoofCargoRules.Extra"/>), registered through the game's mod interface under the model's name and
    /// <see cref="RoofCargoRules.Suffix"/>, which the game finds the same prefab, icon and collider for as the model's. The Garage's walk
    /// (<see cref="Align"/>) gives each of the player's cars its type once a second, the instances of all the save's vehicles are given theirs
    /// at a load and whenever the builds, the option or a Going Public session change (<see cref="AlignInstances"/>), and every way out puts
    /// them back (<see cref="RevertAll"/>). The save never holds a copy's name: ModCars writes the model's and the Garage gives the copy at
    /// the next load. Cargo a car holds is never touched: taking the boxes off leaves a car holding more than it now has room for, which
    /// the game treats as any full car. Nothing of this reaches another player of a Going Public session: a copy is wanted only outside one.
    /// COST: nothing per frame but a static flag compared (<see cref="Frame"/>). The Garage's once-a-second walk adds, for each of the player's cars, two string-suffix tests and, for a
    /// car with roof boxes in its build, a dictionary look-up and two reference comparisons; no allocation once a name has been seen.
    /// An instance walk (a few dozen vehicles at most) runs at a load and when the builds, the option or a session change; a type is made
    /// once a run and the texts of the copies are written once a language.
    /// </summary>
    public static class RoofCargoGame
    {
        private static readonly Dictionary<string, VehicleType> Types = new Dictionary<string, VehicleType>(8, StringComparer.Ordinal);   // by the copy's name
        private static readonly Dictionary<string, bool> TakesBy = new Dictionary<string, bool>(16, StringComparer.Ordinal);   // by the model's name: what Eligible said, asked once
        private static bool _stoodDown;
        private static bool _contractsRead;
        private static bool _atDriver;   // the private driver's garage zone was active at the last frame
        private static object _tablesSeen;
        private static string _localeSeen;
        private static int _writtenFor = -1;

        public static IModLogger Logger;

        /// <summary>True while roof boxes may have an effect: the Garage and the option on, outside a Going Public session, the game having what it needs.</summary>
        public static bool On => Settings.Garage && Settings.GarageRoofCargo && !GoingPublic.InSession && !_stoodDown;

        /// <summary>True when the room of a car can be raised in this game: the option's own question without the session, for the shop's row.</summary>
        public static bool Offered => Settings.Garage && Settings.GarageRoofCargo && !_stoodDown && !GameContract.RoofCargo.Off;

        /// <summary>Copies of vehicle types made this run.</summary>
        public static int Made => Types.Count;

        /// <summary>A number that changes when what is wanted of the cars' types changes: the builds, the option, the Garage itself, a session.</summary>
        public static int Stamp => GarageState.Version * 8 + (Settings.GarageRoofCargo ? 1 : 0) + (GoingPublic.InSession ? 2 : 0) + (Settings.Garage ? 4 : 0);

        // ---------------------------------------------------------------- what is wanted

        /// <summary>
        /// The model's type for a name, a copy's name included: null when the game has none (a car this mod does not know), and then the car is left as it is.
        /// </summary>
        public static VehicleType ModelOf(string typeName)
        {
            ReadContracts();
            string model = RoofCargoRules.Base(typeName);
            return model != null ? VehicleTypeHelper.GetVehicleType(model) : null;
        }

        // The private driver contracts' lists of usable types, read once through the game's own cached loader: the game's driver dialog and garage drop-off compare a car's type name
        // with them exactly, so a model a contract names is never given a copy (RoofCargoRules.Eligible). A game that cannot give them leaves the rule of the limousine alone.
        private static void ReadContracts()
        {
            if (_contractsRead)
            {
                return;
            }
            _contractsRead = true;
            try
            {
                foreach (PrivateDriverContract contract in PrivateDriverHelpers.GetContracts().Values)
                {
                    List<string> usable = contract != null ? contract.usableVehicleTypes : null;
                    for (int i = 0; usable != null && i < usable.Count; i++)
                    {
                        RoofCargoRules.NameByContract(usable[i]);
                    }
                }
                TakesBy.Clear();
            }
            catch (Exception e)
            {
                Logger?.Warn("RoofCargo: the private driver contracts could not be read (" + e.GetType().Name + ": " + e.Message + "), so only the limousine is kept from roof boxes.");
            }
        }

        /// <summary>What kind of car a type is, from the table and the type's own figures (a car with no body in the world has no mass to ask).</summary>
        public static CarKind KindOf(VehicleType type)
        {
            if (type == null)
            {
                return CarKind.Untouched;
            }
            var traits = new CarTraits(type.IsMotorVehicle, type.spawnInPlayerObject, type.maxSpeed, type.maxCargoCapacity, type.isLuxuryCar, 1200f);
            return CarCatalogue.For(type.vehicleTypeName, traits).Kind;
        }

        /// <summary>Whether this car's model takes roof boxes (a table car with room to add to); the model's own room, not a copy's.</summary>
        public static bool Takes(VehicleType model)
        {
            if (model == null || model.vehicleTypeName == null)
            {
                return false;
            }
            if (!TakesBy.TryGetValue(model.vehicleTypeName, out bool takes))
            {
                takes = RoofCargoRules.Eligible(model.vehicleTypeName, KindOf(model), model.maxCargoCapacity);   // the walk asks once a second: the answer is kept
                TakesBy[model.vehicleTypeName] = takes;
            }
            return takes;
        }

        /// <summary>Whether the car with this id and type name should carry a copy's room now: the one answer the walk and the instance pass both take.</summary>
        public static bool Wants(string vehicleId, string typeName)
        {
            if (!On)
            {
                return false;
            }
            GarageBuild build = GarageState.Of(vehicleId);
            if (build == null || !build.RoofCargo || !build.Rack)
            {
                return false;
            }
            return RoofCargoRules.Wanted(Settings.Garage, Settings.GarageRoofCargo, GoingPublic.InSession, build.RoofCargo, build.Rack, Takes(ModelOf(typeName)),
                                         AtDriversGarage(vehicleId) || LessonHolds(typeName));
        }

        /// <summary>
        /// True while the car with this id is the one the player sits in at the private driver's garage. The game's drop-off there compares the car's
        /// type name exactly with the names its contract lists (PrivateDriverGarageTrigger, GasStationOverlay.cs:246 and the contract's
        /// usableVehicleTypes, read from the game's privatedrivercontracts bundle: eight of the thirteen names are cars that take boxes), and the dropped
        /// car is then summoned by that name, so a copy's name must not be on it: it has its model's name while the zone is active and gets its room back within a second of leaving.
        /// With nobody seated and the zone still active (the drop-off's own frames) every car is held.
        /// </summary>
        public static bool AtDriversGarage(string vehicleId)
        {
            if (!PrivateDriverGarageTrigger.IsActive)
            {
                return false;
            }
            var gm = InstanceBehavior<GameManager>.Instance;
            VehicleController seat = gm != null ? gm.selectedVehicle : null;
            return seat == null || seat.vehicleInstance == null || seat.vehicleInstance.id == vehicleId;
        }

        /// <summary>
        /// True while this car is the starter van and the tutorial's warehouse lesson has not read it (<see cref="RoofCargoRules.HeldForLesson"/>): it keeps
        /// its model's name, and the shop says why it takes no boxes yet.
        /// </summary>
        public static bool LessonHolds(string typeName)
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null || save.CompletedQuestEntries == null || !RoofCargoRules.HeldForLesson(typeName, true, false))
            {
                return false;
            }
            return RoofCargoRules.HeldForLesson(typeName, TutorialHelper.IsTutorialEnabled(), save.CompletedQuestEntries.Contains(RoofCargoRules.LessonDone));
        }

        /// <summary>
        /// Once a frame from the Garage's update: when the player has just driven into the private driver's garage zone, the car they sit in is given its
        /// model's name at once, not at the next walk, so that the drop-off button cannot be pressed with a copy's name still on it. One static flag read
        /// and a comparison a frame.
        /// </summary>
        public static void Frame(GameManager gm)
        {
            bool at = PrivateDriverGarageTrigger.IsActive;
            if (at == _atDriver)
            {
                return;
            }
            _atDriver = at;
            VehicleController seat = at && gm != null ? gm.selectedVehicle : null;
            if (seat is CarController && seat.vehicleInstance != null && GoingPublic.MineVehicle(seat))
            {
                Align(seat);
            }
        }

        // ---------------------------------------------------------------- the types

        /// <summary>
        /// The copy of a model's type with room for the boxes, made and registered the first time it is asked for; null (and the feature stood down,
        /// once, in the log) if the game would not take it.
        /// </summary>
        public static VehicleType TypeFor(VehicleType model)
        {
            if (model == null || _stoodDown)
            {
                return null;
            }
            string name = RoofCargoRules.CloneName(model.vehicleTypeName);
            if (Types.TryGetValue(name, out VehicleType made) && made != null)
            {
                return made;
            }
            if (GameContract.RoofCargo.Off)
            {
                StandDown("this build of the game lacks " + GameContract.RoofCargo.Why);
                return null;
            }
            try
            {
                return Make(model, name);
            }
            catch (Exception e)
            {
                StandDown("the copy of " + model.vehicleTypeName + " could not be made (" + e.GetType().Name + ": " + e.Message + ")");
                return null;
            }
        }

        private static VehicleType Make(VehicleType model, string name)
        {
            VehicleType existing = VehicleTypeHelper.GetVehicleType(name);
            if (existing != null && existing.maxCargoCapacity == RoofCargoRules.Room(model.maxCargoCapacity, true))
            {
                Types[name] = existing;   // the game has it already (a reload of the mod in one run)
                return existing;
            }
            VehicleType copy = UnityEngine.Object.Instantiate(model);   // every serialised field, tags included: it is the model with the room raised
            copy.name = model.name + RoofCargoRules.Suffix;
            copy.vehicleTypeName = name;
            copy.maxCargoCapacity = RoofCargoRules.Room(model.maxCargoCapacity, true);
            copy.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (!ModdingAPI.RegisterModVehicleType(copy))
            {
                UnityEngine.Object.Destroy(copy);
                StandDown("the game did not take the vehicle type " + name);
                return null;
            }
            Types[name] = copy;
            Texts();
            if (Meta.Dev.Verbose)
            {
                Logger?.Info(CopyLine(model, copy));
            }
            return copy;
        }

        // The one check line for a copy: every figure the car lives by is the model's but the room.
        private static string CopyLine(VehicleType model, VehicleType copy)
        {
            bool same = copy.price == model.price && copy.maxFuel == model.maxFuel && copy.maxSpeed == model.maxSpeed && copy.fitsFlatbed == model.fitsFlatbed
                        && copy.fitsHandTruck == model.fitsHandTruck && copy.destinationsThatCanDeliver == model.destinationsThatCanDeliver
                        && copy.HasTag(TagRef.Vehicletag.isscooter) == model.HasTag(TagRef.Vehicletag.isscooter)
                        && copy.HasTag(TagRef.Vehicletag.istruck) == model.HasTag(TagRef.Vehicletag.istruck)
                        && copy.HasTag(TagRef.Vehicletag.ishandvehicle) == model.HasTag(TagRef.Vehicletag.ishandvehicle)
                        && copy.vehicleTypeName.Split('_')[1] == model.vehicleTypeName.Split('_')[1];
            return "Roof cargo check (type): " + copy.vehicleTypeName + " made from " + model.vehicleTypeName + ", room " + model.maxCargoCapacity + " -> "
                   + copy.maxCargoCapacity + ", price, tank, speed, tags and prefab id as the model's: " + (same ? "PASS" : "FAIL, a figure differs from the model's");
        }

        private static void StandDown(string why)
        {
            if (_stoodDown)
            {
                return;
            }
            _stoodDown = true;
            Logger?.Warn("Roof cargo: switched off for this session, " + why + "; cars are back as the game made them.");
            Guard.Step("roof boxes put back", () => RevertAll(SaveGameManager.Current));
        }

        // ---------------------------------------------------------------- the cars

        /// <summary>
        /// One of the player's cars in the world, given the type it should have now (the Garage's walk, once a second): the room is a type's, and
        /// the car has two ways to know its type, both set here. Two string-suffix tests when nothing is to change; true when something was.
        /// </summary>
        public static bool Align(VehicleController car)
        {
            VehicleType now = car != null ? car.vehicleType : null;
            VehicleInstance instance = car != null ? car.vehicleInstance : null;
            if (now == null || instance == null || ModCars.Waiting)
            {
                return false;   // (the names are the model's while a save is being written)
            }
            bool clone = RoofCargoRules.IsClone(now.vehicleTypeName);
            bool instanceClone = RoofCargoRules.IsClone(instance.vehicleTypeName);
            bool want = (clone || instanceClone || GarageState.Of(instance.id) != null) && Wants(instance.id, now.vehicleTypeName);
            if (clone == want && instanceClone == want)
            {
                return false;
            }
            if (instanceClone != want)
            {
                SetInstance(instance, want);
            }
            if (clone != want)
            {
                SetController(car, want);
            }
            return true;
        }

        private static void SetInstance(VehicleInstance instance, bool want)
        {
            VehicleType model = ModelOf(instance.vehicleTypeName);
            if (model == null)
            {
                return;
            }
            if (want)
            {
                VehicleType copy = TypeFor(model);   // registered first: the name must be one the game can look up
                if (copy != null)
                {
                    instance.vehicleTypeName = copy.vehicleTypeName;
                }
            }
            else
            {
                instance.vehicleTypeName = model.vehicleTypeName;
            }
        }

        private static void SetController(VehicleController car, bool want)
        {
            VehicleType model = ModelOf(car.vehicleType.vehicleTypeName);
            if (model == null)
            {
                return;
            }
            VehicleType type = want ? TypeFor(model) : model;
            if (type != null)
            {
                car.vehicleType = type;
            }
        }

        /// <summary>
        /// Every vehicle of the save given its type, in the world or not (a van parked in a warehouse slot has its room too): at a load, and when the
        /// builds, the option or a session change. Returns how many names changed.
        /// </summary>
        public static int AlignInstances(GameInstance save)
        {
            if (save == null || save.VehicleInstances == null || ModCars.Waiting)
            {
                return 0;
            }
            int changed = 0;
            List<VehicleInstance> all = save.VehicleInstances;
            for (int i = 0; i < all.Count; i++)
            {
                VehicleInstance v = all[i];
                if (v == null || v.vehicleTypeName == null)
                {
                    continue;
                }
                bool want = Wants(v.id, v.vehicleTypeName);
                if (RoofCargoRules.IsClone(v.vehicleTypeName) != want)
                {
                    string before = v.vehicleTypeName;
                    SetInstance(v, want);
                    changed += v.vehicleTypeName != before ? 1 : 0;
                }
            }
            return changed;
        }

        /// <summary>Every car back as the game made it: the instances and the cars in the world. Taking the feature off, the Garage letting go, and a stand-down.</summary>
        public static void RevertAll(GameInstance save)
        {
            if (Types.Count == 0)
            {
                return;
            }
            if (save != null && save.VehicleInstances != null)
            {
                List<VehicleInstance> all = save.VehicleInstances;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && RoofCargoRules.IsClone(all[i].vehicleTypeName))
                    {
                        SetInstance(all[i], false);
                    }
                }
            }
            List<VehicleController> cars = VehicleHelper.AllPlayerVehicles;
            for (int i = 0; cars != null && i < cars.Count; i++)
            {
                VehicleController car = cars[i];
                if (car != null && car.vehicleType != null && RoofCargoRules.IsClone(car.vehicleType.vehicleTypeName) && GoingPublic.MineVehicle(car))   // never another player's
                {
                    SetController(car, false);
                }
            }
        }

        // ---------------------------------------------------------------- the texts

        /// <summary>
        /// A copy's name has no text of its own: the game shows a car's name by looking its type's name up in its language tables, so each copy's
        /// is written into every table with the model's own text (English where a table lacks it). Redone when the language or a table changes,
        /// which the Garage's walk asks of once a second: a reference and a string compared. Nothing when no copy has been made.
        /// </summary>
        public static void Texts()
        {
            if (Types.Count == 0)
            {
                return;
            }
            FieldInfo field = GameContract.LocaleTables.Field;
            if (!(field?.GetValue(null) is Dictionary<string, Dictionary<string, string>> tables))
            {
                return;
            }
            string locale = LocalizorManager.LoadedLocale;
            if (ReferenceEquals(tables, _tablesSeen) && locale == _localeSeen && _writtenFor == Types.Count)
            {
                return;
            }
            _tablesSeen = tables;
            _localeSeen = locale;
            _writtenFor = Types.Count;
            foreach (KeyValuePair<string, VehicleType> pair in Types)
            {
                string model = RoofCargoRules.Base(pair.Key);
                string fallback = null;   // the language shown first, else any language that has the text
                if (locale != null && tables.TryGetValue(locale, out Dictionary<string, string> shown) && shown != null)
                {
                    shown.TryGetValue(model, out fallback);
                }
                foreach (Dictionary<string, string> table in tables.Values)
                {
                    if (fallback == null && table != null && table.TryGetValue(model, out string text))
                    {
                        fallback = text;
                    }
                }
                foreach (Dictionary<string, string> table in tables.Values)
                {
                    if (table != null)
                    {
                        table[pair.Key] = table.TryGetValue(model, out string own) ? own : fallback ?? model;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- tests

        /// <summary>The names the Garage's tests print: the model and the copy of a car, for a check line.</summary>
        public static string Describe(VehicleController car)
        {
            string controller = car != null && car.vehicleType != null ? car.vehicleType.vehicleTypeName : "(none)";
            string instance = car != null && car.vehicleInstance != null ? car.vehicleInstance.vehicleTypeName : "(none)";
            VehicleType seen = car != null && car.vehicleInstance != null ? car.vehicleInstance.VehicleType : null;
            return "instance " + instance + " (room " + (seen != null ? seen.maxCargoCapacity.ToString() : "?") + "), controller " + controller + " (room "
                   + (car != null && car.vehicleType != null ? car.vehicleType.maxCargoCapacity.ToString() : "?") + ")";
        }

        /// <summary>The names an owner's save would be written with, for a copy of the save's vehicle list: a copy's name never among them.</summary>
        public static int CopiesWritten(IReadOnlyList<VehicleInstance> vehicles)
        {
            int count = 0;
            for (int i = 0; vehicles != null && i < vehicles.Count; i++)
            {
                count += vehicles[i] != null && RoofCargoRules.IsClone(ModCarCatalogue.OnDisk(vehicles[i].vehicleTypeName)) ? 1 : 0;
            }
            return count;
        }

        /// <summary>For the check line: how many of the save's vehicles hold a copy's name now.</summary>
        public static int CopiesNow(GameInstance save)
        {
            int count = 0;
            for (int i = 0; save != null && save.VehicleInstances != null && i < save.VehicleInstances.Count; i++)
            {
                count += save.VehicleInstances[i] != null && RoofCargoRules.IsClone(save.VehicleInstances[i].vehicleTypeName) ? 1 : 0;
            }
            return count;
        }
    }
}
