using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;
using GamePart = RealLifeOverhaul.Tech.Part;

// The labs of the game studio and the city's answer (the design's 4.6, 4.12 and the second stage of 4.16): the Game tree's ten figures each move the studio's own figure by the stated
// amount, a game keeps the work it was greenlit with, the review's third question (publish, patent or keep it in house) and the rivals learning from the player's lead, the rival studios'
// research counted into their releases, the option off, the sources, the exploits and the balance of a studio's ten years. The balance is held in ResearchChecks.GamesBalance.
internal static partial class Program
{
    private static void ResearchGameChecks(bool print)
    {
        ResearchGameCatalogueChecks();
        ResearchGameEffectChecks();
        ResearchGameBuildChecks();
        ResearchGameSalesChecks();
        ResearchPublishChecks();
        ResearchLearnChecks();
        ResearchStudioEdgeChecks();
        ResearchGameExploitChecks();
        ResearchGameSourceChecks();
        ResearchGameBalanceChecks(print);
    }

    private static readonly ResearchChannel[] GameChannels =
    {
        ResearchChannel.CraftEng, ResearchChannel.CraftDesign, ResearchChannel.CraftProduct, ResearchChannel.WorkCut, ResearchChannel.Servers, ResearchChannel.Piracy, ResearchChannel.Tail,
        ResearchChannel.Hype, ResearchChannel.SalesAppeal, ResearchChannel.Audience
    };

    // ---------------------------------------------------------------- the Game tree in the tables

    private static void ResearchGameCatalogueChecks()
    {
        var game = new List<ResearchNode>();
        foreach (ResearchNode n in ResearchCatalogue.Nodes)
        {
            if (n.Tree == (int)ResearchTree.Game)
            {
                game.Add(n);
            }
        }
        var used = new HashSet<ResearchChannel>();
        bool engine = true, band = true, own = true;
        foreach (ResearchNode n in game)
        {
            engine &= n.NeedsEngine == (n.Id == 504);
            band &= n.Id >= 501 && n.Id <= 512;
            foreach (NodeEffect x in n.Effects)
            {
                used.Add(x.Channel);
                own &= Array.IndexOf(GameChannels, x.Channel) >= 0 || x.Channel == ResearchChannel.Faults;
            }
        }
        bool ten = true;
        foreach (ResearchChannel c in GameChannels)
        {
            ten &= used.Contains(c);
        }
        Check(game.Count == 12 && engine && band && ten && own && ResearchCatalogue.TreeCount[4] == 12 && ResearchCatalogue.TreeFirst[4] == 48,
            "research games: the Game tree is twelve technologies numbered 501 to 512, moves each of the studio's ten figures and the bugs a crew leaves, and only the engine upgrade (504) needs the studio's engine ("
            + game.Count + " nodes)");
        long Rp(int node, int level) => ResearchCatalogue.LevelRp(ResearchCatalogue.ById(node), level);
        Check(Rp(501, 1) == 195 && Rp(504, 1) == 975 && Rp(504, 2) == 1950 && Rp(505, 1) == 78 && Rp(512, 2) == 1950 && ResearchCatalogue.GenerationRp(5, 1) == 3900,
            "research games: the Game tree costs three tenths more than the Service tree for the same step (501 level 1 is 195 points, 504 level 1 975, a Run technology two fifths of a Build one's, a generation 3,900)");
        // the engine upgrade waits for the engine, and for its prerequisites first
        LabFirm lab = ResearchLab(100000, 501, 2, 502, 1);
        ResearchQuote without = ResearchRules.Quote(lab, 504, 1, 0, 10, 12, long.MaxValue / 8, 1000, false), with = ResearchRules.Quote(lab, 504, 1, 0, 10, 12, long.MaxValue / 8, 1000, true);
        ResearchQuote plain = ResearchRules.Quote(lab, 505, 1, 0, 10, 12, long.MaxValue / 8, 1000, false), locked = ResearchRules.Quote(ResearchLab(100000, 501, 1), 504, 1, 0, 10, 12, long.MaxValue / 8, 1000, false);
        ResearchQuote levelTwo = ResearchRules.Quote(ResearchLab(100000, 501, 2, 502, 1, 504, 1), 504, 2, 0, 10, 12, long.MaxValue / 8, 1000, true);
        Check(without.Why == ResearchWhy.NoEngine && without.Rp == 975 && with.Ok && plain.Ok && locked.Why == ResearchWhy.Locked && locked.Need == 501 && levelTwo.Ok && levelTwo.Rp == 1950
              && ResearchRules.Quote(lab, 504, 1, 0, 10, 12, long.MaxValue / 8, 1000).Ok,
            "research games: the engine upgrade is refused with its price shown until the studio's own engine is built, a missing prerequisite is said first, no other technology waits for an engine, and a quote that is not told of an engine asks for none");
        // the heritage of a studio: a game on sale or being built counts as so many features, to the same most
        Check(ResearchCatalogue.HeritageGame * ResearchCatalogue.HeritagePerFeature == 500 && ResearchRules.Heritage(3 * ResearchCatalogue.HeritageGame) == 1500 && ResearchRules.Heritage(4 * ResearchCatalogue.HeritageGame) == 1500,
            "research games: a studio's first lab is given 500 points for each game it has on sale or being built, to the same most of 1,500");
        var texts = LocaleFile("en");
        bool texted = true;
        foreach (ResearchChannel c in GameChannels)
        {
            texted &= texts.ContainsKey(ResearchCatalogue.ChannelKeys[(int)c]);
        }
        foreach (string key in new[] { "reallife_research_why_engine", "reallife_research_published", "reallife_research_published_quiet", "reallife_research_patented", "reallife_research_patented_free", "reallife_research_patent_short",
                                       "reallife_research_kept", "reallife_research_news_published", "reallife_research_news_patented", "reallife_research_news_tree" })
        {
            texted &= texts.TryGetValue(key, out string said) && said.Length > 0 && said.IndexOf('!') < 0 && said.IndexOf(';') < 0 && said.IndexOf(" - ", StringComparison.Ordinal) < 0
                      && said.IndexOf('–') < 0 && said.IndexOf('—') < 0 && (!key.StartsWith("reallife_research_pub", StringComparison.Ordinal) && !key.StartsWith("reallife_research_pat", StringComparison.Ordinal)
                                                                              && !key.StartsWith("reallife_research_kept", StringComparison.Ordinal) || said.Length <= 240);
        }
        Check(texted, "research games: every figure of the studio, the engine's refusal, the review's third answer and the paper's three lines have their English text, plain and no longer than a notice may be");
    }

    // ---------------------------------------------------------------- what the tree adds up to

    private static void ResearchGameEffectChecks()
    {
        int g = (int)ResearchTree.Game;
        ResearchEffect whole = ResearchRules.EffectOf(ResearchTreeDone(g), g);
        Check(whole.CraftEng == 800 && whole.CraftDesign == 500 && whole.CraftProduct == 500 && whole.WorkCut == -35 && whole.Faults == -70 && whole.Servers == -250 && whole.Piracy == -90
              && whole.Tail == 40 && whole.Hype == 150 && whole.Audience == 20 && whole.SalesAppeal == SectorRules.Lift(40, 500, 500) && whole.Appeal == 0 && whole.Pace == 0 && whole.Churn == 0,
            "research games: the whole Game tree adds up to engineering craft +0.8, design and product craft +0.5, 3.5 per cent less work for a new game, 7 per cent fewer bugs, servers a quarter cheaper, 9 per cent less piracy, "
            + "4 per cent more copies in the tail, 15 per cent more hype, 2 per cent more copies and an appeal of 40 through the curve (" + whole.SalesAppeal + ")");
        LabFirm none = ResearchLab(0);
        Check(!ResearchRules.EffectOf(none, g).Any && !ResearchRules.EffectOf(null, g).Any && !ResearchRules.EffectOf(ResearchTreeDone(g), (int)ResearchTree.Service).Any
              && !ResearchRules.EffectOf(ResearchTreeDone((int)ResearchTree.Service), g).Any,
            "research games: a studio that learned nothing carries nothing, a lab's Game tree is the studio's alone and the other trees' technologies do not touch a game");
        LabFirm gens = ResearchTreeDone(g);
        gens.Gen[g - 1] = 3;
        ResearchEffect later = ResearchRules.EffectOf(gens, g);
        Check(later.Pace == 3 * ResearchCatalogue.GenerationPace && later.SalesAppeal == SectorRules.Lift(40 + 3 * ResearchCatalogue.GenerationAppeal, 500, 500) && later.SalesAppeal > whole.SalesAppeal && later.SalesAppeal < 500,
            "research games: each generation of the Game tree adds build pace and sales appeal through the same curve, and the appeal stays under its top (" + later.SalesAppeal + ")");
        // the three crafts are points of craft: a node's views say points, the others per cent
        var fmt = new PlainWords();
        List<ViewLine> craft = ResearchViews.Effects(ResearchCatalogue.ById(504), 0, 2, fmt);
        Check(craft.Count == 2 && craft[0].Pairs[3] == "+0.3" && craft[1].Pairs[3] == "-3.5%" && craft[0].Tone == ViewTone.Good && craft[1].Tone == ViewTone.Good && ResearchViews.InPoints(ResearchChannel.CraftDesign)
              && !ResearchViews.InPoints(ResearchChannel.Hype) && ResearchViews.SignedPoints(-1000) == "-1.0" && ResearchViews.SignedPoints(400) == "+0.4" && ResearchViews.SignedPoints(0) == "0.0" && ResearchViews.Effects(ResearchCatalogue.ById(506), 0, 1, fmt)[0].Tone == ViewTone.Good,
            "research games: the views write a craft in points and the rest in per cent, a cut of the work, of servers or of piracy is told as a gain");
        // every figure by its own rule is checked below; the channel table keeps a check for each of the ten
        Check(ResearchCatalogue.ChannelKeys.Length == (int)ResearchChannel.Count && ResearchCatalogue.RivalMille.Length == (int)ResearchChannel.Count && ResearchCatalogue.ChannelValue.Length == (int)ResearchChannel.Count
              && (ResearchCatalogue.RivalChannels & ~((1 << ResearchCatalogue.ProductChannels) - 1)) == 0,
            "research games: every table is as long as the channels are many, and no rival has a figure of the studio's");
    }

    // ---------------------------------------------------------------- building a game

    private static void ResearchGameBuildChecks()
    {
        StudioCrew crew = Crew(5, 2, 1, 1, 60), same = ResearchRules.StudioCrewOf(crew, default(ResearchEffect));
        ResearchEffect edge = new ResearchEffect { CraftEng = 4500, CraftDesign = 3000, CraftProduct = -1000, Pace = 100, Faults = -250 };
        StudioCrew better = ResearchRules.StudioCrewOf(crew, edge);
        StudioCrew high = ResearchRules.StudioCrewOf(Crew(5, 2, 1, 1, 98), new ResearchEffect { CraftEng = 6000, CraftDesign = 1900, CraftProduct = 6000 });
        Check(same.Engineering == crew.Engineering && same.CraftEngineering == 60 && same.Faults == crew.Faults && same.Design == crew.Design && better.CraftEngineering == 64 && better.ExtraEngineering == 500 && better.CraftDesign == 63 && better.ExtraDesign == 0
              && better.CraftProduct == 59 && better.ExtraProduct == 0 && better.CraftTesting == 60 && better.Engineering == crew.Engineering * 1100 / 1000 && better.Design == crew.Design * 1100 / 1000
              && better.Testing == crew.Testing && better.SupportDays == crew.SupportDays && better.Faults == crew.Faults * 750 / 1000 && high.CraftEngineering == 100 && high.ExtraEngineering == 0 && high.CraftDesign == 99 && high.ExtraDesign == 900 && same.ExtraEngineering == 0,
            "research games: a crew's craft is raised by the thousandths of a point the lab learned, the whole points into the craft and the rest beside it, and never past 100, its points by the build pace, its faults by the bugs, and its testers and support people are not touched; with nothing learned it is the crew itself");
        // a better craft builds a better game, by exactly the craft it was built with
        GameDev plain = BuildAll(ScaleCatalogue.BudgetTypical[0], StudioRules.AsPlanned, crew, true, 0, out int days0, out _);
        GameDev craft = BuildAll(ScaleCatalogue.BudgetTypical[0], StudioRules.AsPlanned, ResearchRules.StudioCrewOf(crew, new ResearchEffect { CraftEng = 6000, CraftDesign = 6000, CraftProduct = 6000 }), true, 0, out int days1, out _);
        GameDev quick = BuildAll(ScaleCatalogue.BudgetTypical[0], StudioRules.AsPlanned, ResearchRules.StudioCrewOf(crew, new ResearchEffect { Pace = 200 }), true, 0, out int days2, out _);
        GameDev tidy = BuildAll(ScaleCatalogue.BudgetTypical[0], StudioRules.AsPlanned, ResearchRules.StudioCrewOf(crew, new ResearchEffect { Faults = -500 }), true, 0, out _, out _);
        int q0 = StudioRules.Quality(plain), q1 = StudioRules.Quality(craft);
        Check(q1 > q0 && q1 - q0 >= 3 && days1 == days0 && days2 < days0 && StudioRules.Quality(quick) == q0 && tidy.Hidden + tidy.Found < plain.Hidden + plain.Found,
            "research games: six points of craft in every family lift a typical indie game's quality from " + q0 + " to " + q1 + " in the same days, build pace shortens its making (" + days0 + " to " + days2 + " days) without changing its quality, and fewer faults leave fewer bugs ("
            + (tidy.Hidden + tidy.Found) + " against " + (plain.Hidden + plain.Found) + ")");
        // the work of a new game, cut at the greenlight and kept as saved
        var draft = new GameDraft { Place = StudioPlace, Budget = 3, Price = 2 };
        int[] pick = { StudioRules.AsPlanned, StudioRules.SelfPublish, StudioRules.NoDrm };
        GameDev a = StudioRules.Greenlight(draft, 1, pick, false, 10), b = StudioRules.Greenlight(draft, 2, pick, false, 10, -100), c = StudioRules.Greenlight(draft, 3, pick, false, 10, -900);
        GameDev e = StudioRules.Greenlight(draft, 4, pick, true, 10, -100), f = StudioRules.Greenlight(draft, 5, pick, true, 10);
        long budget = StudioRules.BudgetAt(draft.Budget);
        Check(b.Work == a.Work * 900 / 1000 && b.Plan == a.Plan * 900 / 1000 && c.Work == a.Work / 3 && a.Work > 1000 && e.Work == f.Work * 900 / 1000 && StudioRules.WorkFor(budget, StudioRules.AsPlanned, false) == a.Work
              && StudioRules.WorkFor(budget, StudioRules.AsPlanned, false, -100) == b.Work && StudioRules.WorkFor(budget, StudioRules.AsPlanned, false, 100) > a.Work && ResearchRules.CutWork(7, 0) == 7,
            "research games: a technology cuts the work a new game takes at its greenlight, never below a third, the same for the plan its parts are set by and for a game on the studio's own engine, and none learned leaves the work as it was ("
            + a.Work + ", then " + b.Work + ")");
        long saved = b.Work;
        StudioRules.Build(b, same, 1000, 11);
        Check(b.Work == saved && b.Plan == a.Plan * 900 / 1000, "research games: a game under way keeps the work it was greenlit with, whatever the lab learns afterwards");
        // a vendor-built game: the vendors' pay follows the cut work
        long outAll = StudioRules.OutsourceTotal(2000000000L, (int)Scope.Big, false, StudioRules.AsPlanned), outCut = StudioRules.OutsourceTotal(2000000000L, (int)Scope.Big, false, StudioRules.AsPlanned, -100);
        Check(outAll > 0 && Math.Abs(outCut - outAll * 900 / 1000) <= outAll / 200 && outCut < outAll,
            "research games: what the vendors of an outsourced game are paid follows the work that is cut (" + outAll + ", then " + outCut + ")");
    }

    // ---------------------------------------------------------------- selling it

    private static void ResearchGameSalesChecks()
    {
        var plat = new long[StudioCatalogue.GamePlatforms];
        StudioFile file = StudioFileFor(5);
        // servers of an online game
        GameDev online = MadeGame(10, Genre.Shooter, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 70, 0, StudioDay);
        StudioRules.Release(online, file, StudioDay, 500, 5, StudioCatalogue.TypicalRivalAppeal, plat, 0);
        online.Active = 400000;
        GameDev cheap = MadeGame(10, Genre.Shooter, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 70, 0, StudioDay);
        StudioRules.Release(cheap, file, StudioDay, 500, 5, StudioCatalogue.TypicalRivalAppeal, plat, 0);
        cheap.Active = 400000;
        cheap.Edge = new ResearchEffect { Servers = -500 };
        long s0 = StudioRules.SellDay(online, file, StudioDay + 5, 3000, plat, 1000, 1000).Servers, s1 = StudioRules.SellDay(cheap, file, StudioDay + 5, 3000, plat, 1000, 1000).Servers;
        Check(s0 > 100 && Math.Abs(s1 * 2 - s0) <= 2 && s1 < s0,
            "research games: an online game's servers cost its figure times the change, half at -50 per cent (" + s0 + " and " + s1 + " cents a day)");
        GameDev offline = MadeGame(12, Genre.Puzzle, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 70, 0, StudioDay);
        offline.Edge = new ResearchEffect { Servers = 900 };
        Check(StudioRules.SellDay(offline, file, StudioDay + 5, 3000, plat, 1000, 1000).Servers == 0, "research games: a game with no servers has none whatever the change");
        // piracy
        GameDev pg = MadeGame(13, Genre.Action, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 60, 300, StudioDay);
        long audience = StudioRules.AudienceOf(pg, null, StudioDay, plat);
        int base0 = StudioRules.PirateShare(pg, StudioDay, plat, audience);
        pg.Edge = new ResearchEffect { Piracy = -250 };
        int base1 = StudioRules.PirateShare(pg, StudioDay, plat, audience);
        pg.Edge = new ResearchEffect { Piracy = 1000 };
        int base2 = StudioRules.PirateShare(pg, StudioDay, plat, audience);
        Check(base0 > 20 && base1 == (int)((long)base0 * 750 / 1000) && base2 >= base0 && base2 <= 900 && base1 < base0,
            "research games: the share who pirate is the rule's figure times the change, a quarter less at -25 per cent and never past 900 thousandths (" + base0 + ", " + base1 + " and " + base2 + ")");
        // hype
        GameDev h = MadeGame(14, Genre.Action, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 60, 100, StudioDay);
        h.Edge = new ResearchEffect { Hype = 500 };
        StudioRules.MoveHype(h, 100, StudioDay);
        int up = h.Hype;
        StudioRules.MoveHype(h, -100, StudioDay + 1);
        int down = h.Hype;
        h.Edge = default(ResearchEffect);
        h.Hype = 100;
        StudioRules.MoveHype(h, 100, StudioDay);
        Check(up == 100 + 150 && down == up - 100 && h.Hype == 200 && h.LastNews == StudioDay, "research games: the hype news brings is its figure times the change, what falls away is not touched (" + up + ", " + down + ")");
        h.Hype = StudioCatalogue.HypeMost - 10;
        h.Edge = new ResearchEffect { Hype = 1000 };
        StudioRules.MoveHype(h, 500, StudioDay);
        Check(h.Hype == StudioCatalogue.HypeMost, "research games: hype never passes its most");
        // the copies over a life: audience and appeal
        GameDev life0 = SmallAudienceGame(), lifeA = SmallAudienceGame(), lifeS = SmallAudienceGame();
        long aud;
        long u0 = StudioRules.LifeUnits(life0, file, StudioDay, 3000, plat, out aud);
        lifeA.Edge = new ResearchEffect { Audience = 200 };
        long uA = StudioRules.LifeUnits(lifeA, file, StudioDay, 3000, plat, out _);
        lifeS.Edge = new ResearchEffect { SalesAppeal = 200 };
        long uS = StudioRules.LifeUnits(lifeS, file, StudioDay, 3000, plat, out _);
        Check(u0 > 1000 && u0 < aud / 2 && Math.Abs(uA - u0 * 1200 / 1000) <= 2 && uS > u0 && uS < u0 * 2,
            "research games: the copies a game sells over its life are its figure times the change for the audience, and more for an appeal that stands out against its genre (" + u0 + ", " + uA + " and " + uS + " copies)");
        // the tail: the copies that come once the launch window is over
        GameDev t0 = MadeGame(20, Genre.Action, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 62, 0, StudioDay), t1 = MadeGame(20, Genre.Action, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 62, 0, StudioDay);
        GameDev t2 = MadeGame(20, Genre.Action, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 62, 0, StudioDay);
        t1.Edge = new ResearchEffect { Tail = 100 };
        long early0 = 0, early1 = 0, late0 = 0, late1 = 0, same2 = 0, same0 = 0;
        StudioRules.Release(t0, file, StudioDay, 500, 5, StudioCatalogue.TypicalRivalAppeal, plat, 0);
        StudioRules.Release(t2, file, StudioDay, 500, 5, StudioCatalogue.TypicalRivalAppeal, plat, 0);
        StudioRules.Release(t1, file, StudioDay, 500, 5, StudioCatalogue.TypicalRivalAppeal, plat, 0);
        for (int d = StudioDay; d < StudioDay + 600; d++)
        {
            long ap = StudioRules.AppealOf(t0.Score, d - t0.Launched) + StudioCatalogue.TypicalRivalAppeal;
            long x0 = StudioRules.SellDay(t0, file, d, ap, plat, 1000, 1000).Units, x1 = StudioRules.SellDay(t1, file, d, ap, plat, 1000, 1000).Units;
            same0 += x0;
            same2 += StudioRules.SellDay(t2, file, d, ap, plat, 1000, 1000).Units;
            if (d < StudioDay + 150)
            {
                early0 += x0;
                early1 += x1;
            }
            else if (d >= StudioDay + 300)
            {
                late0 += x0;
                late1 += x1;
            }
        }
        Check(early0 > 0 && same0 == same2 && early1 >= early0 && early1 <= early0 * 3 / 2 && late1 > late0 && late1 <= late0 * 3 / 2, "research games: a longer tail leaves a game's first months as they were and sells more of its copies later (" + early0 + " against " + early1 + " at first, " + late0 + " against " + late1 + " from the tenth month)");
        // nothing learned: the figures are the old formulas to the digit
        GameDev n0 = MadeGame(30, Genre.Shooter, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 66, 120, StudioDay), n1 = MadeGame(30, Genre.Shooter, Platform.Pc, ScaleCatalogue.BudgetTypical[1], 66, 120, StudioDay);
        n1.Edge = new ResearchEffect();
        long cash0 = GameLife(n0, StudioFileFor(9), StudioDay, 800, out long sold0), cash1 = GameLife(n1, StudioFileFor(9), StudioDay, 800, out long sold1);
        Check(cash0 == cash1 && sold0 == sold1 && cash0 > 0 && !n0.Edge.Any, "research games: with nothing learned a game's life is the one it was, day by day (" + cash0 + " cents, " + sold0 + " copies)");
    }

    // A game for a small genre on one platform at a modest budget, so its life's copies are far below its audience.
    private static GameDev SmallAudienceGame()
    {
        GameDev g = MadeGame(40, Genre.Strategy, Platform.Pc, ScaleCatalogue.BudgetTypical[0], 60, 0, StudioDay);
        g.Launched = StudioDay;
        g.Reach = 300;
        return g;
    }
}
