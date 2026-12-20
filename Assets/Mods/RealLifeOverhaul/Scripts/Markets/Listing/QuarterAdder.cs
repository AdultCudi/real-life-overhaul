using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// A firm's quarters added up from the game's daily statements (Wiring/ExitStockLinks): the last eight and the one under way, and its last month's takings and profit a day. A firm has a
    /// statement a day for each building it stands in, the firms that joined it by a merger of their boards among them: all of them are its takings, and the day is one day however many there
    /// are. Game-free. One is kept and used again, so reading a firm's books allocates only the answer; never per frame.
    /// </summary>
    public sealed class QuarterAdder
    {
        public const int Kept = 10;        // quarters followed: the eight before the one under way, it, and one to spare

        private readonly long[] _rev = new long[Kept], _profit = new long[Kept];
        private readonly int[] _days = new int[Kept];
        private int _first, _year, _today, _month, _monthDays, _at = -1;
        private bool _inMonth, _counted;
        private double _monthRev, _monthProfit;

        /// <summary>The first day wanted: statements before it are in no quarter followed.</summary>
        public int Least { get; private set; }

        public void Start(int today, int year)
        {
            _today = today;
            _year = year;
            _first = MarketCatalogue.QuarterOf(today, year) - 8;
            _month = Math.Max(7, year / 2);
            Least = MarketCatalogue.QuarterStart(_first, year);
            Array.Clear(_rev, 0, Kept);
            Array.Clear(_profit, 0, Kept);
            Array.Clear(_days, 0, Kept);
            _monthRev = _monthProfit = 0.0;
            _monthDays = 0;
            _at = -1;
        }

        /// <summary>The day the statements that follow are of. False for a day that is not wanted (older than the quarters followed, or not over yet).</summary>
        public bool Day(int day)
        {
            int q = MarketCatalogue.QuarterOf(day, _year) - _first;
            _at = day >= Least && day < _today && q >= 0 && q < Kept ? q : -1;
            _inMonth = _today - day <= _month;
            _counted = false;
            return _at >= 0;
        }

        /// <summary>A statement of the day, of any building the firm stands in: its takings and its profit, money.</summary>
        public void Add(double sales, double profit)
        {
            if (_at < 0)
            {
                return;
            }
            _rev[_at] += (long)Math.Round(sales);
            _profit[_at] += (long)Math.Round(profit);
            if (_inMonth)
            {
                _monthRev += sales;
                _monthProfit += profit;
            }
            if (_counted)
            {
                return;   // a second building's statement of a day counted already
            }
            _counted = true;
            _days[_at]++;
            _monthDays += _inMonth ? 1 : 0;
        }

        /// <summary>The quarters with a day in them, oldest first, and the last month's takings and profit a day.</summary>
        public BookQuarter[] Take(out double revDay, out double profitDay)
        {
            var books = new List<BookQuarter>(Kept);
            for (int q = 0; q < Kept; q++)
            {
                if (_days[q] > 0)
                {
                    books.Add(new BookQuarter { Quarter = _first + q, Revenue = _rev[q], Profit = _profit[q], Days = _days[q] });
                }
            }
            revDay = _monthDays > 0 ? _monthRev / _monthDays : 0.0;
            profitDay = _monthDays > 0 ? _monthProfit / _monthDays : 0.0;
            return books.ToArray();
        }
    }
}
