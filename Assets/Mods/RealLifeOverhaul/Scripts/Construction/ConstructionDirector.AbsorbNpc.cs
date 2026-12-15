using System;
using System.Globalization;
using UI.Notification;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The city's builders buying each other (<see cref="AbsorbRules"/>, docs/features/construction.md, "Builders buying builders"): the day's pass looks, from the
    /// save's seed and the day, at whether one independent builder with the cash buys another; the player is told of the talks, has seven days to buy the target
    /// first, and hears of the deal. A deal closed leaves the target part of the buyer's group (it stops bidding, quoting and trading land as an independent), the buyer
    /// known for its work too and standing a little higher, and a listed target leaves the stock market through the same bridge the player's purchase uses. Never in a
    /// Going Public session, never with the option off, never a builder the player owns, never touching anything of the player's. Nothing per frame: one look every
    /// thirty days, a comparison on each other day.
    /// </summary>
    public sealed partial class ConstructionDirector
    {
        private readonly int[] _npcOwners = new int[BuildCatalogue.RivalCount];
        private readonly long[] _npcCash = new long[BuildCatalogue.RivalCount];
        private readonly long[] _npcPrice = new long[BuildCatalogue.RivalCount];

        // The day's pass: talks under way go on, close or fall through; otherwise the day may be a look at a deal.
        private void AbsorbDay(int day)
        {
            if (_state == null || GoingPublic.InSession)
            {
                return;   // never a deal in a session: the builders are the same eight on every machine
            }
            if (!Settings.ConstructionAbsorb)
            {
                if (_state.Talking)
                {
                    Logger?.Info("Construction: the option to buy builders went off, so the talks of " + BuilderName(_state.TalkBuyer) + " and " + BuilderName(_state.TalkTarget) + " lapse.");
                    _state.EndTalk();
                    Changed();
                }
                return;
            }
            if (_state.Talking)
            {
                TalksDay(day);
                return;
            }
            if (AbsorbRules.NpcLook(day, _state.NextAbsorbDay, _state.AbsorbDeals, false))
            {
                Look(day, false);
            }
        }

        /// <summary>The talks under way as they are for the player to read: the buyer, the target and the day the deal closes; false when none is on (or the builders are not independent).</summary>
        public bool TalkNow(out int buyer, out int target, out int closes)
        {
            buyer = _state != null ? _state.TalkBuyer : -1;
            target = _state != null ? _state.TalkTarget : -1;
            closes = _state != null ? _state.TalkCloses : 0;
            return _state != null && AbsorbOn() && _state.Talking && _state.Rivals[buyer].Owner == AbsorbRules.Free && _state.Rivals[target].Owner == AbsorbRules.Free;
        }

        /// <summary>The talks in words for the Rivals page: who would buy whom and the day the deal closes; empty when none are on.</summary>
        internal string TalkWords()
        {
            return TalkNow(out int buyer, out int target, out int closes)
                ? ConstructionText.T("reallife_bld_row_talks", "buyer", BuilderName(buyer), "target", BuilderName(target), "day", ConstructionText.Day(closes)) : string.Empty;
        }

        // One look at whether a builder buys another: the draw is the rules' (seed and day alone); a deal starts the talks.
        private bool Look(int day, bool quiet)
        {
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                _npcOwners[r] = _state.Rivals[r].Owner;
                _npcCash[r] = RivalCash(r);
                _npcPrice[r] = OnePrice(r);
            }
            bool deal = AbsorbRules.NpcDraw(_state.Seed, day, _npcOwners, _npcCash, _npcPrice, out int buyer, out int target);
            _state.NextAbsorbDay = AbsorbRules.NpcNextLook(day);
            if (!deal)
            {
                Changed();
                return false;
            }
            TalksBegin(buyer, target, day, quiet);
            return true;
        }

        // True when the builders' talks, deals and lapses are told: the player has founded the company (without one they cannot buy anything, as the tender notices go).
        private bool TalksTold() => _state.Firm.Founded > 0;

        /// <summary>True when the Rivals page may say anything of the builders' talks: the same gate the notice and the paper have (a company founded), so a player without one reads none.</summary>
        internal bool TalksShown() => _state != null && TalksTold();

        // The talks begin: the player is told, and has the days of the talks to buy the target first.
        private void TalksBegin(int buyer, int target, int day, bool quiet)
        {
            _state.TalkBuyer = buyer;
            _state.TalkTarget = target;
            _state.TalkCloses = day + AbsorbRules.NpcTalksDays;
            string who = BuilderName(buyer);
            if (!quiet && TalksTold())   // the word of talks says "buy it first": it is for a player who has a company to buy with
            {
                Tell(NotificationType.Info, "reallife_bld_notice_npc_talks", who, BuildCatalogue.RivalKeys[target], TabRivals, target + 1, AbsorbRules.NpcTalksDays);
                Paper("reallife_bld_paper_npc_talks", who, AbsorbRules.NpcTalksDays, BuilderName(target));
            }
            Logger?.Info("Construction: " + who + " is in talks to buy " + BuilderName(target) + " on day " + day + "; the deal closes on day " + _state.TalkCloses + ".");
            if (Verbose)
            {
                Logger?.Info("Construction check (builders' talks): " + who + " and " + BuilderName(target) + " from day " + day + " to day " + _state.TalkCloses + ", the buyer's cash "
                             + _npcCash[buyer].ToString(CultureInfo.InvariantCulture) + " against the target's price " + _npcPrice[target].ToString(CultureInfo.InvariantCulture) + ": PASS.");
            }
            Changed();
        }

        // The talks' day: they close, fall through (the player bought one of the two meanwhile, the field would be too small) or go on.
        private void TalksDay(int day, bool quiet = false)
        {
            int buyer = _state.TalkBuyer, target = _state.TalkTarget;
            NpcEnd end = AbsorbRules.NpcEnds(day, _state.TalkCloses, Settings.ConstructionAbsorb, _state.Rivals[buyer].Owner, _state.Rivals[target].Owner, _state.FreeCount());
            if (end == NpcEnd.Closes)
            {
                TalksClose(buyer, target, day, quiet);
            }
            else if (end == NpcEnd.Lapses)
            {
                TalksLapse(buyer, target, day, quiet);
            }
        }

        // The deal done: the target is part of the buyer's group, the buyer a little higher in standing and known for its work too; a listed target leaves the market.
        private void TalksClose(int buyer, int target, int day, bool quiet)
        {
            RivalFile t = _state.Rivals[target], b = _state.Rivals[buyer];
            t.Owner = AbsorbRules.OwnerOfBuilder(buyer);
            t.OwnerDay = day;
            t.Paid = 0L;
            b.Reputation = FirmRules.Moved(b.Reputation, AbsorbRules.NpcStanding);
            _state.AbsorbDeals++;
            _state.EndTalk();
            _state.NextAbsorbDay = AbsorbRules.NpcNextDeal(_state.Seed, day);
            string who = BuilderName(buyer), what = BuilderName(target);
            if (!quiet)
            {
                BuilderTaken(target);   // the stock market hears of it: a listed builder of its own leaves at its last price
                if (TalksTold())
                {
                    Tell(NotificationType.Info, "reallife_bld_notice_npc_done", who, BuildCatalogue.RivalKeys[target], TabRivals, target + 1);
                    Paper("reallife_bld_paper_npc_done", who, 0, what);
                }
            }
            Logger?.Info("Construction: " + who + " bought " + what + " on day " + day + "; " + Field() + " builder(s) stay independent; the next look on day " + _state.NextAbsorbDay + ".");
            if (Verbose)
            {
                Logger?.Info("Construction check (builders' deal): " + who + " owns " + what + ", the field at " + _state.FreeCount() + ", deals " + _state.AbsorbDeals + " of " + AbsorbRules.NpcMost
                             + ", the buyer known for " + _state.AlsoOf(buyer) + " too: PASS.");
            }
            Changed();
        }

        // The talks fell through: nothing changes hands, and the next look is a month away.
        private void TalksLapse(int buyer, int target, int day, bool quiet)
        {
            string who = BuilderName(buyer), what = BuilderName(target);
            _state.EndTalk();
            _state.NextAbsorbDay = AbsorbRules.NpcNextLook(day);
            if (!quiet && AbsorbOn() && TalksTold())
            {
                // one of the two bought by the player in the talks' days is the player's now: the notice says so and never that neither is bought
                bool yours = _state.Rivals[buyer].Owner == AbsorbRules.Player || _state.Rivals[target].Owner == AbsorbRules.Player;
                Tell(NotificationType.Info, yours ? "reallife_bld_notice_npc_lapsed_yours" : "reallife_bld_notice_npc_lapsed", who, BuildCatalogue.RivalKeys[target], TabRivals, target + 1);
            }
            Logger?.Info("Construction: the talks of " + who + " to buy " + what + " fell through on day " + day + ".");
            if (Verbose)
            {
                Logger?.Info("Construction check (builders' talks): " + who + " and " + what + " fell through, nothing bought: PASS.");
            }
            Changed();
        }
    }
}
