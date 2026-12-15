using System;
using RealLifeOverhaul.Amenities;
using RealLifeOverhaul.Construction;
using RealLifeOverhaul.Landmarks;
using RealLifeOverhaul.Uptown;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The parks and courts on Uptown's empty land (Amenities/AmenityBridges) with the rest of the mod:
        ///
        ///   Claimed   a lot of the district somebody has: a building of the district on it or finished there (Uptown's DistrictBuildings), the player's
        ///             land, a project or a development of the construction game (Construction's ConstructionDirector.Claimed), a landmark's works
        ///             begun on its site (Landmarks' LandmarksDirector.WorksOn)
        ///   Ready     the district stands and the construction game's records are read
        ///
        /// Asked once a second while pieces stand, never per frame; a fault is said once (<see cref="Fault"/>) and the bridge's default answered.
        /// </summary>
        public static class AmenityLinks
        {
            internal static void Connect()
            {
                AmenityBridges.Claimed = Claimed;
                AmenityBridges.Ready = Ready;
            }

            internal static void Disconnect()
            {
                AmenityBridges.Reset();
            }

            private static bool Ready()
            {
                try
                {
                    ConstructionDirector construction = ConstructionDirector.Instance;
                    return DistrictBuildings.Lives && construction != null && construction.ClaimsKnown;
                }
                catch (Exception e)
                {
                    Fault("AmenityLinks.Ready", e);
                    return false;
                }
            }

            private static bool Claimed(string lot)
            {
                try
                {
                    ConstructionDirector construction = ConstructionDirector.Instance;
                    return DistrictBuildings.Occupied(lot) || (construction != null && (construction.Claimed(lot) || construction.TakenFromCity(lot))) || LandmarksDirector.WorksOn(lot);
                }
                catch (Exception e)
                {
                    Fault("AmenityLinks.Claimed", e);
                    return false;
                }
            }
        }
    }
}
