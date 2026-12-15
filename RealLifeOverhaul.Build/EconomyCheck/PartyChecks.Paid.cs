using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Parties;
using RealLifeOverhaul.Ui;
using RealLifeOverhaul.Wealth;

// Paying people to come to a party, a hired crowd and a VIP table (run alone with --party-paid, and with --parties and the whole suite): what a fee turns and what it never does, the
// answer by who the person is, the one cost, a party from the booking to its end with paid guests, a crowd and a table (no warmth from the paid, the caps still binding), word getting
// out, the save with and without the new fields, the door shut, the lavish door and the wiring. The very steps the game runs (PartyDesk, WealthDesk) against worlds of the checks' own.
internal static partial class Program
{
    private static void PartyPaid()
    {
        PartyPaidRuleChecks();
        PartyPaidAnswerChecks();
        PartyPaidBookChecks();
        PartyPaidPlayChecks();
        PartyPaidFoundChecks();
        PartyPaidStoreChecks();
        PartyPaidOffChecks();
        PartyPaidPageChecks();
        PartyPaidSourceChecks();
        PartyPaidTextChecks();
    }

    // ------------------------------------------------------------------------------------------------- helpers

    private static void PaidDoor(WealthWorld ww, WealthState st, bool open = true)
    {
        PartyPayBridges.PayOn = () => open;
        PartyPayBridges.PaidAnswer = (p, seed, party, level) => WealthDesk.PaidGuest(st, ww, p, seed, party, level);
    }

    private static void PaidDoorShut()
    {
        PartyPayBridges.PayOn = null;
        PartyPayBridges.PaidAnswer = null;
        PartyPayBridges.Exposed = null;
    }

    private static PartyAsk PaidAsk(PartyWorld w, int day, int hour, int pay, bool table = false, PartyPlace place = PartyPlace.Home, PartyTier tier = PartyTier.Good, params int[] guests)
    {
        return new PartyAsk
        {
            Place = place, Tier = tier, Day = day, Hour = hour, Street = place == PartyPlace.Home ? null : "Venue Street", Number = 7, Pay = pay, Table = table,
            Guests = guests.Length > 0 ? guests : Enumerable.Range(0, w.Cast.Count).ToArray()
        };
    }

    // A town of grown people with three kinds of soft no (a rough day, something else on and a long way to come), so that a fee has something to turn.
    private static PartyWorld PaidTown(int people, out WealthWorld wealth, out WealthState state)
    {
        var w = new PartyWorld();
        for (int i = 0; i < people; i++)
        {
            SocialPerson p = PartyFriend(i, "Guest " + i, SocialStage.Friend, i % 3 == 1 ? SocialTrait.Flaky : SocialTrait.None);
            p.Age = 30;
            p.Seed = 5000 + i * 17;
            p.Mood = i % 3 == 0 ? -2 : 0;
            if (i % 3 == 2)
            {
                p.Traits |= SocialTrait.Homebody;
                p.District = 5;
            }
            w.Cast.Add(p);
        }
        wealth = new WealthWorld();
        wealth.Cast.AddRange(w.Cast);
        state = new WealthState { Seed = 4711 };
        return w;
    }

    private static bool PaidSoft(PartyAnswer a) => a == PartyAnswer.Busy || a == PartyAnswer.RoughDay || a == PartyAnswer.Far || a == PartyAnswer.Working;

    private static PartyAnswer[] PaidAnswers(PartyFile f, PartyWorld w, PartyAsk ask)
    {
        Party p = PartyDesk.Draft(f, w, ask, out PlaceFacts _, out int _, out int _);
        return p.Guests.Select(g => g.Answer).ToArray();
    }

    // A party booked, begun and run to its end with the very steps the game takes.
    private static Party PaidParty(PartyFile f, PartyWorld w, PartyAsk ask, out PartyRefusal why)
    {
        w.At(ask.Day, ask.Hour - PartyCatalogue.LeadHours - 1);
        why = PartyDesk.Host(f, w, ask, out Party p);
        if (why != PartyRefusal.None)
        {
            return null;
        }
        w.At(ask.Day, ask.Hour, 5);
        PartyDesk.Begin(f, w, p.Id);
        w.Minute = p.End;
        PartyDesk.Tick(f, w);
        return p;
    }

    // ------------------------------------------------------------------------------------------------- the rules

    private static void PartyPaidRuleChecks()
    {
        bool can = true, never = true;
        foreach (PartyAnswer a in Enum.GetValues(typeof(PartyAnswer)))
        {
            for (int level = -1; level <= 4; level++)
            {
                bool want = level >= 1 && (a == PartyAnswer.Busy || a == PartyAnswer.RoughDay || a == PartyAnswer.Far || (a == PartyAnswer.Working && level >= 2));
                can &= PartyRules.PayCan(a, level) == want;
                never &= !(a == PartyAnswer.NotClose || a == PartyAnswer.Quarrel || a == PartyAnswer.Asleep || a == PartyAnswer.Yes || a == PartyAnswer.Paid) || !PartyRules.PayCan(a, level);
            }
        }
        Check(can && never, "party paid: a fee turns a rough day, something else on or a long way to come from the first level and a shift at work from the second, and never a quarrel, sleep or "
                            + "somebody who does not know the host");
        Check(PartyRules.Fee(0, 1000) == 0 && PartyRules.Fee(1, 1000) == 30 && PartyRules.Fee(2, 1000) == 90 && PartyRules.Fee(3, 1000) == 250 && PartyRules.Fee(9, 1000) == 250
              && PartyRules.Fee(-4, 1000) == 0 && PartyRules.Fee(2, 2000) == PriceRules.At(90, 2000) && PartyRules.Fee(2, 2000) > 90 && PartyRules.TableCost(1000) == 400
              && PartyRules.TableCost(2000) == PriceRules.At(400, 2000),
            "party paid: a head is paid 30, 90 or 250 and a table costs 400 at the start's prices, and both follow the city's price level");
        Check(PartyRules.CanTable(PartyPlace.Bar, false) && !PartyRules.CanTable(PartyPlace.Bar, true) && !PartyRules.CanTable(PartyPlace.Home, false)
              && !PartyRules.CanTable(PartyPlace.Restaurant, false),
            "party paid: a table is kept at a nightclub's bar and nowhere else, and not at one of the player's own, where there is nobody to pay");
        Check(PartyRules.Hired(0, 16, 4) == 0 && PartyRules.Hired(1, 16, 4) == 12 && PartyRules.Hired(1, 10, 4) == 6 && PartyRules.Hired(3, 10, 10) == 0 && PartyRules.Hired(3, 10, 14) == 0
              && PartyRules.Hired(2, 40, 0) == 12 && PartyRules.Hired(1, 4, 0) == 4,
            "party paid: a host who pays fills what room there is left with strangers, twelve at the most, none with the room full or with nothing paid");
        int meal = SocialCatalogue.Outing(PlanKind.Meal).BaseCost;
        Check(PartyRules.Cost(PartyTier.Good, PartyPlace.Home, false, 1000, 5, 0, 0, 0, false) == PartyRules.Cost(PartyTier.Good, PartyPlace.Home, false, 1000, 5)
              && PartyRules.Cost(PartyTier.Good, PartyPlace.Home, false, 1000, 5, 4, 90, 2, true) == meal * (5 + 4 + 1) + 90 * (2 + 4) + 400
              && PartyRules.Cost(PartyTier.Good, PartyPlace.Bar, false, 1000, 3, 0, 250, 3, true) == PartyRules.HeadCost(PartyTier.Good, PartyPlace.Bar, false, 1000) * 4 + 250 * 3 + 400
              && PartyRules.Cost(PartyTier.Good, PartyPlace.Home, true, 1000, -3, -2, -5, -1, false) == PartyRules.HeadCost(PartyTier.Good, PartyPlace.Home, true, 1000),
            "party paid: a party costs a head of food for everybody in the room and the host, a fee for every guest paid and every stranger, and the table, and a party with none of them costs what it did");
        // The quality: unchanged without a crowd or a table, five more for a room that is nearly full, eight more for a table, and held to 0 to 100.
        int plain = PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 4, 4, default, false, false);
        Check(plain == 75 && PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 4, 4, default, false, false, 0, 10, false) == 75
              && PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 4, 4, default, false, false, 0, 0, true) == 83
              && PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 4, 4, default, false, false, 6, 10, false) == 80
              && PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 4, 4, default, false, false, 3, 10, false) == 75
              && PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 4, 4, default, false, false, 6, 10, true) == 88
              && PartyRules.Quality(PartyTier.Lavish, PartyPlace.Bar, 4, 4, default, false, false, 12, 12, true) == 100
              && PartyRules.Quality(PartyTier.Simple, PartyPlace.Home, 1, 5, new HomeFacts { Tidy = 10, Dark = true, Dry = true }, true, true, 0, 0, false) == 0,
            "party paid: a room that is nearly full of a hired crowd is five points better, a table eight, nothing changes without them, and the figure stays within 0 and 100");
        // The hired crowd always comes: friends who stay away count against the turnout only by their share of the whole room.
        Check(PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 1, 4, default, false, false, 0, 0, false) == 60
              && PartyRules.Quality(PartyTier.Good, PartyPlace.Bar, 1, 4, default, false, false, 8, 0, false) == 75,
            "party paid: a crowd that always comes saves a party that three in four of its friends stayed away from, by the turnout");
        var someone = PartyFriend(0, "Dana");
        int w0 = PartyRules.Worth(PartyTier.Simple, 70, someone, PartyPlace.Bar), w1 = PartyRules.Worth(PartyTier.Simple, 70, someone, PartyPlace.Bar, true);
        Check(w0 == PartyRules.Worth(PartyTier.Simple, 70, someone, PartyPlace.Bar, false) && w1 == (int)((long)w0 * 1200 / 1000) && w1 > w0
              && PartyRules.Worth(PartyTier.Lavish, 100, someone, PartyPlace.Bar, true) == 1000 && PartyRules.Worth(PartyTier.Good, 39, someone, PartyPlace.Bar, true) == 0,
            "party paid: a table makes a party a fifth more to each friend who came, never more than the whole cap, and nothing when it is bad");
        Check(PartyCatalogue.PayAge == WealthCatalogue.GrownAge && PartyCatalogue.PayLevels == WealthCatalogue.StepBonus[(int)WealthKind.PaidGuest].Length
              && !WealthCatalogue.CanOffend[(int)WealthKind.PaidGuest] && WealthCatalogue.Base[(int)WealthKind.PaidGuest] == 500
              && WealthCatalogue.StepBonus[(int)WealthKind.PaidGuest].SequenceEqual(new[] { 0, 150, 300 }),
            "party paid: the party's levels are Wealth's steps for a guest's fee, its bar is Wealth's (21), and a fee insults nobody");
    }

    // ------------------------------------------------------------------------------------------------- who takes a fee

    private static void PartyPaidAnswerChecks()
    {
        try
        {
            PartyWorld w = PaidTown(150, out WealthWorld ww, out WealthState st);
            w.At(100, 9);
            PaidDoor(ww, st);
            var f = new PartyFile { Seed = 9001 };
            PartyAnswer[] none = PaidAnswers(f, w, PaidAsk(w, 100, 12, 0));
            var levels = new[] { 1, 2, 3 }.Select(l => PaidAnswers(f, w, PaidAsk(w, 100, 12, l))).ToArray();
            bool onlySoft = true, inclusion = true;
            for (int l = 0; l < 3; l++)
            {
                for (int i = 0; i < none.Length; i++)
                {
                    PartyAnswer a = levels[l][i];
                    onlySoft &= a == none[i] || (a == PartyAnswer.Paid && PaidSoft(none[i]) && PartyRules.PayCan(none[i], l + 1));
                    inclusion &= l == 0 || levels[l - 1][i] != PartyAnswer.Paid || a == PartyAnswer.Paid;
                }
            }
            int[] paid = levels.Select(x => x.Count(a => a == PartyAnswer.Paid)).ToArray();
            int soft = none.Count(PaidSoft), softAtOne = none.Count(a => PartyRules.PayCan(a, 1));
            Check(none.All(a => a != PartyAnswer.Paid) && onlySoft && inclusion && paid[0] > 0 && paid[0] <= paid[1] && paid[1] <= paid[2] && paid[2] < soft,
                "party paid: nobody pays nothing for a place, a fee turns only a soft no and never changes another answer, a bigger fee turns everybody a smaller one did, and not everybody takes it ("
                + paid[0] + ", " + paid[1] + ", " + paid[2] + " of " + soft + " soft noes in a cast of 150)");
            Check(paid[0] * 100 / Math.Max(1, softAtOne) > 25 && paid[0] * 100 / Math.Max(1, softAtOne) < 70 && paid[2] * 100 / Math.Max(1, soft) > 55,
                "party paid: about half of those with something else on take a little, and most take a lot (" + paid[0] + " of " + softAtOne + ", " + paid[2] + " of " + soft + ")");
            // Somebody at work then comes for a fee only from the second level.
            var worker = PartyFriend(0, "Worker");
            worker.FreeFrom = 17;
            worker.Age = 30;
            worker.Seed = 999;
            while (WealthRules.TemperOf(st.Seed, worker.Seed, worker.Traits, SocialTrait.None, false, false).Proud)
            {
                worker.Seed++;   // not a proud one: their odds for a fee are the table's own, 65 in 100 for a shift at work
            }
            var w2 = new PartyWorld();
            w2.Cast.Add(worker);
            var ww2 = new WealthWorld();
            ww2.Cast.Add(worker);
            PaidDoor(ww2, st);
            int atWorkOne = 0, atWorkTwo = 0, atWorkNone = 0;
            for (int party = 1; party <= 300; party++)
            {
                var f2 = new PartyFile { Seed = 31, NextId = party };
                PartyAnswer[] one = PaidAnswers(f2, w2, PaidAsk(w2, 101, 12, 1)), two = PaidAnswers(f2, w2, PaidAsk(w2, 101, 12, 2)), zero = PaidAnswers(f2, w2, PaidAsk(w2, 101, 12, 0));
                atWorkOne += one[0] == PartyAnswer.Paid ? 1 : 0;
                atWorkTwo += two[0] == PartyAnswer.Paid ? 1 : 0;
                atWorkNone += zero[0] == PartyAnswer.Working ? 1 : 0;
            }
            Check(atWorkNone == 300 && atWorkOne == 0 && atWorkTwo > 100, "party paid: somebody at work then takes nothing for a little, and most take more (" + atWorkOne + " and " + atWorkTwo + " of 300 parties)");

            // Never for family, somebody dated, anybody under 21, whatever the fee, over many parties.
            var w3 = new PartyWorld();
            var ww3 = new WealthWorld();
            void Add(SocialPerson p)
            {
                p.Index = w3.Cast.Count;
                p.Age = p.Age == 0 ? 30 : p.Age;
                p.Seed = 700 + p.Index * 9;
                w3.Cast.Add(p);
                ww3.Cast.Add(p);
            }
            SocialPerson kin = PartyFriend(0, "Sister"), dated = PartyFriend(0, "Partner", SocialStage.Dating), teen = PartyFriend(0, "Teen"), under = PartyFriend(0, "Twenty"), adult = PartyFriend(0, "Adult");
            kin.Origin = SocialOrigin.Family;
            kin.Traits |= SocialTrait.Homebody;
            kin.District = 5;
            dated.Mood = -2;
            teen.Age = 17;
            teen.Mood = -2;
            under.Age = 20;
            under.Mood = -2;
            adult.Age = 21;
            adult.Mood = -2;
            foreach (SocialPerson p in new[] { kin, dated, teen, under, adult })
            {
                Add(p);
            }
            PaidDoor(ww3, st);
            int paidKin = 0, paidDated = 0, paidTeen = 0, paidTwenty = 0, paidAdult = 0, roughAdult = 0;
            for (int party = 1; party <= 400; party++)
            {
                var f3 = new PartyFile { Seed = 77, NextId = party };
                PartyAnswer[] none3 = PaidAnswers(f3, w3, PaidAsk(w3, 101, 12, 0)), all = PaidAnswers(f3, w3, PaidAsk(w3, 101, 12, 3));
                paidKin += all[0] == PartyAnswer.Paid ? 1 : 0;
                paidDated += all[1] == PartyAnswer.Paid ? 1 : 0;
                paidTeen += all[2] == PartyAnswer.Paid ? 1 : 0;
                paidTwenty += all[3] == PartyAnswer.Paid ? 1 : 0;
                paidAdult += all[4] == PartyAnswer.Paid ? 1 : 0;
                roughAdult += none3[4] == PartyAnswer.RoughDay ? 1 : 0;
            }
            Check(paidKin == 0 && paidDated == 0 && paidTeen == 0 && paidTwenty == 0 && roughAdult > 100 && paidAdult > 40,
                "party paid: nobody of the family, nobody dated and nobody under 21 is ever paid to come, at any fee, while a grown person on a rough day does (" + paidKin + ", " + paidDated + ", "
                + paidTeen + ", " + paidTwenty + " against " + paidAdult + " of " + roughAdult + ")");
            Check(WealthRules.PaidGuestTakes(5, 1, 1, default, SocialTrait.None, SocialTrait.None, 50, 3, true, false, 40) == false
                  && WealthRules.PaidGuestTakes(5, 1, 1, default, SocialTrait.None, SocialTrait.None, 50, 3, false, true, 40) == false
                  && WealthRules.PaidGuestTakes(5, 1, 1, default, SocialTrait.None, SocialTrait.None, 50, 3, false, false, 20) == false
                  && WealthRules.PaidGuestTakes(5, 1, 1, default, SocialTrait.None, SocialTrait.None, 50, 0, false, false, 40) == false
                  && Enumerable.Range(0, 90).All(age => !WealthRules.Offerable(true, false, age) && !WealthRules.Offerable(false, true, age) && WealthRules.Offerable(false, false, age) == (age >= 21)),
                "party paid: the rule itself refuses family, somebody dated, anybody under 21 and a fee of nothing, for every age from 0 to 90");

            // The odds of the engine's table, by who they are: 50, 65 or 80 in 100 for an ordinary person, a proud one 20 points less, a gold digger more, a kind soul less.
            WealthTemper plainTemper = default, proud = new WealthTemper { Proud = true }, greedy = new WealthTemper { Greedy = true };
            int[] ordinary = new[] { 0, 1, 2 }.Select(s => WealthRules.Takes(WealthKind.PaidGuest, s, plainTemper, SocialTrait.None, SocialTrait.None, 36)).ToArray();
            int[] proudOdds = new[] { 0, 1, 2 }.Select(s => WealthRules.Takes(WealthKind.PaidGuest, s, proud, SocialTrait.None, SocialTrait.None, 36)).ToArray();
            int[] goldOdds = new[] { 0, 1, 2 }.Select(s => WealthRules.Takes(WealthKind.PaidGuest, s, greedy, SocialTrait.None, SocialTrait.GoldDigger, 36)).ToArray();
            int kindOdds = WealthRules.Takes(WealthKind.PaidGuest, 0, plainTemper, SocialTrait.None, SocialTrait.KindSoul, 36);
            Check(ordinary.SequenceEqual(new[] { 500, 650, 800 }) && proudOdds.SequenceEqual(new[] { 200, 350, 500 }) && goldOdds.All(o => o >= 850 && o <= 950) && kindOdds == 350
                  && WealthRules.OffendBand(WealthKind.PaidGuest, proud) == 0 && WealthRules.OffendBand(WealthKind.PaidGuest, plainTemper) == 0,
                "party paid: the odds of a fee are 50, 65 and 80 in 100 for an ordinary person, 20 less for a proud one, more for a gold digger, 15 less for a kind soul, and nobody is insulted by one");

            // The same preview and the same booking, however often it is asked, after a save and a load of what Wealth keeps, and another save's seed draws otherwise.
            PartyAnswer[] again = PaidAnswers(f, w, PaidAsk(w, 100, 12, 3));
            WealthState reloaded = WealthStore.Load(new Dictionary<string, string> { { WealthStore.Key, WealthStore.Write(st) } }, out int _) ?? new WealthState();
            PaidDoor(ww, reloaded);
            PartyAnswer[] after = PaidAnswers(f, w, PaidAsk(w, 100, 12, 3));
            PaidDoor(ww, st);
            var other = new PartyFile { Seed = 9002 };
            PartyAnswer[] elsewhere = PaidAnswers(other, w, PaidAsk(w, 100, 12, 3));
            Check(again.SequenceEqual(levels[2]) && after.SequenceEqual(levels[2]) && !elsewhere.SequenceEqual(levels[2]),
                "party paid: who takes a fee is the same however often the page asks and after a save and a load, and another save's seed gives other answers");
            // A person whose passion was not rolled yet answers as after it is.
            bool rolledSame = true;
            for (int seed = 1; seed <= 200; seed++)
            {
                SocialPerson a = PartyFriend(0, "A"), b = PartyFriend(0, "B");
                a.Age = b.Age = 30;
                a.Mood = b.Mood = -2;
                a.Seed = b.Seed = seed * 31;
                a.Traits = b.Traits = SocialTrait.Late;
                a.Origin = b.Origin = SocialOrigin.Gym;
                SocialTrait before = SocialPassionRules.Of(a);
                SocialTrait afterRoll = b.Passion;
                rolledSame &= before == afterRoll && WealthRules.PaidGuestTakes(8, 3, 0, WealthRules.TemperOf(st.Seed, a.Seed, a.Traits, before, false, false), a.Traits, before, a.Closeness, 2, false, false, 30)
                              == WealthRules.PaidGuestTakes(8, 3, 0, WealthRules.TemperOf(st.Seed, b.Seed, b.Traits, afterRoll, false, false), b.Traits, afterRoll, b.Closeness, 2, false, false, 30);
            }
            Check(rolledSame, "party paid: a person whose passion was not rolled yet takes a fee exactly as they do after it is");
        }
        finally
        {
            PaidDoorShut();
        }
    }

    // ------------------------------------------------------------------------------------------------- the booking and its money

    private static void PartyPaidBookChecks()
    {
        try
        {
            PartyWorld w = PaidTown(8, out WealthWorld ww, out WealthState st);
            foreach (SocialPerson p in w.Cast)
            {
                p.Mood = -2;   // every one of them has a rough day: a fee has all of them to turn
            }
            PaidDoor(ww, st);
            w.At(100, 9);
            var f = new PartyFile { Seed = 9001 };
            PartyAsk ask = PaidAsk(w, 101, 19, 3);
            Party draft = PartyDesk.Draft(f, w, ask, out PlaceFacts place, out int capacity, out int cost);
            int yes = draft.Guests.Count(g => g.Answer == PartyAnswer.Yes), paid = draft.PaidGuests;
            int fee = PartyRules.Fee(3, w.Level);
            int expected = PartyRules.Cost(draft.Tier, draft.Place, draft.Own, w.Level, yes + paid, draft.Extras, fee, paid, false);
            Check(paid > 0 && draft.Coming == yes + paid && draft.Extras == Math.Min(12, capacity - draft.Coming) && cost == expected && !draft.Table,
                "party paid: the draft counts those who said yes and those who came for a fee as coming, fills the rest of the room, and costs the one sum (" + yes + " yes, " + paid + " paid, "
                + draft.Extras + " hired, " + cost + ")");
            long before = w.Cash0;
            PartyRefusal why = PartyDesk.Host(f, w, ask, out Party booked);
            Check(why == PartyRefusal.None && booked != null && booked.Paid == cost && w.Cash0 == before - cost && w.Ledger.Count == 1 && w.Ledger[0] == "-" + cost + " " + PartyDesk.HostKey + " pocket"
                  && booked.Extras == draft.Extras && booked.PaidGuests == paid && booked.Guests.Select(g => g.Answer).SequenceEqual(draft.Guests.Select(g => g.Answer)),
                "party paid: the booking takes the whole sum once and records the answers the page showed, the crowd and the fees with them");
            // Calling it off by the notice given: the paid sum back by the same share, nobody who was paid minds, and nothing is kept by booking and cancelling early.
            w.At(98, 9);
            long back0 = w.Back;
            int changes0 = w.Changes;
            PartyRefusal cancel = PartyDesk.Cancel(f, w, booked.Id);
            Check(cancel == PartyRefusal.None && booked.State == PartyState.Cancelled && w.Back - back0 == PartyRules.Refund(cost, booked.Start, w.Now) && w.Changes == changes0
                  && PartyRules.Refund(cost, booked.Start, PartyRules.Stamp(100, 9)) == cost * 80 / 100,
                "party paid: calling it off a day ahead gives 80 per cent of the whole sum back, fees and crowd with it, and nobody minds");
            w.At(100, 9);
            var fLate = new PartyFile { Seed = 9001 };
            PartyDesk.Host(fLate, w, PaidAsk(w, 101, 19, 3), out Party late);
            w.At(101, 17);
            int changesBefore = w.Changes, yesGuests = late.Guests.Count(g => g.Answer == PartyAnswer.Yes);
            PartyDesk.Cancel(fLate, w, late.Id);
            Check(w.Changes - changesBefore == yesGuests, "party paid: calling it off late, only those who said yes mind, and nobody paid to come does (" + (w.Changes - changesBefore) + " of " + yesGuests + ")");
            // A refusal comes before any money, whatever is paid for.
            var broke = new PartyFile { Seed = 9001 };
            w.At(100, 9);
            w.Cash0 = cost - 1;
            long beforeBroke = w.Cash0;
            int ledgerBroke = w.Ledger.Count;
            PartyRefusal poor = PartyDesk.Host(broke, w, ask, out Party none);
            Check(poor == PartyRefusal.NoMoney && none == null && w.Cash0 == beforeBroke && broke.Parties.Count == 0 && w.Ledger.Count == ledgerBroke,
                "party paid: a party the wallet cannot cover, fees and crowd included, is refused before any money moves");
            w.Cash0 = 100000;
            w.Reserve = 100000 - cost + 1;
            Check(PartyDesk.Host(new PartyFile { Seed = 9001 }, w, ask, out Party _) == PartyRefusal.Reserve, "party paid: the investors' reserve is held against the whole sum, fees and crowd included");
            w.Reserve = 0;

            // Money does not buy a guest: if nobody who is asked would say yes or take a fee, nobody comes, and the refusal says so before any money.
            var strangers = new PartyWorld();
            for (int i = 0; i < 4; i++)
            {
                SocialPerson s = PartyFriend(i, "Stranger " + i, SocialStage.Acquaintance);
                s.Familiarity = s.Affection = s.Trust = 2f;
                s.Age = 30;
                strangers.Cast.Add(s);
            }
            var ws = new WealthWorld();
            ws.Cast.AddRange(strangers.Cast);
            PaidDoor(ws, st);
            strangers.At(100, 9);
            PartyRefusal nobody = PartyDesk.Host(new PartyFile { Seed = 3 }, strangers, PaidAsk(strangers, 101, 19, 3), out Party _);
            Check(nobody == PartyRefusal.NobodyComes && strangers.Ledger.Count == 0, "party paid: nobody who does not know the host well comes for any fee, and a party with nobody coming is refused before any money");
            PaidDoor(ww, st);

            // A table: kept at a nightclub's bar, 400 flat, in the one sum; ignored at home, at a restaurant and at the player's own bar.
            PartyWorld bar = PaidTown(6, out WealthWorld wwb, out WealthState stb);
            PaidDoor(wwb, stb);
            bar.At(100, 9);
            var fb = new PartyFile { Seed = 55 };
            Party withTable = PartyDesk.Draft(fb, bar, PaidAsk(bar, 101, 21, 0, true, PartyPlace.Bar), out PlaceFacts _, out int _, out int costTable);
            Party without = PartyDesk.Draft(fb, bar, PaidAsk(bar, 101, 21, 0, false, PartyPlace.Bar), out PlaceFacts _, out int _, out int costPlain);
            Party atHome = PartyDesk.Draft(fb, bar, PaidAsk(bar, 101, 21, 0, true, PartyPlace.Home), out PlaceFacts _, out int _, out int costHome);
            Party atTable = PartyDesk.Draft(fb, bar, PaidAsk(bar, 101, 21, 0, true, PartyPlace.Restaurant), out PlaceFacts _, out int _, out int costRestaurant);
            bar.VenueOwn = true;
            Party own = PartyDesk.Draft(fb, bar, PaidAsk(bar, 101, 21, 0, true, PartyPlace.Bar), out PlaceFacts _, out int _, out int costOwn);
            bar.VenueOwn = false;
            Check(withTable.Table && !without.Table && costTable == costPlain + 400 && !atHome.Table && !atTable.Table && !own.Table
                  && costHome == PartyRules.Cost(atHome.Tier, atHome.Place, atHome.Own, bar.Level, atHome.Coming) && costRestaurant == PartyRules.Cost(atTable.Tier, atTable.Place, atTable.Own, bar.Level, atTable.Coming)
                  && costOwn == PartyRules.Cost(own.Tier, own.Place, own.Own, bar.Level, own.Coming),
                "party paid: a table at a nightclub's bar adds its 400 to the one sum, and at home, at a restaurant or at the player's own bar it is left out of both the party and the sum");
            bar.PriceLevel = 2000;
            Party dear = PartyDesk.Draft(fb, bar, PaidAsk(bar, 101, 21, 0, true, PartyPlace.Bar), out PlaceFacts _, out int _, out int costDear);
            Party dearPlain = PartyDesk.Draft(fb, bar, PaidAsk(bar, 101, 21, 0, false, PartyPlace.Bar), out PlaceFacts _, out int _, out int costDearPlain);
            Check(dear.Table && dearPlain.Coming == dear.Coming && costDear - costDearPlain == PriceRules.At(400, 2000), "party paid: the table's price follows the city's price level");
        }
        finally
        {
            PaidDoorShut();
        }
    }

    // ------------------------------------------------------------------------------------------------- a party with them, begun and held

    private static void PartyPaidPlayChecks()
    {
        Action<SocialPerson, int> hookBefore = LoveLinks.PartyGuest;
        Action<HostedParty> hear = null;
        try
        {
            PartyWorld w = PaidTown(6, out WealthWorld ww, out WealthState st);
            for (int i = 0; i < w.Cast.Count; i++)
            {
                w.Cast[i].Mood = i < 3 ? -2 : 0;   // three friends on a rough day, three free
                w.Cast[i].Traits |= SocialTrait.Reliable;
            }
            w.Sqm = 192;
            PaidDoor(ww, st);
            var evenings = new List<int>();
            LoveLinks.PartyGuest = (who, quality) => evenings.Add(who.Index);
            HostedParty told = default;
            int tolds = 0;
            hear = h => { told = h; tolds++; };
            PartyHosted.Held += hear;
            var f = new PartyFile { Seed = 9001 };
            w.At(100, 9);
            Party draft = PartyDesk.Draft(f, w, PaidAsk(w, 101, 19, 3), out PlaceFacts _, out int _, out int _);
            List<int> paidPeople = draft.Guests.Where(g => g.Answer == PartyAnswer.Paid).Select(g => g.Person).ToList();
            var cold = w.Cast.ToDictionary(p => p.Index, p => new[] { p.Familiarity, p.Affection, p.Trust, p.Shared });
            Party p1 = PaidParty(f, w, PaidAsk(w, 101, 19, 3), out PartyRefusal why);
            Check(why == PartyRefusal.None && p1 != null && p1.State == PartyState.Held && p1.Guests.Where(g => g.Answer == PartyAnswer.Paid).All(g => g.Came) && paidPeople.Count > 0
                  && p1.Extras == Math.Min(12, PartyRules.Capacity(PartyPlace.Home, 192) - p1.Coming),
                "party paid: those who came for a fee all come, and the crowd with them (" + paidPeople.Count + " paid, " + (p1 != null ? p1.Extras : -1) + " hired)");
            bool untouched = paidPeople.All(i => w.Cast[i].Familiarity == cold[i][0] && w.Cast[i].Affection == cold[i][1] && w.Cast[i].Trust == cold[i][2] && w.Cast[i].Shared == (int)cold[i][3]
                                                  && !w.Cast[i].Remembers(MemoryCode.Party) && !w.Cast[i].Remembers(MemoryCode.PartyBad) && !evenings.Contains(i));
            var friends = p1.Guests.Where(g => g.Answer == PartyAnswer.Yes && g.Came).Select(g => g.Person).ToList();
            bool warmed = friends.Count > 0 && friends.All(i => w.Cast[i].Familiarity > cold[i][0] && w.Cast[i].Remembers(MemoryCode.Party) && evenings.Contains(i));
            Check(untouched && warmed, "party paid: somebody paid to come gains no warmth, leaves no memory and is nobody's evening out, while each friend who came gains as ever (" + paidPeople.Count
                                       + " paid, " + friends.Count + " friends)");
            Check(tolds == 1 && told.Guests.Length == friends.Count && told.Guests.All(i => !paidPeople.Contains(i)) && told.Extras == p1.Extras && told.Paid == paidPeople.Count && !told.Table
                  && told.Cost == p1.Paid && w.Messed == p1.Crowd * PartyCatalogue.TidyPerGuest && p1.Crowd == p1.Came + p1.Extras,
                "party paid: another feature hears of the friends who came and not of those paid, with the crowd and the table, and the room's mess is for everybody in it");
            int crowd = p1.Crowd;
            var plainFile = new PartyFile { Seed = 9001 };
            Party plainParty = PaidParty(plainFile, w, PaidAsk(w, 102, 19, 0, false, PartyPlace.Home, PartyTier.Good, 3, 4, 5), out PartyRefusal _);
            Check(crowd >= PartyCatalogue.LargeFrom && PartyHosted.Large(f, 101) == p1 && plainParty != null && PartyHosted.Large(plainFile, 102) == null && plainParty.Crowd < PartyCatalogue.LargeFrom,
                "party paid: a hired crowd makes a party large enough for the morning's paper (" + crowd + " in the room), and the same friends alone do not");
            PartyHosted.Held -= hear;
            hear = null;

            // A table at a nightclub's bar: eight points better, a fifth more to each friend, and the caps that bind every party still bind it.
            PartyWorld bar = PaidTown(5, out WealthWorld wwb, out WealthState stb);
            foreach (SocialPerson p in bar.Cast)
            {
                p.Traits |= SocialTrait.Reliable;
            }
            PaidDoor(wwb, stb);
            var fp = new PartyFile { Seed = 21 };
            Party plain = PaidParty(fp, bar, PaidAsk(bar, 103, 21, 0, false, PartyPlace.Bar, PartyTier.Simple), out PartyRefusal _);
            Dictionary<int, int> counted0 = bar.Cast.ToDictionary(p => p.Index, p => PartyRules.Counted(fp.Of(p.Index, false), 103, PartyCatalogue.WindowDays));
            var barB = PaidTown(5, out WealthWorld wwb2, out WealthState stb2);
            foreach (SocialPerson p in barB.Cast)
            {
                p.Traits |= SocialTrait.Reliable;
            }
            PaidDoor(wwb2, stb2);
            var ft = new PartyFile { Seed = 21 };
            Party table = PaidParty(ft, barB, PaidAsk(barB, 103, 21, 0, true, PartyPlace.Bar, PartyTier.Simple), out PartyRefusal _);
            bool bigger = true, exact = true;
            foreach (SocialPerson p in barB.Cast.Where(x => table != null && table.Guests.Any(g => g.Person == x.Index && g.Came)))
            {
                int counted = PartyRules.Counted(ft.Of(p.Index, false), 103, PartyCatalogue.WindowDays);
                bigger &= counted > counted0[p.Index];
                exact &= counted == PartyRules.Worth(PartyTier.Simple, table.Quality, p, PartyPlace.Bar, true);
            }
            Check(plain != null && table != null && table.Table && table.Quality == Math.Min(100, plain.Quality + 8) && bigger && exact && barB.Notes.Contains("reallife_party_note_begun_table")
                  && !bar.Notes.Contains("reallife_party_note_begun_table"),
                "party paid: a table makes the party eight points better and each friend who came a fifth more, and the begun notice says the table is ready (" + (plain?.Quality ?? -1) + " and "
                + (table?.Quality ?? -1) + ")");
            // A party every day for a fortnight, all with a table at the best: no figure goes past what parties stop at, and no week holds more than the cap.
            PartyWorld run = PaidTown(5, out WealthWorld wwr, out WealthState str);
            foreach (SocialPerson p in run.Cast)
            {
                p.Traits |= SocialTrait.Reliable;
                p.Familiarity = p.Affection = p.Trust = 60f;
            }
            PaidDoor(wwr, str);
            var fr = new PartyFile { Seed = 8 };
            bool capped = true, ceiling = true;
            var refusals = new List<string>();
            for (int day = 110; day < 124; day++)
            {
                PaidParty(fr, run, PaidAsk(run, day, 21, 3, true, PartyPlace.Bar, PartyTier.Lavish), out PartyRefusal refused);
                refusals.Add(refused.ToString());
                foreach (SocialPerson p in run.Cast)
                {
                    capped &= PartyRules.Counted(fr.Of(p.Index, false), day, PartyCatalogue.WindowDays) <= 1000;
                    ceiling &= p.Familiarity <= 70.01f && p.Affection <= 70.01f && p.Trust <= 70.01f;
                }
            }
            Check(capped && ceiling && refusals.Count(x => x == PartyRefusal.None.ToString()) == 14 && fr.Parties.All(x => x.State == PartyState.Held && x.Table),
                "party paid: a table at every party of a fortnight never gives a week past the cap or any figure past the ceiling (" + refusals.Count(x => x == PartyRefusal.None.ToString()) + " held)");
        }
        finally
        {
            if (hear != null)
            {
                PartyHosted.Held -= hear;
            }
            LoveLinks.PartyGuest = hookBefore;
            PaidDoorShut();
        }
    }

    // ------------------------------------------------------------------------------------------------- word gets out

    private static void PartyPaidFoundChecks()
    {
        try
        {
            int foundSeed = 0, quietSeed = 0;
            for (int s = 1; s < 5000 && (foundSeed == 0 || quietSeed == 0); s++)
            {
                if (PartyRules.Roll(s, PartyRules.PurposeFound, 1, 0) < PartyCatalogue.FoundChance)
                {
                    foundSeed = foundSeed == 0 ? s : foundSeed;
                }
                else
                {
                    quietSeed = quietSeed == 0 ? s : quietSeed;
                }
            }
            int found = 0;
            for (int id = 1; id <= 10000; id++)
            {
                found += PartyRules.Roll(1234, PartyRules.PurposeFound, id, 0) < PartyCatalogue.FoundChance ? 1 : 0;
            }
            Check(foundSeed > 0 && quietSeed > 0 && found > 1300 && found < 1700, "party paid: word gets out about 15 in 100 times a party was filled with hired strangers (" + found + " of 10,000)");
            var heard = new List<int>();
            int Run(int seed, int sqm, int pay)
            {
                PartyWorld w = PartyTown(4);
                foreach (SocialPerson p in w.Cast)
                {
                    p.Age = 30;
                }
                var ww = new WealthWorld();
                ww.Cast.AddRange(w.Cast);
                w.Sqm = sqm;
                PaidDoor(ww, new WealthState { Seed = 4711 });
                PartyPayBridges.Exposed = n => heard.Add(n);
                heard.Clear();
                var f = new PartyFile { Seed = seed };
                Party p1 = PaidParty(f, w, PaidAsk(w, 101, 19, pay), out PartyRefusal why);
                return why == PartyRefusal.None && p1 != null && p1.State == PartyState.Held ? p1.Extras : -1;
            }
            int bigCrowd = Run(foundSeed, 192, 1);
            int told = heard.Count;
            int toldWith = told > 0 ? heard[0] : -1;
            Run(quietSeed, 192, 1);
            int quiet = heard.Count;
            int smallCrowd = Run(foundSeed, 64, 1);
            int small = heard.Count;
            Check(bigCrowd >= PartyCatalogue.FoundFrom && told == 1 && toldWith == bigCrowd && quiet == 0 && smallCrowd < PartyCatalogue.FoundFrom && smallCrowd > 0 && small == 0,
                "party paid: a party with six strangers or more can be found out, once, with the number hired, a smaller one or a quiet one never (" + bigCrowd + " and " + smallCrowd + " hired)");
            PartyPayBridges.Exposed = n => throw new InvalidOperationException("a fault in the other feature");
            PartyWorld wf = PartyTown(4);
            foreach (SocialPerson p in wf.Cast)
            {
                p.Age = 30;
            }
            var wwf = new WealthWorld();
            wwf.Cast.AddRange(wf.Cast);
            wf.Sqm = 192;
            PaidDoor(wwf, new WealthState { Seed = 4711 });
            PartyPayBridges.Exposed = n => throw new InvalidOperationException("a fault in the other feature");
            Party held = PaidParty(new PartyFile { Seed = foundSeed }, wf, PaidAsk(wf, 101, 19, 1), out PartyRefusal _);
            Check(held != null && held.State == PartyState.Held, "party paid: a fault in whoever tells the city leaves the party held");
        }
        finally
        {
            PaidDoorShut();
        }
    }

    // ------------------------------------------------------------------------------------------------- the save

    private static void PartyPaidStoreChecks()
    {
        var f = new PartyFile { Seed = 321, NextId = 9 };
        var p = new Party { Id = 4, Place = PartyPlace.Bar, Tier = PartyTier.Lavish, State = PartyState.Planned, Day = 120, Hour = 21, Street = "Venue Street", Number = 7, Name = "The Venue", Paid = 1450,
            Sqm = 96, Extras = 7, Table = true };
        p.Guests.Add(new PartyGuest { Person = 2, Answer = PartyAnswer.Paid });
        p.Guests.Add(new PartyGuest { Person = 3, Answer = PartyAnswer.Yes });
        p.Guests.Add(new PartyGuest { Person = 5, Answer = PartyAnswer.Paid, Came = true });
        f.Parties.Add(p);
        var q = new Party { Id = 5, Place = PartyPlace.Home, State = PartyState.Planned, Day = 121, Hour = 19, Paid = 90 };
        q.Guests.Add(new PartyGuest { Person = 1, Answer = PartyAnswer.Yes });
        f.Parties.Add(q);
        string line = PartyStore.Write(f);
        PartyFile back = PartyStore.Read(line, out int _);
        Party b = back?.Find(4), c = back?.Find(5);
        Check(b != null && c != null && b.Extras == 7 && b.Table && b.Guests.Count == 3 && b.Guests[0].Answer == PartyAnswer.Paid && b.Guests[2].Came && b.PaidGuests == 2 && b.Coming == 3 && c.Extras == 0
              && !c.Table && c.Guests.Count == 1 && PartyStore.Write(back) == line,
            "party paid: a party's crowd, its table and a guest who came for a fee are saved and read back, and the line writes itself again exactly");
        // A line from before: a party record that ends with its guests, with neither field.
        string old = string.Join("^", line.Split('^').Select(part => part.StartsWith("P#", StringComparison.Ordinal) ? string.Join("#", part.Split('#').Reverse().Skip(2).Reverse()) : part));
        PartyFile older = PartyStore.Read(old, out int _);
        Party o = older?.Find(4), o2 = older?.Find(5);
        Check(old != line && o != null && o2 != null && o.Extras == 0 && !o.Table && o.Guests.Count == 3 && o.Guests[0].Answer == PartyAnswer.Paid && o2.Extras == 0 && !o2.Table && o2.Guests.Count == 1
              && o.Paid == 1450 && o.Sqm == 96,
            "party paid: a line saved before the crowd and the table existed loads with none of either and everything else as it was");
        // The answer is a number: a version that does not know it reads it as no yes. Out-of-bounds fields are held.
        string wild = line.Replace("#7#1", "#99#1");
        Party w2 = PartyStore.Read(wild, out int _)?.Find(4);
        Check(w2 != null && w2.Extras == PartyCatalogue.ExtrasMost && line.Contains(":" + (int)PartyAnswer.Paid + ":") && (int)PartyAnswer.Paid == 8
              && PartyStore.Read(line.Replace("#7#1", "#-4#x"), out int _)?.Find(4).Extras == 0,
            "party paid: the paid answer is the number 8 appended after the others, and a crowd of 99 in a damaged line is held to twelve and a negative one to none");
        // Another feature's parts and a newer line's extra fields are passed over.
        PartyFile newer = PartyStore.Read(line.Replace("#7#1", "#7#1#future#field") + "^Z#unknown", out int _);
        Check(newer != null && newer.Find(4) != null && newer.Find(4).Extras == 7 && newer.Find(4).Table, "party paid: a line from a newer version is read as far as it goes");
    }

    // ------------------------------------------------------------------------------------------------- the door shut

    private static void PartyPaidOffChecks()
    {
        try
        {
            PartyWorld w = PaidTown(8, out WealthWorld ww, out WealthState st);
            foreach (SocialPerson p in w.Cast)
            {
                p.Mood = -2;
            }
            w.At(100, 9);
            var f = new PartyFile { Seed = 9001 };
            PartyAsk plain = PaidAsk(w, 101, 19, 0), pays = PaidAsk(w, 101, 19, 3, true, PartyPlace.Home);
            Party wanted = PartyDesk.Draft(f, w, plain, out PlaceFacts _, out int _, out int costPlain);
            // No bridge at all.
            PaidDoorShut();
            Party shut = PartyDesk.Draft(f, w, pays, out PlaceFacts _, out int _, out int costShut);
            Check(shut.Guests.Select(g => g.Answer).SequenceEqual(wanted.Guests.Select(g => g.Answer)) && shut.Extras == 0 && !shut.Table && costShut == costPlain && !PartyDesk.PayOn,
                "party paid: with the door shut a party asked for with fees and a crowd is the party without, in its answers, its crowd and its cost");
            // A bridge that answers yes to everything, with the option off: the page cannot be talked into it.
            PartyPayBridges.PayOn = () => false;
            PartyPayBridges.PaidAnswer = (p, seed, party, level) => true;
            Party off = PartyDesk.Draft(f, w, pays, out PlaceFacts _, out int _, out int costOff);
            Check(off.Guests.All(g => g.Answer != PartyAnswer.Paid) && off.Extras == 0 && !off.Table && costOff == costPlain, "party paid: with the option off nothing a button or a bridge says brings a paid guest, a crowd or a table");
            // A door that is open and a bridge that fails: no paid guest, the party stands.
            PartyPayBridges.PayOn = () => true;
            PartyPayBridges.PaidAnswer = (p, seed, party, level) => throw new InvalidOperationException("fault");
            Party fault = PartyDesk.Draft(f, w, PaidAsk(w, 101, 19, 3), out PlaceFacts _, out int _, out int _);
            PartyPayBridges.PayOn = () => throw new InvalidOperationException("fault");
            Party faultOn = PartyDesk.Draft(f, w, pays, out PlaceFacts _, out int _, out int costFaultOn);
            Check(fault.Guests.All(g => g.Answer != PartyAnswer.Paid) && faultOn.Extras == 0 && costFaultOn == costPlain, "party paid: a fault in Wealth is a door shut, never a paid guest and never a crash");
            // A party booked with the door open is held as it was booked when the door shuts before it begins: the paid still come, the crowd is there, nothing more is asked.
            PaidDoor(ww, st);
            PartyWorld w2 = PaidTown(5, out WealthWorld ww2, out WealthState st2);
            foreach (SocialPerson p in w2.Cast)
            {
                p.Traits |= SocialTrait.Reliable;
            }
            w2.Sqm = 192;
            PaidDoor(ww2, st2);
            var f2 = new PartyFile { Seed = 9001 };
            w2.At(100, 9);
            PartyDesk.Host(f2, w2, PaidAsk(w2, 101, 19, 2), out Party booked);
            PaidDoorShut();
            w2.At(101, 19, 5);
            PartyDesk.Begin(f2, w2, booked.Id);
            w2.Minute = booked.End;
            PartyDesk.Tick(f2, w2);
            Check(booked.State == PartyState.Held && booked.Crowd == booked.Came + booked.Extras && booked.Extras > 0 && w2.Ledger.Count == 1,
                "party paid: a party booked with the door open is held as booked if the option is switched off before it begins, and nothing more is charged");
        }
        finally
        {
            PaidDoorShut();
        }
    }

    // ------------------------------------------------------------------------------------------------- the pages

    private static void PartyPaidPageChecks()
    {
        VentModel on = UiSamples.Parties((k, e) => e, "host"), paid = UiSamples.Parties((k, e) => e, "host_paid"), off = UiSamples.Parties((k, e) => e, "host_nopay");
        string[] LabelsOf(VentModel m) => m.Left.Where(x => x.Kind == VentBlockKind.Choice || x.Kind == VentBlockKind.Row).Select(x => x.Text).ToArray();
        string[] a = LabelsOf(on), b = LabelsOf(paid), c = LabelsOf(off);
        Check(a.Contains("Pay people to come") && a.Contains("A VIP table") && b.Contains("Pay people to come") && b.Contains("A VIP table") && !c.Contains("Pay people to come") && !c.Contains("A VIP table")
              && !c.Contains("Paid to come, a head") && !c.Contains("Come for a fee") && !c.Contains("The table"),
            "party paid: the form has the two new rows while Wealth's door is open and not while it is shut");
        VentBlock tableOn = on.Left.First(x => x.Text == "A VIP table"), tableBar = paid.Left.First(x => x.Text == "A VIP table");
        Check(tableOn.Kind == VentBlockKind.Row && tableOn.Value == "No table at this place" && tableBar.Kind == VentBlockKind.Choice && tableBar.Value == "Yes"
              && paid.Left.Any(x => x.Text == "The table") && paid.Left.Any(x => x.Text == "Come for a fee") && !on.Left.Any(x => x.Text == "Come for a fee"),
            "party paid: at home the table row says there is none to keep, at a nightclub's bar it is a choice that shows what it costs, and the crowd and the fee are on the form only when paid");
        Check(paid.Right.Any(x => x.Kind == VentBlockKind.Table), "party paid: the guest list is still on the form with a paid guest's answer in it");
        string pages = ModSource(@"Ui\Parties\PartyPages.cs");
        Check(pages.Contains("p.Answer == PartyAnswer.Yes || p.Answer == PartyAnswer.Paid") && pages.Contains("case PartyAnswer.Paid: return \"Would come for a fee\";") && pages.Contains("act.NextPay()")
              && pages.Contains("act.NextTable()"), "party paid: a paid guest's chip is the colour of a yes and says why, and both buttons reach the director");
        Check(PartyKeys.Answer(PartyAnswer.Paid) == "reallife_party_answer_paid" && PartyKeys.Pay(0) == "reallife_party_pay_none" && PartyKeys.Pay(1) == "reallife_party_pay_small"
              && PartyKeys.Pay(2) == "reallife_party_pay_well" && PartyKeys.Pay(3) == "reallife_party_pay_lot" && PartyKeys.Pay(9) == "reallife_party_pay_lot"
              && PartyKeys.Table(true) == "reallife_party_table_yes" && PartyKeys.Table(false) == "reallife_party_table_no",
            "party paid: every answer, level and table choice has its own key");
        var def = UiScreens.Find("parties");
        Check(def != null && new[] { "reallife_party_answer_paid", "reallife_party_f_pay", "reallife_party_f_table", "reallife_party_pay_lot", "reallife_party_table_yes", "reallife_party_f_pay_note" }.All(def.Keys.Contains),
            "party paid: the screen's key list holds the new labels");
    }

    // ------------------------------------------------------------------------------------------------- the wiring and the source

    private static void PartyPaidSourceChecks()
    {
        string links = ModSource(@"Wiring\Wiring.WealthPartyLinks.cs"), party = ModSource(@"Wiring\Wiring.PartyLinks.cs"), desk = ModSource(@"Parties\PartyDesk.cs");
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), guide = ModSource(@"Parties\PartyGuide.cs");
        string director = ModSource(@"Wealth\WealthDirector.Party.cs"), tests = ModSource(@"Parties\PartyDirector.Tests.cs");
        string[] sets = { "PayOn", "PaidAnswer", "Exposed" };
        Check(sets.All(x => links.Contains("PartyPayBridges." + x + " = " + x + ";") && links.Contains("PartyPayBridges." + x + " = null;")) && links.Contains("PartyHosted.Held += LavishHandler;")
              && links.Contains("PartyHosted.Held -= LavishHandler;") && party.Contains("WealthPartyLinks.Connect();") && party.Contains("WealthPartyLinks.Disconnect();")
              && links.Contains("private static readonly Action<HostedParty> LavishHandler = Lavish;"),
            "party paid wiring: every bridge set on connect is put back on disconnect, the listener is added and taken off by one delegate made once, and the party's own links call both");
        Check(links.Contains("PartyDirector.On && wealth != null && wealth.PartyOn") && director.Contains("public bool PartyOn => Running && Settings.WealthParty;")
              && links.Contains("if (!PayOn() || party.Quality < PartyCatalogue.GoodFrom || (party.Tier != PartyTier.Lavish && !party.Table)") && links.Contains("SchemeDirector.Hosted(guest.Index)")
              && links.Contains("FameDirector.Instance?.PrivateScandal(1, 0);") && links.Contains("FlareDirector.Instance?.Gossip(3, 0);") && links.Contains("Fault(\"WealthPartyLinks.Lavish\", e);"),
            "party paid wiring: every answer reads the options on each call, the lavish door is for a good party that was lavish or had a table and asks the schemes' hosted door for each friend who came, and a fault is said once");
        Check(settings.Contains("public const string WealthPartyId = \"wealth_party\";") && settings.Contains("public static bool WealthParty = true;")
              && settings.Contains("WealthParty = Bool(modId, WealthPartyId, WealthParty);") && mod.Contains("Settings.WealthPartyId, \"reallife_party_pay_enabled\"")
              && mod.Contains("\"reallife_party_test_paid\", () => Parties.PartyDirector.Instance?.TestPaid()") && tree.Contains(".Opt(\"wealth_party\", \"wealth\", \"living_parties\")")
              && guide.Contains("Features.Add(\"parties_paid\", \"reallife_meta_title_parties_paid\")") && guide.Contains(".Owns(Settings.WealthPartyId)") && guide.Contains(".Test(\"reallife_party_test_paid\")")
              && ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"parties_paid\", CityScope.AnyCity") && tests.Contains("public void TestPaid()"),
            "party paid wiring: one option, on by default, with a section of its own on the options page, its Guide entry, its city line and its test in Options");
        Check(desk.Contains("PartyPayBridges.PayOn != null && PartyPayBridges.PayOn()") && desk.Contains("PartyPayBridges.PaidAnswer != null && PartyPayBridges.PaidAnswer(who, seed, party, level)")
              && desk.Contains("PartyPayBridges.Exposed?.Invoke(extras);") && desk.Contains("PartyRules.PayCan(answer, pay) && TakesFee(who, f.Seed, p.Id, pay)") && !desk.Contains("RealLifeOverhaul.Wealth"),
            "party paid wiring: the desk asks the door only through the party's own bridges and names no other feature");
        string[] free = { @"Parties\PartyPayBridges.cs", @"Wealth\WealthRules.Party.cs", @"Wealth\WealthDesk.Party.cs", @"Parties\PartyRules.cs", @"Parties\PartyDesk.cs", @"Parties\PartyStore.cs", @"Parties\PartyHosted.cs" };
        Check(free.All(file => !ModSource(file).Contains("UnityEngine") && !ModSource(file).Contains("System.Random") && !ModSource(file).Contains("DateTime") && !ModSource(file).Contains("GetHashCode")),
            "party paid: the rules and the steps are game-free and draw from no clock and no generator but the save's seed");
        // The hired crowd is a number and nothing else: nobody named, drawn or described, nothing spawned (the Guide says so).
        Check(typeof(Party).GetField("Extras").FieldType == typeof(int) && typeof(HostedParty).GetField("Extras").FieldType == typeof(int)
              && !ModSource(@"Parties\PartyDesk.cs").Contains("new SocialPerson"),
            "party paid: a hired crowd is a count and nothing more, so nobody is named, drawn or described and the game is asked to spawn nobody");
        Check(WealthRules.SaltPaidGuest != WealthCatalogue.SaltProud && WealthRules.SaltPaidGuest != WealthCatalogue.SaltGreedy && WealthRules.SaltPaidGuest != WealthCatalogue.SaltAnswer
              && WealthRules.SaltPaidGuest != WealthCatalogue.SaltHint && WealthRules.SaltPaidGuest != WealthCatalogue.SaltStrict && WealthRules.SaltPaidGuest != WealthCatalogue.SaltLine
              && PartyRules.PurposeFound != PartyRules.PurposeAnswer && PartyRules.PurposeFound != PartyRules.PurposeFar && PartyRules.PurposeFound != PartyRules.PurposeRough
              && PartyRules.PurposeFound != PartyRules.PurposeShow && PartyRules.PurposeFound != PartyRules.PurposeInvite && PartyRules.PurposeFound != PartyRules.PurposeHost
              && PartyRules.PurposeFound != PartyRules.PurposeStaff && PartyRules.PurposeFound != PartyRules.PurposeRivalKind && PartyRules.PurposeFound != PartyRules.PurposeRivalWhen
              && PartyRules.PurposeFound != PartyRules.PurposeInvitePlace, "party paid: a fee and being found out each have a draw of their own that no other draw shares");
        string coverage = System.IO.File.ReadAllText(ModRoot() + "RealLifeOverhaul.Build/StandardCheck/guide-coverage.txt");
        Check(coverage.Contains("parties\treallife_guide_parties,reallife_guide_party_paid\t"), "party paid: the docs page of parties is covered by both of its Guide pages");
    }

    private static string ModRoot()
    {
        string path = ModSourcePath(@"Core\Settings.cs");
        return path.Substring(0, path.IndexOf("Assets", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------------------------------------- the texts

    private static void PartyPaidTextChecks()
    {
        string[] keys =
        {
            "reallife_party_f_pay", "reallife_party_pay_none", "reallife_party_pay_small", "reallife_party_pay_well", "reallife_party_pay_lot", "reallife_party_f_table", "reallife_party_f_table_none",
            "reallife_party_table_no", "reallife_party_table_yes", "reallife_party_f_fee", "reallife_party_f_paid", "reallife_party_f_paid_count", "reallife_party_f_table_cost",
            "reallife_party_f_pay_note", "reallife_party_answer_paid", "reallife_party_row_extras", "reallife_party_row_table", "reallife_party_row_both", "reallife_party_note_begun_table",
            "reallife_party_note_found", "reallife_party_note_favour", "reallife_party_test_paid", "reallife_party_test_paid_off", "reallife_party_test_paid_done", "reallife_party_pay_enabled",
            "reallife_opt_tip_wealth_party", "reallife_meta_title_parties_paid", "reallife_guide_party_paid_about", "reallife_guide_party_paid", "reallife_opt_sec_partiespaid"
        };
        Dictionary<string, string> en = LocaleFile("en");
        Check(keys.All(en.ContainsKey), "party paid texts: every new key is in English (" + string.Join(", ", keys.Where(k => !en.ContainsKey(k))) + ")");
        var marks = keys.Where(k => en.TryGetValue(k, out string v) && (v.Contains("!") || v.Contains("—") || v.Contains("–") || v.Contains(" - ") || v.Contains(";"))).ToList();
        var notices = new[] { "reallife_party_note_begun_table", "reallife_party_note_found", "reallife_party_note_favour", "reallife_party_test_paid_off", "reallife_party_test_paid_done" };
        Check(marks.Count == 0 && notices.All(k => en[k].Length <= 240 && en[k].TrimEnd().EndsWith(".", StringComparison.Ordinal)),
            "party paid texts: no exclamation mark, dash or semicolon, and every notice is a sentence of 240 characters at most (" + string.Join(", ", marks) + ")");
        int Words(string s) => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
        string label = en["reallife_party_pay_enabled"], tip = en["reallife_opt_tip_wealth_party"], test = en["reallife_party_test_paid"];
        Check(Words(label) <= 9 && label.Length <= 60 && Words(tip) <= 32 && tip.Length <= 190 && Words(test) <= 13 && test.Length <= 80
              && !new[] { "tier", "pool", "feature", "toggle", "bridge" }.Any(x => (label + " " + test).ToLowerInvariant().Split(' ').Contains(x)),
            "party paid texts: the option's label, its tip and its test button keep to the options page's limits (" + Words(label) + " words, " + Words(tip) + " words and " + tip.Length + " characters, "
            + Words(test) + " words)");
        var fills = new Dictionary<string, string[]>
        {
            { "reallife_party_f_paid_count", new[] { "hired", "paid" } }, { "reallife_party_row_extras", new[] { "hired", "paid" } }, { "reallife_party_row_both", new[] { "hired", "paid" } },
            { "reallife_party_note_begun_table", new[] { "count", "place", "until" } }, { "reallife_party_note_found", new[] { "count" } }, { "reallife_party_note_favour", new[] { "name" } },
            { "reallife_party_test_paid_done", new[] { "cost", "hired", "paid", "place" } }
        };
        var wrong = new List<string>();
        foreach (string code in ModLanguages.All)
        {
            Dictionary<string, string> words = LocaleFile(code);
            foreach (KeyValuePair<string, string[]> fill in fills)
            {
                if (words == null || !words.TryGetValue(fill.Key, out string text))
                {
                    continue;
                }
                var names = System.Text.RegularExpressions.Regex.Matches(text, "\\{([a-z_]+)\\}").Select(x => x.Groups[1].Value).Distinct().OrderBy(x => x).ToArray();
                if (!names.SequenceEqual(fill.Value.OrderBy(x => x)))
                {
                    wrong.Add(code + ":" + fill.Key);
                }
            }
        }
        Check(wrong.Count == 0, "party paid texts: each text names exactly what the code fills, in every language that has it (" + string.Join(", ", wrong.Take(5)) + ")");
        string page = en["reallife_guide_party_paid"], code2 = ModSource(@"Parties\PartyGuide.cs");
        var facts = System.Text.RegularExpressions.Regex.Matches(page, "\\{([a-z_]+)\\}").Select(x => x.Groups[1].Value).Distinct().ToList();
        Check(facts.Count >= 9 && facts.All(x => code2.Contains(".Fact(\"" + x + "\"")) && page.Contains("<b>" + en["reallife_party_pay_enabled"] + "</b>") && page.Contains("<b>" + en["reallife_party_f_pay"] + "</b>")
              && page.Contains("<b>" + en["reallife_party_f_table"] + "</b>") && page.Contains("<b>" + en["reallife_party_tab_host"] + "</b>") && page.Contains("<b>" + en["reallife_party_app"] + "</b>"),
            "party paid texts: the Guide page names the option and the form's rows by their own names, and every figure in it is filled from the catalogue");
    }
}
