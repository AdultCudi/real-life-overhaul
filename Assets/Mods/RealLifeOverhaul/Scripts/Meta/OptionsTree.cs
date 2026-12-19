using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Meta
{
    /// <summary>One row of the options page as the tree names it: a saved option by its id, or a button by its label key.</summary>
    public sealed class TreeRow
    {
        public readonly string Id;            // a saved option's id, or a button's label key
        public readonly bool IsButton;
        public string[] Needs = OptionsTree.None;   // option ids that must be on for this row to do anything
        public string[] NeedsOff = OptionsTree.None;   // option ids that must be off for it (it is the other way about for them)
        public bool Free;                     // does not hang on its section's main switch
        public string Words;                  // more words the search finds it by, lower case, or null

        internal TreeRow(string id, bool isButton)
        {
            Id = id;
            IsButton = isButton;
        }

        /// <summary>The key of the one sentence shown when the pointer rests on the row: every option has one.</summary>
        public string TipKey => IsButton ? null : OptionsTree.TipPrefix + Id;
    }

    /// <summary>A section: a button that opens to at most <see cref="OptionsTree.MostRows"/> rows.</summary>
    public sealed class TreeSection
    {
        public readonly string Id;
        public readonly string TitleKey;
        public TreeGroup Group;
        public string Master;                 // the option id of its main switch, or null
        public string[] Needs = OptionsTree.None;   // what every row of it needs
        public string[] Features = OptionsTree.None; // the features whose test tools and Guide page are its
        public string GuideFeature;           // the feature whose Guide page "About this" opens, or null
        public string Words;                  // more words the search finds every row of it by, or null
        public readonly List<TreeRow> Rows = new List<TreeRow>();

        internal TreeSection(string id)
        {
            Id = id;
            TitleKey = OptionsTree.SectionPrefix + id;
        }

        /// <summary>The features this section stands for: their test tools are grouped under it, and the first one's Guide page is its "About this".</summary>
        public TreeSection For(params string[] features)
        {
            Features = features;
            if (GuideFeature == null && features.Length > 0)
            {
                GuideFeature = features[0];
            }
            return this;
        }

        /// <summary>More features this section stands for, after those of <see cref="For"/> (a page of the Guide with no options of its own); its "About this" is unchanged.</summary>
        public TreeSection With(params string[] features)
        {
            var all = new string[Features.Length + features.Length];
            Features.CopyTo(all, 0);
            features.CopyTo(all, Features.Length);
            Features = all;
            return this;
        }

        /// <summary>The feature whose Guide page explains this section, when the section is not a feature of its own.</summary>
        public TreeSection Guide(string feature)
        {
            GuideFeature = feature;
            return this;
        }

        /// <summary>The main switch: it is the first row, and every other row is greyed while it is off (unless <see cref="TreeRow.Free"/>).</summary>
        public TreeSection Main(string optionId)
        {
            Master = optionId;
            Rows.Insert(0, new TreeRow(optionId, false));
            return this;
        }

        /// <summary>Options that every row of the section needs (the main switch too).</summary>
        public TreeSection Need(params string[] optionIds)
        {
            Needs = optionIds;
            return this;
        }

        public TreeSection Opts(params string[] optionIds)
        {
            foreach (string id in optionIds)
            {
                Rows.Add(new TreeRow(id, false));
            }
            return this;
        }

        /// <summary>One option that needs others to be on.</summary>
        public TreeSection Opt(string optionId, params string[] needs)
        {
            Rows.Add(new TreeRow(optionId, false) { Needs = needs });
            return this;
        }

        /// <summary>One option that does nothing while another is on (the other has the same job): it is greyed then, whatever it needs on.</summary>
        public TreeSection OptOff(string optionId, string needsOff, params string[] needs)
        {
            Rows.Add(new TreeRow(optionId, false) { Needs = needs, NeedsOff = new[] { needsOff } });
            return this;
        }

        /// <summary>Options that stand in the section but work whatever its main switch says.</summary>
        public TreeSection FreeOpts(params string[] optionIds)
        {
            foreach (string id in optionIds)
            {
                Rows.Add(new TreeRow(id, false) { Free = true });
            }
            return this;
        }

        /// <summary>Buttons, by label key. A button never hangs on the main switch.</summary>
        public TreeSection Buttons(params string[] labelKeys)
        {
            foreach (string key in labelKeys)
            {
                Rows.Add(new TreeRow(key, true) { Free = true });
            }
            return this;
        }

        /// <summary>More words for the search: every row of the section is found by them.</summary>
        public TreeSection Also(string words)
        {
            Words = words;
            return this;
        }

        /// <summary>More words for the search for one row.</summary>
        public TreeSection Also(string rowId, string words)
        {
            foreach (TreeRow row in Rows)
            {
                if (row.Id == rowId)
                {
                    row.Words = words;
                }
            }
            return this;
        }
    }

    /// <summary>A top-level group: a button that opens to its sections.</summary>
    public sealed class TreeGroup
    {
        public readonly string Id;
        public readonly string TitleKey;
        public bool IsFlat;                   // its rows stand straight under its button: no section buttons (the few rows of "Start here")
        public readonly List<TreeSection> Sections = new List<TreeSection>();

        internal TreeGroup(string id, TreeSection[] sections)
        {
            Id = id;
            TitleKey = OptionsTree.GroupPrefix + id;
            foreach (TreeSection section in sections)
            {
                section.Group = this;
                Sections.Add(section);
            }
        }

        /// <summary>No section buttons: opening the group shows its rows at once.</summary>
        public TreeGroup Flat()
        {
            IsFlat = true;
            return this;
        }
    }

    /// <summary>
    /// The structure of the options page and nothing else: the groups, their sections, each section's rows in order and what a
    /// row needs on. <see cref="OptionsLayout"/> arranges the built rows by it and <see cref="OptionsPlan"/> does the
    /// arithmetic; CatalogueCheck reads it as it ships. A new feature adds one S(...) line:
    ///
    ///     S("fuel").For("fuel")                 // section id (its title is reallife_opt_sec_ and the id), the feature's id
    ///         .Main("fuel")                     // its main switch: first row, the others greyed while it is off
    ///         .Opts("fuel_price", "fuel_gauge") // more options by saved id, in the page's order
    ///         .Opt("fuel_cans", "car_ownership")// an option that needs another one on
    ///         .Buttons("&lt;reallife_fuel_page&gt;")  // a button of the player's (not a test), by label key
    ///
    /// Every option row needs its sentence in en.json under <see cref="TipPrefix"/> and its id (the example key is bracketed so
    /// that the locale check skips it). A row no line claims goes to "Other", named in Player.log.
    /// </summary>
    public static class OptionsTree
    {
        private const string Mod = "reallife";                 // apart, so that the locale check does not take a prefix for a key
        public const int MostRows = 10;                       // rows in one section: more than a screenful is a wall again
        public const string GroupPrefix = Mod + "_opt_group_";    // a group's title is this and its id
        public const string SectionPrefix = Mod + "_opt_sec_";    // a section's title
        public const string TipPrefix = Mod + "_opt_tip_";        // an option's sentence is this and its saved id
        public const string OtherId = "other";                // the section for rows nothing claims
        public const string TestsId = "tests";                // the feature that is the test tools themselves
        public const string TroubleId = "trouble";            // the group the test tools and "Other" stand in
        public const string StartId = "start";                // the group that is open the first time

        internal static readonly string[] None = new string[0];

        private static TreeSection S(string id)
        {
            return new TreeSection(id);
        }

        private static TreeGroup G(string id, params TreeSection[] sections)
        {
            return new TreeGroup(id, sections);
        }

        public static readonly TreeGroup[] Groups =
        {
            G(StartId,
                S("guide").For("firstdays").Opts("firstdays_hints").Buttons("reallife_meta_settings_button", "reallife_meta_guide_button"),
                S("presets").Buttons("reallife_meta_preset_button_relaxed", "reallife_meta_preset_button_standard", "reallife_meta_preset_button_realistic",
                    "reallife_meta_preset_button_hardcore").Also("difficulty easy hard realism"),
                S("choices").Buttons("reallife_meta_reset_button", "reallife_meta_export_button", "reallife_meta_import_button").Also("settings file share defaults"),
                S("help").Buttons("reallife_meta_bug_button").Also("bug report problem crash error broken discord log help")).Flat(),

            G("you",
                S("needs").For("home").Main("home_life").Opts("home_needs", "home_strip", "home_easy", "home_sleep", "home_morning")
                    .Opt("home_morning_news", "home_morning").Opts("home_illness")
                    .Also("health sick sleep stress hygiene tired").Also("home_morning_news", "notification notifications summary news weather wake"),
                S("routines").Guide("home").Need("home_life").Opts("home_routines", "home_fitness", "home_body", "home_jog", "home_work_breaks").Opt("home_diet", "home_fitness")
                    .Also("cooking cook food kitchen exercise gym run diet").Also("home_work_breaks", "coffee water cooler machine office break energy business job work"),
                S("meals").For("meals").Opts("meals_seated").Opt("meals_cooked", "home_life", "home_routines").Opts("meals_dance", "meals_takeout")
                    .Also("eat eating meal table seat chair sit plate tray dinner cook dance dancing music radio speaker loudspeaker mood takeout takeaway bag pack leftovers bench"),
                S("looks").For("character").Opts("character_new_looks", "character_high_detail", "character_high_detail_people", "character_hair", "lamp_haze", "character_skin",
                        "character_lighting")
                    .Also("appearance beard face").Also("character_high_detail_people", "people partner friends mom model"),
                S("outfit_m").Guide("character").Opts("look2_top_m", "look2_top_m_colour", "look2_legs_m", "look2_legs_m_colour", "look_feet_m")
                    .Also("clothes wardrobe wear shirt"),
                S("outfit_f").Guide("character").Opts("look2_dress_f", "look2_dress_f_colour", "look2_top_f", "look2_top_f_colour", "look2_legs_f", "look2_legs_f_colour", "look_feet_f")
                    .Also("clothes wardrobe wear skirt"),
                S("shops").Guide("leisure").Need("leisure").Opts("clothes_shops", "clothes_must_be_bought").Also("wardrobe buy outfit"),
                S("roommates").For("home_roommates").Opts("home_roommates").Also("flatmate lodger share"),
                S("dynasty").For("dynasty").Opts("dynasty").Also("will heir inherit inheritance estate tax retire retirement legacy death old age family line"),
                S("giving").For("giving").Opts("giving").Also("donate donation charity gift lend loan help money food bank training tax deduction"),
                S("wealth").For("wealth").Opts("wealth").Also("gift gifts flowers present lavish ridiculous spoil buy affection hospital waiting room queue skip fast lane greedy hint"),
                S("wealthgive").For("wealth_giveaway").Need("wealth", "social_media").Opt("wealth_giveaway", "living_population", "living_flare")
                    .Also("giveaway give away prize prizes winners draw followers like share flare post cash rival tycoon"),
                S("insurance").For("insurance").Opts("insurance").Also("insure cover policy premium claim excess tier car home health business third party comprehensive no claims"),
                S("health").For("health").Opts("health").Also("ill illness injury doctor gp hospital insurance plan premium sick leave sick pay flu medical debt"),
                S("household").For("home_household").Opts("home_household").Also("staff cleaner cook butler maid housekeeper mechanic servant chores car wash"),
                S("pets").For("pets").Main("pets").Opts("pets_ageless", "pets_city")
                    .Also("pet pets dog cat hamster budgie parrot bird animal puppy kitten walk lead leash vet shelter adopt show groom grooming kennel cage"),
                S("utilities").For("utilities").Main("utilities").Opt("utilities_net_speed", "utilities").Opt("utilities_line_market", "utilities")
                    .Also("power water electricity bills utility office deposit").Also("utilities_net_speed", "internet speed mbps broadband fibre tech online shop orders")
                    .Also("utilities_line_market", "line provider fibre leased data centre cloud rival fibreway wirecastle signalhill dig district"),
                S("family").For("family").Main("family").Opts("family_at_home", "family_wedding", "family_children", "family_relatives", "family_friction",
                    "family_school_ride", "family_year_weeks").FreeOpts("family_mom_contact").Buttons("reallife_family_test_page").Also("partner spouse wife husband marriage kids baby"),
                S("days_out").Guide("family").Need("family").Opt("family_outings", "family_children").Also("children kids day out golf fishing sights cinema treat landmark trip"),
                S("partner").Guide("family").Need("family").Opts("family_work", "family_wealth_mood", "family_expect").Also("partner money rich wealth job work half days part time"),
                S("social").For("social").Main("social").Opts("social_meetings", "social_relationships", "social_outings", "social_contact")
                    .FreeOpts("family_interest").FreeOpts("romance_younger", "romance_older", "romance_stage_days")
                    .Also("friends dating date people calls staff")
                    .Also("family_interest", "sexuality orientation preference gay straight bisexual men women both anyone romance romantic flirt ask out date partner someone special")
                    .Also("romance_younger", "age range gap younger partner dating romance window years limit too broad too narrow")
                    .Also("romance_older", "age range gap older partner dating romance window years limit too broad too narrow")
                    .Also("romance_stage_days", "relationship pace speed days stage dating partner engaged wedding move in slower faster shorter quicker timeline too long wait"),
                S("socialtexts").Guide("social").Need("social").Opts("social_texts").Opt("social_texts_max", "social_texts")
                    .Opt("social_composer", "texts", "texts_people").Opt("texts_city", "texts", "texts_people")
                    .Also("texts messages typing reply gossip staff news"),
                S("knowing").Guide("social").Need("social").Opts("social_passions", "social_moments").Opts("friends_quiz", "social_first_impressions")
                    .Also("traits passion hidden moment moments outing reaction cinephile clubber romantic")
                    .Also("friends_quiz", "meet their friends introduction quiz questions hints listen know them best trust")
                    .Also("social_first_impressions", "reputation name fame record trust first impression newly met stranger"),
                S("love").Guide("social").Need("social").Opts("love_seeing", "love_hookups").Opt("love_surprise", "love_hookups", "family_children")
                    .Also("second partner double date affair cheating caught confront one night stand hook up drunk pregnancy baby child support scandal secret"),
                S("networking").For("networking").Need("social").Opts("social_networking")
                    .Also("networking contacts position recruiter importer wholesaler lawyer investor landlord official favour job lead tip"),
                S("street").For("street").Main("street_talk").Opts("street_brush").Also("talk passer-by stranger chat directions conversation pedestrian"),
                S("flare").For("flare").Main("social_media")
                    .Opts("social_media_notices", "flare_busy", "flare_city_office", "flare_share_posts", "flare_share_pictures",
                        "flare_filter", "flare_theme", "flare_pictures", "flare_city_photos")
                    .Also("social media app followers posts likes selfie influencer"),
                S("flarecity").For("flare_city").Need("social_media").Opt("living_flare", "living_population").Opts("flare_manager_replies")
                    .Also("residents followers reach seen interested funnel visits takings reviews rating stars ads advertise target district age income interest attention pull")
                    .Also("flare_manager_replies", "manager duty answer answers reviews reply replies thanks sorry morning"),
                S("texts").For("texts").Main("texts").Opts("texts_device", "texts_threads", "texts_replies", "texts_posts", "texts_people", "texts_official", "texts_rivals", "texts_ledger")
                    .Buttons("reallife_texts_status").Also("model words messages replies comments texts gpu processor pack lite staff gossip memory language"),
                S("textsai").For("textsai").Need("texts").Opts("texts_service")
                    .Buttons("reallife_textsai_key", "reallife_textsai_chatgpt", "reallife_textsai_model", "reallife_textsai_address", "reallife_textsai_forget",
                        "reallife_textsai_test", "reallife_textsai_status", "reallife_textsai_usage")
                    .Also("ai service chatgpt openai anthropic gemini google openrouter groq mistral cerebras opencode zen ollama lm studio player2 player 2 free key api sign model"),
                S("standing").For("standing").Main("standing").Opts("standing_street", "standing_press", "standing_corruption", "standing_request_notes")
                    .Also("fame reputation recognition wealth famous reporter interview press bribe lobby charity")
                    .Also("standing_request_notes", "fundraiser fundraising donation sponsor request requests"),
                S("ledger").For("ledger").Main("social_newspaper").Opts("ledger_kiosks", "ledger_online").Opt("ledger_online_notes", "ledger_online").Opts("ledger_stories")
                    .Also("newspaper paper news kiosk subscription delivery online newsstand internet phone milestone billion valuable takeover rival"),
                S("leisure").For("leisure").Main("leisure").Opt("leisure_chess", "city_life").Opts("leisure_fishing", "leisure_hoops", "leisure_night_out", "leisure_sights", "leisure_cinema")
                    .Opt("night_life", "city_life").Opts("photo_mode").Buttons("reallife_leisure_test_records").Also("fun hobby nightclub bar"),
                S("lifeevents").For("life").Main("life_events").Opts("life_frequency").Also("random luck surprise"),
                S("permadeath").For("permadeath").Opts("permadeath").Also("death die dead obituary ending hardcore funeral"),
                S("phone").For("phone", "phonefolders").Opts("phone_contacts", "phone_contact_groups", "phone_skin", "phone_folders", "notice_look")
                    .Buttons("reallife_phone_layout_reset", "reallife_windows_reset", "reallife_apps_reset")
                    .Also("call numbers wallpaper notifications toast icons folder folders dock home screen apps tidy arrange")
                    .Also("group groups category categories tabs family friends people services money city sort"),
                S("notices").Guide("phone").Opts("notice_show_road", "notice_show_money", "notice_show_property", "notice_show_work", "notice_show_business",
                        "notice_show_tech", "notice_show_news", "notice_show_people", "notice_show_other")
                    .Also("notification notifications popup popups toast toasts mute muted silence silent quiet alert alerts stutter hitch busy filter kinds"),
                S("photos").For("photos").Main("phone_camera").Opts("phone_camera_grid").Also("camera gallery photo photos picture pictures selfie grid filter frame wallpaper")),

            G("city",
                S("citylife").For("citylife").Main("city_life").Opts("city_density", "city_workers", "city_everyday", "city_interactions").FreeOpts("christmas_street")
                    .Also("christmas_street", "christmas xmas trees tree decorations lights street december holiday remove hide nuke")
                    .Also("pedestrians passers-by pavement crowd"),
                S("newbuildings").For("newbuildings").Main("new_buildings").Also("building buildings new construction copy design district ground plot land street address"),
                S("uptown").For("uptown").Main("uptown").Also("uptown district north manhattan new streets block lots avenue map expansion"),
                S("uptown_subway").For("uptown_subway").Opts("uptown_subway").Also("subway metro underground station train line uptown cedar heights birchwood summit park"),
                S("landmarks").For("landmarks").Main("uptown_landmarks").Also("landmark landmarks skyscraper tower mall galleria stadium football match megaproject uptown"),
                S("uptown_heights").For("uptown_heights").Main("uptown_heights").Also("height tall skyline skyscraper high low rise storeys floors zone limit block uptown cedar heights tower"),
                S("uptown_amenities").For("uptown_amenities").Main("uptown_amenities").Also("park parks court basketball playground green square bench lawn trees empty land uptown cedar heights"),
                S("schools").For("schools").Main("uptown_campus").Opts("schools_sport")
                    .Also("schools_sport", "soccer basketball sport match matches scholarship scholarships funding league table")
                    .Also("school schools campus birchwood education pupils teachers fees league table inspection results children uptown"),
                S("universities").For("universities").Opt("private_university", "careers_study", "careers_family", "living_population", "living_desks")
                    .Also("university universities college academy charter students fees places scholarships dean lectures term board graduation results accreditation standing reputation"),
                S("events").For("events").Opts("city_fires").Opt("fire_frequency", "city_fires").Opts("weather_matters").Opt("weather_frequency", "weather_matters")
                    .Opts("street_events").Opt("street_event_frequency", "street_events").Opt("street_protest_notes", "street_events")
                    .Also("rain storm market parade protest").Also("street_protest_notes", "demonstration demonstrations notification notifications"),
                S("seasons").For("seasons").Main("seasons").Opts("snow_look", "season_trees", "season_sky", "season_rain", "season_leaves", "season_bar")
                    .Opt("season_bar_size", "season_bar").Opts("season_coats", "season_beside_alcware")
                    .Also("season seasons winter spring summer autumn snow snowfall cold demand coffee tea ice cream gifts flowers sales")
                    .Also("season_bar_size", "icon picture size bigger larger top bar date calendar"),
                S("accidents").For("traffic", "ragdoll", "people").Opts("traffic_accidents").Opt("accident_frequency", "traffic_accidents")
                    .Opt("accident_notices", "traffic_accidents").Opt("accident_marker", "traffic_accidents").Opts("siren", "people",
                    "crash_consequences", "ragdolls").Opt("player_knockdown", "ragdolls").Opt("ped_incidents", "ragdolls")
                    .Also("crash collision ambulance paramedics fire service notification notifications sound waypoint marker pin"),
                S("police").Guide("crime").Main("police").Opts("police_presence", "patrol_frequency")
                    .Opts("police_pursuit").FreeOpts("police_caps").Also("cop cops officers chase")
                    .Also("patrol_frequency", "foot walking beat patrol officers off none")
                    .Also("police_caps", "hat hats cap caps headwear bareheaded hide"),
                S("offences").Guide("crime").Need("police")
                    .Opts("offence_red_light", "offence_speeding", "offence_pavement", "offence_wrong_way", "offence_drink", "offence_jaywalk", "offence_cross_red", "offence_horn")
                    .Opts("offence_two_wheelers")
                    .Also("ticket tickets fine fines pulled over stopped warning warnings officer patrol")
                    .Also("offence_red_light", "traffic light lights signal").Also("offence_pavement", "sidewalk kerb curb")
                    .Also("offence_drink", "drunk alcohol drinking beer wine pub bar").Also("offence_jaywalk", "walking road street kerb")
                    .Also("offence_cross_red", "pedestrian crossing crosswalk light signal walk").Also("offence_horn", "honk beep")
                    .Also("offence_two_wheelers", "scooter bicycle bike motorbike motorcycle riding rider"),
                S("stations").For("law").Main("law_precincts").Opts("law_station").Opt("law_station_furniture", "law_station").Opt("law_map_markers", "map_places_shown")
                    .Opts("law_custody").FreeOpts("law_arrests", "law_reputation")
                    .Also("precinct cell custody arrest record"),
                S("crime").For("crime").Main("street_crime").Opts("crime_frequency").FreeOpts("crime_against_player").Also("robbery mugging thief theft burglar scam pickpocket"),
                S("courts").For("justice").Main("justice").Opts("justice_lawyers", "justice_courthouse", "justice_no_prison", "justice_prison_cap", "justice_community",
                    "justice_civil", "justice_aftermath").Opt("justice_phone", "phone_contacts").Also("trial judge lawyer prison jail sentence bail"),
                S("faults").For("faults").Main("city_faults").Opts("city_faults_count", "city_faults_false_cost")
                    .Also("street light lamp lamps dark pothole potholes road litter rubbish manhole unsafe broken fault faults report reports crew"),
                S("council").For("civic").Main("civic").Opts("civic_elections").Opt("civic_office", "civic_elections").Opts("civic_construction")
                    .Also("election vote mayor politics roadworks city hall candidate campaign councillor stand office"),
                S("sounds").Guide("leisure").Need("leisure").Main("ambient_sound").Opts("ambient_birds", "ambient_night", "ambient_city", "ambient_crowd").Also("audio volume noise")),

            G("around",
                S("camera").For("camera").Main("camera_enabled").Opts("camera_indoors", "camera_pitch", "camera_distance", "camera_fov", "camera_height")
                    .OptOff("camera_follow", "camera_mouselook").Opt("car_camera").Opt("car_camera_distance", "car_camera").Also("view third person zoom"),
                S("carperf").For("driving").Main("car_tuning").Opts("car_top_speed", "car_acceleration").Buttons("reallife_car_measure").Also("speed fast engine"),
                S("wheel").Guide("driving").Opts("smooth_throttle", "speedometer", "auto_signals", "radio_hud").Also("pedal dashboard speed music indicator blinker"),
                S("handling").Guide("driving").Opts("car_handling", "car_handling_modded")
                    .Also("weight heavy suspension springs bounce body roll lean dive brakes abs grip slide sliding tyres tires steering")
                    .Also("car_handling_modded", "vehicle vehicles mod mods modded add-on stiff wobble wobbly"),
                S("owning").Guide("transport").Main("car_ownership").Opts("car_easy").Also("fuel petrol service insurance breakdown wear"),
                S("garage").For("garage").Main("garage")
                    .Opts("garage_cosmetics", "garage_tuning", "garage_underglow", "garage_police", "garage_sounds", "garage_resale", "garage_mod_cars", "garage_roof_cargo")
                    .Buttons("reallife_garage_test_vehicles")

                    .Also("tuning paint parts custom dyno figures gearbox resale sell cars hatchback dealer roof box boxes rack bars luggage trunk boot space carry"),
                S("dealership").Guide("garage").Opt("garage_order_work", "garage").Also("dealership showroom order buy new car tune paint parts engine brakes custom work"),

                S("bikes").Guide("garage").Opt("two_wheelers", "garage").Opt("garage_scooter_hold", "garage")
                    .Also("bicycle bicycles motorbike motorbikes motorcycle scooter rented rental two-wheelers"),
                S("traffic").For("streets").With("crossing_signals").Opts("horn_reactions", "natural_accidents", "solid_streets", "city_drivers", "crossing_signals")
                    .Opt("tow_trucks", "traffic_accidents").Opt("crash_two_wheelers", "crash_consequences")
                    .Also("pedestrians cars road tow truck wreck recovery braking parking park pull out drivers")
                    .Also("crash_two_wheelers", "collision damages hurt injured injury hospital ambulance rider bicycle scooter motorbike motorcycle bike")
                    .Also("crossing_signals", "crossing walk light lights green man red hand pole"),
                S("transit").For("transport").Opts("transit_buses").Opt("transit_people", "transit_buses").Opts("transit_subway").Also("bus metro train public transport"),
                S("taxi").For("taxi").Opts("transit_taxi_call").Also("cab cabs ride"),
                S("nav").For("navigation").Main("nav_minimap").Opts("nav_rotate", "nav_size", "nav_zoom", "nav_base", "nav_minimap25").FreeOpts("nav_gps")
                    .Opt("nav_other_route", "nav_gps").Also("map route satnav directions destination names building buildings blocks tilt flat perspective"),
                S("citymap").Guide("navigation").Opts("map_places_shown", "special_names")
                    .Also("map city places filters route satnav directions destination names search building buildings blocks tilt flat perspective"),
                S("districtview").For("districtview").Opts("district_view")
                    .Also("district districts neighbourhood neighbourhoods neighborhood map layer layers stats statistics wealth rent prices footfall crime standing coverage "
                        + "internet competition council"),
                S("licences").For("licences").Main("driving_licence").Opts("licence_start_with", "driving_school", "licence_points", "roadside_checks", "heavy_licence")
                    .Also("driving test theory examiner points heavy goods truck lorry cdl hgv"),
                S("travel").For("travel").Opts("travel_hotels", "travel_holidays", "travel_extras", "holiday_rest").Opt("holiday_flights", "travel_holidays")
                    .Also("holiday trip hotel stay airport flight harbour terminal check in")),

            G("work",
                S("jobs").For("jobs").Main("jobs").Opts("job_pay", "job_taxi_easy", "job_cart_sounds", "gig_music").Opt("gig_music_order", "gig_music").Buttons("reallife_gig_music_folder")
                    .Also("gig gigs shift wage employment ride hail taxi fare passenger passengers comfort easier drinks cart sound sounds customer till busking busker music own songs mp3 folder"),
                S("careers").For("careers").Opt("careers", "jobs").Also("employer promotion rank review"),
                S("sidejobs").For("side_jobs").Opt("side_jobs", "jobs")
                    .Also("taxi cab driver delivery parcel parcels courier food own car vehicle shift desk depot dispatch office fare fares meter tips"),
                S("buildtrades").For("buildtrades").Opt("build_trades", "jobs").Opt("build_trades_office", "build_trades")
                    .Also("construction building site mason labourer bricks architect architecture design inspector bribe surveyor crane")
                    .Also("security electrician plumber roofer scaffold painter estimator tender apprentice practice"),
                S("study").For("careers_study").Main("careers_study").Opts("careers_class_start", "careers_skill_fade")
                    .Also("school course courses class classes diploma education study learn skill skills homework exam timetable"),
                S("degrees").For("careers_degrees").Opt("careers_degrees", "careers_study")
                    .Also("university degree degrees bachelor master mba law nursing certificate certificates exam student loan grant scholarship graduation tuition fees"),
                S("familystudy").For("careers_family").Opt("careers_family", "careers_study")
                    .Also("children child university tutoring tutor academy training school own business staff degree sponsored"),
                S("projobs").For("careers_jobs").Opt("careers_jobs", "careers_study").Opt("careers_agency_note", "careers_jobs").Opt("careers_reject_reason", "careers_jobs")
                    .Opt("careers_fitness", "careers_jobs")
                    .Also("profession professional job jobs apply application interview offer salary employer developer lawyer accountant nurse teacher architect engineer rival vacancy vacancies"),
                S("worklife").For("careers_life").Opt("careers_life", "careers_jobs")
                    .Also("review reviews promotion promoted rise raise bonus overtime burnout boss office politics headhunter poached redundancy redundant benefit pension retire "
                        + "retirement options shares conflict interest"),
                S("ladder").For("careers_ladder").Opt("careers_ladder", "careers_life")
                    .Also("management ladder manager supervisor store regional executive coo chro cfo staff schedule rota gap hire raise escalation policy permissions performance"),
                S("ownwork").For("careers_own").Opt("careers_own", "careers_jobs").Opt("careers_own_offer_notes", "careers_own").Opt("careers_own_desk", "careers_own")
                    .Opt("careers_own_hours", "careers_own")
                    .Also("freelance freelancing contract contracts client clients practice self employed startup found founder spin out colleagues restraint clause non compete side work"),
                S("planner").For("planner").Main("planner").Opts("planner_reminders", "planner_morning").Also("diary notes to do"),
                S("calendar").For("calendar").Main("calendar").Also("calendar month months year date dates payday bills due birthday birthdays"),
                S("hustles").For("hustles").Main("hustles")
                    .Also("marketplace market flip flipping second hand used goods sell buy haggle haggling repair fix clean freelance detailing junk removal moving handyman helper rating")),

            G("money",
                S("credit").For("economy").Opts("economy").Opt("economy_grade_up_notes", "economy").Opt("economy_day_result", "economy")
                    .Opt("economy_goal_rewards", "economy")
                    .Also("bank borrow score finance").Also("economy_day_result", "day end summary profit loss topbar top bar yesterday result income")
                    .Also("economy_goal_rewards", "personal goal goals reward rewards prize persona achievement achievements"),
                S("debt").Guide("economy").Need("economy").Opts("economy_products", "economy_shark", "economy_consequences", "economy_level", "start_debt", "economy_loan_year")
                    .Opt("start_debt_degree", "start_debt")
                    .Also("borrow overdraft card collections repossession").Also("economy_products", "mortgage rent overdraft card finance")
                    .Also("economy_loan_year", "loan limit means income year length days per year 365 bank borrow most lend")
                    .Also("start_debt", "student loan debt degree university hard hardcore new game start owe owing repay")
                    .Also("start_debt_degree", "student loan debt diploma bachelor master mba degree study course amount"),
                S("banks").For("economy_banks").Need("economy").Opts("economy_banks").Also("bank app current account statement card loan apply"),
                S("pocket").For("economy_pocket").Need("economy").Opts("economy_pocket").Also("cash atm withdraw deposit pocket wallet cash machine carry carried thief mugging coffee"),
                S("cityeco").For("economy_city").Need("economy").Main("economy_city").Opts("economy_city_level", "economy_rate_ahead").Also("prices rates boom recession inflation"),
                S("econapp").For("economy_app").Need("economy").Main("economy_app").Opts("economy_app_look")
                    .Also("economy app dashboard dashboards chart charts trend trends insight insights advice verdict jobs districts markets finances dark light theme look"),
                S("ventures").For("ventures").Opts("ventures_investors", "ventures_level").Also("invest investor pitch deal"),
                S("markets").For("markets", "markets_listing", "markets_bots", "markets_derivatives").Main("ventures_market")
                    .Opts("markets_margin", "markets_listing", "markets_bots", "markets_dividend_notes", "markets_bonds", "markets_bond_so_far", "markets_derivatives")
                    .Also("shares stocks invest dividend broker trading candles chart margin short property trust reit")
                    .Also("markets_listing", "listing flotation offer prospectus shareholders takeover")
                    .Also("markets_bots", "bot bots robot automated algorithm strategy stop loss take profit limit order trend momentum")
                    .Also("markets_bonds", "bond bonds treasury gilt deposit certificate fixed income interest coupon reinvest savings rollover ladder")
                    .Also("markets_derivatives", "futures future options option call put hedge hedging derivative derivatives strike premium raw materials commodity factory import"),
                S("investor").Guide("markets").Need("ventures_market").Opts("markets_holding", "markets_large", "markets_reinvest")
                    .Also("markets_holding", "holding limit cap most stake tenth quarter half whole control majority percent shares company")
                    .Also("markets_large", "large big block limit volume worked order algorithm vwap slice wealth investor")
                    .Also("markets_reinvest", "reinvest drip dividend reinvestment compound distribution trust")
                    .Also("markets_derivatives", "futures future options option call put hedge hedging derivative derivatives strike premium raw materials commodity factory import"),
                S("stockextras").For("markets_extras").Opt("markets_extras", "ventures_market")
                    .Also("split reverse consolidation index fund tracker etf units block trade stake rival holding bank lab studio listing float ipo"),
                S("buildersmarket").For("markets_builders").Opt("markets_builders", "ventures_market")
                    .Also("builder builders construction contractor tender shares stock cement steel bricks timber hedge hedging materials project exposure"),
                S("realnames").For("real_names").Main("real_names").Buttons("reallife_real_names_file", "reallife_real_names_open", "reallife_real_names_reload")
                    .Also("company companies names real world brands stock market tickers tech firms file text swap rename"),
                S("exchange").For("exchange_house").Opts("exchange_house")
                    .Also("exchange house stock exchange bank charter listing prospectus advisers audit bankers desk register financial building lower manhattan")),

            G("business",
                S("company").For("economy_company").Need("economy").Main("economy_company").Opts("economy_company_staff")
                    .Opt("economy_company_agree_up_to", "economy_company_staff").Opt("economy_company_match_rivals", "economy_company_staff")
                    .Opts("economy_company_cover", "economy_company_marketing", "economy_company_tax", "economy_company_hide", "economy_company_licences", "economy_company_level")
                    .Also("shop wages insurance advertising accountant permits")
                    .Also("economy_company_agree_up_to", "raise raises rise pay automatic automatically approve approved accept request requests percent share "
                        + "manager executive hr staff"),
                S("rota").For("economy_rota").Opt("economy_rota", "economy_company").Opt("staff_availability", "economy_company")
                    .Also("schedule shifts opening hours staff part time student parent availability"),
                S("managers").For("economy_managers").Opt("economy_managers", "economy_company")
                    .Also("manager managers regional bureaucracy delegate automate restock orders prices raises hiring report"),
                S("hierarchy").For("economy_hierarchy").Opt("economy_hierarchy", "economy_managers")
                    .Also("hierarchy policy policies escalation exceptions regional executive coo chro cfo chief bureaucracy corporate deep mode template"),
                S("cleaning").For("economy_cleaning").Need("economy").Opts("economy_cleaning").Also("cleaners contract"),
                S("sale").For("economy_sale").Need("economy").Opts("economy_sale").Also("sell buyer offer"),
                S("pricepage").For("price_page").Opts("price_page_live").Also("lowest market price pricing page bizman yellow warning retail price rivals cheapest"),
                S("ownbank").For("economy_ownbank").Need("economy").Opts("economy_bank").Also("bank licence deposits savers loans regulator capital fund"),
                S("bankbranch").For("economy_bank_branch").Need("economy").Opt("economy_bank_branch", "economy_bank")
                    .Also("bank branch branches teller tellers counter customers accounts deposit withdraw loan high street"),
                S("bankrisk").For("economy_bank_risk").Need("economy").Opt("economy_bank_risk", "economy_bank")
                    .Also("bank risk recession slowdown defaults run regulator watch capital ratio dividends credit card cards trading desk brokerage hard standard"),
                S("ui").For("ui").Need("living_population").Main("ui_interface").Opt("ui_motion", "ui_interface").Opt("ui_needs_size", "ui_interface").Opt("ui_needs_place", "ui_interface")
                    .Also("rlo interface design look ledger newspaper fonts serif motion calm animation contacts gallery dark light theme"),
                S("living").For("living", "population").Main("living_population").Opt("living_desks", "living_population")
                    .Also("living population economy overhaul desk desks session sessions meeting team morale output burnout office manager delegate mini screen")
                    .Also("living_population", "residents people households census births deaths migration commuters jobs unemployment vacancies")
                    .Also("living_population", "housing landlord landlords tax taxes spending customers demand district districts who contributes")
                    .With("population_demand"),   // the Guide's page on where the businesses' customers come from
                S("studio").For("studio").Opt("living_studio", "living_population").Opt("tech_game_pace", "living_studio")
                    .Also("game studio games genre platform console mobile pc hype trailer expo review score critics sales piracy drm patch update dlc sequel port publisher bonus royalty rival"),
                S("firms").For("firms", "tech_research").Opt("living_firms", "living_population").Opt("tech_research", "living_firms")
                    .Also("software studio consultancy cybersecurity security ai lab model web agency design studio data centre cloud market share rivals "
                        + "startups sprint outage tender pitch incident training benchmark capacity power failover portfolio"),
                S("partners").For("tech_partners").Opt("tech_partners", "living_firms", "living_desks")
                    .Also("partner partners partnership alliance backing deal work points profit share costs advance reach signpost"),
                S("schemes").For("schemes").Opt("living_schemes", "living_population")
                    .Also("fraud scam scheme schemes laundering launder bribe bribes bribery gift secret inquiry investigation trial insurance claim expense books club cash "
                        + "favour judge investigator councillor rival fund"),
                S("trips").For("trips", "coldstore").Opt("living_trips", "living_population").Opt("living_spoilage", "living_population")
                    .Opt("living_spoilage_pace", "living_population", "living_spoilage")
                    .Opt("living_spoilage_give", "living_population", "living_spoilage")
                    .Opt("living_cold_rooms", "living_population", "living_spoilage")
                    .Opt("living_cold_fridges", "living_population", "living_spoilage")
                    .Opt("living_delivery_days", "living_population")
                    .Also("logistics route routes delivery deliveries trip trips van truck vehicle driver fuel departure warehouse spoil spoilage spoiled shelf life fresh fridge freezer "
                        + "food cold room store chilled frozen planner delivery days importer wholesaler weekly"),
                S("parties").For("parties").Opt("living_parties", "living_population")
                    .Also("party parties host guests friends invite invitation dinner drinks staff event lunch evening team day morale satisfaction standing company"),
                S("partiespaid").For("parties_paid").Opt("wealth_party", "wealth", "living_parties")
                    .Also("party parties pay paid fee guests crowd hired strangers vip table nightclub bar lavish favour contact"),
                S("suppliers").For("suppliers").Opt("living_suppliers", "living_population")
                    .Also("supplier suppliers wholesaler wholesale contract contracts fixed price take or pay delivery deliveries late short shortage stock order goods buyer"),
                S("rivalsseen").For("rivals_seen").Opt("living_rivals_seen", "living_population")
                    .Also("rival rivals owner owners tycoon seen sighting sightings car cars luxury lunch dinner restaurant beach hamptons weekend society gossip flare paper greet hello"),
                S("endscale").For("economy_endscale").Opts("economy_endscale")
                    .Also("end game late scale billions hyperscaler cloud data centre racks broadband network fibre bank maintenance upkeep crews staff payback"),
                S("brands").For("economy_brands").Need("economy").Opts("economy_brands").Also("chain franchise"),
                S("holding").For("economy_holding").Need("economy").Opt("economy_holding", "living_population", "living_desks")
                    .Also("group merger acquisition pool subsidiary subsidiaries head office board incorporate"),
                S("boards").For("economy_boards").Need("economy").Opt("economy_holding_boards", "economy_holding")
                    .Also("merger merge boards talks investors venture cap table shareholders vote fairness opinion exchange ratio premium dilution control listed"),
                S("rivals").For("rivals").Main("rivals").Opts("rivals_strength", "rivals_first", "rivals_holdings", "rivals_board")
                    .Also("rival rivals tycoon tycoons competitor competitors rich list richest takeover outbid poach lobby lawsuit sue press end game late game buildings property ranking fortune"),
                S("online").For("economy_online").Need("economy").Opts("economy_online").Opt("economy_online_wait_notes", "economy_online").Also("web shop orders delivery internet"),
                S("people").For("tech_people").Opts("tech_people").Opt("tech_seat_hires", "tech_people").Opt("tech_manager", "tech_people")
                    .Also("professionals staff employees skills skill percent role promotion review course certificate notice severance lay off poach desk seat shift schedule hire")
                    .Also("manager managers balance roles move bulk targets replace rehire flag burnout idle"),
                S("jobsboard").For("tech_jobs").Opt("tech_jobs", "tech_people").Opt("tech_search_rush", "tech_jobs")
                    .Also("jobs board hire hiring recruit recruitment applicants interview offer headhunter search labour market candidates rush rushed faster sooner quicker expedite days saved"),
                S("techsector").For("tech_sector").Opt("tech_sector", "tech_people").Opt("tech_offer_notes", "tech_sector").Opt("tech_infra_offer", "tech_sector")
                    .Opt("tech_deal_kinds", "tech_sector").Opt("tech_profit_ai", "tech_sector").Opt("tech_profit_other", "tech_sector")
                    .Also("tech software saas app game studio consultancy cybersecurity security breach outage product subscription contract tender developer")
                    .Also("tech_profit_ai", "profit profits revenue earnings takings margin money easier models")
                    .Also("tech_profit_other", "profit profits revenue earnings takings margin money easier"),
                S("techdeploy").For("tech_deploy").Opt("tech_deployments", "tech_sector")
                    .Also("deploy deployment deployments client clients licence royalty exclusive pilot meeting department company marks accuracy reliability product"),
                S("techsupport").For("tech_support").Opt("tech_support", "tech_sector")
                    .Also("support customer service helpdesk tickets agents team lead account manager service level basic standard premium churn satisfaction outsourcing contract "
                          + "handover support only"),
                S("startups").For("tech_startups").Opt("tech_startups", "tech_sector")
                    .Also("startup startups venture capital vc angel fund pitch term sheet valuation equity round board shares options dilution"),
                S("techsites").For("tech_sites").Opt("tech_site_rooms", "tech_sector").Opts("tech_site_hq").Opt("tech_site_cloud", "tech_sector").Opt("tech_site_offices", "tech_sector")
                    .Also("data centre data center server servers rack racks cooling headquarters hq lobby reception office cloud hyperscaler sign buildings"),
                S("dealer").For("economy_dealer").Need("economy").Opts("economy_dealer", "economy_dealer_floor").Opt("economy_dealer_other_cars", "economy_dealer")
                    .Also("car dealership showroom auction wholesale used cars finance warranty")
                    .Also("economy_dealer_floor", "visitors customers floor salesperson bay bays camera photo")
                    .Also("economy_dealer_other_cars", "cars of other mods modded workshop empire motors mustang bmw add-on shaders pink"),
                S("construction").For("construction").Opt("construction", "civic_construction").Opt("construction_developers", "construction")
                    .Opt("construction_land_tax", "construction").Opt("construction_risks", "construction")
                    .Opt("construction_show_flats", "construction").Opt("construction_renovations", "construction").Opt("construction_city", "construction")
                    .Opt("construction_redevelop", "construction").Opt("construction_city_redevelop", "construction")
                    .Also("demolish demolition knock down redevelop redevelopment join assemble split extension storeys convert conversion change of use cleared")
                    .Opt("construction_track", "construction")
                    .Also("objectives objective tasks task hud show on map destination where marker")
                    .Also("show flat flats viewing viewings buyer buyers sales agent renovation renovate refit refurbish hoarding")
                    .Also("builder builders building company land lot lots plot plots project plans architect planning permission appeal inspector inspection")
                    .Also("crew crews foreman tender tenders developer developers rival rivals merchant materials crane yard flats loan investor ribbon"),
                S("buildrivals").Guide("construction").Need("construction").Opts("construction_absorb")
                    .Also("buy absorb acquire takeover subsidiary rival builder builders firm firms keep front desk receptionist price"),
                S("buildmode").Guide("construction").Need("construction").Opts("construction_buildmode").Opt("construction_growth", "construction_buildmode")
                    .Opt("construction_parking", "construction_buildmode")
                    .Also("parking lot lots car park carpark bays pay machine lease leases garage")
                    .Also("build mode zoning zone zones cells cell squares grid cities skylines demand bulldoze")
                    .Also("grow growth growables let it grow tier basic standard premium tenants condition run down brush rectangle fill unzone"),
                S("offices").For("office_space").Opts("office_conversion").Also("office offices shop shops empty space building buildings convert vacant"),
                S("estate").For("economy_estate").Need("economy").Opts("economy_estate", "economy_estate_hotel", "economy_estate_hire", "economy_estate_rent")
                    .Also("buildings landlord tenant letting rent rental income").Also("economy_estate", "rent tenant landlord letting"),
                S("parkspaces").For("parking_spaces").Opt("parking_spaces", "economy_estate").Also("parking space spaces car park garage underground buy bay spot hourly charge"),
                S("carsupply").For("economy_dealer_supply").Opt("economy_dealer_supply", "economy_dealer")
                    .Also("supplier suppliers wholesaler importer car showroom dealership delivery order standing order manager stock"),
                S("estateflats").For("economy_estate_flats").Opt("economy_estate_flats", "economy_estate")
                    .Also("flat flats studio studios apartment apartments home buy own mortgage deposit lease service charge landlord let tenant first home affordable cheap"),
                S("estateduties").For("economy_estate_duties").Opt("economy_estate_duties", "economy_estate")
                    .Also("landlord tenants satisfaction repairs repair maintenance complaints inspection inspector fine arrears payment plan reminder eviction letting agent property manager flip"),
                S("bizevents").For("business").Main("business_pressure").Opts("business_frequency", "business_easy").Also("trouble pressure competition"),
                S("bizkinds").Guide("business").Need("business_pressure").Opts("business_rivals", "business_racket", "business_inspections", "business_staff",
                    "business_suppliers", "business_customers", "business_audit", "business_opportunities").Also("trouble competition"),
                S("interiors").For("interiors").Main("interiors").Opts("interiors_prices_strength", "interiors_wear_strength", "interiors_standing", "interiors_staff")
                    .Also("interior design decor decoration plants paintings lighting wear refresh shabby furniture bizman tab income takings prices slider"),
                S("interiorstd").For("interiors_standard").Need("interiors").Opts("interiors_standard_strength", "interiors_basket")
                    .Also("district standard minimum complaints basket products reward strength slider income customers"),
                S("interiordecor").For("interiors_decor").Need("interiors").Opts("interiors_decor_strength").Also("decor ambience customers footfall clients office strength slider"),
                S("loyalty").For("loyalty").Opts("loyalty")
                    .Also("loyalty card cards members points rewards scheme repeat customers regulars sign up members day bizman tab chain brand"),
                S("designs").For("designs").Opts("designs")
                    .Also("ready made design designs interior installation installer firm layout furniture fit out showroom studio academy office shop"),
                S("goods").For("goods").Opts("goods")
                    .Also("goods gym protein shake bar supplements shaker bottle flowers roses lilies tulips orchids sunflower lavender daisy florist gift shop valentine"),
                S("newshops").For("newshops").Opts("new_shops")
                    .Also("new shops kinds business types ice cream parlour gelato tea bar bubble tea slush tobacconist tobacco vape cigarettes cigars bizman start")),

            G("controls",
                S("keys").For("keys").Buttons("reallife_keys_reset", "reallife_keys_camera_toggle", "reallife_keys_interact", "reallife_keys_interact_alt",
                    "reallife_keys_free_cursor", "reallife_keys_look_behind", "reallife_keys_gentle_throttle", "reallife_keys_photo_mode",
                    "reallife_keys_phone", "reallife_keys_driver")
                    .Also("key bindings shortcuts hotkeys rebind keyboard"),
                S("mouse").Guide("camera").Opt("camera_mouselook", "camera_enabled").Opt("camera_sensitivity", "camera_mouselook").Opts("enter_with_key")
                    .Also("input look cursor"),
                S("onfoot").For("walking").Opts("walk_toggle").Buttons("reallife_keys_walk").Also("walk walking run running pace slow stroll speed sprint toggle")),

            G("performance",
                S("speed").For("performance").Opts("perf_refraction", "perf_sky_updates", "perf_stale_lights", "perf_far_districts", "perf_view_radius",
                    "perf_far_props", "perf_textures_whole", "perf_mod_cull").Also("fps frame rate lag stutter slow faster"),
                S("render").Guide("performance").Opts("render_shadow_reach", "render_shadow_cascades", "render_lod_reach")
                    .Also("graphics shadows shadow distance cascades level of detail lod models quality fps"),
                S("graphics").For("graphics").Opts("graphics_look", "graphics_cost")
                    .Also("realistic graphics look picture filmic natural vivid colour light sun night haze fog shadows contact glow bloom tone grading"),
                S("picture").For("visuals").Main("visuals_enabled").Opts("visuals_saturation", "visuals_contrast", "visuals_bloom", "visuals_detail")
                    .Also("graphics colour visuals quality")),

            G(TroubleId,
                S("savetools").For("savetools").Buttons("reallife_meta_repair_button", "reallife_meta_resetdata_button", "reallife_meta_remove_button")
                    .Also("uninstall remove backup save"),
                S("diagnostics").For("diagnostics").Opts("dev_diagnostics", "show_test_tools").Buttons("reallife_meta_check_button", "reallife_guard_button", "reallife_meta_welcome_button")
                    .Also("debug log developer"),
                S("multiplayer").For("multiplayer").Buttons("reallife_gp_tell_button", "reallife_gp_city_button")
                    .Also("going public multiplayer online friends host guest session"),
                S("measure").Guide("performance").Opts("perf_step_timing").Buttons("reallife_perf_probe_button", "reallife_perf_bench_button4",
                    "reallife_keys_perf_probe", "reallife_keys_perf_bench", "reallife_keys_character_report")
                    .Also("benchmark fps developer keys"),
                S("newground").For("newground").Opts("newground_test_road").Also("new ground walking mesh navmesh roads lanes traffic parking district developer"),
                S("tuning").Guide("driving").Opts("car_handling_softness", "car_handling_bounce", "car_handling_roll", "car_handling_grip", "car_handling_steering",
                    "car_handling_brakes").Also("handling suspension springs dampers roll grip steering brakes developer sliders")),
        };

        // The RLO interface's switch for each screen (Ui/UiScreenSwitches): a section of them after the interface's own,
        // built from the screens' entries, so a screen that asks for a switch needs no line here. After Groups, so it is there.
        private static readonly bool ScreensPlaced = PlaceScreens();

        private static bool PlaceScreens()
        {
            TreeGroup group = null;
            int at = -1;
            foreach (TreeGroup g in Groups)
            {
                for (int i = 0; i < g.Sections.Count; i++)
                {
                    if (g.Sections[i].Id == "ui")
                    {
                        group = g;
                        at = i + 1;
                    }
                }
            }
            if (group == null)
            {
                return false;
            }
            foreach (string id in Ui.UiScreenSwitches.Sections)
            {
                string[] rows = Ui.UiScreenSwitches.OptionIds(id);
                if (rows.Length == 0)
                {
                    continue;
                }
                TreeSection section = S(id).Guide("ui").Need("living_population", "ui_interface");
                foreach (string row in rows)
                {
                    section.Opt(row, "ui_interface");
                }
                section.Also("rlo interface screen screens switch back game own classic broken old look");
                section.Group = group;
                group.Sections.Insert(at++, section);
            }
            return true;
        }

        private static Dictionary<string, TreeSection> _byRow;
        private static Dictionary<string, TreeRow> _rows;
        private static Dictionary<string, TreeSection> _byFeature;

        private static void Index()
        {
            if (_byRow != null)
            {
                return;
            }
            var byRow = new Dictionary<string, TreeSection>(StringComparer.Ordinal);
            var rows = new Dictionary<string, TreeRow>(StringComparer.Ordinal);
            var byFeature = new Dictionary<string, TreeSection>(StringComparer.Ordinal);
            foreach (TreeGroup group in Groups)
            {
                foreach (TreeSection section in group.Sections)
                {
                    foreach (TreeRow row in section.Rows)
                    {
                        if (!byRow.ContainsKey(row.Id))   // (placed twice: the first place counts, and the check fails)
                        {
                            byRow[row.Id] = section;
                            rows[row.Id] = row;
                        }
                    }
                    foreach (string feature in section.Features)
                    {
                        if (!byFeature.ContainsKey(feature))
                        {
                            byFeature[feature] = section;
                        }
                    }
                }
            }
            _rows = rows;
            _byFeature = byFeature;
            _byRow = byRow;
        }

        /// <summary>The section a row stands in (an option id or a button's label key), or null if nothing claims it.</summary>
        public static TreeSection SectionOf(string rowId)
        {
            Index();
            return rowId != null && _byRow.TryGetValue(rowId, out TreeSection section) ? section : null;
        }

        public static TreeRow Row(string rowId)
        {
            Index();
            return rowId != null && _rows.TryGetValue(rowId, out TreeRow row) ? row : null;
        }

        /// <summary>The section a feature's test tools are grouped under, or null.</summary>
        public static TreeSection SectionOfFeature(string featureId)
        {
            Index();
            return featureId != null && _byFeature.TryGetValue(featureId, out TreeSection section) ? section : null;
        }

        public static TreeGroup Group(string id)
        {
            foreach (TreeGroup group in Groups)
            {
                if (group.Id == id)
                {
                    return group;
                }
            }
            return null;
        }

        /// <summary>How many sections and rows a group declares. The settings sidebar uses these, not a picture's counts.</summary>
        public static void Counts(TreeGroup group, out int sections, out int options)
        {
            sections = 0;
            options = 0;
            if (group == null)
            {
                return;
            }
            sections = group.Sections.Count;
            for (int i = 0; i < group.Sections.Count; i++)
            {
                options += group.Sections[i].Rows.Count;
            }
        }

        /// <summary>The Guide page that explains a section. Null when the section has nothing of its own to open.</summary>
        public static string GuidePage(TreeSection section)
        {
            if (section == null)
            {
                return null;
            }
            if (section.Id == "guide")
            {
                return "start";
            }
            if (section.Id == "presets")
            {
                return "presets";
            }
            if (section.Id == "help")
            {
                return "trouble";
            }
            return section.GuideFeature != null ? "feature_" + section.GuideFeature : null;
        }
    }
}
