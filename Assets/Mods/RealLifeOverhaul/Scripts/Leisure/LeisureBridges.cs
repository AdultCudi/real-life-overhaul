using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealLifeOverhaul.Leisure
{
    /// <summary>A basketball hoop of the city a game can be played at: the middle of its rim and the flat way it faces, into its court.</summary>
    public struct CourtHoop
    {
        public Vector3 Rim;       // the world position of the rim's middle
        public Vector3 Facing;    // the unit way the hoop faces on the flat (y is 0)
    }

    /// <summary>
    /// What Shoot hoops asks of the rest of the mod, each with a default so it works alone; Wiring/Wiring.CourtLinks fills them in: the hoops that
    /// stand (the amenities' courts on Uptown's empty land and Birchwood School's court) and whether a court is being played on by the school's
    /// fixture. Asked once a second while the player stands still outdoors, and on a press, never per frame.
    /// </summary>
    public static class LeisureBridges
    {
        /// <summary>
        /// Puts every standing hoop within the metres of the point into the list (cleared first) and returns how many. Default: none, so nothing is offered
        /// until a source of hoops is joined.
        /// </summary>
        public static Func<Vector3, float, List<CourtHoop>, int> HoopsNear;

        /// <summary>
        /// True while the court the point (x, z) is on is busy: a match of one of the player's schools is being played on it now, so a game of one's
        /// own would be in the way. Default: false, not busy; the coordinator joins it to the schools' fixture at the merge.
        /// </summary>
        public static Func<float, float, bool> CourtBusy;

        /// <summary>The hoops near a point, or none when nothing is joined; a bridge that throws answers none.</summary>
        internal static int Hoops(Vector3 at, float within, List<CourtHoop> into)
        {
            into.Clear();
            Func<Vector3, float, List<CourtHoop>, int> ask = HoopsNear;
            if (ask == null)
            {
                return 0;
            }
            try
            {
                return ask(at, within, into);
            }
            catch (Exception e)
            {
                LeisureDirector.Logger?.Error(e);
                into.Clear();
                return 0;
            }
        }

        /// <summary>True when the court at the hoop is busy now; false when nothing is joined or the bridge throws.</summary>
        internal static bool Busy(Vector3 rim)
        {
            Func<float, float, bool> ask = CourtBusy;
            if (ask == null)
            {
                return false;
            }
            try
            {
                return ask(rim.x, rim.z);
            }
            catch (Exception e)
            {
                LeisureDirector.Logger?.Error(e);
                return false;
            }
        }

        public static void Reset()
        {
            HoopsNear = null;
            CourtBusy = null;
        }
    }
}
