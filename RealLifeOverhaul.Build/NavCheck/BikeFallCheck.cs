using System;
using RealLifeOverhaul;

// A rider thrown off a two-wheeler (Garage/BikeRules.cs, Garage/BikeMount.Hit.cs): thrown by speed lost in a step only when
// something was hit a moment before (judged as the car's contacts are, Traffic/CarContactRules.cs), and only by the speed lost along the ground. A player's report
// (7 Dec 2026): a rider came off on open flat ground with nothing to hit, because the whole of the velocity's change in one
// physics step counted, a jolt in the wheels as much as a crash. Checked on a model of the physics steps with the rules
// BikeMount.OnFixedUpdate decides by, then over the sources that it decides by them and the hit is read only through the guard.
internal static partial class Program
{
    private const float FallStep = 0.02f;   // s: the game's physics step

    // One ride at 15 m/s along the ground, step by step: the speed after each step is given; a hit lands at the step given
    // (the callback after that step's physics, so BikeMount reads its loss in the next step). Whether the rider was thrown.
    private static bool Thrown(Func<int, (float x, float y, float z)> velocity, int hitStep, int steps)
    {
        float hitAt = float.NegativeInfinity;
        var last = velocity(0);
        for (int i = 1; i <= steps; i++)
        {
            var now = velocity(i);
            float at = i * FallStep;
            float was = (float)Math.Sqrt(last.x * last.x + last.y * last.y + last.z * last.z);
            float lost = BikeRules.Lost(last.x, last.z, now.x, now.z);
            if (BikeRules.Crashed(was, lost, at - hitAt))
            {
                return true;
            }
            last = now;
            if (i == hitStep)
            {
                hitAt = at;   // OnCollisionEnter, after the physics of this step
            }
        }
        return false;
    }

    private static void BikeFall(string scripts)
    {
        const float Cruise = 15f;   // m/s: 54 km/h
        // ---- the rule on a model: no throw without a hit, a throw with one, by the speed lost along the ground.
        Check(!Thrown(i => (0f, 0f, i < 10 ? Cruise : Cruise - 9f), -1, 20),
            "bike fall: a jolt in the wheels that takes 9 m/s off a bike at 54 km/h with nothing hit on open ground never throws the rider");
        Check(!Thrown(i => (i < 10 ? 0f : 7f, 0f, Cruise), -1, 20),
            "bike fall: a sideways change of 7 m/s with nothing hit never throws the rider");
        Check(!Thrown(i => (0f, i < 10 ? 0f : 9f, Cruise), 9, 20),
            "bike fall: a vertical jolt of 9 m/s, even with a hit just before, never throws the rider (the vertical part is a bump)");
        Check(Thrown(i => (0f, 0f, i < 10 ? Cruise : 3f), 9, 20),
            "bike fall: a hit just before and 12 m/s lost along the ground at 54 km/h throws the rider");
        Check(Thrown(i => (0f, 0f, i < 10 ? Cruise : 3f), 8, 20),
            "bike fall: a hit two steps before the loss still throws the rider");
        Check(!Thrown(i => (0f, 0f, i < 40 ? Cruise : 3f), 9, 50),
            "bike fall: a hit more than " + BikeRules.HitWindow + " s before the loss is not the cause of it (0.6 s)");
        Check(Thrown(i => (0f, 0f, i < 13 ? Cruise : 3f), 9, 20),
            "bike fall: the loss four steps after the hit is its loss and throws the rider (0.08 s)");
        Check(!Thrown(i => (0f, 0f, i < 10 ? 5f : 0f), 9, 20),
            "bike fall: a hit at 5 m/s, under " + BikeRules.FastEnough + " m/s, never throws the rider");
        Check(!Thrown(i => (0f, 0f, i < 10 ? Cruise : Cruise - 5f), 9, 20),
            "bike fall: a hit that takes 5 m/s off, under " + BikeRules.LostMost + " m/s, never throws the rider");
        const float braking = 0.4f;   // m/s lost in a step: the hardest brake on the game's scooter (9 m/s2 at 0.02 s a step is 0.18; twice that for margin)
        Check(braking < BikeRules.LostMost && !BikeRules.Crashed(25f, braking, 0f),
            "bike fall: the hardest braking (about 0.4 m/s a step) is never a crash, whatever was hit");
        Check(BikeRules.Crashed(Cruise, 6.01f, 0f) && BikeRules.Crashed(Cruise, 6.01f, BikeRules.HitWindow) && !BikeRules.Crashed(Cruise, 6.01f, BikeRules.HitWindow + 0.001f)
              && !BikeRules.Crashed(Cruise, 6.01f, -0.01f) && !BikeRules.Crashed(Cruise, 6.01f, float.PositiveInfinity) && !BikeRules.Crashed(Cruise, 6f, 0f) && !BikeRules.Crashed(7f, 9f, 0f),
            "bike fall: a throw needs more than " + BikeRules.LostMost + " m/s lost from more than " + BikeRules.FastEnough + " m/s within " + BikeRules.HitWindow + " s of a hit, none before it or when none was made");
        Check(Math.Abs(BikeRules.Lost(3f, 4f, 0f, 0f) - 5f) < 0.001f && BikeRules.Lost(1f, 2f, 1f, 2f) == 0f,
            "bike fall: the speed lost is the length of the change in the flat plane");

        // ---- on its side.
        Check(BikeRules.Toppled(5f, 0.1f) && BikeRules.Toppled(4.1f, -0.5f) && !BikeRules.Toppled(4f, 0.1f) && !BikeRules.Toppled(10f, 0.3f) && !BikeRules.Toppled(10f, 0.9f),
            "bike fall: a bike on its side (up under " + BikeRules.ToppleUp + ") faster than " + BikeRules.ToppleSpeed + " m/s throws the rider, upright or slow never");

        // ---- over the sources.
        string mount = Source(scripts, @"Garage\BikeMount.cs");
        string hit = Source(scripts, @"Garage\BikeMount.Hit.cs");
        string wheelers = Source(scripts, @"Garage\TwoWheelers.cs");
        string step = Body(mount, "private void OnFixedUpdate(");
        Check(step.Contains("BikeRules.Crashed(") && step.Contains("BikeRules.Lost(") && step.Contains("SinceHit()") && step.Contains("BikeRules.Toppled(") && !step.Contains("(_lastVelocity - velocity).magnitude"),
            "bike fall source: the throw is decided by the rules, by the loss along the ground and the time since a hit, never by the whole velocity's change");
        Check(Body(mount, "public void Mounted(").Contains("ForgetHit();"), "bike fall source: a hit before getting on counts for nothing on the ride");
        Check(Count(hit, "void OnCollisionEnter(") == 1 && !hit.Contains("OnCollisionStay") && Body(hit, "void OnCollisionEnter(").Contains("Guard.Fail(FrameGuard, e, this)")
              && Body(hit, "void OnCollisionEnter(").Contains("!_ridden") && Body(hit, "void OnCollisionEnter(").Contains("HotSpots.Time("),
            "bike fall source: a hit is read on a ridden bike only, once on landing and never while touching, through the guard");
        Check(Body(hit, "private void OnHit(").Contains("CarContacts.Judge(collision, transform)") && Body(hit, "private void OnHit(").Contains("!contact.IsHit"),
            "bike fall source: a contact is kept only when it is a hit as the car's contacts are judged (not the road, a kerb, the bike's own or a trigger)");
        Check(Body(wheelers, "private void Fall(").Contains("mount.FellBy()"), "bike fall source: the log line of a throw names what was hit or that it toppled");
        Check(BikeRules.AtRest(0.02f, 0f) && BikeRules.AtRest(0f, 20f) && !BikeRules.AtRest(0.6f, 0f) && !BikeRules.AtRest(0f, 85f) && !BikeRules.AtRest(-0.3f, 0f),
            "bike fall: a bike got off is at rest on the ground (within " + BikeRules.RestHeight + " m, up within " + BikeRules.RestTilt + " degrees); in the air, in the ground or on end it is put down");
        Check(BikeRules.Launched(8.5f) && !BikeRules.Launched(8f) && !BikeRules.Launched(-12f),
            "bike fall: only an upward jump of more than " + BikeRules.LaunchRise + " m/s in a step is logged as a launch");
        Check(Body(wheelers, "private static void Settle(").Contains("BikeRules.AtRest(") && Body(wheelers, "private static void Settle(").Contains("GoingPublic.MineVehicle(")
              && wheelers.IndexOf("Settle(_riding);") < wheelers.IndexOf("_riding.Dismounted();"),
            "bike fall source: every way off puts the player's own bike down on the ground before it is held and its place saved");
        Check(Body(mount, "private void OnFixedUpdate(").Contains("BikeRules.Launched(") && Body(mount, "private void OnFixedUpdate(").Contains("_launchLogAt"),
            "bike fall source: a launch is logged on the event only, rate limited");
    }
}
