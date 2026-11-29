using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// A player (avioreyt, three posts, 29 Nov 2026): matching rivals' offers "does not work like at all", executives and managers do nothing about them, and a seven day
// vacation loses a lot of staff. The game's own offer (EmployeeInstance.PoachByRival) gives three days and then sends the person to the rival (RunDaily, at midnight, before
// the mod's hour of that midnight), and nobody the mod appoints ever looked at one: the manager and the people chief answered only the company's own, and the switch matched
// only within a limit that is 0 until the player finds it in the options. Core/RivalAnswerRules decides who answers and why an offer went unanswered; this is a model of
// the game's clock (a skipped week is every hour of every day in one go, the day's expiry first and the mod's hour after it) over 50 staff, the three cases the
// report asked for, a save loaded with offers open, the rate offers come at, and the sources.
internal static partial class Program
{
    private const int AnswerStaff = 50, AnswerFirstDay = 100, AnswerDays = 7, AnswerDeadline = 3;

    private static void RivalAnswerSeason50()
    {
        RivalAnswerDecisions();
        RivalAnswerSeasons();
        RivalAnswerLoad();
        RivalAnswerRate();
        RivalAnswerSources();
    }

    // ---------------------------------------------------------------- the rule itself

    private static void RivalAnswerDecisions()
    {
        Check(RivalAnswerRules.OfferLimit(0, 50) == 20 && RivalAnswerRules.OfferLimit(8, 50) == 8 && RivalAnswerRules.OfferLimit(90, 50) == 50 && RivalAnswerRules.OfferLimit(-4, 10) == 10,
            "rival answers: the switch on with the option at 0 uses 20 per cent, never nothing, and a limit set is kept and held to its ends");
        var d = new RivalAnswerRules.Desk { Paid = 1000, Asked = 1120, AutoOn = true, AutoWithin = true };
        Check(RivalAnswerRules.Decide(d) == RivalAnswerRules.By.Auto, "rival answers: an offer within the switch's limit is matched by the switch");
        d.AutoWithin = false;
        Check(RivalAnswerRules.Decide(d) == RivalAnswerRules.By.Nobody && RivalAnswerRules.WhyNot(d) == RivalAnswerRules.Why.OverLimit, "rival answers: over the switch's limit, with nobody else: lost as over the limit");
        d.AutoOn = false;
        Check(RivalAnswerRules.WhyNot(d) == RivalAnswerRules.Why.MatchOff, "rival answers: the switch off and nobody named: lost as matching off");
        d.ManagerPost = true;
        d.ManagerCeiling = 1200;
        d.ManagerFree = true;
        Check(RivalAnswerRules.Decide(d) == RivalAnswerRules.By.Manager, "rival answers: the manager on duty matches what is inside their ceiling");
        d.ManagerFree = false;
        Check(RivalAnswerRules.Decide(d) == RivalAnswerRules.By.Nobody && RivalAnswerRules.WhyNot(d) == RivalAnswerRules.Why.NobodyFree, "rival answers: a manager off sick leaves it, said as nobody free");
        d.Asked = 1300;
        Check(RivalAnswerRules.WhyNot(d) == RivalAnswerRules.Why.OverLimit, "rival answers: over the manager's ceiling is over the limit even with the manager away");
        d.Asked = 1120;
        d.ManagerPost = false;
        d.ChiefPost = true;
        d.ChiefCeiling = 1150;
        Check(RivalAnswerRules.Decide(d) == RivalAnswerRules.By.Nobody && RivalAnswerRules.WhyNot(d) == RivalAnswerRules.Why.NobodyFree, "rival answers: the chief waits the policy's days, and an offer lost meanwhile is said as nobody free");
        d.ChiefDue = true;
        Check(RivalAnswerRules.Decide(d) == RivalAnswerRules.By.Chief, "rival answers: the chief matches once the policy's days have passed");

        // Units: StaffFile.Paid is PaidWage.Cents(base, level, 0) + Raise and Going is at today's prices too (CompanyGame.ReadStaff), so Paid and Asked from Units are one unit.
        foreach (int level in new[] { 1000, 1250 })
        {
            int wasBase = 2000, askBase = 2240, raise = 150;   // a 12 per cent offer over a 20.00 wage, 1.50 of agreed raise on top
            RivalAnswerRules.Units(wasBase, askBase, level, raise, out int paid, out int asked);
            double scaledShare = (double)PaidWage.Cents(wasBase, level, 0) / paid;
            double ratio = (double)asked / paid - 1.0, expect = 0.12 * scaledShare;
            Check(paid == PaidWage.Cents(wasBase, level, 0) + raise && asked == PaidWage.Cents(askBase, level, 0) + raise && Math.Abs(ratio - expect) < 0.002,
                "rival answers: at price level " + level + " Paid and Asked are one unit, and Asked/Paid - 1 is " + ratio.ToString("0.0000") + ", the offer's 12 per cent less the raise's share (" + expect.ToString("0.0000") + ")");
        }
        var tally = new RivalLossTally();
        Check(!tally.Take(10, 5, out _, out _, out _, out _) && tally.Write().Length == 0, "rival answers: nothing lost, nothing to say");
        tally.Add(10, RivalAnswerRules.Why.OverLimit, "Ana Lopez");
        tally.Add(10, RivalAnswerRules.Why.OverLimit, "Ben Cho");
        tally.Add(10, RivalAnswerRules.Why.NobodyFree, "Cy Dale");
        tally.Add(10, RivalAnswerRules.Why.MatchOff, "Di Eze");
        string line = tally.Write();
        var read = new RivalLossTally();
        read.Add(3, RivalAnswerRules.Why.MatchOff, "another save");
        read.Read(line);
        Check(!read.Take(10, 0, out _, out _, out _, out _) && read.Take(10, 1, out int over, out int nobody, out int off, out string names) && over == 2 && nobody == 1 && off == 1
              && names == "Ana Lopez, Ben Cho, Cy Dale" && !read.Take(10, 2, out _, out _, out _, out _) && read.Write().Length == 0,
            "rival answers: the losses are written into the save, told once from the first hour of the day after with the first names and each reason, and another save's are not carried in");
        read.Read("v=1|10|x|1|1|1|");
        Check(!read.Take(11, 5, out _, out _, out _, out _), "rival answers: a damaged line of losses leaves nothing to tell");
        Check(RivalAnswerRules.WhyKey(RivalAnswerRules.Why.OverLimit) == "reallife_rival_why_over" && RivalAnswerRules.WhyKey(RivalAnswerRules.Why.NobodyFree) == "reallife_rival_why_nobody"
              && RivalAnswerRules.WhyKey(RivalAnswerRules.Why.MatchOff) == "reallife_rival_why_off", "rival answers: each reason has its own words");
    }

    // ---------------------------------------------------------------- a model of the game's clock over 50 staff

    private sealed class AnswerOffer
    {
        public int Who, Day, Hour, Percent;                 // made to this person on this day at this hour, asking this much over their pay
        public bool Open, Matched, Gone;                    // open (in their messages), matched by whoever, run out and gone to the rival
        public RivalAnswerRules.By By;
        public RivalAnswerRules.Why WhyLost;
        public bool CouldHaveBeen;                          // at some hour of its life somebody could have matched it, by the rule read afresh
    }

    private struct AnswerWorld
    {
        public bool SwitchOn;
        public int LimitPercent;                            // the option; 0 stands for the default
        public bool Manager;                                // a manager answers offers at the place
        public int ManagerPercent;                          // the most they match, per cent over the pay
        public Func<int, int, bool> ManagerAway;            // (day, hour) -> off sick or away
        public bool Chief;
        public int ChiefPercent, UnmetDays;
        public int Reload;                                  // a save is loaded and the mod's own record of waiting offers lost at this day (0 none)
    }

    private sealed class AnswerRun
    {
        public readonly List<AnswerOffer> Offers = new List<AnswerOffer>();
        public readonly RivalLossTally Losses = new RivalLossTally();
        public readonly RivalOfferLedger Ledger = new RivalOfferLedger();
        public int Matched, Lost, StillOpen, ByAuto, ByManager, ByChief;
        public readonly List<string> Told = new List<string>();
        public string SavedLosses = string.Empty;
    }

    // What the game does with the hours of a skipped week: for every hour, its midnight first (the day is counted up, then EmployeeHelper.RunDaily takes everybody whose offer
    // has run out: lastPoachDay + days < Day, then the rivals' planned moves make new offers), and at the end of the hour the mod's pass (GameEvent newhour), which sees what the
    // game left.
    private static AnswerRun AnswerSeason(AnswerWorld w, int[] who, int[] day, int[] hour, int[] percent)
    {
        var run = new AnswerRun();
        for (int i = 0; i < who.Length; i++)
        {
            run.Offers.Add(new AnswerOffer { Who = who[i], Day = day[i], Hour = hour[i], Percent = percent[i] });
        }
        var present = new bool[AnswerStaff];
        for (int i = 0; i < AnswerStaff; i++)
        {
            present[i] = true;
        }
        var seen = new HashSet<string>();
        for (int d = AnswerFirstDay; d < AnswerFirstDay + AnswerDays; d++)
        {
            for (int h = 0; h < 24; h++)
            {
                if (h == 0)
                {
                    foreach (AnswerOffer o in run.Offers)
                    {
                        if (o.Open && d > o.Day + AnswerDeadline)
                        {
                            o.Open = false;
                            o.Gone = true;
                            present[o.Who] = false;
                        }
                    }
                }
                foreach (AnswerOffer o in run.Offers)
                {
                    if (o.Day == d && o.Hour == h && present[o.Who])
                    {
                        o.Open = true;
                    }
                }
                AnswerPass(w, run, d, h, present, seen);
                if (w.Reload == d && h == 0)
                {
                    run.SavedLosses = run.Losses.Write();   // saved after the night's pass and loaded at once: the game's offers stay, the mod's own record of them and the
                    run.Ledger.Clear();                    // losses not yet told are what the save has to carry
                    run.Losses.Read(run.SavedLosses);
                }
            }
        }
        foreach (AnswerOffer o in run.Offers)
        {
            run.Matched += o.Matched ? 1 : 0;
            run.Lost += o.Gone ? 1 : 0;
            run.StillOpen += o.Open ? 1 : 0;
        }
        return run;
    }

    // The mod's hour: the same steps RivalMatches.Pass takes, with the same rule and the same ledger.
    private static void AnswerPass(AnswerWorld w, AnswerRun run, int d, int h, bool[] present, HashSet<string> seen)
    {
        seen.Clear();
        int limit = RivalAnswerRules.OfferLimit(w.LimitPercent, 50);
        foreach (AnswerOffer o in run.Offers)
        {
            if (!o.Open)
            {
                continue;
            }
            string id = "e" + o.Who;
            seen.Add(id);
            RivalAnswerRules.Desk desk = AnswerDesk(w, o, d, h, limit);
            RivalAnswerRules.By by = RivalAnswerRules.Decide(desk);
            o.CouldHaveBeen |= by != RivalAnswerRules.By.Nobody;
            if (by == RivalAnswerRules.By.Nobody)
            {
                run.Ledger.Track(id, "Person " + o.Who, "Skyvault", o.Day, AnswerDeadline, RivalAnswerRules.WhyNot(desk));
                continue;
            }
            o.Open = false;
            o.Matched = true;
            o.By = by;
            run.Ledger.Matched(id);
            run.ByAuto += by == RivalAnswerRules.By.Auto ? 1 : 0;
            run.ByManager += by == RivalAnswerRules.By.Manager ? 1 : 0;
            run.ByChief += by == RivalAnswerRules.By.Chief ? 1 : 0;
        }
        run.Ledger.Close(seen, id => present[int.Parse(id.Substring(1))], d, run.Losses, lost =>
        {
            foreach (AnswerOffer o in run.Offers)
            {
                if ("e" + o.Who == lost.Id && o.Gone)
                {
                    o.WhyLost = lost.Why;
                }
            }
        });
        run.Losses.Take(d, h, out int over, out int nobody, out int off, out string names);
        if (over + nobody + off > 0)
        {
            run.Told.Add("day " + d + ": " + (over + nobody + off) + " lost (" + over + " over, " + nobody + " nobody, " + off + " off) " + names);
        }
    }

    private static RivalAnswerRules.Desk AnswerDesk(AnswerWorld w, AnswerOffer o, int d, int h, int limit)
    {
        long paid = 1000, asked = 1000 + o.Percent * 10L;
        var desk = new RivalAnswerRules.Desk
        {
            AutoOn = w.SwitchOn,
            AutoWithin = w.SwitchOn && RivalMatchRules.WithinOffer(paid, asked, limit),
            Paid = (int)paid,
            Asked = (int)asked,
            ManagerPost = w.Manager,
            ManagerFree = w.Manager && !(w.ManagerAway != null && w.ManagerAway(d, h)),
            ManagerCeiling = (int)(paid + w.ManagerPercent * 10L),
            ChiefPost = w.Chief,
            ChiefDue = w.Chief && d - o.Day >= w.UnmetDays,
            ChiefCeiling = (int)(paid + w.ChiefPercent * 10L)
        };
        return desk;
    }

    // Fourteen offers in the week at every hour that is awkward: the first hour of a day (made after the game's expiry), the last hour, the same hour as another, the day the week
    // ends, asking from 4 to 40 per cent over the pay.
    private static readonly int[] OfferWho = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 };
    private static readonly int[] OfferDay = { 100, 100, 100, 101, 101, 102, 102, 103, 103, 104, 104, 105, 106, 106 };
    private static readonly int[] OfferHour = { 0, 9, 23, 0, 14, 6, 23, 12, 0, 18, 3, 23, 0, 11 };
    private static readonly int[] OfferPercent = { 4, 12, 12, 15, 33, 8, 25, 40, 12, 20, 12, 15, 33, 6 };

    private static void RivalAnswerSeasons()
    {
        int n = OfferWho.Length;

        // Everything on, the limit generous: the week away loses nobody to an offer anybody could match.
        AnswerRun on = AnswerSeason(new AnswerWorld { SwitchOn = true, LimitPercent = 50 }, OfferWho, OfferDay, OfferHour, OfferPercent);
        Check(on.Matched == n && on.Lost == 0 && on.StillOpen == 0 && on.ByAuto == n, "rival answers: 50 staff, a week skipped, the switch on and the limit at 50: all " + n + " offers matched, nobody lost");
        bool noLateMatch = true;
        foreach (AnswerOffer o in on.Offers)
        {
            noLateMatch &= o.Matched && !o.Gone;
        }
        Check(noLateMatch && on.Told.Count == 0, "rival answers: ...whatever hour they came, the first of the night included, and nobody is told they were lost");

        // The switch on with the option never set (0): the 20 per cent it falls back on matches what it covers, the rest are lost as over the limit and named.
        AnswerRun dflt = AnswerSeason(new AnswerWorld { SwitchOn = true, LimitPercent = 0 }, OfferWho, OfferDay, OfferHour, OfferPercent);
        int within20 = 0, over20 = 0;
        for (int i = 0; i < n; i++)
        {
            within20 += OfferPercent[i] <= 20 ? 1 : 0;
            over20 += OfferPercent[i] > 20 && OfferDay[i] <= AnswerFirstDay + 2 ? 1 : 0;
        }
        Check(dflt.Matched == within20 && dflt.Lost == over20 && AnswerAllOver(dflt), "rival answers: the switch on and the option at 0 matches up to 20 per cent, and those it left that ran out are lost as over the limit");

        // Everything off: the offers nobody answers run out three days on, whoever they came to; each is a person lost with the reason said, and the three that came later wait for the player.
        AnswerRun off = AnswerSeason(new AnswerWorld(), OfferWho, OfferDay, OfferHour, OfferPercent);
        int expect = 0;
        for (int i = 0; i < n; i++)
        {
            expect += OfferDay[i] <= AnswerFirstDay + 2 ? 1 : 0;
        }
        bool allOff = true;
        foreach (AnswerOffer o in off.Offers)
        {
            allOff &= !o.Gone || o.WhyLost == RivalAnswerRules.Why.MatchOff;
        }
        Check(off.Matched == 0 && off.Lost == expect && allOff && off.StillOpen == n - expect && off.Told.Count > 0, "rival answers: everything off, offers made in the first three days are lost and said as matching off; later ones wait with the player");

        // A low limit: those inside it are matched, those over it leave, and the report names why.
        AnswerRun low = AnswerSeason(new AnswerWorld { SwitchOn = true, LimitPercent = 10 }, OfferWho, OfferDay, OfferHour, OfferPercent);
        int inside = 0, overLow = 0;
        for (int i = 0; i < n; i++)
        {
            inside += OfferPercent[i] <= 10 ? 1 : 0;
            overLow += OfferPercent[i] > 10 && OfferDay[i] <= AnswerFirstDay + 2 ? 1 : 0;
        }
        string said = string.Join(" | ", low.Told);
        Check(low.Matched == inside && low.Lost == overLow && AnswerAllOver(low) && low.Told.Count > 0 && said.Contains("over") && said.Contains("Person"),
            "rival answers: the limit at 10, offers up to 10 per cent matched and those over it that ran out are lost as over the limit, told by name with the reason");

        // A manager on duty answers what the switch does not; away for five days from the second, an offer that ran out meanwhile is lost as nobody free, not as over a limit.
        var away = new AnswerWorld { SwitchOn = false, Manager = true, ManagerPercent = 25, ManagerAway = (dd, hh) => dd >= 101 && dd <= 105 };
        AnswerRun mgr = AnswerSeason(away, OfferWho, OfferDay, OfferHour, OfferPercent);
        AnswerRun mgrHere = AnswerSeason(new AnswerWorld { Manager = true, ManagerPercent = 25 }, OfferWho, OfferDay, OfferHour, OfferPercent);
        bool free = true;
        bool order = true;
        foreach (AnswerOffer o in mgr.Offers)
        {
            free &= !o.Gone || o.WhyLost == RivalAnswerRules.Why.NobodyFree || o.Percent > 25;
            order &= !o.Gone || !o.CouldHaveBeen;
        }
        int bigLost = 0;
        foreach (AnswerOffer o in mgrHere.Offers)
        {
            bigLost += o.Gone && o.Percent > 25 && o.Day <= AnswerFirstDay + 2 ? 1 : 0;
            order &= !(o.Gone && o.CouldHaveBeen);
        }
        Check(mgrHere.ByManager == mgrHere.Matched && mgrHere.Matched > 0 && mgrHere.Lost == bigLost && free && order && mgr.Lost > mgrHere.Lost,
            "rival answers: a manager on duty matches up to their ceiling at any hour; away for days, those who ran out meanwhile are lost as nobody free; one never lost was matchable");

        // The people chief, once an offer has waited a day; with the policy's days longer than the game's three, an offer the chief could cover is lost, and said so.
        AnswerRun chief = AnswerSeason(new AnswerWorld { Chief = true, ChiefPercent = 30, UnmetDays = 1 }, OfferWho, OfferDay, OfferHour, OfferPercent);
        int chiefMatch = 0;
        foreach (AnswerOffer o in chief.Offers)
        {
            chiefMatch += o.Matched && o.By == RivalAnswerRules.By.Chief && o.Percent <= 30 && o.Hour >= 0 ? 1 : 0;
        }
        bool chiefWaited = true;
        foreach (AnswerOffer o in chief.Offers)
        {
            chiefWaited &= !o.Gone || o.Percent > 30;
        }
        Check(chief.Matched == chiefMatch && chiefMatch > 0 && chiefWaited && chief.ByChief == chiefMatch, "rival answers: the people chief at one day matches every offer up to their ceiling before the game's three run out");
        AnswerRun slow = AnswerSeason(new AnswerWorld { Chief = true, ChiefPercent = 30, UnmetDays = 5 }, OfferWho, OfferDay, OfferHour, OfferPercent);
        bool slowWhy = slow.Lost > 0;
        foreach (AnswerOffer o in slow.Offers)
        {
            slowWhy &= !o.Gone || o.WhyLost == (o.Percent <= 30 ? RivalAnswerRules.Why.NobodyFree : RivalAnswerRules.Why.OverLimit);
        }
        Check(slow.Matched == 0 && slowWhy, "rival answers: a policy that lets things wait longer than the game does loses people, said as nobody free where the chief could have covered it");

        // Nobody is ever lost with an answerer who could cover them at an hour of the offer's life (the rule read afresh at each).
        bool honest = true;
        foreach (AnswerRun r in new[] { on, dflt, off, low, mgr, mgrHere, chief, slow })
        {
            foreach (AnswerOffer o in r.Offers)
            {
                honest &= !(o.Gone && o.CouldHaveBeen) && !(o.Matched && o.Gone);
            }
        }
        Check(honest, "rival answers: in every case, nobody lost was matchable at any hour of their offer, and nobody both matched and lost");
    }

    private static bool AnswerAllOver(AnswerRun run)
    {
        foreach (AnswerOffer o in run.Offers)
        {
            if (o.Gone && o.WhyLost != RivalAnswerRules.Why.OverLimit)
            {
                return false;
            }
        }
        return run.Lost > 0;
    }

    // ---------------------------------------------------------------- a save loaded while offers are open

    private static void RivalAnswerLoad()
    {
        var world = new AnswerWorld { SwitchOn = true, LimitPercent = 10 };
        AnswerRun straight = AnswerSeason(world, OfferWho, OfferDay, OfferHour, OfferPercent);
        world.Reload = 104;
        AnswerRun loaded = AnswerSeason(world, OfferWho, OfferDay, OfferHour, OfferPercent);
        string said = string.Join("|", loaded.Told), saidStraight = string.Join("|", straight.Told);
        Check(loaded.Lost == straight.Lost && loaded.Matched == straight.Matched && said == saidStraight && loaded.Lost > 0,
            "rival answers: a save loaded with offers open, and the mod's own record of them empty, loses and matches the same people and tells the same, because the game keeps the offers");
        Check(loaded.SavedLosses.Length > 0 && loaded.SavedLosses.StartsWith("v=1|104|"), "rival answers: the losses of the night before a save are written into it and read back, and told once after the load");
    }

    // ---------------------------------------------------------------- how often a rival comes for a senior

    private static void RivalAnswerRate()
    {
        // The tech sector's own approach, from the code: 50 seniors of average mood paid at the going rate, a week, a few hundred seeds.
        int approaches = 0, seeds = 300;
        for (int seed = 1; seed <= seeds; seed++)
        {
            for (int who = 0; who < 50; who++)
            {
                var p = new Profile { Id = "pro:" + who, Level = TalentCatalogue.Senior, Morale = 500 };
                for (int day = 200; day < 207; day++)
                {
                    approaches += TalentRules.Approached(seed, p, day, 1000, 0, 1000, 1000) ? 1 : 0;
                }
            }
        }
        double perWeek = approaches / (double)seeds;
        // A real senior hears from a rival worth answering about once in a year or two: 0.5 to 1 a year, so 50 seniors give 0.5 to 1 a week. The old 6 per mille gave 2.1.
        Check(TalentCatalogue.PoachChance == 2 && perWeek > 0.45 && perWeek < 1.0, "rival answers: 50 seniors get " + perWeek.ToString("0.00") + " offers a week (was 2.1), a year and a third apart for each");
        double oldRate = 50 * 7 * 6 / 1000.0;
        Check(oldRate > 2.0 && 50 * 7 * TalentCatalogue.PoachChance / 1000.0 < oldRate / 2.5, "rival answers: the calibrated rate is under half the old one");
        // The week lost with everything off at that rate: every offer made in the first four days of a week away is lost, so the loss rate is the offer rate of those days.
        Check(perWeek * 4 / 7 < 0.7, "rival answers: with everything off a week away loses under one senior of fifty, as often as they hear from a rival");
    }

    // ---------------------------------------------------------------- the sources

    private static void RivalAnswerSources()
    {
        string guard = ModSource(@"Core\RivalOfferGuard.cs"), matches = ModSource(@"Core\RivalMatches.cs"), co = ModSource(@"Economy\Company\CompanyDirector.GameOffers.cs");
        string tech = ModSource(@"Tech\TechDirector.GameOffers.cs"), manager = ModSource(@"Tech\TechDirector.Manager.cs"), team = ModSource(@"Tech\People\RolesApp.Team.cs");
        Check(guard.Contains("if (name == NewHour)") && guard.Contains("RivalMatches.Flush(Save.Day, Save.Hour);"),
            "rival answers: the game's offers are answered from the game's own hour, whichever parts of the mod run, not only from the Company's or the Tech sector's hour");
        Check(!matches.Contains("EconomyCompanyStaff") && matches.Contains("RivalAnswerRules.Decide(desk)") && matches.Contains("Ledger.Close(") && matches.Contains("Accept.Invoke(e, null)"),
            "rival answers: matching the game's offers does not wait for the Company's staff part, and the pass uses the rule and the ledger the checks run");
        Check(!matches.Contains("catch (Exception)\n            {\n                // an offer that cannot be answered stays"), "rival answers: a failed answer is logged, no longer swallowed");
        Check(co.Contains("CompanyDay.Deciding(") && co.Contains("EscalationRules.UnmetDue(") && co.Contains("ExecSeat.Chro") && co.Contains("d.State = DecisionState.Closed"),
            "rival answers: the Company's manager is asked on the same gates as for its own offers, the chief by the policy's days, and the manager's answer is written in their log");
        Check(tech.Contains("ManagerNameAt(p.Place)") && tech.Contains("FirmManagerRules.OfferCeiling("), "rival answers: a tech firm's manager on duty answers the game's offers by the ceiling of the sector's own");
        Check(manager.Contains("// An offer first and not \"else\" of a request") && !manager.Contains("else if (TalentRules.OfferOpen(p, day) && FirmManagerRules.Match"),
            "rival answers: a professional with a raise asked for and an offer open has the offer answered");
        Check(manager.Contains("post.WhyLeft(RivalMatches.ReasonOf(p.Id))") && manager.Contains("reallife_tech_mgr_week_why"), "rival answers: the firm's week says who was lost to the game's offers and why");
        Check(team.Contains("reallife_roles_match_note_default") && team.Contains("RivalAnswerRules.OfferLimit("), "rival answers: the Open Roles page says the limit the switch really uses");
        string staff = ModSource(@"Economy\Company\CompanyDirector.Staff.cs"), exec = ModSource(@"Economy\Company\CompanyDirector.Executives.cs"), raises = ModSource(@"Tech\TechDirector.Raises.cs");
        Check(staff.Contains("RivalAnswerRules.OfferLimit(") && exec.Contains("RivalAnswerRules.OfferLimit(") && raises.Contains("RivalAnswerRules.OfferLimit("),
            "rival answers: the company's own offers and the sector's use the same limit as the game's");
    }
}
