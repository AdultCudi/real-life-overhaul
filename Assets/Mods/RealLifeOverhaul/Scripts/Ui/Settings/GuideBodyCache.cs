using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The Guide's pages with their {facts} filled in, kept only as long as the facts can live. The facts are live (today's prices, a distance that follows an option,
    /// hours that follow the clock), so the texts are dropped when anything they were filled under moves: an app of the mod was opened, the day turned, or the words
    /// changed language. Within one stamp a page is filled once, so the search reads every page once and a page read again costs nothing; the same text in small letters, which the
    /// search compares at each letter typed, is made once too. Game-free.
    /// COST: nothing per frame; a comparison of three values when the screen is laid out.
    /// </summary>
    public sealed class GuideBodyCache
    {
        private readonly List<string> _text = new List<string>(128);
        private readonly List<string> _small = new List<string>(128);   // the same texts in small letters, for the search
        private int _opens = -1, _day = int.MinValue;
        private string _words;

        public int Count => _text.Count;

        /// <summary>A slot for the next topic.</summary>
        public void Add()
        {
            _text.Add(null);
            _small.Add(null);
        }

        /// <summary>Every slot and every text forgotten.</summary>
        public void Clear()
        {
            _text.Clear();
            _small.Clear();
        }

        /// <summary>The filled text of a topic, null when it has not been filled under this stamp.</summary>
        public string Of(int index) => index >= 0 && index < _text.Count ? _text[index] : null;

        public void Set(int index, string text)
        {
            if (index >= 0 && index < _text.Count)
            {
                _text[index] = text;
                _small[index] = null;
            }
        }

        /// <summary>A topic's filled text in small letters, made from <paramref name="text"/> when the search first asks for it under this stamp.</summary>
        public string Small(int index, string text)
        {
            if (index < 0 || index >= _small.Count)
            {
                return text.ToLowerInvariant();
            }
            return _small[index] ?? (_small[index] = text.ToLowerInvariant());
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
            Clear();
            return true;
        }
    }

    /// <summary>
    /// The Guide's list of pages for the words typed, made a slice a frame: each page is asked once, in the list's order, and the list is whole only when the last one has been asked, so the
    /// sidebar never shows half a search. A page whose text is not kept (<see cref="GuideBodyCache"/>) is filled as it is asked, and after any app was opened that is every page: some 150
    /// with 3,800 facts, reckoned at 30 ms when the one frame of the letter typed had them all. Game-free, checked by EconomyCheck (--day-cost).
    /// COST: nothing once the last page was asked; until then <see cref="SliceMs"/> of a frame and the rest of the page it ends in.
    /// </summary>
    public sealed class GuideSearch
    {
        public const double SliceMs = 1.5;   // milliseconds of a frame, so that with the page it ends in it stays at about 2 (RLO-PERF-024)

        private readonly Func<int, bool> _hit, _alone;
        private readonly List<int> _found = new List<int>(128);
        private int _next, _count;

        /// <summary><paramref name="hit"/>: whether a page has the words typed. <paramref name="alone"/>: whether asking it is a frame's work by itself.</summary>
        public GuideSearch(Func<int, bool> hit, Func<int, bool> alone)
        {
            _hit = hit;
            _alone = alone;
        }

        /// <summary>True until the last page has been asked.</summary>
        public bool Going => _next < _count;

        /// <summary>The pages found so far, in the list's order: every one once <see cref="Going"/> is false.</summary>
        public List<int> Found => _found;

        /// <summary>From the first page again, whatever was under way; with no words typed every page is found at once, and none is asked.</summary>
        public void Begin(int pages, bool typed)
        {
            _found.Clear();
            _next = 0;
            _count = pages;
            while (!typed && _next < _count)
            {
                _found.Add(_next++);
            }
        }

        /// <summary>Asks the pages the slice has room for, always one; true once the last has been asked.</summary>
        public bool Step(ref WorkSlice slice)
        {
            while (_next < _count && slice.More(_alone(_next)))
            {
                int page = _next++;
                if (_hit(page))
                {
                    _found.Add(page);
                }
            }
            return _next >= _count;
        }
    }
}
