using System.Globalization;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul.Parties
{
    /// <summary>Parties' and company events' words: every line the pages, the notices and the tests show, through the mod's one way of filling a text.</summary>
    public static class PartyText
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string T(string key) => FinanceText.T(key);

        public static string Fill(string key, params string[] pairs) => FinanceText.Fill(key, pairs ?? System.Array.Empty<string>());

        public static string Whole(int n) => n.ToString(Inv);

        public static string RefusalKey(PartyRefusal why) => PartyKeys.Refusal(why);

        /// <summary>
        /// What a party's row says of its paid guests, its hired crowd and its VIP table, a sentence to follow the row's own; empty for a party with none (every party booked without
        /// Wealth's door). The one wording for both interfaces.
        /// </summary>
        public static string Extras(Party p)
        {
            int paid = p.PaidGuests;
            if (paid <= 0 && p.Extras <= 0 && !p.Table)
            {
                return string.Empty;
            }
            if (paid <= 0 && p.Extras <= 0)
            {
                return T("reallife_party_row_table");
            }
            return Fill(p.Table ? "reallife_party_row_both" : "reallife_party_row_extras", "paid", Whole(paid), "hired", Whole(p.Extras));
        }

        /// <summary>The row of a party: when, how many are in the room, where it stands, and any paid guests, crowd and table.</summary>
        public static string Row(Party p, string when, string state)
        {
            string row = Fill("reallife_party_row_party", "when", when, "count", Whole(p.Over ? p.Crowd : p.Coming + p.Extras), "state", state);
            string extras = Extras(p);
            return extras.Length == 0 ? row : row + " " + extras;
        }

        /// <summary>A day and an hour as the game writes the hour: today, tomorrow, or the day's number.</summary>
        public static string When(int day, int hour, int today)
        {
            string time = TimeHelper.GetFormattedTime(hour, 0f, false);
            return day == today ? Fill("reallife_party_when_today", "time", time) : day == today + 1 ? Fill("reallife_party_when_tomorrow", "time", time)
                : Fill("reallife_party_when_day", "day", Whole(day), "time", time);
        }
    }
}
