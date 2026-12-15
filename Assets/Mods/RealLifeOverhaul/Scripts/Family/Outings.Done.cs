using System.Globalization;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// Days out with a child, what happens when one is done: Leisure's events (fishing, a landmark, a film) and the treat at the door credit it through
    /// <see cref="Finish"/>: closeness by the kind's gain (a third inside the gap since the last one), the Joy mood on a whole gain, the day and the count kept, the first of
    /// each kind remembered, and a notice with the figure. COST: none per frame; it runs once, when something is done.
    /// </summary>
    internal static partial class Outings
    {
        // Five kinds in OutingRules.Kinds' order; each notice comes in three lines for a whole gain and one for a third of it.
        private static readonly string[][] Done =
        {
            new[] { "reallife_family_outing_done_golf_1", "reallife_family_outing_done_golf_2", "reallife_family_outing_done_golf_3" },
            new[] { "reallife_family_outing_done_fish_1", "reallife_family_outing_done_fish_2", "reallife_family_outing_done_fish_3" },
            new[] { "reallife_family_outing_done_sights_1", "reallife_family_outing_done_sights_2", "reallife_family_outing_done_sights_3" },
            new[] { "reallife_family_outing_done_film_1", "reallife_family_outing_done_film_2", "reallife_family_outing_done_film_3" },
            new[] { "reallife_family_outing_done_treat_1", "reallife_family_outing_done_treat_2", "reallife_family_outing_done_treat_3" }
        };
        private static readonly string[] Less =
        {
            "reallife_family_outing_less_golf", "reallife_family_outing_less_fish", "reallife_family_outing_less_sights", "reallife_family_outing_less_film", "reallife_family_outing_less_treat"
        };
        private static readonly string[] Memories =
        {
            "reallife_family_memory_out_golf", "reallife_family_memory_out_fish", "reallife_family_memory_out_sights", "reallife_family_memory_out_film", "reallife_family_memory_out_treat"
        };
        private static readonly int[] LastDone = { -1, -1, -1, -1, -1 };

        /// <summary>
        /// Leisure ended something: a cast line, a selfie at a landmark (played out) or a show watched long enough for a verdict (the stars are the score). Credits the
        /// armed day out when it is of that kind. Nothing otherwise.
        /// </summary>
        public static void Heard(string kind, int score, bool played)
        {
            Errand e = Armed();
            if (e == null || e.Kind != kind || !played || !Settings.FamilyOutings || !InWindow(e))
            {
                return;   // a day out planned for tomorrow is not done by tonight's cast, selfie or film
            }
            ChildRecord c = Of(e);
            if (c == null)
            {
                return;
            }
            FamilyState.S.Errands.Remove(e);
            FamilyPlaces.Unguide();
            Finish(c, kind, kind == OutingRules.Film ? score : 0);
        }

        /// <summary>The key at the restaurant's door: pays for the two, an hour passes, the player is fed, then it is done.</summary>
        public static void Treat(Errand errand)
        {
            ChildRecord c = Of(errand);
            FamilyDirector director = FamilyDirector.Instance;
            if (c == null)
            {
                FamilyState.S.Errands.Remove(errand);
                FamilyPlaces.Unguide();
                return;
            }
            int bill = FamilyBalance.OutingTreat;
            if (!FamilyTalk.Pay(bill, "reallife_transaction_family_outing"))
            {
                return;   // the game's own notice says so; the day out stays armed for when the player can
            }
            FamilyState.MoneyOut(bill, 4);
            FamilyState.S.Errands.Remove(errand);
            FamilyPlaces.Unguide();
            director.Pass("reallife_family_passage_treat", OutingRules.TreatHours, OutingsGame.Fed, () => Finish(c, OutingRules.Treat, 0));
        }

        private static void Finish(ChildRecord c, string kind, int stars)
        {
            int index = OutingRules.Index(kind);
            if (c == null || index < 0)
            {
                return;
            }
            int today = TimeHelper.CurrentDay;
            float gain = OutingRules.Worth(OutingRules.FullGain(kind, stars), c.LastOuting, today, out bool mood);
            int since = OutingRules.Since(c.LastOuting, today);
            float before = c.Closeness;
            c.Closeness = Mathf.Min(100f, c.Closeness + gain);
            c.LastOuting = today;
            c.Outings++;
            bool first = OutingRules.First(c.OutingKinds, kind);
            c.OutingKinds |= OutingRules.Bit(kind);
            if (mood)
            {
                FamilyModifiers.Add(FamilyModifiers.Joy);
            }
            if (first)
            {
                FamilyState.Remember(Memories[index], c.Name);
            }
            Args a = Args.Us.Kid(c.Name);
            a.N = gain.ToString("0.#", CultureInfo.InvariantCulture);
            FamilyText.Good(mood ? FamilyText.Pick(Done[index], ref LastDone[index]) : Less[index], a);
            if (Meta.Dev.Verbose)
            {
                FamilyDirector.Logger?.Info("Family check (outing): " + kind + " done with " + c.Name + ", closeness " + before.ToString("0.0", CultureInfo.InvariantCulture) + " to "
                    + c.Closeness.ToString("0.0", CultureInfo.InvariantCulture) + " (wanted +" + gain.ToString("0.#", CultureInfo.InvariantCulture) + ", last outing "
                    + (since < 0 ? "never" : since + " days ago") + (mood ? ", whole gain" : ", a third of it") + "): PASS.");
            }
        }
    }
}
