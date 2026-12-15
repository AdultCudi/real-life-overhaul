namespace RealLifeOverhaul
{
    /// <summary>
    /// How the player's district scales crime: patrols after a Flare report make street crime rarer and offences likelier
    /// seen; a dark street lamp makes street crime likelier. Set by Wiring; nothing per frame.
    /// </summary>
    public static class CityWatch
    {
        public const float PatrolCrime = 0.6f;   // times the street crime while the police patrol
        public const float PatrolSeen = 1.3f;    // times the chance an offence is seen while they do

        public const float DutyCrime = 3f;       // times the street crime while the player is on a police shift: the dispatcher sends them where it is

        /// <summary>True while the player is on a police shift in uniform (Wiring/PoliceLinks); null for no.</summary>
        public static System.Func<bool> OnDuty;

        /// <summary>True while an officer on a shift has a call under way: the dispatcher sent them to an incident and they have not yet answered it (Wiring/PoliceLinks); null for no.</summary>
        public static System.Func<bool> OnCall;

        /// <summary>Which two-wheeler a vehicle is: 0 the game's own scooter as it is, 1 a bicycle, 2 a motorbike (Wiring/PoliceLinks, from the Garage); null for 0.</summary>
        public static System.Func<VehicleController, int> TwoWheelerOf;

        /// <summary>A motorbike's top speed in km/h, 0 for anything else (Wiring/PoliceLinks, from the Garage); null for 0.</summary>
        public static System.Func<VehicleController, float> TwoWheelerTopKmh;

        private static bool _patrol;
        private static float _dark = 1f;

        /// <summary>
        /// What a vehicle is on the road: None for a car or anything else, otherwise the game's scooter, a bicycle or a motorbike (the Garage answers which). Asked
        /// once a vehicle, when the player gets on, and once per patrol car sent: never per frame.
        /// </summary>
        internal static Wheels WheelsOf(VehicleController vehicle)
        {
            if (!(vehicle is ScooterController))
            {
                return Wheels.None;
            }
            try
            {
                return TwoWheelerRules.Of(true, TwoWheelerOf != null ? TwoWheelerOf(vehicle) : 0);
            }
            catch (System.Exception)
            {
                return Wheels.Scooter;   // the Garage did not answer: a plain scooter, the lightest reading
            }
        }

        /// <summary>A motorbike's top speed in km/h as the Garage knows it; 0 when it does not, or for anything else.</summary>
        internal static float TopKmhOf(VehicleController vehicle)
        {
            try
            {
                float top = TwoWheelerTopKmh != null ? TwoWheelerTopKmh(vehicle) : 0f;
                return top > 0f && !float.IsNaN(top) && !float.IsInfinity(top) ? top : 0f;
            }
            catch (System.Exception)
            {
                return 0f;
            }
        }

        /// <summary>True while the player is on a police shift. Asked every twenty seconds by the crime roll and at a traffic stop: one delegate call.</summary>
        public static bool OnShift
        {
            get
            {
                try
                {
                    return OnDuty != null && OnDuty();
                }
                catch (System.Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>True while the player is on a police shift with a call under way. Asked at an offence at the wheel, a few times a second at most: one delegate call.</summary>
        public static bool OnCallNow
        {
            get
            {
                try
                {
                    return OnCall != null && OnCall();
                }
                catch (System.Exception)
                {
                    return false;
                }
            }
        }

        /// <summary>What street crime is scaled by for the player's shift: <see cref="DutyCrime"/> on a police shift, else 1.</summary>
        public static float DispatchScale => OnShift ? DutyCrime : 1f;

        /// <summary>What street crime is scaled by here and now: 1 without patrols or a dark street.</summary>
        public static float CrimeScale { get; private set; } = 1f;

        /// <summary>What the chance of an offence being seen is scaled by here and now: 1 without patrols.</summary>
        public static float SeenScale { get; private set; } = 1f;

        /// <summary>The district the player stands in against the city's crime, from its residents (the living population: income, unemployment, the young); set by Wiring, null for none.</summary>
        public static System.Func<float> Residents;

        /// <summary>What street crime is scaled by for the residents where the player stands: 1 with none. Asked at each look for a scene, a few times a minute.</summary>
        public static float ResidentsScale
        {
            get
            {
                try
                {
                    float scale = Residents != null ? Residents() : 1f;
                    return scale > 0f && !float.IsNaN(scale) && !float.IsInfinity(scale) ? scale : 1f;
                }
                catch (System.Exception)
                {
                    return 1f;   // the street's own crime stands
                }
            }
        }

        /// <summary>Whether the police patrol the district the player stands in, as of this hour.</summary>
        public static void Set(bool patrol)
        {
            _patrol = patrol;
            CrimeScale = (patrol ? PatrolCrime : 1f) * _dark;
            SeenScale = patrol ? PatrolSeen : 1f;
        }

        /// <summary>Street crime where the player stands scaled by a dark street (1 for none).</summary>
        public static void Dark(float scale)
        {
            _dark = scale > 0f ? scale : 1f;
            CrimeScale = (_patrol ? PatrolCrime : 1f) * _dark;
        }
    }
}
