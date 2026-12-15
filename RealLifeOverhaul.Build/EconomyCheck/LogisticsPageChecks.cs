using System;
using System.Collections.Generic;

// A player, Logistics Managers tab of the game's own BizMan: "I cannot find where to set a second run". The departures (first run, runs a day, hours between
// runs) and Send now of delivery trips were on the RLO interface's route page only, so the game's own page, the old interface, had no way to set them.
// Now TripsPage puts a Departures button on the game's page that lists them; the checks read the sources, since the page is the game's own.
internal static partial class Program
{
    private static void LogisticsPage()
    {
        string page = ModSource(@"Economy\Logistics\TripsPage.cs"), director = ModSource(@"Economy\Logistics\LogisticsDirector.cs"), kit = ModSource(@"Ui\BizMan\Ops\BizManScreen.Trips.cs");
        string contract = ModSource(@"Core\GameContract.Logistics.cs"), managers = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs");
        Check(OldPageBuildsDepartures(page, director, contract),
            "trips page: the game's own Logistics Managers page gets a Departures button that lists the first run, the runs a day, the hours between runs and Send now, set through the director's own calls");
        Check(!OldPageBuildsDepartures(page.Replace("\"reallife_trips_first\"", "\"x\""), director, contract), "trips page: a page that lacks the first run's row is found");
        Check(!OldPageBuildsDepartures(page.Replace("trips.SetTimes(plan, first, runs, gap)", "trips.Nothing()"), director, contract), "trips page: a page that does not set the times through the director is found");
        Check(!OldPageBuildsDepartures(page, director.Replace("TripsPage.Keep(trips)", "TripsPage.Nothing()"), contract), "trips page: a director that never puts the button on the game's page is found");
        Check(!OldPageBuildsDepartures(page.Replace("LogisticsDirector.Instance.SendNowOnce(id)", "0"), director, contract), "trips page: a Send now that does not run the director's send is found");
        Check(!OldPageBuildsDepartures(page, director, contract.Replace("showWarehouseButton", "x")), "trips page: a contract without the game's Show warehouse button is found");
        // Both interfaces send and test the same way.
        Check(kit.Contains("SendNowOnce(id)") && managers.Contains("Economy.LogisticsGame.CanSendNow(route)") && page.Contains("LogisticsGame.CanSendNow(plan)"),
            "trips page: both interfaces run Send now through the director's SendNowOnce and test it with LogisticsGame.CanSendNow");
        // Shown only while the routes run as trips, as the kit shows its rows.
        Check(page.Contains("bool show = wanted && Chosen() != null") && director.Contains("TripsPage.Keep(false)"), "trips page: the button stands only while the routes run as delivery trips");
        string docs = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\delivery-trips.md")));
        Dictionary<string, string> en = LocaleFile("en");
        string guide = en.TryGetValue("reallife_guide_trips", out string g) ? g : string.Empty;
        Check(docs.Contains("TripsPage") && docs.Contains("game's own interface") && guide.Contains("<b>Departures</b>") && guide.Contains("RLO interface") && guide.Contains("game's own interface"),
            "trips page: the Guide and the feature's page say where the departures are in both interfaces");
        Check(WhatsNewHas(en, "the departures and Send now of delivery trips are on the game's own Logistics Managers page too")
              && WhatsNewHas(en, "every stop of a route in BizMan has its Remove button again in the RLO interface")
              && WhatsNewHas(en, "the mouse wheel moved the list of goods at a supplier the wrong way in the RLO interface"),
            "trips page: What's new says the three fixes in English");
        LogisticsPageSecond();
    }

    // A player: "the interface crashed as I looked at my logistics manager" (the factories tab, an old save), "the Departures button is overlapped by Add new destination",
    // and "product names do not appear" in a route's goods table. The kit's route page held the game's list entries of its last build and asked one for a component
    // after the game had laid the list again; the Departures button was placed once, before the page had laid its buttons out; and a stop the game holds collapsed
    // has no live rows to read the names from.
    private static void LogisticsPageSecond()
    {
        string page = ModSource(@"Economy\Logistics\TripsPage.cs"), managers = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs");
        // The place: in the clear gap between the two buttons' edges, never across the second one.
        Check(RealLifeOverhaul.Economy.TripRules.DeparturesFit(1020f, 1340f, 1f, 16f, 180f, 300f, out float w1, out float c1) && Math.Abs(w1 - 288f) < 0.01f && Math.Abs(c1 - 1180f) < 0.01f,
            "departures button: between a Show button ending at 1020 and an Add button starting at 1340 it is 288 wide and centred at 1180");
        Check(!RealLifeOverhaul.Economy.TripRules.DeparturesFit(1020f, 1172f, 1f, 16f, 180f, 300f, out _, out _),
            "departures button: a wider Add button leaves no room (the gap is 152), so it stands under Show warehouse instead of across Add new destination");
        Check(RealLifeOverhaul.Economy.TripRules.DeparturesFit(1000f, 2000f, 2f, 16f, 180f, 300f, out float w2, out float c2) && Math.Abs(w2 - 300f) < 0.01f && Math.Abs(c2 - 1500f) < 0.01f,
            "departures button: on a page scaled twice its width is as wide as Show warehouse and its gap is read in the page's own units");
        bool clear = true;
        for (float addLeft = 1030f; addLeft < 1800f; addLeft += 7f)
        {
            if (RealLifeOverhaul.Economy.TripRules.DeparturesFit(1020f, addLeft, 1f, 16f, 180f, 300f, out float w, out float c))
            {
                clear &= c - w / 2f >= 1020f + 16f - 0.01f && c + w / 2f <= addLeft - 16f + 0.01f;
            }
        }
        Check(clear, "departures button: wherever it fits it lies inside the gap with its margin on both sides");
        string place = MemberText(page, "private static void Place(");
        string make = MemberText(page, "private static void Make()");
        Check(page.Contains("bool show = wanted && Chosen() != null && Placed();") && make != null && !make.Contains("Place(") && page.Contains("activeInHierarchy") && place.Contains("TripRules.DeparturesFit("),
            "departures button: it is placed when the page is on screen and its buttons are laid out, and again when they move, not once when the page is built");
        Check(!place.Contains("add.position.x") && !place.Contains("(show.position + add.position) / 2f"), "departures button: its place is not worked out from the two buttons' centres");
        // The list window stands on the HUD, which the phone's full menu (where the game's page is) hides: it must be moved to the menu's canvas.
        string fill = MemberText(page, "private static void Fill(int page)"), stand = MemberText(page, "private static void Stand()"), closed = MemberText(page, "private static void Closed()");
        Check(fill != null && stand != null && closed != null && fill.IndexOf("Stand();", StringComparison.Ordinal) > 0
              && fill.IndexOf("Stand();", StringComparison.Ordinal) < fill.IndexOf("list.Open(OnPick, OnClosed)", StringComparison.Ordinal)
              && stand.Contains("uis.fullMenu.canvasGroup.transform") && stand.Contains("FullMenu.IsOpen") && closed.Contains("Window.Home()"),
            "departures list: opened from the game's page (in the full menu, which hides the HUD) the window stands on the menu's canvas and goes back to the HUD on close");
        // On the menu's canvas it goes with the menu: closed by the menu's own event, by a page that shows another route, and by a page that is given up.
        string hear = MemberText(page, "private static void Hear(bool on)"), toggled = MemberText(page, "private static void MenuToggled(bool open)"), keep = MemberText(page, "public static void Keep(bool wanted)");
        string remove = MemberText(page, "private static void Remove()"), end = MemberText(page, "public static void End()");
        Check(stand.Contains("Hear(menu != null)") && closed.Contains("Hear(false)") && end.Contains("Hear(false)") && hear.Contains("GlobalEvents.onFullMenuToggle += _menuToggled")
              && hear.Contains("GlobalEvents.onFullMenuToggle -= _menuToggled") && toggled.Contains("Window.Close()"),
            "departures list: the window closes the moment the full menu does, and listens to it only while it stands on it");
        Check(keep.Contains("Chosen().id != _route") && remove.Contains("Window.Close()"),
            "departures list: the window closes when the page shows another route than the one it sets, and when the page is given up");
        // The kit's held entries.
        string chosen = MemberText(managers, "private LogisticsManagerPlan ChosenRoute()"), price = MemberText(managers, "private PricingManagerPlan ChosenPricePlan()");
        Check(managers.Contains("private ReorderableListItem PlanAt(int index) =>") && managers.Contains("_plans[index] != null") && chosen != null && chosen.Contains("PlanAt(chosen)") && price != null && price.Contains("PlanAt(chosen)"),
            "route page: the entry of the chosen route is looked at for being destroyed before it is asked for its plan");
        Check(!managers.Contains("_plans[chosen]") && !managers.Contains("_plans[to]") && !managers.Contains("= _plans[index];"),
            "route page: no plan's entry of the last build is used without PlanAt, so a list the game laid again cannot throw in the screen's check for a change");
        // The goods of a stop the game holds collapsed.
        string stops = MemberText(managers, "private void Stops(");
        Check(stops != null && stops.Contains("stop.isUiCollapsed") && stops.Contains("plan.ChangeProductsVisibility(_stop, true)") && stops.IndexOf("ChangeProductsVisibility", StringComparison.Ordinal) < stops.IndexOf("GoodsOf(_stops[_stop], _goods)", StringComparison.Ordinal)
              && stops.Contains("ProductWords(name, item)"),
            "route page: the stop whose goods are shown is opened as the game's arrow opens it before its rows are read, and a row's product is named from its key where the label reads empty");
        Check(managers.Contains("UiText.T(item) : string.Empty"), "route page: a product's name falls back to the item's own name");
        Dictionary<string, string> en = LocaleFile("en");
        Check(WhatsNewHas(en, "no longer steps aside to the game's own screen on BizMan's Logistics Managers page")
              && WhatsNewHas(en, "the Departures button no longer lies across Add new destination")
              && WhatsNewHas(en, "the goods table of a route's stop in the RLO interface names every product"),
            "logistics page: What's new says the three fixes in English");
    }

    private static bool OldPageBuildsDepartures(string page, string director, string contract) =>
        page.Contains("\"reallife_trips_first\"") && page.Contains("\"reallife_trips_runs\"") && page.Contains("\"reallife_trips_gap\"") && page.Contains("RowSend")
        && page.Contains("trips.SetTimes(plan, first, runs, gap)") && page.Contains("trips.Times(plan)") && page.Contains("LogisticsDirector.Instance.SendNowOnce(id)")
        && page.Contains("GameConfirm.Show(\"reallife_ui_bizops_send_title\"") && page.Contains("UnityEngine.Object.Instantiate(show.gameObject")
        && director.Contains("TripsPage.Keep(trips)") && contract.Contains("showWarehouseButton") && contract.Contains("addDestinationButton") && contract.Contains("_currentPlan");
}
