using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>What came of a gift.</summary>
    public enum GiftOutcome
    {
        Off = 0,        // the option is off or the player is a guest
        Gone = 1,       // nobody to give it to
        Short = 2,      // the spare cash did not cover it: nothing taken
        Declined = 3,   // "too much": nothing taken, nothing lost
        Offended = 4,   // taken as an insult: nothing taken, affection lost, a rude word remembered
        Cross = 5,      // a proud person will not be bought out of a quarrel: nothing taken, nothing changed
        Taken = 6       // money left, warmth earned
    }

    /// <summary>The whole of a gift, for the words and the check: what was done and what it moved.</summary>
    public struct GiftResult
    {
        public GiftOutcome Outcome;
        public int Tier;
        public int Price;          // today's whole money; taken only when Outcome is Taken
        public bool Mended;        // a quarrel was mended by it
        public bool Capped;        // the window held some of its warmth back
        public bool Full;          // the window had no room at all: nothing more moved
        public int Affection;      // tenths of a point applied, a loss as a negative
        public int Trust;
        public bool Leans;         // a greedy person will hint for more
        public bool Moved => Outcome == GiftOutcome.Taken;
    }

    /// <summary>
    /// Every step of the money doors the game takes, written against <see cref="IWealthWorld"/> so it runs offline as it runs in the game. The order of every step is the rule: the option
    /// is asked first, a refusal comes before any money, and money moves before anything is recorded. Nothing a frame: a press, or the director's look once an hour.
    /// </summary>
    public static partial class WealthDesk
    {
        public const string GiftKey = "reallife_transaction_wealth_gift";   // a gift to a person, from the player's own pocket
        public const string FastKey = "reallife_transaction_wealth_fast";   // the hospital's fast lane

        /// <summary>A person's temper as the world reads them: their traits, their passion as it acts, and who they are to the player.</summary>
        public static WealthTemper TemperOf(WealthState st, IWealthWorld w, SocialPerson p)
        {
            return WealthRules.TemperOf(st.Seed, p.Seed, p.Traits, w.Passion(p), p.IsFamily, p.Together);
        }

        /// <summary>How many gifts are shown to this person now: each needs more closeness, and the dearer need more spare cash.</summary>
        public static int GiftsShown(IWealthWorld w, SocialPerson p)
        {
            if (!w.On || p == null || !p.Met)
            {
                return 0;
            }
            int n = 0, age = w.Age(p);
            for (int tier = 0; tier < WealthCatalogue.Tiers; tier++)
            {
                n += WealthRules.GiftShown(tier, p.Closeness, age, w.Spare, w.Level) ? 1 : 0;
            }
            return n;
        }

        /// <summary>The tier of the <paramref name="at"/>th gift shown to this person (0 is the first shown); -1 when there are not that many.</summary>
        public static int GiftTier(IWealthWorld w, SocialPerson p, int at)
        {
            if (!w.On || p == null || !p.Met || at < 0)
            {
                return -1;
            }
            int age = w.Age(p), seen = 0;
            for (int tier = 0; tier < WealthCatalogue.Tiers; tier++)
            {
                if (WealthRules.GiftShown(tier, p.Closeness, age, w.Spare, w.Level))
                {
                    if (seen == at)
                    {
                        return tier;
                    }
                    seen++;
                }
            }
            return -1;
        }
    }
}
