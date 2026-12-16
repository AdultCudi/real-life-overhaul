using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Ui;
using RealLifeOverhaul.Utilities;

// The line tenders (Utilities/Lines: LineMarketCatalogue.cs, LineMarketFile.cs, LineMarketRules.cs, LineMarketStore.cs, LineMarketDirector*.cs, LineMarketText.cs; Wiring.LineMarketLinks.cs; both
// interfaces' Lines tab): the table and its figures against the cast of rival firms, the schedule of each hall's tenders over ten years, the quotes, the weights and the buyer's choice over
// thousands of seeded tenders, what a won line earns and costs, the save with an old and a damaged entry, and that the desk, both interfaces, the option and the texts are wired. Each source
// check is also run on a made-up wrong case, which must fail. Flag --net-tenders.
internal static partial class Program
{
    private static void NetTenders()
    {
        Small50Net();
        NetTenderTable();
        NetTenderRules();
        NetTenderChoice();
        NetTenderSchedule();
        NetTenderMoney();
        NetTenderSaves();
        NetTenderSources();
        NetTenderTexts();
        NetTenderFace();
    }

    // A hall's tender as the director puts one out: the rules' own, on a day, with the company's open districts given.
    private static LineTender TenderAt(int seed, int hall, int seq, int day, string[] open = null)
    {
        var h = new LineHall { Seq = seq };
        return LineMarketRules.NewTender(seed, 100, LineProviderRules.Quarter(day / 30), hall, h, day, NetCityList(), open != null ? new List<string>(open) : new List<string>(), false);
    }

    private static void NetTenderTable()
    {
        Check(LineMarketCatalogue.Halls == HiringCatalogue.RivalFirms.Length && LineMarketCatalogue.OwnMaker.Length == LineMarketCatalogue.Halls,
            "net tenders: the buyers are the twelve rival tech firms of the cast, one hall each, and nothing is added to it here");
        // the two firms that are line providers themselves never bid on their own hall; the rest are nobody's
        bool owns = true;
        for (int i = 0; i < LineMarketCatalogue.Halls; i++)
        {
            int maker = LineMarketCatalogue.OwnMaker[i];
            string name = HiringCatalogue.RivalFirms[i];
            bool provider = false;
            for (int m = 1; m <= LineProviderCatalogue.Count; m++)
            {
                CompanyDef company = MarketCatalogue.Find(LineProviderCatalogue.MarketId[m - 1]);
                provider |= company != null && company.Name == name;
                owns &= maker != m || company != null && company.Name == name;
            }
            owns &= maker == 0 ? !provider : provider;
        }
        Check(owns && LineMarketCatalogue.OwnMaker[10] == LineProviderCatalogue.Signalhill && LineMarketCatalogue.OwnMaker[11] == LineProviderCatalogue.Fibreway,
            "net tenders: the firms of the cast that are line providers (Signalhill Telecom and Fibreway Networks) are their own makers' halls, and no other is");
        bool weights = LineMarketCatalogue.StepWeights.Length <= LeasedLineCatalogue.Steps && LineMarketCatalogue.MoreStepWeight > 0;
        int sum = 0;
        foreach (int w in LineMarketCatalogue.StepWeights)
        {
            weights &= w > 0;
            sum += w;
        }
        Check(weights && sum == 1000 && LineMarketRules.StepWeight(LeasedLineCatalogue.Steps + 3) == LineMarketCatalogue.MoreStepWeight && LineMarketRules.StepWeight(-1) == LineMarketCatalogue.MoreStepWeight,
            "net tenders: every step's weight is above 0, the weights are a thousand and no longer than the steps, and a step past the table gets its own default");
        Check(LineMarketCatalogue.StanceShare[0] < LineMarketCatalogue.StanceShare[1] && LineMarketCatalogue.StanceShare[1] < LineMarketCatalogue.StanceShare[2] && LineMarketCatalogue.StanceShare[1] == 1000
              && LineMarketCatalogue.CrewDays[0] < LineMarketCatalogue.CrewDays[1] && LineMarketCatalogue.CrewDays[1] < LineMarketCatalogue.CrewDays[2] && LineMarketCatalogue.CrewDays[1] == 1000
              && LineMarketCatalogue.CrewFee[0] > LineMarketCatalogue.CrewFee[1] && LineMarketCatalogue.CrewFee[1] > LineMarketCatalogue.CrewFee[2] && LineMarketCatalogue.CrewFee[1] == 1000
              && LineMarketCatalogue.SoundStance == 1 && LineMarketCatalogue.SoundCrew == 1 && LineMarketCatalogue.StanceMinutes.Length == 3 && LineMarketCatalogue.CrewMinutes.Length == 3,
            "net tenders: undercut, match and premium rise from 85 to 115 percent, fast crews take fewer days for a bigger fee and economy more for a smaller, and the sound choice is match with standard crews");
        Check(LineMarketCatalogue.CostShare == 650 && LineMarketCatalogue.OwnPull == 350 && LineMarketRules.FloorShare == 682 && LineMarketRules.FloorShare < LineProviderCatalogue.ShareLeast
              && LineMarketRules.FloorShare < LeasedLineCatalogue.OwnPriceShare && LineMarketCatalogue.CostShare < LeasedLineCatalogue.OwnPriceShare && LineMarketCatalogue.OpenDays == 14,
            "net tenders: the cost to carry is 650 per mille of the carriers' list, the floor is that plus 5 percent and under every rival's least quote, and a tender is open fourteen days");
        var purposes = new HashSet<int> { 1, 2, 3, 4, 5, LineProviderCatalogue.WobblePurpose, LineProviderCatalogue.VariantPurpose };
        bool distinct = true;
        foreach (int p in new[]
                 {
                     LineMarketCatalogue.FirstPurpose, LineMarketCatalogue.TermPurpose, LineMarketCatalogue.StepPurpose, LineMarketCatalogue.DistrictPurpose, LineMarketCatalogue.PullPurpose,
                     LineMarketCatalogue.ChoicePurpose, LineMarketCatalogue.VoicePurpose
                 })
        {
            distinct &= purposes.Add(p);
        }
        Check(distinct, "net tenders: the tenders' draws have purposes of their own, apart from the internet's and the rival providers' (so a roll here moves nobody else's)");
        Check(LineMarketCatalogue.Bidders == 5 && LineMarketCatalogue.Company == 4 && LineMarketCatalogue.Carriers == 0 && LineMarketCatalogue.Company == LineProviderCatalogue.Count + 1
              && LineMarketCatalogue.StoreKey == "reallife:linemarket" && LineMarketStore.Key == LineMarketCatalogue.StoreKey && LineMarketCatalogue.SessionId == "util_line_tender",
            "net tenders: five bidders in the order the carriers, three rivals and the company, a save key and a session id of their own");
    }

    private static void NetTenderRules()
    {
        // the first openings are staggered, after the market's first ten days, the same on every call and not for every seed
        var firsts = new HashSet<int>();
        bool first = true, term = true;
        for (int hall = 0; hall < LineMarketCatalogue.Halls; hall++)
        {
            int f = LineMarketRules.FirstOpen(777, 100, hall);
            first &= f >= 100 + LineMarketCatalogue.FirstLeast && f < 100 + LineMarketCatalogue.FirstLeast + LineMarketCatalogue.FirstSpread && f == LineMarketRules.FirstOpen(777, 100, hall);
            firsts.Add(f);
        }
        var terms = new HashSet<int>();
        for (int id = 0; id < 3000; id++)
        {
            int t = LineMarketRules.Term(31, id % 12, id);
            term &= t >= LineMarketCatalogue.TermLeast && t <= LineMarketCatalogue.TermLeast + LineMarketCatalogue.TermSpread - 1;
            terms.Add(t);
        }
        bool seeds = false;
        for (int s = 778; s < 790; s++)
        {
            seeds |= LineMarketRules.FirstOpen(s, 100, 3) != LineMarketRules.FirstOpen(777, 100, 3);
        }
        Check(first && firsts.Count >= 9 && term && terms.Count > 300 && seeds,
            "net tenders: the twelve halls' first tenders open from day 10 to day 119 of the market and are staggered, a line runs 360 to 720 days, and another save's draws differ");
        // the size by weight, over twenty thousand draws within three points of the table
        var seen = new int[LeasedLineCatalogue.Steps];
        for (int i = 0; i < 20000; i++)
        {
            seen[LineMarketRules.StepFor(5, i % 12, i, LeasedLineCatalogue.Steps)]++;
        }
        bool weighed = true;
        int weights = 0;
        for (int i = 0; i < seen.Length; i++)
        {
            weights += LineMarketRules.StepWeight(i);   // a step past the table (400 Gbps, 1 Tbps) has the small weight of its own
        }
        for (int i = 0; i < seen.Length; i++)
        {
            weighed &= Math.Abs(seen[i] * 1000 / 20000 - LineMarketRules.StepWeight(i) * 1000 / weights) <= 30;
        }
        var more = new int[LeasedLineCatalogue.Steps + 2];
        for (int i = 0; i < 20000; i++)
        {
            more[LineMarketRules.StepFor(5, i % 12, i, LeasedLineCatalogue.Steps + 2)]++;
        }
        Check(weighed && more[LeasedLineCatalogue.Steps] > 400 && more[LeasedLineCatalogue.Steps + 1] > 400 && more[LeasedLineCatalogue.Steps] < 1400 && LineMarketRules.StepFor(5, 1, 1, 1) == 0 && LineMarketRules.StepFor(5, 1, 1, 0) == 0,
            "net tenders: the size asked for follows the weights of the steps over 20,000 draws, a step added later is asked for now and then, and one step is the only choice");
        // the district: over the city, drawn to the company's own at the pull, never one the city does not list
        List<string> city = NetCityList();
        var open = new List<string> { city[4], city[7] };
        int pulled = 0, inCity = 0, none = 0;
        for (int i = 0; i < 20000; i++)
        {
            string d = LineMarketRules.DistrictFor(9, i % 12, i, city, open);
            pulled += d == city[4] || d == city[7] ? 1 : 0;
            inCity += city.Contains(d) ? 1 : 0;
            none += LineMarketRules.DistrictFor(9, i % 12, i, city, null) != null ? 1 : 0;
        }
        int expected = LineMarketCatalogue.OwnPull + (1000 - LineMarketCatalogue.OwnPull) * 2 / city.Count;
        Check(inCity == 20000 && none == 20000 && Math.Abs(pulled * 1000 / 20000 - expected) <= 30 && LineMarketRules.DistrictFor(9, 1, 1, new List<string>(), new List<string>()) == null
              && LineMarketRules.DistrictFor(9, 1, 1, null, null) == null,
            "net tenders: a district is the city's, drawn to the company's open ones at 350 per mille on top of its share, and nothing without a district (" + pulled * 1000 / 20000 + " against " + expected + ")");
        // the quotes: the carriers always, a rival only where it has fibre and sells the size, never the hall's own firm
        bool carriers = true, ownExcluded = true, rivals = true, nonEmpty = true, signal = true, gone = true;
        int fewest = int.MaxValue, bigFibreway = 0;
        for (int i = 0; i < 4000; i++)
        {
            int hall = i % 12, day = 100 + i % 700;
            LineTender t = TenderAt(i + 1, hall, i / 12, day);
            carriers &= t.Quotes.Count > 0 && t.Quotes[0].Maker == LineMarketCatalogue.Carriers && t.Quotes[0].Share == 1000 && t.Quotes[0].Uptime == LineProviderCatalogue.CarriersUptime;
            nonEmpty &= t.Quotes.Count >= 1 && t.CloseDay - t.OpenDay == LineMarketCatalogue.OpenDays && city.Contains(t.District) && t.Step >= 0 && t.Step < LeasedLineCatalogue.Steps;
            fewest = Math.Min(fewest, t.Quotes.Count);
            foreach (LineQuote q in t.Quotes)
            {
                ownExcluded &= q.Maker != LineMarketCatalogue.OwnMaker[hall] || q.Maker == 0;
                if (q.Maker > 0)
                {
                    rivals &= LineProviderRules.Carries(q.Maker, t.Step) && LineProviderRules.Reaches(i + 1, q.Maker, 100, day, city, t.District) && q.Share >= LineProviderCatalogue.ShareLeast
                              && q.Share <= LineProviderCatalogue.ShareMost && q.Days >= LineProviderCatalogue.DaysLeast && q.Uptime == LineProviderCatalogue.Uptime[q.Maker - 1];
                    bigFibreway += q.Maker == 1 && LeasedLineCatalogue.Mbps[t.Step] > LineProviderCatalogue.LargestMbps[0] ? 1 : 0;
                }
            }
            signal &= hall == 10 || t.Quotes.Exists(q => q.Maker == LineProviderCatalogue.Signalhill);
            gone &= hall != 11 || !t.Quotes.Exists(q => q.Maker == LineProviderCatalogue.Fibreway);
        }
        Check(carriers && ownExcluded && rivals && nonEmpty && fewest >= 1 && bigFibreway == 0 && signal && gone,
            "net tenders: every tender has the carriers' quote at 1000, a rival quotes only where it has fibre and sells the size, no firm's own provider bids on its hall, and no tender is empty");
        // the company's quote: never under its cost plus 5 percent, the stances in order, and the floor is said
        bool floor = true, order = true, said = true;
        for (int lowest = 750; lowest <= 1100; lowest += 5)
        {
            int u = LineMarketRules.CompanyShare(lowest, 0, out bool fu), m = LineMarketRules.CompanyShare(lowest, 1, out bool fm), p = LineMarketRules.CompanyShare(lowest, 2, out bool fp);
            floor &= u >= LineMarketRules.FloorShare && m >= LineMarketRules.FloorShare && p >= LineMarketRules.FloorShare;
            order &= u <= m && m <= p && m == lowest && p == lowest * 1150 / 1000;
            said &= fu == (lowest * 850 / 1000 < LineMarketRules.FloorShare) && !fm && !fp;
        }
        Check(floor && order && said && LineMarketRules.CompanyShare(750, 0, out bool held) == LineMarketRules.FloorShare && held && LineMarketRules.CompanyShare(0, 1, out _) >= LineMarketRules.FloorShare
              && LineMarketRules.CompanyShare(1000, -3, out _) == 850 && LineMarketRules.CompanyShare(1000, 9, out _) == 1150 && LineMarketRules.CompanyShare(100000, 2, out _) == 3000,
            "net tenders: the company's quote is the lowest rival's at 85, 100 or 115 percent, never under its cost plus 5 percent (and the notice says it was held), and a stance out of range is the nearest");
        bool days = true;
        for (int step = 0; step < LeasedLineCatalogue.Steps; step++)
        {
            int fast = LineMarketRules.CompanyDays(step, 0), standard = LineMarketRules.CompanyDays(step, 1), economy = LineMarketRules.CompanyDays(step, 2);
            days &= fast >= LineMarketCatalogue.DaysLeast && fast < standard && standard < economy && standard == LeasedLineCatalogue.InstallDays[step]
                    && fast == Math.Max(LineMarketCatalogue.DaysLeast, LeasedLineCatalogue.InstallDays[step] * 600 / 1000) && economy == LeasedLineCatalogue.InstallDays[step] * 1500 / 1000;
        }
        Check(days && LineMarketRules.CompanyFeeShare(0) == 1250 && LineMarketRules.CompanyFeeShare(1) == 1000 && LineMarketRules.CompanyFeeShare(2) == 850 && LineMarketRules.CompanyFeeShare(7) == 850
              && LineMarketRules.CompanyDays(1, -1) == LineMarketRules.CompanyDays(1, 0) && LineMarketRules.Minutes(0, 0) == 20 + 10 + 20 && LineMarketRules.Minutes(2, 2) == 20 + 15 + 5,
            "net tenders: fast crews take 60 percent of the days and charge a quarter more, economy 150 percent and 15 percent less, and the desk's minutes are the base and the two choices'");
    }

    // A tender with the usual three quotes and the company's bid, for the choice's checks.
    private static LineTender ChoiceTender(int holder, int bidShare, int bidDays, int bidUptime)
    {
        var t = new LineTender { Id = 1, Hall = 2, District = "ba:neighborhood_midtown", Step = 2, OpenDay = 100, CloseDay = 114, Holder = holder };
        t.Quotes.Add(new LineQuote { Maker = 0, Share = 1000, Days = 21, Uptime = 995 });
        t.Quotes.Add(new LineQuote { Maker = 1, Share = 880, Days = 18, Uptime = 985 });
        t.Quotes.Add(new LineQuote { Maker = 3, Share = 1060, Days = 18, Uptime = 999 });
        if (bidShare > 0)
        {
            t.Bid = new LineBid { Share = bidShare, Days = bidDays, Uptime = bidUptime, FeeShare = 1000, Stance = 1, Crew = 1 };
        }
        return t;
    }

    // How often the company wins a tender of this shape over twenty thousand draws.
    private static int TenderWins(LineTender t, int trust)
    {
        var ww = new int[LineMarketCatalogue.Bidders];
        int won = 0;
        for (int i = 0; i < 20000; i++)
        {
            t.Id = i;
            t.Hall = i % 12;
            LineMarketRules.Weights(t, trust, ww);
            won += LineMarketRules.Choose(77, t.Hall, t.Id, ww) == LineMarketCatalogue.Company ? 1 : 0;
        }
        return won;
    }

    private static void NetTenderChoice()
    {
        // the weights of the design's own examples
        Check(LineMarketRules.Weight(880, 0, 1000, false, -1) == 1291 && LineMarketRules.Weight(1000, 0, 1000, false, -1) == 1000 && LineMarketRules.Weight(1060, 0, 1000, false, -1) == 890
              && LineMarketRules.Weight(700, 0, 1000, false, -1) == 2041 && LineMarketRules.Weight(1000, 10, 1000, false, -1) == 750 && LineMarketRules.Weight(1000, 21, 1000, false, -1) == 588
              && LineMarketRules.Weight(1000, 0, 999, false, -1) == 992 && LineMarketRules.Weight(1000, 0, 985, false, -1) == 880 && LineMarketRules.Weight(1000, 0, 1000, true, -1) == 1100
              && LineMarketRules.Weight(1000, 0, 1000, false, 1000) == 1000 && LineMarketRules.Weight(1000, 0, 1000, false, 0) == 400 && LineMarketRules.Weight(1000, 0, 1000, false, 111) == 466,
            "net tenders: the weights are price squared, the wait, the service level, the holder's tenth and the district's trust, as the figures of the rule say");
        bool monotone = true;
        for (int s = 700; s < 1200; s += 10)
        {
            monotone &= LineMarketRules.Weight(s, 20, 990, false, -1) >= LineMarketRules.Weight(s + 10, 20, 990, false, -1);
        }
        for (int d = 0; d < 60; d++)
        {
            monotone &= LineMarketRules.Weight(900, d, 990, false, -1) >= LineMarketRules.Weight(900, d + 1, 990, false, -1);
        }
        for (int u = 900; u < 1000; u++)
        {
            monotone &= LineMarketRules.Weight(900, 20, u, false, -1) <= LineMarketRules.Weight(900, 20, u + 1, false, -1);
        }
        Check(monotone && LineMarketRules.Weight(0, 0, 0, false, -1) >= 1 && LineMarketRules.Weight(1, 9999, -5, false, 5000) >= 1,
            "net tenders: a lower price, a shorter wait and a better service level never weigh less, and no bidder's weight is ever under 1");
        // twenty thousand tenders: each bidder wins as often as its weight says, within three points
        const int n = 20000;
        var wins = new int[LineMarketCatalogue.Bidders];
        var w = new int[LineMarketCatalogue.Bidders];
        LineTender t0 = ChoiceTender(-1, 940, 14, 996);
        LineMarketRules.Weights(t0, 1000, w);
        long total = 0;
        foreach (int x in w)
        {
            total += x;
        }
        for (int i = 0; i < n; i++)
        {
            t0.Id = i;
            t0.Hall = i % 12;
            wins[LineMarketRules.Choose(41, t0.Hall, t0.Id, w)]++;
        }
        bool near = true;
        string far = "none";
        for (int i = 0; i < wins.Length; i++)
        {
            int got = wins[i] * 1000 / n, want = (int)(w[i] * 1000L / total);
            if (Math.Abs(got - want) > 30)
            {
                near = false;
                far = "bidder " + i + " won " + got + " per mille of " + want;
            }
        }
        Check(near && w[2] == 0 && wins[2] == 0 && w[0] > 0 && w[1] > 0 && w[3] > 0 && w[4] > 0,
            "net tenders: over 20,000 seeded tenders each bidder wins as often as its weight says, within three points (" + far + "), and one that does not bid never wins");
        // the stances' order, a fresh network against a trusted one, the holder against the same offer without the hold
        int undercut = TenderWins(ChoiceTender(-1, 850, 14, 996), 1000), match = TenderWins(ChoiceTender(-1, 1000, 14, 996), 1000), premium = TenderWins(ChoiceTender(-1, 1150, 14, 996), 1000);
        Check(undercut > match && match > premium && premium > 0, "net tenders: undercut wins more often than match and match more than premium, and even a premium bid wins now and then (" + undercut + ", " + match + ", " + premium + " of " + n + ")");
        int fresh = TenderWins(ChoiceTender(-1, 940, 14, 996), 111), trusted = TenderWins(ChoiceTender(-1, 940, 14, 996), 1000);
        Check(fresh < trusted && fresh > 0, "net tenders: a district that has trusted the network for a ninth of the time wins less than one that trusts it fully (" + fresh + " against " + trusted + ")");
        int held = TenderWins(ChoiceTender(LineMarketCatalogue.Company, 940, 14, 996), 1000), notHeld = TenderWins(ChoiceTender(-1, 940, 14, 996), 1000), other = TenderWins(ChoiceTender(1, 940, 14, 996), 1000);
        Check(held > notHeld && other < notHeld, "net tenders: the provider that holds the hall wins more often than the same offer without the hold, and the others a little less (" + held + ", " + notHeld + ", " + other + ")");
        // the draw is the same after a save and a load, and with no bidder or one there is no draw to make
        LineTender back = ChoiceTender(-1, 940, 14, 996);
        back.Id = 12345;
        back.Hall = 3;
        var file = new LineMarketFile { Since = 100 };
        file.Tenders.Add(back);
        LineMarketFile read = LineMarketStore.Read(LineMarketStore.Write(file));
        LineResult before = LineMarketRules.Resolve(41, back, 800), after = read != null ? LineMarketRules.Resolve(41, read.Tenders[0], 800) : null;
        Check(after != null && before.Winner == after.Winner && before.Share == after.Share && before.Days == after.Days && before.Live == after.Live && before.Winner >= 0,
            "net tenders: the choice is the same after the tender is saved and read back");
        var only = new LineTender { Id = 1, Hall = 0, CloseDay = 50 };
        Check(LineMarketRules.Choose(1, 0, 1, new[] { 0, 0, 0, 0, 0 }) == -1 && LineMarketRules.Choose(1, 0, 1, new[] { 0, 0, 5, 0, 0 }) == 2 && LineMarketRules.Resolve(1, only, 0).Winner == -1,
            "net tenders: with no bidder there is no winner, and with one the one wins");
        // the odds the box shows fall with a dearer quote and a young network
        LineTender o = ChoiceTender(-1, 0, 0, 0);
        int low = LineMarketRules.Odds(o, 850, 14, 996, 1000), mid = LineMarketRules.Odds(o, 1000, 14, 996, 1000), high = LineMarketRules.Odds(o, 1150, 14, 996, 1000), lowFresh = LineMarketRules.Odds(o, 850, 14, 996, 100);
        Check(low > mid && mid > high && high > 0 && low < 1000 && lowFresh < low, "net tenders: the odds the page shows fall as the quote rises and as the district trusts the network less (" + low + ", " + mid + ", " + high + " per mille)");
        {
            // the crews change the odds by the wait they quote, and the box says so with the figures the draw uses
            int crewFast = LineMarketRules.Odds(o, 1000, LineMarketRules.CompanyDays(3, 0), 996, 1000), crewUsual = LineMarketRules.Odds(o, 1000, LineMarketRules.CompanyDays(3, 1), 996, 1000),
                crewSlow = LineMarketRules.Odds(o, 1000, LineMarketRules.CompanyDays(3, 2), 996, 1000);
            Check(crewFast > crewUsual && crewUsual > crewSlow && crewSlow > 0, "net tenders: a faster crew wins more often, the same price (" + crewFast + ", " + crewUsual + ", " + crewSlow + " per mille)");
            // the Lines tab keeps the live lines first by end day, and the ended ones after them, the newest first
            var rowsHeld = new List<(bool Ended, int End)> { (true, 10), (false, 300), (true, 30), (false, 200), (false, 300) };
            for (int i = 1; i < rowsHeld.Count; i++)
            {
                var r = rowsHeld[i];
                int j = i - 1;
                while (j >= 0 && LineMarketRules.HeldAfter(rowsHeld[j].Ended, rowsHeld[j].End, r.Ended, r.End))
                {
                    rowsHeld[j + 1] = rowsHeld[j];
                    j--;
                }
                rowsHeld[j + 1] = r;
            }
            Check(rowsHeld[0] == (false, 200) && rowsHeld[1] == (false, 300) && rowsHeld[2] == (false, 300) && rowsHeld[3] == (true, 30) && rowsHeld[4] == (true, 10)
                  && !LineMarketRules.HeldAfter(false, 300, false, 300) && LineMarketRules.HeldAfter(true, 5, false, 900) && !LineMarketRules.HeldAfter(false, 900, true, 5), "net tenders: lines held list the live ones by end day, then the ended ones newest first");
        }
    }

    // One hall over ten years as the director runs it: the rules' own, a day at a time.
    private sealed class HallRun
    {
        public readonly List<LineTender> Tenders = new List<LineTender>();
        public readonly List<int> Terms = new List<int>(), Ends = new List<int>(), Lives = new List<int>();
        public bool Overlap, Empty, Gap;
    }

    private static HallRun RunHall(int seed, int hall, int days, bool company)
    {
        var run = new HallRun();
        var h = new LineHall { NextOpen = LineMarketRules.FirstOpen(seed, 100, hall) };
        List<string> city = NetCityList();
        var open = company ? new List<string> { city[0], city[3] } : new List<string>();
        int prevClose = int.MinValue;
        for (int day = 100; day < 100 + days; day++)
        {
            LineTender t = h.OpenId >= 0 ? run.Tenders[run.Tenders.Count - 1] : null;
            if (t != null && day >= t.CloseDay)
            {
                if (company)
                {
                    t.Bid = new LineBid { Share = 900, Days = 14, Uptime = 996, FeeShare = 1000, PlacedDay = t.OpenDay };
                }
                int endBefore = run.Ends.Count > 0 ? run.Ends[run.Ends.Count - 1] : 0;
                LineMarketRules.Close(seed, t, h, 1000, day, out int term);
                run.Terms.Add(term);
                run.Ends.Add(t.Result.Live + term);
                run.Lives.Add(t.Result.Live);
                run.Gap |= t.Result.Winner == t.Holder && t.Result.Live != Math.Max(t.CloseDay, endBefore);
                run.Empty |= t.Result.Winner < 0;
            }
            else if (t == null && h.NextOpen > 0 && day >= h.NextOpen)
            {
                LineTender nt = LineMarketRules.NewTender(seed, 100, LineProviderRules.Quarter((day - 100) / 30), hall, h, day, city, open, false);
                run.Overlap |= nt != null && nt.OpenDay < prevClose;
                run.Empty |= nt == null || nt.Quotes.Count == 0;
                if (nt != null)
                {
                    run.Tenders.Add(nt);
                    prevClose = nt.CloseDay;
                }
            }
        }
        return run;
    }

    private static void NetTenderSchedule()
    {
        bool overlap = false, empty = false, terms = true, renew = true, gap = false, held = true, order = true;
        int total = 0, most = 0;
        for (int hall = 0; hall < LineMarketCatalogue.Halls; hall++)
        {
            HallRun run = RunHall(2024 + hall, hall, 3650, hall % 2 == 0);
            overlap |= run.Overlap;
            empty |= run.Empty;
            gap |= run.Gap;
            total += run.Tenders.Count;
            most = Math.Max(most, run.Tenders.Count);
            for (int i = 0; i < run.Terms.Count; i++)
            {
                terms &= run.Terms[i] >= LineMarketCatalogue.TermLeast && run.Terms[i] <= LineMarketCatalogue.TermLeast + LineMarketCatalogue.TermSpread - 1;
                held &= run.Lives[i] >= run.Tenders[i].CloseDay;
                if (i + 1 < run.Tenders.Count)
                {
                    // the next tender opens fourteen days before this line ends, and its window never overlaps the last
                    renew &= run.Tenders[i + 1].OpenDay >= run.Ends[i] - LineMarketCatalogue.OpenDays && run.Tenders[i + 1].OpenDay <= run.Ends[i] - LineMarketCatalogue.OpenDays + 1
                             && run.Tenders[i + 1].OpenDay > run.Tenders[i].CloseDay && run.Tenders[i + 1].Holder == run.Tenders[i].Result.Winner;
                    order &= run.Tenders[i + 1].Id == LineMarketRules.TenderId(hall, i + 1) && LineMarketRules.HallOf(run.Tenders[i + 1].Id) == hall;
                }
            }
        }
        Check(!overlap && !empty && terms && renew && held && order,
            "net tenders: over ten years no hall's tender windows overlap, no tender is empty, each line runs 360 to 720 days and the next tender opens fourteen days before it ends, held by its winner");
        Check(!gap, "net tenders: a provider that wins its own hall again carries on where its line ends, with no day between and no wait");
        Check(total >= 60 && total <= 110 && most <= 12, "net tenders: twelve halls make about one tender every 45 days over ten years (" + total + " tenders, at most " + most + " in a hall)");
        // a player with no district open sees the same sort of market: every tender is settled by the rivals, and none is stuck
        HallRun alone = RunHall(11, 5, 3650, false);
        bool rivalsOnly = alone.Tenders.Count >= 5;
        for (int i = 0; i < alone.Tenders.Count; i++)
        {
            LineTender t = alone.Tenders[i];
            rivalsOnly &= i == alone.Tenders.Count - 1 || t.Closed && t.Bid == null && t.Result.Winner >= 0 && t.Result.Winner < LineMarketCatalogue.Company;
        }
        Check(rivalsOnly, "net tenders: with no network a hall's tenders are settled by the carriers and the rivals alone, one after another, and none is left open");
        // a tender carried past its closing by a long sleep is settled in one step
        var h = new LineHall { NextOpen = 120 };
        LineTender late = LineMarketRules.NewTender(5, 100, 0, 4, h, 120, NetCityList(), new List<string>(), false);
        bool opened = late != null && h.OpenId == late.Id && h.NextOpen == 0 && h.Seq == 1;
        LineMarketRules.Close(5, late, h, 0, 400, out int termLong);
        Check(opened && late.Closed && h.OpenId == -1 && h.Seq == 1 && h.HolderUntil == late.Result.Live + termLong && h.NextOpen == h.HolderUntil - 14,
            "net tenders: a tender carried past its closing by a long sleep is settled in one step, and the hall's next opening follows the line it gave");
        var none = new LineHall { NextOpen = 120 };
        LineTender nobody = LineMarketRules.NewTender(5, 100, 0, 4, none, 120, new List<string>(), new List<string>(), false);
        Check(nobody == null && none.OpenId == -1 && none.Seq == 0 && none.NextOpen == 120 + LineMarketCatalogue.OpenDays,
            "net tenders: a city that lists no district opens no tender and the hall asks again in a fortnight, keeping its number");
    }

    private static void NetTenderMoney()
    {
        int level = PriceRules.Start;
        bool never = true, installs = true, perDay = true;
        double least = 1, most = 0;
        for (int step = 0; step < LeasedLineCatalogue.Steps; step++)
        {
            foreach (int lvl in new[] { PriceRules.Least, PriceRules.Start, PriceRules.Start * 3 / 2, PriceRules.Most })
            {
                foreach (int billing in new[] { 20, 30, 60 })
                {
                    int cost = LineMarketRules.DayMoney(step, LineMarketCatalogue.CostShare, lvl, billing);
                    foreach (int stance in new[] { 0, 1, 2 })
                    {
                        foreach (int lowest in new[] { 750, 880, 940, 1000 })
                        {
                            int share = LineMarketRules.CompanyShare(lowest, stance, out _);
                            int take = LineMarketRules.DayMoney(step, share, lvl, billing);
                            never &= take > cost;
                            if (stance == 1)
                            {
                                double kept = (take - cost) / (double)take;
                                least = Math.Min(least, kept);
                                most = Math.Max(most, kept);
                            }
                        }
                    }
                }
                installs &= LineMarketRules.FeeMoney(step, lvl, 1000) > LineMarketRules.InstallCostMoney(step, lvl) && LineMarketRules.FeeMoney(step, lvl, LineMarketRules.CompanyFeeShare(2)) > LineMarketRules.InstallCostMoney(step, lvl)
                           && LineMarketRules.FeeMoney(step, lvl, 0) == 0 && LineMarketRules.InstallCostMoney(step, lvl) > 0;
            }
            long month = LeasedLineRules.MonthCents(step, level) / 100;
            perDay &= LineMarketRules.DayMoney(step, 1000, level, 30) * 30 >= month - 30 && LineMarketRules.DayMoney(step, 1000, level, 30) * 30 <= month + 30;
        }
        Check(never && least >= 0.12 && most <= 0.36 && perDay,
            "net tenders: every quote of every stance, size, price level and month length takes more a day than the line costs to carry, a match keeps 12 to 36 percent of its price (" + (least * 100).ToString("0.0")
            + " to " + (most * 100).ToString("0.0") + "), and a month of days adds to the month's price");
        Check(installs, "net tenders: the fee a buyer pays at go-live is more than the installation costs the company at every crew, step and price level, and a line that continues pays none");
        // a Match line over its term: takings less cost inside five to forty percent of takings, the outage days taking nothing
        long takings = 0, costs = 0;
        int outages = 0;
        for (int d = 0; d < 540; d++)
        {
            bool outage = InternetRules.Outage(77, 1000 + d, InternetCatalogue.OwnIndex, false, out _, out _);
            outages += outage ? 1 : 0;
            takings += outage ? 0 : LineMarketRules.DayMoney(2, 940, level, 30);
            costs += LineMarketRules.DayMoney(2, LineMarketCatalogue.CostShare, level, 30);
        }
        double over = (takings - costs) / (double)takings;
        Check(over >= 0.05 && over <= 0.40 && costs > 0 && (takings < 540L * LineMarketRules.DayMoney(2, 940, level, 30)) == (outages > 0),
            "net tenders: a 40 Gbps line at the usual quote over 540 days keeps " + (over * 100).ToString("0.0") + " percent after its cost, and the days the network failed took nothing (" + outages + " of them)");
        long monthKept = (LineMarketRules.MonthCents(2, 940, level) - LineMarketRules.MonthCents(2, LineMarketCatalogue.CostShare, level)) / 100;
        Check(monthKept > 8000 && monthKept < 20000, "net tenders: the usual 40 Gbps line keeps some ten thousand dollars a month at the start's prices (" + monthKept + ")");
        // the books know the two keys
        Check(BizLines.Of(LineMarketCatalogue.LinesKey) == BizLine.Takings && BizLines.Of(LineMarketCatalogue.InstallKey) == BizLine.Takings && BizLines.Of(BroadbandCatalogue.NetworkKey) == BizLine.Cost
              && BizLines.Of(BroadbandCatalogue.InstallsKey) == BizLine.Cost && BizLines.InDomain(LineMarketCatalogue.LinesKey) && BizLines.Audit(new[] { LineMarketCatalogue.LinesKey, LineMarketCatalogue.InstallKey }) == null,
            "net tenders: the lines' takings and installation fees are takings of the headquarters' books and the cost to carry reuses the network's and the installations' own");
        Dictionary<string, string> en = LocaleFile("en");
        Check(en.ContainsKey(LineMarketCatalogue.LinesKey) && en.ContainsKey(LineMarketCatalogue.LinesKey + "_label") && en.ContainsKey(LineMarketCatalogue.InstallKey) && en.ContainsKey(LineMarketCatalogue.InstallKey + "_label")
              && en[LineMarketCatalogue.LinesKey].Contains("{place}") && en[LineMarketCatalogue.InstallKey].Contains("{place}"), "net tenders: each new transaction key has its text with the place and its label");
    }

    private static LineMarketFile RichFile()
    {
        var f = new LineMarketFile { Since = 140 };
        for (int r = 0; r < f.Halls.Length; r++)
        {
            f.Halls[r].NextOpen = 200 + r;
            f.Halls[r].Holder = r % 6 - 1;
            f.Halls[r].HolderUntil = 900 + r;
            f.Halls[r].OpenId = -1;
            f.Halls[r].Seq = r + 1;
        }
        LineTender open = TenderAt(9, 3, 0, 150);
        open.Told = true;
        open.Bid = new LineBid { Stance = 2, Crew = 0, Share = 1150, Days = 8, FeeShare = 1250, Uptime = 996, PlacedDay = 152, Floored = true };
        f.Halls[3].OpenId = open.Id;
        f.Tenders.Add(open);
        LineTender done = TenderAt(9, 5, 0, 120, new[] { "ba:neighborhood_midtown" });
        done.District = "ba:odd|name~with;chars%and 100";
        done.Holder = LineMarketCatalogue.Company;
        done.Result = LineMarketRules.Resolve(9, done, 700);
        f.Tenders.Add(done);
        f.Lines.Add(new LineHeld { TenderId = done.Id, Hall = 5, District = done.District, Step = 2, Share = 940, FeeShare = 850, LiveDay = 140, EndDay = 700, Installed = true, Renewal = true, Taken = 4420000000L });
        f.Lines.Add(new LineHeld { TenderId = 2, Hall = 1, District = "ba:neighborhood_midtown", Step = 0, Share = 682, FeeShare = 1000, LiveDay = 300, EndDay = 800, Ended = true });
        return f;
    }

    private static void NetTenderSaves()
    {
        LineMarketFile f = RichFile();
        string text = LineMarketStore.Write(f);
        LineMarketFile g = LineMarketStore.Read(text);
        Check(g != null && LineMarketStore.Write(g) == text && g.Since == 140 && g.Tenders.Count == 2 && g.Lines.Count == 2 && g.Halls[3].OpenId == f.Tenders[0].Id && g.Halls[11].Seq == 12 && g.Halls[2].Holder == f.Halls[2].Holder,
            "net tenders: the market written and read back is the same text, with its halls, tenders and lines");
        LineTender a = g != null ? g.Tenders[0] : null, b = g != null ? g.Tenders[1] : null;
        Check(a != null && a.Bid != null && a.Bid.Stance == 2 && a.Bid.Crew == 0 && a.Bid.Share == 1150 && a.Bid.Floored && a.Bid.PlacedDay == 152 && a.Told && a.Quotes.Count == f.Tenders[0].Quotes.Count && a.Result == null
              && b.Result != null && b.Result.Winner == f.Tenders[1].Result.Winner && b.Holder == LineMarketCatalogue.Company && b.District == "ba:odd|name~with;chars%and 100",
            "net tenders: a bid with its stances and the floor, a quote, a result and a district with every divider in its name come back exactly");
        Check(g != null && g.Lines[0].Taken == 4420000000L && g.Lines[0].Renewal && g.Lines[0].Installed && g.Lines[1].Ended && g.Lines[0].FeeShare == 850 && g.Lines[0].EndDay == 700,
            "net tenders: a line keeps what it has taken (past four billion), its renewal and installation marks and its end");
        // the empty market, no entry, an entry of another version, damaged, later fields
        var data = new Dictionary<string, string>();
        LineMarketFile fresh = LineMarketStore.Load(data);
        Check(fresh != null && fresh.Since == 0 && fresh.Tenders.Count == 0 && fresh.Lines.Count == 0 && fresh.Halls.Length == 12 && LineMarketStore.Read(LineMarketStore.Write(new LineMarketFile())) != null,
            "net tenders: a save without the entry starts the market empty");
        var later = new Dictionary<string, string> { { LineMarketStore.Key, "LM2|5\nH|0|1" } };
        Check(LineMarketStore.Load(later) == null && SaveLines.IsKept(later, LineMarketStore.Key) && LineMarketStore.Read("garbage") == null && LineMarketStore.Read(string.Empty) == null && LineMarketStore.Read(null) == null,
            "net tenders: an entry of another version or a damaged one is not read and is kept as it was");
        string extra = text.Replace("\nS|", "\nX|unknown|line\nS|") + "\nZ|2|3";
        extra = extra.Replace("\nH|1|", "|77|88\nH|1|");
        LineMarketFile h = LineMarketStore.Read(extra);
        Check(h != null && h.Tenders.Count == 2 && h.Lines.Count == 2 && h.Halls[0].Seq == f.Halls[0].Seq, "net tenders: a line of a kind this version does not know, and fields past the ones it knows, are left");
        // numbers out of range come within it; a hall pointing at a tender that is not there is let go
        string wild = "LM1|-5\nH|0|-9|99|-5|500|-3\nH|99|1|1|1|1|1\nT|5|0|ba%3Ax|99|10|20|9|1\nQ|9|9999|-4|5000\nQ|1|9999|-4|5000\nB|9|9|9999|-4|9999|5000|3|1\nR|9|9999|-4|50\n"
                      + "S|5|40|ba%3Ax|99|0|9999|10|20|1|1|1|-7";
        LineMarketFile w = LineMarketStore.Read(wild);
        Check(w != null && w.Since == 0 && w.Halls[0].NextOpen == 0 && w.Halls[0].Holder == LineMarketCatalogue.Company && w.Halls[0].OpenId == -1 && w.Halls[0].Seq == 0 && w.Tenders.Count == 1
              && w.Tenders[0].Step == LeasedLineCatalogue.Steps - 1 && w.Tenders[0].Quotes.Count == 1 && w.Tenders[0].Quotes[0].Share == 3000 && w.Tenders[0].Quotes[0].Uptime == 1000 && w.Tenders[0].Quotes[0].Days == 0
              && w.Tenders[0].Bid.Stance == 2 && w.Tenders[0].Bid.Crew == 2 && w.Tenders[0].Bid.Share == 3000 && w.Tenders[0].Bid.Uptime == 1000 && w.Tenders[0].Result.Winner == LineMarketCatalogue.Company
              && w.Tenders[0].Result.Share == 3000 && w.Lines.Count == 1 && w.Lines[0].Hall == LineMarketCatalogue.Halls - 1 && w.Lines[0].Step == LeasedLineCatalogue.Steps - 1 && w.Lines[0].Share == 1 && w.Lines[0].Taken == 0,
            "net tenders: figures out of range in a save come within it, and a hall that points at a tender not in the file is let go");
        // the books keep so many, never an open tender or a line still running
        var big = new LineMarketFile();
        for (int i = 0; i < 70; i++)
        {
            var t = new LineTender { Id = i, Hall = i % 12 };
            t.Result = i < 60 ? new LineResult { Winner = 0 } : null;
            big.Tenders.Add(t);
        }
        for (int i = 0; i < 40; i++)
        {
            big.Lines.Add(new LineHeld { TenderId = i, Ended = i < 30 });
        }
        big.Trim();
        int openLeft = 0, runningLeft = 0;
        foreach (LineTender t in big.Tenders)
        {
            openLeft += t.Closed ? 0 : 1;
        }
        foreach (LineHeld l in big.Lines)
        {
            runningLeft += l.Ended ? 0 : 1;
        }
        Check(big.Tenders.Count == LineMarketCatalogue.TendersMost && openLeft == 10 && big.Tenders[0].Id == 30 && big.Lines.Count == LineMarketCatalogue.LinesMost && runningLeft == 10 && big.Lines[0].TenderId == 16,
            "net tenders: the books keep 40 tenders and 24 lines, dropping the oldest closed and ended ones and never an open tender or a line still running");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 200; i++)
        {
            LineMarketStore.Read(LineMarketStore.Write(f));
        }
        clock.Stop();
        Check(clock.ElapsedMilliseconds < 2000, "net tenders: writing and reading the market takes a few milliseconds (200 round trips in " + clock.ElapsedMilliseconds + " ms)");
    }

    // The code that wires it, read as text; each check is also run on a made-up wrong case, which must fail.
    private static void NetTenderSources()
    {
        string director = ModSource(@"Utilities\Lines\LineMarketDirector.cs"), tests = ModSource(@"Utilities\Lines\LineMarketDirector.Tests.cs"), view = ModSource(@"Utilities\Lines\LineMarketDirector.View.cs");
        string game = ModSource(@"Utilities\Lines\LineMarketGame.cs"), text = ModSource(@"Utilities\Lines\LineMarketText.cs"), rules = ModSource(@"Utilities\Lines\LineMarketRules.cs");
        string catalogue = ModSource(@"Utilities\Lines\LineMarketCatalogue.cs"), store = ModSource(@"Utilities\Lines\LineMarketStore.cs"), file = ModSource(@"Utilities\Lines\LineMarketFile.cs");
        string views = ModSource(@"Utilities\Lines\LineRowView.cs"), links = ModSource(@"Wiring\Wiring.LineMarketLinks.cs"), wiring = ModSource(@"Wiring\Wiring.cs");
        string udir = ModSource(@"Utilities\UtilitiesDirector.cs"), ulines = ModSource(@"Utilities\Lines\UtilitiesDirector.Lines.cs"), bridges = ModSource(@"Utilities\UtilitiesBridges.cs");
        string company = ModSource(@"Utilities\BroadbandCompany.cs"), ugame = ModSource(@"Utilities\UtilitiesGame.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string oldApp = ModSource(@"Utilities\UtilitiesApp.cs"), oldLines = ModSource(@"Utilities\Lines\UtilitiesApp.Lines.cs"), kitLive = ModSource(@"Ui\Money\UtilitiesLive.cs");
        string kitBuild = ModSource(@"Ui\Money\UtilitiesBuild.Lines.cs"), kitMake = ModSource(@"Ui\Money\UtilitiesBuild.cs"), kitFace = ModSource(@"Ui\Money\UtilitiesFace.cs");
        string kitScreen = ModSource(@"Ui\Money\UtilitiesScreen.cs"), features = ModSource(@"Meta\FeatureList.Life.cs"), economy = ModSource(@"Wiring\EconomyLinks.cs");
        // the news of the tenders goes under its own key (which the Money switch keeps back), and a lost bid is news, not a warning (cross review, life-2 and life-3)
        Check(CodeAt(game, "UtilitiesText.News(type, text, seconds)") > 0 && CodeAt(ulines, "UtilitiesText.News(NotificationType.Info, UtilitiesText.T(voices[voice]") > 0
              && !director.Contains("UtilitiesText.Toast(") && !Regex.IsMatch(director, @"Tell\(NotificationType\.Warning, UtilitiesText\.T\(""reallife_net_toast_tender_lost"""),
            "net tenders: a tender won, lost, live or ended, and a provider laying fibre, go under the network news key, a lost bid as an information");
        // the day: lines bill with the option off, take nothing on a day the network failed and still pay their cost, and book through the headquarters
        string day = MemberText(director, "public void Day(");
        Func<string, bool> bills = t => t.Contains("outage ? 0 :") && t.Contains("LineMarketGame.Book(-cost, BroadbandCatalogue.NetworkKey, hq)") && t.Contains("LineMarketGame.Book(take, LineMarketCatalogue.LinesKey, hq)")
                                         && t.Contains("Install(l, hq, level") && !t.Contains("Settings.") && !t.Contains("!On") && t.Contains("InternetRules.Outage(State.Seed, day, InternetCatalogue.OwnIndex");
        Check(bills(day) && !bills(day.Replace("outage ? 0 :", string.Empty)) && !bills(day + "Settings.UtilitiesLineMarket"),
            "net tenders: a live line books its takings and its cost at the headquarters each day, a day the company's network failed takes nothing and still costs, and with the option off it keeps paying to its end (and the check fails otherwise)");
        string install = MemberText(director, "private void Install(");
        Check(install.Contains("LineMarketCatalogue.InstallKey") && install.Contains("BroadbandCatalogue.InstallsKey") && install.Contains("l.Installed = true") && day.IndexOf("!l.Installed", StringComparison.Ordinal) > 0
              && day.Contains("day >= l.EndDay") && day.Contains("EndLine(l)") && day.Contains("_owner.Company?.AddLines(takings, costs)"),
            "net tenders: the installation's fee and cost are booked once on the first day live, a line past its end is told once, and the month's books take what the lines took and cost");
        string morning = MemberText(director, "public void Morning(");
        Func<string, bool> gated = t => t.IndexOf("if (!On)", StringComparison.Ordinal) > 0 && t.IndexOf("DropOpen(today)", StringComparison.Ordinal) > t.IndexOf("if (!On)", StringComparison.Ordinal)
                                         && t.IndexOf("OpenTender(r, h, today, false)", StringComparison.Ordinal) > t.IndexOf("DropOpen(today)", StringComparison.Ordinal);
        Check(gated(morning) && !gated(morning.Replace("if (!On)", "if (false)")) && morning.Contains("Resolve(t, today)") && morning.Contains("pass < 2"),
            "net tenders: with the option off no tender opens and the open ones are dropped, before any hall is looked at, and a hall takes two steps at most in a morning");
        string drop = MemberText(director, "private void DropOpen(");
        Check(drop.Contains("_file.Tenders.Remove(t)") && drop.Contains("h.Seq = Math.Max(0, h.Seq - 1)") && drop.Contains("h.OpenId = -1") && !drop.Contains("Lines"),
            "net tenders: an open tender dropped leaves the lines alone, and its hall keeps its number for when it asks again");
        string sold = MemberText(director, "public void Sold(");
        Check(sold.Contains("Ended = true") && sold.Contains("t.Bid = null") && sold.Contains("LineMarketCatalogue.Carriers") && company.Contains("_director.Lines?.Sold();") && company.Contains("_director.LineSync();")
              && !sold.Contains("Book("), "net tenders: selling the company ends its lines and voids its bids with no refund and nothing owed, and a hall it served goes to the carriers");
        string blocked = MemberText(director, "public string Blocked(");
        string next = MemberText(director, "public LineTender NextToBid(");
        Check(blocked.Contains("reallife_util_line_why_closed") && blocked.Contains("reallife_util_line_why_none") && blocked.Contains("Net.Running") && blocked.Contains("!On") && next.Contains("CompanyHere(t.District, today)")
              && next.Contains("t.OpenOn(today) && t.Bid == null"), "net tenders: the desk refuses with a reason when the network is not running, the option is off or no tender waits that the company can bid on");
        string bid = MemberText(director, "public bool Bid(");
        Check(bid.Contains("key = Blocked()") && bid.Contains("LineMarketRules.CompanyShare(LineMarketRules.Lowest(t.Quotes), stance, out bool floored)") && bid.Contains("reallife_net_toast_bid_floor") && bid.Contains("reallife_net_toast_bid_placed")
              && bid.Contains("t.Bid = new LineBid") && bid.IndexOf("key = Blocked()", StringComparison.Ordinal) < bid.IndexOf("t.Bid = new LineBid", StringComparison.Ordinal),
            "net tenders: a bid is refused with its reason before anything is set, is quoted by the rules' floor and says when it was held at it");
        // the session at the headquarters' desk
        Check(links.Contains("UtilitiesGame.HeadquartersType") && ugame.Contains("internal const string HeadquartersType = \"ba:businesstype_headquarters\"") && links.Contains("Delegable = true") && links.Contains("OwnDesk = true")
              && links.Contains("DesksLeast = 1") && links.Contains("EveryDays = 1") && Regex.Matches(links, "new SessionChoice").Count == 6 && Regex.Matches(links, "new SessionStep").Count == 2
              && links.Contains("def.Pick = (ask, step) => step == 0 ? LineMarketCatalogue.SoundStance : LineMarketCatalogue.SoundCrew") && links.Contains("def.Blocked") && links.Contains("def.Subject")
              && links.Contains("SessionRegistry.Remove(LineMarketCatalogue.SessionId)"),
            "net tenders: the desk session is held at the game's headquarters type, two steps of three choices, by the player or a manager who bids match with standard crews, and comes out of the registry with the feature");
        Check(wiring.Contains("Step(\"the line tenders\", LineMarketLinks.Connect)") && wiring.Contains("Step(\"the line tenders\", LineMarketLinks.Disconnect)") && links.Contains("UtilitiesBridges.LineSessions = Hold")
              && links.Contains("UtilitiesBridges.Destination = FirmsGame.Destination") && links.Contains("UtilitiesBridges.RivalNames = () => HiringCatalogue.RivalFirms") && links.Contains("Hold(false);")
              && bridges.Contains("public static Func<string, int, bool> Destination") && bridges.Contains("public static Func<string[]> RivalNames") && bridges.Contains("public static Action<bool> LineSessions")
              && bridges.Contains("LineSessions = null;") && !director.Contains("RealLifeOverhaul.Tech") && !director.Contains("RealLifeOverhaul.Sessions") && !game.Contains("Sessions"),
            "net tenders: the tenders reach the Tech sector and the sessions only through three bridges the wiring fills and empties, and the Utilities folder names neither");
        string sync = MemberText(ulines, "internal void LineSync(");
        Check(sync.Contains("Settings.UtilitiesLineMarket") && sync.Contains("_state.Network.Running") && sync.Contains("UtilitiesBridges.LineSessions?.Invoke(want)") && udir.Contains("LineSync();   // the line tender session leaves the desk with the save")
              && Regex.Matches(udir, "LineSync\\(\\);").Count >= 4 && company.Contains("_director.LineSync();"),
            "net tenders: the session is on the desk only while the option is on and the company runs a network, and is looked at on a load, each morning and hour, a founding, a sale and leaving a save");
        // the director's days, load and save
        string dayPass = MemberText(udir, "private void Day(int today)");
        Check(dayPass.IndexOf("_company.Morning(today);", StringComparison.Ordinal) < dayPass.IndexOf("LineDigs(today);", StringComparison.Ordinal) && dayPass.IndexOf("LineDigs(today);", StringComparison.Ordinal) < dayPass.IndexOf("_lines.Morning(today);", StringComparison.Ordinal)
              && dayPass.IndexOf("_company.Day(d, level, billing);", StringComparison.Ordinal) < dayPass.IndexOf("_lines.Day(d, level, billing);", StringComparison.Ordinal) && udir.Contains("_lines.Load(save.modData);")
              && udir.Contains("_lines.Save(_save.modData);") && udir.Contains("_lines.Reset();"),
            "net tenders: each morning the company's networks open first, then the tenders open and close, each day the company's own books come before its lines', and the market loads and saves with the utilities");
        Check(director.Contains("public static IModLogger Logger => UtilitiesDirector.Logger;") && director.Contains("Meta.Dev.Verbose") && director.Contains("Line market check (tender open)") && director.Contains("Line market check (tender closed)")
              && director.Contains("Line market check (bid)") && director.Contains("Line market check (line live)") && director.Contains("Line market check (company sold)") && tests.Contains("Line market check (test tender)"),
            "net tenders: each event writes one 'Line market check' line with Developer diagnostics, ending PASS or the reason");
        // the tests
        Check(mod.Contains("\"reallife_util_test_tender\", () => Utilities.UtilitiesDirector.Instance?.TestLineTender()") && mod.Contains("\"reallife_util_test_tender_close\", () => Utilities.UtilitiesDirector.Instance?.TestLineClose()")
              && ulines.Contains("public void TestLineTender()") && ulines.Contains("public void TestLineClose()") && tests.Contains("reallife_util_test_tender_off") && tests.Contains("reallife_util_test_tender_none")
              && tests.Contains("reallife_util_test_tender_done") && tests.Contains("reallife_util_test_tender_close_none") && tests.Contains("reallife_util_test_tender_close_done") && tests.Contains("GoToDesk(LineMarketGame.Headquarters())"),
            "net tenders: the two test entries put a tender out and close the open ones, each saying why not when it cannot");
        // both interfaces
        Check(oldApp.Contains("TabLines = 3") && oldApp.Contains("\"reallife_util_tab_lines\"") && oldApp.Contains("UtilitiesTables.Lines") && oldApp.Contains("WriteLines(box, state, ref selected)") && oldApp.Contains("reallife_net_lines_col_state")
              && oldLines.Contains("lines.Rows(_lineRows)") && oldLines.Contains("lines.Box(picked, _lineBox)") && oldLines.Contains("lines.GoToDesk(out string why)") && oldLines.Contains("\"reallife_net_lines_go\"") && oldLines.Contains("_lineBox.CanGo"),
            "net tenders: the game's own Utilities app has the Lines tab, written from the tenders' one view, with the button that sets the destination");
        Check(kitLive.Contains("lines.Rows(rows)") && kitLive.Contains("lines.Box(r.Id, box)") && kitLive.Contains("lines.Box(null, box)") && kitLive.Contains("case UtilitiesAct.GoToDesk:") && kitLive.Contains("director.Lines.GoToDesk(out why)")
              && kitMake.Contains("\"reallife_util_tab_lines\"") && kitMake.Contains("Math.Min(3, v.Tab)") && kitMake.Contains("Lines(m, f, v, w)") && kitFace.Contains("LinesPage(s, at, m, x, y, w, bottom, keys)") && kitFace.Contains("LinesBase = 900")
              && kitFace.Contains("LinesDesk = 820") && kitScreen.Contains("UtilitiesFace.LinesDesk") && kitScreen.Contains("UtilitiesAct.GoToDesk") && kitScreen.Contains("tab > 3") && kitBuild.Contains("reallife_net_lines_go"),
            "net tenders: the kit's Utilities screen has the same Lines tab, read from the same view, and its button does the same");
        // the guide facts and the data
        bool facts = true;
        foreach (string fact in new[] { "net_line_open_days", "net_line_cost_share", "net_line_bid_floor", "net_line_term_least", "net_line_term_most", "net_line_holder", "net_line_crew_fast", "net_line_crew_economy" })
        {
            facts &= features.Contains(".Fact(\"" + fact + "\"");
        }
        Check(facts && features.Contains("Utilities.LineMarketStore.Key"), "net tenders: the Guide's facts for the tenders come from the code and the save key is the feature's own data");
        Check(economy.Contains("type == Utilities.LineMarketCatalogue.LinesKey") && economy.Contains("type == Utilities.LineMarketCatalogue.InstallKey"), "net tenders: the statement counts the lines' takings and fees as the company's takings");
        // layering: nothing per frame, no search, no game type in the rules, a class summary that says its cost
        bool pure = true, quiet = true, says = true;
        foreach (string src in new[] { rules, catalogue, store, file, views })
        {
            pure &= !src.Contains("UnityEngine") && !src.Contains("GetHashCode") && !src.Contains("DateTime") && !src.Contains("Environment.") && !src.Contains("Settings.") && !src.Contains("Random") && !src.Contains("Guard.");
        }
        foreach (string src in new[] { rules, catalogue, store, file, views, director, view, tests, game, text, links, oldLines, kitBuild })
        {
            quiet &= !src.Contains("Update(") && !src.Contains("FindObject") && !src.Contains("OnGUI") && !src.Contains("StartCoroutine") && !src.Contains("UnityEngine.Random") && !src.Contains("Resources.Find");
        }
        foreach (string src in new[] { rules, catalogue, store, director, view, game, text, links, oldLines })
        {
            says &= src.Contains("per frame") || src.Contains("a frame: nothing") || src.Contains("Cost a frame") || src.Contains("Cost: a page") || src.Contains("Nothing per frame");
        }
        Check(pure && quiet && says, "net tenders: the rules, catalogue and store read no game type, setting, clock or unseeded roll; nothing runs, searches or draws per frame; each class says its cost");
        Check(rules.Contains("InternetRules.Draw(") && !rules.Contains("string.GetHashCode") && director.Contains("State.Seed") && !director.Contains("UnityEngine.Random") && !director.Contains("GoingPublic")
              && !director.Contains("SaveGameManager"),
            "net tenders: every draw is the internet's seeded one on the save's seed, nothing is read of another player and nothing is sent: the market is the player's own save's");
        // the reviewer's mends: the kit's keys reach the Lines tab, a tender nobody could bid on is not announced, a renewal's old line ends quietly, the desk says a bid is in, the old table opens in the
        // order written, and the desk's choices show their money
        string act = MemberText(kitScreen, "public bool Act(UiAction action)"), tab = MemberText(kitScreen, "public void Tab(int step)");
        Func<string, bool> keyed = t => t.Contains("_view.Tab == 3") && t.Contains("rows[_view.Line].CanGo") && t.Contains("UtilitiesAct.GoToDesk");
        Check(keyed(act) && !keyed(act.Replace("_view.Tab == 3", "_view.Tab == 9")) && tab.Contains("+ 4) % 4") && !tab.Contains("% 3"),
            "net tenders: on the kit the Alt key runs the Lines tab's Go to the desk (and nothing hidden), and Tab cycles all four tabs");
        string openTender = MemberText(director, "private LineTender OpenTender(");
        Func<string, bool> quiet2 = t => t.Contains("could && t.CloseDay > today") && t.IndexOf("t.Told = true", StringComparison.Ordinal) > t.IndexOf("could && t.CloseDay > today", StringComparison.Ordinal);
        Check(quiet2(openTender) && !quiet2(openTender.Replace("could && t.CloseDay > today", "could")), "net tenders: a tender a long absence carried past its closing is not announced");
        string endLine = MemberText(director, "private void EndLine(");
        string renewed = MemberText(director, "private bool Renewed(");
        Func<string, bool> carries = t => t.IndexOf("Renewed(l)", StringComparison.Ordinal) > 0 && t.IndexOf("return;", StringComparison.Ordinal) < t.IndexOf("reallife_net_toast_tender_ended", StringComparison.Ordinal);
        Check(carries(endLine) && !carries(endLine.Replace("Renewed(l)", "false")) && renewed.Contains("m.Renewal") && renewed.Contains("m.EndDay > l.EndDay") && renewed.Contains("m.LiveDay <= l.EndDay"),
            "net tenders: the line a renewal replaces ends without a notice, because the new line goes on from that day");
        Check(blocked.Contains("reallife_util_line_why_bid_in") && blocked.IndexOf("NextToBid() != null", StringComparison.Ordinal) > 0 && blocked.Contains("t.Bid != null"),
            "net tenders: the desk says a bid is in when the only open tenders have been bid on, not that none is open");
        Check(!oldApp.Contains(".Order(4, true)") && oldApp.Contains("TableSpec Lines") && view.Contains("SortByDay(into, 0, into.Count)") && view.Contains("SortHeld(into, heldFrom, into.Count)"),
            "net tenders: the old Lines table opens as written, tenders first by closing day, then lines held, then the results");
        string costLines = MemberText(view, "private void CostLines(");
        Check(costLines.Contains("reallife_net_lines_crew_value") && costLines.Contains("LineMarketRules.FeeMoney(t.Step, level, LineMarketRules.CompanyFeeShare(crew))") && costLines.Contains("LineMarketRules.InstallCostMoney(t.Step, level)")
              && costLines.Contains("LineMarketRules.CompanyDays(t.Step, crew)") && costLines.Contains("reallife_net_lines_crew_odds_note")
              && costLines.Contains("LineMarketRules.Odds(t, match, LineMarketRules.CompanyDays(t.Step, 0), uptime, trust)"),
            "net tenders: the box for a tender shows each crew's days, the fee it bills and the installation it costs, in money, and what each crew does to the odds");
        // a made-up wrong case: the same source checks must fail
        Check(!rules.Replace("InternetRules.Draw(", "Draw(").Contains("InternetRules.Draw(") && !links.Replace("OwnDesk = true", string.Empty).Contains("OwnDesk = true") && !morning.Replace("DropOpen(today)", string.Empty).Contains("DropOpen(today)"),
            "net tenders: the source checks fail on a made-up wrong case (a rule with no seeded draw, a session with no own desk, a morning that never drops a tender)");
    }

    private static void NetTenderTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        // every key the new code names is in the English texts
        var files = new[]
        {
            @"Utilities\Lines\LineMarketDirector.cs", @"Utilities\Lines\LineMarketDirector.View.cs", @"Utilities\Lines\LineMarketDirector.Tests.cs", @"Utilities\Lines\LineMarketText.cs", @"Utilities\Lines\LineMarketCatalogue.cs",
            @"Utilities\Lines\UtilitiesApp.Lines.cs", @"Wiring\Wiring.LineMarketLinks.cs", @"Utilities\UtilitiesApp.cs", @"Ui\Money\UtilitiesBuild.Lines.cs", @"Ui\Money\UtilitiesBuild.cs"
        };
        var named = new HashSet<string>();
        foreach (string f in files)
        {
            foreach (Match m in Regex.Matches(ModSource(f), "\"(reallife_(?:net_lines|net_toast_tender|net_toast_bid|util_line|util_test_tender|util_tab_lines|transaction_broadband_lines)[a-z_0-9]*)\""))
            {
                named.Add(m.Groups[1].Value);
            }
        }
        bool all = named.Count >= 60, notices = true, plain = true;
        string missing = "none missing";
        foreach (string k in named)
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
        Check(all, "net tenders texts: every key the code names is in the English texts (" + named.Count + " keys, " + missing + "); Portuguese and Chinese come with the translation");
        Check(notices && plain, "net tenders texts: the notices are 240 characters or fewer, and no text has a dash, an exclamation mark or a semicolon");
        // the placeholders each text is filled with, as the code gives them
        var holders = new Dictionary<string, string>
        {
            { "reallife_net_toast_tender_open", "buyer speed district day" }, { "reallife_net_toast_tender_renewal", "buyer speed district day" }, { "reallife_net_toast_bid_placed", "buyer speed district price days day" },
            { "reallife_net_toast_bid_floor", "buyer speed district price day" }, { "reallife_net_toast_tender_won", "buyer speed district price live term" }, { "reallife_net_toast_tender_lost", "buyer speed district winner price bid" },
            { "reallife_net_toast_tender_live", "buyer speed fee cost" }, { "reallife_net_toast_tender_ended", "buyer speed taken" }, { "reallife_util_test_tender_done", "buyer speed district day" },
            { "reallife_util_test_tender_close_done", "count winners" }, { "reallife_util_line_subject", "buyer speed district price" }, { "reallife_net_lines_headline", "open held" },
            { "reallife_net_lines_tender_intro", "buyer speed district day" }, { "reallife_net_lines_renewal_intro", "buyer speed district day" }, { "reallife_net_lines_quote_value", "price days uptime" },
            { "reallife_net_lines_bid_value", "price stance crew days" }, { "reallife_net_lines_odds_value", "odds" }, { "reallife_net_lines_cost_value", "price floor" }, { "reallife_net_lines_stance_value", "price kept odds" }, { "reallife_net_lines_crew_odds_note", "fast standard economy" },
            { "reallife_net_lines_cannot_district", "district" }, { "reallife_net_lines_result_intro", "buyer speed district winner price day" }, { "reallife_net_lines_held_intro", "buyer speed district price" },
            { "reallife_net_lines_ending_note", "day" }, { "reallife_net_lines_chosen", "provider" }, { "reallife_net_lines_state_going_live", "day" }, { "reallife_net_lines_state_lost", "winner" }, { "reallife_net_lines_state_settled", "winner" }
        };
        bool holds = true;
        string wrong = "none wrong";
        foreach (KeyValuePair<string, string> kv in holders)
        {
            var found = new HashSet<string>();
            foreach (Match m in Regex.Matches(en[kv.Key], "\\{([a-z_]+)\\}"))
            {
                found.Add(m.Groups[1].Value);
            }
            bool same = found.SetEquals(kv.Value.Split(' '));
            holds &= same;
            wrong = same || wrong != "none wrong" ? wrong : kv.Key;
        }
        Check(holds, "net tenders texts: each text holds the names its code fills and no other (" + wrong + ")");
        string[] sessionKeys =
        {
            "reallife_util_line_stance_undercut", "reallife_util_line_stance_match", "reallife_util_line_stance_premium", "reallife_util_line_crew_fast", "reallife_util_line_crew_standard", "reallife_util_line_crew_economy",
            "reallife_util_line_step_price", "reallife_util_line_step_crew", "reallife_util_line_title", "reallife_util_line_about"
        };
        bool whole = true;
        foreach (string k in sessionKeys)
        {
            whole &= en.TryGetValue(k, out string said) && said.IndexOf('{') < 0;
            if (k.Contains("_stance_") || k.Contains("_crew_"))
            {
                whole &= en.TryGetValue(k + "_trade", out string trade) && trade.IndexOf('{') < 0 && trade.Length <= 80;
            }
        }
        Check(whole, "net tenders texts: the desk's panel texts hold no placeholder and each choice has its short trade-off line");
        Check(en.TryGetValue("reallife_opt_tip_utilities_line_market", out string tip) && tip.Length <= 190 && tip.Split(' ').Length <= 32 && tip.Contains("tenders"),
            "net tenders texts: the option's tip says the tenders and keeps to 190 characters and 32 words");
        bool guide = en.TryGetValue("reallife_guide_utilities", out string page) && page.Contains("# Selling lines from your network");
        foreach (string fact in new[] { "net_line_open_days", "net_line_cost_share", "net_line_bid_floor", "net_line_term_least", "net_line_term_most", "net_line_holder", "net_line_crew_fast", "net_line_crew_economy" })
        {
            guide &= page != null && page.Contains("{" + fact + "}");
        }
        Check(guide && page.Contains("<b>Utilities</b> > <b>Lines</b>") && page.Contains("<b>Line tender</b>") && page.Contains("<b>Go to the desk</b>") && en["reallife_util_tab_lines"] == "Lines" && en["reallife_util_line_title"] == "Line tender"
              && en["reallife_net_lines_go"] == "Go to the desk", "net tenders texts: the Guide's page says how to bid at the desk, with every figure read from the code and every bold name a text of the mod");
    }

    private static void NetTenderFace()
    {
        // the tab, its table and its card on the kit
        UtilitiesScreen screen = NewUtilities("lines", out UtilitiesStub stub);
        UiScene s = LayUtilities(screen);
        string all = TextsOf(s);
        UtilitiesFaceModel model = UtilitiesBuild.Make(UiSamples.UtilitiesFactsOf("lines"), UiSamples.UtilitiesViewOf("lines"), UiSamples.UtilitiesWordsOf((key, english) => english));
        Check(model.Nav.Length == 4 && model.Nav[3].Label == "Lines" && model.Tab == 3 && model.LinesTable != null && model.LinesTable.RowCount == 5 && model.LinesCard != null && model.LinesCard.Actions.Length == 1
              && model.LinesCard.Actions[0].Command == UtilitiesFace.LinesDesk && model.Headline == "Tenders open: 2. Lines held: 1.",
            "net tenders: the kit has a fourth tab, Lines, with a row for each tender, line and result, and the chosen tender's card carries the button to the desk");
        string lacks = string.Empty;
        foreach (string word in new[] { "Codeharbour Software", "Open, bid at your desk", "Live", "Lost to", "Go to the desk", "Undercut", "Your cost to carry" })
        {
            lacks += all.Contains(word) ? string.Empty : " [" + word + "]";
        }
        Check(lacks.Length == 0, "net tenders: the Lines tab names the buyer, the state of each row, the quotes, the stances and the way to the desk (lacks:" + lacks + ")");
        bool pressed = PressUtilities(screen, UtilitiesFace.LinesDesk, 0, out _);
        Check(pressed && stub.Acts.Count == 1 && stub.Acts[0].StartsWith("GoToDesk", StringComparison.Ordinal), "net tenders: Go to the desk on the kit reaches the tenders' own act (" + string.Join(" ", stub.Acts) + ")");
        UtilitiesScreen second = NewUtilities("lines", out UtilitiesStub stub2);
        LayUtilities(second);
        bool chose = PressUtilities(second, UtilitiesFace.LinesBase + UiDataTable.Row, 2, out UiScene after);
        string heldText = TextsOf(after);
        Check(chose && heldText.Contains("Takings so far") && !heldText.Contains("Go to the desk") && stub2.Acts.Count == 0, "net tenders: choosing a line held shows what it has taken and no way to the desk, and does nothing else");
        UtilitiesScreen none = NewUtilities("lines_none", out _);
        string empty = TextsOf(LayUtilities(none));
        Check(empty.Contains("No line tenders yet") && empty.Contains("Tenders open: 0. Lines held: 0.") && empty.Contains("A bid is made at your headquarters' desk"), "net tenders: with no tender the tab says so and where a bid will be made");
        Check(Array.IndexOf(UtilitiesFace.Commands, UtilitiesFace.LinesDesk) >= 0 && Array.IndexOf(UtilitiesFace.Commands, UtilitiesFace.LinesBase + UiDataTable.Row) >= 0 && !screen.Press(UtilitiesFace.LinesBase + UiDataTable.Row, 99)
              && !screen.Press(UiAppWindow.NavCommand, 4), "net tenders: the new commands are in the screen's list, a row that is not there is refused and so is a fifth tab");
        NetTenderWords();
    }

    // What became of a line is read whole under the buyer's name: one row held "...went to The carriers at $120,000.00 a" and neither the month nor the day.
    private static void NetTenderWords()
    {
        foreach (string lang in ModLanguages.All)
        {
            Dictionary<string, string> file = LocaleFile(lang);
            string fault = null;
            int wrapped = 0;
            foreach (string key in new[] { "reallife_net_lines_result_intro", "reallife_net_lines_tender_intro", "reallife_net_lines_renewal_intro", "reallife_net_lines_held_intro" })
            {
                string words = Regex.Replace(file[key].Replace("{buyer}", "Codeharbour Software").Replace("{speed}", "100 Gbps").Replace("{district}", "Garment District").Replace("{winner}", "Wirecastle Broadband")
                    .Replace("{price}", "$120,000.00"), @"\{[a-z]+\}", "171");
                foreach (float width in new[] { 560f, 660f, 900f })
                {
                    var card = new UtilitiesCard { Title = "Codeharbour Software", Sub = words, Chip = "Went to The carriers", Lines = new[] { new UtilitiesLine { Label = "Quote", Value = "$120,000.00" } } };
                    var s = new UiScene();
                    s.Begin("tender card", 1920f, 1080f, true);
                    float h = UtilitiesFace.Card(s, UiAt.Screen, card, 100f, 100f, width, 800f, -1, -1, -1, UiDefaultKeys.Keyboard, true, true);
                    int said = -1, under = -1;
                    for (int i = 0; i < s.ItemCount; i++)
                    {
                        said = said < 0 && s.Items[i].Text == words ? i : said;
                        under = under < 0 && s.Items[i].Text == "Quote" ? i : under;
                    }
                    if (said < 0 || under < 0)
                    {
                        fault = fault ?? "cut at " + width + " px: " + words;
                        continue;
                    }
                    int lines = UiTextRules.Lines(words, UiStyle.Body, s.Items[said].W, 0, out float _);
                    wrapped += lines > 1 ? 1 : 0;
                    if (lines > Math.Max(1f, s.Items[said].Value) + 0.01f || s.Items[said].Y + s.Items[said].H > s.Items[under].Y + 0.01f || s.Items[under].Y + s.Items[under].H > 100f + h + 0.01f)
                    {
                        fault = fault ?? lines + " lines at " + width + " px do not stand over the card's first row: " + words;
                    }
                }
            }
            Check(fault == null && (wrapped > 0 || lang == "zh-cn" || lang == "ko"), "net tenders: " + lang + ": the words under a tender's buyer are read whole, " + wrapped + " of 12 over more than one row"
                + (fault == null ? "" : " (" + fault + ")"));
        }
    }
}
