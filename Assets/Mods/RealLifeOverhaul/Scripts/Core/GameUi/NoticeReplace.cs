using System.Collections.Generic;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// A notification that takes the place of the last one under its id. The game's duplicate id means "skip this one while one
    /// with the id is on screen" (NotificationsUI.PlayNotification returns before it activates the new entry), so a second press
    /// within the toast's seconds showed the old words and dropped the new, and left the dropped entry switched off in the stack for
    /// good. The old entry is renamed and destroyed first, so the new one is never a duplicate. Runs on a press only; nothing a frame.
    /// </summary>
    internal static class NoticeReplace
    {
        /// <summary>Shows the notice quietly, kept out of the save's list, with the one under the same id taken down first.</summary>
        public static void Show(NotificationType type, string key, Dictionary<string, string> data, float seconds, string id)
        {
            TakeDown(id);
            Notifications.Show(type, key, data, seconds, id, null, notificationSound: false, trackOnSaveGame: false);
        }

        // Renamed as well as destroyed: Destroy takes effect at the end of the frame, and the game's lookup goes by name.
        private static void TakeDown(string id)
        {
            Transform container = NoticeLook.Instance != null ? NoticeLook.Instance.Container : null;
            Transform old = container != null ? container.Find(id) : null;
            if (old == null)
            {
                return;
            }
            old.name = string.Empty;
            Object.Destroy(old.gameObject);
        }
    }
}
