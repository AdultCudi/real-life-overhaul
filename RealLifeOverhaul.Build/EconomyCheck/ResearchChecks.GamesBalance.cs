using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;
using GamePart = RealLifeOverhaul.Tech.Part;

// The balance of the Game tree over ten years of a studio (the design's 4.7 as it holds for games): a studio of each scope making games back to back by the studio's own rules, with and
// without what its lab has learned, and a studio that researches from the first day. The same sim as the studio's ten years (StudioChecks.More TenYears), with each game's quality, hype,
// sales and servers read through what the lab has learned and each game taking the days its work takes; the money of the lab is paid out of the same cash. The effects of the tables are
// set by this check's measurement ("--research print" prints it), never the bands.
internal static partial class Program
{
    private const int GameBenches = 2;                 // projects the studio's lab runs at once in the sim: a studio of a dozen people
    private const int GameEngineersMille = 400;        // thousandths of a studio's points that are the engineers' (the research share is taken from them)
    private const int GameShare = 2;                   // the research share in steps (20 per cent) of the studio that researches in the sim

    private struct GameTenRun
    {
        public long Cash, Capital, Spent, Takings;
        public int Games;
    }

    // The sim's lab: its points a day, what it buys by value, the projects on its benches and what the studio carries now.
    private sealed class GameLabSim
    {
        public readonly LabFirm Lab = new LabFirm { Place = "lab", Since = 1, Heritage = true };
        public ResearchEffect Edge;
        public int Stretch = 1000;                    // thousandths of the days a game takes, for the points the research share takes
        public long Cents;                            // money paid for technologies, cents at the start's prices
        private double _rpDay;
        private double _carry;

        public GameLabSim(Scope scope, int share)
        {
            long points = StudioRules.WorkFor(ScaleCatalogue.BudgetTypical[(int)scope], StudioRules.AsPlanned, false) / ScaleCatalogue.DevDays[(int)scope];
            double engineers = points * GameEngineersMille / 1000.0;
            _rpDay = engineers * share * ResearchCatalogue.ShareStep / 1000.0 * ResearchCatalogue.KindBonus[(int)FirmKind.Games] / 1000.0;
            Stretch = share <= 0 ? 1000 : (int)(1000000L / (1000 - share * ResearchCatalogue.ShareStep * GameEngineersMille / 1000));
            Lab.Share = share;
        }

        // A day: the points earned, the projects that end today ended, a new one begun if a bench is free and the best technology is affordable.
        public void Day(int day)
        {
            _carry += _rpDay;
            long whole = (long)_carry;
            Lab.Bank += whole;
            _carry -= whole;
            if (ResearchRules.Finish(Lab, day, null) > 0)
            {
                Edge = ResearchRules.EffectOf(Lab, (int)ResearchTree.Game);
                if (Lab.Complete((int)ResearchTree.Game) && Lab.Share > 0)
                {
                    Lab.Share = 0;   // the tree is done: a studio sets its research share back to nothing, and its games take the days they did
                    Stretch = 1000;
                    _rpDay = 0;
                }
            }
            while (Lab.Projects.Count < GameBenches && Begin(day))
            {
            }
        }

        // The technology whose next level is worth most for its points, among those open to it; false when none can be afforded.
        private bool Begin(int day)
        {
            ResearchNode best = null;
            double bestScore = 0;
            for (int i = ResearchCatalogue.TreeFirst[4]; i < ResearchCatalogue.TreeFirst[4] + ResearchCatalogue.TreeCount[4]; i++)
            {
                ResearchNode n = ResearchCatalogue.Nodes[i];
                if (Lab.LevelOf(n.Id) >= n.Levels || Lab.ProjectOn(n.Id) != null)
                {
                    continue;
                }
                ResearchQuote q = ResearchRules.Quote(Lab, n.Id, Lab.LevelOf(n.Id) + 1, 0, day, 12, long.MaxValue / 8, 1000);
                if (!q.Ok)
                {
                    continue;
                }
                double score = GameStepValue(n, q.To) / Math.Max(1.0, q.Rp);
                if (score > bestScore)
                {
                    best = n;
                    bestScore = score;
                }
            }
            if (best == null)
            {
                return false;
            }
            ResearchQuote pick = ResearchRules.Quote(Lab, best.Id, Lab.LevelOf(best.Id) + 1, 0, day, 12, long.MaxValue / 8, 1000);
            if (Lab.Bank < pick.Rp)
            {
                return false;   // the best is not affordable yet: wait for it, as a player saving for the better buy would
            }
            ResearchRules.Start(Lab, pick, day);
            Cents += pick.Cents;
            return true;
        }
    }

    // What one more level of a Game technology is worth to a studio, in the units of the table's channel values.
    private static double GameStepValue(ResearchNode n, int level)
    {
        double value = 0;
        foreach (NodeEffect x in n.Effects)
        {
            value += (x.At(level) - x.At(level - 1)) * (double)ResearchCatalogue.ChannelValue[(int)x.Channel];
        }
        return Math.Max(0.0, value);
    }

    private static readonly Dictionary<string, int> GameScoreCache = new Dictionary<string, int>();

    // Thousandths of a point of critics' score that a crew's craft and faults add to a typical game of a scope: the same game built twice, once by the crew and once by the crew as the lab has made it,
    // over several crews of the scope (their craft a few points either side of its mean) and averaged, since one score is a whole number and a tenth of a craft point moves it only now and then.
    private static int GameScoreBonus(Scope scope, ResearchEffect edge)
    {
        if (edge.CraftEng == 0 && edge.CraftDesign == 0 && edge.CraftProduct == 0 && edge.Faults == 0)
        {
            return 0;
        }
        string key = scope + "|" + edge.CraftEng + "|" + edge.CraftDesign + "|" + edge.CraftProduct + "|" + edge.Faults;
        if (GameScoreCache.TryGetValue(key, out int cached))
        {
            return cached;
        }
        long budget = ScaleCatalogue.BudgetTypical[(int)scope];
        int points = (int)(StudioRules.WorkFor(budget, StudioRules.AsPlanned, false) / ScaleCatalogue.DevDays[(int)scope]);
        var plat = new long[StudioCatalogue.GamePlatforms];
        long sum = 0;
        int n = 0;
        for (int shift = -12; shift <= 12; shift += 1)
        {
            int mean = ScaleCatalogue.TeamQuality[(int)scope] + shift / 2;   // a real crew's craft is an average of its people's: a whole number and some thousandths over, never exactly round
            var crew = new StudioCrew
            {
                Engineering = points * 4 / 10, Design = points * 25 / 100, Product = points * 2 / 10, Testing = points * 15 / 100, CraftEngineering = mean, CraftDesign = mean, CraftProduct = mean,
                CraftTesting = mean, Faults = 120, SupportDays = 1000, ExtraEngineering = (shift + 12) * 40 % 1000, ExtraDesign = (shift + 12) * 70 % 1000, ExtraProduct = (shift + 12) * 90 % 1000
            };
            int ScoreOf(StudioCrew c)
            {
                GameDev g = BuildAll(budget, StudioRules.AsPlanned, c, true, 0, out _, out _);
                StudioRules.Release(g, StudioFileFor(3 + shift), StudioDay, 500, 3 + shift, StudioCatalogue.TypicalRivalAppeal, plat, 0);
                return g.Score;
            }
            sum += ScoreOf(ResearchRules.StudioCrewOf(crew, new ResearchEffect { CraftEng = edge.CraftEng, CraftDesign = edge.CraftDesign, CraftProduct = edge.CraftProduct, Faults = edge.Faults })) - ScoreOf(crew);
            n++;
        }
        int bonus = (int)(sum * 1000 / n);
        GameScoreCache[key] = bonus;
        return bonus;
    }

    // Ten years of a studio of a scope at a lab's state: a fixed edge (nothing learned, one technology, the whole tree), or a lab that earns and buys as it goes.
    private static GameTenRun GameTen(Scope scope, int seed, int year, ResearchEffect fixedEdge, GameLabSim lab)
    {
        int dev0 = ScaleCatalogue.DevDays[(int)scope], mean = ScaleCatalogue.TeamQuality[(int)scope], days = ScaleCatalogue.SimDays;
        long budget = ScaleCatalogue.BudgetTypical[(int)scope], spend = budget / dev0, cash = 0, low = 0, takings = 0;
        Genre genre = seed % 2 == 0 ? Genre.Adventure : Genre.Shooter;   // an offline genre and an online one, so the servers count
        StudioFile f = StudioFileFor(seed, year);
        int bar = StudioRules.Expect((int)genre, 0, false, year);
        var live = new List<GameDev>(64);
        var plat = new long[StudioCatalogue.GamePlatforms];
        int release = -1, made = 0;
        bool building = true;
        ResearchEffect edge = fixedEdge;
        for (int d = 0; d < days; d++)
        {
            if (lab != null)
            {
                lab.Day(d);
                edge = lab.Edge;
                cash -= lab.Cents;
                lab.Cents = 0;
            }
            if (building && (release < 0 || d == release))
            {
                if (release >= 0)
                {
                    int n = made++;
                    int roll = ScaleRules.QualityRoll(seed, n, mean);
                    int bonus = GameScoreBonus(scope, edge), whole = bonus / 1000 + (TechRandom.Range(seed, n, 9, 0, 0, 999) < bonus % 1000 ? 1 : 0);   // the fraction of a point comes now and then, by the game's own roll
                    int quality = StudioRules.Clamp(KeptStanding(roll, bar, StudioRules.Expect((int)genre, d, false, year)) + whole, 0, 100);
                    int hype = TechRandom.Range(seed, n, 5, 0, 0, 300);
                    GameDev g = MadeGame(100 + n, genre, Platform.Pc, budget, quality, ResearchEffect.Scale(hype, edge.Hype), d);
                    if (scope == Scope.Big)
                    {
                        g.Platforms |= 1 << (int)Platform.Console;
                    }
                    g.Edge = edge;
                    StudioRules.Release(g, f, d, 500, seed, StudioCatalogue.TypicalRivalAppeal, plat, 0);
                    live.Add(g);
                }
                int devNow = Math.Max(1, (int)((long)dev0 * (1000 + edge.WorkCut) / 1000 * (lab != null ? lab.Stretch : 1000) / 1000));
                if (d + devNow > days)
                {
                    building = false;
                }
                else
                {
                    release = d + devNow;
                }
            }
            if (building)
            {
                cash -= spend;
            }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                GameDev g = live[i];
                if (d - g.Launched > CalendarRules.MoneyYearDays * 4)
                {
                    live.RemoveAt(i);
                    continue;
                }
                g.Edge = edge;
                GameSales s = StudioRules.SellDay(g, f, d, StudioRules.AppealOf(g.Score, d - g.Launched) + StudioCatalogue.TypicalRivalAppeal, plat, 1000, 1000);
                cash += s.Payout - s.Servers;
                takings += s.Payout - s.Servers;
            }
            low = Math.Min(low, cash);
        }
        return new GameTenRun { Cash = cash, Capital = Math.Max(1L, -low), Games = made, Spent = lab != null ? lab.Lab.Spent[4] : 0, Takings = takings };
    }

    // The mean of a measure over a few seeds, at a scope and year: the cash of ten years (cents), or its payback in days.
    private static void GameMeans(Scope scope, int year, ResearchEffect edge, Func<GameLabSim> makeLab, int seeds, out long cash, out int payback, out int games, out long takings)
    {
        long total = 0, rates = 0, played = 0, sales = 0;
        for (int seed = 1; seed <= seeds; seed++)
        {
            GameLabSim lab = makeLab();
            GameTenRun r = GameTen(scope, seed * 7919 + (int)scope, year, edge, lab);
            total += r.Cash;
            sales += r.Takings;
            rates += r.Cash * 1000000L / r.Capital / ScaleCatalogue.SimDays;
            played += r.Games;
        }
        cash = total / seeds;
        takings = sales / seeds;
        long rate = rates / seeds;
        payback = rate > 0 ? (int)(1000000 / rate) : -1;
        games = (int)(played / seeds);
    }

    private static void ResearchGameBalanceChecks(bool print)
    {
        const int Seeds = 8;
        int g = (int)ResearchTree.Game;
        ResearchEffect whole = ResearchRules.EffectOf(ResearchTreeDone(g), g), none = default(ResearchEffect);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        if (print)
        {
            foreach (Scope sc in new[] { Scope.Indie, Scope.Mid, Scope.Big })
            {
                Console.WriteLine("  research games: " + sc + ": critics' score added (thousandths of a point) by engineering craft +1.2: " + GameScoreBonus(sc, new ResearchEffect { CraftEng = 1200 }) + ", design +1.2: "
                                  + GameScoreBonus(sc, new ResearchEffect { CraftDesign = 1200 }) + ", product +1.2: " + GameScoreBonus(sc, new ResearchEffect { CraftProduct = 1200 }) + ", all three +6: "
                                  + GameScoreBonus(sc, new ResearchEffect { CraftEng = 6000, CraftDesign = 6000, CraftProduct = 6000 }) + ", faults -15%: " + GameScoreBonus(sc, new ResearchEffect { Faults = -150 }));
            }
        }
        if (print)
        {
            // each technology's level alone: what it adds to a studio's ten years of takings, the points it costs and how long it takes to pay for itself
            foreach (int year in new[] { StudioYear })
            {
                for (int s = 0; s < (int)Scope.Count; s++)
                {
                    GameMeans((Scope)s, year, none, () => null, Seeds, out long baseCash, out int basePayback, out _, out long baseTakings);
                    Console.WriteLine("  research games: " + (Scope)s + ", years of " + year + " days: nothing learned takes $" + (baseTakings / 100).ToString("N0") + " and keeps $" + (baseCash / 100).ToString("N0")
                                      + " in ten years, a payback of " + basePayback + " days");
                    for (int i = ResearchCatalogue.TreeFirst[4]; i < ResearchCatalogue.TreeFirst[4] + ResearchCatalogue.TreeCount[4]; i++)
                    {
                        ResearchNode n = ResearchCatalogue.Nodes[i];
                        for (int level = 1; level <= n.Levels; level++)
                        {
                            LabFirm only = ResearchLab(0, n.Id, level);
                            ResearchEffect edge = ResearchRules.EffectOf(only, g);
                            GameMeans((Scope)s, year, edge, () => null, Seeds, out long cash, out _, out _, out long takings);
                            long rp = ResearchCatalogue.LevelRp(n, level), money = rp * ResearchCatalogue.CentsPerRp;
                            double gainDay = (cash - baseCash) / (double)ScaleCatalogue.SimDays;
                            double days = gainDay > 0 ? (money + rp * 3125L) / gainDay : double.PositiveInfinity;
                            Console.WriteLine("    " + n.Id + " level " + level + " (" + LocaleFile("en")[n.NameKey] + "): takings " + ((takings - baseTakings) * 1000 / Math.Max(1L, baseTakings) / 10.0).ToString("0.0")
                                              + "%, cash " + ((cash - baseCash) * 1000 / Math.Max(1L, baseCash) / 10.0).ToString("0.0") + "%, " + rp + " points, pays back in "
                                              + (double.IsInfinity(days) ? "never" : ((int)days) + " days"));
                        }
                    }
                }
            }
        }
        // the whole tree against nothing, and a studio that researches against one that does not, for each scope in years of 365 days and 60
        foreach (int year in new[] { StudioYear, CalendarRules.YearDefault })
        {
            for (int s = 0; s < (int)Scope.Count; s++)
            {
                var scope = (Scope)s;
                GameMeans(scope, year, none, () => null, Seeds, out long baseCash, out int basePayback, out int baseGames, out long baseTakings);
                GameMeans(scope, year, whole, () => null, Seeds, out long wholeCash, out int wholePayback, out int wholeGames, out long wholeTakings);
                GameMeans(scope, year, none, () => new GameLabSim(scope, GameShare), Seeds, out long labCash, out int labPayback, out int labGames, out long labTakings);
                int gain = (int)((wholeTakings - baseTakings) * 1000 / Math.Max(1L, baseTakings)), plan = (int)(labTakings * 1000 / Math.Max(1L, baseTakings)), profit = (int)(labCash * 1000 / Math.Max(1L, baseCash));
                if (print)
                {
                    Console.WriteLine("  research games: " + scope + " (years of " + year + " days): the whole tree adds " + (gain / 10.0).ToString("0.0") + "% to ten years' takings and " + ((wholeCash - baseCash) * 100 / Math.Max(1L, baseCash))
                                      + "% to what is kept (payback " + basePayback + " to " + wholePayback + " days, " + baseGames + " to " + wholeGames + " games); a studio that researches at 20 per cent takes "
                                      + (plan / 10.0).ToString("0.0") + "% and keeps " + (profit / 10.0).ToString("0.0") + "% of one that does not (payback " + labPayback + " days, " + labGames + " games)");
                }
                Check(gain >= 150 && gain <= 320,
                    "research games: the whole Game tree adds 15 to 32 per cent to what a " + scope + " studio takes in ten years of " + year + " days a year (" + gain / 10.0 + "%), the money of the lab not counted");
                Check(plan >= 950 && plan <= 1320 && profit >= 950,
                    "research games: a " + scope + " studio that researches from the first day at a fifth of its engineers takes between 95 and 132 per cent of what one that does not takes in ten years of "
                    + year + " days a year (" + plan / 10.0 + "%) and keeps no less (" + profit / 10.0 + "%)");
                Check(labPayback > 0 && labPayback <= ScaleCatalogue.PaybackMost[(int)PaybackKind.GameStudio] * 1150 / 1000 && basePayback > 0,
                    "research games: the " + scope + " studio that researches still pays back its capital in " + labPayback + " days, within 15 per cent of the end game's most of " + ScaleCatalogue.PaybackMost[(int)PaybackKind.GameStudio]);
            }
        }
        // a studio with nothing learned is the studio it was, day by day
        GameTenRun a = GameTen(Scope.Mid, 78, StudioYear, none, null), b = GameTen(Scope.Mid, 78, StudioYear, none, new GameLabSim(Scope.Mid, 0));
        StudioTen plain = TenYears(Scope.Mid, 78);
        Check(a.Cash == b.Cash && a.Capital == b.Capital && a.Games == b.Games && a.Cash == plain.Cash && a.Capital == plain.Capital && a.Games == plain.Games,
            "research games: a studio with nothing learned, with or without an idle lab, makes the very ten years the studio's own sim makes (" + a.Cash + " cents, " + a.Games + " games)");
        if (print)
        {
            Console.WriteLine("  research games: the balance took " + watch.ElapsedMilliseconds + " ms");
        }
    }
}
