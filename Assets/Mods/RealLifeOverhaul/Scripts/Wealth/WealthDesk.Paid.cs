using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>What an offer of money for somebody's time came to.</summary>
    public enum PaidOutcome
    {
        Off = 0,          // the option is off or the player is a guest
        Gone = 1,         // nobody to offer it to
        NotOffered = 2,   // the door is not shown for this person (family, somebody the player is dating, under 21) or for this reason
        Takes = 3,        // they will make the time: nothing is taken yet, the plan must be made first
        Declines = 4,     // "I would rather not": nothing taken, nothing lost
        Offended = 5      // taken as an insult: nothing taken, warmth lost, a rude word remembered
    }

    /// <summary>The whole of an offer for the words and the checks.</summary>
    public struct PaidResult
    {
        public PaidOutcome Outcome;
        public WealthKind Kind;
        public int Step;
        public int Price;          // today's whole money; booked only by <see cref="WealthDesk.PaidBook"/> once the plan is made
        public bool Talked;        // an offended envious or greedy person's talk reached the player's name
        public int Affection;      // tenths of a point lost
        public int Trust;
    }

    public static partial class WealthDesk
    {
        public const string PaidKey = "reallife_transaction_wealth_paid";   // money for somebody's time, from the player's own pocket

        /// <summary>Whether the paid doors are shown for this person at all: wealth runs, they are met, not family, not somebody the player is dating, 21 or over.</summary>
        public static bool PaidShown(IWealthWorld w, SocialPerson p) => w.On && p != null && p.Met && WealthRules.Offerable(p.IsFamily, p.Together, w.Age(p));

        /// <summary>Whether this person says "not for free" to a plan now: they took money for their time twice in a month, and the window has not run out.</summary>
        public static bool Expects(WealthState st, IWealthWorld w, SocialPerson p) => PaidShown(w, p) && WealthRules.Expects(st.PersonOf(p.Index, false), w.Day);

        /// <summary>What the offer of a step costs today, whole money.</summary>
        public static int PaidPrice(IWealthWorld w, int step) => WealthRules.PaidCost(step, w.Level);

        /// <summary>Whether the spare cash holds this price (checked before a plan is made, so that a plan is never made that cannot be paid for).</summary>
        public static bool PaidCovers(IWealthWorld w, int price) => price > 0 && price <= w.Spare;

        /// <summary>What they would answer today to an offer of a step for a reason, with nothing done: the table's verdict from the one roll of the day.</summary>
        public static WealthVerdict PaidVerdict(WealthState st, IWealthWorld w, SocialPerson p, WealthKind kind, int step)
        {
            return WealthRules.Answer(kind, step, TemperOf(st, w, p), p.Traits, w.Passion(p), p.Closeness, WealthRules.PaidRoll(st.Seed, p.Index, kind, step, w.Day));
        }

        /// <summary>
        /// The player offers money to somebody who has said no to a plan (<paramref name="kind"/> is the rough day or the busy week) and they answer, by who they are, from one roll
        /// that is the same for the same day and step. Nothing is taken here: a yes is only a yes until the plan is made, and the money is booked then (<see cref="PaidBook"/>), so a
        /// plan that ends in "nowhere" costs nothing. An insulted person loses warmth, remembers a rude word, and an envious or greedy one talks, when the city knows the player and not
        /// more than once a week.
        /// </summary>
        public static PaidResult PaidAnswer(WealthState st, IWealthWorld w, SocialPerson p, WealthKind kind, int step)
        {
            step = WealthCatalogue.Clamp(step, 0, WealthCatalogue.PaidSteps - 1);
            var r = new PaidResult { Kind = kind, Step = step };
            if (!w.On)
            {
                r.Outcome = PaidOutcome.Off;
                return r;
            }
            if (p == null || !p.Met)
            {
                r.Outcome = PaidOutcome.Gone;
                return r;
            }
            if ((kind != WealthKind.MoodRefusal && kind != WealthKind.BusyRefusal) || !PaidShown(w, p))
            {
                r.Outcome = PaidOutcome.NotOffered;
                return r;
            }
            int day = w.Day;
            r.Price = PaidPrice(w, step);
            WealthTemper temper = TemperOf(st, w, p);
            WealthVerdict verdict = PaidVerdict(st, w, p, kind, step);
            if (verdict == WealthVerdict.Takes)
            {
                r.Outcome = PaidOutcome.Takes;
            }
            else if (verdict == WealthVerdict.Declines)
            {
                r.Outcome = PaidOutcome.Declines;
            }
            else
            {
                r.Outcome = PaidOutcome.Offended;
                r.Affection = -WealthCatalogue.PaidOffendAffection * 10;
                r.Trust = -WealthCatalogue.PaidOffendTrust * 10;
                w.Contacted(p);
                w.Change(p, 0f, -WealthCatalogue.PaidOffendAffection, -WealthCatalogue.PaidOffendTrust);
                w.Remember(p, MemoryCode.Rude);
                if (WealthRules.Talks(temper, p.Traits) && WealthRules.TalkReaches(w.Recognition, st.LastTalk, day))
                {
                    st.LastTalk = day;
                    r.Talked = true;
                    w.Dent(WealthCatalogue.TalkDent);
                    w.Gossip(WealthCatalogue.TalkLost, WealthCatalogue.TalkGained);
                }
            }
            w.Log("Wealth check (" + p.Name + " offered " + r.Price + " for their time, " + kind + " step " + step + " at closeness " + p.Closeness + "): " + r.Outcome
                  + (r.Talked ? ", the talk reaches the player's name" : string.Empty) + ", nothing taken yet: PASS");
            return r;
        }

        /// <summary>
        /// The plan is made: the money leaves, through the world's one money door and only from the cash over the investors' floor, and it is remembered that they took it (a greedy
        /// person who takes it twice in a month comes to expect it). False, and nothing taken, when the wallet cannot hold it by now.
        /// </summary>
        public static bool PaidBook(WealthState st, IWealthWorld w, SocialPerson p, int price)
        {
            if (!w.On || p == null || !p.Met || price <= 0 || price > w.Spare || !w.Pay(price, PaidKey))
            {
                return false;
            }
            PersonWealth g = st.PersonOf(p.Index, true);
            bool expects = false;
            if (g != null)
            {
                expects = WealthRules.PaidTook(g, TemperOf(st, w, p).Greedy, w.Day);
            }
            w.Contacted(p);
            w.Log("Wealth check (" + price + " paid to " + p.Name + " once the plan was made): "
                  + (expects ? "they will expect it now for " + WealthCatalogue.ExpectDays + " days" : "taken") + ": PASS");
            return true;
        }
    }
}
