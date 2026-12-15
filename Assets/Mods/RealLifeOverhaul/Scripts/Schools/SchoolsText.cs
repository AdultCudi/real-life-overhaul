using System.Globalization;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Schools
{
    /// <summary>The schools' locale keys, written out whole so the text checks find them, and the words filled in.</summary>
    public static class SchoolsText
    {
        public const string Title = "reallife_meta_title_schools";              // the feature list, the options page
        public const string Enabled = "reallife_schools_enabled";
        public const string About = "reallife_guide_schools_about";
        public const string Help = "reallife_guide_schools";
        public const string Street = "reallife_newbuildings_street_birchwoodgreen";   // the campus's own way: a street name, fixed in every language
        public const string MapRow = "reallife_schools_map_row";
        public const string Campus = "reallife_schools_name_birchwood";
        public const string Council = "reallife_schools_name_council";            // "{district} Council School"
        public const string OwnerCouncil = "reallife_schools_owner_council";
        public const string OwnerPlayer = "reallife_schools_owner_player";
        public const string Transaction = "reallife_transaction_school_week";     // the player's school's week, in the game's books
        public const string TransactionBuy = "reallife_transaction_school_buy";
        public const string TransactionSell = "reallife_transaction_school_sell";
        public const string TransactionHead = "reallife_transaction_school_head";

        public const string FloorJuniors = "reallife_schools_floor_juniors";      // the main school's floors at its door and lift
        public const string FloorMiddle = "reallife_schools_floor_middle";
        public const string FloorSeniors = "reallife_schools_floor_seniors";
        public const string DoorLine = "reallife_schools_door_line";
        public const string CardType = "reallife_schools_card_type";              // the game's building card: what it is ...
        public const string CardRunPlayer = "reallife_schools_card_run_player";   // ... and who runs it
        public const string CardRunCouncil = "reallife_schools_card_run_council";
        public const string CardRunTrust = "reallife_schools_card_run_trust";
        public const string OwnerNameCouncil = "reallife_schools_owner_name_council";   // BizMan's "Building owned by ...": the council as a name
        public const string PagePlayer = "reallife_schools_page_player";                 // BizMan's line when the player owns the school: where to run it
        public const string CampusApp = "reallife_campus_app";

        public const string Tab = "reallife_schools_tab";                         // the Campus app's Schools tab
        public const string ColSchool = "reallife_schools_col_school";
        public const string ColDistrict = "reallife_schools_col_district";
        public const string ColOwner = "reallife_schools_col_owner";
        public const string ColFee = "reallife_schools_col_fee";
        public const string ColPupils = "reallife_schools_col_pupils";
        public const string ColResults = "reallife_schools_col_results";
        public const string ColGrade = "reallife_schools_col_grade";
        public const string ColRank = "reallife_schools_col_rank";
        public const string Empty = "reallife_schools_empty";
        public const string AllKinds = "reallife_schools_all_kinds";
        public const string KindPrivate = "reallife_schools_kind_private";
        public const string KindCouncil = "reallife_schools_kind_council";
        public const string AllStatus = "reallife_schools_all_status";

        public const string BoxTitle = "reallife_schools_box_title";
        public const string BoxAbout = "reallife_schools_box_about";
        public const string BoxOff = "reallife_schools_box_off";
        public const string BoxNotYet = "reallife_schools_box_not_yet";
        public const string SecFigures = "reallife_schools_sec_figures";
        public const string SecStaff = "reallife_schools_sec_staff";
        public const string SecRunning = "reallife_schools_sec_running";
        public const string SecChildren = "reallife_schools_sec_children";
        public const string SecTrade = "reallife_schools_sec_trade";
        public const string RowOwner = "reallife_schools_row_owner";
        public const string RowDistrict = "reallife_schools_row_district";
        public const string RowPupils = "reallife_schools_row_pupils";
        public const string RowWaiting = "reallife_schools_row_waiting";
        public const string RowFee = "reallife_schools_row_fee";
        public const string RowTeachers = "reallife_schools_row_teachers";
        public const string RowPay = "reallife_schools_row_pay";
        public const string RowHead = "reallife_schools_row_head";
        public const string RowScholar = "reallife_schools_row_scholar";
        public const string RowName = "reallife_schools_row_name";
        public const string RowResults = "reallife_schools_row_results";
        public const string RowGrade = "reallife_schools_row_grade";
        public const string RowTeaching = "reallife_schools_row_teaching";
        public const string RowDay = "reallife_schools_row_day";
        public const string RowWorth = "reallife_schools_row_worth";
        public const string RowRank = "reallife_schools_row_rank";
        public const string LineYours = "reallife_schools_line_yours";
        public const string LineOffer = "reallife_schools_line_offer";
        public const string LineSession = "reallife_schools_line_session";
        public const string LineCandidate = "reallife_schools_line_candidate";
        public const string LineChildAt = "reallife_schools_line_child_at";
        public const string LineChildAway = "reallife_schools_line_child_away";
        public const string LineNoChildren = "reallife_schools_line_no_children";
        public const string LineFull = "reallife_schools_line_full";
        public const string LineNotYours = "reallife_schools_line_not_yours";
        public const string LineBuy = "reallife_schools_line_buy";
        public const string LineSell = "reallife_schools_line_sell";
        public const string ButtonBuy = "reallife_schools_button_buy";
        public const string ButtonSell = "reallife_schools_button_sell";
        public const string ButtonAccept = "reallife_schools_button_accept";
        public const string ButtonFeeUp = "reallife_schools_button_fee_up";
        public const string ButtonFeeDown = "reallife_schools_button_fee_down";
        public const string ButtonClassOpen = "reallife_schools_button_class_open";
        public const string ButtonClassClose = "reallife_schools_button_class_close";
        public const string ButtonPayUp = "reallife_schools_button_pay_up";
        public const string ButtonPayDown = "reallife_schools_button_pay_down";
        public const string ButtonScholarUp = "reallife_schools_button_scholar_up";
        public const string ButtonScholarDown = "reallife_schools_button_scholar_down";
        public const string ButtonHead = "reallife_schools_button_head";
        public const string ButtonEnrol = "reallife_schools_button_enrol";
        public const string ButtonLeave = "reallife_schools_button_leave";
        public const string ButtonGo = "reallife_schools_button_go";

        public const string NoticeBought = "reallife_schools_notice_bought";      // notices: 240 characters at most in en
        public const string NoticeSold = "reallife_schools_notice_sold";
        public const string NoticeOffer = "reallife_schools_notice_offer";
        public const string NoticeOfferGone = "reallife_schools_notice_offer_gone";
        public const string NoticeEnrolled = "reallife_schools_notice_enrolled";
        public const string NoticeLeft = "reallife_schools_notice_left";
        public const string NoticeResults = "reallife_schools_notice_results";
        public const string NoticeInspected = "reallife_schools_notice_inspected";
        public const string NoticePoachedFrom = "reallife_schools_notice_poached_from";
        public const string NoticePoachedBy = "reallife_schools_notice_poached_by";
        public const string NoticeWeek = "reallife_schools_notice_week";
        public const string NoticeHead = "reallife_schools_notice_head";
        public const string NoticeFull = "reallife_schools_notice_full";
        public const string NoticeSession = "reallife_schools_notice_session";
        public const string NoticeAge = "reallife_schools_notice_age";
        public const string NoticeNoCampus = "reallife_schools_notice_no_campus";

        // The network and the names (stage 1 of the school network): each key is written whole here so the text checks find it.
        public const string ChipForSale = "reallife_schools_chip_for_sale";
        public const string ChipYours = "reallife_schools_chip_yours";
        public const string SecNetwork = "reallife_schools_sec_network";
        public const string RowNetSchools = "reallife_schools_row_net_schools";
        public const string RowNetPupils = "reallife_schools_row_net_pupils";
        public const string RowNetSaving = "reallife_schools_row_net_saving";
        public const string RowNetShared = "reallife_schools_row_net_shared";
        public const string RowNetDay = "reallife_schools_row_net_day";
        public const string RowNetName = "reallife_schools_row_net_name";
        public const string RowShared = "reallife_schools_row_shared";
        public const string NetUnnamed = "reallife_schools_net_unnamed";
        public const string LineNetNone = "reallife_schools_line_net_none";
        public const string LineNetOne = "reallife_schools_line_net_one";
        public const string LineNetMany = "reallife_schools_line_net_many";
        public const string LineBuyCouncil = "reallife_schools_line_buy_council";
        public const string LineNotForSale = "reallife_schools_line_not_for_sale";
        public const string ConfirmBuyTitle = "reallife_schools_confirm_buy_title";
        public const string ConfirmBuyBody = "reallife_schools_confirm_buy_body";
        public const string ConfirmBuyCouncilBody = "reallife_schools_confirm_buy_council_body";
        public const string ConfirmSellTitle = "reallife_schools_confirm_sell_title";
        public const string ConfirmSellBody = "reallife_schools_confirm_sell_body";
        public const string ButtonRename = "reallife_schools_button_rename";
        public const string ButtonRenameNet = "reallife_schools_button_rename_net";
        public const string NamePlaceholder = "reallife_schools_name_placeholder";
        public const string NetPlaceholder = "reallife_schools_net_placeholder";
        public const string NoticeBoughtSchool = "reallife_schools_notice_bought_school";
        public const string NoticeBoughtCouncil = "reallife_schools_notice_bought_council";
        public const string NoticeSoldSchool = "reallife_schools_notice_sold_school";
        public const string NoticeNoBuyer = "reallife_schools_notice_no_buyer";
        public const string NoticeNotForSale = "reallife_schools_notice_not_for_sale";
        public const string NoticeWeekSchool = "reallife_schools_notice_week_school";
        public const string NoticeWeekNet = "reallife_schools_notice_week_net";
        public const string NoticeOfferSchool = "reallife_schools_notice_offer_school";
        public const string NoticeOfferGoneSchool = "reallife_schools_notice_offer_gone_school";
        public const string NoticeResultsSchool = "reallife_schools_notice_results_school";
        public const string NoticeResultsMany = "reallife_schools_notice_results_many";
        public const string NoticeInspectedSchool = "reallife_schools_notice_inspected_school";
        public const string NoticePoachedFromSchool = "reallife_schools_notice_poached_from_school";
        public const string NoticePoachedBySchool = "reallife_schools_notice_poached_by_school";
        public const string NoticeHeadSchool = "reallife_schools_notice_head_school";
        public const string NoticeFullSchool = "reallife_schools_notice_full_school";
        public const string NoticeEnrolledSchool = "reallife_schools_notice_enrolled_school";
        public const string NoticeLeftSchool = "reallife_schools_notice_left_school";
        public const string NoticeNamed = "reallife_schools_notice_named";
        public const string NoticeNamedNet = "reallife_schools_notice_named_net";
        public const string NoticeNameShort = "reallife_schools_notice_name_short";
        public const string NoticeNameTaken = "reallife_schools_notice_name_taken";
        public const string NoticeNoInput = "reallife_schools_notice_no_input";
        public const string WhyLimit = "reallife_schools_why_limit";
        public const string ButtonHireNamed = "reallife_schools_button_hire_named";
        public const string ButtonEnrolChild = "reallife_schools_button_enrol_child";
        public const string ButtonLeaveChild = "reallife_schools_button_leave_child";
        public const string TestNetwork = "reallife_schools_test_network";
        public const string TestName = "reallife_schools_test_name";
        public const string TestNoOwned = "reallife_schools_test_no_owned";
        public const string TestNoSale = "reallife_schools_test_no_sale";

        // School sport (stage 2 of the school work): each key is written whole here so the text checks find it.
        public const string SportOffWhy = "reallife_schools_sport_off";
        public const string SecSport = "reallife_schools_sec_sport";
        public const string SecLeagueSoccer = "reallife_schools_sec_league_soccer";
        public const string SecLeagueHoops = "reallife_schools_sec_league_hoops";
        public const string RowSportName = "reallife_schools_row_sport_name";
        public const string RowStrengthSoccer = "reallife_schools_row_strength_soccer";
        public const string RowStrengthHoops = "reallife_schools_row_strength_hoops";
        public const string RowFund = "reallife_schools_row_fund";
        public const string RowSportScholar = "reallife_schools_row_sport_scholar";
        public const string RowSeasonSoccer = "reallife_schools_row_season_soccer";
        public const string RowSeasonHoops = "reallife_schools_row_season_hoops";
        public const string RowTitles = "reallife_schools_row_titles";
        public const string RowLastMatch = "reallife_schools_row_last_match";
        public const string RowStyle = "reallife_schools_row_style";
        public const string ValFund = "reallife_schools_val_fund";
        public const string ValSeason = "reallife_schools_val_season";
        public const string ValTable = "reallife_schools_val_table";
        public const string ValTitles = "reallife_schools_val_titles";
        public const string ValLast = "reallife_schools_val_last";
        public const string ValNoMatch = "reallife_schools_val_no_match";
        public const string ValStyle = "reallife_schools_val_style";
        public const string LineLeagueNone = "reallife_schools_line_league_none";
        public const string ButtonFundUp = "reallife_schools_button_fund_up";
        public const string ButtonFundDown = "reallife_schools_button_fund_down";
        public const string ButtonSportScholarUp = "reallife_schools_button_sport_scholar_up";
        public const string ButtonSportScholarDown = "reallife_schools_button_sport_scholar_down";
        public const string NoticeMatchOwn = "reallife_schools_notice_match_own";
        public const string NoticeMatchMany = "reallife_schools_notice_match_many";
        public const string NoticeCup = "reallife_schools_notice_cup";
        public const string PaperCup = "reallife_schools_paper_cup";
        public const string PaperMatch = "reallife_schools_paper_match";
        public const string TestFixtures = "reallife_schools_test_fixtures";
        public const string TestSeason = "reallife_schools_test_season";
        public const string TestSportOff = "reallife_schools_test_sport_off";

        // The player's matches at the touchline and the court's side (stage 3 of the school work).
        public const string FxButtonPlan = "reallife_schools_fx_button_plan";
        public const string FxButtonKick = "reallife_schools_fx_button_kick";
        public const string FxButtonNext = "reallife_schools_fx_button_next";
        public const string FxButtonHold = "reallife_schools_fx_button_hold";
        public const string FxButtonPush = "reallife_schools_fx_button_push";
        public const string FxButtonEncourage = "reallife_schools_fx_button_encourage";
        public const string FxTitle = "reallife_schools_fx_title";
        public const string FxPre = "reallife_schools_fx_pre";
        public const string FxPlan = "reallife_schools_fx_plan";
        public const string FxHalfTitle = "reallife_schools_fx_half_title";
        public const string FxHalf = "reallife_schools_fx_half";
        public const string FxHalfPick = "reallife_schools_fx_half_pick";
        public const string FxFullTitle = "reallife_schools_fx_full_title";
        public const string FxFull = "reallife_schools_fx_full";
        public const string FxSitFirst = "reallife_schools_fx_sit_first";
        public const string FxSitSecond = "reallife_schools_fx_sit_second";
        public const string FxFactStyle = "reallife_schools_fx_fact_style";
        public const string FxFactPlan = "reallife_schools_fx_fact_plan";
        public const string FxFactTalk = "reallife_schools_fx_fact_talk";
        public const string FxFactScore = "reallife_schools_fx_fact_score";
        public const string FxBusy = "reallife_schools_fx_busy";

        /// <summary>The panel's last line after the final whistle by the outcome for the player's school, four wordings of each; one is picked by a seeded roll.</summary>
        public static readonly string[] FxWin = { "reallife_schools_fx_win_0", "reallife_schools_fx_win_1", "reallife_schools_fx_win_2", "reallife_schools_fx_win_3" };
        public static readonly string[] FxDraw = { "reallife_schools_fx_draw_0", "reallife_schools_fx_draw_1", "reallife_schools_fx_draw_2", "reallife_schools_fx_draw_3" };
        public static readonly string[] FxLoss = { "reallife_schools_fx_loss_0", "reallife_schools_fx_loss_1", "reallife_schools_fx_loss_2", "reallife_schools_fx_loss_3" };

        /// <summary>The 14:30 notice of a match day, four wordings; one is picked by a seeded roll.</summary>
        public static readonly string[] FxNoticeToday =
        {
            "reallife_schools_fx_notice_today_0", "reallife_schools_fx_notice_today_1", "reallife_schools_fx_notice_today_2", "reallife_schools_fx_notice_today_3"
        };
        public const string FxPlaceSoccer = "reallife_schools_fx_place_soccer";
        public const string FxPlaceHoops = "reallife_schools_fx_place_hoops";
        public const string TestMatch = "reallife_schools_test_match";
        public const string RowGo = "reallife_schools_row_go";
        public const string ValGo = "reallife_schools_val_go";

        private static readonly string[] TalkKeys = { "reallife_schools_fx_talk_hold", "reallife_schools_fx_talk_push", "reallife_schools_fx_talk_encourage" };

        /// <summary>A result's notices by the outcome for the player's school, four wordings of each; one is picked by a seeded roll.</summary>
        public static readonly string[] MatchWin =
        {
            "reallife_schools_notice_match_win_0", "reallife_schools_notice_match_win_1", "reallife_schools_notice_match_win_2", "reallife_schools_notice_match_win_3"
        };

        public static readonly string[] MatchDraw =
        {
            "reallife_schools_notice_match_draw_0", "reallife_schools_notice_match_draw_1", "reallife_schools_notice_match_draw_2", "reallife_schools_notice_match_draw_3"
        };

        public static readonly string[] MatchLoss =
        {
            "reallife_schools_notice_match_loss_0", "reallife_schools_notice_match_loss_1", "reallife_schools_notice_match_loss_2", "reallife_schools_notice_match_loss_3"
        };

        private static readonly string[] SportKeys = { "reallife_schools_sport_soccer", "reallife_schools_sport_hoops" };
        private static readonly string[] PlanKeys = { "reallife_schools_plan_attack", "reallife_schools_plan_control", "reallife_schools_plan_counter" };

        public const string PaperOpened = "reallife_schools_paper_opened";        // the City Ledger
        public const string PaperSold = "reallife_schools_paper_sold";
        public const string PaperSoldPlayer = "reallife_schools_paper_sold_player";
        public const string PaperResults = "reallife_schools_paper_results";
        public const string PaperInspected = "reallife_schools_paper_inspected";
        public const string PaperPoached = "reallife_schools_paper_poached";
        public const string PaperOpenDay = "reallife_schools_paper_open_day";

        public const string TestCensus = "reallife_schools_test_census";          // the test buttons
        public const string TestTake = "reallife_schools_test_take";
        public const string TestRun = "reallife_schools_test_run";
        public const string TestResults = "reallife_schools_test_results";
        public const string TestInspect = "reallife_schools_test_inspect";
        public const string TestTerm = "reallife_schools_test_term";
        public const string TestMine = "reallife_schools_test_mine";
        public const string TestEnrol = "reallife_schools_test_enrol";
        public const string TestBack = "reallife_schools_test_back";
        public const string TestLook = "reallife_schools_test_look";
        public const string TestCompare = "reallife_schools_test_compare";
        public const string TestDone = "reallife_schools_test_done";              // the tests' notices
        public const string TestFailed = "reallife_schools_test_failed";
        public const string TestUnread = "reallife_schools_test_unread";
        public const string TestNoCampus = "reallife_schools_test_no_campus";
        public const string TestNoChild = "reallife_schools_test_no_child";

        private static readonly string[] GradeKeys =
        {
            "reallife_schools_grade_0", "reallife_schools_grade_1", "reallife_schools_grade_2", "reallife_schools_grade_3", "reallife_schools_grade_4"
        };

        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public static string T(string key) => FinanceText.T(key);

        public static string Fill(string key, params string[] pairs) => FinanceText.Fill(key, pairs);

        public static string Money(long amount) => FinanceText.Money(amount);

        public static string N(long value) => value.ToString("N0", CultureInfo.CurrentCulture);

        public static string Grade(int grade) => T(GradeKeys[SchoolRules.Clamp(grade, 0, GradeKeys.Length - 1)]);

        public static string GradeKey(int grade) => GradeKeys[SchoolRules.Clamp(grade, 0, GradeKeys.Length - 1)];

        /// <summary>A trust's name in the player's language.</summary>
        public static string Trust(int trust) => T(SchoolRules.TrustKeys[SchoolRules.Clamp(trust, 0, SchoolRules.Trusts - 1)]);

        /// <summary>The name the player gave their schools together; empty for none.</summary>
        public static string Network
        {
            get
            {
                SchoolState state = SchoolsDirector.State;
                return state != null && !string.IsNullOrEmpty(state.NetName) ? state.NetName : string.Empty;
            }
        }

        /// <summary>Who runs a school, in words: the player is "You", or their network's name once they have given it one.</summary>
        public static string Owner(int owner) => owner == SchoolOwner.Player ? (Network.Length > 0 ? Network : T(OwnerPlayer)) : owner == SchoolOwner.Council ? T(OwnerCouncil) : Trust(owner);

        /// <summary>The card's line for who runs the main school: "Run by you" (or by the network's name), "Run by the council", "Run by Meridian Schools".</summary>
        public static string CardRun(int owner) => owner == SchoolOwner.Player && Network.Length == 0 ? T(CardRunPlayer)
            : owner == SchoolOwner.Council ? T(CardRunCouncil) : Fill(CardRunTrust, "who", Owner(owner));

        /// <summary>The name of who owns the main school for BizMan's owner line: the council or a trust by name; null for the player (the page names the player itself).</summary>
        public static string PageOwner(int owner) => owner == SchoolOwner.Player ? null : owner == SchoolOwner.Council ? T(OwnerNameCouncil) : Trust(owner);

        /// <summary>BizMan's line in the place of "Taken by": who runs the main school, and for the player where they run it (the Campus app's Schools tab).</summary>
        public static string PageLine(int owner) => owner == SchoolOwner.Player ? Fill(PagePlayer, "app", T(CampusApp), "tab", T(Tab)) : CardRun(owner);

        /// <summary>A rank as words for the league table: "3 of 12".</summary>
        public static string Rank(int rank, int count) => Fill("reallife_schools_rank", "rank", rank.ToString(Plain), "count", count.ToString(Plain));

        /// <summary>A sport's name in the player's language, in lower case for a sentence: "soccer", "basketball".</summary>
        public static string SportName(Sport sport) => T(SportKeys[(int)sport & 1]);

        /// <summary>A plan's name in the player's language, in lower case: "attack", "control", "counter".</summary>
        public static string PlanName(Plan plan) => T(PlanKeys[SchoolRules.Clamp((int)plan, 0, PlanKeys.Length - 1)]);

        /// <summary>A minute of the day as the game's clock writes it: "15:30", or "03:30 PM" on the 12 hour clock.</summary>
        public static string Clock(int minuteOfDay) => Ui.UiClock.AtMinute(minuteOfDay);

        /// <summary>
        /// The row on a school's page of a school the player runs that says where its matches are: every one at the campus (<paramref name="campus"/> is its name now), the touchline and the
        /// court's side, from the kick-off.
        /// </summary>
        public static string Go(string campus) => Fill(ValGo, "campus", campus, "time", Clock(SportRules.KickOff));

        /// <summary>A half-time talk's name in the player's language, for a sentence: "holding the shape", "pushing on", "encouraging them".</summary>
        public static string TalkName(int talk) => T(TalkKeys[SchoolRules.Clamp(talk, 0, TalkKeys.Length - 1)]);

        /// <summary>A change as a signed figure: "+4", "-3", "0".</summary>
        public static string Signed(int change) => change > 0 ? "+" + change.ToString(Plain) : change.ToString(Plain);

        /// <summary>A school's name key: a private school's own; the council's share one phrase their district fills.</summary>
        public static string NameKey(int school) => SchoolRules.Def(school).Key;
    }
}
