using System.Globalization;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// Days out with a child (OutingRules): the director of the feature. One day out is armed at a time, as an errand of the family's own (so the objective under
    /// the top bar, the game's marker, the Family page's coming up and the Planner show it with no new screen), and the player does the thing at the place with the
    /// game's own controls: a round of golf at the course, fishing, a landmark, a film, and a treat at a door. It is credited when it is done for real: by Leisure's
    /// own events, by the golf round the player was seen playing, or by the key at the door. Nothing here is a daily roll or a notice alone.
    /// COST: nothing per frame. <see cref="Tick"/> is part of the family director's one-second tick, called while no scene or sequence is on: with no day out armed it
    /// is one pass over the (short) list of errands; with a golf one armed it reads one static and one type test. The menu's places are looked up when it is asked.
    /// </summary>
    internal static partial class Outings
    {
        // The golf round being watched: when it began (real seconds and game minutes), by which way, and whether it has run long enough to count.
        private static int _golfMode;
        private static float _golfSince, _golfMinutes;
        private static bool _golfCounted;

        /// <summary>Whether an armed day out's window is open now (its day, its hours).</summary>
        private static bool InWindow(Errand e)
        {
            return OutingRules.InWindow(e.Day, e.FromHour, e.ToHour, TimeHelper.CurrentDay, TimeHelper.CurrentHour);
        }

        /// <summary>The errand of the day out that is armed, or null. At most one is.</summary>
        public static Errand Armed()
        {
            System.Collections.Generic.List<Errand> errands = FamilyState.S.Errands;
            for (int i = 0; i < errands.Count; i++)
            {
                if (OutingRules.Known(errands[i].Kind))
                {
                    return errands[i];
                }
            }
            return null;
        }

        /// <summary>Whether the player has a day out armed for this child (the menu's "call it off").</summary>
        public static bool ArmedFor(int child)
        {
            Errand e = Armed();
            return e != null && e.Child == child && Settings.FamilyOutings;
        }

        /// <summary>The child named by an errand, or null.</summary>
        private static ChildRecord Of(Errand e)
        {
            FamilySave s = FamilyState.S;
            return e != null && e.Child >= 0 && e.Child < s.Children.Count ? s.Children[e.Child] : null;
        }

        /// <summary>Once a second while no scene and no sequence is on: drops a day out the option no longer allows, and counts a round of golf.</summary>
        public static void Tick(float now)
        {
            Errand e = Armed();
            if (e == null)
            {
                _golfMode = 0;
                _golfCounted = false;
                return;
            }
            ChildRecord c = Of(e);
            if (!Settings.FamilyOutings || !Settings.FamilyChildren || c == null || c.Grown || c.Away)
            {
                FamilyState.S.Errands.Remove(e);
                FamilyPlaces.Unguide();
                _golfMode = 0;
                _golfCounted = false;
                return;
            }
            if (e.Kind == OutingRules.Golf)
            {
                WatchGolf(e, c);
            }
            else
            {
                _golfMode = 0;
            }
        }

        // A round is watched from the first look at it under way. It counts when it has run long enough, and is credited when it is over.
        private static void WatchGolf(Errand e, ChildRecord c)
        {
            int mode = InWindow(e) ? OutingsGame.GolfRound() : 0;   // a round before the window opens is not watched: it is not this day out's
            if (mode != 0)
            {
                if (_golfMode == 0)
                {
                    _golfSince = Time.unscaledTime;
                    _golfMinutes = TimeHelper.NowInMinutes();
                    _golfCounted = false;
                }
                _golfMode = mode;
                if (!_golfCounted && OutingRules.GolfCounts(Time.unscaledTime - _golfSince, TimeHelper.NowInMinutes() - _golfMinutes, mode == 2))
                {
                    _golfCounted = true;
                }
                return;
            }
            if (_golfMode == 0)
            {
                return;
            }
            bool counted = _golfCounted;
            float seconds = Time.unscaledTime - _golfSince;
            _golfMode = 0;
            _golfCounted = false;
            if (counted)
            {
                if (Meta.Dev.Verbose)
                {
                    FamilyDirector.Logger?.Info("Family check (golf): round seen " + seconds.ToString("0", CultureInfo.InvariantCulture) + " s, counted: PASS.");
                }
                FamilyState.S.Errands.Remove(e);
                FamilyPlaces.Unguide();
                Finish(c, OutingRules.Golf, 0);
            }
        }

        /// <summary>The window ran out: a day out is a gift and not a promise, so nothing is owed and nothing is taken off.</summary>
        public static void Lapsed(Errand errand)
        {
            _golfMode = 0;
            _golfCounted = false;
            ChildRecord child = Of(errand);
            if (child != null && !string.IsNullOrEmpty(child.Name))
            {
                // One word, so that a day out that vanished while the player was away (a trip, a long sleep) is not left to be wondered at.
                FamilyText.Toast(UI.Notification.NotificationType.Info, "reallife_family_outing_lapsed", new Args { Child = child.Name }, 8f);
            }
            if (Meta.Dev.Verbose)
            {
                FamilyDirector.Logger?.Info("Family check (outing): " + errand.Kind + " was not done in its window and was let go: PASS.");
            }
        }
    }
}
