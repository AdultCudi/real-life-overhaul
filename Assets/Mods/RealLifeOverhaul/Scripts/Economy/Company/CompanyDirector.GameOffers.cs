using Entities;
using RealLifeOverhaul.Careers;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The game's own rival offers (EmployeeInstance.PoachByRival, from its rivals' planned moves and from business pressure) to the Company's staff. The game gives three days to answer
    /// and then sends the person to the rival, and neither the place's manager nor the people chief ever looked at such an offer, which is why a week away lost people with both in post.
    /// Here both are asked, by the rules they answer the company's own offers by (RivalAnswerRules decides who; RivalMatches presses Accept). Nothing per frame: asked an hour, of an
    /// open offer only.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        /// <summary>
        /// Fills in who can answer the game's offer to an employee of the company: the place's manager (on duty, by the policy) and the people chief (once the offer has waited the
        /// policy's days), each with the most they match. False with nothing known of the employee here, which leaves only the switch.
        /// </summary>
        internal bool GameOfferDesk(EmployeeInstance e, int day, int offerDay, ref RivalAnswerRules.Desk d)
        {
            StaffFile f = On(CompanyPart.Staff) && _state != null ? _state.Employee(e.id) : null;
            ManagedPlace mp = f != null && ManagersOn ? ManagedAt(f.Place) : null;
            if (mp == null)
            {
                return false;
            }
            int raise = PaidWage.RaiseOf(e.id);
            RivalAnswerRules.Units(PaidWage.Base(e.hourlyWage), PaidWage.Base(e.poachProposedHourlyWage), Prices.Level, raise, out int paidNow, out int asked);
            d.Paid = paidNow;   // what the file holds as Paid (Wage + Raise), read live
            d.Asked = asked;
            int band = Rule(mp, PolicyField.PayBand), most = Rule(mp, PolicyField.RaiseMost);
            ManagerFile own = mp.Own != null && mp.Own.Seen ? mp.Own : null;
            d.ManagerPost = own != null && own.Id != f.Id && ManagerRules.Runs(own.Tasks, mp.Kind, ManagerTask.Offers) && PolicyAllows(mp, ManagerTask.Offers);
            if (d.ManagerPost)
            {
                d.ManagerFree = CompanyDay.Deciding(this, mp.Place.Place, mp.Kind, mp.Own, ManagerTask.Offers, out _, out _, out string who);
                d.ManagerName = who;
                d.ManagerCeiling = PolicyRules.RaiseCeiling(f.Paid, f.Going, band, most);
            }
            ExecutiveFile chro = HierarchyOn ? ExecutiveAtWork(ExecSeat.Chro) : null;
            d.ChiefPost = chro != null && Rule(mp, PolicyField.AutoOffers) == 1 && !OpenExceptionFor(f.Id);
            if (d.ChiefPost)
            {
                d.ChiefName = chro.Name;
                d.ChiefDue = offerDay > 0 && EscalationRules.UnmetDue(offerDay, day, Rule(mp, PolicyField.UnmetDays));
                int ceiling = ManagerRules.Ceiling(f.Going, band);
                if (PolicyCatalogue.Value(PolicyField.Approver, Rule(mp, PolicyField.Approver)) == PolicyCatalogue.ApprovePeople)
                {
                    ceiling = System.Math.Max(ceiling, PolicyRules.ExceptionCeiling(f.Going, band, Rule(mp, PolicyField.Approver), Rule(mp, PolicyField.ExceptionMargin)));
                }
                d.ChiefCeiling = ceiling;
            }
            return true;
        }

        /// <summary>
        /// A manager or the people chief has pressed Accept on the game's offer to an employee: written where their work is read (the managers' log, closed because the game's
        /// own message cannot be put back; the chief's settled count).
        /// </summary>
        internal void GameOfferMatched(EmployeeInstance e, bool chief, string who, int day, int hour, int offerDay)
        {
            StaffFile f = _state != null ? _state.Employee(e.id) : null;
            ManagedPlace mp = f != null ? ManagedAt(f.Place) : null;
            if (mp == null)
            {
                return;
            }
            int waited = offerDay > 0 ? day - offerDay : 0;
            if (chief)
            {
                ExecutiveFile chro = ExecutiveAtWork(ExecSeat.Chro);
                if (chro != null && _hier != null)
                {
                    HierarchyEntry entry = _hier.Log(HierarchyLog.Settled, (int)Rung.Executive, chro.Name, mp.Place.Place, day, hour);
                    entry.A = 0;
                    entry.B = (int)EscalationKind.Demand;
                    entry.C = 1;
                    chro.Decided++;
                }
            }
            else
            {
                Took(mp, who, waited);
                Decision d = Record(mp, ManagerTask.Offers, f.Id, who, day, hour, false);
                d.State = DecisionState.Closed;
                int now = PaidWage.Cents(PaidWage.Base(e.hourlyWage), Prices.Level, PaidWage.RaiseOf(e.id));
                d.A = System.Math.Max(0, now - f.Paid);
                d.C = offerDay;
                d.D = now;
                d.F = 1;
                d.Detail = ManagerStore.Word(f.Name) + "*" + ManagerStore.Word(CompanyText.T("reallife_co_rival_default"));
            }
            Changed();
        }
    }
}
