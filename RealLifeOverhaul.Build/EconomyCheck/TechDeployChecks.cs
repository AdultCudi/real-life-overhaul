using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

// Products at work for clients, stage 1 (the offers, signing and pay), 15 Dec 2026. The catalogue and its briefs, the four marks and the offer line, the day's offers and their caps,
// the three ways to be paid and the pilot and exclusive terms, a deal's day (drift, support, the floor, the renewal, a withdrawn product), the pages, the save and the sources.
// Run alone with --techdeploy.
internal static partial class Program
{
    private static void TechDeploy()
    {
        DepCatalogue();
        DepMarksAndFit();
        DepOffers();
        DepOfferRoom();
        DepPay();
        DepDay();
        DepIncome();
        DepPages();
        DepSave();
        DepSources();
        DepStage2();   // the effects on the client and the rival side (TechDeployChecks.Rivals.cs)
        DepStage3();   // failure: the attacks, the call, the suits and the month list (TechDeployChecks.Failure.cs)
        DepMend();     // what the review found: money across a renewal, never-signed offers, the desk's offer, the tests (TechDeployChecks.Mend.cs)
    }

    // ---------------------------------------------------------------- the parts the checks build

    private static Product DepProduct(int id = 1, ProductKind kind = ProductKind.Saas, Segment segment = Segment.Enterprise, int features = 12, int tier = 1, string place = "f~1")
    {
        return new Product { Id = id, Place = place, Name = "Sales assistant", Kind = (int)kind, Segment = (int)segment, Stage = 1, Features = features, Tier = tier, LastRelease = 1 };
    }

    private static DeployMarks DepMarks(int a, int r, int s, int p) => new DeployMarks { Accuracy = a, Reliability = r, Security = s, Price = p };

    // Marks that meet every need of every brief with room to spare.
    private static DeployMarks DepStrong() => DepMarks(1000, 1000, 900, 1000);

    private static DeployInput DepInput(Product p, Firm f, DeployMarks m, int selling = 0) => new DeployInput { P = p, Firm = f, Marks = m, Selling = selling };

    private static Firm DepFirm(FirmKind kind = FirmKind.Software, int reputation = 500, string place = "f~1") => new Firm { Place = place, Kind = (int)kind, Reputation = reputation, Name = "Firm" };

    // A deal signed at day 100 for a product with the marks given: one pass through the real Offers/Sign rules.
    private static Deployment DepSigned(DeployFile f, DeployInput input, DeployBrief brief, DeployForm form, bool exclusive, bool pilot, int day = 100, int cycle = 1)
    {
        Deployment d = DepOffer(f, input, brief, day);
        DeployRules.Sign(f, d, form, exclusive, pilot, input.Marks, day, cycle, input.Firm);
        return d;
    }

    private static Deployment DepOffer(DeployFile f, DeployInput input, DeployBrief brief, int day, DeployClass cls = DeployClass.Listed, int size = 1)
    {
        var d = new Deployment
        {
            Id = f.Next(), Place = input.P.Place, ProductId = input.P.Id, Class = (int)cls, Size = size, Client = brief.Class == DeployClass.Department ? brief.Id : 1, ClientName = brief.Class == DeployClass.Department ? brief.Name : "Northgate Retail",
            Brief = brief.Id, Stage = (int)DeployStage.Offered, Offered = day, OfferEnd = day + DeployCatalogue.OfferDays, Lag = DeployRules.LagOf(cls), Marks0 = input.Marks, Perf0 = DeployRules.Perf0(input.Marks, brief)
        };
        d.Perf = d.Perf0;
        d.Value = DeployRules.ValueOf(cls, size, input.P.Tier, d.Perf0, brief);
        f.Deals.Add(d);
        return d;
    }

    private static DeployBrief DepBrief(DeployLane lane, DeployClass cls = DeployClass.Listed) => DeployCatalogue.Briefs.First(b => b.Lane == lane && b.Class == cls);

    // ---------------------------------------------------------------- the catalogue and its words

    private static void DepCatalogue()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var ids = new HashSet<int>();
        var names = new HashSet<string>();
        bool unique = true, ranges = true, words = true, pools = true, kinds = true, weights = true, tidy = true;
        int trade = 0, dept = 0, lift = 0, shield = 0;
        foreach (DeployBrief b in DeployCatalogue.Briefs)
        {
            unique &= ids.Add(b.Id) && b.Id >= 1001 && DeployCatalogue.BriefOf(b.Id) == b;
            ranges &= b.Need.Length == (int)DeployMark.Count;
            for (int k = 0; k < b.Need.Length; k++)
            {
                ranges &= b.Need[k] >= 0 && b.Need[k] <= 1000;
            }
            ranges &= b.UpMax > 0 && b.UpMax <= 80 && b.Scale >= 800 && b.Scale <= 1300;
            kinds &= b.Kinds != 0 && (b.Kinds & ~DeployCatalogue.AllKinds) == 0 && (b.Kinds & (1 << (int)ProductKind.Game)) == 0 && (b.Kinds & (1 << (int)ProductKind.App)) == 0;
            int sum = 0;
            for (int k = 0; k < (int)DeployMark.Count; k++)
            {
                sum += b.Weight(k);
            }
            weights &= sum == 1000;
            words &= en.TryGetValue(b.Key, out string said) && said.Length >= 60 && said.Length <= 330 && en.TryGetValue(b.TagKey, out string tag) && tag.Length >= 5 && tag.Length <= 48;
            if (en.TryGetValue(b.Key, out string t))
            {
                tidy &= t.IndexOf('—') < 0 && t.IndexOf('–') < 0 && !t.Contains(" - ") && !t.Contains("!") && !t.Contains(";") && !t.Contains("{") && char.IsUpper(t[0]) && t.EndsWith(".", StringComparison.Ordinal);
            }
            if (b.Class == DeployClass.Department)
            {
                dept++;
                pools &= !string.IsNullOrEmpty(b.Name) && b.Trade == ClientTrade.None && names.Add(b.Name) && b.Id >= 1101;
            }
            else
            {
                trade++;
                CompanyDef[] pool = ClientFilter.Pool(b.Trade);
                pools &= string.IsNullOrEmpty(b.Name) && b.Id < 1101 && pool.Length > 0 && pool.Any(c => (int)DeployCatalogue.SizeOf(c.Size) >= b.SizeLeast);
                foreach (CompanyDef c in pool)
                {
                    pools &= ClientFilter.Allows(c) && !c.Holding && !c.Pipeline && c.Sector != MarketSector.Software && c.Trade != "webdevelopment" && c.Trade != "graphicdesign";
                }
            }
            lift += b.Lane == DeployLane.Lift ? 1 : 0;
            shield += b.Lane == DeployLane.Shield ? 1 : 0;
        }
        Check(unique && ids.Count == 40 && trade == 26 && dept == 14, "deploy: the " + ids.Count + " briefs have their own numbers from 1001 (" + trade + " trade, " + dept + " department) and are found by number");
        Check(ranges && kinds && weights, "deploy: every need is 0 to 1000, every brief takes only services, licences and models, and each lane's weights add up to 1000");
        Check(pools, "deploy: every trade brief has a pool of listed companies that is never a software, web or design company or a holding, and every department has its own name");
        Check(words && tidy, "deploy: every brief has its words in the client's voice and its tag, in plain British English with no dash, exclamation mark or semicolon");
        Check(lift >= 15 && shield >= 15 && DeployCatalogue.Weights.Length == (int)DeployLane.Count, "deploy: both lanes have many briefs (" + lift + " lift, " + shield + " shield)");
        // every text the new code names is a text of the mod; every notice fits a notification
        int missing = 0, longNotes = 0;
        string first = string.Empty;
        foreach (string src in DepSourceFiles(@"Tech\Deploy").Concat(DepSourceFiles(@"Tech", "TechDirector.Deploy*.cs")).Concat(DepSourceFiles(@"Ui\Tech", "TechLive.Deploy.cs"))
                     .Concat(DepSourceFiles(@"Wiring", "Wiring.DeployLinks.cs")))
        {
            foreach (Match m in Regex.Matches(src, "\"(reallife_dep_[a-z0-9_]+)\""))
            {
                if (!en.ContainsKey(m.Groups[1].Value))
                {
                    missing++;
                    first = first.Length == 0 ? m.Groups[1].Value : first;
                }
            }
        }
        foreach (KeyValuePair<string, string> kv in en)
        {
            if (kv.Key.StartsWith("reallife_dep_note_", StringComparison.Ordinal) || kv.Key.StartsWith("reallife_dep_desk_signed", StringComparison.Ordinal))
            {
                longNotes += kv.Value.Length > 240 ? 1 : 0;
            }
        }
        Check(missing == 0 && longNotes == 0 && en.ContainsKey("reallife_opt_tip_tech_deployments") && en["reallife_opt_tip_tech_deployments"].Split(' ').Length <= 32 && en["reallife_opt_tip_tech_deployments"].Length <= 190,
            "deploy: every text key the code names is in en.json (" + (missing == 0 ? "none missing" : first) + "), no notice is over 240 characters and the option's tip is within 32 words");
        // the texts follow the rules of the mod's English
        int bad = 0;
        foreach (KeyValuePair<string, string> kv in en)
        {
            if (kv.Key.StartsWith("reallife_dep_", StringComparison.Ordinal))
            {
                string v = kv.Value;
                bad += v.IndexOf('—') >= 0 || v.IndexOf('–') >= 0 || v.Contains(" - ") || v.Contains("!") || v.Contains(";") ? 1 : 0;
            }
        }
        Check(bad == 0, "deploy: no text of the feature has a dash, an exclamation mark or a semicolon (" + bad + ")");
    }

    // ---------------------------------------------------------------- the four marks, the fit and the offer line

    private static void DepMarksAndFit()
    {
        // a mark that meets a need exactly is a fit of 1000; no need is met whole; a mark has no more credit than 1.4 times
        Check(DeployRules.FitOf(700, 700) == 1000 && DeployRules.FitOf(0, 700) == 0 && DeployRules.FitOf(500, 0) == 1000 && DeployRules.FitOf(5000, 700) == DeployCatalogue.Fit
              && DeployRules.FitOf(-5, 700) == 0, "deploy: a mark that meets its need is a fit of 1000, none is none, a need of nothing is met, and the credit stops at 1.4");
        bool meets = true, monotone = true, cap = true;
        foreach (DeployBrief b in DeployCatalogue.Briefs)
        {
            DeployMarks exact = DepMarks(b.Need[0], b.Need[1], b.Need[2], b.Need[3]);
            meets &= DeployRules.Perf0(exact, b) == 1000 && DeployRules.Meets(exact, b);
            for (int k = 0; k < (int)DeployMark.Count; k++)
            {
                int last = -1;
                for (int v = 0; v <= 2000; v += 25)
                {
                    DeployMarks m = exact;
                    switch (k)
                    {
                        case 0: m.Accuracy = v; break;
                        case 1: m.Reliability = v; break;
                        case 2: m.Security = v; break;
                        default: m.Price = v; break;
                    }
                    int perf = DeployRules.Perf0(m, b);
                    monotone &= perf >= last;
                    last = perf;
                    cap &= perf >= 0 && perf <= DeployCatalogue.Fit;
                }
            }
        }
        Check(meets && monotone && cap, "deploy: a product that meets every need of every brief exactly rates 1000, the rating never falls as a mark rises and never passes 1.4");
        // the offer line: every mark at 70 per cent of its need; a mark one under it gets no offer; a line lowered to 60 per cent would offer
        bool line = true, lowered = true, nearest = true;
        foreach (DeployBrief b in DeployCatalogue.Briefs)
        {
            for (int k = 0; k < (int)DeployMark.Count; k++)
            {
                if (b.Need[k] <= 0)
                {
                    continue;
                }
                int ok = (int)Math.Ceiling(b.Need[k] * DeployCatalogue.OfferFitLeast / 1000.0);
                DeployMarks at = DepMarks(b.Need[0], b.Need[1], b.Need[2], b.Need[3]);
                DeployMarks under = at;
                Set(ref at, k, ok);
                Set(ref under, k, ok - 1);
                int fitUnder = DeployRules.FitOf(ok - 1, b.Need[k]);
                line &= DeployRules.Meets(at, b) && !DeployRules.Meets(under, b) && DeployRules.Short(under, b) == k && fitUnder < DeployCatalogue.OfferFitLeast;
                lowered &= DeployRules.FitOf(ok - 1, b.Need[k]) >= 600 ? true : b.Need[k] < 10;   // the negative control: a 600 line would take this mark
                nearest &= DeployRules.Nearest(under, b) == fitUnder;
            }
        }
        Check(line && nearest && DeployCatalogue.OfferFitLeast == 700, "deploy: an offer is made only when every mark is 70 per cent of its need, and the mark that falls short is the one the page names");
        Check(lowered, "deploy: the offer line check can fail (a product one mark under the line would be offered by a line at 60 per cent)");
        // the marks from a product and its firm
        Product p = DepProduct(features: 12);
        var crew = new Crew { Security = 640 };
        DeployMarks mk = DeployRules.Marks(p, crew, 12, 1000);
        Check(mk.Security == 640 && mk.Reliability == SectorRules.Soundness(p.Bugs, FirmsRules.Allowance(p)) && mk.Accuracy == Math.Min(1500, SectorRules.FeatureAppeal(12, 12)) && mk.Price == SectorRules.PriceAppeal(1, 1000)
              && DeployRules.Marks(p, new Crew { Security = 5000 }, 12, 1000).Security == 1000 && DeployRules.Marks(p, crew, 0, 0).Accuracy <= 1500,
            "deploy: the four marks are the product's features against the market's, its soundness, its firm's security posture and its price against the going price");
        Product more = DepProduct(features: 30), bugged = DepProduct(features: 12);
        bugged.Bugs = 40;
        Check(DeployRules.Marks(more, crew, 12, 1000).Accuracy > mk.Accuracy && DeployRules.Marks(bugged, crew, 12, 1000).Reliability < mk.Reliability
              && DeployRules.Marks(DepProduct(tier: 2), crew, 12, 1000).Price < DeployRules.Marks(DepProduct(tier: 0), crew, 12, 1000).Price,
            "deploy: more features give a higher Accuracy, more bugs a lower Reliability, a dearer price a lower Price");
        // the value of a deal at the usual price is its class's base; the whole range stays near it
        bool value = true;
        foreach (DeployBrief b in DeployCatalogue.Briefs)
        {
            for (int tier = 0; tier <= 2; tier++)
            {
                for (int size = 0; size < (int)DeploySize.Count; size++)
                {
                    DeployClass cls = b.Class == DeployClass.Department ? DeployClass.Department : DeployClass.Listed;
                    long bas = DeployRules.BaseOf(cls, size), v = DeployRules.ValueOf(cls, size, tier, 1000, b);
                    value &= v >= bas * 4 / 10 && v <= bas * 2;
                    value &= DeployRules.ValueOf(cls, size, tier, 1000, b) >= DeployRules.ValueOf(cls, size, tier, 0, b);
                }
            }
        }
        DeployBrief usual = DeployCatalogue.BriefOf(1001);
        long usualValue = DeployRules.ValueOf(DeployClass.Listed, (int)DeploySize.Mid, 1, 1000, usual);
        Check(value && usualValue == DeployCatalogue.ListedBase[1] * usual.Scale / 1000 && DeployRules.BaseOf(DeployClass.Own, 0) == DeployCatalogue.OwnValue,
            "deploy: a deal's value is its class's base at the usual price and a rating of 1000, held between 0.4 and 2 of it by tier, rating and the brief's scale");
    }

    private static void Set(ref DeployMarks m, int k, int v)
    {
        switch (k)
        {
            case 0: m.Accuracy = v; break;
            case 1: m.Reliability = v; break;
            case 2: m.Security = v; break;
            default: m.Price = v; break;
        }
    }

    // ---------------------------------------------------------------- the day's offers and their caps

    // The days of offers and lapses a firm's product goes through; every deal ever made is kept in <paramref name="seen"/>, as the file drops the closed ones after a month.
    private static List<DeployNote> DepRun(DeployFile f, DeployInput input, int from, int days, int govHold = 0, List<Deployment> seen = null)
    {
        var notes = new List<DeployNote>();
        var inputs = new List<DeployInput> { input };
        int next = f.NextId;
        for (int day = from; day < from + days; day++)
        {
            DeployRules.Offers(f, inputs, null, day, govHold, notes);
            for (int i = 0; seen != null && i < f.Deals.Count; i++)
            {
                if (f.Deals[i].Id >= next)
                {
                    seen.Add(f.Deals[i]);
                }
            }
            next = f.NextId;
            DeployRules.Lapse(f, day, notes);
        }
        return notes;
    }

    private static string DepFingerprint(DeployFile f)
    {
        var s = new System.Text.StringBuilder();
        foreach (Deployment d in f.Deals)
        {
            s.Append(d.Id).Append(':').Append(d.Brief).Append(':').Append(d.Client).Append(':').Append(d.Offered).Append(':').Append(d.Value).Append(':').Append(d.Stage).Append(';');
        }
        return s.ToString();
    }

    // The file's room is shared among the firms (cross review round 2, life-4): the day's offers fill it to OffersRoom, never past, and with room for one record a day no firm is always the one who gets it.
    private static void DepOfferRoom()
    {
        var list = new List<DeployInput>();
        for (int i = 1; i <= 6; i++)
        {
            Firm firm = DepFirm(FirmKind.Consultancy, 1000, "f~" + i);
            list.Add(DepInput(DepProduct(100 + i, ProductKind.Saas, Segment.Enterprise, 18, 1, "f~" + i), firm, DepStrong(), 4));
        }
        var brief = DeployCatalogue.Briefs.First(b => b.Class == DeployClass.Listed);
        var g = new DeployFile { Seed = 91 };
        for (int i = 1; i < DeployCatalogue.OffersRoom; i++)
        {
            Deployment filler = DepAtWork(g.Next(), brief, DeployClass.Listed);
            filler.Place = "f~0";
            filler.ProductId = 1;
            g.Deals.Add(filler);
        }
        var got = new int[7];
        var notes = new List<DeployNote>();
        for (int day = 1; day <= 4000; day++)
        {
            DeployRules.Offers(g, list, null, day, 0, notes);
            while (g.Deals.Count > DeployCatalogue.OffersRoom - 1)
            {
                Deployment offered = g.Deals[g.Deals.Count - 1];
                got[int.Parse(offered.Place.Substring(2))]++;
                g.Deals.RemoveAt(g.Deals.Count - 1);
            }
        }
        int most = 0, least = int.MaxValue;
        for (int i = 1; i <= 6; i++)
        {
            most = Math.Max(most, got[i]);
            least = Math.Min(least, got[i]);
        }
        Check(least > 0 && most * 10 <= least * 13, "deploy: with room for one record a day the file's room is shared, the first firm of the file is not always the one to get it (offers for the six firms: " + string.Join(", ", got.Skip(1)) + ")");
        g.Deals.Add(DepAtWork(g.Next(), brief, DeployClass.Listed));
        int before = g.Deals.Count;
        for (int day = 5000; day < 5400; day++)
        {
            DeployRules.Offers(g, list, null, day, 0, notes);
        }
        Check(before == DeployCatalogue.OffersRoom && g.Deals.Count == before && DeployCatalogue.OffersRoom > DeployCatalogue.Most && DeployCatalogue.OffersRoom < DeployCatalogue.Most * 2,
            "deploy: a file full to " + DeployCatalogue.OffersRoom + " records takes no more offers, and the room kept back for renewals is between " + DeployCatalogue.Most + " and twice that");
        Dictionary<string, string> en = LocaleFile("en");
        var fullCard = new List<ViewLine>();
        DeployViews.Card(fullCard, DepProduct(features: 20), DepFirm(FirmKind.Consultancy, 1000), DepStrong(), g, 5400, new PlainWords());
        g.Deals.RemoveAt(g.Deals.Count - 1);
        var roomCard = new List<ViewLine>();
        DeployViews.Card(roomCard, DepProduct(features: 20), DepFirm(FirmKind.Consultancy, 1000), DepStrong(), g, 5400, new PlainWords());
        Check(fullCard.Any(l => l.Key == "reallife_dep_card_full" && l.Pairs.Contains("room")) && roomCard.All(l => l.Key != "reallife_dep_card_full")
              && en.TryGetValue("reallife_dep_card_full", out string fullText) && fullText.Contains("{room}"),
            "deploy: with the firms' books full a product's card says so, and with one place free it does not");
    }

    private static void DepOffers()
    {
        Firm firm = DepFirm(FirmKind.Consultancy, 700);
        Product p = DepProduct(features: 18);
        DeployInput input = DepInput(p, firm, DepStrong(), 4);
        // the same seed and days give the same offers, twice over; another seed gives others
        var a = new DeployFile { Seed = 77 };
        var b = new DeployFile { Seed = 77 };
        var c = new DeployFile { Seed = 78 };
        DepRun(a, input, 1, 400);
        DepRun(b, input, 1, 400);
        DepRun(c, input, 1, 400);
        Check(a.Deals.Count > 0 && DepFingerprint(a) == DepFingerprint(b) && DepFingerprint(a) != DepFingerprint(c), "deploy: the same seed and days give the same offers (" + a.Deals.Count + " in 400 days), another seed gives others");
        // a firm holds at most three open offers, a product its share, a firm sixteen, the file sixty-four
        bool open = true, product = true, file = true;
        var g = new DeployFile { Seed = 5 };
        var notes = new List<DeployNote>();
        var list = new List<DeployInput> { input };
        for (int day = 1; day <= 800; day++)
        {
            DeployRules.Offers(g, list, null, day, 0, notes);
            if (day % 40 == 0)
            {
                DeployRules.Lapse(g, day, notes);
            }
            int openNow = g.Deals.Count(d => d.Open && d.Place == p.Place), held = g.Deals.Count(d => !d.Over && d.ProductId == p.Id);
            open &= openNow <= DeployCatalogue.OpenOffersMost;
            product &= held <= DeployRules.PerProduct(p.Features);
            file &= g.Deals.Count <= DeployCatalogue.OffersRoom;
            if (day % 25 == 0)
            {
                Deployment first = g.Deals.FirstOrDefault(d => d.Open && day <= d.OfferEnd);
                if (first != null)
                {
                    DeployRules.Sign(g, first, DeployForm.Flat, false, false, input.Marks, day, 1, firm);
                }
            }
        }
        Check(open && product && file && g.Deals.Count > 3, "deploy: a firm holds at most " + DeployCatalogue.OpenOffersMost + " open offers, a product no more than its share of deals and the file " + DeployCatalogue.Most + " records");
        Check(DeployRules.PerProduct(0) == 3 && DeployRules.PerProduct(6) == 4 && DeployRules.PerProduct(30) == 8 && DeployRules.PerProduct(500) == 8, "deploy: a product may hold 3 deals and one more for each 6 features, at most 8");
        // one deal for a client and lane at a time, and a client whose deal ended is left alone for a month
        bool once = true;
        for (int i = 0; i < g.Deals.Count; i++)
        {
            for (int j = i + 1; j < g.Deals.Count; j++)
            {
                Deployment x = g.Deals[i], y = g.Deals[j];
                DeployBrief bx = DeployCatalogue.BriefOf(x.Brief), by = DeployCatalogue.BriefOf(y.Brief);
                if (!x.Over && !y.Over && x.Class == y.Class && x.Client == y.Client && bx.Lane == by.Lane)
                {
                    once = false;
                }
            }
        }
        var h = new DeployFile { Seed = 3 };
        DeployBrief lift = DepBrief(DeployLane.Lift);
        Deployment ended = DepOffer(h, input, lift, 10);
        ended.Client = 77;
        DeployRules.Decline(ended, 10);
        Check(once && DeployRules.Held(h, DeployClass.Listed, 77, string.Empty, DeployLane.Lift, 20, 0) && !DeployRules.Held(h, DeployClass.Listed, 77, string.Empty, DeployLane.Lift, 10 + DeployCatalogue.KeepDays + 1, 0)
              && !DeployRules.Held(h, DeployClass.Listed, 77, string.Empty, DeployLane.Shield, 20, 0) && !DeployRules.Held(h, DeployClass.Listed, 78, string.Empty, DeployLane.Lift, 20, 0),
            "deploy: a client has one deal of the player's in a lane at a time and a client whose deal ended is left alone for " + DeployCatalogue.KeepDays + " days");
        // an audit holds public work back: no department is offered while it stands; without one departments are offered
        var audit = new DeployFile { Seed = 9 };
        var free = new DeployFile { Seed = 9 };
        Firm name = DepFirm(FirmKind.Software, 1000);
        DeployInput well = DepInput(DepProduct(features: 30), name, DepStrong(), 30);
        var auditSeen = new List<Deployment>();
        var freeSeen = new List<Deployment>();
        DepRun(audit, well, 1, 3000, 100000, auditSeen);
        DepRun(free, well, 1, 3000, 0, freeSeen);
        Check(auditSeen.Count > 20 && !auditSeen.Any(d => d.K == DeployClass.Department) && freeSeen.Any(d => d.K == DeployClass.Department),
            "deploy: no department is offered a product while an audit holds public work back, and departments are offered once it is over (" + auditSeen.Count + " under an audit, " + freeSeen.Count + " without, " + freeSeen.Count(d => d.K == DeployClass.Department) + " departments)");
        // the class mix by the file's rolls over 10,000 days: a department's share and a company's by the firm's name
        int dept = 0, own = 0, listed = 0, roll = 0;
        for (int day = 0; day < 10000; day++)
        {
            roll = TechRandom.Mille(11, day, 92, 1);
            DeployClass k = DeployRules.ClassOf(roll, 500, false, true);
            dept += k == DeployClass.Department ? 1 : 0;
            own += k == DeployClass.Own ? 1 : 0;
            listed += k == DeployClass.Listed ? 1 : 0;
        }
        int exactDept = Enumerable.Range(0, 1000).Count(r => DeployRules.ClassOf(r, 500, false, true) == DeployClass.Department), exactOwn = Enumerable.Range(0, 1000).Count(r => DeployRules.ClassOf(r, 500, false, true) == DeployClass.Own);
        int none = Enumerable.Range(0, 1000).Count(r => DeployRules.ClassOf(r, 1000, false, false) == DeployClass.Own), top = Enumerable.Range(0, 1000).Count(r => DeployRules.ClassOf(r, 1000, false, false) == DeployClass.Department);
        Check(exactOwn == 150 && exactDept == 100 + 500 / 8 && Math.Abs(own - 1500) <= 500 && Math.Abs(dept - 1625) <= 500 && own + dept + listed == 10000 && none == 0 && top == DeployCatalogue.DepartmentMost,
            "deploy: an offer comes from a business of the player's 15 per cent of the time when there is one, from a department 100 and an eighth of the firm's name per mille at most 225, else from a company (" + own / 100 + ", " + dept / 100 + ", " + listed / 100 + " per cent)");
        // the day's chance of an offer rises with the firm's name and its sellers
        Check(DeployRules.OfferChance(500, 0) == DeployCatalogue.OfferChance && DeployRules.OfferChance(1000, 0) > DeployRules.OfferChance(500, 0) && DeployRules.OfferChance(0, 0) < DeployRules.OfferChance(500, 0)
              && DeployRules.OfferChance(500, 20) > DeployRules.OfferChance(500, 0) && DeployRules.OfferChance(500, 100000) <= DeployCatalogue.OfferChance * 3,
            "deploy: the day's chance of an offer is 35 per mille at a name of 500, rising with the firm's name and its sellers");
        // who is eligible: a service, licence or model for businesses, on sale, with four features or more, not an app, a game or a consumer product, not while a model is re-launched
        bool eligible = DeployRules.Eligible(DepProduct(), 50) && DeployRules.Eligible(DepProduct(kind: ProductKind.Licence, segment: Segment.Business), 50) && DeployRules.Eligible(DepProduct(kind: ProductKind.Model), 50)
                        && !DeployRules.Eligible(DepProduct(kind: ProductKind.App), 50) && !DeployRules.Eligible(DepProduct(kind: ProductKind.Game), 50) && !DeployRules.Eligible(DepProduct(segment: Segment.Consumer), 50)
                        && !DeployRules.Eligible(DepProduct(features: DeployCatalogue.MinFeatures - 1), 50) && DeployRules.Eligible(DepProduct(features: DeployCatalogue.MinFeatures), 50) && !DeployRules.Eligible(null, 50);
        Product off = DepProduct();
        off.Stage = 2;
        Product moving = DepProduct(kind: ProductKind.Model);
        moving.Moving = 80;
        Check(eligible && !DeployRules.Eligible(off, 50) && !DeployRules.Eligible(moving, 50) && DeployRules.Eligible(moving, 90),
            "deploy: only a service, a licence or a model for businesses, on sale, with four features or more, is put to a client, and not while a model is re-launched");
        // the lanes: a security firm's service is a Shield product, an AI lab's and a studio's a Lift product, a consultancy either, a game studio's none
        Check(DeployCatalogue.Lanes(FirmKind.Security) == 2 && DeployCatalogue.Lanes(FirmKind.Software) == 1 && DeployCatalogue.Lanes(FirmKind.AiLab) == 1 && DeployCatalogue.Lanes(FirmKind.Consultancy) == 3
              && DeployCatalogue.Lanes(FirmKind.Games) == 0 && DeployCatalogue.Lanes(FirmKind.WebAgency) == 0, "deploy: a security firm is offered security work, a software studio and an AI lab growth work, a consultancy either and a game studio none");
        var shieldSeen = new List<Deployment>();
        var liftSeen = new List<Deployment>();
        var gameSeen = new List<Deployment>();
        DepRun(new DeployFile { Seed = 21 }, DepInput(DepProduct(), DepFirm(FirmKind.Security, 900), DepStrong(), 10), 1, 3000, 0, shieldSeen);
        DepRun(new DeployFile { Seed = 21 }, DepInput(DepProduct(), DepFirm(FirmKind.AiLab, 900), DepStrong(), 10), 1, 3000, 0, liftSeen);
        DepRun(new DeployFile { Seed = 21 }, DepInput(DepProduct(), DepFirm(FirmKind.Games, 900), DepStrong(), 10), 1, 3000, 0, gameSeen);
        Check(shieldSeen.Count > 10 && shieldSeen.All(d => DeployCatalogue.BriefOf(d.Brief).Lane == DeployLane.Shield) && liftSeen.Count > 10 && liftSeen.All(d => DeployCatalogue.BriefOf(d.Brief).Lane == DeployLane.Lift)
              && gameSeen.Count == 0, "deploy: each firm's products are offered only to the lanes its kind serves (" + shieldSeen.Count + " security, " + liftSeen.Count + " growth, " + gameSeen.Count + " game)");
        // a product too weak for any brief is offered nowhere
        var weakSeen = new List<Deployment>();
        DepRun(new DeployFile { Seed = 21 }, DepInput(DepProduct(), DepFirm(FirmKind.Consultancy, 900), DepMarks(300, 300, 100, 300), 10), 1, 3000, 0, weakSeen);
        Check(weakSeen.Count == 0, "deploy: a product too weak on a mark for every brief is offered to nobody");
        // an exclusive deal bars its trade for that product alone, and the open offers there are declined
        var ex = new DeployFile { Seed = 31 };
        Firm xf = DepFirm(FirmKind.Consultancy, 800);
        Product xp = DepProduct(1, features: 20), other = DepProduct(2, features: 20);
        DeployInput xi = DepInput(xp, xf, DepStrong(), 5);
        DeployBrief retailLift = DeployCatalogue.BriefOf(1001), retailShield = DeployCatalogue.BriefOf(1002), bankLift = DeployCatalogue.BriefOf(1007), deptBrief = DeployCatalogue.BriefOf(1101);
        Deployment signed = DepSigned(ex, xi, retailLift, DeployForm.Flat, true, false);
        Deployment waiting = DepOffer(ex, xi, retailShield, 101);
        Check(signed.Exclusive && DeployRules.Barred(ex, 1, retailShield) && DeployRules.Barred(ex, 1, retailLift) && !DeployRules.Barred(ex, 1, bankLift) && !DeployRules.Barred(ex, 2, retailShield)
              && !DeployRules.Barred(ex, 1, deptBrief) && !DeployRules.Barred(new DeployFile(), 1, retailShield),
            "deploy: an exclusive deal bars its trade for that product only, not another trade and not another product");
        DeployRules.Sign(ex, waiting, DeployForm.Flat, true, false, xi.Marks, 101, 1, xf);
        Check(!waiting.Exclusive && waiting.Stage == (int)DeployStage.Active, "deploy: a second exclusive deal in a barred trade is signed plain");
        var ex3 = new DeployFile { Seed = 31 };
        Deployment first3 = DepOffer(ex3, xi, retailLift, 100);
        Deployment second3 = DepOffer(ex3, xi, retailShield, 100);
        Deployment bank3 = DepOffer(ex3, xi, bankLift, 100);
        DeployRules.Sign(ex3, first3, DeployForm.Flat, true, false, xi.Marks, 100, 1, xf);
        Check(first3.Exclusive && second3.Stage == (int)DeployStage.Declined && bank3.Stage == (int)DeployStage.Offered, "deploy: signing an exclusive deal declines the open offers in its trade and leaves other trades' offers waiting");
        // exclusive is refused for a small listed company and for an own business, said and signed plain
        var sm = new DeployFile { Seed = 1 };
        Deployment small = DepOffer(sm, xi, retailLift, 100, DeployClass.Listed, (int)DeploySize.Small);
        Deployment mine = DepOffer(sm, xi, bankLift, 100, DeployClass.Own, 0);
        Check(DeployRules.ExclusiveWhy(small) == 2 && DeployRules.ExclusiveWhy(mine) == 1 && DeployRules.ExclusiveWhy(signed) == 0, "deploy: an exclusive deal is refused for a small listed company and for the player's own business, and said so");
        DeployRules.Sign(sm, small, DeployForm.Flat, true, false, xi.Marks, 100, 1, xf);
        Check(!small.Exclusive && small.Stage == (int)DeployStage.Active, "deploy: an exclusive answer for a small company is signed plain");
        // an offer waits seven days, then lapses; an offer past its last day cannot be signed
        var lapse = new DeployFile { Seed = 2 };
        Deployment l = DepOffer(lapse, xi, retailLift, 50);
        var lnotes = new List<DeployNote>();
        DeployRules.Lapse(lapse, 50 + DeployCatalogue.OfferDays, lnotes);
        bool still = l.Open;
        DeployRules.Lapse(lapse, 50 + DeployCatalogue.OfferDays + 1, lnotes);
        bool signs = DeployRules.Sign(lapse, l, DeployForm.Flat, false, false, xi.Marks, 50 + DeployCatalogue.OfferDays + 1, 1, xf);
        Check(still && l.Stage == (int)DeployStage.Lapsed && !signs && lnotes.Count == 1 && lnotes[0].Kind == DeployRules.NoteLapsed, "deploy: an offer waits " + DeployCatalogue.OfferDays + " days, then lapses with a note and can no longer be signed");
        // a closed deal goes from the file a month after it closed, once nothing is owed on it
        Deployment gone = DepOffer(lapse, xi, bankLift, 60);
        DeployRules.Decline(gone, 60);
        gone.Owed = 5;
        DeployRules.Lapse(lapse, 60 + DeployCatalogue.KeepDays + 5, null);
        bool kept = lapse.DealOf(gone.Id) != null;
        gone.Owed = 0;
        DeployRules.Lapse(lapse, 60 + DeployCatalogue.KeepDays + 5, null);
        Check(kept && lapse.DealOf(gone.Id) == null, "deploy: a closed deal stays while money is owed on it and goes a month after it closed");
        // a push at the table: the same deal gives the same answer; over many deals 15 per cent give more, a quarter of the rest walk, the rest are unchanged
        int more = 0, walk = 0, same = 0;
        for (int i = 1; i <= 4000; i++)
        {
            var pf = new DeployFile { Seed = 13 };
            pf.NextId = i;
            Deployment pd = DepOffer(pf, xi, retailLift, 100);
            long before = pd.Value;
            int r = DeployRules.Push(pf, pd, 100);
            more += r > 0 && pd.Value == before * (1000 + DeployCatalogue.PushMoreBy) / 1000 ? 1 : 0;
            walk += r < 0 && pd.Stage == (int)DeployStage.Declined ? 1 : 0;
            same += r == 0 && pd.Value == before && pd.Open ? 1 : 0;
        }
        var again = new DeployFile { Seed = 13, NextId = 5 };
        var again2 = new DeployFile { Seed = 13, NextId = 5 };
        Check(more + walk + same == 4000 && Math.Abs(more - 600) <= 150 && Math.Abs(walk - 848) <= 200 && DeployRules.Push(again, DepOffer(again, xi, retailLift, 1), 1) == DeployRules.Push(again2, DepOffer(again2, xi, retailLift, 1), 1),
            "deploy: pushing for more brings 15 per cent more for 15 per cent of the deals, a quarter of the rest walk away (212 of every 1,000), and one deal's push gives one answer (" + more + " more, " + walk + " walked, " + same + " unchanged in 4,000)");
    }

    // ---------------------------------------------------------------- how a deal is paid

    // One deal run day by day as the director runs it: the firm's day (a bill owed on its day is paid) then the deployments' day.
    private static Deployment DepLife(DeployForm form, bool exclusive, bool pilot, DeployMarks marks, DeployBrief brief, int cls, int days, out long received, int cycle = 1, DeployClass kind = DeployClass.Listed, List<DeployNote> notes = null, Firm firm = null, Product p = null)
    {
        var f = new DeployFile { Seed = 4 };
        firm = firm ?? DepFirm(FirmKind.Consultancy, 500);
        p = p ?? DepProduct(features: 20);
        DeployInput input = DepInput(p, firm, marks);
        Deployment d = DepOffer(f, input, brief, 100, kind, cls);
        DeployRules.Sign(f, d, form, exclusive, pilot, marks, 100, cycle, firm);
        received = 0;
        for (int day = 100; day < 100 + days; day++)
        {
            received += DeployRules.Due(d, day);
            d.Gave = DeployRules.SupportOf(d);
            long owedBefore = d.Owed;
            int billsBefore = d.Bills;
            DeployRules.Day(f, d, input, day, cycle, notes);
            if (d.Bills > billsBefore)
            {
                _depOverlap |= owedBefore > 0;   // a bill sent while the one before it is unpaid
            }
        }
        for (int day = 100 + days; day < 100 + days + 40; day++)
        {
            received += DeployRules.Due(d, day);
        }
        return d;
    }

    private static bool _depOverlap;

    private static void DepPay()
    {
        DeployBrief b = DeployCatalogue.BriefOf(1001);
        long V = 12000000;
        // at a result of 800 the three ways pay 0.8, 1.0 and 1.25 of the value in a year; the share form pays nothing at nothing and at most twice its good figure
        int up = DeployRules.UpliftOf(b, 800);
        long flat = DeployRules.YearPay(DeployForm.Flat, V, 800, b, false, 1), royalty = DeployRules.YearPay(DeployForm.Royalty, V, 800, b, false, 1), share = DeployRules.YearPay(DeployForm.Share, V, 800, b, false, 1);
        Check(Math.Abs(flat - V * 800 / 1000) <= V / 100 && Math.Abs(royalty - V) <= V * 3 / 100 && Math.Abs(share - V * 1250 / 1000) <= V * 3 / 100,
            "deploy: at a result of 800 a flat licence pays 0.8, a fee for each use 1.0 and a share of the gain 1.25 of the year's value, within 3 per cent (" + flat * 100 / V + ", " + royalty * 100 / V + ", " + share * 100 / V + " per cent)");
        long none = DeployRules.YearPay(DeployForm.Share, V, 0, b, false, 1), top = DeployRules.YearPay(DeployForm.Share, V, 1300, b, false, 1), big = DeployRules.MonthPay(DeployForm.Share, V, 100000, b, false, 1);
        Check(none == 0 && top > share && big <= DeployRules.MonthPay(DeployForm.Share, V, DeployRules.Typical(b), b, false, 1) * 2 + 12 && DeployRules.MonthPay(DeployForm.Flat, V, 0, b, false, 1) == DeployRules.MonthPay(DeployForm.Flat, V, up, b, false, 1),
            "deploy: a share of the gain pays nothing at nothing and never more than twice what a good product earns, a flat licence is the same whatever the result");
        // a fee for each use moves with the city's cycle; the share form beats the fee above a result of 640 and the flat licence below 512
        long r0 = DeployRules.MonthPay(DeployForm.Royalty, V, up, b, false, 0), r3 = DeployRules.MonthPay(DeployForm.Royalty, V, up, b, false, 3);
        long fee640 = DeployRules.YearPay(DeployForm.Royalty, V, 640, b, false, 1), share640 = DeployRules.YearPay(DeployForm.Share, V, 640, b, false, 1), flat512 = DeployRules.YearPay(DeployForm.Flat, V, 512, b, false, 1),
            share512 = DeployRules.YearPay(DeployForm.Share, V, 512, b, false, 1);
        Check(r0 > r3 && Math.Abs(fee640 - share640) <= V * 8 / 100 && share512 <= flat512 + V * 3 / 100, "deploy: a fee for each use moves with the city's cycle, and a share of the gain beats it only from a result near 640");
        // exclusive adds 30 per cent to any way
        bool plus = true;
        for (int f = 0; f < 3; f++)
        {
            long plain = DeployRules.MonthPay((DeployForm)f, V, up, b, false, 1), excl = DeployRules.MonthPay((DeployForm)f, V, up, b, true, 1);
            plus &= Math.Abs(excl - plain * 1300 / 1000) <= 1;
        }
        Check(plus, "deploy: an exclusive deal pays 30 per cent more by every way of being paid");
        // a whole term, day by day: twelve bills of each form, the flat licence billed in advance and the others in arrears, no money from nothing
        _depOverlap = false;
        var notes = new List<DeployNote>();
        Deployment fl = DepLife(DeployForm.Flat, false, false, DepStrong(), b, 1, 370, out long gotFlat, 1, DeployClass.Listed, notes);
        Deployment ro = DepLife(DeployForm.Royalty, false, false, DepStrong(), b, 1, 370, out long gotRoyalty, 1);
        Deployment sh = DepLife(DeployForm.Share, false, false, DepStrong(), b, 1, 370, out long gotShare, 1);
        Check(fl.Bills == 12 && ro.Bills == 12 && sh.Bills == 12 && fl.Stage == (int)DeployStage.Ended && ro.Stage == (int)DeployStage.Ended && sh.Stage == (int)DeployStage.Ended,
            "deploy: each deal runs a term of " + DeployCatalogue.TermMonths + " months and sends twelve monthly bills (" + fl.Bills + ", " + ro.Bills + ", " + sh.Bills + ") before it ends");
        Check(gotFlat == fl.Paid && gotRoyalty == ro.Paid && gotShare == sh.Paid && fl.Owed == 0 && ro.Owed == 0 && sh.Owed == 0 && gotFlat > 0 && gotRoyalty > 0 && gotShare > 0 && !_depOverlap,
            "deploy: what the client pays in is what the deal was billed, to the cent (nothing owed at the end and no bill sent while another is unpaid)");
        // flat is billed at the table, in advance; royalty and share are billed a month in, in arrears
        var tf = new DeployFile { Seed = 4 };
        DeployInput ti = DepInput(DepProduct(features: 20), DepFirm(FirmKind.Consultancy), DepStrong());
        Deployment tflat = DepSigned(tf, ti, b, DeployForm.Flat, false, false);
        Deployment troy = DepSigned(tf, ti, b, DeployForm.Royalty, false, false);
        Deployment tshare = DepSigned(tf, ti, b, DeployForm.Share, false, false);
        Check(tflat.Owed > 0 && tflat.Bills == 1 && troy.Owed == 0 && troy.Bills == 0 && tshare.Owed == 0 && tshare.Bills == 0 && tflat.PayDay == 100 + tflat.Lag,
            "deploy: a flat licence is billed in advance at the table and a fee for each use or a share of the gain in arrears");
        // the lag of each class is shorter than a month, and a department pays later than a company
        Check(DeployRules.LagOf(DeployClass.Own) == 0 && DeployRules.LagOf(DeployClass.Listed) == 14 && DeployRules.LagOf(DeployClass.Department) == 25
              && DeployCatalogue.Lag.All(l => l < FirmsCatalogue.MonthDays), "deploy: a company pays 14 days after a bill, a department 25 and the player's own business at once, none a month or more later");
        // the pilot month pays half, then the deal is kept at an average of 600 or goes with no claim and no penalty
        var pf = new DeployFile { Seed = 4 };
        Firm pfirm = DepFirm(FirmKind.Consultancy, 500);
        DeployInput pin = DepInput(DepProduct(features: 20), pfirm, DepStrong());
        Deployment pilot = DepSigned(pf, pin, b, DeployForm.Royalty, false, true);
        long full = DeployRules.MonthPay(DeployForm.Royalty, pilot.Value, pilot.Uplift, b, false, 1);
        long expectHalf = DeployRules.NextBill(pilot, 1);
        Check(pilot.Stage == (int)DeployStage.Pilot && Math.Abs(expectHalf - full / 2) <= 1, "deploy: a pilot month pays half of the way's pay");
        Deployment kept = DepLife(DeployForm.Royalty, false, true, DepStrong(), b, 1, 70, out long gotKept);
        DeployMarks poor = DepMarks(350, 350, 100, 400);   // a rating of about 550
        Firm leaveFirm = DepFirm(FirmKind.Consultancy, 500);
        var lnotes = new List<DeployNote>();
        Deployment left = DepLife(DeployForm.Royalty, false, true, poor, b, 1, 70, out long gotLeft, 1, DeployClass.Listed, lnotes, leaveFirm);
        long halfBill = DeployRules.MonthPay(DeployForm.Royalty, left.Value, left.Uplift, b, false, 1) / 2;
        Check(kept.Stage == (int)DeployStage.Ended || kept.Stage == (int)DeployStage.Active, "deploy: a pilot that does well is kept as an active deal");
        Check(left.Stage == (int)DeployStage.Ended && (left.Told & Deployment.ToldPilotLeft) != 0 && left.Claims == 0 && leaveFirm.Reputation >= 500 - 10 && left.Bills == 1 && gotLeft > 0 && gotLeft <= halfBill * 2
              && lnotes.Exists(n => n.Kind == DeployRules.NotePilotLeft),
            "deploy: a pilot that rates under 600 ends after the month with a note, no claim and no loss of name, and its month is still billed at half");
        // the firm's name moves by the month's result: a good month lifts it, a poor one lowers it
        Firm good = DepFirm(FirmKind.Consultancy, 500), bad = DepFirm(FirmKind.Consultancy, 500);
        DepLife(DeployForm.Flat, false, false, DepStrong(), b, 1, 130, out _, 1, DeployClass.Listed, null, good);
        DepLife(DeployForm.Flat, false, false, DepMarks(350, 350, 100, 400), b, 1, 130, out _, 1, DeployClass.Listed, null, bad);
        Check(good.Reputation > 500 && bad.Reputation <= 500 && DeployCatalogue.MonthReputation(950) == 10 && DeployCatalogue.MonthReputation(750) == 6 && DeployCatalogue.MonthReputation(500) == 0 && DeployCatalogue.MonthReputation(100) == -10,
            "deploy: a month at 900 or more lifts the firm's name by 10, 700 to 899 by 6, 400 to 699 not at all and under 400 lowers it by 10");
        // the player's own end of a deal: the name falls and a renewal offered on it goes
        var ef = new DeployFile { Seed = 4 };
        Firm efirm = DepFirm(FirmKind.Consultancy, 500);
        DeployInput ein = DepInput(DepProduct(features: 20), efirm, DepStrong());
        Deployment run = DepSigned(ef, ein, b, DeployForm.Flat, false, false);
        Deployment renewal = DepOffer(ef, ein, b, 120);
        renewal.Renews = run.Id;
        bool ended = DeployRules.EndEarly(ef, run, efirm, 120);
        Check(ended && run.Stage == (int)DeployStage.Ended && (run.Told & Deployment.ToldByPlayer) != 0 && efirm.Reputation == 500 + DeployCatalogue.LeaveReputation && renewal.Stage == (int)DeployStage.Declined
              && !DeployRules.EndEarly(ef, run, efirm, 121) && efirm.Reputation == 500 + DeployCatalogue.LeaveReputation, "deploy: ending a deal early costs the firm's name once and takes a renewal offered on it with it");
        // a deal is signed once: signing twice, or after the offer lapsed, changes nothing
        var sf = new DeployFile { Seed = 4 };
        Deployment sd = DepOffer(sf, ein, b, 100);
        bool first = DeployRules.Sign(sf, sd, DeployForm.Royalty, false, false, ein.Marks, 100, 1, efirm), second = DeployRules.Sign(sf, sd, DeployForm.Flat, false, false, ein.Marks, 101, 1, efirm);
        Check(first && !second && sd.Form == (int)DeployForm.Royalty && sd.Start == 100 && sd.End == 100 + DeployCatalogue.TermDays, "deploy: an offer is signed once, for a term of twelve months from the day it is signed");
    }

    // ---------------------------------------------------------------- a deal's day

    private static void DepDay()
    {
        DeployBrief b = DeployCatalogue.BriefOf(1001);
        // drift: none for 90 days after the last feature, then a thousandth a day (two for a model), never more than 250
        var drift = new DeployFile { Seed = 1 };
        Product svc = DepProduct(1, ProductKind.Saas), model = DepProduct(2, ProductKind.Model);
        Deployment ds = new Deployment { Start = 100 };
        svc.LastRelease = 100;
        model.LastRelease = 100;
        Check(DeployRules.Drift(svc, ds, 100 + 90) == 0 && DeployRules.Drift(svc, ds, 100 + 190) == 100 && DeployRules.Drift(model, ds, 100 + 190) == 200 && DeployRules.Drift(svc, ds, 100 + 90000) == DeployCatalogue.DriftMost
              && DeployRules.Drift(model, ds, 100 + 90000) == DeployCatalogue.DriftMost && DeployRules.Drift(svc, ds, 50) == 0,
            "deploy: a product that has not shipped a feature for 90 days loses a thousandth of its result a day, a model two, at most 250");
        svc.LastRelease = 250;
        Check(DeployRules.Drift(svc, ds, 100 + 190) == 0, "deploy: a new feature ends the drift");
        // the shortfall: 15 thousandths a day short of support, at most twenty days, and it clears when the engineers give the points again
        Check(DeployRules.ShortLoss(0) == 0 && DeployRules.ShortLoss(1) == 15 && DeployRules.ShortLoss(20) == 300 && DeployRules.ShortLoss(90) == 300 && DeployRules.PerfOf(1000, 0, 20) == 700 && DeployRules.PerfOf(2000, 250, 20) <= DeployCatalogue.PerfMost
              && DeployRules.PerfOf(-4, 0, 0) == 0, "deploy: each day short of the engineers' points takes 15 thousandths of the result, at most twenty days' worth, and the result stays between 0 and 1300");
        var f = new DeployFile { Seed = 8 };
        Firm firm = DepFirm(FirmKind.Consultancy, 500);
        Product p = DepProduct(1, features: 20);
        DeployInput input = DepInput(p, firm, DepStrong());
        Deployment d = DepSigned(f, input, b, DeployForm.Flat, false, false);
        var notes = new List<DeployNote>();
        for (int day = 101; day <= 125; day++)
        {
            d.Gave = 0;
            DeployRules.Day(f, d, input, day, 1, notes);
        }
        int shortened = d.Short, perfShort = d.Perf;
        d.Gave = DeployRules.SupportOf(d);
        DeployRules.Day(f, d, input, 126, 1, notes);
        Check(shortened == DeployCatalogue.ShortMost && perfShort < DeployRules.Perf0(input.Marks, b) && d.Short == 0 && d.Perf > perfShort && notes.Count(n => n.Kind == DeployRules.NoteShort) == 1,
            "deploy: a deal left without its points for days loses result up to a limit, is told once, and recovers the day the points come back");
        // the floor: thirty days in a row under 350 and the client cancels, the firm's name falls and a renewal goes
        var ff = new DeployFile { Seed = 8 };
        Firm cf = DepFirm(FirmKind.Consultancy, 500);
        DeployMarks awful = DepMarks(100, 100, 50, 200);   // a rating of about 190, under the floor
        DeployInput cin = DepInput(p, cf, awful);
        Deployment c = DepOffer(ff, cin, b, 100);
        DeployRules.Sign(ff, c, DeployForm.Flat, false, false, awful, 100, 1, cf);
        var cnotes = new List<DeployNote>();
        for (int day = 101; day <= 140; day++)
        {
            c.Gave = DeployRules.SupportOf(c);
            DeployRules.Day(ff, c, cin, day, 1, cnotes);
        }
        Check(c.Stage == (int)DeployStage.Cancelled && c.Closed == 100 + DeployCatalogue.FloorDays && cf.Reputation == 500 + DeployCatalogue.CancelReputation && cnotes.Exists(n => n.Kind == DeployRules.NoteCancelled) && c.Claims == 0,
            "deploy: a result under 3.5 for 30 days running makes the client cancel on the thirtieth day, the firm's name falls by 60 and a note says so");
        // a result that comes back up in time does not cancel
        var rf = new DeployFile { Seed = 8 };
        Firm rfirm = DepFirm(FirmKind.Consultancy, 500);
        DeployInput lowIn = DepInput(p, rfirm, awful), highIn = DepInput(p, rfirm, DepStrong());
        Deployment r = DepOffer(rf, lowIn, b, 100);
        DeployRules.Sign(rf, r, DeployForm.Flat, false, false, awful, 100, 1, rfirm);
        for (int day = 101; day <= 129; day++)
        {
            r.Gave = DeployRules.SupportOf(r);
            DeployRules.Day(rf, r, lowIn, day, 1, null);
        }
        for (int day = 130; day <= 200; day++)
        {
            r.Gave = DeployRules.SupportOf(r);
            DeployRules.Day(rf, r, highIn, day, 1, null);
        }
        Check(r.Running && r.Weak == 0, "deploy: a deal whose result comes back above the floor in time keeps running");
        // the renewal: offered in the last month of a deal whose result averaged 600 or more, a twentieth dearer; a poor deal's is not
        var nf = new DeployFile { Seed = 8 };
        Firm nfirm = DepFirm(FirmKind.Consultancy, 500);
        DeployInput nin = DepInput(p, nfirm, DepStrong());
        Deployment good = DepSigned(nf, nin, b, DeployForm.Flat, false, false);
        var gnotes = new List<DeployNote>();
        int renewalDay = -1;
        for (int day = 101; day <= good.End + 2; day++)
        {
            good.Gave = DeployRules.SupportOf(good);
            int before = nf.Deals.Count;
            DeployRules.Day(nf, good, nin, day, 1, gnotes);
            renewalDay = renewalDay < 0 && nf.Deals.Count > before ? day : renewalDay;
        }
        Deployment offered = nf.Deals.FirstOrDefault(x => x.Renews == good.Id);
        DeployMarks thin = DepMarks(300, 300, 100, 300);   // a rating of about 470, over the floor and under a renewal's 600
        var pf2 = new DeployFile { Seed = 8 };
        DeployInput thinIn = DepInput(p, nfirm, thin);
        Deployment poor = DepOffer(pf2, thinIn, b, 100);
        DeployRules.Sign(pf2, poor, DeployForm.Flat, false, false, thin, 100, 1, nfirm);
        for (int day = 101; day <= 100 + DeployCatalogue.TermDays; day++)
        {
            poor.Gave = DeployRules.SupportOf(poor);
            DeployRules.Day(pf2, poor, thinIn, day, 1, null);
        }
        Check(offered != null && offered.Open && renewalDay >= good.End - FirmsCatalogue.MonthDays && offered.Value == good.Value * 1050 / 1000 && offered.OfferEnd == good.End && gnotes.Exists(n => n.Kind == DeployRules.NoteRenewal)
              && DeployRules.Perf0(thin, b) < DeployCatalogue.RenewalLeast && DeployRules.Perf0(thin, b) >= DeployCatalogue.FloorPerf && !pf2.Deals.Any(x => x.Renews == poor.Id) && good.Stage == (int)DeployStage.Ended,
            "deploy: a deal that averaged 600 or more is offered a renewal in its last month, a twentieth dearer, and a poor one is not");
        // the renewal signed ends the deal it renews, once
        Deployment re = offered;
        if (re != null)
        {
            good.Stage = (int)DeployStage.Active;
            DeployRules.Sign(nf, re, DeployForm.Flat, false, false, nin.Marks, good.End - 5, 1, nfirm);
        }
        Check(re != null && good.Stage == (int)DeployStage.Ended && re.Stage == (int)DeployStage.Active, "deploy: signing a renewal ends the deal it renews");
        // a withdrawn product winds its deals down within a month, with no claim; a missing product ends the deal quietly
        var wf = new DeployFile { Seed = 8 };
        Firm wfirm = DepFirm(FirmKind.Consultancy, 500);
        Product wp = DepProduct(1, features: 20);
        DeployInput win = DepInput(wp, wfirm, DepStrong());
        Deployment w = DepSigned(wf, win, b, DeployForm.Royalty, false, false);
        wp.Stage = 2;
        var wnotes = new List<DeployNote>();
        for (int day = 101; day <= 140; day++)
        {
            w.Gave = DeployRules.SupportOf(w);
            DeployRules.Day(wf, w, win, day, 1, wnotes);
        }
        var mf = new DeployFile { Seed = 8 };
        Deployment m = DepSigned(mf, win, b, DeployForm.Royalty, false, false);
        DeployRules.Day(mf, m, null, 101, 1, null);
        Check(w.Stage == (int)DeployStage.Ended && w.Closed <= 130 + 1 && w.Claims == 0 && wnotes.Exists(n => n.Kind == DeployRules.NoteWinding) && m.Stage == (int)DeployStage.Ended && m.Claims == 0,
            "deploy: a withdrawn product's deals wind down within a month and a missing product's end quietly, both with no claim");
        // mending: a deal whose firm is gone is dropped, one whose product is gone ends or is declined, an unknown brief goes
        var firms = new FirmsFile { Seed = 3 };
        firms.Firms.Add(DepFirm(FirmKind.Consultancy, 500, "f~1"));
        firms.Products.Add(DepProduct(1, place: "f~1"));
        var mend = new DeployFile { Seed = 3 };
        Deployment ok = DepOffer(mend, win, b, 100);
        Deployment noFirm = DepOffer(mend, win, b, 100);
        noFirm.Place = "f~gone";
        Deployment noProduct = DepOffer(mend, win, b, 100);
        noProduct.ProductId = 999;
        Deployment running = DepOffer(mend, win, b, 100);
        running.ProductId = 998;
        running.Stage = (int)DeployStage.Active;
        running.Start = 100;
        running.End = 400;
        Deployment unknown = DepOffer(mend, win, b, 100);
        unknown.Brief = 424242;
        int changed = DeployRules.Mend(mend, firms, 110);
        Check(changed == 4 && mend.DealOf(ok.Id) != null && mend.DealOf(noFirm.Id) == null && mend.DealOf(unknown.Id) == null && noProduct.Stage == (int)DeployStage.Declined && running.Stage == (int)DeployStage.Ended
              && running.End == 110 && DeployRules.Mend(mend, firms, 110) == 0, "deploy: mending drops a deal whose firm or brief is gone, declines an offer and ends a deal whose product is gone, and finds nothing the second time");
        // the same deal run twice goes the same way
        DepLife(DeployForm.Share, false, false, DepStrong(), b, 1, 200, out long one);
        DepLife(DeployForm.Share, false, false, DepStrong(), b, 1, 200, out long two);
        Check(one == two && one > 0, "deploy: the same deal run twice is paid the same");
    }

    // ---------------------------------------------------------------- what a support point earns

    private static void DepIncome()
    {
        // V over the points a deal takes, a year: the value of a deal per support point compared with the project rate (11,000 a point) and the managed service's (6,600)
        double rate = FirmsCatalogue.PointRate, managed = FirmsCatalogue.ManagedMonth * 12.0 / (FirmsCatalogue.ManagedPoints * 365);
        bool bands = true;
        string seen = string.Empty;
        var bandOf = new Dictionary<string, double[]>
        {
            { "small", new[] { 0.9, 1.2 } }, { "mid", new[] { 1.2, 1.6 } }, { "large", new[] { 1.8, 2.4 } }, { "dept", new[] { 1.1, 1.5 } }
        };
        foreach (KeyValuePair<string, double[]> kv in bandOf)
        {
            DeployClass cls = kv.Key == "dept" ? DeployClass.Department : DeployClass.Listed;
            int size = kv.Key == "small" ? 0 : kv.Key == "mid" ? 1 : 2;
            DeployBrief any = DeployCatalogue.Briefs.First(x => x.Class == cls && x.Scale == 1000 || x.Class == cls && x.Scale >= 950 && x.Scale <= 1050);
            long v = DeployRules.ValueOf(cls, size, 1, 800, any) * 1000 / any.Scale;   // a brief of a scale of 1000
            double perPoint = v / (double)(DeployRules.SupportOf(cls, size) * 365), ratio = perPoint / rate;
            bands &= ratio >= kv.Value[0] && ratio <= kv.Value[1] && perPoint > managed;
            seen += " " + kv.Key + " " + ratio.ToString("0.00");
        }
        Check(bands, "deploy: a support point at a deal at a result of 800 earns the project rate's 0.9 to 1.2 (small), 1.2 to 1.6 (mid), 1.8 to 2.4 (large) and 1.1 to 1.5 (department), always above the managed service's" + seen);
        double own = DeployRules.ValueOf(DeployClass.Own, 0, 1, 800, DeployCatalogue.BriefOf(1001)) / (double)(DeployRules.SupportOf(DeployClass.Own, 0) * 365);
        Check(own < rate, "deploy: an own business's deal is paid under the project rate on purpose, as the money is the player's own");
        // quality matters: a share of the gain at a result of 300 pays under half of what it pays at 800, and the flat licence is its part of the value whatever
        DeployBrief b = DeployCatalogue.BriefOf(1007);
        long V = 20000000;
        long at300 = DeployRules.YearPay(DeployForm.Share, V, 300, b, false, 1), at800 = DeployRules.YearPay(DeployForm.Share, V, 800, b, false, 1);
        Check(at300 * 2 < at800 && at300 > 0, "deploy: a share of the gain at a result of 300 pays under half of what it does at 800, so only a good product pays well");
        // the support a deal takes by class
        Check(DeployRules.SupportOf(DeployClass.Listed, 0) == 1 && DeployRules.SupportOf(DeployClass.Listed, 1) == 2 && DeployRules.SupportOf(DeployClass.Listed, 2) == 4 && DeployRules.SupportOf(DeployClass.Department, 0) == 3
              && DeployRules.SupportOf(DeployClass.Own, 0) == 1, "deploy: a deal takes 1, 2 or 4 engineering points a day by the size of a listed client, 3 for a department and 1 for the player's own business");
    }

    // ---------------------------------------------------------------- the pages

    private static void DepPages()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var words = new PlainWords();
        bool keys = true, pairs = true, any = false;
        string why = string.Empty;
        DeployBrief b = DeployCatalogue.BriefOf(1007);
        var f = new DeployFile { Seed = 6 };
        Firm firm = DepFirm(FirmKind.Consultancy, 600);
        DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
        for (int stage = 0; stage < (int)DeployStage.Count; stage++)
        {
            for (int form = 0; form < 3; form++)
            {
                Deployment d = DepOffer(f, input, b, 100);
                d.Stage = stage;
                d.Form = form;
                d.Closed = stage >= (int)DeployStage.Ended ? 150 : 0;
                d.Start = stage == (int)DeployStage.Offered ? 0 : 100;
                d.End = 460;
                d.Perf = 650;
                d.PerfDays = 50;
                d.PerfSum = 650 * 50;
                d.Bills = 2;
                d.Owed = 100000;
                d.Short = form;
                d.Weak = stage == (int)DeployStage.Active ? 4 : 0;
                d.Renews = form == 2 ? 1 : 0;
                d.Exclusive = form == 1;
                d.Pilot = form == 2;
                d.Told = form == 0 ? Deployment.ToldPilotLeft : form == 1 ? Deployment.ToldByPlayer : 0;
                foreach (bool desks in new[] { true, false })
                {
                    DeployPage page = DeployViews.Page(d, b, DepStrong(), "Northgate Software", "Sales assistant", 120, 1, form * 40, desks, words);
                    var all = new List<ViewLine> { page.Brief };
                    all.AddRange(page.Now);
                    all.AddRange(page.Forms);
                    all.AddRange(page.Terms);
                    all.AddRange(page.Marks);
                    all.AddRange(page.Result);
                    all.AddRange(page.Money);
                    any |= all.Count > 6;
                    keys &= en.ContainsKey(page.TagKey) && en.ContainsKey(page.StageKey);
                    foreach (ViewLine l in all)
                    {
                        if (!en.TryGetValue(l.Key, out string text))
                        {
                            keys = false;
                            why = l.Key;
                            continue;
                        }
                        foreach (Match m in Regex.Matches(text, @"\{(\w+)\}"))
                        {
                            bool has = false;
                            for (int i = 0; l.Pairs != null && i + 1 < l.Pairs.Length; i += 2)
                            {
                                has |= l.Pairs[i] == m.Groups[1].Value;
                            }
                            pairs &= has;
                            why = has ? why : l.Key + " " + m.Groups[1].Value;
                        }
                    }
                }
            }
        }
        Check(any && keys && pairs, "deploy: every line of a deal's page, at every stage and each way of being paid, with and without a desk, has its text and every {name} it holds filled" + (why.Length > 0 ? " (" + why + ")" : string.Empty));
        // the product's card: the marks and the clients that would take it, or why none does
        var card = new List<ViewLine>();
        DeployViews.Card(card, DepProduct(features: 20), firm, DepStrong(), f, 120, words);
        var weakCard = new List<ViewLine>();
        DeployViews.Card(weakCard, DepProduct(features: 20), firm, DepMarks(300, 300, 100, 300), f, 120, words);
        var few = new List<ViewLine>();
        DeployViews.Card(few, DepProduct(features: 2), firm, DepStrong(), f, 120, words);
        var app = new List<ViewLine>();
        DeployViews.Card(app, DepProduct(kind: ProductKind.App), firm, DepStrong(), f, 120, words);
        var gamer = new List<ViewLine>();
        DeployViews.Card(gamer, DepProduct(), DepFirm(FirmKind.Games), DepStrong(), f, 120, words);
        Check(card.Count(l => l.Key == "reallife_dep_card_takes") >= 1 && card.Count(l => l.Key == "reallife_dep_card_takes" || l.Key == "reallife_dep_card_short") <= 3 && card.Any(l => l.Key == "reallife_dep_card_marks")
              && weakCard.Any(l => l.Key == "reallife_dep_card_none") && weakCard.Any(l => l.Key == "reallife_dep_card_short") && few.Any(l => l.Key == "reallife_dep_card_features")
              && app.Any(l => l.Key == "reallife_dep_card_kinds") && gamer.Any(l => l.Key == "reallife_dep_card_kinds") && DeployViews.Ten(684) == "6.8" && DeployViews.Ten(1500) == "15.0" && DeployViews.Ten(-5) == "0.0",
            "deploy: a product's card lists its four marks and up to three clients that would take it or come near with the mark that falls short, and says why an app, a game or a young product takes none (" + string.Join(",", card.Select(l => l.Key.Substring(14))) + " / " + string.Join(",", weakCard.Select(l => l.Key.Substring(14))) + " / " + string.Join(",", few.Select(l => l.Key.Substring(14))) + " / " + string.Join(",", app.Select(l => l.Key.Substring(14))) + " / " + string.Join(",", gamer.Select(l => l.Key.Substring(14))) + ")");
        // the same card with the product weaker says it is short on the weakest mark
        ViewLine shortLine = weakCard.First(l => l.Key == "reallife_dep_card_short");
        Check(shortLine.Pairs.Length >= 10 && shortLine.Tone == ViewTone.Warn, "deploy: a client a product falls short of is shown in a warning tone with the mark, what it asks and what the product has");
        // the four marks of a page are warning lines where the product falls short
        var low = new List<ViewLine>();
        DeployViews.Marks(low, DepMarks(100, 1000, 1000, 1000), b, words);
        Check(low.Count == 4 && low[0].Tone == ViewTone.Warn && low[1].Tone == ViewTone.Plain, "deploy: a mark under its need is a warning line on a deal's page");
    }

    // ---------------------------------------------------------------- the save

    private static string DepAllFields(Deployment d)
    {
        var s = new System.Text.StringBuilder();
        foreach (System.Reflection.FieldInfo fi in typeof(Deployment).GetFields())
        {
            if (fi.IsStatic || fi.IsLiteral || fi.Name == "Gave")
            {
                continue;
            }
            object v = fi.GetValue(d);
            s.Append(fi.Name).Append('=');
            if (v is DeployMarks m)
            {
                s.Append(m.Accuracy).Append(',').Append(m.Reliability).Append(',').Append(m.Security).Append(',').Append(m.Price);
            }
            else
            {
                s.Append(v);
            }
            s.Append(';');
        }
        return s.ToString();
    }

    private static void DepSave()
    {
        var f = new DeployFile { Seed = 4711, LastDay = 321, NextId = 40 };
        for (int i = 1; i <= 3; i++)
        {
            f.Deals.Add(new Deployment
            {
                Id = i * 3, Place = "firm~" + i, ProductId = 10 + i, Class = i % 3, Size = i % 3, Client = 100 + i, ClientPlace = i == 2 ? "own~" + i : string.Empty, ClientName = "Client " + i, Brief = 1001 + i, Stage = i + 1,
                Form = i % 3, Exclusive = i == 2, Pilot = i == 3, Offered = 10 * i, OfferEnd = 10 * i + 7, Start = 11 * i, End = 400 + i, LastBilled = 12 * i, Value = 12345678901L + i, Paid = 5000000000L + i,
                Owed = 77 + i, PayDay = 99 + i, Lag = 14 + i, Perf = 650 + i, PerfSum = 650000L + i, PerfDays = 1000 + i, Uplift = 40 + i, Marks0 = DepMarks(700 + i, 800 + i, 400 + i, 900 + i),
                Attempts = 3 + i, Repelled = 2 + i, Incidents = 1 + i, Contained = i, Loss = 123456789L + i, Claims = i, Short = i, Weak = 2 * i, CallBy = 5 * i, Claim = 6 * i, LostTo = i == 1 ? -1 : 50 + i,
                Told = 31, Renews = 2 * i, MonthSum = 20000L + i, MonthDays = 20 + i, Bills = 4 + i, Closed = i == 3 ? 400 : 0, Perf0 = 900 + i, Gain = 98765432101L + i, Mood = 30 - 25 * i, Fame = i - 2
            });
        }
        string text = DeployStore.Write(f);
        DeployFile back = DeployStore.Read(text, out int version);
        bool same = back.Seed == f.Seed && back.LastDay == f.LastDay && back.NextId == f.NextId && back.Deals.Count == 3 && version == DeployStore.Version;
        for (int i = 0; same && i < 3; i++)
        {
            same &= DepAllFields(f.Deals[i]) == DepAllFields(back.Deals[i]);
        }
        Check(same && DeployStore.Write(back) == text, "deploy: the save round-trips every field of every deal, and the file writes the same text again");
        // a save from before has no line: the part starts empty; a line that cannot be read is kept as it was
        var none = new Dictionary<string, string>();
        var junk = new Dictionary<string, string> { { DeployStore.Key, "this is not a line" } };
        DeployFile loadedNone = DeployStore.Load(none, out _), loadedJunk = DeployStore.Load(junk, out _);
        var data = new Dictionary<string, string> { { DeployStore.Key, text } };
        DeployFile loaded = DeployStore.Load(data, out int v2);
        Check(loadedNone == null && loadedJunk == null && SaveLines.IsKept(junk, DeployStore.Key) && loaded != null && loaded.Deals.Count == 3 && v2 == DeployStore.Version && !SaveLines.IsKept(data, DeployStore.Key),
            "deploy: a save with no line loads nothing, a line that cannot be read is kept as it was, and a good one loads whole");
        // a line a newer version wrote is read as far as this one knows it and kept as it was
        var newer = new Dictionary<string, string> { { DeployStore.Key, "v=9" + text.Substring(text.IndexOf('~')) } };
        string said = string.Empty;
        SaveLines.Later = (k, w) => said = k;
        DeployFile n = DeployStore.Load(newer, out int nv);
        SaveLines.Later = null;
        Check(n != null && nv == 9 && said == DeployStore.Key && n.Deals.Count == 3 && newer[DeployStore.Key].StartsWith("v=9", StringComparison.Ordinal), "deploy: a line of a newer version is read as far as it can be, said once, and left as it was");
        // a record cut off in its last fields reads with their defaults, and the fields before it are as written
        int cut = text.LastIndexOf('|');
        string shortened = text.Substring(0, text.Length - (text.Length - cut) / 2);
        DeployFile partial = DeployStore.Read(shortened, out _);
        Deployment last = partial.Deals.Count > 0 ? partial.Deals[partial.Deals.Count - 1] : null;
        Check(partial.Deals.Count >= 2 && last != null && last.Id == 9 && last.Place == "firm~3" && last.Value == f.Deals[2].Value, "deploy: a record cut off in its last fields loads with defaults and what came before it as written");
        // a name with the separators in it is cleaned, not allowed to break the record; an unknown number is clamped into the enums
        var hostile = new DeployFile { Seed = 1 };
        hostile.Deals.Add(new Deployment { Id = 1, Place = "a~1", ClientName = "A~B;C|D", Brief = 1001, Class = 9, Stage = 99, Form = -4 });
        hostile.Deals.Add(new Deployment { Id = 2, Place = "a~1", ClientName = "Next", Brief = 1002 });
        DeployFile h = DeployStore.Read(DeployStore.Write(hostile), out _);
        Check(h.Deals.Count == 2 && h.Deals[0].ClientName == "A B C D" && h.Deals[1].ClientName == "Next" && h.Deals[0].Class == (int)DeployClass.Count - 1 && h.Deals[0].Stage == (int)DeployStage.Count - 1 && h.Deals[0].Form == 0,
            "deploy: a client's name with the field dividers in it is cleaned and breaks nothing, and a number outside an enum is brought inside it");
        // the file never holds more than twice its most, duplicates of a number are dropped, and a number is not issued twice
        var many = new DeployFile { Seed = 1 };
        for (int i = 1; i <= DeployCatalogue.Most * 2 + 10; i++)
        {
            many.Deals.Add(new Deployment { Id = i, Place = "a~1", Brief = 1001 });
        }
        many.Deals.Add(new Deployment { Id = 3, Place = "a~1", Brief = 1001 });
        DeployFile cutDown = DeployStore.Read(DeployStore.Write(many), out _);
        Check(cutDown.Deals.Count == DeployCatalogue.Most * 2 && cutDown.NextId > DeployCatalogue.Most * 2, "deploy: a file read never holds more than twice the deals a save keeps, and the next number is above every one read");
        // old saves: a deal written with fewer fields (a version before a field was added) loads, the missing ones defaulted
        string oldLine = text;
        int firstRecord = oldLine.IndexOf("d:", StringComparison.Ordinal) + 2;
        string record = oldLine.Substring(firstRecord, oldLine.IndexOf(';', firstRecord) - firstRecord);
        string[] fields = record.Split('|');
        string tooShort = oldLine.Substring(0, firstRecord) + string.Join("|", fields.Take(43)) + ";";
        DeployFile old = DeployStore.Read(tooShort, out _);
        Check(old.Deals.Count == 1 && old.Deals[0].Id == f.Deals[0].Id && old.Deals[0].Perf0 == 0 && old.Deals[0].Renews == 0 && old.Deals[0].Value == f.Deals[0].Value, "deploy: a record from before the last fields were added loads with them at their defaults");
    }

    // ---------------------------------------------------------------- the sources

    private static IEnumerable<string> DepSourceFiles(string relative, string pattern = "*.cs")
    {
        string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts", relative));
        return Directory.Exists(dir) ? Directory.GetFiles(dir, pattern).Select(File.ReadAllText).ToArray() : new string[0];
    }

    private static void DepSources()
    {
        string rules = string.Concat(DepSourceFiles(@"Tech\Deploy").Where(s => !s.Contains("class TechApp") && !s.Contains("class DeployGuide") && !s.Contains("class DeployGame")));
        Check(!Regex.IsMatch(string.Concat(DepSourceFiles(@"Tech\Deploy")), @"\b(void|IEnumerator)\s+(Update|LateUpdate|FixedUpdate)\s*\("), "deploy sources: nothing of the feature has an Update, so nothing runs a frame");
        Check(!rules.Contains("UnityEngine") && !rules.Contains("BuildingRegistration") && !rules.Contains("using UI.") && !rules.Contains("Settings."),
            "deploy sources: the rules, the catalogue, the store and the views know no Unity or game type and read no option");
        string links = ModSource(@"Wiring\Wiring.DeployLinks.cs");
        int callbacks = Regex.Matches(links, @"private static (string|SessionOutcome) (Blocked|Subject|Apply)\(").Count, tries = Regex.Matches(links, @"catch \(Exception e\)").Count, faults = Regex.Matches(links, @"Fault\(""DeployLinks\.").Count;
        Check(callbacks == 3 && tries >= 4 && faults >= 4 && links.Contains("Delegable = false") && links.Contains("OwnDesk = true") && links.Contains("SessionRegistry.Remove(MeetId)") && links.Contains("DeployBridges.Reset()"),
            "deploy sources: each session callback is guarded and calls the wiring's Fault, the meeting is the owner's own desk alone, and it is taken out when the part stops");
        string director = ModSource(@"Tech\TechDirector.Deploy.cs"), main = ModSource(@"Tech\TechDirector.cs"), firms = ModSource(@"Tech\TechDirector.Firms.cs");
        Check(main.Contains("Settings.TechDeploy && _firmsOn") && main.Contains("StartDeploy();") && main.Contains("StopDeploy(true);") && main.Contains("DeployDay(Save.Day);") && main.Contains("WriteDeploy(Save.modData);")
              && director.Contains("if (!_deployOn)") && director.Contains("HotSpots.Slot(\"Tech: day, deployments\")") && main.Contains("using var deploy = HotSpots.Time(HotDayDeploy);"),
            "deploy sources: the part starts and stops with its option and the firms part, runs in the tech director's day under a hot spot of its own, and is saved with the rest");
        int support = firms.IndexOf("DeploySupport(firm, ref engineering);", StringComparison.Ordinal), contracted = firms.IndexOf("firm.Contracted = c.Engineering - engineering;", StringComparison.Ordinal),
            pay = firms.IndexOf("DeployFirmDay(firm, day, level);", StringComparison.Ordinal), dated = firms.IndexOf("int dated = day - 1;", StringComparison.Ordinal);
        Check(support > 0 && support < contracted && pay > 0 && pay < dated, "deploy sources: the deals take the engineers' points before the products and add their pay to the firm's takings of the day before it is booked");
        int todaySelf = director.IndexOf("firm.TodaySelf += today;", StringComparison.Ordinal), cost = director.IndexOf("FirmsGame.Cost(today, FirmsGame.ServicesKey, client, firm.File.Name, day - 1);", StringComparison.Ordinal),
            today = director.IndexOf("firm.Today += today;", StringComparison.Ordinal);
        Check(today > 0 && todaySelf > today && cost > todaySelf && director.Contains("DeployRules.Due(d, day)"), "deploy sources: the firm is paid what the deal was billed, and the books of an own client pay the same sum and the listing does not count it");
        string moves = ModSource(@"Tech\Firms\MoveRules.More.cs"), moveDirector = ModSource(@"Tech\TechDirector.Moves.cs");
        Check(moves.Contains("public DeployFile Deploy;") && moves.Contains("Deploy(x.Deploy, from, to, whole, replaced, ref n);") && moveDirector.Contains("MoveRules.PartDeploy") && moveDirector.Contains("Deploy = (parts & MoveRules.PartDeploy) != 0 && _deployOn ? _deploy : null"),
            "deploy sources: the deals follow a firm when it moves");
        // the option: its settings, its label and tip, its row on the options page, the feature list entry and the save line
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), list = ModSource(@"Meta\FeatureList.Economy.cs");
        Check(settings.Contains("TechDeployId = \"tech_deployments\"") && settings.Contains("TechDeploy = Bool(modId, TechDeployId, TechDeploy);") && settings.Contains("public static bool TechDeploy = true;") && mod.Contains("AddToggle(Settings.TechDeployId")
              && tree.Contains("S(\"techdeploy\").For(\"tech_deploy\").Opt(\"tech_deployments\", \"tech_sector\")") && list.Contains("Tech.DeployGuide.Register();"), "deploy sources: the option is on by default, read from the settings, on the options page and in the feature list");
        string guide = string.Concat(DepSourceFiles(@"Tech\Deploy", "DeployGuide.cs"));
        Check(guide.Contains(".Owns(Settings.TechDeployId)") && guide.Contains(".Data(DeployStore.Key)") && guide.Contains(".ResetData(") && guide.Contains("reallife_dep_test_offer") && guide.Contains("reallife_dep_test_sign") && guide.Contains("reallife_dep_test_month")
              && mod.Contains("reallife_dep_test_offer") && mod.Contains("reallife_dep_test_sign") && mod.Contains("reallife_dep_test_month"), "deploy sources: the feature's entry owns its option, its save line and its tests, and the tests are on the options page");
        // the desk meeting and its fallback share one answer; the page offers the answer only when there is no desk
        string app = string.Concat(DepSourceFiles(@"Tech\Deploy", "TechApp.Deploy.cs")), live = ModSource(@"Ui\Tech\TechLive.Deploy.cs"), session = ModSource(@"Tech\TechDirector.Deploy.Desk.cs");
        Check(session.Contains("DeploySign(d.Id, open, form, kind, out key, out pairs)") && app.Contains("_director.DeploySign(id, _useOpen, _useForm, _useKind") && live.Contains("_d.DeploySign(id, open, form, kind")
              && app.Contains("!TechBridges.DesksNow()") && live.Contains("TechBridges.DesksNow()") && app.Contains("GameConfirm.Show(") && live.Contains("Ask(\"reallife_dep_confirm_end_title\""),
            "deploy sources: the desk meeting and the page without a desk make the same answer, on both interfaces, and an early end asks first");
        // no coloured bar down the edge of anything the feature draws
        string drawn = app + live + string.Concat(DepSourceFiles(@"Tech\Deploy", "DeployViews.cs"));
        Check(!Regex.IsMatch(drawn, @"(?i)accent|spine|edge ?bar|stripe"), "deploy sources: no coloured bar is drawn along any edge");
        // the checks themselves are in the suite
        string program = File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\RealLifeOverhaul.Build\EconomyCheck\Program.cs")));
        Check(program.Contains("args[0] == \"--techdeploy\"") && program.Contains("        TechDeploy();"), "deploy sources: the checks run alone with --techdeploy and in the whole suite");
    }
}
