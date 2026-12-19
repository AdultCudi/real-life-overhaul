using System.Collections;
using BAModAPI;
using Helpers;
using UI.Overlays;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Entry by key: the interact key (F unless rebound, or the second one, E, when the game offers no interaction of its
    /// own) near an entrance door goes inside, near one of the player's vehicles gets in. Both use the game's own entry
    /// methods, so opening hours, fees and cargo rules still apply. Cost a frame: the option and the two keys; only on a
    /// press are the features asked whether the key is theirs.
    /// </summary>
    public class NearbyInteraction : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("camera", "NearbyInteraction", typeof(NearbyInteraction));

        internal const float DoorRange = 5f;               // metres
        internal const float VehicleRange = 4.5f;          // metres
        private const float BuildingSearchRadius = 14f;   // metres

        private static readonly Collider[] Nearby = new Collider[48];
        private static int _buildingMask;

        public static IModLogger Logger;

        private float _nextHint;   // when the "not through a door while on a job" hint may be shown again

        private static readonly int HotUpdate = HotSpots.Slot("World: NearbyInteraction.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;   // switched off after its faults
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (System.Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            if (!Settings.EnterWithKey)
            {
                return;
            }

            // The second key (E) is one the game uses too: left alone while the game shows an interaction prompt.
            bool pressed = Keys.Down(KeyAction.Interact)
                           || (Keys.Down(KeyAction.InteractAlt) && !OverlayUI.IsVisible);
            if (!pressed)
            {
                return;
            }

            // A job's key prompt is up, or a feature has the key for a while: the key is its. Asked only on a press.
            if (JobDirector.TakesInteractKey || TransitDirector.TakesInteractKey || CarOwnership.TakesInteractKey || HomeDirector.TakesInteractKey
                || GarageDirector.TakesInteractKey || Leisure.LeisureDirector.TakesInteractKey || SocialDirector.TakesInteractKey || TravelDirector.TakesInteractKey
                || Justice.TakesInteractKey || LicenceDirector.TakesInteractKey || CivicDirector.TakesInteractKey || Family.FamilyDirector.TakesInteractKey
                || Economy.LogisticsDirector.TakesInteractKey
                || Law.LawDirector.TakesInteractKey || Roommates.RoommateDirector.TakesInteractKey || Ledger.LedgerDirector.TakesInteractKey
                || Careers.CareersDirector.TakesInteractKey || Tech.TechSites.TakesInteractKey || Street.StreetDirector.TakesInteractKey
                || Construction.ConstructionDirector.TakesInteractKey || Hustles.HustleDirector.TakesInteractKey || Economy.EstateDirector.TakesInteractKey
                || SideJobs.SideJobDirector.TakesInteractKey || Exchange.ExchangeDirector.TakesInteractKey
                || Schools.SchoolsDirector.TakesInteractKey || Pets.PetDirector.TakesInteractKey)
            {
                return;
            }

            // The game sends its interact key to what its panel box shows: a button there on that key runs, and nothing else does.
            if (!GameUi.WorldPanel.InteractFree())
            {
                return;
            }

            var gm = InstanceBehavior<GameManager>.Instance;
            if (gm == null || gm.playerController == null || gm.selectedVehicle != null || PlayerHelper.IsUsingVehicle
                || gm.playerController.NavigationDisabled || GameManager.IsAnyMiniGameActive() || ThirdPersonCamera.IsUiOpen())
            {
                return;
            }

            Vector3 playerPos = gm.playerController.transform.position;
            VehicleController vehicle = FindNearestVehicle(playerPos, out float vehicleSqr);
            // a door is held to the vehicle's distance only when one was found: with none, vehicleSqr is the vehicle's range
            float closerThanSqr = vehicle != null ? vehicleSqr : float.MaxValue;
            CityBuildingController building = BuildingManager.IsInsideBuilding
                ? null
                : FindNearestBuilding(playerPos, out float buildingSqr, closerThanSqr);

            // On a job the key opens no door (going in ends the shift); the car is still got into.
            if (building != null && JobDirector.OnShift)
            {
                if (vehicle != null)
                {
                    StartCoroutine(Guard.Routine(EnterVehicle(vehicle)));
                }
                else if (Time.unscaledTime >= _nextHint)
                {
                    _nextHint = Time.unscaledTime + 4f;
                    UI.Notification.Notifications.Show(UI.Notification.NotificationType.Info, "reallife_job_hint_door", null, 4f);
                }
            }
            else if (building != null)
            {
                Logger?.Info($"Entering nearby building '{building.name}'.");
                building.Interact();
            }
            else if (vehicle != null)
            {
                StartCoroutine(Guard.Routine(EnterVehicle(vehicle)));
            }
        }

        // One frame later, so the same press cannot also reach the game's own vehicle keys.
        private static IEnumerator EnterVehicle(VehicleController vehicle)
        {
            yield return null;
            if (vehicle == null || PlayerHelper.IsUsingVehicle)
            {
                yield break;
            }
            Logger?.Info($"Getting into nearby vehicle '{vehicle.name}'.");
            vehicle.UpdateNavMeshTargets();
            vehicle.DriveVehicle();
        }

        private static VehicleController FindNearestVehicle(Vector3 playerPos, out float bestSqr)
        {
            VehicleController best = null;
            bestSqr = VehicleRange * VehicleRange;
            foreach (VehicleController vehicle in VehicleHelper.AllPlayerVehicles)
            {
                if (vehicle == null || !vehicle.isActiveAndEnabled || !vehicle.visible || !GoingPublic.MineVehicle(vehicle))
                {
                    continue;
                }
                float sqr = (vehicle.transform.position - playerPos).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = vehicle;
                }
            }
            return best;
        }

        // Buildings are found through their colliders, so only the handful around the player are looked at.
        // A door must be nearer than closerThanSqr (the vehicle's, if there is one) and within DoorRange.
        private static CityBuildingController FindNearestBuilding(Vector3 playerPos, out float bestSqr, float closerThanSqr)
        {
            if (_buildingMask == 0)
            {
                _buildingMask = LayerMask.GetMask("Buildings", "BuildingsOutlined");
                if (_buildingMask == 0)
                {
                    _buildingMask = Physics.AllLayers;
                }
            }

            CityBuildingController best = null;
            bestSqr = Mathf.Min(DoorRange * DoorRange, closerThanSqr);
            int count = Physics.OverlapSphereNonAlloc(playerPos, BuildingSearchRadius, Nearby, _buildingMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var cbc = Nearby[i].GetComponentInParent<CityBuildingController>();
                if (cbc == null || cbc.building == null || cbc.entranceDoors == null)
                {
                    continue;
                }
                foreach (var door in cbc.entranceDoors)
                {
                    if (door == null || door.doorTransform == null)
                    {
                        continue;
                    }
                    float sqr = (door.doorTransform.position - playerPos).sqrMagnitude;
                    if (sqr < bestSqr)
                    {
                        bestSqr = sqr;
                        best = cbc;
                    }
                }
            }
            return best;
        }
    }
}