using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>What cash on you says to the player, for <see cref="Pocket.Notice"/> to put in words (the director turns each into a notification).</summary>
    public enum PocketNote
    {
        Seeded,    // the first pocket was filled (a: the pocket)
        Short,     // a cash-only spend was refused (a: the price)
        Stolen     // a thief took cash (a: what, b: what is left in the pocket)
    }

    /// <summary>What one booking meant to the pocket, kept between <see cref="Pocket.Enter"/> and <see cref="Pocket.Leave"/>.</summary>
    public struct PocketBooking
    {
        public bool Live;
        public PocketKind Kind;
        public string Key;
        public long Have;    // the pocket the player really had before the booking
        public long Cost;    // whole money paid (a payment), rounded up
        public long Gain;    // whole money received (a taking), rounded down
    }

    /// <summary>The three figures the Banks and Finance rows show, in whole money.</summary>
    public struct PocketReadout
    {
        public bool Active;
        public long Pocket;    // cash on you
        public long Free;      // free in the account: neither in the pocket nor held for investors
        public long Held;      // held for the player's investors
        public long Account;   // the whole account, as the top bar shows it
    }

    /// <summary>
    /// Cash on you, the one place every caller asks: a marked part of the game's one wallet, never moved out of it. <see cref="BizBooks"/> calls
    /// <see cref="Enter"/> and <see cref="Leave"/> around every booking (a cash-only payment the pocket cannot make is refused, the pocket pays or
    /// receives what its kind says); the street spends ask <see cref="Allows"/> first; thieves take <see cref="Carried"/>. With the option off or no
    /// save loaded <see cref="Active"/> is false and every call answers as the game does without the layer. The game is reached only through the
    /// delegates the director and the wiring set, so the rules run in the offline checker. COST: a bool and one dictionary look-up per payment,
    /// no allocation; nothing per frame.
    /// </summary>
    public static class Pocket
    {
        private static PocketState _state;
        private static float _noticeAt = float.MinValue;

        /// <summary>The option (and the economy it needs) is on. Set by the director.</summary>
        public static Func<bool> Enabled;

        /// <summary>The wallet, the game's one number. Set by the director.</summary>
        public static Func<float> Money;

        /// <summary>The game day. Set by the director.</summary>
        public static Func<int> Today;

        /// <summary>Real seconds, for the gap between two notices. Set by the director.</summary>
        public static Func<float> Clock;

        /// <summary>What the investors' floor holds back of the wallet, whole money (Wiring/PocketLinks); null: nothing.</summary>
        public static Func<long> Floor;

        /// <summary>Says something to the player. Set by the director.</summary>
        public static Action<PocketNote, long, long> Notice;

        /// <summary>One self-check line for the log (Developer diagnostics). Set by the director.</summary>
        public static Action<string> Check;

        /// <summary>True while the layer is on for the save in play: the booking hook, the spends and the thieves all read it.</summary>
        public static bool Active => _state != null && Enabled != null && Enabled();

        /// <summary>The state in play, for the pages; null while none is loaded.</summary>
        public static PocketState State => _state;

        public static void Attach(PocketState state)
        {
            _state = state;
            _noticeAt = float.MinValue;
        }

        public static void Detach()
        {
            _state = null;
        }

        /// <summary>The wallet as whole money.</summary>
        public static long Account()
        {
            Func<float> money = Money;
            return money != null ? WholeMoney.Floor(money()) : 0L;
        }

        /// <summary>What the investors hold back of the wallet, whole money.</summary>
        public static long Held()
        {
            Func<long> floor = Floor;
            return floor != null ? Math.Max(0L, floor()) : 0L;
        }

        /// <summary>
        /// The pocket the player really has, and the saved figure brought down to it: a fall of the wallet (rent, a rejoin, a merged wallet) lowers
        /// the pocket for good, so a later rise does not give it back. Zero while the layer is off.
        /// </summary>
        public static long Settle()
        {
            if (_state == null)
            {
                return 0L;
            }
            long have = PocketRules.Effective(_state.Pocket, Account(), Held());
            _state.Pocket = have;
            return have;
        }

        /// <summary>What the player carries: the pocket while the layer is on, nothing otherwise (a caller that wants the account when it is off says so).</summary>
        public static long Carried => Active ? Settle() : 0L;

        /// <summary>The three figures and the account, for a page. <see cref="PocketReadout.Active"/> false when the layer is off.</summary>
        public static PocketReadout Read()
        {
            var r = new PocketReadout();
            if (!Active)
            {
                return r;
            }
            r.Active = true;
            r.Account = Account();
            r.Held = Held();
            r.Pocket = Settle();
            r.Free = PocketRules.Free(r.Account, r.Held, r.Pocket);
            return r;
        }

        /// <summary>
        /// The pocket's part of "can this be paid": true with the layer off or for a key that is not cash only (the caller still asks the wallet, as it
        /// always did); for a cash-only key, whether the pocket holds the price. A refusal is always said (<paramref name="told"/> true, so the caller keeps its
        /// own "cannot afford" toast to itself): its callers act on a press of the player's, never on a frame, so each press that is refused is told why.
        /// </summary>
        public static bool Allows(long price, string key, out bool told)
        {
            told = false;
            if (!Active || PocketKeys.Of(key) != PocketKind.Only)
            {
                return true;
            }
            if (Settle() >= price)
            {
                return true;
            }
            told = true;
            Raise(price, key, true);
            return false;
        }

        /// <summary>
        /// Says the refusal of a cash-only spend whose caller refused it itself (the chess stake, the fishing bait): the price and the nearest machine, as <see cref="Allows(long, string, out bool)"/>
        /// does. False, and nothing said, with the layer off or for a key that is not cash only.
        /// </summary>
        public static bool Tell(long price, string key)
        {
            if (!Active || PocketKeys.Of(key) != PocketKind.Only)
            {
                return false;
            }
            Raise(price, key, true);
            return true;
        }

        /// <summary>
        /// The line to keep in the save. The pocket is brought down to the wallet only while the layer is on: with the option off (or no machine to take cash out
        /// at) the line is kept as the player left it and is not read, so switching it back on finds the pocket as it was.
        /// </summary>
        public static string Keep()
        {
            if (_state == null)
            {
                return null;
            }
            if (Active)
            {
                Settle();
            }
            return PocketStore.Write(_state);
        }

        /// <summary>As <see cref="Allows(long, string, out bool)"/> and silent: for a caller that says its own refusal.</summary>
        public static bool Holds(long price, string key)
        {
            return !Active || PocketKeys.Of(key) != PocketKind.Only || Settle() >= price;
        }

        /// <summary>Before a booking. True: refuse it (a cash-only payment, not forced, the pocket cannot make). Otherwise <paramref name="booking"/> is for <see cref="Leave"/>.</summary>
        public static bool Enter(float amount, string key, bool force, out PocketBooking booking)
        {
            booking = default;
            if (!Active)
            {
                return false;
            }
            PocketKind kind = PocketKeys.Of(key);
            long have = Settle();
            booking = new PocketBooking { Live = true, Kind = kind, Key = key, Have = have, Cost = PocketRules.CostOf(amount), Gain = PocketRules.GainOf(amount) };
            if (PocketRules.Refuses(kind, have, booking.Cost, force))
            {
                booking.Live = false;
                Raise(booking.Cost, key, false);
                return true;
            }
            return false;
        }

        /// <summary>After a booking the game took (<paramref name="booked"/>): the pocket pays what its kind says, or receives.</summary>
        public static void Leave(in PocketBooking booking, bool booked)
        {
            if (!booked || !booking.Live || _state == null)
            {
                return;
            }
            long paid = PocketRules.FromPocket(booking.Kind, booking.Have, booking.Cost);
            long gained = booking.Kind == PocketKind.In ? booking.Gain : 0L;
            _state.Pocket = booking.Have - paid + gained;
            if (PocketKeys.MoveOf(booking.Key, out PocketMoveKind move) && (booking.Cost > 0L || booking.Gain > 0L))
            {
                _state.Add(Today != null ? Today() : 0, move, move == PocketMoveKind.Thief ? booking.Cost : booking.Gain);
            }
        }

        /// <summary>
        /// A request at a cash machine for <paramref name="asked"/>. The rules judge it first; when given with a fee, <paramref name="charge"/> books the fee from the account
        /// and a fee that cannot be booked (or none to book it with) refuses the request as short, with nothing changed. Given: the pocket grows, the day's sum and the
        /// movements (the sum, and the fee) are kept. Refused: nothing changes and the verdict says why. The wallet itself is never moved by the sum.
        /// </summary>
        public static Withdrawal Withdraw(long asked, long fee, Func<long, bool> charge = null)
        {
            if (!Active)
            {
                return new Withdrawal { Verdict = WithdrawVerdict.Short, Asked = asked, Fee = fee };
            }
            long have = Settle(), money = Account(), held = Held();
            int today = Today != null ? Today() : 0;
            long taken = PocketRules.TakenOn(_state.Day, _state.Taken, today);
            Withdrawal w = PocketRules.Withdraw(asked, have, money, held, taken, Prices.At(PocketCatalogue.DayLimit), fee, Prices.At(PocketCatalogue.Least));
            if (w.Verdict == WithdrawVerdict.Ok && w.Fee > 0L && (charge == null || !charge(w.Fee)))
            {
                w.Verdict = WithdrawVerdict.Short;   // the fee could not be taken from the account: nothing was given
                w.Pocket = have;
                w.Taken = taken;
            }
            if (w.Verdict == WithdrawVerdict.Ok)
            {
                _state.Pocket = w.Pocket;
                _state.Day = today;
                _state.Taken = w.Taken;
                _state.Add(today, PocketMoveKind.Withdrawn, asked);
                NoteFee(w.Fee);
            }
            Check?.Invoke("Pocket check (withdraw): asked " + asked + ", " + w.Verdict + ", fee " + w.Fee + ", pocket " + have + " to " + w.Pocket + " of an account of " + money
                          + " with " + held + " held: " + (w.Pocket <= PocketRules.Effective(w.Pocket, money, held) ? "PASS" : "FAIL"));
            return w;
        }

        /// <summary>The fee a machine charged, listed with the movements (the fee is booked by the caller of <see cref="Withdraw"/>).</summary>
        private static void NoteFee(long fee)
        {
            if (_state != null && fee > 0L)
            {
                _state.Add(Today != null ? Today() : 0, PocketMoveKind.Fee, fee);
            }
        }

        /// <summary>Puts cash back into the account: up to <paramref name="asked"/> and never more than the pocket. Returns what was put in; 0 for nothing.</summary>
        public static long Deposit(long asked)
        {
            if (!Active)
            {
                return 0L;
            }
            long have = Settle();
            long put = PocketRules.Deposit(asked, have);
            if (put > 0L)
            {
                _state.Pocket = have - put;
                _state.Add(Today != null ? Today() : 0, PocketMoveKind.PutIn, put);
            }
            Check?.Invoke("Pocket check (deposit): asked " + asked + ", put in " + put + ", pocket " + have + " to " + _state.Pocket + ": " + (put <= have ? "PASS" : "FAIL"));
            return put;
        }

        /// <summary>The first pocket of a save with the layer on: the start's, never over what the account is free to give. False when it was filled already.</summary>
        public static bool Seed()
        {
            if (_state == null || _state.Seeded)
            {
                return false;
            }
            _state.Pocket = PocketRules.Seed(Prices.At(PocketCatalogue.Start), Account(), Held());
            _state.Seeded = true;
            Check?.Invoke("Pocket check (seed): a pocket of " + _state.Pocket + " from an account of " + Account() + " with " + Held() + " held: "
                          + (_state.Pocket <= Account() - Held() ? "PASS" : "FAIL"));
            if (!_state.Told)
            {
                _state.Told = true;
                Notice?.Invoke(PocketNote.Seeded, _state.Pocket, 0L);
            }
            return true;
        }

        /// <summary>Tells the player a thief took cash from the pocket (<paramref name="taken"/> of it).</summary>
        public static void Stolen(long taken)
        {
            if (taken > 0L && Active)
            {
                Notice?.Invoke(PocketNote.Stolen, taken, Settle());
            }
        }

        // The refusal of a booking is said once in a while (a caller that tries again every frame must not say it every frame); a press the player made is always told.
        private static void Raise(long price, string key, bool always)
        {
            float now = Clock != null ? Clock() : 0f;
            bool say = always || Clock == null || now - _noticeAt >= PocketCatalogue.NoticeGap || now < _noticeAt;
            if (say)
            {
                _noticeAt = now;
                Notice?.Invoke(PocketNote.Short, price, 0L);
            }
            Check?.Invoke("Pocket check (cash only): " + key + " for " + price + " refused, " + Settle() + " on you" + (say ? string.Empty : " (said a moment ago)") + ": PASS");
        }
    }
}
