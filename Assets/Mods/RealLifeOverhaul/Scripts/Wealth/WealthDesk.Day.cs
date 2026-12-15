using System;

namespace RealLifeOverhaul.Wealth
{
    public static partial class WealthDesk
    {
        /// <summary>The game's number for what a person asks of the player in the one place for it (<see cref="SocialOffer.Wealth"/>), so the world need not name the social life.</summary>
        public const int AskKind = SocialOffer.Wealth;

        /// <summary>
        /// The hour's look at who leans for more: one greedy person whose hint is due, and only while the one place for what the cast asks of the player is free and no ask of this kind
        /// was made in the last fortnight. The ask waits for the player's call; the hint is the person's text. A text that cannot be sent (the quiet hours, texts off, they texted today)
        /// takes the ask back, and the hour after tries again. Returns whether a hint went out.
        /// </summary>
        public static bool Hints(WealthState st, IWealthWorld w)
        {
            if (!w.On || !w.OfferFree)
            {
                return false;
            }
            int day = w.Day;
            if (st.LastAsk > 0 && day - st.LastAsk < WealthCatalogue.AskGapDays)
            {
                return false;
            }
            for (int i = 0; i < st.People.Count; i++)
            {
                PersonWealth g = st.People[i];
                if (g.HintDue <= 0 || day < g.HintDue)
                {
                    continue;
                }
                SocialPerson p = w.Person(g.Person);
                if (p == null || !p.Met)
                {
                    g.HintDue = 0;   // somebody who is gone leans on nobody
                    continue;
                }
                int tier = WealthCatalogue.Clamp(g.HintTier, WealthCatalogue.HintTierFrom, WealthCatalogue.Tiers - 1);
                string key = WealthKeys.Pick(WealthKeys.Hint[tier - WealthCatalogue.HintTierFrom], st.Seed, p.Index, g.Hints, 30);
                w.SetOffer(p, AskKind, WealthRules.GiftCost(tier, w.Level), WealthCatalogue.AskHours * 60);
                if (!w.Text(p, key))
                {
                    w.ClearOffer();
                    return false;
                }
                g.HintDue = 0;
                g.Hints = Math.Min(WealthCatalogue.HintsMost, g.Hints + 1);
                st.LastAsk = day;
                w.Log("Wealth check (" + p.Name + " leans for a gift of tier " + tier + ", hint " + g.Hints + " of " + WealthCatalogue.HintsMost + "): the ask waits for a call: PASS");
                return true;
            }
            return false;
        }

        /// <summary>The tier the person's ask is for, or -1 when they have none waiting (the option is off, or the hint was answered already).</summary>
        public static int AskTier(WealthState st, SocialPerson p)
        {
            PersonWealth g = p != null ? st.PersonOf(p.Index, false) : null;
            return g != null && g.Hints > 0 && g.HintTier >= WealthCatalogue.HintTierFrom ? g.HintTier : -1;
        }

        /// <summary>The player buys what they hinted at: the same tier, at today's price, with the person's answer as for any gift. The ask is taken out of its place either way.</summary>
        public static GiftResult Buy(WealthState st, IWealthWorld w, SocialPerson p)
        {
            int tier = AskTier(st, p);
            w.ClearOffer();
            return Gift(st, w, p, tier < 0 ? WealthCatalogue.HintTierFrom : tier);
        }

        /// <summary>
        /// The player says no to a hint: the first no is free, every later one costs a tenth of a point of affection. The ask is taken out of its place. Returns whether it cost
        /// nothing.
        /// </summary>
        public static bool Refuse(WealthState st, IWealthWorld w, SocialPerson p)
        {
            w.ClearOffer();
            PersonWealth g = p != null ? st.PersonOf(p.Index, true) : null;
            if (g == null || !w.On)
            {
                return true;
            }
            int cost = WealthRules.NoCost(g.Nos);
            g.Nos = Math.Min(100000, g.Nos + 1);
            w.Contacted(p);
            if (cost > 0)
            {
                w.Change(p, 0f, -cost / 10f, 0f);
            }
            w.Log("Wealth check (the player says no to " + p.Name + "'s hint, no " + g.Nos + "): " + (cost > 0 ? "cost " + cost + " tenths of a point" : "free") + ": PASS");
            return cost == 0;
        }
    }
}
