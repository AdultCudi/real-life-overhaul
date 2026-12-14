using System;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// Part of the market director: the player's company's books by source and by kind, read for its page (<see cref="MarketBreakdown"/>). Read when a page is written, kept for the
    /// game day it was read on, so a page that is written again and again in a day reads the statements once; nothing per frame.
    /// </summary>
    public sealed partial class MarketDirector
    {
        private OwnMix _mixSoFar, _mixLast;
        private int _mixDay = int.MinValue;

        /// <summary>
        /// The player's businesses' statements for the quarter so far and for the last quarter's worth of days, for the page of <paramref name="s"/>'s company when it is the
        /// player's own. Known false in both: not the player's own company, no bridge, a guest in another player's city, or the player's own bank trading on its own (the books
        /// the price is made from then leave its days out, and the kinds would not add up to them).
        /// </summary>
        internal static void BooksOf(MarketState s, bool mine, out OwnMix soFar, out OwnMix last)
        {
            soFar = last = default;
            MarketDirector d = Instance;
            if (!mine || d == null || !d.Running || !ReferenceEquals(d._engine.State, s) || d._following)
            {
                return;
            }
            d.ReadBooks(out soFar, out last);
        }

        private void ReadBooks(out OwnMix soFar, out OwnMix last)
        {
            soFar = last = default;
            Func<int, int, OwnMix> mix = MarketBridges.Mix;
            if (mix == null || BankListed)
            {
                return;
            }
            int day = _engine.State.Day;
            if (_mixDay != day)
            {
                // The window of the quarter so far runs to yesterday, as the books the price is made from do (the day just ended waits a day); the last quarter's worth of days ends there.
                int year = Year, quarter = MarketCatalogue.QuarterOf(day, year);
                int from = MarketCatalogue.QuarterStart(quarter, year), length = MarketCatalogue.QuarterStart(quarter + 1, year) - from, to = day - 1;
                _mixSoFar = to > from ? mix(from, to) : default;
                _mixLast = mix(to - length, to);
                _mixDay = day;
            }
            soFar = _mixSoFar;
            last = _mixLast;
        }

        // A business sold or bought changes what the statements are read for: the page reads them again.
        private void BooksChanged()
        {
            _mixDay = int.MinValue;
        }
    }
}
