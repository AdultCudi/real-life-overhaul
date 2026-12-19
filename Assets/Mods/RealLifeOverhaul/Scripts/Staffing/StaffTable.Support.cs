using System.Collections.Generic;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Staffing
{
    public static partial class StaffTable
    {
        // The support company (Tech/Support): agents answer the tickets of the products handed to it and of its outside clients, team leads coach them, support engineers take tickets out for good,
        // account managers look after the business and enterprise accounts. A support company makes no product and takes no contract, so none of the other firms' lines apply.
        private static StaffPlace SupportCompany(string id)
        {
            int agentTickets = FirmsCatalogue.TicketsPerPerson;
            var lines = new List<StaffLine>(4)
            {
                Line(Ids(KeyOf(TalentCatalogue.SupportAgent), KeyOf(TalentCatalogue.ItSupport), KeyOf(TalentCatalogue.CustomerSuccess)), StaffNeed.Required,
                    Note("reallife_staff_sup_agent_does", N("tickets", agentTickets), N("basic", SupportCatalogue.EffortMille[0] / 10), N("standard", SupportCatalogue.EffortMille[1] / 10),
                        N("premium", SupportCatalogue.EffortMille[2] / 10)),
                    Note("reallife_staff_sup_agent_count", N("tickets", agentTickets), N("standard", agentTickets * 1000 / SupportCatalogue.EffortMille[1]),
                        N("premium", agentTickets * 1000 / SupportCatalogue.EffortMille[2])),
                    Note("reallife_staff_sup_agent_lack", P("churn", FirmsCatalogue.SupportChurnMost), P("floor", 1000 - SupportCatalogue.SatCoverFloor))),
                Line(Ids(KeyOf(TalentCatalogue.SupportLead)), StaffNeed.Optional,
                    Note("reallife_staff_sup_lead_does", N("agents", SupportCatalogue.AgentsPerLead), P("lift", SupportCatalogue.LeadLift)),
                    Note("reallife_staff_sup_lead_count", N("agents", SupportCatalogue.AgentsPerLead), P("lift", SupportCatalogue.LeadLift)),
                    Note("reallife_staff_sup_lead_lack")),
                Line(Ids(KeyOf(TalentCatalogue.SupportEngineer)), StaffNeed.Optional,
                    Note("reallife_staff_sup_fixer_does", P("each", SupportCatalogue.FixerCutEach), P("most", SupportCatalogue.FixerCutMost)),
                    Note("reallife_staff_sup_fixer_count", P("each", SupportCatalogue.FixerCutEach), P("most", SupportCatalogue.FixerCutMost), N("people", SupportCatalogue.FixerCutMost / SupportCatalogue.FixerCutEach)),
                    Note("reallife_staff_sup_fixer_lack")),
                Line(Ids(KeyOf(TalentCatalogue.AccountManager)), StaffNeed.Optional,
                    Note("reallife_staff_sup_account_does", N("business", SupportCatalogue.AccountsPerManager[1]), N("enterprise", SupportCatalogue.AccountsPerManager[2]), P("floor", 1000 - SupportCatalogue.AccountFloor)),
                    Note("reallife_staff_sup_account_count", N("business", SupportCatalogue.AccountsPerManager[1]), N("enterprise", SupportCatalogue.AccountsPerManager[2]),
                        N("business_premium", SupportCatalogue.AccountsPerManager[1] / 2), N("enterprise_premium", SupportCatalogue.AccountsPerManager[2] / 2)),
                    Note("reallife_staff_sup_account_lack", P("floor", 1000 - SupportCatalogue.AccountFloor)))
            };
            var wanted = new int[8];
            int count = FirmsRules.Wanted((int)FirmKind.Support, wanted);
            var names = new string[count];
            for (int i = 0; i < count; i++)
            {
                names[i] = KeyOf(wanted[i]);
            }
            var also = new List<StaffNote>(3);
            if (count > 0)
            {
                also.Add(Links("reallife_staff_firm_also_wanted", names));
            }
            also.Add(Note("reallife_staff_sup_also"));
            also.Add(Note("reallife_staff_firm_also_open"));
            return new StaffPlace(id, lines.ToArray(), also.ToArray());
        }
    }
}
