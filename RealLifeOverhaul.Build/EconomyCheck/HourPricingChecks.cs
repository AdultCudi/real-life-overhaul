using System;
using System.Collections.Generic;
using System.IO;
using RealLifeOverhaul;

// The game's pricing plans in the hour pass (Scripts/Core/HourRules.cs PlanPricing and RunPricing, HourWatchGame.cs PricePlans). The game's own
// hourly step (PricingManagerHelper.RunHourly) runs every hour of the pass just before the wholesale and import deliveries, for each plan that has
// a manager and is due (an update hour of 08:00, every 24 hours, as the game ships it). PricingManagerPlan.RunUpdate moves the plan's next update
// first and works after; a shop whose business type the game does not know (a mod no longer switched on) or whose building the city lacks makes
// that work throw, so the throw comes again at every plan's 08:00, the hour after looks normal, and every delivery of the morning is skipped. The
// watch does the due plans first, each in a try of its own, in the hour event: the game's step then finds them not due. HourWatchChecks.cs has the
// model of the pass these steps are part of.
internal static partial class Program
{
    private static bool HwPlanDue(HwPlan p, int day, int hour)
    {
        return p.NextDay < day || (p.NextDay == day && p.NextHour <= hour);   // TimeHelper.IsInThePast(day, hour) at the start of the hour
    }

    // PricingManagerPlan.RunUpdate: the next update first (GetNextUpdateTime), the work after, which a poison plan cannot do.
    private static void HwRunUpdate(HwWorld w, HwPlan p)
    {
        p.Updates++;
        if (p.PoisonFirst)
        {
            p.Faults++;
            throw new InvalidOperationException("an error before the next update had moved");
        }
        if (p.Every < 24)
        {
            int n = w.Hour + p.Every;
            p.NextDay = w.Day + n / 24;
            p.NextHour = n % 24;
        }
        else
        {
            p.NextDay = w.Day + (w.Hour >= HourRules.DeliveryHour ? 1 : 0);
            p.NextHour = HourRules.DeliveryHour;
        }
        if (p.Poison)
        {
            p.Faults++;
            throw new InvalidOperationException("a shop whose business type the game does not know");
        }
    }

    // PricingManagerHelper.RunHourly: each plan with a manager that is due is updated; a null plan is a NullReferenceException on its first field.
    private static void HwGamePricing(HwWorld w)
    {
        foreach (HwPlan p in w.Plans)
        {
            if (p == null)
            {
                throw new NullReferenceException("a null plan in the game's list");
            }
            if (p.Assigned && HwPlanDue(p, w.Day, w.Hour))
            {
                HwRunUpdate(w, p);
            }
        }
    }

    // HourWatchGame.PricePlans in the hour event: the rules choose, the update is the game's, and a fault is told once a plan a day.
    private static void HwPricingStep(HwWorld w)
    {
        w.PricingRun.Clear();
        if (w.Plans.Count == 0)
        {
            return;
        }
        var snapshot = new List<HwPlan>(w.Plans);
        var records = new List<PlanRecord>();
        foreach (HwPlan p in snapshot)
        {
            bool assigned = p != null && p.Assigned;
            bool due = assigned && HwPlanDue(p, w.Day, w.Hour);
            records.Add(new PlanRecord { Present = p != null, Assigned = assigned, Due = due, Mine = due && p.Mine });
        }
        var steps = new List<PlanAction>();
        HourRules.PlanPricing(records, steps);
        HourRules.RunPricing(steps,
            i =>
            {
                if (i >= w.Plans.Count || !ReferenceEquals(w.Plans[i], snapshot[i]))
                {
                    return false;
                }
                w.Plans.RemoveAt(i);
                return true;
            },
            i =>
            {
                HwRunUpdate(w, snapshot[i]);
                return true;
            },
            (i, e) =>
            {
                HwPlan p = snapshot[i];
                if (!HourRules.TellPlan(w.PlanTold.TryGetValue(p, out int was) ? was : -1, w.Day))
                {
                    return;
                }
                w.PlanTold[p] = w.Day;
                HourRules.TellPricing(e, w.Day, w.Hour, p.Name, "12 Main Street", () => "9 Gun Street (business type 'ba:businesstype_gunstore' unknown)",
                    line =>
                    {
                        w.PlanLines++;
                        w.LastPlanLine = line;
                    },
                    stack => w.PlanStacks++);
            },
            w.PricingRun);
        w.PlanDropLogs += w.PricingRun.Dropped > 0 ? 1 : 0;
    }

    private static HwPlan HwPlanOf(string name, bool poison)
    {
        return new HwPlan { Name = name, Poison = poison, NextDay = 224, NextHour = HourRules.DeliveryHour };
    }

    // The orders every pricing scenario watches: a regular import plan and a regular wholesale contract, both due on Monday 225.
    private static void HwPricedSetup(HwWorld w, params HwPlan[] plans)
    {
        w.Imports.Add(HwOrderOf("JetCargo", 225));
        w.Wholesale.Add(HwOrderOf("Metro", 225));
        foreach (HwPlan p in plans)
        {
            w.Plans.Add(p);
        }
    }

    private static void HwPricing()
    {
        // The report from the pricing side: a plan that throws at its 08:00, every day. The hour after looks normal, and nothing is delivered.
        HwWorld bare = HwWorldAt(224, 0, false, w => HwPricedSetup(w, HwPlanOf("poison", true)));
        HwTo(bare, 227, 12, HwNever, 1);
        Check(HwDelivered(bare) == 0 && bare.Imports[0].Due == 225 && bare.Imports[0].On && bare.Plans[0].Faults == 4,
            "hour watch: a pricing plan whose update throws, every morning at 08:00, ends the game's pass before its deliveries (the plan's next update has moved, so 09:00 looks normal): " + HwDelivered(bare)
            + " deliveries in three days, the plan's day " + bare.Imports[0].Due + " left in the past, " + bare.Plans[0].Faults + " faults");
        HwWorld kept = HwWorldAt(224, 0, true, w => HwPricedSetup(w, HwPlanOf("poison", true)));
        HwTo(kept, 227, 12, HwNever, 1);
        Check(kept.Imports[0].Delivered == 1 && kept.Imports[0].Charged == 1 && kept.Wholesale[0].Delivered == 1 && kept.Wholesale[0].Charged == 1 && kept.Imports[0].Due == 232 && kept.Acts == 0 && kept.Marks.Total == 0,
            "hour watch: with the watch the plan is updated first in the hour event, its error caught, so the game's own step finds it not due and the deliveries of Monday 225 come once each (" + HwDelivered(kept)
            + ") with no stopped hour for the delivery net to find (" + kept.Acts + " acts)");
        Check(kept.PlanLines == 4 && kept.PlanStacks == 4 && kept.LastPlanLine.Contains("poison") && kept.LastPlanLine.Contains("Gun Street") && kept.LastPlanLine.Contains("day 227, hour 08"),
            "hour watch: the plan's fault is written once a day, four days, each with the plan's district, headquarters, the shops the game cannot place, and its stack (" + kept.PlanLines + " lines, " + kept.PlanStacks
            + " stacks): " + kept.LastPlanLine);

        // a plan that throws does not stop the next plan
        HwPlan healthy = HwPlanOf("healthy", false);
        HwWorld two = HwWorldAt(224, 7, true, w => HwPricedSetup(w, HwPlanOf("poison", true), healthy));
        two.Hour = 8;
        HwPricingStep(two);
        Check(healthy.Updates == 1 && healthy.NextDay == 225 && healthy.NextHour == 8 && two.PricingRun.Tried == 2 && two.PricingRun.Brought == 1 && two.PricingRun.Threw == 1 && two.PricingRun.ThrewAt[0] == 0,
            "hour watch: of two plans due at 08:00 the first throws and the second is still updated (" + healthy.Updates + " update, its next at day " + healthy.NextDay + "), the first's place kept");

        // a plan not due, one with no manager and another player's are not touched
        HwPlan future = HwPlanOf("future", false);
        future.NextDay = 230;
        HwPlan unmanaged = HwPlanOf("unmanaged", false);
        unmanaged.Assigned = false;
        HwPlan theirs = HwPlanOf("theirs", false);
        theirs.Mine = false;
        HwWorld idle = HwWorldAt(224, 7, true, w => HwPricedSetup(w, future, unmanaged, theirs));
        idle.Hour = 8;
        HwPricingStep(idle);
        Check(future.Updates == 0 && unmanaged.Updates == 0 && theirs.Updates == 0 && idle.PricingRun.Tried == 0 && future.NextDay == 230 && !idle.PricingRun.Acted,
            "hour watch: a plan that is not due, one without a pricing manager and another player's are not touched by the watch (" + idle.PricingRun.Tried + " tried)");
        HwGamePricing(idle);
        Check(theirs.Updates == 1 && unmanaged.Updates == 0 && future.Updates == 0, "hour watch: the game's own step still does the other player's plan, as it always did");

        // a null plan is taken out and logged, and the game's own step no longer stops on it
        HwPlan beyond = HwPlanOf("beyond", false);
        HwWorld holed = HwWorldAt(224, 7, true, w => HwPricedSetup(w, null, beyond));
        holed.Hour = 8;
        HwPricingStep(holed);
        Check(holed.Plans.Count == 1 && ReferenceEquals(holed.Plans[0], beyond) && holed.PricingRun.Dropped == 1 && holed.PricingRun.DroppedAt[0] == 0 && beyond.Updates == 1 && holed.PlanDropLogs == 1,
            "hour watch: a null pricing plan is taken out of the game's list (" + holed.Plans.Count + " left), its place logged, and the plan after it is updated");
        HwWorld nullBare = HwWorldAt(224, 0, false, w => HwPricedSetup(w, null, HwPlanOf("ok", false)));
        HwTo(nullBare, 227, 12, HwNever, 1);
        Check(HwDelivered(nullBare) == 0, "hour watch: without the watch a null pricing plan stops the game's pass at every hour, before every delivery (" + HwDelivered(nullBare) + " deliveries in three days)");
        HwWorld nullKept = HwWorldAt(224, 0, true, w => HwPricedSetup(w, null, HwPlanOf("ok", false)));
        HwTo(nullKept, 227, 12, HwNever, 1);
        Check(nullKept.Plans.Count == 1 && nullKept.Imports[0].Delivered == 1 && nullKept.Wholesale[0].Delivered == 1 && nullKept.PlanDropLogs == 1,
            "hour watch: with the watch the null plan goes at the first hour and the deliveries come on Monday 225 (" + HwDelivered(nullKept) + "), the removal logged once");

        // once a plan a day, whatever the hours between its updates
        HwPlan busy = HwPlanOf("busy", true);
        busy.Every = 6;
        HwWorld often = HwWorldAt(224, 0, true, w => HwPricedSetup(w, busy));
        HwTo(often, 226, 23, HwNever, 1);
        Check(busy.Faults >= 10 && often.PlanLines == 3 && often.PlanStacks == 3,
            "hour watch: a plan that updates every 6 hours and throws each time (" + busy.Faults + " faults in three days) is written down once a day (" + often.PlanLines + " lines and " + often.PlanStacks + " stacks)");
        Check(HourRules.TellPlan(-1, 224) && !HourRules.TellPlan(224, 224) && HourRules.TellPlan(224, 225), "hour watch: a plan's fault is told when none was told today");

        // a fault before the next update moved: the plan is still due, the game's own step throws as before, and the delivery net brings the day's deliveries
        HwPlan first = HwPlanOf("first", false);
        first.PoisonFirst = true;
        HwWorld left = HwWorldAt(224, 0, true, w => HwPricedSetup(w, first));
        HwTo(left, 225, 12, HwNever, 1);
        Check(first.NextDay == 224 && first.Updates >= 2 && left.Imports[0].Delivered == 1 && left.Wholesale[0].Delivered == 1 && left.Acts == 1 && left.PlanLines == 2,
            "hour watch: a plan that throws before its next update moved stays due and gets one try an hour from the watch, no loop of tries, so the game's own step still throws at it and the delivery net brings the "
            + "Monday's deliveries (" + HwDelivered(left) + ", " + left.Acts + " act); the plan's fault is written once a day (" + left.PlanLines + " lines for two days)");

        // a Going Public guest: the host's game runs the plans; nothing is done here
        HwWorld guest = HwWorldAt(224, 0, true, w =>
        {
            HwPricedSetup(w, HwPlanOf("poison", true));
            w.Guest = true;
        });
        HwTo(guest, 226, 12, HwNever, 1);
        Check(guest.PlanLines == 0 && guest.Plans[0].Updates == 3 && HwDelivered(guest) == 0 && guest.Acts == 0, "hour watch: a Going Public guest's pricing plans are left to the game's own step and the watch writes nothing");

        // the same days twice give the same results
        HwWorld again = HwWorldAt(224, 0, true, w => HwPricedSetup(w, HwPlanOf("poison", true)));
        HwTo(again, 227, 12, HwNever, 1);
        Check(again.PlanLines == kept.PlanLines && again.LastPlanLine == kept.LastPlanLine && HwState(again) == HwState(kept) && again.Plans[0].Updates == kept.Plans[0].Updates,
            "hour watch: the same days give the same plan updates, lines and deliveries (nothing random: the same on every machine of a Going Public session)");

        // the rules on their own
        var records = new List<PlanRecord>
        {
            new PlanRecord { Present = false }, new PlanRecord { Present = true, Mine = true, Assigned = true, Due = true }, new PlanRecord { Present = true, Mine = true, Assigned = true, Due = false },
            new PlanRecord { Present = true, Mine = true, Assigned = false, Due = true }, new PlanRecord { Present = true, Mine = false, Assigned = true, Due = true }
        };
        var steps = new List<PlanAction> { new PlanAction() };
        HourRules.PlanPricing(records, steps);
        Check(steps.Count == 2 && steps[0].Step == PlanStep.Drop && steps[0].Index == 0 && steps[1].Step == PlanStep.Update && steps[1].Index == 1,
            "hour watch: of five plans the rules take out the null one and update the one of the player's that has a manager and is due, and no other (" + steps.Count + " steps)");
        HourRules.PlanPricing(new List<PlanRecord>(), steps);
        Check(steps.Count == 0, "hour watch: no plans is no step");

        // a telling that throws still leaves the stack written
        var written = new List<string>();
        Exception boom = new InvalidOperationException("the plan's own error");
        HourRules.TellPricing(boom, 227, 8, "ba:neighborhood_harlem", "12 Main Street", () => "9 Gun Street", line => written.Add("line:" + line), stack => written.Add("stack:" + stack.Message));
        Check(written.Count == 2 && written[0].StartsWith("line:") && written[0].Contains("ba:neighborhood_harlem") && written[0].Contains("12 Main Street") && written[0].Contains("9 Gun Street")
              && written[0].Contains("day 227, hour 08") && written[1] == "stack:the plan's own error",
            "hour watch: a fault is written as one line (district, headquarters, shops, day and hour) and then its stack");
        written.Clear();
        HourRules.TellPricing(boom, 227, 8, "ba:neighborhood_harlem", "12 Main Street", () => throw new NullReferenceException("a registration without a building"), line => written.Add("line:" + line),
            stack => written.Add("stack:" + stack.Message));
        Check(written.Count == 2 && written[0].Contains("not listed (NullReferenceException)") && written[0].Contains("ba:neighborhood_harlem") && written[1] == "stack:the plan's own error",
            "hour watch: when the shops cannot be listed the line is still written, with the reason, and the stack after it");
        written.Clear();
        HourRules.TellPricing(boom, 227, 8, "d", "p", () => "none found", line => throw new InvalidOperationException("the log line's own writer"), stack => written.Add("stack:" + stack.Message));
        Check(written.Count == 1 && written[0] == "stack:the plan's own error", "hour watch: when the line cannot be written the stack is written all the same");
        written.Clear();
        bool escaped = false;
        try
        {
            HourRules.TellPricing(boom, 227, 8, "d", "p", () => throw new InvalidOperationException("one"), line => throw new InvalidOperationException("two"), stack => throw new InvalidOperationException("three"));
        }
        catch (Exception)
        {
            escaped = true;
        }
        Check(!escaped, "hour watch: whatever the telling's own parts throw is not let out of it");
        HwWorld telling = HwWorldAt(224, 7, true, w => HwPricedSetup(w, HwPlanOf("poison", true), HwPlanOf("after", false)));
        telling.Hour = 8;
        HwPricingStep(telling);
        Check(telling.Plans[1].Updates == 1 && telling.PlanStacks == 1, "hour watch: a plan whose telling is going on does not hold up the next plan's update");

        // the Company director reads a plan's next update having moved, in the hour after: this watch moves it a moment earlier, never otherwise
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(LocalesFolder(), "..", "..", "..", ".."));
        string company = File.ReadAllText(System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts", "Economy", "Company", "CompanyDirector.PricePlans.cs"));
        string game = File.ReadAllText(System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts", "Core", "HourWatchGame.cs"));
        string watch = File.ReadAllText(System.IO.Path.Combine(root, "Assets", "Mods", "RealLifeOverhaul", "Scripts", "Core", "HourWatch.cs"));
        Check(company.Contains("repriced = seen && (f.Day != plan.nextUpdateDay || f.Hour != plan.nextUpdateHour)") && game.Contains("PricePlanList[i].RunUpdate();")
              && !game.Contains("nextUpdateDay =") && !game.Contains("nextUpdateHour ="),
            "hour watch: the company's pricing look still reads a plan's next update having moved, and the watch moves it only through the plan's own RunUpdate, never by hand");
        Check(game.Contains("HourRules.PlanPricing(PlanRecords, PlanSteps);") && game.Contains("HourRules.RunPricing(PlanSteps, DropPricePlan, UpdatePricePlan, FaultedPricePlan, into);")
              && game.Contains("p.IsUpdateDue()") && game.Contains("HourRules.TellPricing(e, _day, _hour,") && game.Contains("GameRegistrations.Found(r)") && game.Contains("GameRegistrations.District(r)")
              && !game.Contains(".Neighborhood"),
            "hour watch: the plans are chosen by the rules, due by the plan's own IsUpdateDue, told by the rules' telling, and the shops the game cannot place are found through GameRegistrations, never a registration's own Neighborhood");
        Check(watch.Contains("HourWatchGame.PricePlans(save, save.Day, save.Hour, _pricing);") && watch.Contains("if (!_pricingOff)") && watch.Contains("_pricingOff = true;")
              && watch.IndexOf("_look.Marks.Open(", StringComparison.Ordinal) is int opened && opened > 0 && watch.IndexOf("if (GoingPublic.IsGuest)", opened, StringComparison.Ordinal) is int asGuest && asGuest > opened
              && watch.IndexOf("PricePlans(save);", StringComparison.Ordinal) > asGuest,
            "hour watch: in the hour event the hour is opened first and then the pricing plans are done, not on a guest, and a fault in reading them switches only that step off");
    }
}
