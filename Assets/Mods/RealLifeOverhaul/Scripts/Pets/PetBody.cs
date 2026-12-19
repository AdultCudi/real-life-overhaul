using System;
using RealLifeOverhaul.Family;
using UnityEngine;
using UnityEngine.AI;

namespace RealLifeOverhaul.Pets
{
    /// <summary>What an animal's body is doing now.</summary>
    public enum PetMode : byte
    {
        Still = 0,     // standing, sitting or lying where it is
        Wander = 1,    // on its way to a place
        Follow = 2     // beside somebody on a lead, or at their heels
    }

    /// <summary>How an animal holds itself while it is not walking.</summary>
    public enum PetPose : byte
    {
        Stand = 0,
        Sit = 1,
        Lie = 2
    }

    /// <summary>
    /// One animal's body in the world: its parts (the prop library's meshes, the coat tinted) hung from the joints of <see cref="PetRig"/> and moved by code, no animation clip
    /// and no skeleton. A dog or the cat is a frame (body, collar, head, tail, four legs) that stands, sits and lies as the modelling script's previews pose it; the hamster is
    /// one piece; a bird is a body and two wings. A body exists only while the animal is near the player (at home with them, on a walk, in a shop's care, beside a city walker)
    /// and is made and let go by the director. COST: one Update a body while it stands, and there are at most a handful: a few local rotations from sines, a step along a route
    /// whose corners were read into a buffer when the goal was set, and the ground looked up five times a second while it follows somebody in the street. Nothing is allocated
    /// or searched in a frame.
    /// </summary>
    public sealed class PetBody : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("pets", "PetBody", typeof(PetBody));
        private static readonly int HotUpdate = HotSpots.Slot("Pets: PetBody.Update");

        private const float TurnRate = 300f;      // degrees a second
        private const float GroundEvery = 0.2f;   // seconds between looks at the ground under a following animal
        private const float Arrive = 0.22f;       // metres from a goal that is "there"
        private const float PoseRate = 3.2f;      // how fast it sits down or gets up, a second
        private const float LeadWidth = 0.012f;
        private const int LeadPieces = 3;

        private static NavMeshPath _path;
        private static Material _leadPaint;

        public PetRecord Pet;                     // null for a dog that is not the player's (a city walker's, another owner's, a customer's)
        public PetKindDef Def;
        public PetMode Mode;
        public PetPose Pose;                      // how it holds itself while still
        public int AgentType = NavMeshHelperIds.Npc;
        public int MoodTier = 2;
        public Transform Target;                  // whom a following animal keeps beside
        public Vector3 Side = new Vector3(0.7f, 0f, 0.5f);   // where beside them, in their own frame
        public Transform LeadFrom;                // where its lead is held, or null for none
        public Transform Look;                    // what its head turns to, or null
        public float Rest;                        // seconds it stays as it is before the director plans again
        public bool Sniffing;                     // nose down at something, and it does not come along until the lead is tight
        public bool Lively;                       // a skip in its step, wings beating
        public bool Gone;                         // let go by the director

        private readonly Vector3[] _route = new Vector3[24];
        private readonly Transform[] _legs = new Transform[4];
        private readonly Transform[] _wings = new Transform[2];
        private readonly Transform[] _lead = new Transform[LeadPieces];
        private int _corners, _corner;
        private Transform _pivot, _frame, _head, _eyes, _tail;
        private PetJoints _joints;
        private float _sitDegrees;
        private float _speed, _goalSpeed, _nextGround, _groundY, _time, _phase, _idle, _sit, _lie, _headYaw, _headPitch;
        private Vector3 _nudge;
        private bool _nudging, _built, _leadShown;

        public bool Built => _built;
        public float Speed => _speed;
        public bool Moving => _speed > 0.12f || _corner < _corners || _nudging;
        public bool Arrived => _corner >= _corners && !_nudging;

        /// <summary>Makes the parts from the prop library; false while it has not got them (the director asks again a second later).</summary>
        public bool Build(PetKindDef def, Color tint)
        {
            if (_built)
            {
                return true;
            }
            Def = def;
            _joints = PetRig.Of(def.Rig);
            Transform root = transform;
            if (_joints != null)
            {
                string prefix = "pet_" + def.Rig;
                if (!PropLibrary.Has(prefix + "_body") || !PropLibrary.Has(prefix + "_head") || !PropLibrary.Has(prefix + "_tail") || !PropLibrary.Has(prefix + "_leg"))
                {
                    return false;
                }
                Material coat = PropLibrary.Tinted(prefix + "_body", tint);
                if (coat == null)
                {
                    return false;
                }
                PetJoints j = _joints;
                _sitDegrees = PetRig.SitAngle(j) * Mathf.Rad2Deg;
                _pivot = new GameObject("pivot").transform;
                _pivot.SetParent(root, false);
                _pivot.localPosition = new Vector3(0f, j.Hip, j.LegBack);
                _frame = new GameObject("frame").transform;
                _frame.SetParent(_pivot, false);
                _frame.localPosition = new Vector3(0f, -j.Hip, -j.LegBack);
                Part(prefix + "_body", _frame, coat, Vector3.zero);
                if (PropLibrary.Has(prefix + "_collar"))
                {
                    Part(prefix + "_collar", _frame, null, Vector3.zero);
                }
                var neck = new Vector3(0f, j.NeckZ, j.NeckY);
                _head = Part(prefix + "_head", _frame, coat, neck);
                if (PropLibrary.Has(prefix + "_eyes"))
                {
                    _eyes = Part(prefix + "_eyes", _frame, null, neck);
                }
                _tail = Part(prefix + "_tail", _frame, coat, new Vector3(0f, j.TailZ, j.TailY));
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? -j.LegX : j.LegX;
                    _legs[i] = Part(prefix + "_leg", _frame, coat, new Vector3(x, j.Hip, i < 2 ? j.LegFront : j.LegBack));
                }
            }
            else
            {
                string id = "pet_" + def.Id;
                if (!PropLibrary.Has(id))
                {
                    return false;
                }
                PetWings wings = PetRig.Wings(def.Id);
                if (wings != null && !PropLibrary.Has(id + "_wing"))
                {
                    return false;
                }
                Part(id, root, def.Species == PetSpecies.Hamster ? PropLibrary.Tinted(id, tint) : null, Vector3.zero);
                if (wings != null)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float side = i == 0 ? -1f : 1f;
                        _wings[i] = Part(id + "_wing", root, null, new Vector3(side * wings.X, wings.Z, wings.Y));
                        _wings[i].localScale = new Vector3(side, 1f, 1f);
                    }
                }
            }
            _built = true;
            _groundY = root.position.y;
            return true;
        }

        private static Transform Part(string id, Transform parent, Material paint, Vector3 at)
        {
            if (!PropLibrary.TryGet(id, out Mesh mesh, out Material material) || mesh == null)
            {
                return Shapes.Piece(id, parent, Shapes.Cube, Shapes.Paint(Color.grey), at, Vector3.one * 0.05f);
            }
            return Shapes.Piece(id, parent, mesh, paint ?? material, at, Vector3.one);
        }

        /// <summary>Puts it on the floor at a place, facing a way, with nowhere to go.</summary>
        public void Place(Vector3 at, float yaw)
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            _corners = _corner = 0;
            _nudging = false;
            _speed = 0f;
            _groundY = at.y;
        }

        /// <summary>Sets off for a place on the navigation mesh by a route of its own; false when there is none (it stays as it was).</summary>
        public bool GoTo(Vector3 goal, float speed)
        {
            if (_path == null)
            {
                _path = new NavMeshPath();
            }
            var filter = new NavMeshQueryFilter { agentTypeID = AgentType, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit from, 1.5f, filter) || !NavMesh.SamplePosition(goal, out NavMeshHit to, 1.5f, filter)
                || !NavMesh.CalculatePath(from.position, to.position, filter, _path) || _path.status != NavMeshPathStatus.PathComplete)
            {
                return false;
            }
            _corners = _path.GetCornersNonAlloc(_route);
            _corner = _corners > 1 ? 1 : _corners;
            _goalSpeed = speed;
            _nudging = false;
            Mode = PetMode.Wander;
            Pose = PetPose.Stand;
            return _corners > 1;
        }

        /// <summary>A few steps straight to a place close by with no route asked (a hamster in its cage, a dog up to the hand that feeds it).</summary>
        public void Nudge(Vector3 goal, float speed)
        {
            _corners = _corner = 0;
            _nudge = goal;
            _nudging = true;
            _goalSpeed = speed;
            Mode = PetMode.Wander;
            Pose = PetPose.Stand;
        }

        /// <summary>Stops where it is and holds a pose for a while.</summary>
        public void Halt(float seconds, PetPose pose)
        {
            _corners = _corner = 0;
            _nudging = false;
            Rest = seconds;
            Pose = pose;
            Mode = PetMode.Still;
        }

        /// <summary>Goes beside somebody and stays there as they walk; the lead, if one is held, runs from <paramref name="leadFrom"/> to its collar.</summary>
        public void Heel(Transform target, Vector3 side, Transform leadFrom)
        {
            _corners = _corner = 0;
            _nudging = false;
            Target = target;
            Side = side;
            LeadFrom = leadFrom;
            Mode = target != null ? PetMode.Follow : PetMode.Still;
            Pose = PetPose.Stand;
        }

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
                if (!_built || Gone)
                {
                    return;
                }
                float dt = Time.deltaTime;
                _time += dt;
                Transform t = transform;
                if (Mode == PetMode.Follow && Target != null)
                {
                    Following(t, dt);
                }
                else if (_nudging)
                {
                    Nudging(t, dt);
                }
                else if (_corner < _corners)
                {
                    Walking(t, dt);
                }
                else
                {
                    _speed = Mathf.MoveTowards(_speed, 0f, 6f * dt);
                    if (Mode == PetMode.Wander)
                    {
                        Mode = PetMode.Still;
                    }
                }
                if (Rest > 0f)
                {
                    Rest -= dt;
                }
                _idle = _speed > 0.05f ? 0f : _idle + dt;
                Posing(t, dt);
                DrawLead();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void Walking(Transform t, float dt)
        {
            Vector3 goal = _route[_corner];
            Vector3 flat = goal - t.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < Arrive * Arrive)
            {
                _corner++;
                return;
            }
            Step(t, dt, flat, _goalSpeed, goal.y, false);
        }

        private void Nudging(Transform t, float dt)
        {
            Vector3 flat = _nudge - t.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0036f)
            {
                _nudging = false;
                Mode = PetMode.Still;
                return;
            }
            Step(t, dt, flat, _goalSpeed, _nudge.y, false);
        }

        private void Following(Transform t, float dt)
        {
            Vector3 want = Target.TransformPoint(Side);
            Vector3 flat = want - t.position;
            flat.y = 0f;
            float distance = flat.magnitude;
            if (Sniffing)
            {
                _speed = Mathf.MoveTowards(_speed, 0f, 6f * dt);
                Vector3 away = Target.position - t.position;
                if (away.x * away.x + away.z * away.z > 6.25f)
                {
                    Sniffing = false;   // the lead is tight: it comes
                }
                return;
            }
            if (distance < 0.3f)
            {
                _speed = Mathf.MoveTowards(_speed, 0f, 6f * dt);
                return;
            }
            if (distance > 12f)
            {
                t.position = want;   // left far behind (a door, a jump of the game's): it is beside them again
                _groundY = want.y;
                return;
            }
            float pace = Mathf.Clamp(distance * 1.9f, 0.6f, Def.Speed * 2.6f);
            Step(t, dt, flat, pace, Target.position.y, true);
        }

        // One step toward a flat direction at a pace: turned at a rate, and for a following animal the ground read now and then.
        private void Step(Transform t, float dt, Vector3 flat, float pace, float height, bool readGround)
        {
            Vector3 way = flat.normalized;
            t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(way, Vector3.up), TurnRate * dt);
            float along = Vector3.Dot(t.forward, way);
            _speed = Mathf.MoveTowards(_speed, Mathf.Max(0f, along) * pace, 8f * dt);
            Vector3 p = t.position + t.forward * (_speed * dt);
            if (readGround)
            {
                if (_time >= _nextGround)
                {
                    _nextGround = _time + GroundEvery;
                    var filter = new NavMeshQueryFilter { agentTypeID = AgentType, areaMask = NavMesh.AllAreas };
                    _groundY = NavMesh.SamplePosition(p, out NavMeshHit hit, 1.2f, filter) ? hit.position.y : height;
                }
                height = _groundY;
            }
            p.y = Mathf.MoveTowards(p.y, height, 2.5f * dt);
            t.position = p;
            _phase += _speed * dt / Mathf.Max(0.12f, (_joints != null ? _joints.Length : 0.2f) * 1.15f);
            if (_phase > 1f)
            {
                _phase -= 1f;
            }
        }

        private void Posing(Transform t, float dt)
        {
            if (_joints == null)
            {
                Small(t);
                return;
            }
            PetJoints j = _joints;
            bool still = _speed < 0.05f && _corner >= _corners && !_nudging;
            PetPose pose = !still ? PetPose.Stand : Mode == PetMode.Follow ? (_idle > 2.5f && !Sniffing ? PetPose.Sit : PetPose.Stand) : Pose;
            _sit = Mathf.MoveTowards(_sit, pose == PetPose.Sit ? 1f : 0f, PoseRate * dt);
            _lie = Mathf.MoveTowards(_lie, pose == PetPose.Lie ? 1f : 0f, PoseRate * dt);
            float up = 1f - Mathf.Max(_sit, _lie);
            // The frame: pitched about the hind hips to sit, let down on its belly to lie. (The modelling script's turn about x is the game's, the other way round.)
            float skip = Lively && !still ? Mathf.Abs(Mathf.Sin(_time * 9f)) * 0.03f * j.Hip / 0.35f : 0f;
            _pivot.localPosition = new Vector3(0f, j.Hip - (j.Hip - PetRig.Rump(j)) * _sit - (j.Belly - PetRig.BellyClear) * _lie + skip, j.LegBack);
            _pivot.localRotation = Quaternion.Euler(-_sitDegrees * _sit, 0f, 0f);
            float stride = Mathf.Clamp01(_speed / Mathf.Max(0.5f, Def.Speed * 1.6f)) * 0.55f;
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float swing = PetRig.Swing(_phase, i, stride) * Mathf.Rad2Deg * up;
                float folded = (front ? -_sitDegrees : PetRig.HindSit - _sitDegrees) * _sit + (front ? PetRig.FrontLie : PetRig.HindLie) * _lie;
                _legs[i].localRotation = Quaternion.Euler(-(swing + folded), 0f, 0f);
            }
            float wag = PetRig.Wag(_time, _lie > 0.5f ? Mathf.Min(1, MoodTier) : MoodTier) * Mathf.Rad2Deg;
            float laid = (j.TailFlat - _sitDegrees) * _sit + j.TailFlat * _lie;
            _tail.localRotation = Quaternion.Euler(-laid, wag, 0f);
            float yaw = 0f;
            if (Look != null && !Sniffing)
            {
                Vector3 local = t.InverseTransformPoint(Look.position);
                yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.1f, local.z)) * Mathf.Rad2Deg, -55f, 55f);
            }
            _headYaw = Mathf.MoveTowards(_headYaw, yaw, 170f * dt);
            float pitch = _sitDegrees * PetRig.HeadSitShare * _sit - PetRig.HeadLie * _lie + (Sniffing ? 30f : 0f) + (Lively && still ? Mathf.Sin(_time * 6f) * 5f : 0f);
            _headPitch = Mathf.MoveTowards(_headPitch, pitch, 120f * dt);
            Quaternion head = Quaternion.Euler(_headPitch, _headYaw, 0f);
            _head.localRotation = head;
            if (_eyes != null)
            {
                _eyes.localRotation = head;
            }
        }

        // The hamster and the birds: a wing's beat, a little bob. (A wing's turn about the modelling script's y is the game's z, the other way round.)
        private void Small(Transform t)
        {
            if (_wings[0] == null)
            {
                return;
            }
            float flap = Lively ? Mathf.Abs(Mathf.Sin(_time * 19f)) * 52f : Mathf.Max(0f, Mathf.Sin(_time * 0.7f + t.position.x) - 0.96f) * 600f;
            float open = 5.7f + flap;
            _wings[0].localRotation = Quaternion.Euler(0f, 0f, -open);
            _wings[1].localRotation = Quaternion.Euler(0f, 0f, open);
        }

        // The lead: three thin pieces along a sagging line from the hand to the collar, put right each frame while it is held.
        private void DrawLead()
        {
            bool wanted = LeadFrom != null && _head != null;
            if (!wanted)
            {
                if (_leadShown)
                {
                    _leadShown = false;
                    for (int i = 0; i < LeadPieces; i++)
                    {
                        if (_lead[i] != null)
                        {
                            _lead[i].gameObject.SetActive(false);
                        }
                    }
                }
                return;
            }
            if (_lead[0] == null)
            {
                if (_leadPaint == null)
                {
                    _leadPaint = Shapes.Paint(new Color(0.72f, 0.14f, 0.12f));
                }
                for (int i = 0; i < LeadPieces; i++)
                {
                    _lead[i] = Shapes.Piece("lead", transform, Shapes.Cube, _leadPaint, Vector3.zero, new Vector3(LeadWidth, LeadWidth, 0.3f));
                }
                _leadShown = true;
            }
            else if (!_leadShown)
            {
                _leadShown = true;
                for (int i = 0; i < LeadPieces; i++)
                {
                    _lead[i].gameObject.SetActive(true);
                }
            }
            Vector3 a = LeadFrom.position;
            Vector3 b = _head.position - _frame.up * (_joints.NeckZ * 0.1f);
            float reach = Vector3.Distance(a, b);
            float sag = Mathf.Clamp((1.9f - reach) * 0.22f, 0f, 0.3f);
            Vector3 last = a;
            for (int i = 0; i < LeadPieces; i++)
            {
                float s = (i + 1f) / LeadPieces;
                Vector3 next = Vector3.Lerp(a, b, s);
                next.y -= sag * 4f * s * (1f - s);
                Vector3 d = next - last;
                float length = d.magnitude;
                if (length > 0.005f)
                {
                    _lead[i].SetPositionAndRotation((last + next) * 0.5f, Quaternion.LookRotation(d / length, Vector3.up));
                    _lead[i].localScale = new Vector3(LeadWidth, LeadWidth, length);
                }
                last = next;
            }
        }

        private void OnDestroy()
        {
            Gone = true;
        }
    }
}
