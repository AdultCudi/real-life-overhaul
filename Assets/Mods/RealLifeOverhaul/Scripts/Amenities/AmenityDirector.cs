using System;
using System.Collections.Generic;
using BAModAPI;
using RealLifeOverhaul.Uptown;
using UnityEngine;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// THE PARKS AND COURTS ON UPTOWN'S EMPTY LAND (docs/features/amenities.md): the three landmark blocks are green squares while their landmarks
    /// wait, and the thirteen open runs are pocket greens, courts and playgrounds, laid at each load from the game's own pieces (AmenityGame, called by
    /// Uptown's ground director with its parks, before the walking ground grows). This owns what happens after: the once-a-second look at whether any
    /// lot under a piece has become somebody's (the construction game's land, a project, a development, a building of the district, a landmark's works)
    /// and the pieces over that land going the same second, so nobody is walled out of land they paid for and no building stands in a tree. Pieces are only
    /// ever taken away in play, never added; the first look is made in the game's late call, behind the loading screen. Nothing is saved: what stands is
    /// worked out from the plan and the claims, so a save from before loads unchanged. Same plots on every machine; a claim is read from the machine's own
    /// state. COST: one time comparison a frame while pieces stand, none once they have all gone; once a real second, while pieces stand and the district is read, one claim read for each of at most
    /// ninety-one lots and a loop over the standing pieces; nothing allocated after the arrays.
    /// </summary>
    public sealed partial class AmenityDirector : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("uptown_amenities", "AmenityDirector", typeof(AmenityDirector));

        public static IModLogger Logger;
        public static AmenityDirector Instance { get; private set; }

        private float _next;
        private bool[] _claimed;
        private const int LoadTries = 4;   // the late call asks again behind this many black screens at most while the records are not read
        private int _loadTries;
        private bool _faulted;   // a bridge threw: said once, the claims read as nobody's from then on

        private static bool Verbose => Meta.Dev.Verbose;

        /// <summary>
        /// At game start (Core/RealLifeOverhaulMod), before any city loads: Uptown's ground director is told how to lay the amenities with its parks
        /// (behind the loading screen, before the walking ground grows round them), forget them with the art and say what stands on a lot.
        /// </summary>
        public static void Register(IModLogger logger)
        {
            Logger = logger;
            GroundDirector.AmenitiesLay = LayAtLoad;
            GroundDirector.AmenitiesForget = AmenityGame.Forget;
            GroundDirector.AmenitiesOn = AmenityGame.StandingOn;
            LayoutPlans.CrowdGround = CrowdGround;
        }

        // The pieces laid under the art, and the words for the load's line; nothing laid, and no words, with the option off.
        private static string LayAtLoad(Transform art)
        {
            if (!Settings.UptownAmenities)
            {
                return null;
            }
            AmenityGame.Lay(art);
            return AmenityGame.PlotsLaid + " of " + AmenityRules.Plots.Count + " plots laid (" + AmenityGame.Laid + " of " + AmenityGame.Planned + " pieces of the game's, "
                   + AmenityGame.Paved.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " square metres of paving"
                   + (AmenityGame.PlotsLeft > 0 ? "; " + AmenityGame.PlotsLeft + " plots left out for want of the game's pieces" : string.Empty)
                   + (AmenityGame.Missing != null ? "; not found: " + AmenityGame.Missing : string.Empty) + ")";
        }

        private void Awake()
        {
            Instance = this;
            _claimed = new bool[AmenityRules.AllLots.Count];
            enabled = AmenityGame.Standing > 0;   // the pieces were laid with Uptown's ground, which is added first: with none standing there is nothing to look at
            ScenePrewarm.AddLate("amenities: the pieces over land that is somebody's already put away", AtLoad);
        }

        private void OnDestroy()
        {
            DropCrowds();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private static readonly int HotUpdate = HotSpots.Slot("Amenities: AmenityDirector.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;
                return;
            }
            float now = Time.unscaledTime;
            if (now < _next)
            {
                return;
            }
            _next = now + 1f;
            try
            {
                Look(false);
                Crowds();
                enabled = AmenityGame.Standing > 0;   // every piece gone: nothing is left to do, not even a time comparison a frame
                if (!enabled)
                {
                    DropCrowds();   // a zone made earlier is let go now: Crowds() returns early while the player is indoors and will not be run again
                }
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        // The game's late call, the loading screen still up: land that is somebody's already has nothing standing on it when the screen goes.
        // Not done while the records are not read yet (the late call then asks again behind the next black screen), for LoadTries calls at most.
        private bool AtLoad()
        {
            try
            {
                return Look(true) || ++_loadTries >= LoadTries;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            return true;
        }

        // Once a second: the pieces over a lot somebody has go, and every piece goes the second the option is switched off. Nothing happens while nothing stands,
        // or until the claims can be read.
        private bool Look(bool atLoad)
        {
            if (AmenityGame.Standing <= 0)
            {
                return true;
            }
            if (!Settings.UptownAmenities)
            {
                int away = AmenityGame.RemoveAll();   // the option off in play: nothing stays on land somebody may buy, as with the option off at a load
                if (away > 0 && Verbose)
                {
                    Logger?.Info("Amenities check (option off): " + away + " piece(s) put away at once, the option being switched off: PASS.");
                }
                return true;
            }
            if (!Ready())
            {
                return false;   // the claims cannot be read yet
            }
            ReadClaims();
            int gone = AmenityGame.Remove(_claimed);
            if (gone > 0 && Verbose)
            {
                Logger?.Info("Amenities check (giving way): " + gone + " piece(s) put away " + (atLoad ? "behind the loading screen" : "in play") + " over land somebody has; "
                             + AmenityGame.Standing + " of " + AmenityGame.Laid + " still stand: PASS.");
            }
            return true;
        }

        private static bool Ready()
        {
            Func<bool> ready = AmenityBridges.Ready;
            return ready == null || ready();
        }

        // Which lots of the plan under an amenity are somebody's now (indexed as AmenityRules.AllLots). A bridge that throws is said once and answers nobody's.
        private void ReadClaims()
        {
            IReadOnlyList<string> lots = AmenityRules.AllLots;
            if (_claimed.Length != lots.Count)
            {
                _claimed = new bool[lots.Count];
            }
            Func<string, bool> claimed = AmenityBridges.Claimed;
            for (int i = 0; i < lots.Count; i++)
            {
                bool taken = false;
                if (claimed != null && !_faulted)
                {
                    try
                    {
                        taken = claimed(lots[i]);
                    }
                    catch (Exception e)
                    {
                        _faulted = true;
                        Logger?.Error(e);
                    }
                }
                _claimed[i] = taken;
            }
        }
    }
}
