using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Shows the speed of the vehicle being driven, in the game's units, as a reading of the game's vehicle panel
    /// (<see cref="SpeedReading"/>). One velocity read a frame; the text is rebuilt only when the whole number changes.
    /// </summary>
    public class Speedometer : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("driving", "Speedometer", typeof(Speedometer));

        private const float MetresPerSecondToKmh = 3.6f;
        private const float MetresPerSecondToMph = 2.23694f;

        private VehicleController _vehicle;
        private Rigidbody _body;
        private bool _shown;

        private static readonly int HotUpdate = HotSpots.Slot("Driving: Speedometer.Update");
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
            var gm = InstanceBehavior<GameManager>.Instance;
            VehicleController vehicle = gm != null ? gm.selectedVehicle : null;
            if (vehicle != _vehicle)
            {
                // Looked up once per vehicle, not per frame.
                _vehicle = vehicle;
                _body = vehicle != null && vehicle.vehicleType != null && vehicle.vehicleType.IsMotorVehicle
                    ? vehicle.GetComponent<Rigidbody>()
                    : null;
            }

            bool show = Settings.Speedometer && _body != null && !ThirdPersonCamera.IsUiOpen();
            if (!show)
            {
                if (_shown)
                {
                    _shown = false;
                    SpeedReading.Hide();
                }
                return;
            }

            _shown = true;
            bool imperial = UnitHelper.useImperial;   // the player's units option can change while seated (a static bool, the game sets it from the options)
            float speed = _body.velocity.magnitude * (imperial ? MetresPerSecondToMph : MetresPerSecondToKmh);
            SpeedReading.Show(Mathf.RoundToInt(speed), imperial ? "mph" : "km/h");
        }

        private void OnDestroy()
        {
            if (_shown)
            {
                SpeedReading.Hide();
            }
        }
    }
}
