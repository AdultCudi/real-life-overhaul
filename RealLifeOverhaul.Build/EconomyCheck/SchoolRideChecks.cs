using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Ride = RealLifeOverhaul.Family.Ride;
using SchoolRideRules = RealLifeOverhaul.Family.SchoolRideRules;

// How a child gets to school (Scripts/Family/SchoolRideRules.cs, Children.Ride.cs, SchoolRideGame.cs): the player's own run, the private driver the
// player pays for, or the city bus. The rule is held at every age and every state of the world (a contract running or lapsed, a stop near or not), the
// cycle through the three, the money (a bus pupil never costs more than a private school, the driver nothing extra), the closeness ordering the design
// promises (the player's own run is the best for the child, then the driver, then the bus), an older save's child reading as the player's own run, the
// option off meaning exactly the old run, and every place the choice is wired: the contract read only by the one game file, the bridge to the bus network,
// the option, the tests, the texts and the Guide.
internal static partial class Program
{
    private static void SchoolRide()
    {
        Small50School();
        Small50Family();
        SchoolRideEffective();
        SchoolRideMoney();
        SchoolRideSave();
        SchoolRideWired();
        SchoolRideTexts();
    }

    // What applies on a morning, for every age 5 to 17 and every state of the contract and the stops.
    private static void SchoolRideEffective()
    {
        bool you = true, driver = true, bus = true, never = true, stored = true;
        for (int age = 5; age < 18; age++)
        {
            foreach (bool contract in new[] { false, true })
            {
                foreach (bool stop in new[] { false, true })
                {
                    you &= SchoolRideRules.Effective(Ride.You, age, contract, stop) == Ride.You;
                    driver &= SchoolRideRules.Effective(Ride.Driver, age, contract, stop) == (contract ? Ride.Driver : Ride.You);
                    bus &= SchoolRideRules.Effective(Ride.Bus, age, contract, stop) == (age >= SchoolRideRules.BusFrom && stop ? Ride.Bus : Ride.You);
                    // The answer is one of the three and never a choice that cannot run.
                    Ride got = SchoolRideRules.Effective(Ride.Bus, age, contract, stop);
                    never &= SchoolRideRules.Allowed(got, age, contract, stop);
                }
            }
        }
        Check(you && driver && bus && never, "school ride: the player's own run always runs; the driver falls back to the player with no paid contract; the bus with no stop near or under "
            + SchoolRideRules.BusFrom + "; and what applies is always something that can run, at every age from 5 to 17");
        Check(SchoolRideRules.Effective(Ride.Bus, 8.99f, true, true) == Ride.You && SchoolRideRules.Effective(Ride.Bus, 9f, false, true) == Ride.Bus
              && SchoolRideRules.Effective(Ride.Driver, 5f, true, false) == Ride.Driver && SchoolRideRules.BusFrom == 9,
            "school ride: the bus is from nine years old exactly, the driver from school age, and the driver needs no stop");
        var seen = new HashSet<Ride>();
        Ride at = Ride.You;
        for (int i = 0; i < SchoolRideRules.Choices; i++)
        {
            seen.Add(at);
            at = SchoolRideRules.Next(at);
        }
        Check(seen.Count == 3 && at == Ride.You && SchoolRideRules.Next(Ride.Bus) == Ride.You && SchoolRideRules.Next(Ride.You) == Ride.Driver,
            "school ride: the dialog's cycle visits all three choices, driver then bus then the player, and comes back to where it started");
        Check(SchoolRideRules.Of(0) == Ride.You && SchoolRideRules.Of(1) == Ride.Driver && SchoolRideRules.Of(2) == Ride.Bus && SchoolRideRules.Of(3) == Ride.You
              && SchoolRideRules.Of(-1) == Ride.You && SchoolRideRules.Of(int.MaxValue) == Ride.You && SchoolRideRules.Of(int.MinValue) == Ride.You,
            "school ride: a stored figure outside 0 to 2 (an edited or newer save) reads as the player's own run");
        for (int i = 0; i < 200; i++)
        {
            stored &= SchoolRideRules.Effective(Ride.Bus, 9 + i % 9, i % 2 == 0, i % 3 == 0) == SchoolRideRules.Effective(Ride.Bus, 9 + i % 9, i % 2 == 0, i % 3 == 0);
        }
        Check(stored, "school ride: the rule is the same every time it is asked, with nothing random in it");
        Check(SchoolRideRules.Morning(false, 7) && SchoolRideRules.Morning(false, 8) && !SchoolRideRules.Morning(false, 6) && !SchoolRideRules.Morning(false, 9)
              && !SchoolRideRules.Morning(true, 7) && !SchoolRideRules.Morning(true, 8),
            "school ride: the morning is 7 and 8 o'clock on a weekday, never on a Saturday or a Sunday");
        Check(SchoolRideRules.Remember(-1f) && SchoolRideRules.Remember(0f) && SchoolRideRules.Remember(212.5f) && !SchoolRideRules.Remember(SchoolRideRules.UnknownMetres)
              && SchoolRideRules.UnknownMetres < -1f,
            "school ride: no stop (-1) and a distance are answers to keep for the day, but the stops not being laid out yet is not, so it is asked again");
        Check(!SchoolRideRules.RanWholeWeek(0) && !SchoolRideRules.RanWholeWeek(SchoolRideRules.FareDays - 1) && SchoolRideRules.RanWholeWeek(SchoolRideRules.FareDays)
              && SchoolRideRules.RanWholeWeek(SchoolRideRules.FareDays + 2),
            "school ride: the weekly word says all week only when the driver or the bus ran every school morning of it");
        Check(SchoolRideRules.TellToday(40, 0) && !SchoolRideRules.TellToday(40, 39) && !SchoolRideRules.TellToday(46, 40) && SchoolRideRules.TellToday(47, 40),
            "school ride: a fallback is told the first time and then at most once in seven days");
        string young = SchoolRideRules.BusRefusalKey(8f, true, false), off = SchoolRideRules.BusRefusalKey(10f, false, false), wait = SchoolRideRules.BusRefusalKey(10f, true, true),
            far = SchoolRideRules.BusRefusalKey(10f, true, false), hamptons = SchoolRideRules.BusRefusalKey(10f, true, false, true);
        Dictionary<string, string> en = LocaleFile("en");
        Check(new HashSet<string> { young, off, wait, far, hamptons }.Count == 5 && SchoolRideRules.BusRefusalKey(8f, false, true) == young && SchoolRideRules.BusRefusalKey(10f, false, true) == off
              && SchoolRideRules.BusRefusalKey(10f, false, false, true) == off && SchoolRideRules.BusRefusalKey(10f, true, true, true) == wait && SchoolRideRules.BusRefusalKey(8f, true, false, true) == young
              && !en[hamptons].Contains("Move closer") && en[hamptons].Contains("{child}")
              && en.ContainsKey(young) && en.ContainsKey(off) && en.ContainsKey(wait) && en.ContainsKey(far),
            "school ride: the bus is refused with five different words, too young, the buses switched off, the stops not laid out yet, no stop near the home and a home in the Hamptons, where the network has none, so a player is told to move house only for the fourth");
        string ride = ModSource(@"Family\Children.Ride.cs");
        Check(ride.Contains("SchoolRideRules.BusRefusalKey(c.Age, Settings.Buses, SchoolRideGame.Pending, SchoolRideGame.HomeInHamptons())")
              && ModSource(@"Family\SchoolRideGame.cs").Contains("home.Building.building.Neighbourhood == Hamptons") && ride.Contains("!Settings.Buses ? \"reallife_family_ride_fell_bus_off\"")
              && !ride.Contains("\"reallife_family_ride_offer_bus_far\""),
            "school ride: the offer and the weekly fallback word name the real reason the bus cannot run, and the options' switch is never put down to the home");
        Check(!SchoolRideRules.GoesAlone(SchoolRideRules.YouRunsUntil - 0.01f) && SchoolRideRules.GoesAlone(SchoolRideRules.YouRunsUntil) && SchoolRideRules.GoesAlone(17f)
              && SchoolRideRules.RunYears == 12 && ride.Contains("SchoolRideRules.GoesAlone(c.Age) ? \"reallife_family_ride_offer_you_old\"")
              && ride.Contains("alone && choice == Ride.You ? \"reallife_family_page_ride_old\"") && ride.Contains("\"reallife_family_page_ride_fell_old\"") && ride.Contains("\"reallife_family_ride_fell_old_bus\"")
              && en["reallife_family_ride_offer_you_old"].Contains("{n}") && en["reallife_family_page_ride_old"].Contains("{n}")
              && en["reallife_guide_family"].Contains("{school_you_until}") && ModSource(@"Meta\FeatureList.Life.cs").Contains(".Fact(\"school_you_until\""),
            "school ride: from twelve a child goes in alone, and the offer of the player's own run, the Family page, the fallback words and the Guide say there is no school run to take at that age");
        Check(ride.Contains("ShareOf(c) < 1f ? \"reallife_family_ride_offer_bus_shared\"") && !en["reallife_family_ride_offer_bus_shared"].Contains("a week")
              && en["reallife_family_ride_offer_bus_shared"].Contains("{amount} a school day") && en["reallife_family_ride_offer_bus_shared"].Contains("your share"),
            "school ride: a child whose costs the player shares gets an offer that says the player pays a share, so the day's fare shown never stands against a smaller week's figure as if it were the player's");
    }

    // The money and the closeness: a bus pupil costs little, the driver nothing extra, the player's own run does the most for the child.
    private static void SchoolRideMoney()
    {
        string balance = ModSource(@"Family\FamilyBalance.cs");
        Match fare = Regex.Match(balance, @"BusFarePerDay => Prices\.At\((\d+)\)"), school = Regex.Match(balance, @"PrivateSchoolPerDay => Prices\.At\((\d+)\)");
        int bus = fare.Success ? int.Parse(fare.Groups[1].Value) : -1, priv = school.Success ? int.Parse(school.Groups[1].Value) : -1;
        Check(bus == 3 && priv == 54 && bus > 0 && bus < priv && SchoolRideRules.WeekFare(bus, 1f) == 15 && SchoolRideRules.WeekFare(bus, 1f) < priv * 7,
            "school ride: the bus fare is 3 a school day, 15 a week for a child, far under a private school's 54 a day, and never nothing");
        Check(SchoolRideRules.WeekFare(bus, 0.5f) == 8 && SchoolRideRules.WeekFare(bus, 1f) * 3 == 45 && SchoolRideRules.WeekFare(0, 1f) == 0 && SchoolRideRules.WeekFare(-4, 1f) == 0
              && SchoolRideRules.WeekFare(bus, 0f) == 0 && SchoolRideRules.WeekFare(bus, -1f) == 0,
            "school ride: the week's fare is the day's fare for five days at the parent's share, 3 children cost 45 a week, and a zero or odd figure costs nothing");
        Check(SchoolRideRules.KeptFare(bus, 1f, 5) == 15 && SchoolRideRules.KeptFare(bus, 1f, 3) == 9 && SchoolRideRules.KeptFare(bus, 1f, 0) == 0 && SchoolRideRules.KeptFare(bus, 1f, 9) == 15
              && SchoolRideRules.KeptFare(bus, 1f, -2) == 0 && SchoolRideRules.KeptFare(bus, 0.5f, 3) == 4 && SchoolRideRules.KeptFare(bus, 0.5f, 5) == SchoolRideRules.WeekFare(bus, 0.5f),
            "school ride: the bill takes the bus fare of the mornings the bus really ran, never over a full week, and a full week is the week's fare");
        string weeklyAt = ModSource(@"Family\Children.cs"), rideAt = ModSource(@"Family\Children.Ride.cs");
        Check(weeklyAt.Contains("WeekCharges(out care, out school, out pocket, true);") && rideAt.Contains("SchoolRideRules.KeptFare(FamilyBalance.BusFarePerDay, share, c.RideKept)")
              && ModSource(@"Wiring\Wiring.CalendarPeople.cs").Contains("Children.WeekCharges(out _, out _, out _);"),
            "school ride: the weekly bill and the weekly word count the mornings the bus ran, the calendar's forecast is a full week");
        Check(SchoolRideRules.WeekCloseness(Ride.You) > SchoolRideRules.WeekCloseness(Ride.Driver) && SchoolRideRules.WeekCloseness(Ride.Driver) > SchoolRideRules.WeekCloseness(Ride.Bus)
              && SchoolRideRules.WeekCloseness(Ride.Bus) > 0f && Math.Abs(SchoolRideRules.WeekCloseness(Ride.You) - 5.25f) < 0.001f
              && Math.Abs(SchoolRideRules.WeekCloseness(Ride.Driver) - 2f) < 0.001f && Math.Abs(SchoolRideRules.WeekCloseness(Ride.Bus) - 1f) < 0.001f,
            "school ride: a week's closeness is about 5.25 by your own run, 2 by the driver and 1 by the bus, so taking them yourself stays the best for the child");
        Check(SchoolRideRules.Closeness(Ride.You) == 0f && SchoolRideRules.Closeness(Ride.Driver) == 0.4f && SchoolRideRules.Closeness(Ride.Bus) == 0.2f,
            "school ride: a school day on the driver is 0.4 closer and on the bus 0.2, and the player's own run adds nothing here (its errand adds its own)");
        string children = ModSource(@"Family\Children.cs"), ride = ModSource(@"Family\Children.Ride.cs"), done = ModSource(@"Family\Children.School.cs");
        Check(children.Contains("fares += RideFare(c, w, ran);") && children.Contains("* 7) + fares;") && ride.Contains("SchoolRideRules.WeekFare(FamilyBalance.BusFarePerDay, share)")
              && ride.Contains("EffectiveRide(c) != Ride.Bus") && done.Contains("c.Closeness + SchoolRideRules.YouCloseness"),
            "school ride: the weekly bill's school figure carries the bus fare of a child who goes that way, at the parent's share, and the transaction is the school's own");
        // The figures told are the figures taken: the dialog's week and the weekly word use the parent's share each child's bill uses, and the word adds every bus child.
        int weekAt = ride.IndexOf("private static void RideWeek(", StringComparison.Ordinal), fareAt = ride.IndexOf("private static int RideFare(", StringComparison.Ordinal);
        string week = weekAt > 0 && fareAt > weekAt ? ride.Substring(weekAt, fareAt - weekAt) : string.Empty;
        Check(children.Contains("float w = ShareOf(c);") && children.Contains("return c.OtherParent != null ? 1f - FamilyBalance.SupportShare : Share;") && week.Contains("fares += RideFare(c, ShareOf(c), true);")
              && week.Contains(".Cost(fares)") && week.Contains("Outings.Listed(bus)") && week.Contains("Outings.Listed(driver)") && !week.Contains("WeekFare(FamilyBalance.BusFarePerDay, 1f)")
              && ride.Contains("SchoolRideRules.WeekFare(FamilyBalance.BusFarePerDay, ShareOf(c))") && !ride.Contains("BusFarePerDay, 1f)")
              && !week.Contains("else if") && week.Contains("if (driver.Count > 0)") && week.Contains("if (bus.Count > 0)"),
            "school ride: the week's bus figure in the dialog and in the weekly word is the bill's own (every bus child at the parent's share), and a family with a child on each way hears both");
        Check(week.Contains("busWhole ? FamilyText.Pick(WeekBus, ref _lastWeekBus) : WeekBusPart") && week.Contains("driverWhole ? FamilyText.Pick(WeekDriver, ref _lastWeekDriver) : WeekDriverPart")
              && week.Contains("SchoolRideRules.RanWholeWeek(c.RideKept)") && ride.Contains("c.RideKept++;") && ride.Contains("c.RideKept = 0;")
              && children.Contains("s.Children[i].RideKept = 0;") && children.IndexOf("RideWeek(s);", StringComparison.Ordinal) < children.IndexOf("s.Children[i].RideKept = 0;", StringComparison.Ordinal),
            "school ride: the weekly word counts the mornings the choice really ran, says part of the week when it did not run them all, and a new week and a changed choice start the count again");
        Check(!ride.Contains("FamilyTalk.Move") && !ride.Contains("MoneyOut") && children.Contains("FamilyTalk.Move(-school, \"reallife_transaction_family_school\");"),
            "school ride: nothing is charged for the driver or on a morning: the only money is the bus fare inside the week's school figure");
    }

    // An older save, and the option off: the old run exactly.
    private static void SchoolRideSave()
    {
        string state = ModSource(@"Family\FamilyState.cs"), ride = ModSource(@"Family\Children.Ride.cs"), children = ModSource(@"Family\Children.cs");
        int away = state.IndexOf("public bool Away;", StringComparison.Ordinal), rideField = state.IndexOf("public int Ride;", StringComparison.Ordinal);
        int closeRecord = state.IndexOf("/// <summary>One line of the memories timeline.", StringComparison.Ordinal);
        int held = state.IndexOf("public List<HeldText> Held", StringComparison.Ordinal), told = state.IndexOf("public int LastRideTold;", StringComparison.Ordinal);
        int endSave = state.IndexOf("public static class FamilyState", StringComparison.Ordinal);
        Check(away > 0 && rideField > away && rideField < closeRecord && held > 0 && told > held && told < endSave && !state.Contains("Version = 2"),
            "school ride: the child's choice is the last field of a child's record and the day it was last told the last of the family's, so an older save loads with 0, the player's own run");
        Check(ride.Contains("if (!Settings.FamilySchoolRide || choice == Ride.You)") && ride.Contains("return Ride.You;") && ride.Contains("if (!Settings.FamilySchoolRide || !Schooled(c)")
              && ride.Contains("bool asked = Random.value < SchoolRideRules.YouChance;") && ride.Contains("!SchoolRideRules.GoesAlone(c.Age)")
              && ride.Contains("AtSchool(Errands.Add(Errands.SchoolRun, day, hour, 10, i), c);"),
            "school ride: with the option off every child is on the player's own run, and that run is the old one: one roll at 35 percent, the first child under twelve, an errand to the school");
        Check(children.Contains("s.LastRunDay != day") && children.Contains("RunMorning(s, day, hour);") && !children.Contains("Random.value < 0.35f")
              && SchoolRideRules.YouChance == 0.35f && SchoolRideRules.YouCloseness == 3f && SchoolRideRules.YouRunsUntil == 12f,
            "school ride: the morning still runs once a day from the hour pass and the run's numbers (35 percent, 3 points, under 12) are the old ones");
        Check(ride.Contains("if (!SchoolRideRules.TellToday(day, s.LastRideTold))") && ride.Contains("s.LastRideTold = day;") && ride.Contains("Meta.Dev.Verbose")
              && ride.Contains("Family check (school ride):"),
            "school ride: a fallback is told once a week and each event writes one diagnostics line, with PASS or the reason");
    }

    // Wired end to end: the contract read in one game file, the bridge, the option in every place, the tests, the dialog and the page.
    private static void SchoolRideWired()
    {
        string game = ModSource(@"Family\SchoolRideGame.cs"), bridges = ModSource(@"Family\FamilyBridges.cs"), links = ModSource(@"Wiring\FamilyLinks.cs");
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), list = ModSource(@"Meta\FeatureList.Life.cs");
        string choices = ModSource(@"Family\FamilyPhone.Choices.cs"), page = ModSource(@"Family\FamilyPage.cs"), tests = ModSource(@"Family\FamilyDirector.RideTests.cs");
        Check(game.Contains("PrivateDriverHelpers.GetActiveContract() != null") && game.Contains("activePrivateDriverContractUnpaid") && game.Contains("FamilyBridges.BusStopWithin")
              && game.Contains("SchoolRideRules.NearMetres") && SchoolRideRules.NearMetres == 350f,
            "school ride: the contract and its fee are read by the one game file, with the bus stop asked through the bridge within 350 metres of the home door");
        var others = new List<string>();
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Family"));
        if (System.IO.Directory.Exists(scripts))
        {
            foreach (string file in System.IO.Directory.GetFiles(scripts, "*.cs"))
            {
                string name = System.IO.Path.GetFileName(file);
                string code = System.IO.File.ReadAllText(file);
                if (name != "SchoolRideGame.cs" && (code.Contains("PrivateDriverHelpers") || code.Contains("TransitMap") || code.Contains("activePrivateDriverContract")))
                {
                    others.Add(name);
                }
            }
        }
        Check(others.Count == 0 && System.IO.Directory.Exists(scripts), "school ride: no other file of family life names the private driver or the bus network" + (others.Count > 0 ? " (" + string.Join(", ", others) + ")" : string.Empty));
        Check(bridges.Contains("public static Func<UnityEngine.Vector3, float, float> BusStopWithin;") && bridges.Contains("BusStopWithin = null;")
              && links.Contains("FamilyBridges.BusStopWithin = BusStopWithin;") && links.Contains("Settings.Buses ? TransitMap.Nearest(place, metres) : null")
              && links.Contains("FamilyBridges.Reset();"),
            "school ride: Wiring gives family life the bus network's nearest stop, as nothing when the buses are off, and takes it back with the rest of the bridges");
        string state = ModSource(@"Family\FamilyState.cs"), rideSource = ModSource(@"Family\Children.Ride.cs");
        int resetAt = state.IndexOf("public static void Reset()", StringComparison.Ordinal), loadAt = state.IndexOf("public static void Load()", StringComparison.Ordinal);
        string reset = resetAt > 0 && loadAt > resetAt ? state.Substring(resetAt, loadAt - resetAt) : string.Empty, load = loadAt > 0 ? state.Substring(loadAt, Math.Min(600, state.Length - loadAt)) : string.Empty;
        Check(reset.Contains("SchoolRideGame.Forget();") && load.Contains("SchoolRideGame.Forget();") && game.Contains("if (!SchoolRideRules.Remember(measured))") && game.Contains("_buses != buses")
              && game.Contains("public static bool Pending") && links.Contains("if (Settings.Buses && !TransitMap.Ready)") && links.Contains("return SchoolRideRules.UnknownMetres;")
              && rideSource.Contains("SchoolRideGame.Pending"),
            "school ride: the home's bus stop is forgotten when a save is loaded or left and when the buses are switched, is not kept while the stops are not laid out, and a fallback is not told for it");
        Check(settings.Contains("public const string FamilySchoolRideId = \"family_school_ride\";") && settings.Contains("public static bool FamilySchoolRide = true;")
              && settings.Contains("FamilySchoolRide = Bool(modId, FamilySchoolRideId, FamilySchoolRide);")
              && mod.Contains(".AddToggle(Settings.FamilySchoolRideId, \"reallife_family_school_ride_opt\", Settings.FamilySchoolRide,") && list.Contains("Settings.FamilySchoolRideId)")
              && tree.Contains("\"family_school_ride\""),
            "school ride: the option is in the settings, the options page, the feature list and the family section, on by default");
        Check(mod.Contains("\"reallife_family_test_ride_driver\"") && mod.Contains("\"reallife_family_test_ride_morning\"") && mod.Contains("\"reallife_family_test_ride_lapse\"")
              && tests.Contains("public void TestRideDriver()") && tests.Contains("public void TestRideMorning()") && tests.Contains("public void TestRideLapse()")
              && tests.Contains("reallife_family_ride_no_driver") && tests.Contains("reallife_family_ride_no_child") && tests.Contains("reallife_family_ride_off"),
            "school ride: three tests on the options page, each says why in a notice when it cannot run (no child at school, no paid driver contract, the option off)");
        Check(choices.Contains("Settings.FamilySchoolRide && Has(child) && Children.Schooled(s().Children[child])") && choices.Contains("\"reallife_family_ride_change\"")
              && page.Contains("Children.RideLine(c)") && ModSource(@"Family\Children.Ride.cs").Contains("public static DialogEntry RideStep(int child, Ride ride)"),
            "school ride: the Family contact has a line and a Change button for each child at school, and the Family page says how each one gets there");
        string rides = ModSource(@"Family\Children.Ride.cs");
        Check(rides.Contains("\"reallife_family_plan_choose\"") && rides.Contains("\"reallife_ui_dialog_cost_week\"") && rides.Contains("reallife_family_ride_offer_driver_no")
              && ModSource(@"Family\SchoolRideRules.cs").Contains("reallife_family_ride_offer_bus_young") && ModSource(@"Family\SchoolRideRules.cs").Contains("reallife_family_ride_offer_bus_far"),
            "school ride: each offer says what it needs and costs, the bus's week of fares on its button, and a choice that cannot run says why instead of choosing");
        Check(list.Contains(".Fact(\"school_bus_fare\"") && list.Contains(".Fact(\"school_bus_age\"") && list.Contains(".Fact(\"school_bus_metres\"") && list.Contains(".Fact(\"school_bus_close\"")
              && list.Contains(".Fact(\"school_driver_close\"") && list.Contains(".Fact(\"school_you_close\""),
            "school ride: the Guide's figures are filled from the code");
    }

    // The texts: every key the code names is in en.json, short enough, plain, and the Guide says it.
    private static void SchoolRideTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string rides = ModSource(@"Family\Children.Ride.cs") + ModSource(@"Family\FamilyDirector.RideTests.cs") + ModSource(@"Family\FamilyPhone.Choices.cs");
        var keys = new SortedSet<string>();
        foreach (Match m in Regex.Matches(rides, "\"(reallife_family_(?:ride|do_ride|page_ride|test_ride|school_ride)[a-z0-9_]*)\"")) { keys.Add(m.Groups[1].Value); }
        foreach (Match m in Regex.Matches(ModSource(@"Family\Children.Ride.cs"), "\"(reallife_family_ride_(?:fell|week)_(?:driver|bus)_)(\\d)\"")) { keys.Add(m.Groups[1].Value + m.Groups[2].Value); }
        var missing = new List<string>();
        foreach (string key in keys) { if (!en.ContainsKey(key)) { missing.Add(key); } }
        Check(keys.Count >= 25 && missing.Count == 0, "school ride: every text the code names is in en.json (" + keys.Count + " keys)" + (missing.Count > 0 ? ", missing " + string.Join(", ", missing) : string.Empty));
        bool pools = true;
        foreach (string pool in new[] { "reallife_family_ride_fell_driver_", "reallife_family_ride_fell_bus_", "reallife_family_ride_week_driver_", "reallife_family_ride_week_bus_" })
        {
            for (int i = 1; i <= 4; i++) { pools &= en.ContainsKey(pool + i); }
        }
        Check(pools, "school ride: the fallback and the week's words each come in four lines, so they are not the same each time");
        bool plain = true;
        string bad = string.Empty;
        foreach (string key in keys)
        {
            if (!en.TryGetValue(key, out string text)) { continue; }
            bool notice = key.Contains("_fell_") || key.Contains("_week_") || key.Contains("test_ride") || key.EndsWith("_off") || key.EndsWith("_no_child") || key.EndsWith("_no_driver");
            if (text.Contains("\u2014") || text.Contains("\u2013") || text.Contains(" - ") || text.Contains("!") || text.Contains(";") || (notice && text.Length > 240))
            {
                plain = false;
                bad = key;
            }
        }
        Check(plain, "school ride: no dash, exclamation mark or semicolon in any text and no notice over 240 characters" + (bad.Length > 0 ? " (" + bad + ")" : string.Empty));
        string tip = en.TryGetValue("reallife_opt_tip_family_school_ride", out string t) ? t : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32 && en.ContainsKey("reallife_family_school_ride_opt"), "school ride: the option has its label and a tip within 32 words and 190 characters");
        string guide = en.TryGetValue("reallife_guide_family", out string g) ? g : string.Empty;
        Check(guide.Contains("# How the children get to school") && guide.Contains("{school_bus_fare}") && guide.Contains("{school_bus_age}") && guide.Contains("{school_bus_metres}")
              && guide.Contains("{school_driver_close}") && guide.Contains("{school_bus_close}") && guide.Contains("{school_you_close}") && guide.Contains("<b>How the children get to school</b>")
              && guide.Contains("<b>Change</b>"),
            "school ride: the Guide's family page explains the three ways, what each needs and costs, the fallback and the option");
        string docs = System.IO.File.Exists(DocsPath(@"features\family.md")) ? System.IO.File.ReadAllText(DocsPath(@"features\family.md")) : string.Empty;
        Check(docs.Contains("family_school_ride") && docs.Contains("School run") && docs.Contains("LastRideTold"), "school ride: the docs page tells the choice, the option and the save fields");
    }

    private static string DocsPath(string relative)
    {
        return System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs", relative));
    }
}
