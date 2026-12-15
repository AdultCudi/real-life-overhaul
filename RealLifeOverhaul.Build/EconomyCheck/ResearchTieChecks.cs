using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Tech;

// The labs' ties to the neighbouring features (the research design's 4.15): the marks a client rates a product by read what the lab learned (Deploy), the holding company's pooled lab (the
// fifth synergy) and the partnerships' rule that a rival partnered with a firm does not learn from its lab. Each rule is held at its extremes, with the lab off or nothing learned (every
// figure as it was), and in the sources, where it is joined. Run with "--research-ties" alone; it writes the balance the docs table holds.
internal static partial class Program
{
    private static void ResearchTieChecks()
    {
        int before = _run, failedBefore = _failed;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        const bool print = true;   // the balance lines are always written to the log: the docs table is made from them
        TieMarksChecks(print);
        TieRivalMarksChecks();
        TiePoolChecks(print);
        TieCapChecks();
        TiePartnerChecks();
        TieTextChecks();
        TieSourceChecks();
        Console.WriteLine("  Research ties: " + (_run - before) + " checks, " + (_failed - failedBefore) + " failed, " + watch.ElapsedMilliseconds + " ms");
    }

    // ---------------------------------------------------------------- the marks

    private static ResearchEffect TieEdge(int appeal = 0, int outage = 0, int breach = 0) => new ResearchEffect { Appeal = appeal, Outage = outage, Breach = breach };

    private static void TieMarksChecks(bool print)
    {
        // with nothing learned every mark is what it was: the old formula against the new on 400 seeded products and firms, with no edge and with an edge that moves none of the three channels
        var rnd = new Random(4150);
        bool same = true, other = true;
        for (int i = 0; i < 400; i++)
        {
            Product p = DepProduct(id: i + 1, features: rnd.Next(0, 70), tier: rnd.Next(0, 3));
            p.Bugs = rnd.Next(0, 90);
            var crew = new Crew { Security = rnd.Next(0, 1001) };
            int going = rnd.Next(0, 45), price = rnd.Next(300, 1800);
            DeployMarks old = new DeployMarks
            {
                Accuracy = Math.Min(DeployCatalogue.AccuracyMost, SectorRules.FeatureAppeal(p.Features, Math.Max(1, going))), Reliability = SectorRules.Soundness(p.Bugs, FirmsRules.Allowance(p)),
                Security = Math.Max(0, Math.Min(1000, crew.Security)), Price = SectorRules.PriceAppeal(p.Tier, price)
            };
            DeployMarks now = DeployRules.Marks(p, crew, going, price);
            same &= now.Accuracy == old.Accuracy && now.Reliability == old.Reliability && now.Security == old.Security && now.Price == old.Price;
            p.Edge = new ResearchEffect { Pace = -300, Churn = -200, Hosting = -400, Revenue = 150, Tickets = -100, Reach = 50, Deals = 100 };
            DeployMarks moved = DeployRules.Marks(p, crew, going, price);
            other &= moved.Accuracy == old.Accuracy && moved.Reliability == old.Reliability && moved.Security == old.Security && moved.Price == old.Price;
        }
        Check(same, "research ties, marks: with no lab learning every mark is the old figure to the digit (400 seeded products and firms)");
        Check(other, "research ties, marks: a lab that moves only the other channels (pace, churn, hosting, revenue) changes no mark");

        // the three marks, at their edges
        int a164 = DeployRules.AccuracyWith(1000, TieEdge(appeal: 164));
        Check(a164 == 1164 && DeployRules.AccuracyWith(1400, TieEdge(appeal: 164)) == DeployCatalogue.AccuracyMost && DeployRules.AccuracyWith(1500, TieEdge(appeal: 1000)) == DeployCatalogue.AccuracyMost
              && DeployRules.AccuracyWith(0, TieEdge(appeal: 1000)) == 0 && DeployRules.AccuracyWith(777, default(ResearchEffect)) == 777 && DeployRules.AccuracyWith(1600, default(ResearchEffect)) == DeployCatalogue.AccuracyMost,
            "research ties, marks: Accuracy is the features' appeal times one plus the lab's appeal, never past " + DeployCatalogue.AccuracyMost + ", and none of nothing");
        Check(DeployRules.ReliabilityWith(500, TieEdge(outage: -250)) == 562 && DeployRules.ReliabilityWith(500, TieEdge(outage: -2000)) == 562 && DeployRules.ReliabilityWith(500, default(ResearchEffect)) == 500
              && DeployRules.ReliabilityWith(500, TieEdge(outage: 300)) == 500 && DeployRules.ReliabilityWith(500, TieEdge(outage: -3)) == 500 && DeployRules.ReliabilityWith(500, TieEdge(outage: -4)) == 501
              && DeployRules.ReliabilityWith(1000, TieEdge(outage: -250)) == 1000 && DeployRules.ReliabilityWith(980, TieEdge(outage: -250)) == 1000 && DeployRules.ReliabilityWith(1, TieEdge(outage: -100)) == 26,
            "research ties, marks: Reliability gains a quarter of the outage cut, at most " + DeployCatalogue.EdgeReliabilityMost + ", never from a rise, never past 1000");
        Check(DeployRules.SecurityWith(600, TieEdge(breach: -325)) == 730 && DeployRules.SecurityWith(600, TieEdge(breach: -1000)) == 730 && DeployRules.SecurityWith(600, default(ResearchEffect)) == 600
              && DeployRules.SecurityWith(600, TieEdge(breach: 200)) == 600 && DeployRules.SecurityWith(1000, TieEdge(breach: -325)) == 1000 && DeployRules.SecurityWith(0, TieEdge(breach: -325)) == 325
              && DeployRules.SecurityWith(0, TieEdge(breach: -100)) == 100,
            "research ties, marks: Security closes the breach cut of the gap to 1000, at most " + DeployCatalogue.EdgeSecurityMost + " thousandths of it, never from a rise, nothing past 1000");
        // monotone: more learning never lowers a mark
        bool monotone = true;
        for (int cut = 0; cut >= -400; cut -= 7)
        {
            for (int s = 0; s <= 1000; s += 83)
            {
                monotone &= DeployRules.ReliabilityWith(s, TieEdge(outage: cut - 7)) >= DeployRules.ReliabilityWith(s, TieEdge(outage: cut))
                            && DeployRules.SecurityWith(s, TieEdge(breach: cut - 7)) >= DeployRules.SecurityWith(s, TieEdge(breach: cut))
                            && DeployRules.AccuracyWith(s, TieEdge(appeal: -cut + 7)) >= DeployRules.AccuracyWith(s, TieEdge(appeal: -cut));
            }
        }
        Check(monotone, "research ties, marks: more learned never lowers a mark");

        // a real lab: the whole of each tree, on a product of its kind
        ProductKind[] kinds = { ProductKind.Saas, ProductKind.App, ProductKind.Licence, ProductKind.Model };
        bool real = true, any = false;
        string figures = string.Empty;
        for (int k = 0; k < kinds.Length; k++)
        {
            int tree = ResearchCatalogue.TreeOf(kinds[k]);
            LabFirm lab = ResearchTreeDone(tree);
            ResearchEffect edge = ResearchRules.EffectOf(lab, tree);
            Product plain = DepProduct(kind: kinds[k], features: 12), learned = DepProduct(kind: kinds[k], features: 12);
            plain.Bugs = learned.Bugs = 12;
            learned.Edge = edge;
            var crew = new Crew { Security = 600 };
            DeployMarks a = DeployRules.Marks(plain, crew, 12, 1000), b = DeployRules.Marks(learned, crew, 12, 1000);
            int accuracy = b.Accuracy - a.Accuracy, reliability = b.Reliability - a.Reliability, security = b.Security - a.Security;
            real &= accuracy >= 0 && reliability >= 0 && reliability <= DeployCatalogue.EdgeReliabilityMost && security >= 0 && security <= (1000 - 600) * DeployCatalogue.EdgeSecurityMost / 1000 && b.Price == a.Price
                    && b.Accuracy == Math.Min(DeployCatalogue.AccuracyMost, (int)ResearchEffect.Scale((long)SectorRules.FeatureAppeal(12, 12), edge.Appeal));
            any |= edge.Any;
            figures += "tree " + tree + ": appeal " + edge.Appeal + ", outage " + edge.Outage + ", breach " + edge.Breach + " gives accuracy +" + accuracy + ", reliability +" + reliability + ", security +" + security + "; ";
        }
        Check(real && any, "research ties, marks: a whole tree lifts the marks of a product of its kind, within the caps and never the price (" + figures + ")");
        if (print)
        {
            Console.WriteLine("  research ties, balance of the marks: " + figures);
        }
        // a lab with nothing learned gives the default effect, so the marks are the old ones
        ResearchEffect none = ResearchRules.EffectOf(ResearchLab(0), ResearchCatalogue.TreeOf(ProductKind.Saas));
        Product bare = DepProduct(features: 12);
        bare.Edge = none;
        DeployMarks bareMarks = DeployRules.Marks(bare, new Crew { Security = 640 }, 12, 1000), oldMarks = DeployRules.Marks(DepProduct(features: 12), new Crew { Security = 640 }, 12, 1000);
        Check(!none.Any && bareMarks.Accuracy == oldMarks.Accuracy && bareMarks.Reliability == oldMarks.Reliability && bareMarks.Security == oldMarks.Security,
            "research ties, marks: a lab that has learned nothing leaves every mark as it was");
        // the offer line reads the marks: a lifted Accuracy meets more of a brief's need
        DeployBrief brief = DeployCatalogue.Briefs[0];
        int need = Math.Max(10, brief.Need[(int)DeployMark.Accuracy]);
        int shy = Math.Max(1, need * DeployCatalogue.OfferFitLeast / 1000 - 4);
        Check(DeployRules.FitOf(DeployRules.AccuracyWith(shy, TieEdge(appeal: 164)), need) > DeployRules.FitOf(shy, need),
            "research ties, marks: a lifted Accuracy meets more of a brief's need, so what the lab learned is what clients buy");
    }

    private static void TieRivalMarksChecks()
    {
        SectorFile f = SectorFresh(41);
        bool neutral = true, inside = true, noBreach = true, grew = false;
        foreach (RivalProduct r in f.Rivals)
        {
            r.Edge = default(ResearchEffect);
            DeployMarks plain = DeployRules.RivalMarks(r, f);
            r.Lab = 4000000000L;   // a rival's lab long past its plan: the most a rival's research gives
            r.Edge = ResearchRules.RivalEdge(r);
            DeployMarks learned = DeployRules.RivalMarks(r, f);
            noBreach &= r.Edge.Breach == 0 && learned.Security == plain.Security;
            inside &= learned.Accuracy >= plain.Accuracy && learned.Reliability >= plain.Reliability && learned.Reliability - plain.Reliability <= DeployCatalogue.EdgeReliabilityMost && learned.Price == plain.Price
                      && learned.Accuracy <= DeployCatalogue.AccuracyMost;
            grew |= learned.Accuracy > plain.Accuracy || learned.Reliability > plain.Reliability;
            r.Lab = 0;
            r.Edge = default(ResearchEffect);
            DeployMarks again = DeployRules.RivalMarks(r, f);
            neutral &= again.Accuracy == plain.Accuracy && again.Reliability == plain.Reliability && again.Security == plain.Security && again.Price == plain.Price;
        }
        Check(f.Rivals.Count > 10 && neutral, "research ties, rivals: a rival product whose lab has learned nothing has the marks it had (" + f.Rivals.Count + " products)");
        Check(inside && noBreach && grew, "research ties, rivals: a rival's lab lifts its Accuracy and Reliability within the caps and never its Security (a rival has no breach channel)");
        // the same rule as the player's: a product's marks are one function of its numbers and its edge
        var asProduct = new Product { Id = 1, Place = "x~1", Kind = (int)ProductKind.Saas, Segment = 1, Stage = 1, Features = 20, Bugs = 5, Tier = 1, Edge = TieEdge(appeal: 80, outage: -120) };
        DeployMarks viaPlayer = DeployRules.Marks(asProduct, new Crew { Security = 500 }, 18, 1000);
        Check(viaPlayer.Accuracy == DeployRules.AccuracyWith(SectorRules.FeatureAppeal(20, 18), asProduct.Edge) && viaPlayer.Reliability == DeployRules.ReliabilityWith(SectorRules.Soundness(5, FirmsRules.Allowance(asProduct)), asProduct.Edge),
            "research ties, rivals: one rule makes a product's marks, the player's and a rival's");
    }

    // ---------------------------------------------------------------- the pooled lab

    private static HoldingFile TieGroup(int subs, bool pool = true, int day = 100)
    {
        var f = new HoldingFile { Seed = 9 };
        for (int i = 0; i < subs; i++)
        {
            HoldingRules.Register(f, "Lab~" + (i + 1), "Lab " + (i + 1), 2, day, 50000, HowCame.Own, pool);
        }
        HoldingRules.Seat(f, "Main~1", day);
        return f;
    }

    private static void TiePoolChecks(bool print)
    {
        const int day = 120;
        HoldingFile two = TieGroup(2);
        int capture = HoldingRules.Capture(two, day);
        long give = HoldingRules.LabGiveMilli(two, "Lab~1", day, 10000, 10000);
        Check(capture == 1000 && give == 1000 && HoldingRules.LabPoolMille(two, "Lab~1", day, 10000, 10000, long.MaxValue / 8, 1000) == 100,
            "research ties, pool: two linked labs of equal income give each other a tenth of it (100 thousandths of the firm's own)");
        // none: no other lab, no lab of its own, no group, nothing seated, nothing negative
        var unseated = new HoldingFile { Seed = 9 };
        HoldingRules.Register(unseated, "Lab~1", "Lab 1", 2, 100, 50000, HowCame.Own, true);
        HoldingRules.Register(unseated, "Lab~2", "Lab 2", 2, 100, 50000, HowCame.Own, true);
        Check(HoldingRules.LabGiveMilli(two, "Lab~1", day, 10000, 0) == 0 && HoldingRules.LabGiveMilli(two, "Lab~1", day, 0, 10000) == 0 && HoldingRules.LabGiveMilli(null, "Lab~1", day, 10000, 10000) == 0
              && HoldingRules.LabGiveMilli(unseated, "Lab~1", day, 10000, 10000) == 0 && HoldingRules.LabGiveMilli(two, "Lab~1", day, -5, 10000) == 0 && HoldingRules.LabGiveMilli(two, "Lab~1", day, 10000, -5) == 0
              && HoldingRules.LabGiveMilli(two, "Nowhere~9", day, 10000, 10000) == 0 && HoldingRules.LabPoolMille(two, "Lab~1", day, 10000, 0, 1000000, 1000) == 0,
            "research ties, pool: no other lab, no lab of its own, no group, an unseated group, a business that is not in the group, or a negative income give nothing");
        // the most: forty linked labs, and the largest real group of twenty-four
        long forty = HoldingRules.LabGiveMilli(two, "Lab~1", day, 10000, 39L * 10000);
        HoldingFile many = TieGroup(HoldingCatalogue.SubsMost);
        long others = 23L * 10000;
        long manyGive = HoldingRules.LabGiveMilli(many, "Lab~1", day, 10000, others);
        Check(forty == 5000 && HoldingRules.LabPoolMille(two, "Lab~1", day, 10000, 39L * 10000, long.MaxValue / 8, 1000) == HoldingCatalogue.LabPoolMost
              && manyGive <= 10000 * HoldingCatalogue.LabPoolMost / 1000 && HoldingRules.LabPoolMille(many, "Lab~1", day, 10000, others, long.MaxValue / 8, 1000) <= HoldingCatalogue.LabPoolMost,
            "research ties, pool: forty linked labs give at most half of a firm's own points, and the twenty-four of the largest group no more");
        // capture at its least and its most
        HoldingFile low = TieGroup(HoldingCatalogue.SubsMost);
        low.Strained = true;
        low.Course = Course.Trim;
        low.CourseUntil = 100000;
        low.Concerns[0].ClashUntil = 100000;
        low.Concerns[0].ClashDistance = 2;
        HoldingFile high = TieGroup(2);
        high.Course = Course.Integrate;
        high.CourseUntil = 100000;
        int least = HoldingRules.Capture(low, day), most = HoldingRules.Capture(high, day);
        long lowGive = HoldingRules.LabGiveMilli(low, "Lab~1", day, 100000, 20000), highGive = HoldingRules.LabGiveMilli(high, "Lab~1", day, 100000, 20000), midGive = HoldingRules.LabGiveMilli(two, "Lab~1", day, 100000, 20000);
        Check(least == HoldingCatalogue.CaptureLeast && most > 1000 && most <= HoldingCatalogue.CaptureMost && lowGive == 20000L * 100 / 1000 * least / 1000 && highGive == 20000L * 100 / 1000 * most / 1000
              && lowGive < midGive && midGive < highGive,
            "research ties, pool: capture binds the gift (least " + least + ", most " + most + ": " + lowGive + " < " + midGive + " < " + highGive + " thousandths)");
        // a strained group captures a tenth less
        HoldingFile strain = TieGroup(2);
        strain.Strained = true;
        Check(HoldingRules.LabGiveMilli(strain, "Lab~1", day, 100000, 20000) == 20000L * 100 / 1000 * (1000 - HoldingCatalogue.StrainCapture) / 1000 && HoldingRules.LabGiveMilli(strain, "Lab~1", day, 100000, 20000) < midGive,
            "research ties, pool: a strained group gives a tenth less");
        // pool out: a business out of the pool and not in a merged company is not linked, so it gives and takes nothing; back in, it does
        HoldingFile gone = TieGroup(3);
        gone.Sub("Lab~1").InPool = false;
        bool outGives = HoldingRules.LabGiveMilli(gone, "Lab~1", day, 10000, 10000) == 0, othersLinked = HoldingRules.Linked(gone, "Lab~2", "Lab~3") && !HoldingRules.Linked(gone, "Lab~2", "Lab~1");
        gone.Sub("Lab~1").InPool = true;
        Check(outGives && othersLinked && HoldingRules.LabGiveMilli(gone, "Lab~1", day, 10000, 10000) > 0, "research ties, pool: a lab out of the pool is linked to none and gets nothing, back in it is");
        // a merged company's labs are linked whether in the pool or not
        HoldingFile merged = TieGroup(2, pool: false);
        int a = merged.Concerns[0].Id, b = merged.Concerns[1].Id;
        long noLink = HoldingRules.LabGiveMilli(merged, "Lab~1", day, 10000, 10000);
        HoldingRules.Merge(merged, a, b, day, false, 10);
        Check(noLink == 0 && HoldingRules.LabGiveMilli(merged, "Lab~1", day, 10000, 10000) > 0, "research ties, pool: two labs of one merged company share research whether or not they are in the pool");
        // determinism and the order of the labs: the same asks, whichever lab is asked first
        long[] incomes = { 8000, 12000, 30000, 5000 };
        HoldingFile four = TieGroup(4);
        int[] forward = new int[4], backward = new int[4];
        for (int i = 0; i < 4; i++)
        {
            forward[i] = HoldingRules.LabPoolMille(four, "Lab~" + (i + 1), day, incomes[i], SumOthers(incomes, i), 1000000, 1000);
        }
        for (int i = 3; i >= 0; i--)
        {
            backward[i] = HoldingRules.LabPoolMille(four, "Lab~" + (i + 1), day, incomes[i], SumOthers(incomes, i), 1000000, 1000);
        }
        Check(forward[0] == backward[0] && forward[1] == backward[1] && forward[2] == backward[2] && forward[3] == backward[3] && forward[3] > forward[2] && forward[0] > 0,
            "research ties, pool: the gift is a function of yesterday's incomes alone, so the order the labs are asked in changes nothing (the smaller lab gets the larger share)");
        // the cap's room is shared by all the linked labs together: with a room under their joint give each lab is cut by the same share, asked in either order and asked twice
        long allValue = 0, allGive = 0;
        for (int i = 0; i < 4; i++)
        {
            long g = HoldingRules.LabGiveMilli(four, "Lab~" + (i + 1), day, incomes[i], SumOthers(incomes, i));
            allGive += g;
            allValue += HoldingRules.LabValue(g, 1000);
        }
        long shareRoom = allValue / 2;
        int[] cutUp = new int[4], cutDown = new int[4];
        for (int i = 0; i < 4; i++)
        {
            cutUp[i] = HoldingRules.LabPoolMille(four, "Lab~" + (i + 1), day, incomes[i], SumOthers(incomes, i), shareRoom, 1000, allValue);
        }
        for (int i = 3; i >= 0; i--)
        {
            cutDown[i] = HoldingRules.LabPoolMille(four, "Lab~" + (i + 1), day, incomes[i], SumOthers(incomes, i), shareRoom, 1000, allValue);
        }
        bool same = true, shared = true, allGetSome = true;
        long givenValue = 0;
        for (int i = 0; i < 4; i++)
        {
            long g = HoldingRules.LabGiveMilli(four, "Lab~" + (i + 1), day, incomes[i], SumOthers(incomes, i));
            same &= cutUp[i] == cutDown[i];
            allGetSome &= cutUp[i] > 0;
            shared &= Math.Abs(cutUp[i] * incomes[i] / 1000 - g / 2) <= incomes[i] / 1000 + 2;
            givenValue += HoldingRules.LabValue(incomes[i] * cutUp[i] / 1000, 1000);
        }
        Check(same && shared && allGetSome && givenValue <= shareRoom && allGive > 0,
            "research ties, pool: a room under the labs' joint give is shared by the same share among all of them, in any order and at any ask, so no lab is starved by the list's order");
        // the lab's own side: the day's points are its own and the pool's share, and the share is never more than half
        long baseMilli = ResearchRules.IncomeMilli(4, 1500, 0, 1000, 1000, 0);
        int asked = HoldingRules.LabPoolMille(two, "Lab~1", day, baseMilli, baseMilli, long.MaxValue / 8, 1000);   // a tenth, less what a whole number of thousandths drops
        long pooled = ResearchRules.IncomeMilli(4, 1500, 0, 1000, 1000, asked);
        long most5 = ResearchRules.IncomeMilli(4, 1500, 0, 1000, 1000, 5000);
        Check(asked >= 99 && asked <= 100 && pooled == baseMilli + baseMilli * asked / 1000 && most5 == baseMilli + baseMilli * HoldingCatalogue.LabPoolMost / 1000 && HoldingCatalogue.LabPoolMost == ResearchCatalogue.PoolMost,
            "research ties, pool: a lab's day is its own points plus the share the group gives, and the share is held to half whatever is asked");
        // thirty days of three labs: with the pool they earn more together, never more than half over
        long[] own = { 12000, 7000, 21000 };
        long withPool = 0, without = 0;
        HoldingFile three = TieGroup(3);
        for (int d = 0; d < 30; d++)
        {
            for (int i = 0; i < 3; i++)
            {
                int mille = HoldingRules.LabPoolMille(three, "Lab~" + (i + 1), day + d, own[i], SumOthers(own, i), 100000000, 1000);
                withPool += own[i] + own[i] * mille / 1000;
                without += own[i];
            }
        }
        Check(withPool > without && withPool <= without * (1000 + HoldingCatalogue.LabPoolMost) / 1000, "research ties, pool: thirty days of three labs earn more together, by no more than half (" + withPool + " against " + without + " thousandths)");
        if (print)
        {
            Console.WriteLine("  research ties, balance of the pooled lab: two equal labs +" + give * 100 / 10000 + "% each; the most +" + HoldingCatalogue.LabPoolMost / 10 + "% of a firm's own; three labs over thirty days "
                              + (withPool - without) * 1000 / without / 10.0 + "% more");
        }
    }

    private static long SumOthers(long[] incomes, int except)
    {
        long sum = 0;
        for (int j = 0; j < incomes.Length; j++)
        {
            sum += j != except ? incomes[j] : 0;
        }
        return sum;
    }

    // The cap: the pooled lab counts at the wage its points stand for into the six per cent of the linked businesses' takings.
    private static void TieCapChecks()
    {
        const int day = 120;
        // the points' wage value: a point is 31.25 of wages at the start's prices, more with prices
        Check(HoldingRules.LabValue(1000, 1000) == 31 && HoldingRules.LabValue(32000, 1000) == 1000 && HoldingRules.LabValue(1000, 2000) == 62 && HoldingRules.LabValue(0, 1000) == 0 && HoldingRules.LabValue(-5, 1000) == 0
              && HoldingRules.LabValue(1000, 1) == HoldingRules.LabValue(1000, PriceRules.Least) && HoldingRules.LabValue(1000, 999999) == HoldingRules.LabValue(1000, PriceRules.Most)
              && HoldingCatalogue.LabPointCents == StudioCatalogue.PointCents,
            "research ties, cap: a research point counts at the wage of a work point (" + HoldingCatalogue.LabPointCents + " cents at the start's prices), by the price level, and the two figures are one");
        // the room: six per cent of the takings less what the others saved and the labs have been given
        Check(HoldingRules.CapRoom(10000, 0, 0) == 600 && HoldingRules.CapRoom(10000, 200, 100) == 300 && HoldingRules.CapRoom(10000, 700, 0) == 0 && HoldingRules.CapRoom(0, 0, 0) == 0 && HoldingRules.CapRoom(-10, 0, 0) == 0,
            "research ties, cap: what a day's synergies may still add is six per cent of the linked takings less what is already counted, and never under nothing");
        // the lab's gift is cut to the room: its value never passes it, at any room and any price level, and a room of nothing gives nothing
        HoldingFile two = TieGroup(2);
        bool inside = true, monotone = true, binds = false;
        int previous = 0;
        for (long room = 0; room <= 3000; room += 37)
        {
            for (int level = 500; level <= 4000; level += 700)
            {
                int mille = HoldingRules.LabPoolMille(two, "Lab~1", day, 40000, 40000, room, level);
                inside &= HoldingRules.LabValue(40000L * mille / 1000, level) <= room;
                binds |= mille > 0 && mille < 100;
            }
            int atStart = HoldingRules.LabPoolMille(two, "Lab~1", day, 40000, 40000, room, 1000);
            monotone &= atStart >= previous;
            previous = atStart;
        }
        Check(inside && monotone && binds && HoldingRules.LabPoolMille(two, "Lab~1", day, 40000, 40000, 0, 1000) == 0 && HoldingRules.LabPoolMille(two, "Lab~1", day, 40000, 40000, -50, 1000) == 0,
            "research ties, cap: the gift is cut to the room the cap has left (at every room and price level), more room never gives less, none gives nothing");
        // the group's day: over 80 seeded groups with labs the synergies never pass six per cent of the linked takings, and the lab adds to them where there is room
        bool capped = true, added = false;
        for (int seed = 1; seed <= 80; seed++)
        {
            var rnd = new Random(seed * 4157);
            int n = 2 + rnd.Next(11);
            HoldingFile f = TieGroup(n);
            var withLab = new SynergyProfile[n];
            var noLab = new SynergyProfile[n];
            long linkedTakings = 0;
            for (int i = 0; i < n; i++)
            {
                long takings = 500 + rnd.Next(30000);
                long own = rnd.Next(4) == 0 ? 0 : 1000 + rnd.Next(60000);
                long others = rnd.Next(5) == 0 ? 0 : rnd.Next(400000);
                noLab[i] = new SynergyProfile { Place = "Lab~" + (i + 1), Takings = takings, Hosting = rnd.Next(4000), Supply = rnd.Next(8000), Premiums = rnd.Next(500), CampaignPercent = rnd.Next(4) == 0 ? 5 + rnd.Next(30) : 0 };
                withLab[i] = noLab[i];
                withLab[i].LabOwn = own;
                withLab[i].LabOthers = others;
                linkedTakings += HoldingRules.HasLink(f, "Lab~" + (i + 1)) ? takings : 0;
            }
            long a = HoldingRules.Benefit(f, noLab, n, day), b = HoldingRules.Benefit(f, withLab, n, day), c = HoldingRules.Benefit(f, withLab, n, day, 3000);
            long cap = linkedTakings * HoldingCatalogue.SynergyCapBp / 10000;
            capped &= a <= cap && b <= cap && c <= cap && b >= a && c >= b;
            added |= b > a;
        }
        Check(capped && added, "research ties, cap: with labs counted in, a day's synergies never pass six per cent of the linked businesses' takings, and a lab adds to them while there is room");
        // with takings so small that the cap binds, the labs cannot lift a group's benefit past it
        var tiny = new SynergyProfile[2];
        for (int i = 0; i < 2; i++)
        {
            tiny[i] = new SynergyProfile { Place = "Lab~" + (i + 1), Takings = 100, LabOwn = 50000, LabOthers = 50000 };
        }
        Check(HoldingRules.Benefit(two, tiny, 2, day) == 2 * 100 * HoldingCatalogue.SynergyCapBp / 10000, "research ties, cap: labs worth more than the cap leave exactly the cap");
        // the group does not act: no capture, no gift
        var none = new HoldingFile { Seed = 3 };
        Check(HoldingRules.LabGiveMilli(none, "Lab~1", day, 10000, 10000) == 0 && HoldingRules.Benefit(none, tiny, 2, day) == 0, "research ties, cap: with no group the labs get nothing and the benefit is none");
    }

    // ---------------------------------------------------------------- the partners

    private static void TiePartnerChecks()
    {
        var file = new PartnerFile { Seed = 5 };
        file.Deals.Add(new Partnership { Id = 1, Place = "Lab~1", ProductId = 11, Kind = PartnerKind.Company, Who = 3, Start = 10, End = 400 });
        file.Deals.Add(new Partnership { Id = 2, Place = "Lab~2", ProductId = 12, Kind = PartnerKind.Startup, Who = 77, Start = 10, End = 400 });
        Check(PartnerRules.PartneredWith(file, "Lab~1", 3, 0) && PartnerRules.PartneredWith(file, "Lab~2", -1, 77) && !PartnerRules.PartneredWith(file, "Lab~2", 3, 0) && !PartnerRules.PartneredWith(file, "Lab~1", -1, 77)
              && !PartnerRules.PartneredWith(file, "Lab~1", 4, 0) && !PartnerRules.PartneredWith(file, "Lab~3", 3, 0) && !PartnerRules.PartneredWith(file, "Lab~1", -1, 0) && !PartnerRules.PartneredWith(file, "Lab~1", -1, 3),
            "research ties, partners: a rival is its firm's partner only while a deal of that firm runs with its company or startup, and a startup's id is never a company's index");
        file.Deals.RemoveAt(0);
        Check(!PartnerRules.PartneredWith(file, "Lab~1", 3, 0) && !PartnerRules.PartneredWith(null, "Lab~1", 3, 0) && !PartnerRules.PartneredWith(file, null, 3, 0) && !PartnerRules.PartneredWith(file, string.Empty, 3, 0)
              && !PartnerRules.PartneredWith(new PartnerFile(), "Lab~1", 3, 0),
            "research ties, partners: a deal that ended (or none, or no file, or no place) makes no rival a partner");
        // one firm, two deals: the rival of either does not learn from it, the others do
        file.Deals.Add(new Partnership { Id = 3, Place = "Lab~2", ProductId = 13, Kind = PartnerKind.Company, Who = 5, Start = 10, End = 400 });
        Check(PartnerRules.PartneredWith(file, "Lab~2", 5, 0) && PartnerRules.PartneredWith(file, "Lab~2", -1, 77) && !PartnerRules.PartneredWith(file, "Lab~2", 6, 0),
            "research ties, partners: a firm with two deals shuts out the two partners and no other");
    }

    // ---------------------------------------------------------------- the words

    private static void TieTextChecks()
    {
        HoldingWords say = (key, pairs) => key + "|" + string.Join(",", pairs);
        var on = new HoldingSynergyFacts { Kind = 4, Active = true, Count = 2, Param = 100, Last = 12400, Total = 987600 };
        var off = new HoldingSynergyFacts { Kind = 4, Active = false };
        string now = HoldingView.SynergyNow(on, say), saved = HoldingView.SynergySaved(on, say, m => m.ToString());
        Check(HoldingView.SynergyKeys.Length == HoldingCatalogue.Synergies && HoldingView.SynergyKeys[4] == "reallife_hold_syn_lab" && now.StartsWith("reallife_hold_syn_lab_now|", StringComparison.Ordinal)
              && now.Contains("10") && now.Contains("50") && HoldingView.SynergyNow(off, say) == "reallife_hold_syn_lab_none|" && saved.Contains("12.4") && saved.Contains("987.6")
              && HoldingView.Points(0) == "0.0" && HoldingView.Points(-9) == "0.0" && HoldingView.Points(99) == "0.0" && HoldingView.Points(100) == "0.1",
            "research ties, words: the Synergies tab names five synergies, says what the pooled lab does now and gives in points to a tenth");
        string en = ModSource(@"..\Locales\en.json");
        bool keys = true;
        foreach (string key in new[] { "reallife_hold_syn_lab", "reallife_hold_syn_lab_now", "reallife_hold_syn_lab_none", "reallife_hold_syn_lab_saved", "reallife_hold_test_lab", "reallife_hold_test_lab_done", "reallife_hold_test_no_labs" })
        {
            keys &= en.Contains("\"" + key + "\": \"");
        }
        Check(keys, "research ties, words: every text of the pooled lab is in the English file");
        string holdGuide = ModSource(@"Economy\Holding\HoldingGuide.cs"), depGuide = ModSource(@"Tech\Deploy\DeployGuide.cs"), resGuide = ModSource(@"Tech\Research\ResearchGuide.cs");
        Check(en.Contains("{hold_lab_give}") && en.Contains("{hold_lab_most}") && en.Contains("{dep_edge_reliability}") && en.Contains("{dep_edge_security}") && en.Contains("{research_pool_most}")
              && holdGuide.Contains("\"hold_lab_give\"") && holdGuide.Contains("\"hold_lab_most\"") && depGuide.Contains("\"dep_edge_reliability\"") && depGuide.Contains("\"dep_edge_security\"") && resGuide.Contains("\"research_pool_most\""),
            "research ties, words: the three guide pages say the ties and every figure they print is a fact of its page");
        Check(en.Contains("never past {dep_accuracy_most} out of 10") && depGuide.Contains("\"dep_accuracy_most\"") && depGuide.Contains("DeployCatalogue.AccuracyMost") && DeployViews.Ten(DeployCatalogue.AccuracyMost) == "15.0"
              && en.Contains("A game studio does while <b>Game studio</b> is on in the options") && en.Contains("A game studio's lab needs the Game studio option on.") && en.Contains("(<b>Competitors</b> in the game's own frame)") && en.Contains("Children are not drawn in detail."),
            "research ties, words: the guide says the Accuracy mark may read above 10, that a game studio's lab needs its option, that the Rivals page is Competitors in the game's own frame and that children are not drawn in detail");
    }

    // ---------------------------------------------------------------- the sources

    private static void TieSourceChecks()
    {
        string rules = ModSource(@"Tech\Deploy\DeployRules.cs"), rivals = ModSource(@"Tech\Deploy\DeployRules.Rivals.cs"), director = ModSource(@"Tech\TechDirector.Research.cs");
        Check(rules.Contains("AccuracyWith(SectorRules.FeatureAppeal(p.Features, Math.Max(1, goingFeatures)), p.Edge)") && rules.Contains("ReliabilityWith(SectorRules.Soundness(p.Bugs, FirmsRules.Allowance(p)), p.Edge)")
              && rules.Contains("SecurityWith(Clamp(crew.Security, 0, 1000), p.Edge)") && rivals.Contains("AccuracyWith(SectorRules.FeatureAppeal(r.Features, Math.Max(1, going)), r.Edge)")
              && rivals.Contains("ReliabilityWith(SectorRules.Soundness(r.Bugs") && rivals.Contains("SecurityWith(r.Startups"),
            "research ties, sources: the player's marks and the rivals' both read the product's Edge, in the one rule");
        string wiring = ModSource(@"Wiring\Wiring.HoldingLab.cs"), links = ModSource(@"Wiring\Wiring.HoldingLinks.cs"), partner = ModSource(@"Wiring\Wiring.PartnerLinks.cs");
        Check(wiring.Contains("HoldingBridges.LabIncome = LabIncome;") && wiring.Contains("TechBridges.LabPool = LabPool;") && wiring.Contains("TechBridges.LabPoolGave = LabGave;")
              && Regex.Matches(wiring, @"catch \(Exception e\)\s*\{\s*Fault\(""HoldingLinks\.").Count == 3 && links.Contains("ConnectLab();") && links.Contains("DisconnectLab();")
              && ModSource(@"Economy\Holding\HoldingBridges.cs").Contains("LabIncome = null;"),
            "research ties, sources: the pooled lab is joined in the wiring, each call behind a try and a fault line, and let go with the group");
        Check(partner.Contains("TechBridges.ResearchPartnered = Partnered;") && partner.Contains("TechBridges.ResearchPartnered = null;") && partner.Contains("Fault(\"PartnerLinks.Partnered\", e)")
              && ModSource(@"Tech\TechBridges.cs").Contains("public static Func<RivalProduct, string, bool> ResearchPartnered;") && ModSource(@"Tech\TechBridges.cs").Contains("ResearchPartnered = null;"),
            "research ties, sources: the partnerships answer who a rival's partner is through one bridge, set and let go with the partnerships");
        string ties = ModSource(@"Tech\TechDirector.ResearchTies.cs"), hold = ModSource(@"Economy\Holding\HoldingDirector.Lab.cs");
        bool quiet = !Regex.IsMatch(ties + hold + wiring, @"\b(Update|LateUpdate|FixedUpdate|StartCoroutine|InvokeRepeating|MonoBehaviour)\b") && ties.Contains("COST:") && hold.Contains("COST:") && wiring.Contains("nothing per frame");
        Check(quiet && director.Contains("ResearchTies(firm, lab, today, day);") && director.IndexOf("ResearchTies(firm, lab, today, day);", StringComparison.Ordinal) > director.IndexOf("ResearchRules.Earn(", StringComparison.Ordinal),
            "research ties, sources: nothing of the ties runs in a frame, each part says its cost, and a lab's day tells the group what it earned after the points are made");
        string merge = ModSource(@"Economy\Holding\HoldingDirector.Merge.cs");
        Check(hold.Contains("ActsFor(d)") && hold.Contains("Prices.Level") && hold.Contains("HoldingRules.CapRoom(") && hold.Contains("HoldingBridges.LabIncome") && merge.Contains("f.Synergies.Add(LabSynergy(g, day, share));")
              && merge.Contains("kind < HoldingCatalogue.Synergies"),
            "research ties, sources: the group gives a lab points only while it acts (the option, a shared game), at the price level, inside the cap, and the tab's fifth row is built from them");
        Check(ModSource(@"Core\RealLifeOverhaulMod.cs").Contains("reallife_hold_test_lab") && ModSource(@"Ui\UiScreens.Ventures.cs").Contains("\"reallife_hold_syn_lab_saved\"") && ties.Contains("_labBaseNow.Clear();"),
            "research ties, sources: the pooled lab has its test entry, its keys on the kit's page, and a day's incomes are let go each day");
        // the lab itself knows nothing of the holding or the partnerships: only the one number it is handed
        string pointsRules = ModSource(@"Tech\Research\ResearchRules.Points.cs") + ModSource(@"Tech\Research\ResearchRules.cs");
        Check(!pointsRules.Contains("Holding") && !pointsRules.Contains("Partner"), "research ties, sources: the research rules know nothing of the holding or the partnerships, only the one number they are handed");
    }
}
