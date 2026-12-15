using System;
using System.Diagnostics;
using UnityEngine;

namespace RealLifeOverhaul.Uptown
{
    /// <summary>
    /// The parks and courts on the district's empty land as the load lays them: with the parks, behind the loading screen and before the walking ground
    /// grows round them. Their pieces, their plots and what happens to them as land is claimed are Scripts/Amenities'; this director only calls them at
    /// the right moment through the three hooks they fill in at game start (<see cref="AmenitiesLay"/>), so Uptown's ground does not know them. On a load,
    /// never a frame.
    /// </summary>
    public sealed partial class GroundDirector
    {
        /// <summary>Lays the amenities under the art's holder and says in words what stood, or null when their option is off; set at game start by Scripts/Amenities, unset: none.</summary>
        public static Func<Transform, string> AmenitiesLay;

        /// <summary>Lets go what the amenities held at a load (their pieces went with the art); set at game start by Scripts/Amenities.</summary>
        public static Action AmenitiesForget;

        /// <summary>The pieces of an amenity standing over a lot of the plan now; set at game start by Scripts/Amenities, unset: none.</summary>
        public static Func<string, int> AmenitiesOn;

        // With the parks, before the ground grows: the amenities' trees, benches and fences are walked round, and said once.
        private void LayAmenities()
        {
            if (AmenitiesLay == null)
            {
                return;
            }
            long mark = Stopwatch.GetTimestamp();
            string words = AmenitiesLay(GroundGame.ArtRoot);
            if (words == null)
            {
                return;
            }
            Logger?.Info("Uptown: the parks and courts on the empty land: " + words + " in " + Ms(mark).ToString("F0", Inv) + " ms.");
        }
    }
}
