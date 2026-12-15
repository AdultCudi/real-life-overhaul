using System;
using System.Collections.Generic;
using Localizor;
using RealLifeOverhaul.GameUi;
using UI;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Part of the bank's director: its papers at the Exchange House's desk (the charter and each move up a level) and the questions both the
    /// desk and the bank's two pages ask before they are signed, kept here so there is one copy of each. Nothing per frame: built when the desk
    /// opens and when a line is pressed.
    /// </summary>
    public sealed partial class OwnBankDirector
    {
        private const int PaperCharter = 1, PaperMoveUp = 2, PaperTop = 3;   // the desk's lines of the bank: its numbers on the first page

        // ------------------------------------------------------------------------------------------------ the questions

        /// <summary>
        /// The bank's name typed into the game's text box (empty: the headquarters' name and "Bank"), then the game's question with the licence and
        /// the capital; on yes the bank is founded and any refusal said. <paramref name="after"/> runs when it is over, yes, no or refused. False
        /// (nothing asked) when the player has no headquarters.
        /// </summary>
        public bool AskToFound(Action after)
        {
            BuildingRegistration hq = OwnBankGame.Headquarters();
            if (hq == null || _bank == null)
            {
                return false;
            }
            int level = Prices.Level, buy = EndScaleRules.Buying(Settings.EndScale);
            long licence = FoundLicence(level, buy), capital = FoundCapital(level, _bank.Closures, buy);
            string suggested = Named(null, hq);
            if (!GameUi.TextBox.CanType)
            {
                AskFound(suggested, licence, capital, after);
                return true;
            }
            GameUi.TextBox.Ask("reallife_ob_ask_name", "common_confirm", text => Safe(() => AskFound(Named(text, hq), licence, capital, after)), () => Safe(after), suggested, true, NameMost);
            return true;
        }

        private void AskFound(string name, long licence, long capital, Action after)
        {
            Question("reallife_ob_confirm_found_title".Localize(new { bank = name }),
                "reallife_ob_confirm_found_body".Localize(new { licence = OwnBankText.Money(licence), capital = OwnBankText.Money(capital) }),
                "reallife_ob_box_found", () => Found(name, licence, capital, out string why) ? null : why, after);
        }

        /// <summary>
        /// The game's own question before the licence of the next level is paid; on yes the bank moves up and any refusal is said.
        /// <paramref name="after"/> runs when it is over. False (nothing asked) when the bank may not move up.
        /// </summary>
        public bool AskToMoveUp(Action after)
        {
            if (MoveUpWhy() != null || _bank == null)
            {
                return false;
            }
            int next = OwnBankRules.NextTier(_bank);
            long fee = MoveUpFee();
            BankCity city = OwnBankGame.City();
            BankCaps caps = OwnBankRules.CapsOf(next, city.Level, city.Scale);
            string level = TierName(next), money = OwnBankText.Money(fee), branches = Whole(caps.Branches);
            Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder body = next >= BankTiers.National
                ? "reallife_ob_confirm_up_body_top".Localize(new { fee = money, level, branches })
                : "reallife_ob_confirm_up_body".Localize(new { fee = money, level, branches, loans = OwnBankText.Money(caps.Loans), deposits = OwnBankText.Money(caps.Deposits) });
            Question("reallife_ob_confirm_up_title".Localize(new { bank = _bank.Name, level }), body, "reallife_ob_box_up_button",
                () => MoveUp(fee, out string why) ? null : why, after);
            return true;
        }

        // The game's own question; on yes the action runs and a refusal is a notification with its reason key; then the caller's after.
        private void Question(Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder title, Localizor.LanguageChangeEvent.LanguageChangeEventDataHolder body, string confirmKey,
            Func<string> act, Action after)
        {
            Safe(() => GameConfirm.Show(title, body, () => Safe(() =>
            {
                string why = act();
                if (why != null)
                {
                    Notifications.Show(NotificationType.Warning, why, null, 8f, null, null, true, false);
                }
                Changed();
                after?.Invoke();
            }), () => Safe(after), confirmKey, "common_cancel", false, false));
        }

        private static void Safe(Action act)
        {
            try
            {
                act?.Invoke();
            }
            catch (Exception e)
            {
                Logger?.Warn("Your bank: an answer failed: " + e.Message);
            }
        }

        // ------------------------------------------------------------------------------------------------ the desk's lines

        /// <summary>
        /// The bank's lines of the Exchange House's desk: the charter while there is no bank (greyed with the reason the director's own
        /// <see cref="FoundWhy"/> gives), and the move up to the next level while a bank runs (greyed with <see cref="MoveUpWhy"/>'s). Nothing about
        /// a bank that is not the player's. False for a page there is none of.
        /// </summary>
        public bool PaperOffers(int page, List<PaperOffer> into)
        {
            if (page != 0 || !Running || _bank == null || Save == null)
            {
                return page == 0 && into != null;
            }
            if (!_bank.Running)
            {
                string why = FoundWhy(out long licence, out long capital, out BuildingRegistration _);
                if (why == null && licence + capital > OwnBankGame.Cash)
                {
                    why = "reallife_ob_why_no_cash";
                }
                into.Add(new PaperOffer
                {
                    Id = PaperCharter,
                    Name = OwnBankText.T("reallife_xh_bank_charter"),
                    Detail = OwnBankText.Fill("reallife_xh_bank_charter_detail", "licence", OwnBankText.Money(licence), "capital", OwnBankText.Money(capital)),
                    Figure = OwnBankText.Money(licence + capital),
                    Enabled = why == null,
                    Why = why != null ? OwnBankText.T(why) : string.Empty,
                    ButtonKey = "reallife_xh_button_charter"
                });
                return true;
            }
            int tier = OwnBankRules.TierOf(_bank);
            if (tier >= BankTiers.National)
            {
                into.Add(new PaperOffer
                {
                    Id = PaperTop, Note = true, Name = OwnBankText.Fill("reallife_xh_bank_top", "bank", _bank.Name, "level", TierName(tier)),
                    Detail = OwnBankText.T("reallife_xh_bank_top_detail")
                });
                return true;
            }
            int next = OwnBankRules.NextTier(_bank);
            string up = MoveUpWhy();
            into.Add(new PaperOffer
            {
                Id = PaperMoveUp,
                Name = OwnBankText.Fill("reallife_xh_bank_up", "bank", _bank.Name, "level", TierName(next)),
                Detail = OwnBankText.T("reallife_xh_bank_up_detail"),
                Figure = OwnBankText.Money(MoveUpFee()),
                Enabled = up == null,
                Why = up != null ? OwnBankText.T(up) : string.Empty,
                ButtonKey = "reallife_xh_button_move_up"
            });
            return true;
        }

        /// <summary>A line pressed: the questions the bank's pages ask, then the director's own act; <paramref name="again"/> when it is over.</summary>
        public void PaperSign(int page, int id, Action again)
        {
            bool asked = false;
            if (page == 0 && Running && _bank != null)
            {
                asked = id == PaperCharter ? AskToFound(again) : id == PaperMoveUp && AskToMoveUp(again);
            }
            if (!asked)
            {
                string why = id == PaperCharter ? FoundWhy(out long _, out long _, out BuildingRegistration _) ?? "reallife_ob_why_no_cash" : MoveUpWhy() ?? "reallife_ob_why_off";
                Notifications.Show(NotificationType.Warning, why, null, 8f, null, null, true, false);
                again?.Invoke();
            }
        }
    }
}
