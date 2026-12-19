using System.Globalization;
using Extensions;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The tech sector's words: every figure it shows, written the same way in its apps, notifications and the Guide.</summary>
    public static class TechText
    {
        /// <summary>
        /// A contract under way's page line: the points it asks today (<see cref="FirmsRules.Need"/>, what the firm's day gives it first) and what it
        /// got yesterday, when the day has run since the save
        /// was loaded (the figure is not saved: with none, the ask alone).
        /// </summary>
        public static string ContractAsk(Contract w, int day)
        {
            int ask = FirmsRules.Need(w, day);
            bool known = w.Gave >= 0;
            string key = w.Monthly
                ? (known ? "reallife_tech_contract_ask_managed_got" : "reallife_tech_contract_ask_managed")
                : (known ? "reallife_tech_contract_ask_got" : "reallife_tech_contract_ask");
            return known ? Fill(key, "ask", ask.ToString(), "got", w.Gave.ToString()) : Fill(key, "ask", ask.ToString());
        }

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private const string Mod = "reallife";   // keys built from parts start with this, so the text check reads only whole keys

        public static string T(string key) => FinanceText.T(key);

        public static string T(string key, string name, string value) => FinanceText.T(key, name, value);

        public static string T(string key, string name, string value, string name2, string value2) => FinanceText.T(key, name, value, name2, value2);

        public static string Fill(string key, params string[] pairs) => FinanceText.Fill(key, pairs);

        public static string Pair(string labelKey, string value) => FinanceText.Pair(labelKey, value);

        /// <summary>
        /// The line that says a role sits at a desk: that a free desk and shifts are found for the hire when the hour's seating gives a hire of this role at this place
        /// a seat (the option on, a tech firm of the player's with shifts, a skill it hires under: TechDirector.SeatsHire, which the start note and the pass ask too);
        /// otherwise that the player gives them the shifts in BizMan.
        /// </summary>
        public static string SeatDesk(BuildingRegistration place, RoleDef role)
        {
            TechDirector director = TechDirector.Instance;
            return T(director != null && role != null && director.SeatsHire(place, role.GameSkill) ? "reallife_hire_seat_desk_auto" : "reallife_hire_seat_desk");
        }

        /// <summary>Why nobody at a firm can work (or worked yesterday) and what puts it right, in one line short enough for a notification.</summary>
        public static string IdleLine(Idle why, in FirmFacts f, bool yesterday)
        {
            switch (why)
            {
                case Idle.NoStaff: return T("reallife_tech_idle_no_staff");
                case Idle.NoWorkers: return T("reallife_tech_idle_no_workers");
                case Idle.NetNone: return T("reallife_tech_idle_net_none", "days", TechBridges.NetDaysNow().ToString(Inv));
                case Idle.NetInstalling: return T("reallife_tech_idle_net_installing", "day", f.NetWhen.ToString(Inv));
                case Idle.NetOutage: return T("reallife_tech_idle_net_outage", "time", Ui.UiClock.Hour(f.NetWhen % 24));
                case Idle.NoPower: return T(TechBridges.Try(TechBridges.UtilitiesByPhone) ? "reallife_tech_idle_no_power_app" : "reallife_tech_idle_no_power");
                case Idle.Shut: return T("reallife_tech_idle_shut");
                case Idle.NoHours: return T("reallife_tech_idle_no_hours");
                case Idle.NoStations: return T("reallife_tech_idle_no_stations");
                case Idle.NoShifts: return T("reallife_tech_idle_no_shifts");
                case Idle.DayOff: return T("reallife_tech_idle_day_off");
                case Idle.Away: return T("reallife_tech_idle_away");
                default: return string.Empty;
            }
        }

        /// <summary>Whole money, as the Finance app writes a day's figure.</summary>
        public static string Money(long whole) => FinanceText.Money(whole);

        /// <summary>A sum kept in cents, in whole units.</summary>
        public static string Cents(long cents) => FinanceText.Money(cents / 100f);

        /// <summary>A rate kept in cents, with its cents: "$34.50".</summary>
        public static string Rate(int cents) => (cents / 100f).ToCurrencyFormat();

        public static string Percent(int whole) => whole.ToString(Inv) + "%";

        /// <summary>Thousandths of a point as a whole per cent: "62%".</summary>
        public static string Score(int thousandths) => (thousandths / 1000).ToString(Inv) + "%";

        /// <summary>Basis points as a per cent: "12%", "1.5%".</summary>
        public static string Bp(int bp) => (bp / 100f).ToString("0.#", Inv) + "%";

        /// <summary>Thousandths as a per cent: "65%".</summary>
        public static string Mille(int thousandths) => (thousandths / 10f).ToString("0", Inv) + "%";

        /// <summary>
        /// A chance in thousandths as a per cent with the decimal a small one needs ("2%", "0.3%"); the data centre tiers' outage chances (20, 10, 3 and 1 in a thousand a day)
        /// would show as 2%, 1%, 0% and 0% through <see cref="Mille"/>, which rounds to whole per cents.
        /// </summary>
        public static string Chance(int thousandths) => (thousandths / 10f).ToString("0.#", Inv) + "%";

        /// <summary>A share in parts per million as a percentage, with the decimals a small share needs ("0.04%", "12.5%").</summary>
        public static string Share(int ppm) => (ppm / 10000f).ToString(ppm < 10000 ? "0.##" : "0.#", Inv) + "%";

        public static string Whole(long n) => n.ToString("N0", Inv);

        /// <summary>Game minutes as hours and minutes, in the words the study's time uses ("3h 05m").</summary>
        public static string Minutes(int minutes) => T("reallife_study_hours_minutes", "hours", (minutes / 60).ToString(Inv), "minutes", (minutes % 60).ToString("00", Inv));

        public static string Role(int role) => T(Mod + "_talent_role_" + TalentCatalogue.Role(role).Key);

        public static string Level(int level) => T(Mod + "_talent_level_" + TalentCatalogue.LevelKeys[TalentCatalogue.Clamp(level, 0, TalentCatalogue.Levels - 1)]);

        public static string Skill(int skill) => T(Mod + "_talent_skill_" + TalentCatalogue.Skills[TalentCatalogue.Clamp(skill, 0, TalentCatalogue.SkillCount - 1)]);

        public static string School(int school) => T(Mod + "_talent_school_" + TalentCatalogue.SchoolKeys[TalentCatalogue.Clamp(school, 0, TalentCatalogue.Schools - 1)]);

        public static string Cert(int cert) => T(Mod + "_talent_cert_" + TalentCatalogue.Certs[TalentCatalogue.Clamp(cert, 0, TalentCatalogue.CertCount - 1)].Key);

        /// <summary>reallife_talent_family_{name}, the family's name in lower case.</summary>
        public static string FamilyName(Family family) => T(Mod + "_talent_family_" + family.ToString().ToLowerInvariant());

        public static string FirmName(FirmKind kind) => T(Mod + "_tech_firm_" + kind.ToString().ToLowerInvariant());

        public static string ProductName(ProductKind kind) => T(Mod + "_tech_product_" + kind.ToString().ToLowerInvariant());

        public static string SegmentName(Segment segment) => T(Mod + "_tech_segment_" + segment.ToString().ToLowerInvariant());

        /// <summary>
        /// What a segment means for a product made for it: the list price a month a customer, how many buyers there are, how many of a consumer service's users pay, how many
        /// customers leave a month and how much support each thousand need a day. Every figure is the one the product is run by (FirmsCatalogue);
        /// <paramref name="price"/> is the list price as the page writes money.
        /// </summary>
        public static string SegmentMeans(Segment segment, string price, long now = -1)
        {
            int s = TalentCatalogue.Clamp((int)segment, 0, (int)Segment.Count - 1);
            bool live = now >= 0;   // the living economy's market, which has no cap: the buyers today in place of the old cap
            string[] pairs =
            {
                "price", price, live ? "now" : "market", Whole(live ? now : FirmsCatalogue.Market[s]), "paying", (FirmsCatalogue.ConsumerPaying / 10).ToString(Inv),
                "churn", Mille(FirmsCatalogue.Churn[s]), "tickets", FirmsCatalogue.Tickets[s].ToString(Inv)
            };
            string tail = live ? "_live" : string.Empty;
            return s == (int)Segment.Consumer ? Fill("reallife_tech_segment_means_consumer" + tail, pairs)
                : s == (int)Segment.Business ? Fill("reallife_tech_segment_means_business" + tail, pairs) : Fill("reallife_tech_segment_means_enterprise" + tail, pairs);
        }

        /// <summary>
        /// Whether the number of customers a segment sells to is a hard limit, said plainly: a hard cap with the living economy off, none with it on (the buyers follow the city, and
        /// <paramref name="now"/> is today's, -1 with it off).
        /// </summary>
        public static string SegmentLimit(Segment segment, long now)
        {
            int s = TalentCatalogue.Clamp((int)segment, 0, (int)Segment.Count - 1);
            return now >= 0 ? Fill("reallife_tech_segment_limit_soft", "now", Whole(now)) : Fill("reallife_tech_segment_limit_hard", "market", Whole(FirmsCatalogue.Market[s]));
        }

        public static string FocusName(Focus focus) => T(Mod + "_tech_focus_" + focus.ToString().ToLowerInvariant());

        public static string Work(WorkKind kind) => T(Mod + "_tech_work_" + kind.ToString().ToLowerInvariant());

        public static string StageName(WorkStage stage) => T(Mod + "_tech_stage_" + stage.ToString().ToLowerInvariant());

        /// <summary>A price tier, 0 to 2: "low", "standard", "premium".</summary>
        public static string Tier(int tier) => T(Mod + "_tech_tier_" + TalentCatalogue.Clamp(tier, 0, 2).ToString(Inv));

        /// <summary>A marketing level, 0 to 4, with its spend a day.</summary>
        public static string MarketingLevel(int level)
        {
            level = TalentCatalogue.Clamp(level, 0, FirmsCatalogue.MarketingDay.Length - 1);
            return T(Mod + "_tech_marketing_" + level.ToString(Inv), "amount", Money(Prices.At(FirmsCatalogue.MarketingDay[level] / 100)));
        }

        /// <summary>A game's size, 0 to 2.</summary>
        public static string Scope(int scope) => T(Mod + "_tech_scope_" + TalentCatalogue.Clamp(scope, 0, 2).ToString(Inv));

        public static string VentureName(Venture v) => T(Mod + "_vc_sector_" + v.ToString().ToLowerInvariant());

        public static string RoundName(RoundStage r) => T(Mod + "_vc_round_" + r.ToString().ToLowerInvariant());

        public static string StartupStateName(StartupState s) => T(Mod + "_vc_state_" + s.ToString().ToLowerInvariant());

        /// <summary>A data centre's tier of redundancy, 0 to 3: "Tier I" to "Tier IV".</summary>
        public static string InfraTier(int tier) => T(Mod + "_infra_tier_" + TalentCatalogue.Clamp(tier, 0, InfraCatalogue.Tiers - 1).ToString(Inv));

        public static string Work(int work) =>
            T(work == (int)Arrangement.Remote ? "reallife_talent_work_remote" : work == (int)Arrangement.Hybrid ? "reallife_talent_work_hybrid" : "reallife_talent_work_onsite");

        /// <summary>Days as whole 365-day years: "7 years", "1 year", "under a year".</summary>
        public static string Years(int days)
        {
            int years = days / 365;
            return years <= 0 ? T("reallife_talent_years_none") : years == 1 ? T("reallife_talent_years_one") : T("reallife_talent_years", "years", years.ToString(Inv));
        }

        /// <summary>The certificates held, joined by commas; "none" for none.</summary>
        public static string Certs(Profile p)
        {
            var b = new System.Text.StringBuilder(64);
            for (int c = 0; c < TalentCatalogue.CertCount; c++)
            {
                if (p.Has(c))
                {
                    if (b.Length > 0)
                    {
                        b.Append(", ");
                    }
                    b.Append(Cert(c));
                }
            }
            return b.Length > 0 ? b.ToString() : T("reallife_talent_none");
        }

        /// <summary>A line of a screen written in the game's words (its key filled with its names and values); null for no line.</summary>
        public static string Say(ViewLine line) => line == null ? null : Fill(line.Key, line.Pairs ?? System.Array.Empty<string>());

        /// <summary>
        /// The words about a product's next feature, for the old pages and the kit's alike (<see cref="ProductViews.NextFeature"/> chooses
        /// the line): its points still to put in, or that a model's work is done and the training is what it waits for. Null for a
        /// withdrawn product.
        /// </summary>
        public static string NextFeature(Product p, bool markets) => Say(ProductViews.NextFeature(p, markets));

        /// <summary>The words about why a product not on sale yet has no customers (<see cref="ProductViews.OffSale"/>); null for any other.</summary>
        public static string OffSale(Product p) => Say(ProductViews.OffSale(p));

        /// <summary>A game day as the Finance app writes one.</summary>
        public static string Day(int day) => FinanceText.Day(day);
    }
}
