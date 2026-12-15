using RealLifeOverhaul.Sessions;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The words of partnerships as whole text keys, one array for each thing said, and the seeded pick of a variant for a line the player sees more than once. No game type, so a check
    /// holds every key against the locales. The director fills the placeholders. Game-free.
    /// </summary>
    public static class PartnerText
    {
        // ---------------------------------------------------------------- the four terms, as the desk's choices name them (their trade-offs are the key and "_trade")
        public static readonly string[] HelpKeys = { "reallife_tech_desk_partner_help_light", "reallife_tech_desk_partner_help_full", "reallife_tech_desk_partner_help_lead" };
        public static readonly string[] BringsKeys = { "reallife_tech_desk_partner_bring_none", "reallife_tech_desk_partner_bring_money", "reallife_tech_desk_partner_bring_reach" };
        public static readonly string[] CostsKeys = { "reallife_tech_desk_partner_costs_effort", "reallife_tech_desk_partner_costs_they", "reallife_tech_desk_partner_costs_you" };
        public static readonly string[] TermKeys = { "reallife_tech_desk_partner_term_half", "reallife_tech_desk_partner_term_year", "reallife_tech_desk_partner_term_two" };

        public static readonly string[] StepKeys =
        {
            "reallife_tech_desk_partner_step_help", "reallife_tech_desk_partner_step_bring", "reallife_tech_desk_partner_step_costs", "reallife_tech_desk_partner_step_term"
        };

        /// <summary>
        /// The four steps of the talks at the desk, each of three choices with the minutes the catalogue gives it, built from the keys above (a choice's trade-off is its key and "_trade"):
        /// the one place the session's steps are written, for the wiring to hand the sessions' registry and for the checks to hold whole.
        /// </summary>
        public static SessionStep[] Steps() => new[]
        {
            Step(StepKeys[0], HelpKeys, PartnerCatalogue.HelpMinutes), Step(StepKeys[1], BringsKeys, PartnerCatalogue.BringsMinutes), Step(StepKeys[2], CostsKeys, PartnerCatalogue.CostsMinutes),
            Step(StepKeys[3], TermKeys, PartnerCatalogue.TermMinutes)
        };

        private static SessionStep Step(string title, string[] keys, int[] minutes)
        {
            var choices = new SessionChoice[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                choices[i] = new SessionChoice { NameKey = keys[i], TradeKey = keys[i] + "_trade", Minutes = minutes[i] };
            }
            return new SessionStep { TitleKey = title, Choices = choices };
        }

        /// <summary>How a partner receives terms: hard, open, keen (<see cref="PartnerRules.Mood"/>).</summary>
        public static readonly string[] MoodKeys = { "reallife_tech_partner_mood_hard", "reallife_tech_partner_mood_open", "reallife_tech_partner_mood_keen" };

        // ---------------------------------------------------------------- what the desk says when the partner signs or says no (several lines for each, chosen by a seeded roll)
        public static readonly string[] SignedKeys =
        {
            "reallife_tech_desk_partner_signed_1", "reallife_tech_desk_partner_signed_2", "reallife_tech_desk_partner_signed_3", "reallife_tech_desk_partner_signed_4"
        };

        public static readonly string[] RefusedNameKeys =
        {
            "reallife_tech_desk_partner_refused_name_1", "reallife_tech_desk_partner_refused_name_2", "reallife_tech_desk_partner_refused_name_3"
        };

        public static readonly string[] RefusedAskKeys =
        {
            "reallife_tech_desk_partner_refused_ask_1", "reallife_tech_desk_partner_refused_ask_2", "reallife_tech_desk_partner_refused_ask_3"
        };

        /// <summary>A refusal that neither the firm's name nor the terms explain: the roll fell the other way. The same placeholders as the other two.</summary>
        public static readonly string[] RefusedLuckKeys =
        {
            "reallife_tech_desk_partner_refused_luck_1", "reallife_tech_desk_partner_refused_luck_2", "reallife_tech_desk_partner_refused_luck_3"
        };

        /// <summary>The lines of a refusal for a reason (<see cref="PartnerNoBy"/>).</summary>
        public static string[] RefusedKeys(int by) => by == PartnerNoBy.Name ? RefusedNameKeys : by == PartnerNoBy.Ask ? RefusedAskKeys : RefusedLuckKeys;

        /// <summary>What a signed deal says it brings, one sentence for each thing brought: people only, money up front, sales and money, sales alone (a startup has no money to put up).</summary>
        public static readonly string[] ExtraKeys =
        {
            "reallife_tech_desk_partner_extra_people", "reallife_tech_desk_partner_extra_money", "reallife_tech_desk_partner_extra_reach", "reallife_tech_desk_partner_extra_sales"
        };

        // ---------------------------------------------------------------- the end of a deal, by why (PartnerEnd), with the sentence for what was owed or let go
        public static readonly string[] EndKeys =
        {
            string.Empty, "reallife_tech_partner_end_term", "reallife_tech_partner_end_called", "reallife_tech_partner_end_gone", "reallife_tech_partner_end_partner", "reallife_tech_partner_end_name"
        };

        public static readonly string[] EndMoneyKeys =
        {
            string.Empty, "reallife_tech_partner_end_term_forgiven", "reallife_tech_partner_end_called_owed", "reallife_tech_partner_end_gone_owed", "reallife_tech_partner_end_partner_forgiven",
            "reallife_tech_partner_end_name_forgiven"
        };

        /// <summary>The line of an end: the one with a sum in it when there is a sum, else the plain one. Empty for no end.</summary>
        public static string EndKey(int why, bool money)
        {
            if (why <= 0 || why >= EndKeys.Length)
            {
                return string.Empty;
            }
            return money ? EndMoneyKeys[why] : EndKeys[why];
        }

        /// <summary>The sentence of what a signed deal brings: people only, money up front, sales with money, or sales alone (a startup has no money to put up, so it asks for sales alone).</summary>
        public static string Extra(int brings, bool advance)
        {
            return ExtraKeys[brings == PartnerCatalogue.BringsPeople || (brings == PartnerCatalogue.BringsMoney && !advance) ? 0 : brings == PartnerCatalogue.BringsMoney ? 1 : advance ? 2 : 3];
        }

        /// <summary>A line of several, chosen by the save's seed, the product and the day: the same on every machine and for every reload.</summary>
        public static string Pick(string[] keys, int seed, int productId, int day)
        {
            return keys[TechRandom.Range(seed, productId, day, 7, 0, keys.Length - 1)];
        }

        public static string Help(int help) => HelpKeys[Clamp(help)];

        public static string Brings(int brings) => BringsKeys[Clamp(brings)];

        public static string Costs(int costs) => CostsKeys[Clamp(costs)];

        public static string Term(int term) => TermKeys[Clamp(term)];

        public static string Mood(int odds) => MoodKeys[PartnerRules.Mood(odds)];

        private static int Clamp(int choice) => choice < 0 ? 0 : choice >= PartnerCatalogue.Terms ? PartnerCatalogue.Terms - 1 : choice;
    }
}
