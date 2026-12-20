using System.Globalization;
using System.Text;
using BigAmbitions.Mods;
using Localizor;

namespace RealLifeOverhaul.Meta
{
    /// <summary>
    /// Every feature of the mod, one statement each: all that the options page, the presets, the Guide, the save tools and
    /// the diagnostics switch know of a feature; nothing else in Meta names one. A new feature adds its statement at the end
    /// of <see cref="RegisterAll"/> (or in a static DescribeFeature() of its own class marked [DescribesFeature]); the
    /// statement and its calls are in docs/contributing/adding-things.md.
    /// </summary>
    internal static partial class FeatureList
    {
        public static void RegisterAll()
        {
            RegisterGameplay();
            RegisterTools();
            RegisterLife();
            RegisterEconomy();
            Roommates.RoommateGuide.Register();
            Household.HouseholdGuide.Register();
            Giving.GivingGuide.Register();
            Wealth.WealthGuide.Register();
            Insurance.InsuranceGuide.Register();
            Health.HealthGuide.Register();
            ParkSpaces.SpaceGuide.Register();
            SideJobs.SideJobGuide.Register();
            Economy.Dealership.CarSupplyGuide.Register();
            Suppliers.SupplierGuide.Register();
            RivalsSeen.SeenGuide.Register();
            Dynasty.DynastyGuide.Register();
            Permadeath.PermadeathGuide.Register();
            Faults.FaultGuide.Register();
            Texts.TextsGuide.Register();
            Street.StreetGuide.Register();
            Districts.DistrictGuide.Register();
            Economy.OwnBankGuide.Register();
            Economy.BranchGuide.Register();
            Exchange.ExchangeGuide.Register();
            Economy.BankGrowthGuide.Register();
            EndScaleGuide.Register();
            Rivals.RivalGuide.Register();
            Photos.PhotosGuide.Register();
            Walking.WalkGuide.Register();
            Calendar.CalendarGuide.Register();
            Hustles.HustleGuide.Register();
            Seasons.SeasonGuide.Register();
            Gfx.GraphicsGuide.Register();
            Designs.DesignsGuide.Register();
            Meals.MealsGuide.Register();
            Networking.NetworkGuide.Register();
            Shops.ShopsGuide.Register();
            Goods.GoodsGuide.Register();
            Loyalty.LoyaltyGuide.Register();
            Economy.ColdGuide.Register();
            Outlook.OutlookGuide.Register();
            Population.PopulationGuide.Register();
            Population.PopDemandGuide.Register();
            Sessions.SessionGuide.Register();
            Ui.UiGuide.Register();
            Tech.StudioGuide.Register();
            Flare.FlareCityGuide.Register();
            Flare.FlareGiveGuide.Register();
            Tech.SectorGuide.Register();
            Tech.PartnerGuide.Register();
            Tech.ResearchGuide.Register();
            Economy.LogisticsGuide.Register();
            Parties.PartyGuide.Register();
            Schemes.SchemeGuide.Register();
            Pets.PetGuide.Register();
        }

        private static void RegisterGameplay()
        {
            Features.Add("camera", "reallife_meta_title_camera")
                .Group("reallife_camera_header")
                .About("reallife_guide_camera_about").Help("reallife_guide_camera")
                .Fact("enter_car", () => Guide.Number(NearbyInteraction.VehicleRange))
                .Fact("enter_door", () => Guide.Number(NearbyInteraction.DoorRange))
                .Owns(Settings.CameraEnabledId, Settings.MouseLookId, Settings.MouseSensitivityId, Settings.EnterWithKeyId, Settings.CameraIndoorsId,
                    Settings.CameraPitchId, Settings.CameraDistanceId, Settings.CameraFovId, Settings.CameraHeightId, Settings.CarCameraId,
                    Settings.CarCameraDistanceId, Settings.CameraFollowId)
                .StandsAside(CameraYield.Sentence, Settings.CameraEnabledId, Settings.MouseLookId, Settings.MouseSensitivityId, Settings.CameraIndoorsId,
                    Settings.CameraPitchId, Settings.CameraDistanceId, Settings.CameraFovId, Settings.CameraHeightId, Settings.CarCameraId,
                    Settings.CarCameraDistanceId, Settings.CameraFollowId)
                .Cleanup(() =>
                {
                    ThirdPersonCamera.Focus = null;
                    ThirdPersonCamera.StandAside();   // the figures, the pointer and the bridge back to the game
                    ChaseCamera.LetGo();
                });

            Features.Add("character", "reallife_meta_title_character")
                .Group("reallife_looks_header")
                .About("reallife_guide_character_about").Help("reallife_guide_character")
                .Fact("clothes_colours", () => CharacterCatalogue.Palette.Length.ToString(CultureInfo.InvariantCulture))
                .Fact("clothes_least", () => Guide.Money(CharacterCatalogue.CheapestPiece))
                .Fact("clothes_most", () => Guide.Money(CharacterCatalogue.DearestPiece))
                .Fact("people_most", () => PersonDoubleRules.Most.ToString(CultureInfo.InvariantCulture))
                .Owns(Settings.CharacterHighDetailId, Settings.CharacterHighDetailPeopleId, Settings.CharacterHairId, Settings.CharacterLightingId, Settings.CharacterSkinId,
                    Settings.LampHazeId, Settings.CharacterNewLooksId)
                .Test("reallife_test_hair_say", HairTests.Say)
                .Test("reallife_test_hair_lamp", HairTests.Lamp)
                .Test("reallife_test_hair_streetlamp", HairTests.StreetLamp)
                .Test("reallife_test_hair_switch", HairTests.Switch)
                .Test("reallife_test_hair_search", HairTests.Search)
                .Test("reallife_test_people_cost", PersonDoubles.TestCost)
                .Cleanup(HairTests.Forget)
                .Data("reallife:look_*")
                .Objects("RealLifeOverhaul Character");
            foreach (CharacterCatalogue.Slot slot in CharacterCatalogue.Slots)
            {
                SettingsTable.Declare(slot.OptionId, OptionType.Choice, 0);   // "the game's own"
            }

            Features.Add("citylife", "reallife_meta_title_citylife")
                .Group("reallife_city_header")
                .About("reallife_guide_citylife_about").Help("reallife_guide_citylife")
                .Owns(Settings.CityLifeId, Settings.CityDensityId, Settings.CityWorkersId, Settings.CityEverydayId, Settings.CityInteractionsId)
                .Fact("coffee_price", () => Guide.Money(StallActivity.Price))
                .Fact("city_people", () => CityPeople.MaxPeople.ToString(CultureInfo.InvariantCulture))
                .Fact("city_sites", () => CityLifeDirector.MaxSites.ToString(CultureInfo.InvariantCulture))
                .Fact("city_count", CityActivities)
                .Fact("city_coffee_from", () => CityHour(CityActivity("coffee_cart").From))
                .Fact("city_coffee_to", () => CityHour(CityActivity("coffee_cart").To))
                .Fact("city_hotdog_from", () => CityHour(CityActivity("hot_dog_cart").From))
                .Fact("city_hotdog_to", () => CityHour(CityActivity("hot_dog_cart").To))
                .Fact("city_near", () => Guide.Number(CityLifeDirector.NearRing))
                .Fact("city_far", () => Guide.Number(CityLifeDirector.FarRing))
                .Fact("city_dead_from", () => CityHour(CityLifeDirector.DeadFrom))
                .Fact("city_dead_to", () => CityHour(CityLifeDirector.DeadTo))
                .Fact("city_quiet_until", () => CityHour(CityLifeDirector.QuietUntil))
                .Fact("city_quiet_from", () => CityHour(CityLifeDirector.QuietFrom))
                .Cleanup(() => CityLifeDirector.Instance?.EndAll());

            Features.Add("crime", "reallife_meta_title_crime")
                .Group("reallife_crime_header")
                .About("reallife_guide_crime_about").Help("reallife_guide_crime")
                .Fact("pursuit_far", () => Guide.Number(PoliceAttention.LostDistance))
                .Fact("stop_seconds", () => Guide.Number(PoliceAttention.ComplyWindow))
                .Fact("pursuit_unseen", () => Guide.Number(PursuitSight.OutOfSight))
                .Fact("jaywalk_chance", () => Guide.Percent(CrimeLaw.JaywalkFineChance))
                .Fact("holdup_share", () => Guide.Percent(CrimeRules.HoldUpTillShare))
                .Fact("mug_refused_share", () => Guide.Percent(PlayerMuggingScene.Share * 0.5f))
                .Fact("mug_share", () => Guide.Percent(PlayerMuggingScene.Share))
                .Fact("pick_share", () => Guide.Percent(PlayerPickpocketScene.Share))
                .Fact("crime_reward_most", () => Guide.Money(Prices.At(CrimeRules.RewardMost)))
                .Fact("crime_reward_least", () => Guide.Money(Prices.At(CrimeRules.RewardLeast)))
                .Fact("pick_least", () => Guide.Money(Prices.At(PlayerPickpocketScene.Least)))
                .Fact("pick_most", () => Guide.Money(Prices.At(PlayerPickpocketScene.Most)))
                .Fact("mug_least", () => Guide.Money(Prices.At(PlayerMuggingScene.Least)))
                .Fact("mug_most", () => Guide.Money(Prices.At(PlayerMuggingScene.Most)))
                .Fact("mug_refused_most", () => Guide.Money(Prices.At(PlayerMuggingScene.Most / 2)))
                .Fact("crime_cash_least", () => Guide.Money(Prices.At(CrimeDirector.CashLeast)))
                .Fact("holdup_least", () => Guide.Money(Prices.At(CrimeRules.HoldUpLeast)))
                .Fact("holdup_most", () => Guide.Money(Prices.At(CrimeRules.HoldUpMost)))
                .Fact("breakin_least", () => Guide.Money(Prices.At(OffscreenCrimes.RepairLeast)))
                .Fact("breakin_most", () => Guide.Money(Prices.At(OffscreenCrimes.RepairMost)))
                .Fact("car_repair_most", () => Guide.Money(Prices.At(OffscreenCrimes.CarRepairCap)))
                .Fact("scam_most", () => Guide.Money(Prices.At(OffscreenCrimes.ScamLossMost)))
                .Fact("fine_drunk", () => Guide.Money(CrimeLaw.DrunkDrivingFine))
                .Fact("ride_speed", () => Guide.Number(OffenceRules.FootMost * 3.6f))   // km/h: the speed no walker reaches
                .Owns(Settings.StreetCrimeId)
                .Preset(Settings.CrimeAgainstPlayerId, 0, 1, 1)
                .Preset(Settings.OffenceRedLightId, 0, 1, 1)
                .Preset(Settings.OffenceSpeedingId, 0, 1, 1)
                .Preset(Settings.OffencePavementId, 0, 1, 1)
                .Preset(Settings.OffenceWrongWayId, 0, 1, 1)
                .Preset(Settings.OffenceDrinkId, 0, 1, 1)
                .Preset(Settings.OffenceJaywalkId, 0, 1, 1)
                .Preset(Settings.OffenceCrossRedId, 0, 1, 1)
                .Preset(Settings.OffenceHornId, 0, 1, 1)
                .Preset(Settings.TwoWheelerOffencesId, 0, 1, 1)
                .Fact("two_wheeler_share", () => Guide.Percent(TwoWheelerRules.CycleShare))
                .Preset(Settings.CrimeFrequencyId, 1, 3, 5)
                .Fact("crime_count", () => CrimeCatalogue.All.Length.ToString(CultureInfo.InvariantCulture))
                .Fact("fine_redlight", () => Guide.Money(CrimeLaw.RedLightFine))
                .Fact("fine_speeding", () => Guide.Money(CrimeLaw.SpeedingFine))
                .Fact("fine_reckless", () => Guide.Money(CrimeLaw.RecklessFine))
                .Fact("fine_jaywalk", () => Guide.Money(CrimeLaw.JaywalkFine))
                .Fact("fine_fleeing", () => Guide.Money(CrimeLaw.FleeingFine))
                .Fact("fine_fleeing_step", () => Guide.Money(CrimeLaw.FleeingPerQuarterMinute))
                .Fact("fine_fleeing_most", () => Guide.Money(CrimeLaw.FleeingMost))
                .Fact("fine_wasted_call", () => Guide.Money(CrimeLaw.WastedCallFine))
                .Fact("custody_min", () => CrimeLaw.CustodyHoursMin.ToString(CultureInfo.InvariantCulture))
                .Fact("custody_max", () => CrimeLaw.CustodyHoursMax.ToString(CultureInfo.InvariantCulture))
                .Fact("speed_limit", () => Guide.Number(CrimeLaw.SpeedLimitKmh))
                .Fact("speed_margin", () => Guide.Number(CrimeLaw.SpeedingMarginKmh))
                .Fact("speed_seconds", () => Guide.Number(CrimeLaw.SpeedingSeconds))
                .Fact("speed_gross", () => Guide.Number(CrimeLaw.SpeedingGrossKmh))
                .Fact("seen_redlight", () => Guide.Percent(CrimeLaw.RedLightSeen))
                .Fact("seen_speeding", () => Guide.Percent(CrimeLaw.SpeedingSeen))
                .Fact("seen_reckless", () => Guide.Percent(CrimeLaw.RecklessSeen))
                .Cleanup(CrimeDirector.EndActive);

            Features.Add("driving", "reallife_meta_title_driving")
                .About("reallife_guide_driving_about").Help("reallife_guide_driving")
                .Fact("car_examples", () => CarExamples())
                .Owns(Settings.CarTuningId, Settings.CarTopSpeedId, Settings.CarAccelerationId, Settings.SmoothThrottleId, Settings.SpeedometerId, Settings.AutoSignalsId, Settings.HandlingOtherModsId)
                .Rows("reallife_car_measure")
                .Fact("throttle_rise", () => Guide.Number(CarModel.ThrottleRise))
                .Fact("throttle_fall", () => Guide.Number(CarModel.ThrottleFall))
                .Fact("gentle_throttle", () => Guide.Percent(CarModel.GentleThrottle))
                .Preset(Settings.HandlingId, (int)HandlingLevel.Light, (int)HandlingLevel.Full, (int)HandlingLevel.Heavy)
                .Fact("handling_mass_most", () => Guide.Number(HandlingRules.LevelMass(CarKind.Truck, HandlingLevel.Full, HandlingRules.GameMass) - HandlingRules.GameMass))
                .Fact("handling_brake_rise", () => Guide.Number(HandlingRules.Target(CarKind.Saloon, HandlingLevel.Full, HandlingTuning.Neutral).BrakeRise))
                .Test("reallife_handling_test_say", CarTuning.TestHandling)
                .Cleanup(CarTuning.PutBack);

            Features.Add("jobs", "reallife_meta_title_jobs")
                .Group("reallife_jobs_header")
                .About("reallife_guide_jobs_about").Help("reallife_guide_jobs")
                .Fact("preset_pay_hardcore", () => Features.RuleFor(Settings.JobPayId).Hardcore.ToString(CultureInfo.InvariantCulture) + "%")
                .Fact("preset_pay_relaxed", () => Features.RuleFor(Settings.JobPayId).Relaxed.ToString(CultureInfo.InvariantCulture) + "%")
                .Owns(Settings.JobsId, Settings.JobTaxiEasyId, Settings.JobCartSoundsId, Settings.GigMusicId, Settings.GigMusicOrderId)
                .Rows("reallife_gig_music_folder")   // opens the player's own gig music folder: the player's, not a test
                .Preset(Settings.JobPayId, 125, 100, 80)
                .Data("reallife:jobs", "reallife:job_rental", "reallife:job_live")
                .Contact(JobPhone.ContactId)
                .Objects("RealLifeOverhaul Shift Card")
                .Fact("vendor_quick", () => Guide.Number(VendorJob.QuickTip))
                .Fact("vendor_wrong", () => Guide.Number(VendorJob.WrongCost))
                .Fact("vendor_patience", () => Guide.Number(VendorJob.Patience))
                .Fact("vendor_abandon", () => Guide.Number(VendorJob.AbandonAfter))
                .Fact("vendor_minutes_each", () => ShiftRates.Minutes(JobCatalogue.Find(JobCatalogue.Vendor)).ToString(CultureInfo.InvariantCulture))
                .Fact("vendor_skip_share", () => Guide.Percent(ShiftRates.Share))
                .Fact("skip_share", () => Guide.Percent(ShiftRates.Share))
                .Fact("skip_minutes_flyers", () => ShiftRates.Minutes(JobCatalogue.Find(JobCatalogue.Flyers)).ToString(CultureInfo.InvariantCulture))
                .Fact("skip_minutes_cleaner", () => ShiftRates.Minutes(JobCatalogue.Find(JobCatalogue.Cleaner)).ToString(CultureInfo.InvariantCulture))
                .Fact("skip_minutes_stocker", () => ShiftRates.Minutes(JobCatalogue.Find(JobCatalogue.Stocker)).ToString(CultureInfo.InvariantCulture))
                .Fact("skip_minutes_busker", () => ShiftRates.Minutes(JobCatalogue.Find(JobCatalogue.Busker)).ToString(CultureInfo.InvariantCulture))
                .Fact("busker_abandon", () => Guide.Number(BuskerJob.AbandonAfter))
                .Fact("gig_music_files", () => Guide.Number(GigMusicRules.MostFiles))
                .Fact("gig_music_megabytes", () => Guide.Number(GigMusicRules.MostMegabytes))
                .Fact("gig_music_effect_files", () => Guide.Number(GigMusicRules.MostEffectFiles))
                .Fact("gig_music_effect_kb", () => Guide.Number(GigMusicRules.MostEffectKilobytes))
                .Fact("gig_music_effect_seconds", () => Guide.Number(GigMusicRules.MostEffectSeconds))
                .Fact("gig_music_types", GigMusicRules.TypesText)
                .Fact("busker_average", () => Guide.Percent(BuskerJob.AveragePlay))
                .Fact("taxi_misses", () => TaxiJob.MissesAllowed.ToString(CultureInfo.InvariantCulture))
                .Fact("vendor_hawk_within", () => Guide.Number(VendorJob.HawkWithin))
                .Fact("vendor_hawk_extra", () => VendorJob.HawkExtraMost.ToString(CultureInfo.InvariantCulture))
                .Fact("vendor_hawk_cooldown", () => Guide.Number(VendorJob.HawkCooldown))
                .Fact("vendor_hawk_fade", () => Guide.Number(VendorJob.HawkHeatFade))
                .Fact("job_table", JobTable)
                .Fact("job_van_fee", () => Guide.Money(JobRental.DailyFee))
                .Fact("job_truck_fee", () => Guide.Money(JobRental.TruckFee))
                .Fact("job_heavy_time", () => Guide.Percent(HeavyRules.LoadTime - 1f))
                .Fact("job_owner_cut", () => Guide.Percent(1f - CareerCatalogue.OwnerFactor(1)))
                .Fact("job_owner_floor", () => Guide.Percent(CareerCatalogue.OwnerFactor(1000)))
                .Fact("job_cart_wait", () => Guide.Number(CartQueueRules.WaitMost))
                .Fact("gig_set_level", () => CareerCatalogue.GigNeedsLevel.ToString(CultureInfo.InvariantCulture))
                .Fact("gig_set_tips", () => Guide.Percent(CareerCatalogue.GigTipFactor - 1f))
                .Fact("job_levels", () => JobCatalogue.MaxLevel.ToString(CultureInfo.InvariantCulture))
                .Fact("job_daily_shifts", () => JobCatalogue.DailyShifts.ToString(CultureInfo.InvariantCulture))
                .Fact("job_level_bonus", () => Guide.Percent(JobCatalogue.LevelBonus))
                .Fact("job_reference_level", () => JobCatalogue.ReferenceLevel.ToString(CultureInfo.InvariantCulture))
                .Fact("job_strikes", () => JobCatalogue.StrikesToSack.ToString(CultureInfo.InvariantCulture))
                .Fact("job_sacked_days", () => JobCatalogue.SackedDays.ToString(CultureInfo.InvariantCulture))
                .Fact("job_clean_days", () => JobCatalogue.CleanDays.ToString(CultureInfo.InvariantCulture))
                .Fact("job_min_energy", () => Guide.Number(JobCatalogue.MinEnergy))
                .Fact("job_energy_floor", () => Guide.Number(JobDirector.EnergyFloor))
                .Fact("job_stop_cut", () => Guide.Percent(JobCatalogue.PoliceStopCut))
                .Fact("job_crash_cut", () => Guide.Percent(JobCatalogue.CrashCut))
                .Fact("gig_client_low", () => Guide.Percent(GigOffers.ClientLow))
                .Fact("gig_client_high", () => Guide.Percent(GigOffers.ClientHigh))
                .Fact("gig_busy_fee", () => Guide.Percent(GigOffers.BusyFee))
                .Fact("gig_normal_fee", () => Guide.Percent(GigOffers.NormalFee(JobCatalogue.All.Length)))
                .Fact("gig_busy_per_day", () => Guide.Number(GigOffers.BusyPerDay))
                .Fact("gig_closed_per_day", () => Guide.Number(GigOffers.ClosedPerDay))
                .Fact("gig_quiet", () => Guide.Percent(GigOffers.QuietCrowd))
                .Fact("gig_rush", () => Guide.Percent(GigOffers.RushCrowd))
                .Fact("gig_tipper_chance", () => Guide.Percent(GigOffers.TipperChance))
                .Fact("gig_tipper_low", () => Guide.Number(GigOffers.TipperLow))
                .Fact("gig_tipper_high", () => Guide.Number(GigOffers.TipperHigh))
                .Fact("gig_speed_chance", () => Guide.Percent(GigOffers.SpeedChance))
                .Fact("gig_speed_low", () => Guide.Number(GigOffers.SpeedLow))
                .Fact("gig_speed_high", () => Guide.Number(GigOffers.SpeedHigh))
                .Fact("gig_speed_time", () => Guide.Percent(GigOffers.SpeedTime))
                .Fact("gig_redo_chance", () => Guide.Percent(GigOffers.RedoChance))
                .Fact("gig_rain_pay", () => Guide.Percent(GigOffers.RainPay - 1f))
                .Fact("gig_storm_pay", () => Guide.Percent(GigOffers.StormPay - 1f))
                .Fact("gig_spell_pay", () => Guide.Percent(GigOffers.HeatPay - 1f))
                .Fact("gig_ice_pay", () => Guide.Percent(GigOffers.IcePay - 1f))
                .Cleanup(() =>
                {
                    JobDirector.Instance?.Quit();   // the shift ends, its people and props go back, a hired van is handed in
                })
                // Read from the (now empty) save here, not through the director: its own reload would forget a van still out.
                .ResetData(() => JobState.Load(SaveGameManager.Current.modData, TimeHelper.CurrentDay))
                .Repair(JobPhone.Setup);

            Features.Add("life", "reallife_meta_title_life")
                .Group("reallife_life_header")
                .About("reallife_guide_life_about").Help("reallife_guide_life")
                .Owns(Settings.LifeEventsId)
                .Preset(Settings.EventFrequencyId, 4, 6, 8)
                .Test("reallife_test_event", "reallife_moods_test")
                .Test("reallife_test_event_fridge")
                .Data("reallife:sick_until", "reallife:friend_day", "reallife:mom_day", "reallife:mom_gift_day", "reallife:modifiers",
                    "reallife:seen_events", "reallife:pending_fine", "reallife:pending_fine_due")
                .Objects("RealLifeOverhaul Crosshair")
                .Fact("life_count", () => LifeEventCatalogue.All.Length.ToString(CultureInfo.InvariantCulture))
                .Fact("doctor_fee", () => Guide.Money(LifeEvents.DoctorFee))
                .Fact("ambulance_fee", () => Guide.Money(LifeEvents.AmbulanceFee))
                .Fact("tow_fee", () => Guide.Money(VehicleTow.Fee))
                .Cleanup(() =>
                {
                    LifeEvents.Instance?.Cure(null);   // the cold and its drain on energy end; no toast
                })
                .ResetData(() =>
                {
                    ModState.ClearPendingFine();
                    ModState.Reset();   // LifeEvents reads the (now empty) save again on its next frame
                })
                .Repair(() => ModState.RepairModifiers());

            Features.Add("people", "reallife_meta_title_people")
                .About("reallife_guide_people_about").Help("reallife_guide_people")
                .Owns(Settings.PeopleId, Settings.PoliceCapsId)
                .StandsAside(GoingPublic.TrafficSentence, Settings.PolicePresenceId, Settings.PatrolFrequencyId)   // their patrol cars are the traffic's
                .Preset(Settings.PolicePresenceId, 4, 6, 8)
                .Preset(Settings.PatrolFrequencyId, 2, 4, 6)
                .Fact("pool_people", () => ActorPool.MaxActors.ToString(CultureInfo.InvariantCulture))
                .Fact("pool_presence", () => ActorPool.MaxPresence.ToString(CultureInfo.InvariantCulture))
                .Fact("people_sight_foot", () => Guide.Number(PlayerOffences.OfficerSight))
                .Fact("people_sight_wheel", () => Guide.Number(PoliceAttention.OfficerSight))
                .Fact("people_help_m", () => Guide.Number(TrafficAccidents.HelpDistance))
                .Cleanup(() =>
                {
                    // Last: by now every scene has given its people back, and whoever is still out is sent in.
                    Stretcher.PutAwayShared();
                    ActorPool.Instance?.ReleaseAll();
                }, 100);

            Features.Add("phone", "reallife_meta_title_phone")
                .About("reallife_guide_phone_about").Help("reallife_guide_phone")
                .Owns(Settings.PhoneContactsId, Settings.PhoneContactGroupsId, Settings.PhoneSkinId, Settings.NoticeLookId)
                .Owns(Settings.NoticeShowRoadId, Settings.NoticeShowMoneyId, Settings.NoticeShowPropertyId, Settings.NoticeShowWorkId, Settings.NoticeShowBusinessId,
                    Settings.NoticeShowTechId, Settings.NoticeShowNewsId, Settings.NoticeShowPeopleId, Settings.NoticeShowOtherId)
                .NeedsReload(Settings.PhoneContactsId)
                .Contact("reallife-911", "reallife-doctor", "reallife-friend", "reallife-mom")
                .Test("reallife_contacts_test_pictures", "reallife_contacts_test_redraw", "reallife_contacts_test_groups", "reallife_test_notice_look",
                    "reallife_test_notice_mute")
                .Repair(() =>
                {
                    PhoneContacts.Setup();
                    ContactGroupsGame.Install();   // after the contacts are put back, each in its group
                });

            Features.Add("firstdays", "reallife_meta_title_firstdays")
                .Owns(Settings.FirstDaysHintsId);

            Features.Add("phonefolders", "reallife_meta_title_phonefolders")
                .About("reallife_guide_phonefolders_about").Help("reallife_guide_phonefolders")
                .Owns(Settings.PhoneFoldersId)
                .Fact("phone_dock", () => Whole(GameUi.PhoneLayoutRules.DockMost))
                .Fact("phone_folder_count", () => Whole(GameUi.PhoneLayoutRules.FolderCount))
                .Fact("phone_banks_most", () => Whole(RealLifeOverhaul.Economy.BankRules.AppsMost))
                .Rows("reallife_phone_layout_reset", "reallife_windows_reset", "reallife_apps_reset")   // every app back in its folder, every moved window back: the player's, not a test
                .Test("reallife_phone_test_check", "reallife_phone_test_folder", "reallife_leftpane_test");

            Features.Add("ragdoll", "reallife_meta_title_ragdoll")
                .Cleanup(() => PlayerKnockdown.StopAll())
                .About("reallife_guide_ragdoll_about").Help("reallife_guide_ragdoll")
                .Fact("fine_cash_share", () => Guide.Percent(JusticeLaw.FineShareOfCash))
                .Fact("knock_hospital", () => Guide.Number((float)System.Math.Round(PlayerKnockdown.HospitalSpeed * 3.6f)))
                .Fact("knock_injury", () => Guide.Number((float)System.Math.Round(PlayerKnockdown.InjurySpeed * 3.6f)))
                .Fact("hit_deadly", () => Guide.Number((float)System.Math.Round(PedestrianIncidents.DeadlySpeed * 3.6f)))
                .Fact("hit_injury", () => Guide.Number((float)System.Math.Round(PedestrianIncidents.InjurySpeed * 3.6f)))
                .Fact("hit_knock", () => Guide.Number((float)System.Math.Round(PedestrianIncidents.KnockSpeed * 3.6f)))
                .Fact("roadside_least", () => Guide.Money(JusticeLaw.FineFloor))
                .Owns(Settings.RagdollsId)
                .Preset(Settings.PlayerKnockdownId, 0, 1, 1)
                .Preset(Settings.PedestrianIncidentsId, 0, 1, 1)
                .Test("reallife_test_ragdoll", "reallife_test_ped_incident")
                .Fact("ragdoll_max", () => RagdollSystem.MaxActive.ToString(CultureInfo.InvariantCulture))
                .Fact("ragdoll_still", () => RagdollSystem.MaxStill.ToString(CultureInfo.InvariantCulture));

            Features.Add("traffic", "reallife_meta_title_traffic")
                .About("reallife_guide_traffic_about").Help("reallife_guide_traffic")
                .Fact("ped_share", () => Guide.Percent(StreetRules.PeopleShare))
                .Fact("law_hitrun_most", () => Law.LawBook.Of(Law.Charge.HitAndRun).HoursMax.ToString(CultureInfo.InvariantCulture))
                .Fact("law_hitrun_least", () => Law.LawBook.Of(Law.Charge.HitAndRun).HoursMin.ToString(CultureInfo.InvariantCulture))
                .Fact("pursuit_stock", () => Guide.Number((float)System.Math.Round(PursuitPace.Stock * 3.6f)))
                .Fact("crash_stop_seconds", () => Guide.Number(PolicePursuit.StopWindow))
                .Fact("crash_from", () => Guide.Number((float)System.Math.Round(CrashConsequences.LiabilitySpeed * 3.6f)))
                .Fact("crash_least", () => Guide.Money(Prices.At(CrashConsequences.LiabilityLeast)))
                .Fact("crash_most", () => Guide.Money(Prices.At(CrashConsequences.LiabilityMost)))
                .Owns(Settings.TrafficAccidentsId, Settings.AccidentNoticesId, Settings.AccidentMarkerId, Settings.TowTrucksId, Settings.SirenId, Settings.PoliceId)
                .StandsAside(GoingPublic.TrafficSentence, Settings.TrafficAccidentsId, Settings.AccidentFrequencyId, Settings.TowTrucksId,
                    Settings.PoliceId, Settings.PolicePursuitId, Settings.SirenId)
                .Preset(Settings.AccidentFrequencyId, 1, 3, 4)
                .Fact("accident_hours", () => AccidentHours(StreetRules.DefaultFrequency))
                .Fact("accident_hours_now", () => AccidentHours(Settings.AccidentFrequency))
                .Fact("accident_hours_least", () => AccidentHours(1))
                .Fact("accident_hours_most", () => AccidentHours(10))
                .Preset(Settings.CrashConsequencesId, 0, 1, 1)
                .Preset(Settings.TwoWheelerCrashesId, 0, 1, 1)
                .Fact("two_wheeler_injury", () => Guide.Number((float)System.Math.Round(TwoWheelerRules.InjuryFrom(Wheels.Scooter) * 3.6f)))
                .Preset(Settings.PolicePursuitId, 0, 1, 1)
                .Test("reallife_test_accident", "reallife_test_accident_minor", "reallife_test_accident_moderate", "reallife_test_accident_severe", "reallife_test_tow_truck",
                    "reallife_test_wave_through", "reallife_test_crash_two_wheeler", "reallife_test_traffic_mend")
                .Fact("fine_caught", () => Guide.Money(PolicePursuit.CaughtFine))
                .Fact("fine_escaped", () => Guide.Money(PolicePursuit.EscapedFine))
                .Fact("fine_injury", () => Guide.Money(PolicePursuit.InjuryFine))
                .Fact("fine_death", () => Guide.Money(PolicePursuit.DeathFine))
                .Fact("fine_injury_run", () => Guide.Money(PolicePursuit.InjuryRunFine))
                .Fact("fine_death_run", () => Guide.Money(PolicePursuit.DeathRunFine))
                .Fact("fine_injury_escaped", () => Guide.Money(PolicePursuit.InjuryEscapedFine))
                .Fact("fine_death_escaped", () => Guide.Money(PolicePursuit.DeathEscapedFine))
                .Fact("pursuit_least", () => Guide.Number(PursuitPace.LeastKmh))
                .Fact("pursuit_most", () => Guide.Number(PursuitPace.MostKmh))
                .Fact("pursuit_backup", () => Guide.Number(PursuitPace.BackupAfter))
                .Cleanup(() =>
                {
                    TrafficAccidents.EndActive();   // roads open again, wrecks and units back to traffic, the cordon put away
                    SceneObstacles.Clear();
                }, 10);

            Features.Add("streets", "reallife_meta_title_streets")
                .About("reallife_guide_streets_about").Help("reallife_guide_streets")
                .Fact("horn_warned_minutes", () => Guide.Number(StreetRules.WarnedFor / 60f))
                .Fact("horn_warn_seconds", () => Guide.Number(StreetRules.RageWindow))
                .Fact("horn_warn_blasts", () => StreetRules.RagesForWarning.ToString(CultureInfo.InvariantCulture))
                .Owns(Settings.HornReactionsId, Settings.NaturalAccidentsId, Settings.SolidStreetsId, Settings.CityDriversId)
                .StandsAside(GoingPublic.TrafficSentence, Settings.HornReactionsId, Settings.NaturalAccidentsId, Settings.SolidStreetsId, Settings.CityDriversId)
                .Test("reallife_test_streets_speeder", "reallife_test_streets_redlight", "reallife_test_streets_drunk", "reallife_test_streets_jaywalker",
                    "reallife_test_streets_hit", "reallife_test_streets_crash", "reallife_test_streets_patrol",
                    "reallife_test_solid_room", "reallife_test_solid_close", "reallife_test_solid_dawdle", "reallife_test_solid_late",
                    "reallife_test_solid_crowd", "reallife_test_solid_senses", "reallife_test_drivers_park", "reallife_test_drivers_letout")
                .Fact("drivers_gap", () => Guide.Number(DriverRules.PlayerTime))
                .Fact("drivers_room", () => Guide.Number(DriverRules.ParkRoom))
                .Fact("drivers_letout", () => Guide.Number(DriverRules.LetOutBack))
                .Fact("drivers_hold", () => Guide.Number(DriverRules.HoldMost))
                .Fact("horn_reach", () => Guide.Number(StreetRules.HornReach))
                .Fact("horn_most", () => Guide.Number(StreetRules.HornMost))
                .Fact("horn_officer", () => Guide.Number(StreetRules.OfficerWithin))
                .Fact("horn_fine", () => Guide.Money(CrimeLaw.HornFine))
                .Fact("reckless_least", () => Guide.Number(StreetRules.LastsLeast))
                .Fact("reckless_most", () => Guide.Number(StreetRules.LastsMost))
                .Fact("crash_minor", () => Guide.Number((float)System.Math.Round(StreetRules.MinorBelow * 3.6f)))
                .Fact("crash_severe", () => Guide.Number((float)System.Math.Round(StreetRules.SevereFrom * 3.6f)))
                .Fact("solid_horn", () => Guide.Number(SolidRules.HornEvery))
                .Fact("solid_hold", () => Guide.Number(SolidRules.HoldMost))
                .Cleanup(() =>
                {
                    // Before the accident scene's own cleanup: the car, the patrol car and whoever was in the road are given back first.
                    SolidStreets.Instance?.ReleaseAll("the options page's cleanup");
                    CityDrivers.Instance?.ReleaseAll("the options page's cleanup");
                    RecklessDrivers.Instance?.EndNow("the options page's cleanup");
                    HornReactions.Instance?.ReleaseAll("the options page's cleanup");
                }, 5);

            Features.Add("crossing_signals", "reallife_meta_title_crossing_signals")
                .About("reallife_guide_crossing_signals_about").Help("reallife_guide_crossing_signals")
                .Owns(Settings.CrossingSignalsId)
                .Test("reallife_test_signals_change", Signals.PedSignals.TestChange)
                .Test("reallife_test_signals_near", Signals.PedSignals.TestNear)
                .Fact("signals_seen", () => Guide.Number(Signals.PedSignalRules.SeenAt(Settings.LodReach)))
                .Fact("signals_seen_full", () => Guide.Number(Signals.PedSignalRules.SeenAt(RenderLevelRules.Game)))
                .Fact("signals_seen_least", () => Guide.Number(Signals.PedSignalRules.SeenAt(RenderLevelRules.Least)))
                .Fact("signals_stuck", () => Guide.Number(LampLedger.StuckAfter))
                .Cleanup(Signals.PedSignals.CleanUp)
                .ResetData(Signals.PedSignals.OptionChanged);   // nothing of theirs is in the save, but the clean-up before this put them out, and the mod goes on

            Features.Add("visuals", "reallife_meta_title_visuals")
                .Group("reallife_visuals_header")
                .About("reallife_guide_visuals_about").Help("reallife_guide_visuals")
                .Owns(Settings.VisualsEnabledId, Settings.SaturationId, Settings.ContrastId, Settings.BloomId, Settings.DetailId);
        }

        private static void RegisterTools()
        {
            Features.Add("keys", "reallife_meta_title_keys")
                .Group("reallife_keys_header")
                .About("reallife_guide_keys_about").Help("reallife_guide_keys");

            Features.Add("performance", "reallife_meta_title_performance")
                .Group("reallife_perf_header")
                .About("reallife_guide_performance_about").Help("reallife_guide_performance")
                .Owns(Settings.ShadowReachId, Settings.ShadowCascadesId, Settings.LodReachId)
                .Test("reallife_perf_test_session", SessionWatch.TestSay)
                .Test("reallife_perf_test_daywarm", DayWarm.TestNow)
                .Test("reallife_perf_test_bizman", BizPace.BizPaceTest.Run)
                .Fact("perf_warm_after", () => Guide.Number(DayWarm.StartAfter))
                .Fact("session_long_ms", () => Guide.Number(SessionWatch.LongFrame * 1000f))
                .Fact("session_long_most", () => Whole(SessionWatch.LongFramesPerMinute))
                .Fact("perf_sky_seconds", () => Guide.Number(SkyThrottle.Seconds))
                .Fact("perf_far_km", () => Guide.Number(FarDistricts.HoldBeyond / 1000f))
                .Fact("perf_cull_m", () => Guide.Number(CullRules.FarBand))
                .Fact("perf_textures_share", () => Guide.Percent(TexturesWhole.Share))
                .Fact("perf_arm_seconds", () => Guide.Number(PerfDirector.ArmAfter))
                .Fact("render_least", () => Guide.Number(RenderLevelRules.Least) + "%");
            foreach (PerfTweak tweak in PerfTweaks.All)
            {
                if (!tweak.Trial && !tweak.BySetting)
                {
                    SettingsTable.Declare("perf_" + tweak.Id, OptionType.Toggle, tweak.DefaultOn ? 1 : 0);
                }
            }
            SettingsTable.Declare("perf_step_timing", OptionType.Toggle, 1);

            Features.Add("savetools", "reallife_meta_title_savetools")
                .About("reallife_guide_savetools_about").Help("reallife_guide_savetools")
                .Row(new ButtonOption("reallife_meta_remove_button", SaveTools.AskPrepare))
                .Row(new ButtonOption("reallife_meta_resetdata_button", SaveTools.AskReset))
                .Row(new ButtonOption("reallife_meta_repair_button", SaveTools.Repair))
                .Data(SaveTools.VersionKey, SaveTools.DevelopmentVersionKey, CompanionSnapshot.Key)
                .Data(DistrictSave.DistrictSaveStore.Key, DistrictSave.DistrictSaveStore.UnreadKey)   // the records of the mod's places (Scripts/DistrictSave)
                .Test("reallife_test_district_save", DistrictSave.DistrictSaveDirector.Test)
                .Test("reallife_staff_test", StaffGuide.Test)
                .Contact(GuideContact.ContactId)
                .Repair(() => GuideContact.Setup());

            Features.Add("diagnostics", "reallife_meta_title_diagnostics")
                .About("reallife_guide_diagnostics_about").Help("reallife_guide_diagnostics")
                .Row(new ToggleOption(Settings.DevDiagnosticsId, "reallife_meta_dev_diagnostics", false, on =>
                {
                    Settings.DevDiagnostics = on;
                    Dev.Apply();
                }))
                .Row(new ToggleOption(Settings.ShowTestToolsId, "reallife_meta_show_tests", false, on =>
                {
                    Settings.ShowTestTools = on;
                    OptionsLayout.ApplyAll();
                }))
                .Row(new ButtonOption("reallife_meta_check_button", OptionsLayout.CheckSetup))
                .Fact("game_build", () => Whole(GameBuild.MadeFor))
                .Fact("options_groups", () => Whole(OptionsTree.Groups.Length))
                .Fact("bug_reports_kept", () => Whole(BugReportRules.KeepReports))
                .Test("reallife_test_block_say", BlockTests.Say)
                .Test("reallife_test_guard_fault", Guard.TestFault)
                .Test("reallife_maptrees_test")
                .Test("reallife_test_build_notice", GameBuild.TestNotice)
                .Test("reallife_test_build_box", GameConfirm.TestOwnBox)
                .Test("reallife_floors_test_place", Floors.FloorsDirector.TestPlace)
                .Diagnostic(KeyAction.PerfProbe, KeyAction.PerfBench, KeyAction.CharacterReport);

            Features.Add("multiplayer", "reallife_meta_title_multiplayer")
                .About("reallife_guide_multiplayer_about").Help("reallife_guide_multiplayer")
                .Fact("session", GoingPublic.Words)
                .Fact("city", SharedCity.Words)
                .Row(new ButtonOption("reallife_gp_tell_button", GoingPublic.Tell))
                .Row(new ButtonOption("reallife_gp_city_button", SharedCity.Tell))
                .Test("reallife_test_gp_pretend", GoingPublic.TestPretend)
                .Test("reallife_test_gp_record", SharedCity.TestRecord)
                .Test("reallife_test_gp_apply", SharedCity.TestApply);

            Features.Add("tests", "reallife_meta_title_tests")
                .Owns(Settings.HandlingSoftnessId, Settings.HandlingBounceId, Settings.HandlingRollId, Settings.HandlingGripId, Settings.HandlingSteeringId,
                    Settings.HandlingBrakesId)   // the driven car's handling tuned live, its figures written to the log (Driving/CarTuning.TuningChanged)
                .Present(Settings.HandlingSoftnessId, () => Settings.ShowTestTools)
                .Present(Settings.HandlingBounceId, () => Settings.ShowTestTools)
                .Present(Settings.HandlingRollId, () => Settings.ShowTestTools)
                .Present(Settings.HandlingGripId, () => Settings.ShowTestTools)
                .Present(Settings.HandlingSteeringId, () => Settings.ShowTestTools)
                .Present(Settings.HandlingBrakesId, () => Settings.ShowTestTools);
        }

        // Game hours of street time between two accidents near the player at a setting of the option, at the day's average hour in fair weather.
        private static string AccidentHours(int frequency)
        {
            float perDay = StreetRules.PerDay(frequency < 1 ? 1 : frequency);
            float hours = perDay > 0f ? 24f / perDay : 0f;
            return Guide.Number(hours >= 10f ? (float)System.Math.Round(hours) : (float)System.Math.Round(hours * 10f) / 10f);
        }

        private static string Whole(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string MarketsTime(int minute)
        {
            return (minute / 60).GetFormattedTime(minute % 60);
        }

        // The different activities of city life: two entries that share a name (the umbrella walkers, alone or two) are one.
        private static string CityActivities()
        {
            int n = 0;
            for (int i = 0; i < CityCatalogue.All.Length; i++)
            {
                bool seen = false;
                for (int k = 0; k < i && !seen; k++)
                {
                    seen = CityCatalogue.All[k].Name == CityCatalogue.All[i].Name;
                }
                n += seen ? 0 : 1;
            }
            return n.ToString(CultureInfo.InvariantCulture);
        }

        private static CityEntry CityActivity(string id) => System.Array.Find(CityCatalogue.All, e => e.Id == id);

        // An hour of city life's day as a time, past midnight as the next day's (26 is 02:00).
        private static string CityHour(int hour) => (hour % 24).GetFormattedTime(0);

        // The driving page's examples: each car's 0 to 100 km/h time and top speed from the table the car is tuned by, named as the game names it.
        private static readonly string[] ExampleCars =
        {
            "honzamimic", "vordtiaravic", "bima320", "mersaidis500", "vordpony", "ferdinand112", "anselmoaf90", "umcnunavut", "umcdesert", "freighttruckt1"
        };

        private static string CarExamples()
        {
            var text = new StringBuilder();
            foreach (string car in ExampleCars)
            {
                CarSpec spec = CarCatalogue.For(car, default(CarTraits));
                if (text.Length > 0)
                {
                    text.Append("; ");
                }
                text.Append(("ba:vehicletype_" + car).GetLocalization()).Append(' ').Append(Guide.Number(spec.Seconds)).Append(" s, ").Append(Guide.Number(spec.TopKmh));
            }
            return text.ToString();
        }

        // One line per job, from the catalogue the jobs themselves pay by.
        private static string JobTable()
        {
            var text = new StringBuilder();
            foreach (JobDef job in JobCatalogue.All)
            {
                // The busker's "pay" is only what the tips are worked out from.
                text.Append("- ").Append((job.Id == JobCatalogue.Busker ? "reallife_guide_job_row_tips" : "reallife_guide_job_row").GetLocalization()
                    .Replace("{name}", job.NameKey.GetLocalization())
                    .Replace("{pay}", Guide.Money(job.UnitPay))
                    .Replace("{metre}", job.PayPerMetre > 0f
                        ? "reallife_guide_job_metre".GetLocalization().Replace("{amount}", Guide.Money(job.PayPerMetre * 100f))
                        : string.Empty)
                    .Replace("{size}", job.ShiftUnits <= 0 ? string.Empty : "reallife_guide_job_size".GetLocalization()
                        .Replace("{low}", (job.ShiftUnits - job.UnitsSpread).ToString(CultureInfo.InvariantCulture))
                        .Replace("{high}", (job.ShiftUnits + job.UnitsSpread).ToString(CultureInfo.InvariantCulture)))
                    .Replace("{daily}", job.DailyUnits.ToString(CultureInfo.InvariantCulture))
                    .Replace("{level}", job.UnitsPerLevel.ToString(CultureInfo.InvariantCulture)));
                if ((job.Needs & JobNeed.Car) != 0)
                {
                    text.Append("reallife_guide_job_need_car".GetLocalization());
                }
                if ((job.Needs & JobNeed.Reference) != 0)
                {
                    text.Append("reallife_guide_job_need_reference".GetLocalization());
                }
                if ((job.Needs & JobNeed.CleanRecord) != 0)
                {
                    text.Append("reallife_guide_job_need_clean".GetLocalization());
                }
                text.Append('\n');
            }
            return text.ToString();
        }
    }
}
