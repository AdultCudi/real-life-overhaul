using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The four crafts a product's points come from, in the order the plan lists them (the studio's <see cref="Feed"/> less its first, none).</summary>
    public static class PlanCraft
    {
        public const int Build = 0, Design = 1, Product = 2, Test = 3, Count = 4;

        public static Feed FeedOf(int craft) => (Feed)(craft + 1);
    }

    /// <summary>What a plan is worked out from: the kind of product and the rules that build it, the firm's focus, crew and people, the pace wanted, and the work left to the next release.</summary>
    public struct PlanInput
    {
        public ProductKind Kind;
        public bool Studio;               // a game built by the studio's rules (its five parts); else the firms' own build rule, which builds a game outside a studio too
        public bool Living;               // the tech markets' curves give the designers' lift and the product people's boost (SectorRules); else the firms' own (FirmsRules)
        public int Focus;                 // Focus: the firm's share of engineers' time for features, fixes and debt (not a studio's game)
        public Crew Crew;                 // the firm's points a day by craft, as it makes them on a day at work
        public int[] People;              // the firm's people by craft (PlanCraft), null for none
        public int Wanted;                // the points a day the player wants (the whole team's); 0: the team as it is
        public long Left;                 // the work points left to the next release; 0 when there is none to name
        public long Now;                  // the points a day that reach this work today (a game's build points, a product's share of the engineers'); under 0: all the team makes
        public PartnerHand Partner;       // the partner that puts points in beside them, by the firm's own; none by default
        public int Owe;                   // the work points an AI model's re-launch still owes, paid from the whole of a day's points before any go into a feature (SegmentRules.Pay)
        public int Extra;                 // thousandths added to feature points beside the product people's boost (what a lab has learned); not a studio's game
        public int Debt;                  // the firm's debt, thousandths: it slows features; not a studio's game
        public int DaysAWeek;             // the days of a week those who build are at work; 0: all seven. The days a plan names are days on the calendar (PlanRules.OnCalendar)
    }

    /// <summary>A plan: for every 100 points of a day's work, how many each craft makes, set beside what the team makes now and what is short.</summary>
    public sealed class PlanResult
    {
        public ProductKind Kind;
        public bool Studio, Living;
        public int Focus;
        public long Wanted;               // points a day the plan is for
        public bool AsTeam;               // no pace was asked for: the plan is for the points the team makes now (or for 100 where it makes none)
        public readonly int[] Per100 = new int[PlanCraft.Count];      // points of every 100 by craft; they add up to 100
        public readonly long[] Need = new long[PlanCraft.Count];      // points a day by craft at the wanted pace
        public readonly long[] Have = new long[PlanCraft.Count];      // points a day the team makes now
        public readonly int[] HavePeople = new int[PlanCraft.Count];
        public readonly int[] MorePeople = new int[PlanCraft.Count];  // people to take on to make up what is short (0 when there is enough)
        public readonly int[] SparePeople = new int[PlanCraft.Count]; // people the craft has beyond what the plan wants
        public readonly long[] Each = new long[PlanCraft.Count];      // points a day one person of the craft makes (the team's average, or a middle-level person's with none)
        public int[] Parts;                                           // a studio's game: points of every 100 by part (design, tech, art, content, polish); null otherwise
        public long Reach;                                            // the points a day that reach this work today (PlanInput.Now, or all the team makes)
        public int DaysNow, DaysWanted;                               // days to the next release at today's pace and with the plan's team, days off among them; 0 when none to name
        public readonly int[] FocusDays = new int[PlanRules.Focuses];  // days to the next release at each focus with today's team; 0 when none to name (not a studio's game)
        public readonly int[] FocusTest = new int[PlanRules.Focuses];  // testers' points of every 100 at each focus (not a studio's game)
        public int FromCraft = -1, ToCraft = -1, Move;                // people who could move from the craft with the most spare to the one with the most short; -1 none
    }

    /// <summary>
    /// A product's plan (players, 19 Dec 2026: "for every 100 points, how many go into front end, back end, QA ... It does not show me what my current team are producing, thus what
    /// roles I need to recruit for ... Roll into how the different focus types affect the studio balance"). The crafts are the four that make points: engineers, designers, product
    /// people and testers (the rules do not tell one engineering role from another). A product built by the firms' rule (a service, an app, a licence, an AI model, a game outside a
    /// studio) is built by the engineers' points alone, so its mix is the balance the rules reward: designers at half the lift they can give and product people at half their boost
    /// (<see cref="SectorCatalogue.NeedHalf"/>, the team lines' own first mark), and the testers that fix what the engineers' share for fixes leaves at the focus. A studio's game takes
    /// points into five parts by craft, and its mix is found by building games on the studio's own rules (<see cref="GameMix"/>). Whole numbers only and nothing a frame: a plan is
    /// worked out when a page is written. Game-free; EconomyCheck's TechBreakdownChecks hold every figure to the rule it reads.
    /// </summary>
    public static class PlanRules
    {
        /// <summary>How many focuses a firm can take: a plan says what each makes of the team.</summary>
        public const int Focuses = (int)Focus.Count;

        /// <summary>The steps the wanted pace moves by, points a day.</summary>
        public static readonly int[] Steps = { 40, 60, 80, 100, 150, 200, 300, 400, 500, 600, 800, 1000, 1500, 2000, 3000, 5000, 8000, 12000, 20000 };

        /// <summary>The least and the most points a day a plan can be asked for (a typed number is held between them).</summary>
        public const int Least = 10, Most = 20000;

        /// <summary>The points a plan is for where the team makes none yet and none were asked for: the mix reads as "of every 100".</summary>
        public const int Hundred = 100;

        /// <summary>The choices of the wanted pace: the team as it is, then every step.</summary>
        public static int Choices => Steps.Length + 1;

        /// <summary>The pace a choice stands for: 0 (the team as it is) for the first, then the steps.</summary>
        public static int WantAt(int choice) => choice <= 0 ? 0 : Steps[Math.Min(choice, Steps.Length) - 1];

        /// <summary>The choice a kept pace shows as: the first for none, else the step nearest it (a typed number between two steps shows as the nearer).</summary>
        public static int ChoiceOf(int wanted) => wanted <= 0 ? 0 : 1 + StepOf(wanted);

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

        /// <summary>The pace a press on plus gives: the first step above the pace kept (from the team as it is, the first step); at the most it stays.</summary>
        public static int Above(int wanted)
        {
            for (int i = 0; i < Steps.Length; i++)
            {
                if (Steps[i] > wanted)
                {
                    return Steps[i];
                }
            }
            return Steps[Steps.Length - 1];
        }

        /// <summary>The pace a press on minus gives: the last step below the pace kept, and under the first step the team as it is (0). A typed pace steps to its neighbours.</summary>
        public static int Below(int wanted)
        {
            for (int i = Steps.Length - 1; i >= 0; i--)
            {
                if (Steps[i] < wanted)
                {
                    return Steps[i];
                }
            }
            return 0;
        }

        /// <summary>The most digits a typed pace is read from.</summary>
        public const int TypedLength = 5;

        /// <summary>A typed pace: its digits as a number held from the least to the most; 0 (no digit, or nothing but zeros) puts the plan back to the team as it is.</summary>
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
            return Kept((int)n);
        }

        /// <summary>A pace as it is kept: 0 for the team as it is, else held from the least to the most.</summary>
        public static int Kept(int wanted) => wanted <= 0 ? 0 : Math.Max(Least, Math.Min(Most, wanted));

        /// <summary>The pace a plan is for: the one asked for, else what the team makes now, else a hundred points.</summary>
        public static long Pace(int wanted, long have) => wanted > 0 ? Kept(wanted) : have > 0 ? have : Hundred;

        // ---------------------------------------------------------------- the firms' build rule

        /// <summary>
        /// The feature points a day of engineers' points gives a product at a focus, with a boost on them and the firm's debt against them: the sum
        /// <see cref="FirmsRules.Build"/> makes, in its order, so the days a plan names are the days the rule takes.
        /// </summary>
        public static long FeaturePoints(long points, int focus, int boost, int debt)
        {
            int[] split = FirmsCatalogue.FocusSplit[TalentCatalogue.Clamp(focus, 0, (int)Focus.Count - 1)];
            return Math.Max(0L, points) * split[0] / 1000 * (1000 + boost) / 1000 * 1000 / (1000 + Math.Max(0, debt));
        }

        /// <summary>The product people's boost on feature points by the rules in force, thousandths: the tech markets' curve, or the firms' own.</summary>
        public static int Boost(long engineering, long product, bool living)
        {
            var c = new Crew { Engineering = (int)Math.Min(int.MaxValue / 4, Math.Max(0L, engineering)), Product = (int)Math.Min(int.MaxValue / 4, Math.Max(0L, product)) };
            return living ? SectorRules.ProductBoost(c) : FirmsRules.ProductBoost(c);
        }

        /// <summary>
        /// The testers' points a day that fix what is left of the bugs the engineers make at a focus: their feature points (the boost on them) leave bugs at the crew's faults, the
        /// focus's share for fixes mends some at <see cref="FirmsCatalogue.PointsPerFix"/> points a bug, and a tester's point mends one (<see cref="FirmsRules.Build"/>). Before the
        /// firm's debt slows features, so a little over what is made, as the team lines count it (<see cref="TeamNeedRules.Testers"/>).
        /// </summary>
        public static long TestPoints(long engineering, int focus, int boost, int faults)
        {
            int[] split = FirmsCatalogue.FocusSplit[TalentCatalogue.Clamp(focus, 0, (int)Focus.Count - 1)];
            long e = Math.Max(0L, engineering);
            long made = e * split[0] / 1000 * (1000 + boost) / 1000 * Math.Max(30, faults) / 1000, self = e * split[1] / 1000 / FirmsCatalogue.PointsPerFix;
            return Math.Max(0L, made - self);
        }

        // The points of each craft that go with so many engineers' points: designers and product people at half of the most they can add, testers to keep up.
        private static void ServiceAt(long build, int focus, int faults, bool living, long[] points)
        {
            long design, product;
            if (living)
            {
                int gain = SectorCatalogue.DesignGain;
                design = TeamNeedRules.AmountFor(gain * SectorCatalogue.NeedHalf / 1000, SectorRules.DesignHalf(build), gain);
                long share = TeamNeedRules.AmountFor(SectorCatalogue.ProductGain * SectorCatalogue.NeedHalf / 1000, 100, SectorCatalogue.ProductGain);
                product = TeamNeedRules.ProductPointsFor((int)Math.Max(0L, share), build);
            }
            else
            {
                // the firms' own: appeal rises by the designers' points over the engineers', and feature points by the product people's share of the build times the gain
                long lift = FirmsCatalogue.DesignAppealMost * SectorCatalogue.NeedHalf / 1000, boost = FirmsCatalogue.ProductBoostMost * SectorCatalogue.NeedHalf / 1000;
                design = (lift * (build + 1) + 999) / 1000;
                product = (boost * build + FirmsCatalogue.ProductBoostGain - boost - 1) / (FirmsCatalogue.ProductBoostGain - boost);
            }
            points[PlanCraft.Build] = build;
            points[PlanCraft.Design] = Math.Max(0L, design);
            points[PlanCraft.Product] = Math.Max(0L, product);
            points[PlanCraft.Test] = TestPoints(build, focus, Boost(build, Math.Max(0L, product), living), faults);
        }

        /// <summary>
        /// The points of each craft that make a day's <paramref name="wanted"/> points of a product built by the firms' rule: the engineers' points are found so that the four add up to
        /// the pace (the others grow with the engineers').
        /// </summary>
        public static void ServiceMix(int focus, int faults, long wanted, bool living, long[] into)
        {
            var at = new long[PlanCraft.Count];
            long lo = 0, hi = Math.Max(1L, wanted);
            for (int i = 0; i < 40 && lo < hi; i++)
            {
                long mid = (lo + hi + 1) / 2;
                ServiceAt(mid, focus, faults, living, at);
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
            ServiceAt(lo, focus, faults, living, into);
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

        // ---------------------------------------------------------------- a studio's game

        private static int[] _gameMix;

        /// <summary>
        /// The mix of a studio's points that fills the parts of a game most evenly: found by building a game on the studio's own rules (<see cref="StudioRules.Build"/>) with a mix of
        /// engineers, designers, product people and testers, and moving a point from one craft to another while the part that came out the least built gets better. No mix fills every
        /// part (content is fed by engineers and designers both, so it runs over while tech and art are met), which is why the least built part is what a mix is judged by. The same
        /// for every budget and genre (the parts' plan is shares of the game's), so it is found once: a few hundred short builds the first time a page asks, never again.
        /// Points of every 100, in <see cref="PlanCraft"/> order.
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
                _gameMix = mix;
            }
            return _gameMix;
        }

        /// <summary>The thousandths of its plan the least built part of a game reaches when it is built with a mix (points of every 100), to the end, on the rules' own sums.</summary>
        public static int GameScore(int[] mix)
        {
            const int scale = 40, work = 160000;   // 4,000 points a day: a game of forty days, so that a day's rounding is a small share of a part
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

        // ---------------------------------------------------------------- the work left

        /// <summary>The work points a new product of a kind needs before it can launch by the firms' rule: its first features, or a game's whole size.</summary>
        public static long PointsToLaunch(ProductKind kind, int scope)
        {
            if (kind == ProductKind.Game)
            {
                return FirmsCatalogue.GameScope[TalentCatalogue.Clamp(scope, 0, 2)];
            }
            long left = 0;
            for (int f = 0; f < FirmsCatalogue.LaunchFeatures; f++)
            {
                left += FirmsRules.FeatureCost(f);
            }
            return left;
        }

        /// <summary>
        /// The work points left to a product's next release by the firms' rule: what the launch needs while it is being built (a game's whole size), the next feature's cost once it is
        /// on sale. None for a withdrawn product, or a game on sale.
        /// </summary>
        public static long PointsLeft(Product p)
        {
            if (p == null || p.Stage >= 2)
            {
                return 0;
            }
            if (p.K == ProductKind.Game)
            {
                return p.Stage == 0 ? Math.Max(0L, FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)] - (long)p.Progress) : 0;
            }
            long left = 0;
            int to = p.Stage == 0 ? Math.Max(p.Features + 1, FirmsCatalogue.LaunchFeatures) : p.Features + 1;
            for (int f = p.Features; f < to; f++)
            {
                left += FirmsRules.FeatureCost(f);
            }
            return Math.Max(0L, left - p.Progress);
        }

        /// <summary>
        /// Days of work as days on the calendar, for a team at work so many days of a week (0 or seven: every day), to the nearest: ten days of a team that works from Monday to Friday are
        /// fourteen.
        /// </summary>
        public static int OnCalendar(int days, int daysAWeek) => daysAWeek <= 0 || daysAWeek >= FirmsCatalogue.WeekDays ? days
            : (int)Math.Min(99999L, ((long)days * FirmsCatalogue.WeekDays + daysAWeek / 2) / daysAWeek);

        // ---------------------------------------------------------------- a plan

        /// <summary>The plan for a kind of product at a focus and a pace, beside what the team makes now.</summary>
        public static PlanResult Build(in PlanInput input)
        {
            bool studio = input.Studio && input.Kind == ProductKind.Game;
            var r = new PlanResult { Kind = input.Kind, Studio = studio, Living = input.Living, Focus = TalentCatalogue.Clamp(input.Focus, 0, (int)Focus.Count - 1) };
            Crew c = input.Crew;
            int faults = Math.Max(30, c.Faults);
            r.Have[PlanCraft.Build] = Math.Max(0, c.Engineering);
            r.Have[PlanCraft.Design] = Math.Max(0, c.Design);
            r.Have[PlanCraft.Product] = Math.Max(0, c.Product);
            r.Have[PlanCraft.Test] = Math.Max(0, c.Testing);
            long haveAll = r.Have[0] + r.Have[1] + r.Have[2] + r.Have[3];
            r.AsTeam = input.Wanted <= 0;
            r.Wanted = Pace(input.Wanted, haveAll);
            for (int i = 0; i < PlanCraft.Count; i++)
            {
                r.HavePeople[i] = input.People != null && i < input.People.Length ? Math.Max(0, input.People[i]) : 0;
                r.Each[i] = TeamNeedRules.BuilderEach(r.Have[i], r.HavePeople[i]);
            }
            var shares = new long[PlanCraft.Count];
            if (studio)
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
                ServiceMix(r.Focus, faults, r.Wanted, input.Living, shares);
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
            long own = input.Now >= 0 ? input.Now : studio ? haveAll : r.Have[PlanCraft.Build];
            r.Reach = own + input.Partner.Beside(own);
            if (studio)
            {
                GameDays(r, input, own, haveAll);
            }
            else
            {
                ServiceDays(r, input, own, faults);
            }
            return r;
        }

        // A studio's game: every craft's points are work, so the days are the work left over the points that reach it, and the plan's team reaches it in the same share.
        private static void GameDays(PlanResult r, in PlanInput input, long own, long haveAll)
        {
            if (input.Left <= 0)
            {
                return;
            }
            r.DaysNow = OnCalendar(StudioRules.DaysLeft(input.Left, r.Reach), input.DaysAWeek);
            r.DaysWanted = OnCalendar(StudioRules.DaysLeft(input.Left, Planned(input, own, r.Wanted, haveAll)), input.DaysAWeek);
        }

        // The points a day a plan's team brings to the work: they reach it in the same share as today's team's (all of them where none do now), with what a partner puts in beside so many.
        private static long Planned(in PlanInput input, long own, long planned, long have)
        {
            long brings = have > 0 && own > 0 ? planned * own / have : planned;
            return brings + input.Partner.Beside(brings);
        }

        // The days to the next release with so many of the engineers' points a day, as the build counts them (FirmsRules.Build): what a re-launch still owes is paid first, from the whole of a
        // day's points, and what is left of the day it is paid off goes into the feature.
        private static int DaysOf(in PlanInput input, long points, int focus, int boost)
        {
            long features = FeaturePoints(points, focus, boost, input.Debt);
            if (input.Owe <= 0 || features <= 0)
            {
                return StudioRules.DaysLeft(input.Left, features);
            }
            long owing = input.Owe / points, rest = input.Owe % points, begun = rest > 0 ? FeaturePoints(points - rest, focus, boost, input.Debt) : 0;
            return (int)Math.Min(99999L, owing + (rest > 0 ? 1 : 0) + (input.Left > begun ? StudioRules.DaysLeft(input.Left - begun, features) : 0));
        }

        // The firms' rule: the engineers' points that reach the product become feature points by the focus, the boost and the debt; and what each focus makes of today's team.
        private static void ServiceDays(PlanResult r, in PlanInput input, long own, int faults)
        {
            long have = r.Have[PlanCraft.Build];
            int boostNow = Boost(have, r.Have[PlanCraft.Product], input.Living) + input.Extra;
            int boostPlan = Boost(r.Need[PlanCraft.Build], r.Need[PlanCraft.Product], input.Living) + input.Extra;
            var at = new long[PlanCraft.Count];
            var per = new int[PlanCraft.Count];
            for (int f = 0; f < (int)Focus.Count; f++)
            {
                ServiceMix(f, faults, r.Wanted, input.Living, at);
                Per100Of(at, per);
                r.FocusTest[f] = per[PlanCraft.Test];
                r.FocusDays[f] = input.Left > 0 ? OnCalendar(DaysOf(input, r.Reach, f, boostNow), input.DaysAWeek) : 0;
            }
            if (input.Left <= 0)
            {
                return;
            }
            r.DaysNow = r.FocusDays[r.Focus];
            r.DaysWanted = OnCalendar(DaysOf(input, Planned(input, own, r.Need[PlanCraft.Build], have), r.Focus, boostPlan), input.DaysAWeek);
        }
    }
}
