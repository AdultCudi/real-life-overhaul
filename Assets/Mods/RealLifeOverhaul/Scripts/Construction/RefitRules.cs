using System;

namespace RealLifeOverhaul.Construction
{
    /// <summary>A contractor's quote for a refit: who, at what price and in how many working days.</summary>
    public struct RefitQuote
    {
        public int Rival;      // the city's contractor (BuildCatalogue.RivalKeys)
        public long Price;
        public int Days;
        public int Hours;
    }

    /// <summary>
    /// A refit of a business's interior: the working hours by floor area, the grade of the new fittings from the work's quality
    /// and the company's speciality, and a contractor's quote when the player's company does not do it: the city's eight
    /// builders bid on it as on a tender of the programme's refits, the best score wins, drawn from the save's seed and the day,
    /// so the same day gives the same quote. Game-free.
    /// </summary>
    public static class RefitRules
    {
        public const int Works = 2;   // the programme's refit works (Civic's SiteKind.Refit): their rate, loads, crews and plant

        /// <summary>The working hours a refit of so many square metres takes at the usual pace.</summary>
        public static int Hours(int sqm)
        {
            return BuildCatalogue.Clamp(BuildCatalogue.RefitHoursBase + Math.Max(0, sqm) / BuildCatalogue.RefitSqmPerHour, BuildCatalogue.RefitHoursLeast, BuildCatalogue.RefitHoursMost);
        }

        /// <summary>The new fittings' grade (0 plain, 1 good, 2 fine) from the work's quality; a renovation company's a grade better.</summary>
        public static int Grade(int quality, bool special)
        {
            int grade = 0;
            for (int g = BuildCatalogue.RefitGradeFrom.Length - 1; g >= 0; g--)
            {
                if (quality >= BuildCatalogue.RefitGradeFrom[g])
                {
                    grade = g;
                    break;
                }
            }
            return BuildCatalogue.Clamp(grade + (special ? 1 : 0), 0, BuildCatalogue.RefitGradeFrom.Length - 1);
        }

        /// <summary>What the city pays for a refit's hours, and a contractor's works are valued at: the programme's refit rate.</summary>
        public static long Value(int hours, int prices)
        {
            return TenderRules.WorksValue(Works, hours, prices);
        }

        /// <summary>
        /// The contractor's quote: every one of the city's builders bids on the refit (their margin, speciality and luck), the
        /// best score wins. The same seed and day give the same quote.
        /// </summary>
        public static RefitQuote Quote(int seed, int day, int sqm, int prices, int outMask = 0)
        {
            int hours = Hours(sqm);
            long value = Value(hours, prices);
            int days = TenderRules.StandardDays(hours);
            var bids = new TenderBid[BuildCatalogue.RivalCount];
            int count = CommissionRules.Bids(seed, day * 31 + 7, value, days, Speciality.Renovation, null, bids, outMask);   // the one way the city's builders quote a client
            TenderBid won = bids[Math.Max(0, TenderRules.Winner(bids, count))];
            return new RefitQuote { Rival = won.Bidder, Price = won.Price / 10L * 10L, Days = Math.Max(1, won.Days), Hours = hours };
        }

        // ------------------------------------------------------------------ refurnishing with a design of the game's

        /// <summary>
        /// What the furnishing costs at the handover, as the game's own installation contract works it out
        /// (InteriorInstallationFirmContract.GetInstallationPrice): the firm's fee for the unit's size and the design's pieces at
        /// the game's market prices, less what the pieces already there sell for; nothing when they sell for more, as the game
        /// then charges nothing and pays nothing.
        /// </summary>
        public static long FurnishPrice(long fee, long pieces, long sold)
        {
            long price = Math.Max(0L, fee) + Math.Max(0L, pieces) - Math.Max(0L, sold);
            return price > 0L ? price : 0L;
        }

        /// <summary>
        /// The design a refit's selector stands for, of <paramref name="designs"/> the firm lists: 0 keeps the furniture there and
        /// renews the finishes (-1), 1 and on are the firm's designs in its order (0 and on); a pick past the list keeps the furniture.
        /// </summary>
        public static int DesignAt(int pick, int designs)
        {
            return pick <= 0 || pick > designs ? -1 : pick - 1;
        }

        /// <summary>
        /// The layout an AI business of the city's wears after its refit: one of the game's layouts for its type at its size other
        /// than the one it has (<paramref name="current"/>, or -1 when it has none of the list), drawn from the save's seed and the
        /// tender, the same every time it is asked. -1 when there is no other.
        /// </summary>
        public static int AiLayout(int seed, int tender, int count, int current)
        {
            int others = current >= 0 && current < count ? count - 1 : count;
            if (others <= 0)
            {
                return -1;
            }
            int pick = (int)((uint)BuildRandom.Mix(seed, tender * 7 + 3) % (uint)others);
            return current >= 0 && current < count && pick >= current ? pick + 1 : pick;
        }
    }
}
