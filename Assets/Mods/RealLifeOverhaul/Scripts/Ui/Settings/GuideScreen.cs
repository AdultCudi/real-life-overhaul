using System;
using System.Collections.Generic;
using RealLifeOverhaul.Meta;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The Guide on the kit: its pages grouped down the sidebar, one page in the reader, with search, the headings
    /// on the page and what to read next. What's new carries the day each version went out. A page is built when it
    /// is opened. Nothing per frame, but a slice of a search until it has been through the pages (<see cref="GuideSearch"/>).
    /// </summary>
    public sealed class GuideScreen : IUiScreen, IUiTyping, IUiPaging
    {
        public const string ScreenId = "guide";

        private readonly UiReaderModel _page = new UiReaderModel();
        private readonly List<GuideTopic> _topics = new List<GuideTopic>(128);
        private readonly GuideBodyCache _bodies = new GuideBodyCache();   // the pages' filled texts, for as long as their facts can live (GuideBodyCache)
        private readonly GuideSearch _search;
        private readonly List<int> _shown = new List<int>(128);
        private readonly List<string> _words = new List<string>(4);
        private UiNavEntry[] _nav = new UiNavEntry[0];
        private float _navOffset;
        private int _navClip = -1;   // the sidebar's scroll region in the last layout, so the wheel scrolls the pane under the pointer
        private int _navList = -1;   // the sidebar's list in the last layout, so a reveal asked of the reader is not taken for the sidebar's
        private int _pageAt;
        private int _built = -1;
        private string _query = string.Empty;
        private bool _ready;   // the list was made, or its search begun, for what is typed now
        private bool _dirty = true;
        private bool _restore;   // the page was read again under a new stamp: it stays where the player had scrolled it
        private int _looked = -1;   // the frame of the search's last slice

        public GuideScreen()
        {
            _search = new GuideSearch(Hit, Alone);
        }

        public static IUiScreen Make()
        {
            if (_one == null)
            {
                _one = new GuideScreen();
            }
            return _one;
        }

        private static GuideScreen _one;

        /// <summary>The page on screen, so a report can name it.</summary>
        public static string Place { get; private set; }

        /// <summary>Opens on a topic the next time the screen is shown. Used when settings asks for a section.</summary>
        public static void Want(string topicId)
        {
            _want = topicId;
            if (_one != null)
            {
                _one._ready = false;
                _one._built = -1;
                _one._dirty = true;
            }
        }

        private static string _want;

        public string Id => ScreenId;

        /// <summary>True when the page must be laid out again. The host asks in every frame the Guide shows, and that is where a search goes on: its hits are laid out once it is through.</summary>
        public bool Dirty
        {
            get
            {
                _dirty |= _ready && Look();
                return _dirty;
            }
        }

        public int TypingCommand => UiSettingsList.SearchCommand;

        public string TypingText => _query ?? string.Empty;

        public void Typed(string text)
        {
            string next = text ?? string.Empty;
            if (next == _query)
            {
                return;
            }
            _query = next;
            _ready = false;
            _dirty = true;
        }

        public void Lay(UiScene s, UiFrame frame, bool dark, IUiKeys keys)
        {
            Ensure();
            s.Begin("guide", frame.Width, frame.Height, dark);
            frame.Icon = UiIcon.Info;
            float offset = _navOffset;
            _navClip = s.ClipCount;   // the sidebar's clip is the first the footed window adds
            _navList = s.ListCount;   // and its list the first, the footer adding none
            UiAt at = UiAppWindow.ShellFooted(s, frame, T("reallife_guide_app"), UiIcon.Info, _nav, ShownIndex(), ref offset, null, 0, keys,
                out float x, out float y, out float w, out float bottom);
            _navOffset = offset;
            // The field stays while nothing is found too: it used to go with the last hit, in the middle of a word.
            UiDraw.Search(s, at, x, y, Math.Min(UiSettingsList.SearchWidth, w), T("reallife_guide_find"), _query, null, UiSettingsList.SearchCommand);
            float top = y + UiTokens.Control + UiTokens.S4;
            if (_shown.Count == 0)
            {
                UiDraw.EmptyState(s, at, x, top, w, bottom - top, UiIcon.Search, T("reallife_guide_none"), T("reallife_guide_none_body"));
            }
            else
            {
                float keep = _page.Offset;
                BuildPage();
                if (_restore)
                {
                    _page.Offset = keep;
                }
                _restore = false;
                UiReader.Lay(s, at, _page, x, top, w, bottom - top, keys);
                Place = _page.Title;
            }
            s.AddPrompt(UiAction.Move, T("reallife_ui_prompt_move"));
            s.AddPrompt(UiAction.Confirm, T("reallife_ui_prompt_select"));
            s.AddPrompt(UiAction.Back, T("reallife_ui_prompt_back"));
            UiDraw.PromptBar(s, frame, keys);
            _dirty = false;
        }

        public bool Press(int command, int arg)
        {
            if (command == UiAppWindow.NavCommand)
            {
                if (arg < 0 || arg >= _shown.Count)
                {
                    return false;
                }
                _pageAt = _shown[arg];
                _built = -1;
                _page.Offset = 0f;
                _dirty = true;
                return true;
            }
            if (command == UiReader.RelatedCommand)
            {
                return OpenRelated(arg);
            }
            if (command == UiReader.AnchorCommand)
            {
                _page.Reveal = arg;
                _dirty = true;
                return true;
            }
            return false;
        }

        public void Focused(int command, int arg)
        {
        }

        public bool Back()
        {
            if (!string.IsNullOrEmpty(_query))
            {
                _query = string.Empty;
                _ready = false;
                _dirty = true;
                return true;
            }
            return false;
        }

        public void Tab(int step)
        {
            if (_shown.Count == 0)
            {
                return;
            }
            int at = ShownIndex();
            int next = at + (step < 0 ? -1 : 1);
            if (next < 0)
            {
                next = _shown.Count - 1;
            }
            else if (next >= _shown.Count)
            {
                next = 0;
            }
            Press(UiAppWindow.NavCommand, next);
        }

        public bool Act(UiAction action) => false;

        public void Reveal(int list, int index)
        {
            if (list != _navList)
            {
                _page.Reveal = index;   // the reader's own list: the anchor to bring into view
            }
            else if (index >= 0 && index < _nav.Length)
            {
                UiAppWindow.MeasureGroups(_nav);
                _navOffset = UiAppWindow.GroupBlock(_nav, index);
            }
            _dirty = true;
        }

        public void Wheel(int clip, float notches)
        {
            if (clip == _navClip)
            {
                _navOffset = Math.Max(0f, _navOffset - notches * UiTokens.S16);   // the sidebar, under the pointer, selected or not
            }
            else
            {
                _page.Offset -= notches * UiTokens.S10;
            }
            _dirty = true;
        }

        public void Page(int step)
        {
            _page.Offset += step * UiTokens.S16 * 8f;
            _dirty = true;
        }

        private void Ensure()
        {
            if (_bodies.Keep(GameUi.PhoneApp.OpenCount, Today(), T("reallife_guide_app")))
            {
                // An app of the mod was opened (the Guide itself, or another where an option may have moved), the day turned or the language changed since the
                // pages were filled: they are read again, titles too. The facts are live, so a page read once never keeps yesterday's price.
                _topics.Clear();
                _built = -1;
                _ready = false;
                _restore = true;
            }
            if (_topics.Count == 0)
            {
                List<GuideTopic> topics = Guide.Topics();
                for (int i = 0; i < topics.Count; i++)
                {
                    _topics.Add(topics[i]);
                    _bodies.Add();
                }
                if (!ListHolds())
                {
                    _search.Begin(_topics.Count, false);
                    ListFound();   // another language has other titles in another order: every page stands there until the words typed have been looked for again
                }
            }
            if (!string.IsNullOrEmpty(_want))
            {
                for (int i = 0; i < _topics.Count; i++)
                {
                    if (_topics[i].Id == _want)
                    {
                        _pageAt = i;
                        _built = -1;
                        break;
                    }
                }
                _want = null;
                _query = string.Empty;   // the page asked for is shown, not the hits of an old search
                _ready = false;
                _restore = false;
            }
            if (_ready)
            {
                return;
            }
            _ready = true;
            OptionsFind.Split(_query, _words);   // no words from fewer than two letters: every page is listed
            _search.Begin(_topics.Count, _words.Count > 0);
            if (!_search.Going)
            {
                ListFound();
            }
        }

        // Goes on with a search, a slice a frame however often the host asks: true when it is through and the sidebar has its hits. Until then the list before it stands there.
        private bool Look()
        {
            if (!_search.Going || _looked == UnityEngine.Time.frameCount)
            {
                return false;
            }
            _looked = UnityEngine.Time.frameCount;
            WorkSlice slice = WorkSlice.Of(GuideSearch.SliceMs, 1);
            if (!_search.Step(ref slice))
            {
                return false;
            }
            ListFound();
            return true;
        }

        // The sidebar's entries for the pages found.
        private void ListFound()
        {
            _shown.Clear();
            _shown.AddRange(_search.Found);
            string group = null;
            int navCount = _shown.Count;
            if (_nav.Length != navCount)
            {
                _nav = new UiNavEntry[navCount];
            }
            for (int s = 0; s < _shown.Count; s++)
            {
                GuideTopic topic = _topics[_shown[s]];
                string label = topic.Group == null ? T("reallife_guide_own") : T(topic.Group);
                _nav[s] = new UiNavEntry
                {
                    Icon = IconOf(topic),
                    Label = topic.Title ?? T(topic.TitleKey),
                    Group = label != group ? label : group,
                    Count = null
                };
                if (label != group)
                {
                    group = label;
                    _nav[s].Group = label;
                }
                else
                {
                    _nav[s].Group = label;
                }
            }
            if (ShownIndex() < 0 && _shown.Count > 0)
            {
                _pageAt = _shown[0];
                _built = -1;
            }
        }

        // Whether each entry of the sidebar still opens the page it names, so that it may stand there while the pages are searched again.
        private bool ListHolds()
        {
            bool holds = _nav.Length == _shown.Count;
            for (int s = 0; holds && s < _shown.Count; s++)
            {
                holds = _shown[s] < _topics.Count && _nav[s].Label == (_topics[_shown[s]].Title ?? T(_topics[_shown[s]].TitleKey));
            }
            return holds;
        }

        private bool Hit(int index)
        {
            GuideTopic topic = _topics[index];
            string title = (topic.Title ?? T(topic.TitleKey)).ToLowerInvariant();
            string body = _bodies.Small(index, BodyOf(index));
            return OptionsFind.Matches(_words, title, body, topic.Group);
        }

        // What's new is the texts of some 250 versions, more than a quarter of all the letters: it is read as the first of a slice, with no other page before it.
        private bool Alone(int index) => _topics[index].Id == "whatsnew" && _bodies.Of(index) == null;

        // A page's text with its {facts} filled in, as the Guide's old page and the set-up check read it (Guide.Fill); made once a topic.
        // The search and the page both read this, never the topic's raw Body(), so no {name} reaches the player.
        private string BodyOf(int index)
        {
            GuideTopic topic = _topics[index];
            string text = _bodies.Of(index);
            if (text == null && topic.Body != null)
            {
                try
                {
                    text = Guide.Fill(topic.Body()) ?? string.Empty;
                }
                catch (Exception e)
                {
                    MetaLog.Error(e);
                    text = string.Empty;
                }
                _bodies.Set(index, text);
            }
            return text ?? string.Empty;
        }

        private int ShownIndex()
        {
            for (int i = 0; i < _shown.Count; i++)
            {
                if (_shown[i] == _pageAt)
                {
                    return i;
                }
            }
            return -1;
        }

        private void BuildPage()
        {
            if (_built == _pageAt || _pageAt < 0 || _pageAt >= _topics.Count)
            {
                return;
            }
            GuideTopic topic = _topics[_pageAt];
            _built = _pageAt;
            if (topic.Id == "whatsnew")
            {
                BuildNews();
                return;
            }
            FirstDaysGame.PageRead(topic.Id);   // a step of "Your first days"
            if (topic.Id == "firstdays")
            {
                _bodies.Drop(_pageAt);   // its ticks are as they are now, not as the search first read them
            }
            _page.Title = topic.Title ?? T(topic.TitleKey);
            _page.Blocks = UiReaderRules.Parse(BodyOf(_pageAt));
            _page.Picture = IconOf(topic);
            _page.PictureCaption = null;
            _page.FactsTitle = T("reallife_guide_on_page");
            _page.Facts = Headings(_page.Blocks);
            _page.RelatedTitle = T("reallife_guide_next");
            _page.Related = Next(2);
            _page.Offset = 0f;
            Place = _page.Title;
        }

        private void BuildNews()
        {
            Changelog.Entry[] all = Changelog.All;
            var blocks = new List<UiReaderBlock>(all.Length * 2);
            var facts = new List<UiPairModel>(4);
            bool unread = Welcome.Unread;
            for (int i = 0; i < all.Length; i++)
            {
                string title = T(all[i].TitleKey);
                string day = ReleaseDates.Words(all[i].Order, T);
                blocks.Add(new UiReaderBlock { Kind = UiReaderKind.Heading, Text = string.IsNullOrEmpty(day) ? title : day, Chip = title });
                if (i == 0 && unread)
                {
                    blocks.Add(new UiReaderBlock { Kind = UiReaderKind.Note, Text = T("reallife_guide_new_since"), Icon = UiIcon.Spark });
                }
                blocks.Add(new UiReaderBlock { Kind = UiReaderKind.Paragraph, Text = T(all[i].TextKey) });
                if (facts.Count < 4)
                {
                    facts.Add(new UiPairModel { Key = title, Value = day ?? title });
                }
            }
            _page.Title = T("reallife_guide_whatsnew_title");
            _page.Blocks = blocks.ToArray();
            _page.Picture = UiIcon.Newspaper;
            _page.PictureCaption = null;
            _page.FactsTitle = T("reallife_guide_on_page");
            _page.Facts = facts.ToArray();
            _page.RelatedTitle = T("reallife_guide_next");
            _page.Related = Next(2);
            _page.Offset = 0f;
        }

        private UiPairModel[] Headings(UiReaderBlock[] blocks)
        {
            var facts = new List<UiPairModel>(4);
            if (blocks == null)
            {
                return facts.ToArray();
            }
            for (int i = 0; i < blocks.Length && facts.Count < 4; i++)
            {
                if (blocks[i].Kind == UiReaderKind.Heading)
                {
                    facts.Add(new UiPairModel { Key = blocks[i].Text, Value = (facts.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) });
                }
            }
            return facts.ToArray();
        }

        private string[] Next(int count)
        {
            var names = new List<string>(count);
            for (int i = _pageAt + 1; i < _topics.Count && names.Count < count; i++)
            {
                names.Add(_topics[i].Title ?? T(_topics[i].TitleKey));
            }
            return names.ToArray();
        }

        private bool OpenRelated(int arg)
        {
            int index = _pageAt + 1 + arg;
            if (index < 0 || index >= _topics.Count)
            {
                return false;
            }
            _pageAt = index;
            _built = -1;
            _query = string.Empty;
            _ready = false;
            _dirty = true;
            return true;
        }

        private static UiIcon IconOf(GuideTopic topic)
        {
            if (topic.Id == "whatsnew")
            {
                return UiIcon.Newspaper;
            }
            if (topic.Id == "staff")
            {
                return UiIcon.People;
            }
            if (topic.Id == "trouble")
            {
                return UiIcon.Wrench;
            }
            if (topic.Group != null && topic.Group.IndexOf("money", StringComparison.Ordinal) >= 0)
            {
                return UiIcon.Coin;
            }
            return UiIcon.Info;
        }

        private static int Today()
        {
            try
            {
                return TimeHelper.CurrentDay;
            }
            catch (Exception)
            {
                return -1;   // no save is loaded: the pages are filled again when one is
            }
        }

        private static string T(string key) => UiText.T(key);
    }
}
