using System;
using System.Text;
using RealLifeOverhaul.Schools;
using UI.Notification;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The universities' test entries (Options > Tests), one for each main step: what an academy lacks for a charter, a charter now (the terms and the fee left out for
    /// the test), a results day now (the league ranked, the paper's pieces noted), a term board and a graduation day due at the desk, the league's census, Ashford
    /// Institute chartered now, and putting everything back. Each works from wherever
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
            UniversityLeague.Ensure(_state);   // a save just loaded has the league only from the next day's pass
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

        /// <summary>
        /// "Universities: results day now": the first university's results worked out at once, ranked against the league's last results, Standing moved and the
        /// player told, as on the day itself.
        /// </summary>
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
                ReadAcademy(f, a, UniversityBridges.TeachingNow(), UniversityBridges.FeederNow());
                int day = UniversityGame.Day, year = UniversityGame.Year;
                UniDayFlags flags = UniversityRules.MarkOf(f, day, year);
                int rank = UniversityRules.RankOf(_state, f, out int count);
                flags |= UniversityRules.Settle(f, rank, count);
                UniversityRules.AddNews(_state, day + 1, UniversityLeague.NewsOwn, f.Place, f.Results, rank, count);
                ResultsTold(f, a, flags);
                Written();
                Done("Universities check (results day): " + a.Name + ": " + f.Results + "% against " + f.Earned + " earned, " + rank + " of " + count + " in the league, "
                     + UniversityText.Accreditation(f.Accreditation) + ", " + flags + ", Standing " + UniversityText.Move(UniversityRules.StandingOf(f)),
                    f.Results >= 0 && f.Results <= 100 && rank >= 1 && rank <= count, a.Name);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>"Universities: the league census": every university of the city and of the player's, its students against its places, its fee, its results and its place.</summary>
        public static void TestLeague()
        {
            const string test = "Universities league";
            try
            {
                if (Refused(test, false, false))
                {
                    return;
                }
                var t = new StringBuilder(500);
                int pool = UniversityRules.Pool(UniversityBridges.StudentsNow()), seated = 0, offered = 0;
                bool pass = _state.League != null && _state.League.Length == UniversityLeague.Count;
                for (int i = 0; pass && i < UniversityLeague.Count + _state.Files.Count; i++)
                {
                    UniFile f = i < UniversityLeague.Count ? _state.League[i] : _state.Files[i - UniversityLeague.Count];
                    string name = i < UniversityLeague.Count ? UniversityText.LeagueName(i) : NameOf(f.Place);
                    int rank = UniversityRules.RankOf(_state, f, out int count);
                    t.Append(i > 0 ? "; " : string.Empty).Append(name).Append(' ');
                    if (!f.Active)
                    {
                        t.Append("not chartered");
                        continue;
                    }
                    t.Append(f.Students).Append('/').Append(UniversityRules.PlacesOpen(f)).Append(" students, fee ").Append(f.Fee).Append(", staff ").Append(f.Staff)
                        .Append(", results ").Append(f.Results).Append(", place ").Append(rank).Append(" of ").Append(count);
                    seated += f.Students;
                    offered += UniversityRules.PlacesOpen(f);
                    pass &= f.Students >= 0 && f.Students <= UniversityRules.PlacesOpen(f) && f.Name >= 0 && f.Name <= 1000;
                }
                Done("Universities check (league): pool " + pool + ", " + seated + " seated of " + offered + " places" + (UniversityGame.InSession ? " (a Going Public session)" : string.Empty)
                     + ": " + t, pass, UniversityText.T(UniversityText.TestLeague));
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>"Universities: open Ashford Institute now": the trust that founds it charters it at once (its terms are the same function's), then its students are admitted.</summary>
        public static void TestOpen()
        {
            const string test = "Universities open";
            try
            {
                if (Refused(test, false, false))
                {
                    return;
                }
                BeforeTest();
                UniFile f = _state.League[UniversityLeague.Ashford];
                string name = UniversityText.LeagueName(UniversityLeague.Ashford);
                if (f.Active)
                {
                    Done("Universities check (open): " + name + " is chartered already, with " + f.Students + " students", true, name);
                    return;
                }
                int day = UniversityGame.Day;
                UniversityLeague.Open(_state, UniversityLeague.Ashford, day);
                f = _state.League[UniversityLeague.Ashford];
                var apps = new int[UniversityLeague.Count];
                UniversityLeague.Market(_state, UniversityRules.Pool(UniversityBridges.StudentsNow()), UniversityGame.InSession, apps, new int[_state.Files.Count]);
                UniversityRules.Admit(f, apps[UniversityLeague.Ashford], SchoolRules.TermOf(day, UniversityGame.Year));
                Written();
                Done("Universities check (open): " + name + " chartered for the test with " + f.Staff + " staff, " + f.Students + " students of " + UniversityRules.PlacesOpen(f) + " places",
                    f.Active && f.Students >= 0, name);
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
