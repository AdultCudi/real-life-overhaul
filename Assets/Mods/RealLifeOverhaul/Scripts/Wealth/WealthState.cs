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
        public readonly List<PersonWealth> People = new List<PersonWealth>(16);
        public readonly List<string> Kept = new List<string>(2);   // parts of the line this version does not know, as read ("k:...")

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
