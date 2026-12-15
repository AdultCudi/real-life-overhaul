using System;
using System.Collections.Generic;
using GleyTrafficSystem;
using GleyUrbanAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace RealLifeOverhaul.Signals
{
    /// <summary>One road into a junction with lights, and the figures that show people its light.</summary>
    internal sealed class SignalRoad
    {
        public string Junction;      // the game's own name for it: two junctions may share one
        public int Place;            // the junction's place in the game's list
        public int Number;           // the road's place among the junction's
        public int Roads;            // how many roads the junction has
        public GameObject Red;       // the lamp its cars stop for: lit, people may walk
        public bool Walk;            // what its figures show now
        public int Told;             // changes of its junction's lights the game has told of
        public int MoveFrom;         // of them, how many there must be before the test moves the lights on again
        public readonly List<MeshFilter> Filters = new List<MeshFilter>(4);
        public readonly List<MeshRenderer> Renderers = new List<MeshRenderer>(4);
    }

    /// <summary>
    /// What the pedestrian signals read and change of the game, and the only file of theirs that names its types: the poles
    /// (from the game's own register of street lamps, so nothing is searched for), the junctions' roads and lamps, the figures'
    /// two meshes and two materials, and the game's own way of being told of a light (Manager.SetTrafficLightsBehaviour).
    ///
    /// A figure is one object under its pole with a mesh and a renderer, no collider, no shadow, no script. Its renderer is
    /// in the pole's first two levels of detail, so the engine culls it with the pole: further off than about 70 m, where the
    /// third begins, it is not drawn at all.
    /// COST: nothing per frame in the mod's code. Drawn: two small draws a figure in view (the depth pass and the surface), 24
    /// or 26 triangles, from two shared meshes and two shared materials that the engine batches with the game's own.
    /// </summary>
    internal static class PedSignalGame
    {
        public const string FigureName = "RealLifeOverhaul PedHead";
        private const string LevelName = "SM_TrafficLight_LOD1";   // the pole's second level of detail: its child, and the mesh that can be read

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissiveColour = Shader.PropertyToID("_EmissiveColor");
        private static readonly Quaternion Across = Quaternion.Euler(0f, 90f, 0f);   // the lower face looks along the pole's +X

        private static readonly List<StreetLamp> Posts = new List<StreetLamp>();   // only while the figures are put up
        private static readonly List<Vector3> Points = new List<Vector3>(2048), Ways = new List<Vector3>(2048);

        private static TrafficLightsBehaviour _ours, _theirs;   // made once and kept (RLO-PERF-008)
        private static Mesh _hand, _man;
        private static Material _red, _green;
        private static int _layer;
        private static uint _lightLayers = 1u;

        /// <summary>True once the game's traffic runs here: its junctions are there to be told by.</summary>
        public static bool Up => TrafficManager.HasInstance && TrafficManager.IsInitialized;

        // ---------------------------------------------------------------- the junctions

        /// <summary>
        /// The roads into the city's junctions with lights, in the game's order, with the number of each by every red lamp it
        /// has (the lamp's instance id), and the ends of their lanes. Read once a city from the traffic's own data.
        /// </summary>
        public static SignalLane[] ReadRoads(List<SignalRoad> roads, Dictionary<int, int> numbers)
        {
            roads.Clear();
            numbers.Clear();
            CurrentSceneData data = RoadData.Scene;
            var lanes = new List<SignalLane>(1024);
            if (data == null || data.allLightsIntersections == null || data.allWaypoints == null)
            {
                return lanes.ToArray();
            }
            var ways = new List<Vector3>(8);
            var whose = new List<int>(8);
            for (int j = 0; j < data.allLightsIntersections.Length; j++)
            {
                TrafficLightsIntersection junction = data.allLightsIntersections[j];
                if (junction == null || junction.stopWaypoints == null)
                {
                    continue;
                }
                ways.Clear();
                whose.Clear();
                for (int w = 0; w < junction.stopWaypoints.Count; w++)
                {
                    var road = new SignalRoad { Junction = junction.name, Place = j, Number = w, Roads = junction.stopWaypoints.Count };
                    int number = roads.Count;
                    roads.Add(road);
                    ReadLamps(junction.stopWaypoints[w], road, number, numbers);
                    List<int> stops = junction.stopWaypoints[w] != null ? junction.stopWaypoints[w].roadWaypoints : null;
                    for (int s = 0; stops != null && s < stops.Count; s++)
                    {
                        if (At(data, stops[s], out Waypoint stop) && Into(data, stop, out Vector3 way))
                        {
                            ways.Add(way);
                            whose.Add(number);
                            Put(lanes, stop, way, number, road);
                        }
                    }
                }
                ReadExits(data, junction, roads, ways, whose, lanes);
            }
            return lanes.ToArray();
        }

        // A road's red lamps: the first speaks for all, as the game switches them together; a crossing may wait for any.
        private static void ReadLamps(IntersectionStopWaypointsIndex stop, SignalRoad road, int number, Dictionary<int, int> numbers)
        {
            List<GameObject> reds = stop != null ? stop.redLightObjects : null;
            for (int i = 0; reds != null && i < reds.Count; i++)
            {
                if (reds[i] == null)
                {
                    continue;
                }
                if (road.Red == null)
                {
                    road.Red = reds[i];
                }
                int id = reds[i].GetInstanceID();
                if (!numbers.ContainsKey(id))
                {
                    numbers.Add(id, number);
                }
            }
        }

        // The lanes out of a junction: people cross one just before its first point past the junction, on the light of the road
        // it runs along. A lane that runs along two roads or none is left out: whose light its people go by cannot be told.
        private static void ReadExits(CurrentSceneData data, TrafficLightsIntersection junction, List<SignalRoad> roads, List<Vector3> ways, List<int> whose,
                                      List<SignalLane> lanes)
        {
            for (int e = 0; junction.exitWaypoints != null && e < junction.exitWaypoints.Count; e++)
            {
                if (!At(data, junction.exitWaypoints[e], out Waypoint exit) || !(OutOf(data, exit, out Vector3 way) || Into(data, exit, out way)))
                {
                    continue;
                }
                int road = PedSignalRules.NoRoad;
                bool one = true;
                for (int i = 0; i < ways.Count; i++)
                {
                    if (Mathf.Abs(Vector3.Dot(ways[i], way)) <= PedSignalRules.AlongLeast || whose[i] == road)
                    {
                        continue;
                    }
                    one &= road == PedSignalRules.NoRoad;
                    road = whose[i];
                }
                if (one && road != PedSignalRules.NoRoad)
                {
                    Put(lanes, exit, -way, road, roads[road]);
                }
            }
        }

        private static void Put(List<SignalLane> lanes, Waypoint end, Vector3 way, int number, SignalRoad road)
        {
            if (road.Red != null)
            {
                lanes.Add(new SignalLane { X = end.position.x, Y = end.position.y, Z = end.position.z, WayX = way.x, WayZ = way.z, Road = number });
            }
        }

        private static bool At(CurrentSceneData data, int index, out Waypoint point)
        {
            point = index >= 0 && index < data.allWaypoints.Length ? data.allWaypoints[index] : null;
            return point != null;
        }

        // The flat way a lane comes into a point, and the way it leaves it.
        private static bool Into(CurrentSceneData data, Waypoint point, out Vector3 way)
        {
            way = default;
            return point.prev != null && point.prev.Count > 0 && At(data, point.prev[0], out Waypoint before) && Flat(before.position, point.position, out way);
        }

        private static bool OutOf(CurrentSceneData data, Waypoint point, out Vector3 way)
        {
            way = default;
            return point.neighbors != null && point.neighbors.Count > 0 && At(data, point.neighbors[0], out Waypoint after) && Flat(point.position, after.position, out way);
        }

        private static bool Flat(Vector3 from, Vector3 to, out Vector3 way)
        {
            way = new Vector3(to.x - from.x, 0f, to.z - from.z);
            float length = way.magnitude;
            if (length < 0.01f)
            {
                return false;
            }
            way /= length;
            return true;
        }

        /// <summary>The crossings the mod lists once a city (Traffic/Crossings), each with the road whose lamp its people wait for.</summary>
        public static void ReadCrossings(List<SignalCrossing> crossings, Dictionary<int, int> numbers)
        {
            crossings.Clear();
            for (int i = 0; i < Crossings.Count; i++)
            {
                if (!Crossings.TryAt(i, out Vector3 centre, out Vector3 along, out float half, out GameObject red))
                {
                    continue;
                }
                crossings.Add(new SignalCrossing
                {
                    X = centre.x, Z = centre.z, WayX = along.x, WayZ = along.z, Half = half,
                    Road = red != null && numbers.TryGetValue(red.GetInstanceID(), out int number) ? number : PedSignalRules.NoRoad
                });
            }
        }

        /// <summary>True where the city's people can walk: the question the police put to know a pavement or a crossing from the road.</summary>
        public static bool Walkable(float x, float y, float z)
        {
            return NavMesh.SamplePosition(new Vector3(x, y + 0.1f, z), out _, 0.5f, StreetSpots.Pavement);
        }

        // ---------------------------------------------------------------- the poles

        /// <summary>
        /// Lists the city's street lamps, the signal poles among them, and says how many there are: none while the street is not
        /// shown, -1 where this game keeps its register of them elsewhere.
        /// </summary>
        public static int ReadPosts()
        {
            Posts.Clear();
            if (!PerfGame.KnowsLamps)
            {
                return -1;
            }
            PerfGame.Lamps(Posts);
            return Posts.Count;
        }

        public static int PostCount => Posts.Count;

        public static void ForgetPosts()
        {
            Posts.Clear();
        }

        /// <summary>The signal pole a street lamp of the list is part of: its levels of detail and the mesh that can be read; false for a plain lamp post.</summary>
        public static bool Pole(int post, out LODGroup pole, out Mesh mesh)
        {
            pole = null;
            mesh = null;
            StreetLamp lamp = Posts[post];
            Transform level = lamp != null ? lamp.transform.Find(LevelName) : null;
            if (level == null || !level.TryGetComponent(out MeshFilter filter) || !lamp.TryGetComponent(out pole) || pole.lodCount < PedSignalRules.Levels)
            {
                return false;
            }
            mesh = filter.sharedMesh;
            return mesh != null;
        }

        /// <summary>True if a pole's mesh has its two faces where they were measured (their eight corners); false too if it cannot be read.</summary>
        public static bool FacesFound(Mesh mesh)
        {
            var look = new FaceLook();
            if (mesh.isReadable)
            {
                mesh.GetVertices(Points);
                mesh.GetNormals(Ways);
                for (int i = 0; i < Points.Count && i < Ways.Count; i++)
                {
                    look.See(Points[i].x, Points[i].y, Points[i].z, Ways[i].x, Ways[i].y, Ways[i].z);
                }
                Points.Clear();
                Ways.Clear();
            }
            return look.Holds;
        }

        /// <summary>One of a pole's two faces in the world.</summary>
        public static SignalFace Face(LODGroup pole, bool upper)
        {
            Transform at = pole.transform;
            Vector3 centre = at.TransformPoint(upper
                ? new Vector3(PedSignalRules.UpperX, PedSignalRules.UpperY, PedSignalRules.UpperZ)
                : new Vector3(PedSignalRules.LowerX, PedSignalRules.LowerY, PedSignalRules.LowerZ));
            Vector3 way = at.TransformVector(upper ? Vector3.forward : Vector3.right);   // with the pole's scale: eight poles of the city's are turned by it
            way.y = 0f;
            way.Normalize();
            return new SignalFace { X = centre.x, Y = centre.y, Z = centre.z, WayX = way.x, WayZ = way.z };
        }

        // ---------------------------------------------------------------- the figures

        /// <summary>
        /// Makes the two meshes and the two materials all figures share, the materials copies of the game's own car lamps' (its
        /// shader, queue and settings, so nothing new is asked of the renderer) at a glow that keeps their colour. False where
        /// no lamp has them.
        /// </summary>
        public static bool MakeLooks()
        {
            CurrentSceneData data = RoadData.Scene;
            MeshRenderer red = null, green = null;
            for (int j = 0; data != null && data.allLightsIntersections != null && j < data.allLightsIntersections.Length && (red == null || green == null); j++)
            {
                TrafficLightsIntersection junction = data.allLightsIntersections[j];
                for (int w = 0; junction != null && junction.stopWaypoints != null && w < junction.stopWaypoints.Count && (red == null || green == null); w++)
                {
                    IntersectionStopWaypointsIndex road = junction.stopWaypoints[w];
                    red = red != null || road == null ? red : LampOf(road.redLightObjects);
                    green = green != null || road == null ? green : LampOf(road.greenLightObjects);
                }
            }
            if (red == null || green == null)
            {
                return false;
            }
            DropLooks();
            _hand = new Mesh { name = "RealLifeOverhaul signal hand" };
            _man = new Mesh { name = "RealLifeOverhaul signal man" };
            Draw(_hand, PedSignalRules.Hand);
            Draw(_man, PedSignalRules.Man);
            _red = new Material(red.sharedMaterial) { name = "RealLifeOverhaul signal red" };
            _green = new Material(green.sharedMaterial) { name = "RealLifeOverhaul signal green" };
            Glow(_red, PedSignalRules.RedNits);
            Glow(_green, PedSignalRules.GreenNits);
            _layer = red.gameObject.layer;
            _lightLayers = red.renderingLayerMask;
            return true;
        }

        // The disc of a car lamp: on the lamp itself, or on the game's own lamp hung under the plain one of a junction the mod made.
        private static MeshRenderer LampOf(List<GameObject> lamps)
        {
            for (int i = 0; lamps != null && i < lamps.Count; i++)
            {
                MeshRenderer disc = lamps[i] != null ? lamps[i].GetComponentInChildren<MeshRenderer>(true) : null;
                if (disc != null && disc.sharedMaterial != null && disc.sharedMaterial.HasProperty(EmissiveColour)
                    && disc.sharedMaterial.GetColor(EmissiveColour).maxColorComponent > 0f)
                {
                    return disc;
                }
            }
            return null;
        }

        private static void Draw(Mesh mesh, float[] quads)
        {
            PedSignalRules.Figure(quads, PedSignalRules.FigureSide, out float[] points, out int[] triangles);
            int count = points.Length / 2;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var tangents = new Vector4[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(points[i * 2], points[i * 2 + 1], 0f);
                normals[i] = Vector3.forward;
                tangents[i] = new Vector4(1f, 0f, 0f, 1f);
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = new Vector2[count];
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);   // never read again: the copy in memory goes
        }

        // Black but for its glow: the colour is the lamp's own, at the brightness given.
        private static void Glow(Material material, float nits)
        {
            Color colour = material.GetColor(EmissiveColour);
            float share = nits / colour.maxColorComponent;
            material.SetColor(BaseColour, Color.black);
            material.SetColor(EmissiveColour, new Color(colour.r * share, colour.g * share, colour.b * share, 1f));
        }

        /// <summary>
        /// Puts a figure on each face of a pole that has a road (either may be null), not drawn until <see cref="Light"/>: both go
        /// into the pole's levels of detail in one step. Returns how many were put up.
        /// </summary>
        public static int PutUp(LODGroup pole, SignalRoad upper, SignalRoad lower)
        {
            if (upper == null && lower == null)
            {
                return 0;
            }
            LOD[] levels = pole.GetLODs();
            MeshRenderer first = upper == null ? null
                : Figure(pole.transform, upper, new Vector3(PedSignalRules.UpperX, PedSignalRules.UpperY, PedSignalRules.UpperZ + PedSignalRules.Proud), Quaternion.identity);
            MeshRenderer second = lower == null ? null
                : Figure(pole.transform, lower, new Vector3(PedSignalRules.LowerX + PedSignalRules.Proud, PedSignalRules.LowerY, PedSignalRules.LowerZ), Across);
            for (int i = 0; i < PedSignalRules.Levels; i++)
            {
                levels[i].renderers = With(levels[i].renderers, first, second);
            }
            pole.SetLODs(levels);
            return (first != null ? 1 : 0) + (second != null ? 1 : 0);
        }

        private static MeshRenderer Figure(Transform pole, SignalRoad road, Vector3 at, Quaternion turned)
        {
            var figure = new GameObject(FigureName) { layer = _layer };
            figure.transform.SetParent(pole, false);
            figure.transform.localPosition = at;
            figure.transform.localRotation = turned;
            MeshFilter filter = figure.AddComponent<MeshFilter>();
            filter.sharedMesh = _hand;
            MeshRenderer renderer = figure.AddComponent<MeshRenderer>();
            renderer.enabled = false;
            renderer.sharedMaterial = _red;
            renderer.renderingLayerMask = _lightLayers;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            road.Filters.Add(filter);
            road.Renderers.Add(renderer);
            return renderer;
        }

        private static Renderer[] With(Renderer[] had, Renderer first, Renderer second)
        {
            int count = had != null ? had.Length : 0;
            var all = new Renderer[count + (first != null ? 1 : 0) + (second != null ? 1 : 0)];
            had?.CopyTo(all, 0);
            if (first != null)
            {
                all[count++] = first;
            }
            if (second != null)
            {
                all[count] = second;
            }
            return all;
        }

        /// <summary>Puts the figure of a road's light on its faces: two references a face, nothing made.</summary>
        public static void Show(SignalRoad road, bool walk)
        {
            road.Walk = walk;
            Mesh figure = walk ? _man : _hand;
            Material glow = walk ? _green : _red;
            for (int i = 0; i < road.Renderers.Count; i++)
            {
                if (road.Renderers[i] != null)   // gone with its pole
                {
                    road.Filters[i].sharedMesh = figure;
                    road.Renderers[i].sharedMaterial = glow;
                }
            }
        }

        /// <summary>Whether a road's figures are drawn at all.</summary>
        public static void Light(SignalRoad road, bool on)
        {
            for (int i = 0; i < road.Renderers.Count; i++)
            {
                if (road.Renderers[i] != null)
                {
                    road.Renderers[i].enabled = on;
                }
            }
        }

        /// <summary>True if a face shows the figure that its road's lamp asks for now: what is really on it, not what the mod last meant.</summary>
        public static bool Agrees(SignalRoad road, int face)
        {
            bool walk = PedSignalRules.Walk(road.Red != null && road.Red.activeSelf);
            return road.Renderers[face].enabled && ReferenceEquals(road.Filters[face].sharedMesh, walk ? _man : _hand)
                   && ReferenceEquals(road.Renderers[face].sharedMaterial, walk ? _green : _red);
        }

        /// <summary>The city goes: the meshes and materials are let go, and the figures with them, before the poles they hang on.</summary>
        public static void Drop(List<SignalRoad> roads)
        {
            for (int r = 0; r < roads.Count; r++)
            {
                for (int i = 0; i < roads[r].Renderers.Count; i++)
                {
                    if (roads[r].Renderers[i] != null)
                    {
                        Object.Destroy(roads[r].Renderers[i].gameObject);   // RLO-PERF-018 no trees, RLO-PERF-023 no cullables: a mesh and a renderer of the mod's
                    }
                }
                roads[r].Filters.Clear();
                roads[r].Renderers.Clear();
            }
            DropLooks();
        }

        private static void DropLooks()
        {
            if (_hand != null)
            {
                Object.Destroy(_hand);
            }
            if (_man != null)
            {
                Object.Destroy(_man);
            }
            if (_red != null)
            {
                Object.Destroy(_red);
            }
            if (_green != null)
            {
                Object.Destroy(_green);
            }
            _hand = _man = null;
            _red = _green = null;
        }

        // ---------------------------------------------------------------- the lights

        /// <summary>
        /// The game's junctions tell the mod of every light from now on, in place of telling only their own lamps. No other mod
        /// is known to ask for this, and the game has no way to say who does: the last to ask is told.
        /// </summary>
        public static void Take()
        {
            Manager.SetTrafficLightsBehaviour(_ours ?? (_ours = OnLights));
        }

        /// <summary>The game's junctions switch their own lamps and nothing more, exactly as without the mod. Safe in any state.</summary>
        public static void GiveBack()
        {
            if (Up)
            {
                Manager.SetTrafficLightsBehaviour(_theirs ?? (_theirs = TrafficLightsBehaviours.DefaultBehaviour));
            }
        }

        // From the game, once a road each time one of a junction's lights changes (and from Going Public, for a guest's junctions).
        // The game's own switching comes first and stands outside the mod's guard: whatever becomes of the figures, the lamps change.
        private static void OnLights(TrafficLightsColor colour, List<GameObject> red, List<GameObject> yellow, List<GameObject> green, string name)
        {
            TrafficLightsBehaviours.DefaultBehaviour(colour, red, yellow, green, name);
            try
            {
                PedSignals.Changed(red);
            }
            catch (Exception e)
            {
                Guard.Fail(PedSignals.SignalGuard, e);
            }
        }

        /// <summary>For the test: a junction's lights favour a road at once, and go on from there by themselves.</summary>
        public static void Favour(SignalRoad road, int number)
        {
            Manager.SetIntersectionRoadToGreen(road.Junction, number, false);
        }
    }
}
