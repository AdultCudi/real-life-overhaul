using System;

namespace RealLifeOverhaul.Pets
{
    /// <summary>Which bones an animal has: a trunk with four legs of four pieces, a hamster's six, or a bird's five.</summary>
    public enum PetBones : byte
    {
        FourLegs = 0,
        Hamster = 1,
        Bird = 2
    }

    /// <summary>
    /// One animal's joints and the numbers of its poses, in metres and radians and in the modelling script's own axes (x to its right, y forward, z up): a row of the RIG table in
    /// PropAssets/scripts/make_pets.py. The offline check reads that table and compares, so a model changed there cannot drift from the body that moves it here.
    /// </summary>
    public sealed class PetRigDef
    {
        public string Id;
        public PetBones Bones;
        public float Length;                             // the body's, which a stride is measured by
        public float[] Neck, Head, Tail, Tail2;          // joints in the side plane: y, z
        public float[] Front, Hind;                      // half the pair's spread, then y, z of its four joints, from the shoulder or the hip down to the toes
        public float[] Sit;                              // sitting: how high the hips stay, and the share of their height the shoulders keep
        public float Drop;                               // lying: how far the trunk comes down
        public float[] SitFront, SitHind, LieFront, LieHind;   // where a paw is set: ahead of the joint it is measured from, its height, the way its last piece points
        public float[] Nod;                              // the neck and the head let down to the ground, and lifted while it lies; a small animal's one nod
        public float Bow, Lift;                          // how the trunk leans with the head down, and how high a paw is lifted in a step
        public float[] TailSit, TailLie, TailUp;         // both pieces of the tail: sitting, lying, carried up
        public float[] Eat;                              // the share of the head's way down that has its nose in a bowl, and how far ahead of its middle the nose is then
        public float Open;                               // a bird's wing from folded to spread
        public float[] Joints;                           // the hamster's and the birds' joints: x, y, z each

        // Worked out once from the numbers above (PetRig's type constructor).
        internal float SitPitch;                         // the trunk's pitch when it sits
        internal float Lean;                             // how far it leans down at the shoulders in its longest stride
        internal float[] FrontSize, HindSize;            // the lengths of a leg's three upper pieces
        internal float[] FrontRest, HindRest;            // the ways they point at rest
    }

    /// <summary>
    /// The animals' bones and how an animal holds itself and walks: the same maths as PropAssets/scripts/pets_pose.py, which draws the previews (change both together; the offline
    /// check compares the two). Everything of a dog or a cat happens in its side plane. A leg is four pieces: its paw is set on the ground and the two upper pieces are found from it
    /// (two lengths and the way between), so a paw never slides or floats, sitting, lying or walking. Game-free: an angle turns about x in the modelling script's sense, where a
    /// positive one lifts the trunk's front; <see cref="PetBody"/> turns it into the game's. COST: some sixty sines and arc functions for a dog, nothing allocated.
    /// </summary>
    public static class PetRig
    {
        public const int Body = 0, Neck = 1, Head = 2, Tail = 3, Tail2 = 4, Legs = 5;   // a four-legged animal's bones; then four to a leg: front left, front right, hind left, hind right
        public const int SmallHead = 1;                  // a hamster's and a bird's head
        public const int Feet = 2;                       // a hamster's four feet, in the legs' order
        public const int BirdTail = 2, WingLeft = 3, WingRight = 4;
        public const float Duty = 0.58f;                 // the share of a stride a paw is on the ground, at a stroll
        public const float Reach = 0.66f;                // of the shoulder's height: the ground a paw covers while it is down, at the most (a front leg is nearly straight)
        public const float ReachStraight = 0.46f;        // ...and what it covers with the shoulders at their standing height
        public const float Sink = 0.042f;                // of the shoulder's height: how far the shoulders come down for the longest of them
        private const float HindLift = 0.4f, HindFold = 0.8f, HindOn = 0.3f, HindBack = 0.05f;   // a hind paw against a front one: lifted less, folded, swung on less, and working further back
        public const float NeckYaw = 0.35f;              // of a turn of the head, the neck's share
        public const float Tail2Wag = 0.8f;              // of a wag, the end piece's share
        public const float FootSwing = 0.75f;            // a hamster's running foot, radians each way

        // Each leg's place in the stride: the diagonal pairs together, the hind ones a touch first.
        private static readonly float[] Offsets = { 0.06f, 0.56f, 0.50f, 0f };
        private static readonly float[] FootOffsets = { 0f, 0.5f, 0.5f, 0f };

        private static readonly string[] FourLegged =
        {
            "body", "neck", "head", "tail", "tail2", "fl.upper", "fl.lower", "fl.foot", "fl.toe", "fr.upper", "fr.lower", "fr.foot", "fr.toe",
            "hl.upper", "hl.lower", "hl.foot", "hl.toe", "hr.upper", "hr.lower", "hr.foot", "hr.toe"
        };

        private static readonly string[] HamsterNames = { "body", "head", "fl", "fr", "hl", "hr" };
        private static readonly string[] BirdNames = { "body", "head", "tail", "wl", "wr" };

        public static readonly PetRigDef[] Rigs =
        {
            // rows: begin
            new PetRigDef { Id = "dog_retriever", Length = 0.68f, Neck = new[] { 0.225f, 0.468f }, Head = new[] { 0.332f, 0.602f }, Tail = new[] { -0.29f, 0.478f }, Tail2 = new[] { -0.405f, 0.428f },
                Front = new[] { 0.0755f, 0.213f, 0.378f, 0.166f, 0.257f, 0.195f, 0.093f, 0.206f, 0.038f },
                Hind = new[] { 0.0765f, -0.222f, 0.388f, -0.138f, 0.253f, -0.284f, 0.13f, -0.262f, 0.038f },
                Sit = new[] { 0.13f, 0.985f }, Drop = 0.236f, SitFront = new[] { -0.007f, 0.038f, 0.197f }, SitHind = new[] { 0.099f, 0.038f, 1.36f },
                LieFront = new[] { 0.148f, 0.036f, 1.3f }, LieHind = new[] { 0.092f, 0.038f, 1.36f }, Nod = new[] { -1.62f, -0.1f, 0.1f }, Bow = 0.1f, Lift = 0.055f,
                TailSit = new[] { 0.5f, -0.12f }, TailLie = new[] { 0.55f, -0.15f }, TailUp = new[] { 0.45f, 0.2f }, Eat = new[] { 0.85f, 0.45f } },
            new PetRigDef { Id = "dog_terrier", Length = 0.38f, Neck = new[] { 0.116f, 0.25f }, Head = new[] { 0.176f, 0.322f }, Tail = new[] { -0.16f, 0.27f }, Tail2 = new[] { -0.186f, 0.316f },
                Front = new[] { 0.0455f, 0.115f, 0.2f, 0.09f, 0.1365f, 0.105f, 0.0515f, 0.111f, 0.023f },
                Hind = new[] { 0.0455f, -0.124f, 0.204f, -0.078f, 0.134f, -0.159f, 0.0695f, -0.146f, 0.023f },
                Sit = new[] { 0.074f, 0.985f }, Drop = 0.122f, SitFront = new[] { -0.004f, 0.023f, 0.206f }, SitHind = new[] { 0.051f, 0.023f, 1.36f },
                LieFront = new[] { 0.08f, 0.022f, 1.3f }, LieHind = new[] { 0.045f, 0.023f, 1.36f }, Nod = new[] { -1.62f, -0.1f, 0.1f }, Bow = 0.1f, Lift = 0.032f,
                TailSit = new[] { 0.3f, 0.1f }, TailLie = new[] { 0.3f, 0.1f }, TailUp = new[] { 0.15f, 0.1f }, Eat = new[] { 0.62f, 0.297f } },
            new PetRigDef { Id = "dog_shepherd", Length = 0.74f, Neck = new[] { 0.238f, 0.515f }, Head = new[] { 0.372f, 0.66f }, Tail = new[] { -0.318f, 0.44f }, Tail2 = new[] { -0.408f, 0.345f },
                Front = new[] { 0.079f, 0.233f, 0.415f, 0.185f, 0.2785f, 0.218f, 0.101f, 0.234f, 0.041f },
                Hind = new[] { 0.08f, -0.245f, 0.378f, -0.15f, 0.2525f, -0.329f, 0.1355f, -0.3f, 0.041f },
                Sit = new[] { 0.13f, 0.985f }, Drop = 0.24f, SitFront = new[] { 0.001f, 0.041f, 0.261f }, SitHind = new[] { 0.068f, 0.041f, 1.36f },
                LieFront = new[] { 0.195f, 0.039f, 1.3f }, LieHind = new[] { 0.07f, 0.041f, 1.45f }, Nod = new[] { -1.62f, -0.1f, 0.1f }, Bow = 0.1f, Lift = 0.058f,
                TailSit = new[] { 0.0f, -0.75f }, TailLie = new[] { 0.1f, -0.75f }, TailUp = new[] { 0.55f, 0.35f }, Eat = new[] { 0.87f, 0.462f } },
            new PetRigDef { Id = "cat", Length = 0.4f, Neck = new[] { 0.11f, 0.218f }, Head = new[] { 0.159f, 0.266f }, Tail = new[] { -0.176f, 0.211f }, Tail2 = new[] { -0.242f, 0.196f },
                Front = new[] { 0.036f, 0.108f, 0.174f, 0.082f, 0.1125f, 0.1f, 0.0405f, 0.106f, 0.0185f },
                Hind = new[] { 0.038f, -0.118f, 0.176f, -0.068f, 0.1115f, -0.1515f, 0.056f, -0.137f, 0.0185f },
                Sit = new[] { 0.064f, 0.985f }, Drop = 0.124f, SitFront = new[] { -0.002f, 0.0185f, 0.266f }, SitHind = new[] { 0.046f, 0.0185f, 1.36f },
                LieFront = new[] { 0.04f, 0.018f, 1.3f }, LieHind = new[] { 0.022f, 0.0185f, 1.36f }, Nod = new[] { -1.55f, -0.1f, 0.08f }, Bow = 0.1f, Lift = 0.026f,
                TailSit = new[] { 0.6f, -0.58f }, TailLie = new[] { 0.85f, -0.74f }, TailUp = new[] { 1.05f, 0.25f }, Eat = new[] { 0.7f, 0.219f } },
            new PetRigDef { Id = "hamster", Length = 0.15f, Bones = PetBones.Hamster, Nod = new[] { 0.35f }, Open = 0.0f,
                Joints = new[] { 0.0f, -0.01f, 0.03f, 0.0f, 0.026f, 0.038f, -0.0185f, 0.042f, 0.014f, 0.0185f, 0.042f, 0.014f, -0.029f, -0.026f, 0.014f, 0.029f, -0.026f, 0.014f } },
            new PetRigDef { Id = "budgie", Length = 0.12f, Bones = PetBones.Bird, Nod = new[] { 0.5f }, Open = 1.35f,
                Joints = new[] { 0.0f, -0.005f, 0.07f, 0.0f, 0.011f, 0.124f, 0.0f, -0.036f, 0.049f, -0.0215f, 0.004f, 0.108f, 0.0215f, 0.004f, 0.108f } },
            new PetRigDef { Id = "parrot", Length = 0.25f, Bones = PetBones.Bird, Nod = new[] { 0.5f }, Open = 1.35f,
                Joints = new[] { 0.0f, -0.01f, 0.14f, 0.0f, 0.032f, 0.25f, 0.0f, -0.078f, 0.109f, -0.047f, 0.018f, 0.212f, 0.047f, 0.018f, 0.212f } }
            // rows: end
        };

        static PetRig()
        {
            for (int i = 0; i < Rigs.Length; i++)
            {
                PetRigDef r = Rigs[i];
                if (r.Bones != PetBones.FourLegs)
                {
                    continue;
                }
                Measure(r.Front, out r.FrontSize, out r.FrontRest);
                Measure(r.Hind, out r.HindSize, out r.HindRest);
                float vy = r.Front[1] - r.Hind[1], vz = r.Front[2] - r.Hind[2];
                float span = MathF.Sqrt(vy * vy + vz * vz);
                r.SitPitch = MathF.Asin(MathF.Min(0.95f, (r.Front[2] * r.Sit[1] - r.Sit[0]) / span)) - MathF.Atan2(vz, vy);
                r.Lean = MathF.Asin(r.Front[2] * Sink / vy);
            }
        }

        private static void Measure(float[] leg, out float[] size, out float[] rest)
        {
            size = new float[3];
            rest = new float[3];
            for (int i = 0; i < 3; i++)
            {
                float dy = leg[3 + i * 2] - leg[1 + i * 2], dz = leg[4 + i * 2] - leg[2 + i * 2];
                size[i] = MathF.Sqrt(dy * dy + dz * dz);
                rest[i] = Way(dy, dz);
            }
        }

        /// <summary>The rig of an id ("dog_retriever", "cat", "parrot"); null for none.</summary>
        public static PetRigDef Of(string id)
        {
            for (int i = 0; i < Rigs.Length; i++)
            {
                if (Rigs[i].Id == id)
                {
                    return Rigs[i];
                }
            }
            return null;
        }

        /// <summary>The bones' names, in the order the models hold them.</summary>
        public static string[] Names(PetRigDef r) => r.Bones == PetBones.FourLegs ? FourLegged : r.Bones == PetBones.Hamster ? HamsterNames : BirdNames;

        /// <summary>The bone a bone hangs from; -1 for the animal itself. A hamster's feet stay on the ground while its body rocks.</summary>
        public static int Parent(PetRigDef r, int bone)
        {
            if (bone == Body)
            {
                return -1;
            }
            if (r.Bones != PetBones.FourLegs)
            {
                return r.Bones == PetBones.Hamster && bone >= Feet ? -1 : Body;
            }
            return bone == Head ? Neck : bone == Tail2 ? Tail : bone < Legs || (bone - Legs) % 4 == 0 ? Body : bone - 1;
        }

        /// <summary>A bone's joint at rest, in metres.</summary>
        public static void Joint(PetRigDef r, int bone, out float x, out float y, out float z)
        {
            if (r.Bones != PetBones.FourLegs)
            {
                x = r.Joints[bone * 3];
                y = r.Joints[bone * 3 + 1];
                z = r.Joints[bone * 3 + 2];
                return;
            }
            x = 0f;
            if (bone >= Legs)
            {
                int leg = (bone - Legs) / 4, piece = (bone - Legs) % 4;
                float[] row = leg < 2 ? r.Front : r.Hind;
                x = (leg & 1) == 0 ? -row[0] : row[0];
                y = row[1 + piece * 2];
                z = row[2 + piece * 2];
                return;
            }
            float[] at = bone == Neck ? r.Neck : bone == Head ? r.Head : bone == Tail ? r.Tail : r.Tail2;
            y = bone == Body ? r.Hind[1] : at[0];
            z = bone == Body ? r.Hind[2] : at[1];
        }

        /// <summary>Metres the animal covers in one stride at a speed: short at a stroll, longer at a trot, longer still at a run, where most of it is in the air.</summary>
        public static float Cycle(PetRigDef r, float speed)
        {
            float pace = speed / r.Length;
            return r.Length * (0.42f + 0.58f * MathF.Min(1f, pace / 3.4f) + 0.12f * MathF.Min(6f, MathF.Max(0f, pace - 3.4f)));
        }

        /// <summary>...and the metres of it a paw is on the ground for: as far as the front legs reach.</summary>
        public static float Stance(PetRigDef r, float speed) => MathF.Min(Cycle(r, speed) * Duty, r.Front[2] * Reach);

        /// <summary>
        /// How a dog or a cat is held. <paramref name="sit"/>, <paramref name="lie"/> and <paramref name="going"/> (walking) are shares from 0 to 1, <paramref name="phase"/> the place
        /// in the stride in turns, <paramref name="down"/> how far the head is let down to the ground, <paramref name="glad"/> how far the tail is carried up. Gives the place of the
        /// trunk's joint and, for each bone, its turn about x against the bone it hangs from (the trunk's own pitch first).
        /// </summary>
        public static void Solve(PetRigDef r, float sit, float lie, float phase, float going, float speed, float down, float glad, float[] turns, out float y, out float z)
        {
            float hipY = r.Hind[1], hipZ = r.Hind[2], shoulderY = r.Front[1];
            float cycle = Cycle(r, speed), stance = Stance(r, speed), duty = stance / cycle;
            float stride = stance * going, swing = (cycle - stance) * going, lift = r.Lift * going;
            float pitch = r.SitPitch * sit - r.Bow * down - r.Lean * going * MathF.Max(0f, (stance / r.Front[2] - ReachStraight) / (Reach - ReachStraight));
            float sin = MathF.Sin(pitch), cos = MathF.Cos(pitch);
            float vy = shoulderY - hipY, vz = r.Front[2] - hipZ;
            y = shoulderY - (vy * cos - vz * sin);
            z = hipZ + (r.Sit[0] - hipZ) * sit - r.Drop * lie;
            turns[Body] = pitch;
            for (int leg = 0; leg < 4; leg++)
            {
                bool front = leg < 2;
                float[] row = front ? r.Front : r.Hind, size = front ? r.FrontSize : r.HindSize, rest = front ? r.FrontRest : r.HindRest;
                float rootY = front ? y + vy * cos - vz * sin : y, rootZ = front ? z + vy * sin + vz * cos : z;
                float pawY = row[7] - (front ? 0f : r.Length * HindBack * going), pawZ = row[8], heel = rest[2], toe = 0f;
                if (going > 0f)
                {
                    float p = phase + Offsets[leg];
                    p -= MathF.Floor(p);
                    if (p < duty)
                    {
                        float s = p / duty;                      // on the ground: carried back under the body as fast as the body goes on
                        pawY += stride * (0.5f - s);
                        heel += (0.10f - 0.52f * s * s) * going;
                    }
                    else
                    {
                        float s = (p - duty) / (1f - duty);      // in the air: it swings on, is lifted and brought forward, and comes down at the ground's own pace
                        float arch = MathF.Sin(MathF.PI * s);
                        pawY += stride * (s * s * (3f - 2f * s) - 0.5f) - (front ? swing : swing * HindOn) * s * (1f - s) * (1f - 2f * s);
                        pawZ += (front ? lift : lift * HindLift) * arch;
                        heel += (-0.42f + 0.52f * s - (front ? 1f : HindFold) * arch) * going;
                        toe = -0.65f * arch * going;
                    }
                }
                if (sit > 0f)
                {
                    Set(front ? r.SitFront : r.SitHind, sit, front ? shoulderY : rootY, ref pawY, ref pawZ, ref heel);
                }
                if (lie > 0f)
                {
                    Set(front ? r.LieFront : r.LieHind, lie, front ? shoulderY : rootY, ref pawY, ref pawZ, ref heel);
                }
                // From the paw up: the last piece's upper end, then the two pieces above it by their lengths and the way between.
                float dy = pawY - MathF.Sin(heel) * size[2] - rootY, dz = pawZ + MathF.Cos(heel) * size[2] - rootZ;
                float way = MathF.Max(0.0001f, MathF.Sqrt(dy * dy + dz * dz));
                float far = MathF.Min(MathF.Max(way, MathF.Abs(size[0] - size[1]) + 0.002f), size[0] + size[1] - 0.0005f);
                float bend = MathF.Acos(MathF.Max(-1f, MathF.Min(1f, (size[0] * size[0] + far * far - size[1] * size[1]) / (2f * size[0] * far))));
                float first = Way(dy, dz) + (front ? -bend : bend);
                float second = Way(dy / way * far - MathF.Sin(first) * size[0], dz / way * far + MathF.Cos(first) * size[0]);
                int at = Legs + leg * 4;
                float upper = first - rest[0], lower = second - rest[1], foot = heel - rest[2];
                turns[at] = upper - pitch;
                turns[at + 1] = lower - upper;
                turns[at + 2] = foot - lower;
                turns[at + 3] = toe - foot;
            }
            float up = glad * (1f - MathF.Max(sit, lie));
            turns[Neck] = -pitch * 0.34f + lie * r.Nod[2] + down * r.Nod[0];
            turns[Head] = -pitch * 0.52f - lie * r.Nod[2] + down * r.Nod[1];
            turns[Tail] = lie * r.TailLie[0] + sit * (r.TailSit[0] - pitch) - up * r.TailUp[0];
            turns[Tail2] = lie * r.TailLie[1] + sit * r.TailSit[1] - up * r.TailUp[1];
        }

        // A paw brought by a share to where a pose has it.
        private static void Set(float[] pose, float share, float from, ref float pawY, ref float pawZ, ref float heel)
        {
            pawY += (from + pose[0] - pawY) * share;
            pawZ += (pose[1] - pawZ) * share;
            heel += (pose[2] - heel) * share;
        }

        /// <summary>A hamster's scurry: the turn about x of one of its feet (0 to 3, in the legs' order).</summary>
        public static float Foot(int foot, float phase, float going) => MathF.Sin(2f * MathF.PI * (phase + FootOffsets[foot])) * FootSwing * going;

        /// <summary>...and how its body rocks and rises with it.</summary>
        public static void Scurry(PetRigDef r, float phase, float going, out float rock, out float rise)
        {
            rock = MathF.Sin(4f * MathF.PI * phase) * 0.05f * going;
            rise = r.Length * 0.022f * MathF.Abs(MathF.Sin(2f * MathF.PI * phase)) * going;
        }

        /// <summary>A dog's wag in radians: wider and quicker the happier it is (0 miserable to 3 happy), still when miserable. A cat's tail only sways.</summary>
        public static float Wag(float seconds, int moodTier, bool dog)
        {
            if (moodTier <= 0)
            {
                return 0f;
            }
            return dog ? MathF.Sin(seconds * (2.2f + moodTier * 2.1f)) * (0.10f + moodTier * 0.13f) : MathF.Sin(seconds * 1.1f) * 0.16f;
        }

        // The way from a joint to the next: 0 straight down, positive forward.
        private static float Way(float y, float z) => MathF.Atan2(y, -z);
    }
}
