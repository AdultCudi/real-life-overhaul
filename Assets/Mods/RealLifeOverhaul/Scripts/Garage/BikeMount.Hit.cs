using System;
using System.Globalization;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The part of <see cref="BikeMount"/> that knows what the bike hit: the rider is thrown by speed lost in a step only
    /// when something was hit a moment before (<see cref="BikeRules.Crashed"/>), so a jolt in the wheels with nothing there
    /// never throws them, and the log names what was hit. A contact is judged as the car's are (<see cref="CarContacts"/>:
    /// the road, a kerb, the bike's own and triggers are not hits). COST: nothing while parked; while ridden, a few sums a
    /// fresh contact and a few fields written; the text is made only when the rider is thrown.
    /// </summary>
    public sealed partial class BikeMount
    {
        private static readonly int HotCollision = HotSpots.Slot("Garage: BikeMount.OnCollisionEnter");

        private float _hitAt = float.NegativeInfinity;   // fixed time of the last hit (a contact CarContacts.Judge calls a hit)
        private Collider _hit;                            // what it was
        private Vector3 _hitPoint;
        private float _hitImpact;                         // m/s: the closing speed along the contact's normal
        private bool _toppled;                            // the last throw was the bike on its side, not a hit

        private void OnCollisionEnter(Collision collision)
        {
            using var hotSpot = HotSpots.Time(HotCollision);
            if (FrameGuard.Off || !_ridden)
            {
                return;
            }
            try
            {
                OnHit(collision);
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnHit(Collision collision)
        {
            CarContact contact = CarContacts.Judge(collision, transform);
            if (!contact.IsHit)
            {
                return;   // the road, a kerb, the bike's own or a trigger
            }
            _hitAt = Time.fixedTime;
            _hit = collision.collider;
            _hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            _hitImpact = contact.Impact;
        }

        /// <summary>Seconds since the bike last hit something; a large number when it has not.</summary>
        private float SinceHit()
        {
            return Time.fixedTime - _hitAt;
        }

        /// <summary>What the throw was, for the log: the thing hit, its layer, root and whether it is drawn, where, and where the bike was; or a topple.</summary>
        public string FellBy()
        {
            string at = " (the bike at " + transform.position.ToString("F1", CultureInfo.InvariantCulture) + ")";
            if (_toppled)
            {
                return "it toppled over" + at;
            }
            if (_hit == null)
            {
                return "no hit was seen" + at;   // the thing hit is gone, or the throw has no hit
            }
            Transform root = _hit.transform.root;
            bool drawn = false;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                if (renderer.enabled && !renderer.forceRenderingOff)
                {
                    drawn = true;
                    break;
                }
            }
            return "it hit " + _hit.name + " (layer " + LayerMask.LayerToName(_hit.gameObject.layer) + ", root " + root.name + ", "
                   + (drawn ? "drawn" : "not drawn") + ") at " + _hitPoint.ToString("F1", CultureInfo.InvariantCulture)
                   + ", " + _hitImpact.ToString("F1", CultureInfo.InvariantCulture) + " m/s along its normal, " + SinceHit().ToString("F2", CultureInfo.InvariantCulture) + " s ago" + at;
        }

        private static readonly Collider[] Around = new Collider[24];

        // A jump in upward speed no crash explains: what the bike touches now, for the next report to name the cause.
        private void LogLaunch(Vector3 velocity)
        {
            var near = new System.Text.StringBuilder();
            int count = Physics.OverlapSphereNonAlloc(transform.position, 1.5f, Around, ~0, QueryTriggerInteraction.Ignore);
            int named = 0;
            for (int i = 0; i < count; i++)
            {
                Collider c = Around[i];
                if (c.attachedRigidbody == _rigidbody || c.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (named++ < 8)
                {
                    near.Append(c.name).Append(" (layer ").Append(LayerMask.LayerToName(c.gameObject.layer)).Append(", root ").Append(c.transform.root.name).Append("); ");
                }
            }
            Logger?.Warn("Two-wheelers: the " + Def.Kind + " was thrown upwards in one step: velocity " + velocity.ToString("F1", CultureInfo.InvariantCulture)
                         + " (was " + _lastVelocity.ToString("F1", CultureInfo.InvariantCulture) + "), tilt "
                         + Vector3.Angle(transform.up, Vector3.up).ToString("F0", CultureInfo.InvariantCulture) + " degrees, last hit: " + FellBy()
                         + ", touching: " + (named > 0 ? near.ToString() : "nothing else") + ", frame box " + (_frame != null && _frame.enabled)
                         + ", bars box " + BarsState() + ", " + PushState() + ".");
        }

        // The bars box as it stands: on, waiting for a clear place (asked again four times a second), off, or none.
        private string BarsState()
        {
            return _bars == null ? "none" : _bars.enabled ? "on" : _barsGate.Waiting ? "waiting" : "off";
        }

        // The push-out speed the body runs at (the mod's cap while it holds the bike) and how far the body is from the transform (the transform trails it).
        private string PushState()
        {
            return _rigidbody == null ? "no rigidbody"
                : "push-out speed " + _rigidbody.maxDepenetrationVelocity.ToString("F1", CultureInfo.InvariantCulture) + " m/s ("
                  + (_pushOut.Kept ? "held by the mod" : "the game's own") + "), body "
                  + (_rigidbody.position - transform.position).magnitude.ToString("F3", CultureInfo.InvariantCulture) + " m from the transform";
        }

        // Forgets the last hit (on getting on): nothing hit before counts for this ride.
        private void ForgetHit()
        {
            _hitAt = float.NegativeInfinity;
            _hit = null;
            _toppled = false;
        }
    }
}
