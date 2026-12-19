using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using Buildings;
using Buildings.Office.Headquarters;
using Entities;
using Helpers;
using Streets;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// Where cold rooms and delivery days meet the game: a building's floor, the money a room costs, the days of the game's own orders from the importers and the
    /// wholesalers (ImportPartnership.nextDeliveryDay, DeliveryContract.nextDeliveryDay) and the amounts of those orders and of the routes' stops. Nothing runs per frame.
    /// </summary>
    internal static partial class LogisticsGame
    {
        public const string ColdPowerKey = "reallife_transaction_cold_power";
        public const string ColdServiceKey = "reallife_transaction_cold_service";
        public const string ColdFitKey = "reallife_transaction_cold_fit";

        /// <summary>A building's floor in square metres; 0 when it is not found.</summary>
        public static int Floor(BuildingRegistration reg)
        {
            Building building = GameRegistrations.BuildingOf(reg);
            return building != null ? Mathf.Max(0, building.totalSqm) : 0;
        }

        /// <summary>The player's cash in whole money.</summary>
        public static long Cash => Save != null ? EndScaleRules.Whole(Save.Money) : 0;

        /// <summary>Pays a cost at a place, booked there under its key; false (nothing paid) when the cash does not cover it.</summary>
        public static bool Pay(BuildingRegistration reg, long cents, string key)
        {
            if (reg == null || cents <= 0)
            {
                return true;
            }
            if (Cash * 100 < cents)
            {
                return false;
            }
            return BizBooks.Book(-(float)cents / 100f, new TransactionInfo(key), null, reg.Address, true, false);
        }

        /// <summary>Books a running cost at a place whether or not the cash covers it, as the game books a bill (a day's electricity of a room).</summary>
        public static void Run(BuildingRegistration reg, long cents, string key)
        {
            if (reg != null && cents > 0)
            {
                BizBooks.Book(-(float)cents / 100f, new TransactionInfo(key), null, reg.Address, true, false);
            }
        }

        /// <summary>The player's own warehouses and factories, into the list.</summary>
        public static void Stores(List<BuildingRegistration> into)
        {
            into.Clear();
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration r = all[i];
                if (r != null && r.RentedByPlayer && GoingPublic.Mine(r) && IsStore(r))
                {
                    into.Add(r);
                }
            }
        }

        // ------------------------------------------------------------------------------------------------- delivery days

        /// <summary>
        /// Writes the next delivery day on the player's repeating orders (an importer's partnership, a wholesaler's contract) whose destination has chosen days
        /// (<paramref name="maskOf"/>, 0 for none chosen): the next chosen day from this time on. A partnership delivers at once to every warehouse its products are
        /// assigned to, so it follows the union of their days. Returns the orders moved.
        /// </summary>
        public static int Retarget(Func<string, int> maskOf, int day, int hour)
        {
            GameInstance s = Save;
            if (s == null)
            {
                return 0;
            }
            int moved = 0;
            List<ImportPartnership> partnerships = s.importPartnerships;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                if (p == null || !p.isActive || !p.isRepeatingOrder || p.products == null)
                {
                    continue;
                }
                int mask = 0;
                for (int k = 0; k < p.products.Count; k++)
                {
                    Address to = p.products[k] != null ? p.products[k].assignedWarehouse : null;
                    mask |= to != null && !to.IsUndefined() ? maskOf(Key(to)) : 0;
                }
                moved += Write(ref p.nextDeliveryDay, mask, day, hour);
            }
            List<DeliveryContract> contracts = s.DeliveryContracts;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (c == null || !c.enabled || !c.repeatingOrder || c.businessAddress == null || c.businessAddress.IsUndefined())
                {
                    continue;
                }
                moved += Write(ref c.nextDeliveryDay, maskOf(Key(c.businessAddress)), day, hour);
            }
            return moved;
        }

        private static int Write(ref int next, int mask, int day, int hour)
        {
            if (mask == 0)
            {
                return 0;
            }
            int want = DeliveryDayRules.Written(mask, next, day, hour);
            if (want < day || want == next)
            {
                return 0;
            }
            next = want;
            return 1;
        }

        /// <summary>Puts the game's own next delivery day (the next Monday) back on the orders to a place, after its days went back to Monday alone.</summary>
        public static int Restore(string destination)
        {
            GameInstance s = Save;
            int moved = 0;
            int monday = DeliveryHelper.GetNextDeliveryDay();
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; p != null && p.isActive && p.isRepeatingOrder && p.products != null && k < p.products.Count; k++)
                {
                    Address to = p.products[k] != null ? p.products[k].assignedWarehouse : null;
                    if (to != null && !to.IsUndefined() && Key(to) == destination)
                    {
                        if (p.nextDeliveryDay != monday)
                        {
                            p.nextDeliveryDay = monday;
                            moved++;
                        }
                        break;
                    }
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (c != null && c.enabled && c.repeatingOrder && c.businessAddress != null && Key(c.businessAddress) == destination && c.nextDeliveryDay != monday)
                {
                    c.nextDeliveryDay = monday;
                    moved++;
                }
            }
            return moved;
        }

        /// <summary>The soonest day the game has an order delivered to a place, by the orders' own dates; -1 when no repeating order goes there.</summary>
        public static int NextOrderDay(string destination)
        {
            GameInstance s = Save;
            int soonest = int.MaxValue, today = Day;
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; p != null && p.isActive && p.isRepeatingOrder && p.products != null && k < p.products.Count; k++)
                {
                    Address to = p.products[k] != null ? p.products[k].assignedWarehouse : null;
                    if (to != null && !to.IsUndefined() && Key(to) == destination)
                    {
                        soonest = Math.Min(soonest, Math.Max(today, p.nextDeliveryDay));
                        break;
                    }
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (c != null && c.enabled && c.repeatingOrder && c.businessAddress != null && Key(c.businessAddress) == destination)
                {
                    soonest = Math.Min(soonest, Math.Max(today, c.nextDeliveryDay));
                }
            }
            return soonest == int.MaxValue ? -1 : soonest;
        }

        /// <summary>The player's repeating orders to a place: importers' products assigned to it and wholesalers' contract items for it.</summary>
        public static int OrdersTo(string destination)
        {
            GameInstance s = Save;
            int n = 0;
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; p != null && p.isActive && p.isRepeatingOrder && p.products != null && k < p.products.Count; k++)
                {
                    Address to = p.products[k] != null ? p.products[k].assignedWarehouse : null;
                    n += to != null && !to.IsUndefined() && Key(to) == destination ? 1 : 0;
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                n += c != null && c.enabled && c.repeatingOrder && c.businessAddress != null && Key(c.businessAddress) == destination && c.items != null ? c.items.Count : 0;
            }
            return n;
        }

        /// <summary>
        /// Lowers the amounts of the player's repeating orders of a product to a place to <paramref name="most"/> a delivery, the importers' (what a partnership buys of it a
        /// delivery, where it is set as an amount and not as a target) and the wholesalers' contracts. Returns the orders lowered.
        /// </summary>
        public static int LowerOrders(string destination, string item, int most)
        {
            GameInstance s = Save;
            int n = 0;
            most = Math.Max(1, most);
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; p != null && p.isActive && p.isRepeatingOrder && p.products != null && k < p.products.Count; k++)
                {
                    ImportProduct product = p.products[k];
                    Address to = product != null ? product.assignedWarehouse : null;
                    if (product != null && product.itemName == item && to != null && !to.IsUndefined() && Key(to) == destination && product.amount > most)
                    {
                        product.amount = most;
                        n++;
                    }
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                if (c == null || !c.enabled || !c.repeatingOrder || c.items == null || c.businessAddress == null || Key(c.businessAddress) != destination)
                {
                    continue;
                }
                for (int k = 0; k < c.items.Count; k++)
                {
                    if (c.items[k] != null && c.items[k].itemName == item && c.items[k].amount > most)
                    {
                        c.items[k].amount = most;
                        n++;
                    }
                }
            }
            return n;
        }

        /// <summary>The player's routes that have a place as a stop, into the list.</summary>
        public static void RoutesTo(string destination, List<LogisticsManagerPlan> into)
        {
            into.Clear();
            List<LogisticsManagerPlan> all = Plans;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                LogisticsManagerPlan plan = all[i];
                if (plan == null || From(plan) == null || plan.destinations == null)
                {
                    continue;
                }
                for (int k = 0; k < plan.destinations.Count; k++)
                {
                    LogisticsManagerPlanDestination d = plan.destinations[k];
                    if (d != null && d.deliveryTargetAddress != null && !d.deliveryTargetAddress.IsUndefined() && Key(d.deliveryTargetAddress) == destination)
                    {
                        into.Add(plan);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Lowers the stock target of a product at a route's stop at a place to <paramref name="most"/> pieces (the route fills a stop up to its target); the
        /// pieces the target came down by is returned, 0 when none was above.
        /// </summary>
        public static int LowerTarget(LogisticsManagerPlan plan, string destination, string item, int most)
        {
            int down = 0;
            for (int k = 0; plan != null && plan.destinations != null && k < plan.destinations.Count; k++)
            {
                LogisticsManagerPlanDestination d = plan.destinations[k];
                if (d == null || d.deliveryTargetAddress == null || d.deliveryTargetAddress.IsUndefined() || Key(d.deliveryTargetAddress) != destination || d.stockTargets == null)
                {
                    continue;
                }
                for (int t = 0; t < d.stockTargets.Count; t++)
                {
                    ItemAmountTarget target = d.stockTargets[t];
                    if (target != null && target.itemName == item && target.targetAmount > most)
                    {
                        down += target.targetAmount - Math.Max(0, most);
                        target.targetAmount = Math.Max(0, most);
                    }
                }
            }
            return down;
        }
    }
}
