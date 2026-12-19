using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The lines a frame holds for later, each with its level, in the order they were logged. Game-free, checked by
    /// EconomyCheck. COST: a queue entry a line.
    /// </summary>
    public sealed class LineHold
    {
        public const byte Info = 0, Warn = 1;

        private readonly Queue<string> _text = new Queue<string>(256);
        private readonly Queue<byte> _level = new Queue<byte>(256);

        /// <summary>Lines waiting.</summary>
        public int Count => _text.Count;

        /// <summary>A line joins the end.</summary>
        public void Add(byte level, string message)
        {
            _text.Enqueue(message);
            _level.Enqueue(level);
        }

        /// <summary>The oldest line and its level, taken out; false with none.</summary>
        public bool Next(out byte level, out string message)
        {
            if (_text.Count == 0)
            {
                level = Info;
                message = null;
                return false;
            }
            message = _text.Dequeue();
            level = _level.Dequeue();
            return true;
        }
    }
}
