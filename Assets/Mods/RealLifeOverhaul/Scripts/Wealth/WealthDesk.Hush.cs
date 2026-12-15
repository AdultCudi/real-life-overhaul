using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>What an offer of money to keep a night quiet came to.</summary>
    public enum HushOutcome
    {
        Off = 0,          // the option is off, or nobody can know of a night
        Gone = 1,         // nobody to offer it to
        NotOffered = 2,   // there is nothing to keep quiet with this person, or the door is not shown for them
        Short = 3,        // the spare cash did not cover it: nothing taken
        Takes = 4,        // they take it: the night is kept quiet for a while
        Declines = 5,     // "no, I will not": nothing taken, the player may offer again in a week
        Offended = 6,     // taken as an insult: warmth lost, the secret is at risk
        Exposes = 7       // an envious or greedy person insulted: it is out
    }

    /// <summary>The whole of an offer of silence for the words and the checks.</summary>
    public struct HushResult
    {
        public HushOutcome Outcome;
        public int Step;
        public int Price;          // today's whole money; taken only when Outcome is Takes
        public bool Talked;        // the night came out now
        public bool Greedy;        // they will come back for more
        public bool Moved => Outcome == HushOutcome.Takes;
    }

    /// <summary>What a demand for more came to.</summary>
    public enum DemandOutcome
    {
        Off = 0,       // nobody asks any more
        Short = 1,     // the spare cash did not cover it: the ask stands
        Paid = 2,      // paid: they hold their tongue again
        Last = 3,      // paid, and it was the last time: they are done
        Talked = 4,    // not paid, and they told it
        LetGo = 5      // not paid, and they let it go
    }

    public static partial class WealthDesk
    {
        public const string HushKey = "reallife_transaction_wealth_hush";   // money to keep a night quiet, from the player's own pocket

        // ---- who knows

        /// <summary>The player has had an awkward or a regretted night while taken: the other person knows of it. One record for a person, and a later night starts it afresh.</summary>
        public static bool Knows(WealthState st, IWealthWorld w, int person, int nightDay)
        {
            SocialPerson p = w.On && w.KnowersOn ? w.Person(person) : null;
            if (p == null || !p.Met)
            {
                return false;
            }
            WealthKnower k = st.KnowerOf(person);
            if (k == null)
            {
                if (st.Knowers.Count >= WealthCatalogue.KnowersMost && !MakeRoom(st))
                {
                    return false;
                }
                k = new WealthKnower { Person = person };
                st.Knowers.Add(k);
            }
            k.Since = nightDay;
            k.State = KnowerState.Silent;
            k.Paid = 0;
            k.LastPaid = 0;
            k.LastPrice = 0;
            k.NextDemand = 0;
            k.AskedDay = 0;
            k.HushUntil = 0;
            k.Demand = 0;
            k.DemandDay = 0;
            w.Log("Wealth check (" + p.Name + " knows of the night of day " + nightDay + "): kept as a secret that can be paid for: PASS");
            return true;
        }

        private static bool MakeRoom(WealthState st)
        {
            for (int i = 0; i < st.Knowers.Count; i++)
            {
                if (st.Knowers[i].State == KnowerState.Done || st.Knowers[i].State == KnowerState.Talked)
                {
                    st.Knowers.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Whether a night's secret with this person can still be paid for now: they know of it and it is not hushed, out or let go.</summary>
        public static bool HushShown(WealthState st, IWealthWorld w, SocialPerson p)
        {
            if (!w.On || !w.KnowersOn || p == null || !p.Met || !WealthRules.Offerable(p.IsFamily, p.Together, w.Age(p)))
            {
                return false;
            }
            WealthKnower k = st.KnowerOf(p.Index);
            return k != null && k.State == KnowerState.Silent && (k.AskedDay <= 0 || w.Day < k.AskedDay || w.Day - k.AskedDay >= WealthCatalogue.HushRetryDays);
        }

        /// <summary>What they would ask today: a share of the spare cash.</summary>
        public static int HushAskNow(IWealthWorld w) => WealthRules.HushAsk(w.Spare, w.Level);

        /// <summary>What the offer of a step costs today.</summary>
        public static int HushPrice(IWealthWorld w, int step) => WealthRules.HushOffer(HushAskNow(w), step);

        // ---- the offer

        /// <summary>
        /// The player offers money to keep the night quiet and the person answers, by who they are (<see cref="WealthRules.Answer"/>, kind silence): money is taken only when they take
        /// it. A no is not asked again for a week. An insult costs warmth and puts the secret at risk (half of the insulted tell at once), and an envious or greedy person insulted tells.
        /// A paid knower is quiet for 120 days, and a greedy one will come back for more.
        /// </summary>
        public static HushResult Hush(WealthState st, IWealthWorld w, SocialPerson p, int step, int shown = 0)
        {
            step = WealthCatalogue.Clamp(step, 0, WealthCatalogue.HushStep.Length - 1);
            var r = new HushResult { Step = step };
            if (!w.On || !w.KnowersOn)
            {
                r.Outcome = HushOutcome.Off;
                return r;
            }
            if (p == null || !p.Met)
            {
                r.Outcome = HushOutcome.Gone;
                return r;
            }
            if (!HushShown(st, w, p))
            {
                r.Outcome = HushOutcome.NotOffered;
                return r;
            }
            WealthKnower k = st.KnowerOf(p.Index);
            int day = w.Day;
            r.Price = shown > 0 ? shown : HushPrice(w, step);   // the figure the button showed, when there is one: the money taken is the money shown
            if (r.Price > w.Spare)
            {
                r.Outcome = HushOutcome.Short;
                return r;
            }
            WealthTemper temper = TemperOf(st, w, p);
            WealthVerdict verdict = WealthRules.Answer(WealthKind.Hush, step, temper, p.Traits, w.Passion(p), p.Closeness, WealthRules.HushRoll(st.Seed, p.Index, step, day));
            if (verdict == WealthVerdict.Takes)
            {
                if (!w.Pay(r.Price, HushKey))
                {
                    r.Outcome = HushOutcome.Short;
                    return r;
                }
                r.Outcome = HushOutcome.Takes;
                Paid(st, w, p, k, r.Price, temper.Greedy);
                r.Greedy = temper.Greedy;
            }
            else if (verdict == WealthVerdict.Declines)
            {
                r.Outcome = HushOutcome.Declines;
                k.AskedDay = day;
            }
            else
            {
                r.Outcome = verdict == WealthVerdict.Exposes ? HushOutcome.Exposes : HushOutcome.Offended;
                k.AskedDay = day;
                w.Contacted(p);
                w.Change(p, 0f, -WealthCatalogue.HushOffendAffection, -WealthCatalogue.HushOffendTrust);
                w.Remember(p, MemoryCode.Rude);
                if (verdict == WealthVerdict.Exposes || WealthRules.OfferedTalks(st.Seed, p.Index, day))
                {
                    Tells(st, w, k);
                    r.Talked = true;
                }
            }
            w.Log("Wealth check (silence offered to " + p.Name + " for " + r.Price + ", step " + step + " at closeness " + p.Closeness + "): " + r.Outcome
                  + (r.Talked ? ", the night came out" : string.Empty)
                  + (r.Moved ? ", " + r.Price + " paid" : ", nothing taken") + ": PASS");
            return r;
        }

        // A payment was taken: the knower is quiet for a while, and a greedy one is due to ask again.
        private static void Paid(WealthState st, IWealthWorld w, SocialPerson p, WealthKnower k, int price, bool greedy)
        {
            int day = w.Day;
            k.State = KnowerState.Hushed;
            k.Paid = Math.Min(WealthCatalogue.DemandPaysMost, k.Paid + 1);
            k.LastPaid = day;
            k.LastPrice = price;
            k.HushUntil = day + WealthCatalogue.HushedDays;
            k.Demand = 0;
            k.NextDemand = greedy && k.Paid < WealthCatalogue.DemandPaysMost ? day + WealthRules.DemandAfter(st.Seed, p.Index, k.Paid) : 0;
            w.Contacted(p);
        }

        /// <summary>The night is out: the love life does what a night that got around does, and the knower says so in their own words.</summary>
        public static void Tells(WealthState st, IWealthWorld w, WealthKnower k)
        {
            k.State = KnowerState.Talked;
            k.Demand = 0;
            k.NextDemand = 0;
            SocialPerson p = w.Person(k.Person);
            w.Gossiped(k.Person, k.Since);
            if (p != null && p.Met)
            {
                w.NightOut(p);   // the one notice of every way a night comes out, the day pass too (the person's own text may fall in the quiet hours)
                w.Text(p, WealthKeys.Pick(WealthKeys.KnowerTold, st.Seed, p.Index, k.Since, 40));
                w.Log("Wealth check (" + p.Name + " told of the night of day " + k.Since + "): it is out: PASS");
            }
        }

        // ---- coming back for more

        /// <summary>
        /// The hour's look at a greedy knower who was paid and comes back for more: only when the one place for what the cast asks of the player is free and no ask of this kind was
        /// made in the last fortnight (the gifts' hints share it). The ask waits for the player's call; the text is the person's. A text that cannot be sent takes the ask back, and the
        /// hour after tries again. Returns whether an ask went out.
        /// </summary>
        public static bool Demands(WealthState st, IWealthWorld w)
        {
            if (!w.On || !w.KnowersOn || !w.OfferFree)
            {
                return false;
            }
            int day = w.Day;
            if (st.LastAsk > 0 && day >= st.LastAsk && day - st.LastAsk < WealthCatalogue.AskGapDays)
            {
                return false;
            }
            for (int i = 0; i < st.Knowers.Count; i++)
            {
                WealthKnower k = st.Knowers[i];
                if (k.State != KnowerState.Hushed || k.NextDemand <= 0 || day < k.NextDemand || k.Demand > 0 || k.Paid >= WealthCatalogue.DemandPaysMost)
                {
                    continue;
                }
                SocialPerson p = w.Person(k.Person);
                if (p == null || !p.Met)
                {
                    k.NextDemand = 0;
                    continue;
                }
                int price = WealthRules.DemandPrice(k.LastPrice);
                w.SetOffer(p, AskKind, price, WealthCatalogue.AskHours * 60);
                if (!w.Text(p, WealthKeys.Pick(WealthKeys.DemandText, st.Seed, p.Index, k.Paid, 41)))
                {
                    w.ClearOffer();
                    return false;
                }
                k.Demand = price;
                k.DemandDay = day;
                k.NextDemand = 0;
                st.LastAsk = day;
                w.Log("Wealth check (" + p.Name + " comes back for " + price + ", payment " + (k.Paid + 1) + " of " + WealthCatalogue.DemandPaysMost + "): the ask waits for a call: PASS");
                return true;
            }
            return false;
        }

        /// <summary>The sum a person is asking for now, or 0 when they ask nothing.</summary>
        public static int DemandOf(WealthState st, SocialPerson p)
        {
            WealthKnower k = p != null ? st.KnowerOf(p.Index) : null;
            return k != null && k.State == KnowerState.Hushed && k.Demand > 0 ? k.Demand : 0;
        }

        /// <summary>
        /// The player pays what they ask. It is the last time after the third payment in all; until then they are quiet again for 120 days and a greedy person comes back once more.
        /// With too little spare cash nothing is taken and the ask stands.
        /// </summary>
        public static DemandOutcome DemandPay(WealthState st, IWealthWorld w, SocialPerson p, out int price)
        {
            price = DemandOf(st, p);
            if (!w.On || price <= 0)
            {
                w.ClearOffer();
                return DemandOutcome.Off;
            }
            if (price > w.Spare || !w.Pay(price, HushKey))
            {
                return DemandOutcome.Short;
            }
            w.ClearOffer();
            WealthKnower k = st.KnowerOf(p.Index);
            Paid(st, w, p, k, price, true);
            bool last = k.Paid >= WealthCatalogue.DemandPaysMost;
            if (last)
            {
                k.State = KnowerState.Done;
            }
            w.Log("Wealth check (" + p.Name + " is paid " + price + " again, payment " + k.Paid + " of " + WealthCatalogue.DemandPaysMost + "): "
                  + (last ? "it was the last time" : "quiet again") + ": PASS");
            return last ? DemandOutcome.Last : DemandOutcome.Paid;
        }

        /// <summary>The player refuses: six in ten tell at once, and the rest let it go, a little less fond of the player.</summary>
        public static DemandOutcome DemandNo(WealthState st, IWealthWorld w, SocialPerson p, bool lapsed)
        {
            w.ClearOffer();
            WealthKnower k = p != null ? st.KnowerOf(p.Index) : null;
            if (!w.On || k == null || k.State != KnowerState.Hushed)
            {
                return DemandOutcome.Off;
            }
            k.Demand = 0;
            if (WealthRules.DemandTalks(st.Seed, p.Index, w.Day, lapsed))
            {
                Tells(st, w, k);
                return DemandOutcome.Talked;
            }
            k.State = KnowerState.Done;
            k.NextDemand = 0;
            if (!lapsed)
            {
                w.Contacted(p);
                w.Change(p, 0f, -WealthCatalogue.DemandNoAffection, 0f);
            }
            w.Log("Wealth check (" + p.Name + " lets it go after a no): they are done: PASS");
            return DemandOutcome.LetGo;
        }
    }
}
