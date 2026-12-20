using System;
using UI.Notification;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// Part of the market director: the player's trading bots, and what they do told once the frame's work is done. Never
    /// sent in a Going Public session; their trades move prices as the player's do. Nothing per frame.
    /// </summary>
    public sealed partial class MarketDirector
    {
        private int _botsSelling = -1;          // with the option off: bots still selling the player's company's shares
        private DividendTally _paid;            // dividends paid since the player was last told, for one notification

        // Once a second with the option off every bot is let go, its shares the player's own; one holding the player's own
        // company's shares sells them up by its founder's rules first.
        private void BotsSecond()
        {
            if (Settings.MarketsBots || _engine.State.Bots.Count == 0 || Behind || _engine.Held)
            {
                _botsSelling = Settings.MarketsBots ? -1 : _botsSelling;
                return;
            }
            int selling = 0;
            bool changed = false;
            for (int i = _engine.State.Bots.Count - 1; i >= 0; i--)
            {
                Bot b = _engine.State.Bots[i];
                if (_engine.Dismiss(b.Firm, out BotWhy why))
                {
                    changed = true;
                }
                else if (why == BotWhy.OwnShares && b.Status != BotStatus.SellingUp)
                {
                    changed |= _engine.SellUp(b.Firm, out _);
                }
                selling += why == BotWhy.OwnShares ? 1 : 0;
            }
            if (selling != _botsSelling)
            {
                _botsSelling = selling;
                changed = true;
                Logger?.Info("Stock market: trading bots switched off; every bot was let go and what it held is the player's own now"
                             + (selling > 0 ? ", but for " + selling + " selling its shares of the player's own company first, by its founder's rules." : "."));
            }
            if (changed)
            {
                Moved();   // a bot still selling, as it was, changes nothing the app shows
            }
        }

        // Every ask of a bot needs the market running, caught up and not held after a load.
        private BotWhy BotReady()
        {
            return !Running ? BotWhy.Closed : Behind ? BotWhy.Behind : _engine.Held ? BotWhy.Held : BotWhy.None;
        }

        /// <summary>
        /// Why a rule cannot be written or changed now, None when it can: not while the market is behind the clock or plays days again after a load, as for an order. A rule written then would
        /// buy at the next open what the days before the load have shown to rise. Those written before the save go on as they did.
        /// </summary>
        public OrderWhy RuleWhy => !Running ? OrderWhy.Closed : Behind ? OrderWhy.Behind : _engine.Held ? OrderWhy.Held : OrderWhy.None;

        /// <summary>Null with the reason when it cannot be hired.</summary>
        public Bot HireBot(int firm, long capital, int size, int stop, int loss, out BotWhy why)
        {
            FinishMoment();
            why = !Settings.MarketsBots ? BotWhy.Off : BotReady();
            if (why != BotWhy.None)
            {
                return null;
            }
            try
            {
                Bot b = _engine.Hire(firm, capital, size, stop, loss, out why);
                if (b != null)
                {
                    Logger?.Info("Stock market: " + b.Def.Name + " hired with " + capital + " to trade (" + b.Size + "% a holding, stop " + b.Stop + "%, the most it may lose " + b.Loss + "%).");
                }
                Moved();
                return b;
            }
            catch (Exception e)
            {
                Fault("hiring a bot", e);
                return null;
            }
        }

        public bool SetBot(int firm, int size, int stop, int loss, out BotWhy why)
        {
            FinishMoment();
            why = BotReady();
            bool done = why == BotWhy.None && _engine.SetBot(firm, size, stop, loss, out why);
            Moved();
            return done;
        }

        public bool AddBotCapital(int firm, long amount, out BotWhy why)
        {
            return ChangeCapital(firm, amount, true, out why);
        }

        public bool TakeBotCapital(int firm, long amount, out BotWhy why)
        {
            return ChangeCapital(firm, amount, false, out why);
        }

        private bool ChangeCapital(int firm, long amount, bool add, out BotWhy why)
        {
            FinishMoment();
            why = !Settings.MarketsBots ? BotWhy.Off : BotReady();
            Bot b = why == BotWhy.None ? MarketBots.Hired(_engine.State, firm) : null;
            long worth = b != null ? MarketBots.Worth(_engine.State, b, _engine.State.Phase) : 0, cash = _engine.Wallet.Cash, mark = b != null ? b.HighWater : 0;
            bool done = why == BotWhy.None && (add ? _engine.AddCapital(firm, amount, out why) : _engine.TakeCapital(firm, amount, out why));
            if (done)
            {
                Logger?.Info("Stock market: " + amount + (add ? " added to " : " taken out of ") + b.Def.Name + "'s capital, now " + b.Capital + " (nothing sold; it stops under "
                             + MarketBots.Floor(b) + ").");
                CapitalCheck(b, add ? amount : -amount, worth, cash, mark);
            }
            Moved();
            return done;
        }

        // Developer diagnostics: capital added or taken out (negative) moved the bot's worth and high-water mark by the sum
        // and the player's cash not at all.
        private void CapitalCheck(Bot b, long amount, long worth, long cash, long mark)
        {
            if (!Verbose)
            {
                return;
            }
            long now = MarketBots.Worth(_engine.State, b, _engine.State.Phase), cashNow = _engine.Wallet.Cash;
            bool pass = now == worth + amount && cashNow == cash && b.HighWater == mark + amount;
            Logger?.Info("Stock market check (bot " + b.Def.Name + " capital " + (amount > 0 ? "added" : "taken out") + "): worth " + worth + " to " + now + " (wanted " + (worth + amount)
                         + "), the player's cash " + cash + " to " + cashNow + " (wanted the same), high-water mark " + mark + " to " + b.HighWater + ": "
                         + (pass ? "PASS" : "the bot's figures and the player's books do not agree"));
        }

        public long BotChangeLeast => Running ? _engine.BotChangeLeast : 0;

        public long BotMostOut(int firm) => Running ? _engine.BotMostOut(firm) : 0;

        public bool SellUpBot(int firm, out BotWhy why)
        {
            FinishMoment();
            why = BotReady();
            bool done = why == BotWhy.None && _engine.SellUp(firm, out why);
            Moved();
            return done;
        }

        public bool RestartBot(int firm, out BotWhy why)
        {
            FinishMoment();
            why = !Settings.MarketsBots ? BotWhy.Off : BotReady();
            bool done = why == BotWhy.None && _engine.Restart(firm, out why);
            Moved();
            return done;
        }

        public bool DismissBot(int firm, out BotWhy why)
        {
            FinishMoment();
            why = BotReady();
            bool done = why == BotWhy.None && _engine.Dismiss(firm, out why);
            Moved();
            return done;
        }

        public bool SetBotScope(int firm, BotScope scope, out BotWhy why)
        {
            FinishMoment();
            why = BotReady();
            bool done = why == BotWhy.None && _engine.SetScope(firm, scope, out why);
            Moved();
            return done;
        }

        public bool PickForBot(int firm, int stockId, bool on, out BotWhy why)
        {
            FinishMoment();
            why = BotReady();
            bool done = why == BotWhy.None && _engine.PickFor(firm, stockId, on, out why);
            Moved();
            return done;
        }

        public bool SetBotPayout(int firm, int pct, BotPayEvery every, out BotWhy why)
        {
            FinishMoment();
            why = BotReady();
            bool done = why == BotWhy.None && _engine.SetPayout(firm, pct, every, out why);
            Moved();
            return done;
        }

        public long BotCapitalLeast => Running ? _engine.BotCapitalLeast : 0;

        private void BotHeard(BotNote n)
        {
            BotFirm f = MarketBots.Firm(n.Firm);
            MarketState s = _engine != null ? _engine.State : null;
            if (f == null || s == null)
            {
                return;
            }
            Stock k = n.Stock > 0 ? s.Stock(n.Stock) : null;
            string name = k != null ? k.Name : string.Empty;
            Bot hired = MarketBots.Hired(s, n.Firm);
            if (Verbose && hired != null && n.Kind != BotNoteKind.Dividend)
            {
                // One line an event: what it did, and that its money and holdings add up to its worth.
                long worth = MarketBots.Worth(s, hired, s.Phase);
                long held = worth - hired.Cash;
                Logger?.Info("Stock market check (bot " + f.Name + ", day " + s.Day + " phase " + s.Phase + "): " + n.Kind + " " + n.A + "/" + n.B + "/" + n.C + "; worth " + worth + " = money "
                             + hired.Cash + " + " + hired.Holdings.Count + " holding(s) " + held + "; fees " + hired.Fees + ", trades " + hired.Trades + ": "
                             + (held >= 0 && (hired.Holdings.Count > 0 || held == 0) ? "PASS" : "the holdings are worth less than nothing"));
            }
            switch (n.Kind)
            {
                case BotNoteKind.Round:
                    Queue(NotificationType.Info, "reallife_mkt_bot_note_round", "firm", f.Name, "bought", n.A.ToString(), "sold", n.B.ToString(), "worth", MarketText.Money(n.C));
                    break;
                case BotNoteKind.Stop:
                    Queue(NotificationType.Warning, "reallife_mkt_bot_note_stop", "firm", f.Name, "name", name, "count", n.Qty.ToString("N0"), "stop", MarketText.Price((int)n.A),
                        "price", MarketText.Price(n.Cents));
                    break;
                case BotNoteKind.Limit:
                    Queue(NotificationType.Error, "reallife_mkt_bot_note_limit", "firm", f.Name, "worth", MarketText.Money(n.A));
                    break;
                case BotNoteKind.Statement:
                    Queue(NotificationType.Info, n.D > 0 ? "reallife_mkt_bot_note_statement_paid" : "reallife_mkt_bot_note_statement", "firm", f.Name, "worth", MarketText.Money(n.A),
                        "change", MarketText.Change((int)n.B), "count", n.Qty.ToString(), "fees", MarketText.Money(n.C), "paid", MarketText.Money(n.D));
                    break;
                case BotNoteKind.Paid:
                    Queue(NotificationType.Success, n.B > 0 ? "reallife_mkt_bot_note_paid_owed" : "reallife_mkt_bot_note_paid", "firm", f.Name, "amount", MarketText.Money(n.A),
                        "owed", MarketText.Money(n.B));
                    break;
                case BotNoteKind.Short:
                    Queue(NotificationType.Warning, "reallife_mkt_bot_note_short", "firm", f.Name, "amount", MarketText.Money(n.A));
                    break;
                case BotNoteKind.SoldUp:
                    Queue(NotificationType.Info, "reallife_mkt_bot_note_sold_up", "firm", f.Name, "worth", MarketText.Money(n.A));
                    break;
                case BotNoteKind.Payout:
                    Queue(NotificationType.Info, "reallife_mkt_bot_note_payout", "firm", f.Name, "name", name, "amount", MarketText.Money(n.A));
                    break;
                case BotNoteKind.Dividend:
                    {
                        // The player's dividend, taxed as their own from their cash and so from the bot's money, told with the others.
                        long tax = DividendTax(k, n.A, true);
                        Bot b = MarketBots.Hired(s, n.Firm);
                        if (b != null)
                        {
                            b.Cash -= tax;
                            b.Dividends -= tax;
                        }
                        _paid.Add(n.Stock, n.Firm, n.A);
                    }
                    break;
                case BotNoteKind.Dismissed:
                    Queue(NotificationType.Info, "reallife_mkt_bot_note_dismissed", "firm", f.Name, "fees", MarketText.Money(n.A), "count", n.B.ToString());
                    break;
            }
        }

        // The dividends paid since the last frame in one notification; the market news has a line for each.
        private void TellPaid()
        {
            if (_paid.Count == 0)
            {
                return;
            }
            DividendTally t = _paid;
            _paid.Clear();
            if (!Settings.MarketsDividendNotes)
            {
                return;
            }
            if (t.Count > 1)
            {
                Queue(NotificationType.Success, "reallife_mkt_note_dividends", "count", t.Count.ToString(), "amount", MarketText.Money(t.Total));
                return;
            }
            Stock k = _engine.State.Stock(t.Stock);
            BotFirm f = MarketBots.Firm(t.Firm);
            string name = k != null ? k.Name : string.Empty;
            if (f != null)
            {
                Queue(NotificationType.Success, "reallife_mkt_note_dividend_bot", "name", name, "firm", f.Name, "amount", MarketText.Money(t.Total));
            }
            else
            {
                Queue(NotificationType.Success, "reallife_mkt_note_dividend", "name", name, "amount", MarketText.Money(t.Total));
            }
        }

        // Leaving a save: every bot's shares settled at the bid with no commission, as the player's are; what that comes to.
        private long BotsSettled(System.Text.StringBuilder log)
        {
            MarketState s = _engine.State;
            long total = 0;
            for (int i = 0; i < s.Bots.Count; i++)
            {
                Bot b = s.Bots[i];
                for (int j = 0; j < b.Holdings.Count; j++)
                {
                    BotHolding h = b.Holdings[j];
                    Stock k = s.Stock(h.StockId);
                    if (k == null || !k.Listed)
                    {
                        continue;
                    }
                    long value = MarketTrading.Value(h.Shares, MarketTrading.QuoteOf(s, k, s.Phase).Bid, false);
                    total += value;
                    log.Append(' ').Append(h.Shares).Append(" of ").Append(k.Name).Append(" (").Append(b.Def != null ? b.Def.Name : "?").Append(") for ").Append(value).Append(';');
                }
            }
            s.Bots.Clear();
            return total;
        }

        public void TestBotMonth()
        {
            FinishMoment();
            const string Test = "A month's statement for my bots";
            if (!TestReady(Test, true))
            {
                return;
            }
            if (State.Bots.Count == 0)
            {
                TestRefusals.TellKey(Logger, Test, "reallife_mkt_bot_test_none");
                return;
            }
            int count = _engine.BotMonthNow();
            Logger?.Info(Test + " test: " + count + " bot(s) settled for the month so far.");
            Moved();
        }
    }
}
