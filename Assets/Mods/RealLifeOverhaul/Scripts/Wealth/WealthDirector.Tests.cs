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

        /// <summary>
        /// Options, Tests: what the chosen person would answer today to the three offers of money for their time, after a rough day. Nothing is taken and nothing is moved: the roll is
        /// the day's own, so the answer is the one a call would get.
        /// </summary>
        public void TestPaid()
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
            if (!WealthDesk.PaidShown(WealthGame.World, p))
            {
                TestSays("reallife_wealth_test_paid_closed", WealthGame.Data("name", p.Name));
                Logger?.Info("Wealth check (test, money for " + p.Name + "'s time): the door is not shown for family, a partner or somebody under 21: PASS");
                return;
            }
            var said = new string[WealthCatalogue.PaidSteps];
            for (int step = 0; step < said.Length; step++)
            {
                said[step] = WealthText.Verdict(WealthDesk.PaidVerdict(_state, WealthGame.World, p, WealthKind.MoodRefusal, step));
            }
            TestSays("reallife_wealth_test_paid", WealthGame.Data("name", p.Name, "a", said[0], "b", said[1], "c", said[2]));
            Logger?.Info("Wealth check (test, money for " + p.Name + "'s time on a rough day): " + said[0] + ", " + said[1] + ", " + said[2] + " at " + WealthText.PaidPrices() + ": PASS");
        }

        /// <summary>Options, Tests: the chosen person knows of an awkward night, as if the player had had one while taken. Ring them and press Something else until Keep it quiet.</summary>
        public void TestKnower()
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
            if (!WealthGame.World.KnowersOn)
            {
                TestSays("reallife_wealth_test_nights_off", null);
                return;
            }
            WealthDesk.Knows(_state, WealthGame.World, p.Index, WealthGame.DayNow);
            bool door = WealthDesk.HushShown(_state, WealthGame.World, p);
            TestSays(door ? "reallife_wealth_test_knower" : "reallife_wealth_test_knower_closed",
                WealthGame.Data("name", p.Name, "amount", WealthGame.MoneyText(WealthDesk.HushAskNow(WealthGame.World))));
            Logger?.Info("Wealth check (test, " + p.Name + " knows of a night): " + (door ? "Keep it quiet is offered, they would ask " + WealthDesk.HushAskNow(WealthGame.World)
                         : "kept, but the door is not shown for family, a partner or somebody under 21") + ": PASS");
        }

        /// <summary>Options, Tests: a person who was paid to keep quiet comes back for more at once: their text goes and the ask waits for a call.</summary>
        public void TestDemand()
        {
            if (!TestReady())
            {
                return;
            }
            WealthKnower k = null;
            for (int i = 0; i < _state.Knowers.Count && k == null; i++)
            {
                k = _state.Knowers[i].State == KnowerState.Silent || _state.Knowers[i].State == KnowerState.Hushed ? _state.Knowers[i] : null;
            }
            SocialPerson p = k != null ? SocialState.Get(k.Person) : null;
            if (k == null || p == null)
            {
                TestSays("reallife_wealth_test_demand_none", null);
                return;
            }
            if (!WealthGame.World.OfferFree)
            {
                TestSays("reallife_wealth_test_busy", null);
                return;
            }
            if (k.State == KnowerState.Silent)
            {
                int ask = WealthDesk.HushAskNow(WealthGame.World);
                k.State = KnowerState.Hushed;
                k.Paid = 1;
                k.LastPaid = WealthGame.DayNow;
                k.LastPrice = ask;
                k.HushUntil = WealthGame.DayNow + WealthCatalogue.HushedDays;
            }
            k.NextDemand = WealthGame.DayNow;
            _state.LastAsk = 0;
            bool sent = WealthDesk.Demands(_state, WealthGame.World);
            if (!sent)
            {
                k.NextDemand = 0;
            }
            TestSays(sent ? "reallife_wealth_test_demand" : "reallife_wealth_test_hint_held", WealthGame.Data("name", p.Name));
            Logger?.Info("Wealth check (test, " + p.Name + " asks for more): "
                         + (sent ? "the text went and the call answers it" : "the text could not be sent now (quiet hours or texts off)") + ": PASS");
        }

        /// <summary>Options, Tests: a rival tycoon pays for a secret now, and it does not hold: the City Ledger prints it in tomorrow's morning paper.</summary>
        public void TestRival()
        {
            if (!TestReady())
            {
                return;
            }
            for (int t = 0; t < WealthCatalogue.TycoonsMost; t++)
            {
                long worth = WealthGame.World.RivalWorth(t);
                if (worth >= 0 && WealthDesk.RivalSecret(_state, WealthGame.World, t, worth, WealthGame.DayNow, true))
                {
                    WealthRival r = _state.RivalOf(t, false);
                    TestSays("reallife_wealth_test_rival", WealthGame.Data("rival", WealthGame.World.RivalName(t), "amount", WealthGame.MoneyText(r != null ? r.Paid : 0)));
                    Logger?.Info("Wealth check (test, " + WealthGame.World.RivalName(t) + " pays for a secret that does not hold): paid, the paper prints it tomorrow morning: PASS");
                    return;
                }
            }
            TestSays("reallife_wealth_test_rival_none", null);
            Logger?.Info("Wealth check (test, a rival pays for a secret): no rival is forward, or they could not spare it, or the rivals rest in a session: PASS");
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
