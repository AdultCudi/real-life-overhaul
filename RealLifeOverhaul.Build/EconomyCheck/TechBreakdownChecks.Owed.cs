using System;
using RealLifeOverhaul.Tech;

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

    private static PlanInput Owed52Input(int focus, long own, long partner, int owe, int wanted = 0) => new PlanInput
    {
        Kind = ProductKind.Model, Living = true, Focus = focus, Crew = Owed52Crew(), People = new[] { 40, 2, 3, 5 }, Wanted = wanted, Left = PlanRules.PointsLeft(Owed52Model(owe)),
        Now = own + partner, Partner = partner, Owe = owe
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
                    PlanResult r = PlanRules.Build(Owed52Input(f, points, 0, owe, 800));
                    int run = Owed52Run(f, points, owe, Owed52Crew());
                    every &= run > 0 && r.DaysNow == run && r.FocusDays[f] == run;
                    // the plan's own team: its engineers reach the model in the same share, with the boost its product people give
                    Crew team = Owed52Crew((int)r.Need[PlanCraft.Build], (int)r.Need[PlanCraft.Product]);
                    wanted &= r.DaysWanted == Owed52Run(f, (int)(r.Need[PlanCraft.Build] * points / 320), owe, team);
                    PlanInput without = Owed52Input(f, points, 0, owe);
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

    private static void TechPlanPartner52()
    {
        bool now = true, then = true, sooner = true;
        foreach (int own in new[] { 0, 31, 97 })
        {
            foreach (int partner in new[] { 8, 48, 200 })
            {
                for (int f = 0; f < (int)Focus.Count; f++)
                {
                    PlanResult r = PlanRules.Build(Owed52Input(f, own, partner, 120, 800)), alone = PlanRules.Build(Owed52Input(f, own, 0, 120, 800));
                    now &= r.Reach == own + partner && r.DaysNow == Owed52Run(f, own + partner, 120, Owed52Crew());
                    long engineers = r.Need[PlanCraft.Build];
                    int planned = (int)(own > 0 ? engineers * own / 320 : engineers) + partner;
                    then &= r.DaysWanted == Owed52Run(f, planned, 120, Owed52Crew((int)engineers, (int)r.Need[PlanCraft.Product]));
                    // a few points can end on the same day; half as many again as the firm's own cannot
                    sooner &= (own == 0 ? alone.DaysNow == 0 && r.DaysNow > 0 : partner * 2 < own ? r.DaysNow <= alone.DaysNow : r.DaysNow < alone.DaysNow) && r.DaysWanted <= alone.DaysWanted;
                }
            }
        }
        Check(now, "plan partner: a partner's points count in the points that reach a product, so its next release is as near as the build makes it");
        Check(sooner, "plan partner: so it is nearer than with the firm's own people alone, and has a day at all where nobody of the firm builds it");
        Check(then, "plan partner: a plan's team brings more of the firm's own points and leaves the partner's as they are");
        // a studio's game
        PlanResult game = PlanRules.Build(new PlanInput { Kind = ProductKind.Game, Studio = true, Crew = Owed52Crew(), Left = 9000, Now = 250, Partner = 50, Wanted = 800 });
        Check(game.DaysNow == StudioRules.DaysLeft(9000, 250) && game.DaysWanted == StudioRules.DaysLeft(9000, 800L * 200 / 400 + 50),
            "plan partner: a game's plan scales the studio's own points and adds its partner's");
        StudioFile file = RichStudio();
        GameDev g = file.Games[0];
        g.Phase = (int)GamePhase.Production;
        g.Milestone = g.Launched = g.Score = -1;
        g.Found = g.Hidden = 0;
        g.Work = 40000;
        g.Done = 0;
        var words = new PlainWords();
        var place = new StudioPlace { Place = StudioPlace, Name = "Kestrel Works", PointsADay = 80, People = 10 };
        StudioScreen alone1 = StudioViews.Game(file, g, "Copper Crown", place, 500, 100, 500, 365, 0, 0, words);
        place.Partner = 60;
        StudioScreen both = StudioViews.Game(file, g, "Copper Crown", place, 500, 100, 500, 365, 0, 0, words);
        StudioScreen unasked = StudioViews.Game(file, g, "Copper Crown", place, 0, 0, 500, 365, 0, 0, words);
        place.PointsADay = 100;
        place.Partner = 0;
        StudioScreen hundred = StudioViews.Game(file, g, "Copper Crown", place, 1000, 100, 500, 365, 0, 0, words);
        string days = StudioPairOf(both.Next, "days");
        int.TryParse(days, out int shared);
        int.TryParse(StudioPairOf(alone1.Next, "days"), out int single);
        Check(shared > 0 && shared < single && days == StudioPairOf(hundred.Next, "days") && StudioBuildDays(both) == days && unasked.Next.Key == alone1.Next.Key.Replace("building", "nobody"),
            "plan partner: a game's page counts what its partner builds in its days, in the next step and the build section alike (" + single + " days alone, " + shared
            + " with a partner), and a game the studio gives no time is still built by nobody");
        string plan = ModSource("Tech/TechDirector.Plan.cs"), partners = ModSource("Tech/TechDirector.Partners.cs"), desk = ModSource("Tech/TechDirector.StudioDesk.cs");
        string gives = MethodText(partners, "private int PartnerGives(Product p, int own)");
        Check(plan.Contains("partner = PartnerGives(p, (int)Math.Min(int.MaxValue, own));") && plan.Contains("Now = own + partner, Partner = partner, Owe = p != null ? p.Owe : 0,")
              && desk.Contains("place.Partner = StudioPace.Points(PartnerGives(p, PartnerOwn(firm, p)), GamePace);"),
            "plan partner sources: both pages are given what the partner puts in, and the plan the work a re-launch owes");
        Check(gives.Contains("PartnerRules.Points(PartnerCap(d), own, d.Help)") && !gives.Contains("Accrue(") && !gives.Contains("_partnerDeals"),
            "plan partner sources: a page reads the deal's points by the day's own rule and enters nothing in its books");
    }
}
