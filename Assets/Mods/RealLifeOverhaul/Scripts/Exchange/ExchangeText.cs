using System.Collections.Generic;
using Localizor;
using UI.Notification;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>The Exchange House's words: a text with its names filled, a notice, and what the game's card and BizMan's page say of the building. Built when asked, never per frame.</summary>
    public static class ExchangeText
    {
        public static string T(string key)
        {
            return key.GetLocalization();
        }

        /// <summary>A text with its names filled: pairs of a name and what goes in its place.</summary>
        public static string T(string key, params string[] pairs)
        {
            string text = key.GetLocalization();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                text = text.Replace("{" + pairs[i] + "}", pairs[i + 1] ?? string.Empty);
            }
            return text;
        }

        public static void Toast(NotificationType type, string text, float seconds = 8f)
        {
            // the game localises by key: a line already built goes through a key whose text is only {text}
            Notifications.Show(type, "reallife_xh_toast", new Dictionary<string, string>(1) { { "text", text } }, seconds);
        }

        /// <summary>
        /// What the game's card and BizMan's page of the building say besides its name: who runs it and who owns it (the board's, never the game's
        /// "Undefined"), and the line in the place of "Taken by". Filled each time the card is written: a few string reads a second at most.
        /// </summary>
        public static void SayCard(SpecialFacts facts)
        {
            facts.RunLine = T("reallife_xh_card_run");
            facts.OwnerName = T("reallife_xh_owner");
            facts.PageLine = T("reallife_xh_page_line");
        }
    }
}
