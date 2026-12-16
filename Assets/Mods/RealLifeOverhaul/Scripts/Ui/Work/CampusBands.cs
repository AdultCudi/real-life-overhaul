using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// What fills the feet of the Campus pages, built from plain facts by the live source and the previews alike: the skills' strongest and weakest and the courses
    /// that would help, the family's funds against what a degree costs, and the schools' best results and free places. Game-free.
    /// </summary>
    public static class CampusBands
    {
        /// <summary>A lever of a school or a university as a row of its detail: what it is, where it stands, and its minus and plus (an act with a reason is at its end and greyed).</summary>
        public static WorkFormRow Lever(string label, string figure, WorkAct less, WorkAct more) =>
            new WorkFormRow { Field = WorkField.Nudge, Label = label, Value = figure, Act = less, Act2 = more };

        /// <summary>A person of a detail with what can be done with them at their right (null for nothing): a candidate for the headship, a child of school age.</summary>
        public static WorkFormRow Person(string name, string line, string right, WorkAct act) =>
            new WorkFormRow { Field = WorkField.Person, Person = new WorkPerson { Name = name, Role = line, Right = right }, Act = act };

        /// <summary>The level of a skill in a word: the four steps of its points.</summary>
        public static string Level(UtilitiesWords w, int points)
        {
            return points < 25 ? w.T("reallife_work_level_novice", "Novice") : points < 50 ? w.T("reallife_work_level_competent", "Competent")
                : points < 75 ? w.T("reallife_work_level_skilled", "Skilled") : w.T("reallife_work_level_expert", "Expert");
        }

        /// <summary>A skill's line under its name: its level, and where it was learned.</summary>
        public static string SkillLine(UtilitiesWords w, int points, string place) => w.F("reallife_work_skill_line", "{level}, {place}", "level", Level(w, points), "place", place);

        /// <summary>The skills page's foot: what is strongest and weakest, and the courses that would raise the weakest (each with what it adds and its fee).</summary>
        public static void SkillsBands(UtilitiesWords w, WorkTab t, string strongest, string weakest, int average, string[] courses, string[] adds, string[] fees,
            UiIcon[] rustyIcons, string[] rustyNames, string[] rustyBest, string[] rustyDrop)
        {
            var figures = new WorkFormBand { Title = w.T("reallife_work_band_skill_figures", "Where you stand") };
            figures.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_skill_strongest", "Strongest"), Value = strongest });
            figures.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_skill_weakest", "Weakest"), Value = weakest });
            figures.Rows.Add(new WorkFormRow { Field = WorkField.Bar, Bar = new WorkBar { Label = w.T("reallife_work_skill_average", "Average level"), Value = Math.Max(0, Math.Min(100, average)) } });
            figures.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_skill_known", "Skills you have"), Value = t.Skills.Count.ToString() });
            t.Below.Add(figures);
            WorkFormBand help = CourseTiles(w.T("reallife_work_band_courses_help", "Courses that would help"), courses, adds, fees);
            if (help.Rows.Count > 0)
            {
                t.Below.Add(help);
            }
            SkillLevels(w, t);
            if (rustyNames.Length > 0)
            {
                var rusty = new WorkFormBand { Title = w.T("reallife_work_band_rusty", "Gone rusty") };
                for (int i = 0; i < rustyNames.Length && i < 3; i++)
                {
                    rusty.Rows.Add(new WorkFormRow { Field = WorkField.Tile, Icon = rustyIcons[i], Label = rustyNames[i], Hint = rustyBest[i], Value = rustyDrop[i] });
                }
                t.Below.Add(rusty);
            }
        }

        // The skills by level, and the three nearest the next one (each with what is left to go).
        private static void SkillLevels(UtilitiesWords w, WorkTab t)
        {
            var counts = new int[4];
            var near = new List<int>(t.Skills.Count);
            for (int i = 0; i < t.Skills.Count; i++)
            {
                int v = t.Skills[i].Value;
                counts[Math.Min(3, v / 25)]++;
                if (v < 75)
                {
                    near.Add(i);
                }
            }
            near.Sort((a, b) => (25 - t.Skills[a].Value % 25).CompareTo(25 - t.Skills[b].Value % 25));
            string[] names = { w.T("reallife_work_level_novice", "Novice"), w.T("reallife_work_level_competent", "Competent"), w.T("reallife_work_level_skilled",
                "Skilled"), w.T("reallife_work_level_expert", "Expert") };
            var by = new string[4];
            for (int i = 0; i < 4; i++)
            {
                by[i] = counts[3 - i].ToString();
            }
            t.Below.Add(WorkBands.Pairs(w.T("reallife_work_band_by_level", "Your skills by level"), new[] { names[3], names[2], names[1], names[0] }, by));
            int n = Math.Min(3, near.Count);
            var icons = new UiIcon[n];
            var labels = new string[n];
            var hints = new string[n];
            var values = new string[n];
            for (int i = 0; i < n; i++)
            {
                int v = t.Skills[near[i]].Value, next = (v / 25 + 1) * 25;
                icons[i] = near[i] < t.SkillIcons.Count ? t.SkillIcons[near[i]] : UiIcon.Cap;
                labels[i] = t.Skills[near[i]].Label;
                hints[i] = w.F("reallife_work_next_level", "{level} at {n}", "level", names[Math.Min(3, next / 25)], "n", next.ToString());
                values[i] = w.F("reallife_work_n_to_go", "{n} to go", "n", (next - v).ToString());
            }
            WorkBands.AddIfAny(t.Below, WorkBands.Tiles(w.T("reallife_work_band_next_level", "Closest to a new level"), icons, labels, hints, values));
        }

        /// <summary>A band of courses, each a tile with what it adds under its name and its fee at the right: the foot of Skills and of Results.</summary>
        public static WorkFormBand CourseTiles(string title, string[] courses, string[] adds, string[] fees, int most = 3)
        {
            var band = new WorkFormBand { Title = title };
            for (int i = 0; i < courses.Length && i < most; i++)
            {
                band.Rows.Add(new WorkFormRow { Field = WorkField.Tile, Icon = UiIcon.Cap, Label = courses[i], Hint = adds[i], Value = fees[i] });
            }
            return band;
        }

        /// <summary>The family page's foot: the funds the children have, against what the degrees on offer cost.</summary>
        public static void FamilyBand(UtilitiesWords w, WorkFormModel form, string funds, int offers, string cost, string toPay)
        {
            var band = new WorkFormBand { Title = w.T("reallife_work_band_family_funds", "Funds and costs") };
            band.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_family_funds", "College funds in all"), Value = funds });
            band.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_family_offers", "Degrees on offer"), Value = offers.ToString() });
            band.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_family_cost", "What they cost"), Value = cost });
            band.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_family_to_pay", "You would pay after the funds"), Value = toPay });
            form.Right.Add(band);
        }

        /// <summary>
        /// The family page's record: the children at university (their degree, its days and what the player paid), the tutoring given and the student loan.
        /// A band is left out when there is nothing to say in it.
        /// </summary>
        public static void FamilyRecord(UtilitiesWords w, WorkFormModel form, UiIcon[] icons, string[] degrees, string[] hints, string[] paid, string taught,
            string owed, string borrowed, string repaid)
        {
            WorkBands.AddIfAny(form.Left, WorkBands.Tiles(w.T("reallife_work_band_at_university", "At university"), icons, degrees, hints, paid));
            if (!string.IsNullOrEmpty(borrowed))
            {
                var loan = new WorkFormBand { Title = w.T("reallife_work_band_loan", "Student loan") };
                loan.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_loan_owed", "Still owed"), Value = owed });
                loan.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_loan_borrowed", "Borrowed in all"), Value = borrowed });
                loan.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_loan_repaid", "Repaid"), Value = repaid });
                form.Right.Add(loan);
            }
            if (!string.IsNullOrEmpty(taught))
            {
                // in the column that is shorter: the degrees and the study on the left already run longer than the funds and the loan on the right
                var tutoring = new WorkFormBand { Title = w.T("reallife_work_band_tutoring", "Tutoring given") };
                tutoring.Rows.Add(new WorkFormRow { Field = WorkField.Label, Label = w.T("reallife_work_taught_time", "Time with pupils"), Value = taught });
                form.Right.Add(tutoring);
            }
        }

        /// <summary>
        /// What the whole catalogue holds that a subject filter hides, made from the course rows' own figures (the fee and the length in days, in their values): the
        /// cheapest courses and the shortest. One maker for the live courses and the previews.
        /// </summary>
        public static void Picks(UtilitiesWords w, List<WorkFormBand> into, List<WorkRow> rows)
        {
            if (rows.Count < 4)
            {
                return;
            }
            for (int pass = 0; pass < 2; pass++)
            {
                int by = pass;   // 0: the fee, 1: the length
                var order = new List<WorkRow>(rows);
                order.RemoveAll(r => r.Values.Length < 2 || (by == 1 && r.Values[1] <= 0));
                order.Sort((a, b) => a.Values[by] != b.Values[by] ? a.Values[by].CompareTo(b.Values[by]) : a.Id.CompareTo(b.Id));
                var band = new WorkFormBand { Title = pass == 0 ? w.T("reallife_work_band_cheapest", "Cheapest to take") : w.T("reallife_work_band_shortest", "Shortest courses") };
                for (int i = 0; i < order.Count && i < 3; i++)
                {
                    band.Rows.Add(new WorkFormRow { Field = WorkField.Tile, Icon = order[i].Icon, Label = order[i].Name, Hint = order[i].Sub,
                        Value = pass == 0 ? order[i].FootRight : order[i].FootLeft });
                }
                WorkBands.AddIfAny(into, band);
            }
        }

        /// <summary>
        /// The transcript in numbers, made from its own lines: the best and the lowest exam, and the attendance on average. Left out with no graded exam to say it of,
        /// so the figures are never about nothing.
        /// </summary>
        public static void MarkFigures(UtilitiesWords w, WorkStatement s)
        {
            int graded = 0, best = 0, lowest = 100, seen = 0, attended = 0;
            for (int t = 0; t < s.Terms.Count; t++)
            {
                for (int i = 0; i < s.Terms[t].Marks.Count; i++)
                {
                    WorkMark m = s.Terms[t].Marks[i];
                    if (m.ExamGrade >= 0)
                    {
                        graded++;
                        best = Math.Max(best, m.ExamGrade);
                        lowest = Math.Min(lowest, m.ExamGrade);
                    }
                    if (m.AttendanceGrade >= 0)
                    {
                        seen++;
                        attended += m.AttendanceGrade;
                    }
                }
            }
            if (graded == 0)
            {
                return;
            }
            s.Below.Add(WorkBands.Pairs(w.T("reallife_work_band_marks_numbers", "Your marks in numbers"),
                new[] { w.T("reallife_work_marks_best", "Best exam"), w.T("reallife_work_marks_lowest", "Lowest exam"), w.T("reallife_work_marks_attendance", "Attendance on average") },
                new[] { best + "%", lowest + "%", (seen > 0 ? attended / seen : 0) + "%" }));
        }

        /// <summary>The schools page's foot, made from its rows: the schools with the best results, and the ones with the most places free.</summary>
        public static void SchoolsBands(UtilitiesWords w, WorkTab t)
        {
            int n = t.Rows.Count;
            if (n == 0)
            {
                return;
            }
            var byResults = new List<int>(n);
            var byFree = new List<int>(n);
            var free = new int[n];
            for (int i = 0; i < n; i++)
            {
                byResults.Add(i);
                byFree.Add(i);
                string[] parts = (t.Rows[i].Cells.Length > 2 ? t.Rows[i].Cells[2] : string.Empty).Split('/');
                free[i] = parts.Length == 2 && int.TryParse(parts[0].Trim(), out int pupils) && int.TryParse(parts[1].Trim(), out int places) ? Math.Max(0, places - pupils) : 0;
            }
            byResults.Sort((a, b) => t.Rows[b].Values[3].CompareTo(t.Rows[a].Values[3]));
            byFree.Sort((a, b) => free[b].CompareTo(free[a]));
            var best = new WorkFormBand { Title = w.T("reallife_work_band_best_results", "Best results") };
            for (int k = 0; k < byResults.Count && k < 4; k++)
            {
                WorkRow r = t.Rows[byResults[k]];
                best.Rows.Add(new WorkFormRow { Field = WorkField.Tile, Icon = UiIcon.Building, Label = r.Name, Hint = r.Cells[1], Value = r.Values[3].ToString() + "%" });
            }
            t.Below.Add(best);
            var freeBand = new WorkFormBand { Title = w.T("reallife_work_band_free_places", "Most places free") };
            for (int k = 0; k < byFree.Count && k < 4; k++)
            {
                WorkRow r = t.Rows[byFree[k]];
                freeBand.Rows.Add(new WorkFormRow { Field = WorkField.Tile, Icon = UiIcon.Building, Label = r.Name, Hint = r.Cells[1],
                    Value = w.F("reallife_work_n_free", "{n} free", "n", free[byFree[k]].ToString()) });
            }
            t.Below.Add(freeBand);
            // the schools fullest against their places: the ones a family waits longest for
            var fullest = new List<int>(n);
            var share = new int[n];
            for (int i = 0; i < n; i++)
            {
                string[] parts = (t.Rows[i].Cells.Length > 2 ? t.Rows[i].Cells[2] : string.Empty).Split('/');
                share[i] = parts.Length == 2 && int.TryParse(parts[0].Trim(), out int pupils) && int.TryParse(parts[1].Trim(), out int places) && places > 0 ? pupils * 100 / places : 0;
                fullest.Add(i);
            }
            fullest.Sort((a, b) => share[b].CompareTo(share[a]));
            var crowded = new WorkFormBand { Title = w.T("reallife_work_band_most_full", "Fullest against their places") };
            for (int k = 0; k < fullest.Count && k < 4; k++)
            {
                WorkRow r = t.Rows[fullest[k]];
                crowded.Rows.Add(new WorkFormRow { Field = WorkField.Tile, Icon = UiIcon.Building, Label = r.Name, Hint = r.Cells[1],
                    Value = w.F("reallife_work_n_percent_full", "{n}% full", "n", share[fullest[k]].ToString()) });
            }
            t.Below.Add(crowded);
        }
    }
}
