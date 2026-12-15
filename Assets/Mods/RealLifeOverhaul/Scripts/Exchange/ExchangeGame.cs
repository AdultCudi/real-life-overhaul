using System;
using BAModAPI;
using Buildings;
using Helpers;
using RealLifeOverhaul.NewGround;
using Streets;
using UnityEngine;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>
    /// Everything the Exchange House reads from or does to the game: the city's buildings and what they hold, the door's front, where the player
    /// stands and whether a panel may be put up, the day and hour, and the game's own destination. The one file of the folder that names the
    /// game's API; each call is made once a second, on a press or behind a loading screen, never per frame.
    /// </summary>
    public static class ExchangeGame
    {
        public static GameInstance Save => SaveGameManager.Current;
        public static int Today => Save != null ? Save.Day : 0;
        public static int Hour => Save != null ? Save.Hour : 0;

        /// <summary>The city's buildings (the open ones: nothing a DLC keeps); null while the city is not there.</summary>
        public static CityBuildingController[] City()
        {
            CityManager city = InstanceBehavior<CityManager>.Instance;
            return city != null ? GameDlc.Open(city) : null;
        }

        public static string Street(CityBuildingController b) => b != null && b.building != null ? b.building.StreetName : null;

        public static int Number(CityBuildingController b) => b != null && b.building != null ? b.building.StreetNumber : 0;

        public static string Address(CityBuildingController b) => b != null && b.building != null ? b.building.Address.ToFormattedString() : string.Empty;

        /// <summary>The district's game id of a building (the house prefers Lower Manhattan's).</summary>
        public static bool InPreferred(CityBuildingController b) => b != null && b.building != null && b.building.Neighbourhood == ExchangeCatalogue.Preferred;

        public static int Sqm(CityBuildingController b) => b != null && b.building != null ? b.building.totalSqm : 0;

        /// <summary>True for a building that is the player's (rented or owned; in a Going Public session another player's too).</summary>
        public static bool Players(CityBuildingController b) => SpecialBuildings.Players(b);

        /// <summary>True if the building may hold the house now (<see cref="ExchangeRules.Serves"/> on what the game says of it).</summary>
        public static bool Serves(CityBuildingController b)
        {
            if (b == null || b.building == null)
            {
                return false;
            }
            Building info = b.building;
            bool door = b.entranceDoors != null && b.entranceDoors.Length > 0 && b.entranceDoors[0] != null && b.entranceDoors[0].doorTransform != null;
            BuildingRegistration r = b.buildingRegistration;
            string filed = SpecialBuildings.FiledAt(b);
            string reserved = SpecialBuildings.ReservedFor(info.StreetName, info.StreetNumber);
            bool other = (filed != null && filed != ExchangeCatalogue.HomeId) || (reserved != null && reserved != ExchangeCatalogue.HomeId) || IsHeadOffice(info);
            bool noBusiness = r != null && ExchangeRules.NoBusinessIn(r.businessTypeName, r.RentedByPlayer, r.BuildingOwnedByPlayer, r.businessOwnerRivalId);
            bool layout = r == null || !string.IsNullOrEmpty(r.Layout);   // a layout left behind would have the game look for it inside, and go back out
            return ExchangeRules.Serves(info.BuildingType, door, GameMembers.Fenced(info) || GameDlc.Gated(b), info.SpecialService != null || info.IsHamptonsHouse(),
                Offices.Conversions.Holds(info), SpecialBuildings.Players(b), noBusiness, layout, other);
        }

        // A rival's head office is the rival's place (their door, their office hours): the house is never filed in it.
        private static bool IsHeadOffice(Building info)
        {
            Func<string, int, bool> head = ExchangeBridges.HeadOffice;
            return head != null && head(info.StreetName, info.StreetNumber);
        }

        /// <summary>What kept the building at the address from holding the house, in words for the log; null when nothing does.</summary>
        public static string WhyNot(CityBuildingController b)
        {
            if (b == null || b.building == null)
            {
                return "the building is not in this city";
            }
            BuildingRegistration r = b.buildingRegistration;
            if (SpecialBuildings.Players(b))
            {
                return "it is rented or owned by the player" + (GoingPublic.InSession ? " (or, in this session, another player)" : string.Empty);
            }
            if (r != null && !ExchangeRules.NoBusinessIn(r.businessTypeName, false, false, r.businessOwnerRivalId))
            {
                return "a business has opened in it (" + (r.businessTypeName ?? "?") + ")";
            }
            if (IsHeadOffice(b.building))
            {
                return "it is a rival's head office";
            }
            return Serves(b) ? null : "it is not an office with a door for the house";
        }

        /// <summary>The pavement in front of the building's door; false when there is none (no desk then).</summary>
        public static bool Front(CityBuildingController b, out Vector3 front) => JobSpots.Front(b, out front);

        /// <summary>The player's place; false while there is no player.</summary>
        public static bool PlayerAt(out Vector3 at)
        {
            PlayerController player = PlayerHelper.PlayerController;
            at = player != null ? player.transform.position : Vector3.zero;
            return player != null;
        }

        /// <summary>True while the player may be shown the door's panel: outside, on foot, no window of the game's or another desk's open.</summary>
        public static bool MayShowPanel(bool deskOpen)
        {
            return PlayerHelper.PlayerController != null && !BuildingManager.IsInsideBuilding && !PlayerHelper.IsUsingVehicle && !ThirdPersonCamera.IsUiOpen()
                   && !JobDirector.TakesInteractKey && !Careers.CareersDirector.TakesInteractKey && !deskOpen;
        }

        /// <summary>The game's own destination at a building's address, as its "Set destination" does; false with no building there.</summary>
        public static bool Destination(string street, int number, string name)
        {
            return Construction.ConstructionGame.Destination(street, number, Vector3.zero, name, true);
        }

        /// <summary>The direction the pavement runs at the door's front, as a flat vector; false with no pavement edge near enough.</summary>
        public static bool Along(Vector3 front, out float x, out float z)
        {
            bool found = CitySpots.Along(front, out Vector3 direction);
            x = found ? direction.x : 0f;
            z = found ? direction.z : 0f;
            return found && x * x + z * z > 0.0001f;
        }

        /// <summary>A point of pavement with room round it at (or near) a place; false when there is none (a square of people is left out).</summary>
        public static bool Stand(Vector3 place, out Vector3 spot) => CitySpots.Stand(place, ExchangeCatalogue.CrowdRoom, out spot);

        /// <summary>A square of pavement the game's own pedestrians come to and stand in (a crowd), or null with why.</summary>
        public static StationaryAiSpawner Crowd(Vector3 at, float yaw, out string why)
        {
            return PeopleGame.Zone(at, yaw, new Vector3(ExchangeCatalogue.CrowdWidth, PeopleGame.ZoneHeight, ExchangeCatalogue.CrowdDepth), out why);
        }

        /// <summary>A crowd's square taken away, its people back to the game's pools. Safe on null.</summary>
        public static void NoCrowd(ref StationaryAiSpawner zone)
        {
            PeopleGame.Unzone(ref zone);
        }

        /// <summary>The player's wallet in whole money, for the figure a desk line shows next to what is asked.</summary>
        public static long Cash => Save != null ? EndScaleRules.Whole(Save.Money) : 0;
    }
}
