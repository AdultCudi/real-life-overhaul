using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The end of a frame, for the coroutines that draw a camera by hand (Camera.Render). In the middle of a frame that is not safe: the engine carries out the
    /// destruction of an animation graph only later in it, and a person who comes into that camera's view is posed at once, with the graph already thrown away and the
    /// lists it reads already freed. The game's people carry a rig that goes that way in their first frame and each time they let go of a thing. It damaged the
    /// engine's memory and closed the game (1.0.50, a photo of the city right after a load). At a frame's end nothing thrown away is left.
    /// </summary>
    internal static class FrameEnd
    {
        /// <summary>Waited for before each render by hand, in the coroutine that makes it. One object for the session.</summary>
        public static readonly WaitForEndOfFrame Wait = new WaitForEndOfFrame();
    }
}
