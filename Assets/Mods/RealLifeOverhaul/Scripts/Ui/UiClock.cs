namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The one way the kit writes a time of day, honouring the game's 12 hour clock option (TimeHelper.use12h, set from Options) the way the game's own
    /// top bar and notice list do. A screen that shows a clock time calls this and never formats the hour and minute itself.
    /// </summary>
    public static class UiClock
    {
        /// <summary>Whether the game's 12 hour clock option is on.</summary>
        public static bool TwelveHour => TimeHelper.use12h;

        /// <summary>
        /// The game's minute and clock option as one number (UiClockRules.Stamp), read with three field reads and no allocation; -1 with no save.
        /// A layout that drew a clock keeps it, and the host lays the screen out again when it moves, so the bar's time never lags the phone's.
        /// </summary>
        public static int Stamp()
        {
            GameInstance save = SaveGameManager.Current;
            return save == null ? -1 : UiClockRules.Stamp(save.Day, save.Hour, (int)save.Minute, TimeHelper.use12h);
        }

        /// <summary>An hour and a minute of the day as the game writes them.</summary>
        public static string At(int hour, int minute) => UiClockRules.Format(hour, minute, TimeHelper.use12h);

        /// <summary>Minutes since midnight as the game writes them.</summary>
        public static string AtMinute(int minuteOfDay) => UiClockRules.Format(minuteOfDay, TimeHelper.use12h);

        /// <summary>A whole hour as the game writes it: "09:00", or "09:00 AM" on the 12 hour clock.</summary>
        public static string Hour(int hour) => UiClockRules.Format(hour, 0, TimeHelper.use12h);

        /// <summary>
        /// The same for a figure of the Guide, which the Guide's offline build reads without a game running: the 24 hour clock where the option cannot be read.
        /// </summary>
        public static string HourFact(int hour)
        {
            bool twelve;
            try
            {
                twelve = TimeHelper.use12h;
            }
            catch (System.Exception)
            {
                twelve = false;
            }
            return UiClockRules.Format(hour, 0, twelve);
        }

        /// <summary>The same for minutes since midnight: a figure of the Guide with a half hour in it ("15:30", or "03:30 PM" on the 12 hour clock).</summary>
        public static string MinuteFact(int minuteOfDay)
        {
            bool twelve;
            try
            {
                twelve = TimeHelper.use12h;
            }
            catch (System.Exception)
            {
                twelve = false;
            }
            return UiClockRules.Format(minuteOfDay, twelve);
        }

        /// <summary>An hour in the rota's narrow columns: "09", or "9a" on the 12 hour clock (UiClockRules.Short).</summary>
        public static string Short(int hour) => UiClockRules.Short(hour, TimeHelper.use12h);

        /// <summary>A run of hours in the rota's narrow columns: "09-17", or "9a-5p" (UiClockRules.ShortSpan).</summary>
        public static string ShortSpan(int from, int to) => UiClockRules.ShortSpan(from, to, TimeHelper.use12h);
    }
}
