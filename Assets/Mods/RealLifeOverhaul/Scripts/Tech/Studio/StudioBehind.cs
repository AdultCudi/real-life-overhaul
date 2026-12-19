using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A part of a game that is being built slower than the game as a whole.</summary>
    public struct PartBehind
    {
        public int Part;
        public int Built, Expected;       // thousandths of the part's plan built so far, and what a game built evenly would have built of it by now
        public int Feeder;                // the Feed that builds the most of it among those the studio has (or all the kinds there are, when it has none)
        public int More;                  // people of that kind to add to catch up by the game's end at the pace now; 0 when it cannot be said
    }

    /// <summary>
    /// The early warning a game's page gives when a part falls behind (a player, 19 Dec 2026: art stood at a tenth while everything else was done, and nothing said why). A game is
    /// finished when its work is done, and every point a team builds counts, so a team of engineers finishes the game with its art barely begun: the part is fed by designers only
    /// (<see cref="StudioFeeds"/>). Game-free; it reads what the game has built and the people the studio has, and changes nothing.
    /// </summary>
    public static class StudioBehind
    {
        /// <summary>Thousandths of a game's work that must be built before a part can be judged: before it the day's few points say nothing.</summary>
        public const int Judge = 80;

        /// <summary>A part is behind when it is built under this share of what an even build would have.</summary>
        public const int Slack = 700;

        /// <summary>
        /// The parts of a game that are behind, in the order of the parts, into <paramref name="into"/> (the parts' count at most): each against the whole game's progress on the plan. Polish
        /// is only judged once its phase has begun (nobody builds it before). <paramref name="people"/> is how many of each <see cref="Feed"/> the studio has and
        /// <paramref name="points"/> its points a day on this game, which gives how many more of a kind would catch the part up before the game's end.
        /// </summary>
        public static int Find(GameDev g, int[] people, long points, PartBehind[] into)
        {
            int n = 0;
            if (g == null || !g.Building || g.Plan <= 0 || g.Work <= 0 || g.Done * 1000 / g.Work < Judge)
            {
                return 0;
            }
            long expected = Math.Min(1000L, g.Done * 1000 / g.Plan);
            long days = StudioRules.DaysLeft(Math.Max(0L, g.Work - g.Done), points);
            int builders = 0;
            for (int f = (int)Feed.Engineering; f <= (int)Feed.Testing; f++)
            {
                builders += Math.Max(0, people[f]);
            }
            long each = builders > 0 ? Math.Max(1L, points / builders) : FirmsCatalogue.PointsPerDay;
            for (int p = 0; p < (int)Part.Count && n < into.Length; p++)
            {
                if (p == (int)Part.Polish && g.Phase < (int)GamePhase.Polish)
                {
                    continue;
                }
                long need = g.Plan * StudioCatalogue.PartNeed[p] / 1000;
                if (need <= 0)
                {
                    continue;
                }
                long built = Math.Min(1000L, g.PartDone[p] * 1000 / need);
                if (built >= 1000 || built >= expected * Slack / 1000)
                {
                    continue;
                }
                int feeder = Feeder(p, people);
                int more = 0;
                if (days > 0 && feeder > 0)
                {
                    long perDay = Math.Max(0L, need - g.PartDone[p]) / days;
                    long now = 0;
                    for (int f = (int)Feed.Engineering; f <= (int)Feed.Testing; f++)
                    {
                        now += Math.Max(0, people[f]) * each * StudioFeeds.Share((Feed)f, p) / 1000;
                    }
                    long one = Math.Max(1L, each * StudioFeeds.Share((Feed)feeder, p) / 1000);
                    more = (int)Math.Min(999L, Math.Max(0L, (perDay - now + one - 1) / one));
                }
                into[n++] = new PartBehind { Part = p, Built = (int)built, Expected = (int)expected, Feeder = feeder, More = more };
            }
            return n;
        }

        /// <summary>The kind of work that builds the most of a part (the studio's own people count first: a kind it has none of is named only where nobody it has builds the part).</summary>
        public static int Feeder(int part, int[] people)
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
