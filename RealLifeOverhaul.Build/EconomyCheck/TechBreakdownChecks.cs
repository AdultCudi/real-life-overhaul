using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;
using GamePart = RealLifeOverhaul.Tech.Part;

// The team plan, the parts a studio leaves behind, the whole-market choice, moving roles by any number and the tech income options (1.0.52, players' threads of 19 Dec 2026):
// PlanRules and PlanViews, StudioBehind, Product.Wide and Firm.Want in the save, RoleMoveRules.Typed, TechProfitRules. Every figure is held to the rule it reads by running that
// rule (FirmsRules.Build, StudioRules.Build), and each check has a twin that feeds its comparison a wrong answer and wants it refused. Run alone with --techbreakdown52.
internal static partial class Program
{
    private static void TechBreakdown52()
    {
        TechProfitRules.Set(TechProfitRules.Normal, TechProfitRules.Normal);
        try
        {
            TechProfit52();
        }
        finally
        {
            TechProfitRules.Set(TechProfitRules.Normal, TechProfitRules.Normal);   // the two figures are the rules' own for every check after this one
        }
        TechPlanMix52();
        TechPlanTeam52();
        TechPlanDays52();
        TechPlanOwed52();
        TechPlanPartner52();
        TechPlanGame52();
        TechPlanShape52();
        TechBehind52();
        TechMove52();
        TechWide52();
        TechSources52();
        TechTexts52();
        TechOptionWords52();
    }

    // ---------------------------------------------------------------- the income options

    private static void TechProfit52()
    {
        var f = new FirmsFile { Seed = 5 };
        Product saas = Saas(f, Segment.Business, 10, 3000), model = FirmsRules.NewProduct(f, "p", ProductKind.Model, Segment.Business, 0, "Model");
        model.Users = 3000;
        model.Features = 10;
        model.Stage = 1;
        Product app = FirmsRules.NewProduct(f, "p", ProductKind.App, Segment.Consumer, 0, "App"), lic = FirmsRules.NewProduct(f, "p", ProductKind.Licence, Segment.Enterprise, 0, "Lic");
        app.Users = 5000;
        app.Free = 20000;
        lic.Users = 40;
        long saas0 = FirmsRules.MonthlyRevenue(saas), model0 = FirmsRules.MonthlyRevenue(model), app0 = FirmsRules.MonthlyRevenue(app), lic0 = FirmsRules.MonthlyRevenue(lic);
        Check(!TechProfitRules.Changed && saas0 == 3000 * FirmsRules.MonthPrice(saas) && model0 == 3000 * FirmsRules.MonthPrice(model) && app0 > 0 && lic0 > 0,
            "income options: at 100 and 100 a product's month is the rules' own figure (customers times the price), to the cent");
        TechProfitRules.Set(100, 300);
        Check(TechProfitRules.Changed && FirmsRules.MonthlyRevenue(saas) == saas0 * 3 && FirmsRules.MonthlyRevenue(app) == app0 * 3 && FirmsRules.MonthlyRevenue(lic) == lic0 * 3
              && FirmsRules.MonthlyRevenue(model) == model0, "income options: the other companies' figure scales a service's, an app's and a licence's month and leaves a model's");
        TechProfitRules.Set(250, 100);
        Check(FirmsRules.MonthlyRevenue(model) == model0 * 5 / 2 && FirmsRules.MonthlyRevenue(saas) == saas0, "income options: the AI labs' figure scales a model's month and leaves the others'");
        Check(FirmsRules.MonthlyRevenue(model) != model0 && FirmsRules.MonthlyRevenue(saas) != saas0 * 5 / 2, "income options twin: a model does not read the other figure, nor a service the AI labs'");
        SegmentMove move = SegmentRules.Preview(model, (int)Segment.Enterprise, 10);
        TechProfitRules.Set(100, 100);
        SegmentMove plain = SegmentRules.Preview(model, (int)Segment.Enterprise, 10);
        Check(plain.MonthAfter > 0 && move.MonthAfter == plain.MonthAfter * 5 / 2 && move.MonthNow == plain.MonthNow * 5 / 2,
            "income options: a model's move to another segment forecasts the month after at the same figure as the month now beside it");
        Check(move.MonthAfter != plain.MonthAfter, "income options twin: the forecast at 250 is not the forecast at 100");
        TechProfitRules.Set(1, 9999);
        Check(TechProfitRules.Ai == TechProfitRules.Least && TechProfitRules.Other == TechProfitRules.Most && TechProfitRules.Least == 50 && TechProfitRules.Most == 400,
            "income options: a figure outside 50 to 400 is held to it");
        TechProfitRules.Set(100, 100);
        long value0 = FirmsRules.ValueOf(WorkKind.Integration, 200, false), tender0 = FirmsRules.ValueOf(WorkKind.Integration, 200, true);
        TechProfitRules.Set(100, 200);
        Check(value0 > 0 && FirmsRules.ValueOf(WorkKind.Integration, 200, false) == value0 * 2 && FirmsRules.ValueOf(WorkKind.Integration, 200, true) == tender0 * 2,
            "income options: a contract's and a tender's value follow the other companies' figure");
        Profit52Work();
        var ai = new Startup { Sector = (int)Venture.Ai, Mrr = 3000000, Cash = 90000000, Burn = 200000, ClaimBp = 2000 };
        var soft = new Startup { Sector = (int)Venture.Software, Mrr = 3000000, Cash = 90000000, Burn = 200000 };
        TechProfitRules.Set(100, 100);
        long claimed = VentureRules.Shown(ai, false);
        int runway0 = VentureRules.Runway(ai.Cash, 4000000, VentureRules.Takes(ai));
        Check(VentureRules.Takes(ai) == 3000000 && VentureRules.Takes(soft) == 3000000 && VentureRules.Shown(ai, true) == 3000000 && claimed == VentureRules.Claimed(ai) && claimed > 3000000,
            "income options: at 100 a startup takes in its revenue as the rules grow it, and a page names that, or its deck's claim before it is known");
        TechProfitRules.Set(300, 150);
        Check(VentureRules.Takes(ai) == 9000000 && VentureRules.Takes(soft) == 4500000 && VentureRules.Shown(ai, true) == 9000000 && VentureRules.Shown(ai, false) == claimed * 3 && ai.Mrr == 3000000
              && VentureRules.Runway(ai.Cash, 4000000, VentureRules.Takes(ai)) > runway0,
            "income options: an AI startup follows the AI labs' figure and any other the other companies', in what it takes in, what a page names and its runway; its revenue is kept as it was");
        var rival = new RivalProduct { Market = (int)SectorMarket.ConsumerAi, Customers = 1000, Tier = 1 };
        var rivalSoft = new RivalProduct { Market = (int)SectorMarket.ConsumerSoftware, Customers = 1000, Tier = 1 };
        TechProfitRules.Set(100, 100);
        long r0 = SectorRules.RivalMonthly(rival), s0 = SectorRules.RivalMonthly(rivalSoft);
        TechProfitRules.Set(200, 100);
        Check(r0 > 0 && s0 > 0 && SectorRules.RivalMonthly(rival) == r0 * 2 && SectorRules.RivalMonthly(rivalSoft) == s0, "income options: a rival's month in the league follows its market's figure");
        Check(TechProfitRules.Scale(1000, 150) == 1500 && TechProfitRules.Scale(-5, 300) == -5 && TechProfitRules.Scale(7, 100) == 7 && TechProfitRules.Scale(1000, 150) != 1000,
            "income options twin: a figure other than 100 changes a sum; 100 and a sum below nothing are left");
        // a studio's game: what buyers paid follows the figure, and the net follows that, so the page's net is never above its gross
        const int saleDays = 60;
        TechProfitRules.Set(100, 100);
        GameDev sold1 = Profit52Sold(GameEngine.Own, out long units1), let1 = Profit52Sold(GameEngine.Licensed, out _);
        TechProfitRules.Set(400, 300);
        GameDev sold3 = Profit52Sold(GameEngine.Own, out long units3), let3 = Profit52Sold(GameEngine.Licensed, out _);
        Check(units1 > 0 && units3 == units1 && sold1.Gross > 0 && sold1.Net > 0 && sold3.Gross == sold1.Gross * 3 && Math.Abs(sold3.Net - sold1.Net * 3) <= Profit52Days * 6
              && sold3.Net <= sold3.Gross && sold1.Net <= sold1.Gross,
            "income options: a studio game sells the same copies, its buyers pay by the other companies' figure and its net follows, never above its gross (gross " + sold1.Gross + " then "
            + sold3.Gross + ", net " + sold1.Net + " then " + sold3.Net + ")");
        Check(sold3.Gross != sold1.Gross && sold1.Net * 3 > sold1.Gross, "income options twin: a gross left as it was would stand under three times the net");
        // a licensed engine's royalty is taken on what buyers paid past its free first million, a fixed sum: three times the takings pass it sooner
        long freed = ScaleCatalogue.EngineRoyaltyFree * 2 * ScaleCatalogue.EngineRoyalty / 1000;
        Check(let1.Gross > ScaleCatalogue.EngineRoyaltyFree && let3.Gross == let1.Gross * 3 && Math.Abs(let1.Net * 3 - freed - let3.Net) <= Profit52Days * 6 && let3.Net <= let3.Gross,
            "income options: a licensed engine's royalty follows what buyers paid, its free first million a fixed sum (net " + let1.Net + " then " + let3.Net + ")");
        // the prices a page names are what the firm is paid for one customer
        TechProfitRules.Set(100, 100);
        long tier0 = FirmsRules.TierPrice(saas, 1), tierModel0 = FirmsRules.TierPrice(model, 2), tierLic0 = FirmsRules.TierPrice(lic, 1);
        Check(tier0 == FirmsRules.MonthPrice(saas) && tier0 == FirmsCatalogue.Price[(int)Segment.Business] && tierLic0 == FirmsCatalogue.LicenceDeal
              && FirmsRules.SegmentPrice(ProductKind.Saas, (int)Segment.Consumer) == FirmsCatalogue.Price[(int)Segment.Consumer],
            "income options: at 100 the price a page names is the list price (a licence's its deal)");
        TechProfitRules.Set(250, 300);
        Check(FirmsRules.TierPrice(saas, 1) == tier0 * 3 && FirmsRules.TierPrice(lic, 1) == tierLic0 * 3 && FirmsRules.TierPrice(model, 2) == tierModel0 * 5 / 2
              && FirmsRules.SegmentPrice(ProductKind.Saas, (int)Segment.Consumer) == FirmsCatalogue.Price[(int)Segment.Consumer] * 3
              && FirmsRules.SegmentPrice(ProductKind.Model, (int)Segment.Enterprise) == (long)FirmsCatalogue.Price[(int)Segment.Enterprise] * 5 / 2
              && FirmsRules.MonthlyRevenue(saas) == saas.Users * FirmsRules.TierPrice(saas, saas.Tier),
            "income options: the price a page names for a tier or a segment follows its kind's figure, so customers times the price is the month the firm is paid");
        Check(FirmsRules.TierPrice(saas, 1) != tier0 && FirmsRules.MonthlyRevenue(saas) != saas.Users * tier0, "income options twin: the list price times the customers is not the month at 300");
        // the data centres: the racks' rent and the compute the cloud sells
        TechProfitRules.Set(100, 100);
        var hall = new DataCentre { Sqm = 600 };
        InfraRules.Buy(hall, 10, false, 0);
        hall.Colo = 4;
        var cloud = new Cloud();
        long rent0 = InfraRules.ColoDay(hall, 0), sell0 = InfraRules.Takings(cloud, 100, 10);
        TechProfitRules.Set(400, 100);
        bool aiLeaves = InfraRules.ColoDay(hall, 0) == rent0 && InfraRules.Takings(cloud, 100, 10) == sell0;
        TechProfitRules.Set(100, 200);
        Check(rent0 == 4L * InfraCatalogue.ColoMonth / FirmsCatalogue.MonthDays && sell0 == 100L * InfraCatalogue.UnitDay + 10L * InfraCatalogue.GpuUnitDay && aiLeaves
              && InfraRules.ColoDay(hall, 0) == 8L * InfraCatalogue.ColoMonth / FirmsCatalogue.MonthDays && InfraRules.Takings(cloud, 100, 10) == sell0 * 2,
            "income options: a data centre's rent for its racks and the compute its cloud sells follow the other companies' figure, and the AI labs' figure leaves them");
        Check(InfraRules.ColoDay(hall, 0) != rent0 && InfraRules.Takings(cloud, 100, 10) != sell0, "income options twin: a data centre at 200 does not take what it takes at 100");
        TechProfitRules.Set(100, 100);
        string settings = ModSource("Core/Settings.cs"), mod = ModSource("Core/RealLifeOverhaulMod.cs"), list = ModSource("Meta/FeatureList.Economy.cs"), tree = ModSource("Meta/OptionsTree.cs");
        string classicNew = ModSource("Tech/Firms/TechApp.Pages.cs"), liveNew = ModSource("Ui/Tech/TechLive.Products.cs"), guide = ModSource("Tech/TechGuide.cs");
        string liveInfra = ModSource("Ui/Tech/TechLive.Infra.cs"), sales = ModSource("Tech/Studio/StudioRules.Sales.cs");
        Check(classicNew.Contains("FirmsRules.SegmentPrice(kind, s)") && liveNew.Contains("FirmsRules.SegmentPrice(kind, k)") && !classicNew.Contains("Level(FirmsCatalogue.Price[")
              && !liveNew.Contains("Level(FirmsCatalogue.Price[") && classicNew.Contains("TechProfitRules.Of(ProductKind.Licence, FirmsCatalogue.LicenceDeal)")
              && liveNew.Contains("TechProfitRules.Of(ProductKind.Licence, FirmsCatalogue.LicenceDeal)"),
            "income options: the new product's page names each segment's price and a licence's at the figure, on both interfaces");
        Check(ModSource("Tech/Infra/TechApp.Infra.cs").Contains("TechProfitRules.OfOther(InfraCatalogue.UnitDay * (long)CloudPrices[i] / 1000)")
              && liveInfra.Contains("TechProfitRules.OfOther(InfraCatalogue.UnitDay * (long)CloudPrices[i] / 1000)") && liveInfra.Contains("TechProfitRules.OfOther(c.Fee)")
              && liveInfra.Contains("TechProfitRules.OfOther((long)small * InfraCatalogue.ColoMonth)"),
            "income options: the cloud's price for a unit and the rent of the racks let are named at the figure, on both interfaces");
        Check(guide.Contains("private static int Paid(int cents) => (int)TechProfitRules.OfOther(cents);") && guide.Contains("Paid(FirmsCatalogue.LicenceDeal)")
              && guide.Contains("Paid(FirmsCatalogue.PointRate)") && guide.Contains("Paid(FirmsCatalogue.SecurityRate)") && guide.Contains("Paid(FirmsCatalogue.ManagedMonth)")
              && guide.Contains("Paid(InfraCatalogue.ColoMonth)") && guide.Contains("Paid(InfraCatalogue.UnitDay)") && guide.Contains("Paid(InfraCatalogue.GpuUnitDay)")
              && guide.Contains("Paid(FirmsCatalogue.GamePrice[s])") && guide.Contains("FirmsRules.SegmentPrice(ProductKind.Saas, s)")
              && ModSource("EndScale/EndScaleGuide.cs").Contains("TechProfitRules.OfOther(InfraCatalogue.ColoMonthScale)"),
            "income options: the Guide's figures of what a tech firm is paid (a customer, a licence, a point of work, a rack, a unit of compute, a game) are at the figure");
        Check(sales.Contains("gross = TechProfitRules.OfOther(gross);") && !sales.Contains("TechProfitRules.OfOther(Math.Max(0L, r.Net))"),
            "income options: a studio game's day scales what buyers paid, not the net alone");
        Check(settings.Contains("TechProfitAiId = \"tech_profit_ai\"") && settings.Contains("TechProfitOtherId = \"tech_profit_other\"") && settings.Contains("public static int TechProfitAi = 100;")
              && settings.Contains("public static int TechProfitOther = 100;") && settings.Contains("Int(modId, TechProfitAiId, TechProfitAi)") && settings.Contains("Int(modId, TechProfitOtherId, TechProfitOther)"),
            "income options: two whole-number options, 100 by default, read back held to 50 to 400");
        Check(mod.Contains("AddSlider(Settings.TechProfitAiId, \"reallife_tech_profit_ai\", Tech.TechProfitRules.Least, Tech.TechProfitRules.Most")
              && mod.Contains("AddSlider(Settings.TechProfitOtherId, \"reallife_tech_profit_other\", Tech.TechProfitRules.Least, Tech.TechProfitRules.Most")
              && list.Contains(".Preset(Settings.TechProfitAiId, 200, 100, 80)") && list.Contains(".Preset(Settings.TechProfitOtherId, 150, 100, 80)")
              && tree.Contains("\"tech_profit_ai\"") && tree.Contains("\"tech_profit_other\""),
            "income options: both are sliders of the tech firms' options, with a value in each preset (the realistic one the rules' own)");
        Check(ModSource("Tech/TechDirector.cs").Contains("TechProfitRules.Set(Settings.TechProfitAi, Settings.TechProfitOther);"), "income options: the director hands the two figures to the rules");
    }

    // Every offer of the days' rules at the options, by "who asks/what kind": the sum of their values and how many there were. The same seeds each time, so two calls differ by the options alone.
    private static Dictionary<string, long> Profit52Offers(int ai, int other, bool living)
    {
        TechProfitRules.Set(ai, other);
        var sums = new Dictionary<string, long>(StringComparer.Ordinal);
        var own = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("cafe~1", "Corner Cafe") };
        foreach (FirmKind kind in new[] { FirmKind.Security, FirmKind.Consultancy, FirmKind.WebAgency, FirmKind.Design })
        {
            var ff = new FirmsFile { Seed = 31 + (int)kind };
            var f = new SectorFile { Seed = 31 + (int)kind };
            ff.Firms.Add(new Firm { Place = "firm~1", Kind = (int)kind, Reputation = 900 });
            var crews = new List<Crew> { new Crew { Selling = 40 } };
            for (int d = 1; d <= 900; d++)
            {
                if (living)
                {
                    SectorRules.Offers(ff, f, d, 1, crews, own, null);
                }
                else
                {
                    FirmsRules.Offers(ff, d, crews, own, null);
                }
                foreach (Contract w in ff.Contracts)
                {
                    string key = (w.Council ? "council" : string.IsNullOrEmpty(w.OwnPlace) ? "city" : "own") + "/" + w.K;
                    sums.TryGetValue(key, out long sum);
                    sums[key] = sum + w.Value;
                }
                ff.Contracts.Clear();
            }
        }
        // a security firm's managed clients attacked, one of them a business of the player's
        var sf = new FirmsFile { Seed = 8 };
        sf.Firms.Add(new Firm { Place = "guard~1", Kind = (int)FirmKind.Security });
        for (int i = 0; i < 2; i++)
        {
            sf.Contracts.Add(new Contract
            {
                Id = sf.Next(), Place = "guard~1", Kind = (int)WorkKind.Managed, Client = "Client " + i, OwnPlace = i == 1 ? "cafe~1" : string.Empty, Stage = (int)WorkStage.Active, Value = 1
            });
        }
        for (int d = 1; d <= 900; d++)
        {
            SectorRules.Incidents(sf, d, null);
            for (int i = sf.Contracts.Count - 1; i >= 2; i--)
            {
                string key = (string.IsNullOrEmpty(sf.Contracts[i].OwnPlace) ? "city" : "own") + "/attack";
                sums.TryGetValue(key, out long sum);
                sums[key] = sum + sf.Contracts[i].Value;
                sf.Contracts.RemoveAt(i);
            }
        }
        // a model and a service put to work for a listed company, a department and a business of the player's
        var shops = new List<DeployOwn> { new DeployOwn { Place = "shop~1", Name = "Corner Grocers", Trade = ClientTrade.Grocer, Year = 400000000 } };
        foreach (ProductKind made in new[] { ProductKind.Model, ProductKind.Saas })
        {
            for (int d = 100; d < 700; d++)
            {
                Deployment deal = DeployRules.OfferNow(new DeployFile { Seed = 31 }, DepInput(DepProduct(kind: made, features: 20), DepFirm(FirmKind.Consultancy, 1000), DepStrong()), shops, d, 0);
                string key = (deal == null ? "none" : deal.K == DeployClass.Own ? "own" : "city") + "/" + made + " at work";
                sums.TryGetValue(key, out long sum);
                sums[key] = sum + (deal != null ? deal.Value : 0);
            }
        }
        TechProfitRules.Set(TechProfitRules.Normal, TechProfitRules.Normal);
        return sums;
    }

    // The option is on what the firms take in from outside: every kind of work offered by the city or the council follows it, a monthly service as any other, and what a business of the
    // player's own is asked is the plain price whatever the option says.
    private static void Profit52Work()
    {
        foreach (bool living in new[] { true, false })
        {
            Dictionary<string, long> plain = Profit52Offers(100, 100, living), dear = Profit52Offers(300, 400, living);
            bool city = true, own = true, alone = true;
            int cityKinds = 0, ownKinds = 0;
            string wrong = string.Empty;
            foreach (KeyValuePair<string, long> k in plain)
            {
                long times = k.Key == "city/Model at work" ? 3 : 4;
                long with = dear.TryGetValue(k.Key, out long v) ? v : -1;
                bool mine = k.Key.StartsWith("own/", StringComparison.Ordinal);
                bool right = mine ? with == k.Value : Math.Abs(with - k.Value * times) <= k.Value / 1000;   // a sum of offers each rounded down by a client's size
                city &= mine || right;
                own &= !mine || right;
                alone &= k.Value > 0;
                cityKinds += mine ? 0 : 1;
                ownKinds += mine ? 1 : 0;
                wrong += right ? string.Empty : " " + k.Key + " " + k.Value + " then " + with;
            }
            string side = living ? " (the shared market)" : " (the plain market)";
            Check(city && alone && cityKinds >= 9 && plain.ContainsKey("city/Managed") && plain.ContainsKey("council/Managed"),
                "income options: at 400 every kind of work the city and the council offer is worth four times as much, a monthly service too, and a model at work three times at 300"
                + side + ": " + cityKinds + " kinds" + wrong);
            Check(own && ownKinds >= 7 && plain.ContainsKey("own/Managed") && plain.ContainsKey("own/attack") && plain.ContainsKey("own/Model at work") && plain.ContainsKey("own/Saas at work"),
                "income options: what a business of the player's own is asked is the plain price whatever the options say" + side + ": " + ownKinds + " kinds" + wrong);
        }
        // an own deal from before this rule, signed with the option in it, renews at the plain price and a little more; a company's at what it pays and a little more
        DeployBrief b = Array.Find(DeployCatalogue.Briefs, x => x.Trade == ClientTrade.Grocer && x.Lane == DeployLane.Lift);
        Firm firm = DepFirm(FirmKind.Consultancy, 500);
        DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
        foreach (DeployClass cls in new[] { DeployClass.Own, DeployClass.Listed })
        {
            var deals = new DeployFile { Seed = 8 };
            Deployment d = DepOffer(deals, input, b, 100, cls);
            long price = d.Value;
            d.Value = price * 4;
            DeployRules.Sign(deals, d, DeployForm.Flat, false, false, input.Marks, 100, 1, firm);
            for (int day = 101; day <= d.End; day++)
            {
                d.Gave = DeployRules.SupportOf(d);
                DeployRules.Day(deals, d, input, day, 1, null);
            }
            Deployment again = deals.Deals.Find(x => x.Renews == d.Id);
            long from = cls == DeployClass.Own ? price : price * 4;
            Check(again != null && again.Value == from * (1000 + DeployCatalogue.RenewalMore) / 1000,
                "income options: " + (cls == DeployClass.Own ? "a deal with a business of the player's own that was signed at the option renews at the plain price"
                : "a company's deal renews at what it was agreed at") + ", a little more (" + price + ", " + (again != null ? again.Value : -1) + ")");
        }
    }

    private const int Profit52Days = 60;

    // A game of the usual budget on sale for sixty days at the income figures in force, its engine as given: the same game each time, so two calls differ by the figures alone.
    private static GameDev Profit52Sold(GameEngine engine, out long units)
    {
        GameDev g = MadeGame(52, Genre.Adventure, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 75, 400, StudioDay);
        g.Engine = (int)engine;
        GameLife(g, StudioFileFor(52), StudioDay, Profit52Days, out units);
        return g;
    }

    // ---------------------------------------------------------------- the mix of a product built by the firms' rule

    // Whether a mix is what the rules ask of so many points a day: it fits the pace and one more engineer's point would not, its designers and product people are the fewest points
    // that reach half of what they can add by the rules in force, and its testers what a day of the firms' build leaves unfixed (none left with them, one bug with a point fewer).
    private static bool Plan52MixHolds(int focus, int faults, long wanted, bool living, int wrong = 0)
    {
        var at = new long[PlanCraft.Count];
        PlanRules.ServiceMix(focus, faults, wanted, living, at);
        long build = at[PlanCraft.Build], design = at[PlanCraft.Design] + wrong, product = at[PlanCraft.Product], test = at[PlanCraft.Test], total = at[0] + at[1] + at[2] + at[3];
        bool fits = total <= wanted && build > 0, next = false;
        var more = new long[PlanCraft.Count];
        for (long w = wanted + 1; w <= wanted + 60 && !next; w++)
        {
            PlanRules.ServiceMix(focus, faults, w, living, more);
            next = more[PlanCraft.Build] > build;
            fits &= !next || (more[PlanCraft.Build] == build + 1 && more[0] + more[1] + more[2] + more[3] > wanted);
        }
        Func<long, int> lift = d => living ? SectorRules.Lift(d, SectorRules.DesignHalf(build), SectorCatalogue.DesignGain)
            : (int)Math.Min(FirmsCatalogue.DesignAppealMost, d * 1000 / Math.Max(1, build + 1));
        int liftHalf = (living ? SectorCatalogue.DesignGain : FirmsCatalogue.DesignAppealMost) * SectorCatalogue.NeedHalf / 1000;
        bool designers = lift(design) >= liftHalf && lift(design - 1) < liftHalf;
        int boostHalf = (living ? SectorCatalogue.ProductGain : FirmsCatalogue.ProductBoostMost) * SectorCatalogue.NeedHalf / 1000;
        bool people = PlanRules.Boost(build, product, living) >= boostHalf && PlanRules.Boost(build, product - 1, living) < boostHalf;
        return fits && next && designers && people && Plan52Bugs(focus, faults, build, product, test, living) == 0
               && (test == 0 || Plan52Bugs(focus, faults, build, product, test - 1, living) > 0);
    }

    // The bugs a product holds after a day of the firms' build with a crew: the rule itself, with the boost the rules in force give.
    private static int Plan52Bugs(int focus, int faults, long build, long product, long test, bool living)
    {
        var firm = new Firm { Place = "p", Focus = focus };
        var ff = new FirmsFile { Seed = 3 };
        Product p = FirmsRules.NewProduct(ff, "p", ProductKind.Saas, Segment.Business, 0, "Plan");
        var c = new Crew { Engineering = (int)build, Product = (int)product, Faults = faults, SeniorShare = 1000 };
        if (living)
        {
            FirmsRules.Build(firm, p, c, (int)build, (int)test, SectorCatalogue.FeaturesMost, SectorRules.ProductBoost(c), focus);
        }
        else
        {
            FirmsRules.Build(firm, p, c, (int)build, (int)test);
        }
        return p.Bugs;
    }

    private static void TechPlanMix52()
    {
        bool every = true, twin = false, sums = true;
        int[] paces = { 100, 500, 2000, 12000 }, faults = { 30, 150, 300 };
        var per = new int[PlanCraft.Count];
        var at = new long[PlanCraft.Count];
        string first = null;
        for (int living = 0; living < 2; living++)
        {
            for (int f = 0; f < (int)Focus.Count; f++)
            {
                for (int w = 0; w < paces.Length; w++)
                {
                    for (int q = 0; q < faults.Length; q++)
                    {
                        bool holds = Plan52MixHolds(f, faults[q], paces[w], living == 1);
                        first = first ?? (holds ? null : "living " + living + ", focus " + f + ", pace " + paces[w] + ", faults " + faults[q]);
                        every &= holds;
                        twin |= Plan52MixHolds(f, faults[q], paces[w], living == 1, 3);
                        PlanRules.ServiceMix(f, faults[q], paces[w], living == 1, at);
                        PlanRules.Per100Of(at, per);
                        sums &= per[0] + per[1] + per[2] + per[3] == 100 && per[0] > 0;
                    }
                }
            }
        }
        Check(every, "plan mix: at every focus, pace and fault rate, with the tech markets on and off, the mix fits the pace, its designers and product people are the fewest points that "
            + "reach half of what they can add, and its testers fix exactly what a day of the firms' build leaves (no bug with them, one with a point fewer)"
            + (first != null ? ": " + first : string.Empty));
        Check(!twin, "plan mix twin: a mix with three design points too many is refused");
        Check(sums, "plan mix: the points of every 100 add up to 100 at every focus");
        int feat = PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Focus = (int)Focus.Features, Crew = Team(2000, 500, 200), Wanted = 2000 }).Per100[PlanCraft.Test];
        int fix = PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Focus = (int)Focus.Quality, Crew = Team(2000, 500, 200), Wanted = 2000 }).Per100[PlanCraft.Test];
        Check(feat > 0 && fix == 0, "plan mix: a focus on new features needs testers (" + feat + " in 100 at 200 faults) and a focus on fixing bugs none, since the engineers fix them themselves");
        Check(feat != fix, "plan mix twin: the two focuses do not ask the same of testers");
        var lined = new Crew { Engineering = 1000, Product = 112, Faults = 150 };
        long lines = TeamNeedRules.Testers(lined, new SectorTeam(), (int)Focus.Features).Points;
        Check(lines > 0 && PlanRules.TestPoints(1000, (int)Focus.Features, SectorRules.ProductBoost(lined), 150) == lines,
            "plan mix: the testers' points are the team lines' own (TeamNeedRules.Testers) at the same boost");
        Check(PlanRules.FeaturePoints(1000, (int)Focus.Balanced, 200, 0) == 720 && PlanRules.FeaturePoints(1000, (int)Focus.Balanced, 200, 500) == 480
              && PlanRules.FeaturePoints(-5, 0, 0, 0) == 0, "plan mix: a thousand engineers' points at a balanced focus, a fifth more from product people, are 720 feature points, 480 at 50% debt");
    }

    // ---------------------------------------------------------------- the plan beside the team

    private static PlanInput Plan52Input(int engineering, int design, int product, int testing, int wanted)
    {
        return new PlanInput
        {
            Kind = ProductKind.Saas, Living = true, Focus = (int)Focus.Balanced, Wanted = wanted, Now = -1,
            Crew = new Crew { Engineering = engineering, Design = design, Product = product, Testing = testing, Faults = 150 },
            People = new[] { engineering / 8, design / 8, product / 8, testing / 8 }
        };
    }

    private static bool Plan52TeamHolds(PlanResult r, int wrong = 0)
    {
        bool ok = true;
        for (int i = 0; i < PlanCraft.Count; i++)
        {
            long gap = r.Need[i] - r.Have[i];
            int more = r.MorePeople[i] + wrong;
            ok &= gap > 0 ? more > 0 && r.Have[i] + more * r.Each[i] >= r.Need[i] && r.Have[i] + (more - 1) * r.Each[i] < r.Need[i] && r.SparePeople[i] == 0
                : more == wrong && r.SparePeople[i] == (-gap) / Math.Max(1L, r.Each[i]);
            ok &= r.Need[i] == (r.Wanted * r.Per100[i] + 50) / 100 && r.Each[i] > 0;
        }
        return ok && (r.Move == 0 ? r.FromCraft < 0 || r.ToCraft < 0 : r.Move == Math.Min(r.MorePeople[r.ToCraft], r.SparePeople[r.FromCraft]));
    }

    private static void TechPlanTeam52()
    {
        PlanResult engineers = PlanRules.Build(Plan52Input(1600, 0, 0, 80, 0)), wanted = PlanRules.Build(Plan52Input(1600, 0, 0, 80, 3000)), none = PlanRules.Build(Plan52Input(0, 0, 0, 0, 0));
        Check(engineers.AsTeam && engineers.Wanted == 1680 && !wanted.AsTeam && wanted.Wanted == 3000 && none.AsTeam && none.Wanted == PlanRules.Hundred,
            "plan team: with no pace asked for the plan is for exactly what the team makes now (1,680), or for 100 points where nobody makes any; a pace asked for is the plan's");
        Check(Plan52TeamHolds(engineers) && Plan52TeamHolds(wanted) && Plan52TeamHolds(none) && Plan52TeamHolds(PlanRules.Build(Plan52Input(400, 400, 400, 400, 800))),
            "plan team: for every craft the people to take on are the fewest whose points close the gap, the spare ones those beyond the plan, and the people to move the smaller of the two");
        Check(!Plan52TeamHolds(wanted, 1), "plan team twin: one person more than the gap needs is refused");
        Check(engineers.MorePeople[PlanCraft.Design] > 0 && engineers.MorePeople[PlanCraft.Product] > 0 && engineers.SparePeople[PlanCraft.Build] > 0 && engineers.SparePeople[PlanCraft.Test] > 0
              && engineers.Move > 0 && engineers.FromCraft == PlanCraft.Build,
            "plan team: a team of engineers and testers alone is told to take on designers and product people, that some engineers and its testers are spare at a balanced focus, and who could move");
        Check(PlanRules.Typed("450") == 450 && PlanRules.Typed("4 5 0 points") == 450 && PlanRules.Typed("7") == PlanRules.Least && PlanRules.Typed("99999") == PlanRules.Most
              && PlanRules.Typed(string.Empty) == 0 && PlanRules.Typed("0") == 0 && PlanRules.Typed(null) == 0 && PlanRules.Typed("123456789") == 12345,
            "plan team: a typed pace is its digits, held from 10 to 20,000, and nothing or 0 puts the plan back to the team as it is");
        Check(PlanRules.Typed("450") != 400 && PlanRules.Typed("450") != 500, "plan team twin: a typed pace between two steps is not moved to a step");
        bool steps = PlanRules.WantAt(0) == 0 && PlanRules.ChoiceOf(0) == 0 && PlanRules.Choices == PlanRules.Steps.Length + 1 && PlanRules.WantAt(999) == PlanRules.Most;
        for (int i = 0; i < PlanRules.Steps.Length; i++)
        {
            steps &= PlanRules.WantAt(PlanRules.ChoiceOf(PlanRules.Steps[i])) == PlanRules.Steps[i] && PlanRules.Kept(PlanRules.Steps[i]) == PlanRules.Steps[i]
                     && (i == 0 || PlanRules.Steps[i] > PlanRules.Steps[i - 1]);
        }
        Check(steps && PlanRules.Steps[0] >= PlanRules.Least && PlanRules.Steps[PlanRules.Steps.Length - 1] == PlanRules.Most,
            "plan team: the slider's first choice is the team as it is and every other a step that comes back as itself, rising to the most");
        Check(PlanRules.Above(0) == PlanRules.Steps[0] && PlanRules.Below(PlanRules.Steps[0]) == 0 && PlanRules.Below(0) == 0 && PlanRules.Above(450) == 500 && PlanRules.Below(450) == 400
              && PlanRules.Above(400) == 500 && PlanRules.Below(400) == 300 && PlanRules.Above(PlanRules.Most) == PlanRules.Most,
            "plan team: plus and minus go to the step next to the pace kept, so a typed 450 steps to 500 and to 400, and under the first step is the team as it is");
        Check(PlanRules.Below(450) != 300, "plan team twin: a typed pace does not step past its neighbour");
        var words = new PlainWords();
        ViewSection asTeam = PlanViews.Section(engineers, "Service", words, true), typed = PlanViews.Section(PlanRules.Build(Plan52Input(1600, 0, 0, 80, 450)), "Service", words, true);
        ViewSection stepped = PlanViews.Section(PlanRules.Build(Plan52Input(1600, 0, 0, 80, 500)), "Service", words, true);
        Check(PlanViews.Is(asTeam) && asTeam.Choices.Count == 1 && asTeam.Choices[0].Options.Count == PlanRules.Choices && asTeam.Choices[0].Picked == 0 && asTeam.Choices[0].Slider
              && typed.Choices[0].Picked == PlanRules.ChoiceOf(450) && typed.Choices[0].Options[typed.Choices[0].Picked] == words.Whole(450)
              && stepped.Choices[0].Options[stepped.Choices[0].Picked] == words.Whole(500) && asTeam.Choices[0].Options[PlanRules.ChoiceOf(400)] == words.Whole(400)
              && TechPointsLine(asTeam, "reallife_plan_for_team") != null && TechPointsPair(TechPointsLine(typed, "reallife_plan_for_wanted"), "wanted") == words.Whole(450),
            "plan team: the section's choice stands at the team as it is or at the step nearest a typed pace, showing the typed figure itself, and a line names the pace the figures are for");
        Check(!PlanViews.Is(new ViewSection { TitleKey = "reallife_studio_sec_build" }) && !PlanViews.Is(null), "plan team twin: another section is not taken for a plan");
        Check(PlanViews.Section(engineers, "Service", words, false).Choices.Count == 0, "plan team: a page that only reads the plan gets no choice");
    }

    // ---------------------------------------------------------------- the days to the next release

    // The days the firms' build takes to bring a new product to its launch, with a crew whose seniors leave no debt: the rule run day by day.
    private static int Plan52DaysRun(int focus, int now, Crew c)
    {
        var firm = new Firm { Place = "p", Focus = focus };
        var ff = new FirmsFile { Seed = 3 };
        Product p = FirmsRules.NewProduct(ff, "p", ProductKind.Saas, Segment.Business, 0, "Plan");
        for (int day = 1; day < 5000; day++)
        {
            FirmsRules.Build(firm, p, c, now, 100000, SectorCatalogue.FeaturesMost, SectorRules.ProductBoost(c), focus);
            if (FirmsRules.CanLaunch(p))
            {
                return day;
            }
        }
        return -1;
    }

    private static void TechPlanDays52()
    {
        var c = new Crew { Engineering = 320, Product = 24, Design = 16, Testing = 40, Faults = 150, SeniorShare = 1000 };
        int[] heads = { 40, 2, 3, 5 };
        bool every = true, twin = false;
        long launch = PlanRules.PointsToLaunch(ProductKind.Saas, 0);
        for (int f = 0; f < (int)Focus.Count; f++)
        {
            foreach (int now in new[] { 320, 97, 23 })
            {
                PlanResult r = PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Focus = f, Crew = c, People = heads, Left = launch, Now = now });
                int run = Plan52DaysRun(f, now, c);
                every &= run > 0 && r.DaysNow == run && r.FocusDays[f] == run && r.Reach == now;
                twin |= r.DaysNow + 1 == run;
            }
        }
        Check(every, "plan days: the days to a launch are the days the firms' build takes with the points that reach the product, at every focus (the rule run day by day)");
        Check(!twin, "plan days twin: a day more than the build takes is refused");
        Check(launch == FirmsRules.FeatureCost(0) + FirmsRules.FeatureCost(1) + FirmsRules.FeatureCost(2) && FirmsCatalogue.LaunchFeatures == 3
              && PlanRules.PointsToLaunch(ProductKind.Game, 1) == FirmsCatalogue.GameScope[1],
            "plan days: a new product's launch needs its first three features' points, a game outside a studio its whole size");
        var ff = new FirmsFile { Seed = 3 };
        Product live = Saas(ff, Segment.Business, 7, 100), built = FirmsRules.NewProduct(ff, "p", ProductKind.Saas, Segment.Business, 0, "New");
        live.Progress = 30;
        built.Features = 1;
        built.Progress = 10;
        Product game = FirmsRules.NewProduct(ff, "p", ProductKind.Game, Segment.Consumer, 1, "Game"), gone = Saas(ff, Segment.Business, 7, 100);
        game.Progress = 500;
        gone.Stage = 2;
        Check(PlanRules.PointsLeft(live) == FirmsRules.FeatureCost(7) - 30 && PlanRules.PointsLeft(built) == FirmsRules.FeatureCost(1) + FirmsRules.FeatureCost(2) - 10
              && PlanRules.PointsLeft(game) == FirmsCatalogue.GameScope[1] - 500 && PlanRules.PointsLeft(null) == 0 && PlanRules.PointsLeft(gone) == 0,
            "plan days: the work left is the next feature's on sale, the launch's while being built, the rest of a game's size, and none for a withdrawn product");
        PlanResult faster = PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = c, People = heads, Left = 5000, Now = 160, Wanted = 800 });
        PlanResult debt = PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = c, People = heads, Left = 5000, Now = 160, Debt = 500 });
        PlanResult same = PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = c, People = heads, Left = 5000, Now = 160 });
        Check(faster.DaysWanted > 0 && faster.DaysWanted < faster.DaysNow && debt.DaysNow > same.DaysNow && same.FocusDays[(int)Focus.Features] < same.FocusDays[(int)Focus.Balanced]
              && same.FocusDays[(int)Focus.Quality] > same.FocusDays[(int)Focus.Balanced] && same.FocusDays[(int)Focus.Stability] > same.FocusDays[(int)Focus.Quality],
            "plan days: a bigger planned team is sooner, debt is later, and a focus on features is sooner than balanced, fixing bugs and paying down debt later");
        PlanResult studio = PlanRules.Build(new PlanInput { Kind = ProductKind.Game, Studio = true, Crew = c, People = heads, Left = 9000, Now = 250, Wanted = 800 });
        Check(studio.DaysNow == StudioRules.DaysLeft(9000, 250) && studio.DaysWanted == StudioRules.DaysLeft(9000, 800L * 250 / 400) && studio.Parts != null && studio.Studio,
            "plan days: a studio's game is finished in the work left over the points that go into it, the figure its page names, and the planned team reaches it in the same share");
        Check(studio.DaysNow != StudioRules.DaysLeft(9000, 400), "plan days twin: a game given 250 of the studio's 400 points is not finished as if it had them all");
        PlanResult idle = PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = c, People = heads, Left = 5000, Now = 0, Wanted = 800 });
        Check(idle.DaysNow == 0 && idle.DaysWanted > 0, "plan days: a product no points reach today has no days to name at today's pace, and the planned team's days all the same");
    }

    // ---------------------------------------------------------------- a studio's game

    private static GameDev Plan52Game(long work, long plan) => new GameDev { Plan = plan, Work = work };

    private static StudioCrew Plan52Crew(int e, int d, int p, int t) => new StudioCrew
    {
        Engineering = e, Design = d, Product = p, Testing = t, CraftEngineering = 60, CraftDesign = 60, CraftProduct = 60, CraftTesting = 60, Faults = 30
    };

    // Builds a game to the end on the studio's rules; the day it was finished, or -1.
    private static int Plan52Finish(GameDev g, StudioCrew c)
    {
        for (int day = 0; day < 4000; day++)
        {
            StudioRules.Build(g, c, 1000, day);
            StudioRules.Advance(g, day);
            if (g.Phase >= (int)GamePhase.Ready)
            {
                return day;
            }
        }
        return -1;
    }

    private static void TechPlanGame52()
    {
        int[] mix = PlanRules.GameMix();
        int score = PlanRules.GameScore(mix);
        bool local = true;
        for (int from = 0; from < PlanCraft.Count; from++)
        {
            for (int to = 0; to < PlanCraft.Count; to++)
            {
                if (from != to && mix[from] > 0)
                {
                    var moved = (int[])mix.Clone();
                    moved[from]--;
                    moved[to]++;
                    local &= PlanRules.GameScore(moved) <= score;
                }
            }
        }
        Check(mix[0] + mix[1] + mix[2] + mix[3] == 100 && mix[PlanCraft.Build] > mix[PlanCraft.Design] && mix[PlanCraft.Design] > 20 && local,
            "plan game: the game's mix adds up to 100, engineers the most and designers over a fifth, and no point moved from one craft to another builds the least built part further ("
            + mix[0] + " engineers, " + mix[1] + " designers, " + mix[2] + " product people, " + mix[3] + " testers: the least part at " + score / 10 + "%)");
        Check(PlanRules.GameScore(new[] { 100, 0, 0, 0 }) == 0 && PlanRules.GameScore(new[] { 70, 20, 5, 5 }) < score,
            "plan game twin: a studio of engineers alone leaves a part unbuilt, and a mix short of designers builds its least part less far than the plan's");
        Check(score >= StudioBehind.Mark, "plan game: the plan's own mix ends its least built part above the mark a part is warned under, so a studio that follows the plan is not warned");
        int[] parts = PlanRules.GameParts();
        Check(parts[0] + parts[1] + parts[2] + parts[3] + parts[4] == 100 && parts[(int)GamePart.Art] == StudioCatalogue.PartNeed[(int)GamePart.Art] / 10,
            "plan game: the parts of a game's plan are the catalogue's, of every 100");
        PlanResult r = PlanRules.Build(new PlanInput { Kind = ProductKind.Game, Studio = true, Crew = new Crew { Engineering = 800, Testing = 40 }, People = new[] { 100, 0, 0, 5 }, Now = -1 });
        Check(r.Per100[PlanCraft.Design] == mix[PlanCraft.Design] && r.MorePeople[PlanCraft.Design] > 0 && r.SparePeople[PlanCraft.Build] > 0 && r.ToCraft == PlanCraft.Design
              && r.FocusDays[0] == 0 && r.Parts != null && r.Reach == 840,
            "plan game: a studio of engineers is told how many designers the mix asks for and that engineers are spare; a game has no focus lines");
        PlanResult outside = PlanRules.Build(new PlanInput { Kind = ProductKind.Game, Studio = false, Living = false, Crew = Team(800), People = new[] { 100, 0, 0, 0 }, Left = 4000, Now = 800 });
        Check(outside.Parts == null && !outside.Studio && outside.DaysNow == StudioRules.DaysLeft(4000, PlanRules.FeaturePoints(800, 0, PlanRules.Boost(800, 0, false), 0)),
            "plan game: a game outside a studio is planned by the firms' build rule (its engineers' points at the focus), not by the studio's parts");
        Check(outside.DaysNow != StudioRules.DaysLeft(4000, 800), "plan game twin: its days are not the studio's, which counts every point as work");
    }

    // ---------------------------------------------------------------- the parts a studio leaves behind

    private const int Behind52Work = 160000;

    private static Crew Behind52Crew(int e, int d, int p, int t) => new Crew { Engineering = e, Design = d, Product = p, Testing = t, Faults = 30 };

    private static int Behind52End(GameDev g, int part) => (int)(g.PartDone[part] * 1000 / Math.Max(1L, g.Work * StudioCatalogue.PartNeed[part] / 1000));

    private static PartBehind? Behind52Of(PartBehind[] found, int n, int part)
    {
        for (int i = 0; i < n; i++)
        {
            if (found[i].Part == part)
            {
                return found[i];
            }
        }
        return null;
    }

    // A game nine tenths built with its art at a tenth of its share and every other part as it should stand: too late for any number of designers.
    private static GameDev Behind52Late()
    {
        GameDev late = Plan52Game(Behind52Work, Behind52Work);
        late.Done = (long)Behind52Work * 9 / 10;
        late.Phase = (int)GamePhase.Polish;
        for (int p = 0; p < (int)GamePart.Count; p++)
        {
            late.PartDone[p] = (long)Behind52Work * StudioCatalogue.PartNeed[p] / 1000;
        }
        late.PartDone[(int)GamePart.Art] /= 10;
        late.PartDone[(int)GamePart.Polish] /= 2;
        return late;
    }

    // The things (lines and choices) the plan's section of a studio screen holds; none when the screen has no plan.
    private static int Shape52Things(StudioScreen page)
    {
        foreach (ViewSection s in page.Sections)
        {
            if (PlanViews.Is(s))
            {
                return s.Lines.Count + s.Choices.Count;
            }
        }
        return 0;
    }

    // The most lines the section that says who builds a game holds, over teams of every shape with their games built day by day on the studio's own rules: its two lines of who
    // builds what, a line for each kind of work the studio lacks, and a warning for each part the team will leave behind.
    private static int Shape52MakersMost(out string at)
    {
        int most = 0;
        at = "none";
        int[] heads = { 0, 1, 6, 90 };
        var words = new PlainWords();
        StudioFile f = StudioFileFor(4);
        const int each = 36, work = 16000;
        for (int n = 1; n < heads.Length * heads.Length * heads.Length * heads.Length; n++)
        {
            int e = heads[n % 4], d = heads[n / 4 % 4], p = heads[n / 16 % 4], t = heads[n / 64 % 4];
            var place = new StudioPlace { Place = "p", Name = "Studio", PointsADay = (long)(e + d + p + t) * each, People = e + d + p + t, Crew = Behind52Crew(e * each, d * each, p * each, t * each) };
            Array.Copy(new[] { 0, e, d, p, t, 0 }, place.FeedPeople, 6);
            StudioCrew crew = Plan52Crew(e * each, d * each, p * each, t * each);
            GameDev g = Plan52Game(work, work);
            int step = Math.Max(1, work / (int)Math.Max(1L, place.PointsADay) / 24);
            for (int day = 0; day < 1200 && g.Phase < (int)GamePhase.Ready; day++)
            {
                if (day % step == 0)
                {
                    StudioScreen page = StudioViews.Game(f, g, "Game", place, 1000, 0, day, StudioYear, 0, 0, words);
                    foreach (ViewSection s in page.Sections)
                    {
                        if (s.TitleKey == "reallife_studio_sec_makers" && s.Lines.Count > most)
                        {
                            most = s.Lines.Count;
                            at = e + " engineers, " + d + " designers, " + p + " product people, " + t + " testers on day " + day;
                        }
                    }
                }
                StudioRules.Build(g, crew, 1000, day);
                StudioRules.Advance(g, day);
            }
        }
        return most;
    }

    // A studio's screens hold six sections and eight things a section at most (StudioChecks' ScreenFine, which the studio's own checks hold every screen to): the plan is one section
    // of the concept and of a game being built, so it says the two splits in one line and leaves out what the craft lines and the page's other sections say.
    private static void TechPlanShape52()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var words = new PlainWords();
        StudioFile f = RichStudio();
        Crew crew = Behind52Crew(3600, 200, 80, 120);
        var place = new StudioPlace { Place = StudioPlace, Name = "Kestrel Works", PointsADay = 4000, People = 100, Crew = crew, Want = 800 };
        Array.Copy(new[] { 0, 90, 5, 2, 3, 0 }, place.FeedPeople, 6);
        StudioScreen concept = StudioViews.Concept(f, f.Drafts[0], place, 500, words);
        bool fine = ScreenFine(concept, en, out string why);
        int most = Shape52Things(concept), least = most;
        GameDev game = f.Games[0];
        foreach (int phase in new[] { (int)GamePhase.Pre, (int)GamePhase.Production, (int)GamePhase.Polish })
        {
            game.Phase = phase;
            game.Launched = -1;
            game.Score = -1;
            game.Milestone = -1;
            game.Reported = 0;
            game.CertUntil = 0;
            game.Done = game.Work / 2;
            StudioScreen page = StudioViews.Game(f, game, "Copper Crown", place, 1000, 100, 500, 365, 0, 0, words);
            fine = fine && ScreenFine(page, en, out why);
            most = Math.Max(most, Shape52Things(page));
            least = Math.Min(least, Shape52Things(page));
        }
        Check(fine && most == PlanViews.StudioMost && least >= 7 && PlanViews.StudioMost == 8,
            "plan shape: the concept and a game being built carry the plan as one section of at most eight things, with every text, on screens the studio's own rule passes ("
            + (fine ? "most " + most + ", least " + least : why) + ")");
        // an early access game sells while it is built: the page with the most sections, six with the plan, which is all a studio screen holds
        game.Phase = (int)GamePhase.Production;
        game.Launched = 450;
        game.Early = true;
        game.Score = 70;
        StudioScreen early = StudioViews.Game(f, game, "Copper Crown", place, 1000, 100, 500, 365, 0, 0, words);
        Check(ScreenFine(early, en, out why) && early.Sections.Count == 6 && Shape52Things(early) > 0,
            "plan shape: an early access game being built has the page with the most sections, six with the plan, and it passes the studio's rule (" + early.Sections.Count + ", " + why + ")");
        game.Early = false;
        game.Launched = -1;
        game.Score = -1;
        ViewSection who = null;
        foreach (ViewSection s in concept.Sections)
        {
            who = s.TitleKey == "reallife_studio_sec_makers" ? s : who;
        }
        Check(who != null && who.Lines.Count == 1 && who.Lines[0].Key == "reallife_studio_build_groups" && concept.Sections.IndexOf(who) == concept.Sections.FindIndex(PlanViews.Is) - 1
              && concept.Sections.Count == 5,
            "plan shape: the concept says which roles the plan's four kinds of work are, in the section before the plan, since the plan's own eight things have no room for it");
        int lines = Shape52MakersMost(out string at);
        Check(lines > 5 && lines <= 8, "plan shape: whatever the team and however far the build, the section that warns of parts left behind holds eight lines at most (most " + lines
            + ", for " + at + ")");
        ViewSection service = PlanViews.Section(PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = crew, People = new[] { 90, 5, 2, 3 }, Left = 900, Now = 500, Wanted = 800 }),
            "Kind", words, true);
        ViewSection studio = PlanViews.Section(PlanRules.Build(new PlanInput { Kind = ProductKind.Game, Studio = true, Crew = crew, People = new[] { 90, 5, 2, 3 }, Left = 900, Now = 500, Wanted = 800 }),
            string.Empty, words, true);
        Check(service.Lines.Count + service.Choices.Count > PlanViews.StudioMost && studio.Lines.Count + studio.Choices.Count == PlanViews.StudioMost
              && TechPointsLine(studio, "reallife_plan_thumb") == null && TechPointsLine(service, "reallife_plan_thumb") != null
              && TechPointsPair(TechPointsLine(studio, "reallife_plan_mix_game"), "part_art") == words.Whole(StudioCatalogue.PartNeed[(int)GamePart.Art] / 10)
              && TechPointsPair(TechPointsLine(studio, "reallife_plan_mix_game"), "design") == words.Whole(PlanRules.GameMix()[PlanCraft.Design]),
            "plan shape twin: a product's plan in the Tech app holds more, and the game's one line gives both splits, a part's share beside a craft's");
    }

    // The lines a game's page writes for the parts left behind, and its plan, from the page itself.
    private static List<ViewLine> Behind52Lines(GameDev g, Crew crew, int[] people, out ViewSection plan)
    {
        var place = new StudioPlace { Place = "p", Name = "Studio", PointsADay = 4000, People = 100, Crew = crew };
        Array.Copy(people, place.FeedPeople, people.Length);
        StudioScreen page = StudioViews.Game(StudioFileFor(4), g, "Game", place, 1000, 0, 5, StudioYear, 0, 0, new PlainWords());
        var lines = new List<ViewLine>();
        plan = null;
        foreach (ViewSection s in page.Sections)
        {
            plan = PlanViews.Is(s) ? s : plan;
            for (int i = 0; s.TitleKey == "reallife_studio_sec_makers" && i < s.Lines.Count; i++)
            {
                if (s.Lines[i].Key.StartsWith("reallife_studio_behind", StringComparison.Ordinal))
                {
                    lines.Add(s.Lines[i]);
                }
            }
        }
        return lines;
    }

    private static void TechBehind52()
    {
        const int work = Behind52Work;
        var found = new PartBehind[(int)GamePart.Count];
        int[] people = { 0, 90, 5, 2, 3, 0 };
        // nine engineers in ten: art is fed by five designers only
        Crew crew = Behind52Crew(3600, 200, 80, 120);
        int n = StudioBehind.Find(Plan52Game(work, work), crew, people, 4000, found);
        PartBehind? art = Behind52Of(found, n, (int)GamePart.Art);
        GameDev end = Plan52Game(work, work);
        Plan52Finish(end, Plan52Crew(3600, 200, 80, 120));
        int artEnd = Behind52End(end, (int)GamePart.Art);
        Check(art != null && art.Value.Built == 0 && art.Value.Feeder == (int)Feed.Design && Math.Abs(art.Value.Ends - artEnd) <= 15 && artEnd < 200 && art.Value.More > 0,
            "behind: on the first day of a game built by ninety engineers and five designers, art is named: it will end near " + (art != null ? art.Value.Ends / 10 : -1)
            + "% of its share, and built to the end on the studio's rules it ends at " + artEnd / 10 + "%");
        Check(art == null || Math.Abs(art.Value.Ends + 300 - artEnd) > 15, "behind twin: a forecast three tenths off the built game is refused");
        // with the designers the line names, built to the end: art reaches the mark, and one fewer is forecast short of it
        int more = art != null ? art.Value.More : 0, each = 200 / 5;
        GameDev with = Plan52Game(work, work);
        Plan52Finish(with, Plan52Crew(3600, 200 + more * each, 80, 120));
        var day = new long[(int)Feed.Count];
        day[(int)Feed.Engineering] = 3600;
        day[(int)Feed.Design] = 200 + (more - 1) * each;
        day[(int)Feed.Product] = 80;
        day[(int)Feed.Testing] = 120;
        long share = (long)work * StudioCatalogue.PartNeed[(int)GamePart.Art] / 1000;
        Check(more > 0 && Behind52End(with, (int)GamePart.Art) >= StudioBehind.Mark - 15 && StudioBehind.Ends(Plan52Game(work, work), day, (int)GamePart.Art, share) < StudioBehind.Mark,
            "behind: with the " + more + " more designers the line names, the game built to the end has its art at the mark (" + Behind52End(with, (int)GamePart.Art) / 10
            + "%), and one fewer is forecast short of it");
        // half way through, the same studio: still named, with the part's own figure
        GameDev half = Plan52Game(work, work);
        StudioCrew sc = Plan52Crew(3600, 200, 80, 120);
        for (int d0 = 0; half.Done * 2 < half.Work && d0 < 4000; d0++)
        {
            StudioRules.Build(half, sc, 1000, d0);
            StudioRules.Advance(half, d0);
        }
        n = StudioBehind.Find(half, crew, people, 4000, found);
        art = Behind52Of(found, n, (int)GamePart.Art);
        Check(art != null && art.Value.Built > 0 && art.Value.Built < 150 && Math.Abs(art.Value.Ends - artEnd) <= 15,
            "behind: half way through, art is still named, with what is built of it so far and the same end");
        // the plan's own mix is never warned, from the first day to the last, nor a lean scope built with it
        int[] mix = PlanRules.GameMix();
        Crew planned = Behind52Crew(mix[0] * 40, mix[1] * 40, mix[2] * 40, mix[3] * 40);
        int[] plannedPeople = { 0, mix[0], mix[1], mix[2], mix[3], 0 };
        GameDev even = Plan52Game(work, work);
        StudioCrew evenCrew = Plan52Crew(mix[0] * 40, mix[1] * 40, mix[2] * 40, mix[3] * 40);
        bool quiet = StudioBehind.Find(Plan52Game(work * 7 / 10, work), planned, plannedPeople, 4000, found) == 0;
        int least = 9999;
        var today = new long[(int)Feed.Count];
        for (int k = 0; k < PlanCraft.Count; k++)
        {
            today[k + 1] = mix[k] * 40;
        }
        for (int dd = 0; dd < 400 && even.Phase < (int)GamePhase.Ready; dd++)
        {
            quiet &= StudioBehind.Find(even, planned, plannedPeople, 4000, found) == 0;
            for (int p = 0; p < (int)GamePart.Count; p++)
            {
                least = Math.Min(least, StudioBehind.Ends(even, today, p, (long)work * StudioCatalogue.PartNeed[p] / 1000));
            }
            StudioRules.Build(even, evenCrew, 1000, dd);
            StudioRules.Advance(even, dd);
        }
        Check(quiet && even.Phase >= (int)GamePhase.Ready, "behind: a studio with the plan's mix is not warned on any day of its game (its least part is never forecast under "
            + least / 10 + "%), and a lean scope built with it is not either");
        // every part's forecast on the first day against the game built to the end: a game ten times as long, so that the day a phase ends on is a small share of a part
        GameDev big = Plan52Game((long)work * 10, (long)work * 10);
        var first = new int[(int)GamePart.Count];
        for (int p = 0; p < (int)GamePart.Count; p++)
        {
            first[p] = StudioBehind.Ends(big, today, p, big.Work * StudioCatalogue.PartNeed[p] / 1000);
        }
        Plan52Finish(big, evenCrew);
        int widest = 0;
        for (int p = 0; p < (int)GamePart.Count; p++)
        {
            widest = Math.Max(widest, Math.Abs(first[p] - Behind52End(big, p)));
        }
        Check(big.Phase >= (int)GamePhase.Ready && widest <= 10, "behind: every part's forecast on the first day is where the game built to the end leaves it, the polish phase's half and "
            + "the testers' points in it (widest of the five parts' differences " + widest + " thousandths of a share)");
        // nobody feeds the part: the lines of what the team lacks say it, and this stays silent on it; nobody at all: nothing
        int[] noDesigners = { 0, 95, 0, 2, 3, 0 };
        n = StudioBehind.Find(Plan52Game(work, work), Behind52Crew(3800, 0, 80, 120), noDesigners, 4000, found);
        Check(Behind52Of(found, n, (int)GamePart.Art) == null && StudioBehind.Find(Plan52Game(work, work), Behind52Crew(0, 0, 0, 0), people, 4000, found) == 0
              && StudioBehind.Find(Plan52Game(work, work), crew, people, 0, found) == 0 && StudioBehind.Find(null, crew, people, 4000, found) == 0
              && StudioBehind.Find(Plan52Game(work, work), Behind52Crew(0, 0, 0, 500), people, 4000, found) == 0,
            "behind: a part nobody at the studio feeds is left to the lines that say so, and a game nobody builds gets no warning");
        // too late: nine tenths built with art at a tenth, no number of designers brings it to the mark
        n = StudioBehind.Find(Behind52Late(), crew, people, 4000, found);
        art = Behind52Of(found, n, (int)GamePart.Art);
        Check(art != null && art.Value.More == 0 && art.Value.Built == 100 && n == 1, "behind: nine tenths through with art at a tenth, art alone is named and no number of designers is offered");
        GameDev done = Plan52Game(work, work);
        done.Phase = (int)GamePhase.Ready;
        Check(StudioBehind.Find(done, crew, people, 4000, found) == 0, "behind: a finished game is not warned about");
        Check(StudioBehind.Feeder((int)GamePart.Art) == (int)Feed.Design && StudioBehind.Feeder((int)GamePart.Tech) == (int)Feed.Engineering
              && StudioBehind.Feeder((int)GamePart.Polish) == (int)Feed.Testing && StudioBehind.Feeder((int)GamePart.Design) == (int)Feed.Product
              && StudioBehind.Feeder((int)GamePart.Content) == (int)Feed.Engineering,
            "behind: the role named for a part is the one whose points go into it the most, by the catalogue's splits");
        // the game's page: the warning is a line of the section that says who builds what, and the plan a section of its own with the page's days
        var words = new PlainWords();
        List<ViewLine> lines = Behind52Lines(Plan52Game(work, work), crew, people, out ViewSection plan);
        ViewLine warn = lines.Find(l => l.Key == "reallife_studio_behind_more" && TechPointsPair(l, "part") == StudioViews.PartKey((int)GamePart.Art));
        ViewLine days = plan != null ? TechPointsLine(plan, "reallife_plan_days_game") : null;
        Check(warn != null && warn.Tone == ViewTone.Warn && TechPointsPair(warn, "who") == "reallife_plan_who_1" && TechPointsPair(warn, "mark") == words.Mille(StudioBehind.Mark)
              && TechPointsPair(warn, "makers") == StudioFeeds.MakersKey((int)GamePart.Art) && TechPointsPair(warn, "more") == words.Whole(more),
            "behind: the game's page warns under who builds what, naming the part, the roles that feed it, how many more and the mark");
        Check(days != null && TechPointsPair(days, "now") == words.Whole(StudioRules.DaysLeft(work, 4000)) && TechPointsPair(days, "reach") == words.Whole(4000) && plan.Choices.Count == 1,
            "behind: the same page's plan names the days the build section names, from the points that go into the game");
        List<ViewLine> lateLines = Behind52Lines(Behind52Late(), crew, people, out _);
        Check(lateLines.Count == 1 && lateLines[0].Key == "reallife_studio_behind", "behind: too late for new people, the page's line says so and names no number");
    }

    // ---------------------------------------------------------------- moving roles together

    private static void TechMove52()
    {
        Check(RoleMoveRules.Typed("5", 40) == 5 && RoleMoveRules.Typed("39", 40) == 39 && RoleMoveRules.Typed("40", 40) == 0 && RoleMoveRules.Typed("900", 40) == 0 && RoleMoveRules.Typed("", 40) == 0
              && RoleMoveRules.Typed("x7y", 40) == 7,
            "roles move: a typed number is its digits, one up to the most is that many, the most or more (or none) is all");
        Check(RoleMoveRules.Typed("5", 40) != 40 && RoleMoveRules.Typed("39", 40) != 0, "roles move twin: a typed number below the most is not taken for all");
        bool every = true;
        for (int able = 1; able <= 200; able += able < 60 ? 1 : 35)
        {
            for (int typed = 1; typed < able; typed++)
            {
                every &= RoleMoveRules.Asked(RoleMoveRules.Typed(typed.ToString(), able), able) == typed;
            }
        }
        Check(every, "roles move: any number from 1 to one less than all can be asked for, at every size of firm up to two hundred");
        Check(RoleMoveRules.StepFor(10) == 1 && RoleMoveRules.StepFor(200) == 10 && RoleMoveRules.StepFor(0) == 1, "roles move: the kit's plus and minus step by one in a small firm and by more in a large one");
        string classic = ModSource("Tech/People/RolesApp.Moves.cs"), kit = ModSource("Ui/Work/RolesLive.Moves.cs");
        Check(classic.Contains("box.Slider(\"reallife_roles_move_step_count\", able, _moveCount") && classic.Contains("RoleMoveRules.Typed(text, able)")
              && classic.Contains("GameUi.TextBox.Ask(\"reallife_roles_move_type_placeholder\""), "roles move: the classic page has a slider over every number and a typed number");
        Check(kit.Contains("Id = MoveCount, Value = countAt, Min = 0, Max = able, Step = RoleMoveRules.StepFor(able)") && !kit.Contains("Choice(MoveCount, countAt, countWords)"),
            "roles move: the kit's page has a figure that is stepped and typed, not a list of words");
    }

    // ---------------------------------------------------------------- a product made for the whole market

    // A save as it was written before: the last field of every firm's and product's record left off.
    private static string TechOld52(string text)
    {
        string[] parts = text.Split('~');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].StartsWith("f:", StringComparison.Ordinal) || parts[i].StartsWith("p:", StringComparison.Ordinal))
            {
                string[] records = parts[i].Substring(2).Split(';');
                for (int r = 0; r < records.Length; r++)
                {
                    for (int fields = parts[i][0] == 'f' ? 2 : 1; fields > 0; fields--)   // a firm's pace wanted and, since, its last day at work; a product's whole market choice
                    {
                        int cut = records[r].LastIndexOf('|');
                        records[r] = cut > 0 ? records[r].Substring(0, cut) : records[r];
                    }
                }
                parts[i] = parts[i].Substring(0, 2) + string.Join(";", records);
            }
        }
        return string.Join("~", parts);
    }

    private static void TechWide52()
    {
        TechPointsScene s = TechPointsMakeScene(0, 4000, NicheCatalogue.Headquarters, 0, 0, null);
        SectorMarketDay md = s.File.Markets[SectorRules.MarketOf(s.Licence)];
        bool niche = s.Served != 0 && !ReferenceEquals(s.View, md);
        s.Licence.Wide = true;
        var today = new long[NicheCatalogue.Count];
        today[NicheCatalogue.Headquarters] = 4000;
        var founded = new FoundedFirm { Place = "p", Niche = NicheCatalogue.Headquarters, Fit = 600, Channel = 0 };
        int appeal = s.Appeal, aware = s.Aware;
        Crew crew = s.Whole;
        SectorMarketDay view = NicheRules.Market(new SectorMarketDay(), founded, s.Licence, s.Firm, md, today, null, null, 2, 0, 0, ref appeal, ref aware, ref crew, out int served);
        Check(niche && ReferenceEquals(view, md) && served == 0 && appeal == s.Appeal && aware == s.Aware,
            "wide: a product made for its firm's niche sells into the niche; the same product made for the whole market sells into the whole market, its appeal and awareness untouched");
        s.Licence.Wide = false;
        view = NicheRules.Market(new SectorMarketDay(), founded, s.Licence, s.Firm, md, today, null, null, 2, 0, 0, ref appeal, ref aware, ref crew, out served);
        Check(!ReferenceEquals(view, md) && served != 0, "wide twin: the same product, back in its niche, is sold into it again");
        var f = new FirmsFile { Seed = 3 };
        f.Firms.Add(new Firm { Place = "p", Kind = (int)FirmKind.Software, Want = 450 });
        Product open = FirmsRules.NewProduct(f, "p", ProductKind.Saas, Segment.Consumer, 0, "Open"), closed = FirmsRules.NewProduct(f, "p", ProductKind.Saas, Segment.Business, 0, "Closed");
        open.Wide = true;
        f.Products.Add(open);
        f.Products.Add(closed);
        string written = FirmsStore.Write(f);
        FirmsFile back = FirmsStore.Read(written, out _);
        Check(back.ProductOf(open.Id).Wide && !back.ProductOf(closed.Id).Wide && back.ProductOf(open.Id).Segment == (int)Segment.Consumer && back.FirmAt("p").Want == 450,
            "wide: the choice of the whole market, and a firm's wanted pace (a typed 450), come back from a save");
        string before = TechOld52(written);
        FirmsFile old = FirmsStore.Read(before, out _);
        Check(before.Length < written.Length && !old.ProductOf(open.Id).Wide && old.FirmAt("p").Want == 0 && old.ProductOf(open.Id).Name == "Open" && old.Products.Count == 2 && old.Firms.Count == 1
              && old.ProductOf(closed.Id).Segment == (int)Segment.Business,
            "wide: a save from before the choice loads every product in its niche and every firm with the plan for its team as it is, and loses nothing else");
        Check(back.ProductOf(open.Id).Wide != old.ProductOf(open.Id).Wide, "wide twin: the loaded choice is not the old save's");
        string director = ModSource("Tech/TechDirector.FirmsApp.cs"), founding = ModSource("Tech/TechDirector.Founding.cs"), rules = ModSource("Tech/Founding/NicheRules.cs");
        Check(director.Contains("bool whole = wide && forced >= 0;") && director.Contains("p.Wide = whole;") && founding.Contains("=> !p.Wide && NicheServes(f, SectorRules.MarketOf(p));")
              && rules.Contains("|| f.Niche < 0 || p.Wide)") && ModSource("Tech/Firms/FirmsRepair.cs").Contains("Wide = p.Wide"),
            "wide: the choice is kept with the product only where the firm has a niche, the niche's sale and its rules read it, and a repaired save keeps it");
    }

    // ---------------------------------------------------------------- the sources

    private static void TechSources52()
    {
        string classic = ModSource("Tech/Firms/TechApp.Plan.cs"), kit = ModSource("Ui/Tech/TechLive.Plan.cs"), pages = ModSource("Tech/Firms/TechApp.Pages.cs");
        string live = ModSource("Ui/Tech/TechLive.Products.cs"), studio = ModSource("Tech/Studio/TechApp.Studio.cs"), firmPage = ModSource("Ui/Tech/TechLive.FirmPage.cs");
        Check(classic.Contains("box.Slider(c.LabelKey, last, at, words, pick)") && classic.Contains("PlanRules.Typed(text)") && classic.Contains("\"reallife_plan_type_placeholder\"")
              && kit.Contains("card.Step(TechText.T(c.LabelKey)") && kit.Contains("PlanRules.Below(want)") && kit.Contains("PlanRules.Above(want)") && kit.Contains("PlanRules.Typed(text)")
              && kit.Contains("\"reallife_plan_type_placeholder\""),
            "plan pages: both interfaces set the pace by steps (a slider, a stepper) and by a typed number");
        Check(pages.Contains("WritePlan(box, firm, kind, null, _newScope);") && pages.Contains("WritePlan(box, firm, p.K, p, p.Scope);") && live.Contains("PlanCard(firm, kind, null, _newScope)")
              && live.Contains("PlanCard(firm, p.K, p, p.Scope)"), "plan pages: the new product's page and a product's own page show the plan in both interfaces");
        Check(studio.Contains("if (PlanViews.Is(section))") && studio.Contains("DrawPlan(box, section, place);") && firmPage.Contains("if (PlanViews.Is(section))")
              && firmPage.Contains("return PlanCard(section, place);"), "plan pages: a studio's concept and game pages draw their plan as the product pages do, in both interfaces");
        Check(studio.Contains("box.Slider(c.LabelKey, count - 1,") && !studio.Contains("box.Slider(c.LabelKey, count,"),
            "plan pages: the classic studio page's sliders end at their last option (they had a dead notch past it)");
        Check(pages.Contains("_newWide = false;") && live.Contains("_newWide = false;") && pages.Contains("\"reallife_tech_product_wide\"") && live.Contains("\"reallife_tech_product_wide\"")
              && pages.Contains("\"reallife_tech_new_made_for\"") && live.Contains("\"reallife_tech_new_made_for\""),
            "wide pages: both interfaces offer the choice, say it on the product's page, and start the next product in the firm's industry again");
        Check(pages.Contains("TechText.SegmentLimit(") && live.Contains("TechText.SegmentLimit("), "limit: both interfaces say plainly if the customer figure is a hard limit");
        string views = ModSource("Tech/Studio/StudioViews.cs");
        Check(views.Contains("StudioBehind.Find(g, s.Crew, s.FeedPeople, points, BehindParts)") && views.Contains("Plan(v, s, mine, s.PointsADay, fmt);")
              && views.Contains("Plan(v, s, Math.Max(0L, g.Work - g.Done), points + partner, fmt, partner);"),
            "studio pages: the concept and the game's page hand the plan the page's own points a day, a partner's with them, and who makes the game stays the studio's own");
        string venture = ModSource("Tech/Venture/TechApp.Venture.cs"), ventureKit = ModSource("Ui/Tech/TechLive.Venture.cs");
        Check(!venture.Contains("s.Burn, s.Mrr)") && !ventureKit.Contains("s.Burn, s.Mrr)") && venture.Contains("VentureRules.Shown(s, known)") && ventureKit.Contains("VentureRules.Shown(s, known)"),
            "income pages: a startup's revenue and runway are the same figures in both interfaces, at the option");
        Check(ModSource("Tech/Firms/SegmentRules.cs").Contains("MonthAfter = TechProfitRules.Of(p.K, kept *")
              && ModSource("Tech/Sector/SectorRules.Desk.cs").Contains("r.Income = TechProfitRules.Of(p.K, (long)SectorCatalogue.BigDeal")
              && ModSource("Tech/Rivals/RivalryRules.Bake.cs").Contains("NicheRules.IsAi(market) ? TechProfitRules.Ai : TechProfitRules.Other"),
            "income pages: a move's forecast, a big customer's own feature and a bake-off's value are takings at the option too");
    }

    // ---------------------------------------------------------------- the texts

    // The first line of a section whose text a language lacks or whose text has a placeholder the line does not fill; null when every line reads whole.
    private static string Texts52Missing(ViewSection sec, Dictionary<string, string> words)
    {
        for (int i = 0; i < sec.Lines.Count; i++)
        {
            ViewLine line = sec.Lines[i];
            if (!words.TryGetValue(line.Key, out string text) || string.IsNullOrEmpty(text))
            {
                return line.Key;
            }
            foreach (string holder in TechPlanHolders(text))
            {
                if (TechPointsPair(line, holder) == null)
                {
                    return line.Key + " {" + holder + "}";
                }
            }
        }
        return null;
    }

    private static void TechTexts52()
    {
        var words = new PlainWords();
        var sections = new List<ViewSection>();
        Crew crew = Behind52Crew(3600, 200, 80, 120);
        int[] heads = { 90, 5, 2, 3 }, people = { 0, 90, 5, 2, 3, 0 };
        foreach (ProductKind kind in new[] { ProductKind.Saas, ProductKind.App, ProductKind.Licence, ProductKind.Model, ProductKind.Game })
        {
            for (int w = 0; w < 2; w++)
            {
                sections.Add(PlanViews.Section(PlanRules.Build(new PlanInput { Kind = kind, Living = w == 0, Crew = crew, People = heads, Left = 900, Now = 500, Wanted = w * 800 }), "Kind", words, true));
            }
        }
        sections.Add(PlanViews.Section(PlanRules.Build(new PlanInput { Kind = ProductKind.Game, Studio = true, Crew = crew, People = heads, Left = 900, Now = 500 }), string.Empty, words, true));
        sections.Add(PlanViews.Section(PlanRules.Build(new PlanInput { Kind = ProductKind.Game, Studio = true, Crew = new Crew(), Left = 900, Now = 0, Wanted = 300 }), string.Empty, words, true));
        sections.Add(PlanViews.Section(PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = new Crew(), Left = 156, Now = 0 }), "Kind", words, true));
        sections.Add(PlanViews.Section(PlanRules.Build(new PlanInput { Kind = ProductKind.Saas, Living = true, Crew = crew, People = heads, Left = 156, Now = 0, Wanted = 800 }), "Kind", words, true));
        var behind = new ViewSection { TitleKey = "reallife_studio_sec_makers" };
        behind.Lines.AddRange(Behind52Lines(Plan52Game(Behind52Work, Behind52Work), crew, people, out _));
        behind.Lines.AddRange(Behind52Lines(Behind52Late(), crew, people, out _));
        sections.Add(behind);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (ViewSection sec in sections)
        {
            foreach (ViewLine line in sec.Lines)
            {
                seen.Add(line.Key);
            }
        }
        string[] every =
        {
            "reallife_plan_mix_service", "reallife_plan_mix_game", "reallife_plan_for_wanted", "reallife_plan_for_team", "reallife_plan_for_hundred",
            "reallife_plan_craft_short", "reallife_plan_craft_met", "reallife_plan_craft_spare", "reallife_plan_move", "reallife_plan_days", "reallife_plan_days_none", "reallife_plan_days_game",
            "reallife_plan_days_game_none", "reallife_plan_focus", "reallife_plan_focus_days", "reallife_plan_thumb", "reallife_plan_note_service", "reallife_plan_note_model",
            "reallife_plan_note_game", "reallife_studio_behind", "reallife_studio_behind_more"
        };
        string unseen = null;
        foreach (string key in every)
        {
            unseen = unseen ?? (seen.Contains(key) ? null : key);
        }
        Check(unseen == null, "texts: the cases read here write every line the plan and the part warnings have" + (unseen != null ? " (not written: " + unseen + ")" : string.Empty));
        string[] plain =
        {
            "reallife_plan_sec", "reallife_plan_label_wanted", "reallife_plan_want_team", "reallife_plan_button_type", "reallife_plan_type_placeholder", "reallife_plan_craft_0", "reallife_plan_craft_1",
            "reallife_plan_craft_2", "reallife_plan_craft_3", "reallife_plan_who_0", "reallife_plan_who_1", "reallife_plan_who_2", "reallife_plan_who_3", "reallife_roles_move_type",
            "reallife_roles_move_type_placeholder", "reallife_tech_profit_ai", "reallife_tech_profit_other", "reallife_opt_tip_tech_profit_ai", "reallife_opt_tip_tech_profit_other",
            "reallife_tech_new_made_for", "reallife_tech_new_made_niche", "reallife_tech_new_made_wide", "reallife_tech_new_wide_note", "reallife_tech_product_wide",
            "reallife_tech_segment_means_consumer_live", "reallife_tech_segment_means_business_live", "reallife_tech_segment_means_enterprise_live", "reallife_tech_segment_limit_soft",
            "reallife_tech_segment_limit_hard", "reallife_guide_tech_segment_live", "reallife_guide_tech_limit_soft", "reallife_guide_tech_limit_hard", "reallife_guide_tech_more"
        };
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> text = LocaleFile(code);
            string missing = null;
            foreach (ViewSection sec in sections)
            {
                missing = missing ?? Texts52Missing(sec, text);
            }
            foreach (string key in plain)
            {
                missing = missing ?? (text.TryGetValue(key, out string held) && !string.IsNullOrEmpty(held) ? null : key);
            }
            Check(missing == null, "texts (" + code + "): every line of the plan at every kind of product, the part warnings and the pages' labels have their text, with no placeholder left unfilled"
                + (missing != null ? ": " + missing : string.Empty));
        }
        Dictionary<string, string> en = LocaleFile("en");
        var twin = new ViewSection { TitleKey = "x" };
        twin.Lines.Add(new ViewLine { Key = "reallife_plan_mix_game", Pairs = new[] { "build", "1" } });
        Check(Texts52Missing(twin, en) != null, "texts twin: a line that does not fill its text's placeholders is refused");
        bool live = en.TryGetValue("reallife_tech_segment_means_consumer_live", out string consumer) && consumer.Contains("{now}") && !consumer.Contains("{market}")
                    && en.TryGetValue("reallife_tech_segment_limit_soft", out string soft) && soft.Contains("{now}") && en.TryGetValue("reallife_tech_segment_limit_hard", out string hard)
                    && hard.Contains("{market}") && en.TryGetValue("reallife_guide_tech_segment_live", out string guide) && guide.Contains("{now}") && !guide.Contains("{market}");
        Check(live, "texts: with the tech markets on the customer figure is today's buyers and the line says it is no hard limit; with them off it is the fixed limit and the line says so");
        Check(en.TryGetValue("reallife_guide_tech_more", out string more) && more.Contains("{least}") && more.Contains("{most}") && more.StartsWith("- ", StringComparison.Ordinal)
              && ModSource("Tech/TechGuide.cs").Contains("\"reallife_guide_tech_more\", \"least\", Whole(TechProfitRules.Least), \"most\", Whole(TechProfitRules.Most)"),
            "texts: the Guide's tech page carries the plan, the whole market and the income options in its products' bullets, with the options' range as facts");
        Check(en.TryGetValue("reallife_guide_studio", out string studioGuide) && studioGuide.Contains(StudioBehind.Mark / 10 + "%"),
            "texts: the Guide's game studio page names the share of its own a part is warned under, the rule's own figure");
    }

    // The options page's own rules for a row (CatalogueCheck holds them in the full gate; held here too so the two new rows are known good before it runs): a label of at most nine
    // words and sixty characters with no full stop, a tip of at most thirty-two words and 190 characters that ends with one, and no word that begins "rent" in either or in the row's
    // search words (the search for "rent" must find the eleven rows it finds today).
    private static void TechOptionWords52()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string tree = ModSource("Meta/OptionsTree.cs");
        foreach (string id in new[] { "tech_profit_ai", "tech_profit_other" })
        {
            string label = en.TryGetValue("reallife_" + id, out string l) ? l : string.Empty, tip = en.TryGetValue("reallife_opt_tip_" + id, out string t) ? t : string.Empty;
            int row = tree.IndexOf(".Also(\"" + id + "\", \"", StringComparison.Ordinal);
            string search = row >= 0 ? tree.Substring(row, tree.IndexOf(')', row) - row) : string.Empty;
            Check(label.Length > 0 && label.Length <= 60 && Options52Words(label) <= 9 && !label.EndsWith(".", StringComparison.Ordinal) && tip.Length > 0 && tip.Length <= 190
                  && Options52Words(tip) <= 32 && tip.EndsWith(".", StringComparison.Ordinal) && search.Length > 0,
                "option words: the row " + id + " has a label and a tip within the options page's limits, and search words of its own");
            Check(!Options52Starts(label, "rent") && !Options52Starts(tip, "rent") && !Options52Starts(search, "rent") && !Options52Starts(tip, "feature") && !Options52Starts(label, "feature")
                  && !Options52Starts(tip, "tier") && !Options52Starts(tip, "pool") && !Options52Starts(tip, "director") && !Options52Starts(tip, "finish") && !Options52Starts(tip, "toggle"),
                "option words: the row " + id + " uses no word the options page keeps for other rows or refuses");
        }
        Check(Options52Starts("Rental income (%)", "rent") && !Options52Starts("Apparent income", "rent") && Options52Words("AI lab income (%)") == 4,
            "option words twin: a word that begins with the letters is found, one that only holds them is not");
    }

    private static int Options52Words(string text) => text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;

    // Whether a word of a text begins with the letters given (as the options page's search matches).
    private static bool Options52Starts(string text, string start)
    {
        string lower = text.ToLowerInvariant();
        for (int i = lower.IndexOf(start, StringComparison.Ordinal); i >= 0; i = lower.IndexOf(start, i + 1, StringComparison.Ordinal))
        {
            if (i == 0 || !char.IsLetterOrDigit(lower[i - 1]))
            {
                return true;
            }
        }
        return false;
    }
}
