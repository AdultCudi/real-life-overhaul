namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// Everything the money doors read from or do to the game and the other features, so every step (<see cref="WealthDesk"/>) is game-free and the offline checks drive the very
    /// code the game runs, with a world of their own that keeps a ledger of every money move. WealthGame answers it in the game. Nothing here is asked per frame.
    /// </summary>
    public interface IWealthWorld
    {
        /// <summary>The option is on, the social life is loaded and the player is not a guest whose city is somebody else's.</summary>
        bool On { get; }

        int Day { get; }
        int Hour { get; }

        /// <summary>The city's price level (1000 at the start).</summary>
        int Level { get; }

        /// <summary>The player's cash, whole money, and what of it may be spent: over the investors' floor of the player's firms.</summary>
        long Money { get; }
        long Spare { get; }

        /// <summary>The investors' floor, whole money (0 with none).</summary>
        long Reserved { get; }

        /// <summary>How many places the cast has, and a person by their place in it (null with nobody there).</summary>
        int People { get; }
        SocialPerson Person(int index);

        /// <summary>A person's age today, and their passion as it acts (none while the passions option is off).</summary>
        int Age(SocialPerson person);
        SocialTrait Passion(SocialPerson person);

        /// <summary>Money out through the mod's one booking call, from the spare cash only. False, and nothing taken, if it cannot be.</summary>
        bool Pay(long amount, string key);

        /// <summary>A relationship moved, by the social life's own call (its option that nothing is ever lost, its stages).</summary>
        void Change(SocialPerson person, float familiarity, float affection, float trust);

        void Remember(SocialPerson person, MemoryCode code);

        /// <summary>A quarrel (stood up, a rude word, an unpaid loan) of the last <paramref name="days"/> days is forgiven: its memories are taken off.</summary>
        void Forgive(SocialPerson person, int day, int days);

        /// <summary>A word was had: neglect counts from today.</summary>
        void Contacted(SocialPerson person);

        /// <summary>A clue to the person's passion (a gift shows what they care for): points, and what it was.</summary>
        void Clue(SocialPerson person, int points, string what);

        /// <summary>Whether the one place for what the cast asks of the player is free: no ask waits and no plan is made.</summary>
        bool OfferFree { get; }

        /// <summary>Puts an ask in the place for it: who, its kind, its sum (today's money) and for how many game minutes it waits.</summary>
        void SetOffer(SocialPerson person, int kind, int amount, int minutes);

        /// <summary>Takes the ask out again (a text that could not be sent).</summary>
        void ClearOffer();

        /// <summary>A text from somebody of the cast, by the social life's own texts and their limits (quiet hours, texts off, one a day). False if it was not sent.</summary>
        bool Text(SocialPerson person, string key, params string[] pairs);

        /// <summary>Whether the ask in the one place is this person's.</summary>
        bool OfferIs(int person);

        /// <summary>One line of the log, written only with Developer diagnostics on.</summary>
        void Log(string line);

        // ---- paid silence and the rivals (stage two)

        /// <summary>Whether a night while taken has anybody who knows of it: the love life's option for nights is on and the clock is the player's own.</summary>
        bool KnowersOn { get; }

        /// <summary>How well the city knows the player, 0 to 100 (Standing); -1 while Standing is off.</summary>
        int Recognition { get; }

        /// <summary>A person's talk takes a few points of business standing, and a few per mille of Flare's followers.</summary>
        void Dent(int points);
        void Gossip(int lost, int gained);

        /// <summary>A night the person knew of is out: the player is told so in a notice, whatever the hour (the person's own text may be held back by the quiet hours).</summary>
        void NightOut(SocialPerson person);

        /// <summary>The person who knows of the night of that day tells it: the love life does what a night that got around does.</summary>
        void Gossiped(int person, int nightDay);

        /// <summary>A rival tycoon's worth in whole money (-1 while they are not forward, are out, or the rivals rest in a session), what they pay (what really left them), their name.</summary>
        long RivalWorth(int tycoon);
        long RivalPay(int tycoon, long amount);
        string RivalName(int tycoon);
    }
}
