using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The tests of products at work for clients (Options > Tests): an offer now, the first offer signed, and a month of the first deal gone by.
    /// Each works when pressed or says why not. COST: a click.
    /// </summary>
    public sealed partial class TechDirector
    {
        private bool DeployTestReady()
        {
            if (!_deployOn || !_firmsOn || Save == null)
            {
                Notifications.ShowError("reallife_dep_test_off");
                return false;
            }
            ReadFirms(Save.Day);
            return true;
        }

        /// <summary>An offer for the first product of the player's that a client would take, now.</summary>
        public void TestDeployOffer()
        {
            if (!DeployTestReady())
            {
                return;
            }
            int day = Save.Day;
            DeployInputsFor(day);
            Product weak = null;
            for (int i = 0; i < _deployInputs.Count; i++)
            {
                DeployInput input = _deployInputs[i];
                if (!DeployRules.Eligible(input.P, day) || DeployRules.Lanes(input.Firm) == 0)
                {
                    continue;
                }
                Deployment d = DeployRules.OfferNow(_deploy, input, _deployOwn, day, _firmsFile.GovHold);
                if (d != null)
                {
                    _deployNotes.Add(new DeployNote { Deal = d.Id, Kind = DeployRules.NoteOffered, Day = day });
                    for (int k = 0; k < _deployNotes.Count; k++)
                    {
                        DeployTell(_deployNotes[k]);
                    }
                    _deployNotes.Clear();
                    ChangedTech();
                    return;
                }
                weak = weak ?? input.P;
            }
            Notifications.Show(NotificationType.Warning, weak != null ? "reallife_dep_test_weak" : "reallife_dep_test_none", Data("product", weak != null ? weak.Name : string.Empty,
                "features", DeployCatalogue.MinFeatures.ToString(CultureInfo.InvariantCulture)), 10f);
        }

        /// <summary>The first offer waiting is signed as it stands: a flat licence, plain.</summary>
        public void TestDeploySign()
        {
            if (!DeployTestReady())
            {
                return;
            }
            for (int i = 0; i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (d.Open && Save.Day <= d.OfferEnd && DeploySign(d.Id, 0, 0, 0, out string key, out string[] pairs))
                {
                    Notifications.Show(NotificationType.Success, key, Data(pairs), 10f);
                    return;
                }
            }
            Notifications.Show(NotificationType.Warning, "reallife_dep_test_no_offer", Data(), 10f);
        }

        /// <summary>The next piece of rival news the markets hold for a client is told now: the paper's story for tomorrow and a listed client's share price.</summary>
        public void TestDeployRival()
        {
            if (!DeployTestReady())
            {
                return;
            }
            SectorFile world = DeployWorld;
            if (world == null)
            {
                Notifications.ShowError("reallife_dep_test_rival_off");
                return;
            }
            for (int k = 0; k < 800; k++)
            {
                if (DeployRules.RivalNews(world, _deploy, Save.Day + k, out DeployRivalNews news))
                {
                    RivalProduct r = DeployRivalTell(world, news, Save.Day);
                    Notifications.Show(NotificationType.Info, "reallife_dep_test_rival_done", Data("client", news.ClientName, "rival", r != null ? r.Called : string.Empty), 10f);
                    ChangedTech();
                    return;
                }
            }
            Notifications.Show(NotificationType.Warning, "reallife_dep_test_rival_none", Data(), 10f);
        }

        /// <summary>A month of the first deal at work goes by: it is billed and judged as a month's end would.</summary>
        public void TestDeployMonth()
        {
            if (!DeployTestReady())
            {
                return;
            }
            for (int i = 0; i < _deploy.Deals.Count; i++)
            {
                Deployment d = _deploy.Deals[i];
                if (!d.Running)
                {
                    continue;
                }
                int month = FirmsCatalogue.MonthDays;
                d.Start -= month;
                d.End -= month;
                d.LastBilled -= month;
                d.PayDay -= month;
                DeployRun(Save.Day);
                Product p = _firmsFile.ProductOf(d.ProductId);
                Notifications.Show(NotificationType.Info, "reallife_dep_test_month_done", Data("client", d.ClientName, "product", p != null ? p.Name : string.Empty,
                    "amount", TechText.Cents(Level(d.Owed)), "day", d.PayDay.ToString(CultureInfo.InvariantCulture), "perf", DeployViews.Ten(d.Perf)), 10f);
                return;
            }
            Notifications.Show(NotificationType.Warning, "reallife_dep_test_no_deal", Data(), 10f);
        }
    }
}
