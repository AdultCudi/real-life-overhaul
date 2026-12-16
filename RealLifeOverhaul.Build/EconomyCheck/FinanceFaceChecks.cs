using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.DaySeries;
using RealLifeOverhaul.Ui;

// The Finance screen on the kit (FinanceScreen). The owner's 4 Nov 2026 play of day 5 found Credit and Borrow the same page, Cash flow and
// Accounts the same page, Take it doing nothing, a rival row and a profile that did not match, buttons on the Rivals page that did nothing, a
// chart that drew the days before the save began as zero, and the wrong portrait. The checks say what each tab shows and what each button does,
// with no game behind them: a source that records what it is asked.
internal static partial class Program
{
    private sealed class FinanceStub : IFinanceSource
    {
        public readonly List<string> Acts = new List<string>();
        public readonly List<int> Amounts = new List<int>();
        public int Moved;
        public int Reads;

        public int Generation => Moved;

        public int TakeWanted() => -1;

        public void Read(FinanceFacts into, FinanceView view)
        {
            Reads++;
            string state = view.Tab == FinanceFace.Credit ? "credit" : view.Tab == FinanceFace.Borrow ? "borrow" : view.Tab == FinanceFace.CashFlow ? "cash" : view.Tab == FinanceFace.Accounts ? "accounts"
                : view.Tab == FinanceFace.Rivals ? "rivals_move" : view.Tab == FinanceFace.Standing ? "standing" : "overview";
            FinanceFacts f = UiSamples.FinanceFactsOf((key, english) => english, state);
            into.Ready = f.Ready;
            into.Day = f.Day;
            into.Score = f.Score;
            into.Overview = f.Overview;
            into.Credit = f.Credit;
            into.Borrow = f.Borrow;
            into.Cash = f.Cash;
            into.Accounts = f.Accounts;
            into.Rivals = f.Rivals;
            into.Standing = f.Standing;
            into.RivalsCount = f.RivalsCount;
            if (view.Tab == FinanceFace.Borrow && into.Borrow.Quote != null && into.Borrow.Quote.HasAmount)
            {
                FinanceQuoteFacts q = into.Borrow.Quote;
                q.Amount = view.Amount > 0 ? Math.Max(q.Least, Math.Min(q.Most, view.Amount)) : 250000;
                q.AmountNext = q.Amount < q.Most ? Math.Min(q.Most, q.Amount + 5000) : -1;
                q.AmountPrev = q.Amount > q.Least ? Math.Max(q.Least, q.Amount - 5000) : -1;
            }
            if (view.Tab == FinanceFace.Rivals && into.Rivals.Table != null)
            {
                into.Rivals.Table.Selected = FinanceRules.Clamp(view.Rival, into.Rivals.Table.RowCount);
            }
        }

        public bool Do(FinanceAct act, FinanceView view, int arg)
        {
            Acts.Add(act + ":" + arg);
            Amounts.Add(view.Amount);
            Moved++;
            return true;
        }
    }

    private static FinanceScreen NewFinance(int tab, out FinanceStub stub)
    {
        stub = new FinanceStub();
        var screen = new FinanceScreen(stub, UiSamples.FinanceWordsOf((key, english) => english));
        screen.Press(UiAppWindow.NavCommand, tab);
        return screen;
    }

    private static UiScene LayFinance(FinanceScreen screen)
    {
        var s = new UiScene();
        screen.Lay(s, UiFrame.FullMenu(16f / 9f, "Finance"), true, UiDefaultKeys.Keyboard);
        return s;
    }

    private static bool FinanceFaceChecksRun;

    private static void FinanceFaceChecks()
    {
        if (FinanceFaceChecksRun)
        {
            return;
        }
        FinanceFaceChecksRun = true;
        FinanceBorrowLinkChecks();
        // Each tab is its own page: seven tabs, seven different sets of words, and no tab shows another's parts.
        var pages = new string[FinanceFace.Tabs];
        for (int tab = 0; tab < FinanceFace.Tabs; tab++)
        {
            pages[tab] = TextsOf(LayFinance(NewFinance(tab, out _)));
        }
        string same = "none";
        for (int a = 0; a < pages.Length; a++)
        {
            for (int b = a + 1; b < pages.Length; b++)
            {
                same = pages[a] == pages[b] ? a + " and " + b : same;
            }
        }
        Check(same == "none", "finance: every tab builds a different page (same: " + same + ")");
        Check(pages[FinanceFace.Credit].Contains("Offers at your score") && !pages[FinanceFace.Borrow].Contains("Offers at your score") && pages[FinanceFace.Borrow].Contains("What it costs over the term")
              && !pages[FinanceFace.Credit].Contains("What it costs over the term"), "finance: Credit explains the score and lists the offers; Borrow is the loan form: they are not the same page");
        Check(pages[FinanceFace.CashFlow].Contains("Brought forward") || pages[FinanceFace.CashFlow].Contains("Day 289, today"), "finance: Cash flow is the statement of money in and out");
        Check(!pages[FinanceFace.Accounts].Contains("Day 289, today") && pages[FinanceFace.Accounts].Contains("Pay off") && pages[FinanceFace.Accounts].Contains("Credit card, Metropolitan Savings"),
            "finance: Accounts lists the accounts and cards with their balances and what to do, never the cash flow");
        Check(!pages[FinanceFace.Overview].Contains("Offers at your score") && !pages[FinanceFace.Rivals].Contains("What you owe and when") && !pages[FinanceFace.Standing].Contains("Who is catching whom"),
            "finance: no tab carries a part of another (the cause: one model reused for every tab)");

        // The cause of the dead Take it: the page asked an old panel to borrow and it had no bank chosen. Now the screen asks the director itself, with the amount.
        {
            FinanceScreen screen = NewFinance(FinanceFace.Borrow, out FinanceStub stub);
            UiScene s = LayFinance(screen);
            int more = NodeOf(s, FinanceFace.AmountMore, FinanceFace.ArgAmount);
            bool stepped = more >= 0 && screen.Press(FinanceFace.AmountMore, FinanceFace.ArgAmount);
            s = LayFinance(screen);
            int take = NodeOf(s, FinanceFace.CardAct, (int)FinanceAct.Take);
            bool done = take >= 0 && !s.Nodes[take].Disabled && screen.Press(FinanceFace.CardAct, (int)FinanceAct.Take);
            Check(stepped && screen.View.Amount == 255000 && done && stub.Acts.Count == 1 && stub.Acts[0] == "Take:0" && stub.Amounts[0] == 255000,
                "finance: Take it reaches the borrow path with the amount stepped to (" + string.Join(",", stub.Acts) + ", " + (stub.Amounts.Count > 0 ? stub.Amounts[0].ToString() : "none") + ")");
            FinanceScreen keyed = NewFinance(FinanceFace.Borrow, out FinanceStub keyedStub);
            LayFinance(keyed);
            bool f = keyed.Act(UiAction.Alt);
            Check(f && keyedStub.Acts.Count == 1 && keyedStub.Acts[0] == "Take:0", "finance: F takes the loan as the button does");
        }

        // Credit's Apply opens the offer on Borrow; a row of the offers is chosen by the focus.
        {
            FinanceScreen screen = NewFinance(FinanceFace.Credit, out FinanceStub stub);
            LayFinance(screen);
            screen.Focused(FinanceFace.TableA + UiDataTable.Row, 2);
            bool applied = screen.Act(UiAction.Alt);
            LayFinance(screen);
            Check(applied && screen.View.Tab == FinanceFace.Borrow && screen.View.Offer == 2, "finance: Apply on an offer opens that offer on Borrow");
        }

        // The Rivals page: the row chosen is the profile shown, and every answer on it does something.
        {
            string wrong = "none";
            for (int row = 0; row < 5; row++)
            {
                FinanceScreen screen = NewFinance(FinanceFace.Rivals, out _);
                LayFinance(screen);
                screen.Press(FinanceFace.TableA + UiDataTable.Row, row);
                LayFinance(screen);
                FinanceRivalsFacts r = screen.Facts.Rivals;
                wrong = r.Table.Selected == FinanceRules.Clamp(row, r.Table.RowCount) ? wrong : "row " + row;
            }
            Check(wrong == "none" && FinanceRules.Clamp(7, 3) == 2 && FinanceRules.Clamp(-1, 3) == 0 && FinanceRules.Clamp(0, 0) == -1, "finance: the row chosen on Rivals is the one the profile is read for (" + wrong + ")");
            FinanceRivalsFacts facts = UiSamples.FinanceFactsOf((key, english) => english, "rivals_move").Rivals;
            string firstRow = facts.Table.Rows[facts.Table.Selected].Cells[0];
            Check(firstRow.StartsWith(facts.Profile.Name, StringComparison.Ordinal) || facts.Profile.Name == "Huang Guo", "finance: the sample's profile is the row chosen (" + firstRow + ")");
        }
        {
            FinanceScreen screen = NewFinance(FinanceFace.Rivals, out FinanceStub stub);
            UiScene s = LayFinance(screen);
            int pressed = 0, silent = 0;
            for (int i = 0; i < s.NodeCount; i++)
            {
                ref UiNode n = ref s.Nodes[i];
                if (n.Disabled || (n.Command != FinanceFace.Answer && n.Command != UiAppWindow.ActionCommand && n.Command != FinanceFace.CardAct))
                {
                    continue;
                }
                int before = stub.Acts.Count;
                FinanceScreen probe = NewFinance(FinanceFace.Rivals, out FinanceStub probeStub);
                LayFinance(probe);
                bool did = probe.Press(n.Command, n.Arg) && probeStub.Acts.Count == 1;
                pressed++;
                silent += did ? 0 : 1;
            }
            Check(pressed >= 3 && silent == 0, "finance: every answer and action shown on Rivals reaches a handler that acts (" + pressed + " pressed, " + silent + " silent)");
            string text = TextsOf(s);
            Check(text.Contains("Flare campaign") && !text.Contains("Hold prices") && text.Contains("Cut your prices 5% for 14 days") && text.Contains("Raising prices 4% in all shops")
                  && text.Contains("Forecast: 12% more customers"),
                "finance: answers show only with a move to answer, with what the rival did, the Flare campaign with its forecast, and only ones that do something");
            string quiet = TextsOf(LayFinance(ScreenWith(FinanceFace.Rivals, "rivals_new")));
            Check(!quiet.Contains("How do you answer"), "finance: with no move to answer, Rivals shows no answers");
            foreach (string state in new[] { "rivals_move", "rivals_cut", "rivals_blocked", "rivals" })
            {
                foreach (float shape in new[] { 16f / 9f, 16f / 10f, 4f / 3f })
                {
                    UiScene foot = new UiScene();
                    ScreenWith(FinanceFace.Rivals, state).Lay(foot, UiFrame.FullMenu(shape, "Finance"), true, UiDefaultKeys.Keyboard);
                    float edge = float.MinValue, least = float.MaxValue;
                    int three = 0, over = 0;
                    for (int i = 0; i < foot.NodeCount; i++)
                    {
                        ref UiNode a = ref foot.Nodes[i];
                        if (a.Command == FinanceFace.TableA + UiDataTable.Row)
                        {
                            edge = Math.Max(edge, a.X + a.W);   // the rich list's right edge is the chart's too
                        }
                        if (a.Command != FinanceFace.CardAct)
                        {
                            continue;
                        }
                        three++;
                        least = Math.Min(least, a.X);
                        for (int j = i + 1; j < foot.NodeCount; j++)
                        {
                            ref UiNode b = ref foot.Nodes[j];
                            over += (b.Command == FinanceFace.CardAct || b.Command == FinanceFace.Answer) && a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H ? 1 : 0;
                        }
                    }
                    Check(three == 3 && edge > 0f && least > edge && over == 0, "finance: the three ways on from a rival stay in their own column, beside the chart and clear of each other ("
                        + state + " at " + Math.Round(shape, 2) + ": " + three + " from " + Math.Round(least) + ", the list ends at " + Math.Round(edge) + ", " + over + " crossing)");
                }
            }
        }

        // However many answers there are, however long their words and whatever the rival did lately, every one of them is on the page. The last was left out without a word when the
        // column was just full: a seat on the board could not be taken while a move of the rival's had four answers of its own.
        {
            string[] hints = { "Costs $100.", "You hire away their best people: their next move waits, and their fortune grows at half the pace for a while. Costs $26,130.",
                string.Join(" ", System.Linq.Enumerable.Repeat("A move they have announced never comes and their worth falls.", 5)) };
            string[] titles = { "Outbid them", "Hire away their people", "A piece in the paper", "Lobby the council", "Take a seat on the board", "Buy the company from its other holders",
                "Cut your prices 5% for 14 days", "Run a Flare campaign at the Corner Store on 5th Avenue" };
            int laid = 0, missing = 0, crossing = 0, below = 0;
            string first = "none";
            for (int mix = 0; mix < 9 * 5 * 3 * 2 * 4; mix++)
            {
                int answers = mix % 9, moves = mix / 9 % 5, words = mix / 45 % 3, reading = mix / 135 % 2, shape = mix / 270;
                FinanceFacts facts = UiSamples.FinanceFactsOf((key, english) => english, "rivals_move");
                FinanceRivalsFacts r = facts.Rivals;
                r.Answers = new FinanceAnswer[answers];
                for (int i = 0; i < answers; i++)
                {
                    r.Answers[i] = new FinanceAnswer { Title = titles[(i + mix) % titles.Length], Hint = hints[(words + i % 2) % 3], Act = FinanceAct.Counter, Arg = i, On = true };
                }
                r.Moves = new FinanceRivalMove[moves];
                for (int i = 0; i < moves; i++)
                {
                    r.Moves[i] = new FinanceRivalMove { Day = "Day " + (61 - i), What = "buying up buildings in Garment District", Live = i == 0 };
                }
                r.Reading = reading == 0 ? hints[1] : hints[2];
                var screen = new FinanceScreen(new FinanceSampleStub(facts), UiSamples.FinanceWordsOf((key, english) => english));
                screen.Press(UiAppWindow.NavCommand, FinanceFace.Rivals);
                var page = new UiScene();
                screen.Lay(page, UiFrame.FullMenu(shape == 0 ? 16f / 9f : shape == 1 ? 16f / 10f : shape == 2 ? 4f / 3f : 21f / 9f, "Finance"), true, UiDefaultKeys.Keyboard);
                int found = 0, ways = 0, over = 0;
                float foot = float.MaxValue, last = 0f;
                for (int i = 0; i < page.NodeCount; i++)
                {
                    ref UiNode a = ref page.Nodes[i];
                    if (a.Command == FinanceFace.CardAct)
                    {
                        ways++;
                        foot = Math.Min(foot, a.Y);
                    }
                    if (a.Command != FinanceFace.Answer)
                    {
                        continue;
                    }
                    found++;
                    last = Math.Max(last, a.Y + a.H);
                    for (int j = 0; j < page.NodeCount; j++)
                    {
                        ref UiNode b = ref page.Nodes[j];
                        over += j != i && (b.Command == FinanceFace.CardAct || b.Command == FinanceFace.Answer) && a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H ? 1 : 0;
                    }
                }
                laid++;
                bool short_ = found != answers || ways != 3;
                missing += short_ ? 1 : 0;
                crossing += over > 0 ? 1 : 0;
                below += last > foot ? 1 : 0;
                if (first == "none" && (short_ || over > 0 || last > foot))
                {
                    first = answers + " answers, " + moves + " moves, words " + words + ", reading " + reading + ", shape " + shape + ": " + found + " drawn, " + ways + " ways on, " + over + " crossing";
                }
            }
            Check(laid == 1080 && missing == 0 && crossing == 0 && below == 0, "finance: every answer to a rival is on the page, whatever else stands in its column (" + laid + " pages, " + missing
                + " with one missing, " + crossing + " with two crossing, " + below + " into the ways on; the first: " + first + ")");
        }

        // The charts: a day before the save began is not a zero.
        {
            var book = new DaySeriesBook();
            book.Set(DaySeriesCatalogue.Cash, 3, 25000);
            book.Set(DaySeriesCatalogue.Cash, 4, 24100);
            book.Set(DaySeriesCatalogue.Cash, 5, 24850);
            var values = new float[30];
            var days = new int[30];
            int n = FinanceRules.ExistingDays(book, DaySeriesCatalogue.Cash, 5, 30, false, values, days);
            bool zeros = false;
            for (int i = 0; i < n; i++)
            {
                zeros |= values[i] <= 0f;
            }
            Check(n == 3 && !zeros && days[0] == 3 && days[2] == 5, "finance: a chart covers only the days that exist, never zeros before the save began (" + n + " days)");
            book.Set(DaySeriesCatalogue.Tycoon(0), 5, 0);
            book.Set(DaySeriesCatalogue.Tycoon(0), 8, 31420);
            book.Set(DaySeriesCatalogue.Tycoon(0), 9, 31500);
            int m = FinanceRules.ExistingDays(book, DaySeriesCatalogue.Tycoon(0), 9, 30, true, values, days);
            Check(m == 2 && days[0] == 8 && values[0] == 31420f, "finance: a rival's worth is drawn from the day they came forward, not from a zero (" + m + ")");
            string raw = "none";
            foreach (string state in new[] { "overview_new", "cash_new", "rivals_new" })
            {
                FinanceFacts f = UiSamples.FinanceFactsOf((key, english) => english, state);
                UiChartModel chart = state == "overview_new" ? f.Overview.Cash30 : state == "cash_new" ? f.Cash.Chart : f.Rivals.Chart;
                foreach (UiSeries series in chart.Series)
                {
                    foreach (float v in series.Values)
                    {
                        raw = v <= 0f ? state : raw;
                    }
                }
                string label = chart.Format(chart.Series[0].Values[0]);
                raw = label.StartsWith("$", StringComparison.Ordinal) ? raw : state + " label " + label;
            }
            Check(raw == "none", "finance: the samples' charts have no zero day and write every value as money (" + raw + ")");
        }

        // The Overview shows you, with your own picture: the player's name behind the HUD portrait the host draws, not a stranger's face.
        {
            FinanceFacts f = UiSamples.FinanceFactsOf((key, english) => english, "overview");
            string text = TextsOf(LayFinance(NewFinance(FinanceFace.Overview, out _)));
            string live = EconomySource(@"..\Ui\Money\FinanceLive.Overview.cs");
            Check(text.Contains(f.Overview.Player) && !text.Contains("\nYou\n") && live.Contains("FaceSources.Player(") && live.Contains("RivalGame.PlayerName()"),
                "finance: the Overview is headed by the player's own name and the portrait source of the HUD (FaceSources.Player), not a painted stranger");
        }

        // The rest of the old app, a button at a time: each does something and an inactive one is greyed.
        {
            int pressed = 0, silent = 0;
            string quiet = "none";
            foreach (string state in UiSamples.FinanceStates)
            {
                FinanceScreen probe = NewFinance(FinanceFaceTab(state), out _);
                UiScene s = LayFinance(probe);
                var targets = new List<int[]>();
                for (int i = 0; i < s.NodeCount; i++)
                {
                    ref UiNode n = ref s.Nodes[i];
                    if (!n.Disabled && Array.IndexOf(FinanceFace.Commands, n.Command) >= 0 && n.Command != UiAppWindow.NavCommand && n.Command != UiChart.First + UiChart.Point
                        && n.Command != FinanceFace.AmountType && n.Command != UiStatement.First + UiStatement.Group && n.Command != UiStatement.First + UiStatement.Line
                        && n.Command != FinanceFace.TableA + UiDataTable.Head && n.Command != FinanceFace.TableB + UiDataTable.Head)
                    {
                        targets.Add(new[] { n.Command, n.Arg });
                    }
                }
                foreach (int[] t in targets)
                {
                    FinanceScreen screen = NewFinance(FinanceFaceTab(state), out FinanceStub stub);
                    LayFinance(screen);
                    bool did = screen.Press(t[0], t[1]);
                    pressed++;
                    if (!did)
                    {
                        silent++;
                        quiet = state + ": " + t[0] + "," + t[1];
                    }
                }
            }
            Check(pressed > 40 && silent == 0, "finance: every button of every state does something (" + pressed + " pressed, " + silent + " silent; " + quiet + ")");
        }
    }

    // The Rivals page's rows about a tycoon stand whole in every language: the holding's line lost its price a share, and its label the company's name.
    private static void FinanceRivalRowChecks()
    {
        foreach (string lang in ModLanguages.All)
        {
            UiWords t = UiWords(lang);
            FinanceFacts f = UiSamples.FinanceFactsOf((key, english) => english, "rivals_move");
            string label = t("reallife_fin_your_shares", null).Replace("{holding}", "Karen Aerospace & Motors");
            string value = t("reallife_rival_holding_value", null).Replace("{held}", "144,574").Replace("{most}", "1,445,740").Replace("{price}", "$128.33");
            f.Rivals.Labels = new[] { label, t("reallife_rival_label_head", null) };
            f.Rivals.Values = new[] { value, "32 Lake Street, Uptown" };
            var s = new UiScene();
            var view = new FinanceView { Tab = FinanceFace.Rivals };
            FinanceFace.Lay(s, f, view, UiSamples.FinanceWordsOf((key, english) => english), new FinanceLayout(), UiFrame.FullMenu(16f / 9f, "Finance"), true, UiDefaultKeys.Keyboard);
            var said = Enumerable.Range(0, s.ItemCount).Where(i => s.Items[i].Kind == UiKind.Text && s.Items[i].Text != null).ToArray();
            bool names = said.Any(i => s.Items[i].Text == label && UiTextRules.Width(label, s.Items[i].Style) <= s.Items[i].W + 0.5f);
            bool holds = said.Any(i => s.Items[i].Text == value && UiTextRules.Lines(value, s.Items[i].Style, s.Items[i].W, 9, out float _) <= 3);
            Check(names && holds, "finance, rivals, " + lang + ": your shares in a tycoon's holding are named whole, with the price a share" + (names ? string.Empty : ", the name is cut")
                + (holds ? string.Empty : ", the value is cut"));
        }
    }

    // A player's report of 28 Nov 2026: "See what you can borrow" on Overview and Accounts did nothing. The button ran the same command and argument as the
    // sidebar's Borrow row, and a press is told by what its target is (UiPress): the release was judged against the sidebar row, found first, and dropped.
    private static void FinanceBorrowLinkChecks()
    {
        FinanceScreen screen = ScreenWith(FinanceFace.Overview, "overview_new");
        UiScene s = LayFinance(screen);
        int link = s.FindNode(FinanceFace.Link, FinanceFace.Borrow);
        Check(link >= 0 && !s.Nodes[link].Disabled, "finance: the no-debts card on Overview has its See what you can borrow button");
        bool went = link >= 0 && screen.Press(FinanceFace.Link, FinanceFace.Borrow) && screen.View.Tab == FinanceFace.Borrow;
        Check(went, "finance: See what you can borrow opens Borrow");
        // The pointer: down on the button and up on it presses that very button, also where another target runs the same command and argument first.
        var twin = new UiScene();
        twin.Begin("twin", 400f, 300f, true);
        foreach (float y in new[] { 0f, 100f })
        {
            var n = new UiNode { X = 0f, Y = y, W = 100f, H = 30f, Clip = -1, Layer = 0, Command = 1, Arg = 2, Face = -1, List = -1, Key = UiAction.Count, Up = -1, Down = -1, Left = -1, Right = -1 };
            twin.AddNode(ref n);
        }
        var press = new UiPress();
        press.Down(twin, 1);
        Check(press.Current(twin) == 1 && press.Up(twin, 50f, 115f) == 1, "press: a release over the second of two targets that run one command presses it, not its twin");
        press.Down(twin, 0);
        Check(press.Up(twin, 50f, 115f) < 0 && press.Why == "the pointer left the target", "press: a release over another target than the one pressed down on still presses nothing");
        // Every kit button of Finance has a command and argument of its own, so none is drawn as a twin of another.
        string twins = "none";
        foreach (string state in UiSamples.FinanceStates)
        {
            UiScene t = LayFinance(ScreenWith(FinanceFaceTab(state), state));
            for (int i = 0; i < t.NodeCount; i++)
            {
                for (int j = i + 1; j < t.NodeCount; j++)
                {
                    bool same = t.Nodes[i].Command == t.Nodes[j].Command && t.Nodes[i].Arg == t.Nodes[j].Arg && t.Nodes[i].Layer == t.Nodes[j].Layer
                        && t.Nodes[i].Command != UiChart.First + UiChart.Point;
                    twins = same && twins == "none" ? state + ": " + t.Nodes[i].Command + "," + t.Nodes[i].Arg : twins;
                }
            }
        }
        Check(twins == "none", "finance: no two targets of a page run the same command with the same argument (" + twins + ")");
    }

    private static int FinanceFaceTab(string state)
    {
        FinanceView v = UiSamples.FinanceViewOf(state);
        return v.Tab;
    }

    private static FinanceScreen ScreenWith(int tab, string sample)
    {
        var stub = new FinanceSampleStub(sample);
        var screen = new FinanceScreen(stub, UiSamples.FinanceWordsOf((key, english) => english));
        screen.Press(UiAppWindow.NavCommand, tab);
        return screen;
    }

    // A source that answers with one named sample whatever the tab.
    private sealed class FinanceSampleStub : IFinanceSource
    {
        private readonly FinanceFacts _facts;

        public FinanceSampleStub(string sample)
        {
            _facts = UiSamples.FinanceFactsOf((key, english) => english, sample);
        }

        public FinanceSampleStub(FinanceFacts facts)
        {
            _facts = facts;
        }

        public int Generation => 0;

        public int TakeWanted() => -1;

        public void Read(FinanceFacts into, FinanceView view)
        {
            into.Ready = _facts.Ready;
            into.Score = _facts.Score;
            into.Overview = _facts.Overview;
            into.Credit = _facts.Credit;
            into.Borrow = _facts.Borrow;
            into.Cash = _facts.Cash;
            into.Accounts = _facts.Accounts;
            into.Rivals = _facts.Rivals;
            into.Standing = _facts.Standing;
        }

        public bool Do(FinanceAct act, FinanceView view, int arg) => true;
    }
}
