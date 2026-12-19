using System;
using RealLifeOverhaul.Family;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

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
    /// One animal's body in the world: its model's one skin (the prop library's mesh and atlas) over the bones of <see cref="PetRig"/>, which are turned by code, with no animation
    /// clip. It stands, sits, lies, walks, eats and looks about as the modelling script's previews pose it. A body exists only while the animal is near the player (at home with
    /// them, on a walk, in a shop's care, beside a city walker) and is made and let go by the director, which never has more than four out in the street. COST: one Update a body
    /// while it stands: a step along a route whose corners were read into a buffer when the goal was set, the floor under it looked up five times a second while it walks in the
    /// home or the street (one ray), and some twenty turns written to its bones, only while the skin is drawn: out of view the engine leaves the skin alone (updateWhenOffscreen
    /// is off) and so does this, and beyond <see cref="SeenWithin"/> of the player it is not drawn, its bones rest and no floor is looked up: only its place goes on, a few sums.
    /// Nothing is allocated or searched in a frame.
    /// </summary>
    public sealed class PetBody : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("pets", "PetBody", typeof(PetBody));
        private static readonly int HotUpdate = HotSpots.Slot("Pets: PetBody.Update");

        private const float TurnRate = 300f;      // degrees a second
        private const float GroundEvery = 0.2f;   // seconds between looks at the floor under an animal on its way
        private const float Arrive = 0.22f;       // metres from a corner of its way that is "there"
        private const float Near = 0.05f;         // ...and from the way's end, which it comes to at a walk
        private const float SpotTurn = 170f;      // degrees a second, turning on the spot
        private const float FloorApart = 0.8f;    // metres between the height asked for and the floor found there: more is another storey's
        private const float WheelPace = 0.45f;    // metres a second a hamster runs in its wheel
        private const float PoseRate = 3.2f;      // how fast it sits down or gets up, a second
        private const float BandEvery = 0.5f;     // seconds between looks at how far off the player is
        private const float HeadMost = 0.96f;     // how far the head turns to somebody, radians
        private const float LeadWidth = 0.012f;
        private const int LeadPieces = 3;

        /// <summary>Metres from the player beyond which an animal is not drawn: the game's own first band.</summary>
        public const float SeenWithin = CullRules.NearBand;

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
        public float Rest;                        // seconds it stays as it is before the director plans again
        public bool Sniffing;                     // nose down at something, and it does not come along until the lead is tight
        public bool AtBowl;                       // ...the nose in its bowl, not at the ground
        public bool Running;                      // on the spot: the hamster in its wheel
        public bool Lively;                       // a skip in its step, wings beating
        public bool Gone;                         // let go by the director

        private readonly Vector3[] _route = new Vector3[24];
        private readonly Transform[] _lead = new Transform[LeadPieces];
        private int _corners, _corner;
        private PetRigDef _rig;
        private SkinnedMeshRenderer _skin;        // null: the plain shape of an installation without the models
        private Transform[] _bones;               // in the order of PetRig.Names
        private float[] _turns;                   // each bone's turn, written anew for every drawn frame
        private Transform _look;
        private float _lookHigh;
        private Vector3 _collar;                  // where the lead is fastened, in the neck's frame
        private float _speed, _goalSpeed, _nextGround, _groundY, _time, _phase, _idle, _nextBand;
        private float _sit, _lie, _going, _down, _glad, _headYaw, _headPitch;   // the pose's shares and the head's turn, each moved at its own rate
        private float _dip = 1f;                  // how far down "down" is: to the ground, or into a bowl
        private Vector3 _nudge, _bed;
        private float _face, _bedReach, _bedLift;
        private bool _nudging, _facing, _built, _leadShown, _far, _posed;

        public bool Built => _built;
        public float Speed => _speed;
        public bool Moving => _speed > 0.12f || _corner < _corners || _nudging;
        public bool Arrived => _corner >= _corners && !_nudging;

        /// <summary>What its head turns to, or null: somebody's face, or another animal's.</summary>
        public Transform Look
        {
            get => _look;
            set
            {
                if (!ReferenceEquals(_look, value))
                {
                    _look = value;
                    _lookHigh = value == null ? 0f : value.TryGetComponent(out PetBody other) && other.Def != null ? other.Def.Size : 1.5f;
                }
            }
        }

        /// <summary>
        /// Makes it from its model, or as a plain shape where the models are not installed, so that it can still be cared for; false while the library is still reading (the
        /// director asks again a second later).
        /// </summary>
        public bool Build(PetKindDef def)
        {
            if (_built)
            {
                return true;
            }
            Def = def;
            _rig = PetRig.Of(def.Rig);
            if (_rig == null || !PropLibrary.Settled)
            {
                return false;
            }
            if (PropLibrary.Has(def.Model) && PropLibrary.TryGet(def.Model, out Mesh mesh, out Material coat) && mesh != null && mesh.bindposes.Length == PetRig.Names(_rig).Length)
            {
                Skin(mesh, coat);
            }
            else if (!Plain(def))
            {
                return false;
            }
            _built = true;
            _groundY = transform.position.y;
            return true;
        }

        // The bones, each unturned at its joint as the model's bind poses want them, and the one skin over them.
        private void Skin(Mesh mesh, Material coat)
        {
            string[] names = PetRig.Names(_rig);
            _bones = new Transform[names.Length];
            _turns = new float[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int parent = PetRig.Parent(_rig, i);
                Transform bone = new GameObject(names[i]).transform;
                bone.SetParent(parent >= 0 ? _bones[parent] : transform, false);
                bone.localPosition = parent >= 0 ? Joint(i) - Joint(parent) : Joint(i);
                _bones[i] = bone;
            }
            if (_rig.Bones == PetBones.FourLegs)
            {
                // Behind the nape: half way up the neck, and out from its middle by nearly half its length, where the collar lies.
                float ahead = _rig.Head[0] - _rig.Neck[0], up = _rig.Head[1] - _rig.Neck[1];
                _collar = new Vector3(0f, up * 0.5f + ahead * 0.45f, ahead * 0.5f - up * 0.45f);
            }
            var holder = new GameObject("skin");
            holder.transform.SetParent(transform, false);
            _skin = holder.AddComponent<SkinnedMeshRenderer>();
            _skin.sharedMesh = mesh;
            _skin.sharedMaterial = coat;
            _skin.bones = _bones;
            _skin.rootBone = _bones[PetRig.Body];
            Bounds at = mesh.bounds;
            float reach = Mathf.Max(at.size.x, Mathf.Max(at.size.y, at.size.z)) * 1.5f;   // room for every pose, so the engine need not measure it
            _skin.localBounds = new Bounds(at.center - Joint(PetRig.Body), Vector3.one * reach);
            _skin.updateWhenOffscreen = false;
            _skin.quality = SkinQuality.Bone4;
            _skin.skinnedMotionVectors = false;
            _skin.shadowCastingMode = ShadowCastingMode.On;
            _skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // A bone's joint at rest, from the modelling script's axes (z up) into the game's (y up).
        private Vector3 Joint(int bone)
        {
            PetRig.Joint(_rig, bone, out float x, out float y, out float z);
            return new Vector3(x, z, y);
        }

        // Two pieces in the coat's colour; false while the game's shader is not there.
        private bool Plain(PetKindDef def)
        {
            Material paint = Shapes.Paint(new Color(((def.Plain >> 16) & 255) / 255f, ((def.Plain >> 8) & 255) / 255f, (def.Plain & 255) / 255f, 1f));
            if (paint == null)
            {
                return false;
            }
            float size = def.Size;
            Shapes.Piece("pet body", transform, Shapes.Cube, paint, new Vector3(0f, size * 0.6f, 0f), new Vector3(size * 0.36f, size * 0.44f, size * 1.1f));
            Shapes.Piece("pet head", transform, Shapes.Cube, paint, new Vector3(0f, size * 0.98f, size * 0.62f), new Vector3(size * 0.30f, size * 0.30f, size * 0.42f));
            return true;
        }

        /// <summary>A point put on the floor itself: the navigation mesh lies a little over it, which would show under a cat's paws. One ray.</summary>
        public static Vector3 FloorAt(Vector3 at)
        {
            if (CitySpots.Ground(at, out float height) && Mathf.Abs(height - at.y) < FloorApart)
            {
                at.y = height;
            }
            return at;
        }

        /// <summary>Puts it on the floor at a place, facing a way, with nowhere to go.</summary>
        public void Place(Vector3 at, float yaw)
        {
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            NowhereToGo();
            _speed = 0f;
            _groundY = at.y;
            _nextGround = 0f;
            _posed = false;
        }

        private void NowhereToGo()
        {
            _corners = _corner = 0;
            _nudging = _facing = Running = false;
        }

        /// <summary>The cushion it sleeps on, which it steps up onto and does not walk through: its middle on the floor, how far out it reaches and how high its top is.</summary>
        public void Cushion(Vector3 middle, float reach, float height)
        {
            _bed = middle;
            _bedReach = reach;
            _bedLift = height;
        }

        private float OnCushion(Vector3 p)
        {
            if (_bedLift <= 0f)
            {
                return 0f;
            }
            float dx = p.x - _bed.x, dz = p.z - _bed.z, ends = _bedReach + _rig.Length * 0.25f;   // its front paws are ahead of its middle
            return _bedLift * Mathf.Clamp01((ends - Mathf.Sqrt(dx * dx + dz * dz)) / (ends * 0.6f));
        }

        /// <summary>Turns on the spot to face a way, its paws stepping, before it holds its pose.</summary>
        public void Face(float yaw)
        {
            _face = yaw;
            _facing = true;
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
            NowhereToGo();
            _corners = _path.GetCornersNonAlloc(_route);
            _corner = _corners > 1 ? 1 : _corners;
            _goalSpeed = speed;
            Mode = PetMode.Wander;
            Pose = PetPose.Stand;
            return _corners > 1;
        }

        /// <summary>A few steps straight to a place close by, at its own height, with no route asked (a hamster in its cage).</summary>
        public void Nudge(Vector3 goal, float speed)
        {
            NowhereToGo();
            _nudge = goal;
            _nudging = true;
            _goalSpeed = speed;
            Mode = PetMode.Wander;
            Pose = PetPose.Stand;
        }

        /// <summary>Stops where it is and holds a pose for a while.</summary>
        public void Halt(float seconds, PetPose pose)
        {
            NowhereToGo();
            Rest = seconds;
            Pose = pose;
            Mode = PetMode.Still;
        }

        /// <summary>Goes beside somebody and stays there as they walk; the lead, if one is held, runs from <paramref name="leadFrom"/> to its collar.</summary>
        public void Heel(Transform target, Vector3 side, Transform leadFrom)
        {
            NowhereToGo();
            AtBowl = false;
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
                    if (_facing)
                    {
                        Turning(t, dt);
                    }
                    else if (Running)
                    {
                        Stride(WheelPace * dt, WheelPace);
                    }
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
                Band(t);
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
            float left = flat.sqrMagnitude;
            bool last = _corner == _corners - 1;
            if (left < Near * Near || (left < Arrive * Arrive && (!last || Vector3.Dot(t.forward, flat) <= 0f)))
            {
                _corner++;
                return;
            }
            Step(t, dt, flat, last ? Mathf.Min(_goalSpeed, 0.3f + Mathf.Sqrt(left) * 3f) : _goalSpeed, goal.y, true);
        }

        private void Turning(Transform t, float dt)
        {
            float yaw = t.eulerAngles.y, left = Mathf.DeltaAngle(yaw, _face), most = SpotTurn * dt;
            _facing = Mathf.Abs(left) > most;
            t.rotation = Quaternion.Euler(0f, _facing ? yaw + Mathf.Sign(left) * most : _face, 0f);
            Stride(_rig.Length * 0.7f * dt, 0f);
        }

        // On in its stride by as far as the paws carry it: they do not slide.
        private void Stride(float metres, float speed)
        {
            _phase += metres / PetRig.Cycle(_rig, speed);
            if (_phase > 1f)
            {
                _phase -= 1f;
            }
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

        // One step toward a flat direction at a pace: turned at a rate, and the ground under it read now and then (not in a cage, whose floor is the goal's height).
        private void Step(Transform t, float dt, Vector3 flat, float pace, float height, bool readGround)
        {
            Vector3 way = flat.normalized;
            t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(way, Vector3.up), TurnRate * dt);
            float along = Vector3.Dot(t.forward, way);
            _speed = Mathf.MoveTowards(_speed, Mathf.Max(0f, along) * pace, 8f * dt);
            Vector3 p = t.position + t.forward * (_speed * dt);
            if (readGround)
            {
                if (_far)
                {
                    _groundY = height;   // not drawn: as high as its way goes, with no look at the floor
                }
                else if (_time >= _nextGround)
                {
                    _nextGround = _time + GroundEvery;
                    _groundY = FloorAt(new Vector3(p.x, height, p.z)).y;
                }
                height = _groundY + OnCushion(p);
            }
            p.y = Mathf.MoveTowards(p.y, height, 2.5f * dt);
            t.position = p;
            Stride(_speed * dt, _speed);
        }

        // Far from the player it is not drawn and its bones rest. Looked at twice a second.
        private void Band(Transform t)
        {
            if (_time < _nextBand || _skin == null)
            {
                return;
            }
            _nextBand = _time + BandEvery;
            Transform player = PetGame.PlayerBody;
            bool far = player != null && (player.position - t.position).sqrMagnitude > SeenWithin * SeenWithin;
            if (far != _far)
            {
                _far = far;
                _skin.forceRenderingOff = far;
                _posed = false;
            }
        }

        // How it holds itself: the shares go on whether it is seen or not, the bones are turned only while it is drawn (and once when it is put somewhere).
        private void Posing(Transform t, float dt)
        {
            bool still = _speed < 0.05f && _corner >= _corners && !_nudging && !_facing;
            PetPose pose = !still || Sniffing ? PetPose.Stand : Mode == PetMode.Follow ? (_idle > 2.5f ? PetPose.Sit : PetPose.Stand) : Pose;
            _sit = Mathf.MoveTowards(_sit, pose == PetPose.Sit ? 1f : 0f, PoseRate * dt);
            _lie = Mathf.MoveTowards(_lie, pose == PetPose.Lie ? 1f : 0f, PoseRate * dt);
            _going = Mathf.MoveTowards(_going, _speed > 0.08f || Running ? 1f : _facing ? 0.45f : 0f, 5f * dt);
            _down = Mathf.MoveTowards(_down, Sniffing && still ? 1f : 0f, 2.4f * dt);
            if (_down <= 0.05f)
            {
                _dip = AtBowl && _rig.Eat != null ? _rig.Eat[0] : 1f;   // settled before the head goes down
            }
            _glad = Mathf.MoveTowards(_glad, Lively ? 1f : _going * MoodTier * 0.25f, 2f * dt);
            bool bird = _rig.Bones == PetBones.Bird;
            float yaw = 0f, pitch = 0f;
            if (_look != null && !Sniffing)
            {
                Vector3 local = t.InverseTransformPoint(_look.position);
                yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(0.1f, local.z)), -HeadMost, HeadMost);
                pitch = Mathf.Clamp(Mathf.Atan2(local.y + _lookHigh - Def.Size, Mathf.Max(0.4f, Mathf.Sqrt(local.x * local.x + local.z * local.z))), -0.2f, 0.55f);
            }
            else if (bird)
            {
                yaw = Mathf.Round(Mathf.Sin(_time * 0.9f + t.position.x) * 1.4f + Mathf.Sin(_time * 0.37f) * 1.2f) * 0.35f;   // a bird looks about in jerks
            }
            _headYaw = Mathf.MoveTowards(_headYaw, yaw, (bird ? 8f : 3f) * dt);
            _headPitch = Mathf.MoveTowards(_headPitch, pitch, 2f * dt);
            if (_skin == null || _far || (_posed && !_skin.isVisible))
            {
                return;
            }
            _posed = true;
            if (_rig.Bones == PetBones.FourLegs)
            {
                FourLegs(still);
            }
            else if (bird)
            {
                Bird(t);
            }
            else
            {
                Hamster();
            }
        }

        private void FourLegs(bool still)
        {
            PetRig.Solve(_rig, Ease(_sit), Ease(_lie), _phase, _going, _speed, Ease(_down) * _dip, _glad, _turns, out float y, out float z);
            float skip = Lively && !still ? Mathf.Abs(Mathf.Sin(_phase * 2f * Mathf.PI)) * _rig.Lift * 0.35f * _going : 0f;
            // It breathes, nods at its bowl, and lifts its nose when it is glad of somebody.
            float nod = Mathf.Sin(_time * 1.7f) * 0.014f + Mathf.Sin(_time * 7f) * 0.05f * _down + (Lively && still ? Mathf.Sin(_time * 6f) * 0.08f : 0f) + _headPitch;
            float wag = PetRig.Wag(_time, _lie > 0.5f ? Mathf.Min(1, MoodTier) : MoodTier, Def.Species == PetSpecies.Dog);
            Transform body = _bones[PetRig.Body];
            body.localPosition = new Vector3(0f, z + skip, y);
            body.localRotation = Turn(_turns[PetRig.Body]);
            _bones[PetRig.Neck].localRotation = Turn(_turns[PetRig.Neck] + nod * 0.4f, _headYaw * PetRig.NeckYaw);
            _bones[PetRig.Head].localRotation = Turn(_turns[PetRig.Head] + nod * 0.6f, _headYaw * (1f - PetRig.NeckYaw));
            _bones[PetRig.Tail].localRotation = Turn(_turns[PetRig.Tail], wag);
            _bones[PetRig.Tail2].localRotation = Turn(_turns[PetRig.Tail2], wag * PetRig.Tail2Wag);
            for (int i = PetRig.Legs; i < _bones.Length; i++)
            {
                _bones[i].localRotation = Turn(_turns[i]);
            }
        }

        private void Hamster()
        {
            PetRig.Scurry(_rig, _phase, _going, out float rock, out float rise);
            var up = new Vector3(0f, rise, 0f);
            _bones[PetRig.Body].localPosition = Joint(PetRig.Body) + up;
            _bones[PetRig.Body].localRotation = Turn(rock);
            float nibble = Mathf.Sin(_time * 11f) * (Lively || Sniffing ? 0.06f : 0.015f);
            _bones[PetRig.SmallHead].localRotation = Turn(nibble - _down * _rig.Nod[0], _headYaw);
            for (int i = 0; i < 4; i++)
            {
                _bones[PetRig.Feet + i].localPosition = Joint(PetRig.Feet + i) + up;
                _bones[PetRig.Feet + i].localRotation = Turn(PetRig.Foot(i, _phase, _going));
            }
        }

        private void Bird(Transform t)
        {
            // Beating while it is lively; else now and then a stretch, each bird in its own time.
            float open = Lively ? Mathf.Abs(Mathf.Sin(_time * 19f)) * 0.75f : Mathf.Clamp((Mathf.Sin(_time * 0.7f + t.position.x) - 0.96f) * 9f, 0f, 0.35f);
            float half = open * _rig.Open * 0.5f, sin = Mathf.Sin(half), cos = Mathf.Cos(half);
            _bones[PetRig.WingLeft].localRotation = new Quaternion(0f, 0f, -sin, cos);
            _bones[PetRig.WingRight].localRotation = new Quaternion(0f, 0f, sin, cos);
            _bones[PetRig.BirdTail].localRotation = Turn(-open * 0.25f);
            _bones[PetRig.SmallHead].localRotation = Turn(Mathf.Sin(_time * 5f) * 0.03f - Mathf.Abs(Mathf.Sin(_time * 4f)) * _down * _rig.Nod[0], _headYaw);
        }

        private static float Ease(float share) => share * share * (3f - 2f * share);

        // A bone's turn about x in the modelling script's sense (positive lifts the front), then about the upright: the game's axes turn the other way round about x.
        private static Quaternion Turn(float x, float yaw = 0f)
        {
            float sx = -Mathf.Sin(x * 0.5f), cx = Mathf.Cos(x * 0.5f);
            if (yaw == 0f)
            {
                return new Quaternion(sx, 0f, 0f, cx);
            }
            float sy = Mathf.Sin(yaw * 0.5f), cy = Mathf.Cos(yaw * 0.5f);
            return new Quaternion(cy * sx, sy * cx, -sy * sx, cy * cx);
        }

        // The lead: three thin pieces along a sagging line from the hand to the collar, put right each frame while it is held.
        private void DrawLead()
        {
            bool wanted = LeadFrom != null && !_far;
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
            Vector3 b = _bones != null ? _bones[PetRig.Neck].TransformPoint(_collar) : transform.TransformPoint(new Vector3(0f, Def.Size * 0.95f, Def.Size * 0.4f));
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

        private void OnEnable()
        {
            _posed = false;   // a city dog taken from the pool again: posed before it is first seen
            _nextBand = 0f;
        }

        private void OnDestroy()
        {
            Gone = true;
        }
    }
}
