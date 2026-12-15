using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The director's part for buying a rival builder whole (<see cref="AbsorbRules"/>, docs/features/construction.md, "Buying a rival builder"): who owns
    /// each of the city's eight builders (read through <see cref="Owner"/>, which is nobody's for everyone in a Going Public session and with the option
    /// off, so every machine quotes, bids and awards from the same eight builders as before), the price and the keep, the purchase signed at a builder's
    /// front desk or from the app, its news for the stock market (a listed builder leaves the market at its last price), and the keep a firm costs each
    /// seventh day. A bought builder leaves the city's tenders, quotes and land auctions. On a press and the day's pass; nothing per frame.
    /// </summary>
    public sealed partial class ConstructionDirector
    {
        private const string AbsorbKey = "reallife_transaction_bld_absorb", KeepKey = "reallife_transaction_bld_arm_keep";

        private readonly long[] _groupPrices = new long[BuildCatalogue.RivalCount];
        private readonly int[] _groupOf = new int[BuildCatalogue.RivalCount];

        /// <summary>True while rival builders may be bought and owned: the option on, and not in a Going Public session.</summary>
        internal static bool AbsorbOn() => Settings.ConstructionAbsorb && !GoingPublic.InSession;

        /// <summary>
        /// Who owns a builder now: 0 for nobody (it quotes, bids on tenders and trades land as the city's own), 1 for the player, 2 and over for another
        /// builder's group. Always 0 in a Going Public session and with the option off.
        /// </summary>
        public int Owner(int rival)
        {
            if (_state == null || rival < 0 || rival >= _state.Rivals.Length || !AbsorbOn())
            {
                return AbsorbRules.Free;
            }
            return _state.Rivals[rival].Owner;
        }

        /// <summary>True when a builder is one of the player's firms.</summary>
        public bool IsFirm(int rival) => Owner(rival) == AbsorbRules.Player;

        /// <summary>How many firms the player has.</summary>
        public int FirmCount()
        {
            int firms = 0;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                firms += IsFirm(r) ? 1 : 0;
            }
            return firms;
        }

        /// <summary>How many of the city's builders are independent now.</summary>
        public int Field()
        {
            int free = 0;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                free += Owner(r) == AbsorbRules.Free ? 1 : 0;
            }
            return free;
        }

        /// <summary>How many builders a builder owns (the ones bought by it, in a game that reads ownership: the option on, no session).</summary>
        internal int OwnedByBuilder(int buyer)
        {
            return _state != null && AbsorbOn() && buyer >= 0 && buyer < BuildCatalogue.RivalCount ? _state.OwnedBy(buyer) : 0;
        }

        /// <summary>The second speciality a builder has from the one it bought, None for none (and with the option off or in a session).</summary>
        internal Speciality Also(int buyer)
        {
            return _state != null && AbsorbOn() && buyer >= 0 && buyer < BuildCatalogue.RivalCount ? _state.AlsoOf(buyer) : Speciality.None;
        }

        /// <summary>The builders that put in no bid (a bit for each): those owned by anyone. Nought when none is.</summary>
        internal int OutMask()
        {
            int mask = 0;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                mask |= Owner(r) != AbsorbRules.Free ? 1 << r : 0;
            }
            return mask;
        }

        /// <summary>Who owns a builder in words for a tag on its row and page: "Yours" for a firm of the player's, "Part of ..." for a builder's group; empty for an independent one.</summary>
        internal string OwnerTag(int rival)
        {
            int owner = Owner(rival);
            if (owner == AbsorbRules.Player)
            {
                return ConstructionText.T("reallife_bld_rival_yours");
            }
            int buyer = AbsorbRules.BuilderOf(owner);
            return buyer >= 0 ? ConstructionText.T("reallife_bld_rival_part_of", "owner", BuilderName(buyer)) : string.Empty;
        }

        // One builder's own price: its book (its worth, less the land it holds), a quarter over.
        private long OnePrice(int rival)
        {
            long held = LandHeldBy(rival, string.Empty, out _);
            return AbsorbRules.Price(AbsorbRules.Book(RivalWorth(rival), held, BuildCatalogue.RivalCrews[rival], ConstructionGame.Prices));
        }

        // The builder and the firms it owns, into _groupOf with their own prices in _groupPrices; how many.
        private int GroupOf(int rival)
        {
            int n = 0;
            _groupOf[n] = rival;
            _groupPrices[n++] = OnePrice(rival);
            int owner = AbsorbRules.OwnerOfBuilder(rival);
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                if (r != rival && Owner(r) == owner)
                {
                    _groupOf[n] = r;
                    _groupPrices[n++] = OnePrice(r);
                }
            }
            return n;
        }

        /// <summary>
        /// What buying a builder costs (one price for it and the firms it owns) and what its keep comes to a day. False for no such builder or no
        /// company state. The same figures the Rivals page, the desk's offer and the question box show.
        /// </summary>
        public bool AbsorbQuote(int rival, out long price, out long keep)
        {
            price = 0L;
            keep = 0L;
            if (_state == null || rival < 0 || rival >= BuildCatalogue.RivalCount)
            {
                return false;
            }
            int n = GroupOf(rival);
            price = AbsorbRules.GroupPrice(_groupPrices, n);
            for (int i = 0; i < n; i++)
            {
                keep += AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[_groupOf[i]], ConstructionGame.Prices);
            }
            return true;
        }

        /// <summary>
        /// The firms that come with a builder when it is bought, because it owns them (their names, "A" or "A, B"); empty for none. The price and the keep
        /// <see cref="AbsorbQuote"/> gives are for them all together.
        /// </summary>
        public string AbsorbComes(int rival)
        {
            if (_state == null || rival < 0 || rival >= BuildCatalogue.RivalCount)
            {
                return string.Empty;
            }
            int n = GroupOf(rival);
            string names = string.Empty;
            for (int i = 1; i < n; i++)
            {
                names += (i > 1 ? ", " : string.Empty) + BuilderName(_groupOf[i]);
            }
            return names;
        }

        /// <summary>The sites a builder's crews can run at once as a firm (the Rivals page says it).</summary>
        public static int FirmSites(int rival) => AbsorbRules.ArmSites(BuildCatalogue.RivalCrews[BuildCatalogue.Clamp(rival, 0, BuildCatalogue.RivalCount - 1)]);

        /// <summary>What stands in the way of buying a builder now, as a text key; null when it can be bought.</summary>
        public string AbsorbBlock(int rival)
        {
            return AbsorbRules.WhyKey(WhyNot(rival, false));
        }

        // Why a builder cannot be bought now (AbsorbRules.Why with this save's facts); a test's purchase has the cash.
        private AbsorbWhy WhyNot(int rival, bool free)
        {
            if (_state == null || rival < 0 || rival >= BuildCatalogue.RivalCount)
            {
                return AbsorbWhy.Option;
            }
            long cash = free ? long.MaxValue : (long)Math.Floor(ConstructionGame.Cash);
            long price = AbsorbRules.GroupPrice(_groupPrices, GroupOf(rival));
            // only the builder itself is independent now: the firms it owns are out of the field already, so the deal takes one builder out of it
            return AbsorbRules.Why(Settings.ConstructionAbsorb, GoingPublic.InSession, _state.Firm.Founded > 0 || free, Owner(rival), Field(), 1, cash, price);
        }

        /// <summary>
        /// The player buys a builder whole: its price taken, it and the firms it owns the player's, it leaves the city's tenders, quotes and land
        /// auctions, a listed one leaves the stock market at its last price. A test's purchase (<paramref name="free"/>) costs nothing and
        /// tells nobody. Returns a text key: the answer, or what stood in the way.
        /// </summary>
        public string Absorb(int rival, bool free)
        {
            AbsorbWhy why = WhyNot(rival, free);
            if (why != AbsorbWhy.None)
            {
                return AbsorbRules.WhyKey(why);
            }
            int r = BuildCatalogue.Clamp(rival, 0, BuildCatalogue.RivalCount - 1);
            int n = GroupOf(r);
            long price = AbsorbRules.GroupPrice(_groupPrices, n);
            string name = BuilderName(r);
            if (!free && !ConstructionGame.Take(price, AbsorbKey, name, false))
            {
                return "reallife_bld_answer_no_money";
            }
            int day = ConstructionGame.Day;
            for (int i = 0; i < n; i++)
            {
                RivalFile f = _state.Rivals[_groupOf[i]];
                f.Owner = AbsorbRules.Player;
                f.OwnerDay = day;
                f.Paid = free ? 0L : _groupPrices[i];
            }
            Logger?.Info("Construction: the player bought " + name + (n > 1 ? " and " + (n - 1) + " firm(s) it owned" : string.Empty) + (free ? " (a test's purchase, free)" : " for " + price)
                         + "; " + Field() + " builder(s) stay independent.");
            if (!free)
            {
                for (int i = 0; i < n; i++)
                {
                    BuilderTaken(_groupOf[i]);   // the stock market hears of it: a listed builder of its own leaves at its last price
                }
                Tell(NotificationType.Success, "reallife_bld_notice_absorbed", name, null, TabRivals, r + 1);
                Paper("reallife_bld_paper_absorbed", name, n);
            }
            Changed();
            return "reallife_bld_answer_absorbed";
        }

        /// <summary>A builder the player bought, for the stock market: one of the four listed on a row of its own leaves the market (MarketDirector.TakeOverBuilder).</summary>
        internal static void BuilderTaken(int rival)
        {
            try
            {
                if (!Down("BuilderTaken"))
                {
                    ConstructionBridges.BuilderTaken?.Invoke(rival);
                }
            }
            catch (Exception e)
            {
                Faulty("BuilderTaken", e);
            }
        }

        /// <summary>The keep of one firm for a whole week: its crews' share of the yard, office and cover, seven days of it.</summary>
        public long KeepOf(int rival) => AbsorbRules.KeepPaid(BuildCatalogue.RivalCrews[BuildCatalogue.Clamp(rival, 0, BuildCatalogue.RivalCount - 1)], ConstructionGame.Prices);

        // The day's pass: at the end of each week (a day that is a multiple of seven) each firm of the player's costs its keep for the days it was theirs in it, a running
        // cost the game's loan interest way (it goes on whether or not the cash is there). A pass that lands after a gap books the weeks it passed, once; one inside a week none.
        private void FirmsKeepDay(int day, int before)
        {
            if (!AbsorbOn() || _state.Firm.Founded <= 0)
            {
                return;
            }
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                if (!IsFirm(r))
                {
                    continue;
                }
                int days = AbsorbRules.KeepDaysOwed(_state.Rivals[r].OwnerDay, before, day);
                if (days <= 0)
                {
                    continue;
                }
                long keep = AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices) * days;
                ConstructionGame.Force(keep, KeepKey, BuilderName(r), true);
                if (Verbose)
                {
                    Logger?.Info("Construction check (firm's keep): " + BuilderName(r) + " cost " + keep.ToString(CultureInfo.InvariantCulture) + " for " + days + " day(s) to day " + day + ": PASS.");
                }
            }
        }

        /// <summary>What the player's firms are worth to the company's books: what was paid for them.</summary>
        public long FirmsWorth()
        {
            long worth = 0L;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                worth += IsFirm(r) ? _state.Rivals[r].Paid : 0L;
            }
            return worth;
        }

        /// <summary>What the player's firms cost a day in keep, all together.</summary>
        public long FirmsKeepDay()
        {
            long keep = 0L;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                keep += IsFirm(r) ? AbsorbRules.KeepDay(BuildCatalogue.RivalCrews[r], ConstructionGame.Prices) : 0L;
            }
            return keep;
        }
    }
}
