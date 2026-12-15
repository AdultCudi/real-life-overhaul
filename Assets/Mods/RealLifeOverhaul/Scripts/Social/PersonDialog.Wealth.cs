using System.Collections.Generic;
using Dialogs;
using Entities;
using RealLifeOverhaul.Wealth;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The call's gifts: "A gift" among the other things to say (Wealth's WealthTalk: flowers, a present, a fine gift, a lavish one, a ridiculous one, each with its price under the button
    /// and the person's answer in their own words), the birthday's present as the second of those gifts, and the answer to a person's hint at something grand. The game's own
    /// dialogue panel throughout; the rules and the money are Wealth's. COST: nothing per frame; a few lookups when a line is made.
    /// </summary>
    public sealed partial class PersonDialog
    {
        private WealthTalk _gifts;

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
