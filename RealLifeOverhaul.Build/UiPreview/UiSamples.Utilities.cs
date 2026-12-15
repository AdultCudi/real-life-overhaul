using System;
using System.Globalization;
using RealLifeOverhaul.Ui;

// The Utilities screen's samples: a save's facts for each state, written through the real build (UtilitiesBuild), so a shot shows
// what ships. Bills paid and due, plans with one chosen, the company in full, not founded, and digging its first district.
internal static partial class UiSamples
{
    public static readonly string[] UtilitiesStates =
    {
        "accounts", "accounts_paid", "accounts_phone", "accounts_new", "internet", "internet_choose", "internet_cut", "internet_new", "network", "network_new", "network_nohq",
        "network_dig", "network_young", "network_day5", "network_dig_list", "network_settings", "network_found", "network_extend", "network_sell", "network_sold", "network_long",
        "lines", "lines_held", "lines_none"
    };

    /// <summary>Money as the game writes it: whole dollars, or cents when there are some.</summary>
    public static string UtilitiesMoney(float money)
    {
        string sign = money < 0f ? "-" : string.Empty;
        money = Math.Abs(money);
        return sign + (money == (float)Math.Floor(money) ? "$" + ((long)money).ToString("N0", CultureInfo.InvariantCulture) : "$" + money.ToString("N2", CultureInfo.InvariantCulture));
    }

    public static UtilitiesWords UtilitiesWordsOf(UiWords t) => new UtilitiesWords(t, UtilitiesMoney, () => CultureInfo.InvariantCulture);

    public static UtilitiesFaceModel Utilities(UiWords t, string state)
    {
        UtilitiesFaceModel m = UtilitiesBuild.Make(UtilitiesFactsOf(state), UtilitiesViewOf(state), UtilitiesWordsOf(t));
        m.Prompts = new[]
        {
            new UiPrompt { Action = UiAction.Move, Label = W(t, "reallife_ui_prompt_move", "Move") },
            new UiPrompt { Action = UiAction.Confirm, Label = W(t, "reallife_ui_prompt_select", "Select") },
            new UiPrompt { Action = UiAction.Back, Label = W(t, "reallife_ui_prompt_back", "Back") }
        };
        return m;
    }

    public static UtilitiesView UtilitiesViewOf(string state)
    {
        var v = new UtilitiesView();
        if (state.StartsWith("internet", StringComparison.Ordinal))
        {
            v.Tab = 1;
            v.Option = state == "internet_choose" ? 3 : -1;
            v.Place = state == "internet_cut" ? 1 : 0;
        }
        else if (state.StartsWith("lines", StringComparison.Ordinal))
        {
            v.Tab = 3;
            v.Line = state == "lines_held" ? 2 : 0;
        }
        else if (state.StartsWith("network", StringComparison.Ordinal))
        {
            v.Tab = 2;
            v.Sheet = state == "network_dig_list" ? UtilitiesAsk.DigList : state == "network_settings" ? UtilitiesAsk.Settings : state == "network_found" ? UtilitiesAsk.Found
                : state == "network_extend" ? UtilitiesAsk.Extend : state == "network_sell" ? UtilitiesAsk.Sell : UtilitiesAsk.None;
            v.District = state == "network_extend" ? 2 : 0;
        }
        else
        {
            v.Account = state == "accounts_paid" ? 3 : state == "accounts_phone" ? 8 : 0;
        }
        return v;
    }

    public static UtilitiesFacts UtilitiesFactsOf(string state)
    {
        var f = new UtilitiesFacts { Ready = true, Day = state == "network_day5" ? 5 : 122, Office = "the utilities office at 14 Mercer Street", InstallFee = 60, InstallDays = 2, ContractMonths = 12 };
        f.ByPhone = state == "accounts_phone";
        f.GraceDays = 7;
        Accounts(f, state);
        Places(f, state);
        Network(f.Network, state, f.Day);
        Lines(f.Lines, state);
        return f;
    }

    // The Lines tab: a tender the company can bid on, one it cannot, a line held, and two results (one lost, one settled by the rivals).
    private static void Lines(UtilityLinesFact l, string state)
    {
        l.TabTitle = "Line tenders";
        l.TabIntro = "Cloud firms put out tenders for a dedicated line to one of their halls. Pick a row to read the quotes.";
        l.TabNotes = new[] { "A bid is made at your headquarters' desk. It needs a computer workstation with a chair that nobody is on the rota at." };
        if (state == "lines_none")
        {
            l.Headline = "Tenders open: 0. Lines held: 0.";
            return;
        }
        l.Headline = "Tenders open: 2. Lines held: 1.";
        l.Rows = new[]
        {
            Line("t|14", 0, "Codeharbour Software", "Midtown", "40 Gbps", "$44,900", "day 131", "Open, bid at your desk", 2, 40000, 44900, 131,
                new[] { "The carriers", "Fibreway Networks", "Signalhill Telecom", "Your cost to carry", "Undercut", "Match", "Premium" },
                new[] { "$56,000 a month, 21 days, 99.5% service", "$49,300 a month, 18 days, 98.5% service", "$59,300 a month, 18 days, 99.9% service", "$36,400 a month. Your lowest quote is $38,200.",
                        "$38,200 a month, $1,800 kept, about 61% to win", "$44,900 a month, $8,500 kept, about 38% to win", "$51,600 a month, $15,200 kept, about 19% to win" },
                new[] { 0, 0, 0, 0, 0, 0, 0 }, true),
            Line("t|27", 0, "Skyvault Systems", "Hell's Kitchen", "10 Gbps", "$14,100", "day 134", "Open, the rivals bid", 0, 10000, 14100, 134,
                new[] { "The carriers", "Signalhill Telecom" }, new[] { "$16,000 a month, 17 days, 99.5% service", "$16,960 a month, 14 days, 99.9% service" }, new[] { 0, 0 }, false),
            Line("l|9", 1, "Tallyrow Analytics", "Murray Hill", "5 Gbps", "$8,300", "day 552", "Live", 1, 5000, 8300, 552,
                new[] { "Live from", "Runs to", "Takings so far", "Cost to carry a month", "Kept a month" }, new[] { "day 112", "day 552", "$127,400", "$6,500", "$1,800" }, new[] { 0, 0, 0, 0, 1 }, false),
            Line("r|3", 2, "Shopfront Online", "Midtown", "100 Gbps", "$109,000", "day 96", "Lost to Wirecastle Broadband", 3, 100000, 109000, 96,
                new[] { "The carriers", "Wirecastle Broadband", "Your bid" }, new[] { "$120,000 a month, 28 days, 99.5% service", "$109,000 a month, 23 days, 99% service", "$114,000 a month. Match, Standard, live 21 days after you win." },
                new[] { 0, 0, 1 }, false),
            Line("r|8", 2, "Pixel Harbour Games", "Industry City", "40 Gbps", "$52,000", "day 71", "Went to Signalhill Telecom", 0, 40000, 52000, 71,
                new[] { "The carriers", "Signalhill Telecom" }, new[] { "$56,000 a month, 21 days, 99.5% service", "$52,000 a month, 18 days, 99.9% service" }, new[] { 0, 0 }, false)
        };
    }

    private static UtilityLineFact Line(string key, int kind, string buyer, string district, string size, string going, string when, string state, int tone, int mbps, int money, int day,
        string[] labels, string[] values, int[] tones, bool go)
    {
        return new UtilityLineFact
        {
            Key = key, Kind = kind, Buyer = buyer, District = district, Size = size, Going = going, When = when, State = state, StateTone = tone, Mbps = mbps, GoingMoney = money, WhenDay = day,
            Title = buyer, Intro = buyer + " wants a " + size + " line in " + district + ". Bids close on " + when + ".", Chip = state, ChipTone = tone, Labels = labels, Values = values, Tones = tones,
            Notes = go ? new[] { "A bid is made at your headquarters' desk. It needs a computer workstation with a chair that nobody is on the rota at." } : new string[0], CanGo = go
        };
    }

    private static UtilityAccountFact Bill(string place, int service, bool home, string provider, UtilityBillState st, int sofar, int owed, int due, bool auto, string units)
    {
        string words = st == UtilityBillState.Paid || st == UtilityBillState.Due || st == UtilityBillState.Overdue ? "Supplied" : st == UtilityBillState.Cut ? "Cut off"
            : st == UtilityBillState.Temporary ? "Temporary supply until day 130" : "Connects on day 124";
        return new UtilityAccountFact
        {
            Key = place + "|" + service, Place = place, Service = service, Home = home, Provider = provider, State = st, StateText = words, SoFar = sofar, Owed = owed, DueDay = due,
            AutoDebit = auto, CanDebit = true, Units = units, LastBill = owed > 0 ? owed : sofar > 0 ? sofar + 12 : 0, LastBillDay = 118, Deposit = home ? 0 : 150, DepositLeft = 4
        };
    }

    private static void Accounts(UtilitiesFacts f, string state)
    {
        if (state == "accounts_new" || state.StartsWith("internet_new", StringComparison.Ordinal))
        {
            f.Accounts = new UtilityAccountFact[0];
            return;
        }
        const string power = "City Light and Power", water = "Riverside Water";
        UtilityAccountFact cut = Bill("Corner Garage", 0, false, power, UtilityBillState.Cut, 0, 0, 0, false, "0.0");
        cut.Offer = UtilityOffer.Reconnect;
        cut.ApplyCost = 95;
        cut.ApplyDeposit = 0;
        cut.ApplyFee = 95;
        UtilityAccountFact temporary = Bill("31 Hudson Street", 1, true, water, UtilityBillState.Temporary, 22, 0, 0, true, "4.10");
        temporary.Offer = UtilityOffer.Apply;
        temporary.ApplyCost = 140;
        temporary.ApplyDeposit = 140;
        f.Accounts = new[]
        {
            Bill("Bloom Cafe", 0, false, power, UtilityBillState.Overdue, 118, 312, 119, false, "412.5"),
            Bill("Bloom Cafe", 1, false, water, UtilityBillState.Due, 41, 84, 124, true, "18.40"),
            Bill("Pioneer HQ", 0, false, power, UtilityBillState.Due, 96, 146, 124, true, "207.0"),
            Bill("7 4th Avenue", 0, true, power, UtilityBillState.Paid, 38, 0, 0, true, "96.2"),
            Bill("7 4th Avenue", 1, true, water, UtilityBillState.Paid, 9, 0, 0, true, "3.80"),
            Bill("7 4th Avenue", 2, true, "Kestrel Cable", UtilityBillState.Paid, 14, 0, 0, true, null),
            Bill("Bloom Cafe", 2, false, "Kestrel Cable", UtilityBillState.Paid, 27, 0, 0, true, null),
            Bill("Pioneer HQ", 1, false, water, UtilityBillState.Paid, 12, 0, 0, true, "5.10"),
            cut,
            temporary
        };
        foreach (UtilityAccountFact a in f.Accounts)
        {
            f.Owed += a.Owed;
            f.Month += a.SoFar;
        }
    }

    // The providers that reach a place, each with its plans; the one the place has marked.
    private static UtilityOptionFact[] Options(bool business, int current)
    {
        string[] names = { "Kestrel Cable", "Brightvein Fibre", "Aerowave Wireless", "Copperhill DSL", "Your network" };
        string[] kinds = { "cable", "fibre", "fixed wireless", "copper line", "fibre" };
        int[][] speeds = { new[] { 100, 300, 1000 }, new[] { 300, 1000, 2000 }, new[] { 50, 150 }, new[] { 25, 75 }, new[] { 300, 1000, 2000 } };
        int[][] cents = { new[] { 4500, 6500, 8500 }, new[] { 6000, 8000, 11000 }, new[] { 3500, 5000 }, new[] { 2500, 3800 }, new[] { 0, 0, 0 } };
        var list = new System.Collections.Generic.List<UtilityOptionFact>(14);
        int at = 0;
        for (int p = 0; p < 5; p++)
        {
            for (int i = 0; i < speeds[p].Length; i++)
            {
                int price = cents[p][i] * (business ? 18 : 10) / 10;
                list.Add(new UtilityOptionFact
                {
                    Provider = p, Plan = i, ProviderName = names[p], Kind = kinds[p], Mbps = speeds[p][i], ContractCents = price, MonthlyCents = price * 12 / 10, Own = p == 4,
                    Current = at == current, Speed = business ? "At this speed its people would work at 96%. An online shop here could take 88% of the orders a day its site allows." : null
                });
                at++;
            }
        }
        return list.ToArray();
    }

    private static void Places(UtilitiesFacts f, string state)
    {
        if (state == "internet_new" || state == "accounts_new")
        {
            f.Places = new UtilityPlaceFact[0];
            return;
        }
        var home = new UtilityPlaceFact
        {
            Key = "7 4th Avenue", Name = "7 4th Avenue", Home = true, Connected = true, Provider = "Kestrel Cable", ProviderIndex = 0, Mbps = 300, PriceCents = 6500, StateText = "Supplied",
            ContractText = "until day 330; leaving now costs $208", OnContract = true, ExitFee = 208, District = "Midtown", Options = Options(false, 1)
        };
        var cafe = new UtilityPlaceFact
        {
            Key = "Bloom Cafe", Name = "Bloom Cafe", Connected = true, Provider = "Aerowave Wireless", ProviderIndex = 2, Mbps = 150, PriceCents = 9000, StateText = "Supplied",
            ContractText = "Month by month", District = "Garment District", Options = Options(true, 7)
        };
        var hq = new UtilityPlaceFact
        {
            Key = "Pioneer HQ", Name = "Pioneer HQ", Connected = true, Down = state != "internet_cut", Cut = state == "internet_cut", Needs = true, Provider = "Brightvein Fibre", ProviderIndex = 1,
            Mbps = 1000, PriceCents = 14400, StateText = "Supplied", ContractText = "Month by month", District = "Midtown", Options = Options(true, 4)
        };
        var empty = new UtilityPlaceFact { Key = "31 Hudson Street", Name = "31 Hudson Street", Home = true, District = "Murray Hill", Options = Options(false, -1) };
        f.Places = state == "internet_cut" ? new[] { home, hq, cafe, empty } : new[] { home, cafe, hq, empty };
        if (state == "internet_cut")
        {
            hq.Owes = true;
        }
    }

    private static readonly string[] SampleDistricts = { "Midtown", "Garment District", "Murray Hill", "Hell's Kitchen", "Lower Manhattan", "Industry City", "The Hamptons" };
    private static readonly int[] SampleHomes = { 6200, 4800, 3900, 5100, 2700, 4400, 2100 };

    private static void Network(UtilityNetworkFact n, string state, int day)
    {
        bool running = state == "network" || state == "network_dig" || state == "network_young" || state == "network_dig_list" || state == "network_settings" || state == "network_extend"
            || state == "network_sell" || state == "network_long";
        n.State = state == "network_sold" ? 2 : running ? 1 : 0;
        n.HasHeadquarters = state != "network_nohq";
        n.HeadquartersName = "Pioneer HQ";
        n.Licence = 1000000;
        n.DigLeast = 1000000;
        n.DigMost = 2400000;
        n.BuildMonths = 2;
        n.FoundedDay = 118;
        n.SoldDay = 121;
        n.SalePrice = 3480000;
        n.BuyerName = "Harbour Fibre";
        n.PriceShare = 1000;
        n.PriceLeast = 500;
        n.PriceMost = 2000;
        n.PriceStep = 50;
        n.Maintenance = 1000;
        n.MaintenanceLeast = 500;
        n.MaintenanceMost = 1500;
        n.MaintenanceStep = 100;
        n.Marketing = 2;
        n.OutagePerMille = 20;
        n.MarketingBudgets = new[] { 0, 10000, 25000, 50000, 100000, 250000, 500000 };
        n.SaleValue = 3480000;
        bool dig = state == "network_dig", young = state == "network_young";
        int[] customers = young ? new[] { 120, 0, 0, 0, 0, 0, 0 } : new[] { 3410, 2180, 1260, 1090, 480, 0, 0 };
        n.Districts = new UtilityDistrictFact[7];
        for (int i = 0; i < 7; i++)
        {
            int st = !running ? 0 : dig ? (i == 0 ? 1 : 0) : young ? (i == 0 ? 2 : 0) : i < 5 ? 2 : i == 5 ? 1 : 0;
            n.Districts[i] = new UtilityDistrictFact
            {
                Name = SampleDistricts[i], State = st, Homes = SampleHomes[i], Customers = st == 2 && !dig ? customers[i] : 0, ReadyDay = day + 3, DigCost = 1200000 + i * 120000, Upkeep = 9600 + i * 960,
                ExtendCost = state == "network_extend" && i == 2 ? 640000 : 0
            };
        }
        if (dig)
        {
            n.Districts[0].ReadyDay = day + 56;
        }
        int total = young ? 120 : running && !dig ? 8420 : 0;
        n.Customers = total;
        n.TakingsDay = young ? 202 : total > 0 ? 13754 : 0;
        n.UpkeepDay = young ? 310 : total > 0 ? 4310 : dig ? 120 : 0;
        n.Plans = new[]
        {
            new UtilityPlanFact { Mbps = 300, PriceCents = 5500, Customers = total * 500 / 1000 },
            new UtilityPlanFact { Mbps = 1000, PriceCents = 7500, Customers = total * 350 / 1000 },
            new UtilityPlanFact { Mbps = 2000, PriceCents = 10500, Customers = total * 150 / 1000 }
        };
        n.Rivals = new[]
        {
            new UtilityRivalFact { Name = "Kestrel Cable", Kind = "cable", Districts = 6, FromMbps = 100, ToMbps = 1000, FromCents = 4500 },
            new UtilityRivalFact { Name = "Brightvein Fibre", Kind = "fibre", Districts = 3, FromMbps = 300, ToMbps = 2000, FromCents = 6000 },
            new UtilityRivalFact { Name = "Aerowave Wireless", Kind = "fixed wireless", Districts = 7, FromMbps = 50, ToMbps = 150, FromCents = 3500 },
            new UtilityRivalFact { Name = "Copperhill DSL", Kind = "copper line", Districts = 7, FromMbps = 25, ToMbps = 75, FromCents = 2500 }
        };
        int days = young ? 3 : 60;
        n.Series = new int[days];
        for (int i = 0; i < days && total > 0; i++)
        {
            n.Series[i] = young ? 40 + i * 40 : 600 + (int)((total - 600) * Math.Pow(i / (double)(days - 1), 1.2));
        }
        n.SeriesFirstDay = day - days + 1;
        if (!running || dig)
        {
            n.Series = new int[0];
        }
    }
}
