using Entities;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The game's own rival offers (EmployeeInstance.PoachByRival) to the player's professionals. The firm's manager matched only the sector's own offers, so one of the game's ran its three
    /// days out with the manager at work; now they are asked (RivalAnswerRules decides, RivalMatches presses Accept). Nothing per frame: asked an hour, of an open offer only.
    /// </summary>
    public sealed partial class TechDirector
    {
        /// <summary>
        /// Fills in whether the firm's manager, on duty, matches the game's offer to this professional: the same ceiling as the sector's own offers (the sector's premium, or the player's
        /// limit when higher), in basis points over the pay. False for an employee who is not a professional of the mod's, which leaves the Company to ask.
        /// </summary>
        internal bool GameOfferDesk(EmployeeInstance e, ref RivalAnswerRules.Desk d)
        {
            Person person = ManagersOn ? PersonOfGame(e) : null;
            if (person == null)
            {
                return false;
            }
            Profile p = person.File;
            float was = e.hourlyWage;
            d.Paid = 10000;
            d.Asked = was > 0f ? 10000 + (int)System.Math.Round((e.poachProposedHourlyWage - was) / was * 10000f) : int.MaxValue;
            ManagerPost post = ManagerOf(p.Place);
            d.ManagerPost = post != null && post.Has(FirmManagerCatalogue.DutyRaises) && post.Id != p.Id;
            if (d.ManagerPost)
            {
                string name = ManagerNameAt(p.Place);
                d.ManagerFree = name != null;
                d.ManagerName = name ?? post.Name;
                d.ManagerCeiling = 10000 + FirmManagerRules.OfferCeiling(RivalMatchRules.Limit(Settings.EconomyCompanyAgreeUpTo, Economy.CompanyCatalogue.AgreeUpToMost) * 100);
            }
            return true;
        }

        /// <summary>The firm's manager has pressed Accept on the game's offer: counted with the week's raises, and said on the manager's line.</summary>
        internal void GameOfferMatched(EmployeeInstance e, string who, int day)
        {
            Person person = PersonOfGame(e);
            ManagerPost post = person != null ? ManagerOf(person.File.Place) : null;
            if (post == null)
            {
                return;
            }
            post.WRaises++;
            Logger?.Info("Tech: " + who + " (manager) matched the game's own rival offer to " + person.Name + " on day " + day + ".");
            Changed();
        }

        private Person PersonOfGame(EmployeeInstance e)
        {
            for (int i = 0; i < _people.Count; i++)
            {
                if (ReferenceEquals(_people[i].Game, e))
                {
                    return _people[i];
                }
            }
            return null;
        }
    }
}
