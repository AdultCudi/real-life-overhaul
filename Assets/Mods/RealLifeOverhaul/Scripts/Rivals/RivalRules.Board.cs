using System;

namespace RealLifeOverhaul.Rivals
{
    /// <summary>What one rivals' day did to the player's claim on a tycoon's board.</summary>
    public enum BoardEvent
    {
        None = 0,
        Ready = 1,      // the stake has stood long enough today: the seat can be asked
        Lost = 2        // a seat held fell with the stake (it was sold under the least, or the holding left the market)
    }

    /// <summary>
    /// The rivals' rules, part: a seat on a tycoon's board. The player who holds at least <see cref="RivalCatalogue.BoardBp"/> of a tycoon's holding for
    /// <see cref="RivalCatalogue.BoardWaitDays"/> rivals' days in a row may ask for a seat; while it is held the tycoon starts no move and every move of theirs
    /// aimed at the player that is announced or running is ended. A seat falls with the stake, and the board then keeps its doors shut for
    /// <see cref="RivalCatalogue.BoardRestDays"/>. Game-free: the stake comes in as shares, what the market holds is the director's to read. Cost: a few
    /// comparisons per tycoon on the rivals' day, a walk over the moves kept when a seat is taken; nothing per frame, nothing allocated.
    /// </summary>
    public static partial class RivalRules
    {
        /// <summary>The player's share of a holding in basis points (what the market's own disclosure counts a stake by).</summary>
        public static int BoardHeldBp(long held, long shares)
        {
            return Markets.BlockRules.StakeBp(held, shares);
        }

        /// <summary>A share in basis points as whole tenths of a per cent, never rounded up: a stake of 4.97 per cent is written 4.9, so one short of what a seat
        /// asks never reads as enough.</summary>
        public static int ShareTenths(int bp)
        {
            return Math.Max(0, bp) / 10;
        }

        /// <summary>A tycoon the player sits on the board of, with the option on: they make no move.</summary>
        public static bool Seated(RivalFile f, Tycoon t, RivalWorld w)
        {
            return w != null && w.Board && t != null && t.Seated;
        }

        /// <summary>The stake has stood long enough on a day, the board's doors are open, and no seat is held yet.</summary>
        public static bool BoardClaimable(Tycoon t, int day)
        {
            return t != null && t.Active && t.BoardDay < 0 && t.BoardSince >= 0 && day - t.BoardSince >= RivalCatalogue.BoardWaitDays && day >= t.BoardRestUntil;
        }

        /// <summary>The first day the seat can be asked, if the stake stays: after the week of waiting and the board's rest, whichever is later. A stake not yet seen by a day pass
        /// (bought after today's pass) starts its run at tomorrow's.</summary>
        public static int BoardOpenDay(Tycoon t, int day)
        {
            int waited = (t.BoardSince >= 0 ? t.BoardSince : day + 1) + RivalCatalogue.BoardWaitDays;
            return Math.Max(waited, t.BoardRestUntil);
        }

        /// <summary>
        /// Why the seat cannot be asked for now (None: it can). <paramref name="heldBp"/> is the player's stake today; with the option off a tycoon who is
        /// out, or a holding that is not listed, there is no seat to ask for.
        /// </summary>
        public static RivalWhy BoardWhy(RivalFile f, int tycoon, int heldBp, bool listed, int day, bool on)
        {
            if (!on || f == null || tycoon < 0 || tycoon >= f.Tycoons.Length || !f.Tycoons[tycoon].Active)
            {
                return RivalWhy.Out;
            }
            Tycoon t = f.Tycoons[tycoon];
            if (!listed)
            {
                return RivalWhy.NoHolding;
            }
            if (t.BoardDay >= 0)
            {
                return RivalWhy.BoardHeld;
            }
            if (day < t.BoardRestUntil)
            {
                return RivalWhy.BoardClosed;
            }
            if (heldBp < RivalCatalogue.BoardBp)
            {
                return RivalWhy.BoardShort;
            }
            return t.BoardSince >= 0 && day - t.BoardSince >= RivalCatalogue.BoardWaitDays ? RivalWhy.None : RivalWhy.BoardWait;
        }

        /// <summary>
        /// One tycoon on one rivals' day, once: the run of days the stake has stood, a seat lost with it. <paramref name="lastDay"/> is the last day played before
        /// today (what the first of a run is told against). With the option off a run and a seat are dropped without a rest: nothing of it counts.
        /// </summary>
        public static BoardEvent BoardWatch(RivalFile f, int tycoon, long held, long shares, bool listed, int day, int lastDay, bool on)
        {
            if (f == null || tycoon < 0 || tycoon >= f.Tycoons.Length)
            {
                return BoardEvent.None;
            }
            Tycoon t = f.Tycoons[tycoon];
            if (!t.Active || !on)
            {
                t.BoardSince = -1;
                t.BoardDay = -1;
                return BoardEvent.None;
            }
            bool enough = listed && BoardHeldBp(held, shares) >= RivalCatalogue.BoardBp;
            if (t.BoardDay >= 0)
            {
                if (enough)
                {
                    return BoardEvent.None;
                }
                BoardLose(t, day, listed);
                return BoardEvent.Lost;
            }
            if (!enough)
            {
                t.BoardSince = -1;
                return BoardEvent.None;
            }
            bool was = BoardClaimable(t, lastDay);
            if (t.BoardSince < 0)
            {
                t.BoardSince = day;
            }
            return !was && BoardClaimable(t, day) ? BoardEvent.Ready : BoardEvent.None;
        }

        /// <summary>A seat gone: the run starts again, and after a sale the board shuts its doors for its rest (not when the holding simply left the market).</summary>
        public static void BoardLose(Tycoon t, int day, bool rest)
        {
            t.BoardDay = -1;
            t.BoardSince = -1;
            if (rest)
            {
                t.BoardRestUntil = day + RivalCatalogue.BoardRestDays;
            }
        }

        /// <summary>
        /// The seat taken, its checks (<see cref="BoardWhy"/>) already made: the player sits on the board, and every move of the tycoon's aimed at the player that is
        /// announced or running ends (<see cref="RivalMoveState.Stopped"/>, as an outbid ends one). Returns the note, and in <paramref name="stopped"/> how many ended.
        /// A claim in court, a block held, a bid open and an offer in a chat are other features' and stay.
        /// </summary>
        public static RivalCounterNote TakeBoard(RivalFile f, int tycoon, int day, out int stopped)
        {
            stopped = 0;
            if (f == null || tycoon < 0 || tycoon >= f.Tycoons.Length || !f.Tycoons[tycoon].Active)
            {
                return null;
            }
            Tycoon t = f.Tycoons[tycoon];
            t.BoardDay = day;
            t.BoardSince = t.BoardSince >= 0 ? t.BoardSince : day;
            t.CounterDay[(int)RivalCounter.Board] = day;
            int first = 0;
            for (int i = 0; i < f.Moves.Count; i++)
            {
                RivalMove m = f.Moves[i];
                if (m.Tycoon == tycoon && m.Live && RivalCatalogue.Hostile[(int)m.Kind])
                {
                    m.State = RivalMoveState.Stopped;
                    stopped++;
                    first = first == 0 ? m.Id : first;
                }
            }
            return Note(f, tycoon, RivalCounter.Board, day, 0, first);
        }
    }
}
