using System;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The words of the holding company: every text the group shows is written here, the same everywhere, from keys of en.json.</summary>
    public static class HoldingText
    {
        /// <summary>The texts as <see cref="HoldingView"/> asks for them.</summary>
        public static readonly HoldingWords Words = (key, pairs) => FinanceText.Fill(key, pairs);

        public static string T(string key, params string[] pairs)
        {
            return FinanceText.Fill(key, pairs);
        }

        public static string Money(long amount)
        {
            return FinanceText.Money(amount);
        }

        public static string Day(int day)
        {
            return FinanceText.Day(day);
        }

        /// <summary>A line of the log with its day: "Day 12: ...".</summary>
        public static string Log(HoldingLogFacts row)
        {
            return HoldingView.LogText(row, Words, Money);
        }
    }
}
