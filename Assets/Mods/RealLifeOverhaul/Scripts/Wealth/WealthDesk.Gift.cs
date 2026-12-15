using System;

namespace RealLifeOverhaul.Wealth
{
    public static partial class WealthDesk
    {
        /// <summary>
        /// The player gives somebody a gift of a tier. The person answers first, by who they are (<see cref="WealthRules.GiftAnswer"/>), and only then is money taken, through the
        /// world's one money door; a refusal never costs money. A taken gift earns warmth inside the person's window (so all the gifts of a month give at most ten points of affection and
        /// three of trust), mends a recent quarrel when it is a real gift, and makes a greedy person lean for more in a few weeks. It adds no familiarity, which is what a stage needs.
        /// </summary>
        public static GiftResult Gift(WealthState st, IWealthWorld w, SocialPerson p, int tier)
        {
            tier = WealthCatalogue.Clamp(tier, 0, WealthCatalogue.Tiers - 1);
            var r = new GiftResult { Tier = tier };
            if (!w.On)
            {
                r.Outcome = GiftOutcome.Off;
                return r;
            }
            if (p == null || !p.Met)
            {
                r.Outcome = GiftOutcome.Gone;
                return r;
            }
            int day = w.Day, age = w.Age(p);
            SocialTrait passion = w.Passion(p);
            WealthTemper temper = TemperOf(st, w, p);
            bool quarrelled = WealthRules.Quarrelled(p, day);
            r.Price = WealthRules.GiftCost(tier, w.Level);
            GiftVerdict verdict = WealthRules.GiftAnswer(tier, p.Closeness, age, temper.Proud, passion, quarrelled);
            if (verdict == GiftVerdict.TooMuch)
            {
                r.Outcome = GiftOutcome.Declined;
            }
            else if (verdict == GiftVerdict.Cross)
            {
                r.Outcome = GiftOutcome.Cross;
            }
            else if (verdict == GiftVerdict.Offended)
            {
                r.Outcome = GiftOutcome.Offended;
                w.Contacted(p);
                w.Change(p, 0f, -WealthCatalogue.OffendedAffection, 0f);
                w.Remember(p, MemoryCode.Rude);
                r.Affection = -WealthCatalogue.OffendedAffection * 10;
            }
            else if (r.Price > w.Spare || !w.Pay(r.Price, GiftKey))
            {
                r.Outcome = GiftOutcome.Short;
            }
            else
            {
                Taken(st, w, p, ref r, passion, temper, quarrelled, day);
            }
            w.Log("Wealth check (a gift of tier " + tier + " for " + p.Name + " at closeness " + p.Closeness + "): " + r.Outcome + (r.Moved ? ", " + r.Price + " paid, affection "
                  + r.Affection + " and trust " + r.Trust + " tenths" + (r.Mended ? ", a quarrel mended" : string.Empty) + (r.Capped ? ", held to the window" : string.Empty) : ", nothing taken")
                  + ": PASS");
            return r;
        }

        // The gift went through: its warmth by the window, a quarrel mended, a greedy person's lean, a clue to what they care for.
        private static void Taken(WealthState st, IWealthWorld w, SocialPerson p, ref GiftResult r, SocialTrait passion, WealthTemper temper, bool quarrelled, int day)
        {
            r.Outcome = GiftOutcome.Taken;
            PersonWealth g = st.PersonOf(p.Index, true);
            r.Mended = WealthRules.Mends(r.Tier, quarrelled);
            WealthRules.GiftValue(r.Tier, passion, r.Mended, out int affection, out int trust);
            if (g != null)
            {
                GiftWarmth earned = WealthRules.GiftEarned(g, day, affection, trust);
                affection = earned.Affection;
                trust = earned.Trust;
                r.Capped = earned.Capped;
                r.Full = earned.Full;
                g.Gifts = Math.Min(100000, g.Gifts + 1);
                g.LastGift = day;
                g.LastTier = r.Tier;
                if (WealthRules.Leans(temper, r.Tier, g.Hints) && g.HintDue <= 0)
                {
                    g.HintDue = day + WealthRules.HintAfter(st.Seed, p.Index, g.Gifts);
                    g.HintTier = r.Tier;
                    r.Leans = true;
                }
            }
            else
            {
                affection = 0;   // (no record to keep a window in: nothing is given past what can be counted)
                trust = Math.Min(0, trust);
            }
            r.Affection = affection;
            r.Trust = trust;
            w.Contacted(p);
            w.Change(p, 0f, affection / 10f, trust / 10f);
            if (r.Mended)
            {
                w.Forgive(p, day, WealthCatalogue.QuarrelDays);
            }
            if ((passion & (SocialTrait.GoldDigger | SocialTrait.Romantic)) != 0)
            {
                w.Clue(p, 1, "a gift");
            }
        }
    }
}
