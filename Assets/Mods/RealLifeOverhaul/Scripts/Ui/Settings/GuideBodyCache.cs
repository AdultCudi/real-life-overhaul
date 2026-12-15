using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The Guide's pages with their {facts} filled in, kept only as long as the facts can live. The facts are live (today's prices, a distance that follows an option,
    /// hours that follow the clock), so the texts are dropped when anything they were filled under moves: an app of the mod was opened, the day turned, or the words
    /// changed language. Within one stamp a page is filled once, so the search reads every page once and a page read again costs nothing. Game-free.
    /// COST: nothing per frame; a comparison of three values when the screen is laid out.
    /// </summary>
    public sealed class GuideBodyCache
    {
        private readonly List<string> _text = new List<string>(128);
        private int _opens = -1, _day = int.MinValue;
        private string _words;

        public int Count => _text.Count;

        /// <summary>A slot for the next topic.</summary>
        public void Add() => _text.Add(null);

        /// <summary>Every slot and every text forgotten.</summary>
        public void Clear() => _text.Clear();

        /// <summary>The filled text of a topic, null when it has not been filled under this stamp.</summary>
        public string Of(int index) => index >= 0 && index < _text.Count ? _text[index] : null;

        public void Set(int index, string text)
        {
            if (index >= 0 && index < _text.Count)
            {
                _text[index] = text;
            }
        }

        /// <summary>One topic's text forgotten (a page whose ticks must be as they are now).</summary>
        public void Drop(int index) => Set(index, null);

        /// <summary>
        /// Moves the stamp the texts are filled under: the count of the mod's apps opened, the game's day and a word of the language. True, with every slot and text dropped, when any
        /// of them differs from the stamp the texts were filled under (or none was set yet).
        /// </summary>
        public bool Keep(int opens, int day, string words)
        {
            if (opens == _opens && day == _day && string.Equals(words, _words, StringComparison.Ordinal))
            {
                return false;
            }
            _opens = opens;
            _day = day;
            _words = words;
            _text.Clear();
            return true;
        }
    }
}
