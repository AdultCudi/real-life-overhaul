using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>A firm sold with others, as what belongs to one firm alone needs it: the promise not to open another like it, and its part of the price.</summary>
    public struct SoldFirm
    {
        public string Type, District, Name;
        public int Worth;                // its own value before the sale; in what <see cref="SaleRules.Promises"/> gives back, its part of the price
    }

    /// <summary>
    /// Firms sold together. A tech firm whose cap table holds others since a merger of their boards (Tech/Venture) goes with all of them, for one price: each is valued by its own books and the
    /// lines are added up here, and the price is shared over them again only where something belongs to one firm alone. Worked out on a click, when a page is written and once a day for a
    /// business on the market, never per frame.
    /// </summary>
    public static partial class SaleRules
    {
        /// <summary>
        /// The worth of firms sold together, line by line. Every sum of money is theirs added up; the percentages and points, which only explain the goodwill, are the mean of theirs, each
        /// firm counted by its recent profit.
        /// </summary>
        public static SaleBreakdown Together(IReadOnlyList<SaleBreakdown> firms)
        {
            if (firms.Count == 0)
            {
                return default(SaleBreakdown);
            }
            SaleBreakdown all = firms[0];
            if (firms.Count == 1)
            {
                return all;
            }
            long based = 0, goodwill = 0, fixtures = 0, investors = 0, loans = 0, deposit = 0;
            for (int i = 0; i < firms.Count; i++)
            {
                SaleBreakdown f = firms[i];
                based += f.Base;
                goodwill += f.Goodwill;
                fixtures += f.Fixtures;
                investors += f.Investors;
                loans += f.Loans;
                deposit += f.Deposit;
            }
            if (based > 0)
            {
                all.TypePct = Mean(firms, based, f => f.TypePct);
                all.DistrictPct = Mean(firms, based, f => f.DistrictPct);
                all.ClimatePct = Mean(firms, based, f => f.ClimatePct);
                all.HistoryPct = Mean(firms, based, f => f.HistoryPct);
                all.QualityPct = Mean(firms, based, f => f.QualityPct);
                all.InteriorPts = Mean(firms, based, f => f.InteriorPts);
                all.RatingPts = Mean(firms, based, f => f.RatingPts);
                all.SkillPts = Mean(firms, based, f => f.SkillPts);
            }
            all.Base = Whole(based);
            all.Goodwill = Whole(goodwill);
            all.Fixtures = Whole(fixtures);
            all.Value = Whole(goodwill + fixtures);
            all.Investors = Whole(investors);
            all.Loans = Whole(loans);
            all.Net = all.Value - all.Investors - all.Loans;
            all.Deposit = Whole(deposit);
            return all;
        }

        private static int Whole(long sum) => (int)Math.Min(int.MaxValue / 4, Math.Max(0L, sum));

        private static int Mean(IReadOnlyList<SaleBreakdown> firms, long based, Func<SaleBreakdown, int> line)
        {
            double sum = 0;
            for (int i = 0; i < firms.Count; i++)
            {
                sum += (double)firms[i].Base * line(firms[i]);
            }
            return (int)Math.Round(sum / based);
        }

        /// <summary>
        /// The one lift that stands for the books of firms sold together, thousandths over the truth as each firm's is: it makes the same part of the whole price as their own lifts make of their
        /// own worths, so a buyer looks as closely and as much goes on the schemes' trail as if each were sold alone. 0 when no firm's books are dressed.
        /// </summary>
        public static int Lift(IReadOnlyList<int> worths, IReadOnlyList<int> lifts)
        {
            double worth = 0, made = 0;
            for (int i = 0; i < worths.Count; i++)
            {
                double own = Math.Max(0, worths[i]);
                int lift = Math.Max(0, lifts[i]);
                worth += own;
                made += own * lift / (1000 + lift);
            }
            return made > 0 ? Math.Max(1, (int)Math.Round(1000 * made / (worth - made))) : 0;
        }

        /// <summary>A price shared over the firms sold for it, each by its worth: whole money, and the parts add up to the price. It is the first one's when none of them is worth anything.</summary>
        public static int[] Split(int price, IReadOnlyList<int> worths)
        {
            var parts = new int[worths.Count];
            decimal total = 0, seen = 0;
            for (int i = 0; i < worths.Count; i++)
            {
                total += Math.Max(0, worths[i]);
            }
            int given = 0;
            for (int i = 0; i < worths.Count; i++)
            {
                seen += Math.Max(0, worths[i]);
                int upTo = total > 0 ? (int)(price * seen / total) : price;
                parts[i] = upTo - given;
                given = upTo;
            }
            return parts;
        }

        /// <summary>
        /// The promises the sale of these firms makes, one for each kind and district among them: a later firm of the same kind and district adds its part of the price to the first one's, so a
        /// promise that is broken costs its share of the price once. <see cref="SoldFirm.Worth"/> of what comes back is that part of the price.
        /// </summary>
        public static List<SoldFirm> Promises(int price, IReadOnlyList<SoldFirm> firms)
        {
            var worths = new int[firms.Count];
            for (int i = 0; i < firms.Count; i++)
            {
                worths[i] = firms[i].Worth;
            }
            int[] parts = Split(price, worths);
            var promises = new List<SoldFirm>(firms.Count);
            for (int i = 0; i < firms.Count; i++)
            {
                SoldFirm f = firms[i];
                int at = promises.FindIndex(p => string.Equals(p.Type, f.Type, StringComparison.Ordinal) && string.Equals(p.District, f.District, StringComparison.Ordinal));
                f.Worth = parts[i] + (at >= 0 ? promises[at].Worth : 0);
                if (at >= 0)
                {
                    f.Name = promises[at].Name;
                    promises[at] = f;
                }
                else
                {
                    promises.Add(f);
                }
            }
            return promises;
        }

        /// <summary>The firms a price is made for, as one number kept with the listing: 0 for a business alone, else the same for the same places in any order and another once one joined, left or
        /// moved.</summary>
        public static int Firms(IReadOnlyList<string> places)
        {
            if (places.Count < 2)
            {
                return 0;
            }
            uint sum = 0;
            for (int i = 0; i < places.Count; i++)
            {
                sum = unchecked(sum + (uint)ServicesCatalogue.Number(places[i]) * 2654435761u);
            }
            return 1 + (int)(sum >> 2);
        }

        /// <summary>
        /// A listing whose firms are others than its price was made for: the offers for it were made for those, so they are taken off and put in <paramref name="gone"/>, and the listing is marked
        /// with the firms of today, to be priced anew. False, with nothing changed, while they are the same.
        /// </summary>
        public static bool OtherFirms(ServicesState s, SaleListing l, int firms, List<SaleOffer> gone)
        {
            gone.Clear();
            if (l.Firms == firms)
            {
                return false;
            }
            l.Firms = firms;
            for (int i = s.SaleOffers.Count - 1; i >= 0; i--)
            {
                if (string.Equals(s.SaleOffers[i].Place, l.Place, StringComparison.Ordinal))
                {
                    gone.Insert(0, s.SaleOffers[i]);
                    s.SaleOffers.RemoveAt(i);
                }
            }
            return true;
        }
    }
}
