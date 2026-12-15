using System;

namespace RealLifeOverhaul.Parties
{
    /// <summary>
    /// What paying people to come, a hired crowd and a VIP table ask of Wealth, filled in by Wiring/Wiring.WealthPartyLinks and left empty (the answer is no) while the option
    /// wealth_party is off. Kept apart from <see cref="PartyBridges"/> because the desk that reads it runs offline, where the game's types are not. Each is read on a press, a booking
    /// or the end of a party, never per frame. Game-free.
    /// </summary>
    public static class PartyPayBridges
    {
        /// <summary>Whether the door is open: Wealth runs, its option for parties is on and parties run. Default: no, so nothing here is ever reached.</summary>
        public static Func<bool> PayOn;

        /// <summary>
        /// Whether this person, who said no with something else on, takes a fee of this level (1 a little, 2 well, 3 a lot) to come to this party. It answers by who they are, from the
        /// save's seed (the party file's), the party's id and the person, so the page's preview and the booking agree. Default: no.
        /// </summary>
        public static Func<SocialPerson, int, int, int, bool> PaidAnswer;

        /// <summary>Word got out that a party's guests were paid; the number is the strangers hired. It tells the player and the city. Default: nothing.</summary>
        public static Action<int> Exposed;
    }
}
