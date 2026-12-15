namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Every figure of cash on you, in whole money at the start's prices (<see cref="Prices.At(int)"/> scales them to the city's), with its
    /// unit and its reason. Game-free; checked offline (EconomyCheck --pocket). COST: constants.
    /// </summary>
    public static class PocketCatalogue
    {
        public const int Start = 80;           // dollars: the pocket of a save's first day with the layer on, never over what the account is free to give; about fifteen street spends
        public const int DayLimit = 500;       // dollars a cash machine gives in one game day: above two evenings out, so what is carried is a real risk
        public const int Least = 10;           // dollars: the least a machine gives, as notes
        public const int QuickSmall = 50;      // dollars: the first quick button, one round of coffee
        public const int QuickLarge = 200;     // dollars: the second quick button, one night out
        public const int FeeForeign = 3;       // dollars: a machine of a bank that is not the player's own charges this
        public const int TheftTimes = 3;       // the old share of a thief times this while the pocket is the thing taken: a pocket is small against an account
        public const float TheftMostShare = 0.60f;   // of the pocket, whatever the share asked: a thief never takes everything
        public const int MovesKept = 12;       // the cash movements the save keeps, newest last
        public const int MovesShown = 6;       // the newest of them the Accounts page lists, on both interfaces
        public const float NoticeGap = 5f;     // real seconds between two "not on you" notices, so a stall stood at does not repeat it each frame
    }
}
