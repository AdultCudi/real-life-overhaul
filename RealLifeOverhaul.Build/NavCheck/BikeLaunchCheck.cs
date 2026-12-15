using System;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// A two-wheeler flung upwards (Garage/BikeRules.cs, Garage/BikeLaunchRules.cs, Garage/BikeMount.cs; a player's report of 14 Dec 2026,
// "unexpected invisible walls", a motorbike thrown high into the air on hitting something unseen). The log that came in named no cause,
// so these checks hold only what the code can be shown to do. The engine pushes a body out of a collider it starts a step inside at up
// to its own 10 m/s, and the mod's bike met that in two ways: it owns the bike from the moment it dresses it, but the game lets a
// scooter go a physics step or more before the mod is told it is ridden; and the bars box, wider and higher than the frame, was switched
// on wherever the rider got on. The mod's answer is a push-out speed held lower and given back, and a bars box that waits for a clear place.
// Checked on models that run the shipped rules (BikeLaunchRules, BikeRules.Depenetration) the way BikeMount calls them: the push-out
// speed through attach, a failed attach, a ride, a detach, a second detach and a destroyed body; the bars box through a place that is
// solid for a while, one that is clear, every way off, a fault of the query and idle; and a depenetration of several depths at the cap.
// Then over all of BikeMount's files that the mount makes those calls in that order. What is NOT checked: that the cap stops the reported
// launch (its cause is not proven), a push against another body, or several contacts at once.
internal static partial class Program
{
    private const float EngineDepenetration = 10f;   // m/s: Unity's default Rigidbody.maxDepenetrationVelocity (Physics.defaultMaxDepenetrationVelocity)

    // A bike's rigidbody as far as the push-out speed goes: its value, whether it is still there, and what was written to it.
    private sealed class PushBody
    {
        public float Value = EngineDepenetration;
        public bool Alive = true;
        public int Writes;        // every write by the mod
        public int Restores;      // writes that gave the game's value back
        public int WroteDead;     // writes to a destroyed body
    }

    // BikeMount's part, call for call: Bound writes the cap after keeping the game's value; Detach gives it back, its head in a try of its own.
    private sealed class PushMount
    {
        private BikeLaunchRules.PushOut _keep;

        public void Bound(PushBody body)
        {
            if (body != null && body.Alive && _keep.Take(body.Value, out float set))
            {
                body.Value = set;
                body.Writes++;
            }
        }

        public void Detach(PushBody body, bool headThrows)
        {
            try
            {
                if (headThrows)
                {
                    throw new InvalidOperationException("the traffic system is gone");
                }
            }
            catch (InvalidOperationException)
            {
            }
            if (_keep.Give(body != null && body.Alive, out float back))
            {
                if (!body.Alive)
                {
                    body.WroteDead++;
                }
                body.Value = back;
                body.Writes++;
                body.Restores++;
            }
        }
    }

    // BikeMount's bars box, call for call: BarsOn asks the place only while the box is off, BarsWhenClear retries only while waiting and ridden
    // and catches a fault of the query, BarsOff clears the wait. The place is given as what is solid in the box at each call.
    private sealed class BarsModel
    {
        public BikeLaunchRules.BarsGate Gate;
        public bool Enabled, Ridden;
        public int Queries, Ons, Offs, Faults, OnWhileSolid;
        public float LastWaited;

        private void BarsOn(bool solid, float now, bool fault)
        {
            bool asked = BikeLaunchRules.BarsGate.Asks(Enabled);
            if (asked)
            {
                Queries++;
                if (fault)
                {
                    throw new InvalidOperationException("the query failed");
                }
            }
            BikeLaunchRules.BarsMove move = Gate.Judge(asked && solid, now, out float waited);
            if (move != BikeLaunchRules.BarsMove.Go)
            {
                return;
            }
            LastWaited = waited;
            if (!Enabled)
            {
                Ons++;
                if (solid)
                {
                    OnWhileSolid++;
                }
            }
            Enabled = true;
        }

        private void BarsTry(bool solid, float now, bool fault)
        {
            try
            {
                BarsOn(solid, now, fault);
            }
            catch (InvalidOperationException)
            {
                Gate.Clear();
                Faults++;
            }
        }

        public void Mounted(bool solid, float now, bool fault = false)
        {
            Ridden = true;
            BarsTry(solid, now, fault);
        }

        public void Quick(bool solid, float now, bool fault = false)
        {
            if (Gate.Retries(Ridden))
            {
                BarsTry(solid, now, fault);
            }
        }

        public int TrafficFaults;

        // The traffic system is told first; a fault there is caught and the box goes off all the same.
        public void BarsOff(bool trafficFault = false)
        {
            Gate.Clear();
            if (Enabled)
            {
                try
                {
                    if (trafficFault)
                    {
                        throw new InvalidOperationException("the traffic system is gone");
                    }
                }
                catch (InvalidOperationException)
                {
                    TrafficFaults++;
                }
                Enabled = false;
                Offs++;
            }
        }

        public void Dismounted(bool trafficFault = false)
        {
            Ridden = false;
            BarsOff(trafficFault);
        }
    }

    // A tick of four a second, as GarageDirector.OnUpdate runs Quick.
    private const float QuickStep = 0.25f;

    // Steps the engine takes to push a body out of an overlap of this depth at this speed, a whole step at a time.
    private static int PushOutSteps(float depth, float speed)
    {
        int n = 0;
        while (depth > 1e-6f && n < 100000)
        {
            depth -= speed * FallStep;
            n++;
        }
        return n;
    }

    // The position of the try block that holds the first use of a call in a body, or -1 if the call is in none.
    private static int TryAt(string body, string call)
    {
        int at = body.IndexOf(call, StringComparison.Ordinal);
        int found = -1;
        if (at < 0)
        {
            return found;
        }
        foreach (Match m in Regex.Matches(body, @"\btry\s*\{"))
        {
            if (m.Index < at && body.IndexOf("catch", m.Index, at - m.Index, StringComparison.Ordinal) < 0)
            {
                found = m.Index;   // the last try before the call that has not been closed by a catch before it
            }
        }
        return found >= 0 && body.IndexOf("catch", at, StringComparison.Ordinal) > at ? found : -1;
    }

    private static void BikeLaunch(string scripts)
    {
        // ---- the push-out speed, as a rule.
        Check(Near(BikeRules.Depenetration(EngineDepenetration), BikeRules.DepenetrationMost) && Near(BikeRules.Depenetration(1.5f), 1.5f)
              && Near(BikeRules.Depenetration(BikeRules.DepenetrationMost), BikeRules.DepenetrationMost) && Near(BikeRules.Depenetration(0f), 0f),
            "bike launch: the push-out speed of a bike is the game's own but never above " + BikeRules.DepenetrationMost + " m/s, and a lower one is kept (never raised)");
        Check(BikeRules.DepenetrationMost > 0f && BikeRules.DepenetrationMost < EngineDepenetration && BikeRules.DepenetrationMost < BikeRules.LaunchRise,
            "bike launch: the cap on one contact's push-out speed (" + BikeRules.DepenetrationMost + " m/s along that contact's normal) is under the engine's " + EngineDepenetration
            + " m/s and under the " + BikeRules.LaunchRise + " m/s rise a step is logged as a launch at; several contacts at once and other bodies are not covered by it");

        // ---- an overlap of several depths cleared at the cap, on a model of the engine's step.
        float cap = BikeRules.Depenetration(EngineDepenetration);
        bool cleared = true;
        foreach (float depth in new[] { 0.01f, 0.05f, 0.2f, 0.5f, 1f })
        {
            int steps = PushOutSteps(depth, cap);
            int most = (int)Math.Ceiling(depth / (cap * FallStep) + 1e-4);
            cleared &= steps > 0 && steps < 100 && steps <= most && steps >= most - 1 && steps >= PushOutSteps(depth, EngineDepenetration);
        }
        Check(cleared,
            "bike launch: an overlap of 1 cm, 5 cm, 20 cm, 50 cm and 1 m is cleared in whole physics steps of at most " + cap * FallStep + " m, never in fewer than the engine's own speed would take, and always cleared");

        // ---- the push-out speed through every way a bike's life goes, on a model of BikeMount's calls.
        {
            var body = new PushBody();
            var mount = new PushMount();
            mount.Bound(body);
            bool lowered = Near(body.Value, cap);
            mount.Detach(body, false);
            Check(lowered && Near(body.Value, EngineDepenetration) && body.Restores == 1 && body.Writes == 2,
                "bike launch: attached, ridden and detached, the game's push-out speed is given back exactly once");
        }
        {
            var body = new PushBody();
            var mount = new PushMount();
            mount.Bound(body);   // attach went on to fail after Bound, and Attach calls Detach
            mount.Detach(body, false);
            mount.Detach(body, false);
            Check(Near(body.Value, EngineDepenetration) && body.Restores == 1,
                "bike launch: a failed attach, and a second detach after it, give the game's push-out speed back once and write nothing the second time");
        }
        {
            var body = new PushBody();
            var mount = new PushMount();
            mount.Detach(body, false);   // attach failed before Bound
            Check(Near(body.Value, EngineDepenetration) && body.Writes == 0,
                "bike launch: a detach before the push-out speed was held writes nothing");
        }
        {
            var body = new PushBody();
            var mount = new PushMount();
            mount.Bound(body);
            mount.Bound(body);   // dressed again
            mount.Detach(body, false);
            Check(Near(body.Value, EngineDepenetration) && body.Restores == 1,
                "bike launch: holding the speed twice keeps the game's own value, not the lowered one");
        }
        {
            var body = new PushBody();
            var mount = new PushMount();
            mount.Bound(body);
            body.Alive = false;   // the scooter destroyed (sold, returned, the city unloaded)
            mount.Detach(body, false);
            mount.Detach(body, false);
            Check(body.WroteDead == 0 && body.Restores == 0,
                "bike launch: a destroyed body is never written to when the speed is given back");
        }
        {
            var body = new PushBody { Value = 1.5f };
            var mount = new PushMount();
            mount.Bound(body);
            bool kept = Near(body.Value, 1.5f);
            mount.Detach(body, false);
            Check(kept && Near(body.Value, 1.5f),
                "bike launch: a push-out speed under the cap is never raised, and is given back as it was");
        }
        {
            var body = new PushBody();
            var mount = new PushMount();
            mount.Bound(body);
            mount.Detach(body, true);   // the head of Detach throws (the traffic system is gone)
            Check(Near(body.Value, EngineDepenetration) && body.Restores == 1,
                "bike launch: the game's push-out speed is given back even when the head of detach fails");
        }

        // ---- the bars box through a ridden place, on a model of BikeMount's calls with the shipped gate.
        {
            var m = new BarsModel();
            m.Mounted(true, 0f);
            bool offWhileSolid = !m.Enabled && m.Gate.Waiting;
            float t = 0f;
            for (int i = 1; i <= 4; i++)
            {
                t += QuickStep;
                m.Quick(true, t);
                offWhileSolid &= !m.Enabled;
            }
            t += QuickStep;
            m.Quick(false, t);   // the fifth tick: clear
            bool on = m.Enabled && m.Ons == 1 && m.OnWhileSolid == 0 && Near(m.LastWaited, 1.25f) && !m.Gate.Waiting;
            int queries = m.Queries;
            for (int i = 0; i < 8; i++)
            {
                t += QuickStep;
                m.Quick(i % 2 == 0, t);   // the place turns solid and clear again with the box on
            }
            Check(offWhileSolid && on && queries == 6 && m.Queries == 6 && m.Ons == 1 && m.Offs == 0 && m.Enabled,
                "bike launch: a bars box is never on while something solid is in it, goes on once when it is clear, is asked about on every tick while it waits and not at all once on");
            m.Dismounted();
            Check(!m.Enabled && m.Offs == 1 && !m.Gate.Waiting,
                "bike launch: getting off puts the bars box off");
        }
        {
            var m = new BarsModel();
            m.Mounted(false, 0f);
            m.Quick(true, QuickStep);
            Check(m.Enabled && m.Ons == 1 && m.Queries == 1 && m.OnWhileSolid == 0 && Near(m.LastWaited, 0f),
                "bike launch: where nothing solid is in the box it goes on at once, asked about once, with no wait");
        }
        {
            var m = new BarsModel();
            m.Mounted(true, 0f);
            m.Quick(true, QuickStep);
            m.Dismounted();
            int queries = m.Queries;
            for (int i = 2; i < 10; i++)
            {
                m.Quick(false, i * QuickStep);
            }
            Check(!m.Enabled && m.Ons == 0 && m.Queries == queries && !m.Gate.Waiting && !m.Gate.Retries(m.Ridden),
                "bike launch: getting off while the box waits ends the wait: it never goes on after, and nothing is asked");
        }
        {
            var m = new BarsModel();
            m.Mounted(true, 0f);
            m.Quick(true, QuickStep, true);   // the query fails on the first retry
            int queries = m.Queries;
            for (int i = 2; i < 10; i++)
            {
                m.Quick(false, i * QuickStep);
            }
            bool stayedOff = !m.Enabled && m.Faults == 1 && m.Queries == queries && !m.Gate.Waiting;
            m.Dismounted();
            m.Mounted(false, 5f);   // the next ride starts afresh
            Check(stayedOff && m.Enabled && m.Ons == 1 && m.Faults == 1,
                "bike launch: a fault of the retry's query is caught once, ends the wait and leaves the box off for the ride; the next ride asks again");
        }
        {
            var m = new BarsModel();
            m.Mounted(true, 0f, true);   // the first query, the one getting on asks, fails
            bool stayedOff = !m.Enabled && m.Faults == 1 && m.Queries == 1 && !m.Gate.Waiting && m.Ridden;
            for (int i = 1; i < 10; i++)
            {
                m.Quick(false, i * QuickStep);
            }
            stayedOff &= !m.Enabled && m.Ons == 0 && m.Queries == 1;
            m.Dismounted();
            Check(stayedOff && !m.Enabled && m.Offs == 0 && m.Faults == 1,
                "bike launch: a fault of the first query, on getting on, is caught once and leaves the box off for the whole ride, with no wait and no further query");
        }
        {
            var m = new BarsModel();
            m.Mounted(false, 0f);
            m.Dismounted(true);   // getting off while the traffic system is gone: quitting, unloading the city
            m.Mounted(false, 5f);
            m.BarsOff(true);      // the rider thrown off, the same
            Check(!m.Enabled && m.Offs == 2 && m.TrafficFaults == 2 && !m.Gate.Waiting && m.Ons == 2,
                "bike launch: a fault of the traffic system while the bars box goes off is caught, and the box goes off all the same, on getting off and on a fall");
        }
        {
            var m = new BarsModel();
            for (int i = 0; i < 12; i++)
            {
                m.Quick(i % 3 == 0, i * QuickStep);
            }
            m.BarsOff();
            Check(m.Queries == 0 && m.Ons == 0 && m.Offs == 0 && !m.Enabled,
                "bike launch: a bike nobody rides is asked nothing and has no box switched");
        }
        {
            var m = new BarsModel();
            m.Mounted(true, 0f);   // a ride that waits and ends waiting
            bool clean = !m.Enabled && m.Gate.Waiting;
            m.Dismounted();
            clean &= !m.Enabled && !m.Gate.Waiting;
            m.Mounted(false, 10f);   // a ride with the box on at once
            clean &= m.Enabled;
            m.Dismounted();
            clean &= !m.Enabled && !m.Gate.Waiting;
            m.Mounted(true, 20f);   // a ride that waits, then goes on
            m.Quick(false, 20f + QuickStep);
            clean &= m.Enabled;
            m.Dismounted();
            clean &= !m.Enabled && !m.Gate.Waiting;
            Check(clean && m.OnWhileSolid == 0 && m.Ons == 2 && m.Offs == 2,
                "bike launch: every ride ends with the bars box off and no wait left, whether it had been waiting or on");
        }

        // ---- over the sources: every BikeMount file, comments taken out.
        string mount0 = Source(scripts, @"Garage\BikeMount.cs");
        string hit = Source(scripts, @"Garage\BikeMount.Hit.cs");
        string all = mount0 + Source(scripts, @"Garage\BikeMount.Rider.cs") + hit;
        string wheelers = Source(scripts, @"Garage\TwoWheelers.cs");
        string director = Source(scripts, @"Garage\GarageDirector.cs");
        string attach = Body(all, "public static BikeMount Attach(");
        string bound = Body(all, "private void Bound(");
        string detach = Body(all, "public void Detach(");
        string barsOn = Body(all, "private void BarsOn(");
        string barsBoxed = Body(all, "private bool BarsBoxed(");
        string barsOff = Body(all, "public void BarsOff(");
        string barsClear = Body(all, "public void BarsWhenClear(");
        string barsTry = Body(all, "private void BarsTry(");
        string mounted = Body(all, "public void Mounted(");
        Check(all.Contains("BikeLaunchRules.PushOut _pushOut") && all.Contains("BikeLaunchRules.BarsGate _barsGate"),
            "bike launch source: the bike keeps its push-out speed and its bars box's wait in the shipped rules' types, the ones this check runs");
        int tune = attach.IndexOf("mount.Tune();", StringComparison.Ordinal), bind = attach.IndexOf("mount.Bound();", StringComparison.Ordinal), shape = attach.IndexOf("mount.Shape();", StringComparison.Ordinal);
        Check(tune > 0 && bind > tune && shape > bind && TryAt(attach, "mount.Bound();") >= 0 && attach.IndexOf("mount.Detach();", StringComparison.Ordinal) > shape,
            "bike launch source: the push-out speed is held as the bike is dressed, before its boxes change, inside the attach that detaches on a fault");
        Check(bound.Contains("_pushOut.Take(_rigidbody.maxDepenetrationVelocity, out float set)") && bound.Contains("_rigidbody.maxDepenetrationVelocity = set"),
            "bike launch source: the game's own push-out speed is kept by the rules before it is lowered, and the rules' answer is what is written");
        int restore = detach.IndexOf("_pushOut.Give(_rigidbody != null, out float back)", StringComparison.Ordinal);
        Check(restore > 0 && detach.IndexOf("_rigidbody.maxDepenetrationVelocity = back", StringComparison.Ordinal) > restore && TryAt(detach, "_pushOut.Give(") >= 0
              && restore < detach.IndexOf("forceRenderingOff = false", StringComparison.Ordinal) && Count(all, "maxDepenetrationVelocity =") == 2,
            "bike launch source: detach gives the push-out speed back through the rules, in a try of its own before the looks, and these are the only two writes of it");
        Check(TryAt(detach, "Dismounted();") >= 0 && TryAt(detach, "BarsOff();") >= 0 && TryAt(detach, "Sweep(false);") >= 0
              && TryAt(detach, "Dismounted();") != TryAt(detach, "BarsOff();") && TryAt(detach, "BarsOff();") != TryAt(detach, "Sweep(false);")
              && detach.IndexOf("BarsOff();", StringComparison.Ordinal) < restore,
            "bike launch source: detach lets go of the rider, the bars box and the collision detection each in a try of its own, before the push-out speed, the box, the mass and the looks are given back");
        string put = Body(director, "void PutEverythingBack(");
        int loop = put.IndexOf("for (", StringComparison.Ordinal), eachTry = TryAt(put, "mount.Detach();");
        Check(loop > 0 && eachTry > loop && TryAt(put, "_bikes.Dispose();") >= 0 && TryAt(put, "_bikes.Dispose();") < loop && TryAt(put, "_bikes.Dispose();") != TryAt(put, "mount.Detach();"),
            "bike launch source: the Garage puts every bike back in a try of its own inside the loop, so one that fails does not stop the next");
        Check(!all.Contains("_rigidbody.velocity =") && !all.Contains("_rigidbody.velocity.y") && !all.Contains("ForceMode.Impulse") && !all.Contains("ForceMode.VelocityChange")
              && Count(all, "AddForce(") == 2 && Body(all, "private void OnFixedUpdate(").Contains("-BikeRules.Air(_drag, speed) / speed"),
            "bike launch source: in every BikeMount file the only forces put on a ridden bike are the air's hold against its motion and a bicycle's push along it, with no velocity set and no impulse");
        Check(barsOn.Contains("_barsGate.Judge(BikeLaunchRules.BarsGate.Asks(_bars.enabled) && BarsBoxed()") && barsOn.Contains("BikeLaunchRules.BarsMove.Go")
              && barsOn.IndexOf("return;", barsOn.IndexOf("_barsGate.Judge(", StringComparison.Ordinal), StringComparison.Ordinal) < barsOn.IndexOf("_bars.enabled = true", StringComparison.Ordinal)
              && Count(all, "_bars.enabled = true") == 1,
            "bike launch source: the one place the bars box is switched on is after the rules' answer, which asks the place only while the box is off");
        Check(barsBoxed.Contains("bool body = _rigidbody != null;")
              && barsBoxed.Contains("body ? _rigidbody.position : transform.position, body ? _rigidbody.rotation : transform.rotation, BikePlaces.PinMask")
              && Count(barsBoxed, "body ?") == 2 && Count(barsBoxed, "_rigidbody.") == 2 && Count(barsBoxed, "transform.") == 2 && !barsOn.Contains("transform.position"),
            "bike launch source: the bars box is tried at the body's own position and rotation (the transform trails it by up to a step), the transform only when there is no body");
        Check(barsOn.Contains("waited > 0f") && barsOn.Contains("s of waiting") && barsOn.Contains("BikeLaunchRules.BarsMove.Began") && barsOn.Contains("is left off while it stands in"),
            "bike launch source: a box that starts to wait is logged once, and one line says when it goes on and the seconds it waited");
        Check(barsOff.Contains("_barsGate.Clear()") && barsOff.IndexOf("_barsGate.Clear()", StringComparison.Ordinal) < barsOff.IndexOf("return;", StringComparison.Ordinal),
            "bike launch source: whenever the bike is got off the wait is cleared before anything else");
        int told = barsOff.IndexOf("Manager.TriggerColliderRemovedEvent(_bars)", StringComparison.Ordinal);
        Check(told > 0 && TryAt(barsOff, "Manager.TriggerColliderRemovedEvent(_bars)") >= 0 && barsOff.IndexOf("_bars.enabled = false", StringComparison.Ordinal) > barsOff.LastIndexOf("catch", StringComparison.Ordinal)
              && barsOff.IndexOf("PutMassBack()", StringComparison.Ordinal) > barsOff.IndexOf("_bars.enabled = false", StringComparison.Ordinal) && !barsOff.Contains("throw"),
            "bike launch source: traffic is told the box is off in a try of its own, and the box goes off and the mass comes back whatever it does, so getting off, a fall and the way out of the city never stop there");
        string dismounted = Body(all, "public void Dismounted(");
        int helmetOff = detach.IndexOf("Destroy(_helmet)", StringComparison.Ordinal);
        Check(dismounted.Contains("BarsOff();") && helmetOff > 0 && TryAt(detach, "Destroy(_helmet)") >= 0 && TryAt(detach, "_seated.Stop(") >= 0 && TryAt(detach, "Destroy(_helmet)") == TryAt(detach, "_seated.Stop(")
              && helmetOff < restore,
            "bike launch source: detach takes the helmet off and stops the riding clip in a try of its own, so a ride that let go in the middle leaves neither on the scooter");
        string disposeAll = Body(wheelers, "public void Dispose(");
        Check(TryAt(disposeAll, "_riding.Dismounted();") >= 0 && disposeAll.IndexOf("_names.Dispose()", StringComparison.Ordinal) > disposeAll.LastIndexOf("catch", StringComparison.Ordinal),
            "bike launch source: the two-wheelers let go of the rider on the way out in a try of its own, and the rest is let go of whatever it does");
        Check(barsClear.Contains("_barsGate.Retries(_ridden)") && barsClear.Contains("BarsTry()") && !barsClear.Contains("BarsOn()")
              && TryAt(barsTry, "BarsOn();") >= 0 && barsTry.Contains("_barsGate.Clear()") && barsTry.Contains("Logger?.Warn(") && !barsTry.Contains("throw"),
            "bike launch source: a waiting box is tried again only while it waits and the bike is ridden, and a fault in that is caught, logged once, ends the wait and goes no further");
        Check(mounted.Contains("BarsTry();") && !mounted.Contains("BarsOn()") && Count(all, "BarsOn()") == 2,
            "bike launch source: getting on asks the bars box through the same guarded call, and nothing else calls the bare turn on");
        string frame = Body(wheelers, "public void Frame(");
        int unpin = frame.IndexOf("Unpin(_riding, gm, \"got on\")", StringComparison.Ordinal);
        Check(unpin > 0 && frame.IndexOf("_riding.BarsWhenClear()", StringComparison.Ordinal) > unpin,
            "bike launch source: getting on tries the bars box again after the clear-place move");
        string quick = Body(wheelers, "public void Quick(");
        int retry = quick.IndexOf("_riding.BarsWhenClear()", StringComparison.Ordinal);
        Check(retry > 0 && quick.IndexOf("if (_riding != null)", StringComparison.Ordinal) > 0 && quick.IndexOf("if (_riding != null)", StringComparison.Ordinal) < retry
              && retry < quick.IndexOf("!_places.Found", StringComparison.Ordinal) && !quick.Contains("_riding?."),
            "bike launch source: the four-times-a-second retry is on a Unity null check of the ridden bike, and runs before the early return of a map without bike places");
        Check(Body(all, "private void OnFixedUpdate(").Contains("BikeRules.Launched(") && Body(hit, "private void LogLaunch(").Contains("Physics.OverlapSphereNonAlloc(")
              && Body(hit, "private void LogLaunch(").Contains("BarsState()") && Body(hit, "private void LogLaunch(").Contains("PushState()")
              && Body(hit, "private string BarsState(").Contains("waiting") && Body(hit, "private string BarsState(").Contains("_barsGate.Waiting")
              && Body(hit, "private string PushState(").Contains("maxDepenetrationVelocity") && Body(hit, "private string PushState(").Contains("_rigidbody.position - transform.position")
              && Body(all, "public string Report(").Contains("PushState()") && Body(all, "public string Report(").Contains("BarsState()"),
            "bike launch source: the log line of a launch and the ride's report say whether the bars box waits or is off, the push-out speed set, and the distance between the body and the transform");
        string rawMount = File.ReadAllText(Path.Combine(scripts, @"Garage\BikeMount.cs")), rawWheelers = File.ReadAllText(Path.Combine(scripts, @"Garage\TwoWheelers.cs"));
        Check(rawMount.Contains("four times a second until it is on") && rawWheelers.Contains("four times a second; none otherwise"),
            "bike launch source: the class summaries of the mount and of the two-wheelers state what the waiting bars box's query costs");
    }
}
