using System.Collections.Generic;
using Dialogs;
using Entities;
using Localizor;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Wealth;
using UI.Notification;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The call's gifts: "A gift" among the other things to say (Wealth's WealthTalk: flowers, a present, a fine gift, a lavish one, a ridiculous one, each with its price under the button
    /// and the person's answer in their own words), the birthday's present as the second of those gifts, and the answer to a person's hint at something grand or to their asking for
    /// more. Also money for somebody who says no to plans (a rough day, or no free hour of theirs): the refusal's line gets "Make it worth your while" beside "Another time", three offers
    /// are shown one at a time, and a person who takes it makes the time, the money leaving only when the plan is made. The game's own dialogue panel throughout; the rules and the money
    /// are Wealth's. COST: nothing per frame; a few lookups when a line is made.
    /// </summary>
    public sealed partial class PersonDialog
    {
        private WealthTalk _gifts;
        private int _paidPrice;           // what the call has agreed to pay for their time: booked when the plan is made, and 0 until somebody takes an offer
        private bool _expectsShown;       // "not for free" was said once on this call

        private bool PaidFor => _paidPrice > 0;

        private WealthTalk Gifts() => _gifts ?? (_gifts = new WealthTalk(this));

        // The birthday's one fixed present, when gifts are on and the person is close enough to be given it, becomes the gift of the second tier at the same price; "Something else"
        // shows the rest. For a person too far from the player to be given it, and with the option off, the birthday is exactly as it was.
        private void BirthdayGifts(DialogEntry entry)
        {
            if (WealthTalk.TierShown(_p, 1))
            {
                Gifts().BirthdayOffer(entry);
            }
        }

        // ---- money for somebody who says no to plans

        // A refusal of plans (a rough day, no free hour) as the person's line, with a way to make it worth their while when that door is shown for them; else as it always was.
        private DialogEntry PlansRefused(WealthKind kind, string key)
        {
            if (!WealthTalk.PaidShown(_p) || PaidFor)
            {
                return Close(key);
            }
            DialogEntry entry = Line(key);
            entry.ConfirmTextOverride = "reallife_wealth_btn_worth".Localize();
            entry.OnConfirm = () => PaidMenu(kind, 0);
            entry.SecondOptionTextOverride = "reallife_wealth_btn_another_time";
            entry.OnSecondOption = () => Close(SocialLines.Pick(SocialCatalogue.ChatByeBy[(int)_apart]));
            return entry;
        }

        // A person who has taken money for their time twice in a month says so before the plan is put forward (once a call).
        private DialogEntry PlansExpected()
        {
            _expectsShown = true;
            return PlansRefused(WealthKind.BusyRefusal, WealthTalk.PaidExpectsWords(_p));
        }

        // The three offers one at a time: a little, well, a lot, each with its price under the button.
        private DialogEntry PaidMenu(WealthKind kind, int step)
        {
            int price = WealthTalk.PaidPrice(step);
            Dictionary<string, string> data = SocialLife.Data(_p, "amount", SocialLife.Money(price));
            DialogEntry entry = Prompt(WealthKeys.PaidAsk[step], data);
            entry.ConfirmTextOverride = WealthKeys.PaidButton[step].Localize(data);
            entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", SocialLife.Money(price));
            entry.OnConfirm = () => PaidOffered(kind, step);
            bool more = step < WealthCatalogue.PaidSteps - 1;
            entry.SecondOptionTextOverride = more ? "reallife_wealth_btn_offer_more" : "reallife_wealth_btn_another_time";
            entry.OnSecondOption = more ? (System.Func<DialogEntry>)(() => PaidMenu(kind, step + 1)) : () => Close(SocialLines.Pick(SocialCatalogue.ChatByeBy[(int)_apart]));
            return entry;
        }

        // The offer is made and they answer. A yes takes nothing yet: the call goes on to a plan, and the money is booked in Agree once the plan is made.
        private DialogEntry PaidOffered(WealthKind kind, int step)
        {
            int price = WealthTalk.PaidPrice(step);
            if (!WealthTalk.PaidCovers(price))
            {
                return Close("reallife_wealth_gift_short");
            }
            PaidResult r = WealthTalk.PaidAnswer(_p, kind, step);
            Dictionary<string, string> data = SocialLife.Data(_p, "amount", SocialLife.Money(r.Price));
            if (r.Outcome == PaidOutcome.Takes)
            {
                _paidPrice = r.Price;
                DialogEntry go = Line(WealthTalk.PaidWords(_p, r), data);
                go.ConfirmTextOverride = "reallife_wealth_btn_go_on".Localize();
                go.OnConfirm = () => Plans(0, 0);
                return go;
            }
            if (r.Talked)
            {
                WealthGame.Tell(NotificationType.Warning, "reallife_wealth_paid_talked", data);
            }
            return r.Outcome == PaidOutcome.Offended || r.Outcome == PaidOutcome.Declines ? Close(WealthTalk.PaidWords(_p, r), data) : Close("reallife_wealth_off", data);
        }

        // The plan is made: what was agreed is paid, and the call says so.
        private void PaidBooked()
        {
            if (_paidPrice <= 0)
            {
                return;
            }
            int price = _paidPrice;
            _paidPrice = 0;
            if (WealthTalk.PaidBook(_p, price))
            {
                WealthGame.Tell(NotificationType.Info, "reallife_wealth_paid_notice", SocialLife.Data(_p, "amount", SocialLife.Money(price)));
            }
        }

        // Their hint at a gift: the call opens on what they were thinking of, with its price. With wealth off the ask is let go.
        private DialogEntry WealthAsked()
        {
            DialogEntry asked = SocialPhone.WealthAsk != null ? SocialPhone.WealthAsk(_p, this) : null;
            if (asked != null)
            {
                return asked;
            }
            SocialState.Offer.Clear();
            return Close("reallife_social_asked_sorted");
        }
    }
}
