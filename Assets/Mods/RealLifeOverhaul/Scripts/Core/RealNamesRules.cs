using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul
{
    /// <summary>The kinds of company the names file lists, in the order its [Names] part groups them.</summary>
    public enum RealNamesGroup
    {
        Tech = 0,        // the city's tech firms
        Listed = 1,      // every other company on the stock market
        Holdings = 2,    // the rival tycoons' holding companies
        Investors = 3,   // venture firms, angels and trading funds
        Cleaning = 4,    // cleaning firms
        Studios = 5,     // game studios and publishers
        Dealers = 6,     // car dealers
        Professional = 7,   // law, capital, recruitment and property firms
        Clients = 8,     // the clients of the tech firms
        Places = 9,      // the shops, offices and towers the mod stands
        Broadband = 10,  // internet providers
        Count = 11
    }

    /// <summary>One company name of the mod's own, as the mod writes it. Registered once by the feature that owns the table; never changed.</summary>
    public sealed class RealNamesOrigin
    {
        public readonly RealNamesGroup Group;
        public readonly string Raw;       // the name the mod writes: the key of every save and every compare
        public readonly string Ticker;    // its ticker, or empty for a company that has none
        public readonly int RevenueM;     // what the lists deal by, largest first
        public readonly int Id;           // then by id
        public readonly int Order;        // then by the order it was registered in
        public bool InListed;             // it takes a line of the [Listed] part (every listed company that is not a rival holding)

        public RealNamesOrigin(RealNamesGroup group, string raw, string ticker, int revenueM, int id, int order, bool inListed)
        {
            Group = group;
            Raw = raw;
            Ticker = ticker ?? string.Empty;
            RevenueM = revenueM;
            Id = id;
            Order = order;
            InListed = inListed;
        }
    }

    /// <summary>Why a line of the names file was left out.</summary>
    public enum RealNamesWhy
    {
        None = 0,
        Empty,          // no name
        TooLong,        // over the longest name
        Markup,         // holds a character that could break the game's labels
        Taken,          // another company has that name already
        Ticker,         // a ticker that is not 1 to 6 letters, digits or dots
        TickerTaken,    // another company has that ticker already
        Holds,          // is, or holds, the name a company has in the mod: that would change again as the names are told
        Unknown,        // the left side of a pair is no company of the mod
        Extra           // a line beyond the companies its part has to give
    }

    /// <summary>What reading a names file gave: the two maps and an exact count of what was taken and what was left out.</summary>
    public sealed class RealNamesResult
    {
        public readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal);     // original name to the name shown
        public readonly Dictionary<string, string> Tickers = new Dictionary<string, string>(StringComparer.Ordinal);   // original ticker to the ticker shown
        public int Taken;          // companies that now have a name of the file's (a name the same as the original counts)
        public int Ranked;         // of them, by a line of [Tech] or [Listed]
        public int Named;          // ... by a pair of [Names]
        public int Refused;        // lines refused (a name or ticker that cannot be used)
        public int Unknown;        // pairs whose left side is no company of the mod
        public int Extra;          // ranked lines beyond the companies there are to give them to
        public bool TooBig;        // the file was cut at its size
        public bool TooMany;       // the file was cut at its lines
        public int FirstLine;      // the first line left out, 1 based; 0 for none
        public string FirstText = string.Empty;   // that line as written, cut short
        public RealNamesWhy FirstWhy;
        public readonly List<string> Log = new List<string>(5);   // the first five lines left out, for the log

        /// <summary>Lines left out of all kinds: what the notice counts.</summary>
        public int LeftOut => Refused + Unknown + Extra;
    }

    /// <summary>
    /// Reads the player's names file and writes the one the options page makes. Game-free, so the offline checks run it: the sections
    /// [Tech], [Listed] and [Names], the limits, every reason a line is left out, and the template. The mod ships no real name: the
    /// file is the only source of a name, so the same file gives the same map on every machine. Cost: nothing per frame (a file is read
    /// on a button, a switch and a load).
    /// </summary>
    public static class RealNamesRules
    {
        public const int MostBytes = 131072;       // the file is read to this size and no further: a wrong file (a large binary) is never swallowed
        public const int MostLines = 2000;         // lines read; the rest is ignored and said once
        public const int MostName = 40;            // characters of a name: what the game's name plates and the market's columns hold
        public const int MostTicker = 6;           // characters of a ticker
        public const int MostLogLines = 5;         // refused lines the log carries
        public const int ShownLine = 40;           // characters of a refused line the notice quotes

        public const string TechHead = "[Tech]";
        public const string ListedHead = "[Listed]";
        public const string NamesHead = "[Names]";

        private enum Part { Names, Tech, Listed }

        private struct Line
        {
            public int No;
            public string Name;
            public string Ticker;
            public string Left;
            public string Text;
        }

        /// <summary>True for a name the file may give: not empty, within the length, and nothing the game's rich text could read as markup.</summary>
        public static RealNamesWhy NameWhy(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return RealNamesWhy.Empty;
            }
            if (name.Length > MostName)
            {
                return RealNamesWhy.TooLong;
            }
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c < ' ' || c == (char)127 || c == '<' || c == '>' || c == '{' || c == '}' || c == '|')
                {
                    return RealNamesWhy.Markup;
                }
            }
            return RealNamesWhy.None;
        }

        /// <summary>A ticker as the file writes it, upper case: 1 to 6 letters, digits or dots; null when it is none of that.</summary>
        public static string TickerOf(string ticker)
        {
            if (string.IsNullOrEmpty(ticker) || ticker.Length > MostTicker)
            {
                return null;
            }
            var b = new StringBuilder(ticker.Length);
            for (int i = 0; i < ticker.Length; i++)
            {
                char c = ticker[i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '.'))
                {
                    return null;
                }
                b.Append(char.ToUpperInvariant(c));
            }
            return b.ToString();
        }

        /// <summary>True when a letter or a digit: where a name may begin and end inside a line.</summary>
        public static bool IsWord(char c)
        {
            return char.IsLetterOrDigit(c);
        }

        /// <summary>True when <paramref name="name"/> holds <paramref name="raw"/> as whole words, in any case or as written.</summary>
        public static bool HoldsName(string name, string raw, bool anyCase = true)
        {
            if (string.IsNullOrEmpty(raw) || name.Length < raw.Length)
            {
                return false;
            }
            int from = 0;
            while (from <= name.Length - raw.Length)
            {
                int at = name.IndexOf(raw, from, anyCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
                if (at < 0)
                {
                    return false;
                }
                int end = at + raw.Length;
                if ((at == 0 || !IsWord(name[at - 1])) && (end == name.Length || !IsWord(name[end])))
                {
                    return true;
                }
                from = at + 1;
            }
            return false;
        }

        /// <summary>
        /// A .json names file of the plain shape {"Original": "New"} (the value may end in | TICKER as a line does) as the lines of a [Names]
        /// part, Original = New. <paramref name="pairs"/> counts the pairs made; <paramref name="left"/> the entries that cannot be one (a value that
        /// is no text, a name with an equals sign, a bar, a bracket or a hash at its start). Returns null when the text is no object of that shape at all.
        /// A byte order mark is skipped; the same text always gives the same lines.
        /// </summary>
        public static string FromJson(string json, out int pairs, out int left)
        {
            pairs = 0;
            left = 0;
            if (json == null)
            {
                return null;
            }
            int at = 0;
            if (json.Length > 0 && json[0] == '\uFEFF')
            {
                at = 1;
            }
            Blanks(json, ref at);
            if (at >= json.Length || json[at] != '{')
            {
                return null;
            }
            at++;
            var lines = new StringBuilder(json.Length);
            bool first = true;
            while (true)
            {
                Blanks(json, ref at);
                if (at >= json.Length)
                {
                    return null;
                }
                if (json[at] == '}')
                {
                    return lines.ToString();
                }
                if (!first)
                {
                    if (json[at] != ',')
                    {
                        return null;
                    }
                    at++;
                    Blanks(json, ref at);
                }
                first = false;
                string key;
                if (!JsonText(json, ref at, out key))
                {
                    return null;
                }
                Blanks(json, ref at);
                if (at >= json.Length || json[at] != ':')
                {
                    return null;
                }
                at++;
                Blanks(json, ref at);
                string value;
                if (at < json.Length && json[at] == '"')
                {
                    if (!JsonText(json, ref at, out value))
                    {
                        return null;
                    }
                }
                else
                {
                    value = null;
                    if (!JsonSkip(json, ref at))
                    {
                        return null;
                    }
                }
                key = key.Trim();
                if (value == null || key.Length == 0 || key[0] == '#' || key[0] == '[' || key.IndexOf('=') >= 0 || key.IndexOf('|') >= 0
                    || key.IndexOf('\n') >= 0 || (value.IndexOf('\n') >= 0) || (value.IndexOf('\r') >= 0))
                {
                    left++;
                    continue;
                }
                lines.Append(key).Append(" = ").Append(value).Append('\n');
                pairs++;
            }
        }

        private static void Blanks(string s, ref int at)
        {
            while (at < s.Length && (s[at] == ' ' || s[at] == '\t' || s[at] == '\r' || s[at] == '\n'))
            {
                at++;
            }
        }

        // A JSON string at at (its opening quote), unescaped; false when it does not end.
        private static bool JsonText(string s, ref int at, out string text)
        {
            text = null;
            if (at >= s.Length || s[at] != '"')
            {
                return false;
            }
            at++;
            var b = new StringBuilder(32);
            while (at < s.Length)
            {
                char c = s[at++];
                if (c == '"')
                {
                    text = b.ToString();
                    return true;
                }
                if (c != '\\')
                {
                    b.Append(c);
                    continue;
                }
                if (at >= s.Length)
                {
                    return false;
                }
                char e = s[at++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 'r': b.Append('\r'); break;
                    case 't': b.Append('\t'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        int code;
                        if (at + 4 > s.Length || !int.TryParse(s.Substring(at, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                        {
                            return false;
                        }
                        b.Append((char)code);
                        at += 4;
                        break;
                    default: b.Append(e); break;   // \" \\ and \/
                }
            }
            return false;
        }

        // A value that is no text (a number, true, null, a list or an object), stepped over; false when it is not well formed enough to find its end.
        private static bool JsonSkip(string s, ref int at)
        {
            int depth = 0;
            int start = at;
            while (at < s.Length)
            {
                char c = s[at];
                if (c == '"')
                {
                    string ignored;
                    if (!JsonText(s, ref at, out ignored))
                    {
                        return false;
                    }
                    continue;
                }
                if (c == '{' || c == '[')
                {
                    depth++;
                }
                else if (c == '}' || c == ']')
                {
                    if (depth == 0)
                    {
                        return at > start;
                    }
                    depth--;
                }
                else if (c == ',' && depth == 0)
                {
                    return at > start;
                }
                at++;
            }
            return false;
        }

        /// <summary>
        /// A refused line as a notice may quote it: cut short, and with anything the game's rich text or its {placeholders} could read
        /// (angle brackets, braces, control characters) written as a question mark, so the line that explains a mistake cannot break its notice.
        /// </summary>
        public static string Cut(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            int length = text.Length <= ShownLine ? text.Length : ShownLine;
            var b = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                char c = text[i];
                b.Append(c < ' ' || c == (char)127 || c == '<' || c == '>' || c == '{' || c == '}' ? '?' : c);
            }
            return b.ToString();
        }

        /// <summary>
        /// Reads a names file against the companies of the mod. [Tech] and [Listed] give names, largest company first (by revenue, then id), one
        /// to a line, with | TICKER after a name to change the ticker too; [Tech] is dealt first, [Listed] then deals to the largest listed
        /// companies that no line of [Tech] named; [Names] gives pairs, Original = New name | TICKER, applied last: a pair beats the lists.
        /// A line before any part counts as [Names]. A line the file may not use is left out and counted, the rest is used.
        /// </summary>
        public static RealNamesResult Parse(string text, IList<RealNamesOrigin> origins)
        {
            var result = new RealNamesResult();
            if (string.IsNullOrEmpty(text) || origins == null || origins.Count == 0)
            {
                return result;
            }
            if (text.Length > MostBytes)
            {
                text = text.Substring(0, MostBytes);
                result.TooBig = true;
            }
            if (text.Length > 0 && text[0] == '﻿')
            {
                text = text.Substring(1);
            }
            var tech = new List<Line>(16);
            var listed = new List<Line>(64);
            var pairs = new List<Line>(64);
            ReadLines(text, result, tech, listed, pairs);

            var state = new Deal(origins, result);
            state.DealTech(tech);
            state.DealListed(listed);
            state.Pairs(pairs);
            state.Finish();
            return result;
        }

        private static void ReadLines(string text, RealNamesResult result, List<Line> tech, List<Line> listed, List<Line> pairs)
        {
            Part part = Part.Names;
            int no = 0;
            int at = 0;
            while (at <= text.Length)
            {
                int end = text.IndexOf('\n', at);
                if (end < 0)
                {
                    end = text.Length;
                }
                if (at == text.Length)
                {
                    break;
                }
                no++;
                if (no > MostLines)
                {
                    result.TooMany = true;
                    break;
                }
                string raw = text.Substring(at, end - at).Trim();
                at = end + 1;
                if (raw.Length == 0 || raw[0] == '#')
                {
                    continue;
                }
                if (raw[0] == '[')
                {
                    if (string.Equals(raw, TechHead, StringComparison.OrdinalIgnoreCase))
                    {
                        part = Part.Tech;
                        continue;
                    }
                    if (string.Equals(raw, ListedHead, StringComparison.OrdinalIgnoreCase))
                    {
                        part = Part.Listed;
                        continue;
                    }
                    if (string.Equals(raw, NamesHead, StringComparison.OrdinalIgnoreCase))
                    {
                        part = Part.Names;
                        continue;
                    }
                }
                var line = new Line { No = no, Text = raw };
                string body = raw;
                if (part == Part.Names)
                {
                    int eq = raw.IndexOf('=');
                    if (eq < 0)
                    {
                        pairs.Add(new Line { No = no, Text = raw, Left = raw, Name = string.Empty, Ticker = null });
                        continue;
                    }
                    line.Left = raw.Substring(0, eq).Trim();
                    body = raw.Substring(eq + 1);
                }
                int bar = body.IndexOf('|');
                line.Name = (bar < 0 ? body : body.Substring(0, bar)).Trim();
                line.Ticker = bar < 0 ? null : body.Substring(bar + 1).Trim();
                if (part == Part.Tech)
                {
                    tech.Add(line);
                }
                else if (part == Part.Listed)
                {
                    listed.Add(line);
                }
                else
                {
                    pairs.Add(line);
                }
            }
        }

        // The state of one reading: who has which name, and the tickers that stand.
        private sealed class Deal
        {
            private readonly IList<RealNamesOrigin> _origins;
            private readonly RealNamesResult _result;
            private readonly Dictionary<string, int> _byRaw = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, int> _usedNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            private readonly Dictionary<string, int> _usedTickers = new Dictionary<string, int>(StringComparer.Ordinal);   // the tickers the file gave, and who has them
            private readonly Dictionary<string, int> _rawTickers = new Dictionary<string, int>(StringComparer.Ordinal);    // the tickers the mod writes, and whose they are
            private readonly string[] _name;
            private readonly string[] _ticker;
            private readonly byte[] _how;   // 0 none, 1 ranked, 2 pair

            public Deal(IList<RealNamesOrigin> origins, RealNamesResult result)
            {
                _origins = origins;
                _result = result;
                _name = new string[origins.Count];
                _ticker = new string[origins.Count];
                _how = new byte[origins.Count];
                for (int i = 0; i < origins.Count; i++)
                {
                    _byRaw[origins[i].Raw] = i;
                    if (origins[i].Ticker.Length > 0)
                    {
                        _rawTickers[origins[i].Ticker] = i;
                    }
                }
            }

            private List<int> Order(bool tech)
            {
                var order = new List<int>(_origins.Count);
                for (int i = 0; i < _origins.Count; i++)
                {
                    if (tech ? _origins[i].Group == RealNamesGroup.Tech : _origins[i].InListed)
                    {
                        order.Add(i);
                    }
                }
                order.Sort(Largest);
                return order;
            }

            private int Largest(int a, int b)
            {
                RealNamesOrigin x = _origins[a], y = _origins[b];
                int c = y.RevenueM.CompareTo(x.RevenueM);
                if (c == 0)
                {
                    c = x.Id.CompareTo(y.Id);
                }
                if (c == 0)
                {
                    c = x.Order.CompareTo(y.Order);
                }
                return c;
            }

            public void DealTech(List<Line> lines)
            {
                DealRanked(lines, Order(true));
            }

            public void DealListed(List<Line> lines)
            {
                DealRanked(lines, Order(false));
            }

            private void DealRanked(List<Line> lines, List<int> order)
            {
                int pos = 0;
                for (int i = 0; i < lines.Count; i++)
                {
                    while (pos < order.Count && _how[order[pos]] != 0)
                    {
                        pos++;   // named already by an earlier part
                    }
                    if (pos >= order.Count)
                    {
                        _result.Extra++;
                        Say(lines[i], RealNamesWhy.Extra);
                        continue;
                    }
                    if (Assign(order[pos], lines[i], 1))
                    {
                        pos++;
                    }
                }
            }

            public void Pairs(List<Line> lines)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    Line line = lines[i];
                    if (!_byRaw.TryGetValue(line.Left ?? string.Empty, out int who))
                    {
                        if (line.Name.Length == 0 && (line.Ticker == null || line.Ticker.Length == 0) && line.Text.IndexOf('=') >= 0)
                        {
                            continue;   // an unknown original with nothing on the right: the template's own line, ignored
                        }
                        _result.Unknown++;
                        Say(line, RealNamesWhy.Unknown);
                        continue;
                    }
                    if (line.Name.Length == 0 && (line.Ticker == null || line.Ticker.Length == 0))
                    {
                        continue;   // nothing on the right: left as it is
                    }
                    Assign(who, line, 2);
                }
            }

            private bool Assign(int who, Line line, byte how)
            {
                RealNamesOrigin o = _origins[who];
                string name = line.Name;
                RealNamesWhy why = NameWhy(name);
                bool same = why == RealNamesWhy.None && string.Equals(name, o.Raw, StringComparison.OrdinalIgnoreCase);
                if (why == RealNamesWhy.None && !same)
                {
                    why = Holds(name);
                }
                if (why == RealNamesWhy.None && !same && _usedNames.TryGetValue(name, out int owner) && owner != who)
                {
                    why = RealNamesWhy.Taken;
                }
                string ticker = null;
                if (why == RealNamesWhy.None && line.Ticker != null && line.Ticker.Length > 0 && o.Ticker.Length > 0)
                {
                    ticker = TickerOf(line.Ticker);
                    if (ticker == null)
                    {
                        why = RealNamesWhy.Ticker;
                    }
                    else if ((_usedTickers.TryGetValue(ticker, out int t) && t != who) || (_rawTickers.TryGetValue(ticker, out int r) && r != who))
                    {
                        why = RealNamesWhy.TickerTaken;   // nor may it be a ticker the mod writes: the tickers are told in text that may be told again
                    }
                }
                if (why != RealNamesWhy.None)
                {
                    _result.Refused++;
                    Say(line, why);
                    return false;
                }
                Release(who);
                _name[who] = same ? o.Raw : name;
                if (!same)
                {
                    _usedNames[name] = who;
                }
                if (ticker != null && ticker != o.Ticker)
                {
                    _ticker[who] = ticker;
                    _usedTickers[ticker] = who;
                }
                _how[who] = how;
                return true;
            }

            // A pair replaces what a list gave the company: its name and its ticker go back before the new ones are taken.
            private void Release(int who)
            {
                if (_how[who] == 0)
                {
                    return;
                }
                if (_name[who] != null && !string.Equals(_name[who], _origins[who].Raw, StringComparison.OrdinalIgnoreCase))
                {
                    _usedNames.Remove(_name[who]);
                }
                if (_ticker[who] != null)
                {
                    _usedTickers.Remove(_ticker[who]);
                }
                _name[who] = null;
                _ticker[who] = null;
                _how[who] = 0;
            }

            // A name must not be, nor hold as whole words, a name or ticker the mod writes: the names are told in text that may be told again.
            private RealNamesWhy Holds(string name)
            {
                for (int i = 0; i < _origins.Count; i++)
                {
                    if (HoldsName(name, _origins[i].Raw) || (_origins[i].Ticker.Length > 0 && HoldsName(name, _origins[i].Ticker, false)))
                    {
                        return RealNamesWhy.Holds;
                    }
                }
                return RealNamesWhy.None;
            }

            private void Say(Line line, RealNamesWhy why)
            {
                if (_result.FirstLine == 0)
                {
                    _result.FirstLine = line.No;
                    _result.FirstText = Cut(line.Text);
                    _result.FirstWhy = why;
                }
                if (_result.Log.Count < MostLogLines)
                {
                    _result.Log.Add("line " + line.No.ToString(CultureInfo.InvariantCulture) + " (" + why + "): " + Cut(line.Text));
                }
            }

            public void Finish()
            {
                for (int i = 0; i < _origins.Count; i++)
                {
                    if (_how[i] == 0)
                    {
                        continue;
                    }
                    _result.Taken++;
                    if (_how[i] == 1)
                    {
                        _result.Ranked++;
                    }
                    else
                    {
                        _result.Named++;
                    }
                    if (!string.Equals(_name[i], _origins[i].Raw, StringComparison.Ordinal))
                    {
                        _result.Names[_origins[i].Raw] = _name[i];
                    }
                    if (_ticker[i] != null)
                    {
                        _result.Tickers[_origins[i].Ticker] = _ticker[i];
                    }
                }
            }
        }

        /// <summary>
        /// The file the options page makes: a note, then the three parts, with [Names] listing every company of the mod by its group and
        /// its original on the left and nothing on the right. Read back, it gives no name and no refused line.
        /// </summary>
        public static string Template(IList<RealNamesOrigin> origins, string note, string techNote, string listedNote, string namesNote, Func<RealNamesGroup, string> groupHead)
        {
            var b = new StringBuilder(8192);
            AppendNote(b, note);
            b.Append(TechHead).Append("\r\n");
            AppendNote(b, techNote);
            b.Append("\r\n").Append(ListedHead).Append("\r\n");
            AppendNote(b, listedNote);
            b.Append("\r\n").Append(NamesHead).Append("\r\n");
            AppendNote(b, namesNote);
            var order = new List<RealNamesOrigin>(origins);
            order.Sort(ByGroupThenLargest);
            RealNamesGroup was = RealNamesGroup.Count;
            for (int i = 0; i < order.Count; i++)
            {
                if (order[i].Group != was)
                {
                    was = order[i].Group;
                    b.Append("\r\n");
                    AppendNote(b, groupHead != null ? groupHead(was) : was.ToString());
                }
                b.Append(order[i].Raw).Append(" =\r\n");
            }
            return b.ToString();
        }

        private static int ByGroupThenLargest(RealNamesOrigin x, RealNamesOrigin y)
        {
            int c = x.Group.CompareTo(y.Group);
            if (c == 0)
            {
                c = y.RevenueM.CompareTo(x.RevenueM);
            }
            if (c == 0)
            {
                c = x.Id.CompareTo(y.Id);
            }
            return c != 0 ? c : x.Order.CompareTo(y.Order);
        }

        private static void AppendNote(StringBuilder b, string note)
        {
            if (string.IsNullOrEmpty(note))
            {
                return;
            }
            string[] lines = note.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                b.Append(lines[i].Length == 0 ? "#" : "# " + lines[i]).Append("\r\n");
            }
        }
    }

    /// <summary>
    /// The names the player's file gives, held live. The mod writes every company's name as it always did, in every model, save, key and
    /// seed; the names are told only in a text on its way to the screen (<see cref="Text"/>) and in the few places that show one name alone
    /// (<see cref="Shown"/>). Nothing here is saved or sent: the maps are made from the file at a load, a button and the option. Main thread
    /// only. Cost: nothing per frame. <see cref="Text"/> is one flag test while the names are off or there are none; with names on it reads
    /// each text once as the text is built (a page opening, a notice, a card each second), looking up a letter at the start of a word.
    /// </summary>
    public static class RealNamesBook
    {
        private struct Mapped
        {
            public string Raw;
            public string Shown;
        }

        private static readonly List<RealNamesOrigin> OriginList = new List<RealNamesOrigin>(512);
        private static readonly Dictionary<string, RealNamesOrigin> ByRaw = new Dictionary<string, RealNamesOrigin>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> NoNames = new Dictionary<string, string>(0, StringComparer.Ordinal);
        private static Dictionary<string, string> _names = NoNames;
        private static Dictionary<string, string> _tickers = NoNames;
        public const int ToldCache = 512;          // lines whose told form is kept (a table scrolled in view binds the same few names again and again)
        public const int ToldCacheLine = 160;      // the longest line kept: a longer one is told each time
        private static readonly Dictionary<string, string> Told = new Dictionary<string, string>(ToldCache, StringComparer.Ordinal);   // line to told line, null when it holds no name
        private static Dictionary<char, Mapped[]> _starts = new Dictionary<char, Mapped[]>(0);   // what is told, by the first letter of the original, longest first
        private static bool _enabled;     // the option
        private static bool _on;          // the option and a map: what the answers ask

        /// <summary>Raised after the names changed (the option, a file read): the screens that keep a name of their own write it again.</summary>
        public static Action Changed;

        /// <summary>Bumped whenever what <see cref="Text"/> answers can have changed: a screen that caches a name remakes it when this moves.</summary>
        public static int Stamp { get; private set; }

        /// <summary>True while the option is on and the file gave at least one name.</summary>
        public static bool Active => _on;

        /// <summary>Every company name registered, in the order registered.</summary>
        public static IList<RealNamesOrigin> Origins => OriginList;

        /// <summary>How many names the file's map holds.</summary>
        public static int Count => _names.Count;

        /// <summary>How many tickers the file's map holds.</summary>
        public static int TickerCount => _tickers.Count;

        /// <summary>Registers one company name of the mod; false when it is empty, unusable in the file, or registered already (then its flags are widened).</summary>
        public static bool Register(RealNamesGroup group, string raw, string ticker = null, int revenueM = 0, int id = 0, bool inListed = false)
        {
            if (string.IsNullOrEmpty(raw) || raw.IndexOf('=') >= 0 || raw.IndexOf('|') >= 0 || raw[0] == '#' || raw[0] == '[' || raw != raw.Trim())
            {
                return false;
            }
            if (ByRaw.TryGetValue(raw, out RealNamesOrigin had))
            {
                had.InListed |= inListed;
                return false;
            }
            var o = new RealNamesOrigin(group, raw, ticker, revenueM, id, OriginList.Count, inListed);
            OriginList.Add(o);
            ByRaw[raw] = o;
            return true;
        }

        /// <summary>True when the mod writes this name.</summary>
        public static bool Knows(string raw)
        {
            return raw != null && ByRaw.ContainsKey(raw);
        }

        /// <summary>Forgets every registration and every name (the offline checks start each case clean).</summary>
        public static void Reset()
        {
            OriginList.Clear();
            ByRaw.Clear();
            _enabled = false;
            Apply(null);
        }

        /// <summary>Puts the option's state in: false makes every answer the original at once.</summary>
        public static void Enable(bool on)
        {
            if (_enabled == on)
            {
                return;
            }
            _enabled = on;
            Refresh();
        }

        /// <summary>Takes a reading's maps as the names shown; null takes them away.</summary>
        public static void Apply(RealNamesResult result)
        {
            _names = result != null && result.Names.Count > 0 ? result.Names : NoNames;
            _tickers = result != null && result.Tickers.Count > 0 ? result.Tickers : NoNames;
            MakeStarts();
            Refresh();
        }

        private static void Refresh()
        {
            _on = _enabled && (_names.Count > 0 || _tickers.Count > 0);
            Stamp++;
            Told.Clear();
            Changed?.Invoke();
        }

        private static void MakeStarts()
        {
            var by = new Dictionary<char, List<Mapped>>(32);
            Add(by, _names);
            Add(by, _tickers);
            var made = new Dictionary<char, Mapped[]>(by.Count);
            foreach (KeyValuePair<char, List<Mapped>> p in by)
            {
                p.Value.Sort((a, b) => b.Raw.Length != a.Raw.Length ? b.Raw.Length.CompareTo(a.Raw.Length) : string.CompareOrdinal(a.Raw, b.Raw));
                made[p.Key] = p.Value.ToArray();
            }
            _starts = made;
        }

        private static void Add(Dictionary<char, List<Mapped>> by, Dictionary<string, string> map)
        {
            foreach (KeyValuePair<string, string> p in map)
            {
                char c = p.Key[0];
                if (!by.TryGetValue(c, out List<Mapped> list))
                {
                    list = new List<Mapped>(4);
                    by[c] = list;
                }
                list.Add(new Mapped { Raw = p.Key, Shown = p.Value });
            }
        }

        /// <summary>The name to show for one name the mod writes (a building's, a tenant's): the file's when it gave one, else the same.</summary>
        public static string Shown(string raw)
        {
            if (!_on || raw == null)
            {
                return raw;
            }
            return _names.TryGetValue(raw, out string shown) ? shown : raw;
        }

        /// <summary>The ticker to show for a ticker the mod writes.</summary>
        public static string ShownTicker(string raw)
        {
            if (!_on || raw == null)
            {
                return raw;
            }
            return _tickers.TryGetValue(raw, out string shown) ? shown : raw;
        }

        /// <summary>
        /// A text with every name and ticker of the mod's in it told as the file gives them, whole words only, the longest first: the one
        /// call at the end of text on its way to the screen. The models, the saves and the shared market keep the mod's own names. Mapping a
        /// text again changes nothing, as no name or ticker the file gives is, or holds, one the mod writes.
        /// </summary>
        public static string Text(string line)
        {
            if (!_on || string.IsNullOrEmpty(line))
            {
                return line;
            }
            bool keep = line.Length <= ToldCacheLine;
            if (keep && Told.TryGetValue(line, out string known))
            {
                return known ?? line;   // (a line that holds no name is kept as null, so the caller gets its own string back)
            }
            string told = Tell(line);
            if (keep)
            {
                if (Told.Count >= ToldCache)
                {
                    Told.Clear();
                }
                Told[line] = ReferenceEquals(told, line) ? null : told;
            }
            return told;
        }

        private static string Tell(string line)
        {
            StringBuilder b = null;
            int copied = 0;
            int i = 0;
            while (i < line.Length)
            {
                if ((i == 0 || !RealNamesRules.IsWord(line[i - 1])) && _starts.TryGetValue(line[i], out Mapped[] candidates))
                {
                    int hit = -1;
                    for (int k = 0; k < candidates.Length && hit < 0; k++)
                    {
                        string raw = candidates[k].Raw;
                        int end = i + raw.Length;
                        if (end <= line.Length && string.CompareOrdinal(line, i, raw, 0, raw.Length) == 0 && (end == line.Length || !RealNamesRules.IsWord(line[end])))
                        {
                            hit = k;
                        }
                    }
                    if (hit >= 0)
                    {
                        if (b == null)
                        {
                            b = new StringBuilder(line.Length + 16);
                        }
                        b.Append(line, copied, i - copied).Append(candidates[hit].Shown);
                        i += candidates[hit].Raw.Length;
                        copied = i;
                        continue;
                    }
                }
                i++;
            }
            if (b == null)
            {
                return line;
            }
            b.Append(line, copied, line.Length - copied);
            return b.ToString();
        }

        /// <summary>True when <paramref name="query"/> is found in a name or ticker as the mod writes it, or as the player now sees it: a search by what is on screen.</summary>
        public static bool Finds(string raw, string query)
        {
            if (string.IsNullOrEmpty(query))
            {
                return true;
            }
            if (raw == null)
            {
                return false;
            }
            if (raw.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            string shown = Text(raw);
            return !ReferenceEquals(shown, raw) && shown.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
