using System;
using System.Collections.Generic;
using BAModAPI;
using Localizor;
using UI.Notification;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The player's broadband company in the game (rules: BroadbandRules): founded and dug from the app, its days and months
    /// booked at the headquarters, running costs tax deductible and capital not. Run by UtilitiesDirector; nothing per frame.
    /// </summary>
    public sealed class BroadbandCompany
    {
        public static IModLogger Logger;

        private const string Salaries = "ba:transactioncategory_salaryexpenses", Marketing = "ba:transactioncategory_marketing", Licensing = "ba:transactioncategory_licensingfees";

        private readonly UtilitiesDirector _director;
        private int _warnedDay = -1;
        private readonly List<string> _ids = new List<string>(24);

        public BroadbandCompany(UtilitiesDirector director)
        {
            _director = director;
        }

        private UtilitiesState State => _director.State;

        /// <summary>A save is left: the day the missing headquarters was told is forgotten, as the next save's days begin again.</summary>
        public void Reset()
        {
            _warnedDay = -1;
        }

        /// <summary>The company of this save; null while no save is running.</summary>
        public Network Network => State != null ? State.Network : null;

        /// <summary>The end game's share today, also set on the network: 0 with the option off; an earlier company phases in.</summary>
        public int ScaleNow()
        {
            Network n = Network;
            if (n == null)
            {
                return 0;
            }
            int today = UtilitiesGame.Today, before = n.ScaleFrom;
            n.ScaleFrom = EndScaleRules.From(Settings.EndScale, before, today, n.Running);
            if (EndScaleRules.Begins(before, n.ScaleFrom, today))
            {
                UtilitiesText.Toast(NotificationType.Info, UtilitiesText.T("reallife_endscale_note_phase", "what", UtilitiesText.T("reallife_endscale_what_broadband"),
                    "days", EndScaleRules.PhaseDays.ToString()), 14f);
                Logger?.Info("Utilities: the end game's scale begins to come in for the broadband company on day " + today + ", over " + EndScaleRules.PhaseDays + " days.");
            }
            n.Scale = EndScaleRules.Share(Settings.EndScale, n.ScaleFrom, today);
            return n.Scale;
        }

        /// <summary>The morning: the networks dug by today open, and the company as a provider is brought up to date.</summary>
        public void Morning(int today)
        {
            Network n = Network;
            ScaleNow();
            Discover();
            if (n != null && n.Exists)
            {
                for (int d = 0; d < n.Count; d++)
                {
                    if (n.Digging(d) && n.ReadyDay(d) <= today)
                    {
                        UtilitiesText.Toast(NotificationType.Success, UtilitiesText.T("reallife_bb_toast_open", "district", District(n, d)), 12f);
                        Logger?.Info("Utilities: the broadband network in " + n.Id[d] + " opened (ready on day " + n.ReadyDay(d) + ").");
                    }
                }
                BroadbandRules.Finish(n, today);
            }
            BroadbandRules.Apply(n, today);
        }

        /// <summary>
        /// A district the catalogue does not list (one a free update added to the city) given a place in the network the first morning it is in the loaded city: sized by the
        /// homes and businesses the population counts there and distanced from the nearest district the catalogue lists, both kept in the save so the district's network
        /// costs the same from then on. A later district the population cannot measure gets the catalogue's default size and the usual cost per connection.
        /// </summary>
        public void Discover()
        {
            Network n = Network;
            if (n == null || n.Count >= Network.Slots || !UtilitiesGame.CityDistricts(_ids))
            {
                return;
            }
            Func<string, int> homes = UtilitiesBridges.Homes;
            Func<string, float[]> middle = UtilitiesBridges.Middle;
            for (int i = 0; i < _ids.Count && n.Count < Network.Slots; i++)
            {
                string id = _ids[i];
                if (n.IndexOf(id) >= 0)
                {
                    continue;
                }
                int count = homes != null ? homes(id) : -1;
                float[] at = middle != null ? middle(id) : null;
                int far = at != null && at.Length >= 2 ? BroadbandRules.FarShare(BroadbandRules.NearestMetres(at[0], at[1])) : 1000;
                int place = n.Register(id, BroadbandRules.SizeFromHomes(count), far);
                if (place < 0)
                {
                    continue;
                }
                BroadbandRules.Seed(n, place);
                Logger?.Info("Utilities: a district the network had no place for, " + id + ", is now place " + place + ": " + n.Size[place] + " connection(s) at the start's prices ("
                             + (count > 0 ? count + " homes and businesses counted" : "none counted, the default") + "), " + n.Far[place] + " thousandths of the usual cost each for its distance.");
            }
        }

        /// <summary>Each district's homes and businesses against the anchor day's, read before the rules run (the living population; nothing with none).</summary>
        public void Peopled()
        {
            Network n = Network;
            if (n == null)
            {
                return;
            }
            Func<string, int> people = UtilitiesBridges.Connections;
            for (int d = 0; d < n.Count; d++)
            {
                n.People[d] = people != null ? Math.Max(0, people(n.Id[d])) : 0;
            }
        }

        /// <summary>An ended day booked at the headquarters: bills (none on a day the network failed, nor without one), staff, network, marketing.</summary>
        public void Day(int day, int level, int monthDays)
        {
            Network n = Network;
            if (n == null || !n.Running)
            {
                return;
            }
            Peopled();
            BuildingRegistration hq = UtilitiesGame.Headquarters();
            int share = ScaleNow();
            BroadbandRules.Hire(n, day);
            bool outage = InternetRules.Outage(State.Seed, day, InternetCatalogue.OwnIndex, false, out _, out _);
            int takings = BroadbandRules.DayTakings(n, level, monthDays, outage, hq != null);
            BroadbandRules.DayCosts(n, level, day, monthDays, out int dayStaff, out int dayNetwork, out int marketing);
            long staff = dayStaff, network = dayNetwork;
            if (share > 0 || n.Owed > 0)
            {
                // at scale or while something is owed: the wages and upkeep up to their figures before the scale cannot be
                // refused; the rest, and what was owed, only as far as the cash goes
                BroadbandRules.DayCosts(n, level, day, monthDays, out int staff0, out int network0, out _, 0);
                bool was = n.Owed > 0;
                BroadbandRules.DayCharge charged = BroadbandRules.Charge(n, UtilitiesGame.Cash, takings, dayStaff, dayNetwork, marketing, staff0, network0);
                staff = charged.Staff;
                network = charged.Network;
                if (charged.Unpaid > 0 && !was)
                {
                    UtilitiesText.Toast(NotificationType.Warning, UtilitiesText.T("reallife_endscale_note_owed", "what", UtilitiesText.T("reallife_endscale_what_broadband"),
                        "owed", UtilitiesText.Money(n.Owed)), 14f);
                }
            }
            UtilitiesGame.Book(takings, BroadbandCatalogue.TakingsKey, hq, null);
            UtilitiesGame.Book(-staff, BroadbandCatalogue.WagesKey, hq, Salaries);
            UtilitiesGame.Book(-network, BroadbandCatalogue.NetworkKey, hq, null);
            UtilitiesGame.Book(-marketing, BroadbandCatalogue.MarketingKey, hq, Marketing);
            n.MonthTakings = Sum(n.MonthTakings, takings);
            n.MonthCosts = Sum(n.MonthCosts, staff + network + marketing);   // the month's books stay as kept; what was charged is booked whole
            if (hq == null && BroadbandRules.Connections(n) > 0 && _warnedDay != UtilitiesGame.Today)
            {
                _warnedDay = UtilitiesGame.Today;
                UtilitiesText.Toast(NotificationType.Warning, UtilitiesText.T("reallife_bb_toast_no_hq"), 12f);
            }
        }

        /// <summary>The month's turn: the market moves, installations are paid, the books close; <paramref name="answered"/> rivals held prices down.</summary>
        public void Month(int day, int level, int monthDays, int answered)
        {
            Network n = Network;
            if (n == null || !n.Exists)
            {
                return;
            }
            Peopled();
            int before = BroadbandRules.Connections(n);
            BroadbandRules.Month(n, State.Promo, day, monthDays);
            int after = BroadbandRules.Connections(n);
            if (!n.Running)
            {
                return;
            }
            long installs = BroadbandRules.ChargeInstalls(n, UtilitiesGame.Cash, before, after, level, ScaleNow());   // the scale's part never past the cash
            UtilitiesGame.Book(-installs, BroadbandCatalogue.InstallsKey, UtilitiesGame.Headquarters(), null);
            n.MonthCosts = Sum(n.MonthCosts, installs);
            bool any = n.MonthTakings > 0 || n.MonthCosts > 0;
            BroadbandRules.CloseMonth(n, after, after - before);
            if (any)
            {
                UtilitiesText.Toast(NotificationType.Info, UtilitiesText.T(answered > 0 ? "reallife_bb_toast_month_answer" : "reallife_bb_toast_month",
                    "count", after.ToString("N0", UtilitiesText.Culture), "gained", Signed(after - before), "takings", UtilitiesText.Money(n.LastTakings),
                    "costs", UtilitiesText.Money(n.LastCosts), "profit", UtilitiesText.Money(n.LastTakings - n.LastCosts), "rivals", answered.ToString()), 14f);
            }
            Logger?.Info("Utilities: the broadband month turned on day " + day + ": " + after + " connection(s) (" + (after - before) + "), takings " + n.LastTakings + ", costs " + n.LastCosts
                         + " (installations " + installs + "), the last year's profit " + BroadbandRules.YearProfit(n) + ", a buyer would pay " + BroadbandRules.SaleValue(n)
                         + "; " + answered + " rival(s) holding their prices down.");
        }

        /// <summary>The month's books take what the lines won at the headquarters' desk took and cost (their takings and costs are booked by <see cref="LineMarketDirector"/>), so the
        /// statement, the history and the sale value count them.</summary>
        public void AddLines(long takings, long costs)
        {
            Network n = Network;
            if (n != null && n.Running)
            {
                n.MonthTakings = Sum(n.MonthTakings, takings);
                n.MonthCosts = Sum(n.MonthCosts, costs);
            }
        }

        /// <summary>The company founded: the licence paid at the headquarters. False with a reason key if it cannot be.</summary>
        public bool Found(out string why)
        {
            Network n = Network;
            why = n == null ? "reallife_util_off_title" : n.State == CompanyState.Sold ? "reallife_bb_sold_out" : n.Running ? "reallife_bb_already" : null;
            if (why != null)
            {
                return false;
            }
            BuildingRegistration hq = UtilitiesGame.Headquarters();
            int fee = BroadbandRules.LicenceFee(Prices.Level, EndScaleRules.Buying(Settings.EndScale));
            if (hq == null)
            {
                why = "reallife_bb_no_hq";
                return false;
            }
            if (fee > UtilitiesGame.Cash || !UtilitiesGame.Book(-fee, BroadbandCatalogue.LicenceKey, hq, Licensing, false))
            {
                why = "reallife_net_no_cash";
                return false;
            }
            BroadbandRules.Found(n, UtilitiesGame.Today);
            BroadbandRules.Apply(n, UtilitiesGame.Today);
            UtilitiesText.Toast(NotificationType.Success, UtilitiesText.T("reallife_bb_toast_founded"), 14f);
            Logger?.Info("Utilities: a broadband company founded on day " + n.FoundedDay + " at " + UtilitiesGame.Place(hq) + ", the licence " + fee + ".");
            _director.LineSync();
            return true;
        }

        /// <summary>A district's network ordered: paid now, open in BuildMonths. False with a reason key if it cannot be.</summary>
        public bool Build(int district, out string why)
        {
            Network n = Network;
            why = n == null || !n.Running ? "reallife_bb_not_running" : district < 0 || district >= n.Count || n.Digging(district) || n.Built[district] > 0 ? "reallife_bb_already" : null;
            if (why != null)
            {
                return false;
            }
            BuildingRegistration hq = UtilitiesGame.Headquarters();
            int buy = EndScaleRules.Buying(Settings.EndScale);
            int cost = BroadbandRules.BuildCost(n, district, Prices.Level, buy);
            if (hq == null)
            {
                why = "reallife_bb_no_hq";
                return false;
            }
            if (cost > UtilitiesGame.Cash || !UtilitiesGame.Book(-cost, BroadbandCatalogue.BuildKey, hq, null, false))
            {
                why = "reallife_net_no_cash";
                return false;
            }
            int today = UtilitiesGame.Today;
            BroadbandRules.StartBuild(n, district, today, GameCalendar.MonthDays, cost, buy > 0);
            UtilitiesText.Toast(NotificationType.Success, UtilitiesText.T("reallife_bb_toast_build", "district", District(n, district), "day", UtilitiesText.Day(n.ReadyDay(district))), 12f);
            Logger?.Info("Utilities: the broadband network in " + n.Id[district] + " ordered on day " + today + " for " + cost + ", open on day " + n.ReadyDay(district) + ".");
            return true;
        }

        /// <summary>A network dug before the scale extended to the whole district: the difference paid now. False with a reason key.</summary>
        public bool Extend(int district, out string why)
        {
            Network n = Network;
            ScaleNow();
            int cost = BroadbandRules.ExtendCost(n, district, Prices.Level, UtilitiesGame.Today, EndScaleRules.Buying(Settings.EndScale));
            why = n == null || !n.Running ? "reallife_bb_not_running" : cost <= 0 ? "reallife_bb_already" : null;
            if (why != null)
            {
                return false;
            }
            BuildingRegistration hq = UtilitiesGame.Headquarters();
            if (hq == null)
            {
                why = "reallife_bb_no_hq";
                return false;
            }
            if (cost > UtilitiesGame.Cash || !UtilitiesGame.Book(-cost, BroadbandCatalogue.BuildKey, hq, null, false))
            {
                why = "reallife_net_no_cash";
                return false;
            }
            BroadbandRules.Extend(n, district, cost);
            UtilitiesText.Toast(NotificationType.Success, UtilitiesText.T("reallife_endscale_bb_extended", "district", District(n, district)), 12f);
            Logger?.Info("Utilities: the broadband network in " + n.Id[district] + " extended to the whole district on day " + UtilitiesGame.Today + " for " + cost + ".");
            return true;
        }

        public void SetPrices(int share)
        {
            Network n = Network;
            if (n != null && n.Running)
            {
                n.PriceShare = Math.Max(BroadbandCatalogue.PriceLeast, Math.Min(BroadbandCatalogue.PriceMost, share));
            }
        }

        public void SetMaintenance(int share)
        {
            Network n = Network;
            if (n != null && n.Running)
            {
                n.Maintenance = Math.Max(BroadbandCatalogue.MaintenanceLeast, Math.Min(BroadbandCatalogue.MaintenanceMost, share));
                BroadbandRules.Apply(n, UtilitiesGame.Today);   // its reliability as a provider of the player's own places
            }
        }

        public void SetMarketing(int budget)
        {
            Network n = Network;
            if (n != null && n.Running)
            {
                n.Marketing = Math.Max(0, Math.Min(BroadbandCatalogue.Marketing.Length - 1, budget));
            }
        }

        /// <summary>The company sold for BroadbandRules.SaleValue: the buyer's from now, the player's places on it billed at its prices.</summary>
        public bool Sell(out string why)
        {
            Network n = Network;
            why = n == null || !n.Running ? "reallife_bb_not_running" : null;
            if (why != null)
            {
                return false;
            }
            long price = BroadbandRules.SaleNet(n);   // what it owes is settled out of the price
            int today = UtilitiesGame.Today;
            n.Owed = 0;
            UtilitiesGame.Book(price, BroadbandCatalogue.SaleKey, UtilitiesGame.Headquarters(), null);
            n.State = CompanyState.Sold;
            n.SoldDay = today;
            n.SalePrice = price;
            n.MonthTakings = n.MonthCosts = 0;
            BroadbandRules.Apply(n, today);
            _director.Lines?.Sold();   // its lines end with it; the sale price already reads the profit actually booked
            _director.LineSync();
            int level = Prices.Level, moved = 0;
            for (int i = 0; i < State.Accounts.Count; i++)
            {
                Account a = State.Accounts[i];
                a.LineOwn = 0;   // a data centre's line on the company's own fibre is the buyer's from now, billed at the carriers' price
                if (a.Service == Service.Internet && a.Provider == InternetCatalogue.OwnIndex && a.State != SupplyState.Closed)
                {
                    a.ContractUntil = 0;
                    a.PriceCents = InternetRules.MonthCents(a.Provider, a.Plan, a.BusinessPlan, false, level, State.PromoOf(a.Provider));
                    moved++;
                }
            }
            UtilitiesText.Toast(NotificationType.Success, UtilitiesText.T("reallife_bb_toast_sold", "price", UtilitiesText.Money(price)), 14f);
            Logger?.Info("Utilities: the broadband company sold on day " + today + " for " + price + "; " + moved + " of the player's place(s) on its network now billed by the buyer.");
            return true;
        }

        /// <summary>Test: the company comes to scale from today, or is at it at once; false with no company running.</summary>
        public bool TestScale(bool full)
        {
            Network n = Network;
            if (n == null || !n.Running)
            {
                return false;
            }
            n.ScaleFrom = full ? UtilitiesGame.Today - EndScaleRules.PhaseDays : EndScaleRules.Unset;
            ScaleNow();
            BroadbandRules.Apply(n, UtilitiesGame.Today);
            return true;
        }

        /// <summary>Test: every network being dug is ready this morning.</summary>
        public int TestBuilt(int today)
        {
            Network n = Network;
            int count = 0;
            for (int d = 0; n != null && d < n.Count; d++)
            {
                if (n.Digging(d))
                {
                    n.Built[d] = -today;
                    count++;
                }
            }
            Morning(today);
            return count;
        }

        /// <summary>A district's name in the game's own words (a district of the mod's own has its name in the mod's texts).</summary>
        public static string District(Network n, int district)
        {
            return n != null && district >= 0 && district < n.Count ? n.Id[district].GetLocalization() : string.Empty;
        }

        private static string Signed(int value)
        {
            return (value >= 0 ? "+" : string.Empty) + value.ToString("N0", UtilitiesText.Culture);
        }

        private static int Sum(int a, long b)
        {
            return (int)Math.Max(0L, Math.Min(int.MaxValue / 4, (long)a + b));
        }
    }
}
