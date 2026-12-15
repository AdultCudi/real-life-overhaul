using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BAModAPI;
using RealLifeOverhaul;
using UnityEngine;

[assembly: RegisterModClass(typeof(CharacterQualityCity))]
[assembly: RegisterModClass(typeof(CharacterQualityIntro))]

namespace RealLifeOverhaul
{
    /// <summary>City: the high-detail player, plus hair, textures and lighting for the shop preview character.</summary>
    [ModEntryOnCityLoad]
    public class CharacterQualityCity : IModBigAmbitions
    {
        private const string RootName = "RealLifeOverhaul Character";
        private static string _running;   // the id of the copy that made the root
        private GameObject _root;

        public string[] RelativeAssetBundlePaths => Array.Empty<string>();

        public Task OnLoadAsync(ModContext context)
        {
            if (_running != context.ModId && GameObject.Find(RootName) != null)
            {
                return Task.CompletedTask;   // a second copy of the mod is switched on: the first one's character work stands (Core/RealLifeOverhaulMod says so in the log)
            }
            CharacterQuality.Logger = context.Logger;
            HairLook.Logger = context.Logger;
            PlayerDouble.Logger = context.Logger;
            ModAssets.Logger = context.Logger;
            ModLooks.Logger = context.Logger;
            CharacterCatalogue.Logger = context.Logger;
            ModAssets.Begin(context);

            _running = context.ModId;
            _root = new GameObject(RootName);
            _root.AddComponent<CharacterQuality>();   // first: the double hands its character to it
            _root.AddComponent<PlayerDouble>();
            return Task.CompletedTask;
        }

        public Task OnUnloadAsync()
        {
            if (_root != null)
            {
                _root.name = RootName + " (closing)";   // gone at the end of the frame: a city loaded before then must not take it for a second copy
                UnityEngine.Object.Destroy(_root);
                _root = null;
                _running = null;
            }
            return Task.CompletedTask;
        }
    }

    /// <summary>Character creation: hair, textures and lighting for the character being made.</summary>
    [ModEntryOnIntroLoad]
    public class CharacterQualityIntro : IModBigAmbitions
    {
        private GameObject _root;

        public string[] RelativeAssetBundlePaths => Array.Empty<string>();

        public Task OnLoadAsync(ModContext context)
        {
            CharacterQuality.Logger = context.Logger;
            HairLook.Logger = context.Logger;
            ModAssets.Logger = context.Logger;
            ModLooks.Logger = context.Logger;
            CharacterCatalogue.Logger = context.Logger;
            ModAssets.Begin(context);
            CharacterCatalogue.BeginCreator();   // a new character: no look of any other game

            _root = new GameObject("RealLifeOverhaul Character (creation)");
            // The entry can run before the creation scene is the active one; this keeps the object out of a scene that is about to go.
            UnityEngine.Object.DontDestroyOnLoad(_root);
            _root.AddComponent<CharacterQuality>().CreationScene = true;
            return Task.CompletedTask;
        }

        public Task OnUnloadAsync()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
            CharacterCatalogue.LeaveCreator();   // the picks are in the new game's data; nobody else gets them
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Looks after the detailed characters on show: fuller hair (<see cref="HairLook"/>), the mod's
    /// own hair, beards and clothes (<see cref="ModLooks"/>), sharper textures and, for the screens
    /// that present one character, better lighting (<see cref="CharacterLighting"/>).
    ///
    /// All of the work is done when a character's look changes (the game announces that, and the
    /// handler runs inside that announcement) or when an option is switched. The Update here only
    /// compares a few options with what was last applied and, for the first seconds of a scene,
    /// looks for the characters on a half-second timer.
    /// </summary>
    public class CharacterQuality : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("character", "CharacterQuality", typeof(CharacterQuality));   // its Update, LateUpdate and FixedUpdate (Core/Guard)

        private const float SearchSeconds = 0.5f;
        private const int CreationSearchAttempts = 60;   // each one walks the (small) creation scene
        private const int CitySearchAttempts = 600;      // each one is a single lookup; the city can take minutes to load
        private const float HazeSeconds = 5f;           // while the lamps' haze is off, the lamps are looked through this often for new ones
        private const float OthersSeconds = 5f;          // Going Public's other players are looked through this often for strand hair (in play)
        private const int OthersLogged = 6;              // a line for each of the first few found in a scene, then one more
        private const string DrawnSearch = "character: the drawn strand hair looked for (the scene's skinned meshes, from the engine's own list of them, behind the black screen)";
        private const string WholeSearch = "character: everyone in the game's strand hair being looked for (a search of the whole scene, behind the black screen)";

        private sealed class Managed
        {
            public AppearanceSetter Character;
            public Action Handler;
            public bool SharedPreview;   // the shop preview also shows employees; the player's looks go on it only while it shows the player
            public bool Other;           // not a character on show: the hair finish only (FindOthers)
        }

        public static IModLogger Logger;
        public static CharacterQuality Instance { get; private set; }

        /// <summary>Set by the character-creation entry; otherwise this is the city.</summary>
        public bool CreationScene;

        private readonly List<Managed> _characters = new List<Managed>(3);
        // Everyone else drawn here in the game's strand hair (another player's character in a Going Public session, the people the
        // player knows in detail (PersonDoubles), or anyone the game builds from the detailed set): the hair finish only, on the
        // materials of this machine's renderers.
        private readonly List<Managed> _others = new List<Managed>(4);
        // The whole scene, only on a frame the loading screen or the game's black screen at full strength covers (Core/SearchPace, SceneFinds.Black).
        private readonly SearchPace _othersPace = new SearchPace();
        private Action<Address> _onArrived, _arrivedSeen;              // the game's "entered, and settled" call, through the guard: made once, kept on (Core/EventHold)
        private readonly List<Transform> _remotes = new List<Transform>(4);
        private readonly List<AppearanceSetter> _remoteLooks = new List<AppearanceSetter>(4);
        // Whose each drawn renderer of strand hair is, learned from the whole search; the renderers only it can place (HairWearers).
        private readonly HairWearers<AppearanceSetter> _wearers = new HairWearers<AppearanceSetter>(HairLook.Wears);
        private readonly List<SkinnedMeshRenderer> _unplaced = new List<SkinnedMeshRenderer>(4);
        private int _othersFound;
        private float _nextOthers;
        private CharacterLighting _lighting;
        private GridLooks _creatorLooks;
        private bool _hairOn;
        private bool _hazeOn = true;   // what the lamps' haze was last made to match; the lamps start as the game has them
        private float _nextHaze;
        private bool _hairSuspended;
        private bool _hairFailed;
        private bool _skinOn;
        private bool _skinFailed;
        private bool _stopped;
        private bool _looksOn;
        private bool _looksReady;
        private int _looksVersion = -1;
        private int _searchesLeft;
        private float _nextSearch;

        public int ManagedCharacters => _characters.Count;
        internal CharacterLighting Lighting => _lighting;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _searchesLeft = CreationScene ? CreationSearchAttempts : CitySearchAttempts;
            SkinLook.Logger = Logger;
            if (!CreationScene)
            {
                _onArrived = Guard.Wrap<Address>(Arrived);   // (a fault here never reaches the game's own handlers: Core/Guard)
                HoldArrival();
            }
        }

        private void OnDestroy()
        {
            if (_onArrived != null)
            {
                GlobalEvents.onEnterBuildingDelayed -= _onArrived;
            }
            Stop();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private static readonly int HotUpdate = HotSpots.Slot("Character: CharacterQuality.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;   // (its feature was switched off after its faults: Core/Guard)
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (System.Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            try
            {
                if (_searchesLeft > 0 && Time.unscaledTime >= _nextSearch)
                {
                    _nextSearch = Time.unscaledTime + SearchSeconds;
                    _searchesLeft--;
                    if (Search())
                    {
                        _searchesLeft = 0;
                    }
                    else if (_searchesLeft == 0)
                    {
                        Logger?.Warn("Character quality: no character on show was found in this scene; hair and lighting are left as the game has them.");
                    }
                }

                // The finish waits for the bundle (its strand maps); if the bundle fails it goes ahead without them.
                // (HairTests.FinishOff: the test entry that switches it off for a look at the game's own hair.)
                bool hair = Settings.CharacterHair && !HairTests.FinishOff && !_hairFailed && ModAssets.Settled;
                if (hair != _hairOn)
                {
                    _hairOn = hair;
                    if (hair)
                    {
                        ApplyHairToAll();
                    }
                    else
                    {
                        HairLook.RestoreAll();
                    }
                }

                // The street lamps' haze: hidden or shown once when its option changes, and, while it is hidden, looked at again
                // every few seconds for lamps that have arrived (the city streams its streets in).
                if (Settings.LampHaze != _hazeOn)
                {
                    _hazeOn = Settings.LampHaze;
                    LampHaze.Apply(_hazeOn);
                }
                else if (!_hazeOn && !CreationScene && Time.unscaledTime >= _nextHaze)
                {
                    _nextHaze = Time.unscaledTime + HazeSeconds;
                    LampHaze.Tick();
                }

                // The skin finish needs nothing from the bundle: on and off with its option.
                bool skin = Settings.CharacterSkin && !_skinFailed;
                if (skin != _skinOn)
                {
                    _skinOn = skin;
                    ApplySkinToAll();
                }

                // The player's picks of the mod's own looks: applied when one changes, and once the assets have loaded.
                if (Settings.CharacterNewLooks != _looksOn || ModAssets.Ready != _looksReady || CharacterCatalogue.Version != _looksVersion)
                {
                    _looksOn = Settings.CharacterNewLooks;
                    _looksReady = ModAssets.Ready;
                    _looksVersion = CharacterCatalogue.Version;
                    ApplyLooksToAll();
                    _looksVersion = CharacterCatalogue.Version;   // applying may itself take a look off (the game's piece under it changed)
                    _creatorLooks?.Refresh();
                }

                if (!CreationScene && _hairOn && !_hairSuspended && !_stopped)
                {
                    // The whole scene only on a frame the screen shows black (never in the game's fades, whose picture
                    // would stop, nor on a plain pause, whose menu would show the search as a hitch); in play, Going
                    // Public's other players alone.
                    if (_othersPace.Due(SceneFinds.Dark, SceneFinds.Black, Time.unscaledTime))
                    {
                        FindOthers();
                    }
                    else if (Time.unscaledTime >= _nextOthers)
                    {
                        _nextOthers = Time.unscaledTime + OthersSeconds;
                        HoldArrival();
                        FindRemoteOthers();
                    }
                }

                if (_lighting != null && Settings.CharacterLighting != _lighting.Applied)
                {
                    if (Settings.CharacterLighting)
                    {
                        _lighting.Apply();
                    }
                    else
                    {
                        _lighting.Restore();
                    }
                }
            }
            catch (Exception e)
            {
                // Put everything back and stop, rather than fault again next frame.
                Logger?.Error(e);
                Stop();
                enabled = false;
            }
        }

        // ---------------------------------------------------------------- finding the characters on show

        private bool Search()
        {
            return CreationScene ? SearchCreation() : SearchCity();
        }

        private bool SearchCreation()
        {
            // The game's creator says which character it edits; without it, the detailed one in the scene.
            var customizer = FindObjectOfType<Intro.IntroCharacterCustomizer>();
            AppearanceSetter shown = customizer != null && CharacterTools.IsHighDetail(customizer.appearanceSetter) ? customizer.appearanceSetter : null;
            if (shown == null)
            {
                foreach (AppearanceSetter candidate in FindObjectsOfType<AppearanceSetter>())
                {
                    if (CharacterTools.IsHighDetail(candidate))
                    {
                        shown = candidate;
                        break;
                    }
                }
            }
            if (shown == null)
            {
                return false;
            }
            Camera camera = Camera.main;
            _lighting = new CharacterLighting("character creation", FindObjectsOfType<Light>(), shown.transform,
                camera != null ? camera.transform : null, transform, Logger);
            CharacterCatalogue.SetCreator(shown);   // before it is looked after: its pieces are what the picks are made over
            Manage(shown);
            _creatorLooks = GridLooks.Attach(customizer, shown, Logger, GridMode.Creator);   // the mod's starter garments in the game's own grids
            return true;
        }

        private bool SearchCity()
        {
            EmployeeUniformPreview preview = CharacterTools.FindPreview();
            if (preview == null)
            {
                return false;   // the game is still loading
            }
            AppearanceSetter shown = preview.appearanceSetter;
            if (shown == null)
            {
                Logger?.Warn("Character quality: the shop preview has no character; its hair and lighting are left alone.");
                return true;
            }

            // The preview's lights sit under an object the game switches on and off with the screen.
            var setUp = CharacterTools.ReadField<GameObject>(preview, GameContract.PreviewSetUp);   // (resolved once: Core/GameContract)
            var camera = CharacterTools.ReadField<Camera>(preview, GameContract.PreviewCamera);
            Transform parent = setUp != null ? setUp.transform : null;
            Light[] lights = setUp != null ? setUp.GetComponentsInChildren<Light>(true) : Array.Empty<Light>();
            if (parent == null || lights.Length == 0)
            {
                Logger?.Info("Character quality: the shop preview's lights were not found; its lighting is left alone.");
            }
            else
            {
                _lighting = new CharacterLighting("shop preview", lights, shown.transform, camera != null ? camera.transform : null, parent, Logger);
            }

            if (CharacterTools.IsHighDetail(shown))
            {
                Manage(shown, true);
            }
            else
            {
                Logger?.Info("Character quality: the shop preview character is not the detailed set; its hair is left alone.");
            }
            return true;
        }

        // ---------------------------------------------------------------- everyone else in strand hair

        // Any character drawn in the game's strand hair that is not one on show gets the hair finish too, and from then on
        // again on each change of its look (the game announces it). Only the materials on this machine's renderers are
        // swapped: the character's appearance data (what a save keeps and what Going Public sends to the other players) is
        // neither read for this nor written.
        //
        // Where they are found: every character of the scene, on a frame the game's black screen covers at full strength or
        // the loading screen is up (Core/SearchPace: at most twice in one; at a door, in the frame after the game says the
        // building is in, four frames before its fade back in; never in a fade, whose picture would stop, nor on a plain
        // pause, whose menu would show each search as a hitch); and in play, every five seconds, the other players' figures
        // of a Going Public session from that mod's own list (Core/GoingPublic.RemotePlayers): in a game played alone the
        // search found nobody in the street. The finish itself only on a change of look.
        //
        // How they are found: from the drawn hair to its wearer. Skinned meshes are a kind of the engine's own, found from
        // its list of that kind (a few hundred drawn in the city, well under a millisecond); the game's characters are a
        // kind of its scripts, which the engine finds only by going through every object in memory, 80 to 120 ms in the
        // city, a frame that can spill past the black screen. A character in strand hair wears a drawn renderer of it
        // (WearsStrandHair asks just that of each of its pieces), so every such renderer is asked who wears it
        // (HairWearers): the same characters as the search of every character finds. A renderer that neither its nearest
        // character nor what was learned can place sends the search of every character, once.
        private void FindOthers()
        {
            PruneOthers();
            SkinnedMeshRenderer[] drawn = SceneFinds.All<SkinnedMeshRenderer>(DrawnSearch);
            _unplaced.Clear();
            for (int i = 0; i < drawn.Length; i++)
            {
                AppearanceSetter wearer = DrawnWearer(drawn[i], out bool unplaced);
                if (unplaced)
                {
                    _unplaced.Add(drawn[i]);
                }
                else
                {
                    Other(wearer);
                }
            }
            if (_unplaced.Count > 0)
            {
                FindOthersEverywhere();
            }
            _unplaced.Clear();
        }

        // Who wears this skinned mesh, if it is drawn in strand hair: null when it is not, when nobody does, or when only
        // the search of every character can say (unplaced). A wearer whose object is switched off is none: the search of
        // every character never returned one.
        private AppearanceSetter DrawnWearer(SkinnedMeshRenderer renderer, out bool unplaced)
        {
            unplaced = false;
            if (!HairLook.DrawsStrandHair(renderer))
            {
                return null;
            }
            AppearanceSetter wearer = _wearers.Wearer(renderer.GetInstanceID(), renderer.GetComponentInParent<AppearanceSetter>(true), out unplaced);
            return wearer != null && wearer.gameObject.activeInHierarchy ? wearer : null;
        }

        // The search of every character, for the renderers nothing else could place:
        // everyone switched on is looked at as then, and each of those renderers learns its wearer, or that it has none
        // (switched-off characters are asked too, so that one switched on later is still known as the wearer).
        private void FindOthersEverywhere()
        {
            AppearanceSetter[] all = SceneFinds.All<AppearanceSetter>(WholeSearch, FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.activeInHierarchy)   // what the search without switched-off objects returned
                {
                    Other(all[i]);
                }
            }
            int placed = 0;
            for (int u = 0; u < _unplaced.Count; u++)
            {
                int id = _unplaced[u].GetInstanceID();
                AppearanceSetter wearer = null;
                for (int i = 0; i < all.Length && wearer == null; i++)
                {
                    wearer = HairLook.Wears(all[i], id) ? all[i] : null;
                }
                placed += wearer != null ? 1 : 0;
                _wearers.Learn(id, wearer);
            }
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Hair search check: " + _unplaced.Count + " drawn renderer(s) of strand hair new to the search ('" + _unplaced[0].name
                             + "' the first), so every character was searched for once, as before: " + placed + " placed with a wearer, "
                             + (_unplaced.Count - placed) + " worn by nobody; " + _wearers.Count + " known now. PASS.");
            }
        }

        /// <summary>
        /// For the side-by-side test (Options > Tests): every character the search behind the black screen finds in drawn
        /// strand hair, the ones on show too, put into <paramref name="found"/> once each; returns how many drawn renderers
        /// it could not place without the search of every character. Changes nothing but what <see cref="HairWearers{T}"/> forgets.
        /// </summary>
        internal int DrawnWearers(List<AppearanceSetter> found)
        {
            SkinnedMeshRenderer[] drawn = SceneFinds.All<SkinnedMeshRenderer>(DrawnSearch);
            int unplaced = 0;
            for (int i = 0; i < drawn.Length; i++)
            {
                AppearanceSetter wearer = DrawnWearer(drawn[i], out bool unknown);
                unplaced += unknown ? 1 : 0;
                if (wearer != null && !found.Contains(wearer))
                {
                    found.Add(wearer);
                }
            }
            return unplaced;
        }

        // The game's "entered, and settled" call (BuildingManager.DelayedEnterBuildingActions): the building and everyone
        // the game puts in it are there, and its black screen stays up four frames more before it fades back in. Kept on
        // the event (the game empties its events on a load) every five seconds, one reference comparison.
        private void HoldArrival()
        {
            if (_onArrived != null)
            {
                EventHold.Keep(ref GlobalEvents.onEnterBuildingDelayed, _onArrived, ref _arrivedSeen);
            }
        }

        private void Arrived(Address _)
        {
            _othersPace.Arrived();   // the search, on the next frame the screen is black: the one that finds who is in the building
        }

        // In play: the other players of a Going Public session, from that mod's list. Nothing outside a session.
        private void FindRemoteOthers()
        {
            if (!GoingPublic.InSession)
            {
                return;
            }
            PruneOthers();
            _remotes.Clear();
            GoingPublic.RemotePlayers(_remotes);
            for (int r = 0; r < _remotes.Count; r++)
            {
                if (_remotes[r] == null)
                {
                    continue;
                }
                _remotes[r].GetComponentsInChildren(true, _remoteLooks);   // (a figure is a few dozen objects)
                for (int i = 0; i < _remoteLooks.Count; i++)
                {
                    Other(_remoteLooks[i]);
                }
                _remoteLooks.Clear();
            }
            _remotes.Clear();
        }

        private void PruneOthers()
        {
            bool gone = false;
            for (int i = _others.Count - 1; i >= 0; i--)
            {
                if (_others[i].Character == null)
                {
                    _others.RemoveAt(i);   // gone with its scene or its session
                    gone = true;
                }
            }
            if (gone)
            {
                HairLook.Prune();   // and the finished materials of its hair, which nothing else frees
            }
        }

        /// <summary>
        /// One character found, or made (PersonDouble): its hair is looked after from now on, at every change of look, if it wears the
        /// game's strand hair and is not known yet. It has to be drawn as this is called: hair kept off the picture is not seen.
        /// With the finish switched off a made one is noted all the same: it gets the finish with everybody else, once that is on.
        /// </summary>
        internal void Other(AppearanceSetter character)
        {
            if (character == null || _stopped || Known(character) || !HairLook.WearsStrandHair(character))
            {
                return;
            }
            var other = new Managed { Character = character, Other = true };
            other.Handler = () => RefreshOther(other);
            character.visualsUpdated += other.Handler;
            _others.Add(other);
            _othersFound += _hairOn ? 1 : 0;
            if (_hairOn && _othersFound <= OthersLogged)
            {
                bool session = GoingPublic.Role == GoingPublicRole.Host || GoingPublic.Role == GoingPublicRole.Guest;
                Logger?.Info("Hair: the finish is on '" + character.name + "' too (drawn here in the game's strand hair"
                             + (session ? ", in a Going Public session" : "") + "; only this machine's materials change, nothing of its look is saved or sent).");
            }
            else if (_hairOn && _othersFound == OthersLogged + 1)
            {
                Logger?.Info("Hair: more characters in strand hair get the finish; the F9 report counts them.");
            }
            HairLook.Prune();
            RefreshOther(other);
        }

        /// <summary>A made one (<see cref="Other"/>) is about to be destroyed: looked after no longer, and the finished materials of its hair go with it.</summary>
        internal void OtherGone(AppearanceSetter character)
        {
            for (int i = _others.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_others[i].Character, character))
                {
                    if (character != null)
                    {
                        character.visualsUpdated -= _others[i].Handler;
                    }
                    _others.RemoveAt(i);
                }
            }
            HairLook.Forget(character);
        }

        private bool Known(AppearanceSetter character)
        {
            for (int i = 0; i < _characters.Count; i++)
            {
                if (_characters[i].Character == character)
                {
                    return true;
                }
            }
            for (int i = 0; i < _others.Count; i++)
            {
                if (_others[i].Character == character)
                {
                    return true;
                }
            }
            return false;
        }

        private static readonly int HotRefreshOther = HotSpots.Slot("Character: CharacterQuality.RefreshOther");
        // Runs inside the game's own appearance update, so nothing may escape from it.
        private void RefreshOther(Managed other)
        {
            using var hotSpot = HotSpots.Time(HotRefreshOther);
            try
            {
                if (other.Character != null && _hairOn && !_hairSuspended && !_stopped)
                {
                    SayHair(other.Character, HairLook.Apply(other.Character));
                }
            }
            catch (Exception e)
            {
                DisableHair(e);
            }
        }

        /// <summary>How many characters other than the ones on show the hair finish looks after, for the F9 report.</summary>
        public int OtherCharacters => _others.Count;

        /// <summary>
        /// True once the hair finish is in, or is not coming (its option or its test, its own fault, or this having stopped or been switched
        /// off by its guard): a character dressed before that would get it later, in play.
        /// </summary>
        internal bool HairSettled => _hairOn || _stopped || !enabled || !Settings.CharacterHair || HairTests.FinishOff || _hairFailed;

        // ---------------------------------------------------------------- characters

        /// <summary>Hair and textures for this character, now and whenever the game changes its look.</summary>
        public void Manage(AppearanceSetter character, bool sharedPreview = false)
        {
            if (character == null || _stopped)
            {
                return;
            }
            for (int i = 0; i < _characters.Count; i++)
            {
                if (_characters[i].Character == character)
                {
                    return;
                }
            }
            HairLook.Prune();
            SkinLook.Prune();
            var managed = new Managed { Character = character, SharedPreview = sharedPreview };
            managed.Handler = () => Refresh(managed);
            character.visualsUpdated += managed.Handler;
            _characters.Add(managed);
            Refresh(managed);
        }

        public void Forget(AppearanceSetter character)
        {
            for (int i = _characters.Count - 1; i >= 0; i--)
            {
                if (_characters[i].Character == character)
                {
                    if (character != null)
                    {
                        character.visualsUpdated -= _characters[i].Handler;
                    }
                    _characters.RemoveAt(i);
                }
            }
            ModLooks.Forget(character);
            try
            {
                SkinLook.Apply(character, false);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private static readonly int HotRefresh = HotSpots.Slot("Character: CharacterQuality.Refresh");
        // Runs inside the game's own appearance update, so nothing may escape from it.
        private void Refresh(Managed managed)
        {
            using var hotSpot = HotSpots.Time(HotRefresh);
            bool hairChanged = false;
            try
            {
                AppearanceSetter character = managed.Character;
                if (character == null || _stopped)
                {
                    return;
                }
                if (_hairOn && !_hairSuspended)
                {
                    hairChanged = HairLook.Apply(character);
                }
                CharacterTools.SharpenTextures(character);
            }
            catch (Exception e)
            {
                DisableHair(e);
            }
            // Fails safe on its own: nothing escapes from it.
            ModLooks.Apply(managed.Character, !_stopped && !_hairSuspended && ShowsPlayer(managed));
            ApplySkin(managed);
            SayHair(managed.Character, hairChanged);
        }

        // The self-check line of the hair finish: once per character per scene whatever the options, then one per change
        // of its hair with diagnostics on, after the scalp underlay is on too (an underlay still on its way in from the
        // bundle is said to be none).
        private static void SayHair(AppearanceSetter character, bool changed)
        {
            if (!changed || character == null || !(Meta.Dev.Verbose | HairLook.FirstSay(character)))
            {
                return;
            }
            try
            {
                Logger?.Info(HairLook.Describe(character));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        // The skin finish, for the characters that show the player; the game's own maps for anyone else on the shop preview.
        // Nothing escapes from it: on any surprise the finish is switched off for the session and the game's maps are back.
        private void ApplySkin(Managed managed)
        {
            try
            {
                if (managed.Character != null)
                {
                    SkinLook.Apply(managed.Character, _skinOn && !_stopped && !_hairSuspended && ShowsPlayer(managed));
                }
            }
            catch (Exception e)
            {
                if (!_skinFailed)
                {
                    _skinFailed = true;
                    Logger?.Warn("Character quality: the skin finish failed and is switched off for this session; the game's skin maps are back.");
                    Logger?.Error(e);
                }
                _skinOn = false;
                try
                {
                    SkinLook.RestoreAll();
                }
                catch (Exception inner)
                {
                    Logger?.Error(inner);
                }
            }
        }

        private void ApplySkinToAll()
        {
            for (int i = 0; i < _characters.Count && !_skinFailed; i++)
            {
                ApplySkin(_characters[i]);
            }
        }

        private static bool ShowsPlayer(Managed managed)
        {
            if (!managed.SharedPreview)
            {
                return true;   // character creation, or the player's double
            }
            try
            {
                var save = SaveGameManager.Current;
                CharacterData shown = managed.Character != null ? managed.Character.data : null;
                return save != null && shown != null && save.charactersData != null && save.charactersData.Count > 0
                       && !string.IsNullOrEmpty(shown.name) && shown.name == save.charactersData[0].name;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void ApplyLooksToAll()
        {
            for (int i = 0; i < _characters.Count; i++)
            {
                if (_characters[i].Character != null)
                {
                    ModLooks.Apply(_characters[i].Character, !_stopped && !_hairSuspended && ShowsPlayer(_characters[i]));
                }
            }
        }

        private void ApplyHairToAll()
        {
            try
            {
                for (int i = 0; i < _characters.Count; i++)
                {
                    if (_characters[i].Character != null)
                    {
                        SayHair(_characters[i].Character, HairLook.Apply(_characters[i].Character));
                    }
                }
                for (int i = 0; i < _others.Count; i++)
                {
                    if (_others[i].Character != null)
                    {
                        SayHair(_others[i].Character, HairLook.Apply(_others[i].Character));
                    }
                }
            }
            catch (Exception e)
            {
                DisableHair(e);
            }
        }

        private void DisableHair(Exception error)
        {
            if (!_hairFailed)
            {
                _hairFailed = true;
                Logger?.Warn("Character quality: hair styling failed and is switched off for this session; the game's hair materials are back.");
                Logger?.Error(error);
            }
            _hairOn = false;
            try
            {
                HairLook.RestoreAll();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>Hair back to the game's materials, and the mod's own pieces off, while a character is being copied.</summary>
        public void SuspendHair()
        {
            _hairSuspended = true;
            HairLook.RestoreAll();
            ModLooks.RestoreAll();
            SkinLook.RestoreAll();
        }

        public void ResumeHair()
        {
            _hairSuspended = false;
            ApplyLooksToAll();
            if (_hairOn)
            {
                ApplyHairToAll();
            }
            if (_skinOn)
            {
                ApplySkinToAll();
            }
        }

        // ---------------------------------------------------------------- stop

        private void Stop()
        {
            if (_stopped)
            {
                return;
            }
            _stopped = true;
            _searchesLeft = 0;
            for (int i = 0; i < _characters.Count; i++)
            {
                try
                {
                    if (_characters[i].Character != null)
                    {
                        _characters[i].Character.visualsUpdated -= _characters[i].Handler;
                    }
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
            }
            _characters.Clear();
            for (int i = 0; i < _others.Count; i++)
            {
                try
                {
                    if (_others[i].Character != null)
                    {
                        _others[i].Character.visualsUpdated -= _others[i].Handler;
                    }
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
            }
            _others.Clear();
            _wearers.Clear();
            try
            {
                _creatorLooks?.Dispose();
                _creatorLooks = null;
                HairLook.Shutdown();
                LampHaze.Forget();
                _hazeOn = true;
                HairTests.Forget();
                ModLooks.Shutdown();
                SkinLook.Shutdown();
                CharacterTools.RestoreTextures();
                if (_lighting != null)
                {
                    _lighting.Restore();
                    _lighting = null;
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            _hairOn = false;
            _skinOn = false;
        }
    }
}
