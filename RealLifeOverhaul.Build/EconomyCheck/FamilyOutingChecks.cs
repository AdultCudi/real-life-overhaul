using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using OutingRules = RealLifeOverhaul.Family.OutingRules;

// Days out with the children (Scripts/Family/OutingRules.cs, Outings*.cs, OutingsGame.cs, Wiring/Wiring.FamilyOutingLinks.cs). The rules at every age and hour and gap
// (who may be offered what, what a day out is worth inside and outside the three days, the hours an armed one may be done in, when a round of golf counts, which landmark is
// next and that it is the same every time), the save (fields appended, an older record reads as nothing done), and every place the feature is wired: the option in each list,
// the errands, the menu, the page, Leisure's event, the bridge, the game contract held to one file, the tests and the texts.
internal static partial class Program
{
    private static void FamilyOutings()
    {
        OutingEligible();
        OutingWorth();
        OutingWindows();
        OutingGolf();
        OutingLandmarks();
        OutingSave();
        OutingWired();
        OutingTexts();
    }

    // Who may be offered what, at every age from 0 to 18.
    private static void OutingEligible()
    {
        bool golf = true, fish = true, sights = true, film = true, treat = true, none = true, any = true;
        for (int age = 0; age <= 18; age++)
        {
            golf &= OutingRules.Eligible(OutingRules.Golf, age) == (age >= 8 && age <= 17);
            fish &= OutingRules.Eligible(OutingRules.Fish, age) == (age >= 6 && age <= 17);
            sights &= OutingRules.Eligible(OutingRules.Sights, age) == (age >= 3 && age <= 17);
            film &= OutingRules.Eligible(OutingRules.Film, age) == (age >= 4 && age <= 17);
            treat &= OutingRules.Eligible(OutingRules.Treat, age) == (age >= 3 && age <= 17);
            any &= OutingRules.AnyEligible(age) == (age >= 3 && age <= 17);
            none &= age >= 3 || !OutingRules.AnyEligible(age);
        }
        Check(golf && fish && sights && film && treat && any && none,
            "outings: golf from 8, fishing from 6, a landmark and a treat from 3, the pictures from 4, nothing under 3 and nothing for a child of 18, at every age from 0 to 18");
        Check(OutingRules.Eligible(OutingRules.Golf, 7.99f) == false && OutingRules.Eligible(OutingRules.Golf, 8f) && OutingRules.Eligible(OutingRules.Treat, 17.99f)
              && !OutingRules.Eligible(OutingRules.Treat, 18f) && !OutingRules.Eligible("out_nothing", 10f) && !OutingRules.Eligible(null, 10f) && OutingRules.AgeFor("nope") == 0,
            "outings: the age limits are exact (a child of 7.99 years is not 8) and a kind that does not exist is offered to nobody");
        Check(OutingRules.Kinds.Length == 5 && new HashSet<string>(OutingRules.Kinds).Count == 5 && OutingRules.Index(OutingRules.Treat) == 4 && OutingRules.Index("x") == -1
              && OutingRules.Bit(OutingRules.Golf) == 1 && OutingRules.Bit(OutingRules.Treat) == 16 && OutingRules.Bit("x") == 0,
            "outings: five kinds, each with its own bit for the record of what has been done");
        int done = 0;
        bool first = OutingRules.First(done, OutingRules.Fish);
        done |= OutingRules.Bit(OutingRules.Fish);
        Check(first && !OutingRules.First(done, OutingRules.Fish) && OutingRules.First(done, OutingRules.Golf) && !OutingRules.First(0, "x"),
            "outings: the first day out of a kind is told once and then never again, and another kind is still a first");
    }

    // What a day out is worth, with the gap rule that stops a cheap one being farmed.
    private static void OutingWorth()
    {
        bool bounds = true, full = true, third = true, floor = true;
        foreach (string kind in OutingRules.Kinds)
        {
            float whole = OutingRules.FullGain(kind);
            bounds &= whole >= 4f && whole <= 8f;
            full &= OutingRules.Worth(whole, 0, 100, out bool m0) == whole && m0
                    && OutingRules.Worth(whole, 97, 100, out bool m1) == whole && m1
                    && OutingRules.Worth(whole, 50, 100, out bool m2) == whole && m2;
            float inside = OutingRules.Worth(whole, 99, 100, out bool moodIn);
            third &= !moodIn && Math.Abs(inside - Math.Max(1f, whole / 3f)) < 0.0001f && inside < whole && OutingRules.Worth(whole, 100, 100, out bool same) == inside && !same
                     && OutingRules.Worth(whole, 98, 100, out bool two) == inside && !two;
            floor &= inside >= OutingRules.MinGain;
        }
        Check(bounds, "outings: every kind's whole gain is between 4 and 8 points, under the birthday party's 8 and over a single school run's 3");
        Check(full, "outings: with no day out yet, or the last three or more days ago, the whole gain and the mood lift are given");
        Check(third && floor, "outings: inside three days of the last one, a third of the gain (never under 1 point) and no mood lift, from the same day to two days on");
        Check(OutingRules.FullGain(OutingRules.Film, 2) == OutingRules.FullGain(OutingRules.Film) + 1f && OutingRules.FullGain(OutingRules.Film, 1) == OutingRules.FullGain(OutingRules.Film)
              && OutingRules.FullGain(OutingRules.Golf, 2) == OutingRules.FullGain(OutingRules.Golf) && OutingRules.FullGain("x") == 0f && OutingRules.FullGain(OutingRules.Film, 2) <= 8f,
            "outings: a great film is one point more, no other kind changes with stars, and the most is still 8");
        Check(OutingRules.Worth(7f, 200, 100, out bool future) == 7f && future && OutingRules.Since(200, 100) == -1 && OutingRules.Since(0, 100) == -1 && OutingRules.Since(100, 100) == 0
              && OutingRules.Since(97, 100) == 3,
            "outings: a last day out in the future (an edited save) counts as never, and the days since are counted from the day");
        // A daily cheap outing earns about a third of the whole: farming it is no better than a day out every three days.
        float total = 0f;
        int last = 0;
        for (int d = 100; d < 130; d++)
        {
            total += OutingRules.Worth(OutingRules.FullGain(OutingRules.Sights), last, d, out _);
            last = d;
        }
        Check(total / 30f < OutingRules.FullGain(OutingRules.Sights) / 2f + 0.001f,
            "outings: a landmark every day for a month earns under half the whole gain a day, so a daily outing is not a way to push closeness up");
        Check(OutingRules.TreatBill(14) == 28 && OutingRules.TreatBill(-3) == 0 && OutingRules.TreatBill(0) == 0 && OutingRules.TreatBill(42) == 84,
            "outings: a treat is two heads, 28 at the start's prices, and a zero or odd price costs nothing");
    }

    // The hours an armed day out may be done in.
    private static void OutingWindows()
    {
        bool order = true, morning = true;
        foreach (string kind in OutingRules.Kinds)
        {
            int most = kind == OutingRules.Golf ? 20 : 22;
            for (int hour = -2; hour <= 25; hour++)
            {
                OutingRules.Window(kind, hour, out int offset, out int from, out int to);
                order &= from < to && to == most && (offset == 0 || offset == 1);
                morning &= offset == 1 ? from == 9 : from == Math.Max(0, Math.Min(23, hour));
            }
        }
        OutingRules.Window(OutingRules.Sights, 18, out int o18, out _, out _);
        OutingRules.Window(OutingRules.Sights, 19, out int o19, out int f19, out int t19);
        OutingRules.Window(OutingRules.Golf, 15, out int g15, out _, out int gt15);
        OutingRules.Window(OutingRules.Golf, 16, out int g16, out int gf16, out int gt16);
        bool late = o18 == 0 && o19 == 1 && f19 == 9 && t19 == 22;
        bool golfLate = g15 == 0 && gt15 == 20 && g16 == 1 && gf16 == 9 && gt16 == 20;
        Check(order && morning, "outings: at every hour a window has its start before its end, ends at 22:00 (golf at 20:00), and starts now today or at nine tomorrow");
        Check(late && golfLate, "outings: armed from 19:00 a near day out waits for tomorrow nine to ten at night, golf from 16:00 for tomorrow nine to eight");
        string errands = ModSource(@"Family\Errands.cs");
        Check(errands.Contains("public const string OutGolf = OutingRules.Golf;") && errands.Contains("Kind = OutGolf, Title = \"reallife_family_errand_out_golf\", Quiet = true, Missed = Outings.Lapsed")
              && errands.Contains("Kind = OutFilm, Places = FamilyPlaces.Cinema") && errands.Contains("Kind = OutTreat, Places = FamilyPlaces.Restaurant")
              && errands.Contains("Do = Outings.Treat") && errands.Contains("if (!spec.Quiet && Reached(due, spec, player))"),
            "outings: golf, fishing, a landmark and the film are quiet errands (the objective and the marker, never a prompt) and the treat has its key at the restaurant's door");
        string outings = ModSource(@"Family\Outings.cs");
        int lapsed = outings.IndexOf("public static void Lapsed", StringComparison.Ordinal);
        Check(lapsed > 0 && !outings.Substring(lapsed).Contains("Closeness"),
            "outings: a day out that ran out of its window costs nothing: it is let go and no closeness is taken off");
    }

    // A round of golf counts when it was really played.
    private static void OutingGolf()
    {
        Check(!OutingRules.GolfCounts(29.9f, 0f, false) && OutingRules.GolfCounts(30f, 0f, false) && OutingRules.GolfCounts(300f, 0f, false)
              && !OutingRules.GolfCounts(0f, 29.9f, true) && OutingRules.GolfCounts(0f, 30f, true) && OutingRules.GolfCounts(0f, 120f, true),
            "outings: the aiming round counts from 30 real seconds and the pass the time from 30 game minutes, never earlier");
        Check(!OutingRules.GolfCounts(500f, 0f, true) && !OutingRules.GolfCounts(0f, 500f, false) && !OutingRules.GolfCounts(0f, 0f, true) && !OutingRules.GolfCounts(0f, 0f, false)
              && !OutingRules.GolfCounts(-5f, -5f, false) && !OutingRules.GolfCounts(float.NaN, float.NaN, true),
            "outings: a pass the time is judged only in game minutes and the aiming round only in real seconds, and nothing seen counts for nothing");
        string game = ModSource(@"Family\OutingsGame.cs"), outings = ModSource(@"Family\Outings.cs");
        Check(game.Contains("GolfPlatformController.PlayingInstance != null") && game.Contains("GetCurrentActivity is GolfActivity") && game.Contains("Guard.StandsDown(e,")
              && game.Contains("GameMembers.UnlocksFence(building)") && game.Contains("GoingPublic.Mine(reg)") && game.Contains("reg.RentedByPlayer || reg.BuildingOwnedByPlayer"),
            "outings: the golf round and the Hamptons house are read in the one game file, only the player's own rented or owned buildings, each in a try that stands down on a missing member");
        Check(outings.Contains("OutingRules.GolfCounts(Time.unscaledTime - _golfSince, TimeHelper.NowInMinutes() - _golfMinutes, mode == 2)") && outings.Contains("if (counted)")
              && outings.Contains("Finish(c, OutingRules.Golf, 0);"),
            "outings: a golf round is watched from the first look, counted when it has run long enough and credited when it is over, once");
    }

    // The next landmark to offer.
    private static void OutingLandmarks()
    {
        string[] ids = { "madison_park", "times_square", "st_patrick", "bridge", "hells_kitchen" };
        float[] far = { 900f, 300f, 300f, 50f, 1500f };
        var order = new int[5];
        for (int skip = 0; skip < 5; skip++)
        {
            order[skip] = OutingRules.PickLandmark(ids, far, null, skip);
        }
        // Nearest first: the bridge at 50 m is under the 120 m a day out must be, so it is out; then the tie at 300 m by name (st_patrick before times_square), then 900, then 1500.
        Check(order[0] == 2 && order[1] == 1 && order[2] == 0 && order[3] == 4 && order[4] == 2,
            "outings: the landmarks come nearest first, a tie by name, one under 120 metres is left out, and 'Something else' cycles round: " + string.Join(",", order));
        Check(OutingRules.PickLandmark(ids, far, new[] { "st_patrick" }, 0) == 1 && OutingRules.PickLandmark(ids, far, new[] { "st_patrick", "times_square", "madison_park", "hells_kitchen" }, 0) == -1
              && OutingRules.PickLandmark(ids, far, new[] { "bridge" }, 3) == 4,
            "outings: a landmark that is excluded (seen, or no place for a child) is never picked, and with none left the answer is none");
        Check(OutingRules.PickLandmark(new string[0], new float[0], null, 0) == -1 && OutingRules.PickLandmark(null, null, null, 0) == -1 && OutingRules.PickLandmark(ids, null, null, 0) == -1
              && OutingRules.PickLandmark(new[] { "a" }, new[] { 119.9f }, null, 0) == -1 && OutingRules.PickLandmark(new[] { "a" }, new[] { 120f }, null, 0) == 0
              && OutingRules.PickLandmark(new[] { "a", null, "" }, new[] { 500f, 500f, 500f }, null, 7) == 0 && OutingRules.PickLandmark(new[] { "a" }, new[] { float.NaN }, null, 0) == -1
              && OutingRules.PickLandmark(ids, far, null, -1) == 4 && OutingRules.PickLandmark(ids, far, null, int.MinValue + 1) >= 0,
            "outings: none, one, 119.9 and 120 metres, empty names, a bad distance and a negative skip are all answered without a fault");
        bool same = true;
        for (int i = 0; i < 50; i++)
        {
            same &= OutingRules.PickLandmark(ids, far, null, i) == OutingRules.PickLandmark(ids, far, null, i);
        }
        Check(same && OutingRules.PickLandmark(ids, far, null, 0) == OutingRules.PickLandmark(ids, far, null, 4),
            "outings: the same landmarks and the same skip always give the same one, and the turn comes round after the fourth");
    }

    // The save: appended fields, an older record, the option off.
    private static void OutingSave()
    {
        string state = ModSource(@"Family\FamilyState.cs");
        int ride = state.IndexOf("public int Ride;", StringComparison.Ordinal), last = state.IndexOf("public int LastOuting;", StringComparison.Ordinal);
        int kinds = state.IndexOf("public int OutingKinds;", StringComparison.Ordinal), endChild = state.IndexOf("/// <summary>One line of the memories timeline.", StringComparison.Ordinal);
        int number = state.IndexOf("public int Number;", StringComparison.Ordinal), tag = state.IndexOf("public string Tag;", StringComparison.Ordinal);
        int endErrand = state.IndexOf("/// <summary>A wedding booked", StringComparison.Ordinal);
        Check(ride > 0 && last > ride && kinds > last && kinds < endChild && number > 0 && tag > number && tag < endErrand && !state.Contains("Version = 2"),
            "outings: the child's day out fields come last in a child's record and the errand's place last in an errand, under the same save key and version, so an older save reads 0 and none");
        Check(state.Contains("public int Outings;") && state.Contains("public float X, Y, Z;") && !state.Contains("LastOuting = "),
            "outings: a record from an older save, with none of these fields, reads as no day out ever and no place of its own");
        string outings = ModSource(@"Family\Outings.cs"), offer = ModSource(@"Family\Outings.Offer.cs"), done = ModSource(@"Family\Outings.Done.cs");
        Check(offer.Contains("if (!Settings.FamilyOutings || !Settings.FamilyChildren ||") && outings.Contains("if (!Settings.FamilyOutings || !Settings.FamilyChildren || c == null || c.Grown || c.Away)")
              && done.Contains("|| !Settings.FamilyOutings") && offer.Contains("if (!Settings.FamilyOutings || c == null || c.Grown")
              && ModSource(@"Family\FamilyBridges.cs").Contains("if (Active && Settings.FamilyOutings)"),
            "outings: with the option off there is no menu line, an armed day out is dropped at the next tick, Leisure's endings are ignored and the page says nothing");
        Check(done.Contains("c.Closeness = Mathf.Min(100f, c.Closeness + gain);") && done.Contains("FamilyState.Remember(Memories[index], c.Name);") && done.Contains("FamilyModifiers.Add(FamilyModifiers.Joy);")
              && done.Contains("Family check (outing):") && done.Contains("Meta.Dev.Verbose") && done.Contains("director.Pass(\"reallife_family_passage_treat\""),
            "outings: a day out done adds closeness (to 100 at most), the mood on a whole gain, the memory of the first, one diagnostics line with PASS and the treat's passage of an hour");
        Check(done.Contains("FamilyTalk.Pay(FamilyBalance.OutingTreat, \"reallife_transaction_family_party\")") && ModSource(@"Family\FamilyBalance.cs").Contains("OutingRules.TreatBill(Prices.At(OutingRules.TreatPerHead))")
              && !outings.Contains("FamilyTalk.Pay") && !offer.Contains("FamilyTalk.Pay"),
            "outings: the only money the mod takes is the treat's, at the restaurant's door at the start's prices, through the party's own transaction; the course and the casting take theirs themselves");
    }

    // Wired end to end.
    private static void OutingWired()
    {
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), list = ModSource(@"Meta\FeatureList.Life.cs");
        string choices = ModSource(@"Family\FamilyPhone.Choices.cs"), page = ModSource(@"Family\FamilyPage.cs"), director = ModSource(@"Family\FamilyDirector.cs");
        string tests = ModSource(@"Family\FamilyDirector.OutingTests.cs"), api = ModSource(@"Leisure\LeisureApi.cs"), cinema = ModSource(@"Leisure\LeisureDirector.Cinema.cs");
        string links = ModSource(@"Wiring\Wiring.FamilyOutingLinks.cs"), wiring = ModSource(@"Wiring\Wiring.cs"), bridges = ModSource(@"Family\FamilyBridges.cs");
        Check(settings.Contains("public const string FamilyOutingsId = \"family_outings\";") && settings.Contains("public static bool FamilyOutings = true;")
              && settings.Contains("FamilyOutings = Bool(modId, FamilyOutingsId, FamilyOutings);")
              && mod.Contains(".AddToggle(Settings.FamilyOutingsId, \"reallife_family_outings_opt\", Settings.FamilyOutings,") && list.Contains("Settings.FamilyOutingsId,")
              && tree.Contains("S(\"days_out\").Guide(\"family\").Need(\"family\").Opt(\"family_outings\", \"family_children\")"),
            "outings: the option is in the settings, the options page under Children, the feature list and the family section, on by default");
        Check(mod.Contains("\"reallife_family_test_outing\"") && mod.Contains("\"reallife_family_test_outing_done\"") && tests.Contains("public void TestOuting()") && tests.Contains("public void TestOutingDone()")
              && tests.Contains("reallife_family_outing_no_child") && tests.Contains("reallife_family_test_outing_none") && tests.Contains("reallife_family_outing_off") && tests.Contains("reallife_family_test_outing_noplace"),
            "outings: two tests on the options page, each says why in a notice when it cannot run (no child, nothing planned, no place, the option off)");
        Check(choices.Contains("Has(child) && Outings.CanOffer(child)") && choices.Contains("\"reallife_family_do_outing_yes\", () => Outings.Offer(child, 0)") && choices.Contains("Outings.ArmedFor(child)")
              && choices.Contains("() => Outings.CallOff(child)") && choices.Contains("Way(FamilyPlaces.TravelAgency, \"reallife_family_way_trip\")") && page.Contains("Outings.PageLine(c)"),
            "outings: the Family contact has a line for each child to plan a day out, one to call it off and a pointer to the travel agent, and the Family page counts the days out");
        Check(director.Contains("Outings.Tick(now);") && director.IndexOf("Outings.Tick(now);", StringComparison.Ordinal) < director.IndexOf("Errands.Tick(now);", StringComparison.Ordinal),
            "outings: the one-second tick of the family director runs the outings before the errands, so a day out the option no longer allows is never shown");
        Check(api.Contains("public static event Action<string, int, float> Watched;") && api.Contains("internal static void RaiseWatched(string business, int stars, float minutes)")
              && cinema.Contains("Activities.RaiseWatched(business, stars, watched);") && cinema.IndexOf("Activities.RaiseWatched", StringComparison.Ordinal) > cinema.IndexOf("watched >= VerdictMinutes", StringComparison.Ordinal),
            "outings: Leisure tells when a show has been watched long enough for its verdict, with the stars and the minutes");
        Check(links.Contains("Activities.Finished += _finished;") && links.Contains("Activities.Watched += _watched;") && links.Contains("Activities.Finished -= _finished;") && links.Contains("Activities.Watched -= _watched;")
              && links.Contains("FamilyBridges.Outings = new LeisureForOutings();") && links.Contains("FamilyBridges.Outings = null;") && links.Contains("minutes >= OutingRules.FilmMinutes")
              && wiring.Contains("Step(\"days out with the children\", FamilyOutingLinks.Connect);") && wiring.Contains("Step(\"days out with the children\", FamilyOutingLinks.Disconnect);")
              && bridges.Contains("public static IOutingsBridge Outings;") && bridges.Contains("Outings = null;"),
            "outings: Wiring gives family life the places and hears Leisure's endings, the subscriptions made once with their delegates kept and taken off again, and the bridge reset with the rest");
        Check(links.Contains("kind == LeisureKind.Fishing") && links.Contains("kind == LeisureKind.Sightseeing") && links.Contains("LeisureState.HasSeen(all[i].Id)") && links.Contains("\"golf_course\", \"hospital\", \"casino_pier\"")
              && links.Contains("OutingRules.PickLandmark(ids, away, NotSights, skip)") && links.Contains("Settings.LeisureFishing") && links.Contains("Settings.LeisureSights") && links.Contains("Settings.LeisureCinema"),
            "outings: fishing and a landmark are told by Leisure's own endings, a landmark already seen is never offered, and each kind follows its Leisure option");
        string venues = ModSource(@"Leisure\LeisureVenues.cs");
        Check(venues.Contains("public static int GolfFee { get; private set; }") && venues.Contains("GolfFee = course != null ? Mathf.Max(0, Mathf.RoundToInt(course.playFee)) : 0;") && venues.Contains("GolfFee = 0;"),
            "outings: the course's fee is read once, when its landmark is found behind the loading screen, never by a search of its own");
        // The member the Hamptons gate reads is named in the contract and in one place only.
        string contract = ModSource(@"Core\GameContract.cs"), members = ModSource(@"Core\GameMembers.cs");
        Check(contract.Contains("\"unlocksHamptonsPrivateFence\", \"Boolean\"") && members.Contains("return building.unlocksHamptonsPrivateFence;") && members.Contains("public static bool UnlocksFence(Building building)"),
            "outings: the member that opens the Hamptons fence is in the game contract and read in GameMembers, and a game without it offers golf to nobody");
        var named = new List<string>();
        string scripts = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        if (System.IO.Directory.Exists(scripts))
        {
            foreach (string file in System.IO.Directory.GetFiles(scripts, "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string name = System.IO.Path.GetFileName(file);
                if (name != "GameContract.cs" && name != "GameMembers.cs" && System.IO.File.ReadAllText(file).Contains("unlocksHamptonsPrivateFence"))
                {
                    named.Add(name);
                }
            }
        }
        Check(System.IO.Directory.Exists(scripts) && named.Count == 0, "outings: no other file names the Hamptons fence's member" + (named.Count > 0 ? " (" + string.Join(", ", named) + ")" : string.Empty));
        Check(list.Contains(".Fact(\"family_outing_gap\"") && list.Contains(".Fact(\"family_outing_treat\"") && list.Contains(".Fact(\"family_golf_age\"") && list.Contains(".Fact(\"family_fish_age\"")
              && list.Contains(".Fact(\"family_outing_golf\"") && list.Contains(".Fact(\"family_outing_fish\"") && list.Contains(".Fact(\"family_outing_sights\"") && list.Contains(".Fact(\"family_outing_film\"")
              && list.Contains(".Fact(\"family_outing_treat_close\""),
            "outings: the Guide's figures are filled from the code");
    }

    // The texts.
    private static void OutingTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string code = ModSource(@"Family\Outings.cs") + ModSource(@"Family\Outings.Offer.cs") + ModSource(@"Family\Outings.Done.cs") + ModSource(@"Family\FamilyDirector.OutingTests.cs")
                      + ModSource(@"Family\FamilyPhone.Choices.cs") + ModSource(@"Family\Errands.cs");
        var keys = new SortedSet<string>();
        foreach (Match m in Regex.Matches(code, "\"(reallife_family_(?:outing|do_outing|do_trip|way_trip|errand_out|prompt_treat|button_treat|passage_treat|memory_out|page_outings|test_outing)[a-z0-9_]*)\"")) { keys.Add(m.Groups[1].Value); }
        keys.Add("reallife_family_outings_opt");
        keys.Add("reallife_opt_sec_days_out");
        keys.Add("reallife_opt_tip_family_outings");
        var missing = new List<string>();
        foreach (string key in keys) { if (!en.ContainsKey(key)) { missing.Add(key); } }
        Check(keys.Count >= 55 && missing.Count == 0, "outings: every text the code names is in en.json (" + keys.Count + " keys)" + (missing.Count > 0 ? ", missing " + string.Join(", ", missing) : string.Empty));
        bool pools = true;
        foreach (string kind in new[] { "golf", "fish", "sights", "film", "treat" })
        {
            for (int i = 1; i <= 3; i++) { pools &= en.ContainsKey("reallife_family_outing_done_" + kind + "_" + i); }
            pools &= en.ContainsKey("reallife_family_outing_less_" + kind) && en.ContainsKey("reallife_family_memory_out_" + kind) && en.ContainsKey("reallife_family_errand_out_" + kind)
                     && en.ContainsKey("reallife_family_outing_offer_" + kind);
        }
        Check(pools && code.Contains("\"reallife_family_outing_done_golf_3\"") && code.Contains("\"reallife_family_outing_less_treat\""),
            "outings: each kind has three lines for a whole gain and one for a third of it, a memory, an objective and an offer, so the notice is not the same each time");
        bool plain = true, shown = true;
        string bad = string.Empty, badShown = string.Empty;
        foreach (string key in keys)
        {
            if (!en.TryGetValue(key, out string text)) { continue; }
            bool notice = key.Contains("_done_") || key.Contains("_less_") || key.Contains("test_outing") || key.Contains("_outing_set") || key.EndsWith("_off") || key.EndsWith("_away") || key.EndsWith("_no_child");
            if (text.Contains("—") || text.Contains("–") || text.Contains(" - ") || text.Contains("!") || text.Contains(";") || (notice && text.Length > 240))
            {
                plain = false;
                bad = key;
            }
            if ((key.Contains("_done_") || key.Contains("_less_")) && !(text.Contains("{n}") && text.Contains("{child}"))) { shown = false; badShown = key; }
        }
        Check(plain, "outings: no dash, exclamation mark or semicolon in any text and no notice over 240 characters" + (bad.Length > 0 ? " (" + bad + ")" : string.Empty));
        Check(shown, "outings: every notice of a day out done names the child and the points that moved" + (badShown.Length > 0 ? " (" + badShown + ")" : string.Empty));
        string tip = en.TryGetValue("reallife_opt_tip_family_outings", out string t) ? t : string.Empty;
        Check(tip.Length > 0 && tip.Length <= 190 && tip.Split(' ').Length <= 32 && en.ContainsKey("reallife_family_outings_opt"), "outings: the option has its label and a tip within 32 words and 190 characters");
        string guide = en.TryGetValue("reallife_guide_family", out string g) ? g : string.Empty;
        Check(guide.Contains("# Days out with the children") && guide.Contains("{family_outing_gap}") && guide.Contains("{family_outing_treat}") && guide.Contains("{family_golf_age}")
              && guide.Contains("<b>Plan a day out</b>") && guide.Contains("<b>Call it off</b>") && guide.Contains("<b>Days out with the children</b>") && guide.Contains("house in the Hamptons"),
            "outings: the Guide's family page explains the days out, the Hamptons house golf needs, the gap and the option");
        string docs = System.IO.File.Exists(DocsPath(@"features\family.md")) ? System.IO.File.ReadAllText(DocsPath(@"features\family.md")) : string.Empty;
        Check(docs.Contains("family_outings") && docs.Contains("Days out with the children") && docs.Contains("OutingRules") && docs.Contains("LastOuting"),
            "outings: the docs page tells the days out, the option and the save fields");
        string leisure = System.IO.File.Exists(DocsPath(@"features\leisure.md")) ? System.IO.File.ReadAllText(DocsPath(@"features\leisure.md")) : string.Empty;
        string wiringDocs = System.IO.File.Exists(DocsPath(@"reference\wiring.md")) ? System.IO.File.ReadAllText(DocsPath(@"reference\wiring.md")) : string.Empty;
        Check(leisure.Contains("Watched") && wiringDocs.Contains("FamilyBridges.Outings"), "outings: the Leisure page tells the Watched event and the wiring page the new bridge");
    }
}
