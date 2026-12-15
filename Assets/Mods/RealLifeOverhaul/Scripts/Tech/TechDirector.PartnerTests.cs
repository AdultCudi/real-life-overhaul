using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Partnerships' entries in Options, Tests, each on the player's own firms and for real, and each saying in a notice why it cannot run: a partnership signed now (the best partner that can
    /// be asked for the first product that can take one, on the usual terms, the partner's yes taken as given, the fee and any advance booked), a month of a partnership settled now (thirty days
    /// of the product's last day's takings and costs through the share), the first partnership ended now (the notice skipped, what was not earned back given back), and one of the city's
    /// alliances or backings started now. COST: a click; nothing per frame.
    /// </summary>
    public sealed partial class TechDirector
    {
        private static readonly CultureInfo PartnerTestInv = CultureInfo.InvariantCulture;

        // Partnerships running with a save, or false with a notice that says why not.
        private bool PartnerTestReady()
        {
            if (_partnersOn && Save != null && _firmsFile != null)
            {
                return true;
            }
            Notifications.Show(NotificationType.Warning, PartnerWanted ? "reallife_tech_partner_test_not_ready" : "reallife_tech_partner_test_off", null, 8f);
            return false;
        }

        // True when the options ask for partnerships (whether or not the save has the sector running yet).
        private static bool PartnerWanted => Settings.TechPartners && SectorWanted;

        /// <summary>A partnership signed now on the first product that can take one: the best partner that can be asked, the usual terms, the roll skipped, the fee and any advance booked.</summary>
        public void TestPartnerSign()
        {
            try
            {
                if (!PartnerTestReady())
                {
                    return;
                }
                int day = Save.Day;
                for (int i = 0; i < _firmsFile.Products.Count; i++)
                {
                    Product p = _firmsFile.Products[i];
                    FirmPlace firm = PartnerProduct(p) && _partners.DealFor(p.Id) == null ? FirmOf(p.Place) : null;
                    if (firm == null)
                    {
                        continue;
                    }
                    int n = PartnerCandidates(firm, p, day);
                    for (int k = 0; k < n; k++)
                    {
                        PartnerChoice x = _partnerChoices[k];
                        if (!x.Open)
                        {
                            continue;
                        }
                        var at = new PartnerApproach { Place = p.Place, ProductId = p.Id, Kind = x.Kind, Who = x.Who, Day = day };
                        PartnerTerms terms = PartnerTerms.Default;
                        bool done = PartnerSign(at, p, firm, PartnerGameOf(p), x.Name, terms, x.Odds, TechBridges.SkillNow(TalentCatalogue.Law), out string key, out string[] pairs);
                        PartnerApproach waiting = done ? _partners.ApproachOf(p.Place) : null;
                        if (waiting != null && waiting.ProductId == p.Id)
                        {
                            _partners.Approaches.Remove(waiting);   // a partner that waited at the desk for this product is answered by the deal, not left beside it
                        }
                        Notifications.Show(done ? NotificationType.Success : NotificationType.Warning, key, Data(pairs), 10f);
                        return;
                    }
                }
                Notifications.Show(NotificationType.Warning, "reallife_tech_partner_test_no_product", null, 8f);
            }
            catch (Exception e)
            {
                Fault("the partnerships' test", e);
            }
        }

        /// <summary>A month of the first partnership settled now: thirty days of the product's last day's takings, hosting and marketing through the share, booked as a day's are.</summary>
        public void TestPartnerMonth()
        {
            try
            {
                if (!PartnerTestReady())
                {
                    return;
                }
                if (_partners.Deals.Count == 0)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_tech_partner_test_no_deal", null, 8f);
                    return;
                }
                Partnership d = _partners.Deals[0];
                Product p = _firmsFile.ProductOf(d.ProductId);
                FirmPlace firm = p != null ? FirmOf(d.Place) : null;
                if (firm == null)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_tech_partner_test_no_deal", null, 8f);
                    return;
                }
                long takings = p.Last.Takings, hosting = p.Last.Hosting, marketing = p.Last.Marketing;
                GameDev g = PartnerGameOf(p);
                if (g != null)
                {
                    takings = g.Launched >= 0 ? g.Net / Math.Max(30, Save.Day - g.Launched) : 0;   // a game's average day since it launched
                    hosting = g.Launched >= 0 ? g.Spent / Math.Max(30, Save.Day - g.Launched) / 10 : 0;
                    marketing = 0;
                }
                if (takings <= 0 && hosting <= 0 && marketing <= 0)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_tech_partner_test_no_takings", Data("product", p.Name), 8f);
                    return;
                }
                long paid = d.Paid, back = d.Recouped, carried = d.Carried;
                PartnerSettle(firm, d, takings * 30, hosting * 30, marketing * 30, Prices.Level, Save.Day - 1);
                Logger?.Info("Tech check (partner month, day " + Save.Day + "): " + d.Called + " on " + p.Name + ", paid " + (d.Paid - paid).ToString(PartnerTestInv) + ", earned back "
                             + (d.Recouped - back).ToString(PartnerTestInv) + ", carried " + (d.Carried - carried).ToString(PartnerTestInv) + " (cents at the start's prices): PASS");
                Notifications.Show(NotificationType.Success, "reallife_tech_partner_test_month_done", Data("partner", d.Called, "product", p.Name,
                    "paid", TechText.Cents(Level(d.Paid - paid)), "back", TechText.Cents(Level(d.Recouped - back)), "carried", TechText.Cents(Level(d.Carried - carried))), 10f);
                ChangedTech();
            }
            catch (Exception e)
            {
                Fault("the partnerships' test", e);
            }
        }

        /// <summary>
        /// The first partnership ended now, as the question would end it with the notice skipped: what the advance has not earned back is given back, and it is refused when the wallet cannot
        /// cover that.
        /// </summary>
        public void TestPartnerEnd()
        {
            try
            {
                if (!PartnerTestReady())
                {
                    return;
                }
                if (_partners.Deals.Count == 0)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_tech_partner_test_no_deal", null, 8f);
                    return;
                }
                Partnership d = _partners.Deals[0];
                long owed = Level(d.Owed);
                if (owed > VentureGame.Cash)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_tech_partner_note_calloff_cash", Data("partner", d.Called, "amount", TechText.Cents(owed)), 8f);
                    return;
                }
                PartnerEnds(d, PartnerEnd.Called, Save.Day);   // tells the player what ended and what was given back
            }
            catch (Exception e)
            {
                Fault("the partnerships' test", e);
            }
        }

        /// <summary>One of the city's alliances or backings started now, as the daily roll would start one with the roll skipped, and told as it is.</summary>
        public void TestPartnerAlly()
        {
            try
            {
                if (!PartnerTestReady())
                {
                    return;
                }
                if (!RivalryOn)
                {
                    Notifications.Show(NotificationType.Warning, "reallife_tech_partner_test_no_city", null, 8f);
                    return;
                }
                int day = Save.Day;
                FillWorld(day);
                _world.Told.Clear();
                if (!RivalryRules.AllyNow(_world, day))
                {
                    Notifications.Show(NotificationType.Warning, "reallife_tech_partner_test_ally_none", null, 8f);
                    return;
                }
                RivalryAlly a = _rival.Allies[_rival.Allies.Count - 1];
                for (int i = 0; i < _world.Told.Count; i++)
                {
                    RivalTold(_world.Told[i]);
                }
                Logger?.Info("Tech check (city alliances, test): " + (a.Kind == RivalryCatalogue.AllyAlliance ? "an alliance" : "a backing") + " of " + CompanyName(a.Company)
                             + " began on day " + day + ": PASS");
                Notifications.Show(NotificationType.Success, "reallife_tech_partner_test_ally_done", Data("company", CompanyName(a.Company)), 8f);
                ChangedTech();
            }
            catch (Exception e)
            {
                Fault("the partnerships' test", e);
            }
        }
    }
}
