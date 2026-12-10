using System.Collections.Generic;
using System.Text.RegularExpressions;

// City events in the sources (Scripts/Events): the spare hose lies by the parked engine at a fire, stood once and given
// back on every way out; the weather's pace for traffic leaves a Going Public guest's traffic (the host's cars) alone; and
// a street event's arrivals carry on past one who never arrived, with the others due that second; its failed tries are counted per day and a market needs a vendor;
// and Standing's loaded districts, its call being attended and its bribe test.
internal static partial class Program
{
    private static void CityEventFixes()
    {
        string scene = TextsSource("Events/FireScene.cs"), response = TextsSource("Events/FireScene.Response.cs"), props = TextsSource("Events/EventProps.cs");
        string plan = Between(response, "private void PlanCrew(", "private void StandCoil(");
        string stand = Between(response, "private void StandCoil(", "private void ReturnCoil(");
        string depart = Between(response, "private void Depart(", "private bool Left(");
        string end = Between(scene, "public void End(bool trafficRunning)", "_director.Cordon.Open();");
        Check(props.Contains("public const string HoseCoil = \"hose_coil\";") && plan.Contains("StandCoil(unit, modelled, centre, forward, right, side, halfLength, halfWidth);")
              && stand.Contains("_director.Props.Stand(EventProps.HoseCoil, spot, heading)") && stand.Contains("CitySpots.ClearQuietly(spot, 0.35f)"),
            "fire hose coil: a spare hose is stood by the engine once, as it parks, on clear ground only");
        Check(depart.Contains("ReturnCoil();") && end.Contains("ReturnCoil();") && Regex.IsMatch(stand, @"^\s*private void StandCoil\([^)]*\)\s*\{\s*ReturnCoil\(\);"),
            "fire hose coil: it is given back as the crew pack up and on every way the fire ends, and never stood twice");
        Check(!Regex.IsMatch(TextsSource("Events/FireScene.cs") + response, @"void (Update|LateUpdate)\("), "fire hose coil: nothing of it runs a frame");

        string weather = TextsSource("Events/Weather.cs");
        string apply = Between(weather, "private void ApplySpeed()", "private void RestoreSpeed()");
        Check(apply.Contains("float wanted = GoingPublic.TrafficMirrored ? 1f : Weather.TrafficSpeedFactor;"),
            "weather traffic: a Going Public guest's traffic is the host's cars, never slowed here, and put back once the machine is a guest");
        Dictionary<string, string> en = LoadWords(System.IO.Path.Combine(LocalesFolder(), "en.json"));
        Check(AnyChangesRow(en, "spare rolled hose") && AnyChangesRow(en, "speed of the host's traffic"), "fire hose coil, weather traffic: What's new says so");

        string arrivals = Between(TextsSource("Events/StreetEventScene.cs"), "private void Arrivals(", "private void Second(");
        Check(Regex.IsMatch(arrivals, @"Drop\(i, true\);[^\n]*\n\s*i--;[^\n]*\n\s*continue;") && !arrivals.Contains("return;"),
            "street event arrivals: one who never arrived is dropped and the rest due that second are still seen to (the last of the cast, moved into the place, too)");

        // A street event's costly failed tries are counted per game day and start again with a load; a market is held only with a vendor.
        string director = TextsSource("Events/EventDirector.cs");
        string count = Between(director, "private int CountFailure()", "private void LoadState()");
        string load = Between(director, "private void LoadState()", "_weather.LastForecastDay = 0;");
        Check(count.Contains("_failDay != day") && count.Contains("_stageFailures = 0;") && load.Contains("_stageFailures = _failDay = 0;") && director.Contains("_street.Costly && CountFailure() >= 3")
              && !director.Contains("++_stageFailures >="), "street event: the three costly failed tries are of one game day, and a load starts the count again");
        string setup = TextsSource("Events/StreetEventScene.Setup.cs");
        string stall = Between(setup, "private void AddStall(", "private void AddMarshal(");
        Check(stall.Contains("if (!Walk(Job.Vendor, look, behind, customer, slot, true))") && stall.Contains("_director.Props.Return(_dressing[i]);")
              && stall.IndexOf("_stallCount++;", System.StringComparison.Ordinal) > stall.IndexOf("if (!Walk(Job.Vendor", System.StringComparison.Ordinal)
              && !setup.Contains("return _stallCount > 0;") && Regex.Matches(setup, @"return Has\(Job\.Vendor\) > 0;").Count == 2,
            "street event: a stall counts only when its vendor walks in, its props go back otherwise, and a market with no vendor is not held");

        // Standing: a call being attended is settled only by its scene; the bribe test brings out its own bribe; a loaded file's districts are counted at once.
        string press = TextsSource("Fame/FameDirector.Press.cs"), fame = TextsSource("Fame/FameDirector.cs"), fameTests = TextsSource("Fame/FameDirector.Tests.cs");
        string hour = Between(press, "private void PressHour(", "FamePress.Due(");
        Check(hour.Contains("ReferenceEquals(invite, _scene)") && hour.Contains("continue;"), "standing: the call the player is in is not marked missed when its late hour ends");
        string bribe = Between(fameTests, "public void TestBribe()", "public void TestCouncil()");
        Check(bribe.Contains("FameCity.SurfaceNow(_file, open, Save.Day);") && !bribe.Contains("FameCity.Surface("), "standing: the bribe test brings out the bribe it prepared");
        string startUp = Between(fame, "private void StartUp()", "private void StandDown(");
        Check(startUp.Contains("FameRules.Refresh(file, _inputs);") && startUp.IndexOf("FameGame.Read(_inputs);", System.StringComparison.Ordinal) < startUp.IndexOf("FameRules.Refresh(", System.StringComparison.Ordinal),
            "standing: the districts' figures are counted again when a saved file is taken up, not left at 0 until midnight");
    }
}
