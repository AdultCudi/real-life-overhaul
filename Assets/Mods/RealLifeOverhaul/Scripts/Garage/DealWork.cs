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
        public DealSource Source;            // where the order was made: the game's dealership, a stand, the Car Showroom
        public BikePlace Place;              // a stand: where it stands, so that the pages close when the player walks away
        public int Want;                     // the Car Showroom: the listing the order is for
        public Action Back;                  // where Keep and the pages' own Cancel lead back to: the stand's list, the showroom's page of the car
        public Func<int, int> Charge;        // the Car Showroom: what the showroom is charged for work of this list price (a respected showroom's perk); null: the list price
        public float Since;                  // unscaled time of the last change (begun, kept), for the Car Showroom's phone
    }

    /// <summary>
    /// The owner of the work ordered with a car at the game's dealership: one order at a time, made when the purchase panel opens, kept by
    /// the shop's "Keep this order", and paid and written to the new car's build once the game has made it. The game's own Buy runs untouched
    /// (its price, its car, its showcase animation): this only sees that a new car of the model appeared in the player's save, then pays the work
    /// with the shop's own transaction and writes the build, which the Garage's director puts on the car. No money moves for the work before the
    /// car exists. Every touch of the game's panel is in <see cref="DealWorkGame"/>. COST: nothing per frame; one null comparison every quarter
    /// of a second with no order, and with an order kept a money comparison and, while the panel is open, one pass over the save's vehicle ids. An order
    /// made at a stand or in the Car Showroom has no panel and no snapshot: the new car's id is in hand when it is made, and its tick is two comparisons.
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

        /// <summary>
        /// The order for a car bought at a stand or in the Car Showroom's market: made when the player presses Choose or Fit out, and ended by the purchase, by the
        /// player leaving, or by the option going off. <paramref name="back"/> is where Keep and the pages' Cancel lead back to. Null when the order cannot be made.
        /// </summary>
        public static DealOrder Begin(DealSource source, string type, string name, int carPrice, BikePlace place, int want, Action back)
        {
            if (source == DealSource.Showcase || !Active || !DealWorkGame.Standard(type, out CarKind kind, out float seconds, out float top))
            {
                return null;
            }
            if (_order != null)
            {
                DealOrder old = _order;   // one order at a time: a kept one is let go with a word, so that nobody finds it missing
                Drop("another order was begun", old.Kept ? "reallife_dealwork_replaced" : null,
                    old.Kept ? new Dictionary<string, string>(1) { { "car", old.Name } } : null);
            }
            _order = new DealOrder
            {
                Asset = (object)place ?? new object(), Type = type, Name = name, Kind = kind, CarPrice = carPrice, StandardSeconds = seconds, StandardTopKmh = top, Source = source,
                Place = place, Want = want, Back = back, Since = Time.unscaledTime
            };
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Garage check (dealership order): an order begun at a " + (source == DealSource.Stand ? "stand" : "Car Showroom") + " for " + type + " (" + kind + ", "
                             + carPrice + "): PASS.");
            }
            return _order;
        }

        /// <summary>The kept order of this source for this car, or null: what a stand's Buy row and the Car Showroom's page read.</summary>
        public static DealOrder KeptFor(DealSource source, string type, int want)
        {
            DealOrder o = _order;
            return o != null && o.Kept && o.Source == source && o.Type == type && (source != DealSource.Showroom || o.Want == want) && Active ? o : null;
        }

        /// <summary>What an order costs now, at the shop's prices today: the stand's and the showroom's pages and purchases read it, so the price shown is the price paid.</summary>
        public static int BillOf(DealOrder order)
        {
            return order != null && order.Kept ? DealWorkRules.Bill(order.Build, order.Kind) : 0;
        }

        /// <summary>
        /// The car bought at a stand or in the Car Showroom exists and is the player's: the order's build goes on it (what was spent is what the shop's list asks), and the
        /// director puts it on the car at once. The money is the buyer's own business (a stand pays the work with the shop's transaction, the Car Showroom takes it with the car).
        /// </summary>
        public static void Fit(string vehicleId, GarageBuild order, int spent)
        {
            if (vehicleId == null || order == null)
            {
                return;
            }
            GarageBuild build = order.Copy();
            build.Spent = spent;   // as the shop's Pay keeps it: the car sells on at the shop's half
            GarageState.Set(vehicleId, build);
            GarageDirector.WalkNow();
        }

        /// <summary>The order of a stand or the Car Showroom is over because the car was bought: nothing is closed, nothing given back.</summary>
        public static void Done(DealOrder order)
        {
            if (order != null && ReferenceEquals(order, _order))
            {
                _order = null;
            }
        }

        /// <summary>
        /// The order's pages left by the player (Keep, or the list's own Cancel): back to where the order was made. A Cancel with nothing kept ends the order.
        /// A stand's list or the Car Showroom's page of the car opens again, so the player is where they were.
        /// </summary>
        internal static void Returned(DealOrder deal, bool cancelled)
        {
            if (deal == null || !ReferenceEquals(deal, _order))
            {
                return;
            }
            Action back = deal.Back;
            deal.Back = null;   // used once: the way back that opens a list must not run again for the list it closes
            deal.Since = Time.unscaledTime;
            if (cancelled && !deal.Kept)
            {
                _order = null;
            }
            try
            {
                back?.Invoke();
            }
            catch (Exception e)
            {
                Logger?.Warn("Garage: the way back from the order's pages did not work. " + e);
                Drop("the way back failed", null);
            }
        }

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
            _order.Since = Time.unscaledTime;
            _armed = false;
            if (_order.Source == DealSource.Showcase)
            {
                DealWorkGame.Snapshot(_order.Before);
                if (!any)
                {
                    DealWorkGame.Hold(false, 0L);   // no work is no extra cost: the Buy button is the game's again at once
                }
            }
            DealWorkGame.Refresh();
            Logger?.Info("Garage: the order for " + _order.Type + " is " + (any ? "kept: [" + _order.Build.Write() + "] for " + bill : "empty, so none") + ".");
        }

        /// <summary>
        /// Ends the order and gives the showcase and the panel back: its list closed, the look taken off the car, the Buy button free again.
        /// <paramref name="noticeKey"/>: what the player is told, or null.
        /// </summary>
        public static void Drop(string why, string noticeKey)
        {
            Drop(why, noticeKey, null);
        }

        /// <summary>As <see cref="Drop(string, string)"/>, with the words the notice's text takes.</summary>
        public static void Drop(string why, string noticeKey, Dictionary<string, string> data)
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
                Notifications.Show(NotificationType.Warning, noticeKey, data, 8f);
            }
        }

        /// <summary>The player pressed Buy with an order kept: the next ticks look for the new car. Called after the game's own Buy has run.</summary>
        public static void Arm()
        {
            if (_order == null || !_order.Kept || !Active || _order.Source != DealSource.Showcase)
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
                if (_order.Source != DealSource.Showcase)
                {
                    Away();   // a stand's order and the showroom's have no panel to follow
                    return;
                }
                if (!DealWorkGame.Showing(_order.Asset))
                {
                    PanelClosed();
                    return;
                }
                if (!_armed && _order.Kept && !DealWorkGame.Delivery() && DealWorkGame.PurchaseRunning)
                {
                    Arm();   // the game's Interact key buys without the Buy button's click, and its showcase animation is what shows that a car was bought
                }
                if (_armed)
                {
                    Await();
                    return;
                }
                if (_order.Kept)
                {
                    DealWorkGame.Snapshot(_order.Before);   // a car that arrived while the panel is open is not the car bought
                }
                long missing = ShortBy();
                DealWorkGame.Hold(missing > 0L, missing);
                DealWorkGame.Watch(_order);
            }
            catch (Exception e)
            {
                Logger?.Warn("Garage: the dealership order was dropped after something unexpected. " + e);
                Drop("a fault", null);
            }
        }

        /// <summary>
        /// The purchase panel has closed for good. Escape right after Buy cancels the game's drive past the showcase and closes the panel before the next look a quarter of a second
        /// later, so a kept order looks once more: a car that has just come is the one bought, and gets its work. With none the order ends.
        /// </summary>
        public static void PanelClosed()
        {
            if (_order == null || _order.Source != DealSource.Showcase)
            {
                return;
            }
            if (_order.Kept && Active)
            {
                Await();
            }
            Drop("the purchase panel was closed", null);   // (nothing is left to drop when the car was found)
        }

        // An order made at a stand or in the Car Showroom: it lives while its pages or the place it leads back to are up. A stand's list closes with the stand's own tick; the
        // phone is closed for the pages and opened again by Keep, so an order whose pages and phone are both gone for a moment is over.
        private static void Away()
        {
            DealOrder o = _order;
            bool pages = GarageList.Shop != null && GarageList.Shop.IsOrder;
            if (pages)
            {
                return;
            }
            if (o.Source == DealSource.Stand ? !GarageList.IsOpen : !DealWorkGame.PhoneUp() && Time.unscaledTime - o.Since > AwayGrace)
            {
                Drop(o.Source == DealSource.Stand ? "the stand's list was closed" : "the Car Showroom's phone was closed", null);
            }
        }

        private const float AwayGrace = 1.5f;   // seconds: the phone is opened again in the frame Keep runs in, so this is a margin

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
            else if (_armed && Time.unscaledTime >= _deadline)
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

        /// <summary>The one line under the price on the RLO interface: what was ordered and what it comes to with the car (and what is missing), or that nothing was.</summary>
        public static string LineWords()
        {
            if (_order == null || !_order.Kept)
            {
                return GarageText.T("reallife_dealwork_line_none");
            }
            string line = GarageText.T("reallife_dealwork_line_kept", "work", GarageText.Money(_order.Bill), "total", GarageText.Money(_order.CarPrice + _order.Bill));
            long missing = ShortBy();
            return missing > 0L ? line + " " + GarageText.T("reallife_dealwork_short", "amount", GarageText.Money(missing)) : line;
        }

        /// <summary>How much the money lacks for the car and the kept work together at the game's dealership: zero when it covers them, nothing is kept or delivery is asked.</summary>
        internal static long ShortBy()
        {
            if (_order == null || !_order.Kept || _order.Source != DealSource.Showcase || DealWorkGame.Delivery())
            {
                return 0L;
            }
            return DealWorkRules.Missing(DealWorkGame.Money(), _order.CarPrice, _order.Bill);
        }

        /// <summary>Whether this panel's car is offered work now (what the button shows for).</summary>
        public static bool Offering(object asset)
        {
            return _order != null && _order.Source == DealSource.Showcase && Active && ReferenceEquals(_order.Asset, asset) && !DealWorkGame.Delivery();
        }

        /// <summary>The work in numbers for a check line: the figures a page would show, in the invariant culture.</summary>
        public static string Describe(DealOrder order)
        {
            return order == null ? "none" : order.Type + " " + order.Kind + " car " + order.CarPrice.ToString(CultureInfo.InvariantCulture) + " work "
                   + order.Bill.ToString(CultureInfo.InvariantCulture) + (order.Kept ? " kept [" + order.Build.Write() + "]" : " not kept");
        }
    }
}
