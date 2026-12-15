using System.Collections.Generic;
using BAModAPI;
using Extensions;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The one place cash on you touches the game: the wallet and the day (read, never written: the pocket moves no money), the real clock and
    /// the player's notices. COST: a field read each; nothing per frame.
    /// </summary>
    public static class PocketGame
    {
        public static IModLogger Logger;

        /// <summary>The option is on and the economy it needs is too.</summary>
        public static bool On => Settings.Economy && Settings.EconomyPocket;

        /// <summary>The game's one wallet.</summary>
        public static float Money() => SaveGameManager.Current != null ? SaveGameManager.Current.Money : 0f;

        /// <summary>The game's day.</summary>
        public static int Day() => SaveGameManager.Current != null ? SaveGameManager.Current.Day : 0;

        public static float Clock() => Time.unscaledTime;

        /// <summary>The notice for one thing the layer says: a figure each, in the game's money format (a new dictionary each time: the game keeps the toast's data).</summary>
        public static void Say(PocketNote what, long a, long b)
        {
            switch (what)
            {
                case PocketNote.Seeded:
                    Show(NotificationType.Info, "reallife_pocket_first", "pocket", a, 12f);
                    break;
                case PocketNote.Short:
                    Show(NotificationType.Warning, "reallife_pocket_short", "price", a, 6f);
                    break;
                case PocketNote.Stolen:
                    Show(NotificationType.Warning, "reallife_pocket_stolen", "left", b, 9f);
                    break;
            }
        }

        /// <summary>Says why a request at a machine was refused, in the verdict's own line.</summary>
        public static void Refused(Withdrawal w)
        {
            var data = new Dictionary<string, string>(3)
            {
                { "least", ((float)Prices.At(PocketCatalogue.Least)).ToCurrencyFormat() },
                { "limit", ((float)Prices.At(PocketCatalogue.DayLimit)).ToCurrencyFormat() },
                { "room", ((float)w.Room).ToCurrencyFormat() }
            };
            string key = w.Verdict == WithdrawVerdict.TooSmall ? "reallife_pocket_no_small" : w.Verdict == WithdrawVerdict.OverDay ? "reallife_pocket_no_day"
                : w.Verdict == WithdrawVerdict.Held ? "reallife_pocket_no_held" : "reallife_pocket_no_money";
            Notifications.Show(NotificationType.Warning, key, data, 8f);
        }

        public static void Show(NotificationType type, string key, string name, long amount, float seconds)
        {
            var data = new Dictionary<string, string>(1) { { name, ((float)amount).ToCurrencyFormat() } };
            Notifications.Show(type, key, data, seconds);
        }
    }
}
