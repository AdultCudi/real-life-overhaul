using RealLifeOverhaul.Calendar;
using RealLifeOverhaul.Goods;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The calendar's two flower holidays (Scripts/Goods): Valentine's Day and Mother's Day on their days of the year the save
        /// has, and the day the florists' run-up to each begins, with which flowers sell more. Shown while the goods trade in the
        /// city. Read only, from the day; asked when the calendar is shown.
        /// </summary>
        internal static class CalendarGoods
        {
            private const int RowHoliday = 1, RowRunUp = 2;

            internal static void Add(CalendarDirector calendar)
            {
                calendar.AddSource(Days);
            }

            private static readonly HolidayDays Days = new HolidayDays();

            private sealed class HolidayDays : ICalendarSource
            {
                public string Id => "goods";

                public bool Available => Settings.Goods && GoodsDirector.On;

                public void Collect(int fromDay, int toDay, CalendarList into)
                {
                    int year = GameCalendar.DaysPerYear, run = GoodsRules.RunUp(year);
                    int valentine = GoodsRules.HolidayDay(GoodsRules.ValentineDay, year), mothers = GoodsRules.HolidayDay(GoodsRules.MothersDay, year);
                    for (int day = fromDay; day <= toDay; day++)
                    {
                        int inYear = CalendarRules.DayOfYear(day, year);
                        if (inYear == valentine || inYear == mothers)
                        {
                            bool first = inYear == valentine;
                            CalendarEntry e = into.Add(Id, RowHoliday, day, CalendarGroup.City, day);
                            if (e != null)
                            {
                                e.Title = CalendarText.T(first ? GoodsText.CalValentine : GoodsText.CalMothers);
                                e.Value = CalendarText.T(first ? GoodsText.CalValentineMore : GoodsText.CalMothersMore);
                            }
                        }
                        else if (inYear == valentine - run || inYear == mothers - run)
                        {
                            CalendarEntry e = into.Add(Id, RowRunUp, day, CalendarGroup.City, day);
                            if (e != null)
                            {
                                e.Title = CalendarText.T(inYear == valentine - run ? GoodsText.CalValentineSoon : GoodsText.CalMothersSoon);
                                e.Value = CalendarText.T(GoodsText.CalSoonMore);
                            }
                        }
                    }
                }
            }
        }
    }
}
