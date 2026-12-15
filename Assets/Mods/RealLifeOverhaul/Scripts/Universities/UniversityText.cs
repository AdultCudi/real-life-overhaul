using System.Globalization;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Universities
{
    /// <summary>The universities' locale keys, written out whole so the text checks find them, and the words filled in.</summary>
    public static class UniversityText
    {
        public const string Title = "reallife_meta_title_universities";          // the feature list, the options page
        public const string Enabled = "reallife_university_enabled";
        public const string About = "reallife_guide_universities_about";
        public const string Help = "reallife_guide_universities";
        public const string CampusApp = "reallife_campus_app";
        public const string TransactionFees = "reallife_transaction_university_fees";      // a student's fee, booked every day at the academy
        public const string TransactionGrants = "reallife_transaction_university_grants";  // research grants, booked with it
        public const string TransactionCharter = "reallife_transaction_university_charter";

        public const string Tab = "reallife_university_tab";                      // the Campus app's Universities tab
        public const string ColUniversity = "reallife_university_col_university";
        public const string ColDistrict = "reallife_university_col_district";
        public const string ColFocus = "reallife_university_col_focus";
        public const string ColFee = "reallife_university_col_fee";
        public const string ColStudents = "reallife_university_col_students";
        public const string ColResults = "reallife_university_col_results";
        public const string ColAccreditation = "reallife_university_col_accreditation";
        public const string ColName = "reallife_university_col_name";
        public const string Empty = "reallife_university_empty";

        public const string BoxTitle = "reallife_university_box_title";
        public const string BoxAbout = "reallife_university_box_about";
        public const string BoxNone = "reallife_university_box_none";
        public const string SecFigures = "reallife_university_sec_figures";
        public const string SecStaff = "reallife_university_sec_staff";
        public const string SecRunning = "reallife_university_sec_running";
        public const string SecCharter = "reallife_university_sec_charter";
        public const string SecYear = "reallife_university_sec_year";
        public const string RowFocus = "reallife_university_row_focus";
        public const string RowStudents = "reallife_university_row_students";
        public const string RowWaiting = "reallife_university_row_waiting";
        public const string RowFee = "reallife_university_row_fee";
        public const string RowScholar = "reallife_university_row_scholar";
        public const string RowStaff = "reallife_university_row_staff";
        public const string RowSkill = "reallife_university_row_skill";
        public const string RowDean = "reallife_university_row_dean";
        public const string RowTeaching = "reallife_university_row_teaching";
        public const string RowName = "reallife_university_row_name";
        public const string RowResults = "reallife_university_row_results";
        public const string RowAccreditation = "reallife_university_row_accreditation";
        public const string RowMarking = "reallife_university_row_marking";
        public const string RowDay = "reallife_university_row_day";
        public const string RowBoard = "reallife_university_row_board";
        public const string RowStanding = "reallife_university_row_standing";
        public const string BoardHeld = "reallife_university_board_held";
        public const string BoardDue = "reallife_university_board_due";
        public const string GraduationOpen = "reallife_university_graduation_open";
        public const string LineYours = "reallife_university_line_yours";
        public const string LineDesk = "reallife_university_line_desk";
        public const string LineAudit = "reallife_university_line_audit";
        public const string LinePlaces = "reallife_university_line_places";
        public const string TermOpen = "reallife_university_need_open";           // the charter's terms, each said with what the academy has
        public const string TermStaff = "reallife_university_need_staff";
        public const string TermDesks = "reallife_university_need_desks";
        public const string TermDegree = "reallife_university_need_degree";
        public const string TermCash = "reallife_university_need_cash";
        public const string ButtonFeeUp = "reallife_university_button_fee_up";
        public const string ButtonFeeDown = "reallife_university_button_fee_down";
        public const string ButtonPlacesUp = "reallife_university_button_places_up";
        public const string ButtonPlacesDown = "reallife_university_button_places_down";
        public const string ButtonScholarUp = "reallife_university_button_scholar_up";
        public const string ButtonScholarDown = "reallife_university_button_scholar_down";
        public const string ButtonGo = "reallife_university_button_go";

        public const string WhyOff = "reallife_university_why_off";               // why a university cannot be run or held now
        public const string WhyCareers = "reallife_university_why_careers";
        public const string WhyLiving = "reallife_university_why_living";
        public const string WhyDesks = "reallife_university_why_desks";
        public const string WhyNone = "reallife_university_why_none";
        public const string WhyChartered = "reallife_university_why_chartered";
        public const string WhyOpen = "reallife_university_why_open";
        public const string WhyStaff = "reallife_university_why_staff";
        public const string WhyDegree = "reallife_university_why_degree";
        public const string WhyCash = "reallife_university_why_cash";
        public const string WhyHeld = "reallife_university_why_held";
        public const string WhyGraduation = "reallife_university_why_graduation";
        public const string WhyNoAcademy = "reallife_university_why_no_academy";
        public const string WhyNoRoute = "reallife_university_why_no_route";

        public const string NoticeChartered = "reallife_university_notice_chartered";   // notices: 240 characters at most in en
        public const string NoticeTerm = "reallife_university_notice_term";
        public const string NoticeResults = "reallife_university_notice_results";
        public const string NoticeAudit = "reallife_university_notice_audit";
        public const string NoticeWithdrawn = "reallife_university_notice_withdrawn";
        public const string NoticeLapsed = "reallife_university_notice_lapsed";
        public const string NoticeBoard = "reallife_university_notice_board";
        public const string NoticeGraduation = "reallife_university_notice_graduation";

        public const string TestLack = "reallife_university_test_lack";            // the test buttons
        public const string TestCharter = "reallife_university_test_charter";
        public const string TestResults = "reallife_university_test_results";
        public const string TestBoard = "reallife_university_test_board";
        public const string TestBack = "reallife_university_test_back";
        public const string TestDone = "reallife_university_test_done";            // the tests' notices
        public const string TestFailed = "reallife_university_test_failed";
        public const string TestUnread = "reallife_university_test_unread";
        public const string TestNoAcademy = "reallife_university_test_no_academy";
        public const string TestNoCharter = "reallife_university_test_no_charter";

        // A line the player meets every term or year has four tellings (three for the graduation), picked by a seeded roll of the year and the place: the same on every machine.
        private static readonly string[] ResultsKeys =
        {
            NoticeResults, "reallife_university_notice_results_2", "reallife_university_notice_results_3", "reallife_university_notice_results_4"
        };

        private static readonly string[] TermKeys =
        {
            NoticeTerm, "reallife_university_notice_term_2", "reallife_university_notice_term_3", "reallife_university_notice_term_4"
        };

        private static readonly string[] GraduationKeys = { NoticeGraduation, "reallife_university_notice_graduation_2", "reallife_university_notice_graduation_3" };

        private static readonly string[] FocusKeys = { "reallife_university_focus_teaching", "reallife_university_focus_research", "reallife_university_focus_careers" };
        private static readonly string[] MarkingKeys = { "reallife_university_marking_strict", "reallife_university_marking_fair", "reallife_university_marking_generous" };
        private static readonly string[] AccreditationKeys =
        {
            "reallife_university_accreditation_0", "reallife_university_accreditation_1", "reallife_university_accreditation_2", "reallife_university_accreditation_3"
        };

        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public static string T(string key) => FinanceText.T(key);

        public static string Fill(string key, params string[] pairs) => FinanceText.Fill(key, pairs);

        public static string Money(long amount) => FinanceText.Money(amount);

        public static string N(long value) => value.ToString("N0", CultureInfo.CurrentCulture);

        public static string Focus(int focus) => T(FocusKeys[RealLifeOverhaul.Schools.SchoolRules.Clamp(focus, 0, FocusKeys.Length - 1)]);

        public static string Marking(int marking) => T(MarkingKeys[RealLifeOverhaul.Schools.SchoolRules.Clamp(marking, 0, MarkingKeys.Length - 1)]);

        public static string Accreditation(int verdict) => T(AccreditationKeys[RealLifeOverhaul.Schools.SchoolRules.Clamp(verdict, 0, AccreditationKeys.Length - 1)]);

        /// <summary>One of the four tellings of results day, by a seeded roll of the year and the place.</summary>
        public static string ResultsNotice(int year, string place) => ResultsKeys[Pick(ResultsKeys.Length, year, place, 11)];

        /// <summary>One of the four tellings of a new term, by a seeded roll of the term and the place.</summary>
        public static string TermNotice(int term, string place) => TermKeys[Pick(TermKeys.Length, term, place, 13)];

        /// <summary>One of the three tellings of graduation day, by a seeded roll of the year and the place.</summary>
        public static string GraduationNotice(int year, string place) => GraduationKeys[Pick(GraduationKeys.Length, year, place, 17)];

        private static int Pick(int count, int number, string place, int salt)
        {
            return (int)(RealLifeOverhaul.Schools.SchoolRules.Hash(number, UniversityRules.PlaceHash(place), salt) % (uint)count);
        }

        public static string FocusKey(int focus) => FocusKeys[RealLifeOverhaul.Schools.SchoolRules.Clamp(focus, 0, FocusKeys.Length - 1)];

        public static string MarkingKey(int marking) => MarkingKeys[RealLifeOverhaul.Schools.SchoolRules.Clamp(marking, 0, MarkingKeys.Length - 1)];

        public static string AccreditationKey(int verdict) => AccreditationKeys[RealLifeOverhaul.Schools.SchoolRules.Clamp(verdict, 0, AccreditationKeys.Length - 1)];

        /// <summary>A figure with its sign, whole: "+3", "-2", "0".</summary>
        public static string Signed(int n) => n > 0 ? "+" + n.ToString(Plain) : n.ToString(Plain);

        /// <summary>Tenths of a point of recognition as a figure with one decimal and its sign: "+1.5".</summary>
        public static string Tenths(int tenths)
        {
            int whole = System.Math.Abs(tenths) / 10, part = System.Math.Abs(tenths) % 10;
            return (tenths > 0 ? "+" : tenths < 0 ? "-" : string.Empty) + whole.ToString(Plain) + "." + part.ToString(Plain);
        }

        /// <summary>What a Standing move says in words, each part that moved: "district +3, customers +2, the press +1.5".</summary>
        public static string Move(StandMove m)
        {
            string text = string.Empty;
            text = Join(text, m.Neighbourhood, "reallife_university_move_district");
            text = Join(text, m.Customers, "reallife_university_move_customers");
            text = Join(text, m.Workers, "reallife_university_move_workers");
            text = Join(text, m.Integrity, "reallife_university_move_integrity");
            if (m.PressTenths != 0)
            {
                text += (text.Length > 0 ? ", " : string.Empty) + Fill("reallife_university_move_press", "n", Tenths(m.PressTenths));
            }
            return text.Length > 0 ? text : T("reallife_university_move_none");
        }

        private static string Join(string text, int points, string key)
        {
            return points == 0 ? text : text + (text.Length > 0 ? ", " : string.Empty) + Fill(key, "n", Signed(points));
        }
    }
}
