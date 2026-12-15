using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What one day did for a lab: the engineers' points the research share took from the products, and the research points the lab earned (thousandths).</summary>
    public struct LabToday
    {
        public int Diverted;          // whole points taken out of the firm's engineering, which the products' split then does without
        public long Milli;            // research points earned, in thousandths
    }

    public static partial class ResearchRules
    {
        /// <summary>
        /// The engineers' points a day's research share takes: the share of what is left after the contracts, kept to the thousandth of a point (the part not yet whole is carried, so a
        /// firm of one engineer on a tenth is not given nothing for ever, and the products lose exactly what the lab gets). The share is read on the day: a share set for one day takes
        /// one day's points and no more, and nothing is banked as a rate. None without a share or without engineers.
        /// </summary>
        public static int Divert(long engineering, int share, ref int carry)
        {
            if (engineering <= 0 || share <= 0)
            {
                return 0;
            }
            long milli = engineering * Math.Min(share, ResearchCatalogue.ShareMost) * ResearchCatalogue.ShareStep + carry;
            long whole = Math.Min(milli / 1000, engineering);
            carry = (int)(milli - milli / 1000 * 1000);
            return (int)whole;
        }

        /// <summary>
        /// The research points a lab earns in a day, in thousandths: the points the share took, and what its scientists, machine learning engineers and data scientists put in by their
        /// role (<paramref name="crewMilli"/>, thousandths of a point, from <see cref="Crew.Lab"/>), times the kind of firm's bonus, the review's state and how hard it was pushed. A
        /// holding's pooled labs add up to <see cref="ResearchCatalogue.PoolMost"/> thousandths of the firm's own (<paramref name="pooled"/>, 0 with no holding).
        /// </summary>
        public static long IncomeMilli(long diverted, long crewMilli, int firmKind, int review, int hard, int pooled)
        {
            long milli = Math.Max(0L, diverted) * 1000 + Math.Max(0L, crewMilli);
            int kind = firmKind >= 0 && firmKind < ResearchCatalogue.KindBonus.Length ? ResearchCatalogue.KindBonus[firmKind] : 1000;
            milli = milli * kind / 1000 * Math.Max(0, review) / 1000 * Math.Max(0, hard) / 1000;
            return milli + milli * Math.Max(0, Math.Min(ResearchCatalogue.PoolMost, pooled)) / 1000;
        }

        /// <summary>
        /// A lab's day: the research share takes its engineers' points (<paramref name="engineering"/> is what is left after the client contracts), and the day's points go into the
        /// bank, the thousandths that are not yet a whole point kept for the next day. <paramref name="crewMilli"/> is the roles' part, <paramref name="pooled"/> a holding's.
        /// The firm's engineering is the caller's to take <see cref="LabToday.Diverted"/> from before its products share the rest.
        /// </summary>
        public static LabToday Earn(LabFirm lab, int firmKind, long engineering, long crewMilli, int day, int pooled)
        {
            int taken = Divert(engineering, lab.Share, ref lab.Carry);
            long milli = IncomeMilli(taken, crewMilli, firmKind, ReviewFactor(lab, day), HardFactor(lab, day), pooled);
            long total = lab.Frac + milli;
            lab.Bank = Math.Min(long.MaxValue / 4, lab.Bank + total / 1000);
            lab.Frac = (int)(total % 1000);
            return new LabToday { Diverted = taken, Milli = milli };
        }

        /// <summary>
        /// What a lab would earn a day as it stands now, in thousandths of a point, for a page: today's engineers (<paramref name="engineering"/>) at the share set, with the review's
        /// state of <paramref name="day"/>. Nothing is changed.
        /// </summary>
        public static long PerDayMilli(LabFirm lab, int firmKind, long engineering, long crewMilli, int day, int pooled)
        {
            if (lab == null)
            {
                return 0;
            }
            long taken = Math.Max(0L, engineering) * Math.Min(lab.Share, ResearchCatalogue.ShareMost) * ResearchCatalogue.ShareStep / 1000;
            return IncomeMilli(taken, crewMilli, firmKind, ReviewFactor(lab, day), HardFactor(lab, day), pooled);
        }

        /// <summary>The thousandths of its feature points a firm's products give up to its lab at a share: what the page tells the player before they set it.</summary>
        public static int SlowerBy(int share) => Math.Max(0, Math.Min(ResearchCatalogue.ShareMost, share)) * ResearchCatalogue.ShareStep;
    }
}
