using System.Collections.Generic;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>What money has done between the player and one person of the cast: the window their gifts add up in, and how they lean on the player for more.</summary>
    public sealed class PersonWealth
    {
        public int Person;       // the social cast's index
        public int Start;        // the first day of the gift window (0: none yet)
        public int AffDone;      // tenths of a point of affection the window's gifts have given
        public int TrustDone;    // ... of trust
        public int Gifts;        // gifts taken in all (it also seeds the lines, so the same gift twice is not said twice)
        public int LastGift;     // the day of the last gift taken
        public int LastTier;     // ... and its tier
        public int Hints;        // times they have texted a hint for a lavish gift
        public int HintDue;      // the first day their next hint may be sent (0: none waits)
        public int HintTier;     // the tier the hint is about
        public int Nos;          // times the player said no to a hint
        public int PaidYes;      // times they took money to make time for the player (appended by stage two)
        public int PaidDay;      // the day of the last time
        public int ExpectsUntil; // the last day they say "not for free" (0: they do not)
    }

    /// <summary>Where one night's secret stands.</summary>
    public enum KnowerState
    {
        Silent = 0,    // they know and have been paid nothing: they may talk of their own accord
        Hushed = 1,    // paid: they hold their tongue until the day on the record
        Talked = 2,    // it is out
        Done = 3       // let go, or the last payment taken, or too long ago to matter: nothing more comes of it
    }

    /// <summary>The other person of a night the player had while taken, which only the two of them know, and what has been paid to keep it so.</summary>
    public sealed class WealthKnower
    {
        public int Person;       // the social cast's index
        public int Since;        // the day of the night
        public KnowerState State;
        public int Paid;         // payments taken in all
        public int LastPaid;     // the day of the last
        public int LastPrice;    // ... and its sum, today's whole money when it was paid
        public int NextDemand;   // the first day they may come back for more (0: they will not)
        public int AskedDay;     // the day the player's last offer was turned down (0: none)
        public int HushUntil;    // the last day a payment holds
        public int Demand;       // the sum they are asking now (0: no ask waits)
        public int DemandDay;    // the day they asked
    }

    /// <summary>A rival tycoon's secret: when they next think of paying for one, and when one that did not hold comes out.</summary>
    public sealed class WealthRival
    {
        public int Tycoon;       // 0 to 2
        public int NextLook;     // the first day they may think of it
        public int TalkDay;      // the day a secret that did not hold comes out (0: none); the paper prints it the morning after
        public int Paid;         // what they paid for it, today's whole money
    }

    /// <summary>
    /// Wealth in the save, game-free. The seed is chosen once a save and kept: every temper and every answer comes from it, so a reload of the same day gives the same answer. Parts
    /// this version does not know (a later stage's) are kept as they were read and written back.
    /// </summary>
    public sealed class WealthState
    {
        public int Seed;                 // chosen once a save (0: not yet)
        public int LastDay;              // the last day the director's day pass was made for
        public int LastAsk;              // the day of the last ask that used the player's one offer (0: none): one in 14 days over the whole cast
        public int LastTalk;             // the day of the last time somebody's talk reached the player's name (stage two)
        public readonly List<PersonWealth> People = new List<PersonWealth>(16);
        public readonly List<WealthKnower> Knowers = new List<WealthKnower>(4);
        public readonly List<WealthRival> Rivals = new List<WealthRival>(3);
        public readonly List<string> Kept = new List<string>(2);   // parts of the line this version does not know, as read

        /// <summary>The record of the night a person knows of, or null.</summary>
        public WealthKnower KnowerOf(int person)
        {
            for (int i = 0; i < Knowers.Count; i++)
            {
                if (Knowers[i].Person == person)
                {
                    return Knowers[i];
                }
            }
            return null;
        }

        public WealthRival RivalOf(int tycoon, bool create)
        {
            for (int i = 0; i < Rivals.Count; i++)
            {
                if (Rivals[i].Tycoon == tycoon)
                {
                    return Rivals[i];
                }
            }
            if (!create || tycoon < 0 || tycoon >= WealthCatalogue.TycoonsMost)
            {
                return null;
            }
            var r = new WealthRival { Tycoon = tycoon };
            Rivals.Add(r);
            return r;
        }

        public PersonWealth PersonOf(int person, bool create)
        {
            for (int i = 0; i < People.Count; i++)
            {
                if (People[i].Person == person)
                {
                    return People[i];
                }
            }
            if (!create || People.Count >= WealthCatalogue.PeopleMost)
            {
                return null;
            }
            var g = new PersonWealth { Person = person };
            People.Add(g);
            return g;
        }
    }
}
