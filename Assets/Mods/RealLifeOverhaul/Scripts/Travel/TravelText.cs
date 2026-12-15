using System.Collections.Generic;
using Extensions;
using Localizor;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>Travel's locale lines with their {names} filled in. Every call builds a string, so never per frame.</summary>
    public static class TravelText
    {
        public static string T(string key) => key.GetLocalization();

        public static string T(string key, string name, string value)
        {
            return key.GetLocalization().Replace("{" + name + "}", value);
        }

        public static string T(string key, string name, string value, string name2, string value2)
        {
            return key.GetLocalization().Replace("{" + name + "}", value).Replace("{" + name2 + "}", value2);
        }

        public static string T(string key, string name, string value, string name2, string value2, string name3, string value3)
        {
            return T(key, name, value, name2, value2).Replace("{" + name3 + "}", value3);
        }

        public static string T(string key, string name, string value, string name2, string value2, string name3, string value3, string name4, string value4)
        {
            return T(key, name, value, name2, value2, name3, value3).Replace("{" + name4 + "}", value4);
        }

        public static string T(string key, string name, string value, string name2, string value2, string name3, string value3, string name4, string value4, string name5, string value5)
        {
            return T(key, name, value, name2, value2, name3, value3, name4, value4).Replace("{" + name5 + "}", value5);
        }

        public static string Money(float amount) => amount.ToCurrencyFormat();

        public static string Number(int value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The hour as the game writes times of day.</summary>
        public static string Hour(int hour) => (hour % 24).GetFormattedTime(0f);

        /// <summary>A minute of the day as the game writes times of day.</summary>
        public static string Clock(int minuteOfDay)
        {
            int minutes = ((minuteOfDay % 1440) + 1440) % 1440;
            return (minutes / 60).GetFormattedTime(minutes % 60);
        }

        /// <summary>A day by its place from today: "today", "tomorrow" or the day of the week.</summary>
        public static string DayWords(int day)
        {
            int today = TimeHelper.CurrentDay;
            return day == today ? T("reallife_travel_day_today") : day == today + 1 ? T("reallife_travel_day_tomorrow") : TravelEffects.DayName(day);
        }

        /// <summary>A day for the agent's pages: "today", "tomorrow", or "Saturday, in 3 days".</summary>
        public static string DayLabel(int day)
        {
            int ahead = day - TimeHelper.CurrentDay;
            return ahead <= 1 ? DayWords(day) : T("reallife_travel_day_in", "day", TravelEffects.DayName(day), "days", Number(ahead));
        }

        /// <summary>
        /// A flight's moment as the player says it: "today at 07:00", "tomorrow at 10:00", and from the second day on the weekday with the
        /// count, "Saturday at 07:00, in 3 days", so that two Saturdays are never mistaken for one another.
        /// </summary>
        public static string When(int day, int minuteOfDay)
        {
            int ahead = day - TimeHelper.CurrentDay;
            return ahead >= 2
                ? T("reallife_travel_flight_when_far", "time", Clock(minuteOfDay), "day", TravelEffects.DayName(day), "days", Number(ahead))
                : T("reallife_travel_flight_when", "time", Clock(minuteOfDay), "day", DayWords(day));
        }

        /// <summary>How to reach the travel agent now: ring, when the agent is a phone contact; else go to an agency. "Ring the travel agent" or "Visit a travel agency".</summary>
        public static string Ring() => T(TravelPhone.CanRing ? "reallife_travel_ring_agent" : "reallife_travel_visit_agency");

        /// <summary>The same in the agent's own voice, for the agent's messages: "Ring me", or where there is no contact to ring, "Visit a travel agency".</summary>
        public static string RingMe() => T(TravelPhone.CanRing ? "reallife_travel_ring_me" : "reallife_travel_visit_agency");

        public static string Pick(string[] keys) => keys[Random.Range(0, keys.Length)];

        public static void Toast(NotificationType type, string text, float seconds = 8f)
        {
            // The game localises by key: a line already built goes through a key whose text is only {text}.
            var data = new Dictionary<string, string>(1) { { "text", text } };
            Notifications.Show(type, "reallife_travel_toast", data, seconds);
        }
    }
}
