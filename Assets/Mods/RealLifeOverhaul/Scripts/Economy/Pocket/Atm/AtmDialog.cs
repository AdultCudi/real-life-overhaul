using System;
using BAModAPI;
using Dialogs;
using Entities;
using Localizor;
using RealLifeOverhaul.GameUi;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A cash machine in the game's own dialogue panel, as its special desks open it (face to face, no phone contact): the page says the bank and the figures, and a
    /// withdrawal or a put back is a button away. A withdrawal moves the mark of cash on you (<see cref="Pocket.Withdraw"/>) and books the machine's fee, if the bank is not
    /// the player's own, from the account; a put back moves it back. The game's one wallet is never moved by the sum. Pages are made when shown, never on a tick.
    /// COST: nothing until the player opens a machine; a page is a few string joins.
    /// </summary>
    public static class AtmDialog
    {
        private const string DialogName = "reallife_atm_calldialogtype";
        public const string HeaderKey = "reallife_atm_name";   // the machine's name, over the pages
        private const int TypedLength = 9;                     // digits of a typed sum

        private static string _place = string.Empty;          // the bank whose machine this is
        private static bool _foreign;                          // it is not the player's own bank's: it charges a fee
        private static int _turn;                              // pages with a line that varies shown at this machine: part of the seed of the variant
        private static Action<string> _onTyped;

        // Lines the page says: several each, picked by a seeded roll (the day, the turn and the pocket) so the same visit says the same.
        private static readonly string[] Hello =
        {
            "reallife_atm_hello_0", "reallife_atm_hello_1", "reallife_atm_hello_2", "reallife_atm_hello_3"
        };

        private static readonly string[] Taken =
        {
            "reallife_atm_taken_0", "reallife_atm_taken_1", "reallife_atm_taken_2", "reallife_atm_taken_3"
        };

        private static readonly string[] Put =
        {
            "reallife_atm_put_0", "reallife_atm_put_1", "reallife_atm_put_2", "reallife_atm_put_3"
        };

        /// <summary>The machine's dialogue for a bank. False, and nothing shown, when the game's panel is not there, one is open already, or the layer is off.</summary>
        public static bool Open(string place, bool foreign)
        {
            UI.UIs uis = InstanceBehavior<UI.UIs>.Instance;
            if (uis == null || uis.playerHUD == null || uis.playerHUD.dialogUI == null || DialogController.current != null || !Pocket.Active)
            {
                return false;
            }
            _place = string.IsNullOrEmpty(place) ? FinanceText.T(HeaderKey) : place;
            _foreign = foreign;
            _turn = 0;
            var type = (CallDialogType)ModEnumHash.GetSafeHash(DialogName);
            CallDialogFactory.RegisterDialog(type, Guard.Maker(() => new AtmMachineDialog()));
            if (UI.Smartphone.FullMenu.IsOpen && uis.fullMenu != null)
            {
                uis.fullMenu.Toggle(false);
            }
            uis.playerHUD.dialogUI.ShowDialog(type, NavigationBlocker.SpecialEmployeeDialog);
            return true;
        }

        /// <summary>The first page.</summary>
        internal static DialogEntry First() => Main();

        // ------------------------------------------------------------------------------------------------- the figures

        private static string Money(long amount) => FinanceText.Money(amount);

        private static long Fee() => AtmRules.Fee(_foreign, Prices.At(PocketCatalogue.FeeForeign));

        // What can still be taken today.
        private static long Room()
        {
            PocketState state = Pocket.State;
            long taken = state != null ? PocketRules.TakenOn(state.Day, state.Taken, PocketGame.Day()) : 0L;
            return Math.Max(0L, Prices.At(PocketCatalogue.DayLimit) - taken);
        }

        // A variant of a line, the same for the same visit: the roll is cut from the day, the turn and what is on the player.
        private static string Pick(string[] lines)
        {
            _turn++;
            float roll = AtmRules.Roll(PocketGame.Day() * 31 + _turn, (int)(Pocket.Carried & 0x7FFFFFFF));
            return lines[Math.Min(lines.Length - 1, (int)(roll * lines.Length))];
        }

        // ------------------------------------------------------------------------------------------------- pages

        private static DialogEntry Main()
        {
            if (!Pocket.Active)
            {
                return Done(FinanceText.T("reallife_atm_off"));
            }
            PocketReadout r = Pocket.Read();
            string held = r.Held > 0L ? " " + FinanceText.Fill("reallife_atm_held", "held", Money(r.Held)) : string.Empty;
            string text = FinanceText.Fill(Pick(Hello), "bank", _place) + "\n"
                          + FinanceText.Fill("reallife_atm_main", "pocket", Money(r.Pocket), "free", Money(r.Free), "held", held, "room", Money(Room()));
            return Page(text, "reallife_atm_withdraw", null, WithdrawQuick, "reallife_atm_deposit", Deposit, "reallife_atm_leave", Leave);
        }

        // How much to take: the small sum is a button, a bigger one and a typed one are the next page.
        private static DialogEntry WithdrawQuick()
        {
            long small = Prices.At(PocketCatalogue.QuickSmall);
            return Page(WithdrawText(), "reallife_atm_take", new { amount = Money(small) }, () => Take(small), "reallife_atm_more", WithdrawMore, "reallife_atm_back", Main);
        }

        private static DialogEntry WithdrawMore()
        {
            long large = Prices.At(PocketCatalogue.QuickLarge);
            return Page(WithdrawText(), "reallife_atm_take", new { amount = Money(large) }, () => Take(large), "reallife_atm_other", () => Ask(true), "reallife_atm_back", WithdrawQuick);
        }

        private static string WithdrawText()
        {
            long fee = Fee();
            string note = fee > 0L ? " " + FinanceText.Fill("reallife_atm_fee_line", "fee", Money(fee)) : string.Empty;
            return FinanceText.Fill("reallife_atm_withdraw_page", "least", Money(Prices.At(PocketCatalogue.Least)), "room", Money(Room()), "fee", note);
        }

        private static DialogEntry Take(long amount)
        {
            if (!Pocket.Active)
            {
                return Done(FinanceText.T("reallife_atm_off"));
            }
            long fee = Fee();
            Withdrawal w = Pocket.Withdraw(amount, fee, PocketGame.ChargeFee);
            if (w.Verdict != WithdrawVerdict.Ok)
            {
                return Refusal(w);
            }
            string feeWords = fee > 0L ? " " + FinanceText.Fill("reallife_atm_taken_fee", "fee", Money(fee)) : string.Empty;
            string text = FinanceText.Fill(Pick(Taken), "amount", Money(amount), "fee", feeWords, "pocket", Money(w.Pocket));
            return Page(text, "reallife_atm_another", null, WithdrawQuick, null, null, "reallife_atm_leave", Leave);
        }

        private static DialogEntry Deposit()
        {
            long have = Pocket.Active ? Pocket.Carried : 0L;
            if (have <= 0L)
            {
                return Page(FinanceText.T("reallife_pocket_no_cash"), "reallife_atm_back", null, Main, null, null, "reallife_atm_leave", Leave);
            }
            return Page(FinanceText.Fill("reallife_atm_deposit_page", "pocket", Money(have)), "reallife_atm_all", new { amount = Money(have) }, () => PutIn(have), "reallife_atm_other",
                () => Ask(false), "reallife_atm_back", Main);
        }

        private static DialogEntry PutIn(long amount)
        {
            if (!Pocket.Active)
            {
                return Done(FinanceText.T("reallife_atm_off"));
            }
            long put = Pocket.Deposit(amount);
            if (put <= 0L)
            {
                return Page(FinanceText.T("reallife_pocket_no_cash"), "reallife_atm_back", null, Main, null, null, "reallife_atm_leave", Leave);
            }
            string text = FinanceText.Fill(Pick(Put), "amount", Money(put), "pocket", Money(Pocket.Carried));
            return Page(text, "reallife_atm_another", null, Main, null, null, "reallife_atm_leave", Leave);
        }

        // Every refusal in its own words, and the way back.
        private static DialogEntry Refusal(Withdrawal w)
        {
            string text;
            switch (w.Verdict)
            {
                case WithdrawVerdict.TooSmall:
                    text = FinanceText.T("reallife_pocket_no_small", "least", Money(Prices.At(PocketCatalogue.Least)));
                    break;
                case WithdrawVerdict.OverDay:
                    text = FinanceText.T("reallife_pocket_no_day", "limit", Money(Prices.At(PocketCatalogue.DayLimit)), "room", Money(w.Room));
                    break;
                case WithdrawVerdict.Held:
                    text = FinanceText.T("reallife_pocket_no_held");
                    break;
                default:
                    text = FinanceText.T("reallife_pocket_no_money");
                    break;
            }
            return Page(text, "reallife_atm_back", null, Main, null, null, "reallife_atm_leave", Leave);
        }

        // ------------------------------------------------------------------------------------------------- the typed sum

        // The game's text box over the panel; the page and its buttons stay until the sum is typed.
        private static DialogEntry Ask(bool withdraw)
        {
            _onTyped = text => Typed(text, withdraw);
            TextBox.Ask("reallife_atm_amount_placeholder", "common_confirm", _onTyped, null, string.Empty, false, TypedLength);   // (no text box in the game: the sums on the buttons are still there)
            return null;
        }

        private static void Typed(string text, bool withdraw)
        {
            if (DialogController.current == null)
            {
                return;   // the conversation was closed while the box was open
            }
            if (!FinanceApp.Whole(text, out int amount) || amount <= 0)
            {
                Notifications.ShowError("common_notification_invalid_amount", null, false);
                return;
            }
            DialogEntry next = withdraw ? Take(amount) : PutIn(amount);
            DialogController.current.ShowEntry(Guard.Entry(next));
        }

        // ------------------------------------------------------------------------------------------------- the page's make

        /// <summary>A page: words made here, up to two choices and the third button (the Back or Leave), which does what it is given.</summary>
        private static DialogEntry Page(string text, string confirmKey, object confirmArgs, Func<DialogEntry> onConfirm, string secondKey, Func<DialogEntry> onSecond, string cancelKey,
            Func<DialogEntry> onCancel)
        {
            var entry = new DialogEntry
            {
                headerKey = HeaderKey,
                messageData = "reallife_atm_page".Localize(new { text }),
                CancelTextOverride = cancelKey,
                OnCancel = () =>
                {
                    DialogEntry next = onCancel != null ? onCancel() : null;
                    if (next != null && DialogController.current != null)
                    {
                        DialogController.current.ShowEntry(Guard.Entry(next));
                    }
                }
            };
            if (onConfirm != null)
            {
                entry.ConfirmTextOverride = confirmArgs != null ? confirmKey.Localize(confirmArgs) : confirmKey.Localize();
                entry.OnConfirm = onConfirm;
            }
            if (onSecond != null)
            {
                entry.SecondOptionTextOverride = secondKey;
                entry.OnSecondOption = onSecond;
            }
            return entry;
        }

        // Leave: the dialogue over.
        private static DialogEntry Leave()
        {
            DialogController.current?.CancelDialog();
            return null;
        }

        // A last word and the way out.
        private static DialogEntry Done(string text)
        {
            return new DialogEntry
            {
                headerKey = HeaderKey,
                messageData = "reallife_atm_page".Localize(new { text }),
                CancelTextOverride = "reallife_atm_leave",
                OnCancel = DialogController.current != null ? DialogController.current.FinishDialog : (Action)null
            };
        }
    }

    /// <summary>The cash machine's conversation in the game's dialogue panel, opened by <see cref="AtmDialog.Open"/>.</summary>
    public sealed class AtmMachineDialog : Dialog
    {
        public AtmMachineDialog()
        {
            npcNameKey = AtmDialog.HeaderKey;
            DialogController.current.ShowEntry(Guard.Entry(AtmDialog.First()));
        }
    }
}
