using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The line tenders in a save: one entry of the save's data, short lines.
    ///
    ///   reallife:linemarket
    ///     LM1|since
    ///     H|hall|next open|holder|holder until|open tender|tenders put out     one per hall
    ///     T|id|hall|district|step|open day|close day|holder|told               a tender; its lines follow it
    ///     Q|maker|share|days|uptime                                            a rival's frozen quote
    ///     B|stance|crew|share|days|fee share|uptime|placed day|floored         the company's bid
    ///     R|winner|share|days|live day                                         the result once closed
    ///     S|tender|hall|district|step|share|fee share|live|end|installed|ended|renewal|taken   a line the company carries
    ///
    /// Numbers are in the invariant culture, a district is escaped as the utilities' own are. A line of a kind this version does not know (from a later one) is skipped, and fields past the ones
    /// it knows are left; a first line of another version leaves the whole entry unread, and it is then kept as it was read (Core/SaveLines). A save without the key starts the market afresh.
    /// Game-free. Nothing per frame: read at a load, written at a save.
    /// </summary>
    public static class LineMarketStore
    {
        public const string Key = LineMarketCatalogue.StoreKey;
        private const string Version = "LM1";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Write(LineMarketFile f)
        {
            var b = new StringBuilder(64 + f.Tenders.Count * 120 + f.Lines.Count * 90);
            b.Append(Version).Append('|').Append(f.Since.ToString(Inv));
            for (int r = 0; r < f.Halls.Length; r++)
            {
                LineHall h = f.Halls[r];
                b.Append("\nH|").Append(r.ToString(Inv)).Append('|').Append(h.NextOpen.ToString(Inv)).Append('|').Append(h.Holder.ToString(Inv)).Append('|').Append(h.HolderUntil.ToString(Inv))
                    .Append('|').Append(h.OpenId.ToString(Inv)).Append('|').Append(h.Seq.ToString(Inv));
            }
            for (int i = 0; i < f.Tenders.Count; i++)
            {
                LineTender t = f.Tenders[i];
                b.Append("\nT|").Append(t.Id.ToString(Inv)).Append('|').Append(t.Hall.ToString(Inv)).Append('|').Append(UtilitiesStore.Escape(t.District)).Append('|').Append(t.Step.ToString(Inv))
                    .Append('|').Append(t.OpenDay.ToString(Inv)).Append('|').Append(t.CloseDay.ToString(Inv)).Append('|').Append(t.Holder.ToString(Inv)).Append('|').Append(t.Told ? '1' : '0');
                for (int q = 0; q < t.Quotes.Count; q++)
                {
                    LineQuote c = t.Quotes[q];
                    b.Append("\nQ|").Append(c.Maker.ToString(Inv)).Append('|').Append(c.Share.ToString(Inv)).Append('|').Append(c.Days.ToString(Inv)).Append('|').Append(c.Uptime.ToString(Inv));
                }
                if (t.Bid != null)
                {
                    LineBid d = t.Bid;
                    b.Append("\nB|").Append(d.Stance.ToString(Inv)).Append('|').Append(d.Crew.ToString(Inv)).Append('|').Append(d.Share.ToString(Inv)).Append('|').Append(d.Days.ToString(Inv))
                        .Append('|').Append(d.FeeShare.ToString(Inv)).Append('|').Append(d.Uptime.ToString(Inv)).Append('|').Append(d.PlacedDay.ToString(Inv)).Append('|').Append(d.Floored
                            ? '1' : '0');
                }
                if (t.Result != null)
                {
                    LineResult r = t.Result;
                    b.Append("\nR|").Append(r.Winner.ToString(Inv)).Append('|').Append(r.Share.ToString(Inv)).Append('|').Append(r.Days.ToString(Inv)).Append('|').Append(r.Live.ToString(Inv));
                }
            }
            for (int i = 0; i < f.Lines.Count; i++)
            {
                LineHeld l = f.Lines[i];
                b.Append("\nS|").Append(l.TenderId.ToString(Inv)).Append('|').Append(l.Hall.ToString(Inv)).Append('|').Append(UtilitiesStore.Escape(l.District))
                    .Append('|').Append(l.Step.ToString(Inv))
                    .Append('|').Append(l.Share.ToString(Inv)).Append('|').Append(l.FeeShare.ToString(Inv)).Append('|').Append(l.LiveDay.ToString(Inv)).Append('|').Append(l.EndDay.ToString(Inv))
                    .Append('|').Append(l.Installed ? '1' : '0').Append('|').Append(l.Ended ? '1' : '0').Append('|').Append(l.Renewal ? '1' : '0').Append('|').Append(l.Taken.ToString(Inv));
            }
            return b.ToString();
        }

        /// <summary>The file from the save's text; null if it is not this version's or cannot be read at all.</summary>
        public static LineMarketFile Read(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            try
            {
                string[] lines = text.Split('\n');
                string[] head = lines[0].TrimEnd('\r').Split('|');
                if (head.Length < 2 || head[0] != Version)
                {
                    return null;
                }
                var f = new LineMarketFile { Since = Math.Max(0, I(head, 1, 0)) };
                LineTender t = null;
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] c = lines[i].TrimEnd('\r').Split('|');
                    switch (c[0])
                    {
                        case "H":
                            ReadHall(f, c);
                            break;
                        case "T":
                            t = ReadTender(f, c);
                            break;
                        case "Q":
                            if (t != null && c.Length >= 5 && t.Quotes.Count < LineMarketCatalogue.Bidders)
                            {
                                int maker = I(c, 1, -1);
                                if (maker >= 0 && maker < LineMarketCatalogue.Company)
                                {
                                    t.Quotes.Add(new LineQuote { Maker = maker, Share = Math.Max(1, Math.Min(3000, I(c, 2, 1000))), Days = Math.Max(0, I(c, 3, 0)), Uptime = Math.Max(0,
                                        Math.Min(1000, I(c, 4, 995))) });
                                }
                            }
                            break;
                        case "B":
                            if (t != null && c.Length >= 9)
                            {
                                t.Bid = new LineBid
                                {
                                    Stance = Math.Max(0, Math.Min(2, I(c, 1, 1))), Crew = Math.Max(0, Math.Min(2, I(c, 2, 1))), Share = Math.Max(1, Math.Min(3000, I(c, 3, 1000))),
                                    Days = Math.Max(0, I(c, 4, 0)), FeeShare = Math.Max(0, Math.Min(3000, I(c, 5, 1000))), Uptime = Math.Max(0, Math.Min(1000, I(c, 6, 995))),
                                    PlacedDay = I(c, 7, 0), Floored = I(c, 8, 0) != 0
                                };
                            }
                            break;
                        case "R":
                            if (t != null && c.Length >= 5)
                            {
                                t.Result = new LineResult
                                {
                                    Winner = Math.Max(-1, Math.Min(LineMarketCatalogue.Company, I(c, 1, -1))), Share = Math.Max(0, Math.Min(3000, I(c, 2, 0))), Days = Math.Max(0, I(c, 3, 0)),
                                        Live = I(c, 4, 0)
                                };
                            }
                            break;
                        case "S":
                            ReadLine(f, c);
                            break;
                    }
                }
                Settle(f);
                return f;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void ReadHall(LineMarketFile f, string[] c)
        {
            int r = I(c, 1, -1);
            if (r < 0 || r >= f.Halls.Length || c.Length < 7)
            {
                return;
            }
            LineHall h = f.Halls[r];
            h.NextOpen = Math.Max(0, I(c, 2, 0));
            h.Holder = Math.Max(-1, Math.Min(LineMarketCatalogue.Company, I(c, 3, -1)));
            h.HolderUntil = Math.Max(0, I(c, 4, 0));
            h.OpenId = I(c, 5, -1);
            h.Seq = Math.Max(0, I(c, 6, 0));
        }

        private static LineTender ReadTender(LineMarketFile f, string[] c)
        {
            int id = I(c, 1, -1), hall = I(c, 2, -1);
            if (id < 0 || hall < 0 || hall >= LineMarketCatalogue.Halls || c.Length < 9 || f.Find(id) != null || f.Tenders.Count >= LineMarketCatalogue.TendersMost + LineMarketCatalogue.Halls)
            {
                return null;
            }
            var t = new LineTender
            {
                Id = id, Hall = hall, District = (UtilitiesStore.Unescape(c[3]) ?? string.Empty), Step = LeasedLineRules.Step(I(c, 4, 0)), OpenDay = I(c, 5, 0), CloseDay = I(c, 6, 0),
                Holder = Math.Max(-1, Math.Min(LineMarketCatalogue.Company, I(c, 7, -1))), Told = I(c, 8, 0) != 0
            };
            f.Tenders.Add(t);
            return t;
        }

        private static void ReadLine(LineMarketFile f, string[] c)
        {
            if (c.Length < 13 || f.Lines.Count >= LineMarketCatalogue.LinesMost + LineMarketCatalogue.Halls)
            {
                return;
            }
            f.Lines.Add(new LineHeld
            {
                TenderId = I(c, 1, 0), Hall = Math.Max(0, Math.Min(LineMarketCatalogue.Halls - 1, I(c, 2, 0))), District = (UtilitiesStore.Unescape(c[3]) ?? string.Empty),
                    Step = LeasedLineRules.Step(I(c, 4, 0)),
                Share = Math.Max(1, Math.Min(3000, I(c, 5, 1000))), FeeShare = Math.Max(0, Math.Min(3000, I(c, 6, 1000))), LiveDay = I(c, 7, 0), EndDay = I(c, 8, 0), Installed = I(c, 9, 0) != 0,
                Ended = I(c, 10, 0) != 0, Renewal = I(c, 11, 0) != 0, Taken = Math.Max(0L, L(c, 12))
            });
        }

        // A hall's open tender that the file does not hold is let go, so a hall is never stuck behind a tender it cannot find.
        private static void Settle(LineMarketFile f)
        {
            for (int i = 0; i < f.Halls.Length; i++)
            {
                LineTender open = f.Halls[i].OpenId >= 0 ? f.Find(f.Halls[i].OpenId) : null;
                if (f.Halls[i].OpenId >= 0 && (open == null || open.Closed || open.Hall != i))
                {
                    f.Halls[i].OpenId = -1;
                }
            }
        }

        /// <summary>The save's file, a new one if it has none, or null when its entry is one this version cannot read (kept as read).</summary>
        public static LineMarketFile Load(Dictionary<string, string> data)
        {
            if (data == null || !data.TryGetValue(Key, out string text) || string.IsNullOrEmpty(text))
            {
                return new LineMarketFile();
            }
            LineMarketFile f = Read(text);
            if (f == null)
            {
                SaveLines.Unreadable(data, Key, "it could not be read");
            }
            return f;
        }

        public static void Save(Dictionary<string, string> data, LineMarketFile f)
        {
            if (data != null && f != null)
            {
                data[Key] = Write(f);
            }
        }

        private static int I(string[] a, int at, int fallback)
        {
            return at < a.Length && int.TryParse(a[at], NumberStyles.Integer, Inv, out int v) ? v : fallback;
        }

        private static long L(string[] a, int at)
        {
            return at < a.Length && long.TryParse(a[at], NumberStyles.Integer, Inv, out long v) ? v : 0L;
        }
    }
}
