using RealLifeOverhaul.Careers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A scene that begins on an officer's shift waits for the officer: the dispatcher sends the officer to it, and a street crime lasts seconds (a tag is over in 8 to 30),
    /// which is less than the walk to it from the 35 to 80 m it is staged at. The scene's clocks (its step's end and its deadline) stand still for as long as the walk takes
    /// at the game's jog plus a margin to read the call, and for the time the list of moves is up, so every call offered can be reached and answered (PoliceRules.CallStands).
    /// The people in it go on as they were; only what ends the scene by the clock waits. Cost: nothing off a shift; on one, a delegate call and a few subtractions four times a second.
    /// </summary>
    internal abstract partial class CrimeScene
    {
        private float _holdUntil;   // Time.time the scene waits until for an officer; 0 for none
        private float _heldAt;      // the tick that last counted

        /// <summary>
        /// Called once the scene is on its feet. An incident an officer may answer (<see cref="PoliceRules.Crime"/>), begun while the player is on a shift, holds its clocks for
        /// the walk from where the player stands to where it is, over the pavement's real length where the navigation mesh gives it, and for the answer.
        /// </summary>
        private void BeginHold(float now, Vector3 player)
        {
            _holdUntil = 0f;
            _heldAt = now;
            if (Entry == null || !CityWatch.OnShift || !PoliceRules.Crime(Entry.Id, out _, out _))
            {
                return;
            }
            Vector3 offset = player - Scene;
            offset.y = 0f;
            float straight = offset.magnitude;
            int walk = CitySpots.Reachable(player, Scene, out float length)
                ? PoliceRules.CallStandsPath(Mathf.Max(length, straight))
                : PoliceRules.CallStands(straight);
            _holdUntil = now + walk + PoliceRules.AnswerSeconds;
            Crime.Logger?.Info("Crime: " + Entry.Id + " waits up to " + (walk + PoliceRules.AnswerSeconds) + " s for the officer (" + Mathf.RoundToInt(straight) + " m away, " + walk + " s to walk).");
        }

        // One tick: while an officer is on their way (or at the list), the scene's clocks are pushed on by the time that went by.
        private void HoldTick(float now)
        {
            if (_holdUntil <= 0f)
            {
                return;
            }
            float passed = now - _heldAt;
            _heldAt = now;
            if (now >= _holdUntil || Step >= StepArrest || !CityWatch.OnShift)
            {
                _holdUntil = 0f;
                return;
            }
            StepEnd += passed;
            _deadline += passed;
        }

        // The officer answered: the scene plays out from here.
        private void HoldEnd()
        {
            _holdUntil = 0f;
        }
    }
}
