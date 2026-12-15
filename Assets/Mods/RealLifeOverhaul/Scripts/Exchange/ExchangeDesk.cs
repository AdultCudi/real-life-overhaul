using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>
    /// The Exchange House's desk in the game's station list (DeskList): the papers of every provider (your bank, your company on the market,
    /// your firms) as lines with a figure and a button, greyed with the reason in words. A line that opens a page (the bank's six offers, a firm's
    /// banks) refills the list in place, with a Back line; a line that signs closes the list, lets its provider ask its questions and do its act, and
    /// opens the desk again at the same page with the new state. The desk knows no rule: each provider words its lines and refuses its own.
    /// Built when the desk is spoken to and after each signature; nothing per frame.
    /// </summary>
    public sealed class ExchangeDesk
    {
        private struct Line
        {
            public int Id;            // the packed number the window carries
            public int Provider;
            public int Page;
            public PaperOffer Offer;
        }

        private readonly ExchangeDirector _director;
        private readonly Action<int> _onPick;
        private readonly Action _onClosed;
        private readonly List<PaperOffer> _offers = new List<PaperOffer>(16);
        private readonly List<Line> _lines = new List<Line>(24);
        private readonly int[] _counts = new int[ExchangeCatalogue.ProvidersMost];   // each provider's lines on the first page as it was last filled, for the log
        private int _provider = -1;    // -1: the first page, else the provider whose page it is
        private int _page;
        private int _signing;          // counts the signatures begun: a late answer of an older one does nothing
        private long _failed;          // the providers that failed since the desk was last spoken to (a bit each; logged once, then left out until the desk is shown anew)

        public ExchangeDesk(ExchangeDirector director)
        {
            _director = director;
            _onPick = Picked;
            _onClosed = Closed;
        }

        /// <summary>Opens the desk on its first page. False if the game's window could not be made.</summary>
        public bool Open()
        {
            _provider = -1;
            _page = 0;
            _failed = 0;   // a fault is not for the session: each time the desk is spoken to, every provider is asked again
            bool read, shown = Show();
            string lines = shown ? Counted(out read) : Survey(out read);   // a page just filled is counted, not asked for again: a provider's lines may read a year of books
            ExchangeDirector.Logger?.Info("Exchange check (desk): opened " + (shown ? "with" : "but not shown, with") + " lines " + lines + ": " + (shown && read ? "PASS" : "FAIL") + ".");
            return shown;
        }

        /// <summary>
        /// The count of lines each provider has on the first page, in words for the log and the test ("bank 1, market 2, firms 0, register 4"); <paramref name="read"/> is
        /// false when a provider failed to fill its page. It asks every provider: for the test, and for a desk that could not be shown.
        /// </summary>
        public string Survey(out bool read)
        {
            List<PaperProvider> providers = PaperDesk.Providers;
            for (int p = 0; p < providers.Count && p < ExchangeCatalogue.ProvidersMost; p++)
            {
                _offers.Clear();
                _counts[p] = Ask(providers[p], p, 0) ? _offers.Count : 0;
            }
            _offers.Clear();
            return Counted(out read);
        }

        // The same words from the counts the last filling of the first page left; no provider is asked.
        private string Counted(out bool read)
        {
            read = true;
            var words = new System.Text.StringBuilder(48);
            List<PaperProvider> providers = PaperDesk.Providers;
            for (int p = 0; p < providers.Count && p < ExchangeCatalogue.ProvidersMost; p++)
            {
                read &= !HasFailed(p);
                words.Append(p > 0 ? ", " : string.Empty).Append(providers[p].Kind).Append(' ').Append(_counts[p]);
            }
            return words.ToString();
        }

        // The window filled with the page the desk is at and opened (in place when it is open).
        private bool Show()
        {
            TravelList list = _director.Window.Take(this);
            if (list == null)
            {
                return false;
            }
            Fill(list);
            list.Open(_onPick, _onClosed);
            return true;
        }

        private void Fill(TravelList list)
        {
            _lines.Clear();
            if (_provider < 0)
            {
                FirstPage(list);
            }
            else if (!NextPage(list))
            {
                _provider = -1;   // that page is gone (a stage moved on): the first page again
                _page = 0;
                _lines.Clear();
                FirstPage(list);
            }
        }

        private void FirstPage(TravelList list)
        {
            list.Begin(ExchangeText.T("reallife_xh_desk_title"), ExchangeText.T(Greeting(), "house", _director.HouseName()));
            Array.Clear(_counts, 0, _counts.Length);
            int shown = Providers(list, false);
            if (shown == 0)
            {
                list.AddNote(ExchangeText.T("reallife_xh_desk_nothing"), ExchangeText.T("reallife_xh_desk_nothing_detail"), ExchangeCatalogue.NoteHeight);
            }
            Providers(list, true);   // the register is read under the lines that can be signed
        }

        // The providers of one kind (papers to sign, or papers only read) as a heading and their lines; how many lines with a button.
        private int Providers(TravelList list, bool readOnly)
        {
            List<PaperProvider> providers = PaperDesk.Providers;
            int shown = 0;
            for (int p = 0; p < providers.Count && p < ExchangeCatalogue.ProvidersMost; p++)
            {
                PaperProvider provider = providers[p];
                if (provider == null || provider.ReadOnly != readOnly)
                {
                    continue;
                }
                _offers.Clear();
                if (!Ask(provider, p, 0))
                {
                    continue;
                }
                _counts[p] = _offers.Count;
                list.AddNote(ExchangeText.T(provider.HeadingKey), string.Empty, ExchangeCatalogue.HeadingHeight);
                if (_offers.Count == 0)
                {
                    list.AddNote(ExchangeText.T(string.IsNullOrEmpty(provider.NothingKey) ? "reallife_xh_desk_none" : provider.NothingKey), string.Empty, ExchangeCatalogue.NoteHeight);
                    continue;
                }
                shown += Put(list, p, 0);
            }
            return shown;
        }

        // The clerk's greeting: one of four by the day and the hour, or one of three on a listing day, so a visit does not read the same each time.
        private static readonly string[] Greetings =
        {
            "reallife_xh_desk_greeting", "reallife_xh_desk_greeting_2", "reallife_xh_desk_greeting_3", "reallife_xh_desk_greeting_4"
        };

        private static readonly string[] DayGreetings = { "reallife_xh_desk_greeting_day", "reallife_xh_desk_greeting_day_2", "reallife_xh_desk_greeting_day_3" };

        private string Greeting()
        {
            string[] set = _director.ListingDay ? DayGreetings : Greetings;
            return set[ExchangeRules.Variant(set.Length, ExchangeGame.Today, ExchangeGame.Hour)];
        }

        // A provider's own page: its lines and a Back.
        private bool NextPage(TravelList list)
        {
            List<PaperProvider> providers = PaperDesk.Providers;
            if (_provider >= providers.Count)
            {
                return false;
            }
            _offers.Clear();
            if (!Ask(providers[_provider], _provider, _page) || _offers.Count == 0)
            {
                return false;
            }
            list.Begin(ExchangeText.T(providers[_provider].HeadingKey), ExchangeText.T("reallife_xh_desk_page", "house", _director.HouseName()));
            Put(list, _provider, _page);
            list.Add(ExchangeCatalogue.BackId, ExchangeText.T("reallife_xh_back"), ExchangeText.T("reallife_xh_back_detail"), "reallife_xh_button_back", true);
            return true;
        }

        private bool HasFailed(int index) => index >= 0 && index < 63 && (_failed & (1L << index)) != 0;

        // The provider's lines for a page into _offers; false for a page it has none of, or a provider that failed.
        private bool Ask(PaperProvider provider, int index, int page)
        {
            if (provider == null || provider.Fill == null || HasFailed(index))
            {
                return false;
            }
            try
            {
                return provider.Fill(page, _offers);
            }
            catch (Exception e)
            {
                _failed |= index < 63 ? 1L << index : 0L;
                ExchangeDirector.Logger?.Error(e);
                ExchangeDirector.Logger?.Warn("Exchange: the '" + provider.Kind + "' papers could not be read after the error above; the desk leaves them out.");
                _offers.Clear();
                return false;
            }
        }

        // _offers onto the window as entries and notes; how many entries with a button.
        private int Put(TravelList list, int provider, int page)
        {
            int entries = 0;
            for (int i = 0; i < _offers.Count; i++)
            {
                PaperOffer o = _offers[i];
                if (o.Note)
                {
                    list.AddNote(o.Name, o.Detail, list.HeightFor((o.Detail ?? string.Empty).Length, false));
                    continue;
                }
                int id = ExchangeRules.Id(provider, page, o.Id);
                if (id < 0)
                {
                    continue;
                }
                string detail = o.Enabled || string.IsNullOrEmpty(o.Why) ? o.Detail : o.Detail + " " + o.Why;
                list.Add(id, o.Name, o.Detail, o.ButtonKey, o.Enabled, list.HeightFor(detail.Length, true));
                list.Mark(o.Figure, o.Enabled ? null : o.Why);
                _lines.Add(new Line { Id = id, Provider = provider, Page = page, Offer = o });
                entries++;
            }
            return entries;
        }

        private void Picked(int id)
        {
            try
            {
                TravelList list = _director.Window.Take(this);
                if (list == null || !list.IsOpen)
                {
                    return;
                }
                if (id == ExchangeCatalogue.BackId)
                {
                    _provider = -1;
                    _page = 0;
                    Refill(list);
                    return;
                }
                int at = LineAt(id);
                if (at < 0 || !_lines[at].Offer.Enabled)
                {
                    Refill(list);
                    return;
                }
                Line line = _lines[at];
                if (line.Offer.Opens > 0)
                {
                    _provider = line.Provider;
                    _page = line.Offer.Opens;
                    Refill(list);
                    return;
                }
                Sign(line);
            }
            catch (Exception e)
            {
                ExchangeDirector.Logger?.Error(e);
                _director.Window.Close();
            }
        }

        private void Refill(TravelList list)
        {
            Fill(list);
            list.ScrollToTop();
            list.Open(_onPick, _onClosed);
        }

        private int LineAt(int id)
        {
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        // The list closes, the provider asks what it asks and does what its director does, then the desk is shown again at the same page.
        private void Sign(Line line)
        {
            PaperProvider provider = PaperDesk.Providers[line.Provider];
            int token = ++_signing;
            Action again = () => Resume(token);
            _director.Window.Close();
            ExchangeDirector.Logger?.Info("Exchange check (desk): '" + line.Offer.Name + "' pressed (" + provider.Kind + ", page " + line.Page + ").");
            try
            {
                provider.Sign(line.Page, line.Offer.Id, again);
            }
            catch (Exception e)
            {
                ExchangeDirector.Logger?.Error(e);
                Resume(token);
            }
        }

        // The signature is over (done, refused or put off): the desk is shown again with the new state, if it can still be.
        private void Resume(int token)
        {
            if (token != _signing || !_director.CanResume)
            {
                return;
            }
            _signing++;   // once: an answer that comes twice shows the desk once
            _failed = 0;
            if (!Show())
            {
                ExchangeText.Toast(UI.Notification.NotificationType.Warning, ExchangeText.T("reallife_xh_desk_fallback"), 8f);
            }
        }

        private void Closed()
        {
            _lines.Clear();
        }
    }
}
