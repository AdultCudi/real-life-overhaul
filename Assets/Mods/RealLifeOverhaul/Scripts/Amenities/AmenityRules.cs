using System;
using System.Collections.Generic;
using RealLifeOverhaul.Uptown;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>What a plot of empty land is dressed as.</summary>
    public enum AmenityKind
    {
        Square = 0,       // a landmark's block while it waits: a green square with a cross of paths, a plaza and a lawn of trees
        Pocket = 1,       // an open run's pocket green: a short walk to a paved seat, a few trees
        Court = 2,        // an open run's basketball court, fenced, with a walk to its gate
        Playground = 3    // an open run's playground: the game's climbing frame in a fence, a walk to its gate
    }

    /// <summary>What a piece of an amenity is: one of the game's own pieces, or a flat surface of its pavement.</summary>
    public enum AmenityPieceKind
    {
        Tree = 0,       // a free tree of the game's (Variant picks the kind; 4 is the big maple)
        Bush = 1,       // a broadleaf bush (Variant picks the large or the middle one)
        Bench = 2,      // the game's sittable bench, its front to its yaw
        Bin = 3,        // the game's litter bin
        Lamp = 4,       // the game's street lamp
        Fountain = 5,   // Madison Square Park's fountain
        Statue = 6,     // Madison Square Park's statue
        Court = 7,      // the game's half basketball court, stretched by <see cref="AmenityRules.CourtScale"/>
        Hoop = 8,       // the game's basketball hoop
        Fence = 9,      // one module of the game's playground fence, X and Z its middle, its length along its yaw
        Post = 10,      // the end post of a run of that fence
        Climb = 11,     // the game's climbing frame
        Paving = 12     // a flat rectangle of the game's pavement, X and Z its middle, its half sides along x and along z (HalfA, HalfD)
    }

    /// <summary>One piece of an amenity: what it is, its middle on the ground, its turn, its footprint and the lots under it.</summary>
    public sealed class AmenityPiece
    {
        public AmenityPieceKind Kind;
        public float X, Z;          // m: its middle on the ground
        public float Yaw;           // degrees, its front to +Z at 0 and to +X at 90
        public int Variant;
        public float Scale = 1f;    // a court's stretch
        public float HalfA, HalfD;  // m: half its footprint across its front and along it (a paving's: along x and along z, its yaw 0)
        public int[] Lots;          // indices into AmenityRules.AllLots: every lot its footprint touches (never empty)
    }

    /// <summary>One plot of empty land dressed as an amenity: where it stands, what it is and its pieces.</summary>
    public sealed class AmenityPlot
    {
        public string Id;
        public AmenityKind Kind;
        public int Block;           // Row * 100 + Column
        public float X0, Z0, X1, Z1;   // m: the ground the plot lies in, west, south, east and north
        public readonly List<AmenityPiece> Pieces = new List<AmenityPiece>(80);
        public readonly List<int> Lots = new List<int>(8);   // indices into AmenityRules.AllLots: the lots the plot's ground is
    }

    /// <summary>
    /// Public amenities on the district's empty land (a player, 24 Nov 2026: "some plots of land ... remain completely undeveloped, leaving
    /// these areas feeling overly empty and awkward ... filling these spaces with public amenities, such as basketball courts or parks"). The
    /// empty land of the district is two kinds: the three landmark blocks, bare while their landmark waits (blocks 110, 111 and 113, each a
    /// whole block of lots), and the thirteen open runs of five single spaces on a block's west street that nobody holds. A landmark block
    /// is a green square: a cross of paths from street to street and to the avenue, a plaza with the statue, the fountain or a maple on a
    /// lawn, benches, lamps, bins and the lawn's trees. An open run, in the order the plan has them, is a pocket green, a court or a
    /// playground (index % 3). Every piece is the game's own, laid inside the lots it stands on, and lists the lots its footprint touches:
    /// the amenity gives way to the land it stands on, piece by piece (<see cref="Gone"/>), as soon as one of those lots is somebody's.
    /// Everything comes from the plan's lots and fixed figures, a number mixed from the plot and the piece's place standing in for chance, so a
    /// plot is the same on every machine and in every version. No Unity or game types: checked offline (EconomyCheck's AmenityChecks.cs).
    /// COST: made once, a few hundred pieces; a piece's test is a loop over its few lots.
    /// </summary>
    public static class AmenityRules
    {
        public const int Squares = 3;                  // the landmark blocks: LayoutRules.KeptForLandmarks
        public const int Runs = LayoutRules.OpenRuns;  // the open runs
        public const int PiecesMost = 800;             // pieces over every plot, at most: a frame's cost is bounded by it

        public const float PathHalf = 1.5f;            // m: half a path's width (3 m, a pavement's)
        public const float StatuePlaza = 8.5f;         // m: half the statue's plaza (17 by 17 m round a statue 3.8 by 5.6 m)
        public const float FountainPlaza = 11f;        // m: half the fountain's plaza (22 by 22 m round a fountain 9.8 m across)
        public const float LawnHub = 2.6f;             // m: the lawn square's paths stop this far from its middle, round the maple
        public const float Margin = 2.5f;              // m kept clear between a path or plaza and a tree
        public const float EdgeClear = 3.5f;           // m kept clear of a square's edge by a tree: the streets' own trees and pavements are beyond it
        public const float SouthEnd = 4f;              // m a square's south path stops short of the block's south edge (the first block backs on 1st Avenue's buildings)
        public const float GridStepX = 10f;            // m between two trees of a square's grid, before the jitter
        public const float GridStepZ = 11f;
        public const float Jitter = 2f;                // m a tree may stand off its grid place, each way
        public const float TreeApart = 5f;             // m least between two trees' middles
        public const float CostWindow = 4f;            // s of real time each side of the frame cost test is measured over
        public const float CostNear = 120f;            // m: the player must be this near a plot's middle for the frame cost test to see the pieces in view
        public const float MostAddedMs = 0.5f;         // ms: what the pieces in view may add to the frame
        public const float RunInset = 0.9f;            // m a run's pieces keep inside its lots' edge: the neighbours' buildings stand side by side with no gap

        // The game's basketball court, as Birchwood's campus stands it (Schools/SchoolGrounds, Build 3682): a half court of 7.73 by 5.13 m, two
        // back to back, each stretched evenly, the hoop 0.6 m in from its baseline; the campus's measures, here for a court on an open run.
        public const float CourtScale = 1.55f;         // the game's half court stretched evenly: 11.98 by 7.95 m
        public const float HalfCourtAcross = 7.73f;
        public const float HalfCourtDeep = 5.13f;
        public const float HoopToCentre = 1.96f;       // m from the game's hoop to the middle of the half court it stands at
        public const float HoopSide = 0.10f;           // m the court's middle lies to the hoop's right of the line it faces along
        public const float CourtWidth = 12f;           // m: the court across, the hoops' baselines
        public const float FenceModule = 1.4f;         // m: the game's playground fence module, end to end
        public const float FenceReach = 0.7f;          // m: half a module; the game's module reaches back its whole length along its own -Z from where it stands
        public const float GateWidth = 3.6f;           // m: the opening in a fence, to the path
        public const float FenceNear = 0.3f;           // m the fence stands outside a court's baseline
        public const float PlayHalf = 5.2f;            // m: half the playground fence's square

        private static List<AmenityPlot> _plots;
        private static List<string> _lotIds;
        private static Dictionary<string, int> _lotAt;

        /// <summary>Every plot, in a fixed order: the three squares by block, then the thirteen runs in the plan's order.</summary>
        public static IReadOnlyList<AmenityPlot> Plots
        {
            get
            {
                if (_plots == null)
                {
                    Make();
                }
                return _plots;
            }
        }

        /// <summary>The ids of every lot under an amenity (the squares' blocks' lots and the runs' spaces), in a fixed order; a piece's lots index into it.</summary>
        public static IReadOnlyList<string> AllLots
        {
            get
            {
                if (_plots == null)
                {
                    Make();
                }
                return _lotIds;
            }
        }

        /// <summary>The index of a lot in <see cref="AllLots"/>, or -1 for a lot no amenity stands on.</summary>
        public static int LotIndex(string lot)
        {
            if (_plots == null)
            {
                Make();
            }
            return lot != null && _lotAt.TryGetValue(lot, out int i) ? i : -1;
        }

        /// <summary>Every piece of every plot.</summary>
        public static int PieceCount()
        {
            int n = 0;
            for (int p = 0; p < Plots.Count; p++)
            {
                n += Plots[p].Pieces.Count;
            }
            return n;
        }

        /// <summary>The pieces of a kind over every plot.</summary>
        public static int Count(AmenityPieceKind kind)
        {
            int n = 0;
            for (int p = 0; p < Plots.Count; p++)
            {
                for (int i = 0; i < Plots[p].Pieces.Count; i++)
                {
                    n += Plots[p].Pieces[i].Kind == kind ? 1 : 0;
                }
            }
            return n;
        }

        /// <summary>The plots of a kind.</summary>
        public static int CountOf(AmenityKind kind)
        {
            int n = 0;
            for (int p = 0; p < Plots.Count; p++)
            {
                n += Plots[p].Kind == kind ? 1 : 0;
            }
            return n;
        }

        /// <summary>
        /// True when the piece gives way: one of the lots under it is claimed (<paramref name="claimed"/> is indexed as <see cref="AllLots"/>).
        /// The rule of the whole feature: a piece stands only while every lot under it is nobody's, so land that is bought, held for works or
        /// built on is never walled out, and a piece over land that is still free stays.
        /// </summary>
        public static bool Gone(AmenityPiece piece, IReadOnlyList<bool> claimed)
        {
            int[] lots = piece.Lots;
            for (int i = 0; i < lots.Length; i++)
            {
                if (lots[i] >= 0 && lots[i] < claimed.Count && claimed[lots[i]])
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The plot whose pieces stand over a lot, or null for a lot no amenity stands on.</summary>
        public static AmenityPlot PlotOfLot(string lot)
        {
            int at = LotIndex(lot);
            for (int p = 0; at >= 0 && p < Plots.Count; p++)
            {
                if (Plots[p].Lots.Contains(at))
                {
                    return Plots[p];
                }
            }
            return null;
        }

        /// <summary>The distance from a spot to the middle of the nearest plot (m).</summary>
        public static float NearestPlot(float x, float z)
        {
            float best = float.MaxValue;
            for (int p = 0; p < Plots.Count; p++)
            {
                float dx = (Plots[p].X0 + Plots[p].X1) * 0.5f - x, dz = (Plots[p].Z0 + Plots[p].Z1) * 0.5f - z;
                best = Math.Min(best, (float)Math.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        /// <summary>True when what the pieces in view add to the frame is under <see cref="MostAddedMs"/>.</summary>
        public static bool CostPasses(float withMs, float withoutMs) => withMs - withoutMs < MostAddedMs;

        /// <summary>A plot's kind by its order among the runs: a pocket green, a court or a playground, three in turn.</summary>
        public static AmenityKind RunKind(int index) => (AmenityKind)(1 + index % 3);

        // ---------------------------------------------------------------- footprints

        /// <summary>The footprint of a piece of a kind, half across its front and half along it (m).</summary>
        public static void Footprint(AmenityPieceKind kind, out float across, out float along)
        {
            switch (kind)
            {
                case AmenityPieceKind.Tree: across = 0.45f; along = 0.45f; break;
                case AmenityPieceKind.Bush: across = 0.7f; along = 0.7f; break;
                case AmenityPieceKind.Bench: across = 1.2f; along = 0.4f; break;
                case AmenityPieceKind.Bin: across = 0.35f; along = 0.35f; break;
                case AmenityPieceKind.Lamp: across = 0.3f; along = 0.3f; break;
                case AmenityPieceKind.Fountain: across = 4.9f; along = 4.57f; break;
                case AmenityPieceKind.Statue: across = 1.92f; along = 2.81f; break;
                case AmenityPieceKind.Court: across = HalfCourtAcross * 0.5f * CourtScale; along = HalfCourtDeep * 0.5f * CourtScale; break;
                case AmenityPieceKind.Hoop: across = 0.6f; along = 0.45f; break;
                case AmenityPieceKind.Fence: across = 0.15f; along = FenceReach; break;
                case AmenityPieceKind.Post: across = 0.12f; along = 0.12f; break;
                case AmenityPieceKind.Climb: across = 2.1f; along = 2.1f; break;
                default: across = 0f; along = 0f; break;
            }
        }

        /// <summary>The lot's rectangle on the world's axes: west, south, east and north.</summary>
        public static void RectOf(Lot lot, out float x0, out float z0, out float x1, out float z1)
        {
            bool avenue = lot.Facing < 1f || lot.Facing > 359f || Math.Abs(lot.Facing - 180f) < 1f;
            float halfX = (avenue ? lot.Width : lot.Depth) * 0.5f, halfZ = (avenue ? lot.Depth : lot.Width) * 0.5f;
            x0 = lot.X - halfX;
            x1 = lot.X + halfX;
            z0 = lot.Z - halfZ;
            z1 = lot.Z + halfZ;
        }

        /// <summary>True when the piece's turned footprint, grown by <paramref name="pad"/> metres, touches a rectangle (separating axes: the world's and the piece's).</summary>
        public static bool Touches(AmenityPiece p, float x0, float z0, float x1, float z1, float pad)
        {
            double yaw = p.Yaw * Math.PI / 180.0, s = Math.Sin(yaw), c = Math.Cos(yaw);
            double a = p.HalfA + pad, d = p.HalfD + pad;
            double ex = Math.Abs(c) * a + Math.Abs(s) * d, ez = Math.Abs(s) * a + Math.Abs(c) * d;   // the footprint's reach along the world's axes
            if (p.X + ex < x0 || p.X - ex > x1 || p.Z + ez < z0 || p.Z - ez > z1)
            {
                return false;
            }
            double rx = (x0 + x1) * 0.5 - p.X, rz = (z0 + z1) * 0.5 - p.Z, hx = (x1 - x0) * 0.5, hz = (z1 - z0) * 0.5;
            double across = rx * c - rz * s, along = rx * s + rz * c;   // the rectangle's middle in the piece's own frame
            double reachA = Math.Abs(c) * hx + Math.Abs(s) * hz, reachD = Math.Abs(s) * hx + Math.Abs(c) * hz;   // its reach along the piece's axes
            return Math.Abs(across) <= a + reachA && Math.Abs(along) <= d + reachD;
        }

        // ---------------------------------------------------------------- making the plots

        private static void Make()
        {
            Build(out _plots, out _lotIds, out _lotAt);
        }

        /// <summary>The plots made afresh, not the cached ones, with their lots' ids: for the checks, which prove that two makings are the same.</summary>
        public static IReadOnlyList<AmenityPlot> Rebuild(out IReadOnlyList<string> lots)
        {
            Build(out List<AmenityPlot> plots, out List<string> ids, out _);
            lots = ids;
            return plots;
        }

        private static void Build(out List<AmenityPlot> made, out List<string> lotIds, out Dictionary<string, int> lotAt)
        {
            var plots = new List<AmenityPlot>(Squares + Runs);
            var ids = new List<string>(96);
            var at = new Dictionary<string, int>(96, StringComparer.Ordinal);
            var blocks = new List<int>(LayoutRules.KeptForLandmarks);
            blocks.Sort();
            for (int i = 0; i < blocks.Count; i++)
            {
                AmenityPlot plot = NewPlot("amenity_square_" + blocks[i], AmenityKind.Square, blocks[i]);
                LayoutRules.Block(blocks[i] / 100, blocks[i] % 100, out plot.X0, out plot.Z0, out plot.X1, out plot.Z1);
                Square(plot, i);
                plots.Add(plot);
            }
            int run = 0;
            for (int row = 1; row <= LayoutRules.Rows; row++)
            {
                for (int column = 1; column <= LayoutRules.Columns; column++)
                {
                    if (!LayoutRules.OpenRunBlock(row, column))
                    {
                        continue;
                    }
                    int block = row * 100 + column;
                    AmenityKind kind = RunKind(run);
                    AmenityPlot plot = NewPlot("amenity_run_" + block, kind, block);
                    if (RunGround(plot))
                    {
                        Run(plot);
                        plots.Add(plot);
                    }
                    run++;
                }
            }
            IReadOnlyList<Lot> all = LayoutRules.Lots;
            for (int p = 0; p < plots.Count; p++)
            {
                AmenityPlot plot = plots[p];
                var mine = new List<Lot>(30);
                for (int i = 0; i < all.Count; i++)
                {
                    Lot l = all[i];
                    if (l.Block == plot.Block && (plot.Kind == AmenityKind.Square || l.Open))
                    {
                        mine.Add(l);
                        if (!at.ContainsKey(l.Id))
                        {
                            at[l.Id] = ids.Count;
                            ids.Add(l.Id);
                        }
                        plot.Lots.Add(at[l.Id]);
                    }
                }
                for (int i = 0; i < plot.Pieces.Count; i++)
                {
                    plot.Pieces[i].Lots = LotsUnder(plot.Pieces[i], mine, at);
                }
            }
            made = plots;
            lotIds = ids;
            lotAt = at;
        }

        private static AmenityPlot NewPlot(string id, AmenityKind kind, int block) => new AmenityPlot { Id = id, Kind = kind, Block = block };

        // The lots of a plot a piece's footprint touches (grown a little); the nearest one for a piece in the margin between lots.
        private static int[] LotsUnder(AmenityPiece p, List<Lot> mine, Dictionary<string, int> at)
        {
            var found = new List<int>(4);
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < mine.Count; i++)
            {
                RectOf(mine[i], out float x0, out float z0, out float x1, out float z1);
                if (Touches(p, x0, z0, x1, z1, 0.3f))
                {
                    found.Add(at[mine[i].Id]);
                }
                float dx = Math.Max(Math.Max(x0 - p.X, p.X - x1), 0f), dz = Math.Max(Math.Max(z0 - p.Z, p.Z - z1), 0f);
                if (dx * dx + dz * dz < best)
                {
                    best = dx * dx + dz * dz;
                    nearest = at[mine[i].Id];
                }
            }
            if (found.Count == 0 && nearest >= 0)
            {
                found.Add(nearest);
            }
            return found.ToArray();
        }

        // ---------------------------------------------------------------- a number mixed, never chance

        private static float Unit(string plot, int n)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; i < plot.Length; i++)
                {
                    h = (h ^ plot[i]) * 16777619u;
                }
                h = (h ^ (uint)n) * 16777619u;
                h ^= h >> 15;
                h *= 0x2c1b3c6du;
                h ^= h >> 12;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        private static int Pick(string plot, int n, int count) => Math.Min(count - 1, (int)(Unit(plot, n) * count));

        private static AmenityPiece Add(AmenityPlot plot, AmenityPieceKind kind, float x, float z, float yaw, int variant = 0)
        {
            Footprint(kind, out float across, out float along);
            var piece = new AmenityPiece
            {
                Kind = kind, X = (float)Math.Round(x, 2), Z = (float)Math.Round(z, 2), Yaw = (float)Math.Round(((yaw % 360f) + 360f) % 360f, 1), Variant = variant,
                HalfA = across, HalfD = along
            };
            plot.Pieces.Add(piece);
            return piece;
        }

        private static void Pave(AmenityPlot plot, float x0, float z0, float x1, float z1)
        {
            var piece = Add(plot, AmenityPieceKind.Paving, (x0 + x1) * 0.5f, (z0 + z1) * 0.5f, 0f);
            piece.HalfA = (float)Math.Round(Math.Abs(x1 - x0) * 0.5f, 2);
            piece.HalfD = (float)Math.Round(Math.Abs(z1 - z0) * 0.5f, 2);
        }

        // The turn that faces a piece at (x, z) towards (tx, tz), in degrees: its front is +Z at 0, +X at 90.
        private static float Face(float x, float z, float tx, float tz)
        {
            double yaw = Math.Atan2(tx - x, tz - z) * 180.0 / Math.PI;
            return (float)((yaw % 360.0 + 360.0) % 360.0);
        }

        // ---------------------------------------------------------------- a landmark block's green square

        // Block order: the first (110) has the statue, the second (111) the fountain, the third (113) a maple on a lawn.
        private static void Square(AmenityPlot plot, int which)
        {
            float cx = (plot.X0 + plot.X1) * 0.5f, cz = (plot.Z0 + plot.Z1) * 0.5f, hx = (plot.X1 - plot.X0) * 0.5f, hz = (plot.Z1 - plot.Z0) * 0.5f;
            bool lawn = which == 2, fountain = which == 1;
            float inner = lawn ? LawnHub : fountain ? FountainPlaza : StatuePlaza;
            // The paths: a plaza (not on the lawn square), and an arm to each street, the avenue and the south.
            if (!lawn)
            {
                Pave(plot, cx - inner, cz - inner, cx + inner, cz + inner);
            }
            Pave(plot, plot.X0, cz - PathHalf, cx - inner, cz + PathHalf);
            Pave(plot, cx + inner, cz - PathHalf, plot.X1, cz + PathHalf);
            Pave(plot, cx - PathHalf, cz + inner, cx + PathHalf, plot.Z1);
            Pave(plot, cx - PathHalf, plot.Z0 + SouthEnd, cx + PathHalf, cz - inner);
            if (lawn)
            {
                Add(plot, AmenityPieceKind.Tree, cx, cz, 0f, 4);
            }
            else
            {
                Add(plot, fountain ? AmenityPieceKind.Fountain : AmenityPieceKind.Statue, cx, cz, 0f);
            }
            // Benches round the middle on its four diagonals, facing it.
            float diagonal = lawn ? 3.6f : fountain ? 7.6f : 5.6f;
            for (int s = 0; s < 4; s++)
            {
                float u = (s & 1) == 0 ? diagonal : -diagonal, v = (s & 2) == 0 ? diagonal : -diagonal;
                Add(plot, AmenityPieceKind.Bench, cx + u, cz + v, Face(cx + u, cz + v, cx, cz));
            }
            // Four more along the arms, facing them: two on the street arms, two on the avenue's and the south one.
            Add(plot, AmenityPieceKind.Bench, cx - 16f, cz + 2.5f, 180f);
            Add(plot, AmenityPieceKind.Bench, cx + 16f, cz - 2.5f, 0f);
            Add(plot, AmenityPieceKind.Bench, cx + 2.6f, cz + 27f, 270f);
            Add(plot, AmenityPieceKind.Bench, cx - 2.6f, cz - 27f, 90f);
            // Lamps: at the plaza's corners (the lawn's: on its diagonals), two along the long arms.
            float lampAt = lawn ? 6.4f : inner - 0.8f;
            for (int s = 0; s < 4; s++)
            {
                float u = (s & 1) == 0 ? lampAt : -lampAt, v = (s & 2) == 0 ? lampAt : -lampAt;
                Add(plot, AmenityPieceKind.Lamp, cx + u, cz + v, 0f);
            }
            Add(plot, AmenityPieceKind.Lamp, cx + PathHalf + 0.9f, cz + 22f, 0f);
            Add(plot, AmenityPieceKind.Lamp, cx - PathHalf - 0.9f, cz - 22f, 0f);
            // Bins at three of the middle's entrances (the lawn's, beyond its benches).
            float bin = lawn ? 6.4f : inner;
            Add(plot, AmenityPieceKind.Bin, cx + 2.4f, cz + bin + 1.2f, 0f);
            Add(plot, AmenityPieceKind.Bin, cx - 2.4f, cz - bin - 1.2f, 0f);
            Add(plot, AmenityPieceKind.Bin, cx + bin + 1.2f, cz - 2.4f, 0f);
            // Bushes at the plaza's corners, two to each (the lawn's as a plaza of 7.4 m would have them).
            float corner = lawn ? 7.4f : inner;
            for (int s = 0; s < 4; s++)
            {
                float su = (s & 1) == 0 ? 1f : -1f, sv = (s & 2) == 0 ? 1f : -1f;
                Add(plot, AmenityPieceKind.Bush, cx + su * (corner + 1.8f), cz + sv * (corner - 3.2f), 0f, s % 2);
                Add(plot, AmenityPieceKind.Bush, cx + su * (corner - 3.2f), cz + sv * (corner + 1.8f), 0f, (s + 1) % 2);
            }
            // The lawn's trees on a grid with a jitter, a third of the places left open, none near a path or another piece.
            int columns = (int)Math.Floor((hx - EdgeClear + Jitter) / GridStepX), rows = (int)Math.Floor((hz - EdgeClear + Jitter) / GridStepZ);
            for (int j = -rows; j <= rows; j++)
            {
                for (int i = -columns; i <= columns; i++)
                {
                    int n = (j + rows) * 64 + i + columns;
                    if (Pick(plot.Id, n * 4, 3) == 0)
                    {
                        continue;
                    }
                    float u = i * GridStepX + (Unit(plot.Id, n * 4 + 1) * 2f - 1f) * Jitter, v = j * GridStepZ + (Unit(plot.Id, n * 4 + 2) * 2f - 1f) * Jitter;
                    if (Math.Abs(u) > hx - EdgeClear || Math.Abs(v) > hz - EdgeClear || NearPaths(plot, cx, cz, inner, lawn, cx + u, cz + v, Margin) || Crowded(plot, cx + u, cz + v, false))
                    {
                        continue;
                    }
                    Add(plot, AmenityPieceKind.Tree, cx + u, cz + v, Unit(plot.Id, n * 4 + 3) * 360f, Pick(plot.Id, n * 4 + 3, 4));
                    if (Pick(plot.Id, n * 4 + 2, 3) == 0)
                    {
                        float bx = cx + u + 1.9f, bz = cz + v + 1.4f;
                        if (!NearPaths(plot, cx, cz, inner, lawn, bx, bz, Margin * 0.5f) && !Crowded(plot, bx, bz, true))
                        {
                            Add(plot, AmenityPieceKind.Bush, bx, bz, 0f, Pick(plot.Id, n * 4, 2));
                        }
                    }
                }
            }
        }

        // True when a spot is within a distance of the square's paths or its plaza.
        private static bool NearPaths(AmenityPlot plot, float cx, float cz, float inner, bool lawn, float x, float z, float clear)
        {
            float u = Math.Abs(x - cx), v = Math.Abs(z - cz);
            if (u <= PathHalf + clear || v <= PathHalf + clear)
            {
                return true;
            }
            return !lawn && u <= inner + clear && v <= inner + clear;
        }

        // True when a place is within the least distance of a piece already stood: a tree keeps its distance from trees, a bush may stand beside its tree.
        private static bool Crowded(AmenityPlot plot, float x, float z, bool bush)
        {
            for (int i = 0; i < plot.Pieces.Count; i++)
            {
                AmenityPiece p = plot.Pieces[i];
                if (p.Kind == AmenityPieceKind.Paving)
                {
                    continue;
                }
                float dx = p.X - x, dz = p.Z - z;
                float least = p.Kind == AmenityPieceKind.Tree ? (bush ? 1.5f : TreeApart) : p.Kind == AmenityPieceKind.Bush ? 1.2f
                    : p.Kind == AmenityPieceKind.Fountain || p.Kind == AmenityPieceKind.Statue ? 8f : bush ? 1.5f : 3f;
                if (dx * dx + dz * dz < least * least)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------------------------------------------------------------- an open run

        // A run's ground: the rectangle its five single spaces make. False when the block has no run (never on the plan).
        private static bool RunGround(AmenityPlot plot)
        {
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            int spaces = 0;
            IReadOnlyList<Lot> all = LayoutRules.Lots;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Block != plot.Block || !all[i].Open)
                {
                    continue;
                }
                RectOf(all[i], out float a, out float b, out float c, out float d);
                x0 = Math.Min(x0, a);
                z0 = Math.Min(z0, b);
                x1 = Math.Max(x1, c);
                z1 = Math.Max(z1, d);
                spaces++;
            }
            plot.X0 = x0;
            plot.Z0 = z0;
            plot.X1 = x1;
            plot.Z1 = z1;
            return spaces > 0;
        }

        // Local to a run: u along the street from its south end, v back from the street's edge (the run lies on a block's west street, the street to its west).
        private static void Run(AmenityPlot plot)
        {
            float width = plot.Z1 - plot.Z0, uc = width * 0.5f;
            Func<float, float> x = v => plot.X0 + v;
            Func<float, float> z = u => plot.Z0 + u;
            int n = 0;
            switch (plot.Kind)
            {
                case AmenityKind.Pocket:
                    Pave(plot, x(0f), z(uc - 1.2f), x(12f), z(uc + 1.2f));
                    Pave(plot, x(12f), z(uc - 3.6f), x(19.2f), z(uc + 3.6f));
                    Add(plot, AmenityPieceKind.Bench, x(16f), z(uc - 2.4f), 0f);
                    Add(plot, AmenityPieceKind.Bench, x(16f), z(uc + 2.4f), 180f);
                    Add(plot, AmenityPieceKind.Lamp, x(18.6f), z(uc - 3f), 0f);
                    Add(plot, AmenityPieceKind.Lamp, x(18.6f), z(uc + 3f), 0f);
                    Add(plot, AmenityPieceKind.Bin, x(12.8f), z(uc + 3f), 0f);
                    float[][] anchors = { new[] { 24.5f, uc - 9.5f }, new[] { 25f, uc + 9f }, new[] { 7.5f, uc - 7.5f }, new[] { 8.5f, uc + 8f } };
                    for (int i = 0; i < anchors.Length; i++)
                    {
                        Tree(plot, x(anchors[i][0] + Jit(plot, n++, 1.2f)), z(anchors[i][1] + Jit(plot, n++, 1.2f)), n++, true);
                    }
                    break;
                case AmenityKind.Court:
                    Court(plot, x, z, uc);
                    Pave(plot, x(0f), z(uc - PathHalf), x(12.3f), z(uc + PathHalf));
                    Add(plot, AmenityPieceKind.Bench, x(7.5f), z(uc - 2.3f), 0f);
                    Add(plot, AmenityPieceKind.Bench, x(7.5f), z(uc + 2.3f), 180f);
                    Add(plot, AmenityPieceKind.Lamp, x(10.5f), z(uc - 2.3f), 0f);
                    Add(plot, AmenityPieceKind.Bin, x(4f), z(uc + 2.3f), 0f);
                    Tree(plot, x(29.5f + Jit(plot, n++, 1f)), z(uc - 8f + Jit(plot, n++, 1.2f)), n++, false);
                    Tree(plot, x(28.5f + Jit(plot, n++, 1f)), z(uc + 9f + Jit(plot, n++, 1.2f)), n++, false);
                    break;
                default:
                    Play(plot, x, z, uc);
                    Pave(plot, x(0f), z(uc - PathHalf), x(17f - PlayHalf), z(uc + PathHalf));
                    Add(plot, AmenityPieceKind.Bench, x(7.5f), z(uc - 2.3f), 0f);
                    Add(plot, AmenityPieceKind.Bench, x(7.5f), z(uc + 2.3f), 180f);
                    Add(plot, AmenityPieceKind.Bin, x(4f), z(uc + 2.3f), 0f);
                    Tree(plot, x(27f + Jit(plot, n++, 1f)), z(uc - 8.5f + Jit(plot, n++, 1.2f)), n++, true);
                    Tree(plot, x(28f + Jit(plot, n++, 1f)), z(uc + 8f + Jit(plot, n++, 1.2f)), n++, false);
                    Tree(plot, x(8.5f + Jit(plot, n++, 1f)), z(uc + 9.5f + Jit(plot, n++, 1.2f)), n++, false);
                    break;
            }
        }

        private static float Jit(AmenityPlot plot, int n, float reach) => (Unit(plot.Id, 100 + n) * 2f - 1f) * reach;

        private static void Tree(AmenityPlot plot, float x, float z, int n, bool bush)
        {
            Add(plot, AmenityPieceKind.Tree, x, z, Unit(plot.Id, 200 + n) * 360f, Pick(plot.Id, 300 + n, 4));
            if (bush)
            {
                Add(plot, AmenityPieceKind.Bush, x + 1.9f, z + 1.4f, 0f, Pick(plot.Id, 400 + n, 2));
            }
        }

        // The court: two of the game's half courts back to back, each with its hoop in from its baseline facing in, and the playground fence
        // round them, whole on three sides and open for a gate in the middle of the side on the street, as Birchwood's stands.
        private static void Court(AmenityPlot plot, Func<float, float> x, Func<float, float> z, float uc)
        {
            const float vc = 18.5f;
            float deep = HalfCourtDeep * CourtScale;
            float hoopIn = (HalfCourtDeep * 0.5f - HoopToCentre) * CourtScale;
            float south = uc - deep, north = uc + deep;
            Half(plot, x(vc), z(south + hoopIn), 0f);
            Half(plot, x(vc), z(north - hoopIn), 180f);
            float half = CourtWidth * 0.5f + 0.2f, fenceS = south - FenceNear, fenceN = north + FenceNear;
            Fence(plot, x(vc - half), z(fenceS), x(vc + half), z(fenceS));
            Fence(plot, x(vc - half), z(fenceN), x(vc + half), z(fenceN));
            Fence(plot, x(vc + half), z(fenceS), x(vc + half), z(fenceN));
            Fence(plot, x(vc - half), z(fenceS), x(vc - half), z(uc - GateWidth * 0.5f));
            Fence(plot, x(vc - half), z(uc + GateWidth * 0.5f), x(vc - half), z(fenceN));
        }

        // One half court: its hoop on the line the hoop faces (yaw 0 faces north), the court's plane a half court's depth in front of the baseline and turned
        // the half turn from the hoop, as the game places them.
        private static void Half(AmenityPlot plot, float hx, float hoopZ, float hoopYaw)
        {
            double a = hoopYaw * Math.PI / 180.0;
            float fx = (float)Math.Sin(a), fz = (float)Math.Cos(a), rx = (float)Math.Cos(a), rz = -(float)Math.Sin(a);
            float cx = hx + (fx * HoopToCentre + rx * HoopSide) * CourtScale, cz = hoopZ + (fz * HoopToCentre + rz * HoopSide) * CourtScale;
            AmenityPiece court = Add(plot, AmenityPieceKind.Court, cx, cz, hoopYaw + 180f);
            court.Scale = CourtScale;
            Add(plot, AmenityPieceKind.Hoop, hx, hoopZ, hoopYaw);
        }

        // The playground: the game's climbing frame in a square of the game's fence with a gate on the street's side.
        private static void Play(AmenityPlot plot, Func<float, float> x, Func<float, float> z, float uc)
        {
            const float vc = 17f;
            Add(plot, AmenityPieceKind.Climb, x(vc), z(uc), 0f);
            Fence(plot, x(vc - PlayHalf), z(uc - PlayHalf), x(vc + PlayHalf), z(uc - PlayHalf));
            Fence(plot, x(vc - PlayHalf), z(uc + PlayHalf), x(vc + PlayHalf), z(uc + PlayHalf));
            Fence(plot, x(vc + PlayHalf), z(uc - PlayHalf), x(vc + PlayHalf), z(uc + PlayHalf));
            Fence(plot, x(vc - PlayHalf), z(uc - PlayHalf), x(vc - PlayHalf), z(uc - GateWidth * 0.5f));
            Fence(plot, x(vc - PlayHalf), z(uc + GateWidth * 0.5f), x(vc - PlayHalf), z(uc + PlayHalf));
            Add(plot, AmenityPieceKind.Bush, x(vc + PlayHalf + 1.6f), z(uc - 6.5f), 0f, 0);
            Add(plot, AmenityPieceKind.Bush, x(vc + PlayHalf + 1.6f), z(uc + 6.5f), 0f, 1);
        }

        // A run of the game's fence from one end to the other: whole modules laid end to end centred on the run, a post at each end (one where two runs meet).
        private static void Fence(AmenityPlot plot, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az, length = (float)Math.Sqrt(dx * dx + dz * dz);
            if (length < FenceModule)
            {
                return;
            }
            int modules = (int)Math.Floor(length / FenceModule);
            float ux = dx / length, uz = dz / length;
            float yaw = (float)(Math.Atan2(ux, uz) * 180.0 / Math.PI), lead = (length - modules * FenceModule) * 0.5f;
            for (int i = 0; i < modules; i++)
            {
                float along = lead + (i + 0.5f) * FenceModule;
                Add(plot, AmenityPieceKind.Fence, ax + ux * along, az + uz * along, yaw);
            }
            Post(plot, ax, az, yaw);
            Post(plot, bx, bz, yaw);
        }

        private static void Post(AmenityPlot plot, float x, float z, float yaw)
        {
            for (int i = 0; i < plot.Pieces.Count; i++)
            {
                AmenityPiece p = plot.Pieces[i];
                if (p.Kind == AmenityPieceKind.Post && Math.Abs(p.X - x) < 0.05f && Math.Abs(p.Z - z) < 0.05f)
                {
                    return;
                }
            }
            Add(plot, AmenityPieceKind.Post, x, z, yaw);
        }
    }
}
