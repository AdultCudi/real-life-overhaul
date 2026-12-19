using System;

namespace RealLifeOverhaul.Pets
{
    /// <summary>One animal's joints, in the model's own axes (Blender's: X right, Y forward, Z up; the game gets (x, z, y)).</summary>
    public sealed class PetJoints
    {
        public string Id;
        public float Hip, Torso, LegX, LegFront, LegBack, Length;
        public float NeckY, NeckZ, TailY, TailZ;
    }

    /// <summary>
    /// The joint table of the four-legged animals: where the head turns, the tail swings and the legs hang from, the same numbers as the RIG table of PropAssets/scripts/make_pets.py that
    /// made the parts (EconomyCheck's PetChecks reads that file and holds the two equal). Game-free.
    /// </summary>
    public static class PetRig
    {
        public static readonly PetJoints[] All =
        {
            new PetJoints { Id = "dog_retriever", Hip = 0.30f, Torso = 0.340f, NeckY = 0.30f, NeckZ = 0.52f, TailY = -0.31f, TailZ = 0.43f, LegX = 0.075f, LegFront = 0.20f, LegBack = -0.20f, Length = 0.60f },
            new PetJoints { Id = "dog_terrier", Hip = 0.17f, Torso = 0.205f, NeckY = 0.18f, NeckZ = 0.31f, TailY = -0.19f, TailZ = 0.26f, LegX = 0.052f, LegFront = 0.12f, LegBack = -0.12f, Length = 0.36f },
            new PetJoints { Id = "dog_shepherd", Hip = 0.34f, Torso = 0.385f, NeckY = 0.34f, NeckZ = 0.58f, TailY = -0.35f, TailZ = 0.47f, LegX = 0.080f, LegFront = 0.22f, LegBack = -0.22f, Length = 0.68f },
            new PetJoints { Id = "cat", Hip = 0.14f, Torso = 0.185f, NeckY = 0.17f, NeckZ = 0.26f, TailY = -0.18f, TailZ = 0.22f, LegX = 0.045f, LegFront = 0.11f, LegBack = -0.11f, Length = 0.34f }
        };

        public static PetJoints Of(string rig)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i].Id, rig, StringComparison.Ordinal))
                {
                    return All[i];
                }
            }
            return null;
        }

        /// <summary>The leg swing (radians) at a time in seconds for a gait: the pair that is diagonal swings together; at rest the legs hang. Pure, no allocation.</summary>
        public static float Swing(float seconds, float speed, int leg, float stride)
        {
            if (speed < 0.05f)
            {
                return 0f;
            }
            float phase = seconds * (2.2f + speed * 1.6f) + ((leg == 0 || leg == 3) ? 0f : (float)Math.PI);
            return (float)Math.Sin(phase) * stride;
        }

        /// <summary>The tail's sway (radians): quick and wide for a pleased animal, slow and low for a sad one.</summary>
        public static float Wag(float seconds, int moodTier) => (float)Math.Sin(seconds * (moodTier >= 3 ? 11f : 3f)) * (moodTier >= 3 ? 0.55f : moodTier == 2 ? 0.2f : 0.05f);
    }
}
