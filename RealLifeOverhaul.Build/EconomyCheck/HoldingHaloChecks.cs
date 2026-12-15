using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;

// What the holding company's cross-promotion costs a customer figure (run with --holding). Every figure any feature writes
// has it worked again, some five hundred times in the frame of a game hour in a late save, so a figure asks the group once
// which businesses are linked to its own and looks at those alone (CompanyDirector.Halo, HoldingRules.LinkedPlaces). Held
// here, over groups and cities dealt at random: the places and the share are what the question gives pair by pair, every
// figure is the one a walk over all the player's businesses gives, a business with no link looks at no other, nothing is
// allocated, and what an hour's figures take beside that walk. The sources are held to the same steps.
internal static partial class Program
{
    private const int HaloShops = 200;   // the player's businesses in a late save; half of them have a campaign running
    private const int HaloAsks = 525;    // the customer figures written there in the frame of one game hour
    private const int HaloDay = 120;

    /// <summary>A business as the company layer keeps it (CompanyShop): its file, with its place and its campaign, and its district.</summary>
    private sealed class HaloShop
    {
        public ShopFile File;
        public string District;
    }

    /// <summary>The player's businesses, found by their place as the company layer finds them, and the group some of them are in.</summary>
    private sealed class HaloCity
    {
        public readonly List<HaloShop> Shops = new List<HaloShop>();
        public readonly ListIndex<HaloShop, string> Index = new ListIndex<HaloShop, string>(s => s.File.Place, StringComparer.Ordinal);
        public readonly List<string> Linked = new List<string>(HoldingCatalogue.SubsMost);
        public HoldingFile Group;
    }

    private static void HoldingHaloChecks()
    {
        HaloPlaces();
        HaloFigures();
        HaloLooks();
        HaloTime();
        HaloSources();
    }

    private static HaloShop HaloOpen(int number, string district)
    {
        return new HaloShop { File = new ShopFile { Place = (number % 2 == 0 ? "Harbour%20Road~" : "Mill%20Lane~") + (number + 1) }, District = district };
    }

    // A city dealt at random: the businesses over one to seven districts, campaigns that run, are over or are still to come, and
    // a group of so many of the businesses, in the pool or out of it, some of them merged; one group in five also holds a
    // business the company layer does not know, and one in eight has lost its seat.
    private static HaloCity HaloDeal(Random r, int shops, int pushes, int members)
    {
        var c = new HaloCity { Group = new HoldingFile { Seed = 7 } };
        int districts = 1 + r.Next(7);
        var free = new List<int>();
        for (int i = 0; i < shops; i++)
        {
            c.Shops.Add(HaloOpen(i, "District " + r.Next(districts)));
            free.Add(i);
        }
        for (int i = 0; i < pushes; i++)
        {
            int booked = r.Next(5) == 0 ? (r.Next(2) == 0 ? HaloDay - 10 : HaloDay + 1) : HaloDay - 1 - r.Next(3);
            CampaignRules.Book(c.Shops[r.Next(shops)].File, (int)CampaignKind.Flyers, 0, 3 + r.Next(50), booked);
        }
        HoldingFile f = c.Group;
        HoldingRules.Seat(f, "Main~1", 100);
        if (members > 0 && r.Next(5) == 0)
        {
            HoldingRules.Register(f, "Gone%20Street~9", "Gone", r.Next(5), 10, 60000, HowCame.Own, true);
        }
        while (f.Subs.Count < members)
        {
            int at = r.Next(free.Count);
            HoldingRules.Register(f, c.Shops[free[at]].File.Place, "Shop " + free[at], r.Next(5), 10, 60000, HowCame.Own, r.Next(4) > 0);
            free.RemoveAt(at);
        }
        for (int i = 0; i < 3 && f.Concerns.Count >= 2; i++)
        {
            int a = f.Concerns[r.Next(f.Concerns.Count)].Id, b = f.Concerns[r.Next(f.Concerns.Count)].Id;
            if (a != b && f.MembersOf(a) + f.MembersOf(b) <= HoldingCatalogue.EntityMost)
            {
                HoldingRules.Merge(f, a, b, HaloDay - r.Next(40), r.Next(2) == 0, 10);
            }
        }
        f.Strained = r.Next(4) == 0;
        f.Course = (Course)r.Next(3);
        f.CourseUntil = HaloDay - 5 + r.Next(10);
        f.State = r.Next(8) == 0 ? GroupState.Unseated : GroupState.Seated;
        return c;
    }

    // A late save: so many businesses over seven districts, every second one with a campaign running, and the biggest group there is, all of it in the pool.
    private static HaloCity HaloLate(int shops)
    {
        var c = new HaloCity { Group = new HoldingFile { Seed = 7 } };
        HoldingRules.Seat(c.Group, "Main~1", 100);
        for (int i = 0; i < shops; i++)
        {
            HaloShop shop = HaloOpen(i, "District " + i % 7);
            c.Shops.Add(shop);
            if (i % 2 == 0)
            {
                CampaignRules.Book(shop.File, (int)CampaignKind.Flyers, 0, 3 + i % 20, HaloDay - 1);
            }
            if (i % 8 == 0)
            {
                HoldingRules.Register(c.Group, shop.File.Place, "Shop " + i, i % 5, 10, 60000, HowCame.Own, true);   // refused past the most a group holds
            }
        }
        return c;
    }

    // A figure as CompanyDirector.Halo works it (HaloSources holds its text to these steps): the group asked once, then the businesses linked to this one.
    private static int HaloNow(HaloCity c, HaloShop shop, int day)
    {
        int share = HoldingRules.LinkedPlaces(c.Group, shop.File.Place, day, c.Linked);
        long mille = 0;
        for (int i = 0; share > 0 && i < c.Linked.Count; i++)
        {
            HaloShop other = c.Index.First(c.Shops, c.Linked[i], 0);
            int percent = other == null ? 0 : CampaignRules.Footfall(other.File, day);
            if (percent > 0 && string.Equals(other.District, shop.District, StringComparison.Ordinal))
            {
                mille += (long)percent * HoldingCatalogue.HaloBp * share / 10000;
            }
        }
        return (int)((mille + 500) / 1000);
    }

    // The same figure by a walk: every business of the player's looked at, and the group asked about each that has a campaign running in the district.
    private static int HaloWalked(HaloCity c, HaloShop shop, int day)
    {
        long mille = 0;
        for (int i = 0; i < c.Shops.Count; i++)
        {
            HaloShop other = c.Shops[i];
            int percent = ReferenceEquals(other, shop) ? 0 : CampaignRules.Footfall(other.File, day);
            if (percent > 0 && string.Equals(other.District, shop.District, StringComparison.Ordinal))
            {
                mille += (long)percent * HoldingCatalogue.HaloBp * HoldingRules.LinkShare(c.Group, shop.File.Place, other.File.Place, day) / 10000;
            }
        }
        return (int)((mille + 500) / 1000);
    }

    private static void HaloPlaces()
    {
        var into = new List<string>();
        bool same = true;
        int linked = 0, alone = 0;
        for (int seed = 1; seed <= 300; seed++)
        {
            HaloCity c = HaloDeal(new Random(seed * 7919), 40, 0, seed % (HoldingCatalogue.SubsMost + 1));
            for (int i = 0; i < c.Shops.Count; i++)
            {
                string place = c.Shops[i].File.Place;
                into.Add("Left%20Over~1");
                int share = HoldingRules.LinkedPlaces(c.Group, place, HaloDay, into);
                int at = 0;
                for (int j = 0; j < c.Group.Subs.Count; j++)
                {
                    string other = c.Group.Subs[j].Place;
                    if (HoldingRules.Linked(c.Group, place, other))
                    {
                        same &= share > 0 && share == HoldingRules.LinkShare(c.Group, place, other, HaloDay) && at < into.Count && into[at] == other;
                        at++;
                    }
                }
                same &= at == into.Count && (at > 0 || share == 0) && HoldingRules.HasLink(c.Group, place) == (at > 0);
                linked += at > 0 ? 1 : 0;
                alone += at > 0 ? 0 : 1;
            }
        }
        Check(same && linked > 1000 && alone > 1000, "holding cross-promotion: over 300 groups dealt at random the places linked to a business, asked for at once, are those the question pair by pair"
              + " links, with the same share (" + linked + " businesses with a link, " + alone + " without)");
        HoldingFile three = HoldingGroup(3);
        bool none = true;
        foreach (string place in new[] { null, string.Empty, "Nowhere~1" })
        {
            into.Add("Left%20Over~1");
            none &= HoldingRules.LinkedPlaces(three, place, 100, into) == 0 && into.Count == 0;
        }
        into.Add("Left%20Over~1");
        none &= HoldingRules.LinkedPlaces(null, "Shop~1", 100, into) == 0 && into.Count == 0;
        Check(none && HoldingRules.LinkedPlaces(three, "Shop~2", 100, into) == 1000 && string.Join(",", into) == "Shop~1,Shop~3",
            "holding cross-promotion: no group, no place and a place that is not in the group are linked to nothing, and a list that held something is emptied first");
    }

    private static void HaloFigures()
    {
        int differ = 0, lifted = 0, most = 0;
        for (int seed = 1; seed <= 125; seed++)
        {
            HaloCity c = HaloDeal(new Random(seed * 104729), HaloShops, HaloShops, seed % (HoldingCatalogue.SubsMost + 1));
            for (int i = 0; i < c.Shops.Count; i++)
            {
                int now = HaloNow(c, c.Shops[i], HaloDay);
                differ += now == HaloWalked(c, c.Shops[i], HaloDay) ? 0 : 1;
                lifted += now > 0 ? 1 : 0;
                most = Math.Max(most, now);
            }
        }
        Check(differ == 0, "holding cross-promotion: every figure of 125 cities of " + HaloShops + " businesses dealt at random is the one a walk over all the businesses gives ("
              + differ + " differ)");
        Check(lifted > 300 && most > 2, "holding cross-promotion: those cities hold figures enough to tell (" + lifted + " businesses lifted, by at most " + most + " per cent)");
    }

    private static void HaloLooks()
    {
        foreach (int shops in new[] { HaloShops, HaloShops * 2 })
        {
            HaloCity c = HaloLate(shops);
            int outside = 0, inside = 0, pushes = 0;
            bool each = true;
            for (int i = 0; i < c.Shops.Count; i++)
            {
                HaloNow(c, c.Shops[i], HaloDay);
                bool member = c.Group.Sub(c.Shops[i].File.Place) != null;
                outside += member ? 0 : c.Linked.Count;
                inside += member ? 1 : 0;
                each &= !member || c.Linked.Count == HoldingCatalogue.SubsMost - 1;
                pushes += CampaignRules.Footfall(c.Shops[i].File, HaloDay) > 0 ? 1 : 0;
            }
            Check(pushes == shops / 2 && inside == HoldingCatalogue.SubsMost && outside == 0 && each, "holding cross-promotion: with " + shops + " businesses and " + pushes
                  + " campaigns a business outside the group looks at no other business (" + outside + "), and each of the " + inside + " in it at the "
                  + (HoldingCatalogue.SubsMost - 1) + " linked to it");
        }
        HaloCity none = HaloLate(HaloShops);
        none.Group.State = GroupState.Unseated;
        int seen = HaloNow(none, none.Shops[0], HaloDay) + none.Linked.Count;
        none.Group = null;
        seen += HaloNow(none, none.Shops[0], HaloDay) + none.Linked.Count;
        Check(seen == 0, "holding cross-promotion: with no group, or one that has lost its seat, no business is looked at");
    }

    private static void HaloTime()
    {
        HaloCity c = HaloLate(HaloShops);
        double now = HaloHour(c, false), walked = HaloHour(c, true);
        Check(now < 0.5 && now * 3 < walked, "holding cross-promotion: the " + HaloAsks + " customer figures of one game hour, with " + HaloShops
              + " businesses, half of them with a campaign, and a group of " + HoldingCatalogue.SubsMost + ", ask for it in " + now.ToString("0.000")
              + " ms (under 0.5, and under a third of the " + walked.ToString("0.000") + " ms of a walk over every business)");
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < HaloAsks; i++)
        {
            HaloNow(c, c.Shops[i % c.Shops.Count], HaloDay);
        }
        long grown = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(grown == 0, "holding cross-promotion: the figures of an hour allocate nothing for it (" + grown + " bytes)");
    }

    // The quickest of some rounds of an hour's figures, in milliseconds.
    private static double HaloHour(HaloCity c, bool walked)
    {
        double least = double.MaxValue;
        long sum = 0;
        for (int round = 0; round < 60; round++)
        {
            long began = Stopwatch.GetTimestamp();
            for (int i = 0; i < HaloAsks; i++)
            {
                HaloShop shop = c.Shops[i % c.Shops.Count];
                sum += walked ? HaloWalked(c, shop, HaloDay) : HaloNow(c, shop, HaloDay);
            }
            least = Math.Min(least, (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency);
        }
        return sum > 0 ? least : double.MaxValue;
    }

    private static void HaloSources()
    {
        string halo = MethodText(ModSource(@"Economy\Company\CompanyDirector.Effects.cs"), "private int Halo(");
        Check(HaloAsksOnce(halo), "holding source: a customer figure's cross-promotion asks the group once which businesses are linked to its own and looks at those alone");
        Check(halo.Contains("CampaignRules.Footfall(other.File, day)") && halo.Contains("string.Equals(other.District, shop.District, System.StringComparison.Ordinal)")
              && halo.Contains("mille += (long)percent * HaloBp * share / 10000;") && halo.Contains("return (int)((mille + 500) / 1000);"),
            "holding source: the cross-promotion is worked in the game as these checks work it: the linked campaigns of the district, each by the share, to the nearest whole per cent");
        // The ways that cost the hour its frame are told apart: a walk over every business of the player's, and the group asked again about each.
        const string walk = "for (int i = 0; i < _shops.Count; i++)\n{\nCompanyShop other = _shops[i];\nint share = CompanyBridges.LinkShareAt(shop.File.Place, other.File.Place);\n}";
        string again = halo.Replace("ShopAt(_linked[i]);", "ShopAt(_linked[i]);\nshare = CompanyBridges.LinkedPlacesAt(other.File.Place, _others);");
        Check(again != halo && !HaloAsksOnce(again) && !HaloAsksOnce(walk) && !HaloAsksOnce(halo.Replace("_linked.Count", "_shops.Count")) && !HaloAsksOnce(string.Empty),
            "holding source: a walk over every business, or the group asked again about each, does not pass for it");
        Check(Regex.IsMatch(ModSource(@"Economy\Holding\HoldingDirector.Merge.cs"), @"public static int LinkedPlaces\([^}]*ActsFor\(d\) \? HoldingRules\.LinkedPlaces\("),
            "holding source: the linked places are asked of the group's own rule, and only while the group acts");
    }

    // True if a text of Halo asks the group once, before its only loop, and the loop goes over the businesses it answered with, each found by its place.
    private static bool HaloAsksOnce(string body)
    {
        int asks = body.IndexOf("CompanyBridges.LinkedPlacesAt(shop.File.Place, _linked)", StringComparison.Ordinal), loop = body.IndexOf("for (", StringComparison.Ordinal);
        return asks >= 0 && asks < loop && Occurs(body, "CompanyBridges.") == 1 && Occurs(body, "for (") == 1 && body.Contains("i < _linked.Count") && body.Contains("ShopAt(_linked[i])")
               && !body.Contains("_shops");
    }
}
