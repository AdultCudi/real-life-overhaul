using System;
using System.Collections.Generic;
using System.Globalization;
using BAModAPI;
using UI.Notification;
using UI.Smartphone.Apps.BizMan;

namespace RealLifeOverhaul.Economy.PricePage
{
    /// <summary>
    /// Options > Tests > Check the lowest price: with BizMan's Pricing tab open, a good on view has its price put under the lowest for a
    /// moment as an edit does, one look is made, and the figure the row carries is put against the game's. The price is put back at once.
    /// A notice says PASS or FAIL, or why nothing was tried. Costs nothing unless pressed.
    /// </summary>
    public static class PricePageTest
    {
        /// <summary>Runs the test.</summary>
        public static void Run()
        {
            try
            {
                if (!ModState.Loaded || SaveGameManager.Current == null)
                {
                    TestRefusals.Tell(PricePageWatch.Logger, "Lowest price", TestRefusal.NotLoaded);
                    return;
                }
                BizManBusiness business = PricePageGame.Open();
                if (business == null)
                {
                    TestRefusals.TellKey(PricePageWatch.Logger, "Lowest price", "reallife_price_page_test_none");
                    return;
                }
                if (!PricePageGame.Trial(business, out float held, out float shown, out string why))
                {
                    TestRefusals.TellKey(PricePageWatch.Logger, "Lowest price", "reallife_price_page_test_none", why);
                    return;
                }
                bool ok = !PricePageRules.Differs(shown, held);
                PricePageWatch.Logger?.Info("Lowest price check (the pricing page): the row carried " + shown.ToString("0.00", CultureInfo.InvariantCulture) + ", the game held "
                                            + held.ToString("0.00", CultureInfo.InvariantCulture) + (ok ? ": PASS." : ": FAIL (the row was not put right)."));
                var data = new Dictionary<string, string>(2)
                {
                    { "shown", shown.ToString("0.00", CultureInfo.InvariantCulture) },
                    { "held", held.ToString("0.00", CultureInfo.InvariantCulture) }
                };
                Notifications.Show(ok ? NotificationType.Success : NotificationType.Error, ok ? "reallife_price_page_test_pass" : "reallife_price_page_test_fail", data, 10f, null, null, true, false);
            }
            catch (Exception e)
            {
                PricePageWatch.Logger?.Error(e);
            }
        }
    }
}
