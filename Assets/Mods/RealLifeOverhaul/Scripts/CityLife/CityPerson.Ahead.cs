using Helpers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A cast's body made and dressed on its shelf before anybody is put out, behind a black or loading screen: the family's, the
    /// social life's and the roommate's, for the detailed people (Character/PersonDoubles). Nothing here runs by itself.
    /// </summary>
    public sealed partial class CityPerson
    {
        /// <summary>
        /// Where a body is made when there is no spot yet to put it: by the player, on the walkable ground, or at its cast's own place
        /// behind the loading screen, where the engine then says once that its agent is off the ground.
        /// </summary>
        internal static Vector3 MadeAt(Transform shelf)
        {
            PlayerController player = PlayerHelper.PlayerController;
            return player != null ? player.transform.position : shelf.position;
        }

        /// <summary>Off the shelf to be dressed, in one call with <see cref="EndAhead"/>: the agent off first (Place switches it on where they are put out), the body on.</summary>
        internal void BeginAhead()
        {
            Character.navmeshAgent.enabled = false;
            Character.gameObject.SetActive(true);
        }

        /// <summary>Back on the shelf, switched off. Not <paramref name="whole"/>: made for this and not finished, so it is destroyed, and its cast makes another when it needs one.</summary>
        internal void EndAhead(bool whole)
        {
            Character.gameObject.SetActive(false);
            if (!whole)
            {
                ActivityAnimators.Forget(Character.animator);
                Object.Destroy(Character.gameObject);
            }
        }
    }
}
