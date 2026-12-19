using System;
using UnityEngine;
using UnityEngine.AI;

namespace RealLifeOverhaul.Pets
{
    /// <summary>What an animal's body is doing now.</summary>
    public enum PetMode : byte
    {
        Still = 0,     // standing, sitting or lying where it is
        Wander = 1,    // on its way between the home's spots
        Follow = 2     // beside somebody on a lead, or at their heels
    }

    /// <summary>
    /// One animal's body in the world: its parts (the prop library's meshes, tinted for fur) hung from the joints of <see cref="PetRig"/> and moved by code, no animation clip. It exists only
    /// while the animal is near the player (at home in the same building, on a walk, or beside a city walker) and is made and let go by the director; a body is a handful of renderers, the
    /// legs swing about the hip from one sine, the tail wags and the head turns. Nothing is allocated or searched in a frame: the route's corners are read into one buffer when a goal is
    /// set, and the ground is looked up at most five times a second.
    /// </summary>
    public sealed class PetBody : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("pets", "PetBody", typeof(PetBody));
        private static readonly int HotUpdate = HotSpots.Slot("Pets: PetBody.Update");

        private const float TurnRate = 280f;    // degrees a second
        private const float GroundEvery = 0.2f; // seconds between looks at the ground under it
        private const float Arrive = 0.25f;     // metres from a goal that is "there"

        private static NavMeshPath _path;
        private static Material _leadPaint;

        public PetRecord Pet;                    // null for a city walker's dog
        public PetKindDef Def;
        public PetMode Mode;
        public int AgentType = NavMeshHelperIds.Npc;
        public int MoodTier = 2;
        public Transform Target;                 // what a following animal keeps beside
        public Transform LeadFrom;               // where its lead is held, or null
        public Vector3 Side = new Vector3(0.75f, 0f, 0.55f);   // from the target, in the target's frame
        public Transform Look;                   // what its head turns to, or null
        public float Rest;                       // seconds it stays where it is before it plans again
        public bool Lying;
        public bool Sniffing;
        public bool Playing;                     // wings out, a skip in the step
        public bool Gone;                        // the director lets it go
        public float Speed => _speed;
        public bool Moving => _speed > 0.15f;
        public bool Arrived => _corner >= _corners;

        private readonly Vector3[] _route = new Vector3[24];
        private int _corners, _corner;
        private Transform _head, _tail, _lead;
        private readonly Transform[] _legs = new Transform[4];
        private readonly Transform[] _wings = new Transform[2];
        private PetJoints _joints;
        private Vector3 _last;
        private float _speed, _goalSpeed, _nextGround, _legAngle, _headYaw, _time;
        private bool _built;

        public bool Built => _built;

        /// <summary>Makes the parts from the prop library; false while it has not got them (asked again a second later).</summary>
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
                if (def.Species == PetSpecies.Cat)
                {
                    prefix = "pet_cat";
                }
                if (!Has(prefix + "_body") || !Has(prefix + "_head") || !Has(prefix + "_tail") || !Has(prefix + "_leg"))
                {
                    return false;
                }
                Material fur = PropLibrary.Tinted(prefix + "_body", tint);
                if (fur == null)
                {
                    return false;
                }
                Part(prefix + "_body", root, fur, Vector3.zero);
                _head = Part(prefix + "_head", root, fur, new Vector3(0f, _joints.NeckZ, _joints.NeckY));
                _tail = Part(prefix + "_tail", root, fur, new Vector3(0f, _joints.TailZ, _joints.TailY));
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? -_joints.LegX : _joints.LegX;
                    float z = i < 2 ? _joints.LegFront : _joints.LegBack;
                    _legs[i] = Part(prefix + "_leg", root, fur, new Vector3(x, _joints.Hip, z));
                }
            }
            else
            {
                string id = "pet_" + def.Id;
                if (!Has(id))
                {
                    return false;
                }
                Part(id, root, null, Vector3.zero);
                if (def.Species == PetSpecies.Bird)
                {
                    float up = def.Id == "parrot" ? 0.32f : 0.18f;
                    float side = def.Id == "parrot" ? 0.077f : 0.044f;
                    if (!Has(id + "_wing"))
                    {
                        return false;
                    }
                    _wings[0] = Part(id + "_wing", root, null, new Vector3(-side, up, 0f));
                    _wings[1] = Part(id + "_wing", root, null, new Vector3(side, up, 0f));
                    _wings[0].localScale = new Vector3(-1f, 1f, 1f);
                }
            }
            _built = true;
            _last = root.position;
            return true;
        }

        private static bool Has(string id) => PropLibrary.Has(id);

        private static Transform Part(string id, Transform parent, Material paint, Vector3 at)
        {
            if (!PropLibrary.TryGet(id, out Mesh mesh, out Material material) || mesh == null)
            {
                return Shapes.Piece(id, parent, Shapes.Cube, Shapes.Paint(Color.grey), at, Vector3.one * 0.05f);
            }
            return Shapes.Piece(id, parent, mesh, paint ?? material, at, Vector3.one);
        }

        /// <summary>Puts it on the floor at a place, facing a way.</summary>
        public void Place(Vector3 at, float yaw)
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            _last = at;
            _corners = _corner = 0;
            _speed = 0f;
        }

        /// <summary>Sets off for a place on the navigation mesh by a route of its own; false when there is none (it stays).</summary>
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
            _corner = _corners > 1 ? 1 : 0;
            _goalSpeed = speed;
            Mode = PetMode.Wander;
            Lying = false;
            return _corners > 0;
        }

        /// <summary>Stops where it is and rests (sits, or lies down).</summary>
        public void Halt(float seconds, bool lie)
        {
            _corners = _corner = 0;
            Rest = seconds;
            Lying = lie;
            Mode = PetMode.Still;
        }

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
                else if (_corner < _corners)
                {
                    Walking(t, dt);
                }
                else
                {
                    _speed = Mathf.MoveTowards(_speed, 0f, 6f * dt);
                    Rest -= dt;
                }
                Pose(t, dt);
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
            Step(t, dt, flat, _goalSpeed, goal.y);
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
                Vector3 toTarget = Target.position - t.position;
                if (toTarget.x * toTarget.x + toTarget.z * toTarget.z > 6.25f)
                {
                    Sniffing = false;   // the lead is tight: it comes
                }
                return;
            }
            if (distance < 0.35f)
            {
                _speed = Mathf.MoveTowards(_speed, 0f, 6f * dt);
                return;
            }
            float pace = Mathf.Clamp(distance * 1.8f, 0.6f, Def.Speed * 2.4f);
            Step(t, dt, flat, pace, Mathf.Max(Target.position.y - 0.05f, t.position.y - 1f));
        }

        // One step toward a flat direction at a pace: turned at a rate, ground read now and then.
        private void Step(Transform t, float dt, Vector3 flat, float pace, float height)
        {
            Quaternion face = Quaternion.LookRotation(flat.normalized, Vector3.up);
            t.rotation = Quaternion.RotateTowards(t.rotation, face, TurnRate * dt);
            float along = Vector3.Dot(t.forward, flat.normalized);
            float speed = Mathf.Max(0f, along) * pace;
            _speed = Mathf.MoveTowards(_speed, speed, 8f * dt);
            Vector3 p = t.position + t.forward * (_speed * dt);
            if (_time >= _nextGround)
            {
                _nextGround = _time + GroundEvery;
                var filter = new NavMeshQueryFilter { agentTypeID = AgentType, areaMask = NavMesh.AllAreas };
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, 1.2f, filter))
                {
                    height = hit.position.y;
                }
                p.y = height;
            }
            else
            {
                p.y = Mathf.MoveTowards(p.y, height, 2f * dt);
            }
            t.position = p;
        }

        private void Pose(Transform t, float dt)
        {
            float stride = Mathf.Clamp(_speed / Mathf.Max(0.5f, Def.Speed * 2f), 0f, 1f) * 0.75f;
            if (_joints != null)
            {
                float rest = Lying ? 1.35f : 0f;
                for (int i = 0; i < 4; i++)
                {
                    float angle = Lying ? rest * (i < 2 ? -1f : 1f) : PetRig.Swing(_time, _speed, i, stride);
                    _legs[i].localRotation = Quaternion.Euler(angle * Mathf.Rad2Deg, 0f, 0f);
                    _legs[i].localPosition = new Vector3(_legs[i].localPosition.x, Lying ? _joints.Hip * 0.45f : _joints.Hip, _legs[i].localPosition.z);
                }
                _tail.localRotation = Quaternion.Euler(0f, PetRig.Wag(_time, Lying ? 1 : MoodTier) * Mathf.Rad2Deg, Lying ? 10f : 0f);
                float yaw = 0f;
                float pitch = Sniffing ? 28f : 0f;
                if (Look != null && !Sniffing)
                {
                    Vector3 local = t.InverseTransformPoint(Look.position);
                    yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.1f, local.z)) * Mathf.Rad2Deg, -50f, 50f);
                }
                _headYaw = Mathf.MoveTowards(_headYaw, yaw, 160f * dt);
                _head.localRotation = Quaternion.Euler(pitch + (Lying ? 14f : 0f), _headYaw, 0f);
                Vector3 hp = _head.localPosition;
                hp.y = (Lying ? _joints.NeckZ * 0.62f : _joints.NeckZ) + (Playing ? Mathf.Abs(Mathf.Sin(_time * 7f)) * 0.04f : 0f);
                _head.localPosition = hp;
            }
            else if (_wings[0] != null)
            {
                float flap = Playing ? Mathf.Sin(_time * 24f) * 0.9f : 0f;
                _wings[0].localRotation = Quaternion.Euler(0f, 0f, -flap * Mathf.Rad2Deg - 8f);
                _wings[1].localRotation = Quaternion.Euler(0f, 0f, flap * Mathf.Rad2Deg + 8f);
                if (Playing)
                {
                    t.localPosition += Vector3.up * (Mathf.Abs(Mathf.Sin(_time * 9f)) * 0.0f);
                }
            }
            DrawLead();
        }

        // The lead: one thin piece from the hand's grip to the collar, put right each frame while it is held.
        private void DrawLead()
        {
            if (LeadFrom == null || _head == null)
            {
                if (_lead != null && _lead.gameObject.activeSelf)
                {
                    _lead.gameObject.SetActive(false);
                }
                return;
            }
            if (_lead == null)
            {
                if (_leadPaint == null)
                {
                    _leadPaint = Shapes.Paint(new Color(0.78f, 0.12f, 0.12f));
                }
                _lead = Shapes.Piece("lead", null, Shapes.Cube, _leadPaint, Vector3.zero, new Vector3(0.012f, 0.012f, 1f));
                _lead.SetParent(transform, false);
            }
            if (!_lead.gameObject.activeSelf)
            {
                _lead.gameObject.SetActive(true);
            }
            Vector3 a = LeadFrom.position;
            Vector3 b = _head.position - transform.forward * 0.03f;
            Vector3 d = b - a;
            float length = d.magnitude;
            if (length < 0.02f)
            {
                return;
            }
            _lead.SetPositionAndRotation((a + b) * 0.5f, Quaternion.LookRotation(d / length, Vector3.up));
            _lead.localScale = new Vector3(0.012f, 0.012f, length);
        }

        private void OnDestroy()
        {
            Gone = true;
        }
    }
}
