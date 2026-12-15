using System;
using System.Collections.Generic;
using RealLifeOverhaul.NewGround;
using RealLifeOverhaul.Uptown;
using UnityEngine;

namespace RealLifeOverhaul.Amenities
{
    /// <summary>
    /// The people at the amenities and the hoops they ask of the rest of the mod. In the evening on a school day and from the morning at the weekend the
    /// game's own pedestrians stand and talk in the squares of the courts, the pocket greens' benches and the landmark squares' plazas near the player
    /// (<see cref="AmenityCrowds"/>: the nearest four, within 220 m), and go home at nine at night, or the moment land under a square is somebody's.
    /// A square is the game's pedestrian zone, a copy made and taken away on a change, never per frame: the once-a-second look compares one number
    /// with the last. The standing hoops are told to Shoot hoops through <see cref="StandingHoops"/> (Wiring/Wiring.CourtLinks).
    /// </summary>
    public sealed partial class AmenityDirector
    {
        private readonly List<StationaryAiSpawner> _crowds = new List<StationaryAiSpawner>(AmenityCrowds.ZonesMost);
        private int _crowdKey = -1;
        private float _openUntil;   // unscaled time until which the test holds the hours open

        private bool _saidNoPeople;   // a square that could not be given its people is said once, not at every change of the evening

        private const string CrowdName = "Uptown: people at the parks and courts";
        private const float TestOpenSeconds = 90f;

        /// <summary>
        /// The standing hoops, into two lists in step: the middle of each rim and the unit way it faces on the flat. Nothing with the option off or before
        /// the pieces are laid. Asked once a second by Shoot hoops while the player stands still, never per frame.
        /// </summary>
        public static int StandingHoops(List<Vector3> rims, List<Vector3> facings)
        {
            return Settings.UptownAmenities ? AmenityGame.Hoops(rims, facings) : 0;
        }

        /// <summary>
        /// The pedestrians' walking ground of the squares whose pieces stand (the pieces are laid before the ground grows), added to Uptown's pedestrian plan
        /// through <see cref="LayoutPlans.CrowdGround"/>: the game's zone has people only where its pedestrian mesh lies within 2 m of a point of the zone.
        /// Nothing with the option off. A load, never a frame.
        /// </summary>
        public static void CrowdGround(List<GroundBox> into)
        {
            if (!Settings.UptownAmenities)
            {
                return;
            }
            IReadOnlyList<CrowdSquare> squares = AmenityCrowds.Squares;
            for (int i = 0; i < squares.Count; i++)
            {
                if (!AmenityCrowds.Stands(squares[i], AmenityGame.Stands))
                {
                    continue;
                }
                AmenityCrowds.Ground(squares[i], out float x0, out float z0, out float x1, out float z1);
                into.Add(new GroundBox((x0 + x1) * 0.5f, (z0 + z1) * 0.5f, LayoutPlans.GroundTop, (x1 - x0) * 0.5f, (z1 - z0) * 0.5f, 0f, LayoutPlans.GroundDepth));
            }
        }

        // Once a second: which squares have people now; the zones are made afresh only when that changes.
        private void Crowds()
        {
            int mask = 0;
            if (Settings.UptownAmenities)
            {
                if (!AmenityCrowdGame.PlayerOutside(out float x, out float z))
                {
                    return;   // indoors or not loaded: the people stay as they are, and are looked at again outside
                }
                bool open = AmenityCrowds.Open(AmenityCrowdGame.Day, AmenityCrowdGame.Hour) || Time.unscaledTime < _openUntil;
                mask = AmenityCrowds.Choose(open, x, z, AmenityGame.Stands);
            }
            int key = mask + 1;   // never 0: -1 is "not looked at yet"
            if (key == _crowdKey)
            {
                return;
            }
            _crowdKey = key;
            DropCrowds();
            if (mask == 0)
            {
                return;
            }
            IReadOnlyList<CrowdSquare> squares = AmenityCrowds.Squares;
            int made = 0, asked = 0;
            string why = null;
            for (int i = 0; i < squares.Count; i++)
            {
                if ((mask & (1 << i)) == 0)
                {
                    continue;
                }
                asked++;
                StationaryAiSpawner zone = AmenityCrowdGame.Crowd(squares[i], out string not);
                if (zone != null)
                {
                    _crowds.Add(zone);
                    made++;
                }
                else
                {
                    why = not;
                }
            }
            if (Verbose || (made < asked && !_saidNoPeople))
            {
                _saidNoPeople |= made < asked;
                Logger?.Info("Amenities check (crowds): " + made + " of " + asked + " square(s) of a park, court or plaza the game's own pedestrians come to"
                             + (why != null ? " (" + why + ")" : string.Empty) + ": " + (made == asked ? "PASS" : "FAIL") + ".");
            }
        }

        /// <summary>
        /// The test: the hours held open for a minute and a half, the squares near the player given their people at once, one "Uptown check (amenities crowds)"
        /// line and a notice. Refused where no square of a park, court or plaza stands within 220 m. The people are the game's own and stand where the
        /// player can see them, so they show only in view.
        /// </summary>
        public static void TestCrowds()
        {
            try
            {
                if (Instance == null || !ModState.Loaded)
                {
                    TestRefusals.Tell(Logger, CrowdName, TestRefusal.NotLoaded);
                    return;
                }
                if (!Settings.UptownAmenities)
                {
                    TestRefusals.Tell(Logger, CrowdName, TestRefusal.FeatureOff);
                    return;
                }
                if (!AmenityCrowdGame.PlayerOutside(out float x, out float z))
                {
                    TestRefusals.Tell(Logger, CrowdName, TestRefusal.Indoors);
                    return;
                }
                int mask = AmenityCrowds.Choose(true, x, z, AmenityGame.Stands);
                if (mask == 0)
                {
                    TestRefusals.Tell(Logger, CrowdName, TestRefusal.NothingFits, 0, "no park, court or plaza stands within "
                                      + AmenityCrowds.Near.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " m");
                    return;
                }
                Instance._openUntil = Time.unscaledTime + TestOpenSeconds;
                Instance._crowdKey = -1;
                Instance.Crowds();
                int asked = 0;
                for (int i = 0; i < AmenityCrowds.Squares.Count; i++)
                {
                    asked += (mask & (1 << i)) != 0 ? 1 : 0;
                }
                int made = Instance._crowds.Count;
                bool pass = made == asked && asked > 0;
                string line = "Uptown check (amenities crowds): " + made + " of " + asked + " square(s) near the player have the game's pedestrians for "
                              + TestOpenSeconds.ToString("F0", System.Globalization.CultureInfo.InvariantCulture) + " s: " + (pass ? "PASS" : "FAIL") + ".";
                if (pass)
                {
                    Logger?.Info(line);
                }
                else
                {
                    Logger?.Warn(line);
                }
                UI.Notification.Notifications.Show(pass ? UI.Notification.NotificationType.Info : UI.Notification.NotificationType.Warning,
                    pass ? AmenityText.CrowdDone : AmenityText.CrowdWrong,
                    new Dictionary<string, string>(2) { { "made", made.ToString() }, { "asked", asked.ToString() } }, 14f);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        private void DropCrowds()
        {
            for (int i = 0; i < _crowds.Count; i++)
            {
                StationaryAiSpawner zone = _crowds[i];
                AmenityCrowdGame.NoCrowd(ref zone);
            }
            _crowds.Clear();
        }
    }
}
