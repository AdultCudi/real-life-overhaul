using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

// Products at work for clients, stage 2 (effects and the rival side), 15 Dec 2026. The customers an own business gains and the clients it may be, what a deal does to a listed client's share
// price and a department's trust, the base a product reaches, the rival side (who serves a client, its shopping window, who takes a lapsed offer, the rivals' news), the page's lines for
// all of it, and the sources that wire it. Run with --techdeploy, and in the whole suite.
internal static partial class Program
{
    private static void DepStage2()
    {
        DepRivals();
        DepRivalOffers();
        DepRivalNews();
        DepEffects();
        DepOwnOffers();
        DepEffectPages();
        DepStage2Sources();
    }

    // Every (client, brief) pair a rival may serve: each department, and each listed company of a trade brief's pool that is big enough for it.
    private static List<KeyValuePair<DeployClass, KeyValuePair<int, DeployBrief>>> DepPairs()
    {
        var list = new List<KeyValuePair<DeployClass, KeyValuePair<int, DeployBrief>>>();
        foreach (DeployBrief b in DeployCatalogue.Briefs)
        {
            if (b.Class == DeployClass.Department)
            {
                list.Add(new KeyValuePair<DeployClass, KeyValuePair<int, DeployBrief>>(DeployClass.Department, new KeyValuePair<int, DeployBrief>(b.Id, b)));
                continue;
            }
            foreach (CompanyDef c in ClientFilter.Pool(b.Trade))
            {
                if ((int)DeployCatalogue.SizeOf(c.Size) >= b.SizeLeast)
                {
                    list.Add(new KeyValuePair<DeployClass, KeyValuePair<int, DeployBrief>>(DeployClass.Listed, new KeyValuePair<int, DeployBrief>(c.Id, b)));
                }
            }
        }
        return list;
    }

    // A fingerprint of the rival products and the markets a rival rule reads, to prove that asking changes none of it.
    private static long DepWorldPrint(SectorFile s)
    {
        long h = 17;
        foreach (RivalProduct r in s.Rivals)
        {
            h = h * 31 + r.Id * 7 + r.Features * 13 + r.Bugs * 17 + r.Tier * 19 + r.LastShip * 23 + r.Market * 29 + r.Customers;
        }
        for (int m = 0; m < (int)SectorMarket.Count; m++)
        {
            h = h * 31 + s.Markets[m].Features + s.Markets[m].Count + s.Markets[m].PriceSum;
        }
        return h;
    }

    // ---------------------------------------------------------------- the rival side: incumbents, windows, marks

    private static void DepRivals()
    {
        SectorFile a = SectorFresh(7), b2 = SectorFresh(901);   // a second instance and a save of another seed: the same answers
        List<KeyValuePair<DeployClass, KeyValuePair<int, DeployBrief>>> pairs = DepPairs();
        int same = 0, withOne = 0, windowOk = 0, stable = 0;
        var lanes = new int[2];
        foreach (var p in pairs)
        {
            DeployClass cls = p.Key;
            int client = p.Value.Key;
            DeployBrief br = p.Value.Value;
            RivalProduct x = DeployRules.Incumbent(a, cls, client, br, 100), y = DeployRules.Incumbent(b2, cls, client, br, 100), z = DeployRules.Incumbent(a, cls, client, br, 100);
            RivalProduct later = DeployRules.Incumbent(a, cls, client, br, 300);
            same += (x == null ? 0 : x.Id) == (y == null ? 0 : y.Id) && (x == null ? 0 : x.Id) == (z == null ? 0 : z.Id) ? 1 : 0;
            withOne += x != null ? 1 : 0;
            lanes[(int)br.Lane] += x != null ? 1 : 0;
            stable += (x == null ? 0 : x.Id) == (later == null ? 0 : later.Id) ? 1 : 0;
            int open = 0;
            for (int day = 0; day < DeployCatalogue.TermDays; day++)
            {
                open += DeployRules.InWindow(cls, client, br.Lane, day) ? 1 : 0;
            }
            windowOk += open == DeployCatalogue.WindowDays ? 1 : 0;
        }
        int share = pairs.Count > 0 ? withOne * 1000 / pairs.Count : 0;
        Check(pairs.Count > 200 && same == pairs.Count, "deploy rivals: the same client, lane and day give the same incumbent on repeat, on a second instance and in a save of another seed (" + pairs.Count + " pairs)");
        Check(share >= 350 && share <= 450 && lanes[0] > 0 && lanes[1] > 0, "deploy rivals: a rival already serves " + share / 10 + "." + share % 10 + " per cent of all client and lane pairs, in both lanes (35 to 45)");
        Check(stable * 10 >= pairs.Count * 9, "deploy rivals: an incumbent stays the incumbent from one season to the next unless the rivals themselves change (" + stable + " of " + pairs.Count + ")");
        Check(windowOk == pairs.Count && DeployCatalogue.WindowDays == 14 && DeployCatalogue.TermDays == 360, "deploy rivals: every pair's shopping window is open " + DeployCatalogue.WindowDays + " days of each " + DeployCatalogue.TermDays + " day term");
        // the windows are staggered, not one day for all, and the window's first and last day are the ones the phase says
        var offsets = new HashSet<int>();
        bool bounds = true;
        foreach (var p in pairs.Take(120))
        {
            DeployBrief br = p.Value.Value;
            offsets.Add(DeployRules.WindowOffset(p.Key, p.Value.Key, br.Lane));
            DeployRules.Window(p.Key, p.Value.Key, br.Lane, 40, out int from, out int to);
            bool inside = DeployRules.InWindow(p.Key, p.Value.Key, br.Lane, 40);
            bounds &= to - from == DeployCatalogue.WindowDays - 1 && DeployRules.InWindow(p.Key, p.Value.Key, br.Lane, from) && DeployRules.InWindow(p.Key, p.Value.Key, br.Lane, to)
                      && !DeployRules.InWindow(p.Key, p.Value.Key, br.Lane, to + 1) && !DeployRules.InWindow(p.Key, p.Value.Key, br.Lane, from - 1) && (inside ? from <= 40 && 40 <= to : from > 40);
        }
        Check(offsets.Count > 60 && bounds, "deploy rivals: the windows are staggered over the term by hash, and the days a window opens and closes are the days it says");
        // a rival's marks are the player's rules on its numbers
        bool marks = true;
        foreach (RivalProduct r in a.Rivals)
        {
            DeployMarks mine = DeployRules.RivalMarks(r, a);
            SectorMarketDay md = a.Markets[r.Market];
            int going = md.Count > 0 ? md.Average : FirmsCatalogue.RivalFeaturesAtStart[SectorRules.BuyersOf(r.Market)];
            var asProduct = new Product { Id = 1, Place = "x~1", Kind = (int)ProductKind.Saas, Segment = SectorRules.BuyersOf(r.Market), Stage = 1, Features = r.Features, Bugs = r.Bugs, Tier = r.Tier };
            DeployMarks viaPlayer = DeployRules.Marks(asProduct, new Crew { Security = mine.Security }, going, md.Going);
            // the bugs a rival can hold: its features times 12 and 10 is the player's allowance of the same features
            marks &= viaPlayer.Accuracy == mine.Accuracy && viaPlayer.Reliability == mine.Reliability && viaPlayer.Price == mine.Price && viaPlayer.Security == mine.Security
                     && FirmsRules.Allowance(asProduct) == Math.Max(1, r.Features) * DeployCatalogue.RivalRoom + DeployCatalogue.RivalRoomBase;
            marks &= r.Startups ? mine.Security == DeployCatalogue.RivalSecurityStartup : mine.Security >= 300 && mine.Security <= 1000;
        }
        Check(marks && a.Rivals.Count > 10, "deploy rivals: a rival product's marks are the player's own functions on its features, bugs, price and its maker's name (" + a.Rivals.Count + " products)");
        // a rival serves a brief only if sold to businesses and 60 per cent as accurate as it asks
        bool meets = true;
        foreach (RivalProduct r in a.Rivals)
        {
            foreach (DeployBrief br in DeployCatalogue.Briefs.Take(8))
            {
                bool should = DeployRules.Serves(r) && DeployRules.RivalMarks(r, a).Accuracy * 1000L >= br.Need[(int)DeployMark.Accuracy] * (long)DeployCatalogue.IncumbentAccuracy;
                meets &= DeployRules.RivalMeets(r, a, br) == should;
            }
            meets &= DeployRules.Serves(r) == (r.Market == (int)SectorMarket.BusinessSoftware || r.Market == (int)SectorMarket.EnterpriseSoftware || r.Market == (int)SectorMarket.Licences
                                               || r.Market == (int)SectorMarket.BusinessAi || r.Market == (int)SectorMarket.EnterpriseAi);
        }
        Check(meets, "deploy rivals: a rival product serves a brief only in a market for businesses and at 60 per cent of the accuracy the brief asks");
        // a rival that stops shipping drifts as the player's would, a model faster
        RivalProduct any = a.Rivals.First(r => DeployRules.Serves(r) && r.Market == (int)SectorMarket.BusinessSoftware);
        RivalProduct model = a.Rivals.FirstOrDefault(r => r.Market == (int)SectorMarket.BusinessAi || r.Market == (int)SectorMarket.EnterpriseAi);
        int shipped = any.LastShip;
        int d0 = DeployRules.RivalDrift(any, shipped + DeployCatalogue.DriftFree), d1 = DeployRules.RivalDrift(any, shipped + DeployCatalogue.DriftFree + 100), d2 = DeployRules.RivalDrift(any, shipped + 5000);
        Check(d0 == 0 && d1 == 100 && d2 == DeployCatalogue.DriftMost && (model == null || DeployRules.RivalDrift(model, model.LastShip + DeployCatalogue.DriftFree + 50) == 100),
            "deploy rivals: a rival product that has stopped shipping drifts after 90 days as the player's does, a model twice as fast, at most 250");
        // an own business has no rival, and with the rival side off (no markets) nothing is held, taken or told
        DeployBrief lift = DepBrief(DeployLane.Lift);
        var dealOwn = new Deployment { Class = (int)DeployClass.Own, Brief = lift.Id };
        var dealListed = new Deployment { Class = (int)DeployClass.Listed, Brief = lift.Id, Client = ClientFilter.Pool(lift.Trade)[0].Id, ClientName = "x" };
        Check(DeployRules.Incumbent(a, DeployClass.Own, 0, lift, 100) == null && DeployRules.CardFor(a, dealOwn, lift, 100) == null && DeployRules.Incumbent(null, DeployClass.Listed, dealListed.Client, lift, 100) == null
              && DeployRules.OpenTo(null, DeployClass.Listed, dealListed.Client, lift, 100) && DeployRules.Taker(null, DeployClass.Listed, dealListed.Client, lift, 100) == null
              && DeployRules.CardFor(null, dealListed, lift, 100) == null && !DeployRules.RivalNews(null, null, 100, out DeployRivalNews none) && none.Brief == null,
            "deploy rivals: an own business has no rival, and with the tech markets off nobody serves a client, takes an offer or makes news");
        // OpenTo: open in the window, closed outside it to a healthy incumbent, open to a weak one
        bool gate = true;
        int shut = 0, opened = 0;
        foreach (var p in pairs.Where(p => DeployRules.Incumbent(a, p.Key, p.Value.Key, p.Value.Value, 100) != null).Take(80))
        {
            DeployBrief br = p.Value.Value;
            RivalProduct inc = DeployRules.Incumbent(a, p.Key, p.Value.Key, br, 100);
            for (int day = 0; day < DeployCatalogue.TermDays; day += 7)
            {
                bool inWin = DeployRules.InWindow(p.Key, p.Value.Key, br.Lane, day);
                bool strong = DeployRules.RivalPerf(inc, a, br, day) >= DeployCatalogue.IncumbentWeak;
                bool open = DeployRules.OpenTo(a, p.Key, p.Value.Key, br, day);
                gate &= open == (inWin || !strong);
                shut += !open ? 1 : 0;
                opened += open && inWin ? 1 : 0;
            }
        }
        Check(gate && shut > 100 && opened > 5, "deploy rivals: a client a rival serves is open to the player only in its shopping window or when the rival rates under 6 out of 10 (" + shut + " closed, " + opened + " in a window)");
        // a weak rival, by its own drift, opens its client: the same pair, the rival having stopped shipping for years
        SectorFile stale = SectorFresh(7);
        foreach (RivalProduct r in stale.Rivals)
        {
            r.LastShip = -4000;
            r.Features = 1;
            r.Bugs = 400;
        }
        int weakPairs = 0, weakShut = 0, freshShut = 0, lower = 0;
        foreach (var p in pairs.Take(400))
        {
            RivalProduct inc = DeployRules.Incumbent(stale, p.Key, p.Value.Key, p.Value.Value, 100), was = DeployRules.Incumbent(a, p.Key, p.Value.Key, p.Value.Value, 100);
            freshShut += was != null && !DeployRules.OpenTo(a, p.Key, p.Value.Key, p.Value.Value, 100) ? 1 : 0;
            if (inc != null)
            {
                weakPairs++;
                weakShut += DeployRules.OpenTo(stale, p.Key, p.Value.Key, p.Value.Value, 100) ? 0 : 1;
                lower += was != null && DeployRules.RivalPerf(inc, stale, p.Value.Value, 100) < DeployRules.RivalPerf(was, a, p.Value.Value, 100) ? 1 : 0;
            }
        }
        // (a rival of one feature meets few briefs, so it holds fewer clients: those it does hold rate far lower, and fewer of them are shut)
        Check(weakPairs > 0 && freshShut > 0 && weakShut * 2 < freshShut + 1 && lower * 10 >= weakPairs * 9,
            "deploy rivals: a rival product that has stopped improving and is full of bugs rates far lower and holds far fewer clients shut (" + weakShut + " shut of " + weakPairs + ", against " + freshShut + " before)");
        // the page's card: the incumbent and the best rival, with a rating, and nothing touched
        var f0 = new DeployFile { Seed = 3 };
        string before = DeployStore.Write(f0);
        long worldBefore = DepWorldPrint(a);
        int cards = 0, cardsOk = 0;
        foreach (var p in pairs.Take(300))
        {
            var d = new Deployment { Class = (int)p.Key, Client = p.Value.Key, Brief = p.Value.Value.Id, ClientName = "c" };
            RivalCard c = DeployRules.CardFor(a, d, p.Value.Value, 120);
            cards++;
            cardsOk += c != null && (c.Incumbent == null || (c.IncumbentPerf >= 0 && c.WindowTo - c.WindowFrom == DeployCatalogue.WindowDays - 1)) && (c.Best == null || DeployRules.RivalMeets(c.Best, a, p.Value.Value)) ? 1 : 0;
        }
        Check(cards == cardsOk && DeployStore.Write(f0) == before && DepWorldPrint(a) == worldBefore, "deploy rivals: the rival side reads the shared markets and the clients and changes nothing of the player's file or the rivals' (" + cards + " cards)");
    }

    // ---------------------------------------------------------------- the rival side: offers and what becomes of the ones nobody answers

    private static void DepRivalOffers()
    {
        SectorFile world = SectorFresh(5);
        Firm firm = DepFirm(FirmKind.Consultancy, 1000);
        int open = 0, gated = 0, blocked = 0;
        for (int mode = 0; mode < 2; mode++)
        {
            var f = new DeployFile { Seed = 21 };
            var notes = new List<DeployNote>();
            int made = 0;
            for (int day = 100; day < 1900; day++)
            {
                DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
                made += DeployRules.Offers(f, new List<DeployInput> { input }, null, day, 0, notes, mode == 0 ? null : world);
                foreach (Deployment d in f.Deals.Where(d => d.Open && d.Offered == day).ToList())
                {
                    DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
                    if (mode == 1 && d.K != DeployClass.Own)
                    {
                        blocked += DeployRules.OpenTo(world, d.K, d.Client, b, day) ? 0 : 1;   // an offer made to a client a rival holds outside its window
                    }
                    DeployRules.Decline(d, day);
                }
                DeployRules.Lapse(f, day, notes, null);
            }
            if (mode == 0)
            {
                open = made;
            }
            else
            {
                gated = made;
            }
        }
        Check(open > 40 && gated > 15 && gated <= open && blocked == 0, "deploy rivals: with the rival side on no offer is made to a client a rival holds outside its window, and fewer are made than with it off (" + gated + " against " + open + ")");
        // an offer nobody answers is lost to the rival that serves the work, or the best that meets it; renewals, own offers and the rival side off simply lapse
        DeployBrief lift = DepBrief(DeployLane.Lift);
        CompanyDef client = ClientFilter.Pool(lift.Trade)[0];
        int lostTo = 0, lapsedOff = 0, lapsedRenew = 0, lapsedOwn = 0, lost = 0, noted = 0;
        DeployBrief[] listed = DeployCatalogue.Briefs.Where(x => x.Class == DeployClass.Listed).ToArray();
        for (int i = 0; i < 30; i++)
        {
            DeployBrief b = listed[i % listed.Length];
            CompanyDef c = ClientFilter.Pool(b.Trade).First(x => (int)DeployCatalogue.SizeOf(x.Size) >= b.SizeLeast);
            var f = new DeployFile { Seed = 2 };
            DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
            Deployment d = DepOffer(f, input, b, 100);
            d.Client = c.Id;
            d.ClientName = c.Name;
            var notes = new List<DeployNote>();
            DeployRules.Lapse(f, 100 + DeployCatalogue.OfferDays + 1, notes, world);
            RivalProduct taker = DeployRules.Taker(world, DeployClass.Listed, c.Id, b, d.OfferEnd);
            lost += d.At == DeployStage.Lost ? 1 : 0;
            lostTo += d.At == DeployStage.Lost && taker != null && d.LostTo == taker.Id && DeployRules.RivalById(world, d.LostTo) == taker ? 1 : 0;
            noted += notes.Count == 1 && notes[0].Kind == (d.At == DeployStage.Lost ? DeployRules.NoteLost : DeployRules.NoteLapsed) ? 1 : 0;
            Deployment off = DepOffer(f, input, b, 100);
            off.Client = c.Id;
            DeployRules.Lapse(f, 100 + DeployCatalogue.OfferDays + 1, null, null);
            lapsedOff += off.At == DeployStage.Lapsed && off.LostTo == -1 ? 1 : 0;
            Deployment renew = DepOffer(f, input, b, 100);
            renew.Client = c.Id;
            renew.Renews = 99;
            DeployRules.Lapse(f, 100 + DeployCatalogue.OfferDays + 1, null, world);
            lapsedRenew += renew.At == DeployStage.Lapsed ? 1 : 0;
            Deployment own = DepOffer(f, input, b, 100, DeployClass.Own);
            DeployRules.Lapse(f, 100 + DeployCatalogue.OfferDays + 1, null, world);
            lapsedOwn += own.At == DeployStage.Lapsed ? 1 : 0;
        }
        Check(lost >= 25 && lostTo == lost && noted == 30 && lapsedOff == 30 && lapsedRenew == 30 && lapsedOwn == 30,
            "deploy rivals: an offer nobody answers is lost to the rival that serves it (" + lost + " of 30, each says which), and a renewal, an own business's offer and an offer with the rival side off simply lapse");
        // a missing rival (the product went from the market) leaves a lost offer that says so
        var gone = new Deployment { Class = (int)DeployClass.Listed, Client = client.Id, Brief = lift.Id, ClientName = "c", LostTo = 9999, Stage = (int)DeployStage.Lost };
        RivalCard card = DeployRules.CardFor(world, gone, lift, 120);
        var words = new PlainWords();
        var lines = new List<ViewLine>();
        DeployViews.Rivals(lines, gone, lift, DepStrong(), new DeployOutside { RivalsOn = true, Card = card }, words);
        Check(card != null && card.Took == null && lines.Any(l => l.Key == "reallife_dep_rival_took_gone"), "deploy rivals: an offer lost to a product that has since left the market says that it did");
    }

    // ---------------------------------------------------------------- the rivals' news

    private static void DepRivalNews()
    {
        SectorFile world = SectorFresh(9), other = SectorFresh(4000);
        var mine = new DeployFile { Seed = 77 };
        long worldBefore = DepWorldPrint(world);
        string fileBefore = DeployStore.Write(mine);
        int days = 3650, told = 0, repeat = 0, second = 0, holdings = 0, badClient = 0, mixed = 0;
        var kinds = new int[3];
        var byDay = new Dictionary<int, DeployRivalNews>();
        for (int day = 100; day < 100 + days; day++)
        {
            bool ok = DeployRules.RivalNews(world, mine, day, out DeployRivalNews n);
            bool again = DeployRules.RivalNews(world, mine, day, out DeployRivalNews m);
            bool two = DeployRules.RivalNews(other, null, day, out DeployRivalNews o);
            repeat += ok == again && (!ok || (n.Rival == m.Rival && n.Kind == m.Kind && n.Client == m.Client && n.Variant == m.Variant)) ? 1 : 0;
            second += ok == two && (!ok || (n.Rival == o.Rival && n.Kind == o.Kind && n.Client == o.Client && n.Variant == o.Variant)) ? 1 : 0;
            if (!ok)
            {
                continue;
            }
            told++;
            byDay[day] = n;
            kinds[n.Kind]++;
            if (n.Class == DeployClass.Listed)
            {
                CompanyDef c = MarketCatalogue.Find(n.Client);
                holdings += c == null || c.Holding || c.Pipeline || c.Sector == MarketSector.Software ? 1 : 0;
                badClient += c == null || n.ClientName != c.Name ? 1 : 0;
            }
            else
            {
                badClient += n.Brief == null || n.Brief.Id != n.Client || n.ClientName != n.Brief.Name ? 1 : 0;
            }
            mixed += n.Variant >= 0 && n.Variant < DeployRules.Variants && n.Brief != null && n.Rival >= 0 && n.Rival < world.Rivals.Count && DeployRules.RivalMeets(world.Rivals[n.Rival], world, n.Brief) ? 1 : 0;
        }
        Check(repeat == days && second == days, "deploy rivals: the same day gives the same news on repeat and on a second instance of another save (" + told + " pieces in " + days + " days)");
        Check(told > 60 && told < 1200 && kinds[0] > kinds[1] && kinds[0] > kinds[2] && kinds[1] > 0 && kinds[2] > 0 && mixed == told,
            "deploy rivals: at most one piece a day, a signing most often, then good months and failures, each by a rival product that meets the brief (" + kinds[0] + " signings, " + kinds[1] + " good months, " + kinds[2] + " failures)");
        Check(holdings == 0 && badClient == 0, "deploy rivals: the rivals' news is never about a rival tycoon's holding, a software company or a company not in the catalogue");
        Check(DeployStore.Write(mine) == fileBefore && DepWorldPrint(world) == worldBefore, "deploy rivals: the news changes nothing of the player's file or the rivals'");
        // the day's rival draw is cheap: the news, and an offer's look at its client, a day over ten years
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int day = 0; day < 3650; day++)
        {
            DeployRules.RivalNews(world, mine, day, out DeployRivalNews _);
        }
        double perDay = watch.Elapsed.TotalMilliseconds / 3650;
        watch.Restart();
        DeployBrief probe = DepBrief(DeployLane.Shield);
        CompanyDef client = ClientFilter.Pool(probe.Trade)[0];
        for (int day = 0; day < 3650; day++)
        {
            DeployRules.OpenTo(world, DeployClass.Listed, client.Id, probe, day);
        }
        double perLook = watch.Elapsed.TotalMilliseconds / 3650;
        Check(perDay < 0.25 && perLook < 0.5, "deploy rivals: the rival news costs " + perDay.ToString("0.000") + " ms a day and a look at a client " + perLook.ToString("0.000") + " ms (under 0.25 and 0.5)");
        // the player's own deal at a client keeps the rival from making news there
        int skipped = 0, tried = 0;
        foreach (KeyValuePair<int, DeployRivalNews> kv in byDay.Take(40))
        {
            var held = new DeployFile { Seed = 77 };
            var d = new Deployment { Id = 1, Class = (int)kv.Value.Class, Client = kv.Value.Client, Brief = kv.Value.Brief.Id, Stage = (int)DeployStage.Active, Start = kv.Key - 5, End = kv.Key + 300 };
            held.Deals.Add(d);
            tried++;
            bool ok = DeployRules.RivalNews(world, held, kv.Key, out DeployRivalNews n);
            skipped += !ok || n.Client != kv.Value.Client || n.Brief.Lane != kv.Value.Brief.Lane ? 1 : 0;
        }
        Check(tried > 10 && skipped == tried, "deploy rivals: a rival makes no news at a client the player holds in that lane");
        // the market mood a piece brings is the player's own figures, far inside what the tape bounds
        Check(DeployRules.NewsMood(DeployRules.NewsSigned) == DeployCatalogue.MoodSigned && DeployRules.NewsMood(DeployRules.NewsGood) == DeployCatalogue.MoodGood && DeployRules.NewsMood(DeployRules.NewsHack) == DeployCatalogue.MoodHack
              && DeployCatalogue.MoodMost * 100 <= MarketInputs.CompanyMicrosMost && Math.Abs(DeployCatalogue.MoodHack) * 100 <= MarketInputs.CompanyMicrosMost,
            "deploy rivals: a rival's news moves a listed client's price by the player's own figures, and nothing a deal can do reaches the most the market's tape allows");
    }

    // ---------------------------------------------------------------- effects on the client

    private static Deployment DepOwnDeal(DeployFile f, string place, DeployBrief b, int uplift, DeployStage stage)
    {
        var d = new Deployment { Id = f.Next(), Class = (int)DeployClass.Own, ClientPlace = place, Brief = b.Id, Uplift = uplift, Stage = (int)stage, Place = "f~1", Start = 100, End = 500 };
        f.Deals.Add(d);
        return d;
    }

    private static void DepEffects()
    {
        DeployBrief lift = DepBrief(DeployLane.Lift), shield = DepBrief(DeployLane.Shield);
        var f = new DeployFile { Seed = 8 };
        var into = new Dictionary<string, int>();
        Deployment shop = DepOwnDeal(f, "shop~1", lift, 45, DeployStage.Active), pilot = DepOwnDeal(f, "shop~2", lift, 90, DeployStage.Pilot), guard = DepOwnDeal(f, "shop~3", shield, 80, DeployStage.Active);
        DepOwnDeal(f, "shop~4", lift, 50, DeployStage.Declined);
        DepOwnDeal(f, "shop~5", lift, 50, DeployStage.Ended);
        Deployment twin = DepOwnDeal(f, "shop~1", lift, 40, DeployStage.Active);
        var listed = new Deployment { Id = f.Next(), Class = (int)DeployClass.Listed, Client = 5, ClientPlace = "x~1", Brief = lift.Id, Uplift = 70, Stage = (int)DeployStage.Active };
        f.Deals.Add(listed);
        DeployRules.Footfalls(f, into);
        Check(into.Count == 2 && into["shop~1"] == DeployCatalogue.OwnFootfallMost && into["shop~2"] == DeployCatalogue.OwnFootfallMost && !into.ContainsKey("shop~3") && !into.ContainsKey("shop~4") && !into.ContainsKey("shop~5") && !into.ContainsKey("x~1"),
            "deploy effects: an own business has at most " + DeployCatalogue.OwnFootfallMost + " per cent more customers, from its lift deals at work or on pilot alone: not a security deal, an ended or declined one, or another class");
        f.Deals.Remove(twin);
        DeployRules.Footfalls(f, into);
        Check(into["shop~1"] == 4 && DeployRules.FootfallPct(shop, lift) == 4 && DeployRules.FootfallPct(guard, shield) == 0 && DeployRules.FootfallPct(listed, lift) == 0 && DeployRules.LiftOf(guard, shield) == 0
              && DeployRules.LiftOf(pilot, lift) == DeployCatalogue.OwnFootfallMost * 10 && DeployRules.LiftOf(listed, lift) == 70 && DeployRules.LiftOf(shop, lift) == 40 && DeployRules.OwnLift(59) == 50
              && DeployRules.OwnLift(-3) == 0 && DeployRules.OwnLift(61) == 60,
            "deploy effects: the customers an own business gains are a tenth of the deal's lift in thousandths, held to six, and a security deal and another class lift nothing that way");
        DeployRules.Footfalls(null, into);
        Check(into.Count == 0, "deploy effects: with no file (the option off) nobody has a figure of ours, and each business that had one is written again");
        // the bridge writes only on a change
        var had = new Dictionary<string, int> { { "a~1", 3 }, { "b~1", 4 }, { "c~1", 5 } };
        var now = new Dictionary<string, int> { { "a~1", 3 }, { "b~1", 6 }, { "d~1", 2 } };
        var changed = new List<string>();
        DeployRules.Changed(had, now, changed);
        var sameOnes = new List<string> { "x" };
        DeployRules.Changed(now, new Dictionary<string, int>(now), sameOnes);
        Check(changed.OrderBy(x => x).SequenceEqual(new[] { "b~1", "c~1", "d~1" }) && sameOnes.Count == 0, "deploy effects: only a business whose figure changed, appeared or went is written again");
        // what the product reaches at the client
        CompanyDef mid = MarketCatalogue.All.First(c => !c.Holding && !c.Pipeline && DeployCatalogue.SizeOf(c.Size) == DeploySize.Mid), large = MarketCatalogue.All.First(c => !c.Holding && !c.Pipeline && DeployCatalogue.SizeOf(c.Size) == DeploySize.Large),
            small = MarketCatalogue.All.First(c => !c.Holding && !c.Pipeline && DeployCatalogue.SizeOf(c.Size) == DeploySize.Small);
        long coverMid = DeployRules.CoveredYear(DeployClass.Listed, (int)DeploySize.Mid, mid.Id, 0), coverLarge = DeployRules.CoveredYear(DeployClass.Listed, (int)DeploySize.Large, large.Id, 0),
            coverSmall = DeployRules.CoveredYear(DeployClass.Listed, (int)DeploySize.Small, small.Id, 0);
        Check(coverMid == (long)mid.RevenueM * 100000000L * 100 / 10000 && coverLarge == (long)large.RevenueM * 100000000L * 30 / 10000 && coverSmall == (long)small.RevenueM * 100000000L * 200 / 10000
              && DeployRules.CoveredYear(DeployClass.Department, 0, 1101, 0) == DeployCatalogue.DepartmentCovered && DeployRules.CoveredYear(DeployClass.Own, 0, 0, 7654321) == 7654321 && DeployRules.CoveredYear(DeployClass.Own, 0, 0, -5) == 0
              && DeployRules.CoveredYear(DeployClass.Listed, 1, -1, 0) == 0,
            "deploy effects: what a product reaches is a division of a listed company's turnover by its size, a department's own work, or an own business's takings of yesterday over a year");
        // the gain
        long year = 36500000;
        long day = DeployRules.GainDay(year, 50), month = DeployRules.GainMonth(year, 50);
        Check(day == 5000 && month == year * 50 / 1000 / 12 && DeployRules.GainDay(year, 0) == 0 && DeployRules.GainDay(0, 80) == 0 && DeployRules.GainDay(-4, 80) == 0 && DeployRules.GainDay(year, -9) == 0
              && Math.Abs(day * 365 - year * 50 / 1000) < 365 && Math.Abs(month * 12 - year * 50 / 1000) < 12,
            "deploy effects: the gain a day and a month adds up to the covered base times the lift, and is none with nothing covered, no lift or a negative figure");
        // the mood on a listed client's share price: bounded in all, only a listed company, the deal remembers the total
        var deal = new Deployment { Class = (int)DeployClass.Listed, Client = 17 };
        int total = 0, steps = 0;
        for (int i = 0; i < 100; i++)
        {
            total += DeployRules.Mood(deal, i % 5 == 4 ? DeployCatalogue.MoodBad : DeployCatalogue.MoodSigned);
            steps++;
        }
        var deptDeal = new Deployment { Class = (int)DeployClass.Department, Client = 1101 };
        var ownDeal = new Deployment { Class = (int)DeployClass.Own, ClientPlace = "a~1" };
        Check(deal.Mood == total && Math.Abs(deal.Mood) <= DeployCatalogue.MoodMost && DeployRules.Mood(deptDeal, 15) == 0 && DeployRules.Mood(ownDeal, 15) == 0 && deptDeal.Mood == 0 && DeployRules.Mood(deal, 0) == 0,
            "deploy effects: a deal moves only a listed client's share price, never more than " + DeployCatalogue.MoodMost + " basis points in all either way, and remembers how far (" + deal.Mood + " after " + steps + " moves)");
        var pushed = new Deployment { Class = (int)DeployClass.Listed, Client = 17 };
        int up = 0;
        for (int i = 0; i < 60; i++)
        {
            up += DeployRules.Mood(pushed, DeployCatalogue.MoodSigned);
        }
        int more = DeployRules.Mood(pushed, DeployCatalogue.MoodMost);
        int pull = DeployRules.Mood(pushed, -2 * DeployCatalogue.MoodMost);
        Check(up == DeployCatalogue.MoodMost && more == 0 && pull == -2 * DeployCatalogue.MoodMost && pushed.Mood == -DeployCatalogue.MoodMost,
            "deploy effects: the mood stops at its bound either way, and what moves is exactly what the deal remembers");
        Check(DeployRules.MonthMood(DeployCatalogue.GoodPerf) == DeployCatalogue.MoodGood && DeployRules.MonthMood(DeployCatalogue.GoodPerf - 1) == 0 && DeployRules.MonthMood(DeployCatalogue.BadPerf) == 0
              && DeployRules.MonthMood(DeployCatalogue.BadPerf - 1) == DeployCatalogue.MoodBad && DeployRules.MonthMood(1300) == DeployCatalogue.MoodGood && DeployRules.MonthMood(0) == DeployCatalogue.MoodBad
              && DeployRules.MonthFame(700) == 1 && DeployRules.MonthFame(699) == 0,
            "deploy effects: a month of 7 or better lifts a listed client's price by 8 basis points, a month under 4 lowers it by 8, and a good month earns a department one point of trust");
        var trust = new Deployment { Class = (int)DeployClass.Department, Client = 1101 };
        int gained = DeployRules.Trust(trust, 1) + DeployRules.Trust(trust, DeployCatalogue.FameHack);
        Check(gained == -1 && trust.Fame == -1 && DeployRules.Trust(deal, 1) == 0 && DeployRules.Trust(ownDeal, 1) == 0 && DeployRules.Trust(trust, 0) == 0 && DeployCatalogue.FamePart == 3,
            "deploy effects: only a department's deal moves the public's trust, and the deal remembers how far");
        // a month's end reaches the director as a note with the month's result, once for each bill and not for the flat licence billed at the table
        Firm firm = DepFirm(FirmKind.Consultancy, 500);
        DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
        var g = new DeployFile { Seed = 31 };
        Deployment signed = DepSigned(g, input, lift, DeployForm.Flat, false, false, 100);
        var notes = new List<DeployNote>();
        int months = 0;
        long averages = 0;
        int firstBill = -1;
        for (int d = 101; d <= 100 + 3 * FirmsCatalogue.MonthDays + 2; d++)
        {
            signed.Gave = 99;
            notes.Clear();
            DeployRules.Day(g, signed, input, d, 1, notes);
            foreach (DeployNote n in notes.Where(n => n.Kind == DeployRules.NoteMonth))
            {
                months++;
                averages += n.Amount;
                firstBill = firstBill < 0 ? d : firstBill;
            }
        }
        Check(months == 3 && firstBill == 100 + FirmsCatalogue.MonthDays && averages / 3 >= 700 && averages / 3 <= 1300, "deploy effects: each bill after the first carries the month's average result as a note (" + months + " months, the first on day " + firstBill + ")");
        // an own deal whose business is gone ends quietly; one that cannot be asked is left alone
        var h = new DeployFile { Seed = 5 };
        Deployment stays = DepOwnDeal(h, "keep~1", lift, 40, DeployStage.Active), goes = DepOwnDeal(h, "sold~1", lift, 40, DeployStage.Active), waits = DepOwnDeal(h, "sold~2", lift, 40, DeployStage.Offered);
        Deployment renews = DepOwnDeal(h, "sold~1", lift, 40, DeployStage.Offered);
        renews.Renews = goes.Id;
        int gone = DeployRules.OwnGone(h, place => place == "keep~1", 200);   // the renewal of the sold business's deal goes with the deal, not as a change of its own
        Check(gone == 2 && stays.Running && goes.At == DeployStage.Ended && waits.At == DeployStage.Declined && renews.At == DeployStage.Declined && DeployRules.OwnGone(h, null, 201) == 0 && DeployRules.OwnGone(h, place => false, 202) == 1,
            "deploy effects: a business that is sold ends its deal quietly and declines its offers and its renewal, and nothing ends when the list could not be read");
        // the booked loss has its line in the statement and its label
        Dictionary<string, string> en = LocaleFile("en");
        Check(RealLifeOverhaul.Economy.BizLines.Of("reallife_transaction_tech_deploy_loss") == RealLifeOverhaul.Economy.BizLine.Cost && en.ContainsKey("reallife_transaction_tech_deploy_loss") && en.ContainsKey("reallife_transaction_tech_deploy_loss_label")
              && en["reallife_transaction_tech_deploy_loss"].Contains("{name}"), "deploy effects: the loss at an own client is a running cost of the business in its statement, with its text and its label");
    }

    // ---------------------------------------------------------------- own businesses as clients

    private static void DepOwnOffers()
    {
        Firm firm = DepFirm(FirmKind.Consultancy, 1000);
        var shops = new List<DeployOwn>
        {
            new DeployOwn { Place = "shop~1", Name = "Corner Grocers", Trade = ClientTrade.Grocer, Year = 400000000 }, new DeployOwn { Place = "shop~2", Name = "Quiet Hotel", Trade = ClientTrade.Hotel, Year = 0 }
        };
        int ownOffers = 0, wrong = 0, listed = 0, quietOffers = 0;
        var f = new DeployFile { Seed = 14 };
        var notes = new List<DeployNote>();
        for (int day = 100; day < 4100; day++)
        {
            DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
            DeployRules.Offers(f, new List<DeployInput> { input }, shops, day, 0, notes);
            foreach (Deployment d in f.Deals.Where(d => d.Open && d.Offered == day).ToList())
            {
                DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
                if (d.K == DeployClass.Own)
                {
                    ownOffers++;
                    wrong += d.ClientPlace != "shop~1" || b.Trade != ClientTrade.Grocer || d.Client != 0 || d.Lag != 0 ? 1 : 0;
                    quietOffers += d.ClientPlace == "shop~2" ? 1 : 0;
                }
                else
                {
                    listed++;
                }
                DeployRules.Decline(d, day);
            }
            DeployRules.Lapse(f, day, null);
        }
        Check(ownOffers > 5 && wrong == 0 && quietOffers == 0 && listed > 100, "deploy own: an own business is offered a deal only for its own trade, and only if it sold something yesterday (" + ownOffers + " own offers, " + listed + " others)");
        // with no own businesses, none that sold, or the list unread, there is no own offer
        int stray = 0;
        foreach (IList<DeployOwn> own in new IList<DeployOwn>[] { null, new List<DeployOwn>(), new List<DeployOwn> { new DeployOwn { Place = "a~1", Trade = ClientTrade.Grocer, Year = 0 } } })
        {
            var g = new DeployFile { Seed = 14 };
            for (int day = 100; day < 1600; day++)
            {
                DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
                DeployRules.Offers(g, new List<DeployInput> { input }, own, day, 0, null);
                foreach (Deployment d in g.Deals.Where(d => d.Open && d.Offered == day).ToList())
                {
                    stray += d.K == DeployClass.Own ? 1 : 0;
                    DeployRules.Decline(d, day);
                }
                DeployRules.Lapse(g, day, null);
            }
        }
        Check(stray == 0, "deploy own: a player with no business that sold something, or whose businesses could not be read, is never offered an own deal");
        // an own deal signed is billed the same day, exclusive falls back to plain, and a flat licence is paid in advance as for others
        DeployBrief lift = DeployCatalogue.Briefs.First(b => b.Trade == ClientTrade.Grocer && b.Lane == DeployLane.Lift);
        var h = new DeployFile { Seed = 3 };
        DeployInput i2 = DepInput(DepProduct(features: 20), firm, DepStrong());
        Deployment own1 = DepOffer(h, i2, lift, 100, DeployClass.Own, 0);
        own1.ClientPlace = "shop~1";
        DeployRules.Sign(h, own1, DeployForm.Flat, true, false, i2.Marks, 100, 1, firm);
        Check(own1.Lag == 0 && !own1.Exclusive && own1.Owed > 0 && own1.PayDay == 100 && DeployRules.ExclusiveWhy(own1) == 1, "deploy own: an own deal bills the day it is signed, is never exclusive and pays from its own books on the day");
    }

    // ---------------------------------------------------------------- the lines of a page

    private static void DepEffectPages()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var words = new PlainWords();
        bool keys = true, pairs = true, shown = true;
        string why = string.Empty;
        SectorFile world = SectorFresh(7);
        int lines = 0, rivalLines = 0, effectLines = 0;
        foreach (DeployBrief b in DeployCatalogue.Briefs)
        {
            foreach (DeployClass cls in b.Class == DeployClass.Department ? new[] { DeployClass.Department } : new[] { DeployClass.Listed, DeployClass.Own })
            {
                foreach (int stage in new[] { (int)DeployStage.Offered, (int)DeployStage.Active, (int)DeployStage.Pilot, (int)DeployStage.Ended, (int)DeployStage.Lost, (int)DeployStage.Cancelled })
                {
                    foreach (bool rivals in new[] { true, false })
                    {
                        var f = new DeployFile { Seed = 4 };
                        Firm firm = DepFirm(FirmKind.Consultancy, 600);
                        DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
                        Deployment d = DepOffer(f, input, b, 100, cls, 1);
                        d.Client = cls == DeployClass.Department ? b.Id : cls == DeployClass.Own ? 0 : ClientFilter.Pool(b.Trade)[0].Id;
                        d.ClientPlace = cls == DeployClass.Own ? "shop~1" : string.Empty;
                        d.Stage = stage;
                        d.Start = 100;
                        d.End = 460;
                        d.Perf = 800;
                        d.PerfDays = 40;
                        d.PerfSum = 32000;
                        d.Uplift = DeployRules.UpliftOf(b, 800);
                        d.Attempts = stage == (int)DeployStage.Active && b.Lane == DeployLane.Shield ? 12 : 0;
                        d.Repelled = Math.Max(0, d.Attempts - 1);
                        d.Incidents = d.Attempts > 0 ? 1 : 0;
                        d.Gain = stage == (int)DeployStage.Active ? 4400000 : 0;
                        d.Mood = cls == DeployClass.Listed ? 23 : 0;
                        d.Fame = cls == DeployClass.Department ? 2 : 0;
                        d.LostTo = stage == (int)DeployStage.Lost ? world.Rivals[3].Id : -1;
                        var outside = new DeployOutside
                        {
                            Covered = DeployRules.CoveredYear(cls, 1, d.Client, 900000000), Footfall = 5, FootfallOn = true, RivalsOn = rivals, Day = 130, Card = rivals ? DeployRules.CardFor(world, d, b, 130) : null
                        };
                        DeployPage page = DeployViews.Page(d, b, DepStrong(), "Northgate Software", "Sales assistant", 130, 1, 0, true, words, outside);
                        var all = new List<ViewLine>(page.Result);
                        all.AddRange(page.Rivals);
                        lines += all.Count;
                        rivalLines += page.Rivals.Count;
                        effectLines += page.Result.Count;
                        shown &= cls == DeployClass.Own ? page.Rivals.Count == 0 : page.Rivals.Count > 0;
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
        }
        Check(keys && pairs && lines > 1000 && shown, "deploy effects: every effect and rival line of every brief, class and stage, with and without the rival side, has its text and every {name} it holds filled" + (why.Length > 0 ? " (" + why + ")" : string.Empty)
              + " (" + effectLines + " effect and " + rivalLines + " rival lines)");
        // each brief that lifts has its own words for a department; a company and a department differ
        DeployBrief dept = DeployCatalogue.BriefOf(1101), company = DepBrief(DeployLane.Lift);
        var d1 = new Deployment { Class = (int)DeployClass.Department, Client = 1101, ClientName = "City Treasury", Stage = (int)DeployStage.Active, Uplift = 48, Brief = 1101 };
        var d2 = new Deployment { Class = (int)DeployClass.Listed, Client = 3, ClientName = "Northgate Retail", Stage = (int)DeployStage.Active, Uplift = 48, Brief = company.Id };
        var l1 = new List<ViewLine>();
        var l2 = new List<ViewLine>();
        DeployViews.Effects(l1, d1, dept, DepStrong(), "Sales assistant", new DeployOutside { Covered = 1200000000 }, words);
        DeployViews.Effects(l2, d2, company, DepStrong(), "Sales assistant", new DeployOutside { Covered = 500000000 }, words);
        bool own = DeployCatalogue.Briefs.Where(b => b.Class == DeployClass.Department && b.Lane == DeployLane.Lift).All(b => DeployViews.EffectKey(b) != "reallife_dep_effect_lift_listed" && en.ContainsKey(DeployViews.EffectKey(b)));
        Check(l1[0].Key == "reallife_dep_effect_1101" && l2[0].Key == "reallife_dep_effect_lift_listed" && l1[0].Pairs.Contains("4.8%") && own && DeployViews.Pct(48) == "4.8%" && DeployViews.Pct(-5) == "-0.5%"
              && DeployViews.Bp(15) == "+0.15%" && DeployViews.Bp(-35) == "-0.35%" && DeployViews.Bp(105) == "+1.05%",
            "deploy effects: a department's page says what the product did for it in its own words, a company's in the general ones, with the lift to a decimal and the market's move in basis points");
        // an offer shows what it would lift, a business with business pressure off says so
        var offer = new Deployment { Class = (int)DeployClass.Listed, Client = 3, ClientName = "Northgate Retail", Stage = (int)DeployStage.Offered, Brief = company.Id };
        var pre = new List<ViewLine>();
        DeployViews.Effects(pre, offer, company, DepStrong(), "Sales assistant", new DeployOutside { Covered = 500000000 }, words);
        var offOwn = new Deployment { Class = (int)DeployClass.Own, ClientPlace = "a~1", ClientName = "Corner Grocers", Stage = (int)DeployStage.Active, Uplift = 50, Brief = company.Id };
        var pressure = new List<ViewLine>();
        DeployViews.Effects(pressure, offOwn, company, DepStrong(), "Sales assistant", new DeployOutside { Covered = 500000000, FootfallOn = false }, words);
        Check(pre.Count == 1 && pre[0].Key == "reallife_dep_effect_preview" && pressure.Count == 1 && pressure[0].Key == "reallife_dep_effect_own_off",
            "deploy effects: an offer says what it would lift, and an own deal says when business pressure is off so no customers are written");
    }

    // ---------------------------------------------------------------- the sources of the second stage

    private static void DepStage2Sources()
    {
        string links = ModSource(@"Wiring\Wiring.DeployLinks.cs"), game = ModSource(@"Tech\Deploy\DeployGame.cs"), effects = ModSource(@"Tech\TechDirector.Deploy.Effects.cs"), director = ModSource(@"Tech\TechDirector.Deploy.cs"),
            all = string.Concat(DepSourceFiles(@"Tech\Deploy")), rivals = ModSource(@"Tech\Deploy\DeployRules.Rivals.cs"), bridges = ModSource(@"Tech\Deploy\DeployBridges.cs");
        string guideSrc = string.Concat(DepSourceFiles(@"Tech\Deploy", "DeployGuide.cs")), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tests = ModSource(@"Tech\TechDirector.Deploy.Tests.cs");
        Dictionary<string, string> texts = LocaleFile("en");
        Check(guideSrc.Contains("\"reallife_dep_test_rival\"") && mod.Contains("TestDeployRival()") && tests.Contains("public void TestDeployRival()") && texts.ContainsKey("reallife_dep_test_rival")
              && texts.ContainsKey("reallife_dep_test_rival_off") && texts.ContainsKey("reallife_dep_test_rival_none") && texts.ContainsKey("reallife_dep_test_rival_done") && tests.Contains("reallife_dep_test_rival_off"),
            "deploy sources: the rival test is on the options page, in the feature's entry, and says why when the markets are off or there is no news");
        // the Ambient chain: wrap what was there, take ours off first, every call guarded
        Check(links.Contains("_ambientBefore = BusinessGame.Ambient;") && links.Contains("BusinessGame.Ambient = Ambient;") && links.Contains("BusinessGame.Ambient = _ambientBefore;")
              && links.Contains("before = _ambientBefore != null ? _ambientBefore(reg) : 0;") && links.Contains("Fault(\"DeployLinks.Ambient\"") && links.Contains("Fault(\"DeployLinks.Footfall\"")
              && links.Contains("TechDirector.DeployFootfallOf(reg)") && links.Contains("DeployBridges.Reset()"),
            "deploy sources: the customers an own business gains join business pressure's chain, wrapping what was there and putting it back, and each call is guarded");
        string wiring = ModSource(@"Wiring\Wiring.cs"), sector = ModSource(@"Wiring\Wiring.SectorLinks.cs");
        int connect = wiring.IndexOf("Step(\"the tech firms' markets and sessions\", SectorLinks.Connect);", StringComparison.Ordinal), rival = wiring.IndexOf("Step(\"rival tycoons\", RivalLinks.Connect);", StringComparison.Ordinal),
            loyal = wiring.IndexOf("Step(\"loyalty cards\", LoyaltyLinks.Connect);", StringComparison.Ordinal), disSector = wiring.IndexOf("Step(\"the tech firms' markets and sessions\", SectorLinks.Disconnect);", StringComparison.Ordinal),
            disRival = wiring.IndexOf("Step(\"rival tycoons\", RivalLinks.Disconnect);", StringComparison.Ordinal), disLoyal = wiring.IndexOf("Step(\"loyalty cards\", LoyaltyLinks.Disconnect);", StringComparison.Ordinal);
        Check(connect > 0 && connect < rival && rival < loyal && disLoyal < disRival && disRival < disSector && sector.Contains("DeployLinks.Connect();") && sector.Contains("DeployLinks.Disconnect();"),
            "deploy sources: our link is put in before the rival tycoons' and the loyalty cards' and taken out after them, so each puts back what it wrapped");
        Check(bridges.Contains("public static Func<string, bool> Footfall;") && bridges.Contains("public static Func<bool> FootfallOn;") && bridges.Contains("Footfall = null;") && bridges.Contains("FootfallOn = null;")
              && links.Contains("Settings.Business && BusinessDirector.Instance != null"),
            "deploy sources: the customers need business pressure, and no business is offered a deal without it");
        // game types only where they belong
        string rules = string.Concat(DepSourceFiles(@"Tech\Deploy").Where(s => !s.Contains("class TechApp") && !s.Contains("class DeployGuide") && !s.Contains("class DeployGame")));
        Check(game.Contains("BuildingRegistration") && !rules.Contains("BuildingRegistration") && !rules.Contains("TalentGame") && !rules.Contains("FirmsGame") && !rules.Contains("BizBooks") && !effects.Contains("Economy.Books"),
            "deploy sources: the game's types and its books are touched only by the deployments' game file");
        Check(game.Contains("public const string LossKey = \"reallife_transaction_tech_deploy_loss\";") && game.Contains("FirmsGame.Cost(cents, LossKey, reg, through, null);") && effects.Contains("DeployGame.Loss(d.ClientPlace, Level(cents)"),
            "deploy sources: an own client's loss is booked through the firms' own cost call under its own key");
        // the effects are guarded by the part's own switch, and nothing of the rival side assigns anything of the player's
        Check(effects.Contains("!d._deployOn || d._deployFoot.Count == 0") && effects.Contains("DeployRules.Footfalls(_deployOn ? _deploy : null, _deployFootNext);")
              && effects.Contains("DeployRules.Changed(_deployFoot, _deployFootNext, _deployFootChanged);") && director.Contains("DeployFootfallSync();   // with the part off") && rivals.Contains("TechRandom.Mille(DeployCatalogue.WorldSeed")
              && !Regex.IsMatch(rivals, @"\b(f|mine)\.(Deals|NextId|Seed)\b\s*(=|\+=|\+\+)") && !Regex.IsMatch(rivals, @"\bd\.(Stage|Value|Paid|Owed|Perf)\s*="),
            "deploy sources: the customers are written again when the part stops, the rival side reads only its fixed seed, and nothing in it assigns anything of the player's");
        int noteLoop = director.IndexOf("DeployEffect(_deployNotes[i]);", StringComparison.Ordinal), tell = director.IndexOf("DeployTell(_deployNotes[i]);", StringComparison.Ordinal), rivalDay = director.IndexOf("DeployRivalDay(day);", StringComparison.Ordinal);
        Check(noteLoop > 0 && tell > noteLoop && rivalDay > tell && director.Contains("DeploySigned(d, day);") && director.Contains("DeployRules.Lapse(_deploy, day, _deployNotes, world);") && director.Contains("DeployWorld"),
            "deploy sources: a month's end, a cancellation and a signing move the client before they are told, and the rivals' news comes after the day's own");
        // every text key these files name exists, every story key is written whole and exists, and a story is never made of joined strings
        Dictionary<string, string> en = LocaleFile("en");
        int missing = 0;
        foreach (string src in new[] { effects, rivals, game, director, all, links })
        {
            foreach (Match m in Regex.Matches(src, "\"(reallife_(?:dep|transaction_tech_deploy)_[a-z0-9_]+)\""))
            {
                missing += en.ContainsKey(m.Groups[1].Value) ? 0 : 1;
            }
        }
        int storyKeys = Regex.Matches(effects, "\"reallife_dep_story_[a-z_0-9]+\"").Count, storiesEn = en.Keys.Count(k => k.StartsWith("reallife_dep_story_", StringComparison.Ordinal));
        Check(missing == 0 && storyKeys == storiesEn && storiesEn >= 20 && !Regex.IsMatch(effects, @"""reallife_dep_story_[a-z_]*""\s*\+"),
            "deploy sources: every text key of the second stage exists in English, and every story is written whole in the code (" + storiesEn + " stories)");
        // a story is a headline: short, with no dash, exclamation mark or semicolon, naming the client
        bool tidy = true;
        foreach (KeyValuePair<string, string> kv in en.Where(k => k.Key.StartsWith("reallife_dep_story_", StringComparison.Ordinal)))
        {
            tidy &= kv.Value.Length >= 14 && kv.Value.Length <= 80 && kv.Value.Contains("{client}") && !kv.Value.Contains("!") && !kv.Value.Contains(";") && kv.Value.IndexOf('—') < 0 && kv.Value.IndexOf('–') < 0
                    && !kv.Value.Contains(" - ") && !kv.Value.EndsWith(".", StringComparison.Ordinal);
        }
        Check(tidy, "deploy sources: every story the paper prints is a short headline that names the client");
        // the new lines are plain British English
        bool plain = true;
        foreach (KeyValuePair<string, string> kv in en.Where(k => k.Key.StartsWith("reallife_dep_effect_", StringComparison.Ordinal) || k.Key.StartsWith("reallife_dep_rival_", StringComparison.Ordinal) || k.Key == "reallife_dep_note_lost"))
        {
            plain &= kv.Value.IndexOf('—') < 0 && kv.Value.IndexOf('–') < 0 && !kv.Value.Contains(" - ") && !kv.Value.Contains("!") && !kv.Value.Contains(";") && kv.Value.Length <= 240 && (char.IsUpper(kv.Value[0]) || kv.Value[0] == '{')
                     && kv.Value.EndsWith(".", StringComparison.Ordinal);
        }
        Check(plain, "deploy sources: the effect, rival and lost-offer lines are plain sentences with no dash, exclamation mark or semicolon, and a notice fits a notification");
    }
}
