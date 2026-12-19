using System.Collections.Generic;
using System.Globalization;
using BigAmbitions.Mods;
using Localizor;
using RealLifeOverhaul.Meta;
using UI.Notification;

namespace RealLifeOverhaul.Goods
{
    /// <summary>The goods' entry in the feature list, its keys written out whole as the options checks read them.</summary>
    public static class GoodsGuide
    {
        public static void Register()
        {
            Features.Add("goods", "reallife_meta_title_goods")
                .Group("reallife_goods_header")
                .About("reallife_guide_goods_about").Help("reallife_guide_goods")
                .Owns(Settings.GoodsId)
                .Data(GoodsLine.Key, GoodsLine.MarketKey)
                .Fact("goods_count", () => GoodsCatalogue.All.Length.ToString(CultureInfo.InvariantCulture))
                .Fact("goods_flowers", () => GoodsCatalogue.Flowers.ToString(CultureInfo.InvariantCulture))
                .Fact("goods_gym", () => (GoodsCatalogue.All.Length - GoodsCatalogue.Flowers).ToString(CultureInfo.InvariantCulture))
                .Fact("goods_runup", () => GoodsRules.RunUp(GameCalendar.DaysPerYear).ToString(CultureInfo.InvariantCulture))
                .Test("reallife_goods_test_say", "reallife_goods_test_today");
        }
    }

    /// <summary>The goods' place on the options page.</summary>
    public static class GoodsOptions
    {
        public static ModOptions AddGoods(this ModOptions options)
        {
            return options
                .AddHeader("reallife_goods_header")
                .AddToggle(Settings.GoodsId, "reallife_goods_enabled", Settings.Goods, GoodsDirector.Switch)
                .AddButton("reallife_goods_test_say", GoodsTests.Say)
                .AddButton("reallife_goods_test_today", GoodsTests.Today)
                .AddSplitter();
        }
    }

    /// <summary>The goods' test buttons: are the goods in the game, and what the season and the holidays make of their sales today.</summary>
    public static class GoodsTests
    {
        private const string Name = "Goods";

        /// <summary>Whether every good is an item of the game's and, where the goods trade, in its shops, on its shelves and in the ranges of wholesale stores and rivals.</summary>
        public static void Say()
        {
            int all = GoodsCatalogue.All.Length;
            int items = GoodsGame.Registered;
            bool option = Settings.Goods, looks = GoodsGame.LooksWhole;
            bool applied = GoodsDirector.Applied, on = GoodsDirector.On;
            bool ready = items == all && looks && (!option || !applied || !on || (GoodsGame.TypesGiven > 0 && GoodsGame.ShelvesGiven > 0));
            GoodsDirector.Logger?.Info(Name + " test (the goods): " + GoodsGame.Summary() + ", the option is " + (option ? "on" : "off") + ", the goods "
                                       + (on ? "trade" : "do not trade") + " here, the last save kept " + GoodsGame.SavedOut + " entries out of its file, the last load put "
                                       + GoodsGame.LoadedBack + " back, " + GoodsGame.Waiting + " rows wait for their place: " + (ready ? "PASS" : "FAIL"));
            if (items != all)
            {
                Notice(NotificationType.Warning, GoodsText.SayMissing, new Dictionary<string, string>(2)
                {
                    { "count", items.ToString(CultureInfo.InvariantCulture) }, { "all", all.ToString(CultureInfo.InvariantCulture) }
                });
                return;
            }
            if (!looks)
            {
                Notice(NotificationType.Warning, GoodsText.SayNoLooks, null);
                return;
            }
            if (SaveGameManager.Current == null || !applied)
            {
                Notice(NotificationType.Info, GoodsText.NotLoaded, null);
                return;
            }
            if (option && !on)
            {
                Notice(NotificationType.Info, GoodsText.SaySession, null);
                return;
            }
            Notice(on ? NotificationType.Success : NotificationType.Info, on ? GoodsText.SayOk : GoodsText.SayOff, new Dictionary<string, string>(4)
            {
                { "count", all.ToString(CultureInfo.InvariantCulture) }, { "shelves", GoodsGame.ShelvesGiven.ToString(CultureInfo.InvariantCulture) },
                { "wholesale", GoodsGame.WholesalersListed.ToString(CultureInfo.InvariantCulture) }, { "rivals", GoodsGame.RivalsListed.ToString(CultureInfo.InvariantCulture) }
            });
        }

        /// <summary>Today's season and holiday, and the roses', lilies' and sunflowers' sales against their own.</summary>
        public static void Today()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null || !ModState.Loaded)
            {
                Notice(NotificationType.Info, GoodsText.NotLoaded, null);
                return;
            }
            int year = GameCalendar.DaysPerYear;
            int doy = CalendarRules.DayOfYear(save.Day, year);
            int season = CalendarRules.Season(save.Day, year);
            int holiday = GoodsRules.HolidayOn(doy, year);
            GoodDef rose = GoodsCatalogue.ById("rosered"), lily = GoodsCatalogue.ById("lilywhite"), sun = GoodsCatalogue.ById("sunflower");
            int roseNow = GoodsRules.Factor(rose, season, doy, year), lilyNow = GoodsRules.Factor(lily, season, doy, year), sunNow = GoodsRules.Factor(sun, season, doy, year);
            bool written = !GoodsDirector.On || (GoodsGame.RatioOf(GoodsCatalogue.IndexOf(rose), out float now, out float own)
                                                 && System.Math.Abs(now - own * roseNow / 1000f) < 0.0005f);
            GoodsDirector.Logger?.Info(Name + " test (today): day " + save.Day + ", day " + doy + " of a " + year + " day year, season " + season + ", holiday " + holiday
                                       + ", the red rose at " + roseNow + "/1000 of its own sales, the white lily at " + lilyNow + ", the sunflower at " + sunNow
                                       + ", the red rose's ratio in the game " + (written ? "is the day's" : "is not the day's") + ": " + (written ? "PASS" : "FAIL"));
            string key = holiday == 1 ? GoodsText.TodayValentine : holiday == 2 ? GoodsText.TodayMothers : GoodsText.TodayPlain;
            Notice(NotificationType.Info, key, new Dictionary<string, string>(4)
            {
                { "season", ("reallife_goods_season_" + season.ToString(CultureInfo.InvariantCulture)).GetLocalization() },
                { "rose", Percent(roseNow) }, { "lily", Percent(lilyNow) }, { "sun", Percent(sunNow) }
            });
        }

        /// <summary>
        /// The first day of a holiday's run-up: a player with a florist or a gift shop of their own is told, so the shop can be
        /// stocked in time. Called once at the turn of a day, behind it.
        /// </summary>
        public static void TellRunUp(GameInstance save)
        {
            int year = GameCalendar.DaysPerYear, run = GoodsRules.RunUp(year);
            int inYear = CalendarRules.DayOfYear(save.Day, year);
            string key = inYear == GoodsRules.HolidayDay(GoodsRules.ValentineDay, year) - run ? GoodsText.NoteValentine
                : inYear == GoodsRules.HolidayDay(GoodsRules.MothersDay, year) - run ? GoodsText.NoteMothers : null;
            if (key == null || !GoodsGame.PlayerSellsFlowers(save))
            {
                return;
            }
            Notice(NotificationType.Info, key, new Dictionary<string, string>(1) { { "days", run.ToString(CultureInfo.InvariantCulture) } });
        }

        private static string Percent(int thousandths)
        {
            return (thousandths / 10).ToString(CultureInfo.InvariantCulture) + "%";
        }

        private static void Notice(NotificationType kind, string key, Dictionary<string, string> data)
        {
            Notifications.Show(kind, key, data, 8f);
        }
    }
}
