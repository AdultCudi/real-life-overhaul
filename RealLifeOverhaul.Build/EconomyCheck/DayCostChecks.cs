using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Meta;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Ui;

// What the features cost once they meet in a late save: forty tech firms of sixteen products, with nothing limiting the
// products across the firms, some sold with partners, all founded by the player and ready for the market. The firms' day is
// worked whole in the frame the game turns the day, so it finds a product's records by its number and a firm's products by
// its place, never by going through every product for each (Core/LookupRules, FirmsFile, SectorFile, StudioFile,
// FoundedFile, PartnerFile): each look-up gives exactly what the walk it replaced gave. A press at the Exchange House's desk
// asks each provider once, asks a firm's worth (a walk over a year of every business's statements) on that firm's page only,
// and makes a long list's entries over the frames that follow it. A search of the Guide after an app was opened fills every
// feature's page again, a slice a frame (Ui/Settings/GuideBodyCache), each of its facts found in one look-up.
internal static partial class Program
{
    private const int DayCostFirms = 40, DayCostEach = 16;   // the late save: its firms, and the products of each (SectorCatalogue.ProductsPerFirm)

    private static void DayCost()
    {
        DayCostNumbers();
        DayCostFilled();
        DayCostGroups();
        DayCostFiles();
        DayCostMoved();
        DayCostSame();
        DayCostTime();
        DayCostGrowth();
        DayCostGarbage();
        DayCostFirmsDay();
        DayCostReady();
        DayCostDesk();
        DayCostList();
        DayCostGuide();
        DayCostGuideTime();
        DayCostGuideFills();
        DayCostGuideScreen();
    }

    // ---------------------------------------------------------------- the look-ups themselves

    private sealed class DcItem
    {
        public int Number;
        public string Key;
    }

    // A list changes as the firms' lists do: added to at its end, taken from anywhere, now and then emptied. It grows to some 120 items.
    private static void DcChange(List<DcItem> list, Random r)
    {
        for (int n = r.Next(5); n > 0; n--)
        {
            list.Add(new DcItem { Number = r.Next(60), Key = DcKey(r) });
        }
        for (int n = r.Next(list.Count > 120 ? 12 : 4); n > 0 && list.Count > 0; n--)
        {
            list.RemoveAt(r.Next(list.Count));
        }
        if (r.Next(400) == 0)
        {
            list.Clear();
        }
    }

    private static string DcKey(Random r)
    {
        int k = r.Next(13);
        return k == 0 ? null : "Harbour%20Road~" + k;
    }

    private static void DayCostNumbers()
    {
        var r = new Random(31);
        var list = new List<DcItem>();
        var index = new NumberIndex<DcItem>(x => x.Number);
        int wrong = 0, asked = 0;
        for (int round = 0; round < 4000; round++)
        {
            DcChange(list, r);
            for (int k = 0; k < 5; k++, asked++)
            {
                int number = r.Next(60);
                wrong += ReferenceEquals(index.Of(list, number), list.Find(x => x.Number == number)) ? 0 : 1;
            }
        }
        Check(wrong == 0, "day cost, numbers: the item with a number is the one a walk finds first, after each of 4,000 changes of the list (" + wrong + " of " + asked + " askings wrong)");
        Check(index.Of(null, 1) == null && index.Of(new List<DcItem>(), 1) == null, "day cost, numbers: no list and an empty list have no item");
        var other = new List<DcItem> { new DcItem { Number = 7 }, new DcItem { Number = 7 } };
        Check(ReferenceEquals(index.Of(other, 7), other[0]) && index.Of(other, 8) == null, "day cost, numbers: another list (another save) is read afresh, and the first of a number stands for it");
    }

    // The first day of a save makes a record for each product with an asking before and after each: the list is read once an item, not once an item for each asking.
    private static void DayCostFilled()
    {
        var list = new List<DcItem>();
        var index = new NumberIndex<DcItem>(x => x.Number);
        bool right = true;
        for (int i = 0; i < 640; i++)
        {
            right &= index.Of(list, i) == null;
            list.Add(new DcItem { Number = i });
            right &= ReferenceEquals(index.Of(list, i), list[i]);
        }
        Check(right && index.Walked == 640, "day cost, numbers: a list filled to 640 with an asking before and after each item is read once an item (" + index.Walked + " read, wanted 640)");
        list.RemoveAt(100);
        Check(index.Of(list, 100) == null && ReferenceEquals(index.Of(list, 639), list[638]) && index.Walked == 640 + 639,
            "day cost, numbers: after an item is taken out the list is read again, once (" + index.Walked + " read, wanted 1279)");
    }

    private static void DayCostGroups()
    {
        var r = new Random(77);
        var list = new List<DcItem>();
        var groups = new ListGroups<DcItem>(x => x.Key);
        int wrong = 0, stamp = 0, met = 0;
        for (int round = 0; round < 4000; round++)
        {
            DcChange(list, r);
            if (list.Count > 0 && r.Next(3) == 0)
            {
                list[r.Next(list.Count)].Key = DcKey(r);   // given another key where it stands, as a moved firm's products are: the stamp tells it
                stamp++;
            }
            string key = "Harbour%20Road~" + r.Next(1, 14);   // 13: a key nothing has
            int at = groups.First(list, key, stamp);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Key == key)
                {
                    wrong += at == i ? 0 : 1;
                    at = groups.Next(at);
                    met++;
                }
            }
            wrong += at == -1 ? 0 : 1;
        }
        Check(wrong == 0 && met > 10000, "day cost, groups: going along a key's items meets those of a walk along the whole list, in its order, after each of 4,000 changes (" + wrong + " wrong, "
                                         + met + " met)");
        int built = groups.Built;
        groups.First(list, "Harbour%20Road~1", stamp);
        groups.First(list, "Harbour%20Road~2", stamp);
        bool kept = groups.Built == built;
        groups.First(list, "Harbour%20Road~2", stamp + 1);
        Check(kept && groups.Built == built + 1, "day cost, groups: made once while nothing changes, and again when the stamp does");
        Check(groups.First(list, null, stamp) == -1 && groups.First(null, "Harbour%20Road~1", stamp) == -1 && groups.Next(-1) == -1 && groups.Next(int.MaxValue) == -1,
            "day cost, groups: no key, no list and no place have nothing after them");
    }

    // ---------------------------------------------------------------- the firms' files against the walks they replaced

    private static Product DcProductWalked(FirmsFile f, int id)
    {
        for (int i = 0; i < f.Products.Count; i++)
        {
            if (f.Products[i].Id == id)
            {
                return f.Products[i];
            }
        }
        return null;
    }

    private static SectorProduct DcRecordWalked(SectorFile f, int id)
    {
        for (int i = 0; i < f.Products.Count; i++)
        {
            if (f.Products[i].Id == id)
            {
                return f.Products[i];
            }
        }
        return null;
    }

    private static SectorFirm DcFirmWalked(SectorFile f, string place)
    {
        for (int i = 0; i < f.Firms.Count; i++)
        {
            if (f.Firms[i].Place == place)
            {
                return f.Firms[i];
            }
        }
        return null;
    }

    private static FoundedFirm DcFoundedWalked(FoundedFile f, string place)
    {
        for (int i = 0; i < f.Items.Count; i++)
        {
            if (f.Items[i].Place == place)
            {
                return f.Items[i];
            }
        }
        return null;
    }

    private static Partnership DcDealWalked(PartnerFile f, int id)
    {
        for (int i = 0; i < f.Deals.Count; i++)
        {
            if (f.Deals[i].ProductId == id)
            {
                return f.Deals[i];
            }
        }
        return null;
    }

    private static GameDev DcGameWalked(StudioFile f, int id)
    {
        for (int i = 0; i < f.Games.Count; i++)
        {
            if (f.Games[i].Id == id)
            {
                return f.Games[i];
            }
        }
        return null;
    }

    private static long DcArrWalked(FirmsFile f, string place)
    {
        long arr = 0;
        for (int i = 0; i < f.Products.Count; i++)
        {
            Product p = f.Products[i];
            arr += p.Place == place && p.Live ? FirmsRules.MonthlyRevenue(p) * 12 : 0;
        }
        return arr;
    }

    private static long DcFormerWalked(FirmsFile f, Product p, int day, int year)
    {
        long served = 0;
        for (int i = 0; p.K == ProductKind.Licence && i < f.Products.Count; i++)
        {
            Product o = f.Products[i];
            if (ReferenceEquals(o, p) || o.Place != p.Place || o.K != ProductKind.Licence || o.Stage < 2 || o.Ended <= 0 || SectorRules.MarketOf(o) != SectorRules.MarketOf(p))
            {
                continue;
            }
            int age = Math.Max(0, day - o.Ended);
            served += age < year ? Math.Max(0L, o.Users) * (year - age) / year : 0;
        }
        return served;
    }

    // A firm's products by its chain, and by the walk, as their ids in order.
    private static string DcChain(FirmsFile f, string place)
    {
        var ids = new StringBuilder();
        for (int i = f.FirstAt(place); i >= 0; i = f.NextAt(i))
        {
            ids.Append(f.Products[i].Id).Append(' ');
        }
        return ids.ToString();
    }

    private static string DcChainWalked(FirmsFile f, string place)
    {
        var ids = new StringBuilder();
        for (int i = 0; i < f.Products.Count; i++)
        {
            ids.Append(f.Products[i].Place == place ? f.Products[i].Id + " " : string.Empty);
        }
        return ids.ToString();
    }

    private static string DcPlace(int n) => (n % 3 == 0 ? "Harbour%20Road~" : n % 3 == 1 ? "Lantern%20Street~" : "Mill%20Lane~") + n;

    // Products started, withdrawn, trimmed and taken out, firms moved and closed, in any order: each answer is the walk's.
    private static void DayCostFiles()
    {
        var r = new Random(8);
        var f = new FirmsFile { Seed = 8 };
        const int places = 12;
        for (int i = 0; i < places; i++)
        {
            f.Firms.Add(new Firm { Place = DcPlace(i) });
        }
        int wrong = 0, moved = 0, closed = 0, most = 0;
        var n = new MoveCount();
        for (int round = 0; round < 3000; round++)
        {
            int act = r.Next(40);
            Product any = f.Products.Count > 0 ? f.Products[r.Next(f.Products.Count)] : null;
            if (act < 24 || any == null)
            {
                var p = new Product { Id = f.Next(), Place = DcPlace(r.Next(places)), Segment = (int)Segment.Enterprise, Stage = 1 };
                p.Kind = (int)(r.Next(2) == 0 ? ProductKind.Licence : ProductKind.Saas);
                p.Users = r.Next(5000);
                f.Products.Add(p);
            }
            else if (act < 34)
            {
                any.Stage = 2;
                any.Ended = r.Next(1, 100);
                FirmsRules.TrimWithdrawn(f, any);
            }
            else if (act < 37)
            {
                f.Products.Remove(any);
            }
            else if (act < 39)
            {
                MoveRules.Firms(f, any.Place, DcPlace(r.Next(places)), 5, ref n);
                moved++;
            }
            else
            {
                Firm gone = f.FirmAt(any.Place);
                closed += gone != null && FirmsRules.Close(f, gone, 5) > 0 ? 1 : 0;
                f.Firms.Add(new Firm { Place = any.Place });
            }
            most = Math.Max(most, f.Products.Count);
            int id = r.Next(1, f.NextId + 1);
            string place = DcPlace(r.Next(places + 1));
            wrong += ReferenceEquals(f.ProductOf(id), DcProductWalked(f, id)) ? 0 : 1;
            wrong += DcChain(f, place) == DcChainWalked(f, place) ? 0 : 1;
            wrong += FirmsRules.Arr(f, place) == DcArrWalked(f, place) ? 0 : 1;
            wrong += any == null || SectorRules.Former(f, any, 100, 60) == DcFormerWalked(f, any, 100, 60) ? 0 : 1;
        }
        Check(wrong == 0 && moved > 100 && closed > 20 && most > 60,
            "day cost, files: a product by its number, a firm's products in the list's order, its revenue a year and the companies its withdrawn licences served are the walks' after each of "
            + "3,000 products started, withdrawn and taken out, firms moved and closed (" + wrong + " wrong; " + moved + " moves, " + closed + " firms closed, " + most + " products at the most)");
    }

    // ---------------------------------------------------------------- the late save

    private sealed class DcCity
    {
        public readonly FirmsFile Firms = new FirmsFile { Seed = 3 };
        public readonly SectorFile Sector = new SectorFile { Seed = 3 };
        public readonly FoundedFile Founded = new FoundedFile();
        public readonly StudioFile Studio = new StudioFile { Seed = 3 };
        public readonly PartnerFile Deals = new PartnerFile { Seed = 3 };
    }

    // Every firm has its products, a quarter of them licences and half of those withdrawn, started in turn with the other firms', so they stand all along the list. Each record has
    // a figure of its own, so a wrong answer shows in a sum.
    private static DcCity DcMake(int firms, int each)
    {
        var c = new DcCity();
        for (int i = 0; i < firms; i++)
        {
            c.Firms.Firms.Add(new Firm { Place = DcPlace(i) });
            c.Sector.Firms.Add(new SectorFirm { Place = DcPlace(i), LostToOutage = i + 1 });
            c.Founded.Items.Add(new FoundedFirm { Place = DcPlace(i), Day = i + 1 });
        }
        for (int i = 0; i < firms * each; i++)
        {
            int turn = i / firms;
            bool withdrawn = turn % 8 == 4;
            var p = new Product { Id = c.Firms.Next(), Place = DcPlace(i % firms), Segment = (int)Segment.Enterprise };
            p.Kind = (int)(turn % 4 == 0 ? ProductKind.Licence : ProductKind.Saas);
            p.Stage = withdrawn ? 2 : 1;
            p.Ended = withdrawn ? 80 : 0;
            p.Users = 100 + i;
            p.Share = 50 + i % 7;
            c.Firms.Products.Add(p);
            c.Sector.Products.Add(new SectorProduct { Id = p.Id, Known = i + 1 });
            c.Studio.Games.Add(new GameDev { Id = p.Id, Place = p.Place, Work = i + 1 });
        }
        for (int i = 0; i < 44; i++)   // the most deals there are partners for: twelve companies of two, twenty startups
        {
            Product p = c.Firms.Products[i * 7 % c.Firms.Products.Count];
            c.Deals.Deals.Add(new Partnership { Id = i + 1, ProductId = p.Id, Place = p.Place });
        }
        return c;
    }

    // A firm moved by the moving company is found at its new building at once and never at the old one, by each look-up that was made before the move.
    private static void DayCostMoved()
    {
        DcCity c = DcMake(DayCostFirms, DayCostEach);
        string from = DcPlace(3), over = DcPlace(5), to = "Quay%20Walk~1";
        string own = DcChain(c.Firms, from);
        SectorFirm sector = c.Sector.FirmAt(from);
        FoundedFirm founded = c.Founded.Of(from);
        var more = new MoveExtras { Sector = c.Sector, Founded = c.Founded, Studio = c.Studio, Partners = c.Deals };
        MoveRules.Follow(from, to, c.Firms, null, null, null, 50, more);
        Check(own.Length > 0 && c.Firms.FirstAt(from) == -1 && DcChain(c.Firms, to) == own && c.Sector.FirmAt(from) == null && ReferenceEquals(c.Sector.FirmAt(to), sector)
              && c.Founded.Of(from) == null && ReferenceEquals(c.Founded.Of(to), founded),
            "day cost, moves: a firm moved is found with its products at the new building, and nothing of it at the old one");
        MoveRules.Follow(to, over, c.Firms, null, null, null, 51, more);   // into a building where another firm of the player's stood: that one closes
        Check(DcChain(c.Firms, over) == own && c.Firms.FirstAt(to) == -1 && ReferenceEquals(c.Sector.FirmAt(over), sector) && ReferenceEquals(c.Founded.Of(over), founded),
            "day cost, moves: moved into a building where another firm of the player's stood, its own products alone are found there");
        FoundedFirm alone = c.Founded.Of(DcPlace(7));
        alone.Place = "Quay%20Walk~2";   // given outside the rules of a move, as the founding part gives it (TechDirector.Founding.cs): whoever gives a place, the look-up knows
        Check(ReferenceEquals(c.Founded.Of("Quay%20Walk~2"), alone) && c.Founded.Of(DcPlace(7)) == null, "day cost, moves: a place given by any other part is known to the look-up");
    }

    // What the firms' day asks the files for, each asking where its method makes it: each product's records and deal (TechDirector.Sector.cs, SectorPulls and SectorProductDay;
    // .Founding.cs, NicheFrame and NicheSold; .Partners.cs), the records let go (SectorFile.Prune), each firm's shares and products (.Firms.cs, FirmsDay), a studio's games
    // (.Studio.cs, StudioFirm), a licence's withdrawn ones (SectorRules.Former) and the firm's revenue (ArrNet, FirmsRules.Arr). A sum any wrong answer changes, and so does
    // another order of a firm's products.
    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static long DcDay(DcCity c)
    {
        FirmsFile f = c.Firms;
        long sum = 17;
        for (int i = 0; i < f.Products.Count; i++)
        {
            Product p = f.Products[i];
            Partnership d = c.Deals.DealFor(p.Id);
            sum = sum * 31 + c.Sector.ProductAt(p.Id).Known + c.Sector.ProductFor(p.Id).Known + c.Founded.Of(p.Place).Day + (d != null ? d.Id : 0);
            sum = sum * 31 + f.ProductOf(c.Sector.Products[i].Id).Users;
        }
        for (int n = 0; n < f.Firms.Count; n++)
        {
            string place = f.Firms[n].Place;
            int shares = 0;
            for (int i = f.FirstAt(place); i >= 0; i = f.NextAt(i))
            {
                shares += f.Products[i].Share;
            }
            for (int i = f.FirstAt(place); i >= 0; i = f.NextAt(i))
            {
                Product p = f.Products[i];
                Partnership d = c.Deals.DealFor(p.Id);
                sum = sum * 31 + p.Id + c.Sector.FirmFor(place).LostToOutage + c.Sector.ProductAt(p.Id).Known + c.Founded.Of(place).Day + (d != null ? d.Id : 0) + c.Studio.GameOf(p.Id).Work;
                sum = sum * 31 + SectorRules.Former(f, p, 100, 60);
            }
            sum = sum * 31 + shares + FirmsRules.Arr(f, place);
        }
        return sum;
    }

    // The same day by the walks it was made of.
    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static long DcDayWalked(DcCity c)
    {
        FirmsFile f = c.Firms;
        long sum = 17;
        for (int i = 0; i < f.Products.Count; i++)
        {
            Product p = f.Products[i];
            Partnership d = DcDealWalked(c.Deals, p.Id);
            sum = sum * 31 + DcRecordWalked(c.Sector, p.Id).Known + DcRecordWalked(c.Sector, p.Id).Known + DcFoundedWalked(c.Founded, p.Place).Day + (d != null ? d.Id : 0);
            sum = sum * 31 + DcProductWalked(f, c.Sector.Products[i].Id).Users;
        }
        for (int n = 0; n < f.Firms.Count; n++)
        {
            string place = f.Firms[n].Place;
            int shares = 0;
            for (int i = 0; i < f.Products.Count; i++)
            {
                shares += f.Products[i].Place == place ? f.Products[i].Share : 0;
            }
            for (int i = 0; i < f.Products.Count; i++)
            {
                Product p = f.Products[i];
                if (p.Place != place)
                {
                    continue;
                }
                Partnership d = DcDealWalked(c.Deals, p.Id);
                sum = sum * 31 + p.Id + DcFirmWalked(c.Sector, place).LostToOutage + DcRecordWalked(c.Sector, p.Id).Known + DcFoundedWalked(c.Founded, place).Day + (d != null ? d.Id : 0)
                      + DcGameWalked(c.Studio, p.Id).Work;
                sum = sum * 31 + DcFormerWalked(f, p, 100, 60);
            }
            sum = sum * 31 + shares + DcArrWalked(f, place);
        }
        return sum;
    }

    private static void DayCostSame()
    {
        DcCity c = DcMake(DayCostFirms, DayCostEach);
        Check(c.Firms.Products.Count == DayCostFirms * DayCostEach && DayCostEach == SectorCatalogue.ProductsPerFirm && DcDay(c) == DcDayWalked(c),
            "day cost, the day: " + DayCostFirms + " firms with " + c.Firms.Products.Count + " products get from the look-ups what the walks gave them, each firm's products in the list's order");
        c.Sector.Products.RemoveAt(9);
        int gone = c.Firms.Products[30].Id;
        c.Firms.Products.RemoveAt(30);
        int let = c.Sector.Prune(null, id => c.Firms.ProductOf(id) != null);
        Check(let == 1 && c.Sector.ProductAt(gone) == null && c.Sector.Products.Count == c.Firms.Products.Count - 1 && c.Sector.ProductFor(c.Firms.Products[9].Id).Known == 0,
            "day cost, the day: a product taken out has its record let go, and one without a record is given a new one (" + let + " let go)");
    }

    // The least of many runs, in ms: what the work takes when nothing else has the processor. They go on for half a second, past the first runs, whose code is not yet compiled as it stays.
    private static double DcLeast(DcCity c, bool walked)
    {
        double least = double.MaxValue;
        long first = Stopwatch.GetTimestamp();
        for (int run = 0; run < 40 || DcSince(first) < 500.0; run++)
        {
            long began = Stopwatch.GetTimestamp();
            long sum = walked ? DcDayWalked(c) : DcDay(c);
            double ms = DcSince(began);
            least = sum != 0 ? Math.Min(least, ms) : least;
        }
        return least;
    }

    private static double DcSince(long began) => (Stopwatch.GetTimestamp() - began) * 1000.0 / Stopwatch.Frequency;

    private static void DayCostTime()
    {
        DcCity c = DcMake(DayCostFirms, DayCostEach);
        double looked = DcLeast(c, false), walked = DcLeast(c, true);
        Check(looked * 4.0 < walked, "day cost, time: the look-ups of a day of " + DayCostFirms + " firms and " + c.Firms.Products.Count + " products take " + looked.ToString("0.000") + " ms, "
                                     + walked.ToString("0.000") + " ms by walking the lists for each (wanted under a quarter)");
    }

    // Four times the firms are four times the products: the day grows with the products, not with the products times the products.
    private static void DayCostGrowth()
    {
        DcCity some = DcMake(DayCostFirms, DayCostEach), many = DcMake(DayCostFirms * 4, DayCostEach);
        double t1 = DcLeast(some, false), t4 = DcLeast(many, false);
        Check(t4 < 10.0 * Math.Max(t1, 0.01), "day cost, time: the look-ups of four times the firms take about four times as long, not sixteen (" + t1.ToString("0.000") + " ms with "
                                              + some.Firms.Products.Count + " products, " + t4.ToString("0.000") + " ms with " + many.Firms.Products.Count + ")");
    }

    private static void DayCostGarbage()
    {
        DcCity c = DcMake(DayCostFirms, DayCostEach);
        DcDay(c);
        long before = GC.GetAllocatedBytesForCurrentThread();
        DcDay(c);
        DcDay(c);
        long made = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(made == 0, "day cost, garbage: a day's look-ups allocate nothing once the look-ups are made (" + made + " bytes)");
    }

    // ---------------------------------------------------------------- the day's methods go along a firm's own products

    // A method that goes through every firm's products: a loop to the end of the whole list, or none along the firm's own.
    private static bool DcWalksAll(string method) => !method.Contains("FirstAt(") || Regex.IsMatch(method, @"<\s*(\w+\.)*Products\.Count");

    private static void DayCostFirmsDay()
    {
        string day = MethodText(ModSource(@"Tech\TechDirector.Firms.cs"), "private void FirmsDay(int day)");
        var methods = new Dictionary<string, string>
        {
            ["FirmsDay"] = day,
            ["AssignDay"] = MethodText(ModSource(@"Tech\TechDirector.Assign.cs"), "private void AssignDay(int day)"),
            ["StudioFirm"] = MethodText(ModSource(@"Tech\TechDirector.Studio.cs"), "private void StudioFirm("),
            ["FoundRules.BestLive"] = MethodText(ModSource(@"Tech\Founding\FoundRules.cs"), "public static Product BestLive("),
            ["ArrNet"] = MethodText(ModSource(@"Tech\TechDirector.Partners.cs"), "internal long ArrNet(string place)"),
            ["FirmsRules.Arr"] = MethodText(ModSource(@"Tech\Firms\FirmsRules.cs"), "public static long Arr("),
            ["SectorRules.Former"] = MethodText(ModSource(@"Tech\Sector\SectorRules.cs"), "public static long Former(")
        };
        var all = new List<string>();
        foreach (KeyValuePair<string, string> m in methods)
        {
            if (DcWalksAll(m.Value))
            {
                all.Add(m.Key);
            }
        }
        Check(all.Count == 0 && Occurs(day, "_firmsFile.FirstAt(file.Place)") == 2, "day cost, sources: what is asked for each firm of a day goes along the firm's own products ("
                                                                                   + (all.Count == 0 ? methods.Count + " methods" : "these walk every firm's: " + string.Join(", ", all)) + ")");
        string old = day.Replace("int i = _firmsFile.FirstAt(file.Place); i >= 0; i = _firmsFile.NextAt(i)", "int i = 0; i < _firmsFile.Products.Count; i++");
        Check(old != day && DcWalksAll(old), "day cost, sources: a day that walks every product for each firm is caught (wrong case)");
        var walks = new List<string>();
        foreach (KeyValuePair<string, string> line in new Dictionary<string, string>   // what the day asks for each product, and the file it stands in
        {
            ["Product ProductOf(int id) => _byId.Of(Products, id);"] = @"Tech\Firms\FirmsModel.cs",
            ["int FirstAt(string place) => _byFirm.First(Products, place, Product.Given);"] = @"Tech\Firms\FirmsModel.cs",
            ["SectorProduct ProductAt(int id) => _productAt.Of(Products, id);"] = @"Tech\Sector\SectorFile.cs",
            ["SectorFirm FirmAt(string place) => _firmAt.First(Firms, place, SectorFirm.Given);"] = @"Tech\Sector\SectorFile.cs",
            ["FoundedFirm Of(string place) => _of.First(Items, place, FoundedFirm.Given);"] = @"Tech\Founding\FoundedFirm.cs",
            ["GameDev GameOf(int id) => _gameOf.Of(Games, id);"] = @"Tech\Studio\StudioFile.cs",
            ["Partnership DealFor(int productId) => _dealFor.Of(Deals, productId);"] = @"Tech\Partners\PartnerFile.cs",
            ["FirmPlace FirmOf(string place) => _firmOf.First(_firms, place, Firm.Given);"] = @"Tech\TechDirector.Firms.cs"
        })
        {
            if (Occurs(ModSource(line.Value), line.Key) != 1)
            {
                walks.Add(line.Key.Substring(0, line.Key.IndexOf(" =>", StringComparison.Ordinal)));
            }
        }
        Check(walks.Count == 0, "day cost, sources: what is asked for each product of a day is one look-up, and one by a firm's place is made again when a place is given ("
                                + (walks.Count == 0 ? "8 look-ups" : "not so: " + string.Join(", ", walks)) + ")");
    }

    // ---------------------------------------------------------------- a press at the Exchange House's desk

    // The desk's first page asks no firm's worth. Nothing is lost by it: a firm whose month is enough for a listing is always worth something, whatever its debt and its growth, so the last
    // of ExitBankers' tests refuses none that the month let through.
    private static void DayCostReady()
    {
        long least = ExitCatalogue.ListMrrLeast, lowest = long.MaxValue;
        int tried = 0, worthless = 0;
        foreach (long arr in new[] { 0L, least, least * 11, least * 12 - 1, least * 12, least * 40, least * 5000 })
        {
            foreach (long steady in new[] { 0L, least / 2, least, least + 1, least * 3, least * 900 })
            {
                foreach (int growth in new[] { -5000, -1000, 0, 1000, 20000 })
                {
                    foreach (int debt in new[] { 0, 500, 1000, 5000 })
                    {
                        if (ExitRules.ListMonth(arr, steady) < least)
                        {
                            continue;
                        }
                        tried++;
                        long worth = ExitRules.ListValue(FirmsRules.Value(new Firm { Debt = debt }, arr, growth, steady), 0L);
                        lowest = Math.Min(lowest, worth);
                        worthless += worth <= 0 ? 1 : 0;
                    }
                }
            }
        }
        Check(tried > 400 && worthless == 0, "day cost, the desk: a firm whose month lets it list is worth something at any debt and growth, so the first page needs no worth to say it can (" + tried
                                             + " firms, " + worthless + " worth nothing, the least " + lowest + " cents)");
    }

    private static bool DcAskedOnce(string open, string providers, string counted) =>
        Occurs(open, "Show()") == 1 && Occurs(open, "Survey(") == 1 && open.Contains("shown ? Counted(out read) : Survey(out read)") && providers.Contains("_counts[p] = _offers.Count;")
        && counted.Length > 0 && !counted.Contains("Ask(");

    private static bool DcWorthOnce(string offers, string why)
    {
        int page = offers.IndexOf("if (page > 0)", StringComparison.Ordinal), every = offers.IndexOf("for (int i = 0; i < _firms.Count; i++)", StringComparison.Ordinal);
        int worth = offers.IndexOf("ListValueOf(", StringComparison.Ordinal);
        return page >= 0 && worth > page && every > worth && Occurs(offers, "ListValueOf(") == 1 && why.Length > 0 && !why.Contains("ListValueOf(") && !why.Contains("BooksWorth");
    }

    private static bool DcFactsOnce(string engage) =>
        Occurs(engage, "Facts()") == 1 && engage.Contains("EngageWhy(r)") && !engage.Contains("Requirements(out") && !engage.Contains("Retainer()") && !engage.Contains("Worth()");

    private static bool DcTradeLooked(string trades) =>
        trades.Contains("TradeAt.TryGetValue(s.Address, out int trade)") && !trades.Contains("Books.Key(") && !trades.Contains("IndexOf(");

    private static void DayCostDesk()
    {
        string desk = ModSource(@"Exchange\ExchangeDesk.cs"), tech = ModSource(@"Tech\TechDirector.Exchange.cs"), market = ModSource(@"Markets\MarketDirector.Exchange.cs");
        string open = MethodText(desk, "public bool Open()"), providers = MethodText(desk, "private int Providers("), counted = MethodText(desk, "private string Counted(");
        Check(DcAskedOnce(open, providers, counted), "day cost, the desk: a press asks each provider for its lines once, and the log's counts are those of the page just filled");
        Check(!DcAskedOnce(open.Replace("shown ? Counted(out read) : Survey(out read)", "Survey(out read)"), providers, counted),
            "day cost, the desk: a desk that asks every provider again for its log line is caught (wrong case)");

        string offers = MethodText(tech, "public bool PaperOffers("), why = MethodText(tech, "private string ExitBankersWhy(");
        Check(DcWorthOnce(offers, why), "day cost, the desk: a firm's worth is asked once on that firm's own page, and for no firm on the first page");
        Check(!DcWorthOnce(offers, why.Replace("return null;", "return ListValueOf(firm) <= 0 ? TechText.T(\"reallife_exit_refuse_not_ready\") : null;")),
            "day cost, the desk: a first page that asks every ready firm's worth is caught (wrong case)");
        Check(offers.Contains("?? (worth <= 0 ? TechText.T(\"reallife_exit_refuse_not_ready\") : null);")
              && MethodText(ModSource(@"Tech\TechDirector.Exits.cs"), "internal bool ExitBankers(").Contains("|| value <= 0)"),
            "day cost, the desk: a firm worth nothing is still refused on its own page and at the signature");

        string engage = MethodText(market, "private void AddEngage(");
        Check(DcFactsOnce(engage), "day cost, the desk: the company's line reads the facts of every registration once, for the requirements, the fee and the refusal");
        Check(!DcFactsOnce(engage.Replace("EngageWhy(r)", "EngageWhy()")), "day cost, the desk: a line that reads them again for the refusal is caught (wrong case)");

        string trades = Slice(ModSource(@"Wiring\ListingLinks.cs"), "private static void TradeTakings(", "\n            }\n");
        Check(DcTradeLooked(trades), "day cost, the desk: a quarter's statements are looked up by their address as it stands, with no words made and no list searched for each");
        Check(!DcTradeLooked(trades.Replace("TradeAt.TryGetValue(s.Address, out int trade)", "Keys.IndexOf(Books.Key(s.Address)) >= 0")),
            "day cost, the desk: a search of a list by words made for each statement is caught (wrong case)");
    }

    // The list's entries: those that fill the window with the press, the rest a few a frame by its own Update, all at once where that does not run, none for a list the RLO interface draws.
    private static void DayCostList()
    {
        string list = ModSource(@"Core\GameUi\TravelList.cs");
        string entry = MethodText(list, "private void Entry("), open = MethodText(list, "public void Open("), show = MethodText(list, "private void ShowRows()");
        string make = MethodText(list, "private void MakeRows("), frame = MethodText(list, "private void OnUpdate()"), release = MethodText(list, "public void Release()");
        Check(entry.Length > 0 && !entry.Contains("Instantiate(") && !entry.Contains("MakeRows(") && make.Contains("Instantiate(_template,") && Occurs(list, "Instantiate(_template") == 1
              && InOrder(make, "_made < most", "Instantiate(_template,", "_made++;", "Dress(row"),
            "day cost, the list: filling a list makes no entry's object; they are made in one place, up to a count");
        Check(show.Contains("!_faced") && show.Contains("MakeRows(_keys != null && _keys.Runs ? RowsAtOnce : int.MaxValue);") && Occurs(open, "ShowRows();") == 2 && release.Contains("ShowRows();")
              && InOrder(open, "_faced = TakeFace();", "return;", "ShowRows();", "_root.SetActive(true);"),
            "day cost, the list: opening makes the entries that fill the window, every one where the window's Update does not run, and none for a list a face draws until it gives it back");
        Check(InOrder(frame, "!Owner.IsOpen", "Owner.MoreRows();", "PlayerAction.Cancel.Pressed()", "enabled = false;", "Owner.AllRows();")
              && MethodText(list, "internal void MoreRows()").Contains("MakeRows(_made + RowsAFrame);"),
            "day cost, the list: the others follow a few a frame while it is open, and all at once if that stops");
        int atOnce = DcFigure(list, @"RowsAtOnce = (\d+);"), aFrame = DcFigure(list, @"RowsAFrame = (\d+);"), window = DcFigure(list, @"rect\.sizeDelta = new Vector2\(775f, (\d+)f\);");
        float filled = atOnce / 2 * (RealLifeOverhaul.Exchange.ExchangeCatalogue.HeadingHeight + 104f + 2f * 10f);   // headings, each with an entry under it, and the list's gaps
        Check(window > 0 && filled >= window - 150 && atOnce <= 16 && aFrame >= 1 && aFrame <= 4,
            "day cost, the list: the first entries fill the view (" + atOnce + " made with the press take " + filled + " of a window " + window + " high with its headline) and "
            + aFrame + " follow a frame");
    }

    private static int DcFigure(string source, string pattern)
    {
        Match m = Regex.Match(source, pattern);
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }

    // ---------------------------------------------------------------- a search of the Guide

    // A search over pages of which a table says which have the words, and which are a frame's work by themselves.
    private sealed class DcGuide
    {
        public readonly GuideSearch Search;
        public bool[] Has = new bool[0];
        public int[] Asked = new int[0];
        public int Behind;   // pages that wanted a slice of their own and were asked behind another
        private bool[] _alone = new bool[0];
        private int _inSlice;

        public DcGuide()
        {
            Search = new GuideSearch(Hit, page => _alone[page]);
        }

        private bool Hit(int page)
        {
            Asked[page]++;
            Behind += _alone[page] && _inSlice > 0 ? 1 : 0;
            _inSlice++;
            return Has[page];
        }

        public void Type(int pages, Random r)
        {
            Has = new bool[pages];
            _alone = new bool[pages];
            Asked = new int[pages];
            for (int i = 0; i < pages; i++)
            {
                Has[i] = r.Next(3) == 0;
                _alone[i] = r.Next(12) == 0;
            }
            Search.Begin(pages, true);
        }

        // A frame's slice with no end, of one page, or cut by the clock after a few microseconds; false if what it says of the search is not so.
        public bool Frame(int how, Random r)
        {
            _inSlice = 0;
            WorkSlice slice = how == 0 ? WorkSlice.Whole : how == 1 ? WorkSlice.Of(0.0, 1) : WorkSlice.Of(r.Next(1, 9) * 0.0005, r.Next(1, 4));
            return Search.Step(ref slice) != Search.Going && _inSlice > 0;
        }
    }

    private static void DayCostGuide()
    {
        var r = new Random(50);
        int wrong = 0, notOnce = 0, behind = 0, frames = 0;
        for (int round = 0; round < 3000; round++)
        {
            var g = new DcGuide();
            int pages = r.Next(40);
            if (r.Next(3) == 0)
            {
                g.Type(pages, r);
                for (int n = r.Next(4); n > 0 && g.Search.Going; n--)   // another letter comes while the search is under way
                {
                    wrong += g.Frame(round % 3, r) ? 0 : 1;
                }
            }
            g.Type(pages, r);
            for (; g.Search.Going && frames < 1000000; frames++)
            {
                wrong += g.Frame(round % 3, r) ? 0 : 1;
            }
            var walk = new List<int>();
            for (int page = 0; page < pages; page++)
            {
                notOnce += g.Asked[page] == 1 ? 0 : 1;
                if (g.Has[page])
                {
                    walk.Add(page);
                }
            }
            wrong += string.Join(",", g.Search.Found) == string.Join(",", walk) ? 0 : 1;
            behind += g.Behind;
        }
        Check(wrong == 0 && notOnce == 0 && behind == 0, "day cost, the Guide: a search cut into slices finds what one walk over the pages finds, in their order, each page asked once, also when"
                                                         + " another letter came midway (3,000 searches in " + frames + " slices: " + wrong + " wrong, " + notOnce + " pages not asked once, " + behind
                                                         + " that want a slice of their own asked behind another)");
        var all = new GuideSearch(page => throw new InvalidOperationException(), page => true);
        all.Begin(5, false);
        Check(!all.Going && string.Join(",", all.Found) == "0,1,2,3,4", "day cost, the Guide: with nothing typed every page is listed at once and none is read");
    }

    // Pages of half a millisecond each. However busy the machine is, a slice is over once the pages that fill it are done, and it always holds one.
    private static void DayCostGuideTime()
    {
        const double Page = 0.5;
        int inOne = 0, most = 0, least = int.MaxValue;
        var search = new GuideSearch(page =>
        {
            inOne++;
            long began = Stopwatch.GetTimestamp();
            while (DcSince(began) < Page)
            {
            }
            return true;
        }, page => false);
        search.Begin(24, true);
        while (search.Going)
        {
            inOne = 0;
            WorkSlice slice = WorkSlice.Of(GuideSearch.SliceMs, 1);
            search.Step(ref slice);
            most = Math.Max(most, inOne);
            least = Math.Min(least, inOne);
        }
        Check(GuideSearch.SliceMs > 0.0 && GuideSearch.SliceMs + Page <= SpreadWatch.WantedMs && least >= 1 && most <= (int)Math.Ceiling(GuideSearch.SliceMs / Page),
            "day cost, the Guide: a frame gives the search " + GuideSearch.SliceMs.ToString("0.0") + " ms, so with a last page of half a millisecond it stays within "
            + SpreadWatch.WantedMs.ToString("0") + " (" + most + " such pages in a slice at most, " + least + " at least)");
    }

    // The way the screen reads a page for the search (GuideScreen.Hit): its filled text kept for as long as the facts can live, its small letters beside it.
    private static void DayCostGuideFills()
    {
        var cache = new GuideBodyCache();
        var words = new List<string>();
        int fills = 0, price = 2;
        string Body(int page)
        {
            if (cache.Of(page) == null)
            {
                fills++;
                cache.Set(page, "Page " + page + ". Bread costs $" + price);
            }
            return cache.Of(page);
        }
        var search = new GuideSearch(page => OptionsFind.Matches(words, "a title", cache.Small(page, Body(page)), null), page => false);
        int Find(string typed)
        {
            while (cache.Count < 40)
            {
                cache.Add();
            }
            OptionsFind.Split(typed, words);
            search.Begin(cache.Count, words.Count > 0);
            while (search.Going)
            {
                WorkSlice slice = WorkSlice.Of(0.0, 1);
                search.Step(ref slice);
            }
            return search.Found.Count;
        }
        cache.Keep(1, 10, "Guide");
        bool once = Find("br") == 40 && Find("bre") == 40 && Find("bread $2") == 40 && fills == 40;
        Check(once && ReferenceEquals(cache.Small(3, Body(3)), cache.Small(3, Body(3))), "day cost, the Guide: the first letters fill each page once and make its small letters once, and the"
                                                                                         + " letters typed after them fill none (" + fills + " filled, wanted 40)");
        price = 3;
        bool opened = cache.Keep(2, 10, "Guide") && Find("bread $2") == 0 && Find("bread $3") == 40 && fills == 80;
        price = 4;
        cache.Drop(7);
        bool dropped = Find("$4") == 1 && search.Found[0] == 7 && fills == 81;
        Check(opened && dropped, "day cost, the Guide: after an app was opened the search finds the pages by today's figures and not by the old ones, and so for one page that was dropped ("
                                 + fills + " filled, wanted 81)");
    }

    // The layout only begins a search, and leaves the list before it up where its entries still open the pages they name; the frames after it go on with it, a slice each however often the host asks.
    private static bool DcSearchSpread(string dirty, string ensure, string look, string hit) =>
        dirty.Contains("_dirty |= _ready && Look();") && ensure.Contains("_search.Begin(_topics.Count, _words.Count > 0);") && !ensure.Contains("Hit(") && !ensure.Contains("Step(")
        && !ensure.Contains("Look(") && !ensure.Contains("_shown.Clear()") && InOrder(ensure, "if (!ListHolds())", "_search.Begin(_topics.Count, false);", "ListFound();")
        && hit.Contains("_bodies.Small(index, BodyOf(index))")
        && InOrder(look, "_looked == UnityEngine.Time.frameCount", "_looked = UnityEngine.Time.frameCount;", "WorkSlice.Of(GuideSearch.SliceMs, 1)", "if (!_search.Step(ref slice))", "return false;",
            "ListFound();");

    private static bool DcFactLooked(string fact, string named) =>
        fact.Contains("Named().TryGetValue(name, out Func<string> value)") && !fact.Contains("Features.All") && !fact.Contains("Keys.PrefsId(") && !fact.Contains("Keys.Count")
        && InOrder(named, "_namedOf == features.Count", "return _named;", "named[Keys.PrefsId(action)]", "in features[i].Facts)", "!named.ContainsKey(fact.Key)", "_namedOf = features.Count;");

    private static void DayCostGuideScreen()
    {
        string screen = ModSource(@"Ui\Settings\GuideScreen.cs"), guide = ModSource(@"Meta\Guide.cs");
        string dirty = MethodText(screen, "public bool Dirty"), ensure = MethodText(screen, "private void Ensure()"), look = MethodText(screen, "private bool Look()");
        string hit = MethodText(screen, "private bool Hit(int index)"), fact = MethodText(guide, "private static string Fact(string name)");
        string named = MethodText(guide, "private static Dictionary<string, Func<string>> Named()");
        Check(DcSearchSpread(dirty, ensure, look, hit), "day cost, the Guide: the letter typed is laid out with no page read for it, and the frames after it search a slice each, the list before it up"
                                                        + " until the search is through");
        Check(!DcSearchSpread(dirty, ensure.Replace("_search.Begin(_topics.Count, _words.Count > 0);", "for (int i = 0; i < _topics.Count; i++) { if (Hit(i)) { _shown.Add(i); } }"), look, hit)
              && !DcSearchSpread(dirty, ensure, look.Replace("WorkSlice.Of(GuideSearch.SliceMs, 1)", "WorkSlice.Whole"), hit),
            "day cost, the Guide: a layout that asks every page, or a search that asks them all in one frame, is caught (wrong cases)");
        Check(DcFactLooked(fact, named), "day cost, the Guide: a fact is found by its name in one look-up, a key's name before a feature's and the first feature's before another's, made again when a"
                                         + " feature was added");
        Check(!DcFactLooked(fact.Replace("Named().TryGetValue(name, out Func<string> value)", "Features.All[0].Facts.TryGetValue(name, out Func<string> value)"), named),
            "day cost, the Guide: a fact asked of feature after feature is caught (wrong case)");
    }
}
