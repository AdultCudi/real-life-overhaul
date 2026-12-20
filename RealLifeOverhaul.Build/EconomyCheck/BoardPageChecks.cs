using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Economy.Holding;
using RealLifeOverhaul.Tech;
using RealLifeOverhaul.Ui;

// Checks for what the boards' talks say and show (run with --board-merger): the Boards tab of the Group app in the RLO interface drops nothing for want of room in any state, screen
// shape or language and leaves no name unfilled; what an owner says and what the player can do about it, by the want, the side the exchange serves and who votes; a refusal names a
// want only when one weighs against the terms; a body's share of each firm; the log's lines; and the sources that carry them.
internal static partial class Program
{
    private static readonly string[] BoardPageStates = { "boards_none", "boards_pairs", "boards_talks", "boards_lost", "boards_notice", "boards_house", "boards_vote" };

    private static void BoardPageAll()
    {
        BoardPageLaid();
        BoardSayChecks();
        BoardShareChecks();
        BoardLogChecks();
        BoardNoticeChecks();
        BoardPageSources();
    }

    // The first thing of a column's blocks that the laid scene does not hold, or null: a section's or a row's label, a note's text, a button's label, a list's first row.
    private static string BoardPageDropped(UiScene s, VentBlock[] blocks)
    {
        foreach (VentBlock b in blocks)
        {
            switch (b.Kind)
            {
                case VentBlockKind.Section:
                case VentBlockKind.Row:
                case VentBlockKind.Note:
                    if (!string.IsNullOrEmpty(b.Text) && !SceneHasText(s, b.Text))
                    {
                        return b.Kind + " \"" + (b.Text.Length > 48 ? b.Text.Substring(0, 48) : b.Text) + "\"";
                    }
                    break;
                case VentBlockKind.Actions:
                    foreach (UiActionModel a in b.Actions)
                    {
                        if (!SceneHasText(s, a.Label))
                        {
                            return "button \"" + a.Label + "\"";
                        }
                    }
                    break;
                case VentBlockKind.Items:
                    if (b.Items.Length > 0 && !SceneHasText(s, b.Items[0].Title))
                    {
                        return "list \"" + b.Items[0].Title + "\"";
                    }
                    break;
            }
        }
        return null;
    }

    private static string BoardPageBraces(UiScene s)
    {
        for (int i = 0; i < s.ItemCount; i++)
        {
            string text = s.Items[i].Text;
            if (text != null && (text.IndexOf('{') >= 0 || text.IndexOf('}') >= 0 || text.StartsWith("reallife_", StringComparison.Ordinal)))
            {
                return text.Length > 60 ? text.Substring(0, 60) : text;
            }
        }
        return null;
    }

    private static void BoardPageLaid()
    {
        var s = new UiScene();
        int laid = 0;
        string dropped = null, braces = null;
        foreach (string lang in ModLanguages.All)
        {
            UiWords t = UiWords(lang);
            foreach (float aspect in UiAspects)
            {
                UiFrame frame = UiFrame.FullMenu(aspect, "Group");
                foreach (string state in BoardPageStates)
                {
                    VentModel m = UiSamples.Holding(t, state);
                    VentFace.Lay(s, m, frame, true, UiDefaultKeys.Keyboard);
                    laid++;
                    string where = " (" + state + " in " + lang + " at " + aspect.ToString("0.00") + ")";
                    string gone = BoardPageDropped(s, m.Left) ?? BoardPageDropped(s, m.Right);
                    dropped = dropped ?? (gone != null ? gone + where : null);
                    string open = BoardPageBraces(s);
                    braces = braces ?? (open != null ? open + where : null);
                }
            }
        }
        Check(dropped == null, "board page: every heading, row, note and button of the Boards tab is drawn in every state, screen shape and language, none left out for want of room ("
            + (dropped ?? laid + " pages laid") + ")");
        Check(braces == null, "board page: no drawn text of the Boards tab holds a name nothing filled or a key (" + (braces ?? "none") + ")");

        // made to fail once: a column with more rows than its room holds does lose some, and the scan finds the first
        VentModel full = UiSamples.Holding(UiWords("en"), "boards_talks");
        var rows = new List<VentBlock>(full.Left);
        for (int i = 0; i < 60; i++)
        {
            rows.Insert(1, VentBlock.Row("A row too many " + i, "1"));
        }
        full.Left = rows.ToArray();
        VentFace.Lay(s, full, UiFrame.FullMenu(16f / 9f, "Group"), true, UiDefaultKeys.Keyboard);
        Check(BoardPageDropped(s, full.Left) != null, "board page: the scan finds a row that a column too full leaves out (made to fail once)");

        // the talks' page shows every term, the lapse and every way on: the rows and the buttons by their English words
        UiWords en = UiWords("en");
        VentModel talks = UiSamples.Holding(en, "boards_talks");
        VentFace.Lay(s, talks, UiFrame.FullMenu(16f / 9f, "Group"), true, UiDefaultKeys.Keyboard);
        string[] rowKeys =
        {
            "reallife_board_row_runs", "reallife_board_row_joins", "reallife_board_row_worth", "reallife_board_row_exchange", "reallife_board_row_cash", "reallife_board_row_seat",
            "reallife_board_row_staff", "reallife_board_row_lines", "reallife_board_row_opinion", "reallife_board_row_you", "reallife_board_row_lapse", "reallife_board_row_state",
            "reallife_board_row_chance"
        };
        string lacking = rowKeys.FirstOrDefault(k => !SceneHasText(s, en(k, k)));
        Check(lacking == null, "board page: with talks open the page shows who runs it and who joins, the worths, the exchange, the cash part, the seat, the staff, the product lines, the opinion, "
            + "the player's share, when the talks lapse, where they stand and the chance (" + (lacking ?? "all") + ")");
        string[] buttonKeys =
        {
            "reallife_board_btn_premium", "reallife_board_btn_cash", "reallife_board_btn_seat", "reallife_board_btn_swap", "reallife_board_btn_staff", "reallife_board_btn_lines",
            "reallife_board_btn_opinion", "reallife_board_btn_walk"
        };
        lacking = buttonKeys.FirstOrDefault(k => !SceneHasText(s, en(k, k)));
        Check(lacking == null, "board page: ...and a button for every term, the fairness opinion and walking away (" + (lacking ?? "all") + ")");
        VentModel vote = UiSamples.Holding(en, "boards_vote");
        VentFace.Lay(s, vote, UiFrame.FullMenu(16f / 9f, "Group"), true, UiDefaultKeys.Keyboard);
        Check(SceneHasText(s, en("reallife_board_btn_vote", "?")) && SceneHasText(s, en("reallife_board_row_chance_vote", "?")),
            "board page: when the notice has run and no Exchange House holds the meeting, the page has the vote's button and shows the shareholders' chance");
        VentModel house = UiSamples.Holding(en, "boards_house");
        VentFace.Lay(s, house, UiFrame.FullMenu(16f / 9f, "Group"), true, UiDefaultKeys.Keyboard);
        Check(!SceneHasText(s, en("reallife_board_btn_vote", "?")) && s.Items.Take(s.ItemCount).Any(i => i.Text != null && i.Text.Contains("1 Exchange Place")),
            "board page: with an Exchange House in the city the page sends the player there by its address, and has no vote button of its own");
        VentModel lost = UiSamples.Holding(en, "boards_lost");
        VentFace.Lay(s, lost, UiFrame.FullMenu(16f / 9f, "Group"), true, UiDefaultKeys.Keyboard);
        Check(SceneHasText(s, en("reallife_board_control_lost", "?")), "board page: terms that leave the player under half of the joint firm say so on the page");
    }

    // ---------------------------------------------------------------- what an owner says, and what the player can do about it

    private static HoldingWords BoardWords(Dictionary<string, string> en)
    {
        return (key, pairs) =>
        {
            string said = en.TryGetValue(key, out string v) ? v : "?" + key;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                said = said.Replace("{" + pairs[i] + "}", pairs[i + 1]);
            }
            return said;
        };
    }

    private static void BoardSayChecks()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        Check(en != null, "board sayings: en.json is read");
        if (en == null)
        {
            return;
        }
        HoldingWords w = BoardWords(en);
        Func<long, string> money = n => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        // the keys: a want that weighs against the terms, none, and the act by the side the exchange serves
        bool keys = BoardView.SayKey(-1, false) == BoardView.BadNone && BoardView.ActKey(-1, 2) == BoardView.ActNone && BoardView.ActKey(-1, 1) == BoardView.ActNone
                    && BoardView.ActKey(-1, 2, true) == BoardView.ActNonePublic;
        var said = new HashSet<string>(StringComparer.Ordinal);
        for (int want = 0; want < (int)BoardWant.Count; want++)
        {
            foreach (string key in new[] { BoardView.SayKey(want, true), BoardView.SayKey(want, false), BoardView.ActKey(want, 1), BoardView.ActKey(want, 2), BoardView.ActKey(want, 2, true) })
            {
                keys &= en.TryGetValue(key, out string text) && text.Length > 0 && text.IndexOf('{') < 0;
            }
            keys &= BoardView.SayKey(want, true) != BoardView.SayKey(want, false) && said.Add(BoardView.SayKey(want, true)) && said.Add(BoardView.SayKey(want, false));
        }
        Check(keys && en.ContainsKey(BoardView.BadNone) && en.ContainsKey(BoardView.ActNone) && en.ContainsKey(BoardView.ActNonePublic),
            "board sayings: every want has words of its own for met and for not met and an act for either side, and no want at all has its own saying and act, the shareholders' apart");
        Check(BoardView.ActKey((int)BoardWant.Value, 1) != BoardView.ActKey((int)BoardWant.Value, 2) && BoardView.ActKey((int)BoardWant.Control, 1) != BoardView.ActKey((int)BoardWant.Control, 2)
              && BoardView.ActKey((int)BoardWant.Profit, 1) == BoardView.ActKey((int)BoardWant.Profit, 2) && BoardView.ActKey((int)BoardWant.Debt, 1) == BoardView.ActKey((int)BoardWant.Debt, 2),
            "board sayings: for the worth of what they hold and for their say the act goes the other way for owners of the firm that runs the joint company; for profit and debt it is the same act");
        Check(w(BoardView.ActKey((int)BoardWant.Value, 2)).Contains("Sweeten") && w(BoardView.ActKey((int)BoardWant.Value, 1)).Contains("Lower the premium"),
            "board sayings: the joining firm's owners are told to sweeten the exchange, the other firm's to lower the premium (the English words)");

        // an owner's own words: what speaks for the terms, what weighs against, and the act only for a want that is not met
        var o = new BoardOwnerFacts
        {
            Name = "Larchmont Ventures", Kind = BoardRules.KindVc, Who = 3, Pull = 2, Chance = 400, Lean = -20, Want = (int)BoardWant.Growth, Against = (int)BoardWant.Value, ScoreWant = 30,
            ScoreAgainst = -40, Required = true, ValueBefore = 220000, ValueAfter = 205000, ShareBeforeMille = 250, ShareAfterMille = 96
        };
        string both = BoardView.SaysAndAct(o, w, out bool unmet);
        Check(unmet && both.Contains(w(BoardView.SayKey((int)BoardWant.Growth, true))) && both.Contains(w(BoardView.SayKey((int)BoardWant.Value, false)))
              && both.Contains(w(BoardView.ActKey((int)BoardWant.Value, 2))) && both.IndexOf('{') < 0 && !both.Contains("?"),
            "board sayings: an owner with a want met and one not met says both, and the act is for the one not met (" + both + ")");
        o.Pull = 1;
        string run = BoardView.SaysAndAct(o, w, out unmet);
        Check(unmet && run.Contains(w(BoardView.ActValueRun)) && !run.Contains(w(BoardView.ActKey((int)BoardWant.Value, 2))),
            "board sayings: the same owner on the side of the firm that runs the joint company is told the act of that side");
        o.ScoreAgainst = 0;
        string fine = BoardView.SaysAndAct(o, w, out unmet);
        Check(!unmet && fine.IndexOf('{') < 0 && !fine.Contains(w(BoardView.ActValueRun)) && !fine.Contains(w(BoardView.ActNone)),
            "board sayings: an owner nothing weighs against is given no act (" + fine + ")");
        o.Kind = BoardRules.KindPlayer;
        o.ScoreAgainst = -40;
        BoardView.SaysAndAct(o, w, out unmet);
        Check(!unmet, "board sayings: the player's own line is never a want not met");
        o.Kind = BoardRules.KindVc;
        string line = BoardView.OwnerLine(o, w, money);
        Check(line.Contains("Larchmont Ventures") && line.Contains("25") && line.Contains("9.6") && line.Contains("220,000") && line.Contains("205,000") && line.IndexOf('{') < 0,
            "board sayings: an owner's line gives its name, its share before and after and what its lines are worth before and after (" + line + ")");

        // every reason, state and term: said in words with nothing unfilled
        bool clean = true;
        string first = null;
        foreach (BoardWhy why in Enum.GetValues(typeof(BoardWhy)))
        {
            string text = BoardView.WhyWord(why, 17, w);
            bool ok = why == BoardWhy.Ok || (!string.IsNullOrEmpty(text) && text.IndexOf('{') < 0 && !text.StartsWith("?", StringComparison.Ordinal));
            clean &= ok;
            first = first ?? (ok ? null : why.ToString());
        }
        Check(clean, "board sayings: every reason the boards cannot talk is said in words, its days and limits filled (" + (first ?? "all") + ")");
        var blocks = new List<BoardBlock>();
        string open = null;
        foreach (string state in BoardPageStates)
        {
            BoardFacts b = UiSamples.HoldingFactsOf(state).Boards;
            blocks.Clear();
            if (b.Stand)
            {
                BoardView.Terms(b, w, money, blocks);
                BoardView.Next(b, w, day => "day " + day, blocks);
                BoardView.Owners(b, w, money, blocks, true);
            }
            else
            {
                BoardView.About(w, blocks);
                foreach (BoardPairFacts p in b.Pairs)
                {
                    string says = BoardView.PairSays(p, w), name = BoardView.PairName(p, w), stands = BoardView.PairState(p, w);
                    open = open ?? new[] { says, name, stands }.FirstOrDefault(x => string.IsNullOrEmpty(x) || x.IndexOf('{') >= 0 || x.StartsWith("?", StringComparison.Ordinal));
                }
            }
            foreach (BoardBlock k in blocks)
            {
                open = open ?? new[] { k.Label, k.Value }.FirstOrDefault(x => x != null && (x.IndexOf('{') >= 0 || x.StartsWith("?", StringComparison.Ordinal)));
            }
            open = open != null && !open.StartsWith(state, StringComparison.Ordinal) ? state + ": " + open : open;
        }
        Check(open == null, "board sayings: the classic page's lines (the terms, what comes next, every owner with its figures and words, the pairs) leave no name unfilled (" + (open ?? "none") + ")");
    }

    // ---------------------------------------------------------------- a body's share of each firm, and what a refusal names

    private static void BoardShareChecks()
    {
        // a body with lines in both firms: its share of each firm is that firm's lines together, and the larger is the share it speaks with
        var s = new Cap { Place = "S~1" };
        s.Holders.Add(BoardLine(HolderKind.Player, 6000000, preference: false));
        s.Holders.Add(BoardLine(HolderKind.Pool, 1000000, preference: false));
        s.Holders.Add(BoardLine(HolderKind.Vc, 2000000, 2000000, 2, 1, true, null, false));
        s.Holders.Add(BoardLine(HolderKind.Vc, 1000000, 1500000, 2, 2, false, null, false));
        s.VcSeats = 1;
        s.BoardSeats = 2;
        var o = new Cap { Place = "O~1" };
        o.Holders.Add(BoardLine(HolderKind.Player, 5000000, preference: false));
        o.Holders.Add(BoardLine(HolderKind.Pool, 3000000, preference: false));
        o.Holders.Add(BoardLine(HolderKind.Vc, 2000000, 1000000, 5, 1, false, null, false));
        MergeFigures f = CapMerge.Plan(s, o, 10000000, 10000000, default(MergeTerms));
        MergeGroup pool = f.Groups.FirstOrDefault(g => g.Kind == (int)HolderKind.Pool), two = f.Groups.FirstOrDefault(g => g.Kind == (int)HolderKind.Vc && g.Who == 2),
            five = f.Groups.FirstOrDefault(g => g.Kind == (int)HolderKind.Vc && g.Who == 5), me = f.Groups.FirstOrDefault(g => g.Kind == (int)HolderKind.Player);
        Check(f.Ok && pool != null && pool.Sides == 3 && pool.ShareSMille == 100 && pool.ShareOMille == 300 && pool.ShareBeforeMille == 300,
            "board shares: the staff's shares in both firms are counted for each firm, and they speak with the larger (" + (pool != null ? pool.ShareSMille + " and " + pool.ShareOMille : "none") + ")");
        Check(two != null && two.Sides == 1 && two.ShareSMille == 300 && two.ShareOMille == 0 && two.ShareBeforeMille == 300,
            "board shares: a venture firm's two rounds in one firm are one body with the share of both lines together (" + (two != null ? two.ShareSMille.ToString() : "none") + ")");
        Check(five != null && five.Sides == 2 && five.ShareSMille == 0 && five.ShareOMille == 200 && me != null && me.Sides == 3 && me.ShareSMille == 600 && me.ShareOMille == 500,
            "board shares: a body of the joining firm alone has no share of the other, and the player's is counted in each");
        string links = ModSource(@"Wiring\Wiring.HoldingBoardLinks.cs");
        Check(links.Contains("Pull = g.Sides != 3 ? g.Sides : g.ShareOMille > g.ShareSMille ? 2 : 1"),
            "board shares (sources): the exchange serves a body by the firm it holds in, and one that holds in both by the firm it holds the larger share of");
        var r = new Random(52);
        bool sums = true;
        for (int i = 0; i < 2000; i++)
        {
            Cap a = BoardRandomCap(r, "A~" + i, false, r.Next(2) == 0), b = BoardRandomCap(r, "B~" + i, false, r.Next(2) == 0);
            MergeFigures m = CapMerge.Plan(a, b, 1000000 + r.Next(50000000), 1000000 + r.Next(50000000), default(MergeTerms));
            if (!m.Ok)
            {
                continue;
            }
            int sumS = 0, sumO = 0;
            foreach (MergeGroup g in m.Groups)
            {
                sumS += g.ShareSMille;
                sumO += g.ShareOMille;
                sums &= g.ShareBeforeMille == Math.Max(g.ShareSMille, g.ShareOMille) && (g.Sides == 3 || (g.Sides == 1 ? g.ShareOMille == 0 : g.ShareSMille == 0));
            }
            sums &= sumS <= 1000 && sumS >= 1000 - m.Groups.Count && sumO <= 1000 && sumO >= 1000 - m.Groups.Count;
        }
        Check(sums, "board shares: over 2,000 random pairs of cap tables the bodies' shares of each firm add up to the whole of it, and a body holds a share only where it has lines");

        // a refusal names the want that weighs against the terms with the body that held it up, and none when nothing does
        BoardPlan plan = BoardPlanOf(1000000, 1000000, 1000, 1000, 100, 100, 700, BoardVc(500000, 470000, 300, 300), BoardVc(400000, 410000, 300, 300));
        plan.Groups[1].Who = 5;
        var talks = new BoardTalks { Id = 3 };
        var v = new List<BoardVerdict>();
        BoardRules.Verdicts(plan, talks, 0, 100, v);
        Check(v.Count == 2 && v[0].Unmet && v[0].Against == (int)BoardWant.Value && !v[1].Unmet,
            "board refusal: a venture firm whose lines would be worth less has that weighing against the terms, and one that gains has nothing against them (" + v[0].Against + ", " + v[1].Against + ")");
        bool named = true;
        int first = 0, second = 0;
        for (int id = 1; id <= 600; id++)
        {
            SittingOutcome x = BoardRules.Sit(v, 9, id, 2, out _);
            if (x.Agreed)
            {
                continue;
            }
            first += x.Who == 2 ? 1 : 0;
            second += x.Who == 5 ? 1 : 0;
            named &= x.Kind == BoardRules.KindVc && (x.Who == 2 ? x.Want == (int)BoardWant.Value : x.Who == 5 && x.Want == -1);
        }
        Check(named && first > 0 && second > 0, "board refusal: a sitting that fails names who held it up, with the want that weighs against the terms or none when nothing does ("
            + first + " over the worth, " + second + " with nothing named)");
        HoldingFile file = HoldingMerged(0, 1, 2);
        file.NextId = 42;
        file.Talks = new BoardTalks
        {
            Id = 41, A = 1, B = 2, PlaceS = "Shop~1", PlaceO = "Shop~2", Opened = 80, Expires = 135, Sittings = 1, Next = 97, Last = SittingResult.Adjourned, LastKind = BoardRules.KindVc, LastWho = 5,
            LastWant = -1, LastDay = 90
        };
        HoldingFile read = HoldingStore.Read(HoldingStore.Write(file), out _);
        Check(read != null && read.Talks != null && read.Talks.LastWant == -1 && read.Talks.LastWho == 5,
            "board refusal: the save keeps a sitting adjourned with no want named as it was");
        file.Talks.LastWant = (int)BoardWant.Terms;
        read = HoldingStore.Read(HoldingStore.Write(file), out _);
        Check(read != null && read.Talks != null && read.Talks.LastWant == (int)BoardWant.Terms, "board refusal: ...and one with a want named too");
    }

    // ---------------------------------------------------------------- the log's lines

    private static void BoardLogChecks()
    {
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        if (en == null)
        {
            return;
        }
        HoldingWords w = BoardWords(en);
        Func<long, string> money = n => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        string opened = HoldingView.LogText(new HoldingLogFacts { Day = 120, Kind = LogKind.TalksOpened, Name = "Lantern Studio and Quill Books", A = 2140000 }, w, money);
        string merged = HoldingView.LogText(new HoldingLogFacts { Day = 139, Kind = LogKind.TalksMerged, Name = "Lantern Studio + Quill Books", A = 83000, B = 612 }, w, money);
        string refused = HoldingView.LogText(
            new HoldingLogFacts { Day = 96, Kind = LogKind.TalksRefused, Name = "Lantern Studio and Ridge Print Shop", A = BoardRules.Key(BoardRules.KindVc, 3), B = (int)BoardWant.Control }, w, money);
        string none = HoldingView.LogText(
            new HoldingLogFacts { Day = 71, Kind = LogKind.TalksRefused, Name = "Lantern Studio and Ridge Print Shop", A = BoardRules.Key(BoardRules.KindPublic, 0), B = -1 }, w, money);
        bool clean = new[] { opened, merged, refused, none }.All(x => !string.IsNullOrEmpty(x) && x.IndexOf('{') < 0 && !x.Contains("?reallife"));
        Check(clean && opened.Contains("Lantern Studio and Quill Books") && merged.Contains("Lantern Studio + Quill Books") && merged.Contains("83,000") && merged.Contains("61.2"),
            "board log: the talks opened and the merger made are lines of the group's log, with the companies, what was paid and the player's share after (" + merged + ")");
        Check(clean && refused.Contains(w(BoardView.OwnerKeys[BoardRules.KindVc])) && refused.Contains(w(BoardView.SayKey((int)BoardWant.Control, false)))
              && none.Contains(w(BoardView.OwnerKeys[BoardRules.KindPublic])) && none.Contains(w(BoardView.BadNone)) && !none.Contains(w(BoardView.SayKey((int)BoardWant.Value, false))),
            "board log: a refusal's line names who said no and what weighed against the terms with them, and says so when nothing was named (" + none + ")");
        var ended = new HashSet<string>(StringComparer.Ordinal);
        bool each = true;
        for (int why = 0; why < 3; why++)
        {
            string text = HoldingView.LogText(new HoldingLogFacts { Day = 52 - why, Kind = LogKind.TalksEnded, Name = "Lantern Studio and Corner Cafe", A = why }, w, money);
            each &= !string.IsNullOrEmpty(text) && text.IndexOf('{') < 0 && text.Contains("Lantern Studio and Corner Cafe") && ended.Add(text);
        }
        Check(each, "board log: talks walked away from, ended because a company was gone, and run out each have a line of their own");
        Check((int)LogKind.TalksOpened == 27 && (int)LogKind.TalksMerged == 28 && (int)LogKind.TalksRefused == 29 && (int)LogKind.TalksEnded == 30,
            "board log: the four kinds keep their saved numbers");
    }

    // ---------------------------------------------------------------- the notices, filled

    // Every notice of the talks as the code fills it, with two names of 28 letters, the dearest figures and the longest words an owner can say: at most 240 characters in every
    // language the mod's texts are written in, and no name left open.
    private static void BoardNoticeChecks()
    {
        const string firm = "Harbour Softworks and Studio", money = "$1,234,567,890", address = "123 West Broadway Avenue";
        Check(firm.Length == 28, "board notices: the names these checks fill in have 28 letters");
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> texts = LoadWords(System.IO.Path.Combine(DesignLocales, code + ".json"));
            if (texts == null || !texts.ContainsKey("reallife_board_note_folded"))
            {
                Check(false, "board notices: the texts are there in " + code);
                continue;
            }
            HoldingWords w = BoardWords(texts);
            string who = VentureCatalogue.Firms.Select(d => d.Name).Concat(Enumerable.Range(0, BoardView.OwnerKeys.Length).Select(k => BoardView.OwnerName(k, string.Empty, w)))
                .OrderByDescending(x => x.Length).First();
            string[] Longest(bool votes) => Enumerable.Range(-1, (int)BoardWant.Count + 1).SelectMany(want => new[] { 1, 2 }.Select(pull => new[]
                { w(BoardView.SayKey(want, false)), w(BoardView.ActKey(want, pull, votes)) })).OrderByDescending(x => x[0].Length + x[1].Length).First();
            string[] board = Longest(false), holders = Longest(true);
            string names = w("reallife_hold_merge_names", "a", firm, "b", firm);
            var said = new List<string[]>
            {
                new[] { "reallife_board_note_opened", "a", firm, "b", firm, "days", "45", "most", "3" },
                new[] { "reallife_board_note_opinion_stands", "days", "30" },
                new[] { "reallife_board_note_opinion_fair", "fee", money, "days", "30", "band", "5", "premium", "+20%" },
                new[] { "reallife_board_note_opinion_unfair", "fee", money, "days", "30", "band", "5", "premium", "+20%" },
                new[] { "reallife_board_why_opinion_cash", "fee", money },
                new[] { "reallife_board_note_walked", "name", names, "days", "30" },
                new[] { "reallife_board_sit_notice", "a", firm, "b", firm, "days", "14", "day", w("reallife_econ_day", "day", "12345"), "chance", "88.8" },
                new[] { "reallife_board_sit_refused", "a", firm, "b", firm, "who", who, "want", board[0], "act", board[1], "days", "60" },
                new[] { "reallife_board_sit_adjourned", "who", who, "want", board[0], "act", board[1], "days", "7", "left", "2" },
                new[] { "reallife_board_vote_lost", "a", firm, "b", firm, "chance", "88.8", "want", holders[0], "act", holders[1], "days", "60" },
                new[] { "reallife_board_note_mood", "a", firm, "b", firm, "staff", "1234", "shops", "4", "points", "14" },
                new[] { "reallife_board_note_folded", "a", firm, "b", firm, "lines", "9", "moved", "1234567" },
                new[] { "reallife_board_note_merged", "a", firm, "b", firm, "paid", money, "share", "88.8", "daily", "$12,345,678", "days", "60" },
                new[] { "reallife_board_note_merged_lost", "a", firm, "b", firm, "paid", money, "share", "48.8", "daily", "$12,345,678", "days", "60" },
                new[] { "reallife_board_note_gone", "name", names },
                new[] { "reallife_board_note_lapsed", "name", names, "days", "30" },
                new[] { "reallife_board_note_vote_house", "name", names, "address", address, "days", "14" },
                new[] { "reallife_board_note_vote_app", "name", names, "address", address, "days", "14" },
                new[] { "reallife_board_note_sit_again", "name", names, "hq", firm, "left", "2" },
                new[] { "reallife_board_note_moved", "firm", firm },
                new[] { "reallife_board_why_sold_sites", "firm", firm },
                new[] { "reallife_board_why_site", "firm", firm, "main", firm }
            };
            foreach (string key in new[] { "reallife_board_vote_why_none", "reallife_board_vote_why_notice", "reallife_board_why_agreed", "reallife_board_why_cash", "reallife_board_why_market",
                "reallife_board_demerge_why_joined", "reallife_board_desk_why_none", "reallife_board_desk_why_seat", "reallife_board_desk_why_off", "reallife_board_desk_why_notice",
                "reallife_board_desk_why_wait", "reallife_board_desk_why_plan", "reallife_board_desk_why_cash" }.Concat(((BoardWhy[])Enum.GetValues(typeof(BoardWhy))).Select(BoardView.WhyKey)).Distinct())
            {
                said.Add(new[] { key, "days", "60", "most", "4", "pool", "30" });
            }
            string over = null, open = null;
            int most = 0;
            foreach (string[] one in said)
            {
                string text = w(one[0], one.Skip(1).ToArray());
                open = open ?? (text.StartsWith("?", StringComparison.Ordinal) || text.IndexOf('{') >= 0 ? one[0] + ": " + text : null);
                over = text.Length > 240 ? (over != null ? over + ", " : string.Empty) + one[0] + " " + text.Length : over;
                most = Math.Max(most, text.Length);
            }
            Check(open == null, "board notices (" + code + "): all " + said.Count + " are filled by what the code gives them (" + (open ?? "none open") + ")");
            Check(over == null, "board notices (" + code + "): none is over 240 characters with long names and the dearest figures (" + (over ?? "the longest " + most) + ")");
        }
    }

    // ---------------------------------------------------------------- the sources that carry it

    private static void BoardPageSources()
    {
        string talks = ModSource(@"Economy\Holding\HoldingDirector.Talks.cs"), merge = ModSource(@"Economy\Holding\HoldingDirector.Merge.cs"), rules = ModSource(@"Economy\Holding\BoardRules.cs");
        Check(rules.Contains("o.Want = v.Unmet ? v.Against : -1;") && talks.Contains("int against = pub.Unmet ? pub.Against : -1;"),
            "board refusal (sources): a sitting and the shareholders' vote name a want only when it weighs against the terms");
        Check(talks.Contains("internal int PairRest(int a, int b, int day)") && CountOf(talks, "PairRest(") >= 5 && merge.Contains("PairRest(entity, e.Id, f.Day)"),
            "board rest (sources): how long two companies still rest is worked out in one place, for the talks, the pairs and the plain merger's page");
        Check(talks.Contains("private void TestWhy(string test, string key, int days)") && talks.Contains("private void TellWhyKey(string key, int days)")
              && !talks.Contains("TestRefusals.TellKey(Logger, \"Group\", BoardView.WhyKey"),
            "board tests (sources): a test that cannot start tells its reason with the days and limits filled, never the bare text");
        Check(talks.Contains("if (points > 0 && staff > 0)") && talks.Contains("\"reallife_board_note_mood\""),
            "board merger (sources): the staff's lost mood is told in a notice of its own, and only when somebody lost some");
        Check(talks.Contains("if (made.Lines > 0)") && talks.Contains("\"reallife_board_note_folded\"") && talks.Contains("\"paid\", HoldingGame.Money(fee + made.Cash)")
              && talks.Contains("f.Add(LogKind.TalksMerged, day, nameRun + \" + \" + nameJoin, fee + made.Cash, made.PlayerAfter);"),
            "board merger (sources): the products folded are told in a notice of their own, and the notice of the merger names the same sum as the log, the fee and the cash part together");
        string kinds = ModSource(@"Core\GameUi\NoticeKinds.cs");
        Check(kinds.Contains("\"hold_\", \"board_\""), "board notices (sources): the boards' notices have the businesses' kind, as the group's have, so the player's notice settings reach them");
        string pages = ModSource(@"Ui\Ventures\HoldingPages.cs"), app = ModSource(@"Economy\Holding\HoldingApp.Pages.cs");
        Check(pages.Contains("case TabBoards: Boards(m, v, f, act, w, hw, runs); break;") && pages.Contains("BoardView.Terms(b, hw, w.Money, blocks);") && pages.Contains("BoardView.Next(b, hw,")
              && pages.Contains("BoardView.Owners(b, hw, w.Money, blocks, false);") && app.Contains("BoardView.Terms(") && app.Contains("BoardView.Next(") && app.Contains("BoardView.Owners("),
            "board page (sources): the classic page and the RLO interface both build the Boards tab from the one view, so they say the same");
        // the Tech app's funding pages of a firm merged into another: whose cap table it is on, never "all yours", and the way to that firm's page
        string kit = ModSource(@"Ui\Tech\TechLive.Venture.cs"), old = ModSource(@"Tech\Venture\TechApp.Venture.cs"), tech = ModSource(@"Ui\UiScreens.Tech.cs");
        Check(kit.Contains("string main = _d.MainOf(place);") && kit.IndexOf("string main = _d.MainOf(place);", StringComparison.Ordinal) < kit.IndexOf("reallife_vc_cap_all_yours", StringComparison.Ordinal)
              && kit.Contains("v.Open(\"cap:\" + main)") && kit.Contains("_d.IsSite(picked.File.Place)") && kit.Contains("\"reallife_board_cap_sites\"")
              && old.Contains("string main = _director.MainOf(place);") && old.IndexOf("string main = _director.MainOf(place);", StringComparison.Ordinal) < old.IndexOf("reallife_vc_cap_all_yours", StringComparison.Ordinal)
              && old.Contains("_picked = CapRow + main;") && old.Contains("_director.IsSite(picked.File.Place)") && old.Contains("\"reallife_board_cap_sites\""),
            "board page (sources): both interfaces send a merged firm's funding page to the joint cap table instead of calling it all the player's, and the surviving firm's page names the firms on its table");
        Check(ModSource(@"Ui\Tech\TechLive.Found.cs").Contains("Cap cap = _d.JointCap(place);") && ModSource(@"Tech\TechDirector.Founding.cs").Contains("Cap c = JointCap(place);"),
            "board page (sources): the player can part ways with a co-founder of a firm that merged into another, whose shares are on the joint table");
        Check(new[] { "reallife_board_row_merged", "reallife_board_btn_main", "reallife_board_cap_sites", "reallife_board_why_site" }.All(k => tech.Contains("\"" + k + "\""))
              && ModSource(@"Tech\TechDirector.Exchange.cs").Contains("TechText.Fill(\"reallife_board_why_site\""),
            "board page (sources): the Tech screen's entry names those texts, and the Exchange House says why a merged firm engages no bankers");
        string screens = ModSource(@"Ui\UiScreens.Ventures.cs");
        string[] named = { "reallife_board_tab", "reallife_board_row_lapse", "reallife_board_act_none_public", "reallife_board_why_nofirm", "reallife_hold_log_talks_refused", "reallife_board_desk_why_seat" };
        Check(named.All(k => screens.Contains("\"" + k + "\"")), "board page (sources): the Group screen's entry names the Boards tab's texts, so the texts check sees each one translated");
    }
}
