using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Amenities;
using RealLifeOverhaul.Landmarks;
using RealLifeOverhaul.Uptown;

// The parks and courts on Uptown's empty land (a player, 24 Nov 2026: "some plots of land ... remain completely undeveloped ... filling these spaces with
// public amenities, such as basketball courts or parks"), game-free, on the real plan: the three landmark blocks' green squares and the thirteen open
// runs' pocket greens, courts and playgrounds (their kinds, where they lie, every piece inside its ground and off the others), the lots under every
// piece, the walking ground flooded from the street's edge to every bench, plaza, gate and court, the giving way (a piece goes when and only when a lot
// under it is somebody's, a landmark's works take their whole square, the option off lays nothing), the same twice, and the sources and texts. Run alone
// with --amenities.
internal static partial class Program
{
    private const float AmenityCell = 0.5f;   // m: the walking ground's grid

    private static void AmenityChecks()
    {
        Small50Amenity();
        AmenityPlotChecks();
        AmenityFitChecks();
        AmenityWalkChecks();
        AmenityGiveWayChecks();
        AmenityCostChecks();
        AmenitySourceChecks();
        AmenityTextChecks();
    }

    // ---------------------------------------------------------------- the plots

    private static void AmenityPlotChecks()
    {
        IReadOnlyList<AmenityPlot> plots = AmenityRules.Plots;
        var squares = plots.Where(p => p.Kind == AmenityKind.Square).ToList();
        var runs = plots.Where(p => p.Kind != AmenityKind.Square).ToList();
        Check(plots.Count == AmenityRules.Squares + AmenityRules.Runs && squares.Count == 3 && runs.Count == 13, "amenities: three squares and thirteen runs (" + squares.Count + ", " + runs.Count + ")");
        Check(squares.Select(s => s.Block).SequenceEqual(new[] { 110, 111, 113 }) && LayoutRules.KeptForLandmarks.OrderBy(b => b).SequenceEqual(squares.Select(s => s.Block)),
            "amenities: the squares are the landmarks' own blocks, 110, 111 and 113, in block order");
        Check(AmenityRules.CountOf(AmenityKind.Pocket) == 5 && AmenityRules.CountOf(AmenityKind.Court) == 4 && AmenityRules.CountOf(AmenityKind.Playground) == 4,
            "amenities: the runs in the plan's order are pocket greens, courts and playgrounds three in turn: 5, 4, 4");
        bool kindsInTurn = true;
        for (int i = 0; i < runs.Count; i++)
        {
            kindsInTurn &= runs[i].Kind == AmenityRules.RunKind(i);
        }
        Check(kindsInTurn, "amenities: run number n is a pocket green, a court or a playground by n modulo 3");
        Check(squares[0].Pieces.Any(p => p.Kind == AmenityPieceKind.Statue) && squares[1].Pieces.Any(p => p.Kind == AmenityPieceKind.Fountain)
              && squares[2].Pieces.Any(p => p.Kind == AmenityPieceKind.Tree && p.Variant == 4) && squares.All(s => s.Pieces.Count(p => p.Kind == AmenityPieceKind.Bench) == 8),
            "amenities: the first square has the statue, the second the fountain, the third a maple on a lawn, each with eight benches");
        foreach (AmenityPlot s in squares)
        {
            int trees = s.Pieces.Count(p => p.Kind == AmenityPieceKind.Tree);
            Check(trees >= 10 && trees <= 26 && s.Pieces.Count(p => p.Kind == AmenityPieceKind.Lamp) == 6 && s.Pieces.Count(p => p.Kind == AmenityPieceKind.Bin) == 3
                  && s.Pieces.Count(p => p.Kind == AmenityPieceKind.Bush) >= 8 && s.Pieces.Count(p => p.Kind == AmenityPieceKind.Paving) >= 4,
                "amenities: square " + s.Block + " has its lawn of trees (" + trees + "), six lamps, three bins, bushes and its paths");
        }
        foreach (AmenityPlot r in runs)
        {
            int lots = r.Lots.Count;
            float along = r.Z1 - r.Z0, back = r.X1 - r.X0;
            Check(lots == LayoutRules.OpenRunSpaces && along >= 34.9f && along <= 41.1f && Math.Abs(back - 35f) < 0.01f,
                "amenities: run " + r.Block + " is its five spaces, " + along.ToString("F1", CultureInfo.InvariantCulture) + " m along the street and " + back.ToString("F1", CultureInfo.InvariantCulture) + " back (" + lots + " lots)");
        }
        // The lots: every lot of the three blocks and every open space of the thirteen, and no other.
        int expected = LayoutRules.Lots.Count(l => squares.Any(s => s.Block == l.Block)) + LayoutRules.Lots.Count(l => l.Open && runs.Any(r => r.Block == l.Block));
        Check(AmenityRules.AllLots.Count == expected && runs.Sum(r => r.Lots.Count) == 65 && squares.Sum(s => s.Lots.Count) >= 20,
            "amenities: the lots under the plots are every lot of the landmarks' blocks and the open runs' 65 spaces (" + AmenityRules.AllLots.Count + " of " + expected + ")");
        Check(runs.Select(r => r.Lots.Count).All(n => n == 5) && AmenityRules.AllLots.Distinct().Count() == AmenityRules.AllLots.Count, "amenities: each run holds its five spaces, none shared with another plot");
        int pieces = AmenityRules.PieceCount();
        Check(pieces > 400 && pieces <= AmenityRules.PiecesMost, "amenities: the pieces number " + pieces + ", within the cap of " + AmenityRules.PiecesMost);
        // The same twice, from a fresh making.
        IReadOnlyList<AmenityPlot> again = AmenityRules.Rebuild(out IReadOnlyList<string> lotsAgain);
        bool same = again.Count == plots.Count && lotsAgain.SequenceEqual(AmenityRules.AllLots);
        for (int p = 0; same && p < plots.Count; p++)
        {
            same = again[p].Id == plots[p].Id && again[p].Kind == plots[p].Kind && again[p].Pieces.Count == plots[p].Pieces.Count;
            for (int i = 0; same && i < plots[p].Pieces.Count; i++)
            {
                AmenityPiece a = plots[p].Pieces[i], b = again[p].Pieces[i];
                same = a.Kind == b.Kind && a.X == b.X && a.Z == b.Z && a.Yaw == b.Yaw && a.Variant == b.Variant && a.Lots.SequenceEqual(b.Lots);
            }
        }
        Check(same, "amenities: made twice, every plot and piece is the same, to the centimetre");
        // Another plot's id changes the jitter: two runs of one kind never lay their trees alike.
        var pockets = runs.Where(r => r.Kind == AmenityKind.Pocket).ToList();
        Check(pockets.Select(p => string.Join(",", p.Pieces.Where(q => q.Kind == AmenityPieceKind.Tree).Select(q => (q.X - p.X0).ToString("F2", CultureInfo.InvariantCulture) + ":" + (q.Z - p.Z0).ToString("F2", CultureInfo.InvariantCulture)))).Distinct().Count() == pockets.Count,
            "amenities: the trees of two pocket greens are never in the same places (a number mixed from the plot stands in for chance)");
    }

    // ---------------------------------------------------------------- the fit

    private static void AmenityFitChecks()
    {
        int outside = 0, clash = 0, bare = 0, noLot = 0, strayLot = 0, treeOnPath = 0, edgy = 0;
        var examples = new List<string>();
        foreach (AmenityPlot plot in AmenityRules.Plots)
        {
            List<AmenityPiece> solids = plot.Pieces.Where(p => p.Kind != AmenityPieceKind.Paving).ToList();
            foreach (AmenityPiece p in plot.Pieces)
            {
                float inset = plot.Kind == AmenityKind.Square || p.Kind == AmenityPieceKind.Paving ? 0f : AmenityRules.RunInset - 0.05f;
                (float lx0, float lz0, float lx1, float lz1) = AmenityBounds(p);
                if (lx0 < plot.X0 + inset - 0.001f || lz0 < plot.Z0 + inset - 0.001f || lx1 > plot.X1 - inset + 0.001f || lz1 > plot.Z1 - inset + 0.001f)
                {
                    // A path runs to the street's edge on purpose, and a square's arms to its block's edges: only the side they open on is outside.
                    bool pathOpening = p.Kind == AmenityPieceKind.Paving && lx0 >= plot.X0 - 0.001f && lz0 >= plot.Z0 - 0.001f && lx1 <= plot.X1 + 0.001f && lz1 <= plot.Z1 + 0.001f;
                    if (!pathOpening)
                    {
                        outside++;
                        examples.Add(plot.Id + " " + p.Kind + " at " + p.X.ToString("F1", CultureInfo.InvariantCulture) + "," + p.Z.ToString("F1", CultureInfo.InvariantCulture));
                    }
                }
                if (p.Lots == null || p.Lots.Length == 0)
                {
                    noLot++;
                }
                else
                {
                    strayLot += p.Lots.Count(l => !plot.Lots.Contains(l));
                }
            }
            for (int i = 0; i < solids.Count; i++)
            {
                for (int j = i + 1; j < solids.Count; j++)
                {
                    if (AmenityMayOverlap(solids[i], solids[j]) || !AmenityOverlap(solids[i], solids[j], 0.03f))
                    {
                        continue;
                    }
                    clash++;
                    examples.Add(plot.Id + " " + solids[i].Kind + " over " + solids[j].Kind + " at " + solids[i].X.ToString("F1", CultureInfo.InvariantCulture) + "," + solids[i].Z.ToString("F1", CultureInfo.InvariantCulture));
                }
            }
            // A tree or bush never stands on a path.
            foreach (AmenityPiece t in solids.Where(p => p.Kind == AmenityPieceKind.Tree || p.Kind == AmenityPieceKind.Bush))
            {
                foreach (AmenityPiece paving in plot.Pieces.Where(p => p.Kind == AmenityPieceKind.Paving))
                {
                    float gx = Math.Max(Math.Abs(t.X - paving.X) - paving.HalfA, 0f), gz = Math.Max(Math.Abs(t.Z - paving.Z) - paving.HalfD, 0f);
                    float least = t.Kind == AmenityPieceKind.Tree ? t.HalfA + 0.4f : t.HalfA + 0.2f;
                    if (gx * gx + gz * gz < least * least && !(plot.Kind == AmenityKind.Square && t.Variant == 4 && t.Kind == AmenityPieceKind.Tree && Math.Abs(t.X - (plot.X0 + plot.X1) * 0.5f) < 0.01f && gx * gx + gz * gz >= 2.0f * 2.0f))
                    {
                        treeOnPath++;
                        examples.Add(plot.Id + " " + t.Kind + " on a path at " + t.X.ToString("F1", CultureInfo.InvariantCulture) + "," + t.Z.ToString("F1", CultureInfo.InvariantCulture));
                    }
                }
            }
            // A square's trees keep off its edge (the streets' own trees and pavements are beyond it).
            if (plot.Kind == AmenityKind.Square)
            {
                edgy += plot.Pieces.Count(p => p.Kind == AmenityPieceKind.Tree && (p.X - plot.X0 < AmenityRules.EdgeClear - 0.01f || plot.X1 - p.X < AmenityRules.EdgeClear - 0.01f
                                                                                  || p.Z - plot.Z0 < AmenityRules.EdgeClear - 0.01f || plot.Z1 - p.Z < AmenityRules.EdgeClear - 0.01f));
            }
            bare += plot.Pieces.Count(p => p.Kind != AmenityPieceKind.Paving && p.Lots.Length == 0);
        }
        Check(outside == 0, "amenities: every piece's turned footprint is inside its plot's ground, a run's a little inside its lots' edge (" + outside + " outside" + AmenityExamples(examples, "outside") + ")");
        Check(clash == 0, "amenities: no two pieces stand through each other, but the court's plane under its hoops and a fence's modules end to end (" + clash + " clash" + AmenityExamples(examples, "over") + ")");
        Check(treeOnPath == 0, "amenities: no tree or bush stands on a path (" + treeOnPath + AmenityExamples(examples, "path") + ")");
        Check(edgy == 0, "amenities: a square's trees keep their distance from the block's edge (" + edgy + ")");
        Check(noLot == 0 && strayLot == 0 && bare == 0, "amenities: every piece lists the lots under it, all of its own plot's (" + noLot + " with none, " + strayLot + " from another plot)");
        // The lots listed are the lots the footprint touches, no more.
        int missed = 0, extra = 0;
        foreach (AmenityPlot plot in AmenityRules.Plots)
        {
            foreach (AmenityPiece p in plot.Pieces)
            {
                var touching = new List<int>();
                foreach (int l in plot.Lots)
                {
                    Lot lot = LayoutRules.ById[AmenityRules.AllLots[l]];
                    AmenityRules.RectOf(lot, out float x0, out float z0, out float x1, out float z1);
                    if (AmenityRules.Touches(p, x0, z0, x1, z1, 0.3f))
                    {
                        touching.Add(l);
                    }
                }
                missed += touching.Count > 0 ? touching.Count(l => !p.Lots.Contains(l)) : 0;
                extra += touching.Count > 0 ? p.Lots.Count(l => !touching.Contains(l)) : 0;
            }
        }
        Check(missed == 0 && extra == 0, "amenities: a piece lists exactly the lots its footprint touches (" + missed + " left out, " + extra + " too many)");
        // A court and a fence over several spaces: the lots of a court's plane are at least two, so one space bought takes only the pieces over it.
        var courtPlot = AmenityRules.Plots.First(p => p.Kind == AmenityKind.Court);
        Check(courtPlot.Pieces.Where(p => p.Kind == AmenityPieceKind.Court).All(p => p.Lots.Length >= 2) && courtPlot.Pieces.Any(p => p.Lots.Length == 1),
            "amenities: a court's plane lies over two spaces or more, its benches and lamps over one: a space bought takes only what stands over it");
        // The kinds' make: a court's two hoops face the middle, its fence has a gate, a playground's frame stands in its fence.
        foreach (AmenityPlot c in AmenityRules.Plots.Where(p => p.Kind == AmenityKind.Court))
        {
            var hoops = c.Pieces.Where(p => p.Kind == AmenityPieceKind.Hoop).OrderBy(p => p.Z).ToList();
            var planes = c.Pieces.Where(p => p.Kind == AmenityPieceKind.Court).ToList();
            bool facing = hoops.Count == 2 && Math.Abs(hoops[0].Yaw) < 0.1f && Math.Abs(hoops[1].Yaw - 180f) < 0.1f && planes.Count == 2 && planes.All(p => Math.Abs(p.Scale - AmenityRules.CourtScale) < 0.001f);
            bool inside = hoops.Count == 2 && hoops[0].Z < planes.Min(p => p.Z) && hoops[1].Z > planes.Max(p => p.Z);
            Check(facing && inside && c.Pieces.Count(p => p.Kind == AmenityPieceKind.Fence) >= 28, "amenities: court " + c.Block + " has its two half courts back to back, a hoop at each end facing in, and a fence of whole modules");
        }
        foreach (AmenityPlot g in AmenityRules.Plots.Where(p => p.Kind == AmenityKind.Playground))
        {
            AmenityPiece frame = g.Pieces.Single(p => p.Kind == AmenityPieceKind.Climb);
            var modules = g.Pieces.Where(p => p.Kind == AmenityPieceKind.Fence).ToList();
            bool fenced = modules.Count >= 20 && modules.All(m => Math.Abs(m.X - frame.X) <= AmenityRules.PlayHalf + 0.5f && Math.Abs(m.Z - frame.Z) <= AmenityRules.PlayHalf + 0.5f);
            Check(fenced && g.Pieces.Count(p => p.Kind == AmenityPieceKind.Bench) == 2 && g.Pieces.Count(p => p.Kind == AmenityPieceKind.Tree) == 3, "amenities: playground " + g.Block + " has the climbing frame in its fence, two benches and three trees");
        }
        foreach (AmenityPlot p in AmenityRules.Plots.Where(p => p.Kind == AmenityKind.Pocket))
        {
            Check(p.Pieces.Count(q => q.Kind == AmenityPieceKind.Tree) == 4 && p.Pieces.Count(q => q.Kind == AmenityPieceKind.Bench) == 2 && p.Pieces.Count(q => q.Kind == AmenityPieceKind.Lamp) == 2
                  && p.Pieces.Count(q => q.Kind == AmenityPieceKind.Bin) == 1 && p.Pieces.Count(q => q.Kind == AmenityPieceKind.Bush) == 4, "amenities: pocket green " + p.Block + " has four trees and four bushes, two benches, two lamps and a bin");
        }
    }

    private static string AmenityExamples(List<string> examples, string word)
    {
        var some = examples.Where(e => e.Contains(word)).Take(80).ToList();
        return some.Count > 0 ? "; " + string.Join("; ", some) : string.Empty;
    }

    // A piece's turned footprint's reach on the world's axes.
    private static (float, float, float, float) AmenityBounds(AmenityPiece p)
    {
        double yaw = p.Yaw * Math.PI / 180.0, s = Math.Sin(yaw), c = Math.Cos(yaw);
        double ex = Math.Abs(c) * p.HalfA + Math.Abs(s) * p.HalfD, ez = Math.Abs(s) * p.HalfA + Math.Abs(c) * p.HalfD;
        return ((float)(p.X - ex), (float)(p.Z - ez), (float)(p.X + ex), (float)(p.Z + ez));
    }

    // Pairs that are meant to touch: the court's plane, a flat surface, under its hoops and a hair under its fence, a fence's modules and posts end to end.
    private static bool AmenityMayOverlap(AmenityPiece a, AmenityPiece b)
    {
        bool Fenceish(AmenityPieceKind k) => k == AmenityPieceKind.Fence || k == AmenityPieceKind.Post;
        if (a.Kind == AmenityPieceKind.Court || b.Kind == AmenityPieceKind.Court)
        {
            AmenityPiece other = a.Kind == AmenityPieceKind.Court ? b : a;
            return other.Kind == AmenityPieceKind.Hoop || other.Kind == AmenityPieceKind.Court || Fenceish(other.Kind);
        }
        return Fenceish(a.Kind) && Fenceish(b.Kind);
    }

    // Two turned footprints, each shrunk a little, overlapping (separating axes).
    private static bool AmenityOverlap(AmenityPiece a, AmenityPiece b, float shrink)
    {
        double[][] axes = new double[4][];
        int k = 0;
        foreach (AmenityPiece p in new[] { a, b })
        {
            double yaw = p.Yaw * Math.PI / 180.0;
            axes[k++] = new[] { Math.Cos(yaw), -Math.Sin(yaw) };   // across its front
            axes[k++] = new[] { Math.Sin(yaw), Math.Cos(yaw) };    // along it
        }
        foreach (double[] axis in axes)
        {
            (double a0, double a1) = AmenityProject(a, axis, shrink);
            (double b0, double b1) = AmenityProject(b, axis, shrink);
            if (a1 < b0 || b1 < a0)
            {
                return false;
            }
        }
        return true;
    }

    private static (double, double) AmenityProject(AmenityPiece p, double[] axis, float shrink)
    {
        double yaw = p.Yaw * Math.PI / 180.0, s = Math.Sin(yaw), c = Math.Cos(yaw);
        double mid = p.X * axis[0] + p.Z * axis[1];
        double reach = Math.Abs(c * axis[0] - s * axis[1]) * Math.Max(0, p.HalfA - shrink) + Math.Abs(s * axis[0] + c * axis[1]) * Math.Max(0, p.HalfD - shrink);
        return (mid - reach, mid + reach);
    }

    // ---------------------------------------------------------------- the walking ground

    // Each plot's ground on a grid of half metres: a cell is blocked by the solid pieces (their footprints and a body's width round them), and the ground is flooded
    // from the cells at the street's edge where a path opens. Every bench's front, every gate's far side, the court's middle, the frame's side and the plaza must be reached.
    private static void AmenityWalkChecks()
    {
        const float body = 0.35f;
        int plots = 0;
        var failures = new List<string>();
        foreach (AmenityPlot plot in AmenityRules.Plots)
        {
            plots++;
            int nx = (int)Math.Ceiling((plot.X1 - plot.X0) / AmenityCell), nz = (int)Math.Ceiling((plot.Z1 - plot.Z0) / AmenityCell);
            var blocked = new bool[nx, nz];
            var reached = new bool[nx, nz];
            foreach (AmenityPiece p in plot.Pieces.Where(q => q.Kind != AmenityPieceKind.Paving && q.Kind != AmenityPieceKind.Court))
            {
                (float x0, float z0, float x1, float z1) = AmenityBounds(p);
                float grow = body + (p.Kind == AmenityPieceKind.Fence || p.Kind == AmenityPieceKind.Post ? 0.05f : 0f);
                for (int i = Math.Max(0, (int)((x0 - grow - plot.X0) / AmenityCell)); i < nx && plot.X0 + i * AmenityCell <= x1 + grow; i++)
                {
                    for (int j = Math.Max(0, (int)((z0 - grow - plot.Z0) / AmenityCell)); j < nz && plot.Z0 + j * AmenityCell <= z1 + grow; j++)
                    {
                        float cx = plot.X0 + (i + 0.5f) * AmenityCell, cz = plot.Z0 + (j + 0.5f) * AmenityCell;
                        if (AmenityInside(p, cx, cz, grow))
                        {
                            blocked[i, j] = true;
                        }
                    }
                }
            }
            // The cells a path opens on at the edge: the paving's cells touching the plot's boundary.
            var queue = new Queue<(int, int)>();
            foreach (AmenityPiece paving in plot.Pieces.Where(q => q.Kind == AmenityPieceKind.Paving))
            {
                for (int i = 0; i < nx; i++)
                {
                    for (int j = 0; j < nz; j++)
                    {
                        float cx = plot.X0 + (i + 0.5f) * AmenityCell, cz = plot.Z0 + (j + 0.5f) * AmenityCell;
                        bool onEdge = i == 0 || j == 0 || i == nx - 1 || j == nz - 1;
                        bool onPath = Math.Abs(cx - paving.X) <= paving.HalfA && Math.Abs(cz - paving.Z) <= paving.HalfD;
                        if (onEdge && onPath && !blocked[i, j] && !reached[i, j] && (plot.Kind == AmenityKind.Square ? true : i == 0))
                        {
                            reached[i, j] = true;
                            queue.Enqueue((i, j));
                        }
                    }
                }
            }
            int[] di = { 1, -1, 0, 0 }, dj = { 0, 0, 1, -1 };
            while (queue.Count > 0)
            {
                (int i, int j) = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int ni = i + di[d], nj = j + dj[d];
                    if (ni >= 0 && nj >= 0 && ni < nx && nj < nz && !blocked[ni, nj] && !reached[ni, nj])
                    {
                        reached[ni, nj] = true;
                        queue.Enqueue((ni, nj));
                    }
                }
            }
            bool Reaches(float x, float z)
            {
                int i = (int)((x - plot.X0) / AmenityCell), j = (int)((z - plot.Z0) / AmenityCell);
                return i >= 0 && j >= 0 && i < nx && j < nz && reached[i, j];
            }
            foreach (AmenityPiece bench in plot.Pieces.Where(q => q.Kind == AmenityPieceKind.Bench))
            {
                double yaw = bench.Yaw * Math.PI / 180.0;
                if (!Reaches(bench.X + (float)Math.Sin(yaw) * 1.1f, bench.Z + (float)Math.Cos(yaw) * 1.1f))
                {
                    failures.Add(plot.Id + " bench at " + bench.X.ToString("F1", CultureInfo.InvariantCulture) + "," + bench.Z.ToString("F1", CultureInfo.InvariantCulture));
                }
            }
            foreach (AmenityPiece big in plot.Pieces.Where(q => q.Kind == AmenityPieceKind.Statue || q.Kind == AmenityPieceKind.Fountain))
            {
                if (!Reaches(big.X + big.HalfA + 0.9f, big.Z) || !Reaches(big.X, big.Z + big.HalfD + 0.9f))
                {
                    failures.Add(plot.Id + " the plaza round the " + big.Kind);
                }
            }
            if (plot.Kind == AmenityKind.Court)
            {
                AmenityPiece[] planes = plot.Pieces.Where(q => q.Kind == AmenityPieceKind.Court).ToArray();
                float mx = planes.Average(q => q.X), mz = planes.Average(q => q.Z);
                if (!Reaches(mx, mz))
                {
                    failures.Add(plot.Id + " the court's middle (the gate leads nowhere)");
                }
            }
            if (plot.Kind == AmenityKind.Playground)
            {
                AmenityPiece frame = plot.Pieces.Single(q => q.Kind == AmenityPieceKind.Climb);
                if (!Reaches(frame.X - 3.2f, frame.Z) || !Reaches(frame.X + 3.2f, frame.Z + 3.2f))
                {
                    failures.Add(plot.Id + " the ground round the climbing frame");
                }
            }
        }
        Check(failures.Count == 0, "amenities: the walking ground, flooded from the street's edge where a path opens, reaches every bench's front, every plaza, the courts' middles and the playgrounds' frames (" + plots + " plots; not reached: " + string.Join("; ", failures.Take(4)) + ")");
        // The fence's gate is open on the street's side and shut on the other three, and the path runs from the street's edge to it.
        foreach (AmenityPlot plot in AmenityRules.Plots.Where(p => p.Kind == AmenityKind.Court || p.Kind == AmenityKind.Playground))
        {
            AmenityPiece path = plot.Pieces.Where(q => q.Kind == AmenityPieceKind.Paving).OrderBy(q => q.X).First();
            float line = path.X + path.HalfA;
            bool opensOnStreet = Math.Abs((path.X - path.HalfA) - plot.X0) < 0.01f;
            var fence = plot.Pieces.Where(q => q.Kind == AmenityPieceKind.Fence || q.Kind == AmenityPieceKind.Post).ToList();
            bool gateClear = fence.All(m =>
            {
                (float x0, float z0, float x1, float z1) = AmenityBounds(m);
                return x1 < line - 0.4f || x0 > line + 0.4f || z1 < path.Z - AmenityRules.GateWidth * 0.5f + 0.25f || z0 > path.Z + AmenityRules.GateWidth * 0.5f - 0.25f;
            });
            bool fenceBeside = fence.Any(m => Math.Abs(m.X - line) < 0.2f && Math.Abs(m.Z - path.Z) < AmenityRules.GateWidth * 0.5f + AmenityRules.FenceModule + 0.5f);
            Check(opensOnStreet && gateClear && fenceBeside && path.HalfD * 2f <= AmenityRules.GateWidth + 0.01f, "amenities: " + plot.Id + "'s path opens on the street and ends in a gate in the fence, which is wider than the path (" + opensOnStreet + ", " + gateClear + ", " + fenceBeside + ")");
        }
    }

    // True when a spot is within a grown footprint of a piece.
    private static bool AmenityInside(AmenityPiece p, float x, float z, float grow)
    {
        double yaw = p.Yaw * Math.PI / 180.0, s = Math.Sin(yaw), c = Math.Cos(yaw);
        double dx = x - p.X, dz = z - p.Z, across = dx * c - dz * s, along = dx * s + dz * c;
        return Math.Abs(across) <= p.HalfA + grow && Math.Abs(along) <= p.HalfD + grow;
    }

    // ---------------------------------------------------------------- giving way

    private static void AmenityGiveWayChecks()
    {
        int lots = AmenityRules.AllLots.Count;
        var none = new bool[lots];
        var all = Enumerable.Repeat(true, lots).ToArray();
        int goneNone = 0, goneAll = 0, total = 0;
        foreach (AmenityPlot plot in AmenityRules.Plots)
        {
            foreach (AmenityPiece p in plot.Pieces)
            {
                total++;
                goneNone += AmenityRules.Gone(p, none) ? 1 : 0;
                goneAll += AmenityRules.Gone(p, all) ? 1 : 0;
            }
        }
        Check(goneNone == 0 && goneAll == total, "amenities: with no land claimed no piece goes, with all of it claimed every piece goes (" + goneNone + ", " + goneAll + " of " + total + ")");
        // The look reads a lot as somebody's through DistrictBuildings.Occupied (Wiring.AmenityLinks), which is true for a lot with a building from the first day, a leased office,
        // or a lot something of the game's stands into or a big place holds (BuildingsRules.Clear): on the real plan none of the lots under an amenity is any of them, or its
        // pieces would go at the first look behind the loading screen and the parks and courts would never be seen.
        List<BuildingsLot> plan = UptownRealPlan();
        HashSet<string> dayOne = UptownIds(plan, BuildingsRules.Built(plan, LandmarkRules.OwnBlock, 0f, 1f, new List<int>()));
        dayOne.UnionWith(UptownIds(plan, BuildingsRules.Leased(plan, new List<int>())));
        int inPlan = 0, builtOn = 0, notClear = 0;
        foreach (string lot in AmenityRules.AllLots)
        {
            inPlan += plan.Any(l => l.Id == lot) ? 1 : 0;
            builtOn += dayOne.Contains(lot) ? 1 : 0;
            notClear += BuildingsRules.Clear(lot) ? 0 : 1;
        }
        Check(inPlan == lots && builtOn == 0 && notClear == 0,
            "amenities: every one of the " + lots + " lots under a piece is a lot of the plan with no building from the first day, no lease and nothing of the game's or a big place's on it (" + inPlan
            + " in the plan, " + builtOn + " built or leased, " + notClear + " not clear), so no piece gives way before anybody has the land");
        // A piece goes when and only when a lot under it is claimed; a claim on one run touches no other plot.
        int wrongIf = 0, wrongOther = 0, partial = 0, runsChecked = 0;
        foreach (AmenityPlot plot in AmenityRules.Plots)
        {
            foreach (int lot in plot.Lots)
            {
                var one = new bool[lots];
                one[lot] = true;
                foreach (AmenityPlot other in AmenityRules.Plots)
                {
                    foreach (AmenityPiece p in other.Pieces)
                    {
                        bool gone = AmenityRules.Gone(p, one);
                        if (gone != p.Lots.Contains(lot))
                        {
                            wrongIf++;
                        }
                        if (other != plot && gone)
                        {
                            wrongOther++;
                        }
                    }
                }
            }
            if (plot.Kind != AmenityKind.Square)
            {
                // One space of a run bought takes the pieces over it and never the whole run: each of its five spaces, and the middle one takes something.
                runsChecked++;
                foreach (int lot in plot.Lots)
                {
                    var one = new bool[lots];
                    one[lot] = true;
                    int gone = plot.Pieces.Count(p => AmenityRules.Gone(p, one));
                    partial += gone < plot.Pieces.Count ? 0 : 1;
                }
                var middle = new bool[lots];
                middle[plot.Lots[2]] = true;
                partial += plot.Pieces.Any(p => AmenityRules.Gone(p, middle)) ? 0 : 1;
            }
        }
        Check(wrongIf == 0 && wrongOther == 0, "amenities: a piece goes when and only when a lot under it is claimed, and a claim never reaches another plot's pieces (" + wrongIf + " wrong, " + wrongOther + " across plots)");
        Check(partial == 0 && runsChecked == 13, "amenities: one space of a run bought takes only the pieces over it and never the whole run, in each of the " + runsChecked + " runs (" + partial + " wrong)");
        // A landmark's works take the whole square: every lot of the block is its site's.
        foreach (AmenityPlot square in AmenityRules.Plots.Where(p => p.Kind == AmenityKind.Square))
        {
            var site = new bool[lots];
            foreach (int l in square.Lots)
            {
                site[l] = true;
            }
            Check(square.Pieces.All(p => AmenityRules.Gone(p, site)) && AmenityRules.Plots.Where(p => p != square).All(p => p.Pieces.All(q => !AmenityRules.Gone(q, site))),
                "amenities: when the works begin on a landmark's block its whole square goes, and no other plot's piece with it (" + square.Block + ")");
        }
        // The lots a square's pieces list are lots of the first block's, the plan's own: the works claim them by the same ids.
        Check(AmenityRules.Plots.Where(p => p.Kind == AmenityKind.Square).All(p => p.Lots.All(l => LayoutRules.ById[AmenityRules.AllLots[l]].First)),
            "amenities: the squares stand on the first block's lots, where the landmarks' sites are");
        Check(AmenityRules.LotIndex("landmark:tower") == -1 && AmenityRules.LotIndex(null) == -1 && AmenityRules.LotIndex(AmenityRules.AllLots[0]) == 0 && AmenityRules.PlotOfLot(AmenityRules.AllLots[0]) != null
              && AmenityRules.PlotOfLot(LayoutRules.Lots.First(l => !AmenityRules.AllLots.Contains(l.Id)).Id) == null, "amenities: a lot of the plan with no amenity answers none, a lot under one answers its plot");
        // Nothing is claimed that has no amenity: the claims array is indexed by the amenities' own list.
        Check(AmenityRules.Gone(new AmenityPiece { Lots = new[] { 999 } }, none) == false && AmenityRules.Gone(new AmenityPiece { Lots = new int[0] }, all) == false, "amenities: a piece with no known lot never goes by a wrong index");
    }

    // ---------------------------------------------------------------- the frame cost test

    private static void AmenityCostChecks()
    {
        AmenityPlot first = AmenityRules.Plots[0];
        float mx = (first.X0 + first.X1) * 0.5f, mz = (first.Z0 + first.Z1) * 0.5f;
        Check(AmenityRules.NearestPlot(mx, mz) < 0.01f && AmenityRules.NearestPlot(mx + 30f, mz) > 1f && AmenityRules.NearestPlot(mx + 5000f, mz + 5000f) > AmenityRules.CostNear,
            "amenities cost: the nearest plot is none away at a plot's middle and many metres from a far place");
        Check(AmenityRules.CostPasses(10.4f, 10f) && !AmenityRules.CostPasses(10.6f, 10f) && AmenityRules.CostPasses(9f, 10f) && !AmenityRules.CostPasses(10.5f, 10f),
            "amenities cost: the pieces in view may add 0.5 ms to the frame, no more (a faster frame with them passes)");
        string cost = ModSource(@"Amenities\AmenityDirector.Cost.cs"), game = ModSource(@"Amenities\AmenityGame.cs");
        Check(cost.Contains("near > AmenityRules.CostNear") && cost.Contains("Settings.UptownAmenities") && cost.Contains("_costing") && MethodText(cost, "private IEnumerator Cost(float near)").Contains("finally")
              && cost.IndexOf("AmenityGame.Show(true);", cost.IndexOf("finally", StringComparison.Ordinal), StringComparison.Ordinal) > 0 && cost.Contains("RunPlace") == false
              && ModSource(@"Amenities\AmenityGuide.cs").Contains("AmenityDirector.TestCost, \"Uptown check (amenities frame cost)\", RunPlace.UptownLot"),
            "amenities cost: the test is refused away from the plots and while it runs, shows the pieces again however it ends, and is a check of the test run at an open lot");
        Check(game.Contains("_holder.SetActive(shown);") && ModSource(@"Amenities\AmenityDirector.cs").Contains("enabled = AmenityGame.Standing > 0;"),
            "amenities cost: the pieces are put out of the picture all together by their one holder, and the director is switched off once none stands");
    }

    // ---------------------------------------------------------------- the sources

    private static void AmenitySourceChecks()
    {
        string settings = ModSource(@"Core\Settings.cs");
        Check(settings.Contains("public const string UptownAmenitiesId = \"uptown_amenities\";") && settings.Contains("public static bool UptownAmenities = true;")
              && settings.Contains("UptownAmenities = Bool(modId, UptownAmenitiesId, UptownAmenities);"), "amenities sources: their option is on by default and read");
        Check(ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"uptown_amenities\", CityScope.NewYork,") && ModSource(@"Meta\OptionsTree.cs").Contains("S(\"uptown_amenities\").For(\"uptown_amenities\").Main(\"uptown_amenities\")"),
            "amenities sources: New York's in the city table, their own section of the options");
        string guide = ModSource(@"Amenities\AmenityGuide.cs");
        Check(guide.Contains("new ToggleOption(Settings.UptownAmenitiesId, \"reallife_uptown_amenities_enabled\", true, on => Settings.UptownAmenities = on)") && guide.Contains(".Owns(Settings.UptownAmenitiesId)")
              && guide.Contains(".NeedsReload(Settings.UptownAmenitiesId)") && guide.Contains(".Check(\"reallife_uptown_amenities_test_check\", AmenityDirector.TestAmenities, \"Uptown check (amenities)\")"),
            "amenities sources: the feature's entry holds the option, its reload and its test, written whole");
        string streets = ModSource(@"Uptown\GroundDirector.Streets.cs"), hook = ModSource(@"Uptown\GroundDirector.Amenities.cs"), ground = ModSource(@"Uptown\GroundDirector.cs");
        Check(MethodText(hook, "private void LayAmenities()").Contains("AmenitiesLay == null") && MethodText(hook, "private void LayAmenities()").Contains("words == null") && !hook.Contains("Settings.")
              && ground.Contains("AmenitiesForget?.Invoke();") && MethodText(ModSource(@"Amenities\AmenityDirector.cs"), "private static string LayAtLoad(Transform art)").Contains("!Settings.UptownAmenities"),
            "amenities sources: with the option off nothing is laid (the amenities' own call says so, Uptown's ground reads no option of theirs), and what was laid is let go with the art");
        Check(MethodText(streets, "private void Furnish()").Contains("LayParks();") && MethodText(streets, "private void Furnish()").Contains("LayAmenities();")
              && MethodText(streets, "private void Furnish()").IndexOf("LayAmenities();", StringComparison.Ordinal) > MethodText(streets, "private void Furnish()").IndexOf("LayParks();", StringComparison.Ordinal),
            "amenities sources: the pieces are laid with the parks, before the walking ground grows round them");
        string director = ModSource(@"Amenities\AmenityDirector.cs"), game = ModSource(@"Amenities\AmenityGame.cs"), rules = ModSource(@"Amenities\AmenityRules.cs"), links = ModSource(@"Wiring\Wiring.AmenityLinks.cs");
        Check(director.Contains("Guard.For(\"uptown_amenities\", \"AmenityDirector\", typeof(AmenityDirector))") && MethodText(director, "private void Update()").Contains("using var hotSpot = HotSpots.Time(HotUpdate);")
              && MethodText(director, "private void Update()").Contains("if (now < _next)") && MethodText(director, "private void Update()").Contains("Guard.Fail(FrameGuard, e, this)"),
            "amenities sources: the director's frame is one time comparison, timed, behind the guard");
        Check(director.Contains("ScenePrewarm.AddLate(") && MethodText(director, "private bool Look(bool atLoad)").Contains("AmenityGame.Remove(_claimed)") && MethodText(director, "private bool Look(bool atLoad)").Contains("AmenityGame.Standing <= 0")
              && !director.Contains("Instantiate"), "amenities sources: the first look is made behind the loading screen, nothing is looked at while nothing stands, and pieces are only ever taken away in play");
        string lookText = MethodText(director, "private bool Look(bool atLoad)");
        Check(lookText.IndexOf("if (!Settings.UptownAmenities)", StringComparison.Ordinal) > lookText.IndexOf("AmenityGame.Standing <= 0", StringComparison.Ordinal) && lookText.Contains("AmenityGame.RemoveAll();")
              && lookText.IndexOf("AmenityGame.RemoveAll();", StringComparison.Ordinal) < lookText.IndexOf("if (!Ready())", StringComparison.Ordinal) && !MethodText(director, "private static bool Ready()").Contains("Settings.")
              && MethodText(game, "private static int Take(IReadOnlyList<bool> claimed)").Contains("claimed != null && !AmenityRules.Gone(s.Piece, claimed)") && game.Contains("return Take(null);"),
            "amenities sources: the option switched off in play puts every piece away at the next second's look, before the claims are read, so nothing stands on land somebody may buy");
        Check(!rules.Contains("UnityEngine") && !rules.Contains("BAModAPI") && !director.Contains("GoingPublic") && !game.Contains("Collider") && !game.Contains("modData") && !director.Contains("modData") && !game.Contains("NavMeshObstacle"),
            "amenities sources: the rules know no game, nothing is saved or sent, no collider of the mod's own is made (the fountain's basin is the parks')");
        Check(game.Contains("GamePieces.Find(Templates, Found)") && game.Contains("ParksGame.TemplateRows") && game.Contains("GamePieces.Stand(") && game.Contains("Physics.SyncTransforms();") && game.Contains("holder.SetActive(false);")
              && game.Contains("ParksGame.PavingMesh(") && game.Contains("Object.Destroy(s.Go)"), "amenities sources: the game's pieces are found and copied by the one finder, laid asleep and woken together, the paving's mesh destroyed with its piece");
        Check(links.Contains("AmenityBridges.Claimed = Claimed;") && links.Contains("DistrictBuildings.Occupied(lot)") && links.Contains("construction.Claimed(lot)") && links.Contains("LandmarksDirector.WorksOn(lot)")
              && links.Contains("AmenityBridges.Reset();") && ModSource(@"Wiring\Wiring.cs").Contains("AmenityLinks.Connect") && ModSource(@"Wiring\Wiring.cs").Contains("AmenityLinks.Disconnect"),
            "amenities sources: a lot is claimed by a building of the district, the construction game's records or a landmark's works, wired in and out");
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(mod.Contains("Amenities.AmenityDirector.Register(context.Logger)") && mod.Contains("Guard.Add<Amenities.AmenityDirector>(_root)") && mod.Contains("Amenities.AmenityDirector.Logger = context.Logger"),
            "amenities sources: registered at game start and added to the city beside the landmarks'");
        string works = ModSource(@"Landmarks\LandmarksDirector.Works.cs");
        Check(MethodText(works, "public static bool WorksOn(string lot)").Contains("LandmarkStage.Building") && MethodText(works, "public static bool WorksOn(string lot)").Contains("Sites[k].Lots.Contains(lot)"),
            "amenities sources: a landmark's works are claimed from the stage Building on, by its site's lots");
        Check(ModSource(@"Construction\ConstructionDirector.Landmarks.cs").Contains("public bool ClaimsKnown => _state != null;"), "amenities sources: the construction game says when its records are read");
        string taken = MethodText(ModSource(@"Construction\ConstructionDirector.Landmarks.cs"), "public bool TakenFromCity(string lot)");
        Check(taken.Contains("ParkOf(lot) != null") && taken.Contains("GrowOf(lot) != null") && taken.Contains("CityRedevOn(lot) != null") && links.Contains("construction.TakenFromCity(lot)"),
            "amenities sources: land a city builder holds (a car park, a grown building, a redevelopment) is claimed, so a piece over it goes");
    }

    // ---------------------------------------------------------------- the texts

    private static void AmenityTextChecks()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("amenities texts", words, codes))
        {
            return;
        }
        string[] keys =
        {
            "reallife_meta_title_uptown_amenities", "reallife_opt_sec_uptown_amenities", "reallife_uptown_amenities_enabled", "reallife_opt_tip_uptown_amenities",
            "reallife_guide_uptown_amenities_about", "reallife_guide_uptown_amenities", "reallife_uptown_amenities_test_check", "reallife_uptown_amenities_test_done", "reallife_uptown_amenities_test_wrong",
            "reallife_uptown_amenities_cost_check", "reallife_uptown_amenities_cost_done"
        };
        int missing = 0, styled = 0;
        foreach (string key in keys)
        {
            if (!words[0].TryGetValue(key, out string value) || value.Length == 0)
            {
                missing++;
                Check(false, "amenities texts: " + key + " is in en.json");
                continue;
            }
            if (value.Contains('!') || value.Contains((char)0x2014) || value.Contains((char)0x2013) || value.Contains(" - ") || value.Contains(';'))
            {
                styled++;
                Check(false, "amenities texts: " + key + " has no exclamation mark, dash or semicolon in en");
            }
        }
        Check(missing == 0 && styled == 0, "amenities texts: every key of the parks and courts is in en.json, in the style");
        string source = ModSource(@"Amenities\AmenityGuide.cs") + ModSource(@"Amenities\AmenityText.cs") + ModSource(@"Amenities\AmenityDirector.Tests.cs") + ModSource(@"Amenities\AmenityDirector.Cost.cs");
        var inSource = new SortedSet<string>(Regex.Matches(source, "\"(reallife_[a-z0-9_]*amenities[a-z0-9_]*)\"").Cast<Match>().Select(m => m.Groups[1].Value));
        Check(keys.All(inSource.Contains) || keys.Where(k => !inSource.Contains(k)).All(k => k.StartsWith("reallife_opt_", StringComparison.Ordinal)), "amenities texts: every key of the feature is written whole in its sources");
        Check(words[0].TryGetValue("reallife_opt_tip_uptown_amenities", out string tip) && tip.Length <= 190 && tip.Split(' ').Length <= 32
              && words[0].TryGetValue("reallife_uptown_amenities_test_done", out string done) && done.Length <= 240 && words[0].TryGetValue("reallife_uptown_amenities_test_wrong", out string wrong) && wrong.Length <= 240
              && words[0]["reallife_opt_sec_uptown_amenities"].Split(' ').Length <= 6 && words[0]["reallife_opt_sec_uptown_amenities"].Length <= 40,
            "amenities texts: the option's tip is 190 characters and 32 words at most, the notices 240, the section's title short");
        // The Guide's curly brackets are the facts the entry gives, and the notices' are what the test fills.
        string guideText = words[0]["reallife_guide_uptown_amenities"];
        string[] facts = Regex.Matches(guideText, "\\{([a-z_]+)\\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToArray();
        string entry = ModSource(@"Amenities\AmenityGuide.cs");
        Check(facts.Length >= 4 && facts.All(f => entry.Contains(".Fact(\"" + f + "\"")), "amenities texts: every fact the Guide names is given by its entry (" + string.Join(", ", facts) + ")");
        string tests = ModSource(@"Amenities\AmenityDirector.Tests.cs") + ModSource(@"Amenities\AmenityDirector.Cost.cs");
        Check(Regex.Matches(words[0]["reallife_uptown_amenities_test_done"] + words[0]["reallife_uptown_amenities_test_wrong"] + words[0]["reallife_uptown_amenities_cost_done"], "\\{([a-z]+)\\}").Cast<Match>().All(m => tests.Contains("{ \"" + m.Groups[1].Value + "\"")),
            "amenities texts: every name in curly brackets of the test's notices is filled by the test");
    }
}
