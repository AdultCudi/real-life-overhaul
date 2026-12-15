using System.Collections.Generic;
using Localizor;
using UI.Notification;

namespace RealLifeOverhaul
{
    /// <summary>
    /// What an app's button site says and does while papers are signed at the Exchange House (<see cref="PaperDesk.AtDesk"/>): the line that says
    /// where, and the press that sets the game's destination there and tells the player. The sites (the bank's two pages, the Stocks app's Own page
    /// and sheets, a tech firm's Exits page) read this and nothing of the Exchange folder. Built when a page is drawn or a button pressed, never per frame.
    /// </summary>
    internal static class PaperDeskUi
    {
        /// <summary>"Sign this at the Exchange House, 13 10th Street."</summary>
        public static string Where()
        {
            string address = PaperDesk.Where != null ? PaperDesk.Where() : string.Empty;
            return "reallife_xh_where".GetLocalization().Replace("{address}", address ?? string.Empty);
        }

        /// <summary>The game's destination set at the house, and a notice that says so (or why not); true when it was set.</summary>
        public static bool Go()
        {
            bool set = PaperDesk.Go != null && PaperDesk.Go();
            string address = PaperDesk.Where != null ? PaperDesk.Where() : string.Empty;
            Notifications.Show(set ? NotificationType.Info : NotificationType.Warning, set ? "reallife_xh_go_set" : "reallife_xh_go_none",
                new Dictionary<string, string>(1) { { "address", address ?? string.Empty } }, 8f, null, null, true, false);
            return set;
        }
    }
}
