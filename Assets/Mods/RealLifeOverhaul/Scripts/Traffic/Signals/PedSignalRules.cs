using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Signals
{
    /// <summary>One dark face of a signal pole in the world: its middle, and the flat way it looks (a unit vector).</summary>
    public struct SignalFace
    {
        public float X, Y, Z;
        public float WayX, WayZ;
    }

    /// <summary>
    /// A crossing the game sends its people over: the middle of its box, the flat way people walk on it (a unit vector) and
    /// half its length that way, in metres.
    /// </summary>
    public struct SignalCrossing
    {
        public float X, Z;
        public float WayX, WayZ;
        public float Half;
        public int Road;      // the road whose red lamp its people wait for; NoRoad: no junction switches that lamp
    }

    /// <summary>
    /// The end of a lane at a junction with lights (a stop line, or the first point past the junction), with the flat way
    /// from it to where people would cross that lane: on past a stop line, back towards the junction from an exit.
    /// </summary>
    public struct SignalLane
    {
        public float X, Y, Z;
        public float WayX, WayZ;
        public int Road;      // the road this lane's cars come in or leave by
        public bool Looked;   // whether people can walk over the lane there has been asked
        public float Over;    // metres from the lane's end to where they do; 0: nowhere near it
    }

    /// <summary>What a face was found to be in front of.</summary>
    public enum SignalSight
    {
        Nothing,      // no crossing and no walkway over a lane that a light stops: the face stays dark
        Crossing,     // a crossing of the game's: the face shows the lamp its people wait for
        DeadLamp,     // a crossing of the game's whose lamp no junction ever switches: dark, as there is no light to show
        Walkway       // a walkway over a lane at lights that the game has linked to no lamp: the face shows that road's lamp
    }

    /// <summary>The look over a pole's mesh, a vertex at a time, for the corners of its two faces (<see cref="PedSignalRules.FaceCorners"/>).</summary>
    public struct FaceLook
    {
        private int _seen;   // a bit for each corner met

        public void See(float x, float y, float z, float nx, float ny, float nz)
        {
            float[] corners = PedSignalRules.FaceCorners;
            for (int i = 0, bit = 1; i < corners.Length; i += 6, bit <<= 1)
            {
                if (Near(x, corners[i]) && Near(y, corners[i + 1]) && Near(z, corners[i + 2])
                    && nx * corners[i + 3] + ny * corners[i + 4] + nz * corners[i + 5] > PedSignalRules.CornerTurned)
                {
                    _seen |= bit;
                }
            }
        }

        private static bool Near(float a, float b) => Math.Abs(a - b) <= PedSignalRules.CornerNear;

        /// <summary>Corners met so far, of the eight.</summary>
        public int Met
        {
            get
            {
                int met = 0;
                for (int left = _seen; left != 0; left &= left - 1)
                {
                    met++;
                }
                return met;
            }
        }

        /// <summary>True once all eight corners have been met: the faces are where they were measured.</summary>
        public bool Holds => Met == PedSignalRules.FaceCorners.Length / 6;
    }

    /// <summary>What the city's signal poles were found to be, for the log and the checks.</summary>
    public struct SignalCount
    {
        public int Poles;       // signal poles looked at
        public int Odd;         // of them, poles whose faces are not where they were measured: left as they are
        public int Dressed;     // poles with a figure or two
        public int Crossings;   // figures lit by a crossing of the game's
        public int Walkways;    // figures lit by a walkway over a lane at lights
        public int DeadLamps;   // faces left dark: the crossing's lamp is never switched
        public int Nothing;     // faces left dark: nobody crosses in front
        public int Twins;       // faces left dark: another in the same place is lit
        public int Asked;       // questions put to the walking ground

        public int Lit => Crossings + Walkways;
        public int Faces => Crossings + Walkways + DeadLamps + Nothing + Twins;
    }

    /// <summary>
    /// Whose light each face of a city shows, a face at a time, and the count of what was found. Filled once a city (the
    /// game's crossings and the junctions' lanes), asked twice a pole, then let go.
    /// </summary>
    public sealed class SignalPicker
    {
        public readonly List<SignalCrossing> Crossings = new List<SignalCrossing>(512);
        public SignalLane[] Lanes = Array.Empty<SignalLane>();
        public SignalCount Count;

        private readonly Func<float, float, float, bool> _walkable;
        private readonly List<SignalFace> _lit = new List<SignalFace>(1024);

        public SignalPicker(Func<float, float, float, bool> walkable)
        {
            _walkable = walkable;
        }

        /// <summary>The road whose light the face shows, or <see cref="PedSignalRules.NoRoad"/>: it stays dark.</summary>
        public int Pick(in SignalFace face)
        {
            int road = PedSignalRules.RoadFor(face, Crossings, Lanes, _walkable, out SignalSight sight, ref Count.Asked);
            if (road == PedSignalRules.NoRoad)
            {
                Count.DeadLamps += sight == SignalSight.DeadLamp ? 1 : 0;
                Count.Nothing += sight == SignalSight.DeadLamp ? 0 : 1;
                return road;
            }
            for (int i = 0; i < _lit.Count; i++)
            {
                if (PedSignalRules.Twins(_lit[i], face))
                {
                    Count.Twins++;
                    return PedSignalRules.NoRoad;
                }
            }
            _lit.Add(face);
            Count.Crossings += sight == SignalSight.Crossing ? 1 : 0;
            Count.Walkways += sight == SignalSight.Crossing ? 0 : 1;
            return road;
        }

        public void Clear()
        {
            Crossings.Clear();
            Lanes = Array.Empty<SignalLane>();
            Count = default;
            _lit.Clear();
        }
    }

    /// <summary>
    /// The pedestrian signals in plain numbers: where the two dark faces of the game's signal pole are, the two figures drawn
    /// on them, and whose light a face shows. The game never lights these faces and its texture has no figure for them.
    ///
    /// Everything here was measured in the game's own files (Build 3682, read on 15 Dec 2026): 315 poles of one model, 92
    /// junctions with lights, 247 crossings with a box of which a junction switches the lamp of 209, and the walking ground
    /// baked for the city's people. Where a face has one of those crossings in front of it, the second rule (a walkway over a
    /// lane) names the same road 336 times, another road never, none 8 times; so it stands in where the game linked no
    /// crossing. Both give 438 faces a light: 338 by a crossing and 100 by a walkway (EconomyCheck/SignalChecks.cs runs these
    /// very rules over the measured city).
    /// COST: nothing per frame. Every method here runs once a city as the figures are put up, or in a test.
    /// </summary>
    public static class PedSignalRules
    {
        public const int NoRoad = -1;

        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        // ---------------------------------------------------------------- the pole (SM_TrafficLights), in its own metres

        /// <summary>The upper face: its middle. It looks along the pole's own +Z, the way its arm reaches over the road.</summary>
        public const float UpperX = -0.5876f, UpperY = 2.76625f, UpperZ = 0.1544f;

        /// <summary>The lower face: its middle. It looks along the pole's own +X.</summary>
        public const float LowerX = 0.1176f, LowerY = 2.42265f, LowerZ = 0.6031f;

        /// <summary>Metres across a face: 0.334 by 0.336.</summary>
        public const float FaceSide = 0.334f;

        /// <summary>Metres across a figure: it leaves a dark border, as a real signal does.</summary>
        public const float FigureSide = 0.30f;

        /// <summary>Metres a figure stands off its face: clear of it, and well inside the visor (3.1 cm deep: the visor stands out 0.0312 m from each face, read in the scene file's mesh).</summary>
        public const float Proud = 0.012f;

        /// <summary>The pole's levels of detail a figure is drawn with: in the third the faces are elsewhere.</summary>
        public const int Levels = 2;

        /// <summary>Metres off where the third starts at the game's own detail: 69 at a view of 60 degrees, 77 at the game's 55. For the Guide.</summary>
        public const float SeenFrom = 70f;

        /// <summary>The same with the detailed models distance at <paramref name="detail"/> per cent of the game's, to a metre: a pole's levels of detail all go with it.</summary>
        public static float SeenAt(int detail) => (float)Math.Round(SeenFrom * detail / 100f);

        /// <summary>The corners of both faces (x, y, z and the way they look), as the pole's second level of detail has them.</summary>
        public static readonly float[] FaceCorners =
        {
            -0.7546f, 2.5981f, 0.1544f, 0f, 0f, 1f,
            -0.4206f, 2.5981f, 0.1544f, 0f, 0f, 1f,
            -0.4206f, 2.9344f, 0.1544f, 0f, 0f, 1f,
            -0.7546f, 2.9344f, 0.1544f, 0f, 0f, 1f,
            0.1176f, 2.2545f, 0.4361f, 1f, 0f, 0f,
            0.1176f, 2.2545f, 0.7701f, 1f, 0f, 0f,
            0.1176f, 2.5908f, 0.7701f, 1f, 0f, 0f,
            0.1176f, 2.5908f, 0.4361f, 1f, 0f, 0f,
        };

        /// <summary>Metres a corner may be off and still be the one measured; a game update that moves the faces moves them further.</summary>
        public const float CornerNear = 0.01f;

        /// <summary>The least of a corner's own way along its face's: anything less is the box's side, not the face.</summary>
        public const float CornerTurned = 0.95f;

        // ---------------------------------------------------------------- the figures

        /// <summary>
        /// The red hand: convex quads, each four corners x and y, as the one who reads the signal sees them (x to their right,
        /// y up) in a square one unit across. The palm, its heel, four fingers of two pieces each, the thumb in two.
        /// </summary>
        public static readonly float[] Hand =
        {
            -0.32f, -0.30f, 0.08f, -0.30f, 0.11f, -0.02f, -0.32f, -0.02f,
            -0.255f, -0.48f, 0.015f, -0.48f, 0.08f, -0.30f, -0.32f, -0.30f,
            -0.32f, -0.02f, -0.225f, -0.02f, -0.225f, 0.28f, -0.32f, 0.28f,
            -0.32f, 0.28f, -0.225f, 0.28f, -0.247f, 0.315f, -0.298f, 0.315f,
            -0.208f, -0.02f, -0.113f, -0.02f, -0.113f, 0.405f, -0.208f, 0.405f,
            -0.208f, 0.405f, -0.113f, 0.405f, -0.135f, 0.44f, -0.186f, 0.44f,
            -0.096f, -0.02f, -0.001f, -0.02f, -0.001f, 0.445f, -0.096f, 0.445f,
            -0.096f, 0.445f, -0.001f, 0.445f, -0.023f, 0.48f, -0.074f, 0.48f,
            0.017f, -0.02f, 0.11f, -0.02f, 0.11f, 0.365f, 0.017f, 0.365f,
            0.017f, 0.365f, 0.11f, 0.365f, 0.088f, 0.40f, 0.039f, 0.40f,
            0.08f, -0.30f, 0.225f, -0.085f, 0.157f, 0.005f, 0.1025f, -0.09f,
            0.225f, -0.085f, 0.32f, 0.115f, 0.24f, 0.15f, 0.157f, 0.005f,
        };

        /// <summary>The green man, as <see cref="Hand"/>: the head in three pieces, chest and waist, two legs and two arms of two pieces each.</summary>
        public static readonly float[] Man =
        {
            -0.01f, 0.315f, 0.08f, 0.315f, 0.13f, 0.365f, -0.06f, 0.365f,
            -0.06f, 0.365f, 0.13f, 0.365f, 0.13f, 0.435f, -0.06f, 0.435f,
            -0.06f, 0.435f, 0.13f, 0.435f, 0.08f, 0.485f, -0.01f, 0.485f,
            -0.045f, 0.12f, 0.12f, 0.12f, 0.12f, 0.285f, -0.065f, 0.285f,
            -0.04f, -0.05f, 0.135f, -0.05f, 0.12f, 0.12f, -0.045f, 0.12f,
            -0.17f, -0.215f, -0.065f, -0.255f, 0.07f, -0.05f, -0.04f, -0.05f,
            -0.28f, -0.485f, -0.17f, -0.485f, -0.065f, -0.255f, -0.17f, -0.215f,
            0.115f, -0.265f, 0.22f, -0.235f, 0.135f, -0.05f, 0.03f, -0.05f,
            0.255f, -0.485f, 0.35f, -0.44f, 0.22f, -0.235f, 0.115f, -0.265f,
            -0.25f, 0.13f, -0.19f, 0.06f, -0.045f, 0.165f, -0.065f, 0.285f,
            -0.35f, -0.035f, -0.275f, -0.075f, -0.19f, 0.06f, -0.25f, 0.13f,
            0.18f, 0.07f, 0.25f, 0.125f, 0.12f, 0.285f, 0.105f, 0.17f,
            0.25f, -0.08f, 0.33f, -0.045f, 0.25f, 0.125f, 0.18f, 0.07f,
        };

        /// <summary>
        /// A figure as a flat mesh that looks along its own +Z: x and y in metres, four corners a quad, and the triangles. Who
        /// reads the signal stands on that side, with the mesh's +X at their left, so x is turned about; the triangles run the
        /// way the engine draws from that side.
        /// </summary>
        public static void Figure(float[] quads, float side, out float[] points, out int[] triangles)
        {
            int count = quads.Length / 8;
            points = new float[count * 8];
            triangles = new int[count * 6];
            for (int q = 0; q < count; q++)
            {
                for (int c = 0; c < 4; c++)
                {
                    points[q * 8 + c * 2] = -quads[q * 8 + c * 2] * side;
                    points[q * 8 + c * 2 + 1] = quads[q * 8 + c * 2 + 1] * side;
                }
                bool turns = Area(points, q) > 0f;   // corner to corner round the quad, x towards y: the front, seen from +Z
                int first = q * 4, at = q * 6;
                triangles[at] = first;
                triangles[at + 1] = first + (turns ? 1 : 2);
                triangles[at + 2] = first + (turns ? 2 : 1);
                triangles[at + 3] = first;
                triangles[at + 4] = first + (turns ? 2 : 3);
                triangles[at + 5] = first + (turns ? 3 : 2);
            }
        }

        /// <summary>The area of one quad of a list of eight numbers each: above 0 when its corners run from x towards y.</summary>
        public static float Area(float[] points, int quad)
        {
            float sum = 0f;
            int at = quad * 8;
            for (int c = 0; c < 4; c++)
            {
                int next = (c + 1) % 4;
                sum += points[at + c * 2] * points[at + next * 2 + 1] - points[at + next * 2] * points[at + c * 2 + 1];
            }
            return sum * 0.5f;
        }

        // ---------------------------------------------------------------- how bright

        /// <summary>
        /// How brightly each figure glows, in nits. The car lamps glow at 230,000, which the game's fixed exposure turns into
        /// plain white with a coloured halo: good for a lens, but a hand and a man in that material would both be white. These are
        /// the brightest each colour can be and still be seen as red and as green in the game's picture.
        /// </summary>
        public const float RedNits = 2458f, GreenNits = 1475f;

        // ---------------------------------------------------------------- whose light a face shows

        // A crossing of the game's is in front of a face when people walk on it the way the face looks, and its near end is close.
        public const float AlongLeast = 0.9f;    // the least of its way along the face's (26 degrees off at most)
        public const float GapLeast = -2f;       // metres from the face to its near end: the pole may stand a little past it
        public const float GapMost = 9f;
        public const float SideMost = 4.5f;      // metres its middle line may be to the side
        private const float DeadLater = 0.5f;    // metres a crossing whose lamp is never switched counts as further off: its live twin wins
        private const float HalfLeast = 0.5f;    // metres: a crossing without a box is nowhere

        // A walkway over a lane is in front of a face when the lane runs across the way it looks, and people cross it close by.
        public const float AcrossMost = 0.35f;   // the most of the lane's way along the face's (70 degrees or more between them)
        public const float LaneMost = 20f;       // metres ahead of the face
        public const float LaneSide = 8f;        // metres to the side: the far side of a wide avenue's walkway
        private const float EyeLevel = 2.5f;     // metres a face hangs over the pavement
        private const float HeightMost = 3f;     // metres the lane may be above or below that pavement

        // Where people walk over a lane: looked for from its end, a step at a time. The narrowest of the city's walkways is 1.25 m and the
        // question reaches half a metre round, so a step of a metre passes over none: half of it lit the very same faces for twice the questions.
        public const float WalkStep = 1f;        // metres
        public const float WalkMost = 12f;       // metres from the lane's end (the city's lie 2 to 8 m past a stop line, a few at 10)
        public const float WalkPast = 1.5f;      // metres past where the walkway begins: about its middle

        /// <summary>Faces this near each other that look the same way are one (metres): the city has two poles in one place at one junction.</summary>
        public const float TwinNear = 0.2f;

        /// <summary>
        /// The game's crossing in front of a face: its place in the list, or -1. The nearest wins; between two at one place the
        /// one whose lamp a junction switches; between two alike the first road of the game's list, whatever order the crossings
        /// come in. A crossing found may still have no road.
        /// </summary>
        public static int CrossingAhead(in SignalFace face, List<SignalCrossing> crossings)
        {
            int best = -1, nearest = int.MaxValue;
            for (int i = 0; i < crossings.Count; i++)
            {
                SignalCrossing c = crossings[i];
                if (c.Half < HalfLeast || Math.Abs(c.WayX * face.WayX + c.WayZ * face.WayZ) < AlongLeast)
                {
                    continue;
                }
                float dx = c.X - face.X, dz = c.Z - face.Z;
                float gap = dx * face.WayX + dz * face.WayZ - c.Half;
                float side = Math.Abs(dz * face.WayX - dx * face.WayZ);
                if (gap < GapLeast || gap > GapMost || side > SideMost)
                {
                    continue;
                }
                int counted = Centimetres(c.Road == NoRoad ? gap + DeadLater : gap);
                if (counted < nearest || (counted == nearest && Before(c.Road, crossings[best].Road)))
                {
                    nearest = counted;
                    best = i;
                }
            }
            return best;
        }

        // Distances are compared in whole centimetres and then by the road, so that the order of a list never decides.
        private static int Centimetres(float metres) => (int)Math.Round(metres * 100f);

        private static bool Before(int road, int other) => (uint)road < (uint)other;   // NoRoad comes last

        /// <summary>True if a lane could have its walkway in front of a face: worth asking where people cross it.</summary>
        public static bool MayServe(in SignalFace face, in SignalLane lane)
        {
            if (Math.Abs(lane.WayX * face.WayX + lane.WayZ * face.WayZ) >= AcrossMost || Math.Abs(lane.Y - (face.Y - EyeLevel)) >= HeightMost)
            {
                return false;
            }
            float most = WalkMost + WalkPast, drift = most * AcrossMost;
            float dx = lane.X - face.X, dz = lane.Z - face.Z;
            float ahead = dx * face.WayX + dz * face.WayZ;
            return ahead > -drift && ahead < LaneMost + drift && Math.Abs(dz * face.WayX - dx * face.WayZ) <= LaneSide + most;
        }

        /// <summary>
        /// Where people walk over a lane, asked once a lane: steps away from its end until <paramref name="walkable"/> says yes.
        /// Returns the questions put.
        /// </summary>
        public static int Look(ref SignalLane lane, Func<float, float, float, bool> walkable)
        {
            if (lane.Looked)
            {
                return 0;
            }
            lane.Looked = true;
            lane.Over = 0f;
            int asked = 0;
            for (float off = WalkStep; off <= WalkMost + 0.01f; off += WalkStep)
            {
                asked++;
                if (walkable(lane.X + lane.WayX * off, lane.Y, lane.Z + lane.WayZ * off))
                {
                    lane.Over = off + WalkPast;
                    break;
                }
            }
            return asked;
        }

        /// <summary>True if the walkway found over a lane is in front of a face; <paramref name="ahead"/> is how far, in metres.</summary>
        public static bool Serves(in SignalFace face, in SignalLane lane, out float ahead)
        {
            ahead = 0f;
            if (lane.Over <= 0f || !MayServe(face, lane))
            {
                return false;
            }
            float dx = lane.X + lane.WayX * lane.Over - face.X, dz = lane.Z + lane.WayZ * lane.Over - face.Z;
            ahead = dx * face.WayX + dz * face.WayZ;
            return ahead > 0f && ahead < LaneMost && Math.Abs(dz * face.WayX - dx * face.WayZ) <= LaneSide;
        }

        /// <summary>
        /// The road whose light a face shows, or <see cref="NoRoad"/>: the road of the game's crossing in front of it; where
        /// there is none, the road of the nearest lane whose walkway is. <paramref name="asked"/> counts the questions put to
        /// the walking ground.
        /// </summary>
        public static int RoadFor(in SignalFace face, List<SignalCrossing> crossings, SignalLane[] lanes, Func<float, float, float, bool> walkable,
                                  out SignalSight sight, ref int asked)
        {
            int crossing = CrossingAhead(face, crossings);
            if (crossing >= 0)
            {
                int road = crossings[crossing].Road;
                sight = road == NoRoad ? SignalSight.DeadLamp : SignalSight.Crossing;
                return road;
            }
            int best = NoRoad, nearest = int.MaxValue;
            for (int i = 0; i < lanes.Length; i++)
            {
                if (!MayServe(face, lanes[i]))
                {
                    continue;
                }
                asked += Look(ref lanes[i], walkable);
                if (!Serves(face, lanes[i], out float ahead))
                {
                    continue;
                }
                int counted = Centimetres(ahead);
                if (counted < nearest || (counted == nearest && Before(lanes[i].Road, best)))
                {
                    nearest = counted;
                    best = lanes[i].Road;
                }
            }
            sight = best == NoRoad ? SignalSight.Nothing : SignalSight.Walkway;
            return best;
        }

        /// <summary>True if two faces are the same one twice: at one place, looking one way.</summary>
        public static bool Twins(in SignalFace a, in SignalFace b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z;
            return dx * dx + dy * dy + dz * dz < TwinNear * TwinNear && a.WayX * b.WayX + a.WayZ * b.WayZ > AlongLeast;
        }

        /// <summary>People may walk while the cars' red lamp is lit: the game's own rule for its walkers, and the one the player is judged by.</summary>
        public static bool Walk(bool redLampLit) => redLampLit;

        /// <summary>
        /// The road a junction's lights favour next, of <paramref name="roads"/>, when <paramref name="now"/> has the green or
        /// the amber. Only that one can be given the green out of turn: the game goes on from the road it had reached, so any
        /// other would leave two roads green at once.
        /// </summary>
        public static int NextRoad(int now, int roads)
        {
            return roads <= 0 ? NoRoad : now < 0 ? 0 : (now + 1) % roads;
        }

        /// <summary>
        /// True if the test may move a junction's lights on. The game finds a junction by its name and changes every one that
        /// has it (four names of the city's are on two junctions each). With two roads the turn can only go to the other one,
        /// wherever each junction had got to; with more, the one that was not meant could be left with two roads green at once.
        /// </summary>
        public static bool MayChange(int roads, bool nameShared)
        {
            return roads == 2 || (roads > 2 && !nameShared);
        }

        /// <summary>
        /// Changes of the game's own, at a junction whose lights the test has moved on, until the game's turn has surely come to
        /// the road the test favoured: the amber of the road it had reached, and that road's red.
        /// </summary>
        public const int OwnChanges = 2;

        /// <summary>
        /// True if the test may move the lights on again: <paramref name="told"/> changes have come, and the last move asked for
        /// <paramref name="from"/>. Before that the game still goes by the road it had reached, so at a junction of three roads
        /// or more a second move would leave two of them green at once. With two roads the turn only goes to and fro.
        /// </summary>
        public static bool MayMoveAgain(int roads, int told, int from)
        {
            return roads <= 2 || told >= from;
        }

        // ---------------------------------------------------------------- what the log says

        /// <summary>The city's figures in one line, whatever the player's settings: what a report of a dark signal is read with.</summary>
        public static string Line(in SignalCount c, double milliseconds, bool hidden)
        {
            return "Signals: " + c.Lit.ToString(Plain) + " pedestrian signals on " + c.Dressed.ToString(Plain) + " of the city's " + c.Poles.ToString(Plain)
                   + " signal poles show their light (" + c.Crossings.ToString(Plain) + " by the game's own crossings, " + c.Walkways.ToString(Plain)
                   + " by a walkway over a lane at lights), put up in " + milliseconds.ToString("F1", Plain) + " ms "
                   + (hidden ? "behind a dark screen." : "a little a frame.");
        }

        /// <summary>
        /// The name Unity gives the one mesh it makes of a scene's static objects when it batches them (the player has these unreadable). Three of the city's 315 signal poles have
        /// their second level of detail as such a mesh (read in the scene file, level5: "Combined Mesh (root: scene)" 18, 19 and 26), so the mod cannot read their corners.
        /// </summary>
        public const string StaticBatch = "Combined Mesh";

        /// <summary>True for a mesh the engine made by batching static objects: what a pole whose own mesh was merged into it shows when asked for its mesh.</summary>
        public static bool IsStaticBatch(string meshName) => meshName != null && meshName.StartsWith(StaticBatch, StringComparison.Ordinal);

        /// <summary>
        /// Whether a pole whose mesh could not be measured is taken as the model the others of the city were measured on: its mesh is an unreadable static batch (the
        /// pole itself is the same object, with its four levels and child, which only the batching changed), and a readable pole of the city was found to have its faces
        /// where they were measured. With no readable pole as measured, or another unreadable mesh, it stays as the game made it (a game that moved the faces moves
        /// them on the readable poles too, which then say so).
        /// </summary>
        public static bool TakenAsMeasured(string meshName, bool readable, bool modelMeasured) => !readable && modelMeasured && IsStaticBatch(meshName);

        /// <summary>The self-check of the same: every face accounted for, and the whole of the city's poles as they were measured.</summary>
        public static string CheckLine(in SignalCount c, int made, bool crossingsListed)
        {
            string wrong = c.Poles == 0 ? "no signal pole found among the city's street lamps"
                : c.Odd > 0 ? c.Odd.ToString(Plain) + " pole(s) with their faces elsewhere than measured"
                : c.Faces != c.Poles * 2 ? c.Faces.ToString(Plain) + " faces looked at on " + c.Poles.ToString(Plain) + " poles"
                : made != c.Lit ? made.ToString(Plain) + " figures made for " + c.Lit.ToString(Plain) + " faces"
                : !crossingsListed ? "the game's crossings could not be listed, so every figure goes by the walkways alone"
                : c.Crossings == 0 ? "no face has a crossing of the game's in front of it" : null;
            return "Signals check (heads: " + c.Lit.ToString(Plain) + " of " + c.Faces.ToString(Plain) + " lit; dark: " + c.DeadLamps.ToString(Plain)
                   + " before a crossing whose lamp is never switched, " + c.Nothing.ToString(Plain) + " with nobody crossing in front, " + c.Twins.ToString(Plain)
                   + " twice in one place; " + c.Asked.ToString(Plain) + " questions to the walking ground): " + (wrong == null ? "PASS." : "FAIL (" + wrong + ").");
        }

        /// <summary>The self-check of a light that turned: the road, what its people may do now, and how many of its figures show it.</summary>
        public static string TurnedLine(string junction, int number, int roads, bool walk, int agree, int figures)
        {
            return "Signals check (a light changed: " + junction + ", road " + (number + 1).ToString(Plain) + " of " + roads.ToString(Plain) + ", people "
                   + (walk ? "may walk" : "must wait") + "): " + agree.ToString(Plain) + " of " + figures.ToString(Plain) + " figures show "
                   + (walk ? "the green man" : "the red hand") + ": " + (figures > 0 && agree == figures ? "PASS." : "FAIL (a figure that shows another light than its lamp).");
        }
    }
}
