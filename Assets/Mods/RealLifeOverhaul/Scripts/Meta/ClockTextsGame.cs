using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Localizor;
using RealLifeOverhaul.Ui;
using UnityEngine;

namespace RealLifeOverhaul.Meta
{
    /// <summary>
    /// The mod's texts that hold a time of day typed into them ("between 9:00 and 17:00", UiClockTextRules.Keys) written on the 12 hour clock while the game's option
    /// is on. They are turned in the game's language tables (as the shops' help pages are written, ShopsGame.Pages), in every language loaded, at the city's load, when
    /// the game says that its language has changed (it says so after a change of the language, with its tables made anew, and after a change of the clock or of the
    /// units, with the same tables) and when the option has changed, which a once-a-second look finds. The original of each text is kept beside what was written
    /// (UiClockTextRules.Set), so turning the option off puts it back word for word and no text is turned twice. With the 24 hour clock on nothing is touched. COST:
    /// one comparison of a bool a second while nothing changes (no allocation); a pass over the keys, a few milliseconds, when it does.
    /// </summary>
    public static class ClockTextsGame
    {
        private static readonly Dictionary<(string, string), UiClockTextRules.Written> Kept = new Dictionary<(string, string), UiClockTextRules.Written>(512);
        private static readonly WaitForSecondsRealtime Look = new WaitForSecondsRealtime(1f);
        private static Action _onLanguage;
        private static bool _twelve;   // the option as it was when the texts were last set
        private static int _generation;

        /// <summary>Hooks the language change and starts the look at the option, once per city load.</summary>
        public static void Begin()
        {
            _generation++;
            if (_onLanguage == null)
            {
                _onLanguage = Guard.Wrap(OnLanguage);
            }
            LocalizorManager.OnLanguageChanged = (Action)Delegate.Remove(LocalizorManager.OnLanguageChanged, _onLanguage);
            LocalizorManager.OnLanguageChanged = (Action)Delegate.Combine(LocalizorManager.OnLanguageChanged, _onLanguage);
            Set(Twelve());
            MetaUi.Instance.Run(Guard.Routine(Watch(_generation)));
        }

        /// <summary>Takes the hook off at the city's end and puts the texts back.</summary>
        public static void End()
        {
            _generation++;
            if (_onLanguage != null)
            {
                LocalizorManager.OnLanguageChanged = (Action)Delegate.Remove(LocalizorManager.OnLanguageChanged, _onLanguage);
            }
            try
            {
                Set(false);
            }
            catch (Exception e)
            {
                MetaLog.Error(e);
            }
        }

        private static bool Twelve() => TimeHelper.use12h;

        // After a change of the language the game's tables are new, after one of the clock or the units they are the same: Set tells by each text which it is.
        private static void OnLanguage()
        {
            Set(Twelve());
        }

        private static IEnumerator Watch(int generation)
        {
            while (generation == _generation)
            {
                yield return Look;
                if (generation == _generation && Twelve() != _twelve)
                {
                    Set(Twelve());
                }
            }
        }

        /// <summary>
        /// The texts written on the 12 hour clock (true) or put back as they were (false), in every table the game holds. Returns how many it turned or put
        /// back; -1 when the tables are not where the contract says.
        /// </summary>
        public static int Set(bool twelve)
        {
            FieldInfo field = GameContract.LocaleTables.Field;
            if (!(field?.GetValue(null) is Dictionary<string, Dictionary<string, string>> tables))
            {
                return -1;
            }
            _twelve = twelve;
            return UiClockTextRules.Set(tables, Kept, twelve);
        }
    }
}
