using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>Money to keep a night quiet, and the rivals' secrets, game-free: what a knower asks, the offers, who talks and when, the demands, and a tycoon's look.</summary>
    public static partial class WealthRules
    {
        /// <summary>
        /// What a knower would ask to keep the night quiet: a share of the spare cash, so a rich player is asked more, held between the least and the most at today's prices and
        /// rounded to tens. Whole money.
        /// </summary>
        public static int HushAsk(long spare, int level)
        {
            long ask = Math.Max(0L, spare) * WealthCatalogue.HushShare / 1000L;
            long least = At(WealthCatalogue.HushAskLeast, level), most = At(WealthCatalogue.HushAskMost, level);
            ask = WealthCatalogue.Clamp(ask, least, Math.Max(least, most));
            return (int)Math.Max(10L, ask / 10L * 10L);
        }

        /// <summary>What the offer of a step (0 half of the ask, 1 the ask, 2 double it) comes to, whole money, in tens.</summary>
        public static int HushOffer(int ask, int step)
        {
            long price = (long)ask * WealthCatalogue.HushStep[WealthCatalogue.Clamp(step, 0, WealthCatalogue.HushStep.Length - 1)] / 10L / 10L * 10L;
            return (int)Math.Min(int.MaxValue / 2, Math.Max(10L, price));
        }

        /// <summary>The roll behind a knower's answer to an offer of silence: the same for the same save, person, step and day.</summary>
        public static int HushRoll(int seed, int person, int step, int day) =>
            Roll(seed, WealthCatalogue.SaltHush, person * 8 + WealthCatalogue.Clamp(step, 0, 7), day);

        /// <summary>Whether a knower who was insulted by the offer talks at once: half of them do.</summary>
        public static bool OfferedTalks(int seed, int person, int day) => Roll(seed, WealthCatalogue.SaltHush, person * 8 + 7, day) < WealthCatalogue.HushOffendTalk;

        /// <summary>The odds in a thousand, a day, that a knower who was never paid tells of their own accord: twice as high for an envious or a greedy one.</summary>
        public static int KnowerChance(bool touchy) => WealthCatalogue.KnowerTalkPerMille * (touchy ? WealthCatalogue.KnowerTalkTouchy : 1);

        /// <summary>Whether a knower who was never paid tells of their own accord on this day.</summary>
        public static bool KnowerTalks(int seed, int person, int day, bool touchy) => Roll(seed, WealthCatalogue.SaltTalk, person, day) < KnowerChance(touchy);

        /// <summary>The days after a payment a greedy knower comes back for more: 25 to 55, seeded by the person and how often they were paid.</summary>
        public static int DemandAfter(int seed, int person, int paid) =>
            WealthCatalogue.DemandDaysLeast + Roll(seed, WealthCatalogue.SaltDemand, person, paid) % WealthCatalogue.DemandDaysSpread;

        /// <summary>What they ask for the next time: one and a half times the last sum, in tens.</summary>
        public static int DemandPrice(int last) => (int)Math.Min(int.MaxValue / 2, Math.Max(10L, (long)last * WealthCatalogue.DemandTimesTenths / 10L / 10L * 10L));

        /// <summary>Whether a knower whose demand was turned down (or never answered) tells at once.</summary>
        public static bool DemandTalks(int seed, int person, int day, bool lapsed) =>
            Roll(seed, WealthCatalogue.SaltDemand, person + 1000, day) < (lapsed ? WealthCatalogue.DemandLapseTalk : WealthCatalogue.DemandNoTalk);

        // ---- a tycoon's secret

        /// <summary>What a tycoon pays to keep a secret: a thousandth of their worth, held between the least and the most at today's prices. Whole money.</summary>
        public static long RivalAmount(long worth, int level)
        {
            long least = At(WealthCatalogue.RivalAmountLeast, level), most = At(WealthCatalogue.RivalAmountMost, level);
            return WealthCatalogue.Clamp(Math.Max(0L, worth) * WealthCatalogue.RivalShare / 1000L, least, Math.Max(least, most));
        }

        /// <summary>Whether a tycoon who is looking at it on this day pays for a secret.</summary>
        public static bool RivalPays(int seed, int tycoon, int day) => Roll(seed, WealthCatalogue.SaltRivalLook, tycoon, day) < WealthCatalogue.RivalPays;

        /// <summary>The first day a tycoon looks again, 45 to 59 days on.</summary>
        public static int RivalNext(int seed, int tycoon, int day) =>
            day + WealthCatalogue.RivalLookDays + Roll(seed, WealthCatalogue.SaltRivalLook, tycoon, day + 100000) % WealthCatalogue.RivalLookSpread;

        /// <summary>
        /// Whether the secret a tycoon paid for holds: the very table the player meets, for the usual person (not proud, not greedy, a stranger to them) offered the ask, so a rival's
        /// secret is as certain or as uncertain as the player's.
        /// </summary>
        public static WealthVerdict RivalAnswer(int seed, int tycoon, int day) =>
            Answer(WealthKind.Hush, 1, default(WealthTemper), SocialTrait.None, SocialTrait.None, 0, Roll(seed, WealthCatalogue.SaltRival, tycoon, day));

        /// <summary>The day a secret that did not hold comes out, 10 to 30 days after it was paid for.</summary>
        public static int RivalFailDay(int seed, int tycoon, int day) =>
            day + WealthCatalogue.RivalFailDaysLeast + Roll(seed, WealthCatalogue.SaltRivalFail, tycoon, day) % WealthCatalogue.RivalFailDaysSpread;
    }
}
