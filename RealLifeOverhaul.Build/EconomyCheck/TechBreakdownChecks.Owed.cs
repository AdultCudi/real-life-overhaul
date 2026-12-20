using System;
using RealLifeOverhaul.Tech;
using GamePart = RealLifeOverhaul.Tech.Part;

// What stands between today's points and a product's next release beside the firm's own people: the work an AI model's re-launch still owes, paid before any feature, and the points a partner
// puts in. A plan's days are the days the firms' build takes with both, the rule run day by day. Run by --techbreakdown52.
internal static partial class Program
{
    private const int Owed52Features = 60;   // a generation of some size: its next feature takes days at every pace tried

    private static Crew Owed52Crew(int engineering = 320, int product = 24) => new Crew { Engineering = engineering, Product = product, Design = 16, Testing = 40, Faults = 150, SeniorShare = 1000 };

    // The days the firms' build takes to a model's next feature, with so much still owed for its re-launch.
    private static int Owed52Run(int focus, int points, int owe, Crew c)
    {
        var firm = new Firm { Place = "p", Focus = focus };
        Product p = Owed52Model(owe);
        for (int day = 1; day < 9000; day++)
        {
            FirmsRules.Build(firm, p, c, points, 100000, SectorCatalogue.FeaturesMost, SectorRules.ProductBoost(c), focus);
            if (p.Features > Owed52Features)
            {
                return day;
            }
        }
        return -1;
    }

    private static Product Owed52Model(int owe)
    {
        Product p = FirmsRules.NewProduct(new FirmsFile { Seed = 3 }, "p", ProductKind.Model, Segment.Business, 0, "Model");
        p.Stage = 1;
        p.Features = Owed52Features;
        p.Compute = long.MaxValue / 4;   // trained long since: only the work is waited for
        p.Owe = owe;
        return p;
    }

    private static PlanInput Owed52Input(int focus, long own, int owe, int wanted = 0, PartnerHand partner = default(PartnerHand)) => new PlanInput
    {
        Kind = ProductKind.Model, Living = true, Focus = focus, Crew = Owed52Crew(), People = new[] { 40, 2, 3, 5 }, Wanted = wanted, Left = PlanRules.PointsLeft(Owed52Model(owe)),
        Now = own, Partner = partner, Owe = owe
    };

    private static void TechPlanOwed52()
    {
        int cost = FirmsRules.FeatureCost(Owed52Features), tried = 0, shortest = int.MaxValue;
        bool every = true, wanted = true, gone = true;
        foreach (int owe in new[] { 0, cost * 60 / 1000, cost * 600 / 1000, cost * 2 })
        {
            foreach (int points in new[] { 9, 31, 97 })
            {
                for (int f = 0; f < (int)Focus.Count; f++)
                {
                    PlanResult r = PlanRules.Build(Owed52Input(f, points, owe, 800));
                    int run = Owed52Run(f, points, owe, Owed52Crew());
                    every &= run > 0 && r.DaysNow == run && r.FocusDays[f] == run;
                    // the plan's own team: its engineers reach the model in the same share, with the boost its product people give
                    Crew team = Owed52Crew((int)r.Need[PlanCraft.Build], (int)r.Need[PlanCraft.Product]);
                    wanted &= r.DaysWanted == Owed52Run(f, (int)(r.Need[PlanCraft.Build] * points / 320), owe, team);
                    PlanInput without = Owed52Input(f, points, owe);
                    without.Owe = 0;
                    int less = PlanRules.Build(without).DaysNow;
                    gone &= owe == 0 ? less == run : less <= run;
                    shortest = owe == cost * 2 ? Math.Min(shortest, run - less) : shortest;
                    tried++;
                }
            }
        }
        Check(every && tried == 12 * (int)Focus.Count,
            "plan owed: the days to a model's next feature are the days the firms' build takes with the work its re-launch still owes paid first, at every focus (" + tried + " teams run day by day)");
        Check(wanted, "plan owed: the plan's team is given the same work, in the days the build takes it");
        Check(gone && shortest > 1, "plan owed twin: the days without the work owed are fewer than the build takes, by " + shortest + " or more with two features' work owed");
        Check(PlanRules.PointsLeft(Owed52Model(500)) == PlanRules.PointsLeft(Owed52Model(0)), "plan owed: the next feature's own work is as it was, what is owed is counted beside it");
    }

    // A partner's points go by the firm's own that reach the work, up to its cap (PartnerRules.Points): so do they on a page, for today's team and for the plan's.
    private static void TechPlanPartner52()
    {
        bool now = true, then = true, sooner = true, others = false;
        int grown = 0, capped = 0;
        foreach (int own in new[] { 0, 31, 97 })
        {
            foreach (int cap in new[] { 24, 120, 800 })
            {
                for (int help = 0; help < PartnerCatalogue.HelpMille.Length; help++)
                {
                    var deal = new PartnerHand { Cap = cap, Help = help };
                    int puts = PartnerRules.Points(cap, own, help);
                    for (int f = 0; f < (int)Focus.Count; f++)
                    {
                        PlanResult r = PlanRules.Build(Owed52Input(f, own, 120, 800, deal)), alone = PlanRules.Build(Owed52Input(f, own, 120, 800));
                        now &= r.Reach == own + puts && r.DaysNow == Owed52Run(f, own + puts, 120, Owed52Crew());
                        // the plan's team: its engineers reach the model in the same share as today's, and the partner goes by them
                        long engineers = r.Need[PlanCraft.Build];
                        int team = (int)(own > 0 ? engineers * own / 320 : engineers), beside = PartnerRules.Points(cap, team, help);
                        Crew planned = Owed52Crew((int)engineers, (int)r.Need[PlanCraft.Product]);
                        then &= r.DaysWanted == Owed52Run(f, team + beside, 120, planned);
                        others |= r.DaysWanted != Owed52Run(f, team + puts, 120, planned);
                        grown += beside > puts && beside < cap ? 1 : 0;
                        capped += beside == cap ? 1 : 0;
                        // a few points can end on the same day; half as many again as the firm's own cannot
                        sooner &= (own == 0 ? alone.DaysNow == 0 && r.DaysNow > 0 : puts * 2 < own ? r.DaysNow <= alone.DaysNow : r.DaysNow < alone.DaysNow) && r.DaysWanted <= alone.DaysWanted;
                    }
                }
            }
        }
        Check(now, "plan partner: a partner's points count in the points that reach a product, so its next release is as near as the build makes it");
        Check(sooner, "plan partner: so it is nearer than with the firm's own people alone, and has a day at all where nobody of the firm builds it");
        Check(then && grown > 0 && capped > 0, "plan partner: the plan's team has the partner's points that go by its own, up to the partner's cap (" + grown + " plans with more of them, " + capped
                                               + " at the cap)");
        Check(others, "plan partner twin: a plan that left the partner's points as they are today would name other days");
        // a game: two hundred points put in are three hundred in its build at the brisk pace, and a full partner puts as many in; a plan of twice the points has twice of both, up to the cap
        var brisk = new PartnerHand { Cap = 640, Help = 1, Lift = StudioPace.SpeedOf(StudioPace.Brisk) };
        PlanResult game = PlanRules.Build(Owed52Game(brisk));
        brisk.Cap = 240;
        PlanResult full = PlanRules.Build(Owed52Game(brisk));
        Check(game.Reach == 600 && game.DaysNow == StudioRules.DaysLeft(9000, 600) && game.DaysWanted == StudioRules.DaysLeft(9000, 1200)
              && full.Reach == 600 && full.DaysWanted == StudioRules.DaysLeft(9000, 600 + 360), "plan partner: a game's partner goes by the studio's points and at its pace, today and in the plan");
        Partner52Page();
        Partner52Parts();
        string plan = ModSource("Tech/TechDirector.Plan.cs"), partners = ModSource("Tech/TechDirector.Partners.cs"), desk = ModSource("Tech/TechDirector.StudioDesk.cs");
        string hand = MethodText(partners, "private PartnerHand PartnerHandOf(Product p)");
        Check(plan.Contains("Now = PlanReach(firm, p), Partner = PartnerHandOf(p), Owe = p != null ? p.Owe : 0,") && desk.Contains("place.Partner = PartnerHandOf(p);"),
            "plan partner sources: both pages are given the partner, and the plan the work a re-launch owes");
        Check(hand.Contains("_partnersOn && p != null") && hand.Contains("Cap = PartnerCap(d), Help = d.Help") && !hand.Contains("Accrue(") && !hand.Contains("_partnerDeals"),
            "plan partner sources: a page reads the deal as the day does and enters nothing in its books");
    }

    private static PlanInput Owed52Game(PartnerHand partner) => new PlanInput
    {
        Kind = ProductKind.Game, Studio = true, Crew = Owed52Crew(), Left = 9000, Now = 300, Partner = partner, Wanted = 800
    };

    // A game's page: half of the studio's time and a full partner are as many points as all of its time.
    private static void Partner52Page()
    {
        StudioFile file = RichStudio();
        GameDev g = file.Games[0];
        g.Phase = (int)GamePhase.Production;
        g.Milestone = g.Launched = g.Score = -1;
        g.Found = g.Hidden = 0;
        g.Work = 40000;
        g.Done = 0;
        var words = new PlainWords();
        var place = new StudioPlace { Place = StudioPlace, Name = "Kestrel Works", PointsADay = 120, Pace = StudioPace.Brisk, People = 10 };   // 80 a day at the brisk pace
        StudioScreen half = StudioViews.Game(file, g, "Copper Crown", place, 500, 100, 500, 365, 0, 0, words);
        StudioScreen all = StudioViews.Game(file, g, "Copper Crown", place, 1000, 100, 500, 365, 0, 0, words);
        place.Partner = new PartnerHand { Cap = 640, Help = 1 };
        StudioScreen both = StudioViews.Game(file, g, "Copper Crown", place, 500, 100, 500, 365, 0, 0, words);
        StudioScreen unasked = StudioViews.Game(file, g, "Copper Crown", place, 0, 0, 500, 365, 0, 0, words);
        string days = StudioPairOf(both.Next, "days");
        int.TryParse(days, out int shared);
        int.TryParse(StudioPairOf(half.Next, "days"), out int single);
        Check(shared > 0 && shared < single && days == StudioPairOf(all.Next, "days") && StudioBuildDays(both) == days && unasked.Next.Key == half.Next.Key.Replace("building", "nobody"),
            "plan partner: a game's page counts what its partner builds in its days, in the next step and the build section alike (" + single + " days alone, " + shared
            + " with a partner), and a game the studio gives no time is still built by nobody");
        // at its cap, where the pace no longer falls out of the sum: twenty points of the partner's are thirty in the build at the brisk pace, what a quarter more of the studio's time would bring
        place.Partner = new PartnerHand { Cap = 20, Help = 1 };
        StudioScreen atCap = StudioViews.Game(file, g, "Copper Crown", place, 500, 100, 500, 365, 0, 0, words);
        place.Partner = default(PartnerHand);
        StudioScreen quarter = StudioViews.Game(file, g, "Copper Crown", place, 750, 100, 500, 365, 0, 0, words);
        Check(StudioPairOf(atCap.Next, "days") == StudioPairOf(quarter.Next, "days") && StudioBuildDays(atCap) == StudioBuildDays(quarter) && StudioPairOf(atCap.Next, "days") != days,
            "plan partner: a partner at its cap builds at the studio's pace too (" + StudioPairOf(atCap.Next, "days") + " days)");
    }

    // What a part of a game of some length holds when it is finished, built day by day by ninety engineers, five designers and so many more, with the partner's points in the crew as the firm's
    // day puts them there.
    private static int Partner52Art(int more, PartnerHand deal)
    {
        int points = 4000 + more * 40;
        GameDev g = Plan52Game(Behind52Work * 10L, Behind52Work * 10L);
        Plan52Finish(g, PartnerRules.Crew(Plan52Crew(3600, 200 + more * 40, 80, 120), PartnerRules.Points(deal.Cap, points, deal.Help), 1000));
        return Behind52End(g, (int)GamePart.Art);
    }

    // The warning of a part left behind reads the partner's people beside the studio's.
    private static void Partner52Parts()
    {
        int[] people = { 0, 90, 5, 2, 3, 0 }, noDesigners = { 0, 95, 0, 2, 3, 0 };
        Crew crew = Behind52Crew(3600, 200, 80, 120);
        GameDev game = Plan52Game(Behind52Work * 10L, Behind52Work * 10L);
        var found = new PartBehind[(int)GamePart.Count];
        PartBehind? alone = Behind52Of(found, StudioBehind.Find(game, crew, people, 4000, found), (int)GamePart.Art);
        bool ends = alone != null, named = true, moved = true, silent = true;
        string said = string.Empty;
        foreach (PartnerHand deal in new[] { new PartnerHand { Cap = 640, Help = 2 }, new PartnerHand { Cap = 90000, Help = 0 }, new PartnerHand { Cap = 90000, Help = 1 } })
        {
            PartBehind? art = Behind52Of(found, StudioBehind.Find(game, crew, people, 4000, found, deal), (int)GamePart.Art);
            int built = Partner52Art(0, deal), more = art != null ? art.Value.More : 0;
            ends &= art != null && Math.Abs(art.Value.Ends - built) <= 10;
            moved &= alone != null && Math.Abs(alone.Value.Ends - built) > 10;   // the studio's own people alone would have said something else
            named &= more > 0 && Partner52Art(more, deal) >= StudioBehind.Mark - 10 && Partner52Art(more - 1, deal) <= StudioBehind.Mark + 10;
            silent &= Behind52Of(found, StudioBehind.Find(game, Behind52Crew(3800, 0, 80, 120), noDesigners, 4000, found, deal), (int)GamePart.Art) == null;
            said += " " + (art != null ? art.Value.Ends : -1) + " for " + built + " with " + more + " more";
        }
        Check(ends && moved, "behind partner: a part's end is what the game built to the end with its partner's people gives it, not what the studio's own would (art" + said + ", "
                             + (alone != null ? alone.Value.Ends : -1) + " alone)");
        Check(named, "behind partner: with the people the line names the part is at the mark, the partner's points going by the bigger studio, and with one fewer it is not over it");
        Check(silent, "behind partner: a part nobody at the studio feeds is still left to the lines of what the team lacks, whoever a partner brings");
    }
}
