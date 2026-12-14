using System;
using System.Collections.Generic;
using Buildings;
using Entities;
using Helpers;
using Streets;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The buildings the game lets for rent, for the Property app's to let table. One pass over the save's registrations, the same test as the map dock's For rent count
    /// (available, not rented by the player, nothing trading in it) and its place in the estate's own list of the city, so a row names a building the rest of the
    /// app already knows. Read when the table opens and again each game day, never a frame. Display only: no registration, rent or price is changed, and renting
    /// stays the game's own button on the building's panel. Nothing is saved or sent; a building a guest rents in Going Public is rented on every machine, so it leaves
    /// the list on its own.
    /// </summary>
    internal static partial class EstateGame
    {
        private static readonly List<ToLetListing> ToLetRows = new List<ToLetListing>(256);
        private static int _toLetDay = int.MinValue;
        private static bool _toLetStale = true;

        /// <summary>The next <see cref="ToLet"/> reads the game again (the app was opened, or something was let): it is cheap, and a building taken since must not show.</summary>
        internal static void ToLetStale()
        {
            _toLetStale = true;
        }

        /// <summary>The city's buildings to let in <see cref="ToLetRules.Order"/> order, read again when stale or when the game day has changed.</summary>
        internal static IReadOnlyList<ToLetListing> ToLet()
        {
            GameInstance save = Save;
            if (save == null)
            {
                ToLetRows.Clear();
                _toLetStale = true;
                return ToLetRows;
            }
            if (!_toLetStale && _toLetDay == save.Day)
            {
                return ToLetRows;
            }
            ToLetRows.Clear();
            List<BuildingRegistration> all = save.BuildingRegistrations;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || !reg.AvailableForRent || reg.RentedByPlayer || reg.BuildingOwnedByPlayer || string.IsNullOrEmpty(reg.StreetName)
                    || !(string.IsNullOrEmpty(reg.businessTypeName) || reg.businessTypeName == EmptyType))
                {
                    continue;
                }
                CityBuilding cb = FindAt(reg.StreetName, reg.StreetNumber);
                if (cb == null || cb.B == null || cb.Holding != null || SpecialBuildings.Holds(reg.StreetName, reg.StreetNumber))
                {
                    continue;   // not a building of the city as the estate reads it, the player's own, or one the mod keeps off the market
                }
                int rent;
                try
                {
                    rent = cb.B.GetBuildingDailyMarketRent();
                }
                catch (Exception)
                {
                    continue;   // a building the game cannot price is left out
                }
                ToLetRows.Add(new ToLetListing
                {
                    Place = cb.Place, District = cb.District, Use = UseOf(cb.B.BuildingType), Sqm = UnitSqm(cb.B), RentDay = Math.Max(0, rent),
                    Traffic = Math.Max(0, Math.Min(100, cb.B.trafficIndex))
                });
            }
            ToLetRows.Sort(ToLetRules.Order);
            _toLetDay = save.Day;
            _toLetStale = false;
            return ToLetRows;
        }

        /// <summary>
        /// Takes the player to a building on the city map, as the game focuses one (CityMap.FocusOnBuilding): where the game's own panel shows it and its own button rents it.
        /// Where the map cannot open (no map yet, or the player is somewhere it is shut) the game's destination is set to it instead, as <see cref="Locate"/> does.
        /// </summary>
        internal static bool ShowOnMap(string place)
        {
            Address address = AddressOf(place);
            CityManager city = InstanceBehavior<CityManager>.Instance;
            CityBuildingController controller = address != null && city != null ? city.FindCityBuildingController(address) : null;
            if (controller == null || city.cityMap == null || !CityMap.CanOpenMap())
            {
                return Locate(place);
            }
            city.cityMap.FocusOnBuilding(controller);
            return true;
        }
    }
}
