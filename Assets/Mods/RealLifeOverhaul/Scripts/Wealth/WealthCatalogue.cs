using System;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>What a person does with money offered to them. Saved by nothing: a verdict is worked out each time from who the person is.</summary>
    public enum WealthVerdict
    {
        Takes = 0,       // they take it, and what it was offered for is done
        Declines = 1,    // politely: nothing taken, nothing lost
        Offended = 2,    // nothing taken, warmth lost, a quarrel on file
        Exposes = 3      // offended, and they talk
    }

    /// <summary>What money is offered for. The number is the order of <see cref="WealthCatalogue"/>'s tables: add at the end.</summary>
    public enum WealthKind
    {
        MoodRefusal = 0,   // money for somebody whose rough day says no to plans
        BusyRefusal = 1,   // money for somebody with no free hour
        Hush = 2,          // money to keep a night quiet
        PaidGuest = 3      // a fee to come to a party
    }

    /// <summary>
    /// Every number of wealth, each with its unit and where it comes from. Money is whole money at the start's prices (<see cref="WealthRules.At"/> turns it into today's); a share
    /// is thousandths unless said. Game-free: EconomyCheck compiles it. The hospital's fast lane and the gifts are stage one's; the paid doors' figures are the engine's table.
    /// </summary>
    public static class WealthCatalogue
    {
        // ---- gifts
        public const int Tiers = 5;                        // flowers, a present, a fine gift, a lavish gift, a ridiculous gift
        /// <summary>What each gift costs at the start's prices: the first two are the game's own small gifts (the birthday present was 60), 1,500 is the first favour of Schemes.</summary>
        public static readonly int[] GiftPrice = { 25, 60, 250, 1500, 12000 };
        /// <summary>How close somebody must be (0 to 100, Familiarity, Affection and Trust together) before this gift is offered: nobody is bought out of a stranger.</summary>
        public static readonly int[] GiftBar = { 10, 20, 40, 55, 65 };
        /// <summary>Points of affection a gift earns before who they are bends it.</summary>
        public static readonly int[] GiftAffection = { 1, 4, 6, 8, 9 };
        /// <summary>Points of trust a gift earns before who they are bends it: the ridiculous one asks "what do you want from me".</summary>
        public static readonly int[] GiftTrust = { 0, 1, 1, 0, -1 };
        public const int GiftSpareTimes = 3;               // the dearer gifts (the fine, the lavish, the ridiculous) are shown only when the spare cash is this many times their price
        public const int GiftGrownFrom = 2;                // the first tier only grown people are offered (21 or over)
        public const int SmallBelow = 2;                   // the tiers under this are small gifts: a gold digger finds them small
        public const int RomanticThrough = 2;              // a romantic is moved by the gifts up to this tier
        public const int KindFrom = 3;                     // a kind soul is embarrassed by the gifts from this tier
        public const int GrownAge = 21;                    // years: the paid doors and the dearer gifts are for adults
        public const int WindowDays = 30;                  // days one person's gifts add up in; the window starts at the first gift
        public const int GiftAffectionMost = 10;           // points of affection all the gifts of a window give (Giving's money gives 6: a present is a smaller thing than rent)
        public const int GiftTrustMost = 3;                // ... and of trust (Giving's is 4)
        public const int OffendedAffection = 3;            // points lost when a gift is taken as an insult
        public const int ProudBarTier = 3;                 // from this tier a proud person takes money for a purchase of their favour
        public const int ProudCloseness = 70;              // ... unless they are this close
        public const int RidiculousCloseness = 80;         // the ridiculous gift insults anybody but a gold digger who is not this close
        public const int QuarrelDays = 14;                 // days a stood-up, a rude word or an unpaid loan can still be mended by a gift
        public const int MendFromTier = 1;                 // the smallest gift that can mend a quarrel: flowers cannot
        public const int MovedTenth = 15;                  // a bent gift is 15 tenths of its base (x1.5), or 5 (x0.5)
        public const int MovedHalf = 5;

        // ---- a person's temper, and the answer to money
        public const int ProudChance = 200;                // in a thousand: as Giving's pride, on a stream of its own
        public const int GreedyChance = 250;               // in a thousand, for somebody not generous and not a kind soul
        public const int Floor = 0;                        // the least odds of a yes, in a thousand
        public const int Ceiling = 950;                    // the most: nobody is certain, five in a hundred always say no
        public const int GoldDiggerBonus = 200;            // in a thousand
        public const int GreedyBonus = 150;
        public const int PaidBonus = 100;                  // a flaky person (for pay) or a careful one (for silence)
        public const int ProudPenalty = 300;
        public const int KindPenalty = 150;
        public const int CloseTurn = 60;                   // closeness from which a friend is slower to take pay for time and readier to be paid for silence
        public const int ClosePenalty = 100;
        public const int OffendBand = 100;                 // in a thousand: odds an ordinary person is insulted by money offered
        public const int OffendBandTouchy = 300;           // ... a proud or sentimental one
        /// <summary>The odds, in a thousand, before who the person is: a rough day, a busy one, silence, a guest's fee.</summary>
        public static readonly int[] Base = { 450, 300, 200, 500 };
        /// <summary>What each step adds (the offers a little, well, a lot; half, the ask, double; the fee's levels).</summary>
        public static readonly int[][] StepBonus = { new[] { 0, 150, 300 }, new[] { 0, 150, 300 }, new[] { 0, 400, 700 }, new[] { 0, 150, 300 } };
        /// <summary>The kinds money can insult somebody with: a fee for a party insults nobody (they decline).</summary>
        public static readonly bool[] CanOffend = { true, true, true, false };

        // ---- asking for more
        public const int HintTierFrom = 3;                 // a gift of this tier or more makes a greedy person lean
        public const int HintDaysLeast = 20;               // days after a gift they text a hint, at the least
        public const int HintDaysSpread = 21;              // ... and the days it may be more by (20 to 40)
        public const int HintsMost = 3;                    // hints one person ever makes
        public const int AskGapDays = 14;                  // days between two asks of the whole cast that use the player's one offer
        public const int AskHours = 48;                    // hours a hint's offer waits for the player's call
        public const int NoCostTenths = 1;                 // tenths of a point of affection every no after the first costs

        // ---- the hospital's waiting room
        public const int FastPrice = 60;                   // at the start's prices: three quarters of the visit's fee, for 20 to 35 minutes saved
        public const int FastWaitFrom = 20;                // minutes: a wait shorter than this is an appointment kept, which needs no fast lane
        public const int DeskStrictChance = 167;           // in a thousand: one day in six the desk will not hear of it

        // ---- money for somebody who says no to a plan
        public const int PaidSteps = 3;                    // the offers: a little, well, a lot
        /// <summary>What each offer costs at the start's prices: a coffee and a cinema, an evening out with drinks, a whole night.</summary>
        public static readonly int[] PaidPrice = { 50, 150, 500 };
        public const int PaidOffendAffection = 4;          // points lost when money for time is taken as an insult
        public const int PaidOffendTrust = 2;
        public const int PaidCompanyDays = 7;              // for so many days after money for their time somebody does not offer to go on after an evening
        public const int ExpectWindowDays = 30;            // a greedy person who takes money for time twice within this many days comes to expect it
        public const int ExpectDays = 45;                  // days they say "not for free" after that
        public const int TalkGapDays = 7;                  // days between two times an offended person's talk reaches the player's name
        public const int TalkDent = 2;                     // points of business standing a person's talk takes
        public const int TalkLost = 4;                     // per mille of Flare's followers lost by it
        public const int TalkGained = 0;

        // ---- money to keep a night quiet
        public const int HushShare = 15;                   // in a thousand of the spare cash: what a knower asks, so a rich player is asked more
        public const int HushAskLeast = 300;               // at the start's prices
        public const int HushAskMost = 30000;
        public static readonly int[] HushStep = { 5, 10, 20 };   // the offers, in tenths of the ask: half of it, all of it, double it
        public const int HushedDays = 120;                 // days a paid knower holds their tongue
        public const int HushRetryDays = 7;                // days after a no before the player may offer again
        public const int HushOffendAffection = 10;         // points lost when silence offered is taken as an insult
        public const int HushOffendTrust = 6;
        public const int HushOffendTalk = 500;             // in a thousand: an offended knower talks at once
        public const int KnowerDays = 40;                  // days after the night in which a knower who was not paid may talk of their own accord
        public const int KnowerTalkPerMille = 5;           // in a thousand a day: 40 days make about 18 in 100
        public const int KnowerTalkTouchy = 2;             // times that for an envious or greedy knower
        public const int KnowersMost = 24;                 // records a save keeps
        public const int DemandPaysMost = 3;               // payments in all, the first included: the last is said to be the last
        public const int DemandDaysLeast = 25;             // days after a payment a greedy knower comes back for more
        public const int DemandDaysSpread = 31;            // 25 to 55
        public const int DemandTimesTenths = 15;           // the next sum is this many tenths of the last
        public const int DemandNoTalk = 600;               // in a thousand: a refused demand is talked of at once
        public const int DemandNoAffection = 5;            // points lost when it is let go
        public const int DemandLapseTalk = 300;            // in a thousand: a demand that was never answered
        public const int DemandLapseDays = 3;              // days after which an unanswered demand has lapsed

        // ---- the rivals
        public const int TycoonsMost = 3;
        public const int RivalLookDays = 45;               // days between two times a tycoon thinks about paying for a secret
        public const int RivalLookSpread = 15;
        public const int RivalPays = 100;                  // in a thousand of the looks: they pay
        public const int RivalShare = 1;                   // in a thousand of their worth
        public const int RivalAmountLeast = 10000;         // at the start's prices
        public const int RivalAmountMost = 400000;
        public const int RivalFailDaysLeast = 10;          // days after paying that a secret that did not hold comes out
        public const int RivalFailDaysSpread = 21;

        // ---- the salts of the rolls: each decision is a stream of its own
        public const int SaltProud = 701;
        public const int SaltGreedy = 702;
        public const int SaltAnswer = 703;
        public const int SaltHint = 704;
        public const int SaltStrict = 705;
        public const int SaltLine = 706;
        public const int SaltPaid = 707;
        public const int SaltHush = 708;
        public const int SaltTalk = 709;
        public const int SaltDemand = 710;
        public const int SaltRival = 711;
        public const int SaltRivalLook = 712;
        public const int SaltRivalFail = 713;

        // ---- the save
        public const int PeopleMost = 400;                 // records a save keeps (the cast's size is far under it)

        public static int Clamp(int value, int least, int most) => value < least ? least : value > most ? most : value;

        public static long Clamp(long value, long least, long most) => value < least ? least : value > most ? most : value;
    }
}
