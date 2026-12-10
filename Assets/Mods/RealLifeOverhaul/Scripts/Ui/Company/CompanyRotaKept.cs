using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The last page built for each place of the Rota tab, kept so that the page can stand while the place's week is worked out again (every change of a plan has it worked out
    /// again): the page then shows what it showed, with the plan's own figures read afresh, and not the empty "working" state. A page serves a view that needs no more than it was
    /// built with: the week and a plan's own page share one, the day and each rung of the advice have their own. Game-free. Cost: one lookup a read, one page a place, nothing a frame.
    /// </summary>
    internal sealed class CompanyRotaKept
    {
        private sealed class Entry
        {
            public CompanyRotaPlace Page;
            public int Kind;
        }

        private readonly Dictionary<string, Entry> _pages = new Dictionary<string, Entry>(8, StringComparer.Ordinal);

        /// <summary>How many places have a page kept.</summary>
        public int Count => _pages.Count;

        /// <summary>The kind of page a sub page needs: 0 the week and the plan's own page, 1 the day, 2 and above the advice, a rung's look each its own.</summary>
        public static int KindOf(int sub, int arg) => sub == CompanyView.SubDay ? 1 : sub == CompanyView.SubAdvice ? 2 + Math.Max(0, arg) : 0;

        /// <summary>The page just built for a place, in place of the one kept before.</summary>
        public void Keep(string place, int sub, int arg, CompanyRotaPlace page)
        {
            Entry e;
            if (string.IsNullOrEmpty(place) || page == null)
            {
                return;
            }
            if (!_pages.TryGetValue(place, out e))
            {
                e = new Entry();
                _pages[place] = e;
            }
            e.Page = page;
            e.Kind = KindOf(sub, arg);
        }

        /// <summary>The page kept for a place if it is of the kind the sub page needs; else null.</summary>
        public CompanyRotaPlace Find(string place, int sub, int arg)
        {
            Entry e;
            return place != null && _pages.TryGetValue(place, out e) && e.Kind == KindOf(sub, arg) ? e.Page : null;
        }

        /// <summary>A place that has no week to show (a warehouse, no stations, a fault): what was kept for it is no longer true.</summary>
        public void Forget(string place)
        {
            if (place != null)
            {
                _pages.Remove(place);
            }
        }

        /// <summary>Everything kept goes: the app opened again, or the company stopped.</summary>
        public void Clear()
        {
            _pages.Clear();
        }

        /// <summary>Keeps no more pages than there are places, so a business sold or moved does not leave its page behind.</summary>
        public void Prune(int places)
        {
            if (_pages.Count > places)
            {
                _pages.Clear();
            }
        }
    }
}
