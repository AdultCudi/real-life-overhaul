using System;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// The fifth synergy of the group, the pooled lab: a tech firm's lab is given a part of what the other labs linked to it earn in research points. The labs are the tech sector's
    /// (Tech/Research); this is only the group's rule for how much of their work crosses between linked firms, and what the cap counts it as. Whole numbers only. Game-free.
    /// COST: a few integer sums once a firm's lab day.
    /// </summary>
    public static partial class HoldingRules
    {
        /// <summary>
        /// The research points a linked firm's lab is given in a day, thousandths of a point: <see cref="HoldingCatalogue.LabPoolMille"/> of what the other labs linked to it earn, by the
        /// group's capture, and never more than <see cref="HoldingCatalogue.LabPoolMost"/> thousandths of the firm's own income. Nothing for a business with no link, a firm whose lab earns
        /// nothing, or labs that are alone.
        /// </summary>
        public static long LabGiveMilli(HoldingFile f, string place, int day, long own, long others)
        {
            if (own <= 0 || others <= 0 || !HasLink(f, place))
            {
                return 0;
            }
            long give = others * HoldingCatalogue.LabPoolMille / 1000 * Capture(f, day) / 1000;
            return Math.Max(0L, Math.Min(give, own * HoldingCatalogue.LabPoolMost / 1000));
        }

        /// <summary>What research points are worth to the synergies' cap, whole money at a price level: the wage of the work points they stand for (thousandths of a point in).</summary>
        public static long LabValue(long milli, int level)
        {
            return Math.Max(0L, milli) * HoldingCatalogue.LabPointCents * Math.Max(PriceRules.Least, Math.Min(PriceRules.Most, level)) / (100L * 1000L * PriceRules.Start);
        }

        /// <summary>
        /// What a day's synergies may still add before they reach the cap, whole money: <see cref="HoldingCatalogue.SynergyCapBp"/> of the linked businesses' takings, less what the other
        /// synergies saved and what the labs have been given already. Never below nothing.
        /// </summary>
        public static long CapRoom(long linkedTakings, long savedElsewhere, long labsGiven)
        {
            return Math.Max(0L, Math.Max(0L, linkedTakings) * HoldingCatalogue.SynergyCapBp / 10000 - Math.Max(0L, savedElsewhere) - Math.Max(0L, labsGiven));
        }

        /// <summary>
        /// The thousandths of its own income a firm's lab is given today, as the lab asks for them (0 to <see cref="HoldingCatalogue.LabPoolMost"/>): the give of <see cref="LabGiveMilli"/>, cut
        /// to what the cap has room for at the points' wage value (<paramref name="room"/>, whole money, from <see cref="CapRoom"/>). Worked from the labs' incomes of yesterday, so the order
        /// the labs are asked in changes nothing. <paramref name="allValue"/> is the wage value of what ALL the linked labs would be given: when it is over the room every lab is cut by the
        /// same share (room over all), so no lab is served before another; 0 means this lab alone.
        /// </summary>
        public static int LabPoolMille(HoldingFile f, string place, int day, long own, long others, long room, int level, long allValue = 0)
        {
            long give = LabGiveMilli(f, place, day, own, others);
            if (give <= 0)
            {
                return 0;
            }
            long value = Math.Max(LabValue(give, level), allValue);
            if (value > room)
            {
                give = value <= 0 ? 0 : give * Math.Max(0L, room) / value;
            }
            return (int)Math.Max(0L, Math.Min(HoldingCatalogue.LabPoolMost, give * 1000 / own));
        }
    }
}
