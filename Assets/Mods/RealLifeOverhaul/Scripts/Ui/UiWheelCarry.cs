using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// For a list that moves by whole rows: the wheel's parts of a notch are gathered until a whole row is due, so a touchpad or smooth wheel
    /// (many events of a part of a notch) moves the list as far as the same turn of a notched wheel, and no part is ever raised to a whole row.
    /// The carry starts again when the direction or the list changes, or after a short idle. A list that scrolls freely takes the fraction as it is.
    /// Game-free. Cost: a few comparisons a wheel event.
    /// </summary>
    public sealed class UiWheelCarry
    {
        public const float Idle = 0.6f;       // seconds of real time after which a part left over is let go
        private const float Slack = 0.0005f;  // so twenty events of a tenth make two rows, not one and nineteen hundredths

        private float _carry, _last;
        private int _key = int.MinValue;

        /// <summary>
        /// The whole rows a wheel event moves (positive up, like the wheel), at most <paramref name="most"/>; the part left stays for the next event.
        /// <paramref name="key"/> names the list, <paramref name="now"/> is real time in seconds.
        /// </summary>
        public int Rows(float notches, int key, float now, int most)
        {
            if (notches == 0f)
            {
                return 0;
            }
            if (key != _key || now - _last > Idle || (_carry != 0f && Math.Sign(_carry) != Math.Sign(notches)))
            {
                _carry = 0f;
            }
            _key = key;
            _last = now;
            _carry += notches;
            int rows = (int)(_carry + Math.Sign(_carry) * Slack);
            rows = Math.Max(-most, Math.Min(most, rows));
            _carry -= rows;
            if (Math.Abs(_carry) > 1f)
            {
                _carry = 0f;   // what a cap left over is not saved up: one big turn is one page, not a page now and more later
            }
            return rows;
        }
    }
}
