namespace RealLifeOverhaul.Goods
{
    /// <summary>The locale keys of the goods, written out whole so the text checks find them. The goods' own names are their item names (GoodsCatalogue).</summary>
    public static class GoodsText
    {
        public const string Header = "reallife_goods_header";                        // the options page's group
        public const string Enabled = "reallife_goods_enabled";                      // the option
        public const string TestSay = "reallife_goods_test_say";                     // the test button: are the goods there
        public const string TestToday = "reallife_goods_test_today";                 // the test button: today's holiday and the roses' and sunflowers' sales
        public const string SayOk = "reallife_goods_say_ok";                         // {count} goods, {shelves} shelves, {wholesale} wholesale stores, {rivals} rival shops
        public const string SayOff = "reallife_goods_say_off";                       // {count} goods exist, not sold (the option is off)
        public const string SayMissing = "reallife_goods_say_missing";               // {count} of {all} goods ready
        public const string SayNoLooks = "reallife_goods_say_nolooks";               // this version of the game cannot be handed the goods' models
        public const string SaySession = "reallife_goods_say_session";               // not sold in this Going Public session
        public const string NotLoaded = "reallife_goods_not_loaded";                 // no city is loaded
        public const string TodayPlain = "reallife_goods_today_plain";               // {season}: no holiday, {rose}, {lily} and {sun} of their own sales
        public const string TodayValentine = "reallife_goods_today_valentine";       // Valentine's Day is near: {rose} of the roses' own sales
        public const string TodayMothers = "reallife_goods_today_mothers";           // Mother's Day is near: {lily} of the lilies' own sales
        public const string Season0 = "reallife_goods_season_0";                     // winter
        public const string Season1 = "reallife_goods_season_1";                     // spring
        public const string Season2 = "reallife_goods_season_2";                     // summer
        public const string Season3 = "reallife_goods_season_3";                     // autumn
        public const string CalValentine = "reallife_goods_cal_valentine";           // the calendar: Valentine's Day
        public const string CalMothers = "reallife_goods_cal_mothers";               // the calendar: Mother's Day
        public const string CalValentineSoon = "reallife_goods_cal_valentine_soon";  // the calendar: the run-up to Valentine's Day begins
        public const string CalMothersSoon = "reallife_goods_cal_mothers_soon";      // the calendar: the run-up to Mother's Day begins
        public const string CalValentineMore = "reallife_goods_cal_valentine_more";  // the calendar, at the right: which flowers sell best
        public const string CalMothersMore = "reallife_goods_cal_mothers_more";      // the same for Mother's Day
        public const string CalSoonMore = "reallife_goods_cal_soon_more";            // the calendar, at the right of a run-up's first day
        public const string NoteValentine = "reallife_goods_note_valentine";         // the notice a florist's owner gets when the run-up begins: {days}
        public const string NoteMothers = "reallife_goods_note_mothers";             // the same for Mother's Day
    }
}
