using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>Where a roof box stands on a car and how its modelled shape is scaled to fit: from <see cref="RoofCargoRules.Layout"/>.</summary>
    public readonly struct RoofBoxFit
    {
        public readonly float Z;         // metres: the middle of the box along the car, the vehicle's own space (+Z forwards)
        public readonly float Y;         // metres: the underside of the box, above the ground under the car
        public readonly float Length;    // metres, along the car
        public readonly float Width;     // metres, across it
        public readonly float Height;    // metres

        public RoofBoxFit(float z, float y, float length, float width, float height)
        {
            Z = z;
            Y = y;
            Length = length;
            Width = width;
            Height = height;
        }

        /// <summary>The scale of the modelled shape (1.60 long, 0.78 wide, 0.34 tall) that gives this box: across, up, along.</summary>
        public float ScaleX => Width / RoofCargoRules.ModelWidth;

        public float ScaleY => Height / RoofCargoRules.ModelHeight;

        public float ScaleZ => Length / RoofCargoRules.ModelLength;
    }

    /// <summary>
    /// What a roof box is: the rules of the extra room it gives a car and of the type name that room is kept under. Pure, no Unity or game
    /// types, linked into the offline checkers. The game keeps a car's room on its vehicle TYPE (a ScriptableObject shared by every car of the
    /// model), found by a name; a car with roof boxes is given a type of its own, a copy of its model's with the room raised, whose name is its
    /// model's name and <see cref="Suffix"/>. The game finds the car's prefab, icon and collider by the id between the first and the second
    /// underscore of the name, so the copy is drawn as its model. Every reader of a type name that compares it or looks it up goes through
    /// <see cref="Base"/>, which turns the copy's name back into its model's, and the save never holds a copy's name (RoofCargoGame, ModCars).
    /// COST: nothing per frame; static functions on short strings, a name's other form kept after the first time (a few dozen at most).
    /// </summary>
    public static class RoofCargoRules
    {
        public const int Extra = 4;                    // stacks of cargo room a roof box adds (the post's own number)
        public const string Suffix = "_roofbox";       // after the model's name; one underscore, after the id the game cuts the prefab's name at
        public const float ModelLength = 1.60f;        // metres: the modelled roof box (PropAssets/models/car_roof_box), along the car
        public const float ModelWidth = 0.78f;         // metres
        public const float ModelHeight = 0.34f;        // metres
        public const float BarTop = 0.11f;             // metres: the top of a modelled roof bar above its pivot (the bars' feet line)
        public const float LongestToFit = 0.82f;       // metres: a roof shorter than this cannot take the box (the Rack's own minimum is 0.90)
        public const float NarrowestToFit = 0.40f;     // metres: the roof's half width the box needs
        public const float RoofClearance = 0.08f;      // metres: the box ends this much inside the roof's level length
        public const float BarsShare = 0.56f;          // the share of the roof's length between the two bars (they stand at 22% and 78%)
        public const float OverBars = 0.24f;           // metres: the box stands this far past the bars on a long roof, 0.12 each side
        public const float Price = 1500f;              // at today's prices, times the body factor: 375 a stack, between the cheapest cars' per stack and the dearest
        public const string GameTypePrefix = "ba:vehicletype_";    // before the id of a car of the game's
        public const string LimoId = "limo";                       // the game's private driver contracts compare this type's name exactly
        public const string DeliveryJobId = "umcdesertdeliveryjob";   // a job's vehicle, never the player's to fit
        public const string LessonVanId = "umcdesert";             // the starter van: the tutorial's warehouse lesson names its type exactly (HasPurchasedVehicle, HasAssignedVehicleToWarehouse)
        public const string LessonDone = "tutorial_quest_warehouse_driver_objective_2";   // the lesson's entry that reads it last (the quest bundle QuestWarehouseDriver)

        private static readonly object Lock = new object();
        private static readonly Dictionary<string, string> Bases = new Dictionary<string, string>(32, StringComparer.Ordinal);    // a copy's name to its model's
        private static readonly Dictionary<string, string> Clones = new Dictionary<string, string>(32, StringComparer.Ordinal);   // a model's name to its copy's

        private static readonly HashSet<string> Named = new HashSet<string>(StringComparer.Ordinal);   // the models some private driver contract of the game names (read once by RoofCargoGame)

        /// <summary>
        /// Records a model some private driver contract of the game lists as usable. The game's driver dialog and its garage drop-off compare a car's type name with the contract's list
        /// exactly, so a copy's name would be refused there: such a model is never given roof boxes (<see cref="Eligible"/>), and no copy can stand at those places.
        /// </summary>
        public static void NameByContract(string typeName)
        {
            if (!string.IsNullOrEmpty(typeName))
            {
                lock (Lock)
                {
                    Named.Add(Base(typeName));
                }
            }
        }

        /// <summary>True for a model some private driver contract names (<see cref="NameByContract"/>).</summary>
        public static bool IsNamedByContract(string typeName)
        {
            lock (Lock)
            {
                return typeName != null && Named.Contains(Base(typeName));
            }
        }

        /// <summary>Forgets the contracts' names (a game that loads its contracts again).</summary>
        public static void ForgetContracts()
        {
            lock (Lock)
            {
                Named.Clear();
            }
        }

        /// <summary>True for the name of a copy made for roof boxes.</summary>
        public static bool IsClone(string typeName)
        {
            return typeName != null && typeName.Length > Suffix.Length && typeName.EndsWith(Suffix, StringComparison.Ordinal);
        }

        /// <summary>The model's name for a copy's name; any other name as it is, null as null. The one rule every comparison of a type name goes through.</summary>
        public static string Base(string typeName)
        {
            if (!IsClone(typeName))
            {
                return typeName;
            }
            lock (Lock)
            {
                if (!Bases.TryGetValue(typeName, out string model))
                {
                    model = typeName.Substring(0, typeName.Length - Suffix.Length);
                    Bases[typeName] = model;
                }
                return model;
            }
        }

        /// <summary>The name of a model's copy for roof boxes (a copy's own name gives itself); null as null.</summary>
        public static string CloneName(string typeName)
        {
            if (typeName == null)
            {
                return null;
            }
            string model = Base(typeName);
            lock (Lock)
            {
                if (!Clones.TryGetValue(model, out string clone))
                {
                    clone = model + Suffix;
                    Clones[model] = clone;
                }
                return clone;
            }
        }

        /// <summary>
        /// Whether a model of car may be given roof boxes: it has room to add to, it takes roof bars (not a sports car, truck or the one
        /// the table does not know), and it is not a car the game's own contracts name exactly (the limo) or a job's.
        /// </summary>
        public static bool Eligible(string baseName, CarKind kind, int baseRoom)
        {
            string model = Base(baseName);
            string id = model != null && model.StartsWith(GameTypePrefix, StringComparison.Ordinal) ? model.Substring(GameTypePrefix.Length) : model;
            return baseRoom >= 1 && model != null && id != LimoId && id != DeliveryJobId && !IsNamedByContract(model)
                   && GarageFit.Rack(model, kind) && GarageFit.TryGet(model, out CarFit fit) && Layout(fit, out _);
        }

        /// <summary>The cargo room of a car with roof boxes (<paramref name="on"/>) or without.</summary>
        public static int Room(int baseRoom, bool on)
        {
            return baseRoom + (on ? Extra : 0);
        }

        /// <summary>The boxes may come off a car only when it holds no more stacks than it holds without them.</summary>
        public static bool CanTakeOff(int stacksHeld, int baseRoom)
        {
            return stacksHeld <= baseRoom;
        }

        /// <summary>
        /// Whether a car should have its room raised now: the Garage and the option on, outside a Going Public session, its build holding roof
        /// bars and the boxes, and its model one that takes them. The one place the question is answered.
        /// </summary>
        public static bool Wanted(bool garageOn, bool optionOn, bool inSession, bool buildBoxes, bool buildBars, bool eligible, bool held = false)
        {
            return garageOn && optionOn && !inSession && buildBoxes && buildBars && eligible && !held;
        }

        /// <summary>
        /// True while the starter van must keep its model's type name: the tutorial is on and its warehouse lesson has not yet read the van by that
        /// name (a copy's name is a name it does not know, so a van with boxes would never finish the lesson).
        /// </summary>
        public static bool HeldForLesson(string typeName, bool tutorialOn, bool lessonDone)
        {
            string model = Base(typeName);
            string id = model != null && model.StartsWith(GameTypePrefix, StringComparison.Ordinal) ? model.Substring(GameTypePrefix.Length) : model;
            return tutorialOn && !lessonDone && id == LessonVanId;
        }

        /// <summary>The box's place on a roof, from the roof as GarageAssets measured it; false when the roof cannot take it.</summary>
        public static bool Layout(in CarFit fit, out RoofBoxFit box)
        {
            float roofLength = fit.RoofTo - fit.RoofFrom;
            if (roofLength < LongestToFit || fit.RoofHalfWidth < NarrowestToFit)
            {
                box = default;
                return false;
            }
            // The box covers both bars: at least the modelled length, longer on a long roof, never past the roof's level part.
            float length = Math.Max(ModelLength, BarsShare * roofLength + OverBars);
            length = Math.Min(length, roofLength - RoofClearance);
            float width = Math.Min(ModelWidth, 2f * fit.RoofHalfWidth * 0.80f);
            box = new RoofBoxFit((fit.RoofFrom + fit.RoofTo) * 0.5f, fit.RoofFootHeight + BarTop, length, width, ModelHeight);
            return true;
        }

        /// <summary>What a roof box costs on this kind of car, at today's prices before the multiplier: its base figure times the body's factor.</summary>
        public static float PriceBase(float bodyFactor)
        {
            return Price * bodyFactor;
        }
    }
}
