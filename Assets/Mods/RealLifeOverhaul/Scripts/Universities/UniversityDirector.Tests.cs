using System;
using System.Text;
using RealLifeOverhaul.Schools;
using UI.Notification;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The universities' test entries (Options > Tests), one for each main step of the player's own: what an academy lacks for a charter, a charter now (the terms and
    /// the fee left out for the test), a results day now, a term board and a graduation day due at the desk, and putting everything back. Each works from wherever
    /// the player is, writes one "Universities check (...)" line with PASS or FAIL and says in a notice what it did or why not. The state before the first test is
    /// kept for "put the universities back".
    /// </summary>
    public sealed partial class UniversityDirector
    {
        // Why a test cannot run now, said in a notice; false when it can.
        private static bool Refused(string test, bool needsAcademy, bool needsCharter)
        {
            if (UniversityGame.Loading || Instance == null)
            {
                TestRefusals.Tell(Logger, test, TestRefusal.NotLoaded);
                return true;
            }
            if (!Settings.PrivateUniversity)
            {
                TestRefusals.Tell(Logger, test, TestRefusal.FeatureOff);
                return true;
            }
            if (!_loaded || !ReferenceEquals(_save, SaveGameManager.Current))
            {
                Load();
            }
            if (_unread || _broken)
            {
                TestRefusals.TellKey(Logger, test, UniversityText.TestUnread, _unread ? "its line in this save cannot be read" : "it was switched off after a fault");
                return true;
            }
            string needs = Needs();
            if (needs != null)
            {
                TestRefusals.TellKey(Logger, test, needs, "something it needs is off");
                return true;
            }
            if (!Instance._running)
            {
                Instance.Slow();
            }
            if (needsAcademy && Read(true).Count == 0)
            {
                TestRefusals.TellKey(Logger, test, UniversityText.TestNoAcademy, "the player has no academy");
                return true;
            }
            if (needsCharter && FirstChartered() == null)
            {
                TestRefusals.TellKey(Logger, test, UniversityText.TestNoCharter, "no academy of the player's holds a charter");
                return true;
            }
            return false;
        }

        private static UniFile FirstChartered()
        {
            for (int i = 0; i < _state.Files.Count; i++)
            {
                if (_state.Files[i].Active && _state.Files[i].Gone == 0 && AcademyOf(_state.Files[i].Place, true) != null)
                {
                    return _state.Files[i];
                }
            }
            return null;
        }

        // The state as it is before a test first changes it, kept once to be put back.
        private static void BeforeTest()
        {
            if (_beforeTests == null)
            {
                _beforeTests = UniversityStore.Write(_state);
            }
        }

        private static void Done(string line, bool pass, string what)
        {
            line += ": " + (pass ? "PASS" : "FAIL");
            if (pass)
            {
                Logger?.Info(line);
            }
            else
            {
                Logger?.Warn(line);
            }
            UniversityGame.Tell(pass ? NotificationType.Info : NotificationType.Warning, pass ? UniversityText.TestDone : UniversityText.TestFailed, "what", what);
        }

        /// <summary>"Universities: what does my academy lack": each academy of the player's against the terms of a charter, said in a notice and the log.</summary>
        public static void TestLack()
        {
            const string test = "Universities lack";
            try
            {
                if (Refused(test, true, false))
                {
                    return;
                }
                var t = new StringBuilder(300);
                var said = new StringBuilder(200);
                var all = Read(true);
                for (int i = 0; i < all.Count; i++)
                {
                    UniAcademy a = all[i];
                    CharterNeed need = Need(a);
                    string line = a.Name + ": " + (need == CharterNeed.None ? UniversityText.T("reallife_university_test_met") : UniversityText.T(NeedKey(need)));
                    t.Append(i > 0 ? "; " : string.Empty).Append(a.Name).Append(" is open ").Append(a.OpenDays).Append(" days with ").Append(a.Staff).Append(" staff, lacks ").Append(need);
                    said.Append(i > 0 ? " " : string.Empty).Append(line);
                }
                Done("Universities check (lack): " + t, true, said.ToString());
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>"Universities: charter my academy now": the first academy of the player's made a university at once, its terms and fee left out for the test.</summary>
        public static void TestCharter()
        {
            const string test = "Universities charter";
            try
            {
                if (Refused(test, true, false))
                {
                    return;
                }
                BeforeTest();
                var all = Read(true);
                UniAcademy pick = null;
                for (int i = 0; i < all.Count && pick == null; i++)
                {
                    pick = _state.Charter(all[i].Place) == null ? all[i] : null;
                }
                pick = pick ?? all[0];
                UniFile f = Found(pick, (int)UniFocus.Teaching);
                Done("Universities check (charter): " + pick.Name + " chartered for the test with " + f.Staff + " staff, " + f.Students + " students of " + UniversityRules.PlacesOpen(f)
                     + " places, " + f.Waiting + " turned away", f.Active, pick.Name);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>"Universities: results day now": the first university's results worked out at once, Standing moved and the player told, as on the day itself.</summary>
        public static void TestResults()
        {
            const string test = "Universities results";
            try
            {
                if (Refused(test, true, true))
                {
                    return;
                }
                BeforeTest();
                UniFile f = FirstChartered();
                UniAcademy a = AcademyOf(f.Place, true);
                ReadAcademy(f, a, UniversityBridges.TeachingNow());
                UniDayFlags flags = UniversityRules.ResultsDayFor(f, UniversityGame.Day, UniversityGame.Year);
                ResultsTold(f, a, flags);
                Written();
                Done("Universities check (results day): " + a.Name + ": " + f.Results + "% against " + f.Earned + " earned, " + UniversityText.Accreditation(f.Accreditation) + ", " + flags
                     + ", Standing " + UniversityText.Move(UniversityRules.StandingOf(f)), f.Results >= 0 && f.Results <= 100, a.Name);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>"Universities: a term board and a graduation day now": both made due at the desk of the first university, and the way there set.</summary>
        public static void TestBoard()
        {
            const string test = "Universities board";
            try
            {
                if (Refused(test, true, true))
                {
                    return;
                }
                BeforeTest();
                UniFile f = FirstChartered();
                UniAcademy a = AcademyOf(f.Place, true);
                int day = UniversityGame.Day, year = UniversityGame.Year;
                f.BoardTerm = -1;
                f.GraduatedYear = 0;
                if (f.ResultsOn <= 0 || day - f.ResultsOn >= UniversityRules.GraduationDays)
                {
                    f.ResultsOn = day;
                    f.Year = Math.Max(1, SchoolRules.YearOf(day, year));
                }
                if (f.Audit == f.Year)
                {
                    f.Audit = 0;
                }
                Written();
                UniversityGame.Route(a);
                bool pass = UniversityRules.BoardDue(f, day, year) && UniversityRules.GraduationOpen(f, day);
                Done("Universities check (board): " + a.Name + ": the term board and graduation day are due at its desk (board " + UniversityRules.BoardDue(f, day, year) + ", graduation "
                     + UniversityRules.GraduationOpen(f, day) + ")", pass, a.Name);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>"Universities: put everything back": the state as it was before the first test (the run's end puts it back too).</summary>
        public static void TestBack()
        {
            const string test = "Universities back";
            try
            {
                if (UniversityGame.Loading || Instance == null)
                {
                    TestRefusals.Tell(Logger, test, TestRefusal.NotLoaded);
                    return;
                }
                if (!_loaded || !ReferenceEquals(_save, SaveGameManager.Current))
                {
                    Load();
                }
                if (_beforeTests == null)
                {
                    Done("Universities check (back): nothing had been changed by a test", true, UniversityText.T(UniversityText.TestBack));
                    return;
                }
                UniState before = UniversityStore.Read(_beforeTests, out _);
                if (before == null)
                {
                    TestRefusals.TellKey(Logger, test, UniversityText.TestUnread, "the line kept before the tests could not be read");
                    return;
                }
                _state = before;
                _beforeTests = null;
                GameInstance save = SaveGameManager.Current;
                save?.modData?.Remove(UniversityStore.TestKey);
                Written();
                Done("Universities check (back): the universities as they were before the tests (" + Describe() + ")", true, UniversityText.T(UniversityText.TestBack));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}
