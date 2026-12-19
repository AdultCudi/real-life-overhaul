namespace RealLifeOverhaul
{
    /// <summary>
    /// Live option values. The game fires option callbacks only once the options screen has been opened, so saved
    /// values are read from PlayerPrefs at load.
    /// </summary>
    public static class Settings
    {
        public const string CameraEnabledId = "camera_enabled";
        public const string CameraIndoorsId = "camera_indoors";
        public const string CameraPitchId = "camera_pitch";
        public const string CameraDistanceId = "camera_distance";
        public const string CameraFollowId = "camera_follow";
        public const string MapPlacesShownId = "map_places_shown";
        public const string SpecialNamesId = "special_names";
        public const string RealNamesId = "real_names";
        public const string DistrictViewId = "district_view";
        public const string CityFaultsId = "city_faults";
        public const string CityFaultsCountId = "city_faults_count";
        public const string CityFaultsFalseCostId = "city_faults_false_cost";
        public const string TextsId = "texts";
        public const string TextsDeviceId = "texts_device";
        public const string TextsThreadsId = "texts_threads";
        public const string TextsRepliesId = "texts_replies";
        public const string TextsPostsId = "texts_posts";
        public const string TextsPeopleId = "texts_people";
        public const string TextsOfficialId = "texts_official";
        public const string TextsRivalsId = "texts_rivals";
        public const string TextsLedgerId = "texts_ledger";
        public const string TextsServiceId = "texts_service";
        public const string TextsCityId = "texts_city";
        public const string PhoneCameraId = "phone_camera";
        public const string PhoneCameraGridId = "phone_camera_grid";
        public const string MouseLookId = "camera_mouselook";
        public const string MouseSensitivityId = "camera_sensitivity";
        public const string EnterWithKeyId = "enter_with_key";
        public const string WalkToggleId = "walk_toggle";
        public const string PetsId = "pets";
        public const string PetsAgelessId = "pets_ageless";
        public const string PetsCityId = "pets_city";
        public const string MealsSeatedId = "meals_seated";
        public const string MealsCookedId = "meals_cooked";
        public const string MealsDanceId = "meals_dance";
        public const string NewBuildingsId = "new_buildings";
        public const string TradesId = "build_trades";              // the building trades (Scripts/BuildTrades)
        public const string TradesOfficeId = "build_trades_office";   // ...and their architects' practice
        public const string ConstructionId = "construction";                      // the construction game (Scripts/Construction)
        public const string ConstructionDevelopersId = "construction_developers";  // ...the city's developers and the tenders
        public const string ConstructionLandTaxId = "construction_land_tax";       // ...land tax on the lots owned
        public const string ConstructionRisksId = "construction_risks";            // ...theft, storms and faults on the sites
        public const string ConstructionShowFlatsId = "construction_show_flats";   // ...show flats for a block's off plan buyers
        public const string ConstructionRenovationsId = "construction_renovations"; // ...refits of the player's own businesses, and businesses' refits to tender
        public const string ConstructionCityId = "construction_city";              // ...the city around it: rigged tenders, unpaid bills, the building of the year
        public const string ConstructionRedevelopId = "construction_redevelop";    // ...knocking down, joining, extending and converting Uptown's buildings
        public const string ConstructionCityRedevelopId = "construction_city_redevelop";   // ...how often the city's developers do it to the city's own
        public const string ConstructionBuildModeId = "construction_buildmode";    // ...build mode: the zoning cells over the map, land, zones and buildings placed
        public const string ConstructionGrowthId = "construction_growth";          // ...the city grows on its zoned land by demand, and Let it grow on the player's
        public const string ConstructionParkingId = "construction_parking";        // ...car parks: built on the player's land in build mode and let; the city's builders build them too
        public const string ConstructionAbsorbId = "construction_absorb";          // ...rival builders bought whole at their front desks, and the city's builders buying each other
        public const string ConstructionTrackId = "construction_track";            // ...its matters under way as lines in the game's objectives window
        public const string MealsTakeoutId = "meals_takeout";
        public const string HouseholdStaffId = "home_household";
        public const string GivingId = "giving";
        public const string WealthId = "wealth";
        public const string WealthGiveawayId = "wealth_giveaway";
        public const string InsuranceId = "insurance";
        public const string HealthId = "health";
        public const string DynastyId = "dynasty";
        public const string CameraFovId = "camera_fov";
        public const string CameraHeightId = "camera_height";
        public const string CarCameraId = "car_camera";
        public const string CarCameraDistanceId = "car_camera_distance";
        public const string LifeEventsId = "life_events";
        public const string EventFrequencyId = "life_frequency";
        public const string CrashConsequencesId = "crash_consequences";
        public const string TrafficAccidentsId = "traffic_accidents";
        public const string AccidentFrequencyId = "accident_frequency";
        public const string AccidentNoticesId = "accident_notices";
        public const string AccidentMarkerId = "accident_marker";
        public const string TowTrucksId = "tow_trucks";
        public const string SirenId = "siren";
        public const string PoliceId = "police";
        public const string PolicePursuitId = "police_pursuit";
        public const string PoliceCapsId = "police_caps";
        public const string PeopleId = "people";
        public const string PatrolFrequencyId = "patrol_frequency";
        public const string StreetCrimeId = "street_crime";
        public const string CrimeFrequencyId = "crime_frequency";
        public const string RagdollsId = "ragdolls";
        public const string PlayerKnockdownId = "player_knockdown";
        public const string PedestrianIncidentsId = "ped_incidents";
        public const string HornReactionsId = "horn_reactions";
        public const string NaturalAccidentsId = "natural_accidents";
        public const string SolidStreetsId = "solid_streets";
        public const string CityDriversId = "city_drivers";
        public const string CrossingSignalsId = "crossing_signals";
        public const string PhoneContactsId = "phone_contacts";
        public const string PhoneContactGroupsId = "phone_contact_groups";
        public const string PhoneSkinId = "phone_skin";
        public const string PhoneFoldersId = "phone_folders";
        public const string NoticeLookId = "notice_look";
        public const string FirstDaysHintsId = "firstdays_hints";
        public const string NoticeShowRoadId = "notice_show_road";
        public const string NoticeShowMoneyId = "notice_show_money";
        public const string NoticeShowPropertyId = "notice_show_property";
        public const string NoticeShowWorkId = "notice_show_work";
        public const string NoticeShowBusinessId = "notice_show_business";
        public const string NoticeShowTechId = "notice_show_tech";
        public const string NoticeShowNewsId = "notice_show_news";
        public const string NoticeShowPeopleId = "notice_show_people";
        public const string NoticeShowOtherId = "notice_show_other";
        public const string CarSpeedId = "car_speed";           // the old single "car speed %" slider: dropped at load
        public const string CarTuningId = "car_tuning";
        public const string CarTopSpeedId = "car_top_speed";
        public const string CarAccelerationId = "car_acceleration";
        public const string SmoothThrottleId = "smooth_throttle";
        public const string SpeedometerId = "speedometer";
        public const string AutoSignalsId = "auto_signals";
        public const string HandlingId = "car_handling";
        public const string HandlingSoftnessId = "car_handling_softness";
        public const string HandlingBounceId = "car_handling_bounce";
        public const string HandlingRollId = "car_handling_roll";
        public const string HandlingGripId = "car_handling_grip";
        public const string HandlingSteeringId = "car_handling_steering";
        public const string HandlingBrakesId = "car_handling_brakes";
        public const string HandlingOtherModsId = "car_handling_modded";
        public const string VisualsEnabledId = "visuals_enabled";
        public const string SaturationId = "visuals_saturation";
        public const string ContrastId = "visuals_contrast";
        public const string BloomId = "visuals_bloom";
        public const string DetailId = "visuals_detail";
        public const string ShadowReachId = "render_shadow_reach";
        public const string ShadowCascadesId = "render_shadow_cascades";
        public const string LodReachId = "render_lod_reach";
        public const string GraphicsLookId = "graphics_look";   // realistic graphics: the look of the whole picture
        public const string GraphicsCostId = "graphics_cost";   // ...and what it may cost the graphics card
        public const string CharacterHighDetailId = "character_high_detail";
        public const string CharacterHighDetailPeopleId = "character_high_detail_people";
        public const string CharacterHairId = "character_hair";
        public const string CharacterLightingId = "character_lighting";
        public const string CharacterNewLooksId = "character_new_looks";
        public const string CharacterSkinId = "character_skin";
        public const string LampHazeId = "lamp_haze";
        public const string CrimeAgainstPlayerId = "crime_against_player";
        public const string OffenceRedLightId = "offence_red_light";
        public const string OffenceSpeedingId = "offence_speeding";
        public const string OffencePavementId = "offence_pavement";
        public const string OffenceWrongWayId = "offence_wrong_way";
        public const string OffenceDrinkId = "offence_drink";
        public const string OffenceJaywalkId = "offence_jaywalk";
        public const string OffenceCrossRedId = "offence_cross_red";
        public const string OffenceHornId = "offence_horn";
        public const string TwoWheelerOffencesId = "offence_two_wheelers";   // not one of the eight: a rider is looked at by the same switches (OffenceSwitches.For)
        public const string TwoWheelerCrashesId = "crash_two_wheelers";
        internal const string OffencesOlderSwitch = "player_offences";   // the one switch an older version had for all of these: each takes its value (MoveOffences) and it is deleted
        // the patrol switch of an older version, now the slider's 0: listed here so OptionKeys brings it over from a copy's id like the rest
        internal const string PatrolOlderSwitch = PatrolOptionRules.OlderSwitch;

        /// <summary>
        /// The ids of the eight traffic offence options, the horn last: what the older switch's value is handed to (MoveOffences),
        /// and what an older settings file's line for it stands for (Presets.Import).
        /// </summary>
        internal static readonly string[] OffenceIds =
        {
            OffenceRedLightId, OffenceSpeedingId, OffencePavementId, OffenceWrongWayId, OffenceDrinkId, OffenceJaywalkId, OffenceCrossRedId, OffenceHornId
        };
        public const string PolicePresenceId = "police_presence";
        public const string CityLifeId = "city_life";
        public const string CityDensityId = "city_density";
        public const string CityWorkersId = "city_workers";
        public const string CityEverydayId = "city_everyday";
        public const string CityInteractionsId = "city_interactions";
        public const string JobsId = "jobs";
        public const string JobPayId = "job_pay";
        public const string JobTaxiEasyId = "job_taxi_easy";
        public const string JobCartSoundsId = "job_cart_sounds";
        public const string GigMusicId = "gig_music";
        public const string GigMusicOrderId = "gig_music_order";
        public const string FamilyId = "family";
        public const string UtilitiesId = "utilities";
        public const string ExchangeHouseId = "exchange_house";
        public const string UtilitiesNetSpeedId = "utilities_net_speed";
        public const string UtilitiesLineMarketId = "utilities_line_market";
        public const string FamilyAtHomeId = "family_at_home";
        public const string FamilyWeddingId = "family_wedding";
        public const string FamilyChildrenId = "family_children";
        public const string FamilyRelativesId = "family_relatives";
        public const string FamilyFrictionId = "family_friction";
        public const string FamilyWorkId = "family_work";
        public const string FamilyWealthMoodId = "family_wealth_mood";
        public const string FamilyExpectId = "family_expect";
        public const string FamilyInterestId = "family_interest";   // who the player is interested in; saved under the id it had as Family's option
        public const string RomanceYoungerId = "romance_younger";   // years younger than the player that somebody they could fall for may be
        public const string RomanceOlderId = "romance_older";       // ...and years older
        public const string RomanceStageDaysId = "romance_stage_days";   // the most days any stage of a relationship takes: dating to partner, moving in, the ring, the wedding date
        public const string FriendsQuizId = "friends_quiz";         // friends drop hints about themselves, and quiz the player when they bring them to meet their friends
        public const string FirstImpressionsId = "social_first_impressions";   // somebody newly met has heard of the player's name: their first trust moves with it
        public const string FamilyYearWeeksId = "family_year_weeks";
        public const string FamilyMomContactId = "family_mom_contact";
        public const string FamilySchoolRideId = "family_school_ride";
        public const string FamilyOutingsId = "family_outings";
        public const string CivicId = "civic";
        public const string CivicElectionsId = "civic_elections";
        public const string CivicConstructionId = "civic_construction";
        public const string CivicOfficeId = "civic_office";
        public const string DrivingLicenceId = "driving_licence";
        public const string StartWithLicenceId = "licence_start_with";
        public const string DrivingSchoolId = "driving_school";
        public const string LicencePointsId = "licence_points";
        public const string PlannerId = "planner";
        public const string PlannerRemindersId = "planner_reminders";
        public const string PlannerMorningId = "planner_morning";
        public const string CalendarId = "calendar";
        public const string HustlesId = "hustles";
        public const string EconomyId = "economy";
        public const string EconomyGradeUpNotesId = "economy_grade_up_notes";
        public const string EconomyDayResultId = "economy_day_result";   // the day-end panel and the top bar show the game's figure with the mod's money
        public const string EconomyGoalRewardsId = "economy_goal_rewards";   // a personal goal reached pays a reward sized by its tier
        public const string EconomyProductsId = "economy_products";
        public const string EconomySharkId = "economy_shark";
        public const string EconomyConsequencesId = "economy_consequences";
        public const string EconomyLevelId = "economy_level";
        public const string StartDebtId = "start_debt";                     // a new game begins owing a student loan (Economy/Banking/Terms/StartDebtRules)
        public const string StartDebtDegreeId = "start_debt_degree";        // ...and what the loan paid for
        public const string EconomyLoanYearId = "economy_loan_year";        // the means test for a loan counts a 60 day year's paying-back days at most (Banking/Terms/LoanMeansRules)
        public const string EconomyCityId = "economy_city";
        public const string EconomyCityLevelId = "economy_city_level";
        public const string EconomyAppId = "economy_app";                   // the Economy app on the phone (Scripts/Outlook)
        public const string EconomyAppLookId = "economy_app_look";          // ...its look: dark or light
        public const string EconomyRateAheadId = "economy_rate_ahead";
        public const string VenturesInvestorsId = "ventures_investors";
        public const string MarketsId = "ventures_market";        // (the old market's option: kept, so that a player's choice carries over to the city's stock market)
        public const string MarketsMarginId = "markets_margin";
        public const string MarketsListingId = "markets_listing";
        public const string MarketsBotsId = "markets_bots";
        public const string MarketsDividendNotesId = "markets_dividend_notes";
        public const string MarketsBondsId = "markets_bonds";
        public const string MarketsBondSoFarId = "markets_bond_so_far";
        public const string MarketsLargeId = "markets_large";
        public const string MarketsReinvestId = "markets_reinvest";
        public const string MarketsDerivativesId = "markets_derivatives";
        public const string MarketsBuildersId = "markets_builders";              // the city's builders on the market, building materials and a project's hedge
        public const string MarketsHoldingId = "markets_holding";
        public const string MarketsExtrasId = "markets_extras";                  // splits by a board's own level, the index fund, block trades, a bank on the market
        public const string VenturesLevelId = "ventures_level";
        public const string EconomyCompanyId = "economy_company";
        public const string EconomyCompanyLevelId = "economy_company_level";
        public const string EconomyCompanyStaffId = "economy_company_staff";
        public const string EconomyCompanyAgreeUpToId = "economy_company_agree_up_to";   // ...a request for a raise of this share of the pay or less is agreed by itself
        public const string EconomyCompanyMatchRivalsId = "economy_company_match_rivals";   // ...a rival's offer to staff or a professional is matched by itself up to the same limit
        public const string EconomyCompanyCoverId = "economy_company_cover";
        public const string EconomyCompanyMarketingId = "economy_company_marketing";
        public const string EconomyCompanyTaxId = "economy_company_tax";
        public const string EconomyCompanyHideId = "economy_company_hide";
        public const string EconomyCompanyLicencesId = "economy_company_licences";
        public const string EconomyRotaId = "economy_rota";
        public const string StaffAvailabilityId = "staff_availability";
        public const string EconomyManagersId = "economy_managers";
        public const string EconomyHierarchyId = "economy_hierarchy";
        public const string EstateId = "economy_estate";
        public const string EstateHotelId = "economy_estate_hotel";
        public const string EstateHireId = "economy_estate_hire";
        public const string EstateRentId = "economy_estate_rent";
        public const string EstateDutiesId = "economy_estate_duties";
        public const string EstateFlatsId = "economy_estate_flats";
        public const string EconomyOnlineId = "economy_online";
        public const string EconomyOnlineWaitNotesId = "economy_online_wait_notes";
        public const string TechPeopleId = "tech_people";
        public const string TechJobsId = "tech_jobs";
        public const string TechSearchRushId = "tech_search_rush";
        public const string TechSeatHiresId = "tech_seat_hires";
        public const string TechManagerId = "tech_manager";
        public const string TechSectorId = "tech_sector";
        public const string TechOfferNotesId = "tech_offer_notes";
        public const string TechDealKindsId = "tech_deal_kinds";
        public const string TechInfraOfferId = "tech_infra_offer";
        public const string TechStartupsId = "tech_startups";
        public const string TechDeployId = "tech_deployments";
        public const string TechSupportId = "tech_support";
        public const string TechResearchId = "tech_research";
        public const string TechSiteRoomsId = "tech_site_rooms";
        public const string TechSiteHqId = "tech_site_hq";
        public const string TechSiteCloudId = "tech_site_cloud";
        public const string TechSiteOfficesId = "tech_site_offices";
        public const string EconomyDealerId = "economy_dealer";
        public const string EconomyDealerFloorId = "economy_dealer_floor";
        public const string EconomyDealerSupplyId = "economy_dealer_supply";
        public const string EconomyDealerOtherCarsId = "economy_dealer_other_cars";
        public const string ParkingSpacesId = "parking_spaces";
        public const string EconomyCleaningId = "economy_cleaning";
        public const string EconomySaleId = "economy_sale";
        public const string PricePageLiveId = "price_page_live";
        public const string OfficeConversionId = "office_conversion";
        public const string EconomyBankId = "economy_bank";
        public const string EconomyBranchId = "economy_bank_branch";
        public const string EconomyBankRiskId = "economy_bank_risk";
        public const string EndScaleId = "economy_endscale";
        public const string LivingPopulationId = "living_population";
        public const string LivingDesksId = "living_desks";
        public const string UiInterfaceId = "ui_interface";
        public const string UiMotionId = "ui_motion";
        public const string UiNeedsSizeId = "ui_needs_size";     // the needs bars of the RLO interface's bar: how large
        public const string UiNeedsPlaceId = "ui_needs_place";   // ...and where they stand: in the bar, or a row of their own along the top
        public const string LivingStudioId = "living_studio";
        public const string TechGamePaceId = "tech_game_pace";   // how fast a studio builds a game: 0 normal, 1 brisk (a third shorter), 2 fast (half)
        public const string TechProfitAiId = "tech_profit_ai";   // what the AI labs' products earn, per cent of the rules' figure (Tech/Firms/TechProfitRules)
        public const string TechProfitOtherId = "tech_profit_other";   // ...and what every other tech company's earn
        public const string LivingFlareId = "living_flare";
        public const string LivingFirmsId = "living_firms";
        public const string TechPartnersId = "tech_partners";   // partnerships between a tech firm's product and a listed company or a startup (Tech/Partners)
        public const string LivingSchemesId = "living_schemes";
        public const string LivingTripsId = "living_trips";
        public const string LivingRivalsSeenId = "living_rivals_seen";   // ...rivals seen around the city (Scripts/RivalsSeen)
        public const string LivingSpoilageId = "living_spoilage";
        public const string LivingSpoilagePaceId = "living_spoilage_pace";
        public const string LivingSpoilageGiveId = "living_spoilage_give";
        public const string LivingColdRoomsId = "living_cold_rooms";
        public const string LivingColdFridgesId = "living_cold_fridges";
        public const string LivingDeliveryDaysId = "living_delivery_days";
        public const string LivingPartiesId = "living_parties";
        public const string WealthPartyId = "wealth_party";
        public const string LivingSuppliersId = "living_suppliers";
        public const string EconomyBrandsId = "economy_brands";
        public const string EconomyHoldingId = "economy_holding";
        public const string EconomyHoldingBoardsId = "economy_holding_boards";
        public const string EconomyBanksId = "economy_banks";
        public const string EconomyPocketId = "economy_pocket";
        public const string MinimapId = "nav_minimap";
        public const string GpsId = "nav_gps";
        public const string MinimapRotateId = "nav_rotate";
        public const string NavOtherRouteId = "nav_other_route";
        public const string MinimapSizeId = "nav_size";
        public const string MinimapZoomId = "nav_zoom";
        public const string MinimapBaseId = "nav_base";
        public const string Minimap25Id = "nav_minimap25";
        public const string RoadsideChecksId = "roadside_checks";
        public const string HeavyLicenceId = "heavy_licence";
        public const string ShowTestToolsId = "show_test_tools";       // Meta: the "Test tools" section of the options page
        public const string DevDiagnosticsId = "dev_diagnostics";      // Meta: the diagnostic keys (F7, Shift+F7, F9) and the Info lines in the log
        public const string GarageId = "garage";
        public const string GarageCosmeticsId = "garage_cosmetics";
        public const string GarageTuningId = "garage_tuning";
        public const string GarageUnderglowId = "garage_underglow";
        public const string GaragePoliceId = "garage_police";
        public const string GarageSoundsId = "garage_sounds";
        public const string GarageResaleId = "garage_resale";
        public const string GarageScooterHoldId = "garage_scooter_hold";
        public const string GarageModCarsId = "garage_mod_cars";
        public const string GarageRoofCargoId = "garage_roof_cargo";
        public const string GarageOrderWorkId = "garage_order_work";
        public const string TwoWheelersId = "two_wheelers";
        public const string HomeLifeId = "home_life";
        public const string HomeNeedsId = "home_needs";
        public const string HomeRoutinesId = "home_routines";
        public const string HomeSleepId = "home_sleep";
        public const string HomeIllnessId = "home_illness";
        public const string HomeFitnessId = "home_fitness";
        public const string HomeBodyId = "home_body";
        public const string HomeJogId = "home_jog";
        public const string HomeWorkBreaksId = "home_work_breaks";   // a coffee or a glass of water at the machines of a business of the player's own or the building of their job
        public const string HomeMorningId = "home_morning";
        public const string HomeMorningNewsId = "home_morning_news";
        public const string HomeStripId = "home_strip";
        public const string HomeEasyId = "home_easy";
        public const string HomeDietId = "home_diet";
        public const string LawPrecinctsId = "law_precincts";
        public const string LawCustodyId = "law_custody";
        public const string LawArrestsId = "law_arrests";
        public const string LawReputationId = "law_reputation";
        public const string LawStationId = "law_station";
        public const string LawStationFurnitureId = "law_station_furniture";
        public const string LawMapMarkersId = "law_map_markers";
        public const string BusesId = "transit_buses";
        public const string TransitPeopleId = "transit_people";
        public const string SubwayJourneyId = "transit_subway";
        public const string TaxiCallId = "transit_taxi_call";
        public const string CarOwnershipId = "car_ownership";
        public const string CarEasyId = "car_easy";
        public const string LeisureId = "leisure";
        public const string LeisureChessId = "leisure_chess";
        public const string LeisureFishingId = "leisure_fishing";
        public const string LeisureHoopsId = "leisure_hoops";
        public const string LeisureNightOutId = "leisure_night_out";
        public const string LeisureSightsId = "leisure_sights";
        public const string LeisureCinemaId = "leisure_cinema";
        public const string ClothesShopsId = "clothes_shops";
        public const string ClothesMustBeBoughtId = "clothes_must_be_bought";
        public const string NightLifeId = "night_life";
        public const string AmbientSoundId = "ambient_sound";
        public const string AmbientBirdsId = "ambient_birds";
        public const string AmbientNightId = "ambient_night";
        public const string AmbientCityId = "ambient_city";
        public const string AmbientCrowdId = "ambient_crowd";
        public const string RadioHudId = "radio_hud";
        public const string PhotoModeId = "photo_mode";
        public const string CityFiresId = "city_fires";
        public const string FireFrequencyId = "fire_frequency";
        public const string WeatherMattersId = "weather_matters";
        public const string WeatherFrequencyId = "weather_frequency";
        public const string SeasonsId = "seasons";
        public const string SnowLookId = "snow_look";
        public const string SeasonTreesId = "season_trees";
        public const string SeasonSkyId = "season_sky";
        public const string SeasonRainId = "season_rain";
        public const string SeasonLeavesId = "season_leaves";
        public const string SeasonBarId = "season_bar";
        public const string SeasonBarSizeId = "season_bar_size";   // ...how large it is drawn
        public const string SeasonCoatsId = "season_coats";
        public const string SeasonBesideAlcwareId = "season_beside_alcware";
        public const string ChristmasStreetId = "christmas_street";   // the game's own Christmas street decorations stay in the city (off: they are kept out, and come back when it is switched on)
        public const string StreetEventsId = "street_events";
        public const string StreetEventFrequencyId = "street_event_frequency";
        public const string StreetProtestNotesId = "street_protest_notes";
        public const string SocialId = "social";
        public const string SocialMeetingsId = "social_meetings";
        public const string SocialRelationshipsId = "social_relationships";
        public const string SocialOutingsId = "social_outings";
        public const string SocialContactId = "social_contact";
        public const string SocialTextsId = "social_texts";
        public const string SocialTextsMaxId = "social_texts_max";
        public const string SocialComposerId = "social_composer";
        public const string SocialPassionsId = "social_passions";
        public const string SocialMomentsId = "social_moments";
        public const string SocialNetworkingId = "social_networking";
        public const string LoveSeeingId = "love_seeing";
        public const string LoveHookupsId = "love_hookups";
        public const string LoveSurpriseId = "love_surprise";
        public const string StreetTalkId = "street_talk";
        public const string StreetBrushId = "street_brush";
        public const string SocialNewspaperId = "social_newspaper";
        public const string SocialMediaId = "social_media";
        public const string SocialMediaNoticesId = "social_media_notices";
        public const string FlareBusyId = "flare_busy";
        public const string FlareCityOfficeId = "flare_city_office";
        public const string FlareSharePostsId = "flare_share_posts";
        public const string FlareSharePicturesId = "flare_share_pictures";
        public const string FlareFilterId = "flare_filter";
        public const string FlareThemeId = "flare_theme";
        public const string FlarePicturesId = "flare_pictures";
        public const string FlareCityPhotosId = "flare_city_photos";
        public const string FlareManagerRepliesId = "flare_manager_replies";
        public const string StandingId = "standing";
        public const string StandingStreetId = "standing_street";
        public const string StandingPressId = "standing_press";
        public const string StandingCorruptionId = "standing_corruption";
        public const string StandingRequestNotesId = "standing_request_notes";
        public const string RivalsId = "rivals";
        public const string RivalsStrengthId = "rivals_strength";
        public const string RivalsFirstId = "rivals_first";
        public const string RivalsHoldingsId = "rivals_holdings";
        public const string RivalsBoardId = "rivals_board";
        public const string LedgerKiosksId = "ledger_kiosks";
        public const string LedgerOnlineId = "ledger_online";
        public const string LedgerOnlineNotesId = "ledger_online_notes";
        public const string LedgerStoriesId = "ledger_stories";
        public const string HotelsId = "travel_hotels";
        public const string HolidaysId = "travel_holidays";
        public const string TravelExtrasId = "travel_extras";
        public const string HolidayRestId = "holiday_rest";
        public const string HolidayFlightsId = "holiday_flights";
        public const string CareersId = "careers";
        public const string SideJobsId = "side_jobs";
        public const string CareersStudyId = "careers_study";
        public const string CareersDegreesId = "careers_degrees";
        public const string CareersJobsId = "careers_jobs";
        public const string CareersLifeId = "careers_life";
        public const string CareersOwnId = "careers_own";
        public const string CareersOwnOfferNotesId = "careers_own_offer_notes";
        public const string CareersOwnDeskId = "careers_own_desk";
        public const string CareersOwnHoursId = "careers_own_hours";
        public const string CareersLadderId = "careers_ladder";
        public const string CareersFamilyId = "careers_family";
        public const string CareersAgencyNoteId = "careers_agency_note";
        public const string CareersFitnessId = "careers_fitness";
        public const string CareersClassStartId = "careers_class_start";
        public const string CareersSkillFadeId = "careers_skill_fade";
        public const string CareersRejectReasonId = "careers_reject_reason";
        public const string BusinessId = "business_pressure";
        public const string BusinessFrequencyId = "business_frequency";
        public const string BusinessEasyId = "business_easy";
        public const string BusinessRivalsId = "business_rivals";
        public const string BusinessRacketId = "business_racket";
        public const string BusinessInspectionsId = "business_inspections";
        public const string BusinessStaffId = "business_staff";
        public const string BusinessSuppliersId = "business_suppliers";
        public const string BusinessCustomersId = "business_customers";
        public const string BusinessAuditId = "business_audit";
        public const string BusinessOpportunitiesId = "business_opportunities";
        public const string InteriorsId = "interiors";
        public const string InteriorsStandardStrengthId = "interiors_standard_strength";
        public const string InteriorsDecorStrengthId = "interiors_decor_strength";
        public const string InteriorsPricesStrengthId = "interiors_prices_strength";
        public const string InteriorsWearStrengthId = "interiors_wear_strength";
        public const string InteriorsBasketId = "interiors_basket";
        // The drop-downs the four sliders above replaced, read while a slider has no saved value, so a choice made there
        // is kept (InteriorRules' "Was" tables).
        private const string StandardLevelWas = "interiors_standard_level", DecorLevelWas = "interiors_decor_level", PricesLevelWas = "interiors_prices_level", WearLevelWas = "interiors_wear_level";
        // The switches those drop-downs replaced: read when neither has a saved choice, so a part switched off stays off.
        private const string StandardSwitchWas = "interiors_standard", DecorSwitchWas = "interiors_decor", PricesSwitchWas = "interiors_prices", WearSwitchWas = "interiors_wear";
        // Set once the basket's and the decor's old defaults were moved to the new ones (MoveInteriorDefaults).
        private const string InteriorDefaultsMoved = "interiors_defaults_moved";
        private const int DecorChoiceWas = 1, DecorChoiceNow = 2;   // the decor drop-down's 5% and 10%
        public const string InteriorsStandingId = "interiors_standing";
        public const string InteriorsStaffId = "interiors_staff";
        public const string DesignsId = "designs";
        public const string NewShopsId = "new_shops";
        public const string GoodsId = "goods";
        public const string LoyaltyId = "loyalty";
        public const string PermadeathId = "permadeath";
        public const string NewGroundTestRoadId = "newground_test_road";   // NewGround: a developer's test road, read at each load
        public const string UptownId = "uptown";   // Uptown, north of Manhattan: its ground laid at each load
        public const string UptownSubwayId = "uptown_subway";   // ...its subway stations, joined to the game's network (Scripts/Subway)
        public const string LandmarksId = "uptown_landmarks";   // Uptown's landmarks: the tower, the mall and the stadium (Scripts/Landmarks)
        public const string SchoolsId = "uptown_campus";        // Birchwood School's campus on Uptown's west square and the city's schools (Scripts/Schools)
        public const string SchoolSportId = "schools_sport";    // ...and the schools' sport: matches, funding, sports scholarships and the sport's name
        public const string PrivateUniversityId = "private_university";   // an academy of the player's chartered as a university (Scripts/Universities)
        public const string UptownHeightsId = "uptown_heights"; // Uptown's and Cedar Heights' height zones: the look pick and the construction game's limits by block (Scripts/Uptown/HeightRules)
        public const string UptownAmenitiesId = "uptown_amenities"; // green squares, pocket greens, courts and playgrounds on the district's empty land (Scripts/Amenities)

        public static bool CameraEnabled = true;
        public static bool CameraIndoors = false;
        public static int CameraPitch = 18;      // degrees above the horizon
        public static int CameraDistance = 6;    // metres behind the player
        public static int CameraFollow = 5;      // 0 = never swing behind the player (only without mouse look)
        public static bool CityFaults = true;       // real faults in the city, rolled at random as the game runs
        public static int CityFaultsCount = 1;      // ...how many at once: 0 a few, 1 some, 2 many
        public static bool CityFaultsFalseCost = true;   // ...a report of nothing costs a little Flare reputation, and many stop the crews for a few days
        public static bool Texts = true;            // RLO Texts
        public static int TextsDevice = 0;          // ...where it runs: 0 Auto (the processor unless a GPU has ample free memory), 1 the processor, 2 the GPU
        public static int TextsThreads = 0;         // ...processor threads: 0 Auto (by the cores, Texts/TextSpeed), 1 two, 2 three, 3 four
        public static bool TextsReplies = true;     // ...Flare comments and replies
        public static bool TextsPosts = true;       // ...Flare posts of the city's people and businesses
        public static bool TextsPeople = true;      // ...messages from people: texts, Flare messages, greetings face to face
        public static bool TextsOfficial = true;    // ...the city's accounts and their answers
        public static bool TextsRivals = true;      // ...the rival tycoons
        public static bool TextsLedger = true;      // ...the City Ledger's briefs
        public static int TextsService = 0;         // ...Your own AI: the AI service the cards go to
        public static bool TextsCity = true;        // ...people's texts after the player's news (a pack or not); with a pack of data 6, the staff's and gossip
        public static bool DistrictView = true;     // the district view on the city map: its rows in the map's filter list, the tint and the card
        public static bool PhoneCamera = true;      // the Camera and Gallery apps on the phone: rear camera and selfie, photos kept per save
        public static bool PhoneCameraGrid = true;  // ...the viewfinder opens with the rule of thirds' grid showing
        public static bool MapPlacesShown = true;   // the mod's places on the city map: their markers and their rows in the map's filter list
        public static bool SpecialNames = true;     // the mod's special buildings carry their own names wherever the game names a building
        public static bool RealNames = false;       // the mod's company names are told as the player's own names file gives them; off, no file is read and nothing changes
        public static bool MouseLook = true;     // GTA-style: mouse steers the camera, cursor locked
        public static int MouseSensitivity = 6;
        public static bool EnterWithKey = true;  // E/F near a door enters the building
        public static bool Pets = true;          // pets in the family: adoption, care at home, walks, the vet, shows (Pets)
        public static bool PetsAgeless;          // ...no pet grows old or dies
        public static bool PetsCity = true;      // ...the city's people walk dogs
        public static bool WalkToggle = true;    // on foot, the walk key walks and gives back the game's own pace
        public static bool MealsSeated = true;   // a meal is eaten at a free seat nearby, with the food in front
        public static bool MealsCooked = true;   // a meal cooked at home is carried to a seat and eaten there
        public static bool MealsDance = true;    // "Dance" in the radio panel over a loudspeaker playing music
        public static bool NewBuildings = true;  // the mod's own buildings, made at each load from the city's own designs
        public static bool Trades = true, TradesOffice = true;   // the building trades at the works sites, and the architects' practice on a floor
        public static bool Construction = true;            // a construction company of the player's: land, projects, tenders and the rival builders
        public static bool ConstructionDevelopers = true;  // the city's developers build on the district's lots, and works are put out to tender
        public static bool ConstructionLandTax = true;     // the lots the player owns pay land tax, and more kept empty
        public static bool ConstructionRisks = true;       // theft, storm damage and faults coming to light on the company's works
        public static bool ConstructionShowFlats = true;   // a show flat dressed in one of the show flats' designs for a block sold off plan, with its viewings
        public static bool ConstructionRenovations = true; // the player's businesses refitted by their company or a contractor, and businesses' refits out to tender
        public static bool ConstructionCity = true;        // rigged tenders, unpaid bills taken to court, and the City Ledger's building of the year
        public static bool ConstructionRedevelop = true;   // Uptown's buildings knocked down, their ground joined or split and built on again, storeys added, uses changed
        public static int ConstructionCityRedevelop = 2;   // the city's developers redevelop Uptown's own buildings: 0 Off, 1 Slow, 2 Usual, 3 Lively
        public static bool ConstructionBuildMode = true;   // build mode from the Construction app: the city map over Uptown with its zoning cells
        public static bool ConstructionGrowth = true;      // buildings that grow: the city's developers on the council's zoned land by demand, Let it grow on the player's
        public static bool ConstructionParking = true;     // car parks: the player's on their land in build mode, public pay parking and leases; the city's builders' too
        public static bool ConstructionAbsorb = true;      // the player buys a rival builder whole at its front desk and it leaves the city's tenders, quotes and land auctions
        public static bool ConstructionTrack = true;       // the construction matters under way shown in the game's objectives window
        public static bool MealsTakeout = true;  // food carried in a bag is eaten from a plate once seated; a home dish can be packed to take
        public static bool Health = true;   // illnesses and injuries that can turn serious, the doctor's appointment, hospital stays, health insurance, medical debt and sick leave
        public static bool Giving = true;   // gifts to the city's charities and money for people: gifts, standing gifts, loans, asks and the deduction
        public static bool Wealth = true;   // gifts from flowers to a ridiculous one for the people the player knows, and the way past the hospital's waiting room for a fee
        public static bool WealthGiveaway = true;   // a cash giveaway the player posts on Flare, and the rival tycoons' (needs wealth and Flare)
        public static bool Insurance = true;   // cover the player buys: a tier for each car's policy, a policy for each home, and one app for those, the health plan and business cover
        public static bool Dynasty = true;  // a will, estate tax, retiring and an heir who carries on; off: the game's own end in old age, as before
        public static bool HouseholdStaff = true;   // a cleaner, a cook, a butler or a mechanic taken on for the home through the phone
        public static int CameraFov = 55;        // degrees, vertical
        public static bool LifeEvents = true;
        public static int EventFrequency = 5;        // about this many random events per game week
        public static bool CrashConsequences = true;
        public static bool TrafficAccidents = true;
        public static bool AccidentNotices = true;   // the notifications (and their sound) as an accident of other people's unfolds
        public static bool AccidentMarker = true;    // the game's destination marker on an accident, and so the route to it
        public static bool TowTrucks = true;         // a tow truck takes a wreck away once its scene has cleared; off, the wreck simply goes
        public static int AccidentFrequency = 2;     // 1 = rare, 10 = constant
        public static bool Siren = true;
        public static bool Police = true;            // patrol cars attend accidents and chase hit-and-run drivers
        public static bool PolicePursuit = true;     // the player is chased after hitting a car and driving off
        public static bool PoliceCaps = true;        // officers wear a cap; off, every officer goes bare headed (People/OfficerCapRules)
        public static bool People = true;            // drivers, paramedics and officers on foot at accidents and traffic stops
        public static int PatrolFrequency = 3;       // 0 = no foot patrols near the player, 1 = rare, 10 = nearly always one about
        public static bool StreetCrime = true;       // foot chases, stops and disturbances on the pavement
        public static int CrimeFrequency = 2;        // 1 = rare, 10 = constant
        public static bool Ragdolls = true;          // people hit by a car fall as ragdolls and can be hurt or killed
        public static bool PlayerKnockdown = true;   // traffic can knock the player down when on foot
        public static bool PedestrianIncidents = true;   // now and then a traffic car hits someone near the player
        public static bool HornReactions = true;         // people hurry, glare or look round when the player sounds the horn
        public static bool NaturalAccidents = true;      // accidents come from reckless drivers on the road, in view
        public static bool SolidStreets = true;          // traffic brakes for people in the road, sounds its horn and waits
        public static bool CityDrivers = true;           // the city's cars slow in good time, leave room to park and let the player out
        public static bool CrossingSignals = true;       // the signal poles' dark faces show people a red hand or a green man (Traffic/Signals)
        public static bool PhoneContacts = true;
        public static bool PhoneContactGroups = true;   // the Contacts app's category buttons hold the mod's contacts in groups; off, they stay in General as before
        public static bool CarTuning = true;         // each car gets the acceleration and top speed of its kind
        public static int CarTopSpeed = 100;         // percent of the car's own target top speed
        public static int CarAcceleration = 100;     // percent: at 150 a car reaches 100 km/h in two thirds of its own target time
        public static bool SmoothThrottle = true;    // the throttle key eases the pedal down instead of flooring it
        public static bool Speedometer = true;
        public static bool AutoSignals = true;       // the car you drive switches its turn signals on and off by itself as it turns
        public static int Handling = 2;              // the driven car's weight, soft ride, roll and sliding: 0 off, 1 light, 2 full, 3 heavy
        public static int HandlingSoftness = 100;    // the test tools' tuning sliders, per cent of the design: the springs' softness...
        public static int HandlingBounce = 100;      // ...how lightly the bounce is damped
        public static int HandlingRoll = 100;        // ...the body roll
        public static int HandlingGrip = 100;        // ...the tyres' grip
        public static int HandlingSteering = 100;    // ...the steering's reach at speed
        public static int HandlingBrakes = 100;      // ...how quickly the brakes build
        public static bool HandlingOtherMods = true; // a car of another mod that rides stiffer than the game's cars of its kind is given their soft ride
        public static bool PhoneSkin = true;         // modern phone body, wallpaper and status bar
        public static bool PhoneFolders = true;      // the mod's apps in folders on the home screen, and a dock; off, the plain pages of before
        public static bool FirstDaysHints = true;    // the once-only hint on the second city day that points to the Guide's page "Your first days" (Meta/FirstDays)
        public static bool NoticeLook = true;        // the mod's notifications carry a picture of their kind on a disc of the mod's colour
        public static bool NoticeShowRoad = true;    // the mod's notifications about the road pop up; off, they go straight into the notification list (GameUi/NoticeMute)
        public static bool NoticeShowMoney = true;   // ...about money, banks and markets (bills, debts and taxes always pop up)
        public static bool NoticeShowProperty = true;   // ...about property, letting and the roommate
        public static bool NoticeShowWork = true;    // ...about work, careers and study
        public static bool NoticeShowBusiness = true;   // ...about running the player's businesses
        public static bool NoticeShowTech = true;    // ...about the tech sector
        public static bool NoticeShowNews = true;    // ...about the news, the city and the weather
        public static bool NoticeShowPeople = true;  // ...about family and friends
        public static bool NoticeShowOther = true;   // ...the mod's other notifications (the police's and health's have no switch: they always pop up)
        public static bool CarCamera = true;     // chase camera while driving
        public static int CarCameraDistance = 8; // metres behind the car
        public static int CameraHeight = 15;     // look-at height above the player's feet, in tenths of a metre
        public static bool VisualsEnabled = true;
        public static int Saturation = 12;
        public static int Contrast = 10;
        public static int Bloom = 0;             // percent; 0 leaves the game's bloom alone (bloom costs performance)
        public static int Detail = 100;          // LOD distance, percent of vanilla (above 100 costs performance)
        public static int ShadowReach = RenderLevelRules.Game;       // the sun's shadows, percent of the game's distance
        public static int ShadowCascades = RenderLevelRules.GameCascades;   // the sun's shadow cascades: 0 the game's own, else 1 to 4
        public static int LodReach = RenderLevelRules.Game;          // level-of-detail distances, percent of the game's
        public static int GraphicsLook = 0;      // realistic graphics: 0 Off (the game's own picture), 1 Natural, 2 Filmic, 3 Vivid (Gfx.GraphicsRules.DefaultLook)
        public static int GraphicsCost = 0;      // ...what it may cost: 0 Free (no pass added), 1 Balanced, 2 High (Gfx.GraphicsRules.DefaultCost)
        public static bool CharacterHighDetail = true;   // the player is drawn with the game's detailed character set in the city
        public static bool CharacterHighDetailPeople = false;   // ...and the people the player knows, three at most, up close (off: it costs frames while they are in view)
        public static bool CharacterHair = true;         // solid base layer and calmer highlights for detailed hair and beards
        public static bool CharacterLighting = true;     // fill and rim light in character creation and the shop previews
        public static bool CharacterNewLooks = true;     // the mod's own hair, beards and clothes on the player (picked on the options page)
        public static bool LampHaze = true;              // the glow cone and the volumetric scatter of the game's street lamps (off: the light only)
        public static bool CharacterSkin = false;        // skin finish on the player (off: a small change, close up only)
        public static bool CrimeAgainstPlayer = true;    // pickpockets, muggers, break-ins, scam calls: all capped, all with days of rest between
        public static bool OffenceRedLight = true;       // running a red light can get the player pulled over
        public static bool OffenceSpeeding = true;       // so can speeding
        public static bool OffencePavement = true;       // so can driving fast on the pavement
        public static bool OffenceWrongWay = true;       // so can driving fast against the traffic
        public static bool OffenceDrink = true;          // driving after drinks (Leisure reports it) can start a stop, and adds a fine to any stop
        public static bool OffenceJaywalk = true;        // an officer shouts at the player walking in the road, and now and then fines them
        public static bool OffenceCrossRed = true;       // and at the player crossing against the light
        public static bool OffenceHorn = true;           // the horn at people with the right of way earns a warning, then a fine (People/HornReactions)
        public static bool TwoWheelerOffences = true;    // the police look at a bicycle, the game's scooter and a motorbike as at a car (Crime/PoliceAttention)
        public static bool TwoWheelerCrashes = true;     // a crash into a car on two wheels costs damages and can injure the rider (Traffic/CrashConsequences)
        public static int PolicePresence = 5;            // 0 = no police standing or walking about; 10 = somebody nearly always in sight

        /// <summary>The traffic offences the police act on now, one switch each. Read from the fields: nothing is allocated.</summary>
        internal static OffenceSwitches Offences =>
            new OffenceSwitches(OffenceRedLight, OffenceSpeeding, OffencePavement, OffenceWrongWay, OffenceJaywalk, OffenceCrossRed, OffenceDrink);

        public static bool CityLife = true;              // people at work and going about their day on the pavements near the player
        public static int CityDensity = 5;               // 1 = one site now and then, 10 = three sites nearly always (never more than eight people)
        public static bool CityWorkers = true;           // sweepers, road crews, window cleaners, leaflets, the coffee cart
        public static bool CityEveryday = true;          // friends talking, smokers, phone calls, tourists, joggers, a busker's audience
        public static bool CityInteractions = true;      // the player can buy a coffee at the cart
        public static bool Jobs = true;                  // jobs the player can take themselves, from the Gig Line contact on the phone
        public static int JobPay = 100;                  // percent of what the job catalogue pays
        public static bool JobTaxiEasy = false;          // ride-hail passengers who mind braking, bumps and speeding less (TaxiComfortRules.Easier); off, the ride is judged as it always was
        public static bool JobCartSounds = true;         // the drinks cart heard: a customer's voice at the counter, a reminder, the till (VendorJob.Sounds); off, the cart is silent as before
        public static bool GigMusic = false;             // the player's own music files play in gigs in place of the game's sound (GigMusic); off, gigs sound as before
        public static int GigMusicOrder = 0;             // ...0 in order by file name, 1 shuffled by the save's seed
        public static bool Family = true;                // a partner who moves in, engagement and wedding, children, relatives
        public static bool Utilities = true;             // power, water and internet bills and plans, the utilities office and the Utilities app
        public static bool ExchangeHouse = true;         // the Exchange House: the office tower where a bank is chartered and a company listed, and its desk; off, every paper is signed in its app
        public static bool UtilitiesNetSpeed = true;     // ...a connection's speed sets how fast tech firms work and how many orders a shop takes; off, only having one counts
        public static bool UtilitiesLineMarket = true;   // ...three rival providers sell a data centre a line and lay fibre district by district; off, only the carriers' and the company's own
        public static bool FamilyAtHome = true;          // the partner is shown as a character in the home
        public static bool FamilyWedding = true;         // rings, the proposal, planning and holding a wedding
        public static bool FamilyChildren = true;        // deciding to have children, pregnancy and adoption, growing up
        public static bool FamilyRelatives = true;       // Mom and the in-laws react, visit, invite to holiday dinners
        public static bool FamilyFriction = true;        // chores, arguments, separation and divorce (off: the home only ever gets warmer)
        public static bool FamilyWealthMood = true;      // the partner reacts to the player's wealth by how they lean, proud or envious
        public static bool FamilyExpect = true;          // the partner expects a bigger home and more evenings out as the player gets richer
        public static bool FamilyWork = true;            // the partner asks to cut back to half days once the player is well off
        public static int FamilyInterest = 0;            // who the player is interested in (RomanceRules): 0 anyone, 1 women, 2 men
        public static int RomanceYounger = RomanceRules.AgeGap;   // years under their own age that somebody they could fall for may be, 2 to 25 (RomanceRules.Window)
        public static int RomanceOlder = RomanceRules.AgeGap;     // ...and years over it
        public static int RomanceStageDays = SocialRules.StageDaysMost;   // the most days a stage of a relationship takes, 1 to 21 (SocialRules.StagePace); 21 is every wait as it always was
        public static bool FriendsQuiz = true;           // hints from people, and the quiz when they introduce their friends (off: an introduction is as it was)
        public static bool FirstImpressions = true;      // the player's name goes before them: a new person's first trust is a little higher or lower for it
        public static int FamilyYearWeeks = 4;           // in-game weeks per year of a child's age
        public static bool FamilySchoolRide = true;      // the school run can be handed to the private driver or the city bus, child by child (off: the player's own run for every child, as before)
        public static bool FamilyOutings = true;         // days out with the children: golf, fishing, a landmark, the cinema, a treat (off: no menu line, an armed day out is dropped)
        public static bool FamilyMomContact = true;      // Mom gets in touch by herself: texts, calls, visits, introductions (off: she is only ever called), and at most one such contact a day
        public static bool Civic = true;                 // civic life: a city government and a construction programme
        public static bool CivicElections = true;        // elections, the mayor's policies and their effects, the campaign in the street
        public static bool CivicConstruction = true;     // construction sites that progress over days
        public static bool CivicOffice = true;           // the player may stand for the council or for mayor
        public static bool DrivingLicence = true;        // driving needs a licence for the class of vehicle; unlicensed driving is punished when police stop the player
        public static bool StartWithLicence = false;     // a save that owns no vehicle the first time the rule runs is given a car licence anyway
        public static bool DrivingSchool = true;         // the desks at the school buildings, the written test, lessons and the driven test
        public static bool LicencePoints = true;         // booked offences put penalty points on the licence; twelve suspend it
        public static bool Planner = true;               // the Planner app on the phone: everything to do in one agenda
        public static bool PlannerReminders = true;      // ...and its reminders, sent as the game's own notifications
        public static bool Calendar = true;              // the Calendar app
        public static bool Hustles = true;               // the Marketplace app: used goods and cars to flip, and freelance visits
        public static bool PlannerMorning = true;        // ...and one line of the day on waking (off: none)
        public static bool Economy = true;               // the credit rating, the banks' terms by it, loans from the phone and the Finance app
        public static bool EconomyGradeUpNotes = true;   // ...a notification when the rating rises a grade
        public static bool EconomyDayResult = true;      // ...the day's result with the mod's money on the day-end panel and the top bar
        public static bool EconomyGoalRewards = true;    // ...a personal goal reached pays a reward (Economy/Finance/GoalRewardRules)
        public static bool EconomyProducts = true;       // more kinds of credit (off: nothing new is opened or drawn; what is owed stays owed)
        public static bool EconomyShark = true;          // the lender of last resort
        public static bool EconomyConsequences = true;   // what lenders do when payments are missed (off: only the rating is affected)
        public static int EconomyLevel = 1;              // how hard not paying hits: 0 Relaxed, 1 Standard, 2 Realistic, 3 Hardcore
        public static bool StartDebt = false;            // a game begun from now on starts owing a student loan (off: it starts owing nothing, as before)
        public static bool EconomyLoanYear = true;       // a long game year lends no more for the same income than a 60 day one (off: the game's own test, six times as much at 365 days)
        public static int StartDebtDegree = 1;           // ...what the loan paid for: 0 a diploma, 1 a bachelor's degree, 2 a master's degree, 3 a bachelor's degree and an MBA
        public static bool EconomyCity = true;           // the city's economy (off: every figure is the game's own and the model stands still)
        public static bool EconomyRateAhead = true;      // the evening before a rate decision takes effect, one notice of what the market expects
        public static bool EconomyApp = true;            // the Economy app: the city's economy, jobs, districts, markets and books as dashboards, with a daily history and advice
        public static int EconomyAppLook = 0;            // ...its look: 0 dark, 1 light
        public static int EconomyCityLevel = 1;          // how far it swings: 0 Relaxed, 1 Standard, 2 Realistic, 3 Hardcore
        public static bool VenturesInvestors = true;     // investors (off: no new offers or meetings; deals that exist carry on)
        public static bool Markets = true;               // the city's stock market and the Stocks app
        public static bool MarketsMargin = true;         // a margin account may be opened
        public static bool MarketsListing = true;        // the player's own company may come to the market
        public static bool MarketsBots = true;           // trading bots may be hired in the Stocks app
        public static bool MarketsDividendNotes = true;  // a notification when dividends are paid to the player or their bots, one for all that land at once
        public static bool MarketsBondSoFar = true;      // a bond's interest notice adds what it has paid so far (off: the payment alone)
        public static bool MarketsBonds = true;          // bonds and bank deposits may be bought in the Stocks app
        public static bool MarketsLarge = true;          // a large order is worked a slice a step, and a bond purchase may be a share of what the player is worth
        public static bool MarketsReinvest = true;       // the share of each dividend a holding is set to put back is bought into the same company at the next open
        public static bool MarketsDerivatives = true;    // the exchange prices raw materials; futures and options on the Futures tab
        public static bool MarketsBuilders = true;       // the rival builders listed and moved by the construction game's news; a project's materials hedged
        public static bool MarketsExtras = true;         // the stock market's extras: seeded and reverse splits, the founder's split, the index fund, block trades, a bank of the player's listed
        public static int MarketsHolding = 0;            // the most of one company the player may hold: 0 a tenth (the old rule), 1 a quarter, 2 half, 3 all of it (MarketCatalogue.HoldingCapBp)
        public static int VenturesLevel = 1;             // how demanding investors are: 0 Relaxed, 1 Standard, 2 Realistic, 3 Hardcore
        public static bool EconomyCompany = true;        // running a business (off: none of it runs and nothing is charged)
        public static int EconomyCompanyLevel = 1;       // how strict it is: 0 Relaxed, 1 Standard, 2 Realistic, 3 Hardcore
        public static bool EconomyCompanyStaff = true;   // ...the wage market, raises, rivals' offers, strikes, overtime and sick pay
        public static int EconomyCompanyAgreeUpTo = 0;   // ...a request for a raise of this many per cent of the pay or less is agreed by itself each morning; 0 is off
        public static bool EconomyCompanyMatchRivals = false;   // a rival's offer to staff or a professional is matched at once, up to the agree limit, with one notice a day
        public static bool EconomyCompanyCover = true;   // ...business insurance: policies, premiums and claims
        public static bool EconomyCompanyMarketing = true;   // ...campaigns and their reports
        public static bool EconomyCompanyTax = true;     // ...the quarterly return and the accountant
        public static bool EconomyCompanyHide = true;    // ...cash sales kept off the books (off: every share is nothing and none can be set)
        public static bool EconomyCompanyLicences = true;    // ...licences and permits
        public static bool EconomyRota = true;           // the staff rota planner (off: the tab says so and nothing is worked out)
        public static bool StaffAvailability = false;    // part-timers keep set hours: a student, a parent (a shift outside them costs mood; off: as before)
        public static bool EconomyManagers = true;       // managers deciding inside the player's limits (CompanyDirector.Managers)
        public static bool EconomyHierarchy = true;      // the company's policy and escalations over the managers (off: each by their own limits, nothing escalated)
        public static bool Estate = true;                // property (off: every value and rent is the game's own)
        public static bool EstateHotel = true;           // owning a hotel of the city's as a business
        public static int EstateRent = 100;              // rental income: percent of the market's rent of a unit the player lets himself, and so of what is asked, offered and renewed at (50 to 300)
        public static bool EstateHire = true;            // car hire (off: no car goes out, and one that is out is called back)
        // single flats and studios of residential buildings to buy as a home (off: none is listed, bought, let or billed; one held stays the player's home at its last value)
        public static bool EstateFlats = true;
        public static bool EstateDuties = true;          // a landlord's duties: satisfaction, repair calls, inspections, managers (off: letting as before)
        public static bool TechPeople = true;            // professionals (off: the game's own staff alone; files are kept)
        public static bool TechJobs = true;              // the jobs board and the labour market (off: the game's own hiring alone)
        public static bool TechSearchRush = true;        // ...a search firm's search can be rushed for a share of its fee for each day saved (off: it takes its days)
        // a tech firm's named manager acts (balances roles to targets, re-hires, agrees routine raises, flags burnout; off: no manager acts, the posts are kept)
        public static bool TechManager = true;
        public static bool TechSeatHires = true;         // a hire at a tech firm given a free desk and a week of shifts (off: the player gives every hire their shifts)
        public static bool TechSector = true;            // the tech sector (off: those businesses earn nothing of their own; their files are kept)
        public static bool TechOfferNotes = true;        // ...a notification for each client's contract offer and each council tender
        public static bool TechDealKinds = true;         // ...clients that are city departments, individuals and companies, beside the old ones (off: the old ones only)
        public static bool TechInfraOffer = true;        // ...asked whether a warehouse just taken is to be a data centre
        public static bool TechSiteRooms = true;         // a data centre's server room furnished while the player is inside
        public static bool TechSiteHq = true;            // the city's tech companies each given an empty office building as their headquarters
        public static bool TechSiteCloud = true;         // the player's data centres signed with the cloud's name, a booth and a barrier, "Your cloud" on the map
        public static bool TechSiteOffices = true;       // a few tech fittings in an office a tech firm of the player's runs in, where there is room
        public static bool TechStartups = true;          // startups and venture capital (off: no startup is founded or pitches; holdings are kept)
        // support companies: a firm that answers customers for the player's other firms and for outside clients (off: nothing is handed over, offered or changed; the saved lines stay inert)
        public static bool TechSupport = true;
        public static bool TechDeploy = true;            // products at work for clients (off: nothing is offered, shown or changed; deals kept in the save stay inert)
        public static bool TechResearch = true;          // tech research: the firms' labs and the rivals' (off: nothing is earned, spent or applied and the clocks stand still)
        public static bool EconomyOnline = true;         // online shops (off: no orders come, nothing is charged or paid)
        public static bool EconomyOnlineWaitNotes = true; // ...a notification after three opening hours of orders nobody is on shift to pick
        public static bool EconomyDealer = true;         // the car dealership (off: its dealerships do not trade; their cars stay on the lots)
        public static bool EconomyDealerFloor = true;    // visitors on the Car Showroom's floor
        public static bool EconomyDealerSupply = true;   // a supplier for each kind of car at the Car Showroom (off: every new car from the wholesaler, as before)
        public static bool EconomyDealerOtherCars = true;   // the Car Showroom deals in cars other mods brought, when their materials match the game's (off: only the game's and this mod's own)
        public static bool ParkingSpaces = true;         // a parking space bought or rented in a building's car park (off: every car there pays by the hour, as before)
        public static bool EconomyCleaning = true;       // the cleaning service (off: no round, no contracts, nothing cleaned or charged by it)
        public static bool OfficeConversion = true;      // some empty shops in the districts with offices are offices to rent while the mod runs
        public static bool EconomySale = true;           // selling a business (off: nothing is offered, paid or charged by it)
        public static bool PricePageLive = true;         // the game's own pricing page keeps the lowest market price and its yellow mark current while it is open (off: the game's page as it is)
        public static bool EconomyBank = true;           // the player's own bank (off: it stands still, nothing is run, booked or charged)
        public static bool EconomyBranch = true;         // bank branches of the player's own bank (off: branches do nothing)
        public static int EconomyBankRisk = 0;           // how hard the player's bank is held to the economy: 0 off (as before), 1 standard, 2 hard
        public static bool EndScale = true;              // the end game at scale (off: every figure as before)
        public static bool LivingPopulation = true;      // the living economy overhaul's master switch, on in the beta (off: the game and the mod exactly as before it)
        public static bool UiInterface = false;          // the RLO interface: the overhaul's screens and the apps it redraws, in its own look (off, as shipped since 1.0.3: the game's own screens)
        public static int UiNeedsSize = 0;               // the RLO interface's needs bars: 0 as the bar always drew them, 1 to 4 larger, with their words and figures (Ui/UiDraw.HudNeeds)
        public static int UiNeedsPlace = 0;              // ...0 in the bar, 1 in a row of their own along the top of the screen
        public static int UiMotion = 0;                  // the RLO interface's motion: 0 full, 1 calm (slower, half the distance), 2 off
        public static bool LivingDesks = true;           // ...hands-on management sessions at a firm's own office desk, and managers who take them (Desks)
        public static int TechGamePace = 1;              // ...how fast its games are built: 0 as before, 1 brisk (the default), 2 fast (Tech/Studio/StudioPace)
        public static int TechProfitAi = 100;            // ...what AI labs' products earn: per cent of the rules' figure, 50 to 400 (100: exactly as the rules give it; Tech/Firms/TechProfitRules)
        public static int TechProfitOther = 100;         // ...and what the other tech companies' earn, the rivals' too
        public static bool LivingStudio = true;          // ...the game studio rebuilt: genres, platforms, production at the desk, hype, reviews, sales from a real audience (Studio)
        public static bool LivingFlare = true;           // ...Flare in the city: residents follow, hear and go where they heard good things; reviews from real customers, ads (Social/Flare/City)
        public static bool LivingSchemes = true;         // ...schemes that pay until they are found out: invented claims and expenses, dressed books, a sham club, washed cash, bought favour (Schemes)
        public static bool LivingFirms = true;           // ...the other tech firms rebuilt: shared markets from the city, rivals by the same rules, a desk session for each kind (Sector)
        public static bool TechPartners = true;          // ...partnerships: a partner on a product at the firm's desk, its work points and its share of the takings (off: none runs, deals stand still)
        public static bool LivingTrips = true;           // ...logistics routes run as delivery trips: departure times, vehicles and drivers, drive time, fuel (Economy/Logistics)
        public static bool LivingRivalsSeen = true;      // ...rivals seen around the city: at the places their week has them, their cars, the sightings (RivalsSeen)
        public static bool LivingSpoilage = true;        // ...food spoils: shelf life by kind, longer in a fridge or freezer, oldest sold first (Economy/Logistics)
        public static bool LivingSpoilageGive = false;   // ...food that would be thrown out tomorrow is given to charity this evening (Economy/Logistics, FoodGiftRules); off by default
        public static bool LivingColdRooms = true;       // ...a warehouse's or factory's floor as a cold room, counted with its fridges and freezers, and the stock page's planner (ColdRoomRules)
        public static bool LivingColdFridges = true;     // ...an industrial fridge or freezer keeps four times as much at a warehouse or a factory as at a shop (ColdRoomRules.FridgeFactor)
        public static bool LivingDeliveryDays = true;    // ...the days of the week orders from the importers and wholesalers are delivered, and the days a route departs (DeliveryDayRules)
        public static int LivingSpoilagePace = 100;      // per cent of the usual shelf life, 25 to 400; 100 in a Going Public session (SpoilRules)
        public static bool LivingParties = true;         // ...parties with friends and company events for a business's staff, the rivals' too (Parties)
        public static bool WealthParty = true;           // ...people paid to come to a party, a hired crowd and a VIP table, and the lavish party that buys a contact's favour (Parties, Wealth)
        public static bool LivingSuppliers = true;       // ...a choice of wholesalers, fixed price contracts under take or pay, late or short deliveries, the rivals by the same rules (Suppliers)
        public static bool EconomyBrands = true;         // brands and franchises (off: none of it runs, nothing is paid and footfall is without it)
        public static bool EconomyHolding = true;        // the holding company: the group, its pool and its head office (off: none of it runs, nothing is charged and no hook changes a number)
        public static bool EconomyHoldingBoards = true;  // the boards' talks: two companies merge where a tech firm has outside owners (off: such a merger is refused, as it was)
        public static bool EconomyBanks = true;          // the Banks app
        public static bool EconomyPocket = false;        // cash on you: part of the account is carried, street stalls take only that, thieves take only that (off: the game as it is)
        public static bool Minimap = true;               // the minimap on the HUD while out in the city
        public static bool Gps = true;                   // a route along the roads to the game's destination, with the next turn
        public static bool MinimapRotate = true;         // the minimap turns with the player (off: north is up)
        public static bool NavOtherRoute = false;        // with the mod Voogle Route switched on
        public static int MinimapSize = 80;              // per cent of the width of the game's left column
        public static int MinimapZoom = 100;             // per cent: more is closer
        public static bool MinimapBase = true;           // buildings and water on the minimap, under the roads (off: roads only, as before)
        public static bool Minimap25 = true;             // the minimap as the same blocks, tilted (off: the flat picture of buildings and water)
        public static bool RoadsideChecks = true;        // now and then a patrol car pulls the player over only to see the licence
        public static bool HeavyLicence = true;          // the heaviest trucks need a heavy goods licence, and it opens heavy loads (off: the commercial licence covers them, as before)
        public static bool ShowTestTools = false;        // the test buttons are on the options page
        public static bool DevDiagnostics = false;       // the diagnostic keys work and Info lines go to the log

        /// <summary>Raised after the options were read again (a preset, an import, a reset): anything that caches a value looks again.</summary>
        public static event System.Action Changed;

        /// <summary>The id the options are kept under once they were read (the mod's own, never the copy's); null before.</summary>
        public static string ModId => _modId;

        /// <summary>The shelf life the rules use: the option, or the usual in a Going Public session so that every machine spoils the same.</summary>
        public static int SpoilPaceNow() => GoingPublic.InSession ? global::RealLifeOverhaul.Economy.SpoilRules.PaceUsual : global::RealLifeOverhaul.Economy.SpoilRules.ClampPace(LivingSpoilagePace);

        /// <summary>The PlayerPrefs key of one of the mod's options, in the game's own format, under the mod's own id.</summary>
        public static string PrefsKey(string id) => _modId == null ? null : Key(_modId, id);

        /// <summary>Reads every option again from PlayerPrefs and tells whoever listens. Never called per frame.</summary>
        public static void Reload()
        {
            if (_modId != null)
            {
                Load(_modId);
                Changed?.Invoke();
            }
        }
        public static bool Garage = true;                // the custom shop at repair bays, and everything it puts on a car
        public static bool GarageCosmetics = true;       // paint, finish, lamp tint, underglow and fitted parts are shown on the player's cars
        public static bool GarageTuning = true;          // performance parts take effect
        public static bool GarageUnderglow = true;       // underglow kits light up after dark
        public static bool GaragePolice = true;          // a straight-through exhaust or riding without a helmet can be fined
        public static bool GarageSounds = true;          // recorded engine, exhaust, turbo and tyre sounds on the car the player drives
        public static bool GarageScooterHold = true;     // a scooter rented from the game's stands is kept while the player is indoors until midnight, then taken back
        public static bool GarageModCars = true;         // dealers' stands sell the cars made for the mod; a car owned stays whatever this says
        public static bool GarageOrderWork = true;       // custom shop work ordered with a car at the game's dealership, paid and fitted as the car is handed over (needs the Garage)
        public static bool GarageRoofCargo = true;       // roof boxes fitted in the custom shop add four stacks of cargo room to the car (off: none offered, a fitted one adds nothing)
        public static bool GarageResale = true;          // a car sold with custom shop work on it fetches the work's worth on top of the game's price
        public static bool TwoWheelers = true;           // bicycles and motorbikes: docks, racks, stands, and the ones already out
        public static bool HomeLife = true;              // home life and health as a whole
        public static bool HomeNeeds = true;             // hygiene, stress and how tidy the flat is
        public static bool HomeRoutines = true;          // cooking, coffee, tidying up and floor exercises as activities
        public static bool HomeSleep = true;             // sleep quality, sleep debt, the morning's mood
        public static bool HomeIllness = true;           // colds, flu, food poisoning, back pain, burnout; the doctor at the hospital
        public static bool HomeFitness = true;           // fitness from exercise, diet from what is eaten
        public static bool HomeBody = true;              // the body slowly changes with exercise and food (on waking)
        public static bool HomeJog = true;               // going for a run out of doors
        public static bool HomeWorkBreaks = true;        // a coffee or a glass of water at the machines of a business of your own or where you work, with a wait between
        public static bool HomeMorning = true;           // the morning summary
        public static bool HomeMorningNews = true;       // ...with the city's news held while the player slept in it, one notification or few
        public static bool HomeStrip = true;             // the small needs strip on screen
        public static bool HomeDiet = true;              // what is eaten (and drunk) moves fitness a little, a day at a time
        public static bool HomeEasy = false;             // needs wear down half as fast, illness is half as likely
        public static bool LawPrecincts = true;          // a police precinct in each district
        public static bool LawCustody = true;            // an arrest ends in a cell at the nearest precinct (off: the old time skip where caught)
        public static bool LawArrests = true;            // arrested for a death even when stopped, and for 911 calls about nothing; wanted after an escape
        public static bool LawReputation = true;         // the record and reputation have effects: scrutiny, thanks from passers-by
        public static bool LawStationFurniture = true;   // ...furnished with the game's own furniture and the walls and floors of its office design for the unit
        public static bool LawStation = true;            // a precinct can be walked into (off: the front desk answers at its door)
        public static bool LawMapMarkers = true;         // police stations on the city map and its filter list, and their markers in the street
        public static bool Buses = true;                 // bus stops near the player, buses that call at them, riding one
        public static bool TransitPeople = true;         // people waiting at a stop, getting on and off
        public static bool SubwayJourney = true;         // the game's own subway ride takes the time of a journey
        public static bool TaxiCall = true;              // the City Cabs contact: a taxi called from the phone comes to the player's street
        public static bool CarOwnership = true;          // distance, servicing, wear, breakdowns, insurance, registration, the fuel gauge
        public static bool CarEasy = false;              // easy car ownership: no fuel use, no breakdowns, no wear
        public static bool Leisure = true;               // everything under Scripts/Leisure
        public static bool LeisureChess = true;          // a chess player sets up on the pavement by day; the player can sit down to a game
        public static bool LeisureFishing = true;        // a line in the water at the waterfront
        public static bool LeisureHoops = true;          // ten free throws at the hoop of any court of the city
        public static bool LeisureNightOut = true;       // the dance floor and the bar of a nightclub; drink makes the car wander
        public static bool LeisureSights = true;         // landmarks to take in and tick off
        public static bool LeisureCinema = true;         // cinemas and theatres name what is on, and a show watched is remembered
        public static bool ClothesShops = true;          // the rack in clothing stores and the wardrobe at home
        public static bool ClothesMustBeBought = true;   // what the options page shows; the rule itself is kept per save
        public static bool NightLife = true;             // people outside nightclubs, cinemas and theatres in the evening
        public static bool AmbientSound = true;          // birds, crickets, a far hum of traffic, a murmur where people are
        public static int AmbientBirds = 60;             // percent
        public static int AmbientNight = 60;
        public static int AmbientCity = 60;
        public static int AmbientCrowd = 60;
        public static bool RadioHud = true;              // the station and song named on screen when the car radio changes
        public static bool PhotoMode = true;
        public static bool CityFires = true;             // car, bin and shopfront fires with a fire engine and crew
        public static int FireFrequency = 2;             // 1 = rare, 10 = one every few minutes
        public static bool WeatherMatters = true;        // wet roads, mist, storms, heat and cold change grip, traffic, accidents, crime and energy
        public static int WeatherFrequency = 5;          // how often a summer day is a heat wave and a winter day a cold snap: 1 = hardly ever, 10 = nearly half of them
        public static bool Seasons = true;               // what customers buy follows the season, and some winter days it snows (traffic and walkers slower on snow with the weather on)
        public static bool SnowLook = true;              // ...the snow is seen: flakes falling and the ground white (off: felt and forecast only, for slower machines)
        public static bool SeasonTrees = true;           // ...the trees' leaves turn with the year: fresh in spring, amber, red and brown in autumn, dull in winter
        public static bool SeasonSky = true;             // ...a greyer sky and softer light on snow days, a warmer sun in summer
        public static bool SeasonRain = true;            // ...the seasons' own rain: spring showers, autumn rain, summer thunderstorms with lightning
        public static bool SeasonLeaves = true;          // ...leaves falling round the player in autumn
        public static bool SeasonBar = true;             // ...the season and its day under the date on the top bar
        public static int SeasonBarSize = 0;             // ...its size: 0 Normal (as it always was), 1 Large, 2 Largest (SeasonRules.BarScale)
        public static bool SeasonCoats = false;          // ...people in the street dressed warmer in autumn and winter, from the game's own clothes (off by default)
        public static bool ChristmasStreet = true;       // the game's Christmas street decorations (its ChristmasStreetDecorations scene) stay; off keeps them out, no restart
        public static bool SeasonBesideAlcware = false;  // ...these seasons kept on with Alcware - Seasons switched on too (off: they stand down for it)
        public static bool StreetEvents = true;          // markets, parades, protests, fun runs, film shoots, fireworks
        public static int StreetEventFrequency = 4;      // 1 = one day in twelve has one, 10 = four in five (the Saturday market and the fireworks nights are fixed)
        public static bool StreetProtestNotes = true;    // the notifications of a protest
        public static bool Social = true;                // the people in the player's life
        public static bool SocialMeetings = true;        // new people walk up to the player (after the gym, a shift, a coffee, a good turn)
        public static bool SocialRelationships = true;   // relationships wear down with neglect and can be damaged; off: nothing is ever lost
        public static bool SocialOutings = true;         // plans can be made and kept
        public static bool SocialContact = true;         // they get in touch themselves: invitations, favours, news, a visit at the shop
        public static bool SocialTexts = true;           // text messages from people (off: only what must be said is shown, as a notification)
        public static int SocialTextsMax = 3;            // texts a day from everybody together, 1 to 6
        public static bool SocialComposer = true;        // with an RLO Texts pack, a call's chat is answered in the player's own typed words
        public static bool SocialPassions = true;        // everybody has a hidden passion that tilts how they react, found out by playing (Social/SocialPassionRules); off: only their two traits count
        public static bool SocialMoments = true;         // about one outing in three has a small moment the player reacts to (Social/SocialMomentRules); off: outings run straight through
        public static bool SocialNetworking = true;      // some people met hold a position and, as they grow closer, do the player a favour each
        public static bool LoveSeeing = true;            // the player may ask somebody out while with somebody: a second, secret relationship that can be found out (Social/Love)
        public static bool LoveHookups = true;           // an evening can end at theirs or the player's: a night, and what comes of it (Social/Love)
        public static bool LoveSurprise = true;          // a night can bring a child: its news, and the choice of how to be a parent (Social/Love; needs Family's children)
        public static bool StreetTalk = true;            // talk to anybody in the street: the game's panel over a passer-by offers Talk
        public static int StreetBrush = 1;               // how often people in the street have no time: 0 rarely, 1 sometimes, 2 often (StreetRules.BrushFactor)
        public static bool SocialMedia = true;           // Flare, the city's social media app
        public static bool SocialMediaNotices = true;    // Flare's few notifications (off: none at all; the app's badge still counts)
        public static int FlareBusy = 1;                 // how busy the city's feed is: 0 quiet, 1 normal, 2 busy
        public static bool FlareCityOffice = true;       // the City Office acts on reports (works, patrols, cleaning, inspections)
        public static bool FlareSharePosts = true;       // in a Going Public session the player's posts go to the session's shared feed
        public static bool FlareSharePictures = true;    // ...and their pictures, as small copies
        public static int FlareFilter = 0;               // what other players type: 0 standard (Steam's filter, else the mod's list), 1 strict (both, and addresses starred)
        public static int FlareTheme = 0;                // Flare's look: 0 follows the phone (dark from 19:00 to 07:00), 1 light, 2 dark
        public static bool FlarePictures = true;         // every account shows its picture (off: the initials)
        public static bool FlareManagerReplies = true;   // a manager given the duty answers the waiting reviews of their business (Company managers, FlareBatchRules)
        public static int FlareCityPhotos = 2;           // the city's posts with a photo: 0 none, 1 a few, 2 some (about half of the posts that could show one), 3 many
        public static bool Standing = true;              // Standing: the city knows the player's wealth, name and reputation, and reacts
        public static bool StandingStreet = true;        // ...people in the street and customers in the player's shops know them
        public static bool StandingPress = true;         // ...reporters, the night show, magazines and the papers' pieces about the player
        public static bool Rivals = true;                // rival tycoons (off: they stand still and do nothing; the save keeps them)
        public static int RivalsStrength = 1;            // how hard they push: 0 Gentle, 1 Normal, 2 Hard, 3 Ruthless
        public static int RivalsFirst = 0;               // the worth the first rival comes forward at, a step of RivalCatalogue.FirstFromSteps: 0 is 5 million, as before, up to 4, 50 million
        public static bool RivalsBoard = true;           // a big enough stake in a tycoon's holding, held a week, is a seat on their board: they start no move against you
        public static int RivalsHoldings = 1;            // rivals' buildings by their place in the ranking: 0 as the game deals them, 1 new games (the default), 2 every game, gently
        public static bool StandingCorruption = true;    // ...officials who offer to speed things up for a bribe, and what comes of it
        public static bool StandingRequestNotes = true;  // ...a notification when the city asks something of the player
        public static bool SocialNewspaper = true;       // the City Ledger: a morning newspaper, delivered to subscribers' homes and sold at kiosks
        public static bool LedgerKiosks = true;          // newspaper kiosks near the player's home sell the paper (off: subscribers only)
        public static bool LedgerOnline = true;          // Newsstand
        public static bool LedgerOnlineNotes = true;     // a notification each morning the online editions are in
        public static bool LedgerStories = true;         // the paper's stories of a rival taken over, a company's stock milestones, the city's most valuable and a sector's leader
        public static bool Hotels = true;                // eight places to stay: reception at the door, the room as a panel
        public static bool Holidays = true;              // trips bought at the game's travel agencies; burnout after weeks without a break
        public static bool TravelExtras = true;          // suitcase, travel insurance, a companion, the family, trade fair invitations
        public static bool HolidayRest = false;          // a holiday fills every need, each day and on the way home (off: three meals a day, as before)
        public static bool HolidayFlights = true;        // a holiday is booked for a day and an hour and begins at the airport or the harbour (off: set off from wherever you stand, as before)
        public static bool Careers = true;               // employers behind the help-wanted boards: rota, reviews, ranks
        public static bool SideJobs = true;              // taxi and delivery shifts in the player's own vehicle, signed on for at the cab office's and the depot's desks (off: no desk stands)
        public static bool CareersStudy = true;          // the city's courses (off: the game's own courses alone; records are kept)
        public static bool CareersDegrees = true;        // the university (off: those courses are not offered; results are kept)
        public static bool CareersJobs = true;           // professional jobs (off: no vacancies; a job held is kept)
        public static bool CareersLife = true;           // working life in a profession (off: a job is its days and pay alone)
        public static bool CareersFamily = true;         // the family's children at university, tutoring from home, and the player's own training academy as a business type
        public static bool CareersClassStart = true;     // "your class starts now" at a class's hour while the player is not inside the place that holds it, once a class
        public static bool CareersSkillFade = true;      // a skill left unused for weeks fades a little each day (off: nothing fades, and fading starts again from the day it is switched on)
        public static bool CareersRejectReason = true;   // an employer's no says how many points of score the application was short, or that it was close
        public static bool CareersAgencyNote = true;     // a notification on the last day of a registration with the recruitment office
        public static bool CareersFitness = true;        // the physical jobs (the police first) ask for a fitness, and a worker far below it is warned (off: applications are judged as before)
        public static bool CareersOwn = true;            // working for oneself (off: no contracts come; a practice is kept)
        public static bool CareersOwnOfferNotes = true;  // ...a notification for each contract a client offers
        public static bool CareersOwnDesk = true;        // ...a contract's work started at a free desk of an office business of the player's, not from the Career app (off: the app starts it)
        public static bool CareersOwnHours = true;       // ...the hours of a contract's stint picked on the work panel's slider (off: three hours each)
        public static bool CareersLadder = true;         // the management ladder at a city company's stores (off: a job there is the profession's ranks alone; the record is kept)
        public static bool Business = true;              // rival moves, inspections, staff and supplier trouble, opportunities for the player's businesses
        public static int BusinessFrequency = 4;         // 1 = something every couple of weeks, 10 = most days (never more than two open at once)
        public static bool BusinessEasy = false;         // "easy business": only the opportunities are left
        public static bool BusinessRivals = true;
        public static bool BusinessRacket = true;
        public static bool BusinessInspections = true;
        public static bool BusinessStaff = true;
        public static bool BusinessSuppliers = true;
        public static bool BusinessCustomers = true;
        public static bool BusinessAudit = true;
        public static bool BusinessOpportunities = true;
        public static bool Interiors = true;                // how a business looks counts (off: none of the parts below, and the tab is gone)
        public static int InteriorsStandardStrength = 100;  // per cent, 0 off to 200 double: each district's standard (6% at most at 100)
        public static int InteriorsDecorStrength = 100;     // per cent, 0 off to 200 double: the customers decor brings (10% at a score of 100)
        public static int InteriorsPricesStrength = 100;    // per cent, 0 off to 200 double: the price a nicer place may charge (3% at most at 100)
        public static int InteriorsWearStrength = 100;      // per cent, 0 off to 200 double: how fast finishes wear and get dirty
        public static bool InteriorsBasket = true;          // over the standard each customer takes more of the shop's stock (off with Meaningful Interiors)
        public static bool InteriorsStanding = true;        // a well kept place lifts its brand's standards and Standing's customers, and makes the news; a shabby one the other way
        public static bool Designs = true;                  // the interior installation firms offer the mod's business types ready-made designs
        public static bool Loyalty = true;                  // loyalty cards for the player's shops (off: no scheme runs, none costs or brings anything, and the tab is gone)
        public static bool Goods = true;                    // the gym goods and the new flowers are sold in the game's shops, wholesale stores and importers (the items stay either way)
        public static bool NewShops = true;                 // the ice cream parlour, tea bar and tobacconist are offered when a business is started
        public static bool InteriorsStaff = true;           // plants, good light and a rest corner lift staff; a good office helps hiring and a firm's bids
        public static bool Permadeath = false;           // what the options page shows; the switch itself is kept per save, off unless switched on
        public static bool NewGroundTestRoad = false;    // a copy of a short stretch of road added to the traffic at each load, for the developer's test
        public static bool Uptown = true;                // the district north of Manhattan laid at each load; read only then
        public static bool UptownSubway = true;          // three subway stations in Uptown and Cedar Heights among the game's own; acts at once
        public static bool Landmarks = true;             // Uptown's three landmarks: announced, tendered, built, opened, and what they do for the district
        public static bool Schools = true;               // Birchwood School on Uptown's west square and the city's schools: its buildings at the next load, its market at once
        public static bool SchoolSport = true;           // the schools' sport: a league in soccer and basketball, funding, sports scholarships; off, the sport's terms count for nothing
        public static bool PrivateUniversity = true;     // an academy chartered as a university: students, fees, results days, Standing; needs Studying, family, Living, Desk sessions
        public static bool UptownHeights = true;         // each block of Uptown and Cedar Heights keeps to its height zone: the look pick at the next load, the building limits at once
        public static bool UptownAmenities = true;       // parks, courts and playgrounds on the district's empty land: laid at the next load, giving way as land is claimed

        private static string _modId;

        /// <summary>Sets "Match rivals' offers automatically" from the Open Roles page and saves it, so the options screen stays in step.</summary>
        public static void SetMatchRivals(bool on)
        {
            EconomyCompanyMatchRivals = on;
            if (_modId != null)
            {
                UnityEngine.PlayerPrefs.SetInt(Key(_modId, EconomyCompanyMatchRivalsId), on ? 1 : 0);
                UnityEngine.PlayerPrefs.Save();
            }
        }

        /// <summary>Flips the third-person camera on or off and saves it, so the options screen stays in step.</summary>
        public static void ToggleCamera()
        {
            CameraEnabled = !CameraEnabled;
            if (_modId != null)
            {
                UnityEngine.PlayerPrefs.SetInt(Key(_modId, CameraEnabledId), CameraEnabled ? 1 : 0);
            }
        }

        /// <summary>
        /// Once at game start. The game names each copy of the mod differently (<paramref name="running"/>: the Workshop item's
        /// number, or a ModsLocal folder's path), so the options are kept under the mod's own id instead, and what an older
        /// version kept under a copy's id is brought over first (Core/OptionKeys).
        /// </summary>
        public static void Start(string running)
        {
            OptionKeys.Bring(running);
            Load(OptionKeysRules.FixedId);
        }

        // modId is always OptionKeysRules.FixedId: from Start, and from Reload as _modId.
        private static void Load(string modId)
        {
            Meta.SettingsTable.CaptureDefaults();   // the shipped values, before the first saved one replaces them
            bool starting = _modId == null;   // the first read in this run of the game: no save is loaded yet
            _modId = modId;
            if (starting)
            {
                // The game starts in the main menu, where the switch is no save's: off.
                UnityEngine.PlayerPrefs.SetInt(Key(modId, PermadeathId), 0);
            }
            Permadeath = Bool(modId, PermadeathId, false);
            CameraEnabled = Bool(modId, CameraEnabledId, CameraEnabled);
            CameraIndoors = Bool(modId, CameraIndoorsId, CameraIndoors);
            CameraPitch = Int(modId, CameraPitchId, CameraPitch);
            CameraDistance = Int(modId, CameraDistanceId, CameraDistance);
            CameraFollow = Int(modId, CameraFollowId, CameraFollow);
            MapPlacesShown = Bool(modId, MapPlacesShownId, MapPlacesShown);
            SpecialNames = Bool(modId, SpecialNamesId, SpecialNames);
            RealNames = Bool(modId, RealNamesId, RealNames);
            DistrictView = Bool(modId, DistrictViewId, DistrictView);
            CityFaults = Bool(modId, CityFaultsId, CityFaults);
            CityFaultsCount = Int(modId, CityFaultsCountId, CityFaultsCount);
            CityFaultsFalseCost = Bool(modId, CityFaultsFalseCostId, CityFaultsFalseCost);
            Texts = Bool(modId, TextsId, Texts);
            TextsDevice = Int(modId, TextsDeviceId, TextsDevice);
            TextsThreads = Int(modId, TextsThreadsId, TextsThreads);
            TextsReplies = Bool(modId, TextsRepliesId, TextsReplies);
            TextsPosts = Bool(modId, TextsPostsId, TextsPosts);
            TextsPeople = Bool(modId, TextsPeopleId, TextsPeople);
            TextsOfficial = Bool(modId, TextsOfficialId, TextsOfficial);
            TextsRivals = Bool(modId, TextsRivalsId, TextsRivals);
            TextsLedger = Bool(modId, TextsLedgerId, TextsLedger);
            TextsService = Int(modId, TextsServiceId, TextsService);
            TextsCity = Bool(modId, TextsCityId, TextsCity);
            PhoneCamera = Bool(modId, PhoneCameraId, PhoneCamera);
            PhoneCameraGrid = Bool(modId, PhoneCameraGridId, PhoneCameraGrid);
            MouseLook = Bool(modId, MouseLookId, MouseLook);
            MouseSensitivity = Int(modId, MouseSensitivityId, MouseSensitivity);
            EnterWithKey = Bool(modId, EnterWithKeyId, EnterWithKey);
            Pets = Bool(modId, PetsId, Pets);
            PetsAgeless = Bool(modId, PetsAgelessId, PetsAgeless);
            PetsCity = Bool(modId, PetsCityId, PetsCity);
            WalkToggle = Bool(modId, WalkToggleId, WalkToggle);
            MealsSeated = Bool(modId, MealsSeatedId, MealsSeated);
            MealsCooked = Bool(modId, MealsCookedId, MealsCooked);
            MealsDance = Bool(modId, MealsDanceId, MealsDance);
            NewBuildings = Bool(modId, NewBuildingsId, NewBuildings);
            Trades = Bool(modId, TradesId, Trades);
            TradesOffice = Bool(modId, TradesOfficeId, TradesOffice);
            Construction = Bool(modId, ConstructionId, Construction);
            ConstructionDevelopers = Bool(modId, ConstructionDevelopersId, ConstructionDevelopers);
            ConstructionLandTax = Bool(modId, ConstructionLandTaxId, ConstructionLandTax);
            ConstructionRisks = Bool(modId, ConstructionRisksId, ConstructionRisks);
            ConstructionShowFlats = Bool(modId, ConstructionShowFlatsId, ConstructionShowFlats);
            ConstructionRenovations = Bool(modId, ConstructionRenovationsId, ConstructionRenovations);
            ConstructionCity = Bool(modId, ConstructionCityId, ConstructionCity);
            ConstructionRedevelop = Bool(modId, ConstructionRedevelopId, ConstructionRedevelop);
            ConstructionCityRedevelop = System.Math.Max(0, System.Math.Min(3, Int(modId, ConstructionCityRedevelopId, ConstructionCityRedevelop)));
            ConstructionAbsorb = Bool(modId, ConstructionAbsorbId, ConstructionAbsorb);
            ConstructionTrack = Bool(modId, ConstructionTrackId, ConstructionTrack);
            ConstructionBuildMode = Bool(modId, ConstructionBuildModeId, ConstructionBuildMode);
            ConstructionGrowth = Bool(modId, ConstructionGrowthId, ConstructionGrowth);
            ConstructionParking = Bool(modId, ConstructionParkingId, ConstructionParking);
            MealsTakeout = Bool(modId, MealsTakeoutId, MealsTakeout);
            HouseholdStaff = Bool(modId, HouseholdStaffId, HouseholdStaff);
            Giving = Bool(modId, GivingId, Giving);
            Wealth = Bool(modId, WealthId, Wealth);
            WealthGiveaway = Bool(modId, WealthGiveawayId, WealthGiveaway);
            Insurance = Bool(modId, InsuranceId, Insurance);
            Health = Bool(modId, HealthId, Health);
            Dynasty = Bool(modId, DynastyId, Dynasty);
            CameraFov = Int(modId, CameraFovId, CameraFov);
            CameraHeight = Int(modId, CameraHeightId, CameraHeight);
            CarCamera = Bool(modId, CarCameraId, CarCamera);
            CarCameraDistance = Int(modId, CarCameraDistanceId, CarCameraDistance);
            LifeEvents = Bool(modId, LifeEventsId, LifeEvents);
            EventFrequency = Int(modId, EventFrequencyId, EventFrequency);
            CrashConsequences = Bool(modId, CrashConsequencesId, CrashConsequences);
            TrafficAccidents = Bool(modId, TrafficAccidentsId, TrafficAccidents);
            AccidentNotices = Bool(modId, AccidentNoticesId, AccidentNotices);
            AccidentMarker = Bool(modId, AccidentMarkerId, AccidentMarker);
            TowTrucks = Bool(modId, TowTrucksId, TowTrucks);
            AccidentFrequency = Int(modId, AccidentFrequencyId, AccidentFrequency);
            Siren = Bool(modId, SirenId, Siren);
            Police = Bool(modId, PoliceId, Police);
            PolicePursuit = Bool(modId, PolicePursuitId, PolicePursuit);
            PoliceCaps = Bool(modId, PoliceCapsId, PoliceCaps);
            People = Bool(modId, PeopleId, People);
            MovePatrol(modId);   // before the slider is read: the older patrol switch's off is the slider's 0
            PatrolFrequency = Int(modId, PatrolFrequencyId, PatrolFrequency);
            StreetCrime = Bool(modId, StreetCrimeId, StreetCrime);
            CrimeFrequency = Int(modId, CrimeFrequencyId, CrimeFrequency);
            Ragdolls = Bool(modId, RagdollsId, Ragdolls);
            PlayerKnockdown = Bool(modId, PlayerKnockdownId, PlayerKnockdown);
            PedestrianIncidents = Bool(modId, PedestrianIncidentsId, PedestrianIncidents);
            HornReactions = Bool(modId, HornReactionsId, HornReactions);
            NaturalAccidents = Bool(modId, NaturalAccidentsId, NaturalAccidents);
            SolidStreets = Bool(modId, SolidStreetsId, SolidStreets);
            CityDrivers = Bool(modId, CityDriversId, CityDrivers);
            CrossingSignals = Bool(modId, CrossingSignalsId, CrossingSignals);
            PhoneContacts = Bool(modId, PhoneContactsId, PhoneContacts);
            PhoneContactGroups = Bool(modId, PhoneContactGroupsId, PhoneContactGroups);
            PhoneSkin = Bool(modId, PhoneSkinId, PhoneSkin);
            PhoneFolders = Bool(modId, PhoneFoldersId, PhoneFolders);
            FirstDaysHints = Bool(modId, FirstDaysHintsId, FirstDaysHints);
            NoticeLook = Bool(modId, NoticeLookId, NoticeLook);
            NoticeShowRoad = Bool(modId, NoticeShowRoadId, NoticeShowRoad);
            NoticeShowMoney = Bool(modId, NoticeShowMoneyId, NoticeShowMoney);
            NoticeShowProperty = Bool(modId, NoticeShowPropertyId, NoticeShowProperty);
            NoticeShowWork = Bool(modId, NoticeShowWorkId, NoticeShowWork);
            NoticeShowBusiness = Bool(modId, NoticeShowBusinessId, NoticeShowBusiness);
            NoticeShowTech = Bool(modId, NoticeShowTechId, NoticeShowTech);
            NoticeShowNews = Bool(modId, NoticeShowNewsId, NoticeShowNews);
            NoticeShowPeople = Bool(modId, NoticeShowPeopleId, NoticeShowPeople);
            NoticeShowOther = Bool(modId, NoticeShowOtherId, NoticeShowOther);
            CarTuning = Bool(modId, CarTuningId, CarTuning);
            CarTopSpeed = Int(modId, CarTopSpeedId, CarTopSpeed);
            CarAcceleration = Int(modId, CarAccelerationId, CarAcceleration);
            SmoothThrottle = Bool(modId, SmoothThrottleId, SmoothThrottle);
            // The old single slider's value means nothing to the two per-car sliders: dropped, so they start at 100.
            UnityEngine.PlayerPrefs.DeleteKey(Key(modId, CarSpeedId));
            Keys.Load();
            Speedometer = Bool(modId, SpeedometerId, Speedometer);
            AutoSignals = Bool(modId, AutoSignalsId, AutoSignals);
            Handling = Int(modId, HandlingId, Handling);
            HandlingSoftness = Int(modId, HandlingSoftnessId, HandlingSoftness);
            HandlingBounce = Int(modId, HandlingBounceId, HandlingBounce);
            HandlingRoll = Int(modId, HandlingRollId, HandlingRoll);
            HandlingGrip = Int(modId, HandlingGripId, HandlingGrip);
            HandlingSteering = Int(modId, HandlingSteeringId, HandlingSteering);
            HandlingBrakes = Int(modId, HandlingBrakesId, HandlingBrakes);
            HandlingOtherMods = Bool(modId, HandlingOtherModsId, HandlingOtherMods);
            VisualsEnabled = Bool(modId, VisualsEnabledId, VisualsEnabled);
            Saturation = Int(modId, SaturationId, Saturation);
            Contrast = Int(modId, ContrastId, Contrast);
            Bloom = Int(modId, BloomId, Bloom);
            Detail = Int(modId, DetailId, Detail);
            ShadowReach = RenderLevelRules.Percent(Int(modId, ShadowReachId, ShadowReach));
            ShadowCascades = RenderLevelRules.Cascades(Int(modId, ShadowCascadesId, ShadowCascades));
            LodReach = RenderLevelRules.Percent(Int(modId, LodReachId, LodReach));
            GraphicsLook = System.Math.Max(0, System.Math.Min(3, Int(modId, GraphicsLookId, GraphicsLook)));
            GraphicsCost = System.Math.Max(0, System.Math.Min(2, Int(modId, GraphicsCostId, GraphicsCost)));
            CharacterHighDetail = Bool(modId, CharacterHighDetailId, CharacterHighDetail);
            CharacterHighDetailPeople = Bool(modId, CharacterHighDetailPeopleId, CharacterHighDetailPeople);
            CharacterHair = Bool(modId, CharacterHairId, CharacterHair);
            CharacterLighting = Bool(modId, CharacterLightingId, CharacterLighting);
            CharacterNewLooks = Bool(modId, CharacterNewLooksId, CharacterNewLooks);
            CharacterSkin = Bool(modId, CharacterSkinId, CharacterSkin);
            LampHaze = Bool(modId, LampHazeId, LampHaze);
            CharacterCatalogue.Load();
            CrimeAgainstPlayer = Bool(modId, CrimeAgainstPlayerId, CrimeAgainstPlayer);
            MoveOffences(modId);   // before the eight are read: the older single switch becomes their own saved values
            OffenceRedLight = Bool(modId, OffenceRedLightId, OffenceRedLight);
            OffenceSpeeding = Bool(modId, OffenceSpeedingId, OffenceSpeeding);
            OffencePavement = Bool(modId, OffencePavementId, OffencePavement);
            OffenceWrongWay = Bool(modId, OffenceWrongWayId, OffenceWrongWay);
            OffenceDrink = Bool(modId, OffenceDrinkId, OffenceDrink);
            OffenceJaywalk = Bool(modId, OffenceJaywalkId, OffenceJaywalk);
            OffenceCrossRed = Bool(modId, OffenceCrossRedId, OffenceCrossRed);
            OffenceHorn = Bool(modId, OffenceHornId, OffenceHorn);
            TwoWheelerOffences = Bool(modId, TwoWheelerOffencesId, TwoWheelerOffences);
            TwoWheelerCrashes = Bool(modId, TwoWheelerCrashesId, TwoWheelerCrashes);
            PolicePresence = Int(modId, PolicePresenceId, PolicePresence);
            CityLife = Bool(modId, CityLifeId, CityLife);
            CityDensity = Int(modId, CityDensityId, CityDensity);
            CityWorkers = Bool(modId, CityWorkersId, CityWorkers);
            CityEveryday = Bool(modId, CityEverydayId, CityEveryday);
            CityInteractions = Bool(modId, CityInteractionsId, CityInteractions);
            PerfTweaks.Load();
            JusticeSettings.Load();   // courts and prison (Scripts/Justice)
            RoommateOptions.Load();   // sharing the flat (Scripts/Home/Roommates)
            Jobs = Bool(modId, JobsId, Jobs);
            JobPay = Int(modId, JobPayId, JobPay);
            JobTaxiEasy = Bool(modId, JobTaxiEasyId, JobTaxiEasy);
            JobCartSounds = Bool(modId, JobCartSoundsId, JobCartSounds);
            GigMusic = Bool(modId, GigMusicId, GigMusic);
            GigMusicOrder = Int(modId, GigMusicOrderId, GigMusicOrder);
            Family = Bool(modId, FamilyId, Family);
            Utilities = Bool(modId, UtilitiesId, Utilities);
            ExchangeHouse = Bool(modId, ExchangeHouseId, ExchangeHouse);
            UtilitiesNetSpeed = Bool(modId, UtilitiesNetSpeedId, UtilitiesNetSpeed);
            UtilitiesLineMarket = Bool(modId, UtilitiesLineMarketId, UtilitiesLineMarket);
            FamilyAtHome = Bool(modId, FamilyAtHomeId, FamilyAtHome);
            FamilyWedding = Bool(modId, FamilyWeddingId, FamilyWedding);
            FamilyChildren = Bool(modId, FamilyChildrenId, FamilyChildren);
            FamilyRelatives = Bool(modId, FamilyRelativesId, FamilyRelatives);
            FamilyFriction = Bool(modId, FamilyFrictionId, FamilyFriction);
            FamilyWork = Bool(modId, FamilyWorkId, FamilyWork);
            FamilyWealthMood = Bool(modId, FamilyWealthMoodId, FamilyWealthMood);
            FamilyExpect = Bool(modId, FamilyExpectId, FamilyExpect);
            FamilyInterest = Int(modId, FamilyInterestId, FamilyInterest);
            RomanceYounger = Int(modId, RomanceYoungerId, RomanceYounger);
            RomanceOlder = Int(modId, RomanceOlderId, RomanceOlder);
            RomanceStageDays = Int(modId, RomanceStageDaysId, RomanceStageDays);
            FriendsQuiz = Bool(modId, FriendsQuizId, FriendsQuiz);
            FirstImpressions = Bool(modId, FirstImpressionsId, FirstImpressions);
            RomanceRules.Window(RomanceYounger, RomanceOlder);
            SocialRules.StagePace(RomanceStageDays);
            FamilyYearWeeks = Int(modId, FamilyYearWeeksId, FamilyYearWeeks);
            FamilyMomContact = Bool(modId, FamilyMomContactId, FamilyMomContact);
            FamilySchoolRide = Bool(modId, FamilySchoolRideId, FamilySchoolRide);
            FamilyOutings = Bool(modId, FamilyOutingsId, FamilyOutings);
            Civic = Bool(modId, CivicId, Civic);
            CivicElections = Bool(modId, CivicElectionsId, CivicElections);
            CivicConstruction = Bool(modId, CivicConstructionId, CivicConstruction);
            CivicOffice = Bool(modId, CivicOfficeId, CivicOffice);
            DrivingLicence = Bool(modId, DrivingLicenceId, DrivingLicence);
            StartWithLicence = Bool(modId, StartWithLicenceId, StartWithLicence);
            DrivingSchool = Bool(modId, DrivingSchoolId, DrivingSchool);
            LicencePoints = Bool(modId, LicencePointsId, LicencePoints);
            Planner = Bool(modId, PlannerId, Planner);
            PlannerReminders = Bool(modId, PlannerRemindersId, PlannerReminders);
            PlannerMorning = Bool(modId, PlannerMorningId, PlannerMorning);
            Calendar = Bool(modId, CalendarId, Calendar);
            Hustles = Bool(modId, HustlesId, Hustles);
            Economy = Bool(modId, EconomyId, Economy);
            EconomyGradeUpNotes = Bool(modId, EconomyGradeUpNotesId, EconomyGradeUpNotes);
            EconomyDayResult = Bool(modId, EconomyDayResultId, EconomyDayResult);
            EconomyGoalRewards = Bool(modId, EconomyGoalRewardsId, EconomyGoalRewards);
            EconomyProducts = Bool(modId, EconomyProductsId, EconomyProducts);
            EconomyShark = Bool(modId, EconomySharkId, EconomyShark);
            EconomyConsequences = Bool(modId, EconomyConsequencesId, EconomyConsequences);
            EconomyLevel = Int(modId, EconomyLevelId, EconomyLevel);
            StartDebt = Bool(modId, StartDebtId, StartDebt);
            StartDebtDegree = Int(modId, StartDebtDegreeId, StartDebtDegree);
            EconomyLoanYear = Bool(modId, EconomyLoanYearId, EconomyLoanYear);
            EconomyCity = Bool(modId, EconomyCityId, EconomyCity);
            EconomyCityLevel = Int(modId, EconomyCityLevelId, EconomyCityLevel);
            EconomyApp = Bool(modId, EconomyAppId, EconomyApp);
            EconomyAppLook = Int(modId, EconomyAppLookId, EconomyAppLook);
            EconomyRateAhead = Bool(modId, EconomyRateAheadId, EconomyRateAhead);
            VenturesInvestors = Bool(modId, VenturesInvestorsId, VenturesInvestors);
            Markets = Bool(modId, MarketsId, Markets);
            MarketsMargin = Bool(modId, MarketsMarginId, MarketsMargin);
            MarketsListing = Bool(modId, MarketsListingId, MarketsListing);
            MarketsBots = Bool(modId, MarketsBotsId, MarketsBots);
            MarketsDividendNotes = Bool(modId, MarketsDividendNotesId, MarketsDividendNotes);
            MarketsBonds = Bool(modId, MarketsBondsId, MarketsBonds);
            MarketsBondSoFar = Bool(modId, MarketsBondSoFarId, MarketsBondSoFar);
            MarketsLarge = Bool(modId, MarketsLargeId, MarketsLarge);
            MarketsReinvest = Bool(modId, MarketsReinvestId, MarketsReinvest);
            MarketsDerivatives = Bool(modId, MarketsDerivativesId, MarketsDerivatives);
            MarketsBuilders = Bool(modId, MarketsBuildersId, MarketsBuilders);
            MarketsHolding = Int(modId, MarketsHoldingId, MarketsHolding);
            MarketsExtras = Bool(modId, MarketsExtrasId, MarketsExtras);
            VenturesLevel = Int(modId, VenturesLevelId, VenturesLevel);
            EconomyCompany = Bool(modId, EconomyCompanyId, EconomyCompany);
            EconomyCompanyLevel = Int(modId, EconomyCompanyLevelId, EconomyCompanyLevel);
            EconomyCompanyStaff = Bool(modId, EconomyCompanyStaffId, EconomyCompanyStaff);
            EconomyCompanyAgreeUpTo = Int(modId, EconomyCompanyAgreeUpToId, EconomyCompanyAgreeUpTo);
            EconomyCompanyMatchRivals = Bool(modId, EconomyCompanyMatchRivalsId, EconomyCompanyMatchRivals);
            EconomyCompanyCover = Bool(modId, EconomyCompanyCoverId, EconomyCompanyCover);
            EconomyCompanyMarketing = Bool(modId, EconomyCompanyMarketingId, EconomyCompanyMarketing);
            EconomyCompanyTax = Bool(modId, EconomyCompanyTaxId, EconomyCompanyTax);
            EconomyCompanyHide = Bool(modId, EconomyCompanyHideId, EconomyCompanyHide);
            EconomyCompanyLicences = Bool(modId, EconomyCompanyLicencesId, EconomyCompanyLicences);
            EconomyRota = Bool(modId, EconomyRotaId, EconomyRota);
            StaffAvailability = Bool(modId, StaffAvailabilityId, StaffAvailability);
            EconomyManagers = Bool(modId, EconomyManagersId, EconomyManagers);
            EconomyHierarchy = Bool(modId, EconomyHierarchyId, EconomyHierarchy);
            Estate = Bool(modId, EstateId, Estate);
            EstateHotel = Bool(modId, EstateHotelId, EstateHotel);
            EstateHire = Bool(modId, EstateHireId, EstateHire);
            EstateRent = Int(modId, EstateRentId, EstateRent);
            EstateDuties = Bool(modId, EstateDutiesId, EstateDuties);
            EstateFlats = Bool(modId, EstateFlatsId, EstateFlats);
            EconomyOnline = Bool(modId, EconomyOnlineId, EconomyOnline);
            EconomyOnlineWaitNotes = Bool(modId, EconomyOnlineWaitNotesId, EconomyOnlineWaitNotes);
            TechPeople = Bool(modId, TechPeopleId, TechPeople);
            TechJobs = Bool(modId, TechJobsId, TechJobs);
            TechSearchRush = Bool(modId, TechSearchRushId, TechSearchRush);
            TechSeatHires = Bool(modId, TechSeatHiresId, TechSeatHires);
            TechManager = Bool(modId, TechManagerId, TechManager);
            TechSector = Bool(modId, TechSectorId, TechSector);
            TechOfferNotes = Bool(modId, TechOfferNotesId, TechOfferNotes);
            TechDealKinds = Bool(modId, TechDealKindsId, TechDealKinds);
            TechInfraOffer = Bool(modId, TechInfraOfferId, TechInfraOffer);
            TechStartups = Bool(modId, TechStartupsId, TechStartups);
            TechDeploy = Bool(modId, TechDeployId, TechDeploy);
            TechSupport = Bool(modId, TechSupportId, TechSupport);
            TechResearch = Bool(modId, TechResearchId, TechResearch);
            TechSiteRooms = Bool(modId, TechSiteRoomsId, TechSiteRooms);
            TechSiteHq = Bool(modId, TechSiteHqId, TechSiteHq);
            TechSiteCloud = Bool(modId, TechSiteCloudId, TechSiteCloud);
            TechSiteOffices = Bool(modId, TechSiteOfficesId, TechSiteOffices);
            EconomyDealer = Bool(modId, EconomyDealerId, EconomyDealer);
            EconomyDealerFloor = Bool(modId, EconomyDealerFloorId, EconomyDealerFloor);
            EconomyDealerSupply = Bool(modId, EconomyDealerSupplyId, EconomyDealerSupply);
            EconomyDealerOtherCars = Bool(modId, EconomyDealerOtherCarsId, EconomyDealerOtherCars);
            ParkingSpaces = Bool(modId, ParkingSpacesId, ParkingSpaces);
            EconomyCleaning = Bool(modId, EconomyCleaningId, EconomyCleaning);
            EconomySale = Bool(modId, EconomySaleId, EconomySale);
            PricePageLive = Bool(modId, PricePageLiveId, PricePageLive);
            OfficeConversion = Bool(modId, OfficeConversionId, OfficeConversion);
            EconomyBank = Bool(modId, EconomyBankId, EconomyBank);
            EconomyBranch = Bool(modId, EconomyBranchId, EconomyBranch);
            EconomyBankRisk = Int(modId, EconomyBankRiskId, EconomyBankRisk);
            EndScale = Bool(modId, EndScaleId, EndScale);
            LivingPopulation = Bool(modId, LivingPopulationId, LivingPopulation);
            LivingDesks = Bool(modId, LivingDesksId, LivingDesks);
            SwitchInterfaceOffOnce(modId);   // before the switch is read, and so before the interface is built: a saved "on" from before 1.0.3 is written off, once
            UiInterface = Bool(modId, UiInterfaceId, UiInterface);
            UiMotion = Int(modId, UiMotionId, UiMotion);
            UiNeedsSize = System.Math.Max(0, System.Math.Min(4, Int(modId, UiNeedsSizeId, UiNeedsSize)));
            UiNeedsPlace = System.Math.Max(0, System.Math.Min(1, Int(modId, UiNeedsPlaceId, UiNeedsPlace)));
            Ui.UiScreenSwitches.Load((id, on) => Bool(modId, id, on));   // each screen's own switch, declared in its entry (Ui/UiScreenSwitches)
            LivingStudio = Bool(modId, LivingStudioId, LivingStudio);
            TechGamePace = System.Math.Max(0, System.Math.Min(2, Int(modId, TechGamePaceId, TechGamePace)));
            TechProfitAi = System.Math.Max(Tech.TechProfitRules.Least, System.Math.Min(Tech.TechProfitRules.Most, Int(modId, TechProfitAiId, TechProfitAi)));
            TechProfitOther = System.Math.Max(Tech.TechProfitRules.Least, System.Math.Min(Tech.TechProfitRules.Most, Int(modId, TechProfitOtherId, TechProfitOther)));
            LivingFlare = Bool(modId, LivingFlareId, LivingFlare);
            LivingFirms = Bool(modId, LivingFirmsId, LivingFirms);
            TechPartners = Bool(modId, TechPartnersId, TechPartners);
            LivingSchemes = Bool(modId, LivingSchemesId, LivingSchemes);
            LivingTrips = Bool(modId, LivingTripsId, LivingTrips);
            LivingRivalsSeen = Bool(modId, LivingRivalsSeenId, LivingRivalsSeen);
            LivingSpoilage = Bool(modId, LivingSpoilageId, LivingSpoilage);
            LivingSpoilagePace = global::RealLifeOverhaul.Economy.SpoilRules.ClampPace(Int(modId, LivingSpoilagePaceId, LivingSpoilagePace));
            LivingSpoilageGive = Bool(modId, LivingSpoilageGiveId, LivingSpoilageGive);
            LivingColdRooms = Bool(modId, LivingColdRoomsId, LivingColdRooms);
            LivingColdFridges = Bool(modId, LivingColdFridgesId, LivingColdFridges);
            LivingDeliveryDays = Bool(modId, LivingDeliveryDaysId, LivingDeliveryDays);
            global::RealLifeOverhaul.Economy.SpoilRules.PaceSource = SpoilPaceNow;
            LivingParties = Bool(modId, LivingPartiesId, LivingParties);
            WealthParty = Bool(modId, WealthPartyId, WealthParty);
            LivingSuppliers = Bool(modId, LivingSuppliersId, LivingSuppliers);
            EconomyBrands = Bool(modId, EconomyBrandsId, EconomyBrands);
            EconomyHolding = Bool(modId, EconomyHoldingId, EconomyHolding);
            EconomyHoldingBoards = Bool(modId, EconomyHoldingBoardsId, EconomyHoldingBoards);
            EconomyBanks = Bool(modId, EconomyBanksId, EconomyBanks);
            EconomyPocket = Bool(modId, EconomyPocketId, EconomyPocket);
            Minimap = Bool(modId, MinimapId, Minimap);
            Gps = Bool(modId, GpsId, Gps);
            MinimapRotate = Bool(modId, MinimapRotateId, MinimapRotate);
            NavOtherRoute = Bool(modId, NavOtherRouteId, NavOtherRoute);
            MinimapSize = Int(modId, MinimapSizeId, MinimapSize);
            MinimapZoom = Int(modId, MinimapZoomId, MinimapZoom);
            MinimapBase = Bool(modId, MinimapBaseId, MinimapBase);
            Minimap25 = Bool(modId, Minimap25Id, Minimap25);
            RoadsideChecks = Bool(modId, RoadsideChecksId, RoadsideChecks);
            HeavyLicence = Bool(modId, HeavyLicenceId, HeavyLicence);
            ShowTestTools = Bool(modId, ShowTestToolsId, ShowTestTools);
            DevDiagnostics = Bool(modId, DevDiagnosticsId, DevDiagnostics);
            Garage = Bool(modId, GarageId, Garage);
            GarageCosmetics = Bool(modId, GarageCosmeticsId, GarageCosmetics);
            GarageTuning = Bool(modId, GarageTuningId, GarageTuning);
            GarageUnderglow = Bool(modId, GarageUnderglowId, GarageUnderglow);
            GaragePolice = Bool(modId, GaragePoliceId, GaragePolice);
            GarageSounds = Bool(modId, GarageSoundsId, GarageSounds);
            GarageResale = Bool(modId, GarageResaleId, GarageResale);
            GarageScooterHold = Bool(modId, GarageScooterHoldId, GarageScooterHold);
            GarageModCars = Bool(modId, GarageModCarsId, GarageModCars);
            GarageRoofCargo = Bool(modId, GarageRoofCargoId, GarageRoofCargo);
            GarageOrderWork = Bool(modId, GarageOrderWorkId, GarageOrderWork);

            TwoWheelers = Bool(modId, TwoWheelersId, TwoWheelers);
            HomeLife = Bool(modId, HomeLifeId, HomeLife);
            HomeNeeds = Bool(modId, HomeNeedsId, HomeNeeds);
            HomeRoutines = Bool(modId, HomeRoutinesId, HomeRoutines);
            HomeSleep = Bool(modId, HomeSleepId, HomeSleep);
            HomeIllness = Bool(modId, HomeIllnessId, HomeIllness);
            HomeFitness = Bool(modId, HomeFitnessId, HomeFitness);
            HomeBody = Bool(modId, HomeBodyId, HomeBody);
            HomeJog = Bool(modId, HomeJogId, HomeJog);
            HomeWorkBreaks = Bool(modId, HomeWorkBreaksId, HomeWorkBreaks);
            HomeMorning = Bool(modId, HomeMorningId, HomeMorning);
            HomeMorningNews = Bool(modId, HomeMorningNewsId, HomeMorningNews);
            HomeStrip = Bool(modId, HomeStripId, HomeStrip);
            HomeEasy = Bool(modId, HomeEasyId, HomeEasy);
            HomeDiet = Bool(modId, HomeDietId, HomeDiet);
            LawPrecincts = Bool(modId, LawPrecinctsId, LawPrecincts);
            LawCustody = Bool(modId, LawCustodyId, LawCustody);
            LawArrests = Bool(modId, LawArrestsId, LawArrests);
            LawReputation = Bool(modId, LawReputationId, LawReputation);
            LawStation = Bool(modId, LawStationId, LawStation);
            LawStationFurniture = Bool(modId, LawStationFurnitureId, LawStationFurniture);
            LawMapMarkers = Bool(modId, LawMapMarkersId, LawMapMarkers);
            Buses = Bool(modId, BusesId, Buses);
            TransitPeople = Bool(modId, TransitPeopleId, TransitPeople);
            SubwayJourney = Bool(modId, SubwayJourneyId, SubwayJourney);
            TaxiCall = Bool(modId, TaxiCallId, TaxiCall);
            CarOwnership = Bool(modId, CarOwnershipId, CarOwnership);
            CarEasy = Bool(modId, CarEasyId, CarEasy);
            Leisure = Bool(modId, LeisureId, Leisure);
            LeisureChess = Bool(modId, LeisureChessId, LeisureChess);
            LeisureFishing = Bool(modId, LeisureFishingId, LeisureFishing);
            LeisureHoops = Bool(modId, LeisureHoopsId, LeisureHoops);
            LeisureNightOut = Bool(modId, LeisureNightOutId, LeisureNightOut);
            LeisureSights = Bool(modId, LeisureSightsId, LeisureSights);
            LeisureCinema = Bool(modId, LeisureCinemaId, LeisureCinema);
            ClothesShops = Bool(modId, ClothesShopsId, ClothesShops);
            ClothesMustBeBought = Bool(modId, ClothesMustBeBoughtId, ClothesMustBeBought);
            NightLife = Bool(modId, NightLifeId, NightLife);
            AmbientSound = Bool(modId, AmbientSoundId, AmbientSound);
            AmbientBirds = Int(modId, AmbientBirdsId, AmbientBirds);
            AmbientNight = Int(modId, AmbientNightId, AmbientNight);
            AmbientCity = Int(modId, AmbientCityId, AmbientCity);
            AmbientCrowd = Int(modId, AmbientCrowdId, AmbientCrowd);
            RadioHud = Bool(modId, RadioHudId, RadioHud);
            PhotoMode = Bool(modId, PhotoModeId, PhotoMode);
            CityFires = Bool(modId, CityFiresId, CityFires);
            FireFrequency = Int(modId, FireFrequencyId, FireFrequency);
            WeatherMatters = Bool(modId, WeatherMattersId, WeatherMatters);
            WeatherFrequency = Int(modId, WeatherFrequencyId, WeatherFrequency);
            Seasons = Bool(modId, SeasonsId, Seasons);
            SnowLook = Bool(modId, SnowLookId, SnowLook);
            SeasonTrees = Bool(modId, SeasonTreesId, SeasonTrees);
            SeasonSky = Bool(modId, SeasonSkyId, SeasonSky);
            SeasonRain = Bool(modId, SeasonRainId, SeasonRain);
            SeasonLeaves = Bool(modId, SeasonLeavesId, SeasonLeaves);
            SeasonBar = Bool(modId, SeasonBarId, SeasonBar);
            SeasonBarSize = System.Math.Max(0, System.Math.Min(2, Int(modId, SeasonBarSizeId, SeasonBarSize)));
            SeasonCoats = Bool(modId, SeasonCoatsId, SeasonCoats);
            SeasonBesideAlcware = Bool(modId, SeasonBesideAlcwareId, SeasonBesideAlcware);
            ChristmasStreet = Bool(modId, ChristmasStreetId, ChristmasStreet);
            StreetEvents = Bool(modId, StreetEventsId, StreetEvents);
            StreetEventFrequency = Int(modId, StreetEventFrequencyId, StreetEventFrequency);
            StreetProtestNotes = Bool(modId, StreetProtestNotesId, StreetProtestNotes);
            Social = Bool(modId, SocialId, Social);
            SocialMeetings = Bool(modId, SocialMeetingsId, SocialMeetings);
            SocialRelationships = Bool(modId, SocialRelationshipsId, SocialRelationships);
            SocialOutings = Bool(modId, SocialOutingsId, SocialOutings);
            SocialContact = Bool(modId, SocialContactId, SocialContact);
            SocialTexts = Bool(modId, SocialTextsId, SocialTexts);
            SocialTextsMax = Int(modId, SocialTextsMaxId, SocialTextsMax);
            SocialComposer = Bool(modId, SocialComposerId, SocialComposer);
            SocialPassions = Bool(modId, SocialPassionsId, SocialPassions);
            SocialMoments = Bool(modId, SocialMomentsId, SocialMoments);
            SocialNetworking = Bool(modId, SocialNetworkingId, SocialNetworking);
            LoveSeeing = Bool(modId, LoveSeeingId, LoveSeeing);
            LoveHookups = Bool(modId, LoveHookupsId, LoveHookups);
            LoveSurprise = Bool(modId, LoveSurpriseId, LoveSurprise);
            StreetTalk = Bool(modId, StreetTalkId, StreetTalk);
            StreetBrush = Int(modId, StreetBrushId, StreetBrush);
            SocialNewspaper = Bool(modId, SocialNewspaperId, SocialNewspaper);
            SocialMedia = Bool(modId, SocialMediaId, SocialMedia);
            SocialMediaNotices = Bool(modId, SocialMediaNoticesId, SocialMediaNotices);
            FlareBusy = Int(modId, FlareBusyId, FlareBusy);
            FlareCityOffice = Bool(modId, FlareCityOfficeId, FlareCityOffice);
            FlareSharePosts = Bool(modId, FlareSharePostsId, FlareSharePosts);
            FlareSharePictures = Bool(modId, FlareSharePicturesId, FlareSharePictures);
            FlareFilter = Int(modId, FlareFilterId, FlareFilter);
            FlareTheme = Int(modId, FlareThemeId, FlareTheme);
            FlarePictures = Bool(modId, FlarePicturesId, FlarePictures);
            FlareCityPhotos = Int(modId, FlareCityPhotosId, FlareCityPhotos);
            FlareManagerReplies = Bool(modId, FlareManagerRepliesId, FlareManagerReplies);
            Standing = Bool(modId, StandingId, Standing);
            StandingStreet = Bool(modId, StandingStreetId, StandingStreet);
            StandingPress = Bool(modId, StandingPressId, StandingPress);
            StandingCorruption = Bool(modId, StandingCorruptionId, StandingCorruption);
            StandingRequestNotes = Bool(modId, StandingRequestNotesId, StandingRequestNotes);
            Rivals = Bool(modId, RivalsId, Rivals);
            RivalsStrength = Int(modId, RivalsStrengthId, RivalsStrength);
            RivalsFirst = Int(modId, RivalsFirstId, RivalsFirst);
            RivalsHoldings = Int(modId, RivalsHoldingsId, RivalsHoldings);
            RivalsBoard = Bool(modId, RivalsBoardId, RivalsBoard);
            LedgerKiosks = Bool(modId, LedgerKiosksId, LedgerKiosks);
            LedgerOnline = Bool(modId, LedgerOnlineId, LedgerOnline);
            LedgerOnlineNotes = Bool(modId, LedgerOnlineNotesId, LedgerOnlineNotes);
            LedgerStories = Bool(modId, LedgerStoriesId, LedgerStories);
            Hotels = Bool(modId, HotelsId, Hotels);
            Holidays = Bool(modId, HolidaysId, Holidays);
            TravelExtras = Bool(modId, TravelExtrasId, TravelExtras);
            HolidayRest = Bool(modId, HolidayRestId, HolidayRest);
            HolidayFlights = Bool(modId, HolidayFlightsId, HolidayFlights);
            Careers = Bool(modId, CareersId, Careers);
            SideJobs = Bool(modId, SideJobsId, SideJobs);
            CareersStudy = Bool(modId, CareersStudyId, CareersStudy);
            CareersDegrees = Bool(modId, CareersDegreesId, CareersDegrees);
            CareersJobs = Bool(modId, CareersJobsId, CareersJobs);
            CareersLife = Bool(modId, CareersLifeId, CareersLife);
            CareersOwn = Bool(modId, CareersOwnId, CareersOwn);
            CareersOwnOfferNotes = Bool(modId, CareersOwnOfferNotesId, CareersOwnOfferNotes);
            CareersOwnDesk = Bool(modId, CareersOwnDeskId, CareersOwnDesk);
            CareersOwnHours = Bool(modId, CareersOwnHoursId, CareersOwnHours);
            CareersLadder = Bool(modId, CareersLadderId, CareersLadder);
            CareersFamily = Bool(modId, CareersFamilyId, CareersFamily);
            CareersAgencyNote = Bool(modId, CareersAgencyNoteId, CareersAgencyNote);
            CareersFitness = Bool(modId, CareersFitnessId, CareersFitness);
            CareersClassStart = Bool(modId, CareersClassStartId, CareersClassStart);
            CareersSkillFade = Bool(modId, CareersSkillFadeId, CareersSkillFade);
            CareersRejectReason = Bool(modId, CareersRejectReasonId, CareersRejectReason);
            Business = Bool(modId, BusinessId, Business);
            BusinessFrequency = Int(modId, BusinessFrequencyId, BusinessFrequency);
            BusinessEasy = Bool(modId, BusinessEasyId, BusinessEasy);
            BusinessRivals = Bool(modId, BusinessRivalsId, BusinessRivals);
            BusinessRacket = Bool(modId, BusinessRacketId, BusinessRacket);
            BusinessInspections = Bool(modId, BusinessInspectionsId, BusinessInspections);
            BusinessStaff = Bool(modId, BusinessStaffId, BusinessStaff);
            BusinessSuppliers = Bool(modId, BusinessSuppliersId, BusinessSuppliers);
            BusinessCustomers = Bool(modId, BusinessCustomersId, BusinessCustomers);
            BusinessAudit = Bool(modId, BusinessAuditId, BusinessAudit);
            BusinessOpportunities = Bool(modId, BusinessOpportunitiesId, BusinessOpportunities);
            Interiors = Bool(modId, InteriorsId, Interiors);
            MoveInteriorDefaults(modId);
            InteriorsStandardStrength = Strength(modId, InteriorsStandardStrengthId, StandardLevelWas, global::RealLifeOverhaul.Interiors.InteriorRules.StandardWas,
                StandardSwitchWas, InteriorsStandardStrength);
            InteriorsDecorStrength = Strength(modId, InteriorsDecorStrengthId, DecorLevelWas, global::RealLifeOverhaul.Interiors.InteriorRules.DecorWas, DecorSwitchWas, InteriorsDecorStrength);
            InteriorsPricesStrength = Strength(modId, InteriorsPricesStrengthId, PricesLevelWas, global::RealLifeOverhaul.Interiors.InteriorRules.PricesWas, PricesSwitchWas, InteriorsPricesStrength);
            InteriorsWearStrength = Strength(modId, InteriorsWearStrengthId, WearLevelWas, global::RealLifeOverhaul.Interiors.InteriorRules.WearWas, WearSwitchWas, InteriorsWearStrength);
            InteriorsBasket = Bool(modId, InteriorsBasketId, InteriorsBasket);
            InteriorsStanding = Bool(modId, InteriorsStandingId, InteriorsStanding);
            InteriorsStaff = Bool(modId, InteriorsStaffId, InteriorsStaff);
            Designs = Bool(modId, DesignsId, Designs);
            NewGroundTestRoad = Bool(modId, NewGroundTestRoadId, NewGroundTestRoad);
            Uptown = Bool(modId, UptownId, Uptown);
            UptownSubway = Bool(modId, UptownSubwayId, UptownSubway);
            Landmarks = Bool(modId, LandmarksId, Landmarks);
            Schools = Bool(modId, SchoolsId, Schools);
            SchoolSport = Bool(modId, SchoolSportId, SchoolSport);
            PrivateUniversity = Bool(modId, PrivateUniversityId, PrivateUniversity);
            UptownHeights = Bool(modId, UptownHeightsId, UptownHeights);
            UptownAmenities = Bool(modId, UptownAmenitiesId, UptownAmenities);
            NewShops = Bool(modId, NewShopsId, NewShops);
            Goods = Bool(modId, GoodsId, Goods);
            Loyalty = Bool(modId, LoyaltyId, Loyalty);
        }

        /// <summary>
        /// "Clothes must be bought" is kept per save: a loaded save's value is written here and to PlayerPrefs, so the
        /// options page shows what holds.
        /// </summary>
        public static void SetClothesMustBeBought(bool on)
        {
            ClothesMustBeBought = on;
            if (_modId != null)
            {
                UnityEngine.PlayerPrefs.SetInt(Key(_modId, ClothesMustBeBoughtId), on ? 1 : 0);
            }
        }

        /// <summary>
        /// "Permadeath" is kept per save: the save played writes it here and to PlayerPrefs, the main menu writes it off.
        /// True if it changed.
        /// </summary>
        public static bool SetPermadeath(bool on)
        {
            bool changed = Permadeath != on;
            Permadeath = on;
            if (_modId != null)
            {
                string key = Key(_modId, PermadeathId);
                changed |= UnityEngine.PlayerPrefs.GetInt(key, 0) != (on ? 1 : 0);
                UnityEngine.PlayerPrefs.SetInt(key, on ? 1 : 0);
            }
            return changed;
        }

        /// <summary>
        /// Once only: a saved basket still at its old default (off) is switched on, and a saved decor choice still at 5%
        /// moves to 10%, the new defaults. Any other value, and anything chosen afterwards, is never touched.
        /// </summary>
        private static void MoveInteriorDefaults(string modId)
        {
            string done = Key(modId, InteriorDefaultsMoved);
            if (UnityEngine.PlayerPrefs.GetInt(done, 0) != 0)
            {
                return;
            }
            string basket = Key(modId, InteriorsBasketId), decor = Key(modId, DecorLevelWas);
            if (UnityEngine.PlayerPrefs.HasKey(basket) && UnityEngine.PlayerPrefs.GetInt(basket, 0) == 0)
            {
                UnityEngine.PlayerPrefs.SetInt(basket, 1);
            }
            if (UnityEngine.PlayerPrefs.HasKey(decor) && UnityEngine.PlayerPrefs.GetInt(decor, 0) == DecorChoiceWas)
            {
                UnityEngine.PlayerPrefs.SetInt(decor, DecorChoiceNow);
            }
            UnityEngine.PlayerPrefs.SetInt(done, 1);
        }

        /// <summary>
        /// An interiors strength slider (per cent, 0 to 200): its saved value, else the drop-down it replaced, else off if
        /// the older switch was off, else the default. Nothing is written.
        /// </summary>
        private static int Strength(string modId, string id, string levelWas, int[] was, string switchWas, int fallback)
        {
            string key = Key(modId, id), old = Key(modId, levelWas);
            if (UnityEngine.PlayerPrefs.HasKey(key))
            {
                return global::RealLifeOverhaul.Interiors.InteriorRules.Clamp(UnityEngine.PlayerPrefs.GetInt(key, fallback),
                    global::RealLifeOverhaul.Interiors.InteriorRules.StrengthLeast, global::RealLifeOverhaul.Interiors.InteriorRules.StrengthMost);
            }
            if (UnityEngine.PlayerPrefs.HasKey(old))
            {
                return global::RealLifeOverhaul.Interiors.InteriorRules.Was(was, UnityEngine.PlayerPrefs.GetInt(old, 0));
            }
            return Bool(modId, switchWas, true) ? fallback : 0;
        }

        /// <summary>
        /// Once: the one switch an older version kept for all the traffic offences is written as the saved value of each of the eight
        /// that has none of its own, and deleted (OffenceRules.TakeOlderSwitch). Written, because the game's toggle on the options page
        /// shows an option with no saved value as the shipped "on" and sets it so, and its reset deletes the eight but not a key that
        /// is no option. Nothing is written for a new player, or at any start after the first.
        /// </summary>
        private static void MoveOffences(string modId)
        {
            OffenceRules.TakeOlderSwitch(new OffencePrefs(modId), OffencesOlderSwitch, OffenceIds);
        }

        /// <summary>
        /// Once: the patrol switch an older version kept beside the patrol slider is taken in (PatrolOptionRules.TakeOlderSwitch): a
        /// player who had it off now has the slider at 0, written because the options page shows an option with no saved value as its
        /// default, and the switch's key is deleted. Nothing is written for a new player, or at any start after the first. With
        /// Developer diagnostics on, the first start's result is written as one self-check line by the beat patrol's first look.
        /// </summary>
        private static void MovePatrol(string modId)
        {
            var store = new PatrolPrefs(modId);
            bool had = store.Has(PatrolOptionRules.OlderSwitch);
            bool wasOff = had && store.Get(PatrolOptionRules.OlderSwitch) == 0;
            bool moved = PatrolOptionRules.TakeOlderSwitch(store);
            if (!_patrolNoted)
            {
                _patrolNoted = true;
                bool right = !store.Has(PatrolOptionRules.OlderSwitch) && moved == wasOff && (!moved || store.Get(PatrolOptionRules.Frequency, -1) == 0);
                PatrolMoveNote = (had ? (moved ? "the switch was off, so how often officers patrol is now 0" : "the switch was on, nothing changed") : "no older switch saved")
                                 + ": " + (right ? "PASS" : "FAIL");
            }
        }

        private static bool _patrolNoted;

        /// <summary>The first start's line about the older patrol switch, until the beat patrol writes it (or not, without diagnostics) and takes it.</summary>
        internal static string PatrolMoveNote;

        // The patrol option in PlayerPrefs, under the key the game's own controls use.
        private readonly struct PatrolPrefs : IPatrolStore
        {
            private readonly string _modId;

            public PatrolPrefs(string modId)
            {
                _modId = modId;
            }

            public bool Has(string id) => UnityEngine.PlayerPrefs.HasKey(Key(_modId, id));

            public int Get(string id) => UnityEngine.PlayerPrefs.GetInt(Key(_modId, id), 0);

            public int Get(string id, int fallback) => UnityEngine.PlayerPrefs.GetInt(Key(_modId, id), fallback);

            public void Set(string id, int value) => UnityEngine.PlayerPrefs.SetInt(Key(_modId, id), value);

            public void Clear(string id) => UnityEngine.PlayerPrefs.DeleteKey(Key(_modId, id));
        }

        // The offence options in PlayerPrefs, under the key the game's own controls use.
        private readonly struct OffencePrefs : IOffenceStore
        {
            private readonly string _modId;

            public OffencePrefs(string modId)
            {
                _modId = modId;
            }

            public bool Has(string id) => UnityEngine.PlayerPrefs.HasKey(Key(_modId, id));

            public int Get(string id) => UnityEngine.PlayerPrefs.GetInt(Key(_modId, id), 0);

            public void Set(string id, int value) => UnityEngine.PlayerPrefs.SetInt(Key(_modId, id), value);

            public void Clear(string id) => UnityEngine.PlayerPrefs.DeleteKey(Key(_modId, id));
        }

        /// <summary>
        /// Once per computer (UiOffRules.SwitchOffOnce): the RLO interface saved as on is written off, because 1.0.3 switches it off
        /// for everyone while its screens' faults are mended. Written, so the options page shows it off too. The rule's own mark
        /// keeps every later start away, so a player who switches it on again keeps it on.
        /// </summary>
        private static void SwitchInterfaceOffOnce(string modId)
        {
            if (UiOffRules.SwitchOffOnce(new UiOffPrefs(modId), UiInterfaceId))
            {
                UnityEngine.PlayerPrefs.Save();   // on disk now: a crash before the game quits must not leave the interface on at the next start
            }
        }

        /// <summary>True while the notice of that one switching-off is owed: only to a player whose saved "on" was written off, until it was shown.</summary>
        public static bool InterfaceOffNoticeOwed => _modId != null && UiOffRules.NoticeOwed(new UiOffPrefs(_modId));

        /// <summary>The notice was shown: never again.</summary>
        public static void InterfaceOffNoticeShown()
        {
            if (_modId != null)
            {
                UiOffRules.NoticeShown(new UiOffPrefs(_modId));
                UnityEngine.PlayerPrefs.Save();
            }
        }

        // The interface's switch and the rule's marks in PlayerPrefs, under the key the game's own controls use.
        private readonly struct UiOffPrefs : IUiOffStore
        {
            private readonly string _modId;

            public UiOffPrefs(string modId)
            {
                _modId = modId;
            }

            public bool Has(string id) => UnityEngine.PlayerPrefs.HasKey(Key(_modId, id));

            public int Get(string id) => UnityEngine.PlayerPrefs.GetInt(Key(_modId, id), 0);

            public void Set(string id, int value) => UnityEngine.PlayerPrefs.SetInt(Key(_modId, id), value);
        }

        // The key format the game uses when it saves mod options.
        private static string Key(string modId, string id) => "m:" + modId + ":" + id;

        private static bool Bool(string modId, string id, bool fallback) =>
            UnityEngine.PlayerPrefs.GetInt(Key(modId, id), fallback ? 1 : 0) != 0;

        private static int Int(string modId, string id, int fallback) =>
            UnityEngine.PlayerPrefs.GetInt(Key(modId, id), fallback);
    }
}
