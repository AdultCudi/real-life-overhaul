using UI.Notification;

namespace RealLifeOverhaul.Rivals
{
    /// <summary>
    /// The rivals, part: a seat on a tycoon's board (<see cref="RivalRules.BoardWatch"/>). Once on each rivals' day, before the rules, the player's stake in each tycoon's
    /// holding is read from the market (<see cref="RivalBridges.Holding"/>), the run of days it has stood and a seat lost with it are kept, and the notices are told. The
    /// seat itself is taken on a click on the tycoon's page, in the game's own question, and costs nothing. Per frame: nothing. Once a day: three reads of the market's
    /// holdings and a few comparisons. On a click: one read and a walk over the moves kept.
    /// </summary>
    public sealed partial class RivalDirector
    {
        // The day's pass, once: the player's stake in each holding against the seat's least. Run after the holdings are read and before the rules announce a move, so the day's
        // draw already knows the seats.
        private void BoardPass(int day)
        {
            bool on = _world.Board;
            for (int i = 0; i < _file.Tycoons.Length; i++)
            {
                Tycoon t = _file.Tycoons[i];
                bool listed = HoldingShares(i, out long held, out long _, out long shares, out int _);
                BoardEvent seen = RivalRules.BoardWatch(_file, i, held, shares, listed, day, _file.SettledDay, on);
                TycoonDef d = t.Def;
                if (seen == BoardEvent.Ready)
                {
                    RivalGame.Tell(NotificationType.Info, "reallife_rival_note_board_ready", RivalText.Data("rival", d.Name, "holding", d.Holding), _openPage);
                    Logger?.Info("Rivals: the player's stake in " + d.Holding + " has stood since day " + t.BoardSince + ": the seat on " + d.Name + "'s board can be asked.");
                }
                else if (seen == BoardEvent.Lost)
                {
                    // Sold under the least: the board shuts for its rest. The holding gone from the market: no rest, and the text says so.
                    RivalGame.Tell(NotificationType.Warning, listed ? "reallife_rival_note_board_lost" : "reallife_rival_note_board_gone",
                        RivalText.Data("rival", d.Name, "holding", d.Holding, "needed", RivalText.Percent(RivalCatalogue.BoardBp),
                            "days", RivalCatalogue.BoardRestDays.ToString()), _openPage);
                    Logger?.Info("Rivals: the player's stake in " + d.Holding + " is under " + RivalCatalogue.BoardBp + " bp: the seat on " + d.Name + "'s board is gone"
                        + (listed ? ", and the board is closed to them until day " + t.BoardRestUntil : " (the holding is not on the market)") + ".");
                }
                if (Verbose && on && t.Active && (t.BoardSince >= 0 || t.BoardDay >= 0))
                {
                    int bp = listed ? RivalRules.BoardHeldBp(held, shares) : 0;
                    bool live = SeatedWithLiveMove(t);
                    Logger?.Info("Rivals check (board seat, " + d.Name + ", day " + day + "): holds " + bp + " bp of the " + RivalCatalogue.BoardBp + " the seat needs, "
                        + (t.BoardDay >= 0 ? "seated since day " + t.BoardDay : "the stake has stood since day " + t.BoardSince) + ", "
                        + (t.BoardDay >= 0 && live ? "a hostile move of theirs is still live" : "no hostile move of theirs live under a seat") + ": "
                        + (t.BoardDay >= 0 ? (bp >= RivalCatalogue.BoardBp && !live ? "PASS" : "the seat does not fit the stake or a move is live") : "PASS"));
                }
            }
        }

        // A seated tycoon has a hostile move of the rules' own still announced or running (a test's move is the player's own asking and does not count).
        private bool SeatedWithLiveMove(Tycoon t)
        {
            for (int i = 0; i < _file.Moves.Count; i++)
            {
                RivalMove m = _file.Moves[i];
                if (m.Tycoon == t.Index && m.Live && !m.Test && RivalCatalogue.Hostile[(int)m.Kind])
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Whether the seat on a tycoon's board can be asked for now (None: it can), and the player's stake in their holding in basis points. Read from the market on a
        /// click or when the page is written, never per frame.
        /// </summary>
        public RivalWhy BoardQuote(int tycoon, out int heldBp)
        {
            heldBp = 0;
            if (!Running || _resting || Save == null || tycoon < 0 || tycoon >= _file.Tycoons.Length)
            {
                return RivalWhy.Out;
            }
            bool listed = HoldingShares(tycoon, out long held, out long _, out long shares, out int _);
            heldBp = listed ? RivalRules.BoardHeldBp(held, shares) : 0;
            return RivalRules.BoardWhy(_file, tycoon, heldBp, listed, Save.Day, Settings.RivalsBoard);
        }

        /// <summary>Where the player stands on a tycoon's board in one line for the tycoon's page; empty when there is nothing to say (the option off, the holding not listed).</summary>
        public string BoardLine(int tycoon)
        {
            RivalWhy why = BoardQuote(tycoon, out int heldBp);
            if (why == RivalWhy.Out || why == RivalWhy.NoHolding)
            {
                return string.Empty;
            }
            Tycoon t = _file.Tycoons[tycoon];
            return RivalText.BoardLine(why, heldBp, why == RivalWhy.BoardClosed ? t.BoardRestUntil : RivalRules.BoardOpenDay(t, Save.Day));
        }

        // The seat taken, after the player said yes: free. Null when done; otherwise the key of the sentence saying why not.
        private string TakeBoard(int tycoon, int day)
        {
            RivalWhy why = BoardQuote(tycoon, out int _);
            if (why != RivalWhy.None)
            {
                return RivalText.WhyKey(why);
            }
            TycoonDef d = _file.Tycoons[tycoon].Def;
            RivalCounterNote note = RivalRules.TakeBoard(_file, tycoon, day, out int stopped);
            if (note == null)
            {
                return RivalText.WhyKey(RivalWhy.Out);
            }
            Released(null);   // (the customers a stopped outlet or price war took and the buildings' premium are written back now)
            RivalGame.Tell(NotificationType.Success, stopped > 0 ? RivalText.CounterDoneKey(RivalCounter.Board) : "reallife_rival_done_board_quiet",
                RivalText.Data("rival", d.Name, "holding", d.Holding, "needed", RivalText.Percent(RivalCatalogue.BoardBp), "count", stopped.ToString()), _openPage);
            Logger?.Info("Rivals: the player took a seat on " + d.Name + "'s board (" + d.Holding + ") on day " + day + ", " + stopped + " move(s) of theirs called off"
                + (note.Move > 0 ? ", the first of them move " + note.Move : string.Empty) + ".");
            return null;
        }
    }
}
