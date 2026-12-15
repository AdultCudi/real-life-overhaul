using System;
using UI.Notification;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// What the line tenders read from or do to the game, in one place: the headquarters, the books, a notice, the destination at the desk and the day. The books go through the utilities' own
    /// (UtilitiesGame.Book), a notice through the utilities' (UtilitiesText.Toast), the destination through a bridge Wiring fills (the Tech app's own), so the Utilities folder names neither
    /// the tech sector nor the desk sessions.
    /// Cost a frame: nothing.
    /// </summary>
    internal static class LineMarketGame
    {
        public static int Today => UtilitiesGame.Today;
        public static int Level => Prices.Level;
        public static int BillingDays => UtilitiesGame.BillingDays;
        public static int MonthDays => GameCalendar.MonthDays;

        /// <summary>The player's headquarters, or null: the company's office, where its lines are billed and where it bids.</summary>
        public static BuildingRegistration Headquarters() => UtilitiesGame.Headquarters();

        /// <summary>Takings and costs at the headquarters as the company books its own: a cost is a running cost, deductible and taken whatever the cash.</summary>
        public static bool Book(long amount, string key, BuildingRegistration hq) => UtilitiesGame.Book(amount, key, hq, null);

        public static void Tell(NotificationType type, string text, float seconds = 12f) => UtilitiesText.Toast(type, text, seconds);

        /// <summary>Sets the game's destination at the headquarters and closes the phone, as the Tech app's Go to the desk does; false if it cannot be.</summary>
        public static bool GoToDesk(BuildingRegistration hq)
        {
            Func<string, int, bool> destination = UtilitiesBridges.Destination;
            return hq != null && destination != null && destination(hq.StreetName, hq.StreetNumber);
        }
    }
}
