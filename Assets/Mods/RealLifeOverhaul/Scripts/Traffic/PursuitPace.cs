using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// How fast a patrol car after the player's car may go: a little under that car's own top speed (Driving/CarTuning), 130 to
    /// 200 km/h, or 83 km/h after a car without the mod's performance; after a motorbike the same share of its own top speed, after a
    /// bicycle or the game's scooter the stock pace (<see cref="TwoWheelerRules.PaceMetres"/>); and how long it keeps at it. For both
    /// pursuits. Asked once for each patrol car sent: one component read, never per frame.
    /// </summary>
    internal static class PursuitPace
    {
        public const float Stock = TwoWheelerRules.Stock;   // m/s, about 83 km/h: after a car with the game's own performance
        public const float Share = TwoWheelerRules.PaceShare;   // of the top speed of the car it is after
        public const float LeastKmh = TwoWheelerRules.PaceLeastKmh;   // km/h
        public const float MostKmh = TwoWheelerRules.PaceMostKmh;   // km/h

        public const float StartGrace = 15f;       // seconds a fast patrol car has to get up to speed before it can be called left behind
        public const float BackupAfter = 45f;      // seconds of pursuit before a second patrol car joins, if one can be had
        public const float CloseEnough = 90f;      // metres: a patrol car this close, with the car in sight, does not give up when the time is up
        public const float Extension = 15f;        // ...but carries on this many seconds at a time

        // A rider's pace: the motorbike's own, else the stock one (a car with no tuning of its own gets that too).
        private static float Rider(Rigidbody quarry)
        {
            // With both rider options off the game is as it was: the stock pace after anything that has no tuning of its own.
            ScooterController scooter = quarry != null && TwoWheelerRules.Rides(Settings.TwoWheelerOffences, Settings.TwoWheelerCrashes) ? quarry.GetComponent<ScooterController>() : null;
            if (scooter == null)
            {
                return Stock;
            }
            return TwoWheelerRules.PaceMetres(CityWatch.WheelsOf(scooter), CityWatch.TopKmhOf(scooter));
        }

        /// <summary>The top speed, in m/s, for a patrol car that is after this car.</summary>
        public static float For(Rigidbody quarry)
        {
            CarTuning tuning = CarTuning.Instance;
            var tuned = tuning != null ? tuning.Tuned : null;
            if (quarry == null || tuned == null || tuned.gameObject != quarry.gameObject || tuning.TargetTopKmh <= 0f)
            {
                return Rider(quarry);
            }
            return Mathf.Clamp(tuning.TargetTopKmh * Share, LeastKmh, MostKmh) / 3.6f;
        }
    }
}
