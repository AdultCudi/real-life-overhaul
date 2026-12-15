using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>The first reason a gift is not taken, or that it is.</summary>
    public enum GiftVerdict
    {
        Takes = 0,      // taken: money leaves and warmth is earned
        TooMuch = 1,    // "this is too much": nothing taken, nothing lost
        Offended = 2,   // "you cannot buy me": nothing taken, affection lost, a rude word remembered
        Cross = 3       // a proud person who will not be bought out of a quarrel: nothing taken, nothing changed
    }

    /// <summary>The warmth of a gift in tenths of a point, what the window let through of it, and whether it was held back.</summary>
    public struct GiftWarmth
    {
        public int Affection;   // tenths of a point added (never negative: a loss is the person's own)
        public int Trust;       // tenths; a ridiculous gift from a stranger-ish friend can cost trust, so this one may be negative
        public bool Capped;     // the window held part of what the gift was worth back
        public bool Full;       // the window held all of it back: nothing more moved
    }

    /// <summary>Gifts, game-free: what is offered, how a person answers, what it earns inside one person's window.</summary>
    public static partial class WealthRules
    {
        /// <summary>The price of a gift today, whole money.</summary>
        public static int GiftCost(int tier, int level) => At(WealthCatalogue.GiftPrice[WealthCatalogue.Clamp(tier, 0, WealthCatalogue.Tiers - 1)], level);

        /// <summary>
        /// Whether a gift of this tier is shown to this person: they are close enough (nobody is bought out of a stranger), the dearer ones are for grown people only, and the cheap
        /// ones can be paid for while the dearer need the spare cash to be three times their price (a ridiculous gift shows only for somebody who can afford to be ridiculous).
        /// </summary>
        public static bool GiftShown(int tier, int closeness, int age, long spare, int level)
        {
            if (tier < 0 || tier >= WealthCatalogue.Tiers || closeness < WealthCatalogue.GiftBar[tier])
            {
                return false;
            }
            if (tier >= WealthCatalogue.GiftGrownFrom && !MayBePaid(age))
            {
                return false;
            }
            long price = GiftCost(tier, level);
            return tier < WealthCatalogue.GiftGrownFrom ? price <= spare : price * WealthCatalogue.GiftSpareTimes <= spare;
        }

        /// <summary>
        /// A quarrel the player could still mend with a gift: stood up, a rude word, a loan not repaid, in the last <see cref="WealthCatalogue.QuarrelDays"/> days. A break-up is not mended by
        /// a gift.
        /// </summary>
        public static bool Quarrelled(SocialPerson p, int day)
        {
            for (int i = 0; i < p.Memories.Count; i++)
            {
                MemoryCode code = p.Memories[i].Code;
                if ((code == MemoryCode.StoodUp || code == MemoryCode.Rude || code == MemoryCode.NotRepaid) && day - p.Memories[i].Day <= WealthCatalogue.QuarrelDays)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// How a person answers a gift, by the first reason that holds: too much (they do not know the giver well enough, a kind soul who will not have a ridiculous gift, a
        /// minor offered a dear one), a proud person's refusal to be bought out of a quarrel, offence (a proud person is offered a gift of a purchase's size and is not close, or a
        /// ridiculous gift from somebody who is not a gold digger's friend), else they take it.
        /// </summary>
        public static GiftVerdict GiftAnswer(int tier, int closeness, int age, bool proud, SocialTrait passion, bool quarrelled)
        {
            tier = WealthCatalogue.Clamp(tier, 0, WealthCatalogue.Tiers - 1);
            bool goldDigger = (passion & SocialTrait.GoldDigger) != 0;
            if (closeness < WealthCatalogue.GiftBar[tier] || (tier >= WealthCatalogue.GiftGrownFrom && !MayBePaid(age))
                || ((passion & SocialTrait.KindSoul) != 0 && tier == WealthCatalogue.Tiers - 1))
            {
                return GiftVerdict.TooMuch;
            }
            if (quarrelled && tier >= WealthCatalogue.MendFromTier && proud)
            {
                return GiftVerdict.Cross;
            }
            if ((proud && tier >= WealthCatalogue.ProudBarTier && closeness < WealthCatalogue.ProudCloseness)
                || (tier == WealthCatalogue.Tiers - 1 && !goldDigger && closeness < WealthCatalogue.RidiculousCloseness))
            {
                return GiftVerdict.Offended;
            }
            return GiftVerdict.Takes;
        }

        /// <summary>Whether a taken gift mends a quarrel: it is a real gift, not flowers.</summary>
        public static bool Mends(int tier, bool quarrelled) => quarrelled && tier >= WealthCatalogue.MendFromTier;

        /// <summary>
        /// What a taken gift is worth in warmth before the window, in tenths of a point: the tier's own, bent by who they are (a gold digger finds the small gifts small and the
        /// grand ones grand, a romantic is moved by the first three, a kind soul is embarrassed by the two grandest), halved when it only mends a quarrel. The ridiculous gift costs
        /// trust from anybody but a gold digger.
        /// </summary>
        public static void GiftValue(int tier, SocialTrait passion, bool mends, out int affection, out int trust)
        {
            tier = WealthCatalogue.Clamp(tier, 0, WealthCatalogue.Tiers - 1);
            affection = WealthCatalogue.GiftAffection[tier] * 10;
            trust = WealthCatalogue.GiftTrust[tier] * 10;
            bool goldDigger = (passion & SocialTrait.GoldDigger) != 0;
            if (goldDigger)
            {
                if (tier < WealthCatalogue.SmallBelow)
                {
                    affection = Math.Max(0, affection - 10);   // a small gift is small, as SocialPassionRules.Gift says
                }
                else
                {
                    affection = affection * WealthCatalogue.MovedTenth / 10;
                    trust = trust > 0 ? trust * WealthCatalogue.MovedTenth / 10 : 0;
                }
            }
            else if ((passion & SocialTrait.Romantic) != 0 && tier <= WealthCatalogue.RomanticThrough)
            {
                affection = affection * WealthCatalogue.MovedTenth / 10;
                trust = trust > 0 ? trust * WealthCatalogue.MovedTenth / 10 : trust;
            }
            else if ((passion & SocialTrait.KindSoul) != 0 && tier >= WealthCatalogue.KindFrom)
            {
                affection = affection * WealthCatalogue.MovedHalf / 10;
                trust = trust > 0 ? trust * WealthCatalogue.MovedHalf / 10 : trust;
            }
            if (mends)
            {
                affection /= 2;
                trust = trust > 0 ? trust / 2 : trust;
            }
        }

        /// <summary>
        /// A taken gift counted in the person's window of <see cref="WealthCatalogue.WindowDays"/> days, which starts at the first gift: all the gifts of a window give at most
        /// <see cref="WealthCatalogue.GiftAffectionMost"/> points of affection and <see cref="WealthCatalogue.GiftTrustMost"/> of trust, so money never buys it all. What the window lets through
        /// is returned; a loss (a ridiculous gift's trust) is not windowed.
        /// </summary>
        public static GiftWarmth GiftEarned(PersonWealth g, int day, int affection, int trust)
        {
            if (g.Start <= 0 || day < g.Start || day - g.Start >= WealthCatalogue.WindowDays)
            {
                g.Start = day;
                g.AffDone = 0;
                g.TrustDone = 0;
            }
            int roomA = Math.Max(0, WealthCatalogue.GiftAffectionMost * 10 - g.AffDone), roomT = Math.Max(0, WealthCatalogue.GiftTrustMost * 10 - g.TrustDone);
            int a = Math.Min(Math.Max(0, affection), roomA), t = trust > 0 ? Math.Min(trust, roomT) : trust;
            g.AffDone += a;
            g.TrustDone += Math.Max(0, t);
            bool wanted = affection > 0 || trust > 0, gave = a > 0 || t > 0;
            return new GiftWarmth { Affection = a, Trust = t, Capped = a < affection || (trust > 0 && t < trust), Full = wanted && !gave };
        }

        // ---- asking for more

        /// <summary>The days after a gift of this tier or more that a greedy person leans, 20 to 40, seeded by the person and how many gifts they have had: never before the next morning.</summary>
        public static int HintAfter(int seed, int person, int gifts) =>
            WealthCatalogue.HintDaysLeast + Roll(seed, WealthCatalogue.SaltHint, person, gifts) % WealthCatalogue.HintDaysSpread;

        /// <summary>Whether a taken gift of this tier makes this person lean: a greedy person, a lavish gift or more, and they have not hinted three times already.</summary>
        public static bool Leans(WealthTemper temper, int tier, int hints) => temper.Greedy && tier >= WealthCatalogue.HintTierFrom && hints < WealthCatalogue.HintsMost;

        /// <summary>The cost of a no to a hint, in tenths of a point of affection: the first is free, every later one costs a tenth.</summary>
        public static int NoCost(int nos) => nos <= 0 ? 0 : WealthCatalogue.NoCostTenths;
    }
}
