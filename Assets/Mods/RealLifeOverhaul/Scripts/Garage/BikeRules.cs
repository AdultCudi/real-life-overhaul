using System;

namespace RealLifeOverhaul
{
    /// <summary>
    /// How a two-wheeler rides, in plain numbers so that NavCheck checks what <see cref="BikeMount"/> rides by. A
    /// bicycle's push is the rider's, with the scooter's drivetrain let go (through its gearbox the engine weighed on
    /// the wheel like another 275 to 600 kg). A few multiplications a physics step or a frame while ridden.
    /// </summary>
    public static class BikeRules
    {
        /// <summary>One bicycle's push: what its rider can give, on the game's 250 kg scooter body.</summary>
        public struct Ride
        {
            public float CruiseKmh;     // km/h: what steady pedalling holds on the flat
            public float PowerPerKg;    // W per kg of the body: the rider's power
            public float StartPush;     // m/s2: the hardest push, from a standstill

            public Ride(float cruiseKmh, float powerPerKg, float startPush)
            {
                CruiseKmh = cruiseKmh;
                PowerPerKg = powerPerKg;
                StartPush = startPush;
            }
        }

        public static readonly Ride City = new Ride(38f, 20f, 3.0f);   // to walking pace in half a second, 25 km/h in under 3, 34 in about 5
        public static readonly Ride Road = new Ride(50f, 28f, 3.2f);   // a lighter push on a lighter bike: 25 km/h in under 2.5, 45 in about 6

        public const float ScooterMass = 250f;          // kg: the game's scooter, every two-wheeler's body
        public const float FreeWheelRatio = 0.01f;      // the bicycle's final drive: the engine and gearbox's weight on the wheel, times its square, is gone
        public const float LeastSpeed = 0.1f;           // m/s: the power's push is reckoned from here up (no infinite push at a standstill)
        public const float BackPush = 1.2f;             // m/s2: walking it back
        public const float BackMost = 1.0f;             // m/s backwards, a slow walk
        public const float WalkingPace = 1.4f;          // m/s, 5 km/h

        /// <summary>The air's hold (N per (m/s) squared) that settles steady pedalling at the cruising speed, rolling (N) paid.</summary>
        public static float Drag(Ride ride, float mass, float rolling)
        {
            float cruise = ride.CruiseKmh / 3.6f;
            float push = ride.PowerPerKg * mass / cruise - rolling;
            return push > 0f ? push / (cruise * cruise) : 0f;
        }

        /// <summary>The rider's push (N) at this speed (m/s); with the brake held (the gearbox's reverse), a walk back.</summary>
        public static float Pedal(Ride ride, float mass, float along, float throttle, float effort, float back)
        {
            if (throttle > 0.1f)
            {
                float push = ride.StartPush * mass;
                float power = ride.PowerPerKg * mass / (along > LeastSpeed ? along : LeastSpeed);
                return Clamp01(throttle) * Clamp01(effort) * (power < push ? power : push);
            }
            if (back > 0.1f && along > -BackMost)
            {
                return -Clamp01(back) * BackPush * mass * (1f - Clamp01(-along / BackMost));
            }
            return 0f;
        }

        /// <summary>The air on the bike at this speed (N, against the motion).</summary>
        public static float Air(float drag, float speed)
        {
            return drag * speed * speed;
        }

        public enum Pose { Ride, Coast, Stand }

        public const float StopBelow = 0.35f;           // m/s: slower than this with nothing held is standing still (a foot goes down)
        public const float MoveAbove = 0.8f;            // m/s: and faster than this is riding again
        public const float BackingBelow = -0.2f;        // m/s: walking it back keeps both feet down
        public const float PushOffHold = 0.05f;         // s a push off has to last: at once
        public const float StopHold = 0.15f;            // s a stop has to last before the foot goes down
        public const float ChangeHold = 0.3f;           // s pedalling and freewheeling have to last before the pose follows
        public const float PoseFade = 0.35f;            // s one riding clip takes to cross into the next; no other change is made meanwhile

        /// <summary>The pose the rider should be in at this signed speed (m/s); never one there is no clip for.</summary>
        public static Pose Want(Pose now, float speed, bool pushing, bool canStand, bool canCoast, bool bicycle)
        {
            float fast = speed < 0f ? -speed : speed;
            if (canStand && speed < BackingBelow && !pushing)
            {
                return Pose.Stand;
            }
            if (now == Pose.Stand && canStand)
            {
                return pushing || fast > MoveAbove ? Moving(pushing, canCoast, bicycle) : Pose.Stand;
            }
            if (canStand && fast < StopBelow && !pushing)
            {
                return Pose.Stand;
            }
            return Moving(pushing, canCoast, bicycle);
        }

        private static Pose Moving(bool pushing, bool canCoast, bool bicycle)
        {
            return bicycle && !pushing && canCoast ? Pose.Coast : Pose.Ride;
        }

        /// <summary>How long (s) a wanted change from <paramref name="now"/> to <paramref name="want"/> must last before it is made.</summary>
        public static float HoldFor(Pose now, Pose want)
        {
            return now == Pose.Stand ? PushOffHold : want == Pose.Stand ? StopHold : ChangeHold;
        }

        /// <summary>Smoothstep: a weight that leaves 0 and reaches 1 with no jolt at either end.</summary>
        public static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>A shown value eased towards its target over about this many seconds, the same at any frame rate.</summary>
        public static float Ease(float shown, float target, float dt, float seconds)
        {
            if (seconds <= 0f || dt <= 0f)
            {
                return seconds <= 0f ? target : shown;
            }
            return shown + (target - shown) * (1f - (float)Math.Exp(-dt / seconds));
        }

        public const float LeanMostDeg = 33f;           // the game's scooter's full lean
        public const float FullLeanAt = 10f;            // m/s (36 km/h) from which it may lean fully
        public const float LeanRateSlow = 90f;          // degrees a second at a standstill (the game's scooter: 220)
        public const float LeanRateFast = 180f;         // ...from FullLeanAt up

        /// <summary>The furthest the bike may lean at this speed (m/s), degrees.</summary>
        public static float LeanMost(float speed)
        {
            float fast = speed < 0f ? -speed : speed;
            return fast >= FullLeanAt ? LeanMostDeg : LeanMostDeg * fast / FullLeanAt;
        }

        /// <summary>How fast (degrees a second) the lean may change at this speed (m/s).</summary>
        public static float LeanRate(float speed)
        {
            float fast = speed < 0f ? -speed : speed;
            return LeanRateSlow + (LeanRateFast - LeanRateSlow) * Clamp01(fast / FullLeanAt);
        }

        /// <summary>A box in the bike's own space (metres; origin on the road, +Z forwards, +Y up): its middle and its size.</summary>
        public struct Box
        {
            public float X, Y, Z;               // the middle
            public float Width, Height, Length;

            public float Bottom => Y - Height * 0.5f;
            public float Top => Y + Height * 0.5f;
            public float Front => Z + Length * 0.5f;
            public float Back => Z - Length * 0.5f;
            public float HalfWidth => Width * 0.5f;
        }

        public const float FrameHalfBicycle = 0.16f;    // m: a bicycle's frame and the rider's legs, as the scooter's own box
        public const float FrameHalfMotorbike = 0.24f;  // m: a motorbike's engine and tank
        public const float KerbClearance = 0.20f;       // m: the frame box's bottom at least this far off the road (a kerb is 0.15)
        public const float LeanClearance = 0.05f;       // m: ...and its lowest corner this far off it at full lean and more
        public const float LeanMargin = 5f;             // degrees past the full lean the clearance must hold for
        public const float WheelTyre = 0.02f;           // m past the wheel's round, the tyre's bulge
        public const float GripReach = 0.06f;           // m past a grip's middle, the hand on it
        public const float BarsBelow = 0.35f;           // m under the grips: the rider's knees
        public const float BarsAbove = 0.08f;           // m over them: the hands
        public const float BarsBehindSeat = 0.10f;      // m behind the saddle's front the bars box starts (the rider's thighs)
        public const float BarsAhead = 0.08f;           // m ahead of the grips

        /// <summary>The frame box: wheel to wheel, from just off the road to the saddle, as narrow as the frame.</summary>
        public static Box Frame(float rearZ, float frontZ, float wheelRadius, float seatHeight, bool motor)
        {
            float half = motor ? FrameHalfMotorbike : FrameHalfBicycle;
            float back = rearZ - wheelRadius - WheelTyre;
            float front = frontZ + wheelRadius + WheelTyre;
            float bottom = Bottom(half);
            float top = Math.Max(seatHeight, 2f * wheelRadius);
            return new Box
            {
                X = 0f, Y = (bottom + top) * 0.5f, Z = (back + front) * 0.5f,
                Width = 2f * half, Height = top - bottom, Length = front - back
            };
        }

        /// <summary>The bars box: as wide as the hands, from the knees up to them, from the saddle's front to past the grips.</summary>
        public static Box Bars(float gripHalf, float gripHeight, float gripZ, float seatZ)
        {
            float half = gripHalf + GripReach;
            float bottom = gripHeight - BarsBelow, top = gripHeight + BarsAbove;
            float back = seatZ - BarsBehindSeat, front = gripZ + BarsAhead;
            if (front < back + 0.2f)
            {
                front = back + 0.2f;   // a grip over the saddle: never a box with no length
            }
            return new Box
            {
                X = 0f, Y = (bottom + top) * 0.5f, Z = (back + front) * 0.5f,
                Width = 2f * half, Height = top - bottom, Length = front - back
            };
        }

        /// <summary>The lowest a box's bottom may be to stay <see cref="LeanClearance"/> off the road at full lean and the margin.</summary>
        public static float Bottom(float halfWidth)
        {
            double lean = (LeanMostDeg + LeanMargin) * Math.PI / 180.0;
            float atLean = (float)((LeanClearance + halfWidth * Math.Sin(lean)) / Math.Cos(lean));
            return Math.Max(KerbClearance, atLean);
        }

        /// <summary>How high off the road the box's lowest corner is with the bike leant this far (degrees) about its wheels' line.</summary>
        public static float LowestAt(Box box, float leanDeg)
        {
            double lean = Math.Abs(leanDeg) * Math.PI / 180.0;
            return (float)(box.Bottom * Math.Cos(lean) - box.HalfWidth * Math.Sin(lean));
        }

        /// <summary>A box's size along the axes of a space turned by m (rows: its axes in the bike's); never negative.</summary>
        public static void SizeAlong(float m00, float m01, float m02, float m10, float m11, float m12, float m20, float m21, float m22,
            float x, float y, float z, out float sx, out float sy, out float sz)
        {
            sx = Math.Abs(m00) * x + Math.Abs(m01) * y + Math.Abs(m02) * z;
            sy = Math.Abs(m10) * x + Math.Abs(m11) * y + Math.Abs(m12) * z;
            sz = Math.Abs(m20) * x + Math.Abs(m21) * y + Math.Abs(m22) * z;
        }

        public const float FastEnough = 7f;             // m/s: a bike slower than this before the step cannot be thrown by a hit
        public const float LostMost = 6f;               // m/s lost along the ground in one physics step: a crash, not braking (the hardest brake loses about 0.2 a step)
        public const float HitWindow = 0.1f;            // s a hit counts for after it lands: five physics steps, the step that shows its loss included
        public const float ToppleSpeed = 4f;            // m/s: a bike on its side faster than this has come off
        public const float ToppleUp = 0.3f;             // the bike's up against the world's up: under this it lies on its side

        /// <summary>The speed lost along the ground (m/s) between two velocities: the vertical part is a bump, not a crash.</summary>
        public static float Lost(float wasX, float wasZ, float nowX, float nowZ)
        {
            float x = wasX - nowX;
            float z = wasZ - nowZ;
            return (float)Math.Sqrt(x * x + z * z);
        }

        /// <summary>
        /// Whether the rider is thrown by a crash: fast before the step, most of it lost along the ground, and a hit just before (what counts as a hit
        /// is <see cref="CarContactRules"/>'s, ground, kerbs and triggers left out).
        /// </summary>
        public static bool Crashed(float was, float lost, float sinceHit)
        {
            return was > FastEnough && lost > LostMost && sinceHit >= 0f && sinceHit <= HitWindow;
        }

        /// <summary>Whether the rider is thrown by the bike lying on its side while still moving.</summary>
        public static bool Toppled(float speed, float upDot)
        {
            return speed > ToppleSpeed && upDot < ToppleUp;
        }

        public const float LaunchRise = 8f;      // m/s gained upwards in one physics step: more than any crash or kerb explains (a launch to be logged)
        public const float RestHeight = 0.05f;   // m: a bike left after a fall lies within this of the ground
        public const float RestTilt = 20f;       // degrees: and is up within this of upright

        public const float DepenetrationMost = 3f;   // m/s: the fastest a bike is pushed out of something it stands in (the engine's own is 10; the rider's ragdoll uses 3 as well)

        /// <summary>
        /// The depenetration speed (m/s) a bike runs at while the mod owns it: the game's own, never above <see cref="DepenetrationMost"/>, and a lower one
        /// is kept as it is. A box that starts a step inside something is pushed out at up to the engine's 10 m/s, which is a launch.
        /// </summary>
        public static float Depenetration(float game)
        {
            return game > DepenetrationMost ? DepenetrationMost : game;
        }

        /// <summary>Whether a step's upward speed gain is beyond what a crash explains.</summary>
        public static bool Launched(float rise)
        {
            return rise > LaunchRise;
        }

        /// <summary>Whether a bike got off stands as it should: on the ground (not over it, not in it) and not on end. False: settle it.</summary>
        public static bool AtRest(float overGround, float tiltDegrees)
        {
            return overGround >= -RestHeight && overGround <= RestHeight && tiltDegrees <= RestTilt;
        }

        public const float LeastInertia = 0.001f;   // kg m2: a component at or under this is the engine's lock on a frozen turn, not a body's own

        /// <summary>True for an inertia a body turns on: every component finite and over <see cref="LeastInertia"/>.</summary>
        public static bool Turns(float x, float y, float z)
        {
            return Turning(x) && Turning(y) && Turning(z);
        }

        /// <summary>Whether the mass read now is kept: only from a body free to turn (the game's hold zeroes the inertia).</summary>
        public static bool KeepMass(bool turnFree, float x, float y, float z)
        {
            return turnFree && Turns(x, y, z);
        }

        /// <summary>Whether what was kept is written back: only into a body free to turn; a frozen one gets the game's own as it is let go.</summary>
        public static bool PutMassBack(bool kept, bool turnFree)
        {
            return kept && turnFree;
        }

        private static bool Turning(float value)
        {
            return value > LeastInertia && value < float.PositiveInfinity;   // NaN fails both
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }
    }
}
