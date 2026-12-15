namespace RealLifeOverhaul.Ui
{
    /// <summary>What a shop's contact offers on the place card, the picked block of the map's filters and BizMan's head.</summary>
    public enum PlaceContactOffer : byte
    {
        None = 0,        // no contact and none to make: nothing is drawn
        Open,            // "Open contact" only: the shop's business type has no call dialog
        OpenAndCall      // "Open contact" and "Call"
    }

    /// <summary>
    /// Which of the two buttons a place offers for its contact, game-free. A shop has a contact when the game already made one for its address (the player dealt
    /// with it, or the game's all contacts unlocked option is on), or when the building has a special service the game makes a business contact for on the
    /// first press. Call is offered only where the game's own Contacts page would show its call button. Cost: a few comparisons.
    /// </summary>
    public static class PlaceContactRules
    {
        /// <summary>The buttons for a place: special is a special service on the building, contactExists a contact of the save at its address, callable a business type with a call dialog.</summary>
        public static PlaceContactOffer Offer(bool special, bool contactExists, bool callable)
        {
            if (!special && !contactExists)
            {
                return PlaceContactOffer.None;
            }
            return callable ? PlaceContactOffer.OpenAndCall : PlaceContactOffer.Open;
        }

        public static bool CanOpen(PlaceContactOffer offer) => offer != PlaceContactOffer.None;

        public static bool CanCall(PlaceContactOffer offer) => offer == PlaceContactOffer.OpenAndCall;
    }
}
