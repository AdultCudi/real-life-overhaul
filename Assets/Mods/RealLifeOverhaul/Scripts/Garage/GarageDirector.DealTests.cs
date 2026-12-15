using System.Collections.Generic;
using System.Globalization;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>The test buttons of the work ordered with a car at the game's dealership (Options, Tests). Presses only, never per frame.</summary>
    public sealed partial class GarageDirector
    {
        /// <summary>
        /// Orders a full random build for the car on the open purchase panel, free of choosing: it is kept as the order and shown on the showcase car. Buy
        /// then pays it with the car; Cancel leaves it. Says why not when no purchase panel is open, or its car is not offered work.
        /// </summary>
        public void TestDealOrder()
        {
            if (!ModState.Loaded || !GarageState.Loaded || SaveGameManager.Current == null || _failed)
            {
                TestRefusals.Tell(Logger, "Dealership order", TestRefusal.NotLoaded);
                return;
            }
            if (!DealWork.Active)
            {
                TestRefusals.Tell(Logger, "Dealership order", TestRefusal.FeatureOff, 0, "the option \"Order custom shop work with a car\" or the Garage is off");
                return;
            }
            DealOrder order = DealWork.Order;
            if (!DealWorkGame.PanelIsOpen || order == null || !DealWorkGame.Showing(order.Asset))
            {
                Logger?.Info("Dealership order test: not started (no purchase panel of a car the shop works on is open: click a car at a dealership first).");
                Notifications.Show(NotificationType.Warning, "reallife_dealwork_test_no_panel", null, 8f);
                return;
            }
            if (_shop.IsOpen)
            {
                TestRefusals.Tell(Logger, "Dealership order", TestRefusal.SceneActive, 0, "the custom shop is open");
                return;
            }
            GarageBuild build = GarageShop.RandomBuild(order.Type, order.Kind);
            int bill = DealWorkRules.Bill(build, order.Kind);
            DealWork.Keep(build, bill);
            DealWorkGame.ShowOrder(order);
            int choices = Choices(build);
            Logger?.Info("Garage check (dealership order test): " + DealWork.Describe(order) + "; " + choices + " choices; " + DealWorkGame.Frame
                         + "; press Buy to have it paid with the car and fitted, Cancel to leave it: " + (order.Kept && order.Bill == bill ? "PASS" : "FAIL") + ".");
            var data = new Dictionary<string, string>(3) { { "n", choices.ToString(CultureInfo.InvariantCulture) }, { "car", order.Name }, { "amount", GarageText.Money(bill) } };
            Notifications.Show(NotificationType.Success, "reallife_dealwork_test_order_done", data, 9f);
        }

        /// <summary>
        /// "Order work at a stand": with a stand's list open at a motorbike stand that sells the mod's cars, the first car gets a full random build kept as its order and the list
        /// shows it on the car's rows. Its Buy row then pays car and work together. Says why not when no such list is open.
        /// </summary>
        public void TestStandOrder()
        {
            if (!ModState.Loaded || !GarageState.Loaded || SaveGameManager.Current == null || _failed)
            {
                TestRefusals.Tell(Logger, "Stand order", TestRefusal.NotLoaded);
                return;
            }
            if (!DealWork.Active)
            {
                TestRefusals.Tell(Logger, "Stand order", TestRefusal.FeatureOff, 0, "the option \"Order custom shop work with a car\" or the Garage is off");
                return;
            }
            if (_bikes == null || !_bikes.TestOrderWork(out string car, out int work, out int choices))
            {
                Logger?.Info("Stand order test: not started (no list of a stand that sells cars is open: stand by a motorbike stand where the mod's cars are sold and press Browse).");
                Notifications.Show(NotificationType.Warning, "reallife_dealwork_test_no_stand", null, 8f);
                return;
            }
            DealOrder order = DealWork.Order;
            bool right = order != null && order.Kept && order.Source == DealSource.Stand && order.Bill == work && work > 0 && DealWork.KeptFor(DealSource.Stand, order.Type, 0) == order;
            Logger?.Info("Garage check (stand order test): " + DealWork.Describe(order) + "; " + choices + " choices, the car " + car + ", work " + work
                         + "; press its Buy row to have car and work paid together and the work fitted: " + (right ? "PASS" : "FAIL") + ".");
            var data = new Dictionary<string, string>(3) { { "n", choices.ToString(CultureInfo.InvariantCulture) }, { "car", car }, { "amount", GarageText.Money(work) } };
            Notifications.Show(NotificationType.Success, "reallife_dealwork_test_stand_done", data, 9f);
        }

        // How many things a build changes from stock, for the notice.
        internal static int Choices(GarageBuild b)
        {
            int n = (b.Paint >= 0 ? 1 : 0) + (b.Finish != PaintFinish.Gloss ? 1 : 0) + (b.Lamps != LampTint.Stock ? 1 : 0) + (b.Glow >= 0 ? 1 : 0) + (b.Spoiler ? 1 : 0) + (b.Rack ? 1 : 0)
                    + (b.RoofCargo && b.Rack ? 1 : 0) + (b.Bar ? 1 : 0) + (b.Wheels.Length > 0 ? 1 : 0);
            for (int i = 0; i < b.Parts.Length; i++)
            {
                n += b.Parts[i] != null ? 1 : 0;
            }
            return n;
        }

        /// <summary>
        /// Runs the order's rules on the car of the open purchase panel, or on a game car when none is open, and on the real save: the bill is the shop's own
        /// price, the figures are never worse than standard, the snapshot of the player's cars finds no new car now and exactly the one made-up id added to it.
        /// Nothing is bought, paid or written. One check line, and a notice.
        /// </summary>
        public void TestDealCheck()
        {
            if (!ModState.Loaded || !GarageState.Loaded || SaveGameManager.Current == null || _failed)
            {
                TestRefusals.Tell(Logger, "Dealership order check", TestRefusal.NotLoaded);
                return;
            }
            if (!DealWork.Active)
            {
                TestRefusals.Tell(Logger, "Dealership order check", TestRefusal.FeatureOff, 0, "the option \"Order custom shop work with a car\" or the Garage is off");
                return;
            }
            DealOrder order = DealWork.Order;
            string type = order != null ? order.Type : "ba:vehicletype_bima320";
            CarKind kind = order != null ? order.Kind : CarCatalogue.For(type, new CarTraits(true, false, 70, 8, false, 1200f)).Kind;
            GarageBuild build = GarageShop.RandomBuild(type, kind);
            string fault = null;

            int bill = DealWorkRules.Bill(build, kind);
            int shop = GarageCatalogue.Price(new GarageBuild(), build, kind, build.Paint < 0 || GarageCatalogue.InPalette(build.Paint));
            if (bill != shop || bill <= 0)
            {
                fault = "the bill " + bill + " is not the shop's price " + shop;
            }

            CarSpec spec = CarCatalogue.For(type, new CarTraits(true, false, 70, 8, false, 1200f));
            GarageModifiers m = build.Modifiers();
            DealWorkRules.Figures(spec.Seconds, spec.TopKmh, m, out float seconds, out float top);
            // A part may trade one figure for the other: the figures follow the sums.
            float wantSeconds = spec.Seconds / m.Acceleration, wantTop = Mathf.Min(spec.TopKmh * m.TopSpeed, DealWorkRules.MaxTopKmh);
            bool gains = m.Acceleration >= 1f && m.TopSpeed >= 1f;   // and a build of parts that only gain is never worse than standard
            if (fault == null && (Mathf.Abs(seconds - wantSeconds) > 0.001f || Mathf.Abs(top - wantTop) > 0.001f || (gains && (seconds > spec.Seconds + 0.001f || top < spec.TopKmh - 0.001f))))
            {
                fault = "the figures " + seconds.ToString("F1", CultureInfo.InvariantCulture) + " s, " + top.ToString("F0", CultureInfo.InvariantCulture)
                        + " km/h are not the sums of the parts on standard "
                        + spec.Seconds.ToString("F1", CultureInfo.InvariantCulture) + " s, " + spec.TopKmh.ToString("F0", CultureInfo.InvariantCulture);
            }

            var before = new HashSet<string>();
            var ids = new List<string>(256);
            var types = new List<string>(256);
            DealWorkGame.Snapshot(before);
            DealWorkGame.Instances(ids, types);
            int none = DealWorkRules.NewCar(before, ids, types, type, out int noneCount);
            ids.Add("deal-check-new-car");
            types.Add(type);
            int one = DealWorkRules.NewCar(before, ids, types, type, out int oneCount);
            if (fault == null && (none != -1 || noneCount != 0 || one != ids.Count - 1 || oneCount != 1))
            {
                fault = "the new car was found " + none + " of " + noneCount + " before it was added and " + one + " of " + oneCount + " after";
            }

            Logger?.Info("Garage check (dealership order test): " + type + " " + kind + ", build [" + build.Write() + "], bill " + bill + " (the shop's " + shop + "), "
                         + seconds.ToString("F1", CultureInfo.InvariantCulture) + " s and " + top.ToString("F0", CultureInfo.InvariantCulture) + " km/h against standard "
                         + spec.Seconds.ToString("F1", CultureInfo.InvariantCulture) + " s and " + spec.TopKmh.ToString("F0", CultureInfo.InvariantCulture) + ", " + before.Count
                         + " vehicles in the snapshot, the made-up new car " + (one == ids.Count - 1 ? "found" : "not found") + "; " + DealWorkGame.Frame + ": "
                         + (fault == null ? "PASS" : "FAIL, " + fault) + ".");
            var data = new Dictionary<string, string>(1) { { "why", fault ?? string.Empty } };
            Notifications.Show(fault == null ? NotificationType.Success : NotificationType.Warning,
                fault == null ? "reallife_dealwork_test_check_pass" : "reallife_dealwork_test_check_fail", data, 9f);
        }
    }
}
