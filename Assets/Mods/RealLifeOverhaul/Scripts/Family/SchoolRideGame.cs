using System;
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
            FamilySave s = FamilyState.S;
            int day = TimeHelper.CurrentDay;
            if (_day != day || _street != s.HomeStreet || _number != s.HomeNumber)
            {
                _day = day;
                _street = s.HomeStreet;
                _number = s.HomeNumber;
                _metres = Measure(s.HomeStreet, s.HomeNumber);
            }
            metres = _metres;
            return _metres >= 0f;
        }

        /// <summary>Forgets the day's answer (a new save, or the player asking for a fresh look).</summary>
        public static void Forget()
        {
            _day = -1;
            _metres = -1f;
            _street = null;
        }

        private static float Measure(string street, int number)
        {
            Func<Vector3, float, float> ask = FamilyBridges.BusStopWithin;
            if (ask == null || !FamilyPlaces.At(street, number, out Venue home))
            {
                return -1f;
            }
            return ask(home.Door, SchoolRideRules.NearMetres);
        }
    }
}
