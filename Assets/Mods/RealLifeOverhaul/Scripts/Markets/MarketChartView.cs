using System;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// Which candles a chart shows when it is given them again. Game-free so a check can pin it. The page gives the chart
    /// its candles again on every market change; a view at the newest candle must follow the new ones, and a view the
    /// player dragged back must stay where it is.
    /// </summary>
    public static class MarketChartView
    {
        /// <summary>
        /// Works out <paramref name="end"/> (one past the last candle shown) and <paramref name="shown"/> (how many) for
        /// <paramref name="count"/> candles, <paramref name="was"/> being how many the last drawing had. A <paramref name="fresh"/>
        /// view (another frame, company or the index) starts at the newest candles, <paramref name="firstShown"/> of them; the
        /// day's bars cannot be moved or zoomed, so they always show all.
        /// </summary>
        public static void Window(int count, int was, bool fresh, bool intraday, int firstShown, int least, ref int end, ref int shown)
        {
            if (fresh || end <= 0 || end > count)
            {
                end = count;
                shown = intraday ? Math.Max(least, count) : Math.Min(count, firstShown);
            }
            else if (intraday)
            {
                end = count;
                shown = Math.Max(least, count);
            }
            else if (end >= was)
            {
                bool all = shown >= was;   // the whole history was in view: it stays so as it grows
                end = count;
                shown = all ? count : shown;
            }
            shown = Math.Max(Math.Min(least, count), Math.Min(shown, Math.Max(least, count)));
        }
    }
}
