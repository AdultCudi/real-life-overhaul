using System.Collections.Generic;
using Localizor;
using RealLifeOverhaul.GameUi;
using UI;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Web shop app, part: the Shops tab. The table lists every site and then the businesses and warehouses with
    /// none. A picked site has four pages (its figures, day by day, its rating, its settings); a picked business has
    /// the page that opens a site for it.
    /// </summary>
    public sealed partial class OnlineApp
    {
        private const string ShopRow = "shop:", NewRow = "new:";
        private const int PageFigures = 0, PageRating = 1, PageSettings = 2, PageDays = 3;

        private readonly List<BuildingRegistration> _candidates = new List<BuildingRegistration>(16);
        private int _quality = 1, _way = OnlineCatalogue.Courier, _promise = 1;   // what the page that opens a site is set to

        private TableSpec WriteShops(InfoBox box, OnlineState state, int day, int now)
        {
            IReadOnlyList<WebPlace> places = _director.Places;
            int orders = 0, takings = 0, paid = 0;
            WebPlace picked = null;
            string pickedShop = Picked(_picked, ShopRow), pickedNew = Picked(_picked, NewRow);
            for (int i = 0; i < places.Count && picked == null; i++)
            {
                picked = places[i].Shop.Place == pickedShop ? places[i] : null;
            }
            if (picked != null && _page == PageDays)
            {
                WriteDays(box, picked, day);
                return OnlineColumns.Days;
            }
            picked = null;
            for (int i = 0; i < places.Count; i++)
            {
                WebPlace place = places[i];
                WebShop shop = place.Shop;
                shop.WeekInto(_week, day);
                TableRow row = Row(ShopRow + shop.Place);
                row.Kind = OnlineColumns.HasShop;
                row.Set(0, shop.Name);
                row.Set(1, place.Business);
                Count(row, 2, shop.Today.Orders);
                Count(row, 3, shop.Orders.Count, shop.Overdue(now) > 0 ? TableRow.Red : TableRow.Plain);
                Cents(row, 4, shop.Today.Takings);
                Cents(row, 5, shop.Today.Profit, shop.Today.Profit < 0 ? TableRow.Red : TableRow.Plain);
                Cents(row, 6, _week.Takings);
                row.Set(7, shop.Offline ? OnlineText.T("reallife_online_row_offline") : OnlineText.T("reallife_online_row_stars", "stars", OnlineText.Stars(shop.Stars)), shop.Stars / 1000.0,
                    shop.Offline ? TableRow.Yellow : shop.Stars < OnlineCatalogue.PoorStars ? TableRow.Red : TableRow.Plain);
                orders += shop.Today.Orders;
                takings += shop.Today.Takings;
                paid += shop.Today.PaidIn;
                picked = shop.Place == pickedShop ? place : picked;
            }
            _director.Candidates(_candidates);
            BuildingRegistration opening = null;
            for (int i = 0; i < _candidates.Count; i++)
            {
                string key = _director.KeyOf(_candidates[i]);
                TableRow row = Row(NewRow + key);
                row.Kind = OnlineColumns.NoShop;
                row.NoTotal = true;
                row.Set(0, OnlineText.T("reallife_online_row_none"));
                row.Set(1, OnlineText.T("reallife_online_row_business", "business", _director.NameOf(_candidates[i]), "type", _director.TypeOf(_candidates[i])));
                opening = key == pickedNew ? _candidates[i] : opening;
            }
            if (_rows.Count == 0)
            {
                Say(OnlineText.T("reallife_online_row_no_business"));
            }
            if (picked != null)
            {
                switch (_page)
                {
                    case PageRating: WriteRating(box, picked, day); break;
                    case PageSettings: WriteSettings(box, picked, state); break;
                    case PageStore: WriteStore(box, picked); break;
                    default: WriteFigures(box, picked, day, now); break;
                }
                return OnlineColumns.Shops;
            }
            if (opening != null)
            {
                WriteOpen(box, opening, state);
                return OnlineColumns.Shops;
            }
            // Nothing is picked, or what was picked is no longer listed.
            _picked = null;
            box.Title(OnlineText.T("reallife_online_app"));
            box.Section("reallife_ibox_sec_now");
            box.Row("reallife_online_sum_takings", OnlineText.Money(takings));
            box.Row("reallife_online_sum_orders", orders.ToString());
            box.Row("reallife_online_sum_paid", OnlineText.Money(paid));
            box.Row("reallife_online_sum_sites", OnlineText.T("reallife_online_sum_sites_value", "count", state.Shops.Count.ToString(), "most", OnlineCatalogue.ShopsMost.ToString()));
            box.Note(OnlineText.T("reallife_online_about"));
            box.Note(OnlineText.T("reallife_online_sum_note"));
            Meta.Guide.Point(box, GuideTitle);
            return OnlineColumns.Shops;
        }

        private void WriteFigures(InfoBox box, WebPlace place, int day, int now)
        {
            WebShop shop = place.Shop;
            DayBook today = shop.Today, week = _week;
            shop.WeekInto(week, day);
            box.Title(shop.Name);
            box.Subtitle(place.Business);
            box.Chip(OnlineText.T("reallife_online_row_stars", "stars", OnlineText.Stars(shop.Stars)), shop.Offline ? CellTone.Red : CellTone.Plain);
            if (shop.Offline)
            {
                box.Line(OnlineText.T("reallife_online_fig_offline"), CellTone.Red);
            }
            NetLine(box, place);
            box.Section("reallife_ibox_sec_today_week");
            box.Row("reallife_online_fig_orders", Both(today.Orders.ToString(), week.Orders.ToString()));
            box.Row("reallife_online_fig_takings", Both(OnlineText.Money(today.Takings), OnlineText.Money(week.Takings)));
            box.Row("reallife_online_fig_goods", Both(OnlineText.Money(today.Goods), OnlineText.Money(week.Goods)));
            box.Row("reallife_online_fig_delivery", Both(OnlineText.Money(today.Delivery), OnlineText.Money(week.Delivery)));
            box.Row("reallife_online_fig_refunds", Both(OnlineText.Money(today.Refunds), OnlineText.Money(week.Refunds)));
            box.Row("reallife_online_fig_profit", Both(OnlineText.Money(today.Profit), OnlineText.Money(week.Profit)), week.Profit >= 0 ? CellTone.Green : CellTone.Red);
            box.Section("reallife_ibox_sec_orders");
            box.Line(OnlineText.Fill("reallife_online_fig_queue", "waiting", shop.Count(OrderStage.Waiting).ToString(), "packed", shop.Count(OrderStage.Picked).ToString(),
                "out", shop.Count(OrderStage.Out).ToString(), "late", shop.Overdue(now).ToString(), "pickers", place.Pickers.ToString()));
            box.Note(OnlineText.Fill("reallife_online_fig_what", "business", place.Business, "quality", OnlineText.Quality(shop.Quality), "way", OnlineText.Way(shop.Way),
                "promise", OnlineText.Promise(shop.Promise)));
            Transform buttons = box.ButtonRow();
            InfoBox.Button(buttons, InfoBox.Positive, "reallife_online_button_rating", () => Page(PageRating));
            InfoBox.Button(buttons, InfoBox.Additional, "bizman_menu_settings", () => Page(PageSettings));
            Transform more = box.ButtonRow();
            InfoBox.Button(more, InfoBox.Positive, "reallife_online_button_days", () => Page(PageDays));
            InfoBox.Button(more, InfoBox.Additional, "reallife_ui_shop_tab_store", () => Page(PageStore));
            InfoBox.Button(more, InfoBox.Additional, "common_close", ClosePick);
            Meta.Guide.Point(box, GuideTitle);
        }

        // The building's connection and the orders a day it allows, as the day's orders were worked out from it, and the
        // plan that would allow more; nothing while speed does not count.
        private static void NetLine(InfoBox box, WebPlace place)
        {
            Site site = place.Site;
            int mbps = site.Mbps, quality = place.Shop.Quality;
            if (mbps == NetSpeedRules.Unknown)
            {
                return;
            }
            if (mbps == NetSpeedRules.Grace)
            {
                box.Line(OnlineText.T("reallife_online_fig_net_grace", "business", place.Business));
                return;
            }
            int next = NetSpeedRules.NextFloor(mbps);
            if (mbps == 0)
            {
                box.Line(OnlineText.Fill("reallife_online_fig_net_none", "business", place.Business, "mbps", next.ToString(), "most", OnlineRules.Most(quality, next).ToString()),
                    CellTone.Red);
                return;
            }
            if (site.Down)
            {
                box.Line(OnlineText.T("reallife_online_fig_net_down"), CellTone.Red);
            }
            int most = OnlineRules.Most(quality, mbps), full = OnlineCatalogue.OrdersMost[OnlineCatalogue.Quality(quality)];
            string lift = next > 0 ? OnlineText.T("reallife_online_fig_net_lift", "mbps", next.ToString(), "most", OnlineRules.Most(quality, next).ToString()) : string.Empty;
            box.Line(OnlineText.Fill("reallife_online_fig_net", "mbps", mbps.ToString(), "most", most.ToString(), "share", OnlineText.Share(NetSpeedRules.Factor(mbps, OnlineCatalogue.NetLean)),
                "full", full.ToString(), "lift", lift), most < full ? CellTone.Yellow : CellTone.Plain);
        }

        // The table lists the site's week, today and the six days before it, newest first; the box says what it came to.
        private void WriteDays(InfoBox box, WebPlace place, int day)
        {
            WebShop shop = place.Shop;
            for (int back = 6; back >= 0; back--)
            {
                if (day - back <= 0)
                {
                    continue;   // before the save began: a negative day has no place in the week
                }
                DayBook book = back == 0 ? shop.Today : shop.Week[(day - back) % 7];
                if (book.Day != day - back)
                {
                    continue;   // a day the site was not open or not running
                }
                TableRow row = Row("day:" + book.Day);
                row.Pick = false;
                row.Set(0, back == 0 ? OnlineText.T("reallife_online_days_today", "day", FinanceText.Day(book.Day)) : FinanceText.Day(book.Day), book.Day);
                Count(row, 1, book.Orders);
                Count(row, 2, book.Picked);
                Cents(row, 3, book.Takings);
                Cents(row, 4, book.Goods);
                Cents(row, 5, book.Delivery);
                Cents(row, 6, book.Refunds, book.Refunds > 0 ? TableRow.Yellow : TableRow.Plain);
                Cents(row, 7, book.Profit, book.Profit < 0 ? TableRow.Red : TableRow.Plain);
                int troubles = book.Late + book.Cancelled + book.Missing;
                Count(row, 8, troubles, troubles > 0 ? TableRow.Red : TableRow.Plain);
            }
            shop.WeekInto(_week, day);
            box.Title(OnlineText.T("reallife_online_days_title", "name", shop.Name));
            box.Section("reallife_ibox_sec_now");
            box.Row("reallife_online_fig_profit", OnlineText.Money(_week.Profit));
            box.Row("reallife_online_fig_takings", OnlineText.Money(_week.Takings));
            box.Row("reallife_online_fig_orders", _week.Orders.ToString());
            WeekLine(box, _week);
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_online_button_back", () => Page(PageFigures));
            box.Note(OnlineText.T("reallife_online_days_note"));
            Meta.Guide.Point(box, GuideTitle);
        }

        private static string Both(string today, string week)
        {
            return OnlineText.T("reallife_online_fig_both", "today", today, "week", week);
        }

        private static void WeekLine(InfoBox box, DayBook week)
        {
            box.Line(OnlineText.Fill("reallife_online_rate_week", "good", week.OnTime.ToString(), "late", week.Late.ToString(), "short", week.Short.ToString(),
                "lost", (week.Cancelled + week.Missing).ToString(), "back", week.Returned.ToString()));
        }

        private void WriteRating(InfoBox box, WebPlace place, int day)
        {
            WebShop shop = place.Shop;
            DayBook week = _week;
            shop.WeekInto(week, day);
            int before = shop.StarsBefore(day);
            box.Title(OnlineText.T("reallife_online_rate_title", "name", shop.Name));
            box.Section("reallife_ibox_sec_now");
            box.Row("reallife_online_rate_stars", before > 0
                ? OnlineText.T("reallife_online_rate_stars_value", "stars", OnlineText.Stars(shop.Stars), "was", OnlineText.Stars(before))
                : OnlineText.T("reallife_online_row_stars", "stars", OnlineText.Stars(shop.Stars)));
            WeekLine(box, week);
            // A price factor of 826 is a tenth over the going price, where an order is marked down; 1108 a twentieth under, where it is marked up.
            box.Line(OnlineText.T(place.Site.Price < 830 ? "reallife_online_rate_dear" : place.Site.Price > 1100 ? "reallife_online_rate_cheap" : "reallife_online_rate_fair"),
                place.Site.Price < 830 ? CellTone.Yellow : place.Site.Price > 1100 ? CellTone.Green : CellTone.Plain);
            box.Row("reallife_online_rate_effect", OnlineText.Share(OnlineRules.StarsFactor(shop.Stars)));
            WebLine best = null, gone = null;
            for (int l = 0; l < shop.Lines.Count; l++)
            {
                WebLine line = shop.Lines[l];
                best = line.SoldWeek > 0 && (best == null || line.SoldWeek > best.SoldWeek) ? line : best;
                gone = line.MissedWeek > 0 && (gone == null || line.MissedWeek > gone.MissedWeek) ? line : gone;
            }
            box.Row("reallife_online_rate_best", best != null
                ? OnlineText.T("reallife_online_rate_units", "product", _director.ItemName(best.Item), "units", best.SoldWeek.ToString()) : OnlineText.T("reallife_online_rate_nothing"));
            box.Row("reallife_online_rate_out", gone != null
                ? OnlineText.T("reallife_online_rate_units", "product", _director.ItemName(gone.Item), "units", gone.MissedWeek.ToString()) : OnlineText.T("reallife_online_rate_nothing"));
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_online_button_back", () => Page(PageFigures));
            Meta.Guide.Point(box, GuideTitle);
        }

        private void WriteSettings(InfoBox box, WebPlace place, OnlineState state)
        {
            WebShop shop = place.Shop;
            string key = shop.Place;
            box.Title(OnlineText.T("reallife_online_set_title", "name", shop.Name));
            box.Section("reallife_ibox_sec_delivery");
            if (!box.HasSelector || !box.Selector(OnlineCatalogue.Ways, shop.Way, OnlineText.Way, i => _director.SetWay(key, i)))
            {
                box.Line(OnlineText.Way(shop.Way));
            }
            int ready = 0;
            for (int v = 0; v < state.Vans.Count; v++)
            {
                ready += state.Vans[v].Ready ? 1 : 0;
            }
            box.Line(shop.Way == OnlineCatalogue.OwnVans
                ? OnlineText.Fill(ready > 0 ? "reallife_online_set_vans" : "reallife_online_set_no_vans", "count", ready.ToString(),
                    "from", Ui.UiClock.Hour(OnlineCatalogue.DriveFrom), "until", Ui.UiClock.Hour(OnlineCatalogue.DriveUntil))
                : OnlineText.T("reallife_online_set_courier", "base", OnlineText.Price(CompanyCatalogue.AtPrices(OnlineCatalogue.CourierBase, Prices.Level)),
                    "km", OnlineText.Price(CompanyCatalogue.AtPrices(OnlineCatalogue.CourierPerKm, Prices.Level))));
            if (!box.HasSelector || !box.Selector(2, shop.Promise, OnlineText.Promise, i => _director.SetPromise(key, i)))
            {
                box.Line(OnlineText.Promise(shop.Promise));
            }
            int setUp, hosting;
            bool inHouse;
            _director.Quote(shop.Quality, out setUp, out hosting, out inHouse);
            box.Section("reallife_ibox_sec_site");
            box.Row("reallife_online_set_hosting", OnlineText.Fill("reallife_online_set_hosting_value", "quality", OnlineText.Quality(shop.Quality), "amount", OnlineText.Money(hosting * 100),
                "day", shop.HostDue.ToString()));
            int next = shop.Quality + 1, nextSetUp = 0, nextHosting = 0;
            bool better = !shop.Offline && shop.Quality < OnlineCatalogue.Qualities - 1;
            if (better)
            {
                _director.Quote(next, out nextSetUp, out nextHosting, out inHouse);
                box.Note(OnlineText.Fill("reallife_online_set_better", "quality", OnlineText.Quality(next), "amount", OnlineText.Money(Mathf.Max(0, nextSetUp - setUp) * 100),
                    "hosting", OnlineText.Money(nextHosting * 100)));
            }
            box.Section("reallife_ibox_sec_campaign");
            if (shop.AdEnd > 0)
            {
                box.Line(OnlineText.Fill("reallife_online_set_ads_on", "percent", shop.AdPercent.ToString(), "from", shop.AdFrom.ToString(), "to", (shop.AdEnd - 1).ToString()));
            }
            else
            {
                int cost, percent;
                _director.AdQuote(place, out cost, out percent);
                box.Line(OnlineText.Fill("reallife_online_set_ads", "amount", OnlineText.Money(cost * 100), "days", OnlineCatalogue.AdDays.ToString(), "percent", percent.ToString()));
            }
            WriteExtras(box, place, state);
            Transform first = box.ButtonRow();
            if (shop.Offline)
            {
                InfoBox.Button(first, InfoBox.Positive, "reallife_online_button_pay", () => _director.PayHosting(key));
            }
            else if (better)
            {
                int upSetUp = nextSetUp, upHosting = nextHosting;
                InfoBox.Button(first, InfoBox.Positive, "reallife_online_button_better", () => GameConfirm.Show(
                    "reallife_online_confirm_better_title".Localize(new { quality = OnlineText.Quality(next) }),
                    "reallife_online_confirm_better_body".Localize(new { amount = OnlineText.Money(Mathf.Max(0, upSetUp - setUp) * 100), hosting = OnlineText.Money(upHosting * 100) }),
                    () => UiClone.Safe(() => _director.Upgrade(key, next))));
            }
            if (shop.AdEnd <= 0)
            {
                InfoBox.Button(first, InfoBox.Additional, "reallife_online_button_ads", () => _director.Advertise(key));
            }
            Transform second = box.ButtonRow();
            UIs uis = InstanceBehavior<UIs>.Instance;
            if (uis != null && uis.textInputUi != null)
            {
                // The game's own text box, as BizMan names a business with it.
                InfoBox.Button(second, InfoBox.Additional, "reallife_online_button_rename", () =>
                    GameUi.TextBox.Ask("reallife_online_rename_placeholder", "common_confirm", text => UiClone.Safe(() => _director.Rename(key, text)), null, shop.Name, false,
                        OnlineCatalogue.NameMost));
            }
            InfoBox.Button(second, InfoBox.Negative, "reallife_online_button_shut", () => GameConfirm.Show(
                "reallife_online_confirm_shut_title".Localize(new { name = shop.Name }), "reallife_online_confirm_shut_body".Localize(new { orders = shop.Orders.Count.ToString() }),
                () => UiClone.Safe(() =>
                {
                    _picked = null;
                    _director.CloseShop(key);
                }), null, null, null, true, true));
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_online_button_back", () => Page(PageFigures));
            Meta.Guide.Point(box, GuideTitle);
        }

        private void WriteOpen(InfoBox box, BuildingRegistration reg, OnlineState state)
        {
            string key = _director.KeyOf(reg), name = _director.NameOf(reg);
            int quality = OnlineCatalogue.Quality(_quality), setUp, hosting;
            bool inHouse;
            _director.Quote(quality, out setUp, out hosting, out inHouse);
            box.Title(OnlineText.T("reallife_online_open_title", "business", name));
            box.Section("reallife_ibox_sec_site");
            if (!box.HasSelector || !box.Selector(OnlineCatalogue.Qualities, quality, OnlineText.Quality, i =>
                {
                    _quality = i;
                    Refresh();
                }))
            {
                box.Line(OnlineText.Quality(quality));
            }
            box.Row("reallife_online_open_setup", OnlineText.Money(setUp * 100));
            if (inHouse)
            {
                box.Note(OnlineText.T("reallife_online_open_agency", "share", OnlineText.Share(OnlineCatalogue.AgencyDiscount)));
            }
            box.Row("reallife_online_open_hosting", OnlineText.T("reallife_online_open_hosting_value", "amount", OnlineText.Money(hosting * 100), "days", _director.MonthDays.ToString()));
            box.Row("reallife_online_open_orders", OnlineText.T("reallife_online_open_orders_value", "orders", OnlineCatalogue.OrdersADay[quality].ToString(),
                "most", OnlineCatalogue.OrdersMost[quality].ToString()));
            int mbps = OnlineDirector.PlanMbps(reg);
            if (mbps == 0)
            {
                box.Line(OnlineText.T("reallife_online_open_net_none", "business", name), CellTone.Yellow);
            }
            else if (mbps > 0)
            {
                box.Line(OnlineText.T("reallife_online_open_net", "mbps", mbps.ToString(), "most", OnlineRules.Most(quality, mbps).ToString()));
            }
            box.Section("reallife_ibox_sec_delivery");
            if (!box.HasSelector || !box.Selector(OnlineCatalogue.Ways, _way, OnlineText.Way, i => _way = i))
            {
                box.Line(OnlineText.Way(_way));
            }
            if (!box.HasSelector || !box.Selector(2, _promise, OnlineText.Promise, i => _promise = i))
            {
                box.Line(OnlineText.Promise(_promise));
            }
            box.EndSection();
            if (state.Shops.Count >= OnlineCatalogue.ShopsMost)
            {
                box.Line(OnlineText.T("reallife_online_open_full"), CellTone.Yellow);
            }
            else
            {
                box.Note(OnlineText.T("reallife_online_open_note"));
            }
            Transform buttons = box.ButtonRow();
            if (state.Shops.Count < OnlineCatalogue.ShopsMost)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_online_button_open", () => GameConfirm.Show(
                    "reallife_online_confirm_open_title".Localize(new { business = name }),
                    "reallife_online_confirm_open_body".Localize(new { quality = OnlineText.Quality(quality), amount = OnlineText.Money(setUp * 100), hosting = OnlineText.Money(hosting * 100) }),
                    () => UiClone.Safe(() =>
                    {
                        if (_director.OpenShop(key, quality, _way, _promise, false) != null)
                        {
                            _picked = ShopRow + key;
                            _page = PageFigures;
                            Refresh();
                        }
                    })));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "common_close", ClosePick);
            Meta.Guide.Point(box, GuideTitle);
        }
    }
}
