using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The rules of the rival line providers: who has fibre where and when, what each quotes for a line (price, fee, wait, service level), all from the save's seed and the
    /// day, so a reload changes nothing and nothing is saved but the day the rivals began (<see cref="UtilitiesState.LineSince"/>). A rival lays its fibre district by district
    /// by the same rule the player's company digs by: it takes time, one at a time. Game-free; checked offline (EconomyCheck, --net-providers). Nothing per frame: a handful of
    /// integer sums, called when a page is built or a morning begins.
    /// </summary>
    public static class LineProviderRules
    {
        /// <summary>The maker (1 to 3) a picker's provider index stands for; 0 for the carriers, the company's own line and any other.</summary>
        public static int Maker(int provider)
        {
            int maker = provider - InternetCatalogue.ChallengerFirst + 1;
            return maker >= 1 && maker <= LineProviderCatalogue.Count ? maker : 0;
        }

        /// <summary>The picker's index of a maker (1 to 3).</summary>
        public static int Index(int maker) => InternetCatalogue.ChallengerFirst + Math.Max(1, Math.Min(LineProviderCatalogue.Count, maker)) - 1;

        public static bool IsChallenger(int provider) => Maker(provider) > 0;

        /// <summary>A fixed hash of a district's id (FNV-1a), never string.GetHashCode, which differs between runs and machines.</summary>
        public static int Stable(string id)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; id != null && i < id.Length; i++)
                {
                    h = (h ^ id[i]) * 16777619u;
                }
                return (int)(h & 0x7fffffff);
            }
        }

        // ------------------------------------------------------------------------------------------------- the quote

        /// <summary>A quarter's wobble on a provider's share, thousandths: -40 to +40.</summary>
        public static int Wobble(int seed, int maker, int quarter)
        {
            return InternetRules.Draw(seed, quarter, Index(maker), LineProviderCatalogue.WobblePurpose, 2 * LineProviderCatalogue.Swing + 1) - LineProviderCatalogue.Swing;
        }

        /// <summary>The provider's quote in a quarter, thousandths of the carriers' list: its share with the quarter's wobble, kept between the least and the most.</summary>
        public static int Share(int seed, int maker, int quarter)
        {
            int m = Math.Max(1, Math.Min(LineProviderCatalogue.Count, maker)) - 1;
            long share = ((long)LineProviderCatalogue.PriceShare[m] * (1000 + Wobble(seed, maker, quarter)) + 500) / 1000;
            return (int)Math.Max(LineProviderCatalogue.ShareLeast, Math.Min(LineProviderCatalogue.ShareMost, share));
        }

        /// <summary>The quarter a game month belongs to (months turned since the internet began).</summary>
        public static int Quarter(int month) => Math.Max(0, month) / LineProviderCatalogue.QuarterMonths;

        /// <summary>True if a share holds the floor and the ceiling a quote keeps.</summary>
        public static bool WithinFloor(int share) => share >= LineProviderCatalogue.ShareLeast && share <= LineProviderCatalogue.ShareMost;

        /// <summary>True if the provider sells a line of this step: the step's speed is within its largest line.</summary>
        public static bool Carries(int maker, int step)
        {
            int m = Math.Max(1, Math.Min(LineProviderCatalogue.Count, maker)) - 1;
            return LeasedLineCatalogue.Mbps[LeasedLineRules.Step(step)] <= LineProviderCatalogue.LargestMbps[m];
        }

        /// <summary>How many of the carriers' steps the provider sells (the first ones: the steps rise in speed).</summary>
        public static int Steps(int maker)
        {
            int n = 0;
            while (n < LeasedLineCatalogue.Steps && Carries(maker, n))
            {
                n++;
            }
            return n;
        }

        /// <summary>The installation fee, cents at today's prices: the carriers' fee at the class the provider lays by, at its share.</summary>
        public static int Fee(int maker, int step, string district, int level)
        {
            int m = Math.Max(1, Math.Min(LineProviderCatalogue.Count, maker)) - 1;
            int cls = LineProviderCatalogue.DistrictClass[m] ? LeasedLineRules.Class(district) : LeasedLineCatalogue.Fibre;
            long fee = (long)LeasedLineRules.InstallCentsAt(step, cls, level) * LineProviderCatalogue.FeeShare[m] / 1000;
            return (int)Math.Min(fee, int.MaxValue / 4);
        }

        /// <summary>The wait from the order to the line being live, days, never under <see cref="LineProviderCatalogue.DaysLeast"/>.</summary>
        public static int Days(int maker, int step, string district)
        {
            int m = Math.Max(1, Math.Min(LineProviderCatalogue.Count, maker)) - 1;
            int days = LeasedLineCatalogue.InstallDays[LeasedLineRules.Step(step)] + LineProviderCatalogue.DaysOffset[m]
                       + (LineProviderCatalogue.DistrictClass[m] ? LeasedLineCatalogue.ExtraDays[LeasedLineRules.Class(district)] : 0);
            return Math.Max(LineProviderCatalogue.DaysLeast, days);
        }

        /// <summary>A provider's service level, per mille: 0 for a maker of none.</summary>
        public static int UptimeOf(int maker)
        {
            return maker >= 1 && maker <= LineProviderCatalogue.Count ? LineProviderCatalogue.Uptime[maker - 1] : 0;
        }

        /// <summary>The service level of a picker's line provider, per mille: the carriers', a rival's, or the company's own (an outage day costs it about a fifth of a day).</summary>
        public static int UptimeAt(int provider, int companyOutagePerMille)
        {
            if (provider == InternetCatalogue.OwnLineIndex)
            {
                return Math.Max(0, Math.Min(1000, 1000 - Math.Max(0, companyOutagePerMille) / 5));
            }
            int maker = Maker(provider);
            return maker > 0 ? UptimeOf(maker) : LineProviderCatalogue.CarriersUptime;
        }

        // ------------------------------------------------------------------------------------------------- reach

        /// <summary>
        /// How many districts the provider has fibre in on a day, of <paramref name="total"/> in the city: the ones it began with, one more each <see cref="LineProviderCatalogue.DigEvery"/>
        /// days since <paramref name="since"/> (the save's first day of the feature), never more than the city has; every district for the provider that is everywhere. Never falls
        /// as the days pass.
        /// </summary>
        public static int Count(int maker, int since, int day, int total)
        {
            if (total <= 0 || maker < 1 || maker > LineProviderCatalogue.Count)
            {
                return 0;
            }
            int m = maker - 1;
            if (LineProviderCatalogue.Everywhere[m])
            {
                return total;
            }
            long laid = LineProviderCatalogue.StartDistricts[m] + (long)Math.Max(0, day - since) / LineProviderCatalogue.DigEvery[m];
            return (int)Math.Min(total, laid);
        }

        private static int Key(int seed, int maker, string id)
        {
            return InternetRules.Draw(seed, 0, Index(maker), Stable(id), 1 << 20);
        }

        /// <summary>
        /// A district's place in the provider's order of laying fibre, from 0, or -1 if the city does not list it. The seven districts the mod knows go first, each provider in an order
        /// of its own drawn from the seed; any other (the mod's two, one a free update adds) follow in the order the city lists them, so a district added later never moves one
        /// already reached.
        /// </summary>
        public static int Rank(int seed, int maker, IList<string> districts, string district)
        {
            int at = IndexOf(districts, district);
            if (at < 0)
            {
                return -1;
            }
            bool known = CityDistricts.Known(district);
            int mine = known ? Key(seed, maker, district) : 0, rank = 0;
            for (int i = 0; i < districts.Count; i++)
            {
                if (i == at || IndexOf(districts, districts[i]) != i)
                {
                    continue;   // a district listed twice counts once
                }
                bool other = CityDistricts.Known(districts[i]);
                if (known)
                {
                    int key = other ? Key(seed, maker, districts[i]) : 0;
                    rank += other && (key < mine || key == mine && i < at) ? 1 : 0;
                }
                else
                {
                    rank += other || i < at ? 1 : 0;
                }
            }
            return rank;
        }

        private static int IndexOf(IList<string> districts, string id)
        {
            for (int i = 0; districts != null && id != null && i < districts.Count; i++)
            {
                if (string.Equals(districts[i], id, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>True if the provider has fibre in the district on a day: its rank is within the districts it has laid, or (for the provider that is everywhere) the district is any at all.</summary>
        public static bool Reaches(int seed, int maker, int since, int day, IList<string> districts, string district)
        {
            if (maker < 1 || maker > LineProviderCatalogue.Count || districts == null || districts.Count == 0 || string.IsNullOrEmpty(district))
            {
                return false;
            }
            if (LineProviderCatalogue.Everywhere[maker - 1])
            {
                return true;   // it quotes the carriers' dig where nothing runs, in a district a free update adds too
            }
            int rank = Rank(seed, maker, districts, district);
            return rank >= 0 && rank < Count(maker, since, day, districts.Count);
        }

        /// <summary>The district the provider laid last, when it has <paramref name="count"/> districts: the one of rank count - 1; null for none.</summary>
        public static string Latest(int seed, int maker, IList<string> districts, int count)
        {
            for (int i = 0; districts != null && count > 0 && i < districts.Count; i++)
            {
                if (Rank(seed, maker, districts, districts[i]) == count - 1)
                {
                    return districts[i];
                }
            }
            return null;
        }
    }
}
