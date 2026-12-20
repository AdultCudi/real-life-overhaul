using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// What the owners of two firms say to a merger (stage D of the group): each body of owners weighs six things against figures read from the firms and the plan, its chance of agreeing is
    /// the weighing and nothing else, and a sitting rolls it by a hash of the talks and the owner so that loading and sitting again changes nothing. Shareholders of a listed firm vote after a
    /// notice. Whole numbers only. Game-free. COST: a loop over at most a dozen bodies of owners, on a click or a sitting.
    /// </summary>
    public static class BoardRules
    {
        // Holder kinds as Tech's HolderKind numbers them (a check holds the two equal).
        public const int KindFounders = 0, KindPool = 1, KindVc = 2, KindAngel = 3, KindFund = 4, KindPlayer = 5, KindPublic = 6;

        public const int EmphasisNone = 0, EmphasisMoney = 1, EmphasisFuture = 2, EmphasisRights = 3;

        /// <summary>A number for one body of owners: its kind and, for a venture firm, which.</summary>
        public static int Key(int kind, int who) => kind * 1000 + (kind == KindVc ? who : 0);

        /// <summary>A fixed hash, the same on every machine, for the rolls of a talks (the same mix as Tech's, kept here so the group reads no other feature).</summary>
        public static uint Hash(int seed, int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)a * 0x85EBCA77u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)b * 0xC2B2AE3Du;
                h = (h << 11) | (h >> 21);
                h ^= (uint)c * 0x27D4EB2Fu;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return h;
            }
        }

        /// <summary>0 to 999: the roll of one body of owners at one sitting of one talks.</summary>
        public static int Roll(int seed, int talks, int sitting, int key) => (int)(Hash(seed, talks, sitting, key) % 1000u);

        private static int Clamp(int v, int least, int most) => v < least ? least : v > most ? most : v;

        // ------------------------------------------------------------------------------------------------- what they weigh

        /// <summary>The six weights of a body of owners, summing to 100. A want that does not apply (a preference it does not carry) is given to the value of its lines.</summary>
        public static int[] Weights(BoardGroup g)
        {
            int[] w;
            switch (g.Kind)
            {
                case KindPlayer:
                    w = new[] { 30, 20, 20, 10, 20, 0 };
                    break;
                case KindVc:
                    w = new[] { 30, 10, 25, 5, 10, 20 };
                    if (g.Temper > 600)
                    {
                        w[(int)BoardWant.Growth] -= 10;
                        w[(int)BoardWant.Terms] += 10;
                    }
                    else if (g.Temper < 400)
                    {
                        w[(int)BoardWant.Growth] += 10;
                        w[(int)BoardWant.Terms] -= 10;
                    }
                    break;
                case KindAngel:
                case KindFund:
                    w = new[] { 35, 20, 20, 15, 0, 10 };
                    break;
                case KindPool:
                    w = new[] { 40, 15, 30, 15, 0, 0 };
                    break;
                case KindFounders:
                    w = new[] { 35, 15, 25, 10, 15, 0 };   // co-founders: what their shares are worth, where the firm is going, and their say
                    break;
                default:
                    w = new[] { 40, 30, 15, 15, 0, 0 };
                    break;
            }
            if (g.PrefBefore <= 0 && w[(int)BoardWant.Terms] > 0)
            {
                w[(int)BoardWant.Value] += w[(int)BoardWant.Terms];
                w[(int)BoardWant.Terms] = 0;
            }
            return w;
        }

        private static int Mean(int sides, int s, int o) => sides == 1 ? s : sides == 2 ? o : (s + o) / 2;

        /// <summary>
        /// The six scores of a body of owners, -100 to 100, from real figures: what its lines are worth, the profit and growth and debt of the joint firm against its own, its say,
        /// its cover.
        /// </summary>
        public static int[] Scores(BoardPlan p, BoardGroup g, bool trim)
        {
            var sc = new int[(int)BoardWant.Count];
            long vs = Math.Max(1, p.S.Value), vo = Math.Max(1, p.O.Value), vj = vs + vo;
            long before = Math.Max(1, g.ValueBefore);
            sc[(int)BoardWant.Value] = Clamp((int)(((g.ValueAfter + g.CashIn - g.ValueBefore) * 1000 / before) / 2), -100, 100);
            long profitJoint = p.S.ProfitDay + p.O.ProfitDay;
            profitJoint += trim ? Math.Abs(profitJoint) * HoldingCatalogue.TrimProfitBp / 10000 : 0;
            int yieldS = (int)Math.Max(-1000000, Math.Min(1000000, p.S.ProfitDay * 100000 / vs)), yieldO = (int)Math.Max(-1000000, Math.Min(1000000, p.O.ProfitDay * 100000 / vo));
            int yieldJ = (int)Math.Max(-1000000, Math.Min(1000000, profitJoint * 100000 / vj)), yieldB = Mean(g.Sides, yieldS, yieldO);
            sc[(int)BoardWant.Profit] = Clamp((int)((long)(yieldJ - yieldB) * 100 / Math.Max(1, Math.Abs(yieldB)) * 5), -100, 100);
            int growJ = (int)((p.S.GrowthBp * vs + p.O.GrowthBp * vo) / vj), growB = Mean(g.Sides, p.S.GrowthBp, p.O.GrowthBp);
            sc[(int)BoardWant.Growth] = Clamp((growJ - growB) / 10, -100, 100);
            int debtS = (int)Math.Min(100000, p.S.Debt * 10000 / vs), debtO = (int)Math.Min(100000, p.O.Debt * 10000 / vo);
            int debtJ = (int)Math.Min(100000, (p.S.Debt + p.O.Debt) * 10000 / vj), debtB = Mean(g.Sides, debtS, debtO);
            sc[(int)BoardWant.Debt] = Clamp((debtB - debtJ) / 20, -100, 100);
            if (g.Kind == KindPlayer)
            {
                sc[(int)BoardWant.Control] = Clamp((g.ShareAfterMille - 500) / 5, -100, 100);
            }
            else
            {
                int was = Math.Max(50, g.ShareBeforeMille);
                int seat = g.SeatsAfter > g.Seats ? HoldingCatalogue.SeatScore : g.SeatsAfter < g.Seats ? -HoldingCatalogue.SeatScore : 0;   // a seat at the joint table is say too
                sc[(int)BoardWant.Control] = Clamp((g.ShareAfterMille - g.ShareBeforeMille) * 1000 / was / 5 + seat, -100, 100);
            }
            if (g.PrefBefore > 0)
            {
                int coverB = g.Sides == 1 ? p.CoverS : g.Sides == 2 ? p.CoverO : Math.Min(p.CoverS, p.CoverO);
                sc[(int)BoardWant.Terms] = Clamp((p.CoverJoint - coverB) / 10, -100, 100);
            }
            return sc;
        }

        private static int Base(BoardGroup g)
        {
            switch (g.Kind)
            {
                case KindVc:
                    return 500 - (g.Temper - 500) / 8;
                case KindAngel:
                    return 560;
                case KindFund:
                    return 500;
                case KindPool:
                    return 600;
                case KindFounders:
                    return 540;
                case KindPlayer:
                    return 1000;
                default:
                    return 480;
            }
        }

        private static bool InEmphasis(int emphasis, int want)
        {
            switch (emphasis)
            {
                case EmphasisMoney:
                    return want == (int)BoardWant.Value || want == (int)BoardWant.Profit;
                case EmphasisFuture:
                    return want == (int)BoardWant.Growth || want == (int)BoardWant.Debt;
                case EmphasisRights:
                    return want == (int)BoardWant.Control || want == (int)BoardWant.Terms;
                default:
                    return false;
            }
        }

        /// <summary>True while the boards of the firm at a place have agreed the terms and its shareholders' vote is still to come: its owners are the ones the boards asked until then.</summary>
        public static bool Agreed(BoardTalks t, string place)
        {
            return t != null && t.State == TalksState.Notice && !string.IsNullOrEmpty(place) && (t.PlaceS == place || t.PlaceO == place);
        }

        /// <summary>True if a fairness opinion bought on <paramref name="opinionDay"/> still stands on <paramref name="day"/> and the premium is inside the band it calls fair.</summary>
        public static bool Backed(int opinionDay, int premiumBp, int day)
        {
            return opinionDay > 0 && day <= opinionDay + HoldingCatalogue.OpinionDays && Math.Abs(premiumBp) <= HoldingCatalogue.FairBandBp;
        }

        /// <summary>One body of owners' answer: its chance of agreeing, whether its say is needed, and what weighs most for and against.</summary>
        public static BoardVerdict Verdict(BoardPlan p, BoardGroup g, bool trim, int emphasis, bool backed, bool advised)
        {
            int[] w = Weights(g), sc = Scores(p, g, trim);
            int lean = 0, best = -1, worst = -1, bestV = 0, worstV = 0, bonus = 0;
            for (int k = 0; k < w.Length; k++)
            {
                int part = w[k] * sc[k];
                lean += part;
                if (w[k] > 0 && (best < 0 || part > bestV))
                {
                    best = k;
                    bestV = part;
                }
                if (w[k] > 0 && (worst < 0 || part < worstV))
                {
                    worst = k;
                    worstV = part;
                }
                if (InEmphasis(emphasis, k) && sc[k] > 0)
                {
                    bonus += part;
                }
            }
            lean /= 100;
            bonus = Math.Min(HoldingCatalogue.EmphasisMost, bonus * HoldingCatalogue.LeanFactor / 200);
            int chance = Base(g) + lean * HoldingCatalogue.LeanFactor + bonus;
            if (g.Kind != KindPlayer)
            {
                chance += backed ? HoldingCatalogue.OpinionBonus : 0;
                chance += !advised && g.Kind == KindPublic ? HoldingCatalogue.UnadvisedPublic : 0;
                chance = Clamp(chance, HoldingCatalogue.ChanceLeast, HoldingCatalogue.ChanceMost);
            }
            else
            {
                chance = 1000;
            }
            // an investor with a seat or a large stake must agree, and so must co-founders who hold a large stake between them
            bool needed = ((g.Kind == KindVc || g.Kind == KindAngel || g.Kind == KindFund) && (g.Seats > 0 || g.ShareBeforeMille >= HoldingCatalogue.ConsentMille))
                          || (g.Kind == KindFounders && g.ShareBeforeMille >= HoldingCatalogue.ConsentMille);
            return new BoardVerdict
            {
                Key = g.Key, Kind = g.Kind, Who = g.Who, Chance = chance, Required = needed, Votes = g.Kind == KindPublic, Lean = lean, Want = best, Against = worst,
                ScoreWant = best >= 0 ? sc[best] : 0, ScoreAgainst = worst >= 0 ? sc[worst] : 0
            };
        }

        /// <summary>Every body of owners' answer to the plan at its terms, in the plan's order.</summary>
        public static void Verdicts(BoardPlan p, BoardTalks t, int emphasis, int day, List<BoardVerdict> into)
        {
            into.Clear();
            bool backed = t != null && Backed(t.Opinion, t.PremiumBp, day), advised = t != null && t.Opinion > 0 && day <= t.Opinion + HoldingCatalogue.OpinionDays;
            bool trim = t != null && t.Staff == 1;
            for (int i = 0; i < p.Groups.Count; i++)
            {
                into.Add(Verdict(p, p.Groups[i], trim, emphasis, backed, advised));
            }
        }

        /// <summary>The chance, in thousandths, that every body whose say is needed agrees at once, and the shareholders too when the firm is listed: the product of their chances.</summary>
        public static int Overall(List<BoardVerdict> verdicts, bool publicToo)
        {
            long chance = 1000;
            for (int i = 0; i < verdicts.Count; i++)
            {
                BoardVerdict v = verdicts[i];
                if (v.Required || (publicToo && v.Votes))
                {
                    chance = chance * v.Chance / 1000;
                }
            }
            return (int)chance;
        }

        /// <summary>The public's chance among the answers, in thousandths; 1000 for a firm with no public, whose vote passes.</summary>
        public static int PublicChance(List<BoardVerdict> verdicts)
        {
            for (int i = 0; i < verdicts.Count; i++)
            {
                if (verdicts[i].Votes)
                {
                    return verdicts[i].Chance;
                }
            }
            return 1000;
        }

        /// <summary>
        /// The chance, in thousandths, that the shareholders say yes at their vote if it were held now: the one a notice and a paper tell. The case made at a sitting moves the boards that heard
        /// it and not the shareholders, who vote weeks later, so no emphasis counts here (<see cref="Vote"/> is rolled on the same answers).
        /// </summary>
        public static int VoteChance(BoardPlan p, BoardTalks t, int day, List<BoardVerdict> into)
        {
            Verdicts(p, t, EmphasisNone, day, into);
            return PublicChance(into);
        }

        // ------------------------------------------------------------------------------------------------- the sitting and the vote

        /// <summary>
        /// A sitting of the boards: each body whose say is needed rolls its chance. All agree, or the one with the least chance among those that did not is named, with the want
        /// that weighs against the terms with it (-1 when none does: the terms did too little for it). The staff are asked too, and do not block it.
        /// <paramref name="sitting"/> is the sitting's number (1 for the first).
        /// </summary>
        public static SittingOutcome Sit(List<BoardVerdict> verdicts, int seed, int talks, int sitting, out bool staffNo)
        {
            var o = new SittingOutcome { Agreed = true };
            staffNo = false;
            int low = int.MaxValue;
            for (int i = 0; i < verdicts.Count; i++)
            {
                BoardVerdict v = verdicts[i];
                if (v.Kind == KindPool)
                {
                    staffNo = Roll(seed, talks, sitting, v.Key) >= v.Chance;
                }
                if (!v.Required)
                {
                    continue;
                }
                o.Needed++;
                if (Roll(seed, talks, sitting, v.Key) < v.Chance)
                {
                    o.Votes++;
                }
                else if (v.Chance < low)
                {
                    low = v.Chance;
                    o.Agreed = false;
                    o.Kind = v.Kind;
                    o.Who = v.Who;
                    o.Want = v.Unmet ? v.Against : -1;
                }
            }
            return o;
        }

        /// <summary>The shareholders' vote: true when the public's roll falls under its chance. A listed firm always has a public body of owners; with none the vote passes.</summary>
        public static bool Vote(List<BoardVerdict> verdicts, int seed, int talks, out int chance)
        {
            chance = 1000;
            for (int i = 0; i < verdicts.Count; i++)
            {
                if (verdicts[i].Votes)
                {
                    chance = verdicts[i].Chance;
                    return Roll(seed, talks, 100, verdicts[i].Key) < chance;
                }
            }
            return true;
        }

        // ------------------------------------------------------------------------------------------------- the terms

        /// <summary>The next premium in the cycle of sweeteners: from the least up by a step to the most, then back.</summary>
        public static int NextPremium(int bp)
        {
            int next = bp + HoldingCatalogue.PremiumStepBp;
            return next > HoldingCatalogue.PremiumMostBp ? HoldingCatalogue.PremiumLeastBp : next;
        }

        /// <summary>The next cash part in the cycle: up by a step to the most, then none.</summary>
        public static int NextCash(int bp)
        {
            int next = bp + HoldingCatalogue.CashStepBp;
            return next > HoldingCatalogue.CashMostBp ? 0 : next;
        }

        /// <summary>The fee of a fairness opinion, whole money at a price level.</summary>
        public static long OpinionFee(long valueS, long valueO, int level)
        {
            long share = (Math.Max(0, valueS) + Math.Max(0, valueO)) * HoldingCatalogue.OpinionFeeBp / 10000;
            return Math.Max(PriceRules.At(HoldingCatalogue.OpinionFeeLeast, level), share);
        }

        /// <summary>The integration's total for a merger on these terms: the group's own share of the two worths, less what a hard integration of the staff saves.</summary>
        public static long Integration(long valueS, long valueO, bool trim)
        {
            long total = HoldingRules.IntegrationTotal(valueS, valueO);
            return trim ? total * HoldingCatalogue.TrimIntegrationBp / 10000 : total;
        }

        /// <summary>Why the boards cannot talk about two companies now, from the group's own merger rules and what the wiring read of the firms.</summary>
        public static BoardWhy Eligible(HoldingFile f, int a, int b, int day, bool inSession, int firmsA, int cappedA, int firmsB, int cappedB)
        {
            switch (HoldingRules.MergeCheck(f, a, b, day, false, inSession))
            {
                case MergeWhy.Ok:
                    break;
                case MergeWhy.NoSuch:
                    return BoardWhy.NoSuch;
                case MergeWhy.Same:
                    return BoardWhy.Same;
                case MergeWhy.NotSeated:
                    return BoardWhy.NotSeated;
                case MergeWhy.Strained:
                    return BoardWhy.Strained;
                case MergeWhy.NotPooled:
                    return BoardWhy.NotPooled;
                case MergeWhy.Rest:
                    return BoardWhy.Rest;
                case MergeWhy.TooBig:
                    return BoardWhy.TooBig;
                default:
                    return BoardWhy.InSession;
            }
            if (f.Talks != null)
            {
                return BoardWhy.Talking;
            }
            HoldingEntity ea = f.Entity(a), eb = f.Entity(b);
            if (day < ea.TalksRest || day < eb.TalksRest)
            {
                return BoardWhy.Rest;
            }
            if (firmsA == 0 || firmsB == 0)
            {
                return BoardWhy.NoFirm;
            }
            if (cappedA > 1 || cappedB > 1)
            {
                return BoardWhy.TwoBoards;
            }
            return cappedA + cappedB == 0 ? BoardWhy.Plain : BoardWhy.Ok;
        }

        /// <summary>Whether the plan's two firms, as read, may be put to the boards: the table rules say why not, if not.</summary>
        public static BoardWhy PlanWhy(BoardPlan p) => p == null ? BoardWhy.NoPlan : p.Why;
    }
}
