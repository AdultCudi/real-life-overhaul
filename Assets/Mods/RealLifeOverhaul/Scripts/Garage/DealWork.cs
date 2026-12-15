using System;
using System.Collections.Generic;
using System.Globalization;
using BAModAPI;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// A work order: the custom shop's choices for a car that does not exist yet, kept in memory while the game's purchase panel is open.
    /// Never saved: a save made with the panel open is a save without an order.
    /// </summary>
    public sealed class DealOrder
    {
        public object Asset;                 // what the panel is buying (the game's showcase car), for telling it from another
        public string Type;                  // the vehicle type name
        public string Name;                  // the car's name as the player reads it
        public CarKind Kind;
        public int CarPrice;                 // the game's price for the car
        public float StandardSeconds = -1f;  // 0 to 100 km/h and top speed as the mod gives a new car of this kind (-1: car tuning is off)
        public float StandardTopKmh = -1f;
        public GarageBuild Build = new GarageBuild();   // what was kept: nothing until the player presses Keep this order
        public int Bill;                     // the shop's price of the kept build
        public bool Kept;
        public readonly HashSet<string> Before = new HashSet<string>();   // the ids of the player's vehicles before the car is bought
    }

    /// <summary>
    /// The owner of the work ordered with a car at the game's dealership: one order at a time, made when the purchase panel opens, kept by
    /// the shop's "Keep this order", and paid and written to the new car's build once the game has made it. The game's own Buy runs untouched
    /// (its price, its car, its showcase animation): this only sees that a new car of the model appeared in the player's save, then pays the work
    /// with the shop's own transaction and writes the build, which the Garage's director puts on the car. No money moves for the work before the
    /// car exists. Every touch of the game's panel is in <see cref="DealWorkGame"/>. COST: nothing per frame; one null comparison every quarter
    /// of a second with no order, and with an order kept a money comparison and, while the panel is open, one pass over the save's vehicle ids.
    /// </summary>
    public static class DealWork
    {
        public static IModLogger Logger;

        private static DealOrder _order;
        private static bool _armed;
        private static float _deadline;
        private static readonly List<string> Ids = new List<string>(256);
        private static readonly List<string> Types = new List<string>(256);

        /// <summary>The order being made or kept for the car on the open panel, or null.</summary>
        public static DealOrder Order => _order;

        public static bool Kept => _order != null && _order.Kept;

        /// <summary>The option and the Garage on, and the Garage not stood down.</summary>
        public static bool Active => Settings.Garage && Settings.GarageOrderWork && GarageDirector.Working;

        /// <summary>The order of this panel's car, made at the first look and kept while the panel stays open on that car.</summary>
        public static DealOrder Prepare(object asset, string type, string name, CarKind kind, int carPrice, float standardSeconds, float standardTopKmh)
        {
            if (_order != null)
            {
                if (ReferenceEquals(_order.Asset, asset))
                {
                    return _order;   // the panel shown again (the city map hides it and gives it back)
                }
                Drop("the panel opened on another car", null);
            }
            _order = new DealOrder
            {
                Asset = asset, Type = type, Name = name, Kind = kind, CarPrice = carPrice, StandardSeconds = standardSeconds, StandardTopKmh = standardTopKmh
            };
            DealWorkGame.Snapshot(_order.Before);
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Garage check (dealership order): the panel opened on " + type + " (" + kind + ", " + carPrice + "); " + _order.Before.Count
                             + " vehicles of the player's in the snapshot: PASS.");
            }
            return _order;
        }

        /// <summary>"Keep this order": the cart is the order, or, with nothing in it, no order. The snapshot of the player's cars is taken afresh.</summary>
        public static void Keep(GarageBuild cart, int bill)
        {
            if (_order == null)
            {
                return;
            }
            bool any = cart != null && !cart.IsStock;
            _order.Build = any ? cart.Copy() : new GarageBuild();
            _order.Bill = any ? bill : 0;
            _order.Kept = any;
            _armed = false;
            DealWorkGame.Snapshot(_order.Before);
            DealWorkGame.Refresh();
            Logger?.Info("Garage: the order for " + _order.Type + " is " + (any ? "kept: [" + _order.Build.Write() + "] for " + bill : "empty, so none") + ".");
        }

        /// <summary>
        /// Ends the order and gives the showcase and the panel back: its list closed, the look taken off the car, the Buy button free again.
        /// <paramref name="noticeKey"/>: what the player is told, or null.
        /// </summary>
        public static void Drop(string why, string noticeKey)
        {
            if (_order == null)
            {
                return;
            }
            DealOrder order = _order;
            _order = null;
            _armed = false;
            try
            {
                GarageShop shop = GarageDirector.Instance != null ? GarageDirector.Instance.Shop : null;
                if (shop != null && shop.IsOrder)
                {
                    shop.Close(false);
                }
            }
            catch (Exception e)
            {
                Logger?.Warn("Garage: the order's list could not be closed cleanly. " + e);
            }
            DealWorkGame.Release();
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Garage check (dealership order): the order for " + order.Type + (order.Kept ? " [" + order.Build.Write() + "]" : string.Empty) + " ended without work (" + why
                             + "): PASS.");
            }
            if (noticeKey != null)
            {
                Notifications.Show(NotificationType.Warning, noticeKey, null, 8f);
            }
        }

        /// <summary>The player pressed Buy with an order kept: the next ticks look for the new car. Called after the game's own Buy has run.</summary>
        public static void Arm()
        {
            if (_order == null || !_order.Kept || !Active)
            {
                return;
            }
            _armed = true;
            _deadline = Time.unscaledTime + DealWorkRules.WaitSeconds;
        }

        /// <summary>
        /// Every quarter of a second from the Garage's director: an order closes with its panel, a kept one holds the Buy button while the money
        /// is short and finds the new car once Buy was pressed.
        /// </summary>
        public static void Tick(GameManager gm)
        {
            if (_order == null)
            {
                return;
            }
            try
            {
                if (!Active)
                {
                    Drop("the option or the Garage was switched off", null);
                    return;
                }
                if (!DealWorkGame.Showing(_order.Asset))
                {
                    Drop("the purchase panel was closed", null);
                    return;
                }
                if (_armed)
                {
                    Await();
                    return;
                }
                if (_order.Kept)
                {
                    DealWorkGame.Snapshot(_order.Before);   // a car that arrived while the panel is open is not the car bought
                    DealWorkGame.Hold(DealWorkRules.Verdict(true, true, DealWorkGame.Delivery(), DealWorkGame.Money(), _order.CarPrice, _order.Bill) == DealVerdict.Cash);
                }
                DealWorkGame.Watch(_order);
            }
            catch (Exception e)
            {
                Logger?.Warn("Garage: the dealership order was dropped after something unexpected. " + e);
                Drop("a fault", null);
            }
        }

        private static void Await()
        {
            DealWorkGame.Instances(Ids, Types);
            int at = DealWorkRules.NewCar(_order.Before, Ids, Types, _order.Type, out int count);
            if (at >= 0)
            {
                HandOver(Ids[at]);
            }
            else if (at == -2)
            {
                Notifications.Show(NotificationType.Warning, "reallife_dealwork_two_cars", null, 9f);
                Logger?.Info("Garage check (dealership order): " + count + " new cars of " + _order.Type + " at once, so no work was fitted: PASS.");
                End();
            }
            else if (Time.unscaledTime >= _deadline)
            {
                _armed = false;   // the game refused (a car in the way, or no money): the panel is open and the order stays
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Garage check (dealership order): the game made no car of " + _order.Type + " in " + DealWorkRules.WaitSeconds + " s, so nothing was paid: PASS.");
                }
            }
        }

        // The game has made the car: the work is paid with the shop's own transaction and written to the car's build, and the director puts it on.
        private static void HandOver(string vehicleId)
        {
            DealOrder order = _order;
            int bill = order.Bill;
            if (bill <= 0 || !Crime.Pay(bill, "reallife_transaction_garage"))
            {
                Notifications.Show(NotificationType.Warning, "reallife_dealwork_not_paid", null, 9f);
                Logger?.Info("Garage check (dealership order): " + order.Type + " " + vehicleId + " was bought, the work (" + bill + ") could not be paid, so it was not ordered: PASS.");
                End();
                return;
            }
            GarageBuild build = order.Build.Copy();
            build.Spent = bill;   // as the shop's Pay keeps it: the car sells on at the shop's half
            GarageState.Set(vehicleId, build);
            GarageDirector.WalkNow();
            if (Meta.Dev.Verbose)
            {
                CarKind made = DealWorkGame.KindOfCar(vehicleId);
                Logger?.Info("Garage check (dealership order): " + order.Type + " bought, " + Ids.Count + " vehicles in the save, car " + vehicleId + " is the one new one; paid " + bill
                             + "; build [" + build.Write() + "] written; kind ordered " + order.Kind + ", kind of the car " + (made == CarKind.Untouched ? "not seen yet" : made.ToString())
                             + (made != CarKind.Untouched && made != order.Kind ? " (the price paid is the price shown)" : string.Empty) + ": PASS.");
            }
            var data = new Dictionary<string, string>(2) { { "car", order.Name }, { "amount", GarageText.Money(bill) } };
            End();
            Notifications.Show(NotificationType.Success, "reallife_dealwork_done", data, 9f);
        }

        // The order is over, paid or given up: the look comes off the showcase and the panel is the game's again.
        private static void End()
        {
            DealOrder order = _order;
            _order = null;
            _armed = false;
            if (order != null)
            {
                try
                {
                    GarageShop shop = GarageDirector.Instance != null ? GarageDirector.Instance.Shop : null;
                    if (shop != null && shop.IsOrder)
                    {
                        shop.Close(false);
                    }
                }
                catch (Exception e)
                {
                    Logger?.Warn("Garage: the order's list could not be closed cleanly. " + e);
                }
            }
            DealWorkGame.Release();
        }

        /// <summary>The words of the Custom work button on the panel: "Custom work", and with an order kept, what it comes to.</summary>
        public static string ButtonWords()
        {
            return _order != null && _order.Kept ? GarageText.T("reallife_dealwork_button_kept", "amount", GarageText.Money(_order.Bill)) : GarageText.T("reallife_dealwork_button");
        }

        /// <summary>The one line under the price on the RLO interface: what was ordered and what it comes to with the car, or that nothing was.</summary>
        public static string LineWords()
        {
            if (_order == null || !_order.Kept)
            {
                return GarageText.T("reallife_dealwork_line_none");
            }
            return GarageText.T("reallife_dealwork_line_kept", "work", GarageText.Money(_order.Bill), "total", GarageText.Money(_order.CarPrice + _order.Bill));
        }

        /// <summary>Whether this panel's car is offered work now (what the button shows for).</summary>
        public static bool Offering(object asset)
        {
            return _order != null && Active && ReferenceEquals(_order.Asset, asset) && !DealWorkGame.Delivery();
        }

        /// <summary>The work in numbers for a check line: the figures a page would show, in the invariant culture.</summary>
        public static string Describe(DealOrder order)
        {
            return order == null ? "none" : order.Type + " " + order.Kind + " car " + order.CarPrice.ToString(CultureInfo.InvariantCulture) + " work "
                   + order.Bill.ToString(CultureInfo.InvariantCulture) + (order.Kept ? " kept [" + order.Build.Write() + "]" : " not kept");
        }
    }
}
