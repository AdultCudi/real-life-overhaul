using System;
using RealLifeOverhaul.Calendar;
using RealLifeOverhaul.Family;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The calendar's birthdays of the people the player has met and of their children (in the family's own year), and
        /// the day each week the children cost. Read only; asked when the calendar is shown.
        /// </summary>
        internal static class CalendarPeople
        {
            internal static void Add(CalendarDirector calendar)
            {
                calendar.AddSource(Birthdays);
                calendar.AddSource(Kids);
            }

            private static readonly PeopleBirthdays Birthdays = new PeopleBirthdays();
            private static readonly ChildrenDays Kids = new ChildrenDays();

            private sealed class PeopleBirthdays : ICalendarSource
            {
                public string Id => "people";

                public bool Available => Settings.Social && SocialState.Loaded;

                public void Collect(int fromDay, int toDay, CalendarList into)
                {
                    int year = SocialPlaces.DaysPerYear;
                    for (int i = 0; i < SocialState.Count; i++)
                    {
                        SocialPerson p = SocialState.People[i];
                        if (p == null || !p.Met || string.IsNullOrEmpty(p.Name))
                        {
                            continue;
                        }
                        for (int day = MonthViewRules.DayOfYearFrom(p.Birthday, fromDay, year); day <= toDay; day += year)
                        {
                            CalendarEntry e = into.Add(Id, i, day, CalendarGroup.Time, day);
                            if (e != null)
                            {
                                e.Title = CalendarText.T("reallife_calendar_birthday_title", "name", p.Name);
                                e.Value = CalendarText.T("reallife_calendar_birthday_age", "age", SocialRules.AgeOn(p.Age, p.AgeDay, p.Birthday, day, year).ToString());
                            }
                        }
                    }
                }
            }

            private sealed class ChildrenDays : ICalendarSource
            {
                public string Id => "children";

                public bool Available => Settings.Family && Settings.FamilyChildren && FamilyState.Loaded && FamilyState.S != null && SaveGameManager.Current != null;

                public void Collect(int fromDay, int toDay, CalendarList into)
                {
                    FamilySave s = FamilyState.S;
                    int today = SaveGameManager.Current.Day, year = Math.Max(1, Children.DaysPerYear);
                    bool any = false;
                    for (int i = 0; i < s.Children.Count; i++)
                    {
                        ChildRecord c = s.Children[i];
                        if (c == null || c.Grown)
                        {
                            continue;
                        }
                        any = true;
                        int turns = ChildYearRules.Turning(c.Age, year);
                        for (int day = today + ChildYearRules.BirthdayIn(c.Age, year), age = turns; day <= toDay && age <= (int)FamilyBalance.GrownUp; day += year, age++)
                        {
                            CalendarEntry e = into.Add(Id, i, day, CalendarGroup.Time, day);
                            if (e != null)
                            {
                                e.Title = CalendarText.T("reallife_calendar_birthday_title", "name", c.Name);
                                e.Value = CalendarText.T("reallife_calendar_birthday_age", "age", age.ToString());
                            }
                        }
                    }
                    if (!any)
                    {
                        return;
                    }
                    int cost = Children.WeekCharges(out _, out _, out _);
                    if (cost <= 0)
                    {
                        return;
                    }
                    for (int day = MonthViewRules.FirstFrom(Math.Max(today, (s.LastWeekDay > 0 ? s.LastWeekDay : today + 1) + 7), 7, fromDay); day <= toDay; day += 7)
                    {
                        CalendarEntry e = into.Add(Id, 100, day, CalendarGroup.Money, day);
                        if (e != null)
                        {
                            e.Sign = -1;
                            e.Amount = cost;
                            e.Title = CalendarText.T("reallife_calendar_children_week_title");
                        }
                    }
                }
            }
        }
    }
}
