using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>What a request at a cash machine comes to.</summary>
    public enum WithdrawVerdict
    {
        Ok,          // given
        TooSmall,    // under the least a machine gives
        OverDay,     // over what the machine gives in a day
        Held,        // the account has it but part of it is held for the player's investors
        Short        // the account has not got it
    }

    /// <summary>The answer to a withdrawal: the verdict and, when it was given, the figures after it. All whole money.</summary>
    public struct Withdrawal
    {
        public WithdrawVerdict Verdict;
        public long Asked;
        public long Fee;        // charged to the account as well as the sum
        public long Pocket;     // the pocket after (the pocket as it was when refused)
        public long Taken;      // taken today after (as it was when refused)
        public long Room;       // left to take today after (when over the day: what could still be taken)
    }

    /// <summary>
    /// The rules of cash on you, in whole money and game-free (checked offline). The pocket is a marked part of the account: the one
    /// wallet is never moved, so what the player really carries is the pocket the mod keeps, held down to the account less what the
    /// investors' floor holds back. A fall of the account (rent, a rejoin, a merged wallet) can never leave the pocket larger than the
    /// money there is, and a rise never grows it. COST: arithmetic.
    /// </summary>
    public static class PocketRules
    {
        /// <summary>The pocket the player really has: what is kept, never over the account less the investors' part, never under nothing.</summary>
        public static long Effective(long stored, long money, long floor)
        {
            long room = Math.Max(0L, money - Math.Max(0L, floor));
            return Math.Max(0L, Math.Min(stored, room));
        }

        /// <summary>What the account can give that is neither in the pocket nor held for investors.</summary>
        public static long Free(long money, long floor, long pocket)
        {
            return Math.Max(0L, money - Math.Max(0L, floor) - Math.Max(0L, pocket));
        }

        /// <summary>The pocket of a first day: the start, never over what the account is free to give.</summary>
        public static long Seed(long start, long money, long floor)
        {
            return Math.Max(0L, Math.Min(start, Free(money, floor, 0L)));
        }

        /// <summary>What was taken at the machines on a day: the saved sum if it is of that day, else nothing.</summary>
        public static long TakenOn(int savedDay, long savedTaken, int today)
        {
            return savedDay == today ? Math.Max(0L, savedTaken) : 0L;
        }

        /// <summary>
        /// A request for <paramref name="asked"/> at a machine. <paramref name="pocket"/> is the pocket as it really is, <paramref name="money"/> the account
        /// as a whole and <paramref name="floor"/> the investors' part of it. The fee is paid from the account as well, so it must be there too.
        /// </summary>
        public static Withdrawal Withdraw(long asked, long pocket, long money, long floor, long takenToday, long limit, long fee, long least)
        {
            pocket = Math.Max(0L, pocket);
            takenToday = Math.Max(0L, takenToday);
            fee = Math.Max(0L, fee);
            var w = new Withdrawal { Asked = asked, Fee = fee, Pocket = pocket, Taken = takenToday, Room = Math.Max(0L, limit - takenToday) };
            if (asked < Math.Max(1L, least))
            {
                w.Verdict = WithdrawVerdict.TooSmall;
                return w;
            }
            if (asked > w.Room)
            {
                w.Verdict = WithdrawVerdict.OverDay;
                return w;
            }
            bool wraps = asked > long.MaxValue - fee;   // the sum and its fee together are more than any account can hold
            long needed = wraps ? long.MaxValue : asked + fee;
            if (wraps || needed > Math.Max(0L, money - pocket))
            {
                w.Verdict = WithdrawVerdict.Short;
                return w;
            }
            if (needed > Free(money, floor, pocket))
            {
                w.Verdict = WithdrawVerdict.Held;
                return w;
            }
            w.Verdict = WithdrawVerdict.Ok;
            w.Pocket = pocket + asked;
            w.Taken = takenToday + asked;
            w.Room = Math.Max(0L, limit - w.Taken);
            return w;
        }

        /// <summary>What is put back from the pocket into the account: the sum asked but never more than the pocket; nothing for an empty pocket or no ask.</summary>
        public static long Deposit(long asked, long pocket)
        {
            return asked <= 0L || pocket <= 0L ? 0L : Math.Min(asked, pocket);
        }

        /// <summary>The whole money a payment of <paramref name="amount"/> (negative) costs: rounded up, so a price in cents is never part-paid.</summary>
        public static long CostOf(float amount)
        {
            if (!(amount < 0f))
            {
                return 0L;
            }
            double cost = Math.Ceiling(-(double)amount);
            return cost >= long.MaxValue ? long.MaxValue : (long)cost;
        }

        /// <summary>The whole money a taking of <paramref name="amount"/> brings: rounded down, nothing for a payment.</summary>
        public static long GainOf(float amount)
        {
            if (!(amount > 0f))
            {
                return 0L;
            }
            double gain = Math.Floor((double)amount);
            return gain >= long.MaxValue ? long.MaxValue : (long)gain;
        }

        /// <summary>True when a booking of this kind is refused: cash only, not forced, and the pocket cannot pay it.</summary>
        public static bool Refuses(PocketKind kind, long pocket, long cost, bool force)
        {
            return kind == PocketKind.Only && !force && cost > 0L && pocket < cost;
        }

        /// <summary>What the pocket pays of a cost: all of it if it can, else what it holds, for cash only and cash first; nothing for the rest.</summary>
        public static long FromPocket(PocketKind kind, long pocket, long cost)
        {
            return (kind == PocketKind.Only || kind == PocketKind.First) && cost > 0L ? Math.Min(Math.Max(0L, pocket), cost) : 0L;
        }

        /// <summary>A thief's share while the pocket is what they take: the old share times <see cref="PocketCatalogue.TheftTimes"/>, never over the most.</summary>
        public static float TheftShare(float share)
        {
            return Math.Min(PocketCatalogue.TheftMostShare, Math.Max(0f, share) * PocketCatalogue.TheftTimes);
        }

        /// <summary>What a thief takes of the cash carried: the share of it between the least and the most (both at today's prices), in fives, never over what is carried.</summary>
        public static long Theft(long carried, float share, long least, long most)
        {
            if (carried <= 0L)
            {
                return 0L;
            }
            double raw = Math.Max((double)least, Math.Min((double)most, carried * (double)share));
            long amount = (long)Math.Round(raw / 5.0, MidpointRounding.AwayFromZero) * 5L;
            return Math.Max(0L, Math.Min(amount, carried));
        }
    }
}
