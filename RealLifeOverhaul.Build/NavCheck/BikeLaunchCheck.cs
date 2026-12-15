using System;
using RealLifeOverhaul;

// A two-wheeler flung upwards (Garage/BikeRules.cs, Garage/BikeMount.cs; a player's report of 14 Dec 2026, "unexpected invisible
// walls", a motorbike thrown high into the air on hitting something unseen). The log that came in named no cause, so the checks hold
// what the code can be shown to do: the engine pushes a body out of a collider it starts a step inside at up to its own 10 m/s, which
// is a launch, and the mod's bike met that in two ways. (1) It owns the bike from the moment it dresses it, but the game lets a
// scooter go (unfreezes it, the frame box on the Vehicles layer) a physics step or more before the mod is told it is ridden. (2) The
// bars box is wider and higher than the frame and was switched on wherever the rider got on. Checked as rules (the push-out speed
// the bike runs at, and that it still clears a bike lying a little in the road in a step), then over the sources: the speed is bound
// from the dressing to Detach and given back exactly, the bars box goes on only where nothing solid is in it, after the clear-place
// move, and is asked again four times a second while it waits; and the log line of a launch is kept.
internal static partial class Program
{
    private const float EngineDepenetration = 10f;   // m/s: Unity's default Rigidbody.maxDepenetrationVelocity (Physics.defaultMaxDepenetrationVelocity)

    private static void BikeLaunch(string scripts)
    {
        // ---- the rule.
        Check(Near(BikeRules.Depenetration(EngineDepenetration), BikeRules.DepenetrationMost) && Near(BikeRules.Depenetration(1.5f), 1.5f)
              && Near(BikeRules.Depenetration(BikeRules.DepenetrationMost), BikeRules.DepenetrationMost) && Near(BikeRules.Depenetration(0f), 0f),
            "bike launch: the push-out speed of a bike is the game's own but never above " + BikeRules.DepenetrationMost + " m/s, and a lower one is kept (never raised)");
        Check(BikeRules.DepenetrationMost < BikeRules.LaunchRise && BikeRules.DepenetrationMost < EngineDepenetration && BikeRules.DepenetrationMost > 0f,
            "bike launch: being pushed out of something can never give a bike the upward speed (" + BikeRules.LaunchRise + " m/s) that is logged as a launch");
        Check(BikeRules.DepenetrationMost * FallStep >= 0.05f,
            "bike launch: a bike lying 5 cm in the road is still pushed out within one physics step, so the bound makes no bike sink or stick");

        // ---- over the sources.
        string mount = Source(scripts, @"Garage\BikeMount.cs");
        string hit = Source(scripts, @"Garage\BikeMount.Hit.cs");
        string wheelers = Source(scripts, @"Garage\TwoWheelers.cs");
        string attach = Body(mount, "public static BikeMount Attach(");
        string bound = Body(mount, "private void Bound(");
        string detach = Body(mount, "public void Detach(");
        string barsOn = Body(mount, "private void BarsOn(");
        string barsOff = Body(mount, "public void BarsOff(");
        string barsClear = Body(mount, "public void BarsWhenClear(");
        Check(attach.Contains("mount.Bound();") && attach.IndexOf("mount.Tune();", StringComparison.Ordinal) < attach.IndexOf("mount.Bound();", StringComparison.Ordinal)
              && attach.IndexOf("mount.Bound();", StringComparison.Ordinal) < attach.IndexOf("mount.Shape();", StringComparison.Ordinal),
            "bike launch source: the push-out speed is bound as the bike is dressed, before its boxes change, so it holds for the steps between the game letting it go and the mod being told");
        Check(bound.Contains("_depenetrationWas = _rigidbody.maxDepenetrationVelocity") && bound.Contains("_rigidbody.maxDepenetrationVelocity = BikeRules.Depenetration(_depenetrationWas)")
              && bound.Contains("_depenetrationKept") && bound.IndexOf("_depenetrationWas =", StringComparison.Ordinal) < bound.IndexOf("_rigidbody.maxDepenetrationVelocity = BikeRules", StringComparison.Ordinal),
            "bike launch source: the game's own push-out speed is kept before it is lowered, by the rule");
        int give = detach.IndexOf("_rigidbody.maxDepenetrationVelocity = _depenetrationWas", StringComparison.Ordinal);
        int rest = detach.IndexOf("forceRenderingOff = false", StringComparison.Ordinal);
        Check(give > 0 && give < rest && detach.Contains("_depenetrationKept = false") && Count(mount, "maxDepenetrationVelocity =") == 2,
            "bike launch source: Detach gives the push-out speed back as the game had it, first and on its own, and nothing else in the bike sets it");
        Check(!mount.Contains("_rigidbody.velocity =") && !mount.Contains("_rigidbody.velocity.y") && !mount.Contains("ForceMode.Impulse") && !mount.Contains("ForceMode.VelocityChange")
              && Count(mount, "AddForce(") == 2 && Body(mount, "private void OnFixedUpdate(").Contains("-BikeRules.Air(_drag, speed) / speed"),
            "bike launch source: the only forces the mod puts on a ridden bike are the air's hold against its motion and a bicycle's push along it; it never sets a velocity or gives an impulse");
        Check(barsOn.Contains("Boxed(_bars, transform.position, transform.rotation, BikePlaces.PinMask, _player)") && barsOn.Contains("_barsWaiting = true")
              && barsOn.IndexOf("Boxed(_bars", StringComparison.Ordinal) < barsOn.IndexOf("_bars.enabled = true", StringComparison.Ordinal)
              && barsOn.IndexOf("return;", barsOn.IndexOf("_barsWaiting = true", StringComparison.Ordinal), StringComparison.Ordinal) < barsOn.IndexOf("_bars.enabled = true", StringComparison.Ordinal),
            "bike launch source: the bars box is switched on only where nothing solid is in it (street furniture, buildings, vehicles), else it waits");
        Check(barsOn.Contains("_barsWaiting = false") && barsOff.Contains("_barsWaiting = false") && barsOff.IndexOf("_barsWaiting = false", StringComparison.Ordinal) < barsOff.IndexOf("return;", StringComparison.Ordinal),
            "bike launch source: a bars box that waited is forgotten when it goes on and whenever the bike is got off");
        Check(barsClear.Contains("_barsWaiting") && barsClear.Contains("_ridden") && barsClear.Contains("BarsOn()") && Count(mount, "BarsOn()") == 3,
            "bike launch source: a waiting bars box is tried again only while it waits and the bike is ridden");
        string frame = Body(wheelers, "public void Frame(");
        int unpin = frame.IndexOf("Unpin(_riding, gm, \"got on\")", StringComparison.Ordinal);
        Check(unpin > 0 && frame.IndexOf("_riding.BarsWhenClear()", StringComparison.Ordinal) > unpin,
            "bike launch source: getting on tries the bars box again after the clear-place move, so a bike moved out of a rack or a bench has its bars on");
        Check(Body(wheelers, "public void Quick(").Contains("_riding?.BarsWhenClear()"),
            "bike launch source: a bars box left off is tried again four times a second, with no cost while it is on");
        Check(Body(mount, "private void OnFixedUpdate(").Contains("BikeRules.Launched(") && Body(hit, "private void LogLaunch(").Contains("Physics.OverlapSphereNonAlloc("),
            "bike launch source: the log line of a launch (what the bike touches, its boxes) is kept, so a launch that still happens names its cause");
    }
}
