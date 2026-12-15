using System.Globalization;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// A time of day as the game's own top bar writes it: "13:05" on the 24 hour clock and "01:05 PM" on the 12 hour one the game's options offer
    /// (midnight is "12:00 AM", noon "12:00 PM"). Game-free, so the checks can hold it to the game's own format; the kit reads the option in
    /// <see cref="UiClock"/>.
    /// </summary>
    public static class UiClockRules
    {
        public static string Format(int hour, int minute, bool twelveHour)
        {
            int h = ((hour % 24) + 24) % 24, m = minute < 0 ? 0 : minute > 59 ? 59 : minute;
            CultureInfo inv = CultureInfo.InvariantCulture;
            if (!twelveHour)
            {
                return h.ToString("00", inv) + ":" + m.ToString("00", inv);
            }
            int shown = h % 12 == 0 ? 12 : h % 12;
            return shown.ToString("00", inv) + ":" + m.ToString("00", inv) + (h >= 12 ? " PM" : " AM");
        }

        /// <summary>
        /// One number for the game's minute and the clock option: two layouts that drew a clock show the same time when their stamps
        /// are equal, and a screen that drew one is laid again when the stamp moves (UiHost). Game-free.
        /// </summary>
        public static int Stamp(int day, int hour, int minute, bool twelveHour)
        {
            int m = minute < 0 ? 0 : minute > 59 ? 59 : minute;
            return (day * 1440 + hour * 60 + m) * 2 + (twelveHour ? 1 : 0);
        }

        /// <summary>The same for minutes since midnight.</summary>
        public static string Format(int minuteOfDay, bool twelveHour)
        {
            int m = ((minuteOfDay % 1440) + 1440) % 1440;
            return Format(m / 60, m % 60, twelveHour);
        }

        /// <summary>
        /// An hour of the day in the narrow columns of the rota: "09" on the 24 hour clock (24 stays 24, the end of a day) and "9a", "5p" on the 12 hour
        /// one, where midnight is "12a" and noon "12p". Short and unmistakable: the letter says which half of the day it is.
        /// </summary>
        public static string Short(int hour, bool twelveHour)
        {
            CultureInfo inv = CultureInfo.InvariantCulture;
            if (!twelveHour)
            {
                return (hour < 0 ? 0 : hour).ToString("00", inv);
            }
            int h = ((hour % 24) + 24) % 24;
            return (h % 12 == 0 ? 12 : h % 12).ToString(inv) + (h >= 12 ? "p" : "a");
        }

        /// <summary>A run of hours as the rota writes it: "09-17", or "9a-5p" on the 12 hour clock.</summary>
        public static string ShortSpan(int from, int to, bool twelveHour) => Short(from, twelveHour) + "-" + Short(to, twelveHour);

        /// <summary>
        /// Reads a run <see cref="ShortSpan"/> wrote, on either clock, back into its two hours ("12a" as the end of a run is 24, the end of the day).
        /// False where the text is not a run (or ends before it starts).
        /// </summary>
        public static bool TryShortSpan(string text, out int from, out int to)
        {
            from = 0;
            to = 0;
            int dash = text == null ? -1 : text.IndexOf('-');
            if (dash <= 0 || !TryShortHour(text.Substring(0, dash), out from) || !TryShortHour(text.Substring(dash + 1), out to))
            {
                return false;
            }
            to = to == 0 && text[text.Length - 1] == 'a' ? 24 : to;   // "12a" ends a run at midnight, the end of the day
            return to > from;
        }

        private static bool TryShortHour(string text, out int hour)
        {
            hour = 0;
            text = text.Trim();
            char last = text.Length > 0 ? text[text.Length - 1] : ' ';
            if (last != 'a' && last != 'p')
            {
                return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out hour);
            }
            if (!int.TryParse(text.Substring(0, text.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int shown) || shown < 1 || shown > 12)
            {
                return false;
            }
            hour = shown % 12 + (last == 'p' ? 12 : 0);
            return true;
        }
    }
}
