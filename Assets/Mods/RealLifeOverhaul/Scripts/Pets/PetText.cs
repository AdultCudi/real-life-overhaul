using System.Collections.Generic;
using System.Globalization;
using RealLifeOverhaul.Economy;
using UI.Notification;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The pets' words: every line the pages, the panels and the notices show, through the mod's one way of filling a text. Money is always the start's figure with today's prices on it.</summary>
    public static class PetText
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string T(string key) => FinanceText.T(key);

        public static string Fill(string key, params string[] pairs) => FinanceText.Fill(key, pairs ?? System.Array.Empty<string>());

        public static string Whole(int n) => n.ToString(Inv);

        /// <summary>A sum at the start's prices as the game writes money now.</summary>
        public static string Money(int atStart) => FinanceText.Money(Prices.At(atStart));

        public static string KindName(int kind) => T("reallife_pet_kind_" + PetCatalogue.Kind(kind).Id);

        public static string SpeciesName(PetSpecies s) => T("reallife_pet_species_" + (int)s);

        public static string TraitName(int trait) => T("reallife_pet_trait_" + PetCatalogue.Traits[trait].Id);

        public static string MoodName(int tier) => T("reallife_pet_mood_" + tier);

        public static string StageName(int stage) => T("reallife_pet_stage_" + stage);

        public static string BondName(int level) => T("reallife_pet_bond_" + level);

        public static string IllName(int ill) => T("reallife_pet_ill_" + ill);

        public static string ActName(PetAct act) => T("reallife_pet_button_" + act.ToString().ToLowerInvariant());

        public static string ResultKey(PetResult r) => "reallife_pet_result_" + r.ToString().ToLowerInvariant();

        public static string RefusalKey(PetRefusal r) => "reallife_pet_no_" + r.ToString().ToLowerInvariant();

        public static string ShowRefusalKey(PetRefusalShow r) => "reallife_pet_show_no_" + r.ToString().ToLowerInvariant();

        public static string PlanName(int plan) => T("reallife_pet_plan_" + plan);

        /// <summary>The pet's age as "3 years" or "5 months" in the game's years.</summary>
        public static string Age(PetRecord p, int day, int daysPerYear) => Age(PetRules.AgeDays(p, day), daysPerYear);

        /// <summary>An age of so many days in the same words.</summary>
        public static string Age(int days, int daysPerYear)
        {
            int years = days / System.Math.Max(8, daysPerYear);
            if (years >= 1)
            {
                return Fill(years == 1 ? "reallife_pet_age_year" : "reallife_pet_age_years", "n", Whole(years));
            }
            int months = System.Math.Max(1, days * 12 / System.Math.Max(8, daysPerYear));
            return Fill(months == 1 ? "reallife_pet_age_month" : "reallife_pet_age_months", "n", Whole(months));
        }

        /// <summary>"today", "tomorrow" or "in 5 days".</summary>
        public static string When(int days) =>
            days <= 0 ? T("reallife_pet_when_today") : days == 1 ? T("reallife_pet_when_tomorrow") : Fill("reallife_pet_when_days", "n", Whole(days));

        /// <summary>The notice's data: pairs of a name and its words.</summary>
        public static Dictionary<string, string> Data(params string[] pairs)
        {
            var data = new Dictionary<string, string>(4);
            for (int i = 0; pairs != null && i + 1 < pairs.Length; i += 2)
            {
                data[pairs[i]] = pairs[i + 1] ?? string.Empty;
            }
            return data;
        }

        /// <summary>A notice on the screen (the game's own, by its key). Not shown for no key.</summary>
        public static void Say(NotificationType type, string key, params string[] pairs)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            Notifications.Show(type, key, Data(pairs), 10f);
        }
    }
}
