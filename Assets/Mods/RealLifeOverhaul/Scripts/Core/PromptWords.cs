using System;
using System.Text;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A prompt's words as the game's world panel wants them: the panel writes the key on its own button, so the "{key}" the text leads with, and the colon after it, are
    /// taken off. Game-free. The colon is as the language writes it: "{key}: " in English, "{key} : " in French, "{key}：" in Chinese.
    /// </summary>
    public static class PromptWords
    {
        private const string Key = "{key}";
        private const char FullWidthColon = '\uFF1A';   // the Chinese colon, which no space goes before or after

        /// <summary>The text without any "{key}" that is followed by a colon, with the spaces round them. A "{key}" with no colon after it
        /// is left (it is a word of the sentence). COST: a string built per call, so for a prompt that changed, never per frame.</summary>
        public static string WithoutKey(string text)
        {
            int at = string.IsNullOrEmpty(text) ? -1 : text.IndexOf(Key, StringComparison.Ordinal);
            if (at < 0)
            {
                return text;
            }
            var built = new StringBuilder(text.Length);
            int from = 0;
            while (at >= 0)
            {
                int end = at + Key.Length;
                while (end < text.Length && text[end] == ' ')
                {
                    end++;
                }
                if (end < text.Length && (text[end] == ':' || text[end] == FullWidthColon))
                {
                    end++;
                    while (end < text.Length && text[end] == ' ')
                    {
                        end++;
                    }
                    built.Append(text, from, at - from);
                    from = end;
                }
                at = text.IndexOf(Key, at + Key.Length, StringComparison.Ordinal);
            }
            return built.Append(text, from, text.Length - from).ToString();
        }
    }
}
