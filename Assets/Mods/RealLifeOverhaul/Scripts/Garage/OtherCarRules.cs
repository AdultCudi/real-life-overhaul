using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul
{
    /// <summary>Why a car of another mod is, or is not, dealt in at the Car Showroom (<see cref="OtherCarRules"/>).</summary>
    public enum OtherCarVerdict : byte
    {
        Offered = 0,        // the car passes: it is bought and sold at the showroom
        NotACar = 1,        // a hand vehicle, a scooter, a truck, a delivery job's car, one with no tank or a price under the showroom's floor
        TooDear = 2,        // its price is above what a draw of the market can hold
        NoPrefab = 3,       // the game finds no prefab for the type, so it could not stand one
        NoController = 4,   // the prefab has no vehicle controller
        NoBody = 5,         // no body collider where the game reads it, or no body meshes to paint
        WrongSize = 6,      // its body does not fit a place of the lot
        NoPaint = 7,        // its body takes none of the game's colours
        NotDrawn = 8,       // a material of it is left on a shader this graphics device does not draw
        Capped = 9,         // the market already holds the most models of other mods
        Faulted = 10        // the reading of the cars stopped on a fault, so none is offered in this save
    }

    /// <summary>What is known of one car of another mod before it is judged: read from the game by <see cref="OtherCars"/>, plain here.</summary>
    public sealed class OtherCarFacts
    {
        public float Price;         // the vehicle type's price
        public bool Motor;          // it has a fuel tank
        public bool Carried;        // a hand vehicle, a scooter, or one spawned in the player's hands or with the pedestrian camera
        public bool Untouched;      // the driving model's kind for it is Untouched or Truck
        public bool DeliveryJob;    // its name says it is a delivery job's car
        public bool Prefab;         // the game found its prefab
        public bool Controller;     // ...which has a vehicle controller
        public bool Looks;          // ...and the game's car features with at least one body mesh to paint
        public bool BodyKnown;      // ...and a body collider the game reads
        public float Length, Width; // metres, of that collider's bounds: the larger and the smaller side
    }

    /// <summary>
    /// The rules for the cars other mods bring to the Car Showroom's market, game-free so EconomyCheck --other-cars reads the same
    /// table. A car is dealt in only when it can be stood and painted as the game's own cars are: its prefab is found and reads as a
    /// car, its body fits a place of the lot, its materials are drawn by this graphics device after <see cref="BundleShaders.Match"/>
    /// and its body takes the game's colours (the market names one for every car). A car that fails is left out, and the log says why,
    /// once, by name. At most <see cref="ModelsMost"/> models of other mods are in the draw, chosen by a stable hash of their names so
    /// that every machine with the same mods picks the same. Nothing here runs per frame.
    /// </summary>
    public static class OtherCarRules
    {
        public const int PriceLeast = 1000;        // money: the showroom's own floor, under which the game's cars are not stocked either (DealerGame.Models)
        public const int PriceMost = 5000000;      // money: the game's dearest car is 720,000; above this is a typo that would skew every draw
        public const int ModelsMost = 12;          // models: a pack of fifty cars must not turn the market into that pack (ours are 7, the game's about 17)
        public const float LengthLeast = 2.4f;     // metres: a body shorter than this is a toy or a bicycle, not a car
        public const float LengthMost = 6.4f;      // metres: a place of the lot is 6.2 m deep (DealerCatalogue.SpotDepth) and the game's limousine is the longest car sold
        public const float WidthLeast = 1.2f;      // metres
        public const float WidthMost = 2.8f;       // metres: a place is 3.4 m across (DealerCatalogue.SpotWidth)

        /// <summary>The first thing that rules a car out, in the order a reader would check it; <see cref="OtherCarVerdict.Offered"/> when nothing does.</summary>
        public static OtherCarVerdict Fit(OtherCarFacts f)
        {
            if (f.Carried || !f.Motor || f.Untouched || f.DeliveryJob || !(f.Price >= PriceLeast))
            {
                return OtherCarVerdict.NotACar;
            }
            if (f.Price > PriceMost)
            {
                return OtherCarVerdict.TooDear;
            }
            if (!f.Prefab)
            {
                return OtherCarVerdict.NoPrefab;
            }
            if (!f.Controller)
            {
                return OtherCarVerdict.NoController;
            }
            if (!f.Looks || !f.BodyKnown)
            {
                return OtherCarVerdict.NoBody;
            }
            bool fits = f.Length >= LengthLeast && f.Length <= LengthMost && f.Width >= WidthLeast && f.Width <= WidthMost;   // a NaN fits nothing
            return fits ? OtherCarVerdict.Offered : OtherCarVerdict.WrongSize;
        }

        /// <summary>
        /// The verdict after the materials were matched: a material left on a shader that is not drawn (<paramref name="left"/>) is the
        /// root of a body that shows no paint, so it is said first; then a body whose materials take none of the game's colours.
        /// </summary>
        public static OtherCarVerdict Look(bool paints, int left)
        {
            return left > 0 ? OtherCarVerdict.NotDrawn : paints ? OtherCarVerdict.Offered : OtherCarVerdict.NoPaint;
        }

        /// <summary>A body's two sides from its collider's extents: the larger is its length, the smaller its width (a body modelled along x is the same car).</summary>
        public static void Sides(float x, float z, out float length, out float width)
        {
            float a = Math.Abs(x), b = Math.Abs(z);
            length = Math.Max(a, b);
            width = Math.Min(a, b);
        }

        /// <summary>True for a type whose name says it belongs to a delivery job (the game's own jobs spawn such a car for the job, not for sale).</summary>
        public static bool IsDeliveryJob(string typeName)
        {
            return typeName != null && typeName.IndexOf("deliveryjob", StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// Chooses the models that go in the draw from the names that passed: at most <paramref name="most"/>, those with the smallest
        /// hash of the name (ties by ordinal order), so the choice does not depend on the order the mods loaded in, nor on the machine or
        /// its language. The kept names go into <paramref name="kept"/> in ordinal order; the others are <see cref="OtherCarVerdict.Capped"/>.
        /// </summary>
        public static void Pick(IReadOnlyList<string> offered, int most, List<string> kept)
        {
            kept.Clear();
            if (offered == null || most <= 0)
            {
                return;
            }
            var order = new List<string>(offered.Count);
            for (int i = 0; i < offered.Count; i++)
            {
                if (offered[i] != null && !order.Contains(offered[i]))
                {
                    order.Add(offered[i]);
                }
            }
            order.Sort(ByHash);
            for (int i = 0; i < order.Count && i < most; i++)
            {
                kept.Add(order[i]);
            }
            kept.Sort(StringComparer.Ordinal);
        }

        private static int ByHash(string a, string b)
        {
            uint ha = Fnv1a(a), hb = Fnv1a(b);
            return ha != hb ? ha.CompareTo(hb) : string.CompareOrdinal(a, b);
        }

        /// <summary>The 32-bit FNV-1a hash of a text's UTF-16 units: the same on every machine, whatever its culture.</summary>
        public static uint Fnv1a(string text)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; text != null && i < text.Length; i++)
                {
                    h = (h ^ text[i]) * 16777619u;
                }
                return h;
            }
        }

        /// <summary>
        /// True when the game gave no words for a type: nothing, the type's own name back, or one word with a colon in it (the mod's prefix
        /// and the type's name, which is what the game's text lookup returns for a key it does not have).
        /// </summary>
        public static bool IsKey(string words, string typeName)
        {
            if (string.IsNullOrWhiteSpace(words))
            {
                return true;
            }
            return string.Equals(words, typeName, StringComparison.Ordinal) || (words.IndexOf(':') >= 0 && words.IndexOf(' ') < 0);
        }

        /// <summary>
        /// A plain name from a type's name where the mod ships no words: what follows the mod's colon and the type's first underscore (the game's own
        /// "vehicletype_"), underscores as spaces, each word starting with a capital ("empiremustanggt:vehicletype_mustanggt" is "Mustanggt"). A name
        /// that leaves nothing comes back as it is. Never throws.
        /// </summary>
        public static string Tidy(string typeName)
        {
            if (string.IsNullOrWhiteSpace(typeName))
            {
                return string.Empty;
            }
            string stem = typeName.Substring(typeName.LastIndexOf(':') + 1);
            stem = stem.Substring(stem.IndexOf('_') + 1);
            var text = new StringBuilder(stem.Length);
            bool start = true;
            for (int i = 0; i < stem.Length; i++)
            {
                char c = stem[i];
                if (c == '_' || c == ' ')
                {
                    start = true;
                    continue;
                }
                if (start && text.Length > 0)
                {
                    text.Append(' ');
                }
                text.Append(start ? char.ToUpperInvariant(c) : c);
                start = false;
            }
            return text.Length > 0 ? text.ToString() : typeName;
        }

        /// <summary>The reason a car is left out, in words for the log.</summary>
        public static string Why(OtherCarVerdict verdict)
        {
            switch (verdict)
            {
                case OtherCarVerdict.NotACar: return "it is not a car the showroom stocks (a hand vehicle, scooter, truck or delivery job's car, with no tank, or priced under " + PriceLeast + ")";
                case OtherCarVerdict.TooDear: return "its price is over " + PriceMost;
                case OtherCarVerdict.NoPrefab: return "the game finds no prefab for it";
                case OtherCarVerdict.NoController: return "its prefab has no vehicle controller";
                case OtherCarVerdict.NoBody: return "its prefab has no body collider at CarHolder/Colliders/BodyCollider, or no body meshes to paint";
                case OtherCarVerdict.WrongSize: return "its body does not fit a place of the lot (length " + LengthLeast.ToString("0.#", CultureInfo.InvariantCulture) + " to "
                                                       + LengthMost.ToString("0.#", CultureInfo.InvariantCulture) + " m, width " + WidthLeast.ToString("0.#", CultureInfo.InvariantCulture)
                                                       + " to " + WidthMost.ToString("0.#", CultureInfo.InvariantCulture) + " m)";
                case OtherCarVerdict.NoPaint: return "its body takes none of the game's colours, so the car could not show the colour the market names";
                case OtherCarVerdict.NotDrawn: return "a material of it is on a shader this graphics device does not draw and the game has none of that name to replace it";
                case OtherCarVerdict.Capped: return "the market holds " + ModelsMost + " models of other mods at most";
                case OtherCarVerdict.Faulted: return "the reading of the cars of other mods stopped on a fault, so none is offered in this save";
                default: return "it passes every check";
            }
        }

        /// <summary>
        /// The check's one line for a car: what was matched (<paramref name="materials"/> is -1 for a car that was not examined that far), its body, whether it
        /// takes the game's paint, its price, and the verdict. A car left out is named once, with the reason.
        /// </summary>
        public static string Line(string type, OtherCarVerdict verdict, int materials, int shaders, int repointed, int left, float length, float width, bool paints, float price)
        {
            var inv = CultureInfo.InvariantCulture;
            var line = new StringBuilder(160);
            line.Append("Other cars check (").Append(type).Append("): ");
            if (materials >= 0)
            {
                line.Append(materials.ToString(inv)).Append(" materials, ").Append(shaders.ToString(inv)).Append(" shaders, ").Append(repointed.ToString(inv))
                    .Append(" repointed to the game's own, ").Append(left.ToString(inv)).Append(" left; ");
            }
            if (length > 0f || width > 0f)
            {
                line.Append("body ").Append(length.ToString("0.00", inv)).Append(" x ").Append(width.ToString("0.00", inv)).Append(" m; ");
            }
            if (materials >= 0)
            {
                line.Append("paint ").Append(paints ? "yes" : "no").Append("; ");
            }
            line.Append("price ").Append(price.ToString("0", inv)).Append(": ");
            line.Append(verdict == OtherCarVerdict.Offered ? "OFFERED" : "LEFT OUT (" + Why(verdict) + ")");
            return line.ToString();
        }

        /// <summary>The summary line of one load: how many cars of other mods there were, how many are offered, how many left out.</summary>
        public static string Summary(int cars, int offered, bool failed)
        {
            var inv = CultureInfo.InvariantCulture;
            return "Other cars check (load): " + cars.ToString(inv) + " car(s) of other mods, " + offered.ToString(inv) + " offered, " + (cars - offered).ToString(inv)
                   + " left out: " + (failed ? "WARN (the matching stopped on a fault; the log says which)" : "PASS");
        }
    }
}
