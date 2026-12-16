using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul.Ui;

// The game's toasts on the kit (4 Nov): the owner still saw the game's own toast although the state line said "notice cards (drawn over the
// game's screen)". The toast stack's object (NotificationsUI.container) is switched on by the game's Start and stays on, so the watcher the host
// puts on it ran its OnEnable inside AddComponent, before the host was set on it, and nothing ever told the host to show the cards. These checks
// hold the rule that shows the kit at the bind, which entries of the stack are toasts, that a card's press reaches the entry it was drawn for and
// no other kind of action does (a recording source, rule 13 of the wave 4 master), and the once-a-session line that proves a toast was drawn.
internal static partial class Program
{
    private static void ToastChecks()
    {
        ToastBindChecks();
        ToastStackChecks();
        ToastPressChecks();
        ToastSourceChecks();
        NoticeQueueChecks();
    }

    // A player's report of 28 Nov 2026: at midnight a lot of notices come at once, they cannot be paused and go before they are read, and the list does not show them
    // whole. The cards now wait their turn in the order they came, are held long enough to read and while the pointer is over them, the ones past the few drawn are one
    // row that opens the list, the list shows every notice with its full text, and a notice the game dropped for its duplicate id is written into the list.
    private static void NoticeQueueChecks()
    {
        Check(MethodText(ModSource(@"Ui\Shell\ShellNotices.cs"), "private long Signature()").Contains("_stack.position.y"),
            "notice cards: they are laid again when the game's stack moves, so a card never stays over a panel that came up beneath it");
        Check(UiNoticeQueue.Hold(4f, 10) == 4f && UiNoticeQueue.Hold(4f, 240) > 12f && UiNoticeQueue.Hold(4f, 240) <= UiNoticeQueue.MostHold && UiNoticeQueue.Hold(4f, 100000) == UiNoticeQueue.MostHold
              && UiNoticeQueue.Hold(30f, 5) == UiNoticeQueue.MostHold && UiNoticeQueue.Hold(0f, 0) == UiNoticeQueue.LeastHold,
            "notice cards: a toast is held for what its sender asked or long enough to read its words, never past " + UiNoticeQueue.MostHold + " seconds, never under " + UiNoticeQueue.LeastHold);
        List<UiNoticeSlot> line = NoticeLine(5, 4f);
        bool none = !UiNoticeQueue.Tick(line, 3.9f, false, UiNotices.MostCards) && line.Count == 5;
        bool held = !UiNoticeQueue.Tick(line, 60f, true, UiNotices.MostCards) && line.Count == 5 && Math.Abs(line[0].Left - 0.1f) < 0.001f;
        bool waited = Math.Abs(line[3].Left - 4f) < 0.001f && Math.Abs(line[4].Left - 4f) < 0.001f;   // those waiting have not run any of their time
        bool gone = UiNoticeQueue.Tick(line, 0.2f, false, UiNotices.MostCards) && line.Count == 2 && line[0].Id == 3 && line[1].Id == 4;
        Check(none && held && waited && gone, "notice cards: only the cards drawn run their time, none while the pointer is over the stack, and the ones that waited come forward in the order they came");
        List<UiNoticeSlot> burst = NoticeLine(12, 4f);
        int folded = UiNoticeQueue.Fold(burst, UiNotices.MostCards);
        Check(folded == 12 - UiNotices.MostCards - UiNoticeQueue.MostWaiting && burst.Count == UiNotices.MostCards + UiNoticeQueue.MostWaiting && burst[0].Id == 0 && burst[UiNotices.MostCards].Id == folded + UiNotices.MostCards,
            "notice cards: a burst keeps the cards drawn and a few waiting, the oldest waiting are folded into the list (" + folded + " of 12)");
        // The row under the cards opens the list, and is one target of the layout.
        var more = new UiScene();
        UiNotices.LayCards(more, UiSamples.NoticeCards((key, english) => english, 0, 3, false, 7), UiFrame.FullMenu(16f / 9f, "Notices"), true, UiDefaultKeys.Keyboard);
        var plain = new UiScene();
        UiNotices.LayCards(plain, UiSamples.NoticeCards((key, english) => english, 0, 3, false), UiFrame.FullMenu(16f / 9f, "Notices"), true, UiDefaultKeys.Keyboard);
        Check(more.FindNode(UiNotices.MoreCommand, 0) >= 0 && plain.FindNode(UiNotices.MoreCommand, 0) < 0, "notice cards: the row of those waiting is a button that opens the list, and there is none when none wait");
        // The list shows every notice whole, however many, and scrolls to the last.
        var m = new UiNoticeListModel { Title = "Notifications", Empty = "None", ClearLabel = "Clear all", CanClear = true, RowCount = 300, Rows = new UiNotice[300] };
        string[] bodies = new string[300];
        for (int i = 0; i < 300; i++)
        {
            bodies[i] = "Notice number " + i + ": " + (i % 3 == 0 ? "a long one that takes several lines of the list, with the figures of a day's bills and what is left in the account afterwards, so a player can read all of it." : "a short one.");
            m.Rows[i] = new UiNotice { Icon = UiIcon.Info, Header = "Info", Body = bodies[i], Age = "Day 12, 00:00" };
        }
        var top = new UiScene();
        UiNotices.LayList(top, m, UiFrame.FullMenu(16f / 9f, "Notices"), true, UiDefaultKeys.Keyboard);
        int shownTop = m.Shown;
        bool whole = true;
        for (int i = 0; i < shownTop; i++)
        {
            whole &= SceneHasText(top, bodies[m.First + i]);   // the body in full, not one cut line
        }
        Check(shownTop >= 1 && whole && m.MaxFirst > 0 && m.MaxFirst < 300, "notice list: the notices in view are shown with their full text (" + shownTop + " rows, the last first row " + m.MaxFirst + ")");
        m.First = 100000;
        var end = new UiScene();
        UiNotices.LayList(end, m, UiFrame.FullMenu(16f / 9f, "Notices"), true, UiDefaultKeys.Keyboard);
        bool last = SceneHasText(end, bodies[299]) && m.First == m.MaxFirst && m.First + m.Shown == 300;
        Check(last, "notice list: scrolled to its end the list shows its last notice whole and no row is left empty below it (first " + m.First + ", shown " + m.Shown + ")");
        string scripts = System.IO.Path.Combine(FindRoot(), "Assets", "Mods", "RealLifeOverhaul", "Scripts");
        string notices = File.ReadAllText(System.IO.Path.Combine(scripts, "Ui", "Shell", "ShellNotices.cs"));
        string look = File.ReadAllText(System.IO.Path.Combine(scripts, "Core", "GameUi", "NoticeLook.cs"));
        Check(notices.Contains("UiNoticeQueue.Tick(_slots, seconds, PointerOver(), UiNotices.MostCards)") && notices.Contains("UiNoticeQueue.Fold(_slots, UiNotices.MostCards)") && notices.Contains("command == UiNotices.MoreCommand")
              && notices.Contains("Asks[id] = new Ask { Seconds = seconds, Click = click }") && notices.Contains("_reread"),
            "notice cards source: the cards run on the queue's clock with the pointer's pause, the waiting row opens the list, and the list is read from the save once, not at every step of the wheel");
        // A dropped notice is written only when its words are new for its id today, at most forty a day; the same notice a thousand times adds nothing.
        var twins = new RealLifeOverhaul.GameUi.NoticeTwins();
        var same = new Dictionary<string, string> { { "name", "Bakery" }, { "amount", "$40" } };
        long first = RealLifeOverhaul.GameUi.NoticeTwins.Hash("reallife_bill", same);
        twins.Shown("bill", 12, first);
        int repeats = 0;
        for (int i = 0; i < 1000; i++)
        {
            repeats += twins.Keep("bill", 12, RealLifeOverhaul.GameUi.NoticeTwins.Hash("reallife_bill", new Dictionary<string, string> { { "amount", "$40" }, { "name", "Bakery" } })) ? 1 : 0;
        }
        var bills = new RealLifeOverhaul.GameUi.NoticeTwins();
        int kept = 0;
        for (int b = 0; b < 30; b++)
        {
            long words = RealLifeOverhaul.GameUi.NoticeTwins.Hash("reallife_bill", new Dictionary<string, string> { { "name", "Business " + b } });
            if (b == 0)
            {
                bills.Shown("bills", 5, words);   // the first came before the toast and was kept by the game
            }
            else
            {
                kept += bills.Keep("bills", 5, words) ? 1 : 0;
            }
        }
        var flood = new RealLifeOverhaul.GameUi.NoticeTwins();
        int flooded = 0, nextDay = 0;
        for (int b = 0; b < 500; b++)
        {
            flooded += flood.Keep("flood", 3, RealLifeOverhaul.GameUi.NoticeTwins.Hash("k", new Dictionary<string, string> { { "n", b.ToString() } })) ? 1 : 0;
        }
        nextDay = flood.Keep("flood", 4, RealLifeOverhaul.GameUi.NoticeTwins.Hash("k", new Dictionary<string, string> { { "n", "0" } })) ? 1 : 0;
        flood.Clear();
        bool cleared = flood.Keep("flood", 3, RealLifeOverhaul.GameUi.NoticeTwins.Hash("k", new Dictionary<string, string> { { "n", "0" } }));
        Check(repeats == 0 && kept == 29 && flooded == RealLifeOverhaul.GameUi.NoticeTwins.MostPerDay && nextDay == 1 && cleared
              && RealLifeOverhaul.GameUi.NoticeTwins.Hash("a", null) != RealLifeOverhaul.GameUi.NoticeTwins.Hash("b", null),
            "notice list: the same dropped notice a thousand times adds nothing (" + repeats + "), thirty businesses' bills under one id add 29 (" + kept + "), no id adds more than "
            + RealLifeOverhaul.GameUi.NoticeTwins.MostPerDay + " a day (" + flooded + "), a new day starts again, and clearing forgets all");
        Check(look.Contains("KeepDropped(type, key, data, duplicate, track, made);") && look.Contains("made.gameObject.activeSelf") && look.Contains("save.notifications.Enqueue(new Notification { type = type, key = key, notificationData = words") && look.Contains("Twins.Keep(duplicate, save.Day, hash)") && look.Contains("Twins.Clear();"),
            "notice list source: a notice the game dropped for its duplicate id is written into the save's list as the maker writes one");
        // A notice its sender kept out of the list (trackOnSaveGame false: a licence bought, a business answered) is written too, at most forty a day for a key.
        var untracked = new RealLifeOverhaul.GameUi.NoticeTwins();
        int allowed = 0, other = 0;
        for (int b = 0; b < 500; b++)
        {
            allowed += untracked.Allow("reallife_co_note_licence_bought", 7) ? 1 : 0;
        }
        other = untracked.Allow("reallife_co_note_licence_applied", 7) ? 1 : 0;
        bool tomorrow = untracked.Allow("reallife_co_note_licence_bought", 8);
        Check(allowed == RealLifeOverhaul.GameUi.NoticeTwins.MostPerDay && other == 1 && tomorrow,
            "notice list: a notice its sender kept out of the list is written, at most " + RealLifeOverhaul.GameUi.NoticeTwins.MostPerDay + " a day for its key (" + allowed + "), another key and the next day start again");
        Check(look.Contains("if (track && (duplicate == null || made == null))") && look.Contains("else if (!Twins.Allow(key, save.Day))") && look.Contains("KeepDropped(type, key, data, duplicate, track, null);")
              && !look.Contains("if (!track || duplicate == null)"),
            "notice list source: a notice whose sender asked for no place in the list is written into it as the maker would, with or without a duplicate id");
        var wheel = new UiScene();
        var wheelModel = m;
        wheelModel.First = 0;
        UiNotices.LayList(wheel, wheelModel, UiFrame.FullMenu(16f / 9f, "Notices"), true, UiDefaultKeys.Keyboard);
        bool region = false;
        for (int i = 0; i < wheel.ClipCount; i++)
        {
            region |= wheel.Clips[i].H > 100f && wheel.Clips[i].ContentHeight >= wheel.Clips[i].H;
        }
        bool rowsInside = false;
        for (int i = 0; i < wheel.ItemCount; i++)
        {
            rowsInside |= wheel.Items[i].Clip >= 0 && wheel.Items[i].Text == wheelModel.Rows[wheelModel.First].Header;
        }
        Check(region && rowsInside && wheel.ThumbCount == 1 && notices.Contains("Move(-_wheel.Rows(notches, 1, Time.unscaledTime, 6))"),
            "notice list: the rows stand in a scroll region over the list's room, which takes the wheel and the thumb's drag, and the screen moves the first row by it (" + wheel.ClipCount + " regions, " + wheel.ThumbCount + " thumb)");
    }

    private static List<UiNoticeSlot> NoticeLine(int count, float left)
    {
        var line = new List<UiNoticeSlot>();
        for (int i = 0; i < count; i++)
        {
            line.Add(new UiNoticeSlot { Id = i, Left = left, Card = new UiNotice { Icon = UiIcon.Info, Header = "Info", Body = "Notice " + i } });
        }
        return line;
    }

    private static bool SceneHasText(UiScene scene, string text)
    {
        for (int i = 0; i < scene.ItemCount; i++)
        {
            if (scene.Items[i].Text == text)
            {
                return true;
            }
        }
        return false;
    }

    // The host shows the kit at the bind over an object that is on all the time, and only for such a screen.
    private static void ToastBindChecks()
    {
        Check(UiHostRules.ShowsAtBind(true, true), "toasts bind: a screen whose object stands on all the time, bound while it is on, shows the kit at once");
        Check(!UiHostRules.ShowsAtBind(true, false) && !UiHostRules.ShowsAtBind(false, true) && !UiHostRules.ShowsAtBind(false, false),
            "toasts bind: a screen the game opens later, or a standing object that is off, waits for the game to switch it on");
        // The order the engine runs things in: AddComponent runs OnEnable at once, with no host on the watcher yet, so the first Opened is never heard.
        var heard = new List<string>();
        bool hostSet = false;
        Action onEnable = () => heard.Add(hostSet ? "opened" : "lost");
        onEnable();   // AddComponent on an object that is on
        hostSet = true;
        if (UiHostRules.ShowsAtBind(true, true))
        {
            onEnable();   // the bind's own Opened
        }
        Check(heard.Count == 2 && heard[0] == "lost" && heard[1] == "opened", "toasts bind: the OnEnable of a watcher added to an object that is on is lost, so the bind opens the host itself (" + string.Join(", ", heard) + ")");
    }

    // The game's stack as the screen reads it: a template and another mod's child are not toasts; the kit's verdict line.
    private static void ToastStackChecks()
    {
        // A stack as the game leaves it: its four templates off, two toasts, a child another mod added without the game's Text.
        (string name, bool on, bool text)[] stack =
        {
            ("SuccessTemplate", false, true), ("ErrorTemplate", false, true), ("InfoTemplate", false, true), ("WarningTemplate", false, true),
            ("Info(Clone)", true, true), ("Other mod's badge", true, false), ("Warning(Clone)", true, true)
        };
        var toasts = new List<string>();
        foreach ((string name, bool on, bool text) e in stack)
        {
            if (UiNoticeRules.IsToast(e.on, e.text))
            {
                toasts.Add(e.name);
            }
        }
        Check(toasts.Count == 2 && toasts[0] == "Info(Clone)" && toasts[1] == "Warning(Clone)", "toasts stack: the entries on with the game's Text are the toasts, oldest first; the four templates and another mod's child are not (" + string.Join(", ", toasts) + ")");
        Check(UiNoticeRules.Wrong(2, 2, 2, true) == null, "toasts line: every toast drawn and its own entry unseen is a pass");
        Check(UiNoticeRules.Wrong(2, 2, 2, false) != null && UiNoticeRules.Wrong(2, 2, 2, false).Contains("not showing"), "toasts line: cards bound but not showing is a failure that says so");
        Check(UiNoticeRules.Wrong(2, 1, 2, true) != null && UiNoticeRules.Wrong(2, 1, 2, true).Contains("1 of 2"), "toasts line: one entry of the game's still seen is a failure that counts it");
        Check(UiNoticeRules.Wrong(3, 3, 0, true) != null && UiNoticeRules.Wrong(0, 0, 0, true) != null, "toasts line: a toast with no card drawn is a failure");
    }

    // A recording source: it knows which kind of action each drawn number is and fails when one reaches the stack as another kind or for an entry the card was not drawn for.
    private sealed class ToastRecorder
    {
        private readonly Dictionary<int, string> _kinds = new Dictionary<int, string>();
        public readonly List<string> Wrong = new List<string>();
        public readonly List<int> Clicked = new List<int>();
        public int Pressed;

        public ToastRecorder(params (string name, int command)[] registry)
        {
            foreach ((string name, int command) in registry)
            {
                if (_kinds.TryGetValue(command, out string other))
                {
                    Wrong.Add("number " + command + " is both " + other + " and " + name);
                }
                else
                {
                    _kinds[command] = name;
                }
            }
        }

        // The screen's Press as ShellNotices wires it: the rule picks the entry, the entry's button is clicked.
        public void Press(int command, int arg, int entries, int wantEntry)
        {
            Pressed++;
            string kind = _kinds.TryGetValue(command, out string k) ? k : "?";
            int at = UiNoticeRules.EntryFor(command, arg, entries);
            if (kind == "card")
            {
                if (at != wantEntry)
                {
                    Wrong.Add("a card for entry " + wantEntry + " reaches entry " + at);
                }
                else if (at >= 0)
                {
                    Clicked.Add(at);
                }
            }
            else if (at >= 0)
            {
                Wrong.Add("a " + kind + " action (" + command + ", " + arg + ") reaches entry " + at + " as a card");
            }
        }
    }

    // Every action the cards draw is pressed at the recorder, and an action of the list reaches no entry.
    private static void ToastPressChecks()
    {
        var recorder = new ToastRecorder(("card", UiNotices.CardCommand), ("clear", UiNotices.ClearCommand));
        Check(recorder.Wrong.Count == 0, "toasts press: the card and the clear actions have numbers of their own (" + string.Join("; ", recorder.Wrong) + ")");
        UiWords english = (key, en) => en;
        int drawnCards = 0, states = 0;
        foreach (int count in new[] { 1, 2, 3, 5, 9 })
        {
            UiNoticeCardsModel model = UiSamples.NoticeCards(english, 0, count, false);
            var scene = new UiScene();
            UiNotices.LayCards(scene, model, UiFrame.FullMenu(16f / 9f, "Notices"), true, UiDefaultKeys.Keyboard);
            states++;
            int from = Math.Max(0, count - UiNotices.MostCards);
            var seen = new List<int>();
            for (int i = 0; i < scene.NodeCount; i++)
            {
                UiNode n = scene.Nodes[i];
                // the k-th card drawn is the toast at place from + k in the stack: its entry is that one
                recorder.Press(n.Command, n.Arg, count, from + seen.Count);
                seen.Add(n.Arg);
                drawnCards++;
            }
            Check(seen.Count == count - from && (seen.Count == 0 || (seen[0] == from && seen[seen.Count - 1] == count - 1)),
                "toasts press: with " + count + " toasts the newest " + (count - from) + " are drawn as cards numbered by their entry in the stack (" + string.Join(", ", seen) + ")");
            // the list's Clear all arrives at the stack as a card: it must reach no entry
            recorder.Press(UiNotices.ClearCommand, 0, count, -1);
            recorder.Press(UiNotices.CardCommand, count, count, -1);   // a card past the end: no entry
            recorder.Press(UiNotices.CardCommand, -1, count, -1);
        }
        Check(recorder.Wrong.Count == 0 && drawnCards >= 12 && recorder.Clicked.Count == drawnCards,
            "toasts press: every card drawn in " + states + " states clicks the entry it was drawn for, and clear, a card past the end and a negative one click none (" + drawnCards + " cards; " + string.Join("; ", recorder.Wrong) + ")");
    }

    // The wiring that cannot run without the game, read from the source: the bind shows the kit, the pieces go unseen as the toast arrives, one hold, one line.
    private static void ToastSourceChecks()
    {
        string root = FindRoot();
        string ui = System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts", "Ui");
        string host = File.ReadAllText(System.IO.Path.Combine(ui, "Host", "UiGameHost.cs"));
        string notices = File.ReadAllText(System.IO.Path.Combine(ui, "Shell", "ShellNotices.cs"));
        int install = host.IndexOf("public void Install()", StringComparison.Ordinal);
        int bind = host.IndexOf("UiHostRules.ShowsAtBind(_screen is IUiGameStands, found.gameObject.activeInHierarchy)", StringComparison.Ordinal);
        int watch = host.IndexOf("_watch.Host = this;", StringComparison.Ordinal);
        Check(install >= 0 && watch > install && bind > watch && host.IndexOf("Opened();", bind, StringComparison.Ordinal) > bind,
            "toasts source: the host opens the kit at the bind, after the watcher has its host, for a screen that stands on all the time");
        Check(notices.Contains("class CardsBox : IUiGameScreen, IUiGameStands, IUiGameOffers") && notices.Contains("Kind => UiGameKind.Overlay"),
            "toasts source: the toast cards are an overlay that stands on all the time and offers other mods' children itself");
        Check(notices.Contains("_live.Arrived(newest)") && notices.Contains("new NoticeCardsScreen(found.transform, _conceal)") && !notices.Contains("new UiConceal()"),
            "toasts source: a toast's pieces go unseen the moment the game makes it, in the host's own hold, so switching the cards off gives the game's toast back");
        Check(notices.Contains("Notice check (cards): ") && notices.Contains("the game's own entry hidden in ") && notices.Contains("_cardsSaid") && notices.Contains("UiNoticeRules.Wrong("),
            "toasts source: the first toast drawn as a card writes one line that counts the game's entries hidden");
        Check(!notices.Contains("FindObjects") && !notices.Contains("FindObjectsOfType") && notices.Contains("Every = 0.25f"),
            "toasts source: the cards search nothing over the scene and look at the stack four times a second while it holds a toast");
    }
}
