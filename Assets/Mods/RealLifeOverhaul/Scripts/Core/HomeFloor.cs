using System;
using Buildings;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// How large a home is. The game keeps two figures of a building: its whole floor (Building.totalSqm, 443 square metres and more for every
    /// residential building of the city) and the one home's in it, by the building's size (BuildingSizeData.squareMeters: 54, 96, 204 or 589, a
    /// Hamptons house's whole floor). A home is the second, the one the player walks about in and the one the game's rent is for; a flat bought in
    /// the Property app counts as large as the app sold it where that is more. Every rule and page about a home's size asks here: family life
    /// (room for the household, the partner's wish for a bigger one) and a home's insurance. Asked on a press, a page or a day's turn, never per frame.
    /// </summary>
    internal static class HomeFloor
    {
        /// <summary>The square metres of the largest flat the player bought in a building, 0 for none (Wiring, from the property business). Null until linked.</summary>
        public static Func<Building, int> Bought;

        /// <summary>A home's square metres; 0 where the game does not say.</summary>
        public static int Of(BuildingRegistration home)
        {
            Building b = GameRegistrations.BuildingOf(home);
            return b != null ? Mathf.Max(Own(b), Bought != null ? Bought(b) : 0) : 0;
        }

        // The one home in a building of its size, as the game has it; 0 for a size it has no data of, for which BuildingSizeHelper.GetData throws.
        private static int Own(Building b)
        {
            try
            {
                BuildingSizeData size = BuildingSizeHelper.GetData(b.BuildingSize);
                return size != null ? Mathf.Max(0, size.squareMeters) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }
}
