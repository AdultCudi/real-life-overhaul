using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BAModAPI;
using Localizor;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The player's company names file: where it is (RealLifeOverhaul/RealNames/RealNames.txt in the game's data folder), the one place
    /// that reads or makes it, and the three things on the options page that touch it: the switch, the button that makes it and opens its
    /// folder, and the button that reads it again. The mod ships no company name of any real company: the file is the only source of one,
    /// it stays on the player's machine, and what it gives is told only on screen (<see cref="RealNamesBook"/>). Read at each load (behind
    /// the loading screen), on the button and when the option is switched on; never polled, never watched. The one Game file of the feature;
    /// the rules are <see cref="RealNamesRules"/>. Cost: nothing per frame (a file of at most 128 KB read a few times a session).
    /// </summary>
    public static class RealNamesGame
    {
        public static IModLogger Logger;

        private const string FileName = "RealNames.txt";
        private const string SampleText =
            "[Tech]\nSample Company One | SMP1\nSample Company Two | SMP2\nSample Company Three\n"
            + "[Listed]\nSample Company Four | SMP4\nSample Company Five\nSample Company Six\nSample Company Seven\nSample Company Eight\n"
            + "[Names]\n";   // what the test puts in memory in place of the file: made-up names only

        private static bool _emptySaid;    // said this session that there is no file
        private static bool _sample;       // the test's sample stands in place of the file
        private static bool _hooked;
        private static Action _register;   // Wiring.RealNamesLinks.Register: Core names no feature's table
        private static int _readers;       // times the file was read (the checks and the log)
        private static readonly List<string> NoticeKeys = new List<string>(8);
        private const string RefusedKey = "reallife_real_names_refused";   // the notice that quotes a refused line, left as the player wrote it
        private static Action<NotificationType, string, Dictionary<string, string>, float, string, Action, bool, bool> _onNotice;   // made once: it is put on and taken off the game's event
        private static Action<NotificationType, string, Dictionary<string, string>, float, string, Action, bool, bool> _noticeSeen;

        /// <summary>persistentDataPath/RealLifeOverhaul/RealNames; main thread only, as the engine answers it nowhere else.</summary>
        public static string Folder => Path.Combine(Application.persistentDataPath, "RealLifeOverhaul", "RealNames");

        /// <summary>The names file's whole path.</summary>
        public static string FilePath => Path.Combine(Folder, FileName);

        /// <summary>The file's size in kilobytes for the Guide's fact: the most it is read to.</summary>
        public static int MostKilobytes => RealNamesRules.MostBytes / 1024;

        /// <summary>When the game starts, in its main menu: the options page can make the file there, so the companies are made known now, and the file read.</summary>
        internal static void Start(IModLogger logger, Action register)
        {
            _register = register;
            Connect(logger);
        }

        /// <summary>At each city load, behind the loading screen: the companies of the mod made known again (the texts are there now), and the file read.</summary>
        internal static void Connect(IModLogger logger)
        {
            Logger = logger;
            if (!_hooked)
            {
                _hooked = true;
                RealNamesBook.Changed = Told;
            }
            Register();
            Load(false);
        }

        // The companies' names handed to the book by the one place that names the features' tables (Wiring.RealNamesLinks): a name known already is left as it is.
        private static void Register()
        {
            try
            {
                _register?.Invoke();
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
            }
        }

        /// <summary>The mod lets go of the city: the names are put away and the hook taken off.</summary>
        internal static void Disconnect()
        {
            RealNamesBook.Changed = null;
            _hooked = false;
            _sample = false;
            RealNamesBook.Enable(false);
            RealNamesBook.Apply(null);
            Hook(false);
        }

        /// <summary>
        /// The mod's notices say a company by the name the player's file gives it: a handler FIRST on the game's notification event tells the
        /// words of the notice (those of the mod's own keys) before the game's maker or the interface's toast reads them. Only while the option
        /// is on; the notice's words are text on their way to the screen, and the game keeps the list of its own notifications as it is sent.
        /// </summary>
        private static void Hook(bool on)
        {
            if (on)
            {
                _onNotice = _onNotice ?? Guard.Wrap<NotificationType, string, Dictionary<string, string>, float, string, Action, bool, bool>(Noticed);
                EventHold.First(ref Notifications.onShow, _onNotice, ref _noticeSeen);
                return;
            }
            if (_onNotice != null)
            {
                Notifications.onShow = (Action<NotificationType, string, Dictionary<string, string>, float, string, Action, bool, bool>)Delegate.Remove(Notifications.onShow, _onNotice);
            }
            _noticeSeen = null;
        }

        /// <summary>Called as each notice comes (NoticeLook, which is last on the event and hears every one): a handler that something put before ours is put right.</summary>
        internal static void KeepFirst()
        {
            if (_onNotice != null && RealNamesBook.Active)
            {
                EventHold.First(ref Notifications.onShow, _onNotice, ref _noticeSeen);
            }
        }

        private static void Noticed(NotificationType type, string key, Dictionary<string, string> data, float seconds, string duplicate, Action onClick, bool sound, bool track)
        {
            if (!RealNamesBook.Active || data == null || data.Count == 0 || key == null || !key.StartsWith("reallife_", StringComparison.Ordinal))
            {
                return;
            }
            if (key == RefusedKey)
            {
                return;   // it quotes the player's own line: told, it would show the new name where the line holds an original
            }
            NoticeKeys.Clear();
            foreach (string name in data.Keys)
            {
                NoticeKeys.Add(name);
            }
            for (int i = 0; i < NoticeKeys.Count; i++)
            {
                string was = data[NoticeKeys[i]];
                string now = RealNamesBook.Text(was);
                if (!ReferenceEquals(now, was))
                {
                    data[NoticeKeys[i]] = now;   // after the loop over the keys: a dictionary may not change while it is walked
                }
            }
        }

        // The names changed: what the game's own cards, plates and map list hold is written again at the next look.
        private static void Told()
        {
            SpecialNames.Changed();
        }

        /// <summary>The option was switched: on reads the file and says what it took, off puts every original back at once.</summary>
        public static void OptionChanged(bool on)
        {
            Load(on);
        }

        /// <summary>The options page's button "Read the names file again".</summary>
        public static void Reload()
        {
            if (!Settings.RealNames)
            {
                Say(NotificationType.Info, "reallife_real_names_off");
                return;
            }
            _emptySaid = false;
            Load(true);
        }

        /// <summary>
        /// Puts the option's state in and reads the file when it is on: the maps are made again whole and replace the last ones. With the option
        /// off nothing is read and nothing is touched on the disc.
        /// </summary>
        internal static void Load(bool say)
        {
            try
            {
                _sample = false;
                RealNamesBook.Enable(Settings.RealNames);
                Hook(Settings.RealNames);
                if (!Settings.RealNames)
                {
                    RealNamesBook.Apply(null);
                    return;
                }
                string files;
                string text = ReadAll(say, out files);
                if (text == null)
                {
                    RealNamesBook.Apply(null);
                    if ((!_emptySaid || say) && Say(NotificationType.Info, "reallife_real_names_empty"))
                    {
                        _emptySaid = true;   // once a session: not before a notice could be shown
                    }
                    Logger?.Info("Real names: the names file is not there (" + FilePath + "), so every company keeps its name.");
                    return;
                }
                RealNamesResult result = RealNamesRules.Parse(text, RealNamesBook.Origins);
                RealNamesBook.Apply(result);
                Report(result, say, files);
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
            }
        }

        private const int MostJson = 3;   // .json names files read besides the text file: the first three by name, so a stray file cannot swallow a folder

        // The text file and, after it, the pairs of any .json file in the folder of the plain shape {"Original": "New"}, as the lines of one [Names] part. Null when
        // there is neither. files says which were read, for the log and the notice; a .json that is no such object is said (once per press) and left out.
        private static string ReadAll(bool say, out string files)
        {
            files = FileName;
            string text = ReadFile(FilePath);
            string[] json = JsonFiles();
            if (json.Length == 0)
            {
                files = text == null ? string.Empty : FileName;
                return text;
            }
            var all = new StringBuilder(text ?? string.Empty);
            var used = new StringBuilder(text == null ? string.Empty : FileName);
            bool head = false;
            for (int i = 0; i < json.Length; i++)
            {
                string name = Path.GetFileName(json[i]);
                int pairs, left;
                string lines = RealNamesRules.FromJson(ReadFile(json[i]), out pairs, out left);
                if (lines == null)
                {
                    Logger?.Info("Real names: " + name + " is not a file of pairs ({\"Original\": \"New\"}), so it was not read.");
                    if (say)
                    {
                        Say(NotificationType.Warning, "reallife_real_names_json_bad", "file", Cut(name));
                    }
                    continue;
                }
                if (!head)
                {
                    all.Append("\n[Names]\n");   // after the text file's own parts: its line numbers stay the ones the player sees
                    head = true;
                }
                all.Append(lines);
                if (used.Length > 0)
                {
                    used.Append(", ");
                }
                used.Append(name);
                Logger?.Info("Real names: " + name + " gave " + pairs + " pairs" + (left > 0 ? " (" + left + " entries cannot be one)" : string.Empty) + ".");
            }
            files = used.ToString();
            if (files.Length == 0)
            {
                return text;
            }
            return all.ToString();
        }

        private static string Cut(string name)
        {
            return RealNamesRules.Cut(name);
        }

        // The .json files of the names folder, the first three by name; none when the folder is not there.
        private static string[] JsonFiles()
        {
            try
            {
                if (!Directory.Exists(Folder))
                {
                    return new string[0];
                }
                string[] found = Directory.GetFiles(Folder, "*.json");
                Array.Sort(found, StringComparer.OrdinalIgnoreCase);
                if (found.Length > MostJson)
                {
                    Array.Resize(ref found, MostJson);
                }
                return found;
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
                return new string[0];
            }
        }

        // At most the cap's bytes of the file; null when it is not there or cannot be read.
        private static string ReadFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }
                _readers++;
                using (FileStream stream = File.OpenRead(path))
                {
                    int most = RealNamesRules.MostBytes + 4;   // a byte order mark and a little past the cap, so that a file over it is known to be
                    var bytes = new byte[Math.Min(most, (int)Math.Min(stream.Length, int.MaxValue))];
                    int got = 0;
                    while (got < bytes.Length)
                    {
                        int n = stream.Read(bytes, got, bytes.Length - got);
                        if (n <= 0)
                        {
                            break;
                        }
                        got += n;
                    }
                    return Encoding.UTF8.GetString(bytes, 0, got);
                }
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
                return null;
            }
        }

        private static void Report(RealNamesResult r, bool say, string from)
        {
            Logger?.Info("Real names: " + r.Taken + " names taken from " + from + " (" + r.Ranked + " from the lists, " + r.Named + " pairs, " + RealNamesBook.Count + " names and "
                         + RealNamesBook.TickerCount + " tickers changed), " + r.LeftOut + " lines left out (" + r.Refused + " refused, " + r.Unknown + " unknown, " + r.Extra
                         + " beyond the companies)" + (r.TooBig ? ", the file was cut at its size" : string.Empty) + (r.TooMany ? ", the file was cut at its lines" : string.Empty) + ".");
            for (int i = 0; i < r.Log.Count; i++)
            {
                Logger?.Info("Real names: " + r.Log[i]);
            }
            if (Meta.Dev.Verbose)
            {
                bool adds = r.Taken == r.Ranked + r.Named && r.Names.Count <= r.Taken && r.Tickers.Count <= r.Taken;
                Logger?.Info("Real names check (read " + from + "): " + r.Taken + " taken, " + r.Ranked + " from the lists and " + r.Named + " from pairs, " + r.Names.Count + " names and "
                             + r.Tickers.Count + " tickers told, " + r.LeftOut + " lines left out: " + (adds ? "PASS" : "FAIL, the counts do not add up") + ".");
            }
            if (!say)
            {
                return;
            }
            Say(NotificationType.Success, "reallife_real_names_read", "taken", r.Taken.ToString(), "left", r.LeftOut.ToString());
            if (from.IndexOf(".json", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Say(NotificationType.Info, "reallife_real_names_files", "files", from);   // which files the names came from, when it is more than the text file
            }
            if (r.FirstLine > 0)
            {
                Say(NotificationType.Warning, RefusedKey, "line", r.FirstLine.ToString(), "why", Why(r.FirstWhy), "text", r.FirstText);
            }
            if (r.TooBig || r.TooMany)
            {
                Say(NotificationType.Warning, "reallife_real_names_big", "kb", MostKilobytes.ToString(), "lines", RealNamesRules.MostLines.ToString());
            }
        }

        private static string Why(RealNamesWhy why)
        {
            switch (why)
            {
                case RealNamesWhy.Empty: return "reallife_real_names_why_empty".GetLocalization();
                case RealNamesWhy.TooLong: return Fill("reallife_real_names_why_long", "most", RealNamesRules.MostName.ToString());
                case RealNamesWhy.Markup: return "reallife_real_names_why_markup".GetLocalization();
                case RealNamesWhy.Taken: return "reallife_real_names_why_taken".GetLocalization();
                case RealNamesWhy.Ticker: return Fill("reallife_real_names_why_ticker", "most", RealNamesRules.MostTicker.ToString());
                case RealNamesWhy.TickerTaken: return "reallife_real_names_why_ticker_taken".GetLocalization();
                case RealNamesWhy.Holds: return "reallife_real_names_why_holds".GetLocalization();
                case RealNamesWhy.Unknown: return "reallife_real_names_why_unknown".GetLocalization();
                case RealNamesWhy.Extra: return "reallife_real_names_why_extra".GetLocalization();
                default: return string.Empty;
            }
        }

        /// <summary>The options page's button "Your company names file": makes the folder and the file if they are not there, then opens the folder.</summary>
        public static void OpenFolder()
        {
            try
            {
                string folder = Folder;
                if (!Made(folder))
                {
                    Say(NotificationType.Warning, "reallife_real_names_no_folder", "folder", folder);
                    return;
                }
                if (!GigMusicGame.Explore(folder, FilePath))
                {
                    Application.OpenURL(Meta.BugReportRules.FileUrl(folder));
                    Say(NotificationType.Info, "reallife_real_names_path", "path", Meta.BugReportRules.WindowsPath(FilePath));   // the path in words, where the explorer cannot be started
                }
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
            }
        }

        /// <summary>The options page's button "Open the names file": makes the file if there is none, then opens it in the player's own text editor.</summary>
        public static void OpenFile()
        {
            try
            {
                string folder = Folder;
                if (!Made(folder))
                {
                    Say(NotificationType.Warning, "reallife_real_names_no_folder", "folder", folder);
                    return;
                }
                if (!StartFile(FilePath))
                {
                    Application.OpenURL(Meta.BugReportRules.FileUrl(FilePath));
                    Say(NotificationType.Info, "reallife_real_names_path", "path", Meta.BugReportRules.WindowsPath(FilePath));
                }
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
            }
        }

        // The file opened by the system, as a double click would (a try of its own: a machine with no program for .txt files says so by throwing).
        private static bool StartFile(string path)
        {
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor)
            {
                return false;
            }
            try
            {
                using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Meta.BugReportRules.WindowsPath(path)) { UseShellExecute = true }))
                {
                    return true;
                }
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
                return false;
            }
        }

        // The folder, and the file with its note and the whole list of names when there is none; an existing file is never touched.
        private static bool Made(string folder)
        {
            Directory.CreateDirectory(folder);
            if (!Directory.Exists(folder))
            {
                return false;
            }
            string path = Path.Combine(folder, FileName);
            if (!File.Exists(path))
            {
                Register();   // the texts of the tables that are texts are there by now
                string text = RealNamesRules.Template(RealNamesBook.Origins, Note(), "reallife_real_names_head_tech".GetLocalization(),
                    "reallife_real_names_head_listed".GetLocalization(), "reallife_real_names_head_names".GetLocalization(), GroupHead);
                File.WriteAllText(path, text, new UTF8Encoding(true));
            }
            return File.Exists(path);
        }

        private static string Note()
        {
            return Fill("reallife_real_names_readme", "name", RealNamesRules.MostName.ToString(), "ticker", RealNamesRules.MostTicker.ToString(), "kb", MostKilobytes.ToString(),
                "lines", RealNamesRules.MostLines.ToString());
        }

        // A text of the mod with its {words} put in: pairs of a word and what it stands for.
        private static string Fill(string key, params string[] words)
        {
            string text = key.GetLocalization();
            for (int i = 0; i + 1 < words.Length; i += 2)
            {
                text = text.Replace("{" + words[i] + "}", words[i + 1]);
            }
            return text;
        }

        // The heads of the file's groups, each key whole, in the order of RealNamesGroup.
        private static readonly string[] GroupKeys =
        {
            "reallife_real_names_group_0", "reallife_real_names_group_1", "reallife_real_names_group_2", "reallife_real_names_group_3", "reallife_real_names_group_4",
            "reallife_real_names_group_5", "reallife_real_names_group_6", "reallife_real_names_group_7", "reallife_real_names_group_8", "reallife_real_names_group_9",
            "reallife_real_names_group_10"
        };

        private static string GroupHead(RealNamesGroup group)
        {
            int at = (int)group;
            return at >= 0 && at < GroupKeys.Length ? GroupKeys[at].GetLocalization() : group.ToString();
        }

        /// <summary>
        /// Options > Tests: puts a sample of made-up names in memory in place of the file, for the session, and says what to open to see them;
        /// pressed again it takes them away and the file's names (or the originals) come back. Never writes the file.
        /// </summary>
        public static void TestSwap()
        {
            try
            {
                if (_sample)
                {
                    Load(false);
                    Say(NotificationType.Info, "reallife_real_names_test_off");
                    return;
                }
                RealNamesResult result = RealNamesRules.Parse(SampleText, RealNamesBook.Origins);
                RealNamesBook.Enable(true);
                RealNamesBook.Apply(result);
                Hook(true);
                _sample = true;
                Report(result, false, "the sample");
                Say(NotificationType.Info, "reallife_real_names_test_on", "taken", result.Taken.ToString());
            }
            catch (Exception e)
            {
                Meta.MetaLog.Error(e);
            }
        }

        // A notice from this feature, when the game can show one (the options page is also open in the main menu).
        private static bool Say(NotificationType type, string key, params string[] words)
        {
            if (Notifications.onShow == null || Notifications.onShow == _onNotice)
            {
                return false;   // none, or only this feature's own handler on it (the main menu): the game has nobody to show a notice yet, and the hint is kept for the city
            }
            Dictionary<string, string> data = null;
            if (words != null && words.Length > 1)
            {
                data = new Dictionary<string, string>(words.Length / 2);
                for (int i = 0; i + 1 < words.Length; i += 2)
                {
                    data[words[i]] = words[i + 1];
                }
            }
            Notifications.Show(type, key, data, 9f, null, null, true, false);
            return true;
        }

        /// <summary>Times the file was read since the mod started: the checks use it to prove the file is not read while the option is off.</summary>
        internal static int Reads => _readers;
    }
}
