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

    /// <summary>How the talks of two builders stand on a day.</summary>
    public enum NpcEnd
    {
        Waiting = 0,   // the talks go on
        Closes = 1,    // the deal is done today
        Lapses = 2     // the talks fall through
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
        public const int MarkupPermille = 60;     // a firm's price: the plans' estimate and this much for its overhead (less SpecialCostPermille on its speciality's work)

        // Builders buying builders (the city's side of the deal, never in a session): the first look, the days between looks, the days to the next deal, the talks, the most deals, the cash asked.
        public const int NpcFirstDay = 120;       // no deal is struck before this day of the game
        public const int NpcLookEvery = 30;       // days between two looks at whether a deal is struck
        public const int NpcDealLeast = 180;      // days after a deal before the next look, at the least
        public const int NpcDealMost = 300;       // days after a deal before the next look, at the most
        public const int NpcTalksDays = 7;        // days between the word of the talks and the deal closing
        public const int NpcMost = 2;             // deals in a save, at the most
        public const int NpcCashPermille = 1500; // the buyer's cash against the target's price: one and a half times
        public const int NpcChancePermille = 350; // a look with a buyer and a target to hand strikes a deal in this many in 1000
        public const int NpcStanding = 2;         // the standing a builder gains for each builder it owns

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

        /// <summary>
        /// The days of keep a firm bought on <paramref name="ownerDay"/> owes on the pass of <paramref name="day"/>, the last pass having run for <paramref name="before"/>:
        /// the days it was the player's inside the weeks that ended on a multiple of <see cref="KeepEvery"/> since then. A firm bought just before a week's end owes
        /// the days it was held, never the week; a pass that lands after a gap owes every week it passed, once; a pass inside a week owes nothing.
        /// </summary>
        public static int KeepDaysOwed(int ownerDay, int before, int day)
        {
            int end = Math.Max(0, day) / KeepEvery * KeepEvery, begin = Math.Max(0, before) / KeepEvery * KeepEvery;
            return Math.Max(0, end - Math.Max(begin, Math.Max(0, ownerDay)));
        }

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

        /// <summary>
        /// What a firm of the player's asks for a contract: the plans' estimate and <see cref="MarkupPermille"/> for its overhead, a little less (the speciality's
        /// saving, <see cref="BuildCatalogue.SpecialCostPermille"/>) on the work it is known for, never under ten. At cost: no client's margin and no builder's.
        /// </summary>
        public static long ArmPrice(long estimate, bool special)
        {
            long permille = 1000L + MarkupPermille - (special ? BuildCatalogue.SpecialCostPermille : 0);
            return Math.Max(10L, Math.Max(0L, estimate) * permille / 1000L);
        }

        /// <summary>
        /// A firm's bid for a contract of the player's, as the quotes read it: its price at cost (<see cref="ArmPrice"/>), the usual days of the site's hours (a firm
        /// has no fast option and draws no luck: the same bid every look), the client's score of it (<paramref name="value"/> what the work is worth to a client).
        /// </summary>
        public static TenderBid ArmBid(int rival, long estimate, long value, int usualDays, bool special, int reputation)
        {
            long price = ArmPrice(estimate, special);
            int days = Math.Max(1, usualDays);
            return new TenderBid { Bidder = rival, Price = price, Days = days, Score = TenderRules.Score(price, value, days, days, reputation, special) };
        }

        /// <summary>The floors the company can bid for and give out: its own licence's, or the best licence among its firms' when that is more.</summary>
        public static int FloorsReach(int own, int bestFirm) => Math.Max(own, bestFirm);

        /// <summary>The standing a builder wanders towards that its group adds: so much for each builder it owns.</summary>
        public static int StandingOf(int owned) => Math.Max(0, owned) * NpcStanding;

        /// <summary>The day the next look at a deal falls, after a look that struck none.</summary>
        public static int NpcNextLook(int day) => day + NpcLookEvery;

        /// <summary>The day the next look at a deal falls after a deal closed: a gap of <see cref="NpcDealLeast"/> to <see cref="NpcDealMost"/> days, drawn from the save's seed and the day.</summary>
        public static int NpcNextDeal(int seed, int day)
        {
            return day + BuildRandom.Of(seed, day, 311).Range(NpcDealLeast, NpcDealMost + 1);
        }

        /// <summary>True when the day's pass should look at whether two builders strike a deal: no talks under way, deals left, past the first day, the look's day come.</summary>
        public static bool NpcLook(int day, int nextLook, int deals, bool talking)
        {
            return !talking && deals < NpcMost && day >= NpcFirstDay && day >= nextLook;
        }

        /// <summary>The cash a buyer must have to buy a builder at this price: one and a half times it.</summary>
        public static long NpcCashAsked(long price) => Math.Max(0L, price) * NpcCashPermille / 1000L;

        /// <summary>
        /// The draw of the day's look: whether a builder buys another, and which. Buyers and targets are independent builders (<paramref name="owners"/> 0) that own
        /// none (no builder's number is anyone's owner), the buyer with cash at least <see cref="NpcCashAsked"/> of the target's price, and the field must stay at
        /// <see cref="FieldLeast"/> or more. From the save's seed and the day alone, the same on every machine and every run. False for no deal.
        /// </summary>
        public static bool NpcDraw(int seed, int day, int[] owners, long[] cash, long[] price, out int buyer, out int target)
        {
            buyer = -1;
            target = -1;
            int n = owners != null ? Math.Min(BuildCatalogue.RivalCount, Math.Min(owners.Length, Math.Min(cash != null ? cash.Length : 0, price != null ? price.Length : 0))) : 0;
            int free = 0;
            for (int i = 0; i < n; i++)
            {
                free += owners[i] == Free ? 1 : 0;
            }
            if (FieldAfter(free, 1) < FieldLeast)
            {
                return false;
            }
            int pairs = 0;
            for (int b = 0; b < n; b++)
            {
                for (int t = 0; t < n; t++)
                {
                    pairs += NpcPair(owners, cash, price, n, b, t) ? 1 : 0;
                }
            }
            BuildRandom random = BuildRandom.Of(seed, day, 307);
            if (pairs == 0 || !random.Chance(NpcChancePermille))
            {
                return false;
            }
            int pick = random.Range(0, pairs);
            for (int b = 0; b < n; b++)
            {
                for (int t = 0; t < n; t++)
                {
                    if (NpcPair(owners, cash, price, n, b, t) && pick-- == 0)
                    {
                        buyer = b;
                        target = t;
                        return true;
                    }
                }
            }
            return false;
        }

        // A builder b that may buy a builder t: both independent, the two different, neither owning any builder, the buyer's cash enough for the target's price.
        private static bool NpcPair(int[] owners, long[] cash, long[] price, int n, int b, int t)
        {
            if (b == t || owners[b] != Free || owners[t] != Free)
            {
                return false;
            }
            for (int i = 0; i < n; i++)
            {
                if (owners[i] == OwnerOfBuilder(b) || owners[i] == OwnerOfBuilder(t))
                {
                    return false;
                }
            }
            return cash[b] >= NpcCashAsked(price[t]);
        }

        /// <summary>How the talks of two builders stand on a day: still on, to close, or fallen through (the player bought one of them, the option went off, the field would be too small).</summary>
        public static NpcEnd NpcEnds(int day, int closes, bool optionOn, int buyerOwner, int targetOwner, int free)
        {
            if (!optionOn || buyerOwner != Free || targetOwner != Free || FieldAfter(free, 1) < FieldLeast)
            {
                return NpcEnd.Lapses;
            }
            return day >= closes ? NpcEnd.Closes : NpcEnd.Waiting;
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
