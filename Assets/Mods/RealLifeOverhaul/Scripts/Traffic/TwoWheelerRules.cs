using System;

namespace RealLifeOverhaul
{
    /// <summary>What the player rides, as the road's rules see it: nothing with two wheels, the game's own scooter, a bicycle or a motorbike.</summary>
    internal enum Wheels { None, Scooter, Bicycle, Motorbike }

    /// <summary>
    /// How the road's rules treat a rider, with no Unity or game types, checked offline (EconomyCheck, TwoWheelerRuleChecks). A bicycle, the
    /// game's scooter and a motorbike are one vehicle of the game dressed three ways (Garage/TwoWheelers), and a car is none of them: every
    /// number here answers the car's own value for <see cref="Wheels.None"/>, so a car never passes through a rider's rule with another one.
    /// A bicycle and the game's scooter cannot reach the speeds or stand where the pavement offences look, so they are looked at for the red
    /// light and for riding against the traffic, and fined by a share of a car's fine; a motorbike is looked at for all four and fined in full.
    /// </summary>
    internal static class TwoWheelerRules
    {
        public const float CycleShare = 0.4f;          // of a car's fine for a bicycle or the game's scooter: a 350 bicycle draws no 250 ticket
        public const float CarLiabilityRate = 2.5f;    // damages a car pays: its speed squared times this (VehicleCostRules.Liability)
        public const float RiderLiabilityRate = 0.6f;  // the same for a rider: 330 kg (scooter and rider) against 1400 kg, 2.5 times 330 over 1400
        public const float CarInjuryFrom = 10f;        // m/s: about 36 km/h, from which a car's crash hurts its driver
        public const float RiderInjuryFrom = 7f;       // m/s: about 25 km/h, no cage round a rider
        public const float MountGrace = 1.5f;          // seconds after a rider takes a bike in which its contacts are the bike settling, never a crash
        public const float CarWrongReach = 1.8f;       // metres from a lane's line within which a car is "in" that lane
        public const float RiderWrongReach = 2.4f;    // metres: a rider keeps to a lane's edge (the same side window as a stop line, RoadMap.LineAt)
        public const float Stock = 23f;                // m/s, about 83 km/h: a patrol car's pace after what has no top speed of its own (PursuitPace.Stock)
        public const float PaceShare = 0.95f;          // of a motorbike's top speed (PursuitPace.Share)
        public const float PaceLeastKmh = 130f;        // km/h (PursuitPace.LeastKmh)
        public const float PaceMostKmh = 200f;         // km/h (PursuitPace.MostKmh)

        /// <summary>
        /// What a vehicle is. <paramref name="scooterController"/> says it is the game's scooter class (every two-wheeler is); <paramref name="garageKind"/> is
        /// the Garage's own answer: 0 the game's scooter as it is, 1 a bicycle, 2 a motorbike, anything else read as the game's own.
        /// </summary>
        public static Wheels Of(bool scooterController, int garageKind)
        {
            if (!scooterController)
            {
                return Wheels.None;
            }
            return garageKind == 2 ? Wheels.Motorbike : garageKind == 1 ? Wheels.Bicycle : Wheels.Scooter;
        }

        /// <summary>True for a bicycle or the game's scooter: the two that reach neither the speeding margin nor stand away from the pavement.</summary>
        public static bool Light(Wheels wheels) => wheels == Wheels.Scooter || wheels == Wheels.Bicycle;

        /// <summary>
        /// Whether the police look for this kind of offence on this vehicle. A car (None) is looked at for everything, as ever. A bicycle and the game's
        /// scooter are not looked at for speeding (their limiter is 45 km/h against a margin of 45 over the limit) or the pavement (their docks, racks
        /// and stands are there); drink and the rest of the traffic offences count for every rider.
        /// </summary>
        public static bool Looks(Wheels wheels, Offence offence)
        {
            if (Light(wheels))
            {
                return offence != Offence.Speeding && offence != Offence.Reckless;
            }
            return true;
        }

        /// <summary>
        /// The fine a rider is given for a car's <paramref name="fine"/>: the whole of it for a car and a motorbike, <see cref="CycleShare"/> of it,
        /// to the nearest ten and never under ten, for the others.
        /// </summary>
        public static int Fine(Wheels wheels, int fine)
        {
            if (!Light(wheels) || fine <= 0)
            {
                return fine;
            }
            int tens = (int)Math.Round(fine * (double)CycleShare / 10.0, MidpointRounding.AwayFromZero);
            return Math.Max(10, tens * 10);
        }

        /// <summary>
        /// A patrol car's top speed in km/h after this vehicle: a motorbike's own top speed less a twentieth, 130 to 200, as after a tuned car; the stock
        /// pace for the rest, and for a motorbike whose top speed is not known.
        /// </summary>
        public static float PaceKmh(Wheels wheels, float topKmh)
        {
            if (wheels != Wheels.Motorbike || !(topKmh > 0f) || float.IsInfinity(topKmh))
            {
                return (float)Math.Round(Stock * 3.6f);
            }
            return Math.Max(PaceLeastKmh, Math.Min(PaceMostKmh, topKmh * PaceShare));
        }

        /// <summary>The same in m/s, as the patrol car's driver takes it: exactly the stock pace after anything but a motorbike with a known top speed.</summary>
        public static float PaceMetres(Wheels wheels, float topKmh)
        {
            return wheels == Wheels.Motorbike && topKmh > 0f && !float.IsInfinity(topKmh) ? PaceKmh(wheels, topKmh) / 3.6f : Stock;
        }

        /// <summary>The rate of the damages for hitting another car: the car's own for a car, the lighter for any rider.</summary>
        public static float LiabilityRate(Wheels wheels) => wheels == Wheels.None ? CarLiabilityRate : RiderLiabilityRate;

        /// <summary>The impact speed in m/s from which a crash hurts the player: the car's own for a car, the lower for any rider.</summary>
        public static float InjuryFrom(Wheels wheels) => wheels == Wheels.None ? CarInjuryFrom : RiderInjuryFrom;

        /// <summary>True while a rider's contacts are still the bike settling under them: the first <see cref="MountGrace"/> seconds after it was taken.</summary>
        public static bool Settling(float secondsSinceTaken) => secondsSinceTaken < MountGrace;

        /// <summary>True while either rider option is on: the places that bring a rider into the game's rules (the tow, the patrol car's pace) are as they were with both off.</summary>
        public static bool Rides(bool offences, bool crashes) => offences || crashes;

        /// <summary>True when a stop that began on <paramref name="stopWheels"/> must end: it was for a rider and the option for riders has been switched off since.</summary>
        public static bool StopEnds(Wheels stopWheels, bool offencesOn) => stopWheels != Wheels.None && !offencesOn;

        /// <summary>How near a lane's line a vehicle counts as in that lane, for riding against the traffic.</summary>
        public static float WrongReach(Wheels wheels) => wheels == Wheels.None ? CarWrongReach : RiderWrongReach;
    }
}
