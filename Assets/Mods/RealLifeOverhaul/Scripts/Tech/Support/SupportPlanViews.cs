namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A support company's plan (<see cref="SupportPlan"/>) as a section of its page: the same title and the same choice of a number as a product's plan (<see cref="PlanViews"/>), so both
    /// interfaces draw it and set its number as they do there (TechApp.Plan, TechLive.Plan). Game-free.
    /// </summary>
    public static class SupportPlanViews
    {
        private const string Fixer = "reallife_talent_role_support_engineer";

        // The roles' names by SupportCraft.
        private static readonly string[] Names = { "reallife_talent_role_support_agent", "reallife_talent_role_support_team_lead", "reallife_talent_role_account_manager" };

        private static ViewLine Line(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = key, Tone = tone, Pairs = pairs };

        // Tenths of a person as a figure: "2.4".
        private static string Tenths(long tenths, IStudioFormat fmt) => fmt.Whole(tenths / 10) + "." + (tenths % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// The section: the tickets the figures are for and the choice of them, each role against who was at work yesterday with the people to take on, what the support engineers take out and
        /// what one more would save, the share yesterday's team answers, a rule of thumb by service level, and how the plan counts.
        /// </summary>
        public static ViewSection Section(SupportPlan r, IStudioFormat fmt)
        {
            var sec = new ViewSection { TitleKey = PlanViews.TitleKey };
            sec.Lines.Add(Line(!r.AsAsked ? "reallife_sup_plan_for_wanted" : r.Asked > 0 ? "reallife_sup_plan_for_now" : "reallife_sup_plan_for_hundred", ViewTone.Plain,
                "wanted", fmt.Whole(r.Wanted), "asked", fmt.Whole(r.Asked)));
            sec.Choices.Add(PlanViews.WantChoice("reallife_sup_plan_label", "reallife_sup_plan_want_now", "reallife_sup_plan_type_placeholder", r.AsAsked ? 0 : r.Wanted, fmt));
            for (int i = 0; i < SupportCraft.Count; i++)
            {
                int more = r.More(i), spare = r.Spare(i);
                string key = i == SupportCraft.Manager && r.Need[i] == 0 && r.HaveDays[i] == 0 ? "reallife_sup_plan_role_none" : more > 0 ? "reallife_sup_plan_role_short"
                    : spare > 0 ? "reallife_sup_plan_role_spare" : "reallife_sup_plan_role_met";
                sec.Lines.Add(Line(key, more > 0 ? ViewTone.Warn : ViewTone.Plain, "role", fmt.Text(Names[i]), "need", fmt.Whole(r.Need[i]), "have", FirmsRules.PeopleText(r.HaveDays[i]),
                    "more", fmt.Whole(more), "spare", fmt.Whole(spare)));
            }
            sec.Lines.Add(Line(r.NextTenths > 0 ? "reallife_sup_plan_fixers" : "reallife_sup_plan_fixers_most", ViewTone.Plain, "role", fmt.Text(Fixer), "have", FirmsRules.PeopleText(r.FixerDays),
                "cut", SectorViews.Pct(r.Cut, fmt), "agents", Tenths(r.NextTenths, fmt)));
            sec.Lines.Add(Line("reallife_sup_plan_share", r.Share >= 1000 ? ViewTone.Good : ViewTone.Warn, "share", fmt.Mille(r.Share)));
            int hundred = PlanRules.Hundred;
            sec.Lines.Add(Line("reallife_sup_plan_thumb", ViewTone.Plain, "tickets", fmt.Whole(hundred), "basic", fmt.Whole(People(hundred, SupportCatalogue.Basic)),
                "standard", fmt.Whole(People(hundred, SupportCatalogue.Standard)), "premium", fmt.Whole(People(hundred, SupportCatalogue.Premium)),
                "agents", fmt.Whole(SupportCatalogue.AgentsPerLead)));
            sec.Lines.Add(Line("reallife_sup_plan_note", ViewTone.Plain, "standard", Tenths(SupportCatalogue.EffortMille[SupportCatalogue.Standard] / 100, fmt),
                "premium", Tenths(SupportCatalogue.EffortMille[SupportCatalogue.Premium] / 100, fmt)));
            return sec;
        }

        /// <summary>The agents, whole people, whose day so many tickets at a level take with no lead and no engineer: the rule of thumb's figures.</summary>
        public static long People(int tickets, int level) => (SupportRules.AgentTenths(SupportRules.Demand(tickets * 1000L, level, 0)) + 9) / 10;
    }
}
