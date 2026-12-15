namespace RealLifeOverhaul.Wealth
{
    /// <summary>
    /// Wealth's part for parties (option wealth_party, on the party's own page of options): who takes a fee to come. COST: a few operations a call, asked once for each person a
    /// page of the Parties app draws a guest list for; nothing per frame.
    /// </summary>
    public sealed partial class WealthDirector
    {
        /// <summary>The door for paying people to come, hiring a crowd and keeping a table is open: Wealth runs and so does its option for parties.</summary>
        public bool PartyOn => Running && Settings.WealthParty;

        /// <summary>Whether this person takes a fee of this level to come to the party with this id, by who they are; false while the door is shut.</summary>
        public bool PaidGuest(SocialPerson person, int partySeed, int party, int level)
        {
            return PartyOn && WealthDesk.PaidGuest(_state, WealthGame.World, person, partySeed, party, level);
        }
    }
}
