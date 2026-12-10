using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The Web shop pages, the seller's side of an online marketplace: the sites as a hub with their figures, thirty days of sales and settings (delivery fee, free over, area, packing
    /// time, night orders, matching rivals), the orders open and finished, and the catalogue with each product's price and switch. Game-free.
    /// </summary>
    public static class ShopPages
    {
        public const int TabSites = 0, TabOrders = 1, TabCatalogue = 2, TabStore = 3;
        public const string OpenKey = "open", SiteKey = "site:", LineKey = "line:", OrderKey = "ord:", ProductKey = "prod:", RivalKey = "rival:", BasketKey = "basket";
        private const long FeeStep = 50, FreeStep = 500;   // cents

        public static void Fill(VentModel m, VentView v, ShopFacts f, IShopActions act, VentWords w)
        {
            m.Title = w.T("reallife_online_app", "Web shop");
            m.Icon = UiIcon.ShoppingCart;
            m.Prompts = VenPages.Prompts(w);
            var runs = new VentRuns();
            int orders = 0;
            for (int i = 0; i < f.Sites.Length; i++)
            {
                orders += f.Sites[i].Open.Length;
            }
            m.Nav = new[]
            {
                new UiNavEntry { Icon = UiIcon.Store, Label = w.T("reallife_online_tab_shops", "Sites"), Count = f.Sites.Length > 0 ? f.Sites.Length.ToString() : null },
                new UiNavEntry { Icon = UiIcon.Package, Label = w.T("reallife_online_tab_orders", "Orders"), Count = orders > 0 ? orders.ToString() : null },
                new UiNavEntry { Icon = UiIcon.Tag, Label = w.T("reallife_online_tab_catalogue", "Catalogue") },
                new UiNavEntry { Icon = UiIcon.ShoppingBag, Label = w.T("reallife_ui_shop_tab_store", "See it as a customer") }
            };
            m.Tab = Math.Max(0, Math.Min(3, v.Tab));
            if (!f.Ready)
            {
                m.Shape = VentShape.Off;
                m.OffTitle = f.OffTitle ?? w.T("reallife_ui_shop_off_title", "The Web shop is not running");
                m.OffBody = f.OffBody ?? w.T("reallife_ui_shop_off_body", "Load a save with the economy switched on to sell online from your shops and warehouses.");
                m.Runs = runs.ToArray();
                return;
            }
            if (f.Sites.Length == 0)
            {
                if (f.Candidates.Length > 0 && m.Tab == TabSites)
                {
                    OpenPage(m, v, f, act, w, runs);
                    m.Runs = runs.ToArray();
                    return;
                }
                m.Empty = f.Candidates.Length > 0 ? w.T("reallife_ui_shop_none", "You have no site yet. Open one for a shop or a warehouse and customers can order from it.")
                    : w.T("reallife_ui_shop_none_places", "You have no site yet, and no shop or warehouse of yours to run one from. A site needs a place that stocks goods.");
                m.Runs = runs.ToArray();
                return;
            }
            if (m.Tab == TabSites && v.Pick == OpenKey)
            {
                if (f.Candidates.Length > 0)
                {
                    OpenPage(m, v, f, act, w, runs);
                    m.Runs = runs.ToArray();
                    return;
                }
                v.Pick = null;
            }
            ShopSiteFact site = f.Sites[0];
            for (int i = 0; i < f.Sites.Length; i++)
            {
                site = v.S1 == f.Sites[i].Key ? f.Sites[i] : site;
            }
            var head = new List<UiActionModel>(2);
            if (f.Sites.Length > 1 && m.Tab != TabStore)
            {
                int at = Array.IndexOf(f.Sites, site);
                head.Add(new UiActionModel
                {
                    Label = w.F("reallife_ui_shop_site_n", "Site: {name}", "name", site.Name), Kind = UiButtonKind.Secondary, Icon = UiIcon.Store, Command = UiAppWindow.ActionCommand,
                    Arg = runs.Add(() => { v.S1 = f.Sites[(at + 1) % f.Sites.Length].Key; v.Pick = null; return true; })
                });
            }
            if (m.Tab == TabSites && f.Candidates.Length > 0 && f.Sites.Length < f.SitesMost)
            {
                head.Add(new UiActionModel
                {
                    Label = w.T("reallife_ui_shop_open_site", "Open a site"), Kind = UiButtonKind.Primary, Icon = UiIcon.Plus, Command = UiAppWindow.ActionCommand,
                    Arg = runs.Add(() => { v.From = null; v.Pick = OpenKey; v.S2 = null; return true; })
                });
            }
            m.HeadActions = head.ToArray();
            switch (m.Tab)
            {
                case TabOrders: Orders(m, v, site, act, w, runs); break;
                case TabStore: Store(m, v, site, act, w, runs); break;
                case TabCatalogue: Catalogue(m, v, site, act, w, runs); break;
                default: Hub(m, v, site, act, w, runs); break;
            }
            m.Runs = runs.ToArray();
        }

        private static string Cents(VentWords w, long cents) => w.Price(cents);

        private static void Hub(VentModel m, VentView v, ShopSiteFact s, IShopActions act, VentWords w, VentRuns runs)
        {
            string place = s.Key;
            m.HeroFigures = new[]
            {
                new UiFigureModel { Label = w.T("reallife_ui_shop_orders_today", "Orders today"), Value = s.Orders.ToString() },
                new UiFigureModel { Label = w.T("reallife_ui_shop_takings_today", "Takings today"), Value = Cents(w, s.Takings) },
                new UiFigureModel { Label = w.T("reallife_ui_shop_reviews", "Reviews"), Value = s.Reviews.ToString() },
                new UiFigureModel { Label = w.T("reallife_ui_shop_week", "Takings in a week"), Value = Cents(w, s.Week) }
            };
            var left = new List<VentBlock>(8);
            var right = new List<VentBlock>(16);
            left.Add(VentBlock.Section(w.T("reallife_ui_shop_sales_sec", "Sales by day, 30 days")));
            if (s.Sales30.Length < 2)
            {
                left.Add(VentBlock.Note(w.T("reallife_ui_shop_sales_none", "Not yet: sales are kept day by day, and the line draws from the second day.")));
            }
            else
            {
                var vals = new float[s.Sales30.Length];
                for (int i = 0; i < vals.Length; i++)
                {
                    vals[i] = s.Sales30[i] / 100f;
                }
                left.Add(new VentBlock
                {
                    Kind = VentBlockKind.Chart, ChartHeight = 192f,
                    Chart = new UiChartModel
                    {
                        Kind = UiChartKind.Line, Points = s.SalesDays, Series = new[] { new UiSeries { Label = s.Name, Values = vals, Tint = UiRole.None } }, Format = x => w.Money(x),
                        AxisFormat = x => w.Money(x), Still = true, EvenAxis = true
                    }
                });
            }
            left.Add(new VentBlock
            {
                Kind = VentBlockKind.Items,
                Items = new[]
                {
                    new VentItem
                    {
                        Icon = UiIcon.Store, Title = s.Name, Sub = s.Business + ", " + s.Quality, Chip = s.Offline ? w.T("reallife_online_row_offline",
                            "Offline") : s.Express ? w.T("reallife_ui_shop_express", "Express") : null,
                        ChipTone = s.Offline ? UiRole.Warn : UiRole.Ok, Amount = w.F("reallife_ui_shop_stars", "{stars} stars", "stars", (s.Halves / 2f).ToString("0.0")), Run = -1
                    }
                }
            });
            var acts = new List<UiActionModel>(3);
            acts.Add(new UiActionModel { Label = w.T("reallife_ui_shop_rename", "Rename"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Pencil,
                Arg = runs.Add(() => { act.Rename(place); return true; }) });
            acts.Add(new UiActionModel { Label = w.T("reallife_ui_shop_close", "Close the site"), Kind = UiButtonKind.Destructive, Icon = UiIcon.Close,
                Arg = runs.Add(() => { act.Close(place); return true; }) });
            if (s.CanPay)
            {
                acts.Add(new UiActionModel { Label = w.T("reallife_ui_shop_pay", "Pay hosting"), Kind = UiButtonKind.Primary, Icon = UiIcon.Coin, Key = UiAction.Alt,
                    Arg = runs.Add(() => { act.Pay(place); return true; }) });
            }
            else if (s.CanAdvertise)
            {
                acts.Add(new UiActionModel { Label = w.T("reallife_ui_shop_advertise", "Advertise"), Kind = UiButtonKind.Primary, Icon = UiIcon.Megaphone, Key = UiAction.Alt,
                    Arg = runs.Add(() => { act.Advertise(place); return true; }) });
            }
            if (s.CanBetter)
            {
                acts.Add(new UiActionModel { Label = w.T("reallife_online_button_better", "Build a better site"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Up,
                    Arg = runs.Add(() => { act.Better(place); return true; }) });
            }
            left.Add(VentBlock.Buttons(acts.ToArray()));
            if (s.CanBetter)
            {
                left.Add(VentBlock.Note(w.F("reallife_online_set_better", "{quality}: {amount} now, then {hosting} a month.", "quality", s.BetterName, "amount", Cents(w, s.BetterSetUpCents),
                    "hosting", Cents(w, s.BetterHostingCents))));
            }
            right.Add(VentBlock.Section(w.T("reallife_ui_shop_delivery_sec", "Delivery")));
            int way = s.Way, promise = s.Promise;
            right.Add(VentBlock.Choice(w.T("reallife_ui_shop_way", "Delivered by"), WayName(w, way), runs.Add(() => { act.Way(place, (way + 1) % 2); return true; })));
            right.Add(VentBlock.Note(way == 0 ? w.F("reallife_ui_shop_vans_ready", "{count} vans of yours are ready to deliver.", "count", s.ReadyVans.ToString())
                : w.T("reallife_ui_shop_courier_note", "A courier collects each packed order and is paid for the trip."), way == 0 && s.ReadyVans == 0 ? UiRole.Warn : UiRole.None));
            right.Add(VentBlock.Choice(w.T("reallife_ui_shop_promise", "Delivery promise"), PromiseName(w, promise), runs.Add(() => { act.Promise(place, (promise + 1) % 2); return true; })));
            right.Add(VentBlock.Section(w.T("reallife_ui_shop_settings", "Settings customers see")));
            int fee = s.FeeCents, free = s.FreeOverCents;
            right.Add(VentBlock.Stepper(w.T("reallife_ui_shop_fee", "Delivery fee"), s.FeeCents > 0 ? Cents(w, s.FeeCents) : w.T("reallife_ui_shop_free", "Free"),
                runs.Add(() => { act.Fee(place, (int)Math.Max(0, fee - FeeStep)); return true; }), fee > 0, true));
            runs.Add(() => { act.Fee(place, (int)(fee + FeeStep)); return true; });
            right.Add(VentBlock.Stepper(w.T("reallife_ui_shop_free_over", "Free delivery over"), s.FreeOverCents > 0 ? Cents(w, s.FreeOverCents) : w.T("reallife_ui_shop_never", "Never"),
                runs.Add(() => { act.FreeOver(place, (int)Math.Max(0, free - FreeStep)); return true; }), free > 0, true));
            runs.Add(() => { act.FreeOver(place, (int)(free + FreeStep)); return true; });
            string[] packing = { w.T("reallife_ui_shop_pack_30", "30 minutes"), w.T("reallife_ui_shop_pack_60", "1 hour"), w.T("reallife_ui_shop_pack_day", "Same day") };
            int pack = s.Packing;
            right.Add(VentBlock.Choice(w.T("reallife_ui_shop_packing", "Packing time"), packing[Math.Max(0, Math.Min(2, pack))], runs.Add(() => { act.Packing(place,
                (pack + 1) % 3); return true; })));
            right.Add(VentBlock.Switch(w.T("reallife_ui_shop_night", "Take orders at night, held until 06:00"), s.Night, runs.Add(() => { act.Toggle(place, 0); return true; })));
            right.Add(VentBlock.Switch(w.T("reallife_ui_shop_match", "Match the lowest rival price"), s.Match, runs.Add(() => { act.Toggle(place, 1); return true; })));
            right.Add(VentBlock.Switch(w.T("reallife_ui_shop_stock", "Show what is in stock"), s.ShowStock, runs.Add(() => { act.Toggle(place, 2); return true; })));
            right.Add(VentBlock.Section(w.T("reallife_ui_shop_area", "Delivery area")));
            for (int i = 0; i < s.Areas.Length && i < 8; i++)
            {
                int d = i;
                right.Add(VentBlock.Switch(s.Areas[i].Name, s.Areas[i].Served, runs.Add(() => { act.Area(place, d); return true; })));
            }
            if (!string.IsNullOrEmpty(s.HostingLine))
            {
                right.Add(VentBlock.Note(s.HostingLine, s.Offline ? UiRole.Warn : UiRole.None));
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        private static string WayName(VentWords w, int way) => way == 0 ? w.T("reallife_ui_shop_way_vans", "Your own vans") : w.T("reallife_ui_shop_way_courier", "A courier");

        private static string PromiseName(VentWords w, int promise) => promise == 0 ? w.T("reallife_ui_shop_promise_same", "Same day") : w.T("reallife_ui_shop_promise_next", "Next day");

        // The page that opens a site for a shop or warehouse with none: which place, the quality, the way and the promise, what it costs and brings, and the one button.
        private static void OpenPage(VentModel m, VentView v, ShopFacts f, IShopActions act, VentWords w, VentRuns runs)
        {
            ShopCandidateFact c = f.Candidates[0];
            bool known = false;
            for (int i = 0; i < f.Candidates.Length; i++)
            {
                if (f.Candidates[i].Key == v.S2)
                {
                    c = f.Candidates[i];
                    known = true;
                }
            }
            if (!known)
            {
                v.S2 = c.Key;
                v.A = Math.Min(1, f.Quotes.Length - 1);
                v.B = 1;
                v.C = 1;
            }
            int quality = Math.Max(0, Math.Min(f.Quotes.Length - 1, v.A)), way = Math.Max(0, Math.Min(1, v.B)), promise = Math.Max(0, Math.Min(1, v.C));
            ShopQuoteFact q = f.Quotes[quality];
            m.Sub = f.Sites.Length > 0;
            m.Next = w.F("reallife_online_open_title", "{business}: open an online shop", "business", c.Name);
            if (f.Sites.Length > 0)
            {
                m.HeadActions = new[]
                {
                    new UiActionModel { Label = w.T("reallife_online_button_back", "Back"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Back, Key = UiAction.Back, Command = UiAppWindow.ActionCommand,
                        Arg = VentFace.BackArg }
                };
            }
            m.HeroFigures = new[]
            {
                new UiFigureModel { Label = w.T("reallife_ui_shop_setup_label", "Set-up"), Value = Cents(w, q.SetUpCents) },
                new UiFigureModel { Label = w.T("reallife_ui_shop_hosting_month", "Hosting a month"), Value = Cents(w, q.HostingCents) },
                new UiFigureModel { Label = w.T("reallife_ui_shop_orders_day", "Orders a day"), Value = q.PerDay.ToString() }
            };
            var left = new List<VentBlock>(8);
            var right = new List<VentBlock>(8);
            left.Add(VentBlock.Section(w.T("reallife_ui_shop_site_sec", "The site")));
            if (f.Candidates.Length > 1)
            {
                int at = Array.IndexOf(f.Candidates, c);
                left.Add(VentBlock.Choice(w.T("reallife_ui_shop_open_for", "Open it for"), c.Name + " (" + c.Type + ")",
                    runs.Add(() => { v.S2 = f.Candidates[(at + 1) % f.Candidates.Length].Key; return true; })));
            }
            else
            {
                left.Add(VentBlock.Row(w.T("reallife_ui_shop_open_for", "Open it for"), c.Name + " (" + c.Type + ")"));
            }
            left.Add(VentBlock.Choice(w.T("reallife_ui_shop_quality", "Quality"), q.Name, runs.Add(() => { v.A = (quality + 1) % f.Quotes.Length; return true; })));
            left.Add(VentBlock.Section(w.T("reallife_ui_shop_delivery_sec", "Delivery")));
            left.Add(VentBlock.Choice(w.T("reallife_ui_shop_way", "Delivered by"), WayName(w, way), runs.Add(() => { v.B = (way + 1) % 2; return true; })));
            left.Add(VentBlock.Choice(w.T("reallife_ui_shop_promise", "Delivery promise"), PromiseName(w, promise), runs.Add(() => { v.C = (promise + 1) % 2; return true; })));
            right.Add(VentBlock.Section(w.T("reallife_ui_shop_open_cost", "What it costs and brings")));
            right.Add(VentBlock.Row(w.T("reallife_ui_shop_setup_label", "Set-up"), Cents(w, q.SetUpCents)));
            if (f.InHouse)
            {
                right.Add(VentBlock.Note(w.F("reallife_online_open_agency", "Your own web development agency builds it: {share} off.", "share", f.AgencyShare)));
            }
            right.Add(VentBlock.Row(w.T("reallife_ui_shop_hosting_label", "Hosting"), w.F("reallife_online_open_hosting_value", "{amount} every {days} days",
                "amount", Cents(w, q.HostingCents), "days", f.MonthDays.ToString())));
            right.Add(VentBlock.Row(w.T("reallife_ui_shop_orders_day", "Orders a day"), w.F("reallife_online_open_orders_value", "about {orders}, {most} at most",
                "orders", q.PerDay.ToString(), "most", q.Most.ToString())));
            if (c.Mbps == 0)
            {
                right.Add(VentBlock.Note(w.F("reallife_online_open_net_none", "{business} has no internet connection: a shop there takes no orders until it has one. Buy a plan in the Utilities app.",
                    "business", c.Name), UiRole.Warn));
            }
            else if (c.Mbps > 0)
            {
                right.Add(VentBlock.Note(w.F("reallife_online_open_net", "Its connection, {mbps} Mbps, allows up to {most} orders a day.", "mbps", c.Mbps.ToString(), "most",
                    (quality < c.NetMost.Length ? c.NetMost[quality] : q.Most).ToString())));
            }
            bool full = f.Sites.Length >= f.SitesMost;
            right.Add(VentBlock.Note(full ? w.T("reallife_online_open_full", "You already have as many online shops as you can run. Close one first.")
                : w.T("reallife_online_open_note", "Everything the place stocks goes on the shop at its own prices. Change that on the Catalogue tab."), full ? UiRole.Warn : UiRole.None));
            string key = c.Key;
            right.Add(VentBlock.Buttons(new UiActionModel { Label = w.T("reallife_online_button_open", "Open an online shop"), Kind = UiButtonKind.Primary, Icon = UiIcon.Plus, Key = UiAction.Alt,
                Disabled = full, Arg = runs.Add(() => { act.OpenSite(key, quality, way, promise); return true; }) }));
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        private static void Orders(VentModel m, VentView v, ShopSiteFact s, IShopActions act, VentWords w, VentRuns runs)
        {
            var rows = new List<UiDataRow>(s.Open.Length + s.Done.Length);
            var keys = new List<string>(s.Open.Length + s.Done.Length);
            int selected = -1;
            ShopOrderFact chosen = null;
            foreach (ShopOrderFact o in s.Open)
            {
                rows.Add(OrderRow(w, o, o.Stage, UiRole.Notice));
                keys.Add(OrderKey + o.Id);
                if (v.Pick == OrderKey + o.Id)
                {
                    selected = rows.Count - 1;
                    chosen = o;
                }
            }
            foreach (ShopOrderFact o in s.Done)
            {
                rows.Add(OrderRow(w, o, o.Returned ? w.T("reallife_ui_shop_returned", "Returned") : o.Late ? w.T("reallife_ui_shop_late",
                    "Delivered late") : w.T("reallife_ui_shop_delivered", "Delivered"),
                    o.Returned || o.Late ? UiRole.Warn : UiRole.Ok));
                keys.Add(string.Empty);
            }
            var table = new UiDataTableModel
            {
                Columns = new[]
                {
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_customer", "Customer"), Kind = UiCellKind.Person, Width = 0f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_items", "Items"), Kind = UiCellKind.Text, Width = 0f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_district", "District"), Kind = UiCellKind.Text, Width = 128f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_total", "Total"), Kind = UiCellKind.Money, Width = 104f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_stage", "Stage"), Kind = UiCellKind.Chip, Width = 152f }
                },
                Rows = rows.ToArray(), RowCount = rows.Count, Selected = selected, EmptyIcon = UiIcon.Package,
                EmptyTitle = w.T("reallife_ui_shop_no_orders", "No orders yet"), EmptyBody = w.T("reallife_ui_shop_orders_how",
                    "Orders come in as customers find the site. Open ones show their stage, finished ones are kept here.")
            };
            m.HeroFigures = new[]
            {
                new UiFigureModel { Label = w.T("reallife_ui_shop_open_orders", "Open orders"), Value = s.Open.Length.ToString() },
                new UiFigureModel { Label = w.T("reallife_ui_shop_overdue", "Overdue"), Value = s.Overdue.ToString() },
                new UiFigureModel { Label = w.T("reallife_ui_shop_takings_today", "Takings today"), Value = Cents(w, s.Takings) }
            };
            m.Left = new[] { new VentBlock { Kind = VentBlockKind.Table, Table = table, RowKeys = keys.ToArray(), Base = UiDataTable.First } };
            var right = new List<VentBlock>(8);
            if (chosen != null)
            {
                string place = s.Key;
                int id = chosen.Id;
                right.Add(VentBlock.Section(w.F("reallife_ui_shop_order_n", "Order {id}", "id", chosen.Id.ToString())));
                right.Add(VentBlock.Row(w.T("reallife_ui_shop_col_customer", "Customer"), chosen.Customer));
                right.Add(VentBlock.Row(w.T("reallife_ui_shop_col_district", "District"), chosen.District));
                right.Add(VentBlock.Row(w.T("reallife_ui_shop_col_stage", "Stage"), chosen.Stage));
                right.Add(VentBlock.Row(w.T("reallife_ui_shop_col_total", "Total"), Cents(w, chosen.Total)));
                right.Add(VentBlock.Note(chosen.Items));
                right.Add(VentBlock.Buttons(
                    new UiActionModel { Label = w.T("reallife_ui_shop_refund", "Refund now"), Kind = UiButtonKind.Destructive, Icon = UiIcon.Coin,
                        Disabled = !chosen.CanRefund, Arg = runs.Add(() => { act.Refund(place, id); v.Pick = null; return true; }) },
                    new UiActionModel { Label = w.T("reallife_ui_shop_send", "Send the courier"), Kind = UiButtonKind.Primary, Icon = UiIcon.Truck, Key = UiAction.Alt,
                        Disabled = !chosen.CanSend, Arg = runs.Add(() => { act.Courier(place, id); return true; }) }));
            }
            else if (s.Open.Length > 0)
            {
                right.Add(VentBlock.Note(w.T("reallife_ui_shop_order_pick", "Pick an open order to refund it now or send the courier for it.")));
            }
            m.Right = right.ToArray();
        }

        private static UiDataRow OrderRow(VentWords w, ShopOrderFact o, string stage, UiRole tone) => new UiDataRow
        {
            Cells = new[] { o.Customer, o.Items, o.District, Cents(w, o.Total), stage }, Values = new[] { 0, 0, 0, 0, 0 }, Hue = VentWords.HueOf(o.Customer),
            Tones = new[] { UiRole.None, UiRole.None, UiRole.None, UiRole.None, tone }, Subs = new string[5]
        };

        // A column of its own width, never narrower than its title needs on two lines in the language: the kit squeezes the fixed columns down to their floor when the product's name needs room.
        private static UiDataColumn Own(VentWords w, string key, string english, UiCellKind kind, float least)
        {
            string title = w.T(key, english);
            return new UiDataColumn { Title = title, Kind = kind, Width = UiDataTableWidths.OfHead(title, least) };
        }

        private static void Catalogue(VentModel m, VentView v, ShopSiteFact s, IShopActions act, VentWords w, VentRuns runs)
        {
            var rows = new List<UiDataRow>(s.Lines.Length);
            var keys = new List<string>(s.Lines.Length);
            var steps = new List<int>(s.Lines.Length);
            string place = s.Key;
            string going = w.T("reallife_ui_shop_col_going", "Going price");   // a line under the product's name: the table has room for no column of its own for it
            for (int i = 0; i < s.Lines.Length; i++)
            {
                ShopLineFact l = s.Lines[i];
                string item = l.Item;
                long own = l.AskCents;
                long step = Math.Max(1, own / 20);
                int less = runs.Add(() => { act.Price(place, item, (int)Math.Max(1, own - step)); return true; });
                runs.Add(() => { act.Price(place, item, (int)(own + step)); return true; });
                steps.Add(less);
                rows.Add(new UiDataRow
                {
                    Cells = new[] { l.Name, l.Stock.ToString(), Cents(w, l.AskCents), l.RivalCents > 0 ? Cents(w, l.RivalCents) : "-", l.SoldWeek.ToString(),
                        l.On ? w.T("reallife_online_state_offered", "On the site") : w.T("reallife_online_state_not_offered", "Off the site") },
                    Values = new[] { (int)UiIcon.Package, 0, UiDataTable.CanLess | UiDataTable.CanMore, 0, 0, 0 },
                    Tones = new[] { UiRole.None, l.On && l.Stock == 0 ? UiRole.DangerText : UiRole.None, UiRole.None, UiRole.None, UiRole.None, l.On ? UiRole.Ok : UiRole.Muted },
                    Subs = new[] { l.GoingCents > 0 ? going + " " + Cents(w, l.GoingCents) : null, null, null, null, null, null }
                });
                keys.Add(LineKey + l.Item);
            }
            var table = new UiDataTableModel
            {
                Columns = new[]
                {
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_product", "Product"), Kind = UiCellKind.Tile, Width = 0f },
                    Own(w, "reallife_ui_shop_col_stock", "In stock", UiCellKind.Figure, 72f),
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_price", "Your price"), Kind = UiCellKind.Stepper, Width = UiDataTable.StepperWidth },
                    Own(w, "reallife_ui_shop_col_rival", "Lowest rival", UiCellKind.Money, 88f),
                    Own(w, "reallife_ui_shop_col_sold", "Sold in a week", UiCellKind.Figure, 72f),
                    Own(w, "reallife_ui_shop_col_state", "State", UiCellKind.Chip, 120f)
                },
                Rows = rows.ToArray(), RowCount = rows.Count, Selected = -1, EmptyIcon = UiIcon.Tag,
                EmptyTitle = w.T("reallife_ui_shop_no_lines", "No product on the site"), EmptyBody = w.T("reallife_ui_shop_lines_how",
                    "Products in stock at the building can be put on the site and priced here.")
            };
            m.Left = new[] { new VentBlock { Kind = VentBlockKind.Table, Table = table, RowKeys = keys.ToArray(), RowRuns = steps.ToArray(), Base = UiDataTable.First } };
            // The pick of a row opens its switch beside the table.
            var right = new List<VentBlock>(4);
            ShopLineFact chosen = null;
            for (int i = 0; i < s.Lines.Length; i++)
            {
                chosen = v.Pick == LineKey + s.Lines[i].Item ? s.Lines[i] : chosen;
            }
            if (chosen != null)
            {
                string item = chosen.Item;
                bool on = chosen.On;
                right.Add(VentBlock.Section(chosen.Name));
                right.Add(VentBlock.Switch(w.T("reallife_ui_shop_on_site", "On the site"), on, runs.Add(() => { act.Offer(place, item, !on); return true; })));
                right.Add(VentBlock.Row(w.T("reallife_ui_shop_missed_week", "Asked for and not there, a week"), chosen.MissedWeek.ToString()));
            }
            else
            {
                right.Add(VentBlock.Note(w.T("reallife_ui_shop_pick_line", "Pick a product to put it on the site or take it off. Prices step with the minus and plus.")));
            }
            m.Right = right.ToArray();
        }

        // ------------------------------------------------------------------------------------------------- the shop as customers see it

        private static string Stars(VentWords w, int halves, int count) =>
            halves < 0 ? w.T("reallife_ui_shop_no_reviews", "No reviews yet") : w.F("reallife_ui_shop_rated", "{stars} stars, {count} reviews", "stars",
                (halves / 2f).ToString("0.0"), "count", count.ToString());

        private static string PriceLine(VentWords w, ShopProductFact p) => p.WasCents > p.Cents ? w.Price(p.Cents) + " (" + w.F("reallife_ui_shop_was", "was {price}", "price",
            w.Price(p.WasCents)) + ")" : w.Price(p.Cents);

        private static bool Hits(string text, string query) => string.IsNullOrEmpty(query) || text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private static void Store(VentModel m, VentView v, ShopSiteFact s, IShopActions act, VentWords w, VentRuns runs)
        {
            string pick = v.Pick;
            m.Sub = pick != null;
            string brand = w.T("reallife_ui_shop_brand", "Brownstone");
            if (pick == BasketKey)
            {
                Basket(m, v, s, w, runs, brand);
                return;
            }
            if (pick != null && pick.StartsWith(ProductKey, StringComparison.Ordinal))
            {
                for (int i = 0; i < s.Products.Length; i++)
                {
                    if (pick == ProductKey + s.Products[i].Item)
                    {
                        Product(m, v, s, s.Products[i], act, w, runs, brand);
                        return;
                    }
                }
            }
            if (pick != null && pick.StartsWith(RivalKey, StringComparison.Ordinal))
            {
                for (int i = 0; i < s.Rivals.Length; i++)
                {
                    if (pick == RivalKey + s.Rivals[i].Index)
                    {
                        Rival(m, v, s.Rivals[i], w, runs, brand);
                        return;
                    }
                }
            }
            v.Pick = null;
            m.Sub = false;
            m.Next = w.F("reallife_ui_shop_store_line", "{brand}: {name} as customers see it", "brand", brand, "name", s.Name);
            m.HeadActions = new[]
            {
                new UiActionModel { Label = w.T("reallife_ui_shop_basket", "Basket"), Kind = UiButtonKind.Secondary, Icon = UiIcon.ShoppingCart,
                    Command = UiAppWindow.ActionCommand, Arg = runs.Add(() => { v.From = null; v.Pick = BasketKey; return true; }) }
            };
            var left = new List<VentBlock>(4);
            var items = new List<VentItem>(s.Products.Length + 8);
            int hits = 0;
            for (int i = 0; i < s.Products.Length; i++)
            {
                ShopProductFact p = s.Products[i];
                string title = string.IsNullOrEmpty(p.Title) ? p.Name : p.Title;
                if (!p.On || !Hits(title, v.Query))
                {
                    continue;
                }
                hits++;
                string key = ProductKey + p.Item;
                items.Add(new VentItem
                {
                    Icon = UiIcon.Package, Title = title, Sub = s.Name + ", " + Stars(w, p.Halves, p.Count), Chip = p.OnlyLeft ? w.F("reallife_ui_shop_only_left",
                        "Only {n} left", "n", p.Stock.ToString()) : p.Express ? w.T("reallife_ui_shop_express", "Express") : null,
                    ChipTone = p.OnlyLeft ? UiRole.Warn : UiRole.Ok, Amount = PriceLine(w, p), Run = runs.Add(() => { v.From = null; v.Pick = key; return true; })
                });
                for (int r = 0; r < s.Rivals.Length; r++)
                {
                    ShopSellerFact seller = null;
                    for (int k = 0; k < p.Sellers.Length; k++)
                    {
                        seller = !p.Sellers[k].Mine && p.Sellers[k].Rival == s.Rivals[r].Index ? p.Sellers[k] : seller;
                    }
                    if (seller != null)
                    {
                        int rival = seller.Rival;
                        items.Add(new VentItem
                        {
                            Icon = UiIcon.Store, Title = title, Sub = seller.Name + ", " + Stars(w, seller.Halves, seller.Reviews),
                                Chip = seller.Express ? w.T("reallife_ui_shop_express", "Express") : null,
                            ChipTone = UiRole.Ok, Amount = w.Price(seller.Cents), Run = runs.Add(() => { v.From = null; v.Pick = RivalKey + rival; return true; })
                        });
                    }
                }
            }
            left.Add(new VentBlock { Kind = VentBlockKind.Search, Text = v.Query ?? string.Empty, Hint = w.T("reallife_ui_shop_search", "Search the marketplace"), Value = hits.ToString() });
            left.Add(new VentBlock
            {
                Kind = VentBlockKind.Items, Items = items.ToArray(), EmptyTitle = w.T("reallife_ui_shop_no_results", "Nothing matches"),
                    EmptyBody = w.T("reallife_ui_shop_no_results_how", "Clear the search to see every product on the marketplace.")
            });
            var keys = new List<string>(s.Rivals.Length);
            var rows = new List<UiDataRow>(s.Rivals.Length);
            foreach (ShopRivalFact r in s.Rivals)
            {
                rows.Add(new UiDataRow
                {
                    Cells = new[] { r.Name, r.Halves >= 0 ? (r.Halves / 2f).ToString("0.0") : "-", r.Reviews.ToString(), r.Express ? w.T("reallife_ui_shop_express",
                        "Express") : string.Empty },
                    Values = new[] { (int)UiIcon.Store, r.Halves, 0, 0 }, Tones = new[] { UiRole.None, UiRole.None, UiRole.None, UiRole.Ok }, Subs = new string[4]
                });
                keys.Add(RivalKey + r.Index);
            }
            var table = new UiDataTableModel
            {
                Columns = new[]
                {
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_seller", "Other sellers"), Kind = UiCellKind.Tile, Width = 0f },
                    new UiDataColumn { Title = w.T("reallife_ui_bra_col_rating", "Rating"), Kind = UiCellKind.Stars, Width = 112f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_reviews", "Reviews"), Kind = UiCellKind.Figure, Width = 88f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_badge", "Badge"), Kind = UiCellKind.Chip, Width = 112f }
                },
                Rows = rows.ToArray(), RowCount = rows.Count, Selected = -1, EmptyIcon = UiIcon.Store,
                EmptyTitle = w.T("reallife_ui_shop_no_rivals", "No rival sells here yet"), EmptyBody = null
            };
            m.Left = left.ToArray();
            m.Right = new[] { new VentBlock { Kind = VentBlockKind.Table, Table = table, RowKeys = keys.ToArray(), Base = UiDataTable.First } };
        }

        private static void Product(VentModel m, VentView v, ShopSiteFact s, ShopProductFact p, IShopActions act, VentWords w, VentRuns runs, string brand)
        {
            string title = string.IsNullOrEmpty(p.Title) ? p.Name : p.Title;
            m.Next = w.F("reallife_ui_shop_product_line", "{brand}: {name}", "brand", brand, "name", title);
            m.HeadActions = new[] { new UiActionModel { Label = w.T("reallife_brand_back", "Back"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Back, Key = UiAction.Back,
                Command = UiAppWindow.ActionCommand, Arg = VentFace.BackArg } };
            string place = s.Key, item = p.Item;
            var left = new List<VentBlock>(14);
            left.Add(new VentBlock
            {
                Kind = VentBlockKind.Items,
                Items = new[] { new VentItem { Icon = UiIcon.Package, Title = title, Sub = s.Name + ", " + Stars(w, p.Halves, p.Count),
                    Chip = p.Express ? w.T("reallife_ui_shop_express", "Express") : null, ChipTone = UiRole.Ok, Run = -1 } }
            });
            left.Add(VentBlock.Figures(
                new UiFigureModel { Label = w.T("reallife_ui_shop_price", "Price"), Value = w.Price(p.Cents) },
                new UiFigureModel { Label = w.T("reallife_ui_shop_was_label", "Was"), Value = p.WasCents > p.Cents ? w.Price(p.WasCents) : "-",
                    Change = p.PercentOff > 0 ? "-" + p.PercentOff + "%" : null, Good = true },
                new UiFigureModel { Label = w.T("reallife_ui_shop_stock_label", "In stock"), Value = p.OnlyLeft ? w.F("reallife_ui_shop_only_left", "Only {n} left", "n",
                    p.Stock.ToString()) : p.Stock > 0 ? p.Stock.ToString() : w.T("reallife_ui_shop_sold_out", "Sold out") }));
            left.Add(VentBlock.Row(w.T("reallife_ui_shop_arrives_label", "Arrives"), p.Arrives));
            if (!string.IsNullOrEmpty(p.Desc))
            {
                left.Add(VentBlock.Note(p.Desc));
            }
            left.Add(VentBlock.Section(w.T("reallife_ui_shop_reviews_sec", "Reviews")));
            for (int star = 5; star >= 1; star--)
            {
                int n = p.Breakdown[star - 1];
                left.Add(VentBlock.Meter(w.F("reallife_ui_shop_n_stars", "{n} stars", "n", star.ToString()), p.Count > 0 ? n * 100 / p.Count : 0, n.ToString()));
            }
            var reviews = new List<VentItem>(p.Reviews.Length);
            foreach (ShopReviewFact r in p.Reviews)
            {
                int note = r.Index;
                reviews.Add(new VentItem
                {
                    Face = r.Name, Hue = VentWords.HueOf(r.Name), Title = r.Name, Sub = string.IsNullOrEmpty(r.Reply) ? r.District : w.F("reallife_ui_shop_you_answered",
                        "You answered: {text}", "text", r.Reply),
                    Chip = w.F("reallife_ui_shop_n_stars", "{n} stars", "n", r.Stars.ToString()), ChipTone = r.Stars >= 4 ? UiRole.Ok : UiRole.Warn,
                        Run = runs.Add(() => { act.Reply(place, note); return true; })
                });
            }
            left.Add(new VentBlock { Kind = VentBlockKind.Items, Items = reviews.ToArray(), EmptyTitle = w.T("reallife_ui_shop_no_reviews", "No reviews yet"),
                EmptyBody = w.T("reallife_ui_shop_reviews_how", "Customers rate some of the orders that reach them. Press a review to answer it.") });
            var rows = new List<UiDataRow>(p.Sellers.Length);
            var keys = new List<string>(p.Sellers.Length);
            foreach (ShopSellerFact k in p.Sellers)
            {
                rows.Add(new UiDataRow
                {
                    Cells = new[] { k.Name, w.Price(k.Cents), k.Halves >= 0 ? (k.Halves / 2f).ToString("0.0") : "-", k.Express ? w.T("reallife_ui_shop_express", "Express") : string.Empty },
                    Values = new[] { (int)(k.Mine ? UiIcon.Store : UiIcon.Flag), 0, k.Halves, 0 }, Tones = new[] { UiRole.None, UiRole.None, UiRole.None, UiRole.Ok }, Subs = new string[4]
                });
                keys.Add(k.Mine ? string.Empty : RivalKey + k.Rival);
            }
            var table = new UiDataTableModel
            {
                Columns = new[]
                {
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_seller", "Other sellers"), Kind = UiCellKind.Tile, Width = 0f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_price", "Price"), Kind = UiCellKind.Money, Width = 96f },
                    new UiDataColumn { Title = w.T("reallife_ui_bra_col_rating", "Rating"), Kind = UiCellKind.Stars, Width = 112f },
                    new UiDataColumn { Title = w.T("reallife_ui_shop_col_badge", "Badge"), Kind = UiCellKind.Chip, Width = 104f }
                },
                Rows = rows.ToArray(), RowCount = rows.Count, Selected = -1, EmptyIcon = UiIcon.Store, EmptyTitle = w.T("reallife_ui_shop_no_rivals",
                    "No rival sells here yet"), EmptyBody = null
            };
            var right = new List<VentBlock>(4);
            right.Add(new VentBlock { Kind = VentBlockKind.Table, Table = table, RowKeys = keys.ToArray(), Base = UiDataTable.First });
            right.Add(VentBlock.Buttons(
                new UiActionModel { Label = w.T("reallife_ui_shop_edit_title", "Edit the title"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Pencil,
                    Arg = runs.Add(() => { act.Title(place, item); return true; }) },
                new UiActionModel { Label = w.T("reallife_ui_shop_edit_desc", "Edit the description"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Pencil,
                    Arg = runs.Add(() => { act.Describe(place, item); return true; }) }));
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }

        private static void Rival(VentModel m, VentView v, ShopRivalFact r, VentWords w, VentRuns runs, string brand)
        {
            m.Next = w.F("reallife_ui_shop_rival_line", "{brand}: {name}", "brand", brand, "name", r.Name);
            m.HeadActions = new[] { new UiActionModel { Label = w.T("reallife_brand_back", "Back"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Back, Key = UiAction.Back,
                Command = UiAppWindow.ActionCommand, Arg = VentFace.BackArg } };
            var items = new List<VentItem>(r.Lines.Length);
            foreach (ShopRivalLine l in r.Lines)
            {
                items.Add(new VentItem { Icon = UiIcon.Package, Title = l.Name, Sub = Stars(w, l.Halves, l.Count), Amount = w.Price(l.Cents), Run = -1 });
            }
            m.HeroFigures = new[]
            {
                new UiFigureModel { Label = w.T("reallife_ui_bra_col_rating", "Rating"), Value = r.Halves >= 0 ? (r.Halves / 2f).ToString("0.0") : "-" },
                new UiFigureModel { Label = w.T("reallife_ui_shop_reviews", "Reviews"), Value = r.Reviews.ToString() },
                new UiFigureModel { Label = w.T("reallife_ui_shop_col_badge", "Badge"), Value = r.Express ? w.T("reallife_ui_shop_express", "Express") : "-" }
            };
            m.Left = new[]
            {
                VentBlock.Section(w.T("reallife_ui_shop_rival_catalogue", "What they list")),
                new VentBlock { Kind = VentBlockKind.Items, Items = items.ToArray(), EmptyTitle = w.T("reallife_ui_shop_no_lines", "No product on the site"), EmptyBody = null }
            };
        }

        private static void Basket(VentModel m, VentView v, ShopSiteFact s, VentWords w, VentRuns runs, string brand)
        {
            m.Next = w.F("reallife_ui_shop_basket_line", "{brand}: a basket from {name}", "brand", brand, "name", s.Name);
            m.HeadActions = new[] { new UiActionModel { Label = w.T("reallife_brand_back", "Back"), Kind = UiButtonKind.Secondary, Icon = UiIcon.Back, Key = UiAction.Back,
                Command = UiAppWindow.ActionCommand, Arg = VentFace.BackArg } };
            ShopBasketFact b = s.Basket;
            if (b == null || b.Lines.Length == 0)
            {
                m.Empty = w.T("reallife_ui_shop_basket_none", "No order has come in yet. The basket shows the latest one as its customer saw it.");
                return;
            }
            var left = new List<VentBlock>(10);
            left.Add(VentBlock.Section(w.F("reallife_ui_shop_basket_of", "Basket of {customer}", "customer", b.Customer)));
            foreach (ShopBasketLine l in b.Lines)
            {
                left.Add(VentBlock.Row(l.Qty + " x " + l.Name, w.Price(l.Cents * l.Qty)));
            }
            left.Add(VentBlock.Row(w.T("reallife_ui_shop_subtotal", "Subtotal"), w.Price(b.Subtotal)));
            left.Add(VentBlock.Row(w.T("reallife_ui_shop_fee", "Delivery fee"), b.Fee > 0 ? w.Price(b.Fee) : w.T("reallife_ui_shop_free", "Free")));
            left.Add(VentBlock.Row(w.T("reallife_ui_shop_total", "Total"), w.Price(b.Total), UiRole.OkText));
            var right = new List<VentBlock>(4);
            right.Add(VentBlock.Section(w.T("reallife_ui_shop_delivery_sec", "Delivery")));
            right.Add(VentBlock.Row(w.T("reallife_ui_shop_arrives_label", "Arrives"), b.Arrives));
            if (b.FreeOver > 0)
            {
                right.Add(b.ToFree > 0 ? VentBlock.Note(w.F("reallife_ui_shop_to_free", "{amount} more and delivery is free.", "amount",
                    w.Price(b.ToFree))) : VentBlock.Note(w.T("reallife_ui_shop_is_free", "Delivery is free on this basket.")));
            }
            m.Left = left.ToArray();
            m.Right = right.ToArray();
        }
    }
}
