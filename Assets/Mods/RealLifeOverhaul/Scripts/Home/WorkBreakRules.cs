using System;

namespace RealLifeOverhaul
{
    /// <summary>What a break at a machine of a workplace gives.</summary>
    public enum BreakKind
    {
        Coffee,   // a cup from the coffee machine
        Water     // a glass from the water cooler
    }

    /// <summary>
    /// A coffee or a glass of water at the machines of a business of the player's own or of the building of their job: where it is
    /// offered, what it gives and how long to wait between two (Home/WorkBreaks and the two activities use these). A cup is the one
    /// the player makes at home, so the day's cups are one count; a glass gives a very little. Both draw on the game's own daily
    /// limit for energy from food and drink, which is the real stop on a player who presses it all day.
    /// Game-free (no Unity or game types): checked offline (EconomyCheck, WorkBreakChecks.cs). Cost: a few comparisons, when the
    /// player asks.
    /// </summary>
    public static class WorkBreakRules
    {
        public const float WaterEnergy = 2f;   // energy a glass: a quarter of a cup, which is HomeBalance.CoffeeEnergy
        public const int CoffeeMinutes = 10;   // game minutes a cup takes (as at home)
        public const int WaterMinutes = 3;     // game minutes a glass takes
        public const int CoffeeWait = 60;      // game minutes before the next cup at work: a few an hour could not be a break
        public const int WaterWait = 30;       // game minutes before the next glass

        /// <summary>
        /// Whether a building is a workplace for these breaks: a business the player rents (not their home, which has its own routines),
        /// or the building of the job they hold. Another player's business in a Going Public session is neither.
        /// </summary>
        public static bool Workplace(bool mine, bool residential, bool worksHere)
        {
            return mine ? !residential : worksHere;
        }

        /// <summary>Whether the machines of a workplace are offered: the option, and the home life that holds the player's routines, both on, and the player at a workplace.</summary>
        public static bool Offered(bool optionOn, bool homeLife, bool atWork)
        {
            return optionOn && homeLife && atWork;
        }

        /// <summary>The energy one of these gives before the day's limit.</summary>
        public static float Energy(BreakKind kind)
        {
            return kind == BreakKind.Coffee ? HomeBalance.CoffeeEnergy : WaterEnergy;
        }

        /// <summary>Game minutes the break takes.</summary>
        public static int Minutes(BreakKind kind)
        {
            return kind == BreakKind.Coffee ? CoffeeMinutes : WaterMinutes;
        }

        /// <summary>Game minutes to wait between two of one kind.</summary>
        public static int Wait(BreakKind kind)
        {
            return kind == BreakKind.Coffee ? CoffeeWait : WaterWait;
        }

        /// <summary>
        /// Game minutes still to wait for the next of a kind, 0 when it may be had. <paramref name="last"/> is the clock (game minutes) at the
        /// last one, negative for none yet; a clock that is behind it (an earlier save was loaded) counts as none.
        /// </summary>
        public static int Left(BreakKind kind, float now, float last)
        {
            if (last < 0f || now < last)
            {
                return 0;
            }
            return Math.Max(0, (int)Math.Ceiling(last + Wait(kind) - now));
        }

        /// <summary>The energy given when <paramref name="room"/> is what the day's limit still allows: never more than the limit, never less than none.</summary>
        public static float Given(BreakKind kind, float room)
        {
            return Math.Min(Energy(kind), Math.Max(0f, room));
        }
    }
}
