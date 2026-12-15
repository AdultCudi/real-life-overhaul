using System;
using Buildings;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// The one place the school run's choice reads the game: whether the player's private driver contract is running and paid, and
    /// whether a bus stop of the city's bus network stands near the home (asked through <see cref="FamilyBridges.BusStopWithin"/>,
    /// which the Wiring gives it). Only the player's own contract and home, never another player's. Each read is a small method of
    /// its own, so a game update that changes a member changes one of them. The home's stop is found once a day and again when the
    /// home changes, never per frame. COST: none per frame; one pass over the buildings and the stops, once a game day, when a
    /// child's choice, the weekly bill or a school morning asks.
    /// </summary>
    internal static class SchoolRideGame
    {
        private static int _day = -1;
        private static string _street;
        private static int _number;
        private static float _metres = -1f;
        private static bool _buses;
        private const string Hamptons = "ba:neighborhood_thehamptons";

        /// <summary>
        /// The last <see cref="StopNearHome"/> could not tell yet (the bus network's stops are still being laid out): the answer was not kept,
        /// and a fallback because of it is not told.
        /// </summary>
        public static bool Pending { get; private set; }

        /// <summary>The player has a private driver contract and the last day's fee was paid.</summary>
        public static bool DriverPaid()
        {
            try
            {
                GameInstance save = SaveGameManager.Current;
                return save != null && !save.activePrivateDriverContractUnpaid && Contract();
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool Contract()
        {
            return PrivateDriverHelpers.GetActiveContract() != null;
        }

        /// <summary>Whether a bus stop stands within <see cref="SchoolRideRules.NearMetres"/> of the home door; the distance in <paramref name="metres"/> (-1 when none).</summary>
        public static bool StopNearHome(out float metres)
        {
            HomeAddress(out string street, out int number);   // the address Measure reads, so a home that changes in the day is measured again
            int day = TimeHelper.CurrentDay;
            bool buses = Settings.Buses;
            if (_day != day || _buses != buses || _street != street || _number != number)
            {
                float measured = Measure();
                if (!SchoolRideRules.Remember(measured))
                {
                    Forget();   // the stops are not laid out yet: no answer to keep, ask again next time
                    Pending = true;
                    metres = -1f;
                    return false;
                }
                _day = day;
                _buses = buses;
                _street = street;
                _number = number;
                _metres = measured;
            }
            Pending = false;
            metres = _metres;
            return _metres >= 0f;
        }

        /// <summary>Forgets the day's answer: a save was loaded or left (FamilyState), a layout was not finished, or the buses were switched.</summary>
        public static void Forget()
        {
            _day = -1;
            _metres = -1f;
            _street = null;
            _number = 0;
            _buses = false;
            Pending = false;
        }

        /// <summary>
        /// Whether the home stands in the Hamptons, where the bus network has no stop: its lines join the game's subway stations (TransitMap) and the
        /// district has none (the westmost station is Industry City's, 356 m or more east of the nearest Hamptons house the player can hold). Read only to word a refusal.
        /// </summary>
        public static bool HomeInHamptons()
        {
            try
            {
                HomeAddress(out string street, out int number);
                return FamilyPlaces.At(street, number, out Venue home) && home.Building != null && home.Building.building != null
                       && home.Building.building.Neighbourhood == Hamptons;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The home's address: the one moved into together, else the home the player has (a parent who never moved in with a partner has none stored).
        private static void HomeAddress(out string street, out int number)
        {
            FamilySave s = FamilyState.S;
            street = s.HomeStreet;
            number = s.HomeNumber;
            if (!string.IsNullOrEmpty(street))
            {
                return;
            }
            try
            {
                BuildingRegistration registration = FamilyPlaces.Home();
                Building b = registration != null ? BuildingHelper.GetBuilding(registration.Address) : null;
                if (b != null)
                {
                    street = b.StreetName;
                    number = b.StreetNumber;
                }
            }
            catch (Exception)
            {
                // a registration the game has no building for is nobody's home
            }
        }

        private static float Measure()
        {
            Func<Vector3, float, float> ask = FamilyBridges.BusStopWithin;
            HomeAddress(out string street, out int number);
            if (ask == null || !FamilyPlaces.At(street, number, out Venue home))
            {
                return -1f;
            }
            return ask(home.Door, SchoolRideRules.NearMetres);
        }
    }
}
