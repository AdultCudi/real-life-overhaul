using System;
using System.Globalization;
using System.Text;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The figures the Guide's tech pages print, each {name} filled from the catalogues, worked out when its page opens.</summary>
    public static class TechGuide
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // The end game's scale the figures are given at: all of it with its option on, none off.
        private static int Scale => Settings.EndScale ? EndScaleRules.Full : 0;

        public static void AddPeopleFacts(Feature f)
        {
            f.Fact("talent_roles", Roles)
                .Fact("talent_levels", Levels)
                .Fact("talent_mentor", () => Whole(TalentCatalogue.MentorBonus / 10) + "%")
                .Fact("talent_mentees", () => Whole(TalentCatalogue.MentorsEach))
                .Fact("talent_long", () => Whole(TalentCatalogue.BurnoutLong))
                .Fact("talent_reviews", () => Whole(TalentCatalogue.ReviewsAYear))
                .Fact("talent_rating", () => Whole(TalentCatalogue.PromoteRating))
                .Fact("talent_promote_pay", () => Bp(TalentCatalogue.PromotePayBp))
                .Fact("talent_ask", () => Bp(TalentCatalogue.ReviewRiseBp))
                .Fact("talent_ask_top", () => Bp(TalentCatalogue.ReviewRiseBp * 2))
                .Fact("talent_ask_days", () => Whole(TalentCatalogue.AskDays))
                .Fact("talent_promote_days", () => Whole(TalentCatalogue.Scaled(TalentCatalogue.PromoteDaysInLevel, GameCalendar.DaysPerYear)))
                .Fact("talent_probation", () => Whole(TalentCatalogue.Scaled(TalentCatalogue.ProbationDays, GameCalendar.DaysPerYear)))
                .Fact("talent_probation_notice", () => Whole(TalentCatalogue.ProbationNotice))
                .Fact("talent_notice", () => Whole(TalentCatalogue.NoticePerYear))
                .Fact("talent_notice_most", () => Whole(TalentCatalogue.NoticeMost))
                .Fact("talent_severance", () => Whole(TalentCatalogue.SeveranceWeeksPerYear))
                .Fact("talent_severance_least", () => Whole(TalentCatalogue.SeveranceLeastWeeks))
                .Fact("talent_low_runs", () => Whole(TalentCatalogue.LowRatingsToGo))
                .Fact("talent_clause", () => Bp(TalentCatalogue.NonCompeteBp))
                .Fact("talent_clause_poach", () => Whole(100 - TalentCatalogue.NonCompetePoach / 10) + "%")
                .Fact("talent_poach_premium", () => Bp(TalentCatalogue.PoachPremiumBp))
                .Fact("talent_poach_days", () => Whole(TalentCatalogue.PoachAnswerDays))
                .Fact("talent_course_days", () => Whole(TalentCatalogue.CourseDays))
                .Fact("talent_course_gain", () => Whole(TalentCatalogue.CourseGain))
                .Fact("talent_exam_pass", () => Whole(TalentCatalogue.ExamPassBase) + "%")
                .Fact("talent_rise_days", () => Whole(WageRules.PeriodDays))
                .Fact("talent_wage_cap", () => (WageRules.CapBp / 10000f).ToString("0.#", Inv))
                .Fact("talent_degree_days", () => Whole(TalentCatalogue.Scaled(TalentCatalogue.DegreeDays, GameCalendar.DaysPerYear)))
                .Fact("talent_degree_gain", () => Whole(TalentCatalogue.DegreeGain))
                .Fact("talent_certs", Certs)
                .Fact("mgr_rise", () => Bp(FirmManagerCatalogue.RiseBp))
                .Fact("mgr_own", () => Mille(1000 - FirmManagerCatalogue.OwnWorkShare))
                .Fact("mgr_sees", () => Whole(FirmManagerCatalogue.SeesThroughAt))
                .Fact("mgr_targets", () => Whole(FirmManagerCatalogue.TargetsMost))
                .Fact("mgr_vacancy", () => Whole(FirmManagerCatalogue.VacancyDays))
                .Fact("mgr_ceiling", () => Bp(FirmManagerCatalogue.RaiseCeilingBp))
                .Fact("mgr_report", () => Whole(FirmManagerCatalogue.ReportDays));
        }

        public static void AddSectorFacts(Feature f)
        {
            f.Fact("tech_segments", Segments)
                .Fact("tech_design_boost", () => Mille(FirmsCatalogue.DesignAppealMost))
                .Fact("tech_product_boost", () => Mille(FirmsCatalogue.ProductBoostMost))
                .Fact("tech_selling_boost", () => Mille(FirmsCatalogue.SellingBoostMost))
                .Fact("tech_support_consumer", () => SupportFor(Segment.Consumer))
                .Fact("tech_support_business", () => SupportFor(Segment.Business))
                .Fact("tech_support_enterprise", () => SupportFor(Segment.Enterprise))
                .Fact("tech_features_share", () => Mille(FirmsCatalogue.FocusSplit[(int)Focus.Balanced][0]))
                .Fact("tech_features_share_top", () => Mille(FirmsCatalogue.FocusSplit[(int)Focus.Features][0]))
                .Fact("tech_licence_sellers", () => Whole(FirmsCatalogue.LicenceSellersMost / 1000))
                .Fact("tech_game_small", () => Whole(FirmsCatalogue.GameScope[0]))
                .Fact("infra_outage_low", () => Mille(InfraCatalogue.OutageChance[0]))
                .Fact("infra_outage_high", () => Mille(InfraCatalogue.OutageChance[InfraCatalogue.Tiers - 1]))
                .Fact("infra_short_most", () => Whole((1000 + InfraCatalogue.OutageShortExtra) / 1000))
                .Fact("tech_paying", () => Mille(FirmsCatalogue.ConsumerPaying))
                .Fact("tech_feature_base", () => Whole(FirmsCatalogue.FeatureBase))
                .Fact("tech_feature_step", () => Whole(FirmsCatalogue.FeatureStep))
                .Fact("tech_launch_features", () => Whole(FirmsCatalogue.LaunchFeatures))
                .Fact("tech_features_most", () => Whole(FirmsCatalogue.FeaturesMost))
                .Fact("tech_products_firm", () => Whole(FirmsRules.PerFirm(TechDirector.SectorWanted)))
                .Fact("tech_products_kept", () => Whole(FirmsCatalogue.WithdrawnKept))
                .Fact("tech_points", () => Whole(FirmsCatalogue.PointsPerDay))
                .Fact("tech_net_days", () => Whole(TechBridges.NetDaysNow()))
                .Fact("tech_tiers", () => Mille(FirmsCatalogue.PriceTiers[0]) + ", " + Mille(FirmsCatalogue.PriceTiers[1]) + " " + TechText.T("reallife_guide_tech_or") + " "
                                          + Mille(FirmsCatalogue.PriceTiers[2]))
                .Fact("tech_marketing_most", () => Guide.Money(Prices.At(FirmsCatalogue.MarketingDay[FirmsCatalogue.MarketingDay.Length - 1] / 100)))
                .Fact("tech_tickets", () => Whole(FirmsCatalogue.TicketsPerPerson))
                .Fact("tech_seat", () => Guide.Money(Prices.At(FirmsCatalogue.SoftwarePerSeat) / 100f))
                .Fact("tech_game_sizes", Games)
                .Fact("tech_store_cut", () => Mille(FirmsCatalogue.AppStoreCut))
                .Fact("tech_half_life", () => Whole(FirmsCatalogue.GameHalfLife))
                .Fact("tech_licence", () => Guide.Money(Prices.At(Paid(FirmsCatalogue.LicenceDeal) / 100)))
                .Fact("tech_upkeep", () => Mille(FirmsCatalogue.LicenceMaintenance))
                .Fact("tech_point_rate", () => Guide.Money(Prices.At(Paid(FirmsCatalogue.PointRate) / 100)))
                .Fact("tech_security_rate", () => Guide.Money(Prices.At(Paid(FirmsCatalogue.SecurityRate) / 100)))
                .Fact("tech_managed", () => Guide.Money(Prices.At(Paid(FirmsCatalogue.ManagedMonth) / 100)))
                .Fact("tech_upfront", () => Mille(FirmsCatalogue.UpfrontShare))
                .Fact("tech_late", () => Mille(FirmsCatalogue.LatePenalty))
                .Fact("tech_tender_every", () => Whole(FirmsCatalogue.TenderEvery))
                .Fact("tech_tender_days", () => Whole(FirmsCatalogue.TenderDays))
                .Fact("tech_council", () => Mille(FirmsCatalogue.CouncilShare - 1000))
                .Fact("tech_deal_gov_upfront", () => Mille(ClientCatalogue.Upfront[(int)ClientKind.Government]))
                .Fact("tech_deal_gov_lag_least", () => Whole(ClientCatalogue.GovernmentLagLeast))
                .Fact("tech_deal_gov_lag_most", () => Whole(ClientCatalogue.GovernmentLagMost))
                .Fact("tech_deal_audit_late", () => Whole(ClientCatalogue.ScrutinyLateDays))
                .Fact("tech_deal_audit_days", () => Whole(ClientCatalogue.ScrutinyDays))
                .Fact("tech_deal_ind_upfront", () => Mille(ClientCatalogue.Upfront[(int)ClientKind.Individual]))
                .Fact("tech_deal_ind_lag", () => Whole(ClientCatalogue.IndividualLagMost))
                .Fact("tech_deal_creep", () => Mille(ClientCatalogue.CreepShare))
                .Fact("tech_deal_co_days", () => Whole(ClientCatalogue.CompanyTermsDays))
                .Fact("tech_outage_churn", () => Mille(FirmsCatalogue.OutageChurn))
                .Fact("tech_sla", () => Mille(FirmsCatalogue.SlaCredit))
                .Fact("tech_fine_customer", () => Guide.Money(Prices.At(FirmsCatalogue.FinePerCustomer) / 100f))
                .Fact("tech_fine_least", () => Guide.Money(Prices.At(FirmsCatalogue.FineLeast / 100)))
                .Fact("tech_fine_year", () => Mille(FirmsCatalogue.FineShareOfYear))
                .Fact("tech_register_fee", () => Guide.Money(Prices.At(FirmsCatalogue.RegisterFee / 100)))
                .Fact("tech_unregistered", () => Mille(FirmsCatalogue.UnregisteredFine - 1000))
                .Fact("tech_relief", () => Mille(FirmsCatalogue.ReliefShare))
                .Fact("tech_scale_monthly", () => Guide.Money(Prices.At((int)(TechPath.ScaleUpMonthly / 100))))
                .Fact("tech_scale_people", () => Whole(TechPath.ScaleUpPeople))
                .Fact("infra_fit", () => Guide.Money(Prices.At((int)(InfraRules.FitCost(1, 0, Scale) / 100))) + " " + TechText.T("reallife_guide_tech_to") + " "
                                         + Guide.Money(Prices.At((int)(InfraRules.FitCost(1, 3, Scale) / 100))))
                .Fact("infra_sqm", () => Whole(InfraCatalogue.SqmPerRack))
                .Fact("infra_rack", () => Guide.Money(Prices.At((int)(InfraRules.RackPrice(false, Scale) / 100))))
                .Fact("infra_gpu", () => Guide.Money(Prices.At((int)(InfraRules.RackPrice(true, Scale) / 100))))
                .Fact("infra_kw", () => Whole(InfraCatalogue.RackKw))
                .Fact("infra_gpu_kw", () => Whole(InfraCatalogue.GpuRackKw))
                .Fact("infra_water", () => (InfraCatalogue.WaterPerMwh / 1000f).ToString("0.#", Inv))
                .Fact("infra_years", () => Whole(InfraCatalogue.WriteDownDays / 365))
                .Fact("infra_technician", () => Whole(InfraCatalogue.RacksPerTechnician))
                .Fact("infra_net", () => Whole(InfraCatalogue.NetNeeded))
                .Fact("infra_line_low", () => Whole(Utilities.LeasedLineCatalogue.Mbps[0] / 1000))   // the leased lines the Utilities app sells: read from their catalogue, which is game-free
                .Fact("infra_line_high", () => Whole(Utilities.LeasedLineCatalogue.Mbps[Utilities.LeasedLineCatalogue.Steps - 1] / 1000))
                .Fact("tech_move_work", () => Mille(SegmentRules.Work))
                .Fact("tech_move_days", () => Whole(SegmentRules.Days))
                .Fact("tech_move_lost", () => Mille(SegmentRules.Lost))
                .Fact("infra_colo", () => Guide.Money(Prices.At(Paid(InfraCatalogue.ColoMonth) / 100)))
                .Fact("infra_unit", () => Guide.Money(Prices.At(Paid(InfraCatalogue.UnitDay)) / 100f))
                .Fact("infra_gpu_unit", () => Guide.Money(Prices.At(Paid(InfraCatalogue.GpuUnitDay)) / 100f))
                .Fact("infra_own", () => Mille(InfraCatalogue.OwnHostingShare * TechProfitRules.Normal / TechProfitRules.Other))   // of the price named beside it, which is at the option
                .Fact("infra_licence", () => Guide.Money(Prices.At((int)(InfraRules.Licence(Scale) / 100))))
                .Fact("infra_cloud_racks", () => Whole(InfraRules.CloudRacksLeast(Scale)))
                .Fact("infra_cloud_engineers", () => Whole(InfraCatalogue.CloudEngineersLeast))
                .Fact("infra_cloud_cash", () => Guide.Money(Prices.At((int)(InfraRules.CloudCashLeast(Scale) / 100))))
                .Fact("infra_war", () => Mille(InfraCatalogue.PriceWarShare))
                .Fact("infra_cut", () => Mille(InfraCatalogue.PriceCut))
                .Fact("infra_floor", () => Mille(InfraCatalogue.PriceFloor))
                .Fact("infra_regions", () => Whole(InfraCatalogue.HyperRegions))
                .Fact("infra_hyper_racks", () => Whole(InfraRules.HyperRacks(Scale)))
                .Fact("infra_hyper_cash", () => Guide.Money(Prices.At(InfraRules.HyperCash(Scale) / 100f)))
                .Fact("infra_train", () => Whole(InfraCatalogue.TrainBase))
                .Fact("infra_rented", () => Mille(InfraCatalogue.RentedGpuShare));
        }

        // How many customers of a segment one support person looks after: the tickets they answer a day over those a customer sends.
        private static string SupportFor(Segment segment)
        {
            return (FirmsCatalogue.TicketsPerPerson * 1000 / FirmsCatalogue.Tickets[(int)segment]).ToString("N0", Inv);
        }

        // Who a product is sold to, with what the figure of customers is: today's buyers where the tech markets run (they have no limit but the city), the fixed limit where they
        // are off, and the line that says which. Then what a product's pages offer since 1.0.52 (the team plan, the whole market, the income options), in the page's own bullets: the
        // page's text is left as it is, so its eleven languages keep the facts they name.
        private static string Segments()
        {
            var text = new StringBuilder();
            TechDirector d = TechDirector.Instance;
            bool live = d != null && d.SectorOn;
            for (int s = 0; s < (int)Segment.Count; s++)
            {
                long now = live ? d.BuyersToday(ProductKind.Saas, s) : -1;
                string price = Guide.Money(Prices.At((int)FirmsRules.SegmentPrice(ProductKind.Saas, s)) / 100f), churn = Mille(FirmsCatalogue.Churn[s]);
                text.Append("- ").Append(now >= 0
                    ? TechText.Fill("reallife_guide_tech_segment_live", "segment", TechText.SegmentName((Segment)s), "now", now.ToString("N0", Inv), "price", price, "churn", churn)
                    : TechText.Fill("reallife_guide_tech_segment", "segment", TechText.SegmentName((Segment)s), "market", FirmsCatalogue.Market[s].ToString("N0", Inv), "price", price,
                        "churn", churn)).Append('\n');
            }
            text.Append("- ").Append(TechText.T(live ? "reallife_guide_tech_limit_soft" : "reallife_guide_tech_limit_hard")).Append('\n');
            text.Append(TechText.Fill("reallife_guide_tech_more", "least", Whole(TechProfitRules.Least), "most", Whole(TechProfitRules.Most))).Append('\n');
            return text.ToString();
        }

        private static string Games()
        {
            var text = new StringBuilder();
            for (int s = 0; s < 3; s++)
            {
                text.Append("- ").Append(TechText.Fill("reallife_guide_tech_game", "size", TechText.Scope(s), "points", Whole(FirmsCatalogue.GameScope[s]),
                    "price", Guide.Money(Prices.At(Paid(FirmsCatalogue.GamePrice[s])) / 100f))).Append('\n');
            }
            return text.ToString();
        }

        public static void AddVentureFacts(Feature f)
        {
            f.Fact("vc_firms", Firms)
                .Fact("vc_rounds", Rounds)
                .Fact("vc_most", () => Whole(VentureCatalogue.StartupsMost))
                .Fact("vc_questions", () => Whole(VentureCatalogue.MeetingQuestions))
                .Fact("vc_raise_when", () => Whole(VentureCatalogue.RaiseWhenMonths))
                .Fact("vc_raised_months", () => Whole(VentureCatalogue.RunwayMonthsRaised))
                .Fact("vc_pool", () => Mille(VentureCatalogue.OptionPool))
                .Fact("vc_down", () => Mille(VentureCatalogue.DownRoundCut))
                .Fact("vc_failed", () => Whole(VentureCatalogue.FailedRaisesToDie))
                .Fact("vc_acquire_least", () => Whole(VentureCatalogue.AcquireMultipleLeast))
                .Fact("vc_acquire_most", () => Whole(VentureCatalogue.AcquireMultipleMost))
                .Fact("vc_listing_arr", () => Guide.Money(Prices.At((int)(VentureCatalogue.ListingArr / 100))))
                .Fact("vc_listing_multiple", () => Whole(VentureCatalogue.ListingMultiple))
                .Fact("vc_acquihire", () => Mille(VentureCatalogue.AcquihireShare))
                .Fact("vc_multiple_least", () => Whole(VentureCatalogue.MultipleLeast))
                .Fact("vc_multiple_most", () => Whole(VentureCatalogue.MultipleMost))
                .Fact("vc_ticket", () => Guide.Money(Prices.At((int)(VentureCatalogue.TicketLeast / 100))))
                .Fact("vc_ask_share", () => Mille(VentureCatalogue.AskPlayerShare))
                .Fact("vc_diligence", () => Guide.Money(Prices.At(VentureCatalogue.DiligenceFee / 100)))
                .Fact("vc_haggle", () => Mille(VentureCatalogue.HaggleCut))
                .Fact("vc_pro_rata_days", () => Whole(VentureCatalogue.ProRataDays))
                .Fact("vc_raise_days", () => Whole(VentureCatalogue.RaiseDays))
                .Fact("vc_meetings", () => Whole(VentureCatalogue.VcMeetingsMost))
                .Fact("vc_sheet_days", () => Whole(VentureCatalogue.TermSheetDays))
                .Fact("vc_target", () => Mille(VentureCatalogue.TargetGrowth))
                .Fact("vc_target_days", () => Whole(VentureCatalogue.TargetDays))
                .Fact("vc_misses", () => Whole(VentureCatalogue.MissesToReplace))
                .Fact("vc_bridge_months", () => Whole(VentureCatalogue.BridgeMonths))
                .Fact("vc_bridge_interest", () => Bp(VentureCatalogue.BridgeInterestBp))
                .Fact("vc_bridge_discount", () => Mille(VentureCatalogue.BridgeDiscount))
                .Fact("vc_grant", () => Mille(VentureCatalogue.OptionGrant))
                .Fact("vc_vest", () => Whole(VentureCatalogue.VestYears))
                .Fact("vc_cliff", () => Whole(VentureCatalogue.CliffYears))
                .Fact("vc_option_poach", () => Whole(100 - VentureCatalogue.OptionPoach / 10) + "%")
                .Fact("terms_lock", () => Whole(SaleTermCatalogue.ShareLockDays))
                .Fact("terms_slices", () => Mille(SaleTermCatalogue.SliceSteps[0]) + " / " + Mille(SaleTermCatalogue.SliceSteps[1]) + " / " + Mille(SaleTermCatalogue.SliceSteps[2]))
                .Fact("terms_slice_years", () => Whole(SaleTermCatalogue.SliceTermDays / SaleTermCatalogue.YearDays))
                .Fact("terms_minority", () => Mille(SaleTermCatalogue.MinorityDiscount))
                .Fact("terms_earn_share", () => Mille(SaleTermCatalogue.EarnShare))
                .Fact("terms_earn_days", () => Whole(SaleTermCatalogue.EarnDays))
                .Fact("terms_boss_years", () => Whole(SaleTermCatalogue.BossYears[0]) + " / " + Whole(SaleTermCatalogue.BossYears[1]))
                .Fact("terms_review", () => Whole(SaleTermCatalogue.ReviewDays))
                .Fact("terms_keep", () => Mille(SaleTermCatalogue.KeepMille))
                .Fact("terms_most", () => Whole(SaleTermCatalogue.OpenMost))
                .Fact("review_minutes", () => Whole(SaleReviewRules.Minutes))
                .Fact("review_law", () => Whole(TermsCatalogue.LawToRead));
        }

        private static string Firms()
        {
            var text = new StringBuilder();
            for (int i = 0; i < VentureCatalogue.Firms.Length; i++)
            {
                VcDef vc = VentureCatalogue.Firms[i];
                if (!vc.Leads)
                {
                    continue;
                }
                text.Append("- ").Append(TechText.Fill(vc.Angels ? "reallife_guide_vc_angels" : "reallife_guide_vc_firm", "name", vc.Name,
                    "least", TechText.RoundName((RoundStage)vc.Least), "most", TechText.RoundName((RoundStage)vc.Most))).Append('\n');
            }
            return text.ToString();
        }

        private static string Rounds()
        {
            var text = new StringBuilder();
            for (int r = 1; r < (int)RoundStage.Count; r++)
            {
                text.Append("- ").Append(TechText.Fill("reallife_guide_vc_round", "round", TechText.RoundName((RoundStage)r),
                    "bar", Guide.Money(Prices.At((int)(VentureCatalogue.RoundBar[r] / 100))),
                    "floor", Guide.Money(Prices.At((int)Math.Min(int.MaxValue, VentureCatalogue.FloorValue[r] / 100))),
                    "burn", Guide.Money(Prices.At(VentureCatalogue.BurnByStage[r] / 100)))).Append('\n');
            }
            return text.ToString();
        }

        public static void AddHiringFacts(Feature f)
        {
            f.Fact("hire_seekers_least", () => Whole(HiringRules.Target(0, false)))
                .Fact("hire_seekers_most", () => Whole(HiringRules.Target(3, false)))
                .Fact("hire_graduates", () => Whole(HiringCatalogue.GraduatesSummer))
                .Fact("hire_unemployment", Unemployment)
                .Fact("hire_ad_day", () => Guide.Money(Prices.At(HiringCatalogue.AdDayCost)))
                .Fact("hire_ad_days", () => Whole(HiringCatalogue.AdDays[0]) + ", " + Whole(HiringCatalogue.AdDays[1]) + " " + TechText.T("reallife_guide_tech_or") + " "
                                            + Whole(HiringCatalogue.AdDays[2]))
                .Fact("hire_boost", () => (HiringCatalogue.BoostCostBp / 10000f).ToString("0.#", Inv))
                .Fact("hire_week", () => Whole(HiringCatalogue.AdWeekMost))
                .Fact("hire_week_boosted", () => Whole(HiringCatalogue.AdWeekMostBoosted))
                .Fact("hire_ads_most", () => Whole(HiringCatalogue.AdsMost))
                .Fact("hire_office_more", () => Whole(HiringCatalogue.OfficeBonusLeast))
                .Fact("hire_office_share", () => Whole(HiringCatalogue.OfficeBonusShare / 10) + "%")
                .Fact("hire_office_floor", () => Whole(HiringCatalogue.OfficeSkillFloor) + "%")
                .Fact("hire_refs", () => Guide.Money(Prices.At(HiringCatalogue.ReferencesCost)))
                .Fact("hire_background", () => Guide.Money(Prices.At(HiringCatalogue.BackgroundCost)))
                .Fact("hire_claim", () => Whole(HiringCatalogue.ClaimMost))
                .Fact("hire_rounds", () => Whole(HiringCatalogue.InterviewRounds))
                .Fact("hire_accept", () => Bp(HiringCatalogue.AcceptBp))
                .Fact("hire_counter", () => Bp(HiringCatalogue.CounterBp))
                .Fact("hire_rival_offer", () => Bp(HiringCatalogue.RivalOfferBp))
                .Fact("hire_offer_days", () => Whole(HiringCatalogue.OfferDays))
                .Fact("hire_lapse", () => Whole(HiringCatalogue.ApplicantDays))
                .Fact("hire_buyout", () => Factor(HiringCatalogue.BuyoutBp))
                .Fact("hire_rush", () => Bp(HiringCatalogue.SearchRushBp))
                .Fact("hire_search_fee", () => Bp(HiringCatalogue.SearchFeeBp))
                .Fact("hire_search_retainer", () => Whole(HiringCatalogue.SearchRetainerShare / 10) + "%")
                .Fact("hire_search_count", () => Whole(HiringCatalogue.SearchCandidates))
                .Fact("hire_search_least", () => Whole(HiringCatalogue.SearchDaysLeast))
                .Fact("hire_search_most", () => Whole(HiringCatalogue.SearchDaysMost))
                .Fact("hire_search_level", () => TechText.Level(HiringCatalogue.SearchLeastLevel))
                .Fact("crew_fee_least", () => Bp(HiringCatalogue.CrewFeeBp[0]))
                .Fact("crew_fee_most", () => Bp(HiringCatalogue.CrewFeeBp[HiringCatalogue.CrewFeeBp.Length - 1]))
                .Fact("crew_days_least", () => Whole(HiringCatalogue.CrewDaysLeast))
                .Fact("crew_days_most", () => Whole(HiringCatalogue.CrewDaysMost))
                .Fact("crew_most", () => Whole(HiringCatalogue.CrewMost))
                .Fact("crew_searches", () => Whole(HiringCatalogue.CrewSearchesMost))
                .Fact("hire_searches_most", () => Whole(HiringCatalogue.SearchesMost))
                .Fact("hire_rivals", () => Whole(HiringCatalogue.RivalAdsByCycle[1]));
        }

        private static string Unemployment()
        {
            return TechText.Fill("reallife_guide_tech_unemployment", "boom", Mille(HiringCatalogue.Unemployment[0]), "steady", Mille(HiringCatalogue.Unemployment[1]),
                "slowdown", Mille(HiringCatalogue.Unemployment[2]), "recession", Mille(HiringCatalogue.Unemployment[3]));
        }

        // A figure of what a tech company that is no AI lab is paid, cents, at the income option: the Guide names what the firm takes, as the pages do.
        private static int Paid(int cents) => (int)TechProfitRules.OfOther(cents);

        internal static string Mille(int thousandths) => (thousandths / 10f).ToString("0.#", Inv) + "%";

        private static string Roles()
        {
            var text = new StringBuilder();
            for (int i = 0; i < TalentCatalogue.Roles.Length; i++)
            {
                RoleDef r = TalentCatalogue.Roles[i];
                text.Append("- ").Append(TechText.Fill(r.InGame ? "reallife_guide_tech_role_game" : "reallife_guide_tech_role_payroll", "role", TechText.Role(r.Id),
                    "a", TechText.Skill(r.SkillA), "b", TechText.Skill(r.SkillB), "least", TechText.Level(r.LeastLevel), "most", TechText.Level(r.MostLevel),
                    "remote", TechText.T(r.Remote ? "reallife_guide_tech_role_remote" : "reallife_guide_tech_role_onsite"))).Append('\n');
            }
            return text.ToString();
        }

        private static string Levels()
        {
            var text = new StringBuilder();
            for (int l = 0; l < TalentCatalogue.Levels; l++)
            {
                text.Append("- ").Append(TechText.Fill("reallife_guide_tech_level", "level", TechText.Level(l), "least", Whole(TalentCatalogue.LevelSkillLeast[l]),
                    "most", Whole(TalentCatalogue.LevelSkillMost[l]), "years", Whole(TalentCatalogue.LevelYearsLeast[l]))).Append('\n');
            }
            return text.ToString();
        }

        private static string Certs()
        {
            var text = new StringBuilder();
            for (int c = 0; c < TalentCatalogue.CertCount; c++)
            {
                TalentCatalogue.CertDef cert = TalentCatalogue.Certs[c];
                text.Append("- ").Append(TechText.Fill("reallife_guide_tech_cert", "cert", TechText.Cert(c), "skill", TechText.Skill(cert.Skill), "needs", Whole(cert.Needs),
                    "fee", Guide.Money(Prices.At(cert.Fee)), "pay", Bp(cert.PayBp))).Append('\n');
            }
            return text.ToString();
        }

        internal static string Whole(int value) => value.ToString(Inv);

        internal static string Bp(int bp) => (bp / 100f).ToString("0.#", Inv) + "%";

        /// <summary>Basis points as a multiple: "1.5".</summary>
        internal static string Factor(int bp) => (bp / 10000f).ToString("0.#", Inv);
    }
}
