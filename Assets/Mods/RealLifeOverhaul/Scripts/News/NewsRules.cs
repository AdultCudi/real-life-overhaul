using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Economy app's sums: a basket's change, a loan fixed against a variable one, who is paid under the going rate,
    /// and whether the calmer sector is the defensive one. Game-free. Nothing a frame.
    /// </summary>
    public static class NewsRules
    {
        public const int DaysMonth = 30;     // a month of the chart, and the saving's month
        public const int DaysBook = 120;     // the book, two 60-day game years
        public const int YearDays = 60;      // one game year

        /// <summary>
        /// The days a range chip shows: a month, the book, or for the year chip the game's year when it is shorter than the book (a
        /// 60-day year is its own view, between the two). A year as long as the book is the book, so the chip is not there then.
        /// </summary>
        public static int Span(int range, int yearDays) => range <= 0 ? DaysMonth : range == 2 && YearChip(yearDays) ? yearDays : DaysBook;

        /// <summary>Whether a year of this length is a view of its own: more than the month and less than the book.</summary>
        public static bool YearChip(int yearDays) => yearDays > DaysMonth && yearDays < DaysBook;

        /// <summary>The days of a span a chart can show on this day: a save has no day before its first, so no more than have passed.</summary>
        public static int DaysShown(int span, int day) => Math.Max(1, Math.Min(span, day));

        /// <summary>The days a chart draws of a window of <paramref name="days"/>: from the first day with a reading (-1 when none has) to its end.</summary>
        public static int KeptDays(int days, int first) => first < 0 ? 0 : Math.Max(0, days - first);

        /// <summary>
        /// How much a line moved over the month before its last day, or over the days it has when it has fewer (the first day then), in the line's own units; none
        /// when it has fewer than two days. Only the first <paramref name="days"/> of the array are read, never what lies past them.
        /// </summary>
        public static float MonthMove(float[] line, int days)
        {
            if (line == null || days < 2 || days > line.Length)
            {
                return 0f;
            }
            return line[days - 1] - line[Math.Max(0, days - 1 - DaysMonth)];
        }

        /// <summary>A line from its first day that counts on: the days before it hold nothing and are left out. The line itself when all count.</summary>
        public static float[] From(float[] line, int first)
        {
            if (line == null || first <= 0)
            {
                return line;
            }
            int kept = Math.Max(0, line.Length - first);
            var tail = new float[kept];
            Array.Copy(line, line.Length - kept, tail, 0, kept);
            return tail;
        }

        /// <summary>A lead that opens a line ("fresh produce led") with its capital, whatever the words put first.</summary>
        public static string Opening(string words)
        {
            return string.IsNullOrEmpty(words) || !char.IsLower(words[0]) ? words : char.ToUpperInvariant(words[0]) + words.Substring(1);
        }

        public static int YearOf(int day) => day < 1 ? 1 : (day - 1) / YearDays + 1;

        /// <summary>The edition's number is the day it was printed. Year 1 is days 1 to 60.</summary>
        public static int EditionOf(int day) => day < 1 ? 0 : day;

        /// <summary>The basket's change in basis points. 0 when either reading is missing.</summary>
        public static int BasketBp(int now, int then)
        {
            if (then <= 0 || now <= 0)
            {
                return 0;
            }
            return (int)((long)(now - then) * 10000 / then);
        }

        /// <summary>A day's interest at a fixed rate in basis points, the game's own formula, multiplier 1.</summary>
        public static int FixedDaily(int amount, int fixedRateBp, int daysPerYear)
        {
            if (amount <= 0 || fixedRateBp <= 0)
            {
                return 0;
            }
            return GameLoanMath.DailyInterest(amount, fixedRateBp / 100f, 1f, 1, daysPerYear);
        }

        /// <summary>What a month saves when the fixed day is cheaper. 0 when the fixed rate does not help.</summary>
        public static int MonthlySaving(int variableDaily, int fixedDaily)
        {
            int gap = variableDaily - fixedDaily;
            return gap > 0 ? gap * DaysMonth : 0;
        }

        /// <summary>
        /// The fixed rate from the same terms a consolidation uses, and the month it saves on this loan.
        /// </summary>
        public static int Offer(int amount, int variableDaily, int score, int ownRate, int daysPerYear, out int fixedDaily)
        {
            int bp = ProductTerms.FixedRateBp(score, ownRate, 0, 1f);
            fixedDaily = FixedDaily(amount, bp, daysPerYear);
            return MonthlySaving(variableDaily, fixedDaily);
        }

        /// <summary>The player and a rival both fix when a rise is set and the fixed day is cheaper.</summary>
        public static bool WillFix(bool rateRising, int variableDaily, int fixedDaily)
        {
            return rateRising && variableDaily > fixedDaily;
        }

        /// <summary>
        /// A figure's change over a window of days, oldest first with <paramref name="noValue"/> for a day with no reading: from its first reading to its last,
        /// and the days between. False when the window holds fewer than two readings (there is no change to give, and a nought would be a lie); the last
        /// reading comes out when there is one.
        /// </summary>
        public static bool SeriesChange(int[] window, int count, int noValue, out int last, out int change, out int days)
        {
            last = noValue;
            change = 0;
            days = 0;
            int first = -1, end = -1;
            for (int i = 0; i < count && i < window.Length; i++)
            {
                if (window[i] != noValue)
                {
                    first = first < 0 ? i : first;
                    end = i;
                }
            }
            if (end < 0)
            {
                return false;
            }
            last = window[end];
            if (end == first)
            {
                return false;
            }
            change = last - window[first];
            days = end - first;
            return true;
        }

        /// <summary>The last readings of a window, oldest first, at most <paramref name="most"/>, the days with none left out; null when fewer than two remain.</summary>
        public static float[] Spark(int[] window, int count, int noValue, int most)
        {
            int n = 0;
            for (int i = 0; i < count && i < window.Length; i++)
            {
                n += window[i] != noValue ? 1 : 0;
            }
            if (n < 2)
            {
                return null;
            }
            int take = n < most ? n : most;
            var spark = new float[take];
            int at = take;
            for (int i = count - 1; i >= 0 && at > 0; i--)
            {
                if (window[i] != noValue)
                {
                    spark[--at] = window[i];
                }
            }
            return spark;
        }

        /// <summary>1 when this wage is under the going rate.</summary>
        public static int Underpaid(int going, int paid) => going > 0 && paid < going ? 1 : 0;

        /// <summary>True when the calm sector varies less than the wild one, so the line may be said.</summary>
        public static bool Defensive(double calm, double wild) => calm > 0.0 && wild > calm;

        /// <summary>What the Pass saves against taking every title, a week. 0 when it does not.</summary>
        public static int PassSaving(int titlesSum, int pass)
        {
            int gap = titlesSum - pass;
            return gap > 0 ? gap : 0;
        }

        /// <summary>Shares that sum to 1, or zeros when the counts are empty. into is filled up to its length.</summary>
        public static void Shares(int[] counts, float[] into)
        {
            int n = counts == null ? 0 : counts.Length;
            int sum = 0;
            for (int i = 0; i < n; i++)
            {
                sum += counts[i] > 0 ? counts[i] : 0;
            }
            int m = into == null ? 0 : into.Length;
            for (int i = 0; i < m; i++)
            {
                int count = i < n && counts[i] > 0 ? counts[i] : 0;
                into[i] = sum <= 0 ? 0f : (float)count / sum;
            }
        }
    }
}
