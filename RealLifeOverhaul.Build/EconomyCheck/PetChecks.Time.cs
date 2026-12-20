using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Pets;
using RealLifeOverhaul.Ui;

// Pets, the second file of --pets: the time the animals do not live through (the feature off, a save played without it, no home left, a clock that jumped), an age that stands
// still and is let go again, the home that is theirs, what is had once and not again for nothing (a stroke, the jabs), each chance of a meeting by itself, the counter of a shop
// that was shut, a show that went by, the year's sum of the policy; and that the director, the pages and the city map go by those rules.
internal static partial class Program
{
    // The figures of the records that are a day or an hour of the game's, moved on by a wait; every other one stays.
    private static readonly string[] PetDays = { "Born", "Adopted", "IllSince", "LastCheck", "JabsUntil", "LastFed", "LastPlay", "LastGroom", "LastWalk", "LastTouch" };
    private static readonly string[] PetAlways = { "Born", "Adopted", "LastCheck" };
    private static readonly string[] PetHours = { "Ate", "Stroked" };
    private static readonly string[] PetSaveDays = { "LastDay", "DueDay", "PlanSince", "PlanDue", "LandlordDay", "RemarkDay" };
    private static readonly string[] PetSaveHours = { "LastStamp" };

    private static PetSave PetCopy(PetSave s) => PetStore.Read(PetStore.Write(s), out _);

    // A save in the middle of everything: a dog with every date set, an old cat born before the first day, a hamster nothing was ever done for.
    private static PetSave PetMidway()
    {
        var s = new PetSave
        {
            Seed = 77, LastDay = 400, LastStamp = 9610, NextId = 4, Meals = 5, Due = 14, DueDay = 401, Plan = 2, PlanSince = 390, PlanDue = 403, PlanYear = 6, PlanPaid = 321,
            ShowDay = 412, ShowPet = 1, ShowLast = 392, ShowPlace = 2, CounterPlace = "Main Street~4", CounterLevel = 1, CounterDay = 400, OfferWeek = 57, OfferTaken = 3,
            LandlordDay = 396, RemarkDay = 380, HomePlace = "Elm Street~31"
        };
        s.Pets.Add(new PetRecord
        {
            Id = 1, Kind = PetCatalogue.Retriever, Name = "Biscuit", Born = 200, Adopted = 260, LifeDays = 750, TraitA = 0, TraitB = 4, Food = 60, Fun = 50, Coat = 40, Mess = 30,
            Health = 80, Bond = 300, Training = 40, Ill = (int)PetIllness.Mild, IllSince = 398, LastCheck = 360, JabsUntil = 420, LastFed = 400, LastPlay = 399, LastGroom = 398,
            LastWalk = 397, LastTouch = 400, Walks = 5, Metres = 900, Ate = 9600, Stroked = 9609
        });
        s.Pets.Add(new PetRecord { Id = 2, Kind = PetCatalogue.Tabby, Name = "Mochi", Born = -200, Adopted = 10, LifeDays = 900, TraitA = 3, TraitB = 6, LastCheck = 380, LastTouch = 399 });
        s.Pets.Add(new PetRecord { Id = 3, Kind = PetCatalogue.Hamster, Name = "Pip", Born = 0, Adopted = 1, LifeDays = 1000, TraitA = 1, TraitB = 2 });
        return s;
    }

    // Every whole figure of a record that is not where a wait of so many days and hours should have left it (0 is "never" and stays so, but for the days every
    // animal has: of its birth, its arrival and its last check).
    private static string PetMoved(object was, object now, string[] days, string[] hours, int byDays, int byHours)
    {
        string wrong = string.Empty;
        foreach (System.Reflection.FieldInfo f in was.GetType().GetFields().Where(x => !x.IsStatic && x.FieldType == typeof(int)))
        {
            int before = (int)f.GetValue(was), after = (int)f.GetValue(now);
            int by = before == 0 && !PetAlways.Contains(f.Name) ? 0 : days.Contains(f.Name) ? byDays : hours.Contains(f.Name) ? byHours : 0;
            wrong += after == before + by ? string.Empty : " " + f.Name + " " + before + " to " + after + ";";
        }
        return wrong;
    }

    private static void PetWaitChecks()
    {
        const int year = 60;
        PetSave was = PetMidway(), s = PetCopy(was);
        PetRules.Wait(s, 410, 9850);
        string wrong = PetMoved(was, s, PetSaveDays, PetSaveHours, 10, 240);
        for (int i = 0; i < was.Pets.Count; i++)
        {
            wrong += PetMoved(was.Pets[i], s.Pets[i], PetDays, PetHours, 10, 240);
        }
        Check(wrong.Length == 0, "pets waiting: ten days they do not live through move every day and hour their lives are counted from, and nothing else (" + wrong.Trim() + ")");
        bool asLeft = true;
        for (int i = 0; i < was.Pets.Count; i++)
        {
            PetRecord a = was.Pets[i], b = s.Pets[i];
            asLeft &= PetRules.AgeDays(a, 400) == PetRules.AgeDays(b, 410) && PetRules.CheckIn(a, 400, year) == PetRules.CheckIn(b, 410, year)
                      && PetRules.JabsDue(a, 400) == PetRules.JabsDue(b, 410) && PetRules.Stage(a, 400, year) == PetRules.Stage(b, 410, year) && PetRules.Mood(a) == PetRules.Mood(b)
                      && (a.Ill == 0 || 400 - a.IllSince == 410 - b.IllSince);
        }
        Check(asLeft && was.PlanDue - 400 == s.PlanDue - 410 && was.DueDay - 400 == s.DueDay - 410 && s.Meals == was.Meals && s.PlanPaid == was.PlanPaid,
            "pets waiting: an animal comes out of it as old, as hungry, as ill and as far from its check, its premium and its food as it went in");
        PetSave steps = PetCopy(was);
        for (int h = was.LastStamp + 1; h <= 9850; h++)
        {
            PetRules.Wait(steps, h / 24, h);
        }
        Check(PetStore.Write(steps) == PetStore.Write(s), "pets waiting: an hour at a time, as the director waits with the option off, is the same as in one go");
        PetSave back = PetCopy(was), same = PetCopy(was);
        PetRules.Wait(back, 390, 9370);
        same.LastDay = 390;
        same.LastStamp = 9370;
        Check(PetStore.Write(back) == PetStore.Write(same), "pets waiting: a clock that went back moves nothing");
        // A jump of the clock past what they live through: the last days are lived, those before them waited out.
        PetSave jump = PetCopy(was);
        int to = was.LastStamp + 30 * 24;
        PetRules.Wait(jump, to / 24 - PetRules.LivedDays, to - PetRules.LivedDays * 24);
        Check(jump.LastStamp == to - PetRules.LivedDays * 24 && jump.LastDay == to / 24 - PetRules.LivedDays && to / 24 - jump.Pets[0].IllSince == 2 + PetRules.LivedDays
              && PetRules.LivedDays * 24 >= PetRules.AwayHours && PetRules.AwayHours >= 12,
            "pets waiting: after a jump of a month an illness two days old is " + (2 + PetRules.LivedDays) + " days old, not 32, and a night's sleep in an older save is still lived through");

        string dir = ModSource(@"Pets\PetDirector.cs"), tests = ModSource(@"Pets\PetDirector.Tests.cs");
        string slow = MemberText(dir, "private void Slow("), load = MemberText(dir, "private void Load("), hours = MemberText(dir, "private void Hours(");
        int off = slow.IndexOf("if (!on)", StringComparison.Ordinal), offEnd = off >= 0 ? slow.IndexOf("return;", off, StringComparison.Ordinal) : -1;
        Check(offEnd > off && slow.Substring(off, offEnd - off).Contains("PetRules.Wait(_s, PetGame.Day, PetGame.Stamp);"),
            "pets waiting: with the option off the save's clock goes on without the animals");
        Check(load.Contains("if (stamp - _s.LastStamp > PetRules.AwayHours)") && load.Contains("PetRules.Wait(_s, day, stamp);"),
            "pets waiting: a save that was played without the pets does not make them live those days at once");
        Check(hours.Contains("stamp - _s.LastStamp > PetRules.LivedDays * 24") && hours.Contains("PetRules.Wait(_s, day - PetRules.LivedDays, stamp - PetRules.LivedDays * 24);")
              && !dir.Contains("24 * 4") && !dir.Contains("day - 4"), "pets waiting: a jump of the clock is lived by the hour for its last days only");
        Check(MemberText(tests, "public void TestBack(").Contains("PetRules.Wait(before, PetGame.Day, PetGame.Stamp);"),
            "pets waiting: the animals put back after the tests did not live the tests' days");

        // No home left: they are boarded.
        Check(PetRules.Boarded(2, false, false) && !PetRules.Boarded(0, false, false) && !PetRules.Boarded(2, true, false) && !PetRules.Boarded(2, false, true),
            "pets boarded: animals with no home of the player's to live in, and no others");
        int[] told = { PetRules.ToldPartner, PetRules.ToldKids, PetRules.ToldRoommates, PetRules.ToldWalk, PetRules.ToldVet, PetRules.ToldBoard };
        Check(told.All(b => b > 0 && (b & (b - 1)) == 0) && told.Distinct().Count() == told.Length, "pets boarded: that it was told has a bit of its own among the things said once");
        int waits = hours.IndexOf("if (boarded || stamp < _s.LastStamp)", StringComparison.Ordinal), lives = hours.IndexOf("PetRules.Run(", StringComparison.Ordinal);
        Check(waits >= 0 && lives > waits && hours.IndexOf("PetRules.Wait(_s, day, stamp);", waits, StringComparison.Ordinal) < lives && hours.Contains("Board(boarded);"),
            "pets boarded: while there is no home no hour is lived, and the player is told");
        string board = MemberText(dir, "private void Board(");
        Check(board.Contains("if (boarded == ((_s.Told & PetRules.ToldBoard) != 0))") && board.Contains("\"reallife_pet_note_boarded\"") && dir.Contains("private bool Boarded => _homeKnown &&"),
            "pets boarded: told once each time, and never because the game could not be read for a moment");
    }

    // ---- an age that stands still

    private static void PetAgelessChecks()
    {
        const int year = 60;
        foreach (bool option in new[] { false, true })
        {
            string by = option ? "the option" : "its own switch";
            PetRecord p = PetOne(PetCatalogue.Retriever);
            p.Ageless = !option;
            bool still = true;
            int day = 300, age = PetRules.AgeDays(p, day);
            for (; day < 3300; day++)
            {
                still &= PetAgelessDay(p, day + 1, year, option, out PetDay e) == age && (e & (PetDay.Warned | PetDay.Died)) == 0 && !PetRules.Senior(p, day + 1);
            }
            Check(still && age == 200, "pets ageless: kept by " + by + " for 3,000 days an animal of 200 days is still one of 200 days: no older, no dearer to insure, no sooner ill");
            p.Ageless = false;
            var tells = new List<int>();
            int died = -1;
            for (; day < 4200 && died < 0; day++)
            {
                PetAgelessDay(p, day + 1, year, false, out PetDay e);
                if ((e & PetDay.Warned) != 0)
                {
                    tells.Add(day + 1);
                }
                died = (e & PetDay.Died) != 0 ? day + 1 : died;
            }
            Check(died == 3300 + p.LifeDays - age && tells.Count == 2 && tells[1] == 3300 + PetRules.SlowsAt(p.LifeDays) - age,
                "pets ageless: let grow old again, it has the rest of its life before it and is told twice on the way (" + string.Join(", ", tells) + ", died " + died + ")");
        }
        // One whose years ran on under an older version, its switch put back: told first, and it still has its last stretch.
        for (int warned = 0; warned <= 2; warned++)
        {
            PetRecord old = PetOne(PetCatalogue.Retriever);
            old.WarnedOld = warned;
            old.LastCheck = 3000;
            PetRules.Keep(old, 3000, 0, year);
            int told = -1, died = -1;
            for (int d = 3001; d < 3200 && died < 0; d++)
            {
                PetAgelessDay(old, d, year, false, out PetDay e);
                told = told < 0 && (e & PetDay.Warned) != 0 ? d : told;
                died = (e & PetDay.Died) != 0 ? d : died;
            }
            Check(told == 3001 && died == told + old.LifeDays - PetRules.SlowsAt(old.LifeDays), "pets ageless: an animal far past its span whose switch is put back (told " + warned
                + " times before) is told on day " + told + " and dies on day " + died + ", not in the first night");
        }
        PetRecord pup = PetOne(PetCatalogue.Terrier);
        pup.Ageless = true;
        for (int d = 111; d < 900; d++)
        {
            PetAgelessDay(pup, d, year, false, out _);
        }
        Check(PetRules.Stage(pup, 899, year) == 1 && PetRules.AgeDays(pup, 899) == year * PetCatalogue.YoungYears, "pets ageless: a puppy grows up first, and stays grown");
        // What ended a life is what is told and remembered.
        PetRecord sick = PetOne(PetCatalogue.Retriever), aged = PetOne(PetCatalogue.Retriever);
        sick.Ageless = true;
        sick.Ill = (int)PetIllness.Serious;
        sick.IllSince = 3000 - PetCatalogue.IllGraveDays;
        sick.LastCheck = sick.LastTouch = 3000;
        aged.WarnedOld = 2;
        aged.Ill = (int)PetIllness.Mild;
        aged.IllSince = aged.LastCheck = aged.LastTouch = 799;
        PetDay illness = PetRules.Day(sick, 3000, year, 5, false), years = PetRules.Day(aged, 100 + aged.LifeDays, year, 5, false);
        Check((illness & (PetDay.Died | PetDay.OfIllness)) == (PetDay.Died | PetDay.OfIllness) && (years & PetDay.Died) != 0 && (years & PetDay.OfIllness) == 0,
            "pets ageless: an illness that ends the life of an animal past its span is told as an illness, and old age as old age");
        string dir = ModSource(@"Pets\PetDirector.cs");
        Check(MemberText(dir, "private bool Pet(").Contains("Died(p, day, (events & PetDay.OfIllness) != 0 ? 1 : 0);")
              && MemberText(dir, "private void Load(").Contains("PetRules.Keep(_s.Pets[i], day, 0, PetGame.DaysPerYear);"),
            "pets ageless: the director takes the cause from the day's own rule, and an animal an older version kept is told before its age may take it");
    }

    // A day of an animal that is fed, seen to and taken to the vet as soon as it is due or ill; its age after it.
    private static int PetAgelessDay(PetRecord p, int day, int year, bool option, out PetDay events)
    {
        p.Food = 80;
        p.Mess = 10;
        p.LastTouch = day;
        if (p.Ill != 0 || PetRules.CheckDue(p, day, year))
        {
            PetRules.Treat(p, day, year);
        }
        events = PetRules.Day(p, day, year, 5, option);
        return PetRules.AgeDays(p, day);
    }

    // ---- the home that is theirs

    private static void PetOwnHomeChecks()
    {
        const string a = "Main%20Street~4", b = "Elm%20Street~31", c = "Fifth%20Avenue~214";
        var none = new List<string>();
        var one = new List<string> { a };
        var two = new List<string> { a, b };
        Check(PetRules.HomeOf(none, string.Empty, b) == -1 && PetRules.HomeKept(none, string.Empty, b, string.Empty, true, false) == b,
            "pets home: with no home there is none, and the one that was theirs is not forgotten");
        Check(PetRules.HomeOf(one, string.Empty, string.Empty) == 0 && PetRules.HomeKept(one, string.Empty, b, string.Empty, true, false) == a, "pets home: the only home is theirs");
        Check(PetRules.HomeOf(two, string.Empty, b) == 1 && PetRules.HomeKept(two, string.Empty, b, string.Empty, true, false) == b
              && PetRules.HomeKept(two, string.Empty, b, a, true, false) == b,
            "pets home: of two homes theirs is the one they came home to, whichever stands first in the save, and it stays so when the player comes into the other");
        Check(PetRules.HomeKept(two, string.Empty, b, a, true, true) == a && PetRules.HomeKept(two, string.Empty, b, string.Empty, true, true) == b,
            "pets home: a dog brought into the other home on its lead has come home there");
        Check(PetRules.HomeOf(two, string.Empty, string.Empty) == 0 && PetRules.HomeKept(two, string.Empty, string.Empty, string.Empty, true, false).Length == 0
              && PetRules.HomeKept(two, string.Empty, string.Empty, b, true, false) == b,
            "pets home: an older save's animals are where they were, in the first home, until the player comes into one of theirs, which is then the animals'");
        Check(PetRules.HomeKept(two, string.Empty, c, b, true, false) == b && PetRules.HomeOf(two, string.Empty, c) == 0,
            "pets home: when their home is no longer the player's, the next one come into is theirs");
        Check(PetRules.HomeKept(two, string.Empty, a, b, false, false) == b, "pets home: before the first animal it is the home the player came into last");
        Check(PetRules.HomeOf(two, b, a) == 1 && PetRules.HomeKept(two, b, a, a, true, true) == b && PetRules.HomeOf(two, c, b) == 1,
            "pets home: the home the family has made its own goes before all of it, while it is the player's");
        string game = ModSource(@"Pets\PetGame.cs"), places = ModSource(@"Pets\PetDirector.Places.cs"), dir = ModSource(@"Pets\PetDirector.cs");
        string homeOf = MemberText(game, "public static bool Home(");
        Check(homeOf.Contains("PetRules.HomeKept(") && homeOf.Contains("PetRules.HomeOf(") && homeOf.Contains("FamilyPlaces.Homes(HomeRegs);") && !game.Contains("FamilyPlaces.Home()"),
            "pets home: the game's side goes by the rule, over every home of the player's");
        Check(MemberText(places, "private PetRefusal Refusal(").Contains("home = LookHome();") && MemberText(places, "private void Take(").Contains("_s.HomePlace = home.Place;"),
            "pets home: the home whose landlord, room and deposit the desk asks about is the one the animal comes to live in");
        Check(MemberText(dir, "private void Household(").Contains("Landlord(_home, day);")
              && MemberText(ModSource(@"Pets\PetDirector.Home.cs"), "private void HomeLook(").Contains("PetGame.InHome(_home)"),
            "pets home: the same home's landlord is paid, and the animals are seen in it and in no other");
    }

    // ---- had once, and not again for nothing

    private static void PetOnceChecks()
    {
        const int year = 60;
        // A stroke does its good once in some hours.
        PetRecord p = PetOne(PetCatalogue.Retriever);
        p.Fun = 20;
        bool done = true;
        for (int i = 0; i < 200; i++)
        {
            done &= PetRules.Do(p, PetAct.Stroke, 200, 4800 + i % PetCatalogue.StrokeEvery, false) == PetResult.Done;
        }
        int bond = p.Bond, fun = p.Fun;
        Check(done && bond == PetRules.Gain(p, PetCatalogue.StrokeBond) && fun == 20 + PetCatalogue.StrokeFun, "pets care: stroked two hundred times in a sitting, it does an animal good once ("
            + bond + " bond, " + (fun - 20) + " fun)");
        PetRules.Do(p, PetAct.Stroke, 200, 4800 + PetCatalogue.StrokeEvery, false);
        bool again = p.Bond > bond && p.Fun > fun;
        bond = p.Bond;
        PetRules.Do(p, PetAct.Stroke, 199, 4700, false);
        Check(again && p.Bond > bond && PetCatalogue.StrokeEvery >= 2 && PetCatalogue.StrokeEvery <= 6, "pets care: after " + PetCatalogue.StrokeEvery
            + " hours it does it good again, and so it does in an older save whose clock is behind");
        // The jabs are renewed when they are on the bill, and only then.
        bool billed = true;
        for (int kind = 0; kind < PetCatalogue.KindCount; kind++)
        {
            foreach (int until in new[] { 0, 199, 200, 201, 260 })
            {
                PetRecord v = PetOne(kind);
                v.JabsUntil = until;
                PetRules.Bill(v, 200, out _, out int jab, out _);
                PetRules.Treat(v, 200, year);
                billed &= v.JabsUntil == (jab > 0 ? 200 + year * PetCatalogue.CheckDays : until);
            }
        }
        Check(billed, "pets vet: the jabs run for another year when they are on the bill; a visit before they are due leaves them as they are");
        PetRecord dog = PetOne(PetCatalogue.Retriever);
        dog.LifeDays = 100000;
        dog.JabsUntil = 260;
        int paid = 0;
        for (int d = 201; d <= 200 + 10 * year; d += 30)   // a visit every thirty days for ten years
        {
            PetRules.Bill(dog, d, out _, out int jab, out _);
            paid += jab > 0 ? 1 : 0;
            PetRules.Treat(dog, d, year);
        }
        Check(paid >= 5, "pets vet: however often an animal is seen, its jabs are paid for all the same (" + paid + " times in ten years)");
        // Another owner on a walk: every chance is a draw of its own.
        int without = 0, met = 0, chances = 0;
        bool paced = true;
        for (int day = 1; day <= 1000; day++)
        {
            int had = 0, meetings = 0;
            for (float m = 0f; m <= 1200f; m += 1.7f)
            {
                int before = had;
                bool meets = PetRules.MeetNow(3, 1, day, m, ref had);
                float at = PetCatalogue.MeetEvery * (before + 0.5f);
                paced &= had == before ? !meets && m < at : had == before + 1 && m >= at && m < at + 1.8f;
                meetings += meets ? 1 : 0;
            }
            without += meetings == 0 ? 1 : 0;
            met += meetings;
            chances += had;
        }
        Check(paced && chances == 10000 && Math.Abs(met - PetCatalogue.MeetChance * 100) < 200, "pets walk: a chance of meeting another owner every " + PetCatalogue.MeetEvery
            + " metres, " + met / 100 + " of 100 of them a meeting");
        Check(without < 20, "pets walk: a walk of 1,200 metres meets somebody on nearly every day (" + without + " of 1,000 days without)");
        string walk = ModSource(@"Pets\PetDirector.Walk.cs");
        Check(walk.Contains("PetRules.MeetNow(_s.Seed, p.Id, day, _walkMetres, ref _walkChances)") && walk.Contains("_walkStops = _walkChances = "),
            "pets walk: the director counts a walk's chances, not its meetings, and from nought for each walk");
        // The counter of a shop that was shut.
        PetRules.Counter(3, PetRules.TradeDay(2000, false), 100, 0, 1, 10, out int goods, out int stock, out int groom, out int animals);
        Check(goods + stock + groom + animals == 0 && PetRules.TradeDay(2000, true) == 2000 && PetRules.TradeDay(0, true) > 0,
            "pets counter: on a day its shop took nothing it sells nothing, however good the week before was");
        string counter = MemberText(ModSource(@"Pets\PetDirector.Counter.cs"), "private void CounterDay("), traded = MemberText(ModSource(@"Pets\PetGame.cs"), "public static bool Traded(");
        Check(counter.Contains("PetRules.TradeDay(PetGame.ShopDay(reg), PetGame.Traded(reg, day - 1))") && traded.Contains(".dayNumber == day") && traded.Contains(".totalRevenue > 0f"),
            "pets counter: the day that is over is asked by its own line of the shop's history");
        // A show that went by.
        int show = PetRules.NextShow(200);
        Check(!PetRules.ShowOver(0, show, 23) && !PetRules.ShowOver(show, show - 1, 23) && !PetRules.ShowOver(show, show, PetCatalogue.ShowHour - 1)
              && PetRules.ShowOver(show, show, PetCatalogue.ShowHour) && PetRules.ShowOver(show, show + 3, 0), "pets show: an entry is over when the ring has closed or its day has gone by");
        string desks = ModSource(@"Pets\PetDirector.Places.cs"), director = ModSource(@"Pets\PetDirector.cs"), look = MemberText(desks, "private void ShowLook(");
        Check(look.Contains("_ring != 0 || !PetRules.ShowOver(") && look.Contains("\"reallife_pet_show_missed\"") && MemberText(director, "private void Slow(").Contains("ShowLook();")
              && CountOfText(director, "_s.ShowDay = _s.ShowPet = 0;") == 1,
            "pets show: a dog entered and not shown is told of in every case: a ring left after the hour and a clock that jumped too");
        // The week turned while the player was asked.
        Check(CountOfText(desks, "if (!StillOffered(shop, week, slot))") == 1 && CountOfText(desks, "|| !StillOffered(shop, week, slot))") == 2
              && MemberText(desks, "private bool StillOffered(").Contains("PetText.RefusalKey(PetRefusal.NoKind)"),
            "pets offers: an animal gone from the desk while the player was asked is said to be gone");
        // The year's sum of the policy, for the year it is.
        var s = new PetSave { Plan = 2, PlanYear = 6, PlanPaid = 400 };
        bool kept = PetRules.PaidInYear(s, 6 * year + 59, year) == 400 && PetRules.PaidInYear(s, 7 * year, year) == 0;
        PetRules.PaidOut(s, 6 * year + 59, year, 100);
        kept &= s.PlanPaid == 500 && s.PlanYear == 6;
        PetRules.PaidOut(s, 7 * year, year, 30);
        Check(kept && s.PlanPaid == 30 && s.PlanYear == 7, "pets cover: the year's sum begins again with the year, for a policy that has ended too");
    }

    // ---- at home: what is set up once stays where it is

    private static void PetThingsChecks()
    {
        string home = ModSource(@"Pets\PetDirector.Home.cs"), dir = ModSource(@"Pets\PetDirector.cs"), desks = ModSource(@"Pets\PetDirector.Places.cs");
        string up = MemberText(home, "private bool HomeUp("), look = MemberText(home, "private void HomeLook(");
        int asked = up.IndexOf("if (!_hasEntry)", StringComparison.Ordinal), taken = up.IndexOf("_entry = player.position;", StringComparison.Ordinal);
        Check(asked >= 0 && taken > asked && CountOfText(home, "_entry = player.position;") == 1 && look.Contains("_hasEntry = false;"),
            "pets at home: the things are set out from where the player came in, for the whole of a visit");
        Check(!MemberText(home, "internal PetResult Tend(").Contains("HomeChanged") && !MemberText(dir, "private void Gone(").Contains("HomeChanged")
              && !MemberText(desks, "private void BuyBag(").Contains("HomeChanged"), "pets at home: the last meal, a goodbye and a new bag of food set nothing up again");
        string bag = MemberText(home, "private void Bag(");
        Check(look.Contains("Bag();") && bag.Contains("_hasBowl && _s.Meals > 0") && bag.Contains("Destroy(_bag.gameObject);") && CountOfText(home, "\"pet_food_bag\"") == 1,
            "pets at home: the food bag alone comes and goes with the meals in the cupboard");
        Check(MemberText(home, "private void RemoveBody(").Contains("Clear(body.Things);"), "pets at home: what was an animal's alone goes with it, and the others' things stay");
    }

    // ---- the pages and the city map

    private static void PetShownChecks()
    {
        const string allKept = "No animal grows old or dies";
        var press = new UiSamples.PetStub();
        VentModel kept = UiSamples.Pets(ModEnglish(), "pets_ageless", null, press), free = UiSamples.Pets(ModEnglish(), "pets", null, press);
        VentBlock fixedOn = kept.Right.First(b => b.Kind == VentBlockKind.Switch), own = free.Right.First(b => b.Kind == VentBlockKind.Switch);
        Check(fixedOn.On && fixedOn.Disabled && kept.Right.Any(b => b.Kind == VentBlockKind.Note && b.Text == allKept) && !own.On && !own.Disabled && free.Right.All(b => b.Text != allKept),
            "pets pages: while the option keeps every animal from growing old, an animal's own switch is shown on, cannot be pressed and says why");
        string facts = ModSource(@"Pets\PetDirector.Facts.cs"), app = ModSource(@"Pets\PetApp.cs");
        int all = app.IndexOf("if (f.AllAgeless)", StringComparison.Ordinal), one = app.IndexOf("box.Switch(\"reallife_pet_switch_ageless\", one.Ageless,", StringComparison.Ordinal);
        Check(facts.Contains("Ageless = p.Ageless,") && facts.Contains("f.AllAgeless = Ageless;") && all >= 0 && one > all && app.Substring(all, one - all).Contains("else"),
            "pets pages: a page is handed the animal's own setting and the option apart, and the app in the game's frame has no switch while the option is on");
        VentModel care = UiSamples.Pets(ModEnglish(), "care", null, press), boarded = UiSamples.Pets(ModEnglish(), "care_boarded", null, press);
        VentModel never = UiSamples.Pets(ModEnglish(), "care_none", null, press);
        Check(care.Left.Any(b => b.Kind == VentBlockKind.Row && b.Text == "Address" && b.Value == "214 5th Avenue, Garment District"),
            "pets pages: Care names the home whose room and landlord it shows");
        Check(boarded.Left.Any(b => b.Kind == VentBlockKind.Note && b.Tone == UiRole.Warn && b.Text.StartsWith("You have no home now", StringComparison.Ordinal))
              && boarded.Left.All(b => b.Text != "Address" && b.Text != "Room at home") && never.Left.Any(b => b.Text != null && b.Text.StartsWith("You have no home yet", StringComparison.Ordinal)),
            "pets pages: Care says where the animals are while the player has no home, and tells it from never having had one");
        Check(facts.Contains("f.Home = home.Valid ? CivicCity.AddressText(home.Street, home.Number)") && facts.Contains("f.Boarded = Boarded;")
              && app.Contains("box.RowWords(T(\"reallife_bld_row_address\"), f.Home);") && app.Contains("f.Boarded ? \"reallife_pet_note_boarded\" : \"reallife_pet_no_home\""),
            "pets pages: both apps name the home, and say the same of animals without one");
        string links = ModSource(@"World\MapLinks.cs"), place = ModSource(@"Pets\PetPlace.cs");
        int at = links.IndexOf("Id = \"pet_places\"", StringComparison.Ordinal), end = at >= 0 ? links.IndexOf("});", at, StringComparison.Ordinal) : -1;
        string row = end > at ? links.Substring(at, end - at) : string.Empty, fill = MemberText(links, "private static void PetPlaces(");
        Check(row.Contains("Found = true") && row.Contains("Enabled = () => Settings.Pets,") && row.Contains("Pets.PetDirector.On ? Pets.PetPlace.Stamp : 0L") && row.Contains("Fill = PetPlaces"),
            "pets map: the shelter, the pet shop and the vet's practice have a row of the city map's filters, and are found by its search");
        Check(fill.Contains("kind < Pets.PetFacts.PlaceCount") && fill.Contains("Pets.PetPlace.Where(kind, out Floors.FloorWhere at)") && fill.Contains("Lit = at.Building")
              && fill.Contains("Alias = name") && fill.Contains("Pets.PetDirector.PlaceWords(kind)"), "pets map: each is at its building's door, by its name with its floor, the building lit");
        string stamp = MethodText(place, "public static long Stamp");
        Check(stamp.Contains("Where(kind, out FloorWhere at)") && stamp.Contains("at.Floor") && stamp.Contains("at.Number") && !Regex.IsMatch(stamp, "\\bnew\\b|\\$\"|\\+ \""),
            "pets map: the row is made again when a floor changes, and asking makes nothing");
    }
}
