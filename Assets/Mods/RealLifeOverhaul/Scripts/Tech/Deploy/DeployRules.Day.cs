using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The day part of the deployments' rules: the support a deal asks of the engineers, its result, its bills, its pilot month, its end and its renewal. Game-free.</summary>
    public static partial class DeployRules
    {
        /// <summary>
        /// One day of a deal at work: its result from the marks now, the drift and the shortfall, the floor, the pilot month's verdict, a month's
        /// bill, the term's end and the renewal offered in its last
        /// month. <paramref name="input"/> is the deal's product as a client sees it today, or null when the product is gone (the deal then ends quietly).
        /// </summary>
        public static void Day(DeployFile f, Deployment d, DeployInput input, int day, int cycle, List<DeployNote> notes)
        {
            if (!d.Running)
            {
                return;
            }
            DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
            Product p = input != null ? input.P : null;
            Firm firm = input != null ? input.Firm : null;
            if (b == null || p == null || firm == null)
            {
                Close(d, DeployStage.Ended, day);
                DeclineRenewals(f, d.Id, day);
                return;
            }
            if (p.Stage == 2 && (d.Told & Deployment.ToldWinding) == 0)
            {
                d.Told |= Deployment.ToldWinding;
                d.End = Math.Min(d.End, day + FirmsCatalogue.MonthDays);   // a withdrawn product's deals wind down within a month, with no claim
                notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteWinding, Day = day });
            }
            if (d.Gave >= 0)
            {
                int need = SupportOf(d);
                if (d.Gave < need)
                {
                    d.Short = Math.Min(DeployCatalogue.ShortMost, d.Short + 1);
                    if ((d.Told & Deployment.ToldShort) == 0 && d.Short >= 3)
                    {
                        d.Told |= Deployment.ToldShort;
                        notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteShort, Amount = need - d.Gave, Day = day });
                    }
                }
                else
                {
                    d.Short = 0;
                    d.Told &= ~Deployment.ToldShort;
                }
            }
            d.Perf0 = Perf0(input.Marks, b);
            d.Perf = PerfOf(d.Perf0, Drift(p, d, day), d.Short);
            d.Uplift = UpliftOf(b, d.Perf);
            d.PerfSum += d.Perf;
            d.PerfDays++;
            d.MonthSum += d.Perf;
            d.MonthDays++;
            d.Weak = d.Perf < DeployCatalogue.FloorPerf ? d.Weak + 1 : 0;
            if (d.Weak >= DeployCatalogue.FloorDays)
            {
                firm.Reputation = Clamp(firm.Reputation + DeployCatalogue.CancelReputation, 0, 1000);
                Close(d, DeployStage.Cancelled, day);
                DeclineRenewals(f, d.Id, day);
                notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteCancelled, Day = day });
                long claim = CancelClaim(f, d);   // a client that lost money through the product may sue as it leaves
                if (claim > 0)
                {
                    notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteClaim, Amount = claim, Day = day });
                }
                return;
            }
            if (d.Stage == (int)DeployStage.Pilot && day >= d.Start + FirmsCatalogue.MonthDays)
            {
                if (d.Average >= DeployCatalogue.PilotKeep)
                {
                    d.Stage = (int)DeployStage.Active;
                    notes?.Add(new DeployNote { Deal = d.Id, Kind = NotePilotKept, Day = day });
                }
                else
                {
                    d.Told |= Deployment.ToldPilotLeft;
                    if (d.Form != (int)DeployForm.Flat && d.Bills == 0)
                    {
                        Bill(d, b, cycle, day, firm, notes);   // paid in arrears, the pilot month is still billed at its half; a flat licence was billed at the table
                    }
                    Close(d, DeployStage.Ended, day);   // the client leaves after the month: no penalty and no claim
                    DeclineRenewals(f, d.Id, day);
                    notes?.Add(new DeployNote { Deal = d.Id, Kind = NotePilotLeft, Day = day });
                    return;
                }
            }
            bool flat = d.Form == (int)DeployForm.Flat;
            if (day - d.LastBilled >= FirmsCatalogue.MonthDays && (!flat || day < d.End))
            {
                Bill(d, b, cycle, day, firm, notes);
            }
            if (day >= d.End)
            {
                Close(d, DeployStage.Ended, day);
                notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteEnded, Day = day });
                return;
            }
            if (d.Stage == (int)DeployStage.Active && (d.Told & Deployment.ToldRenewal) == 0 && day >= d.End - FirmsCatalogue.MonthDays && d.Average >= DeployCatalogue.RenewalLeast
                && Kept(f, d.Place) < DeployCatalogue.Most * 2)
            {
                d.Told |= Deployment.ToldRenewal;
                Deployment again = Renewal(f, d, input, b, day);
                notes?.Add(new DeployNote { Deal = again.Id, Kind = NoteRenewal, Day = day });
            }
        }

        // A bill: a month's pay by the form (half in the pilot month), owed from the day it is sent for the client's lag; the month's result moves the firm's name. With days given
        // (0 to a month) it is the pay for that many days of the month only: the last days of a deal a renewal replaces, or the part of a new licence its predecessor has paid for.
        internal static void Bill(Deployment d, DeployBrief b, int cycle, int day, Firm firm, List<DeployNote> notes = null, int days = -1)
        {
            long pay = NextBill(d, cycle);
            if (days >= 0 && days < FirmsCatalogue.MonthDays)
            {
                pay = pay * days / FirmsCatalogue.MonthDays;
            }
            d.Owed += pay;
            d.PayDay = day + d.Lag;
            d.LastBilled = day;
            d.Bills++;
            if (d.MonthDays > 0)
            {
                d.AddMonth(new DeployMonth { Day = day, Average = (int)(d.MonthSum / d.MonthDays), Billed = pay, Tries = d.MonthTries, Hits = d.MonthHits });   // a month gone by, not the table's bill
                d.MonthTries = 0;
                d.MonthHits = 0;
            }
            if (d.MonthDays > 0 && firm != null)
            {
                int average = (int)(d.MonthSum / d.MonthDays);
                firm.Reputation = Clamp(firm.Reputation + DeployCatalogue.MonthReputation(average), 0, 1000);
                notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteMonth, Amount = average, Day = day });   // the client's side of the month: its share price, the public's trust, the paper
            }
            d.MonthSum = 0;
            d.MonthDays = 0;
        }

        // The renewal offer of a good deal, made in its last month: the same client and brief, a little more, open until the term ends. A little more than the deal pays; for a business of the
        // player's, than the product is worth to it now at the plain price (a deal signed before that was its price may have the income option in it).
        private static Deployment Renewal(DeployFile f, Deployment d, DeployInput input, DeployBrief b, int day)
        {
            DeployMarks marks = input.Marks;
            long worth = d.K == DeployClass.Own ? ValueOf(d.K, d.Size, input.P.Tier, Perf0(marks, b), b) : d.Value;
            var again = new Deployment
            {
                Id = f.Next(), Place = d.Place, ProductId = d.ProductId, Class = d.Class, Size = d.Size, Client = d.Client, ClientPlace = d.ClientPlace, ClientName = d.ClientName,
                Brief = d.Brief, Stage = (int)DeployStage.Offered, Offered = day, OfferEnd = d.End, Lag = d.Lag, Renews = d.Id, Marks0 = marks, Perf0 = Perf0(marks, b),
                Value = worth * (1000 + DeployCatalogue.RenewalMore) / 1000
            };
            again.Perf = again.Perf0;
            again.Uplift = UpliftOf(b, again.Perf);
            f.Deals.Add(again);
            return again;
        }
    }
}
