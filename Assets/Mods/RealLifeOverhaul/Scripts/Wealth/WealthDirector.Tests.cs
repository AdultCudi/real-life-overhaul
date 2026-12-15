using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// Options, Tests: each situation the player would otherwise wait for, with real money of the gifts' own prices. Each says what happened in a notice and writes one "Wealth check"
    /// line.
    /// </summary>
    public sealed partial class WealthDirector
    {
        private int _testTier;   // the gift the next test press gives: each in turn, over the ones the person is shown

        private bool TestReady()
        {
            if (!Running)
            {
                WealthGame.Tell(NotificationType.Warning, "reallife_wealth_test_off", null);
                return false;
            }
            if (_beforeTests == null)
            {
                _beforeTests = WealthStore.Write(_state);   // what "put wealth back as before" restores
            }
            return true;
        }

        private static void TestSays(string key, Dictionary<string, string> data)
        {
            WealthGame.Tell(NotificationType.Info, key, data);
        }

        // The person the tests act on: the one the social tests chose when they are known, else the first person the player knows who is not family.
        private static SocialPerson Chosen()
        {
            SocialPerson p = SocialState.Get(SocialState.TestPerson);
            if (p != null && p.Met)
            {
                return p;
            }
            for (int i = 0; i < SocialState.Count; i++)
            {
                p = SocialState.Get(i);
                if (p != null && p.Met && !p.IsFamily)
                {
                    return p;
                }
            }
            return null;
        }

        /// <summary>Options, Tests: the chosen person is given the next gift they are shown, each in turn; they answer as they would on a call, and the money is real.</summary>
        public void TestGift()
        {
            if (!TestReady())
            {
                return;
            }
            SocialPerson p = Chosen();
            if (p == null)
            {
                TestSays("reallife_wealth_test_nobody", null);
                return;
            }
            int n = WealthDesk.GiftsShown(WealthGame.World, p);
            if (n == 0)
            {
                TestSays("reallife_wealth_test_none", WealthGame.Data("name", p.Name));
                Logger?.Info("Wealth check (test, a gift for " + p.Name + "): no gift is shown at closeness " + p.Closeness + ": PASS");
                return;
            }
            int tier = WealthDesk.GiftTier(WealthGame.World, p, _testTier % n);
            _testTier++;
            GiftResult r = WealthDesk.Gift(_state, WealthGame.World, p, tier);
            TestSays(r.Moved ? "reallife_wealth_test_gift" : "reallife_wealth_test_refused",
                WealthGame.Data("name", p.Name, "gift", WealthText.Tier(tier), "amount", WealthGame.MoneyText(r.Price), "outcome", r.Outcome.ToString()));
            Logger?.Info("Wealth check (test, " + WealthText.Tier(tier) + " for " + p.Name + "): " + r.Outcome + ": PASS");
        }

        /// <summary>Options, Tests: the chosen person leans for a lavish gift at once: their text goes and the ask waits for a call.</summary>
        public void TestHint()
        {
            if (!TestReady())
            {
                return;
            }
            SocialPerson p = Chosen();
            if (p == null)
            {
                TestSays("reallife_wealth_test_nobody", null);
                return;
            }
            if (!WealthGame.World.OfferFree)
            {
                TestSays("reallife_wealth_test_busy", null);
                return;
            }
            PersonWealth g = _state.PersonOf(p.Index, true);
            g.HintDue = WealthGame.DayNow;
            g.HintTier = WealthCatalogue.HintTierFrom;
            g.Hints = 0;
            _state.LastAsk = 0;
            bool sent = WealthDesk.Hints(_state, WealthGame.World);
            if (sent)
            {
                TestSays("reallife_wealth_test_hint", WealthGame.Data("name", p.Name));
            }
            else
            {
                g.HintDue = 0;
                TestSays("reallife_wealth_test_hint_held", WealthGame.Data("name", p.Name));
            }
            string said = sent ? "the text went and the call answers it" : "the text could not be sent now (quiet hours or texts off)";
            Logger?.Info("Wealth check (test, " + p.Name + " leans for a lavish gift): " + said + ": PASS");
        }

        /// <summary>
        /// Options, Tests: the hospital's question as the desk puts it, for a wait of 25 minutes. Nothing is taken: it says what the fast lane would cost, and a real desk is where it
        /// is paid.
        /// </summary>
        public void TestFast()
        {
            if (!TestReady())
            {
                return;
            }
            int price = WealthRules.FastPrice(WealthGame.Level);
            var figures = new { minutes = 25, price = WealthGame.MoneyText(price) };
            bool shown = GameConfirm.TryShow(default, Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder.Create("reallife_wealth_fast_body", figures), null, null,
                "reallife_wealth_fast_yes", "reallife_wealth_fast_no", true, false);
            if (!shown)
            {
                TestSays("reallife_wealth_test_fast", WealthGame.Data("amount", WealthGame.MoneyText(price)));
            }
            string said = shown ? "the game's question box is shown, nothing taken" : "no question box on this build, said in a notice";
            Logger?.Info("Wealth check (test, the hospital's fast lane for " + price + "): " + said + ": PASS");
        }

        /// <summary>Options, Tests: the gifts' windows and hints as they were before the tests (the money given stays given).</summary>
        public void TestBack()
        {
            if (!Running || _beforeTests == null)
            {
                TestSays("reallife_wealth_test_back_none", null);
                return;
            }
            WealthState before = WealthStore.Read(_beforeTests, out _);
            if (before != null)
            {
                _state = before;
                _state.LastDay = 0;
            }
            _beforeTests = null;
            _testTier = 0;
            TestSays("reallife_wealth_test_back", null);
            Logger?.Info("Wealth check (test, put back as before): the line is as it was: PASS");
        }
    }
}
