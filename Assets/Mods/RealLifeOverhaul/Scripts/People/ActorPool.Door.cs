using System;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The shelf's worn looks, changed behind the black screen of a walk out (Core/ScenePrewarm): a civilian's new look is
    /// only for variety, so its mesh merge waits for a screen that hides it (RLO-PERF-015), as the living city's shelf does.
    /// Nothing a frame: one asking for the next door, then a look a black frame.
    /// </summary>
    public partial class ActorPool : MonoBehaviour
    {
        private const int WornAtDoor = 4;   // worn looks changed behind one black screen at most: four merges where nothing shows
        private bool _doorAsked;            // the worn looks are with Core/ScenePrewarm for the next door
        private int _doorLeft;              // worn looks still allowed to this asking: one a black frame (RLO-PERF-024)
        private Func<bool> _atDoor;         // made once

        private void AskDoor()
        {
            if (!_doorAsked)
            {
                _doorAsked = true;
                ScenePrewarm.Again("people: the street pool's worn looks changed (behind the black screen)", _atDoor ??= AtDoor);
            }
        }

        // Behind the black screen of a walk out: every worn look on the shelf changed, at most a few, one a frame (each is a
        // mesh merge of 1.5 to 3.6 ms; RLO-PERF-024). Whoever a scene took out meanwhile is left as they are.
        private bool AtDoor()
        {
            if (this == null)
            {
                _doorAsked = false;
                return true;   // gone with its city
            }
            try
            {
                if (_doorLeft <= 0)
                {
                    _doorLeft = WornAtDoor;   // a new asking
                }
                for (int i = 0; i < _actors.Count; i++)
                {
                    StreetActor actor = _actors[i];
                    if (!actor.Stale || actor.InUse)
                    {
                        continue;
                    }
                    if (!actor.IsValid || actor.Look != ActorLook.Civilian)
                    {
                        actor.Stale = false;   // nobody to dress, or no civilian: no longer due
                        continue;
                    }
                    Redress(actor);
                    if (--_doorLeft > 0)
                    {
                        ScenePrewarm.NextFrame();   // the next in the next frame while the screen is black
                        return false;
                    }
                    break;
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                for (int i = 0; i < _actors.Count; i++)
                {
                    _actors[i].Stale = false;   // not tried again: they keep the look they have
                }
            }
            _doorLeft = 0;
            _doorAsked = false;
            return true;
        }
    }
}
