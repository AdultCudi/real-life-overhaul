using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using BAModAPI;
using BigAmbitions.Characters.Appearance;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The people the player knows (the partner, family, friends and dates, the roommate) in the game's detailed character while
    /// they are close, as the player's own figure is: the option "Detailed people you know", off until it is switched on. Three at
    /// most (<see cref="PersonDoubleRules.Most"/>); who it is comes through <see cref="CharacterBridges"/>, and each is drawn by a
    /// <see cref="PersonDouble"/> in the place of their light body.
    ///
    /// A copy or a dressing takes tens of milliseconds and cannot be cut finer, so nothing is ever built in play: one step a frame
    /// behind the loading screen and behind the game's black screens (a door, a journey, a night, the wedding), and what is not
    /// done there waits for the next. ScenePrewarm, the mod's own pacer for black screens, runs on the way out of a building
    /// only; these people are wanted on the way in. Somebody not ready is simply in their light body, as everybody was before.
    /// The engine's own work at a mesh's first draw is had there too: whoever has just been dressed stands before the camera for that
    /// one covered frame (<see cref="FirstDraws"/>), and nobody is drawn in detail in play whom no camera has drawn there.
    ///
    /// Cost, per frame: the option off, one flag. On with nobody out: the game's fade flag too, and three flags for each body made.
    /// Somebody out: the camera read once, a distance and a dot product each. Drawn: about forty bone rotations each. No
    /// allocation and no search. What they cost the engine and the graphics card, the test in Options says (PersonDoubles.Tests.cs).
    ///
    /// Nothing is saved and nothing sent. A fault switches this off alone for the session, with everybody in their own body at once.
    /// </summary>
    [DefaultExecutionOrder(10000)]   // after the game's own LateUpdate work on their bones, as the player's double
    public sealed partial class PersonDoubles : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("character", "PersonDoubles", typeof(PersonDoubles));   // its LateUpdate (Core/Guard)

        // Milliseconds of the load's hold (Core/LoadHold, two seconds for everybody's work together) the hair finish is waited for; then all of this is the first door's.
        private const double HairWaitMs = 500.0;

        public static IModLogger Logger;
        public static PersonDoubles Instance { get; private set; }

        private readonly PersonDouble[] _doubles = new PersonDouble[PersonDoubleRules.Most];
        private int _made;
        private AppearanceSetter _source;   // what they were copied from: pieces not worn yet still share its materials
        private bool _down;   // switched off for the session: a fault, or no character to copy
        private bool _held;   // everybody in their light body for a window of the cost test

        // The camera, read once a frame while somebody is out; the two distances only when its angle changes.
        private float _angle = -1f, _reachIn, _reachOut;

        // The work of a screen that hides it.
        private readonly List<KnownPerson> _people = new List<KnownPerson>(PersonDoubleRules.MostListed);
        private readonly int[] _bodies = new int[PersonDoubleRules.MostListed];
        private readonly int[] _given = new int[PersonDoubleRules.MostListed];
        private readonly bool[] _settled = new bool[PersonDoubleRules.MostListed];
        private readonly int[] _doubleBodies = new int[PersonDoubleRules.Most];
        private readonly SpreadWatch _spread = new SpreadWatch();
        private string _slowest;     // the slowest step of this screen, in words
        private bool _screen;        // a screen's work is open: its time runs, and its line is owed
        private bool _loading;       // it is the loading screen
        private int _inPlay;         // steps made while neither screen hid them: none, ever, or the line says FAIL

        // The first draws of this screen (FirstDraws).
        private bool _ahead;         // somebody stands before the camera, for this one covered frame
        private int _first;          // how many a camera has drawn there
        private int _tries;          // frames in a row in which no camera drew anybody who stood there
        private long _aheadSince, _firstWorst;   // since when they stand there, and the longest such frame (the game's own work in it too)

        // What has been said once this session (the rest with Developer diagnostics), and the frames of who is on the picture now.
        private bool _saidMade, _saidDressed, _saidPose, _saidLoading, _saidBlack, _saidDrawn;
        private long _workTicks, _workWorst;
        private int _workFrames, _mostDrawn;

        private void Awake()
        {
            Instance = this;
            if (Settings.CharacterHighDetailPeople)
            {
                LoadHold.Add("the detailed people", LoadStep, LoadOver);
            }
        }

        private void OnDestroy()
        {
            DestroyAll();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private static readonly int HotLateUpdate = HotSpots.Slot("Character: PersonDoubles.LateUpdate");
        private void LateUpdate()
        {
            using var hotSpot = HotSpots.Time(HotLateUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;   // (its feature was switched off after its faults: Core/Guard)
                DestroyAll();
                return;
            }
            try
            {
                OnLateUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnLateUpdate()
        {
            try
            {
                Tick();
            }
            catch (Exception e)
            {
                StandDown("an unexpected error", e);   // this alone: the player's own figure and the hair go on
            }
        }

        private void Tick()
        {
            bool on = Settings.CharacterHighDetailPeople && !_down;
            if (_made > 0)
            {
                if (_ahead)
                {
                    TakeBack();   // before this frame is drawn: the screen may have begun to clear
                }
                Follow(on);
            }
            else if (!on)
            {
                return;
            }
            if (_screen && _loading && UI.Load.LoadScene.isLoading)
            {
                FirstDraws();   // the loading screen's steps are LoadStep's, and it is over when its hold is (LoadOver)
                return;
            }
            if (!UI.UiFader.isFading)
            {
                if (_screen)
                {
                    ScreenOver();
                }
                return;
            }
            if (UI.Load.LoadScene.isLoading || !SceneFinds.Covered)
            {
                return;   // a fade shows the picture
            }
            if (on)
            {
                Covered();
                FirstDraws();
            }
            else
            {
                DestroyAll();
            }
        }

        // Everybody out drawn one way or the other, and everybody else put away. Nobody out: the flags in PersonDouble.Out.
        private void Follow(bool on)
        {
            bool timed = on && (!_saidDrawn || Meta.Dev.Verbose);
            long began = timed ? Stopwatch.GetTimestamp() : 0L;
            Vector3 eye = default, forward = default;
            bool looked = false;
            int drawn = 0;
            for (int i = 0; i < _made; i++)
            {
                PersonDouble person = _doubles[i];
                bool there = on && person.Out;
                if (there && !looked)
                {
                    looked = true;
                    on = there = Eye(out eye, out forward);
                }
                if (there)
                {
                    person.Follow(eye, forward, _reachIn, _reachOut, _held);
                    drawn += person.Drawn ? 1 : 0;
                }
                else
                {
                    person.PutAway();
                }
            }
            if (drawn > 0 && timed)
            {
                long spent = Stopwatch.GetTimestamp() - began;
                _workTicks += spent;
                _workWorst = spent > _workWorst ? spent : _workWorst;
                _workFrames++;
                _mostDrawn = drawn > _mostDrawn ? drawn : _mostDrawn;
            }
            else if (_workFrames > 0 && !looked)
            {
                SayDrawn();   // the last of them has gone
            }
        }

        // Where the picture is taken from; false without a camera.
        private bool Eye(out Vector3 eye, out Vector3 forward)
        {
            Camera camera = GameManager.GetMainCamera();
            if (camera == null)
            {
                eye = forward = default;
                return false;
            }
            Transform at = camera.transform;
            eye = at.position;
            forward = at.forward;
            float angle = camera.fieldOfView;
            if (angle != _angle)
            {
                _angle = angle;
                _reachIn = PersonDoubleRules.Reach(PersonDoubleRules.NearShare, angle);
                _reachOut = PersonDoubleRules.Reach(PersonDoubleRules.LeaveShare, angle);
            }
            return true;
        }

        // ---------------------------------------------------------------- behind a screen

        // A frame the game's black screen covers whole: one step at most. Who is known is asked on every such frame and not once, as
        // the wedding puts the partner and Mom out some frames after the screen has gone black.
        private void Covered()
        {
            if (!_screen)
            {
                ScreenBegins(false);
            }
            if (_made > 0 && _source == null)
            {
                DestroyAll();   // the character they were copied from has gone, and its materials with it
                return;
            }
            if (HairComing(false) || _spread.TotalMs >= PersonDoubleRules.MostBlackMs)
            {
                return;   // dressed before the hair finish is in, they would get it later, in play
            }
            _people.Clear();
            CharacterBridges.Known?.Invoke(_people);
            Step(PersonDoubleRules.MostBlackMs);
        }

        // True while the hair finish is still to come (CharacterQuality.HairSettled). Its component has a start of its own in the mod's load, so
        // behind the loading screen one that is not there may still come; at a door it will not, and nobody is kept waiting for it.
        private static bool HairComing(bool loading)
        {
            CharacterQuality quality = CharacterQuality.Instance;
            return quality == null ? loading : !quality.HairSettled;
        }

        // Behind the loading screen (Core/LoadHold): whoever the save says the player is likely to meet first, a step a frame. True when
        // there is nothing left to do here; what its time did not allow is done at the first door.
        private bool LoadStep()
        {
            try
            {
                if (FrameGuard.Off || !Settings.CharacterHighDetailPeople || _down)
                {
                    return true;   // (called by the hold, not by this component's own loop: its guard is asked here too)
                }
                if (_ahead)
                {
                    TakeBack();
                }
                if (!_screen)
                {
                    if (HairComing(true))
                    {
                        return LoadHold.Spent >= HairWaitMs;
                    }
                    ScreenBegins(true);
                    _people.Clear();
                    CharacterBridges.Known?.Invoke(_people);   // once: nobody's state changes while the save waits
                }
                return !Step(double.MaxValue) && !PersonDoubleRules.FirstDue(Undrawn(), _tries);
            }
            catch (Exception e)
            {
                StandDown("an unexpected error", e);
                return true;
            }
        }

        private void LoadOver(bool done)
        {
            if (_ahead)
            {
                TakeBack();
            }
            if (_screen)
            {
                ScreenOver();
            }
            _people.Clear();
        }

        private void ScreenBegins(bool loading)
        {
            _screen = true;
            _loading = loading;
            _slowest = null;
            _inPlay = _first = _tries = 0;
            _firstWorst = 0L;
            _spread.Begin();
        }

        // Whoever is dressed and has been drawn by no camera yet stands before the camera for this frame, which the screen covers whole: the
        // engine's work at a first draw is done now and not as they come near in play. At most one such frame for each dressing, and
        // PersonDoubleRules.MostTries in a row that show nobody; it is not counted in the quarter of a second, as the game's own loading is
        // in the same frame. Never with the interface hidden by the game's screenshot key: its black cover may be hidden with it.
        private void FirstDraws()
        {
            if (!PersonDoubleRules.FirstDue(Undrawn(), _tries) || !SceneFinds.Black || (!_loading && !ScreenshotController.uiIsVisible))
            {
                return;
            }
            if (!Eye(out Vector3 eye, out Vector3 forward))
            {
                _tries = PersonDoubleRules.Tries(_tries, 0);   // no camera at all counts as one that draws nobody: the loading screen waits for neither
                return;
            }
            _ahead = true;
            _aheadSince = Stopwatch.GetTimestamp();
            float away = PersonDoubleRules.Reach(PersonDoubleRules.FirstShare, _angle);
            for (int i = 0; i < _made; i++)
            {
                if (_doubles[i].Undrawn)
                {
                    _doubles[i].StandAhead(eye, forward, away);
                }
            }
        }

        // That frame is over: they are off the picture again whatever the screen does now, and whoever a camera has drawn may be drawn in play.
        private void TakeBack()
        {
            _ahead = false;
            int seen = 0;
            for (int i = 0; i < _made; i++)
            {
                seen += _doubles[i].StepBack() ? 1 : 0;
            }
            _tries = PersonDoubleRules.Tries(_tries, seen);
            if (seen > 0)
            {
                long spent = Stopwatch.GetTimestamp() - _aheadSince;
                _firstWorst = spent > _firstWorst ? spent : _firstWorst;
                _first += seen;
            }
        }

        // How many are dressed and have been drawn by no camera yet.
        private int Undrawn()
        {
            int undrawn = 0;
            for (int i = 0; i < _made; i++)
            {
                undrawn += _doubles[i].Undrawn ? 1 : 0;
            }
            return undrawn;
        }

        // One step for the first person on the list who needs one. True if it built something, so that the frame has had its work.
        private bool Step(double mostMs)
        {
            if (_people.Count == 0 || CharacterBridges.Ready == null)
            {
                return false;
            }
            long began = Stopwatch.GetTimestamp();
            Random.State dice = Random.state;   // a character rolls the engine's dice as it is made: the game's own sequence goes on as if nothing had been
            bool built;
            try
            {
                built = StepOne(mostMs, began);
            }
            finally
            {
                Random.state = dice;
            }
            if (built)
            {
                _inPlay += SceneFinds.Black ? 0 : 1;
                _spread.Frame(began);
            }
            return built;
        }

        private bool StepOne(double mostMs, long began)
        {
            while (_people.Count > 0)
            {
                Gather();
                PersonDoubleRules.Assign(_bodies, _people.Count, _doubleBodies, _made, _given);
                for (int i = 0; i < _people.Count; i++)
                {
                    _settled[i] = _given[i] >= 0 && _doubles[_given[i]].Settled(_people[i].Body);
                }
                switch (PersonDoubleRules.Next(_bodies, _people.Count, _given, _settled, _made, _spread.TotalMs, mostMs, out int who))
                {
                    case PersonStep.Ready:
                        if (ReadyOne(_people[who], who, began))
                        {
                            return true;
                        }
                        break;   // there already: the same frame goes on to what they need next
                    case PersonStep.Make:
                        MakeOne(began);
                        return true;
                    case PersonStep.Dress:
                        DressOne(_doubles[_given[who]], _people[who], began);
                        return true;
                    default:
                        return false;
                }
            }
            return false;
        }

        // The numbers of everybody's bodies. A body that is on the list twice, or gone, is taken off it.
        private void Gather()
        {
            for (int i = 0; i < _people.Count; i++)
            {
                CityPerson body = _people[i].Body;
                _bodies[i] = body != null && body.Valid ? body.Character.GetInstanceID() : 0;
                if (_bodies[i] == 0 ? body != null : Array.IndexOf(_bodies, _bodies[i], 0, i) >= 0)
                {
                    _people.RemoveAt(i--);
                }
            }
            for (int d = 0; d < _made; d++)
            {
                _doubleBodies[d] = _doubles[d].BodyId;
            }
        }

        // Their light body made and dressed on its shelf. False if it was there already, or cannot be had now: they are passed over.
        private bool ReadyOne(KnownPerson person, int at, long began)
        {
            bool built = CharacterBridges.Ready(person);
            if (person.Body == null)
            {
                _people.RemoveAt(at);
            }
            if (CharacterBridges.ReadyFailed)
            {
                CharacterBridges.ReadyFailed = false;
                _people.Clear();
                const string said = "a body could not be made ahead (see above); they are made when they are first put out, as before";
                if (_loading)
                {
                    Logger?.Warn("Detailed people: " + said + ". The first door tries once more.");
                }
                else
                {
                    StandDown(said, null);
                }
                return true;
            }
            if (built && _spread.Item((int)PersonStep.Ready, began))
            {
                _slowest = "the simple body of " + PersonDouble.Role(person.Cast);
            }
            return built;
        }

        // A detailed body, copied from the contact pictures' character: never from the uniform preview, which wears the mod's own hair work.
        private void MakeOne(long began)
        {
            AppearanceSetter source = CharacterTools.FindPortraitCharacter();
            if (!CharacterTools.IsCompleteHighSet(source, out string problem))
            {
                _people.Clear();
                if (!_loading)   // (behind the loading screen it may not be there yet)
                {
                    StandDown("the contact pictures' character cannot be copied (" + problem + ")", null);
                }
                return;
            }
            _doubles[_made] = PersonDouble.Make(source, transform);
            _source = source;
            _made++;
            if (_spread.Item((int)PersonStep.Make, began))
            {
                _slowest = "a detailed body copied";
            }
            if (Say(ref _saidMade))
            {
                Write("Detailed people check (made): body " + _made + " of " + PersonDoubleRules.Most + " at most, from the contact pictures' character, " + Ms(began) + Screen() + ".");
            }
        }

        private void DressOne(PersonDouble body, KnownPerson person, long began)
        {
            bool fits = body.Dress(person);
            string took = Ms(began);
            if (_spread.Item((int)PersonStep.Dress, began))
            {
                _slowest = PersonDouble.Role(person.Cast) + " dressed";
            }
            bool right = fits && PersonDoubleRules.DressedRight(body.Missing != null, body.Bones, PlayerDouble.MinMatchedBones, body.Renderers, body.Triangles);
            if (Say(ref _saidDressed) || !right)
            {
                Write("Detailed people check (dressed): " + PersonDouble.Role(person.Cast) + ", " + took + Screen() + "; " + body.Renderers + " renderers, " + body.Draws
                      + " draws (" + body.GlassDraws + " transparent), " + body.Triangles.ToString("N0", CultureInfo.InvariantCulture) + " triangles, " + body.Bones + " bones follow; "
                      + (body.Missing != null ? "missing: " + body.Missing : "nothing they wear is missing") + ": "
                      + (right ? "PASS" : "FAIL (" + (fits ? "more than one person may come to" : body.Why + "; they stay in the simple model in this look") + ")") + ".");
            }
            if (body.Gap >= 0f && (Say(ref _saidPose) || body.Gap > body.MostGap))
            {
                Write("Detailed people check (pose): largest joint offset " + body.Gap.ToString("F2", CultureInfo.InvariantCulture) + " m at '" + body.GapBone + "': "
                      + (body.Gap <= body.MostGap ? "PASS" : "FAIL (wanted under " + body.MostGap.ToString("F2", CultureInfo.InvariantCulture) + " m)") + ".");
            }
        }

        // ---------------------------------------------------------------- what is said

        // The first line of each kind in a session, and every one with Developer diagnostics.
        private static bool Say(ref bool said)
        {
            bool first = !said;
            said = true;
            return first || Meta.Dev.Verbose;
        }

        // A line Say let through, or a FAIL. Past the diagnostics switch: the logger alone drops an Info line while that is off, and then
        // no player's log would say what these people cost them or why one is not drawn.
        private static void Write(string line)
        {
            Meta.Dev.Always(Logger, line);
        }

        private static string Ms(long began)
        {
            return Span(Stopwatch.GetTimestamp() - began);
        }

        private static string Span(long ticks)
        {
            return (ticks * 1000.0 / Stopwatch.Frequency).ToString("F1", CultureInfo.InvariantCulture) + " ms";
        }

        private string Screen()
        {
            return _loading ? " behind the loading screen" : " behind the black screen";
        }

        // The screen is over. What was done behind it: a step a frame, inside the time one black screen may take, nothing in play, and everybody
        // dressed drawn once by the camera. (Whether it draws behind the loading screen is the game's affair: what it leaves is the first door's.)
        private void ScreenOver()
        {
            _screen = false;
            int unseen = _tries >= PersonDoubleRules.MostTries ? Undrawn() : 0;
            if (_spread.Items == 0 && _first == 0 && unseen == 0)
            {
                return;
            }
            bool over = !_loading && _spread.TotalMs > PersonDoubleRules.MostBlackMs, blind = !_loading && unseen > 0;
            bool say = _loading ? Say(ref _saidLoading) : Say(ref _saidBlack);
            if (say || over || blind || _inPlay > 0)
            {
                Write("Detailed people check (" + (_loading ? "loading" : "black") + " screen): " + _spread.Said(_slowest) + " with more than one step, and at most "
                      + PersonDoubleRules.MostBlackMs.ToString("F0", CultureInfo.InvariantCulture) + " ms behind one black screen; " + (_inPlay == 0 ? "none" : _inPlay.ToString())
                      + " in play; " + Drawings(unseen) + ": " + (_inPlay > 0 ? "FAIL" : over ? "FAIL, the door was black for longer than it may be"
                          : blind ? "FAIL, the camera draws nobody behind a black screen, so they stay in the simple model" : _spread.Verdict(true)) + ".");
            }
        }

        // The first draws of this screen, in words.
        private string Drawings(int unseen)
        {
            return _first + " drawn for the first time behind it" + (_first == 0 ? string.Empty : ", the longest such frame " + Span(_firstWorst) + " with the game's own work in it")
                   + (unseen == 0 ? string.Empty : ", " + unseen + " tried and drawn by no camera" + (_loading ? " (the first door tries again)" : string.Empty));
        }

        private void SayDrawn()
        {
            double average = _workTicks * 1000.0 / Stopwatch.Frequency / _workFrames, worst = _workWorst * 1000.0 / Stopwatch.Frequency;
            if (Say(ref _saidDrawn))
            {
                Write("Detailed people check (drawn): " + _mostDrawn + " of " + PersonDoubleRules.Most + " at most at once, our own work " + average.ToString("F3", CultureInfo.InvariantCulture)
                      + " ms a frame on average, " + worst.ToString("F3", CultureInfo.InvariantCulture) + " at worst, over " + _workFrames + " frames: "
                      + (average <= PersonDoubleRules.OwnBudgetMs ? "PASS" : "FAIL (wanted under " + PersonDoubleRules.OwnBudgetMs.ToString("F1", CultureInfo.InvariantCulture) + " ms)") + ".");
            }
            _workTicks = _workWorst = 0L;
            _workFrames = _mostDrawn = 0;
        }

        // ---------------------------------------------------------------- stopping

        // Off for the session: everybody is in their own body in this frame, and the copies go behind the next black screen.
        private void StandDown(string why, Exception error)
        {
            _down = true;
            _ahead = false;
            for (int i = 0; i < _made; i++)
            {
                try
                {
                    _doubles[i].LetGo();
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
            }
            Logger?.Warn("Detailed people: switched off for this session, " + why + ". Everybody is in the simple model.");
            if (error != null)
            {
                Logger?.Error(error);
            }
        }

        // Every copy gone, its person drawn in their own body first. Safe in any state.
        private void DestroyAll()
        {
            for (int i = 0; i < _made; i++)
            {
                try
                {
                    _doubles[i].Destroy();
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                _doubles[i] = null;
            }
            _made = 0;
            _source = null;
            _screen = _ahead = false;
            _people.Clear();
        }

        // ---------------------------------------------------------------- for the F9 report

        /// <summary>The option, how many bodies are made and drawn, and each person: whose it is, what it comes to, and why it is not drawn.</summary>
        public string Describe()
        {
            string text = (_down ? "SWITCHED OFF this session (see the log)" : Settings.CharacterHighDetailPeople ? "on" : "switched off in the options") + ", " + _made + " of "
                          + PersonDoubleRules.Most + " bodies made";
            if (Settings.CharacterHighDetailPeople && !_down && HairComing(false))
            {
                text += ", nobody is dressed until the hair finish is in";
            }
            if (_made == 0)
            {
                return text;
            }
            Camera camera = GameManager.GetMainCamera();
            Vector3 eye = camera != null ? camera.transform.position : Vector3.zero;
            int drawn = 0;
            for (int i = 0; i < _made; i++)
            {
                drawn += _doubles[i].Drawn ? 1 : 0;
            }
            text += ", " + drawn + " drawn, from " + _reachIn.ToString("F1", CultureInfo.InvariantCulture) + " m until " + _reachOut.ToString("F1", CultureInfo.InvariantCulture) + " m";
            for (int i = 0; i < _made; i++)
            {
                text += "\n    " + _doubles[i].Describe(eye);
            }
            return text;
        }
    }
}
