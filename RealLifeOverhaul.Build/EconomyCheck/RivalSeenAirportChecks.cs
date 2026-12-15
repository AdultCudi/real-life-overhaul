using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.RivalsSeen;

// The rivals at the airport (Scripts/RivalsSeen, the last stage of the holiday flights, run with --rivalseen or --flights): a rival's trip by air, which weeks hold one and how
// often, that no two meet and none begins on a day the rules do not allow, where the rival is on a trip (the terminal on the first morning and the last evening, nowhere in
// between), that nobody goes with the airport not wanted or with no Hamptons, the sightings it gives and their lines, the save with the new place in it, the terminal in the
// city's table, and the places in the source that carry the trip to the world.
internal static partial class Program
{
    private static void SeenAirportChecks()
    {
        SeenTripRules();
        SeenTripWhere();
        SeenTripSightings();
        SeenTripTableAndSave();
        SeenTripSources();
        SeenTripTexts();
    }

    // Every week of four hundred, for forty rivals of each form and tier: when a trip begins and how long it lasts.
    private static void SeenTripRules()
    {
        Check((int)SeenSpot.Airport == 7 && (int)SeenSpot.Count == 8 && (int)SeenSpot.Late == 6 && (int)SeenSpot.Hamptons == 5 && (int)SeenSpot.Nowhere == 0,
            "rivals at the airport: the new place is number 7 at the end of the saved places, and no number moved");
        bool same = true, bounded = true, noTrouble = true, noMeans = true, workingStart = true, noMeet = true, noBack = true, wholeTrip = true;
        int[,] begun = new int[3, SeenCatalogue.Tiers];
        int[,] weeks = new int[3, SeenCatalogue.Tiers];
        int longest = 0, shortest = 99;
        for (int who = 0; who < 40; who++)
        {
            for (int form = 0; form < 3; form++)
            {
                for (int tier = 0; tier < SeenCatalogue.Tiers; tier++)
                {
                    bool house = who % 2 == 0;
                    var f = (SeenForm)form;
                    int chance = SeenRules.TripChance(f, tier, house);
                    noTrouble &= f != SeenForm.Trouble || chance == 0;
                    noMeans &= !(f == SeenForm.Thriving && !house && tier < SeenCatalogue.HamptonsTier) || chance == 0;
                    int lastEnd = -1000;
                    bool wasBeginning = false;
                    for (int week = 0; week < 400; week++)
                    {
                        int monday = 1 + week * 7;
                        bool begins = false;
                        for (int d = 0; d < 7; d++)
                        {
                            bool in1 = SeenRules.Trip(77, who, f, tier, house, monday + d, out int first, out int last);
                            bool in2 = SeenRules.Trip(77, who, f, tier, house, monday + d, out int first2, out int last2);
                            same &= in1 == in2 && first == first2 && last == last2;
                            if (!in1 || first != monday + d)
                            {
                                continue;
                            }
                            begins = true;
                            int length = last - first + 1;
                            bounded &= length >= SeenCatalogue.TripDaysLeast && length <= SeenCatalogue.TripDaysMost && chance > 0;
                            workingStart &= SeenRules.Weekday(first) < SeenRules.Saturday;
                            noMeet &= first > lastEnd;
                            lastEnd = last;
                            longest = Math.Max(longest, length);
                            shortest = Math.Min(shortest, length);
                            for (int k = first; k <= last; k++)
                            {
                                wholeTrip &= SeenRules.Trip(77, who, f, tier, house, k, out int f2, out int l2) && f2 == first && l2 == last;
                            }
                            wholeTrip &= !SeenRules.Trip(77, who, f, tier, house, first - 1, out int _, out int before) || before < first;
                        }
                        noBack &= !(begins && wasBeginning);
                        wasBeginning = begins;
                        if (chance > 0)
                        {
                            weeks[form, tier]++;
                            begun[form, tier] += begins ? 1 : 0;
                        }
                    }
                }
            }
        }
        Check(same, "rivals at the airport: a rival's trip is the same on every ask, a hash of the save's seed, the rival and the day, so every machine and every load gives it");
        Check(noTrouble && noMeans, "rivals at the airport: a rival in trouble never goes, nor does a thriving one with neither a house in the Hamptons nor the means for one");
        Check(bounded && wholeTrip && shortest == SeenCatalogue.TripDaysLeast && longest == SeenCatalogue.TripDaysMost,
            "rivals at the airport: a trip lasts " + SeenCatalogue.TripDaysLeast + " to " + SeenCatalogue.TripDaysMost + " days (" + shortest + " to " + longest + " seen) and every day of it names the same trip");
        Check(workingStart && noMeet && noBack, "rivals at the airport: a trip begins on a working day, two trips never meet, and no two weeks in a row both begin one");
        int thrivingBegun = 0, thrivingWeeks = 0, steadyBegun = 0, steadyWeeks = 0, lowSteady = 0;
        for (int tier = 0; tier < SeenCatalogue.Tiers; tier++)
        {
            thrivingBegun += begun[(int)SeenForm.Thriving, tier];
            thrivingWeeks += weeks[(int)SeenForm.Thriving, tier];
            steadyBegun += begun[(int)SeenForm.Steady, tier];
            steadyWeeks += weeks[(int)SeenForm.Steady, tier];
            lowSteady += tier < SeenCatalogue.SteadyTripTier ? begun[(int)SeenForm.Steady, tier] : 0;
        }
        double thriving = thrivingWeeks > 0 ? thrivingBegun * 100.0 / thrivingWeeks : 0, steady = steadyWeeks > 0 ? steadyBegun * 100.0 / steadyWeeks : 0;
        Check(thriving > 4.0 && thriving < 7.5 && steady > 1.2 && steady < 2.8 && lowSteady == 0,
            "rivals at the airport: a thriving rival with the means goes in " + thriving.ToString("0.0", CultureInfo.InvariantCulture) + " percent of weeks (about 5.6) and a steady one of tier "
            + SeenCatalogue.SteadyTripTier + " up in " + steady.ToString("0.0", CultureInfo.InvariantCulture) + " (about 2), a poorer steady rival never");
        Check(SeenCatalogue.ThrivingTrip == 60 && SeenCatalogue.SteadyTrip == 20 && SeenCatalogue.TripDaysLeast == 3 && SeenCatalogue.TripDaysMost == 6
              && SeenCatalogue.TripOutFrom == 7 && SeenCatalogue.TripOutTo == 9 && SeenCatalogue.TripBackFrom == 18 && SeenCatalogue.TripBackTo == 20,
            "rivals at the airport: the figures are the design's, 6 and 2 percent a week, 3 to 6 days, 07:00 to 09:00 out and 18:00 to 20:00 back");
        int most = 0;
        for (int who = 0; who < 200; who++)
        {
            for (int year = 0; year < 5; year++)
            {
                int count = 0;
                for (int d = 0; d < 364; d++)
                {
                    int day = 1 + year * 364 + d;
                    count += SeenRules.Trip(5, who, SeenForm.Thriving, 4, true, day, out int first, out int _) && first == day ? 1 : 0;
                }
                most = Math.Max(most, count);
            }
        }
        Check(most >= 1 && most <= 12, "rivals at the airport: no rival is away more than a handful of times in a year (" + most + " the most in 1000 rival-years of the keenest travellers)");
    }

    // The week of one rival: who is where on the days of a trip.
    private static void SeenTripWhere()
    {
        bool offByDefault = true, noCoast = true, goneNowhere = true, onlyAtTheEnds = true, away = true, ends = true, outHours = true, backHours = true, trouble = true, sameWeek = true;
        int trips = 0, outSeen = 0, backSeen = 0;
        for (int who = 0; who < 30; who++)
        {
            for (int form = 0; form < 3; form++)
            {
                var f = (SeenForm)form;
                for (int tier = 0; tier < SeenCatalogue.Tiers; tier++)
                {
                    bool house = who % 3 == 0;
                    for (int day = 1; day <= 120; day++)
                    {
                        bool onTrip = SeenRules.Trip(11, who, f, tier, house, day, out int first, out int last);
                        trips += onTrip && day == first ? 1 : 0;
                        for (int hour = 0; hour < 24; hour++)
                        {
                            SeenWhere without = SeenRules.Where(11, who, f, tier, house, false, day, hour);
                            SeenWhere with = SeenRules.Where(11, who, f, tier, house, false, day, hour, true, true);
                            offByDefault &= without.Spot != SeenSpot.Airport && SeenRules.Where(11, who, f, tier, house, false, day, hour, true, false).Spot == without.Spot;
                            noCoast &= SeenRules.Where(11, who, f, tier, house, false, day, hour, false, true).Spot != SeenSpot.Airport;
                            goneNowhere &= SeenRules.Where(11, who, f, tier, house, true, day, hour, true, true).Spot == SeenSpot.Nowhere;
                            trouble &= f != SeenForm.Trouble || with.Spot == without.Spot;
                            if (!onTrip)
                            {
                                sameWeek &= with.Spot == without.Spot && with.Grade == without.Grade && with.Alone == without.Alone;
                                continue;
                            }
                            bool leaving = day == first && hour >= SeenCatalogue.TripOutFrom && hour < SeenCatalogue.TripOutTo;
                            bool back = day == last && hour >= SeenCatalogue.TripBackFrom && hour < SeenCatalogue.TripBackTo;
                            if (with.Spot == SeenSpot.Airport)
                            {
                                onlyAtTheEnds &= leaving || back;
                                outSeen += leaving ? 1 : 0;
                                backSeen += back ? 1 : 0;
                            }
                            else
                            {
                                away &= with.Spot == SeenSpot.Nowhere;   // away: not at the office, a table, the beach or the Hamptons
                            }
                            ends &= with.Spot == (leaving || back ? SeenSpot.Airport : SeenSpot.Nowhere);
                            outHours &= !leaving || hour == 7 || hour == 8;
                            backHours &= !back || hour == 18 || hour == 19;
                        }
                    }
                }
            }
        }
        Check(trips > 50 && outSeen > 50 && backSeen > 50, "rivals at the airport: the draw gives trips to look at: " + trips + " trips, " + outSeen + " hours out and " + backSeen + " back");
        Check(offByDefault, "rivals at the airport: with the airport not wanted nobody is ever at it, and the week is the week it always was");
        Check(noCoast, "rivals at the airport: in a city without the Hamptons nobody goes, the airport being theirs");
        Check(goneNowhere && trouble, "rivals at the airport: somebody gone is nowhere, and a rival in trouble keeps the week they always had");
        Check(onlyAtTheEnds && ends && outHours && backHours,
            "rivals at the airport: a rival is at the terminal in the two hours of the first morning and the two of the last evening, and at no other time of the trip");
        Check(away, "rivals at the airport: between the two they are away, at no office, table, beach or house in the Hamptons");
        Check(sameWeek, "rivals at the airport: outside a trip the week is exactly the same with the airport wanted as without");
        Check(SeenCatalogue.TripOutTo <= SeenCatalogue.WorkFrom && SeenCatalogue.TripBackFrom >= SeenCatalogue.ThrivingLeaves && SeenCatalogue.TripBackTo <= SeenCatalogue.DinnerTo,
            "rivals at the airport: the first morning ends as the office opens and the last evening begins after a thriving rival's day");
        // the hour's list with the airport wanted holds somebody at the terminal among the others
        SeenCity city = SeenTown();
        List<SeenSubject> subjects = SeenCast().Where(s => !s.Tycoon).ToList();
        SeenOffices(subjects);
        var file = new SeenFile { Seed = 41, Coast = true, Airport = true };
        int dueAtGate = 0, other = 0;
        var due = new List<SeenDue>();
        for (int day = 1; day <= 400; day++)
        {
            for (int s = 0; s < subjects.Count; s++)
            {
                subjects[s].Figure = SeenWeekFigure(300000 + s * 20000, 12, 10, day);
                subjects[s].Hamptons = s % 2 == 0;
            }
            SeenDay.Run(file, subjects, day, 1000, city);
            file.Notes.Clear();
            foreach (int hour in new[] { 7, 8, 12, 18, 19 })
            {
                SeenRules.Due(file, subjects, day, hour, due);
                dueAtGate += due.Count(d => d.Where.Spot == SeenSpot.Airport);
                other += due.Count(d => d.Where.Spot != SeenSpot.Airport);
            }
        }
        Check(dueAtGate > 0 && other > 0, "rivals at the airport: the hour's list names rivals at the terminal among the others: " + dueAtGate + " at the gate in 400 days");
    }

    // The day's sightings and their lines.
    private static void SeenTripSightings()
    {
        SeenCity city = SeenTown();
        int planned = 0, plannedOut = 0, plannedBack = 0, wrongHour = 0, wrongForm = 0, offNotes = 0;
        for (int who = 0; who < 30; who++)
        {
            var subjects = new List<SeenSubject> { SeenOwner("a" + who.ToString(CultureInfo.InvariantCulture), 300000, 250000, 3, 3, true) };
            var file = new SeenFile { Seed = 7, Coast = true, Airport = true };
            var off = new SeenFile { Seed = 7, Coast = true, Airport = false };
            for (int day = 1; day <= 500; day++)
            {
                subjects[0].Figure = SeenWeekFigure(300000, 12, 10, day);
                SeenDay.Run(file, subjects, day, 1000, city);
                SeenDay.Run(off, subjects, day, 1000, city);
                foreach (SeenNote n in file.Notes.Where(n => n.Day == day && n.Spot == SeenSpot.Airport))
                {
                    planned++;
                    bool morning = n.Hour == SeenCatalogue.TripOutFrom + 1, evening = n.Hour == SeenCatalogue.DinnerFrom;
                    plannedOut += morning ? 1 : 0;
                    plannedBack += evening ? 1 : 0;
                    wrongHour += morning || evening ? 0 : 1;
                    wrongForm += n.Form == SeenForm.Trouble ? 1 : 0;
                }
                offNotes += off.Notes.Count(n => n.Spot == SeenSpot.Airport);
                file.Notes.Clear();
                off.Notes.Clear();
            }
        }
        Check(planned > 20 && plannedOut > 5 && plannedBack > 5, "rivals at the airport: the days do write the trips up, both the leaving and the coming back: " + planned + " sightings (" + plannedOut + " out, " + plannedBack + " back)");
        Check(wrongHour == 0 && wrongForm == 0 && offNotes == 0,
            "rivals at the airport: a sighting there is made only at the first morning's hour or the last evening's, never of a rival in trouble, and never with the airport not wanted");
        // the line of a sighting: the morning's and the evening's, by how the business does; none for a rival in trouble
        Dictionary<string, string> words = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        string[] keys =
        {
            SeenCatalogue.PlaceLines[(int)SeenSpot.Airport][(int)SeenForm.Steady], SeenCatalogue.PlaceLines[(int)SeenSpot.Airport][(int)SeenForm.Thriving],
            SeenCatalogue.AirportBackLines[(int)SeenForm.Steady], SeenCatalogue.AirportBackLines[(int)SeenForm.Thriving]
        };
        Check(keys.All(k => k.Length > 0) && keys.Distinct().Count() == 4 && SeenCatalogue.PlaceLines[(int)SeenSpot.Airport][(int)SeenForm.Trouble].Length == 0
              && SeenCatalogue.AirportBackLines[(int)SeenForm.Trouble].Length == 0 && SeenCatalogue.AirportBackLines.Length == (int)SeenForm.Count,
            "rivals at the airport: four lines, off and back for a steady and a thriving rival, and none for one in trouble");
        SeenNote Note(int hour, SeenForm form) => new SeenNote { Day = 20, Hour = hour, Kind = SeenNoteKind.Place, Spot = SeenSpot.Airport, Form = form, Key = "ga", Name = "Avery Stone" };
        Check(SeenDay.LineKey(Note(8, SeenForm.Thriving)) == keys[1] && SeenDay.LineKey(Note(8, SeenForm.Steady)) == keys[0] && SeenDay.LineKey(Note(19, SeenForm.Thriving)) == keys[3]
              && SeenDay.LineKey(Note(19, SeenForm.Steady)) == keys[2] && SeenDay.LineKey(Note(8, SeenForm.Trouble)).Length == 0 && SeenDay.LineKey(Note(19, SeenForm.Trouble)).Length == 0
              && SeenDay.LineKey(Note(SeenCatalogue.TripBackLineFrom - 1, SeenForm.Steady)) == keys[0] && SeenDay.LineKey(Note(SeenCatalogue.TripBackLineFrom, SeenForm.Steady)) == keys[2],
            "rivals at the airport: a morning's sighting says the rival is off, an evening's that they are back, and one of a rival in trouble says nothing");
        var every = new List<string>();
        SeenLines.Keys(every);
        Check(keys.All(k => every.Contains(k)), "rivals at the airport: every line of a sighting there is among the keys the texts are checked by");
        string said = SeenLines.Line(Note(8, SeenForm.Thriving), new SeenWords(words));
        Check(said.Contains("Avery Stone") && !said.Contains("{") && said.Contains("Hamptons Airport"), "rivals at the airport: a sighting's line names the rival and the terminal: " + said);
        // an airport note is dropped unsent once the airport is no longer wanted, a day's other notes go out as ever
        var one = new List<SeenSubject> { SeenOwner("c1", 300000, 250000, 3, 3, true) };
        var f2 = new SeenFile { Seed = 3, Coast = true, Airport = false, Day = 20, Hour = 6 };
        f2.Notes.Add(new SeenNote { Day = 20, Hour = 8, Kind = SeenNoteKind.Place, Spot = SeenSpot.Airport, Form = SeenForm.Thriving, Key = "gc1", Name = "Owner c1" });
        f2.Notes.Add(new SeenNote { Day = 20, Hour = 8, Kind = SeenNoteKind.Place, Spot = SeenSpot.Lunch, Form = SeenForm.Thriving, Key = "gc1", Name = "Owner c1", Place = "Eatery" });
        var sent = new List<SeenNote>();
        int went = SeenDay.Hour(f2, one, 20, 9, n => sent.Add(n));
        Check(went == 1 && sent.Count == 1 && sent[0].Spot == SeenSpot.Lunch && f2.Notes.Count == 1,
            "rivals at the airport: with the airport switched off since the morning a sighting there goes unsent, and another sighting still goes out");
        var f3 = new SeenFile { Seed = 3, Coast = true, Airport = true, Day = 20, Hour = 6 };
        f3.Notes.Add(new SeenNote { Day = 20, Hour = 8, Kind = SeenNoteKind.Place, Spot = SeenSpot.Airport, Form = SeenForm.Thriving, Key = "gc1", Name = "Owner c1" });
        sent.Clear();
        Check(SeenDay.Hour(f3, one, 20, 9, n => sent.Add(n)) == 1 && sent.Count == 1 && sent[0].Spot == SeenSpot.Airport, "rivals at the airport: with the airport wanted its sighting goes out at its hour");
        Check(SeenDay.HourCount == 5 && SeenDay.HourAt(0) == 12 && SeenDay.HourAt(1) == 19 && SeenDay.HourAt(2) == 17 && SeenDay.HourAt(3) == 11 && SeenDay.HourAt(4) == 8 && SeenDay.HourAt(5) == -1,
            "rivals at the airport: the hours a sighting may be written at are the four it had and 08:00, the first morning's, last");
    }

    // The terminal in the city's table, and the save.
    private static void SeenTripTableAndSave()
    {
        var table = new SeenTable();
        var gate = new object();
        var f = new SeenFile { Seed = 5, Coast = true, Airport = true };
        SeenSubject s = SeenOwner("d1", 300000, 250000);
        var due = new SeenDue { Where = new SeenWhere { Spot = SeenSpot.Airport } };
        Check(table.Venue(f, s, due, 3, 8, out string none, out float _, out float _) == null && table.Gate == null && none.Length == 0,
            "rivals at the airport: with no terminal read the rival has nowhere to stand and nothing is put out");
        table.SetGate(gate, -2139f, -1270f);
        object at = table.Venue(f, s, due, 3, 8, out string name, out float x, out float z);
        Check(ReferenceEquals(at, gate) && ReferenceEquals(table.Gate, gate) && x == -2139f && z == -1270f && name.Length == 0,
            "rivals at the airport: the hour's place for a rival at the airport is the terminal, where the game sets riders down, with no name of a business");
        var places = new List<SeenDue>();
        var two = new List<SeenSubject> { s };
        SeenOffices(two);
        var file = new SeenFile { Seed = 41, Coast = true, Airport = true };
        SeenCity city = SeenTown();
        int placed = 0, noBuilding = 0;
        for (int day = 1; day <= 300; day++)
        {
            two[0].Figure = SeenWeekFigure(300000, 12, 10, day);
            two[0].Hamptons = true;
            SeenDay.Run(file, two, day, 1000, city);
            file.Notes.Clear();
            foreach (int hour in new[] { 7, 8, 18, 19 })
            {
                table.Places(file, two, day, hour, places);
                placed += places.Count(d => d.Where.Spot == SeenSpot.Airport && ReferenceEquals(d.Building, gate) && d.X == -2139f && d.Z == -1270f);
                noBuilding += places.Count(d => d.Where.Spot == SeenSpot.Airport && d.Building == null);
            }
        }
        Check(placed > 0 && noBuilding == 0, "rivals at the airport: the hour's places hand the world the terminal for a rival at the airport: " + placed + " places in 300 days");
        table.SetGate(null, 5f, 5f);
        object gone = table.Venue(f, s, due, 3, 8, out string _, out float gx, out float gz);
        Check(gone == null && table.Gate == null && gx == 0f && gz == 0f, "rivals at the airport: with the airport no longer wanted the terminal is taken from the table");
        table.SetGate(gate, 1f, 2f);
        table.Forget();
        Check(table.Gate == null, "rivals at the airport: a table forgotten forgets the terminal, to be read again with the day");
        // the save: a sighting at the airport comes back whole, and written again it is the same line
        var save = new SeenFile { Seed = 9, Day = 30, Hour = 8, PlayerDay = 20 };
        save.Records.Add(new SeenRecord { Key = "ga", Name = "Ann", Form = SeenForm.Thriving, Tier = 4, MarkDay = 29 });
        save.Notes.Add(new SeenNote { Day = 30, Hour = 8, Kind = SeenNoteKind.Place, Spot = SeenSpot.Airport, Form = SeenForm.Thriving, Key = "ga", Name = "Ann", Posted = true });
        string line = SeenStore.Write(save);
        SeenFile back = SeenStore.Read(line, out int version);
        Check(back != null && version == SeenStore.Version && back.Notes.Count == 1 && back.Notes[0].Spot == SeenSpot.Airport && back.Notes[0].Hour == 8 && back.Notes[0].Form == SeenForm.Thriving
              && back.Notes[0].Name == "Ann" && SeenStore.Write(back) == line && !back.Airport,
            "rivals at the airport: a sighting at the airport comes back whole from the save, and the file's wish for the airport is never saved");
        // a save of before, with no airport in it, loads unchanged; a place this build does not know is left out as ever
        string old = "v=1^h:7|40|9|-1000^r:ga|Ann|100|90|3|3|36|2|1|2|ba%3Acar|30|45|39|4|39^n:40|12|0|6|1|1|ga|Ann|Firm|Place|D|car|old";
        SeenFile o = SeenStore.Read(old, out int _);
        SeenFile future = SeenStore.Read("v=1^h:7|40|9|-1000^n:40|12|0|8|1|1|ga|Ann|F|P|D|c|o;40|12|0|7|1|1|ga|Ann|F|P|D|c|o", out int _);
        Check(o != null && o.Notes.Count == 1 && o.Notes[0].Spot == SeenSpot.Late && future != null && future.Notes.Count == 1 && future.Notes[0].Spot == SeenSpot.Airport,
            "rivals at the airport: a save of before loads as it was, the new place is read and one past it is left out");
    }

    // The places in the source that carry the trip to the world, and the rules it keeps.
    private static void SeenTripSources()
    {
        string game = ModSource(@"RivalsSeen\SeenGame.cs"), world = ModSource(@"RivalsSeen\SeenDirector.World.cs"), director = ModSource(@"RivalsSeen\SeenDirector.cs");
        string bridges = ModSource(@"RivalsSeen\SeenBridges.cs"), links = ModSource(@"Wiring\Wiring.SeenLinks.cs"), table = ModSource(@"RivalsSeen\SeenTable.cs");
        string tests = ModSource(@"RivalsSeen\SeenDirector.Tests.cs"), guide = ModSource(@"RivalsSeen\SeenGuide.cs"), rules = ModSource(@"RivalsSeen\SeenRules.cs"), day = ModSource(@"RivalsSeen\SeenDay.cs");
        Check(links.Contains("SeenBridges.Gate = AirportGate;") && links.Contains("Terminals.Airport") && links.Contains("!Settings.Holidays || !Settings.HolidayFlights || GoingPublic.ClockShared")
              && bridges.Contains("public static Func<SeenGate> Gate;") && bridges.Contains("Gate = null;") && game.Contains("HasCoast() && SeenBridges.Gate != null ? SeenBridges.Gate() : null"),
            "rivals at the airport: the terminal comes through a bridge, only with the holidays and their flights on, no shared clock, a terminal found and the Hamptons in the city");
        Check(director.Contains("_file.Airport = SeenGame.ReadGate(SeenGame.City.Table);") && world.Contains("_file.Airport = SeenGame.ReadGate(SeenGame.City.Table);")
              && director.IndexOf("_file.Airport = SeenGame.ReadGate", StringComparison.Ordinal) > director.IndexOf("SeenGame.City.Refresh(_subjects)", StringComparison.Ordinal),
            "rivals at the airport: the airport is asked again when the day passes (after the city's table is made) and as each hour turns");
        Check(world.Contains("SeenGame.GateStand(d.Building, false, out at, out front, out face) : SeenGame.DoorStand(d.Building, false, out at, out front, out face)")
              && world.Contains("d.Where.Spot != SeenSpot.Airport;") && game.Contains("public static bool GateStand(object terminal, bool test,") && game.Contains("ReferenceEquals(gate.Handle, terminal)")
              && game.Contains("CitySpots.Stand(front + along * (side * metres), 0.35f, out spot) && SeenRules.MayStand(CitySpots.InView(spot), test)"),
            "rivals at the airport: a rival at the airport stands by the terminal on the walking ground beside where riders are set down (and out of view), and a meal's open-door test is not asked of it");
        Check(game.Contains("CitySpots.OffPavement = off;") && game.Contains("finally"), "rivals at the airport: the counts of refusals the living city keeps are given back as found");
        Check(table.Contains("case SeenSpot.Airport:") && table.Contains("return _gate;") && table.Contains("_gate = null;"), "rivals at the airport: the table gives the terminal for the airport and forgets it with the rest");
        Check(guide.Contains("\"reallife_seen_test_btn_head\", \"reallife_seen_test_btn_back\",") && guide.Contains("\"reallife_seen_test_btn_airport\")")
              && guide.Contains("AddButton(\"reallife_seen_test_btn_airport\", () => SeenDirector.Instance?.TestAirport())") && tests.Contains("public void TestAirport()")
              && tests.Contains("reallife_seen_test_airport_none") && tests.Contains("reallife_seen_test_airport_far") && tests.Contains("TestRefusals.Street()")
              && tests.Contains("Rivals seen check (test, at the airport)"),
            "rivals at the airport: a test entry on the options page puts a rival by the terminal, or says why not, and logs its check line");
        Check(guide.Contains("\"seen_trip_least\"") && guide.Contains("\"seen_trip_most\""), "rivals at the airport: the Guide's days of a trip are facts filled from the catalogue");
        Check(rules.Contains("bool coast = true, bool airport = false") && rules.Contains("airport && coast && Trip(") && rules.Contains("f.Coast, f.Airport"),
            "rivals at the airport: the trip is read only with the airport wanted and the Hamptons in the city");
        Check(day.Contains("n.Spot == SeenSpot.Airport && n.Kind == SeenNoteKind.Place && !f.Airport") && day.Contains("SeenCatalogue.TripOutFrom + 1"),
            "rivals at the airport: the first morning's hour is one a sighting may be written at, and an airport sighting goes unsent when the airport is not wanted");
        // nothing a frame, nothing of the game's in the rules, nothing of the player's or the rival's money or business
        int from = game.IndexOf("public static bool ReadGate", StringComparison.Ordinal), to = game.IndexOf("public static bool GateStand", StringComparison.Ordinal);
        string readGate = from >= 0 && to > from ? game.Substring(from, to - from) : "?";
        Check(!rules.Contains("UnityEngine") && !table.Contains("UnityEngine") && !readGate.Contains("Find") && !readGate.Contains("Money") && !readGate.Contains("Registration") && readGate.Length > 100,
            "rivals at the airport: the rules and the table are game-free, and reading the terminal searches nothing and touches no money, building or registration");
    }

    // The texts of the stage, in English: tags, names, length, no dashes.
    private static void SeenTripTexts()
    {
        Dictionary<string, string> words = LoadWords(System.IO.Path.Combine(DesignLocales, "en.json"));
        string[] lines = { "reallife_seen_line_airport_steady", "reallife_seen_line_airport_thriving", "reallife_seen_line_airport_back_steady", "reallife_seen_line_airport_back_thriving" };
        bool lengths = true, plain = true, names = true;
        foreach (string k in lines)
        {
            bool there = words.TryGetValue(k, out string v) && v.Length > 0;
            lengths &= there && v.Length <= 170;
            plain &= there && !v.Contains('!') && !v.Contains((char)0x2014) && !v.Contains((char)0x2013) && !v.Contains(" - ") && !v.Contains(';');
            names &= there && v.Contains("{name}") && !v.Contains("{place}");
        }
        Check(lengths && plain && names, "rivals at the airport: the four lines are in English, at most 170 characters, with the rival's name, no dash, exclamation mark or semicolon");
        string[] notices = { "reallife_seen_test_airport", "reallife_seen_test_airport_none", "reallife_seen_test_airport_far" };
        Check(notices.All(k => words.TryGetValue(k, out string v) && v.Length > 0 && v.Length <= 240 && !v.Contains('!') && !v.Contains(" - ")) && words.ContainsKey("reallife_seen_test_btn_airport")
              && words.ContainsKey("reallife_seen_spot_airport"), "rivals at the airport: the test's button and notices and the place's name are in English, each notice at most 240 characters");
        Check(words["reallife_seen_test_airport_far"].Contains("{metres}") && words["reallife_seen_test_airport_far"].Contains("{near}") && words["reallife_seen_test_airport"].Contains("{name}"),
            "rivals at the airport: the test's notices keep their {names}");
        string guide = words["reallife_guide_rivals_seen"], travel = words["reallife_guide_travel"];
        Check(guide.Contains("# Trips by air") && guide.Contains("{seen_trip_least}") && guide.Contains("{seen_trip_most}")
              && guide.IndexOf("# Trips by air", StringComparison.Ordinal) < guide.IndexOf("# Sightings", StringComparison.Ordinal)
              && travel.Contains("Rivals fly too.") && travel.Contains("<b>" + words["reallife_seen_enabled"] + "</b>"),
            "rivals at the airport: the Guide says what rivals do at the terminal, in the rivals' page and in the travel page, and names the option by its own text");
        string docs = System.IO.File.ReadAllText(System.IO.Path.Combine(RepoRoot(), "docs", "features", "rivals-seen.md"));
        string flights = System.IO.File.ReadAllText(System.IO.Path.Combine(RepoRoot(), "docs", "features", "travel.md"));
        Check(docs.Contains("## Trips by air") && docs.Contains("`SeenSpot.Airport = 7`") && flights.Contains("rivals-seen.md"),
            "rivals at the airport: the docs pages say how the rivals' trips work and the travel page points to them");
    }
}
