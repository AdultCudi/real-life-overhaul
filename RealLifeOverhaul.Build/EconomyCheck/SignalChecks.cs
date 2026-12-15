using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Signals;

// The pedestrian signals (Scripts/Traffic/Signals). A player could not tell when to cross: the game's signal poles have two square
// faces for people on foot and never light them. Now they show a red hand or a green man. First the two figures and the pole's
// measures, then whose light a face shows, on small made-up corners; then the very same rules over the game's own city, measured in
// its scene file (SignalCity.txt): which faces light and how many, the same whatever order the game lists things in, and how many
// are ever drawn at once. Last the sources: nothing runs per frame, only one file names the game's types, the game's own switching
// comes first and outside the guard, off means as without the mod, and the texts.
internal static partial class Program
{
    private static void Signals()
    {
        SignalFigures();
        SignalPole();
        SignalCrossings();
        SignalWalkways();
        SignalSmallRules();
        SignalTurns();
        SignalLines();
        SignalCity();
        SignalSources();
        SignalWiring();
        SignalTexts();
    }

    // ---------------------------------------------------------------- the figures and the pole

    private static void SignalFigures()
    {
        Check(PedSignalRules.Hand.Length == 12 * 8 && PedSignalRules.Man.Length == 13 * 8, "signals: the hand is 12 quads (24 triangles) and the man 13 (26), as the cost says");
        Check(FigureSound(PedSignalRules.Hand, out string hand), "signals: the hand: " + hand);
        Check(FigureSound(PedSignalRules.Man, out string man), "signals: the man: " + man);
        float[] bent = (float[])PedSignalRules.Hand.Clone();
        (bent[0], bent[2]) = (bent[2], bent[0]);   // two corners of the palm changed over: a quad that crosses itself
        Check(!FigureSound(bent, out _), "signals: the test of a figure finds a quad that crosses itself");

        foreach (float[] quads in new[] { PedSignalRules.Hand, PedSignalRules.Man })
        {
            PedSignalRules.Figure(quads, PedSignalRules.FigureSide, out float[] points, out int[] triangles);
            bool placed = points.Length == quads.Length && triangles.Length == quads.Length / 8 * 6;
            for (int i = 0; placed && i < quads.Length; i += 2)
            {
                placed = Math.Abs(points[i] + quads[i] * PedSignalRules.FigureSide) < 1e-6f && Math.Abs(points[i + 1] - quads[i + 1] * PedSignalRules.FigureSide) < 1e-6f;
            }
            Check(placed, "signals: the mesh is the figure at its size, turned about for who stands before it (the face's right is the reader's left)");
            double covered = 0.0;
            bool front = true;
            for (int t = 0; t < triangles.Length; t += 3)
            {
                double area = SignalTriangle(points, triangles[t], triangles[t + 1], triangles[t + 2]);
                front &= area > 0.0;   // the way the engine draws from the side the mesh looks to
                covered += area;
            }
            double drawn = 0.0;
            for (int q = 0; q < quads.Length / 8; q++)
            {
                drawn += Math.Abs(PedSignalRules.Area(quads, q)) * PedSignalRules.FigureSide * PedSignalRules.FigureSide;
            }
            Check(front && Math.Abs(covered - drawn) < 1e-6, "signals: every triangle is drawn from the reader's side, and together they are the whole figure");
        }
    }

    // Convex quads, all one way round, inside the square, of some size, and the figure nearly as tall as the square.
    private static bool FigureSound(float[] quads, out string what)
    {
        float low = float.MaxValue, high = float.MinValue, area = 0f;
        for (int q = 0; q < quads.Length / 8; q++)
        {
            area += PedSignalRules.Area(quads, q);
            for (int c = 0; c < 4; c++)
            {
                float x = quads[q * 8 + c * 2], y = quads[q * 8 + c * 2 + 1];
                int b = (c + 1) % 4, d = (c + 2) % 4;
                float bx = quads[q * 8 + b * 2], by = quads[q * 8 + b * 2 + 1], dx = quads[q * 8 + d * 2], dy = quads[q * 8 + d * 2 + 1];
                low = Math.Min(low, y);
                high = Math.Max(high, y);
                if (Math.Abs(x) > 0.5f || Math.Abs(y) > 0.5f || (bx - x) * (dy - by) - (by - y) * (dx - bx) <= 0f)
                {
                    what = "quad " + (q + 1) + " is outside the square or not convex";
                    return false;
                }
            }
        }
        what = "convex quads inside the square, " + (high - low).ToString("F2", CultureInfo.InvariantCulture) + " of it high, " + (area * 100f).ToString("F0", CultureInfo.InvariantCulture)
            + " in 100 of it filled";
        return high - low > 0.9f && area > 0.15f && area < 0.5f;
    }

    private static double SignalTriangle(float[] points, int a, int b, int c)
    {
        double ax = points[a * 2], ay = points[a * 2 + 1];
        return 0.5 * ((points[b * 2] - ax) * (points[c * 2 + 1] - ay) - (points[c * 2] - ax) * (points[b * 2 + 1] - ay));
    }

    private static void SignalPole()
    {
        float[] corners = PedSignalRules.FaceCorners;
        bool centred = corners.Length == 8 * 6;
        for (int face = 0; centred && face < 2; face++)
        {
            double x = 0.0, y = 0.0, z = 0.0;
            for (int c = 0; c < 4; c++)
            {
                int at = (face * 4 + c) * 6;
                x += corners[at] / 4.0;
                y += corners[at + 1] / 4.0;
                z += corners[at + 2] / 4.0;
                centred &= face == 0 ? corners[at + 5] == 1f : corners[at + 3] == 1f;
            }
            centred &= face == 0
                ? Math.Abs(x - PedSignalRules.UpperX) < 1e-3 && Math.Abs(y - PedSignalRules.UpperY) < 1e-3 && Math.Abs(z - PedSignalRules.UpperZ) < 1e-3
                : Math.Abs(x - PedSignalRules.LowerX) < 1e-3 && Math.Abs(y - PedSignalRules.LowerY) < 1e-3 && Math.Abs(z - PedSignalRules.LowerZ) < 1e-3;
        }
        Check(centred, "signals: the two faces' middles are the middles of their measured corners, one looking along the pole's arm, one across it");
        Check(PedSignalRules.FigureSide < PedSignalRules.FaceSide - 0.02f && PedSignalRules.Proud > 0.002f && PedSignalRules.Proud < 0.0312f - 0.01f,
            "signals: a figure is smaller than its face, off it and inside the visor");

        Check(SignalFaces(0f, 0f, 1f, 8, out int met) && met == 8, "signals: a pole with its eight corners where they were measured is known");
        Check(!SignalFaces(0.02f, 0f, 1f, 8, out _) && !SignalFaces(0f, -0.02f, 1f, 8, out _), "signals: a pole whose faces moved by 2 cm is not, and stays dark");
        Check(!SignalFaces(0f, 0f, -1f, 8, out _), "signals: nor one whose faces look the other way");
        Check(!SignalFaces(0f, 0f, 1f, 7, out met) && met == 7, "signals: nor one with a corner missing");

        // Three of the city's 315 poles have a static batch for their second level (read in level5), which the player cannot read: they stand as the others measured, and only so.
        Check(PedSignalRules.IsStaticBatch("Combined Mesh (root: scene) 19") && !PedSignalRules.IsStaticBatch("SM_TrafficLight_LOD1_+3LCz5v_") && !PedSignalRules.IsStaticBatch(null)
              && PedSignalRules.TakenAsMeasured("Combined Mesh (root: scene) 26", false, true)
              && !PedSignalRules.TakenAsMeasured("Combined Mesh (root: scene) 26", false, false)
              && !PedSignalRules.TakenAsMeasured("Combined Mesh (root: scene) 26", true, true)
              && !PedSignalRules.TakenAsMeasured("SM_TrafficLight_LOD1_odd", false, true),
            "signals: a pole whose mesh is an unreadable static batch is taken as the others were measured when a readable one was, never a readable or other unreadable mesh");
        string poles = ModSource(@"Traffic\Signals\PedSignals.cs");
        Check(poles.Contains("PedSignalRules.IsStaticBatch(mesh.name)") && poles.Contains("PedSignalRules.TakenAsMeasured(mesh.name, mesh.isReadable, _modelMeasured)")
              && poles.Contains("DressBatched();") && poles.Contains("_modelMeasured |= measured;"),
            "signals: the poles of a static batch are judged after the readable ones, and counted odd when no readable pole was measured");
    }

    // A pole's mesh of the corners given, moved and turned, among other corners and each twice over (two triangles share a corner's point).
    private static bool SignalFaces(float aside, float up, float turned, int corners, out int met)
    {
        var look = new FaceLook();
        float[] c = PedSignalRules.FaceCorners;
        for (int i = 0; i < corners * 2; i++)
        {
            int at = i % corners * 6;
            look.See(c[at] + aside, c[at + 1] + up, c[at + 2] + aside, c[at + 3] * turned, c[at + 4] * turned, c[at + 5] * turned);
            look.See(c[at], c[at + 1] + 1f, c[at + 2], 0f, 1f, 0f);   // the visor's
            look.See(c[at], c[at + 1], c[at + 2], 0f, 1f, 0f);        // the box's own side at the same place
        }
        met = look.Met;
        return look.Holds;
    }

    // ---------------------------------------------------------------- whose light a face shows

    private static readonly SignalFace SignalNorth = new SignalFace { X = 0f, Y = 2.7f, Z = 0f, WayX = 0f, WayZ = 1f };

    private static SignalCrossing SignalAcross(float x, float z, float half, int road, double turned = 0.0)
    {
        double a = turned * Math.PI / 180.0;
        return new SignalCrossing { X = x, Z = z, WayX = (float)Math.Sin(a), WayZ = (float)Math.Cos(a), Half = half, Road = road };
    }

    private static int SignalAhead(params SignalCrossing[] crossings) => PedSignalRules.CrossingAhead(SignalNorth, new List<SignalCrossing>(crossings));

    private static void SignalCrossings()
    {
        Check(SignalAhead(SignalAcross(0f, 8f, 6f, 3)) == 0 && SignalAhead(SignalAcross(0f, 8f, 6f, 3, 180.0)) == 0,
            "signals: a crossing straight ahead lights a face, whichever way its box lies");
        Check(SignalAhead(SignalAcross(0f, -8f, 6f, 3)) < 0, "signals: one behind the face does not");
        Check(SignalAhead(SignalAcross(0f, 8f, 6f, 3, 90.0)) < 0, "signals: nor one that runs across the way it looks");
        Check(SignalAhead(SignalAcross(0f, 8f, 6f, 3, 20.0)) == 0 && SignalAhead(SignalAcross(0f, 8f, 6f, 3, 30.0)) < 0,
            "signals: a crossing laid 20 degrees off its street is still it, one at 30 is another street's");
        Check(SignalAhead(SignalAcross(0f, 14.9f, 6f, 3)) == 0 && SignalAhead(SignalAcross(0f, 15.2f, 6f, 3)) < 0, "signals: a crossing may begin 9 m ahead and no further");
        Check(SignalAhead(SignalAcross(0f, 4.1f, 6f, 3)) == 0 && SignalAhead(SignalAcross(0f, 3.8f, 6f, 3)) < 0,
            "signals: the pole may stand 2 m past where the crossing begins and no more");
        Check(SignalAhead(SignalAcross(4.4f, 8f, 6f, 3)) == 0 && SignalAhead(SignalAcross(4.6f, 8f, 6f, 3)) < 0 && SignalAhead(SignalAcross(-4.6f, 8f, 6f, 3)) < 0,
            "signals: and the crossing 4.5 m to either side");
        Check(SignalAhead(SignalAcross(0f, 10f, 6f, 1), SignalAcross(0f, 8f, 6f, 2)) == 1, "signals: of two ahead the nearer is it");
        Check(SignalAhead(SignalAcross(0f, 8f, 6f, PedSignalRules.NoRoad), SignalAcross(0f, 8f, 6f, 2)) == 1
              && SignalAhead(SignalAcross(0f, 8f, 6f, 2), SignalAcross(0f, 8f, 6f, PedSignalRules.NoRoad)) == 0, "signals: of two in one place the one whose lamp a junction switches is it");
        Check(SignalAhead(SignalAcross(0f, 8f, 6f, PedSignalRules.NoRoad), SignalAcross(0f, 9f, 6f, 2)) == 0,
            "signals: but one whose lamp is never switched, a metre nearer, keeps the face dark");
        Check(SignalAhead(SignalAcross(0f, 2f, 0f, 2)) < 0, "signals: a crossing without a box is nowhere");
        Check(SignalAhead(SignalAcross(0f, 8f, 6f, 1), SignalAcross(0f, 8f, 6f, 2)) == 0 && SignalAhead(SignalAcross(0f, 8f, 6f, 2), SignalAcross(0f, 8f, 6f, 1)) == 1,
            "signals: of two alike the one of the first road in the game's list, whichever crossing comes first");
        Check(SignalAhead() < 0, "signals: and none of none");
    }

    private static SignalLane SignalLaneAt(float x, float z, float wayX, float wayZ, int road, float y = 0f) => new SignalLane { X = x, Y = y, Z = z, WayX = wayX, WayZ = wayZ, Road = road };

    // A face looking north over a road whose lanes run east; people walk over it from x = 2 on.
    private static int SignalOver(out SignalSight sight, out int asked, Func<float, float, float, bool> walkable, params SignalLane[] lanes)
    {
        asked = 0;
        return PedSignalRules.RoadFor(SignalNorth, new List<SignalCrossing>(), lanes, walkable, out sight, ref asked);
    }

    private static void SignalWalkways()
    {
        Func<float, float, float, bool> strip = (x, y, z) => x >= 2f && x <= 5f;   // 3 m wide, where the face stands at x = 0
        int road = SignalOver(out SignalSight sight, out int asked, strip, SignalLaneAt(-1f, 4f, 1f, 0f, 7));
        Check(road == 7 && sight == SignalSight.Walkway && asked == 3,
            "signals: with no crossing of the game's, a walkway over a lane at lights gives its road (asked a step at a time: " + asked + ")");
        Check(SignalOver(out sight, out _, strip, SignalLaneAt(-1f, -4f, 1f, 0f, 7)) == PedSignalRules.NoRoad && sight == SignalSight.Nothing, "signals: not one behind the face");
        Check(SignalOver(out _, out asked, strip, SignalLaneAt(-1f, 4f, 0f, 1f, 7)) == PedSignalRules.NoRoad && asked == 0,
            "signals: not over a lane that runs the way the face looks, and nothing is asked for it");
        Check(SignalOver(out _, out asked, (x, y, z) => false, SignalLaneAt(-1f, 4f, 1f, 0f, 7)) == PedSignalRules.NoRoad && asked == 12,
            "signals: not where nobody can walk over the lane within 12 m");
        Check(SignalOver(out _, out _, strip, SignalLaneAt(-1f, 19.5f, 1f, 0f, 7)) == 7 && SignalOver(out _, out _, strip, SignalLaneAt(-1f, 20.5f, 1f, 0f, 7)) == PedSignalRules.NoRoad,
            "signals: the lane may be 20 m ahead, the width of the city's widest road, and no further");
        Check(SignalOver(out _, out _, (x, y, z) => x >= 9f, SignalLaneAt(0f, 4f, 1f, 0f, 7)) == PedSignalRules.NoRoad, "signals: not a walkway more than 8 m to the side");
        Check(SignalOver(out _, out _, strip, SignalLaneAt(-1f, 4f, 1f, 0f, 7, -4f)) == PedSignalRules.NoRoad, "signals: not one on a road 4 m below");
        Check(SignalOver(out _, out _, strip, SignalLaneAt(-1f, 9f, 1f, 0f, 8), SignalLaneAt(-1f, 5f, 1f, 0f, 7)) == 7, "signals: of two roads the nearer lane's");
        Check(SignalOver(out _, out _, strip, SignalLaneAt(-1f, 5f, 1f, 0f, 8), SignalLaneAt(-1f, 5f, 1f, 0f, 7)) == 7
            && SignalOver(out _, out _, strip, SignalLaneAt(-1f, 5f, 1f, 0f, 7), SignalLaneAt(-1f, 5f, 1f, 0f, 8)) == 7,
            "signals: of two roads in one place (the city has two junctions that overlap) the first of the game's list, whichever lane comes first");
        var close = new[] { SignalLaneAt(-1f, 5f, 1f, 0f, 9), SignalLaneAt(-1f, 5.008f, 1f, 0f, 8), SignalLaneAt(-1f, 5.016f, 1f, 0f, 7) };
        var found = new HashSet<int>();
        foreach (int[] order in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } })
        {
            found.Add(SignalOver(out _, out _, strip, close[order[0]], close[order[1]], close[order[2]]));
        }
        Check(found.Count == 1, "signals: three lanes a hair apart give the same road in every order of the list");

        var lanes = new[] { SignalLaneAt(-1f, 4f, 1f, 0f, 7), SignalLaneAt(-1f, 60f, 1f, 0f, 9) };
        int all = 0;
        var none = new List<SignalCrossing>();
        PedSignalRules.RoadFor(SignalNorth, none, lanes, strip, out _, ref all);
        int once = all;
        PedSignalRules.RoadFor(SignalNorth, none, lanes, strip, out _, ref all);
        Check(once == 3 && all == once, "signals: a lane is asked once, whoever asks, and a lane no face looks over never");

        all = 0;
        var crossings = new List<SignalCrossing> { SignalAcross(0f, 8f, 6f, 3) };
        Check(PedSignalRules.RoadFor(SignalNorth, crossings, new[] { SignalLaneAt(-1f, 4f, 1f, 0f, 7) }, strip, out sight, ref all) == 3 && sight == SignalSight.Crossing && all == 0,
            "signals: the game's own crossing comes first, and then the walking ground is not asked");
        crossings[0] = SignalAcross(0f, 8f, 6f, PedSignalRules.NoRoad);
        Check(PedSignalRules.RoadFor(SignalNorth, crossings, new[] { SignalLaneAt(-1f, 4f, 1f, 0f, 7) }, strip, out sight, ref all) == PedSignalRules.NoRoad && sight == SignalSight.DeadLamp,
            "signals: a crossing whose lamp is never switched keeps its face dark: its people never get a light either");
    }

    private static void SignalSmallRules()
    {
        Check(PedSignalRules.Walk(true) && !PedSignalRules.Walk(false), "signals: people may walk while the cars' red lamp is lit, as the game's walkers do and the police judge");
        SignalFace near = SignalNorth, turned = SignalNorth, off = SignalNorth;
        near.X += 0.05f;
        turned.WayX = 1f;
        turned.WayZ = 0f;
        off.Z += 1f;
        Check(PedSignalRules.Twins(SignalNorth, near) && !PedSignalRules.Twins(SignalNorth, turned) && !PedSignalRules.Twins(SignalNorth, off),
            "signals: two faces are one only in the same place and looking the same way");
        Check(PedSignalRules.NextRoad(0, 2) == 1 && PedSignalRules.NextRoad(1, 2) == 0 && PedSignalRules.NextRoad(3, 4) == 0 && PedSignalRules.NextRoad(PedSignalRules.NoRoad, 2) == 0
              && PedSignalRules.NextRoad(0, 1) == 0 && PedSignalRules.NextRoad(0, 0) == PedSignalRules.NoRoad, "signals: the test gives the green to the road whose turn is next");
        Check(PedSignalRules.MayChange(2, false) && PedSignalRules.MayChange(2, true) && PedSignalRules.MayChange(4, false) && !PedSignalRules.MayChange(4, true)
            && !PedSignalRules.MayChange(3, true)
              && !PedSignalRules.MayChange(1, false) && !PedSignalRules.MayChange(0, false),
                  "signals: the test changes no junction of three roads or more that shares its name with another, nor one with nothing to change to");
        Check(PedSignalRules.RedNits > PedSignalRules.GreenNits && PedSignalRules.RedNits < 5000f,
            "signals: the figures glow below what the game's picture turns to white (the car lamps' 230,000)");

        var picker = new SignalPicker((x, y, z) => false);
        picker.Crossings.Add(SignalAcross(0f, 8f, 6f, 3));
        Check(picker.Pick(SignalNorth) == 3 && picker.Pick(near) == PedSignalRules.NoRoad && picker.Pick(turned) == PedSignalRules.NoRoad
              && picker.Count.Lit == 1 && picker.Count.Crossings == 1 && picker.Count.Twins == 1 && picker.Count.Nothing == 1 && picker.Count.Faces == 3,
                  "signals: each face is counted once, for what it was found to be");
        picker.Clear();
        Check(picker.Count.Faces == 0 && picker.Crossings.Count == 0 && picker.Pick(SignalNorth) == PedSignalRules.NoRoad, "signals: a picker cleared knows nothing of the last city");
    }

    // A junction as the game runs it (GleyTrafficSystem.TrafficLightsIntersection): the green, the amber, then the next road. A road
    // given the green out of turn is green at once, and the game still goes on from the road it had itself reached.
    private sealed class SignalJunction
    {
        private readonly char[] _roads;
        private int _turn, _told, _from;
        private bool _amber;

        public SignalJunction(int roads)
        {
            _roads = new string('R', roads).ToCharArray();
            _roads[0] = 'G';
        }

        public int Green => _roads.Count(r => r == 'G');

        public void GoOn()
        {
            if (_amber)
            {
                _roads[_turn] = 'R';
                _turn = (_turn + 1) % _roads.Length;
            }
            _roads[_turn] = _amber ? 'G' : 'Y';
            _amber = !_amber;
            _told++;
        }

        // One press of the test: false if it is refused.
        public bool Press(bool ruled)
        {
            if (ruled && !PedSignalRules.MayMoveAgain(_roads.Length, _told, _from))
            {
                return false;
            }
            int next = PedSignalRules.NextRoad(Array.FindIndex(_roads, r => r != 'R'), _roads.Length);
            for (int i = 0; i < _roads.Length; i++)
            {
                _roads[i] = i == next ? 'G' : 'R';
            }
            _told++;
            _from = _told + PedSignalRules.OwnChanges;
            return true;
        }
    }

    // The test's button pressed at any moment, as often as anybody likes: the times two roads were green at once, and the presses taken.
    private static int SignalPresses(int roads, bool ruled, out int taken)
    {
        var random = new Random(48 + roads);
        int both = 0;
        taken = 0;
        for (int run = 0; run < 200; run++)
        {
            var junction = new SignalJunction(roads);
            for (int i = 0; i < 60; i++)
            {
                if (random.Next(2) == 0)
                {
                    junction.GoOn();
                }
                else
                {
                    taken += junction.Press(ruled) ? 1 : 0;
                }
                both += junction.Green > 1 ? 1 : 0;
            }
        }
        return both;
    }

    private static void SignalTurns()
    {
        foreach (int roads in new[] { 2, 3, 4 })
        {
            int both = SignalPresses(roads, true, out int taken);
            Check(both == 0 && taken > 500, "signals test: pressed at any moment at a junction of " + roads + " roads it never leaves two of them green ("
                + both + " times, " + taken + " presses taken)");
        }
        Check(SignalPresses(3, false, out _) > 0 && SignalPresses(4, false, out _) > 0 && SignalPresses(2, false, out _) == 0,
            "signals test: without its wait three roads or four would have two green, two roads never: the wait is needed and no wider than needed");
        var three = new SignalJunction(3);
        bool first = three.Press(true), again = three.Press(true);
        three.GoOn();
        bool amber = three.Press(true);
        three.GoOn();
        Check(first && !again && !amber && three.Press(true), "signals test: at three roads a second press waits for the game's own amber and its next green, and no longer");
        var two = new SignalJunction(2);
        Check(two.Press(true) && two.Press(true) && two.Press(true), "signals test: at two roads every press is taken");

        // The distance the Guide gives goes with the option that shortens the poles' levels of detail.
        Check(PedSignalRules.SeenAt(100) == PedSignalRules.SeenFrom && PedSignalRules.SeenAt(50) == 35f && PedSignalRules.SeenAt(25) >= 17f && PedSignalRules.SeenAt(25) <= 19f,
            "signals guide: the distance goes with the detailed models distance, 17 to 19 m at its least (" + PedSignalRules.SeenAt(25).ToString(CultureInfo.InvariantCulture) + ")");
    }

    private static void SignalLines()
    {
        var count = new SignalCount { Poles = 314, Dressed = 264, Crossings = 338, Walkways = 100, DeadLamps = 60, Nothing = 124, Twins = 6, Asked = 2440 };
        string line = PedSignalRules.Line(count, 12.34, true), check = PedSignalRules.CheckLine(count, 438, true);
        Check(line.Contains("438 pedestrian signals on 264 of the city's 314 signal poles") && line.Contains("12.3 ms") && line.Contains("behind a dark screen"),
            "signals log: how many, where and the time: " + line);
        Check(PedSignalRules.Line(count, 1.0, false).Contains("a little a frame"), "signals log: and that it was done in play, when it was");
        Check(check.EndsWith("PASS.", StringComparison.Ordinal) && check.Contains("438 of 628 lit"), "signals check line: passes for the city as measured: " + check);
        Check(PedSignalRules.CheckLine(count, 437, true).Contains("FAIL (437 figures"), "signals check line: fails for a face without its figure");
        Check(PedSignalRules.CheckLine(count, 438, false).Contains("FAIL (the game's crossings"), "signals check line: fails where the crossings could not be listed");
        count.Odd = 2;
        Check(PedSignalRules.CheckLine(count, 438, true).Contains("FAIL (2 pole(s)"), "signals check line: fails for a pole of another shape");
        count.Odd = 0;
        count.Nothing--;
        Check(PedSignalRules.CheckLine(count, 438, true).Contains("FAIL (627 faces"), "signals check line: fails for a face that was not looked at");
        Check(PedSignalRules.CheckLine(default, 0, true).Contains("FAIL (no signal pole"), "signals check line: fails for a city without signal poles");
        Check(PedSignalRules.TurnedLine("Intersection_12", 0, 2, true, 3, 3).EndsWith("3 of 3 figures show the green man: PASS.", StringComparison.Ordinal)
              && PedSignalRules.TurnedLine("Intersection_12", 1, 2, false, 2, 3).Contains("people must wait): 2 of 3 figures show the red hand: FAIL"),
                  "signals check line: a light that turned, with what its figures show");
    }

    // ---------------------------------------------------------------- the game's own city

    private sealed class SignalTown
    {
        public readonly List<SignalFace> Faces = new List<SignalFace>();   // two a pole, the upper first
        public readonly List<SignalCrossing> Crossings = new List<SignalCrossing>();
        public readonly List<SignalLane> Lanes = new List<SignalLane>();
        public readonly List<int> Junction = new List<int>();              // a road's junction
        public readonly List<string> Names = new List<string>();           // a junction's name in the game
        public int Junctions;
        private readonly HashSet<(int, int)> _ground = new HashSet<(int, int)>();   // where the measured walking ground is first met on each lane

        public bool Walkable(float x, float y, float z) => _ground.Contains(Square(x, z));

        private static (int, int) Square(float x, float z) => ((int)Math.Round(x * 100.0), (int)Math.Round(z * 100.0));

        public static SignalTown Read(string path)
        {
            var town = new SignalTown();
            foreach (string line in File.ReadAllLines(path))
            {
                string[] p = line.Split('|');
                float N(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                switch (p[0])
                {
                    case "P":
                        double turned = N(4) * Math.PI / 180.0;
                        float forwardX = (float)Math.Sin(turned), forwardZ = (float)Math.Cos(turned);
                        town.Faces.Add(Face(N(1), N(2), N(3), forwardX, forwardZ, PedSignalRules.UpperX, PedSignalRules.UpperY, PedSignalRules.UpperZ, forwardX, forwardZ));
                        town.Faces.Add(Face(N(1), N(2), N(3), forwardX, forwardZ, PedSignalRules.LowerX, PedSignalRules.LowerY, PedSignalRules.LowerZ, forwardZ, -forwardX));
                        break;
                    case "J":
                        for (int i = 0; i < int.Parse(p[2], CultureInfo.InvariantCulture); i++)
                        {
                            town.Junction.Add(town.Junctions);
                        }
                        town.Names.Add(p[1]);
                        town.Junctions++;
                        break;
                    case "C":
                        town.Crossings.Add(new SignalCrossing { X = N(1), Z = N(2), WayX = N(3), WayZ = N(4), Half = N(5), Road = (int)N(6) });
                        break;
                    case "L":
                        var lane = new SignalLane { X = N(1), Y = N(2), Z = N(3), WayX = N(4), WayZ = N(5), Road = (int)N(6) };
                        town.Lanes.Add(lane);
                        if (N(7) > 0f)
                        {
                            town._ground.Add(Square(lane.X + lane.WayX * N(7), lane.Z + lane.WayZ * N(7)));
                        }
                        break;
                }
            }
            return town;
        }

        // A face of a pole that stands at a foot and looks (its arm's way) along forward; right is forward turned by a quarter.
        private static SignalFace Face(float x, float y, float z, float forwardX, float forwardZ, float right, float up, float ahead, float wayX, float wayZ)
        {
            return new SignalFace { X = x + forwardZ * right + forwardX * ahead, Y = y + up, Z = z - forwardX * right + forwardZ * ahead, WayX = wayX, WayZ = wayZ };
        }

        public SignalPicker Picker()
        {
            var picker = new SignalPicker(Walkable) { Lanes = Lanes.ToArray() };
            picker.Crossings.AddRange(Crossings);
            return picker;
        }
    }

    private static void SignalCity()
    {
        string path = System.IO.Path.Combine(RepoRoot(), "RealLifeOverhaul.Build", "EconomyCheck", "SignalCity.txt");
        Check(File.Exists(path), "signals city: the measured city is there");
        if (!File.Exists(path))
        {
            return;
        }
        SignalTown town = SignalTown.Read(path);
        Check(town.Faces.Count == 628 && town.Junctions == 92 && town.Junction.Count == 188 && town.Crossings.Count == 247 && town.Lanes.Count == 875,
            "signals city: 314 standing poles, 92 junctions of 188 roads, 247 crossings and the 875 lane ends of roads with a lamp are read (" + town.Faces.Count / 2 + ", " + town.Junctions
                + ", " + town.Junction.Count + ", "
            + town.Crossings.Count + ", " + town.Lanes.Count + ")");

        SignalPicker picker = town.Picker();
        var road = new int[town.Faces.Count];
        for (int i = 0; i < road.Length; i++)
        {
            road[i] = picker.Pick(town.Faces[i]);
        }
        SignalCount c = picker.Count;
        Check(c.Crossings == 338 && c.Walkways == 100 && c.DeadLamps == 60 && c.Nothing == 124 && c.Twins == 6,
            "signals city: 338 faces light by a crossing of the game's and 100 by a walkway; dark are 60 whose lamp "
              + "never changes, 124 nobody crosses before and 6 twins (" + c.Crossings + ", " + c.Walkways + ", " + c.DeadLamps + ", " + c.Nothing + ", " + c.Twins + ")");
        int dressed = 0;
        for (int i = 0; i < road.Length; i += 2)
        {
            dressed += road[i] != PedSignalRules.NoRoad || road[i + 1] != PedSignalRules.NoRoad ? 1 : 0;
        }
        var perRoad = road.Where(r => r != PedSignalRules.NoRoad).GroupBy(r => r).ToDictionary(g => g.Key, g => g.Count());
        Check(dressed == 264 && perRoad.Count == 162 && perRoad.Keys.Select(r => town.Junction[r]).Distinct().Count() == 83 && perRoad.Values.Max() == 4,
            "signals city: they stand on 264 poles at 83 junctions, for 162 roads, four a road at most (" + dressed + ", " + perRoad.Keys.Select(r => town.Junction[r]).Distinct().Count()
                + ", " + perRoad.Count + ", "
            + perRoad.Values.Max() + ")");
        // The test that moves a junction's lights on finds it by its name, which two may share: none with a figure is out of its reach.
        var lit = new HashSet<int>(perRoad.Keys.Select(r => town.Junction[r]));
        bool Shared(int j) => town.Names.Count(n => n == town.Names[j]) > 1;
        int Roads(int j) => town.Junction.Count(k => k == j);
        int shared = Enumerable.Range(0, town.Junctions).Count(Shared), barred = Enumerable.Range(0, town.Junctions).Count(j => !PedSignalRules.MayChange(Roads(j), Shared(j))
            && Roads(j) > 1);
        Check(shared == 8 && barred == 2 && lit.All(j => PedSignalRules.MayChange(Roads(j), Shared(j))),
            "signals city: the test can move on the lights of every junction with a lit signal; eight share a name with another, and the two of them with four roads have none (" + shared
                + ", " + barred + ")");
        Check(c.Asked > 0 && c.Asked < 3000, "signals cost: the walking ground is asked " + c.Asked + " times, under 3,000, once a city");

        // The second rule against the first, wherever the game gives a face a crossing with a light: it never names another road.
        SignalPicker alone = town.Picker();
        alone.Crossings.Clear();
        int same = 0, other = 0, none = 0, asked = 0;
        foreach (SignalFace face in town.Faces)
        {
            int first = PedSignalRules.CrossingAhead(face, town.Crossings);
            if (first < 0 || town.Crossings[first].Road == PedSignalRules.NoRoad)
            {
                continue;
            }
            int second = PedSignalRules.RoadFor(face, alone.Crossings, alone.Lanes, town.Walkable, out _, ref asked);
            same += second == town.Crossings[first].Road ? 1 : 0;
            none += second == PedSignalRules.NoRoad ? 1 : 0;
            other += second != PedSignalRules.NoRoad && second != town.Crossings[first].Road ? 1 : 0;
        }
        Check(same == 336 && other == 0 && none == 8,
            "signals city: where both can be asked, the walkways name the crossing's own road 336 times, another never, none 8 times (" + same + ", " + other + ", " + none + ")");

        SignalOrders(town, road);
        SignalInView(town, road);
    }

    // The game lists its crossings in no order, and another build may list its lanes in another: the same faces light, for the same roads.
    private static void SignalOrders(SignalTown town, int[] road)
    {
        int wrong = 0;
        for (int seed = 1; seed <= 5; seed++)
        {
            var random = new Random(seed);
            SignalPicker picker = town.Picker();
            List<SignalCrossing> crossings = picker.Crossings.OrderBy(_ => random.Next()).ToList();
            picker.Crossings.Clear();
            picker.Crossings.AddRange(crossings);
            picker.Lanes = picker.Lanes.OrderBy(_ => random.Next()).ToArray();
            for (int i = 0; i < road.Length; i++)
            {
                wrong += picker.Pick(town.Faces[i]) == road[i] ? 0 : 1;
            }
        }
        Check(wrong == 0, "signals city: in five other orders of the game's lists every face shows the same road's light (" + wrong + " differ)");
        SignalPicker back = town.Picker();
        for (int i = road.Length - 1; i >= 0; i--)
        {
            back.Pick(town.Faces[i]);
        }
        Check(back.Count.Lit == 438 && back.Count.Twins == 6, "signals city: and as many light whichever pole comes first (" + back.Count.Lit + ")");
    }

    // What is drawn: the figures within the pole's first two levels of detail and the width of the picture, from every lane end and sixteen ways.
    private static void SignalInView(SignalTown town, int[] road)
    {
        var lit = new List<SignalFace>();
        for (int i = 0; i < road.Length; i++)
        {
            if (road[i] != PedSignalRules.NoRoad)
            {
                lit.Add(town.Faces[i]);
            }
        }
        foreach ((double fov, double detail, int most) in new[] { (55.0, 1.0, 13), (60.0, 1.0, 13), (55.0, 0.25, 4) })
        {
            double reach = detail * 20.0 / (2.0 * 0.25 * Math.Tan(fov * Math.PI / 360.0)), half = Math.Atan(Math.Tan(fov * Math.PI / 360.0) * 16.0 / 9.0);
            int worst = 0;
            foreach (SignalLane eye in town.Lanes)
            {
                for (int q = 0; q < 16; q++)
                {
                    double fx = Math.Sin(q * Math.PI / 8.0), fz = Math.Cos(q * Math.PI / 8.0);
                    int seen = 0;
                    foreach (SignalFace face in lit)
                    {
                        double dx = face.X - eye.X, dz = face.Z - eye.Z;
                        if (Math.Abs(dx) > reach || Math.Abs(dz) > reach || dx * dx + dz * dz > reach * reach)
                        {
                            continue;
                        }
                        double ahead = dx * fx + dz * fz;
                        seen += ahead > 0.0 && Math.Abs(Math.Atan2(dx * fz - dz * fx, ahead)) < half ? 1 : 0;
                    }
                    worst = Math.Max(worst, seen);
                }
            }
            Check(worst > 0 && worst <= most,
                "signals cost: at " + fov + " degrees and " + detail * 100.0 + " per cent of detail (" + reach.ToString("F0", CultureInfo.InvariantCulture) + " m) at most " + most
                  + " figures are in view from any lane's end (" + worst + "), two small draws each");
        }
    }

    // ---------------------------------------------------------------- the sources

    private static readonly string[] SignalFiles = { "PedSignalRules.cs", "PedSignalGame.cs", "PedSignals.cs", "PedSignals.Tests.cs" };

    // Anything that would run, or could be made to run, each frame.
    private static readonly Regex SignalRuns = new Regex(
        @"\b(?:Update|LateUpdate|FixedUpdate|OnGUI|OnRenderObject|OnWillRenderObject|OnPreRender|OnPostRender)\s*\(|\bMonoBehaviour\b|\bIEnumerator\b|\bStartCoroutine\b|\bInvokeRepeating\b"
        + @"|\bbeginCameraRendering\b|\bbeginFrameRendering\b|\bonBeforeRender\b|\bPlayerLoop\b|\bTask\.Run\b|\bThread\b");

    private static void SignalSources()
    {
        string folder = System.IO.Path.Combine(RepoRoot(), "Assets", "Mods", "RealLifeOverhaul", "Scripts");
        string[] here = Directory.GetFiles(System.IO.Path.Combine(folder, "Traffic", "Signals"), "*.cs").Select(System.IO.Path.GetFileName).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        Check(here.SequenceEqual(SignalFiles.OrderBy(f => f, StringComparer.Ordinal)), "signals sources: the folder holds the four files this check reads (" + string.Join(", ", here) + ")");

        foreach (string file in SignalFiles)
        {
            string code = SignalCode(ModSource(@"Traffic\Signals\" + file));
            Match run = SignalRuns.Match(code);
            Check(code.Length > 0 && !run.Success, "signals cost: nothing in " + file + " runs per frame" + (run.Success ? " (" + run.Value + ")" : string.Empty));
            Check(!Regex.IsMatch(code, @"\bHarmony|\bSaveLines\b|\bModData\b|\bPlayerPrefs\b"), "signals: " + file + " patches nothing and keeps nothing in the save");
            if (file != "PedSignalGame.cs")
            {
                Match named = Regex.Match(code, @"\bGley\w+|\bStreetLamp\b|\bPerfGame\b|\bCurrentSceneData\b|\bTrafficManager\b|\bTrafficLightsBehaviour\w*|\bNavMesh\b|\bRoadData\b");
                Check(!named.Success,
                    "signals: " + file + " names none of the game's traffic or lamps, which PedSignalGame.cs alone does" + (named.Success ? " (" + named.Value + ")" : string.Empty));
            }
        }
        Check(SignalRuns.IsMatch("private void Update()") && SignalRuns.IsMatch("class A : MonoBehaviour") && !SignalRuns.IsMatch("OptionChanged()"),
            "signals cost: the look for what runs per frame finds it");

        // Who calls in: the mod's start and end of a city, the option's row, the options page's tests and clean-up, and the end of the
        // save tools' reset. No other class's frame does.
        var callers = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
        {
            string rel = System.IO.Path.GetRelativePath(folder, file).Replace('\\', '/');
            if (rel.StartsWith("Traffic/Signals/", StringComparison.Ordinal))
            {
                continue;
            }
            foreach (Match m in Regex.Matches(SignalCode(File.ReadAllText(file)), @"\bPedSignal(?:s|Game)\.(?!cs\b)(\w+)"))
            {
                callers.Add(rel + " " + m.Groups[1].Value);
            }
        }
        string[] wanted =
        {
            "Core/RealLifeOverhaulMod.cs CityEnds", "Core/RealLifeOverhaulMod.cs CityStarts", "Core/RealLifeOverhaulMod.cs OptionChanged",
            "Meta/FeatureList.cs CleanUp", "Meta/FeatureList.cs OptionChanged", "Meta/FeatureList.cs TestChange", "Meta/FeatureList.cs TestNear"
        };
        Check(callers.SequenceEqual(wanted),
            "signals cost: it is called at a city's start and end, by its option, its tests, the clean-up and the reset after it, and by nothing else (" + string.Join("; ", callers) + ")");

        string signals = SignalCode(ModSource(@"Traffic\Signals\PedSignals.cs")), game = SignalCode(ModSource(@"Traffic\Signals\PedSignalGame.cs"));
        Check(signals.Contains("public static partial class PedSignals") && game.Contains("internal static class PedSignalGame"), "signals cost: both are static classes, on no object");

        string told = MemberText(game, "private static void OnLights(");
        int own = told.IndexOf("TrafficLightsBehaviours.DefaultBehaviour(colour, red, yellow, green, name);", StringComparison.Ordinal), tried = told.IndexOf("try", StringComparison.Ordinal);
        Check(own > 0 && own < tried && told.IndexOf("PedSignals.Changed(red);", StringComparison.Ordinal) > tried && told.Contains("Guard.Fail(PedSignals.SignalGuard, e);"),
            "signals: the game's own switching of its lamps comes first and outside the mod's guard, the figures after it and inside");
        Check(Regex.IsMatch(MemberText(game, "public static void Take()"), @"SetTrafficLightsBehaviour\(_ours \?\? \(_ours = OnLights\)\)")
              && Regex.IsMatch(MemberText(game, "public static void GiveBack()"),
                  @"if \(Up\)\s*\{\s*Manager\.SetTrafficLightsBehaviour\(_theirs \?\? \(_theirs = TrafficLightsBehaviours\.DefaultBehaviour\)\);"),
            "signals: the two delegates are made once, and the game's own is put back only while its traffic is there");

        string changed = MemberText(signals, "internal static void Changed(List<GameObject> red)"), show = MemberText(game, "public static void Show(SignalRoad road, bool walk)");
        Check(Regex.IsMatch(changed, @"^[^{]*\{\s*if \(!_standing \|\| red == null\)\s*\{\s*return;")
            && Regex.IsMatch(changed, @"if \(walk != road\.Walk\)\s*\{\s*PedSignalGame\.Show\(road, walk\);"),
            "signals cost: a light that did not change for its figures ends at a comparison");
        Check(!Regex.IsMatch(changed + show, @"\bnew\b|\bGetComponent|\.Find\(|\.ToArray\(|\.Where\(|\.mesh\b|\.material\b"),
            "signals cost: a light that changes makes nothing and looks for nothing: it writes two references a figure");
        Check(show.Contains(".sharedMesh = figure;") && show.Contains(".sharedMaterial = glow;"), "signals cost: every figure shares the two meshes and the two materials");

        string figure = MemberText(game, "private static MeshRenderer Figure(");
        Check(figure.Contains("ShadowCastingMode.Off") && figure.Contains("LightProbeUsage.Off") && figure.Contains("ReflectionProbeUsage.Off")
            && figure.Contains("renderer.enabled = false;") && !figure.Contains("Collider") && Regex.Matches(figure, @"AddComponent<").Count == 2,
            "signals cost: a figure is a mesh and its renderer: no shadow, no probes, nothing to bump into");
        Check(MemberText(game, "public static int PutUp(").Contains("i < PedSignalRules.Levels") && PedSignalRules.Levels == 2,
            "signals cost: it is in the pole's first two levels of detail alone, and goes with them");
    }

    private static void SignalWiring()
    {
        string signals = SignalCode(ModSource(@"Traffic\Signals\PedSignals.cs")), mod = SignalCode(ModSource(@"Core\RealLifeOverhaulMod.cs"));
        string start = MemberText(signals, "public static void CityStarts("), end = MemberText(signals, "public static void CityEnds()");
        string option = MemberText(signals, "public static void OptionChanged()"), down = MemberText(signals, "private static void StandDown()");
        string stand = MemberText(signals, "private static void Stand()"), piece = MemberText(signals, "private static bool Piece()");
        string step = MemberText(signals, "private static bool Step()"), carry = MemberText(signals, "private static bool Carry(");
        string spread = MemberText(signals, "private static void Spread()");
        Check(Regex.IsMatch(start, @"if \(GameContract\.CrossingSignals\.Off \|\| SignalGuard\.Off\)\s*\{\s*return;") && start.Contains("ScenePrewarm.AddLate("),
            "signals: put up in the game's late call, behind the loading screen, and not at all where this game lacks what it stands on");
        Check(piece.Contains("loading ? WorkSlice.Whole : WorkSlice.Of(SliceMs, 1)") && piece.Contains("ScenePrewarm.NextFrame();") && step.Contains("WorkSlice.Of(SliceMs, 1)")
            && signals.Contains("private const double SliceMs = 1.0;") && spread.Contains("DaySpread.Shared.Add(Owner,") && option.Contains("Spread();"),
            "signals cost: whole behind the loading screen, a millisecond a frame anywhere else");
        int over = piece.IndexOf("if (_work > Work.Crossings)", StringComparison.Ordinal), handed = piece.IndexOf("Spread();", StringComparison.Ordinal);
        Check(over > 0 && handed > over && piece.IndexOf("ScenePrewarm.NextFrame();", StringComparison.Ordinal) > handed
            && MemberText(signals, "private static void ReadCrossings()").Contains("!SceneFinds.Hidden"),
            "signals: a door's dark too short for all of it leaves nothing dark: past the one search that must be hidden, the rest goes on in play");
        Check(Regex.IsMatch(piece, @"if \(!Wanted\)\s*\{\s*return true;") && Regex.IsMatch(step, @"if \(!Wanted\)\s*\{\s*return true;")
            && signals.Contains("_city && Settings.CrossingSignals && !SignalGuard.Off"),
            "signals off: with the option off nothing is read, made or drawn");
        Check(Regex.IsMatch(option, @"if \(!Settings\.CrossingSignals\)\s*\{\s*StandDown\(\);") && option.Contains("Stand();"), "signals off: the option darkens and lights them at once");
        int dark = down.IndexOf("PedSignalGame.Light(Roads[i], false);", StringComparison.Ordinal), back = down.IndexOf("PedSignalGame.GiveBack();", StringComparison.Ordinal);
        Check(down.Contains("_standing = false;") && dark > down.IndexOf("_standing = false;", StringComparison.Ordinal) && back > dark && down.Contains("DaySpread.Shared.Drop(Owner);"),
            "signals off: the figures go dark, the rest of the work is dropped and the game's junctions get their own switching back");
        // The save tools' reset runs every clean-up and goes on with the mod: what lights them again comes after it, in a later frame.
        string reset = SignalCode(ModSource(@"Meta\SaveTools.Reset.cs")), feature = SignalCode(ModSource(@"Meta\FeatureList.cs"));
        int at = feature.IndexOf("Features.Add(\"crossing_signals\"", StringComparison.Ordinal), ends = at < 0 ? -1 : feature.IndexOf(';', at);
        string entry = ends < 0 ? string.Empty : feature.Substring(at, ends - at);
        int cleaned = reset.IndexOf("RunCleanups(report);", StringComparison.Ordinal);
        Check(MemberText(signals, "public static void CleanUp()").Contains("StandDown();") && entry.Contains(".Cleanup(Signals.PedSignals.CleanUp)")
            && entry.Contains(".ResetData(Signals.PedSignals.OptionChanged)") && cleaned > 0 && reset.IndexOf("feature.ResetAction();", StringComparison.Ordinal) > cleaned
            && Regex.IsMatch(option, @"else if \(_work == Work\.Done\)\s*\{\s*Stand\(\);") && Regex.IsMatch(option, @"else if \(_work != Work\.Never && !_queued\)\s*\{\s*Spread\(\);"),
            "signals: after the mod's data in a save is reset, whose clean-up darkens them, they light again, or go on being put up");
        int read = stand.IndexOf("PedSignalRules.Walk(road.Red.activeSelf)", StringComparison.Ordinal), take = stand.IndexOf("PedSignalGame.Take();", StringComparison.Ordinal);
        Check(read > 0 && take > read, "signals on: every figure is set by its lamp as it is now, before the game tells of the next change");
        Check(end.Contains("Settings.Changed -= OnSettings;") && end.Contains("StandDown();") && end.Contains("LetGo();")
            && MemberText(signals, "private static void LetGo()").Contains("PedSignalGame.Drop(Roads);"),
            "signals: a city that goes takes the figures, the meshes and the materials with it");
        Check(carry.Contains("Guard.Fail(SignalGuard, e);") && Regex.IsMatch(carry, @"if \(SignalGuard\.Off\)\s*\{\s*_work = Work\.Never;") && option.Contains("Guard.Fail(SignalGuard, e);"),
            "signals: a fault is the guard's, a pole passed over and the fifth the end of it");

        int laid = mod.IndexOf("Guard.Add<Uptown.GroundDirector>(_root)", StringComparison.Ordinal), stations = mod.IndexOf("Guard.Add<Subway.StationsDirector>(_root)", StringComparison.Ordinal);
        int starts = mod.IndexOf("Signals.PedSignals.CityStarts(context.Logger)", StringComparison.Ordinal), begins = mod.IndexOf("ScenePrewarm.Begin()", StringComparison.Ordinal);
        Check(laid > 0 && stations > laid && starts > stations && begins > starts, "signals: their late piece is the last handed over, after every street and junction of the mod's own");
        Check(Regex.IsMatch(mod, @"AddToggle\(Settings\.CrossingSignalsId, ""reallife_crossing_signals"", Settings\.CrossingSignals,"
                + @"\s*v =>\s*\{\s*Settings\.CrossingSignals = v;\s*Signals\.PedSignals\.OptionChanged\(\);"),
            "signals option: its row sets it and tells the signals");
        string settings = ModSource(@"Core\Settings.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), contract = ModSource(@"Core\GameContract.cs");
        Check(settings.Contains("CrossingSignalsId = \"crossing_signals\"") && settings.Contains("public static bool CrossingSignals = true;")
            && settings.Contains("CrossingSignals = Bool(modId, CrossingSignalsId, CrossingSignals);"),
            "signals option: on by default and read with the others");
        Check(Regex.IsMatch(tree, @"S\(""traffic""\)\.For\(""streets""\)\.With\(""crossing_signals""\)\.Opts\([^)]*""crossing_signals""\)"),
            "signals option: its row and its tests are under Traffic");
        Check(contract.Contains("StaticMethod(CrossingSignals, Plugins, \"GleyTrafficSystem.Manager\", \"SetTrafficLightsBehaviour\"")
            && contract.Contains("StaticMethod(CrossingSignals, Plugins, \"GleyTrafficSystem.TrafficLightsBehaviours\", \"DefaultBehaviour\"")
              && contract.Contains("StaticMethod(CrossingSignals, Plugins, \"GleyTrafficSystem.Manager\", \"SetIntersectionRoadToGreen\""),
                  "signals: the three things of the game's it stands on are in the contract");

        string tests = SignalCode(ModSource(@"Traffic\Signals\PedSignals.Tests.cs"));
        string change = MemberText(tests, "public static void TestChange()"), nearTest = MemberText(tests, "public static void TestNear()");
        Check(change.IndexOf("GoingPublic.InSession", StringComparison.Ordinal) is int held && held > 0 && held < change.IndexOf("PedSignalGame.Favour(", StringComparison.Ordinal),
            "signals test: no light is changed in a Going Public session, whose lights are the other players' too");
        Check(Regex.Matches(tests, @"PedSignalGame\.Favour\(").Count == 1 && !nearTest.Contains("Favour(") && !signals.Contains("Favour("),
            "signals test: and nothing but that one test ever changes a light");
        string nearest = MemberText(tests, "private static SignalRoad Nearest()");
        Check(change.Contains("SignalRoad near = Nearest();") && Regex.Matches(tests, @"\bNearest\(").Count == 2
            && Regex.IsMatch(nearest, @"if \(!PedSignalRules\.MayChange\(road\.Roads, NameShared\(road\)\)\)\s*\{\s*continue;") && Regex.Matches(nearest, @"\bcontinue;").Count == 1,
            "signals test: the junction changed is the one of the nearest figure, as its notice says, however many roads it has");
        int waits = change.IndexOf("!PedSignalRules.MayMoveAgain(near.Roads, near.Told, near.MoveFrom)", StringComparison.Ordinal);
        int moves = change.IndexOf("PedSignalGame.Favour(", StringComparison.Ordinal);
        Check(waits > 0 && moves > waits && change.IndexOf("road.MoveFrom = road.Told + PedSignalRules.OwnChanges;", StringComparison.Ordinal) > moves
            && MemberText(signals, "internal static void Changed(List<GameObject> red)").Contains("road.Told++;"),
            "signals test: it waits for the game to have gone on from its last move, counted from the game's own word");
    }

    private static void SignalTexts()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        Check(en != null, "signals texts: en.json is read");
        if (en == null)
        {
            return;
        }
        string[] keys =
        {
            "reallife_crossing_signals", "reallife_opt_tip_crossing_signals", "reallife_meta_title_crossing_signals", "reallife_guide_crossing_signals_about", "reallife_guide_crossing_signals",
            "reallife_contract_part_crossing_signals", "reallife_test_signals_change", "reallife_test_signals_near", "reallife_signals_notice_change", "reallife_signals_notice_near",
            "reallife_signals_notice_none", "reallife_signals_notice_session", "reallife_signals_notice_again"
        };
        string[] missing = keys.Where(k => !en.ContainsKey(k) || en[k].Length == 0).ToArray();
        Check(missing.Length == 0, "signals texts: every key is in en.json (missing: " + string.Join(", ", missing) + ")");
        if (missing.Length > 0)
        {
            return;
        }
        Check(keys.All(k => en[k].IndexOfAny(new[] { '–', '—', '!', ';' }) < 0), "signals texts: no dashes, exclamation marks or semicolons");
        Check(keys.Where(k => k.StartsWith("reallife_signals_notice_", StringComparison.Ordinal)).All(k => en[k].Length <= 240), "signals texts: each notice fits its box");
        string source = ModSource(@"Traffic\Signals\PedSignals.Tests.cs");
        Check(keys.Where(k => k.StartsWith("reallife_signals_notice_", StringComparison.Ordinal)).All(k => source.Contains("\"" + k + "\"")),
            "signals texts: each notice is one the tests show");
        Check(en["reallife_signals_notice_change"].Contains("{walk}") && en["reallife_signals_notice_change"].Contains("{wait}") && source.Contains("{ \"walk\",")
            && source.Contains("{ \"wait\",")
              && en["reallife_signals_notice_near"].Contains("{count}") && en["reallife_signals_notice_near"].Contains("{agree}") && source.Contains("{ \"count\",")
                  && source.Contains("{ \"agree\","),
            "signals texts: the notices' numbers are the ones the tests give");

        string page = en["reallife_guide_crossing_signals"], list = ModSource(@"Meta\FeatureList.cs");
        Check(page.Contains("{signals_seen}") && page.Contains("{signals_stuck}") && list.Contains(".Fact(\"signals_seen\", () => Guide.Number(Signals.PedSignalRules.SeenAt(Settings.LodReach)))")
              && list.Contains(".Fact(\"signals_stuck\", () => Guide.Number(LampLedger.StuckAfter))"), "signals guide: its two numbers come from the rules themselves");
        Check(page.Contains("<b>" + en["reallife_render_lod_reach"] + "</b>") && page.Contains("{signals_seen_full}") && page.Contains("{signals_seen_least}") && page.Contains("{render_least}")
              && list.Contains(".Fact(\"signals_seen_full\", () => Guide.Number(Signals.PedSignalRules.SeenAt(RenderLevelRules.Game)))")
              && list.Contains(".Fact(\"signals_seen_least\", () => Guide.Number(Signals.PedSignalRules.SeenAt(RenderLevelRules.Least)))"),
            "signals guide: it names the option that brings the distance nearer, and how near");
        string crime = en["reallife_guide_crime"];
        int foot = crime.IndexOf("- On foot, crossing on red", StringComparison.Ordinal), fines = crime.IndexOf("\n- Fines are charged in full", StringComparison.Ordinal);
        int lit = crime.IndexOf("\n- With <b>" + en["reallife_crossing_signals"]
            + "</b> on,", StringComparison.Ordinal), limits = crime.IndexOf("\n# Known limits", StringComparison.Ordinal);
        Check(foot > 0 && fines > foot && lit > fines && limits > lit,
            "signals guide: the page on police stops says which light the player is judged by, after the offences and before the limits");
    }

    // A source without its comments, its texts kept.
    private static string SignalCode(string source)
    {
        return Regex.Replace(source, @"/\*.*?\*/|//[^\r\n]*|@""(?:[^""]|"""")*""|""(?:\\.|[^""\\\r\n])*""",
            m => m.Value.StartsWith("/", StringComparison.Ordinal) ? " " : m.Value, RegexOptions.Singleline);
    }
}
