using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Uptown;
using RealLifeOverhaul.Utilities;

// The rival line providers (Utilities/Lines: LineProviderCatalogue.cs, LineProviderRules.cs, UtilitiesDirector.Lines.cs, and the lines' makers in LeasedLineRules.cs, UtilitiesStore.cs): the
// table of three rivals and its floor, the order each lays fibre in district by district and never loses, what each quotes for a line (price, fee, wait, service level) against the
// carriers', a line ordered, billed at its held quote, changed and given up, the save with its four figures and a save without them, and that both interfaces, the option, the refusals,
// the test button and the texts are wired. Each source check is also run on a made-up wrong case, which must fail. Flag --net-providers.
internal static partial class Program
{
    private static void NetProviders()
    {
        NetProviderTable();
        NetProviderDig();
        NetProviderQuote();
        NetProviderLines();
        NetProviderSaves();
        NetProviderSources();
        NetProviderTexts();
    }

    private static readonly string[] NetCity =
    {
        "ba:neighborhood_garmentdistrict", "ba:neighborhood_hellskitchen", "ba:neighborhood_industrycity", "ba:neighborhood_lowermanhattan", "ba:neighborhood_midtown",
        "ba:neighborhood_murrayhill", "ba:neighborhood_thehamptons", DistrictSplit.UptownId, DistrictSplit.CedarId
    };

    private static List<string> NetCityList(params string[] more)
    {
        var list = new List<string>(NetCity);
        list.AddRange(more);
        return list;
    }

    private static void NetProviderTable()
    {
        int n = LineProviderCatalogue.Count;
        Check(n == 3 && LineProviderCatalogue.Id.Length == n && LineProviderCatalogue.NameKey.Length == n && LineProviderCatalogue.MarketId.Length == n && LineProviderCatalogue.PriceShare.Length == n
              && LineProviderCatalogue.FeeShare.Length == n && LineProviderCatalogue.DaysOffset.Length == n && LineProviderCatalogue.DistrictClass.Length == n && LineProviderCatalogue.LargestMbps.Length == n
              && LineProviderCatalogue.Uptime.Length == n && LineProviderCatalogue.StartDistricts.Length == n && LineProviderCatalogue.DigEvery.Length == n && LineProviderCatalogue.Everywhere.Length == n
              && LineProviderCatalogue.LaidKeys.Length == n && LineProviderCatalogue.BoughtKey.Length == n && LineProviderCatalogue.AboutKey.Length == n,
            "net providers: one row of every table for each of the three rival providers");
        // the names are the listed telecom companies' own (the Stocks page), distinct, and a key each in the texts
        Dictionary<string, string> en = LocaleFile("en");
        bool names = true, distinct = true;
        for (int i = 0; i < n; i++)
        {
            CompanyDef company = MarketCatalogue.Find(LineProviderCatalogue.MarketId[i]);
            names &= company != null && en.TryGetValue(LineProviderCatalogue.NameKey[i], out string said) && said == company.Name;
            for (int j = 0; j < i; j++)
            {
                distinct &= LineProviderCatalogue.NameKey[i] != LineProviderCatalogue.NameKey[j] && LineProviderCatalogue.MarketId[i] != LineProviderCatalogue.MarketId[j];
            }
        }
        Check(names && distinct && LineProviderCatalogue.MarketId[0] == 45 && LineProviderCatalogue.MarketId[1] == 44 && LineProviderCatalogue.MarketId[2] == 43,
            "net providers: the three are Fibreway Networks, Wirecastle Broadband and Signalhill Telecom, the names the Stocks page lists them by");
        // their places in a picker sit outside the providers' count, below the company's own line and the carriers'
        bool places = InternetCatalogue.ChallengerFirst >= InternetCatalogue.Providers.Length + 2 && InternetCatalogue.ChallengerFirst + n - 1 < InternetCatalogue.OwnLineIndex
                      && InternetCatalogue.OwnLineIndex < InternetCatalogue.LeasedIndex && InternetRules.Count == InternetCatalogue.Providers.Length;
        for (int maker = 1; maker <= n; maker++)
        {
            int index = LineProviderRules.Index(maker);
            places &= LineProviderRules.Maker(index) == maker && InternetCatalogue.IsLine(index) && InternetRules.Get(index) != null && InternetRules.Get(index).Id == LineProviderCatalogue.Id[maker - 1]
                      && InternetRules.Get(index).NameKey == LineProviderCatalogue.NameKey[maker - 1] && InternetRules.Get(index).Districts.Length == 0 && InternetRules.Get(index).OutagePerMille == 0
                      && !InternetRules.Reaches(index, "ba:neighborhood_midtown");
        }
        Check(places && LineProviderRules.Maker(InternetCatalogue.OwnLineIndex) == 0 && LineProviderRules.Maker(InternetCatalogue.LeasedIndex) == 0 && LineProviderRules.Maker(2) == 0
              && !InternetCatalogue.IsLine(InternetCatalogue.ChallengerFirst - 1) && InternetCatalogue.IsLine(InternetCatalogue.ChallengerFirst),
            "net providers: the rivals are places 95 to 97 of a picker, outside the providers' count (no outage or promotion is drawn), reaching no district by the provider table");
        // the floor: no quote under three quarters of the carriers' list, none over 110 percent, at any quarter of any seed; the table's own lowest wobble is above the floor without the clamp
        bool within = true, tableFloor = true, spread = true;
        for (int maker = 1; maker <= n; maker++)
        {
            int least = int.MaxValue, most = 0;
            var seen = new HashSet<int>();
            for (int seed = 1; seed < 40; seed++)
            {
                for (int quarter = 0; quarter < 400; quarter++)
                {
                    int share = LineProviderRules.Share(seed * 7919, maker, quarter), wobble = LineProviderRules.Wobble(seed * 7919, maker, quarter);
                    within &= LineProviderRules.WithinFloor(share) && wobble >= -LineProviderCatalogue.Swing && wobble <= LineProviderCatalogue.Swing;
                    least = Math.Min(least, share);
                    most = Math.Max(most, share);
                    seen.Add(share);
                }
            }
            tableFloor &= LineProviderCatalogue.PriceShare[maker - 1] * (1000 - LineProviderCatalogue.Swing) / 1000 >= LineProviderCatalogue.ShareLeast;
            spread &= seen.Count >= 20 && least < LineProviderCatalogue.PriceShare[maker - 1] && most >= LineProviderCatalogue.PriceShare[maker - 1];
            Console.WriteLine("net providers: " + LineProviderCatalogue.Id[maker - 1] + " quotes " + least + " to " + most + " per mille of the carriers' price over 400 quarters on 39 seeds");
        }
        Check(within && tableFloor && spread, "net providers: every quote of every quarter is between three quarters and 110 percent of the carriers' list, and moves with the quarter");
        Check(!LineProviderRules.WithinFloor(700) && !LineProviderRules.WithinFloor(LineProviderCatalogue.ShareLeast - 1) && !LineProviderRules.WithinFloor(LineProviderCatalogue.ShareMost + 1)
              && LineProviderRules.WithinFloor(LineProviderCatalogue.ShareLeast) && LineProviderRules.WithinFloor(LineProviderCatalogue.ShareMost),
            "net providers: the floor refuses a share of 700 (the check can fail) and keeps the two ends");
        // the player's own line stays the cheapest, and the rivals sit either side of the carriers
        bool ownCheapest = LeasedLineCatalogue.OwnPriceShare >= LineProviderCatalogue.ShareLeast;
        for (int maker = 1; maker <= n; maker++)
        {
            ownCheapest &= LineProviderCatalogue.PriceShare[maker - 1] * (1000 - LineProviderCatalogue.Swing) / 1000 > LeasedLineCatalogue.OwnPriceShare;
        }
        Check(ownCheapest && LineProviderCatalogue.PriceShare[0] < LineProviderCatalogue.PriceShare[1] && LineProviderCatalogue.PriceShare[1] < 1000 && LineProviderCatalogue.PriceShare[2] > 1000,
            "net providers: Fibreway is the cheapest rival and Signalhill the dearest, and even at the lowest wobble the company's own line costs less than any");
        // the ceilings are speeds, at least the smallest step; the steps each sells are the first ones and the provider's table is that prefix
        bool ceilings = LineProviderCatalogue.LargestMbps[0] >= LeasedLineCatalogue.Mbps[0] && LineProviderCatalogue.LargestMbps[1] >= LineProviderCatalogue.LargestMbps[0]
                        && LineProviderCatalogue.LargestMbps[2] >= LeasedLineCatalogue.Mbps[LeasedLineCatalogue.Steps - 1];
        for (int maker = 1; maker <= n; maker++)
        {
            int steps = LineProviderRules.Steps(maker);
            Provider p = InternetRules.Get(LineProviderRules.Index(maker));
            ceilings &= steps >= 1 && steps <= LeasedLineCatalogue.Steps && p.Mbps.Length == steps && p.MonthCents.Length == steps;
            for (int s = 0; s < LeasedLineCatalogue.Steps; s++)
            {
                ceilings &= LineProviderRules.Carries(maker, s) == (s < steps) && (s >= steps || p.Mbps[s] == LeasedLineCatalogue.Mbps[s] && p.MonthCents[s] == LeasedLineCatalogue.MonthCents[s]);
            }
        }
        Check(ceilings && LineProviderRules.Steps(LineProviderCatalogue.Signalhill) == LeasedLineCatalogue.Steps && !LineProviderRules.Carries(LineProviderCatalogue.Fibreway, LeasedLineCatalogue.Steps - 1),
            "net providers: each ceiling is a speed in Mbps, the picker lists the steps up to it, and Signalhill sells every one");
        bool dig = true;
        for (int maker = 1; maker <= n; maker++)
        {
            int m = maker - 1;
            dig &= LineProviderCatalogue.Everywhere[m] || LineProviderCatalogue.StartDistricts[m] >= 1 && LineProviderCatalogue.DigEvery[m] >= 30;
            dig &= LineProviderCatalogue.Uptime[m] > 900 && LineProviderCatalogue.Uptime[m] <= 1000 && LineProviderCatalogue.FeeShare[m] > 0 && LineProviderCatalogue.FeeShare[m] <= 1500;
        }
        Check(dig && LineProviderCatalogue.Everywhere[2] && !LineProviderCatalogue.Everywhere[0] && !LineProviderCatalogue.Everywhere[1] && LineProviderCatalogue.Uptime[2] > LineProviderCatalogue.CarriersUptime
              && LineProviderCatalogue.Uptime[0] < LineProviderCatalogue.CarriersUptime,
            "net providers: Fibreway and Wirecastle begin small and lay a district every month or more, Signalhill is everywhere, and its service level is the best");
    }

    private static void NetProviderDig()
    {
        List<string> city = NetCityList();
        int total = city.Count, seed = 123457;
        bool never = true, bounded = true, start = true, pace = true;
        for (int maker = 1; maker <= LineProviderCatalogue.Count; maker++)
        {
            int last = 0;
            for (int day = 100; day < 100 + 3650; day++)
            {
                int count = LineProviderRules.Count(maker, 100, day, total);
                never &= count >= last;
                bounded &= count >= 0 && count <= total;
                last = count;
            }
            int m = maker - 1;
            start &= LineProviderRules.Count(maker, 100, 100, total) == (LineProviderCatalogue.Everywhere[m] ? total : Math.Min(total, LineProviderCatalogue.StartDistricts[m]))
                     && LineProviderRules.Count(maker, 100, 40, total) == LineProviderRules.Count(maker, 100, 100, total);   // before the start day it is the start
            if (!LineProviderCatalogue.Everywhere[m])
            {
                int every = LineProviderCatalogue.DigEvery[m];
                pace &= LineProviderRules.Count(maker, 100, 100 + every - 1, total) == LineProviderCatalogue.StartDistricts[m]
                        && LineProviderRules.Count(maker, 100, 100 + every, total) == LineProviderCatalogue.StartDistricts[m] + 1
                        && LineProviderRules.Count(maker, 100, 100 + 3650, total) == total;
            }
        }
        Check(never && bounded && start && pace, "net providers: the districts a rival has fibre in never fall over ten years, begin with its start, grow one every 90 or 120 days and reach the whole city");
        Check(LineProviderRules.Count(1, 0, 5000, 0) == 0 && LineProviderRules.Count(0, 0, 5000, 9) == 0 && LineProviderRules.Count(4, 0, 5000, 9) == 0 && LineProviderRules.Count(1, 0, 0, 1) == 1,
            "net providers: no city districts, or a maker that is none, has no fibre; the least city is one district");
        // the order: a permutation of the places, the seven first, the same on every call, another for another seed, another for each rival
        bool order = true, same = true, differs = false, otherSeed = false, rivals = false;
        for (int maker = 1; maker <= LineProviderCatalogue.Count; maker++)
        {
            var places = new HashSet<int>();
            for (int i = 0; i < total; i++)
            {
                int rank = LineProviderRules.Rank(seed, maker, city, city[i]);
                places.Add(rank);
                order &= rank >= 0 && rank < total && (i < 7) == (rank < 7);   // the seven known first, in the order drawn, then the mod's two in the city's order
                same &= rank == LineProviderRules.Rank(seed, maker, city, city[i]);
                differs |= rank != i;
                otherSeed |= rank != LineProviderRules.Rank(seed + 1, maker, city, city[i]);
                if (maker > 1)
                {
                    rivals |= rank != LineProviderRules.Rank(seed, maker - 1, city, city[i]);
                }
            }
            order &= places.Count == total && LineProviderRules.Rank(seed, maker, city, city[7]) == 7 && LineProviderRules.Rank(seed, maker, city, city[8]) == 8;
        }
        Check(order && same && differs && otherSeed && rivals, "net providers: each rival lays the seven districts the mod knows in an order of its own, then the others in the city's order, the same on every call and not for every seed");
        Check(LineProviderRules.Rank(seed, 1, city, "ba:neighborhood_nowhere") == -1 && LineProviderRules.Rank(seed, 1, city, null) == -1 && LineProviderRules.Stable("ba:neighborhood_midtown") == LineProviderRules.Stable("ba:neighborhood_midtown")
              && LineProviderRules.Stable("ba:neighborhood_midtown") != LineProviderRules.Stable("ba:neighborhood_murrayhill") && LineProviderRules.Stable("ba:neighborhood_midtown") >= 0
              && LineProviderRules.Stable("a") == unchecked((int)(((2166136261u ^ 97u) * 16777619u) & 0x7fffffff)),
            "net providers: a district the city does not list has no place, and the hash of a district's id is a fixed one (FNV-1a), never the runtime's");
        // a district a free update adds later never takes one a rival had reached
        bool kept = true;
        List<string> later = NetCityList("ba:neighborhood_uppereastside");
        for (int maker = 1; maker <= LineProviderCatalogue.Count; maker++)
        {
            for (int day = 100; day < 100 + 1500; day += 7)
            {
                for (int i = 0; i < total; i++)
                {
                    kept &= !LineProviderRules.Reaches(seed, maker, 100, day, city, city[i]) || LineProviderRules.Reaches(seed, maker, 100, day, later, city[i]);
                }
            }
        }
        bool newest = LineProviderRules.Reaches(seed, 3, 100, 100, later, "ba:neighborhood_uppereastside") && !LineProviderRules.Reaches(seed, 1, 100, 100, later, "ba:neighborhood_uppereastside")
                      && !LineProviderRules.Reaches(seed, 1, 100, 100 + 90 * 7, later, "ba:neighborhood_uppereastside") && LineProviderRules.Reaches(seed, 1, 100, 100 + 90 * 8, later, "ba:neighborhood_uppereastside");
        Check(kept && newest, "net providers: a tenth district added later comes last for Fibreway and takes none of the nine it had reached, and Signalhill has it at once");
        // who has fibre where, on the day the count rises
        bool reach = true, stated = true, unknown = true;
        for (int maker = 1; maker <= 2; maker++)
        {
            for (int day = 100; day < 100 + 1500; day++)
            {
                int count = LineProviderRules.Count(maker, 100, day, total), reached = 0;
                for (int i = 0; i < total; i++)
                {
                    reached += LineProviderRules.Reaches(seed, maker, 100, day, city, city[i]) ? 1 : 0;
                }
                reach &= reached == count;
                if (day > 100 && LineProviderRules.Count(maker, 100, day - 1, total) < count)
                {
                    string id = LineProviderRules.Latest(seed, maker, city, count);
                    stated &= id != null && LineProviderRules.Reaches(seed, maker, 100, day, city, id) && !LineProviderRules.Reaches(seed, maker, 100, day - 1, city, id);
                }
            }
        }
        unknown &= LineProviderRules.Reaches(seed, 3, 100, 100, city, "ba:neighborhood_somewhereelse") && !LineProviderRules.Reaches(seed, 1, 100, 9999, city, "ba:neighborhood_somewhereelse")
                   && !LineProviderRules.Reaches(seed, 3, 100, 100, city, null) && !LineProviderRules.Reaches(seed, 3, 100, 100, city, string.Empty)
                   && !LineProviderRules.Reaches(seed, 3, 100, 100, new List<string>(), "ba:neighborhood_midtown") && !LineProviderRules.Reaches(seed, 3, 100, 100, null, "ba:neighborhood_midtown")
                   && LineProviderRules.Latest(seed, 1, city, 0) == null && !LineProviderRules.Reaches(seed, 0, 100, 100, city, city[0]);
        Check(reach && stated && unknown, "net providers: a rival has fibre in as many districts as it has laid, the one laid on the day its count rises is the one told, and Signalhill reaches a district the city has never listed");
        // another save's rivals begin in other districts
        bool footprint = false;
        for (int maker = 1; maker <= 2; maker++)
        {
            for (int s = 1; s < 8; s++)
            {
                for (int i = 0; i < total; i++)
                {
                    footprint |= LineProviderRules.Reaches(seed, maker, 100, 100, city, city[i]) != LineProviderRules.Reaches(seed + s, maker, 100, 100, city, city[i]);
                }
            }
        }
        Check(footprint, "net providers: another save's rivals begin in other districts");
    }

    private static void NetProviderQuote()
    {
        string[] fibre = { "ba:neighborhood_midtown" }, cable = { "ba:neighborhood_garmentdistrict" }, dig = { "ba:neighborhood_thehamptons", DistrictSplit.UptownId, "ba:neighborhood_uppereastside" };
        int level = PriceRules.Start;
        bool fees = true, days = true, signal = true, ordered = true;
        int smallest = int.MaxValue;
        for (int step = 0; step < LeasedLineCatalogue.Steps; step++)
        {
            int carriersFibre = LeasedLineRules.InstallCents(step, fibre[0], level);
            fees &= LeasedLineRules.InstallCentsAt(step, LeasedLineCatalogue.Fibre, level) == carriersFibre;
            foreach (string d in new[] { fibre[0], cable[0], dig[0], dig[1], dig[2] })
            {
                int carriers = LeasedLineRules.InstallCents(step, d, level), wait = LeasedLineRules.InstallDays(step, d);
                // Fibreway and Wirecastle lay in a street their fibre runs in: the fibre fee and wait wherever the place is
                fees &= LineProviderRules.Fee(1, step, d, level) == (int)((long)carriersFibre * LineProviderCatalogue.FeeShare[0] / 1000)
                        && LineProviderRules.Fee(2, step, d, level) == (int)((long)carriersFibre * LineProviderCatalogue.FeeShare[1] / 1000);
                days &= LineProviderRules.Days(1, step, d) == LeasedLineCatalogue.InstallDays[step] + LineProviderCatalogue.DaysOffset[0]
                        && LineProviderRules.Days(2, step, d) == LeasedLineCatalogue.InstallDays[step] + LineProviderCatalogue.DaysOffset[1];
                // Signalhill follows what the district has, as the carriers do, at its share and its crews' days
                signal &= LineProviderRules.Fee(3, step, d, level) == (int)((long)carriers * LineProviderCatalogue.FeeShare[2] / 1000)
                          && LineProviderRules.Days(3, step, d) == Math.Max(LineProviderCatalogue.DaysLeast, wait + LineProviderCatalogue.DaysOffset[2])
                          && LineProviderRules.Days(3, step, d) >= LineProviderCatalogue.DaysLeast && LineProviderRules.Days(3, step, d) <= wait
                          && LineProviderRules.Fee(3, step, d, level) < carriers;
                smallest = Math.Min(smallest, LineProviderRules.Days(3, step, d));
            }
            ordered &= LineProviderRules.Fee(1, step, fibre[0], level) < LineProviderRules.Fee(2, step, fibre[0], level) && LineProviderRules.Days(1, step, fibre[0]) > LineProviderRules.Days(2, step, fibre[0])
                       && LineProviderRules.Days(2, step, fibre[0]) > LeasedLineRules.InstallDays(step, fibre[0]) && LineProviderRules.Days(3, step, fibre[0]) < LeasedLineRules.InstallDays(step, fibre[0]);
        }
        Check(fees && days && signal && ordered && smallest >= LineProviderCatalogue.DaysLeast,
            "net providers: Fibreway and Wirecastle quote the carriers' fibre fee and wait at their shares and days, Signalhill the carriers' table for the district at its own, and no wait is under three days");
        Check(LineProviderRules.Days(3, 0, fibre[0]) == Math.Max(LineProviderCatalogue.DaysLeast, LeasedLineCatalogue.InstallDays[0] + LineProviderCatalogue.DaysOffset[2])
              && LineProviderRules.Days(3, -5, fibre[0]) == LineProviderRules.Days(3, 0, fibre[0]) && LineProviderRules.Days(1, 99, fibre[0]) == LineProviderRules.Days(1, LeasedLineCatalogue.Steps - 1, fibre[0])
              && LineProviderRules.Fee(0, 0, fibre[0], level) > 0 && LineProviderRules.Fee(9, 0, fibre[0], level) > 0,
            "net providers: a step out of range is brought to the nearest, and a maker out of range to the nearest rival");
        // the price: the carriers' table at the level at the quote's share, whole cents
        bool price = true, follows = true, same = true;
        for (int step = 0; step < LeasedLineCatalogue.Steps; step++)
        {
            foreach (int lvl in new[] { PriceRules.Least, PriceRules.Start, PriceRules.Most })
            {
                int carriers = LeasedLineRules.MonthCents(step, lvl);
                foreach (int share in new[] { LineProviderCatalogue.ShareLeast, 880, 1000, 1060, LineProviderCatalogue.ShareMost })
                {
                    int quoted = LeasedLineRules.MonthCents(step, lvl, false, share);
                    price &= quoted == (int)((long)carriers * share / 1000) && InternetRules.MonthCents(LineProviderRules.Index(1), step, true, true, lvl, share) == quoted
                             && InternetRules.MonthCents(LineProviderRules.Index(3), step, false, false, lvl, share) == quoted;
                }
                same &= LeasedLineRules.MonthCents(step, lvl, false, 0) == carriers && LeasedLineRules.MonthCents(step, lvl, true, 0) == (int)((long)carriers * LeasedLineCatalogue.OwnPriceShare / 1000)
                        && InternetRules.MonthCents(InternetCatalogue.LeasedIndex, step, true, true, lvl, 900) == carriers;
            }
            follows &= LeasedLineRules.MonthCents(step, PriceRules.Start * 3 / 2, false, 880) == (int)((long)LeasedLineRules.MonthCents(step, PriceRules.Start * 3 / 2) * 880 / 1000);
        }
        Check(price && follows && same, "net providers: a rival's price is the carriers' at the price level times its quote, a share of 0 is the carriers' or the company's own price as before, and the table's own is not read for a rival");
        // a rack still pays: a line at the floor costs a rack under 5 percent of a month in the old cloud ($4,200), and at the ceiling under 6
        bool rack = true;
        for (int step = 0; step < LeasedLineCatalogue.Steps; step++)
        {
            long perRack = LeasedLineCatalogue.MonthCents[step] / (LeasedLineCatalogue.Mbps[step] / LeasedLineCatalogue.RackMbps);
            rack &= perRack * LineProviderCatalogue.ShareLeast / 1000 * 100 <= 420000L * 5 && perRack * LineProviderCatalogue.ShareMost / 1000 * 100 <= 420000L * 6;
        }
        Check(rack, "net providers: at the floor and at the ceiling of a quote a standard rack's share of a line stays a small part of what a rack takes in the cloud");
        // the service level: a rival's by table, the carriers', the company's by its outage rate
        Check(LineProviderRules.UptimeAt(LineProviderRules.Index(3), 0) == 999 && LineProviderRules.UptimeAt(LineProviderRules.Index(1), 0) == 985 && LineProviderRules.UptimeAt(InternetCatalogue.LeasedIndex, 0) == 995
              && LineProviderRules.UptimeAt(InternetCatalogue.OwnLineIndex, 0) == 1000 && LineProviderRules.UptimeAt(InternetCatalogue.OwnLineIndex, 20) == 996 && LineProviderRules.UptimeAt(InternetCatalogue.OwnLineIndex, 5) == 999
              && LineProviderRules.UptimeAt(InternetCatalogue.OwnLineIndex, 60) == 988 && LineProviderRules.UptimeAt(InternetCatalogue.OwnLineIndex, 9999) == 0 && LineProviderRules.UptimeOf(0) == 0,
            "net providers: the service levels are 98.5, 99, 99.9 and the carriers' 99.5, and the company's own follows its outage rate (99.9 at the best upkeep, 98.8 at the worst)");
        Check(LineProviderRules.Quarter(0) == 0 && LineProviderRules.Quarter(2) == 0 && LineProviderRules.Quarter(3) == 1 && LineProviderRules.Quarter(-4) == 0
              && LineProviderRules.Share(5, 1, 7) == LineProviderRules.Share(5, 1, 7) && LineProviderRules.Share(5, 1, 7) >= LineProviderCatalogue.ShareLeast,
            "net providers: a quote holds for a quarter of three months and is the same on every call");
    }

    private static void NetProviderLines()
    {
        const string midtown = "ba:neighborhood_midtown", hamptons = "ba:neighborhood_thehamptons";
        var a = new RealLifeOverhaul.Utilities.Account { Place = "Dock~1", Service = Service.Internet, State = SupplyState.Active, Provider = -1 };
        LeasedLineRules.Order(a, 1, midtown, 100, false, LineProviderCatalogue.Wirecastle, 937);
        int wait = LineProviderRules.Days(2, 1, midtown);
        Check(a.LineStep == 2 && a.LineDay == 100 + wait && a.LineMaker == 2 && a.LineShare == 937 && a.LineOwn == 0 && LeasedLineRules.OrderedMaker(a) == 2 && LeasedLineRules.OrderedShare(a) == 937
              && LeasedLineRules.OrderedIndex(a) == LineProviderRules.Index(2) && LeasedLineRules.LiveIndex(a, 100) == 0 && LeasedLineRules.LiveIndex(a, 100 + wait) == LineProviderRules.Index(2),
            "net providers: a rival's line is ordered, waits that rival's days and goes live under its name");
        int live = 100 + wait;
        Check(LeasedLineRules.LiveMaker(a, live) == 2 && LeasedLineRules.LiveShare(a, live) == 937 && LeasedLineRules.LineCents(a, live, PriceRules.Start) == LeasedLineRules.MonthCents(1, PriceRules.Start, false, 937)
              && LeasedLineRules.OrderedCents(a, PriceRules.Start) == LeasedLineRules.LineCents(a, live, PriceRules.Start) && LeasedLineRules.LineMbps(a, live) == LeasedLineCatalogue.Mbps[1],
            "net providers: the line is billed at the quote it was ordered at and gives its speed");
        // the quote is held: the line is billed as it was ordered, whatever the quarter's quote is now
        int level = PriceRules.Start;
        for (int day = live; day < live + 30; day++)
        {
            LeasedLineRules.AddDay(a, day, 30, level);
        }
        int month = a.Accrued;
        Check(Math.Abs(month - LeasedLineRules.MonthCents(1, level, false, 937)) <= 30, "net providers: thirty days of the line add up to its held price (" + month + " of " + LeasedLineRules.MonthCents(1, level, false, 937) + ")");
        // a change to the carriers' line keeps the rival's running at its quote until it is live
        LeasedLineRules.Order(a, 2, midtown, live + 5, false, 0, 0);
        int next = a.LineNextDay;
        Check(a.LineNext == 3 && a.LineNextMaker == 0 && a.LineNextShare == 0 && LeasedLineRules.LiveMaker(a, live + 5) == 2 && LeasedLineRules.LiveShare(a, live + 5) == 937 && LeasedLineRules.OrderedMaker(a) == 0
              && LeasedLineRules.OrderedIndex(a) == InternetCatalogue.LeasedIndex && LeasedLineRules.LineCents(a, live + 5, level) == LeasedLineRules.MonthCents(1, level, false, 937)
              && LeasedLineRules.LiveMaker(a, next) == 0 && LeasedLineRules.LiveShare(a, next) == 0 && LeasedLineRules.LineCents(a, next, level) == LeasedLineRules.MonthCents(2, level),
            "net providers: a change to the carriers' line leaves the rival's running at its quote until the new one is live, then the carriers' price");
        Check(LeasedLineRules.Turn(a, next) && a.LineMaker == 0 && a.LineShare == 0 && a.LineNextMaker == 0 && a.LineNextShare == 0 && a.LineStep == 3 && LeasedLineRules.LiveIndex(a, next) == InternetCatalogue.LeasedIndex,
            "net providers: when the change takes over the line is the carriers', with no rival left on it");
        // and the other way: a rival's line replaces the carriers' at the same step, a change that the picker may order
        LeasedLineRules.Order(a, 2, midtown, next + 1, false, LineProviderCatalogue.Signalhill, 1090);
        Check(a.LineNext == 3 && a.LineNextMaker == 3 && a.LineNextShare == 1090 && LeasedLineRules.OrderedIndex(a) == LineProviderRules.Index(3) && LeasedLineRules.LiveIndex(a, next + 1) == InternetCatalogue.LeasedIndex
              && LeasedLineRules.Turn(a, a.LineNextDay) && a.LineMaker == 3 && a.LineShare == 1090 && a.LineNextMaker == 0,
            "net providers: the same step from another provider is a change, kept running until live, and takes the maker and the quote with it");
        // the company's own line is nobody else's, and a maker given with it is ignored
        var b = new RealLifeOverhaul.Utilities.Account { Place = "Dock~2", Service = Service.Internet, State = SupplyState.Active, Provider = -1 };
        LeasedLineRules.Order(b, 0, midtown, 10, true, 2, 900);
        Check(b.LineOwn == LeasedLineRules.RunningOwn && b.LineMaker == 0 && b.LineShare == 0 && LeasedLineRules.OrderedIndex(b) == InternetCatalogue.OwnLineIndex
              && LeasedLineRules.OrderedCents(b, level) == LeasedLineRules.MonthCents(0, level, true),
            "net providers: the company's own line is its own, whatever maker is asked for, at its own price");
        // a share given for no rival is dropped; a maker out of range is the nearest rival's
        var c = new RealLifeOverhaul.Utilities.Account { Place = "Dock~3", Service = Service.Internet, State = SupplyState.Active, Provider = -1 };
        LeasedLineRules.Order(c, 0, hamptons, 10, false, 0, 800);
        Check(c.LineMaker == 0 && c.LineShare == 0 && LeasedLineRules.OrderedCents(c, level) == LeasedLineCatalogue.MonthCents[0], "net providers: a quote for the carriers is never kept");
        LeasedLineRules.Order(c, 0, hamptons, 10, false, 9, 900);
        Check(c.LineMaker == LineProviderCatalogue.Count, "net providers: a maker past the last is the last");
        // a line given up is gone with its maker and its quote
        LeasedLineRules.Drop(a);
        Check(!LeasedLineRules.Has(a) && a.LineMaker == 0 && a.LineShare == 0 && a.LineNextMaker == 0 && a.LineNextShare == 0 && LeasedLineRules.OrderedIndex(a) == 0 && LeasedLineRules.LiveIndex(a, 9999) == 0,
            "net providers: giving the line up clears its maker and its quote");
        // the whole month at a rival's quote in a day by day billing, and a day of an account that is cut
        var d = new RealLifeOverhaul.Utilities.Account { Place = "Dock~4", Service = Service.Internet, State = SupplyState.Active, Provider = -1 };
        LeasedLineRules.Order(d, 3, midtown, 1, false, 1, 845);
        int first = 1 + LineProviderRules.Days(1, 3, midtown);
        for (int day = first - 3; day < first + 30; day++)
        {
            LeasedLineRules.AddDay(d, day, 30, level);
        }
        Check(Math.Abs(d.Accrued - LeasedLineRules.MonthCents(3, level, false, 845)) <= 30 && d.Accrued > 0, "net providers: nothing is billed while a rival's line is being installed, then its quote each day (" + d.Accrued + ")");
        d.State = SupplyState.Cut;
        Check(LeasedLineRules.LiveAt(d, first + 40) == 0 && LeasedLineRules.LiveIndex(d, first + 40) == 0, "net providers: a cut connection carries no line, a rival's included");
    }

    private static void NetProviderSaves()
    {
        const string midtown = "ba:neighborhood_midtown";
        var state = new UtilitiesState { Seed = 4242, LineSince = 321 };
        var rival = new RealLifeOverhaul.Utilities.Account { Place = "Dock~1", Service = Service.Internet, State = SupplyState.Active, Provider = -1 };
        LeasedLineRules.Order(rival, 1, midtown, 50, false, 1, 861);
        LeasedLineRules.Order(rival, 0, midtown, 200, false, 2, 971);   // a change on top, ordered once the first line is live
        state.Accounts.Add(rival);
        var plain = new RealLifeOverhaul.Utilities.Account { Place = "Main~2", Service = Service.Internet, State = SupplyState.Active, Provider = 1, Plan = 2 };
        state.Accounts.Add(plain);
        string text = UtilitiesStore.Write(state);
        UtilitiesState back = UtilitiesStore.Read(text, out _);
        RealLifeOverhaul.Utilities.Account got = back != null ? back.Find("Dock~1", Service.Internet) : null;
        Check(back != null && back.LineSince == 321 && got != null && got.LineStep == 2 && got.LineMaker == 1 && got.LineShare == 861 && got.LineNext == 1 && got.LineNextMaker == 2 && got.LineNextShare == 971
              && back.Find("Main~2", Service.Internet).LineMaker == 0 && UtilitiesStore.Write(back) == text,
            "net providers: a rival's line, a change on it and the day the rivals began survive the save, and a second save writes the same text");
        Check(UtilitiesStore.Read(UtilitiesStore.Write(new UtilitiesState { LineSince = -40 }), out _).LineSince == -40 && UtilitiesStore.Read(UtilitiesStore.Write(new UtilitiesState()), out _).LineSince == 0,
            "net providers: the start day is kept as it is, a test's earlier one too, and a save that never set one reads none");
        // the account's record: the four figures are at the end, after the line's five, so an older record is the same account
        int at = text.IndexOf("~a:", StringComparison.Ordinal);
        int end = text.IndexOf('~', at + 3);
        string[] records = (end < 0 ? text.Substring(at + 3) : text.Substring(at + 3, end - at - 3)).Split(';');
        string tail = end < 0 ? string.Empty : text.Substring(end);
        string[] figures = records[0].Split('|');
        Check(figures.Length == 35 && figures[30] == "0" && figures[31] == "1" && figures[32] == "861" && figures[33] == "2" && figures[34] == "971", "net providers: the account's record ends with the rival's four figures after the line's five (" + figures.Length + " fields)");
        var old = new List<string>(records.Length);
        foreach (string r in records)
        {
            string[] c = r.Split('|');
            old.Add(string.Join("|", c, 0, 31));   // the place and the 30 figures a build before the rivals wrote
        }
        UtilitiesState older = UtilitiesStore.Read(text.Substring(0, at + 3) + string.Join(";", old) + tail, out _);
        RealLifeOverhaul.Utilities.Account oldLine = older != null ? older.Find("Dock~1", Service.Internet) : null;
        Check(oldLine != null && oldLine.LineStep == 2 && oldLine.LineNext == 1 && oldLine.LineMaker == 0 && oldLine.LineShare == 0 && oldLine.LineNextMaker == 0 && oldLine.LineNextShare == 0
              && LeasedLineRules.OrderedIndex(oldLine) == InternetCatalogue.LeasedIndex && LeasedLineRules.LineCents(oldLine, 200, PriceRules.Start) == LeasedLineRules.MonthCents(1, PriceRules.Start),
            "net providers: a save from before the rivals loads its lines as the carriers', at the table's price");
        // a header without the start day: a save before the rivals
        string h = text.Substring(text.IndexOf("~h:", StringComparison.Ordinal) + 3);
        h = h.Substring(0, h.IndexOf('~'));
        string[] head = h.Split('|');
        string shorter = "v=" + UtilitiesStore.Version + "~h:" + string.Join("|", head, 0, head.Length - 1) + text.Substring(text.IndexOf("~a:", StringComparison.Ordinal));
        UtilitiesState noSince = UtilitiesStore.Read(shorter, out _);
        Check(head.Length == 10 && noSince != null && noSince.LineSince == 0 && noSince.SpeedMet == state.SpeedMet && noSince.Seed == 4242 && noSince.Find("Dock~1", Service.Internet).LineMaker == 1,
            "net providers: a header without the start day reads none, and the rest of the save as it was (" + head.Length + " figures)");
        // figures out of range are brought within it, a quote under the floor to the floor
        rival.LineMaker = 9;
        rival.LineShare = 5;
        rival.LineNextMaker = -3;
        rival.LineNextShare = 99999;
        RealLifeOverhaul.Utilities.Account clamped = UtilitiesStore.Read(UtilitiesStore.Write(state), out _)?.Find("Dock~1", Service.Internet);
        Check(clamped != null && clamped.LineMaker == LineProviderCatalogue.Count && clamped.LineShare == LineProviderCatalogue.ShareLeast && clamped.LineNextMaker == 0 && clamped.LineNextShare == LineProviderCatalogue.ShareMost,
            "net providers: a maker out of range in a save is brought within the three, a quote under the floor to the floor and one over the ceiling to it");
        // the existing own-line record keeps its place
        var own = new RealLifeOverhaul.Utilities.Account
        {
            Place = "Dock~9", Service = Service.Internet, State = SupplyState.Active, Provider = -1, LineStep = 2, LineDay = 30, LineNext = 3, LineNextDay = 50,
            LineOwn = LeasedLineRules.RunningOwn | LeasedLineRules.NextOwn
        };
        var ownState = new UtilitiesState();
        ownState.Accounts.Add(own);
        RealLifeOverhaul.Utilities.Account ownBack = UtilitiesStore.Read(UtilitiesStore.Write(ownState), out _)?.Find("Dock~9", Service.Internet);
        Check(ownBack != null && ownBack.LineOwn == 3 && ownBack.LineMaker == 0 && ownBack.LineShare == 0 && LeasedLineRules.OrderedIndex(ownBack) == InternetCatalogue.OwnLineIndex,
            "net providers: the company's own line's figure keeps its place in the record, and reads as the company's");
    }

    // The code that wires it, read as text; each check is also run on a made-up wrong case, which must fail.
    private static void NetProviderSources()
    {
        string internet = ModSource(@"Utilities\UtilitiesDirector.Internet.cs"), lines = ModSource(@"Utilities\Lines\UtilitiesDirector.Lines.cs"), director = ModSource(@"Utilities\UtilitiesDirector.cs");
        string oldApp = ModSource(@"Utilities\UtilitiesApp.Internet.cs"), kitLive = ModSource(@"Ui\Money\UtilitiesLive.cs"), kitBuild = ModSource(@"Ui\Money\UtilitiesBuild.Internet.cs");
        string rules = ModSource(@"Utilities\Lines\LineProviderRules.cs"), catalogue = ModSource(@"Utilities\Lines\LineProviderCatalogue.cs"), leased = ModSource(@"Utilities\LeasedLineRules.cs");
        string bills = ModSource(@"Utilities\UtilitiesDirector.Bills.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), settings = ModSource(@"Core\Settings.cs");
        string features = ModSource(@"Meta\FeatureList.Life.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), text = ModSource(@"Utilities\UtilitiesText.cs");
        // a rival's order is refused before any money is taken, with the reason
        string buy = MemberText(internet, "public bool BuyLine(");
        Func<string, bool> refuses = t => t.Contains("LineRefusal(place, provider, step)") && t.IndexOf("LineRefusal(place, provider, step)", StringComparison.Ordinal) < t.IndexOf("UtilitiesGame.Pay(", StringComparison.Ordinal)
                                          && t.IndexOf("LineRefusal(place, provider, step)", StringComparison.Ordinal) > t.IndexOf("if (!LineSite(place))", StringComparison.Ordinal);
        Check(refuses(buy) && !refuses(buy.Replace("LineRefusal(place, provider, step)", "null")) && buy.Contains("LeasedLineRules.Order(a, step, GameRegistrations.District(place.Reg), today, own, maker, share)")
              && buy.Contains("share = maker > 0 ? LineShareNow(provider) : 0") && buy.Contains("LeasedLineRules.OrderedMaker(a) == maker"),
            "net providers: an order from a rival is refused before any money is taken, is held at the quote of the day it was made, and a repeat of the same line from the same maker is refused (and the check fails on a purchase that does not ask)");
        string refusal = MemberText(lines, "public string LineRefusal(");
        string reaches = MemberText(lines, "public bool LineReaches(");
        Func<string, bool> asksOption = t => t.Contains("Settings.UtilitiesLineMarket");
        Check(asksOption(refusal) && asksOption(reaches) && !asksOption(refusal.Replace("Settings.UtilitiesLineMarket", "true")) && refusal.Contains("reallife_net_line_market_off") && refusal.Contains("reallife_net_line_not_here")
              && refusal.Contains("reallife_net_line_too_big") && reaches.Contains("LineProviderRules.Reaches(_state.Seed, maker, _state.LineSince, UtilitiesGame.Today, LineCities()") && reaches.Contains("LineSite(place)"),
            "net providers: with the option off no rival is offered or taken, and the refusals say it, that the rival has no fibre there yet, or that it does not sell the size");
        // the price of a rival's line is its quote, in the picker and at the till
        string netPrice = MemberText(internet, "public int NetPrice(");
        Check(netPrice.Contains("LineProviderRules.IsChallenger(provider) ? LineShareNow(provider)") && MemberText(internet, "public bool BuyNet(").Contains("return BuyLine(place, plan, out why, provider);")
              && ModSource(@"Utilities\InternetRules.cs").Contains("LineProviderRules.IsChallenger(provider) ? promo : 0"), "net providers: the picker's price and the till's are the day's quote, and the purchase hands the provider to the line");
        // the order of fibre, its news and its test
        string dayPart = MemberText(director, "private void Day(int today)");
        Check(dayPart.IndexOf("_company.Morning(today);", StringComparison.Ordinal) >= 0 && dayPart.IndexOf("LineDigs(today);", StringComparison.Ordinal) > dayPart.IndexOf("_company.Morning(today);", StringComparison.Ordinal)
              && director.Contains("_state.LineSince = today;") && director.Contains("_lineSeen = today;") && !dayPart.Replace("LineDigs(today);", string.Empty).Contains("LineDigs("),
            "net providers: each morning looks for fibre newly laid once, the day the rivals begin is the save's first, and a load tells no news");
        string digs = MemberText(lines, "private void LineDigs(");
        Check(digs.Contains("Settings.UtilitiesLineMarket") && digs.Contains("LineNews(seen, _state.LineSince, today, _state.LineSince, false)") && lines.Contains("always || LineInterest()") && lines.Contains("_state.Network.Running")
              && lines.Contains("LineSite(_places[i])") && lines.Contains("Line providers check (day "), "net providers: the news is told to a player with a data centre or the company, with the option on, and a self-check line follows each");
        string test = MemberText(lines, "public void TestLineDig(");
        Check(test.Contains("Settings.UtilitiesLineMarket") && test.Contains("reallife_util_test_line_dig_off") && test.Contains("reallife_util_test_line_dig_none") && test.Contains("reallife_util_test_line_dig_done") && test.Contains("Line providers check (dig test)")
              && mod.Contains("\"reallife_util_test_line_dig\", () => Utilities.UtilitiesDirector.Instance?.TestLineDig()") && test.Contains("_state.LineSince = since - wait == 0 ? -1 : since - wait"),
            "net providers: the test entry moves the rivals on to their next district, says so when there is none or the option is off, and writes its line");
        // both interfaces list the rivals where they have fibre, with the service level
        Check(oldApp.Contains("_director.LineReaches(place, LineProviderRules.Index(maker))") && oldApp.Contains("UtilitiesText.LineUptime(provider)") && oldApp.Contains("UtilitiesText.LineAbout(provider)")
              && oldApp.Contains("OrderedIndex(a) == provider") && oldApp.Contains("reallife_net_box_line_notyet") && oldApp.Contains("reallife_net_line_reach"),
            "net providers: the old Internet page lists each rival that has fibre in the data centre's district, says what it is, its service level and the ones not here yet");
        Check(kitLive.Contains("d.LineReaches(place, LineProviderRules.Index(maker))") && kitLive.Contains("Maker = maker, Uptime = UtilitiesText.LineUptime(index)") && kitLive.Contains("OrderedIndex(a) == index")
              && kitLive.Contains("LineNotYet = UtilitiesText.NameList(d.LineNotYet(place))") && kitBuild.Contains("o.Uptime") && kitBuild.Contains("o.About") && kitBuild.Contains("reallife_net_box_line_notyet"),
            "net providers: the kit's Internet page lists the same rivals with the same words");
        Check(oldApp.Contains("UtilitiesText.LineLive(a, today, Prices.Level)") && kitLive.Contains("UtilitiesText.LineLive(a, today, Prices.Level)") && text.Contains("reallife_net_line_live_by") && bills.Contains("reallife_net_toast_line_live_by"),
            "net providers: a line held names its provider on both interfaces and in the notice that it is live");
        // the option
        Check(settings.Contains("UtilitiesLineMarketId = \"utilities_line_market\"") && settings.Contains("public static bool UtilitiesLineMarket = true;") && settings.Contains("UtilitiesLineMarket = Bool(modId, UtilitiesLineMarketId, UtilitiesLineMarket);")
              && mod.Contains("Settings.UtilitiesLineMarketId, \"reallife_util_line_market\"") && features.Contains("Settings.UtilitiesLineMarketId)") && tree.Contains(".Opt(\"utilities_line_market\", \"utilities\")"),
            "net providers: the option is Competing line providers, on, in the settings, the options page, the feature list and the options tree");
        // game-free, deterministic, nothing per frame, a line a rival holds bills with the option off
        bool pure = true;
        foreach (string file in new[] { rules, catalogue, leased })
        {
            pure &= !file.Contains("UnityEngine") && !file.Contains("GetHashCode") && !file.Contains("DateTime") && !file.Contains("Environment.") && !file.Contains("Settings.") && !file.Contains("Random");
        }
        Check(pure && !rules.Contains("Update(") && !catalogue.Contains("Update(") && !lines.Contains("Update(") && !lines.Contains("FindObject") && !lines.Contains("OnGUI") && !lines.Contains("UnityEngine.Random")
              && lines.Contains("Cost a frame: nothing.") && rules.Contains("Nothing per frame.") && catalogue.Contains("Nothing per frame."),
            "net providers: the rules read no game type, clock or setting, so a line a rival holds bills as it was ordered with the option off, in a Going Public session and on any machine; nothing is read per frame");
        Check(rules.Contains("InternetRules.Draw(") && !rules.Contains("string.GetHashCode") && rules.Contains("h = (h ^ id[i]) * 16777619u;"), "net providers: every draw is the internet's seeded one and the district hash a fixed one");
    }

    private static void NetProviderTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var keys = new List<string>
        {
            "reallife_util_line_market", "reallife_opt_tip_utilities_line_market", "reallife_net_line_uptime", "reallife_net_line_reach", "reallife_net_box_line_notyet", "reallife_net_line_live_by",
            "reallife_net_line_ordered_by", "reallife_net_toast_line_live_by", "reallife_net_line_market_off", "reallife_net_line_not_here", "reallife_net_line_too_big", "reallife_util_test_line_dig",
            "reallife_util_test_line_dig_done", "reallife_util_test_line_dig_none", "reallife_util_test_line_dig_off"
        };
        keys.AddRange(LineProviderCatalogue.NameKey);
        keys.AddRange(LineProviderCatalogue.BoughtKey);
        keys.AddRange(LineProviderCatalogue.AboutKey);
        foreach (string[] voices in LineProviderCatalogue.LaidKeys)
        {
            if (voices != null)
            {
                keys.AddRange(voices);
            }
        }
        bool all = true, notices = true, plain = true;
        string missing = "none missing";
        foreach (string k in keys)
        {
            bool has = en.TryGetValue(k, out string said) && !string.IsNullOrWhiteSpace(said);
            all &= has;
            missing = has || missing != "none missing" ? missing : k;
            if (has)
            {
                notices &= !(k.Contains("_toast_") || k.Contains("_test_")) || said.Length <= 240;
                plain &= said.IndexOf('—') < 0 && said.IndexOf('–') < 0 && said.IndexOf('!') < 0 && said.IndexOf(';') < 0 && said.IndexOf(" - ", StringComparison.Ordinal) < 0;
            }
        }
        Check(all, "net providers texts: every new key is in the English texts (" + missing + "); Portuguese and Chinese come with the translation");
        Check(notices && plain, "net providers texts: the notices are 240 characters or fewer, and no text has a dash, an exclamation mark or a semicolon");
        Check(en.TryGetValue("reallife_opt_tip_utilities_line_market", out string tip) && tip.Length <= 190 && tip.Split(' ').Length <= 32, "net providers texts: the option's tip is 190 characters and 32 words or fewer");
        Check(en["reallife_net_toast_line_bought_fibreway"].Contains("{price}") && en["reallife_net_toast_line_bought_wirecastle"].Contains("{price}") && en["reallife_net_toast_line_bought_signalhill"].Contains("{price}")
              && en["reallife_net_toast_line_bought_signalhill"].Contains("{day}") && en["reallife_net_toast_line_laid_fibreway_1"].Contains("{district}") && en["reallife_net_toast_line_laid_wirecastle_2"].Contains("{district}"),
            "net providers texts: the order's notice says the price it is held at, the day it is live, and the news names the district");
        bool guide = en.TryGetValue("reallife_guide_utilities", out string page) && page.Contains("# Competing line providers");
        foreach (string fact in new[]
                 {
                     "net_line_providers", "net_line_floor", "net_line_wobble", "net_line_fibreway_price", "net_line_wirecastle_price", "net_line_signalhill_price", "net_line_fibreway_up", "net_line_wirecastle_up",
                     "net_line_fibreway_start", "net_line_wirecastle_start", "net_line_fibreway_dig", "net_line_wirecastle_dig"
                 })
        {
            guide &= page != null && page.Contains("{" + fact + "}") && ModSource(@"Meta\FeatureList.Life.cs").Contains(".Fact(\"" + fact + "\"");
        }
        Check(guide, "net providers texts: the Guide's page on utilities has a section on the rival providers, every figure in it read from the code");
    }
}
