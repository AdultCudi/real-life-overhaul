using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The session record, part: its timing of the mod's own scripts lent to another reader. The performance probe (F7)
    /// names the mod's own parts of its ten seconds (Core/HotSpots' window); with Developer diagnostics off the record does
    /// not run and nothing is timed, so the probe borrows the timing for its window: the scopes are switched on as the
    /// record switches them on, without its reads of the heap and without a line of its own, and off again as the window
    /// closes. While the record runs nothing is lent: it times them already.
    /// COST: nothing outside a probe's window; inside one, the timing's own (about five microseconds a frame).
    /// </summary>
    public sealed partial class SessionWatch
    {
        private static bool _lent;

        /// <summary>
        /// The mod's scripts are timed from now for a borrower. False, and nothing changed, while they are timed already
        /// (the record runs). Asked again after the record came and went inside the borrower's time, it switches them on again.
        /// </summary>
        public static bool Lend()
        {
            if (Recording || HotSpots.On)
            {
                return false;
            }
            HotSpots.FrameSource = HotSpots.FrameSource ?? (() => Time.frameCount);
            HotSpots.HeapSource = null;   // time only: the heap is the record's to read, and it sets its source as it starts
            HotSpots.Reset();             // nothing was being kept: what an earlier record left is not this reader's
            RealLifeOverhaul.Ui.UiCost.Reset();
            HotSpots.On = true;
            _lent = true;
            return true;
        }

        /// <summary>The borrower is done: the timing stops, unless the record started meanwhile and needs it.</summary>
        public static void LendEnd()
        {
            if (!_lent)
            {
                return;
            }
            _lent = false;
            if (!Recording)
            {
                HotSpots.On = false;
            }
        }
    }
}
