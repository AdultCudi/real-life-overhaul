using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RealLifeOverhaul.NewBuildings;

namespace RealLifeOverhaul.Uptown
{
    /// <summary>One building (or a filler on the street's front) for the height census: the block it stands in, its place along its strip and the height of the look it wears.</summary>
    public struct HeightPiece
    {
        public int Block;       // Row * 100 + Column (HeightRules.BlockAt of its middle)
        public int Strip;       // one strip of a block (its facing and its distance from the street, whole metres in 5s), so two pieces side by side share it
        public float Along;     // m along the strip: x for an avenue's pieces, z for a street's
        public float Height;    // m: its design's height
    }

    /// <summary>What the height census found: by tier how many pieces stand, the tallest, how many are above their tier's cap; and how many neighbours differ too much.</summary>
    public sealed class HeightReport
    {
        public readonly int[] Count = new int[HeightRules.Tiers];
        public readonly float[] Tallest = new float[HeightRules.Tiers];
        public readonly int[] Over = new int[HeightRules.Tiers];       // pieces taller than their tier's cap (a soft cap: only where no design is lower)
        public readonly int[] Beyond = new int[HeightRules.Tiers];     // pieces taller than twice their tier's cap
        public int Pairs;                                              // two pieces side by side on one strip
        public int Jumps;                                              // of those, pairs whose heights differ by more than the factor asked
        public float Factor;

        /// <summary>The report as one line for the log: each tier's pieces, its tallest against its cap, and the jumps.</summary>
        public string Describe()
        {
            var c = CultureInfo.InvariantCulture;
            var text = new StringBuilder(160);
            for (int t = 0; t < HeightRules.Tiers; t++)
            {
                text.Append(t > 0 ? ", " : string.Empty).Append(Names[t]).Append(' ').Append(Count[t].ToString(c)).Append(" buildings, tallest ")
                    .Append(Tallest[t].ToString("0.0", c)).Append(" against cap ").Append(HeightRules.Cap(t).ToString("0.0", c)).Append(" (").Append(Over[t].ToString(c)).Append(" over)");
            }
            return text.Append("; ").Append(Jumps.ToString(c)).Append(" of ").Append(Pairs.ToString(c)).Append(" neighbours differ by more than ")
                .Append(Factor.ToString("0.0", c)).Append(" times").ToString();
        }

        private static readonly string[] Names = { "low", "mid", "high", "tower" };
    }

    /// <summary>
    /// The height census (EconomyCheck's HeightChecks on the real plan, and the Options > Tests line "Uptown check (heights)" over the
    /// buildings standing): by tier the buildings, the tallest against its cap, and the neighbours along a strip whose heights differ by more
    /// than a factor, the measure of "a high-rise right next to several low-rise buildings". Game-free. COST: a sort of the pieces once, when asked.
    /// </summary>
    public static class HeightCensus
    {
        public const float JumpFactor = 2.5f;   // the first run's threshold: a piece more than this many times as tall as the one beside it is a jump

        /// <summary>Counts the pieces; <paramref name="factor"/> is how many times taller than its neighbour a piece may be before the pair is a jump. The list is sorted by the call.</summary>
        public static HeightReport Count(List<HeightPiece> pieces, float factor)
        {
            var r = new HeightReport { Factor = factor };
            for (int i = 0; i < pieces.Count; i++)
            {
                HeightPiece p = pieces[i];
                int tier = HeightRules.TierOfBlock(p.Block);
                r.Count[tier]++;
                r.Tallest[tier] = Math.Max(r.Tallest[tier], p.Height);
                r.Over[tier] += p.Height > HeightRules.Cap(tier) + 0.01f ? 1 : 0;
                r.Beyond[tier] += p.Height > HeightRules.Cap(tier) * 2f + 0.01f ? 1 : 0;
            }
            pieces.Sort((a, b) => a.Block != b.Block ? a.Block.CompareTo(b.Block) : a.Strip != b.Strip ? a.Strip.CompareTo(b.Strip) : a.Along.CompareTo(b.Along));
            for (int i = 1; i < pieces.Count; i++)
            {
                HeightPiece a = pieces[i - 1], b = pieces[i];
                if (a.Block != b.Block || a.Strip != b.Strip)
                {
                    continue;
                }
                r.Pairs++;
                float low = Math.Max(1f, Math.Min(a.Height, b.Height)), high = Math.Max(a.Height, b.Height);
                r.Jumps += high > low * factor ? 1 : 0;
            }
            return r;
        }

        /// <summary>
        /// A piece for the census from the ground a building or filler stands on (its front on the ground's front line) and its look's height: the block
        /// its front line's middle is in, its strip by its facing and that line, its place along it. Pieces side by side on one frontage share a strip.
        /// </summary>
        public static HeightPiece Of(MadeLot ground, float height)
        {
            double f = ground.Facing * Math.PI / 180.0;
            float frontX = ground.X + (float)Math.Sin(f) * ground.Depth * 0.5f, frontZ = ground.Z + (float)Math.Cos(f) * ground.Depth * 0.5f;
            bool alongX = Math.Abs(Math.Cos(f)) > 0.5;
            int facing = ((int)Math.Round(ground.Facing) % 360 + 360) % 360;
            return new HeightPiece
            {
                Block = HeightRules.BlockAt(ground.X, ground.Z), Along = alongX ? ground.X : ground.Z, Height = height,
                Strip = facing * 10000 + (int)Math.Round((alongX ? frontZ : frontX) / 5f) + 5000
            };
        }
    }
}
