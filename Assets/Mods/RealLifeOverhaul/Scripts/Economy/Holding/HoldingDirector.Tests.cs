using System;
using UI.Notification;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// The director's part for the test tools (Options, Tests): each puts one thing in place and opens the app on it. The group as it was before the first test is kept for "put the
    /// group back"; money moved after a test is real.
    /// </summary>
    public sealed partial class HoldingDirector
    {
        private const string NoneBefore = "none";       // the line kept when the save had no group before the tests
        private const int TestLoss = 4000;              // a day's loss of each pooled business in the strain test, at the start's prices
        private bool _skipRequirements;                 // a test drafted the incorporation without the requirements

        private bool TestReady(string test)
        {
            if (Save == null || !ModState.Loaded)
            {
                TestRefusals.Tell(Logger, test, TestRefusal.NotLoaded);
                return false;
            }
            if (!Settings.Economy || !Settings.EconomyHolding || _broken || !_running)
            {
                TestRefusals.Tell(Logger, test, TestRefusal.FeatureOff);
                return false;
            }
            return true;
        }

        // The group as it is before a test tool first changes it, kept once to be put back.
        private void BeforeTest()
        {
            if (_beforeTests == null)
            {
                _beforeTests = HoldingRules.WorthKeeping(_file) ? HoldingStore.Write(_file) : NoneBefore;
            }
        }

        private void TestDone(string what, int tab)
        {
            Logger?.Warn("Holding test: " + what + ".");   // asked for by a button: written whether or not diagnostics are on
            Changed();
            HoldingGame.Tell(NotificationType.Info, "reallife_hold_test_done", HoldingGame.Data("what", what), () => Open(tab));
            Open(tab);
        }

        private void TestGuard(string test, Action work)
        {
            try
            {
                ReadGame(Save.Day);
                work();
            }
            catch (Exception e)
            {
                Fault("a test (" + test + ")", e);
            }
        }

        /// <summary>Makes the group now: skips the requirements and the fee, seats it at the first HQ and takes every business of the player's in, in the pool.</summary>
        public void TestMake()
        {
            if (!TestReady("Holding make"))
            {
                return;
            }
            TestGuard("make", () =>
            {
                HoldingHq hq = BestHq();
                if (hq == null)
                {
                    TestRefusals.TellKey(Logger, "Holding make", "reallife_hold_test_no_hq");
                    return;
                }
                BeforeTest();
                HoldingFile f = Make();
                int day = Save.Day;
                if (HoldingRules.NeedsFounding(f))
                {
                    HoldingRules.Seat(f, hq.Place, day);
                    f.Add(LogKind.Incorporated, day, hq.Name, 0);
                }
                f.LastDay = day;
                int joined = 0;
                for (int i = 0; i < _biz.Count && f.Subs.Count < HoldingCatalogue.SubsMost; i++)
                {
                    HoldingBiz b = _biz[i];
                    if (f.Sub(b.Place) == null && HoldingRules.Register(f, b.Place, b.Name, b.Culture, day, Math.Max(0, b.Profit30 * 2), HowCame.Own, true) != null)
                    {
                        joined++;
                        f.Add(LogKind.Joined, day, b.Name);
                    }
                }
                Sync(day, false);
                TestDone(HoldingText.T("reallife_hold_test_made", "n", Num(f.Subs.Count), "joined", Num(joined), "hq", hq.Name), TabCompanies);
            });
        }

        /// <summary>Drafts the incorporation now whatever the requirements say, so that the paper can be signed at the HQ's desk.</summary>
        public void TestDraft()
        {
            if (!TestReady("Holding draft"))
            {
                return;
            }
            TestGuard("draft", () =>
            {
                HoldingHq hq = BestHq();
                if (hq == null)
                {
                    TestRefusals.TellKey(Logger, "Holding draft", "reallife_hold_test_no_hq");
                    return;
                }
                if (!HoldingRules.NeedsFounding(_file))
                {
                    TestRefusals.TellKey(Logger, "Holding draft", "reallife_hold_note_signed_already");
                    return;
                }
                BeforeTest();
                HoldingFile f = Make();
                _skipRequirements = true;
                HoldingRules.DraftIncorporate(f, hq.Place, hq.Name, Save.Day, HoldingGame.Level);
                TestDone(HoldingText.T("reallife_hold_test_drafted", "hq", hq.Name), TabDeals);
            });
        }

        /// <summary>Runs one day of the pool now: yesterday's results are read and added to the ledger, the cover and the strain are worked out, switches are made.</summary>
        public void TestPool()
        {
            if (!TestReady("Holding pool"))
            {
                return;
            }
            TestGuard("pool", () =>
            {
                if (_file == null || !_file.Seated)
                {
                    TestRefusals.TellKey(Logger, "Holding pool", "reallife_hold_test_no_group");
                    return;
                }
                BeforeTest();
                int day = Save.Day;
                Sync(day, false);
                GroupDay o = HoldingRules.StepDay(_file, day);
                TestDone(HoldingText.T("reallife_hold_test_pooled", "pool", HoldingGame.Money(o.Pool), "result", HoldingGame.Money(o.Result), "n", Num(o.Pooled)), TabOverview);
            });
        }

        /// <summary>Runs fourteen days of loss through the pool, so that the group is strained.</summary>
        public void TestStrain()
        {
            if (!TestReady("Holding strain"))
            {
                return;
            }
            TestGuard("strain", () =>
            {
                if (_file == null || !_file.Seated || _file.Subs.Count == 0)
                {
                    TestRefusals.TellKey(Logger, "Holding strain", "reallife_hold_test_no_group");
                    return;
                }
                BeforeTest();
                HoldingFile f = _file;
                int day = Save.Day;
                long loss = PriceRules.At(TestLoss, HoldingGame.Level);
                bool began = false, was = f.Strained;
                for (int d = 0; d < HoldingCatalogue.StrainDays; d++)
                {
                    for (int i = 0; i < f.Subs.Count; i++)
                    {
                        f.Subs[i].Seen = true;
                        f.Subs[i].Result = -loss;
                    }
                    began |= HoldingRules.StepDay(f, day + d).StrainBegan;
                }
                if (began)
                {
                    f.Add(LogKind.Strained, day, string.Empty, f.Pool30());
                }
                string said = began ? "reallife_hold_test_strained" : was ? "reallife_hold_test_strained_already" : "reallife_hold_test_strained_not";   // what the days did, not what was hoped
                TestDone(HoldingText.T(said, "pool", HoldingGame.Money(f.Pool30()), "days", Num(HoldingCatalogue.StrainDays)), TabOverview);
            });
        }

        /// <summary>Holds the board now with the integrate course and a town hall, as if it had been sat at the desk.</summary>
        public void TestBoard()
        {
            if (!TestReady("Holding board"))
            {
                return;
            }
            TestGuard("board", () =>
            {
                if (_file == null || !_file.Seated)
                {
                    TestRefusals.TellKey(Logger, "Holding board", "reallife_hold_test_no_group");
                    return;
                }
                if (!HoldingRules.HasBoard(_file))
                {
                    TestRefusals.TellKey(Logger, "Holding board", "reallife_hold_desk_board_why_one");
                    return;
                }
                BeforeTest();
                _file.NextBoard = Save.Day;
                if (BoardSession(_file.HqPlace, string.Empty, 0, 0, out string key, out string[] pairs))
                {
                    HoldingGame.Tell(NotificationType.Info, key, HoldingGame.Data(pairs), () => Open(TabOverview));
                    TestDone(HoldingText.T("reallife_hold_test_boarded"), TabOverview);
                }
                else
                {
                    TestRefusals.TellKey(Logger, "Holding board", key);
                }
            });
        }

        /// <summary>Puts the group back as it was before the first test tool: the line as it stood, or no group.</summary>
        public void TestBack()
        {
            if (Save == null || !ModState.Loaded)
            {
                TestRefusals.Tell(Logger, "Holding back", TestRefusal.NotLoaded);
                return;
            }
            if (!_running || _broken)
            {
                TestRefusals.Tell(Logger, "Holding back", TestRefusal.FeatureOff);
                return;
            }
            try
            {
                string before = _beforeTests;
                _beforeTests = null;
                _skipRequirements = false;
                if (before == null)
                {
                    TestRefusals.TellKey(Logger, "Holding back", "reallife_hold_test_nothing_back");
                    return;
                }
                if (before == NoneBefore)
                {
                    _file = null;
                    _lineGone = true;
                }
                else
                {
                    HoldingFile back = HoldingStore.Read(before, out _);
                    if (back == null)
                    {
                        TestRefusals.TellKey(Logger, "Holding back", "reallife_hold_test_nothing_back");
                        return;
                    }
                    back.LastDay = Save.Day;
                    _file = back;
                }
                ReadGame(Save.Day);
                Sync(Save.Day, false);
                TestDone(HoldingText.T("reallife_hold_test_restored"), TabOverview);
            }
            catch (Exception e)
            {
                Fault("a test (back)", e);
            }
        }

        /// <summary>For the save tools: the group's part stops, and starts again by itself if the option is on.</summary>
        public void StopAll()
        {
            try
            {
                StandDown("the save tools asked", true, true);
            }
            catch (Exception e)
            {
                Fault("the save tools", e);
            }
        }

        /// <summary>For the save tools: the save's line has been removed, and so is what was read from it.</summary>
        public void Forget()
        {
            try
            {
                StandDown("the save's line was removed", false, false);
            }
            catch (Exception e)
            {
                Fault("the save tools", e);
            }
            _file = null;
            _lineGone = false;
            _beforeTests = null;
            _skipRequirements = false;
        }
    }
}
