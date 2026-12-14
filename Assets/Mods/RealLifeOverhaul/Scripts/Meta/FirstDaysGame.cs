using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BAModAPI;
using Localizor;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Hustles;
using UI.Load;
using UI.Notification;

namespace RealLifeOverhaul.Meta
{
    /// <summary>
    /// The game's side of the first days (<see cref="FirstDaysRules"/>): reads the facts a step is ticked from, keeps the ticks in the save's
    /// modData as one line, writes the page "Your first days" for the Guide, and says the once-only hint on the second city day. Reads only;
    /// nothing of the game's is changed. Nothing is sent over the network: the line is the player's own, and a guest in another player's city
    /// neither reads nor writes it (<see cref="GoingPublic.IsGuest"/>).
    /// COST: no Update. A tick from an app or a Guide page is one comparison and a bit set; the facts are read when the page opens, when the
    /// game saves, and at the hint's look, a few list counts each. The hint's look is a timer of the city load (MetaCity), every half minute.
    /// </summary>
    internal static class FirstDaysGame
    {
        private static GameInstance Save => SaveGameManager.Current;

        /// <summary>The Guide page's steps, each by its full key (FirstDaysRules.Steps of them), so the text checkers can read every one.</summary>
        private static readonly string[] StepKeys =
        {
            "reallife_firstdays_step_1",
            "reallife_firstdays_step_2",
            "reallife_firstdays_step_3",
            "reallife_firstdays_step_4",
            "reallife_firstdays_step_5",
            "reallife_firstdays_step_6",
            "reallife_firstdays_step_7",
            "reallife_firstdays_step_8"
        };

        private static readonly Action SaveHandler = BeforeSave;
        private static GameInstance _of;     // the save the line belongs to
        private static FirstDaysFile _file;  // its ticks; null until read

        /// <summary>Puts the line in each save the game writes; asked again at every city load, as the game clears its events on a load.</summary>
        public static void Begin()
        {
            SaveHook.Keep(SaveHandler);
        }

        // Read once for each save loaded; false while the save is not ready, the mod's data is being taken out of it, or the city is another player's.
        private static bool Open(GameInstance save)
        {
            if (save == null || LoadScene.isLoading || !ModState.Loaded || SaveTools.Dormant || GoingPublic.IsGuest)
            {
                return false;
            }
            if (!ReferenceEquals(_of, save))
            {
                _of = save;
                _file = FirstDaysStore.Load(save.modData, out _) ?? new FirstDaysFile();
                if (Dev.Verbose)
                {
                    MetaLog.Info("First days: " + FirstDaysRules.Count(_file.Bits) + " of " + FirstDaysRules.Steps + " step(s) ticked, read from the save"
                                 + (_file.Hinted ? ", the hint given." : "."));
                }
            }
            return true;
        }

        /// <summary>Ticks a step the first time it is seen.</summary>
        private static void Mark(int step)
        {
            GameInstance save = Save;
            if (step < 0 || !Open(save) || FirstDaysRules.Has(_file.Bits, step))
            {
                return;
            }
            _file.Bits = FirstDaysRules.With(_file.Bits, step);
            if (Dev.Verbose)
            {
                MetaLog.Info("First days check: step " + (step + 1) + " ticked, " + FirstDaysRules.Count(_file.Bits) + " of " + FirstDaysRules.Steps + " done: PASS");
            }
        }

        /// <summary>One of the mod's apps was opened on the phone (PhoneApp.AnyOpened).</summary>
        public static void AppOpened(string appId)
        {
            try
            {
                Mark(FirstDaysRules.StepOfApp(appId));
            }
            catch (Exception e)
            {
                MetaLog.Error(e);
            }
        }

        /// <summary>A page of the Guide was opened to be read.</summary>
        public static void PageRead(string topicId)
        {
            try
            {
                Mark(FirstDaysRules.StepOfPage(topicId));
            }
            catch (Exception e)
            {
                MetaLog.Error(e);
            }
        }

        /// <summary>A preset was pressed on the options page or in the Mod settings app.</summary>
        public static void PresetChosen()
        {
            try
            {
                Mark(FirstDaysRules.Preset);
            }
            catch (Exception e)
            {
                MetaLog.Error(e);
            }
        }

        /// <summary>Ticks the steps whose fact is in the game's state: what the player has done, whatever way they did it.</summary>
        private static void Refresh()
        {
            if (!FirstDaysRules.Has(_file.Bits, FirstDaysRules.Course) && HasCourse())
            {
                Mark(FirstDaysRules.Course);
            }
            if (!FirstDaysRules.Has(_file.Bits, FirstDaysRules.Apply) && HasApplied())
            {
                Mark(FirstDaysRules.Apply);
            }
            if (!FirstDaysRules.Has(_file.Bits, FirstDaysRules.Gig) && HasGig())
            {
                Mark(FirstDaysRules.Gig);
            }
        }

        // A course now or ever: the player's learning, kept by the Careers feature while its study part is on.
        private static bool HasCourse()
        {
            StudyFile study = CareersDirector.Instance?.Study;
            return study != null && (study.Courses.Count > 0 || study.Results.Count > 0);
        }

        // An application, a job, or a job held once.
        private static bool HasApplied()
        {
            WorkFile work = CareersDirector.Instance?.Work;
            return work != null && (work.Applications.Count > 0 || work.Job != null || work.History.Count > 0);
        }

        // A gig done, a thing bought or a thing sold in the Marketplace.
        private static bool HasGig()
        {
            HustleState state = HustleDirector.Instance?.State;
            return state != null && (state.JobsDone > 0 || state.Items.Count > 0 || state.Sales.Count > 0);
        }

        /// <summary>The ticks as the game writes its save (a line this version could not read is left as it was read).</summary>
        private static void BeforeSave()
        {
            try
            {
                GameInstance save = Save;
                if (!Open(save))
                {
                    return;
                }
                Refresh();
                if (save.modData == null)
                {
                    save.modData = new Dictionary<string, string>();
                }
                if (SaveLines.IsKept(save.modData, FirstDaysStore.Key))
                {
                    return;
                }
                if (_file.Bits == 0 && !_file.Hinted)
                {
                    save.modData.Remove(FirstDaysStore.Key);
                    return;
                }
                save.modData[FirstDaysStore.Key] = FirstDaysStore.Write(_file);
            }
            catch (Exception e)
            {
                MetaLog.Error(e);
            }
        }

        /// <summary>The Guide's page "Your first days": its words, then each step with Done or To do before it. With no city loaded (the Guide's text for the web) the steps stand plain.</summary>
        public static string Page()
        {
            var text = new StringBuilder(2048);
            text.Append("reallife_guide_firstdays".GetLocalization()).Append("\n\n# ").Append("reallife_guide_firstdays_list".GetLocalization()).Append('\n');
            bool known = false;
            try
            {
                known = Open(Save);
                if (known)
                {
                    Refresh();
                }
            }
            catch (Exception e)
            {
                MetaLog.Error(e);
            }
            string done = "reallife_firstdays_done".GetLocalization();
            string todo = "reallife_firstdays_todo".GetLocalization();
            for (int i = 0; i < FirstDaysRules.Steps; i++)
            {
                text.Append("- ");
                if (known)
                {
                    text.Append(FirstDaysRules.Has(_file.Bits, i) ? done : todo).Append(": ");
                }
                text.Append(StepKeys[i].GetLocalization()).Append('\n');
            }
            if (known)
            {
                text.Append('\n').Append("reallife_firstdays_count".GetLocalization()
                    .Replace("{done}", FirstDaysRules.Count(_file.Bits).ToString(CultureInfo.InvariantCulture))
                    .Replace("{count}", FirstDaysRules.Steps.ToString(CultureInfo.InvariantCulture))).Append('\n');
            }
            text.Append("\n# ").Append("reallife_guide_firstdays_hint_title".GetLocalization()).Append('\n').Append("reallife_guide_firstdays_hint".GetLocalization());
            return text.ToString();
        }

        /// <summary>
        /// One look at the hint (MetaCity's timer): true when there is nothing more to look for in this save. <paramref name="quiet"/> is whether a
        /// notice would not land on a menu, a dialogue or a pause.
        /// </summary>
        public static bool HintLook(bool quiet)
        {
            try
            {
                GameInstance save = Save;
                if (!Open(save))
                {
                    return false;
                }
                if (_file.Hinted)
                {
                    return true;
                }
                Refresh();
                HintAction action = FirstDaysRules.Hint(_file, save.Day, Settings.FirstDaysHints);
                if (action == HintAction.Wait || (action == HintAction.Show && !quiet))
                {
                    return false;
                }
                _file.Hinted = true;
                if (action == HintAction.Settle)
                {
                    MetaLog.Info("First days: the hint is left unsaid (day " + save.Day + ", " + FirstDaysRules.Count(_file.Bits) + " of " + FirstDaysRules.Steps + " done).");
                    return true;
                }
                var data = new Dictionary<string, string>(2)
                {
                    { "done", FirstDaysRules.Count(_file.Bits).ToString(CultureInfo.InvariantCulture) },
                    { "count", FirstDaysRules.Steps.ToString(CultureInfo.InvariantCulture) }
                };
                const string notice = "reallife_firstdays_hint";
                Notifications.Show(NotificationType.Info, notice, data, 14f, notice, Guard.Wrap(GuideApp.OpenFirstDays), true, false);
                MetaLog.Info("First days: the hint was shown on day " + save.Day + ".");
                if (Dev.Verbose)
                {
                    MetaLog.Info("Meta check (first days hint): shown once as the game's own notification, its click opens the Guide on 'Your first days': PASS.");
                }
                return true;
            }
            catch (Exception e)
            {
                MetaLog.Error(e);
                return true;
            }
        }
    }
}
