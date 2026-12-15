namespace RealLifeOverhaul.Wealth
{
    /// <summary>Paid guests at a party, game-free: whether somebody who said no to an invitation takes a fee to come instead.</summary>
    public static partial class WealthRules
    {
        public const int SaltPaidGuest = 731;   // a stream of its own for a fee to come to a party: no other draw moves with it

        /// <summary>
        /// Whether somebody takes a fee of a level (1 a little, 2 well, 3 a lot) to come to a party, by who they are: the engine's one answer for a guest's fee, with the roll drawn from the
        /// party file's seed, the party's id and the person, so the page's preview and the booking give the same answer. A fee insults nobody: they take it or they decline. Never for
        /// somebody the paid doors are not shown to (<see cref="Offerable"/>).
        /// </summary>
        public static bool PaidGuestTakes(int partySeed, int party, int person, WealthTemper temper, SocialTrait traits, SocialTrait passion, int closeness, int level, bool family,
            bool together, int age)
        {
            if (level < 1 || !Offerable(family, together, age))
            {
                return false;
            }
            int roll = Roll(partySeed, SaltPaidGuest, party, person);
            return Answer(WealthKind.PaidGuest, WealthCatalogue.Clamp(level - 1, 0, 2), temper, traits, passion, closeness, roll) == WealthVerdict.Takes;
        }
    }
}
