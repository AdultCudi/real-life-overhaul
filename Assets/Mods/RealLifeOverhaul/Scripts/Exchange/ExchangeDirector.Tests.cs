using UI.Notification;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>
    /// Part of the Exchange House's director: the five entries of Options > Tests. Each works when pressed, or says in a notice why it cannot. Pressed by
    /// hand, never per frame.
    /// </summary>
    public sealed partial class ExchangeDirector
    {
        /// <summary>Test: the game's destination set at the Exchange House, with its address in a notice, or why there is no building.</summary>
        public void TestGo()
        {
            if (!Ready())
            {
                return;
            }
            if (GoThere())
            {
                ExchangeText.Toast(NotificationType.Info, ExchangeText.T("reallife_xh_go_set", "address", HouseName()), 10f);
                Logger?.Info("Exchange check (go): the destination is set at " + HouseName() + ": PASS.");
                return;
            }
            bool housed = _office.Building != null;   // Ready() holds the office: with a building it was the game that would not take the destination
            ExchangeText.Toast(NotificationType.Warning, housed ? ExchangeText.T("reallife_xh_go_none", "address", HouseName()) : ExchangeText.T("reallife_xh_test_none"), 10f);
            Logger?.Warn(housed ? "Exchange check (go): the game would not take a destination at " + HouseName() + ", the reason the app gives: FAIL."
                : "Exchange check (go): no building holds the Exchange House, so no destination was set: FAIL.");
        }

        /// <summary>Test: the desk's list opened wherever the player stands, as the door's button would.</summary>
        public void TestDesk()
        {
            if (!Ready())
            {
                return;
            }
            if (!OpenDesk())
            {
                ExchangeText.Toast(NotificationType.Warning, ExchangeText.T("reallife_xh_desk_fallback"), 8f);
            }
        }

        /// <summary>Test: the house held away (every app button returns to its paper), or given back; pressed again to give it back.</summary>
        public void TestHold()
        {
            if (!Ready())
            {
                return;
            }
            bool away = !_office.Held;
            _office.Hold(away);
            ExchangeText.Toast(away ? NotificationType.Warning : NotificationType.Success, ExchangeText.T(away ? "reallife_xh_test_held" : "reallife_xh_test_given_back"), 10f);
            Logger?.Info("Exchange check (hold): the house is " + (away ? "held away; every paper is signed in its app" : "given back; the apps send the player to the desk") + ": PASS.");
            Crowds();
        }

        /// <summary>Test: a listing day held at the door for this hour (the crowd of a first listing), or cleared; pressed again to clear it.</summary>
        public void TestListingDay()
        {
            if (!Ready())
            {
                return;
            }
            _testDay = !_testDay;
            Crowds();
            if (_testDay && _crowdKey == 0)
            {
                _testDay = false;   // no door to hold a crowd at: the house is held away, or has no building or pavement
                ExchangeText.Toast(NotificationType.Warning, ExchangeText.T("reallife_xh_test_day_none"), 10f);
                return;
            }
            if (_testDay)
            {
                int squares = CrowdSquares, asked = ExchangeRules.CrowdSquareCount(_crowdKey);
                string text = ExchangeText.T("reallife_xh_test_day_on", "made", squares.ToString(), "asked", asked.ToString());
                ExchangeText.Toast(squares > 0 ? NotificationType.Info : NotificationType.Warning, text, 10f);
                return;
            }
            ExchangeText.Toast(NotificationType.Info, ExchangeText.T("reallife_xh_test_day_off"), 8f);
        }

        /// <summary>Test: the house's one-line check in the log and a notice: where it stands, the way papers are signed, the desk's lines and the register.</summary>
        public void TestCheck()
        {
            if (!Ready())
            {
                return;
            }
            ExchangeWay way = _office.Way;
            bool read = false;
            string lines = _desk != null ? _desk.Survey(out read) : "no desk";
            bool pass = way == ExchangeWay.Desk && read && _office.Building != null;
            string line = "Exchange check (house): " + HouseName() + " (" + (_office.AtHome ? "its permanent building" : "meanwhile") + "), the way is '"
                          + ExchangeRules.WayWords(way) + "', the desk's lines: " + lines + ", the crowd " + CrowdSquares + " square(s): " + (pass ? "PASS" : "FAIL") + ".";
            if (pass)
            {
                Logger?.Info(line);
            }
            else
            {
                Logger?.Warn(line);
            }
            string key = pass ? "reallife_xh_test_check_pass" : "reallife_xh_test_check_fail";
            ExchangeText.Toast(pass ? NotificationType.Success : NotificationType.Error, ExchangeText.T(key, "address", HouseName(), "lines", lines, "way", ExchangeRules.WayWords(way)), 12f);
        }

        private bool Ready()
        {
            if (_loaded && _office != null)
            {
                return true;
            }
            ExchangeText.Toast(NotificationType.Warning, ExchangeText.T("reallife_xh_test_not_running"), 6f);
            return false;
        }
    }
}
