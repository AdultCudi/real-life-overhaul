using System.Globalization;
using System.Text;
using Extensions;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Careers
{
    /// <summary>The words of education and careers, the same in the apps, notifications, Planner and Guide; called only when something is shown.</summary>
    public static class CareersText
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private const string Mod = "reallife";   // (keys made of parts are put together from this, so the text check reads only whole keys)
        private static readonly StringBuilder B = new StringBuilder(64);

        /// <summary>A key's text; a reason that carries figures (<see cref="CareersWhy"/>) with them filled in.</summary>
        public static string T(string key) => key != null && key.IndexOf(CareersWhy.Sep) >= 0 ? CareersWhy.Say(key) : FinanceText.T(key);

        public static string T(string key, string name, string value) => FinanceText.T(key, name, value);

        public static string T(string key, string name, string value, string name2, string value2) => FinanceText.T(key, name, value, name2, value2);

        public static string Fill(string key, params string[] pairs) => FinanceText.Fill(key, pairs);

        /// <summary>
        /// What the Career app says of an employer with nowhere to go: that its board is not up yet (and at what kind of building it will be) where one is
        /// to come, and that the city has no board for it where none can be. Either way the Work contact on the phone hires for it.
        /// </summary>
        public static string NoBoard(BoardEmployer board)
        {
            return board.Pending && board.Kind != null ? Fill("reallife_career_boards_late", "employer", board.Name, "kind", board.Kind)
                : board.Pending ? Fill("reallife_career_boards_soon", "employer", board.Name)
                : Fill("reallife_career_boards_phone", "employer", board.Name);
        }

        /// <summary>
        /// The figures the retire question's text holds: the pension age and how much less it pays before it. One maker for the Career app and the work screen (each passes
        /// it to the game's own question box), so neither shows the bare {age} and {cut} again.
        /// </summary>
        public static object RetireFigures() => new { age = LifeRules.RetireAge.ToString(Inv), cut = Percent(LifeRules.EarlyCutBp / 100) };

        public static string Pair(string labelKey, string value) => FinanceText.Pair(labelKey, value);

        /// <summary>Whole money, as the Finance app writes it.</summary>
        public static string Money(long whole) => FinanceText.Money(whole);

        /// <summary>A sum kept in cents, in whole units.</summary>
        public static string Cents(long cents) => FinanceText.Money(cents / 100f);

        /// <summary>A rate kept in cents, with its cents: "$34.50".</summary>
        public static string Rate(int cents) => (cents / 100f).ToCurrencyFormat();

        public static string Percent(int whole) => whole.ToString(Inv) + "%";

        /// <summary>Thousandths as a per cent: "65%".</summary>
        public static string Mille(int thousandths) => (thousandths / 10f).ToString("0", Inv) + "%";

        public static string Whole(long n) => n.ToString("N0", Inv);

        public static string Day(int day) => FinanceText.Day(day);

        public static string Course(int id)
        {
            CourseDef c = StudyCatalogue.Find(id);
            return c != null ? T(Mod + "_study_course_" + c.Key) : "?";
        }

        public static string About(CourseDef c) => c != null ? T(Mod + "_study_about_" + c.Key) : string.Empty;

        public static string Kind(CourseKind kind) => T(Mod + "_study_kind_" + kind.ToString().ToLowerInvariant());

        public static string Campus(Campus campus) => T(Mod + "_study_campus_" + campus.ToString().ToLowerInvariant());

        public static string Mode(StudyMode mode) => T(Mod + "_study_mode_" + mode.ToString().ToLowerInvariant());

        public static string Mode(int mode) => Mode((StudyMode)TalentCatalogue.Clamp(mode, 0, 2));

        public static string Skill(int skill) => T(StudyCatalogue.SkillKey(skill));

        /// <summary>A grade in words: a course's fail, pass, merit, distinction; a degree's fail, third, lower second, upper second, first.</summary>
        public static string Grade(CourseDef c, int grade)
        {
            grade = TalentCatalogue.Clamp(grade, 0, c != null && c.Higher ? 4 : 3);
            return T((c != null && c.Higher ? Mod + "_study_class_" : Mod + "_study_grade_") + grade.ToString(Inv));
        }

        public static string Stage(EnrolStage stage) => T(Mod + "_study_stage_" + stage.ToString().ToLowerInvariant());

        /// <summary>A timetable for a card's narrow line: "Mon, Wed 10:00" (no word between the days and the hour).</summary>
        public static string TimetableShort(int days, int hour)
        {
            return days == 0 ? T("reallife_study_timetable_none") : T("reallife_work_timetable_short", "days", DayList(days, "_work_day_card_"), "hour", Hour(hour));
        }

        /// <summary>A timetable: its days, short ("Mon, Wed, Fri"), and the hour: "Mon, Wed, Fri at 10:00".</summary>
        public static string Timetable(int days, int hour)
        {
            if (days == 0)
            {
                return T("reallife_study_timetable_none");
            }
            return T("reallife_study_timetable", "days", DayList(days), "hour", Hour(hour));
        }

        /// <summary>The days named by the key stem given: the study names ("Mon", "星期一") by default, the card's own short names (two characters in Chinese) for a narrow line.</summary>
        public static string DayList(int days, string stem = "_study_day_")
        {
            B.Length = 0;
            for (int i = 0; i < 7; i++)
            {
                if ((days & (1 << i)) != 0)
                {
                    if (B.Length > 0)
                    {
                        B.Append(", ");
                    }
                    B.Append(T(Mod + stem + i.ToString(Inv)));
                }
            }
            return B.ToString();
        }

        /// <summary>An hour as the game writes the time of day.</summary>
        public static string Hour(int hour) => (hour % 24).GetFormattedTime(0f);

        /// <summary>A minute of the game's day as the game writes the time of day ("13:00").</summary>
        public static string TimeOfDay(int minuteOfDay)
        {
            int m = ((minuteOfDay % 1440) + 1440) % 1440;
            return (m / 60).GetFormattedTime(m % 60);
        }

        /// <summary>A class's length on its panels, and how much of it must be sat for it to count as attended (it may be left then, as for work).</summary>
        public static string ClassRuns(int minutes) => T("reallife_study_skip_runs", "time", Minutes(minutes), "counts", Minutes(StudyRules.CountsFrom(0, minutes)));

        /// <summary>How a course fits the player's working days, for the course's page in the Campus app (<see cref="StudyRules.Fit(CourseDef, StudyMode, Profession, out int, out int)"/>).</summary>
        public static string FitsWork(WorkFit fit, int days, int leaveAt)
        {
            switch (fit)
            {
                case WorkFit.LeaveClass: return T("reallife_campus_work_leave_class", "days", DayList(days), "time", TimeOfDay(leaveAt));
                case WorkFit.LeaveWork: return T("reallife_campus_work_leave_work", "days", DayList(days), "time", TimeOfDay(leaveAt));
                case WorkFit.Clash: return T("reallife_campus_work_clash", "days", DayList(days));
                default: return T("reallife_campus_work_fits");
            }
        }

        /// <summary>How a post's working days fit the courses being followed, for its page in the Career app.</summary>
        public static string FitsClasses(WorkFit fit, int days, int leaveAt, int course)
        {
            string name = course >= 0 ? Course(course) : string.Empty;
            switch (fit)
            {
                case WorkFit.LeaveClass: return Fill("reallife_career_classes_leave_class", "course", name, "days", DayList(days), "time", TimeOfDay(leaveAt));
                case WorkFit.LeaveWork: return Fill("reallife_career_classes_leave_work", "course", name, "days", DayList(days), "time", TimeOfDay(leaveAt));
                case WorkFit.Clash: return Fill("reallife_career_classes_clash", "course", name, "days", DayList(days));
                default: return T("reallife_career_classes_fits");
            }
        }

        /// <summary>The tone of a fit: plain when it fits, the game's yellow when one must be left early, red for a clash.</summary>
        public static GameUi.CellTone FitTone(WorkFit fit) => fit == WorkFit.Clash ? GameUi.CellTone.Red : fit == WorkFit.Fits ? GameUi.CellTone.Plain : GameUi.CellTone.Yellow;

        /// <summary>A length of game time in hours and minutes.</summary>
        public static string Minutes(int minutes) => T("reallife_study_hours_minutes", "hours", (minutes / 60).ToString(Inv), "minutes", (minutes % 60).ToString("00", Inv));

        /// <summary>Points of a skill kept in thousandths, whole: "42".</summary>
        public static string Points(int thousandths) => (thousandths / 1000).ToString(Inv);

        /// <summary>An employer's name as kept: a name of the city's, or "@" and a locale key for one of the mod's (the public sector), which follows the language.</summary>
        public static string Employer(string kept)
        {
            if (string.IsNullOrEmpty(kept))
            {
                return "?";
            }
            return kept[0] == '@' ? T(kept.Substring(1)) : kept;
        }

        /// <summary>A name kept as a locale key (see <see cref="Employer"/>).</summary>
        public static string KeyName(string key) => "@" + key;

        public static string ProName(int prof)
        {
            Profession p = ProCatalogue.Find(prof);
            return p != null ? T(Mod + "_pro_name_" + p.Key) : "?";
        }

        /// <summary>A rank's title: reallife_pro_rank_{profession}_{n}.</summary>
        public static string Title(int prof, int rank)
        {
            Profession p = ProCatalogue.Find(prof);
            if (p == null)
            {
                return "?";
            }
            rank = rank < 0 ? 0 : rank >= p.Ranks.Length ? p.Ranks.Length - 1 : rank;
            return T(Mod + "_pro_rank_" + p.Key + "_" + rank.ToString(Inv));
        }

        private static readonly int[] RunFrom = new int[7], RunTo = new int[7];

        /// <summary>A week's days, with a run of three or more written as one: "Mon to Fri", "Mon, Wed, Fri", "Mon to Thu, Sat".</summary>
        public static string DaySpan(int days)
        {
            int runs = GameUi.LookRules.DayRuns(days, RunFrom, RunTo);
            if (runs == 0)
            {
                return "-";
            }
            var b = new StringBuilder(48);
            for (int i = 0; i < runs; i++)
            {
                if (i > 0)
                {
                    b.Append(", ");
                }
                string from = T(Mod + "_study_day_" + RunFrom[i].ToString(Inv));
                b.Append(RunFrom[i] == RunTo[i] ? from : T("reallife_career_row_hours", "from", from, "to", T(Mod + "_study_day_" + RunTo[i].ToString(Inv))));
            }
            return b.ToString();
        }

        /// <summary>A profession's working week, its days run together: "Mon to Fri, 09:00 to 17:00" (the box's rows).</summary>
        public static string Week(Profession p)
        {
            return Fill("reallife_work_hours", "days", DaySpan(p.Days), "from", Hour(p.Hour), "to", Hour((p.Hour + p.Hours) % 24));
        }

        /// <summary>A profession's working hours alone, for a table's cell: "09:00 to 17:00".</summary>
        public static string HourSpan(Profession p) => T("reallife_career_row_hours", "from", Hour(p.Hour), "to", Hour((p.Hour + p.Hours) % 24));

        /// <summary>A profession's working week: "Mon, Tue, Wed, Thu, Fri, 09:00 to 17:00".</summary>
        public static string Hours(Profession p)
        {
            return Fill("reallife_work_hours", "days", DayList(p.Days), "from", Hour(p.Hour), "to", Hour((p.Hour + p.Hours) % 24));
        }

        public static string WorkWay(int mode) => T(Mod + "_work_mode_" + ((WorkMode)(mode < 0 ? 0 : mode > 2 ? 2 : mode)).ToString().ToLowerInvariant());

        public static string Kind(EmployerKind kind) => T(Mod + "_work_kind_" + kind.ToString().ToLowerInvariant());

        public static string ViaName(int via) => T(Mod + "_work_via_" + ((Via)(via < 0 ? 0 : via > 4 ? 4 : via)).ToString().ToLowerInvariant());

        public static string Step(ApplyStep step) => T(Mod + "_work_step_" + step.ToString().ToLowerInvariant());

        /// <summary>A reference: none, poor, fair, good.</summary>
        public static string Reference(int reference) => T(Mod + "_work_reference_" + (reference < 0 ? 0 : reference > 3 ? 3 : reference).ToString(Inv));

        public static string Leaving(int why) => T(Mod + "_work_leaving_" + ((LeaveReason)(why < 0 ? 0 : why > 9 ? 9 : why)).ToString().ToLowerInvariant());

        /// <summary>The key of an office matter's words (reallife_life_matter_{key}), or of one of its answers (with "_a" or "_b").</summary>
        public static string MatterKey(Matter m, string answer = "") => Mod + "_life_matter_" + m.Key + answer;

        public static string ContractState(ContractStep step) => T(Mod + "_own_step_" + step.ToString().ToLowerInvariant());

        public static string Boss(BossKind kind) => T(Mod + "_life_boss_" + kind.ToString().ToLowerInvariant());

        /// <summary>Whole weeks of a number of days, at least one: "8 weeks", "1 week".</summary>
        public static string Weeks(int days)
        {
            int weeks = (days + 6) / 7;
            return weeks <= 1 ? T("reallife_study_weeks_one") : T("reallife_study_weeks", "weeks", weeks.ToString(Inv));
        }
    }
}
