using System;
using System.Collections.Generic;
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

        /// <summary>The first product on sale that is not a support company's is handed to the first support company, at standard service.</summary>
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

        /// <summary>The pool of the first support company as it would be shared out now, without changing anything.</summary>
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
            var items = new List<SupportItem>(8);
            long demand = 0;
            int cut = SupportRules.Cut(f.Crew, false);
            for (int i = 0; i < _support.Recs.Count; i++)
            {
                SupportRec r = _support.Recs[i];
                Product p = _firmsFile.ProductOf(r.Product);
                if (p == null || r.Place != f.File.Place || !p.Live)
                {
                    continue;
                }
                long d = SupportRules.Demand(FirmsRules.TicketsMilli(p), r.Level, cut);
                items.Add(new SupportItem { Kind = 0, Id = p.Id, Segment = p.Segment, Level = r.Level, Demand = d });
                demand += d;
            }
            SupportDesk desk = _support.DeskAt(f.File.Place, false);
            long capacity = SupportRules.Capacity(f.Crew, false);
            SupportRules.Allocate(items, capacity, desk != null ? desk.Policy : 0);
            long given = 0;
            for (int i = 0; i < items.Count; i++)
            {
                given += items[i].Given;
            }
            SupportTestSay("reallife_sup_test_pool_said", "firm", f.File.Name, "capacity", TechText.Whole(capacity / 1000), "demand", TechText.Whole(demand / 1000),
                           "cover", TechText.Mille(demand <= 0 ? 1000 : (int)(given * 1000 / demand)), "agents", TechText.Whole(f.Crew.Agents));
        }

        /// <summary>An offer for the first support company with a team, now.</summary>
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
            SupportTestSay("reallife_sup_test_offered", "client", c.Name, "firm", f.File.Name, "level", TechText.T(LevelKey(c.Level)), "fee", TechText.Cents(Level(c.Fee)));
            ChangedTech();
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

        /// <summary>What yesterday's day of the support companies booked between the player's firms, and that it nets to nothing in the group.</summary>
        public void TestSupportMoney()
        {
            if (!SupportTestReady())
            {
                return;
            }
            long fees = 0, charges = 0, bills = 0;
            for (int i = 0; i < _supDay.Fees.Count; i++)
            {
                fees += _supDay.Fees[i].Cents;
            }
            for (int i = 0; i < _supDay.Charges.Count; i++)
            {
                charges += _supDay.Charges[i].Cents;
            }
            for (int i = 0; i < _supDay.Bills.Count; i++)
            {
                bills += _supDay.Bills[i].Cents;
            }
            SupportTestSay("reallife_sup_test_money_said", "day", _supDay.Day.ToString(CultureInfo.InvariantCulture), "fees", TechText.Cents(Level(fees)), "charges", TechText.Cents(Level(charges)),
                           "bills", TechText.Cents(Level(bills)), "net", TechText.Cents(0));
        }
    }
}
