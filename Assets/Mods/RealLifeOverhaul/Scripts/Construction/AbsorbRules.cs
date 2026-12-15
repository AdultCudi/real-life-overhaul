using System;

namespace RealLifeOverhaul.Construction
{
    /// <summary>Why the player cannot buy a rival builder now. The order is the order the reasons are given in.</summary>
    public enum AbsorbWhy
    {
        None = 0,       // it can be bought
        Option = 1,     // the option is off
        Session = 2,    // a Going Public session: no company is bought there
        NoCompany = 3,  // the player has no company founded
        Yours = 4,      // the builder is the player's already
        PartOf = 5,     // the builder belongs to another builder
        Field = 6,      // the deal would leave the city under four independent builders
        Cash = 7        // not enough cash for the price
    }

    /// <summary>
    /// Buying one of the city's eight builders whole (docs/features/construction.md, "Buying a rival builder"), game-free and checked offline
    /// (EconomyCheck/AbsorbChecks.cs): the price (its worth in the construction game less the land it holds, a quarter over), the keep a firm of
    /// the player's costs a day, the sites it can run, the competition rule that keeps four builders independent, and who owns whom. Money is
    /// at today's prices (<c>prices</c> in thousandths of the start's, as <see cref="LandMarketRules.Means"/>). COST: nothing per frame; a few
    /// multiplications on a press or the day's pass; nothing allocated.
    /// </summary>
    public static class AbsorbRules
    {
        public const int PremiumBp = 2500;        // a quarter over book: the premium a rival tycoon's takeover asks (RivalCatalogue.TakeoverPremiumBp), so one rule for buying a company
        public const int BookDays = 200;          // days of an office's value a crew is worth: the least a builder's book is (a land rich builder is never nearly free)
        public const int KeepDayPerCrew = 190;    // money a day for each crew: an idle crew's share of the yard, the office and the cover
        public const int KeepEvery = 7;           // days between two payments of the keep: the day's number is a multiple of this
        public const int CrewsPerSite = 2;        // a firm runs one site for each two crews, one at the least
        public const int FieldLeast = 4;          // builders that stay independent at the least, so every quote and tender has a winner
        public const int PriceRound = 1000;       // the price is rounded down to a thousand

        // Who owns a builder, as the save keeps it (RivalFile.Owner).
        public const int Free = 0;                // independent
        public const int Player = 1;              // the player's firm
        public const int FirstBuilder = 2;        // 2 + n: part of builder n's group (rivals buying rivals)

        /// <summary>The owner a builder's group has when builder <paramref name="buyer"/> owns it.</summary>
        public static int OwnerOfBuilder(int buyer) => FirstBuilder + buyer;

        /// <summary>The builder an owner number stands for, -1 when it is free or the player's.</summary>
        public static int BuilderOf(int owner) => owner >= FirstBuilder ? owner - FirstBuilder : -1;

        /// <summary>An owner number as it may be read: 0 free, 1 the player, 2 to 2 + builders - 1 a builder's; anything else is free.</summary>
        public static int Clamp(int owner, int builders) => owner == Player || (owner >= FirstBuilder && owner < FirstBuilder + builders) ? owner : Free;

        /// <summary>
        /// A builder's book: its worth in the construction game less the land and developments it holds (they stay with its development arm), never
        /// under what its crews are worth (<see cref="BookDays"/> days of the office value of each).
        /// </summary>
        public static long Book(long worth, long landHeld, int crews, int prices)
        {
            long floor = (long)Math.Max(1, crews) * BuildCatalogue.OfficeDayPerCrew * BookDays * Math.Max(1, prices) / 1000L;
            return Math.Max(Math.Max(0L, worth) - Math.Max(0L, landHeld), floor);
        }

        /// <summary>The price of a builder with this book: a quarter over it, rounded down to a thousand, a thousand at the least.</summary>
        public static long Price(long book)
        {
            long price = Math.Max(0L, book) * (10000 + PremiumBp) / 10000L;
            return Math.Max(PriceRound, price / PriceRound * PriceRound);
        }

        /// <summary>The price of a builder bought with the firms it owns: one price for the group, each firm's own summed.</summary>
        public static long GroupPrice(long[] prices, int count)
        {
            long sum = 0L;
            for (int i = 0; prices != null && i < count && i < prices.Length; i++)
            {
                sum += Math.Max(0L, prices[i]);
            }
            return sum;
        }

        /// <summary>The keep of a firm of so many crews, money a day.</summary>
        public static long KeepDay(int crews, int prices) => (long)Math.Max(0, crews) * KeepDayPerCrew * Math.Max(1, prices) / 1000L;

        /// <summary>What the keep comes to on a day it is paid: a week of days.</summary>
        public static long KeepPaid(int crews, int prices) => KeepDay(crews, prices) * KeepEvery;

        /// <summary>True on a day the keep is paid.</summary>
        public static bool KeepDue(int day) => day > 0 && day % KeepEvery == 0;

        /// <summary>The sites a firm of so many crews can run at once.</summary>
        public static int ArmSites(int crews) => Math.Max(1, Math.Max(0, crews) / CrewsPerSite);

        /// <summary>The builders left independent when <paramref name="removed"/> more are taken out of the <paramref name="free"/> there are.</summary>
        public static int FieldAfter(int free, int removed) => Math.Max(0, free - Math.Max(0, removed));

        /// <summary>
        /// Why the player cannot buy a builder now, or <see cref="AbsorbWhy.None"/>: the option, a session, no company, the builder the player's
        /// already or another's, the field (<paramref name="free"/> independent builders, <paramref name="removed"/> the deal takes out), the cash.
        /// </summary>
        public static AbsorbWhy Why(bool optionOn, bool session, bool founded, int owner, int free, int removed, long cash, long price)
        {
            if (!optionOn)
            {
                return AbsorbWhy.Option;
            }
            if (session)
            {
                return AbsorbWhy.Session;
            }
            if (!founded)
            {
                return AbsorbWhy.NoCompany;
            }
            if (owner == Player)
            {
                return AbsorbWhy.Yours;
            }
            if (owner != Free)
            {
                return AbsorbWhy.PartOf;
            }
            if (FieldAfter(free, removed) < FieldLeast)
            {
                return AbsorbWhy.Field;
            }
            return cash < price ? AbsorbWhy.Cash : AbsorbWhy.None;
        }

        /// <summary>The text key of a refusal's words (the answers); null for none.</summary>
        public static string WhyKey(AbsorbWhy why)
        {
            switch (why)
            {
                case AbsorbWhy.Option: return "reallife_bld_answer_absorb_option";
                case AbsorbWhy.Session: return "reallife_bld_answer_absorb_session";
                case AbsorbWhy.NoCompany: return "reallife_bld_answer_absorb_no_company";
                case AbsorbWhy.Yours: return "reallife_bld_answer_absorb_yours";
                case AbsorbWhy.PartOf: return "reallife_bld_answer_absorb_part_of";
                case AbsorbWhy.Field: return "reallife_bld_answer_absorb_field";
                case AbsorbWhy.Cash: return "reallife_bld_answer_no_money";
                default: return null;
            }
        }
    }
}
