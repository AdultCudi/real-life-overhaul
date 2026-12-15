using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The failure side of a deal at work: the attacks a client meets each day, how the product holds against them (turned away, contained, got through), what an incident that got through
    /// costs, the call the client waits for and the claim it may bring after it or when it cancels. Seeded, whole numbers only, so every machine decides the same and a reload gives the same answer.
    /// Game-free. COST: a few integer rolls a deal a day.
    /// </summary>
    public static partial class DeployRules
    {
        // What happened to a deal, for the notices (stage 3).
        public const int NoteHack = 12, NoteContained = 13, NoteClaim = 14, NoteCallMissed = 15;

        // What became of a day's attempt.
        public const int HackNone = 0, HackRepelled = 1, HackContained = 2, HackThrough = 3;

        // How the firm answers the client's call: engineers on site, the client's team rung, or waiting for its report. The same numbers the desk session's choices carry.
        public const int CallSite = 0, CallTeam = 1, CallWait = 2;

        private const int StreamAttempt = 111, StreamCut = 112, StreamContain = 113, StreamSeverity = 114, StreamClaim = 115, StreamCancel = 116;

        // ---------------------------------------------------------------- the attacks

        /// <summary>
        /// The chance an attack is made at a client on a day, out of <see cref="DeployCatalogue.AttemptScale"/>: its trade's per mille times how much of it a growth product or a security product
        /// meets (a bank about 4.4 a year at a security product, about 1.1 at a growth one).
        /// </summary>
        public static int AttemptChance(Deployment d, DeployBrief b) =>
            (int)((long)DeployCatalogue.Attempt(d.K, b.Trade) * DeployCatalogue.Exposure[(int)b.Lane] * DeployCatalogue.AttemptScale / 1000000);

        /// <summary>The per mille of attempts the product's security turns away: the security mark's share by the lane, at most 950.</summary>
        public static int Cut(int security, DeployLane lane) => Math.Min(DeployCatalogue.CutMost, Clamp(security, 0, 1000) * DeployCatalogue.CutShare[(int)lane] / 1000);

        /// <summary>
        /// What an incident costs the client, cents: days of the covered base times how bad it was (thousandths), never more than the deal's whole year. A contained one passes
        /// <see cref="DeployCatalogue.ContainedLoss"/> as its severity.
        /// </summary>
        public static long LossOf(long covered, int severity, long value) =>
            Math.Min(Math.Max(0L, value), Math.Max(0L, covered) * DeployCatalogue.LossDays * Math.Max(0, severity) / DeployCatalogue.YearDays / 1000);

        /// <summary>True for a client that can sue: a listed company or a department, and not while the deal winds down for a withdrawn product (that ends with no claim).</summary>
        public static bool CanSue(Deployment d) => d.K != DeployClass.Own && (d.Told & Deployment.ToldWinding) == 0;

        /// <summary>
        /// One day of attacks at a deal at work: whether one is made, whether the product's security turns it away, whether the product contains what got through, and what the rest costs. The
        /// counters, the loss, the firm's name and the call the client waits for are kept on the deal; the notes say what the director is to tell. Returns what became of the day's attempt.
        /// <paramref name="covered"/> is the base of the client's business the product reaches (cents a year).
        /// </summary>
        public static int Hacks(DeployFile f, Deployment d, DeployBrief b, in DeployMarks marks, long covered, Firm firm, int day, List<DeployNote> notes)
        {
            if (!d.Running || b == null || TechRandom.Range(f.Seed, d.Id, day, StreamAttempt, 0, DeployCatalogue.AttemptScale - 1) >= AttemptChance(d, b))
            {
                return HackNone;
            }
            d.Attempts++;
            d.MonthTries++;
            if (TechRandom.Mille(f.Seed, d.Id, day, StreamCut) < Cut(marks.Security, b.Lane))
            {
                d.Repelled++;
                return HackRepelled;
            }
            d.Incidents++;
            if (TechRandom.Mille(f.Seed, d.Id, day, StreamContain) < Contained(marks.Reliability, b.Lane))
            {
                d.Contained++;
                long small = LossOf(covered, DeployCatalogue.ContainedLoss, d.Value);
                d.Loss += small;
                notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteContained, Amount = small, Day = day });
                return HackContained;
            }
            Through(f, d, covered, firm, day, notes);
            return HackThrough;
        }

        /// <summary>
        /// An incident the product did not contain: the loss (days of the covered base at a seeded severity, never more than the deal's year), the firm's name, and the call the client waits for
        /// when it can sue. The counters of the attempt are the caller's. Returns the loss, cents.
        /// </summary>
        public static long Through(DeployFile f, Deployment d, long covered, Firm firm, int day, List<DeployNote> notes)
        {
            int severity = TechRandom.Range(f.Seed, d.Id, day, StreamSeverity, DeployCatalogue.SeverityLeast, DeployCatalogue.SeverityMost);
            long loss = LossOf(covered, severity, d.Value);
            d.Loss += loss;
            d.MonthHits++;
            if (firm != null)
            {
                firm.Reputation = Clamp(firm.Reputation + DeployCatalogue.HackReputation, 0, 1000);
            }
            if (CanSue(d))
            {
                d.CallBy = d.CallBy > 0 ? d.CallBy : day + DeployCatalogue.CallDays;   // an incident while the client already waits for a call is part of the same call
                d.CallLoss += loss;
            }
            notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteHack, Amount = loss, Day = day });
            return loss;
        }

        /// <summary>An incident that got through, made by hand (the test): the attempt and the incident are counted as a day's would be. False for a deal not at work.</summary>
        public static bool Force(DeployFile f, Deployment d, long covered, Firm firm, int day, List<DeployNote> notes)
        {
            if (!d.Running)
            {
                return false;
            }
            d.Attempts++;
            d.MonthTries++;
            d.Incidents++;
            Through(f, d, covered, firm, day, notes);
            return true;
        }

        // ---------------------------------------------------------------- the call and the claim

        /// <summary>The per mille chance a client sues after an incident that got through, with how the firm answered its call (a relief per mille: 1000 for no answer at all).</summary>
        public static int ClaimChance(Deployment d, int relief) =>
            (DeployCatalogue.ClaimBase + (d.Exclusive ? DeployCatalogue.ClaimExclusive : 0) + (d.Form == (int)DeployForm.Share ? DeployCatalogue.ClaimShare : 0)) * Clamp(relief, 0, 1000) / 1000;

        /// <summary>
        /// What a claim asks, cents: the loss, but never more than half the deal's year (all of it for an exclusive deal) and never less than a month of the deal. The same sum for the
        /// claim after an incident and the one when the client cancels.
        /// </summary>
        public static long ClaimSum(Deployment d, long loss)
        {
            long most = d.Exclusive ? d.Value : d.Value / DeployCatalogue.ClaimMostParts, least = d.Value / DeployCatalogue.ClaimLeastParts;
            return Math.Max(least, Math.Min(Math.Max(0L, loss), most));
        }

        /// <summary>The incident the client waits for a call about, if the day is not past its last: the call the player may hold at the desk.</summary>
        public static bool CallOpen(Deployment d, int day) => d.CallBy > 0 && day <= d.CallBy;

        /// <summary>
        /// Travel: how many incident calls still open on <paramref name="today"/> have their last day in the days of a trip
        /// that sets off on <paramref name="fromDay"/> and lasts <paramref name="days"/> (the day it sets off to the day before it is back):
        /// the client would stand unanswered, with the whole claim chance, unless the firm calls before the player goes.
        /// </summary>
        public static int CallsFalling(DeployFile f, int today, int fromDay, int days)
        {
            int count = 0;
            for (int i = 0; f != null && days > 0 && i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                count += CallOpen(d, today) && d.CallBy >= fromDay && d.CallBy < fromDay + days ? 1 : 0;
            }
            return count;
        }

        // The one roll after an incident: the call is over (answered or let go), the client sues or does not. The roll is the incident's own (seeded by the count of incidents), so
        // answering later or sooner never re-draws it. Returns the sum claimed, cents, or 0.
        private static long CallOver(DeployFile f, Deployment d, int relief)
        {
            long loss = d.CallLoss;
            d.CallBy = 0;
            d.CallLoss = 0;
            if (!CanSue(d) || loss <= 0)
            {
                return 0;
            }
            return TechRandom.Mille(f.Seed, d.Id, d.Incidents, StreamClaim) < ClaimChance(d, relief) ? ClaimSum(d, loss) : 0;
        }

        /// <summary>
        /// The firm answers the client's call (an answer is a <see cref="CallSite"/>, <see cref="CallTeam"/> or <see cref="CallWait"/>): the claim chance falls by what the answer relieves, and the
        /// one roll is made. Returns the sum claimed, cents, or 0 for none; false when no call waits.
        /// </summary>
        public static bool Answer(DeployFile f, Deployment d, int answer, int day, out long claim)
        {
            claim = 0;
            if (!CallOpen(d, day))
            {
                return false;
            }
            claim = CallOver(f, d, DeployCatalogue.CallRelief[Clamp(answer, 0, DeployCatalogue.CallRelief.Length - 1)]);
            return true;
        }

        /// <summary>
        /// The calls nobody answered by their last day: the client stands unanswered (no relief), and the one roll is made. A claim is a note with its sum; a call with no claim is told to
        /// the player once. Run each day over every deal, closed ones too.
        /// </summary>
        public static void Calls(DeployFile f, int day, List<DeployNote> notes)
        {
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                if (d.CallBy <= 0 || day <= d.CallBy)
                {
                    continue;
                }
                long claim = CallOver(f, d, 1000);
                notes?.Add(new DeployNote { Deal = d.Id, Kind = claim > 0 ? NoteClaim : NoteCallMissed, Amount = claim, Day = day });
            }
        }

        /// <summary>
        /// The claim a client brings when it cancels a deal that cost it money (a listed company or a department, never with a withdrawn product): a seeded roll, more likely for an exclusive
        /// deal. Returns the sum, cents, or 0.
        /// </summary>
        public static long CancelClaim(DeployFile f, Deployment d)
        {
            if (!CanSue(d) || d.Loss <= 0)
            {
                return 0;
            }
            int chance = d.Exclusive ? DeployCatalogue.CancelClaimExclusive : DeployCatalogue.CancelClaim;
            return TechRandom.Mille(f.Seed, d.Id, d.Claims, StreamCancel) < chance ? ClaimSum(d, d.Loss) : 0;
        }
    }
}
