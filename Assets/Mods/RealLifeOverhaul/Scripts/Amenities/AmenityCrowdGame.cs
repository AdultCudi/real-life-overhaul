using Extensions;
using Helpers;
using RealLifeOverhaul.NewGround;
using RealLifeOverhaul.Uptown;
using UnityEngine;
using UnityEngine.AI;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// The game's side of the people at the amenities, apart from the pieces' file: the game's clock and the player's place, and a square of ground the
    /// game's own pedestrians come to and stand in (a copy of one of the game's zones, <see cref="PeopleGame.Zone"/>, taken away with
    /// <see cref="PeopleGame.Unzone"/>). Called once a second by the director and on a press, never per frame.
    /// </summary>
    internal static class AmenityCrowdGame
    {
        /// <summary>The game's day (day 1 a Monday) and hour.</summary>
        public static int Day => TimeHelper.CurrentDay;
        public static int Hour => TimeHelper.CurrentHour;

        /// <summary>Where the player is on the ground and whether they are out of doors; false while nobody is loaded.</summary>
        public static bool PlayerOutside(out float x, out float z)
        {
            x = z = 0f;
            if (PlayerHelper.PlayerController == null || BuildingManager.IsInsideBuilding)
            {
                return false;
            }
            Vector3 at = PlayerHelper.GetPosition();
            x = at.x;
            z = at.z;
            return true;
        }

        /// <summary>A square of ground the game's own pedestrians come to and stand in, or null with why.</summary>
        public static StationaryAiSpawner Crowd(CrowdSquare square, out string why)
        {
            // The game's zone puts a person only where its pedestrian mesh lies within 2 m of a point of the zone (AiSpawnerZone.GetPosition): asked once here, so a square the
            // grown mesh does not reach (the ground not laid, a game build that bakes differently) gets no zone, and the line in the log says so.
            if (!NavMesh.SamplePosition(new Vector3(square.X, UptownLots.GroundY, square.Z), out NavMeshHit _, 2f, NavMeshHelper.NpcNavMeshFilter))
            {
                why = "the pedestrians' walking mesh does not reach " + square.Name;
                return null;
            }
            return PeopleGame.Zone(new Vector3(square.X, UptownLots.GroundY, square.Z), 0f, new Vector3(square.Width, PeopleGame.ZoneHeight, square.Depth), out why);
        }

        /// <summary>A crowd's square taken away, its people back to the game's pools. Safe on null.</summary>
        public static void NoCrowd(ref StationaryAiSpawner zone)
        {
            PeopleGame.Unzone(ref zone);
        }
    }
}
