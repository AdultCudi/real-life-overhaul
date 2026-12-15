using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using RealLifeOverhaul;
using RealLifeOverhaul.Wealth;

// Wealth, stage two (run with --wealth): money for somebody who says no to a plan, money to keep a night quiet, and the rival tycoons' secrets. Every step is the very code the game runs
// (WealthDesk) against the checks' own world with a ledger of every money move.
internal static partial class Program
{
    // The old FirstSlot, as it was before a paid person could be asked at an hour they would be at work: the golden the new parameter's default must still equal.
    private static float WealthOldFirstSlot(SocialPerson person, OutingDef def, float from, Func<int, bool> weekend)
    {
        float start = (float)Math.Ceiling(from / 60f) * 60f;
        for (int i = 0; i < SocialRules.PlanLookHours; i++)
        {
            float at = start + i * 60f;
            int day = (int)Math.Floor(at / 60f / 24f);
            int hour = (int)Math.Floor((at - day * 60f * 24f) / 60f);
            bool open = hour >= def.From && hour < def.To || (def.To > 24 && hour < def.To - 24);
            if (open && person.FreeAt(hour, weekend(day)) && !person.Asleep(hour))
            {
                return at;
            }
        }
        return -1f;
    }

    // A day on which this person gives this verdict to this offer for their time: the answer is the same all day, so a check can look for the day it wants.
    private static int WealthDayFor(WealthState st, WealthWorld w, SocialPerson p, WealthKind kind, int step, WealthVerdict wanted)
    {
        for (int day = 50; day < 6000; day++)
        {
            w.Today = day;
            if (WealthDesk.PaidVerdict(st, w, p, kind, step) == wanted)
            {
                return day;
            }
        }
        return -1;
    }

    // The same for an offer of silence.
    private static int HushDayFor(WealthState st, WealthWorld w, SocialPerson p, int step, WealthVerdict wanted)
    {
        for (int day = 400; day < 6000; day++)
        {
            w.Today = day;
            if (WealthRules.Answer(WealthKind.Hush, step, WealthDesk.TemperOf(st, w, p), p.Traits, SocialTrait.None, p.Closeness, WealthRules.HushRoll(st.Seed, p.Index, step, day)) == wanted)
            {
                return day;
            }
        }
        return -1;
    }

    // An ordinary person: not proud, not greedy.
    private static SocialPerson WealthOrdinary(WealthWorld w, WealthState st, int closeness = 30, SocialTrait traits = SocialTrait.None) => WealthTempered(w, st, false, false, closeness, traits);

    private static SocialPerson WealthTempered(WealthWorld w, WealthState st, bool proud, bool greedy, int closeness = 30, SocialTrait traits = SocialTrait.None)
    {
        for (int i = 0; i < 2000; i++)
        {
            SocialPerson p = w.Add(closeness, traits);
            WealthTemper t = WealthDesk.TemperOf(st, w, p);
            if (t.Proud == proud && t.Greedy == greedy)
            {
                return p;
            }
        }
        return w.Add(closeness, traits);
    }

    // ---- 4: money for somebody who says no to a plan

    private static void WealthPaidChecks()
    {
        Check(WealthRules.PaidCost(0, 1000) == 50 && WealthRules.PaidCost(1, 1000) == 150 && WealthRules.PaidCost(2, 1000) == 500 && WealthRules.PaidCost(2, 2000) == 1000 && WealthRules.PaidCost(-4, 1000) == 50
              && WealthRules.PaidCost(9, 1000) == 500, "wealth paid plans: the three offers cost 50, 150 and 500 at the start's prices and follow the city's prices");

        // The odds an ordinary person takes it, for a rough day and for a busy week, and the share who are insulted.
        var w = new WealthWorld();
        var st = new WealthState { Seed = 91 };
        SocialPerson plain = WealthOrdinary(w, st);
        var counts = new int[2, 3];
        var insulted = new int[3];
        const int days = 6000;
        for (int day = 1; day <= days; day++)
        {
            w.Today = day;
            for (int step = 0; step < 3; step++)
            {
                counts[0, step] += WealthDesk.PaidVerdict(st, w, plain, WealthKind.MoodRefusal, step) == WealthVerdict.Takes ? 1 : 0;
                counts[1, step] += WealthDesk.PaidVerdict(st, w, plain, WealthKind.BusyRefusal, step) == WealthVerdict.Takes ? 1 : 0;
                insulted[step] += WealthDesk.PaidVerdict(st, w, plain, WealthKind.MoodRefusal, step) == WealthVerdict.Offended ? 1 : 0;
            }
        }
        int[] mood = { 450, 600, 750 }, busy = { 300, 450, 600 };
        bool odds = true;
        for (int step = 0; step < 3; step++)
        {
            odds &= Math.Abs(counts[0, step] * 1000 / days - mood[step]) < 35 && Math.Abs(counts[1, step] * 1000 / days - busy[step]) < 35 && Math.Abs(insulted[step] * 1000 / days - 100) < 30;
        }
        Check(odds, "wealth paid plans: an ordinary person takes pay for a rough day about 45, 60 and 75 in a hundred, for a busy week 30, 45 and 60, and one in ten is insulted");

        // The same answer on the same day, in any order and after a save and a load.
        var forward = new List<WealthVerdict>();
        for (int day = 1; day <= 300; day++)
        {
            w.Today = day;
            forward.Add(WealthDesk.PaidVerdict(st, w, plain, WealthKind.BusyRefusal, day % 3));
        }
        WealthState reloaded = WealthStore.Read(WealthStore.Write(st), out _);
        bool same = true;
        for (int day = 300; day >= 1; day--)
        {
            w.Today = day;
            same &= WealthDesk.PaidVerdict(reloaded, w, plain, WealthKind.BusyRefusal, day % 3) == forward[day - 1];
        }
        Check(same, "wealth paid plans: the same person, offer and day give the same answer in any order and after a save and a load");

        // Nothing is taken until the plan is made: a yes moves no money, and money is booked once, after it.
        bool noneYet = true, once = true, refusalsFree = true;
        foreach (WealthKind kind in new[] { WealthKind.MoodRefusal, WealthKind.BusyRefusal })
        {
            for (int step = 0; step < 3; step++)
            {
                var world = new WealthWorld { Cash = 100000 };
                var state = new WealthState { Seed = 5 + step };
                SocialPerson p = WealthOrdinary(world, state);
                int day = WealthDayFor(state, world, p, kind, step, WealthVerdict.Takes);
                PaidResult r = WealthDesk.PaidAnswer(state, world, p, kind, step);
                noneYet &= day > 0 && r.Outcome == PaidOutcome.Takes && world.Paid == 0 && world.Ledger.Count == 0 && r.Price == WealthRules.PaidCost(step, 1000);   // (a plan that ends in "nowhere" stops here)
                bool booked = WealthDesk.PaidBook(state, world, p, r.Price);
                once &= booked && world.Ledger.Count == 1 && world.Ledger[0] == WealthDesk.PaidKey + ":" + r.Price && world.Paid == r.Price && state.PersonOf(p.Index, false).PaidYes == 1;
                int no = WealthDayFor(state, world, p, kind, step, WealthVerdict.Declines);
                long before = world.Paid;
                PaidResult d = WealthDesk.PaidAnswer(state, world, p, kind, step);
                refusalsFree &= no > 0 && d.Outcome == PaidOutcome.Declines && world.Paid == before && world.AffectionGiven == 0f && !p.Remembers(MemoryCode.Rude);
            }
        }
        Check(noneYet, "wealth paid plans: nothing is booked when they say yes, so a plan that ends in nowhere or fails costs nothing");
        Check(once, "wealth paid plans: the money is booked once, at the offer's price, through the one money door, once the plan is made");
        Check(refusalsFree, "wealth paid plans: a no costs no money and no warmth");

        // The wallet is read before the plan and again at booking: the floor of the investors is not spare cash.
        var poor = new WealthWorld { Cash = 1100, Floor = 1000 };
        var st2 = new WealthState { Seed = 6 };
        SocialPerson q = poor.Add(30);
        Check(!WealthDesk.PaidCovers(poor, 150) && WealthDesk.PaidCovers(poor, 100) && !WealthDesk.PaidBook(st2, poor, q, 150) && poor.Ledger.Count == 0 && WealthDesk.PaidBook(st2, poor, q, 100) && poor.Cash == 1000,
            "wealth paid plans: the offer must be covered by the cash over the investors' floor, and a booking that cannot be covered takes nothing");

        // An insult: warmth lost, a rude word remembered, and an envious or greedy person's talk reaches the player's name once a week when the city knows them.
        var ow = new WealthWorld { Cash = 100000, Recog = 80 };
        var os = new WealthState { Seed = 33 };
        SocialPerson envious = WealthOrdinary(ow, os, 30, SocialTrait.Envious);
        int offendedDay = WealthDayFor(os, ow, envious, WealthKind.MoodRefusal, 0, WealthVerdict.Offended);
        PaidResult o = WealthDesk.PaidAnswer(os, ow, envious, WealthKind.MoodRefusal, 0);
        Check(offendedDay > 0 && o.Outcome == PaidOutcome.Offended && ow.Paid == 0 && Math.Abs(ow.AffectionGiven + 4f) < 0.001f && Math.Abs(ow.TrustGiven + 2f) < 0.001f && envious.Remembers(MemoryCode.Rude)
              && o.Talked && ow.Dents == WealthCatalogue.TalkDent && ow.GossipLost == WealthCatalogue.TalkLost && os.LastTalk == offendedDay,
            "wealth paid plans: an insulted person loses four points of affection and two of trust, remembers a rude word, and an envious one's talk costs a dent and some followers");
        var quiet = new WealthWorld { Cash = 100000, Recog = 80 };
        var qs = new WealthState { Seed = 33 };
        SocialPerson calm = WealthOrdinary(quiet, qs);
        int calmDay = WealthDayFor(qs, quiet, calm, WealthKind.MoodRefusal, 0, WealthVerdict.Offended);
        PaidResult c = WealthDesk.PaidAnswer(qs, quiet, calm, WealthKind.MoodRefusal, 0);
        Check(calmDay > 0 && c.Outcome == PaidOutcome.Offended && !c.Talked && quiet.Dents == 0 && quiet.GossipLost == 0, "wealth paid plans: an ordinary person who is insulted does not talk");
        Check(WealthRules.TalkReaches(80, 0, 100) && !WealthRules.TalkReaches(80, 100, 106) && WealthRules.TalkReaches(80, 100, 107) && !WealthRules.TalkReaches(34, 0, 100) && WealthRules.TalkReaches(35, 0, 100)
              && !WealthRules.TalkReaches(-1, 0, 100), "wealth paid plans: talk reaches the player's name only once the city knows it (a known name), and not twice in a week");
        var low = new WealthWorld { Cash = 100000, Recog = 20 };
        var ls = new WealthState { Seed = 33 };
        SocialPerson envyLow = WealthOrdinary(low, ls, 30, SocialTrait.Envious);
        WealthDayFor(ls, low, envyLow, WealthKind.MoodRefusal, 0, WealthVerdict.Offended);
        PaidResult lowR = WealthDesk.PaidAnswer(ls, low, envyLow, WealthKind.MoodRefusal, 0);
        Check(lowR.Outcome == PaidOutcome.Offended && !lowR.Talked && low.Dents == 0, "wealth paid plans: an unknown player's name is not touched by an insulted person's talk");

        // Who is never offered the door.
        bool shown = true, none = true;
        for (int age = 0; age <= 90; age++)
        {
            var doors = new WealthWorld { Cash = 100000 };
            var ds = new WealthState { Seed = 8 };
            SocialPerson adult = doors.Add(40, SocialTrait.None, age);
            SocialPerson family = doors.Add(40, SocialTrait.None, age, SocialOrigin.Family);
            SocialPerson partner = doors.Add(40, SocialTrait.None, age, SocialOrigin.Neighbour, SocialStage.Partner);
            SocialPerson dating = doors.Add(40, SocialTrait.None, age, SocialOrigin.Neighbour, SocialStage.Dating);
            shown &= WealthDesk.PaidShown(doors, adult) == (age >= 21);
            foreach (SocialPerson p in new[] { family, partner, dating })
            {
                PaidResult r = WealthDesk.PaidAnswer(ds, doors, p, WealthKind.MoodRefusal, 2);
                none &= !WealthDesk.PaidShown(doors, p) && r.Outcome == PaidOutcome.NotOffered && doors.Paid == 0 && doors.AffectionGiven == 0f && !WealthDesk.Expects(ds, doors, p);
            }
        }
        Check(shown && none, "wealth paid plans: the door is never shown for family, for somebody the player is dating or whose partner they are, or for anybody under 21, at any age from 0 to 90");
        var off = new WealthWorld { IsOn = false, Cash = 100000 };
        SocialPerson offP = off.Add(40);
        Check(WealthDesk.PaidAnswer(new WealthState { Seed = 1 }, off, offP, WealthKind.MoodRefusal, 0).Outcome == PaidOutcome.Off && !WealthDesk.PaidShown(off, offP)
              && !WealthDesk.PaidBook(new WealthState { Seed = 1 }, off, offP, 50) && off.Ledger.Count == 0, "wealth paid plans: with the option off there is no door, no answer and no money");
        Check(WealthDesk.PaidAnswer(st, w, plain, WealthKind.Hush, 0).Outcome == PaidOutcome.NotOffered && WealthDesk.PaidAnswer(st, w, plain, WealthKind.PaidGuest, 0).Outcome == PaidOutcome.NotOffered,
            "wealth paid plans: only a rough day and a busy week open the door");

        // Somebody greedy who takes it twice in a month comes to expect it, for 45 days.
        var gw = new WealthWorld { Cash = 100000, Today = 200 };
        var gs = new WealthState { Seed = 12 };
        SocialPerson greedy = WealthTempered(gw, gs, false, true);
        SocialPerson mild = WealthOrdinary(gw, gs);
        bool first = WealthDesk.PaidBook(gs, gw, greedy, 50);
        Check(first && !WealthDesk.Expects(gs, gw, greedy) && gs.PersonOf(greedy.Index, false).PaidYes == 1, "wealth paid plans: the first time somebody takes money for their time they do not yet expect it");
        gw.Today = 215;
        WealthDesk.PaidBook(gs, gw, greedy, 50);
        PersonWealth gg = gs.PersonOf(greedy.Index, false);
        Check(WealthDesk.Expects(gs, gw, greedy) && gg.ExpectsUntil == 215 + 45 && gg.PaidYes == 2, "wealth paid plans: a greedy person who takes it twice within 30 days expects it for 45 days");
        gw.Today = 260;
        bool lastDay = WealthDesk.Expects(gs, gw, greedy);
        gw.Today = 261;
        Check(lastDay && !WealthDesk.Expects(gs, gw, greedy), "wealth paid plans: the expectation ends after 45 days and asking is free again");
        gw.Today = 300;
        WealthDesk.PaidBook(gs, gw, greedy, 50);
        gw.Today = 340;
        WealthDesk.PaidBook(gs, gw, greedy, 50);
        gw.Today = 400;
        WealthDesk.PaidBook(gs, gw, mild, 50);
        gw.Today = 410;
        WealthDesk.PaidBook(gs, gw, mild, 50);
        Check(gs.PersonOf(greedy.Index, false).ExpectsUntil == 215 + 45 && !WealthDesk.Expects(gs, gw, mild) && gs.PersonOf(mild.Index, false).ExpectsUntil == 0,
            "wealth paid plans: only a greedy person comes to expect pay, and two takes more than a month apart do not count");

        // FirstSlot with the new parameter at its default is exactly the old one; for a paid person it ignores their work hours, never their sleep or the outing's hours.
        var cast = new List<SocialPerson>();
        foreach (int from in new[] { 0, 6, 9, 12, 17, 22 })
        {
            foreach (int to in new[] { 3, 7, 14, 18, 23, 24 })
            {
                foreach (bool owl in new[] { false, true })
                {
                    cast.Add(new SocialPerson { FreeFrom = from, FreeTo = to, Traits = owl ? SocialTrait.NightOwl : SocialTrait.None });
                }
            }
        }
        Func<int, bool> weekend = d => d % 7 >= 5;
        Func<int, bool> allWeek = d => true;
        Func<int, bool> weekdays = d => false;
        bool golden = true, paidOk = true, paidNotLater = true;
        int checkedCount = 0;
        foreach (SocialPerson person in cast)
        {
            for (int kind = 0; kind <= (int)PlanKind.Business; kind++)
            {
                OutingDef def = SocialCatalogue.Outing((PlanKind)kind);
                foreach (float from in new[] { 0f, 540f, 1000f, 1439f, 1440f * 4 + 13 * 60f, 1440f * 6 + 5f })
                {
                    foreach (Func<int, bool> wk in new[] { weekend, allWeek })
                    {
                        float old = WealthOldFirstSlot(person, def, from, wk), now = SocialRules.FirstSlot(person, def, from, wk), explicitOff = SocialRules.FirstSlot(person, def, from, wk, false);
                        golden &= old == now && old == explicitOff;
                        float paid = SocialRules.FirstSlot(person, def, from, wk, true);
                        if (paid >= 0f)
                        {
                            int day = (int)Math.Floor(paid / 1440f), hour = (int)Math.Floor((paid - day * 1440f) / 60f);
                            paidOk &= paid >= from && !person.Asleep(hour) && (hour >= def.From && hour < def.To || (def.To > 24 && hour < def.To - 24));
                        }
                        paidNotLater &= old < 0f || (paid >= 0f && paid <= old);
                        checkedCount++;
                    }
                }
            }
        }
        Check(golden && checkedCount > 2000, "wealth paid plans: FirstSlot with the parameter at its default gives the old results over " + checkedCount + " people, outings, times and weekends");
        Check(paidOk && paidNotLater, "wealth paid plans: a paid person is met at an hour they would be at work, never asleep and never outside the outing's own hours, and never later than without pay");
        var busyOne = new SocialPerson { FreeFrom = 22, FreeTo = 23 };
        OutingDef coffee = SocialCatalogue.Outing(PlanKind.Coffee);
        Check(SocialRules.FirstSlot(busyOne, coffee, 0f, weekdays) < 0f && SocialRules.FirstSlot(busyOne, coffee, 0f, weekdays, true) >= 0f, "wealth paid plans: somebody with no free hour has one once they are paid");

        // The sources of the dialog: the money is booked after the plan, the refusals have their door, the game's own panel is used.
        string dialog = ModSource(@"Social\PersonDialog.cs"), wealthDialog = ModSource(@"Social\PersonDialog.Wealth.cs");
        int agree = dialog.IndexOf("private DialogEntry Agree(", StringComparison.Ordinal);
        string agreeBody = agree > 0 ? dialog.Substring(agree, 1200) : string.Empty;
        Check(agreeBody.IndexOf("SocialLife.MakePlan", StringComparison.Ordinal) > 0 && agreeBody.IndexOf("PaidBooked();", StringComparison.Ordinal) > agreeBody.IndexOf("SocialLife.MakePlan", StringComparison.Ordinal)
              && CountOfText(dialog + wealthDialog, "WealthTalk.PaidBook(") == 1 && dialog.Contains("PlansRefused(WealthKind.MoodRefusal") && dialog.Contains("PlansRefused(WealthKind.BusyRefusal")
              && dialog.Contains("WealthTalk.Expects(_p)") && dialog.Contains("out Venue venue, out float first, PaidFor") && dialog.Contains("NextOpenSlot(_p, kind, venue, first + 180f, PaidFor)")
              && wealthDialog.Contains("reallife_wealth_btn_worth") && wealthDialog.Contains("reallife_wealth_btn_another_time"),
            "wealth paid plans: the refusals offer Make it worth your while beside Another time, the hour is found for a paid person and the money is booked only after the plan is made");
        string life = ModSource(@"Social\SocialLife.cs");
        Check(life.Contains("public static float NextSlot(SocialPerson person, PlanKind kind, float from, bool ignoreWork = false)") && life.Contains("out float time, bool ignoreWork = false)")
              && life.Contains("in Venue venue, float from, bool ignoreWork = false)") && CountOfText(life, "ignoreWork)") >= 5, "wealth paid plans: the three callers of the slot search take the new parameter and pass it on");
    }

    // ---- paid company is company and nothing more

    private static void WealthCompanyChecks()
    {
        var g = new PersonWealth { Person = 3 };
        bool before = WealthRules.PaidCompany(g, 100) || WealthRules.PaidCompany(null, 100);
        WealthRules.PaidTook(g, false, 100);
        Check(!before && WealthRules.PaidCompany(g, 100) && WealthRules.PaidCompany(g, 100 + WealthCatalogue.PaidCompanyDays) && !WealthRules.PaidCompany(g, 101 + WealthCatalogue.PaidCompanyDays)
              && !WealthRules.PaidCompany(g, 99), "wealth paid plans: somebody who took money for their time is paid company for a week from that day, and nobody else is");
        Check(WealthCatalogue.PaidCompanyDays * 24 >= SocialRules.PlanLookHours * 2, "wealth paid plans: the week covers the furthest day a plan may be made for");
        string night = ModSource(@"Social\Love\LoveNight.cs"), links = ModSource(@"Wiring\Wiring.WealthLinks.cs");
        int offer = night.IndexOf("public static LoveOffer Offer(", StringComparison.Ordinal), asked = night.IndexOf("LoveLinks.PaidCompany(p.Index)", StringComparison.Ordinal);
        Check(offer > 0 && asked > offer && asked - offer < 400 && links.Contains("LoveLinks.PaidCompany = PaidCompany;") && links.Contains("LoveLinks.PaidCompany = null;"),
            "wealth paid plans: the love life asks Wealth before somebody offers to go on after an evening, so a paid evening ends at the door");
    }

    // ---- 5: money to keep a night quiet

    private static void WealthHushChecks()
    {
        WealthCompanyChecks();
        // What they ask: a share of the spare cash, held between a least and a most, in tens, and the three offers.
        Check(WealthRules.HushAsk(0, 1000) == 300 && WealthRules.HushAsk(100000, 1000) == 1500 && WealthRules.HushAsk(1000000000L, 1000) == 30000 && WealthRules.HushAsk(-50, 1000) == 300 && WealthRules.HushAsk(100000, 2000) == 1500 && WealthRules.HushAsk(0, 2000) == 600
              && WealthRules.HushAsk(123456, 1000) % 10 == 0, "wealth hush: they ask a 1.5 in 100 share of the spare cash, never under 300 or over 30,000 at the start's prices, in tens");
        bool grows = true;
        int lastAsk = 0;
        for (long spare = 0; spare <= 5000000; spare += 12345)
        {
            int ask = WealthRules.HushAsk(spare, 1000);
            grows &= ask >= lastAsk;
            lastAsk = ask;
        }
        Check(grows && WealthRules.HushOffer(300, 0) == 150 && WealthRules.HushOffer(300, 1) == 300 && WealthRules.HushOffer(300, 2) == 600 && WealthRules.HushOffer(0, 0) == 10 && WealthRules.HushOffer(25, 0) >= 10,
            "wealth hush: a rich player is asked more, and half, all and double of the ask are three offers");

        // Only an awkward or a regretted night while taken makes a knower, and only where nights are on.
        string night = ModSource(@"Social\Love\LoveNight.cs");
        int at = night.IndexOf("LoveLinks.NightKnown?.Invoke(hook)", StringComparison.Ordinal);
        string guardLine = at > 0 ? night.Substring(Math.Max(0, at - 200), 200) : string.Empty;
        Check(at > 0 && guardLine.Contains("hook.Taken && (outcome == NightOutcome.Awkward || outcome == NightOutcome.Regret)") && night.IndexOf("f.RememberHook(hook);", StringComparison.Ordinal) < at,
            "wealth hush: only an awkward or a regretted night while the player is taken tells Wealth of a knower (a warm, wanting, got-around or free night does not)");
        Check(ModSource(@"Social\Love\LoveState.cs").Contains("public static Action<LoveHook> NightKnown;") && ModSource(@"Wiring\Wiring.WealthLinks.cs").Contains("LoveLinks.NightKnown = NightKnown;")
              && !ModSource(@"Wiring\Wiring.LoveBridges.cs").Contains("NightKnown"), "wealth hush: Love's door is a bridge Wiring.WealthLinks sets, and Love's own wiring is untouched");
        var w = new WealthWorld { Cash = 100000, Today = 300 };
        var st = new WealthState { Seed = 77 };
        SocialPerson p = WealthOrdinary(w, st, 40);
        Check(WealthDesk.Knows(st, w, p.Index, 290) && st.KnowerOf(p.Index) != null && st.KnowerOf(p.Index).State == KnowerState.Silent && st.KnowerOf(p.Index).Since == 290 && WealthDesk.HushShown(st, w, p),
            "wealth hush: a night somebody knows of is kept as a secret that can be paid for");
        w.NightsAreOn = false;
        SocialPerson other = w.Add(40);
        Check(!WealthDesk.Knows(st, w, other.Index, 300) && st.KnowerOf(other.Index) == null && !WealthDesk.HushShown(st, w, p), "wealth hush: with nights off, or in a session, nobody knows of a night and the door is not shown");
        w.NightsAreOn = true;
        w.IsOn = false;
        Check(!WealthDesk.Knows(st, w, other.Index, 300) && !WealthDesk.HushShown(st, w, p), "wealth hush: with the option off there is no knower and no door");
        w.IsOn = true;

        // The offer: only when they take it is money taken, once, at the offer's price.
        bool takes = true, taken = true, quietFor = true;
        for (int step = 0; step < 3; step++)
        {
            var world = new WealthWorld { Cash = 1000000, Today = 400 };
            var state = new WealthState { Seed = 50 + step };
            SocialPerson k = WealthOrdinary(world, state, 40);
            WealthDesk.Knows(state, world, k.Index, 390);
            int price = WealthDesk.HushPrice(world, step);
            int day = HushDayFor(state, world, k, step, WealthVerdict.Takes);
            HushResult r = WealthDesk.Hush(state, world, k, step);
            WealthKnower rec = state.KnowerOf(k.Index);
            takes &= day > 0 && r.Outcome == HushOutcome.Takes && r.Price == price;
            taken &= world.Ledger.Count == 1 && world.Ledger[0] == WealthDesk.HushKey + ":" + price && world.Paid == price;
            quietFor &= rec.State == KnowerState.Hushed && rec.HushUntil == day + 120 && rec.Paid == 1 && rec.LastPrice == price && !WealthDesk.HushShown(state, world, k);
        }
        Check(takes && taken, "wealth hush: a knower who takes the offer is paid once, at the offer's price, through the one money door");
        Check(quietFor, "wealth hush: a paid knower is hushed for 120 days and the door is closed for them");

        // A no costs nothing and is not asked again for a week; an insult costs warmth and may bring it out; an envious person insulted tells.
        var dw = new WealthWorld { Cash = 1000000, Today = 400 };
        var ds = new WealthState { Seed = 61 };
        SocialPerson decliner = WealthOrdinary(dw, ds, 40);
        WealthDesk.Knows(ds, dw, decliner.Index, 390);
        int declineDay = HushDayFor(ds, dw, decliner, 0, WealthVerdict.Declines);
        HushResult dr = WealthDesk.Hush(ds, dw, decliner, 0);
        bool wait = !WealthDesk.HushShown(ds, dw, decliner);
        dw.Today = declineDay + 6;
        bool still = !WealthDesk.HushShown(ds, dw, decliner);
        dw.Today = declineDay + 7;
        Check(declineDay > 0 && dr.Outcome == HushOutcome.Declines && dw.Ledger.Count == 0 && dw.AffectionGiven == 0f && wait && still && WealthDesk.HushShown(ds, dw, decliner) && ds.KnowerOf(decliner.Index).State == KnowerState.Silent,
            "wealth hush: a no costs nothing, changes nothing and may be tried again after seven days");
        var ow = new WealthWorld { Cash = 1000000, Today = 400 };
        var os = new WealthState { Seed = 62 };
        SocialPerson insulted = WealthOrdinary(ow, os, 40);
        WealthDesk.Knows(os, ow, insulted.Index, 390);
        int offDay = HushDayFor(os, ow, insulted, 0, WealthVerdict.Offended);
        HushResult or = WealthDesk.Hush(os, ow, insulted, 0);
        Check(offDay > 0 && or.Outcome == HushOutcome.Offended && ow.Ledger.Count == 0 && Math.Abs(ow.AffectionGiven + 10f) < 0.001f && Math.Abs(ow.TrustGiven + 6f) < 0.001f && insulted.Remembers(MemoryCode.Rude)
              && or.Talked == (os.KnowerOf(insulted.Index).State == KnowerState.Talked) && (!or.Talked || ow.Told.Contains(insulted.Index + ":390")),
            "wealth hush: an insult costs ten points of affection and six of trust and puts the secret at risk");
        var ew = new WealthWorld { Cash = 1000000, Today = 400 };
        var es = new WealthState { Seed = 63 };
        SocialPerson envy = WealthOrdinary(ew, es, 40, SocialTrait.Envious);
        WealthDesk.Knows(es, ew, envy.Index, 390);
        int exDay = HushDayFor(es, ew, envy, 0, WealthVerdict.Exposes);
        HushResult er = WealthDesk.Hush(es, ew, envy, 0);
        Check(exDay > 0 && er.Outcome == HushOutcome.Exposes && er.Talked && es.KnowerOf(envy.Index).State == KnowerState.Talked && ew.Told.Count == 1 && ew.Told[0] == envy.Index + ":390" && ew.Ledger.Count == 0
              && ew.Texts.Count == 1, "wealth hush: an envious person who is insulted tells at once, and says so in their own text");
        var sw = new WealthWorld { Cash = 100, Today = 400 };
        var ss = new WealthState { Seed = 64 };
        SocialPerson broke = WealthOrdinary(sw, ss, 40);
        WealthDesk.Knows(ss, sw, broke.Index, 390);
        HushResult sr = WealthDesk.Hush(ss, sw, broke, 2);
        Check(sr.Outcome == HushOutcome.Short && sw.Ledger.Count == 0 && ss.KnowerOf(broke.Index).State == KnowerState.Silent && ss.KnowerOf(broke.Index).AskedDay == 0,
            "wealth hush: an offer the spare cash cannot cover takes nothing and does not count as a no");

        // Who the door is never shown for.
        bool never = true;
        for (int age = 0; age <= 90; age++)
        {
            var world = new WealthWorld { Cash = 1000000 };
            var state = new WealthState { Seed = 3 };
            foreach (SocialPerson who in new[] { world.Add(40, SocialTrait.None, age), world.Add(40, SocialTrait.None, age, SocialOrigin.Family),
                                                 world.Add(40, SocialTrait.None, age, SocialOrigin.Neighbour, SocialStage.Partner), world.Add(40, SocialTrait.None, age, SocialOrigin.Neighbour, SocialStage.Dating) })
            {
                WealthDesk.Knows(state, world, who.Index, 90);
                bool ok = who.Origin != SocialOrigin.Family && !who.Together && age >= 21;
                never &= WealthDesk.HushShown(state, world, who) == ok;
            }
        }
        Check(never, "wealth hush: Keep it quiet is never shown for family, for somebody the player is with, or for anybody under 21");

        // A hushed knower never tells; an unpaid one tells of their own accord about 18 in 100 over 40 days, 33 in 100 if envious or greedy.
        int plain = 0, touchy = 0;
        for (int seed = 1; seed <= 10000; seed++)
        {
            bool a = false, b = false;
            for (int day = 1; day <= WealthCatalogue.KnowerDays && !(a && b); day++)
            {
                a |= WealthRules.KnowerTalks(seed, 7, day, false);
                b |= WealthRules.KnowerTalks(seed, 7, day, true);
            }
            plain += a ? 1 : 0;
            touchy += b ? 1 : 0;
        }
        Check(plain > 1500 && plain < 2100 && touchy > 2900 && touchy < 3700 && WealthRules.KnowerChance(false) == 5 && WealthRules.KnowerChance(true) == 10,
            "wealth hush: an unpaid knower tells of their own accord about 18 in 100 over 40 days (" + plain + " of 10,000) and about 33 in 100 if envious or greedy (" + touchy + ")");
        var hw = new WealthWorld { Cash = 1000000, Today = 1000 };
        var hs = new WealthState { Seed = 88 };
        for (int i = 0; i < WealthCatalogue.KnowersMost; i++)
        {
            SocialPerson k = hw.Add(40, i % 2 == 0 ? SocialTrait.Envious : SocialTrait.None);
            WealthDesk.Knows(hs, hw, k.Index, 1000);
            WealthKnower rec = hs.KnowerOf(k.Index);
            rec.State = KnowerState.Hushed;
            rec.Paid = 1;
            rec.HushUntil = 1000 + 120;
        }
        for (int day = 1001; day <= 1200; day++)
        {
            hw.Today = day;
            WealthDesk.Days(hs, hw);
        }
        Check(hw.Told.Count == 0 && hs.Knowers.All(r => r.State == KnowerState.Done), "wealth hush: a hushed knower never tells, and when the quiet has run out the secret is let go");
        var uw = new WealthWorld { Cash = 1000000, Today = 2000 };
        var us = new WealthState { Seed = 89 };
        for (int i = 0; i < 20; i++)
        {
            SocialPerson k = uw.Add(40, i % 2 == 0 ? SocialTrait.Envious : SocialTrait.None);
            WealthDesk.Knows(us, uw, k.Index, 2000);
        }
        for (int day = 2001; day <= 2100; day++)
        {
            uw.Today = day;
            WealthDesk.Days(us, uw);
        }
        int told = us.Knowers.Count(r => r.State == KnowerState.Talked);
        Check(told >= 1 && told < 16 && uw.Told.Count == told && us.Knowers.All(r => r.State == KnowerState.Talked || r.State == KnowerState.Done) && uw.Texts.Count == told && uw.Told.Distinct().Count() == told,
            "wealth hush: over a hundred days some unpaid knowers tell, each once, with their own text, and the rest are let go after 40 days (" + told + " of 20)");
        var jump = new WealthWorld { Cash = 1000, Today = 3000 };
        var js = new WealthState { Seed = 90, LastDay = 10 };
        WealthDesk.Days(js, jump);
        Check(js.LastDay == 3000, "wealth hush: a clock that jumped is made up for by at most five days, and the pass is marked done");
        var offDays = new WealthWorld { IsOn = false, Today = 3000 };
        var offState = new WealthState { Seed = 90, LastDay = 10 };
        WealthDesk.Days(offState, offDays);
        Check(offState.LastDay == 10, "wealth hush: with the option off the day's pass does nothing");

        // Coming back for more: a greedy knower who was paid asks again 25 to 55 days later for one and a half times the last sum, up to the third payment.
        var gw = new WealthWorld { Cash = 10000000, Today = 500 };
        var gs = new WealthState { Seed = 120 };
        SocialPerson greedy = WealthTempered(gw, gs, false, true, 40);
        WealthDesk.Knows(gs, gw, greedy.Index, 490);
        int payDay = HushDayFor(gs, gw, greedy, 2, WealthVerdict.Takes);
        HushResult paid = WealthDesk.Hush(gs, gw, greedy, 2);
        WealthKnower rec2 = gs.KnowerOf(greedy.Index);
        bool within = rec2.NextDemand >= payDay + 25 && rec2.NextDemand <= payDay + 55 && paid.Greedy;
        gw.Today = rec2.NextDemand - 1;
        bool early = !WealthDesk.Demands(gs, gw);
        gw.Today = rec2.NextDemand;
        gw.TextsGo = false;
        bool held = !WealthDesk.Demands(gs, gw) && gw.OfferPerson < 0 && rec2.Demand == 0 && rec2.NextDemand > 0;
        gw.TextsGo = true;
        bool sent = WealthDesk.Demands(gs, gw);
        int asked = WealthRules.DemandPrice(paid.Price);
        Check(payDay > 0 && within && early && held && sent && gw.OfferPerson == greedy.Index && gw.OfferKind == WealthDesk.AskKind && gw.OfferAmount == asked && rec2.Demand == asked && gw.Texts.Count == 1
              && asked == paid.Price * 3 / 2 / 10 * 10 && gs.LastAsk == gw.Today, "wealth hush: a greedy knower who was paid asks again 25 to 55 days on for one and a half times the last sum, with an ask that waits for a call");
        long moneyBefore = gw.Paid;
        DemandOutcome second = WealthDesk.DemandPay(gs, gw, greedy, out int secondPrice);
        Check(second == DemandOutcome.Paid && secondPrice == asked && gw.Paid - moneyBefore == asked && rec2.Paid == 2 && rec2.State == KnowerState.Hushed && rec2.Demand == 0 && rec2.NextDemand >= gw.Today + 25 && gw.OfferPerson < 0
              && rec2.HushUntil == gw.Today + 120, "wealth hush: paying the demand keeps them quiet another 120 days, books it once and the sum grows");
        gw.Today = rec2.NextDemand + 20;
        bool gap = WealthDesk.Demands(gs, gw);
        long beforeThird = gw.Paid;
        DemandOutcome third = WealthDesk.DemandPay(gs, gw, greedy, out int thirdPrice);
        Check(gap && third == DemandOutcome.Last && thirdPrice == WealthRules.DemandPrice(asked) && rec2.Paid == 3 && rec2.State == KnowerState.Done && gw.Paid - beforeThird == thirdPrice && rec2.NextDemand == 0,
            "wealth hush: the third payment in all is the last time, and they are done");
        gw.Today += 90;
        Check(!WealthDesk.Demands(gs, gw) && WealthDesk.DemandOf(gs, greedy) == 0, "wealth hush: nobody asks after the last time");
        var lw = new WealthWorld { Cash = 1000000, Today = 600 };
        var ls = new WealthState { Seed = 130 };
        SocialPerson lean = WealthTempered(lw, ls, false, true, 40);
        WealthDesk.Knows(ls, lw, lean.Index, 590);
        WealthKnower lk = ls.KnowerOf(lean.Index);
        lk.State = KnowerState.Hushed;
        lk.Paid = 1;
        lk.LastPrice = 400;
        lk.HushUntil = 700;
        lk.NextDemand = 600;
        lw.PlanOn = true;
        Check(!WealthDesk.Demands(ls, lw) && lw.Texts.Count == 0, "wealth hush: no demand while the player has a plan, which would take the one place for an ask");
        lw.PlanOn = false;
        ls.LastAsk = 595;
        Check(!WealthDesk.Demands(ls, lw), "wealth hush: a hint and a demand share the one ask in a fortnight");
        ls.LastAsk = 0;
        WealthDesk.Demands(ls, lw);
        lw.Cash = 100;
        DemandOutcome shortPay = WealthDesk.DemandPay(ls, lw, lean, out int shortPrice);
        Check(shortPay == DemandOutcome.Short && lw.Ledger.Count == 0 && lw.OfferPerson == lean.Index && lk.Demand == shortPrice && shortPrice > 0, "wealth hush: a demand the wallet cannot cover takes nothing and the ask stands");

        // A no: six in ten tell at once, the rest let it go a little less fond; an ask nobody answered lapses.
        int talked = 0, letGo = 0;
        for (int seed = 1; seed <= 1000; seed++)
        {
            var nw = new WealthWorld { Cash = 1000000, Today = 700 + seed % 50 };
            var ns = new WealthState { Seed = seed };
            SocialPerson n = nw.Add(40);
            WealthDesk.Knows(ns, nw, n.Index, 650);
            WealthKnower nk = ns.KnowerOf(n.Index);
            nk.State = KnowerState.Hushed;
            nk.Paid = 1;
            nk.LastPrice = 300;
            nk.Demand = 450;
            nk.HushUntil = 800;
            DemandOutcome result = WealthDesk.DemandNo(ns, nw, n, false);
            talked += result == DemandOutcome.Talked ? 1 : 0;
            letGo += result == DemandOutcome.LetGo && nk.State == KnowerState.Done && Math.Abs(nw.AffectionGiven + 5f) < 0.001f ? 1 : 0;
        }
        Check(talked > 540 && talked < 660 && talked + letGo == 1000, "wealth hush: a refused demand is told at once by about six in ten, and the rest are let go, five points of affection less fond (" + talked + " of 1,000)");
        var xw = new WealthWorld { Cash = 1000000, Today = 800 };
        var xs = new WealthState { Seed = 140 };
        SocialPerson x = xw.Add(40);
        WealthDesk.Knows(xs, xw, x.Index, 780);
        WealthKnower xk = xs.KnowerOf(x.Index);
        xk.State = KnowerState.Hushed;
        xk.Paid = 1;
        xk.LastPrice = 300;
        xk.Demand = 450;
        xk.DemandDay = 800;
        xk.HushUntil = 900;
        xw.SetOffer(x, WealthDesk.AskKind, 450, 2880);
        xw.Today = 803;
        WealthDesk.Days(xs, xw);
        bool stands = xk.Demand == 450;   // (the ask is still theirs, so it has not lapsed)
        xw.ClearOffer();
        xw.Today = 804;
        WealthDesk.Days(xs, xw);
        Check(stands && xk.Demand == 0 && (xk.State == KnowerState.Talked || xk.State == KnowerState.Done) && xw.AffectionGiven == 0f, "wealth hush: an ask nobody answered lapses once it has left its place, costing no affection");

        // The records: one for a person, a later night begins it afresh, and no more than a save can hold.
        var rw = new WealthWorld { Cash = 1000, Today = 900 };
        var rs = new WealthState { Seed = 1 };
        SocialPerson r1 = rw.Add(40);
        WealthDesk.Knows(rs, rw, r1.Index, 880);
        WealthKnower k1 = rs.KnowerOf(r1.Index);
        k1.State = KnowerState.Hushed;
        k1.Paid = 2;
        WealthDesk.Knows(rs, rw, r1.Index, 895);
        Check(rs.Knowers.Count == 1 && k1.State == KnowerState.Silent && k1.Paid == 0 && k1.Since == 895, "wealth hush: a person has one record, and a later night begins it afresh");
        for (int i = 0; i < 60; i++)
        {
            WealthDesk.Knows(rs, rw, rw.Add(40).Index, 890);
        }
        Check(rs.Knowers.Count <= WealthCatalogue.KnowersMost, "wealth hush: no more knowers are kept than the save holds");

        // The save: knowers, rivals, the new fields of a person, round trip; an old line (stage one's) reads the same; figures are bounded.
        var save = new WealthState { Seed = 5, LastDay = 9, LastAsk = 8, LastTalk = 7 };
        PersonWealth sp = save.PersonOf(4, true);
        sp.Gifts = 2;
        sp.PaidYes = 3;
        sp.PaidDay = 150;
        sp.ExpectsUntil = 195;
        save.Knowers.Add(new WealthKnower { Person = 4, Since = 100, State = KnowerState.Hushed, Paid = 2, LastPaid = 140, LastPrice = 450, NextDemand = 170, AskedDay = 120, HushUntil = 260, Demand = 675, DemandDay = 165 });
        save.Knowers.Add(new WealthKnower { Person = 9, Since = 90, State = KnowerState.Done });
        save.Rivals.Add(new WealthRival { Tycoon = 1, NextLook = 400, TalkDay = 380, Paid = 40000 });
        string line = WealthStore.Write(save);
        WealthState back = WealthStore.Read(line, out _);
        WealthKnower bk = back.KnowerOf(4);
        WealthRival br = back.RivalOf(1, false);
        PersonWealth bp = back.PersonOf(4, false);
        Check(WealthStore.Write(back) == line && back.LastTalk == 7 && bk != null && bk.State == KnowerState.Hushed && bk.Paid == 2 && bk.LastPrice == 450 && bk.NextDemand == 170 && bk.AskedDay == 120 && bk.HushUntil == 260
              && bk.Demand == 675 && bk.DemandDay == 165 && back.Knowers.Count == 2 && br != null && br.NextLook == 400 && br.TalkDay == 380 && br.Paid == 40000 && bp.PaidYes == 3 && bp.PaidDay == 150 && bp.ExpectsUntil == 195,
            "wealth save: knowers, rivals and a person's paid days round trip to the same line");
        WealthState old = WealthStore.Read("v=1^h:5|9|8^p:4|1|2|3|4|5|1|0|0|0|0", out _);
        PersonWealth op = old.PersonOf(4, false);
        Check(old != null && old.LastTalk == 0 && old.Knowers.Count == 0 && old.Rivals.Count == 0 && op != null && op.PaidYes == 0 && op.ExpectsUntil == 0 && op.Gifts == 4,
            "wealth save: a line from the first stage loads unchanged, with nothing of the second stage in it");
        WealthState wild = WealthStore.Read("v=1^h:5^k:4|-3|9|9|-1|-5|-2|-1|-1|-9|-4;4|1|1;-3|1|1;5000|1|1;7|1^r:7|1|1|1;2|-5|-5|-5;2|1|1|1", out _);
        WealthKnower wk = wild.KnowerOf(4);
        WealthRival wr = wild.RivalOf(2, false);
        Check(wk != null && wk.Since == 0 && wk.State == KnowerState.Done && wk.Paid == 3 && wk.LastPaid == 0 && wk.LastPrice == 0 && wk.Demand == 0 && wild.Knowers.Count == 1 && wild.RivalOf(7, false) == null && wr != null
              && wr.NextLook == 0 && wr.TalkDay == 0 && wr.Paid == 0 && wild.Rivals.Count == 1 && wild.KnowerOf(7) == null,
            "wealth save: every figure of a knower and a rival is put inside its bounds, a person outside the cast is dropped and each is read once");
        var many = new StringBuilder();
        many.Append("v=1^h:5^k:");
        for (int i = 0; i < 80; i++)
        {
            many.Append(i > 0 ? ";" : string.Empty).Append(i).Append("|1|1");
        }
        Check(WealthStore.Read(many.ToString(), out _).Knowers.Count == WealthCatalogue.KnowersMost, "wealth save: no more knowers are read than the save holds");
    }

    // ---- 5b: the rival tycoons

    private static void WealthRivalChecks()
    {
        // Nobody is forward (or the rivals rest in a session): nothing is paid and nothing is kept.
        var rest = new WealthWorld { Today = 100 };
        var rs = new WealthState { Seed = 3 };
        for (int d = 100; d < 400; d++)
        {
            rest.Today = d;
            WealthDesk.Days(rs, rest);
        }
        Check(rs.Rivals.Count == 0 && rest.RivalWorths.All(x => x == -1), "wealth rivals: while no tycoon is forward, or the rivals rest in a session, nothing is paid and nothing is kept");

        // The look: once every 45 to 59 days, a tenth of the looks pay, a thousandth of the worth held between a least and a most, only what really left them.
        var w = new WealthWorld { Today = 100, RivalWorths = new long[] { 40000000L, 60000000L, 90000000L } };
        var st = new WealthState { Seed = 17 };
        var gaps = new List<int>();
        int lastLook = 0, paidTimes = 0;
        bool amountsOk = true;
        for (int d = 100; d < 100 + 365 * 12; d++)
        {
            w.Today = d;
            long before = w.RivalWorths[0];
            WealthDesk.Days(st, w);
            WealthRival r = st.RivalOf(0, false);
            if (w.RivalWorths[0] < before)
            {
                paidTimes++;
                amountsOk &= before - w.RivalWorths[0] == WealthRules.RivalAmount(before, 1000);
            }
            if (r != null && r.NextLook != lastLook && lastLook > 0)
            {
                gaps.Add(r.NextLook - d);
            }
            lastLook = r != null ? r.NextLook : 0;
        }
        Check(gaps.Count > 20 && gaps.All(g => g >= WealthCatalogue.RivalLookDays && g < WealthCatalogue.RivalLookDays + WealthCatalogue.RivalLookSpread),
            "wealth rivals: a tycoon looks again 45 to 59 days after the last look (" + gaps.Count + " looks)");
        Check(amountsOk && paidTimes >= 1, "wealth rivals: a tycoon who pays for a secret pays exactly a thousandth of their worth, held to the range (" + paidTimes + " payments in twelve years)");
        Check(WealthRules.RivalAmount(40000000, 1000) == 40000 && WealthRules.RivalAmount(1000000, 1000) == 10000 && WealthRules.RivalAmount(900000000, 1000) == 400000 && WealthRules.RivalAmount(40000000, 2000) == 40000
              && WealthRules.RivalAmount(1000000, 2000) == 20000 && WealthRules.RivalAmount(-5, 1000) == 10000, "wealth rivals: a tycoon pays a thousandth of their worth, never under 10,000 or over 400,000 at the start's prices");
        int pays = 0;
        for (int day = 1; day <= 10000; day++)
        {
            pays += WealthRules.RivalPays(9, 1, day) ? 1 : 0;
        }
        Check(pays > 850 && pays < 1150, "wealth rivals: one look in ten pays for a secret (" + pays + " of 10,000)");
        bool nextOk = true;
        for (int day = 1; day <= 500; day++)
        {
            int next = WealthRules.RivalNext(4, day % 3, day);
            nextOk &= next >= day + 45 && next < day + 60;
        }
        Check(nextOk, "wealth rivals: the next look is always 45 to 59 days on");

        // Only what really left the tycoon is claimed: a tycoon at their floor pays nothing and nothing is kept of it.
        var floor = new WealthWorld { Today = 100, RivalWorths = new long[] { 40000000L, -1, -1 } };
        floor.RivalFloor = 40000000L;
        var fs = new WealthState { Seed = 17 };
        for (int d = 100; d < 100 + 365 * 6; d++)
        {
            floor.Today = d;
            WealthDesk.Days(fs, floor);
        }
        WealthRival fr = fs.RivalOf(0, false);
        Check(floor.RivalWorths[0] == 40000000L && fr != null && fr.Paid == 0 && fr.TalkDay == 0, "wealth rivals: a tycoon pays only what really leaves them, and a tycoon at their floor pays nothing and has nothing to come out");

        // Whether it holds is the table the player meets, for the usual person: about four in ten do not.
        int fails = 0;
        for (int day = 1; day <= 8000; day++)
        {
            fails += WealthRules.RivalAnswer(21, day % 3, day) != WealthVerdict.Takes ? 1 : 0;
        }
        int expected = 1000 - WealthRules.Takes(WealthKind.Hush, 1, default(WealthTemper), SocialTrait.None, SocialTrait.None, 0);
        Check(Math.Abs(fails * 1000 / 8000 - expected) < 40 && expected == 400, "wealth rivals: a rival's secret fails as often as the table says it does for the usual person (" + fails + " of 8,000, expected 4 in 10)");

        // A secret that does not hold comes out 10 to 30 days on, and the paper prints it the morning after, once.
        var pw = new WealthWorld();
        var ps = new WealthState();
        int brokenDay = -1, tycoon = -1, paidDay = -1;
        for (int seed = 1; seed < 400 && brokenDay < 0; seed++)
        {
            pw = new WealthWorld { Today = 100, RivalWorths = new long[] { 40000000L, 60000000L, 90000000L } };
            ps = new WealthState { Seed = seed };
            for (int d = 100; d < 1500 && brokenDay < 0; d++)
            {
                pw.Today = d;
                WealthDesk.Days(ps, pw);
                for (int t = 0; t < 3 && brokenDay < 0; t++)
                {
                    WealthRival r = ps.RivalOf(t, false);
                    if (r != null && r.TalkDay > 0)
                    {
                        brokenDay = r.TalkDay;
                        tycoon = t;
                        paidDay = d;
                    }
                }
            }
        }
        var piece = new List<WealthStory>();
        WealthDesk.Stories(ps, brokenDay - 1, piece);
        bool before0 = piece.Count == 0;
        WealthDesk.Stories(ps, brokenDay, piece);
        bool sameDay = piece.Count == 0;
        WealthDesk.Stories(ps, brokenDay + 1, piece);
        bool printed = piece.Count == 1 && piece[0].Tycoon == tycoon && piece[0].Paid > 0 && WealthKeys.PaperRival.Contains(piece[0].Key);
        WealthDesk.Stories(ps, brokenDay + 2, piece);
        Check(brokenDay > 0 && brokenDay >= paidDay + 10 && brokenDay <= paidDay + 30, "wealth rivals: a secret that does not hold comes out 10 to 30 days after it was paid for");
        Check(brokenDay > 0 && before0 && sameDay && printed && piece.Count == 0, "wealth rivals: the City Ledger prints a secret that did not hold the morning after it comes out, once");
        var heldState = new WealthState { Seed = 2 };
        WealthRival held = heldState.RivalOf(0, true);
        held.Paid = 40000;
        var none = new List<WealthStory>();
        WealthDesk.Stories(heldState, 200, none);
        Check(none.Count == 0, "wealth rivals: nothing is printed of a secret that held");
        Check(WealthRunLine(31) == WealthRunLine(31) && WealthRunLine(31) != WealthRunLine(32), "wealth rivals: the same seed gives the same secrets and the same days, another seed others");

        // Wiring and the paper.
        string links = ModSource(@"Wiring\Wiring.WealthLinks.cs"), giving = ModSource(@"Wiring\Wiring.GivingLinks.cs");
        Check(links.Contains("WealthBridges.RivalWorth = GivingLinks.RivalWorth") && links.Contains("WealthBridges.RivalPay = GivingLinks.RivalPay") && giving.Contains("internal static long RivalPay(")
              && giving.Contains("RivalDirector.Instance != null && !GoingPublic.InSession") && links.Contains("_paperBefore = News.Extra") && links.Contains("News.Extra = _paperBefore"),
            "wealth rivals: a tycoon's worth and payment are Giving's own, read through the bridge (none in a session), and the paper's piece goes on the chain and comes off it");
        Check(links.Contains("LoveLife.Gossiped(person, nightDay)") && ModSource(@"Social\Love\LoveLife.cs").Contains("public static void Gossiped(int person, int nightDay)") && ModSource(@"Social\Love\LoveLife.cs").Contains("Scandal(false,"),
            "wealth hush: a told night is the love life's own: the chance the partner hears goes up, a friend texts and a scandal may follow");
    }

    // Five years of the rival tycoons' days from one seed, written as the save line and the worths they ended on.
    private static string WealthRunLine(int seed)
    {
        var rw = new WealthWorld { Today = 100, RivalWorths = new long[] { 40000000L, 60000000L, 90000000L } };
        var state = new WealthState { Seed = seed };
        for (int d = 100; d < 100 + 365 * 5; d++)
        {
            rw.Today = d;
            WealthDesk.Days(state, rw);
        }
        return WealthStore.Write(state) + "|" + string.Join(",", rw.RivalWorths);
    }
}
