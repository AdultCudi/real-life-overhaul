using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using BAModAPI;
using UI.Notification;
using UI.Smartphone.Apps.BizMan;

namespace RealLifeOverhaul.Economy.PricePage
{
    /// <summary>
    /// Options > Tests > Check the lowest price: the game's own BizMan opened on the player's businesses in turn at its Pricing tab (the
    /// way a click on a business in its list does, as BizPaceTest does) until one shows a good that can be tried. There a good has its
    /// price put one step under the lowest for a moment, as an edit does, one look is made, and what the row carries is put against the
    /// game: the figure on the row's model, the figure its cell shows and, where the good's usual price lets it be judged, that the row
    /// is neither yellow nor red. The price is put back and the menu closed. A notice says PASS or FAIL, or why nothing was tried: the
    /// option is off, the RLO interface is on (its page reads the game's figure itself), the game build lacks a member, a business's
    /// Settings tab holds unsaved changes, or no business of the player's has a priced good. The test changes no price for good. Costs
    /// nothing unless pressed; the opens are spread over frames, one at a time.
    /// </summary>
    public static class PricePageTest
    {
        private const int Most = 6;          // businesses tried at most
        private const int WaitFrames = 40;   // frames the game is given to build the rows of a page it has just opened
        private static bool _running;

        /// <summary>Starts the test; a second press while it runs does nothing.</summary>
        public static void Run()
        {
            try
            {
                if (_running)
                {
                    return;
                }
                if (!ModState.Loaded || SaveGameManager.Current == null)
                {
                    TestRefusals.Tell(PricePageWatch.Logger, "Lowest price", TestRefusal.NotLoaded);
                    return;
                }
                if (!Settings.PricePageLive)
                {
                    TestRefusals.Tell(PricePageWatch.Logger, "Lowest price", TestRefusal.FeatureOff);
                    return;
                }
                if (Ui.UiDirector.On)
                {
                    TestRefusals.TellKey(PricePageWatch.Logger, "Lowest price", "reallife_price_page_test_kit");
                    return;
                }
                if (GameContract.PricePagePart.Off)
                {
                    TestRefusals.TellKey(PricePageWatch.Logger, "Lowest price", "reallife_price_page_test_build", GameContract.PricePagePart.Why);
                    return;
                }
                if (PricePageGame.Unsaved())
                {
                    TestRefusals.TellKey(PricePageWatch.Logger, "Lowest price", "reallife_perf_test_bizman_unsaved");
                    return;
                }
                _running = true;
                Meta.MetaUi.Instance.Run(Routine());
            }
            catch (Exception e)
            {
                _running = false;
                PricePageWatch.Logger?.Error(e);
            }
        }

        private static IEnumerator Routine()
        {
            var places = new List<Address>(Most);
            PricePageGame.TrialResult result = null;
            string why = "no business of yours has a priced good on its Pricing tab";
            bool wasOpen = PricePageGame.MenuOpen;
            try
            {
                PricePageGame.Businesses(places, Most);
                for (int i = 0; i < places.Count && result == null; i++)
                {
                    Address place = places[i];
                    if (!Do(() => PricePageGame.OpenPricing(place)))
                    {
                        why = "BizMan would not open";
                        break;
                    }
                    bool built = false;
                    for (int f = 0; f < WaitFrames && !built; f++)
                    {
                        yield return null;
                        built = PricePageGame.Built(place);
                    }
                    if (built)
                    {
                        string reason = null;
                        Do(() => result = PricePageGame.Trial(PricePageGame.Open(), out reason));
                        if (result == null && reason != null)
                        {
                            why = reason;
                        }
                    }
                }
            }
            finally
            {
                _running = false;
                if (!wasOpen)
                {
                    Do(PricePageGame.CloseMenu);   // the menu is closed as found
                }
            }
            Report(result, places.Count, why);
        }

        private static bool Do(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception e)
            {
                PricePageWatch.Logger?.Error(e);
                return false;
            }
        }

        private static void Report(PricePageGame.TrialResult result, int tried, string why)
        {
            try
            {
                if (result == null)
                {
                    TestRefusals.TellKey(PricePageWatch.Logger, "Lowest price", "reallife_price_page_test_none", why + ", " + tried + " business(es) opened");
                    return;
                }
                bool ok = result.Right;
                string mark = result.MarkJudged ? (result.MarkClear ? ", no yellow or red mark" : ", still marked") : ", the mark not judged";
                PricePageWatch.Logger?.Info("Lowest price check (the pricing page): the row's figure was " + F(result.Shown) + " and its cell showed " + result.Text
                                            + ", the game held " + F(result.Held) + " (" + result.Wanted + ")" + mark + (ok ? ": PASS." : result.Moved ? ": FAIL (the row was not put right)."
                                            : ": FAIL (the game's lowest stayed at " + F(result.Before) + ", so this business takes no part and nothing was proved)."));
                var data = new Dictionary<string, string>(2)
                {
                    { "shown", result.Text ?? F(result.Shown) },
                    { "held", result.Wanted }
                };
                Notifications.Show(ok ? NotificationType.Success : NotificationType.Error, ok ? "reallife_price_page_test_pass" : "reallife_price_page_test_fail", data, 10f, null, null, true, false);
            }
            catch (Exception e)
            {
                PricePageWatch.Logger?.Error(e);
            }
        }

        private static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
