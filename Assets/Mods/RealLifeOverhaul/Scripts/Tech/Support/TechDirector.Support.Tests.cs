using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The tests of the support companies (Options > Tests): a product handed to a support company, the pool's figures as they stand, an offer now, the first offer signed, and the money between
    /// the player's own firms. Each works when pressed or says why not. COST: a click.
    /// </summary>
    public sealed partial class TechDirector
    {
        private bool SupportTestReady()
        {
            if (!_supportOn || !_firmsOn || Save == null)
            {
                Notifications.ShowError("reallife_sup_test_off");
                return false;
            }
            ReadFirmsNow();
            return true;
        }

        private FirmPlace SupportTestFirm()
        {
            SupportFirms(_supFirms);
            return _supFirms.Count > 0 ? _supFirms[0] : null;
        }

        private static void SupportTestSay(string key, params string[] pairs) => Notifications.Show(NotificationType.Info, key, Data(pairs), 10f);

        /// <summary>The first product on sale that can be handed over is handed to the first support company, at the service level it has.</summary>
        public void TestSupportHand()
        {
            if (!SupportTestReady())
            {
                return;
            }
            FirmPlace to = SupportTestFirm();
            if (to == null)
            {
                Notifications.ShowError("reallife_sup_test_nofirm");
                return;
            }
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                if (SupportTakes(p) && SupportHand(p.Id, to.File.Place))
                {
                    SupportTestSay("reallife_sup_test_handed", "product", p.Name, "firm", to.File.Name, "level", TechText.T(LevelKey(_support.RecOf(p.Id).Level)));
                    return;
                }
            }
            Notifications.ShowError("reallife_sup_test_noproduct");
        }

        /// <summary>The pool of the first support company as it is shared out now (the pages' own figures), without changing anything.</summary>
        public void TestSupportPool()
        {
            if (!SupportTestReady())
            {
                return;
            }
            FirmPlace f = SupportTestFirm();
            if (f == null)
            {
                Notifications.ShowError("reallife_sup_test_nofirm");
                return;
            }
            _supFresh = false;   // worked out again from the teams as they were just read
            SupportPool pool = SupportPoolAt(f.File.Place);
            long capacity = pool != null ? pool.Capacity : SupportRules.Capacity(f.Team, SupportCatalogue.ModeSteady), demand = pool != null ? pool.Demand : 0;
            SupportTestSay("reallife_sup_test_pool_said", "firm", f.File.Name, "capacity", TechText.Whole(capacity / 1000), "demand", TechText.Whole(demand / 1000),
                           "cover", TechText.Mille(pool != null ? pool.Cover : 1000), "agents", FirmsRules.PeopleText(f.Team.AgentDays));
        }

        /// <summary>An offer for the first support company with a team, now, told as the day tells it.</summary>
        public void TestSupportOffer()
        {
            if (!SupportTestReady())
            {
                return;
            }
            FirmPlace f = SupportTestFirm();
            if (f == null)
            {
                Notifications.ShowError("reallife_sup_test_nofirm");
                return;
            }
            SupportProviders();
            int at = ProviderAt(f.File.Place);
            SupportContract c = at >= 0 ? SupportRules.OfferNow(_support, _sectorOn ? _sector : null, _supProviders[at], Save.Day) : null;
            if (c == null)
            {
                Notifications.ShowError("reallife_sup_test_nooffer");
                return;
            }
            SupportNote(new SupportDay.Note { Kind = SupportDay.NoteOffer, Contract = c.Id, Place = c.Place });
            SupportChanged();
        }

        /// <summary>The first open offer is signed for a year as it stands.</summary>
        public void TestSupportSign()
        {
            if (!SupportTestReady())
            {
                return;
            }
            for (int i = 0; i < _support.Contracts.Count; i++)
            {
                SupportContract c = _support.Contracts[i];
                if (c.Open)
                {
                    if (!SupportSign(c.Id, 1, c.Level, out string key, out string[] pairs))
                    {
                        Notifications.Show(NotificationType.Warning, key, Data(pairs), 10f);
                    }
                    return;
                }
            }
            Notifications.ShowError("reallife_sup_test_nooffer_open");
        }

        /// <summary>What the last day of the support companies booked: the fees the player's makers paid against what their support companies received (the two must be the same sum).</summary>
        public void TestSupportMoney()
        {
            if (!SupportTestReady())
            {
                return;
            }
            if (_supMoneyDay < 0)
            {
                Notifications.ShowError("reallife_sup_test_noday");   // nothing is booked until a day has ended since the save was loaded
                return;
            }
            Notifications.Show(_supPaid == _supBack ? NotificationType.Info : NotificationType.Warning, "reallife_sup_test_money_said",
                               Data("day", _supMoneyDay.ToString(CultureInfo.InvariantCulture), "fees", TechText.Cents(_supPaid), "back", TechText.Cents(_supBack),
                                    "net", TechText.Cents(_supBack - _supPaid), "charges", TechText.Cents(_supCharged), "bills", TechText.Cents(_supOutside)), 10f);
        }
    }
}
