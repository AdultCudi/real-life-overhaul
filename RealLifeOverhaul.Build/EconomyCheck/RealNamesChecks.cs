using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using DiscPath = System.IO.Path;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Markets;

// A player asked for an easy setting that swaps the made up company names for real ones, names only. The mod ships no real company name:
// the player writes them in a file of their own (Scripts/Core/RealNamesRules.cs, RealNamesGame.cs, Wiring/RealNamesTables.cs). The names are
// told only in a text on its way to the screen, so no save, key, seed or shared market ever holds one. First the file's rules against made up
// companies of this check's own (reading, dealing, every reason a line is left out, the template), then the book (off, longest first, whole
// words, again), then the real catalogues (every table registered, the file's note and the market with and without names), then the sources
// (nothing saved or sent, nothing per frame, the option) and the texts. No company here is a real one.
internal static partial class Program
{
    private const string RnPath = @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts";

    private static void RealNames()
    {
        RnRead();
        RnDeal();
        RnRefused();
        RnLimits();
        RnTemplate();
        RnBook();
        RnPerformance();
        RnCatalogues();
        RnMarket();
        RnBuildings();
        RnAudit();
        RnSources();
        RnWords();
        RnBanned();
        RealNamesBook.Reset();
    }

    // Made up companies: five tech firms (two of them level on revenue), six listed, a holding, a cleaner and a tower.
    private static void RnFixture(bool backwards = false)
    {
        RealNamesBook.Reset();
        var rows = new List<object[]>
        {
            new object[] { RealNamesGroup.Tech, "Alder Software", "ALD", 900, 10, true },
            new object[] { RealNamesGroup.Tech, "Birch Systems", "BIR", 800, 11, true },
            new object[] { RealNamesGroup.Tech, "Cedar Online", "CED", 800, 9, true },
            new object[] { RealNamesGroup.Tech, "Dogwood Games", "DOG", 100, 12, true },
            new object[] { RealNamesGroup.Tech, "Elm Payments", "ELP", 50, 13, true },
            new object[] { RealNamesGroup.Listed, "Fern Bank", "FRN", 950, 20, true },
            new object[] { RealNamesGroup.Listed, "Gorse Insurance", "GRS", 700, 21, true },
            new object[] { RealNamesGroup.Listed, "Hazel Stores", "HZL", 600, 22, true },
            new object[] { RealNamesGroup.Listed, "Ivy Energy", "IVE", 500, 23, true },
            new object[] { RealNamesGroup.Listed, "Juniper Media", "JNP", 400, 24, true },
            new object[] { RealNamesGroup.Listed, "Kale Foods", "KLF", 300, 25, true },
            new object[] { RealNamesGroup.Holdings, "Larch Holdings", "LRH", 5000, 30, false },
            new object[] { RealNamesGroup.Cleaning, "Maple Cleaners", null, 0, 0, false },
            new object[] { RealNamesGroup.Places, "Nettle Tower", null, 0, 0, false }
        };
        if (backwards)
        {
            rows.Reverse();
        }
        foreach (object[] r in rows)
        {
            RealNamesBook.Register((RealNamesGroup)r[0], (string)r[1], (string)r[2], (int)r[3], (int)r[4], (bool)r[5]);
        }
    }

    private static string RnJoin(string eol, params string[] lines) => string.Join(eol, lines) + eol;

    private static RealNamesResult RnParse(string text) => RealNamesRules.Parse(text, RealNamesBook.Origins);

    private static string RnMap(RealNamesResult r)
    {
        var parts = new List<string>();
        foreach (KeyValuePair<string, string> p in r.Names)
        {
            parts.Add(p.Key + ">" + p.Value);
        }
        foreach (KeyValuePair<string, string> p in r.Tickers)
        {
            parts.Add("#" + p.Key + ">" + p.Value);
        }
        parts.Sort(StringComparer.Ordinal);
        return string.Join("|", parts);
    }

    // Reading: the parts, case, the byte order mark, both line ends, notes, pairs with tickers, a line before any part.
    private static void RnRead()
    {
        RnFixture();
        string[] lines =
        {
            "# notes are ignored", "[tech]", "Tech One | TON", "", "Tech Two", "  Tech Three  |  tth ", "# a note in the middle", "[LISTED]", "List One | LON", "List Two", "List Three", "[Names]",
            "Nettle Tower = The Tall Tower"
        };
        RealNamesResult lf = RnParse(RnJoin("\n", lines));
        RealNamesResult crlf = RnParse("\uFEFF" + RnJoin("\r\n", lines));
        Check(lf.Taken == 7 && lf.Ranked == 6 && lf.Named == 1 && lf.LeftOut == 0 && lf.FirstLine == 0, "real names: the three parts are read, six lines of the lists and one pair taken, none left out (taken " + lf.Taken + ", left out " + lf.LeftOut + ")");
        Check(RnMap(lf) == RnMap(crlf) && crlf.Taken == 7, "real names: a byte order mark and Windows line ends read the same as plain ones");
        Check(lf.Names["Alder Software"] == "Tech One" && lf.Names["Cedar Online"] == "Tech Two" && lf.Names["Birch Systems"] == "Tech Three",
            "real names: [Tech] gives the largest tech firm the first line: Alder, then Cedar over Birch (level on revenue, the lower id first)");
        Check(lf.Tickers["ALD"] == "TON" && lf.Tickers["BIR"] == "TTH" && !lf.Tickers.ContainsKey("CED"), "real names: a ticker after | is upper cased and taken, a line without one leaves the ticker as it is");
        Check(lf.Names["Fern Bank"] == "List One" && lf.Names["Gorse Insurance"] == "List Two" && lf.Names["Hazel Stores"] == "List Three" && lf.Tickers["FRN"] == "LON",
            "real names: [Listed] goes to the largest listed companies that [Tech] did not name, so the tech firms in between are skipped");
        Check(lf.Names["Nettle Tower"] == "The Tall Tower", "real names: [Names] gives a pair, a place's name as well as a company's");
        RnFixture();
        RealNamesResult early = RnParse(RnJoin("\n", "Fern Bank = Early Bank | ERB", "[names]", "Gorse Insurance = Later Insurance"));
        Check(early.Taken == 2 && early.Named == 2 && early.Names["Fern Bank"] == "Early Bank" && early.Tickers["FRN"] == "ERB", "real names: a line before any part counts as [Names]");
        RealNamesResult empty = RnParse(RnJoin("\n", "[Names]", "Fern Bank =", "Gorse Insurance = ", "# Hazel Stores = Hidden"));
        Check(empty.Taken == 0 && empty.LeftOut == 0 && empty.Names.Count == 0, "real names: an empty right side and a note leave a company as it is");
        Check(RnParse(string.Empty).Taken == 0 && RnParse(null).Taken == 0 && RealNamesRules.Parse("[Tech]\nOne", new List<RealNamesOrigin>()).Taken == 0,
            "real names: no file, an empty one, or no companies give nothing and fail nothing");
    }

    // Dealing: the order, a pair beats the lists, a second reading is the same, the order a table was read in does not matter.
    private static void RnDeal()
    {
        RnFixture();
        string text = RnJoin("\n", "[Tech]", "Tech One | TON", "Tech Two", "Tech Three", "Tech Four", "Tech Five", "Tech Six", "Tech Seven", "[Listed]", "List One", "List Two", "[Names]", "Alder Software = Pair Alder | PAL", "Hazel Stores = Pair Hazel");
        RealNamesResult a = RnParse(text);
        Check(a.Names["Alder Software"] == "Pair Alder" && a.Tickers["ALD"] == "PAL" && a.Names["Hazel Stores"] == "Pair Hazel" && a.Named == 2,
            "real names: a pair in [Names] beats the lists, name and ticker both, whichever way the lists dealt");
        Check(a.Extra == 2 && a.Refused == 0 && a.FirstWhy == RealNamesWhy.Extra && a.FirstLine == 7, "real names: the two lines of [Tech] past the five tech firms are counted as extra, the first of them line " + a.FirstLine);
        Check(a.Names["Fern Bank"] == "List One" && a.Names["Gorse Insurance"] == "List Two" && a.Ranked >= 6, "real names: after five tech names the listed lines go to the largest, Fern and Gorse");
        Check(RnMap(a) == RnMap(RnParse(text)), "real names: the same file gives the same names twice");
        RnFixture(true);
        Check(RnMap(RnParse(text)) == RnMap(a), "real names: the tables read in the other order give the same names");
        RnFixture();
        RealNamesResult dup = RnParse(RnJoin("\n", "[Tech]", "Same Name", "Same Name", "Other Name"));
        Check(dup.Refused == 1 && dup.Names["Alder Software"] == "Same Name" && dup.Names["Cedar Online"] == "Other Name" && !dup.Names.ContainsKey("Birch Systems"),
            "real names: a name used twice is refused the second time and the line takes no company, the next line goes to the next one");
        RealNamesResult same = RnParse(RnJoin("\n", "[Names]", "Larch Holdings = Larch Holdings"));
        Check(same.Taken == 1 && same.Names.Count == 0 && same.LeftOut == 0, "real names: a name the same as the original counts as taken and changes nothing");
    }

    // Every reason a line is left out, counted exactly.
    private static void RnRefused()
    {
        RnFixture();
        string[] lines =
        {
            "# note", "[Names]",
            "Alder Software = Name With <Tag>",
            "Birch Systems = {Braces}",
            "Cedar Online = An extremely long name that goes past the forty characters",
            "Dogwood Games = Elm Payments",
            "Elm Payments = Same Name | ABCDEFG",
            "Fern Bank = Shared Name | SHR",
            "Gorse Insurance = shared name | SHX",
            "Hazel Stores = Fine Name | SHR",
            "Ivy Energy = Fine Two | tiny",
            "Nobody Ltd = Whatever",
            "Juniper Media =",
            "Kale Foods = Kale Foods Group",
            "Larch Holdings = Larch Holdings",
            "Maple Cleaners = Orchard Cleaners | XYZ",
            "Nettle Tower = Taller | ALD"
        };
        RealNamesResult r = RnParse(RnJoin("\n", lines));
        Check(r.Refused == 8 && r.Unknown == 1 && r.Extra == 0 && r.LeftOut == 9, "real names: eight lines refused, one unknown and none extra (refused " + r.Refused + ", unknown " + r.Unknown + ", extra " + r.Extra + ")");
        Check(r.Taken == 5 && r.Named == 5 && r.Ranked == 0 && !r.Tickers.ContainsKey("MPL"), "real names: the five good pairs are taken, a ticker for a company that has none is ignored (taken " + r.Taken + ")");
        Check(r.FirstLine == 3 && r.FirstWhy == RealNamesWhy.Markup && r.FirstText.StartsWith("Alder Software = Name With", StringComparison.Ordinal),
            "real names: the first line left out is named by its number, the reason and its words (line " + r.FirstLine + ", " + r.FirstWhy + ")");
        // the notice quotes the line: nothing the game's rich text or its placeholders could read may go in with it
        string quoted = RealNamesRules.Cut("<size=400>Foo = {why} <color=red>\tBar | BAR " + new string('x', 60));
        Check(r.FirstText.IndexOf('<') < 0 && r.FirstText.IndexOf('>') < 0 && quoted.IndexOf('<') < 0 && quoted.IndexOf('>') < 0 && quoted.IndexOf('{') < 0 && quoted.IndexOf('}') < 0
              && quoted.IndexOf('\t') < 0 && quoted.Length == RealNamesRules.ShownLine && quoted.StartsWith("?size=400?Foo = ?why? ?color=red??Bar", StringComparison.Ordinal) && RealNamesRules.Cut(null) == string.Empty,
            "real names: a refused line is quoted in the notice without angle brackets, braces or control characters, cut to " + RealNamesRules.ShownLine + " (" + quoted + ")");
        Check(r.Log.Count == RealNamesRules.MostLogLines && r.Log[0].StartsWith("line 3 (Markup)", StringComparison.Ordinal), "real names: the log keeps the first five lines left out");
        Check(RealNamesRules.NameWhy("A<b>") == RealNamesWhy.Markup && RealNamesRules.NameWhy("A|b") == RealNamesWhy.Markup && RealNamesRules.NameWhy("A\tb") == RealNamesWhy.Markup
              && RealNamesRules.NameWhy(new string('x', 41)) == RealNamesWhy.TooLong && RealNamesRules.NameWhy(new string('x', 40)) == RealNamesWhy.None && RealNamesRules.NameWhy("") == RealNamesWhy.Empty,
            "real names: a name is refused for markup, a bar, a control character, or 41 characters, and 40 are fine");
        Check(RealNamesRules.TickerOf("ab.c1") == "AB.C1" && RealNamesRules.TickerOf("ABCDEFG") == null && RealNamesRules.TickerOf("A B") == null && RealNamesRules.TickerOf("") == null && RealNamesRules.TickerOf("A#") == null,
            "real names: a ticker is 1 to 6 letters, digits or dots, upper cased");
        string[] kinds = { "Birch Systems = Short Name | SHR", "Gorse Insurance = A Name | FRN" };
        RealNamesResult tick = RnParse(RnJoin("\n", "[Names]", "Fern Bank = First | SHR", kinds[0], kinds[1]));
        Check(tick.Named == 1 && tick.Refused == 2 && tick.FirstWhy == RealNamesWhy.TickerTaken, "real names: a ticker the file gave twice, or one the mod writes for another company, is refused (" + tick.Refused + ")");
        RealNamesResult holds = RnParse(RnJoin("\n", "[Names]", "Fern Bank = The Alder Software Group", "Gorse Insurance = Alder Softwares", "Hazel Stores = PreALD"));
        Check(holds.Refused == 1 && holds.Taken == 2 && holds.Names["Gorse Insurance"] == "Alder Softwares" && holds.Names["Hazel Stores"] == "PreALD",
            "real names: a name that holds an original name as whole words is refused, one that only contains its letters or a ticker as part of a word is not");
    }

    // 128 KB and 2,000 lines, said once.
    private static void RnLimits()
    {
        RnFixture();
        var sb = new StringBuilder();
        for (int i = 0; i < RealNamesRules.MostLines; i++)
        {
            sb.Append("# note ").Append(i).Append('\n');
        }
        sb.Append("[Names]\nFern Bank = Too Late\n");
        RealNamesResult many = RnParse(sb.ToString());
        Check(many.TooMany && many.Taken == 0 && !many.TooBig, "real names: a pair after 2,000 lines is ignored and the file is said to be cut");
        sb.Clear();
        sb.Append("[Names]\nGorse Insurance = Early One\n");
        while (sb.Length < RealNamesRules.MostBytes)
        {
            sb.Append("# fill fill fill fill fill fill fill fill\n");
        }
        sb.Append("Fern Bank = Too Late\n");
        RealNamesResult big = RnParse(sb.ToString());
        Check(big.TooBig && big.Names.ContainsKey("Gorse Insurance") && !big.Names.ContainsKey("Fern Bank") && big.Taken == 1, "real names: a name past 128 KB is ignored, one before it is taken");
        sb.Clear();
        for (int i = 0; i < RealNamesRules.MostLines - 1; i++)
        {
            sb.Append("# note\n");
        }
        sb.Append("[Names]\n");
        Check(!RnParse(sb.ToString()).TooMany, "real names: a file of exactly 2,000 lines is read whole");
    }

    // The file the button makes reads back as nothing taken, nothing left out, and lists every original once.
    private static void RnTemplate()
    {
        RnFixture();
        string made = RealNamesRules.Template(RealNamesBook.Origins, "Note line one\n\nNote line two", "tech note", "listed note", "names note", g => "Group " + g);
        RealNamesResult r = RnParse(made);
        Check(r.Taken == 0 && r.LeftOut == 0 && !r.TooBig && !r.TooMany, "real names: the made file read back gives nothing and leaves nothing out");
        bool every = true;
        foreach (RealNamesOrigin o in RealNamesBook.Origins)
        {
            every &= made.Contains("\r\n" + o.Raw + " =\r\n");
        }
        Check(every && made.StartsWith("# Note line one\r\n#\r\n# Note line two\r\n[Tech]", StringComparison.Ordinal) && made.Contains("\r\n[Listed]\r\n") && made.Contains("\r\n[Names]\r\n"),
            "real names: the made file has the note, the three parts and every original name once");
        Check(made.IndexOf("Alder Software =", StringComparison.Ordinal) < made.IndexOf("Cedar Online =", StringComparison.Ordinal) && made.IndexOf("Cedar Online =", StringComparison.Ordinal) < made.IndexOf("Birch Systems =", StringComparison.Ordinal)
              && made.IndexOf("# Group Tech", StringComparison.Ordinal) < made.IndexOf("# Group Listed", StringComparison.Ordinal),
            "real names: [Names] lists each group largest first (level firms by id)");
        string edited = made.Replace("Alder Software =", "Alder Software = Edited One | ED1");
        RealNamesResult e = RnParse(edited);
        Check(e.Taken == 1 && e.Names["Alder Software"] == "Edited One" && e.Tickers["ALD"] == "ED1", "real names: filling in one line of the made file takes that one name");
        Check(!RealNamesBook.Register(RealNamesGroup.Tech, "Bad = Name") && !RealNamesBook.Register(RealNamesGroup.Tech, "[Part]") && !RealNamesBook.Register(RealNamesGroup.Tech, "# note") && !RealNamesBook.Register(RealNamesGroup.Tech, " padded ")
              && !RealNamesBook.Register(RealNamesGroup.Tech, "Alder Software") && RealNamesBook.Origins.Count == 14,
            "real names: a name that would break the file's own format, or one registered twice, is not registered");
    }

    // The book: off, one name, a text, longest first, whole words, again.
    private static void RnBook()
    {
        RnFixture();
        RealNamesBook.Register(RealNamesGroup.Listed, "Harbour Bank", "HBK", 10, 40, true);
        RealNamesBook.Register(RealNamesGroup.Listed, "Harbour Bank Group", "HBG", 20, 41, true);
        RealNamesResult r = RnParse(RnJoin("\n", "[Names]", "Alder Software = Tech One | TON", "Harbour Bank = Sea Bank | SEB", "Harbour Bank Group = Sea Group | SEG", "Birch Systems = Birch"));
        string line = "Alder Software met Harbour Bank Group and Harbour Bank (HBK, HBG, ALD)";
        RealNamesBook.Apply(r);
        Check(!RealNamesBook.Active && ReferenceEquals(RealNamesBook.Text(line), line) && ReferenceEquals(RealNamesBook.Shown("Alder Software"), "Alder Software"), "real names: with the option off every answer is the very same text");
        int before = RealNamesBook.Stamp;
        RealNamesBook.Enable(true);
        Check(RealNamesBook.Active && RealNamesBook.Stamp != before, "real names: switching the option on moves the stamp the screens watch");
        Check(RealNamesBook.Text(line) == "Tech One met Sea Group and Sea Bank (SEB, SEG, TON)", "real names: names and tickers are told, the longer name first (" + RealNamesBook.Text(line) + ")");
        Check(RealNamesBook.Shown("Alder Software") == "Tech One" && RealNamesBook.ShownTicker("ALD") == "TON" && RealNamesBook.Shown("Elm Payments") == "Elm Payments" && RealNamesBook.Shown(null) == null,
            "real names: one name or ticker is told alone, one with no pair is itself");
        Check(RealNamesBook.Text("Alder Softwares, alder software, MyALD, ALDER, ALD1") == "Alder Softwares, alder software, MyALD, ALDER, ALD1", "real names: only whole words of the same case are told");
        Check(RealNamesBook.Text("<b>Alder Software</b>: Alder Software's day. ALD.") == "<b>Tech One</b>: Tech One's day. TON.", "real names: a name in markup, with a possessive or before a full stop is told");
        bool again = true;
        foreach (string s in new[] { line, "Birch Systems and Tech One", "ALD TON SEB", "Harbour Bank Group Harbour Bank" })
        {
            again &= RealNamesBook.Text(RealNamesBook.Text(s)) == RealNamesBook.Text(s);
        }
        Check(again, "real names: telling a text twice changes nothing more than telling it once");
        Check(RealNamesBook.Text("Birch Systems") == "Birch" && RealNamesBook.Text(string.Empty) == string.Empty && RealNamesBook.Text(null) == null, "real names: an empty or missing text stays so");
        RealNamesBook.Enable(false);
        Check(!RealNamesBook.Active && ReferenceEquals(RealNamesBook.Text(line), line), "real names: switched off again, every original is back at once");
        RealNamesBook.Enable(true);
        RealNamesBook.Apply(null);
        Check(!RealNamesBook.Active && ReferenceEquals(RealNamesBook.Text(line), line) && RealNamesBook.Count == 0, "real names: no map, nothing told, with the option on");
        Check(RealNamesBook.Finds("Alder Software", "alder") && !RealNamesBook.Finds("Alder Software", "tech"), "real names: a search finds the original while there is no map");
        RealNamesBook.Apply(r);
        Check(RealNamesBook.Finds("Alder Software", "tech one") && RealNamesBook.Finds("Alder Software", "alder") && RealNamesBook.Finds("ALD", "ton") && RealNamesBook.Finds("Elm Payments", ""),
            "real names: a search finds a company by the name on the screen and by the original");
        int told = 0;
        RealNamesBook.Changed = () => told++;
        RealNamesBook.Apply(null);
        RealNamesBook.Enable(false);
        Check(told == 2, "real names: the screens that keep a name are told when the names change (" + told + ")");
    }

    // Nothing allocated while no name is in a text, and a book of hundreds of names read in a few milliseconds.
    private static void RnPerformance()
    {
        RnFixture();
        for (int i = 0; i < 400; i++)
        {
            RealNamesBook.Register(RealNamesGroup.Places, "Placeholder Firm " + (char)('A' + i % 26) + (char)('a' + i / 26 % 26) + i, null, 0, 0, false);
        }
        var sb = new StringBuilder();
        sb.Append("[Names]\n");
        foreach (RealNamesOrigin o in RealNamesBook.Origins)
        {
            sb.Append(o.Raw).Append(" = ").Append("Shown ").Append(o.Order).Append('\n');
        }
        RealNamesResult r = RnParse(sb.ToString());
        RealNamesBook.Enable(true);
        RealNamesBook.Apply(r);
        var texts = new string[1000];
        for (int i = 0; i < texts.Length; i++)
        {
            texts[i] = "Open orders for " + i + " shares, day " + i % 30 + ": nothing to say about the market today, " + (i % 7) + " alerts";
        }
        long allocated = RnTell(texts, 1);   // the first pass warms the code up
        allocated = RnTell(texts, 20);
        Check(allocated == 0, "real names: telling 20,000 texts that hold no company's name allocates nothing (" + allocated + " bytes)");
        var watch = Stopwatch.StartNew();
        string[] hit = new string[200];
        for (int i = 0; i < hit.Length; i++)
        {
            hit[i] = "Order of " + i + " shares of " + RealNamesBook.Origins[i % RealNamesBook.Origins.Count].Raw + " at the open";
        }
        RnTell(hit, 50);
        watch.Stop();
        RnTell(hit, 1);
        long scrolled = RnTell(hit, 20);
        Check(scrolled == 0, "real names: a table of 200 lines that hold a name, bound again and again as it is scrolled, allocates nothing (" + scrolled + " bytes)");
        var many = new string[RealNamesBook.ToldCache * 2];
        for (int i = 0; i < many.Length; i++)
        {
            many[i] = "Row " + i + " of " + RealNamesBook.Origins[i % RealNamesBook.Origins.Count].Raw;
        }
        bool right = true;
        for (int round = 0; round < 3; round++)
        {
            for (int i = 0; i < many.Length; i++)
            {
                right &= RealNamesBook.Text(many[i]) == "Row " + i + " of Shown " + RealNamesBook.Origins[i % RealNamesBook.Origins.Count].Order;
            }
        }
        Check(right, "real names: more lines than the cache holds are told right on every round, kept or not");
        Check(r.Taken == RealNamesBook.Origins.Count && watch.ElapsedMilliseconds < 400, "real names: 10,000 texts that hold a name among 414 are told in " + watch.ElapsedMilliseconds + " ms");
        Check(RealNamesBook.Text(hit[3]) == "Order of 3 shares of Shown 3 at the open", "real names: a name among hundreds is told as its own pair (" + RealNamesBook.Text(hit[3]) + ")");
        RealNamesResult other = RnParse(sb.ToString().Replace(" = Shown ", " = Other "));
        RealNamesBook.Apply(other);
        string cleared = RealNamesBook.Text(hit[3]);
        Check(cleared == "Order of 3 shares of Other 3 at the open", "real names: a told line kept in the cache is let go when the names change (" + cleared + ")");
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization | MethodImplOptions.NoInlining)]
    private static long RnTell(string[] texts, int rounds)
    {
        long was = GC.GetAllocatedBytesForCurrentThread();
        int same = 0;
        for (int r = 0; r < rounds; r++)
        {
            for (int i = 0; i < texts.Length; i++)
            {
                if (ReferenceEquals(RealNamesBook.Text(texts[i]), texts[i]))
                {
                    same++;
                }
            }
        }
        return same >= 0 ? GC.GetAllocatedBytesForCurrentThread() - was : 0;
    }

    // The real catalogues: every table is registered, the names are told once each, the names file lists them, tech firms are the twelve.
    private static void RnCatalogues()
    {
        RealNamesBook.Reset();
        RealNamesTables.Register(new[] { "Tower One", "Tower Two" }, new[] { "Builder One" });
        IList<RealNamesOrigin> all = RealNamesBook.Origins;
        int tech = 0, listed = 0, holdings = 0;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool once = true, formats = true;
        foreach (RealNamesOrigin o in all)
        {
            once &= seen.Add(o.Raw);
            formats &= o.Raw.IndexOf('=') < 0 && o.Raw.IndexOf('|') < 0 && o.Raw == o.Raw.Trim() && o.Raw.Length <= 60 && (o.Ticker.Length == 0 || RealNamesRules.TickerOf(o.Ticker) == o.Ticker);
            tech += o.Group == RealNamesGroup.Tech ? 1 : 0;
            listed += o.Group == RealNamesGroup.Listed ? 1 : 0;
            holdings += o.Group == RealNamesGroup.Holdings ? 1 : 0;
        }
        Check(once && formats, "real names: every company name of the catalogues is registered once, none holds a sign the file reads as its own, every ticker is as a file's ticker is");
        Check(tech == RealLifeOverhaul.Tech.HiringCatalogue.RivalFirms.Length && tech == 12, "real names: the tech firms of the hiring catalogue are the twelve of [Tech] (" + tech + ")");
        Check(listed + tech + holdings >= MarketCatalogue.All.Length && listed > 100, "real names: every company of the stock market is there, " + listed + " listed beside the tech firms and " + holdings + " holdings");
        var tickers = new Dictionary<string, string>(StringComparer.Ordinal);
        bool unique = true;
        foreach (RealNamesOrigin o in all)
        {
            if (o.Ticker.Length > 0)
            {
                unique &= !tickers.ContainsKey(o.Ticker) || tickers[o.Ticker] == o.Raw;
                tickers[o.Ticker] = o.Raw;
            }
        }
        Check(unique, "real names: every ticker of the catalogues belongs to one company");
        foreach (string need in new[] { "Tower One", "Builder One" })
        {
            Check(RealNamesBook.Knows(need), "real names: the tower and builder names the game side passes in are registered (" + need + ")");
        }
        // No ticker of the mod is a word that a text of the mod holds in capitals: the tickers are told as whole words in any text.
        string[] places = { "Locales\\en.json", "Locales\\pt.json", "Locales\\zh-cn.json" };
        var words = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string place in places)
        {
            string path = DiscPath.GetFullPath(DiscPath.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul", place));
            if (!File.Exists(path))
            {
                continue;
            }
            string text = File.ReadAllText(path);
            foreach (RealNamesOrigin o in all)
            {
                if (o.Ticker.Length > 0 && !words.ContainsKey(o.Ticker) && Regex.IsMatch(text, "(?<![A-Za-z0-9])" + Regex.Escape(o.Ticker) + "(?![A-Za-z0-9])"))
                {
                    words[o.Ticker] = place;
                }
            }
        }
        Check(words.Count == 0, "real names: no ticker of the mod stands as a capital word in a text of the mod, or the names file would change that text (" + string.Join(", ", words.Keys) + ")");
        RealNamesBook.Reset();
    }

    // The same market with the names told and not: the figures, the checksum the machines compare and the save's own text are the same.
    private static void RnMarket()
    {
        RealNamesBook.Reset();
        RealNamesTables.Register(new string[0], new string[0]);
        var text = new StringBuilder("[Tech]\nSample Tech One | STO\nSample Tech Two | STT\n[Listed]\n");
        for (int i = 0; i < 30; i++)
        {
            text.Append("Sample Listed ").Append((char)('A' + i % 26)).Append(i).Append(" | S").Append(i.ToString("00")).Append('\n');
        }
        RealNamesResult map = RnParse(text.ToString());
        MarketEngine plain = NewMarket(4401, 60);
        RunTo(plain, TradingOnOrAfter(40));
        string savedPlain = MarketStore.Write(plain.State);
        long sumPlain = MarketShare.Checksum(plain.State);
        RealNamesBook.Enable(true);
        RealNamesBook.Apply(map);
        MarketEngine told = NewMarket(4401, 60);
        RunTo(told, TradingOnOrAfter(40));
        string savedTold = MarketStore.Write(told.State);
        long sumTold = MarketShare.Checksum(told.State);
        bool figures = told.State.Stocks.Count == plain.State.Stocks.Count;
        for (int i = 0; figures && i < plain.State.Stocks.Count; i++)
        {
            Stock a = plain.State.Stocks[i], b = told.State.Stocks[i];
            figures &= a.Id == b.Id && a.Last == b.Last && a.Shares == b.Shares && a.Sector == b.Sector && a.Def.RevenueM == b.Def.RevenueM && a.Def.PriceCents == b.Def.PriceCents && a.Name == b.Name && a.Ticker == b.Ticker;
        }
        Check(map.Taken > 20 && figures, "real names: with names told, every company's price, shares, sector and revenue are the same as without, and the model still writes its own name (" + map.Taken + " names)");
        Check(sumPlain == sumTold && sumPlain != 0L, "real names: a market day's checksum, which machines compare, is the same with and without names");
        Check(savedPlain == savedTold && savedPlain.Length > 1000, "real names: the market's save is the very same text with and without names (" + savedTold.Length + " characters)");
        Check(!savedTold.Contains("Sample Tech One") && !savedTold.Contains("Sample Listed"), "real names: no name from the file is in the market's save");
        Stock first = told.State.Stocks[0];
        Check(StocksMath.Matches(first, RealNamesBook.Shown(first.Name)) && StocksMath.Matches(first, first.Name) && StocksMath.Matches(first, RealNamesBook.ShownTicker(first.Ticker)),
            "real names: the stocks' search finds a company by the name or ticker on the screen and by the original");
        RealNamesBook.Reset();
    }

    // The special buildings' book keeps the mod's own name and gives the player's.
    private static void RnBuildings()
    {
        RnFixture();
        var book = new SpecialNameBook();
        bool set = book.Set("tower_0", "Test Street", 5, SpecialKind.Other, "Nettle Tower", "type", null, true, new[] { "Alder Software", "Birch Systems" });
        RealNamesResult r = RnParse(RnJoin("\n", "[Names]", "Nettle Tower = The Tall Tower", "Alder Software = Tech One"));
        RealNamesBook.Apply(r);
        string plain = book.NameAt("Test Street", 5, false, null);
        RealNamesBook.Enable(true);
        string told = book.NameAt("Test Street", 5, false, null);
        Check(set && plain == "Nettle Tower" && told == "The Tall Tower", "real names: the book gives a tower's name as the player's file does, and its own while the names are off (" + plain + ", " + told + ")");
        Check(book.Of("tower_0").NameKey == "Nettle Tower" && book.Of("tower_0").Tenants[0] == "Alder Software", "real names: the book's entry keeps the mod's name and its tenants as they were");
        Check(book.NameAt("Test Street", 5, true, null) == null, "real names: the player's own building is given no name");
        RealNamesBook.Reset();
    }

    // Every file that holds a company-name literal is either read into the book or known not to be a table of the mod's companies.
    private static void RnAudit()
    {
        string root = DiscPath.GetFullPath(DiscPath.Combine(AppContext.BaseDirectory, RnPath));
        if (!Directory.Exists(root))
        {
            Check(false, "real names: the mod's scripts are found for the audit");
            return;
        }
        var registered = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Markets\\MarketCatalogue.cs", "Tech\\Hiring\\HiringCatalogue.cs", "Tech\\Firms\\FirmsCatalogue.cs", "Economy\\Services\\ServicesCatalogue.cs", "Economy\\Ventures\\VenturesCatalogue.cs",
            "Tech\\Venture\\VentureCatalogue.cs", "Tech\\Studio\\StudioCatalogue.cs", "Economy\\Dealer\\DealerCatalogue.cs", "Networking\\NetworkCatalogue.cs", "Markets\\MarketBots.cs",
            "Rivals\\RivalCatalogue.cs", "Uptown\\SpecialsRules.cs", "Uptown\\BigPlacesRules.cs", "Markets\\Extras\\ExtrasCatalogue.cs", "Markets\\Extras\\RivalMarket.cs"
        };
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Ui\\Ventures\\GivePages.cs", "Ui\\Ventures\\SupplyPages.cs", "Ui\\Estate\\CarSupplyPages.cs", "Ui\\UiPartsGalleryScreen.cs", "Ui\\UiGalleryScreen.cs",
            "Ui\\HudScreens\\UiDirector.HudScreensTests.cs", "Social\\Flare\\FlareTextsMap.cs", "Economy\\Ventures\\PitchMeeting.cs", "Law\\StationDesk.cs", "Careers\\CareersDirector.Degrees.cs",
            "Core\\OtherMods.cs", "Core\\EmpireMotors.cs", "Ui\\RivalsViews.cs"
        };   // sample names of a gallery's page, a charity's or another mod's: not a table of the mod's own companies, or read through a table above
        var suffixes = new Regex("\"[A-Z][A-Za-z&' ]+ (Ltd|Co|Group|Partners|Holdings|Capital|Bank|Motors|Trading|Builders|Construction|Contractors|Developments|Homes|Properties|Estates|Software|Systems|Media|Foods|Stores|Supplies|Logistics|Freight|Cleaning|Services|Insurance|Assurance|Savings|Trust|Fund|Ventures|Studios|Games|Interactive|Imports|Wholesale|Law|Legal|Recruitment|Staffing)\"");
        var strangers = new List<string>();
        foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string relative = file.Substring(root.Length).TrimStart('\\', '/').Replace('/', '\\');
            if (registered.Contains(relative) || known.Contains(relative) || (relative.StartsWith("Wiring\\RealNames", StringComparison.Ordinal) || relative.StartsWith("Wiring\\Wiring.RealNames", StringComparison.Ordinal)))
            {
                continue;
            }
            if (suffixes.IsMatch(File.ReadAllText(file)))
            {
                strangers.Add(relative);
            }
        }
        Check(strangers.Count == 0, "real names: no other file holds a company's name written out: a table of the mod's companies must be read in Wiring/RealNamesTables.cs, a sample name listed in RnAudit (" + string.Join(", ", strangers) + ")");
        string tables = ModSource(@"Wiring\RealNamesTables.cs");
        foreach (string need in new[] { "MarketCatalogue.All", "HiringCatalogue.RivalFirms", "FirmsCatalogue.Clients", "ServicesCatalogue.RivalFirms", "VenturesCatalogue.FirmNames", "VentureCatalogue.Firms", "MarketBots.All",
                                        "StudioCatalogue.RivalNames", "DealerCatalogue.RivalNames", "NetworkCatalogue.OrgsOf", "RivalCatalogue.Tycoons", "SpecialsRules.All", "BigPlacesRules.All", "ExtrasCatalogue.FundName" })
        {
            Check(tables.Contains(need), "real names: " + need + " is read into the book");
        }
        string links = ModSource(@"Wiring\Wiring.RealNamesLinks.cs");
        Check(links.Contains("Headquarters.TowerNames") && links.Contains("BuildCatalogue.RivalKeys"), "real names: the tech towers' and the builders' names are read where the game side holds them");
        Check(links.Contains("InternetCatalogue.Providers[i].NameKey") && links.Contains("LineProviderCatalogue.NameKey") && links.Contains("BroadbandCatalogue.SoldNameKey") && links.Contains("RealNamesGroup.Broadband"),
            "real names: the internet providers' names (the city's four, the three line carriers, the buyer of a sold network) are read into the Broadband group, so the file can change them");
    }

    // Nothing saved or sent, nothing per frame, one place for the disc, the option off reads nothing, the names told where they are shown.
    private static void RnSources()
    {
        string root = DiscPath.GetFullPath(DiscPath.Combine(AppContext.BaseDirectory, RnPath));
        string rules = ModSource(@"Core\RealNamesRules.cs");
        string game = ModSource(@"Core\RealNamesGame.cs");
        string settings = ModSource(@"Core\Settings.cs");
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string tree = ModSource(@"Meta\OptionsTree.cs");
        string list = ModSource(@"Meta\FeatureList.Life.cs");
        string captions = ModSource(@"Meta\OptionsLayout.Captions.cs");
        string cities = ModSource(@"Meta\FeatureCities.cs");
        string wiring = ModSource(@"Wiring\Wiring.cs");
        Check(!rules.Contains("UnityEngine") && !rules.Contains("Random") && !rules.Contains("DateTime") && !rules.Contains("persistentDataPath"), "real names: the rules have no game types, no random and no clock: the same file gives the same names on every machine");
        bool nothing = true;
        foreach (string piece in new[] { rules, game })
        {
            nothing &= !piece.Contains("modData") && !piece.Contains("SaveGameManager") && !piece.Contains("UnityWebRequest") && !piece.Contains("GoingPublic") && !piece.Contains("SharedCity") && !piece.Contains("Harmony");
        }
        Check(nothing, "real names: nothing of the names is saved, sent or patched, so Going Public players neither receive nor lose anything");
        Check(!rules.Contains("void Update") && !game.Contains("void Update") && !rules.Contains("LateUpdate") && !game.Contains("LateUpdate") && !game.Contains("FindObject") && !game.Contains("FileSystemWatcher") && !game.Contains("InvokeRepeating"),
            "real names: no Update, no search of the scene, no watcher on the file: it is read at a load, on the option and on a button");
        Check(game.Contains("Application.persistentDataPath, \"RealLifeOverhaul\", \"RealNames\"") && Times(game, "Application.persistentDataPath") == 1, "real names: the folder is RealLifeOverhaul/RealNames in the game's data folder, named once");
        string load = MemberText(game, "internal static void Load(bool say)");
        int off = load.IndexOf("if (!Settings.RealNames)", StringComparison.Ordinal);
        Check(off >= 0 && off < load.IndexOf("ReadAll(", StringComparison.Ordinal) && load.IndexOf("return;", off, StringComparison.Ordinal) < load.IndexOf("ReadAll(", StringComparison.Ordinal),
            "real names: with the option off the file is not read and the disc is not touched");
        string made = MemberText(game, "private static bool Made(string folder)");
        Check(made.Contains("if (!File.Exists(path))") && made.IndexOf("File.WriteAllText", StringComparison.Ordinal) > made.IndexOf("if (!File.Exists(path))", StringComparison.Ordinal) && Times(game, "File.WriteAllText") == 1,
            "real names: the button makes the file only where there is none: a file the player wrote is never overwritten");
        Check(game.Contains("MostBytes + 4") && game.Contains("stream.Read("), "real names: the file is read to its cap and no further");
        Check(game.Contains("GigMusicGame.Explore(folder, FilePath)") && game.Contains("Application.OpenURL(Meta.BugReportRules.FileUrl(folder))"), "real names: the folder opens as the gig music folder does");
        Check(Times(game, "Notifications.Show(") == 1 && game.Contains("NotificationType.Info, \"reallife_real_names_empty\"") && game.Contains("_emptySaid"), "real names: a missing file is said once a session, through the game's notifications");
        string say = MemberText(game, "private static bool Say(");
        Func<string, bool> holdsBack = t => t.Contains("Notifications.onShow == null || Notifications.onShow == _onNotice") && t.IndexOf("return false;", StringComparison.Ordinal) < t.IndexOf("Notifications.Show(", StringComparison.Ordinal);
        Check(holdsBack(say) && !holdsBack(say.Replace(" || Notifications.onShow == _onNotice", string.Empty)),
            "real names: in the main menu, where only this feature's own handler is on the game's notice event, nothing is said and the missing file's hint is kept for the city (and the check fails on a Say that counts the own handler)");
        Check(settings.Contains("public const string RealNamesId = \"real_names\";") && settings.Contains("public static bool RealNames = false;") && settings.Contains("RealNames = Bool(modId, RealNamesId, RealNames);"),
            "real names: the option is real_names, off until the player has a file, and is read with the others");
        Check(mod.Contains("AddToggle(Settings.RealNamesId, \"reallife_real_names_enabled\"") && mod.Contains("RealNamesGame.OptionChanged(v)") && mod.Contains("AddButton(\"reallife_real_names_file\", RealNamesGame.OpenFolder)")
              && mod.Contains("AddButton(\"reallife_real_names_open\", RealNamesGame.OpenFile)") && mod.Contains("AddButton(\"reallife_real_names_reload\", RealNamesGame.Reload)"), "real names: the switch and the three buttons are on the page and wired");
        Check(tree.Contains("S(\"realnames\").For(\"real_names\").Main(\"real_names\").Buttons(\"reallife_real_names_file\", \"reallife_real_names_open\", \"reallife_real_names_reload\")"), "real names: the options page has its own section with the switch and the three buttons");
        Check(captions.Contains("\"reallife_real_names_file\", CaptionOpen") && captions.Contains("\"reallife_real_names_open\", CaptionOpen") && captions.Contains("\"reallife_real_names_reload\""), "real names: the buttons have their caption on the options page");
        Check(list.Contains("Features.Add(\"real_names\"") && list.Contains(".Owns(Settings.RealNamesId)") && list.Contains("RealNamesGame.TestSwap") && cities.Contains("new Line(\"real_names\", CityScope.AnyCity"),
            "real names: the feature is registered with its option, its test and its line for the cities");
        Check(wiring.Contains("RealNamesLinks.Connect") && wiring.Contains("RealNamesLinks.Disconnect"), "real names: the names are made known and the file read at each load, and let go at each unload");
        // The told text, where it is told: the interface's text funnels, the notices, the buildings' book. Never a store, a codec, a share or the network.
        string[] tellers =
        {
            @"Core\GameUi\InfoBox.Parts.cs", @"Core\GameUi\UiClone.cs", @"Core\GameUi\DataTable.cs", @"Ui\UiView.Slots.cs", @"Outlook\OutlookKit.cs", @"Planner\PlannerTable.cs", @"Planner\PlannerWeek.cs",
            @"Core\RealLifeOverhaulMod.cs", @"Tech\Sites\SiteProps.cs", @"Core\SpecialNameBook.cs", @"Core\SpecialBuildings.cs", @"Markets\StocksMath.cs", @"Core\RealNamesRules.cs", @"Core\RealNamesGame.cs",
            @"Wiring\RealNamesTables.cs", @"Wiring\Wiring.RealNamesLinks.cs", @"Meta\FeatureList.Life.cs", @"Core\GameUi\NoticeLook.cs",
            @"Core\GameConfirm.cs", @"Careers\DeskGame.cs", @"Core\GameUi\WorldPanel.cs", @"Social\Flare\FlareKit.cs", @"Social\Flare\FlareApp.Shown.cs", @"Core\MapPlaces.cs", @"Core\MapPlaces.Names.cs"
        };
        var allowed = new HashSet<string>(tellers, StringComparer.OrdinalIgnoreCase);
        var strays = new List<string>();
        foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string relative = file.Substring(root.Length).TrimStart('\\', '/').Replace('/', '\\');
            string code = File.ReadAllText(file);
            if ((code.Contains("RealNamesBook") || code.Contains("RealNamesRules") || code.Contains("RealNamesGame")) && !allowed.Contains(relative))
            {
                strays.Add(relative);
            }
            string name = DiscPath.GetFileName(file);
            bool store = name.EndsWith("Store.cs", StringComparison.Ordinal) || name.Contains("Store.") || name.Contains("Codec") || name.Contains("Share") || name.Contains("Wire.") || name == "SaveHook.cs" || name.StartsWith("SharedCity", StringComparison.Ordinal)
                         || name.StartsWith("GoingPublic", StringComparison.Ordinal) || name.Contains("Tape");
            if (store && (code.Contains("RealNamesBook") || code.Contains("RealNamesGame")))
            {
                strays.Add(relative + " (a store, codec, share or network file)");
            }
        }
        Check(strays.Count == 0, "real names: the names are told only where a text is built for the screen: " + (strays.Count == 0 ? "no stray file" : string.Join(", ", strays)));
        string network = ModSource(@"Networking\NetworkDirector.cs");
        string orgName = MemberText(network, "private static string OrgName(NetContact c)");
        Check(!network.Contains("RealNamesBook") && orgName.Contains(": c.Org;"), "real names: a contact's organisation goes into a phone thread and a text as the mod writes it, as the game keeps those words in its save");
        string notice = MemberText(game, "private static void Noticed(NotificationType type, string key, Dictionary<string, string> data, float seconds, string duplicate, Action onClick, bool sound, bool track)");
        Check(notice.Contains("key.StartsWith(\"reallife_\"") && notice.Contains("RealNamesBook.Text(was)") && game.Contains("EventHold.First(ref Notifications.onShow, _onNotice, ref _noticeSeen)") && game.Contains("Guard.Wrap<NotificationType"),
            "real names: the mod's notices are told through a handler put first on the game's event, kept from the loop over the words it changes");
        Check(ModSource(@"Core\SpecialNameBook.cs").Contains("return RealNamesBook.Shown(entry.Name);") && ModSource(@"Core\SpecialBuildings.cs").Contains("RealNamesBook.Stamp"),
            "real names: the book's name is told on its way out and the book's stamp moves with the names");
        // The mod's own question boxes (the game's HudConfirm through GameConfirm), the old Flare's one text setter, the city map's plates and destination.
        string confirm = ModSource(@"Core\GameConfirm.cs");
        string showData = MemberText(confirm, "public static bool TryShow(LanguageChangeEventDataHolder headerData");
        string showKeys = MemberText(confirm, "public static bool TryShow(string headerKey");
        string toldBox = MemberText(confirm, "internal static string Told(string text)");
        Check(toldBox.Contains("!RealNamesBook.Active") && toldBox.Contains("RealNamesBook.Text(text)") && showData.Contains("Told(") && showKeys.Contains("Told(") && showData.Contains("toldHeader") && showKeys.Contains("toldHeader"),
            "real names: the mod's question boxes tell their heading and body, from keys and from data, on both interfaces, and the option off leaves them to the game");
        string flareKit = ModSource(@"Social\Flare\FlareKit.cs");
        Check(MemberText(flareKit, "public static void Set(TMP_Text t, string text)").Contains("RealNamesBook.Text(") && MemberText(flareKit, "public static float Height(TMP_Text t, string text, float width)").Contains("RealNamesBook.Text(")
              && ModSource(@"Social\Flare\FlareApp.Shown.cs").Contains("RealNamesBook.Text(p.Name"), "real names: the old interface's Flare tells its texts where it sets and measures them, and a company author's name with its handle");
        string places = ModSource(@"Core\MapPlaces.Names.cs");
        Check(places.Contains("marker.SetText(RealNamesBook.Text(place.Name") && places.Contains("RealNamesBook.Text(place.Name ?? string.Empty),") && places.Contains("_toldStamp != RealNamesBook.Stamp") && places.Contains("place.Labelled = false;")
              && ModSource(@"Core\MapPlaces.cs").Contains("RealNamesBook.Text(place.Name ?? string.Empty)"), "real names: the city map's markers, plates and destination tell the place's name, and are written again when the names change");
        Check(notice.Contains("key == RefusedKey") && game.Contains("RefusedKey = \"reallife_real_names_refused\"") && game.Contains("Say(NotificationType.Warning, RefusedKey,"), "real names: the notice that quotes a refused line is left as the player wrote it");
        string infobox = ModSource(@"Core\GameUi\InfoBox.Parts.cs");
        Check(Times(infobox, "RealNamesBook.Text(") == 7 && ModSource(@"Core\GameUi\UiClone.cs").Contains("RealNamesBook.Text(words ?? string.Empty)") && ModSource(@"Ui\UiView.Slots.cs").Contains("RealNamesBook.Text(text ?? string.Empty)"),
            "real names: the old interface's boxes, rows and clones and the kit's texts are told on their way to the screen");
    }

    // The texts: every key, the limits, and the Guide's page.
    private static void RnWords()
    {
        Dictionary<string, string>[] langs = LanguageWords(out string[] codes);
        if (langs.Length == 0 || langs[0] == null)
        {
            Check(false, "real names: the English texts are read");
            return;
        }
        Dictionary<string, string> en = langs[0];
        var keys = new List<string>
        {
            "reallife_real_names_enabled", "reallife_opt_tip_real_names", "reallife_real_names_file", "reallife_real_names_open", "reallife_real_names_path", "reallife_real_names_files", "reallife_real_names_json_bad", "reallife_real_names_reload", "reallife_opt_sec_realnames", "reallife_meta_title_real_names",
            "reallife_real_names_read", "reallife_real_names_refused", "reallife_real_names_big", "reallife_real_names_empty", "reallife_real_names_no_folder", "reallife_real_names_off",
            "reallife_real_names_test_say", "reallife_real_names_test_on", "reallife_real_names_test_off", "reallife_real_names_readme", "reallife_real_names_head_tech",
            "reallife_real_names_head_listed", "reallife_real_names_head_names", "reallife_guide_real_names_about", "reallife_guide_real_names"
        };
        foreach (string why in new[] { "empty", "long", "markup", "taken", "ticker", "ticker_taken", "holds", "unknown", "extra" })
        {
            keys.Add("reallife_real_names_why_" + why);
        }
        for (int g = 0; g < (int)RealNamesGroup.Count; g++)
        {
            keys.Add("reallife_real_names_group_" + g);
        }
        Check(Times(ModSource(@"Core\RealNamesGame.cs"), "\"reallife_real_names_group_") == (int)RealNamesGroup.Count, "real names: each group of the file has its head text, whole in the code");
        string missing = string.Empty;
        foreach (string key in keys)
        {
            if (!en.ContainsKey(key))
            {
                missing += " " + key;
            }
        }
        Check(missing.Length == 0, "real names: every text is in English:" + missing);
        bool notices = true, plain = true;
        foreach (string key in keys)
        {
            if (en.TryGetValue(key, out string text))
            {
                plain &= !text.Contains("!") && !text.Contains("\u2014") && !text.Contains("\u2013") && !text.Contains(";") && !text.Contains(" - ");
            }
        }
        foreach (string key in new[] { "reallife_real_names_read", "reallife_real_names_refused", "reallife_real_names_big", "reallife_real_names_empty", "reallife_real_names_no_folder", "reallife_real_names_off",
                                       "reallife_real_names_test_on", "reallife_real_names_test_off" })
        {
            notices &= en.TryGetValue(key, out string text) && text.Length <= 240;
        }
        Check(notices, "real names: each notice is at most 240 characters");
        Check(plain, "real names: no exclamation mark, dash or semicolon in any of its texts");
        Check(en.TryGetValue("reallife_opt_tip_real_names", out string tip) && tip.Length <= 190 && tip.Split(' ').Length <= 32, "real names: the option's tip is at most 32 words and 190 characters");
        Check(en.TryGetValue("reallife_real_names_enabled", out string label) && label.Split(' ').Length <= 9 && label.Length <= 60, "real names: the option's label is at most nine words");
        Check(en.TryGetValue("reallife_real_names_read", out string read) && read.Contains("{taken}") && read.Contains("{left}"), "real names: the notice for a reading says how many names were taken and how many lines left out");
        Check(en.TryGetValue("reallife_real_names_refused", out string refused) && refused.Contains("{line}") && refused.Contains("{why}") && refused.Contains("{text}"), "real names: the notice for a line left out names the line, the reason and its words");
        Check(en.TryGetValue("reallife_real_names_readme", out string readme) && readme.Contains("{name}") && readme.Contains("{ticker}") && readme.Contains("{kb}") && readme.Contains("{lines}")
              && readme.Contains("[Tech]") && readme.Contains("[Listed]") && readme.Contains("[Names]") && readme.Contains("The mod ships no real company name"), "real names: the note at the top of the file says the three parts, the limits and that the mod ships no real name");
        Check(en.TryGetValue("reallife_guide_real_names", out string guide) && guide.Contains("<b>Real company names</b>") && guide.Contains("<b>Your company names file</b>") && guide.Contains("<b>Read the names file again</b>")
              && guide.Contains("<b>Try sample company names</b>") && guide.Contains("{real_names_file_kb}") && guide.Contains("{real_names_lines}") && guide.Contains("Saves, prices and results") && guide.Contains("In a game with others"),
            "real names: the Guide's page says how to start, the file, what stays as it is and the test");
        bool placeholders = true;
        for (int l = 1; l < langs.Length; l++)
        {
            if (langs[l] == null)
            {
                continue;
            }
            foreach (string key in keys)
            {
                if (langs[l].TryGetValue(key, out string other) && en.TryGetValue(key, out string english))
                {
                    placeholders &= Names.Matches(other).Count == Names.Matches(english).Count;
                }
            }
        }
        Check(placeholders, "real names: a language that has the feature's texts keeps their names in curly brackets"); 
    }

    // Where to find a list of words that must not be in the mod: kept outside the repository, so the list itself is not shipped.
    private static string RnBannedPath()
    {
        string[] candidates =
        {
            Environment.GetEnvironmentVariable("RLO_BANNED_NAMES") ?? string.Empty,
            @"D:\BigAmbitionsMod\not-in-repo\real-names-banned.txt"
        };
        foreach (string c in candidates)
        {
            if (c.Length > 0 && File.Exists(c))
            {
                return c;
            }
        }
        return null;
    }

    // The mod ships no real company name. When the list of words kept outside the repository is there, none of them is in a name the mod registers (every table of its
    // companies), in the feature's own files and docs, or in any text of the feature in any language. (Other words of the repository, such as a technology's or a
    // card's maker named in a comment or an option's provider, are not company names the mod tells.)
    private static void RnBanned()
    {
        string list = RnBannedPath();
        if (list == null)
        {
            Check(true, "real names: no list of banned names is kept on this machine, so the names are not read against one (they are when it is there)");
            return;
        }
        var words = new List<Regex>();
        foreach (string raw in File.ReadAllLines(list))
        {
            string w = raw.Trim();
            if (w.Length > 0 && w[0] != '#')
            {
                words.Add(new Regex("(?<![A-Za-z0-9])" + Regex.Escape(w) + "(?![A-Za-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));
            }
        }
        var hits = new List<string>();
        RealNamesBook.Reset();
        RealNamesTables.Register(new[] { "Tower One" }, new[] { "Builder One" });
        foreach (RealNamesOrigin o in RealNamesBook.Origins)
        {
            for (int i = 0; i < words.Count; i++)
            {
                if (words[i].IsMatch(o.Raw) || (o.Ticker.Length > 0 && words[i].IsMatch(o.Ticker)))
                {
                    hits.Add("the name " + o.Raw);
                }
            }
        }
        RealNamesBook.Reset();
        string repo = DiscPath.GetFullPath(DiscPath.Combine(AppContext.BaseDirectory, @"..\..\..\..\.."));
        foreach (string rel in new[] { @"Assets\Mods\RealLifeOverhaul\Scripts\Core\RealNamesRules.cs", @"Assets\Mods\RealLifeOverhaul\Scripts\Core\RealNamesGame.cs",
                                       @"Assets\Mods\RealLifeOverhaul\Scripts\Wiring\RealNamesTables.cs", @"Assets\Mods\RealLifeOverhaul\Scripts\Wiring\Wiring.RealNamesLinks.cs",
                                       @"RealLifeOverhaul.Build\EconomyCheck\RealNamesChecks.cs", @"docs\features\real-names.md" })
        {
            string path = DiscPath.Combine(repo, rel);
            string text = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
            Check(text.Length > 0, "real names: " + rel + " is read for the list of banned names");
            for (int i = 0; i < words.Count; i++)
            {
                if (words[i].IsMatch(text))
                {
                    hits.Add(rel + " (" + words[i] + ")");
                }
            }
        }
        Dictionary<string, string>[] langs = LanguageWords(out string[] codes);
        for (int l = 0; l < langs.Length; l++)
        {
            if (langs[l] == null)
            {
                continue;
            }
            foreach (KeyValuePair<string, string> p in langs[l])
            {
                if (p.Key.Contains("real_names"))
                {
                    for (int i = 0; i < words.Count; i++)
                    {
                        if (words[i].IsMatch(p.Value))
                        {
                            hits.Add(codes[l] + " " + p.Key + " (" + words[i] + ")");
                        }
                    }
                }
            }
        }
        Check(hits.Count == 0, "real names: none of the list kept outside the repository is in a name the mod registers, in the feature's files and docs, or in its texts (" + string.Join("; ", hits) + ")");
    }
}
