namespace RealLifeOverhaul
{
    /// <summary>
    /// When the probe may set the frames in which the game worked its queues against the others. After a midnight in a big save
    /// nearly every frame of the window works them, and the one or two that do not are often the day's own turn, the longest
    /// frame of all: measured against those, the queues would look quick while they are what fills the window. Game-free.
    /// </summary>
    public static class QueueRules
    {
        public const int FramesLeast = 5;   // frames of the other kind a comparison needs

        /// <summary>Whether the frames that worked no queue are too few to compare the others with.</summary>
        public static bool TooFew(int idle) => idle < FramesLeast;
    }
}
