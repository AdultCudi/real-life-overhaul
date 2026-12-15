using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The rules of the line tenders: when a hall puts one out, which district and size it asks for, what each bidder quotes, how the buyer chooses and what a won line earns and costs the
    /// player's company. Whole numbers and seeded draws only (InternetRules.Draw), so every machine, every reload and every order of play gives the same; a hall's draws are keyed by the hall
    /// and its own tender number, so no other hall's tender moves them. Game-free; checked offline (EconomyCheck, --net-tenders). Nothing per frame: a few integer sums, called when a
    /// morning begins or a page is built.
    /// </summary>
    public static class LineMarketRules
    {
        private static int Draw(int seed, int hall, int id, int purpose, int range) => InternetRules.Draw(seed, hall, id, purpose, range);

        /// <summary>A tender's number: the hall's own count of its tenders put out and the hall, so the same hall's draws never depend on another's.</summary>
        public static int TenderId(int hall, int seq) => Math.Max(0, seq) * LineMarketCatalogue.Halls + Math.Max(0, Math.Min(LineMarketCatalogue.Halls - 1, hall));

        public static int HallOf(int id) => Math.Max(0, id) % LineMarketCatalogue.Halls;

        // ------------------------------------------------------------------------------------------------- the schedule

        /// <summary>The day a hall's first tender opens: ten days after the market began and up to <see cref="LineMarketCatalogue.FirstSpread"/> more.</summary>
        public static int FirstOpen(int seed, int since, int hall)
        {
            return since + LineMarketCatalogue.FirstLeast + Draw(seed, hall, 0, LineMarketCatalogue.FirstPurpose, LineMarketCatalogue.FirstSpread);
        }

        /// <summary>Days a won line runs, from the day it is live: 360 to 720, by the hall's tender.</summary>
        public static int Term(int seed, int hall, int id)
        {
            return LineMarketCatalogue.TermLeast + Draw(seed, hall, id, LineMarketCatalogue.TermPurpose, LineMarketCatalogue.TermSpread);
        }

        /// <summary>The day the hall's next tender opens after a line ends on <paramref name="end"/>: <see cref="LineMarketCatalogue.OpenDays"/> before it, so the renewal is bid for while the
        /// line still runs.</summary>
        public static int NextOpen(int end) => end - LineMarketCatalogue.OpenDays;

        public static int StepWeight(int step) => step >= 0 && step < LineMarketCatalogue.StepWeights.Length ? LineMarketCatalogue.StepWeights[step] : LineMarketCatalogue.MoreStepWeight;

        /// <summary>The step of the line a tender asks for, from 0 to <paramref name="steps"/> - 1, by the weights of the steps.</summary>
        public static int StepFor(int seed, int hall, int id, int steps)
        {
            steps = Math.Max(1, steps);
            int total = 0;
            for (int i = 0; i < steps; i++)
            {
                total += StepWeight(i);
            }
            int r = Draw(seed, hall, id, LineMarketCatalogue.StepPurpose, total);
            for (int i = 0; i < steps; i++)
            {
                r -= StepWeight(i);
                if (r < 0)
                {
                    return i;
                }
            }
            return steps - 1;
        }

        /// <summary>
        /// The district a tender is in: with the company's districts open, a draw of <see cref="LineMarketCatalogue.OwnPull"/> per mille is over those, the rest over the city's whole list
        /// (in the order <see cref="CityDistricts"/> gives it). Null with no district at all.
        /// </summary>
        public static string DistrictFor(int seed, int hall, int id, IList<string> city, IList<string> open)
        {
            if (open != null && open.Count > 0 && Draw(seed, hall, id, LineMarketCatalogue.PullPurpose, 1000) < LineMarketCatalogue.OwnPull)
            {
                return open[Draw(seed, hall, id, LineMarketCatalogue.DistrictPurpose, open.Count)];
            }
            return city != null && city.Count > 0 ? city[Draw(seed, hall, id, LineMarketCatalogue.DistrictPurpose, city.Count)] : null;
        }

        // ------------------------------------------------------------------------------------------------- the quotes

        /// <summary>
        /// The quotes of every provider that can sell a hall this line, frozen as a tender opens: the carriers always, a rival that has fibre in the district on the day and sells the size, never the
        /// rival the hall's own firm is. <paramref name="quarter"/> is the quarter whose wobble they carry.
        /// </summary>
        public static void Quotes(int seed, int since, int day, int quarter, IList<string> city, string district, int step, int hall, List<LineQuote> into)
        {
            into.Clear();
            into.Add(new LineQuote
            {
                Maker = LineMarketCatalogue.Carriers, Share = 1000, Days = LeasedLineRules.InstallDays(step, district), Uptime = LineProviderCatalogue.CarriersUptime
            });
            int own = LineMarketCatalogue.OwnMaker[Math.Max(0, Math.Min(LineMarketCatalogue.Halls - 1, hall))];
            for (int maker = 1; maker <= LineProviderCatalogue.Count; maker++)
            {
                if (maker == own || !LineProviderRules.Carries(maker, step) || !LineProviderRules.Reaches(seed, maker, since, day, city, district))
                {
                    continue;
                }
                into.Add(new LineQuote { Maker = maker, Share = LineProviderRules.Share(seed, maker, quarter), Days = LineProviderRules.Days(maker, step, district),
                    Uptime = LineProviderRules.UptimeOf(maker) });
            }
        }

        /// <summary>The lowest share any rival quoted (the carriers' own is the ceiling of it: they always bid at 1000).</summary>
        public static int Lowest(IList<LineQuote> quotes)
        {
            int lowest = int.MaxValue;
            for (int i = 0; quotes != null && i < quotes.Count; i++)
            {
                lowest = Math.Min(lowest, quotes[i].Share);
            }
            return lowest == int.MaxValue ? 1000 : lowest;
        }

        /// <summary>The company's cost to carry a line a month, per mille of the carriers' list.</summary>
        public static int CostShare => LineMarketCatalogue.CostShare;

        /// <summary>The least share the company quotes: its cost plus its margin (5 percent), per mille of the list.</summary>
        public static int FloorShare => LineMarketCatalogue.CostShare * LineMarketCatalogue.FloorMargin / 1000;

        /// <summary>The company's quote for a stance against the lowest rival's; <paramref name="floored"/> when the stance would have gone under its cost plus its margin and was held
        /// there.</summary>
        public static int CompanyShare(int lowest, int stance, out bool floored)
        {
            int s = Math.Max(0, Math.Min(LineMarketCatalogue.StanceShare.Length - 1, stance));
            long want = (long)Math.Max(1, lowest) * LineMarketCatalogue.StanceShare[s] / 1000;
            int floor = FloorShare;
            floored = want < floor;
            return (int)Math.Max(floor, Math.Min(3000L, want));
        }

        /// <summary>The company's wait for a line, days: its own fibre's step days at the crews' pace, never under <see cref="LineMarketCatalogue.DaysLeast"/>.</summary>
        public static int CompanyDays(int step, int crew)
        {
            int c = Math.Max(0, Math.Min(LineMarketCatalogue.CrewDays.Length - 1, crew));
            return Math.Max(LineMarketCatalogue.DaysLeast, LeasedLineRules.InstallDays(step, null, true) * LineMarketCatalogue.CrewDays[c] / 1000);
        }

        public static int CompanyFeeShare(int crew)
        {
            return LineMarketCatalogue.CrewFee[Math.Max(0, Math.Min(LineMarketCatalogue.CrewFee.Length - 1, crew))];
        }

        // ------------------------------------------------------------------------------------------------- the choice

        /// <summary>
        /// A bidder's weight with the buyer: price squared (880 weighs 1291, 1000 weighs 1000, 1060 weighs 890, 700 weighs 2041), a shorter wait, a better service level, the hall's holder a
        /// tenth better and, for the
        /// company, the district's trust in the network (<paramref name="trust"/> per mille, -1 for a bidder that is not the company).
        /// </summary>
        public static int Weight(int share, int days, int uptime, bool holder, int trust)
        {
            long sq = (long)Math.Max(1, share) * Math.Max(1, share);
            long priceW = (1000000000L + sq / 2) / sq;   // (1000 / share) squared, in thousandths, rounded
            long timeW = 1000L * LineMarketCatalogue.TimeHalf / (LineMarketCatalogue.TimeHalf + Math.Max(0, days));
            long upW = Math.Max(1, 1000 - LineMarketCatalogue.UptimeSlope * Math.Max(0, 1000 - uptime));
            long holderW = holder ? LineMarketCatalogue.HolderWeight : 1000;
            long trustW = trust < 0 ? 1000 : LineMarketCatalogue.TrustFloor + (long)LineMarketCatalogue.TrustSpan * Math.Max(0, Math.Min(1000, trust)) / 1000;
            long w = priceW * timeW / 1000 * upW / 1000 * holderW / 1000 * trustW / 1000;
            return (int)Math.Max(1, Math.Min(1000000, w));
        }

        /// <summary>The weights of every bidder of a tender into <paramref name="into"/> (five places, 0 for one that does not bid): its quotes, and the company's bid if it placed one.</summary>
        public static void Weights(LineTender t, int trust, int[] into)
        {
            for (int i = 0; i < into.Length; i++)
            {
                into[i] = 0;
            }
            for (int i = 0; i < t.Quotes.Count; i++)
            {
                LineQuote q = t.Quotes[i];
                if (q.Maker >= 0 && q.Maker < LineMarketCatalogue.Company)
                {
                    into[q.Maker] = Weight(q.Share, q.Days, q.Uptime, t.Holder == q.Maker, -1);
                }
            }
            if (t.Bid != null)
            {
                into[LineMarketCatalogue.Company] = Weight(t.Bid.Share, t.Bid.Days, t.Bid.Uptime, t.Holder == LineMarketCatalogue.Company, trust);
            }
        }

        /// <summary>The bidder the buyer chooses: a seeded draw over the weights, walked in the bidders' order; -1 when none bid.</summary>
        public static int Choose(int seed, int hall, int id, int[] weights)
        {
            long total = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                total += weights[i];
            }
            if (total <= 0)
            {
                return -1;
            }
            int r = Draw(seed, hall, id, LineMarketCatalogue.ChoicePurpose, (int)Math.Min(int.MaxValue, total));
            for (int i = 0; i < weights.Length; i++)
            {
                r -= weights[i];
                if (r < 0)
                {
                    return i;
                }
            }
            return weights.Length - 1;
        }

        /// <summary>The company's chance of the tender with a bid of its own, per mille (the tender's rivals as frozen, the company at <paramref name="trust"/>).</summary>
        public static int Odds(LineTender t, int share, int days, int uptime, int trust)
        {
            long rivals = 0;
            for (int i = 0; i < t.Quotes.Count; i++)
            {
                LineQuote q = t.Quotes[i];
                rivals += Weight(q.Share, q.Days, q.Uptime, t.Holder == q.Maker, -1);
            }
            long own = Weight(share, days, uptime, t.Holder == LineMarketCatalogue.Company, trust);
            return (int)(own * 1000 / (own + rivals));
        }

        /// <summary>What a tender came to: the bidder chosen, what it quoted and the day its line goes live. A holder that wins again carries on at once; any other waits its quoted days.</summary>
        public static LineResult Resolve(int seed, LineTender t, int trust)
        {
            var w = new int[LineMarketCatalogue.Bidders];
            Weights(t, trust, w);
            int winner = Choose(seed, t.Hall, t.Id, w);
            var r = new LineResult { Winner = winner };
            if (winner == LineMarketCatalogue.Company && t.Bid != null)
            {
                r.Share = t.Bid.Share;
                r.Days = t.Bid.Days;
            }
            else
            {
                for (int i = 0; winner >= 0 && i < t.Quotes.Count; i++)
                {
                    if (t.Quotes[i].Maker == winner)
                    {
                        r.Share = t.Quotes[i].Share;
                        r.Days = t.Quotes[i].Days;
                    }
                }
            }
            r.Live = winner >= 0 && winner == t.Holder ? t.CloseDay : t.CloseDay + r.Days;
            return r;
        }

        // ------------------------------------------------------------------------------------------------- a hall's tenders, one after another

        /// <summary>
        /// A hall's next tender, put out on <paramref name="openDay"/>: its district and size by the hall's own draws, the quotes of everyone who can sell the line frozen as they stand, the hall's
        /// holder noted for a renewal. The hall now waits on it. Null (and the hall asks again in a fortnight) when there is no district to ask for. <paramref name="onOwnNetwork"/> draws the
        /// district among the company's own (the test entry's).
        /// </summary>
        public static LineTender NewTender(int seed, int since, int quarter, int hall, LineHall h, int openDay, IList<string> city, IList<string> open, bool onOwnNetwork)
        {
            int id = TenderId(hall, h.Seq);
            string district = onOwnNetwork
                ? (open != null && open.Count > 0 ? open[Draw(seed, hall, id, LineMarketCatalogue.DistrictPurpose, open.Count)] : null)
                : DistrictFor(seed, hall, id, city, open);
            if (district == null)
            {
                h.NextOpen = openDay + LineMarketCatalogue.OpenDays;
                return null;
            }
            var t = new LineTender
            {
                Id = id, Hall = hall, District = district, Step = StepFor(seed, hall, id, LeasedLineCatalogue.Steps), OpenDay = openDay, CloseDay = openDay + LineMarketCatalogue.OpenDays,
                Holder = openDay < h.HolderUntil ? h.Holder : -1
            };
            Quotes(seed, since, openDay, quarter, city, district, t.Step, hall, t.Quotes);
            h.Seq++;
            h.OpenId = id;
            h.NextOpen = 0;
            return t;
        }

        /// <summary>
        /// A tender whose time is up: the buyer chooses by the draw and the result is kept; the hall is given its holder, until when and the day its next tender opens (a fortnight before the line
        /// ends). The holder that wins again carries on where its line ends. <paramref name="term"/> is the days the line runs, 0 when nobody bid.
        /// </summary>
        public static LineResult Close(int seed, LineTender t, LineHall h, int trust, int today, out int term)
        {
            LineResult r = Resolve(seed, t, trust);
            if (r.Winner >= 0 && r.Winner == t.Holder)
            {
                r.Live = Math.Max(r.Live, h.HolderUntil);
            }
            t.Result = r;
            h.OpenId = -1;
            term = r.Winner >= 0 ? Term(seed, t.Hall, t.Id) : 0;
            if (r.Winner >= 0)
            {
                h.Holder = r.Winner;
                h.HolderUntil = r.Live + term;
                h.NextOpen = NextOpen(h.HolderUntil);
            }
            else
            {
                h.NextOpen = today + LineMarketCatalogue.FirstLeast;
            }
            return r;
        }

        // ------------------------------------------------------------------------------------------------- the money

        /// <summary>A line's price a month, cents at the level (the carriers' list at the step, at a share of it).</summary>
        public static int MonthCents(int step, int share, int level) => LeasedLineRules.MonthCents(step, level, false, Math.Max(1, share));

        /// <summary>What a line takes, or costs the company to carry, a day, money: its month over the billing days, as a plan's days are added to a month.</summary>
        public static int DayMoney(int step, int share, int level, int billingDays)
        {
            long perDay = ((long)MonthCents(step, share, level) + Math.Max(1, billingDays) / 2) / Math.Max(1, billingDays);
            return (int)Math.Min(int.MaxValue / 4, (perDay + 50) / 100);
        }

        /// <summary>The installation fee the buyer pays the company at go-live, money: the company's usual fee at the step, at the crews' share of it.</summary>
        public static int FeeMoney(int step, int level, int feeShare)
        {
            long cents = (long)LeasedLineRules.InstallCents(step, null, level, true) * Math.Max(0, feeShare) / 1000;
            return (int)Math.Min(int.MaxValue / 4, (cents + 50) / 100);
        }

        /// <summary>What the installation costs the company, money, paid at go-live.</summary>
        public static int InstallCostMoney(int step, int level)
        {
            long cents = (long)LeasedLineRules.InstallCentsAt(step, LeasedLineCatalogue.Fibre, level) * LineMarketCatalogue.InstallCostShare / 1000;
            return (int)Math.Min(int.MaxValue / 4, (cents + 50) / 100);
        }

        /// <summary>True when a held line (ended or not, ending on its day) belongs after another in the Lines tab: ended ones after live ones, live by end day, ended newest first.</summary>
        public static bool HeldAfter(bool aEnded, int aEnd, bool bEnded, int bEnd) => aEnded != bEnded ? aEnded : aEnded ? aEnd < bEnd : aEnd > bEnd;

        /// <summary>True if a line bills on a day: live, not past its end.</summary>
        public static bool Bills(LineHeld l, int day) => l != null && !l.Ended && day >= l.LiveDay && day < l.EndDay;

        /// <summary>The minutes a bid takes at the desk: the base and the two choices'.</summary>
        public static int Minutes(int stance, int crew)
        {
            return LineMarketCatalogue.BaseMinutes + LineMarketCatalogue.StanceMinutes[Math.Max(0, Math.Min(2, stance))] + LineMarketCatalogue.CrewMinutes[Math.Max(0, Math.Min(2, crew))];
        }
    }
}
