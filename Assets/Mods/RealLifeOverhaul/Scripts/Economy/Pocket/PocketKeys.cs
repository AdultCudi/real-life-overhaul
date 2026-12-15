using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>How a booking of the mod meets the cash on you: not at all, cash only, cash first, or cash received.</summary>
    public enum PocketKind
    {
        None = 0,    // paid from and into the account, as without the layer
        Only = 1,    // cash only: refused when the pocket is short, and paid out of the pocket
        First = 2,   // the pocket pays what it holds and the account the rest: never refused
        In = 3       // a taking that lands in the pocket (and, as every taking, in the account)
    }

    /// <summary>The kinds of cash movement the Accounts page lists. The numbers are saved.</summary>
    public enum PocketMoveKind
    {
        Withdrawn = 0,   // taken at a cash machine
        PutIn = 1,       // put back at a cash machine
        Fee = 2,         // a machine's fee, from the account
        Thief = 3,       // taken by a mugger or a pickpocket
        Card = 4         // cash drawn on a card
    }

    /// <summary>
    /// The table of booking keys and what each means to the pocket. It is data: a key that is not here behaves as it always did. Game-free;
    /// EconomyCheck proves every key is a text of the mod with its label, is booked through BizBooks in the sources and is in one kind only.
    /// COST: one dictionary look-up per payment, no allocation.
    /// </summary>
    public static class PocketKeys
    {
        private static readonly Dictionary<string, PocketKind> Kinds = new Dictionary<string, PocketKind>(StringComparer.Ordinal);
        private static readonly Dictionary<string, PocketMoveKind> Moves = new Dictionary<string, PocketMoveKind>(StringComparer.Ordinal);

        /// <summary>Cash only: a coffee cart, a street snack, a chess stake and fishing bait.</summary>
        public static readonly string[] OnlyKeys =
        {
            "reallife_transaction_coffee", "reallife_transaction_snack", "reallife_transaction_chess_stake", "reallife_transaction_fishing_bait"
        };

        /// <summary>Cash first, the account for the rest: the bus, a night out, an outing's round, a gift, money for somebody's time or for a quiet night, and what a thief takes.</summary>
        public static readonly string[] FirstKeys =
        {
            "reallife_transaction_bus_fare", "reallife_transaction_drinks", "reallife_transaction_social_coffee", "reallife_transaction_social_meal",
            "reallife_transaction_social_drinks", "reallife_transaction_social_cinema", "reallife_transaction_family_outing", "reallife_transaction_mugging", "reallife_transaction_pickpocket",
            "reallife_transaction_wealth_gift", "reallife_transaction_wealth_paid", "reallife_transaction_wealth_hush"
        };

        /// <summary>What the street pays in hand, and cash drawn on a card.</summary>
        public static readonly string[] InKeys =
        {
            "reallife_transaction_job_busker", "reallife_transaction_job_vendor", "reallife_transaction_chess_win", "reallife_transaction_fishing_catch",
            "reallife_transaction_found_money", "reallife_transaction_recovered", "reallife_transaction_credit_drawn"
        };

        static PocketKeys()
        {
            Fill(OnlyKeys, PocketKind.Only);
            Fill(FirstKeys, PocketKind.First);
            Fill(InKeys, PocketKind.In);
            Moves["reallife_transaction_mugging"] = PocketMoveKind.Thief;
            Moves["reallife_transaction_pickpocket"] = PocketMoveKind.Thief;
            Moves["reallife_transaction_credit_drawn"] = PocketMoveKind.Card;
        }

        private static void Fill(string[] keys, PocketKind kind)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                Kinds[keys[i]] = kind;
            }
        }

        /// <summary>What a booking key means to the pocket; <see cref="PocketKind.None"/> for a key that is not listed or is null.</summary>
        public static PocketKind Of(string transactionKey)
        {
            return transactionKey != null && Kinds.TryGetValue(transactionKey, out PocketKind kind) ? kind : PocketKind.None;
        }

        /// <summary>The cash movement a booking is listed as, or false for one that is not listed.</summary>
        public static bool MoveOf(string transactionKey, out PocketMoveKind move)
        {
            move = PocketMoveKind.Withdrawn;
            return transactionKey != null && Moves.TryGetValue(transactionKey, out move);
        }

        /// <summary>How many keys the table holds, for the offline check.</summary>
        public static int Count => Kinds.Count;
    }
}
