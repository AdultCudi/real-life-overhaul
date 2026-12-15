using System.Collections.Generic;
using System.Globalization;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Family
{
    /// <summary>What a day at the office with the children came to, from <see cref="FamilyApi.OfficeDay"/>: the children who came and what moved, or why nothing did.</summary>
    public struct OfficeResult
    {
        public int Credited;         // the children credited; 0 when nothing was done
        public string Names;         // who came, as a sentence's list ("Mia and Leo")
        public string Figures;       // what moved for each, "Mia +6, Leo +2"
        public int Lunch;            // what the lunch cost, 0 for no lunch
        public string Key;           // the notice for the way chosen (a text key); null when nothing was done
        public string Refusal;       // why nothing was done (a text key); null when something was
    }

    /// <summary>
    /// The office day, the part of days out that is a desk session at the player's own office (Wiring.FamilyVisitLinks holds the session; the rules are
    /// OutingRules): which children come, why it cannot be held, what the way chosen is worth to each of them and what the lunch costs. COST: nothing per frame; it runs
    /// when the desk's panel is built and once when the session is sat whole.
    /// </summary>
    internal static partial class Outings
    {
        // The notice of the way chosen, three lines each (show them round, lunch with the team, their own seat), by a roll of the day.
        private static readonly string[][] Visit =
        {
            new[] { "reallife_family_visit_done_round_1", "reallife_family_visit_done_round_2", "reallife_family_visit_done_round_3" },
            new[] { "reallife_family_visit_done_lunch_1", "reallife_family_visit_done_lunch_2", "reallife_family_visit_done_lunch_3" },
            new[] { "reallife_family_visit_done_desk_1", "reallife_family_visit_done_desk_2", "reallife_family_visit_done_desk_3" }
        };

        private static bool _visitHeld;

        /// <summary>
        /// Once a second while family life runs (and once with false when it stops): the office day is on the sessions' list while the option and the children's side of
        /// family life are on, taken off when they are not, so a desk never offers a day nobody can hold. Told to Wiring through the bridge only when it changes.
        /// </summary>
        public static void Hold(bool run)
        {
            bool want = run && Settings.FamilyOutings && Settings.FamilyChildren && FamilyState.Loaded;
            if (want == _visitHeld)
            {
                return;
            }
            _visitHeld = want;
            FamilyBridges.OfficeVisit?.Invoke(want);
        }

        /// <summary>The door to the sessions' list was changed: what was told it is not known, so the next tick tells it again.</summary>
        public static void Forget()
        {
            _visitHeld = false;
        }

        // Whether a child comes to the office: at home (not with the other parent), not grown, five or over.
        private static bool Comes(ChildRecord c)
        {
            return c != null && !c.Grown && !c.Away && OutingRules.OfficeEligible(c.Age);
        }

        /// <summary>How many children would come to the office today.</summary>
        public static int OfficeCount()
        {
            List<ChildRecord> kids = FamilyState.S.Children;
            int n = 0;
            for (int i = 0; i < kids.Count; i++)
            {
                n += Comes(kids[i]) ? 1 : 0;
            }
            return n;
        }

        /// <summary>
        /// Why the office day cannot be held now (a text key), or null: the option or family life is off, no child is old enough and at home, or the children are with
        /// the other parent this weekend. A pregnancy or a hard time does not stop it.
        /// </summary>
        public static string OfficeBlock()
        {
            if (!FamilyApi.Active || !Settings.FamilyOutings || !Settings.FamilyChildren)
            {
                return "reallife_family_visit_off";
            }
            if (OfficeCount() == 0)
            {
                return "reallife_family_visit_nobody";
            }
            return Children.AwayThisWeekend(TimeHelper.CurrentDay) ? "reallife_family_visit_away" : null;
        }

        /// <summary>
        /// Why the way chosen cannot begin now (a text key), or null: the lunch costs more than the player has on them. Asked when Begin is pressed, so that no time is
        /// sat for a day that cannot be paid at its end.
        /// </summary>
        public static string OfficeCannotPay(int choice)
        {
            int lunch = choice == OutingRules.OfficeLunch ? FamilyBalance.OfficeLunch(OfficeCount()) : 0;
            return Short(lunch) ? "reallife_family_visit_poor_begin" : null;
        }

        // Whether the money in hand falls short of a lunch's bill.
        private static bool Short(int lunch)
        {
            return lunch > 0 && (SaveGameManager.Current == null || SaveGameManager.Current.Money < lunch);
        }

        /// <summary>The children who would come, named for a page or a notice: "Mia", "Mia and Leo", "Mia, Leo and Zoe"; empty for none.</summary>
        public static string OfficeNames()
        {
            var names = new List<string>(FamilyBalance.MaxChildren);
            List<ChildRecord> kids = FamilyState.S.Children;
            for (int i = 0; i < kids.Count; i++)
            {
                if (Comes(kids[i]))
                {
                    names.Add(kids[i].Name);
                }
            }
            return Listed(names);
        }

        internal static string Listed(List<string> names)
        {
            if (names.Count == 0)
            {
                return string.Empty;
            }
            if (names.Count == 1)
            {
                return names[0];
            }
            return FamilyText.T("reallife_family_visit_and", new Args { Text = string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()), Child = names[names.Count - 1] });
        }

        /// <summary>
        /// The time was sat: every child who comes grows closer by the way's gain (a third inside the gap since their last day out, and no mood), the lunch is paid, the
        /// day and the counts kept, the first office day of each remembered. Nothing changes and a reason is given when it cannot be held or the lunch cannot be paid.
        /// </summary>
        public static OfficeResult OfficeDay(int choice, string business, int day)
        {
            var result = new OfficeResult();
            string block = OfficeBlock();
            if (block != null)
            {
                result.Refusal = block;
                return result;
            }
            List<ChildRecord> kids = FamilyState.S.Children;
            int count = OfficeCount();
            int lunch = choice == OutingRules.OfficeLunch ? FamilyBalance.OfficeLunch(count) : 0;
            if (Short(lunch))
            {
                result.Refusal = "reallife_family_visit_poor";
                result.Lunch = lunch;
                return result;
            }
            if (lunch > 0 && !FamilyTalk.Pay(lunch, "reallife_transaction_family_outing"))
            {
                result.Refusal = "reallife_family_visit_poor";
                result.Lunch = lunch;
                return result;
            }
            if (lunch > 0)
            {
                FamilyState.MoneyOut(lunch, 4);
            }
            float full = OutingRules.OfficeGain(choice);
            var names = new List<string>(count);
            var figures = new System.Text.StringBuilder();
            bool anyMood = false;
            for (int i = 0; i < kids.Count; i++)
            {
                ChildRecord c = kids[i];
                if (!Comes(c))
                {
                    continue;
                }
                float gain = OutingRules.Worth(full, c.LastOuting, day, out bool mood);
                float before = c.Closeness;
                c.Closeness = Mathf.Min(100f, c.Closeness + gain);
                c.LastOuting = day;
                c.Outings++;
                c.Visits++;
                bool first = (c.OutingKinds & OutingRules.OfficeBit) == 0;
                c.OutingKinds |= OutingRules.OfficeBit;
                anyMood |= mood;
                if (first)
                {
                    FamilyState.Remember("reallife_family_memory_out_office", c.Name);
                }
                names.Add(c.Name);
                figures.Append(figures.Length > 0 ? ", " : string.Empty).Append(c.Name).Append(" +").Append(gain.ToString("0.#", CultureInfo.InvariantCulture));
                if (Meta.Dev.Verbose)
                {
                    FamilyDirector.Logger?.Info("Family check (office): " + c.Name + " closeness " + before.ToString("0.0", CultureInfo.InvariantCulture) + " to "
                        + c.Closeness.ToString("0.0", CultureInfo.InvariantCulture) + " (wanted +" + gain.ToString("0.#", CultureInfo.InvariantCulture)
                        + (mood ? ", whole gain" : ", a third of it") + "): PASS.");
                }
            }
            if (anyMood)
            {
                FamilyModifiers.Add(FamilyModifiers.Joy);
            }
            int way = choice >= 0 && choice < Visit.Length ? choice : 0;
            result.Credited = names.Count;
            result.Names = Listed(names);
            result.Figures = figures.ToString();
            result.Lunch = lunch;
            result.Key = Visit[way][((day * 7 + way) % Visit[way].Length + Visit[way].Length) % Visit[way].Length];
            if (Meta.Dev.Verbose)
            {
                FamilyDirector.Logger?.Info("Sessions check (family visit): " + names.Count + " child(ren) at the desk of " + business + ", choice " + way + ", " + result.Figures
                    + ", lunch " + (lunch > 0 ? "charged " + lunch : "not charged") + ": " + (names.Count > 0 ? "PASS" : "FAIL") + ".");
            }
            return result;
        }
    }
}
