using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>Money for somebody who says no to a plan, game-free: what each offer costs, the roll, who comes to expect it, and when somebody's talk reaches the player's name.</summary>
    public static partial class WealthRules
    {
        /// <summary>What the offer of a step (0 a little, 1 well, 2 a lot) costs today, whole money.</summary>
        public static int PaidCost(int step, int level) => At(WealthCatalogue.PaidPrice[WealthCatalogue.Clamp(step, 0, WealthCatalogue.PaidSteps - 1)], level);

        /// <summary>
        /// The roll behind somebody's answer to an offer for their time: always the same for the same save, person, reason, step and day, so a reload of the same day gives the same
        /// answer and a second call the same day to offer the same again gets the same no. Each step is a draw of its own.
        /// </summary>
        public static int PaidRoll(int seed, int person, WealthKind kind, int step, int day) =>
            Roll(seed, WealthCatalogue.SaltPaid, person * 8 + (int)kind, day * WealthCatalogue.PaidSteps + WealthCatalogue.Clamp(step, 0, WealthCatalogue.PaidSteps - 1));

        /// <summary>Whether this person says "not for free" now: a greedy person who took money for time twice in a month and has not yet let the window run out.</summary>
        public static bool Expects(PersonWealth g, int day) => g != null && g.ExpectsUntil > 0 && day <= g.ExpectsUntil;

        /// <summary>Whether this person took the player's money for their time within the last days: they came for the evening, and nothing more comes of it.</summary>
        public static bool PaidCompany(PersonWealth g, int day) => g != null && g.PaidDay > 0 && day >= g.PaidDay && day - g.PaidDay <= WealthCatalogue.PaidCompanyDays;

        /// <summary>
        /// They took money for their time on this day: the count and the day are kept, and a greedy person who also took it within the last <see cref="WealthCatalogue.ExpectWindowDays"/>
        /// days comes to expect it for <see cref="WealthCatalogue.ExpectDays"/> days. Returns whether they now do.
        /// </summary>
        public static bool PaidTook(PersonWealth g, bool greedy, int day)
        {
            bool recent = g.PaidDay > 0 && day >= g.PaidDay && day - g.PaidDay <= WealthCatalogue.ExpectWindowDays;
            g.PaidYes = Math.Min(100000, g.PaidYes + 1);
            g.PaidDay = day;
            if (greedy && recent)
            {
                g.ExpectsUntil = day + WealthCatalogue.ExpectDays;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Whether the talk of somebody who was insulted reaches the player's name: the city knows the player (a known name or more, as a scandal is), and not more than once a week.
        /// <paramref name="recognition"/> is Standing's, 0 to 100, or -1 while it is off.
        /// </summary>
        public static bool TalkReaches(int recognition, int lastTalk, int day)
        {
            return recognition >= 0 && RealLifeOverhaul.Fame.FameRules.TierOf(recognition) >= RealLifeOverhaul.Fame.FameTier.Known
                && (lastTalk <= 0 || day < lastTalk || day - lastTalk >= WealthCatalogue.TalkGapDays);
        }

        /// <summary>Whether a person who is insulted talks of it: an envious or a greedy one does.</summary>
        public static bool Talks(WealthTemper temper, SocialTrait traits) => temper.Greedy || (traits & SocialTrait.Envious) != 0;
    }
}
