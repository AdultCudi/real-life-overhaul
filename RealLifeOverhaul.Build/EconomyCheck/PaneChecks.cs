using System;
using RealLifeOverhaul.Ui;

// Cards that scroll what they cannot show (Ui/UiPaneRows): the money pages' cards (UtilitiesFace.Card), which left out the lines that did not fit (the Banks page showed two of six cash
// movements), and the work apps' scrolling panel, whose steppers the pad could not follow.
internal static partial class Program
{
    private const int PaneSwitch = 21, PaneLess = 22, PaneMore = 23, PaneAct = 24;

    private static void PaneChecks()
    {
        PaneCards();
        PaneLinks();
    }

    private static UtilitiesCard PaneCard(int lines, int steps, bool hasSwitch, int actions)
    {
        var c = new UtilitiesCard { Title = "Cash movements", Lines = new UtilitiesLine[lines], Steps = new UtilitiesStep[steps], SwitchLabel = hasSwitch ? "Pay by itself" : null,
            Actions = new UiActionModel[actions] };
        for (int i = 0; i < lines; i++)
        {
            c.Lines[i] = new UtilitiesLine { Label = "Day " + (289 - i) + ": drawn on a card", Value = "$" + (i + 1) * 25, Ink = UiRole.Text };
        }
        for (int i = 0; i < steps; i++)
        {
            c.Steps[i] = new UtilitiesStep { Label = "Amount " + i, Value = "$" + (i + 1) * 100, CanLess = true, CanMore = true };
        }
        for (int i = 0; i < actions; i++)
        {
            c.Actions[i] = new UiActionModel { Label = "Do it", Command = PaneAct + i };
        }
        return c;
    }

    private static float PaneLay(UiScene s, UtilitiesCard c, float limit)
    {
        s.Begin("panes", 900f, 700f, true);
        UiFactCard.ResetLeftOut();
        int face = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 360f, 40f, UiRole.Tile, UiRole.None, UiTokens.RadiusLarge);
        UiDraw.Node(s, UiAt.Screen, 0f, 0f, 360f, 40f, 5, 0, face);
        float used = UtilitiesFace.Card(s, UiAt.Screen, c, 0f, 60f, 360f, limit, PaneSwitch, PaneLess, PaneMore, UiDefaultKeys.Keyboard, true, true);
        int under = UiDraw.Box(s, UiAt.Screen, 0f, 60f + limit + 20f, 360f, 40f, UiRole.Tile, UiRole.None, UiTokens.RadiusLarge);
        UiDraw.Node(s, UiAt.Screen, 0f, 60f + limit + 20f, 360f, 40f, 6, 0, under);
        return used;
    }

    private static void PaneCards()
    {
        var s = new UiScene();
        PaneLay(s, PaneCard(3, 0, true, 1), 400f);
        bool whole = s.ClipCount == 0 && UiFactCard.LeftOut == 0;
        // Six movements in the room of two: every line is laid, in a region that scrolls, and the card takes no more than it was given.
        float used = PaneLay(s, PaneCard(6, 0, false, 0), 120f);
        bool six = s.ClipCount == 1 && s.Clips[0].Pane == 1 && s.Clips[0].ContentHeight > s.Clips[0].H && s.ThumbCount == 1 && UiFactCard.LeftOut == 0 && used <= 120.5f
                   && s.Clips[0].Y >= 60f && s.Clips[0].Y + s.Clips[0].H <= 180.5f;
        int said = 0;
        for (int i = 0; i < s.ItemCount; i++)
        {
            said += s.Items[i].Text != null && s.Items[i].Text.StartsWith("Day 28", StringComparison.Ordinal) ? 1 : 0;
        }
        int stop = s.FindNode(UiFactCard.PaneStop, 1), above = s.FindNode(5, 0), below = s.FindNode(6, 0);
        bool one = stop >= 0 && UiFocusRules.Next(s, above, 0, 1) == stop && UiFocusRules.Next(s, below, 0, -1) == stop && UiFocusRules.PaneMore(s, stop, 1) == 0
                   && UiFocusRules.Unreached(s, out _) == 0;
        // With a switch, two amounts and a button: the button stands at the foot outside the region, the rest in it, and the keys reach all of it.
        PaneLay(s, PaneCard(6, 2, true, 1), 260f);
        int act = s.FindNode(PaneAct, 0), turn = s.FindNode(PaneSwitch, 0);
        bool foot = act >= 0 && s.Nodes[act].Clip < 0 && s.Nodes[act].Y + s.Nodes[act].H <= 320.5f && turn >= 0 && s.Nodes[turn].Clip == 0 && s.Nodes[turn].List == 0
                    && UiFocusRules.Unreached(s, out _) == 0 && UiFactCard.LeftOut == 0;
        // No room for a line at all is said, so the screens check names the page.
        PaneLay(s, PaneCard(6, 0, false, 0), 56f);
        bool none = UiFactCard.LeftOut == 6 && s.ClipCount == 0;
        Check(whole && six && said == 6 && one && foot && none,
            "money cards: a card that fits has no region, one that does not scrolls all it holds between its title and its buttons and leaves no line out, the keys reach every control of it, and one with "
            + "no room at all is counted (whole " + whole + ", six " + six + " with " + said + " said, one stop " + one + ", foot " + foot + ", none " + none + ")");
        // A value too long for the right of its label (a leased line with the one that follows it) stands whole under the label, the next line clear below it.
        var lease = new UtilitiesCard
        {
            Title = "Selftest Datacentre",
            Lines = new[]
            {
                new UtilitiesLine { Label = "Leased line", Value = "5 Gbps, $10,000 a month. 400 Gbit, live on day 55, $400,000 a month" },
                new UtilitiesLine { Label = "A month", Value = "$12,345" }
            }
        };
        PaneLay(s, lease, 400f);
        int named = -1, told = -1, next = -1;
        for (int i = 0; i < s.ItemCount; i++)
        {
            string text = s.Items[i].Text;
            named = text == "Leased line" ? i : named;
            told = text == lease.Lines[0].Value ? i : told;
            next = text == "$12,345" ? i : next;
        }
        bool wraps = named >= 0 && told >= 0 && next >= 0 && (s.Items[told].Flags & UiFlags.Wrap) != 0 && (s.Items[told].Flags & UiFlags.Truncate) == 0
                     && s.Items[told].Y >= s.Items[named].Y + UiTokens.S4 && s.Items[next].Y >= s.Items[told].Y + UiTextRules.WrappedHeight(lease.Lines[0].Value, UiStyle.Body, 328f, 3) - 0.5f
                     && (s.Items[next].Flags & UiFlags.Right) != 0;
        Check(wraps, "money cards: a value longer than the right of its row stands under its label, wrapped and whole, and a short one stays beside its own");
        // The place the screens check reads: the Banks page with cash on, whose movements stood cut.
        Check(ModSource(@"Ui\Money\UtilitiesFace.Card.cs").Contains("UiPaneRows.Open(s, on, c.Title") && !ModSource(@"Ui\Money\UtilitiesFace.Card.cs").Contains("if (cy + h > foot)"),
            "money cards: no line of a card is dropped where it stops fitting");
    }

    // A region's controls as rows: two steppers one above the other and a wide button under them, as a school's settings stand.
    private static void PaneLinks()
    {
        var s = new UiScene();
        s.Begin("rows", 900f, 700f, true);
        UiPaneRows.Pane p = UiPaneRows.Open(s, UiAt.Screen, "rows", 0f, 100f, 400f, 90f, 160f);
        int[] n = new int[5];
        for (int i = 0; i < 4; i++)
        {
            float x = 260f + (i % 2) * 40f, y = (i / 2) * 50f;
            n[i] = UiDraw.Node(s, p.At, x, y, 32f, 32f, i % 2 == 0 ? PaneLess : PaneMore, i / 2, -1);
        }
        n[4] = UiDraw.Node(s, p.At, 8f, 110f, 380f, 40f, PaneAct, 0, -1);
        UiPaneRows.Close(s, UiAt.Screen, p);
        bool along = UiFocusRules.Next(s, n[0], 1, 0) == n[1] && UiFocusRules.Next(s, n[1], -1, 0) == n[0] && UiFocusRules.Next(s, n[2], 1, 0) == n[3];
        bool down = UiFocusRules.Next(s, n[0], 0, 1) == n[2] && UiFocusRules.Next(s, n[1], 0, 1) == n[3] && UiFocusRules.Next(s, n[3], 0, 1) == n[4] && UiFocusRules.Next(s, n[4], 0, -1) == n[2]
                    && UiFocusRules.Next(s, n[3], 0, -1) == n[1];
        bool rows = s.ListCount == 1 && s.Lists[0].Count == 3 && s.Nodes[n[3]].Index == 1 && s.Nodes[n[4]].Index == 2;
        Check(along && down && rows, "scrolling regions: the controls are rows of one list, left and right go along a row and up and down keep the place (along " + along + ", down " + down + ", rows " + rows + ")");
        // A target below the region, as a page's own buttons are: from a control the region holds out of view the way down is still the way down.
        s.Begin("under", 900f, 700f, true);
        p = UiPaneRows.Open(s, UiAt.Screen, "under", 0f, 100f, 400f, 90f, 400f);
        int last = UiDraw.Node(s, p.At, 8f, 350f, 380f, 40f, PaneAct, 0, -1);
        UiPaneRows.Close(s, UiAt.Screen, p);
        int under = UiDraw.Node(s, UiAt.Screen, 0f, 210f, 380f, 40f, 6, 0, -1);
        Check(UiFocusRules.Next(s, last, 0, 1) == under, "scrolling regions: the step down from its last control, which the region still holds out of view, goes to what stands under the region");
        Check(ModSource(@"Ui\Work\WorkPanel.cs").Contains("UiPaneRows.Rows(s, clip, before);") && ModSource(@"Ui\UiFocusRules.cs").Contains("fy = InPane(s, from, fy, fh);"),
            "scrolling regions: the work apps' panel and the money cards share the one region, and the focus rules place a control of it where the player sees it");
    }
}
