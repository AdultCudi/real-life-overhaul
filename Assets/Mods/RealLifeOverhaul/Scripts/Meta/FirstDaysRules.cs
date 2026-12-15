using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Meta
{
    /// <summary>What happens to the hint on a city day (<see cref="FirstDaysRules.Hint"/>).</summary>
    public enum HintAction
    {
        Wait,      // not yet: the day has not come, or the player turned the hints off
        Show,      // say it now, once
        Settle     // never say it (enough is done, or the save is long past its first days): mark it given
    }

    /// <summary>The player's first days in one save: a bit for each step ticked, and whether the hint was given. Game-free.</summary>
    public sealed class FirstDaysFile
    {
        public int Bits;
        public bool Hinted;
    }

    /// <summary>
    /// The steps of the Guide's page "Your first days" and when each is ticked, with the once-only hint on the second city day. A tick is
    /// a bit kept in the save (one line, <see cref="FirstDaysStore"/>), set the first time its fact is seen and never taken back. Game-free:
    /// the facts are read by Meta/FirstDaysGame. COST: a few integer operations when the page opens or the hint is looked at.
    /// </summary>
    public static class FirstDaysRules
    {
        public const int Steps = 8;
        public const int Preset = 0;      // a preset chosen, or the Presets page read
        public const int Property = 1;    // the Property app opened
        public const int Finance = 2;     // the Finance app opened
        public const int Course = 3;      // a course enrolled on, or one finished
        public const int Apply = 4;       // a job applied for, or held, or held once
        public const int Gig = 5;         // a gig done in the Marketplace, or something bought or sold there
        public const int Calendar = 6;    // the Calendar app opened
        public const int Page = 7;        // a feature's page of this Guide read

        public const int HintDay = 2;     // the city day the hint comes on (the first day is 1)
        public const int StaleDay = 8;    // a save past this day is not a new player's: its hint is never said

        public const string PropertyApp = "RealLifeEstate";
        public const string FinanceApp = "RealLifeFinance";
        public const string CalendarApp = "RealLifeCalendar";
        public const string PresetsPage = "presets";
        public const string FeaturePrefix = "feature_";

        /// <summary>The step an app's opening ticks, or -1 for none.</summary>
        public static int StepOfApp(string appId)
        {
            switch (appId)
            {
                case PropertyApp: return Property;
                case FinanceApp: return Finance;
                case CalendarApp: return Calendar;
                default: return -1;
            }
        }

        /// <summary>The step a Guide page's reading ticks, or -1 for none.</summary>
        public static int StepOfPage(string topicId)
        {
            if (string.IsNullOrEmpty(topicId))
            {
                return -1;
            }
            if (topicId == PresetsPage)
            {
                return Preset;
            }
            return topicId.StartsWith(FeaturePrefix, StringComparison.Ordinal) ? Page : -1;
        }

        public static bool Has(int bits, int step)
        {
            return step >= 0 && step < Steps && (bits & (1 << step)) != 0;
        }

        public static int With(int bits, int step)
        {
            return step >= 0 && step < Steps ? bits | (1 << step) : bits;
        }

        /// <summary>How many steps are ticked.</summary>
        public static int Count(int bits)
        {
            int count = 0;
            for (int i = 0; i < Steps; i++)
            {
                count += Has(bits, i) ? 1 : 0;
            }
            return count;
        }

        /// <summary>Fewer than half the steps ticked: the hint is for a player who has not found their way yet.</summary>
        public static bool Behind(int bits)
        {
            return Count(bits) * 2 < Steps;
        }

        /// <summary>
        /// What to do about the hint on this city day. Said once, on the second day or the first day after it that the player is in the city, only
        /// while fewer than half the steps are ticked. A save already past <see cref="StaleDay"/> when the mod first looks (an old save) is
        /// settled without a word. With the hints off nothing is said and nothing is marked, so switching them on later still brings it.
        /// </summary>
        public static HintAction Hint(FirstDaysFile file, int day, bool hintsOn)
        {
            if (file == null || file.Hinted || day < HintDay)
            {
                return HintAction.Wait;
            }
            if (day > StaleDay || !Behind(file.Bits))
            {
                return HintAction.Settle;
            }
            return hintsOn ? HintAction.Show : HintAction.Wait;
        }
    }

    /// <summary>
    /// The save line of the first days: <c>v=1~f:bits|hinted</c>. A save without it starts with nothing ticked; a later version's extra
    /// fields at the end are read as nothing. Game-free.
    /// </summary>
    public static class FirstDaysStore
    {
        public const string Key = "reallife:first_days";
        public const int Version = 1;

        public static FirstDaysFile Load(Dictionary<string, string> data, out int version) => TechLines.Load(data, Key, Version, Read, out version);

        public static string Write(FirstDaysFile file)
        {
            var w = new TechWriter(Version);
            w.Part('f').Record().Add(file.Bits).Add(file.Hinted);
            return w.ToString();
        }

        public static FirstDaysFile Read(string text, out int version)
        {
            var r = new TechReader(text);
            version = r.Version;
            Fields x = r.One('f');
            int bits = x.Int();
            return new FirstDaysFile { Bits = bits & ((1 << FirstDaysRules.Steps) - 1), Hinted = x.Bool() };
        }
    }
}
