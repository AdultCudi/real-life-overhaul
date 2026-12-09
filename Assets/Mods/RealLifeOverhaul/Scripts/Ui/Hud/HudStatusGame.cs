using System;
using System.Runtime.CompilerServices;
using BigAmbitions.DayNightCycle;
using Extensions;
using Helpers;
using Localizor;
using RealLifeOverhaul.Events;
using RealLifeOverhaul.Seasons;
using TMPro;
using UI;
using UI.PlayerHUD;
using UnityEngine;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The status bar's pills read from the game, mirrored and never worked out again: the game's speed, pause and time
    /// lock (GameSpeedController), the player's energy, hunger and happiness as the game's top bar reads them, the mod's
    /// hygiene, stress and home (HomeState, while the needs are on), the season (the mod's calendar, while the seasons and the season-on-the-bar option are
    /// on), the weather in a glyph and a word (the mod's snow and its reading of the game's rain, Events.Weather), the place
    /// as the game's HUD names it (PlayerHUD's nearest building and district), yesterday's result under the money (the game's
    /// Topbar.moneyChange, which the day result option writes the mod's money into), and the notices the game keeps. It stands
    /// behind UiChrome.Bar, after the time, the day, the money and the app row (UiGame.Bar). A member that fails leaves its
    /// pill out with one line in Player.log. Cost: a few reads each time the bar is laid out; <see cref="Signature"/> a few
    /// loads a frame while the HUD shows.
    /// </summary>
    public static class HudStatusGame
    {
        /// <summary>Set while the HUD's own bar is laid out: only there are the pills targets (UiDraw.HudBar).</summary>
        public static bool ForHud;

        /// <summary>True while the HUD shows: every bar drawn then carries the app row (UiGame.Bar), as the owner wants it while walking.</summary>
        public static bool Shows;

        /// <summary>True while the HUD's All apps stands over it: its tile filled cyan.</summary>
        public static bool AllAppsOpen;

        /// <summary>
        /// A tool row standing on the bar in the apps' place (Build mode's): the bar leaves its apps out and keeps the row's width clear of its pills (UiStatusModel.Middle).
        /// Null while none stands.
        /// </summary>
        public static UiToolRowModel ToolRow;

        private static bool _said;
        private static string[] _needWords;
        private static string _needWordsFor;
        private static int _widestDay = -1;   // the day the widest day's words were worked out for
        private static string _widest;

        /// <summary>The bar's model: the game's time, day, money and apps, then the HUD's pills.</summary>
        public static UiStatusModel Bar()
        {
            UiStatusModel m = UiGame.Bar();
            if (m == null)
            {
                return null;
            }
            try
            {
                // Each pill from where the game or the mod keeps it, each in its own small method so a member a build lacks fails alone.
                UIs uis = InstanceBehavior<UIs>.Instance;
                Speed(m, uis);
                m.DayWidest = Widest();
                m.TimeWidest = HudClockRules.Widest(TimeHelper.use12h);
                Needs(m);
                Season(m, uis);
                Sky(m);
                Temperature(m);
                Place(m, uis);
                if (ForHud)
                {
                    HudTopGame.Fill(m);   // the top bar's small buttons, on the HUD's own bar alone (appended with the HUD's screens)
                }
                MoneyDay(m, uis);
                if (ForHud)
                {
                    m.Fps = HudFps.Value;   // 0 while the game's show-FPS option is off
                }
                m.Alerts = Unread();
            }
            catch (Exception e)
            {
                Say("the pills beyond the time and the money were left out (" + e.GetType().Name + ": " + e.Message + ")");
            }
            m.PillsPress = ForHud;
            m.PillsHover = !ForHud;   // the full menu's bar has no press on them, only their cards
            m.AllAppsOpen |= AllAppsOpen;
            if (ToolRow != null && ToolRow.Tools.Length > 0)
            {
                m.Apps = null;
                m.AllApps = false;
                m.Middle = UiToolRow.Width(ToolRow);
            }
            return m;
        }

        // The widest of the coming week's days in the game's own words, as its top bar writes them (UiGame.Bar writes the day
        // so), worked out once a day, so the time pill keeps one width all week.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string Widest()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null)
            {
                return null;
            }
            if (save.Day != _widestDay)
            {
                _widestDay = save.Day;
                _widest = null;
                float most = -1f;
                for (int d = save.Day; d < save.Day + 7; d++)
                {
                    string words = RealLifeOverhaul.Planner.PlannerText.Date(d);
                    float w = UiTextRules.Width(words, UiStyle.Small);   // as the time pill writes the day, under the time
                    if (w > most)
                    {
                        most = w;
                        _widest = words;
                    }
                }
            }
            return _widest;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Speed(UiStatusModel m, UIs uis)
        {
            GameSpeedController speed = uis != null ? uis.gameSpeed : null;
            if (speed == null)
            {
                return;
            }
            m.Paused = speed.Paused;
            m.Speed = speed.isFastForwarding ? 3 : 1;   // the game has its normal speed and an activity's fast forward: the play square or the fast forward's
            m.TimeLocked = speed.isTimeControlDisabled;
            m.FastOffered = FastOffered(uis);
        }

        /// <summary>
        /// The game's fast forward is its activity panel's switch, there only while an activity that has it runs inside a building
        /// (PlayerActivityUI, HasFastForward and BuildingManager.IsInsideBuilding); the game's top bar has none.
        /// </summary>
        public static bool FastOffered(UIs uis)
        {
            try
            {
                PlayerActivity.PlayerActivityUI ui = uis != null ? uis.playerActivityUI : null;
                PlayerActivity.IPlayerActivity a = ui != null && PlayerActivity.PlayerActivityUI.IsPanelOpen ? ui.GetCurrentActivity : null;
                return a != null && a.HasFastForward() && BuildingManager.IsInsideBuilding;
            }
            catch (Exception e)
            {
                // This runs every frame the bar shows and asks an activity of the game's, or of another mod's, whatever its state: one that throws is no fast forward, and
                // is not the bar's fault, so the bar is never taken off the screen for it.
                Say("an activity's HasFastForward threw (" + FaultWords.Of(e) + "), so no fast forward is offered");
                return false;
            }
        }

        // Flips the game's own fast forward switch as its key does (the game's Secondary key). The press stays here, with the
        // game's state, so the HUD's view names no key at all.
        public static void PressFast(UIs uis) { uis.playerActivityUI.OnPlayerActionPressed(global::PlayerAction.SecondaryInteract); }

        // The six needs' words in the bar's order: the game's own for its three, the mod's for its three (the strip under the game's top bar), kept while the language stays.
        private static string[] NeedWords
        {
            get
            {
                string language = LocalizorManager.LoadedLocale;
                if (_needWords == null || _needWordsFor != language)
                {
                    _needWordsFor = language;
                    _needWords = new[]
                    {
                        UiText.T("common_energy"), UiText.T("common_hunger"), UiText.T("common_happiness"),
                        UiText.T("reallife_home_strip_hygiene"), UiText.T("reallife_home_strip_stress"), UiText.T("reallife_home_strip_home"),
                        UiText.T("reallife_home_strip_fitness")
                    };
                }
                return _needWords;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Needs(UiStatusModel m)
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null)
            {
                return;
            }
            string player = RealLifeOverhaul.Rivals.RivalGame.PlayerName();
            FaceSources.Player(player);   // the game's own portrait of the player, told to the faces by the name the pill draws it under
            m.Player = player;
            m.Energy = Whole(save.Energy);
            m.Hunger = Whole(save.Hunger);
            m.Happiness = Whole(HappinessHelper.Happiness);
            m.NeedsSize = Settings.UiNeedsSize;
            // The row along the top is the HUD's own bar's alone, and stands aside where the bar's pieces do: the map's dock is over the top left, and a modal piece
            // (Build mode's panels stand at the top) draws a bar of its own with the needs in it.
            m.NeedsTop = ForHud && Settings.UiNeedsPlace == 1 && !UiMinimapBox.Dock;
            m.NeedLabels = NeedWords;
            if (Settings.HomeNeeds && HomeState.Loaded)
            {
                m.Hygiene = Whole(HomeState.Hygiene);
                m.Stress = Whole(HomeState.Stress);
                m.HomeNeed = HomeTidy.HasHome ? Whole(HomeState.Tidy) : -1;   // with no home of their own there is no home to keep
                m.Fitness = HomeFitness.On ? Whole(HomeState.Fitness) : -1;   // beside the mod's other needs, while fitness is kept
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Season(UiStatusModel m, UIs uis)
        {
            if (SaveGameManager.Current == null)
            {
                return;
            }
            if (!SeasonRules.BarShows(Settings.Seasons, Settings.SeasonBar, SeasonBar.Taken))
            {
                return;   // off, or another mod's season already stands under the date (its piece stays visible over the HUD): never a second one, and never a copy of its words
            }
            int season = SeasonRules.SeasonOf(SeasonGame.Today, GameCalendar.DaysPerYear);
            m.Season = SeasonText.Title(season);
            m.SeasonSize = SeasonRules.BarSizeOf(Settings.SeasonBarSize);   // the old bar's size option: the pill keeps its height, the season's words grow in it
        }

        // The weather in a glyph and a word or two: the mod's snow, its reading of the game's rain (mist before and after a
        // shower, a storm in the heaviest; the game's rain alone while the weather's effects are off), then the day's spell
        // of heat or cold, else the sun by day and a clear night. The game keeps no temperature: the HUD's own figure
        // stands over these words (Temperature).
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Sky(UiStatusModel m)
        {
            if (SaveGameManager.Current == null)
            {
                return;
            }
            int hour = SaveGameManager.Current.Hour;
            bool day = hour >= 6 && hour < 20;
            SeasonDirector seasons = SeasonDirector.Instance;
            UiIcon fair = day ? UiIcon.Sun : UiIcon.Moon;
            string key;
            if (Settings.Seasons && seasons != null && seasons.Snowing)
            {
                m.Weather = UiIcon.CloudSnow;
                key = "reallife_ui_hud_weather_snow";
            }
            else if (Weather.Sky == Events.Sky.Storm)
            {
                m.Weather = UiIcon.CloudRain;
                key = "reallife_ui_hud_weather_storm";
            }
            else if (Weather.Sky == Events.Sky.Mist)
            {
                m.Weather = UiIcon.Cloud;
                key = "reallife_ui_hud_weather_mist";
            }
            else if (Weather.Sky == Events.Sky.Rain || RainHelper.isRaining)
            {
                m.Weather = UiIcon.CloudRain;
                key = "reallife_ui_hud_weather_rain";
            }
            else
            {
                m.Weather = fair;
                key = Weather.Spell == Events.Spell.HeatWave ? "reallife_ui_hud_weather_heat"
                    : Weather.Spell == Events.Spell.ColdSnap ? "reallife_ui_hud_weather_cold"
                    : Weather.Spell == Events.Spell.Ice ? "reallife_ui_hud_weather_ice"
                    : day ? "reallife_ui_hud_weather_sunny" : "reallife_ui_hud_weather_clear";
            }
            m.WeatherWords = UiText.T(key);
        }

        // The air's temperature over the season and the weather's words (Seasons/TemperatureRules: a figure for the eye from
        // the calendar, the day's roll, the hour and the weather; neither the game nor the mod keeps one), in the game's units.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Temperature(UiStatusModel m)
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null)
            {
                return;
            }
            SeasonDirector seasons = SeasonDirector.Instance;
            bool snowing = Settings.Seasons && seasons != null && seasons.Snowing;
            int sky = (int)Weather.Sky;
            if (sky == TemperatureRules.SkyDry && RainHelper.isRaining)
            {
                sky = TemperatureRules.SkyRain;   // the game's own rain while the mod's weather is off
            }
            int salt = SeasonBridges.Salt != null ? SeasonBridges.Salt() : 0;
            int celsius = TemperatureRules.Celsius(SeasonGame.Today, GameCalendar.DaysPerYear, save.Hour + save.Minute / 60f, salt, sky, (int)Weather.Spell, snowing);
            m.Temperature = TemperatureRules.Text(celsius, UnitHelper.useImperial);
            if (!string.IsNullOrEmpty(m.Season) && !string.IsNullOrEmpty(m.WeatherWords))
            {
                m.Season = UiText.T("reallife_ui_hud_season_weather").Replace("{season}", m.Season).Replace("{weather}", m.WeatherWords);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Place(UiStatusModel m, UIs uis)
        {
            PlayerHUD hud = uis != null ? uis.playerHUD : null;
            if (hud == null)
            {
                return;
            }
            TMP_Text building = hud.nearestBuildingText != null ? hud.nearestBuildingText.GetComponent<TMP_Text>() : null;
            string near = building != null ? building.text : null;
            string district = hud.currentNeighborhoodText != null ? hud.currentNeighborhoodText.text : null;
            if (!string.IsNullOrEmpty(near))
            {
                m.Place = near;
                m.District = district;
            }
            else if (!string.IsNullOrEmpty(district))
            {
                m.Place = district;
            }
        }

        // The figure under the money as the game's top bar writes it (Topbar.SetMoneyChangeValue): yesterday's result, which
        // the mod's day result option (Economy/DayResult) writes into the same label with the mod's money. Mirrored whenever
        // the label shows, so the option keeps working past the first midnight; no figure while the game shows none.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MoneyDay(UiStatusModel m, UIs uis)
        {
            TextMeshProUGUI day = uis != null && uis.topBar != null ? uis.topBar.moneyChange : null;
            if (day == null || !day.gameObject.activeSelf || string.IsNullOrEmpty(day.text))
            {
                return;
            }
            m.MoneyDay = day.text;
            Transform down = day.transform.Find("NegativeArrow");
            m.MoneyTrend = down != null && down.gameObject.activeSelf ? -1 : 1;
        }

        // The notices that came since the list was last opened: the game keeps a year of them, so their whole count would only grow.
        // A new city starts with none unread; a list cleared or trimmed below what was seen brings the mark down with it.
        private static GameInstance _noticeSave;
        private static int _noticesSeen;

        private static int NoticeCount()
        {
            GameInstance save = SaveGameManager.Current;
            return save != null && save.notifications != null ? save.notifications.Count : 0;
        }

        private static int Unread()
        {
            int count = NoticeCount();
            if (_noticeSave != SaveGameManager.Current)
            {
                _noticeSave = SaveGameManager.Current;
                _noticesSeen = count;
            }
            if (count < _noticesSeen)
            {
                _noticesSeen = count;
            }
            return count - _noticesSeen;
        }

        /// <summary>The notice list is open: what it holds is read, and the bell's number starts again from there.</summary>
        public static void NoticesRead()
        {
            _noticeSave = SaveGameManager.Current;
            _noticesSeen = NoticeCount();
        }

        /// <summary>
        /// What the pills show, as one number: the game's minute, the money (every change of its figure), the needs' whole numbers, the pause,
        /// the speed, the time lock, the weather, the figure under the money and the notices kept. The HUD lays its bar out
        /// again only when it changes. Nothing is allocated.
        /// </summary>
        public static int Signature()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null)
            {
                return 0;
            }
            UIs uis = InstanceBehavior<UIs>.Instance;
            GameSpeedController speed = uis != null ? uis.gameSpeed : null;
            unchecked
            {
                int h = save.Day * 1440 + save.Hour * 60 + (int)save.Minute;
                h = h * 31 + save.Money.GetHashCode();   // the float's own bits: a cast to int saturates past 21 million and the term would stop moving
                h = h * 31 + Whole(save.Energy) * 10201 + Whole(save.Hunger) * 101 + Whole(HappinessHelper.Happiness);
                h = h * 31 + Whole(HomeState.Hygiene) * 10201 + Whole(HomeState.Stress) * 101 + Whole(HomeState.Tidy);
                h = h * 31 + Whole(HomeState.Fitness);
                h = h * 31 + (speed != null ? (speed.Paused ? 1 : 0) + (speed.isFastForwarding ? 2 : 0) + (speed.isTimeControlDisabled ? 4 : 0) + (FastOffered(uis) ? 8 : 0) : 7);
                h = h * 31 + (save.notifications != null ? save.notifications.Count : 0) * 7 + _noticesSeen;
                h = h * 31 + Settings.UiNeedsSize * 5 + Settings.UiNeedsPlace * 3 + (UiMinimapBox.Dock ? 1 : 0);   // the needs' option applies at the next look, no reload
                h = h * 31 + HudFps.Value + (Settings.SeasonBar ? 1 : 0) + (SeasonBar.Taken ? 4 : 0) + (TimeHelper.use12h ? 2 : 0);
                h = h * 31 + (int)Weather.Sky * 16 + (int)Weather.Spell * 4 + (RainHelper.isRaining ? 2 : 0) + (SeasonDirector.Instance != null && SeasonDirector.Instance.Snowing ? 1 : 0);
                TextMeshProUGUI day = uis != null && uis.topBar != null ? uis.topBar.moneyChange : null;
                h = h * 31 + (day != null && day.gameObject.activeSelf && day.text != null ? day.text.GetHashCode() : 0);
                return h;
            }
        }

        private static int Whole(float value) => Mathf.Clamp(Mathf.RoundToInt(value), 0, 100);

        private static void Say(string what)
        {
            if (!_said)
            {
                _said = true;
                UiDirector.Logger?.Warn("UI: the status bar: " + what + "; it says so once a session.");
            }
        }
    }
}
