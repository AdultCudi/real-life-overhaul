using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using BigAmbitions.Items;
using Buildings.Office.Headquarters;
using Entities;
using Helpers;
using UI;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The one file of the hour watch that touches the game: the wholesale contracts and the import plans of the player, read into the
    /// rules' plain records, and the game's own steps for one record done after a stopped hour, each in a try of its own. Each step is
    /// the game's, in its order: the record's next day moves first (so a fault part way never has it delivered or charged again), then
    /// the goods come by the game's own call; on a Monday the week's counts are turned over, as the game turns them, only where they
    /// were not. An order already stuck when the save was loaded (its day before the day it was loaded on) is not brought: only given a new day, a regular order the game's
    /// next regular day (a Monday) and an urgent one the next delivery hour's (see <see cref="HourRules"/> for why the week decides it).
    /// The weekly limits the game's Monday pass resets are put right for an order that Monday never reached, and a regular order that comes on
    /// another day keeps its standing amounts (<see cref="HoldOtherDay"/>). The weekly limit message the
    /// game sends when a delivery was cut by it is not sent for deliveries brought here: the private statics it reads would need to be
    /// reached by reflection, for a text. Only the player's own records are touched (Going Public's other players' never). The game's pricing
    /// plans are also done here in the hour event, before the game's own step does them, each in a try of its own
    /// (see <see cref="PricePlans"/>). Nothing per frame.
    /// </summary>
    internal static class HourWatchGame
    {
        private static readonly List<DeliveryRecord> Records = new List<DeliveryRecord>(32);
        private static readonly List<DeliveryAction> Steps = new List<DeliveryAction>(32);
        private static readonly List<DeliveryAction> Later = new List<DeliveryAction>(16);   // the import plans' deliveries of orders that are not late: made after the importers' week is cleared
        private static readonly List<DeliveryContract> Contracts = new List<DeliveryContract>(32);   // the list as read: the steps' places point into it
        private static readonly List<ImportPartnership> Plans = new List<ImportPartnership>(16);
        private static readonly List<object> Tried = new List<object>(16);                            // records brought today: never brought twice in a day
        private static readonly Func<int, bool> DropContract = DropContractAt;
        private static readonly Func<int, bool, bool> BringContract = BringContractAt;
        private static readonly Func<int, bool, int> MoveContract = MoveContractAt;
        private static readonly Func<int, bool, int> TurnContract = TurnContractAt;
        private static readonly Func<int, bool> DropPlan = DropPlanAt;
        private static readonly Func<int, bool, bool> BringPlan = BringPlanAt;
        private static readonly Func<int, bool, int> MovePlan = MovePlanAt;
        private static readonly Func<int, bool, int> TurnPlan = TurnPlanAt;
        private static readonly List<PlanRecord> PlanRecords = new List<PlanRecord>(8);
        private static readonly List<PlanAction> PlanSteps = new List<PlanAction>(8);
        private static readonly List<PricingManagerPlan> PricePlanList = new List<PricingManagerPlan>(8);   // the plans as read: the steps' places point into it
        private static readonly Dictionary<string, int> PlanToldDay = new Dictionary<string, int>(8, StringComparer.Ordinal);   // plan id: the day its fault was last written
        private static readonly Func<int, bool> DropPricePlan = DropPricePlanAt;
        private static readonly Func<int, bool> UpdatePricePlan = UpdatePricePlanAt;
        private static readonly Action<int, Exception> FaultedPricePlan = FaultedPricePlanAt;
        private static readonly Action<string> WriteLine = LogLine;
        private static readonly Action<Exception> WriteStack = LogStack;
        private static readonly List<HeldLine> Held = new List<HeldLine>(32);   // the lines of regular orders that come on another day than a Monday, as they stood before the delivery
        private const int ShopsNamed = 3;   // shops of a type the game does not know named in a plan's fault line; the rest are counted
        private static int _triedDay = -1;
        private static int _day;    // the day being looked at: the day a plan's delivery is made due on
        private static int _hour;   // the hour being looked at: the next delivery hour's day an order stuck from before is put on, and a plan's fault line

        /// <summary>True when the game's world is up: the save, the player and the interface, which its deliveries send notices to.</summary>
        internal static bool Ready
        {
            get
            {
                GameManager game = InstanceBehavior<GameManager>.Instance;
                return SaveGameManager.Current != null && game != null && game.playerController != null && InstanceBehavior<UIs>.Instance != null;
            }
        }

        /// <summary>A save has loaded: the records tried belong to another save.</summary>
        internal static void Forget()
        {
            LetGo();   // an hour of this save that stopped in the seconds before it was first seen has left its lines here; lines of a save that is gone are nobody's
            Tried.Clear();
            PlanToldDay.Clear();
            _triedDay = -1;
        }

        // ---- a regular order that comes on another day than a Monday

        private struct HeldLine
        {
            public DeliveryContractItem Line;
            public int Amount, Week;   // its standing amount and the week's count, before the delivery
        }

        /// <summary>
        /// In the hour event of a delivery hour that is no Monday's, before the game's own pass: every line of the player's regular wholesale
        /// orders due today is kept as it stands, for <see cref="LetGo"/> to put back after the pass. Only an order the mod's late lorry or the
        /// game's own repair put on this day is due so; an urgent one is the player's choice and keeps the game's rule. Not saved: the pass ends
        /// in the same tick. A few comparisons a contract, on six mornings of seven.
        /// </summary>
        internal static void HoldOtherDay(GameInstance save, int day, int hour)
        {
            LetGo();   // a pass that stopped part way has left its lines here
            if (!HourRules.OtherDay(day, hour))
            {
                return;
            }
            List<DeliveryContract> all = save.DeliveryContracts;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                DeliveryContract c = all[i];
                if (c != null && c.items != null && c.enabled && !c.isUrgentOrder && c.nextDeliveryDay == day && Mine(save, c.businessAddress))
                {
                    Hold(c);
                }
            }
        }

        private static void Hold(DeliveryContract c)
        {
            for (int k = 0; k < c.items.Count; k++)
            {
                DeliveryContractItem line = c.items[k];
                if (line != null)
                {
                    Held.Add(new HeldLine { Line = line, Amount = HourWatch.Standing != null ? HourWatch.Standing(line) : line.amount, Week = line.amountOrderedThisWeek });
                }
            }
        }

        /// <summary>After the delivery of the lines held: each that came is put back as its Monday's delivery would have left it. The lines put back.</summary>
        internal static int LetGo()
        {
            int back = 0;
            for (int i = 0; i < Held.Count; i++)
            {
                DeliveryContractItem line = Held[i].Line;
                if (HourRules.AsMonday(Held[i].Amount, Held[i].Week, line.amount, line.amountOrderedThisWeek, line.amountOrderedLastWeek, out int standing, out int week, out int last))
                {
                    line.amount = standing;
                    line.amountOrderedThisWeek = week;
                    line.amountOrderedLastWeek = last;
                    back++;
                }
            }
            Held.Clear();
            return back;
        }

        /// <summary>
        /// One look at the lists on the day and hour the clock shows: null or hollow entries taken out, each missed delivery brought (wholesale
        /// first, as the game's pass runs them, then the import plans) or, when its day is before <paramref name="loadDay"/> (the day the save was loaded
        /// on: the order was stuck before it), only given a new day and neither brought nor paid (see <see cref="HourRules"/>); the week's counts turned
        /// over as the rules say. The import plans' deliveries go in the game's own order for a Monday that never ran: the late plans first, then the
        /// importers' week cleared (the game does it at the end of that Monday's pass), then the plans of later days against the empty week.
        /// Returns the deliveries made.
        /// </summary>
        internal static int Mend(GameInstance save, int day, int hour, int loadDay, DeliveryRun wholesale, DeliveryRun imports, out int weekCleared)
        {
            weekCleared = 0;
            _day = day;
            _hour = hour;
            if (_triedDay != day)
            {
                Tried.Clear();
                _triedDay = day;
            }
            ReadContracts(save, day, hour, loadDay);
            HourRules.Run(Steps, DropContract, BringContract, MoveContract, TurnContract, wholesale);
            ReadPlans(save, day, hour, loadDay);
            HourRules.Postpone(Steps, Later);
            HourRules.Run(Steps, DropPlan, BringPlan, MovePlan, TurnPlan, imports);
            Dictionary<Address, List<ItemAmountTarget>> week = save.itemsOrderedThisWeekByImporter;
            if (week != null && HourRules.ClearWeek(day, hour, week.Count, imports.Late > 0))
            {
                weekCleared = week.Count;
                week.Clear();   // the game clears it at the end of its Monday pass (and a plan whose Monday never ran is late): the week's limits start from nothing
            }
            if (Later.Count > 0)
            {
                HourRules.Run(Later, DropPlan, BringPlan, MovePlan, TurnPlan, imports);   // no entry to take out in these: the lists keep their places
                Later.Clear();
            }
            if (imports.Brought > 0)
            {
                AfterImports(imports);
            }
            Contracts.Clear();
            Plans.Clear();
            return wholesale.Brought + imports.Brought;
        }

        // ---- the wholesale contracts

        private static void ReadContracts(GameInstance save, int day, int hour, int loadDay)
        {
            Contracts.Clear();
            Records.Clear();
            List<DeliveryContract> all = save.DeliveryContracts;
            bool deliver = GameContract.WholesaleDeliver.Method != null;   // without the game's per-contract step nothing is brought, but nothing else is lost
            for (int i = 0; all != null && i < all.Count; i++)
            {
                DeliveryContract c = all[i];
                Contracts.Add(c);
                Records.Add(new DeliveryRecord
                {
                    Present = c != null,
                    Sound = c != null && c.items != null,
                    Mine = c != null && Mine(save, c.businessAddress),
                    On = c != null && c.enabled && deliver && !Tried.Contains(c),
                    Urgent = c != null && c.isUrgentOrder,
                    Due = c != null ? c.nextDeliveryDay : 0
                });
            }
            HourRules.Plan(Records, day, hour, loadDay, Steps);
        }

        private static bool DropContractAt(int i)
        {
            List<DeliveryContract> all = SaveGameManager.Current.DeliveryContracts;
            if (all == null || i >= all.Count || !ReferenceEquals(all[i], Contracts[i]))
            {
                return false;
            }
            all.RemoveAt(i);
            return true;
        }

        // BusinessHelper.HandleWholesaleDeliveries' own body for a contract that is due, in its own order. With hold (a late order brought after its
        // Monday's own day) each line's standing amount is put back as it was: on any day but a Monday the game's delivery cuts it to what is left of
        // the week, and the Monday's own delivery would not have. A regular order whose own day was no Monday (a late lorry's Tuesday) is held the
        // same way, with what came counted to last week: no turn of the counts follows for it.
        private static bool BringContractAt(int i, bool hold)
        {
            DeliveryContract c = Contracts[i];
            Tried.Add(c);
            c.nextDeliveryDay = NextDayAfter(c.nextDeliveryDay);   // the next day moves first (a fault part way never has this delivered again), to the one the game's 08:00 pass would have set
            c.enabled = c.repeatingOrder;
            if (!c.HasItemsToDeliver())
            {
                return false;
            }
            int[] standing = hold ? StandingOf(c) : null;
            if (!hold && !c.isUrgentOrder && !HourRules.IsMonday(_day))
            {
                Hold(c);
            }
            try
            {
                if (!Deliver(c))
                {
                    return false;
                }
            }
            finally
            {
                if (standing != null)
                {
                    PutBack(c, standing);
                }
                LetGo();
            }
            c.isUrgentOrder = false;
            return true;
        }

        // The game sets an order's next regular day at the pass that delivers it, at 08:00, so never in the order lock of Sunday evening and Monday morning;
        // brought later it is that day, not the one the lock would give now (a weekly delivery of a repeating order is not lost to it).
        private static int NextDayAfter(int due)
        {
            return HourRules.RegularDayAfter(due, _day, _hour, DeliveryHelper.GetNextDeliveryDay());
        }

        private static int[] StandingOf(DeliveryContract c)
        {
            List<DeliveryContractItem> lines = c.items;
            var standing = new int[lines != null ? lines.Count : 0];
            for (int k = 0; k < standing.Length; k++)
            {
                standing[k] = lines[k] != null ? lines[k].amount : 0;
            }
            return standing;
        }

        private static void PutBack(DeliveryContract c, int[] standing)
        {
            List<DeliveryContractItem> lines = c.items;
            for (int k = 0; lines != null && k < standing.Length && k < lines.Count; k++)
            {
                if (lines[k] != null)
                {
                    lines[k].amount = standing[k];
                }
            }
        }

        // An order stuck from before the load: only its day moves, an urgent one to the next delivery hour's and a regular one to the game's own next
        // regular day (a Monday). It stays urgent or repeating as it was; nothing is brought or paid. Returns the day it was put on.
        private static int MoveContractAt(int i, bool urgent)
        {
            int day = urgent ? HourRules.NextDeliveryDay(_day, _hour) : DeliveryHelper.GetNextDeliveryDay();
            Contracts[i].nextDeliveryDay = day;
            return day;
        }

        private static int TurnContractAt(int i, bool unreached)
        {
            List<DeliveryContractItem> lines = Contracts[i].items;
            int turned = 0;
            for (int k = 0; lines != null && k < lines.Count; k++)
            {
                DeliveryContractItem line = lines[k];
                if (line != null && HourRules.Turned(line.amountOrderedThisWeek, line.amountOrderedLastWeek, unreached, out int last))
                {
                    line.amountOrderedLastWeek = last;
                    line.amountOrderedThisWeek = 0;
                    turned++;
                }
            }
            return turned;
        }

        // The game's own delivery of one contract (it refuses no hour, as its loop does); what it throws comes out as it was thrown.
        private static bool Deliver(DeliveryContract c)
        {
            MethodInfo method = GameContract.WholesaleDeliver.Method;
            if (method == null)
            {
                return false;
            }
            try
            {
                return method.Invoke(null, new object[] { c }) is bool done && done;
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                return false;
            }
        }

        // ---- the import plans

        private static void ReadPlans(GameInstance save, int day, int hour, int loadDay)
        {
            Plans.Clear();
            Records.Clear();
            List<ImportPartnership> all = save.importPartnerships;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                ImportPartnership p = all[i];
                Plans.Add(p);
                Records.Add(new DeliveryRecord
                {
                    Present = p != null,
                    Sound = p != null && p.importAddress != null && p.products != null,   // what the game's own grouping and weekly turn read first
                    Mine = p != null && Mine(save, p.headquartersAddress),
                    On = p != null && p.isActive && !Tried.Contains(p),
                    Urgent = p != null && p.isUrgentOrder,
                    Due = p != null ? p.nextDeliveryDay : 0
                });
            }
            HourRules.Plan(Records, day, hour, loadDay, Steps);
        }

        private static bool DropPlanAt(int i)
        {
            List<ImportPartnership> all = SaveGameManager.Current.importPartnerships;
            if (all == null || i >= all.Count || !ReferenceEquals(all[i], Plans[i]))
            {
                return false;
            }
            all.RemoveAt(i);
            return true;
        }

        // ImportPartnership.DoDeliveries is the game's own and moves the plan's next day first; made due today, it is not put off to tomorrow. Its
        // weekly limit is a clamp of the one delivery against the importers' orders of the week, never a cut of the plan's amounts: nothing to hold.
        private static bool BringPlanAt(int i, bool hold)
        {
            ImportPartnership p = Plans[i];
            Tried.Add(p);
            int next = NextDayAfter(p.nextDeliveryDay);   // the day the game's pass at its own delivery hour would have set
            int now = DeliveryHelper.GetNextDeliveryDay();   // what its own step sets now, in the order lock a week on
            p.nextDeliveryDay = _day;
            try
            {
                return p.DoDeliveries();
            }
            finally
            {
                if (p.isActive && p.nextDeliveryDay == now)
                {
                    p.nextDeliveryDay = next;   // (a day set otherwise, the day after for an urgent plan the money did not cover, is left)
                }
            }
        }

        // An import plan stuck from before the load: only its day moves, as the contract's does.
        private static int MovePlanAt(int i, bool urgent)
        {
            int day = urgent ? HourRules.NextDeliveryDay(_day, _hour) : DeliveryHelper.GetNextDeliveryDay();
            Plans[i].nextDeliveryDay = day;
            return day;
        }

        private static int TurnPlanAt(int i, bool unreached)
        {
            List<ImportProduct> goods = Plans[i].products;
            int turned = 0;
            for (int k = 0; goods != null && k < goods.Count; k++)
            {
                ImportProduct product = goods[k];
                if (product != null && HourRules.Turned(product.amountOrderedThisWeek, product.amountOrderedLastWeek, unreached, out int last))
                {
                    product.amountOrderedLastWeek = last;
                    product.amountOrderedThisWeek = 0;
                    turned++;
                }
            }
            return turned;
        }

        // What the game's import pass does once its plans have been done: its arrival notice (which also puts its count of shipments back
        // to nothing, so the next morning's does not count these) and the warehouses' stock read again.
        private static void AfterImports(DeliveryRun imports)
        {
            try
            {
                MethodInfo notify = GameContract.ImportNotify.Method;
                if (notify != null)
                {
                    try
                    {
                        notify.Invoke(null, null);
                    }
                    catch (TargetInvocationException e) when (e.InnerException != null)
                    {
                        ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                    }
                }
                GameEvent.Invoke("ba:gameevent_itemcargochanged");
                GameManager game = InstanceBehavior<GameManager>.Instance;
                if (game != null)
                {
                    game.shouldUpdateAfterDeliveries = true;
                }
            }
            catch (Exception e)
            {
                imports.After ??= e;   // the step's, not a plan's: the log says so
            }
        }

        // ---- the pricing plans

        /// <summary>
        /// The game's pricing plans in the hour event, before its own hourly step (PricingManagerHelper.RunHourly, just before its deliveries) reaches
        /// them: a null entry is taken out (the game's loop stops on it every hour), and each plan of the player's that has a manager and is due is updated
        /// by its own RunUpdate in a try of its own. RunUpdate moves the plan's next update first, so the game's step finds the plan not due, whether this
        /// went well or threw: a fault in one plan (a shop of a business type the game does not know) no longer ends the hour before its deliveries.
        /// A plan not due, one without a manager and another player's are not touched. A fault is written once a plan a day. The caller skips a guest.
        /// </summary>
        internal static void PricePlans(GameInstance save, int day, int hour, DeliveryRun into)
        {
            List<PricingManagerPlan> all = save.pricingManagerPlans;
            if (all == null || all.Count == 0)
            {
                return;
            }
            _day = day;
            _hour = hour;
            PricePlanList.Clear();
            PlanRecords.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                PricingManagerPlan p = all[i];
                PricePlanList.Add(p);
                bool assigned = p != null && !string.IsNullOrEmpty(p.assignedEmployeeId);
                bool due = assigned && p.IsUpdateDue();
                PlanRecords.Add(new PlanRecord { Present = p != null, Assigned = assigned, Due = due, Mine = due && Mine(save, p.headquartersAddress) });
            }
            HourRules.PlanPricing(PlanRecords, PlanSteps);
            if (PlanSteps.Count > 0)
            {
                HourRules.RunPricing(PlanSteps, DropPricePlan, UpdatePricePlan, FaultedPricePlan, into);
            }
            PricePlanList.Clear();
        }

        private static bool DropPricePlanAt(int i)
        {
            List<PricingManagerPlan> all = SaveGameManager.Current.pricingManagerPlans;
            if (all == null || i >= all.Count || !ReferenceEquals(all[i], PricePlanList[i]))
            {
                return false;
            }
            all.RemoveAt(i);
            return true;
        }

        private static bool UpdatePricePlanAt(int i)
        {
            PricePlanList[i].RunUpdate();   // its next update moves first: the game's own step finds it not due, whether this goes well or throws
            return true;
        }

        // A plan whose update threw, once a plan a day: the line (district, headquarters, the shops the game cannot place) and the stack, which always reaches the log.
        private static void FaultedPricePlanAt(int i, Exception e)
        {
            PricingManagerPlan p = PricePlanList[i];
            string id = p.id ?? string.Empty;
            if (!HourRules.TellPlan(PlanToldDay.TryGetValue(id, out int was) ? was : -1, _day))
            {
                return;
            }
            PlanToldDay[id] = _day;
            GameInstance save = SaveGameManager.Current;
            string district = p.supervisedNeighborhood;
            HourRules.TellPricing(e, _day, _hour, district ?? "an unknown district", PlaceText(p.headquartersAddress),
                () => save != null ? UnshoppableShops(save, district) : "none found", WriteLine, WriteStack);
        }

        private static void LogLine(string text)
        {
            HourWatch.Logger?.Warn(text);
        }

        private static void LogStack(Exception e)
        {
            HourWatch.Logger?.Error(e);
        }

        private static string PlaceText(Address place)
        {
            return place != null ? place.streetNumber + " " + place.streetName : "an unknown place";
        }

        // The shops the game's plan reads that it cannot place, by what throws in it: a business type the game does not know (BusinessTypeHelper.GetData
        // answers none, and the plan's HasTag on it is an error: the player's own anywhere, another's in the plan's district) or no building at the
        // address (the plan's Neighborhood is an error: any shop that shows prices). Their address and what is wrong, the first few.
        private static string UnshoppableShops(GameInstance save, string district)
        {
            List<BuildingRegistration> all = save.BuildingRegistrations;
            var text = new StringBuilder(200);
            int found = 0;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration r = all[i];
                if (r == null || r.retailPrices == null)
                {
                    continue;
                }
                bool noBuilding = !GameRegistrations.Found(r);
                bool unknown = BusinessTypeHelper.GetData(r) == null && (r.RentedByPlayer || noBuilding || GameRegistrations.District(r) == district);
                if (!noBuilding && !unknown)
                {
                    continue;
                }
                found++;
                if (found <= ShopsNamed)
                {
                    text.Append(found > 1 ? ", " : string.Empty).Append(r.StreetNumber).Append(' ').Append(r.StreetName).Append(" (")
                        .Append(unknown ? "business type '" + r.businessTypeName + "' unknown" : string.Empty).Append(unknown && noBuilding ? ", " : string.Empty)
                        .Append(noBuilding ? "no building at that address" : string.Empty).Append(')');
                }
            }
            if (found > ShopsNamed)
            {
                text.Append(" and ").Append(found - ShopsNamed).Append(" more");
            }
            return found == 0 ? "none found" : text.ToString();
        }

        // ---- whose a record is

        // The player's own: its business is not another player's in a session. A business the save does not hold is the player's outside a session only.
        private static bool Mine(GameInstance save, Address place)
        {
            if (!GoingPublic.InSession)
            {
                return HourRules.Owned(false, false, false);   // every record is the player's: no scan of the save's businesses for each record every hour
            }
            BuildingRegistration reg = RegistrationAt(save, place);
            return HourRules.Owned(true, reg != null, reg != null && GoingPublic.Foreign(reg));
        }

        // The save's registration of a place, asked quietly: the game's own lookup makes an empty one where it finds none.
        private static BuildingRegistration RegistrationAt(GameInstance save, Address place)
        {
            List<BuildingRegistration> all = save.BuildingRegistrations;
            if (place == null || all == null)
            {
                return null;
            }
            for (int i = 0; i < all.Count; i++)
            {
                BuildingRegistration r = all[i];
                if (r != null && r.StreetNumber == place.streetNumber && string.Equals(r.StreetName, place.streetName, StringComparison.Ordinal))
                {
                    return r;
                }
            }
            return null;
        }
    }
}
