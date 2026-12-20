using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A part of a game that today's team will leave far short of its share when the game is finished.</summary>
    public struct PartBehind
    {
        public int Part;
        public int Built;                 // thousandths of the part's share of the game built so far
        public int Ends;                  // thousandths of its share it will hold when the game's work is done, with the team as it is
        public int Feeder;                // the Feed whose points go into it the most
        public int More;                  // people of that kind to add so that it ends at the mark; 0 when no number of them would (too little of the game is left)
    }

    /// <summary>
    /// The early warning a game's page gives when a part is being left behind (a player, 19 Dec 2026: "their progress was only around 10%, while everything else was essentially at
    /// 100%"). No rule was at fault there: a game is finished when its work is done, whichever parts the points went into, and art is fed by designers alone
    /// (<see cref="StudioFeeds"/>), so a studio of engineers finishes with its art barely begun, and nothing said so while there was time to hire. This reads the game's own sums
    /// forward: what each craft's points put into each part a day (<see cref="StudioRules.Build"/>, the polish phase's half to polish and the testers' points in it), over the work
    /// left before and in the polish phase, gives what every part will hold at the end. A part that ends under <see cref="Mark"/> of its share is named from the first day, with the
    /// roles that feed it and how many more would bring it to the mark. A part's share is of the game's work as it stands (a lean scope or a cut lowers every part alike, which is
    /// the scope's doing and not the team's). Bugs to fix are left out, so the figures are a little kind to tech and content. Game-free; it reads and changes nothing.
    /// COST: a few hundred sums when a game's page is written, never per frame.
    /// </summary>
    public static class StudioBehind
    {
        /// <summary>A part is named when it will end under this share of its own, thousandths: the most even team ends its least part above it, so that team is never warned.</summary>
        public const int Mark = 700;

        /// <summary>The most people of one kind a warning names: past it the line says no number would do.</summary>
        public const int MostMore = 2000;

        /// <summary>
        /// The parts of a game that today's team leaves behind, in the order of the parts, into <paramref name="into"/> (the parts' count at most). <paramref name="crew"/> is the
        /// studio's points a day by craft and <paramref name="people"/> its people by <see cref="Feed"/>; <paramref name="points"/> the points a day that go into this game (its share
        /// of the studio's time, the pace and any boost in them). A part nobody at the studio feeds is left to the lines that say so (<see cref="StudioFeeds.Gaps"/>).
        /// <paramref name="partner"/> is the game's partner: its points join the studio's in the mix its people bring, as the day's build takes them (<see cref="PartnerRules.Crew"/>).
        /// </summary>
        public static int Find(GameDev g, in Crew crew, int[] people, long points, PartBehind[] into, in PartnerHand partner = default)
        {
            if (g == null || !g.Building || g.Work <= 0 || points <= 0 || into == null)
            {
                return 0;
            }
            var own = new long[(int)Feed.Count];
            if (!ByKind(crew, points, own) || own[(int)Feed.Engineering] + own[(int)Feed.Design] + own[(int)Feed.Product] <= 0)
            {
                return 0;   // testers alone build nothing before the polish phase: the page says nobody builds it
            }
            var day = new long[(int)Feed.Count];
            With(own, partner, day);
            int n = 0;
            for (int p = 0; p < (int)Part.Count && n < into.Length; p++)
            {
                long share = g.Work * StudioCatalogue.PartNeed[p] / 1000;
                if (share <= 0 || Feeding(own, p) <= 0)
                {
                    continue;
                }
                int ends = Ends(g, day, p, share);
                if (ends >= Mark)
                {
                    continue;
                }
                int feeder = Feeder(p);
                into[n++] = new PartBehind
                {
                    Part = p, Built = (int)Math.Min(9999L, g.PartDone[p] * 1000 / share), Ends = ends, Feeder = feeder, More = More(g, own, p, share, feeder, Each(own, people, feeder), partner)
                };
            }
            return n;
        }

        // The game's points a day by kind of work: the crew's own shares of the points that reach the game. False with no crew.
        private static bool ByKind(in Crew c, long points, long[] day)
        {
            long e = Math.Max(0, c.Engineering), d = Math.Max(0, c.Design), r = Math.Max(0, c.Product), t = Math.Max(0, c.Testing), all = e + d + r + t;
            if (all <= 0)
            {
                return false;
            }
            day[(int)Feed.Engineering] = points * e / all;
            day[(int)Feed.Design] = points * d / all;
            day[(int)Feed.Product] = points * r / all;
            day[(int)Feed.Testing] = points * t / all;
            return true;
        }

        // The studio's day with its partner's points beside it, by kind of work (PartnerRules.Crew's mix).
        private static void With(long[] own, in PartnerHand partner, long[] into)
        {
            Array.Copy(own, into, own.Length);
            long more = partner.Beside(own[(int)Feed.Engineering] + own[(int)Feed.Design] + own[(int)Feed.Product] + own[(int)Feed.Testing]);
            long engineers = more * PartnerCatalogue.CrewEngineering / 1000, designers = more * PartnerCatalogue.CrewDesign / 1000;
            into[(int)Feed.Engineering] += engineers;
            into[(int)Feed.Design] += designers;
            into[(int)Feed.Testing] += more - engineers - designers;
        }

        // The points a day the team puts into a part before the polish phase (testers build nothing then).
        private static long Feeding(long[] day, int part)
        {
            long a = 0;
            for (int f = (int)Feed.Engineering; f <= (int)Feed.Product; f++)
            {
                a += day[f] * StudioFeeds.Share((Feed)f, part) / 1000;
            }
            return part == (int)Part.Polish ? a + day[(int)Feed.Testing] : a;
        }

        /// <summary>
        /// The thousandths of its share a part holds when the game's work is done, with so many points a day by kind of work: what it holds, what the work left before the polish
        /// phase puts into it, and what the polish phase does (half of every other part's points go to polish then, with the testers').
        /// </summary>
        public static int Ends(GameDev g, long[] day, int part, long share)
        {
            long build = day[(int)Feed.Engineering] + day[(int)Feed.Design] + day[(int)Feed.Product], test = day[(int)Feed.Testing];
            long left = Math.Max(0L, g.Work - g.Done);
            long before = g.Phase >= (int)GamePhase.Polish ? 0 : Math.Min(left, Math.Max(0L, g.Work * (StudioCatalogue.PhaseShare[0] + StudioCatalogue.PhaseShare[1]) / 1000 - g.Done));
            long polishing = left - before;
            long own = 0;
            for (int f = (int)Feed.Engineering; f <= (int)Feed.Product; f++)
            {
                own += day[f] * StudioFeeds.Share((Feed)f, part) / 1000;
            }
            // in the polish phase a part keeps what the phase leaves of its points, and polish takes the rest of everybody's with the testers'
            long inPolish = part == (int)Part.Polish ? own + (build - own) * StudioCatalogue.PolishPhaseShare / 1000 + test : own - own * StudioCatalogue.PolishPhaseShare / 1000;
            long held = g.PartDone[part] + (build > 0 ? before * own / build : 0) + (build + test > 0 ? polishing * inPolish / (build + test) : 0);
            return (int)Math.Min(9999L, held * 1000 / Math.Max(1L, share));
        }

        // What one more person of a kind brings the game a day: the kind's own average, else the whole team's, else a middle-level person's day.
        private static long Each(long[] day, int[] people, int feeder)
        {
            int have = people != null && feeder < people.Length ? Math.Max(0, people[feeder]) : 0;
            if (have > 0 && day[feeder] > 0)
            {
                return Math.Max(1L, day[feeder] / have);
            }
            long all = 0;
            int heads = 0;
            for (int f = (int)Feed.Engineering; f <= (int)Feed.Testing; f++)
            {
                all += day[f];
                heads += people != null && f < people.Length ? Math.Max(0, people[f]) : 0;
            }
            return heads > 0 && all > 0 ? Math.Max(1L, all / heads) : FirmsCatalogue.PointsPerDay;
        }

        // The fewest people of the feeding kind whose points bring the part to the mark by the end: more of them fill it faster and end the game sooner, so it is found by halving. A partner's
        // points go by the studio's own, so they are worked out again for each number tried.
        private static int More(GameDev g, long[] own, int part, long share, int feeder, long each, in PartnerHand partner)
        {
            var with = new long[(int)Feed.Count];
            if (EndsWith(g, own, feeder, each * MostMore, partner, with, part, share) < Mark)
            {
                return 0;
            }
            int lo = 1, hi = MostMore;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (EndsWith(g, own, feeder, each * mid, partner, with, part, share) >= Mark)
                {
                    hi = mid;
                }
                else
                {
                    lo = mid + 1;
                }
            }
            return lo;
        }

        // Where a part ends with so many more of the studio's points of one kind.
        private static int EndsWith(GameDev g, long[] own, int kind, long more, in PartnerHand partner, long[] with, int part, long share)
        {
            own[kind] += more;
            With(own, partner, with);
            own[kind] -= more;
            return Ends(g, with, part, share);
        }

        /// <summary>The kind of work whose points go into a part the most: the one a studio takes on to fill it.</summary>
        public static int Feeder(int part)
        {
            int best = 0, bestShare = 0;
            for (int f = (int)Feed.Engineering; f <= (int)Feed.Testing; f++)
            {
                int share = StudioFeeds.Share((Feed)f, part);
                if (share > bestShare)
                {
                    best = f;
                    bestShare = share;
                }
            }
            return best;
        }
    }
}
