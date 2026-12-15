using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using OutingRules = RealLifeOverhaul.Family.OutingRules;
using RealLifeOverhaul.Sessions;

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
        OutingMended();
        OutingLandmarks();
        OutingSave();
        OutingOffice();
        OutingNudge();
        OutingOfficeWired();
        OutingWired();
        OutingOfficeTexts();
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
        // The other parent's weekends: a window that opens tomorrow is judged by tomorrow, not only by today.
        bool custody = true;
        for (int custodyKind = 1; custodyKind <= 2; custodyKind++)
        {
            for (int day = 1; day <= 56; day++)
            {
                bool weekend = day % 7 == 6 || day % 7 == 0;   // the 6th and 7th day of each week stand for its weekend
                bool away = OutingRules.WithOtherParent(true, custodyKind, weekend, day);
                custody &= (away == (weekend && (custodyKind == 2 || ((day - 1) / 7) % 2 == 0))) && !OutingRules.WithOtherParent(false, custodyKind, weekend, day)
                    && !OutingRules.WithOtherParent(true, 0, weekend, day) && !OutingRules.WithOtherParent(true, custodyKind, false, day);
            }
        }
        Func<int, bool> theirs = d => OutingRules.WithOtherParent(true, 1, d % 7 == 6 || d % 7 == 0, d);   // every other weekend: days 6 and 7 are theirs, 13 and 14 are not, 20 and 21 are
        OutingRules.Window(OutingRules.Sights, 20, out int fridayOffset, out _, out _);
        OutingRules.Window(OutingRules.Sights, 10, out int morningOffset, out _, out _);
        Check(custody && theirs(6) && theirs(7) && !theirs(13) && !theirs(14) && theirs(21) && theirs(34) && !theirs(5),
            "outings: the children are with the other parent on the alternate weekends of custody 1 and every weekend of custody 2, never on a weekday, with no divorce or no custody");
        Check(fridayOffset == 1 && morningOffset == 0 && OutingRules.WindowAway(theirs, 5, fridayOffset) && !OutingRules.WindowAway(theirs, 5, morningOffset)
              && OutingRules.WindowAway(theirs, 6, morningOffset) && OutingRules.WindowAway(theirs, 7, 0) && !OutingRules.WindowAway(theirs, 12, 1) && !OutingRules.WindowAway(theirs, 4, 1)
              && OutingRules.WindowAway(theirs, 33, 1),
            "outings: armed on the Friday evening for a Saturday of the other parent's, the day out is refused; armed on the Friday morning (today's window) or before a weekend that is theirs to give it is not");
        string armSource = ModSource(@"Family\Outings.Offer.cs");
        Check(armSource.Contains("OutingRules.Window(kind, TimeHelper.CurrentHour, out int offset, out int from, out int to);") && armSource.Contains("OutingRules.WindowAway(Children.AwayThisWeekend, today, offset)")
              && armSource.IndexOf("OutingRules.WindowAway(", StringComparison.Ordinal) < armSource.IndexOf("Place(kind, child, today + offset, from, to, spot)", StringComparison.Ordinal),
            "outings: arming a day out asks the other parent's weekend of the day its window opens on, before the errand is made");
        // A day out planned in the evening for tomorrow is not done by tonight's cast, selfie, film or round: only inside its window.
        OutingRules.Window(OutingRules.Fish, 20, out int planOffset, out int planFrom, out int planTo);
        Check(planOffset == 1 && !OutingRules.InWindow(10 + planOffset, planFrom, planTo, 10, 20) && !OutingRules.InWindow(10 + planOffset, planFrom, planTo, 10, 23)
              && !OutingRules.InWindow(10 + planOffset, planFrom, planTo, 11, planFrom - 1) && OutingRules.InWindow(10 + planOffset, planFrom, planTo, 11, planFrom)
              && OutingRules.InWindow(10 + planOffset, planFrom, planTo, 11, planTo - 1) && !OutingRules.InWindow(10 + planOffset, planFrom, planTo, 11, planTo) && !OutingRules.InWindow(10 + planOffset, planFrom, planTo, 12, 12),
            "outings: a day out planned at eight in the evening for tomorrow opens at nine tomorrow and is not done tonight or the day after");
        string doneSource = ModSource(@"Family\Outings.Done.cs"), watchSource = ModSource(@"Family\Outings.cs");
        Check(doneSource.Contains("|| !Settings.FamilyOutings || !InWindow(e))") && watchSource.Contains("int mode = InWindow(e) ? OutingsGame.GolfRound() : 0;")
              && watchSource.Contains("OutingRules.InWindow(e.Day, e.FromHour, e.ToHour, TimeHelper.CurrentDay, TimeHelper.CurrentHour)"),
            "outings: a cast line, a selfie, a film and a round of golf credit the armed day out only inside its window");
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
              && game.Contains("building.IsHamptonsHouse()") && !game.Contains("UnlocksFence") && game.Contains("GoingPublic.Mine(reg)") && game.Contains("reg.RentedByPlayer || reg.BuildingOwnedByPlayer"),
            "outings: the golf round and the Hamptons house are read in the one game file, only the player's own rented or owned buildings, each in a try that stands down on a missing member");
        Check(outings.Contains("OutingRules.GolfCounts(Time.unscaledTime - _golfSince, TimeHelper.NowInMinutes() - _golfMinutes, mode == 2)") && outings.Contains("if (counted)")
              && outings.Contains("Finish(c, OutingRules.Golf, 0);"),
            "outings: a golf round is watched from the first look, counted when it has run long enough and credited when it is over, once");
    }

    // What the first round of reading mended: the golf gate is the game's own, the office day tells of a missing desk, the lists are whole on every load path.
    private static void OutingMended()
    {
        string game = ModSource(@"Family\OutingsGame.cs"), links = ModSource(@"Wiring\Wiring.FamilyVisitLinks.cs"), desk = ModSource(@"Sessions\SessionDirector.Desk.cs");
        string day = ModSource(@"Sessions\SessionDirector.Day.cs"), venues = ModSource(@"Leisure\LeisureVenues.cs"), outingLinks = ModSource(@"Wiring\Wiring.FamilyOutingLinks.cs");
        // The game's own way to the course (the golf clubhouse's exit zones, OwnsAHamptonsHouseExitCondition) asks for a building of size t, which is Building.IsHamptonsHouse; the
        // private fence's flag is set on only eight of the sixteen houses a player can hold, so a player with any of the other eight was never offered golf.
        Check(game.Contains("building != null && building.IsHamptonsHouse()") && !game.Contains("UnlocksFence") && !game.Contains("unlocksHamptonsPrivateFence"),
            "outings mended: golf is offered to a player with any Hamptons house the game lets through its clubhouse, not only to one that opens a private fence");
        // The game's marketing and recruitment agencies are special services (suitableBuildingType special, no allowplayercreation tag): the player can never hold one.
        Check(!links.Contains("ba:businesstype_marketingagency") && !links.Contains("ba:businesstype_recruitmentagency") && links.Contains("\"ba:businesstype_lawfirm\""),
            "outings mended: the office day is not listed for firms of a kind the player can neither found nor rent");
        // A quiet kind that could be held with no desk to click is told once, like a kind that waits; one with a desk is still never marked or reminded.
        Check(desk.Contains("quiet++;") && desk.Contains("if (met == 0 && (quiet == 0 || _desk != null))") && desk.Contains("_markDue = due > 0;")
              && day.Contains("_items = -1;   // a kind may have come due or free while the player stands in the office"),
            "outings mended: an office with no desk says so for the day with the children too, and the desk is looked at again every hour the player stands in it");
        Check(venues.Contains("public static void EnsureLandmarks()") && venues.Contains("city.subwayStations != null") && outingLinks.Contains("LeisureVenues.EnsureLandmarks();")
              && outingLinks.IndexOf("LeisureVenues.EnsureLandmarks();", StringComparison.Ordinal) < outingLinks.IndexOf("List<Landmark> all = LeisureVenues.Landmarks;", StringComparison.Ordinal),
            "outings mended: the stations and the hospital are among the landmarks before the Family menu picks one, whether or not a street has been walked since the load");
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
        Check(done.Contains("FamilyTalk.Pay(bill, \"reallife_transaction_family_outing\")") && done.Contains("FamilyBalance.OutingTreat;") && ModSource(@"Family\FamilyBalance.cs").Contains("OutingRules.TreatBill(Prices.At(OutingRules.TreatPerHead))")
              && !outings.Contains("FamilyTalk.Pay") && !offer.Contains("FamilyTalk.Pay"),
            "outings: the only money the mod takes is the treat's, at the restaurant's door at the start's prices, through the party's own transaction; the course and the casting take theirs themselves");
    }

    // The day at the office with the children: who comes, the three ways to spend it, the lunch, and that it is the session framework's own kind.
    private static void OutingOffice()
    {
        bool ages = true;
        for (int age = 0; age <= 19; age++)
        {
            ages &= OutingRules.OfficeEligible(age) == (age >= 5 && age <= 17);
        }
        Check(ages && !OutingRules.OfficeEligible(4.99f) && OutingRules.OfficeEligible(5f) && OutingRules.OfficeEligible(17.99f) && !OutingRules.OfficeEligible(18f) && !OutingRules.OfficeEligible(float.NaN),
            "office: a child of five up to seventeen comes to the office, at every age from 0 to 19, and the limits are exact");
        Check(OutingRules.OfficeGain(OutingRules.OfficeRound) == 6f && OutingRules.OfficeGain(OutingRules.OfficeLunch) == 8f && OutingRules.OfficeGain(OutingRules.OfficeDesk) == 4f
              && OutingRules.OfficeGain(-1) == 6f && OutingRules.OfficeGain(3) == 6f && OutingRules.OfficeGain(OutingRules.OfficeLunch) <= 8f && OutingRules.OfficeGain(OutingRules.OfficeDesk) >= 4f,
            "office: showing them round is 6 points, lunch 8 and their own seat 4, never over the party's 8 or under 4, and a choice out of range reads as the first");
        Check(OutingRules.OfficeMinutes(OutingRules.OfficeRound) == 45 && OutingRules.OfficeMinutes(OutingRules.OfficeLunch) == 75 && OutingRules.OfficeMinutes(OutingRules.OfficeDesk) == 30
              && OutingRules.OfficeMinutes(9) == 45 && OutingRules.OfficeExtraMinutes(OutingRules.OfficeLunch) == 60,
            "office: the three ways take 45, 75 and 30 game minutes with the arriving and leaving, the longest the one that is paid for and worth most");
        // The same minutes through the sessions' own rule, from a kind built as the wiring builds it.
        SessionDef kind = new SessionDef
        {
            Id = OutingRules.OfficeId, Types = new[] { "t" }, Apply = (ask, c) => new SessionOutcome { Done = true, Key = "k" }, EveryDays = 1, BaseMinutes = OutingRules.OfficeBase, Quiet = true, Delegable = false,
            Steps = new[]
            {
                new SessionStep
                {
                    TitleKey = "s",
                    Choices = new[]
                    {
                        new SessionChoice { NameKey = "a", Minutes = OutingRules.OfficeExtraMinutes(OutingRules.OfficeRound) },
                        new SessionChoice { NameKey = "b", Minutes = OutingRules.OfficeExtraMinutes(OutingRules.OfficeLunch) },
                        new SessionChoice { NameKey = "c", Minutes = OutingRules.OfficeExtraMinutes(OutingRules.OfficeDesk) }
                    }
                }
            }
        };
        bool minutes = SessionRules.Whole(kind) && !SessionRules.Waits(kind, true);
        for (int way = 0; way < 3; way++)
        {
            minutes &= SessionRules.Minutes(kind, new[] { way }) == OutingRules.OfficeMinutes(way);
        }
        Check(minutes && OutingRules.OfficeId == "family_visit", "office: the session's minutes are the rules' own for each way, the kind is whole and quiet, and its saved id is kept");
        Check(OutingRules.LunchBill(14, 1) == 28 && OutingRules.LunchBill(14, 2) == 42 && OutingRules.LunchBill(14, 3) == 56 && OutingRules.LunchBill(14, 0) == 14 && OutingRules.LunchBill(-5, 2) == 0
              && OutingRules.LunchBill(28, 2) == 84 && OutingRules.LunchBill(42, 3) == 168 && OutingRules.LunchBill(14, -1) == 14,
            "office: lunch is a price a head for every child who comes and the player, at three price levels, and costs nothing at a price of nothing");
        // The gap rule is the other days out's: the office day after a golf day is a third.
        float whole = OutingRules.Worth(OutingRules.OfficeGain(OutingRules.OfficeLunch), 0, 100, out bool mood0);
        float inside = OutingRules.Worth(OutingRules.OfficeGain(OutingRules.OfficeLunch), 99, 100, out bool mood1);
        float floor = OutingRules.Worth(OutingRules.OfficeGain(OutingRules.OfficeDesk), 100, 100, out bool mood2);
        Check(whole == 8f && mood0 && Math.Abs(inside - 8f / 3f) < 0.0001f && !mood1 && floor >= OutingRules.MinGain && floor < 4f && !mood2,
            "office: the office day is worth the whole gain and the mood after three days or more, a third (never under 1) and no mood inside them, like every other day out");
        Check(OutingRules.OfficeBit == 32 && OutingRules.Kinds.Length == 5 && (OutingRules.OfficeBit & (OutingRules.Bit(OutingRules.Golf) | OutingRules.Bit(OutingRules.Fish) | OutingRules.Bit(OutingRules.Sights)
              | OutingRules.Bit(OutingRules.Film) | OutingRules.Bit(OutingRules.Treat))) == 0 && OutingRules.First(OutingRules.Bit(OutingRules.Treat), OutingRules.Film),
            "office: its record bit is the sixth, apart from the five kinds', so the first office day is told once");
        // Two children at once, as the director credits them: a day apart in the record, each their own gap.
        int[] last = { 0, 99 };
        float[] gain = new float[2];
        for (int i = 0; i < 2; i++)
        {
            gain[i] = OutingRules.Worth(OutingRules.OfficeGain(OutingRules.OfficeRound), last[i], 100, out _);
        }
        Check(gain[0] == 6f && Math.Abs(gain[1] - 2f) < 0.0001f, "office: with two children who come, each is credited by their own last day out: a whole gain for one and a third for the other");
    }

    // The child's ask.
    private static void OutingNudge()
    {
        Check(OutingRules.Nudge(20f, -1, -1, 3f) && !OutingRules.Nudge(20f, -1, -1, 2.99f) && !OutingRules.Nudge(20f, -1, -1, 18f) && OutingRules.Nudge(20f, -1, -1, 17.9f),
            "nudge: a child asks from three years old and not at eighteen");
        Check(OutingRules.Nudge(54.9f, -1, -1, 9f) && !OutingRules.Nudge(55f, -1, -1, 9f) && !OutingRules.Nudge(100f, -1, -1, 9f) && OutingRules.Nudge(0f, -1, -1, 9f),
            "nudge: only a child under 55 points close asks, and the line is exact");
        Check(!OutingRules.Nudge(20f, 7, -1, 9f) && OutingRules.Nudge(20f, 8, -1, 9f) && OutingRules.Nudge(20f, 80, -1, 9f) && OutingRules.Nudge(20f, -1, -1, 9f) && !OutingRules.Nudge(20f, 0, -1, 9f),
            "nudge: a child asks once eight days have gone since their last day out, or when they have never had one, never the day after one");
        Check(!OutingRules.Nudge(20f, -1, 6, 9f) && OutingRules.Nudge(20f, -1, 7, 9f) && !OutingRules.Nudge(20f, -1, 0, 9f) && OutingRules.Nudge(20f, -1, -1, 9f),
            "nudge: nobody asks twice inside a week, whichever child, and the first ask is free");
        int asks = 0, nudged = 0, lastAsk = 0;
        bool spaced = true;
        for (int day = 1; day <= 60; day++)
        {
            if (OutingRules.Nudge(20f, OutingRules.Since(0, day), OutingRules.Since(nudged, day), 9f))
            {
                spaced &= asks == 0 || day - lastAsk >= OutingRules.NudgeEvery;
                nudged = day;
                lastAsk = day;
                asks++;
            }
        }
        Check(asks == 9 && spaced && lastAsk == 57, "nudge: a child nobody takes out asks every seven days and no oftener, nine times in sixty days");
        string days = string.Empty;
        for (int day = 1; day <= 60; day++)
        {
            bool a = OutingRules.Nudge(40f, OutingRules.Since(day > 20 ? 20 : 0, day), OutingRules.Since(0, day), 12f);
            days += a ? "1" : "0";
        }
        Check(days.IndexOf('1', 20) == -1 || days.IndexOf('1', 20) >= 27, "nudge: after a day out the child does not ask again for eight days");
        string nudge = ModSource(@"Family\Outings.Nudge.cs"), calendar = ModSource(@"Family\FamilyCalendar.cs");
        Check(nudge.Contains("public static void Daily(int day)") && nudge.Contains("if (!Settings.FamilyOutings || !Settings.FamilyChildren)") && nudge.Contains("Children.AwayThisWeekend(day)")
              && nudge.Contains("armed != null && armed.Child == i") && nudge.Contains("s.OutingNudgeDay = day;") && nudge.Contains("FamilyText.Message(FamilyPhone.FamilyContact, Asks[(day + i) % Asks.Length]")
              && calendar.Contains("Outings.Daily(day);") && calendar.IndexOf("Outings.Daily(day);", StringComparison.Ordinal) > calendar.IndexOf("Children.Daily(day, elapsed);", StringComparison.Ordinal),
            "nudge: once a game day the family's calendar asks whether a child asks; not with the option off, on a custody weekend or for a child with a day out armed, and the day is kept");
    }

    // The office day and the ask are wired end to end, and Family does not reach into Sessions.
    private static void OutingOfficeWired()
    {
        string links = ModSource(@"Wiring\Wiring.FamilyVisitLinks.cs"), wiring = ModSource(@"Wiring\Wiring.cs"), office = ModSource(@"Family\Outings.Office.cs"), bridges = ModSource(@"Family\FamilyBridges.cs");
        string director = ModSource(@"Family\FamilyDirector.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tests = ModSource(@"Sessions\SessionDirector.Tests.cs"), growing = ModSource(@"Family\Children.Growing.cs");
        string state = ModSource(@"Family\FamilyState.cs");
        Check(links.Contains("Id = OutingRules.OfficeId,") && links.Contains("Quiet = true,") && links.Contains("Delegable = false,") && links.Contains("OwnDesk = true,") && links.Contains("EveryDays = 1,")
              && links.Contains("BaseMinutes = OutingRules.OfficeBase,") && links.Contains("Minutes = OutingRules.OfficeExtraMinutes(way)") && links.Contains("Blocked = ask => FamilyApi.OfficeBlock(),")
              && links.Contains("Subject = ask => FamilyApi.OfficeNames(),") && links.Contains("Pick = (ask, step) => OutingRules.OfficeRound,") && links.Contains("FamilyApi.OfficeDay(way, ask.Name, ask.Day)"),
            "office wired: a quiet kind no manager takes, once a day, at the owner's own desk, whose minutes are the rules', whose page names the children and says why it cannot be held, and whose sound choice is the tour");
        Check(links.Contains("\"ba:businesstype_headquarters\"") && links.Contains("\"ba:businesstype_lawfirm\"") && links.Contains("TechTypes.SoftwareStudio") && links.Contains("FirmsGame.GraphicDesigner")
              && links.Contains("FamilyBridges.OfficeVisit = Hold;") && links.Contains("FamilyBridges.OfficeVisit = null;") && links.Contains("SessionRegistry.Add(_kind);") && links.Contains("SessionRegistry.Remove(OutingRules.OfficeId);"),
            "office wired: the kind is held at the tech firms' offices and the player's headquarters and law firm, put on the list and taken off through the bridge only");
        Check(wiring.Contains("Step(\"a day at the office with the children\", FamilyVisitLinks.Connect);") && wiring.Contains("Step(\"a day at the office with the children\", FamilyVisitLinks.Disconnect);")
              && wiring.IndexOf("FamilyVisitLinks.Connect", StringComparison.Ordinal) > wiring.IndexOf("SessionLinks.Connect", StringComparison.Ordinal)
              && wiring.IndexOf("FamilyVisitLinks.Disconnect", StringComparison.Ordinal) < wiring.IndexOf("SessionLinks.Disconnect", StringComparison.Ordinal),
            "office wired: the kind is connected after the desk sessions and disconnected before them");
        Check(bridges.Contains("public static System.Action<bool> OfficeVisit") && bridges.Contains("Family.Outings.Forget();") && bridges.Contains("public static string OfficeBlock() => Outings.OfficeBlock();")
              && bridges.Contains("public static OfficeResult OfficeDay(int choice, string business, int day)") && bridges.Contains("OfficeVisit = null;")
              && director.Contains("Outings.Hold(true);") && director.Contains("Outings.Hold(false);") && office.Contains("bool want = run && Settings.FamilyOutings && Settings.FamilyChildren && FamilyState.Loaded;")
              && office.Contains("if (want == _visitHeld)"),
            "office wired: family life puts the kind on the list while its option runs and takes it off when it stops, telling Wiring only when that changes, so with the option off no desk offers it");
        Check(office.Contains("string block = OfficeBlock();") && office.Contains("Children.AwayThisWeekend(TimeHelper.CurrentDay)") && office.Contains("\"reallife_family_visit_nobody\"") && office.Contains("\"reallife_family_visit_away\"")
              && office.Contains("\"reallife_family_visit_off\"") && office.Contains("SaveGameManager.Current.Money < lunch") && office.Contains("FamilyTalk.Pay(lunch, \"reallife_transaction_family_outing\")")
              && office.Contains("OutingRules.Worth(full, c.LastOuting, day, out bool mood)") && office.Contains("c.Visits++;") && office.Contains("c.Outings++;") && office.Contains("c.LastOuting = day;")
              && office.Contains("Mathf.Min(100f, c.Closeness + gain)") && office.Contains("FamilyModifiers.Add(FamilyModifiers.Joy);") && office.Contains("Sessions check (family visit): "),
            "office wired: nothing is changed when it cannot be held or lunch cannot be paid; otherwise each child comes by their own gap, closeness stays at 100 or under, the counts and the day are kept and one diagnostics line says so");
        string sessionsDesk = ModSource(@"Sessions\SessionDirector.Desk.cs"), sessionsDay = ModSource(@"Sessions\SessionDirector.Day.cs"), sessionRules = ModSource(@"Sessions\SessionRules.cs");
        Check(links.Contains("Refuses = (ask, choices) => FamilyApi.OfficeCannotPay(") && bridges.Contains("public static string OfficeCannotPay(int choice) => Active ? Outings.OfficeCannotPay(choice) : null;")
              && sessionRules.Contains("public Func<SessionAsk, int[], string> Refuses;") && sessionsDesk.Contains("Blocked(def, ask) ?? Refused(def, ask, choices)")
              && sessionsDay.Contains("def.Refuses(ask, choices)") && office.Contains("public static string OfficeCannotPay(int choice)") && office.Contains("\"reallife_family_visit_poor_begin\"")
              && office.Contains("if (Short(lunch))"),
            "office wired: what the lunch costs is refused when Begin is pressed (the kind's Refuses, asked by the desk's Begins before any time is sat), by the same test the end of the sitting makes");
        Check(office.IndexOf("FamilyTalk.Pay(lunch", StringComparison.Ordinal) < office.IndexOf("c.Closeness = Mathf.Min", StringComparison.Ordinal) && !office.Contains("Sessions."),
            "office wired: lunch is paid before anything moves, so a lunch that cannot be paid changes nothing, and Family never names the Sessions folder");
        bool apart = true;
        foreach (string file in System.IO.Directory.GetFiles(System.IO.Path.GetDirectoryName(ModPath(@"Family\Outings.cs")), "*.cs"))
        {
            string text = System.IO.File.ReadAllText(file);
            apart &= !text.Contains("SessionRegistry") && !text.Contains("SessionDef") && !text.Contains("using RealLifeOverhaul.Sessions");
        }
        Check(apart, "office wired: no file of the Family folder names the sessions' registry or kinds: the two meet only in Wiring");
        Check(tests.Contains("public void TestKind(string id, string noKind)") && tests.Contains("TestKind(MeetingRules.Id, \"reallife_session_test_no_kind\");")
              && mod.Contains("\"reallife_family_test_office\", () => Sessions.SessionDirector.Instance?.TestKind(Family.OutingRules.OfficeId, \"reallife_family_visit_test_no_kind\")"),
            "office wired: the test on the options page makes the day at the office due at the desk you are at, or marks the nearest office, and says why in a notice when it cannot");
        Check(growing.Contains("c.Visits >= 2 ? FirstJobOffice : Milestones[m].Memory") && growing.Contains("\"reallife_family_memory_first_job_office\"") && growing.Contains("new Milestone(16f, 10, FirstJob)"),
            "office wired: a child who has been to the office twice or more has the first job told as one at the office, the same milestone and the same bit");
        int kinds = state.IndexOf("public int OutingKinds;", StringComparison.Ordinal), visits = state.IndexOf("public int Visits;", StringComparison.Ordinal), endChild = state.IndexOf("/// <summary>One line of the memories timeline.", StringComparison.Ordinal);
        int ride = state.IndexOf("public int LastRideTold;", StringComparison.Ordinal), nudge = state.IndexOf("public int OutingNudgeDay;", StringComparison.Ordinal), endSave = state.IndexOf("/// <summary>Family life's per-save state", StringComparison.Ordinal);
        int kept = state.IndexOf("public int RideKept;", StringComparison.Ordinal);
        Check(kinds > 0 && visits > kinds && visits < endChild && kept > visits && kept < endChild && ride > 0 && nudge > ride && nudge < endSave && !state.Contains("Version = 2"),
            "office wired: the visits and then the week's kept mornings are the child's last fields and the day of the ask the save's last, in the same save and version, so an older save reads 0 and none");
        string list = ModSource(@"Meta\FeatureList.Life.cs");
        Check(list.Contains(".Fact(\"family_office_age\"") && list.Contains(".Fact(\"family_office_round\"") && list.Contains(".Fact(\"family_office_lunch\"") && list.Contains(".Fact(\"family_office_desk\"")
              && list.Contains(".Fact(\"family_office_bill\"") && list.Contains(".Fact(\"family_nudge_days\""),
            "office wired: the Guide's figures for the office day and the ask are filled from the code");
    }

    // The office day's and the ask's texts.
    private static void OutingOfficeTexts()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string code = ModSource(@"Wiring\Wiring.FamilyVisitLinks.cs") + ModSource(@"Family\Outings.Office.cs") + ModSource(@"Family\Outings.Nudge.cs") + ModSource(@"Family\Children.Growing.cs");
        var keys = new SortedSet<string>();
        foreach (Match m in Regex.Matches(code, "\"(reallife_family_(?:visit|memory_out_office|memory_first_job_office|outing_nudge)[a-z0-9_]*)\"")) { keys.Add(m.Groups[1].Value); }
        foreach (string k in new[] { "reallife_family_visit_title", "reallife_family_visit_about", "reallife_family_visit_step", "reallife_family_test_office", "reallife_family_visit_test_no_kind", "reallife_session_status_next_one" }) { keys.Add(k); }
        foreach (string way in new[] { "round", "lunch", "desk" })
        {
            keys.Add("reallife_family_visit_" + way);
            keys.Add("reallife_family_visit_" + way + "_trade");
            for (int i = 1; i <= 3; i++) { keys.Add("reallife_family_visit_done_" + way + "_" + i); }
        }
        for (int i = 1; i <= 5; i++) { keys.Add("reallife_family_outing_nudge_" + i); }
        var missing = new List<string>();
        foreach (string key in keys) { if (!en.ContainsKey(key)) { missing.Add(key); } }
        Check(keys.Count >= 33 && missing.Count == 0, "office texts: every text the office day and the ask name is in en.json (" + keys.Count + " keys)" + (missing.Count > 0 ? ", missing " + string.Join(", ", missing) : string.Empty));
        bool plain = true, filled = true, lunchSaid = true, asks = true;
        string bad = string.Empty;
        foreach (string key in keys)
        {
            if (!en.TryGetValue(key, out string text)) { continue; }
            bool notice = key.Contains("_done_") || key.Contains("_nudge_") || key.EndsWith("_off") || key.EndsWith("_away") || key.EndsWith("_nobody") || key.Contains("_poor") || key.Contains("test");
            if (text.Contains("\u2014") || text.Contains("\u2013") || text.Contains(" - ") || text.Contains("!") || text.Contains(";") || (notice && text.Length > 240)) { plain = false; bad = key; }
            if (key.Contains("_visit_done_") && !(text.Contains("{children}") && text.Contains("{figures}"))) { filled = false; bad = key; }
            if (key.Contains("_visit_done_lunch_") && !text.Contains("{lunch}")) { lunchSaid = false; bad = key; }
            if (key.Contains("_nudge_") && !text.Contains("{child}")) { asks = false; bad = key; }
        }
        Check(plain, "office texts: no dash, exclamation mark or semicolon, and no notice over 240 characters" + (bad.Length > 0 ? " (" + bad + ")" : string.Empty));
        Check(filled && lunchSaid && asks, "office texts: every notice of the day names the children and the points that moved, the lunch ones what it cost, and every ask names the child" + (bad.Length > 0 ? " (" + bad + ")" : string.Empty));
        Check(en.TryGetValue("reallife_family_visit_poor_begin", out string poorBegin) && !poorBegin.Contains("{") && poorBegin.Length <= 240 && en["reallife_family_visit_poor"].Contains("{amount}"),
            "office texts: the refusal when Begin is pressed has no placeholder (the desk shows it with no figures), the one at the end of the sitting keeps its amount");
        // The trade-off lines carry their numbers: they must be the rules'.
        Check(en["reallife_family_visit_round_trade"].Contains("45 minutes") && en["reallife_family_visit_round_trade"].Contains("by up to " + (int)OutingRules.OfficeGain(OutingRules.OfficeRound)) && en["reallife_family_visit_round_trade"].Contains("a third of that inside three days")
              && en["reallife_family_visit_lunch_trade"].Contains("75 minutes") && en["reallife_family_visit_lunch_trade"].Contains("by up to " + (int)OutingRules.OfficeGain(OutingRules.OfficeLunch)) && en["reallife_family_visit_lunch_trade"].Contains("a third of that inside three days")
              && en["reallife_family_visit_desk_trade"].Contains("30 minutes") && en["reallife_family_visit_desk_trade"].Contains("by up to " + (int)OutingRules.OfficeGain(OutingRules.OfficeDesk)) && en["reallife_family_visit_desk_trade"].Contains("a third of that inside three days"),
            "office texts: each way says its minutes and its points, and they are the rules' own");
        string guide = en.TryGetValue("reallife_guide_family", out string g) ? g : string.Empty;
        Check(guide.Contains("A day at the office is a desk session") && guide.Contains("<b>A day at the office with the children</b>") && guide.Contains("<b>Show them round</b>") && guide.Contains("<b>Lunch with the team</b>")
              && guide.Contains("<b>Let them sit at your desk</b>") && guide.Contains("{family_office_age}") && guide.Contains("{family_office_bill}") && guide.Contains("{family_nudge_days}") && guide.Contains("<b>Desk sessions</b>"),
            "office texts: the Guide's family page explains the office day, its three ways with their points and lunch, that it needs Desk sessions, and the child's ask");
        foreach (string choice in new[] { "reallife_family_visit_round", "reallife_family_visit_lunch", "reallife_family_visit_desk" })
        {
            Check(en.ContainsKey(choice) && guide.Contains("<b>" + en[choice] + "</b>"), "office texts: the Guide's bold name " + choice + " is a text of the mod");
        }
        string docs = System.IO.File.Exists(DocsPath(@"features\family.md")) ? System.IO.File.ReadAllText(DocsPath(@"features\family.md")) : string.Empty;
        string sessions = System.IO.File.Exists(DocsPath(@"features\desk-sessions.md")) ? System.IO.File.ReadAllText(DocsPath(@"features\desk-sessions.md")) : string.Empty;
        string wiringDocs = System.IO.File.Exists(DocsPath(@"reference\wiring.md")) ? System.IO.File.ReadAllText(DocsPath(@"reference\wiring.md")) : string.Empty;
        Check(docs.Contains("A day at the office") && docs.Contains("family_visit") && docs.Contains("OutingNudgeDay") && docs.Contains("Visits") && sessions.Contains("Quiet kinds") && sessions.Contains("`Quiet`"),
            "office texts: the Family page tells the office day, the ask and the first job's variant, and the desk sessions page the quiet kinds");
        Check(wiringDocs.Contains("FamilyBridges.OfficeVisit") && wiringDocs.Contains("Wiring.FamilyVisitLinks"), "office texts: the wiring page tells the new bridge");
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
        // What the review of 15 Dec found: the words read, the treat and the lunch are the family's own money, and golf is only a page for a house in the Hamptons.
        string offerCode = ModSource(@"Family\Outings.Offer.cs"), doneCode = ModSource(@"Family\Outings.Done.cs"), officeCode = ModSource(@"Family\Outings.Office.cs");
        Check(OutingRules.GapDays == 3 && en["reallife_family_page_outings"].Contains("the last was {text}") && en["reallife_family_page_outings_one"].StartsWith("{child}: 1 day out")
              && en["reallife_family_page_outings_count_one"].StartsWith("{child}: 1 day out") && offerCode.Contains("one ? \"reallife_family_page_outings_count_one\"")
              && offerCode.Contains("one ? \"reallife_family_page_outings_one\"") && !en["reallife_family_outing_set"].Contains(". {day}") && en["reallife_family_outing_set"].Contains("for {day}"),
            "outings: the Family page says 1 day and then days, the last day out reads as a sentence, and the planned notice never starts a sentence with the day's word");
        Check(doneCode.Contains("FamilyState.MoneyOut(bill, 4);") && officeCode.Contains("FamilyState.MoneyOut(lunch, 4);") && !doneCode.Contains("transaction_family_party") && !officeCode.Contains("transaction_family_party")
              && en.ContainsKey("reallife_transaction_family_outing") && en.ContainsKey("reallife_transaction_family_outing_label"),
            "outings: the treat and the office lunch are on the bank statement as a day out, not a birthday party, and count in the Family page's budget");
        Check(offerCode.Contains("(kind != OutingRules.Golf || OutingsGame.HamptonsHouse())")
              && !offerCode.Substring(0, offerCode.IndexOf("private static DialogEntry Arm(", StringComparison.Ordinal)).Contains("reallife_family_outing_golf_house") && offerCode.Contains("reallife_family_outing_golf_house"),
            "outings: golf is not a page of the offer without a house in the Hamptons (a closing page with no way on is never shown), and the refusal remains where a plan is armed");
    }
}
