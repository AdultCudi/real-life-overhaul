using System;
using System.Collections.Generic;
using System.Diagnostics;
using BAModAPI;
using UnityEngine;

namespace RealLifeOverhaul.Signals
{
    /// <summary>
    /// The city's pedestrian signals at work. Each of the game's signal poles has two square faces that the game never lights;
    /// here they show a red hand or a green man, by the very lamp that the people who cross in front of them wait for and the
    /// police judge the player by (the cars' red: lit, people may walk). The game switches a junction's lamps a road at a time
    /// and tells the mod as it does (<see cref="PedSignalGame.Take"/>); the figures of that road turn in the same moment.
    /// Nothing is asked of the game in between and nothing is saved: the first state is read from the lamps themselves.
    ///
    /// COST. Per frame: nothing. A static class with no component, no Update, no coroutine and no place in another class's
    /// frame (EconomyCheck/SignalChecks.cs holds it to that). A light that changes, at the junctions near the player, every few
    /// seconds each: one look in a table and a count a road, and two references written for each figure whose light turned, four
    /// a road at most. Memory: two meshes, two materials and an object a figure.
    /// DRAWN (measured over the game's own city, Build 3682): 438 figures on 264 of its 314 standing poles, and some 450 more
    /// with Uptown's; but each goes with its pole's own levels of detail, so out to 70 or 77 m only, and what is in view at
    /// once is 1 on average, 4 or fewer in 95 views of 100, 13 at the very most. The mod's detailed models distance
    /// (Settings.LodReach) shortens that with the poles' own: 17 to 19 m at its least. A figure is two small draws of 24 or 26
    /// triangles, batched with the game's: 26 more at the most, no shadow.
    /// PUT UP: once a city behind the loading screen; where that could not be, or the option is switched on in play, at most a
    /// millisecond a frame (Core/DaySpread), the figures dark until all are there. Switched off, they are hidden and the game's
    /// junctions told to switch their own lamps alone, as without the mod.
    /// </summary>
    public static partial class PedSignals
    {
        private const double SliceMs = 1.0;   // of a frame in play that putting the figures up may take

        private enum Work { Posts, Roads, Crossings, Looks, Poles, Done, Never }

        internal static readonly FeatureGuard SignalGuard = Guard.For("crossing_signals", "PedSignals", typeof(PedSignals));
        private static readonly object Owner = new object();   // of its steps in the queue of work spread over frames
        private static readonly int HotChanged = HotSpots.Slot("Traffic: PedSignals.Changed");
        private static readonly int HotPutUp = HotSpots.Slot("Traffic: PedSignals, the figures put up in play");

        private static readonly List<SignalRoad> Roads = new List<SignalRoad>(512);
        private static readonly Dictionary<int, SignalRoad> ByLamp = new Dictionary<int, SignalRoad>(512);   // the roads with a figure, by each red lamp they have
        private static readonly Dictionary<int, int> Numbers = new Dictionary<int, int>();                   // every road's place in Roads, by lamp: while putting up
        private static readonly Dictionary<int, bool> Shapes = new Dictionary<int, bool>(4);                 // a pole's mesh: its faces are where they were measured

        // Made once and kept (RLO-PERF-008).
        private static readonly Action OnSettings = OptionChanged;
        private static readonly Func<bool> OnPiece = Piece, OnStep = Step;

        private static readonly List<int> Batched = new List<int>(4);   // posts whose mesh is an unreadable static batch: judged once the readable ones are
        private static bool _modelMeasured;                           // a readable pole of the city has its faces where they were measured

        private static SignalPicker _picker;
        private static Work _work;
        private static int _next;          // the lamp post to look at next
        private static int _made;          // figures put up
        private static long _ticks;        // the time it took
        private static bool _inPlay;       // some of it was done in play
        private static bool _waits;        // the street is not shown: it goes on behind the next door's dark screen
        private static bool _queued;       // handed to the loading screen's or the next door's work, and not yet called
        private static bool _listed;       // the game's crossings were there to go by
        private static bool _city;
        private static bool _standing;     // the figures are lit and the game tells of its lights
        private static bool _firstSaid;

        public static IModLogger Logger;

        private static bool Wanted => _city && Settings.CrossingSignals && !SignalGuard.Off;

        // ---------------------------------------------------------------- the city

        /// <summary>At each city's start, once every maker of streets has laid its own (Core/RealLifeOverhaulMod): the figures are put up in the game's late call.</summary>
        public static void CityStarts(IModLogger logger)
        {
            Logger = logger;
            if (GameContract.CrossingSignals.Off || SignalGuard.Off)
            {
                return;   // this game lacks what it stands on, or its faults have switched it off: the log has said so, and the faces stay as the game made them
            }
            CityEnds();
            _city = true;
            Settings.Changed += OnSettings;   // a preset, an import or a reset may switch the option
            _queued = true;
            ScenePrewarm.AddLate("traffic: the red hands and green men put on the city's signal poles", OnPiece);
        }

        /// <summary>The city goes: its junctions switch their own lamps again, and all that was made is let go.</summary>
        public static void CityEnds()
        {
            Settings.Changed -= OnSettings;
            if (!_city)
            {
                return;
            }
            _city = false;
            _queued = false;
            StandDown();
            LetGo();
            _work = Work.Posts;
            _firstSaid = false;
        }

        // Every figure, mesh and material, and what was read of the city.
        private static void LetGo()
        {
            PedSignalGame.Drop(Roads);
            Roads.Clear();
            ByLamp.Clear();
            Forget();
            _made = 0;
            _ticks = 0;
            _inPlay = false;
        }

        // What only the putting up needs.
        private static void Forget()
        {
            PedSignalGame.ForgetPosts();
            Numbers.Clear();
            Shapes.Clear();
            Batched.Clear();
            _modelMeasured = false;
            _picker = null;
            _next = 0;
        }

        /// <summary>
        /// The option, from its row, a preset, an import or a reset of the options: the figures go dark or light up at once. And
        /// as the mod goes on after its data in a save was reset, whose clean-up had put them out: lit again if the option is on.
        /// </summary>
        public static void OptionChanged()
        {
            if (!_city || GameContract.CrossingSignals.Off || SignalGuard.Off)
            {
                return;
            }
            try
            {
                if (!Settings.CrossingSignals)
                {
                    StandDown();
                }
                else if (_work == Work.Done)
                {
                    Stand();
                }
                else if (_work != Work.Never && !_queued)
                {
                    Spread();
                }
            }
            catch (Exception e)
            {
                Guard.Fail(SignalGuard, e);
            }
        }

        /// <summary>The options page's clean-up, and the end of it when its faults have switched it off: dark faces, the game's own lights.
        /// Back with <see cref="OptionChanged"/>, or in another city.</summary>
        public static void CleanUp()
        {
            if (_city && !GameContract.CrossingSignals.Off)
            {
                StandDown();
            }
        }

        // ---------------------------------------------------------------- putting the figures up

        // A piece of the loading screen's work, whole there. Behind a door's dark screen a slice a frame, until the one search that has
        // to be hidden is past; the rest goes on in the frames after, for the dark may be too short for it. True once there is no more to do here.
        private static bool Piece()
        {
            _queued = false;
            if (!Wanted)
            {
                return true;
            }
            bool loading = UI.Load.LoadScene.isLoading || ScenePrewarm.InLate;
            WorkSlice slice = loading ? WorkSlice.Whole : WorkSlice.Of(SliceMs, 1);
            if (Carry(ref slice, true))
            {
                _queued = _waits;
                return !_waits;   // waiting: tried again behind the next door
            }
            if (_work > Work.Crossings)
            {
                Spread();
                return true;
            }
            ScenePrewarm.NextFrame();
            _queued = true;
            return false;
        }

        private static void Spread()
        {
            if (!DaySpread.Shared.Has(Owner))
            {
                DaySpread.Shared.Add(Owner, "the red hands and green men put on the signal poles", OnStep, Time.frameCount, HotPutUp);
            }
        }

        // In play: a slice a frame. True once there is no more to do here.
        private static bool Step()
        {
            if (!Wanted)
            {
                return true;
            }
            WorkSlice slice = WorkSlice.Of(SliceMs, 1);
            if (!Carry(ref slice, false))
            {
                return false;
            }
            if (_waits && !_queued)
            {
                _queued = true;
                ScenePrewarm.Again("traffic: the red hands and green men put on the city's signal poles", OnPiece);
            }
            return true;
        }

        // Goes on as far as the slice goes. False while there is more to do now; true once all is up, or never will be, or waits
        // for the street to be shown. A step that throws is the guard's: a pole is passed over, and the fifth switches it off.
        private static bool Carry(ref WorkSlice slice, bool hidden)
        {
            _waits = false;
            _inPlay |= !hidden;
            while (_work < Work.Done && !_waits && slice.More())
            {
                long began = Stopwatch.GetTimestamp();
                try
                {
                    Do();
                }
                catch (Exception e)
                {
                    Guard.Fail(SignalGuard, e);
                    if (SignalGuard.Off)
                    {
                        _work = Work.Never;
                        Forget();
                    }
                }
                _ticks += Stopwatch.GetTimestamp() - began;
            }
            if (_waits)
            {
                _work = Work.Posts;   // all of it read afresh then
            }
            return _waits || _work >= Work.Done;
        }

        private static void Do()
        {
            switch (_work)
            {
                case Work.Posts:
                    Posts();
                    break;
                case Work.Roads:
                    ReadRoads();
                    break;
                case Work.Crossings:
                    ReadCrossings();
                    break;
                case Work.Looks:
                    if (PedSignalGame.MakeLooks())
                    {
                        _work = Work.Poles;
                    }
                    else
                    {
                        Never("no car lamp of the city's has a material that glows, which the figures' own are copied from", true);
                    }
                    break;
                case Work.Poles:
                    if (_next < PedSignalGame.PostCount)
                    {
                        Dress(_next++);
                    }
                    else
                    {
                        DressBatched();
                        Finish();
                    }
                    break;
            }
        }

        private static void Posts()
        {
            int posts = PedSignalGame.ReadPosts();
            if (posts < 0)
            {
                Never("this game keeps its list of street lamps elsewhere", true);
                return;
            }
            _waits = posts == 0;   // none is shown: the player is indoors
            _next = 0;
            _work = Work.Roads;
        }

        private static void ReadRoads()
        {
            if (!PedSignalGame.Up)
            {
                _waits = true;
                return;
            }
            _picker = new SignalPicker(PedSignalGame.Walkable) { Lanes = PedSignalGame.ReadRoads(Roads, Numbers) };
            Batched.Clear();
            _modelMeasured = false;
            _work = Work.Crossings;
            if (Roads.Count == 0)
            {
                Never("this city has no junction with lights", false);
            }
        }

        private static void ReadCrossings()
        {
            if (RealLifeOverhaul.Crossings.Count == 0 && !SceneFinds.Hidden)
            {
                _waits = true;   // they are listed at the load; where they were not, the search for them belongs behind a dark screen
                return;
            }
            _listed = RealLifeOverhaul.Crossings.Ensure();   // without them the walkways over the lanes do alone
            PedSignalGame.ReadCrossings(_picker.Crossings, Numbers);
            _work = Work.Looks;
        }

        // One lamp post: if it is a signal pole, a figure on each of its two faces that people cross in front of.
        private static void Dress(int post)
        {
            if (!PedSignalGame.Pole(post, out LODGroup pole, out Mesh mesh))
            {
                return;
            }
            _picker.Count.Poles++;
            int shape = mesh.GetInstanceID();
            if (!Shapes.TryGetValue(shape, out bool measured))
            {
                measured = PedSignalGame.FacesFound(mesh);   // once a mesh: the city's poles share one
                Shapes.Add(shape, measured);
                _modelMeasured |= measured;
            }
            if (!measured)
            {
                if (!mesh.isReadable && PedSignalRules.IsStaticBatch(mesh.name))
                {
                    Batched.Add(post);   // the engine merged this pole's mesh into a scene's batch: judged by the readable poles, once all are read
                    return;
                }
                _picker.Count.Odd++;
                return;
            }
            PutOn(pole);
        }

        // The poles whose mesh is a static batch (three of the game's): the same pole as the readable ones, so dressed when those were found as measured.
        private static void DressBatched()
        {
            for (int i = 0; i < Batched.Count; i++)
            {
                if (PedSignalGame.Pole(Batched[i], out LODGroup pole, out Mesh mesh) && PedSignalRules.TakenAsMeasured(mesh.name, mesh.isReadable, _modelMeasured))
                {
                    PutOn(pole);
                }
                else
                {
                    _picker.Count.Odd++;
                }
            }
            Batched.Clear();
        }

        // A figure on each face of a pole whose faces are where they were measured, for the road its people cross.
        private static void PutOn(LODGroup pole)
        {
            SignalRoad upper = RoadOf(pole, true), lower = RoadOf(pole, false);
            int put = PedSignalGame.PutUp(pole, upper, lower);
            _made += put;
            _picker.Count.Dressed += put > 0 ? 1 : 0;
        }

        private static SignalRoad RoadOf(LODGroup pole, bool upper)
        {
            int road = _picker.Pick(PedSignalGame.Face(pole, upper));
            return road == PedSignalRules.NoRoad ? null : Roads[road];
        }

        private static void Finish()
        {
            SignalCount count = _picker.Count;
            foreach (KeyValuePair<int, int> lamp in Numbers)
            {
                if (Roads[lamp.Value].Renderers.Count > 0)
                {
                    ByLamp[lamp.Key] = Roads[lamp.Value];
                }
            }
            if (Meta.Dev.Verbose)
            {
                Logger?.Info(PedSignalRules.CheckLine(count, _made, _listed));
            }
            if (_made == 0)
            {
                Never(count.Odd > 0 ? "the game's signal pole has another shape than the one the figures were made for (" + count.Odd + " of " + count.Poles + " poles)"
                                    : count.Poles + " signal poles, and none with people crossing in front of it", count.Odd > 0);
                return;
            }
            Logger?.Info(PedSignalRules.Line(count, _ticks * 1000.0 / Stopwatch.Frequency, !_inPlay));
            Forget();
            _work = Work.Done;
            if (Wanted)
            {
                Stand();
            }
        }

        // No figure in this city: said once, and the faces stay as the game made them.
        private static void Never(string why, bool trouble)
        {
            string line = "Signals: the pedestrian signals stay dark in this city: " + why + ".";
            if (trouble)
            {
                Logger?.Warn(line);
            }
            else
            {
                Logger?.Info(line);
            }
            LetGo();
            _work = Work.Never;
        }

        // ---------------------------------------------------------------- at work

        // Every figure as its lamp is now, lit, and the game's word of each change from here on.
        private static void Stand()
        {
            if (_standing || !PedSignalGame.Up)
            {
                return;   // without the game's traffic there is nobody to be told by
            }
            for (int i = 0; i < Roads.Count; i++)
            {
                SignalRoad road = Roads[i];
                if (road.Renderers.Count > 0 && road.Red != null)
                {
                    PedSignalGame.Show(road, PedSignalRules.Walk(road.Red.activeSelf));
                    PedSignalGame.Light(road, true);
                }
            }
            PedSignalGame.Take();
            _standing = true;
        }

        // Dark faces, and the game's junctions with their own switching alone.
        private static void StandDown()
        {
            DaySpread.Shared.Drop(Owner);
            if (!_standing)
            {
                return;
            }
            _standing = false;
            for (int i = 0; i < Roads.Count; i++)
            {
                PedSignalGame.Light(Roads[i], false);
            }
            PedSignalGame.GiveBack();
        }

        /// <summary>
        /// From the game, as it has just switched a road's lamps (<see cref="PedSignalGame"/> wraps it): the figures of the road
        /// turn with them. Called for every road of a junction whenever one of them changes, so most calls end at the comparison.
        /// </summary>
        internal static void Changed(List<GameObject> red)
        {
            if (!_standing || red == null)
            {
                return;
            }
            using var hotSpot = HotSpots.Time(HotChanged);
            for (int i = 0; i < red.Count; i++)
            {
                GameObject lamp = red[i];
                if (lamp == null)
                {
                    continue;
                }
                if (ByLamp.TryGetValue(lamp.GetInstanceID(), out SignalRoad road))
                {
                    road.Told++;
                    bool walk = PedSignalRules.Walk(lamp.activeSelf);
                    if (walk != road.Walk)
                    {
                        PedSignalGame.Show(road, walk);
                        if (!_firstSaid)
                        {
                            _firstSaid = true;
                            SayFirst(road);
                        }
                    }
                }
                return;   // a road's lamps are switched together: the first speaks for all
            }
        }

        // Once a city, with Developer diagnostics on: the game's word came, and the figures show what the lamps do.
        private static void SayFirst(SignalRoad road)
        {
            if (!Meta.Dev.Verbose)
            {
                return;
            }
            int agree = 0;
            for (int i = 0; i < road.Renderers.Count; i++)
            {
                agree += PedSignalGame.Agrees(road, i) ? 1 : 0;
            }
            Logger?.Info(PedSignalRules.TurnedLine(road.Junction, road.Number, road.Roads, road.Walk, agree, road.Renderers.Count));
        }
    }
}
