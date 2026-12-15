using System;
using System.Collections.Generic;
using RealLifeOverhaul.Construction;
using RealLifeOverhaul.Economy.PricePage;
using RealLifeOverhaul.Ui;

// Small faults of the finished features (the list of 15 Dec 2026): each one is held by a rule that fails without its mend, or by the source that carries it. The pieces are called
// from the checks of the feature each belongs to, so the flag of the feature runs them and so does the whole run.
internal static partial class Program
{
    private static string Small50En() => System.IO.File.ReadAllText(System.IO.Path.Combine(DesignLocales, "en.json"));

    private static bool Small50Text(string en, string key, params string[] holes)
    {
        int at = en.IndexOf("\"" + key + "\":", StringComparison.Ordinal);
        if (at < 0)
        {
            return false;
        }
        int end = en.IndexOf('\n', at);
        string line = en.Substring(at, end < 0 ? en.Length - at : end - at);
        foreach (string hole in holes)
        {
            if (!line.Contains("{" + hole + "}"))
            {
                return false;
            }
        }
        return !line.Contains("!") && !line.Contains(";") && !line.Contains("\u2014") && !line.Contains("\u2013") && !line.Contains(" - ");
    }

    // The Guide on the kit keeps a page's filled text only while its facts can live; the apps read by the hour read afresh when opened.
    private static void Small50Guide()
    {
        var cache = new GuideBodyCache();
        bool first = cache.Keep(1, 10, "Guide");
        cache.Add();
        cache.Add();
        cache.Set(0, "Bread costs $2");
        bool kept = !cache.Keep(1, 10, "Guide") && cache.Of(0) == "Bread costs $2" && cache.Count == 2;
        bool nextDay = cache.Keep(1, 11, "Guide") && cache.Count == 0 && cache.Of(0) == null;
        cache.Add();
        cache.Set(0, "Bread costs $3");
        bool opened = cache.Keep(2, 11, "Guide") && cache.Of(0) == null;
        cache.Add();
        cache.Set(0, "x");
        bool language = cache.Keep(2, 11, "Anleitung") && cache.Of(0) == null;
        cache.Add();
        cache.Set(0, "y");
        cache.Drop(0);
        Check(first && kept && nextDay && opened && language && cache.Of(0) == null && cache.Of(-1) == null && cache.Of(5) == null,
            "guide: a page read on one day is read again on the next (its price moved), after any app of the mod was opened and in another language, and kept between those");
        string screen = ModSource(@"Ui\Settings\GuideScreen.cs"), apps = ModSource(@"Core\GameUi\PhoneApps.cs"), view = ModSource(@"Meta\GuideView.cs");
        Check(screen.Contains("_bodies.Keep(GameUi.PhoneApp.OpenCount, Today(), T(\"reallife_guide_app\"))") && screen.Contains("_topics.Clear();") && screen.Contains("_bodies.Of(index)")
              && !screen.Contains("_body[") && apps.Contains("OpenCount++;"),
            "guide: the kit's pages are emptied when the Guide opens, the day turns or the language changes, and no page is kept in a list of the screen's own");
        Check(!view.Contains("_filled") && view.Contains("filled = Guide.Fill(topic.Body())"),
            "guide: the old interface's page fills its facts each time it is read, so it never kept a price");
        foreach (string file in new[] { @"Ui\Work\CampusLive.cs", @"Ui\Work\CareerLive.cs", @"Ui\Work\MarketLive.cs", @"Ui\Work\RolesLive.cs" })
        {
            string live = ModSource(file);
            Check(live.Contains("GameUi.PhoneApp.OpenCount") && live.Contains("if (view.Tab != _readTab)") && live.Contains("_readGeneration = -1;"),
                "work apps: " + file.Substring(file.LastIndexOf('\\') + 1) + " reads the game afresh when the app or a tab is opened, not at the next hour");
        }
        foreach (string file in new[] { @"Ui\Money\BanksLive.cs", @"Ui\Money\FinanceLive.cs", @"Ui\Money\OwnBankLive.cs" })
        {
            Check(ModSource(file).Contains("MoneyStamp.Now + GameUi.PhoneApp.OpenCount"), "money apps: " + file.Substring(file.LastIndexOf('\\') + 1) + " reads the game afresh when the app is opened");
        }
    }

    // A card of facts whose lines outgrow its room scrolls them in a pane of its own, held by the scene, and leaves none out; a card that fits has no pane.
    private static void Small50Cards()
    {
        UiFactLine[] Lines(int n, bool link)
        {
            var lines = new UiFactLine[n + (link ? 1 : 0)];
            for (int i = 0; i < n; i++)
            {
                lines[i] = i % 3 == 0 ? UiFactLine.Row("Row " + i, "Value " + i) : UiFactLine.Say("A sentence of the card that is long enough to run to a second line when the card is as narrow as a side card, number " + i + ".");
            }
            if (link)
            {
                lines[n] = UiFactLine.Go("Open it", 7, 0);
            }
            return lines;
        }
        UiFactCardModel Card(int n, bool link) => new UiFactCardModel { Title = "A long card", Chip = "State", Lines = Lines(n, link) };
        var scene = new UiScene();
        scene.Begin("cards", 800f, 600f, true);
        UiFactCard.ResetLeftOut();
        UiFactCard.Lay(scene, UiAt.Screen, Card(3, false), 0f, 0f, 320f, 400f, UiDefaultKeys.Keyboard, true);
        bool fits = UiFactCard.Scrolled == 0 && UiFactCard.LeftOut == 0 && scene.ClipCount == 0;
        scene.Begin("cards", 800f, 600f, true);
        UiFactCard.ResetLeftOut();
        float height = UiFactCard.Lay(scene, UiAt.Screen, Card(14, true), 0f, 0f, 320f, 240f, UiDefaultKeys.Keyboard, true);
        bool scrolls = UiFactCard.Scrolled == 1 && UiFactCard.LeftOut == 0 && scene.ClipCount == 1 && scene.Clips[0].Pane == 1 && scene.Clips[0].ContentHeight > scene.Clips[0].H + 40f
                       && scene.Clips[0].Offset == 0f && height <= 240f + 0.5f && scene.ThumbCount == 1 && scene.ListCount == 1 && scene.Lists[0].Count >= 1;
        bool stops = true;
        for (int i = 0; i < scene.NodeCount; i++)
        {
            stops &= scene.Nodes[i].Clip == 0 && scene.Nodes[i].List == 0;
        }
        scene.Panes.Set(1, 90f);
        scene.Begin("cards", 800f, 600f, true);
        UiFactCard.ResetLeftOut();
        UiFactCard.Lay(scene, UiAt.Screen, Card(14, true), 0f, 0f, 320f, 240f, UiDefaultKeys.Keyboard, true);
        bool kept = scene.Clips[0].Offset == 90f;
        scene.Panes.Set(1, 100000f);
        scene.Begin("cards", 800f, 600f, true);
        UiFactCard.Lay(scene, UiAt.Screen, Card(14, true), 0f, 0f, 320f, 240f, UiDefaultKeys.Keyboard, true);
        bool clamped = scene.Clips[0].Offset > 0f && scene.Clips[0].Offset <= scene.Clips[0].ContentHeight - scene.Clips[0].H + 0.01f;
        scene.Begin("other", 800f, 600f, true);
        UiFactCard.Lay(scene, UiAt.Screen, Card(14, true), 0f, 0f, 320f, 240f, UiDefaultKeys.Keyboard, true);
        bool another = scene.Clips[0].Offset == 0f;
        scene.Begin("other", 800f, 600f, true);
        UiFactCard.ResetLeftOut();
        UiFactCard.Lay(scene, UiAt.Screen, Card(14, false), 0f, 0f, 320f, 40f, UiDefaultKeys.Keyboard, true);
        bool none = UiFactCard.LeftOut > 0 && UiFactCard.Scrolled == 0;   // no room for a line at all: said, not silent (the check below fails the page)
        Check(fits && scrolls && stops && kept && clamped && another && none,
            "cards: lines that fit stand whole with no pane; lines that outgrow their room scroll in one, left out by none, held across layouts, clamped, let go with the screen, and a card with no room at all is counted");
        string host = ModSource(@"Ui\UiHost.cs"), card = ModSource(@"Ui\UiFactCard.cs");
        Check(host.Contains("ScrollPane(clip, -notches * UiTokens.S16)") && host.Contains("!RevealChoice(n.List, n.Index) && !RevealPane(node)") && card.Contains("Pane(s, on, c, x0, cy, iw, room);"),
            "cards: the host scrolls a pane by the wheel, a drag or the thumb and brings a target of one into view for the pad; the card no longer stops at the first line that does not fit");
        Small50CardFocus(Card, host);
    }

    // The keys and the pad in such a card: they come into it though its one link lies below what it shows, the host scrolls to it, the step past its last target scrolls on to the card's end before
    // it leaves, a press never lands on what is out of sight, and a card of facts alone is one stop that up and down scroll.
    private static void Small50CardFocus(Func<int, bool, UiFactCardModel> card, string host)
    {
        var s = new UiScene();
        void Lay(bool link, float offset)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                s.Begin("focus", 800f, 600f, true);
                int face = UiDraw.Box(s, UiAt.Screen, 0f, 0f, 320f, 40f, UiRole.Tile, UiRole.None, UiTokens.RadiusLarge);
                UiDraw.Node(s, UiAt.Screen, 0f, 0f, 320f, 40f, 5, 0, face);
                UiFactCard.Lay(s, UiAt.Screen, card(14, link), 0f, 60f, 320f, 240f, UiDefaultKeys.Keyboard, true);
                int under = UiDraw.Box(s, UiAt.Screen, 0f, 320f, 320f, 40f, UiRole.Tile, UiRole.None, UiTokens.RadiusLarge);
                UiDraw.Node(s, UiAt.Screen, 0f, 320f, 320f, 40f, 6, 0, under);
                s.Panes.Set(1, offset);   // the second laying stands at it
            }
        }
        Lay(true, 0f);
        int above = s.FindNode(5, 0), link1 = s.FindNode(7, 0), below = s.FindNode(6, 0);
        UiClip c = s.Clips[0];
        bool hidden = s.Nodes[link1].Y > c.H && UiFocusRules.PaneHides(s, link1) && !UiFocusRules.PaneHides(s, above);
        bool into = UiFocusRules.Unreached(s, out string missed) == 0 && UiFocusRules.Next(s, above, 0, 1) == link1 && UiFocusRules.Next(s, below, 0, -1) == link1;
        Lay(true, c.ContentHeight);
        float end = s.Clips[0].Offset;
        bool atEnd = !UiFocusRules.PaneHides(s, link1) && UiFocusRules.PaneMore(s, link1, 1) < 0 && UiFocusRules.PaneMore(s, link1, -1) == 0 && UiFocusRules.Next(s, link1, 0, 1) == below
                     && UiFocusRules.Next(s, link1, 0, -1) == above;
        Check(hidden && into && atEnd && end > 0f,
            "cards: the pad comes into a scrolling card from above and from below though its link is out of view, up at its first target scrolls back to its top, and at its end the step leaves it (" + missed + ")");
        Lay(false, 0f);
        int stop = s.FindNode(UiFactCard.PaneStop, 1);
        bool one = stop >= 0 && s.NodeCount == 3 && s.Nodes[stop].H == s.Clips[0].H && !UiFocusRules.PaneHides(s, stop) && UiFocusRules.Next(s, above, 0, 1) == stop
                   && UiFocusRules.PaneMore(s, stop, 1) == 0 && UiFocusRules.PaneMore(s, stop, -1) < 0 && UiFocusRules.Unreached(s, out missed) == 0;
        Lay(false, 90f);
        bool moved = s.Nodes[stop].Y == 90f && !UiFocusRules.PaneHides(s, stop) && UiFocusRules.PaneMore(s, stop, 1) == 0 && UiFocusRules.PaneMore(s, stop, -1) == 0;
        Lay(false, c.ContentHeight);
        bool last = UiFocusRules.PaneMore(s, stop, 1) < 0 && UiFocusRules.Next(s, stop, 0, 1) == below && UiFocusRules.PaneMore(s, above, 1) < 0;
        Check(one && moved && last, "cards: a scrolling card of facts alone is one stop over the lines it shows, up and down scroll them, and at its end the step leaves it");
        Check(host.Contains("if (pane >= 0 && ScrollPane(pane, dy * UiTokens.S16))") && host.Contains("if (UiFocusRules.PaneHides(_scene, _view.Focus))") && host.Contains("if (n.Command == UiFactCard.PaneStop)")
              && ModSource(@"Ui\UiView.Focus.cs").Contains("if (UiFocusRules.PaneHides(_scene, node))"),
            "cards: the host scrolls such a card by the step before it moves the focus, presses nothing that is out of sight, and rings the card's lines when the target is scrolled past");
    }

    // A parent with no partner is offered the bus: the home is the one the player has when none was moved into together.
    private static void Small50School()
    {
        string game = ModSource(@"Family\SchoolRideGame.cs");
        Check(game.Contains("private static void HomeAddress(out string street, out int number)") && game.Contains("FamilyPlaces.Home()") && game.Contains("float measured = Measure();")
              && game.Contains("HomeAddress(out string street, out int number);") && !game.Contains("Measure(s.HomeStreet"),
            "school ride: the bus stop is measured from the home the player has when no home was stored by moving in together, for the bus and for the Hamptons' wording alike");
        Check(game.Contains("_street != street || _number != number") && game.Contains("_street = street;") && !game.Contains("_street != s.HomeStreet"),
            "school ride: the day's bus answer is keyed on the address it was measured from, so a home bought, rented or sold in the day is measured again");
        string home = ModSource(@"Family\FamilyPlaces.cs");
        Check(home.Contains("public static BuildingRegistration Home()") && home.Contains("!string.IsNullOrEmpty(s.HomeStreet)") && home.Contains("return first;"),
            "school ride: the player's home is found with or without a stored address (the first home rented), the one the fallback reads");
    }

    private static void Small50Roof()
    {
        string pages = ModSource(@"Garage\GarageShop.Pages.cs"), en = Small50En();
        Check(pages.Contains("RoofCargoGame.On ? GarageText.T(\"reallife_garage_roof_detail\"") && pages.Contains("\"reallife_garage_roof_detail_off\", \"total\", RoofCargoRules.Room(room, false)")
              && Small50Text(en, "reallife_garage_roof_detail_off", "total"),
            "roof cargo: a fitted box's row says what the car has now, as the Figures page counts it: no extra room while the option gives none");
    }

    private static void Small50Flights()
    {
        string flights = ModSource(@"Travel\Holidays.Flights.cs");
        Check(flights.Contains("Contact agent = Settings.PhoneContacts ? TravelPhone.Agent : null;"),
            "flights: the travel agent's words go to the contact only while phone contacts are on, else as a notice");
    }

    private static void Small50Pocket()
    {
        string points = ModSource(@"Economy\Pocket\Atm\AtmPoints.cs"), machines = ModSource(@"Economy\Pocket\PocketDirector.Machines.cs");
        Check(points.Contains("public void Complete()") && points.Contains("Search(int.MaxValue);") && points.Contains("private void Search(int most = AtmCatalogue.PerTick)")
              && points.Contains("looked < most && _next < buildings.Length") && machines.Contains("_atms?.Complete();") && machines.Contains("_atms.Complete();   // a press"),
            "pocket: the nearest machine and a stall's refusal read the rest of the city's list at once before saying there is no bank (a press, once), the quiet reading keeps its pace");
        Check(points.Split(new[] { "                Search();" }, StringSplitOptions.None).Length - 1 == 2 && !machines.Contains("Survey();   // where the machines belong is settled from the city's list whatever the player is doing\r\n                    _atms.Complete()"),
            "pocket: the once a second looks (the quiet survey and the walk) keep the pace of a hundred and fifty buildings; the whole reading is for a press only");
    }

    private static void Small50Holding()
    {
        string acquire = ModSource(@"Economy\Holding\HoldingDirector.Acquire.cs"), tests = ModSource(@"Economy\Holding\HoldingDirector.Tests.cs"), en = Small50En();
        Check(acquire.Contains("Num(blocked != null ? blocked.Rest : 0)") && !acquire.Contains("HoldingGame.Data(\"days\", Num(0)"),
            "holding: a blocked join says the days the company that rests has left, never none");
        Check(tests.Contains("bool began = false, was = f.Strained;") && tests.Contains("reallife_hold_test_strained_already") && tests.Contains("reallife_hold_test_strained_not")
              && Small50Text(en, "reallife_hold_test_strained_already", "days", "pool") && Small50Text(en, "reallife_hold_test_strained_not", "days", "pool"),
            "holding: the strain test says what the days did (strained, strained already, or not strained), not what was hoped");
    }

    private static void Small50PricePage()
    {
        bool moves = true;
        for (int cents = (int)Math.Round(PricePageRules.TrialFloor * 100f); cents <= 100000; cents++)
        {
            float lowest = cents / 100f, under = PricePageRules.TrialPrice(lowest);
            moves &= under >= 0f && PricePageRules.Differs(lowest, under) && under < lowest;
        }
        Check(moves && PricePageRules.TrialPrice(0.01f) < 0f && PricePageRules.TrialPrice(float.NaN) < 0f,
            "price page: the test's price under the lowest always moves the game's lowest by more than the least change, so a business that takes part is seen to");
        string game = ModSource(@"Economy\PricePage\PricePageGame.cs"), test = ModSource(@"Economy\PricePage\PricePageTest.cs");
        Check(game.Contains("&& !reg.temporarilyClosed && !string.IsNullOrEmpty(reg.BusinessName)") && game.Contains("internal bool Moved => PricePageRules.Differs(Before, Held);")
              && game.Contains("internal bool Right => Moved &&") && game.Contains("result.Before = lowest;") && test.Contains("so this business takes no part and nothing was proved"),
            "price page: a business closed for the day is left out of the test, and a test where the game's lowest did not move fails and says so");
    }

    private static void Small50Exchange()
    {
        string tests = ModSource(@"Exchange\ExchangeDirector.Tests.cs");
        Check(tests.Contains("ExchangeText.T(\"reallife_xh_go_none\", \"address\", HouseName())") && tests.Contains("bool housed = _office.Building != null;")
              && tests.Contains("no building holds the Exchange House"),
            "exchange house: the go test gives the app's reason when the game would not take the destination, and the building's only when there is none");
    }

    private static void Small50Partners()
    {
        string tests = ModSource(@"Tech\TechDirector.PartnerTests.cs");
        Check(tests.Contains("PartnerApproach waiting = done ? _partners.ApproachOf(p.Place) : null;") && tests.Contains("_partners.Approaches.Remove(waiting);"),
            "partners: a partner that waited at the desk for the product the test signs is answered by the deal, not left beside it in the file");
    }

    private static void Small50Absorb()
    {
        string tests = ModSource(@"Construction\ConstructionDirector.AbsorbTests.cs");
        Check(tests.Contains("rivalsQuote == Field() &&") && !tests.Contains("RivalCount - FirmCount() - 1"),
            "absorb: the firm test expects a quote from every independent builder, leaving out the firms and the builders another builder owns");
    }

    private static void Small50Campus()
    {
        string panel = ModSource(@"Core\GameUi\DoorPanel.cs"), fixture = ModSource(@"Schools\SchoolsDirector.Fixture.cs");
        Check(panel.Contains("string.IsNullOrEmpty(words) ? string.Empty : words + \": \"") && !panel.Contains("(what != null ? what() : string.Empty) + \": \""),
            "door panel: a panel shown with no words writes no doubled colon in its check line");
        string live = ModSource(@"Ui\Work\CampusLive.cs"), director = ModSource(@"Schools\SchoolsDirector.cs");
        Check(live.Contains("SchoolsDirector.Revision") && live.Contains("Settings.Schools ? 1 : 0") && director.Contains("public static int Revision { get; private set; }")
              && MethodText(director, "private static void Written()").Contains("Revision++;"),
            "campus: a school named or sold, a trust's change of the record or the option switched is read afresh, not at the next hour");
        Check(fixture.Contains("int sp = (_testSport + 1 + k) % SportRules.SportCount;") && fixture.Contains("_testSport = (int)sport;"),
            "schools: each press of the match test starts with the other sport, so basketball can be tried as well as soccer");
        Check(fixture.Contains("int before = _talk;") && fixture.Contains("_talk = before;   // the talk counts only for a half that is played"),
            "schools: a half-time talk is kept only when the second half can be played; when the game's panel is busy the talk is put back");
    }

    private static void Small50Net()
    {
        string view = ModSource(@"Utilities\Lines\LineMarketDirector.View.cs"), en = Small50En();
        Check(view.Contains("if (RowBox(id, box))") && view.Contains("!Settings.UtilitiesLineMarket") && view.Contains("box.Notes.Add(UtilitiesText.T(\"reallife_net_lines_box_off\"));   // old rows")
              && view.Contains("private bool RowBox(string id, LineBoxView box)") && Small50Text(en, "reallife_net_lines_box_off"),
            "net tenders: a picked row says on both interfaces that no new tender will come when the option is off, as the empty tab does");
    }

    // The land of a run says how high one may build; the Rivals tab keeps the talks where it is seen; a child's first week bills nothing; the parks wait for the records.
    private static void Small50Construction()
    {
        foreach (string file in new[] { @"Construction\ConstructionApp.Land.cs", @"Construction\Live\ConstructionLive.Land.cs" })
        {
            string land = ModSource(file);
            int run = land.IndexOf("void WriteRun(", StringComparison.Ordinal), note = land.IndexOf("reallife_bld_land_run_note", run, StringComparison.Ordinal);
            Check(run > 0 && note > run && land.Substring(run, note - run).Contains("ZoneRow(box, first.Id);"),
                "land: " + file.Substring(file.LastIndexOf('\\') + 1) + " names the height zone on the page of a run of free spaces, as an owned lot's page does");
        }
        string zone = ModSource(@"Construction\ConstructionDirector.Asks.cs");
        Check(zone.Contains("!Down(\"LotZone\") && ConstructionBridges.LotZone != null"), "land: the zone words come from the same bridge, which answers none with the height limits' option off");
        string rivals = ModSource(@"Construction\Live\ConstructionLive.Rivals.cs");
        int page = rivals.IndexOf("private void WriteRival(", StringComparison.Ordinal), absorb = rivals.IndexOf("private void WriteAbsorb(", StringComparison.Ordinal);
        Check(page > 0 && absorb > page && rivals.Substring(page, absorb - page).Contains("Director.TalkWords()") && !rivals.Substring(absorb).Contains("Director.TalkWords()"),
            "rivals: the talks are said on the page of every builder shown beside the table, so the first builder's preview no longer hides them");
        string tests = ModSource(@"Construction\ConstructionDirector.AbsorbTests.cs");
        Check(tests.Contains("_quotes[r].Price == AbsorbRules.ArmPrice(project.Estimate, special)") && !tests.Contains("Owner(cheapest) == 0"),
            "absorb: the buying test takes the bought builder's own quote at cost into account, so it can pass once a builder is owned");
        bool atCost = AbsorbRules.ArmPrice(1000000L, true) <= AbsorbRules.ArmPrice(1000000L, false) && AbsorbRules.ArmPrice(1000000L, false) > 0L;
        Check(atCost, "absorb: a firm's quote at cost is a price, and at least as cheap for its own speciality");
    }

    private static void Small50Family()
    {
        string kids = ModSource(@"Family\Children.cs"), calendar = ModSource(@"Wiring\Wiring.CalendarPeople.cs");
        Check(kids.Contains("if (s.LastWeekDay <= 0)") && kids.Contains("s.LastWeekDay = day;   // no week begun yet") && kids.Contains("else if (day - s.LastWeekDay >= 7)"),
            "children: with no week begun the first midnight with a child begins it and bills nothing; a save with a week begun bills as before");
        Check(calendar.Contains("(s.LastWeekDay > 0 ? s.LastWeekDay : today + 1) + 7"), "children: the Planner's row for the week's bill counts from the day the week begins");
    }

    private static void Small50Amenity()
    {
        string director = ModSource(@"Amenities\AmenityDirector.cs");
        Check(director.Contains("return Look(true) || ++_loadTries >= LoadTries;") && director.Contains("private bool Look(bool atLoad)") && director.Contains("return false;   // the claims cannot be read yet")
              && director.Contains("private const int LoadTries = 4;"),
            "amenities: the first look is not done while the building records are not read, and is asked again behind the next loading screens, four at most");
    }
}
