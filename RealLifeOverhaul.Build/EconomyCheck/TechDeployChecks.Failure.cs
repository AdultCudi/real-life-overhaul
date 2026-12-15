using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// Products at work for clients, stage 3 (failure), 15 Dec 2026. The attacks a client meets and how a product holds against them, what an incident costs, the call the client waits for at the
// desk, the suits it brings after an incident or when it cancels, the month by month list, the pages' lines for all of it, the save, the timing of the whole day and the sources that wire it.
// Run with --techdeploy, and in the whole suite.
internal static partial class Program
{
    private static void DepStage3()
    {
        DepAttacks();
        DepHold();
        DepCancelClaims();
        DepFailurePages();
        DepFailureSave();
        DepFailureTiming();
        DepFailureSources();
    }

    // A deal at work for a brief and a class, with a year's value of a million: what the attack rolls need.
    private static Deployment DepAtWork(int id, DeployBrief b, DeployClass cls, bool exclusive = false, DeployForm form = DeployForm.Flat)
    {
        return new Deployment
        {
            Id = id, Place = "f~1", ProductId = 1, Class = (int)cls, Size = 1, Client = cls == DeployClass.Department ? b.Id : 1, ClientPlace = cls == DeployClass.Own ? "own~1" : string.Empty, ClientName = "Client " + id,
            Brief = b.Id, Stage = (int)DeployStage.Active, Form = (int)form, Exclusive = exclusive, Start = 1, End = 1000000, Value = 1000000L, Lag = DeployRules.LagOf(cls)
        };
    }

    private sealed class DepTally
    {
        public int Days, Attempts, Repelled, Incidents, Contained, Through, Calls;
        public long MostLoss, LossNotes;
        public bool Adds = true;
    }

    // Many seeded days over many deals: what every attack became. The counters on the deals are checked to add up against the notes the rules made.
    private static DepTally DepRunAttacks(int seed, DeployBrief b, DeployClass cls, DeployMarks marks, int deals, int days, long covered = 3000000000L)
    {
        var f = new DeployFile { Seed = seed };
        var tally = new DepTally { Days = deals * days };
        var notes = new List<DeployNote>();
        for (int n = 1; n <= deals; n++)
        {
            Deployment d = DepAtWork(n, b, cls);
            for (int day = 1; day <= days; day++)
            {
                notes.Clear();
                DeployRules.Hacks(f, d, b, marks, covered, null, day, notes);
                foreach (DeployNote x in notes)
                {
                    tally.Through += x.Kind == DeployRules.NoteHack ? 1 : 0;
                    tally.MostLoss = Math.Max(tally.MostLoss, x.Amount);
                    tally.LossNotes += x.Amount;
                }
                if (d.CallBy > 0)
                {
                    tally.Calls++;
                    d.CallBy = 0;
                    d.CallLoss = 0;
                }
            }
            tally.Attempts += d.Attempts;
            tally.Repelled += d.Repelled;
            tally.Incidents += d.Incidents;
            tally.Contained += d.Contained;
            tally.Adds &= d.Attempts == d.Repelled + d.Incidents && d.Incidents >= d.Contained && d.Loss >= 0;
        }
        return tally;
    }

    // Within five standard deviations of n draws at a chance (out of a scale), and a little over for small numbers.
    private static bool DepNear(long actual, long n, long chance, long scale)
    {
        double p = (double)chance / scale, mean = n * p, sd = Math.Sqrt(n * p * (1 - p));
        return Math.Abs(actual - mean) <= 5 * sd + 3;
    }

    // ---------------------------------------------------------------- check 6: the attacks

    private static void DepAttacks()
    {
        DeployBrief bankShield = DeployCatalogue.BriefOf(1008), bankLift = DeployCatalogue.BriefOf(1007), builderLift = DeployCatalogue.BriefOf(1025), retailLift = DeployCatalogue.BriefOf(1001),
            dept = DeployCatalogue.BriefOf(1101);
        DeployMarks mid = DepMarks(800, 600, 500, 900);
        // every lane and trade at its own rate: the attempts, what the security turns away and what the product holds
        bool rates = true, cuts = true, holds = true, adds = true;
        string why = string.Empty;
        var cases = new[]
        {
            new { B = bankShield, C = DeployClass.Listed }, new { B = bankLift, C = DeployClass.Listed }, new { B = builderLift, C = DeployClass.Listed }, new { B = retailLift, C = DeployClass.Listed },
            new { B = dept, C = DeployClass.Department }, new { B = retailLift, C = DeployClass.Own }
        };
        int seedNo = 0;
        foreach (var c in cases)
        {
            var probe = DepAtWork(1, c.B, c.C);
            int chance = DeployRules.AttemptChance(probe, c.B);
            DepTally t = DepRunAttacks(4000 + seedNo++, c.B, c.C, mid, 10, 20000);
            rates &= DepNear(t.Attempts, t.Days, chance, DeployCatalogue.AttemptScale);
            cuts &= DepNear(t.Repelled, t.Attempts, DeployRules.Cut(mid.Security, c.B.Lane), 1000);
            holds &= DepNear(t.Contained, t.Incidents, DeployRules.Contained(mid.Reliability, c.B.Lane), 1000);
            adds &= t.Adds && t.Through == t.Incidents - t.Contained;
            why += c.B.Id + ":" + t.Attempts + "/" + t.Repelled + "/" + t.Incidents + "/" + t.Contained + " ";
        }
        Check(rates, "deploy hacks: 200,000 seeded days at each lane and trade draw attacks at the trade's own rate (" + why.Trim() + ")");
        Check(cuts && holds, "deploy hacks: the security mark turns away its share of the attacks and the reliability mark contains its share of the rest, in both lanes");
        Check(adds, "deploy hacks: every attack is turned away or is an incident, every incident is contained or got through, and the notes count what the deals say");
        Check(DeployRules.AttemptChance(DepAtWork(1, bankShield, DeployClass.Listed), bankShield) == 1200 && DeployRules.AttemptChance(DepAtWork(1, bankLift, DeployClass.Listed), bankLift) == 300
              && DeployRules.AttemptChance(DepAtWork(1, dept, DeployClass.Department), dept) == 225,
            "deploy hacks: a bank meets about 4.4 attacks a year at a security product and a quarter of that at a growth product, and a department 9 per mille a day at a growth one's quarter");
        // a security product with a good lock and a sound build has far fewer incidents that get through than a poor growth product at the same bank
        DepTally good = DepRunAttacks(4100, bankShield, DeployClass.Listed, DepMarks(800, 800, 800, 900), 10, 20000);
        DepTally poor = DepRunAttacks(4100, bankLift, DeployClass.Listed, DepMarks(800, 400, 200, 900), 10, 20000);
        int goodThrough = good.Incidents - good.Contained, poorThrough = poor.Incidents - poor.Contained;
        Check(poorThrough > 100 && goodThrough * 5 < poorThrough, "deploy hacks: a security product at Security 8 and Reliability 8 lets " + goodThrough + " through in 548 years against " + poorThrough + " for a growth product at 2 and 4 (under a fifth)");
        // containment rises with reliability, security turns away more as it rises
        DepTally weakBuild = DepRunAttacks(4200, bankShield, DeployClass.Listed, DepMarks(800, 200, 300, 900), 10, 20000), strongBuild = DepRunAttacks(4200, bankShield, DeployClass.Listed, DepMarks(800, 900, 300, 900), 10, 20000);
        DepTally weakLock = DepRunAttacks(4300, bankShield, DeployClass.Listed, DepMarks(800, 600, 100, 900), 10, 20000), strongLock = DepRunAttacks(4300, bankShield, DeployClass.Listed, DepMarks(800, 600, 900, 900), 10, 20000);
        Check(strongBuild.Contained * 1000L / Math.Max(1, strongBuild.Incidents) > weakBuild.Contained * 1000L / Math.Max(1, weakBuild.Incidents) + 150
              && strongLock.Repelled * 1000L / Math.Max(1, strongLock.Attempts) > weakLock.Repelled * 1000L / Math.Max(1, weakLock.Attempts) + 500
              && DeployRules.Contained(0, DeployLane.Lift) == 400 && DeployRules.Contained(1000, DeployLane.Shield) == 950 && DeployRules.Cut(2000, DeployLane.Shield) == 950 && DeployRules.Cut(1000, DeployLane.Lift) == 500,
            "deploy hacks: more reliability contains more of what gets past the lock and more security turns away more attacks, never more than 950 per mille");
        // the loss: days of the covered base at a severity, never more than the deal's year, a contained one small
        DepTally big = DepRunAttacks(4400, bankShield, DeployClass.Listed, DepMarks(800, 100, 100, 900), 4, 20000, 90000000000000L);
        DepTally tiny = DepRunAttacks(4400, bankShield, DeployClass.Listed, DepMarks(800, 100, 100, 900), 4, 20000, 1000L);
        long year = 1000000L;
        Check(big.Through > 20 && big.MostLoss == year && tiny.MostLoss < year / 1000 && DeployRules.LossOf(3650000000L, 1000, year) == year && DeployRules.LossOf(-5, 1000, year) == 0
              && DeployRules.LossOf(365000L, 2000, year) == 20000 && DeployRules.LossOf(365000L, 500, year) == 5000 && DeployRules.LossOf(365000L, DeployCatalogue.ContainedLoss, year) == 500,
            "deploy hacks: an incident that gets through costs ten days of the covered base at a severity of half to twice, a contained one a twentieth of that, never more than the deal's year");
        // the same seed gives the same days, another seed other days
        DepTally a1 = DepRunAttacks(4500, bankShield, DeployClass.Listed, mid, 3, 5000), a2 = DepRunAttacks(4500, bankShield, DeployClass.Listed, mid, 3, 5000), a3 = DepRunAttacks(4501, bankShield, DeployClass.Listed, mid, 3, 5000);
        Check(a1.Attempts == a2.Attempts && a1.Repelled == a2.Repelled && a1.Incidents == a2.Incidents && a1.Contained == a2.Contained && a1.LossNotes == a2.LossNotes
              && (a1.Attempts != a3.Attempts || a1.LossNotes != a3.LossNotes), "deploy hacks: the same save's seed gives the same attacks on every run and another save's seed gives others");
        // a deal not at work meets none; the firm's name falls 30 for an incident that got through; a listed client waits two days for a call, an own business never does
        var f = new DeployFile { Seed = 31 };
        var notes = new List<DeployNote>();
        Deployment idle = DepAtWork(1, bankShield, DeployClass.Listed);
        idle.Stage = (int)DeployStage.Ended;
        int idleRuns = 0;
        for (int day = 1; day <= 5000; day++)
        {
            idleRuns += DeployRules.Hacks(f, idle, bankShield, mid, 1000000000L, null, day, notes);
        }
        Check(idleRuns == 0 && idle.Attempts == 0 && notes.Count == 0, "deploy hacks: a deal that is not at work is never attacked");
        var firm = new Firm { Place = "f~1", Reputation = 800, Name = "Firm" };
        Deployment lot = DepAtWork(2, bankShield, DeployClass.Listed), own = DepAtWork(3, retailLift, DeployClass.Own);
        long before = lot.Loss;
        long cost = DeployRules.Through(f, lot, 3650000000L, firm, 40, notes);
        long ownCost = DeployRules.Through(f, own, 3650000000L, new Firm { Reputation = 800 }, 40, notes);
        Check(cost > 0 && lot.Loss == before + cost && lot.CallBy == 42 && lot.CallLoss == cost && firm.Reputation == 770 && DeployCatalogue.HackReputation == -30 && lot.MonthHits == 1
              && own.CallBy == 0 && own.CallLoss == 0 && ownCost > 0 && own.Loss == ownCost && notes.Count(n => n.Kind == DeployRules.NoteHack) == 2,
            "deploy hacks: an incident that got through costs the firm's name 30 and the client waits two days for a call, but an own business never calls and never sues");
        DeployRules.Through(f, lot, 3650000000L, firm, 41, notes);
        Check(lot.CallBy == 42 && lot.CallLoss > cost, "deploy hacks: a second incident while the client waits for a call is part of the same call");
        // forcing an incident by hand (the test) counts the attempt and the incident as a day's would
        Deployment hand = DepAtWork(4, bankShield, DeployClass.Listed);
        Check(DeployRules.Force(f, hand, 3650000000L, null, 10, notes) && hand.Attempts == 1 && hand.Incidents == 1 && hand.Repelled == 0 && hand.Contained == 0 && hand.CallBy == 12
              && !DeployRules.Force(f, idle, 3650000000L, null, 10, notes), "deploy hacks: an incident made by hand counts its attempt and its incident, and a deal not at work takes none");
    }

    // ---------------------------------------------------------------- the call and the claim at the table

    private static void DepHold()
    {
        DeployBrief shield = DeployCatalogue.BriefOf(1008);
        // chances: each answer lowers it, an exclusive deal and a share of the gain raise it
        Deployment plain = DepAtWork(1, shield, DeployClass.Listed), exclusive = DepAtWork(2, shield, DeployClass.Listed, true), share = DepAtWork(3, shield, DeployClass.Listed, false, DeployForm.Share),
            both = DepAtWork(4, shield, DeployClass.Listed, true, DeployForm.Share);
        int none = DeployRules.ClaimChance(plain, 1000), site = DeployRules.ClaimChance(plain, DeployCatalogue.CallRelief[DeployRules.CallSite]), team = DeployRules.ClaimChance(plain, DeployCatalogue.CallRelief[DeployRules.CallTeam]);
        Check(none == 300 && site == 150 && team == 225 && site < team && team < none && DeployRules.ClaimChance(exclusive, 1000) == 500 && DeployRules.ClaimChance(share, 1000) == 400 && DeployRules.ClaimChance(both, 1000) == 600
              && DeployRules.ClaimChance(plain, 0) == 0 && DeployRules.ClaimChance(plain, 5000) == 300,
            "deploy claims: a client sues after an incident with 30 per cent, 20 more for an exclusive deal and 10 for a share of the gain, less what the answer to its call relieved");
        // the sum: the loss, at most half the year (all of it exclusive), at least a twelfth
        long v = plain.Value;
        Check(DeployRules.ClaimSum(plain, 10) == v / 12 && DeployRules.ClaimSum(plain, v * 5) == v / 2 && DeployRules.ClaimSum(exclusive, v * 5) == v && DeployRules.ClaimSum(plain, v / 4) == v / 4
              && DeployRules.ClaimSum(plain, -9) == v / 12 && DeployRules.ClaimSum(plain, v / 12) == v / 12,
            "deploy claims: a claim asks for the loss, never less than a twelfth of the deal's year, never more than a half of it, a whole year for an exclusive deal");
        // many incidents: the rate with no answer is the base chance, and the better the answer the fewer suits (the same rolls, so a better answer is never worse)
        int trials = 3000, suitsNone = 0, suitsSite = 0, suitsTeam = 0, worse = 0, shaped = 0, waitSame = 0;
        for (int i = 1; i <= trials; i++)
        {
            var results = new long[4];
            int k = 0;
            foreach (int answer in new[] { -1, DeployRules.CallWait, DeployRules.CallTeam, DeployRules.CallSite })
            {
                var f = new DeployFile { Seed = 90 + i };
                Deployment d = DepAtWork(i, shield, DeployClass.Listed);
                f.Deals.Add(d);
                d.Incidents = 1;
                d.CallBy = 12;
                d.CallLoss = 400000;
                long claim = 0;
                if (answer < 0)
                {
                    var notes = new List<DeployNote>();
                    DeployRules.Calls(f, 13, notes);
                    claim = notes.Count == 1 && notes[0].Kind == DeployRules.NoteClaim ? notes[0].Amount : 0;
                    shaped += notes.Count == 1 && (notes[0].Kind == DeployRules.NoteClaim || notes[0].Kind == DeployRules.NoteCallMissed) ? 1 : 0;
                }
                else
                {
                    DeployRules.Answer(f, d, answer, 12, out claim);
                }
                results[k++] = claim;
                shaped += claim == 0 || claim == 400000 ? 1 : 0;
            }
            suitsNone += results[0] > 0 ? 1 : 0;
            waitSame += (results[0] > 0) == (results[1] > 0) ? 1 : 0;
            suitsTeam += results[2] > 0 ? 1 : 0;
            suitsSite += results[3] > 0 ? 1 : 0;
            worse += (results[2] > 0 && results[1] == 0) || (results[3] > 0 && results[2] == 0) ? 1 : 0;
        }
        Check(DepNear(suitsNone, trials, 300, 1000) && DepNear(suitsTeam, trials, 225, 1000) && DepNear(suitsSite, trials, 150, 1000) && worse == 0 && shaped == trials * 5 && waitSame == trials,
            "deploy claims: out of " + trials + " incidents the client sues " + suitsNone + " times unanswered, " + suitsTeam + " after the team was rung and " + suitsSite + " after engineers went on site, a better answer never adds a suit and waiting is no better than silence");
        // one roll for each incident: a call answered and then left, or left and then answered, gives one claim at most, and an answer later never re-draws it
        var one = new DeployFile { Seed = 505 };
        Deployment d1 = DepAtWork(1, shield, DeployClass.Listed);
        one.Deals.Add(d1);
        d1.Incidents = 1;
        d1.CallBy = 20;
        d1.CallLoss = 700000;
        var first = new List<DeployNote>();
        DeployRules.Calls(one, 19, first);
        bool early = first.Count == 0 && d1.CallBy == 20;
        bool taken = DeployRules.Answer(one, d1, DeployRules.CallWait, 20, out long claim1);
        bool again = DeployRules.Answer(one, d1, DeployRules.CallSite, 20, out long claim2);
        var after = new List<DeployNote>();
        DeployRules.Calls(one, 99, after);
        Check(early && taken && !again && claim2 == 0 && after.Count == 0 && d1.CallBy == 0 && d1.CallLoss == 0,
            "deploy claims: a call is answered once, a second answer and the later day's pass add no second roll, and a call is not decided before its last day");
        var lapse = new DeployFile { Seed = 505 };
        Deployment d2 = DepAtWork(1, shield, DeployClass.Listed);
        lapse.Deals.Add(d2);
        d2.Incidents = 1;
        d2.CallBy = 20;
        d2.CallLoss = 700000;
        var lateNotes = new List<DeployNote>();
        DeployRules.Calls(lapse, 21, lateNotes);
        DeployRules.Calls(lapse, 22, lateNotes);
        bool late = DeployRules.Answer(lapse, d2, DeployRules.CallSite, 21, out long lateClaim);
        Check(lateNotes.Count == 1 && !late && lateClaim == 0 && d2.CallBy == 0 && (lateNotes[0].Kind == DeployRules.NoteClaim) == (claim1 > 0) && (lateNotes[0].Kind == DeployRules.NoteClaim) == (lateNotes[0].Amount > 0),
            "deploy claims: a call nobody answered by its last day is decided once with no relief (as waiting would have been), and answering after that is refused");
        // an own business never sues and gets no call; nor does a deal winding down for a withdrawn product
        Deployment mine = DepAtWork(5, DeployCatalogue.BriefOf(1001), DeployClass.Own), winding = DepAtWork(6, shield, DeployClass.Listed);
        winding.Told |= Deployment.ToldWinding;
        var fw = new DeployFile { Seed = 3 };
        var wn = new List<DeployNote>();
        DeployRules.Through(fw, winding, 3650000000L, null, 10, wn);
        int suits = 0;
        for (int i = 1; i <= 400; i++)
        {
            Deployment o = DepAtWork(i, DeployCatalogue.BriefOf(1001), DeployClass.Own);
            o.Incidents = i;
            o.CallBy = 10;
            o.CallLoss = 999999;
            o.Loss = 999999;
            var fo = new DeployFile { Seed = i };
            fo.Deals.Add(o);
            var on = new List<DeployNote>();
            DeployRules.Calls(fo, 11, on);
            suits += on.Count(n => n.Kind == DeployRules.NoteClaim) + (DeployRules.CancelClaim(fo, o) > 0 ? 1 : 0);
        }
        Check(suits == 0 && !DeployRules.CanSue(mine) && !DeployRules.CanSue(winding) && winding.CallBy == 0 && mine.CallBy == 0 && DeployRules.CanSue(DepAtWork(7, DeployCatalogue.BriefOf(1101), DeployClass.Department)),
            "deploy claims: an own business never sues, and a deal winding down for a withdrawn product has no call and no claim");
        Check(!DeployRules.CallOpen(plain, 5) && DeployRules.CallOpen(new Deployment { CallBy = 10 }, 10) && DeployRules.CallOpen(new Deployment { CallBy = 10 }, 3) && !DeployRules.CallOpen(new Deployment { CallBy = 10 }, 11),
            "deploy claims: a call can be answered up to and on its last day, not after it");
    }

    // ---------------------------------------------------------------- check 7: a client that cancels

    private static void DepCancelClaims()
    {
        DeployBrief b = DeployCatalogue.BriefOf(1001);
        int plainSuits = 0, exclusiveSuits = 0, trials = 4000, noLoss = 0, own = 0;
        for (int i = 1; i <= trials; i++)
        {
            var f = new DeployFile { Seed = 700 + i };
            Deployment p = DepAtWork(i, b, DeployClass.Listed), x = DepAtWork(i, b, DeployClass.Listed, true), n = DepAtWork(i, b, DeployClass.Listed), o = DepAtWork(i, b, DeployClass.Own);
            p.Loss = x.Loss = o.Loss = 500000;
            plainSuits += DeployRules.CancelClaim(f, p) > 0 ? 1 : 0;
            exclusiveSuits += DeployRules.CancelClaim(f, x) > 0 ? 1 : 0;
            noLoss += DeployRules.CancelClaim(f, n) > 0 ? 1 : 0;
            own += DeployRules.CancelClaim(f, o) > 0 ? 1 : 0;
        }
        Check(DepNear(plainSuits, trials, DeployCatalogue.CancelClaim, 1000) && DepNear(exclusiveSuits, trials, DeployCatalogue.CancelClaimExclusive, 1000) && exclusiveSuits > plainSuits && noLoss == 0 && own == 0,
            "deploy claims: a client that cancels after losing money sues " + plainSuits + " times in " + trials + " (35 per cent), an exclusive one " + exclusiveSuits + " (60), and a client that lost nothing or an own business never");
        // the whole path: a deal left under the floor for thirty days cancels and, with losses on it, the claim comes as a note after the cancellation
        int sued = 0, cancelled = 0, runs = 300;
        for (int i = 1; i <= runs; i++)
        {
            var f = new DeployFile { Seed = 2000 + i };
            Firm firm = DepFirm(FirmKind.Consultancy, 500);
            Product p = DepProduct(1, features: 20);
            DeployInput input = DepInput(p, firm, DepMarks(100, 100, 50, 200));
            Deployment d = DepOffer(f, input, b, 100);
            DeployRules.Sign(f, d, DeployForm.Flat, false, false, input.Marks, 100, 1, firm);
            d.Loss = d.Value / 3;
            var notes = new List<DeployNote>();
            for (int day = 101; day <= 140 && d.Running; day++)
            {
                d.Gave = DeployRules.SupportOf(d);
                DeployRules.Day(f, d, input, day, 1, notes);
            }
            cancelled += d.Stage == (int)DeployStage.Cancelled ? 1 : 0;
            int at = notes.FindIndex(n => n.Kind == DeployRules.NoteCancelled);
            sued += at >= 0 && at + 1 < notes.Count && notes[at + 1].Kind == DeployRules.NoteClaim && notes[at + 1].Amount >= d.Value / 12 && notes[at + 1].Amount <= d.Value / 2 ? 1 : 0;
        }
        Check(cancelled == runs && DepNear(sued, runs, DeployCatalogue.CancelClaim, 1000), "deploy claims: a deal cancelled under the floor with losses on it gives its claim as the note after the cancellation (" + sued + " of " + runs + ")");
        // a deal's end by the client with a withdrawn product has no claim, and one with no loss has none either
        var fw = new DeployFile { Seed = 11 };
        Deployment w = DepAtWork(1, b, DeployClass.Listed);
        w.Loss = 900000;
        w.Told |= Deployment.ToldWinding;
        Check(DeployRules.CancelClaim(fw, w) == 0, "deploy claims: a deal winding down for a withdrawn product never brings a claim, even with losses");
    }

    // ---------------------------------------------------------------- the pages' words for failure

    private static void DepFailurePages()
    {
        Dictionary<string, string> en = LocaleFile("en");
        var words = new PlainWords();
        bool keys = true, pairs = true, shapedOk = true, callsOk = true;
        string why = string.Empty;
        foreach (int id in new[] { 1007, 1008, 1101, 1104 })
        {
            DeployBrief b = DeployCatalogue.BriefOf(id);
            var f = new DeployFile { Seed = 6 };
            Firm firm = DepFirm(FirmKind.Consultancy, 600);
            DeployInput input = DepInput(DepProduct(features: 20), firm, DepStrong());
            foreach (DeployClass cls in new[] { DeployClass.Listed, DeployClass.Department, DeployClass.Own })
            {
                for (int mode = 0; mode < 4; mode++)
                {
                    Deployment d = DepOffer(f, input, b, 100, cls);
                    d.Stage = (int)(mode == 3 ? DeployStage.Cancelled : DeployStage.Active);
                    d.Start = 100;
                    d.End = 460;
                    d.Closed = mode == 3 ? 150 : 0;
                    d.Perf = 650;
                    d.PerfDays = 50;
                    d.PerfSum = 650 * 50;
                    d.Attempts = mode == 0 ? 0 : 9;
                    d.Repelled = mode == 0 ? 0 : 5;
                    d.Incidents = mode == 0 ? 0 : 4;
                    d.Contained = mode == 0 ? 0 : 2;
                    d.Loss = mode >= 2 ? 123456 : 0;
                    d.Claims = mode >= 2 ? 1 : 0;
                    d.CallBy = mode == 1 ? 123 : 0;
                    d.AddMonth(new DeployMonth { Day = 130, Average = 810, Billed = 90000, Tries = 3, Hits = 0 });
                    d.AddMonth(new DeployMonth { Day = 160, Average = 350, Billed = 70000, Tries = 4, Hits = 2 });
                    foreach (bool desks in new[] { true, false })
                    {
                        DeployPage page = DeployViews.Page(d, b, DepStrong(), "Northgate Software", "Sales assistant", 120, 1, 0, desks, words);
                        var all = new List<ViewLine> { page.Brief };
                        all.AddRange(page.Now);
                        all.AddRange(page.Result);
                        all.AddRange(page.History);
                        shapedOk &= page.History.Count == 2 && page.Result.Count > 1;
                        callsOk &= mode == 1 ? page.CallWaits && page.CallDay == 123 && page.Now.Any(l => l.Key == (desks ? "reallife_dep_now_call_desk" : "reallife_dep_now_call_here")) : !page.CallWaits;
                        foreach (ViewLine l in all)
                        {
                            if (!en.TryGetValue(l.Key, out string text))
                            {
                                keys = false;
                                why = l.Key;
                                continue;
                            }
                            foreach (Match m in Regex.Matches(text, @"\{(\w+)\}"))
                            {
                                bool has = false;
                                for (int i = 0; l.Pairs != null && i + 1 < l.Pairs.Length; i += 2)
                                {
                                    has |= l.Pairs[i] == m.Groups[1].Value;
                                }
                                pairs &= has;
                                why = has ? why : l.Key + " " + m.Groups[1].Value;
                            }
                        }
                    }
                }
            }
        }
        Check(shapedOk && callsOk && keys && pairs, "deploy failure pages: every line of the hacks, the loss, the suits, the waiting call and the month by month list has its text and every {name} filled" + (why.Length > 0 ? " (" + why + ")" : string.Empty));
        // the list is newest first, one line a month, and a deal with no month has no list
        Deployment h = DepAtWork(1, DeployCatalogue.BriefOf(1001), DeployClass.Listed);
        for (int m = 0; m < DeployCatalogue.MonthsMost + 5; m++)
        {
            h.AddMonth(new DeployMonth { Day = 100 + m * 30, Average = 800, Billed = 1000, Tries = 1, Hits = 0 });
        }
        var list = new List<ViewLine>();
        DeployViews.History(list, h, words);
        var none = new List<ViewLine>();
        DeployViews.History(none, DepAtWork(2, DeployCatalogue.BriefOf(1001), DeployClass.Listed), words);
        Check(list.Count == DeployCatalogue.MonthsMost && h.Months.Count == DeployCatalogue.MonthsMost && list[0].Pairs[1] == (100 + (DeployCatalogue.MonthsMost + 4) * 30).ToString() && none.Count == 0
              && h.Months[0].Day == 100 + 5 * 30, "deploy failure pages: the month list holds the last " + DeployCatalogue.MonthsMost + " months, newest first");
        // a bill adds its month to the list and clears the month's counts
        var f2 = new DeployFile { Seed = 8 };
        Firm firm2 = DepFirm(FirmKind.Consultancy, 500);
        DeployInput in2 = DepInput(DepProduct(1, features: 20), firm2, DepStrong());
        Deployment d2 = DepSigned(f2, in2, DeployCatalogue.BriefOf(1001), DeployForm.Flat, false, false);
        d2.MonthTries = 4;
        d2.MonthHits = 1;
        var notes = new List<DeployNote>();
        for (int day = 101; day <= 135; day++)
        {
            d2.Gave = DeployRules.SupportOf(d2);
            DeployRules.Day(f2, d2, in2, day, 1, notes);
        }
        Check(d2.Months.Count == 1 && d2.Months[0].Tries == 4 && d2.Months[0].Hits == 1 && d2.Months[0].Billed > 0 && d2.Months[0].Day == 130 && d2.MonthTries == 0 && d2.MonthHits == 0,
            "deploy failure pages: each month's bill writes its month with the attacks it met and clears the counts for the next");
    }

    // ---------------------------------------------------------------- the save

    private static void DepFailureSave()
    {
        var f = new DeployFile { Seed = 9, NextId = 5 };
        Deployment d = DepAtWork(3, DeployCatalogue.BriefOf(1007), DeployClass.Listed);
        d.Attempts = 7;
        d.Repelled = 3;
        d.Incidents = 4;
        d.Contained = 1;
        d.Loss = 8765432109L;
        d.Claims = 2;
        d.CallBy = 211;
        d.Claim = 17;
        d.CallLoss = 4321098765L;
        d.MonthTries = 5;
        d.MonthHits = 2;
        d.AddMonth(new DeployMonth { Day = 130, Average = 710, Billed = 123456789012L, Tries = 6, Hits = 1 });
        d.AddMonth(new DeployMonth { Day = 160, Average = 905, Billed = 777, Tries = 0, Hits = 0 });
        f.Deals.Add(d);
        Deployment e = DepAtWork(4, DeployCatalogue.BriefOf(1101), DeployClass.Department);
        f.Deals.Add(e);
        string text = DeployStore.Write(f);
        DeployFile back = DeployStore.Read(text, out _);
        Deployment x = back.DealOf(3), y = back.DealOf(4);
        Check(x != null && y != null && x.CallLoss == d.CallLoss && x.MonthTries == 5 && x.MonthHits == 2 && x.Months.Count == 2 && x.Months[0].Billed == 123456789012L && x.Months[0].Hits == 1 && x.Months[1].Average == 905
              && x.Months[1].Day == 160 && y.Months.Count == 0 && x.CallBy == 211 && x.Claim == 17 && x.Claims == 2 && DeployStore.Write(back) == text,
            "deploy failure save: the attacks, the loss, the call, the suit and every month of a deal come back from the save, and the file writes the same text again");
        // a save from before the failure side has none of it and loads with defaults; a month with no deal is dropped
        int mAt = text.IndexOf("~m:", StringComparison.Ordinal);
        string without = mAt > 0 ? text.Substring(0, mAt) : text;
        DeployFile noMonths = DeployStore.Read(without, out _);
        DeployFile dropped = DeployStore.Read(text.Replace("m:3|130|", "m:99|130|"), out _);
        Check(mAt > 0 && text.Contains("m:3|130|") && noMonths.Deals.Count == 2 && noMonths.DealOf(3).Months.Count == 0 && noMonths.DealOf(3).Attempts == 7 && dropped.DealOf(3) != null && dropped.DealOf(3).Months.Count == 1
              && dropped.DealOf(3).Months[0].Day == 160,
            "deploy failure save: a save from before the month list loads with no months, and a month for a deal that is gone is dropped");
        // a record from before the three new fields loads with them at their defaults
        int firstRecord = text.IndexOf("d:", StringComparison.Ordinal) + 2;
        string record = text.Substring(firstRecord, text.IndexOf(';', firstRecord) - firstRecord);
        string[] fields = record.Split('|');
        string cut = text.Substring(0, firstRecord) + string.Join("|", fields.Take(fields.Length - 3)) + ";";
        DeployFile older = DeployStore.Read(cut, out _);
        Check(older.Deals.Count == 1 && older.Deals[0].Id == 3 && older.Deals[0].CallLoss == 0 && older.Deals[0].MonthTries == 0 && older.Deals[0].MonthHits == 0 && older.Deals[0].Loss == d.Loss,
            "deploy failure save: a deal written before the call's loss and the month's counts were added loads with them at nothing");
    }

    // ---------------------------------------------------------------- check 13: the day's cost

    private static void DepFailureTiming()
    {
        SectorFile world = SectorFresh(7);
        var f = new DeployFile { Seed = 61 };
        var inputs = new List<DeployInput>();
        for (int i = 0; i < 48; i++)
        {
            var firm = new Firm { Place = "f~" + (i % 4), Kind = (int)FirmKind.Consultancy, Reputation = 600, Name = "Firm " + i % 4 };
            Product p = DepProduct(100 + i, ProductKind.Saas, Segment.Enterprise, 14 + i % 8, i % 3, "f~" + (i % 4));
            p.LastRelease = 1;
            inputs.Add(DepInput(p, firm, DepStrong(), 2));
        }
        var briefs = DeployCatalogue.Briefs.Where(b => b.Class == DeployClass.Listed).ToArray();
        for (int i = 0; i < DeployCatalogue.Most; i++)
        {
            DeployBrief b = briefs[i % briefs.Length];
            DeployInput input = inputs[i % inputs.Count];
            Deployment d = DepAtWork(f.Next(), b, DeployClass.Listed, i % 7 == 0, (DeployForm)(i % 3));
            d.Place = input.P.Place;
            d.ProductId = input.P.Id;
            d.Size = 1;
            d.Start = 1;
            d.End = 2000;
            d.Client = ClientFilter.Pool(b.Trade)[0].Id;
            d.LastBilled = 1;
            f.Deals.Add(d);
        }
        var notes = new List<DeployNote>();
        var own = new List<DeployOwn>();
        var byProduct = inputs.ToDictionary(i => i.P.Id);
        // one warm-up year, then the measured one
        for (int pass = 0; pass < 2; pass++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int day = 2; day < 367; day++)
            {
                foreach (Deployment d in f.Deals)
                {
                    if (!d.Running)
                    {
                        continue;
                    }
                    DeployInput input = byProduct[d.ProductId];
                    d.Gave = DeployRules.SupportOf(d);
                    DeployRules.Day(f, d, input, day + pass * 365, 1, notes);
                    if (d.Running)
                    {
                        DeployRules.Hacks(f, d, DeployCatalogue.BriefOf(d.Brief), input.Marks, 3000000000L, input.Firm, day + pass * 365, notes);
                    }
                }
                DeployRules.Calls(f, day + pass * 365, notes);
                DeployRules.Offers(f, inputs, own, day + pass * 365, 0, notes, world);
                DeployRules.Lapse(f, day + pass * 365, notes, world);
                DeployRules.RivalNews(world, day + pass * 365, out DeployRivalNews _);
                notes.Clear();
            }
            double perDay = watch.Elapsed.TotalMilliseconds / 365;
            if (pass == 1)
            {
                Check(perDay < 2.0, "deploy timing: " + DeployCatalogue.Most + " deals and " + world.Rivals.Count + " rival products with attacks, calls, offers and news cost " + perDay.ToString("0.000") + " ms a game day over a year (under 2)");
            }
        }
        DepLateSave(world, briefs, notes, own);
    }

    // The late save: forty firms of sixteen products, each firm with its sixteen deals at work and some that ended within the month. The file is bound firm by firm, so it holds some 960 records,
    // and one day of the rules over it must stay a small part of the day's frame.
    private static void DepLateSave(SectorFile world, DeployBrief[] briefs, List<DeployNote> notes, List<DeployOwn> own)
    {
        var f = new DeployFile { Seed = 62 };
        var inputs = new List<DeployInput>();
        for (int i = 0; i < 640; i++)
        {
            var firm = new Firm { Place = "Harbour%20Road~" + (i % 40), Kind = (int)FirmKind.Consultancy, Reputation = 900, Name = "Firm " + i % 40 };
            Product p = DepProduct(1000 + i, ProductKind.Saas, Segment.Enterprise, 14 + i % 8, i % 3, "Harbour%20Road~" + (i % 40));
            p.LastRelease = 1;
            inputs.Add(DepInput(p, firm, DepStrong(), 4));
        }
        for (int i = 0; i < 960; i++)
        {
            DeployBrief b = briefs[i % briefs.Length];
            DeployInput input = inputs[i % inputs.Count];
            Deployment d = DepAtWork(f.Next(), b, DeployClass.Listed, i % 7 == 0, (DeployForm)(i % 3));
            d.Place = "Harbour%20Road~" + (i % 40);   // a string of its own, as a save read back gives
            d.ProductId = input.P.Id;
            d.Size = 1;
            d.Start = 1;
            d.End = 4000;
            d.Client = ClientFilter.Pool(b.Trade)[0].Id;
            d.LastBilled = 1;
            if (i >= 640)
            {
                d.Stage = (int)DeployStage.Ended;
                d.Closed = 1;
            }
            f.Deals.Add(d);
        }
        var byProduct = inputs.ToDictionary(i => i.P.Id);
        double best = double.MaxValue;
        for (int day = 2; day < 62; day++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                if (d.Running)
                {
                    d.Gave = DeployRules.SupportOf(d);
                    DeployRules.Day(f, d, byProduct[d.ProductId], day, 1, notes);
                }
            }
            DeployRules.Offers(f, inputs, own, day, 0, notes, world);
            DeployRules.Lapse(f, day, notes, world);
            best = day > 20 ? Math.Min(best, watch.Elapsed.TotalMilliseconds) : best;   // the machine runs other things: the quickest of forty days is what the work takes
            notes.Clear();
        }
        Check(best < 4.0, "deploy timing: a late save of 40 firms, 640 products and " + f.Deals.Count + " records works a day in " + best.ToString("0.000") + " ms");
    }

    // ---------------------------------------------------------------- the sources

    private static void DepFailureSources()
    {
        Dictionary<string, string> en = LocaleFile("en");
        string failure = ModSource(@"Tech\TechDirector.Deploy.Failure.cs"), director = ModSource(@"Tech\TechDirector.Deploy.cs"), links = ModSource(@"Wiring\Wiring.DeployLinks.cs"),
            techLinks = ModSource(@"Wiring\TechLinks.cs"), bridges = ModSource(@"Tech\TechBridges.cs"), claims = ModSource(@"Justice\TechClaims.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"),
            guide = string.Concat(DepSourceFiles(@"Tech\Deploy", "DeployGuide.cs")), hacks = string.Concat(DepSourceFiles(@"Tech\Deploy", "DeployRules.Hacks.cs")), effects = ModSource(@"Tech\TechDirector.Deploy.Effects.cs"),
            app = string.Concat(DepSourceFiles(@"Tech\Deploy", "TechApp.Deploy.cs")), live = ModSource(@"Ui\Tech\TechLive.Deploy.cs");
        // the rules draw nothing from the game and touch no clock; the attacks are drawn in the day, before the offers
        Check(!hacks.Contains("UnityEngine") && !Regex.IsMatch(hacks, @"(?<!Tech)Random\.") && !hacks.Contains("DateTime") && hacks.Contains("TechRandom.Mille(f.Seed, d.Id, day, StreamCut)") && hacks.Contains("TechRandom.Mille(f.Seed, d.Id, d.Incidents, StreamClaim)"),
            "deploy failure sources: every roll of the failure rules is the file's seed with the deal, the day or the incident, and nothing of the game's clock or random");
        int hack = director.IndexOf("DeployRules.Hacks(_deploy, d, brief, input.Marks, covered, input.Firm, day, _deployNotes);", StringComparison.Ordinal), calls = director.IndexOf("DeployRules.Calls(_deploy, day, _deployNotes);", StringComparison.Ordinal),
            offers = director.IndexOf("DeployRules.Offers(_deploy", StringComparison.Ordinal), flush = director.IndexOf("DeployEffect(_deployNotes[i]);", StringComparison.Ordinal);
        Check(hack > 0 && calls > hack && offers > calls && flush > offers, "deploy failure sources: the day draws its attacks, then decides the calls nobody answered, then makes its offers, and only then tells what happened");
        // the suit is filed once: only after the court gave a number, only from the note or the answered call, and the cover is told only then
        int number = failure.IndexOf("if (number <= 0)", StringComparison.Ordinal), set = failure.IndexOf("d.Claim = number;", StringComparison.Ordinal), cover = failure.IndexOf("TechBridges.Claim?.Invoke(firm.Reg", StringComparison.Ordinal);
        Check(number > 0 && set > number && cover > set && Regex.Matches(failure, @"DeployFileClaim\(").Count == 4 && failure.Contains("d.Claims++;") && failure.Contains("DeployFileClaim(d, DeployRules.ClaimSum(d, d.Loss), false, out long whole)"),
            "deploy failure sources: a suit is counted and the liability cover told only once the court has taken it, and only a note, an answered call or the test files one");
        Check(bridges.Contains("public static Func<long, string, string, string, int> ClientClaim;") && bridges.Contains("ClientClaim = null;") && bridges.Contains("ClientWithdraw = null;") && techLinks.Contains("TechBridges.ClientClaim = TechClaims.File;")
              && techLinks.Contains("TechBridges.ClientWithdraw = TechClaims.Withdraw;") && claims.Contains("DebtClaims.Lodge(claim, \"client\")") && claims.Contains("reallife_text_justice_suit_client") && claims.Contains("DebtClaims.Available"),
            "deploy failure sources: a client's suit goes through the investors' route into Justice's own civil suits, and the bridge is cleared with the others");
        string suit = en.TryGetValue("reallife_text_justice_suit_client", out string s) ? s : string.Empty;
        Check(suit.Contains("{client}") && suit.Contains("{amount}") && suit.Contains("{product}") && suit.Contains("{day}") && claims.Contains("{ \"client\"") && claims.Contains("{ \"product\"") && claims.Contains("{ \"amount\"") && claims.Contains("{ \"day\""),
            "deploy failure sources: the suit's own text names the client, the sum, the product and the day to answer by, and the court is given each");
        // the incident call: a second session with the same guards, taken out with the first
        int callbacks = Regex.Matches(links, @"private static (string|SessionOutcome) (Call)?(Blocked|Subject|Apply)\(").Count, tries = Regex.Matches(links, @"catch \(Exception e\)").Count, faults = Regex.Matches(links, @"Fault\(""DeployLinks\.").Count;
        Check(callbacks == 6 && tries >= 7 && faults >= 7 && links.Contains("SessionRegistry.Add(Call());") && links.Contains("SessionRegistry.Remove(CallId);") && Regex.Matches(links, "Delegable = false").Count == 2
              && Regex.Matches(links, "OwnDesk = true").Count == 2 && links.Contains("CallId = \"tech_deploy_call\"") && links.Contains("tech.DeployCallSession(ask.Place, choices, out string key, out string[] pairs)"),
            "deploy failure sources: the incident call is the owner's own desk's session with guarded callbacks, and it comes out of the registry when the part stops");
        Check(app.Contains("_director.DeployCall(id, _useCall") && live.Contains("_d.DeployCall(id, call") && app.Contains("page.CallWaits && !TechBridges.DesksNow()") && live.Contains("page.CallWaits") && app.Contains("reallife_dep_sec_history")
              && live.Contains("reallife_dep_sec_history"), "deploy failure sources: the page answers the call itself when there is no desk, on both interfaces, and both draw the month list");
        // the hack's effects are made before the notice and the loss is booked at an own business
        Check(effects.Contains("n.Kind == DeployRules.NoteHack") && effects.Contains("DeployMood(d, DeployCatalogue.MoodHack);") && effects.Contains("DeployTrust(d, DeployCatalogue.FameHack);") && effects.Contains("DeployBookLoss(d, n.Amount);")
              && !effects.Contains("d.Loss += cents;"), "deploy failure sources: an incident moves the share price and the department's trust, is printed in the paper and booked at an own business, and the loss is counted once");
        // the tests are on the options page and in the feature's entry
        Check(mod.Contains("reallife_dep_test_hack") && mod.Contains("reallife_dep_test_claim") && guide.Contains("reallife_dep_test_hack") && guide.Contains("reallife_dep_test_claim") && failure.Contains("public void TestDeployHack()")
              && failure.Contains("public void TestDeployClaim()"), "deploy failure sources: the two tests of failure are on the options page and in the feature's entry");
        // every text key these files name exists, every {fact} the guide uses has its figure, and the new lines are plain British English
        int missing = 0;
        foreach (string src in new[] { failure, hacks, links, app, live, director, effects, ModSource(@"Tech\Deploy\DeployViews.cs") })
        {
            foreach (Match m in Regex.Matches(src, "\"(reallife_dep_[a-z0-9_]+)\""))
            {
                missing += en.ContainsKey(m.Groups[1].Value) ? 0 : 1;
            }
        }
        Check(missing == 0, "deploy failure sources: every text key of the failure side exists in English (" + missing + " missing)");
        string guideText = en.TryGetValue("reallife_guide_tech_deploy", out string gt) ? gt : string.Empty;
        int noFact = 0;
        foreach (Match m in Regex.Matches(guideText, @"\{(dep_[a-z_0-9]+)\}"))
        {
            noFact += guide.Contains(".Fact(\"" + m.Groups[1].Value + "\"") ? 0 : 1;
        }
        Check(noFact == 0 && guideText.Contains("# When it goes wrong") && guideText.Contains("# The incident call") && guideText.Contains("# Suits") && guideText.Contains("<b>Client incident call</b>")
              && guideText.Contains("<b>Answer the call</b>") && en["reallife_dep_call_title"] == "Client incident call" && en["reallife_dep_button_answer"] == "Answer the call",
            "deploy failure sources: the Guide says what goes wrong, how the call is answered and how suits are met, and every figure it quotes is filled from the catalogue (" + noFact + " without a fact)");
        bool plain = true, fits = true;
        foreach (KeyValuePair<string, string> kv in en.Where(k => new[] { "reallife_dep_note_hack", "reallife_dep_note_contained", "reallife_dep_note_claim", "reallife_dep_note_call_missed", "reallife_dep_call_", "reallife_dep_result_", "reallife_dep_history_",
                     "reallife_dep_now_call", "reallife_dep_test_claim", "reallife_dep_test_hack", "reallife_dep_test_no_client", "reallife_text_justice_suit_client" }.Any(p => k.Key.StartsWith(p, StringComparison.Ordinal))))
        {
            plain &= kv.Value.IndexOf('—') < 0 && kv.Value.IndexOf('–') < 0 && !kv.Value.Contains(" - ") && !kv.Value.Contains("!") && !kv.Value.Contains(";")
                     && (char.IsUpper(kv.Value[0]) || kv.Value[0] == '{');
            fits &= kv.Value.Length <= 240;
        }
        Check(plain && fits, "deploy failure sources: the failure notices, the call and the page lines are plain sentences with no dash, exclamation mark or semicolon, and a notice fits a notification");
        bool stories = true;
        foreach (KeyValuePair<string, string> kv in en.Where(k => k.Key.StartsWith("reallife_dep_story_hack_", StringComparison.Ordinal)))
        {
            stories &= kv.Value.Contains("{client}") && kv.Value.Length <= 80 && !kv.Value.EndsWith(".", StringComparison.Ordinal) && effects.Contains("\"" + kv.Key + "\"");
        }
        Check(stories && en.Keys.Count(k => k.StartsWith("reallife_dep_story_hack_", StringComparison.Ordinal)) == 3, "deploy failure sources: the paper has three headlines for an incident at a client, each short and naming the client");
        // economy: the loss key is still the one booked
        Check(Regex.IsMatch(effects, @"DeployGame\.Loss\(d\.ClientPlace, Level\(cents\)"), "deploy failure sources: an own client's loss is still booked through its own cost key");
    }
}
