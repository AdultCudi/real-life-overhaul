using System.Collections.Generic;
using BAModAPI;
using Extensions;
using GleyTrafficSystem;
using UI.Notification;
using UnityEngine;
using UnityEngine.Events;
using NwhVehicle = NWH.VehiclePhysics2.VehicleController;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Makes crashing the player's car matter beyond bodywork: liability for hitting another car (settled on the spot if the
    /// player stops, else PolicePursuit's), injuries at speed, and hospital after a severe crash. On a bicycle, the game's scooter
    /// or a motorbike the same, with the lighter machine's lower damages and the rider's lower injury speed (<see cref="TwoWheelerRules"/>),
    /// while "Your crashes on two wheels cost money and can injure you" is on. Cost: a type test and a comparison of the selected
    /// vehicle a frame; the vehicle's own collision events are listened to once, and the rest runs on a collision.
    /// </summary>
    public class CrashConsequences : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("traffic", "CrashConsequences", typeof(CrashConsequences));

        internal const float LiabilityLeast = 150f, LiabilityMost = 3000f;   // damages to another car, at the start's prices
        /// <summary>The most one pursuit's damages can come to, at today's prices: forty of the largest crashes. A bound on the sum the pursuit keeps, never reached in play.</summary>
        internal static int PursuitOwedMost => Prices.At(120000);
        // Impact speeds in m/s along the contact's normal (CarContacts: only the car hitting something, never the road or a kerb).
        internal const float LiabilitySpeed = 7f;    // ~25 km/h
        // (a driver is hurt from TwoWheelerRules.CarInjuryFrom, ~36 km/h, a rider from TwoWheelerRules.RiderInjuryFrom, ~25 km/h)
        private const float SeriousSpeed = 14f;     // ~50 km/h: may put the player in hospital
        private const float HospitalSpeed = 17f;    // ~61 km/h: always does
        private const float Cooldown = 4f;          // seconds before another crash counts

        public static IModLogger Logger;

        /// <summary>The one component in the scene (Core/RealLifeOverhaulMod): the test button's way in.</summary>
        public static CrashConsequences Instance { get; private set; }

        private VehicleController _hookedCar;   // a car, or the game's scooter dressed as a bicycle or a motorbike
        private NwhVehicle _hookedNwh;          // the physics component whose collisions are listened to
        private Wheels _wheels;                 // what the hooked vehicle is: None for a car
        private Rigidbody _hookedBody;
        private float _lastCrashTime = -100f;
        private float _hookedAt = -100f;        // when the vehicle was taken: a bike's first seconds are the bike settling (TwoWheelerRules.MountGrace)

        private void Awake()
        {
            Instance = this;
        }

        private static readonly int HotUpdate = HotSpots.Slot("Traffic: CrashConsequences.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;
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
            VehicleController selected = gm != null ? gm.selectedVehicle : null;
            VehicleController car = selected is CarController ? selected : Settings.TwoWheelerCrashes && selected is ScooterController ? selected : null;
            if (car == _hookedCar)
            {
                return;
            }
            Unhook();
            if (car != null)
            {
                Hook(car);
            }
        }

        // Once per vehicle, when the player takes it. A car's physics component is a field of the game's class; the scooter's is private, so it is read from the vehicle itself.
        private void Hook(VehicleController car)
        {
            NwhVehicle physics = car is CarController drive ? drive.vehicleController : car.GetComponent<NwhVehicle>();
            _hookedAt = car is CarController ? -100f : Time.unscaledTime;   // only a bike has a grace: a car's contacts are heard at once
            _hookedCar = car;   // taken even with nothing to listen to, so the next frame does not look again: the vehicle's crashes are simply not counted
            _wheels = CityWatch.WheelsOf(car);
            if (physics == null)
            {
                Logger?.Warn("Crash: the vehicle being driven has no physics component to listen to; its crashes are not counted.");
                return;
            }
            _onCollision = _onCollision ?? Guard.Listener<Collision>(OnCollision);   // (made once, through the guard: a fault never reaches the vehicle's own listeners)
            physics.onCollision.AddListener(_onCollision);
            _hookedNwh = physics;
            _hookedBody = car.GetComponent<Rigidbody>();
        }

        private void OnDestroy()
        {
            Unhook();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Unhook()
        {
            if (_hookedNwh != null)
            {
                _hookedNwh.onCollision.RemoveListener(_onCollision);
            }
            _hookedNwh = null;
            _hookedCar = null;
            _hookedBody = null;
            _wheels = Wheels.None;
        }

        private UnityAction<Collision> _onCollision;

        /// <summary>What the player rode in the last crash that came to this class: None for a car. A rider has no policy, so such a crash never goes on a car's record or its insurer.</summary>
        internal static Wheels LastCrash = Wheels.None;

        private void OnCollision(Collision collision)
        {
            if (!Settings.CrashConsequences || !ModState.Loaded || LifeEvents.Instance == null
                || Time.unscaledTime - _lastCrashTime < Cooldown || _hookedCar == null)
            {
                return;
            }

            if (TwoWheelerRules.Settling(Time.unscaledTime - _hookedAt))
            {
                return;   // a bike jolted on its stand, pushed out of a rack or settling under the rider is not a crash (a rider starts from rest: 7 m/s takes longer)
            }
            CarContact contact = CarContacts.Judge(collision, _hookedCar.transform);
            if (!contact.Counts(LiabilitySpeed))
            {
                return;
            }
            // Running into a person (or a body in the road) is PedestrianIncidents' business, and does not hurt the driver.
            if (collision.collider != null && collision.collider.GetComponentInParent<ThirdPersonCharacter>() != null)
            {
                return;
            }
            _lastCrashTime = Time.unscaledTime;
            _wheels = CityWatch.WheelsOf(_hookedCar);   // asked again here: the Garage may not have known the bike when the player got on

            VehicleComponent struck = collision.collider != null ? collision.collider.GetComponentInParent<VehicleComponent>() : null;
            Apply(contact.Impact, struck, struck != null, CarContacts.Describe(collision, contact));   // (what was hit, so a report says which solid it was)
        }

        // The damages for hitting another car at this speed, at today's prices: a lighter machine pays less (TwoWheelerRules.LiabilityRate).
        private int Damages(float speed)
        {
            return WholeMoney.Round(VehicleCostRules.Liability(speed, TwoWheelerRules.LiabilityRate(_wheels), LiabilityLeast, LiabilityMost, Prices.Level) / 10f) * 10;
        }

        /// <summary>
        /// What a crash at <paramref name="speed"/> m/s comes to for the player in the hooked vehicle: the report, the damages to a traffic car it
        /// hit (settled at once, or after the stop window), the injury and the hospital. A real hit comes through <see cref="OnCollision"/>; the
        /// test button plays the same code.
        /// </summary>
        private void Apply(float speed, VehicleComponent struck, bool hitTraffic, string hit)
        {
            // The reckless car (Traffic/Reckless): a collision with it is its driver's fault, and the player owes nothing for it.
            bool theirFault = hitTraffic && RecklessDrivers.AtFault(struck);
            LastCrash = _wheels;
            News.Report(NewsKind.PlayerCrash, Helpers.PlayerHelper.GetPosition());
            string fault = theirFault ? ", with the reckless car: not the player's fault, no liability" : string.Empty;
            Logger?.Info(System.FormattableString.Invariant($"Crash: impact {speed:F1} m/s, hitTraffic={hitTraffic}{fault}; hit {hit}"));

            if (theirFault)
            {
                RecklessDrivers.Instance.HitPlayer(struck, speed);   // the scene starts round it, and says whose fault it was
            }
            else if (hitTraffic)
            {
                // At today's prices; a speed that is no number is the least. A lighter machine pays less (TwoWheelerRules.LiabilityRate).
                int liability = Damages(speed);

                // With police on, the player first gets the chance to stop: the bill comes then, or the police do.
                PolicePursuit pursuit = PolicePursuit.Instance;
                bool deferred = pursuit != null && _hookedBody != null
                                && pursuit.ReportCollision(_hookedBody, liability, _hookedBody.position);
                if (!deferred)
                {
                    ChargeLiability(liability, "reallife_crash_liability");
                }
            }

            // Between the serious and hospital speeds it comes down to luck, weighted by how hard the hit was.
            bool hospital = speed >= HospitalSpeed
                            || (speed >= SeriousSpeed && Random.value < Mathf.InverseLerp(SeriousSpeed, HospitalSpeed, speed) * 0.7f + 0.15f);
            // With Permadeath on, a very fast impact is a near miss the first time and may end the life after (Permadeath/PermadeathRules).
            Permadeath.Verdict fate = Permadeath.Mortality.Judge(Permadeath.DeathCause.Crash, speed);
            if (fate == Permadeath.Verdict.Death && Permadeath.Mortality.Die(Permadeath.DeathCause.Crash))
            {
                return;
            }
            if (hospital)
            {
                LifeEvents.Instance.Injure(48, 25f, "reallife_crash_severe");
                LifeEvents.Instance.SendToHospital();
                if (fate == Permadeath.Verdict.NearMiss)
                {
                    Permadeath.Mortality.NearMiss(Permadeath.DeathCause.Crash);
                }
            }
            else if (speed >= TwoWheelerRules.InjuryFrom(_wheels))
            {
                LifeEvents.Instance.Injure(24, 12f, "reallife_crash_injured");
            }
        }

        /// <summary>
        /// Test button: a crash at 45 km/h into a traffic car, on the two-wheeler the player rides, played through the same code as a real hit (the
        /// damages and the window to stop, the hurt). Says why not when no two-wheeler is ridden or the option is off.
        /// </summary>
        public void TestCrash()
        {
            try
            {
                TestRefusal why = TestRefusals.Street();
                if (why == TestRefusal.None)
                {
                    why = !Settings.CrashConsequences || !Settings.TwoWheelerCrashes ? TestRefusal.FeatureOff : TestRefusal.None;
                }
                if (why != TestRefusal.None)
                {
                    TestRefusals.Tell(Logger, "Two-wheeler crash", why);
                    return;
                }
                _wheels = _hookedCar != null ? CityWatch.WheelsOf(_hookedCar) : Wheels.None;
                if (_hookedCar == null || _hookedNwh == null || _wheels == Wheels.None || !Helpers.PlayerHelper.IsUsingVehicle || LifeEvents.Instance == null)
                {
                    TestRefusals.TellKey(Logger, "Two-wheeler crash", "reallife_test_refused_not_riding");
                    return;
                }
                _lastCrashTime = Time.unscaledTime;
                const float speed = 12.5f;   // m/s: 45 km/h
                int bill = Damages(speed);
                float hurtFrom = TwoWheelerRules.InjuryFrom(_wheels);
                Apply(speed, null, true, "the test button");
                string verdict = bill <= 0 ? "no damages were worked out" : speed < hurtFrom ? "the rider is not hurt at this speed" : "PASS";
                string made = System.FormattableString.Invariant(
                    $"Crash check (two-wheeler): a {_wheels} at {speed * 3.6f:F0} km/h, rate {TwoWheelerRules.LiabilityRate(_wheels):F1}, damages {bill}, ");
                Logger?.Info(made + System.FormattableString.Invariant($"hurt from {hurtFrom * 3.6f:F0} km/h: {verdict}"));
            }
            catch (System.Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>
        /// What the driven car's policy pays of the damages to another car (Insurance, wired in Wiring/InsuranceLinks), asked before they are taken.
        /// The player stopped at the scene: damages the police collect after a chase are never an insurer's. Null: nothing.
        /// </summary>
        public static System.Func<int, int> Cover;

        /// <summary>Added to a message's key when a policy paid part of the damages: the message then says what it paid.</summary>
        public const string CoveredSuffix = "_covered";

        /// <summary>
        /// Takes the damages for hitting another car and tells the player, using the given message. Where the car's policy pays a part, the damages
        /// are taken less it and the message says so.
        /// </summary>
        public static void ChargeLiability(int liability, string notificationKey)
        {
            if (liability <= 0)
            {
                return;
            }
            int paid = Covered(liability);
            if (liability - paid > 0)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(-(liability - paid), new TransactionInfo("reallife_transaction_accident_liability"), null, null, force: true);
            }
            Justice.CrashVictim(liability, 0, 0);   // now and then the other driver sues (Scripts/Justice)
            var data = new Dictionary<string, string> { { "amount", ((float)(liability - paid)).ToCurrencyFormat() } };
            if (paid > 0)
            {
                data["bill"] = ((float)liability).ToCurrencyFormat();
                data["payout"] = ((float)paid).ToCurrencyFormat();
            }
            Notifications.Show(NotificationType.Error, paid > 0 ? notificationKey + CoveredSuffix : notificationKey, data, 8f);
        }

        // The policy's part of the damages: never under nothing, never over them, and nothing where no policy answers or it faults.
        private static int Covered(int liability)
        {
            System.Func<int, int> cover = Cover;
            if (cover == null || LastCrash != Wheels.None)
            {
                return 0;
            }
            try
            {
                return Mathf.Clamp(cover(liability), 0, liability);
            }
            catch (System.Exception e)
            {
                Logger?.Error(e);
                return 0;
            }
        }
    }
}
