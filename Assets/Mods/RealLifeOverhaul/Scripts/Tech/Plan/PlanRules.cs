using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The four crafts a product's points come from, in the order the plan lists them (the studio's <see cref="Feed"/> less its first, none).</summary>
    public static class PlanCraft
    {
        public const int Build = 0, Design = 1, Product = 2, Test = 3, Count = 4;

        public static Feed FeedOf(int craft) => (Feed)(craft + 1);
    }

    /// <summary>What a plan is worked out from: the kind of product and the firm's focus, the firm's crew and people, the pace wanted, and the points left to the next release.</summary>
    public struct PlanInput
    {
        public ProductKind Kind;
        public int Focus;                 // Focus: the firm's share of builders' time for features, fixes and debt (services only)
        public Crew Crew;                 // the firm's points a day by craft, as it makes them now
        public int[] People;              // the firm's people by craft (PlanCraft), null for none
        public int Wanted;                // the points a day the player wants (the whole team's); 0: the team as it is
        public long Left;                 // the work points left to the next release; 0 when there is none to name
    }

    /// <summary>A plan: for every 100 points of a day's work, how many each craft makes, set beside what the team makes now and what is short.</summary>
    public sealed class PlanResult
    {
        public ProductKind Kind;
        public int Focus;
        public long Wanted;               // points a day the plan is for
        public readonly int[] Per100 = new int[PlanCraft.Count];      // points of every 100 by craft; they add up to 100
        public readonly long[] Need = new long[PlanCraft.Count];      // points a day by craft at the wanted pace
        public readonly long[] Have = new long[PlanCraft.Count];      // points a day the team makes now
        public readonly int[] HavePeople = new int[PlanCraft.Count];
        public readonly int[] MorePeople = new int[PlanCraft.Count];  // people to take on to make up what is short (0 when there is enough)
        public readonly int[] SparePeople = new int[PlanCraft.Count]; // people the craft has beyond what the plan wants
        public readonly long[] Each = new long[PlanCraft.Count];      // points a day one person of the craft makes (the team's average, or a middle-level person's with none)
        public int[] Parts;                                           // a game: points of every 100 by part (design, tech, art, content, polish); null for a service
        public int DaysNow, DaysWanted;                               // days to the next release at the team's pace now and at the wanted pace; 0 when none to name
        public int FromCraft = -1, ToCraft = -1, Move;                // people who could move from the craft with the most spare to the one with the most short; -1 none
    }

    /// <summary>
    /// A product's plan (the owner's players, 19 Dec 2026: "break down the points per 100 by craft against what the team makes now, what roles to hire, and how the focus changes it").
    /// The crafts are the four that make points: builders, designers, product people and testers. For a service (an app, software as a service, a licence, an AI model) the mix is what the rules
    /// ask of the builders' points: designers at half the lift they can give (<see cref="TeamNeedRules.Designers"/>), product people at half the boost, and the testers that keep up with
    /// the bugs the builders make at the focus (<see cref="TeamNeedRules.Testers"/>); a game's is found by building games on the studio's own rules (<see cref="GameMix"/>). Whole numbers
    /// only and nothing a frame: it is worked out when a page is written. Game-free; EconomyCheck's TechBreakdownChecks hold it to the rules it reads.
    /// </summary>
    public static class PlanRules
    {
        /// <summary>The steps the wanted pace moves by, points a day.</summary>
        public static readonly int[] Steps = { 40, 60, 80, 100, 150, 200, 300, 400, 500, 600, 800, 1000, 1500, 2000, 3000, 5000 };

        /// <summary>The most points a day a plan can want (the last step).</summary>
        public static int Most => Steps[Steps.Length - 1];

        /// <summary>The step nearest a pace, the first when under it.</summary>
        public static int StepOf(long wanted)
        {
            int best = 0;
            for (int i = 1; i < Steps.Length; i++)
            {
                if (Math.Abs(Steps[i] - wanted) < Math.Abs(Steps[best] - wanted))
                {
                    best = i;
                }
            }
            return best;
        }

        /// <summary>The most digits a typed pace is read from.</summary>
        public const int TypedLength = 5;

        /// <summary>A typed pace: its digits as a number held to the range of the steps; 0 (no digit, or nothing but zeros) puts the pace back to the team as it is.</summary>
        public static int Typed(string text)
        {
            long n = 0;
            int digits = 0;
            for (int i = 0; text != null && i < text.Length && digits < TypedLength; i++)
            {
                if (text[i] >= '0' && text[i] <= '9')
                {
                    n = n * 10 + (text[i] - '0');
                    digits++;
                }
            }
            return n <= 0 ? 0 : (int)Math.Max(Steps[0], Math.Min(Most, n));
        }

        /// <summary>The pace a plan is for: the one asked for, held to the steps' range, else the step the team's points a day are nearest.</summary>
        public static int Pace(int wanted, long have) => wanted > 0 ? Math.Max(Steps[0], Math.Min(Most, wanted)) : Steps[StepOf(Math.Max(0L, have))];

        // ---------------------------------------------------------------- a service

        // The people points of each craft that a pace of the builders' own asks for, at a focus and a crew's faults: designers and product people at half their top, testers to keep up.
        private static void ServiceAt(long build, int focus, int faults, long[] points)
        {
            long half = SectorCatalogue.DesignGain * SectorCatalogue.NeedHalf / 1000;
            long design = TeamNeedRules.AmountFor((int)half, SectorRules.DesignHalf(build), SectorCatalogue.DesignGain);
            long shareHalf = TeamNeedRules.AmountFor(SectorCatalogue.ProductGain * SectorCatalogue.NeedHalf / 1000, 100, SectorCatalogue.ProductGain);
            long product = Math.Max(0L, TeamNeedRules.ProductPointsFor((int)Math.Max(0L, shareHalf), build));
            var c = new Crew { Engineering = (int)Math.Min(int.MaxValue / 4, build), Product = (int)Math.Min(int.MaxValue / 4, product), Faults = faults };
            long test = TeamNeedRules.Testers(c, new SectorTeam(), focus).Points;
            points[PlanCraft.Build] = build;
            points[PlanCraft.Design] = Math.Max(0L, design);
            points[PlanCraft.Product] = product;
            points[PlanCraft.Test] = test;
        }

        /// <summary>
        /// The points of each craft that make a day's <paramref name="wanted"/> points of a service, by the rules above: the builders' points are found so that the four add up to the pace
        /// (the others grow with the builders').
        /// </summary>
        public static void ServiceMix(int focus, int faults, long wanted, long[] into)
        {
            var at = new long[PlanCraft.Count];
            long lo = 0, hi = Math.Max(1L, wanted);
            for (int i = 0; i < 40 && lo < hi; i++)
            {
                long mid = (lo + hi + 1) / 2;
                ServiceAt(mid, focus, faults, at);
                long total = at[0] + at[1] + at[2] + at[3];
                if (total <= wanted)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid - 1;
                }
            }
            ServiceAt(lo, focus, faults, into);
        }

        /// <summary>Whole numbers adding up to exactly 100 in the ratio of the given shares (the largest remainders take the few left over).</summary>
        public static void Per100Of(long[] shares, int[] into)
        {
            long total = 0;
            for (int i = 0; i < shares.Length; i++)
            {
                total += Math.Max(0L, shares[i]);
            }
            var rem = new long[shares.Length];
            int given = 0;
            for (int i = 0; i < shares.Length; i++)
            {
                long s = Math.Max(0L, shares[i]);
                into[i] = total > 0 ? (int)(s * 100 / total) : 0;
                rem[i] = total > 0 ? s * 100 % total : 0;
                given += into[i];
            }
            while (total > 0 && given < 100)
            {
                int best = 0;
                for (int i = 1; i < shares.Length; i++)
                {
                    if (rem[i] > rem[best])
                    {
                        best = i;
                    }
                }
                into[best]++;
                rem[best] = -1;
                given++;
            }
        }

        // ---------------------------------------------------------------- a game

        private static int[] _gameMix;
        private static long[] _gameShares;

        /// <summary>
        /// The mix of a studio's points that fills every part of a game: found by building a game on the studio's own rules (<see cref="StudioRules.Build"/>) with a mix of builders, designers,
        /// product people and testers, and moving a point from one craft to another while the part that came out the least built gets better. The same for every scope and genre (the parts'
        /// plan is shares of the game's), so it is found once. Points of every 100, in <see cref="PlanCraft"/> order.
        /// </summary>
        public static int[] GameMix()
        {
            if (_gameMix == null)
            {
                var mix = new[] { 59, 36, 3, 2 };
                int best = GameScore(mix);
                for (int round = 0; round < 80; round++)
                {
                    bool moved = false;
                    for (int from = 0; from < PlanCraft.Count; from++)
                    {
                        for (int to = 0; to < PlanCraft.Count; to++)
                        {
                            if (from == to || mix[from] <= 0)
                            {
                                continue;
                            }
                            mix[from]--;
                            mix[to]++;
                            int score = GameScore(mix);
                            if (score > best)
                            {
                                best = score;
                                moved = true;
                            }
                            else
                            {
                                mix[from]++;
                                mix[to]--;
                            }
                        }
                    }
                    if (!moved)
                    {
                        break;
                    }
                }
                _gameShares = new long[PlanCraft.Count];
                for (int i = 0; i < PlanCraft.Count; i++)
                {
                    _gameShares[i] = mix[i];
                }
                _gameMix = mix;
            }
            return _gameMix;
        }

        /// <summary>The thousandths of its plan the least built part of a game reaches when it is built with a mix (points of every 100), to the end, on the rules' own sums.</summary>
        public static int GameScore(int[] mix)
        {
            const int scale = 4, work = 16000;   // 400 points a day: a game of forty days, so that a day's rounding is a small share of a part
            var g = new GameDev { Plan = work, Work = work };
            var c = new StudioCrew
            {
                Engineering = mix[PlanCraft.Build] * scale, Design = mix[PlanCraft.Design] * scale, Product = mix[PlanCraft.Product] * scale, Testing = mix[PlanCraft.Test] * scale,
                CraftEngineering = 60, CraftDesign = 60, CraftProduct = 60, CraftTesting = 60, Faults = 30
            };
            for (int day = 0; day < 400 && g.Phase < (int)GamePhase.Ready; day++)
            {
                StudioRules.Build(g, c, 1000, day);
                StudioRules.Advance(g, day);
            }
            int least = StudioCatalogue.CoverageMost;
            for (int p = 0; p < (int)Part.Count; p++)
            {
                least = Math.Min(least, StudioRules.Coverage(g.PartDone[p], work * StudioCatalogue.PartNeed[p] / 1000));
            }
            return least;
        }

        /// <summary>The parts of a game's plan, points of every 100: the catalogue's needs.</summary>
        public static int[] GameParts()
        {
            var parts = new int[(int)Part.Count];
            for (int p = 0; p < parts.Length; p++)
            {
                parts[p] = StudioCatalogue.PartNeed[p] / 10;
            }
            return parts;
        }

        // ---------------------------------------------------------------- a plan

        /// <summary>The plan for a kind of product at a focus and a pace, beside what the team makes now.</summary>
        public static PlanResult Build(in PlanInput input)
        {
            var r = new PlanResult { Kind = input.Kind, Focus = TalentCatalogue.Clamp(input.Focus, 0, (int)Focus.Count - 1) };
            Crew c = input.Crew;
            r.Have[PlanCraft.Build] = Math.Max(0, c.Engineering);
            r.Have[PlanCraft.Design] = Math.Max(0, c.Design);
            r.Have[PlanCraft.Product] = Math.Max(0, c.Product);
            r.Have[PlanCraft.Test] = Math.Max(0, c.Testing);
            long haveAll = r.Have[0] + r.Have[1] + r.Have[2] + r.Have[3];
            r.Wanted = Pace(input.Wanted, haveAll);
            for (int i = 0; i < PlanCraft.Count; i++)
            {
                r.HavePeople[i] = input.People != null && i < input.People.Length ? Math.Max(0, input.People[i]) : 0;
                r.Each[i] = TeamNeedRules.BuilderEach(r.Have[i], r.HavePeople[i]);
            }
            var shares = new long[PlanCraft.Count];
            if (input.Kind == ProductKind.Game)
            {
                int[] mix = GameMix();
                for (int i = 0; i < PlanCraft.Count; i++)
                {
                    shares[i] = mix[i];
                }
                r.Parts = GameParts();
            }
            else
            {
                ServiceMix(r.Focus, Math.Max(30, c.Faults), r.Wanted, shares);
            }
            Per100Of(shares, r.Per100);
            for (int i = 0; i < PlanCraft.Count; i++)
            {
                r.Need[i] = (r.Wanted * r.Per100[i] + 50) / 100;
                long gap = r.Need[i] - r.Have[i];
                r.MorePeople[i] = gap > 0 ? TeamNeedRules.PeopleToAdd(r.Have[i], r.Need[i], r.Each[i]) : 0;
                r.SparePeople[i] = gap < 0 ? (int)Math.Min(100000L, (-gap) / Math.Max(1L, r.Each[i])) : 0;
            }
            int to = -1, from = -1;
            for (int i = 0; i < PlanCraft.Count; i++)
            {
                if (r.MorePeople[i] > 0 && (to < 0 || r.MorePeople[i] > r.MorePeople[to]))
                {
                    to = i;
                }
                if (r.SparePeople[i] > 0 && (from < 0 || r.SparePeople[i] > r.SparePeople[from]))
                {
                    from = i;
                }
            }
            if (to >= 0 && from >= 0)
            {
                r.FromCraft = from;
                r.ToCraft = to;
                r.Move = Math.Min(r.MorePeople[to], r.SparePeople[from]);
            }
            if (input.Left > 0)
            {
                bool game = input.Kind == ProductKind.Game;
                r.DaysNow = DaysTo(game, r.Focus, input.Left, game ? haveAll : r.Have[PlanCraft.Build]);
                r.DaysWanted = DaysTo(game, r.Focus, input.Left, game ? r.Wanted : r.Need[PlanCraft.Build]);
            }
            return r;
        }

        // Days to build so many points at a builders' pace: a game's work is the points of all the crafts together (the pace given is the whole team's then); a service's features take the
        // focus's share of the builders' time, with the product people's boost on it.
        private static int DaysTo(bool game, int focus, long left, long builders)
        {
            if (game)
            {
                return StudioRules.DaysLeft(left, builders);
            }
            int[] split = FirmsCatalogue.FocusSplit[TalentCatalogue.Clamp(focus, 0, (int)Focus.Count - 1)];
            long perDay = Math.Max(0L, builders) * split[0] / 1000;
            return StudioRules.DaysLeft(left, perDay);
        }

        /// <summary>The share of testers in every 100 points of a service at a focus (the focus lines of the plan): how a focus moves the balance.</summary>
        public static int TestersPer100(int focus, int faults, long wanted)
        {
            var at = new long[PlanCraft.Count];
            var per = new int[PlanCraft.Count];
            ServiceMix(focus, Math.Max(30, faults), Math.Max(1L, wanted), at);
            Per100Of(at, per);
            return per[PlanCraft.Test];
        }
    }
}
