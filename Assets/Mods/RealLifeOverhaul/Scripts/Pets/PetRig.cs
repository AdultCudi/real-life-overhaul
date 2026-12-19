using System;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// Where a four-legged animal's parts hang, in metres and in the modelling script's own axes (x to its right, y forward, z up): the numbers of the RIG table in
    /// PropAssets/scripts/make_pets.py, which the offline check reads and compares, so a model that is changed there cannot drift from the body that poses it here.
    /// </summary>
    public sealed class PetJoints
    {
        public string Id;
        public float Hip, Torso;                  // the height of the hip joint and of the back
        public float NeckY, NeckZ;                // the head's joint
        public float TailY, TailZ;                // the tail's joint
        public float LegX, LegFront, LegBack;     // half the legs' spread, and where the front and the hind pair stand
        public float Length;
        public float Belly;                       // how far the frame comes down when it lies
        public float TailFlat;                    // degrees the tail is laid back when it sits or lies
    }

    /// <summary>A bird's wing joint, each side of its body, in the modelling script's axes.</summary>
    public sealed class PetWings
    {
        public string Id;
        public float X, Y, Z;
    }

    /// <summary>
    /// The joints of the animals (the dogs and the cat have a frame of parts; the hamster is one piece; a bird is a body and two wings) and the few angles a body moves by.
    /// Game-free: the angles are the modelling script's own sense (a positive turn about x lifts the front), and the body turns them into the game's.
    /// </summary>
    public static class PetRig
    {
        public const float RumpShare = 0.27f;     // how high the hind hips stay of the hip's height when it sits
        public const float SitMostSine = 0.95f;
        public const float HindSit = 80f, FrontLie = 80f, HindLie = 74f;   // degrees a leg is folded forward
        public const float HeadSitShare = 0.85f;  // the head stays level: it comes back by this share of the frame's pitch
        public const float HeadLie = 11.46f;      // degrees (0.20 of a radian) the head is lifted when it lies
        public const float BellyClear = 0.012f;

        public static readonly PetJoints[] Frames =
        {
            new PetJoints { Id = "dog_retriever", Hip = 0.350f, Torso = 0.395f, NeckY = 0.340f, NeckZ = 0.610f, TailY = -0.300f, TailZ = 0.495f,
                LegX = 0.085f, LegFront = 0.215f, LegBack = -0.225f, Length = 0.68f, Belly = 0.245f, TailFlat = 22f },
            new PetJoints { Id = "dog_terrier", Hip = 0.180f, Torso = 0.215f, NeckY = 0.190f, NeckZ = 0.335f, TailY = -0.165f, TailZ = 0.285f,
                LegX = 0.054f, LegFront = 0.120f, LegBack = -0.125f, Length = 0.38f, Belly = 0.120f, TailFlat = 0f },
            new PetJoints { Id = "dog_shepherd", Hip = 0.385f, Torso = 0.430f, NeckY = 0.375f, NeckZ = 0.665f, TailY = -0.330f, TailZ = 0.470f,
                LegX = 0.082f, LegFront = 0.235f, LegBack = -0.250f, Length = 0.74f, Belly = 0.275f, TailFlat = -55f },
            new PetJoints { Id = "cat", Hip = 0.150f, Torso = 0.200f, NeckY = 0.180f, NeckZ = 0.285f, TailY = -0.180f, TailZ = 0.250f,
                LegX = 0.042f, LegFront = 0.115f, LegBack = -0.125f, Length = 0.40f, Belly = 0.130f, TailFlat = 50f }
        };

        public static readonly PetWings[] Birds =
        {
            new PetWings { Id = "budgie", X = 0.034f, Y = 0.002f, Z = 0.106f },
            new PetWings { Id = "parrot", X = 0.064f, Y = 0.004f, Z = 0.201f }
        };

        /// <summary>The frame of a rig ("dog_retriever", "cat"); null for an animal of one piece.</summary>
        public static PetJoints Of(string rig)
        {
            for (int i = 0; i < Frames.Length; i++)
            {
                if (Frames[i].Id == rig)
                {
                    return Frames[i];
                }
            }
            return null;
        }

        /// <summary>A bird's wings by its kind ("budgie", "parrot"); null for another animal.</summary>
        public static PetWings Wings(string kind)
        {
            for (int i = 0; i < Birds.Length; i++)
            {
                if (Birds[i].Id == kind)
                {
                    return Birds[i];
                }
            }
            return null;
        }

        /// <summary>How high the hind hips stay when it sits.</summary>
        public static float Rump(PetJoints j) => j.Hip * RumpShare;

        /// <summary>The frame's pitch when it sits, in radians: the hind hips down on the rump, the front legs still upright.</summary>
        public static float SitAngle(PetJoints j)
        {
            float span = j.LegFront - j.LegBack;
            return span <= 0.001f ? 0f : (float)Math.Asin(Math.Min(SitMostSine, (j.Hip - Rump(j)) / span));
        }

        /// <summary>A leg's swing in radians at a point of its stride (<paramref name="phase"/> in turns): the diagonal pairs move together, 0 and 3 against 1 and 2.</summary>
        public static float Swing(float phase, int leg, float stride)
        {
            float sign = leg == 0 || leg == 3 ? 1f : -1f;
            return (float)Math.Sin(phase * 2.0 * Math.PI) * stride * sign;
        }

        /// <summary>The tail's wag in radians: wider and quicker the happier it is (0 miserable to 3 happy), still when miserable.</summary>
        public static float Wag(float seconds, int moodTier)
        {
            if (moodTier <= 0)
            {
                return 0f;
            }
            float rate = 2.2f + moodTier * 2.1f;
            float width = 0.10f + moodTier * 0.13f;
            return (float)Math.Sin(seconds * rate) * width;
        }
    }
}
