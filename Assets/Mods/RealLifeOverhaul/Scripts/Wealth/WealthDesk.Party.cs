namespace RealLifeOverhaul.Wealth
{
    public static partial class WealthDesk
    {
        /// <summary>
        /// Whether somebody who said no to an invitation takes a fee to come to the player's party: the person answers by who they are (<see cref="WealthRules.PaidGuestTakes"/>), and no
        /// money moves here, because the fee is part of the party's one cost and is taken when it is booked (PartyDesk). Asked again and again as the page is drawn, so it writes nothing
        /// and logs nothing. False for somebody not met, family, somebody dated and anybody under 21.
        /// </summary>
        public static bool PaidGuest(WealthState st, IWealthWorld w, SocialPerson p, int partySeed, int party, int level)
        {
            if (!w.On || p == null || !p.Met || level < 1)
            {
                return false;
            }
            return WealthRules.PaidGuestTakes(partySeed, party, p.Index, TemperOf(st, w, p), p.Traits, w.Passion(p), p.Closeness, level, p.IsFamily, p.Together, w.Age(p));
        }
    }
}
