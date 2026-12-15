using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>Who somebody is where money is concerned: fixed for the person by the save's seed and their traits, never drawn at the moment of asking.</summary>
    public struct WealthTemper
    {
        public bool Proud;         // one person in five: takes money as an insult more than most
        public bool Greedy;        // a gold digger, or one who is neither generous nor a kind soul and rolls it
        public bool Sentimental;   // a kind soul or a romantic: money for company or for silence insults them more
    }

    /// <summary>
    /// The rules every money offered to a person goes by, with no game in them: who a person is (<see cref="TemperOf"/>), whether a door is shown to them at all
    /// (<see cref="Offerable"/>), the one function that decides the answer to every kind of money (<see cref="Answer"/>), and the hospital desk's day. One function for every door,
    /// so the same person answers the same way wherever they are asked. Everything is a whole number worked out from its inputs and a seed through <see cref="Roll"/>, so two machines
    /// and two loads agree. The caller reads a person's passion through the social life's own rule (SocialPassionRules.Of) and passes it in: a trait read here would be false for a
    /// person whose passion was not rolled yet. COST: a few operations a call, nothing allocated.
    /// </summary>
    public static partial class WealthRules
    {
        // ---- money at today's prices

        /// <summary>An amount written at the start's prices, at the price level (tenths of a point), in whole money.</summary>
        public static int At(int amount, int level) => (int)Math.Min(int.MaxValue / 2, (long)PriceRules.At(amount, level));

        // ---- the roll

        /// <summary>The save's own seed for the gifts' answers, from the social life's seed the save holds (the same on every load, saved or not); 0 when it has none yet.</summary>
        public static int SeedOf(int castSeed)
        {
            if (castSeed == 0)
            {
                return 0;
            }
            unchecked
            {
                int s = (int)(((uint)castSeed * 2654435761u + 40503u) & 0x7FFFFFFFu);
                return s == 0 ? 1 : s;
            }
        }

        /// <summary>
        /// A number from 0 to 999, always the same for the same save, purpose and two subjects (the mix the parties and schemes use): never the runtime's own generator, never the clock.
        /// </summary>
        public static int Roll(int seed, int purpose, int a, int b)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)purpose) * 16777619u;
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (int)(h % 1000u);
            }
        }

        // ---- who they are

        /// <summary>
        /// A person's temper. <paramref name="passion"/> is the passion as it acts (none while the passions option is off); <paramref name="traits"/> are their two traits and the rest.
        /// </summary>
        public static WealthTemper TemperOf(int seed, int personSeed, SocialTrait traits, SocialTrait passion, bool family, bool together)
        {
            bool goldDigger = (passion & SocialTrait.GoldDigger) != 0;
            bool kind = (passion & SocialTrait.KindSoul) != 0;
            bool romantic = (passion & SocialTrait.Romantic) != 0;
            return new WealthTemper
            {
                Proud = Roll(seed, WealthCatalogue.SaltProud, personSeed, 0) < WealthCatalogue.ProudChance,
                Greedy = goldDigger || ((traits & SocialTrait.Generous) == 0 && !kind && Roll(seed, WealthCatalogue.SaltGreedy, personSeed, 0) < WealthCatalogue.GreedyChance),
                Sentimental = kind || romantic || (family && together)
            };
        }

        /// <summary>
        /// Whether the paid doors (money for time, money for silence, a fee to come to a party) are shown for somebody at all: never family, never somebody the player is dating
        /// or whose partner they are (a door that can only insult is a trap), never anybody under 21.
        /// </summary>
        public static bool Offerable(bool family, bool together, int age) => !family && !together && MayBePaid(age);

        /// <summary>Paid company is for adults: 21 or over.</summary>
        public static bool MayBePaid(int age) => age >= WealthCatalogue.GrownAge;

        // ---- the answer

        /// <summary>
        /// The odds, in a thousand, that somebody takes money offered for <paramref name="kind"/> at <paramref name="step"/> (0 to 2): the kind's base and the step's bonus, bent by who
        /// they are, held to 0 to 950.
        /// </summary>
        public static int Takes(WealthKind kind, int step, WealthTemper temper, SocialTrait traits, SocialTrait passion, int closeness)
        {
            int k = WealthCatalogue.Clamp((int)kind, 0, WealthCatalogue.Base.Length - 1);
            int odds = WealthCatalogue.Base[k] + WealthCatalogue.StepBonus[k][WealthCatalogue.Clamp(step, 0, 2)];
            if ((passion & SocialTrait.GoldDigger) != 0)
            {
                odds += WealthCatalogue.GoldDiggerBonus;
            }
            if (temper.Greedy)
            {
                odds += WealthCatalogue.GreedyBonus;
            }
            bool silence = kind == WealthKind.Hush;
            if ((silence && (traits & SocialTrait.Careful) != 0) || (!silence && (traits & SocialTrait.Flaky) != 0))
            {
                odds += WealthCatalogue.PaidBonus;
            }
            if (temper.Proud)
            {
                odds -= WealthCatalogue.ProudPenalty;
            }
            if ((passion & SocialTrait.KindSoul) != 0)
            {
                odds -= WealthCatalogue.KindPenalty;
            }
            if (closeness >= WealthCatalogue.CloseTurn && (kind == WealthKind.MoodRefusal || kind == WealthKind.BusyRefusal))
            {
                odds -= WealthCatalogue.ClosePenalty;
            }
            else if (closeness >= WealthCatalogue.CloseTurn && silence)
            {
                odds += WealthCatalogue.ClosePenalty;
            }
            return WealthCatalogue.Clamp(odds, WealthCatalogue.Floor, WealthCatalogue.Ceiling);
        }

        /// <summary>The odds, in a thousand, that money offered insults somebody instead of being declined: none for a kind that only ever takes or declines.</summary>
        public static int OffendBand(WealthKind kind, WealthTemper temper)
        {
            if (!WealthCatalogue.CanOffend[WealthCatalogue.Clamp((int)kind, 0, WealthCatalogue.CanOffend.Length - 1)])
            {
                return 0;
            }
            return temper.Proud || temper.Sentimental ? WealthCatalogue.OffendBandTouchy : WealthCatalogue.OffendBand;
        }

        /// <summary>
        /// What somebody does with money offered for <paramref name="kind"/>: under the odds of <see cref="Takes"/> they take it, in the next band they are offended, else they decline.
        /// An offended envious or greedy person, offered money for their silence, talks. <paramref name="roll"/> is 0 to 999.
        /// </summary>
        public static WealthVerdict Answer(WealthKind kind, int step, WealthTemper temper, SocialTrait traits, SocialTrait passion, int closeness, int roll)
        {
            int takes = Takes(kind, step, temper, traits, passion, closeness);
            if (roll < takes)
            {
                return WealthVerdict.Takes;
            }
            if (roll < takes + OffendBand(kind, temper))
            {
                return kind == WealthKind.Hush && (temper.Greedy || (traits & SocialTrait.Envious) != 0) ? WealthVerdict.Exposes : WealthVerdict.Offended;
            }
            return WealthVerdict.Declines;
        }

        // ---- the hospital's desk

        /// <summary>What the hospital's fast lane costs today, whole money.</summary>
        public static int FastPrice(int level) => At(WealthCatalogue.FastPrice, level);

        /// <summary>Whether the desk will not hear of it today: one day in six, the same all day however often the desk is clicked.</summary>
        public static bool DeskStrict(int seed, int day) => Roll(seed, WealthCatalogue.SaltStrict, day, 0) < WealthCatalogue.DeskStrictChance;

        /// <summary>
        /// Whether the fast lane is put to the player: the wait is a real one (an appointment kept is seen within minutes), the desk is not strict today, and the wallet holds the
        /// visit's fee as well as the price and the investors' floor.
        /// </summary>
        public static bool FastOffered(int seed, int day, int minutes, long fee, long price, long money, long reserved)
        {
            return minutes >= WealthCatalogue.FastWaitFrom && price > 0 && !DeskStrict(seed, day) && FastCovers(money, reserved, fee, price);
        }

        /// <summary>Whether the cash over the investors' floor holds the visit's fee and the fast lane's price: asked when the question is put and again at the yes.</summary>
        public static bool FastCovers(long money, long reserved, long fee, long price) => money - Math.Max(0L, reserved) >= Math.Max(0L, fee) + price;
    }
}
